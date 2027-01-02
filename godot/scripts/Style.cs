using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>Aussehen der Oberfläche: Feldpost-Papier und dunkles Leder, Messing als Akzent</summary>
public static class Style
{
    public static readonly Color Panel = new(0.075f, 0.072f, 0.062f, 0.90f), Line = new(0.42f, 0.36f, 0.22f, 0.8f), Text = new(0.90f, 0.87f, 0.78f), Muted = new(0.64f, 0.61f, 0.52f), Brass = new(0.86f, 0.70f, 0.36f), DE = new(0.53f, 0.63f, 0.72f), PL = new(0.86f, 0.36f, 0.33f), Own = new(0.30f, 0.62f, 1f), Foe = new(1f, 0.32f, 0.26f), Good = new(0.50f, 0.80f, 0.36f), Bad = new(0.92f, 0.36f, 0.24f);
    public static readonly string[] Cats = { "inf", "sup", "at", "recon", "tank", "art", "luft", "fuehr", "trans" }; public static readonly Dictionary<string, string> CatName = new() { ["inf"] = "Infanterie", ["sup"] = "Unterstützung", ["at"] = "Panzerabwehr", ["recon"] = "Aufklärung", ["tank"] = "Panzer", ["art"] = "Artillerie", ["luft"] = "Luftwaffe", ["fuehr"] = "Führung und Beobachtung", ["trans"] = "Transport und Zugmittel", ["log"] = "Versprengte" };
    /// <summary>Schrift als Abstandsfeld: nur so rundet Godot die Buchstaben bei krummen Fenstergrössen nicht auf ganze Punkte</summary>
    static FontFile Load(string n) { var f = new FontFile { Data = FileAccess.GetFileAsBytes($"res://fonts/{n}.schrift"), Antialiasing = TextServer.FontAntialiasing.Gray, Hinting = TextServer.Hinting.None, SubpixelPositioning = TextServer.SubpixelPositioning.Disabled, KeepRoundingRemainders = true, GenerateMipmaps = false, MultichannelSignedDistanceField = true, MsdfSize = 64, MsdfPixelRange = 12 }; return f; }
    static Font Face(string fam, int w) { var f = Load($"{fam}-latin-{w}-normal"); f.Fallbacks = new Godot.Collections.Array<Font> { Load($"{fam}-latin-ext-{w}-normal"), ThemeDB.FallbackFont }; return f; }
    /// <summary>Grösse der Oberfläche, bleibt gespeichert</summary>
    public static void Zoom(Window w, float by) { const string P = "user://oberflaeche.cfg"; var c = new ConfigFile(); c.Load(P); float k = Mathf.Clamp((float)c.GetValue("ui", "zoom", 1.0f) + by, 0.7f, 1.6f); w.ContentScaleFactor = k; if (by != 0) { c.SetValue("ui", "zoom", k); c.Save(P); } }
    static Font? f0, f1, f2; /// <summary>Barlow (freie Schrift, OFL): Grundschrift, fett, schmal</summary>
    public static Font Font => f0 ??= Face("barlow", 500); public static Font Bold => f1 ??= Face("barlow", 700); public static Font Cond => f2 ??= Face("barlow-semi-condensed", 600);
    /// <summary>Text in die Breite einpassen: erst fett, dann schmal, zuletzt kleiner</summary>
    public static void Fit(CanvasItem c, Vector2 at, string s, float w, int size, Color col) { var f = Bold; if (f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X > w) { f = Cond; while (size > 11 && f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X > w) size--; } c.DrawString(f, at, s, HorizontalAlignment.Left, w, size, col); }
    static StyleBoxFlat Box(Color bg, Color border, int bw = 1, int r = 3, int mx = 10, int my = 6) { var s = new StyleBoxFlat { BgColor = bg, BorderColor = border, ContentMarginLeft = mx, ContentMarginRight = mx, ContentMarginTop = my, ContentMarginBottom = my }; s.SetBorderWidthAll(bw); s.SetCornerRadiusAll(r); return s; }
    static Theme? theme; public static Theme Theme
    {
        get
        {
            if (theme != null) return theme; var t = new Theme { DefaultFontSize = 15, DefaultFont = Font }; t.SetColor("font_color", "Label", Text); t.SetStylebox("panel", "PanelContainer", Box(Panel, Line));
            t.SetStylebox("normal", "Button", Box(new(0.15f, 0.14f, 0.115f, 0.95f), new(0.32f, 0.28f, 0.19f))); t.SetStylebox("hover", "Button", Box(new(0.23f, 0.205f, 0.15f), Brass)); t.SetStylebox("pressed", "Button", Box(new(0.42f, 0.34f, 0.17f), Brass)); t.SetStylebox("disabled", "Button", Box(new(0.10f, 0.095f, 0.08f, 0.8f), new(0.2f, 0.18f, 0.14f))); t.SetStylebox("focus", "Button", new StyleBoxEmpty()); t.SetColor("font_color", "Button", Text); t.SetColor("font_hover_color", "Button", Colors.White); t.SetColor("font_pressed_color", "Button", Colors.White); t.SetColor("font_disabled_color", "Button", new Color(0.42f, 0.40f, 0.35f));
            t.SetStylebox("panel", "TooltipPanel", Box(new(0.05f, 0.048f, 0.04f, 0.97f), Brass)); t.SetColor("font_color", "TooltipLabel", Text); t.SetStylebox("normal", "LineEdit", Box(new(0.05f, 0.05f, 0.045f), Line)); t.SetColor("font_color", "LineEdit", Text); foreach (var n in new[] { "normal", "hover", "pressed", "disabled" }) t.SetStylebox(n, "OptionButton", t.GetStylebox(n, "Button")); t.SetStylebox("focus", "OptionButton", new StyleBoxEmpty()); t.SetColor("font_color", "OptionButton", Text); return theme = t;
        }
    }
    public static Label L(string s, int size = 14, Color? c = null) { var l = new Label { Text = s, MouseFilter = Control.MouseFilterEnum.Ignore }; l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", c ?? Text); return l; }
    public static Button B(string s, Action a, string tip = "") { var b = new Button { Text = s, TooltipText = tip, FocusMode = Control.FocusModeEnum.None }; b.Pressed += a; return b; }

    /// <summary>taktisches Zeichen</summary>
    public static void Symbol(CanvasItem c, UnitDef d, Rect2 r, Color col, float w = 1.6f)
    {
        c.DrawRect(r, col, false, w); var m = r.GetCenter(); float x = r.Size.X / 2, y = r.Size.Y / 2; void Ln(float a, float b, float e, float f) => c.DrawLine(m + new Vector2(a * x, b * y), m + new Vector2(e * x, f * y), col, w, true);
        switch (d.Category) { case "luft": Ln(-0.75f, 0, 0.7f, 0); Ln(0.1f, -0.85f, 0.1f, 0.85f); Ln(-0.65f, -0.35f, -0.65f, 0.35f); break; case "inf": Ln(-1, -1, 1, 1); Ln(-1, 1, 1, -1); break; case "log": Ln(-1, 1, 0, -1); break; case "trans" or "zug": Ln(-1, 0.45f, 1, 0.45f); c.DrawCircle(m + new Vector2(-x * 0.5f, y * 0.7f), y * 0.16f, col); c.DrawCircle(m + new Vector2(x * 0.5f, y * 0.7f), y * 0.16f, col); break; case "fuehr": Ln(-0.4f, 0.7f, -0.4f, -0.7f); Ln(-0.4f, -0.7f, 0.5f, -0.4f); Ln(0.5f, -0.4f, -0.4f, -0.05f); break; case "at": Ln(-1, 1, 0, -1); Ln(0, -1, 1, 1); break; case "recon": Ln(-1, 1, 1, -1); break; case "tank": { var p = new Vector2[25]; for (int i = 0; i < 25; i++) { float a = Mathf.Tau * i / 24; p[i] = m + new Vector2(MathF.Cos(a) * x * 0.62f, MathF.Sin(a) * y * 0.52f); } c.DrawPolyline(p, col, w, true); break; } case "art": c.DrawCircle(m, y * 0.34f, col); break; case "sup": Ln(0, 0.6f, 0, -0.7f); Ln(-0.25f, -0.25f, 0, -0.7f); Ln(0.25f, -0.25f, 0, -0.7f); if (d.Weapons.Any(q => q.Indirect)) c.DrawArc(m + new Vector2(0, y * 0.6f), y * 0.2f, 0, 6.28f, 12, col, w); break; }
    }
}

/// <summary>Bilder der Einheiten für Karten und Kaufliste, einmal aus den 3D-Modellen fotografiert</summary>
public partial class Portraits : Node
{
    public static readonly Dictionary<string, Texture2D> Tex = new(); public static readonly Vector2I Size = new(480, 320);
    public override async void _Ready()
    {
        Game.Data_(); if (Tex.Count > 0) return; var vp = new SubViewport { Size = Size, OwnWorld3D = true, TransparentBg = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa3D = Viewport.Msaa.Msaa8X }; AddChild(vp); vp.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-42, 60, 0), LightEnergy = 2.1f, LightColor = new Color(1, 0.94f, 0.84f) }); vp.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0, 0, 0, 0), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.7f, 0.75f, 0.8f), AmbientLightEnergy = 0.9f, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.5f } }); var cam = new Camera3D { Fov = 26 }; vp.AddChild(cam); var man = ManRig.Shared; var horse = new HorseRig();
        foreach (var lm in Luftmuster.Alle)
        {
            var n = new LuftModell(lm, lm.Von, lm.Land == Country.IT); vp.AddChild(n); n.Laufen(false); cam.LookAtFromPosition(new Vector3(0.66f, 0.34f, 0.70f).Normalized() * n.Halb * 3.5f, new Vector3(-0.6f, 0.1f, 0)); for (int i = 0; i < 2; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var im = vp.GetTexture().GetImage(); im.GenerateMipmaps(); Tex[lm.Id] = ImageTexture.CreateFromImage(im); n.QueueFree();
        }
        foreach (var d in Sim.Data.All)
        {
            if (d.Look.Kind is "mg" or "mortar" or "atgun" or "fieldgun" or "howitzer") while (!GunModel.Bereit(d.Id, d.Model)) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var n = new Node3D(); vp.AddChild(n); bool de = d.Nation == Nation.DE; string k = d.Look.Kind, kit = UnitsView.KitOf(d, d.From), rifle = UnitsView.RifleOf(kit); float size = 2.2f, h = 0.9f;
            void Fig(string clip, string wpn, Vector3 p, float yaw, bool two = false, Rig? rig = null, Mesh? mesh = null, string? anzug = null) { rig ??= man; string kt = anzug != null ? anzug : two && Outfit.Two(kit) ? kit + "#1" : kit; var c = rig.Clips[clip]; foreach (var me in mesh != null ? new[] { mesh } : wpn == "" ? new[] { man.Figure(kt, 0) } : new[] { man.Figure(kt, 0), man.Carry(kt, wpn, false) }) { var b = new Batch(me, false, true, false, 1); n.AddChild(b); b.Add(new Transform3D(new Basis(Vector3.Up, yaw), p), default, c.Start + c.Count / 3, c.Start + c.Count / 3, 0, 0.5f); b.Push(); } }
            if (d.Armored || k == "truck") { int jahr = Tarnung.Jahr; Tarnung.Jahr = d.From; var v = new VehicleModel(k == "truck" ? d.Id : d.Model); Tarnung.Jahr = jahr; n.AddChild(v); size = v.Plan.Half * 1.75f; h = 1.0f; var bed = UnitsView.Ruhebild(d, v.Plan); foreach (var b in bed) Fig(b.clip, "", b.p, b.yaw, anzug: b.kit); if (bed.Count > 0) { h = 1.25f; size *= 1.08f; } if (v.Plan.Seats.Count > 0 && !v.Plan.Cab && d.Category == "trans") Fig(d.Id == "de_sdkfz2" ? "steer" : "seat", "", v.Plan.Seats[0].p, 0); }
            else if (k == "moto") { n.AddChild(new VehicleModel(d.Model)); Fig("steer", rifle, new Vector3(-0.2f, 0.93f, -0.3f), 0); Fig("seat", rifle, new Vector3(-0.35f, 0.55f, 0.81f), 0); size = 2.3f; h = 0.8f; }
            else if (k == "horse") { Fig("walk", "", Vector3.Zero, 0, false, horse, horse.Horse(true, false)); Fig("ride", rifle, new Vector3(-0.1f, 1.56f, 0), 0); size = 3.4f; h = 1.3f; }
            else if (k is "mg" or "mortar" or "atgun" or "fieldgun" or "howitzer") { var g = new GunModel(d.Id, d.Model); n.AddChild(g); g.Set(0, k == "mortar" ? 1.05f : 0.08f, 0, 1, 0); if (k == "mg") { Fig("proneaim", "", new Vector3(-0.78f, 0, 0), 0); size = 2.3f; h = 0.3f; } else if (k == "mortar") { Fig("lay", "", new Vector3(-0.35f, 0, -0.75f), -0.7f); size = d.Weapons[0].Range < 700 ? 1.8f : 2.1f; h = 0.6f; } else { Fig("lay", "", new Vector3(-0.95f, 0, -0.62f), 0); size = d.Tons > 4 ? 6.2f : k == "atgun" ? d.Tons > 1.5 ? 5.0f : 3.2f : d.Tons < 0.6 ? 3.4f : 4.6f; h = d.Tons > 4 ? 1.2f : 0.8f; } }
            else if (k == "atrifle") { Fig("proneaim", UnitsView.MeshOf(d.Weapons[0], rifle), Vector3.Zero, 0); size = 2.4f; h = 0.3f; }
            else
            {
                // zwei Mann: vorn die kennzeichnende Waffe
                bool eng = d.Fn == "UCE---", log = d.Category == "log"; var w0 = d.Weapons.FirstOrDefault(q => q.Mrad > 0) ?? d.Weapons[0]; var w1 = d.Weapons.Where(q => q != w0 && !q.Squad).OrderByDescending(q => q.Name.Contains("Flammen") ? 9 : q.Range).FirstOrDefault(); string m0 = log ? "+W" : UnitsView.MeshOf(w0, rifle), m1 = w1 == null || log ? m0 : UnitsView.MeshOf(w1, rifle);
                if (d.Strength <= 2 && !log) { Fig("kneelaim", m0, new Vector3(0, 0, 0.35f), 0); Fig("kneel", "", new Vector3(-0.35f, 0, -0.45f), 0.2f); h = 0.62f; size = 1.9f; } else { Fig(eng ? "kneel" : d.Command ? "ease" : "stand", m0, new Vector3(0.12f, 0, 0.42f), 0.1f); if (!log) Fig("aim", m1, new Vector3(-0.35f, 0, -0.42f), 0.12f, true); size = 2.35f; h = 0.93f; }
            }
            float dist = size / MathF.Tan(Mathf.DegToRad(13)) / 1.9f; cam.LookAtFromPosition(new Vector3(0.62f, 0.33f, 0.72f).Normalized() * dist + new Vector3(0, h, 0), new Vector3(0, h, 0)); for (int i = 0; i < 2; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var im = vp.GetTexture().GetImage(); im.GenerateMipmaps(); Tex[d.Id] = ImageTexture.CreateFromImage(im); n.QueueFree();
        }
        vp.QueueFree();
    }
}
