using Godot;
using System;
using System.Collections.Generic;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>Rauchspur der Raketen: ein durchgehendes Band vom Startgestell bis zum Einschlag, das aufquillt, sich verwirft und nach einigen Sekunden verweht</summary>
public partial class Effects
{
    const float SchweifDauer = 8.5f, SchweifAbstand = 3.5f;
    struct Glied { public Vector3 P, V; public float T, S; }
    class Schweif { public readonly List<Glied> G = new(); public Vector3 Kopf; public float Weg, Saat; public bool Fliegt = true, Neu; }
    readonly Dictionary<Shot, Schweif> flug = new(); readonly List<Schweif> schweife = new(); MeshInstance3D? band; ArrayMesh? bandMesh; float bandZeit;
    readonly List<Vector3> bv = new(), bn = new(); readonly List<Vector2> bu = new(), bu2 = new(); readonly List<Color> bfa = new(); readonly List<int> bi = new(); readonly HashSet<Shot> daSind = new();
    /// <summary>Anzahl Raketenspuren (Selbsttest)</summary>
    public int SchweifZahl => schweife.Count;

    void Schweife(float al, float sim)
    {
        bandZeit += sim; daSind.Clear(); foreach (var s in w.Shots)
        {
            if (s.W.Salve <= 0) continue; daSind.Add(s); var p = V3(s.PX + (s.X - s.PX) * al, s.PY + (s.Y - s.PY) * al, s.PZ + (s.Z - s.PZ) * al);
            if (!flug.TryGetValue(s, out var f)) { f = new Schweif { Kopf = p, Saat = R(0, 1) }; f.G.Add(new Glied { P = p, T = bandZeit }); flug[s] = f; schweife.Add(f); }
            Weiter(f, p); if (s.Age > 1.7) { var d = new Vector3((float)s.VX, (float)s.VZ, (float)s.VY).Normalized(); Jet(p - d * 0.6f, -d, 1.4f, 0.22f, 0.03f, Fire); }
        }
        if (flug.Count > daSind.Count) foreach (var (s, f) in new List<KeyValuePair<Shot, Schweif>>(flug)) if (!daSind.Contains(s)) { var e = V3(s.X, s.Y, s.Z); if (e.DistanceTo(f.Kopf) < 80) Weiter(f, e); f.Fliegt = false; flug.Remove(s); }
        for (int i = schweife.Count - 1; i >= 0; i--) { var f = schweife[i]; int weg = 0; while (weg < f.G.Count && bandZeit - f.G[weg].T > SchweifDauer) weg++; if (weg > 1) f.G.RemoveRange(0, weg - 1); if (!f.Fliegt && (f.G.Count == 0 || bandZeit - f.G[^1].T > SchweifDauer)) { schweife.RemoveAt(i); continue; } if (sim > 0) for (int k = 0; k < f.G.Count; k++) { var g0 = f.G[k]; g0.P += g0.V * sim; g0.V *= MathF.Exp(-0.35f * sim); f.G[k] = g0; } }
        Band();
    }
    void Weiter(Schweif f, Vector3 p)
    {
        var o = f.G[^1].P; float L = f.Kopf.DistanceTo(p); var von = f.Kopf; f.Kopf = p; float rest = f.Weg - f.G[^1].S; f.Weg += L; if (f.Weg - f.G[^1].S < SchweifAbstand) return;
        for (float q = SchweifAbstand - rest; q <= L; q += SchweifAbstand) { float s = f.Weg - L + q, a = s * 0.11f + f.Saat * 40; f.G.Add(new Glied { P = von.Lerp(p, q / Math.Max(0.01f, L)), S = s, T = bandZeit, V = new Vector3(MathF.Sin(a) + 0.5f * MathF.Sin(a * 2.7f), 0.45f + 0.5f * MathF.Sin(a * 1.7f + 2), MathF.Cos(a * 1.3f) + 0.5f * MathF.Sin(a * 3.1f)) * 0.42f + new Vector3(0.35f, 0, 0.15f) }); }
    }
    void Band()
    {
        if (schweife.Count == 0) { if (band != null) band.Visible = false; return; }
        if (band == null) { AddChild(band = new MeshInstance3D { Mesh = bandMesh = new ArrayMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/schweif.gdshader") } }); }
        bv.Clear(); bn.Clear(); bu.Clear(); bu2.Clear(); bfa.Clear(); bi.Clear(); var cp = Cam.GlobalPosition; Vector3 lo = Vector3.One * 1e9f, hi = -lo;
        foreach (var f in schweife)
        {
            int n = f.G.Count + (f.Fliegt ? 1 : 0); if (n < 2) continue; int b0 = bv.Count; for (int k = 0; k < n; k++)
            {
                bool kopf = k == f.G.Count; var e = kopf ? new Glied { P = f.Kopf, S = f.Weg, T = bandZeit } : f.G[k]; var vor = k > 0 ? f.G[k - 1].P : e.P; var nach = k + 1 < f.G.Count ? f.G[k + 1].P : f.Kopf; var d = nach - vor; if (d.LengthSquared() < 1e-6f) d = Vector3.Up; var sicht = cp - e.P; var x = d.Cross(sicht); x = x.LengthSquared() < 1e-8f ? Vector3.Right : x.Normalized();
                float alt = Math.Max(0, bandZeit - e.T), br = 0.22f + 1.75f * (1 - MathF.Exp(-alt * 0.55f)) + alt * 0.10f, a = 0.80f * Mathf.Clamp(alt * 9 + 0.35f, 0, 1) * MathF.Pow(Mathf.Clamp(1 - alt / SchweifDauer, 0, 1), 0.9f); if (k == 0) a *= 0.2f; if (!f.Fliegt) { float zu = (f.Weg - e.S) / 9; if (zu < 1) { a *= zu; br *= 0.35f + 0.65f * zu; } } lo = lo.Min(e.P); hi = hi.Max(e.P);
                foreach (int s in new[] { -1, 1 }) { bv.Add(e.P + x * (br * s)); bn.Add(x); bu.Add(new Vector2(e.S, s)); bu2.Add(new Vector2(alt, f.Saat)); bfa.Add(new Color(1, 1, 1, a)); }
                if (k > 0) { int j = b0 + k * 2; bi.Add(j - 2); bi.Add(j - 1); bi.Add(j); bi.Add(j - 1); bi.Add(j + 1); bi.Add(j); }
            }
        }
        bandMesh!.ClearSurfaces(); band.Visible = bi.Count > 0; if (bi.Count == 0) return; var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = bv.ToArray(); arr[(int)Mesh.ArrayType.Normal] = bn.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = bu.ToArray(); arr[(int)Mesh.ArrayType.TexUV2] = bu2.ToArray(); arr[(int)Mesh.ArrayType.Color] = bfa.ToArray(); arr[(int)Mesh.ArrayType.Index] = bi.ToArray(); bandMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        bandMesh.CustomAabb = new Aabb(lo - Vector3.One * 5, hi - lo + Vector3.One * 10);
    }
}
