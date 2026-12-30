using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Lagebeurteilung der KI (nur 3D). Sie merkt sich, was sie gesehen hat, schätzt daraus Kräfteverhältnisse an jedem Ort und wägt ab:
/// Wo lohnt sich ein Angriff, reichen die Kräfte, wie viel Wagnis verlangt die Gesamtlage? Welche Waffen dabei sind, geht nur über ihren Wert
/// und ihre Wirkung gegen den bekannten Gegner ein. Es gibt keine festen Bedingungen wie «nur mit Panzern».
/// </summary>
public partial class Ai
{
    /// <summary>Stand 0.39, nur zum Vergleich in den Testgefechten</summary>
    public bool V39; /** Stand 0.42: ohne mechanisierte Kolonnen */ public bool V42; bool Klug => Neu && !V39;
    class Sicht { public double X, Y, V, T, Dick, Ap; public bool Arm; }
    class Ziel { public Zone Z = null!; public double Need, Arm, Dick, Gun, Score, Laune, LauneT = -1e9, Peak, Start = -1, Cool; }
    readonly Dictionary<int, Sicht> known = new(); readonly Dictionary<string, double> scouted = new(); readonly Dictionary<string, Ziel> ziele = new(); readonly Dictionary<int, double> salve = new(); double planAt, zuletzt, mut = 0.5, mine, foe; string schwer = "";
    /// <summary>Zähler für die Auswertung: begonnene Angriffe, davon ohne Panzer, abgebrochene</summary>
    public Action<string>? Spur; public int Attacks, OnFoot, Broken;

    static double Best(UnitDef d) { double a = 0; foreach (var q in d.Weapons) if (!q.Indirect) a = Math.Max(a, q.Ap); return a; }
    /// <summary>Kampfwert: Preis mal Zustand; Artillerie, Transport und Führung zählen im Nahkampf wenig</summary>
    static double Kraft(Unit u) { double f = u.Armored ? 0.35 + 0.65 * u.Ratio : u.Men.Count > 0 ? u.Men.Count(Men.Able) / (double)u.Men.Count : 1; if (u.State == US.Pinned) f *= 0.7; else if (u.State == US.Routed) f *= 0.15; return u.Def.Cost * f * u.Def.Category switch { "art" => 0.4, "trans" => 0.15, "fuehr" => 0.2, "log" => 0, _ => 1 }; }
    double Alt(Sicht s) => System.Math.Exp(-(w.Time - s.T) / 95);
    static bool Auf(Unit u, string zid) { string t = u.Ai.Task; return t.EndsWith(":" + zid) && (t.StartsWith("attack:") || t.StartsWith("escort:") || t.StartsWith("stage:")); }
    static bool Stuermt(Unit u, string zid) => u.Ai.Task == "attack:" + zid || u.Ai.Task == "escort:" + zid;

