using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

/// <summary>Häuser der Dörfer mit Schäden und Ruinen, dazu Hauptquartiere, Stützpunkte und Pionierbauten</summary>
public partial class Buildings : Node3D
{
    readonly World w; readonly Ground g; readonly MeshInstance3D[] nodes; readonly (int rev, bool ruin)[] state; readonly Dictionary<string, (Node3D n, string key)> bases = new(); readonly Dictionary<int, (Node3D n, int stage)> built = new(); readonly Material mat = Ground.Mat(0.9f, 0.5f), clean = Ground.Mat(0.3f, 0.3f);
    static readonly Color Straw = new(0.27f, 0.205f, 0.105f), WoodC = new(0.16f, 0.10f, 0.06f), Lime = new(0.62f, 0.60f, 0.53f), Grey = new(0.21f, 0.18f, 0.15f), Dark = new(0.02f, 0.022f, 0.025f), Brick = new(0.28f, 0.12f, 0.075f), Tile = new(0.27f, 0.095f, 0.055f), Stone = new(0.22f, 0.21f, 0.19f), Shingle = new(0.13f, 0.115f, 0.10f), Plaster = new(0.50f, 0.43f, 0.31f), Blue = new(0.12f, 0.2f, 0.3f), Char = new(0.018f, 0.016f, 0.015f), Tent = new(0.15f, 0.15f, 0.10f), Canvas = new(0.34f, 0.32f, 0.25f), Sand = new(0.27f, 0.225f, 0.145f);

    public Buildings(World world, Ground ground)
    {
        w = world; g = ground; nodes = new MeshInstance3D[w.Map.Houses.Count]; state = new (int, bool)[nodes.Length];
        for (int i = 0; i < nodes.Length; i++) { var h = w.Map.Houses[i]; AddChild(nodes[i] = new MeshInstance3D { Position = g.At(h.X, h.Y), Rotation = new Vector3(0, -(float)h.A, 0), Mesh = Make(h, i) }); }
        foreach (var n in World.Both) { var q = w.Hq(n); var o = Camp(n); o.Position = Vector3.Zero; AddChild(o); }
    }

    public void Update()
    {
        for (int i = 0; i < nodes.Length; i++) { var h = w.Map.Houses[i]; if (state[i].rev == h.Rev) continue; state[i] = (h.Rev, h.Ruin); nodes[i].Mesh = Make(h, i); }
        foreach (var z in w.Map.Zones)
        {
            var b = z.Base; string key = b == null ? "" : $"{b.Side}{(int)(b.Built * 4)}{z.Site.X:0}{z.Site.Y:0}"; if (bases.TryGetValue(z.Id, out var c)) { if (c.key == key) continue; c.n.QueueFree(); bases.Remove(z.Id); } if (b == null) continue; var n = Outpost(z); AddChild(n); bases[z.Id] = (n, key);
        }
        foreach (var b in w.Buildings) { int st = b.Built >= 1 ? 9 : (int)(b.Built * 4); if (built.TryGetValue(b.Id, out var c)) { if (c.stage == st) continue; c.n.QueueFree(); } var n = Pioneer(b, st); AddChild(n); built[b.Id] = (n, st); } foreach (int id in built.Keys.Where(id => !w.Buildings.Any(b => b.Id == id)).ToList()) { built[id].n.QueueFree(); built.Remove(id); }
    }

    Mesh Make(House h, int i)
    {
        var k = new MeshKit(); var r = new Random(i * 7 + 3); double L = h.W / 2, W = h.H / 2; if (h.Ruin) Ruin(k, h, r, L, W); else if (h.Kind == "church") Church(k, L, W); else Cottage(k, h, r, L, W);
        if (!h.Ruin) foreach (var q in h.Hits) Hole(k, h, q, L, W, r); return k.Build(mat);
    }

    static double Eave(House h) => h.Kind == "church" ? 6.2 : h.Kind == "barn" ? 3.3 : 2.75; static double Rise(House h) => (h.H / 2 + 0.6) * (h.Kind == "church" ? 1.05 : h.Style == "thatch" || h.Kind == "barn" ? 1.0 : 0.82);

