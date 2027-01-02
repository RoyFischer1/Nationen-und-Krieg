using Godot;
using System;

namespace NationenUndKrieg;

/// <summary>Land rings um die Karte bis zum Horizont, damit beim Blick aus der Luft keine Kante ins Leere zeigt</summary>
public partial class Weite : MeshInstance3D
{
    public Weite(Ground g)
    {
        // Ringe vom Kartenrand nach aussen; innen an die Geländehöhe angeschlossen, aussen flach
        float W = g.W, D = g.D; const int N = 60; var v = new Vector3[4 * N * 7]; var nn = new Vector3[v.Length]; float mittel = 0; for (int i = 0; i < 400; i++) mittel += g.H(W * (i % 20 + 0.5f) / 20, D * (i / 20 + 0.5f) / 20) / 400; var aus = new[] { -3f, 60, 220, 600, 1500, 4000, 24000 }; int R = aus.Length, U = 4 * N; var idx = new System.Collections.Generic.List<int>();
        for (int i = 0; i < U; i++)
        {
            float t = i % N / (float)N; var (x, z, nx, nz) = (i / N) switch { 0 => (t * W, 0f, 0f, -1f), 1 => (W, t * D, 1f, 0f), 2 => (W - t * W, D, 0f, 1f), _ => (0f, D - t * D, -1f, 0f) }; var m = new Vector2(W / 2, D / 2); float h0 = g.H(Mathf.Clamp(x, 0, W), Mathf.Clamp(z, 0, D)); var weg = (new Vector2(x, z) - m); weg = new Vector2(weg.X / (W / 2), weg.Y / (D / 2));
            for (int j = 0; j < R; j++) { float a = aus[j], k = Mathf.SmoothStep(0, 1, Math.Clamp(a / 600, 0, 1)); v[i * R + j] = new Vector3(x + weg.X * a, j == 0 ? h0 - 0.35f : Mathf.Lerp(h0, mittel, k) - 0.35f + (j is 2 or 3 or 4 ? 7 * MathF.Sin(i * 0.53f + j * 2) : 0), z + weg.Y * a); nn[i * R + j] = Vector3.Up; }
        }
        for (int i = 0; i < U; i++) for (int j = 0; j + 1 < R; j++) { int a = i * R + j, b = (i + 1) % U * R + j; idx.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); }
        var ar = new Godot.Collections.Array(); ar.Resize((int)Mesh.ArrayType.Max); ar[(int)Mesh.ArrayType.Vertex] = v; ar[(int)Mesh.ArrayType.Normal] = nn; ar[(int)Mesh.ArrayType.Index] = idx.ToArray(); var am = new ArrayMesh(); am.Flaeche(ar); am.SurfaceSetMaterial(0, new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/weite.gdshader") }); Mesh = am; CastShadow = ShadowCastingSetting.Off;
    }
}
