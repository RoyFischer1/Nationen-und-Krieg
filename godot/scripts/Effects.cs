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
    struct Streak { public Vector3 A, B; public float T, Dur, W, Len; public Color C; } struct Chunk { public Vector3 P, V, Ax; public float A, S, Life; }
    readonly World w; readonly Ground g; readonly UnitsView units; readonly Sound snd; readonly List<Puff> puffs = new(); readonly List<Streak> streaks = new(); readonly List<Chunk> chunks = new(); readonly List<Fx> later = new(); readonly Batch bp, bs, bc, bg, craters; readonly OmniLight3D[] lights = new OmniLight3D[10]; int li; readonly Random r = new(7); int craterN = -1; float acc; readonly List<(float d, int i)> order = new(); public Camera3D Cam = null!;
    float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); Vector3 RV(float s) => new(R(-s, s), R(-s, s), R(-s, s));

    public Effects(World world, Ground ground, UnitsView view, Sound sound)
    {
        w = world; g = ground; units = view; snd = sound; w.Events = new();
        var q = new QuadMesh { Size = new Vector2(2, 2) }; q.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/puff.gdshader") }; AddChild(bp = new Batch(q, true, true, false, 1024));
        var bx = new BoxMesh { Size = Vector3.One }; bx.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/streak.gdshader") }; AddChild(bs = new Batch(bx, true, false, false));
        var k = new MeshKit(); k.Box(-0.5, 0.5, -0.4, 0.4, -0.3, 0.35, new Color(0.10f, 0.07f, 0.045f), 0.15); AddChild(bc = new Batch(k.Build(Ground.Mat(0.01f, 0)), false, false, true)); var gr = new MeshKit(); gr.Rod(new Vector3(0, -0.14f, 0), new Vector3(0, 0.08f, 0), 0.013, new Color(0.24f, 0.15f, 0.075f), 6); gr.Rod(new Vector3(0, 0.08f, 0), new Vector3(0, 0.17f, 0), 0.035, new Color(0.07f, 0.08f, 0.07f), 8); AddChild(bg = new Batch(gr.Build(Ground.Mat(0.01f, 0)), false, false, false, 8));
        AddChild(craters = new Batch(Crater(), false, false, false)); for (int i = 0; i < lights.Length; i++) AddChild(lights[i] = new OmniLight3D { LightEnergy = 0, LightColor = new Color(1, 0.68f, 0.35f), OmniRange = 20, Visible = false });
    }
    static Mesh Crater()
    {
        var k = new MeshKit(); Color d = new(0.05f, 0.036f, 0.024f), m = new(0.13f, 0.09f, 0.055f); var rr = new Random(2); const int N = 22; float J(int i) => 0.85f + 0.3f * (float)new Random(i % N * 31 + 5).NextDouble();
        for (int i = 0; i < N; i++) { float a = Mathf.Tau * i / N, b = Mathf.Tau * (i + 1) / N; Vector3 Q(float t, int j, float rad, float h) => new(MathF.Cos(t) * rad * J(j), h, MathF.Sin(t) * rad * J(j)); var ring = new[] { (0.62f, 0.035f), (0.86f, 0.16f), (1.1f, 0.10f), (1.55f, -0.06f) }; k.Tri(new Vector3(0, 0.03f, 0), Q(a, i, 0.62f, 0.035f), Q(b, i + 1, 0.62f, 0.035f), Vector3.Up, d); for (int s = 0; s < 3; s++) k.Quad(Q(a, i, ring[s].Item1, ring[s].Item2), Q(b, i + 1, ring[s].Item1, ring[s].Item2), Q(b, i + 1, ring[s + 1].Item1, ring[s + 1].Item2), Q(a, i, ring[s + 1].Item1, ring[s + 1].Item2), Vector3.Up, s == 0 ? d.Lerp(m, 0.4f) : m); }
        return k.Build(Ground.Mat(0.01f, 0));
    }

    public void Add(Vector3 p, Vector3 v, float life, float s0, float s1, Color c, float glow = 0, float drag = 1.2f, float up = 0) { if (puffs.Count < 3800) puffs.Add(new Puff { P = p, V = v, Life = life, S0 = s0, S1 = s1, C = c, Glow = glow, Rot = R(0, 6.28f), Spin = R(-0.4f, 0.4f), Seed = R(0, 1), Drag = drag, Up = up }); }
    void Light(Vector3 p, float e, float range) { var l = lights[li++ % lights.Length]; l.Position = p; l.LightEnergy = e; l.OmniRange = range; l.Visible = true; }
    static readonly Color Dirt = new(0.17f, 0.125f, 0.08f, 0.8f), Dust = new(0.40f, 0.33f, 0.235f, 0.4f), SmokeC = new(0.36f, 0.35f, 0.335f, 0.42f), Black = new(0.035f, 0.033f, 0.032f, 0.7f);

    public void Explosion(Vector3 p, float rad, bool ground = true)
    {
        float k = Mathf.Clamp(rad / 14, 0.25f, 1.5f); Light(p + Vector3.Up * (0.6f + k), 5 + 9 * k, 9 + 22 * k);
        for (int i = 0; i < 5 + 5 * k; i++) Add(p + RV(0.3f * k) + Vector3.Up * 0.4f * k, RV(3 * k) + Vector3.Up * 2 * k, R(0.12f, 0.3f), 0.4f * k, 1.7f * k, Colors.White, 1.2f, 4);
        if (ground) for (int i = 0; i < 8 + 14 * k; i++) { float a = R(0, 6.28f), s = R(0.5f, 2.6f) * k; Add(p + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * 0.3f * k, new Vector3(MathF.Cos(a) * s, R(4, 13) * k, MathF.Sin(a) * s), R(0.8f, 1.7f), 0.3f * k, R(1.0f, 2.1f) * k, Dirt.Lightened(R(0, 0.12f)), 0, 1.4f, -7); }
        for (int i = 0; i < 6 + 8 * k; i++) { float a = R(0, 6.28f), s = R(1, 5) * k; Add(p + Vector3.Up * 0.3f, new Vector3(MathF.Cos(a) * s, R(0.4f, 1.6f), MathF.Sin(a) * s), R(2, 4.5f), 0.6f * k, R(2, 3.8f) * k, Dust.Lerp(SmokeC, R(0, 0.6f)), 0, 1.6f, 0.15f); }
        for (int i = 0; i < 4 + 16 * k && chunks.Count < 300; i++) { float a = R(0, 6.28f), s = R(1.5f, 7) * MathF.Sqrt(k); chunks.Add(new Chunk { P = p, V = new Vector3(MathF.Cos(a) * s, R(4, 12) * MathF.Sqrt(k), MathF.Sin(a) * s), Ax = RV(1).Normalized(), S = R(0.05f, 0.22f) * MathF.Sqrt(k), Life = R(2, 5) }); }
    }
    void Muzzle(Vector3 p, Vector3 d, float k) { Light(p + d * 0.4f, 3 + 6 * k, 6 + 16 * k); for (int i = 0; i < 3 + 4 * k; i++) Add(p + d * R(0, 0.8f) * k, d * R(1, 5) * k, R(0.05f, 0.11f), 0.12f + 0.3f * k, 0.2f + 0.7f * k, Colors.White, 1.4f, 3); for (int i = 0; i < 3 + 9 * k; i++) Add(p + d * R(0.2f, 1) * k, d * R(1, 7) * k + RV(0.6f * k), R(0.9f, 2.4f), 0.2f + 0.3f * k, 0.6f + 1.5f * k, SmokeC, 0, 2.6f, 0.25f); if (k > 0.6f) { var f = g.At(p.X, p.Z); for (int i = 0; i < 9; i++) Add(f + d * R(0, 3) + RV(1) * new Vector3(1, 0.1f, 1), d * R(0.5f, 3) + RV(1) + Vector3.Up * 0.4f, R(1.5f, 3), 0.5f, R(1.5f, 2.8f), Dust, 0, 1.6f, 0.1f); } }

    void Shot(Fx f)
    {
        bool big = f.R > 1; Vector3 a; if (f.UnitId != 0 && units.Muzzle(f.UnitId, big) is { } m) a = m.p; else a = new Vector3((float)f.X0, g.Stand((float)f.X0, (float)f.Y0) + R(0.4f, 1.25f), (float)f.Y0); var b = new Vector3((float)f.X1, g.Stand((float)f.X1, (float)f.Y1) + (f.Hit ? R(0.5f, 1.3f) : R(0, 0.8f)), (float)f.Y1); float L = a.DistanceTo(b); if (L < 0.5f) return; var d = (b - a) / L; if (!units.Shown(f)) a = b - d * Math.Min(L, 30);
        streaks.Add(new Streak { A = a + d * 0.7f, B = b, Dur = Math.Max(0.03f, L / (big ? 420 : 560)), W = big ? 0.05f : 0.016f, Len = big ? 9 : 7, C = big ? new Color(6, 3.6f, 1.6f, 1) : new Color(3.4f, 2.4f, 1.1f, r.NextDouble() < 0.3 ? 0.9f : 0.22f) }); snd.At(big ? "cannon" : "shot", a);
        if (big) { Muzzle(a, d, 0.55f); units.Kick(f.UnitId, 0.3f); if (!f.Hit) for (int i = 0; i < 6; i++) Add(b, RV(1) + Vector3.Up * R(1, 4), R(0.6f, 1.4f), 0.2f, 0.9f, Dirt, 0, 1.5f, -4); }
        else { for (int i = 0; i < 2; i++) Add(a + d * 0.75f, d, R(0.04f, 0.07f), 0.06f, 0.17f, Colors.White, 1.1f, 1); Add(a + d * 0.8f, d * 1.2f + Vector3.Up * 0.2f, R(0.5f, 1), 0.07f, 0.35f, new Color(SmokeC, 0.22f), 0, 2.5f, 0.2f); if (r.NextDouble() < 0.7) for (int i = 0; i < 2; i++) Add(new Vector3(b.X, g.H(b.X, b.Z) + 0.05f, b.Z), Vector3.Up * R(0.8f, 2.4f) + RV(0.3f), R(0.3f, 0.8f), 0.05f, 0.35f, new Color(Dirt, 0.6f), 0, 1.5f, -3); }
    }

    public void Update(float dt, float sim)
    {
        double T = w.Time; if (w.Events is { } ev) { foreach (var f in ev) { if (f.T0 > T + 0.001) later.Add(f); else Handle(f); } ev.Clear(); } for (int i = later.Count - 1; i >= 0; i--) if (later[i].T0 <= T) { Handle(later[i]); later.RemoveAt(i); }
        acc += sim; bool tick = acc > 0.05f; if (tick) { acc = Math.Min(acc - 0.05f, 0.05f); Emit(); }
        bp.Clear(); var cp = Cam.GlobalPosition; order.Clear();
        for (int i = puffs.Count - 1; i >= 0; i--) { var p = puffs[i]; p.Age += sim; if (p.Age >= p.Life) { puffs[i] = puffs[^1]; puffs.RemoveAt(puffs.Count - 1); continue; } p.V += (Vector3.Up * p.Up + new Vector3(0.55f, 0, -0.18f) * p.Drag * 0.7f - p.V * p.Drag) * Math.Min(sim, 0.1f); p.P += p.V * sim; p.Rot += p.Spin * sim; puffs[i] = p; }
        for (int i = 0; i < puffs.Count; i++) order.Add((-puffs[i].P.DistanceSquaredTo(cp), i)); int own = order.Count; var cl = Clouds(); for (int i = 0; i < cl.Count; i++) order.Add((-cl[i].p.DistanceSquaredTo(cp), -1 - i)); order.Sort((a, b) => a.d.CompareTo(b.d));
        foreach (var (_, i) in order) { if (i >= 0) { var p = puffs[i]; float t = p.Age / p.Life, s = Mathf.Lerp(p.S0, p.S1, 1 - (1 - t) * (1 - t)), al = p.C.A * Math.Min(1, t * 12) * (1 - t) * (p.Glow > 0 ? 1.6f : 1.25f); bp.Add(new Transform3D(Basis.FromScale(Vector3.One * s), p.P), new Color(p.C, Math.Min(1, al)), t, p.Seed, p.Glow * (1 - t), p.Rot); } else { var c = cl[-1 - i]; bp.Add(new Transform3D(Basis.FromScale(Vector3.One * c.s), c.p), c.c, 0, c.seed, 0, c.rot); } } bp.Push();
        bs.Clear(); for (int i = streaks.Count - 1; i >= 0; i--) { var s = streaks[i]; s.T += Math.Max(sim, dt * 0.4f); streaks[i] = s; float L = s.A.DistanceTo(s.B), hd = Math.Min(L, s.T / s.Dur * L), tl = Math.Max(0, s.T / s.Dur * L - s.Len); if (tl >= L) { streaks.RemoveAt(i); continue; } var d = (s.B - s.A) / L; var m = s.A + d * (hd + tl) / 2; float wd = s.W * Math.Max(1, m.DistanceTo(cp) / 45); var x = d.Cross(cp - m).Normalized(); bs.Add(new Transform3D(new Basis(d * Math.Max(0.1f, hd - tl), x * wd, d.Cross(x) * wd), m), s.C); } bs.Push();
        bc.Clear(); for (int i = chunks.Count - 1; i >= 0; i--) { var c = chunks[i]; c.Life -= sim; if (c.Life <= 0) { chunks.RemoveAt(i); continue; } float gh = g.H(c.P.X, c.P.Z); if (c.V != Vector3.Zero) { c.V.Y -= 9.8f * sim; c.P += c.V * sim; c.A += sim * 9; if (c.P.Y < gh) { c.P.Y = gh; c.V = c.V.Y < -3 ? new Vector3(c.V.X * 0.3f, -c.V.Y * 0.2f, c.V.Z * 0.3f) : Vector3.Zero; } } chunks[i] = c; bc.Add(new Transform3D(new Basis(c.Ax, c.A).Scaled(Vector3.One * c.S * Math.Min(1, c.Life)), c.P)); } bc.Push();
        bg.Clear(); foreach (var q in w.Grenades) { float t = Mathf.Clamp((float)((T - q.T0) / q.Dur), 0, 1); var a = g.At(q.X0, q.Y0) + Vector3.Up * 1.7f; var p = a.Lerp(g.At(q.X1, q.Y1), t); p.Y += 4 * t * (1 - t) * (0.6f + a.DistanceTo(g.At(q.X1, q.Y1)) * 0.18f); bg.Add(new Transform3D(new Basis(Vector3.Back, t * 14), p)); } bg.Push();
        foreach (var l in lights) if (l.Visible) { l.LightEnergy -= (18 + l.LightEnergy * 9) * Math.Max(dt, 0.001f); if (l.LightEnergy <= 0) l.Visible = false; }
        int cn = w.FxList.Count(f => f.Kind == "crater" && f.T0 <= T); if (cn != craterN) { craterN = cn; craters.Clear(); foreach (var f in w.FxList) if (f.Kind == "crater" && f.T0 <= T && !(w.Map.River.Count > 0 && g.Flow.Dist(f.X0, f.Y0) < 29)) { float x = (float)f.X0, z = (float)f.Y0, s = (float)f.R * 0.62f; var n = g.Normal(x, z); var fw = Vector3.Right.Rotated(Vector3.Up, x * 7 + z); fw = (fw - n * n.Dot(fw)).Normalized(); craters.Add(new Transform3D(new Basis(fw * s, n * Math.Min(1.4f, s), fw.Cross(n) * s), g.At(x, z))); } craters.Push(); }
    }
    void Handle(Fx f)
    {
        switch (f.Kind)
        {
            case "tracer": Shot(f); break;
            case "muzzle": { var m = units.Muzzle(f.UnitId, true); var p = m?.p ?? g.At(f.X0, f.Y0) + Vector3.Up; units.Kick(f.UnitId, 0.7f); Muzzle(p, m?.d ?? Vector3.Up, units.IsMortar(f.UnitId) ? 0.35f : 1.25f); snd.At(units.IsMortar(f.UnitId) ? "mortar" : "gun", p); break; }
            case "boom": { var p = g.At(f.X0, f.Y0); bool veh = f.R == 8 && f.Hit && f.Dur == 0.5; Explosion(veh ? p + Vector3.Up * 1.3f : p, (float)f.R, !veh); snd.At(f.R >= 14 ? "big" : "boom", p); break; }
            case "crater": g.Scorch(f.X0, f.Y0, f.R * 1.9 + 0.8, 0.65f); break;
            case "wreck": { var p = g.At(f.X0, f.Y0) + Vector3.Up; Explosion(p, 16, false); for (int i = 0; i < 14; i++) Add(p + RV(1), RV(1.5f) + Vector3.Up * R(2, 5), R(0.5f, 1.3f), 0.6f, 2.2f, Black, 1, 1.4f, 1); snd.At("big", p); g.Scorch(f.X0, f.Y0, 5, 0.6f); break; }
        }
    }
    void Emit()
    {
        double T = w.Time; var cp = Cam.GlobalPosition;
        foreach (var h in w.Map.Houses) { if (h.Fire <= 0.02) continue; double e = h.Ruin ? 0.6 : 3; int n = h.Ruin ? 1 : 1 + (int)(h.Fire * 3); if (r.NextDouble() > h.Fire + 0.25) continue; float ca = MathF.Cos((float)h.A), sa = MathF.Sin((float)h.A); for (int i = 0; i < n; i++) { float lx = R(-0.5f, 0.5f) * (float)h.W, lz = R(-0.5f, 0.5f) * (float)h.H; var p = g.At(h.X + lx * ca - lz * sa, h.Y + lx * sa + lz * ca) + Vector3.Up * ((float)e + (h.Ruin ? 0 : (1 - 2 * Math.Abs(lz) / (float)h.H) * (float)h.H * 0.4f)); Add(p, Vector3.Up * R(1, 2.6f) + RV(0.4f), R(0.5f, 1.1f), 0.5f, R(0.7f, 1.5f), Black, 1.1f, 0.6f, 1.5f); if (r.NextDouble() < 0.35) Add(p + Vector3.Up * 1.4f, Vector3.Up * 2 + RV(0.4f), R(4, 9), 0.8f, R(3, 5.5f), new Color(Black, 0.55f), 0, 0.5f, 0.9f); } if (r.NextDouble() < 0.02) Light(g.At(h.X, h.Y) + Vector3.Up * 5, 3, 22); }
        foreach (var f in w.FxList) if (f.Kind == "wreck") { double age = T - f.T0; if (age > 200 || r.NextDouble() > 0.55 - age * 0.002) continue; var p = g.At(f.X0, f.Y0) + new Vector3(R(-1, 1), 1.5f, R(-0.6f, 0.6f)); if (age < 70) Add(p, Vector3.Up * R(1, 2) + RV(0.3f), R(0.4f, 0.9f), 0.3f, R(0.5f, 1.1f), Black, 1, 0.6f, 1.4f); Add(p + Vector3.Up * 0.5f, Vector3.Up * 1.8f + RV(0.3f), R(4, 8), 0.5f, R(2, 4), new Color(Black, 0.5f), 0, 0.5f, 0.8f); }
        units.Dust(this, cp);
    }
    public void Trail(Vector3 p, float k, bool exhaust) { if (exhaust) Add(p, new Vector3(R(-0.2f, 0.2f), 0.7f, R(-0.2f, 0.2f)), R(0.8f, 1.6f), 0.12f, 0.6f, new Color(0.12f, 0.12f, 0.125f, 0.22f + 0.2f * k), 0, 1.2f, 0.4f); else Add(p, new Vector3(R(-0.5f, 0.5f), R(0.3f, 0.8f), R(-0.5f, 0.5f)), R(1.2f, 2.8f), 0.35f, 0.9f + 1.1f * k, new Color(Dust, 0.12f + 0.22f * k), 0, 1.3f, 0.12f); }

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
