using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace NationenUndKrieg;

/// <summary>
/// Organische Körper: Muskeln und Stoff als weich verschmolzene Grundformen (Abstandsfeld), daraus ein glattes Netz (Surface Nets).
/// Jede Form hängt an einem Glied; an Gelenken wird zwischen zwei Gliedern übergeblendet.
/// </summary>
public class Blob
{
    class Prim { public int Bone, Type; public Vector3 A, B, R; public float Ra, Rb, K; public Transform3D Inv; public Color C; public float Scale = 1; }
    readonly List<Prim> ps = new(); readonly Transform3D[] bind; readonly HashSet<(int, int)> joint = new(); public float Soft = 0.035f;
    public Blob(Transform3D[] bind, params (int, int)[] joints) { this.bind = bind; foreach (var (a, b) in joints) { joint.Add((a, b)); joint.Add((b, a)); } }
    /// <summary>Ellipsoid; rot in Grad um die Querachse</summary>
    public void Egg(int bone, Vector3 at, Vector3 r, Color c, float rot = 0, float k = -1, float roll = 0) => ps.Add(new Prim { Bone = bone, Type = 0, R = r, C = c, K = k, Inv = (bind[bone] * new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(rot)) * new Basis(Vector3.Right, Mathf.DegToRad(roll)), at)).AffineInverse(), Scale = Math.Min(r.X, Math.Min(r.Y, r.Z)) });
    /// <summary>Kegelstumpf mit runden Enden; flat drückt ihn quer zusammen</summary>
    public void Cone(int bone, Vector3 a, float ra, Vector3 b, float rb, Color c, float flat = 1, float k = -1) => ps.Add(new Prim { Bone = bone, Type = 1, A = a with { Z = a.Z / flat }, B = b with { Z = b.Z / flat }, Ra = ra, Rb = rb, C = c, K = k, R = new Vector3(1, 1, flat), Inv = bind[bone].AffineInverse(), Scale = flat });
    /// <summary>ovaler Mantel mit gerader Unterkante (Rockschoss, Stiefelschaft): bei y0 Halbachsen r0, bei y1 r1</summary>
    public void Tube(int bone, Vector3 o, float y0, Vector2 r0, float y1, Vector2 r1, Color c, float k = -1) => ps.Add(new Prim { Bone = bone, Type = 2, A = new(y0, r0.X, r0.Y), B = new(y1, r1.X, r1.Y), C = c, K = k, Inv = (bind[bone] * new Transform3D(Basis.Identity, o)).AffineInverse() });

    static float Dist(Prim p, Vector3 w)
    {
        var q = p.Inv * w; switch (p.Type)
        {
            case 0: { float k0 = (q / p.R).Length(), k1 = (q / (p.R * p.R)).Length(); return k1 < 1e-6f ? -p.Scale : k0 * (k0 - 1) / k1; }
            case 1: { q.Z /= p.R.Z; var ab = p.B - p.A; float t = Mathf.Clamp((q - p.A).Dot(ab) / ab.LengthSquared(), 0, 1); return ((q - p.A - ab * t).Length() - Mathf.Lerp(p.Ra, p.Rb, t)) * (p.Scale < 1 ? 0.75f + 0.25f * p.Scale : 1); }
            default: { float lo = Math.Min(p.A.X, p.B.X), hi = Math.Max(p.A.X, p.B.X), t = Mathf.Clamp((q.Y - p.A.X) / (p.B.X - p.A.X), 0, 1), rx = Mathf.Lerp(p.A.Y, p.B.Y, t), rz = Mathf.Lerp(p.A.Z, p.B.Z, t); float d = (MathF.Sqrt(q.X * q.X / (rx * rx) + q.Z * q.Z / (rz * rz)) - 1) * Math.Min(rx, rz); return Math.Max(d, Math.Max(lo - q.Y, q.Y - hi)); }
        }
    }
    float Eval(Vector3 w) { float d = 1e9f; foreach (var p in ps) { float e = Dist(p, w), k = p.K >= 0 ? p.K : Soft; if (d > 1e8f) { d = e; continue; } if (k <= 0) { d = Math.Min(d, e); continue; } float h = Math.Max(k - Math.Abs(d - e), 0) / k; d = Math.Min(d, e) - h * h * k * 0.25f; } return d; }

    /// <summary>Netz mit Maschenweite res an das MeshKit anhängen; joinSoft = Breite der Überblendung am Gelenk</summary>
    public void Mesh(MeshKit k, float res, float joinSoft = 0.05f)
    {
        Vector3 lo = Vector3.One * 1e9f, hi = -lo; foreach (var p in ps) { var t = p.Inv.AffineInverse(); void Inc(Vector3 c, float r) { c = t * c; for (int i = 0; i < 3; i++) { lo[i] = Math.Min(lo[i], c[i] - r); hi[i] = Math.Max(hi[i], c[i] + r); } } if (p.Type == 0) Inc(Vector3.Zero, Math.Max(p.R.X, Math.Max(p.R.Y, p.R.Z))); else if (p.Type == 1) { Inc(p.A with { Z = p.A.Z * p.R.Z }, p.Ra); Inc(p.B with { Z = p.B.Z * p.R.Z }, p.Rb); } else { Inc(new(0, p.A.X, 0), Math.Max(p.A.Y, p.A.Z)); Inc(new(0, p.B.X, 0), Math.Max(p.B.Y, p.B.Z)); } }
        lo -= Vector3.One * res * 2; hi += Vector3.One * res * 2; int nx = (int)((hi.X - lo.X) / res) + 2, ny = (int)((hi.Y - lo.Y) / res) + 2, nz = (int)((hi.Z - lo.Z) / res) + 2; var g = new float[nx * ny * nz]; int I(int x, int y, int z) => (z * ny + y) * nx + x;
        Parallel.For(0, nz, z => { for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) g[I(x, y, z)] = Eval(lo + new Vector3(x, y, z) * res); });
        var vi = new int[g.Length]; Array.Fill(vi, -1); var pos = new List<Vector3>(); for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
        {
            var s = Vector3.Zero; int n = 0; void E(int x0, int y0, int z0, int x1, int y1, int z1) { float a = g[I(x + x0, y + y0, z + z0)], b = g[I(x + x1, y + y1, z + z1)]; if (a < 0 == b < 0) return; float t = a / (a - b); s += new Vector3(x0, y0, z0).Lerp(new Vector3(x1, y1, z1), t); n++; }
            E(0, 0, 0, 1, 0, 0); E(0, 1, 0, 1, 1, 0); E(0, 0, 1, 1, 0, 1); E(0, 1, 1, 1, 1, 1); E(0, 0, 0, 0, 1, 0); E(1, 0, 0, 1, 1, 0); E(0, 0, 1, 0, 1, 1); E(1, 0, 1, 1, 1, 1); E(0, 0, 0, 0, 0, 1); E(1, 0, 0, 1, 0, 1); E(0, 1, 0, 0, 1, 1); E(1, 1, 0, 1, 1, 1); if (n == 0) continue; vi[I(x, y, z)] = pos.Count; pos.Add(lo + (new Vector3(x, y, z) + s / n) * res);
        }
        int N = pos.Count; var nor = new Vector3[N]; var col = new Color[N]; var tag = new Vector2[N]; Parallel.For(0, N, i =>
        {
            var p = pos[i]; float h = res * 0.6f; var gr = new Vector3(Eval(p + Vector3.Right * h) - Eval(p - Vector3.Right * h), Eval(p + Vector3.Up * h) - Eval(p - Vector3.Up * h), Eval(p + Vector3.Back * h) - Eval(p - Vector3.Back * h)); nor[i] = gr.Normalized();
            Span<float> bd = stackalloc float[bind.Length]; bd.Fill(9); float bc = 9; foreach (var q in ps) { float d = Dist(q, p); if (d < bd[q.Bone]) bd[q.Bone] = d; if (d < bc) { bc = d; col[i] = q.C; } } int a = 0; for (int b = 1; b < bd.Length; b++) if (bd[b] < bd[a]) a = b; int c = -1; for (int b = 0; b < bd.Length; b++) if (b != a && joint.Contains((a, b)) && (c < 0 || bd[b] < bd[c])) c = b; float w = c < 0 ? 0 : 0.5f * MathF.Exp(-(bd[c] - bd[a]) / joinSoft); tag[i] = new Vector2(a, w < 0.02f ? 0 : c + Math.Min(0.5f, w));
        });
        void Q(int a, int b, int c, int d, bool flip) { if (a < 0 || b < 0 || c < 0 || d < 0) return; void T(int i, int j, int l) => k.Emit3(pos[i], pos[j], pos[l], nor[i], nor[j], nor[l], col[i], col[j], col[l], tag[i], tag[j], tag[l]); if (pos[a].DistanceSquaredTo(pos[c]) < pos[b].DistanceSquaredTo(pos[d])) { T(a, b, c); T(a, c, d); } else { T(b, c, d); T(b, d, a); } }
        for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
        {
            float a = g[I(x, y, z)]; if (a < 0 != g[I(x + 1, y, z)] < 0) Q(vi[I(x, y - 1, z - 1)], vi[I(x, y, z - 1)], vi[I(x, y, z)], vi[I(x, y - 1, z)], a < 0); if (a < 0 != g[I(x, y + 1, z)] < 0) Q(vi[I(x - 1, y, z - 1)], vi[I(x, y, z - 1)], vi[I(x, y, z)], vi[I(x - 1, y, z)], a < 0); if (a < 0 != g[I(x, y, z + 1)] < 0) Q(vi[I(x - 1, y - 1, z)], vi[I(x, y - 1, z)], vi[I(x, y, z)], vi[I(x - 1, y, z)], a < 0);
        }
    }
}