    /// <summary>Satteldach über x, mit Dicke; bei Stroh Lagen</summary>
    static void Roof(MeshKit k, double L, double W, double e, double rise, double over, Color c, int layers, double thick)
    {
        foreach (int a in new[] { -1, 1 })
        {
            var e0 = P(0, a * (W + over), e - over * rise / (W + 0.6)); var r0 = P(0, 0, e + rise); var X = new Vector3((float)(L + 0.45), 0, 0); var n = (r0 - e0).Cross(Vector3.Right).Normalized(); if (n.Y < 0) n = -n; n *= (float)thick;
            for (int i = 0; i < layers; i++) { var p = e0.Lerp(r0, i / (float)layers); var q = e0.Lerp(r0, (i + 1) / (float)layers + (layers > 1 ? 0.015f : 0)); var t0 = n * 1.12f; var t1 = n * (layers > 1 ? 0.82f : 1); var cc = c.Darkened(0.06f * (i % 3)); k.Quad(p - X + t0, p + X + t0, q + X + t1, q - X + t1, n, cc); k.Quad(p - X, p + X, p + X + t0, p - X + t0, -(r0 - e0), c.Darkened(0.35f)); foreach (int s in new[] { -1, 1 }) k.Quad(p + X * s, q + X * s, q + X * s + t1, p + X * s + t0, X * s, c.Darkened(0.2f)); }
            k.Quad(e0 - X, e0 + X, r0 + X, r0 - X, -n, WoodC.Darkened(0.4f));
        }
        k.Rod(P(-L - 0.45, 0, e + rise + thick * 0.7), P(L + 0.45, 0, e + rise + thick * 0.7), thick * 0.75, c.Darkened(0.15f), 7);
    }
    static void Window(MeshKit k, double x, double y, int a, bool alongX, Color frame, double sill = 0.95) { double o = 0.05; void B(double u0, double u1, double d, double h0, double h1, Color c) { if (alongX) k.Box(x + u0, x + u1, a > 0 ? y : y - d, a > 0 ? y + d : y, h0, h1, c, 0.004); else k.Box(a > 0 ? x : x - d, a > 0 ? x + d : x, y + u0, y + u1, h0, h1, c, 0.004); } B(-0.52, 0.52, o, sill, sill + 1.05, frame); foreach (int s in new[] { 0, 1 }) foreach (double hh in new[] { 0.07, 0.56 }) B(-0.44 + s * 0.46, -0.02 + s * 0.46, o + 0.008, sill + hh, sill + hh + 0.42, Dark); }

