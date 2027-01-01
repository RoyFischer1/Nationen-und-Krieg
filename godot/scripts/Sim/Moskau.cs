using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Karte «Vor Moskau» (nur 3D): das Waldland westlich der Stadt im Winter 1941. Fichten- und Birkenwald um verschneite Lichtungen, Strassendörfer aus Blockhäusern
/// mit dem Giebel zum Weg, Kuppelkirche, ein zugefrorener Bach und Teiche, Schneewehen an Zäunen und Waldrändern, Gürtel aus Panzerigeln quer zur Rollbahn.
/// Das Eis trägt, der Schnee bremst: siehe <see cref="Schnee"/>.
/// </summary>
public partial class GameMap
{
    public bool Winter => Opt.Ort == Schauplatz.Moskau;
    static readonly string[] Waldorte = { "Krjukowo", "Petrischtschewo", "Kamenka", "Lenino", "Snegiri", "Golowino", "Fedjukowo", "Nefjodowo", "Djutkowo", "Jerschowo", "Anino", "Gorki", "Matrjonino", "Jadromino", "Peschki", "Dubossekowo", "Schelesnjaki", "Barsuki" };
    /// <summary>gefrorener Bach und Teiche: Linie und halbe Breite</summary>
    public readonly List<(List<Pt> l, double r)> Eis = new();
    /// <summary>Abstand zum Rand des Eises, innen negativ</summary>
    public double EisDist(double x, double y) { double d = 999; foreach (var (l, r) in Eis) d = Math.Min(d, DistToPolyline(x, y, l) - r * (1 + 0.22 * Math.Sin(x * 0.11 + y * 0.07) * Math.Sin(y * 0.13 - x * 0.05))); return d; }
    /// <summary>Tempo im Schnee: auf der geräumten Strasse und auf blankem Eis wie sonst, daneben waten Männer und wühlen Räder. Für beide Seiten gleich</summary>
    public double Schnee(double x, double y, int mob, int terr) => !Winter || terr is ROAD or BRIDGE or FORD || EisDist(x, y) < 0 ? 1 : mob is 2 or 4 ? 0.78 : mob == 3 ? 0.92 : terr == TOWN ? 0.97 : 0.90;

    /// <summary>Äcker als lange Streifen unter dem Schnee; edge = Abstand zum Rain</summary>
    static Field Winterfeld(double x, double y, out double edge)
    {
        var (u, v) = Flur(x, y); double uu = u / 168 + 0.4 * FHash((int)Math.Floor(v / 174), 23); int bu = (int)Math.Floor(uu); double vv = v / 58 + FHash(bu, 13) * 0.9; int bv = (int)Math.Floor(vv); edge = Math.Min(Math.Min(uu - bu, bu + 1 - uu) * 168, Math.Min(vv - bv, bv + 1 - vv) * 58); double h = FHash(bu * 7 + 5, bv * 3 + 19); return h < 0.20 ? Field.Plough : h < 0.56 ? Field.Stubble : Field.Meadow;
    }

