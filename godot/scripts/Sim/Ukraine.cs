using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Karte Ukraine (nur 3D), verwandt mit der Polenkarte, aber weiter und offener: grosse Kolchosschläge mit Weizen, Sonnenblumen und Schwarzerde statt schmaler Streifen,
/// lange Strassendörfer aus gekalkten Lehmhäusern unter Strohwalmen, Kuppelkirche, Bockwindmühlen, Pappelreihen und Windschutzstreifen. Wald gibt es kaum;
/// Deckung geben die Balken (flache, grasige Schluchten), die hohen Kulturen und die Dorfränder.
/// </summary>
public partial class GameMap
{
    static readonly string[] Doerfer = { "Werba", "Pidwyssoke", "Kopenkuwata", "Selena Brama", "Oserna", "Myrohoschtscha", "Leschniw", "Kosyn", "Stremiltsche", "Smyha", "Ptytscha", "Legedsyne", "Teplyk", "Krasnopilka", "Korytno", "Ternuwatka", "Babanka", "Rohi" };
    /// <summary>Verlauf der Schluchten</summary>
    public readonly List<List<Pt>> Balki = new();
    /// <summary>nächste Schlucht: Abstand zur Mitte</summary>
    public double BalkaDist(double x, double y) { double d = 999; foreach (var b in Balki) d = Math.Min(d, DistToPolyline(x, y, b)); return d; }

    // ------------------------------------------------------------ Schläge

    const double SU_ = 176, SV_ = 124;
    /// <summary>Feldkoordinaten längs und quer zur Furche (gleiche Richtung wie auf der Polenkarte)</summary>
    static (double u, double v) Flur(double x, double y) => (x * 0.94 - y * 0.35, x * 0.35 + y * 0.94);
    static Pt Karte(double u, double v) => new((0.94 * u + 0.35 * v) / 1.0061, (-0.35 * u + 0.94 * v) / 1.0061);
    /// <summary>grosse Schläge, durch Feldwege getrennt; edge = Abstand zum Weg</summary>
    Field Schlag(double x, double y, out double edge)
    {
        var (u, v) = Flur(x, y); double uu = u / SU_ + 0.35 * FHash((int)Math.Floor(v / (SV_ * 3)), 71); int bu = (int)Math.Floor(uu); double vv = v / SV_ + FHash(bu, 7) * 0.8; int bv = (int)Math.Floor(vv); edge = Math.Min(Math.Min(uu - bu, bu + 1 - uu) * SU_, Math.Min(vv - bv, bv + 1 - vv) * SV_);
        if (Hofland(x, y)) return Field.Meadow; double h = FHash(bu * 3 + 11, bv * 5 + 3); return h < 0.30 ? Field.Weizen : h < 0.46 ? Field.Sonne : h < 0.60 ? Field.Stubble : h < 0.77 ? Field.Plough : Field.Meadow;
    }

