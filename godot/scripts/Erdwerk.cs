using Godot;
using System;
using System.Collections.Generic;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

/// <summary>Weiche und gebrochene Formen mit glatten Normalen: Sandsäcke, Flugsand, Felsbrocken</summary>
public static class Erdwerk
{
    static float Rausch(Vector3 p) { static float H(int x, int y, int z) { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } int i = Mathf.FloorToInt(p.X), j = Mathf.FloorToInt(p.Y), k = Mathf.FloorToInt(p.Z); float a = p.X - i, b = p.Y - j, c = p.Z - k; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); c = c * c * (3 - 2 * c); float L(float u, float v, float t) => u + (v - u) * t; return L(L(L(H(i, j, k), H(i + 1, j, k), a), L(H(i, j + 1, k), H(i + 1, j + 1, k), a), b), L(L(H(i, j, k + 1), H(i + 1, j, k + 1), a), L(H(i, j + 1, k + 1), H(i + 1, j + 1, k + 1), a), b), c); }
    /// <summary>Fläche aus einer Punktfunktion mit u, v in 0..1; Normalen aus den Ableitungen, Farbe und Maserung je Ecke</summary>
    static void Flaeche(MeshKit k, int A, int B, Func<float, float, Vector3> f, Func<float, float, Vector3, Color> c, Func<float, float, Vector2> uv, Vector3 innen)
    {
        var p = new Vector3[A + 1, B + 1]; var n = new Vector3[A + 1, B + 1]; var q = new Color[A + 1, B + 1]; var t = new Vector2[A + 1, B + 1]; const float e = 0.004f;
        for (int i = 0; i <= A; i++) for (int j = 0; j <= B; j++) { float u = i / (float)A, v = j / (float)B; p[i, j] = f(u, v); float v0 = Math.Clamp(v, 0.012f, 0.988f); var m = (f(u + e, v0) - f(u - e, v0)).Cross(f(u, Math.Min(1, v0 + e)) - f(u, Math.Max(0, v0 - e))); if (m.LengthSquared() < 1e-14f) m = p[i, j] - innen; m = m.Normalized(); if (m.Dot(p[i, j] - innen) < 0) m = -m; n[i, j] = m; q[i, j] = c(u, v, m); t[i, j] = uv(u, v); }
        for (int i = 0; i < A; i++) for (int j = 0; j < B; j++) { k.Emit3(p[i, j], p[i + 1, j], p[i + 1, j + 1], n[i, j], n[i + 1, j], n[i + 1, j + 1], q[i, j], q[i + 1, j], q[i + 1, j + 1], t[i, j], t[i + 1, j], t[i + 1, j + 1]); k.Emit3(p[i, j], p[i + 1, j + 1], p[i, j + 1], n[i, j], n[i + 1, j + 1], n[i, j + 1], q[i, j], q[i + 1, j + 1], q[i, j + 1], t[i, j], t[i + 1, j + 1], t[i, j + 1]); }
    }

    static readonly Color Jute = new(0.345f, 0.275f, 0.170f, 0.4f);
    /// <summary>ein gefüllter Sack: flach gelegt, an beiden Enden zugenäht, Falten zu den Nähten hin; haengt = wie weit die Enden über die Lage darunter sacken</summary>
    static void Sack(MeshKit k, Random r, Transform3D lage, float l, float b, float h, bool low, float haengt = 0.015f)
    {
        float F(float a, float c) => a + (c - a) * (float)r.NextDouble(); float s1 = F(0, 9), s2 = F(0, 6.28f), dick = F(-0.35f, 0.35f), krumm = F(-0.02f, 0.02f); var ton = Jute.Lerp(new Color(0.265f, 0.245f, 0.165f, 0.4f), F(0, 0.8f)).Darkened(F(0, 0.20f)); int A = low ? 7 : 16, B = low ? 6 : 14; var off = new Vector2(F(0, 7), F(0, 7));
        // u läuft um den Sack, v von Naht zu Naht
        Vector3 Pk(float u, float v)
        {
            float x = 2 * v - 1, a = u * Mathf.Tau, ca = MathF.Cos(a), sa = MathF.Sin(a), ax = Math.Abs(x); float voll = MathF.Pow(Math.Max(0, 1 - MathF.Pow(ax, 3.4f)), 0.44f), breit = 0.80f + 0.20f * voll; float cy = MathF.Sign(ca) * MathF.Pow(Math.Abs(ca), 0.72f), cz = MathF.Sign(sa) * MathF.Pow(Math.Abs(sa), 0.66f);
            float falte = ax * ax * ax * (0.010f * MathF.Sin(a * 7 + s2) + 0.006f * MathF.Sin(a * 13 + s1)), beule = (Rausch(new Vector3(x * 1.6f + s1, cy * 1.3f, cz * 1.3f + s1)) - 0.5f) * 0.030f, y = cy * b * breit * (1 + 0.06f * dick * x), z = cz * (h * voll * (1 + 0.16f * dick * x) + 0.007f);
            var o = new Vector3(0, cz, cy).Normalized() * (beule * voll + falte); return new Vector3(x * l, z - haengt * x * x + o.Y, y + krumm * x * x + o.Z);
        }
        var tmp = new MeshKit(); int von = k.Count; Flaeche(k, B, A, Pk, (u, v, n) => ton.Darkened(0.20f * Math.Clamp(-n.Y, 0, 1)), (u, v) => off + new Vector2((2 * v - 1) * l, u * 2.2f * (b + h)), Vector3.Zero);
        // Nahtsaum
        if (!low) foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { float y0 = -b * 0.80f + b * 1.6f * i / 5, y1 = y0 + b * 1.6f / 5, z0 = -haengt + 0.004f * MathF.Sin(i * 2.1f + s1), z1 = -haengt + 0.004f * MathF.Sin(i * 2.1f + 2.1f + s1); k.Tag = off + new Vector2(0.1f, i * 0.05f); foreach (int q in new[] { -1, 1 }) k.Quad(new(s * l * 0.985f, z0 + q * 0.003f, y0), new(s * l * 0.985f, z1 + q * 0.003f, y1), new(s * (l + 0.028f), z1 + q * 0.002f, y1), new(s * (l + 0.028f), z0 + q * 0.002f, y0), new Vector3(0, q, 0), ton.Darkened(0.12f)); }
        k.Tag = Vector2.Zero; k.Transform(von, lage);
    }
    /// <summary>Stück eines Sandsackwalls (1,34 m): Läufer und Binder im Wechsel wie gemauert, unten doppelt, oben eine lückige Lage</summary>
    public static Mesh Sandsaecke(bool low)
    {
        var k = new MeshKit { Weld = true }; var r = new Random(29); float F(float a, float b) => a + (b - a) * (float)r.NextDouble(); const float L = 1.34f, h = 0.066f, dz = 0.118f; float z = 0.045f;
        for (int row = 0; row < 7; row++, z += dz)
        {
            bool binder = row is 1 or 3; int n = binder ? 4 : 3; float t = L / n; for (int i = 0; i < n; i++) foreach (float y in binder ? new[] { 0f } : row < 5 ? new[] { -0.165f, 0.165f } : new[] { 0.02f })
            {
                if (row == 6 && i == 1) continue; float x = -L / 2 + (i + (row % 4 == 2 ? 0.5f : row % 4 == 0 ? 0 : 0.25f)) * t; var dreh = new Basis(Vector3.Up, (binder ? 1.5708f : 0) + F(-0.10f, 0.10f)) * new Basis(Vector3.Back, F(-0.05f, 0.05f)) * new Basis(Vector3.Right, F(-0.06f, 0.06f) + (row >= 5 ? F(-0.05f, 0.05f) : 0));
                Sack(k, r, new Transform3D(dreh, new Vector3(x + F(-0.02f, 0.02f), z + F(-0.006f, 0.006f), y + F(-0.018f, 0.018f))), binder ? 0.305f : t * 0.535f, binder ? t * 0.52f : 0.158f, h * F(0.95f, 1.12f), low);
            }
        }
        // heruntergerutscht, am Fuss
        if (!low) { Sack(k, r, new Transform3D(new Basis(Vector3.Up, 0.5f) * new Basis(Vector3.Right, 0.35f), new Vector3(0.32f, 0.075f, 0.46f)), 0.235f, 0.155f, 0.068f, false); }
        return k.Build(ThingMeshes.Stoff());
    }

    /// <summary>mehrere Netze zu einem, jedes behält seinen Stoff</summary>
    static ArrayMesh Zusammen(ArrayMesh a, Mesh b, Transform3D t)
    {
        for (int s = 0; s < b.GetSurfaceCount(); s++) { var arr = b.SurfaceGetArrays(s); var v = (Vector3[])arr[(int)Mesh.ArrayType.Vertex]; var n = (Vector3[])arr[(int)Mesh.ArrayType.Normal]; for (int i = 0; i < v.Length; i++) { v[i] = t * v[i]; n[i] = (t.Basis * n[i]).Normalized(); } arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = n; a.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); a.SurfaceSetMaterial(a.GetSurfaceCount() - 1, b.SurfaceGetMaterial(s)); } return a;
    }
    /// <summary>Flugsand, den ein Dornbusch festhält: weicher, zum Boden auslaufender Hügel mit langer Schleppe im Windschatten</summary>
    public static Mesh Nebka(bool low)
    {
        var sand = new Color(0.405f, 0.305f, 0.190f, 0.04f); var k = new MeshKit { Weld = true }; int A = low ? 16 : 44, B = low ? 6 : 18; float R(float w) => 1.75f * (1 + 0.62f * MathF.Pow(Math.Max(0, MathF.Cos(w)), 1.6f)) * (1 + 0.05f * MathF.Sin(w * 3 + 1));
        Vector3 Pk(float u, float v) { float w = u * Mathf.Tau, q = v, rr = q * R(w), x = MathF.Cos(w) * rr, z = MathF.Sin(w) * rr * 0.94f, g = MathF.Exp(-MathF.Pow(q / 0.46f, 2.1f)), y = 0.86f * g + 0.05f * (Rausch(new Vector3(x * 1.7f, 0, z * 1.7f + 4)) - 0.4f) * (1 - q) * 2 * Math.Min(1, g * 3) - 0.055f * q * q; return new Vector3(x + 0.12f * g, y, z); }
        Flaeche(k, A, B, Pk, (u, v, n) => { var c = sand.Darkened(0.10f * (1 - v) * Rausch(new Vector3(u * 20, v * 6, 0))); c.A = 0.04f; return c; }, (u, v) => new Vector2(1 - v, 0), Vector3.Down * 6);
        var m = (ArrayMesh)k.Build(ThingMeshes.Stoff()); Color t0 = new(0.150f, 0.140f, 0.072f), t1 = new(0.275f, 0.242f, 0.135f); return Zusammen(m, Baum.Busch(41, new(0.72f, 0.62f, 0.72f), low ? 60 : 34, low, t0, t1, 8, 0.70f), new Transform3D(Basis.Identity, new Vector3(-0.02f, 0.70f, 0)));
    }

    /// <summary>gebrochener Stein: Ebenen schneiden einen Körper, Kanten leicht verwittert, Schichtung und Narben in der Fläche</summary>
    public static void Brocken(MeshKit k, Random r, Vector3 o, Vector3 rad, Color c, int fein, float schicht = 0.5f)
    {
        var eb = new List<(Vector3 n, float d)>(); int ne = 9 + r.Next(5); for (int i = 0; i < ne; i++) { var n = new Vector3((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 1.7f - 0.7f, (float)r.NextDouble() * 2 - 1).Normalized(); eb.Add((n, 0.66f + 0.30f * (float)r.NextDouble())); } eb.Add((Vector3.Down, 0.7f)); float s = (float)r.NextDouble() * 50, gr = Math.Max(rad.X, rad.Z); float expo = fein > 20 ? 46 : fein > 12 ? 30 : 16;
        Vector3 Pk(float u, float v) { float w = u * Mathf.Tau, e = (v - 0.5f) * Mathf.Pi; var d = new Vector3(MathF.Cos(e) * MathF.Cos(w), MathF.Sin(e), MathF.Cos(e) * MathF.Sin(w)); float su = 1; foreach (var (n, q) in eb) { float t = n.Dot(d) / q; if (t > 0) su += MathF.Pow(t, expo); } float rr = MathF.Pow(su, -1 / expo); if (fein > 12) { var p = d * rr * 2.3f + new Vector3(s, 0, s); rr *= 1 + 0.10f * (Rausch(p) - 0.5f) + 0.05f * (Rausch(p * 2.7f) - 0.5f) + schicht * 0.055f * (Rausch(new Vector3(p.X * 0.4f, d.Y * rr * rad.Y * 9 + s, p.Z * 0.4f)) - 0.5f); } return o + d * rr * rad; }
        Flaeche(k, fein, Math.Max(4, fein / 2), Pk, (u, v, n) => { var q = c * (0.86f + 0.16f * Math.Clamp(n.Y, -0.8f, 1)); q.A = 0.7f; return q; }, (u, v) => Vector2.Zero, o);
    }
}