    public static GameMap GenerateMoskau(long seed, MapOptions opts)
    {
        var rng = new Rng(seed * 23 + 1812); const double cell = 25; double S = opts.Size; int w = Round(S / cell), h = w, n = w * h; double width = w * cell, height = h * cell, k = w / 60.0; var m = new GameMap { Opt = opts, W = w, H = h, Width = width, Height = height, Terrain = new byte[n], Elev = new float[n] }; var terrain = m.Terrain;
        var n1 = ValueNoise(rng, w, h, Math.Max(8, 15 * k)); var n2 = ValueNoise(rng, w, h, Math.Max(3, 5 * k)); var wd = ValueNoise(rng, w, h, Math.Max(5, 9 * k)); var hqL = new Pt(70, height * rng.Range(0.35, 0.65)); var hqR = new Pt(width - 70, height * rng.Range(0.35, 0.65)); m.Hq = new[] { hqL, hqR }; if (opts.Zwei) { opts.Towns = 7; m.Hq = Lager(width, height, rng); hqL = m.Hq[0]; hqR = m.Hq[1]; }
        var names = Waldorte.OrderBy(_ => rng.Next()).ToList(); double r = Math.Max(100, S * 0.085); void Add(string id, double xa, double xb, double ya, double yb) { double x = width * rng.Range(xa, xb), y = height * rng.Range(ya, yb); m.Zones.Add(new Zone { Id = id, Name = names[^1], X = x, Y = y, R = r, Site = new Pt(x, y) }); names.RemoveAt(names.Count - 1); }
        if (opts.Zwei) foreach (var (id, fx, fy) in Orte7) Add(id, fx - 0.025, fx + 0.025, fy - 0.03, fy + 0.03); else { Add("A", 0.25, 0.3, 0.3, 0.7); Add("B", 0.47, 0.53, 0.3, 0.7); Add("C", 0.7, 0.75, 0.3, 0.7); if (opts.Towns == 5) { Add("D", 0.4, 0.6, 0.1, 0.18); Add("E", 0.4, 0.6, 0.82, 0.9); } }
        var zones = m.Zones; Pt A = new(zones[0].X, zones[0].Y), B = new(zones[1].X, zones[1].Y), C = new(zones[2].X, zones[2].Y); var river = m.River;
        if (opts.River) { double rx = (A.X + B.X) / 2, amp = S * 0.045, ph = rng.Range(0, 6); for (double y = -50; y <= height + 50; y += 40) river.Add(new Pt(rx + amp * Math.Sin(y / (S * 0.17) + ph) + amp * 0.4 * Math.Sin(y / (S * 0.07)), y)); }
        var roads = m.Roads; if (opts.Zwei) roads.AddRange(Strassen7(rng, zones, m.Hq, S, height)); else
        {
            roads.Add(Wiggle(rng, new[] { hqL, new Pt(hqL.X + 60, hqL.Y), A, B, C, new Pt(hqR.X - 60, hqR.Y), hqR }, S * 0.014)); roads.Add(Wiggle(rng, new[] { new Pt(A.X, 0), A, new Pt(A.X + rng.Range(-90, 90), height) }, S * 0.022)); roads.Add(Wiggle(rng, new[] { new Pt(C.X, 0), C, new Pt(C.X + rng.Range(-90, 90), height) }, S * 0.022));
            if (opts.Towns == 5) { Pt D = new(zones[3].X, zones[3].Y), E = new(zones[4].X, zones[4].Y); roads.Add(Wiggle(rng, new[] { A, D, C }, S * 0.016)); roads.Add(Wiggle(rng, new[] { A, E, C }, S * 0.016)); roads.Add(Wiggle(rng, new[] { D, B, E }, S * 0.014)); } else roads.Add(Wiggle(rng, new[] { B, new Pt(B.X + rng.Range(-100, 100), rng.Next() < 0.5 ? 0 : height) }, S * 0.018));
        }
        foreach (var z in zones) z.Site = new Pt(z.X + rng.Range(-20, 20), z.Y + 28);
        // zugefrorener Bach von Nord nach Süd auf der Seite, auf der kein Fluss liegt, dazu Teiche vor den Dörfern
        for (int t = 0; t < 120 && m.Eis.Count == 0; t++)
        {
            double bx = (B.X + C.X) / 2 + rng.Range(-0.05, 0.05) * S, amp = S * 0.05, ph = rng.Range(0, 6); var l = new List<Pt>(); for (double y = -30; y <= height + 30; y += 18) l.Add(new Pt(bx + amp * Math.Sin(y / (S * 0.15) + ph) + amp * 0.45 * Math.Sin(y / (S * 0.055) + ph * 2), y)); if (zones.Any(z => DistToPolyline(z.X, z.Y, l) < z.R * 0.75) || m.Hq.Any(o => DistToPolyline(o.X, o.Y, l) < 110)) continue; m.Eis.Add((l, 3.4));
        }
        for (int t = 0, c = 0; t < 200 && c < (S > 1300 ? 5 : 3); t++) { var z = zones[(int)(rng.Next() * zones.Count)]; double a = rng.Range(0, 6.28), d = z.R * rng.Range(1.0, 1.4), x = z.X + Math.Cos(a) * d, y = z.Y + Math.Sin(a) * d, rr = rng.Range(9, 16), an = rng.Range(0, 3.1), L = rng.Range(8, 20); var l = new List<Pt> { new(x - Math.Cos(an) * L, y - Math.Sin(an) * L), new(x + Math.Cos(an) * L, y + Math.Sin(an) * L) }; if (x < 50 || y < 50 || x > width - 50 || y > height - 50 || m.Hq.Any(o => Hyp(o.X - x, o.Y - y) < 130) || roads.Any(q => DistToPolyline(x, y, q) < rr + L + 10) || m.EisDist(x, y) < rr + L + 30 || river.Count > 0 && DistToPolyline(x, y, river) < 110 || zones.Any(o => Hyp(o.Site.X - x, o.Site.Y - y) < rr + L + 25)) continue; m.Eis.Add((l, rr)); c++; }
        for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++)
        {
            int i = cy * w + cx; double px = (cx + 0.5) * cell, py = (cy + 0.5) * cell, e = 8 + n1[i] * 30 + n2[i] * 3.0; if (m.Eis.Count > 0) { double d = DistToPolyline(px, py, m.Eis[0].l); e -= 4.5 * System.Math.Exp(-d * d / (2 * 34 * 34)); } if (river.Count > 0) e -= Math.Max(0, 1 - DistToPolyline(px, py, river) / (S * 0.2)) * 12; foreach (var z in zones) { double dz = Hyp(px - z.X, py - z.Y), R = z.R * 1.6; if (dz < R) e = e * (0.6 + 0.4 * (dz / R)) + 5 * (1 - dz / R); } m.Elev[i] = (float)Math.Max(0, e);
        }
        // Wald: knapp ein Drittel der Karte in grossen Stücken, um Dörfer, Strassen und Lager gerodet
        double Frei(double px, double py) { double d = 1e9; foreach (var z in zones) d = Math.Min(d, Hyp(px - z.X, py - z.Y) - z.R * 1.08); foreach (var q in m.Hq) d = Math.Min(d, Hyp(px - q.X, py - q.Y) - 165); return d; }
        var wert = new double[n]; for (int i = 0; i < n; i++) { double px = (i % w + 0.5) * cell, py = (i / w + 0.5) * cell; wert[i] = Frei(px, py) < 0 ? -1 : wd[i] + 0.30 * n2[i] + (px < width * 0.06 || py < height * 0.05 || px > width * 0.94 || py > height * 0.95 ? 0.10 : 0); } double grenze = wert.OrderByDescending(q => q).ElementAt((int)(n * 0.30)); for (int i = 0; i < n; i++) if (wert[i] > grenze) terrain[i] = FOREST;
        foreach (var z in zones) { double rr = z.R * 0.8; for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++) { double px = (cx + 0.5) * cell, py = (cy + 0.5) * cell; if (Hyp(px - z.X, py - z.Y) < rr * (0.85 + 0.3 * n2[cy * w + cx])) terrain[cy * w + cx] = TOWN; } }
        for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++) { int i = cy * w + cx; double px = (cx + 0.5) * cell, py = (cy + 0.5) * cell, d = 1e9; if (m.Hq.Any(q => Hyp(px - q.X, py - q.Y) < 140)) terrain[i] = OPEN; foreach (var q in roads) d = Math.Min(d, DistToPolyline(px, py, q)); if (d < cell * 0.75) terrain[i] = ROAD; else if (d < cell * 1.3 && terrain[i] == FOREST) terrain[i] = OPEN; if (terrain[i] == FOREST && m.EisDist(px, py) < 14) terrain[i] = OPEN; if (river.Count > 0 && DistToPolyline(px, py, river) < 30) terrain[i] = d < 40 ? (py > height * 0.75 ? (byte)FORD : (byte)BRIDGE) : (byte)RIVER; }
        // Strassendörfer: Blockhäuser mit dem Giebel zum Weg, dahinter Stall, Badehaus am Bach
        var houses = m.Houses; bool Fits(double hx, double hy, double rad) => hx > 30 && hy > 30 && hx < width - 30 && hy < height - 30 && houses.All(o => Hyp(o.X - hx, o.Y - hy) > rad + Math.Max(o.W, o.H) * 0.55) && zones.All(z => Hyp(z.Site.X - hx, z.Site.Y - hy) > rad + 22) && roads.All(q => DistToPolyline(hx, hy, q) > rad + 5) && (river.Count == 0 || DistToPolyline(hx, hy, river) > 48) && m.EisDist(hx, hy) > rad + 4;
        int zi = 0; foreach (var z in zones)
        {
            double rr = z.R * 0.88; if (zi++ % 2 == 1 || zones.Count <= 3 && zi != 1) for (int t = 0; t < 60; t++) { double cx = z.X + rng.Range(-50, 50), cy = z.Y + rng.Range(-50, 50); if (Fits(cx, cy, 20)) { houses.Add(new House { X = cx, Y = cy, W = 26, H = 13, A = rng.Range(-0.2, 0.2), Kind = "church" }); break; } }
            string St() { double q = rng.Next(); return q < 0.93 ? "wood" : "brick"; }
            foreach (var rd in roads) for (int i = 0; i < rd.Count - 1; i++)
            {
                Pt a = rd[i], b = rd[i + 1]; double len = Hyp(b.X - a.X, b.Y - a.Y), ang = Math.Atan2(b.Y - a.Y, b.X - a.X); for (double d = 0; d < len; d += 17.5)
                {
                    double px = a.X + Math.Cos(ang) * d, py = a.Y + Math.Sin(ang) * d; if (Hyp(px - z.X, py - z.Y) > rr) continue; foreach (int side in new[] { -1, 1 })
                    {
                        if (rng.Next() < 0.10) continue; bool quer = rng.Next() < 0.78; double hw = rng.Range(9.5, 12.5), hh = rng.Range(6.2, 7.2), tief = quer ? hw : hh, off = tief / 2 + rng.Range(7, 9.5), nx = Math.Cos(ang + side * Math.PI / 2), ny = Math.Sin(ang + side * Math.PI / 2), hx = px + nx * off, hy = py + ny * off; if (Fits(hx, hy, Math.Max(hw, hh) * 0.52)) houses.Add(new House { X = hx, Y = hy, W = hw, H = hh, A = ang + (quer ? Math.PI / 2 : 0), Style = St(), Side = quer ? 1 : side });
                        if (rng.Next() < 0.46) { double off2 = off + tief / 2 + rng.Range(14, 20), bx = px + nx * off2, by = py + ny * off2, bw = rng.Range(9, 13), bh = rng.Range(6, 7.5); if (Hyp(bx - z.X, by - z.Y) < rr && Fits(bx, by, Math.Max(bw, bh) * 0.55)) houses.Add(new House { X = bx, Y = by, W = bw, H = bh, A = ang + rng.Range(-0.08, 0.08), Kind = "barn" }); }
                    }
                }
            }
            for (int q = 0; q < 7; q++) { double a = rng.Range(0, Math.PI * 2), d = rng.Range(0.4, 0.95) * rr, hx = z.X + Math.Cos(a) * d, hy = z.Y + Math.Sin(a) * d, hw = rng.Range(9.5, 12), hh = rng.Range(6.2, 7.0); if (Fits(hx, hy, Math.Max(hw, hh) * 0.55)) houses.Add(new House { X = hx, Y = hy, W = hw, H = hh, A = rng.Range(0, 3.1), Style = St(), Side = 1 }); }
            if (rng.Next() < 0.7) for (int t = 0; t < 60; t++) { double a = rng.Range(0, 6.28), d = z.R * rng.Range(1.0, 1.25), x = z.X + Math.Cos(a) * d, y = z.Y + Math.Sin(a) * d, an = -0.357 + (rng.Next() < 0.5 ? 0 : Math.PI / 2); if (m.Hq.Any(o => Hyp(o.X - x, o.Y - y) < 160)) continue; double ox = -Math.Sin(an) * 12, oy = Math.Cos(an) * 12; if (!Fits(x + ox, y + oy, 14) || !Fits(x - ox, y - oy, 14)) continue; foreach (int sd in new[] { -1, 1 }) houses.Add(new House { X = x + ox * sd, Y = y + oy * sd, W = 22, H = 8, A = an, Kind = "barn" }); break; }
        }
        // Forsthäuser auf den Lichtungen
        for (int i = 0, c = 0; i < 120 && c < (S > 1300 ? 5 : 3); i++) { double x = rng.Range(120, width - 120), y = rng.Range(80, height - 80); if (zones.Any(z => Hyp(z.X - x, z.Y - y) < z.R * 1.6) || m.Hq.Any(o => Hyp(o.X - x, o.Y - y) < 190) || !Fits(x, y, 14)) continue; double an = rng.Range(0, 3.1); houses.Add(new House { X = x, Y = y, W = rng.Range(9.5, 12), H = rng.Range(6.2, 7), A = an, Style = "wood", Side = 1 }); double bx = x + Math.Cos(an) * 19, by = y + Math.Sin(an) * 19; if (Fits(bx, by, 7)) houses.Add(new House { X = bx, Y = by, W = 10, H = 6.5, A = an + 0.1, Kind = "barn" }); c++; }
        foreach (var o in houses) { int ci = (int)(o.X / cell), cj = (int)(o.Y / cell); for (int j = Math.Max(0, cj - 1); j <= Math.Min(h - 1, cj + 1); j++) for (int i = Math.Max(0, ci - 1); i <= Math.Min(w - 1, ci + 1); i++) if (terrain[j * w + i] == FOREST) terrain[j * w + i] = OPEN; }
        // Zäune: Kirchmauer, Lattenzaun um Haus und Garten
        var bar = m.Barriers; bool Platz(Pt a, Pt b) { for (double t = 0; t <= 1; t += 0.125) { double qx = a.X + (b.X - a.X) * t, qy = a.Y + (b.Y - a.Y) * t; if (roads.Any(q => DistToPolyline(qx, qy, q) < 6) || m.EisDist(qx, qy) < 1) return false; if (houses.Any(o => Math.Abs((qx - o.X) * Math.Cos(o.A) + (qy - o.Y) * Math.Sin(o.A)) < o.W / 2 + 1.2 && Math.Abs(-(qx - o.X) * Math.Sin(o.A) + (qy - o.Y) * Math.Cos(o.A)) < o.H / 2 + 1.2)) return false; } return true; }
        static bool Kreuzt(Pt a, Pt b, Barrier q) { double Q(double ax, double ay, double bx, double by, double cx, double cy) => (bx - ax) * (cy - ay) - (by - ay) * (cx - ax); double s1 = Q(a.X, a.Y, b.X, b.Y, q.X0, q.Y0), s2 = Q(a.X, a.Y, b.X, b.Y, q.X1, q.Y1), s3 = Q(q.X0, q.Y0, q.X1, q.Y1, a.X, a.Y), s4 = Q(q.X0, q.Y0, q.X1, q.Y1, b.X, b.Y); return s1 * s2 < -1e-3 && s3 * s4 < -1e-3; }
        void Zaun(Pt a, Pt b, string kind) { if (Hyp(b.X - a.X, b.Y - a.Y) > 1.5 && Platz(a, b) && !bar.Any(q => Kreuzt(a, b, q))) bar.Add(new Barrier { X0 = a.X, Y0 = a.Y, X1 = b.X, Y1 = b.Y, Kind = kind }); } Pt Mix(Pt a, Pt b, double t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        foreach (var hs in houses)
        {
            hs.Hp = hs.MaxHp = hs.Kind == "church" ? 260 : hs.Kind == "barn" ? 80 : hs.Style == "brick" ? 140 : 105; double ca = Math.Cos(hs.A), sa = Math.Sin(hs.A), sd = hs.Side == 0 ? 1 : hs.Side; Pt L(double lx, double ly) => new(hs.X + lx * ca - ly * sd * sa, hs.Y + lx * sa + ly * sd * ca);
            if (hs.Kind == "church") { double W2 = hs.W / 2 + 13, H2 = hs.H / 2 + 11; var c = new[] { L(-W2, -H2), L(W2, -H2), L(W2, H2), L(-W2, H2) }; for (int i = 0; i < 4; i++) { Pt a = c[i], b = c[(i + 1) % 4]; if (i % 2 == 1) { Zaun(a, Mix(a, b, 0.4), "wall"); Zaun(Mix(a, b, 0.6), b, "wall"); } else Zaun(a, b, "wall"); } }
            else if (hs.Kind == "house") { double front = hs.H / 2 + 3, back = hs.H / 2 + rng.Range(11, 19), half = hs.W / 2 + rng.Range(2.5, 4.5); var c = new[] { L(-half, -front), L(half, -front), L(half, back), L(-half, back) }; foreach (var (a, b) in new[] { (c[1], c[2]), (c[2], c[3]), (c[3], c[0]), (c[0], Mix(c[0], c[1], 0.55)), (Mix(c[0], c[1], 0.75), c[1]) }) if (rng.Next() < 0.86) Zaun(a, b, "fence"); }
        }
        // Bäume: Conifer = Fichte oder Kiefer, sonst Birke. Bestände wechseln grossflächig, dazwischen mischt es sich
        var trees = m.Trees; for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++) if (terrain[cy * w + cx] == FOREST) { double nadel = Clamp(0.55 + 3.2 * (n1[cy * w + cx] - 0.48), 0.12, 0.92); for (int q = 0; q < 5; q++) trees.Add(new Tree { X = (cx + rng.Next()) * cell, Y = (cy + rng.Next()) * cell, R = 3.5 + rng.Next() * 3, Conifer = rng.Next() < nadel }); }
        bool Offen(double x, double y, double luft) => x > 12 && y > 12 && x < width - 12 && y < height - 12 && terrain[(int)(y / cell) * w + (int)(x / cell)] is OPEN or TOWN && roads.All(q => DistToPolyline(x, y, q) > luft) && !m.ImHaus(x, y, 3.2) && zones.All(z => Hyp(z.Site.X - x, z.Site.Y - y) > 24) && m.Hq.All(q => Hyp(q.X - x, q.Y - y) > 75) && bar.All(b => DistToPolyline(x, y, new List<Pt> { new(b.X0, b.Y0), new(b.X1, b.Y1) }) > 1.2) && m.EisDist(x, y) > 2.5 && (river.Count == 0 || DistToPolyline(x, y, river) > 44);
        // Birkenallee an der Landstrasse, Birken zwischen den Höfen, Gruppen auf den Feldern
        foreach (var rd in roads) { double acc = 0; for (int i = 0; i + 1 < rd.Count; i++) { Pt a = rd[i], b = rd[i + 1]; double L = Hyp(b.X - a.X, b.Y - a.Y), an = Math.Atan2(b.Y - a.Y, b.X - a.X); for (double d = 0; d < L; d += 9) { acc += 9; double x = a.X + Math.Cos(an) * d, y = a.Y + Math.Sin(an) * d; if (FHash((int)(acc / 90), (int)rd[0].X + 9) > 0.40) continue; foreach (int sd in new[] { -1, 1 }) { double o = 7.6 + rng.Range(-0.4, 0.4), tx = x - Math.Sin(an) * o * sd, ty = y + Math.Cos(an) * o * sd; if (rng.Next() < 0.85 && Offen(tx, ty, 6.6)) trees.Add(new Tree { X = tx, Y = ty, R = 3 + rng.Next() * 1.8 }); } } } }
        foreach (var z in zones) for (int i = 0, c = 0; i < 160 && c < 20; i++) { double a = rng.Range(0, 6.28), d = Math.Sqrt(rng.Next()) * z.R * 0.95, x = z.X + Math.Cos(a) * d, y = z.Y + Math.Sin(a) * d; if (!Offen(x, y, 7) || houses.Any(o => o.Kind == "church" && Hyp(o.X - x, o.Y - y) < 17) || trees.Any(t => Hyp(t.X - x, t.Y - y) < 4.5)) continue; c++; trees.Add(new Tree { X = x, Y = y, R = 2.8 + rng.Next() * 2, Conifer = rng.Next() < 0.25 }); }
        for (int i = 0, c = 0; i < 400 && c < 14 * (S / 1000) * (S / 1000); i++) { double x = rng.Range(30, width - 30), y = rng.Range(30, height - 30); if (!Offen(x, y, 10) || terrain[(int)(y / cell) * w + (int)(x / cell)] != OPEN) continue; c++; int z = 2 + (int)(rng.Next() * 5); bool nadel = rng.Next() < 0.4; for (int q = 0; q < z; q++) { double tx = x + rng.Range(-7, 7), ty = y + rng.Range(-7, 7); if (Offen(tx, ty, 8) && trees.All(t => Hyp(t.X - tx, t.Y - ty) > 2.2)) trees.Add(new Tree { X = tx, Y = ty, R = 2.6 + rng.Next() * 2.4, Conifer = nadel }); } }
        trees.RemoveAll(t => m.ImHaus(t.X, t.Y, 1.5) || m.EisDist(t.X, t.Y) < 1.5 || bar.Any(b => DistToPolyline(t.X, t.Y, new List<Pt> { new(b.X0, b.Y0), new(b.X1, b.Y1) }) < 0.9));
        m.Name = $"{opts.Match()} · {(S / 1000).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',')} km"; m.Code = MapCode(seed, opts); return m;
    }

    /// <summary>Winterliches Zubehör: Schneewehen, Panzerigel quer zur Rollbahn, Heuschober</summary>
    void FurnishMoskau(Rng r, Func<string, double, double, double, double, bool, bool> put)
    {
        double F() => r.Next() * Math.PI * 2; double area = Width * Height / 1.0e6;
        // Wehen: im Windschatten von Zäunen und am Waldrand, sonst lose auf den Feldern; die Kämme liegen quer zum Westwind
        void Wehe(double x, double y, double a, int n) { for (int i = 0; i < n; i++) put("wehe", x + Math.Cos(a) * (i - (n - 1) / 2.0) * 2.5, y + Math.Sin(a) * (i - (n - 1) / 2.0) * 2.5, a + r.Range(-0.15, 0.15), -1.6, true); }
        foreach (var b in Barriers.Where(b => b.Kind is "fence" or "wall").ToList()) { if (r.Next() > 0.22) continue; double L = Hyp(b.X1 - b.X0, b.Y1 - b.Y0), an = Math.Atan2(b.Y1 - b.Y0, b.X1 - b.X0), t = r.Range(0.25, 0.75), nx = -Math.Sin(an), ny = Math.Cos(an); if (nx < 0) { nx = -nx; ny = -ny; } if (L > 5) Wehe(b.X0 + (b.X1 - b.X0) * t + nx * 2.1, b.Y0 + (b.Y1 - b.Y0) * t + ny * 2.1, an, L > 9 ? 2 : 1); }
        for (int i = 0, n = 0; i < 2000 && n < 34 * area; i++) { double x = r.Range(20, Width - 20), y = r.Range(20, Height - 20); if (!Clearing(x, y, 2) || EisDist(x, y) < 3 || TerrainAt(x - 24, y) != FOREST && r.Next() > 0.25) continue; Wehe(x, y, 1.35 + r.Range(-0.3, 0.3), 2 + (int)(r.Next() * 3)); n++; }
        // zwei Reihen Panzerigel quer über die Hauptstrasse, mit einer Gasse für den eigenen Verkehr
        var rd = Roads.OrderByDescending(q => { double l = 0; for (int i = 0; i + 1 < q.Count; i++) l += Hyp(q[i + 1].X - q[i].X, q[i + 1].Y - q[i].Y); return l; }).First(); int gebaut = 0; for (int i = 0; i + 1 < rd.Count && gebaut < (Opt.Size > 1300 ? 4 : 3); i++)
        {
            Pt p = rd[i], q = rd[i + 1]; double mx = (p.X + q.X) / 2, my = (p.Y + q.Y) / 2, an = Math.Atan2(q.Y - p.Y, q.X - p.X); if (Zones.Min(z => Hyp(z.X - mx, z.Y - my) / z.R) is < 1.12 or > 2.3 || Hq.Any(o => Hyp(o.X - mx, o.Y - my) < 190) || TerrainAt(mx + 30, my) == FOREST) continue; if (Props.Any(o => o.Kind == "igel" && Hyp(o.X - mx, o.Y - my) < 130)) continue; int c = 0; double lang = r.Range(34, 58); foreach (int sd in new[] { -1, 1 }) for (double d = 8; d < lang; d += 3.1) for (int reihe = 0; reihe < 2; reihe++) { double f = reihe * 3.4 + r.Range(-0.35, 0.35) + 5 * Math.Sin(d * 0.06), o = d + reihe * 1.5; if (put("igel", mx - Math.Sin(an) * o * sd + Math.Cos(an) * f, my + Math.Cos(an) * o * sd + Math.Sin(an) * f, F(), 0.1, true)) c++; } if (c > 6) gebaut++;
        }
        for (int i = 0, n = 0; i < 900 && n < 8 * area; i++) { double x = r.Range(30, Width - 30), y = r.Range(30, Height - 30); if (FieldAt(x, y, out double e) is not (Field.Meadow or Field.Stubble) || e < 6 || !Arable(x, y) || EisDist(x, y) < 5) continue; if (put("stack", x, y, F(), 0.3, false)) n++; }
    }
}
