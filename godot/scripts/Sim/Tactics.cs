using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Gefechtsverhalten der KI (nur 3D): Stellungen mit Deckung und Schussfeld wählen, von der Seite kommen, überschlagend vorgehen,
/// Nebel vor MGs, angeschlagene Trupps im Laufschritt zurück, Panzer auf Abstand, Häuser besetzen, bedrohte Orte stützen.
/// </summary>
public partial class Ai
{
    readonly Dictionary<int, double> until = new(), smoked = new(), backed = new(); readonly Dictionary<int, Pt> resume = new();
    IEnumerable<Unit> Seen => w.Units.Where(e => e.Side == En && !e.Dead && e.Visible[(int)Side] && e.Lorry == null);
    static bool IsMg(Unit e) => e.Def.Look.Kind == "mg"; bool Danger(Unit e, Unit u) => e.Def.Weapons.Any(x => !x.Indirect && x.Ap * 0.95 > u.Def.ArmorFront && Hyp(e.X - u.X, e.Y - u.Y) < x.Range);

    /// <summary>beste Stelle im Umkreis: Deckung gegen den Feind, Schussfeld, nicht zu nah an anderen Trupps</summary>
    Pt Spot(Unit u, double cx, double cy, double r, double tx, double ty, bool view, double min = 0)
    {
        Pt best = new(cx, cy); double bs = -1e9; for (int k = 0; k < 22; k++)
        {
            double a = w.Rng.Range(0, Math.PI * 2), d = min + Math.Sqrt(w.Rng.Next()) * (r - min), x = cx + Math.Cos(a) * d, y = cy + Math.Sin(a) * d; if (x < 12 || y < 12 || x > w.Map.Width - 12 || y > w.Map.Height - 12 || w.Nav is { } nav && !nav.Pass(u.Def.Mobility == "towed" ? 4 : u.Armored ? 3 : 0, x, y)) continue; double s = -d / r * 0.6;
            if (!u.Armored) { int n = 0; double q = 0; foreach (int ci in w.Cover.Near(x, y, 9)) { var c = w.Cover.Points[ci]; if (c.Occ != 0) continue; double p = w.Cover.Protection(ci, tx, ty); if (p < 0.75) { n++; q += 1 - p; } } s += Math.Min(3.2, q * 0.55); if (Men.IsCrew(u)) s += w.Map.VegAt(x, y) * 1.5; } int terr = w.Map.TerrainAt(x, y); if (terr == GameMap.ROAD) s -= 1.2; if (terr == GameMap.FOREST) s += u.Armored ? 0.3 : 0.9; if (terr is GameMap.RIVER or GameMap.BRIDGE or GameMap.FORD) continue;
            if (view) { double dist = Hyp(tx - x, ty - y); s += w.Clear(x, y, tx, ty, -1, -1, 1.0, 1.4) ? 2.6 : -1; s += Math.Min(1.2, (w.Map.ElevAt(x, y) - w.Map.ElevAt(tx, ty)) * 0.12); if (dist > u.MaxRange * 0.9) s -= 3; } foreach (var o in w.Units) if (o != u && o.Side == Side && Hyp((o.Ai.Dest?.X ?? o.X) - x, (o.Ai.Dest?.Y ?? o.Y) - y) < 16) s -= 1.1; if (s > bs) { bs = s; best = new(x, y); }
        } return best;
    }
    /// <summary>Weg über einen Zwischenpunkt, damit nicht alle frontal anrennen</summary>
    void GoVia(Unit u, Pt via, Pt goal) { Go(u, goal.X, goal.Y); if (w.Nav == null) return; int k = u.Def.Mob; var a = w.Nav.Find(k, u.X, u.Y, via.X, via.Y, u.Id); if (a.Count == 0) return; var b = w.Nav.Find(k, a[^1].X, a[^1].Y, goal.X, goal.Y, u.Id); if (b.Count == 0) return; a.AddRange(b); u.Path = a; }
    /// <summary>Angriff: jeder zweite Trupp greift über die Flanke an, Ziel ist eine Stelle mit Deckung</summary>
    void Assault(Unit u, Zone z, int nr)
    {
        double sx = z.Site.X, sy = z.Site.Y, dx = sx - u.X, dy = sy - u.Y, l = Or(Hyp(dx, dy), 1); dx /= l; dy /= l; var goal = u.Armored ? Spot(u, sx - dx * 45, sy - dy * 45, 40, sx, sy, true) : Spot(u, sx, sy, 24, sx + dx * 80, sy + dy * 80, false); int side = nr % 3; if (side == 0 || l < 110) { Go(u, goal.X, goal.Y); return; }
        double o = (side == 1 ? 1 : -1) * w.Rng.Range(65, 115), back = Math.Min(l * 0.45, 95); var via = Spot(u, sx - dx * back - dy * o, sy - dy * back + dx * o, 28, sx, sy, false); GoVia(u, via, goal);
    }

