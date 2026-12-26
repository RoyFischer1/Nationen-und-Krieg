using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>Gelände der Partie in 3D: Höhen, Bodenarten, Fluss, Brücken, Bäume, Hecken, Gras. Karte (x, y) = Welt (x, z).</summary>
public partial class Ground : Node3D
{
    public const float G = 2; const float Off = 60; // Gitter reicht etwas über den Kartenrand
    public readonly GameMap M; public readonly GameMapRiver Flow; readonly float[] h; readonly int gw, gh; readonly FastNoiseLite noise = new() { Seed = 1939, Frequency = 0.006f, FractalOctaves = 3 };
    public float W => (float)M.Width; public float D => (float)M.Height;
    readonly ShaderMaterial soil; Image splatB = null!; ImageTexture texB = null!; byte[] bB = null!; int sw, sh; bool splatDirty;

    public Ground(GameMap map)
    {
        M = map; Flow = map.Flow!; gw = (int)((W + 2 * Off) / G) + 1; gh = (int)((D + 2 * Off) / G) + 1; h = new float[gw * gh];
        Parallel.For(0, gh, j => { for (int i = 0; i < gw; i++) h[j * gw + i] = Raw(i * G - Off, j * G - Off); }); Flatten();
        soil = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/terrain.gdshader") }; Splat(); Chunks(); Far(); River(); Bridges(); Trees(); Barriers(); GrassMesh();
    }

    // ------------------------------------------------------------ Höhe

    /// <summary>geglättete Höhe aus dem 25-m-Raster der Simulation, mit Flussbett und Rampen zur Brücke</summary>
    float Raw(float x, float z)
    {
        float cx = Mathf.Clamp(x, 0, W), cz = Mathf.Clamp(z, 0, D), fx = cx / 25 - 0.5f, fz = cz / 25 - 0.5f; int x0 = (int)MathF.Floor(fx), z0 = (int)MathF.Floor(fz); float tx = fx - x0, tz = fz - z0, sum = 0;
        for (int j = -1; j <= 2; j++) { float wz = B(j, tz), row = 0; for (int i = -1; i <= 2; i++) row += B(i, tx) * M.Elev[Math.Clamp(z0 + j, 0, M.H - 1) * M.W + Math.Clamp(x0 + i, 0, M.W - 1)]; sum += wz * row; }
        sum += noise.GetNoise2D(x * 6, z * 6) * 0.22f; float ex = Math.Max(Math.Max(-x, x - W), Math.Max(-z, z - D)); if (ex > 0) sum += noise.GetNoise2D(x, z) * Math.Min(1, ex / 250) * 16;
        if (M.River.Count == 0) return sum;
        float d = (float)RiverDist(x, z); if (d > 75) return sum; float L = (float)Flow.Level(cz), bed = L - 1.7f;
        foreach (var c in Flow.Cross)
        {
            float dx = x - (float)c.A.X, dz = z - (float)c.A.Y, s = dx * (float)c.Ux + dz * (float)c.Uy, q = Math.Abs(-dx * (float)c.Uy + dz * (float)c.Ux), len = (float)c.Len; if (q > 26 || s < -45 || s > len + 45) continue;
            if (c.Ford) { bed = Mathf.Lerp(L - 0.32f, bed, Mathf.SmoothStep(8, 20, q)); continue; }
            float o = s < 0 ? -s : s > len ? s - len : 0, inside = Math.Min(s, len - s); float k = (1 - Mathf.SmoothStep(2, 34, o)) * (1 - Mathf.SmoothStep(4.2f, 13, q)) * (inside > 0 ? 1 - Mathf.SmoothStep(1.5f, 4.5f, inside) : 1); sum = Mathf.Lerp(sum, Math.Max(sum, L + DeckH - 0.04f), k);
        }
        return Mathf.Lerp(bed, sum, Mathf.SmoothStep(19, 38, d));
    }
    double RiverDist(float x, float z) { double a = Flow.Dist(x, z); if (z < 0 || z > D) { var e = z < 0 ? M.River.OrderBy(p => Math.Abs(p.Y)).First() : M.River.OrderBy(p => Math.Abs(p.Y - D)).First(); a = Math.Min(a, Math.Abs(x - e.X)); } return a; }
    public const float DeckH = 2.1f;
    static float B(int i, float t) => i switch { -1 => (1 - t) * (1 - t) * (1 - t) / 6, 0 => (3 * t * t * t - 6 * t * t + 4) / 6, 1 => (-3 * t * t * t + 3 * t * t + 3 * t + 1) / 6, _ => t * t * t / 6 };

    /// <summary>Unter Häusern eben</summary>
    void Flatten()
    {
        foreach (var o in M.Houses)
        {
            float hc = H((float)o.X, (float)o.Y), R = (float)Math.Max(o.W, o.H) / 2 + 9; float ca = MathF.Cos((float)o.A), sa = MathF.Sin((float)o.A);
            for (int j = (int)((o.Y - R + Off) / G); j <= (o.Y + R + Off) / G; j++) for (int i = (int)((o.X - R + Off) / G); i <= (o.X + R + Off) / G; i++) { if (i < 0 || j < 0 || i >= gw || j >= gh) continue; float dx = i * G - Off - (float)o.X, dz = j * G - Off - (float)o.Y, lx = Math.Max(0, Math.Abs(dx * ca + dz * sa) - (float)o.W / 2), lz = Math.Max(0, Math.Abs(-dx * sa + dz * ca) - (float)o.H / 2), dd = MathF.Sqrt(lx * lx + lz * lz); h[j * gw + i] = Mathf.Lerp(hc, h[j * gw + i], Mathf.SmoothStep(1.5f, 7, dd)); }
        }
    }

