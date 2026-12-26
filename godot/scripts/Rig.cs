using Godot;
using System;
using System.Collections.Generic;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

public class Clip { public int Start, Count; public float Len = 1; }

/// <summary>Haltungen als Matrizen je Glied und Bild, in einer Textur für den Shader abgelegt</summary>
public abstract class Rig
{
    protected readonly int Bones; protected readonly List<Transform3D[]> Frames = new(); public readonly Dictionary<string, Clip> Clips = new(); ImageTexture? tex;
    protected Rig(int bones) { Bones = bones; }
    protected void Add(string name, int n, float len, Func<float, Transform3D[]> f) { Clips[name] = new Clip { Start = Frames.Count, Count = n, Len = len }; for (int i = 0; i < n; i++) Frames.Add(f(i / (float)n)); }
    public ShaderMaterial Material()
    {
        if (tex == null) { var d = new float[Bones * 3 * 4 * Frames.Count]; int k = 0; foreach (var fr in Frames) foreach (var t in fr) for (int r = 0; r < 3; r++) { d[k++] = t.Basis.X[r]; d[k++] = t.Basis.Y[r]; d[k++] = t.Basis.Z[r]; d[k++] = t.Origin[r]; } var b = new byte[d.Length * 4]; Buffer.BlockCopy(d, 0, b, 0, b.Length); tex = ImageTexture.CreateFromImage(Image.CreateFromData(Bones * 3, Frames.Count, false, Image.Format.Rgbaf, b)); }
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/figure.gdshader") }; m.SetShaderParameter("poses", tex); return m;
    }
    protected static Basis RZ(float deg) => new(Vector3.Back, Mathf.DegToRad(deg)); protected static Basis RY(float deg) => new(Vector3.Up, Mathf.DegToRad(deg)); protected static Basis RX(float deg) => new(Vector3.Right, Mathf.DegToRad(deg));
    /// <summary>Glied, das entlang -Y zeigt; x nach "front"</summary>
    protected static Basis Limb(Vector3 dir, Vector3 front) { var y = -dir.Normalized(); var x = front - y * front.Dot(y); if (x.LengthSquared() < 1e-6f) x = Vector3.Right - y * y.X; x = x.Normalized(); return new Basis(x, y, x.Cross(y)); }
    /// <summary>zwei Glieder von s nach t, Knick zur Seite "pole"</summary>
    protected static (Transform3D a, Transform3D b) Two(Vector3 s, Vector3 t, float la, float lb, Vector3 pole, Vector3 front, bool frontIsPole)
    {
        var d = t - s; float L = Mathf.Clamp(d.Length(), 0.05f, (la + lb) * 0.999f); d = d.Normalized(); float x = (la * la - lb * lb + L * L) / (2 * L), h = MathF.Sqrt(Math.Max(0, la * la - x * x)); var p = (pole - d * pole.Dot(d)).Normalized(); var e = s + d * x + p * h; var end = s + d * L; var f = frontIsPole ? p : front; return (new Transform3D(Limb(e - s, f), s), new Transform3D(Limb(end - e, f), e));
    }
}

/// <summary>Soldat: Becken, Brust, Kopf, Arme, Beine, Waffe</summary>
public class ManRig : Rig
{
    class P0 { public Vector3 Pel = new(0, 0.93f, 0); public Basis PB = Basis.Identity, CB = Basis.Identity, HB = Basis.Identity; public Vector3 FL = new(0.02f, 0.07f, -0.11f), FR = new(-0.03f, 0.07f, 0.11f), KL = Vector3.Right, KR = Vector3.Right; public Vector3 W = new(0.17f, 1.10f, 0.11f), WD = new(0.55f, 0.50f, -0.62f), WU = Vector3.Up; public Vector3? HL, HR; public Vector3 EL = new(-0.2f, -1, -0.7f), ER = new(-0.4f, -1, 0.7f); public float Grip = 0.33f; }
    const float LT = 0.43f, LS = 0.43f, LA = 0.27f, LF = 0.27f;
    static Transform3D[] Solve(P0 p)
    {
        var r = new Transform3D[12]; var pel = new Transform3D(p.PB, p.Pel); r[0] = pel; var ch = new Transform3D(p.CB, pel * new Vector3(0, 0.07f, 0)); r[1] = ch; r[2] = new Transform3D(p.HB, ch * new Vector3(0.012f, 0.47f, 0));
        var wx = p.WD.Normalized(); var wu = (p.WU - wx * p.WU.Dot(wx)).Normalized(); var wpn = new Transform3D(new Basis(wx, wu, wx.Cross(wu)), p.W); r[11] = wpn;
        Vector3 sl = ch * new Vector3(0, 0.40f, -0.20f), sr = ch * new Vector3(0, 0.40f, 0.20f), hl = p.HL ?? wpn * new Vector3(p.Grip, -0.03f, 0), hr = p.HR ?? wpn * new Vector3(-0.02f, -0.045f, 0); (r[3], r[4]) = Two(sl, hl, LA, LF, p.EL, ch.Basis.X, false); (r[5], r[6]) = Two(sr, hr, LA, LF, p.ER, ch.Basis.X, false);
        (r[7], r[8]) = Two(pel * new Vector3(0, 0, -0.095f), p.FL, LT, LS, p.KL, p.KL, true); (r[9], r[10]) = Two(pel * new Vector3(0, 0, 0.095f), p.FR, LT, LS, p.KR, p.KR, true); return r;
    }
    static Vector3 V(float x, float y, float z) => new(x, y, z);
    static readonly float T = Mathf.Tau;
    static (Vector3 l, Vector3 r) Gait(float t, float stride, float lift, float w, float back) { Vector3 F(float ph) { ph = Mathf.PosMod(ph, 1); if (ph < 0.55f) { float q = ph / 0.55f; return V(Mathf.Lerp(stride, -stride, q) + back, 0.07f + (q > 0.75f ? (q - 0.75f) * lift * 0.9f : 0), 0); } else { float q = (ph - 0.55f) / 0.45f, e = q * q * (3 - 2 * q); return V(Mathf.Lerp(-stride, stride, e) + back, 0.07f + lift * MathF.Sin(q * Mathf.Pi) * (1.25f - q * 0.5f) + 0.225f * lift * (1 - q), 0); } } var a = F(t); var b = F(t + 0.5f); a.Z = -w; b.Z = w; return (a, b); }

