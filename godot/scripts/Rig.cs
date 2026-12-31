using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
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
public partial class ManRig : Rig
{
    class P0 { public Vector3 Pel = new(0, 0.93f, 0); public Basis PB = Basis.Identity, CB = Basis.Identity, HB = Basis.Identity; public Vector3 FL = new(0.02f, 0.07f, -0.11f), FR = new(-0.03f, 0.07f, 0.11f), KL = Vector3.Right, KR = Vector3.Right; public Vector3 W = new(0.17f, 1.10f, 0.11f), WD = new(0.55f, 0.50f, -0.62f), WU = Vector3.Up; public Vector3? HL, HR; public Vector3 EL = new(-0.45f, -1, -0.38f), ER = new(-0.8f, -1, 0.40f); public float Grip = 0.33f; }
    /// <summary>Höhe des Halsansatzes in der Grundstellung; darüber sitzt der Kopf</summary>
    const float Kopfansatz = 1.445f;
    const float LT = 0.43f, LS = 0.43f, LA = 0.27f, LF = 0.27f;
    static Transform3D[] Solve(P0 p)
    {
        var r = new Transform3D[12]; var pel = new Transform3D(p.PB, p.Pel); r[0] = pel; var ch = new Transform3D(p.CB, pel * new Vector3(0, 0.07f, 0)); r[1] = ch; r[2] = new Transform3D(p.HB, ch * new Vector3(0.012f, Kopfansatz - 1, 0));
        var wx = p.WD.Normalized(); var wu = (p.WU - wx * p.WU.Dot(wx)).Normalized(); var wpn = new Transform3D(new Basis(wx, wu, wx.Cross(wu)), p.W); r[11] = wpn;
        Vector3 sl = ch * new Vector3(0, 0.388f, -0.192f), sr = ch * new Vector3(0, 0.388f, 0.192f), hl = p.HL ?? wpn * new Vector3(p.Grip, -0.03f, 0), hr = p.HR ?? wpn * new Vector3(-0.02f, -0.045f, 0); (r[3], r[4]) = Two(sl, hl, LA, LF, p.EL, ch.Basis.X, false); (r[5], r[6]) = Two(sr, hr, LA, LF, p.ER, ch.Basis.X, false);
        (r[7], r[8]) = Two(pel * new Vector3(0, 0, -0.095f), p.FL, LT, LS, p.KL, p.KL, true); (r[9], r[10]) = Two(pel * new Vector3(0, 0, 0.095f), p.FR, LT, LS, p.KR, p.KR, true); return r;
    }
    static Vector3 V(float x, float y, float z) => new(x, y, z);
    static readonly float T = Mathf.Tau;
    static (Vector3 l, Vector3 r) Gait(float t, float stride, float lift, float w, float back) { Vector3 F(float ph) { ph = Mathf.PosMod(ph, 1); if (ph < 0.55f) { float q = ph / 0.55f; return V(Mathf.Lerp(stride, -stride, q) + back, 0.07f + (q > 0.75f ? (q - 0.75f) * lift * 0.9f : 0), 0); } else { float q = (ph - 0.55f) / 0.45f, e = q * q * (3 - 2 * q); return V(Mathf.Lerp(-stride, stride, e) + back, 0.07f + lift * MathF.Sin(q * Mathf.Pi) * (1.25f - q * 0.5f) + 0.225f * lift * (1 - q), 0); } } var a = F(t); var b = F(t + 0.5f); a.Z = -w; b.Z = w; return (a, b); }

    /// <summary>Weg je Doppelschritt in m, damit die Füsse beim Gehen und Laufen nicht rutschen</summary>
    public const float CWalk = 1.42f, CJog = 1.93f, CRun = 2.70f, CSneak = 1.12f;
    /// <summary>f/b = Reichweite des Fusses vor und hinter der Hüfte, st = Anteil der Standphase, heel = Fersenhub beim Abrollen, lift = Hub im Schwung</summary>
    static (Vector3 l, Vector3 r) Step(float t, float f, float b, float st, float lift, float heel, float w)
    {
        Vector3 F(float ph)
        {
            ph = Mathf.PosMod(ph, 1); if (ph < st) { float q = ph / st, x = Mathf.Lerp(f, -b, q), up = q < 0.12f ? 0.03f * (1 - q / 0.12f) : q > 0.58f ? heel * MathF.Pow((q - 0.58f) / 0.42f, 1.6f) : 0; return V(x, 0.07f + up, 0); }
            float k = (ph - st) / (1 - st), e = k < 0.5f ? 2 * k * k : 1 - 2 * (1 - k) * (1 - k); e = Mathf.Lerp(k, e, 0.75f); float y = 0.07f + heel * (1 - k) * (1 - k) + lift * MathF.Sin(MathF.Pow(k, 0.72f) * Mathf.Pi) + 0.03f * k; return V(Mathf.Lerp(-b, f, e), y, 0);
        }
        var a = F(t); var c = F(t + 0.5f); a.Z = -w; c.Z = w; return (a, c);
    }
    static P0 Gang(float t, int art)
    {
        // 0 gehen, 1 traben, 2 rennen, 3 geduckt; Becken senkt sich in der Doppelstütze, schwingt über das Standbein und dreht mit dem Schritt
        var p = new P0(); float c1 = MathF.Cos(t * T), s1 = MathF.Sin(t * T), c2 = MathF.Cos(t * 2 * T); (p.FL, p.FR) = art switch { 1 => Step(t, 0.32f, 0.45f, 0.40f, 0.20f, 0.17f, 0.075f), 2 => Step(t, 0.40f, 0.57f, 0.36f, 0.34f, 0.24f, 0.065f), 3 => Step(t, 0.28f, 0.34f, 0.55f, 0.13f, 0.09f, 0.10f), 4 => Step(t, 0.42f, 0.54f, 0.38f, 0.28f, 0.20f, 0.09f), _ => Step(t, 0.34f, 0.44f, 0.55f, 0.10f, 0.13f, 0.075f) };
        switch (art)
        {
            case 1: p.Pel = V(0, 0.888f - 0.030f * MathF.Cos((t - 0.20f) * 2 * T), 0.016f * s1); p.PB = RY(8 * c1) * RX(2.5f * s1) * RZ(-7); p.CB = RY(-9 * c1) * RX(-1.5f * s1) * RZ(-14 + 1.5f * c2); p.HB = RZ(7); break;
            case 2: p.Pel = V(0, 0.880f - 0.036f * MathF.Cos((t - 0.18f) * 2 * T), 0.014f * s1); p.PB = RY(11 * c1) * RX(3 * s1) * RZ(-13); p.CB = RY(-13 * c1) * RX(-2 * s1) * RZ(-23 + 2 * c2); p.HB = RZ(12); break;
            case 3: p.Pel = V(-0.10f, 0.69f - 0.012f * c2, 0.014f * s1); p.PB = RY(6 * c1) * RZ(-26); p.CB = RY(-5 * c1) * RZ(-44); p.HB = RZ(12); break;
            // geduckter Lauf unter Feuer: Kopf und Schultern tief, Blick nach vorn, lange flache Schritte
            case 4: p.Pel = V(-0.06f, 0.785f - 0.026f * MathF.Cos((t - 0.18f) * 2 * T), 0.018f * s1); p.PB = RY(10 * c1) * RX(3 * s1) * RZ(-28); p.CB = RY(-12 * c1) * RX(-3 * s1) * RZ(-50 + 3 * c2); p.HB = RZ(16); p.KL = V(1, 0, -0.14f); p.KR = V(1, 0, 0.14f); break;
            default: p.Pel = V(0, 0.905f - 0.022f * c2, 0.020f * s1); p.PB = RY(7 * c1) * RX(2.5f * s1) * RZ(-2); p.CB = RY(-6 * c1) * RX(-2 * s1) * RZ(-10 + 1.2f * c2); p.HB = RY(-1.5f * c1) * RZ(7 - 0.8f * c2); p.KL = V(1, 0, -0.16f); p.KR = V(1, 0, 0.16f); break;
        }
        return p;
    }