    static void Cottage(MeshKit k, House h, Random r, double L, double W)
    {
        bool barn = h.Kind == "barn"; string st = barn ? "barn" : h.Style; double e = Eave(h), rise = Rise(h); Color wall = st switch { "thatch" => Lime, "wood" => Grey.Lerp(WoodC, (float)r.NextDouble() * 0.6f), "brick" => r.NextDouble() < 0.45 ? Brick : Plaster, _ => new Color(0.17f, 0.135f, 0.10f) }, frame = st == "brick" ? Lime : r.NextDouble() < 0.5 ? Blue : new Color(0.16f, 0.2f, 0.1f); Color gable = st == "brick" ? wall : WoodC.Lightened(0.05f);
        k.Box(-L - 0.1, L + 0.1, -W - 0.1, W + 0.1, -1.4, 0.25, Stone, 0.03);
        if (st is "wood" or "thatch") { int n = (int)((e - 0.25) / 0.25); double lh = (e - 0.25) / n; for (int i = 0; i < n; i++) k.Box(-L, L, -W, W, 0.25 + i * lh, 0.25 + i * lh + lh - 0.005, wall.Darkened(0.05f * (i * 7 % 3)), 0.03); foreach (int a in new[] { -1, 1 }) for (int i = 0; i < n; i++) k.Box(a * L - 0.14, a * L + 0.14, -W - 0.16, W + 0.16, 0.27 + i * lh, 0.27 + i * lh + lh * 0.62, st == "thatch" ? WoodC : wall.Darkened(0.15f), 0.02); }
        else if (barn) { k.Box(-L, L, -W, W, 0.2, e, wall.Darkened(0.25f)); for (double x = -L; x < L - 0.05; x += 0.24) foreach (int a in new[] { -1, 1 }) k.Box(x + 0.01, Math.Min(L, x + 0.23), a > 0 ? W : -W - 0.03, a > 0 ? W + 0.03 : -W, 0.15, e, wall.Darkened((float)r.NextDouble() * 0.25f), 0.004); }
        else { k.Box(-L, L, -W, W, 0.2, e, wall, 0.02); k.Box(-L - 0.04, L + 0.04, -W - 0.04, W + 0.04, e - 0.22, e - 0.05, Lime, 0.01); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Box(a * L - 0.18, a * L + 0.18, b * W - 0.18, b * W + 0.18, 0.2, e - 0.05, wall == Brick ? Lime : wall.Darkened(0.2f), 0.02); }
        foreach (int a in new[] { -1, 1 }) { k.Tri(P(a * (L + 0.02), -W, e), P(a * (L + 0.02), W, e), P(a * (L + 0.02), 0, e + rise * W / (W + 0.6)), new Vector3(a, 0, 0), gable); if (!barn) { k.Box(a > 0 ? L : -L - 0.05, a > 0 ? L + 0.05 : -L, -0.35, 0.35, e + 0.35, e + 1.05, Dark, 0.004); } }
        if (barn) { foreach (int a in new[] { -1, 1 }) { k.Box(-1.7, 1.7, a > 0 ? W + 0.03 : -W - 0.09, a > 0 ? W + 0.09 : -W - 0.03, 0.1, 3.0, WoodC, 0.01); foreach (double x in new[] { -1.6, 0.1 }) for (int i = 0; i < 2; i++) k.Box(x, x + 1.5, a > 0 ? W + 0.09 : -W - 0.12, a > 0 ? W + 0.12 : -W - 0.09, 0.6 + i * 1.5, 0.75 + i * 1.5, WoodC.Lightened(0.08f), 0.004); } }
        else
        {
            int n = Math.Max(1, (int)Math.Floor((h.W - 1.5) / 3.2)); double step = h.W / (n + 1); for (int i = 1; i <= n; i++) foreach (int a in new[] { -1, 1 }) Window(k, -L + i * step, a * W, a, true, frame); foreach (int a in new[] { -1, 1 }) Window(k, a * L, 0, a, false, frame);
            double dx = n > 1 ? -L + 1.5 * step : L * 0.55; k.Box(dx - 0.5, dx + 0.5, -W - 0.06, -W, 0.25, 2.2, WoodC, 0.01); k.Box(dx - 0.8, dx + 0.8, -W - 0.7, -W, -0.3, 0.22, Stone, 0.02);
        }
        bool straw = st is "thatch" or "barn"; Roof(k, L, W, e, rise, 0.6, straw ? Straw : st == "brick" ? Tile : Shingle, straw ? 6 : 9, straw ? 0.32 : 0.09); if (!barn) { double cx = L * 0.25; k.Box(cx - 0.32, cx + 0.32, -0.32, 0.32, e, e + rise + 1.1, Brick, 0.02); k.Box(cx - 0.38, cx + 0.38, -0.38, 0.38, e + rise + 1.0, e + rise + 1.13, Brick, 0.02); }
    }