    public ManRig() : base(12)
    {
        Add("stand", 8, 4, t => Solve(Stand(t))); 
        Add("ease", 8, 5, t => { var p = Stand(t); p.W = V(0.14f, 0.98f, 0.15f); p.WD = V(0.35f, 0.1f, -0.9f); p.HB = RY(14 * MathF.Sin(t * T)); p.CB = RZ(-2); return Solve(p); });
        Add("walk", 16, 1, t => { var p = new P0(); var (l, r) = Gait(t, 0.30f, 0.13f, 0.09f, 0); p.FL = l; p.FR = r; p.Pel = V(0, 0.905f + 0.018f * MathF.Cos(t * 2 * T), 0.012f * MathF.Sin(t * T)); p.PB = RY(5 * MathF.Cos(t * T)) * RZ(-3); p.CB = RY(-5 * MathF.Cos(t * T)) * RZ(-6); p.W += V(0.01f, -0.03f + 0.01f * MathF.Cos(t * 2 * T), 0.012f * MathF.Sin(t * T)); p.HB = RZ(-2); return Solve(p); });
        Add("run", 16, 1, t => { var p = new P0(); var (l, r) = Gait(t, 0.42f, 0.34f, 0.08f, -0.08f); p.FL = l; p.FR = r; p.Pel = V(0, 0.86f + 0.035f * MathF.Cos(t * 2 * T), 0); p.PB = RY(8 * MathF.Cos(t * T)) * RZ(-12); p.CB = RY(-9 * MathF.Cos(t * T)) * RZ(-21); p.HB = RZ(-6); p.W = V(0.34f, 1.0f + 0.02f * MathF.Cos(t * 2 * T), 0.08f + 0.03f * MathF.Sin(t * T)); p.WD = V(0.75f, 0.25f, -0.6f); return Solve(p); });
        Add("sneak", 16, 1, t => { var p = new P0(); var (l, r) = Gait(t, 0.30f, 0.16f, 0.11f, -0.02f); p.FL = l; p.FR = r; p.Pel = V(-0.08f, 0.72f + 0.015f * MathF.Cos(t * 2 * T), 0); p.PB = RZ(-25); p.CB = RZ(-42); p.HB = RZ(-8); p.W = V(0.36f, 0.85f, 0.10f); p.WD = V(0.85f, 0.1f, -0.35f); return Solve(p); });
        Add("aim", 1, 1, _ => Solve(new P0 { FL = V(0.24f, 0.07f, -0.10f), FR = V(-0.20f, 0.07f, 0.14f), Pel = V(-0.02f, 0.9f, 0), CB = RY(-32) * RZ(-4), HB = RX(8), W = V(0.29f, 1.415f, 0.11f), WD = Vector3.Right, EL = V(0, -1, -0.15f), ER = V(-0.2f, -0.5f, 1) }));
        Add("kneel", 8, 5, t => { var p = Kneel(); p.W = V(0.24f, 0.74f, 0.10f); p.WD = V(0.8f, 0.28f, -0.35f); p.HB = RY(18 * MathF.Sin(t * T)); return Solve(p); });
        Add("kneelaim", 1, 1, _ => { var p = Kneel(); p.CB = RY(-25) * RZ(-6); p.HB = RX(8); p.W = V(0.31f, 1.0f, 0.10f); p.WD = Vector3.Right; p.ER = V(-0.2f, -0.5f, 1); p.EL = V(0, -1, -0.1f); return Solve(p); });
        Add("prone", 6, 6, t => { var p = Prone(); p.W = V(0.46f, 0.17f, 0.05f); p.WD = V(1, 0.03f, -0.25f); p.HB = RY(22 * MathF.Sin(t * T)); return Solve(p); });
        Add("proneaim", 1, 1, _ => Solve(Prone()));
        Add("crawl", 16, 1, t => { var p = Prone(); float s = MathF.Sin(t * T); p.Pel.Y = 0.15f; p.CB = RY(7 * s) * RZ(-79); p.W = V(0.55f, 0.13f, 0.05f + 0.05f * s); p.WD = V(0.45f, 0.05f, -1); p.FL = V(-1.12f + 0.24f * Math.Max(0, s), 0.09f, -0.22f - 0.16f * Math.Max(0, s)); p.FR = V(-1.12f + 0.24f * Math.Max(0, -s), 0.09f, 0.22f + 0.16f * Math.Max(0, -s)); p.KL = V(0.2f, 0, -1); p.KR = V(0.2f, 0, 1); return Solve(p); });
        P0 Dead(int k) { var p = new P0(); if (k == 0) { p.Pel = V(0, 0.12f, 0); p.PB = RZ(90); p.CB = RY(8) * RZ(88); p.HB = RX(35) * RZ(84); p.FL = V(0.80f, 0.07f, -0.24f); p.FR = V(0.62f, 0.07f, 0.28f); p.KL = V(0, 1, -0.4f); p.KR = V(0, 1, 0.5f); p.HL = V(-0.35f, 0.05f, -0.72f); p.HR = V(-0.85f, 0.05f, 0.42f); p.EL = V(0, 0.3f, -1); p.ER = V(0, 0.3f, 1); p.W = V(-0.1f, 0.05f, 0.85f); p.WD = V(0.9f, 0, 0.4f); p.WU = V(0, 0.1f, 1); } if (k == 1) { p.Pel = V(0, 0.12f, 0); p.PB = RZ(-90); p.CB = RY(-10) * RZ(-90); p.HB = RY(50) * RZ(-90); p.FL = V(-0.82f, 0.06f, -0.12f); p.FR = V(-0.66f, 0.08f, 0.34f); p.KL = V(0, -0.2f, -1); p.KR = V(0, 0, 1); p.HL = V(0.95f, 0.05f, -0.3f); p.HR = V(0.25f, 0.05f, 0.5f); p.EL = V(0, 0.1f, -1); p.ER = V(0.3f, 0.1f, 1); p.W = V(0.75f, 0.05f, 0.3f); p.WD = V(0.8f, 0, 0.6f); p.WU = V(0, 0.1f, 1); } if (k == 2) { p.Pel = V(0, 0.17f, 0); p.PB = RZ(90) * RY(70); p.CB = RY(14) * RZ(92) * RY(60); p.HB = RY(20) * RZ(90) * RY(50); p.FL = V(0.55f, 0.08f, -0.42f); p.FR = V(0.66f, 0.12f, -0.2f); p.KL = V(0.2f, 0, -1); p.KR = V(0.2f, 0.2f, -1); p.HL = V(-0.2f, 0.06f, -0.4f); p.HR = V(-0.45f, 0.07f, -0.5f); p.W = V(-0.5f, 0.05f, -0.75f); p.WD = V(0.3f, 0, -1); p.WU = V(1, 0.1f, 0); } return p; }
        Add("dead0", 1, 1, _ => Solve(Dead(0))); Add("dead1", 1, 1, _ => Solve(Dead(1))); Add("dead2", 1, 1, _ => Solve(Dead(2)));
        Add("wounded", 8, 3, t => { var p = Dead(2); p.HL = V(-0.15f, 0.2f, -0.2f); p.HR = V(-0.1f, 0.18f, -0.25f); p.CB = RY(14 + 5 * MathF.Sin(t * T)) * p.CB; p.FL.X += 0.06f * MathF.Sin(t * T + 1); return Solve(p); });
        Add("seat", 1, 1, _ => Solve(new P0 { Pel = Vector3.Zero, CB = RZ(4), FL = V(0.42f, -0.42f, -0.12f), FR = V(0.42f, -0.42f, 0.12f), KL = V(0.4f, 1, 0), KR = V(0.4f, 1, 0), W = V(0.22f, 0.22f, 0.05f), WD = V(0.05f, 1, -0.15f), WU = V(-1, 0, 0), HL = V(0.35f, 0.08f, -0.1f), HR = V(0.33f, 0.08f, 0.12f) }));
        Add("steer", 1, 1, _ => Solve(new P0 { Pel = Vector3.Zero, CB = RZ(-14), FL = V(0.12f, -0.5f, -0.2f), FR = V(0.12f, -0.5f, 0.2f), W = V(-0.14f, 0.2f, 0.1f), WD = V(-0.05f, 1, -0.35f), WU = V(-1, 0, 0), HL = V(0.56f, 0.26f, -0.27f), HR = V(0.56f, 0.26f, 0.27f) }));
        Add("ride", 8, 1, t => { float s = MathF.Sin(t * T); return Solve(new P0 { Pel = V(0, 0.03f * s, 0), CB = RZ(-5 + 3 * s), FL = V(0.06f, -0.62f, -0.36f), FR = V(0.06f, -0.62f, 0.36f), KL = V(1, 0, -0.3f), KR = V(1, 0, 0.3f), W = V(-0.15f, 0.12f, 0.12f), WD = V(-0.1f, 1, -0.32f), WU = V(-1, 0, 0), HL = V(0.36f, 0.16f, -0.05f), HR = V(0.33f, 0.14f, 0.06f) }); });
        Add("throw", 10, 1.1f, t => { var p = new P0 { FL = V(0.3f, 0.07f, -0.1f), FR = V(-0.25f, 0.07f, 0.14f), Pel = V(-0.06f + 0.2f * t, 0.88f, 0), W = V(0.1f, 0.95f, -0.22f), WD = V(0.9f, 0.35f, 0), HL = V(0.18f, 0.98f, -0.22f) }; p.CB = RY(t < 0.45f ? -35 * t / 0.45f : Mathf.Lerp(-35, 30, Math.Min(1, (t - 0.45f) / 0.3f))) * RZ(t < 0.5f ? 10 : -20); var key = new[] { V(0.1f, 1.1f, 0.3f), V(-0.35f, 1.35f, 0.38f), V(-0.25f, 1.72f, 0.3f), V(0.35f, 1.72f, 0.2f), V(0.5f, 1.2f, 0.1f), V(0.3f, 1.0f, 0.1f) }; float q = t * 5; int i = Math.Min(4, (int)q); p.HR = key[i].Lerp(key[i + 1], q - i); p.ER = V(-0.3f, 0.3f, 1); return Solve(p); });
        Add("crew", 8, 5, t => { var p = Kneel(); p.CB = RZ(-14); p.HB = RY(16 * MathF.Sin(t * T)); p.HL = V(0.28f, 0.62f, -0.12f); p.HR = V(0.18f, 0.60f, 0.16f); return Solve(p); });
        Add("lay", 8, 3, t => { var p = Kneel(); p.CB = RZ(-24); p.HB = RZ(-4); p.HL = V(0.46f, 0.82f, -0.14f + 0.03f * MathF.Sin(t * T)); p.HR = V(0.46f, 0.80f + 0.03f * MathF.Cos(t * T), 0.16f); return Solve(p); });
        Add("hatch", 8, 6, t => Solve(new P0 { HL = V(0.24f, 1.16f, -0.24f), HR = V(0.24f, 1.16f, 0.24f), EL = V(-0.3f, -0.6f, -1), ER = V(-0.3f, -0.6f, 1), HB = RY(24 * MathF.Sin(t * T)) }));
        Add("push", 16, 1, t => { var p = new P0(); var (l, r) = Gait(t, 0.28f, 0.12f, 0.1f, -0.25f); p.FL = l; p.FR = r; p.Pel = V(-0.12f, 0.82f, 0); p.PB = RZ(-22); p.CB = RZ(-40); p.HB = RZ(-10); p.HL = V(0.62f, 0.95f, -0.2f); p.HR = V(0.62f, 0.95f, 0.2f); return Solve(p); });
        Add("dig", 12, 1.6f, t => { float s = MathF.Sin(t * T); var p = new P0 { FL = V(0.2f, 0.07f, -0.13f), FR = V(-0.15f, 0.07f, 0.13f), Pel = V(-0.1f, 0.78f, 0), PB = RZ(-20), CB = RY(18 * s) * RZ(-48 + 10 * MathF.Cos(t * T)), W = V(0.34f, 0.72f + 0.12f * s, 0.10f + 0.1f * s) }; p.WD = V(0.7f, -0.75f + 0.5f * Math.Max(0, s), -0.2f + 0.5f * s); return Solve(p); });
    }
    static P0 Stand(float t) { var p = new P0(); p.Pel.Y += 0.004f * MathF.Sin(t * T); p.W.Y += 0.006f * MathF.Sin(t * T); return p; }
    static P0 Kneel() => new() { Pel = V(-0.08f, 0.47f, 0), CB = RZ(-8), FL = V(0.32f, 0.07f, -0.13f), FR = V(-0.44f, 0.08f, 0.13f), KL = V(0.5f, 1, -0.1f), KR = V(0.8f, -0.6f, 0.1f) };
    static P0 Prone() => new() { Pel = V(-0.40f, 0.13f, 0), PB = RZ(-86), CB = RZ(-73), HB = RZ(-6), FL = V(-1.22f, 0.07f, -0.26f), FR = V(-1.22f, 0.07f, 0.22f), KL = V(0, -0.3f, -1), KR = V(0, -0.3f, 1), W = V(0.33f, 0.30f, 0.09f), WD = Vector3.Right, EL = V(0, -1, -0.5f), ER = V(-0.2f, -1, 0.8f) };

