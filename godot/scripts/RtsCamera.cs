using Godot;
using System;

namespace NationenUndKrieg;

/// <summary>Freie Kamera: WASD oder Bildrand schieben, Mausrad Zoom, Q/E oder mittlere Maustaste drehen und neigen</summary>
public partial class RtsCamera : Camera3D
{
    public Vector3 Pivot; public float Yaw = 0.6f, Pitch = 0.62f, Dist = 26, WantDist = 26; public Terrain? Ground; bool drag; public Func<Vector3?>? Follow;
    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton b) { if (b.ButtonIndex == MouseButton.WheelUp) WantDist *= 0.88f; if (b.ButtonIndex == MouseButton.WheelDown) WantDist *= 1.13f; WantDist = Mathf.Clamp(WantDist, 5, 190); if (b.ButtonIndex == MouseButton.Middle) drag = b.Pressed; }
        if (e is InputEventMouseMotion m && drag) { Yaw += m.Relative.X * 0.005f; Pitch = Mathf.Clamp(Pitch + m.Relative.Y * 0.004f, 0.08f, 1.5f); }
    }
    public void Apply(float dt)
    {
        float K(Key a, Key b) => (Input.IsPhysicalKeyPressed(a) ? 1 : 0) - (Input.IsPhysicalKeyPressed(b) ? 1 : 0);
        Yaw += K(Key.Q, Key.E) * dt * 1.5f; float fx = K(Key.W, Key.S), fy = K(Key.D, Key.A); var f = new Vector3(MathF.Cos(Yaw), 0, MathF.Sin(Yaw)); var r = new Vector3(-f.Z, 0, f.X); Pivot += (f * fx + r * fy) * Dist * 0.95f * dt;
        if (Follow?.Invoke() is Vector3 t && fx == 0 && fy == 0) Pivot = Pivot.Lerp(t, 1 - MathF.Exp(-5 * dt));
        Dist = Mathf.Lerp(Dist, WantDist, 1 - MathF.Exp(-9 * dt)); Pivot = new Vector3(Mathf.Clamp(Pivot.X, -185, 185), 0, Mathf.Clamp(Pivot.Z, -185, 185)); if (Ground != null) Pivot.Y = Ground.H(Pivot.X, Pivot.Z) + 1.1f;
        var o = Pivot - f * MathF.Cos(Pitch) * Dist + Vector3.Up * MathF.Sin(Pitch) * Dist; if (Ground != null) o.Y = Math.Max(o.Y, Ground.H(o.X, o.Z) + 0.7f); LookAtFromPosition(o, Pivot);
    }
}
