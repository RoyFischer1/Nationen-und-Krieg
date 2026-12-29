using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

/// <summary>Bruchkanten und Trümmer: Mauern reissen lagenweise mit Zahnung, der Putz platzt weiter ab als der Kern, Balken splittern, vor Breschen liegt Schutt</summary>
public partial class Buildings
{
    delegate void Sl_(double u0, double u1, double c0, double c1, double d0, double d1, Color c, double b);
    static double Rau(double x, int s) { double H(int i) { uint q = (uint)(i * 374761393 + s * 668265263); q = (q ^ (q >> 13)) * 1274126177; return (q ^ (q >> 16)) / 4294967295.0; } int i0 = (int)Math.Floor(x); double f = x - i0; f = f * f * (3 - 2 * f); return H(i0) + (H(i0 + 1) - H(i0)) * f; }

    /// <summary>Mauerrest von a bis b: steht bis zur Höhe steht(u), darüber hängt ab sturz(u) allenfalls noch ein Stück</summary>
    static void Bruch(Sl_ sl, double a, double b, double z0, double z1, double TH, Func<double, double> steht, Func<double, double> sturz, List<R4> open, Color wall, Color core, Color inside, double lage, double stein, int seed)
    {
        int rows = Math.Max(1, (int)Math.Round((z1 - z0) / lage)); lage = (z1 - z0) / rows; var r = new Random(seed); for (int j = 0; j < rows; j++)
        {
            double c = z0 + j * lage, m = c + lage / 2, off = (j & 1) * stein * 0.5; int n0 = (int)Math.Floor(a / stein) - 1, n1 = (int)Math.Ceiling(b / stein) + 1; double ks = -1, ke = 0, ps = -1, pe = 0, iss = -1, ie = 0; bool ko = false, po = false, io = false;
            void Kern() { if (ko) sl(ks, ke, c, c + lage, 0.028, TH - 0.018, core.Darkened(0.10f * (float)r.NextDouble()), 0.006); ko = false; } void Aus() { if (po) sl(ps, pe, c, c + lage, 0, 0.028, wall, 0); po = false; } void Inn() { if (io) sl(iss, ie, c, c + lage, TH - 0.018, TH, inside, 0); io = false; }
            for (int i = n0; i <= n1; i++)
            {
                double u0 = Math.Max(a, i * stein + off), u1 = Math.Min(b, (i + 1) * stein + off); if (u1 - u0 < 0.004) continue; double u = (u0 + u1) / 2; bool auf = open.Any(f => u > f.A && u < f.B && m > f.C && m < f.D);
                double jit = (Rau(u * 5.1 + j * 0.37, seed) - 0.5) * 0.24 + (Rau(i * 1.0 + j * 13.7, seed + 9) - 0.5) * lage * 1.5, st = steht(u), su = sturz(u), putz = 0.10 + 0.34 * Rau(u * 2.3 + 40, seed + 3); bool full = st >= z1 - 0.02; bool kern = !auf && (full || m < st + jit || m > su - jit), aussen = kern && (full || m < st + jit - putz || m > su - jit + putz * 0.7), innen = kern && (full || m < st + jit - putz * 0.7 || m > su - jit + putz * 0.5);
                if (kern) { if (!ko) { ko = true; ks = u0; } ke = u1; } else Kern(); if (aussen) { if (!po) { po = true; ps = u0; } pe = u1; } else Aus(); if (innen) { if (!io) { io = true; iss = u0; } ie = u1; } else Inn();
            }
            Kern(); Aus(); Inn();
        }
    }
    /// <summary>Balkenwand mit Bresche: die Balken ragen verschieden weit hinein und enden gesplittert</summary>
    static void BruchBalken(Sl_ sl, double a, double b, double z0, double z1, double TH, bool links, bool rechts, Color wall, Color inside, int seed)
    {
        var r = new Random(seed); int n = Math.Max(1, (int)((z1 - z0) / 0.25)); double lh = (z1 - z0) / n, w = b - a; for (int i = 0; i < n; i++)
        {
            double c = z0 + i * lh, d = c + lh - 0.005, t = (i + 0.5) / n; if (i < 1 + r.Next(3) && !(i > 0 && r.NextDouble() < 0.3)) { sl(a, b, c, d, 0, TH, wall.Darkened(0.12f * (float)r.NextDouble()), 0.03); continue; }
            foreach (int s in new[] { 0, 1 }) { if (s == 0 ? !links : !rechts) continue; double l = Math.Min(w * 0.46, (0.12 + 0.75 * r.NextDouble() * r.NextDouble() + 0.35 * Math.Abs(t - 0.45)) * Math.Min(1.4, w * 0.5)); double u0 = s == 0 ? a : b - l, u1 = s == 0 ? a + l : b; var cc = wall.Darkened(0.05f * (i * 7 % 3)); sl(u0, u1, c, d, 0, TH, cc, 0.03); for (int q = 0; q < 6; q++) { double q0 = 0.05 + 0.24 * r.NextDouble() * r.NextDouble() + 0.04, zz = c + 0.02 + (lh - 0.08) * r.NextDouble(), dd = 0.02 + (TH - 0.09) * r.NextDouble(), th = 0.018 + 0.03 * r.NextDouble(); sl(s == 0 ? u1 - 0.03 : u0 - q0, s == 0 ? u1 + q0 : u0 + 0.03, zz, zz + th, dd, dd + th * 1.3, new Color(0.30f, 0.205f, 0.12f, 0.9f).Darkened(0.35f * (float)r.NextDouble()), 0.004); } }
        }
    }
    /// <summary>Wandbrocken: unregelmässige Platte aus Mauerwerk, eine Seite noch verputzt</summary>
    static void Brocken(MeshKit k, Random r, Transform3D wo, double g, double dick, Color wall, Color core)
    {
        int n0 = k.Count, n = 7 + r.Next(3); var p = new Vector2[n]; for (int i = 0; i < n; i++) { double w = Math.Tau * (i + 0.6 * r.NextDouble()) / n, q = g * (0.62 + 0.38 * r.NextDouble()); p[i] = new((float)(Math.Cos(w) * q * 1.25), (float)(Math.Sin(w) * q * 0.85)); }
        k.Extrude(p, -dick / 2, dick / 2 - 0.02, core, 0.012); k.Extrude(p.Select(q => q * 0.90f).ToArray(), dick / 2 - 0.021, dick / 2, wall, 0.004); k.Transform(n0, wo);
    }
    static Transform3D Lage(Random r, Vector3 p, float kipp) => new(new Basis(Vector3.Up, (float)r.NextDouble() * 6.28f) * new Basis(Vector3.Right, -1.5708f + (float)(r.NextDouble() - 0.5) * kipp) * new Basis(Vector3.Back, (float)r.NextDouble() * 6.28f), p);

