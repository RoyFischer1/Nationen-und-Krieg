using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Mechanisierter Stoss der KI (nur 3D): Schützen sitzen auf, Panzer und Transporter fahren gemeinsam über eine Flanke, auf der die bekannten Feinde wenig sehen,
/// die Schützen sitzen gedeckt vor dem Ziel ab und greifen hinter den Panzern an. Wird die Kolonne vorher gefasst, sitzt sie sofort ab und kämpft von dort weiter.
/// </summary>
public partial class Ai
{
    class Kolonne { public Ziel G = null!; public List<int> Wagen = new(), Trupps = new(), Panzer = new(); public List<Pt> Weg = new(); public int Leg, Phase; public double At, Leg0; public bool Hart; }
    Kolonne? kol; int allein; double kolAt = 60; /** Auswertung: Kolonnen losgefahren, am Ziel abgesessen, unterwegs gefasst */ public int Mech, MechAb, MechGefasst;
    bool InKolonne(Unit u) => kol != null && (kol.Panzer.Contains(u.Id) || kol.Trupps.Contains(u.Id) || kol.Wagen.Contains(u.Id));

    void Mechanisiert(List<Unit> own)
    {
        double T = w.Time; if (kol != null) { Fahren(own); return; } if (T < kolAt || ziele.Count == 0) return; kolAt = T + 11;
        var frei = own.Where(c => c.Def.Category == "trans" && c.Def.Seats >= 5 && c.Load.Count == 0 && !trips.ContainsKey(c.Id) && c.Ratio > 0.6 && T >= c.ImmobUntil && !w.Units.Any(e => e.Side == En && e.Visible[(int)Side] && Hyp(e.X - c.X, e.Y - c.Y) < 260)).ToList(); if (frei.Count == 0) return;
        var g = ziele.Values.Where(q => T > q.Cool).OrderByDescending(q => q.Score).FirstOrDefault(); if (g == null) return; double sx = g.Z.Site.X, sy = g.Z.Site.Y;
        bool Schuetze(Unit u) => u.Def.Category == "inf" && u.Def.Mobility == "foot" && u.State == US.Ok && u.MountId == 0 && !trips.Values.Any(q => q.Unit == u.Id) && u.FollowId == 0 && !w.IsEngineer(u) && u.Dig == null && T - u.LastShotAt > 15 && u.Men.Count(Men.Able) >= Math.Max(3, u.Men.Count * 0.6) && (u.Ai.Task == "" || u.Ai.Task.StartsWith("stage:") || u.Ai.Task.StartsWith("secure") || u.Ai.Task.StartsWith("garrison:") && Wache(ZoneOf(u.Ai.Task[9..]) ?? g.Z, own) == 0) && Hyp(u.X - sx, u.Y - sy) > 260;
        // je Wagen die nächste Gruppe, die hineinpasst
        var k = new Kolonne { G = g, At = T }; var trupps = own.Where(Schuetze).ToList(); foreach (var c in frei.OrderBy(c => trupps.Count == 0 ? 0 : trupps.Min(u => Hyp(u.X - c.X, u.Y - c.Y)))) { if (k.Wagen.Count >= 4) break; var u = trupps.Where(u => !k.Trupps.Contains(u.Id) && u.Men.Count(m => m.State is SS.Ok or SS.Gone or SS.Dead) <= c.Def.Seats && w.CannotMount(u, c) == null && Hyp(u.X - c.X, u.Y - c.Y) < 300).OrderBy(u => Hyp(u.X - c.X, u.Y - c.Y)).FirstOrDefault(); if (u == null) continue; k.Wagen.Add(c.Id); k.Trupps.Add(u.Id); }
        if (k.Trupps.Count == 0) return; if (k.Trupps.Count == 1 && allein < 5 && own.Count(u => u.Def.Category == "trans") > 1) { allein++; return; } allein = 0; double cx = k.Wagen.Average(i => w.Get(i)!.X), cy = k.Wagen.Average(i => w.Get(i)!.Y); if (Hyp(cx - sx, cy - sy) < 330) return;
        var panzer = own.Where(u => u.Def.Category is "tank" or "recon" && u.Armored && u.Def.Deck == 0 && u.State == US.Ok && u.Ratio > 0.55 && T >= u.ImmobUntil && T - u.LastShotAt > 10 && !u.Ai.Task.StartsWith("escort") && !u.Ai.Task.StartsWith("attack") && Hyp(u.X - cx, u.Y - cy) < 420).OrderBy(u => (u.Def.Category == "tank" ? 0 : 150) + Hyp(u.X - cx, u.Y - cy)).Take(4).ToList();
        if (panzer.Count == 0 && k.Trupps.Count < 2) return; var kraft = k.Trupps.Select(i => w.Get(i)!).Concat(panzer).ToList(); double lage = Lage(g, kraft.Concat(own.Where(u => Auf(u, g.Z.Id) && !kraft.Contains(u))), own); if (lage < 0.95 - 0.35 * mut) return;
        k.Hart = k.Wagen.All(i => w.Get(i)!.Armored); var weg = Flanke(cx, cy, g.Z, k.Hart); if (weg == null) return; k.Weg = weg; k.Panzer = panzer.Select(u => u.Id).ToList(); kol = k; Mech++; Spur?.Invoke($"{T / 60:0.0} {Side} Kolonne nach {g.Z.Id}: {k.Trupps.Count} Trupps, {k.Panzer.Count} Panzer, Weg {string.Join(" ", weg.Select(p => $"{p.X:0},{p.Y:0}"))}");
        for (int i = 0; i < k.Wagen.Count; i++) { var u = w.Get(k.Trupps[i])!; resume.Remove(u.Id); u.Ai.Task = "mech:" + g.Z.Id; u.Ai.Until = T + 400; w.OrderMount(new[] { u }, w.Get(k.Wagen[i])!); } foreach (var u in panzer) { u.Ai.Task = "mech:" + g.Z.Id; u.Ai.Until = T + 400; u.Reverse = false; double a = w.Rng.Range(0, 6.28); var v = weg[0]; double l = Or(Hyp(v.X - cx, v.Y - cy), 1); Go(u, cx + (v.X - cx) / l * 28 + Math.Cos(a) * 12, cy + (v.Y - cy) / l * 28 + Math.Sin(a) * 12); }
    }