    static void Church(MeshKit k, double L, double W)
    {
        double e = 6.2, rise = (W + 0.6) * 1.05, tx = -L + 3; k.Box(-L + 5.4, L - 3, -W, W, -1.4, e, Lime, 0.03); k.Box(-L + 5.3, L - 2.9, -W - 0.15, W + 0.15, -1.4, 0.7, Stone, 0.03); k.Box(L - 3, L, -W * 0.6, W * 0.6, -1.4, 5, Lime, 0.03);
        var body = new MeshKit(); double mid = (5.4 - 3) / 2, half = (L - 3 + L - 5.4) / 2; Shift(k, mid, () => { Roof(k, half, W, e, rise, 0.5, Tile, 12, 0.1); foreach (int a in new[] { -1, 1 }) k.Tri(P(a * (half + 0.02), -W, e), P(a * (half + 0.02), W, e), P(a * (half + 0.02), 0, e + rise * 0.92), new Vector3(a, 0, 0), Lime); }); Shift(k, L - 1.5, () => Roof(k, 1.3, W * 0.6, 5, 3.4, 0.4, Tile, 7, 0.1));
        for (double x = -L + 7.5; x < L - 3.5; x += 3.6) foreach (int a in new[] { -1, 1 }) { double y = a * W; k.Box(x - 0.75, x + 0.75, a > 0 ? y : y - 0.06, a > 0 ? y + 0.06 : y, 1.6, 4.6, Stone.Lightened(0.15f), 0.01); k.Box(x - 0.55, x + 0.55, a > 0 ? y + 0.05 : y - 0.08, a > 0 ? y + 0.08 : y - 0.05, 1.8, 4.4, Dark, 0.005); k.Box(x + 1.4, x + 2.1, a > 0 ? y : y - 0.7, a > 0 ? y + 0.7 : y, -1, 4.6, Lime.Darkened(0.06f), 0.03); }
        k.Box(tx - 2.6, tx + 2.6, -2.6, 2.6, -1.4, 13.5, Lime, 0.04); foreach (double hh in new[] { 0.6, 6.0, 10.0, 13.4 }) k.Box(tx - 2.75, tx + 2.75, -2.75, 2.75, hh, hh + 0.22, Stone.Lightened(0.2f), 0.03); foreach (int a in new[] { -1, 1 }) { k.Box(tx - 0.6, tx + 0.6, a > 0 ? 2.6 : -2.66, a > 0 ? 2.66 : -2.6, 10.7, 12.8, Dark, 0.01); k.Box(a > 0 ? tx + 2.6 : tx - 2.66, a > 0 ? tx + 2.66 : tx - 2.6, -0.6, 0.6, 10.7, 12.8, Dark, 0.01); } k.Box(tx - 2.72, tx - 2.6, -0.95, 0.95, -0.2, 2.9, WoodC, 0.02);
        Vector3 top = P(tx, 0, 21.5); Vector3[] c = { P(tx - 3, -3, 13.6), P(tx + 3, -3, 13.6), P(tx + 3, 3, 13.6), P(tx - 3, 3, 13.6) }; for (int i = 0; i < 4; i++) k.Tri(c[i], c[(i + 1) % 4], top, (c[i] + c[(i + 1) % 4]) / 2 - P(tx, 0, 13.6), Tile); k.Rod(top + Vector3.Down * 0.4f, top + Vector3.Up * 1.6f, 0.05, Dark, 5); k.Box(tx - 0.04, tx + 0.04, -0.45, 0.45, 22.35, 22.45, Dark, 0.01);
    }
    static void Shift(MeshKit k, double x, Action a) { int n = k.Count; a(); k.Move(n, new Vector3((float)x, 0, 0)); }

    /// <summary>Einschussloch: dunkle, ausgefranste Öffnung mit herausgebrochenem Rand</summary>
    static void Hole(MeshKit k, House h, Hit q, double L, double W, Random r)
    {
        Vector3 m, u, v, o; double e = Eave(h), rise = Rise(h); if (q.Roof) { int a = q.Ly >= 0 ? 1 : -1; float t = (float)(1 - Math.Abs(q.Ly) / (W + 0.6)); m = P(q.Lx * 0.9, q.Ly, e + rise * Math.Clamp(t, 0.12f, 0.88f)); o = new Vector3(0, (float)(W + 0.6), (float)(a * rise)).Normalized(); m += o * (h.Style == "thatch" || h.Kind == "barn" ? 0.37f : 0.13f); u = Vector3.Right; }
        else { bool side = W - Math.Abs(q.Ly) < L - Math.Abs(q.Lx); double hh = 1.2 + (Math.Abs(q.Lx * 7.3 + q.Ly * 3.1) % 1.0) * (e - 2); if (side) { int a = q.Ly >= 0 ? 1 : -1; o = new Vector3(0, 0, a); m = P(Math.Clamp(q.Lx, -L + 0.6, L - 0.6), a * (W + 0.075), hh); u = Vector3.Right; } else { int a = q.Lx >= 0 ? 1 : -1; o = new Vector3(a, 0, 0); m = P(a * (L + 0.17), Math.Clamp(q.Ly, -W + 0.6, W - 0.6), hh); u = Vector3.Back; } }
        v = o.Cross(u).Normalized(); int n = 11; float R = (float)Math.Max(0.35, q.R * 0.62); var pt = new Vector3[n]; for (int i = 0; i < n; i++) { float a = Mathf.Tau * i / n, rr = R * (0.6f + 0.5f * (float)r.NextDouble()); pt[i] = m + (u * MathF.Cos(a) + v * MathF.Sin(a)) * rr; } for (int i = 0; i < n; i++) { var a = pt[i]; var b = pt[(i + 1) % n]; k.Tri(m, a, b, o, Char); var a2 = m + (a - m) * 1.18f - o * 0.02f; var b2 = m + (b - m) * 1.12f - o * 0.02f; k.Quad(a + o * 0.03f, b + o * 0.03f, b2, a2, o, new Color(0.13f, 0.095f, 0.065f)); } if (q.Roof) for (int i = 0; i < 3; i++) { var s = m + u * (float)(r.NextDouble() - 0.5) * R * 1.4f; k.Rod(s - v * R, s + v * R * 0.8f + o * 0.1f, 0.05, Char.Lightened(0.08f), 4); }
    }

