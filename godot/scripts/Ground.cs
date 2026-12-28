using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NationenUndKrieg.Sim;

using static NationenUndKrieg.MeshKit;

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
        soil = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/terrain.gdshader") }; Splat(); Chunks(); Far(); River(); Bridges(); Trees(); Barriers(); GrassMesh(); PropMeshes();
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

    /// <summary>Höhe mit Trichtern, Schützenlöchern und Gräben</summary>
    public float H(float x, float z) => M.Dents.Count == 0 ? Flat(x, z) : Flat(x, z) + (float)M.DentAt(x, z);
    public float Flat(float x, float z)
    {
        float fx = Mathf.Clamp((x + Off) / G, 0, gw - 1.001f), fz = Mathf.Clamp((z + Off) / G, 0, gh - 1.001f); int i = (int)fx, j = (int)fz; float tx = fx - i, tz = fz - j; int k = j * gw + i; float a = h[k], b = h[k + 1], c = h[k + gw], d = h[k + gw + 1];
        // gleiche Diagonale wie das Netz
        return tx + tz < 1 ? a + (b - a) * tx + (c - a) * tz : d + (c - d) * (1 - tx) + (b - d) * (1 - tz);
    }
    /// <summary>Höhe für Truppen: auf der Brücke die Fahrbahn</summary>
    public float Stand(float x, float z)
    {
        if (M.River.Count > 0 && Flow.Near(x, z) && Flow.On(x, z, 0.4) is { Ford: false } c) { float dx = x - (float)c.A.X, dz = z - (float)c.A.Y, s = dx * (float)c.Ux + dz * (float)c.Uy; float deck = (float)Flow.Level(z) + DeckH + 0.05f, L = (float)c.Len; if (s >= 0 && s <= L) return deck; if (s > -1 && s < L + 1) return Mathf.Lerp(deck, H(x, z), Mathf.Clamp(s < 0 ? -s : s - L, 0, 1)); } return H(x, z);
    }
    /// <summary>Boden für Räder und Ketten: Trichter und Gräben spürbar, Schützenlöcher kaum</summary>
    public float Roll(float x, float z) => M.Dents.Count == 0 ? Stand(x, z) : Stand(x, z) - (float)M.DentAt(x, z) + (float)M.RollAt(x, z);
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
                bool open = forest < 0.25f && town < 0.3f && rd > 7 && (M.River.Count == 0 || Flow.Dist(x, z) > 62); float pl = 0, st = 0, dry = 0; if (open) { var f = M.FieldAt(x, z, out double ed); float e = Mathf.SmoothStep(0.3f, 1.1f, (float)ed); if (f == Field.Plough) pl = e; else if (f == Field.Stubble) st = e; else if (f == Field.Potato) pl = e * 0.92f; else if (f == Field.Tall) dry = e; }
                float wet = M.River.Count == 0 ? 0 : 1 - Mathf.SmoothStep(28, 40, (float)Flow.Dist(x, z) + n * 5);
                bA[k] = (byte)(road * 255); bA[k + 1] = (byte)(pl * 255); bA[k + 2] = (byte)(st * 255); bA[k + 3] = (byte)(town * (0.45f + 0.5f * n) * 255 * 0.6f + 1); bB[k] = (byte)(forest * 255); bB[k + 1] = (byte)(Mathf.Clamp(0.5f + 0.5f * noise.GetNoise2D(x * 3 + 900, z * 3) + dry * 0.55f, 0, 1) * 255); bB[k + 2] = (byte)(wet * 255); bB[k + 3] = 0;
            }
        });
        foreach (var o in M.Houses) Paint(bA, 3, o.X, o.Y, Math.Max(o.W, o.H) * 0.62, 0.75f, false);
        foreach (var q in M.Hq) Paint(bA, 3, q.X, q.Y, 24, 0.8f, false); foreach (var y in M.Yards) if (y.Kind == "garden") { float ca = MathF.Cos((float)y.A), sa = MathF.Sin((float)y.A); for (double lx = -y.W / 2; lx < y.W / 2; lx += 0.7) for (double lz = -y.H / 2; lz < y.H / 2; lz += 0.7) { int i = (int)(y.X + lx * ca - lz * sa), j = (int)(y.Y + lx * sa + lz * ca); if (i >= 0 && j >= 0 && i < sw && j < sh) bA[(j * sw + i) * 4 + 1] = 230; } }
        var ia = Image.CreateFromData(sw, sh, false, Image.Format.Rgba8, bA); ia.GenerateMipmaps(); splatB = Image.CreateFromData(sw, sh, false, Image.Format.Rgba8, bB); texB = ImageTexture.CreateFromImage(splatB); soil.SetShaderParameter("splat_a", ImageTexture.CreateFromImage(ia)); soil.SetShaderParameter("splat_b", texB); soil.SetShaderParameter("size", new Vector2(sw, sh));
    }
    void Paint(byte[] t, int ch, double x, double z, double r, float a, bool add) { for (int j = Math.Max(0, (int)(z - r)); j <= Math.Min(sh - 1, z + r); j++) for (int i = Math.Max(0, (int)(x - r)); i <= Math.Min(sw - 1, x + r); i++) { double d = Math.Sqrt((i + 0.5 - x) * (i + 0.5 - x) + (j + 0.5 - z) * (j + 0.5 - z)) / r; if (d >= 1) continue; int k = (j * sw + i) * 4 + ch; float v = a * (1 - Mathf.SmoothStep(0.35f, 1, (float)d)) * 255; t[k] = (byte)Math.Min(255, add ? t[k] + v : Math.Max(t[k], v)); } }
    /// <summary>Erde aufgewühlt oder verbrannt</summary>
    public void Scorch(double x, double z, double r, float a = 0.8f) { Paint(bB, 3, x, z, r, a, true); splatDirty = true; }

    const int CH = 40, FN = 8; readonly Dictionary<(int, int), MeshInstance3D> chunks = new(); readonly HashSet<int> fineCells = new(); readonly HashSet<(int, int)> dirtyChunks = new();
    void Chunks() { MarkDents(M.Dents); dirtyChunks.Clear(); for (int cj = 0; cj < gh - 1; cj += CH) for (int ci = 0; ci < gw - 1; ci += CH) Chunk(ci, cj); }
    /// <summary>Rasterfelder unter Trichtern und Gräben werden durch ein feines Netz (25 cm) ersetzt</summary>
    void MarkDents(IEnumerable<Dent> l) { foreach (var d in l) { float r = (float)d.Reach + 0.05f; for (int j = (int)((d.Y - r + Off) / G); j <= (int)((d.Y + r + Off) / G); j++) for (int i = (int)((d.X - r + Off) / G); i <= (int)((d.X + r + Off) / G); i++) { if (i < 0 || j < 0 || i >= gw - 1 || j >= gh - 1) continue; float cx = (i + 0.5f) * G - Off - (float)d.X, cz = (j + 0.5f) * G - Off - (float)d.Y; float dx = Math.Max(0, Math.Abs(cx) - G / 2), dz = Math.Max(0, Math.Abs(cz) - G / 2); if (dx * dx + dz * dz > r * r) continue; fineCells.Add(j * gw + i); dirtyChunks.Add((i / CH * CH, j / CH * CH)); } } }
    void Chunk(int ci, int cj)
    {
        int nx = Math.Min(CH, gw - 1 - ci), nz = Math.Min(CH, gh - 1 - cj); var v = new List<Vector3>((nx + 1) * (nz + 1)); var nn = new List<Vector3>(); var col = new List<Color>(); var idx = new List<int>(nx * nz * 6); float Hc(int i, int j) => h[Math.Clamp(j, 0, gh - 1) * gw + Math.Clamp(i, 0, gw - 1)]; Vector3 Nc(int a, int b) => new Vector3(Hc(a - 1, b) - Hc(a + 1, b), 2 * G, Hc(a, b - 1) - Hc(a, b + 1)).Normalized();
        for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { int a = ci + i, b = cj + j; v.Add(new Vector3(a * G - Off, Hc(a, b), b * G - Off)); nn.Add(Nc(a, b)); col.Add(Colors.White); }
        for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
        {
            int gi = ci + i, gj = cj + j; if (!fineCells.Contains(gj * gw + gi)) { int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1; idx.Add(a); idx.Add(b); idx.Add(c); idx.Add(b); idx.Add(d); idx.Add(c); continue; }
            int o = v.Count; Vector3 n0 = Nc(gi, gj), n1 = Nc(gi + 1, gj), n2 = Nc(gi, gj + 1), n3 = Nc(gi + 1, gj + 1); bool Tr(int a, int b) => fineCells.Contains(b * gw + a) && M.NearTrench((a + 0.5f) * G - Off, (b + 0.5f) * G - Off, 1.75);
            // an Gräben 12,5 cm; am Übergang zum gröberen Nachbarn liegen die Zwischenpunkte auf dessen Kante
            bool tr = Tr(gi, gj); int F = tr ? FN * 2 : FN; float S = G / F; bool eW = tr && !Tr(gi - 1, gj), eE = tr && !Tr(gi + 1, gj), eN = tr && !Tr(gi, gj - 1), eS = tr && !Tr(gi, gj + 1);
            for (int q = 0; q <= F; q++) for (int p = 0; p <= F; p++)
            {
                float x = gi * G - Off + p * S, z = gj * G - Off + q * S, tx = p / (float)F, tz = q / (float)F; double dh; if ((q & 1) == 1 && (p == 0 && eW || p == F && eE)) dh = (M.DentAt(x, z - S) + M.DentAt(x, z + S)) / 2; else if ((p & 1) == 1 && (q == 0 && eN || q == F && eS)) dh = (M.DentAt(x - S, z) + M.DentAt(x + S, z)) / 2; else dh = M.DentAt(x, z); var nb = n0.Lerp(n1, tx).Lerp(n2.Lerp(n3, tx), tz); double E = tr ? 0.07 : 0.12; float gx = (float)((M.DentAt(x + E, z) - M.DentAt(x - E, z)) / (2 * E)), gz = (float)((M.DentAt(x, z + E) - M.DentAt(x, z - E)) / (2 * E)); v.Add(new Vector3(x, Flat(x, z) + (float)dh, z)); nn.Add(new Vector3(nb.X / nb.Y - gx, 1, nb.Z / nb.Y - gz).Normalized()); var fr = Fresh(x, z, dh); col.Add(new Color(1 - fr, 1 - 0.55f * Mathf.Clamp((float)-dh / 1.1f, 0, 1), 1));
            }
            // Diagonale so legen, dass sie der Kante folgt: sonst zackt die Wand
            for (int q = 0; q < F; q++) for (int p = 0; p < F; p++) { int a = o + q * (F + 1) + p, b = a + 1, c = a + F + 1, d = c + 1; if (Math.Abs(v[a].Y - v[d].Y) < Math.Abs(v[b].Y - v[c].Y)) { idx.Add(a); idx.Add(b); idx.Add(d); idx.Add(a); idx.Add(d); idx.Add(c); } else { idx.Add(a); idx.Add(b); idx.Add(c); idx.Add(b); idx.Add(d); idx.Add(c); } }
        }
        if (!chunks.TryGetValue((ci, cj), out var node)) AddChild(chunks[(ci, cj)] = node = new MeshInstance3D()); node.Mesh = Indexed(v.ToArray(), nn.ToArray(), idx.ToArray(), soil, null, col.ToArray());
    }
    /// <summary>frische Erde: Trichter und Aushub ja, alte Strassengräben sind bewachsen</summary>
    float Fresh(float x, float z, double dh) { if (Math.Abs(dh) < 0.015 || M.Overgrown(x, z)) return 0; var d = M.DentUnder(x, z, -0.02); if (d is { Kind: DK.Ditch }) return 0; return Mathf.Clamp((float)Math.Abs(dh) * 9, 0, 1); }
    int dentRev = -1; void Dents()
    {
        if (dentRev == M.DentRev) return; dentRev = M.DentRev; if (M.DentNew.Count > 0) { MarkDents(M.DentNew); foreach (var d in M.DentNew) { float r = (float)d.Reach + 1; for (int i = (int)MathF.Floor(((float)d.X - r) / GT); i <= (int)MathF.Floor(((float)d.X + r) / GT); i++) for (int j = (int)MathF.Floor(((float)d.Y - r) / GT); j <= (int)MathF.Floor(((float)d.Y + r) / GT); j++) if (tiles.Remove((i, j), out var t)) { t.Visible = false; freeTiles.Push(t); } } M.DentNew.Clear(); } foreach (var (i, j) in dirtyChunks) Chunk(i, j); dirtyChunks.Clear();
    }

    static ArrayMesh Indexed(Vector3[] v, Vector3[] n, int[] idx, Material m, Vector2[]? uv = null, Color[]? col = null) { var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = n; arr[(int)Mesh.ArrayType.Index] = idx; if (uv != null) arr[(int)Mesh.ArrayType.TexUV] = uv; if (col != null) arr[(int)Mesh.ArrayType.Color] = col; var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); mesh.SurfaceSetMaterial(0, m); return mesh; }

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
            foreach (int e in new[] { 0, 1 }) { float gx = (float)(e == 0 ? c.A.X - c.Ux * 1.05 : c.B.X + c.Ux * 1.05), gz = (float)(e == 0 ? c.A.Y - c.Uy * 1.05 : c.B.Y + c.Uy * 1.05); float dy = H(gx, gz) - (float)Flow.Level(gz) - DeckH; double x0 = e == 0 ? 0.02 : L - 0.02, x1 = e == 0 ? -1.1 : L + 1.1; for (double q = -W2 + 0.1; q < W2 - 0.1; q += 0.3) { k.Quad(P(x0, q, 0.02), P(x0, q + 0.28, 0.02), P(x1, q + 0.28, dy + 0.03), P(x1, q, dy + 0.03), Vector3.Up, plank.Darkened(0.1f + (float)g.NextDouble() * 0.3f)); } }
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
        for (int cy = 0; cy < M.H; cy++) for (int cx = 0; cx < M.W; cx++) { int t = M.Terrain[cy * M.W + cx], n = t == GameMap.FOREST ? 5 : 0; for (int i = 0; i < n; i++) { float x = (cx + r.Randf()) * 25, z = (cy + r.Randf()) * 25; if (RoadDist(x, z) < 6 || Ploughed(x, z)) continue; bush[i % 2].List.Add((At(x, z), r.Randf() * 6.28f, r.RandfRange(0.6f, 1.15f), -1)); } }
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

    readonly List<(Vector3 p, Vector3 s, Color c, int row)> stones = new(); Batch loose = null!, boards = null!; MultiMeshInstance3D walls = new(); Mesh wallMesh = null!; MultiMeshInstance3D fences = new(); int fenceRev = -1; Mesh fenceMesh = null!;
    void Barriers()
    {
        Color wood = new(0.20f, 0.15f, 0.10f), stone = new(0.23f, 0.22f, 0.20f); var r = new RandomNumberGenerator { Seed = 3 }; var k = new MeshKit();
        k.Box(-0.06, 0.06, -0.06, 0.06, -0.4, 1.2, wood.Darkened(0.2f), 0.01); foreach (double q in new[] { 0.35, 0.9 }) k.Box(-0.05, 2.55, 0.05, 0.09, q, q + 0.08, wood, 0.006); for (double x = 0.05; x < 2.45; x += 0.165) { double t = 1.12 + 0.05 * Math.Sin(x * 40); k.Extrude(new Vector2[] { new((float)x, 0.05f), new((float)x + 0.1f, 0.05f), new((float)x + 0.1f, (float)t), new((float)x + 0.05f, (float)t + 0.07f), new((float)x, (float)t) }, -0.012, 0.012, wood.Lightened((float)Math.Sin(x * 91) * 0.06f + 0.05f), 0.004); }
        fenceMesh = k.Build(Mat(0.25f, 0.5f)); AddChild(fences);
        var w = new MeshKit(); var g = new Random(4); for (int row = 0; row < 5; row++) for (double x = row % 2 * -0.2; x < 2; x += 0.42) { var q = (x + 0.01, x + 0.41, -0.22 + g.NextDouble() * 0.04, 0.22 - g.NextDouble() * 0.04, -0.25 + row * 0.27, -0.25 + row * 0.27 + 0.262, stone.Darkened((float)g.NextDouble() * 0.35f)); w.Box(q.Item1, q.Item2, q.Item3, q.Item4, q.Item5, q.Item6, q.Item7, 0.03); stones.Add((new Vector3((float)(q.Item1 + q.Item2) / 2, (float)(q.Item5 + q.Item6) / 2, (float)(q.Item3 + q.Item4) / 2), new Vector3(0.40f, 0.262f, (float)(q.Item4 - q.Item3)), q.Item7, row)); }
        for (double x = 0; x < 2; x += 0.5) stones.Add((new Vector3((float)x + 0.25f, 1.15f, 0), new Vector3(0.49f, 0.10f, 0.54f), stone.Lightened(0.05f), 5)); w.Box(-0.05, 2.05, -0.27, 0.27, 1.1, 1.2, stone.Lightened(0.05f), 0.03);
        { var u = new MeshKit(); u.Box(-0.5, 0.5, -0.5, 0.5, -0.5, 0.5, Colors.White, 0.07); var sm = u.Build(Mat(0.4f, 0.4f)); var u2 = new MeshKit(); u2.Box(-0.5, 0.5, -0.5, 0.5, -0.5, 0.5, Colors.White, 0.03); var wm = u2.Build(Mat(0.25f, 0.5f)); AddChild(loose = new Batch(sm, true, false, true, 256)); AddChild(boards = new Batch(wm, true, false, true, 256)); }
        wallMesh = w.Build(Mat(0.4f, 0.4f)); AddChild(walls); AddChild(flatHedge); hedge = new Kind { Hi = Bush(21, new(0.95f, 1.45f, 0.75f), 620, false, new(0.05f, 0.085f, 0.03f), new(0.13f, 0.155f, 0.05f)), Lo = Bush(21, new(0.95f, 1.45f, 0.75f), 620, true, new(0.05f, 0.085f, 0.03f), new(0.13f, 0.155f, 0.05f)) };
    }
    readonly MultiMeshInstance3D wires = new(); Mesh? wireMesh; Kind hedge = null!; readonly List<Node> hedgeNodes = new(); double hedgeKey = -1; readonly MultiMeshInstance3D flatHedge = new();
    void Hedges()
    {
        double key = 0; foreach (var b in M.Barriers) if (b.Kind == "hedge") key += b.X0 * 3 + b.Y1 * 7 + b.X1; if (key == hedgeKey) return; hedgeKey = key; foreach (var n in hedgeNodes) n.QueueFree(); hedgeNodes.Clear(); hedge.List.Clear(); float Rn(double x, double y, int s) => Hash((int)(x * 4) + s * 131, (int)(y * 4) - s * 57);
        foreach (var b in M.Barriers) { if (b.Kind == "hedge") { var ln = On(b); float a = MathF.Atan2((float)ln.uy, (float)ln.ux); for (double d = 0.5; d < ln.L; d += 1.15) { if (d < ln.a - 0.05 || d > ln.b + 0.05) continue; double hx = ln.x + ln.ux * d, hy = ln.y + ln.uy * d; hedge.List.Add((At(hx, hy) + Vector3.Down * 0.1f, -a + (Rn(hx, hy, 1) < 0.5f ? 0 : Mathf.Pi) + Rn(hx, hy, 2) * 0.4f - 0.2f, 0.82f + 0.33f * Rn(hx, hy, 3), -1)); } } }
        int c0 = GetChildCount(); Tiles(hedge, 60, 110); for (int i = c0; i < GetChildCount(); i++) hedgeNodes.Add(GetChild(i));
        flatHedge.Multimesh = MM(hedge.Hi, M.Flattened.Where(q => q.Hedge).SelectMany(q => { var ln = On(Line(q)); var l = new List<Transform3D>(); for (double d = 0.5; d < ln.L; d += 1.15) if (d > ln.a - 0.3 && d < ln.b + 0.3) l.Add(new Transform3D(new Basis(Vector3.Up, -(float)q.A).Scaled(new Vector3(1.25f, 0.20f, 0.95f)), At(ln.x + ln.ux * d + Math.Cos(q.A) * 0.35, ln.y + ln.uy * d + Math.Sin(q.A) * 0.35))); return l; }).ToList());
    }
    static class M_ { public static double Hyp(double a, double b) => Math.Sqrt(a * a + b * b); }
    static MultiMesh MM(Mesh m, List<Transform3D> t) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = m, InstanceCount = t.Count }; for (int i = 0; i < t.Count; i++) mm.SetInstanceTransform(i, t[i]); return mm; }
    IEnumerable<Transform3D> Along(Barrier b, double seg) { double L = M_.Hyp(b.X1 - b.X0, b.Y1 - b.Y0); int n = Math.Max(1, (int)Math.Round(L / seg)); for (int i = 0; i < n; i++) { var p = At(b.X0 + (b.X1 - b.X0) * i / n, b.Y0 + (b.Y1 - b.Y0) * i / n); var q = At(b.X0 + (b.X1 - b.X0) * (i + 1) / n, b.Y0 + (b.Y1 - b.Y0) * (i + 1) / n); var f = (q - p) / (float)seg; var z = f.Cross(Vector3.Up).Normalized(); yield return new Transform3D(f, Vector3.Up, z, p); } }
    void Fences()
    {
        if (fenceRev == M.BarrierRev) return; fenceRev = M.BarrierRev; Hedges(); loose.Clear(); boards.Clear(); var full = new List<Transform3D>(); var ff = new List<Transform3D>(); var fw = new List<Transform3D>();
        foreach (var b in M.Barriers) { if (b.Kind == "wall") Parts(b, 2, full, true); else if (b.Kind == "fence") Parts(b, 2.5, ff, false); else if (b.Kind == "wire") fw.AddRange(Along(b, 2)); } wires.Multimesh = MM(wireMesh ??= ThingMeshes.Wire(), fw); if (wires.GetParent() == null) AddChild(wires); walls.Multimesh = MM(wallMesh, full); fences.Multimesh = MM(fenceMesh, ff); foreach (var f in M.Flattened) if (f.Kind == "wall") Rubble(f); else if (f.Kind == "fence") Splinters(f); loose.Push(); boards.Push();
    }
    static Barrier Line(Flat f) => new() { X0 = f.X0, Y0 = f.Y0, X1 = f.X1, Y1 = f.Y1, OX = f.OX, OY = f.OY, OL = f.OL <= 0 ? -1 : f.OL };
    /// <summary>Lage eines Stücks auf seiner ursprünglichen Linie: a bis b in Metern ab Anfang</summary>
    static (double x, double y, double ux, double uy, double L, double a, double b) On(Barrier q) { double l = Math.Max(1e-6, M_.Hyp(q.X1 - q.X0, q.Y1 - q.Y0)), ux = (q.X1 - q.X0) / l, uy = (q.Y1 - q.Y0) / l; if (q.OL < 0) return (q.X0, q.Y0, ux, uy, l, 0, l); double a = (q.X0 - q.OX) * ux + (q.Y0 - q.OY) * uy; return (q.OX, q.OY, ux, uy, q.OL, a, a + l); }
    static uint Rn(double x, double y, int i) { uint q = unchecked((uint)((int)(x * 20) * 374761393 + (int)(y * 20) * 668265263 + i * 1274126177)); q = (q ^ (q >> 13)) * 1274126177; return q ^ (q >> 16); } static float R1(double x, double y, int i) => (Rn(x, y, i) & 0xffff) / 65536f;
    /// <summary>ganze Felder als fertiges Netz; am Bruch einzelne Steine oder Latten, sodass nur das wirklich Getroffene fehlt</summary>
    void Parts(Barrier b, double seg, List<Transform3D> full, bool wall)
    {
        var l = On(b); int n = Math.Max(1, (int)Math.Round(l.L / seg)); double m = l.L / n; for (int k = Math.Max(0, (int)Math.Floor(l.a / m)); k < n && k * m < l.b; k++)
        {
            double s0 = k * m, s1 = s0 + m; var p = At(l.x + l.ux * s0, l.y + l.uy * s0); var q = At(l.x + l.ux * s1, l.y + l.uy * s1); var f = (q - p) / (float)seg; var z = f.Cross(Vector3.Up).Normalized(); var t = new Transform3D(f, Vector3.Up, z, p); double ca = l.a > 0.01 ? l.a : -9, cb = l.b < l.L - 0.01 ? l.b : 1e9; if (s0 >= ca + (ca > 0 ? 0.55 : 0) && s1 <= cb - (cb < 1e8 ? 0.55 : 0)) { full.Add(t); continue; }
            if (wall) { int i = 0; foreach (var st in stones) { i++; double at = s0 + st.p.X / seg * m; float j = R1(l.x + s0, l.y, i), back = st.row * 0.085f * (0.5f + j) + (j - 0.5f) * 0.16f; if (at < ca + back || at > cb - back) continue; loose.Add(t * new Transform3D(Basis.FromScale(st.s), st.p), st.c); } }
            else
            {
                void Bo(double x0, double x1, double y0, double y1, double z0, double z1, float dark, float tilt = 0) { double a0 = Math.Max(x0, (ca - s0) / m * seg), a1 = Math.Min(x1, (cb - s0) / m * seg); if (a1 - a0 < Math.Min(0.05, (x1 - x0) * 0.6)) return; boards.Add(t * new Transform3D(new Basis(Vector3.Back, tilt) * Basis.FromScale(new Vector3((float)(a1 - a0), (float)(y1 - y0), (float)(z1 - z0))), new Vector3((float)(a0 + a1) / 2, (float)(y0 + y1) / 2, (float)(z0 + z1) / 2)), Wood.Darkened(dark)); }
                Bo(-0.06, 0.06, -0.4, 1.2, -0.06, 0.06, 0.2f); foreach (double y in new[] { 0.35, 0.9 }) Bo(-0.05, 2.5, y, y + 0.08, 0.05, 0.09, 0.05f); int i = 0; for (double x = 0.05; x < 2.45; x += 0.165) { i++; Bo(x, x + 0.1, 0.05, 1.15 + 0.05 * Math.Sin(x * 40), -0.012, 0.012, 0.1f * R1(l.x + s0, l.y, i), (R1(l.y + s0, l.x, i) - 0.5f) * 0.02f); }
            }
        }
    }
    static readonly Color Wood = new(0.24f, 0.18f, 0.12f);
    /// <summary>die herausgebrochenen Steine liegen in Fahrtrichtung verstreut, als flacher Haufen</summary>
    void Rubble(Flat f)
    {
        var l = On(Line(f)); int n = Math.Max(1, (int)Math.Round(l.L / 2)); double m = l.L / n; float cx = MathF.Cos((float)f.A), cz = MathF.Sin((float)f.A); for (int k = Math.Max(0, (int)Math.Floor(l.a / m)); k < n && k * m < l.b; k++) { int i = 0; foreach (var st in stones) { i++; double at = k * m + st.p.X / 2 * m; if (at < l.a - 0.05 || at > l.b + 0.05) continue; double sx = l.x + l.ux * at, sy = l.y + l.uy * at; float r0 = R1(sx, sy, i), r1 = R1(sy, sx, i + 7), r2 = R1(sx + sy, sx, i + 13), r3 = R1(sy, sx - sy, i + 29); if (st.row == 0 && r3 < 0.35f) { loose.Add(new Transform3D(new Basis(Vector3.Up, -MathF.Atan2((float)l.uy, (float)l.ux) + (r0 - 0.5f) * 0.3f).Scaled(st.s), At(sx, sy) + Vector3.Down * 0.12f), st.c); continue; }
            float go = 0.1f + r0 * r0 * (1.5f + st.row * 0.35f) * (0.7f + Math.Min(1.2f, (float)f.V * 0.2f)), side = (r1 - 0.5f) * 0.8f; var g0 = At(sx + cx * go - cz * side, sy + cz * go + cx * side); float size = r2 < 0.4f ? 1 : r2 < 0.75f ? 0.72f : 0.5f, pile = Math.Max(0, 0.20f - go * 0.10f) * r3; loose.Add(new Transform3D(Basis.FromEuler(new Vector3((r1 - 0.5f) * 1.6f, r0 * 6.28f, (r2 - 0.5f) * 1.4f)) * Basis.FromScale(st.s * size), g0 + Vector3.Up * (0.05f + pile)), st.c.Darkened(0.08f * r3)); if (size < 0.9f) { float q = go * 1.4f + 0.2f; loose.Add(new Transform3D(Basis.FromEuler(new Vector3(r2 * 3, r1 * 6, r0 * 3)) * Basis.FromScale(st.s * (0.25f + 0.2f * r3)), At(sx + cx * q + cz * side, sy + cz * q - cx * side) + Vector3.Up * 0.03f), st.c); } } }
    }
    /// <summary>umgefahrene Latten: flach in Fahrtrichtung, manche geknickt, Riegel und Pfosten gebrochen</summary>
    void Splinters(Flat f)
    {
        var l = On(Line(f)); float yaw = -(float)f.A; float cx = MathF.Cos((float)f.A), cz = MathF.Sin((float)f.A); int i = 0; void Lay(double at, float len, float wd, float hi, float go, float ang, float dark) { double x = l.x + l.ux * at + cx * go, y = l.y + l.uy * at + cz * go; var n = Normal((float)x, (float)y); var fw = new Vector3(MathF.Cos((float)f.A + ang), 0, MathF.Sin((float)f.A + ang)); fw = (fw - n * n.Dot(fw)).Normalized(); boards.Add(new Transform3D(new Basis(fw * len, n * hi, fw.Cross(n) * wd), At(x, y) + n * 0.035f), Wood.Darkened(dark)); } _ = yaw;
        for (double d = Math.Ceiling(l.a / 0.165) * 0.165; d < l.b; d += 0.165) { i++; float r0 = R1(l.x + d, l.y, i), r1 = R1(l.y, l.x + d, i), r2 = R1(l.x - d, l.y + d, i); if (r2 < 0.3f) { Lay(d, 0.5f + r0 * 0.2f, 0.1f, 0.024f, 0.25f + r1 * 0.5f, (r0 - 0.5f) * 1.6f, 0.1f * r1); Lay(d, 0.42f, 0.1f, 0.024f, 0.8f + r0 * 0.7f, (r1 - 0.5f) * 2.4f, 0.15f * r0); } else Lay(d, 1.08f, 0.1f, 0.024f, 0.45f + r0 * 0.35f, (r1 - 0.5f) * 0.7f, 0.12f * r2); }
        for (double d = l.a; d < l.b - 0.3; d += 1.25) foreach (float g0 in new[] { 0.35f, 0.85f }) { i++; float r0 = R1(l.x + d, l.y, i); Lay(Math.Min(l.b - 0.3, d + 0.6), 0.9f + 0.3f * r0, 0.08f, 0.04f, g0 + 0.15f * r0, 1.571f + (r0 - 0.5f) * 0.8f, 0.05f); } for (double d = Math.Ceiling(l.a / 2.5) * 2.5; d < l.b; d += 2.5) Lay(d, 1.1f, 0.12f, 0.12f, 0.5f, 0.15f, 0.2f);
    }

    // ------------------------------------------------------------ Gras rund um die Kamera

    const float GT = 20; const int GN = 2400; Mesh grass = null!; readonly Dictionary<(int, int), MultiMeshInstance3D> tiles = new(); readonly Stack<MultiMeshInstance3D> freeTiles = new(); public bool GrassOn = true; readonly float[] gbuf = new float[GN * 12];
    void GrassMesh()
    {
        var rng = new RandomNumberGenerator { Seed = 1939 }; var k = new MeshKit { N0 = Vector3.Up };
        for (int i = 0; i < 12; i++) { float a = rng.Randf() * Mathf.Tau, hh = rng.RandfRange(0.12f, 0.36f), w = 0.008f, r = 0.2f, le = rng.RandfRange(0.04f, 0.13f); var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var s = new Vector3(-d.Z, 0, d.X) * w; var o = new Vector3(rng.RandfRange(-r, r), -0.02f, rng.RandfRange(-r, r)); var c0 = new Color(0.085f, 0.105f, 0.030f); var c1 = new Color(0.20f, 0.20f, 0.072f); var m = o + d * le * 0.4f + Vector3.Up * hh * 0.6f; k.Tag = new Vector2(0, 0.35f); k.Quad(o - s, o + s, m + s * 0.7f, m - s * 0.7f, Vector3.Up + d, c0); k.Tag = new Vector2(0, 0.9f); k.Tri(m - s * 0.7f, m + s * 0.7f, o + d * le + Vector3.Up * hh, Vector3.Up + d, c1); }
        grass = k.Build(Plant(0.05f, 45, 72)); { var kh = new MeshKit { N0 = Vector3.Up }; for (int i = 0; i < 26; i++) { float a = rng.Randf() * Mathf.Tau, rr = rng.RandfRange(0.02f, 0.26f), y = rng.RandfRange(0.12f, 0.50f) * (1.15f - rr * 1.6f); kh.Tag = new Vector2(0, 0.15f); var q = new Vector3(MathF.Cos(a) * rr, y, MathF.Sin(a) * rr); Leaf(kh, rng, q, new Vector3(MathF.Cos(a), 0.8f, MathF.Sin(a)).Normalized(), rng.RandfRange(0.06f, 0.10f), new Color(0.055f, 0.095f, 0.03f).Lerp(new Color(0.13f, 0.155f, 0.045f), rng.Randf())); } herb = kh.Build(Plant(0.04f, 48, 74)); }
    }
    public void Update(Vector3 cam, float dt, int budget = 2)
    {
        if (splatDirty) { splatDirty = false; splatB = Image.CreateFromData(sw, sh, false, Image.Format.Rgba8, bB); texB.Update(splatB); } Fences(); Dents(); PropMeshes(); Squashes();
        for (int i = falling.Count - 1; i >= 0; i--) { var (n, ax, a, v) = falling[i]; v += MathF.Sin(a + 0.06f) * 1.6f * dt; float na = Math.Min(1.46f, a + v * dt); n.Rotate(ax, na - a); if (na >= 1.46f) falling.RemoveAt(i); else falling[i] = (n, ax, na, v); }
        const float R = 74; if (!GrassOn || cam.Y - H(cam.X, cam.Z) > R) { foreach (var t in tiles.Values) t.Visible = false; return; }
        foreach (var (key, t) in tiles.ToList()) { float dx = (key.Item1 + 0.5f) * GT - cam.X, dz = (key.Item2 + 0.5f) * GT - cam.Z; t.Visible = true; if (dx * dx + dz * dz > (R + 30) * (R + 30)) { t.Visible = false; freeTiles.Push(t); tiles.Remove(key); } }
        var want = new List<(float d, int i, int j)>(); for (int i = (int)MathF.Floor((cam.X - R) / GT); i <= (cam.X + R) / GT; i++) for (int j = (int)MathF.Floor((cam.Z - R) / GT); j <= (cam.Z + R) / GT; j++) { float dx = (i + 0.5f) * GT - cam.X, dz = (j + 0.5f) * GT - cam.Z, d = dx * dx + dz * dz; if (d < (R + 10) * (R + 10) && !tiles.ContainsKey((i, j))) want.Add((d, i, j)); } want.Sort();
        foreach (var (_, i, j) in want.Take(budget)) Tile(i, j);
    }
    readonly Dictionary<MultiMeshInstance3D, MultiMeshInstance3D> herbs = new(); Mesh herb = null!; readonly float[] hbuf = new float[700 * 12];
    void Tile(int ti, int tj)
    {
        MultiMeshInstance3D n; if (freeTiles.Count > 0) n = freeTiles.Pop(); else { n = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = grass, InstanceCount = GN }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(n); var c2 = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = herb, InstanceCount = 700 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; n.AddChild(c2); herbs[n] = c2; }
        uint s = (uint)(ti * 73856093 ^ tj * 19349663) | 1; float Rnd() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xffffff) / 16777216f; } int c = 0; float ox = ti * GT, oz = tj * GT; bool dents = M.Dents.Count > 0;
        for (int i = 0; i < GN; i++)
        {
            float x = Rnd() * GT, z = Rnd() * GT, wx = ox + x, wz = oz + z, a = Rnd() * 6.28f, q = Rnd(), sc = 0.7f + 0.6f * Rnd(), tall = 1; if (wx < 0 || wz < 0 || wx >= W || wz >= D) { if (q > 0.7f) continue; }
            else { int p = ((int)wz * sw + (int)wx) * 4; float bare = Math.Max(bA[p] / 255f, Math.Max(bA[p + 1] / 255f * 1.2f, Math.Max(bA[p + 3] / 200f, bB[p + 3] / 200f))), veg = (float)M.VegAt(wx, wz); if (q < bare || bB[p + 2] > 120 && veg < 1) continue; if (bA[p + 2] > 120) sc *= 0.55f; if (bB[p] > 120) { if (q < 0.5f) continue; sc *= 0.8f; } if (veg > 1) { tall = 3.4f; sc *= 1.25f; } else if (veg > 0.7f) { tall = 2.1f; sc *= 1.25f; } else if (veg > 0.3f) tall = 1.35f; if (dents) { double dh = M.DentAt(wx, wz); if (Math.Abs(dh) > 0.03 && Fresh(wx, wz, dh) > 0.3f) continue; } }
            sc *= 0.7f + 0.7f * (0.5f + noise.GetNoise2D(wx * 4, wz * 4)); float cs = MathF.Cos(a) * sc, sn = MathF.Sin(a) * sc; int b = c++ * 12; gbuf[b] = cs; gbuf[b + 1] = 0; gbuf[b + 2] = sn; gbuf[b + 3] = x; gbuf[b + 4] = 0; gbuf[b + 5] = sc * tall; gbuf[b + 6] = 0; gbuf[b + 7] = H(wx, wz); gbuf[b + 8] = -sn; gbuf[b + 9] = 0; gbuf[b + 10] = cs; gbuf[b + 11] = z;
        }
        n.Multimesh.Buffer = gbuf; n.Multimesh.VisibleInstanceCount = c; n.Position = new Vector3(ox, 0, oz); n.Visible = true; tiles[(ti, tj)] = n;
        // Kartoffelstauden in Reihen auf den Dämmen
        int h2 = 0; for (float x = 0.3f; x < GT && h2 < 700; x += 0.62f) for (float z = 0.3f; z < GT && h2 < 700; z += 0.62f) { float wx = ox + x, wz = oz + z; if (wx < 1 || wz < 1 || wx >= W - 1 || wz >= D - 1) continue; float row = wx * 0.35f + wz * 0.94f, off = (MathF.Round(row / 1.05f) * 1.05f - row); if (Math.Abs(off) > 0.32f) continue; wx += off * 0.35f; wz += off * 0.94f; if (M.TerrainAt(wx, wz) != GameMap.OPEN || M.FieldAt(wx, wz, out double e) != Field.Potato || e < 1 || M.VegAt(wx, wz) is < 0.3 or > 1) continue; if (dents && Math.Abs(M.DentAt(wx, wz)) > 0.05) continue; float a = Rnd() * 6.28f, sc = 0.75f + 0.45f * Rnd(), cs = MathF.Cos(a) * sc, sn = MathF.Sin(a) * sc; int b = h2++ * 12; hbuf[b] = cs; hbuf[b + 1] = 0; hbuf[b + 2] = sn; hbuf[b + 3] = wx - ox; hbuf[b + 4] = 0; hbuf[b + 5] = sc; hbuf[b + 6] = 0; hbuf[b + 7] = H(wx, wz) - 0.02f; hbuf[b + 8] = -sn; hbuf[b + 9] = 0; hbuf[b + 10] = cs; hbuf[b + 11] = wz - oz; }
        var hb = herbs[n]; hb.Visible = h2 > 0; if (h2 > 0) { hb.Multimesh.Buffer = hbuf; hb.Multimesh.VisibleInstanceCount = h2; }
    }

    // ------------------------------------------------------------ Feldgegenstände

    int propGone = -1; readonly List<Node> propNodes = new(); Dictionary<string, Kind>? propKinds;
    void PropMeshes()
    {
        int gone = M.Props.Count(p => p.Gone); if (gone == propGone) return; propGone = gone; foreach (var n in propNodes) n.QueueFree(); propNodes.Clear(); Color b0 = new(0.07f, 0.11f, 0.035f), b1 = new(0.17f, 0.19f, 0.06f);
        propKinds ??= new() { ["bush"] = new Kind { Hi = Bush(9, new(1.05f, 1.45f, 1.05f), 900, false, b0, b1), Lo = Bush(9, new(1.05f, 1.45f, 1.05f), 900, true, b0, b1) }, ["stack"] = new Kind { Hi = Stack(false), Lo = Stack(true) }, ["shock"] = new Kind { Hi = Shock(false), Lo = Shock(true) }, ["wood"] = new Kind { Hi = Logs(), Lo = Logs() }, ["stones"] = new Kind { Hi = Stones(), Lo = Stones() } }; if (!propKinds.ContainsKey("log")) foreach (var id in new[] { "log", "stump", "mound", "boulder", "dung", "cart", "crates", "well", "trough", "shrine", "sack", "igel" }) { var m = ThingMeshes.Make(id); propKinds[id] = new Kind { Hi = m, Lo = m }; }
        foreach (var (k, kd) in propKinds) { kd.List.Clear(); foreach (var p in M.Props) if (p.Kind == k && !p.Gone) kd.List.Add((At(p.X, p.Y) - Vector3.Up * 0.05f, -(float)p.A, k == "bush" ? (float)(p.H / 1.5) : k is "stack" or "log" or "sack" or "mound" or "shrine" or "well" ? 1 : 0.92f + 0.16f * Hash((int)p.X, (int)p.Y), -1)); int c0 = GetChildCount(); Tiles(kd, 60, k == "bush" || k == "shock" ? 75 : 110); for (int i = c0; i < GetChildCount(); i++) propNodes.Add(GetChild(i)); }
    }
    Mesh? flatStraw;
    /// <summary>niedergewalztes Stroh: Halme kreuz und quer, dazwischen platte Garben</summary>
    static Mesh FlatStraw()
    {
        var k = new MeshKit { Weld = true }; var r = new Random(15); for (int i = 0; i < 7; i++) { double a = r.NextDouble() * 1.4 - 0.7; int n0 = k.Count; k.Ball(Vector3.Zero, new Vector3(0.55f, 0.055f, 0.17f), 9, Straw.Darkened(0.1f + 0.2f * (float)r.NextDouble())); k.Transform(n0, new Transform3D(new Basis(Vector3.Up, (float)a), new Vector3((float)r.NextDouble() * 1.5f - 0.75f, 0.03f, (float)r.NextDouble() * 1.2f - 0.6f))); }
        for (int i = 0; i < 900; i++) { double q = Math.Sqrt(r.NextDouble()), w = r.NextDouble() * 6.28, a = r.NextDouble() * 2.2 - 1.1 + (r.Next(5) == 0 ? 1.5 : 0); Halm(k, r, new Vector3((float)(Math.Cos(w) * q * 1.35), 0.02f + 0.08f * (float)r.NextDouble() * (1.1f - (float)q), (float)(Math.Sin(w) * q * 0.95)), new Vector3((float)Math.Cos(a), 0.05f * (float)r.NextDouble(), (float)Math.Sin(a)).Normalized(), 0.45f, 0.010f); } return k.Build(Mat(0.2f, 0.3f));
    }
    int squashRev = -1; readonly Dictionary<string, MultiMeshInstance3D> squash = new();
    /// <summary>von Fahrzeugen überrollt: platt, breit und in Fahrtrichtung gezogen</summary>
    void Squashes()
    {
        if (squashRev == M.SquashRev || propKinds == null) return; squashRev = M.SquashRev; foreach (var gr in M.Squash.GroupBy(q => q.Kind))
        {
            if (!squash.TryGetValue(gr.Key, out var n)) AddChild(squash[gr.Key] = n = new MultiMeshInstance3D { VisibilityRangeEnd = 260 }); var (sy, sx, sz) = gr.Key switch { "shock" => (1f, 1f, 1f), "stack" => (1f, 2.0f, 2.1f), "bush" => (0.2f, 1.35f, 1.1f), "wood" => (0.35f, 1.2f, 2.2f), "cart" or "crates" => (0.16f, 1.2f, 1.25f), "log" => (0.7f, 1.05f, 1.1f), "sack" => (0.38f, 1.05f, 1.6f), _ => (0.45f, 1.3f, 1.4f) };
            n.Multimesh = MM(gr.Key is "shock" or "stack" ? flatStraw ??= FlatStraw() : propKinds[gr.Key].Hi, gr.Select(q => { var nn = Normal((float)q.X, (float)q.Y); var f = new Vector3(MathF.Cos((float)q.A), 0, MathF.Sin((float)q.A)); f = (f - nn * nn.Dot(f)).Normalized(); float s = (float)q.S; return new Transform3D(f * sx * s, nn * sy * s, f.Cross(nn) * sz * s, At(q.X, q.Y)); }).ToList());
        }
    }
    static readonly Color Straw = new(0.36f, 0.275f, 0.125f);
    static void Halm(MeshKit k, Random r, Vector3 p, Vector3 d, float l, float w) { var s = d.Cross(new Vector3((float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f)).Normalized() * w; k.N0 = null; k.Tri(p - s, p + s, p + d * l, d + Vector3.Up * 0.3f, Straw.Darkened((float)r.NextDouble() * 0.35f).Lightened((float)r.NextDouble() * 0.08f)); }
    /// <summary>Strohschober: gerundeter Haufen mit Mittelstange, Halme stehen ab</summary>
    static Mesh Stack(bool lo)
    {
        var k = new MeshKit { Weld = true }; var r = new Random(4); int S = lo ? 14 : 34; var pr = new[] { (1.75f, -0.3f), (1.95f, 0.35f), (2.04f, 0.95f), (1.84f, 1.6f), (1.42f, 2.3f), (0.88f, 2.95f), (0.36f, 3.42f), (0.05f, 3.6f) }; var rings = new List<Vector3[]>(); foreach (var (rad, y) in pr) { var q = new Vector3[S]; for (int i = 0; i < S; i++) { float a = Mathf.Tau * i / S, w = rad * (1 + 0.035f * MathF.Sin(a * 5 + y * 3) + 0.025f * MathF.Sin(a * 11 - y * 5)); q[i] = new Vector3(MathF.Cos(a) * w, y, MathF.Sin(a) * w); } rings.Add(q); } k.Skin(rings, Straw, true, new Vector3(0, 1.2f, 0), (i, j) => Straw.Darkened(0.10f + 0.16f * ((i * 7 + j * 5) % 4) / 4f)); k.Rod(new(0, 3.2f, 0), new(0.04f, 4.0f, 0.03f), 0.035, new Color(0.17f, 0.105f, 0.055f), 6);
        for (int i = 0; i < (lo ? 320 : 3400); i++) { float a = (float)r.NextDouble() * Mathf.Tau, y = MathF.Pow((float)r.NextDouble(), 0.8f) * 3.3f, rad = 2.0f; for (int j = 0; j + 1 < pr.Length; j++) if (y >= pr[j].Item2 && y <= pr[j + 1].Item2) rad = Mathf.Lerp(pr[j].Item1, pr[j + 1].Item1, (y - pr[j].Item2) / (pr[j + 1].Item2 - pr[j].Item2)); var o = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); Halm(k, r, o * rad * 0.97f + Vector3.Up * y, (o * 0.55f + Vector3.Down * (0.5f + (float)r.NextDouble()) + new Vector3((float)r.NextDouble() - 0.5f, 0, (float)r.NextDouble() - 0.5f) * 0.7f).Normalized(), lo ? 0.5f : 0.42f, lo ? 0.030f : 0.013f); } return k.Build(Mat(0.3f, 0.35f));
    }
    /// <summary>Hocke: acht Garben gegeneinandergestellt</summary>
    static Mesh Shock(bool lo)
    {
        var k = new MeshKit { Weld = true }; var r = new Random(8); var st = Straw.Lightened(0.05f); for (int g = 0; g < 10; g++)
        {
            int side = g < 8 ? (g % 2 == 0 ? -1 : 1) : 0; float zz = g < 8 ? (g / 2 - 1.5f) * 0.36f : (g == 8 ? -1 : 1) * 0.92f; var foot = new Vector3(side * 0.52f + ((float)r.NextDouble() - 0.5f) * 0.1f, -0.05f, zz); var top = side != 0 ? new Vector3(side * 0.04f, 1.05f, zz * 0.86f) : new Vector3(0, 1.0f, zz * 0.58f); var d = (top - foot).Normalized(); var c = st.Darkened(0.05f + 0.05f * (g % 3));
            k.Lathe(foot, d, new[] { (0.0, 0.0), (0.20, 0.0), (0.155, 0.4), (0.115, 0.66), (0.17, 0.9), (0.215, 1.08), (0.0, 1.16) }, lo ? 6 : 9, c); k.Rod(foot + d * 0.63f, foot + d * 0.69f, 0.127, st.Darkened(0.4f), lo ? 6 : 9);
            for (int i = 0; i < (lo ? 16 : 96); i++) { float b = (float)r.NextDouble() * Mathf.Tau, q = (float)r.NextDouble(); var o = new Vector3(MathF.Cos(b), 0, MathF.Sin(b)); int kd = i % 4; if (kd == 0) Halm(k, r, foot + d * 0.3f + o * 0.12f, (-d + o * 0.35f).Normalized(), 0.34f, lo ? 0.020f : 0.009f); else if (kd == 1) Halm(k, r, foot + d * (0.1f + q * 0.5f) + o * 0.165f, (d + o * 0.05f).Normalized(), 0.42f, lo ? 0.016f : 0.007f); else Halm(k, r, foot + d * (0.78f + 0.2f * q) + o * 0.15f, (d + o * (0.45f + 0.55f * q)).Normalized(), 0.36f + 0.16f * q, lo ? 0.026f : 0.012f); }
        }
        return k.Build(Mat(0.15f, 0.3f));
    }
    static Mesh Logs() { var k = new MeshKit { Weld = true }; var r = new Random(6); for (int row = 0; row < 6; row++) for (int i = 0; i < 9 - row % 2; i++) { double x = -1.32 + i * 0.33 + row % 2 * 0.165, y = 0.12 + row * 0.205, rr = 0.092 + r.NextDouble() * 0.022, z0 = -0.42 - r.NextDouble() * 0.05, z1 = 0.42 + r.NextDouble() * 0.05; Color bark = new Color(0.12f, 0.085f, 0.06f).Darkened((float)r.NextDouble() * 0.3f), cut = new Color(0.36f, 0.25f, 0.14f).Darkened((float)r.NextDouble() * 0.25f); k.Rod(P(x, z0, y), P(x, z1, y), rr, bark, 9); foreach (int s in new[] { -1, 1 }) { double z = s > 0 ? z1 : z0; k.Lathe(P(x, z, y), new Vector3(0, 0, s), new[] { (rr * 0.92, 0.0), (rr * 0.92, 0.004), (0.0, 0.005) }, 9, cut); k.Lathe(P(x, z, y), new Vector3(0, 0, s), new[] { (rr * 0.45, 0.005), (rr * 0.38, 0.007), (0.0, 0.0075) }, 8, cut.Darkened(0.25f)); } } foreach (int s in new[] { -1, 1 }) foreach (double z in new[] { -0.3, 0.3 }) k.Rod(P(s * 1.5, z, -0.3), P(s * 1.47, z, 1.4), 0.04, new Color(0.17f, 0.105f, 0.06f), 6); return k.Build(Mat(0.3f, 0.4f)); }
    static Mesh Stones() { var k = new MeshKit { Weld = true }; var r = new Random(12); for (int i = 0; i < 34; i++) { double a = r.NextDouble() * 6.28, q = Math.Sqrt(r.NextDouble()) * 1.05, h = Math.Max(0, 0.55 * (1 - q)) + 0.05; float s = 0.14f + (float)r.NextDouble() * 0.17f; int n0 = k.Count; k.Ball(Vector3.Zero, new Vector3(s, s * 0.68f, s * (0.7f + 0.4f * (float)r.NextDouble())), 8, new Color(0.25f, 0.24f, 0.22f).Darkened((float)r.NextDouble() * 0.4f)); k.Transform(n0, new Transform3D(new Basis(new Vector3((float)r.NextDouble() - 0.5f, 1, (float)r.NextDouble() - 0.5f).Normalized(), (float)r.NextDouble() * 6), P(Math.Cos(a) * q, Math.Sin(a) * q, h))); } return k.Build(Mat(0.4f, 0.5f)); }
}