    /// <summary>Fahrweg links oder rechts herum: gewertet nach Einsicht der bekannten Feinde, Länge und Deckung am Absitzplatz. Ungepanzerte sitzen weiter hinten ab</summary>
    List<Pt>? Flanke(double fx, double fy, Zone z, bool hart)
    {
        double sx = z.Site.X, sy = z.Site.Y, dx = sx - fx, dy = sy - fy, l = Or(Hyp(dx, dy), 1); dx /= l; dy /= l; var foes = known.Values.Where(s => w.Time - s.T < 120).ToList(); foreach (var o in w.Map.Zones) if (o.Base?.Side == En) foes.Add(new Sicht { X = o.Site.X, Y = o.Site.Y, V = 30, Ap = 30 }); List<Pt>? best = null; double bs = 1e9;
        bool Geht(double x, double y) => x > 22 && y > 22 && x < w.Map.Width - 22 && y < w.Map.Height - 22 && w.Nav!.Pass(3, x, y) && w.Map.TerrainAt(x, y) is not (GameMap.RIVER or GameMap.BRIDGE or GameMap.FORD); double Seh(double x, double y) { double c = 0; foreach (var f in foes) { double d = Hyp(f.X - x, f.Y - y); if (d < 420 && w.Clear(f.X, f.Y, x, y, -1, -1, 1.5, 1.4)) c += (1.25 - d / 420) * (0.6 + f.V / 80); } return c; }
        for (int n = 0; n < 34; n++)
        {
            double s = n % 2 == 0 ? 1 : -1, off = w.Rng.Range(0.20, 0.62) * Math.Min(l, 620), t1 = w.Rng.Range(0.25, 0.5), t2 = w.Rng.Range(0.72, 0.98), ax = fx + dx * l * t1 - dy * off * s, ay = fy + dy * l * t1 + dx * off * s, bx = fx + dx * l * t2 - dy * off * s, by = fy + dy * l * t2 + dx * off * s; if (!Geht(ax, ay) || !Geht(bx, by)) continue;
            double r = hart ? w.Rng.Range(105, 175) : w.Rng.Range(185, 255), wa = Math.Atan2(by - sy, bx - sx) + w.Rng.Range(-0.45, 0.45), px = sx + Math.Cos(wa) * r, py = sy + Math.Sin(wa) * r; if (!Geht(px, py)) continue;
            double c = 0, len = 0; (double x, double y) q = (fx, fy); foreach (var (x, y) in new[] { (ax, ay), (bx, by), (px, py) }) { double d = Hyp(x - q.x, y - q.y); len += d; int m = Math.Max(1, (int)(d / 45)); for (int i = 1; i <= m; i++) c += Seh(q.x + (x - q.x) * i / m, q.y + (y - q.y) * i / m) * 0.45; q = (x, y); } c += Seh(px, py) * 2.2 - w.Map.VegAt(px, py) + len / 320; if (c < bs) { bs = c; best = new() { new(ax, ay), new(bx, by), new(px, py) }; }
        }
        return best;
    }

