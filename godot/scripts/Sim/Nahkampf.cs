using System;
using System.Collections.Generic;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Kampf auf kurze Entfernung, Mann gegen Mann. Die Zielwahl der Trupps rechnet mit deren Mitte und mit Rauch; stehen sich einzelne Leute gegenüber,
/// zählt nur noch, wer vor ihnen steht: Verwundete liegen lassen, stehen bleiben, schiessen. Gilt auch für Fliehende, Bedienungen und bei «Feuer halten».
/// </summary>
public partial class World
{
    /// <summary>So weit greift jeder von selbst den nächsten sichtbaren Gegner auf; in Bewegung, im Laufschritt, auf der Flucht; ab dieser Nähe auch durch Rauch und ohne vorher entdeckt zu haben</summary>
    public const double NahWeit = 38, NahGang = 18, NahLauf = 11, NahFlucht = 9, NahBlind = 15;
    /// <summary>Notwaffe für Männer ohne eigene Waffe in den Einheitendaten (Ladeschützen, Richtkanoniere)</summary>
    static readonly WeaponState Notwaffe = new() { W = new Weapon { Name = "Karabiner", Art = "Rifle", Squad = true, Range = 60, Rof = 12, Acc = 0.5, He = 1, Supp = 6 }, Ammo = double.PositiveInfinity };
    double nahTimer; readonly List<Unit> nahListe = new();
    public bool ImNahkampf(Soldier s) => s.NahBis > Time;

    void Nahkampf(double dt)
    {
        if ((nahTimer -= dt) > 0) return; nahTimer = 0.2;
        foreach (var u in Units)
        {
            if (u.Armored || u.Dead || u.Men.Count == 0) continue; nahListe.Clear(); foreach (var t in Units) if (t.Side != u.Side && !t.Armored && !t.Dead && t.Men.Count > 0 && Math.Abs(t.X - u.X) < 130 && Math.Abs(t.Y - u.Y) < 130) nahListe.Add(t); if (nahListe.Count == 0) continue;
            double weit = u.State == US.Routed ? NahFlucht : u.Moving ? u.Run ? NahLauf : NahGang : NahWeit;
            foreach (var s in u.Men)
            {
                if (s.State != SS.Ok || s.Riding || s.Climbing || s.Hunt > 0) continue; double bd = weit; Unit? bu = null; Soldier? bm = null;
                foreach (var t in nahListe) foreach (var m in t.Men) { if (m.State != SS.Ok || Math.Abs(m.X - s.X) > bd || Math.Abs(m.Y - s.Y) > bd) continue; double d = Hyp(m.X - s.X, m.Y - s.Y); if (d >= bd || d > NahBlind && !t.Visible[(int)u.Side] || !NahFrei(s, m, d)) continue; bd = d; bu = t; bm = m; }
                if (bm == null) continue; s.NahU = bu!.Id; s.NahM = bm.Id; s.NahD = bd; s.NahBis = Time + 0.45; bu.NahSeen[(int)u.Side] = Time; if (!bu.Visible[(int)u.Side]) { bu.Visible[(int)u.Side] = true; bu.LastSeen[(int)u.Side] = new Pt(bu.X, bu.Y); bu.SeenAt[(int)u.Side] = Time; }
                if (bd < 30) { u.Nah = Time; s.Rescue = 0; }
            }
        }
    }
    /// <summary>nichts Festes zwischen den beiden: Mauern über Brusthöhe, Hecken und fremde Häuser trennen, das eigene Haus hat Fenster</summary>
    bool NahFrei(Soldier a, Soldier b, double d)
    {
        if (a.In >= 0 && a.In == b.In) return true; if (BarrierAcross(a.X, a.Y, b.X, b.Y, out _, out _) is { } q && (q.Kind is "hedge" or "ruin" || q.Kind != "fence" && q.Kind != "wire" && d > 6 && b.Prone)) return false;
        foreach (int k in Collide.HousesNear(Map, (a.X + b.X) / 2, (a.Y + b.Y) / 2, d / 2 + 1)) { if (k == a.In || k == b.In) continue; var h = Map.Houses[k]; if (!h.Ruin && Across(h, a.X, a.Y, b.X, b.Y, -0.1, out _)) return false; } return true;
    }
    /// <summary>Haltung im Nahkampf: stehen bleiben und dem Gegner zuwenden. false = der Mann macht weiter wie bisher (er liegt schon gut oder ist noch weit weg)</summary>
    public bool NahHalt(Unit u, Soldier s)
    {
        if (s.NahBis <= Time || s.Hunt > 0) return false; bool gerohr = GunLaid(u) && s.Weapon == 0; if (gerohr && KindOf(u.Def.Weapons[0]) is WK.HeavyMg or WK.Mg) return false; double halt = u.State == US.Routed ? NahFlucht : Men.IsCrew(u) ? 14 : u.Moving && u.Run ? NahLauf : NahGang; if (s.NahD > halt) return false;
        if (!u.Moving && s.Cover >= 0 && s.NahD > 7 && Hyp(Cover.Points[s.Cover].X - s.X, Cover.Points[s.Cover].Y - s.Y) < 1) return false; var t = Get(s.NahU); if (t == null) return false; double fx = t.X, fy = t.Y; foreach (var m in t.Men) if (m.Id == s.NahM) { fx = m.X; fy = m.Y; }
        s.Moving = false; s.Sp = 0; s.Crawl = false; s.Prone = s.Lay && s.NahD > 5 && Time < s.HoldT; s.Kneel = !s.Prone && s.Nerve < 0.72; s.Face = Math.Atan2(fy - s.Y, fx - s.X); return true;
    }
    /// <summary>Feuer im Nahkampf: eigenes Ziel des Mannes statt des Ziels der Gruppe</summary>
    public bool NahFeuer(Unit u, Soldier s, double dt)
    {
        if (s.NahBis <= Time || s.Riding || s.Climbing || s.Daze > Time || s.Dive > Time || Time - s.ThrowAt < WurfDauer) return false; WeaponState ws; bool rohr = GunLaid(u) && s.Weapon == 0; var k = s.Weapon >= 0 ? KindOf(u.Def.Weapons[s.Weapon]) : WK.Rifle;
        if (s.Weapon < 0 || rohr && k is not (WK.HeavyMg or WK.Mg) || k is WK.Mortar or WK.Howitzer or WK.Gun or WK.Auto || k == WK.Charge && s.NahD < 9) { if (s.NahD > 14) return false; ws = Notwaffe; } else if (rohr) return false; else ws = u.Weapons[s.Weapon];
        if (u.State == US.Routed && s.NahD > NahFlucht) return false; int ziel = ws.Target; bool hold = u.HoldFire; double setup = u.SetupLeft; ws.Target = s.NahU; u.HoldFire = false; u.SetupLeft = 0; if (s.NahD < 20) { s.DuckUntil = Math.Min(s.DuckUntil, Time); s.Burst = s.Burst > 0 && s.BurstT != s.NahU ? 0 : s.Burst; }
        FireR(u, ws, s, dt); ws.Target = ziel; u.HoldFire = hold; u.SetupLeft = setup; return true;
    }
}
