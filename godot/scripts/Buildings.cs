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
        w = world; g = ground; nodes = new MeshInstance3D[w.Map.Houses.Count]; state = new (int, bool)[nodes.Length]; drawn = new double[nodes.Length];
        for (int i = 0; i < nodes.Length; i++) { var h = w.Map.Houses[i]; AddChild(nodes[i] = new MeshInstance3D { Position = g.At(h.X, h.Y), Rotation = new Vector3(0, -(float)h.A, 0), Mesh = Make(h, i) }); MakeDoors(h, i, nodes[i]); }
        foreach (var n in World.Both) { var q = w.Hq(n); var o = Camp(n); o.Position = Vector3.Zero; AddChild(o); }
    }

    double seen; readonly double[] drawn;
    public void Update()
    {
        // Kugelspuren werden gesammelt nachgezeichnet, Granattreffer sofort
        for (int i = 0; i < nodes.Length; i++) { var h = w.Map.Houses[i]; if (state[i].rev == h.Rev && (h.Marks == 0 || w.Time - drawn[i] < 2.5)) continue; state[i] = (h.Rev, h.Ruin); h.Marks = 0; drawn[i] = w.Time; nodes[i].Mesh = Make(h, i); } Doors_((float)Math.Clamp(w.Time - seen, 0, 0.5)); seen = w.Time;
        foreach (var z in w.Map.Zones)
        {
            var b = z.Base; string key = b == null ? "" : $"{b.Side}{(int)(b.Built * 4)}{z.Site.X:0}{z.Site.Y:0}"; if (bases.TryGetValue(z.Id, out var c)) { if (c.key == key) continue; c.n.QueueFree(); bases.Remove(z.Id); } if (b == null) continue; var n = Outpost(z); AddChild(n); bases[z.Id] = (n, key);
        }
        foreach (var b in w.Buildings) { int st = b.Built >= 1 ? 9 : (int)(b.Built * 4); if (built.TryGetValue(b.Id, out var c)) { if (c.stage == st) continue; c.n.QueueFree(); } var n = Pioneer(b, st); AddChild(n); built[b.Id] = (n, st); } foreach (int id in built.Keys.Where(id => !w.Buildings.Any(b => b.Id == id)).ToList()) { built[id].n.QueueFree(); built.Remove(id); }
    }

    Mesh Make(House h, int i)
    {
        var k = new MeshKit(); var r = new Random(i * 7 + 3); double L = h.W / 2, W = h.H / 2; if (h.Ruin) Ruin(k, h, r, L, W); else if (h.Kind == "church" && w.Map.Dry) Moschee(k, h, L, W, i * 7 + 3); else if (h.Kind == "church") Church(k, h, L, W, i * 7 + 3); else Wounded(k, h, r, L, W); return k.Build(mat);
    }

    static readonly Color Conc = new(0.33f, 0.32f, 0.295f), Rust = new(0.13f, 0.065f, 0.035f); static double Eave(House h) => h.EaveH; static double Rise(House h) => h.Style is "lehm" or "weiss" && h.Kind == "house" ? 0.10 : h.Style == "beton" && h.Kind == "house" ? 0.42 : (h.H / 2 + 0.6) * (h.Kind == "church" ? 1.05 : h.Style == "thatch" || h.Kind == "barn" ? 1.0 : 0.82);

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

    /// <summary>Beschädigtes Haus aus Wandstücken und Dachfeldern: Lücken geben den Blick ins Innere frei, das Dach darüber sackt oder fehlt</summary>
    static void Wounded(MeshKit k, House h, Random r, double L, double W)
    {
        bool barn = h.Kind == "barn"; string st = barn ? "barn" : h.Style; double e = Eave(h), rise = Rise(h); Color wall = st switch { "thatch" => Lime, "wood" => Grey.Lerp(WoodC, (float)r.NextDouble() * 0.6f), "beton" => Conc, "lehm" => Lehm.Lerp(LehmHell, (float)r.NextDouble() * 0.8f), "weiss" => Kalk.Darkened(0.12f * (float)r.NextDouble()), "brick" => r.NextDouble() < 0.45 ? Brick : Plaster, _ => new Color(0.17f, 0.135f, 0.10f).Darkened(0.12f) }, frame = st is "lehm" or "weiss" ? r.NextDouble() < 0.45 ? Tuerkis : Palmholz : st is "brick" or "beton" ? Lime : r.NextDouble() < 0.5 ? Blue : new Color(0.16f, 0.2f, 0.1f), core = st is "lehm" or "weiss" ? Lehm.Darkened(0.12f) : st == "beton" ? Conc.Darkened(0.15f) : st == "brick" ? Brick : WoodC, inside = barn ? wall.Darkened(0.3f) : new Color(0.40f, 0.37f, 0.30f), soot = h.Fire > 0.2 ? Char : core.Darkened(0.35f); const double TH = 0.28;
        k.Box(-L - 0.1, L + 0.1, -W - 0.1, W + 0.1, -1.4, 0.2, st is "lehm" or "weiss" ? Lehm.Darkened(0.12f) : Stone, 0.03); for (double y = -W + 0.05; y < W - 0.05; y += 0.30) k.Box(-L + 0.1, L - 0.1, y, y + 0.285, 0.18, 0.235, WoodC.Darkened(0.15f + 0.2f * (float)r.NextDouble()), 0.004);
        // Lage auf der Wand: u längs, d nach innen
        void Slab(int side, double u0, double u1, double h0, double h1, double d0, double d1, Color c, double b = 0.015) { if (u1 - u0 < 0.01 || h1 - h0 < 0.01) return; switch (side) { case 0: k.Box(u0, u1, -W + d0, -W + d1, h0, h1, c, b); break; case 1: k.Box(u0, u1, W - d1, W - d0, h0, h1, c, b); break; case 2: k.Box(-L + d0, -L + d1, u0, u1, h0, h1, c, b); break; default: k.Box(L - d1, L - d0, u0, u1, h0, h1, c, b); break; } }
        Vector3 At(int side, double u, double d, double hh) => side switch { 0 => P(u, -W + d, hh), 1 => P(u, W - d, hh), 2 => P(-L + d, u, hh), _ => P(L - d, u, hh) }; 
        void Rubble(int side, double u, int n, double sp) { for (int i = 0; i < n; i++) { double s = 0.06 + r.NextDouble() * (st == "brick" ? 0.16 : 0.22), a = u + (r.NextDouble() - 0.5) * sp, d = -0.9 + r.NextDouble() * 2.2, z = Math.Max(0, 0.32 - Math.Abs(d) * 0.22) * r.NextDouble(); int n0 = k.Count; k.Box(-s, s, -s * 0.6, s * 0.6, -s * 0.35, s * 0.4, r.NextDouble() < 0.3 ? wall.Darkened(0.2f) : core.Darkened((float)r.NextDouble() * 0.4f), 0.02); k.Transform(n0, new Transform3D(new Basis(new Vector3((float)r.NextDouble() - 0.5f, 1, (float)r.NextDouble() - 0.5f).Normalized(), (float)r.NextDouble() * 6), At(side, a, d, 0.12 + z))); } if (st is not ("brick" or "beton")) for (int i = 0; i < 2; i++) { var a = At(side, u + (r.NextDouble() - 0.5) * sp, -0.8 + r.NextDouble(), 0.15); k.Rod(a, a + new Vector3((float)r.NextDouble() * 2 - 1, 0.25f + (float)r.NextDouble() * 0.5f, (float)r.NextDouble() * 2 - 1), 0.07, soot, 6); } }
        Shell(k, h, L, W, st, barn, e, barn ? 0.19 : TH, wall, core, inside, frame, r, Slab, At);
        foreach (var w in h.Walls)
        {
            int si = w.Side; if (!w.Open) continue;
            {
                // Stumpf mit zackiger Oberkante, an den Rändern höher
                var prev = h.Walls.FirstOrDefault(q => q.Side == si && Math.Abs(q.B - w.A) < 0.02); var next = h.Walls.FirstOrDefault(q => q.Side == si && Math.Abs(q.A - w.B) < 0.02); bool lp = prev is { Open: false }, ln = next is { Open: false }; const int C = 7; for (int i = 0; i < C; i++) { double u0 = w.A + (w.B - w.A) * i / C, u1 = w.A + (w.B - w.A) * (i + 1) / C, ed = Math.Max(lp ? 1 - i / 2.2 : 0, ln ? 1 - (C - 1 - i) / 2.2 : 0), top = 0.25 + r.NextDouble() * 0.45 * (h.Hard ? 2.2 : 1) + Math.Max(0, ed) * (e - 0.6) * (0.55 + 0.45 * r.NextDouble()); Slab(si, u0, u1, 0.2, top, 0, barn ? 0.05 : TH, wall.Darkened(0.05f), 0.02); if (!barn) { Slab(si, u0, u1, 0.2, top - 0.03, TH, TH + 0.02, inside, 0.001); Slab(si, u0 + 0.01, u1 - 0.01, top, top + 0.05, 0.03, TH - 0.03, core.Darkened(0.15f), 0.015); if (st == "beton" && r.NextDouble() < 0.7) { double hu = (u0 + u1) / 2; k.Rod(At(si, hu, 0.14, top), At(si, hu + (r.NextDouble() - 0.5) * 0.3, 0.14 + (r.NextDouble() - 0.4) * 0.4, top + 0.25 + r.NextDouble() * 0.5), 0.011, Rust, 4); } } } Rubble(si, (w.A + w.B) / 2, 13, (w.B - w.A) * 1.5); if (st is not ("brick" or "beton")) { double tp = 1.1 + r.NextDouble() * 1.2; k.Rod(At(si, w.A + 0.1, 0.15, 0.2), At(si, w.A + 0.1 + (r.NextDouble() - 0.5) * 0.5, 0.15, tp), 0.075, soot, 7); }
            }
        }
        // Giebel, Innenwand, Kamin, Balkenlage
        foreach (int s in new[] { -1, 1 }) { var gs = h.Walls.Where(q => q.Side == (s < 0 ? 2 : 3)).ToList(); double ok = gs.Count(q => !q.Open) / (double)gs.Count; if (ok < 0.4) continue; if (st is "lehm" or "weiss") break; Color gable = st is "brick" or "beton" ? wall : WoodC.Lightened(0.05f); double x = s * (L - 0.12), hk = ok > 0.99 ? 1 : 0.45; int N = 26; double jag = 0; for (int i = 0; i < N; i++) { double y0 = -W + 2 * W * i / N, y1 = -W + 2 * W * (i + 1) / N, ym = (y0 + y1) / 2, t = 1 - (Math.Abs(ym) + W / N) * (W + 1.2) / ((W + 0.6) * (W + 0.6)); double top = e + rise * t - 0.03; if (hk < 1) { if (i % 3 == 0) jag = 0.25 + 0.45 * r.NextDouble(); top = e + (top - e) * (jag + 0.08 * r.NextDouble()); } k.Box(x - 0.10, x + 0.10, y0, y1, e - 0.02, top, gable.Darkened(0.06f * (i % 2)), 0.006); } }
        bool flach = st is "lehm" or "weiss"; if (!barn && flach) k.Box(-L * 0.12 - 0.07, -L * 0.12 + 0.07, -W + TH, W * 0.25, 0.2, e - 0.05, inside.Darkened(0.1f), 0.01); if (!barn && !flach) { k.Box(-L * 0.12 - 0.07, -L * 0.12 + 0.07, -W + TH, W * 0.25, 0.2, e - 0.05, inside.Darkened(0.1f), 0.01); double cx = L * 0.25, ct = h.Broken < 0.4 ? e + rise + 1.1 : e + 0.6; k.Box(cx - 0.32, cx + 0.32, -0.32, 0.32, 0.2, ct, Brick, 0.02); k.Box(cx - 0.75, cx - 0.32, -0.5, 0.5, 0.2, 1.25, Lime.Darkened(0.15f), 0.03); } for (double x = -L + 0.9; x < L - 0.3; x += 1.5) { int ri = Math.Clamp((int)((x + L) / (2 * L) * h.RoofN), 0, h.RoofN - 1); if (h.Roof[ri * 2] <= 0 && h.Roof[ri * 2 + 1] <= 0 && r.NextDouble() < 0.6) continue; k.Box(x - 0.08, x + 0.08, -W, W, e - 0.18, e, soot, 0.01); }
        bool straw = st is "thatch" or "barn"; bool bet = st == "beton" || flach; Color rc = flach ? LehmHell.Darkened(0.06f) : bet ? Conc.Darkened(0.25f) : straw ? Straw : st == "brick" ? Tile : Shingle; RoofFields(k, h, r, flach ? -L + 0.45 : -L, flach ? L - 0.45 : L, W, e, rise, rc, bet ? 5 : straw ? 6 : 9, bet ? 0.24 : straw ? 0.32 : 0.09, flach ? -0.04 : bet ? 0.35 : 0.6, soot); if (flach) Lehmdach(k, h, r, L, W, e, wall);
        // herabgestürztes Dach im Innern
        for (int i = 0; i < h.RoofN; i++) if (h.Roof[i * 2] <= 0 || h.Roof[i * 2 + 1] <= 0) for (int q = 0; q < 9; q++) { double x = -L + 2 * L * (i + r.NextDouble()) / h.RoofN, y = (r.NextDouble() * 2 - 1) * (W - 0.5), s = 0.12 + r.NextDouble() * 0.3; int n0 = k.Count; k.Box(-s, s, -s * 0.7, s * 0.7, -0.05, 0.06, rc.Darkened(0.1f + 0.4f * (float)r.NextDouble()), 0.015); k.Transform(n0, new Transform3D(new Basis(new Vector3((float)r.NextDouble() - 0.5f, 0.8f, (float)r.NextDouble() - 0.5f).Normalized(), (float)r.NextDouble() * 6), P(Math.Clamp(x, -L + 0.4, L - 0.4), y, 0.3 + r.NextDouble() * 0.35))); }
    }

    /// <summary>Satteldach aus Feldern mit eigenem Zustand: Sparren, Latten, Deckung mit Löchern, durchhängend oder weg</summary>
    static ShaderMaterial? dach; static ShaderMaterial Dach() => dach ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/dach.gdshader") };
    /// <summary>Fläche der Dachdeckung mit Lage auf der Schräge für das Muster</summary>
    static void Decke(MeshKit k, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color col, Vector3 fuss, Vector3 auf) { k.Sub ??= new MeshKit(); k.SubMat ??= Dach(); auf = auf.Normalized(); Vector2 U(Vector3 q) => new(q.X, (q - fuss).Dot(auf)); k.Sub.Emit3(a, b, c, n, n, n, col, col, col, U(a), U(b), U(c)); k.Sub.Emit3(a, c, d, n, n, n, col, col, col, U(a), U(c), U(d)); }
    static void RoofFields(MeshKit k, House h, Random r, double xa0, double xa1, double W, double e, double rise, Color rc, int layers, double thick, double over, Color soot)
    {
        for (int i = 0; i < h.RoofN; i++) for (int s = 0; s < 2; s++)
        {
            double hp = h.Roof[i * 2 + s], x0 = xa0 - 0.45 + (xa1 - xa0 + 0.9) * i / h.RoofN, x1 = xa0 - 0.45 + (xa1 - xa0 + 0.9) * (i + 1) / h.RoofN; int a = s == 0 ? -1 : 1; var e0 = P(0, a * (W + over), e - over * rise / (W + 0.6)); var r0 = P(0, 0, e + rise); double sag = hp < 0.5 ? 0.35 * (1 - hp) : 0; r0.Y -= (float)sag * 0.4f; var n = (r0 - e0).Cross(Vector3.Right).Normalized(); if (n.Y < 0) n = -n; var X0 = Vector3.Right * (float)x0; var X1 = Vector3.Right * (float)x1; var nt = n * (float)thick;
            // Sparren und Latten
            for (int q = 0; q < 2; q++) { double xr = x0 + (x1 - x0) * (0.25 + q * 0.5); double len = hp > 0 ? 1 : r.NextDouble() < 0.45 ? 0 : 0.3 + r.NextDouble() * 0.6; if (len <= 0) continue; var p = e0 + Vector3.Right * (float)xr; var t = p + (r0 - e0) * (float)len; if (hp <= 0) t.Y -= (float)(r.NextDouble() * 0.5); k.Rod(p - n * 0.07f, t - n * 0.07f, 0.06, hp <= 0 ? soot : WoodC.Darkened(0.3f), 5); } if (hp <= 0) continue; if (hp < 0.8) for (int j = 1; j < 7; j++) { var p = e0.Lerp(r0, j / 7f); k.Rod(p + X0, p + X1, 0.025, WoodC, 4); }
            double hu = 0.3 + 0.4 * r.NextDouble(), hv = 0.3 + 0.35 * r.NextDouble(), hr = hp > 0.93 ? 0 : 0.14 + 0.62 * (1 - hp); for (int j = 0; j < layers; j++) { int cols = hr <= 0 ? 1 : 7; for (int q = 0; q < cols; q++) { if (cols > 1 && Math.Sqrt(Math.Pow((q + 0.5) / cols - hu, 2) * 0.7 + Math.Pow((j + 0.5) / layers - hv, 2)) + (r.NextDouble() - 0.5) * 0.13 < hr) continue; var xa = X0.Lerp(X1, q / (float)cols); var xb = X0.Lerp(X1, (q + 1) / (float)cols); float dip = hp < 0.5 ? (float)(sag * Math.Sin(Math.PI * (j + 0.5) / layers)) : 0; var p = e0.Lerp(r0, j / (float)layers) + Vector3.Down * dip; var t = e0.Lerp(r0, (j + 1) / (float)layers + 0.015f) + Vector3.Down * dip; var t0 = nt * 1.12f; var t1 = nt * 0.82f; var cc = rc.Darkened(0.06f * (j % 3) + (hp < 0.6 ? 0.12f : 0)); { cc.A = rc == Straw ? 0.1f : rc == Tile ? 0.3f : rc == Shingle ? 0.5f : 0.7f; if (cc.A < 0.2f) cc *= new Color(1.25f, 1.22f, 1.15f, 1); Decke(k, p + xa + t0, p + xb + t0, t + xb + t1, t + xa + t1, n, cc, e0, r0 - e0); } k.Quad(p + xa, p + xb, p + xb + t0, p + xa + t0, -(r0 - e0), rc.Darkened(0.35f)); foreach (var (xx, dd) in new[] { (xa, -1), (xb, 1) }) k.Quad(p + xx, t + xx, t + xx + t1, p + xx + t0, Vector3.Right * dd, rc.Darkened(0.2f)); k.Quad(p + xa, p + xb, t + xb, t + xa, -n, WoodC.Darkened(0.4f)); } }
            if (s == 0 && rise > 0.2 && h.Roof[i * 2 + 1] > 0.3 && hp > 0.3) k.Rod(P(x0, 0, e + rise + thick * 0.7 - sag * 0.4), P(x1, 0, e + rise + thick * 0.7 - sag * 0.4), thick * 0.75, rc.Darkened(0.15f), 7);
        }
    }
    static void Pane(MeshKit k, double x, double y, int a, bool alongX, Color frame, double sill = 0.95) { double o = 0.05; void B(double u0, double u1, double d, double h0, double h1, Color c) { if (alongX) k.Box(x + u0, x + u1, a > 0 ? y : y - d, a > 0 ? y + d : y, h0, h1, c, 0.004); else k.Box(a > 0 ? x : x - d, a > 0 ? x + d : x, y + u0, y + u1, h0, h1, c, 0.004); } B(-0.52, 0.52, o, sill, sill + 1.05, frame); foreach (int s in new[] { 0, 1 }) foreach (double hh in new[] { 0.07, 0.56 }) B(-0.44 + s * 0.46, -0.02 + s * 0.46, o + 0.008, sill + hh, sill + hh + 0.42, Dark); }
    static void Shift(MeshKit k, double x, Action a) { int n = k.Count; a(); k.Move(n, new Vector3((float)x, 0, 0)); }

    /// <summary>Ruine aus den Wandresten der Simulation: Beton und Ziegel stehen teils bis zur Traufe, Holz nur als Stümpfe; jeder weitere Treffer nimmt etwas weg</summary>
    static void Ruin(MeshKit k, House h, Random r, double L, double W)
    {
        bool ch = h.Kind == "church", barn = h.Kind == "barn", bet = !ch && !barn && h.Style == "beton", hard = h.Hard; const double TH = 0.30; double e = Eave(h); Color wall = ch ? Lime : barn ? Grey : h.Style switch { "beton" => Conc, "brick" => new Random((int)(h.X * 7)).NextDouble() < 0.45 ? Brick : Plaster, "thatch" => Lime.Darkened(0.2f), "lehm" => Lehm, "weiss" => Kalk.Darkened(0.1f), _ => Grey }, core = h.Style is "lehm" or "weiss" ? Lehm.Darkened(0.12f) : bet ? Conc.Darkened(0.12f) : hard ? Brick : WoodC, inner = new Color(0.36f, 0.33f, 0.27f); if (h.Burnt) { wall = wall.Lerp(Char, hard ? 0.45f : 0.85f); core = core.Lerp(Char, hard ? 0.35f : 0.85f); inner = inner.Lerp(Char, 0.75f); }
        k.Box(-L - 0.1, L + 0.1, -W - 0.1, W + 0.1, -1.4, 0.2, Stone, 0.03);
        void Slab(int side, double u0, double u1, double h0, double h1, double d0, double d1, Color c, double b = 0.012) { if (u1 - u0 < 0.01 || h1 - h0 < 0.01) return; switch (side) { case 0: k.Box(u0, u1, -W + d0, -W + d1, h0, h1, c, b); break; case 1: k.Box(u0, u1, W - d1, W - d0, h0, h1, c, b); break; case 2: k.Box(-L + d0, -L + d1, u0, u1, h0, h1, c, b); break; default: k.Box(L - d1, L - d0, u0, u1, h0, h1, c, b); break; } }
        Vector3 At(int side, double u, double d, double hh) => side switch { 0 => P(u, -W + d, hh), 1 => P(u, W - d, hh), 2 => P(-L + d, u, hh), _ => P(L - d, u, hh) };
        int nw = Math.Max(1, (int)Math.Floor((h.W - 1.5) / 3.2)); double step = h.W / (nw + 1);
        for (int wi = 0; wi < h.Walls.Length; wi++)
        {
            var w = h.Walls[wi]; double T(int i) => i < 0 || i >= h.Walls.Length || h.Walls[i].Side != w.Side ? w.Top : h.Walls[i].Top; double top = Math.Max(0.1, w.Top), tl = (T(wi - 1) + top) / 2, tr = (T(wi + 1) + top) / 2; int si = w.Side;
            if (!hard)
            {
                // Holzhaus: ein paar Balkenlagen und angekohlte Ständer
                double lh = 0.25; for (double y = 0.2; y + lh < 0.2 + top; y += lh) { double a0 = w.A + r.NextDouble() * 0.3 * (y / Math.Max(0.3, top)), b0 = w.B - r.NextDouble() * 0.3 * (y / Math.Max(0.3, top)); Slab(si, a0, b0, y, y + lh - 0.01, 0, 0.26, wall.Darkened(0.12f * (float)r.NextDouble()), 0.03); } if (r.NextDouble() < 0.45) { double tp = 0.5 + r.NextDouble() * 1.7; k.Rod(At(si, w.A + 0.1, 0.13, 0.1), At(si, w.A + 0.1 + (r.NextDouble() - 0.5) * 0.4, 0.13 + (r.NextDouble() - 0.5) * 0.3, tp), 0.085, h.Burnt ? Char : WoodC.Darkened(0.2f), 6, 0.06); } continue;
            }
            bool win = false; double wu = 0, sill = ch ? 1.6 : 0.95, lint = ch ? 4.6 : 2.0, ww = ch ? 0.6 : 0.52; if (si < 2) for (int i = 1; i <= nw; i++) { double c = -L + i * step; if (c >= w.A && c < w.B) { win = true; wu = c; } } else if (w.A <= 0 && w.B > 0) win = true;
            const int C = 6; for (int i = 0; i < C; i++)
            {
                double u0 = w.A + (w.B - w.A) * i / C, u1 = w.A + (w.B - w.A) * (i + 1) / C, q = (i + 0.5) / C, hh = q < 0.5 ? tl + (top - tl) * q * 2 : top + (tr - top) * (q - 0.5) * 2; bool full = hh > e - 0.12; if (full) hh = e; else hh = Math.Clamp(hh + (r.NextDouble() - 0.5) * 0.42, 0.08, e); void Part(double a, double b) { Slab(si, u0, u1, 0.2 + a, 0.2 + b, 0.03, TH - 0.02, core.Darkened(0.08f * (float)r.NextDouble()), 0.006); double pb = b - (b >= hh - 0.01 && !full ? r.NextDouble() * 0.22 : 0); if (pb > a) { Slab(si, u0, u1, 0.2 + a, 0.2 + pb, 0, 0.03, wall, 0.001); Slab(si, u0, u1, 0.2 + a, 0.2 + Math.Max(a, pb - 0.1), TH - 0.02, TH, inner, 0.001); } }
                bool hole = win && u1 > wu - ww && u0 < wu + ww; if (hole && hh > sill) { Part(0, sill); if (hh > lint + 0.15) { Part(lint, hh); if (h.Burnt) Slab(si, u0, u1, 0.2 + lint + 0.02, 0.2 + Math.Min(hh, lint + 0.7), -0.004, 0, Char, 0.001); } } else Part(0, hh);
                if (bet && !full && r.NextDouble() < 0.75) { double um = (u0 + u1) / 2; var p = At(si, um, 0.14, 0.15 + hh); var m = At(si, um + (r.NextDouble() - 0.5) * 0.12, 0.14, 0.2 + hh + 0.18 + r.NextDouble() * 0.25); k.Rod(p, m, 0.011, Rust, 4); k.Rod(m, m + new Vector3((float)r.NextDouble() - 0.5f, (float)r.NextDouble() * 0.2f - 0.1f, (float)r.NextDouble() - 0.5f) * 0.5f, 0.010, Rust, 4); }
            }
            if (bet && Math.Min(tl, tr) > e - 0.2 && top > e - 0.2) Slab(si, w.A, w.B, 0.2 + e, 0.2 + e + 0.24, -0.1, TH + 0.35 * (float)r.NextDouble(), Conc.Darkened(0.2f), 0.03);
        }
        // Giebeldreieck bleibt stehen, wenn die Wand darunter heil ist; bei der Kirche der Turmstumpf
        if (hard && !bet && !ch && h.Style is not ("lehm" or "weiss")) foreach (int s in new[] { -1, 1 }) { var gs = h.Walls.Where(q => q.Side == (s < 0 ? 2 : 3)).ToList(); if (gs.Average(q => q.Top) < e * 0.88) continue; double rise = Rise(h), x = s * (L - TH / 2), jag = 0; const int N = 22; for (int i = 0; i < N; i++) { double y0 = -W + 2 * W * i / N, y1 = -W + 2 * W * (i + 1) / N, t = 1 - (Math.Abs((y0 + y1) / 2) + W / N) / (W + 0.6); if (i % 3 == 0) jag = 0.35 + 0.65 * r.NextDouble(); if (t > 0) k.Box(x - 0.12, x + 0.12, y0, y1, 0.2 + e - 0.02, 0.2 + e + Math.Max(0.05, rise * t * jag), core.Darkened(0.1f * (float)r.NextDouble()), 0.006); } }
        if (ch) { double th = Math.Max(3.5, 12.5 - h.Pound * 2.2); for (int s = 0; s < 4; s++) for (int i = 0; i < 8; i++) { double u0 = -2.6 + i * 0.65, hh = th * (0.72 + 0.28 * Math.Sin(i * 1.3 + s * 2 + h.X)); var (x0, x1, y0, y1) = s switch { 0 => (u0, u0 + 0.65, -2.6, -2.1), 1 => (u0, u0 + 0.65, 2.1, 2.6), 2 => (-2.6, -2.1, u0, u0 + 0.65), _ => (2.1, 2.6, u0, u0 + 0.65) }; k.Box(-L + 3 + x0, -L + 3 + x1, y0, y1, 0, hh, wall.Darkened(0.06f * (float)r.NextDouble()), 0.02); } }
        // innere Trennwand mit Tür
        if (hard && !ch) { double hi = bet ? e * 0.9 : e * 0.7, a = 0.6; for (double y = -W + TH; y < W - TH; y += 0.45) { a = a * 0.6 + r.NextDouble() * 0.6; double hh = Math.Min(hi, hi * a * (1 - Math.Min(0.7, h.Pound * 0.2))); if (Math.Abs(y - W * 0.3) < 0.5) continue; k.Box(-L * 0.12 - 0.08, -L * 0.12 + 0.08, y, y + 0.45, 0.2, 0.2 + hh, inner.Darkened(0.1f), 0.008); } }
        // Schutthaufen: unruhige Oberfläche, darauf gekippte Brocken, Dachreste, Bretter; flacher nach jedem weiteren Beschuss
        Color rub = h.Burnt ? new Color(0.05f, 0.044f, 0.04f) : bet ? new Color(0.21f, 0.20f, 0.18f) : new Color(0.19f, 0.15f, 0.115f), roofC = h.Burnt && !bet ? Char : bet ? Conc.Darkened(0.2f) : h.Style is "lehm" or "weiss" ? LehmHell : barn || h.Style == "thatch" ? Straw : h.Style == "brick" || ch ? Tile : Shingle; bool wood = !hard; double flat = (hard ? 0.62 : 0.8) / (1 + 0.4 * h.Pound), wide = 1.1 + 0.05 * Math.Min(4, h.Pound);
        double p1 = r.NextDouble() * 6, p2 = r.NextDouble() * 6; double HY(double x, double y) { double ax = Math.Abs(x) / (L * 1.02), ay = Math.Abs(y) / (W * 1.02); return ax >= 1 || ay >= 1 ? 0.10 : 0.2 + (ch ? 1.1 : 0.75) * flat * Math.Pow((1 - ax * ax) * (1 - ay * ay), 0.6) * (0.75 + 0.35 * Math.Sin(x * 1.7 + p1) * Math.Cos(y * 2.1 + p2) + 0.18 * Math.Sin(x * 4.3 + y * 3.1)); }
        int gx = (int)(L * 2 / 0.6), gy = (int)(W * 2 / 0.6); Vector3 G(int i, int j) { double x = -L + 2 * L * i / gx, y = -W + 2 * W * j / gy; return P(x, y, HY(x, y) + 0.05 * Math.Sin(i * 12.9 + j * 78.2)); } for (int i = 0; i < gx; i++) for (int j = 0; j < gy; j++) { var c = rub.Darkened(0.15f + 0.25f * (float)r.NextDouble()); var a0 = G(i, j); var a1 = G(i + 1, j); var a2 = G(i + 1, j + 1); var a3 = G(i, j + 1); var n0 = (a2 - a0).Cross(a1 - a3).Normalized(); if (n0.Y < 0) n0 = -n0; k.Quad(a0, a1, a2, a3, n0, c); }
        void Loose(double x, double y, double hz, Vector3 half, Color c, float tilt) { int n0 = k.Count; k.Box(-half.X, half.X, -half.Z, half.Z, -half.Y, half.Y, c, Math.Min(0.03, half.Y * 0.4)); k.Transform(n0, new Transform3D(new Basis(new Vector3((float)r.NextDouble() - 0.5f, 0, (float)r.NextDouble() - 0.5f).Normalized(), tilt) * new Basis(Vector3.Up, (float)r.NextDouble() * 6.28f), P(x, y, hz))); }
        for (int i = 0; i < (ch ? 520 : 320); i++)
        {
            double x = (r.NextDouble() * 2 - 1) * L * wide, y = (r.NextDouble() * 2 - 1) * W * (wide + 0.07); int kd = r.Next(10); double s = kd < 6 ? 0.06 + r.NextDouble() * 0.15 : 0.14 + r.NextDouble() * 0.26, th = kd < 6 ? s * 0.6 : kd < 9 ? 0.03 : 0.08; if (r.NextDouble() < h.Pound * 0.12) s *= 0.6; Loose(x, y, HY(x, y) + s * 0.2, new((float)s, (float)th, (float)s * 0.65f), (kd < 6 ? (wood && !h.Burnt ? wall.Lerp(WoodC, 0.6f) : r.NextDouble() < 0.5 ? core : wall) : kd < 9 ? roofC : WoodC).Darkened((float)r.NextDouble() * 0.4f), (float)(r.NextDouble() * (kd < 6 ? 1.5 : 0.6)));
        }
        // Beton: gebrochene Deckenplatten, die an den Wänden lehnen, mit heraushängendem Stahl
        if (bet) for (int i = 0; i < 5; i++) { double x = (r.NextDouble() * 1.6 - 0.8) * L, y = (i % 2 == 0 ? -1 : 1) * W * (0.25 + 0.3 * r.NextDouble()), a = 0.7 + r.NextDouble() * 0.7, b = 0.6 + r.NextDouble() * 0.7; float tilt = (float)((i % 2 == 0 ? 1 : -1) * (0.25 + r.NextDouble() * 0.6)); int n0 = k.Count; k.Box(-a, a, -b, b, -0.11, 0.11, Conc.Darkened(0.1f + 0.2f * (float)r.NextDouble()), 0.03); for (int j = 0; j < 5; j++) { double q = -b + b * 2 * (j + 0.5) / 5; k.Rod(P(a - 0.02, q, 0), P(a + 0.2 + r.NextDouble() * 0.3, q + (r.NextDouble() - 0.5) * 0.2, (r.NextDouble() - 0.7) * 0.3), 0.011, Rust, 4); } k.Transform(n0, new Transform3D(new Basis(Vector3.Right, tilt) * new Basis(Vector3.Back, (float)(r.NextDouble() - 0.5) * 0.4f), P(x, y, HY(x, y) + 0.3 + b * Math.Abs(Math.Sin(tilt)) * 0.8))); }
        for (int i = 0; i < (ch ? 16 : bet ? 2 : 11) - (int)Math.Min(6, h.Pound * 1.5); i++) { double x = (r.NextDouble() * 2 - 1) * L * 0.8, y = (r.NextDouble() * 2 - 1) * W * 0.8, q = r.NextDouble() * 6.28, l = 1.2 + r.NextDouble() * 2.2, z = HY(x, y); k.Rod(P(x, y, z), P(x + Math.Cos(q) * l, y + Math.Sin(q) * l, z + 0.2 + r.NextDouble() * 1.3), 0.075, h.Burnt ? Char : WoodC.Darkened(0.3f * (float)r.NextDouble()), 5); }
        if (!ch && !barn && !bet && h.Style is not ("lehm" or "weiss")) { double ht = Math.Max(0.9, 3.7 - h.Pound * 0.9) + r.NextDouble() * 0.4; k.Box(L * 0.25 - 0.32, L * 0.25 + 0.32, -0.32, 0.32, 0, ht, h.Burnt ? Brick.Darkened(0.5f) : Brick, 0.03); k.Box(L * 0.25 - 0.32, L * 0.25 + 0.1, -0.32, 0.12, ht, ht + 0.25, h.Burnt ? Brick.Darkened(0.55f) : Brick.Darkened(0.1f), 0.03); k.Box(L * 0.25 - 0.85, L * 0.25 - 0.32, -0.5, 0.5, 0.1, 1.15, Lime.Darkened(h.Burnt ? 0.6f : 0.25f), 0.04); }
    }

    // ------------------------------------------------------------ Lager und Stützpunkte

    Node3D Flag(Nation n, Vector3 at, float hh = 7)
    {
        var o = new Node3D { Position = at }; var k = new MeshKit(); k.Rod(Vector3.Down * 0.5f, Vector3.Up * hh, 0.05, new Color(0.3f, 0.28f, 0.24f), 8, 0.03); o.AddChild(new MeshInstance3D { Mesh = k.Build(clean) }); var f = new MeshKit(); const int N = 24; float W2 = 2.4f, H2 = 1.5f;
        // Reichskriegsflagge als schlichtes Schwarz-Weiss-Rot, Polen Weiss-Rot
        Color[] bands = n == Nation.DE ? new[] { new Color(0.03f, 0.03f, 0.03f), new Color(0.75f, 0.75f, 0.72f), new Color(0.45f, 0.03f, 0.03f) } : new[] { new Color(0.75f, 0.75f, 0.72f), new Color(0.50f, 0.04f, 0.07f) };
        var land = w.Army(n); Color rot = new(0.56f, 0.03f, 0.05f), weiss = new(0.76f, 0.76f, 0.72f), blau = new(0.025f, 0.06f, 0.24f), gruen = new(0.03f, 0.28f, 0.09f); int rows = bands.Length; if (land == Country.UK) rows = 24; else if (land is Country.FR or Country.IT) rows = 2;
        // Union Jack als Raster, Trikoloren senkrecht
        Color Feld(int i, int b) { if (land == Country.FR) return i < 8 ? blau : i < 16 ? weiss : rot; if (land == Country.IT) return i < 8 ? gruen : i < 16 ? weiss : rot; if (land != Country.UK) return bands[b]; int dx = Math.Abs(2 * i - 23), dy = Math.Abs(2 * b - 23); if (dx <= 3 || dy <= 3) return rot; if (dx <= 5 || dy <= 7) return weiss; int q = Math.Abs(dx - dy); return q <= 1 ? rot : q <= 4 ? weiss : blau; }
        for (int b = 0; b < rows; b++) for (int i = 0; i < N; i++) { float y0 = -H2 * b / rows, y1 = -H2 * (b + 1) / rows, x0 = W2 * i / N, x1 = W2 * (i + 1) / N; f.Tag = new Vector2(0, x0 / W2); k = f; Vector3 A(float x, float y) => new(x, y + H2, 0); void V(Vector3 a, Vector3 c, Vector3 d) => f.Tri(a, c, d, Vector3.Back, Feld(i, b)); f.Tag = new Vector2(0, (x0 + x1) / 2 / W2); V(A(x0, y0), A(x1, y0), A(x1, y1)); V(A(x0, y0), A(x1, y1), A(x0, y1)); }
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
        var t = new VehicleModel(w.LogDef(n, false).Id) { Position = g.At(q.X - 2 * s, q.Y - 19), Rotation = new Vector3(0, 0.5f, 0) }; o.AddChild(t); o.AddChild(Flag(n, g.At(q.X, q.Y), 9)); return o;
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
        else if (b.Kind == "barracks") { k.Box(-L, L, -W * 0.6, W * 0.6, -0.6, 2.5, Grey, 0.02); for (double x = -L; x < L; x += 0.3) foreach (int a in new[] { -1, 1 }) k.Box(x + 0.01, x + 0.28, a > 0 ? W * 0.6 : -W * 0.6 - 0.03, a > 0 ? W * 0.6 + 0.03 : -W * 0.6, 0, 2.5, Grey.Darkened((float)r.NextDouble() * 0.2f), 0.003); for (double x = -L + 2; x < L - 1; x += 3) foreach (int a in new[] { -1, 1 }) Pane(k, x, a * (W * 0.6 + 0.03), a, true, Lime); Roof(k, L, W * 0.6, 2.5, 1.5, 0.4, Shingle, 6, 0.08); foreach (int a in new[] { -1, 1 }) k.Tri(P(a * L, -W * 0.6, 2.5), P(a * L, W * 0.6, 2.5), P(a * L, 0, 3.75), new Vector3(a, 0, 0), Grey); k.Box(L, L + 0.05, -0.5, 0.5, 0, 2.1, WoodC, 0.01); }
        else if (b.Kind == "depot") { for (double x = -L + 1; x <= L - 1; x += (2 * L - 2) / 4) foreach (int a in new[] { -1, 1 }) k.Rod(P(x, a * (W - 1), -0.4), P(x, a * (W - 1), 3.3), 0.12, WoodC, 7); Roof(k, L - 0.6, W - 1, 3.3, 1.7, 0.6, de ? Tent : new Color(0.21f, 0.185f, 0.115f), 1, 0.05); for (int i = 0; i < 9; i++) k.Lathe(P(L - 3 + i % 3 * 0.65, -W + 1.6 + i / 3 * 0.65, 0), Vector3.Up, new[] { (0.29, 0.0), (0.29, 0.86), (0.0, 0.86) }, 14, new Color(0.09f, 0.085f, 0.06f)); Crates(k, -L + 2, -W + 1.6, 9, r); var t = new VehicleModel(de ? "de_lkw" : "pl_lkw") { Position = new Vector3(0, 0, 0.5f) }; o.AddChild(t); }
        else { WallTent(k, L, W, 1.9, 3.6, Canvas.Lightened(0.15f)); foreach (int a in new[] { -1, 1 }) { var nrm = new Vector3(0, (float)W, a * 1.7f).Normalized(); var m = P(0, a * W * 0.5, 2.75) + nrm * 0.03f; var v = nrm.Cross(Vector3.Right).Normalized(); k.Quad(m - Vector3.Right * 1.1f - v * 1.1f, m + Vector3.Right * 1.1f - v * 1.1f, m + Vector3.Right * 1.1f + v * 1.1f, m - Vector3.Right * 1.1f + v * 1.1f, nrm, new Color(0.7f, 0.69f, 0.65f)); m += nrm * 0.02f; foreach (var (u, z) in new[] { (Vector3.Right, v), (v, Vector3.Right) }) k.Quad(m - u * 0.85f - z * 0.27f, m + u * 0.85f - z * 0.27f, m + u * 0.85f + z * 0.27f, m - u * 0.85f + z * 0.27f, nrm, new Color(0.5f, 0.03f, 0.03f)); } }
        o.AddChild(new MeshInstance3D { Mesh = k.Build(clean) }); o.Position = g.At(b.X, b.Y); o.Rotation = new Vector3(0, -(float)b.A, 0); return o;
    }
}