    void Fahren(List<Unit> own)
    {
        var k = kol!; double T = w.Time; var wagen = k.Wagen.Select(i => w.Get(i)).Where(u => u is { Dead: false }).Select(u => u!).ToList(); var panzer = k.Panzer.Select(i => w.Get(i)).Where(u => u is { Dead: false } && u.State != US.Routed).Select(u => u!).ToList(); void Aus(string warum) { Spur?.Invoke($"{T / 60:0.0} {Side} Kolonne Ende: {warum}"); foreach (var u in panzer) if (u.Ai.Task.StartsWith("mech")) u.Ai.Task = ""; foreach (int i in k.Trupps) if (w.Get(i) is { } u && u.Ai.Task.StartsWith("mech")) { u.Ai.Task = ""; u.MountId = 0; } foreach (var c in wagen) if (c.Load.Count > 0) w.OrderUnload(new[] { c }); kol = null; kolAt = T + 40; }
        if (wagen.Count == 0 || k.G.Z.Base?.Side != En || T - k.At > 420) { Aus("nichts mehr zu tun"); return; }
        if (k.Phase == 0)
        {
            // Aufsitzen: losgefahren wird, wenn alle sitzen oder die Zeit drängt
            int drin = wagen.Count(c => c.Load.Count > 0), offen = k.Trupps.Count(i => w.Get(i) is { } q && (q.MountId > 0 || T - k.At < 40 && q.State == US.Ok)); if (offen > 0 && T - k.At < 80)
            {
                // der Wagen holt seine Gruppe ab
                for (int i = 0; i < k.Wagen.Count; i++) if (w.Get(k.Wagen[i]) is { Load.Count: 0 } c0 && w.Get(k.Trupps[i]) is { MountId: 0 } u0 && T - k.At < 50) w.OrderMount(new[] { u0 }, c0);
                for (int i = 0; i < k.Wagen.Count; i++) if (w.Get(k.Wagen[i]) is { Load.Count: 0 } c && w.Get(k.Trupps[i]) is { MountId: > 0 } u) { double d = Hyp(u.X - c.X, u.Y - c.Y); if (d > 38 && (c.Path.Count == 0 || Hyp(c.Path[^1].X - u.X, c.Path[^1].Y - u.Y) > 30)) w.OrderMove(new[] { c }, u.X + (c.X - u.X) / d * 14, u.Y + (c.Y - u.Y) / d * 14); else if (d <= 26 && c.Path.Count > 0) w.OrderStop(new[] { c }); } return;
            } if (drin == 0) { Aus("niemand aufgesessen: " + string.Join(";", k.Trupps.Select((i, n) => w.Get(i) is { } u ? $"{u.Def.Short} {u.State} {u.Order} {(w.Get(k.Wagen[n]) is { } c ? $"{w.CannotMount(u, c)} {Hyp(u.X - c.X, u.Y - c.Y):0}m V{c.V:0.0}" : "Wagen weg")}" : "weg"))); return; } foreach (int i in k.Trupps) if (w.Get(i) is { } u) { u.MountId = 0; u.Ai.Task = ""; } for (int i = k.Wagen.Count - 1; i >= 0; i--) if (w.Get(k.Wagen[i]) is not { Load.Count: > 0 }) { k.Wagen.RemoveAt(i); k.Trupps.RemoveAt(i); } k.Phase = 1; k.Leg = -1; Weiter(k, wagen.Where(c => c.Load.Count > 0).ToList(), panzer); return;
        }
        // unterwegs gefasst: Beschuss oder Feind zu nah
        Unit? nah = null; double nd = 1e9; foreach (var e in Seen) foreach (var c in wagen) { double d = Hyp(e.X - c.X, e.Y - c.Y); if (d < nd) { nd = d; nah = e; } } bool treffer = wagen.Any(c => T - c.LastShotAt < 2.5 && (!c.Armored || c.Ratio < 0.85 || nd < 260)); var ziel = k.Weg[^1]; double rest = wagen.Average(c => Hyp(c.X - ziel.X, c.Y - ziel.Y)); bool da = k.Leg >= k.Weg.Count - 1 && (rest < 34 || T - k.Leg0 > 12 && wagen.All(c => c.V < 0.25 && c.Path.Count == 0)), gefasst = treffer || nah != null && nd < (k.Hart ? 125 : 230);
        if (da || gefasst) { Absitzen(k, own, wagen, panzer, gefasst); return; }
        if (k.Leg < k.Weg.Count - 1) { var p = k.Weg[Math.Max(0, k.Leg)]; double weit = wagen.Average(c => Hyp(c.X - p.X, c.Y - p.Y)); if (weit < 48 || T - k.Leg0 > 95) { Weiter(k, wagen, panzer); return; } }
        // Panzer vorn halten, aber nicht davonfahren lassen
        double wv = wagen.Min(c => Hyp(c.X - ziel.X, c.Y - ziel.Y)); foreach (var u in panzer) if (Hyp(u.X - ziel.X, u.Y - ziel.Y) < wv - 70) u.HaltUntil = Math.Max(u.HaltUntil, T + 2.2);
    }
    void Weiter(Kolonne k, List<Unit> wagen, List<Unit> panzer)
    {
        k.Leg++; k.Leg0 = w.Time; var p = k.Weg[k.Leg]; var v = k.Leg > 0 ? k.Weg[k.Leg - 1] : new Pt(wagen.Average(c => c.X), wagen.Average(c => c.Y)); double l = Or(Hyp(p.X - v.X, p.Y - v.Y), 1), dx = (p.X - v.X) / l, dy = (p.Y - v.Y) / l; int i = 0; foreach (var c in wagen) { double q = (i % 2 == 0 ? -1 : 1) * 7, b = 8 + i / 2 * 13; w.OrderMove(new[] { c }, p.X - dx * b - dy * q, p.Y - dy * b + dx * q); i++; } i = 0; foreach (var u in panzer) { double q = (i - (panzer.Count - 1) / 2.0) * 15; Go(u, p.X + dx * 16 - dy * q, p.Y + dy * 16 + dx * q); i++; }
    }
    void Absitzen(Kolonne k, List<Unit> own, List<Unit> wagen, List<Unit> panzer, bool gefasst)
    {
        double T = w.Time; var z = k.G.Z; if (gefasst) MechGefasst++; else MechAb++; Spur?.Invoke($"{T / 60:0.0} {Side} Kolonne sitzt ab {(gefasst ? "(gefasst)" : "am Ziel")}, noch {wagen.Average(c => Hyp(c.X - z.Site.X, c.Y - z.Site.Y)):0} m bis {z.Id}"); var bahn = new int[5]; if (own.All(u => !Stuermt(u, z.Id))) { k.G.Start = T; k.G.Peak = 0; Attacks++; Feuerschlag(z, own); }
        foreach (var u in panzer) { u.Ai.Task = "escort:" + z.Id; u.Ai.Until = T + w.Rng.Range(240, 320); Vorgehen(u, z, bahn); u.HaltUntil = Math.Max(u.HaltUntil, T + 3); }
        foreach (var c in wagen) { foreach (var u in c.Load) after.Add((u, new Trip { Unit = u.Id, Dest = new(z.Site.X + w.Rng.Range(-14, 14), z.Site.Y + w.Rng.Range(-14, 14)), Since = T, Task = "attack:" + z.Id, Until = T + 300 }, T)); w.OrderUnload(new[] { c }); }
        // wer am selben Ziel bereitsteht, greift gleichzeitig von vorn an
        var vorn = own.Where(u => u.Ai.Task == "stage:" + z.Id && u.State == US.Ok && u.Path.Count == 0).ToList(); if (vorn.Count > 0) { foreach (var u in vorn) { u.Ai.Task = (u.Armored ? "escort:" : "attack:") + z.Id; u.Ai.Until = T + w.Rng.Range(240, 320); Vorgehen(u, z, bahn); } waves.Remove(z.Id); } kol = null; kolAt = T + w.Rng.Range(35, 70);
    }
}
