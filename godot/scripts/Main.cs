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
    DirectionalLight3D sonne = null!; readonly Himmel himmel = new(); Godot.Environment luft = null!;
    /// <summary>Licht und Luft je Schauplatz: Polen mild, Nordafrika hart, hell und staubig am Horizont</summary>
    void Klima(bool dry, bool steppe = false, bool winter = false)
    {
        Effects.Klima(dry, winter); Tarnung.Wueste = dry; Tarnung.Winter = Baum.Winter = Outfit.Winter = winter; RenderingServer.GlobalShaderParameterSet("winter", winter ? 1f : 0f); RenderingServer.GlobalShaderParameterSet("wueste", dry ? 1f : 0f); sonne.RotationDegrees = dry ? new Vector3(-47, 122, 0) : new Vector3(-38, 128, 0); RenderingServer.GlobalShaderParameterSet("sonne", sonne.Basis.Z); sonne.LightColor = dry ? new Color(1, 0.945f, 0.845f) : new Color(1, 0.93f, 0.82f); sonne.LightEnergy = dry ? 2.05f : 1.75f; himmel.SkyTopColor = dry ? new Color(0.225f, 0.420f, 0.680f) : new Color(0.27f, 0.42f, 0.62f); himmel.SkyHorizonColor = dry ? new Color(0.800f, 0.745f, 0.640f) : new Color(0.70f, 0.73f, 0.73f); himmel.GroundHorizonColor = dry ? new Color(0.760f, 0.690f, 0.570f) : new Color(0.66f, 0.69f, 0.68f); himmel.GroundBottomColor = dry ? new Color(0.42f, 0.33f, 0.21f) : new Color(0.2f, 0.18f, 0.14f);
        luft.FogLightColor = dry ? new Color(0.790f, 0.715f, 0.590f) : new Color(0.66f, 0.69f, 0.68f); luft.FogDensity = dry ? 0.00046f : 0.00038f; luft.TonemapExposure = dry ? 1.02f : 1.15f; luft.AdjustmentSaturation = dry ? 1.06f : 1.12f;
        // Ukraine: hoher Sommerhimmel, warmes Licht, am Horizont flimmernder Staub
        if (steppe) { sonne.RotationDegrees = new Vector3(-44, 136, 0); RenderingServer.GlobalShaderParameterSet("sonne", sonne.Basis.Z); sonne.LightColor = new Color(1, 0.935f, 0.815f); sonne.LightEnergy = 1.95f; himmel.SkyTopColor = new Color(0.20f, 0.385f, 0.660f); himmel.SkyHorizonColor = new Color(0.735f, 0.755f, 0.735f); himmel.GroundHorizonColor = new Color(0.690f, 0.690f, 0.625f); himmel.GroundBottomColor = new Color(0.20f, 0.17f, 0.12f); luft.FogLightColor = new Color(0.700f, 0.705f, 0.655f); luft.FogDensity = 0.00034f; luft.TonemapExposure = 1.10f; luft.AdjustmentSaturation = 1.13f; }
        // Moskau: Dezembermittag, Sonne flach über dem Wald, kaltes Himmelslicht, Dunst über dem Schnee
        if (winter) { sonne.RotationDegrees = new Vector3(-19, 132, 0); RenderingServer.GlobalShaderParameterSet("sonne", sonne.Basis.Z); sonne.LightColor = new Color(1, 0.895f, 0.755f); sonne.LightEnergy = 1.55f; himmel.SkyTopColor = new Color(0.300f, 0.430f, 0.600f); himmel.SkyHorizonColor = new Color(0.730f, 0.760f, 0.790f); himmel.GroundHorizonColor = new Color(0.700f, 0.735f, 0.780f); himmel.GroundBottomColor = new Color(0.56f, 0.60f, 0.66f); luft.FogLightColor = new Color(0.690f, 0.725f, 0.770f); luft.FogDensity = 0.00085f; luft.TonemapExposure = 0.94f; luft.AdjustmentSaturation = 1.06f; }
        himmel.Wolken(dry ? 1 : steppe ? 2 : winter ? 3 : 0, sonne.Basis.Z);
    }
    public Game Start(GameConfig c) { last = c; Tarnung.Jahr = c.Map?.Year ?? 1939; Klima(c.Map is { Ort: Schauplatz.Nordafrika }, c.Map is { Ort: Schauplatz.Ukraine }, c.Map is { Ort: Schauplatz.Moskau }); Effects.Sonne(sonne); var g = new Game(c); g.OnMenu = () => CallDeferred(nameof(ShowMenu)); g.OnAgain = q => Callable.From(() => { Start(q); }).CallDeferred(); Swap(g); return g; }
    void Light()
    {
        AddChild(sonne = new DirectionalLight3D { RotationDegrees = new Vector3(-38, 128, 0), LightColor = new Color(1, 0.93f, 0.82f), LightEnergy = 1.75f, ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowMaxDistance = 260, DirectionalShadowBlendSplits = true, LightAngularDistance = 0, ShadowBias = 0.03f, ShadowNormalBias = 1.0f, ShadowBlur = 1.0f });
        himmel.SkyTopColor = new Color(0.27f, 0.42f, 0.62f); himmel.SkyHorizonColor = new Color(0.70f, 0.73f, 0.73f); himmel.GroundHorizonColor = new Color(0.66f, 0.69f, 0.68f); himmel.GroundBottomColor = new Color(0.2f, 0.18f, 0.14f); var sky = new Sky { SkyMaterial = himmel.Mat };
        AddChild(new WorldEnvironment { Environment = luft = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = sky, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 0.85f, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.15f, SsaoEnabled = true, SsaoRadius = 0.9f, SsaoIntensity = 2.6f, FogEnabled = true, FogLightColor = new Color(0.66f, 0.69f, 0.68f), FogDensity = 0.00038f, FogSkyAffect = 0.2f, GlowEnabled = true, GlowIntensity = 0.35f, AdjustmentEnabled = true, AdjustmentContrast = 1.14f, AdjustmentSaturation = 1.12f } });
    }
}
