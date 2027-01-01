using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
namespace NationenUndKrieg;

/// <summary>Bäume und Büsche: gebogene Stämme mit Wurzelanlauf und Rinde, Äste, Laub aus gemalten Zweigen (data/zweige.bin, erzeugt von tools/pflanzen/blaetter.py)</summary>
public static partial class Baum
{
    static ImageTexture? atlas, atlasW; static ImageTexture Atlas() { if ((Winter ? atlasW : atlas) is { } da) return da; var im = new Image(); im.LoadPngFromBuffer(FileAccess.GetFileAsBytes(Winter ? "res://data/zweige_winter.bin" : "res://data/zweige.bin")); if (Winter) im = Stufen(im); else im.GenerateMipmaps(); var t = ImageTexture.CreateFromImage(im); if (Winter) atlasW = t; else atlas = t; return t; }
    /// <summary>Winterbild: unter dem vollen Bild (1536²) stehen die Verkleinerungen nebeneinander, darin sind kahle Zweige eigens nachgezeichnet</summary>
    static Image Stufen(Image alles)
    {
        alles.Convert(Image.Format.Rgba8); var im = alles.GetRegion(new Rect2I(0, 0, 1536, 1536)); im.GenerateMipmaps(); var d = im.GetData(); int o = 1536 * 1536 * 4, x = 0; for (int n = 768; n >= 12; n /= 2) { var k = alles.GetRegion(new Rect2I(x, 1536, n, n)).GetData(); Array.Copy(k, 0, d, o, k.Length); o += k.Length; x += n; } return Image.CreateFromData(1536, 1536, true, Image.Format.Rgba8, d);
    }
    public static ShaderMaterial Mat(float wind, float f0 = 1e5f, float f1 = 1.1e5f) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/baum.gdshader") }; m.SetShaderParameter("zweige", Atlas()); m.SetShaderParameter("wind", wind); m.SetShaderParameter("fade_from", f0); m.SetShaderParameter("fade_to", f1); return m; }
    const float Eiche = 0.10f, Kiefer = 0.20f, Birke = 0.30f, Glatt = 0.40f;
    class Bau
    {
        public readonly MeshKit K = new(); public readonly Random R; public readonly bool Low; public Bau(int seed, bool low) { R = new Random(seed * 7919); Low = low; }
        public float F(float a, float b) => a + (b - a) * (float)R.NextDouble(); public Vector3 D() { while (true) { var v = new Vector3(F(-1, 1), F(-1, 1), F(-1, 1)); float l = v.LengthSquared(); if (l is > 0.02f and < 1) return v / MathF.Sqrt(l); } }
        /// <summary>Knicke zu Bögen: Kurve durch alle Punkte, drei Stücke je Abschnitt</summary>
        static List<Vector3> Rund(IList<Vector3> p) { var l = new List<Vector3>(); for (int i = 0; i + 1 < p.Count; i++) { var a = p[Math.Max(0, i - 1)]; var b = p[i]; var c = p[i + 1]; var d = p[Math.Min(p.Count - 1, i + 2)]; int n = b.DistanceTo(c) < 0.12f ? 1 : 3; for (int j = 0; j < n; j++) l.Add(b.CubicInterpolate(c, a, d, j / (float)n)); } l.Add(p[^1]); return l; }
        /// <summary>Stamm oder Ast entlang einer Punktfolge; wurzel = Anlauf am Boden</summary>
        public void Holz(IList<Vector3> p, float r0, float r1, int seg, Color c, float art, bool wurzel = false, Func<float, Color>? hoch = null)
        {
            if (Low) seg = Math.Max(4, seg / 2); else if (p.Count is > 3 and < 9 && r0 > 0.05f) p = Rund(p); c.A = art; Vector3[] vor = null!, nvor = null!; float len = 0; Vector3 x = Vector3.Zero; var u = new float[seg + 1]; float phase = F(0, 6);
            for (int i = 0; i < p.Count; i++)
            {
                var t = (i == 0 ? p[1] - p[0] : i == p.Count - 1 ? p[i] - p[i - 1] : p[i + 1] - p[i - 1]).Normalized(); if (i == 0) x = t.Cross(Math.Abs(t.X) < 0.9f ? Vector3.Right : Vector3.Forward).Normalized(); x = (x - t * x.Dot(t)).Normalized(); var y = t.Cross(x); if (i > 0) len += p[i].DistanceTo(p[i - 1]); float q = i / (float)(p.Count - 1), r = Mathf.Lerp(r0, r1, q); var a = new Vector3[seg + 1]; var n = new Vector3[seg + 1]; var ca = hoch != null ? hoch(p[i].Y) : c; ca.A = art;
                for (int j = 0; j <= seg; j++) { float w = Mathf.Tau * (j % seg) / seg, rr = r * (1 + 0.05f * MathF.Sin(w * 3 + i * 1.3f + phase)); if (wurzel) { float an = MathF.Exp(-Math.Max(0, p[i].Y + 0.05f) / (r0 * 0.95f + 0.02f)); rr *= 1 + an * (0.55f + 0.75f * MathF.Pow(0.5f + 0.5f * MathF.Cos(w * 5 + phase), 2)); } n[j] = (x * MathF.Cos(w) + y * MathF.Sin(w)).Normalized(); a[j] = p[i] + n[j] * rr; u[j] = Mathf.Tau * r0 * j / seg; }
                if (i > 0) for (int j = 0; j < seg; j++) { var t0 = new Vector2(u[j], len0); var t1 = new Vector2(u[j + 1], len0); var t2 = new Vector2(u[j + 1], len); var t3 = new Vector2(u[j], len); K.Emit3(vor[j], vor[j + 1], a[j + 1], nvor[j], nvor[j + 1], n[j + 1], cvor, cvor, ca, t0, t1, t2); K.Emit3(vor[j], a[j + 1], a[j], nvor[j], n[j + 1], n[j], cvor, ca, ca, t0, t2, t3); } vor = a; nvor = n; len0 = len; cvor = ca;
            }
        }
        float len0; Color cvor;
        /// <summary>gebogener Ast von a nach b; hang > 0 hängt, < 0 strebt nach oben</summary>
        public List<Vector3> Bogen(Vector3 a, Vector3 b, float hang, int n = 5, float knick = 0.06f) { var l = new List<Vector3>(); float L = a.DistanceTo(b); if (Low) n = 3; for (int i = 0; i <= n; i++) { float t = i / (float)n; var q = a.Lerp(b, t) + Vector3.Up * hang * L * 4 * t * (1 - t) * -1; if (i > 0 && i < n) q += D() * L * knick; l.Add(q); } return l; }
        /// <summary>Zweigbild: beginnt bei p, wächst nach dir; flach = Lage der Fläche; n = weiche Lichtnormale</summary>
        public void Zweig(Vector3 p, Vector3 dir, Vector3 flach, float w, float h, int feld, Color c, Vector3 n, float bew)
        {
            dir = dir.Normalized(); var s = dir.Cross(flach).Normalized() * w * 0.5f; if (s.LengthSquared() < 1e-6f) return; c.A = 0.5f + Math.Clamp(bew, 0, 1) * 0.5f; float u0 = feld % 3 / 3f + 0.004f, u1 = (feld % 3 + 1) / 3f - 0.004f, v0 = feld / 3 / 3f + 0.004f, v1 = (feld / 3 + 1) / 3f - 0.004f; var e = p + dir * h; Vector2 A = new(u0, v1), B = new(u1, v1), C = new(u1, v0), E = new(u0, v0); if (R.Next(2) == 0) (A, B, C, E) = (B, A, E, C);
            // leicht gewölbt: Mitte steht vor
            var m = p + dir * h * 0.5f + s.Cross(dir).Normalized() * w * 0.10f; var tm = (A + C) / 2; n = n.Normalized(); var cd = c.Darkened(0.18f); cd.A = c.A; K.Emit3(p - s, p + s, m, n, n, n, cd, cd, c, A, B, tm); K.Emit3(p + s, e + s, m, n, n, n, cd, c, c, B, C, tm); K.Emit3(e + s, e - s, m, n, n, n, c, c, c, C, E, tm); K.Emit3(e - s, p - s, m, n, n, n, c, cd, c, E, A, tm);
        }
        /// <summary>Laubballen um ein Astende: Zweige zeigen nach aussen, innen und unten dunkler</summary>
        public void Ballen(Vector3 m, Vector3 r, int n, int feld, float gr, Color c0, Color c1, Vector3 krone, Vector3 kr, float hang = 0)
        {
            if (Low) { n = Math.Max(4, n * 3 / 10); gr *= 1.65f; } float ton = F(0.86f, 1.12f); for (int i = 0; i < n; i++) { float y = 1 - 2 * (i + 0.5f) / n, w = i * 2.39996f + m.X * 3; y = Mathf.Lerp(-0.55f, 1, (y + 1) / 2); float rr = MathF.Sqrt(Math.Max(0, 1 - y * y)); var o = new Vector3(MathF.Cos(w) * rr, y, MathF.Sin(w) * rr); var p = m + o * r * F(0.30f, 0.72f); var dir = o + D() * 0.45f + Vector3.Down * hang; var rel = (p + o * gr * 0.5f - krone) / kr; float aussen = Math.Clamp(rel.Length(), 0, 1.15f), licht = Mathf.Lerp(0.42f, 1.0f, aussen * aussen) * Mathf.Lerp(0.72f, 1.12f, Math.Clamp(rel.Y * 0.5f + 0.5f, 0, 1)); var c = c0.Lerp(c1, F(0, 1) * F(0.3f, 1)) * (licht * ton); Zweig(p, dir, D() + o * 0.4f, gr * F(0.85f, 1.15f), gr * F(0.85f, 1.2f), feld, c, o * 0.7f + rel.Normalized() * 0.9f + Vector3.Up * 0.35f, 0.55f + 0.3f * F(0, 1)); }
        }
    }
    /// <summary>art: 0 Birke, 1 Eiche oder Linde</summary>
    public static Mesh Laub(int seed, int art, bool low)
    {
        var b = new Bau(seed, low); if (art == 0)
        {
            float H = b.F(11, 14); Color c = new(0.60f, 0.585f, 0.55f), z = new(0.10f, 0.075f, 0.06f), g0 = new(0.20f, 0.30f, 0.07f), g1 = new(0.44f, 0.46f, 0.12f); var st = b.Bogen(Vector3.Down * 0.5f, new Vector3(b.F(-0.7f, 0.7f), H, b.F(-0.7f, 0.7f)), 0, 9, 0.012f); b.Holz(st, 0.155f, 0.025f, 10, c, Birke, true); var kr = new Vector3(0, H * 0.62f, 0); var kR = new Vector3(2.4f, H * 0.42f, 2.4f);
            for (int i = 0; i < 26; i++) { float t = 0.28f + 0.70f * i / 25, w = i * 2.4f + b.F(-0.3f, 0.3f); int s0 = Math.Min(st.Count - 2, (int)(t * (st.Count - 1))); var a = st[s0].Lerp(st[s0 + 1], t * (st.Count - 1) - s0); float L = 2.5f * MathF.Sin(MathF.Min(1, (1.12f - t) * 1.35f) * 1.57f) * b.F(0.7f, 1.05f); var e = a + new Vector3(MathF.Cos(w) * L, L * b.F(0.35f, 0.75f), MathF.Sin(w) * L); if (!low || i % 3 == 0) b.Holz(b.Bogen(a, e, -0.05f), 0.035f * (1.1f - t * 0.6f), 0.008f, 5, z, Glatt); b.Ballen(a.Lerp(e, 0.72f), new Vector3(0.75f, 0.60f, 0.75f) * (0.55f + L * 0.28f), 12, 1, 1.15f, g0, g1, kr, kR, 0.85f); if (!low) for (int j = 0; j < 3; j++) b.Zweig(e + b.D() * 0.3f, new Vector3(MathF.Cos(w) * 0.25f, -1, MathF.Sin(w) * 0.25f) + b.D() * 0.2f, b.D(), 0.8f, 1.45f, 1, g0.Lerp(g1, b.F(0.2f, 0.9f)), new Vector3(MathF.Cos(w), 0.4f, MathF.Sin(w)), 1); }
        }
        else
        {
            float H = b.F(11, 13.5f), gab = H * b.F(0.26f, 0.32f); Color c = new(0.185f, 0.145f, 0.105f), g0 = new(0.115f, 0.185f, 0.045f), g1 = new(0.29f, 0.34f, 0.085f); var gp = new Vector3(b.F(-0.25f, 0.25f), gab, b.F(-0.25f, 0.25f)); var st = b.Bogen(Vector3.Down * 0.5f, gp, 0, 6, 0.012f); st.Insert(1, new Vector3(0, 0.0f, 0)); st.Insert(2, new Vector3(0, 0.28f, 0)); b.Holz(st, 0.40f, 0.27f, 16, c, Eiche, true); var kr = new Vector3(0, H * 0.63f, 0); var kR = new Vector3(4.6f, H * 0.42f, 4.6f); int n = 8;
            for (int i = 0; i < n; i++)
            {
                float w = Mathf.Tau * i / (n - 1) + b.F(-0.25f, 0.25f), steil = i == n - 1 ? 1 : b.F(0.30f, 0.72f), rw = i == n - 1 ? 0.4f : 3.5f * MathF.Cos(steil * 0.9f) * b.F(0.85f, 1.15f); var e = new Vector3(MathF.Cos(w) * rw, gab + (H * 0.88f - gab) * (0.25f + 0.70f * steil), MathF.Sin(w) * rw); var ast = b.Bogen(gp + Vector3.Down * 0.12f, e, -0.10f, 6, 0.04f); b.Holz(ast, 0.19f, 0.05f, 9, c, Eiche); b.Ballen(e, new Vector3(1.35f, 1.05f, 1.35f), 24, 0, 1.30f, g0, g1, kr, kR);
                for (int j = 0; j < 4; j++) { var a = ast[Math.Min(ast.Count - 1, 2 + j)]; if (low) a = ast[^1]; var d = (new Vector3(a.X, 0, a.Z).Normalized() + b.D() * 0.9f); d.Y = Math.Abs(d.Y) * 0.8f + 0.1f; var f = a + d.Normalized() * b.F(1.2f, 2.0f); if (!low) b.Holz(b.Bogen(a, f, -0.05f, 3), 0.055f, 0.015f, 5, c.Darkened(0.2f), Eiche); b.Ballen(f, new Vector3(1.05f, 0.82f, 1.05f) * b.F(0.85f, 1.15f), 16, 0, 1.20f, g0, g1, kr, kR); }
            }
        }
        return b.K.Build(Mat(0.20f));
    }
    /// <summary>Kopfweide: kurzer dicker Stamm mit knolligem Kopf, daraus ein Schopf aufrechter Ruten</summary>
    public static Mesh Kopfweide(int seed, bool low)
    {
        var b = new Bau(seed, low); float H = b.F(1.9f, 2.4f); Color c = new(0.175f, 0.145f, 0.110f), g0 = new(0.150f, 0.205f, 0.085f), g1 = new(0.345f, 0.385f, 0.175f); var st = b.Bogen(Vector3.Down * 0.5f, new Vector3(b.F(-0.22f, 0.22f), H, b.F(-0.22f, 0.22f)), 0, 6, 0.03f); st.Insert(1, new Vector3(0, 0.0f, 0)); st.Insert(2, new Vector3(0, 0.25f, 0)); b.Holz(st, 0.36f, 0.34f, 14, c, Eiche, true); var kopf = st[^1]; for (int i = 0; i < (low ? 4 : 9); i++) { float w = i * 2.4f; var p = kopf + new Vector3(MathF.Cos(w) * 0.20f, b.F(-0.10f, 0.16f), MathF.Sin(w) * 0.20f); b.Holz(new List<Vector3> { p + Vector3.Down * 0.28f, p, p + Vector3.Up * 0.20f }, 0.20f, 0.12f, 8, c.Darkened(0.10f), Eiche); }
        var kr = kopf + Vector3.Up * 1.4f; var kR = new Vector3(1.9f, 1.9f, 1.9f); for (int i = 0; i < 22; i++) { float w = i * 2.4f + b.F(-0.2f, 0.2f), weit = MathF.Sqrt((i + 0.5f) / 22), L = b.F(1.9f, 2.7f); var a = kopf + new Vector3(MathF.Cos(w), 0.3f, MathF.Sin(w)) * 0.22f; var e = kopf + new Vector3(MathF.Cos(w) * weit * 1.55f, L * (1 - 0.32f * weit), MathF.Sin(w) * weit * 1.55f); if (!low || i % 3 == 0) b.Holz(b.Bogen(a, e, 0.07f, 4, 0.02f), 0.030f, 0.007f, 5, c.Darkened(0.15f), Glatt); b.Ballen(e, new Vector3(0.34f, 0.62f, 0.34f), 12, 6, 0.52f, g0, g1, kr, kR, -0.3f); b.Ballen(a.Lerp(e, 0.58f), new Vector3(0.30f, 0.50f, 0.30f), 7, 6, 0.46f, g0, g1, kr, kR, -0.3f); }
        return b.K.Build(Mat(0.16f));
    }
    /// <summary>Säulenpappel: hoher schmaler Kegel, Äste steil nach oben am Stamm</summary>
    public static Mesh Pappel(int seed, bool low)
    {
        var b = new Bau(seed, low); float H = b.F(16, 20); Color c = new(0.205f, 0.180f, 0.140f), g0 = new(0.095f, 0.160f, 0.045f), g1 = new(0.235f, 0.300f, 0.085f); var st = b.Bogen(Vector3.Down * 0.5f, new Vector3(b.F(-0.4f, 0.4f), H, b.F(-0.4f, 0.4f)), 0, 10, 0.006f); st.Insert(1, new Vector3(0, 0.05f, 0)); st.Insert(2, new Vector3(0, 0.35f, 0)); b.Holz(st, 0.27f, 0.03f, 12, c, Eiche, true); var kr = new Vector3(0, H * 0.52f, 0); var kR = new Vector3(1.7f, H * 0.50f, 1.7f);
        Vector3 At(float t) { float q = t * (st.Count - 1); int i = Math.Min(st.Count - 2, (int)q); return st[i].Lerp(st[i + 1], q - i); }
        for (int i = 0; i < 46; i++) { float t = 0.10f + 0.86f * i / 45, w = i * 2.4f + b.F(-0.3f, 0.3f), rw = (0.35f + 1.15f * MathF.Sin(Math.Min(1, (1.10f - t) * 1.7f) * 1.57f) * Math.Min(1, 0.55f + t * 1.8f)) * b.F(0.8f, 1.08f); var a = At(t); var e = a + new Vector3(MathF.Cos(w) * rw, 1.5f + 0.5f * b.F(0, 1), MathF.Sin(w) * rw); if (e.Y > H + 0.2f) e.Y = H + 0.2f; if (!low || i % 3 == 0) b.Holz(b.Bogen(a, e, 0.12f, 4), 0.045f * (1.15f - t * 0.7f), 0.010f, 5, c.Darkened(0.12f), Glatt); b.Ballen(e, new Vector3(0.62f, 1.05f, 0.62f), 11, 0, 1.12f, g0, g1, kr, kR, -0.75f); if (i % 2 == 0) b.Ballen(a.Lerp(e, 0.55f), new Vector3(0.55f, 0.85f, 0.55f), 7, 0, 1.0f, g0, g1, kr, kR, -0.75f); }
        return b.K.Build(Mat(0.24f));
    }
    /// <summary>Waldkiefer: hoher Stamm, unten grau, oben rötlich, schirmförmige Krone</summary>
    public static Mesh Kief(int seed, bool low)
    {
        var b = new Bau(seed, low); float H = b.F(15, 19); Color un = new(0.150f, 0.115f, 0.088f), ob = new(0.330f, 0.170f, 0.082f), g0 = new(0.075f, 0.140f, 0.060f), g1 = new(0.165f, 0.235f, 0.095f); Color Hoch(float y) => un.Lerp(ob, Mathf.SmoothStep(H * 0.28f, H * 0.62f, y)); var st = b.Bogen(Vector3.Down * 0.5f, new Vector3(b.F(-0.9f, 0.9f), H, b.F(-0.9f, 0.9f)), b.F(-0.02f, 0.02f), 11, 0.007f); st.Insert(1, new Vector3(0, 0.05f, 0)); st.Insert(2, new Vector3(0, 0.35f, 0)); b.Holz(st, 0.235f, 0.05f, 13, un, Kiefer, true, Hoch); var kr = new Vector3(st[^1].X * 0.7f, H * 0.80f, st[^1].Z * 0.7f); var kR = new Vector3(3.2f, H * 0.24f, 3.2f);
        Vector3 At(float t) { float q = t * (st.Count - 1); int i = Math.Min(st.Count - 2, (int)q); return st[i].Lerp(st[i + 1], q - i); }
        if (!low) for (int i = 0; i < 9; i++) { float t = b.F(0.30f, 0.62f), w = b.F(0, 6.28f), L = b.F(0.3f, 1.3f); var a = At(t); b.Holz(b.Bogen(a, a + new Vector3(MathF.Cos(w) * L, b.F(-0.25f, 0.15f), MathF.Sin(w) * L), 0.05f, 3), 0.028f, 0.008f, 4, un.Darkened(0.35f), Glatt); }
        for (int i = 0; i < 17; i++) { float t = 0.60f + 0.39f * i / 16, w = i * 2.4f + b.F(-0.4f, 0.4f), L = (0.9f + 2.5f * MathF.Sin(Math.Min(1, (1.06f - t) * 2.9f) * 1.57f)) * b.F(0.7f, 1.05f); var a = At(t); var e = a + new Vector3(MathF.Cos(w) * L, L * b.F(0.15f, 0.55f), MathF.Sin(w) * L); b.Holz(b.Bogen(a, e, 0.08f), 0.065f * (1.3f - t * 0.6f), 0.02f, 6, ob.Darkened(0.12f), Kiefer); b.Ballen(e, new Vector3(1.05f, 0.42f, 1.05f), 13, 2, 0.98f, g0, g1, kr, kR); if (i % 2 == 0) b.Ballen(a.Lerp(e, 0.62f) + Vector3.Up * 0.25f, new Vector3(0.80f, 0.34f, 0.80f), 8, 2, 0.90f, g0, g1, kr, kR); } b.Ballen(st[^1], new Vector3(0.8f, 0.5f, 0.8f), 12, 2, 0.9f, g0, g1, kr, kR); return b.K.Build(Mat(0.16f));
    }
    /// <summary>Fichte: Quirle hängender Wedel bis fast zum Boden</summary>
    public static Mesh Ficht(int seed, bool low)
    {
        var b = new Bau(seed, low); float H = b.F(13, 18); Color c = new(0.150f, 0.105f, 0.080f), g0 = new(0.055f, 0.115f, 0.060f), g1 = new(0.120f, 0.190f, 0.085f); var st = new List<Vector3> { Vector3.Down * 0.5f, new(0, 0.05f, 0), new(0, 0.4f, 0), new(0, H * 0.4f, 0), new(0, H, 0) }; b.Holz(st, 0.23f, 0.02f, 10, c, Kiefer, true); float dy = low ? 1.1f : 0.52f;
        for (float y = 1.3f; y < H - 0.3f; y += dy * (0.75f + 0.4f * (1 - y / H))) { float L = (H - y) * 0.215f + 0.45f; int n = low ? 5 : 8; float w0 = b.F(0, 6); for (int i = 0; i < n; i++) { float w = w0 + Mathf.Tau * i / n + b.F(-0.2f, 0.2f), l = L * b.F(0.8f, 1.12f), t = y / H; var d = new Vector3(MathF.Cos(w), Mathf.Lerp(-0.42f, 0.35f, t * t), MathF.Sin(w)); var p = new Vector3(0, y + b.F(-0.15f, 0.15f), 0); float hell = Mathf.Lerp(0.62f, 1.05f, t); b.Zweig(p + d * 0.05f, d, Vector3.Up + b.D() * 0.35f, l * (low ? 1.15f : 0.86f), l, 3, g0.Lerp(g1, b.F(0, 1)) * hell, new Vector3(d.X, 0.75f, d.Z), 0.35f); if (!low) b.Zweig(p + d * 0.05f + Vector3.Down * 0.10f, d + Vector3.Down * 0.22f, new Vector3(-MathF.Sin(w), 0.55f, MathF.Cos(w)) * (i % 2 == 0 ? 1 : -1), l * 0.70f, l * 0.86f, 3, g0 * hell * 0.82f, new Vector3(d.X, 0.35f, d.Z), 0.4f); } }
        for (int i = 0; i < 3; i++) b.Zweig(new Vector3(0, H - 0.9f, 0), Vector3.Up, new Vector3(MathF.Cos(i * 1.05f), 0, MathF.Sin(i * 1.05f)), 0.75f, 1.35f, 3, g1, Vector3.Up, 0.5f); return b.K.Build(Mat(0.10f));
    }
    /// <summary>Apfelbaum: kurzer krummer Stamm, breite Krone, reife Äpfel</summary>
    public static Mesh Obst(int seed, bool low)
    {
        var b = new Bau(seed, low); Color c = new(0.165f, 0.135f, 0.105f), g0 = new(0.125f, 0.195f, 0.055f), g1 = new(0.30f, 0.345f, 0.105f); var gp = new Vector3(b.F(-0.15f, 0.15f), 1.15f, b.F(-0.15f, 0.15f)); var st = b.Bogen(Vector3.Down * 0.4f, gp, 0, 5, 0.03f); st.Insert(1, new Vector3(0, -0.02f, 0)); st.RemoveAt(2); st.Insert(2, new Vector3(0, 0.14f, 0)); b.Holz(st, 0.115f, 0.085f, 10, c, Eiche, true); var kr = new Vector3(0, 2.6f, 0); var kR = new Vector3(1.9f, 1.4f, 1.9f);
        for (int i = 0; i < 7; i++) { float w = Mathf.Tau * i / 6 + b.F(-0.2f, 0.2f), rw = i == 6 ? 0.2f : b.F(0.9f, 1.35f); var e = new Vector3(MathF.Cos(w) * rw, i == 6 ? 3.3f : b.F(2.2f, 3.0f), MathF.Sin(w) * rw); b.Holz(b.Bogen(gp, e, -0.08f, 4, 0.05f), 0.055f, 0.016f, 6, c, Eiche); b.Ballen(e, new Vector3(0.62f, 0.50f, 0.62f), 17, 4, 0.72f, g0, g1, kr, kR); if (!low) b.Ballen(gp.Lerp(e, 0.62f), new Vector3(0.50f, 0.38f, 0.50f), 8, 4, 0.62f, g0, g1, kr, kR); if (!low) for (int j = 0; j < 4; j++) { var o = b.D(); o.Y = -Math.Abs(o.Y) * 0.5f; b.K.Tag = new Vector2(0.3f, 0.3f); b.K.Ball(e + o * 0.68f, Vector3.One * 0.042f, 6, b.F(0, 1) < 0.6f ? new Color(0.42f, 0.055f, 0.03f, Glatt) : new Color(0.44f, 0.34f, 0.06f, Glatt)); } } return b.K.Build(Mat(0.12f));
    }
    /// <summary>Olivenbaum: kurzer, verdrehter Stamm, silbriggraue Krone</summary>
    public static Mesh Olive(int seed, bool low)
    {
        var b = new Bau(seed, low); Color c = new(0.300f, 0.262f, 0.210f), g0 = new(0.285f, 0.330f, 0.200f), g1 = new(0.520f, 0.555f, 0.390f); var gp = new Vector3(b.F(-0.25f, 0.25f), 1.0f, b.F(-0.25f, 0.25f)); var st = b.Bogen(Vector3.Down * 0.4f, gp, 0, 5, 0.09f); st.Insert(1, new Vector3(0, -0.02f, 0)); st.RemoveAt(2); st.Insert(2, new Vector3(0.03f, 0.14f, 0)); b.Holz(st, 0.21f, 0.15f, 11, c, Eiche, true); var kr = new Vector3(0, 2.4f, 0); var kR = new Vector3(2.1f, 1.35f, 2.1f);
        for (int i = 0; i < 8; i++) { float w = Mathf.Tau * i / 7 + b.F(-0.25f, 0.25f), rw = i == 7 ? 0.2f : b.F(0.95f, 1.55f); var e = new Vector3(MathF.Cos(w) * rw, i == 7 ? 3.0f : b.F(2.0f, 2.8f), MathF.Sin(w) * rw); b.Holz(b.Bogen(gp, e, -0.08f, 4, 0.10f), 0.075f, 0.018f, 6, c, Eiche); b.Ballen(e, new Vector3(0.66f, 0.46f, 0.66f), 40, 6, 0.42f, g0, g1, kr, kR, 0.15f); if (!low) b.Ballen(gp.Lerp(e, 0.62f), new Vector3(0.50f, 0.36f, 0.50f), 18, 6, 0.38f, g0, g1, kr, kR); } return b.K.Build(Mat(0.10f));
    }
    /// <summary>Schirmakazie: schräge Äste, flache Krone</summary>
    public static Mesh Akazie(int seed, bool low)
    {
        var b = new Bau(seed, low); Color c = new(0.270f, 0.212f, 0.155f), g0 = new(0.285f, 0.310f, 0.125f), g1 = new(0.530f, 0.535f, 0.240f); var gp = new Vector3(b.F(-0.3f, 0.3f), 1.3f, b.F(-0.3f, 0.3f)); var st = b.Bogen(Vector3.Down * 0.4f, gp, 0, 5, 0.06f); st.Insert(1, new Vector3(0, -0.02f, 0)); st.RemoveAt(2); st.Insert(2, new Vector3(0, 0.14f, 0)); b.Holz(st, 0.16f, 0.12f, 10, c, Eiche, true); var kr = new Vector3(0, 3.5f, 0); var kR = new Vector3(2.7f, 0.9f, 2.7f);
        for (int i = 0; i < 10; i++) { float w = Mathf.Tau * i / 7 + b.F(-0.25f, 0.25f), rw = i > 6 ? b.F(0.3f, 0.9f) : b.F(1.4f, 2.2f); var e = new Vector3(MathF.Cos(w) * rw, b.F(3.3f, 3.65f), MathF.Sin(w) * rw); b.Holz(b.Bogen(gp, e, 0.05f, 4, 0.05f), 0.060f, 0.015f, 6, c, Eiche); b.Ballen(e, new Vector3(0.85f, 0.24f, 0.85f), 52, 7, 0.40f, g0, g1, kr, kR); } return b.K.Build(Mat(0.12f));
    }
    /// <summary>Busch oder Heckenstück: dicht, unten dunkel, einzelne Triebe stehen heraus</summary>
    public static Mesh Busch(int seed, Vector3 r, int n, bool low, Color c0, Color c1, int feld = 5, float gr = 0.62f, float wind = 0.08f, float f0 = 1e5f, float f1 = 1.1e5f)
    {
        var b = new Bau(seed, low); if (low) { n = n * 3 / 10; gr *= 1.6f; } c0 *= 1.5f; c1 *= 1.4f; for (int i = 0; i < n; i++) { float y = (i + 0.5f) / n, w = i * 2.39996f, rr = MathF.Sqrt(1 - y * y); var o = new Vector3(MathF.Cos(w) * rr, y, MathF.Sin(w) * rr); var p = o * r * b.F(0.30f, 0.66f); p.Y = Math.Max(0.02f, p.Y - 0.12f); float hell = Mathf.Lerp(0.48f, 1.06f, Math.Clamp(p.Y / r.Y * 1.35f, 0, 1)); bool trieb = i % 9 == 0; b.Zweig(p, o + b.D() * 0.45f + Vector3.Up * (trieb ? 0.8f : 0.25f), b.D() + o * 0.3f, gr * (trieb ? 0.6f : b.F(0.85f, 1.15f)), gr * (trieb ? 1.25f : b.F(0.85f, 1.15f)), feld, c0.Lerp(c1, b.F(0, 1)) * hell, o + Vector3.Up * 0.5f, 0.35f); } return b.K.Build(Mat(wind, f0, f1));
    }
}
