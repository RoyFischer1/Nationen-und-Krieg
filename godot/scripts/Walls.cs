using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

/// <summary>Hauswände als wirkliche Körper: Fenster und Türen sind Öffnungen, Einschläge sind Löcher mit Tiefe, gebrochenem Rand und Blick ins Innere</summary>
public partial class Buildings
{
    struct R4 { public double A, B, C, D; public R4(double a, double b, double c, double d) { A = a; B = b; C = c; D = d; } }
    /// <summary>freie Rechtecke einer Fläche a..b × c..d, wenn die Rechtecke in "zu" fehlen; je Streifen zusammengefasst</summary>
    static List<R4> Free(double a, double b, double c, double d, List<R4> zu)
    {
        var o = new List<R4>(); if (b - a < 1e-4 || d - c < 1e-4) return o; var zs = new SortedSet<double> { c, d }; foreach (var q in zu) { if (q.B <= a || q.A >= b) continue; if (q.C > c && q.C < d) zs.Add(q.C); if (q.D > c && q.D < d) zs.Add(q.D); } var z = zs.ToArray();
        for (int i = 0; i + 1 < z.Length; i++) { double z0 = z[i], z1 = z[i + 1], m = (z0 + z1) / 2; if (z1 - z0 < 1e-5) continue; double x = a; foreach (var q in zu.Where(q => q.C < m && q.D > m && q.B > a && q.A < b).OrderBy(q => q.A)) { if (q.A > x + 1e-5) o.Add(new R4(x, q.A, z0, z1)); x = Math.Max(x, q.B); } if (x < b - 1e-5) o.Add(new R4(x, b, z0, z1)); } return o;
    }
    delegate Vector3 At_(double u, double d, double z);

