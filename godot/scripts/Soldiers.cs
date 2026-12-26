using Godot;
using System;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

/// <summary>Leistungstest: viele Soldaten als MultiMesh, Gehbewegung im Shader, Marsch in Gruppen; weichen dem Panzer aus.</summary>
public partial class Soldiers : Node3D
{
    struct Man { public Vector2 P; public float Dir, Phase, Sp, Tint, SlotX, SlotY; public int Squad; }
    Man[] men = Array.Empty<Man>(); (Vector2 p, float dir, int way)[] squads = Array.Empty<(Vector2, float, int)>();
    readonly Terrain ground; readonly MultiMesh mm; readonly Vector2[] route; public int Count => men.Length; readonly Random rnd = new(39);

    public Soldiers(Terrain t)
    {
        ground = t; mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = Figure() }; AddChild(new MultiMeshInstance3D { Multimesh = mm, CustomAabb = new Aabb(new Vector3(-200, -40, -200), new Vector3(400, 80, 400)) });
        var l = new System.Collections.Generic.List<Vector2>(); for (float x = -90; x <= 90; x += 12) l.Add(new Vector2(x, Terrain.RoadZ(x) - 7)); for (float x = 90; x >= -90; x -= 12) l.Add(new Vector2(x, Terrain.RoadZ(x) + 12)); route = l.ToArray();
    }

    /// <summary>Deutscher Schütze 1939: Stahlhelm M35, Feldbluse, Koppelzeug, Marschstiefel, Karabiner umgehängt</summary>
    static ArrayMesh Figure()
    {
        Color coat = new(0.115f, 0.135f, 0.10f), trou = new(0.15f, 0.155f, 0.14f), boot = new(0.025f, 0.021f, 0.018f), skin = new(0.48f, 0.30f, 0.21f), helm = new(0.085f, 0.095f, 0.08f), lea = new(0.03f, 0.024f, 0.02f), wood = new(0.20f, 0.10f, 0.045f), steel = new(0.05f, 0.05f, 0.052f), can = new(0.13f, 0.14f, 0.11f);
        var k = new MeshKit();
        foreach (int s in new[] { -1, 1 })
        {
            k.Tag = new Vector2(s < 0 ? 1 : 2, 0); k.Lathe(P(0, s * 0.095, 0.95), Vector3.Down, new[] { (0.0, -0.03), (0.1, 0.0), (0.095, 0.15), (0.07, 0.45), (0.0, 0.46) }, 8, trou);
            k.Tag = new Vector2(s < 0 ? 3 : 4, 0); k.Lathe(P(-0.01, s * 0.095, 0.52), Vector3.Down, new[] { (0.0, 0.0), (0.066, 0.02), (0.068, 0.16), (0.048, 0.42), (0.05, 0.5), (0.0, 0.5) }, 8, boot); k.Extrude(new Vector2[] { new(-0.075f, 0), new(0.18f, 0), new(0.2f, 0.035f), new(0.09f, 0.105f), new(-0.065f, 0.12f) }, s * 0.095 - 0.045, s * 0.095 + 0.045, boot, 0.012);
        }
        k.Tag = Vector2.Zero;
        // Bluse: Schoss, Taille, Brust, Schultern (oval durch Skalierung über zwei Drehkörper)
        k.Ovals(new[] { (0.74, 0.155, 0.21, 0.0), (0.86, 0.14, 0.19, 0.0), (0.96, 0.122, 0.172, 0.0) }, 14, coat); k.Ovals(new[] { (0.95, 0.128, 0.178, 0.0), (0.995, 0.128, 0.178, 0.0) }, 14, lea);
        k.Ovals(new[] { (0.985, 0.12, 0.17, 0.0), (1.12, 0.13, 0.185, 0.005), (1.28, 0.138, 0.2, 0.005), (1.38, 0.12, 0.205, 0.0), (1.44, 0.095, 0.17, 0.0), (1.475, 0.075, 0.09, 0.005), (1.51, 0.068, 0.07, 0.01) }, 14, coat);
        foreach (int s in new[] { -1, 1 }) k.Ball(P(0, s * 0.2, 1.405), new Vector3(0.068f, 0.062f, 0.062f), 8, coat);
        k.Rod(P(0.01, 0, 1.46), P(0.02, 0, 1.58), 0.058, skin, 8); k.Ball(P(0.025, 0, 1.63), new Vector3(0.095f, 0.115f, 0.078f), 10, skin);
        // Helm M35: Glocke, gezogener Nacken- und Ohrenschutz
        k.Ovals(new[] { (1.632, 0.150, 0.132, -0.008), (1.668, 0.136, 0.118, 0.0), (1.70, 0.130, 0.113, 0.004), (1.74, 0.112, 0.097, 0.006), (1.77, 0.078, 0.068, 0.006), (1.785, 0.03, 0.026, 0.006), (1.788, 0.001, 0.001, 0.006) }, 18, helm, c => c > 0.5 ? 0.004 : 0.045 * Math.Min(1, (0.5 - c) / 0.9));
        // Patronentaschen, Gasmaskenbüchse, Brotbeutel, Zeltbahnrolle, Spaten
        foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) k.Box(0.115 - i * 0.012, 0.165 - i * 0.012, s * (0.045 + i * 0.05) - 0.022, s * (0.045 + i * 0.05) + 0.022, 0.93, 1.02, lea, 0.005);
        k.Rod(P(-0.16, 0.17, 0.98), P(-0.15, -0.1, 1.0), 0.06, can, 10); k.Box(-0.19, -0.12, 0.03, 0.2, 0.78, 0.95, can.Lightened(0.12f), 0.015); k.Rod(P(-0.15, -0.12, 1.14), P(-0.15, 0.12, 1.14), 0.055, new Color(0.17f, 0.15f, 0.09f), 8); k.Box(-0.13, -0.1, -0.24, -0.12, 0.7, 0.92, lea, 0.005);
        // rechter Arm hält den Riemen, linker schwingt
        k.Rod(P(0, 0.225, 1.40), P(-0.05, 0.27, 1.16), 0.055, coat, 8, 0.045); k.Rod(P(-0.05, 0.27, 1.16), P(0.12, 0.2, 1.28), 0.045, coat, 8, 0.035); k.Ball(P(0.14, 0.19, 1.3), new Vector3(0.045f, 0.04f, 0.035f), 6, skin);
        k.Tag = new Vector2(5, 0); k.Rod(P(0, -0.225, 1.40), P(-0.01, -0.25, 1.14), 0.055, coat, 8, 0.045); k.Rod(P(-0.01, -0.25, 1.14), P(0.05, -0.24, 0.9), 0.044, coat, 8, 0.034); k.Ball(P(0.06, -0.24, 0.86), new Vector3(0.04f, 0.055f, 0.035f), 6, skin);
        // Karabiner 98k über der rechten Schulter: 1,11 m, Schaft, Lauf, Kammergriff
        k.Tag = Vector2.Zero; Vector3 A = P(-0.1, 0.2, 0.82), B = P(-0.075, 0.16, 1.93); Vector3 R(double t) => A.Lerp(B, (float)t); k.Rod(R(0), R(0.3), 0.034, wood, 6, 0.022); k.Rod(R(0.3), R(0.78), 0.022, wood, 6, 0.017); k.Rod(R(0.4), R(1), 0.011, steel, 6, 0.008); k.Rod(R(0.36), R(0.36) + P(0.02, 0.06, -0.01), 0.008, steel, 5); k.Rod(P(-0.09, 0.19, 1.0), P(0.09, 0.15, 1.38), 0.009, lea, 4); k.Rod(P(0.09, 0.15, 1.38), P(-0.08, 0.165, 1.6), 0.009, lea, 4);
        return k.Build(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/soldier.gdshader") });
    }

    public void Set(int n)
    {
        men = new Man[n]; int per = 10, sq = (n + per - 1) / per; squads = new (Vector2, float, int)[sq];
        for (int i = 0; i < sq; i++) { float u = i / (float)sq * route.Length; int a = (int)u; var p = route[a].Lerp(route[(a + 1) % route.Length], u - a); squads[i] = (p, 0, (a + 1) % route.Length); }
        for (int i = 0; i < n; i++) { int s = i / per, j = i % per; float sx = -(j / 2) * 1.6f + (float)rnd.NextDouble() * 0.5f, sy = (j % 2 - 0.5f) * 1.5f + (float)rnd.NextDouble() * 0.5f; men[i] = new Man { Squad = s, SlotX = sx, SlotY = sy, P = squads[s].p + new Vector2(sx, sy), Phase = (float)rnd.NextDouble() * 6.28f, Tint = (float)rnd.NextDouble() }; }
        mm.InstanceCount = n; Step(0.001f, new Vector2(1e6f, 0), 0, 0);
    }

    public void Step(float dt, Vector2 tank, float heading, float tankV)
    {
        for (int i = 0; i < squads.Length; i++) { var (p, d, w) = squads[i]; var to = route[w] - p; if (to.Length() < 1.5f) w = (w + 1) % route.Length; d = Mathf.RotateToward(d, to.Angle(), dt * 0.9f); p += to.Normalized() * 1.3f * dt; squads[i] = (p, d, w); }
        var f = Vector2.FromAngle(heading); var r = new Vector2(-f.Y, f.X);
        for (int i = 0; i < men.Length; i++)
        {
            ref var m = ref men[i]; var (sp, sd, _) = squads[m.Squad]; var goal = sp + new Vector2(m.SlotX, m.SlotY).Rotated(sd); var to = goal - m.P; float dist = to.Length(), vt = Mathf.Clamp(dist * 1.6f, 0, 2.3f); var v = dist > 0.05f ? to / dist * vt : Vector2.Zero;
            // Panzer: Rechteck mit Abstand; wer davor steht, geht zügig seitlich weg
            var q = m.P - tank; float lx = q.Dot(f), ly = q.Dot(r), ex = 3.5f + (lx > 0 ? tankV * 1.4f : 0), ey = 2.1f; if (Math.Abs(lx) < ex && Math.Abs(ly) < ey) { v = r * (ly >= 0 ? 2.8f : -2.8f); if (Math.Abs(ly) > 1.7f && dist > 0.5f) v += f * 1.2f * Math.Sign(to.Dot(f)); }
            float speed = v.Length(); m.Sp = Mathf.MoveToward(m.Sp, speed, 3.2f * dt); if (speed > 0.05f) { m.P += v / speed * m.Sp * dt; m.Dir = Mathf.RotateToward(m.Dir, speed > 0.35f ? v.Angle() : sd, 4 * dt); }
            foreach (var t in ground.TreesNear(m.P, 0.55f)) { var o = m.P - t; m.P = t + (o.LengthSquared() > 1e-4f ? o.Normalized() : r) * 0.55f + new Vector2(-o.Y, o.X).Normalized() * 0.6f * dt; }
            m.Phase = (m.Phase + m.Sp * dt * 4.1f) % Mathf.Tau;
            float c = MathF.Cos(m.Dir), s = MathF.Sin(m.Dir), k = 0.96f + 0.08f * m.Tint; mm.SetInstanceTransform(i, new Transform3D(new Vector3(c, 0, s) * k, Vector3.Up * k, new Vector3(-s, 0, c) * k, ground.At(m.P.X, m.P.Y))); mm.SetInstanceCustomData(i, new Color(m.Phase, Math.Min(1, m.Sp / 1.3f), m.Tint));
        }
    }
}
