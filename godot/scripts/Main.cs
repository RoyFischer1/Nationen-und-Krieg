using Godot;
using System;
using System.Linq;

namespace NationenUndKrieg;

public partial class Main : Node3D
{
    Terrain ground = new(); Tank tank = null!; Soldiers men = null!; RtsCamera cam = new(); Label hud = null!; bool help = true, follow; double fpsT; int frames; double fps, worst, worstRun;
    string? shots;

    public override void _Ready()
    {
        shots = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shots="))?[8..];
        AddChild(ground); Light();
        tank = new Tank(ground, new Vector2(8, Terrain.RoadZ(8) + 1), 0.35f); AddChild(tank); men = new Soldiers(ground); AddChild(men); men.Set(300);
        cam.Ground = ground; cam.Pivot = new Vector3(8, 0, Terrain.RoadZ(8)); cam.Yaw = 2.5f; cam.Far = 900; cam.Fov = 48; AddChild(cam); cam.MakeCurrent(); cam.Follow = () => follow ? tank.Model.Position : null;
        var layer = new CanvasLayer(); AddChild(layer); hud = new Label { Position = new Vector2(18, 14) }; hud.AddThemeFontSizeOverride("font_size", 17); hud.AddThemeColorOverride("font_shadow_color", Colors.Black); hud.AddThemeConstantOverride("shadow_offset_x", 1); hud.AddThemeConstantOverride("shadow_offset_y", 1); layer.AddChild(hud);
        if (shots != null) RunShots();
    }