    static void Ruin(MeshKit k, House h, Random r, double L, double W)
    {
        bool ch = h.Kind == "church"; Color wall = h.Burnt ? new Color(0.055f, 0.047f, 0.04f) : h.Style == "brick" ? Brick : h.Kind == "barn" ? Grey : Lime.Darkened(0.25f); double e = ch ? 6 : 2.6; k.Box(-L - 0.1, L + 0.1, -W - 0.1, W + 0.1, -1.4, 0.2, Stone, 0.03); double T() => 0.35 + Math.Pow(r.NextDouble(), 1.6) * e;
        bool wood = h.Style is "wood" or "thatch" || h.Kind == "barn"; double f = wood ? 0.4 : 1; double a = T(); for (double x = -L; x < L; x += 0.9) foreach (int s in new[] { -1, 1 }) { a = a * 0.45 + T() * 0.55 * f; k.Box(x, Math.Min(L, x + 0.92), s * W - 0.16, s * W + 0.16, 0.1, a, wall.Darkened((float)r.NextDouble() * 0.2f), 0.03); } for (double y = -W; y < W; y += 0.9) foreach (int s in new[] { -1, 1 }) { a = a * 0.45 + T() * 0.6 * f; k.Box(s * L - 0.16, s * L + 0.16, y, Math.Min(W, y + 0.92), 0.1, a, wall.Darkened((float)r.NextDouble() * 0.2f), 0.03); }
        Color rub = h.Burnt ? new Color(0.05f, 0.044f, 0.04f) : new Color(0.19f, 0.15f, 0.115f); for (int i = 0; i < 70; i++) { double x = (r.NextDouble() * 2 - 1) * L * 1.08, y = (r.NextDouble() * 2 - 1) * W * 1.12, s = 0.15 + r.NextDouble() * 0.5, z = 0.12 + 0.7 * (1 - Math.Abs(x) / L / 1.1) * (1 - Math.Abs(y) / W / 1.15) * r.NextDouble(); k.Box(x - s, x + s, y - s * 0.7, y + s * 0.7, z - 0.3, z + s * 0.45, rub.Lightened((float)r.NextDouble() * 0.12f), 0.04); }
        k.Ball(P(0, 0, 0.05), new Vector3((float)L * 0.85f, 0.7f, (float)W * 0.85f), 14, rub.Darkened(0.2f)); for (int i = 0; i < (ch ? 16 : 10); i++) { double x = (r.NextDouble() * 2 - 1) * L * 0.8, y = (r.NextDouble() * 2 - 1) * W * 0.8, q = r.NextDouble() * 6.28, l = 1.2 + r.NextDouble() * 1.8; k.Rod(P(x, y, 0.3), P(x + Math.Cos(q) * l, y + Math.Sin(q) * l, 0.7 + r.NextDouble() * 1.6), 0.08, h.Burnt ? Char : WoodC, 5); } if (ch) { k.Box(-L + 0.4, -L + 5.6, -2.6, 2.6, 0, 5.5 + r.NextDouble() * 3, wall, 0.05); } else if (h.Kind != "barn") k.Box(L * 0.25 - 0.35, L * 0.25 + 0.35, -0.35, 0.35, 0, 3.6 + r.NextDouble(), h.Burnt ? Brick.Darkened(0.5f) : Brick, 0.03);
    }

