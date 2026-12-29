using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

/// <summary>
/// Lehmmauern in einem Stück: der Querschnitt läuft ohne Naht die Linie entlang, Ecken sind auf Gehrung geschnitten, freie Enden abgerundet,
/// am Bruch liegen die einzelnen Ziegel. Je Feld von 48 m ein Netz (nah und fern); neu gebaut wird nur, was sich geändert hat.
/// </summary>
public partial class Ground
{
    enum Schluss { Frei, Gehrung, Ansatz, Bruch }
    const int MF = 48; readonly Dictionary<(int, int), (int key, MeshInstance3D hi, MeshInstance3D lo)> mauern = new();
    static readonly (double z, double y, bool k)[] Quer = { (0.262, -0.45, false), (0.240, 0.04, false), (0.224, 0.32, false), (0.208, 0.70, false), (0.196, -0.17, true), (0.176, -0.075, true), (0.134, -0.012, true), (0.070, 0.022, true), (0, 0.032, true), (-0.070, 0.022, true), (-0.134, -0.012, true), (-0.176, -0.075, true), (-0.196, -0.17, true), (-0.208, 0.70, false), (-0.224, 0.32, false), (-0.240, 0.04, false), (-0.262, -0.45, false) };
    static readonly (double z, double y, bool k)[] QuerFern = { (0.262, -0.45, false), (0.214, 0.55, false), (0.192, -0.12, true), (0.090, 0.015, true), (-0.090, 0.015, true), (-0.192, -0.12, true), (-0.214, 0.55, false), (-0.262, -0.45, false) };
    /// <summary>Krone: langgezogene Wellen aus Lage auf der Karte, damit sie über Ecken und Anschlüsse weiterlaufen</summary>
    static double Krone(double x, double y) => 1.115 + 0.034 * Math.Sin(x * 0.83 + y * 0.31) * Math.Sin(y * 0.71 - x * 0.22 + 1) + 0.024 * Math.Sin(x * 2.1 + y * 1.3) + 0.014 * Math.Sin(x * 3.7 - y * 4.3 + 2);

