using Godot;
using System;

namespace NationenUndKrieg;

/// <summary>Gelände 400 × 400 m: Hügel, Feldweg, Acker, Wald, Gras, Bauernhaus.</summary>
public partial class Terrain : Node3D
{
    public const float Size = 400;
    readonly FastNoiseLite noise = new() { Seed = 1939, Frequency = 0.006f, FractalOctaves = 3 };
    readonly RandomNumberGenerator rng = new() { Seed = 1939 };
    public static readonly Vector3 House = new(-34, 0, -30);

    public static float RoadZ(float x) => 14 * MathF.Sin(x * 0.022f) + 6 * MathF.Sin(x * 0.05f + 1);
    static float RoadDist(float x, float z) => MathF.Abs(z - RoadZ(x)) / MathF.Sqrt(1 + MathF.Pow(14 * 0.022f * MathF.Cos(x * 0.022f) + 0.3f * MathF.Cos(x * 0.05f + 1), 2));

    public float H(float x, float z)
    {
        float r = Mathf.SmoothStep(3f, 16f, RoadDist(x, z));
        float a = noise.GetNoise2D(x, z) * 9f, b = noise.GetNoise2D(x, RoadZ(x)) * 9f;
        float h = Mathf.Lerp(b, a, r), d = new Vector2(x - House.X, z - House.Z).Length();
        return Mathf.Lerp(noise.GetNoise2D(House.X, House.Z) * 9f, h, Mathf.SmoothStep(10, 24, d));
    }

    public Vector3 Normal(float x, float z) => new Vector3(H(x - 0.6f, z) - H(x + 0.6f, z), 1.2f, H(x, z - 0.6f) - H(x, z + 0.6f)).Normalized();
    public Vector3 At(float x, float z) => new(x, H(x, z), z);
    public static bool Field(float x, float z) => x > 25 && x < 130 && z > 32 && z < 110;
    public static bool Wood(float x, float z) => (new Vector2(x + 95, (z + 85) * 1.2f).Length() < 62) || (new Vector2(x - 120, z + 90).Length() < 42);

    /// <summary>Schnittpunkt eines Sehstrahls mit dem Gelände</summary>
    public Vector3? Ray(Vector3 o, Vector3 d)
    {
        for (float t = 0, s = 0.5f; t < 900; t += s) { var p = o + d * t; if (Math.Abs(p.X) < Size / 2 && Math.Abs(p.Z) < Size / 2 && p.Y < H(p.X, p.Z)) { float a = t - s, b = t; for (int i = 0; i < 12; i++) { float m = (a + b) / 2; var q = o + d * m; if (q.Y < H(q.X, q.Z)) b = m; else a = m; } var e = o + d * b; return At(e.X, e.Z); } s = 0.5f + t * 0.004f; }
        return null;
    }

