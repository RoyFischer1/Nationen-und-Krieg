using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

/// <summary>kahle Laubbäume im Winter; Fichten und Kiefern nehmen dieselben Netze wie im Sommer und bekommen den Schnee über das Zweigbild zweige_winter.bin</summary>
public static partial class Baum
{
    /** Zweigbilder und Baumformen für den Winter */ public static bool Winter;
    /// <summary>art: 0 Birke mit hängenden feinen Zweigen, 1 Eiche oder Espe</summary>
    public static Mesh Kahl(int seed, int art, bool low)
    {
        var b = new Bau(seed, low); bool bi = art == 0; float H = bi ? b.F(12, 16) : b.F(10.5f, 13.5f); Color c = bi ? new(0.60f, 0.585f, 0.56f) : new(0.165f, 0.135f, 0.110f), z = bi ? new(0.095f, 0.066f, 0.058f) : new(0.125f, 0.102f, 0.085f), t0 = bi ? new(0.215f, 0.180f, 0.172f) : new(0.205f, 0.170f, 0.145f), t1 = bi ? new(0.330f, 0.285f, 0.270f) : new(0.295f, 0.245f, 0.205f); float rinde = bi ? Birke : Eiche, r0 = bi ? 0.15f : 0.24f;
        var st = b.Bogen(Vector3.Down * 0.5f, new Vector3(b.F(-0.8f, 0.8f), H, b.F(-0.8f, 0.8f)), 0, 10, bi ? 0.012f : 0.022f); b.Holz(st, r0, 0.018f, 10, c, rinde, true, bi ? y => y > H * 0.78f ? z.Lerp(c, 0.25f) : c : null); int n = bi ? 24 : 18;
        for (int i = 0; i < n; i++)
        {
            float t = (bi ? 0.26f : 0.30f) + (bi ? 0.72f : 0.67f) * i / (n - 1f), w = i * 2.4f + b.F(-0.35f, 0.35f); int s0 = Math.Min(st.Count - 2, (int)(t * (st.Count - 1))); var a = st[s0].Lerp(st[s0 + 1], t * (st.Count - 1) - s0); float L = (bi ? 3.1f : 3.7f) * MathF.Sin(MathF.Min(1, (1.14f - t) * 1.45f) * 1.57f) * b.F(0.72f, 1.08f), steil = bi ? b.F(0.75f, 1.25f) : b.F(0.35f, 0.85f); var ho = new Vector3(MathF.Cos(w), 0, MathF.Sin(w)); var e = a + ho * L * 0.80f + Vector3.Up * L * steil * 0.62f; var ast = b.Bogen(a, e, bi ? -0.07f : -0.05f, 5, 0.05f); if (!low || i % 2 == 0) b.Holz(ast, (bi ? 0.042f : 0.075f) * (1.15f - t * 0.75f), 0.007f, 6, z, bi ? Glatt : Eiche); var licht = ho * 0.5f + Vector3.Up * 0.7f;
            void Zw(Vector3 p, Vector3 d, float g, float be) => b.Zweig(p, d, b.D() + ho * 0.3f, g * b.F(0.85f, 1.15f), g * b.F(0.9f, 1.2f), bi ? 1 : 0, t0.Lerp(t1, b.F(0, 1)), licht + b.D() * 0.3f, be);
            // feine Zweige entlang des Astes, am Ende ein Büschel; bei der Birke hängen die Ruten
            int m = low ? 1 : 4; float gr = (bi ? 1.20f : 1.30f) * (low ? 1.55f : 1); for (int j = 0; j < m; j++) { float q = low ? 0.72f : 0.28f + 0.70f * j / (m - 1f); var p = a.Lerp(e, q) + Vector3.Up * L * (bi ? 0.28f : 0.2f) * 4 * q * (1 - q) * 0.25f; var seit = ho.Cross(Vector3.Up) * (j % 2 == 0 ? 1 : -1); Zw(p, (e - a).Normalized() * 0.8f + seit * b.F(0.3f, 0.9f) + Vector3.Up * b.F(0, 0.5f), gr * (0.75f + 0.35f * q), 0.4f); }
            if (bi) for (int j = 0; j < (low ? 1 : 2); j++) Zw(a.Lerp(e, b.F(0.65f, 1)) , Vector3.Down + ho * b.F(0.2f, 0.7f) + b.D() * 0.25f, gr * 1.05f, 0.9f);
        }
        for (int i = 0; i < 4; i++) b.Zweig(st[^1] + Vector3.Down * 0.5f, Vector3.Up + b.D() * 0.45f, b.D(), 1.1f, 1.35f, bi ? 1 : 0, t1, Vector3.Up, 0.6f); return b.K.Build(Mat(bi ? 0.12f : 0.07f));
    }
    /// <summary>kahler Busch: aufrechte Ruten aus dem Fuss</summary>
    public static Mesh KahlBusch(int seed, Vector3 r, int n, bool low)
    {
        var b = new Bau(seed, low); if (low) n = n / 2 + 1; for (int i = 0; i < n; i++) { float w = i * 2.39996f, q = MathF.Sqrt((i + 0.5f) / n); var o = new Vector3(MathF.Cos(w) * q, 0, MathF.Sin(w) * q); float g = r.Y * b.F(0.85f, 1.25f) * (low ? 1.15f : 1); b.Zweig(o * r * 0.30f + Vector3.Down * 0.06f, Vector3.Up + o * 0.75f + b.D() * 0.2f, b.D() + o * 0.3f, g * 1.05f, g, 5, new Color(0.200f, 0.150f, 0.115f).Lerp(new Color(0.330f, 0.235f, 0.155f), b.F(0, 1)), o + Vector3.Up * 0.8f, 0.3f); } return b.K.Build(Mat(0.05f));
    }
    /// <summary>junge Fichte im Unterholz, bis unten verschneit</summary>
    public static Mesh JungFicht(int seed, bool low)
    {
        var b = new Bau(seed, low); float H = b.F(1.7f, 2.6f); Color g0 = new(0.055f, 0.110f, 0.058f), g1 = new(0.110f, 0.175f, 0.080f); b.Holz(new List<Vector3> { Vector3.Down * 0.3f, new(0, H * 0.5f, 0), new(0, H, 0) }, 0.035f, 0.008f, 5, new Color(0.14f, 0.10f, 0.08f), Kiefer); float dy = low ? 0.55f : 0.30f;
        for (float y = 0.12f; y < H - 0.15f; y += dy) { float L = (H - y) * 0.40f + 0.16f; int n = low ? 4 : 6; float w0 = b.F(0, 6); for (int i = 0; i < n; i++) { float w = w0 + Mathf.Tau * i / n; var d = new Vector3(MathF.Cos(w), Mathf.Lerp(-0.22f, 0.40f, y / H), MathF.Sin(w)); b.Zweig(new Vector3(0, y, 0), d, Vector3.Up + b.D() * 0.3f, L * 0.95f, L, 3, g0.Lerp(g1, b.F(0, 1)), new Vector3(d.X, 0.8f, d.Z), 0.3f); } } b.Zweig(new Vector3(0, H - 0.45f, 0), Vector3.Up, Vector3.Right, 0.3f, 0.6f, 3, g1, Vector3.Up, 0.4f); b.Zweig(new Vector3(0, H - 0.45f, 0), Vector3.Up, Vector3.Back, 0.3f, 0.6f, 3, g1, Vector3.Up, 0.4f); return b.K.Build(Mat(0.07f));
    }
}

