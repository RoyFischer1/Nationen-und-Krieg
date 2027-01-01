using Godot;
using System;
using System.Collections.Generic;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

/// <summary>Was Soldaten an Geländewagen und Zugmaschinen schnallen: gerollte Planen, Kanister, Schanzzeug, Rucksäcke, Kisten, Seil. Nur Tabelle und Bausteine, die Fahrzeuge selbst bleiben unverändert.</summary>
public partial class VehiclePlan
{
    /// <summary>Stück und Lage: r Rolle quer (x, Höhe, halbe Länge, Radius), k Kanister (x, y, Unterkante), s Spaten und Axt an der Seite (x hinten, y, Höhe), g Gepäckstück (x, y, Unterkante, Grösse), b Kiste (x, y, Unterkante, Länge), t Seilrolle (x, y, Höhe; liegend), m Spiegel (x, y, Höhe), d Decke längs (x, y, Höhe, halbe Länge)</summary>
    static readonly Dictionary<string, (char art, double x, double y, double z, double q)[]> dabei = new()
    {
        ["us_jeep"] = new[] { ('r', -1.36, 0.60, 1.00, 0.060), ('k', -1.58, -0.46, 0.50, 0.0), ('s', -0.95, -0.765, 0.70, 0.0), ('g', -1.22, 0.42, 0.70, 0.9), ('g', -1.20, -0.36, 0.70, 0.8), ('t', 1.54, 0.0, 0.66, 0.16), ('m', 0.42, 0.66, 1.16, 0.0) },
        ["us_dodge"] = new[] { ('r', -2.00, 0.74, 1.33, 0.085), ('k', 0.05, 0.99, 0.60, 0.0), ('k', -0.16, 0.99, 0.60, 0.0), ('s', -1.95, -0.91, 1.02, 0.0), ('g', -1.80, 0.40, 0.90, 1.0), ('g', -1.78, -0.10, 0.76, 1.1), ('b', -1.70, -0.52, 0.76, 0.50), ('m', 0.58, 0.88, 1.54, 0.0), ('m', 0.58, -0.88, 1.54, 0.0) },
        ["su_gaz64"] = new[] { ('r', -1.38, 0.56, 1.03, 0.065), ('s', -1.42, -0.685, 0.76, 0.0), ('k', 0.02, 0.79, 0.50, 0.0), ('g', -1.28, -0.30, 0.72, 0.85), ('m', 0.46, 0.62, 1.22, 0.0) },
        ["pl_lazik"] = new[] { ('s', -0.50, -0.655, 0.66, 0.0), ('k', -0.02, 0.80, 0.46, 0.0), ('g', -1.22, 0.30, 0.74, 0.85), ('g', -1.24, -0.22, 0.74, 0.8), ('m', 0.52, 0.64, 1.24, 0.0) },
        ["it_508"] = new[] { ('s', -0.50, -0.655, 0.66, 0.0), ('k', -0.02, 0.80, 0.46, 0.0), ('k', -0.22, 0.80, 0.46, 0.0), ('g', -1.22, 0.30, 0.74, 0.85), ('m', 0.52, 0.64, 1.24, 0.0) },
        ["de_kubel"] = new[] { ('s', -0.66, -0.725, 0.70, 0.0), ('k', -0.02, 0.86, 0.44, 0.0), ('m', 0.56, 0.74, 1.14, 0.0) },
        ["it_tl37"] = new[] { ('r', -1.82, 0.80, 1.47, 0.085), ('s', -1.80, -0.93, 1.18, 0.0), ('s', -1.80, 0.93, 1.18, 0.0), ('k', 0.36, 0.98, 0.84, 0.0), ('k', 0.15, 0.98, 0.84, 0.0), ('g', -1.66, 0.52, 1.02, 1.1), ('g', -1.68, 0.06, 1.02, 1.0), ('b', -1.66, -0.50, 1.02, 0.55), ('m', 0.54, 0.80, 1.78, 0.0) },
        ["fr_w15"] = new[] { ('r', -2.12, 0.78, 1.30, 0.085), ('s', -2.10, -0.91, 0.94, 0.0), ('k', 0.42, 0.98, 0.56, 0.0), ('g', -1.96, 0.50, 0.80, 1.1), ('g', -1.98, 0.02, 0.80, 1.0), ('b', -1.96, -0.52, 0.80, 0.55), ('m', 0.70, 0.78, 1.58, 0.0) },
        ["uk_quad"] = new[] { ('s', -1.00, -1.005, 0.92, 0.0), ('m', 1.02, 1.02, 1.62, 0.0), ('m', 1.02, -1.02, 1.62, 0.0) },
        ["pl_c4p"] = new[] { ('r', -0.16, 0.86, 1.62, 0.10), ('s', -2.10, -1.02, 1.00, 0.0), ('m', 1.16, 0.98, 1.62, 0.0) },
    };
    void Zubehoer()
    {
        if (!dabei.TryGetValue(id, out var l)) return; var k = new MeshKit { Weld = true }; string land = id[..2]; Color tuch = land switch { "us" => new(0.170f, 0.160f, 0.095f), "su" => new(0.175f, 0.155f, 0.090f), "de" => new(0.165f, 0.160f, 0.115f), _ => new(0.190f, 0.165f, 0.105f) }, leder = new(0.085f, 0.052f, 0.030f), holz = new(0.235f, 0.160f, 0.090f), lack = Paint.Darkened(0.10f), kann = land is "us" ? Paint.Darkened(0.05f) : land == "de" ? Paint.Darkened(0.18f) : Paint.Darkened(0.12f); int nr = 0;
        foreach (var (art, x, y, z, q) in l)
        {
            nr++; double s = y >= 0 ? 1 : -1; switch (art)
            {
                case 'r': { var rs = new List<Vector3[]>(); for (int i = 0; i <= 22; i++) { double u = i / 11.0 - 1, rr = q * (1 + 0.05 * Math.Sin(i * 1.9) - 0.10 * Math.Pow(Math.Abs(u), 10)); var ring = new Vector3[13]; for (int j = 0; j <= 12; j++) { double w = Math.Tau * j / 12; ring[j] = P(x + Math.Cos(w) * rr * 1.06, u * y, z + Math.Sin(w) * rr * 0.94 - 0.006 * (1 - u * u)); } rs.Add(ring); } k.Skin(rs, tuch, false, P(x, 0, z)); foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 4; j++) k.Lathe(P(x, e * y, z), new Vector3(0, 0, e), new[] { (q * (0.95 - j * 0.22), 0.002 + j * 0.003), (q * (0.80 - j * 0.22), 0.012 + j * 0.003), (Math.Max(0, q * (0.73 - j * 0.22)), 0.0 + j * 0.003) }, 14, tuch.Darkened(0.10f + 0.06f * j)); foreach (double u in new[] { -0.62, 0.0, 0.62 }) k.Rod(P(x, u * y - 0.014, z), P(x, u * y + 0.014, z), q * 1.08, leder, 16); break; }
                case 'k': { k.Box(x - 0.085, x + 0.085, y - 0.17, y + 0.17, z, z + 0.43, kann, 0.028); foreach (int e in new[] { -1, 1 }) { k.Rod(P(x + e * 0.087, y - 0.11, z + 0.07), P(x + e * 0.087, y + 0.11, z + 0.36), 0.008, kann.Darkened(0.1f), 5); k.Rod(P(x + e * 0.087, y + 0.11, z + 0.07), P(x + e * 0.087, y - 0.11, z + 0.36), 0.008, kann.Darkened(0.1f), 5); } for (int i = -1; i <= 1; i++) k.Rod(P(x + i * 0.05, y - 0.07, z + 0.455), P(x + i * 0.05, y + 0.07, z + 0.455), 0.009, kann, 6); k.Rod(P(x, y + s * 0.13, z + 0.42), P(x, y + s * 0.15, z + 0.47), 0.028, Steel, 10); k.Box(x - 0.092, x + 0.092, y - 0.176, y + 0.176, z + 0.20, z + 0.225, leder, 0.003); k.Box(x - 0.10, x + 0.10, y - 0.18, y + 0.18, z - 0.02, z + 0.03, lack, 0.005); break; }
                case 's': { double L = 0.95; k.Rod(P(x + 0.26, y, z), P(x + L, y, z), 0.014, holz, 7); k.Rod(P(x + L - 0.02, y, z - 0.05), P(x + L - 0.02, y, z + 0.05), 0.013, holz, 6); var bl = new List<Vector2> { new((float)x, 0), new((float)x + 0.05f, 0.08f), new((float)x + 0.24f, 0.10f), new((float)x + 0.26f, 0.02f), new((float)x + 0.26f, -0.02f), new((float)x + 0.24f, -0.10f), new((float)x + 0.05f, -0.08f) }; for (int i = 0; i < bl.Count; i++) k.Tri(P(x + 0.15, y + s * 0.012, z), P(bl[i].X, y + s * 0.006, z + bl[i].Y), P(bl[(i + 1) % bl.Count].X, y + s * 0.006, z + bl[(i + 1) % bl.Count].Y), new Vector3(0, 0, (float)s), Steel); k.Rod(P(x + 0.20, y, z - 0.085), P(x + 0.90, y, z - 0.085), 0.013, holz.Darkened(0.1f), 7); k.Box(x + 0.18, x + 0.24, y - 0.010, y + 0.010, z - 0.20, z - 0.05, Steel, 0.004); foreach (double e in new[] { 0.36, 0.78 }) { k.Box(x + e - 0.014, x + e + 0.014, y - 0.02, y + 0.02, z - 0.11, z + 0.025, leder, 0.003); } break; }
                case 'g': { int n0 = k.Count; k.Box(-0.13 * q, 0.13 * q, -0.17 * q, 0.17 * q, 0, 0.36 * q, tuch.Darkened(0.05f * (nr % 3)), 0.05); k.Box(-0.145 * q, 0.10 * q, -0.175 * q, 0.175 * q, 0.24 * q, 0.375 * q, tuch.Lightened(0.03f), 0.04); k.Rod(P(-0.0, -0.17 * q, 0.41 * q), P(0.0, 0.17 * q, 0.41 * q), 0.055 * q, tuch.Darkened(0.12f), 12); foreach (int e in new[] { -1, 1 }) k.Box(-0.15 * q, 0.135 * q, e * 0.08 * q - 0.012, e * 0.08 * q + 0.012, 0.02, 0.385 * q, leder, 0.003); k.Transform(n0, new Transform3D(new Basis(Vector3.Up, 0.25f * (nr % 3 - 1)) * new Basis(Vector3.Back, -0.08f), P(x, y, z))); break; }
                case 'b': { k.Box(x - 0.15, x + 0.15, y - q / 2, y + q / 2, z, z + 0.24, lack.Lerp(holz, 0.35f), 0.008); foreach (double e in new[] { -0.3, 0.3 }) k.Box(x - 0.156, x + 0.156, y + e * q - 0.018, y + e * q + 0.018, z - 0.002, z + 0.248, Steel, 0.003); k.Box(x - 0.155, x + 0.155, y - q / 2 - 0.004, y + q / 2 + 0.004, z + 0.185, z + 0.195, Dark, 0.001); break; }
                case 't': { for (int i = 0; i < 4; i++) { var c = new List<Vector3>(); double rr = q - i % 2 * 0.022, h = z + (i / 2) * 0.022; for (int j = 0; j < 20; j++) { double w0 = Math.Tau * j / 20, w1 = Math.Tau * (j + 1) / 20; k.Rod(P(x + Math.Cos(w0) * rr * 0.55, y + Math.Sin(w0) * rr * 1.6, h), P(x + Math.Cos(w1) * rr * 0.55, y + Math.Sin(w1) * rr * 1.6, h), 0.012, new Color(0.30f, 0.245f, 0.15f), 5); } } break; }
                case 'm': { k.Rod(P(x, y - s * 0.04, z - 0.14), P(x + 0.03, y + s * 0.10, z), 0.007, Dark, 5); k.Ball(P(x + 0.03, y + s * 0.11, z + 0.01), new(0.012f, 0.062f, 0.062f), 14, lack); k.Ball(P(x + 0.020, y + s * 0.11, z + 0.01), new(0.008f, 0.052f, 0.052f), 14, new Color(0.22f, 0.22f, 0.21f, 0.5f)); break; }
            }
        }
        Inst(1, k, Ground.Mat(1.15f, 0.6f));
    }
}