    public override void _Ready()
    {
        const int N = 1024; var img = Image.CreateEmpty(N, N, false, Image.Format.Rgb8);
        for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
        {
            float x = (i + 0.5f) / N * Size - Size / 2, z = (j + 0.5f) / N * Size - Size / 2, rd = RoadDist(x, z);
            float road = 1 - Mathf.SmoothStep(1.6f, 3.2f, rd); road *= 1 - 0.35f * (1 - Mathf.SmoothStep(0.2f, 0.7f, rd));
            float yard = 1 - Mathf.SmoothStep(6f, 11f, new Vector2(x - House.X, z - House.Z).Length());
            img.SetPixel(i, j, new Color(Math.Max(road, yard * 0.75f), Field(x, z) ? 1 : 0, 0.5f + 0.5f * noise.GetNoise2D(x * 3 + 900, z * 3)));
        }
        img.GenerateMipmaps();
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/terrain.gdshader") }; mat.SetShaderParameter("splat", ImageTexture.CreateFromImage(img)); mat.SetShaderParameter("size", Size);
        const int M = 260; var v = new Vector3[(M + 1) * (M + 1)]; var n = new Vector3[v.Length]; var idx = new int[M * M * 6]; int q = 0;
        for (int j = 0; j <= M; j++) for (int i = 0; i <= M; i++) { float x = (i / (float)M - 0.5f) * Size, z = (j / (float)M - 0.5f) * Size; v[j * (M + 1) + i] = At(x, z); n[j * (M + 1) + i] = Normal(x, z); }
        for (int j = 0; j < M; j++) for (int i = 0; i < M; i++) { int a = j * (M + 1) + i, b = a + 1, c = a + M + 1, d = c + 1; idx[q++] = a; idx[q++] = b; idx[q++] = c; idx[q++] = b; idx[q++] = d; idx[q++] = c; }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = n; arr[(int)Mesh.ArrayType.Index] = idx;
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); mesh.SurfaceSetMaterial(0, mat); AddChild(new MeshInstance3D { Mesh = mesh });
        var far = new System.Collections.Generic.List<Vector3>(); const int F = 80; const float FS = 1800; float FH(float x, float z) { float e = Math.Max(Math.Abs(x), Math.Abs(z)); return noise.GetNoise2D(x, z) * 9f * (1 + Math.Max(0, e - 200) / 500f) - (e < 185 ? 6 : 0.15f); }
        for (int j = 0; j < F; j++) for (int i = 0; i < F; i++) { Vector3 G(int a, int b) { float x = (a / (float)F - 0.5f) * FS, z = (b / (float)F - 0.5f) * FS; return new Vector3(x, FH(x, z), z); } Vector3 a = G(i, j), b = G(i + 1, j), c = G(i, j + 1), d = G(i + 1, j + 1); far.AddRange(new[] { a, b, c, b, d, c }); }
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); st.SetSmoothGroup(0); foreach (var p in far) st.AddVertex(p); st.GenerateNormals(); st.SetMaterial(mat); AddChild(new MeshInstance3D { Mesh = st.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); FarH = FH;
        Grass(); Trees(); Farm();
    }

    readonly System.Collections.Generic.Dictionary<(int, int), System.Collections.Generic.List<Vector2>> trunks = new();
    /// <summary>Baumstämme im Umkreis (Raster 8 m)</summary>
    public System.Collections.Generic.IEnumerable<Vector2> TreesNear(Vector2 p, float r)
    {
        for (int i = (int)MathF.Floor((p.X - r) / 8); i <= (int)MathF.Floor((p.X + r) / 8); i++) for (int j = (int)MathF.Floor((p.Y - r) / 8); j <= (int)MathF.Floor((p.Y + r) / 8); j++)
            if (trunks.TryGetValue((i, j), out var l)) foreach (var t in l) if (t.DistanceSquaredTo(p) < r * r) yield return t;
    }
    Func<float, float, float> FarH = (_, _) => 0;
    static ShaderMaterial Plant(float wind, float f0, float f1) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/plant.gdshader") }; m.SetShaderParameter("wind", wind); m.SetShaderParameter("fade_from", f0); m.SetShaderParameter("fade_to", f1); return m; }

    public readonly System.Collections.Generic.List<Node3D> GrassNodes = new();
    void Scatter(Mesh mesh, System.Collections.Generic.List<Transform3D> t, bool shadow, float range = 0)
    {
        float cell = range > 0 ? 25 : 120;
        // in Kacheln, damit nicht sichtbare Teile wegfallen
        var cells = new System.Collections.Generic.Dictionary<(int, int), System.Collections.Generic.List<Transform3D>>();
        foreach (var x in t) { var k = ((int)MathF.Floor(x.Origin.X / cell), (int)MathF.Floor(x.Origin.Z / cell)); if (!cells.TryGetValue(k, out var l)) cells[k] = l = new(); l.Add(x); }
        foreach (var l in cells.Values)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = l.Count };
            for (int i = 0; i < l.Count; i++) mm.SetInstanceTransform(i, l[i]);
            var node = new MultiMeshInstance3D { Multimesh = mm, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = range }; AddChild(node); if (range > 0) GrassNodes.Add(node);
        }
    }

    void Grass()
    {
        var k = new MeshKit();
        k.N0 = Vector3.Up; for (int i = 0; i < 11; i++)
        {
            float a = rng.Randf() * Mathf.Tau, h = rng.RandfRange(0.12f, 0.34f), w = 0.0075f, r = 0.17f, le = rng.RandfRange(0.04f, 0.13f); var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var s = new Vector3(-d.Z, 0, d.X) * w; var o = new Vector3(rng.RandfRange(-r, r), -0.02f, rng.RandfRange(-r, r));
            var c0 = new Color(0.085f, 0.105f, 0.030f); var c1 = new Color(0.20f, 0.20f, 0.072f); var m = o + d * le * 0.4f + Vector3.Up * h * 0.6f;
            k.Tag = new Vector2(0, 0.35f); k.Quad(o - s, o + s, m + s * 0.7f, m - s * 0.7f, Vector3.Up + d, c0); k.Tag = new Vector2(0, 0.9f); k.Tri(m - s * 0.7f, m + s * 0.7f, o + d * le + Vector3.Up * h, Vector3.Up + d, c1);
        }
        var mesh = k.Build(Plant(0.05f, 50, 80)); var t = new System.Collections.Generic.List<Transform3D>();
        for (int i = 0; i < 190000; i++)
        {
            float x = rng.RandfRange(-110, 110), z = rng.RandfRange(-110, 110); if (RoadDist(x, z) < 2.6f + rng.Randf() * 1.4f || Field(x, z) || new Vector2(x - House.X, z - House.Z).Length() < 9 + rng.Randf() * 4) continue;
            float s = rng.RandfRange(0.7f, 1.35f) * (0.75f + 0.6f * (0.5f + noise.GetNoise2D(x * 4, z * 4))); t.Add(new Transform3D(new Basis(Vector3.Up, rng.Randf() * Mathf.Tau).Scaled(new Vector3(s, s, s)), At(x, z)));
        }
        Scatter(mesh, t, false, 115);
    }

    void Trees()
    {
        var bark = new Color(0.17f, 0.105f, 0.065f); var birch = new Color(0.62f, 0.6f, 0.55f);
        Mesh Pine(int seed)
        {
            var g = new RandomNumberGenerator { Seed = (ulong)seed }; var k = new MeshKit(); float H = g.RandfRange(13, 17); k.Rod(Vector3.Down * 0.4f, Vector3.Up * H, 0.2, bark, 8, 0.05);
            // Kiefer: kahler Stamm, büschelige Krone aus Nadelbüscheln
            for (int i = 0; i < 26; i++) { float y = H * g.RandfRange(0.55f, 1.0f), rr = (H * 1.04f - y) * 0.5f + 0.5f, a = g.Randf() * Mathf.Tau; var p = new Vector3(MathF.Cos(a) * rr, y + g.RandfRange(-0.2f, 0.3f), MathF.Sin(a) * rr); k.Tag = Vector2.Zero; k.Rod(new Vector3(0, y - 0.5f, 0), p, 0.05, bark, 4, 0.02);
                for (int j = 0; j < 26; j++) { k.Tag = new Vector2(0, 0.35f); var q = p + new Vector3(g.Randfn(0, 0.6f), g.Randfn(0, 0.22f), g.Randfn(0, 0.6f)); var d = new Vector3(g.Randfn(), g.Randfn() * 0.6f + 0.25f, g.Randfn()).Normalized(); var s = d.Cross(new Vector3(g.Randfn(), g.Randfn(), g.Randfn())).Normalized() * 0.13f; float L = g.RandfRange(0.35f, 0.65f); var c = new Color(0.045f, 0.085f, 0.035f).Lerp(new Color(0.10f, 0.15f, 0.055f), g.Randf()); k.N0 = Vector3.Up * 0.9f + (q - new Vector3(0, y, 0)).Normalized() + d * 0.3f; k.Quad(q - s, q + s, q + s * 0.3f + d * L, q - s * 0.3f + d * L, Vector3.Up, c); k.N0 = null; } }
            return k.Build(Plant(0.12f, 800, 1000));
        }
        Mesh Birch(int seed)
        {
            var g = new RandomNumberGenerator { Seed = (ulong)seed }; var k = new MeshKit(); float H = g.RandfRange(8, 11); k.Rod(Vector3.Down * 0.4f, Vector3.Up * H, 0.13, birch, 8, 0.03);
            var tuft = new Vector3[34]; for (int i = 0; i < tuft.Length; i++) { float y = g.RandfRange(0.32f, 1.0f), rr = 1.9f * MathF.Sin(MathF.Min(1, (y - 0.22f) * 1.3f) * Mathf.Pi * 0.82f) * g.RandfRange(0.35f, 1.15f), a = g.Randf() * Mathf.Tau; tuft[i] = new Vector3(MathF.Cos(a) * rr, y * H, MathF.Sin(a) * rr); k.Rod(new Vector3(0, y * H - 0.5f, 0), tuft[i], 0.03, birch.Darkened(0.45f), 4, 0.008); }
            for (int i = 0; i < 1700; i++) { float y = 0; var q = tuft[i % tuft.Length] + new Vector3(g.Randfn(0, 0.42f), g.Randfn(-0.12f, 0.46f), g.Randfn(0, 0.42f)); y = q.Y / H; var o = (q - new Vector3(0, y * H * 0.9f, 0)).Normalized(); var d = new Vector3(g.Randfn(), g.Randfn(), g.Randfn()).Normalized() * 0.12f; var s = d.Cross(new Vector3(g.Randfn(), g.Randfn(), g.Randfn())).Normalized() * 0.10f; k.Tag = new Vector2(0, 0.6f); var c = new Color(0.12f, 0.165f, 0.045f).Lerp(new Color(0.29f, 0.25f, 0.06f), g.Randf() * g.Randf()); k.N0 = o + Vector3.Up * 0.5f + d * 1.5f; k.Quad(q - s, q - d, q + s, q + d, o, c); k.N0 = null; }
            return k.Build(Plant(0.18f, 500, 700));
        }
        Mesh Bush(int seed) { var g = new RandomNumberGenerator { Seed = (ulong)seed }; var k = new MeshKit(); for (int i = 0; i < 420; i++) { var q = new Vector3(g.Randfn(), MathF.Abs(g.Randfn()) * 0.9f, g.Randfn()).Normalized() * new Vector3(1.1f, 1.2f, 1.1f) * g.RandfRange(0.6f, 1); var d = new Vector3(g.Randfn(), g.Randfn(), g.Randfn()).Normalized() * 0.13f; var s = d.Cross(new Vector3(g.Randfn(), g.Randfn(), g.Randfn())).Normalized() * 0.1f; k.Tag = new Vector2(0, 0.3f); k.N0 = q + Vector3.Up * 0.5f + d * 1.5f; k.Quad(q - s, q - d, q + s, q + d, q, new Color(0.07f, 0.11f, 0.035f).Lerp(new Color(0.17f, 0.19f, 0.06f), g.Randf())); } return k.Build(Plant(0.1f, 400, 500)); }
        foreach (var (mesh, count, kind) in new[] { (Pine(1), 110, 0), (Pine(2), 110, 0), (Pine(3), 90, 0), (Birch(4), 60, 1), (Birch(5), 60, 1), (Bush(6), 90, 2) })
        {
            var t = new System.Collections.Generic.List<Transform3D>();
            for (int i = 0, g = 0; i < count && g < 9000; g++) { float x = rng.RandfRange(-190, 190), z = rng.RandfRange(-190, 190), hd = new Vector2(x - House.X, z - House.Z).Length(); bool w = Wood(x, z); if (RoadDist(x, z) < 6 || Field(x, z) || hd < 13 || (Math.Abs(x) < 45 && Math.Abs(z) < 28 && kind == 0) || new Vector2(x - 8, z - 2).Length() < 24) continue; if (kind == 0 && !w && rng.Randf() > 0.004f) continue; if (kind > 0 && !w && rng.Randf() > (hd < 28 ? 0.6f : 0.12f)) continue; float s = rng.RandfRange(0.8f, 1.2f); t.Add(new Transform3D(new Basis(Vector3.Up, rng.Randf() * Mathf.Tau).Scaled(Vector3.One * s), At(x, z))); i++; if (kind < 2) { var ck = ((int)MathF.Floor(x / 8), (int)MathF.Floor(z / 8)); if (!trunks.TryGetValue(ck, out var tl)) trunks[ck] = tl = new(); tl.Add(new Vector2(x, z)); } }
            if (kind == 0) for (int i = 0, g = 0; i < 170 && g < 20000; g++) { float x = rng.RandfRange(-620, 620), z = rng.RandfRange(-620, 620); if (Math.Max(Math.Abs(x), Math.Abs(z)) < 215 || noise.GetNoise2D(x * 0.9f + 500, z * 0.9f) < 0.16f) continue; float s = rng.RandfRange(0.85f, 1.25f); t.Add(new Transform3D(new Basis(Vector3.Up, rng.Randf() * Mathf.Tau).Scaled(Vector3.One * s), new Vector3(x, FarH(x, z), z))); i++; }
            Scatter(mesh, t, true);
        }
    }

    void Farm()
    {
        // Polnisches Bauernhaus: gekalkte Balkenwände, Strohdach, blaue Fensterrahmen
        var k = new MeshKit(); Color wall = new(0.62f, 0.60f, 0.53f), straw = new(0.27f, 0.205f, 0.105f), wood = new(0.16f, 0.10f, 0.06f), blue = new(0.12f, 0.2f, 0.3f), dark = new(0.02f, 0.022f, 0.025f), brick = new(0.28f, 0.12f, 0.075f), stone = new(0.22f, 0.21f, 0.19f);
        double L = 5.6, W = 3.2, h = 2.5; k.Box(-L - 0.1, L + 0.1, -W - 0.1, W + 0.1, -0.6, 0.25, stone, 0.03); for (int i = 0; i < 9; i++) { k.Box(-L, L, -W, W, 0.25 + i * 0.25, 0.25 + i * 0.25 + 0.245, wall, 0.03); }
        foreach (int a in new[] { -1, 1 }) { for (int i = 0; i < 9; i++) { k.Box(a * L - 0.14, a * L + 0.14, -W - 0.16, W + 0.16, 0.27 + i * 0.25, 0.27 + i * 0.25 + 0.16, wood, 0.02); }
            k.Extrude(new Vector2[] { new((float)(a * L) - 0.06f, 0), new((float)(a * L) + 0.06f, 0), new((float)(a * L) + 0.06f, 0.01f), new((float)(a * L) - 0.06f, 0.01f) }, -W, W, wood); k.Tri(P2(a * (L + 0.02), -W, h), P2(a * (L + 0.02), W, h), P2(a * (L + 0.02), 0, h + 2.9), new Vector3(a, 0, 0), wood);
            var e0 = P2(0, a * (W + 0.75), h - 0.45); var r0 = P2(0, 0, h + 3.2); var X = new Vector3((float)L + 0.6f, 0, 0); var o = new Vector3(0, W > 0 ? 3.9f : 0, a * 3.65f).Normalized() * 0.32f;
            for (int i = 0; i < 6; i++) { var p = e0.Lerp(r0, i / 6f); var q = e0.Lerp(r0, (i + 1) / 6f + 0.02f); var t1 = o * 1.12f; k.Quad(p - X + t1, p + X + t1, q + X + o * 0.8f, q - X + o * 0.8f, o, straw); k.Quad(p - X, p + X, p + X + t1, p - X + t1, -(r0 - e0), straw.Darkened(0.35f)); foreach (int s in new[] { -1, 1 }) k.Quad(p + X * s, q + X * s, q + X * s + o * 0.8f, p + X * s + t1, X * s, straw.Darkened(0.2f)); }
            foreach (double x in new[] { -3.6, -1.6, 1.9, 3.9 }) { if (a > 0 && x == -1.6) { k.Box(x - 0.5, x + 0.5, W, W + 0.05, 0.25, 2.15, wood, 0.01); continue; } double y0 = a > 0 ? W : -W - 0.05, y1 = a > 0 ? W + 0.05 : -W; k.Box(x - 0.48, x + 0.48, y0, y1, 0.95, 1.95, blue, 0.01); foreach (int s in new[] { -1, 1 }) foreach (double hh in new[] { 1.02, 1.48 }) { double xa = x + (s < 0 ? -0.4 : 0.03); k.Box(xa, xa + 0.37, a > 0 ? W + 0.03 : -W - 0.056, a > 0 ? W + 0.056 : -W - 0.03, hh, hh + 0.4, dark, 0.004); } } }
        k.Box(0.6, 1.2, -0.3, 0.3, h + 2.4, h + 4.1, brick, 0.02); k.Box(0.55, 1.25, -0.35, 0.35, h + 4.0, h + 4.12, brick, 0.02);
        // Lattenzaun zum Weg
        for (int i = 0; i < 46; i++) { double x = -9 + i * 0.4; if (i > 20 && i < 26) continue; k.Box(x, x + 0.09, 9, 9.03, -0.2, 1.1, wood, 0.008); } foreach (var (a, b) in new[] { (-9.0, -0.9), (1.4, 9.1) }) { k.Box(a, b, 9.03, 9.07, 0.3, 0.37, wood); k.Box(a, b, 9.03, 9.07, 0.8, 0.87, wood); }
        var sh = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/vehicle.gdshader") }; sh.SetShaderParameter("dust_height", 0.9f); sh.SetShaderParameter("dust", 0.6f);
        AddChild(new MeshInstance3D { Mesh = k.Build(sh), Position = At(House.X, House.Z), Rotation = new Vector3(0, -0.25f, 0) });
    }
    static Vector3 P2(double x, double y, double h) => MeshKit.P(x, y, h);
}