    public ManRig() : base(12)
    {
        Bind = BindPose();
        Add("stand", 8, 4, t => Solve(Stand(t))); 
        Add("ease", 8, 5, t => { var p = Stand(t); p.W = V(0.14f, 0.98f, 0.15f); p.WD = V(0.35f, 0.1f, -0.9f); p.HB = RY(3 * MathF.Sin(t * T)); p.CB = RZ(-2); return Solve(p); });
        // Waffe gesenkt quer vor dem Leib; Gewicht auf dem linken Bein; breitbeinig, Kolben auf der Hüfte
        Add("standb", 8, 5, t => { var p = Stand(t); p.W = V(0.16f, 1.12f, 0.17f); p.WD = V(0.62f, -0.50f, -0.60f); p.CB = RX(3) * RY(4) * RZ(-9); p.HB = RY(-6) * RZ(5); return Solve(p); });
        Add("standc", 8, 6, t => { float a = MathF.Sin(t * T); var p = Stand(t); p.Pel = V(-0.01f, 0.910f + 0.003f * a, -0.026f); p.PB = RX(3) * RZ(-2); p.CB = RX(-4) * RY(9) * RZ(-5 + 0.8f * a); p.FL = V(-0.04f, 0.07f, -0.14f); p.FR = V(0.11f, 0.07f, 0.17f); p.KL = V(1, 0, -0.2f); p.KR = V(1, 0, 0.40f); p.W = V(0.12f, 0.99f, 0.20f); p.WD = V(0.62f, 0.72f, -0.30f); return Solve(p); });
        Add("walk", 24, 1, t => { var p = Gang(t, 0); float c1 = MathF.Cos(t * T); p.W += V(0.015f, -0.02f + 0.012f * MathF.Cos(t * 2 * T + 0.6f), 0.02f * MathF.Sin(t * T)); p.WD += V(0, 0.04f * c1, 0.05f * c1); return Solve(p); });
        Add("jog", 24, 1, t => { var p = Gang(t, 1); float c1 = MathF.Cos(t * T); p.W = V(0.27f, 1.02f + 0.022f * MathF.Cos(t * 2 * T + 0.8f), 0.10f + 0.035f * MathF.Sin(t * T)); p.WD = V(0.66f, 0.40f + 0.05f * c1, -0.62f + 0.06f * c1); return Solve(p); });
        Add("run", 24, 1, t => { var p = Gang(t, 2); float c1 = MathF.Cos(t * T); p.W = V(0.36f, 0.98f + 0.03f * MathF.Cos(t * 2 * T + 0.8f), 0.08f + 0.05f * MathF.Sin(t * T)); p.WD = V(0.78f, 0.22f + 0.07f * c1, -0.58f + 0.08f * c1); return Solve(p); });
        Add("runG", 24, 1, t => { var p = Gang(t, 4); float c1 = MathF.Cos(t * T); p.W = V(0.40f, 0.76f + 0.03f * MathF.Cos(t * 2 * T + 0.8f), 0.12f + 0.05f * MathF.Sin(t * T)); p.WD = V(0.80f, 0.10f + 0.08f * c1, -0.52f + 0.10f * c1); return Solve(p); });
        // ausser Atem: vornübergebeugt, eine Hand auf dem Knie, der Rücken hebt und senkt sich
        Add("schnauf", 16, 1.5f, t => { float a = MathF.Sin(t * T); var p = Stand(0); p.Pel = V(-0.07f, 0.868f + 0.006f * a, 0.01f); p.PB = RZ(-16); p.CB = RY(-6) * RZ(-40 + 4.5f * a); p.HB = RZ(-4 + 5 * a); p.FL = V(0.17f, 0.07f, -0.16f); p.FR = V(-0.08f, 0.07f, 0.16f); p.HL = V(0.20f, 0.60f, -0.15f); p.EL = V(-0.4f, 0.2f, -1); p.W = V(0.24f, 0.43f, 0.27f); p.WD = V(0.02f, 1, -0.05f); p.WU = V(-1, 0, 0); p.HR = V(0.25f, 0.83f + 0.004f * a, 0.26f); p.ER = V(-0.5f, -0.2f, 1); return Solve(p); });
        Add("sneak", 24, 1, t => { var p = Gang(t, 3); p.W = V(0.35f, 0.83f + 0.01f * MathF.Cos(t * 2 * T), 0.10f + 0.015f * MathF.Sin(t * T)); p.WD = V(0.85f, 0.08f, -0.38f); return Solve(p); });
        Add("aim", 1, 1, _ => Solve(Ziel()));
        // ---- Kammerstengel: Waffe etwas senken, hoch, zurück, vor, verriegeln, wieder in den Anschlag
        P0 Bolt(P0 p, float t) { float dip = MathF.Sin(Math.Min(1, t * 1.15f) * Mathf.Pi); p.W += V(-0.015f, -0.045f * dip, 0.015f * dip); p.WD = V(1, 0.10f * dip, -0.05f * dip); p.HB = p.HB * RZ(-4 * dip); var g = V(-0.02f, -0.045f, 0); var h = Key(t, (0, g), (0.16f, V(0.05f, 0.035f, 0.055f)), (0.28f, V(0.045f, 0.075f, 0.03f)), (0.46f, V(-0.085f, 0.075f, 0.03f)), (0.62f, V(0.045f, 0.075f, 0.03f)), (0.74f, V(0.05f, 0.030f, 0.055f)), (0.92f, g), (1, g)); p.HR = p.W + h; return p; }
        Add("aimB", 14, 1.03f, t => Solve(Bolt(Ziel(), t)));
        Add("kneelaimB", 14, 1.03f, t => { return Solve(Bolt(KnieZiel(), t)); });
        Add("proneaimB", 14, 1.03f, t => Solve(Bolt(Prone(), t)));
        // Maschinenpistole im Vorgehen: Schritt wie geduckt, Waffe an der Schulter
        Add("aimwalk", 24, 1, t => { var p = Gang(t, 3); p.Pel.Y += 0.10f; p.CB = RY(-24 - 4 * MathF.Cos(t * T)) * RZ(-20); p.HB = RX(13) * RZ(6); p.W = V(0.44f, 1.315f + 0.008f * MathF.Cos(t * 2 * T), 0.10f); p.WD = Vector3.Right; p.EL = V(0, -1, -0.2f); p.ER = V(-0.3f, -0.6f, 1); return Solve(p); });
        Add("kneel", 8, 5, t => { var p = Kneel(); p.W = V(0.24f, 0.74f, 0.10f); p.WD = V(0.8f, 0.28f, -0.35f); p.HB = RY(3 * MathF.Sin(t * T)); return Solve(p); });
        Add("kneelaim", 1, 1, _ => { return Solve(KnieZiel()); });
        Add("prone", 6, 6, t => { var p = Prone(); p.W = V(0.46f, 0.17f, 0.05f); p.WD = V(1, 0.03f, -0.25f); p.HB = RY(4 * MathF.Sin(t * T)); return Solve(p); });
        Add("proneaim", 1, 1, _ => Solve(Prone()));
        Add("proneaimS", 1, 1, _ => { var p = Prone(); p.Pel = V(-0.38f, -0.02f, 0); p.PB = RZ(-62); p.CB = RZ(-58); p.HB = RZ(-4); p.FL = V(-1.12f, -0.42f, -0.24f); p.FR = V(-1.12f, -0.42f, 0.22f); p.W = V(0.30f, 0.34f, 0.09f); return Solve(p); });
        Add("crawl", 16, 1, t => { var p = Prone(); float s = MathF.Sin(t * T); p.Pel.Y = 0.15f; p.CB = RY(7 * s) * RZ(-79); p.W = V(0.55f, 0.13f, 0.05f + 0.05f * s); p.WD = V(0.45f, 0.05f, -1); p.FL = V(-1.12f + 0.24f * Math.Max(0, s), 0.09f, -0.22f - 0.16f * Math.Max(0, s)); p.FR = V(-1.12f + 0.24f * Math.Max(0, -s), 0.09f, 0.22f + 0.16f * Math.Max(0, -s)); p.KL = V(0.2f, 0, -1); p.KR = V(0.2f, 0, 1); return Solve(p); });
        P0 Dead(int k) { var p = new P0(); if (k == 0) { p.Pel = V(0, 0.12f, 0); p.PB = RZ(90); p.CB = RY(8) * RZ(88); p.HB = RX(35) * RZ(84); p.FL = V(0.80f, 0.07f, -0.24f); p.FR = V(0.62f, 0.07f, 0.28f); p.KL = V(0, 1, -0.4f); p.KR = V(0, 1, 0.5f); p.HL = V(-0.35f, 0.05f, -0.72f); p.HR = V(-0.85f, 0.05f, 0.42f); p.EL = V(0, 0.3f, -1); p.ER = V(0, 0.3f, 1); p.W = V(-0.1f, 0.05f, 0.85f); p.WD = V(0.9f, 0, 0.4f); p.WU = V(0, 0.1f, 1); } if (k == 1) { p.Pel = V(0, 0.12f, 0); p.PB = RZ(-90); p.CB = RY(-10) * RZ(-90); p.HB = RY(50) * RZ(-90); p.FL = V(-0.82f, 0.06f, -0.12f); p.FR = V(-0.66f, 0.08f, 0.34f); p.KL = V(0, -0.2f, -1); p.KR = V(0, 0, 1); p.HL = V(0.95f, 0.05f, -0.3f); p.HR = V(0.25f, 0.05f, 0.5f); p.EL = V(0, 0.1f, -1); p.ER = V(0.3f, 0.1f, 1); p.W = V(0.75f, 0.05f, 0.3f); p.WD = V(0.8f, 0, 0.6f); p.WU = V(0, 0.1f, 1); } if (k == 2) { p.Pel = V(0, 0.17f, 0); p.PB = RZ(90) * RY(70); p.CB = RY(14) * RZ(92) * RY(60); p.HB = RY(20) * RZ(90) * RY(50); p.FL = V(0.55f, 0.08f, -0.42f); p.FR = V(0.66f, 0.12f, -0.2f); p.KL = V(0.2f, 0, -1); p.KR = V(0.2f, 0.2f, -1); p.HL = V(-0.2f, 0.06f, -0.4f); p.HR = V(-0.45f, 0.07f, -0.5f); p.W = V(-0.5f, 0.05f, -0.75f); p.WD = V(0.3f, 0, -1); p.WU = V(1, 0.1f, 0); } return p; }
        Add("dead0", 1, 1, _ => Solve(Dead(0))); Add("dead1", 1, 1, _ => Solve(Dead(1))); Add("dead2", 1, 1, _ => Solve(Dead(2)));
        Add("wounded", 8, 3, t => { var p = Dead(2); p.HL = V(-0.15f, 0.2f, -0.2f); p.HR = V(-0.1f, 0.18f, -0.25f); p.CB = RY(14 + 5 * MathF.Sin(t * T)) * p.CB; p.FL.X += 0.06f * MathF.Sin(t * T + 1); return Solve(p); });
        Add("seat", 1, 1, _ => Solve(new P0 { Pel = Vector3.Zero, CB = RZ(4), FL = V(0.42f, -0.42f, -0.12f), FR = V(0.42f, -0.42f, 0.12f), KL = V(0.4f, 1, 0), KR = V(0.4f, 1, 0), W = V(0.22f, 0.22f, 0.05f), WD = V(0.05f, 1, -0.15f), WU = V(-1, 0, 0), HL = V(0.35f, 0.08f, -0.1f), HR = V(0.33f, 0.08f, 0.12f) }));
        Add("steer", 1, 1, _ => Solve(new P0 { Pel = Vector3.Zero, CB = RZ(-14), FL = V(0.12f, -0.5f, -0.2f), FR = V(0.12f, -0.5f, 0.2f), W = V(-0.14f, 0.2f, 0.1f), WD = V(-0.05f, 1, -0.35f), WU = V(-1, 0, 0), HL = V(0.56f, 0.26f, -0.27f), HR = V(0.56f, 0.26f, 0.27f) }));
        Add("ride", 8, 1, t => { float s = MathF.Sin(t * T); return Solve(new P0 { Pel = V(0, 0.03f * s, 0), CB = RZ(-5 + 3 * s), FL = V(0.06f, -0.62f, -0.36f), FR = V(0.06f, -0.62f, 0.36f), KL = V(1, 0, -0.3f), KR = V(1, 0, 0.3f), W = V(-0.15f, 0.12f, 0.12f), WD = V(-0.1f, 1, -0.32f), WU = V(-1, 0, 0), HL = V(0.36f, 0.16f, -0.05f), HR = V(0.33f, 0.14f, 0.06f) }); });
        Wurf();
        Add("crew", 8, 5, t => { var p = Kneel(); p.CB = RZ(-14); p.HB = RY(16 * MathF.Sin(t * T)); p.HL = V(0.28f, 0.62f, -0.12f); p.HR = V(0.18f, 0.60f, 0.16f); return Solve(p); });
        Add("lay", 8, 3, t => { var p = Kneel(); p.CB = RZ(-24); p.HB = RZ(-4); p.HL = V(0.46f, 0.82f, -0.14f + 0.03f * MathF.Sin(t * T)); p.HR = V(0.46f, 0.80f + 0.03f * MathF.Cos(t * T), 0.16f); return Solve(p); });
        // ---- am Geschütz: richten im Knien und Stehen, laden, Munition reichen
        float Mid(float t, float a, float b) { t = Mathf.PosMod(t, 1); float q = Mathf.Clamp((t - a) / 0.18f, 0, 1) - Mathf.Clamp((t - b) / 0.22f, 0, 1); return q * q * (3 - 2 * q); }
        P0 Shell(P0 p, Vector3 at, Vector3 dir) { p.W = at; p.WD = dir; var x = dir.Normalized(); p.HL = at + x * 0.09f + V(0, -0.045f, -0.02f); p.HR = at - x * 0.13f + V(0, -0.03f, 0.03f); p.EL = V(-0.4f, -1, -0.5f); p.ER = V(-0.5f, -1, 0.5f); return p; }
        Add("layS", 12, 2.6f, t => { var p = Stand(t); float a = t * T; p.CB = RZ(-15); p.HB = RZ(-3); p.HL = V(0.44f + 0.045f * MathF.Cos(a), 1.13f + 0.045f * MathF.Sin(a), -0.13f); p.HR = V(0.42f, 0.98f + 0.02f * MathF.Sin(a), 0.14f); p.FL = V(0.16f, 0.07f, -0.12f); p.FR = V(-0.16f, 0.07f, 0.13f); return Solve(p); });
        Add("load", 20, 3.2f, t => { float m = Mid(t, 0.30f, 0.52f); var p = Kneel(); p.CB = RY(10 - 22 * m) * RZ(-12 - 16 * m); p.HB = RZ(-5); return Solve(Shell(p, V(0.27f, 0.62f, 0.05f).Lerp(V(0.50f, 0.80f, -0.10f), m), V(1, 0.10f, -0.25f + 0.10f * m))); });
        Add("loadS", 20, 3.2f, t => { float m = Mid(t, 0.30f, 0.52f); var p = Stand(0); p.FL = V(0.18f, 0.07f, -0.12f); p.FR = V(-0.18f, 0.07f, 0.13f); p.CB = RY(10 - 22 * m) * RZ(-6 - 14 * m); p.HB = RZ(-5); return Solve(Shell(p, V(0.26f, 1.05f, 0.05f).Lerp(V(0.50f, 1.20f, -0.10f), m), V(1, 0.10f, -0.25f + 0.10f * m))); });
        Add("pass", 20, 3.2f, t => { float m = Mid(t, 0.62f, 0.80f); var p = Kneel(); p.CB = RY(-26 + 30 * m) * RZ(-12 - 10 * m); return Solve(Shell(p, V(0.24f, 0.50f, 0.20f).Lerp(V(0.46f, 0.72f, -0.04f), m), V(1, 0.05f, -0.2f))); });
        Add("passS", 20, 3.2f, t => { float m = Mid(t, 0.62f, 0.80f); var p = Stand(0); p.FL = V(0.16f, 0.07f, -0.12f); p.FR = V(-0.16f, 0.07f, 0.13f); p.CB = RY(-20 + 24 * m) * RZ(-4 - 8 * m); return Solve(Shell(p, V(0.24f, 0.98f, 0.12f).Lerp(V(0.45f, 1.12f, -0.04f), m), V(1, 0.05f, -0.2f))); });
        Add("gunseat", 12, 2.6f, t => { float a = t * T; return Solve(new P0 { Pel = Vector3.Zero, CB = RZ(-12), HB = RZ(-3), FL = V(0.40f, -0.36f, -0.12f), FR = V(0.40f, -0.36f, 0.12f), KL = V(0.4f, 1, 0), KR = V(0.4f, 1, 0), HL = V(0.40f + 0.03f * MathF.Cos(a), 0.36f + 0.03f * MathF.Sin(a), -0.10f), HR = V(0.38f, 0.30f, 0.12f) }); });
        Add("belt", 8, 2, t => { var p = Prone(); p.HB = RY(-12); p.HR = V(0.38f, 0.14f, 0.12f); p.HL = V(0.50f, 0.20f + 0.015f * MathF.Sin(t * T), -0.20f + 0.03f * MathF.Cos(t * T)); return Solve(p); });
        Add("hatch", 8, 6, t => Solve(new P0 { HL = V(0.24f, 1.16f, -0.24f), HR = V(0.24f, 1.16f, 0.24f), EL = V(-0.3f, -0.6f, -1), ER = V(-0.3f, -0.6f, 1), HB = RY(24 * MathF.Sin(t * T)) }));
        // stehend am MG mit Griffen: Hände dicht beieinander vor der Brust, Blick über die Waffe
        Add("mgsteh", 8, 5, t => { var p = Stand(t); p.CB = RZ(-13); p.HB = RY(4 * MathF.Sin(t * T)) * RZ(-3); p.HL = V(0.42f, 1.22f, -0.055f); p.HR = V(0.42f, 1.22f, 0.055f); p.EL = V(-0.3f, -0.7f, -1); p.ER = V(-0.3f, -0.7f, 1); p.FL = V(0.20f, 0.07f, -0.14f); p.FR = V(-0.20f, 0.07f, 0.15f); return Solve(p); });
        // Kommandant auf der heruntergeklappten Turmhecktür: Beine im Turm, Hände auf dem Dach
        Add("hecksitz", 8, 6, t => Solve(new P0 { Pel = Vector3.Zero, CB = RZ(-7), HB = RY(26 * MathF.Sin(t * T)) * RZ(3), FL = V(0.46f, -0.34f, -0.09f), FR = V(0.46f, -0.34f, 0.09f), KL = V(0.4f, 1, 0), KR = V(0.4f, 1, 0), HL = V(0.40f, 0.36f, -0.20f), HR = V(0.40f, 0.36f, 0.20f), EL = V(-0.2f, -0.5f, -1), ER = V(-0.2f, -0.5f, 1) }));
        // ---- freie Hände: Gewehr umgehängt oder Last auf Schulter, Rücken und in den Händen
        P0 Free(P0 p, float t, float sw, float hy, float bend) { float c = MathF.Cos(t * T); p.HL = V(0.04f + bend - sw * c, hy + 0.05f * Math.Max(0, -c), -0.27f + bend * 0.12f); p.HR = V(0.04f + bend + sw * c, hy + 0.05f * Math.Max(0, c), 0.27f - bend * 0.12f); p.EL = V(-1, -0.25f, -0.25f); p.ER = V(-1, -0.25f, 0.25f); return p; }
        P0 WalkP(float t) => Gang(t, 0); P0 JogP(float t) => Gang(t, 1);
        P0 RunP(float t) => Gang(t, 2);
        P0 SneakP(float t) => Gang(t, 3);
        Add("standF", 8, 4, t => { var p = Stand(t); p.HL = V(0.05f, 0.80f, -0.255f); p.HR = V(0.13f, 0.98f, 0.17f); p.ER = V(-0.6f, -0.4f, 0.9f); p.EL = V(-1, -0.2f, -0.3f); p.HB = RY(16 * MathF.Sin(t * T)); return Solve(p); });
        Add("walkF", 24, 1, t => Solve(Free(WalkP(t), t, 0.22f, 0.80f, 0.02f))); Add("jogF", 24, 1, t => Solve(Free(JogP(t), t, 0.20f, 1.02f, 0.20f))); Add("runF", 24, 1, t => Solve(Free(RunP(t), t, 0.24f, 1.05f, 0.24f))); Add("sneakF", 24, 1, t => Solve(Free(SneakP(t), t, 0.12f, 0.78f, 0.30f)));
        Add("walkB", 24, 1, t => { var p = WalkP(t); p.HL = V(0.03f - 0.05f * MathF.Cos(t * T), 0.745f, -0.285f); p.HR = V(0.03f + 0.05f * MathF.Cos(t * T), 0.745f, 0.285f); p.EL = V(-1, 0, -0.3f); p.ER = V(-1, 0, 0.3f); return Solve(p); });
        Add("walkT", 24, 1, t => { var p = Free(WalkP(t), t, 0.17f, 0.80f, 0.02f); p.CB = RX(-5) * p.CB; p.HR = V(0.30f, 1.44f + 0.01f * MathF.Cos(t * 2 * T), 0.17f); p.ER = V(0.1f, -1, 0.5f); return Solve(p); });
        Add("standT", 8, 4, t => { var p = Stand(t); p.HL = V(0.05f, 0.80f, -0.255f); p.EL = V(-1, -0.2f, -0.3f); p.HR = V(0.30f, 1.45f, 0.17f); p.ER = V(0.1f, -1, 0.5f); return Solve(p); });
        // ---- Geschütz schieben: am Holm, am Rad (links und rechts vom Geschütz) und am Zugseil
        Add("holm", 20, 1, t => { var p = new P0(); var (l, r) = Gait(t, 0.27f, 0.13f, 0.13f, -0.34f); p.FL = l; p.FR = r; float b2 = MathF.Cos(t * 2 * T), s1 = MathF.Sin(t * T); p.Pel = V(-0.20f, 0.74f + 0.018f * b2, 0.018f * s1); p.PB = RY(5 * MathF.Cos(t * T)) * RZ(-34); p.CB = RY(-4 * MathF.Cos(t * T)) * RX(3 * s1) * RZ(-57 + 2 * b2); p.HB = RZ(-18 + 2 * b2); p.HL = V(0.40f, 0.60f + 0.012f * b2, -0.15f); p.HR = V(0.40f, 0.60f + 0.012f * b2, 0.15f); p.EL = V(-0.6f, 0.2f, -1); p.ER = V(-0.6f, 0.2f, 1); return Solve(p); });
        foreach (int s in new[] { -1, 1 }) Add(s < 0 ? "radL" : "radR", 20, 1, t =>
        {
            // s = Seite, auf der das Rad neben dem Mann steht; die radnahe Hand greift die Felge oben hinten und drückt sie nach vorn unten
            var p = new P0(); var (l, r) = Gait(t, 0.25f, 0.13f, 0.12f, -0.30f); p.FL = l; p.FR = r; float q = Mathf.PosMod(t * 2, 1), g = q < 0.68f ? q / 0.68f : 1 - (q - 0.68f) / 0.32f, up = q < 0.68f ? 0 : 0.10f * MathF.Sin((q - 0.68f) / 0.32f * Mathf.Pi); g = g * g * (3 - 2 * g); float a = Mathf.Lerp(2.15f, 0.75f, g); var rim = V(0.46f + 0.40f * MathF.Cos(a), 0.44f + 0.44f * MathF.Sin(a) + up, s * 0.31f); float lean = MathF.Sin(g * Mathf.Pi);
            p.Pel = V(-0.12f, 0.78f - 0.03f * lean, 0); p.PB = RZ(-26); p.CB = RY(s * (-6 - 10 * g)) * RZ(-44 - 9 * g); p.HB = RZ(-12); var other = V(0.44f + 0.04f * g, 0.90f, s * 0.12f); if (s < 0) { p.HL = rim; p.HR = other; } else { p.HR = rim; p.HL = other; } p.EL = V(-0.6f, 0.1f, -1); p.ER = V(-0.6f, 0.1f, 1); return Solve(p);
        });
        Add("seil", 20, 1, t => { var p = new P0(); var (l, r) = Gait(t, 0.27f, 0.12f, 0.10f, -0.30f); p.FL = l; p.FR = r; float b2 = MathF.Cos(t * 2 * T); p.Pel = V(-0.05f, 0.80f + 0.015f * b2, 0); p.PB = RY(6 * MathF.Cos(t * T)) * RZ(-30); p.CB = RY(-4 * MathF.Cos(t * T)) * RZ(-50); p.HB = RZ(8); p.HR = V(0.46f, 1.05f, 0.13f); p.HL = V(0.44f, 0.96f, 0.02f); p.ER = V(0, -1, 0.6f); p.EL = V(0, -1, -0.6f); return Solve(p); });
        // ---- Zaun oder Mauer übersteigen: t läuft einmal von 0 bis 1, das Hindernis wandert dabei unter dem Mann durch
        Vector3 Key(float t, params (float t, Vector3 v)[] k) { if (t <= k[0].t) return k[0].v; for (int i = 1; i < k.Length; i++) if (t <= k[i].t) { float q = (t - k[i - 1].t) / (k[i].t - k[i - 1].t); q = q * q * (3 - 2 * q); return k[i - 1].v.Lerp(k[i].v, q); } return k[^1].v; }
        Add("climb", 24, 1, t => { var p = new P0(); float e = t * t * (3 - 2 * t), xf = 0.66f - 1.30f * e; p.Pel = Key(t, (0, V(0, 0.90f, 0)), (0.22f, V(0.02f, 0.86f, 0)), (0.42f, V(0.05f, 1.17f, 0.03f)), (0.60f, V(0.02f, 1.20f, -0.02f)), (0.82f, V(-0.02f, 0.80f, 0)), (1, V(0, 0.90f, 0))); float lean = Key(t, (0, V(5, 0, 0)), (0.25f, V(28, 0, 0)), (0.5f, V(50, 0, 0)), (0.75f, V(30, 0, 0)), (1, V(6, 0, 0))).X; p.PB = RZ(-lean * 0.7f); p.CB = RY(10 * MathF.Sin(t * Mathf.Pi)) * RZ(-lean); p.HB = RZ(-lean * 0.35f);
            float ground0 = -1.30f * e; p.FR = Key(t, (0, V(0, 0.07f, 0.11f)), (0.20f, V(-0.05f, 0.10f, 0.12f)), (0.42f, V(0.16f, 1.26f, 0.24f)), (0.55f, V(0.28f, 1.05f, 0.20f)), (0.74f, V(0.62f - 1.30f * (e - 0.5f) * 0.6f, 0.07f, 0.13f)), (1, V(0.02f, 0.07f, 0.11f))); p.FL = Key(t, (0, V(0.04f, 0.07f, -0.11f)), (0.34f, V(ground0 * 0.8f, 0.09f, -0.12f)), (0.52f, V(-0.46f, 0.72f, -0.16f)), (0.68f, V(-0.16f, 1.24f, -0.26f)), (0.80f, V(0.10f, 0.80f, -0.18f)), (0.92f, V(0.22f, 0.10f, -0.12f)), (1, V(0.10f, 0.07f, -0.11f))); p.KL = V(1, 0.3f, -0.5f); p.KR = V(1, 0.3f, 0.5f);
            float hand = t < 0.12f ? t / 0.12f : t > 0.80f ? Math.Max(0, 1 - (t - 0.80f) / 0.12f) : 1; p.HL = V(0.20f, 0.95f, -0.24f).Lerp(V(xf, 1.17f, -0.27f), hand); p.HR = V(0.20f, 0.95f, 0.24f).Lerp(V(xf, 1.17f, 0.20f), hand); p.EL = V(-0.6f, 0.2f, -1); p.ER = V(-0.6f, 0.2f, 1); var ch = p.Pel + p.CB * V(-0.24f, 0.18f, -0.10f); p.W = ch; p.WD = p.CB * V(-0.1f, 1, 0.42f); p.WU = p.CB * V(-1, 0, 0); return Solve(p); });
        // ---- Hinlegen und Aufstehen: in die Hocke, Hand auf den Boden, Beine nach hinten strecken; zurück über Liegestütz und Knie
        P0 Drop(float q)
        {
            // q = 0 stehend, 1 liegend
            float F(params (float t, float v)[] k) => Key(q, k.Select(e => (e.t, V(e.v, 0, 0))).ToArray()).X; var p = new P0(); p.Pel = Key(q, (0, V(0, 0.92f, 0)), (0.30f, V(-0.12f, 0.56f, 0)), (0.55f, V(-0.22f, 0.36f, 0)), (0.80f, V(-0.36f, 0.20f, 0)), (1, V(-0.40f, 0.13f, 0))); p.PB = RZ(F((0, -4), (0.30f, -30), (0.55f, -58), (0.80f, -78), (1, -86))); p.CB = RY(F((0, 0), (0.4f, 14), (0.75f, 8), (1, 0))) * RZ(F((0, -6), (0.30f, -46), (0.55f, -62), (0.80f, -68), (1, -73))); p.HB = RZ(F((0, 0), (0.5f, 10), (1, -6)));
            p.FL = Key(q, (0, V(0.04f, 0.07f, -0.11f)), (0.30f, V(0.12f, 0.07f, -0.14f)), (0.52f, V(-0.05f, 0.09f, -0.17f)), (0.78f, V(-0.95f, 0.10f, -0.24f)), (1, V(-1.22f, 0.07f, -0.26f))); p.FR = Key(q, (0, V(-0.05f, 0.07f, 0.11f)), (0.28f, V(-0.42f, 0.08f, 0.13f)), (0.50f, V(-0.80f, 0.08f, 0.18f)), (0.75f, V(-1.12f, 0.07f, 0.21f)), (1, V(-1.22f, 0.07f, 0.22f))); p.KL = Key(q, (0, V(1, 0, -0.1f)), (0.5f, V(0.7f, 0.2f, -0.7f)), (1, V(0, -0.3f, -1))); p.KR = Key(q, (0, V(1, 0, 0.1f)), (0.5f, V(0.6f, -0.4f, 0.4f)), (1, V(0, -0.3f, 1)));
            p.W = Key(q, (0, V(0.18f, 1.06f, 0.11f)), (0.30f, V(0.34f, 0.72f, 0.18f)), (0.55f, V(0.42f, 0.40f, 0.20f)), (0.80f, V(0.40f, 0.26f, 0.12f)), (1, V(0.33f, 0.28f, 0.09f))); p.WD = Key(q, (0, V(0.55f, 0.45f, -0.62f)), (0.35f, V(0.9f, 0.25f, -0.25f)), (1, V(1, 0, 0))); float h = q < 0.22f ? 0 : q > 0.86f ? 1 - (q - 0.86f) / 0.14f : Math.Min(1, (q - 0.22f) / 0.14f); if (h > 0) { var gw = p.W + p.WD.Normalized() * 0.33f; p.HL = gw.Lerp(V(0.34f, 0.05f, -0.24f), h); } p.EL = V(-0.3f, -0.6f, -1); p.ER = V(-0.3f, -0.8f, 0.9f); return p;
        }
        Mehr(Dead); Add("nieder", 14, 1, t => Solve(Drop(Math.Min(1, t * 14 / 13)))); Add("auf", 18, 1, t => Solve(Drop(1 - Math.Min(1, t * 18 / 17))));
        // ---- an die Hauswand gedrückt: Rücken zur Mauer, Gewehr vor der Brust
        Add("wand", 8, 5, t => { var p = Stand(t); p.PB = RZ(5); p.CB = RZ(7); p.FL = V(0.20f, 0.07f, -0.13f); p.FR = V(0.12f, 0.07f, 0.12f); p.Pel = V(-0.03f, 0.88f, 0); p.W = V(0.20f, 0.96f, 0.09f); p.WD = V(0.12f, 1, -0.28f); p.WU = V(-1, 0, 0); p.HB = RY(46 * MathF.Sin(t * T)); return Solve(p); });
        // ---- schaufeln: einstechen mit dem Fuss auf dem Blatt, abhebeln, heben, zur Seite werfen
        Add("dig", 30, 2.7f, t => {
            var p = new P0 { FL = V(0.30f, 0.07f, -0.15f), FR = V(-0.12f, 0.07f, 0.17f), Grip = 0.46f }; float F(params (float t, float v)[] k) => Key(t, k.Select(e => (e.t, V(e.v, 0, 0))).ToArray()).X;
            p.W = Key(t, (0, V(0.10f, 1.02f, 0.16f)), (0.20f, V(0.15f, 0.84f, 0.15f)), (0.36f, V(0.00f, 0.72f, 0.17f)), (0.52f, V(0.04f, 0.88f, 0.17f)), (0.64f, V(0.06f, 1.02f, 0.15f)), (0.72f, V(0.16f, 1.10f, 0.08f)), (0.86f, V(0.10f, 1.04f, 0.14f)), (1, V(0.10f, 1.02f, 0.16f))); p.WD = Key(t, (0, V(0.42f, -1, -0.10f)), (0.20f, V(0.36f, -1, -0.10f)), (0.36f, V(0.85f, -0.60f, -0.16f)), (0.52f, V(1, -0.18f, -0.22f)), (0.64f, V(0.80f, 0.02f, -0.75f)), (0.72f, V(0.35f, 0.20f, -1.0f)), (0.86f, V(0.70f, -0.45f, -0.5f)), (1, V(0.42f, -1, -0.10f))); p.WU = Key(t, (0, V(1, 0.3f, 0)), (0.36f, V(0.5f, 1, 0)), (0.60f, V(0, 1, 0)), (0.72f, V(0.3f, 0.6f, 0.8f)), (1, V(1, 0.3f, 0)));
            p.Pel = Key(t, (0, V(-0.06f, 0.86f, 0)), (0.20f, V(0.02f, 0.80f, 0)), (0.36f, V(-0.12f, 0.70f, 0)), (0.52f, V(-0.12f, 0.76f, 0)), (0.68f, V(-0.05f, 0.86f, 0)), (1, V(-0.06f, 0.86f, 0))); p.PB = RZ(F((0, -12), (0.36f, -24), (0.7f, -8), (1, -12))); p.CB = RY(F((0, 4), (0.36f, 8), (0.60f, 22), (0.72f, 46), (0.86f, 20), (1, 4))) * RZ(F((0, -34), (0.20f, -42), (0.36f, -52), (0.52f, -38), (0.72f, -16), (1, -34))); p.HB = RZ(-4);
            p.FL = Key(t, (0, V(0.30f, 0.07f, -0.15f)), (0.07f, V(0.32f, 0.24f, -0.10f)), (0.20f, V(0.34f, 0.15f, -0.09f)), (0.30f, V(0.32f, 0.14f, -0.12f)), (0.40f, V(0.30f, 0.07f, -0.15f)), (1, V(0.30f, 0.07f, -0.15f))); p.EL = V(-0.2f, -0.6f, -1); p.ER = V(-0.8f, -0.4f, 0.8f); return Solve(p); });
        // ---- in den Graben hinunter: am Rand in die Hocke, Hand auf die Kante, fallen lassen und federn. Höhe kommt aus der Lage der Figur
        Add("rein", 24, 1, t => { var p = new P0(); float F(params (float t, float v)[] k) => Key(t, k.Select(e => (e.t, V(e.v, 0, 0))).ToArray()).X; p.Pel = Key(t, (0, V(0, 0.90f, 0)), (0.28f, V(-0.10f, 0.42f, 0)), (0.50f, V(-0.08f, 0.62f, 0)), (0.72f, V(-0.06f, 0.52f, 0)), (1, V(0, 0.90f, 0))); p.PB = RZ(F((0, 0), (0.28f, -14), (0.5f, 4), (0.72f, -26), (1, -2))); p.CB = RZ(F((0, -4), (0.28f, -26), (0.5f, -8), (0.72f, -42), (1, -5)));
            p.FL = Key(t, (0, V(0.05f, 0.07f, -0.11f)), (0.28f, V(0.28f, 0.05f, -0.13f)), (0.50f, V(0.22f, -0.10f, -0.13f)), (0.72f, V(0.16f, 0.07f, -0.15f)), (1, V(0.04f, 0.07f, -0.11f))); p.FR = Key(t, (0, V(-0.04f, 0.07f, 0.11f)), (0.28f, V(0.08f, 0.07f, 0.13f)), (0.50f, V(0.08f, -0.06f, 0.13f)), (0.72f, V(-0.12f, 0.07f, 0.15f)), (1, V(-0.04f, 0.07f, 0.11f))); float h = t < 0.12f ? 0 : t < 0.26f ? (t - 0.12f) / 0.14f : t < 0.48f ? 1 : Math.Max(0, 1 - (t - 0.48f) / 0.16f); p.W = V(0.24f, 0.98f, 0.13f).Lerp(V(0.30f, 0.78f, 0.22f), F((0, 0), (0.3f, 1), (0.7f, 1), (1, 0))); p.WD = V(0.6f, 0.5f, -0.4f); var gw = p.W + p.WD.Normalized() * 0.33f; p.HL = gw.Lerp(V(-0.16f, 0.10f + 0.5f * Math.Max(0, (t - 0.35f) * 4), -0.30f), h); p.EL = V(-0.8f, 0.2f, -1); return Solve(p); });
        // ---- aus dem Graben heraus: Hände auf die Kante, hochstemmen, Knie nachziehen, aufstehen
        Add("raus", 30, 1, t => { var p = new P0(); float F(params (float t, float v)[] k) => Key(t, k.Select(e => (e.t, V(e.v, 0, 0))).ToArray()).X; p.Pel = Key(t, (0, V(0, 0.90f, 0)), (0.22f, V(0.02f, 0.78f, 0)), (0.42f, V(0.05f, 0.86f, 0)), (0.62f, V(0.00f, 0.50f, 0)), (0.80f, V(0.0f, 0.52f, 0)), (1, V(0, 0.90f, 0))); p.PB = RZ(F((0, 0), (0.22f, -12), (0.42f, -34), (0.62f, -58), (0.80f, -38), (1, -2))); p.CB = RZ(F((0, -4), (0.22f, -14), (0.42f, -44), (0.62f, -66), (0.80f, -44), (1, -5))) * RY(8 * MathF.Sin(t * 9)); p.HB = RZ(F((0, 0), (0.22f, 16), (0.62f, 34), (1, 0)));
            p.FR = Key(t, (0, V(-0.04f, 0.07f, 0.11f)), (0.24f, V(0.05f, 0.09f, 0.12f)), (0.44f, V(0.30f, 0.52f, 0.18f)), (0.62f, V(0.26f, 0.20f, 0.20f)), (0.80f, V(0.28f, 0.07f, 0.15f)), (1, V(-0.02f, 0.07f, 0.11f))); p.FL = Key(t, (0, V(0.05f, 0.07f, -0.11f)), (0.24f, V(-0.08f, 0.10f, -0.12f)), (0.44f, V(-0.12f, 0.02f, -0.13f)), (0.62f, V(-0.42f, -0.12f, -0.15f)), (0.80f, V(-0.46f, 0.08f, -0.14f)), (1, V(0.05f, 0.07f, -0.11f))); p.KL = V(1, -0.2f, -0.3f); p.KR = V(1, 0.4f, 0.5f);
            var lip = Key(t, (0, V(0.22f, 0.98f, 0)), (0.18f, V(0.40f, 1.34f, 0)), (0.42f, V(0.36f, 0.98f, 0)), (0.62f, V(0.38f, 0.12f, 0)), (0.78f, V(0.38f, 0.10f, 0)), (0.94f, V(0.20f, 0.95f, 0))); p.HL = lip + V(0, 0, -0.24f); p.HR = lip + V(0, 0, 0.22f); p.EL = V(-0.7f, 0.1f, -1); p.ER = V(-0.7f, 0.1f, 1); var ch = p.Pel + p.CB * V(-0.24f, 0.18f, -0.10f); p.W = ch; p.WD = p.CB * V(-0.1f, 1, 0.42f); p.WU = p.CB * V(-1, 0, 0); return Solve(p); });
    }
    /// <summary>steht auf dem rechten Bein, das linke locker vorn; Schultern leicht vorgezogen, atmet</summary>
    static P0 Stand(float t) { float a = MathF.Sin(t * T); return new P0 { Pel = V(-0.01f, 0.914f + 0.003f * a, 0.024f), PB = RX(-3) * RZ(-3), CB = RX(3.5f) * RY(-5) * RZ(-7 + 0.8f * a), HB = RY(4) * RZ(3), FL = V(0.10f, 0.07f, -0.145f), FR = V(-0.05f, 0.07f, 0.135f), KL = V(1, 0, -0.32f), KR = V(1, 0, 0.22f), W = V(0.19f, 1.075f + 0.006f * a, 0.11f) }; }
    /// <summary>stehend im Anschlag: Oberkörper in den Schuss gelegt, Wange am Kolben, Auge hinter dem Visier</summary>
    static P0 Ziel() => new() { FL = V(0.27f, 0.07f, -0.12f), FR = V(-0.22f, 0.07f, 0.15f), KL = V(1, 0, -0.1f), KR = V(1, 0, 0.45f), Pel = V(0.02f, 0.878f, 0), PB = RY(-14) * RZ(-5), CB = RY(-34) * RZ(-11), HB = RY(-3) * RX(15) * RZ(-9), W = V(0.37f, 1.468f, 0.085f), WD = Vector3.Right, EL = V(0, -1, -0.15f), ER = V(-0.2f, -0.75f, 1) };
    static P0 KnieZiel() { var p = Kneel(); p.CB = RY(-27) * RZ(-12); p.HB = RY(-3) * RX(15) * RZ(-7); p.W = V(0.35f, 1.052f, 0.085f); p.WD = Vector3.Right; p.ER = V(-0.2f, -0.75f, 1); p.EL = V(0, -1, -0.1f); return p; }
    static P0 Kneel() => new() { Pel = V(-0.08f, 0.47f, 0), CB = RZ(-8), FL = V(0.32f, 0.07f, -0.13f), FR = V(-0.44f, 0.08f, 0.13f), KL = V(0.5f, 1, -0.1f), KR = V(0.8f, -0.6f, 0.1f) };
    static P0 Prone() => new() { Pel = V(-0.40f, 0.13f, 0), PB = RZ(-86), CB = RZ(-73), HB = RZ(-6), FL = V(-1.22f, 0.07f, -0.26f), FR = V(-1.22f, 0.07f, 0.22f), KL = V(0, -0.3f, -1), KR = V(0, -0.3f, 1), W = V(0.34f, 0.315f, 0.085f), WD = Vector3.Right, EL = V(0, -1, -0.5f), ER = V(-0.2f, -1, 0.8f) };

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