    /// <summary>nach dem Ordnen der Zäune: kein Baum steht in einer Linie</summary>
    public void BaeumeFrei() { if (Steppe || Winter) Trees.RemoveAll(t => Barriers.Any(b => DistToPolyline(t.X, t.Y, new List<Pt> { new(b.X0, b.Y0), new(b.X1, b.Y1) }) < 0.8)); }
    bool[]? hofland;
    /// <summary>Haus, Hof und Garten samt Umschwung: hier liegt kein Acker</summary>
    public bool Hofland(double x, double y)
    {
        if (!Steppe) return false; if (hofland == null) { var g = new bool[W * 8 * H * 8]; void Rund(double hx, double hy, double a, double lw, double lh) { double c = Math.Cos(a), s = Math.Sin(a), R = Hyp(lw, lh) / 2 + 1; for (int j = Math.Max(0, (int)((hy - R) * 8 / Cell)); j <= Math.Min(H * 8 - 1, (hy + R) * 8 / Cell); j++) for (int i = Math.Max(0, (int)((hx - R) * 8 / Cell)); i <= Math.Min(W * 8 - 1, (hx + R) * 8 / Cell); i++) { double dx = (i + 0.5) * Cell / 8 - hx, dy = (j + 0.5) * Cell / 8 - hy; if (Math.Abs(dx * c + dy * s) < lw / 2 && Math.Abs(-dx * s + dy * c) < lh / 2) g[j * W * 8 + i] = true; } } foreach (var o in Houses) { double mehr = o.Kind == "barn" && o.W > 20 ? 34 : 17; Rund(o.X, o.Y, o.A, o.W + mehr, o.H + mehr); } foreach (var q in Yards) Rund(q.X, q.Y, q.A, q.W + 9, q.H + 9); for (int j = 0; j < H * 8; j++) for (int i = 0; i < W * 8; i++) { double x0 = (i + 0.5) * Cell / 8, y0 = (j + 0.5) * Cell / 8; if (BalkaDist(x0, y0) < 27 + 4 * Math.Sin(x0 * 0.06) * Math.Sin(y0 * 0.05 + 1)) { g[j * W * 8 + i] = true; continue; } foreach (var z in Zones) { double d = Hyp(x0 - z.X, y0 - z.Y) / z.R; if (d < 0.86 + 0.07 * Math.Sin(Math.Atan2(y0 - z.Y, x0 - z.X) * 5 + z.X)) g[j * W * 8 + i] = true; } } hofland = g; }
        int cx = (int)(x * 8 / Cell), cy = (int)(y * 8 / Cell); return cx >= 0 && cy >= 0 && cx < W * 8 && cy < H * 8 && hofland[cy * W * 8 + cx];
    }