    public float H(float x, float z)
    {
        float fx = Mathf.Clamp((x + Off) / G, 0, gw - 1.001f), fz = Mathf.Clamp((z + Off) / G, 0, gh - 1.001f); int i = (int)fx, j = (int)fz; float tx = fx - i, tz = fz - j; int k = j * gw + i; float a = h[k], b = h[k + 1], c = h[k + gw], d = h[k + gw + 1];
        // gleiche Diagonale wie das Netz
        return tx + tz < 1 ? a + (b - a) * tx + (c - a) * tz : d + (c - d) * (1 - tx) + (b - d) * (1 - tz);
    }
    /// <summary>Höhe für Truppen: auf der Brücke die Fahrbahn</summary>
    public float Stand(float x, float z)
    {
        if (M.River.Count > 0 && Flow.Near(x, z) && Flow.On(x, z, 0.4) is { Ford: false } c) { float dx = x - (float)c.A.X, dz = z - (float)c.A.Y, s = dx * (float)c.Ux + dz * (float)c.Uy; if (s > 0.5f && s < c.Len - 0.5f) return (float)Flow.Level(z) + DeckH + 0.05f; } return H(x, z);
    }
    public Vector3 Normal(float x, float z) => new Vector3(H(x - 0.8f, z) - H(x + 0.8f, z), 1.6f, H(x, z - 0.8f) - H(x, z + 0.8f)).Normalized();
    public Vector3 At(float x, float z) => new(x, H(x, z), z); public Vector3 At(double x, double z) => At((float)x, (float)z);

    public Vector3? Ray(Vector3 o, Vector3 d)
    {
        for (float t = 0, s = 0.5f; t < 2600; t += s) { var p = o + d * t; if (p.X > -Off && p.Z > -Off && p.X < W + Off && p.Z < D + Off && p.Y < Stand(p.X, p.Z)) { float a = t - s, b = t; for (int i = 0; i < 12; i++) { float m = (a + b) / 2; var q = o + d * m; if (q.Y < Stand(q.X, q.Z)) b = m; else a = m; } var e = o + d * b; return new Vector3(e.X, Stand(e.X, e.Z), e.Z); } s = 0.5f + t * 0.004f; }
        return null;
    }

    // ------------------------------------------------------------ Boden

    static float Hash(int a, int b) { uint q = unchecked((uint)(a * 374761393 + b * 668265263)); q = (q ^ (q >> 13)) * 1274126177; return ((q ^ (q >> 16)) & 0xffffff) / 16777216f; }
    float[] dRoad = null!; public float RoadDist(float x, float z) { int i = (int)x, j = (int)z; return i < 0 || j < 0 || i >= sw || j >= sh ? 99 : dRoad[j * sw + i]; }
    byte[] bA = null!; public bool Ploughed(float x, float z) { int i = (int)x, j = (int)z; return i >= 0 && j >= 0 && i < sw && j < sh && bA[(j * sw + i) * 4 + 1] + bA[(j * sw + i) * 4 + 2] > 110; }

    void Splat()
    {
        sw = (int)W; sh = (int)D; dRoad = new float[sw * sh]; Array.Fill(dRoad, 99); bA = new byte[sw * sh * 4]; bB = new byte[sw * sh * 4]; const int R = 12;
        foreach (var r in M.Roads) for (int s = 0; s + 1 < r.Count; s++) { Pt a = r[s], b = r[s + 1]; double vx = b.X - a.X, vy = b.Y - a.Y, l2 = Math.Max(1e-6, vx * vx + vy * vy); for (int j = Math.Max(0, (int)Math.Min(a.Y, b.Y) - R); j <= Math.Min(sh - 1, (int)Math.Max(a.Y, b.Y) + R); j++) for (int i = Math.Max(0, (int)Math.Min(a.X, b.X) - R); i <= Math.Min(sw - 1, (int)Math.Max(a.X, b.X) + R); i++) { double px = i + 0.5, py = j + 0.5, t = Math.Clamp(((px - a.X) * vx + (py - a.Y) * vy) / l2, 0, 1), dx = px - a.X - vx * t, dy = py - a.Y - vy * t; float d = (float)Math.Sqrt(dx * dx + dy * dy); if (d < dRoad[j * sw + i]) dRoad[j * sw + i] = d; } }
        bool F(int cx, int cy) => cx >= 0 && cy >= 0 && cx < M.W && cy < M.H && M.Terrain[cy * M.W + cx] == GameMap.FOREST; bool T(int cx, int cy) => cx >= 0 && cy >= 0 && cx < M.W && cy < M.H && M.Terrain[cy * M.W + cx] == GameMap.TOWN;
        float Mask(Func<int, int, bool> f, float x, float z) { float fx = x / 25 - 0.5f, fz = z / 25 - 0.5f; int i = (int)MathF.Floor(fx), j = (int)MathF.Floor(fz); float tx = fx - i, tz = fz - j; return ((f(i, j) ? 1 : 0) * (1 - tx) + (f(i + 1, j) ? 1 : 0) * tx) * (1 - tz) + ((f(i, j + 1) ? 1 : 0) * (1 - tx) + (f(i + 1, j + 1) ? 1 : 0) * tx) * tz; }
        Parallel.For(0, sh, j =>
        {
            for (int i = 0; i < sw; i++)
            {
                float x = i + 0.5f, z = j + 0.5f, rd = dRoad[j * sw + i], n = noise.GetNoise2D(x * 5 + 900, z * 5); int k = (j * sw + i) * 4;
                float road = 1 - Mathf.SmoothStep(1.9f, 3.4f, rd); road *= 1 - 0.35f * (1 - Mathf.SmoothStep(0.2f, 0.8f, rd)); float forest = Mathf.SmoothStep(0.3f, 0.7f, Mask(F, x, z) + n * 0.3f), town = Mathf.SmoothStep(0.35f, 0.8f, Mask(T, x, z) + n * 0.4f);
                // Streifenfluren: schmale Äcker quer zur Furche, dazwischen Wiesen
                float u = x * 0.94f - z * 0.35f, v = x * 0.35f + z * 0.94f; int bu = (int)MathF.Floor(u / 150 + 0.25f * MathF.Sin(v * 0.01f)); float vv = v / 21 + Hash(bu, 7) * 5; int bv = (int)MathF.Floor(vv); float edge = Math.Min(vv - bv, bv + 1 - vv) * 21; float hh = Hash(bu, bv), pl = 0, st = 0; bool open = forest < 0.25f && town < 0.3f && rd > 7 && (M.River.Count == 0 || Flow.Dist(x, z) > 62); if (open && noise.GetNoise2D(x * 0.8f + 300, z * 0.8f) > -0.16f) { if (hh < 0.27f) pl = 1; else if (hh < 0.52f) st = 1; float e = Mathf.SmoothStep(0.3f, 1.1f, edge); pl *= e; st *= e; }
                float wet = M.River.Count == 0 ? 0 : 1 - Mathf.SmoothStep(28, 40, (float)Flow.Dist(x, z) + n * 5);
                bA[k] = (byte)(road * 255); bA[k + 1] = (byte)(pl * 255); bA[k + 2] = (byte)(st * 255); bA[k + 3] = (byte)(town * (0.45f + 0.5f * n) * 255 * 0.6f + 1); bB[k] = (byte)(forest * 255); bB[k + 1] = (byte)(Mathf.Clamp(0.5f + 0.5f * noise.GetNoise2D(x * 3 + 900, z * 3), 0, 1) * 255); bB[k + 2] = (byte)(wet * 255); bB[k + 3] = 0;
            }
        });
        foreach (var o in M.Houses) Paint(bA, 3, o.X, o.Y, Math.Max(o.W, o.H) * 0.62, 0.75f, false);
        foreach (var q in M.Hq) Paint(bA, 3, q.X, q.Y, 24, 0.8f, false); foreach (var y in M.Yards) if (y.Kind == "garden") { float ca = MathF.Cos((float)y.A), sa = MathF.Sin((float)y.A); for (double lx = -y.W / 2; lx < y.W / 2; lx += 0.7) for (double lz = -y.H / 2; lz < y.H / 2; lz += 0.7) { int i = (int)(y.X + lx * ca - lz * sa), j = (int)(y.Y + lx * sa + lz * ca); if (i >= 0 && j >= 0 && i < sw && j < sh) bA[(j * sw + i) * 4 + 1] = 230; } }
        var ia = Image.CreateFromData(sw, sh, false, Image.Format.Rgba8, bA); ia.GenerateMipmaps(); splatB = Image.CreateFromData(sw, sh, false, Image.Format.Rgba8, bB); texB = ImageTexture.CreateFromImage(splatB); soil.SetShaderParameter("splat_a", ImageTexture.CreateFromImage(ia)); soil.SetShaderParameter("splat_b", texB); soil.SetShaderParameter("size", new Vector2(sw, sh));
    }
    void Paint(byte[] t, int ch, double x, double z, double r, float a, bool add) { for (int j = Math.Max(0, (int)(z - r)); j <= Math.Min(sh - 1, z + r); j++) for (int i = Math.Max(0, (int)(x - r)); i <= Math.Min(sw - 1, x + r); i++) { double d = Math.Sqrt((i + 0.5 - x) * (i + 0.5 - x) + (j + 0.5 - z) * (j + 0.5 - z)) / r; if (d >= 1) continue; int k = (j * sw + i) * 4 + ch; float v = a * (1 - Mathf.SmoothStep(0.35f, 1, (float)d)) * 255; t[k] = (byte)Math.Min(255, add ? t[k] + v : Math.Max(t[k], v)); } }
    /// <summary>Erde aufgewühlt oder verbrannt</summary>
    public void Scorch(double x, double z, double r, float a = 0.8f) { Paint(bB, 3, x, z, r, a, true); splatDirty = true; }

