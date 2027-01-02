using Godot;
using System;
using System.Collections.Generic;

namespace NationenUndKrieg;

/// <summary>
/// Baut Körper aus Massen. Fahrzeugkoordinaten wie in vehiclegeo.json: x nach vorn, y nach rechts, h nach oben;
/// in Godot wird daraus (x, h, y). Alle Kanten bekommen eine kleine Fase, damit sie Licht fangen.
/// </summary>
public class MeshKit
{
    readonly List<Vector3> v = new(), n = new();
    readonly List<Color> c = new();
    readonly List<Vector2> uv = new();
    /// <summary>Wert für UV.x bzw. UV.y der folgenden Flächen (Körperteil, Beweglichkeit)</summary>
    public Vector2 Tag = Vector2.Zero;

    /// <summary>feste Normale für Blätter und Halme (weiches Licht statt flackernder Einzelflächen)</summary>
    public Vector3? N0;

    public static Vector3 P(double x, double y, double h) => new((float)x, (float)h, (float)y);

    /// <summary>fertige Flächen ab einer Stelle herausnehmen und später in ein anderes Netz einsetzen</summary>
    public MeshKit Teil(int from) { var o = new MeshKit(); int m = v.Count - from; o.v.AddRange(v.GetRange(from, m)); o.n.AddRange(n.GetRange(from, m)); o.c.AddRange(c.GetRange(from, m)); o.uv.AddRange(uv.GetRange(from, m)); return o; }
    public void Ein(MeshKit o) { v.AddRange(o.v); n.AddRange(o.n); c.AddRange(o.c); uv.AddRange(o.uv); }

    void Emit(Vector3 a, Vector3 b, Vector3 d, Vector3 na, Vector3 nb, Vector3 nd, Color col)
    {
        // Godot: Vorderseite im Uhrzeigersinn
        if ((b - a).Cross(d - a).Dot(na + nb + nd) > 0) { (b, d) = (d, b); (nb, nd) = (nd, nb); }
        if (Werk > 0) col.A = Werk; v.Add(a); v.Add(b); v.Add(d); n.Add(na); n.Add(nb); n.Add(nd);
        for (int i = 0; i < 3; i++) { c.Add(col); uv.Add(Tag); }
    }

    /// <summary>Dreieck mit eigenem Farb- und Gliedwert je Ecke</summary>
    public void Emit3(Vector3 a, Vector3 b, Vector3 d, Vector3 na, Vector3 nb, Vector3 nd, Color ca, Color cb, Color cd, Vector2 ta, Vector2 tb, Vector2 td)
    {
        var f = (b - a).Cross(d - a); if (f.LengthSquared() < 1e-16f) return; if (f.Dot(na + nb + nd) > 0) { (b, d) = (d, b); (nb, nd) = (nd, nb); (cb, cd) = (cd, cb); (tb, td) = (td, tb); } v.Add(a); v.Add(b); v.Add(d); n.Add(na); n.Add(nb); n.Add(nd); c.Add(ca); c.Add(cb); c.Add(cd); uv.Add(ta); uv.Add(tb); uv.Add(td);
    }
    /// <summary>Haut über eine Folge gleich langer Ringe (Haube, Kotflügel, Plane), glatt schattiert; Kanten über 50 Grad bleiben scharf, wenn Punkte doppelt sind</summary>
    public void Skin(IList<Vector3[]> r, Color col, bool closed, Vector3? inside = null, Func<int, int, Color>? paint = null)
    {
        int m = r[0].Length; Vector3 N(int i, int j) { int j0 = closed ? (j + m - 1) % m : Math.Max(0, j - 1), j1 = closed ? (j + 1) % m : Math.Min(m - 1, j + 1); var u = r[Math.Min(r.Count - 1, i + 1)][j] - r[Math.Max(0, i - 1)][j]; var w = r[i][j1] - r[i][j0]; return u.Cross(w).Normalized(); }
        var ctr = Vector3.Zero; if (inside is Vector3 q0) ctr = q0; else { foreach (var g in r) foreach (var p in g) ctr += p; ctr /= r.Count * m; } var nn = new Vector3[r.Count][]; double sum = 0; for (int i = 0; i < r.Count; i++) { nn[i] = new Vector3[m]; for (int j = 0; j < m; j++) { nn[i][j] = N(i, j); sum += nn[i][j].Dot(r[i][j] - ctr); } } float sg = sum < 0 ? -1 : 1;
        for (int i = 0; i + 1 < r.Count; i++) for (int j = 0; j < (closed ? m : m - 1); j++) { int l = (j + 1) % m; var cc = paint?.Invoke(i, j) ?? col; Emit(r[i][j], r[i][l], r[i + 1][l], nn[i][j] * sg, nn[i][l] * sg, nn[i + 1][l] * sg, cc); Emit(r[i][j], r[i + 1][l], r[i + 1][j], nn[i][j] * sg, nn[i + 1][l] * sg, nn[i + 1][j] * sg, cc); }
    }
    /// <summary>Dreieck; "hint" zeigt grob nach aussen</summary>
    public void Tri(Vector3 a, Vector3 b, Vector3 d, Vector3 hint, Color col)
    {
        var nn = (b - a).Cross(d - a);
        if (nn.LengthSquared() < 1e-14f) return;
        nn = nn.Normalized();
        if (nn.Dot(hint) < 0) nn = -nn;
        if (N0 is Vector3 f) { nn = f.Normalized(); }
        Emit(a, b, d, nn, nn, nn, col);
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 hint, Color col) { Tri(a, b, d, hint, col); Tri(a, d, e, hint, col); }

