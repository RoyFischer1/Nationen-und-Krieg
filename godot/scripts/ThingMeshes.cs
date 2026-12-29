using Godot;
using System;
using System.Collections.Generic;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

/// <summary>Netze der Feldgegenstände: x = Längsrichtung, Masse in Metern, Fuss auf Höhe 0</summary>
public static class ThingMeshes
{
    // Die Deckkraft trägt den Werkstoff für shaders/ding.gdshader: 0,9 Holz, 0,8 Rinde, 0,7 Stein, 0,6 Erde, 0,5 Stroh, 0,4 Sackleinen, 0,3 Eisen, 0,2 Ziegel, 0,1 Wasser
    static readonly Color Bark = new(0.200f, 0.150f, 0.105f, 0.8f), Cut = new(0.36f, 0.26f, 0.150f, 0.9f), Oak = new(0.215f, 0.158f, 0.105f, 0.9f), Rock = new(0.285f, 0.275f, 0.250f, 0.7f), Moss = new(0.095f, 0.115f, 0.045f, 0.7f), Iron = new(0.085f, 0.072f, 0.064f, 0.3f), Rust = new(0.150f, 0.078f, 0.042f, 0.3f), Sack = new(0.390f, 0.325f, 0.205f, 0.4f), Soil = new(0.165f, 0.120f, 0.078f, 0.6f), Putz = new(0.52f, 0.50f, 0.445f, 1), Hay = new(0.38f, 0.295f, 0.140f, 0.5f);
    static ShaderMaterial? stoff; public static ShaderMaterial Stoff() => stoff ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/ding.gdshader") };
    public static Mesh Make(string id)
    {
        if (Wahrzeichen.Netz(id) is { } wz) return wz; var k = new MeshKit { Weld = true, Grain = true }; var r = new Random(id.Length * 77 + id[0]); double N() => r.NextDouble(); float F(double a, double b) => (float)(a + (b - a) * r.NextDouble()); Basis Dreh(float a) => new(new Vector3(F(-1, 1), F(-1, 1), F(-1, 1)).Normalized(), a);
        switch (id)
        {
            case "log":
                {
                    // Stammstück mit Rinde, Aststummeln und Moos; mehrere liegen Stoss an Stoss
                    const int M = 14; var ring = new List<Vector3[]>(); for (int i = 0; i <= 7; i++) { double x = -0.72 + 1.44 * i / 7; var q = new Vector3[M]; for (int j = 0; j < M; j++) { double a = Math.Tau * j / M, rr = 0.30 + 0.018 * Math.Sin(a * 5 + i * 0.7) + 0.012 * N(); q[j] = P(x, Math.Cos(a) * rr, 0.27 + Math.Sin(a) * rr); } ring.Add(q); } k.Skin(ring, Bark, true, null, (i, j) => { double a = Math.Tau * j / M; return Math.Sin(a) > 0.55 && (i * 7 + j * 3) % 5 < 2 ? Moss : Bark.Darkened(0.25f * ((i * 5 + j * 11) % 4) / 4f); });
                    foreach (int s in new[] { -1, 1 }) { var c = P(s * 0.721, 0, 0.27); for (int j = 0; j < M; j++) { var a = ring[s < 0 ? 0 : 7][j]; var b = ring[s < 0 ? 0 : 7][(j + 1) % M]; var a2 = c.Lerp(a, 0.55f); var b2 = c.Lerp(b, 0.55f); k.Quad(a, b, b2, a2, new Vector3(s, 0, 0), Cut.Darkened(0.15f)); k.Tri(a2, b2, c, new Vector3(s, 0, 0), Cut.Darkened(0.32f)); } }
                    k.Rod(P(0.2, 0.18, 0.45), P(0.42, 0.42, 0.78), 0.05, Bark, 7, 0.035); k.Rod(P(-0.35, -0.2, 0.42), P(-0.42, -0.5, 0.50), 0.04, Bark, 7, 0.03); break;
                }
            case "stump":
                {
                    const int M = 16; var a = new Vector3[M]; var b = new Vector3[M]; var c = new Vector3[M]; for (int j = 0; j < M; j++) { double w = Math.Tau * j / M, f = 1 + 0.30 * Math.Pow(Math.Max(0, Math.Sin(w * 2.5 + 0.6)), 2); a[j] = P(Math.Cos(w) * 0.46 * f, Math.Sin(w) * 0.46 * f, -0.12); b[j] = P(Math.Cos(w) * 0.31, Math.Sin(w) * 0.31, 0.18); c[j] = P(Math.Cos(w) * 0.28, Math.Sin(w) * 0.28, 0.46 + 0.05 * Math.Sin(w * 3) + 0.03 * N()); } k.Skin(new[] { a, b, c }, Bark, true); var m = P(0, 0, 0.47); for (int j = 0; j < M; j++) k.Tri(c[j], c[(j + 1) % M], m, Vector3.Up, Cut.Darkened(0.1f + 0.15f * (float)N())); for (int j = 0; j < 5; j++) { double w = Math.Tau * j / 5 + 0.3; k.Rod(P(Math.Cos(w) * 0.38, Math.Sin(w) * 0.38, 0.02), P(Math.Cos(w) * 0.85, Math.Sin(w) * 0.85, -0.12), 0.085, Bark.Darkened(0.1f), 7, 0.035); } break;
                }
            case "mound":
                {
                    // Rübenmiete: langer Erdwall über Stroh, unten schauen die Rüben heraus
                    var ring = new List<Vector3[]>(); const int M = 13; for (int i = 0; i <= 6; i++) { double x = -0.92 + 1.84 * i / 6; var q = new Vector3[M]; for (int j = 0; j < M; j++) { double t = j / (M - 1.0) * 2 - 1, h = 1.02 * Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Abs(t), 1.7)), 0.85) + 0.055 * Math.Sin(i * Math.Tau / 3 + j * 1.7) * (1 - Math.Abs(t)); q[j] = P(x, t * 1.12, h - 0.06); } ring.Add(q); } k.Skin(ring, Soil, false, P(0, 0, -1), (i, j) => Soil.Darkened(0.28f * ((i * 7 + j * 5) % 6) / 6f));
                    for (int i = 0; i < 150; i++) { double t = -0.95 + 1.9 * N(), h = 1.02 * Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Abs(t), 1.7)), 0.85) - 0.07; k.Ball(P(-0.9 + 1.8 * N(), t * 1.12, h), new Vector3(F(0.05, 0.15), F(0.035, 0.07), F(0.05, 0.14)), 6, Soil.Darkened((float)N() * 0.4f)); } for (int i = 0; i < 40; i++) { double t = -0.8 + 1.6 * N(), h = 1.02 * Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Abs(t), 1.7)), 0.85) - 0.03; var p = P(-0.9 + 1.8 * N(), t * 1.12, h); k.Rod(p, p + new Vector3(F(-0.14, 0.14), F(0.0, 0.06), F(-0.12, 0.12)), 0.006, Hay, 3); }
                    foreach (int s in new[] { -1, 1 }) { for (int j = 0; j + 1 < M; j++) { var a = ring[s < 0 ? 0 : 6][j]; var b = ring[s < 0 ? 0 : 6][j + 1]; k.Tri(a, b, P(s * 0.92, 0, -0.1), new Vector3(s, 0, 0), Soil.Darkened(0.2f)); } for (int i = 0; i < 15; i++) { double x = -0.88 + 1.76 * N(); k.Ball(P(x, s * (0.98 + 0.16 * N()), 0.05 + 0.08 * N()), new Vector3(0.085f, 0.075f, 0.085f), 7, new Color(0.34f, 0.25f, 0.17f, 0.6f).Darkened((float)N() * 0.35f)); } for (int i = 0; i < 26; i++) { var p = P(-0.9 + 1.8 * N(), s * (0.86 + 0.2 * N()), 0.14 + 0.16 * N()); k.Rod(p, p + new Vector3(F(-0.12, 0.12), F(-0.10, 0.02), s * F(0.05, 0.16)), 0.006, Hay, 3); } } break;
                }
            case "boulder":
                {
                    // Findling: aus schrägen Ebenen geschnittener Stein, Kanten leicht gerundet, halb im Boden
                    for (int q = 0; q < 3; q++)
                    {
                        var o = q switch { 0 => P(0, 0, 0.30), 1 => P(0.78, 0.60, 0.08), _ => P(-0.86, -0.42, 0.10) }; var sz = q switch { 0 => new Vector3(1.05f, 0.92f, 0.82f), 1 => new Vector3(0.40f, 0.34f, 0.36f), _ => new Vector3(0.34f, 0.30f, 0.40f) }; var pl = new List<(Vector3 n, float h)>(); for (int i = 0; i < 15; i++) { double y = 1 - 2 * (i + 0.5) / 15, w = i * 2.39996 + q; double c = Math.Sqrt(1 - y * y); var n = new Vector3((float)(Math.Cos(w) * c) + F(-0.25, 0.25), (float)y + F(-0.2, 0.2), (float)(Math.Sin(w) * c) + F(-0.25, 0.25)).Normalized(); pl.Add((n, F(0.74, 0.98))); }
                        const int A = 30, B = 18; var ring = new List<Vector3[]>(); for (int i = 0; i <= B; i++) { double e = -Math.PI / 2 + Math.PI * i / B; var g = new Vector3[A]; for (int j = 0; j < A; j++) { double w = Math.Tau * j / A; var d = new Vector3((float)(Math.Cos(w) * Math.Cos(e)), (float)Math.Sin(e), (float)(Math.Sin(w) * Math.Cos(e))); double sum = 0; foreach (var (n, h) in pl) { double t = d.Dot(n) / h; if (t > 0) sum += Math.Pow(t, 14); } double r0 = Math.Pow(sum, -1 / 14.0) * (1 + 0.018 * Math.Sin(d.X * 17 + d.Y * 11) + 0.014 * Math.Sin(d.Z * 23 - d.Y * 19)); g[j] = o + d * (float)r0 * sz; } ring.Add(g); }
                        k.Skin(ring, Rock, true, null, (i, j) => { double m = Math.Sin(i * 0.9 + j * 0.55) + Math.Sin(j * 1.3 - i * 0.4); return i >= B - 6 && m > 0.7 ? Rock.Lerp(Moss, 0.6f) : i < 8 ? Rock.Darkened(0.25f) : Rock.Darkened(0.10f * ((i * 3 + j * 7) % 5) / 5f); });
                    } break;
                }
            case "dung":
                {
                    // Misthaufen in einer Bretterwand auf drei Seiten
                    for (int i = 0; i < 190; i++) { double a = Math.Tau * N(), q = Math.Sqrt(N()), x = Math.Cos(a) * q * 1.35, y = Math.Sin(a) * q * 1.15, h = 0.92 * (1 - q * q * 0.85); k.Ball(P(x, y, h * 0.92 - 0.04), new Vector3(F(0.14, 0.30), F(0.07, 0.13), F(0.14, 0.28)), 6, (N() < 0.35 ? Hay.Darkened(0.35f) : new Color(0.120f, 0.088f, 0.055f, 0.6f)).Darkened((float)N() * 0.35f)); } for (int i = 0; i < 240; i++) { double a = Math.Tau * N(), q = Math.Sqrt(N()); var p = P(Math.Cos(a) * q * 1.4, Math.Sin(a) * q * 1.2, 0.95 * (1 - q * q * 0.85) + 0.05); k.Rod(p, p + new Vector3(F(-0.2, 0.2), F(-0.05, 0.10), F(-0.2, 0.2)), 0.0055, Hay.Darkened(0.2f), 3); }
                    void Wand(double x0, double y0, double x1, double y1) { double L = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)); int n = (int)(L / 1.1) + 1; for (int i = 0; i <= n; i++) k.Box(x0 + (x1 - x0) * i / n - 0.05, x0 + (x1 - x0) * i / n + 0.05, y0 + (y1 - y0) * i / n - 0.05, y0 + (y1 - y0) * i / n + 0.05, -0.3, 0.86, Oak.Darkened(0.2f), 0.01); for (int j = 0; j < 4; j++) { double z = 0.06 + j * 0.19; if (Math.Abs(x1 - x0) > 0.1) k.Box(x0, x1, y0 - 0.02, y0 + 0.02, z, z + 0.17, Oak.Darkened((float)N() * 0.3f), 0.006); else k.Box(x0 - 0.02, x0 + 0.02, Math.Min(y0, y1), Math.Max(y0, y1), z, z + 0.17, Oak.Darkened((float)N() * 0.3f), 0.006); } } Wand(-1.55, -1.32, 1.55, -1.32); Wand(-1.55, -1.32, -1.55, 1.2); Wand(1.55, -1.32, 1.55, 1.2); k.Rod(P(0.4, 0.1, 0.75), P(0.75, 0.35, 1.9), 0.018, Oak.Lightened(0.15f), 6); break;
                }
            case "cart":
                {
                    // Leiterwagen: vier Speichenräder, Langbaum, schräge Leitern, Deichsel am Boden, Heurest
                    void Rad(double x, double y, double R) { int s = Math.Sign(y); var o = P(x, y, R); k.Lathe(o, new Vector3(0, 0, s), new[] { (R - 0.07, -0.03), (R, -0.03), (R, 0.03), (R - 0.07, 0.03), (R - 0.07, -0.03) }, 22, Oak); k.Lathe(o, new Vector3(0, 0, s), new[] { (R, -0.032), (R + 0.012, -0.032), (R + 0.012, 0.032), (R, 0.032) }, 22, Iron); k.Rod(P(x, y - s * 0.12, R), P(x, y + s * 0.14, R), 0.075, Oak.Darkened(0.2f), 10); for (int i = 0; i < 10; i++) { double a = Math.Tau * i / 10; k.Rod(o, o + new Vector3((float)Math.Cos(a), (float)Math.Sin(a), 0) * (float)(R - 0.05), 0.021, Oak, 6, 0.017); } }
                    foreach (int s in new[] { -1, 1 }) { Rad(0.95, s * 0.66, 0.40); Rad(-0.95, s * 0.66, 0.50); double y0 = s * 0.40, y1 = s * 0.86; k.Rod(P(-1.55, y0, 0.80), P(1.5, y0, 0.78), 0.038, Oak, 7); k.Rod(P(-1.6, y1, 1.52), P(1.55, y1, 1.50), 0.034, Oak, 7); for (int i = 0; i < 12; i++) { double x = -1.45 + i * 0.262; k.Rod(P(x, y0, 0.80), P(x, y1, 1.51), 0.015, Oak.Lightened(0.05f), 5); } } k.Rod(P(-1.2, 0, 0.62), P(1.2, 0, 0.55), 0.055, Oak.Darkened(0.1f), 8); foreach (double x in new[] { 0.95, -0.95 }) { double z = x > 0 ? 0.40 : 0.50; k.Box(x - 0.06, x + 0.06, -0.58, 0.58, z - 0.05, z + 0.07, Oak.Darkened(0.15f), 0.01); k.Box(x - 0.07, x + 0.07, -0.46, 0.46, z + 0.07, 0.78, Oak.Darkened(0.05f), 0.01); } for (int i = 0; i < 4; i++) k.Box(-1.5, 1.45, -0.38 + i * 0.19, -0.21 + i * 0.19, 0.79, 0.825, Oak.Darkened((float)N() * 0.25f), 0.004);
                    k.Rod(P(1.0, 0, 0.45), P(3.1, 0.35, 0.07), 0.04, Oak, 7, 0.03); for (int i = 0; i < 260; i++) { var p = P(-1.3 + 2.4 * N(), -0.42 + 0.84 * N(), 0.86 + 0.26 * N() * N()); k.Rod(p, p + new Vector3(F(-0.25, 0.25), F(-0.05, 0.09), F(-0.2, 0.2)), 0.006, Hay.Darkened((float)N() * 0.3f), 3); } break;
                }
            case "crates":
                {
                    void Kiste(double x, double y, double z, double a, double l, double b, double h) { int n0 = k.Count; int m = 4; for (int i = 0; i < m; i++) { double z0 = h * i / m; foreach (int s in new[] { -1, 1 }) { k.Box(-l / 2, l / 2, s * b / 2 - 0.012, s * b / 2 + 0.012, z0 + 0.004, z0 + h / m - 0.004, Oak.Lightened(0.06f).Darkened((float)N() * 0.3f), 0.003); k.Box(s * l / 2 - 0.012, s * l / 2 + 0.012, -b / 2, b / 2, z0 + 0.004, z0 + h / m - 0.004, Oak.Lightened(0.06f).Darkened((float)N() * 0.3f), 0.003); } } for (int i = 0; i < 4; i++) k.Box(-l / 2, l / 2, -b / 2 + b * i / 4 + 0.003, -b / 2 + b * (i + 1) / 4 - 0.003, h - 0.01, h + 0.015, Oak.Lightened(0.10f).Darkened((float)N() * 0.2f), 0.003); foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) k.Box(s * (l / 2 - 0.05) - 0.03, s * (l / 2 - 0.05) + 0.03, t * (b / 2 + 0.02) - 0.012, t * (b / 2 + 0.02) + 0.012, 0, h, Oak, 0.003); k.Transform(n0, new Transform3D(new Basis(Vector3.Up, (float)a), P(x, y, z))); }
                    void Fass(double x, double y) { k.Lathe(P(x, y, 0), Vector3.Up, new[] { (0.0, 0.02), (0.23, 0.02), (0.24, 0.0), (0.285, 0.22), (0.30, 0.42), (0.285, 0.62), (0.24, 0.84), (0.225, 0.82), (0.0, 0.81) }, 18, Oak); foreach (var (z, q) in new[] { (0.09, 0.262), (0.27, 0.298), (0.58, 0.294), (0.76, 0.258) }) k.Lathe(P(x, y, z - 0.02), Vector3.Up, new[] { (q, 0.0), (q + 0.008, 0.0), (q + 0.006, 0.04), (q, 0.04) }, 18, Iron); }
                    Kiste(-0.35, -0.22, 0, 0.12, 0.85, 0.55, 0.50); Kiste(-0.28, -0.20, 0.515, -0.25, 0.70, 0.48, 0.44); Kiste(0.42, -0.40, 0, 0.5, 0.60, 0.45, 0.42); Fass(0.40, 0.32); Fass(-0.22, 0.48); break;
                }
            case "well":
                {
                    // Ziehbrunnen: gemauerter Ring, Gabelpfosten, Schwingbaum mit Eimer
                    for (int row = 0; row < 4; row++) for (int i = 0; i < 14; i++) { double a = Math.Tau * (i + row % 2 * 0.5) / 14; int n0 = k.Count; k.Box(-0.19, 0.19, -0.13, 0.13, 0, 0.215, Rock.Lightened(0.06f).Darkened((float)N() * 0.35f), 0.03); k.Transform(n0, new Transform3D(new Basis(Vector3.Up, -(float)a + Mathf.Pi / 2), P(Math.Cos(a) * 0.78, Math.Sin(a) * 0.78, -0.02 + row * 0.22))); } k.Lathe(P(0, 0, 0.86), Vector3.Up, new[] { (0.64, 0.0), (0.92, 0.0), (0.94, 0.05), (0.90, 0.09), (0.64, 0.09), (0.64, 0.0) }, 20, Oak); k.Lathe(P(0, 0, 0.55), Vector3.Up, new[] { (0.66, 0.0), (0.0, 0.0) }, 16, new Color(0.012f, 0.016f, 0.018f, 0.1f));
                    k.Rod(P(-2.0, 0, -0.4), P(-2.0, 0, 3.1), 0.105, Bark, 9, 0.085); foreach (int s in new[] { -1, 1 }) k.Rod(P(-2.0, 0, 3.05), P(-2.0, s * 0.22, 3.55), 0.055, Bark, 7); k.Rod(P(-2.0, -0.2, 3.35), P(-2.0, 0.2, 3.35), 0.02, Iron, 6); k.Rod(P(-4.4, 0, 2.0), P(0.0, 0, 5.85), 0.085, Bark.Lightened(0.05f), 8, 0.045); k.Box(-4.7, -4.1, -0.16, 0.16, 1.62, 2.0, Rock, 0.05); k.Rod(P(0.0, 0, 5.8), P(0.0, 0, 1.55), 0.016, Oak, 5); k.Lathe(P(0, 0, 1.18), Vector3.Up, new[] { (0.0, 0.0), (0.12, 0.0), (0.155, 0.30), (0.14, 0.30), (0.11, 0.05), (0.0, 0.05) }, 14, Oak); break;
                }
            case "trough":
                {
                    foreach (int s in new[] { -1, 1 }) { k.Box(-0.95, 0.95, s * 0.36 - 0.075, s * 0.36 + 0.075, -0.05, 0.66, Rock, 0.03); k.Box(s * 0.90 - 0.075, s * 0.90 + 0.075, -0.32, 0.32, -0.05, 0.66, Rock.Darkened(0.06f), 0.03); } k.Box(-0.88, 0.88, -0.33, 0.33, -0.05, 0.20, Rock.Darkened(0.2f), 0.01); k.Box(-0.84, 0.84, -0.30, 0.30, 0.50, 0.53, new Color(0.035f, 0.055f, 0.06f, 0.1f), 0); k.Box(-1.12, -0.96, -0.12, 0.12, -0.2, 1.35, Oak, 0.02); k.Rod(P(-1.0, 0, 1.12), P(-0.70, 0, 1.05), 0.03, Iron, 8); break;
                }
            case "shrine":
                {
                    k.Box(-0.42, 0.42, -0.42, 0.42, -0.2, 0.22, Rock, 0.03); k.Box(-0.30, 0.30, -0.30, 0.30, 0.2, 0.42, Putz.Darkened(0.12f), 0.02); k.Box(-0.20, 0.20, -0.20, 0.20, 0.42, 1.45, Putz, 0.025); k.Box(-0.28, 0.28, -0.28, 0.28, 1.45, 1.55, Rock, 0.02); k.Box(-0.26, 0.26, -0.26, 0.26, 1.55, 2.12, Putz, 0.02); k.Box(0.255, 0.27, -0.17, 0.17, 1.62, 2.04, new Color(0.03f, 0.05f, 0.09f, 0.1f), 0.002); k.Rod(P(0.275, 0, 1.68), P(0.275, 0, 1.98), 0.012, new Color(0.35f, 0.27f, 0.10f, 0.3f), 5); k.Rod(P(0.275, -0.08, 1.88), P(0.275, 0.08, 1.88), 0.012, new Color(0.35f, 0.27f, 0.10f, 0.3f), 5); var t = P(0, 0, 2.50); Vector3[] c = { P(-0.36, -0.36, 2.10), P(0.36, -0.36, 2.10), P(0.36, 0.36, 2.10), P(-0.36, 0.36, 2.10) }; for (int i = 0; i < 4; i++) k.Tri(c[i], c[(i + 1) % 4], t, (c[i] + c[(i + 1) % 4]) / 2 - P(0, 0, 2.1) + Vector3.Up * 0.2f, new Color(0.26f, 0.105f, 0.062f, 0.2f)); k.Rod(t, t + Vector3.Up * 0.36f, 0.016, Iron, 6); k.Rod(t + new Vector3(0, 0.24f, -0.09f), t + new Vector3(0, 0.24f, 0.09f), 0.014, Iron, 6); break;
                }
            case "sack":
                {
                    // Sandsackwall: versetzte Lagen, oben unregelmässig
                    for (int row = 0; row < 6; row++) for (int d = 0; d < (row < 3 ? 2 : 1); d++) for (int i = 0; i < 3; i++) { if (row == 5 && i == 1) continue; double x = -0.46 + i * 0.46 + (row % 2) * 0.12 - 0.06, y = row < 3 ? -0.17 + d * 0.34 : 0; int n0 = k.Count; k.Ball(Vector3.Zero, new Vector3(0.27f, 0.095f, 0.185f), 9, Sack.Darkened((float)N() * 0.32f)); k.Transform(n0, new Transform3D(new Basis(Vector3.Up, F(-0.12, 0.12)) * new Basis(Vector3.Back, F(-0.05, 0.05)), P(x, y, 0.07 + row * 0.155))); } break;
                }
            case "igel":
                {
                    // Tschechenigel: drei gekreuzte Winkelträger mit Knotenblech
                    foreach (var (d, u) in new[] { (new Vector3(1, 0.95f, 0.25f), new Vector3(0, 1, 0)), (new Vector3(-0.75f, 0.95f, 0.85f), new Vector3(1, 0, 0)), (new Vector3(-0.25f, 0.95f, -1.0f), new Vector3(0, 1, 0)) }) { var x = d.Normalized(); var y = (u - x * u.Dot(x)).Normalized(); var z = x.Cross(y); int n0 = k.Count; k.Box(-0.88, 0.88, -0.07, 0.07, -0.07, -0.055, Iron.Lerp(Rust, 0.5f), 0.003); k.Box(-0.88, 0.88, -0.07, -0.055, -0.07, 0.07, Iron.Lerp(Rust, 0.7f), 0.003); k.Transform(n0, new Transform3D(new Basis(x, y, z), P(0, 0, 0.60))); } int n1 = k.Count; k.Box(-0.16, 0.16, -0.16, 0.16, -0.012, 0.012, Rust, 0.004); k.Transform(n1, new Transform3D(new Basis(Vector3.Right, 0.9f), P(0, 0, 0.60))); break;
                }
        }
        return k.Build(Stoff());
    }
    /// <summary>zwei Meter Stacheldraht: Schrägpfähle, gespannte Drähte und eine Rolle dazwischen</summary>
    public static Mesh Wire()
    {
        var k = new MeshKit { Weld = true, Grain = true }; var w = new Color(0.075f, 0.062f, 0.052f, 0.3f); var r = new Random(5); foreach (int s in new[] { -1, 1 }) { k.Rod(P(0.05, s * 0.45, -0.25), P(0.05 + 0.06 * s, s * 0.32, 0.98), 0.036, Bark, 7, 0.030); foreach (double z in new[] { 0.25, 0.55, 0.88 }) { double y = s * (0.45 - 0.13 * z); var a = P(0.05, y, z); for (int i = 1; i <= 4; i++) { var b = P(0.05 + 0.5 * i, y + 0.01 * s, z - 0.05 * Math.Sin(Math.PI * i / 4)); k.Rod(a, b, 0.0045, w, 3); a = b; } for (int i = 0; i < 8; i++) { var p = P(0.15 + i * 0.24, y, z - 0.03); k.Rod(p - new Vector3(0.012f, 0.022f, 0.01f), p + new Vector3(0.012f, 0.022f, 0.01f), 0.003, w, 3); } } }
        Vector3 q0 = Vector3.Zero; for (int i = 0; i <= 96; i++) { double a = Math.Tau * i / 16, x = 0.02 + 2.0 * i / 96; var q = P(x + 0.05 * Math.Sin(a * 3), Math.Cos(a) * 0.36, 0.40 + Math.Sin(a) * 0.36); if (i > 0) k.Rod(q0, q, 0.0045, w, 3); if (i % 3 == 0) k.Rod(q - new Vector3(0.018f, 0.012f, 0.01f), q + new Vector3(0.018f, 0.012f, 0.01f), 0.003, w, 3); q0 = q; } return k.Build(Stoff());
    }
}
