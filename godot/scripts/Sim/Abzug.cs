using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Zugwagen, Gespanne und Begleitwagen, die kein Geschütz mehr haben: Die Fahrer warten einen Moment, wenden und fahren zum eigenen Kartenrand ab.
/// Jeder Wagen steckt in einer Hülle (Unit), die nicht in Units steht: er zählt nicht zur Armee, ist nicht wählbar und kein Ziel, kann aber getroffen werden.
/// </summary>
public partial class World
{
    public readonly List<Unit> Abzug = new(); int abzugNr = AbzugAb; public const int AbzugAb = 500000;
    const double Hinaus = 54; /* so weit reicht das feine Gelände über die Karte hinaus */
    static string BegleitModell(UnitDef d) => d.Country switch { Country.FR => "fr_lkw", Country.UK => "uk_lkw", Country.IT => "it_lkw", Country.DE => "de_lkw", Country.SU => "su_lkw", Country.US => "us_lkw", _ => "pl_lkw" };

    Unit Huelle(Unit u, Tow t)
    {
        if (t.Huelle is { } h && !S(u.Side).Ai) { h.Zu = null; h.Tow = t; h.X = t.X; h.Y = t.Y; h.Heading = t.H; t.VonId = u.Id; t.Path = new(); t.Back = false; t.State = TS.Parked; t.StuckT = t.Slip = t.BlockT = t.Jam = 0; t.LosAt = 1e9; Abzug.Add(h); if (Phase == "battle") Log($"{h.Def.Short} ist frei: an ein anderes Geschütz hängen oder selbst fahren", h.Side); return h; }
        if (t.Huelle is { } weg) WagenWeg(weg); var a = new Unit(++abzugNr, u.Def, u.Side, t.X, t.Y) { Kdr = u.Kdr, Heading = t.H, Tow = t }; a.Visible[0] = u.Visible[0]; a.Visible[1] = u.Visible[1]; t.VonId = u.Id; t.Path = new(); t.Back = false; t.State = TS.Leaving; t.StuckT = t.Slip = t.BlockT = t.Jam = 0; t.LosAt = Time + Rng.Range(2, 5); Abzug.Add(a); return a;
    }
    /// <summary>das Geschütz ist verloren: sein Zugmittel fährt ab, samt Begleitwagen</summary>
    void ZugFaehrtAb(Unit u) { if (!Realistic || u.Tow is not { } t) return; if (t.Dead) BegleiterFaehrtAb(u); else Huelle(u, t); u.Tow = null; }
    /// <summary>das Zugmittel ist zerstört, der Begleitwagen nicht: er fährt allein ab</summary>
    void BegleiterFaehrtAb(Unit u)
    {
        if (!Realistic || u.Tow is not { Second: true } t) return; t.Second = false; if (t.S2 < 0 && t.SX == 0) return;
        Huelle(u, new Tow { Truck = true, Modell = BegleitModell(u.Def), X = t.SX, Y = t.SY, H = t.SH, PX = t.SPX, PY = t.SPY, PH = t.SPH, Odo = t.S2, V = Math.Min(t.V, 2) }).Tow!.VonBegleiter = true;
    }
    /// <summary>nächster befahrbarer Punkt am eigenen Kartenrand</summary>
    List<Pt> WegHinaus(Unit a, Tow t)
    {
        int k = t.Truck ? 2 : 4; bool links = Heim(a).X < Map.Width / 2; double x = links ? 7 : Map.Width - 7;
        for (int i = 0; i < 60; i++)
        {
            double y = t.Y + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 14; if (y < 12 || y > Map.Height - 12 || !Nav!.Pass(k, x, y)) continue;
            var p = Nav.Find(k, t.X, t.Y, x, y, a.Id); if (p.Count == 0 || Hyp(p[^1].X - x, p[^1].Y - y) > 12) { if (i > 12) i += 5; continue; }
            p.Add(new Pt(links ? -Hinaus : Map.Width + Hinaus, p[^1].Y)); return p;
        }
        return new();
    }
    void UpdateAbzug(double dt)
    {
        if (Abzug.Count == 0) return;
        for (int i = Abzug.Count - 1; i >= 0; i--)
        {
            var a = Abzug[i]; var t = a.Tow!; if (t.Dead || t.X < -Hinaus + 2 || t.X > Map.Width + Hinaus - 2) { Abzug.RemoveAt(i); if (!t.Dead && t.Huelle != null) WagenWeg(a); continue; }
            if (Time >= t.LosAt - 1.5 && t.Path.Count == 0 && a.LookAt < Time && NeuesGeschuetz(a, t)) continue; if (Time >= t.LosAt && t.Path.Count == 0) { t.Path = WegHinaus(a, t); if (t.Path.Count == 0) { t.LosAt = Time + 15; if (++t.Versuche > 12) { Abzug.RemoveAt(i); continue; } } }
            int mob = t.Truck ? 2 : 4, terr = Map.TerrainAt(t.X, t.Y); double tempo = (t.Truck ? 7 : 3.4) * Math.Max(0.25, GameMap.Speed[mob][terr] * Map.Schnee(t.X, t.Y, 2, terr));
            DriveTow(a, t, t.Path, tempo, dt); a.X = t.X; a.Y = t.Y; a.Heading = t.H; a.V = t.V;
            if (Time >= a.LookAt) { a.LookAt = Time + 1; foreach (var n in Both) if (n != a.Side) a.Visible[(int)n] = Units.Any(o => o.Side == n && !o.Dead && Hyp(o.X - t.X, o.Y - t.Y) < o.Def.Vision && Clear(o.X, o.Y, t.X, t.Y, -1, -1, Eye(o), 1.8)); else a.Visible[(int)n] = true; }
        }
    }
}
