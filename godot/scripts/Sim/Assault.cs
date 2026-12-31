using System;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>Nahkampf gegen Panzer: einzelne Männer schleichen sich aus dem toten Winkel an, werfen geballte Ladungen und gehen in Deckung</summary>
public partial class World
{
    static readonly Weapon BigW = new() { Name = "Geballte Ladung", Range = 26, Rof = 1, Acc = 1, He = 2.6, Supp = 40, Aoe = 8 };
    public static int ChargesLeft(Unit u) { int n = 0; foreach (var s in u.Men) if (Men.Able(s)) n += s.Charge; return n; }
    /// <summary>Führt die Gruppe überhaupt etwas gegen Panzer?</summary>
    static bool AntiTank(Soldier s, Unit u) => s.Charge > 0 || s.Weapon >= 0 && KindOf(u.Def.Weapons[s.Weapon]) == WK.Charge;

    /// <summary>je Gruppe höchstens zwei Männer gehen einen nahen Panzer an; auf Angriffsbefehl auch von weiter weg</summary>
    public void PickHunters(Unit u)
    {
        if (u.Armored || u.Men.Count == 0 || u.State != US.Ok || Time < u.HuntAt) return; u.HuntAt = Time + 1.1 + u.Id % 5 * 0.1; int have = 0; foreach (var s in u.Men) if (s.Hunt > 0) have++; if (have >= 2 || u.HoldFire && u.Order != OT.Attack) return; bool any = false; foreach (var s in u.Men) if (Men.Able(s) && AntiTank(s, u)) { any = true; break; } if (!any) return;
        foreach (var t in Units)
        {
            if (t.Side == u.Side || !t.Armored || t.Dead || !t.Visible[(int)u.Side]) continue; bool ord = u.Order == OT.Attack && u.OrderTarget == t.Id; double reach = ord ? 60 : t.V > 2.5 ? 30 : 46; if (Hyp(t.X - u.X, t.Y - u.Y) > reach + 22 || u.Moving && !ord) continue; Soldier? best = null; double bd = reach;
            foreach (var s in u.Men) { if (!Men.Able(s) || s.Hunt > 0 || s.Rescue != 0 || s.Riding || s.Climbing || s.Daze > Time || s.Dive > Time || !AntiTank(s, u) || !ord && s.Nerve < 0.15) continue; double d = Hyp(t.X - s.X, t.Y - s.Y) + s.Nerve * -4; if (d < bd) { bd = d; best = s; } }
            if (best != null && u.Supp < (ord ? 58 : 52)) { best.Hunt = t.Id; best.RushUntil = Time + 25; Men.Free(this, best); if (have == 0) Shout(u, "throw"); return; }
        }
    }
    /// <summary>Weg des Panzerjägers: von der Seite oder von hinten auf Wurfweite</summary>
    public bool HuntGoal(Unit u, Soldier s, ref double tx, ref double ty)
    {
        var t = Get(s.Hunt); double d = t == null ? 1e9 : Hyp(t.X - s.X, t.Y - s.Y); if (t == null || t.Dead || !AntiTank(s, u) || d > 78 || Time > s.RushUntil || u.State != US.Ok || u.Supp > 62) { s.Hunt = 0; return false; }
        double a = Math.Atan2(s.Y - t.Y, s.X - t.X), rel = AngleDiff(a, t.Heading), side = rel >= 0 ? 1 : -1, want = Math.Max(Math.Abs(rel), Math.Min(Math.PI * 0.72, Math.Abs(rel) + 0.55)); double b = t.Heading + side * want, r = d < 18 ? 13 : 15; tx = t.X + Math.Cos(b) * r; ty = t.Y + Math.Sin(b) * r; if (d < WurfLadung - 3) { tx = s.X; ty = s.Y; } return true;
    }
    /// <summary>Wurf der geballten Ladung, sobald der Panzer nah genug ist</summary>
    public bool CloseAssault(Unit u, Soldier s)
    {
        if (s.Charge <= 0 || s.Riding || Time - s.ThrowAt < 6) return false; Unit? t = s.Hunt > 0 ? Get(s.Hunt) : null; if (t == null || t.Dead) { if (Time < u.HuntAt - 0.9) return false; t = null; foreach (var o in Units) if (o.Side != u.Side && o.Armored && !o.Dead && o.Visible[(int)u.Side] && Hyp(o.X - s.X, o.Y - s.Y) < WurfLadung - 1.5) { t = o; break; } if (t == null || u.HoldFire) return false; }
        double d = Hyp(t.X - s.X, t.Y - s.Y); if (d > WurfLadung || d < 3.2) return false; if (BarrierAcross(s.X, s.Y, t.X, t.Y, out _, out _) is { Kind: "wall" } && s.Prone) return false; ThrowBig(u, s, t); s.Charge--; return true;
    }
    public void ThrowBig(Unit u, Soldier s, Unit t)
    {
        double x = t.X, y = t.Y; if (!t.Armored) { var m = t.Men.Where(Men.Able).OrderBy(m => Hyp(m.X - s.X, m.Y - s.Y)).FirstOrDefault(); if (m != null) { x = m.X; y = m.Y; } } double d = Hyp(x - s.X, y - s.Y), dur = 0.75 + d * 0.045; if (t.Armored) { x += Math.Cos(t.Heading) * t.V * (dur + 0.4); y += Math.Sin(t.Heading) * t.V * (dur + 0.4); } double sp = 0.35 + d * 0.062 + u.Supp * 0.012; x += Rng.Gauss() * sp; y += Rng.Gauss() * sp;
        Grenades.Add(new Grenade { X0 = s.X, Y0 = s.Y, X1 = x, Y1 = y, Mann = s, T0 = Time + WurfLos, Dur = dur + 0.35, Side = u.Side, Stick = true, Big = true, By = u, Tank = t.Armored ? t.Id : 0 }); s.ThrowAt = Time; s.LastFired = Time; s.Face = Math.Atan2(y - s.Y, x - s.X); s.Cool = 3; s.Big = true; s.Hunt = 0; s.HoldT = Time + 1.7; s.LieUntil = Time + 5; u.LastFired = Time; Shout(u, "throw");
    }
    /// <summary>Wirkung der geballten Ladung: auf dem Panzer schlägt sie durch dünne Decken, daneben zerreisst sie die Kette</summary>
    void BigBlast(Grenade g)
    {
        AddFx(new Fx { Kind = "boom", Art = "ladung", X0 = g.X1, Y0 = g.Y1, X1 = g.X1, Y1 = g.Y1, T0 = Time, Dur = 0.5, R = 9, Hit = true, Side = g.Side }); AddSmoke(g.X1, g.Y1, "dust", 3); AddCrater(g.X1, g.Y1, 0.9, Time);
        foreach (var t in Units)
        {
            if (t.Side == g.Side || !t.Armored || t.Dead) continue; var h = HullOf(t.Def); double c = Math.Cos(t.Heading), s = Math.Sin(t.Heading), dx = g.X1 - t.X, dy = g.Y1 - t.Y, u = dx * c + dy * s, v = -dx * s + dy * c, gap = Hyp(Math.Max(0, Math.Abs(u) - h.Len / 2), Math.Max(0, Math.Abs(v) - h.Wid / 2)); if (gap > 3.5) continue; t.HitBy = g.By; t.LastShotAt = Time; t.Supp += 16; bool on = gap < 0.05; double arm = on ? t.Def.ArmorTop : t.Def.ArmorSide * 0.9, pen = (on ? 27 : gap < 0.7 ? 16 : 7) * Rng.Range(0.8, 1.2); t.PitchV += 0.5 * (u > 0 ? 1 : -1); t.RollV += 0.5 * (v > 0 ? -1 : 1);
            if (pen >= arm) { t.Strength -= Rng.Range(4.5, 8) * (on ? 1.1 : 0.7); if (on && u < 0 && Rng.Next() < 0.6) { t.Burn = Math.Max(t.Burn, Rng.Range(8, 16)); if (t.Side == Player) Log($"{t.Def.Short}: geballte Ladung auf dem Heck, Motor brennt!", t.Side); } } else t.Strength -= 0.6; if (t.Strength > 0.01 && gap < 1.1 && Rng.Next() < (t.Def.Mobility == "track" ? 0.62 : 0.8)) Immobilize(t); if (t.Unbuttoned && on && Rng.Next() < 0.6) { t.CmdrLost = true; t.Unbuttoned = false; } if (t.Strength <= 0.01) { t.Strength = 0; } if (g.By?.Side == Player) Log($"{g.By!.Def.Short}: {t.Def.Short} im Nahkampf {(t.Strength <= 0 ? "vernichtet" : Time < t.ImmobUntil ? "bewegungsunfähig" : "getroffen")}.", g.Side);
        }
        Men.Blast(this, g.X1, g.Y1, BigW, g.Side); DamageHouses(g.X1, g.Y1, 7);
    }
}
