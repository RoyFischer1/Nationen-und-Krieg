using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace NationenUndKrieg;

/// <summary>Sucht deckungsgleiche Flächen: zwei Dreiecke in derselben Ebene, gleiche Blickrichtung, verschiedene Farbe. Solche Stellen flackern bei jeder Kamerabewegung</summary>
public static class Flaechen
{
    record struct Dr(Vector2 A, Vector2 B, Vector2 C, Color F, Vector3 M, float Ab);
    /// <summary>Überlappung in m² und Beispiele; tol = Abstand der Ebenen, bis zu dem es flackert</summary>
    public static (float m2, List<string> wo) Suche(Mesh mesh, float tol = 0.0015f)
    {
        var g = new Dictionary<(int, int, int, int), List<Dr>>();
        for (int s = 0; s < mesh.GetSurfaceCount(); s++)
        {
            var a = mesh.SurfaceGetArrays(s); var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var cs = a[(int)Mesh.ArrayType.Color].AsColorArray(); var nn = a[(int)Mesh.ArrayType.Normal].AsVector3Array(); var ix = a[(int)Mesh.ArrayType.Index].AsInt32Array(); int n = ix.Length > 0 ? ix.Length : v.Length;
            for (int i = 0; i + 2 < n; i += 3)
            {
                int I(int k) => ix.Length > 0 ? ix[i + k] : i + k; Vector3 p = v[I(0)], q = v[I(1)], r = v[I(2)], x = (q - p).Cross(r - p); float l = x.Length(); if (l < 0.0004f) continue; x /= l; if (nn.Length > 0 && x.Dot(nn[I(0)] + nn[I(1)] + nn[I(2)]) < 0) x = -x; if (x.Y < -0.7f) continue; float d = x.Dot(p); var u = Math.Abs(x.Y) < 0.9f ? x.Cross(Vector3.Up).Normalized() : x.Cross(Vector3.Right).Normalized(); var w = x.Cross(u);
                var t = new Dr(new(u.Dot(p), w.Dot(p)), new(u.Dot(q), w.Dot(q)), new(u.Dot(r), w.Dot(r)), cs.Length > 0 ? (cs[I(0)] + cs[I(1)] + cs[I(2)]) / 3 : Colors.White, (p + q + r) / 3, d); var key = ((int)MathF.Round(x.X * 60), (int)MathF.Round(x.Y * 60), (int)MathF.Round(x.Z * 60), (int)MathF.Floor(d / 0.02f)); if (!g.TryGetValue(key, out var li)) g[key] = li = new(); li.Add(t);
            }
        }
        float sum = 0; var wo = new List<(float f, string s)>();
        foreach (var (key, li) in g)
        {
            if (li.Count > 4000) continue; var so = li.OrderBy(t => Lo(t)).ToList();
            for (int i = 0; i < so.Count; i++) for (int j = i + 1; j < so.Count; j++) { if (Lo(so[j]) > Hi(so[i])) break; if (Math.Abs(so[i].Ab - so[j].Ab) > tol || Gleich(so[i].F, so[j].F)) continue; float f = Schnitt(so[i], so[j]); if (f < 0.0008f) continue; sum += f; wo.Add((f, $"{f * 1e4:0} cm² bei {so[i].M:0.00} Farbe {so[i].F.ToHtml(true)}/{so[j].F.ToHtml(true)} Normale {key.Item1 / 60f:0.0},{key.Item2 / 60f:0.0},{key.Item3 / 60f:0.0}")); }
        }
        return (sum, wo.OrderByDescending(q => q.f).Select(q => q.s).ToList());
    }
    static float Lo(Dr t) => Math.Min(t.A.X, Math.Min(t.B.X, t.C.X)); static float Hi(Dr t) => Math.Max(t.A.X, Math.Max(t.B.X, t.C.X)); static bool Gleich(Color a, Color b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) < 0.03f && Math.Abs(a.A - b.A) < 0.05f;
    static float Schnitt(Dr s, Dr t)
    {
        var p = new List<Vector2> { s.A, s.B, s.C }; var q = new[] { t.A, t.B, t.C }; float o = Math.Sign((q[1] - q[0]).Cross(q[2] - q[0]));
        for (int e = 0; e < 3 && p.Count > 2; e++) { var a = q[e]; var d = q[(e + 1) % 3] - a; var n = new List<Vector2>(); for (int i = 0; i < p.Count; i++) { var x = p[i]; var y = p[(i + 1) % p.Count]; float fx = d.Cross(x - a) * o, fy = d.Cross(y - a) * o; if (fx >= 0) n.Add(x); if (fx >= 0 != fy >= 0) n.Add(x.Lerp(y, fx / (fx - fy))); } p = n; }
        float f = 0; for (int i = 1; i + 1 < p.Count; i++) f += (p[i] - p[0]).Cross(p[i + 1] - p[0]); return Math.Abs(f) / 2;
    }
}