    public static GameMap GenerateSteppe(long seed, MapOptions opts)
    {
        var rng = new Rng(seed * 17 + 1942); const double cell = 25; double S = opts.Size; int w = Round(S / cell), h = w, n = w * h; double width = w * cell, height = h * cell, k = w / 60.0; var m = new GameMap { Opt = opts, W = w, H = h, Width = width, Height = height, Terrain = new byte[n], Elev = new float[n] }; var terrain = m.Terrain;
        var n1 = ValueNoise(rng, w, h, Math.Max(8, 17 * k)); var n2 = ValueNoise(rng, w, h, Math.Max(3, 5 * k)); var hqL = new Pt(70, height * rng.Range(0.35, 0.65)); var hqR = new Pt(width - 70, height * rng.Range(0.35, 0.65)); m.Hq = new[] { hqL, hqR }; if (opts.Zwei) { opts.Towns = 7; m.Hq = Lager(width, height, rng); hqL = m.Hq[0]; hqR = m.Hq[1]; }
        var names = Doerfer.OrderBy(_ => rng.Next()).ToList(); double r = Math.Max(100, S * 0.085); void Add(string id, double xa, double xb, double ya, double yb) { double x = width * rng.Range(xa, xb), y = height * rng.Range(ya, yb); m.Zones.Add(new Zone { Id = id, Name = names[^1], X = x, Y = y, R = r, Site = new Pt(x, y) }); names.RemoveAt(names.Count - 1); }
        if (opts.Zwei) foreach (var (id, fx, fy) in Orte7) Add(id, fx - 0.025, fx + 0.025, fy - 0.03, fy + 0.03); else { Add("A", 0.25, 0.3, 0.3, 0.7); Add("B", 0.47, 0.53, 0.3, 0.7); Add("C", 0.7, 0.75, 0.3, 0.7); if (opts.Towns == 5) { Add("D", 0.4, 0.6, 0.1, 0.18); Add("E", 0.4, 0.6, 0.82, 0.9); } }
        var zones = m.Zones; Pt A = new(zones[0].X, zones[0].Y), B = new(zones[1].X, zones[1].Y), C = new(zones[2].X, zones[2].Y); var river = m.River;
        if (opts.River) { double rx = (A.X + B.X) / 2, amp = S * 0.045, ph = rng.Range(0, 6); for (double y = -50; y <= height + 50; y += 40) river.Add(new Pt(rx + amp * Math.Sin(y / (S * 0.17) + ph) + amp * 0.4 * Math.Sin(y / (S * 0.07)), y)); }
        // unbefestigte Landstrassen
        var roads = m.Roads; if (opts.Zwei) roads.AddRange(Strassen7(rng, zones, m.Hq, S, height)); else
        {
            roads.Add(Wiggle(rng, new[] { hqL, new Pt(hqL.X + 60, hqL.Y), A, B, C, new Pt(hqR.X - 60, hqR.Y), hqR }, S * 0.016)); roads.Add(Wiggle(rng, new[] { new Pt(A.X, 0), A, new Pt(A.X + rng.Range(-90, 90), height) }, S * 0.02)); roads.Add(Wiggle(rng, new[] { new Pt(C.X, 0), C, new Pt(C.X + rng.Range(-90, 90), height) }, S * 0.02));
            if (opts.Towns == 5) { Pt D = new(zones[3].X, zones[3].Y), E = new(zones[4].X, zones[4].Y); roads.Add(Wiggle(rng, new[] { A, D, C }, S * 0.016)); roads.Add(Wiggle(rng, new[] { A, E, C }, S * 0.016)); roads.Add(Wiggle(rng, new[] { D, B, E }, S * 0.014)); } else roads.Add(Wiggle(rng, new[] { B, new Pt(B.X + rng.Range(-100, 100), rng.Next() < 0.5 ? 0 : height) }, S * 0.018));
        }
        foreach (var z in zones) z.Site = new Pt(z.X + rng.Range(-20, 20), z.Y + 28);
        // Schluchten: laufen von einem Kartenrand herein und verzweigen sich, meiden die Dörfer
        int soll = S > 1300 ? 4 : 3; for (int t = 0; t < 200 && m.Balki.Count < soll; t++)
        {
            bool oben = rng.Next() < 0.5; double x = rng.Range(0.14, 0.86) * width, y = oben ? -20 : height + 20, a = (oben ? 1 : -1) * Math.PI / 2 + rng.Range(-0.35, 0.35), L = rng.Range(0.24, 0.46) * height, dreh = rng.Range(-0.35, 0.35); var p = new List<Pt> { new(x, y) }; for (double d = 0; d < L; d += 28) { a += dreh * 0.10 + rng.Range(-0.20, 0.20); x += Math.Cos(a) * 28; y += Math.Sin(a) * 28; p.Add(new Pt(x, y)); }
            bool Schlecht(List<Pt> q) => q.Any(o => o.X < 25 || o.X > width - 25) || zones.Any(z => DistToPolyline(z.X, z.Y, q) < z.R * 0.9 + 26) || m.Hq.Any(o => DistToPolyline(o.X, o.Y, q) < 135) || river.Count > 0 && q.Any(o => DistToPolyline(o.X, o.Y, river) < 95); if (Schlecht(p) || m.Balki.Any(b => p.Any(o => DistToPolyline(o.X, o.Y, b) < 130))) continue; m.Balki.Add(p);
            int j = p.Count / 2 + (int)(rng.Next() * 3); if (j < p.Count - 1) { double a2 = Math.Atan2(p[j].Y - p[j - 1].Y, p[j].X - p[j - 1].X) + (rng.Next() < 0.5 ? 0.9 : -0.9); double qx = p[j].X, qy = p[j].Y; var q = new List<Pt> { p[j] }; for (int i = 0; i < 4 + (int)(rng.Next() * 3); i++) { a2 += rng.Range(-0.2, 0.2); qx += Math.Cos(a2) * 26; qy += Math.Sin(a2) * 26; q.Add(new Pt(qx, qy)); } if (!Schlecht(q)) m.Balki.Add(q); }
            if (m.Balki.Count > soll) soll++;
        }
        for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++)
        {
            int i = cy * w + cx; double px = (cx + 0.5) * cell, py = (cy + 0.5) * cell, e = 9 + n1[i] * 25 + n2[i] * 2.6, rd = 99; foreach (var q in roads) rd = Math.Min(rd, DistToPolyline(px, py, q)); double steg = 0.30 + 0.70 * Clamp((rd - 12) / 40, 0, 1);
            foreach (var b in m.Balki) { double d = DistToPolyline(px, py, b), ende = Hyp(px - b[^1].X, py - b[^1].Y), tief = 9.0 * Clamp(ende / 110, 0.15, 1); e = Math.Min(e, e - tief * steg * System.Math.Exp(-d * d / (2 * 17 * 17))); }
            if (river.Count > 0) e -= Math.Max(0, 1 - DistToPolyline(px, py, river) / (S * 0.2)) * 12; foreach (var z in zones) { double dz = Hyp(px - z.X, py - z.Y), R = z.R * 1.6; if (dz < R) e = e * (0.6 + 0.4 * (dz / R)) + 5 * (1 - dz / R); } m.Elev[i] = (float)Math.Max(0, e);
        }
        // Gehölz nur in den Schluchten, am Wasser und als kleine Haine
        void Hain(double x, double y, double rr) { for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++) { double px = (cx + 0.5) * cell, py = (cy + 0.5) * cell; if (Hyp(px - x, py - y) < rr * (0.75 + 0.5 * n2[cy * w + cx])) terrain[cy * w + cx] = FOREST; } }
        foreach (var b in m.Balki) for (int i = 1; i < b.Count; i++) if (rng.Next() < 0.30) Hain(b[i].X, b[i].Y, rng.Range(16, 34)); for (int i = 0, c = 0; i < 80 && c < (S > 1300 ? 6 : 4); i++) { double x = rng.Range(0.1, 0.9) * width, y = rng.Range(0.06, 0.94) * height; if (zones.Any(z => Hyp(z.X - x, z.Y - y) < z.R + 60) || m.Hq.Any(o => Hyp(o.X - x, o.Y - y) < 170)) continue; Hain(x, y, rng.Range(30, 62)); c++; }
        foreach (var z in zones) { double rr = z.R * 0.8; for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++) { double px = (cx + 0.5) * cell, py = (cy + 0.5) * cell; if (Hyp(px - z.X, py - z.Y) < rr * (0.85 + 0.3 * n2[cy * w + cx])) terrain[cy * w + cx] = TOWN; } }
        for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++) { int i = cy * w + cx; double px = (cx + 0.5) * cell, py = (cy + 0.5) * cell, d = 1e9; if (m.Hq.Any(q => Hyp(px - q.X, py - q.Y) < 140)) terrain[i] = OPEN; foreach (var q in roads) d = Math.Min(d, DistToPolyline(px, py, q)); if (d < cell * 0.75) terrain[i] = ROAD; else if (d < cell * 1.5 && terrain[i] == FOREST) terrain[i] = OPEN; if (river.Count > 0 && DistToPolyline(px, py, river) < 30) terrain[i] = d < 40 ? (py > height * 0.75 ? (byte)FORD : (byte)BRIDGE) : (byte)RIVER; }
        // Strassendörfer: ein Haus am andern, Giebel oder Traufe zur Strasse, dahinter Stall und langer Garten
        var houses = m.Houses; bool Fits(double hx, double hy, double rad) => houses.All(o => Hyp(o.X - hx, o.Y - hy) > rad + Math.Max(o.W, o.H) * 0.55) && zones.All(z => Hyp(z.Site.X - hx, z.Site.Y - hy) > rad + 22) && roads.All(q => DistToPolyline(hx, hy, q) > rad + 5) && (river.Count == 0 || DistToPolyline(hx, hy, river) > 48) && m.BalkaDist(hx, hy) > 46;
        foreach (var z in zones)
        {
            double rr = z.R * 0.86; for (int t = 0; t < 60; t++) { double cx = z.X + rng.Range(-50, 50), cy = z.Y + rng.Range(-50, 50); if (Fits(cx, cy, 20)) { houses.Add(new House { X = cx, Y = cy, W = 26, H = 13, A = rng.Range(-0.2, 0.2), Kind = "church" }); break; } }
            string St() { double q = rng.Next(); return q < 0.84 ? "thatch" : q < 0.92 ? "wood" : "brick"; }
            foreach (var rd in roads) for (int i = 0; i < rd.Count - 1; i++)
            {
                Pt a = rd[i], b = rd[i + 1]; double len = Hyp(b.X - a.X, b.Y - a.Y), ang = Math.Atan2(b.Y - a.Y, b.X - a.X); for (double d = 0; d < len; d += 21)
                {
                    double px = a.X + Math.Cos(ang) * d, py = a.Y + Math.Sin(ang) * d; if (Hyp(px - z.X, py - z.Y) > rr) continue; foreach (int side in new[] { -1, 1 })
                    {
                        if (rng.Next() < 0.10) continue; bool quer = rng.Next() < 0.3; double hw = rng.Range(10.5, 14), hh = rng.Range(6.4, 7.6), tief = quer ? hw : hh, off = tief / 2 + rng.Range(7, 10), nx = Math.Cos(ang + side * Math.PI / 2), ny = Math.Sin(ang + side * Math.PI / 2), hx = px + nx * off, hy = py + ny * off; if (Fits(hx, hy, Math.Max(hw, hh) * 0.54)) houses.Add(new House { X = hx, Y = hy, W = hw, H = hh, A = ang + (quer ? Math.PI / 2 : 0), Style = St(), Side = quer ? 1 : side });
                        if (rng.Next() < 0.42) { double off2 = off + tief / 2 + rng.Range(15, 22), bx = px + nx * off2, by = py + ny * off2, bw = rng.Range(12, 16), bh = rng.Range(6.5, 8); if (Hyp(bx - z.X, by - z.Y) < rr && Fits(bx, by, Math.Max(bw, bh) * 0.55)) houses.Add(new House { X = bx, Y = by, W = bw, H = bh, A = ang + rng.Range(-0.08, 0.08), Kind = "barn" }); }
                    }
                }
            }
            for (int q = 0; q < 8; q++) { double a = rng.Range(0, Math.PI * 2), d = rng.Range(0.4, 0.95) * rr, hx = z.X + Math.Cos(a) * d, hy = z.Y + Math.Sin(a) * d, hw = rng.Range(10.5, 13.5), hh = rng.Range(6.4, 7.4); if (Fits(hx, hy, Math.Max(hw, hh) * 0.55)) houses.Add(new House { X = hx, Y = hy, W = hw, H = hh, A = rng.Range(0, 3.1), Style = St(), Side = 1 }); }
            // Kolchoshof vor dem Dorf: zwei lange Ställe um einen Hof
            for (int t = 0; t < 60; t++) { double a = rng.Range(0, 6.28), d = z.R * rng.Range(1.05, 1.35), x = z.X + Math.Cos(a) * d, y = z.Y + Math.Sin(a) * d, an = -0.357 + (rng.Next() < 0.5 ? 0 : Math.PI / 2); if (x < 60 || y < 60 || x > width - 60 || y > height - 60 || m.Hq.Any(o => Hyp(o.X - x, o.Y - y) < 160) || m.BalkaDist(x, y) < 55) continue; double ox = -Math.Sin(an) * 13, oy = Math.Cos(an) * 13; if (!Fits(x + ox, y + oy, 15) || !Fits(x - ox, y - oy, 15)) continue; foreach (int sd in new[] { -1, 1 }) houses.Add(new House { X = x + ox * sd, Y = y + oy * sd, W = 24, H = 8.5, A = an, Kind = "barn" }); break; }
        }
        // einzelne Gehöfte draussen
        for (int i = 0, c = 0; i < 80 && c < (S > 1300 ? 4 : 2); i++) { double x = rng.Range(120, width - 120), y = rng.Range(80, height - 80); if (zones.Any(z => Hyp(z.X - x, z.Y - y) < z.R * 1.7) || m.Hq.Any(o => Hyp(o.X - x, o.Y - y) < 190) || m.BalkaDist(x, y) < 50 || !Fits(x, y, 14)) continue; houses.Add(new House { X = x, Y = y, W = rng.Range(10.5, 13), H = rng.Range(6.4, 7.4), A = rng.Range(0, 3.1), Style = "thatch", Side = 1 }); c++; }
        foreach (var o in houses) { int ci = (int)(o.X / cell), cj = (int)(o.Y / cell); for (int j = Math.Max(0, cj - 1); j <= Math.Min(h - 1, cj + 1); j++) for (int i = Math.Max(0, ci - 1); i <= Math.Min(w - 1, ci + 1); i++) if (terrain[j * w + i] == FOREST) terrain[j * w + i] = OPEN; }
        // Zäune: Kirchmauer, Flechtzaun um Haus und Garten
        var bar = m.Barriers; bool Frei(Pt a, Pt b) { for (double t = 0; t <= 1; t += 0.125) { double qx = a.X + (b.X - a.X) * t, qy = a.Y + (b.Y - a.Y) * t; if (roads.Any(q => DistToPolyline(qx, qy, q) < 6)) return false; if (houses.Any(o => Math.Abs((qx - o.X) * Math.Cos(o.A) + (qy - o.Y) * Math.Sin(o.A)) < o.W / 2 + 1.2 && Math.Abs(-(qx - o.X) * Math.Sin(o.A) + (qy - o.Y) * Math.Cos(o.A)) < o.H / 2 + 1.2)) return false; } return true; }
        static bool Kreuzt(Pt a, Pt b, Barrier q) { double Q(double ax, double ay, double bx, double by, double cx, double cy) => (bx - ax) * (cy - ay) - (by - ay) * (cx - ax); double s1 = Q(a.X, a.Y, b.X, b.Y, q.X0, q.Y0), s2 = Q(a.X, a.Y, b.X, b.Y, q.X1, q.Y1), s3 = Q(q.X0, q.Y0, q.X1, q.Y1, a.X, a.Y), s4 = Q(q.X0, q.Y0, q.X1, q.Y1, b.X, b.Y); return s1 * s2 < -1e-3 && s3 * s4 < -1e-3; }
        void Zaun(Pt a, Pt b, string kind) { if (Hyp(b.X - a.X, b.Y - a.Y) > 1.5 && Frei(a, b) && !bar.Any(q => Kreuzt(a, b, q))) bar.Add(new Barrier { X0 = a.X, Y0 = a.Y, X1 = b.X, Y1 = b.Y, Kind = kind }); } Pt Mix(Pt a, Pt b, double t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        foreach (var hs in houses)
        {
            hs.Hp = hs.MaxHp = hs.Kind == "church" ? 260 : hs.Kind == "barn" ? 80 : hs.Style == "brick" ? 140 : 95; double ca = Math.Cos(hs.A), sa = Math.Sin(hs.A), sd = hs.Side == 0 ? 1 : hs.Side; Pt L(double lx, double ly) => new(hs.X + lx * ca - ly * sd * sa, hs.Y + lx * sa + ly * sd * ca);
            if (hs.Kind == "church") { double W2 = hs.W / 2 + 13, H2 = hs.H / 2 + 11; var c = new[] { L(-W2, -H2), L(W2, -H2), L(W2, H2), L(-W2, H2) }; for (int i = 0; i < 4; i++) { Pt a = c[i], b = c[(i + 1) % 4]; if (i % 2 == 1) { Zaun(a, Mix(a, b, 0.4), "wall"); Zaun(Mix(a, b, 0.6), b, "wall"); } else Zaun(a, b, "wall"); } }
            else if (hs.Kind == "house")
            {
                double front = hs.H / 2 + 3, back = hs.H / 2 + rng.Range(15, 24), half = hs.W / 2 + rng.Range(2.5, 5); var c = new[] { L(-half, -front), L(half, -front), L(half, back), L(-half, back) }; foreach (var (a, b) in new[] { (c[1], c[2]), (c[2], c[3]), (c[3], c[0]), (c[0], Mix(c[0], c[1], 0.55)), (Mix(c[0], c[1], 0.75), c[1]) }) Zaun(a, b, "fence");
                var gc = L(0, (hs.H / 2 + back) / 2); if (!houses.Any(o => o != hs && Hyp(o.X - gc.X, o.Y - gc.Y) < Math.Max(o.W, o.H) * 0.6 + 5) && roads.All(q => DistToPolyline(gc.X, gc.Y, q) > 9)) m.Yards.Add(new Yard { X = gc.X, Y = gc.Y, A = hs.A, W = half * 2 - 2, H = back - hs.H / 2 - 2, Kind = rng.Next() < 0.55 ? "garden" : "orchard" });
            }
        }
        // Bäume: Conifer = Pappel, sonst Laubbaum oder in den Gärten Obst
        var trees = m.Trees; for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++) if (terrain[cy * w + cx] == FOREST) for (int q = 0; q < 4; q++) trees.Add(new Tree { X = (cx + rng.Next()) * cell, Y = (cy + rng.Next()) * cell, R = 3.5 + rng.Next() * 3, Conifer = rng.Next() < 0.12 });
        foreach (var y in m.Yards) if (y.Kind == "orchard") { double ca = Math.Cos(y.A), sa = Math.Sin(y.A); for (double lx = -y.W / 2 + 3; lx < y.W / 2 - 1; lx += 5.6) for (double ly = -y.H / 2 + 3; ly < y.H / 2 - 1; ly += 5.6) if (rng.Next() < 0.8) trees.Add(new Tree { X = y.X + lx * ca - ly * sa, Y = y.Y + lx * sa + ly * ca, R = 2 + rng.Next() * 0.9 }); }
        bool Offen(double x, double y, double luft) => x > 12 && y > 12 && x < width - 12 && y < height - 12 && terrain[(int)(y / cell) * w + (int)(x / cell)] is OPEN or TOWN && roads.All(q => DistToPolyline(x, y, q) > luft) && !m.ImHaus(x, y, 3.2) && zones.All(z => Hyp(z.Site.X - x, z.Site.Y - y) > 24) && m.Hq.All(q => Hyp(q.X - x, q.Y - y) > 75) && bar.All(b => DistToPolyline(x, y, new List<Pt> { new(b.X0, b.Y0), new(b.X1, b.Y1) }) > 1.2) && (river.Count == 0 || DistToPolyline(x, y, river) > 44);
        // Pappeln an den Landstrassen vor den Dörfern, einzelne Reihen in den Gassen
        foreach (var rd in roads) { double acc = 0; for (int i = 0; i + 1 < rd.Count; i++) { Pt a = rd[i], b = rd[i + 1]; double L = Hyp(b.X - a.X, b.Y - a.Y), an = Math.Atan2(b.Y - a.Y, b.X - a.X); for (double d = 0; d < L; d += 8.5) { acc += 8.5; double x = a.X + Math.Cos(an) * d, y = a.Y + Math.Sin(an) * d, nah = zones.Min(z => Hyp(z.X - x, z.Y - y) / z.R); if (nah > 1.75 || FHash((int)(acc / 95), (int)rd[0].X + 5) > 0.42) continue; foreach (int sd in new[] { -1, 1 }) { if (sd > 0 && nah < 0.9) continue; double o = 7.6 + rng.Range(-0.3, 0.3), tx = x - Math.Sin(an) * o * sd, ty = y + Math.Cos(an) * o * sd; if (rng.Next() < 0.9 && Offen(tx, ty, 6.6)) trees.Add(new Tree { X = tx, Y = ty, R = 3 + rng.Next() * 1.6, Conifer = true }); } } } }
        // Dorfbäume: Pappeln, Linden und Obst zwischen den Höfen
        foreach (var z in zones) for (int i = 0, c = 0; i < 160 && c < 22; i++) { double a = rng.Range(0, 6.28), d = Math.Sqrt(rng.Next()) * z.R * 0.95, x = z.X + Math.Cos(a) * d, y = z.Y + Math.Sin(a) * d; if (!Offen(x, y, 7) || houses.Any(o => o.Kind == "church" && Hyp(o.X - x, o.Y - y) < 17) || trees.Any(t => Hyp(t.X - x, t.Y - y) < 4.5) || m.Yards.Any(o => Hyp(o.X - x, o.Y - y) < Math.Min(o.W, o.H) * 0.5)) continue; c++; double q = rng.Next(); trees.Add(new Tree { X = x, Y = y, R = q < 0.3 ? 3 + rng.Next() * 1.6 : q < 0.55 ? 3.6 + rng.Next() : 2.2 + rng.Next() * 0.8, Conifer = q < 0.3 }); }
        // Windschutzstreifen zwischen den Schlägen: zwei Reihen junger Bäume
        for (int bv = -4; bv < 40; bv++) for (int bu = -12; bu < 24; bu++) { double off = 0.35 * FHash(bv, 71); if (FHash(bu + 60, bv + 9) > 0.30) continue; for (double t = 0; t < SV_ * 3; t += 6.3) foreach (int sd in new[] { -1, 1 }) { var p = Karte((bu - off) * SU_ + sd * 1.9 + rng.Range(-0.4, 0.4), bv * SV_ * 3 + t + sd * 1.2); if (p.X < 0 || p.Y < 0 || p.X >= width || p.Y >= height || rng.Next() < 0.10 || !Offen(p.X, p.Y, 7.5) || m.BalkaDist(p.X, p.Y) < 24) continue; trees.Add(new Tree { X = p.X, Y = p.Y, R = 2.9 + rng.Next() * 1.4, Conifer = false }); m.Schutz.Add(p); } }
        trees.RemoveAll(t => m.ImHaus(t.X, t.Y, 1.5) || bar.Any(b => DistToPolyline(t.X, t.Y, new List<Pt> { new(b.X0, b.Y0), new(b.X1, b.Y1) }) < 0.9));
        m.Name = $"{opts.Match()} · Ukraine · {(S / 1000).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',')} km"; m.Code = MapCode(seed, opts); return m;
    }
    /// <summary>Bäume der Windschutzstreifen, für das Unterholz</summary>
    public readonly List<Pt> Schutz = new();

    /// <summary>zusätzliche Gegenstände der Steppe: lange Strohmieten, Windmühlen, Unterholz</summary>
    void FurnishSteppe(Rng r, Func<string, double, double, double, double, bool, bool> put)
    {
        double F() => r.Next() * Math.PI * 2; double area = Width * Height / 1.0e6;
        // Bockwindmühle auf einer Anhöhe vor dem Dorf
        foreach (var z in Zones) { if (r.Next() < 0.25) continue; double bx = 0, by = 0, hoch = -1e9; for (int i = 0; i < 60; i++) { double a = F(), d = z.R * r.Range(1.02, 1.5), x = z.X + Math.Cos(a) * d, y = z.Y + Math.Sin(a) * d; if (!Clearing(x, y, 6) || RoadGap(x, y) < 12 || Trees.Any(t => Hyp(t.X - x, t.Y - y) < 11)) continue; double e = ElevAt(x, y); if (e > hoch) { hoch = e; bx = x; by = y; } } if (hoch > -1e8) put("muehle", bx, by, r.Range(2.6, 3.7), 1.5, false); }
        for (int i = 0, n = 0; i < 900 && n < 9 * area; i++) { double x = r.Range(30, Width - 30), y = r.Range(30, Height - 30); if (Schlag(x, y, out double e) != Field.Stubble || e < 9 || !Arable(x, y)) continue; int c = 0; for (int j = -1; j <= 1; j++) if (put("stack", x + j * 2.9 * 0.94, y - j * 2.9 * 0.35, F(), -1.4, false)) c++; if (c > 0) n++; }
        foreach (var p in Schutz) if (r.Next() < 0.34) { double x = p.X + r.Range(-1.4, 1.4), y = p.Y + r.Range(-1.4, 1.4); if (Clearing(x, y, 0.8) && !PropsNear(x, y, 0.4).Any()) AddProp("bush", x, y, F(), r.Range(0.9, 1.3), r.Range(1.2, 1.9), 60); }
        foreach (var b in Balki) for (int i = 0; i < b.Count * 3; i++) { var p = b[(int)(r.Next() * b.Count)]; double x = p.X + r.Range(-22, 22), y = p.Y + r.Range(-22, 22); if (Clearing(x, y, 1) && !PropsNear(x, y, 0.6).Any()) AddProp("bush", x, y, F(), r.Range(0.8, 1.35), r.Range(1.0, 1.9), 60); }
    }
}