    void Lehmmauern()
    {
        var walls = M.Barriers.Where(b => b.Kind == "wall").ToList(); static (long, long) K(double x, double y) => ((long)Math.Round(x * 20), (long)Math.Round(y * 20)); var knoten = new Dictionary<(long, long), List<(Barrier b, int e)>>(); foreach (var b in walls) foreach (var (x, y, e) in new[] { (b.X0, b.Y0, 0), (b.X1, b.Y1, 1) }) { var k = K(x, y); if (!knoten.TryGetValue(k, out var l)) knoten[k] = l = new(); l.Add((b, e)); }
        static (double x, double y) Weg(Barrier b, int e) { double L = Math.Max(1e-6, M_.Hyp(b.X1 - b.X0, b.Y1 - b.Y0)), s = e == 0 ? 1 : -1; return ((b.X1 - b.X0) / L * s, (b.Y1 - b.Y0) / L * s); }
        (Schluss, double gx, double gy) Art(Barrier b, int e)
        {
            var l = On(b); if (e == 0 && l.a > 0.01 || e == 1 && l.b < l.L - 0.01) return (Schluss.Bruch, 0, 0); double x = e == 0 ? b.X0 : b.X1, y = e == 0 ? b.Y0 : b.Y1; var kn = knoten[K(x, y)]; var me = Weg(b, e);
            if (kn.Count >= 2) { double best = 2; int pi = -1, pj = -1; for (int i = 0; i < kn.Count; i++) for (int j = i + 1; j < kn.Count; j++) { var p = Weg(kn[i].b, kn[i].e); var q = Weg(kn[j].b, kn[j].e); double c = p.x * q.x + p.y * q.y; if (c < best) { best = c; pi = i; pj = j; } } int ich = kn.FindIndex(q => q.b == b && q.e == e); if (best < 0.85 && (ich == pi || ich == pj)) { var o = kn[ich == pi ? pj : pi]; var d = Weg(o.b, o.e); return (Schluss.Gehrung, d.x, d.y); } return (Schluss.Ansatz, 0, 0); }
            foreach (var o in walls) if (o != b) { double L = Math.Max(1e-6, M_.Hyp(o.X1 - o.X0, o.Y1 - o.Y0)), t = ((x - o.X0) * (o.X1 - o.X0) + (y - o.Y0) * (o.Y1 - o.Y0)) / L; if (t > 0 && t < L && Math.Abs((x - o.X0) * (o.Y1 - o.Y0) - (y - o.Y0) * (o.X1 - o.X0)) / L < 0.1) return (Schluss.Ansatz, 0, 0); }
            return M.ImHaus(x, y, 0.1) ? (Schluss.Ansatz, 0, 0) : (Schluss.Frei, 0, 0);
        }
        var feld = new Dictionary<(int, int), List<(Barrier b, (Schluss s, double gx, double gy) a, (Schluss s, double gx, double gy) e)>>(); foreach (var b in walls) { var k = ((int)((b.X0 + b.X1) / 2 / MF), (int)((b.Y0 + b.Y1) / 2 / MF)); if (!feld.TryGetValue(k, out var l)) feld[k] = l = new(); l.Add((b, Art(b, 0), Art(b, 1))); Bruchziegel(b); }
        foreach (var k in mauern.Keys.Where(k => !feld.ContainsKey(k)).ToList()) { mauern[k].hi.QueueFree(); mauern[k].lo.QueueFree(); mauern.Remove(k); }
        foreach (var (k, l) in feld)
        {
            var hc = new HashCode(); foreach (var (b, a, e) in l) { hc.Add(b.X0); hc.Add(b.Y0); hc.Add(b.X1); hc.Add(b.Y1); hc.Add(a); hc.Add(e); } int key = hc.ToHashCode(); if (mauern.TryGetValue(k, out var alt)) { if (alt.key == key) continue; } else { alt.hi = new MeshInstance3D { VisibilityRangeEnd = 85, VisibilityRangeEndMargin = 2 }; alt.lo = new MeshInstance3D { VisibilityRangeBegin = 85, VisibilityRangeBeginMargin = 2 }; AddChild(alt.hi); AddChild(alt.lo); }
            var mitte = At((k.Item1 + 0.5) * MF, (k.Item2 + 0.5) * MF); alt.hi.Position = alt.lo.Position = mitte; foreach (bool fern in new[] { false, true }) { var m = new MeshKit { Weld = true }; foreach (var (b, a, e) in l) Mauer(m, b, a, e, mitte, fern); (fern ? alt.lo : alt.hi).Mesh = m.Build(ThingMeshes.Stoff()); } alt.key = key; mauern[k] = alt;
        }
    }