/// <summary>Ansicht der Karte «Vor Moskau»: Schneeboden, Eis, Winterwald, Schneewehen</summary>
public partial class Ground
{
    bool Winter => M.Winter;
    /// <summary>Eisflächen liegen eben und etwas tiefer als das Ufer</summary>
    void Eisflaechen()
    {
        foreach (var (l, r) in M.Eis)
        {
            // Höhe des Eises längs der Linie, geglättet; Teiche haben eine einzige Höhe
            bool teich = l.Count == 2; var hoch = l.Select(p => H((float)p.X, (float)p.Y)).ToArray(); if (teich) { float tief = hoch.Min(); for (int i = 0; i < hoch.Length; i++) hoch[i] = tief; } else for (int q = 0; q < 6; q++) for (int i = 1; i + 1 < hoch.Length; i++) hoch[i] = (hoch[i - 1] + hoch[i] * 2 + hoch[i + 1]) / 4;
            float R = (float)r + 11; var ziel = new Dictionary<int, (float d, float y)>(); for (int s = 0; s + 1 < l.Count; s++) { Pt a = l[s], b = l[s + 1]; double vx = b.X - a.X, vy = b.Y - a.Y, l2 = Math.Max(1e-6, vx * vx + vy * vy); for (int j = Math.Max(0, (int)((Math.Min(a.Y, b.Y) - R + Off) / G)); j <= Math.Min(gh - 1, (int)((Math.Max(a.Y, b.Y) + R + Off) / G)); j++) for (int i = Math.Max(0, (int)((Math.Min(a.X, b.X) - R + Off) / G)); i <= Math.Min(gw - 1, (int)((Math.Max(a.X, b.X) + R + Off) / G)); i++) { double px = i * G - Off, py = j * G - Off, t = Math.Clamp(((px - a.X) * vx + (py - a.Y) * vy) / l2, 0, 1); float d = (float)M_.Hyp(px - a.X - vx * t, py - a.Y - vy * t) - (float)r; int k = j * gw + i; if (d < R && (!ziel.TryGetValue(k, out var o) || d < o.d)) ziel[k] = (d, Mathf.Lerp(hoch[s], hoch[s + 1], (float)t)); } }
            float unter = teich ? 0.30f : 0.75f; foreach (var (k, (d, y)) in ziel) h[k] = Mathf.Lerp(y - unter, h[k], Mathf.SmoothStep(2.6f, teich ? 10f : 8f, d));
        }
    }
    void WinterSplat()
    {
        System.Threading.Tasks.Parallel.For(0, sh, j => { for (int i = 0; i < sw; i++) { float x = i + 0.5f, z = j + 0.5f, d = (float)M.EisDist(x, z), rd = dRoad[j * sw + i]; int k = (j * sw + i) * 4; bC[k] = (byte)(255 * (1 - Mathf.SmoothStep(-0.5f, 1.2f, d)) * (rd < 4 ? 0.15f : 1)); bC[k + 1] = (byte)(255 * 0.55f * (1 - Mathf.SmoothStep(3.2f, 6.2f, rd))); } });
        foreach (var o in M.Houses) { Paint(bC, 1, o.X, o.Y, Math.Max(o.W, o.H) * 0.62 + 2.5, 0.75f, false); foreach (var d in o.Doors) { double ca = Math.Cos(o.A), sa = Math.Sin(o.A); for (double q = 0; q < 9; q += 1.2) { double lx = d.X + d.Nx * q, ly = d.Y + d.Ny * q; Paint(bC, 1, o.X + lx * ca - ly * sa, o.Y + lx * sa + ly * ca, 2.2, 0.85f, false); } } }
        foreach (var q in M.Hq) Paint(bC, 1, q.X, q.Y, 34, 0.9f, false); foreach (var z in M.Zones) Paint(bC, 1, z.Site.X, z.Site.Y, 17, 0.8f, false);
        var ic = Image.CreateFromData(sw, sh, false, Image.Format.Rgba8, bC); ic.GenerateMipmaps(); soil.SetShaderParameter("splat_c", ImageTexture.CreateFromImage(ic));
    }
    void WinterTrees()
    {
        var r = new RandomNumberGenerator { Seed = 79 }; Kind K(Func<bool, Mesh> f) => new() { Hi = f(false), Lo = f(true) };
        var ficht = new[] { K(l => Baum.Ficht(2, l)), K(l => Baum.Ficht(31, l)), K(l => Baum.Ficht(37, l)) }; var kief = new[] { K(l => Baum.Kief(1, l)), K(l => Baum.Kief(12, l)) }; var birke = new[] { K(l => Baum.Kahl(61, 0, l)), K(l => Baum.Kahl(62, 0, l)), K(l => Baum.Kahl(63, 0, l)) }; var espe = new[] { K(l => Baum.Kahl(71, 1, l)) }; var jung = new[] { K(l => Baum.JungFicht(81, l)), K(l => Baum.JungFicht(82, l)) }; var bush = new[] { K(l => Baum.KahlBusch(9, new(1.1f, 1.5f, 1.1f), 15, l)), K(l => Baum.KahlBusch(10, new(0.8f, 1.0f, 0.8f), 11, l)) };
        // Nadelbestand und Birkenbestand wechseln; die zusätzlichen Bäume richten sich nach den Nachbarn aus der Simulation
        vt.AddRange(M.Trees); var nadel = new float[M.W * M.H]; var zahl = new int[M.W * M.H]; foreach (var t in M.Trees) { int c = Math.Clamp((int)(t.Y / 25), 0, M.H - 1) * M.W + Math.Clamp((int)(t.X / 25), 0, M.W - 1); zahl[c]++; if (t.Conifer) nadel[c]++; }
        for (int cy = 0; cy < M.H; cy++) for (int cx = 0; cx < M.W; cx++) { int c = cy * M.W + cx; if (M.Terrain[c] != GameMap.FOREST) continue; float an = zahl[c] > 0 ? nadel[c] / zahl[c] : 0.5f; for (int i = 0; i < 6; i++) { float x = (cx + r.Randf()) * 25, z = (cy + r.Randf()) * 25; if (RoadDist(x, z) > 6 && !M.ImHaus(x, z, 2)) vt.Add(new Sim.Tree { X = x, Y = z, R = r.RandfRange(3, 6.5f), Conifer = r.Randf() < an }); } }
        for (int i = 0; i < vt.Count; i++)
        {
            var t = vt[i]; bool wood = M.TerrainAt(t.X, t.Y) == GameMap.FOREST; var k = t.Conifer ? i % 4 == 3 ? kief[i / 4 % 2] : ficht[i % 3] : i % 9 == 4 ? espe[0] : birke[i % 3]; float s = (t.Conifer ? 0.62f : 0.60f) + (float)t.R * 0.06f; if (!wood) s *= 0.92f;
            k.List.Add((At(t.X, t.Y), r.Randf() * Mathf.Tau, s, i)); int key = ((int)t.X >> 3) * 4096 + ((int)t.Y >> 3); if (!treeGrid.TryGetValue(key, out var l)) treeGrid[key] = l = new(); l.Add(i);
        }
        for (int cy = 0; cy < M.H; cy++) for (int cx = 0; cx < M.W; cx++) if (M.Terrain[cy * M.W + cx] == GameMap.FOREST) for (int i = 0; i < 5; i++) { float x = (cx + r.Randf()) * 25, z = (cy + r.Randf()) * 25; if (RoadDist(x, z) < 6 || M.ImHaus(x, z, 2)) continue; (i < 2 ? jung[i] : bush[i % 2]).List.Add((At(x, z), r.Randf() * 6.28f, r.RandfRange(0.6f, 1.2f), -1)); }
        // Weidengestrüpp am Ufer
        foreach (var (l, rr) in M.Eis) for (int i = 0; i < l.Count * 5; i++) { var p = l[(int)(r.Randf() * l.Count)]; float w = r.Randf() * 6.28f, q = (float)rr + r.RandfRange(1.5f, 7f), x = (float)p.X + MathF.Cos(w) * q * 1.3f, z = (float)p.Y + MathF.Sin(w) * q * 1.3f; if (x < 3 || z < 3 || x > W - 3 || z > D - 3 || M.EisDist(x, z) is < 0.8 or > 8 || RoadDist(x, z) < 6 || M.ImHaus(x, z, 2)) continue; bush[i % 2].List.Add((At(x, z), w, r.RandfRange(0.55f, 1.15f), -1)); }
        var gross = ficht.Concat(kief).Concat(birke).Concat(espe).ToArray(); foreach (var k in gross.Concat(jung).Concat(bush)) Tiles(k, 60, 105);
        foreach (var k in gross) k.List.Clear(); int fi = 0; foreach (var (p, s) in farTrees) { fi++; (noise.GetNoise2D(p.X * 2.2f - 300, p.Z * 2.2f) > 0.04f ? birke[fi % 2] : ficht[fi % 3]).List.Add((p, s * 5, s, -1)); } foreach (var k in gross) { if (k.List.Count == 0) continue; k.Hi = k.Lo; Tiles(k, 300, 0); }
    }
    /// <summary>dürre Halme und Stauden, die aus dem Schnee schauen</summary>
    static Mesh WinterGras()
    {
        var rng = new RandomNumberGenerator { Seed = 41 }; var k = new MeshKit { N0 = Vector3.Up }; for (int i = 0; i < 3; i++) { float a = rng.Randf() * Mathf.Tau, hh = rng.RandfRange(0.10f, 0.42f), w = 0.0045f, le = rng.RandfRange(0.03f, 0.16f); var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var s = new Vector3(-d.Z, 0, d.X) * w; var o = new Vector3(rng.RandfRange(-0.16f, 0.16f), -0.02f, rng.RandfRange(-0.16f, 0.16f)); var c0 = new Color(0.235f, 0.175f, 0.095f); var c1 = new Color(0.365f, 0.285f, 0.165f); var m = o + d * le * 0.35f + Vector3.Up * hh * 0.6f; k.Tag = new Vector2(0, 0.35f); k.Quad(o - s, o + s, m + s * 0.8f, m - s * 0.8f, Vector3.Up + d, c0); k.Tag = new Vector2(0, 0.9f); k.Tri(m - s * 0.8f, m + s * 0.8f, o + d * le + Vector3.Up * hh, Vector3.Up + d, c1); } return k.Build(Plant(0.05f, 34, 56));
    }
    /// <summary>Schneewehe: flache Luvseite, scharfer, leicht geschwungener Kamm, steile Leeseite; läuft ringsum in den Boden aus</summary>
    static Mesh Wehe()
    {
        var k = new MeshKit { Weld = true }; const int N = 26, Q = 18; float L = 2.15f, B = 1.75f; Vector3 S(int i, int j)
        {
            float u = -1 + 2f * i / N, v = -1 + 2f * j / Q, kamm = 0.22f + 0.10f * MathF.Sin(u * 3.1f + 0.6f), laengs = MathF.Pow(Math.Max(0, 1 - u * u), 0.8f), prof = v < kamm ? MathF.Pow((v + 1) / (kamm + 1), 1.65f) : MathF.Pow(1 - (v - kamm) / (1 - kamm), 1.35f); float hh = 0.90f * laengs * prof * (1 + 0.10f * MathF.Sin(u * 7 + 1)); return new Vector3(u * L, hh - 0.05f, v * B * (0.72f + 0.28f * laengs));
        }
        Vector3 Nn(int i, int j) { var a = S(Math.Min(N, i + 1), j) - S(Math.Max(0, i - 1), j); var b = S(i, Math.Min(Q, j + 1)) - S(i, Math.Max(0, j - 1)); var n = b.Cross(a); n = n.LengthSquared() < 1e-9f ? Vector3.Up : n.Normalized(); float h0 = S(i, j).Y; return n.Lerp(Vector3.Up, 1 - Mathf.Clamp((h0 + 0.05f) * 6, 0, 1)).Normalized(); }
        var c = Colors.White; for (int i = 0; i < N; i++) for (int j = 0; j < Q; j++) { Vector3 a = S(i, j), b = S(i + 1, j), d = S(i + 1, j + 1), e = S(i, j + 1); k.Emit3(a, b, d, Nn(i, j), Nn(i + 1, j), Nn(i + 1, j + 1), c, c, c, Vector2.Zero, Vector2.Zero, Vector2.Zero); k.Emit3(a, d, e, Nn(i, j), Nn(i + 1, j + 1), Nn(i, j + 1), c, c, c, Vector2.Zero, Vector2.Zero, Vector2.Zero); } return k.Build(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/wehe.gdshader") });
    }
}

/// <summary>leichter Schneefall um die Kamera: feste Punktwolke, die der Shader mit Wind und Zeit durch einen Kasten um das Auge schiebt</summary>
public partial class Schneefall : MultiMeshInstance3D
{
    public Schneefall()
    {
        const int N = 2600; var r = new RandomNumberGenerator { Seed = 12 }; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new QuadMesh { Size = Vector2.One, Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/flocke.gdshader") } }, InstanceCount = N }; for (int i = 0; i < N; i++) mm.SetInstanceTransform(i, new Transform3D(Basis.Identity, new Vector3(r.Randf(), r.Randf(), r.Randf()))); Multimesh = mm; CastShadow = ShadowCastingSetting.Off; ExtraCullMargin = 16384; CustomAabb = new Aabb(new Vector3(-5000, -5000, -5000), Vector3.One * 10000);
    }
}
