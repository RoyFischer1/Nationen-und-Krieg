using Godot;
using System;

namespace NationenUndKrieg;

/// <summary>Viele gleiche Netze, jedes Bild neu gefüllt und in einem Rutsch übertragen</summary>
public partial class Batch : MultiMeshInstance3D
{
    float[] buf; int n; readonly int stride; readonly bool color, custom; int cap;
    public Batch(Mesh mesh, bool color, bool custom, bool shadow, int start = 64)
    {
        this.color = color; this.custom = custom; stride = 12 + (color ? 4 : 0) + (custom ? 4 : 0); cap = start; buf = new float[cap * stride]; Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = color, UseCustomData = custom, Mesh = mesh, InstanceCount = cap, VisibleInstanceCount = 0 };
        CastShadow = shadow ? ShadowCastingSetting.On : ShadowCastingSetting.Off; CustomAabb = new Aabb(new Vector3(-200, -80, -200), new Vector3(3000, 300, 3000));
    }
    public int Count => n; public void Clear() => n = 0;
    public void Add(in Transform3D t, Color c = default, float a = 0, float b = 0, float d = 0, float e = 0)
    {
        if (n == cap) { cap *= 2; Array.Resize(ref buf, cap * stride); Multimesh.InstanceCount = 0; Multimesh.InstanceCount = cap; }
        int k = n++ * stride; Vector3 x = t.Basis.X, y = t.Basis.Y, z = t.Basis.Z, o = t.Origin; buf[k] = x.X; buf[k + 1] = y.X; buf[k + 2] = z.X; buf[k + 3] = o.X; buf[k + 4] = x.Y; buf[k + 5] = y.Y; buf[k + 6] = z.Y; buf[k + 7] = o.Y; buf[k + 8] = x.Z; buf[k + 9] = y.Z; buf[k + 10] = z.Z; buf[k + 11] = o.Z; k += 12;
        if (color) { buf[k] = c.R; buf[k + 1] = c.G; buf[k + 2] = c.B; buf[k + 3] = c.A; k += 4; } if (custom) { buf[k] = a; buf[k + 1] = b; buf[k + 2] = d; buf[k + 3] = e; }
    }
    public void Push() { if (n > 0) Multimesh.Buffer = buf; Multimesh.VisibleInstanceCount = n; Visible = n > 0; }
}