    /// <summary>alle 2 s je Einheit, vor der Auftragsvergabe; true = Einheit ist beschäftigt</summary>
    bool Tactic(Unit u, List<Unit> own)
    {
        double T = w.Time; string task = u.Ai.Task; bool fire = T - u.LastShotAt < 6; double en = 1e9; Unit? ne = null; foreach (var e in Seen) { double d = Hyp(e.X - u.X, e.Y - u.Y); if (d < en) { en = d; ne = e; } }
        if (task.StartsWith("withdraw")) { if (u.Def.Mobility == "foot") u.Run = u.Path.Count > 0; return false; } if (u.Def.Mobility == "foot" && u.Run && !task.StartsWith("attack")) u.Run = false;
        // Panzer: Abstand zu Infanterie, vor überlegener Abwehr hinter die Kuppe zurück
        if (Neu && SoftBack(u, ne, en)) return true; if (Neu && Behind(u, own, en)) return true;
        if (u.Armored)
        {
            if (backed.TryGetValue(u.Id, out double b) && T < b) return true; var foe = Seen.FirstOrDefault(e => Danger(e, u) && w.Clear(e.X, e.Y, u.X, u.Y, -1, -1, 1.2, 2)); bool can = foe != null && u.Def.Weapons.Any(x => x.Ap > (foe.Armored ? foe.Def.ArmorFront : 0) && Hyp(foe.X - u.X, foe.Y - u.Y) < x.Range);
            if (foe != null && !(Neu && Lead(u) && task.StartsWith("escort") && !foe.Armored && u.Ratio >= 0.6) && (u.Ratio < 0.6 || !can) && w.Rng.Next() < 0.6) { double a = Math.Atan2(u.Y - foe.Y, u.X - foe.X); Pt? p = null; for (int k = 0; k < 14 && p == null; k++) { double aa = a + w.Rng.Range(-0.7, 0.7), d = w.Rng.Range(30, 75), x = u.X + Math.Cos(aa) * d, y = u.Y + Math.Sin(aa) * d; if (x > 15 && y > 15 && x < w.Map.Width - 15 && y < w.Map.Height - 15 && w.Nav!.Pass(3, x, y) && !w.Clear(foe.X, foe.Y, x, y, -1, -1, 1.2, 1.8)) p = new(x, y); } if (p != null) { Go(u, p.X, p.Y); u.Reverse = true; backed[u.Id] = T + 14; return true; } }
            if (ne != null && !ne.Armored && en < 45 && u.Path.Count > 0 && !own.Any(o => !o.Armored && o.Def.Category == "inf" && Hyp(o.X - u.X, o.Y - u.Y) < 50)) { u.Path = new(); u.HaltUntil = T + 4; return true; }
            if (ne != null && u.Path.Count > 0 && en < u.MaxRange * 0.55 && u.Weapons.Any(x => x.Target >= 0) && w.Rng.Next() < 0.35) { u.HaltUntil = Math.Max(u.HaltUntil, T + 5); } return false;
        }
        if (u.Def.Category == "at" && ne != null && !ne.Armored && en < 70 && u.Path.Count == 0 && u.Tow is { Dead: false } && fire) { Withdraw(u); return true; }
        if (u.Def.Mobility != "foot" || Men.IsCrew(u)) return false;
        // hinter dem Panzer: dranbleiben, bis das Ziel oder der Feind nah ist oder der Panzer nicht mehr weiterfährt
        if (u.FollowId > 0)
        {
            var t = w.Get(u.FollowId); var fz = ZoneOf(task.Contains(':') ? task.Split(':')[1] : ""); bool stay = t != null && !t.Dead && !(t.Path.Count == 0 && u.FollowStill > 9) && t.State != US.Routed && en > 65 && (fz == null || Hyp(u.X - fz.Site.X, u.Y - fz.Site.Y) > 55) && !t.Ai.Task.StartsWith("withdraw") && u.FollowStill < 25; if (stay) { u.Ai.Until = Math.Max(u.Ai.Until, T + 30); return true; } u.FollowId = 0; u.CoverAt = 0; if (fz != null && fz.Owner != Side) { var p = Spot(u, fz.Site.X, fz.Site.Y, 26, fz.Site.X, fz.Site.Y, false); Go(u, p.X, p.Y); } return true;
        }
        if (task.StartsWith("attack") && u.Path.Count > 0 && en > 90 && (SturmVon(u) is not { } fs || fs.Phase == 2) && w.Rng.Next() < 0.35) { var t = own.FirstOrDefault(o => o.Armored && o.V > 0.3 && o.Path.Count > 0 && !o.Reversing && World.Tons(o.Def) > 4 && Hyp(o.X - u.X, o.Y - u.Y) < 40 && Math.Cos(AngleDiff(Math.Atan2(u.Path[^1].Y - u.Y, u.Path[^1].X - u.X), o.Heading)) > 0.6 && (o.Ai.Task.Split(':').Last() == task.Split(':').Last()) && w.Units.Count(q => q.FollowId == o.Id) < 1); if (t != null && w.OrderFollow(new[] { u }, t)) return true; }
        // überschlagend: unter Feuer in Deckung halten und schiessen, dann weiter
        if (resume.TryGetValue(u.Id, out var go)) { if (T < until.GetValueOrDefault(u.Id) || u.State == US.Pinned) return true; resume.Remove(u.Id); until[u.Id] = T + w.Rng.Range(9, 16); if (task.StartsWith("attack")) { Go(u, go.X, go.Y); u.Run = true; return true; } }
        if (task.StartsWith("attack") && !(SturmVon(u) is { Phase: 2 }) && u.Path.Count > 0 && fire && ne != null && en < 170 && T > until.GetValueOrDefault(u.Id))
        {
            var mg = Seen.FirstOrDefault(e => (IsMg(e) || UnitHoused(e)) && Hyp(e.X - u.X, e.Y - u.Y) < 210); if (mg != null && u.Smoke > 0 && T > smoked.GetValueOrDefault(u.Id) + 45) { u.Threat = Math.Atan2(mg.Y - u.Y, mg.X - u.X); if (w.OrderSmoke(new[] { u }) > 0) { smoked[u.Id] = T; u.Run = true; until[u.Id] = T + 12; return true; } }
            bool cover = w.Cover.Near(u.X, u.Y, 20).Count(ci => w.Cover.Points[ci].Occ == 0 && w.Cover.Protection(ci, ne.X, ne.Y) < 0.7) >= 4; if (cover || u.Supp > 35) { resume[u.Id] = u.Path[^1]; until[u.Id] = T + w.Rng.Range(7, 14); u.Threat = Math.Atan2(ne.Y - u.Y, ne.X - u.X); u.Path = new(); u.CoverAt = 0; return true; }
        }
        // am Ziel: Haus mit Blick zum Feind besetzen
        if ((task.StartsWith("garrison") || task.StartsWith("attack") && !(SturmVon(u) is { Phase: < 2 })) && u.Path.Count == 0 && w.UnitHouse(u) < 0 && u.Def.Category == "inf" && u.Dig == null && w.Rng.Next() < 0.25) { double hx = u.X, hy = u.Y; int best = -1; double bd = 32; for (int i = 0; i < w.Map.Houses.Count; i++) { var h = w.Map.Houses[i]; double d = Hyp(h.X - hx, h.Y - hy); if (h.Ruin || h.Kind == "barn" || h.Fire > 0 || h.Broken > 0.3 || d > bd || w.HouseCrew(i).Count > 0) continue; bd = d; best = i; } if (best >= 0 && w.OrderGarrison(new List<Unit> { u }, best)) return true; }
        return false;
    }
    /// <summary>zum Angriff: jeder Panzer nimmt eine Schützengruppe in seinen Schatten</summary>
    void PairUp(List<Unit> there)
    {
        var tanks = there.Where(t => t.Armored && t.Path.Count > 0 && World.Tons(t.Def) > 2.5).OrderByDescending(t => World.Tons(t.Def)).ToList(); var inf = there.Where(i => i.Def.Category == "inf" && !w.IsEngineer(i)).ToList(); foreach (var t in tanks) { var i = inf.OrderBy(q => Hyp(q.X - t.X, q.Y - t.Y)).FirstOrDefault(); if (i == null || Hyp(i.X - t.X, i.Y - t.Y) > 90) break; if (w.Rng.Next() > 0.8) continue; if (w.OrderFollow(new[] { i }, t)) inf.Remove(i); }
    }
    bool UnitHoused(Unit e) => !e.Armored && w.UnitHouse(e) >= 0;
    /// <summary>Bedrohte eigene Orte stützen: nächste freie Trupps hin</summary>
    void Defend(List<Unit> own)
    {
        foreach (var z in w.Map.Zones) { if (z.Owner != Side) continue; int foes = Seen.Count(e => Hyp(e.X - z.Site.X, e.Y - z.Site.Y) < 130), here = own.Count(o => o.State != US.Routed && Hyp(o.X - z.Site.X, o.Y - z.Site.Y) < 90); if (foes == 0 || here >= foes + 1) continue; var help = own.Where(o => o.State == US.Ok && !Men.IsCrew(o) && (o.Ai.Task.StartsWith("stage") || o.Ai.Task == "") && Hyp(o.X - z.Site.X, o.Y - z.Site.Y) is > 90 and < 420).OrderBy(o => Hyp(o.X - z.Site.X, o.Y - z.Site.Y)).Take(foes + 1 - here); foreach (var o in help) { o.Ai.Task = "garrison:" + z.Id; o.Ai.Until = w.Time + 80; var e = Seen.OrderBy(q => Hyp(q.X - z.Site.X, q.Y - z.Site.Y)).First(); var p = Spot(o, z.Site.X, z.Site.Y, 40, e.X, e.Y, o.Armored); Go(o, p.X, p.Y); if (o.Def.Mobility == "foot") o.Run = true; } }
    }
}