    // ------------------------------------------------------------ Lager und Stützpunkte

    Node3D Flag(Nation n, Vector3 at, float hh = 7)
    {
        var o = new Node3D { Position = at }; var k = new MeshKit(); k.Rod(Vector3.Down * 0.5f, Vector3.Up * hh, 0.05, new Color(0.3f, 0.28f, 0.24f), 8, 0.03); o.AddChild(new MeshInstance3D { Mesh = k.Build(clean) }); var f = new MeshKit(); const int N = 14; float W2 = 2.4f, H2 = 1.5f;
        // Reichskriegsflagge als schlichtes Schwarz-Weiss-Rot, Polen Weiss-Rot
        Color[] bands = n == Nation.DE ? new[] { new Color(0.03f, 0.03f, 0.03f), new Color(0.75f, 0.75f, 0.72f), new Color(0.45f, 0.03f, 0.03f) } : new[] { new Color(0.75f, 0.75f, 0.72f), new Color(0.50f, 0.04f, 0.07f) };
        for (int b = 0; b < bands.Length; b++) for (int i = 0; i < N; i++) { float y0 = -H2 * b / bands.Length, y1 = -H2 * (b + 1) / bands.Length, x0 = W2 * i / N, x1 = W2 * (i + 1) / N; f.Tag = new Vector2(0, x0 / W2); k = f; Vector3 A(float x, float y) => new(x, y + H2, 0); void V(Vector3 a, Vector3 c, Vector3 d) => f.Tri(a, c, d, Vector3.Back, bands[b]); f.Tag = new Vector2(0, (x0 + x1) / 2 / W2); V(A(x0, y0), A(x1, y0), A(x1, y1)); V(A(x0, y0), A(x1, y1), A(x0, y1)); }
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/flag.gdshader") }; o.AddChild(new MeshInstance3D { Mesh = f.Build(m), Position = new Vector3(0.04f, hh - 1.6f, 0) }); return o;
    }
    static void Sandbags(MeshKit k, Vector3 c, float R, float from, float to, int rows) { for (int j = 0; j < rows; j++) for (float a = from + (j & 1) * 0.25f / R; a < to; a += 0.52f / R) { var p = c + new Vector3(MathF.Cos(a) * R, 0.1f + j * 0.19f, MathF.Sin(a) * R); int n = k.Count; k.Ball(Vector3.Zero, new Vector3(0.17f, 0.11f, 0.29f), 8, Sand.Darkened(0.1f * ((j * 3 + (int)(a * 10)) % 3))); k.Transform(n, new Transform3D(new Basis(Vector3.Up, -a), p)); } }
    static void WallTent(MeshKit k, double L, double W, double e, double r, Color c) { foreach (int a in new[] { -1, 1 }) { k.Quad(P(-L, a * W, e), P(L, a * W, e), P(L, 0, r), P(-L, 0, r), new Vector3(0, 1, a), c); k.Quad(P(-L, a * W, 0), P(L, a * W, 0), P(L, a * W, e), P(-L, a * W, e), new Vector3(0, 0, a), c.Darkened(0.08f)); k.Quad(P(a * L, -W, 0), P(a * L, -0.5, 0), P(a * L, -0.5, e), P(a * L, -W, e), new Vector3(a, 0, 0), c.Darkened(0.05f)); k.Quad(P(a * L, W, 0), P(a * L, 0.5, 0), P(a * L, 0.5, e), P(a * L, W, e), new Vector3(a, 0, 0), c.Darkened(0.05f)); k.Tri(P(a * L, -W, e), P(a * L, W, e), P(a * L, 0, r), new Vector3(a, 0, 0), c.Darkened(0.05f)); k.Quad(P(a * (L - 0.1), -0.5, 0), P(a * (L - 0.1), 0.5, 0), P(a * (L - 0.1), 0.5, e), P(a * (L - 0.1), -0.5, e), new Vector3(a, 0, 0), Dark); for (double x = -L; x <= L; x += L) k.Rod(P(x, a * W, e), P(x, a * (W + 1.2), 0), 0.012, Canvas, 4); } }
    static void Crates(MeshKit k, double x, double y, int n, Random r) { for (int i = 0; i < n; i++) { double cx = x + i % 3 * 0.95, cy = y + i / 3 % 2 * 0.65, h = i / 6 * 0.42; k.Box(cx, cx + 0.85, cy, cy + 0.55, h, h + 0.4, WoodC.Lightened(0.06f + (float)r.NextDouble() * 0.05f), 0.015); } }
    void Put(Node3D o, MeshKit k, double x, double y, float yaw, Material? m = null) => o.AddChild(new MeshInstance3D { Mesh = k.Build(m ?? clean), Position = g.At(x, y), Rotation = new Vector3(0, yaw, 0) });

