using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Feuerstellungen der KI (nur 3D): Pak, Flak, schwere Waffen und Selbstfahrlafetten suchen einmal gründlich eine Stellung mit weitem Schussfeld und halten sie.
/// Gewechselt wird nur, wenn die Front weitergerückt ist, wenn die Stellung nichts mehr bewirkt oder wenn sie vor dem Überrennen steht.
/// </summary>
public partial class Ai
{
    /// <summary>Stand 0.44, nur zum Vergleich in den Testgefechten</summary>
    public bool V44;
    class Stellung { public Pt P = null!; public string Ort = ""; public bool Angriff; public double Seit, Da = -1, Front; }
    readonly Dictionary<int, Stellung> stellung = new();
    /// <summary>wie weit wir vorn stehen: Abstand unseres vordersten Ortes zum gegnerischen Hauptquartier</summary>
    double Front() { var e = w.Hq(En); double d = Hyp(w.Hq(Side).X - e.X, w.Hq(Side).Y - e.Y); foreach (var z in w.Map.Zones) if (z.Owner == Side) d = Math.Min(d, Hyp(z.Site.X - e.X, z.Site.Y - e.Y)); return d; }
    /// <summary>Schussfeld: Anteil der freien Sichtlinien in einem Fächer von 130 Grad zum Feind, nahe und weite Punkte</summary>
    double Schussfeld(Unit u, double x, double y, double tx, double ty)
    {
        double R = Reach(u), a = Math.Atan2(ty - y, tx - x), hoch = u.Def.Deck > 0 || u.Armored ? 1.9 : 1.0, s = 0, n = 0; for (int i = -3; i <= 3; i++) { double b = a + i * 0.36; bool frei = true; foreach (double q in new[] { 0.25, 0.5, 0.8 }) { double d = Math.Min(R, 520) * q, g = (i == 0 ? 1.5 : 1) * (q > 0.6 ? 0.8 : 1), px = x + Math.Cos(b) * d, py = y + Math.Sin(b) * d; if (px < 5 || py < 5 || px > w.Map.Width - 5 || py > w.Map.Height - 5) continue; n += g; if (frei = frei && w.Clear(x, y, px, py, -1, -1, hoch, 1.4)) s += g; } } return n > 0 ? s / n : 0;
    }
    /// <summary>bewirkt das Geschütz von hier aus noch etwas? Anmarschwege, Angriffsziel oder bekannte Feinde in Reichweite und Sicht</summary>
    string? Nutzen(Unit u, List<Zone> held, Zone? target)
    {
        double R = Reach(u), hoch = u.Def.Deck > 0 || u.Armored ? 1.9 : 1.0; bool Trifft(double x, double y, double k) => Hyp(x - u.X, y - u.Y) is var d && d < R * k && (u.Indirect ? d > 90 : w.Clear(u.X, u.Y, x, y, -1, -1, hoch, 1.4));
        var e = w.Hq(En); foreach (var z in held.OrderBy(z => Hyp(z.Site.X - e.X, z.Site.Y - e.Y)).Take(2)) { int n = 0; foreach (var p in Approach(z)) if (Trifft(p.X, p.Y, 0.95)) n++; if (n >= (u.Indirect ? 1 : 2)) return "cover:" + z.Id; }
        if (target != null) foreach (var p in Approach(target)) if (Trifft(p.X, p.Y, 0.92)) return "support:" + target.Id;
        foreach (var k in known.Values) if (w.Time - k.T < 60 && Trifft(k.X, k.Y, 0.95)) return u.Ai.Task.Contains(':') ? u.Ai.Task : "cover:" + (held.OrderBy(z => Hyp(z.Site.X - u.X, z.Site.Y - u.Y)).FirstOrDefault()?.Id ?? target?.Id ?? ""); return null;
    }
    /// <summary>Stellung beziehen oder halten</summary>
    void Beziehen(Unit u, List<Unit> own, List<Zone> held, Zone? target)
    {
        double T = w.Time, R = Reach(u); var rng = w.Rng; u.Reverse = false; if (stellung.Count > 60) foreach (int id in stellung.Keys.ToList()) if (w.Get(id) is null or { Dead: true }) stellung.Remove(id);
        double front = Front(); if (stellung.TryGetValue(u.Id, out var st))
        {
            double weg = Hyp(st.P.X - u.X, st.P.Y - u.Y); if (u.Path.Count > 0 && weg > 14) { u.Ai.Until = T + 20; return; }
            if (weg < 30 && st.Da < 0) st.Da = T; bool vor = st.Front - front > 90; string? nutz = Nutzen(u, held, target); if (nutz != null && T - u.LastFired > 60 && T - Math.Max(st.Seit, st.Da) > 45 && Abseits(u.X, u.Y) > 1.2) nutz = null;
            // die Front ist weitergerückt: nachziehen, sobald hier nichts mehr zu tun ist oder der Abstand die halbe Schussweite übersteigt
            double hin = held.Count > 0 ? held.Min(z => Hyp(z.Site.X - u.X, z.Site.Y - u.Y) + Hyp(z.Site.X - w.Hq(En).X, z.Site.Y - w.Hq(En).Y) * 0.001) : 1e9; bool ruhig = T - u.LastShotAt > 15 && T - u.LastFired > 25, jung = T - Math.Max(st.Seit, st.Da) < 60;
            if (weg < 30 && !(vor && ruhig && (nutz == null || hin > R * 0.6)) && (nutz != null || !ruhig || jung)) { if (nutz != null) u.Ai.Task = nutz; else if (!Valid(u)) u.Ai.Task = "hold"; u.Ai.Until = T + rng.Range(18, 30); return; }
            // unterwegs verlorener Auftrag: weiter zur gewählten Stellung, solange der Ort noch gilt
            if (weg >= 30 && T - st.Seit < 260 && ZoneOf(st.Ort) is { } so && (st.Angriff ? so.Base?.Side == En : so.Owner == Side) && !known.Values.Any(k => !k.Arm && T - k.T < 60 && Hyp(k.X - st.P.X, k.Y - st.P.Y) < 90)) { u.Ai.Task = (st.Angriff ? "support:" : "cover:") + st.Ort; Go(u, st.P.X, st.P.Y); u.Ai.Until = T + 25; return; }
        }
        var hq = w.Hq(Side); var e = w.Hq(En); var foes = known.Values.Where(k => T - k.T < 90).Select(k => new Pt(k.X, k.Y)).ToList(); foreach (var z in w.Map.Zones) if (z.Base?.Side == En) foes.Add(z.Site); bool los = target != null && own.Any(o => Stuermt(o, target.Id)); bool zug = u.Mobile() || u.Def.Mobility != "towed";
        var jobs = new List<(Zone z, bool attack, double k)>(); foreach (var z in held.OrderBy(z => Hyp(z.Site.X - e.X, z.Site.Y - e.Y)).Take(2)) { int there = own.Count(o => o != u && o.Ai.Task == "cover:" + z.Id), threat = foes.Count(f => Hyp(f.X - z.Site.X, f.Y - z.Site.Y) < 260); bool vorn = jobs.Count == 0; if (!vorn && threat == 0 && there > 0) continue; jobs.Add((z, false, (vorn ? 2.4 : 0.6) + Math.Min(3, threat) * 0.5 - there * 0.8)); }
        // mit dem Angriff vor gehen bewegliche Waffen; gezogene nur, wenn der eigene Ort schon gedeckt ist
        if (target != null) { int there = own.Count(o => o != u && o.Ai.Task == "support:" + target.Id), deckt = own.Count(o => o != u && Fires(o) && o.Ai.Task.StartsWith("cover:")); bool wave = los || waves.ContainsKey(target.Id); if (zug || held.Count == 0 || deckt >= 1 && wave) jobs.Add((target, true, (wave ? 2.2 : 1.0) + (u.Mobile() ? 0.7 : 0) - there * 0.7)); }
        if (jobs.Count == 0) { u.Ai.Task = "hold"; u.Ai.Until = T + 40; return; }
        int nk = u.Def.Mobility == "towed" ? 4 : u.Armored ? 3 : 0; var tmp = new List<int>(); var top = new List<(double q, double x, double y, (Zone z, bool attack, double k) j, List<int> seen)>();
        foreach (var j in jobs)
        {
            var way = Approach(j.z); double back = Math.Atan2(hq.Y - j.z.Site.Y, hq.X - j.z.Site.X); int n = jobs.Count > 2 ? 26 : 36; for (int k = 0; k < n; k++)
            {
                double a = back + rng.Range(-1.35, 1.35), d = j.attack ? u.Indirect ? rng.Range(230, Math.Min(480, R * 0.8)) : rng.Range(Math.Min(130, R * 0.36), Math.Min(380, R * 0.70)) : rng.Range(15, Math.Min(170, R * 0.5)), x = j.z.Site.X + Math.Cos(a) * d, y = j.z.Site.Y + Math.Sin(a) * d;
                if (x < 15 || y < 15 || x > w.Map.Width - 15 || y > w.Map.Height - 15 || !w.Nav!.Pass(nk, x, y) || w.Map.TerrainAt(x, y) is GameMap.RIVER or GameMap.BRIDGE or GameMap.FORD) continue; double q = j.k + Rate(u, x, y, j.z, way, j.attack, foes, tmp) - Hyp(x - u.X, y - u.Y) / (u.Mobile() ? 700 : 330); top.Add((q, x, y, j, tmp.Select(i => i + w.Map.Zones.IndexOf(j.z) * 100).ToList()));
            }
        }
        if (top.Count == 0) { u.Ai.Until = T + 15; return; } double bs = -1e9; var best = top[0]; foreach (var c in top.OrderByDescending(c => c.q).Take(u.Indirect ? 1 : 9)) { var ziel = c.j.attack ? c.j.z.Site : new Pt(c.j.z.Site.X + (e.X - c.j.z.Site.X) * 0.35, c.j.z.Site.Y + (e.Y - c.j.z.Site.Y) * 0.35); double q = c.q + (u.Indirect ? 0 : 3.2 * Schussfeld(u, c.x, c.y, ziel.X, ziel.Y)); if (q > bs) { bs = q; best = c; } }
        stellung[u.Id] = new Stellung { P = new(best.x, best.y), Ort = best.j.z.Id, Angriff = best.j.attack, Seit = T, Front = front }; u.Ai.Task = (best.j.attack ? "support:" : "cover:") + best.j.z.Id; blick[u.Id] = best.seen; u.Ai.Dug = false; u.Ai.Until = T + 25; Wechsel++; if (Hyp(best.x - u.X, best.y - u.Y) > 14) Go(u, best.x, best.y);
    }
    /// <summary>Wie sehr ein Platz im Abseits liegt: am Kartenrand, weit weg von jedem Ort oder ohne eigene Schützen und eigenen Ort in der Nähe; 0 = mitten im Geschehen</summary>
    double Abseits(double x, double y, Zone? z = null)
    {
        double Rand(double a, double b) => Math.Min(Math.Min(a, b), Math.Min(w.Map.Width - a, w.Map.Height - b)); double grenze = z == null ? 120 : Math.Min(120, Rand(z.Site.X, z.Site.Y) * 0.6), s = 3 * Math.Max(0, 1 - Rand(x, y) / Math.Max(20, grenze)), ort = 1e9, wir = Hyp(w.Hq(Side).X - x, w.Hq(Side).Y - y); ort = Math.Min(ort, wir);
        foreach (var q in w.Map.Zones) { double d = Hyp(q.Site.X - x, q.Site.Y - y); ort = Math.Min(ort, d); if (q.Owner == Side) wir = Math.Min(wir, d); } foreach (var o in w.Units) if (o.Side == Side && o.Def.Category == "inf") wir = Math.Min(wir, Hyp((o.Ai.Dest?.X ?? o.X) - x, (o.Ai.Dest?.Y ?? o.Y) - y));
        return s + Math.Min(3, Math.Max(0, ort - 250) / 70) + Math.Min(3, Math.Max(0, wir - 190) / 70);
    }
    /// <summary>Wer steht und kein Ziel hat, dreht sich dorthin, woher der Feind kommt: zuletzt gemeldeter Gegner, Anmarschweg vor dem eigenen Ort, Angriffsziel, sonst der nächste gegnerische Ort</summary>
    void Hinschauen(Unit u)
    {
        if (u.Path.Count > 0 || u.Order is OT.Attack or OT.Fire || u.Def.Mobility == "foot" && !Men.IsCrew(u) || u.State == US.Routed) return; foreach (var q in u.Weapons) if (q.Target >= 0) return;
        double T = w.Time, bd = 700, tx = 0, ty = 0; bool da = false; foreach (var k in known.Values) if (T - k.T < 100 && Hyp(k.X - u.X, k.Y - u.Y) is var d && d < bd) { bd = d; tx = k.X; ty = k.Y; da = true; }
        if (!da && u.Ai.Task.Contains(':') && ZoneOf(u.Ai.Task[(u.Ai.Task.IndexOf(':') + 1)..]) is { } z)
        {
            if (z.Owner != Side) { if (Hyp(z.Site.X - u.X, z.Site.Y - u.Y) > 45) { tx = z.Site.X; ty = z.Site.Y; da = true; } }
            else { double n = 0; foreach (var p in Approach(z)) if (Hyp(p.X - z.Site.X, p.Y - z.Site.Y) > 100 && Hyp(p.X - u.X, p.Y - u.Y) > 60) { double g = w.Clear(u.X, u.Y, p.X, p.Y, -1, -1, 1.6, 1.4) ? 3 : 1; tx += p.X * g; ty += p.Y * g; n += g; } if (n > 0) { tx /= n; ty /= n; da = Hyp(tx - u.X, ty - u.Y) > 40; } }
        }
        if (!da) { bd = Hyp(w.Hq(En).X - u.X, w.Hq(En).Y - u.Y); tx = w.Hq(En).X; ty = w.Hq(En).Y; foreach (var q in w.Map.Zones) if (q.Owner == En && Hyp(q.Site.X - u.X, q.Site.Y - u.Y) is var d && d < bd && d > 40) { bd = d; tx = q.Site.X; ty = q.Site.Y; } }
        double a = Math.Atan2(ty - u.Y, tx - u.X); if (Math.Abs(AngleDiff(a, u.Face ?? (u.Def.Mobility == "foot" ? u.Threat : u.Heading))) > 0.4) u.Face = a;
    }
    /// <summary>Zähler für die Auswertung: bezogene Stellungen</summary>
    public int Wechsel;
}