    void Mauer(MeshKit k, Barrier b, (Schluss s, double gx, double gy) A, (Schluss s, double gx, double gy) E, Vector3 o, bool fern)
    {
        double L = M_.Hyp(b.X1 - b.X0, b.Y1 - b.Y0); if (L < 0.05) return; double ux = (b.X1 - b.X0) / L, uy = (b.Y1 - b.Y0) / L, nx = -uy, ny = ux, s0 = A.s == Schluss.Bruch ? 0.55 : A.s == Schluss.Frei ? 0.22 : 0, s1 = L - (E.s == Schluss.Bruch ? 0.55 : E.s == Schluss.Frei ? 0.22 : 0); if (s1 - s0 < 0.12) return; var pr = fern ? QuerFern : Quer; int N = Math.Max(1, (int)Math.Round((s1 - s0) / (fern ? 0.8 : 0.28))); Color putz = new(0.405f, 0.300f, 0.190f, 0);
        // Verschiebung längs je Meter Querlage: legt den Endschnitt in die Winkelhalbierende
        double Geh((Schluss s, double gx, double gy) q, double vor) { if (q.s != Schluss.Gehrung) return 0; double wx = ux * vor + q.gx, wy = uy * vor + q.gy, w = M_.Hyp(wx, wy); if (w < 0.05) return 0; double mn = (wx * nx + wy * ny) / w, md = (wx * ux + wy * uy) / w; return Math.Abs(mn) < 0.2 ? 0 : Math.Clamp(md / mn, -2.2, 2.2); }
        double ga = Geh(A, 1), ge = Geh(E, -1); var ringe = new List<Vector3[]>(); var bogen = new List<double>(); var knick = new List<Vector3>();
        void Ring(double s, double eng, double tief)
        {
            double fa = Math.Max(0, 1 - s / 0.9), fe = Math.Max(0, 1 - (L - s) / 0.9); if (A.s != Schluss.Gehrung) fa = 0; if (E.s != Schluss.Gehrung) fe = 0; var q = new Vector3[pr.Length]; for (int j = 0; j < pr.Length; j++) { double z = pr[j].z * eng, t = s + z * (ga * fa + ge * fe), x = b.X0 + ux * t, y = b.Y0 + uy * t, bau = fern ? 0 : 0.012 * Math.Sin((x + y * 0.7) * 2.3 + pr[j].y * 5) * (1 - Math.Max(fa, fe)) * Math.Sign(pr[j].z); z += bau; x = b.X0 + ux * t + nx * z; y = b.Y0 + uy * t + ny * z; float h = H((float)(b.X0 + ux * t), (float)(b.Y0 + uy * t)); q[j] = new Vector3((float)x, h + (float)(pr[j].k ? Krone(b.X0 + ux * t, b.Y0 + uy * t) - tief + pr[j].y : pr[j].y), (float)y) - o; } ringe.Add(q); bogen.Add(s);
            var kn = Vector3.Zero; if (fa > 0.99 && ga != 0) kn = new Vector3((float)(-A.gx - ux), 0, (float)(-A.gy - uy)); else if (fe > 0.99 && ge != 0) kn = new Vector3((float)(-E.gx + ux), 0, (float)(-E.gy + uy)); knick.Add(kn.LengthSquared() > 1e-4f ? kn.Normalized() : Vector3.Zero);
        }
        void Rund(double s, double r, int d) { int m = fern ? 2 : 5; for (int i = 0; i < m; i++) { double w = (d > 0 ? m - i : i + 1) / (double)m * 1.5708; double c = Math.Cos(w); Ring(s + (d > 0 ? -1 : 1) * r * Math.Sin(w), Math.Max(0.02, c), 0.16 * (1 - c)); } }
        if (A.s == Schluss.Frei) Rund(s0, 0.22, 1); for (int i = 0; i <= N; i++) Ring(s0 + (s1 - s0) * i / N, 1, 0); if (E.s == Schluss.Frei) Rund(s1, 0.22, -1);
        Vector3 Nm(int i, int j) { var a = ringe[Math.Min(i + 1, ringe.Count - 1)][j] - ringe[Math.Max(i - 1, 0)][j]; var c = ringe[i][Math.Min(j + 1, pr.Length - 1)] - ringe[i][Math.Max(j - 1, 0)]; var n = a.Cross(c).Normalized(); var aus = ringe[i][j] - (ringe[i][0] + ringe[i][^1]) / 2; if (n.Dot(new Vector3(aus.X, aus.Y * 0.5f, aus.Z)) < 0) n = -n; if (knick[i] != Vector3.Zero) { var h = knick[i] * MathF.Sqrt(n.X * n.X + n.Z * n.Z) * Math.Sign(n.Dot(knick[i])); n = new Vector3(h.X, n.Y, h.Z).Lerp(n, 0.35f).Normalized(); } return n; }
        var nn = new Vector3[ringe.Count][]; for (int i = 0; i < ringe.Count; i++) { nn[i] = new Vector3[pr.Length]; for (int j = 0; j < pr.Length; j++) nn[i][j] = Nm(i, j); } Color C(int j) { var c = pr[j].k ? putz * 1.04f : putz.Darkened(pr[j].y < 0.1 ? 0.14f : 0); c.A = 0; return c; }
        for (int i = 0; i + 1 < ringe.Count; i++) for (int j = 0; j + 1 < pr.Length; j++) { Color c0 = C(j), c1 = C(j + 1); Vector2 U(int a, int q) => new((float)(On(b).a + bogen[a]), (float)(pr[q].k ? 1.1 + pr[q].y : pr[q].y)); k.Emit3(ringe[i][j], ringe[i][j + 1], ringe[i + 1][j + 1], nn[i][j], nn[i][j + 1], nn[i + 1][j + 1], c0, c1, c1, U(i, j), U(i, j + 1), U(i + 1, j + 1)); k.Emit3(ringe[i][j], ringe[i + 1][j + 1], ringe[i + 1][j], nn[i][j], nn[i + 1][j + 1], nn[i + 1][j], c0, c1, c0, U(i, j), U(i + 1, j + 1), U(i + 1, j)); }
        foreach (var (i, art, d) in new[] { (0, A.s, -1), (ringe.Count - 1, E.s, 1) }) { if (art == Schluss.Gehrung) continue; var q = ringe[i]; var c = new Color(0.300f, 0.212f, 0.126f, art == Schluss.Bruch ? 0.6f : 0); var m = (q[0] + q[^1]) / 2 + Vector3.Up * 0.8f; var aus = new Vector3((float)(ux * d), 0, (float)(uy * d)); for (int j = 0; j + 1 < pr.Length; j++) k.Tri(m, q[j], q[j + 1], aus, c); k.Tri(m, q[^1], q[0], aus, c); }
    }