    Node3D Camp(Nation n)
    {
        var o = new Node3D(); var q = w.Hq(n); var r = new Random(5); int s = n == Nation.DE ? 1 : -1; Color c = n == Nation.DE ? Tent : new Color(0.21f, 0.185f, 0.115f);
        foreach (var (dx, dy, a) in new[] { (-8.0, -9.0, 0.2f), (-9.0, 6.0, -0.15f), (3.0, 15.0, 1.4f) }) { var k = new MeshKit(); WallTent(k, 3.4, 2.4, 1.6, 2.9, c); Put(o, k, q.X + dx * s, q.Y + dy, a); }
        var kc = new MeshKit(); Crates(kc, 0, 0, 11, r); for (int i = 0; i < 7; i++) kc.Lathe(P(4 + i % 4 * 0.65, i / 4 * 0.65, 0), Vector3.Up, new[] { (0.29, 0.0), (0.29, 0.86), (0.0, 0.86) }, 14, n == Nation.DE ? new Color(0.07f, 0.077f, 0.083f) : new Color(0.12f, 0.115f, 0.06f)); Put(o, kc, q.X + 6 * s, q.Y - 12, 0.3f); var ks = new MeshKit(); Sandbags(ks, Vector3.Zero, 3.2f, s > 0 ? -1.2f : Mathf.Pi - 1.2f, s > 0 ? 1.2f : Mathf.Pi + 1.2f, 4); Put(o, ks, q.X + 9 * s, q.Y, 0);
        var t = new VehicleModel(n == Nation.DE ? "de_lkw" : "pl_lkw") { Position = g.At(q.X - 2 * s, q.Y - 19), Rotation = new Vector3(0, 0.5f, 0) }; o.AddChild(t); o.AddChild(Flag(n, g.At(q.X, q.Y), 9)); return o;
    }
    Node3D Outpost(Zone z)
    {
        var o = new Node3D(); var b = z.Base!; double x = z.Site.X, y = z.Site.Y; float ang = b.Side == Nation.DE ? 0 : Mathf.Pi, done = (float)b.Built; var r = new Random(3); var k = new MeshKit(); int rows = done >= 1 ? 5 : 1 + (int)(done * 4); Sandbags(k, Vector3.Zero, 3.6f, ang - 2.3f, ang + 2.3f, rows); Crates(k, -1.5, -1, done >= 1 ? 8 : 3, r); Put(o, k, x, y, 0);
        if (done >= 1) { var t = new MeshKit(); WallTent(t, 2.6, 1.9, 1.4, 2.5, b.Side == Nation.DE ? Tent : new Color(0.21f, 0.185f, 0.115f)); Put(o, t, x - Math.Cos(ang) * 6.5, y + 1, 1.5f); o.AddChild(Flag(b.Side, g.At(x + 0.8, y + 0.8), 7.5f)); } return o;
    }
    Node3D Pioneer(Sim.Building b, int stage)
    {
        var o = new Node3D(); var s = World.Buildable[b.Kind]; double L = s.W / 2, W = s.H / 2; var k = new MeshKit(); var r = new Random(b.Id); bool de = b.Side == Nation.DE;
        if (stage < 9) { for (double x = -L; x <= L; x += L / 3) foreach (int a in new[] { -1, 1 }) k.Rod(P(x, a * W, -0.4), P(x, a * W, 0.8 + stage * 0.55), 0.08, WoodC.Lightened(0.1f), 6); for (int i = 0; i < stage; i++) foreach (int a in new[] { -1, 1 }) k.Box(-L, L, a * W - 0.05, a * W + 0.05, 0.3 + i * 0.6, 0.5 + i * 0.6, WoodC.Lightened(0.12f), 0.01); Crates(k, -1, -1, 5, r); }
        else if (b.Kind == "barracks") { k.Box(-L, L, -W * 0.6, W * 0.6, -0.6, 2.5, Grey, 0.02); for (double x = -L; x < L; x += 0.3) foreach (int a in new[] { -1, 1 }) k.Box(x + 0.01, x + 0.28, a > 0 ? W * 0.6 : -W * 0.6 - 0.03, a > 0 ? W * 0.6 + 0.03 : -W * 0.6, 0, 2.5, Grey.Darkened((float)r.NextDouble() * 0.2f), 0.003); for (double x = -L + 2; x < L - 1; x += 3) foreach (int a in new[] { -1, 1 }) Window(k, x, a * (W * 0.6 + 0.03), a, true, Lime); Roof(k, L, W * 0.6, 2.5, 1.5, 0.4, Shingle, 6, 0.08); foreach (int a in new[] { -1, 1 }) k.Tri(P(a * L, -W * 0.6, 2.5), P(a * L, W * 0.6, 2.5), P(a * L, 0, 3.75), new Vector3(a, 0, 0), Grey); k.Box(L, L + 0.05, -0.5, 0.5, 0, 2.1, WoodC, 0.01); }
        else if (b.Kind == "depot") { for (double x = -L + 1; x <= L - 1; x += (2 * L - 2) / 4) foreach (int a in new[] { -1, 1 }) k.Rod(P(x, a * (W - 1), -0.4), P(x, a * (W - 1), 3.3), 0.12, WoodC, 7); Roof(k, L - 0.6, W - 1, 3.3, 1.7, 0.6, de ? Tent : new Color(0.21f, 0.185f, 0.115f), 1, 0.05); for (int i = 0; i < 9; i++) k.Lathe(P(L - 3 + i % 3 * 0.65, -W + 1.6 + i / 3 * 0.65, 0), Vector3.Up, new[] { (0.29, 0.0), (0.29, 0.86), (0.0, 0.86) }, 14, new Color(0.09f, 0.085f, 0.06f)); Crates(k, -L + 2, -W + 1.6, 9, r); var t = new VehicleModel(de ? "de_lkw" : "pl_lkw") { Position = new Vector3(0, 0, 0.5f) }; o.AddChild(t); }
        else { WallTent(k, L, W, 1.9, 3.6, Canvas.Lightened(0.15f)); foreach (int a in new[] { -1, 1 }) { var nrm = new Vector3(0, (float)W, a * 1.7f).Normalized(); var m = P(0, a * W * 0.5, 2.75) + nrm * 0.03f; var v = nrm.Cross(Vector3.Right).Normalized(); k.Quad(m - Vector3.Right * 1.1f - v * 1.1f, m + Vector3.Right * 1.1f - v * 1.1f, m + Vector3.Right * 1.1f + v * 1.1f, m - Vector3.Right * 1.1f + v * 1.1f, nrm, new Color(0.7f, 0.69f, 0.65f)); m += nrm * 0.02f; foreach (var (u, z) in new[] { (Vector3.Right, v), (v, Vector3.Right) }) k.Quad(m - u * 0.85f - z * 0.27f, m + u * 0.85f - z * 0.27f, m + u * 0.85f + z * 0.27f, m - u * 0.85f + z * 0.27f, nrm, new Color(0.5f, 0.03f, 0.03f)); } }
        o.AddChild(new MeshInstance3D { Mesh = k.Build(clean) }); o.Position = g.At(b.X, b.Y); o.Rotation = new Vector3(0, -(float)b.A, 0); return o;
    }
}
