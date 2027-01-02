using Godot;
using System;

namespace NationenUndKrieg;

/// <summary>Kamera: WASD/Pfeile oder Bildrand schieben, Mausrad zum Mauszeiger zoomen, Q/E oder mittlere Maustaste drehen und neigen</summary>
public partial class RtsCamera : Camera3D
{
    public Vector3 Pivot; public float Yaw, Dist = 60, WantDist = 60, Tilt; public Ground? G; public bool Edge = true, Locked; bool drag; public Func<Vector3?>? Follow; /** Mitflug: Blickpunkt frei in der Luft, bis man die Kamera selbst verschiebt */ public Func<Vector3?>? Frei; public bool Moved; float shake, shT; public void Shake(float k) => shake = Math.Min(1.2f, MathF.Sqrt(shake * shake + k * k));
    /// <summary>nah flach, weit steil; Tilt ist die eigene Korrektur mit der mittleren Maustaste</summary>
    public float Pitch => Mathf.Clamp(Mathf.Lerp(0.24f, 0.98f, Mathf.SmoothStep(0, 1, MathF.Log(Dist / 7) / MathF.Log(420f / 7))) + Tilt, Frei != null ? -0.7f : 0.06f, 1.5f);
    public override void _UnhandledInput(InputEvent e)
    {
        if (Locked) return; if (e is InputEventMouseButton b) { float z = b.ButtonIndex == MouseButton.WheelUp && b.Pressed ? 0.84f : b.ButtonIndex == MouseButton.WheelDown && b.Pressed ? 1.19f : 1; if (z != 1) { float o = WantDist; WantDist = Mathf.Clamp(WantDist * z, 7, 520); if (z < 1 && G?.Ray(ProjectRayOrigin(b.Position), ProjectRayNormal(b.Position)) is Vector3 p) Pivot = Pivot.Lerp(p, (1 - WantDist / o) * 0.9f); } if (b.ButtonIndex == MouseButton.Middle) drag = b.Pressed; }
        if (e is InputEventMouseMotion m && drag) { Yaw += m.Relative.X * 0.005f; Tilt = Mathf.Clamp(Tilt + m.Relative.Y * 0.004f, -0.9f, 0.9f); }
    }
    public void Apply(float dt)
    {
        Moved = false; Vector2 mv = Vector2.Zero;
        if (!Locked)
        {
            float K(Key a, Key b) => Input.IsPhysicalKeyPressed(a) || Input.IsKeyPressed(b) ? 1 : 0; bool ctrl = Input.IsKeyPressed(Key.Ctrl); if (!ctrl) { mv.X = K(Key.W, Key.Up) - K(Key.S, Key.Down); mv.Y = K(Key.D, Key.Right) - K(Key.A, Key.Left); Yaw += ((Input.IsPhysicalKeyPressed(Key.E) ? 1 : 0) - (Input.IsPhysicalKeyPressed(Key.Q) ? 1 : 0)) * dt * 1.6f; }
            if (Edge && mv == Vector2.Zero && GetWindow().HasFocus()) { var s = GetViewport().GetVisibleRect().Size; var p = GetViewport().GetMousePosition(); if (p.X >= 0 && p.Y >= 0 && p.X <= s.X && p.Y <= s.Y) { if (p.X < 3) mv.Y = -1; if (p.X > s.X - 4) mv.Y = 1; if (p.Y < 3) mv.X = 1; if (p.Y > s.Y - 4) mv.X = -1; } }
        }
        float fast = Input.IsKeyPressed(Key.Shift) ? 2 : 1; var f = new Vector3(MathF.Cos(Yaw), 0, MathF.Sin(Yaw)); var r = new Vector3(-f.Z, 0, f.X); if (mv != Vector2.Zero) { Moved = true; Frei = null; Pivot += (f * mv.X + r * mv.Y) * (6 + Dist * 0.85f) * fast * dt; } else if (Follow?.Invoke() is Vector3 t) Pivot = Pivot.Lerp(t, 1 - MathF.Exp(-4 * dt));
        Dist = Mathf.Lerp(Dist, WantDist, 1 - MathF.Exp(-9 * dt)); Stell(dt);
    }
    /// <summary>Kamera auf den Blickpunkt ausrichten</summary>
    public void Stell(float dt)
    {
        if (G == null) return; var f = new Vector3(MathF.Cos(Yaw), 0, MathF.Sin(Yaw)); if (Frei != null) { if (Frei() is Vector3 z) { Pivot = z; var q = z - f * MathF.Cos(Pitch) * Dist + Vector3.Up * MathF.Sin(Pitch) * Dist; q.Y = Math.Max(q.Y, G.H(Mathf.Clamp(q.X, 0, G.W), Mathf.Clamp(q.Z, 0, G.D)) + 0.9f); LookAtFromPosition(q, z); return; } Frei = null; } Pivot = new Vector3(Mathf.Clamp(Pivot.X, 0, G.W), 0, Mathf.Clamp(Pivot.Z, 0, G.D)); Pivot.Y = G.H(Pivot.X, Pivot.Z) + 1.2f; var o = Pivot - f * MathF.Cos(Pitch) * Dist + Vector3.Up * MathF.Sin(Pitch) * Dist; o.Y = Math.Max(o.Y, G.H(o.X, o.Z) + 0.9f); LookAtFromPosition(o, Pivot); if (shake > 0.004f) { shT += dt * 38; float s = shake * shake; Rotation += new Vector3(MathF.Sin(shT) + 0.6f * MathF.Sin(shT * 2.3f), MathF.Sin(shT * 1.27f + 2), 0.8f * MathF.Sin(shT * 0.9f + 1)) * 0.011f * Math.Min(1, s + shake * 0.4f); Position += Vector3.Up * MathF.Sin(shT * 1.6f) * 0.05f * shake * Math.Min(3, Dist / 20); shake *= MathF.Exp(-6.5f * dt); }
    }
}