    /// <summary>alle 4 s: Lagebild auffrischen, Orte bewerten, laufende Angriffe prüfen</summary>
    void Planen(List<Unit> own)
    {
        if (w.Time < planAt) return; planAt = w.Time + 4; var m = w.Map; double T = w.Time;
        foreach (var e in Seen) { if (e.Def.Category == "log") continue; if (!known.TryGetValue(e.Id, out var s)) known[e.Id] = s = new Sicht { Arm = e.Armored, Dick = e.Def.ArmorFront, Ap = Best(e.Def) }; s.X = e.X; s.Y = e.Y; s.V = Kraft(e); s.T = T; }
        // Tote und Vergessenes streichen; auch wer nicht mehr dort steht, wo wir gerade hinsehen
        foreach (var (id, s) in known.ToList()) { var u = w.Get(id); if (u == null || u.Dead || T - s.T > 240) known.Remove(id); else if (T - s.T > 6 && own.Any(o => Hyp(o.X - s.X, o.Y - s.Y) < 90)) s.T -= 25; }
        mine = own.Sum(Kraft); double sicher = known.Values.Sum(s => s.V * Alt(s)); foe = Math.Max(sicher, 0.7 * mine * Math.Clamp(w.S(En).Morale / Math.Max(1, w.S(Side).Morale), 0.5, 1.4)); int nz = Math.Max(1, m.Zones.Count(z => z.Owner == En)), mz = m.Zones.Count(z => z.Owner == Side);
        foreach (var z in m.Zones) if (own.Any(o => Hyp(o.X - z.Site.X, o.Y - z.Site.Y) is var d && (d < 95 || d < 330 && o.Path.Count == 0 && w.Clear(o.X, o.Y, z.Site.X, z.Site.Y, -1, -1, 1.6, 1.6)))) scouted[z.Id] = T;
        // Wagemut: Rückstand, Zeitdruck, volle Reihen und Überlegenheit drängen zum Angriff
        double voll = w.ArmySize(Side) / Math.Max(1, w.ArmyCap); mut = Math.Clamp(0.42 + 0.10 * (nz - mz) + 0.004 * (w.S(En).Morale - w.S(Side).Morale) + 0.18 * Math.Min(1, T / 1500) + 0.35 * Math.Max(0, voll - 0.65) + 0.10 * Math.Min(1, w.S(Side).Points / 400) + 0.30 * Math.Clamp(mine / Math.Max(1, foe) - 1, -0.6, 0.8) + 0.45 * Math.Clamp((T - zuletzt - 140) / 360, 0, 1), 0.1, 1.25);
        var free = own.Where(u => !Fires(u) && u.Def.Category is "inf" or "tank" && u.State != US.Routed).ToList(); double fx = free.Count > 0 ? free.Average(u => u.X) : w.Hq(Side).X, fy = free.Count > 0 ? free.Average(u => u.Y) : w.Hq(Side).Y, ff = free.Sum(Kraft);
        foreach (var z in m.Zones)
        {
            if (z.Base?.Side != En) { ziele.Remove(z.Id); continue; } if (!ziele.TryGetValue(z.Id, out var g)) ziele[z.Id] = g = new Ziel { Z = z }; double n = 0, arm = 0, dick = 0, gun = 0, near = 1e9;
            foreach (var s in known.Values) { double d = Hyp(s.X - z.Site.X, s.Y - z.Site.Y); if (d > 260) continue; double v = s.V * Alt(s) * (d < 130 ? 1 : 1 - 0.7 * (d - 130) / 130); n += v * 1.15; if (s.Arm) { arm += v; dick += v * s.Dick; } else gun = Math.Max(gun, s.Ap * Alt(s)); }
            // was wir nicht sehen, nehmen wir an: ein Anteil der vermuteten Restkräfte, mehr, je länger niemand hingesehen hat
            double blind = 1 - System.Math.Exp(-(T - scouted.GetValueOrDefault(z.Id, -200)) / 90); g.Need = Math.Max(18, n + blind * 0.45 * Math.Max(0, foe - sicher) / nz + blind * 12); g.Arm = arm; g.Dick = arm > 0 ? dick / arm : 0; g.Gun = gun;
            foreach (var o in m.Zones) if (o.Owner == Side) near = Math.Min(near, Hyp(o.Site.X - z.Site.X, o.Site.Y - z.Site.Y)); near = Math.Min(near, Hyp(fx - z.Site.X, fy - z.Site.Y)); if (T > g.LauneT) { g.LauneT = T + w.Rng.Range(120, 240); g.Laune = w.Rng.Range(-0.35, 0.35); }
            double quer = 0; foreach (var s in known.Values) { double d = Hyp(s.X - z.Site.X, s.Y - z.Site.Y); if (d < 200) continue; double lx = z.Site.X - fx, ly = z.Site.Y - fy, l2 = Math.Max(1, lx * lx + ly * ly), t = Math.Clamp(((s.X - fx) * lx + (s.Y - fy) * ly) / l2, 0.1, 1); if (Hyp(fx + lx * t - s.X, fy + ly * t - s.Y) < 110) quer += s.V * Alt(s); }
            bool frisch = z.Base.TakenAt is double ta && T - ta < 100; g.Score = 1.5 * Math.Min(1.6, ff / g.Need / 1.4) - near / 650 - 0.6 * Math.Min(1.5, quer / Math.Max(40, ff)) + (z.Id == schwer ? 0.35 : 0) + (own.Any(u => Stuermt(u, z.Id)) ? 0.5 : 0) + (frisch ? 0.5 : 0) + g.Laune - (T < g.Cool ? 1.1 : 0);
        }
        if (Spur != null) foreach (var g in ziele.Values) Spur($"{T / 60:0.0} {Side} {g.Z.Id} Need {g.Need:0} Arm {g.Arm:0} Score {g.Score:0.0} mut {mut:0.00} mine {mine:0} foe {foe:0} Angriff {own.Where(u => Stuermt(u, g.Z.Id)).Sum(Kraft):0} stage {own.Where(u => u.Ai.Task == "stage:" + g.Z.Id).Sum(Kraft):0} Lage {Lage(g, own.Where(u => Auf(u, g.Z.Id)), own):0.00}");
        if (own.Any(u => u.Ai.Task.StartsWith("attack:") || u.Ai.Task.StartsWith("escort:"))) zuletzt = T; // wer lange nur wartet, wird ungeduldig
        schwer = ziele.Count == 0 ? "" : ziele.Values.OrderByDescending(g => g.Score).First().Z.Id; foreach (var g in ziele.Values) Pruefen(g, own);
        foreach (var (id, t) in salve.ToList()) if (T > t) { salve.Remove(id); if (w.Get(id) is { Order: OT.Fire } u) w.OrderStop(new[] { u }); }
    }

