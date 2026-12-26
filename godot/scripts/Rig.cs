using Godot;
using System;
using System.Collections.Generic;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

public class Clip { public int Start, Count; public float Len = 1; }

/// <summary>Haltungen als Matrizen je Glied und Bild, in einer Textur für den Shader abgelegt</summary>
public abstract class Rig
{
    protected Transform3D[] Bind = null!; protected readonly int Bones; protected readonly List<Transform3D[]> Frames = new(); public readonly Dictionary<string, Clip> Clips = new(); ImageTexture? tex;
    protected Rig(int bones) { Bones = bones; }
    protected void Add(string name, int n, float len, Func<float, Transform3D[]> f) { Clips[name] = new Clip { Start = Frames.Count, Count = n, Len = len }; for (int i = 0; i < n; i++) Frames.Add(f(i / (float)n)); }
    public ShaderMaterial Material()
    {
        if (tex == null) { var d = new float[Bones * 3 * 4 * Frames.Count]; int k = 0; foreach (var fr in Frames) for (int bi = 0; bi < fr.Length; bi++) { var t = fr[bi] * Bind[bi].AffineInverse(); for (int r = 0; r < 3; r++) { d[k++] = t.Basis.X[r]; d[k++] = t.Basis.Y[r]; d[k++] = t.Basis.Z[r]; d[k++] = t.Origin[r]; } } var b = new byte[d.Length * 4]; Buffer.BlockCopy(d, 0, b, 0, b.Length); tex = ImageTexture.CreateFromImage(Image.CreateFromData(Bones * 3, Frames.Count, false, Image.Format.Rgbaf, b)); }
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
        Bind = BindPose();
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

    static readonly Color Skin = new(0.46f, 0.285f, 0.20f), Lea = new(0.030f, 0.024f, 0.02f, 0.8f), WoodC = new(0.20f, 0.10f, 0.045f, 0.8f), Steel = new(0.05f, 0.05f, 0.052f, 0.5f), Tin = new(0.13f, 0.125f, 0.11f, 0.5f);
    static Transform3D[] BindPose() => Solve(new P0 { HL = V(0.03f, 1.02f, -0.50f), HR = V(0.03f, 1.02f, 0.50f), EL = V(-1, -0.2f, 0), ER = V(-1, -0.2f, 0), FL = V(0, 0.07f, -0.17f), FR = V(0, 0.07f, 0.17f), W = V(0, 1.2f, 0.9f), WD = Vector3.Right });
    /// <summary>Körper je Nation (und Panzerbesatzung) mit Waffe; lo = grob für die Ferne. Bekleidung und Körper als weiche Formen, Ausrüstung aufgesetzt</summary>
    public Mesh Figure(bool de, bool tanker, string weapon, bool lo)
    {
        Color coat = tanker ? (de ? new(0.020f, 0.020f, 0.024f) : new(0.045f, 0.035f, 0.028f)) : de ? new(0.108f, 0.128f, 0.098f) : new(0.168f, 0.148f, 0.080f), trou = tanker ? coat.Lightened(0.01f) : de ? new(0.145f, 0.150f, 0.138f) : coat.Darkened(0.10f), boot = new(0.026f, 0.021f, 0.018f), helm = de ? new(0.078f, 0.088f, 0.074f, 0.8f) : new(0.092f, 0.098f, 0.060f, 0.8f), can = de ? new(0.13f, 0.14f, 0.11f, 0.8f) : new(0.20f, 0.185f, 0.12f), bag = de ? new(0.175f, 0.155f, 0.095f) : new(0.21f, 0.18f, 0.11f), putt = de ? boot : tanker ? boot : new(0.150f, 0.130f, 0.075f), dark = coat.Darkened(0.35f);
        var k = new MeshKit { Weld = true }; int S(int n) => lo ? Math.Max(4, n / 2) : n; int bone = -1, from = 0; void B(int b) { if (bone >= 0) k.Transform(from, Bind[bone]); bone = b; from = k.Count; if (b >= 0) k.Tag = new Vector2(b, 0); }
        // ---- Rumpf, Rock, Beine, Arme
        var o = new Blob(Bind, (0, 1), (1, 2), (1, 3), (3, 4), (1, 5), (5, 6), (0, 7), (7, 8), (0, 9), (9, 10)) { Soft = 0.045f };
        o.Egg(1, V(0.004f, 0.25f, 0), V(0.122f, 0.20f, 0.170f), coat); o.Egg(1, V(0.018f, 0.32f, -0.07f), V(0.095f, 0.11f, 0.095f), coat); o.Egg(1, V(0.018f, 0.32f, 0.07f), V(0.095f, 0.11f, 0.095f), coat); o.Cone(1, V(-0.012f, 0.405f, -0.145f), 0.062f, V(-0.012f, 0.405f, 0.145f), 0.062f, coat); o.Cone(1, V(-0.02f, 0.44f, -0.05f), 0.060f, V(-0.02f, 0.44f, 0.05f), 0.060f, coat); o.Egg(1, V(-0.03f, 0.30f, 0), V(0.10f, 0.17f, 0.165f), coat); o.Egg(1, V(0.008f, 0.05f, 0), V(0.126f, 0.14f, 0.166f), coat); o.Egg(1, V(0.008f, 0.14f, 0), V(0.122f, 0.13f, 0.165f), coat);
        o.Tube(1, V(0.0f, 0, 0), 0.455f, new(0.070f, 0.072f), 0.505f, new(0.064f, 0.066f), dark.Lightened(0.02f), 0.012f);
        if (tanker) { o.Egg(0, V(0, 0.0f, 0), V(0.125f, 0.13f, 0.170f), trou); o.Tube(0, V(0, 0, 0), 0.03f, new(0.135f, 0.180f), 0.09f, new(0.128f, 0.170f), coat, 0.02f); } else { o.Egg(0, V(0, 0.02f, 0), V(0.118f, 0.12f, 0.163f), trou, 0, 0.02f); o.Tube(0, V(0, 0, 0), -0.165f, new(0.163f, 0.218f), 0.06f, new(0.118f, 0.160f), coat, 0.015f); }
        foreach (int s in new[] { -1, 1 })
        {
            int th = s < 0 ? 7 : 9, sh = th + 1, ua = s < 0 ? 3 : 5, fa = ua + 1;
            o.Cone(th, V(0.0f, 0.02f, 0), 0.094f, V(0.004f, -0.41f, 0), 0.062f, trou); o.Egg(th, V(0.020f, -0.16f, s * 0.006f), V(0.075f, 0.17f, 0.078f), trou); o.Egg(th, V(-0.025f, -0.06f, 0), V(0.085f, 0.13f, 0.085f), trou); o.Egg(th, V(0.012f, -0.425f, 0), V(0.064f, 0.075f, 0.060f), trou);
            if (de && !tanker) { o.Egg(sh, V(0.0f, -0.05f, 0), V(0.070f, 0.075f, 0.068f), trou, 0, 0.02f); o.Tube(sh, V(-0.004f, 0, 0), -0.40f, new(0.050f, 0.046f), -0.085f, new(0.071f, 0.068f), boot, 0.008f); o.Egg(sh, V(-0.018f, -0.17f, 0), V(0.062f, 0.13f, 0.060f), boot, 0, 0.02f); }
            else { o.Cone(sh, V(0, -0.02f, 0), 0.060f, V(-0.004f, -0.36f, 0), 0.043f, putt); o.Egg(sh, V(-0.022f, -0.14f, 0), V(0.056f, 0.12f, 0.055f), putt); if (tanker) o.Tube(sh, V(0, 0, 0), -0.40f, new(0.062f, 0.058f), -0.02f, new(0.066f, 0.064f), trou, 0.01f); }
            o.Cone(sh, V(-0.025f, -0.425f, 0), 0.044f, V(0.060f, -0.448f, s * 0.004f), 0.041f, boot, 1, 0.03f); o.Cone(sh, V(0.05f, -0.455f, s * 0.004f), 0.040f, V(0.135f, -0.463f, s * 0.010f), 0.034f, boot, 1.12f, 0.03f);
            o.Egg(ua, V(-0.004f, -0.015f, s * 0.004f), V(0.062f, 0.072f, 0.057f), coat); o.Cone(ua, V(0, -0.02f, 0), 0.055f, V(0, -0.25f, 0), 0.049f, coat); o.Egg(ua, V(0.012f, -0.13f, 0), V(0.050f, 0.10f, 0.050f), coat); o.Egg(ua, V(-0.010f, -0.262f, 0), V(0.050f, 0.050f, 0.048f), coat);
            o.Cone(fa, V(0, -0.01f, 0), 0.050f, V(0, -0.215f, 0), 0.037f, coat); o.Egg(fa, V(-0.004f, -0.075f, 0), V(0.049f, 0.085f, 0.047f), coat); o.Tube(fa, V(0, 0, 0), -0.236f, new(0.040f, 0.041f), -0.165f, new(0.043f, 0.044f), coat.Darkened(0.08f), 0.006f);
        }
        o.Mesh(k, lo ? 0.046f : 0.0165f, 0.045f); B(-1);
        // ---- Hände: Handteller, vier gekrümmte Finger, Daumen
        foreach (int s in new[] { -1, 1 }) { int fa = s < 0 ? 4 : 6; if (lo) { B(fa); k.Ball(V(0.01f, -0.275f, 0), new(0.03f, 0.052f, 0.034f), 6, Skin); B(-1); continue; } var h = new Blob(Bind) { Soft = 0.010f }; h.Cone(fa, V(0, -0.225f, 0), 0.026f, V(0.002f, -0.255f, 0), 0.027f, Skin); h.Egg(fa, V(0.004f, -0.268f, 0), V(0.020f, 0.036f, 0.036f), Skin); for (int f = 0; f < 4; f++) { float z = -0.027f + f * 0.018f, q = f is 0 or 3 ? 0.9f : 1; h.Cone(fa, V(0.004f, -0.292f, z), 0.0098f, V(0.028f, -0.312f * (0.985f + 0.015f * q), z), 0.0092f, Skin, 1, 0.004f); h.Cone(fa, V(0.028f, -0.312f * (0.985f + 0.015f * q), z), 0.0092f, V(0.047f, -0.296f, z * 0.9f), 0.0082f, Skin, 1, 0.004f); } h.Cone(fa, V(0.010f, -0.250f, -s * 0.026f), 0.012f, V(0.040f, -0.274f, -s * 0.034f), 0.0095f, Skin, 1, 0.008f); h.Mesh(k, 0.0075f); }
        // ---- Kopf: Schädel, Kiefer, Nase, Brauen, Ohren, Hals
        float y2 = 1.47f; if (lo) { B(2); k.Rod(P(-0.005, 0, -0.03), P(0.005, 0, 0.1), 0.057, Skin, 6); k.Ball(P(0.013, 0, 1.63 - y2), new Vector3(0.095f, 0.115f, 0.078f), 8, Skin); B(-1); }
        else
        {
            var h = new Blob(Bind) { Soft = 0.022f }; Color lip = new(0.36f, 0.17f, 0.13f), beard = Skin.Lerp(new Color(0.20f, 0.16f, 0.13f), 0.28f); h.Cone(2, V(-0.012f, -0.03f, 0), 0.056f, V(0.0f, 0.09f, 0), 0.050f, Skin); h.Egg(2, V(-0.008f, 0.190f, 0), V(0.092f, 0.092f, 0.074f), Skin); h.Egg(2, V(0.026f, 0.142f, 0), V(0.066f, 0.080f, 0.060f), Skin); h.Egg(2, V(0.040f, 0.082f, 0), V(0.044f, 0.030f, 0.044f), beard); h.Egg(2, V(0.070f, 0.072f, 0), V(0.018f, 0.016f, 0.020f), beard, 0, 0.018f);
            h.Cone(2, V(0.088f, 0.160f, 0), 0.0095f, V(0.106f, 0.124f, 0), 0.0135f, Skin, 1, 0.012f); h.Egg(2, V(0.094f, 0.119f, 0), V(0.013f, 0.009f, 0.018f), Skin, 0, 0.010f); h.Egg(2, V(0.078f, 0.172f, 0), V(0.016f, 0.011f, 0.050f), Skin, 0, 0.018f); foreach (int s in new[] { -1, 1 }) { h.Egg(2, V(0.062f, 0.124f, s * 0.038f), V(0.025f, 0.022f, 0.018f), Skin, 0, 0.02f); h.Egg(2, V(0.0f, 0.140f, s * 0.074f), V(0.018f, 0.030f, 0.009f), Skin, -12, 0.006f); } h.Egg(2, V(0.0835f, 0.0975f, 0), V(0.010f, 0.0065f, 0.020f), lip, 0, 0.006f); h.Mesh(k, 0.0078f);
            B(2); foreach (int s in new[] { -1, 1 }) { k.Ball(V(0.0775f, 0.1535f, s * 0.030f), new(0.010f, 0.0072f, 0.0118f), 8, new Color(0.45f, 0.42f, 0.38f)); k.Ball(V(0.0845f, 0.1535f, s * 0.030f), new(0.0042f, 0.0052f, 0.0052f), 6, new Color(0.03f, 0.035f, 0.04f)); k.Rod(V(0.0885f, 0.1735f, s * 0.013f), V(0.0785f, 0.176f, s * 0.049f), 0.0042, new Color(0.10f, 0.065f, 0.04f), 5, 0.0028); } k.Ovals(new[] { (0.150, 0.100, 0.080, -0.016), (0.20, 0.102, 0.081, -0.012) }, 16, new Color(0.09f, 0.06f, 0.038f), c => c > 0.2 ? -0.045 : 0.035);
        }
        // ---- Bluse: Kragen, Knopfleiste, Taschen, Schulterklappen
        B(1); if (!lo)
        {
            foreach (int s in new[] { -1, 1 }) { k.Extrude(new Vector2[] { new(0.030f, 0.468f), new(0.092f, 0.430f), new(0.100f, 0.462f), new(0.060f, 0.505f) }, s > 0 ? 0.008 : -0.056, s > 0 ? 0.056 : -0.008, de && !tanker ? new Color(0.055f, 0.070f, 0.055f) : dark, 0.006); if (!tanker) { k.Box(0.100, 0.137, s * 0.075 - 0.040, s * 0.075 + 0.040, 0.235, 0.325, coat.Darkened(0.05f), 0.012); k.Box(0.108, 0.141, s * 0.075 - 0.042, s * 0.075 + 0.042, 0.305, 0.334, coat.Darkened(0.12f), 0.008); k.Ball(V(0.142f, 0.312f, s * 0.075f), Vector3.One * 0.007f, 6, Tin); } k.Rod(V(-0.018f, 0.452f, s * 0.085f), V(-0.010f, 0.470f, s * 0.175f), 0.014, de ? new Color(0.05f, 0.065f, 0.05f) : dark, 6, 0.012); }
            k.Box(0.128, 0.136, -0.012, 0.012, 0.03, 0.40, dark, 0.003); for (int i = 0; i < 5; i++) k.Ball(V(0.137f - (i == 4 ? 0.014f : i == 0 ? 0.010f : 0), 0.08f + i * 0.078f, 0), new(0.005f, 0.0085f, 0.0085f), 6, Tin);
        }
        // ---- Koppel und Ausrüstung
        B(0); k.Ovals(new[] { (0.030, 0.138, 0.182, 0.002), (0.030, 0.143, 0.187, 0.002), (0.074, 0.141, 0.184, 0.002), (0.074, 0.134, 0.178, 0.002) }, S(22), de ? Lea : new Color(0.12f, 0.065f, 0.03f)); if (!lo) k.Box(0.140, 0.150, -0.028, 0.028, 0.030, 0.074, Tin, 0.004);
        if (!tanker)
        {
            Color lt = de ? Lea : new Color(0.12f, 0.065f, 0.03f); B(1); foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < (lo ? 1 : 3); i++) { double y = s * (0.055 + i * 0.047); k.Box(0.108 - i * i * 0.008, 0.166 - i * i * 0.010, y - (lo ? -0.02 : 0.021), y + (lo ? 0.10 : 0.021), -0.055, 0.030, lt, 0.007); if (!lo) k.Box(0.150 - i * i * 0.010, 0.169 - i * i * 0.010, y - 0.0215, y + 0.0215, 0.002, 0.032, lt.Lightened(0.02f), 0.004); }
                if (!lo) { k.Rod(V(0.132f, 0.03f, s * 0.085f), V(0.128f, 0.24f, s * 0.090f), 0.0105, lt, 5); k.Rod(V(0.128f, 0.24f, s * 0.090f), V(0.075f, 0.405f, s * 0.098f), 0.0105, lt, 5); k.Rod(V(0.075f, 0.405f, s * 0.098f), V(-0.012f, 0.474f, s * 0.094f), 0.0105, lt, 5); k.Rod(V(-0.012f, 0.474f, s * 0.094f), V(-0.112f, 0.38f, s * 0.05f), 0.0105, lt, 5); k.Rod(V(-0.112f, 0.38f, s * 0.05f), V(-0.140f, 0.02f, s * 0.02f), 0.0105, lt, 5); } }
            if (de)
            {
                // Tragebüchse der Gasmaske, Zeltbahn und Kochgeschirr am Sturmgepäck, Brotbeutel mit Feldflasche, Klappspaten mit Seitengewehr
                k.Rod(P(-0.175, 0.155, 0.02), P(-0.165, -0.105, -0.005), 0.056, can, S(14)); if (!lo) { k.Rod(P(-0.175, 0.158, 0.02), P(-0.1755, 0.172, 0.021), 0.059, can.Darkened(0.1f), 14); foreach (double y in new[] { 0.10, 0.02, -0.06 }) k.Rod(P(-0.172, y, 0.015), P(-0.1725, y - 0.007, 0.0145), 0.058, can.Darkened(0.18f), 14); } k.Rod(P(-0.155, -0.12, 0.165), P(-0.155, 0.12, 0.165), 0.050, bag.Darkened(0.2f), S(10)); if (!lo) { foreach (int s in new[] { -1, 1 }) k.Rod(P(-0.155, s * 0.065, 0.165), P(-0.155, s * 0.08, 0.165), 0.053, Lea, 10); k.Ovals(new[] { (0.225, 0.040, 0.072, -0.165), (0.335, 0.040, 0.072, -0.165), (0.34, 0.034, 0.066, -0.165), (0.341, 0.001, 0.001, -0.165) }, 14, new Color(0.075f, 0.082f, 0.070f)); }
                B(0); k.Box(-0.185, -0.105, 0.035, 0.195, -0.150, 0.040, bag, 0.022); if (!lo) { k.Ovals(new[] { (-0.115, 0.022, 0.045, -0.190), (-0.095, 0.036, 0.055, -0.194), (-0.010, 0.038, 0.057, -0.194), (0.022, 0.020, 0.026, -0.190), (0.045, 0.014, 0.014, -0.186), (0.046, 0.001, 0.001, -0.186) }, 12, new Color(0.10f, 0.075f, 0.05f)); k.Box(-0.10, -0.02, -0.215, -0.192, -0.235, -0.055, Lea, 0.01); k.Rod(P(-0.055, -0.205, -0.05), P(-0.052, -0.200, 0.12), 0.011, WoodC, 6); k.Rod(P(-0.005, -0.212, 0.02), P(-0.02, -0.216, -0.23), 0.012, Lea, 6, 0.009); }
            }
            else
            {
                // Tornister wz. 33 mit aufgerollter Decke, Brotbeutel, Spaten
                k.Box(-0.265, -0.125, -0.145, 0.145, 0.090, 0.395, bag, 0.028); if (!lo) { k.Box(-0.275, -0.255, -0.150, 0.150, 0.20, 0.40, bag.Darkened(0.12f), 0.012); foreach (int s in new[] { -1, 1 }) k.Box(-0.281, -0.270, s * 0.075 - 0.010, s * 0.075 + 0.010, 0.10, 0.40, new Color(0.12f, 0.065f, 0.03f), 0.003); } int g0 = 0; Vector3 pv = default; foreach (var (yy, hh) in new[] { (-0.165, 0.12), (-0.172, 0.30), (-0.14, 0.415), (0.0, 0.440), (0.14, 0.415), (0.172, 0.30), (0.165, 0.12) }) { var p = P(-0.20, yy, hh); if (g0++ > 0) k.Rod(pv, p, 0.040, new Color(0.125f, 0.112f, 0.072f), S(10)); if (g0 > 1 && g0 < 7) k.Ball(p, Vector3.One * 0.040f, S(10), new Color(0.125f, 0.112f, 0.072f)); pv = p; }
                B(0); k.Box(-0.185, -0.110, -0.185, -0.020, -0.165, 0.030, bag, 0.018); if (!lo) { k.Box(-0.07, 0.01, 0.190, 0.212, -0.24, -0.06, new Color(0.12f, 0.065f, 0.03f), 0.01); k.Rod(P(-0.03, 0.203, -0.05), P(-0.028, 0.200, 0.10), 0.011, WoodC, 6); }
            }
            if (!lo) { B(0); foreach (int s in new[] { -1, 1 }) k.Box(0.120, 0.152, s * 0.105 - 0.048, s * 0.105 + 0.048, -0.125, -0.035, coat.Darkened(0.06f), 0.012); }
        }
        // ---- Helm
        B(2); int hs = S(28); if (tanker && de) { k.Ovals(new[] { (1.662 - y2, 0.101, 0.086, -0.004), (1.690 - y2, 0.113, 0.098, -0.006), (1.725 - y2, 0.126, 0.112, -0.012), (1.752 - y2, 0.110, 0.098, -0.016), (1.765 - y2, 0.06, 0.055, -0.016), (1.766 - y2, 0.001, 0.001, -0.016) }, hs, new Color(0.018f, 0.018f, 0.020f)); if (!lo) k.Ball(P(0.108, 0, 1.70 - y2), new(0.004f, 0.010f, 0.014f), 6, Tin); }
        else if (de) { k.Ovals(new[] { (1.640 - y2, 0.157, 0.140, -0.024), (1.648 - y2, 0.155, 0.137, -0.022), (1.676 - y2, 0.139, 0.121, -0.013), (1.700 - y2, 0.131, 0.114, -0.009), (1.738 - y2, 0.120, 0.105, -0.007), (1.768 - y2, 0.096, 0.084, -0.006), (1.790 - y2, 0.058, 0.051, -0.006), (1.800 - y2, 0.022, 0.019, -0.006), (1.802 - y2, 0.001, 0.001, -0.006) }, hs, helm, c => c > 0.62 ? -0.010 : 0.052 * Math.Pow(Math.Clamp((0.62 - c) / 0.75, 0, 1), 0.8)); if (!lo) foreach (int s in new[] { -1, 1 }) k.Ball(P(0.02, s * 0.118, 1.703 - y2), new(0.006f, 0.006f, 0.004f), 6, helm.Darkened(0.2f)); }
        else { k.Ovals(new[] { (1.650 - y2, 0.148, 0.131, -0.014), (1.657 - y2, 0.146, 0.129, -0.013), (1.678 - y2, 0.131, 0.113, -0.010), (1.71 - y2, 0.124, 0.108, -0.008), (1.745 - y2, 0.108, 0.094, -0.008), (1.775 - y2, 0.072, 0.064, -0.008), (1.792 - y2, 0.030, 0.027, -0.008), (1.795 - y2, 0.001, 0.001, -0.008) }, hs, helm, c => 0.012 * (1 - c)); }
        if (!lo && !(tanker && de)) foreach (int s in new[] { -1, 1 }) { k.Rod(V(0.012f, 0.185f, s * 0.082f), V(0.046f, 0.085f, s * 0.050f), 0.0055, Lea, 4); k.Rod(V(0.046f, 0.085f, s * 0.050f), V(0.066f, 0.052f, 0), 0.0055, Lea, 4); }
        // ---- Sohlen und Absätze
        if (!lo) foreach (int b in new[] { 8, 10 }) { B(b); int s = b == 8 ? -1 : 1; k.Box(0.02, 0.170, -0.040 + s * 0.008, 0.040 + s * 0.008, -0.503, -0.488, boot.Darkened(0.4f), 0.006); k.Box(-0.072, 0.0, -0.034, 0.034, -0.503, -0.468, boot.Darkened(0.4f), 0.006); }
        B(11); Weapon(k, weapon, lo); B(-1); return k.Build(Material());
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
        { var ft = new Vector3[4]; for (int i = 0; i < 4; i++) ft[i] = new Vector3(Hip[i].x, 0.001f, Hip[i].z); Bind = Solve(0, 0, 0, ft); }
        Vector3[] F(float t, float[] ph, float stride, float lift, float duty) { var o = new Vector3[4]; for (int i = 0; i < 4; i++) { float p = Mathf.PosMod(t + ph[i], 1), x, y = 0.05f; if (p < duty) x = Mathf.Lerp(stride, -stride, p / duty); else { float q = (p - duty) / (1 - duty); x = Mathf.Lerp(-stride, stride, q * q * (3 - 2 * q)); y += lift * MathF.Sin(q * Mathf.Pi); } o[i] = new Vector3(Hip[i].x + x, y, Hip[i].z); } return o; }
        Add("stand", 8, 6, t => Solve(-0.02f, 0, 4 * MathF.Sin(t * Mathf.Tau) - 8, F(0, new[] { 0.25f, 0.27f, 0.25f, 0.22f }, 0.0001f, 0, 1))); Add("walk", 16, 1, t => Solve(-0.02f + 0.012f * MathF.Sin(t * 2 * Mathf.Tau), 0, 4 * MathF.Sin(t * 2 * Mathf.Tau) - 4, F(t, new[] { 0.25f, 0.75f, 0f, 0.5f }, 0.30f, 0.16f, 0.62f))); Add("trot", 16, 1, t => Solve(0.0f + 0.045f * MathF.Sin(t * 2 * Mathf.Tau), 0, 2, F(t, new[] { 0f, 0.5f, 0.5f, 0f }, 0.38f, 0.28f, 0.48f))); Add("gallop", 16, 1, t => Solve(0.02f + 0.07f * MathF.Sin(t * Mathf.Tau), 5 * MathF.Sin(t * Mathf.Tau + 1), -10 + 6 * MathF.Sin(t * Mathf.Tau), F(t, new[] { 0.55f, 0.65f, 0f, 0.1f }, 0.62f, 0.38f, 0.34f)));
        Add("dead", 1, 1, _ => { var r = Solve(0, 0, 0, F(0, new[] { 0.1f, 0.4f, 0.2f, 0.6f }, 0.3f, 0, 1)); var q = new Transform3D(RX(88), new Vector3(0, 0.3f, -0.9f)); for (int i = 0; i < r.Length; i++) r[i] = q * r[i]; return r; });
    }
    /// <summary>Pferd aus Muskelpartien; Fellfarbe kommt je Tier im Shader (Farbe mit Alpha 0,4 = Fell)</summary>
    public Mesh Horse(bool saddle, bool lo)
    {
        static Color H(float a) => new(a, a, a, 0.4f); Color c = H(1), low = H(0.42f), dk = H(0.16f), hoof = new(0.055f, 0.045f, 0.035f), lea = new(0.075f, 0.040f, 0.022f), hair = H(0.10f); var k = new MeshKit { Weld = true }; int S(int n) => lo ? Math.Max(4, n / 2) : n; int bone = -1, from = 0; void B(int b) { if (bone >= 0) k.Transform(from, Bind[bone]); bone = b; from = k.Count; if (b >= 0) k.Tag = new Vector2(b, 0); }
        Vector3 M(float x, float y, float z = 0) => new(x, y - HY, z); Vector3 N(float x, float y, float z = 0) => new(x - 0.68f, y - 1.32f, z);
        var o = new Blob(Bind, (0, 1), (0, 2), (2, 3), (0, 4), (4, 5), (0, 6), (6, 7), (0, 8), (8, 9), (0, 10)) { Soft = 0.11f };
        o.Egg(0, M(0.22f, 1.17f), new(0.50f, 0.285f, 0.235f), c); o.Egg(0, M(-0.16f, 1.13f), new(0.50f, 0.275f, 0.262f), c); o.Egg(0, M(-0.46f, 1.24f), new(0.36f, 0.21f, 0.215f), c); o.Egg(0, M(-0.72f, 1.29f), new(0.28f, 0.215f, 0.215f), c, -14); o.Egg(0, M(0.40f, 1.42f), new(0.27f, 0.105f, 0.075f), c, -8); o.Egg(0, M(0.70f, 1.14f), new(0.16f, 0.20f, 0.155f), c); o.Egg(0, M(0.30f, 0.98f), new(0.34f, 0.10f, 0.12f), c);
        foreach (int s in new[] { -1, 1 }) { o.Egg(0, M(-0.74f, 1.14f, s * 0.115f), new(0.23f, 0.29f, 0.115f), c, 10); o.Egg(0, M(0.56f, 1.19f, s * 0.115f), new(0.16f, 0.30f, 0.090f), c, 18); o.Egg(0, M(0.76f, 1.10f, s * 0.075f), new(0.095f, 0.13f, 0.08f), c, 0, 0.05f); }
        o.Cone(1, N(0.60f, 1.26f), 0.225f, N(0.86f, 1.52f), 0.160f, c, 0.62f); o.Cone(1, N(0.84f, 1.50f), 0.165f, N(1.12f, 1.80f), 0.100f, c, 0.62f); o.Cone(1, N(0.58f, 1.42f), 0.085f, N(1.06f, 1.86f), 0.055f, c, 0.6f); o.Egg(1, N(1.15f, 1.82f), new(0.105f, 0.085f, 0.075f), c, -25, 0.05f);
        o.Egg(1, N(1.225f, 1.715f), new(0.115f, 0.125f, 0.078f), c, -40, 0.04f); o.Cone(1, N(1.24f, 1.765f), 0.075f, N(1.47f, 1.495f), 0.052f, c, 0.88f, 0.04f); o.Cone(1, N(1.21f, 1.655f), 0.045f, N(1.43f, 1.435f), 0.032f, c, 1, 0.04f); o.Egg(1, N(1.505f, 1.452f), new(0.060f, 0.055f, 0.054f), low, -45, 0.03f); o.Egg(1, N(1.475f, 1.408f), new(0.036f, 0.026f, 0.034f), low, -45, 0.02f); foreach (int s in new[] { -1, 1 }) o.Egg(1, N(1.262f, 1.776f, s * 0.062f), new(0.032f, 0.024f, 0.020f), c, -45, 0.02f);
        for (int i = 0; i < 4; i++)
        {
            int u = 2 + i * 2, l = u + 1; bool fore = i < 2; int s = i % 2 == 0 ? -1 : 1; Vector3 V(float x, float y, float z = 0) => new(x, y, z);
            if (fore) { o.Cone(u, V(0, 0.02f), 0.105f, V(0.004f, -0.26f), 0.070f, c, 0.85f, 0.07f); o.Cone(u, V(0.004f, -0.24f), 0.070f, V(0, -0.47f), 0.049f, c, 0.9f, 0.05f); o.Egg(u, V(0.008f, -0.50f), new(0.056f, 0.062f, 0.048f), low, 0, 0.03f); o.Cone(l, V(0, -0.04f), 0.044f, V(-0.004f, -0.33f), 0.033f, dk, 0.85f, 0.03f); o.Cone(l, V(-0.022f, -0.08f), 0.018f, V(-0.022f, -0.32f), 0.017f, dk, 1, 0.02f); }
            else { o.Cone(u, V(0.02f, 0.0f), 0.170f, V(0.03f, -0.24f), 0.100f, c, 0.70f, 0.09f); o.Cone(u, V(0.02f, -0.22f), 0.098f, V(-0.012f, -0.46f), 0.052f, c, 0.80f, 0.06f); o.Egg(u, V(-0.018f, -0.49f), new(0.062f, 0.068f, 0.046f), low, 0, 0.03f); o.Cone(u, V(-0.055f, -0.43f), 0.020f, V(-0.075f, -0.455f), 0.026f, low, 1, 0.03f); o.Cone(l, V(-0.008f, -0.03f), 0.050f, V(-0.004f, -0.33f), 0.036f, dk, 0.85f, 0.03f); o.Cone(l, V(-0.032f, -0.05f), 0.020f, V(-0.026f, -0.32f), 0.018f, dk, 1, 0.02f); }
            o.Egg(l, V(-0.006f, -0.365f), new(0.044f, 0.044f, 0.040f), dk, 0, 0.025f); o.Cone(l, V(-0.002f, -0.375f), 0.034f, V(0.036f, -0.455f), 0.037f, dk, 1, 0.02f);
        }
        o.Mesh(k, lo ? 0.062f : 0.030f, 0.10f); B(-1);
        for (int i = 0; i < 4; i++) { B(3 + i * 2); int n = k.Count; k.Lathe(Vector3.Zero, Vector3.Down, new[] { (0.044, 0.0), (0.066, 0.085), (0.060, 0.092), (0.0, 0.092) }, S(14), hoof); k.Transform(n, new Transform3D(new Basis(Vector3.Back, 0.10f), new Vector3(0.036f, -0.455f, 0))); }
        // Kopf: Ohren, Augen, Nüstern
        B(1); foreach (int s in new[] { -1, 1 }) { k.Lathe(N(1.115f, 1.875f, s * 0.042f), new Vector3(0.10f, 1, s * 0.16f), new[] { (0.018, 0.0), (0.031, 0.05), (0.024, 0.10), (0.0, 0.155) }, S(10), c); if (!lo) { k.Lathe(N(1.128f, 1.885f, s * 0.044f), new Vector3(0.10f, 1, s * 0.16f), new[] { (0.010, 0.0), (0.020, 0.05), (0.013, 0.09), (0.0, 0.125) }, 8, dk); k.Ball(N(1.272f, 1.768f, s * 0.0725f), new(0.019f, 0.017f, 0.011f), 10, new Color(0.012f, 0.009f, 0.008f, 0.5f)); k.Ball(N(1.531f, 1.462f, s * 0.031f), new(0.013f, 0.018f, 0.011f), 8, new Color(0.012f, 0.01f, 0.01f)); } }
        // Mähne und Schopf aus Strähnen
        var rn = new Random(5); float R(float a, float b) => a + (b - a) * (float)rn.NextDouble(); int ms = lo ? 26 : 120; for (int i = 0; i < ms; i++) { float t = i / (float)(ms - 1); var a = N(0.54f, 1.485f).Lerp(N(1.105f, 1.930f), t) + new Vector3(-0.035f * MathF.Sin(t * Mathf.Pi), 0.028f * MathF.Sin(t * Mathf.Pi), 0); float L = R(0.17f, 0.27f) * (1 - 0.35f * t), w = lo ? 0.045f : 0.018f; var side = new Vector3(0.66f, 0.72f, 0) * w; var m = a + new Vector3(R(-0.02f, 0.03f), -L * 0.35f, 0.062f + R(0, 0.022f)); var e = a + new Vector3(R(-0.05f, 0.03f), -L, 0.090f + R(0, 0.035f)); foreach (int f in new[] { 1, -1 }) { k.Quad(a - side, a + side, m + side * 0.8f, m - side * 0.8f, new Vector3(0, 0.3f, f), hair); k.Tri(m - side * 0.8f, m + side * 0.8f, e, new Vector3(0, 0, f), hair); } } for (int i = 0; i < (lo ? 3 : 14); i++) { var a = N(1.15f, 1.915f, R(-0.02f, 0.02f)); var e = N(1.27f + R(-0.02f, 0.02f), 1.80f + R(-0.02f, 0.03f), R(-0.035f, 0.035f)); var w = Vector3.Back * 0.012f; k.Quad(a - w, a + w, e + w * 0.4f, e - w * 0.4f, new Vector3(1, 1, 0), hair); }
        // Schweif
        B(10); k.Rod(new Vector3(0.05f, 0.02f, 0), new Vector3(-0.07f, -0.10f, 0), 0.036, dk, S(8), 0.030); int ts = lo ? 12 : 54; for (int i = 0; i < ts; i++) { float a = R(0, 6.28f), q = R(0.2f, 1); var p0 = new Vector3(-0.045f - 0.03f * q, -0.05f - 0.05f * q, 0) + new Vector3(MathF.Cos(a) * 0.022f, 0, MathF.Sin(a) * 0.024f); var p1 = p0 + new Vector3(-0.075f + MathF.Cos(a) * 0.045f, -0.30f, MathF.Sin(a) * 0.055f); var p2 = p1 + new Vector3(0.02f + MathF.Cos(a) * 0.02f, R(-0.42f, -0.28f), MathF.Sin(a) * 0.01f); var w = new Vector3(-MathF.Sin(a), 0, MathF.Cos(a)) * (lo ? 0.03f : 0.014f); var h = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); foreach (int f in new[] { 1, -1 }) { k.Quad(p0 - w, p0 + w, p1 + w, p1 - w, h * f, hair); k.Tri(p1 - w, p1 + w, p2, h * f, hair); } }
        // Zaum
        void Strap(Vector3 a, Vector3 b, double r = 0.008) => k.Rod(a, b, r, lea, 5); B(1); if (!lo) foreach (int s in new[] { -1, 1 }) { Strap(N(1.125f, 1.892f, s * 0.05f), N(1.235f, 1.735f, s * 0.083f)); Strap(N(1.235f, 1.735f, s * 0.083f), N(1.415f, 1.475f, s * 0.058f)); Strap(N(1.185f, 1.862f, s * 0.066f), N(1.225f, 1.868f, 0)); Strap(N(1.405f, 1.625f, 0), N(1.360f, 1.545f, s * 0.060f)); Strap(N(1.360f, 1.545f, s * 0.060f), N(1.325f, 1.505f, 0)); k.Lathe(N(1.425f, 1.462f, s * 0.062f), Vector3.Back, new[] { (0.014, -0.003), (0.020, -0.003), (0.020, 0.003), (0.014, 0.003), (0.014, -0.003) }, 10, new Color(0.2f, 0.19f, 0.17f, 0.5f)); Strap(N(1.425f, 1.462f, s * 0.062f), N(0.80f, 1.60f, s * 0.115f), 0.006); }
        if (saddle)
        {
            // Armeesattel: Woilach, Sitz mit Vorder- und Hinterzwiesel, Packtaschen, Bügel, Mantelrolle
            B(0); Color wl = new(0.13f, 0.125f, 0.085f), bagc = new(0.095f, 0.052f, 0.028f); Vector3[] Arch(float x, float lift, float down) { var l = new List<Vector3>(); for (int i = -6; i <= 6; i++) { float a = i / 6f * 1.45f; l.Add(new Vector3(x, 0.145f + lift + MathF.Cos(a) * 0.31f - (Math.Abs(i) == 6 ? down : 0), MathF.Sin(a) * (0.262f + lift))); } return l.ToArray(); }
            k.Skin(new[] { Arch(-0.50f, 0.006f, 0.02f), Arch(-0.30f, 0.014f, 0.03f), Arch(-0.05f, 0.016f, 0.03f), Arch(0.18f, 0.012f, 0.02f) }, wl, false, new Vector3(-0.15f, 0, 0)); Vector3[] Seat(float x, float y, float w) { var l = new List<Vector3>(); for (int i = -5; i <= 5; i++) { float a = i / 5f; l.Add(new Vector3(x, y - a * a * 0.12f, a * w)); } return l.ToArray(); } k.Skin(new[] { Seat(-0.36f, 0.590f, 0.13f), Seat(-0.33f, 0.575f, 0.17f), Seat(-0.22f, 0.520f, 0.19f), Seat(-0.10f, 0.505f, 0.18f), Seat(0.02f, 0.525f, 0.15f), Seat(0.08f, 0.575f, 0.10f), Seat(0.10f, 0.585f, 0.07f) }, lea.Lightened(0.03f), false, new Vector3(-0.15f, 0, 0));
            foreach (int s in new[] { -1, 1 }) { k.Extrude(new Vector2[] { new(-0.22f, 0.44f), new(0.05f, 0.46f), new(0.03f, 0.04f), new(-0.14f, 0.02f) }, s * 0.290 - 0.008, s * 0.290 + 0.008, lea, 0.006); if (!lo) { k.Rod(new Vector3(-0.05f, 0.40f, s * 0.305f), new Vector3(-0.02f, -0.10f, s * 0.335f), 0.009, lea, 5); k.Lathe(new Vector3(-0.02f, -0.17f, s * 0.337f), Vector3.Back, new[] { (0.055, -0.012), (0.068, -0.012), (0.068, 0.012), (0.055, 0.012), (0.055, -0.012) }, 14, new Color(0.2f, 0.19f, 0.17f, 0.5f)); } k.Box(-0.66, -0.40, s * 0.292 - 0.055, s * 0.292 + 0.055, 0.02, 0.27, bagc, 0.03); if (!lo) { k.Box(-0.67, -0.39, s * 0.300 - 0.060, s * 0.300 + 0.060, 0.17, 0.285, bagc.Lightened(0.03f), 0.02); foreach (double x in new[] { -0.60, -0.46 }) k.Box(x - 0.012, x + 0.012, s * 0.335 - 0.028, s * 0.335 + 0.030, 0.03, 0.25, lea, 0.003); } }
            k.Rod(new Vector3(-0.47f, 0.52f, -0.27f), new Vector3(-0.47f, 0.52f, 0.27f), 0.066, new Color(0.135f, 0.125f, 0.075f), S(12)); if (!lo) foreach (float z in new[] { -0.15f, 0f, 0.15f }) k.Rod(new Vector3(-0.47f, 0.52f, z - 0.01f), new Vector3(-0.47f, 0.52f, z + 0.01f), 0.069, lea, 12); k.Ovals(new[] { (-0.165, 0.02, 0.10, 0.12), (-0.155, 0.02, 0.265, 0.12), (0.10, 0.02, 0.283, 0.12), (0.30, 0.02, 0.24, 0.12) }, S(16), lea);
        }
        else
        {
            // Kumtgeschirr: gepolsterter Kragen, Zugstränge, Rückenriemen, Hintergeschirr
            B(0); int n0 = k.Count; var ring = new List<Vector3[]>(); int rs = S(22); for (int i = 0; i <= rs; i++) { float a = Mathf.Tau * i / rs, rr = 0.052f; var ce = new Vector3(0, MathF.Cos(a) * 0.335f + 0.02f, MathF.Sin(a) * 0.185f); var ou = new Vector3(0, MathF.Cos(a), MathF.Sin(a)).Normalized(); var q = new Vector3[9]; for (int j = 0; j < 9; j++) { float b = Mathf.Tau * j / 8; q[j] = ce + ou * MathF.Cos(b) * rr + Vector3.Right * MathF.Sin(b) * rr * 1.1f; } ring.Add(q); } for (int i = 0; i < rs; i++) k.Skin(new[] { ring[i], ring[i + 1] }, lea, false, (ring[i][0] + ring[i][4]) / 2); k.Transform(n0, new Transform3D(new Basis(Vector3.Back, 0.42f), new Vector3(0.665f, 0.235f, 0)));
            foreach (int s in new[] { -1, 1 }) { k.Rod(new Vector3(0.66f, 0.12f, s * 0.205f), new Vector3(0.05f, 0.03f, s * 0.285f), 0.013, lea, 5); k.Rod(new Vector3(0.05f, 0.03f, s * 0.285f), new Vector3(-1.02f, -0.10f, s * 0.265f), 0.013, lea, 5); k.Rod(new Vector3(-0.68f, 0.505f, 0), new Vector3(-0.78f, 0.05f, s * 0.262f), 0.010, lea, 5); k.Rod(new Vector3(-0.78f, 0.05f, s * 0.262f), new Vector3(-1.005f, 0.09f, 0), 0.012, lea, 5); } k.Ovals(new[] { (-0.14, 0.022, 0.20, 0.14), (-0.10, 0.022, 0.262, 0.14), (0.10, 0.022, 0.285, 0.14), (0.32, 0.022, 0.235, 0.14), (0.46, 0.022, 0.09, 0.14) }, S(18), lea); k.Rod(new Vector3(0.45f, 0.51f, 0), new Vector3(-0.95f, 0.43f, 0), 0.010, lea, 5);
        }
        B(-1); return k.Build(Material());
    }
}