    static readonly Color Skin = new(0.48f, 0.30f, 0.21f), Lea = new(0.03f, 0.024f, 0.02f), WoodC = new(0.20f, 0.10f, 0.045f), Steel = new(0.05f, 0.05f, 0.052f);
    /// <summary>Körper je Nation (und Panzerbesatzung) mit Waffe; lo = grob für die Ferne</summary>
    public Mesh Figure(bool de, bool tanker, string weapon, bool lo)
    {
        Color coat = tanker ? (de ? new(0.022f, 0.022f, 0.026f) : new(0.045f, 0.035f, 0.028f)) : de ? new(0.115f, 0.135f, 0.10f) : new(0.175f, 0.155f, 0.085f), trou = tanker ? coat : de ? new(0.15f, 0.155f, 0.14f) : coat.Darkened(0.08f), boot = new(0.025f, 0.021f, 0.018f), helm = de ? new(0.085f, 0.095f, 0.08f) : new(0.10f, 0.105f, 0.065f), can = de ? new(0.13f, 0.14f, 0.11f) : new(0.20f, 0.185f, 0.12f), bag = de ? new(0.17f, 0.15f, 0.09f) : new(0.21f, 0.18f, 0.11f), putt = de ? boot : new(0.15f, 0.13f, 0.075f);
        var k = new MeshKit(); int S(int n) => lo ? Math.Max(4, n / 2) : n; void B(int b) => k.Tag = new Vector2(b, 0);
        foreach (int s in new[] { -1, 1 })
        {
            B(s < 0 ? 7 : 9); k.Lathe(Vector3.Up * 0.03f, Vector3.Down, new[] { (0.0, -0.05), (0.095, 0.0), (0.1, 0.12), (0.082, 0.32), (0.066, 0.44), (0.0, 0.5) }, S(9), trou);
            B(s < 0 ? 8 : 10); k.Lathe(Vector3.Up * 0.04f, Vector3.Down, new[] { (0.0, -0.02), (0.062, 0.02), (0.069, 0.14), (0.05, 0.36), (0.05, 0.43), (0.0, 0.45) }, S(9), putt); k.Extrude(new Vector2[] { new(-0.075f, -0.43f - 0.07f), new(0.18f, -0.43f - 0.07f), new(0.2f, -0.465f), new(0.09f, -0.39f), new(-0.065f, -0.37f) }, -0.045, 0.045, boot, 0.012);
            B(s < 0 ? 3 : 5); k.Ball(Vector3.Zero, new Vector3(0.07f, 0.066f, 0.066f), S(8), coat); k.Rod(Vector3.Zero, Vector3.Down * 0.27f, 0.058, coat, S(8), 0.047); k.Ball(Vector3.Down * 0.27f, Vector3.One * 0.048f, S(6), coat);
            B(s < 0 ? 4 : 6); k.Rod(Vector3.Zero, Vector3.Down * 0.23f, 0.047, coat, S(8), 0.036); k.Ball(Vector3.Down * 0.265f, new Vector3(0.036f, 0.055f, 0.032f), S(6), Skin);
        }
        // Becken: Blusenschoss und Koppel
        B(0); double y0 = 0.93; k.Ovals(new[] { (0.76 - y0, 0.15, 0.205, 0.0), (0.86 - y0, 0.14, 0.19, 0.0), (0.98 - y0, 0.122, 0.172, 0.0) }, S(14), coat); k.Ovals(new[] { (0.95 - y0, 0.129, 0.179, 0.0), (1.0 - y0, 0.129, 0.179, 0.0) }, S(14), Lea);
        B(1); double y1 = 1.0; k.Ovals(new[] { (0.98 - y1, 0.12, 0.17, 0.0), (1.12 - y1, 0.13, 0.185, 0.005), (1.28 - y1, 0.138, 0.2, 0.005), (1.38 - y1, 0.12, 0.205, 0.0), (1.44 - y1, 0.095, 0.17, 0.0), (1.475 - y1, 0.075, 0.09, 0.005), (1.51 - y1, 0.066, 0.068, 0.01) }, S(14), coat);
        if (!tanker)
        {
            if (!lo) foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < (de ? 3 : 2); i++) k.Box(0.115 - i * 0.014, 0.168 - i * 0.014, s * (0.045 + i * 0.05) - 0.022, s * (0.045 + i * 0.05) + 0.022, -0.06, 0.03, Lea, 0.005); k.Rod(P(0.135, s * 0.09, 0.0), P(0.075, s * 0.115, 0.44), 0.013, Lea, 4); k.Rod(P(-0.125, s * 0.05, 0.05), P(-0.075, s * 0.115, 0.43), 0.013, Lea, 4); }
            if (de) { k.Rod(P(-0.165, 0.17, -0.03), P(-0.155, -0.1, 0.0), 0.058, can, S(10)); k.Box(-0.19, -0.12, 0.02, 0.19, -0.23, -0.06, bag, 0.015); k.Rod(P(-0.15, -0.13, 0.13), P(-0.15, 0.13, 0.13), 0.052, bag.Darkened(0.15f), S(8)); }
            else { k.Box(-0.26, -0.12, -0.15, 0.15, 0.07, 0.42, bag, 0.03); k.Rod(P(-0.2, -0.17, 0.44), P(-0.2, 0.17, 0.44), 0.05, new Color(0.13f, 0.115f, 0.07f), S(8)); k.Box(-0.19, -0.12, -0.17, 0.0, -0.22, -0.05, bag, 0.015); }
        }
        // Kopf und Helm
        B(2); double y2 = 1.47; k.Rod(P(-0.005, 0, -0.03), P(0.005, 0, 0.1), 0.057, Skin, S(8)); k.Ball(P(0.013, 0, 1.63 - y2), new Vector3(0.095f, 0.115f, 0.078f), S(10), Skin); if (!lo) k.Box(0.10, 0.125, -0.012, 0.012, 1.60 - y2, 1.635 - y2, Skin, 0.005);
        if (tanker && de) { k.Ovals(new[] { (1.665 - y2, 0.105, 0.09, 0.0), (1.70 - y2, 0.115, 0.10, -0.005), (1.75 - y2, 0.10, 0.09, -0.01), (1.77 - y2, 0.001, 0.001, -0.01) }, S(14), new Color(0.02f, 0.02f, 0.022f)); }
        else if (de) k.Ovals(new[] { (1.652 - y2, 0.150, 0.132, -0.02), (1.686 - y2, 0.136, 0.118, -0.012), (1.716 - y2, 0.130, 0.113, -0.008), (1.755 - y2, 0.112, 0.097, -0.006), (1.785 - y2, 0.078, 0.068, -0.006), (1.80 - y2, 0.03, 0.026, -0.006), (1.803 - y2, 0.001, 0.001, -0.006) }, S(18), helm, c => c > 0.5 ? -0.006 : 0.055 * Math.Min(1, (0.5 - c) / 0.9));
        else k.Ovals(new[] { (1.662 - y2, 0.142, 0.124, -0.012), (1.686 - y2, 0.128, 0.110, -0.01), (1.73 - y2, 0.120, 0.104, -0.008), (1.765 - y2, 0.092, 0.08, -0.008), (1.79 - y2, 0.045, 0.04, -0.008), (1.797 - y2, 0.001, 0.001, -0.008) }, S(18), helm, c => 0.014 * (1 - c));
        B(11); Weapon(k, weapon, lo); return k.Build(Material());
    }

    /// <summary>Waffe in eigenen Koordinaten: Griff im Ursprung, Mündung nach +x</summary>
    public static void Weapon(MeshKit k, string w, bool lo)
    {
        int s = lo ? 4 : 7; void Stock(double len) { k.Extrude(new Vector2[] { new(-0.36f, -0.135f), new(-0.355f, -0.005f), new(-0.06f, 0.012f), new((float)len, 0.012f), new((float)len, -0.022f), new(0.1f, -0.034f), new(-0.02f, -0.045f), new(-0.08f, -0.05f) }, -0.02, 0.02, WoodC, 0.008); }
        switch (w)
        {
            case "Kar98k": case "Kb": double L = w == "Kb" ? 0.86 : 0.75; Stock(L - 0.18); k.Rod(P(0.02, 0, 0.022), P(L, 0, 0.018), 0.011, Steel, s, 0.008); k.Rod(P(0.0, 0, 0.02), P(0.16, 0, 0.022), 0.017, Steel, s); if (!lo) { k.Rod(P(0.03, 0, 0.02), P(0.03, 0.055, -0.01), 0.007, Steel, 5); k.Box(0.05, 0.13, -0.012, 0.012, -0.055, -0.02, Steel, 0.003); k.Box(L - 0.03, L - 0.02, -0.004, 0.004, 0.02, 0.045, Steel, 0.001); } break;
            case "MG34": k.Extrude(new Vector2[] { new(-0.42f, -0.10f), new(-0.42f, 0.03f), new(-0.16f, 0.025f), new(-0.16f, -0.03f) }, -0.02, 0.02, Lea, 0.008); k.Box(-0.16, 0.14, -0.026, 0.026, -0.03, 0.04, Steel, 0.006); k.Rod(P(0.14, 0, 0.01), P(0.66, 0, 0.01), 0.024, new Color(0.075f, 0.075f, 0.078f), s); k.Rod(P(0.66, 0, 0.01), P(0.76, 0, 0.01), 0.018, Steel, s, 0.022); k.Box(-0.03, 0.0, -0.014, 0.014, -0.12, -0.03, Lea, 0.004); k.Rod(P(0.0, -0.08, 0.01), P(0.075, -0.08, 0.01), 0.055, Steel, lo ? 6 : 12); Bipod(k, 0.55); break;
            case "rkm": Stock(0.02); k.Box(-0.06, 0.2, -0.026, 0.026, -0.03, 0.035, Steel, 0.006); k.Box(0.06, 0.13, -0.012, 0.012, -0.16, -0.02, Steel, 0.003); k.Box(0.2, 0.42, -0.024, 0.024, -0.035, 0.02, WoodC, 0.01); k.Rod(P(0.2, 0, 0.012), P(0.75, 0, 0.012), 0.011, Steel, s); Bipod(k, 0.7); break;
            case "Ur": Stock(0.25); k.Rod(P(0.0, 0, 0.022), P(1.28, 0, 0.022), 0.013, Steel, s); k.Rod(P(1.22, 0, 0.022), P(1.31, 0, 0.022), 0.021, Steel, s); k.Rod(P(0.0, 0, 0.02), P(0.2, 0, 0.022), 0.02, Steel, s); Bipod(k, 0.5); break;
            case "PzB": break;
        }
    }
    static void Bipod(MeshKit k, double x) { foreach (int s in new[] { -1, 1 }) k.Rod(P(x, 0, 0), P(x - 0.02, s * 0.13, -0.27), 0.008, Steel, 5); }
}