    /// <summary>Verhältnis eigener Angriffskräfte zum erwarteten Widerstand; fehlt die Wirkung gegen Panzer, zählt es weniger</summary>
    double Lage(Ziel g, IEnumerable<Unit> force, List<Unit> own)
    {
        double s = 0, at = 0; foreach (var u in force) { double k = Kraft(u); if (u.Armored && g.Gun * 0.95 > u.Def.ArmorFront) k *= 0.78; s += k; double ap = Best(u.Def); if (ap * 1.05 >= g.Dick * 0.8 && ap > 14) at += k; else if (u.Def.Charges > 0) at += k * 0.45; }
        foreach (var u in own) if (u.Ai.Task == "support:" + g.Z.Id && u.Path.Count == 0) { double k = Kraft(u) * 0.6; s += k; if (Best(u.Def) >= g.Dick * 0.8 && g.Dick > 0) at += k; } foreach (var u in own) if (u.Def.Category == "art" && Hyp(u.X - g.Z.Site.X, u.Y - g.Z.Site.Y) < u.MaxRange * 0.95) s += Kraft(u) * 0.35;
        if (g.Arm > 15 && at < g.Arm * 0.7) s *= 0.5 + 0.5 * at / (g.Arm * 0.7); return s / g.Need;
    }
    /// <summary>Wohin mit dieser Einheit? Gute Ziele zuerst; ist eines ausreichend besetzt, öffnet sich eine zweite Stossrichtung</summary>
    Zone? Wahl(Unit u, List<Unit> own)
    {
        Zone? best = null; double bs = -1e9; foreach (var g in ziele.Values) { double da = 0; foreach (var o in own) if (o != u && Auf(o, g.Z.Id)) da += Kraft(o); double satt = da / g.Need, s = g.Score - 1.1 * Math.Max(0, satt - 1.7) - Hyp(u.X - g.Z.Site.X, u.Y - g.Z.Site.Y) / 700 + (satt is > 0.05 and < 1.5 ? 0.35 : 0) + (Auf(u, g.Z.Id) ? 0.3 : 0); if (s > bs) { bs = s; best = g.Z; } } return best;
    }
    /// <summary>Reicht es? Verlangt wird umso weniger, je mehr die Lage drängt und je länger die Truppe schon wartet</summary>
    bool Bereit(string zid, List<Unit> own, List<Unit> there, List<Unit> group, double waited)
    {
        if (there.Count == 0 || !ziele.TryGetValue(zid, out var g)) return false; var vorn = own.Where(u => Stuermt(u, zid)).ToList(); double soll = Math.Max(0.52, 1.40 - 0.75 * mut - waited / 110 * 0.45), da = Lage(g, there.Concat(vorn), own); if (there.Count < 2 && vorn.Count == 0 && da < 1.8) return waited > 90 && da > 1;
        if (Fuehrt)
        {
            // örtliche Überlegenheit abwarten statt immer wieder mit zu wenig anzurennen; erst langes Warten senkt den Anspruch
            soll = Math.Max(0.85, 1.55 - 0.55 * mut - 0.35 * Math.Clamp((waited - 60) / 200, 0, 1)); int alle = group.Count; if (da >= soll && (there.Count >= alle * 0.7 || waited > 40 || da > soll * 1.4)) return true; return waited > 300 && da > 0.7;
        }
        Spur?.Invoke($"{w.Time / 60:0.0} {Side} bereit {zid} da {there.Count}/{group.Count} Lage {da:0.00} soll {soll:0.00} wartet {waited:0}"); if (da >= soll && (waited > 6 || da > soll * 1.3)) return true; var nah = group.Where(u => Hyp(u.X - there[0].X, u.Y - there[0].Y) < 190).ToList(); return waited > 20 && nah.Count > there.Count && Lage(g, nah.Concat(vorn), own) >= soll * 1.1 || waited > 150 && da > 0.45 || waited > 210;
    }
    /// <summary>Bereitstellung: gedeckt vor den bekannten Feinden, nicht immer aus derselben Richtung</summary>
    Pt Sammeln(Zone z, List<Unit> own, double r0 = 215, double r1 = 380)
    {
        var inf = own.Where(u => u.Def.Category is "inf" or "tank" && u.State != US.Routed && !u.Ai.Task.StartsWith("garrison")).ToList(); var hq = w.Hq(Side); double cx = inf.Count > 0 ? inf.Average(u => u.X) : hq.X, cy = inf.Count > 0 ? inf.Average(u => u.Y) : hq.Y, mid = Math.Atan2(cy * 0.6 + hq.Y * 0.4 - z.Site.Y, cx * 0.6 + hq.X * 0.4 - z.Site.X); var foes = known.Values.Where(s => w.Time - s.T < 90 && Hyp(s.X - z.Site.X, s.Y - z.Site.Y) < 420).OrderByDescending(s => s.T).Take(6).ToList();
        Pt best = new(z.Site.X + Math.Cos(mid) * r0, z.Site.Y + Math.Sin(mid) * r0); double bs = -1e9; double vorliebe = w.Rng.Range(-1, 1);
        for (int k = 0; k < 26; k++)
        {
            double o = w.Rng.Range(-1.25, 1.25), a = mid + o, d = w.Rng.Range(r0, r1), x = z.Site.X + Math.Cos(a) * d, y = z.Site.Y + Math.Sin(a) * d; if (x < 20 || y < 20 || x > w.Map.Width - 20 || y > w.Map.Height - 20 || !w.Nav!.Pass(3, x, y)) continue; int t = w.Map.TerrainAt(x, y); if (t is GameMap.RIVER or GameMap.BRIDGE or GameMap.FORD) continue;
            double s = (t == GameMap.FOREST ? 0.9 : t == GameMap.ROAD ? -0.6 : 0) + w.Map.VegAt(x, y) * 0.5 - Hyp(cx - x, cy - y) / 420 + 0.35 * o * vorliebe; if (!w.Clear(z.Site.X, z.Site.Y, x, y, -1, -1, 2.0, 1.2)) s += 1.3; foreach (var f in foes) { double q = Hyp(f.X - x, f.Y - y); if (q < 170) s -= 3; else if (q < 380 && w.Clear(f.X, f.Y, x, y, -1, -1, 1.4, 1.2)) s -= 1.1; } if (s > bs) { bs = s; best = new(x, y); }
        }
        return best;
    }
    /// <summary>Angriffsweg: aus mehreren Umwegen der, auf dem die bekannten Feinde am wenigsten sehen; jeder Trupp meidet die Bahn der anderen</summary>
    void Vorgehen(Unit u, Zone z, int[] bahn)
    {
        double sx = z.Site.X, sy = z.Site.Y, dx = sx - u.X, dy = sy - u.Y, l = Or(Hyp(dx, dy), 1); dx /= l; dy /= l; var goal = u.Armored ? Spot(u, sx - dx * 45, sy - dy * 45, 40, sx, sy, true) : Spot(u, sx, sy, 24, sx + dx * 80, sy + dy * 80, false); if (l < 100) { Go(u, goal.X, goal.Y); return; }
        var foes = known.Values.Where(s => w.Time - s.T < 70 && Hyp(s.X - sx, s.Y - sy) < 300).OrderBy(s => Hyp(s.X - sx, s.Y - sy)).Take(5).ToList(); int bi = 2; double bs = 1e9; Pt? bv = null; double back = Math.Min(l * 0.45, 110);
        for (int k = 0; k < 5; k++)
        {
            double o = (k - 2) * Math.Min(75, l * 0.32) + w.Rng.Range(-12, 12), vx = sx - dx * back - dy * o, vy = sy - dy * back + dx * o; if (vx < 15 || vy < 15 || vx > w.Map.Width - 15 || vy > w.Map.Height - 15 || k != 2 && !w.Nav!.Pass(u.Armored ? 3 : 0, vx, vy)) continue; double c = bahn[k] * 0.9 + Math.Abs(o) / 90;
            for (int part = 0; part < 2; part++) { double ax = part == 0 ? u.X : vx, ay = part == 0 ? u.Y : vy, bx = part == 0 ? vx : sx, by = part == 0 ? vy : sy, dl = Hyp(bx - ax, by - ay); for (double q = 18; q < dl - 25; q += 36) { double x = ax + (bx - ax) * q / dl, y = ay + (by - ay) * q / dl; c -= w.Map.VegAt(x, y) * 0.25; if (w.Map.TerrainAt(x, y) == GameMap.FOREST) c -= 0.25; foreach (var f in foes) { double d = Hyp(f.X - x, f.Y - y); if (d < 320 && w.Clear(f.X, f.Y, x, y, -1, -1, 1.4, 1.1)) c += (u.Armored ? 0.25 + (f.Ap * 0.95 > u.Def.ArmorFront ? 0.8 : 0) : 0.55) * (1.2 - d / 400); } } } if (c < bs) { bs = c; bi = k; bv = new(vx, vy); }
        }
        bahn[bi]++; if (bi == 2 || bv == null) Go(u, goal.X, goal.Y); else GoVia(u, bv, goal);
    }
    /// <summary>Angriff beginnen: Artillerie und Granatwerfer decken bekannte Stellungen ein, dann gehen die Trupps los</summary>
    void Beginnen(Zone z, List<Unit> there, List<Unit> own)
    {
        if (!ziele.TryGetValue(z.Id, out var g)) return; if (own.All(u => !Stuermt(u, z.Id))) { g.Start = w.Time; g.Peak = 0; Attacks++; if (!there.Any(u => u.Armored)) OnFoot++; if (!Fuehrt) Feuerschlag(z, own); }
        if (Fuehrt) { Aufreihen(z, there, own); return; }
        var bahn = new int[5]; bool tanks = there.Any(Lead); foreach (var u in there.OrderByDescending(q => Lead(q) ? Dick(q) : -1)) { u.Ai.Until = w.Time + w.Rng.Range(260, 340); u.Ai.Task = (u.Armored ? "escort:" : "attack:") + z.Id; Vorgehen(u, z, bahn); if (tanks && u.Def.Category == "inf" && u.Path.Count > 0) { resume[u.Id] = u.Path[^1]; until[u.Id] = w.Time + w.Rng.Range(4, 9); u.Path = new(); } } PairUp(there);
    }
    readonly Dictionary<int, double> stoss = new();
    /// <summary>Kräfteverhältnis im Umkreis dieser Einheit</summary>
    double Nahlage(Unit u, List<Unit> own) { double a = 0, b = 0; foreach (var o in own) if (Hyp(o.X - u.X, o.Y - u.Y) < 130) a += Kraft(o); foreach (var e in Seen) if (Hyp(e.X - u.X, e.Y - u.Y) < 175) b += Kraft(e); return a / Math.Max(12, b); }
    /// <summary>
    /// Den Angriff zu Ende bringen: wer liegen blieb, springt weiter, sobald die Lage es zulässt. Am Ort wird gesäubert, denn erobert ist er erst, wenn dort niemand mehr verteidigt
    /// </summary>
    void Nachstossen(Unit u, List<Unit> own)
    {
        if (SturmVon(u) is { } sv && (sv.Phase < 2 || Hyp(u.X - sv.Z.Site.X, u.Y - sv.Z.Site.Y) > 85)) return; double T = w.Time; if (u.Armored || u.Path.Count > 0 || u.State != US.Ok || u.FollowId > 0 || resume.ContainsKey(u.Id) || u.Def.Category is not ("inf" or "recon") || T < stoss.GetValueOrDefault(u.Id)) return; var z = ZoneOf(u.Ai.Task.Split(':')[1]); if (z == null) return; double sx = z.Site.X, sy = z.Site.Y, me = Hyp(u.X - sx, u.Y - sy), lok = Nahlage(u, own);
        Unit? f = null; double fd = 1e9; foreach (var e in Seen) { double d = Hyp(e.X - sx, e.Y - sy); if (d < 78 && d + Hyp(e.X - u.X, e.Y - u.Y) * 0.5 < fd && (!e.Armored || u.Def.Charges > 0)) { fd = d + Hyp(e.X - u.X, e.Y - u.Y) * 0.5; f = e; } }
        if (me > 30 && (f == null || me > 85))
        {
            if (lok < 0.75 && T - u.LastShotAt < 8 && me > 60) { stoss[u.Id] = T + w.Rng.Range(8, 16); if (w.Rng.Next() > mut * 0.35) return; } var p = Spot(u, sx, sy, 22, 2 * sx - u.X, 2 * sy - u.Y, false); Go(u, p.X, p.Y); u.Run = me < 110 || T - u.LastShotAt < 8; stoss[u.Id] = T + w.Rng.Range(9, 15); return;
        }
        if (f != null && lok > 0.6 - 0.2 * mut) { double a = Math.Atan2(u.Y - f.Y, u.X - f.X) + w.Rng.Range(-0.7, 0.7), d = f.Armored ? 8 : 13; var p = Spot(u, f.X + Math.Cos(a) * d, f.Y + Math.Sin(a) * d, 9, f.X, f.Y, false); if (Hyp(p.X - u.X, p.Y - u.Y) > 6) { Go(u, p.X, p.Y); u.Run = true; } stoss[u.Id] = T + w.Rng.Range(7, 13); return; }
        // niemand zu sehen, der Ort fällt aber nicht: ein Trupp sucht die Umgebung ab, die anderen bleiben am Stützpunkt
        if (me <= 30 && T - scouted.GetValueOrDefault("such" + z.Id) > 9 && z.Base is { Capture: 0 } && own.Count(o => Stuermt(o, z.Id) && Hyp(o.X - sx, o.Y - sy) < 30) > 1) { scouted["such" + z.Id] = T; var k = known.Values.Where(s => T - s.T < 60 && Hyp(s.X - sx, s.Y - sy) < 78).OrderBy(s => Hyp(s.X - u.X, s.Y - u.Y)).FirstOrDefault(); double a = w.Rng.Range(0, 6.28), d = w.Rng.Range(35, 52); Go(u, k?.X ?? sx + Math.Cos(a) * d, k?.Y ?? sy + Math.Sin(a) * d); stoss[u.Id] = T + 12; }
    }
    void Feuerschlag(Zone z, List<Unit> own)
    {
        var tubes = own.Where(u => u.Indirect && u.Order == OT.None && u.Path.Count == 0 && !u.Limbered && u.Mobile() == false && u.Weapons.Any(q => q.W.Indirect && q.Ammo > 6)).ToList(); if (tubes.Count == 0) return; var goals = known.Values.Where(s => !s.Arm && w.Time - s.T < 100 && Hyp(s.X - z.Site.X, s.Y - z.Site.Y) < 170).OrderByDescending(s => s.V * Alt(s)).ToList(); if (goals.Count == 0) { if (w.Rng.Next() < 0.5) return; goals.Add(new Sicht { X = z.Site.X + w.Rng.Range(-25, 25), Y = z.Site.Y + w.Rng.Range(-25, 25) }); }
        int i = 0; foreach (var u in tubes) { var s = goals[i++ % goals.Count]; double d = Hyp(s.X - u.X, s.Y - u.Y); if (!u.Weapons.Any(q => q.W.Indirect && d < q.W.Range * 0.98 && d > q.W.MinRange) || own.Any(o => Hyp(o.X - s.X, o.Y - s.Y) < 75)) continue; w.OrderFire(new[] { u }, s.X + w.Rng.Range(-8, 8), s.Y + w.Rng.Range(-8, 8)); salve[u.Id] = w.Time + w.Rng.Range(28, 45); }
    }
    /// <summary>Läuft der Angriff schief, wird er abgebrochen, bevor alles verloren ist; danach versucht es die KI anderswo oder anders</summary>
    void Pruefen(Ziel g, List<Unit> own)
    {
        var at = own.Where(u => Stuermt(u, g.Z.Id) && u.State != US.Routed).ToList(); if (at.Count == 0) { g.Start = -1; g.Peak = 0; return; } double f = at.Sum(Kraft); g.Peak = Math.Max(g.Peak, f); double wehr = known.Values.Where(s => w.Time - s.T < 40 && Hyp(s.X - g.Z.Site.X, s.Y - g.Z.Site.Y) < 230).Sum(s => s.V);
        bool fest = g.Start >= 0 && (Fuehrt && sturm.TryGetValue(g.Z.Id, out var sf) ? sf.Phase == 2 && w.Time - sf.Seit > 75 || w.Time - sf.Start > 260 && sf.Phase < 2 : w.Time - g.Start > 140) && Lage(g, at, own) < 0.50 && at.All(u => Hyp(u.X - g.Z.Site.X, u.Y - g.Z.Site.Y) > 70);
        if (g.Start < 0 || w.Time - g.Start < 30 || !fest && (f > g.Peak * (0.50 - 0.22 * Math.Min(1, mut)) || f > wehr * 0.8)) return; Abbrechen(g, own, at, f, wehr, fest);
    }
    void Abbrechen(Ziel g, List<Unit> own, List<Unit> at, double f, double wehr, bool fest)
    {
        Broken++; Spur?.Invoke($"STURM {w.Time / 60:0.0} {Side} {g.Z.Id} ABBRUCH fest {fest} Kraft {f:0} von {g.Peak:0}, Wehr {wehr:0}, nächster {at.Min(u => Hyp(u.X - g.Z.Site.X, u.Y - g.Z.Site.Y)):0} m, Phase {(sturm.TryGetValue(g.Z.Id, out var ss) ? ss.Phase : -1)}"); sturm.Remove(g.Z.Id); g.Cool = w.Time + w.Rng.Range(70, 120); g.Start = -1; g.Peak = 0; var p = Sammeln(g.Z, own, 270, 380); waves[g.Z.Id] = new Wave { At = p };
        foreach (var u in at) { if (Hyp(u.X - g.Z.Site.X, u.Y - g.Z.Site.Y) < 42 && u.State == US.Ok) continue; resume.Remove(u.Id); u.FollowId = 0; if (u.Smoke > 0 && w.Time - u.LastShotAt < 8 && w.Rng.Next() < 0.5) w.OrderSmoke(new[] { u }); u.Ai.Task = "stage:" + g.Z.Id; u.Ai.Until = w.Time + 60; double a = w.Rng.Range(0, 6.28), d = w.Rng.Range(5, 32); u.Reverse = u.Armored && Hyp(p.X - u.X, p.Y - u.Y) < 170; Go(u, p.X + Math.Cos(a) * d, p.Y + Math.Sin(a) * d); if (u.Def.Mobility == "foot") u.Run = true; }
    }
    /// <summary>Auftrag für Schützen und Panzer: laufenden Angriff in der Nähe nähren, sonst zur Bereitstellung</summary>
    bool Einsetzen(Unit u, List<Unit> own)
    {
        var z = Wahl(u, own); if (z == null) return false; double d = Hyp(u.X - z.Site.X, u.Y - z.Site.Y); var g = ziele[z.Id]; bool laeuft = own.Any(o => o != u && Stuermt(o, z.Id)); u.Reverse = false; u.Ai.Dug = false;
        // in einen schon rollenden Sturm geht niemand einzeln nach; Verstärkung sammelt sich und kommt als zweite Welle
        bool spaet = Fuehrt && sturm.TryGetValue(z.Id, out var ls) && ls.Phase > 1 && d > 170;
        if (laeuft && !spaet && d < 430 && Lage(g, own.Where(o => Stuermt(o, z.Id)).Append(u), own) > 0.65 || d < 260 && Lage(g, new[] { u }, own) > 1.6) { if (!laeuft) { g.Start = w.Time; g.Peak = 0; Attacks++; if (!u.Armored) OnFoot++; } u.Ai.Task = (u.Armored ? "escort:" : "attack:") + z.Id; u.Ai.Until = w.Time + w.Rng.Range(220, 300); if (Fuehrt) Aufreihen(z, new List<Unit> { u }, own); else Vorgehen(u, z, new int[5]); return true; }
        if (!waves.TryGetValue(z.Id, out var wave)) waves[z.Id] = wave = new Wave { At = Sammeln(z, own) }; u.Ai.Task = "stage:" + z.Id; u.Ai.Until = w.Time + 200; double a1 = w.Rng.Range(0, 6.28), d1 = w.Rng.Range(5, 35); Go(u, wave.At.X + Math.Cos(a1) * d1, wave.At.Y + Math.Sin(a1) * d1); u.Ai.Until = w.Time + 90 + Rest(u) / (u.Armored ? 2 : 1.2); return true;
    }
    /// <summary>Angeschlagen heisst nicht nutzlos: Ein beschädigter Panzer schiesst aus einer Stellung weiter, ein Trupp ohne Aussicht auf Ersatz kämpft weiter</summary>
    bool Trotzdem(Unit u)
    {
        if (u.Armored) return u.Def.Deck == 0 && w.Time - u.LastShotAt > 7 && (u.Ai.Task.StartsWith("cover") || u.Ai.Task.StartsWith("support") || u.Ai.Task == ""); return w.S(Side).Men < 3 && u.Men.Count(Men.Able) > 2;
    }
    /// <summary>Besatzung eines Ortes nach Bedrohung statt nach fester Zahl</summary>
    int Wache(Zone z, List<Unit> own)
    {
        double v = 0; foreach (var s in known.Values) { double d = Hyp(s.X - z.Site.X, s.Y - z.Site.Y); if (d < 280 && w.Time - s.T < 60) v += s.V * Alt(s) * (d < 160 ? 1 : 0.5); } int guns = own.Count(o => o.Ai.Task == "cover:" + z.Id); var e = w.Hq(En); bool vorn = !w.Map.Zones.Any(o => o != z && o.Owner == Side && Hyp(o.Site.X - e.X, o.Site.Y - e.Y) < Hyp(z.Site.X - e.X, z.Site.Y - e.Y)); double soll = v * 0.85 + (vorn ? 30 : 0) - guns * 16; return soll <= 4 ? 0 : (int)Math.Clamp(Math.Ceiling(soll / 36), 1, 5);
    }
    /// <summary>Bedrohter Ort: so viel Kraft heranholen, wie der Gegner dort hat, auch Panzer, zuerst aus der Nähe</summary>
    void Halten(List<Unit> own)
    {
        foreach (var z in w.Map.Zones)
        {
            if (z.Owner != Side) continue; double feind = 0; Unit? naechster = null; double nd = 1e9; foreach (var e in Seen) { double d = Hyp(e.X - z.Site.X, e.Y - z.Site.Y); if (d < 165) { feind += Kraft(e); if (d < nd) { nd = d; naechster = e; } } } if (naechster == null) continue; double hier = 0; foreach (var o in own) if (Hyp(o.X - z.Site.X, o.Y - z.Site.Y) < 100 || (o.Ai.Task == "garrison:" + z.Id && o.Path.Count > 0)) hier += Kraft(o); if (hier >= feind * 1.05) continue;
            foreach (var o in own.Where(o => o.State == US.Ok && !Men.IsCrew(o) && o.Def.Category is "inf" or "tank" && (o.Ai.Task == "" || o.Ai.Task.StartsWith("stage") || o.Ai.Task.StartsWith("garrison") && o.Ai.Task != "garrison:" + z.Id && Wache(ZoneOf(o.Ai.Task[9..]) ?? z, own) == 0) && Hyp(o.X - z.Site.X, o.Y - z.Site.Y) is > 90 and < 460).OrderBy(o => Hyp(o.X - z.Site.X, o.Y - z.Site.Y)).ToList())
            {
                if (hier >= feind * 1.15) break; hier += Kraft(o); o.Ai.Task = "garrison:" + z.Id; o.Ai.Until = w.Time + 80; var p = Spot(o, z.Site.X, z.Site.Y, 45, naechster.X, naechster.Y, o.Armored); Go(o, p.X, p.Y); if (o.Def.Mobility == "foot") o.Run = true;
            }
        }
    }
    /// <summary>Herrenlose Orte: Truppen voraus, damit die Pioniere bauen können und der Gegner nicht</summary>
    bool Sichern(Unit u, List<Unit> own)
    {
        var e = w.Hq(En); foreach (var z in w.Map.Zones.Where(z => z.Owner == null && z.Base?.Side != En).OrderBy(z => Hyp(z.Site.X - u.X, z.Site.Y - u.Y)))
        {
            double da = 0, v = 0; foreach (var o in own) if (o != u && o.Ai.Task == "secure:" + z.Id) da += Kraft(o); foreach (var s in known.Values) if (Hyp(s.X - z.Site.X, s.Y - z.Site.Y) < 230) v += s.V * Alt(s); if (da > 45 + v * 1.1) continue;
            double tx = z.Site.X + (e.X - z.Site.X) * 0.3, ty = z.Site.Y + (e.Y - z.Site.Y) * 0.3, l = Or(Hyp(tx - z.Site.X, ty - z.Site.Y), 1); var p = Spot(u, z.Site.X + (tx - z.Site.X) / l * 25, z.Site.Y + (ty - z.Site.Y) / l * 25, 42, tx, ty, u.Armored); u.Ai.Task = "secure:" + z.Id; u.Ai.Until = w.Time + w.Rng.Range(90, 140); u.Ai.Dug = false; if (Hyp(p.X - u.X, p.Y - u.Y) > 20) { Go(u, p.X, p.Y); if (u.Def.Mobility == "foot" && known.Count == 0) u.Run = true; } return true;
        }
        return false;
    }
    /// <summary>Zwei Spähtrupps genügen; weitere kämpfen mit: gepanzerte aus der Stellung, die übrigen im Angriff</summary>
    bool Vorhut(Unit u, List<Unit> own, List<Zone> held)
    {
        if (u.Ai.Task == "scout" || own.Count(o => o.Ai.Task == "scout") < 2) return Spaehen(u); if (!u.Armored) return Einsetzen(u, own); Emplace(u, own, held, ZoneOf(schwer)); return true;
    }
    /// <summary>Einkauf nach Lage: Sturmtruppen und Panzer für den Angriff, Pak nach dem Anteil gegnerischer Panzer, Unterstützung, solange genug Schützen da sind</summary>
    Dictionary<string, double> Bedarf()
    {
        double all = 1, arm = 0, gun = 0; foreach (var s in known.Values) { double v = s.V * Math.Max(0.3, Alt(s)); all += v; if (s.Arm) arm += v; else if (s.Ap > 25) gun += v; } double pa = Math.Min(0.6, arm / all), pg = Math.Min(0.4, gun / all); return new() { ["inf"] = 0.46, ["sup"] = 0.13, ["at"] = 0.05 + 0.16 * pa, ["recon"] = 0.04, ["tank"] = 0.24 - 0.22 * pg, ["art"] = 0.07 + 0.08 * pg, ["log"] = 0, ["fuehr"] = 0.02, ["trans"] = V42 ? 0.05 : 0.11 };
    }
    /// <summary>Aufklärung: dorthin schauen, wo das Lagebild am ältesten ist, am ehesten beim Angriffsziel</summary>
    bool Spaehen(Unit u)
    {
        if (ziele.Count == 0) return false; var g = ziele.Values.OrderByDescending(q => Math.Min(240, w.Time - scouted.GetValueOrDefault(q.Z.Id, -200)) / 150 + q.Score * 0.7 - Hyp(u.X - q.Z.Site.X, u.Y - q.Z.Site.Y) / 500 + w.Rng.Range(0, 0.5)).First(); var c = Sammeln(g.Z, new List<Unit> { u }, 150, 235); var p = Spot(u, c.X, c.Y, 45, g.Z.Site.X, g.Z.Site.Y, true); u.Ai.Task = "scout"; u.Ai.Until = w.Time + w.Rng.Range(60, 110); if (Hyp(p.X - u.X, p.Y - u.Y) > 25) Go(u, p.X, p.Y); return true;
    }
}