    void Chunks()
    {
        const int C = 40; for (int cj = 0; cj < gh - 1; cj += C) for (int ci = 0; ci < gw - 1; ci += C)
        {
            int nx = Math.Min(C, gw - 1 - ci), nz = Math.Min(C, gh - 1 - cj), q = 0; var v = new Vector3[(nx + 1) * (nz + 1)]; var nn = new Vector3[v.Length]; var idx = new int[nx * nz * 6];
            float Hc(int i, int j) => h[Math.Clamp(j, 0, gh - 1) * gw + Math.Clamp(i, 0, gw - 1)];
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { int a = ci + i, b = cj + j; v[j * (nx + 1) + i] = new Vector3(a * G - Off, Hc(a, b), b * G - Off); nn[j * (nx + 1) + i] = new Vector3(Hc(a - 1, b) - Hc(a + 1, b), 2 * G, Hc(a, b - 1) - Hc(a, b + 1)).Normalized(); }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1; idx[q++] = a; idx[q++] = b; idx[q++] = c; idx[q++] = b; idx[q++] = d; idx[q++] = c; }
            AddChild(new MeshInstance3D { Mesh = Indexed(v, nn, idx, soil) });
        }
    }
    static ArrayMesh Indexed(Vector3[] v, Vector3[] n, int[] idx, Material m, Vector2[]? uv = null) { var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = n; arr[(int)Mesh.ArrayType.Index] = idx; if (uv != null) arr[(int)Mesh.ArrayType.TexUV] = uv; var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); mesh.SurfaceSetMaterial(0, m); return mesh; }

    readonly List<(Vector3 p, float s)> farTrees = new();
    /// <summary>Umland ausserhalb der Karte, grob</summary>
    void Far()
    {
        const float S = 20, E = 900; int nx = (int)((W + 2 * E) / S) + 1, nz = (int)((D + 2 * E) / S) + 1; var v = new Vector3[nx * nz]; var n = new Vector3[v.Length]; var idx = new List<int>(); float X(int i) => i * S - E; float Z(int j) => j * S - E; bool In(float x, float z) => x > -Off + 2 && z > -Off + 2 && x < W + Off - 2 && z < D + Off - 2;
        Parallel.For(0, nz, j => { for (int i = 0; i < nx; i++) v[j * nx + i] = new Vector3(X(i), Raw(X(i), Z(j)) - (In(X(i), Z(j)) ? 12 : 0.1f), Z(j)); });
        for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { float Y(int a, int b) => v[Math.Clamp(b, 0, nz - 1) * nx + Math.Clamp(a, 0, nx - 1)].Y; n[j * nx + i] = In(X(i), Z(j)) ? Vector3.Up : new Vector3(Y(i - 1, j) - Y(i + 1, j), 2 * S, Y(i, j - 1) - Y(i, j + 1)).Normalized(); }
        for (int j = 0; j < nz - 1; j++) for (int i = 0; i < nx - 1; i++) { int a = j * nx + i, b = a + 1, c = a + nx, d = c + 1; if (In(X(i), Z(j)) && In(X(i + 1), Z(j + 1))) continue; idx.AddRange(new[] { a, b, c, b, d, c }); }
        AddChild(new MeshInstance3D { Mesh = Indexed(v, n, idx.ToArray(), soil), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        var r = new RandomNumberGenerator { Seed = 5 }; for (int i = 0; i < 9000 && farTrees.Count < 2600; i++) { float x = r.RandfRange(-700, W + 700), z = r.RandfRange(-700, D + 700); if (x > -6 && z > -6 && x < W + 6 && z < D + 6 || noise.GetNoise2D(x * 0.9f + 500, z * 0.9f) < 0.08f || M.River.Count > 0 && RiverDist(x, z) < 45) continue; farTrees.Add((new Vector3(x, Raw(x, z) - 0.2f, z), r.RandfRange(0.8f, 1.3f))); }
    }

    // ------------------------------------------------------------ Fluss und Brücken

    void River()
    {
        if (M.River.Count == 0) return; var c = new List<(Vector2 p, Vector2 n)>(); Vector2 V(Pt p) => new((float)p.X, (float)p.Y); var pts = M.River.Select(V).ToList(); pts.Insert(0, new Vector2(pts[0].X, -700)); pts.Add(new Vector2(pts[^1].X, D + 700));
        for (int i = 0; i + 1 < pts.Count; i++) { int m = Math.Max(1, (int)(pts[i].DistanceTo(pts[i + 1]) / 12)); for (int k = 0; k < m; k++) { Vector2 P(int q) => pts[Math.Clamp(q, 0, pts.Count - 1)]; float t = k / (float)m; var a = P(i).CubicInterpolate(P(i + 1), P(i - 1), P(i + 2), t); var b = P(i).CubicInterpolate(P(i + 1), P(i - 1), P(i + 2), t + 0.02f); var d = (b - a).Normalized(); c.Add((a, new Vector2(-d.Y, d.X))); } }
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var idx = new List<int>(); float len = 0; for (int i = 0; i < c.Count; i++) { if (i > 0) len += c[i].p.DistanceTo(c[i - 1].p); for (int s = 0; s <= 4; s++) { float o = (s - 2) * 16.5f; var p = c[i].p + c[i].n * o; v.Add(new Vector3(p.X, (float)Flow.Level(Mathf.Clamp(p.Y, 0, D)), p.Y)); uv.Add(new Vector2(o, len)); if (i > 0 && s > 0) { int a = v.Count - 1; idx.AddRange(new[] { a - 6, a - 5, a - 1, a - 5, a, a - 1 }); } } }
        AddChild(new MeshInstance3D { Mesh = Indexed(v.ToArray(), v.Select(_ => Vector3.Up).ToArray(), idx.ToArray(), new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water.gdshader") }, uv.ToArray()), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    public static ShaderMaterial Mat(float dustH = 0.6f, float dust = 0.5f) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/vehicle.gdshader") }; m.SetShaderParameter("dust_height", dustH); m.SetShaderParameter("dust", dust); return m; }
    void Bridges()
    {
        Color wood = new(0.17f, 0.115f, 0.07f), beam = new(0.105f, 0.07f, 0.045f), plank = new(0.22f, 0.16f, 0.10f);
        foreach (var c in Flow.Cross)
        {
            if (c.Ford) continue; var k = new MeshKit(); double L = c.Len, W2 = c.W / 2 + 0.25; var g = new Random((int)c.Mid.X);
            for (double x = 0; x < L; x += 0.27) k.Box(x, x + 0.255, -W2 - g.NextDouble() * 0.1, W2 + g.NextDouble() * 0.1, -0.08, 0.02 + g.NextDouble() * 0.012, plank.Darkened((float)g.NextDouble() * 0.35f), 0.004);
            foreach (double y in new[] { -2.8, -1.4, 0.0, 1.4, 2.8 }) k.Box(0, L, y - 0.13, y + 0.13, -0.45, -0.08, beam, 0.01);
            for (double x = 1; x < L; x += 6.5) { k.Box(x - 0.16, x + 0.16, -W2 - 0.1, W2 + 0.1, -0.75, -0.45, beam, 0.01); foreach (double y in new[] { -3.0, -1.0, 1.0, 3.0 }) k.Rod(MeshKit.P(x, y * 1.07, -4.2), MeshKit.P(x, y, -0.7), 0.15, beam, 8); k.Rod(MeshKit.P(x, -3.1, -2.3), MeshKit.P(x, 3.1, -0.8), 0.07, beam, 6); }
            foreach (int s in new[] { -1, 1 }) { for (double x = 0.2; x < L; x += 2.6) { k.Box(x - 0.07, x + 0.07, s * W2 - 0.07, s * W2 + 0.07, -0.2, 1.05, wood, 0.01); } k.Box(0, L, s * W2 - 0.06, s * W2 + 0.06, 1.0, 1.1, wood, 0.01); k.Box(0, L, s * W2 - 0.03, s * W2 + 0.03, 0.5, 0.6, wood, 0.01); k.Box(0, L, s * (W2 - 0.3) - 0.09, s * (W2 - 0.3) + 0.09, 0.02, 0.18, beam, 0.01); }
            float a = MathF.Atan2((float)c.Uy, (float)c.Ux), ya = (float)Flow.Level(c.A.Y) + DeckH, yb = (float)Flow.Level(c.B.Y) + DeckH; var d = new Vector3((float)c.B.X, yb, (float)c.B.Y) - new Vector3((float)c.A.X, ya, (float)c.A.Y); var f = d.Normalized(); var r = f.Cross(Vector3.Up).Normalized(); AddChild(new MeshInstance3D { Mesh = k.Build(Mat(0.05f, 0.4f)), Transform = new Transform3D(f, r.Cross(f), r, new Vector3((float)c.A.X, ya + 0.02f, (float)c.A.Y)) });
        }
    }

    // ------------------------------------------------------------ Pflanzen

    static ShaderMaterial Plant(float wind, float f0 = 1e5f, float f1 = 1.1e5f) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/plant.gdshader") }; m.SetShaderParameter("wind", wind); m.SetShaderParameter("fade_from", f0); m.SetShaderParameter("fade_to", f1); return m; }
    static Vector3 Rn(RandomNumberGenerator g) => new(g.Randfn(), g.Randfn(), g.Randfn());
    static void Leaf(MeshKit k, RandomNumberGenerator g, Vector3 q, Vector3 outw, float size, Color c) { var d = Rn(g).Normalized() * size; var s = d.Cross(Rn(g)).Normalized() * size * 0.8f; k.N0 = outw + Vector3.Up * 0.5f + d / size * 0.18f; k.Quad(q - s, q - d, q + s, q + d, outw, c); k.N0 = null; }
    static Mesh Pine(int seed, bool low)
    {
        var g = new RandomNumberGenerator { Seed = (ulong)seed }; var k = new MeshKit(); var bark = new Color(0.17f, 0.105f, 0.065f); float H = g.RandfRange(13, 17); k.Rod(Vector3.Down * 0.6f, Vector3.Up * H * 0.5f, 0.2, bark.Darkened(0.2f), low ? 5 : 9, 0.14); k.Rod(Vector3.Up * H * 0.5f, Vector3.Up * H, 0.14, new Color(0.27f, 0.13f, 0.06f), low ? 5 : 8, 0.04);
        for (int i = 0; i < 26; i++)
        {
            float y = H * g.RandfRange(0.55f, 1.0f), rr = (H * 1.04f - y) * 0.5f + 0.5f, a = g.Randf() * Mathf.Tau; var p = new Vector3(MathF.Cos(a) * rr, y + g.RandfRange(-0.2f, 0.3f), MathF.Sin(a) * rr); k.Tag = Vector2.Zero; if (!low) k.Rod(new Vector3(0, y - 0.5f, 0), p, 0.05, bark, 4, 0.02);
            for (int j = 0; j < (low ? 9 : 34); j++) { k.Tag = new Vector2(0, 0.35f); var q = p + new Vector3(g.Randfn(0, 0.6f), g.Randfn(0, 0.2f), g.Randfn(0, 0.6f)); var d = new Vector3(g.Randfn(), g.Randfn() * 0.6f + 0.25f, g.Randfn()).Normalized(); var s = d.Cross(Rn(g)).Normalized() * (low ? 0.34f : 0.10f); float L = g.RandfRange(0.35f, 0.62f) * (low ? 1.6f : 1); var c = new Color(0.045f, 0.085f, 0.035f).Lerp(new Color(0.10f, 0.15f, 0.055f), g.Randf()); k.N0 = Vector3.Up * 0.9f + (q - new Vector3(0, y, 0)).Normalized() + d * 0.3f; k.Quad(q - s, q + s, q + s * 0.3f + d * L, q - s * 0.3f + d * L, Vector3.Up, c); k.N0 = null; }
        }
        return k.Build(Plant(0.12f));
    }
    /// <summary>Laubbaum: kind 0 Birke, 1 Linde/Eiche, 2 Obstbaum</summary>
    static Mesh Broad(int seed, int kind, bool low)
    {
        var g = new RandomNumberGenerator { Seed = (ulong)seed }; var k = new MeshKit(); var bark = kind == 0 ? new Color(0.62f, 0.6f, 0.55f) : new Color(0.13f, 0.095f, 0.07f); float H = kind == 0 ? g.RandfRange(9, 12) : kind == 1 ? g.RandfRange(9, 11) : 3.6f, tr = kind == 0 ? 0.13f : kind == 1 ? 0.27f : 0.1f, wide = kind == 0 ? 2.0f : kind == 1 ? 4.0f : 1.6f, from = kind == 0 ? 0.32f : 0.33f; int sg = low ? 5 : 9;
        k.Rod(Vector3.Down * 0.6f, Vector3.Up * H * (kind == 0 ? 1 : 0.6f), tr, bark, sg, kind == 0 ? 0.03 : tr * 0.6); int nt = kind == 2 ? 14 : 36; var tuft = new Vector3[nt];
        for (int i = 0; i < nt; i++) { float y = g.RandfRange(from, 1), rr = wide * MathF.Sin(MathF.Min(1, (y - from + 0.12f) / (1.14f - from)) * Mathf.Pi * (kind == 0 ? 0.86f : 0.8f)) * g.RandfRange(0.45f, 1.1f), a = g.Randf() * Mathf.Tau; tuft[i] = new Vector3(MathF.Cos(a) * rr, y * H, MathF.Sin(a) * rr); if (!low) k.Rod(new Vector3(0, Math.Min(y * H - 0.5f, H * 0.55f + y * H * 0.2f), 0), tuft[i], kind == 1 ? 0.06 : 0.03, bark.Darkened(0.45f), 4, 0.01); }
        int leaves = low ? nt * 16 : nt * (kind == 2 ? 60 : 95); float sp = kind == 1 ? 0.62f : kind == 0 ? 0.42f : 0.36f, size = (kind == 1 ? 0.105f : 0.075f) * (low ? 2.9f : 1); Color c0 = kind == 0 ? new(0.12f, 0.165f, 0.045f) : new(0.065f, 0.105f, 0.03f), c1 = kind == 0 ? new(0.29f, 0.25f, 0.06f) : new(0.17f, 0.185f, 0.055f);
        for (int i = 0; i < leaves; i++) { var q = tuft[i % nt] + new Vector3(g.Randfn(0, sp), g.Randfn(0, sp * 0.8f), g.Randfn(0, sp)); k.Tag = new Vector2(0, 0.6f); Leaf(k, g, q, (q - new Vector3(0, H * 0.6f, 0)).Normalized(), size, c0.Lerp(c1, g.Randf() * g.Randf())); }
        return k.Build(Plant(0.16f));
    }
    static Mesh Bush(int seed, Vector3 r, int n, bool low, Color c0, Color c1) { var g = new RandomNumberGenerator { Seed = (ulong)seed }; var k = new MeshKit(); if (low) n /= 6; for (int i = 0; i < n; i++) { var q = new Vector3(g.Randfn(), MathF.Abs(g.Randfn()) * 0.95f, g.Randfn()).Normalized() * r * g.RandfRange(0.62f, 1.04f); k.Tag = new Vector2(0, 0.25f); Leaf(k, g, q, (q / r).Normalized(), low ? 0.22f : 0.085f, c0.Lerp(c1, g.Randf())); } return k.Build(Plant(0.08f)); }

    class Kind { public Mesh Hi = null!, Lo = null!; public List<(Vector3 p, float yaw, float s, int tree)> List = new(); }
    readonly Dictionary<int, (MultiMesh hi, MultiMesh lo, int i, Mesh mesh, Transform3D t)> treeAt = new(); readonly Dictionary<int, List<int>> treeGrid = new(); readonly HashSet<int> felled = new(); readonly List<Sim.Tree> vt = new();
    void Trees()
    {
        var r = new RandomNumberGenerator { Seed = 77 }; Kind K(Func<bool, Mesh> f) => new() { Hi = f(false), Lo = f(true) }; Color b0 = new(0.07f, 0.11f, 0.035f), b1 = new(0.17f, 0.19f, 0.06f);
        var pines = new[] { K(l => Pine(1, l)), K(l => Pine(2, l)), K(l => Pine(3, l)) }; var leafy = new[] { K(l => Broad(4, 0, l)), K(l => Broad(5, 1, l)), K(l => Broad(6, 1, l)), K(l => Broad(7, 0, l)) }; var fruit = K(l => Broad(8, 2, l)); var bush = new[] { K(l => Bush(9, new(1.1f, 1.2f, 1.1f), 700, l, b0, b1)), K(l => Bush(10, new(0.8f, 0.7f, 0.8f), 420, l, b0, b1)) };
        // der Wald der Simulation ist licht; fürs Bild kommen Bäume dazu
        vt.AddRange(M.Trees); for (int cy = 0; cy < M.H; cy++) for (int cx = 0; cx < M.W; cx++) if (M.Terrain[cy * M.W + cx] == GameMap.FOREST) for (int i = 0; i < 6; i++) { float x = (cx + r.Randf()) * 25, z = (cy + r.Randf()) * 25; if (RoadDist(x, z) > 6) vt.Add(new Sim.Tree { X = x, Y = z, R = r.RandfRange(3, 6.5f), Conifer = r.Randf() < 0.6f }); }
        for (int i = 0; i < vt.Count; i++)
        {
            var t = vt[i]; bool wood = M.TerrainAt(t.X, t.Y) == GameMap.FOREST; var k = !wood ? fruit : t.Conifer ? pines[i % 3] : leafy[i % 4]; float s = !wood ? (float)t.R / 2.4f : 0.72f + (float)t.R * 0.055f; k.List.Add((At(t.X, t.Y), r.Randf() * Mathf.Tau, s, i)); int key = ((int)t.X >> 3) * 4096 + ((int)t.Y >> 3); if (!treeGrid.TryGetValue(key, out var l)) treeGrid[key] = l = new(); l.Add(i);
        }
        for (int cy = 0; cy < M.H; cy++) for (int cx = 0; cx < M.W; cx++) { int t = M.Terrain[cy * M.W + cx], n = t == GameMap.FOREST ? 5 : t == GameMap.OPEN && r.Randf() < 0.05f ? 2 : 0; for (int i = 0; i < n; i++) { float x = (cx + r.Randf()) * 25, z = (cy + r.Randf()) * 25; if (RoadDist(x, z) < 6 || Ploughed(x, z)) continue; bush[i % 2].List.Add((At(x, z), r.Randf() * 6.28f, r.RandfRange(0.6f, 1.15f), -1)); } }
        if (M.River.Count > 0) for (int i = 0; i < 500; i++) { float z = r.Randf() * D, x = (float)M.River.OrderBy(p => Math.Abs(p.Y - z)).First().X + (r.Randf() < 0.5f ? -1 : 1) * r.RandfRange(30, 44); if (Flow.Dist(x, z) < 31 || RoadDist(x, z) < 8 || x < 0 || x > W) continue; bush[i % 2].List.Add((At(x, z), r.Randf() * 6.28f, r.RandfRange(0.5f, 1.2f), -1)); }
        foreach (var k in pines.Concat(leafy).Concat(bush).Append(fruit)) Tiles(k, 60, 105);
        var far = new Kind { Hi = pines[0].Lo, Lo = pines[0].Lo }; int fi = 0; foreach (var (p, s) in farTrees) (fi++ % 3 == 0 ? leafy[1] : pines[fi % 3]).List.Add((p, s * 5, s, -1)); foreach (var k in pines.Append(leafy[1])) { k.List.RemoveAll(q => q.p.X > 0 && q.p.Z > 0 && q.p.X < W && q.p.Z < D); k.Hi = k.Lo; Tiles(k, 300, 0); }
    }
    void Tiles(Kind k, float cell, float lod)
    {
        foreach (var gr in k.List.GroupBy(q => ((int)MathF.Floor(q.p.X / cell), (int)MathF.Floor(q.p.Z / cell))))
        {
            var l = gr.ToList(); var c = l.Aggregate(Vector3.Zero, (a, q) => a + q.p) / l.Count; var t = l.Select(q => new Transform3D(new Basis(Vector3.Up, q.yaw).Scaled(Vector3.One * q.s), q.p - c)).ToArray(); MultiMesh hi = null!, lo = null!;
            foreach (bool low in lod > 0 ? new[] { false, true } : new[] { true }) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = low ? k.Lo : k.Hi, InstanceCount = l.Count }; for (int i = 0; i < t.Length; i++) mm.SetInstanceTransform(i, t[i]); if (low) lo = mm; else hi = mm; AddChild(new MultiMeshInstance3D { Multimesh = mm, Position = c, VisibilityRangeBegin = low && lod > 0 ? lod : 0, VisibilityRangeEnd = low ? 0 : lod, CastShadow = lod > 0 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off }); }
            if (lod > 0) for (int i = 0; i < l.Count; i++) if (l[i].tree >= 0) treeAt[l[i].tree] = (hi, lo, i, k.Hi, new Transform3D(t[i].Basis, l[i].p));
        }
    }
    readonly List<(MeshInstance3D n, Vector3 axis, float a, float v)> falling = new();
    /// <summary>Druckwelle wirft Bäume vom Einschlag weg um</summary>
    public void Blow(float x, float z, float rad) { for (int k = 0; k < 8; k++) { float a = Mathf.Tau * k / 8; Fell(x + MathF.Cos(a) * rad * 0.5f, z + MathF.Sin(a) * rad * 0.5f, a, rad * 0.5f, rad * 0.32f, null); } }
    /// <summary>Panzer drückt Bäume um, die er mit dem Rumpf berührt</summary>
    public void Fell(float x, float z, float heading, float half, float wide, Action<Vector3>? onFell)
    {
        for (int i = (int)(x - 5) >> 3; i <= (int)(x + 5) >> 3; i++) for (int j = (int)(z - 5) >> 3; j <= (int)(z + 5) >> 3; j++) if (treeGrid.TryGetValue(i * 4096 + j, out var l)) foreach (int t in l)
        {
            if (felled.Contains(t)) continue; float dx = (float)vt[t].X - x, dz = (float)vt[t].Y - z, c = MathF.Cos(heading), s = MathF.Sin(heading), a = dx * c + dz * s, q = -dx * s + dz * c; if (Math.Abs(a) > half || Math.Abs(q) > wide) continue; felled.Add(t); if (!treeAt.TryGetValue(t, out var e)) continue; var none = new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), Vector3.Down * 50); e.hi.SetInstanceTransform(e.i, none); e.lo.SetInstanceTransform(e.i, none);
            var n = new MeshInstance3D { Mesh = e.mesh, Transform = e.t }; AddChild(n); var dir = new Vector3(c * Math.Sign(a) + dx * 0.2f, 0, s * Math.Sign(a) + dz * 0.2f).Normalized(); falling.Add((n, Vector3.Up.Cross(dir).Normalized(), 0, 0.25f)); onFell?.Invoke(e.t.Origin);
        }
    }

    MultiMeshInstance3D walls = new(); Mesh wallMesh = null!; MultiMeshInstance3D fences = new(), planks = new(); int fenceRev = -1; Mesh fenceMesh = null!;
    void Barriers()
    {
        Color wood = new(0.20f, 0.15f, 0.10f), stone = new(0.23f, 0.22f, 0.20f); var r = new RandomNumberGenerator { Seed = 3 }; var k = new MeshKit();
        k.Box(-0.06, 0.06, -0.06, 0.06, -0.4, 1.2, wood.Darkened(0.2f), 0.01); foreach (double q in new[] { 0.35, 0.9 }) k.Box(-0.05, 2.55, 0.05, 0.09, q, q + 0.08, wood, 0.006); for (double x = 0.05; x < 2.45; x += 0.165) { double t = 1.12 + 0.05 * Math.Sin(x * 40); k.Extrude(new Vector2[] { new((float)x, 0.05f), new((float)x + 0.1f, 0.05f), new((float)x + 0.1f, (float)t), new((float)x + 0.05f, (float)t + 0.07f), new((float)x, (float)t) }, -0.012, 0.012, wood.Lightened((float)Math.Sin(x * 91) * 0.06f + 0.05f), 0.004); }
        fenceMesh = k.Build(Mat(0.25f, 0.5f)); AddChild(fences); AddChild(planks);
        var w = new MeshKit(); var g = new Random(4); for (int row = 0; row < 5; row++) for (double x = row % 2 * -0.2; x < 2; x += 0.42) w.Box(x + 0.01, x + 0.41, -0.22 + g.NextDouble() * 0.04, 0.22 - g.NextDouble() * 0.04, -0.25 + row * 0.27, -0.25 + row * 0.27 + 0.262, stone.Darkened((float)g.NextDouble() * 0.35f), 0.03); w.Box(-0.05, 2.05, -0.27, 0.27, 1.1, 1.2, stone.Lightened(0.05f), 0.03);
        wallMesh = w.Build(Mat(0.4f, 0.4f)); AddChild(walls); var hedge = new Kind { Hi = Bush(21, new(0.95f, 1.45f, 0.75f), 620, false, new(0.05f, 0.085f, 0.03f), new(0.13f, 0.155f, 0.05f)), Lo = Bush(21, new(0.95f, 1.45f, 0.75f), 620, true, new(0.05f, 0.085f, 0.03f), new(0.13f, 0.155f, 0.05f)) };
        foreach (var b in M.Barriers) { if (b.Kind == "hedge") { double L = M_.Hyp(b.X1 - b.X0, b.Y1 - b.Y0); float a = MathF.Atan2((float)(b.Y1 - b.Y0), (float)(b.X1 - b.X0)); for (double d = 0.5; d < L; d += 1.15) { double f = d / L; hedge.List.Add((At(b.X0 + (b.X1 - b.X0) * f, b.Y0 + (b.Y1 - b.Y0) * f) + Vector3.Down * 0.1f, -a + (r.Randf() < 0.5f ? 0 : Mathf.Pi) + r.Randfn(0, 0.15f), r.RandfRange(0.82f, 1.15f), -1)); } } }
        Tiles(hedge, 60, 110);
    }
    static class M_ { public static double Hyp(double a, double b) => Math.Sqrt(a * a + b * b); }
    static MultiMesh MM(Mesh m, List<Transform3D> t) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = m, InstanceCount = t.Count }; for (int i = 0; i < t.Count; i++) mm.SetInstanceTransform(i, t[i]); return mm; }
    IEnumerable<Transform3D> Along(Barrier b, double seg) { double L = M_.Hyp(b.X1 - b.X0, b.Y1 - b.Y0); int n = Math.Max(1, (int)Math.Round(L / seg)); for (int i = 0; i < n; i++) { var p = At(b.X0 + (b.X1 - b.X0) * i / n, b.Y0 + (b.Y1 - b.Y0) * i / n); var q = At(b.X0 + (b.X1 - b.X0) * (i + 1) / n, b.Y0 + (b.Y1 - b.Y0) * (i + 1) / n); var f = (q - p) / (float)seg; var z = f.Cross(Vector3.Up).Normalized(); yield return new Transform3D(f, Vector3.Up, z, p); } }
    void Fences()
    {
        if (fenceRev == M.BarrierRev) return; fenceRev = M.BarrierRev; walls.Multimesh = MM(wallMesh, M.Barriers.Where(b => b.Kind == "wall").SelectMany(b => Along(b, 2)).ToList()); fences.Multimesh = MM(fenceMesh, M.Barriers.Where(b => b.Kind == "fence").SelectMany(b => Along(b, 2.5)).ToList());
        planks.Multimesh = MM(fenceMesh, M.Flattened.SelectMany(f => Along(new Barrier { X0 = f.X0, Y0 = f.Y0, X1 = f.X1, Y1 = f.Y1 }, 2.5).Select(t => { var fw = t.Basis.X; var up = new Vector3(MathF.Cos((float)f.A), 0, MathF.Sin((float)f.A)); up = (up - fw * up.Dot(fw) / fw.LengthSquared()).Normalized(); return new Transform3D(fw, up, fw.Normalized().Cross(up), t.Origin + Vector3.Up * 0.1f); })).ToList());
    }

    // ------------------------------------------------------------ Gras rund um die Kamera

    const float GT = 20; const int GN = 2400; Mesh grass = null!; readonly Dictionary<(int, int), MultiMeshInstance3D> tiles = new(); readonly Stack<MultiMeshInstance3D> freeTiles = new(); public bool GrassOn = true; readonly float[] gbuf = new float[GN * 12];
    void GrassMesh()
    {
        var rng = new RandomNumberGenerator { Seed = 1939 }; var k = new MeshKit { N0 = Vector3.Up };
        for (int i = 0; i < 12; i++) { float a = rng.Randf() * Mathf.Tau, hh = rng.RandfRange(0.12f, 0.36f), w = 0.008f, r = 0.2f, le = rng.RandfRange(0.04f, 0.13f); var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var s = new Vector3(-d.Z, 0, d.X) * w; var o = new Vector3(rng.RandfRange(-r, r), -0.02f, rng.RandfRange(-r, r)); var c0 = new Color(0.085f, 0.105f, 0.030f); var c1 = new Color(0.20f, 0.20f, 0.072f); var m = o + d * le * 0.4f + Vector3.Up * hh * 0.6f; k.Tag = new Vector2(0, 0.35f); k.Quad(o - s, o + s, m + s * 0.7f, m - s * 0.7f, Vector3.Up + d, c0); k.Tag = new Vector2(0, 0.9f); k.Tri(m - s * 0.7f, m + s * 0.7f, o + d * le + Vector3.Up * hh, Vector3.Up + d, c1); }
        grass = k.Build(Plant(0.05f, 45, 72));
    }
    public void Update(Vector3 cam, float dt, int budget = 2)
    {
        if (splatDirty) { splatDirty = false; splatB = Image.CreateFromData(sw, sh, false, Image.Format.Rgba8, bB); texB.Update(splatB); } Fences();
        for (int i = falling.Count - 1; i >= 0; i--) { var (n, ax, a, v) = falling[i]; v += MathF.Sin(a + 0.06f) * 1.6f * dt; float na = Math.Min(1.46f, a + v * dt); n.Rotate(ax, na - a); if (na >= 1.46f) falling.RemoveAt(i); else falling[i] = (n, ax, na, v); }
        const float R = 74; if (!GrassOn || cam.Y - H(cam.X, cam.Z) > R) { foreach (var t in tiles.Values) t.Visible = false; return; }
        foreach (var (key, t) in tiles.ToList()) { float dx = (key.Item1 + 0.5f) * GT - cam.X, dz = (key.Item2 + 0.5f) * GT - cam.Z; t.Visible = true; if (dx * dx + dz * dz > (R + 30) * (R + 30)) { t.Visible = false; freeTiles.Push(t); tiles.Remove(key); } }
        var want = new List<(float d, int i, int j)>(); for (int i = (int)MathF.Floor((cam.X - R) / GT); i <= (cam.X + R) / GT; i++) for (int j = (int)MathF.Floor((cam.Z - R) / GT); j <= (cam.Z + R) / GT; j++) { float dx = (i + 0.5f) * GT - cam.X, dz = (j + 0.5f) * GT - cam.Z, d = dx * dx + dz * dz; if (d < (R + 10) * (R + 10) && !tiles.ContainsKey((i, j))) want.Add((d, i, j)); } want.Sort();
        foreach (var (_, i, j) in want.Take(budget)) Tile(i, j);
    }
    void Tile(int ti, int tj)
    {
        MultiMeshInstance3D n; if (freeTiles.Count > 0) n = freeTiles.Pop(); else { n = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = grass, InstanceCount = GN }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(n); }
        uint s = (uint)(ti * 73856093 ^ tj * 19349663) | 1; float Rnd() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xffffff) / 16777216f; } int c = 0; float ox = ti * GT, oz = tj * GT;
        for (int i = 0; i < GN; i++)
        {
            float x = Rnd() * GT, z = Rnd() * GT, wx = ox + x, wz = oz + z, a = Rnd() * 6.28f, q = Rnd(), sc = 0.7f + 0.6f * Rnd(); if (wx < 0 || wz < 0 || wx >= W || wz >= D) { if (q > 0.7f) continue; } else { int p = ((int)wz * sw + (int)wx) * 4; float bare = Math.Max(bA[p] / 255f, Math.Max(bA[p + 1] / 255f * 1.2f, Math.Max(bA[p + 3] / 200f, bB[p + 3] / 200f))); if (q < bare || bB[p + 2] > 120) continue; if (bA[p + 2] > 120) sc *= 0.55f; if (bB[p] > 120) { if (q < 0.5f) continue; sc *= 0.8f; } } sc *= 0.7f + 0.7f * (0.5f + noise.GetNoise2D(wx * 4, wz * 4));
            float cs = MathF.Cos(a) * sc, sn = MathF.Sin(a) * sc; int b = c++ * 12; gbuf[b] = cs; gbuf[b + 1] = 0; gbuf[b + 2] = sn; gbuf[b + 3] = x; gbuf[b + 4] = 0; gbuf[b + 5] = sc; gbuf[b + 6] = 0; gbuf[b + 7] = H(wx, wz); gbuf[b + 8] = -sn; gbuf[b + 9] = 0; gbuf[b + 10] = cs; gbuf[b + 11] = z;
        }
        n.Multimesh.Buffer = gbuf; n.Multimesh.VisibleInstanceCount = c; n.Position = new Vector3(ox, 0, oz); n.Visible = c > 0; tiles[(ti, tj)] = n;
    }
}