    void Light()
    {
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-38, 128, 0), LightColor = new Color(1, 0.93f, 0.82f), LightEnergy = 1.75f, ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowMaxDistance = 170, DirectionalShadowBlendSplits = true, LightAngularDistance = 0.5f, ShadowBias = 0.03f, ShadowNormalBias = 1.2f });
        var sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color(0.27f, 0.42f, 0.62f), SkyHorizonColor = new Color(0.70f, 0.73f, 0.73f), GroundHorizonColor = new Color(0.66f, 0.69f, 0.68f), GroundBottomColor = new Color(0.2f, 0.18f, 0.14f), SkyCurve = 0.12f } };
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = sky, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 0.85f, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.15f, SsaoEnabled = true, SsaoRadius = 0.9f, SsaoIntensity = 2.6f, FogEnabled = true, FogLightColor = new Color(0.66f, 0.69f, 0.68f), FogDensity = 0.0011f, FogSkyAffect = 0.2f, GlowEnabled = true, GlowIntensity = 0.35f, AdjustmentEnabled = true, AdjustmentContrast = 1.14f, AdjustmentSaturation = 1.12f } });
    }

    Vector3? Mouse() { var m = GetViewport().GetMousePosition(); return ground.Ray(cam.ProjectRayOrigin(m), cam.ProjectRayNormal(m)); }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } b) { if (b.ButtonIndex == MouseButton.Right && Mouse() is Vector3 p) tank.Goal = new Vector2(p.X, p.Z); if (b.ButtonIndex == MouseButton.Left && Mouse() is Vector3 q) tank.AimAt = q; }
        if (e is InputEventKey { Pressed: true, Echo: false } k) switch (k.PhysicalKeycode)
        {
            case Key.Space: tank.Fire(); break; case Key.F: follow = !follow; break; case Key.H: help = !help; break; case Key.G: foreach (var n in ground.GrassNodes) n.Visible = !n.Visible; break; case Key.X: tank.Goal = null; break;
            case Key.Key1: men.Set(300); worst = 0; break; case Key.Key2: men.Set(1000); worst = 0; break; case Key.Key3: men.Set(3000); worst = 0; break;
            case Key.F11: DisplayServer.WindowSetMode(DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen ? DisplayServer.WindowMode.Maximized : DisplayServer.WindowMode.Fullscreen); break; case Key.Escape: GetTree().Quit(); break;
        }
    }

    void Sim(float dt) { tank.Step(dt); men.Step(dt, tank.Pos, tank.Heading, tank.V); }

    public override void _Process(double delta)
    {
        if (shots != null) return;
        Sim((float)Math.Min(delta, 0.05)); cam.Apply((float)delta);
        frames++; fpsT += delta; worstRun = Math.Max(worstRun, delta); if (fpsT > 1) { fps = frames / fpsT; worst = worstRun; frames = 0; fpsT = 0; worstRun = 0; }
        hud.Text = $"{fps:0} Bilder/s   (langsamstes Bild {worst * 1000:0} ms)   {men.Count} Soldaten   Pz IV: {tank.V * 3.6f:0.0} km/h" + (help ? "\n\nRechtsklick  Panzer fahren        Linksklick  Turm ausrichten        Leertaste  Feuer        X  Halt\nWASD  Kamera schieben        Mausrad  Zoom        Q/E oder mittlere Maustaste  drehen und neigen        F  Panzer folgen\n1 / 2 / 3  300, 1000 oder 3000 Soldaten        F11  Fenster        G  Gras an/aus        H  Hilfe ausblenden        Esc  Beenden" : "");
    }

    async void RunShots()
    {
        async System.Threading.Tasks.Task Snap(string n) { for (int i = 0; i < 4; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{shots}/{n}.png"); GD.Print("Bild ", n); }
        void View(Vector3 p, float yaw, float pitch, float d) { cam.Pivot = p; cam.Yaw = yaw; cam.Pitch = pitch; cam.Dist = cam.WantDist = d; cam.Apply(0.0001f); }
        hud.Visible = false; Vector3 T() => tank.Model.Position;
        for (int i = 0; i < 40; i++) Sim(0.05f);
        View(T(), tank.Heading + 2.55f, 0.22f, 9.5f); await Snap("1_vorn_links");
        View(T(), tank.Heading - 1.571f, 0.16f, 8.5f); await Snap("2_seite"); View(T(), tank.Heading + 0.6f, 0.4f, 10); await Snap("3_hinten");
        View(T() + new Vector3(0, 0, -5), 2.5f, 0.6f, 38); await Snap("4_spiel"); View(new Vector3(-10, 0, -8), 2.2f, 0.42f, 85); await Snap("5_weit");
        tank.Goal = new Vector2(60, Terrain.RoadZ(60) + 6); tank.AimAt = new Vector3(40, 0, -60); string log = ""; for (int i = 0; i < 300; i++) { Sim(0.05f); if (i % 40 == 39) log += $"{tank.V:0.00} "; } GD.Print("Pz IV m/s alle 2 s: ", log, " Turm ", Mathf.RadToDeg(tank.Aim).ToString("0"));
        tank.Fire(); Sim(0.02f); View(T(), 2.3f, 0.35f, 15); await Snap("6_fahrt_feuer");
        View(new Vector3(-20, 0, Terrain.RoadZ(-20) - 7), 0.4f, 0.2f, 8); await Snap("7_soldaten");
        // Eingaben: Rechtsklick setzt das Fahrziel, Linksklick das Richtziel, genau unter der Maus
        tank.Goal = null; tank.AimAt = null; foreach (var (bt, px) in new[] { (MouseButton.Right, new Vector2(500, 330)), (MouseButton.Left, new Vector2(1200, 500)) }) { Input.WarpMouse(px); for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = bt, Pressed = true, Position = px, GlobalPosition = px }); for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        GD.Print($"Klicktest: Maus {GetViewport().GetMousePosition()}  Ziel zurück auf Bild {(tank.Goal is Vector2 tg ? cam.UnprojectPosition(ground.At(tg.X, tg.Y)) : "keins")}, Richtpunkt {(tank.AimAt is Vector3 ta ? cam.UnprojectPosition(ta) : "keiner")}");
        // Probefahrt quer durch den Wald: nie in einem Stamm stehen, trotzdem vorwärtskommen
        tank.Pos = new Vector2(-150, -60); tank.Heading = 0; tank.V = 0; tank.AimAt = null; tank.Goal = new Vector2(-45, -100); float minD = 99; int k = 0; for (; k < 6000 && tank.Goal != null; k++) { Sim(0.05f); var dd = Vector2.FromAngle(tank.Heading); foreach (var t in ground.TreesNear(tank.Pos, 4)) { var q = t - tank.Pos; if (Math.Abs(q.Dot(dd)) < 3) { minD = Math.Min(minD, Math.Abs(q.Dot(new Vector2(-dd.Y, dd.X)))); } } }
        GD.Print($"Waldfahrt: {(tank.Goal == null ? "angekommen" : "NICHT angekommen")} nach {k * 0.05f:0} s, kleinster Abstand Mittellinie-Stamm {minD:0.00} m"); View(T(), tank.Heading + 2.6f, 0.45f, 17); await Snap("8_wald");
        hud.Visible = true; foreach (int n in new[] { 300, 1000, 3000 }) { men.Set(n); var sw = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 100; i++) Sim(0.016f); GD.Print($"{n} Soldaten: Bewegung {sw.Elapsed.TotalMilliseconds / 100:0.00} ms pro Bild"); }
        GetTree().Quit();
    }
}
