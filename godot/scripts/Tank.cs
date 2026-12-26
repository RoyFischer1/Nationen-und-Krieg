using Godot;
using System;

namespace NationenUndKrieg;

/// <summary>Fahrphysik des Pz IV, übernommen aus Prototyp 0.20 (drive.ts): Trägheit, Drehen auf der Stelle, Federung, Turmschwenken.</summary>
public partial class Tank : Node3D
{
    const float Acc = 0.5f, Brake = 1.3f, Pivot = 0.36f, TurretRate = 0.245f, VMax = 5.2f;
    public TankModel Model = new("de_pz4");
    public Vector2 Pos; public float Heading, V, Aim, Recoil; public Vector2? Goal; public Vector3? AimAt;
    readonly Terrain ground; readonly MultiMesh ruts = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true };
    float pitch, pitchV, roll, rollV, sinceRut, reload; int rutN; readonly GpuParticles3D dust, exhaust, smoke; readonly OmniLight3D flash = new() { LightColor = new Color(1, 0.75f, 0.4f), OmniRange = 26, LightEnergy = 0, ShadowEnabled = true };
    MeshInstance3D flame; const int RutMax = 3000;

    public Tank(Terrain t, Vector2 pos, float heading)
    {
        ground = t; Pos = pos; Heading = Aim = heading; AddChild(Model);
        dust = Puff(70, 2.2f, new Color(0.42f, 0.34f, 0.23f, 0.28f), 0.7f, 3.2f, 0.6f, new Vector3(0.4f, 0.1f, 1.5f)); dust.Position = new Vector3(-2.7f, 0.25f, 0); Model.AddChild(dust);
        exhaust = Puff(26, 1.6f, new Color(0.13f, 0.13f, 0.14f, 0.3f), 0.18f, 1.1f, 0.9f, new Vector3(0.1f, 0.05f, 0.5f)); exhaust.Position = new Vector3(-3.2f, 0.75f, 0); Model.AddChild(exhaust);
        smoke = Puff(40, 2.6f, new Color(0.6f, 0.58f, 0.54f, 0.45f), 0.4f, 2.6f, 1.2f, new Vector3(0.3f, 0.1f, 0.1f)); smoke.OneShot = true; smoke.Explosiveness = 0.95f; smoke.Emitting = false; var m = (ParticleProcessMaterial)smoke.ProcessMaterial; m.Direction = Vector3.Right; m.Spread = 24; m.InitialVelocityMin = 1; m.InitialVelocityMax = 7; m.DampingMin = 3; m.DampingMax = 5; Model.Gun.AddChild(smoke); smoke.Position = new Vector3(1.6f, 0, 0);
        Model.Gun.AddChild(flash); flash.Position = new Vector3(1.9f, 0, 0);
        var k = new MeshKit(); k.Lathe(Vector3.Zero, Vector3.Right, new[] { (0.05, 0.0), (0.2, 0.35), (0.12, 0.9), (0.0, 1.5) }, 10, Colors.White); for (int i = 0; i < 6; i++) { float a = Mathf.Tau * i / 6; k.Rod(new Vector3(0.05f, 0, 0), new Vector3(0.5f, MathF.Cos(a) * 0.55f, MathF.Sin(a) * 0.55f), 0.07, Colors.White, 5, 0.0); }
        flame = new MeshInstance3D { Mesh = k.Build(new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(4f, 2.4f, 0.8f), BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha }), Position = new Vector3(1.32f, 0, 0), Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; Model.Gun.AddChild(flame);
        var q = new QuadMesh { Size = new Vector2(0.4f, 0.42f), Orientation = PlaneMesh.OrientationEnum.Y }; q.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/rut.gdshader") }; ruts.Mesh = q; ruts.InstanceCount = RutMax; ruts.VisibleInstanceCount = 0;
        t.AddChild(new MultiMeshInstance3D { Multimesh = ruts, CustomAabb = new Aabb(new Vector3(-200, -50, -200), new Vector3(400, 100, 400)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Settle(0);
    }

    static GpuParticles3D Puff(int n, float life, Color c, float s0, float s1, float up, Vector3 box)
    {
        var g = new Gradient(); g.SetColor(0, new Color(c, 0)); g.SetColor(1, new Color(c, 0)); g.AddPoint(0.12f, c); g.AddPoint(0.5f, new Color(c, c.A * 0.45f)); var cu = new Curve(); cu.AddPoint(new Vector2(0, s0 / s1)); cu.AddPoint(new Vector2(1, 1));
        var pm = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = box, Direction = new Vector3(-0.6f, 1, 0), Spread = 30, InitialVelocityMin = up * 0.4f, InitialVelocityMax = up, Gravity = new Vector3(0.25f, 0.15f, 0), ScaleMin = s1 * 0.6f, ScaleMax = s1, ScaleCurve = new CurveTexture { Curve = cu }, ColorRamp = new GradientTexture1D { Gradient = g }, AngleMin = 0, AngleMax = 360 };
        var fg = new Gradient(); fg.SetColor(0, Colors.White); fg.SetColor(1, new Color(1, 1, 1, 0)); var tex = new GradientTexture2D { Gradient = fg, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(0.5f, 0.02f), Width = 64, Height = 64 };
        return new GpuParticles3D { Amount = n, Lifetime = life, ProcessMaterial = pm, LocalCoords = false, Emitting = true, AmountRatio = 0, VisibilityAabb = new Aabb(new Vector3(-20, -5, -20), new Vector3(40, 20, 40)), CastShadow = ShadowOff, DrawPass1 = new QuadMesh { Material = new StandardMaterial3D { AlbedoTexture = tex, VertexColorUseAsAlbedo = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true, Roughness = 1, ProximityFadeEnabled = true, ProximityFadeDistance = 0.6f } } };
    }
    const GeometryInstance3D.ShadowCastingSetting ShadowOff = GeometryInstance3D.ShadowCastingSetting.Off;
    static float Diff(float a, float b) => Mathf.Wrap(a - b, -Mathf.Pi, Mathf.Pi);

    public void Fire()
    {
        if (reload > 0) return; reload = 3.5f; Recoil = 0.36f; flash.LightEnergy = 9; flame.Visible = true; flame.Rotation = new Vector3(GD.Randf() * 6, 0, 0); smoke.AmountRatio = 1; smoke.Restart();
        // Rückstoss wirft den Aufbau gegen die Schussrichtung
        float rel = Diff(Aim, Heading); pitchV += 0.32f * MathF.Cos(rel); rollV -= 0.26f * MathF.Sin(rel);
    }

    float back, lastOff;
    /// <summary>Rumpf (Länge 5,9 m, Breite 2,9 m) berührt einen Baumstamm</summary>
    bool Hits(Vector2 p, float h) { var f = Vector2.FromAngle(h); foreach (var t in ground.TreesNear(p, 3.6f)) { var q = t - p; if (Math.Abs(q.Dot(f)) < 3.15f && Math.Abs(q.Cross(f)) < 1.62f) return true; } return false; }
    /// <summary>nächste Richtung zum Ziel, in der auf gut 12 m kein Stamm im Weg steht</summary>
    float Clear(float want, float dist)
    {
        float look = Math.Min(12, dist), best = want, bc = 1e9f;
        for (int i = 0; i <= 26; i++)
        {
            float off = (i + 1) / 2 * 0.12f * ((i & 1) == 0 ? 1 : -1), free = look; var f = Vector2.FromAngle(want + off);
            foreach (var t in ground.TreesNear(Pos + f * look * 0.5f, look * 0.5f + 4)) { var q = t - Pos; float a = q.Dot(f); if (a > -1 && a < look + 3 && Math.Abs(q.Cross(f)) < 1.95f) free = Math.Min(free, Math.Max(0, a - 3)); }
            float cost = Math.Abs(off) + (look - free) * 0.35f + Math.Abs(off - lastOff) * 0.25f; if (cost < bc) { bc = cost; best = off; }
        }
        lastOff = best; return want + best;
    }

    public void Step(float dt)
    {
        float vt = 0, rate = 0, v0 = V, h0 = Heading; var p0 = Pos;
        if (Goal is Vector2 g)
        {
            var d = g - Pos; float dist = d.Length(), diff = Diff(Clear(d.Angle(), dist), Heading);
            if (dist < 2.2f || (dist < 5 && MathF.Abs(diff) > 1.3f)) Goal = null;
            else { if (MathF.Abs(lastOff) > 0.05f) vt = 1.8f; else vt = VMax; vt = Math.Min(vt, MathF.Sqrt(2 * Brake * 0.8f * Math.Max(0, dist - 1.2f))) * Math.Max(0, 1 - Math.Max(0, MathF.Abs(diff) - 0.35f) / 0.7f); rate = Pivot * (V < 1 ? 1 : 0.7f); Heading += Mathf.Clamp(diff, -rate * dt, rate * dt); }
        }
        if (back > 0) { back -= dt; vt = -1.2f; }
        V = vt > V ? Math.Min(vt, V + Acc * dt) : Math.Max(vt, V - (V > 0 ? Brake : Acc) * dt);
        float a = (V - v0) / dt, w = Diff(Heading, h0) / dt; var dir = Vector2.FromAngle(Heading); var np = Pos + dir * V * dt;
        if (Math.Abs(np.X) < 190 && Math.Abs(np.Y) < 190 && np.DistanceTo(new Vector2(Terrain.House.X, Terrain.House.Z)) > 9.5f) Pos = np; else { V = 0; Goal = null; }
        // Bäume sind fest: berührt der Rumpf einen Stamm, gilt die Bewegung nicht, und der Fahrer setzt zurück
        if (Hits(Pos, Heading) && !Hits(p0, h0)) { Pos = p0; Heading = h0; w = 0; if (back <= 0) back = 2.2f; else back = 0; V = 0; }
        Model.Roll((V + w * Model.HalfTrack) * dt, (V - w * Model.HalfTrack) * dt);
        // Turm
        float want = AimAt is Vector3 p ? new Vector2(p.X - Pos.X, p.Z - Pos.Y).Angle() : Heading; Aim = Diff(Aim + Mathf.Clamp(Diff(want, Aim), -TurretRate * dt, TurretRate * dt), 0);
        // Federung
        float bump = V > 0.3f ? (MathF.Sin(Pos.X * 1.9f + Pos.Y) * MathF.Sin(Pos.Y * 1.3f - Pos.X * 0.6f)) * 0.012f * Math.Min(1, V / 3) : 0;
        pitchV += ((a * 0.028f + bump - pitch) * 30 - 3.6f * pitchV) * dt; pitch += pitchV * dt; rollV += ((V * w * 0.035f + bump * 0.7f - roll) * 30 - 3.6f * rollV) * dt; roll += rollV * dt;
        Recoil = Math.Max(0, Recoil - dt * (Recoil > 0.3f ? 0.5f : 0.35f)); reload -= dt; flash.LightEnergy = Math.Max(0, flash.LightEnergy - dt * 90); if (flash.LightEnergy <= 0) flame.Visible = false;
        dust.AmountRatio = Mathf.Clamp(V / 5 + MathF.Abs(w), 0, 1) * 0.9f; exhaust.AmountRatio = Mathf.Clamp(0.12f + a * 1.6f + MathF.Abs(w), 0, 1);
        sinceRut += (V + MathF.Abs(w) * 0.8f) * dt; if (sinceRut > 0.38f) { sinceRut = 0; Ruts(); }
        Settle(dt);
    }

    void Settle(float dt)
    {
        // Auf vier Punkten der Ketten stehen
        Vector2 f = Vector2.FromAngle(Heading), r = new(-f.Y, f.X); float lx = 1.75f, ly = Model.HalfTrack; float S(float i, float j) { var q = Pos + f * lx * i + r * ly * j; return ground.H(q.X, q.Y); }
        float a = S(1, -1), b = S(1, 1), c = S(-1, -1), d = S(-1, 1); var fw = new Vector3(f.X * 2 * lx, (a + b - c - d) / 2, f.Y * 2 * lx).Normalized(); var rt = new Vector3(r.X * 2 * ly, (b + d - a - c) / 2, r.Y * 2 * ly).Normalized(); var up = rt.Cross(fw).Normalized(); rt = fw.Cross(up);
        Model.Transform = new Transform3D(fw, up, rt, new Vector3(Pos.X, (a + b + c + d) / 4 - 0.015f, Pos.Y));
        Model.Body.Rotation = new Vector3(roll, 0, pitch); Model.Turret.Rotation = new Vector3(0, -Diff(Aim, Heading), 0);
        Model.Gun.Position = new Vector3(gunX - 0, Model.Gun.Position.Y, 0); foreach (var ch in Model.Gun.GetChildren()) if (ch is MeshInstance3D mi && mi != flame) mi.Position = new Vector3(-Recoil * 0.5f, 0, 0);
    }
    float gunX => _gx ??= Model.Gun.Position.X; float? _gx;

    void Ruts()
    {
        foreach (int s in new[] { -1, 1 })
        {
            Vector2 f = Vector2.FromAngle(Heading), r = new(-f.Y, f.X), q = Pos - f * 1.6f + r * s * Model.HalfTrack; var n = ground.Normal(q.X, q.Y); var fw = new Vector3(f.X, 0, f.Y); var rt = fw.Cross(n).Normalized(); fw = n.Cross(rt);
            int i = rutN++ % RutMax; ruts.SetInstanceTransform(i, new Transform3D(rt, n, -fw, ground.At(q.X, q.Y) + n * 0.035f)); ruts.SetInstanceCustomData(i, new Color(1, 0, 0)); ruts.VisibleInstanceCount = Math.Min(RutMax, rutN);
        }
    }
}
