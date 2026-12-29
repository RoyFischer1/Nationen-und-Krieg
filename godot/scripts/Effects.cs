using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>Mündungsfeuer, Leuchtspuren, Einschläge, Rauch, Brände, Staub; ein Teilchensystem für alles</summary>
public partial class Effects : Node3D
{
    struct Puff { public Vector3 P, V; public float Age, Life, S0, S1, Glow, Rot, Spin, Seed, Drag, Up; public Color C; }
    /// <summary>eine Schaufel Erde fliegt auf den Aufwurf</summary>
    public void Schaufel(Vector3 p, Vector3 d) { if (p.DistanceSquaredTo(Cam!.GlobalPosition) > 90 * 90) return; for (int i = 0; i < 7 && chunks.Count < 440; i++) chunks.Add(new Chunk { P = p + RV(0.10f), V = d * R(1.0f, 1.9f) + RV(0.5f) + Vector3.Up * R(0.2f, 0.9f), Ax = RV(1).Normalized(), S = R(0.02f, 0.06f), Life = R(1.2f, 3) }); for (int i = 0; i < 4; i++) Add(p + RV(0.1f), d * R(0.6f, 1.6f) + RV(0.3f), R(0.4f, 0.8f), 0.08f, 0.30f, Dirt.Lerp(Dust, R(0.1f, 0.5f)), 0, 1.2f, -5, true); }
    struct Streak { public Vector3 A, B; public float T, Dur, W, Len; public Color C; public bool Cont, Last; } struct Chunk { public Vector3 P, V, Ax; public float A, S, Life; /** 0 Erde, 1 Stein, 2 Latte */ public int K; } struct Flash { public Vector3 P, D; public float T, Dur, L, W; public Color C; } struct Spark { public Vector3 P, V; public float Life, Max, W; public Color C; }
    readonly World w; readonly Ground g; readonly UnitsView units; readonly Sound snd; readonly List<Puff> puffs = new(); readonly List<Streak> streaks = new(); readonly List<Chunk> chunks = new(); readonly List<Flash> flashes = new(); readonly List<Spark> sparks = new(); readonly Batch bsh; readonly List<Fx> later = new(); readonly Batch bf, bp, bs, bc, bcs, bcw, bg, craters; readonly OmniLight3D[] lights = new OmniLight3D[16]; int li; readonly Random r = new(7); int craterN = -1; float acc; readonly List<(float d, int i)> order = new(); public Camera3D Cam = null!;
    float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); Vector3 RV(float s) => new(R(-s, s), R(-s, s), R(-s, s));

    public Effects(World world, Ground ground, UnitsView view, Sound sound)
    {
        w = world; g = ground; units = view; snd = sound; w.Events = new();
        var q = new QuadMesh { Size = new Vector2(2, 2) }; q.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/puff.gdshader") }; AddChild(bp = new Batch(q, true, true, false, 1024));
        var fq = new ArrayMesh(); { var ar = new Godot.Collections.Array(); ar.Resize((int)Mesh.ArrayType.Max); ar[(int)Mesh.ArrayType.Vertex] = new[] { new Vector3(-1, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) }; ar[(int)Mesh.ArrayType.TexUV] = new[] { new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0) }; ar[(int)Mesh.ArrayType.Index] = new[] { 0, 1, 2, 0, 2, 3 }; fq.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar); fq.SurfaceSetMaterial(0, new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/flamme.gdshader") }); } AddChild(bf = new Batch(fq, false, true, false, 512));
        var bx = new BoxMesh { Size = Vector3.One }; bx.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/streak.gdshader") }; AddChild(bs = new Batch(bx, true, false, false));
        var k = new MeshKit(); k.Box(-0.5, 0.5, -0.4, 0.4, -0.3, 0.35, new Color(0.10f, 0.07f, 0.045f), 0.15); AddChild(bc = new Batch(k.Build(Ground.Mat(0.01f, 0)), false, false, true)); { var ks = new MeshKit(); ks.Box(-0.5, 0.5, -0.42, 0.42, -0.36, 0.36, new Color(0.21f, 0.20f, 0.18f), 0.1); AddChild(bcs = new Batch(ks.Build(Ground.Mat(0.4f, 0.4f)), false, false, true)); var kw = new MeshKit(); kw.Box(-1.8, 1.8, -0.25, 0.25, -0.09, 0.09, new Color(0.24f, 0.18f, 0.12f), 0.02); AddChild(bcw = new Batch(kw.Build(Ground.Mat(0.25f, 0.5f)), false, false, true)); } var gr = new MeshKit(); gr.Rod(new Vector3(0, -0.14f, 0), new Vector3(0, 0.08f, 0), 0.013, new Color(0.24f, 0.15f, 0.075f), 6); gr.Rod(new Vector3(0, 0.08f, 0), new Vector3(0, 0.17f, 0), 0.035, new Color(0.07f, 0.08f, 0.07f), 8); AddChild(bg = new Batch(gr.Build(Ground.Mat(0.01f, 0)), false, false, false, 8));
        var sh = new MeshKit(); sh.Lathe(Vector3.Zero, Vector3.Right, new[] { (0.0, -0.2), (0.05, -0.2), (0.055, 0.05), (0.035, 0.16), (0.0, 0.24) }, 10, new Color(0.03f, 0.03f, 0.03f)); AddChild(bsh = new Batch(sh.Build(Ground.Mat(0.01f, 0)), false, false, false, 16));
        AddChild(craters = new Batch(Crater(), false, false, false)); for (int i = 0; i < lights.Length; i++) AddChild(lights[i] = new OmniLight3D { LightEnergy = 0, LightColor = new Color(1, 0.68f, 0.35f), OmniRange = 20, Visible = false });
    }
    static Mesh Crater()
    {
        var k = new MeshKit(); Color d = new(0.035f, 0.026f, 0.018f), m = new(0.085f, 0.062f, 0.040f); var rr = new Random(2); const int N = 22; float J(int i) => 0.85f + 0.3f * (float)new Random(i % N * 31 + 5).NextDouble();
        for (int i = 0; i < N; i++) { float a = Mathf.Tau * i / N, b = Mathf.Tau * (i + 1) / N; Vector3 Q(float t, int j, float rad, float h) => new(MathF.Cos(t) * rad * J(j), h, MathF.Sin(t) * rad * J(j)); var ring = new[] { (0.62f, 0.035f), (0.86f, 0.16f), (1.1f, 0.10f), (1.55f, -0.06f) }; k.Tri(new Vector3(0, 0.03f, 0), Q(a, i, 0.62f, 0.035f), Q(b, i + 1, 0.62f, 0.035f), Vector3.Up, d); for (int s = 0; s < 3; s++) k.Quad(Q(a, i, ring[s].Item1, ring[s].Item2), Q(b, i + 1, ring[s].Item1, ring[s].Item2), Q(b, i + 1, ring[s + 1].Item1, ring[s + 1].Item2), Q(a, i, ring[s + 1].Item1, ring[s + 1].Item2), Vector3.Up, s == 0 ? d.Lerp(m, 0.4f) : m); }
        return k.Build(Ground.Mat(0.01f, 0));
    }

    public void Add(Vector3 p, Vector3 v, float life, float s0, float s1, Color c, float glow = 0, float drag = 1.2f, float up = 0, bool rag = false) { if (puffs.Count < 3800) puffs.Add(new Puff { P = p, V = v, Life = life, S0 = s0, S1 = s1, C = c, Glow = glow, Rot = R(0, 6.28f), Spin = R(-0.4f, 0.4f), Seed = R(0, 1) + (rag ? 1.01f : 0), Drag = drag, Up = up }); }
    void Light(Vector3 p, float e, float range) { var l = lights[li++ % lights.Length]; l.Position = p; l.LightEnergy = e; l.OmniRange = range; l.Visible = true; }
    static Color Dirt = new(0.17f, 0.125f, 0.08f, 0.8f), Dust = new(0.40f, 0.33f, 0.235f, 0.4f); static bool dry; /** Erde und Staub des Schauplatzes; in der Wüste zieht jedes Fahrzeug eine Fahne hinter sich her */ public static void Klima(bool d) { dry = d; Dirt = d ? new(0.40f, 0.30f, 0.185f, 0.8f) : new(0.17f, 0.125f, 0.08f, 0.8f); Dust = d ? new(0.66f, 0.54f, 0.375f, 0.4f) : new(0.40f, 0.33f, 0.235f, 0.4f); } static readonly Color SmokeC = new(0.36f, 0.35f, 0.335f, 0.42f), Black = new(0.035f, 0.033f, 0.032f, 0.7f);

    /// <summary>Kamera wackelt umso stärker, je näher es knallt</summary>
    void Shake(Vector3 p, float k) { if (Cam is not RtsCamera c) return; float d = Math.Min(p.DistanceTo(Cam.GlobalPosition), p.DistanceTo(c.Pivot) * 1.3f); k *= Mathf.Clamp(16 / Math.Max(12, d), 0, 1.2f); if (k > 0.02f) c.Shake(k); }
    void Sparks(Vector3 p, Vector3 dir, int n, float v, float spread, Color c, float w = 0.02f) { for (int i = 0; i < n && sparks.Count < 900; i++) { float l = R(0.15f, 0.55f); sparks.Add(new Spark { P = p, V = (dir + RV(spread)).Normalized() * R(0.3f, 1) * v, Life = l, Max = l, W = w, C = c }); } }
    void Jet(Vector3 p, Vector3 d, float l, float w, float dur, Color c) => flashes.Add(new Flash { P = p, D = d, L = l, W = w, Dur = dur, C = c });
    static readonly Color FireC = new(0.42f, 0.13f, 0.02f, 1), Fire = new(5.5f, 2.4f, 0.4f, 1), Hot = new(4.5f, 1.2f, 0.12f, 1);

    /// <summary>Sprenggranate: Blitz, Splitterfunken, Erdfontäne, Staubwalze am Boden, nachziehender Rauch</summary>
    public void Explosion(Vector3 p, float rad, bool ground = true, string mat = "")
    {
        float k = Mathf.Clamp(rad / 14, 0.25f, 1.9f), q = MathF.Sqrt(k); Light(p + Vector3.Up * (0.6f + k), 8 + 14 * k, 12 + 28 * k); Shake(p, 0.35f + 0.75f * k); bool stone = mat == "stone", wood = mat == "wood";
        for (int i = 0; i < 3; i++) { float a = R(0, 6.28f); Jet(p, new Vector3(MathF.Cos(a), R(0.5f, 1.6f), MathF.Sin(a)).Normalized(), 2.6f * k, 0.5f * k, 0.06f, Fire); }
        for (int i = 0; i < 7 + 7 * k; i++) Add(p + RV(0.3f * k) + Vector3.Up * 0.4f * k, RV(5 * k) + Vector3.Up * 3 * k, R(0.10f, 0.28f), 0.5f * k, 2.1f * k, FireC, 0.8f, 5); Sparks(p + Vector3.Up * 0.2f, Vector3.Up * 0.5f, (int)(8 + 18 * k), 26 * q, 1, Hot, 0.022f);
        if (ground)
        {
            // Erde fliegt in Garben: je Strahl schnelle Spitzen und langsamer Fuss
            int J = 7 + (int)(4 * k); for (int j = 0; j < J; j++) { float a = Mathf.Tau * j / J + R(-0.4f, 0.4f), tilt = j % 3 == 0 ? R(0, 0.18f) : R(0.2f, 0.75f), vmax = R(11, 21) * q * (1 - 0.35f * tilt); var dj = new Vector3(MathF.Cos(a) * MathF.Sin(tilt), MathF.Cos(tilt), MathF.Sin(a) * MathF.Sin(tilt)); int m = 5 + (int)(4 * k); for (int i = 0; i < m; i++) { float f = (i + R(0, 1)) / m; Add(p + dj * f * 0.5f * k, dj * vmax * (0.25f + 0.75f * f) + RV(0.5f), R(1.0f, 1.9f), (0.42f - 0.22f * f) * k, R(1.5f, 2.1f) * k * (1.05f - 0.6f * f), new Color(Dirt.Darkened(R(0.05f, 0.4f)), 0.95f), 0, 1.0f, -9.5f, true); } }
            for (int i = 0; i < 10 + 8 * k; i++) { float a = Mathf.Tau * i / (10 + 8 * k) + R(-0.2f, 0.2f), s = R(7, 12) * q; Add(p + new Vector3(MathF.Cos(a), 0.12f, MathF.Sin(a)) * 0.6f * k, new Vector3(MathF.Cos(a) * s, R(0.2f, 0.7f), MathF.Sin(a) * s), R(1.2f, 2.6f), 0.5f * k, R(1.6f, 2.8f) * k, Dust, 0, 3.2f, 0.1f); }
        }
        for (int i = 0; i < 6 + 9 * k; i++) { float a = R(0, 6.28f), s = R(0.5f, 3) * k; Add(p + Vector3.Up * R(0.3f, 2.2f) * k, new Vector3(MathF.Cos(a) * s, R(0.8f, 3.2f) * q, MathF.Sin(a) * s), R(2.5f, 6), 0.7f * k, R(2, 4.2f) * k, stone ? new Color(0.42f, 0.38f, 0.33f, 0.55f) : i % 3 == 0 ? new Color(Black, 0.45f) : Dust.Lerp(SmokeC, R(0, 0.8f)), 0, 1.4f, 0.25f); }
        for (int i = 0; i < 6 + 22 * k && chunks.Count < 420; i++) { float a = R(0, 6.28f), s = R(1.5f, 9) * q; chunks.Add(new Chunk { P = p, V = new Vector3(MathF.Cos(a) * s, R(4, 15) * q, MathF.Sin(a) * s), Ax = RV(1).Normalized(), S = R(0.03f, wood ? 0.24f : 0.13f) * q, Life = R(2, 6) }); }
        if (rad >= 12) g.Blow(p.X, p.Z, rad * 0.22f);
    }
    /// <summary>Kanone: Feuerstrahl, Feuerball vor der Mündung, Rauchwalze, aufgewirbelter Staub</summary>
    void Muzzle(Vector3 p, Vector3 d, float k)
    {
        Light(p + d * (0.4f + k), 5 + 11 * k, 8 + 24 * k); Shake(p, 0.55f * k); var side = d.Cross(Vector3.Up).Normalized(); Jet(p, d, 2.6f * k, 0.42f * k, 0.07f, Fire); Jet(p, (d + side * 0.45f).Normalized(), 1.3f * k, 0.26f * k, 0.05f, Hot); Jet(p, (d - side * 0.45f).Normalized(), 1.3f * k, 0.26f * k, 0.05f, Hot);
        for (int i = 0; i < 6 + 8 * k; i++) { float q = R(0, 1); Add(p + d * q * 2.4f * k + RV(0.12f), d * R(6, 20) * k * (1 - q * 0.5f) + RV(1.5f * k), R(0.05f, 0.13f) + 0.05f * q, 0.12f + 0.22f * k, (0.3f + 0.75f * k) * (0.6f + 0.6f * q), FireC, 0.75f, 7); }; Sparks(p, d, (int)(5 * k) + 2, 22, 0.22f, Hot);
        for (int i = 0; i < 6 + 12 * k; i++) Add(p + d * R(0.4f, 2.2f) * k, d * R(1, 13) * k + RV(0.9f * k), R(1.4f, 3.6f), 0.3f + 0.35f * k, 0.8f + 1.9f * k, new Color(SmokeC.Lightened(R(0, 0.25f)), 0.36f), 0, 3.4f, 0.3f);
        var f = g.At(p.X, p.Z); if (k > 0.45f && p.Y - f.Y < 3.2f) for (int i = 0; i < 8 + 10 * k; i++) { float a = R(-1.5f, 1.5f); var o = d * MathF.Cos(a) + side * MathF.Sin(a); Add(f + d * R(0, 2.5f) + o * R(0.2f, 1.2f) + Vector3.Up * 0.15f, o * R(3, 9) * k + Vector3.Up * R(0.2f, 0.9f), R(1.5f, 3.4f), 0.5f, R(1.5f, 3) * MathF.Sqrt(k), Dust, 0, 2.6f, 0.1f); }
    }
    /// <summary>Mündungsflamme eines Gewehrs oder MGs: kurzer Stern, bei jedem Schuss anders</summary>
    void Small(Vector3 p, Vector3 d, float k, bool mg)
    {
        var side = d.Cross(Vector3.Up).Normalized().Rotated(d, R(0, 3.1f)); float l = R(0.35f, 0.75f) * k; Jet(p, d, l, 0.10f * k, 0.045f, Fire); Jet(p, (d * 0.7f + side).Normalized(), l * 0.45f, 0.06f * k, 0.04f, Hot); Jet(p, (d * 0.7f - side).Normalized(), l * 0.45f, 0.06f * k, 0.04f, Hot); Add(p + d * 0.12f, d * 2, 0.05f, 0.10f * k, 0.24f * k, FireC, 0.9f, 1);
        if (!mg || r.NextDouble() < 0.5) Light(p + d * 0.3f, mg ? 2.6f : 1.7f, mg ? 9 : 6); if (r.NextDouble() < (mg ? 0.45 : 0.9)) Add(p + d * 0.3f, d * R(0.8f, 2.5f) + Vector3.Up * 0.25f, R(0.7f, 1.6f), 0.08f, R(0.35f, 0.6f), new Color(SmokeC, 0.24f), 0, 2.2f, 0.25f);
    }

    static Vector3 V3(double x, double y, double z) => new((float)x, (float)z, (float)y);
    /// <summary>ein Schuss verlässt die Waffe</summary>
    void Round(Fx f)
    {
        var kind = (WK)(int)f.R; if (!units.Shown(f)) { if (kind is WK.Rifle or WK.Smg || kind is WK.Gun or WK.Howitzer or WK.Mortar) snd.At(kind switch { WK.Rifle => "shot", WK.Smg => "smg", WK.Mortar => "mortar", _ => "gun" }, V3(f.X0, f.Y0, f.Z0)); return; }
        var p = V3(f.X0, f.Y0, f.Z0); var d = new Vector3((float)(f.X1 - f.X0), 0, (float)(f.Y1 - f.Y0)).Normalized(); bool big = kind is WK.Gun or WK.Howitzer or WK.Mortar or WK.Auto; if ((f.Hit || kind is WK.Gun or WK.Auto or WK.HeavyMg) && units.Muzzle(f.UnitId, f.Slot, f.Nr) is { } m && m.p.DistanceTo(p) < 7) { p = m.p; if (big || f.Hit) d = m.d; }
        switch (kind)
        {
            case WK.Rifle: Small(p, d, 1, false); snd.At("shot", p); break; case WK.Smg: Small(p, d, 0.8f, true); snd.At("smg", p); break; case WK.AtRifle: Small(p, d, 2.1f, false); for (int i = 0; i < 6; i++) Add(g.At(p.X, p.Z) + d * R(0, 1) + RV(0.4f) + Vector3.Up * 0.1f, d + RV(1) + Vector3.Up * 0.5f, R(0.8f, 1.6f), 0.2f, 0.8f, Dust, 0, 2, 0.1f); snd.At("cannon", p); break;
            case WK.Mg: case WK.HeavyMg: Small(p, d, 1.45f, true); if (f.Hit) units.Kick(f.UnitId, 0, f.Slot, f.Nr); if (r.NextDouble() < 0.7) shells.Add((p - d * 0.6f, d.Cross(Vector3.Up) * R(1, 2.4f) + Vector3.Up * R(1, 2.2f), 0)); if (r.NextDouble() < 0.25) Add(g.At(p.X, p.Z) + d * R(0.2f, 1.2f) + Vector3.Up * 0.08f, d * 1.5f + RV(0.4f), R(0.8f, 1.6f), 0.15f, 0.7f, new Color(Dust, 0.25f), 0, 2, 0.1f); break;
            case WK.Auto: Muzzle(p, d, 0.38f); units.Kick(f.UnitId, 0.12f, f.Slot, f.Nr); break; case WK.Mortar: Jet(p, d, 1.1f, 0.3f, 0.06f, Fire); Light(p, 5, 14); for (int i = 0; i < 9; i++) Add(p, d * R(2, 7) + RV(0.6f), R(1, 2.6f), 0.2f, R(0.7f, 1.5f), SmokeC, i < 2 ? 1 : 0, 2.6f, 0.2f); snd.At("mortar", p); break;
            case WK.Howitzer: Muzzle(p, d, 1.6f); units.Kick(f.UnitId, 1, f.Slot, f.Nr); snd.At("gun", p); break; case WK.Gun: Muzzle(p, d, units.Heavy(f.UnitId) ? 1.25f : 0.85f); units.Kick(f.UnitId, 0.6f, f.Slot, f.Nr); snd.At("gun", p); break;
        }
    }
    readonly List<(Vector3 p, Vector3 v, float t)> shells = new();
    /// <summary>Einschlag je nach Untergrund: Erde spritzt, Stein staubt, Holz splittert, Panzerstahl sprüht Funken</summary>
    void Hit(Fx f)
    {
        var kind = (WK)(int)f.R; var p = V3(f.X0, f.Y0, f.Z0); var n = new Vector3((float)f.X1, (float)f.Z1, (float)f.Y1); bool big = kind is WK.Gun or WK.Howitzer or WK.Mortar, mid = kind is WK.Auto or WK.AtRifle; float k = big ? 1 : mid ? 0.6f : 0.32f; if (Cam.GlobalPosition.DistanceSquaredTo(p) > 420 * 420) return;
        switch (f.Mat)
        {
            case "dirt": p.Y = g.H(p.X, p.Z) + 0.03f; for (int i = 0; i < 4 + 6 * k; i++) Add(p, Vector3.Up * R(1.5f, 5.5f) * MathF.Sqrt(k * 1.6f) + RV(0.5f), R(0.35f, 0.9f), 0.06f + 0.1f * k, 0.28f + 0.6f * k, Dirt.Lerp(Dust, R(0.1f, 0.6f)), 0, 1.4f, -7, true); Add(p + Vector3.Up * 0.15f, Vector3.Up * 0.4f, R(1, 2.2f), 0.15f, 0.6f + 0.8f * k, new Color(Dust, 0.32f), 0, 1.4f, 0.1f); if (r.NextDouble() < 0.4) chunks.Add(new Chunk { P = p, V = RV(1.5f) + Vector3.Up * R(2, 5), Ax = RV(1).Normalized(), S = 0.05f + 0.05f * k, Life = 1.5f }); if (big) snd.At("thud", p); else if (r.NextDouble() < 0.12) snd.At("zing", p); break;
            case "water": for (int i = 0; i < 6 + 8 * k; i++) Add(p, Vector3.Up * R(2, 7) * MathF.Sqrt(k * 1.8f) + RV(0.4f), R(0.4f, 1), 0.08f, 0.3f + 0.7f * k, new Color(0.62f, 0.68f, 0.7f, 0.5f), 0, 1.2f, -8); break;
            case "stone": for (int i = 0; i < 4 + 8 * k; i++) Add(p, (n + RV(0.5f)) * R(0.6f, 3) + Vector3.Up * 0.4f, R(0.5f, 1.8f), 0.08f, 0.35f + 0.9f * k, new Color(0.46f, 0.42f, 0.37f, 0.5f), 0, 2, 0.05f); Sparks(p, n, 3, 9, 0.7f, Hot, 0.012f); for (int i = 0; i < 2 + 8 * k; i++) if (chunks.Count < 420) chunks.Add(new Chunk { P = p, V = (n + RV(0.6f)) * R(1, 4) + Vector3.Up * R(0, 2), Ax = RV(1).Normalized(), S = R(0.02f, 0.06f + 0.1f * k), Life = R(1, 3) }); if (r.NextDouble() < 0.3) snd.At("zing", p); break;
            case "wood": for (int i = 0; i < 3 + 7 * k; i++) if (chunks.Count < 420) chunks.Add(new Chunk { P = p, V = (n + RV(0.8f)) * R(1, 4) + Vector3.Up * R(0, 2.5f), Ax = RV(1).Normalized(), S = R(0.02f, 0.05f + 0.12f * k), Life = R(1, 2.5f) }); for (int i = 0; i < 3; i++) Add(p, n * R(0.4f, 1.6f) + RV(0.3f), R(0.4f, 1), 0.05f, 0.3f + 0.5f * k, new Color(0.36f, 0.27f, 0.17f, 0.4f), 0, 2); if (big) snd.At("thud", p); break;
            case "flesh": for (int i = 0; i < 3 + 4 * k; i++) Add(p, -n * R(0.5f, 2) + RV(0.4f) + Vector3.Up * 0.4f, R(0.25f, 0.55f), 0.04f, R(0.14f, 0.3f), new Color(0.13f, 0.012f, 0.01f, 0.7f), 0, 2, -4); break;
            case "metal": Sparks(p, n, 4 + (int)(10 * k), 11, 0.8f, Hot, 0.014f); Jet(p, n, 0.3f + 0.6f * k, 0.12f, 0.05f, Fire); if (r.NextDouble() < 0.35) snd.At("ping", p); break;
            case "armor": Sparks(p, n, 7 + (int)(26 * k), 14 + 14 * k, 0.8f, Fire, 0.016f + 0.014f * k); Jet(p, n, 0.35f + 0.9f * k, 0.15f + 0.3f * k, 0.06f, Fire); if (big || mid) { Light(p + n * 0.4f, 7 * k, 14); Shake(p, 0.3f * k); for (int i = 0; i < 6; i++) Add(p, n * R(0.5f, 2) + RV(0.6f), R(0.6f, 1.4f), 0.15f, 0.7f * k + 0.2f, SmokeC, 0, 2, 0.2f); snd.At("clang", p); } else if (r.NextDouble() < 0.4) snd.At("ping", p); break;
            case "ricochet": { Sparks(p, n, 12 + (int)(16 * k), 20, 0.6f, Fire, 0.022f); var o = (n * R(0.4f, 1) + new Vector3(R(-1, 1), R(0.2f, 1.2f), R(-1, 1))).Normalized(); streaks.Add(new Streak { A = p, B = p + o * R(40, 110), Dur = 0.35f, W = 0.05f * MathF.Sqrt(k), Len = 7, C = new Color(6, 3.4f, 1.3f, 1), Last = true }); Light(p, 5 * k, 12); snd.At("clang", p); snd.At("zing", p); break; }
            case "pierce": Sparks(p, n, 24 + (int)(30 * k), 20, 0.9f, Fire, 0.03f); Jet(p, n, 1.6f * k + 0.4f, 0.5f * k, 0.09f, Fire); Light(p + n * 0.5f, 12 * k + 2, 20); Shake(p, 0.5f * k); for (int i = 0; i < 5; i++) Add(p, n * R(1, 4) + RV(1), R(0.1f, 0.3f), 0.3f * k, 1.1f * k, FireC, 1.5f, 3); for (int i = 0; i < 9; i++) Add(p, n * R(0.5f, 3) + RV(0.6f) + Vector3.Up * 0.6f, R(1.2f, 3.5f), 0.25f, R(0.9f, 1.8f) * k + 0.2f, new Color(Black, 0.5f), 0, 1.6f, 0.5f); snd.At(big || mid ? "clang" : "ping", p); if (big) snd.At("boom", p); break;
        }
    }
    /// <summary>Flugweg eines Zeitschritts: Leuchtspur hell, übrige Geschosse nur als Hauch</summary>
    void Seg(Fx f)
    {
        var kind = (WK)(int)f.R; var a = V3(f.X0, f.Y0, f.Z0); var b = V3(f.X1, f.Y1, f.Z1); if (a.DistanceSquaredTo(b) < 0.3f) return; if (f.UnitId != 0) { if (w.Get(f.UnitId) is { } u && !units.Visible_(u)) return; if (w.Get(f.UnitId) is { } u2 && (u2.Armored || kind is WK.Gun or WK.Auto or WK.HeavyMg) && units.Muzzle(f.UnitId, f.Slot, f.Nr) is { } m && m.p.DistanceTo(a) < 7) a = m.p; } bool gun = kind == WK.Gun, mid = kind is WK.Auto or WK.AtRifle, tr = f.Hit; bool de = f.Side == Nation.DE;
        var c = gun || mid ? new Color(5.5f, 1.7f, 0.2f, 1) : de ? new Color(4.5f, 2.0f, 0.15f, 1) : new Color(5, 1.0f, 0.12f, 1); streaks.Add(new Streak { A = a, B = b, Dur = 0.05f, W = gun ? 0.085f : mid ? 0.05f : tr ? 0.034f : 0.011f, Len = gun ? 13 : mid ? 11 : tr ? 12 : 9, C = tr ? c : new Color(1.6f, 1.35f, 0.95f, kind == WK.Rifle ? 0.30f : 0.16f), Cont = f.UnitId == 0, Last = f.DefId != null });
        if (gun) { float L = a.DistanceTo(b); var d = (b - a) / L; for (float q = 0; q < L; q += 3.5f) Add(a + d * q, RV(0.2f), R(0.25f, 0.5f), 0.06f, 0.24f, new Color(SmokeC, 0.13f), 0, 1); }
    }
    /// <summary>Durchbruch: Steine oder Latten fliegen in Fahrtrichtung aus der Lücke, Staub quillt nach</summary>
    void Break(Fx f)
    {
        var p = g.At(f.X0, f.Y0); var d = new Vector3((float)f.X1, 0, (float)f.Y1); var go = new Vector3(MathF.Cos((float)f.Heading), 0, MathF.Sin((float)f.Heading)); float v = Math.Clamp((float)f.Z0, 0.5f, 6), hw = (float)f.R; bool wall = f.Mat == "wall", hedge = f.Mat == "hedge"; int n = (int)((wall ? 12 : 9) * Math.Clamp(hw, 0.3f, 2.5f));
        for (int i = 0; i < n && chunks.Count < 460; i++) { float h = R(0.15f, 1.15f); chunks.Add(new Chunk { P = p + d * R(-1, 1) * hw + Vector3.Up * h, V = go * (v * R(0.4f, 1.2f) + h * R(0, 1.4f)) + d * R(-0.8f, 0.8f) + Vector3.Up * R(0.2f, 1.6f), Ax = RV(1).Normalized(), S = wall ? R(0.10f, 0.34f) : R(0.06f, 0.2f), Life = wall ? R(3, 7) : R(2, 5), K = wall ? 1 : hedge ? 0 : 2 }); }
        for (int i = 0; i < 6 + 6 * hw; i++) Add(p + d * R(-1, 1) * hw + Vector3.Up * R(0.2f, 0.9f), go * R(0, 1.5f) + RV(0.7f) + Vector3.Up * 0.4f, R(1.2f, wall ? 4 : 2.4f), 0.35f, wall ? R(1.2f, 2.4f) : R(0.7f, 1.3f), wall ? new Color(0.45f, 0.41f, 0.36f, 0.42f) : hedge ? new Color(0.13f, 0.16f, 0.05f, 0.6f) : Dust, 0, 1.6f, 0.1f, hedge); snd.At("thud", p); if (wall) Shake(p, 0.25f);
    }
    /// <summary>ein Fahrzeug stemmt sich dagegen: Mörtel rieselt, einzelne Steine lösen sich</summary>
    void Strain(Fx f)
    {
        var p = g.At(f.X0, f.Y0); bool st = f.Mat is "wall" or "ruin" or "stones" or "boulder" or "well" or "trough" or "shrine"; for (int i = 0; i < 4; i++) Add(p + RV(0.8f) + Vector3.Up * R(0.6f, 1.1f), Vector3.Down * 0.3f + RV(0.3f), R(0.8f, 1.8f), 0.12f, R(0.4f, 0.9f), st ? new Color(0.45f, 0.41f, 0.36f, 0.4f) : Dust, 0, 1.6f); if (st && r.NextDouble() < 0.3 + f.R) chunks.Add(new Chunk { P = p + RV(0.7f) + Vector3.Up * R(0.7f, 1.2f), V = RV(0.6f), Ax = RV(1).Normalized(), S = R(0.05f, 0.16f), Life = 3, K = 1 }); if (r.NextDouble() < 0.5) snd.At(st ? "zing" : "thud", p);
    }

    public void Update(float dt, float sim)
    {
        double T = w.Time; if (w.Events is { } ev) { foreach (var f in ev) { if (f.T0 > T + 0.001) later.Add(f); else Handle(f); } ev.Clear(); } for (int i = later.Count - 1; i >= 0; i--) if (later[i].T0 <= T) { Handle(later[i]); later.RemoveAt(i); }
        acc += sim; bool tick = acc > 0.05f; if (tick) { acc = Math.Min(acc - 0.05f, 0.05f); Emit(); }
        bp.Clear(); var cp = Cam.GlobalPosition; order.Clear(); Fires(sim, cp);
        for (int i = puffs.Count - 1; i >= 0; i--) { var p = puffs[i]; p.Age += sim; if (p.Age >= p.Life) { puffs[i] = puffs[^1]; puffs.RemoveAt(puffs.Count - 1); continue; } p.V += (Vector3.Up * p.Up + new Vector3(0.55f, 0, -0.18f) * p.Drag * 0.7f - p.V * p.Drag) * Math.Min(sim, 0.1f); p.P += p.V * sim; p.Rot += p.Spin * sim; puffs[i] = p; }
        for (int i = 0; i < puffs.Count; i++) order.Add((-puffs[i].P.DistanceSquaredTo(cp), i)); int own = order.Count; var cl = Clouds(); for (int i = 0; i < cl.Count; i++) order.Add((-cl[i].p.DistanceSquaredTo(cp), -1 - i)); order.Sort((a, b) => a.d.CompareTo(b.d));
        foreach (var (_, i) in order) { if (i >= 0) { var p = puffs[i]; float t = p.Age / p.Life, s = Mathf.Lerp(p.S0, p.S1, 1 - (1 - t) * (1 - t)), al = p.C.A * Math.Min(1, t * 12) * (1 - t) * (p.Glow > 0 ? 1.6f : 1.25f); bp.Add(new Transform3D(Basis.FromScale(Vector3.One * s), p.P), new Color(p.C, Math.Min(1, al)), t, p.Seed, p.Glow * (1 - t), p.Rot); } else { var c = cl[-1 - i]; bp.Add(new Transform3D(Basis.FromScale(Vector3.One * c.s), c.p), c.c, 0, c.seed, 0, c.rot); } } bp.Push();
        bs.Clear(); for (int i = streaks.Count - 1; i >= 0; i--)
        {
            var s = streaks[i]; s.T += Math.Max(sim, 0); streaks[i] = s; float L = s.A.DistanceTo(s.B), at = s.T / s.Dur * L, hd = Math.Min(L, at), tl = at - s.Len; if (!s.Cont) tl = Math.Max(0, tl); if (s.Last ? tl >= L : at >= L) { streaks.RemoveAt(i); continue; } var d = (s.B - s.A) / L; Line(s.A + d * tl, s.A + d * hd, s.W, s.C, cp);
        }
        for (int i = flashes.Count - 1; i >= 0; i--) { var f = flashes[i]; if (f.T >= f.Dur) { flashes.RemoveAt(i); continue; } float q = 1 - 0.6f * f.T / f.Dur; Line(f.P, f.P + f.D * f.L * q, f.W * 0.35f * q, f.C, cp); Line(f.P + f.D * f.L * 0.12f, f.P + f.D * f.L * 0.6f * q, f.W * q, f.C, cp); f.T += Math.Max(dt * 0.25f, sim); flashes[i] = f; }
        for (int i = sparks.Count - 1; i >= 0; i--) { var k = sparks[i]; k.Life -= sim; if (k.Life <= 0) { sparks[i] = sparks[^1]; sparks.RemoveAt(sparks.Count - 1); continue; } k.V += (Vector3.Down * 9.8f - k.V * 1.8f) * sim; k.P += k.V * sim; if (k.P.Y < g.H(k.P.X, k.P.Z)) k.V = new Vector3(k.V.X * 0.5f, Math.Abs(k.V.Y) * 0.35f, k.V.Z * 0.5f); sparks[i] = k; Line(k.P - k.V * 0.022f, k.P, k.W, new Color(k.C, k.Life / k.Max), cp); } bs.Push();
        float al2 = Alpha; bsh.Clear(); foreach (var s in w.Shots) if (s.Kind is WK.Howitzer or WK.Mortar) { var p = V3(s.PX + (s.X - s.PX) * al2, s.PY + (s.Y - s.PY) * al2, s.PZ + (s.Z - s.PZ) * al2); if (p.DistanceSquaredTo(cp) > 300 * 300) continue; var d = new Vector3((float)s.VX, (float)s.VZ, (float)s.VY).Normalized(); var x = d.Cross(Vector3.Right).Normalized(); float z = s.Kind == WK.Howitzer ? 1.3f : 1; bsh.Add(new Transform3D(new Basis(d * z, x * z, d.Cross(x) * z), p)); }
        for (int i = shells.Count - 1; i >= 0; i--) { var (p, v, t) = shells[i]; t += sim; if (t > 1.2f) { shells.RemoveAt(i); continue; } if (p.Y > g.H(p.X, p.Z) + 0.02f) { v.Y -= 9.8f * sim; p += v * sim; } shells[i] = (p, v, t); if (p.DistanceSquaredTo(cp) < 50 * 50) bsh.Add(new Transform3D(new Basis(Vector3.Up, t * 12).Scaled(Vector3.One * 0.13f), p)); } bsh.Push();
        bc.Clear(); bcs.Clear(); bcw.Clear(); for (int i = chunks.Count - 1; i >= 0; i--) { var c = chunks[i]; c.Life -= sim; if (c.Life <= 0) { chunks.RemoveAt(i); continue; } float gh = g.H(c.P.X, c.P.Z); if (c.V != Vector3.Zero) { c.V.Y -= 9.8f * sim; c.P += c.V * sim; c.A += sim * 9; if (c.P.Y < gh) { c.P.Y = gh; c.V = c.V.Y < -3 ? new Vector3(c.V.X * 0.3f, -c.V.Y * 0.2f, c.V.Z * 0.3f) : Vector3.Zero; } } chunks[i] = c; (c.K == 1 ? bcs : c.K == 2 ? bcw : bc).Add(new Transform3D(new Basis(c.Ax, c.A).Scaled(Vector3.One * c.S * Math.Min(1, c.Life)), c.P)); } bc.Push(); bcs.Push(); bcw.Push();
        bg.Clear(); foreach (var q in w.Grenades) { float t = Mathf.Clamp((float)((T - q.T0) / q.Dur), 0, 1); var a = g.At(q.X0, q.Y0) + Vector3.Up * 1.7f; var p = a.Lerp(g.At(q.X1, q.Y1), t); p.Y += 4 * t * (1 - t) * (0.6f + a.DistanceTo(g.At(q.X1, q.Y1)) * 0.18f); bg.Add(new Transform3D(new Basis(Vector3.Back, t * 14), p)); } bg.Push();
        foreach (var l in lights) if (l.Visible) { l.LightEnergy -= (18 + l.LightEnergy * 9) * Math.Max(dt, 0.001f); if (l.LightEnergy <= 0) l.Visible = false; }
    }
    public float Alpha = 1;
    void Line(Vector3 a, Vector3 b, float wd, Color c, Vector3 cp) { float L = a.DistanceTo(b); if (L < 0.01f) return; var d = (b - a) / L; var m = (a + b) / 2; wd *= Math.Max(1, m.DistanceTo(cp) / 45); var x = d.Cross(cp - m); if (x.LengthSquared() < 1e-6f) return; x = x.Normalized(); bs.Add(new Transform3D(new Basis(d * L, x * wd, d.Cross(x) * wd), m), c); }
    void Handle(Fx f)
    {
        switch (f.Kind)
        {
            case "round": Round(f); break; case "seg": Seg(f); break; case "hit": Hit(f); break; case "break": Break(f); break; case "strain": Strain(f); break; case "whistle": snd.At("whistle", g.At(f.X0, f.Y0)); break;
            case "burst": if ((int)f.R < 4) snd.Burst((int)f.R, (int)f.Dur, g.At(f.X0, f.Y0) + Vector3.Up); break;
            case "tracer": break; case "flame": jets.Add(new FlameJet { F = f }); snd.At("flamme", g.At(f.X0, f.Y0) + Vector3.Up); break;
            case "boom": { var p = V3(f.X0, f.Y0, f.Z0); if (f.Z0 == 0) p = g.At(f.X0, f.Y0); float gh = g.H(p.X, p.Z); Explosion(p, (float)f.R, p.Y < gh + 1.2f, f.Mat); snd.At(f.R >= 20 ? "big" : f.R >= 8 ? "boom" : "cannon", p); break; }
            case "wall": { var p = g.At(f.X0, f.Y0) + Vector3.Up * 1.3f; bool st = f.Mat == "stone"; float rr = (float)f.R; for (int i = 0; i < 16 + 10 * rr && chunks.Count < 460; i++) chunks.Add(new Chunk { P = p + RV(rr * 0.7f), V = RV(3.5f) + Vector3.Up * R(0, 4), Ax = RV(1).Normalized(), S = st ? R(0.08f, 0.32f) : R(0.05f, 0.24f), Life = R(5, 16), K = st ? 1 : 2 }); for (int i = 0; i < 16; i++) Add(p + RV(rr * 0.8f), RV(1.8f) + Vector3.Up * 0.4f, R(2, 5), 0.6f, R(1.8f, 3.6f), st ? new Color(0.46f, 0.42f, 0.37f, 0.5f) : new Color(0.33f, 0.27f, 0.20f, 0.42f), 0, 1.5f, 0.08f); snd.At("thud", p); break; }
            case "prop": { var p = g.At(f.X0, f.Y0) + Vector3.Up * 0.7f; bool str = f.Mat is "stack" or "shock"; for (int i = 0; i < (str ? 26 : 14); i++) Add(p + RV((float)f.R * 0.6f), RV(3) + Vector3.Up * R(0.5f, 4), R(1, 3), 0.12f, R(0.4f, 1.1f), str ? new Color(0.42f, 0.33f, 0.16f, 0.6f) : f.Mat == "bush" ? new Color(0.13f, 0.15f, 0.05f, 0.6f) : f.Mat is "mound" or "dung" or "sack" ? new Color(0.20f, 0.15f, 0.10f, 0.6f) : new Color(0.27f, 0.21f, 0.15f, 0.6f), 0, 1.6f, -2, true); break; }
            case "tow": { var p = g.At(f.X0, f.Y0) + Vector3.Up; if (f.Hit) { Explosion(p, 9, false); snd.At("boom", p); } break; }
            case "crater": g.Scorch(f.X0, f.Y0, f.R * 1.9 + 0.8, 0.65f); break;
            case "wreck": { var p = g.At(f.X0, f.Y0) + Vector3.Up; Explosion(p, f.Z0 > 0 ? 24 : 14, false); if (f.Z0 > 0) { Sparks(p, Vector3.Up, 60, 24, 0.7f, Fire, 0.04f); for (int i = 0; i < 3; i++) Jet(p, Vector3.Up + RV(0.3f), 5, 0.9f, 0.12f, Fire); } for (int i = 0; i < 14; i++) Add(p + RV(1), RV(1.5f) + Vector3.Up * R(2, 5), R(0.5f, 1.3f), 0.6f, 2.2f, Black, 1, 1.4f, 1); snd.At("big", p); g.Scorch(f.X0, f.Y0, 5, 0.6f); break; }
        }
    }
    // ------------------------------------------------------------ Feuer
    /// <summary>eine Flammenzunge am Boden, auf einem Dach oder Wrack</summary>
    struct Tongue { public Vector3 P, Lean; public float Age, Life, W, H, Seed, K; }
    /// <summary>brennendes Öl im Flug</summary>
    struct Drop { public Vector3 P, V; public float Age, Life, S, Seed; public bool Fire; }
    class FlameJet { public Fx F = null!; public float Age, Left; }
    readonly List<Tongue> tongues = new(); readonly List<Drop> drops = new(); readonly List<FlameJet> jets = new(); readonly List<(Vector3 p, float left, float r)> pools = new();
    public void Flame(Vector3 p, float w0, float h0, float life, float k = 1) { if (tongues.Count < 700) tongues.Add(new Tongue { P = p, Lean = new Vector3(R(-0.10f, 0.22f), 0, R(-0.16f, 0.10f)), Life = life, W = w0, H = h0, Seed = R(0, 1), K = k }); }
    void Smoke_(Vector3 p, float s, float life, float a = 0.5f) => Add(p, Vector3.Up * R(1.6f, 2.8f) + RV(0.4f), life, s * 0.4f, s, new Color(0.030f, 0.027f, 0.025f, a), 0, 0.55f, 0.9f);
    /// <summary>Strahl des Flammenwerfers: Öl fliegt im Bogen, fächert auf, tropft und brennt dort weiter, wo es aufkommt</summary>
    void Fires(float sim, Vector3 cp)
    {
        for (int i = jets.Count - 1; i >= 0; i--)
        {
            var j = jets[i]; var f = j.F; j.Age += sim; float dur = (float)f.Dur; if (j.Age > dur) { jets.RemoveAt(i); continue; }
            var from = g.At(f.X0, f.Y0) + Vector3.Up * 1.12f; if (w.Get(f.UnitId) is { } u) { if (units.Muzzle(u.Id) is { } mz && u.Armored) from = mz.p; else if (u.Men.Find(m => m.Id == f.Nr) is { } m) from = g.At(m.X, m.Y) + Vector3.Up * (m.Prone ? 0.35f : m.Kneel ? 0.95f : 1.18f); } var to = g.At(f.X1, f.Y1) + Vector3.Up * 0.5f; var dv = to - from; float dist = Math.Max(3, new Vector2(dv.X, dv.Z).Length()); var dir = dv / dv.Length(); if (!(w.Get(f.UnitId)?.Armored ?? false)) from += dir * 0.75f;
            // Fahrt so, dass der Strahl nach T am Ziel ist; er wandert dabei leicht hin und her
            float v = 24 + dist * 0.25f, tf = dist / v, sweep = MathF.Sin(j.Age * 4.2f + f.UnitId) * 0.055f; j.Left += sim * 80; while (j.Left > 1) { j.Left -= 1; var d2 = dir.Rotated(Vector3.Up, sweep + R(-0.018f, 0.018f)); var vel = new Vector3(d2.X, 0, d2.Z).Normalized() * v * R(0.86f, 1.08f); vel.Y = dv.Y / tf + 4.9f * tf + R(-0.7f, 0.7f); if (drops.Count < 520) drops.Add(new Drop { P = from + vel * R(0, 0.012f), V = vel, Life = tf * 1.25f + 0.25f, S = R(0.8f, 1.25f) * (f.R > 1.2 ? 1.25f : 1), Seed = R(0, 1), Fire = r.NextDouble() < 0.30 }); }
            if (r.NextDouble() < sim * 14) Light(from.Lerp(to, R(0.45f, 0.95f)), 7, 20); if (r.NextDouble() < sim * 26) Sparks(from.Lerp(to, R(0.2f, 0.9f)), Vector3.Down * 0.3f + dir * 0.4f, 2, 5, 0.5f, Hot, 0.018f); Flame(from, 0.09f, 0.30f, 0.12f, 1.2f);
        }
        for (int i = drops.Count - 1; i >= 0; i--)
        {
            var d = drops[i]; d.Age += sim; d.V += Vector3.Down * 9.8f * sim; d.V *= 1 - 0.55f * sim; d.P += d.V * sim; float gh = g.H(d.P.X, d.P.Z); bool hit = d.P.Y < gh + 0.05f || d.Age >= d.Life;
            if (hit) { if (d.P.Y < gh + 1.4f) { d.P.Y = gh; if (d.Fire) { pools.Add((d.P, R(3.5f, 8), R(0.35f, 0.9f))); if (r.NextDouble() < 0.4) g.Scorch(d.P.X, d.P.Z, R(0.8f, 1.6f), 0.35f); } Flame(d.P + RV(0.3f) * new Vector3(1, 0, 1), R(0.4f, 0.9f), R(0.9f, 2.1f), R(0.35f, 0.8f), 1.1f); if (r.NextDouble() < 0.35) Smoke_(d.P + Vector3.Up * 1.5f, R(1.4f, 2.8f), R(2, 4.5f), 0.42f); } drops[i] = drops[^1]; drops.RemoveAt(drops.Count - 1); continue; } if (d.Age > d.Life * 0.45f && r.NextDouble() < sim * 1.6) Smoke_(d.P + Vector3.Up * 0.5f, R(1.2f, 2.6f), R(1.8f, 4), 0.40f); drops[i] = d;
        }
        for (int i = pools.Count - 1; i >= 0; i--) { var (p, left, rr) = pools[i]; left -= sim; if (left <= 0) { pools.RemoveAt(i); continue; } pools[i] = (p, left, rr); float k = Math.Min(1, left / 2.5f); if (r.NextDouble() < sim * 5.5) Flame(p + new Vector3(R(-rr, rr), -0.03f, R(-rr, rr)) * 0.7f, R(0.22f, 0.48f) * (0.5f + 0.5f * k), R(0.45f, 1.25f) * (0.4f + 0.6f * k), R(0.45f, 0.95f), 0.95f); if (r.NextDouble() < sim * 0.55) Smoke_(p + Vector3.Up * 0.8f, R(0.8f, 1.7f), R(2, 4), 0.30f); } while (pools.Count > 90) pools.RemoveAt(0);
        bf.Clear(); for (int i = tongues.Count - 1; i >= 0; i--) { var q = tongues[i]; q.Age += sim; if (q.Age >= q.Life) { tongues[i] = tongues[^1]; tongues.RemoveAt(tongues.Count - 1); continue; } tongues[i] = q; if (q.P.DistanceSquaredTo(cp) > 420 * 420) continue; float gr = Math.Min(1, 0.45f + q.Age / q.Life * 1.2f); bf.Add(new Transform3D(new Basis(new Vector3(q.W, 0, 0), (Vector3.Up + q.Lean) * q.H * gr, Vector3.Back), q.P), default, q.Age / q.Life, q.Seed, q.K, 0); }
        foreach (var d in drops) { float t = d.Age / d.Life, s = (0.07f + 1.15f * MathF.Pow(t, 1.15f)) * d.S; var ax = d.V.Normalized() * (0.65f + 2.1f * t) * (0.8f + 0.4f * d.Seed); bf.Add(new Transform3D(new Basis(new Vector3(s, 0, 0), ax, Vector3.Back), d.P - ax * 0.5f), default, Mathf.Lerp(0.10f, 0.78f, t), d.Seed, 1.15f - 0.30f * t, 1); } bf.Push();
    }
    void Emit()
    {
        double T = w.Time; var cp = Cam.GlobalPosition;
        foreach (var h in w.Map.Houses) { if (h.Fire <= 0.02) continue; double e = h.Ruin ? 0.6 : 3; int n = h.Ruin ? 1 : 1 + (int)(h.Fire * 3); if (r.NextDouble() > h.Fire + 0.25) continue; float ca = MathF.Cos((float)h.A), sa = MathF.Sin((float)h.A); for (int i = 0; i < n; i++) { float lx = R(-0.5f, 0.5f) * (float)h.W, lz = R(-0.5f, 0.5f) * (float)h.H; var p = g.At(h.X + lx * ca - lz * sa, h.Y + lx * sa + lz * ca) + Vector3.Up * ((float)e + (h.Ruin ? 0 : (1 - 2 * Math.Abs(lz) / (float)h.H) * (float)h.H * 0.4f)); { float big = 0.5f + 0.5f * (float)h.Fire; Flame(p - Vector3.Up * 0.5f, R(0.9f, 1.9f) * big, R(1.8f, 4.2f) * big, R(0.8f, 1.6f)); for (int q = 0; q < 2; q++) Flame(p + new Vector3(R(-0.9f, 0.9f), -0.4f, R(-0.9f, 0.9f)), R(0.35f, 0.8f), R(0.7f, 1.8f), R(0.5f, 1)); } if (r.NextDouble() < 0.25) Sparks(p + Vector3.Up, Vector3.Up, 1, 4, 0.5f, Hot, 0.014f); if (r.NextDouble() < 0.35) Add(p + Vector3.Up * 1.4f, Vector3.Up * 2 + RV(0.4f), R(4, 9), 0.8f, R(3, 5.5f), new Color(Black, 0.55f), 0, 0.5f, 0.9f); } if (r.NextDouble() < 0.02) Light(g.At(h.X, h.Y) + Vector3.Up * 5, 3, 22); }
        foreach (var f in w.FxList) if (f.Kind == "wreck") { double age = T - f.T0; if (age > 200 || r.NextDouble() > 0.55 - age * 0.002) continue; var p = g.At(f.X0, f.Y0) + new Vector3(R(-1, 1), 1.5f, R(-0.6f, 0.6f)); if (age < 70) { float ab = 1 - (float)age / 90; Flame(p - Vector3.Up * 0.2f, R(0.3f, 0.75f) * ab, R(0.8f, 2.2f) * ab, R(0.45f, 0.95f)); if (r.NextDouble() < 0.4) Flame(p + RV(0.4f), R(0.2f, 0.4f), R(0.5f, 1.1f) * ab, R(0.3f, 0.6f)); } Add(p + Vector3.Up * 0.5f, Vector3.Up * 1.8f + RV(0.3f), R(4, 8), 0.5f, R(2, 4), new Color(Black, 0.5f), 0, 0.5f, 0.8f); }
        foreach (var u in w.Units) if (u.Burn > 0 && units.Visible_(u)) { var p = g.At(u.X - Math.Cos(u.Heading) * 1.6, u.Y - Math.Sin(u.Heading) * 1.6) + Vector3.Up * 1.4f; for (int i = 0; i < 2; i++) if (r.NextDouble() < 0.5) Flame(p + RV(0.35f), R(0.25f, 0.6f), R(0.7f, 1.9f), R(0.4f, 0.8f)); Add(p + Vector3.Up * 0.6f, Vector3.Up * 2 + RV(0.3f), R(3, 6), 0.5f, R(1.6f, 3), new Color(Black, 0.55f), 0, 0.6f, 0.9f); }
        units.Dust(this, cp);
    }
    public void Trail(Vector3 p, float k, bool exhaust) { if (exhaust) Add(p, new Vector3(R(-0.2f, 0.2f), 0.7f, R(-0.2f, 0.2f)), R(0.8f, 1.6f), 0.12f, 0.6f, new Color(0.12f, 0.12f, 0.125f, 0.22f + 0.2f * k), 0, 1.2f, 0.4f); else Add(p, new Vector3(R(-0.5f, 0.5f), R(0.3f, 0.8f), R(-0.5f, 0.5f)), R(1.2f, 2.8f), 0.35f, 0.9f + 1.1f * k, new Color(Dust, 0.12f + 0.22f * k), 0, 1.3f, 0.12f); if (dry && !exhaust && r.NextDouble() < 0.35 + 0.5 * k) Add(p + Vector3.Up * 0.2f, new Vector3(R(-0.5f, 0.5f), R(0.4f, 1.0f), R(-0.5f, 0.5f)), R(3, 6.5f), 0.7f, 2.2f + 2.6f * k, new Color(Dust, 0.10f + 0.15f * k), 0, 1.0f, 0.10f); }

    /// <summary>Wolken der Simulation (Nebel, Einschlagstaub, Brandrauch): stehen genau dort, wo sie die Sicht nehmen</summary>
    readonly List<(Vector3 p, float s, Color c, float seed, float rot)> clouds = new();
    List<(Vector3 p, float s, Color c, float seed, float rot)> Clouds()
    {
        clouds.Clear(); int si = 0; foreach (var s in w.Smokes)
        {
            si++; if (w.SmokeNow(s) is not { } n || n.d < 0.03 || s.Kind == "fire") continue; bool gr = s.Kind == "grenade"; int m = gr ? 22 : 7; float rad = (float)n.r; var gen = new Random((int)(s.T0 * 100) * 31 + (int)s.X); float G() => (float)gen.NextDouble(); var c = gr ? new Color(0.50f, 0.50f, 0.485f) : new Color(0.40f, 0.34f, 0.255f); float al = (float)Math.Min(1, n.d) * (gr ? 0.7f : 0.34f), t = (float)(w.Time - s.T0);
            for (int i = 0; i < m; i++) { float a = G() * 6.28f, q = MathF.Sqrt(G()) * rad * 0.8f, y = (0.25f + G() * 0.9f) * Math.Min(rad * 0.45f, 4.2f), sd = G(); clouds.Add((g.At(n.x + MathF.Cos(a) * q, n.y + MathF.Sin(a) * q) + Vector3.Up * (y + MathF.Sin(t * 0.3f + i) * 0.2f), rad * (0.34f + 0.2f * G()), new Color(c.Lightened(sd * 0.1f), al), sd, a + t * (sd - 0.5f) * 0.15f)); }
        }
        return clouds;
    }
}