    static float Area(IList<Vector2> p) { float s = 0; for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; s += a.X * b.Y - b.X * a.Y; } return s / 2; }

    static Vector2[] Ccw(IList<Vector2> p) { var r = new List<Vector2>(p); if (Area(r) < 0) r.Reverse(); return r.ToArray(); }

    static Vector2[] Inset(Vector2[] p, float b)
    {
        int k = p.Length; var r = new Vector2[k];
        for (int i = 0; i < k; i++)
        {
            var e0 = (p[i] - p[(i + k - 1) % k]).Normalized(); var e1 = (p[(i + 1) % k] - p[i]).Normalized();
            var n0 = new Vector2(-e0.Y, e0.X); var n1 = new Vector2(-e1.Y, e1.X);
            var m = n0 + n1; float q = Math.Max(0.35f, m.Dot(n1));
            r[i] = p[i] + m * (b / q);
        }
        return r;
    }

    void Rings(List<Vector3[]> rings, Vector3 axis, Color col, Func<int, Vector3> outward, Vector2[] cap)
    {
        int k = rings[0].Length;
        for (int r = 0; r + 1 < rings.Count; r++)
            for (int i = 0; i < k; i++)
            {
                int j = (i + 1) % k;
                Quad(rings[r][i], rings[r][j], rings[r + 1][j], rings[r + 1][i], outward(i) + (r == 0 && rings.Count > 2 ? -axis * 0.5f : r == rings.Count - 2 && rings.Count > 2 ? axis * 0.5f : Vector3.Zero), col);
            }
        var idx = Geometry2D.TriangulatePolygon(cap);
        for (int i = 0; i + 2 < idx.Length; i += 3)
        {
            Tri(rings[0][idx[i]], rings[0][idx[i + 1]], rings[0][idx[i + 2]], -axis, col);
            Tri(rings[^1][idx[i]], rings[^1][idx[i + 1]], rings[^1][idx[i + 2]], axis, col);
        }
    }

    /// <summary>Seitenprofil (x, h) quer von y0 bis y1 gezogen</summary>
    public void Extrude(IList<Vector2> prof, double y0, double y1, Color col, double bevel = 0.012, Func<float, double>? wide = null)
    {
        // wide: Breite je Höhe als Anteil (geneigte Seitenwände)
        double mid = (y0 + y1) / 2; double Y(double y, float h) => wide == null ? y : mid + (y - mid) * wide(h);
        var p = Ccw(prof); float b = (float)Math.Min(bevel, Math.Abs(y1 - y0) * 0.3); var q = Inset(p, b); int k = p.Length;
        Vector3[] Ring(Vector2[] s, double y) => Array.ConvertAll(s, a => P(a.X, Y(y, a.Y), a.Y));
        Rings(new() { Ring(q, y0), Ring(p, y0 + b), Ring(p, y1 - b), Ring(q, y1) }, new Vector3(0, 0, 1), col,
            i => { var e = p[(i + 1) % k] - p[i]; return new Vector3(e.Y, -e.X, 0).Normalized(); }, q);
    }

    /// <summary>Grundriss (x, y) von h0 bis h1, oben mit "top" verjüngt (Turm)</summary>
    public void Loft(IList<Vector2> plan, double h0, double h1, double top, Color col, double bevel = 0.018)
    {
        var p = Ccw(plan); int k = p.Length; float b = (float)bevel, s1 = (float)top;
        float s0 = 1 + (s1 - 1) * (float)((h1 - h0 - b) / (h1 - h0));
        var topIn = Inset(Array.ConvertAll(p, a => a * s1), b);
        Vector3[] Ring(Vector2[] s, double h) => Array.ConvertAll(s, a => P(a.X, a.Y, h));
        Rings(new() { Ring(p, h0), Ring(p, h0 + 0.001), Ring(Array.ConvertAll(p, a => a * s0), h1 - b), Ring(topIn, h1) }, Vector3.Up, col,
            i => { var e = p[(i + 1) % k] - p[i]; return new Vector3(e.Y, 0, -e.X).Normalized(); }, topIn);
    }

    public void Box(double x0, double x1, double y0, double y1, double h0, double h1, Color col, double bevel = 0.008)
    {
        double b = Math.Min(bevel, Math.Min(Math.Abs(x1 - x0), Math.Abs(h1 - h0)) * 0.3); int m0 = v.Count;
        Extrude(new Vector2[] { new((float)x0, (float)h0), new((float)x1, (float)h0), new((float)x1, (float)h1), new((float)x0, (float)h1) }, y0, y1, col, b); double lx = Math.Abs(x1 - x0), ly = Math.Abs(y1 - y0), lz = Math.Abs(h1 - h0); Maser(m0, P(x0, y0, h0), lx >= ly && lx >= lz ? Vector3.Right : ly >= lz ? Vector3.Back : Vector3.Up);
    }

    /// <summary>Drehkörper um die Achse o + a·t; Profil (Radius, t) von der Achse über aussen zurück zur Achse</summary>
    public void Lathe(Vector3 o, Vector3 axis, (double r, double t)[] prof, int seg, Color col)
    {
        var a = axis.Normalized(); var u = Math.Abs(a.Y) < 0.9f ? a.Cross(Vector3.Up).Normalized() : a.Cross(Vector3.Right).Normalized(); var w = a.Cross(u);
        for (int s = 0; s + 1 < prof.Length; s++)
        {
            float r0 = (float)prof[s].r, t0 = (float)prof[s].t, r1 = (float)prof[s + 1].r, t1 = (float)prof[s + 1].t;
            var nr = new Vector2(t1 - t0, -(r1 - r0)); if (nr.LengthSquared() < 1e-12f) continue; nr = nr.Normalized();
            for (int i = 0; i < seg; i++)
            {
                float A = Mathf.Tau * i / seg, B = Mathf.Tau * (i + 1) / seg;
                var da = u * MathF.Cos(A) + w * MathF.Sin(A); var db = u * MathF.Cos(B) + w * MathF.Sin(B);
                var na = da * nr.X + a * nr.Y; var nb = db * nr.X + a * nr.Y;
                Vector3 p0 = o + a * t0 + da * r0, p1 = o + a * t0 + db * r0, p2 = o + a * t1 + db * r1, p3 = o + a * t1 + da * r1;
                if (r0 > 1e-5f) Emit(p0, p1, p2, na, nb, nb, col);
                if (r1 > 1e-5f) Emit(p0, p2, p3, na, nb, na, col);
            }
        }
    }

    /// <summary>Ovale Ringe (Rumpf, Helm): Höhe, Halbachsen vorn/hinten und seitlich, Versatz nach vorn; glatt schattiert</summary>
    public void Ovals((double h, double a, double b, double dx)[] r, int seg, Color col, Func<double, double>? drop = null)
    {
        Vector3 Q(int i, int j) { double t = Math.Tau * j / seg; return P(r[i].dx + Math.Cos(t) * r[i].a, Math.Sin(t) * r[i].b, r[i].h - (i == 0 && drop != null ? drop(Math.Cos(t)) : 0)); }
        Vector3 N(int i, int j) { int i0 = Math.Max(0, i - 1), i1 = Math.Min(r.Length - 1, i + 1); var u = Q(i1, j) - Q(i0, j); var w = Q(i, j + 1) - Q(i, j - 1); var q = u.Cross(w).Normalized(); double t = Math.Tau * j / seg; return q.Dot(P(Math.Cos(t), Math.Sin(t), 0)) < 0 ? -q : q; }
        for (int i = 0; i + 1 < r.Length; i++) for (int j = 0; j < seg; j++) { Emit(Q(i, j), Q(i, j + 1), Q(i + 1, j + 1), N(i, j), N(i, j + 1), N(i + 1, j + 1), col); Emit(Q(i, j), Q(i + 1, j + 1), Q(i + 1, j), N(i, j), N(i + 1, j + 1), N(i + 1, j), col); }
    }

    public void Rod(Vector3 a, Vector3 b, double r, Color col, int seg = 10, double r1 = -1)
    {
        if (r1 < 0) r1 = r; double L = (b - a).Length();
        int m0 = v.Count; Lathe(a, b - a, new[] { (0, 0), (r, 0), (r1, L), (0.0, L) }, seg, col); Maser(m0, a, b - a);
    }

    /// <summary>wie Rod, aber ohne Deckel: für Ruten, deren Enden verdeckt sind</summary>
    public void Rute(Vector3 a, Vector3 b, double r, Color col, int seg = 4) { int m0 = v.Count; Lathe(a, b - a, new[] { (r, 0.0), (r, (double)(b - a).Length()) }, seg, col); Maser(m0, a, b - a); }
    public void Ball(Vector3 o, Vector3 radii, int seg, Color col, float cutBelow = -1)
    {
        int rows = seg / 2;
        Vector3 S(int i, int j) { float th = Mathf.Pi * i / rows, ph = Mathf.Tau * j / seg; return new Vector3(MathF.Sin(th) * MathF.Cos(ph), MathF.Max(cutBelow, MathF.Cos(th)), MathF.Sin(th) * MathF.Sin(ph)); }
        for (int i = 0; i < rows; i++) for (int j = 0; j < seg; j++)
        {
            Vector3 a = S(i, j), b = S(i, j + 1), d = S(i + 1, j + 1), e = S(i + 1, j);
            Vector3 N(Vector3 q) => (q / radii).Normalized();
            if (i > 0) Emit(o + a * radii, o + b * radii, o + d * radii, N(a), N(b), N(d), col);
            if (i < rows - 1) Emit(o + a * radii, o + d * radii, o + e * radii, N(a), N(d), N(e), col);
        }
    }

    /// <summary>Balkenkreuz 1939 (weiss) direkt auf einer Platte: Mitte m, Richtungen u und w in der Plattenebene, aussen o</summary>
    public void Cross(Vector3 m, Vector3 u, Vector3 w, Vector3 o, float r, Color col)
    {
        u = u.Normalized(); w = w.Normalized(); m += o.Normalized() * 0.007f; float t = r * 0.21f;
        void R(float a0, float a1, float b0, float b1) => Quad(m + u * a0 + w * b0, m + u * a1 + w * b0, m + u * a1 + w * b1, m + u * a0 + w * b1, o, col);
        R(-r, r, -t, t); R(-t, t, t, r); R(-t, t, -r, -t);
    }

    /// <summary>zweite Oberfläche mit eigenem Material (Dachdeckung)</summary>
    public MeshKit? Sub; public Material? SubMat;
    ArrayMesh Zweite(ArrayMesh m) { if (Sub is not { } s || s.v.Count == 0) return m; var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = s.v.ToArray(); arr[(int)Mesh.ArrayType.Normal] = s.n.ToArray(); arr[(int)Mesh.ArrayType.Color] = s.c.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = s.uv.ToArray(); m.Flaeche(arr); m.SurfaceSetMaterial(m.GetSurfaceCount() - 1, SubMat); return m; }
    /// <summary>Maserung mitschreiben: UV.x läuft in m längs des Bauteils, UV.y quer; jedes Teil bekommt einen eigenen Versatz</summary>
    public bool Grain; int part; /** Werkstoff für ding.gdshader, überschreibt die Deckkraft */ public float Werk;
    /// <summary>Holzmaserung längs der Achse für selbst gesetzte Flächen</summary>
    public void Maserung(int from, Vector3 o, Vector3 axis) => Maser(from, o, axis);
    void Maser(int from, Vector3 o, Vector3 axis) { if (!Grain) return; axis = axis.Normalized(); var u = Math.Abs(axis.Y) < 0.9f ? axis.Cross(Vector3.Up).Normalized() : axis.Cross(Vector3.Right).Normalized(); var w = axis.Cross(u); part++; var off = new Vector2(part * 1.371f % 17, part * 0.713f % 11); for (int i = from; i < v.Count; i++) { var d = v[i] - o; uv[i] = new Vector2(d.Dot(axis), d.Dot(u) + d.Dot(w) * 0.77f) + off; } }
    public int Count => v.Count;
    /// <summary>alles ab Ecke "from" verschieben bzw. umsetzen</summary>
    public void Move(int from, Vector3 d) { for (int i = from; i < v.Count; i++) v[i] += d; }
    public void Transform(int from, Transform3D t) { for (int i = from; i < v.Count; i++) { v[i] = t * v[i]; n[i] = (t.Basis * n[i]).Normalized(); } }

    public bool Weld;
    ArrayMesh BuildWelded(Material mat)
    {
        var map = new Dictionary<(Vector3, Vector3, Vector2), int>(); var V = new List<Vector3>(); var N = new List<Vector3>(); var C = new List<Color>(); var U = new List<Vector2>(); var ix = new int[v.Count]; for (int i = 0; i < v.Count; i++) { var key = (v[i], n[i], uv[i]); if (!map.TryGetValue(key, out int q)) { map[key] = q = V.Count; V.Add(v[i]); N.Add(n[i]); C.Add(c[i]); U.Add(uv[i]); } ix[i] = q; }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = V.ToArray(); arr[(int)Mesh.ArrayType.Normal] = N.ToArray(); arr[(int)Mesh.ArrayType.Color] = C.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = U.ToArray(); arr[(int)Mesh.ArrayType.Index] = ix; var m = new ArrayMesh(); m.Flaeche(arr); m.SurfaceSetMaterial(0, mat); return Zweite(m);
    }
    /// <summary>gesetzt, solange ein lackiertes Gerät gebaut wird: Flächen in diesem Ton gelten als Lack und nehmen den Tarnanstrich an</summary>
    [ThreadStatic] public static Color? Lack;
    /// <summary>Umgebungsschatten in die Eckfarben rechnen: von jeder Ecke Strahlen in den Raum davor, geprüft gegen ein Raster der eigenen Flächen. weit = Reichweite in m, tief = dunkelster Wert</summary>
    public void Verschatten(float zelle, float weit, float tief)
    {
        if (v.Count == 0) return; Vector3 lo = v[0], hi = v[0]; foreach (var p in v) { lo = lo.Min(p); hi = hi.Max(p); } lo -= Vector3.One * zelle * 2; hi += Vector3.One * zelle * 2; int nx = (int)((hi.X - lo.X) / zelle) + 1, ny = (int)((hi.Y - lo.Y) / zelle) + 1, nz = (int)((hi.Z - lo.Z) / zelle) + 1; var g = new bool[nx * ny * nz]; int I(Vector3 p) { int x = (int)((p.X - lo.X) / zelle), y = (int)((p.Y - lo.Y) / zelle), z = (int)((p.Z - lo.Z) / zelle); return x < 0 || y < 0 || z < 0 || x >= nx || y >= ny || z >= nz ? -1 : (z * ny + y) * nx + x; }
        for (int i = 0; i + 2 < v.Count; i += 3) { var a = v[i]; var b = v[i + 1] - a; var d = v[i + 2] - a; int m = Math.Max(1, (int)(Math.Max(b.Length(), Math.Max(d.Length(), (d - b).Length())) / (zelle * 0.8f)) + 1); for (int p = 0; p <= m; p++) for (int q = 0; q <= m - p; q++) { int j = I(a + b * ((float)p / m) + d * ((float)q / m)); if (j >= 0) g[j] = true; } }
        const int S = 18; var dir = new Vector3[S]; for (int i = 0; i < S; i++) { float r = MathF.Sqrt((i + 0.5f) / S) * 0.96f, w = i * 2.39996f; dir[i] = new Vector3(r * MathF.Cos(w), MathF.Sqrt(1 - r * r), r * MathF.Sin(w)); } var schon = new Dictionary<(Vector3, Vector3), float>(); float schritt = zelle * 0.95f; int n0 = (int)(weit / schritt);
        for (int i = 0; i < v.Count; i++) { var key = (v[i], n[i]); if (!schon.TryGetValue(key, out float f)) { var y = n[i].Normalized(); var x = Math.Abs(y.Y) < 0.9f ? y.Cross(Vector3.Up).Normalized() : y.Cross(Vector3.Right).Normalized(); var z = x.Cross(y); float zu = 0; foreach (var e in dir) { var h = x * e.X + y * e.Y + z * e.Z; var p = v[i] + y * zelle * 1.7f; for (int q = 0; q < n0; q++) { p += h * schritt; int j = I(p); if (j < 0) break; if (g[j]) { zu += 1 - 0.75f * q / n0; break; } } } schon[key] = f = Mathf.Lerp(1, tief, Mathf.Clamp(zu / S * 1.35f, 0, 1)); } var q0 = c[i]; c[i] = new Color(q0.R * f, q0.G * f, q0.B * f, q0.A); }
    }
    /// <summary>Rechnet alles vor, was ohne Grafikserver geht (Lackflächen, gemeinsame Ecken), und gibt zurück, was danach ein leeres Netz füllt; darf auf einem Nebenfaden laufen</summary>
    public Action<ArrayMesh> Vorrechnen(Material mat)
    {
        if (Lack is Color la) for (int i = 0; i < c.Count; i++) uv[i] = Tarnung.Uv(c[i], la); var map = new Dictionary<(Vector3, Vector3, Vector2, Color), int>(v.Count / 3); var V = new List<Vector3>(); var N = new List<Vector3>(); var C = new List<Color>(); var U = new List<Vector2>(); var ix = new int[v.Count];
        for (int i = 0; i < v.Count; i++) { var key = (v[i], n[i], uv[i], c[i]); if (!map.TryGetValue(key, out int q)) { map[key] = q = V.Count; V.Add(v[i]); N.Add(n[i]); C.Add(c[i]); U.Add(uv[i]); } ix[i] = q; } Vector3[] va = V.ToArray(), na = N.ToArray(); var ca = C.ToArray(); var ua = U.ToArray();
        return m => { if (va.Length == 0) return; var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = va; arr[(int)Mesh.ArrayType.Normal] = na; arr[(int)Mesh.ArrayType.Color] = ca; arr[(int)Mesh.ArrayType.TexUV] = ua; arr[(int)Mesh.ArrayType.Index] = ix; m.Flaeche(arr); m.SurfaceSetMaterial(0, mat); };
    }
    public ArrayMesh Build(Material mat)
    {
        if (Lack is Color la) for (int i = 0; i < c.Count; i++) uv[i] = Tarnung.Uv(c[i], la);
        if (Weld && v.Count > 0) return BuildWelded(mat);
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Normal] = n.ToArray();
        arr[(int)Mesh.ArrayType.Color] = c.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray();
        var m = new ArrayMesh(); m.Flaeche(arr); m.SurfaceSetMaterial(0, mat);
        return Zweite(m);
    }
}