    /// <summary>Rand eines Lochs: zackiges Vieleck; f = Anteil des Halbmessers, je Ecke gleich verteilt gebrochen</summary>
    static double[] Jag(int n, int seed, double rough) { var r = new Random(seed); var o = new double[n]; for (int i = 0; i < n; i++) o[i] = 1 - rough + 2 * rough * r.NextDouble(); return o; }
    /// <summary>
    /// Einschlag in einer gemauerten Wand. Aussen platzt der Putz in einem grösseren, flachen Rand ab, dann der Bruch durch Ziegel oder Beton, innen weitet sich der Ausbruch.
    /// Die Fläche um das Loch (Quadrat mit halber Seite S) wird hier mitgezeichnet.
    /// </summary>
    static void Bore(MeshKit k, At_ at, WallHole q, double S, double TH, Color wall, Color core, Color inside, int seed)
    {
        var o = (at(0, -1, 0) - at(0, 0, 0)).Normalized(); int N = q.R > 0.12 ? 24 : q.R > 0.06 ? 16 : 8; var a = Jag(N, seed, 0.16); var b = Jag(N, seed + 5, 0.13); var c = Jag(N, seed + 9, 0.10); Vector3 On(int i, double rr, double d) { double w = Math.Tau * (i % N) / N; return at(q.U + Math.Cos(w) * rr, d, q.Z + Math.Sin(w) * rr); } Vector3 Sq(int i, double d) { double w = Math.Tau * (i % N) / N, cx = Math.Cos(w), sx = Math.Sin(w), f = S / Math.Max(Math.Abs(cx), Math.Abs(sx)); return at(q.U + cx * f, d, q.Z + sx * f); }
        Vector3 mid = at(q.U, TH * 0.4, q.Z); void Band(Func<int, Vector3> p, Func<int, Vector3> s, Color col, bool flat, Vector3? hint = null) { for (int i = 0; i < N; i++) { var p0 = p(i); var p1 = p(i + 1); var s0 = s(i); var s1 = s(i + 1); var h = hint ?? mid - (p0 + s1) / 2; var cc = flat ? col : col.Darkened((float)(0.22 * ((i * 7 + seed) % 5) / 5)); k.Tri(p0, p1, s1, h, cc); k.Tri(p0, s1, s0, h, cc); } }
        if (!q.Deep)
        {
            // Kugelspur: kleiner Trichter mit hellem Bruch
            double dp = Math.Min(TH * 0.5, q.R * 0.75); Band(i => Sq(i, 0), i => On(i, q.R * 1.05 * a[i % N], 0), wall, true, o); Band(i => On(i, q.R * 1.05 * a[i % N], 0), i => On(i, q.R * 0.55 * b[i % N], dp * 0.65), core.Lightened(0.10f), false); var m = at(q.U, dp, q.Z); for (int i = 0; i < N; i++) k.Tri(On(i, q.R * 0.55 * b[i % N], dp * 0.65), On(i + 1, q.R * 0.55 * b[(i + 1) % N], dp * 0.65), m, o, core.Darkened(0.35f)); return;
        }
        double R = q.R, d1 = Math.Min(0.035, TH * 0.25); double A(int i) => R * 1.12 * a[i % N]; double B(int i) => R * 0.98 * a[i % N]; double C(int i) => R * 0.80 * b[i % N]; double D(int i) => R * 0.74 * c[i % N]; double E(int i) => R * 1.06 * c[(i + 3) % N];
        Band(i => Sq(i, 0), i => On(i, A(i), 0), wall, true, o); Band(i => On(i, A(i), 0), i => On(i, B(i), d1), wall.Lerp(core, 0.35f).Lightened(0.08f), false); Band(i => On(i, B(i), d1), i => On(i, C(i), d1 + TH * 0.10), core.Lightened(0.05f), false); Band(i => On(i, C(i), d1 + TH * 0.10), i => On(i, D(i), TH * 0.55), core.Darkened(0.12f), false); Band(i => On(i, D(i), TH * 0.55), i => On(i, E(i), TH), core.Darkened(0.25f), false); Band(i => On(i, E(i), TH), i => Sq(i, TH), inside, true, -o);
        // Risse, die vom Loch weglaufen: schmale Kerben auf der Fläche
        if (R > 0.15) { var rr = new Random(seed + 3); for (int j = 0; j < 4; j++) { double w = Math.Tau * rr.NextDouble(), x = q.U + Math.Cos(w) * R * 1.05, z = q.Z + Math.Sin(w) * R * 1.05; for (int s = 0; s < 3; s++) { double w2 = w + (rr.NextDouble() - 0.5) * 1.1, l = R * (0.25 + 0.25 * rr.NextDouble()), x2 = x + Math.Cos(w2) * l, z2 = z + Math.Sin(w2) * l, t = 0.012 * (1 - s / 3.5), nx = -Math.Sin(w2) * t, nz = Math.Cos(w2) * t; k.Quad(at(x + nx, -0.003, z + nz), at(x - nx, -0.003, z - nz), at(x2 - nx * 0.6, -0.003, z2 - nz * 0.6), at(x2 + nx * 0.6, -0.003, z2 + nz * 0.6), o, core.Darkened(0.55f)); x = x2; z = z2; } } }
    }
    /// <summary>gemauerte oder betonierte Wand von a bis b mit Öffnungen und Löchern</summary>
    static void Mason(MeshKit k, At_ at, double a, double b, double z0, double z1, double TH, Color wall, Color core, Color inside, List<R4> open, List<WallHole> holes, int seed)
    {
        var o = (at(0, -1, 0) - at(0, 0, 0)).Normalized(); var front = new List<R4>(open); var back = new List<R4>(open); var ok = new List<(WallHole q, double S)>(); foreach (var q in holes.OrderByDescending(q => q.R))
        {
            double S = q.R * 1.35; var bx = new R4(q.U - S, q.U + S, q.Z - S, q.Z + S); if (bx.A < a + 0.01 || bx.B > b - 0.01 || bx.C < z0 + 0.01 || bx.D > z1 - 0.01) continue; if (front.Any(f => f.A < bx.B && f.B > bx.A && f.C < bx.D && f.D > bx.C)) continue; front.Add(bx); if (q.Deep) back.Add(bx); ok.Add((q, S));
        }
        foreach (var f in Free(a, b, z0, z1, front)) k.Quad(at(f.A, 0, f.C), at(f.B, 0, f.C), at(f.B, 0, f.D), at(f.A, 0, f.D), o, wall); foreach (var f in Free(a, b, z0, z1, back)) k.Quad(at(f.A, TH, f.C), at(f.B, TH, f.C), at(f.B, TH, f.D), at(f.A, TH, f.D), -o, inside);
        k.Quad(at(a, 0, z1), at(b, 0, z1), at(b, TH, z1), at(a, TH, z1), Vector3.Up, core); var ux = (at(1, 0, 0) - at(0, 0, 0)).Normalized(); k.Quad(at(a, 0, z0), at(a, TH, z0), at(a, TH, z1), at(a, 0, z1), -ux, core); k.Quad(at(b, 0, z0), at(b, TH, z0), at(b, TH, z1), at(b, 0, z1), ux, core);
        foreach (var f in open) { double u0 = Math.Max(a, f.A), u1 = Math.Min(b, f.B), c0 = Math.Max(z0, f.C); if (u1 - u0 < 0.01) continue; if (f.A >= a) k.Quad(at(f.A, 0, c0), at(f.A, TH, c0), at(f.A, TH, f.D), at(f.A, 0, f.D), ux, wall.Darkened(0.08f)); if (f.B <= b) k.Quad(at(f.B, 0, c0), at(f.B, TH, c0), at(f.B, TH, f.D), at(f.B, 0, f.D), -ux, wall.Darkened(0.08f)); k.Quad(at(u0, 0, f.D), at(u1, 0, f.D), at(u1, TH, f.D), at(u0, TH, f.D), Vector3.Down, wall.Darkened(0.2f)); if (f.C > z0) k.Quad(at(u0, 0, f.C), at(u1, 0, f.C), at(u1, TH, f.C), at(u0, TH, f.C), Vector3.Up, wall.Darkened(0.05f)); }
        int n = 0; foreach (var (q, S) in ok) Bore(k, at, q, S, TH, wall, core, inside, seed + 31 * n++);
    }
    /// <summary>Balkenwand: liegende Balken, an Öffnungen gesägt, an Einschlägen gesplittert</summary>
    static void Logs(MeshKit k, Action<double, double, double, double, double, double, Color, double> slab, double a, double b, double z0, double z1, double TH, Color wall, Color inside, List<R4> open, List<WallHole> holes, int seed, int side)
    {
        int n = Math.Max(1, (int)((z1 - z0) / 0.25)); double lh = (z1 - z0) / n; var r = new Random(seed); for (int i = 0; i < n; i++)
        {
            double c = z0 + i * lh, d = c + lh - 0.005, m = (c + d) / 2; var zu = new List<R4>(open); var spl = new List<(double u, int s)>(); foreach (var q in holes)
            {
                if (q.Deep) { double dz = Math.Max(0, Math.Abs(m - q.Z) - lh * 0.35), h2 = q.R * q.R * 1.1 - dz * dz; if (h2 <= 0.0016) continue; double w = Math.Sqrt(h2), u0 = q.U - w * (0.8 + 0.45 * r.NextDouble()), u1 = q.U + w * (0.8 + 0.45 * r.NextDouble()); zu.Add(new R4(u0, u1, c - 0.01, d + 0.01)); spl.Add((u0, 1)); spl.Add((u1, -1)); } else if (Math.Abs(m - q.Z) < lh / 2) zu.Add(new R4(q.U - q.R * 0.55, q.U + q.R * 0.55, Math.Clamp(q.Z - q.R * 0.5, c + 0.02, d - 0.05), Math.Clamp(q.Z + q.R * 0.5, c + 0.05, d - 0.02)));
            }
            var cc = wall.Darkened(0.05f * (i * 7 % 3)); foreach (var f in Free(a, b, c, d, zu)) slab(f.A, f.B, f.C, f.D, 0, TH, cc, f.D - f.C > lh * 0.8 ? 0.03 : 0.004);
            // Kugellöcher enden im Balken, Splitter stehen an den Bruchkanten vor
            foreach (var q in holes) if (!q.Deep && Math.Abs(m - q.Z) < lh / 2 && q.U > a && q.U < b) slab(q.U - q.R * 0.6, q.U + q.R * 0.6, Math.Clamp(q.Z - q.R * 0.55, c, d), Math.Clamp(q.Z + q.R * 0.55, c, d), 0.05, TH, WoodC.Lightened(0.05f), 0);
            foreach (var (u, s) in spl) if (u > a + 0.05 && u < b - 0.05 && !open.Any(f => u > f.A && u < f.B && m > f.C && m < f.D)) for (int j = 0; j < 4; j++) { double l = 0.03 + 0.10 * r.NextDouble(), zz = c + 0.03 + (lh - 0.08) * r.NextDouble(), dd = 0.03 + (TH - 0.06) * r.NextDouble(), t = 0.008 + 0.014 * r.NextDouble(); slab(s > 0 ? u - 0.02 : u - l, s > 0 ? u + l : u + 0.02, zz, zz + t * 1.6, dd, dd + t, WoodC.Lightened((float)r.NextDouble() * 0.25f), 0.002); }
        }
        foreach (var f in Free(a, b, z0, z1, open.Concat(holes.Where(q => q.Deep).Select(q => new R4(q.U - q.R * 1.1, q.U + q.R * 1.1, q.Z - q.R * 1.1, q.Z + q.R * 1.1))).ToList())) slab(f.A, f.B, f.C, f.D, TH + 0.004, TH + 0.018, inside, 0);
    }
    /// <summary>Fensterrahmen mit Sprossenkreuz oder nach aussen geöffneten Flügeln, dazu Sims und Sturz</summary>
    /// <summary>Fenster des Lehmhauses: Sturzbalken aus Palmholz, tiefe Laibung mit Gitterstäben, zwei Bretterläden an der Wand oder zugeklappt</summary>
    static void Laden(Action<double, double, double, double, double, double, Color, double> slab, MeshKit k, At_ at, R4 f, Color c, bool hin, Random r, bool lk, bool re)
    {
        double m = (f.A + f.B) / 2; slab(f.A - 0.24, f.B + 0.24, f.D, f.D + 0.13, -0.022, 0.16, Palmholz.Darkened(0.10f), 0.018); slab(f.A - 0.05, f.B + 0.05, f.C - 0.06, f.C + 0.008, -0.035, 0.22, LehmHell.Darkened(0.04f), 0.012); const double T = 0.05; foreach (var (a, b, y0, y1) in new[] { (f.A, f.A + T, f.C, f.D), (f.B - T, f.B, f.C, f.D), (f.A + T, f.B - T, f.D - T, f.D), (f.A + T, f.B - T, f.C, f.C + T) }) if (!hin || r.NextDouble() < 0.6) slab(a, b, y0, y1, 0.10, 0.17, c, 0.005);
        var eisen = new Color(0.045f, 0.040f, 0.036f); for (int i = 1; i < 6; i++) if (!hin || r.NextDouble() < 0.5) { double u = f.A + (f.B - f.A) * i / 6; k.Rod(at(u, 0.135, f.C + 0.01), at(u, 0.135, f.D - 0.01), 0.011, eisen, 6); } if (!hin) k.Rod(at(f.A + 0.02, 0.128, (f.C + f.D) / 2), at(f.B - 0.02, 0.128, (f.C + f.D) / 2), 0.011, eisen, 6);
        void Blatt(double u0, double u1, double d) { int n = 3; double b = (u1 - u0) / n; for (int i = 0; i < n; i++) slab(u0 + i * b + 0.004, u0 + (i + 1) * b - 0.004, f.C + 0.03, f.D - 0.03, d, d + 0.026, c.Darkened(0.14f * (float)r.NextDouble()), 0.004); foreach (double q in new[] { 0.2, 0.8 }) { double z = f.C + (f.D - f.C) * q; slab(u0 + 0.01, u1 - 0.01, z - 0.04, z + 0.04, d - 0.018, d, c.Darkened(0.18f), 0.004); } }
        double art = r.NextDouble(), w = (f.B - f.A) / 2 - 0.02; void Li() { if (lk) Blatt(f.A - w - 0.03, f.A - 0.03, -0.034); } void Re() { if (re) Blatt(f.B + 0.03, f.B + 0.03 + w, -0.034); }
        if (hin) { if (art < 0.5) Li(); return; } if (art < 0.62) { Li(); Re(); } else if (art < 0.8 || !re) { Blatt(f.A + T, m - 0.005, 0.06); Blatt(m + 0.005, f.B - T, 0.06); } else { Blatt(f.A + T, m - 0.005, 0.06); Re(); }
    }
    static void Frame(Action<double, double, double, double, double, double, Color, double> slab, MeshKit k, At_ at, R4 f, Color c, bool auf, bool hin, Random r)
    {
        const double T = 0.055; double m = (f.A + f.B) / 2; slab(f.A - 0.10, f.B + 0.10, f.C - 0.07, f.C + 0.008, -0.09, 0.16, c.Darkened(0.12f), 0.008); slab(f.A - 0.08, f.B + 0.08, f.D, f.D + 0.10, -0.035, 0.04, c.Darkened(0.06f), 0.006); if (hin) { slab(f.A, f.A + T, f.C, f.D - 0.3 * r.NextDouble(), 0.07, 0.13, c, 0.004); return; }
        slab(f.A, f.A + T, f.C, f.D, 0.06, 0.13, c, 0.004); slab(f.B - T, f.B, f.C, f.D, 0.06, 0.13, c, 0.004); slab(f.A, f.B, f.D - T, f.D, 0.06, 0.13, c, 0.004); slab(f.A, f.B, f.C, f.C + T, 0.06, 0.13, c, 0.004);
        void Leaf(double hinge, int s, double w, double ang)
        {
            // ein Flügel um die Angel gedreht: vier Rahmenhölzer und die Quersprosse
            Vector3 Q(double q, double e, double z) { double cs = Math.Cos(ang), sn = Math.Sin(ang); return at(hinge + s * (q * cs + e * sn), 0.07 - q * sn + e * cs, z); } void Bar(double q0, double q1, double c0, double c1) { var p = new[] { Q(q0, 0, c0), Q(q1, 0, c0), Q(q1, 0, c1), Q(q0, 0, c1), Q(q0, 0.03, c0), Q(q1, 0.03, c0), Q(q1, 0.03, c1), Q(q0, 0.03, c1) }; var mm = (p[0] + p[6]) / 2; foreach (var (i, j, l, n) in new[] { (0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (3, 2, 6, 7), (0, 3, 7, 4), (1, 2, 6, 5) }) k.Quad(p[i], p[j], p[l], p[n], (p[i] + p[l]) / 2 - mm, c); }
            double b0 = f.C + 0.03, b1 = f.D - 0.03; Bar(0, 0.045, b0, b1); Bar(w - 0.045, w, b0, b1); Bar(0.045, w - 0.045, b0, b0 + 0.05); Bar(0.045, w - 0.045, b1 - 0.05, b1); Bar(0.045, w - 0.045, (b0 + b1) / 2 + 0.08, (b0 + b1) / 2 + 0.11);
        }
        double wd = (f.B - f.A) / 2 - 0.02, an = auf ? 1.75 + 0.35 * r.NextDouble() : 0; Leaf(f.A + 0.02, 1, wd, an); Leaf(f.B - 0.02, -1, wd, auf ? 1.6 + 0.5 * r.NextDouble() : 0);
    }

    /// <summary>Wohnhaus oder Stall, heil oder beschädigt: Sockel, Dielen, Wände mit Öffnungen, Dachfelder</summary>
    static void Shell(MeshKit k, House h, double L, double W, string st, bool barn, double e, double TH, Color wall, Color core, Color inside, Color frame, Random r, Action<int, double, double, double, double, double, double, Color, double> slab, Func<int, double, double, double, Vector3> at)
    {
        int nw = h.WinN; double step = h.WinStep; int seed = (int)(Math.Abs(h.X * 13 + h.Y * 7)); for (int side = 0; side < 4; side++)
        {
            int si = side; var segs = h.Walls.Where(q => q.Side == si).OrderBy(q => q.A).ToList(); var open = new List<R4>(); var win = new List<(R4 f, double hp)>(); double Hp(double u) => segs.FirstOrDefault(q => u >= q.A - 0.01 && u <= q.B + 0.01)?.Hp ?? 1; if (!barn) { double sill = 0.95, top = 2.0; if (si < 2) for (int i = 1; i <= nw; i++) { double c = -L + i * step; win.Add((new R4(c - 0.50, c + 0.50, sill, top), Hp(c))); } else win.Add((new R4(-0.50, 0.50, sill, top), Hp(0))); }
            foreach (var d in h.Doors) if (d.Side == si) { double u = si < 2 ? d.X : d.Y; open.Add(new R4(u - d.W / 2, u + d.W / 2, 0.2, 0.2 + d.H)); } int doorN = open.Count; foreach (var (f, hp) in win) open.Add(f); var hl = h.Holes.Where(q => q.Side == si).ToList(); At_ A = (u, d, z) => at(si, u, d, z); void Sl(double u0, double u1, double c0, double c1, double d0, double d1, Color c, double b) => slab(si, u0, u1, c0, c1, d0, d1, c, b);
            // zusammenhängende heile Stücke
            int s0 = 0; while (s0 < segs.Count) { if (segs[s0].Open) { s0++; continue; } int s1 = s0; while (s1 + 1 < segs.Count && !segs[s1 + 1].Open) s1++; double a = segs[s0].A, b = segs[s1].B; bool blk = !barn && st is "wood" or "thatch" && !Chata(st); /* Blockhaus: die Giebelbalken greifen in die Längswand, sonst bleibt an der Ecke ein Spalt */ double ein = si >= 2 ? blk ? TH - 0.06 : TH : blk ? 0.03 : 0; if (s0 == 0) a += ein; if (s1 == segs.Count - 1) b -= ein; var op = open.Where(f => f.B > a && f.A < b).ToList();
                if (barn) { for (double u = a; u < b - 0.02; u += 0.24) { double u0 = u + 0.008, u1 = Math.Min(b, u + 0.232), m = (u0 + u1) / 2; var zu = new List<R4>(op); foreach (var q in hl) { double w2 = q.R * q.R * (q.Deep ? 1.3 : 1) - (q.U - m) * (q.U - m) * 0.8; if (!q.Deep && Math.Abs(q.U - m) > 0.12 || w2 <= 0) continue; double w = Math.Max(q.R * 0.5, Math.Sqrt(w2)); if (q.Deep) zu.Add(new R4(u0 - 0.01, u1 + 0.01, q.Z - w * (0.7 + 0.6 * r.NextDouble()), q.Z + w * (0.7 + 0.6 * r.NextDouble()))); else zu.Add(new R4(q.U - w * 0.5, q.U + w * 0.5, q.Z - w * 0.6, q.Z + w * 0.6)); } var pc = wall.Darkened((float)r.NextDouble() * 0.25f); foreach (var f in Free(u0, u1, 0.15, e, zu)) if (f.D - f.C > 0.06) Sl(f.A, f.B, f.C, f.D, 0, 0.05, pc, 0.004); } foreach (double hh in new[] { 0.5, e * 0.55, e - 0.15 }) foreach (var f in Free(a, b, hh - 0.07, hh + 0.07, op)) if (f.D - f.C > 0.1) Sl(f.A, f.B, f.C, f.D, 0.05, 0.19, WoodC, 0.01); }
                else if (st is "wood" or "thatch" && !Chata(st)) Logs(k, Sl, a, b, 0.25, e, TH, wall, inside, op, hl.Where(q => q.U > a && q.U < b).ToList(), seed + si * 100 + s0, si);
                else { Mason(k, A, a, b, 0.2, e, TH, wall, core, inside, op, hl, seed + si * 100); if (st is not ("lehm" or "weiss")) Sl(a, b, e - 0.20, e - 0.05, -0.045, -0.001, Lime, 0.008); if (Chata(st)) { foreach (var f in Free(a, b, 0.2, 0.58, op)) if (f.D - f.C > 0.3) Sl(f.A, f.B, 0.2, 0.58, -0.035, -0.001, seed % 3 == 0 ? new Color(0.120f, 0.105f, 0.085f, 0.8f) : seed % 3 == 1 ? new Color(0.360f, 0.215f, 0.090f, 0.8f) : new Color(frame, 0.8f), 0.010); } if (st == "brick") foreach (var f in Free(a, b, 0.2, 0.62, op)) if (f.D - f.C > 0.3) Sl(f.A, f.B, 0.2, 0.62, -0.05, -0.001, Stone.Lightened(0.12f), 0.012); }
                s0 = s1 + 1; }
            foreach (var (f, hp) in win) if (hp > 0) if (st is "lehm" or "weiss") { bool Platz(double u0, double u1) => u0 > (si < 2 ? -L : -W) + 0.1 && u1 < (si < 2 ? L : W) - 0.1 && !open.Any(o => (o.A != f.A || o.B != f.B) && o.B + 0.12 > u0 && o.A - 0.12 < u1); double lb = (f.B - f.A) / 2; Laden(Sl, k, A, f, frame, hp < 0.62 || h.Burnt, r, Platz(f.A - lb, f.A), Platz(f.B, f.B + lb)); } else Frame(Sl, k, A, f, frame, r.NextDouble() < 0.35, hp < 0.62 || h.Burnt, r);
            // Türrahmen, Schwelle, Sturz; das Türblatt ist ein eigenes, bewegliches Teil
            int di = 0; foreach (var d in h.Doors) { if (d.Side != si) continue; double u = si < 2 ? d.X : d.Y; var f = open[di++]; if (Hp(u) <= 0) continue; Color fc = barn ? WoodC : frame.Darkened(0.1f); double jb = barn ? 0.12 : 0.07; Sl(f.A - jb, f.A + 0.02, 0.2, f.D + jb, -0.03, TH * 0.6, fc, 0.008); Sl(f.B - 0.02, f.B + jb, 0.2, f.D + jb, -0.03, TH * 0.6, fc, 0.008); Sl(f.A - jb, f.B + jb, f.D - 0.02, f.D + jb, -0.03, TH * 0.6, fc, 0.008); if (!barn) { Sl(f.A - 0.30, f.B + 0.30, -0.35, 0.21, -0.72, 0.02, Stone.Lightened(0.05f), 0.02); Sl(f.A - 0.42, f.B + 0.42, -0.40, 0.06, -1.05, -0.70, Stone, 0.02); } else Sl(f.A - 0.1, f.B + 0.1, -0.35, 0.18, -0.55, 0.05, Stone.Darkened(0.1f), 0.03); }
        }
        // Ecken: überkämmte Balken oder verputzte Eckpfeiler
        if (!barn && st is not ("lehm" or "weiss")) foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { bool ok = !h.Walls.Any(q => q.Open && (q.Side == (b < 0 ? 0 : 1) && (a < 0 ? q.A < -L + 0.1 : q.B > L - 0.1) || q.Side == (a < 0 ? 2 : 3) && (b < 0 ? q.A < -W + 0.1 : q.B > W - 0.1))); if (!ok || Chata(st)) continue; if (st is "wood" or "thatch")
            {
                // verkämmte Ecke: die Rundhölzer beider Wände stossen durch und stehen verschieden weit vor, mit hellem Hirnholz; dicht gestapelt, damit nirgends Licht durchscheint
                int n = Math.Max(1, (int)((e - 0.25) / 0.25)); double lh = (e - 0.25) / n, m = TH / 2; var rr = new Random((int)Math.Abs(h.X * 17 + h.Y * 5) + a * 3 + b * 7); var rund = (st == "thatch" ? WoodC : wall).Darkened(0.06f); var hirn = rund.Lerp(new Color(0.300f, 0.225f, 0.140f, rund.A), 0.45f);
                void Ende(bool laengs, double z, double vor, Color c) { Vector3 Q(double q) => laengs ? P(a * (L + q), b * (W - m), z) : P(a * (L - m), b * (W + q), z); k.Rod(Q(-0.06), Q(vor), lh * 0.53, c, 10); k.Rod(Q(vor - 0.01), Q(vor + 0.003), lh * 0.47, hirn.Darkened((float)rr.NextDouble() * 0.2f), 10); k.Rod(Q(vor), Q(vor + 0.005), lh * 0.16, hirn.Darkened(0.35f), 8); }
                k.Box(a > 0 ? L - 0.24 : -L - 0.035, a > 0 ? L + 0.035 : -L + 0.24, b > 0 ? W - 0.24 : -W - 0.035, b > 0 ? W + 0.035 : -W + 0.24, 0.25, e - 0.02, rund.Darkened(0.35f), 0.01);
                for (int i = 0; i < n; i++) { double z = 0.25 + (i + 0.5) * lh; var c = rund.Darkened(0.05f * (i * 7 % 3)); Ende(true, z, 0.17 + 0.05 * rr.NextDouble(), c); Ende(false, z, 0.17 + 0.05 * rr.NextDouble(), c.Darkened(0.04f)); }
            } else k.Box(a > 0 ? L - 0.20 : -L - 0.03, a > 0 ? L + 0.03 : -L + 0.20, b > 0 ? W - 0.20 : -W - 0.03, b > 0 ? W + 0.03 : -W + 0.20, 0.2, e - 0.05, st == "brick" && wall == Brick ? Lime : wall.Darkened(0.12f), 0.02); }
    }

    // ------------------------------------------------------------ Türblätter

    class Leaf { public House H = null!; public int I, S; public Node3D N = null!; public float Q; public WallSeg? Seg; }
    readonly List<Leaf> leaves = new();
    void MakeDoors(House h, int i, Node3D parent)
    {
        var ds = h.Doors; for (int j = 0; j < ds.Length; j++)
        {
            var d = ds[j]; bool two = d.W > 1.5; var r = new Random(i * 11 + j); Color c = h.Kind == "church" ? new(0.10f, 0.06f, 0.035f) : h.Kind == "barn" ? WoodC : r.NextDouble() < 0.5 ? new Color(0.15f, 0.09f, 0.05f) : new Color(0.10f, 0.14f, 0.10f); foreach (int s in two ? new[] { -1, 1 } : new[] { -1 })
            {
                double w = two ? d.W / 2 - 0.02 : d.W - 0.03, z = d.H - 0.03; var k = new MeshKit(); int n = Math.Max(3, (int)(w / 0.19)); for (int q = 0; q < n; q++) k.Box(w * q / n + 0.004, w * (q + 1) / n - 0.004, -0.02, 0.02, 0.01, z, c.Darkened(0.12f * (float)r.NextDouble()), 0.004); foreach (double hh in new[] { 0.28, z * 0.52, z - 0.28 }) k.Box(0.03, w - 0.03, 0.02, 0.05, hh - 0.06, hh + 0.06, c.Darkened(0.15f), 0.006); if (d.W > 1.5) { k.Rod(P(0.06, 0.035, 0.34), P(w - 0.06, 0.035, z - 0.34), 0.035, c.Darkened(0.2f), 5); } foreach (double hh in new[] { 0.28, z - 0.28 }) k.Box(-0.02, w * 0.45, -0.032, -0.02, hh - 0.018, hh + 0.018, Dark, 0.002); k.Rod(P(w - 0.08, -0.02, 1.02), P(w - 0.08, -0.07, 1.02), 0.012, Dark, 6); k.Rod(P(w - 0.08, -0.07, 1.02), P(w - 0.19, -0.07, 1.02), 0.010, Dark, 6);
                // Angel links (s = -1) oder rechts; x läuft vom Band weg, y nach innen
                var o = new Vector3((float)d.Nx, 0, (float)d.Ny); var along = new Vector3(-o.Z, 0, o.X); var x = along * -s; var pivot = new Vector3((float)d.X, 0.2f, (float)d.Y) + along * (float)(s * (d.W / 2 - 0.01)) - o * 0.05f; if (h.Kind == "church") pivot = new Vector3((float)-h.W / 2 + 0.34f, 0.0f, 0) + along * (float)(s * d.W / 2) + o * 0.03f; var nd = new Node3D { Transform = new Transform3D(new Basis(x, Vector3.Up, -o), pivot) }; var swing = new Node3D(); nd.AddChild(swing); swing.AddChild(new MeshInstance3D { Mesh = k.Build(clean) }); parent.AddChild(nd); var (lx, ly) = (d.X, d.Y); leaves.Add(new Leaf { H = h, I = j, S = x.Cross(Vector3.Up).Dot(-o) > 0 ? 1 : -1, N = swing, Seg = h.Kind == "church" ? null : h.SegAt(lx, ly) });
            }
        }
    }
    /// <summary>Türen gehen auf, wenn jemand hindurchgeht, und fallen danach wieder zu; Tote Häuser und offene Wände haben keine</summary>
    void Doors_(float dt)
    {
        foreach (var l in leaves) { if (l.H.Ruin || l.Seg is { Open: true }) { if (l.N.Visible) l.N.Visible = false; continue; } double t = w.Time - l.H.DoorT[l.I]; float want = t < 1.9 ? 1 : 0; if (l.Q == want) continue; l.Q = Mathf.MoveToward(l.Q, want, dt * (want > 0 ? 4.5f : 1.3f)); float e = l.Q * l.Q * (3 - 2 * l.Q); l.N.Rotation = new Vector3(0, l.S * e * 1.75f, 0); }
    }

    // ------------------------------------------------------------ Kirche

    static void Church(MeshKit k, House h, double L, double W, int seed, bool kuppel = false)
    {
        Color blech = kuppel ? new Random(seed).Next(2) == 0 ? new(0.055f, 0.150f, 0.105f, 0.4f) : new(0.060f, 0.115f, 0.215f, 0.4f) : Tile, gold = new(0.62f, 0.42f, 0.10f, 0.4f);
        double e = 6.2, rise = (W + 0.6) * 1.05, tx = -L + 3, x0 = -L + 5.4, x1 = L - 3; const double TH = 0.45; Color inn = new(0.45f, 0.43f, 0.38f, 0.8f), core = Brick.Darkened(0.1f); k.Box(x0 - 0.1, x1 + 0.1, -W - 0.15, W + 0.15, -1.4, 0.7, Stone, 0.03); k.Box(L - 3, L, -W * 0.6, W * 0.6, -1.4, 5, Lime, 0.03); k.Box(x0 + 0.1, x1 - 0.1, -W + 0.2, W - 0.2, 0.68, 0.72, Stone.Darkened(0.2f), 0);
        foreach (int side in new[] { 0, 1 })
        {
            int si = side; At_ at = (u, d, z) => si == 0 ? P(u, -W + d, z) : P(u, W - d, z); var open = new List<R4>(); for (double x = -L + 7.5; x < L - 3.5; x += 3.6) open.Add(new R4(x - 0.55, x + 0.55, 1.8, 4.4)); var hl = h.Holes.Where(q => q.Side == si && q.U > x0 + 0.8 && q.U < x1 - 0.8).ToList(); Mason(k, at, x0, x1, 0.6, e, TH, Lime, core, inn, open, hl, seed + si * 77);
            void Sl(double u0, double u1, double c0, double c1, double d0, double d1, Color c, double b) => k.Box(u0, u1, si == 0 ? -W + d0 : W - d1, si == 0 ? -W + d1 : W - d0, c0, c1, c, b); foreach (var f in open) { Color fr = Stone.Lightened(0.15f); Sl(f.A - 0.20, f.A + 0.015, f.C - 0.2, f.D + 0.19, -0.06, 0.1, fr, 0.01); Sl(f.B - 0.015, f.B + 0.20, f.C - 0.2, f.D + 0.19, -0.06, 0.1, fr, 0.01); Sl(f.A - 0.21, f.B + 0.21, f.D - 0.015, f.D + 0.2, -0.07, 0.11, fr, 0.01); Sl(f.A - 0.26, f.B + 0.26, f.C - 0.21, f.C + 0.012, -0.12, 0.2, fr, 0.01); double m = (f.A + f.B) / 2; Sl(m - 0.03, m + 0.03, f.C, f.D, 0.18, 0.24, Dark, 0.004); foreach (double z in new[] { 2.65, 3.5 }) Sl(f.A, f.B, z - 0.025, z + 0.025, 0.18, 0.24, Dark, 0.004); double pf = Math.Min(m + 1.4, x1 - 0.75); if (pf > m + 0.4) { var pc = Lime.Darkened(0.06f); Sl(pf, pf + 0.7, -1, 3.9, -0.7, 0.05, pc, 0.03); double za = si == 0 ? -W - 0.7 : W + 0.7, zi = si == 0 ? -W : W; Vector3 A = P(pf, za, 3.88), B = P(pf + 0.7, za, 3.88), C = P(pf + 0.7, zi, 4.65), D = P(pf, zi, 4.65); k.Quad(A, B, C, D, new Vector3(0, 1, si == 0 ? -0.9f : 0.9f), Stone.Lightened(0.1f)); k.Tri(A, D, P(pf, zi, 3.88), Vector3.Left, pc); k.Tri(B, P(pf + 0.7, zi, 3.88), C, Vector3.Right, pc); } }
            Sl(x0, x1, e - 0.3, e - 0.05, -0.10, -0.001, Stone.Lightened(0.2f), 0.02);
        }
        double hf = (x1 - x0) / 2, mid = (x0 + x1) / 2; foreach (int a in new[] { -1, 1 }) { double gx = a < 0 ? x0 : x1; k.Box(a < 0 ? gx : gx - TH, a < 0 ? gx + TH : gx, -W + TH, W - TH, 0.6, e, Lime, 0.01); k.Tri(P(gx + a * 0.02, -W, e), P(gx + a * 0.02, W, e), P(gx + a * 0.02, 0, e + rise * 0.92), new Vector3(a, 0, 0), Lime); k.Tri(P(gx - a * 0.02, -W, e), P(gx - a * 0.02, W, e), P(gx - a * 0.02, 0, e + rise * 0.92), new Vector3(-a, 0, 0), inn); }
        var r = new Random(seed); RoofFields(k, h, r, x0, x1, W, e, rise, kuppel ? Shingle : Tile, 12, 0.10, 0.5, WoodC.Darkened(0.3f)); Shift(k, L - 1.5, () => Roof(k, 1.3, W * 0.6, 5, 3.4, 0.4, kuppel ? Shingle : Tile, 7, 0.1));
        k.Box(tx - 2.6, tx + 2.6, -2.6, 2.6, -1.4, 13.5, Lime, 0.04); foreach (double hh in new[] { 0.6, 6.0, 10.0, 13.4 }) k.Box(tx - 2.75, tx + 2.75, -2.75, 2.75, hh, hh + 0.22, Stone.Lightened(0.2f), 0.03); foreach (int a in new[] { -1, 1 }) { k.Box(tx - 0.6, tx + 0.6, a > 0 ? 2.6 : -2.66, a > 0 ? 2.66 : -2.6, 10.7, 12.8, Dark, 0.01); k.Box(a > 0 ? tx + 2.6 : tx - 2.66, a > 0 ? tx + 2.66 : tx - 2.6, -0.6, 0.6, 10.7, 12.8, Dark, 0.01); }
        // Portal: dunkle Nische mit Steingewände, davor zwei Stufen; die Türflügel hängen davor
        k.Box(tx - 2.63, tx - 2.6, -0.95, 0.95, 0, 2.9, Dark, 0); foreach (int s in new[] { -1, 1 }) k.Box(tx - 2.82, tx - 2.6, s > 0 ? 0.97 : -1.22, s > 0 ? 1.22 : -0.97, 0, 3.1, Stone.Lightened(0.15f), 0.015); k.Box(tx - 2.82, tx - 2.6, -1.22, 1.22, 2.92, 3.25, Stone.Lightened(0.15f), 0.015); k.Box(tx - 3.5, tx - 2.6, -1.4, 1.4, -0.6, 0.0, Stone, 0.02); k.Box(tx - 3.9, tx - 3.45, -1.6, 1.6, -0.6, -0.16, Stone.Darkened(0.05f), 0.02);
        if (kuppel)
        {
            // Zwiebeltürme: Trommel mit Fenstern, geschweifte Haube, Laterne und doppeltes Kreuz; ein grosser über dem Schiff, einer auf dem Glockenturm
            void Zwiebel(double x, double z, double rr, double tr, bool kreuzgross) { const int S = 26; var o = P(x, 0, z); k.Lathe(o, Vector3.Up, new[] { (rr * 1.12, -0.6), (rr * 1.12, 0.0), (rr, 0.06), (rr, tr - 0.25), (rr * 1.10, tr - 0.18), (rr * 1.10, tr), (rr * 0.8, tr + 0.02) }, S, Lime); for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4 + 0.39; int n0 = k.Count; k.Box(rr - 0.06, rr + 0.035, -rr * 0.16, rr * 0.16, tr * 0.22, tr * 0.78, Dark, 0.01); k.Transform(n0, new Transform3D(new Basis(Vector3.Up, (float)a), o)); }
                var b = P(x, 0, z + tr); k.Lathe(b, Vector3.Up, new[] { (rr * 1.02, 0.0), (rr * 1.16, rr * 0.18), (rr * 1.24, rr * 0.45), (rr * 1.20, rr * 0.75), (rr * 1.02, rr * 1.08), (rr * 0.72, rr * 1.42), (rr * 0.40, rr * 1.78), (rr * 0.19, rr * 2.15), (rr * 0.10, rr * 2.55), (0.0, rr * 2.75) }, S, blech); for (int i = 0; i < 13; i++) { float a = Mathf.Tau * i / 13; Vector3 Q(double q, double y) => b + new Vector3(MathF.Cos(a) * (float)(rr * q), (float)(rr * y), MathF.Sin(a) * (float)(rr * q)); var v = new[] { (1.17, 0.18), (1.25, 0.45), (1.21, 0.75), (1.03, 1.08), (0.73, 1.42), (0.41, 1.78) }; for (int j = 0; j + 1 < v.Length; j++) k.Rod(Q(v[j].Item1, v[j].Item2), Q(v[j + 1].Item1, v[j + 1].Item2), 0.028, blech.Darkened(0.25f), 4); }
                double hk = kreuzgross ? 1.9 : 1.35, z1 = rr * 2.6; var c = b + Vector3.Up * (float)z1; k.Ball(c, Vector3.One * (float)(rr * 0.13), 12, gold); k.Box(x - 0.045, x + 0.045, -0.045, 0.045, z + tr + z1, z + tr + z1 + hk, gold, 0.01); foreach (var (q, br) in new[] { (0.62, 0.34), (0.82, 0.17) }) k.Box(x - 0.035, x + 0.035, -br * hk, br * hk, z + tr + z1 + hk * q, z + tr + z1 + hk * q + 0.08, gold, 0.01); int n1 = k.Count; k.Box(-0.035, 0.035, -0.20 * hk, 0.20 * hk, -0.04, 0.04, gold, 0.01); k.Transform(n1, new Transform3D(new Basis(Vector3.Right, 0.35f), P(x, 0, z + tr + z1 + hk * 0.34))); }
            Zwiebel(mid + 0.6, e + rise * 0.80, 2.0, 2.7, true); double zt = 13.6; k.Extrude(new Vector2[] { new((float)(tx - 2.95), (float)zt), new((float)(tx + 2.95), (float)zt), new((float)(tx + 1.55), (float)zt + 1.5f), new((float)(tx - 1.55), (float)zt + 1.5f) }, -1.55, 1.55, blech, 0.02); foreach (int s in new[] { -1, 1 }) { k.Quad(P(tx - 2.95, s * 2.95, zt), P(tx + 2.95, s * 2.95, zt), P(tx + 1.55, s * 1.5, zt + 1.5), P(tx - 1.55, s * 1.5, zt + 1.5), new Vector3(0, 1, s), blech); k.Quad(P(tx + s * 2.95, -2.95, zt), P(tx + s * 2.95, 2.95, zt), P(tx + s * 1.55, 1.5, zt + 1.5), P(tx + s * 1.55, -1.5, zt + 1.5), new Vector3(s, 1, 0), blech.Darkened(0.06f)); } Zwiebel(tx, zt + 1.4, 1.45, 1.6, false); return;
        }
        Vector3 top = P(tx, 0, 21.5); Vector3[] c4 = { P(tx - 3, -3, 13.6), P(tx + 3, -3, 13.6), P(tx + 3, 3, 13.6), P(tx - 3, 3, 13.6) }; for (int i = 0; i < 4; i++) k.Tri(c4[i], c4[(i + 1) % 4], top, (c4[i] + c4[(i + 1) % 4]) / 2 - P(tx, 0, 13.6), Tile); k.Rod(top + Vector3.Down * 0.4f, top + Vector3.Up * 1.6f, 0.05, Dark, 5); k.Box(tx - 0.04, tx + 0.04, -0.45, 0.45, 22.35, 22.45, Dark, 0.01);
    }
}