    /// <summary>Schutt vor einer Bresche: flacher Kegel aus Bruch, Ziegeln und Brocken, innen wie aussen</summary>
    static void Kegel(MeshKit k, Func<double, double, double, Vector3> at, double u, double breit, double hoch, Random r, Color wall, Color core, bool stein)
    {
        var grund = stein ? (core.A is > 0.25f and < 0.35f ? core.Darkened(0.1f) : new Color(0.180f, 0.130f, 0.098f, 0.2f)) : new Color(0.13f, 0.095f, 0.065f, 0.2f); int N = 18, M = 6; double f1 = r.NextDouble() * 6, f2 = r.NextDouble() * 6; double Rd(int i) => 1 + 0.15 * Math.Sin(i * 0.698 + f1) + 0.10 * Math.Sin(i * 1.047 + f2); Vector3 Q(int i, int j) { double w = Math.Tau * (i % N) / N, q = j / (double)M, rd = Rd(i % N) * q, h = hoch * Math.Pow(1 - q, 1.25) * (1 + 0.22 * Math.Sin(i * 1.047 + j * 1.3 + f1)) + (j > 0 && j < M ? 0.05 * (Rau(i % N * 3.7 + j * 11.3, 5) - 0.5) : 0) - 0.12 * q; return at(u + Math.Cos(w) * breit * rd, Math.Sin(w) * 1.5 * rd - 0.35, 0.12 + h); }
        for (int j = 0; j < M; j++) for (int i = 0; i < N; i++) { Vector3 Nn(int a, int b) { var g = (Q(a + 1, b) - Q(a + N - 1, b)).Cross(Q(a, Math.Min(M, b + 1)) - Q(a, Math.Max(0, b - 1))).Normalized(); if (b == 0 || g.LengthSquared() < 0.5f) return Vector3.Up; return g.Y < 0 ? -g : g; } var q0 = Q(i, j); var q1 = Q(i + 1, j); var q2 = Q(i + 1, j + 1); var q3 = Q(i, j + 1); var n0 = Nn(i, j); var n1 = Nn(i + 1, j); var n2 = Nn(i + 1, j + 1); var n3 = Nn(i, j + 1); k.Emit3(q0, q1, q2, n0, n1, n2, grund, grund, grund, Vector2.Zero, Vector2.Zero, Vector2.Zero); k.Emit3(q0, q2, q3, n0, n2, n3, grund, grund, grund, Vector2.Zero, Vector2.Zero, Vector2.Zero); }
        int zahl = (int)(26 * breit); for (int i = 0; i < zahl; i++) { double w = r.NextDouble() * 6.28, q = Math.Sqrt(r.NextDouble()) * 1.12, h = Math.Max(0.02, hoch * Math.Pow(Math.Max(0, 1 - q), 1.25)); var p = at(u + Math.Cos(w) * breit * q, Math.Sin(w) * 1.5 * q - 0.35, 0.13 + h); Ziegelstein(k, r, p, stein ? core : WoodC, wall, stein); }
        if (stein) for (int i = 0; i < 2 + (int)breit; i++) { double q = (r.NextDouble() - 0.5) * 1.6; Brocken(k, r, Lage(r, at(u + q * breit, -0.9 + 1.2 * r.NextDouble(), 0.24 + hoch * 0.5 * (1 - Math.Abs(q))), 1.1f), 0.22 + 0.26 * r.NextDouble(), 0.22, wall, core); }
        else for (int i = 0; i < 3 + (int)(breit * 2); i++) { var p = at(u + (r.NextDouble() - 0.5) * 2 * breit, -1.0 + 1.3 * r.NextDouble(), 0.2 + hoch * 0.4); double q = r.NextDouble() * 6.28, l = 0.7 + 1.5 * r.NextDouble(); k.Rod(p, p + new Vector3((float)(Math.Cos(q) * l), (float)(0.15 + 0.4 * r.NextDouble()), (float)(Math.Sin(q) * l)), 0.09, WoodC.Darkened(0.25f * (float)r.NextDouble()), 7, 0.08); }
    }
    static void Ziegelstein(MeshKit k, Random r, Vector3 p, Color core, Color wall, bool stein)
    {
        int n0 = k.Count; double g = 0.6 + 0.8 * r.NextDouble(); if (stein) k.Box(-0.12 * g, 0.12 * g, -0.058, 0.058, -0.035, 0.035, (r.NextDouble() < 0.22 ? wall : core).Darkened(0.35f * (float)r.NextDouble()), 0.006); else k.Box(-0.22 * g, 0.22 * g, -0.03, 0.03, -0.012, 0.012, core.Lightened(0.12f).Darkened(0.4f * (float)r.NextDouble()), 0.003); k.Transform(n0, new Transform3D(new Basis(new Vector3((float)r.NextDouble() - 0.5f, 0.9f, (float)r.NextDouble() - 0.5f).Normalized(), (float)r.NextDouble() * 6.28f) * new Basis(Vector3.Right, (float)(r.NextDouble() - 0.5) * 1.3f), p));
    }
    /// <summary>offene Wandstücke eines beschädigten Hauses: zusammenhängende Breschen mit Bruchkante, Sturz und Schuttkegel</summary>
    static void Breschen(MeshKit k, House h, double e, double TH, bool barn, string st, Color wall, Color core, Color inside, Random r, Sl_[] sl, Func<int, double, double, double, Vector3> at)
    {
        bool stein = h.Hard; for (int si = 0; si < 4; si++)
        {
            int s_ = si; var segs = h.Walls.Where(q => q.Side == s_).OrderBy(q => q.A).ToList(); for (int i = 0; i < segs.Count; i++)
            {
                if (!segs[i].Open) continue; int j = i; while (j + 1 < segs.Count && segs[j + 1].Open) j++; double a = segs[i].A, b = segs[j].B, w = b - a, mitte = (a + b) / 2; bool li = i > 0, re = j < segs.Count - 1; int seed = (int)(Math.Abs(h.X * 17 + h.Y * 5)) + si * 50 + i; i = j;
                if (stein)
                {
                    double fuss = (st == "beton" ? 0.55 : 0.30) + 0.35 * r.NextDouble(); double Steht(double u) { double q = 0; if (li) q = Math.Max(q, 1 - (u - a) / (0.55 + 0.5 * Rau(3, seed))); if (re) q = Math.Max(q, 1 - (b - u) / (0.55 + 0.5 * Rau(7, seed))); return 0.2 + fuss * (0.5 + Rau(u * 1.3, seed + 1)) + Math.Pow(Math.Max(0, q), 0.8) * (e - 0.7); } double Sturz(double u) => li && re && w < 2.3 ? e - 0.28 - 0.55 * Math.Pow(Math.Abs(u - mitte) / (w / 2), 2) - 0.25 * Rau(u * 2, seed + 4) : 99;
                    Bruch(sl[si], a, b, 0.2, e, TH, Steht, Sturz, new List<R4>(), wall, core, inside, st == "beton" ? 0.2 : st is "lehm" or "weiss" ? 0.17 : 0.154, st == "beton" ? 0.17 : st is "lehm" or "weiss" ? 0.21 : 0.125, seed);
                    if (st == "beton") for (double u = a + 0.12; u < b; u += 0.22) { double z = Math.Min(e, Steht(u)); var p = at(si, u, 0.14, z - 0.05); var q = at(si, u + (r.NextDouble() - 0.5) * 0.14, 0.14 + (r.NextDouble() - 0.6) * 0.15, z + 0.12 + 0.35 * r.NextDouble()); k.Rod(p, q, 0.010, Rust, 4); k.Rod(q, q + new Vector3((float)r.NextDouble() - 0.5f, (float)r.NextDouble() * 0.2f - 0.12f, (float)r.NextDouble() - 0.5f) * 0.4f, 0.009, Rust, 4); }
                }
                else if (barn) for (double u = a; u < b - 0.02; u += 0.24) { double z = 0.15 + (r.NextDouble() < 0.2 ? 0 : 0.15 + 1.1 * r.NextDouble() * r.NextDouble()); var c = wall.Darkened((float)r.NextDouble() * 0.25f); sl[si](u + 0.008, u + 0.232, 0.15, z, 0, 0.05, c, 0.004); sl[si](u + 0.04, u + 0.12 + 0.08 * r.NextDouble(), z - 0.02, z + 0.22 * r.NextDouble(), 0.01, 0.045, new Color(0.30f, 0.205f, 0.12f, 0.9f), 0.003); if (r.NextDouble() < 0.5) { double o = 0.2 + 0.9 * r.NextDouble(); sl[si](u + 0.008, u + 0.232, e - o, e, 0, 0.05, c, 0.004); } }
                else BruchBalken(sl[si], a, b, 0.25, e, TH, li, re, wall, inside, seed);
                Kegel(k, (u, d, z) => at(s_, u, d, z), mitte, w * 0.62, stein ? 0.35 + 0.10 * w : 0.18, r, wall, core, stein);
            }
        }
    }
}
