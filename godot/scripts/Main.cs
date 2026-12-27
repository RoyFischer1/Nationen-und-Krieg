using Godot;
using System;
using System.Linq;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>Start: Menü, Partie oder Selbsttest</summary>
public partial class Main : Node3D
{
    Node? cur; GameConfig? last; public static string? Arg(string k) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--" + k + "="))?[(k.Length + 3)..];
    public static string Version => ProjectSettings.GetSetting("application/config/version").AsString();
    public override void _Ready() { GetWindow().Title = "Nationen und Krieg " + Version; Style.Zoom(GetWindow(), 0); Light(); if (Arg("galerie") is string g) { AddChild(new Gallery { Dir = g }); return; } AddChild(new Portraits()); if (Arg("test") is string t) { AddChild(new SelfTest { Dir = t, Host = this }); return; } ShowMenu(); }
    void Swap(Node n) { cur?.QueueFree(); cur = n; AddChild(n); }
    public void ShowMenu() => Swap(new Menu(c => Start(c), last));
    public Game Start(GameConfig c) { last = c; var g = new Game(c); g.OnMenu = () => CallDeferred(nameof(ShowMenu)); g.OnAgain = q => Callable.From(() => { Start(q); }).CallDeferred(); Swap(g); return g; }
    void Light()
    {
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-38, 128, 0), LightColor = new Color(1, 0.93f, 0.82f), LightEnergy = 1.75f, ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowMaxDistance = 260, DirectionalShadowBlendSplits = true, LightAngularDistance = 0.5f, ShadowBias = 0.03f, ShadowNormalBias = 1.2f });
        var sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color(0.27f, 0.42f, 0.62f), SkyHorizonColor = new Color(0.70f, 0.73f, 0.73f), GroundHorizonColor = new Color(0.66f, 0.69f, 0.68f), GroundBottomColor = new Color(0.2f, 0.18f, 0.14f), SkyCurve = 0.12f } };
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = sky, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 0.85f, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.15f, SsaoEnabled = true, SsaoRadius = 0.9f, SsaoIntensity = 2.6f, FogEnabled = true, FogLightColor = new Color(0.66f, 0.69f, 0.68f), FogDensity = 0.00038f, FogSkyAffect = 0.2f, GlowEnabled = true, GlowIntensity = 0.35f, AdjustmentEnabled = true, AdjustmentContrast = 1.14f, AdjustmentSaturation = 1.12f } });
    }
}