/// <summary>Pferd: Rumpf, Hals, vier Beine zu zwei Gliedern, Schweif</summary>
public class HorseRig : Rig
{
    static readonly (float x, float z)[] Hip = { (0.58f, -0.15f), (0.58f, 0.15f), (-0.68f, -0.16f), (-0.68f, 0.16f) }; const float HY = 1.0f;
    static Transform3D[] Solve(float dy, float pitch, float neck, Vector3[] feet)
    {
        var r = new Transform3D[11]; var b = new Transform3D(RZ(pitch), new Vector3(0, HY + dy, 0)); r[0] = b; r[1] = new Transform3D(RZ(pitch + neck), b * new Vector3(0.68f, 0.32f, 0)); r[10] = new Transform3D(RZ(pitch), b * new Vector3(-0.96f, 0.36f, 0));
        for (int i = 0; i < 4; i++) { var h = b * new Vector3(Hip[i].x, 0, Hip[i].z); (r[2 + i * 2], r[3 + i * 2]) = Two(h, feet[i], 0.50f, 0.50f, i < 2 ? Vector3.Right : Vector3.Left, Vector3.Right, false); } return r;
    }
    public HorseRig() : base(11)
    {
        Vector3[] F(float t, float[] ph, float stride, float lift, float duty) { var o = new Vector3[4]; for (int i = 0; i < 4; i++) { float p = Mathf.PosMod(t + ph[i], 1), x, y = 0.05f; if (p < duty) x = Mathf.Lerp(stride, -stride, p / duty); else { float q = (p - duty) / (1 - duty); x = Mathf.Lerp(-stride, stride, q * q * (3 - 2 * q)); y += lift * MathF.Sin(q * Mathf.Pi); } o[i] = new Vector3(Hip[i].x + x, y, Hip[i].z); } return o; }
        Add("stand", 8, 6, t => Solve(-0.02f, 0, 4 * MathF.Sin(t * Mathf.Tau) - 8, F(0, new[] { 0.25f, 0.27f, 0.25f, 0.22f }, 0.0001f, 0, 1))); Add("walk", 16, 1, t => Solve(-0.02f + 0.012f * MathF.Sin(t * 2 * Mathf.Tau), 0, 4 * MathF.Sin(t * 2 * Mathf.Tau) - 4, F(t, new[] { 0.25f, 0.75f, 0f, 0.5f }, 0.30f, 0.16f, 0.62f))); Add("trot", 16, 1, t => Solve(0.0f + 0.045f * MathF.Sin(t * 2 * Mathf.Tau), 0, 2, F(t, new[] { 0f, 0.5f, 0.5f, 0f }, 0.38f, 0.28f, 0.48f))); Add("gallop", 16, 1, t => Solve(0.02f + 0.07f * MathF.Sin(t * Mathf.Tau), 5 * MathF.Sin(t * Mathf.Tau + 1), -10 + 6 * MathF.Sin(t * Mathf.Tau), F(t, new[] { 0.55f, 0.65f, 0f, 0.1f }, 0.62f, 0.38f, 0.34f)));
        Add("dead", 1, 1, _ => { var r = Solve(0, 0, 0, F(0, new[] { 0.1f, 0.4f, 0.2f, 0.6f }, 0.3f, 0, 1)); var q = new Transform3D(RX(88), new Vector3(0, 0.3f, -0.9f)); for (int i = 0; i < r.Length; i++) r[i] = q * r[i]; return r; });
    }
    public Mesh Horse(bool saddle, bool lo)
    {
        Color c = new(0.13f, 0.07f, 0.038f), dark = new(0.025f, 0.018f, 0.014f), lea = new(0.10f, 0.055f, 0.03f); var k = new MeshKit(); int S(int n) => lo ? n / 2 : n; void B(int b) => k.Tag = new Vector2(b, 0);
        void Tube((Vector3 p, float a, float b)[] r, Color col) { int seg = S(12); for (int i = 0; i + 1 < r.Length; i++) for (int j = 0; j < seg; j++) { Vector3 Q(int m, int n) { var d = (m == 0 ? r[1].p - r[0].p : m == r.Length - 1 ? r[m].p - r[m - 1].p : r[m + 1].p - r[m - 1].p).Normalized(); var u = new Vector3(-d.Y, d.X, 0); float t = Mathf.Tau * n / seg; return r[m].p + u * MathF.Cos(t) * r[m].a + Vector3.Back * MathF.Sin(t) * r[m].b; } var m0 = (r[i].p + r[i + 1].p) / 2; Vector3 a = Q(i, j), b = Q(i, j + 1), d = Q(i + 1, j + 1), e = Q(i + 1, j); k.Quad(a, b, d, e, (a + d) / 2 - m0, col); } }
        Vector3 V(float x, float y) => new(x, y - HY, 0); B(0); Tube(new[] { (V(-1.02f, 1.28f), 0.02f, 0.02f), (V(-0.98f, 1.24f), 0.16f, 0.13f), (V(-0.75f, 1.2f), 0.29f, 0.27f), (V(-0.35f, 1.14f), 0.30f, 0.30f), (V(0.1f, 1.13f), 0.31f, 0.31f), (V(0.5f, 1.17f), 0.31f, 0.27f), (V(0.78f, 1.22f), 0.24f, 0.19f), (V(0.92f, 1.24f), 0.10f, 0.08f), (V(0.94f, 1.24f), 0.01f, 0.01f) }, c);
        B(1); Vector3 N(float x, float y) => new(x - 0.68f, y - 1.32f, 0); Tube(new[] { (N(0.55f, 1.22f), 0.26f, 0.13f), (N(0.85f, 1.48f), 0.19f, 0.10f), (N(1.08f, 1.74f), 0.13f, 0.08f), (N(1.18f, 1.84f), 0.10f, 0.085f) }, c); Tube(new[] { (N(1.10f, 1.88f), 0.03f, 0.03f), (N(1.15f, 1.82f), 0.115f, 0.09f), (N(1.32f, 1.66f), 0.085f, 0.07f), (N(1.46f, 1.50f), 0.062f, 0.055f), (N(1.53f, 1.42f), 0.05f, 0.05f), (N(1.55f, 1.39f), 0.005f, 0.005f) }, c); k.Extrude(new Vector2[] { new(-0.05f, 0.12f), new(0.2f, 0.36f), new(0.42f, 0.60f), new(0.38f, 0.64f), new(0.12f, 0.42f), new(-0.1f, 0.18f) }, -0.02, 0.02, dark, 0.004); foreach (int s in new[] { -1, 1 }) k.Rod(new Vector3(0.44f, 0.56f, s * 0.05f), new Vector3(0.46f, 0.70f, s * 0.065f), 0.03, c, 5, 0.004);
        for (int i = 0; i < 4; i++) { B(2 + i * 2); k.Lathe(Vector3.Up * 0.08f, Vector3.Down, new[] { (0.0, -0.12), (0.12, 0.0), (0.10, 0.22), (0.058, 0.5), (0.05, 0.58), (0.0, 0.6) }, S(8), c); B(3 + i * 2); k.Lathe(Vector3.Up * 0.02f, Vector3.Down, new[] { (0.0, 0.0), (0.052, 0.02), (0.036, 0.15), (0.034, 0.38), (0.045, 0.42), (0.04, 0.45) }, S(8), c.Darkened(0.4f)); k.Lathe(Vector3.Down * 0.43f, Vector3.Down, new[] { (0.042, 0.0), (0.065, 0.1), (0.0, 0.1) }, S(8), dark); }
        B(10); Tube(new[] { (new Vector3(0, 0, 0), 0.04f, 0.04f), (new Vector3(-0.1f, -0.08f, 0), 0.05f, 0.05f), (new Vector3(-0.16f, -0.4f, 0), 0.07f, 0.06f), (new Vector3(-0.15f, -0.75f, 0), 0.02f, 0.02f) }, dark);
        if (saddle) { B(0); k.Ovals(new[] { (0.36, 0.30, 0.20, -0.1), (0.46, 0.29, 0.15, -0.1), (0.49, 0.22, 0.10, -0.1), (0.50, 0.001, 0.001, -0.1) }, S(12), lea); foreach (int s in new[] { -1, 1 }) { k.Box(-0.3, 0.1, s * 0.31 - 0.015, s * 0.31 + 0.015, 0.0, 0.36, lea, 0.01); k.Box(-0.62, -0.36, s * 0.31 - 0.06, s * 0.31 + 0.06, 0.05, 0.3, lea.Lightened(0.1f), 0.03); } k.Rod(new Vector3(-0.48f, 0.42f, -0.24f), new Vector3(-0.48f, 0.42f, 0.24f), 0.07, new Color(0.16f, 0.15f, 0.09f), S(8)); }
        else { B(0); k.Rod(new Vector3(0.62f, -0.05f, 0), new Vector3(0.62f, 0.52f, 0), 0.30, lea, S(12), 0.17); }
        return k.Build(Material());
    }
}
