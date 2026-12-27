using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>Ausbau der Gräben: Bretterwände mit Pfosten, Laufrost, Feuertritt, Sandsäcke auf der Brustwehr, Unterstand mit Balkendecke</summary>
public partial class UnitsView
{
    readonly Dictionary<Work, (MeshInstance3D n, int key)> works = new(); int worksDone = -1; static readonly Color WB = new(0.150f, 0.105f, 0.062f), WP = new(0.105f, 0.072f, 0.042f), Bag = new(0.235f, 0.200f, 0.135f);
    void Shelters()
    {
        int done = 0; foreach (var k in w.Works) if (k.Done && k.Dent != null) done++; if (done == worksDone) return; worksDone = done; var l = w.Works.Where(k => k.Done && k.Trench && k.Dent is { Kind: DK.Trench }).ToList(); int built = 0;
        foreach (var k in l) { int key = 1 + l.Count(q => q != k && M.Hyp(q.X - k.X, q.Y - k.Y) < 6.5); if (works.TryGetValue(k, out var old)) { if (old.key == key) continue; if (built++ > 5) { worksDone = -1; continue; } old.n.Mesh = Lining(k, l); works[k] = (old.n, key); continue; } if (built++ > 5) { worksDone = -1; continue; } var n = new MeshInstance3D { Mesh = Lining(k, l), Position = new Vector3((float)k.X, 0, (float)k.Y) }; AddChild(n); works[k] = (n, key); }
        foreach (var k in works.Keys.Where(k => !l.Contains(k)).ToList()) { works[k].n.QueueFree(); works.Remove(k); }
    }
    /// <summary>Kasten längs der Strecke a–b: halbe Dicke t quer dazu, Höhe von y0 bis y1</summary>
    static void Plank(MeshKit k, Vector2 a, Vector2 b, float t, float y0a, float y0b, float h, Color c, float bev = 0.006f) { var d = b - a; float L = d.Length(); if (L < 0.01f) return; int n = k.Count; k.Box(-L / 2, L / 2, -t, t, 0, h, c, bev); var x = new Vector3(d.X / L, (y0b - y0a) / L, d.Y / L).Normalized(); var z = new Vector3(-d.Y / L, 0, d.X / L); k.Transform(n, new Transform3D(new Basis(x, z.Cross(x), z), new Vector3((a.X + b.X) / 2, (y0a + y0b) / 2, (a.Y + b.Y) / 2))); }
    static double Sd(Dent q, double x, double y) { double dx = x - q.X, dy = y - q.Y, c = Math.Cos(q.A), s = Math.Sin(q.A), u = Math.Max(0, Math.Abs(dx * c + dy * s) - q.L), v = -dx * s + dy * c; return Math.Sqrt(u * u + v * v) - q.R; }
    Mesh Lining(Work wk, List<Work> all)
    {
        var k = new MeshKit(); var d = wk.Dent!; var rn = new Random(wk.GetHashCode() & 0xffff ^ (int)(wk.X * 13 + wk.Y * 7)); var near = all.Where(q => q != wk && M.Hyp(q.X - wk.X, q.Y - wk.Y) < 6.5).Select(q => q.Dent!).ToList(); bool nest = wk.Kind == World.TW.Nest, shel = wk.Kind == World.TW.Shelter; float ca = MathF.Cos((float)d.A), sa = MathF.Sin((float)d.A), D = (float)d.D, L = (float)d.L; float G(Vector2 q) => g.Flat(q.X + (float)wk.X, q.Y + (float)wk.Y); Vector2 W2(float u, float v) => new(u * ca - v * sa, u * sa + v * ca); double Other(Vector2 q) { double m = 9; foreach (var e in near) m = Math.Min(m, Sd(e, q.X + wk.X, q.Y + wk.Y)); return m; }
        // Umriss knapp vor der Erdwand; wo ein anderes Grabenstück einmündet, bleibt die Wand offen
        float R = (float)d.R - 0.07f; var ring = new List<(Vector2 p, Vector2 n, bool st)>(); int ns = Math.Max(2, (int)(2 * L / 0.25f)), na = nest || shel ? 10 : 6; for (int i = 0; i <= ns; i++) ring.Add((new(-L + 2 * L * i / ns, -R), new(0, -1), true)); for (int i = 1; i < na; i++) { float a = -Mathf.Pi / 2 + Mathf.Pi * i / na; ring.Add((new(L + MathF.Cos(a) * R, MathF.Sin(a) * R), new(MathF.Cos(a), MathF.Sin(a)), false)); } for (int i = 0; i <= ns; i++) ring.Add((new(L - 2 * L * i / ns, R), new(0, 1), true)); for (int i = 1; i < na; i++) { float a = Mathf.Pi / 2 + Mathf.Pi * i / na; ring.Add((new(-L + MathF.Cos(a) * R, MathF.Sin(a) * R), new(MathF.Cos(a), MathF.Sin(a)), false)); }
        int N = ring.Count; var open = new bool[N]; for (int i = 0; i < N; i++) { var p = ring[i].p; var q = ring[(i + 1) % N].p; open[i] = Other(W2((p.X + q.X) / 2, (p.Y + q.Y) / 2)) < -0.055; }
        int start = Array.IndexOf(open, true); if (start < 0) start = 0; Vector2 front = new(MathF.Cos((float)wk.F), MathF.Sin((float)wk.F)); bool hasF = !double.IsNaN(wk.F); double post = 0;
        for (int c = 0; c < N;)
        {
            int i = (start + c) % N; if (open[i]) { c++; post = 0; continue; } int e = c + 1; if (ring[i].st && ring[(i + 1) % N].st) while (e < N && !open[(start + e) % N] && ring[(start + e) % N].st && ring[(start + e + 1) % N].st && (ring[(start + e) % N].n - ring[i].n).Length() < 0.01f && e - c < 14) e++;
            var a = ring[i]; var b = ring[(start + e) % N]; Vector2 pa = W2(a.p.X, a.p.Y), pb = W2(b.p.X, b.p.Y), nn = W2(a.n.X, a.n.Y); float ga = G(pa), gb = G(pb), H = D + (shel ? 0.10f : 0.17f); int rows = (int)MathF.Round(H / 0.21f); for (int r = 0; r < rows; r++) { float h = H / rows, o = ((float)rn.NextDouble() - 0.5f) * 0.012f; var col = WB.Lerp(WP, (float)rn.NextDouble() * 0.7f); Plank(k, pa + nn * o, pb + nn * o, 0.016f, ga - D + r * h, gb - D + r * h, h - 0.012f, col, 0.004f); }
            // Pfosten
            float len = (pb - pa).Length(); while (post <= len) { var pp = pa.Lerp(pb, len < 0.01f ? 0 : (float)(post / len)) - nn * 0.055f; float gp = G(pp); k.Rod(new Vector3(pp.X, gp - D - 0.05f, pp.Y), new Vector3(pp.X, gp + 0.16f + (float)rn.NextDouble() * 0.06f, pp.Y), 0.042, WP.Lightened((float)rn.NextDouble() * 0.04f), 8, 0.038); post += 1.05; } post -= len;
            // Sandsäcke auf der Brustwehr zum Feind hin, zwei Lagen versetzt
            if (hasF && !shel && nn.Dot(front) > (nest ? -0.25f : 0.6f)) for (int r = 0; r < 2; r++) { float s0 = r * 0.24f; for (float s = s0 + 0.12f; s < len + (nest ? 0.2f : 0.02f); s += 0.47f) { if (nest && len < 0.4f && (c + r) % 2 == 1) break; var pp = pa.Lerp(pb, len < 0.01f ? 0 : s / len) + nn * (0.27f + r * 0.03f); if (Other(pp) < 0.12) continue; float gp = G(pp) + (float)d.Rim * 0.80f + r * 0.125f; int n0 = k.Count; k.Ball(Vector3.Zero, new Vector3(0.245f, 0.085f, 0.145f), 9, Bag.Darkened((float)rn.NextDouble() * 0.22f)); k.Transform(n0, new Transform3D(new Basis(Vector3.Up, -MathF.Atan2(pb.Y - pa.Y, pb.X - pa.X) + ((float)rn.NextDouble() - 0.5f) * 0.16f), new Vector3(pp.X, gp + 0.05f, pp.Y))); } }
            // Feuertritt an der Feindseite der Feuerstände
            if (hasF && !nest && !shel && nn.Dot(front) > 0.9f && len > 0.5f) { var o = nn * -0.13f; Plank(k, pa + o, pb + o, 0.11f, ga - D + 0.24f, gb - D + 0.24f, 0.05f, WB, 0.006f); Plank(k, pa - nn * 0.23f, pb - nn * 0.23f, 0.014f, ga - D + 0.02f, gb - D + 0.02f, 0.22f, WP, 0.004f); }
            c = e;
        }
        // Laufrost: Querlatten auf zwei Längshölzern; an Stössen gehört der Boden dem näheren Stück
        double Mine(Vector2 q) => Sd(d, q.X + wk.X, q.Y + wk.Y) + d.R; bool Own(Vector2 q) { double m = Mine(q); foreach (var e in near) if (Sd(e, q.X + wk.X, q.Y + wk.Y) + e.R < m - 1e-6) return false; return true; } float hw = nest || shel ? 0.62f : 0.27f, x0 = -L - (nest || shel ? 0.45f : 0.05f); for (float u = x0; u <= -x0 + 0.001f; u += 0.145f) { var m = W2(u, 0); if (!Own(m)) continue; Vector2 a = W2(u, -hw), b = W2(u, hw); Plank(k, a, b, 0.052f, G(a) - D + 0.045f, G(b) - D + 0.045f, 0.026f, WB.Lightened(0.10f).Lerp(WB, (float)rn.NextDouble()), 0.004f); } foreach (int s in new[] { -1, 1 }) { Vector2 a = W2(x0 + 0.1f, s * hw * 0.7f), b = W2(-x0 - 0.1f, s * hw * 0.7f); if (Own(W2(0, 0))) Plank(k, a, b, 0.03f, G(a) - D, G(b) - D, 0.05f, WP, 0.004f); }
        if (shel) Roof(k, wk, d, front, G(Vector2.Zero), rn);
        return k.Build(Ground.Mat(0.25f, 0.3f));
    }
    /// <summary>Balkendecke mit flachem Erdhügel, zum Graben hin offener Eingang</summary>
    static void Roof(MeshKit k, Work wk, Dent d, Vector2 front, float gy, Random rn)
    {
        int n0 = k.Count; Color log = new(0.150f, 0.105f, 0.065f), earth = new(0.150f, 0.108f, 0.066f), turf = new(0.115f, 0.125f, 0.045f); const float XE = 2.75f, Z0 = -0.50f, Z1 = 1.75f, Y = 0.30f;
        for (float x = -XE + 0.1f; x <= XE - 0.05f; x += 0.205f) k.Rod(new Vector3(x, Y, Z0 - 0.10f + (float)rn.NextDouble() * 0.07f), new Vector3(x, Y, Z1), 0.098, log.Darkened((float)rn.NextDouble() * 0.3f), 9, 0.090);
        k.Rod(new Vector3(-XE, Y - 0.17f, Z0 + 0.14f), new Vector3(XE, Y - 0.17f, Z0 + 0.14f), 0.105, log, 10); foreach (float x in new[] { -1.9f, -0.62f, 0.62f, 1.9f }) k.Rod(new Vector3(x, (float)-d.D, Z0 + 0.14f), new Vector3(x, Y - 0.2f, Z0 + 0.14f), 0.085, log.Darkened(0.1f), 10);
        // Erdhügel als geschlossene Fläche
        const int NX = 26, NZ = 14; float Hh(float x, float z) { float ex = Mathf.Clamp((XE + 0.75f - MathF.Abs(x)) / 1.35f, 0, 1), eb = Mathf.Clamp((Z1 + 0.85f - z) / 1.35f, 0, 1), ef = Mathf.Clamp((z - (Z0 + 0.02f)) / 0.42f, 0, 1); float s(float t) => t * t * (3 - 2 * t); float f = s(ex) * s(eb); return MathF.Max(-0.08f, -0.08f + 0.86f * f * (0.55f + 0.45f * s(ef)) + 0.035f * MathF.Sin(x * 3.1f + z * 1.7f) * f); }
        Vector3 At(int i, int j) { float x = Mathf.Lerp(-XE - 0.75f, XE + 0.75f, i / (float)NX), z = Mathf.Lerp(Z0 + 0.02f, Z1 + 0.85f, j / (float)NZ); return new Vector3(x, Hh(x, z), z); }
        for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++) { Vector3 a = At(i, j), b = At(i + 1, j), c = At(i + 1, j + 1), e = At(i, j + 1); var m = (a + c) / 2; var nn = (b - a).Cross(e - a).Normalized(); if (nn.Y < 0) nn = -nn; var col = earth.Lerp(turf, Mathf.Clamp((m.Y - 0.25f) * 2.2f + ((float)rn.NextDouble() - 0.5f) * 0.4f, 0, 1)); k.Quad(a, b, c, e, nn, col.Darkened((float)rn.NextDouble() * 0.10f)); }
        for (int i = 0; i < NX; i++) { var a = At(i, 0); var b = At(i + 1, 0); if (a.Y < 0.3f && b.Y < 0.3f || MathF.Abs(a.X) > XE || MathF.Abs(b.X) > XE) continue; k.Quad(new Vector3(a.X, Y + 0.02f, a.Z), new Vector3(b.X, Y + 0.02f, b.Z), b, a, Vector3.Forward, earth.Darkened(0.15f)); }
        // Sandsäcke über und neben dem Eingang
        for (int r = 0; r < 2; r++) for (float x = -XE + 0.25f + r * 0.24f; x < XE - 0.2f; x += 0.49f) { int n1 = k.Count; k.Ball(Vector3.Zero, new Vector3(0.25f, 0.085f, 0.145f), 9, Bag.Darkened((float)rn.NextDouble() * 0.22f)); k.Transform(n1, new Transform3D(new Basis(Vector3.Up, ((float)rn.NextDouble() - 0.5f) * 0.14f), new Vector3(x, Y + 0.16f + r * 0.13f, Z0 + 0.04f + r * 0.05f))); }
        // z zeigt nach hinten, weg vom Feind
        var fz = new Vector3(-front.X, 0, -front.Y); k.Transform(n0, new Transform3D(new Basis(Vector3.Up.Cross(fz), Vector3.Up, fz), new Vector3(0, gy, 0)));
    }
}