    /// <summary>am Bruch stehen die Ziegel einzeln, nach oben zurückgestuft</summary>
    void Bruchziegel(Barrier b)
    {
        var l = On(b); double ca = l.a > 0.01 ? l.a : -9, cb = l.b < l.L - 0.01 ? l.b : 1e9; if (ca < 0 && cb > 1e8) return; float yaw = -MathF.Atan2((float)l.uy, (float)l.ux); int n = Math.Max(1, (int)Math.Round(l.L / 2)); double m = l.L / n;
        for (int k = Math.Max(0, (int)Math.Floor(l.a / m)); k < n && k * m < l.b; k++) { int i = 0; foreach (var st in stones) { i++; double at = k * m + st.p.X / 2 * m; if (!(ca > 0 && at < ca + 0.62 || cb < 1e8 && at > cb - 0.62)) continue; float j = R1(l.x + k * m, l.y, i), back = st.row * 0.085f * (0.5f + j) + (j - 0.5f) * 0.16f; if (at < ca + back || at > cb - back) continue; loose.Add(new Transform3D(new Basis(Vector3.Up, yaw).Scaled(st.s), At(l.x + l.ux * at, l.y + l.uy * at) + Vector3.Up * st.p.Y), st.c); } }
    }

    /// <summary>Feldsteinmauern: an Ecken, Anschlüssen und Enden steht ein gemauerter Pfeiler</summary>
    void Pfeiler(List<Transform3D> _)
    {
        Color stein = new(0.23f, 0.22f, 0.20f); var weg = new HashSet<(long, long)>(); void Post(Barrier b, double x, double y, bool holz) { if (!weg.Add(((long)Math.Round(x * 4), (long)Math.Round(y * 4)))) return; var l = On(b); var dr = new Basis(Vector3.Up, -MathF.Atan2((float)l.uy, (float)l.ux)); var p = At(x, y); if (holz) { boards.Add(new Transform3D(dr.Scaled(new Vector3(0.14f, 1.62f, 0.14f)), p + Vector3.Up * 0.42f), Wood.Darkened(0.2f)); return; } for (int i = 0; i < 5; i++) { float j = R1(x, y, i); loose.Add(new Transform3D(new Basis(Vector3.Up, (j - 0.5f) * 0.06f) * dr.Scaled(new Vector3(0.56f, 0.30f, 0.56f)), p + Vector3.Up * (-0.14f + i * 0.292f)), stein.Darkened(0.25f * j)); } loose.Add(new Transform3D(dr.Scaled(new Vector3(0.66f, 0.10f, 0.66f)), p + Vector3.Up * 1.34f), stein.Lightened(0.05f)); }
        foreach (var b in M.Barriers) if (b.Kind is "wall" or "fence") { var l = On(b); if (l.a <= 0.01 && !M.ImHaus(b.X0, b.Y0, 0.15)) Post(b, b.X0, b.Y0, b.Kind == "fence"); if (l.b >= l.L - 0.01 && !M.ImHaus(b.X1, b.Y1, 0.15)) Post(b, b.X1, b.Y1, b.Kind == "fence"); }
    }
}
