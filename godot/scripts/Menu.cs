using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NationenUndKrieg.Sim;
using static NationenUndKrieg.Style;

namespace NationenUndKrieg;

/// <summary>Hauptmenü mit Kartenwahl, Nation, Zuschauermodus und KI-Testserie</summary>
public partial class Menu : CanvasLayer
{
    readonly Action<GameConfig> onStart; readonly GameConfig c; readonly LineEdit code = new() { CustomMinimumSize = new Vector2(150, 0) }; readonly Dictionary<string, Button> chips = new(); readonly Label series = L("", 13); Button run = null!; Thread? th; volatile bool stop; volatile string result = "";
    public Menu(Action<GameConfig> start, GameConfig? last) { onStart = start; c = last ?? new GameConfig { Seed = 1000 + GD.Randi() % 9000 }; c.Player ??= Nation.DE; }
    public override void _Ready()
    {
        var root = new Control { Theme = Style.Theme }; root.SetAnchorsPreset(Control.LayoutPreset.FullRect); AddChild(root); var bg = new Backdrop(); bg.SetAnchorsPreset(Control.LayoutPreset.FullRect); root.AddChild(bg); var cc = new CenterContainer(); cc.SetAnchorsPreset(Control.LayoutPreset.FullRect); root.AddChild(cc); var p = new PanelContainer { CustomMinimumSize = new Vector2(760, 0) }; cc.AddChild(p); var mg = new MarginContainer(); foreach (var s in new[] { "left", "right", "top", "bottom" }) mg.AddThemeConstantOverride("margin_" + s, 20); p.AddChild(mg); var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 10); mg.AddChild(v);
        v.AddChild(L("NATIONEN UND KRIEG", 38, Brass)); v.AddChild(L("Echtzeitstrategie 1914–1945  ·  Polen, September 1939", 15, Muted)); v.AddChild(new HSeparator()); v.AddChild(L("Nation", 15, Brass)); var h = new HBoxContainer(); h.AddThemeConstantOverride("separation", 10); v.AddChild(h); foreach (var (n, t, d) in new[] { (Nation.DE, "Deutsches Reich", "Stärkere Panzer und Artillerie, weniger Männer"), (Nation.PL, "Polen", "Mehr Männer und Versorgung, starke Panzerabwehr") }) { var b = Chip("n" + n, t + "\n" + d, () => c.Player = n); b.CustomMinimumSize = new Vector2(350, 58); h.AddChild(b); }
        v.AddChild(L("Karte", 15, Brass)); var g = new GridContainer { Columns = 2 }; g.AddThemeConstantOverride("h_separation", 18); v.AddChild(g); void Row(string t, params Control[] cs) { var l = L(t, 14, Muted); l.CustomMinimumSize = new Vector2(80, 0); g.AddChild(l); var r = new HBoxContainer(); foreach (var q in cs) r.AddChild(q); g.AddChild(r); }
        Row("Grösse", new[] { 900, 1200, 1500 }.Select(s => (Control)Chip("s" + s, (s / 1000.0).ToString("0.0").Replace('.', ',') + " km", () => c.Map.Size = s)).ToArray()); Row("Orte", Chip("t3", "3", () => c.Map.Towns = 3), Chip("t5", "5", () => c.Map.Towns = 5)); Row("Fluss", Chip("r1", "mit Fluss", () => c.Map.River = true), Chip("r0", "ohne Fluss", () => c.Map.River = false)); Row("Kartencode", code, B("Neu würfeln", () => { c.Seed = 1000 + GD.Randi() % 9000; Sync(); })); code.TextSubmitted += _ => Read(); code.FocusExited += Read;
        v.AddChild(Sp(4)); var a = new HBoxContainer(); a.AddThemeConstantOverride("separation", 10); v.AddChild(a); var st = B("Gefecht beginnen", () => Go(c.Player)); st.AddThemeFontSizeOverride("font_size", 20); st.CustomMinimumSize = new Vector2(250, 50); st.AddThemeColorOverride("font_color", Brass); a.AddChild(st); var w = B("KI gegen KI zuschauen", () => Go(null), "Beide Seiten führt die KI: freie Kamera, Regie, Zeitraffer bis 16×"); w.CustomMinimumSize = new Vector2(220, 50); a.AddChild(w); run = B("KI-Testserie", Series, "Zehn Gefechte KI gegen KI ohne Bild auf der gewählten Kartenart, mit Auswertung"); run.CustomMinimumSize = new Vector2(150, 50); a.AddChild(run); v.AddChild(series); var f = new HBoxContainer(); v.AddChild(f); f.AddChild(L("Im Gefecht zeigt F1 die Steuerung.  Fassung 0.30", 12, Muted)); f.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }); f.AddChild(B("Vollbild", () => DisplayServer.WindowSetMode(DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen ? DisplayServer.WindowMode.Maximized : DisplayServer.WindowMode.Fullscreen))); f.AddChild(B("Beenden", () => GetTree().Quit())); Sync();
    }
    static Control Sp(float h) => new() { CustomMinimumSize = new Vector2(0, h) }; Button Chip(string id, string t, Action a) { var b = B(t, () => { a(); Sync(); }); b.ToggleMode = true; chips[id] = b; return b; }
    void Sync() { foreach (var (k, b) in chips) b.SetPressedNoSignal(k == "n" + c.Player || k == "s" + c.Map.Size || k == "t" + c.Map.Towns || k == "r" + (c.Map.River ? 1 : 0)); code.Text = GameMap.MapCode(c.Seed, c.Map); } void Read() { if (GameMap.ParseCode(code.Text) is { } q) { c.Seed = q.seed; c.Map = q.o; } Sync(); }
    void Go(Nation? n) { stop = true; th?.Join(); onStart(new GameConfig { Player = n, Seed = c.Seed, Map = new MapOptions { Size = c.Map.Size, River = c.Map.River, Towns = c.Map.Towns } }); }
    void Series()
    {
        if (th is { IsAlive: true }) { stop = true; return; } stop = false; Game.Data_(); Collide.E = 1.1; long s0 = c.Seed; var o = new MapOptions { Size = c.Map.Size, River = c.Map.River, Towns = c.Map.Towns }; run.Text = "Abbrechen"; result = "Testserie läuft …";
        th = new Thread(() => { int de = 0, pl = 0, dr = 0; double tm = 0; var lines = new List<string>(); for (int i = 0; i < 10 && !stop; i++) { var w = new World(s0 + i, null, o); var ais = World.Both.Select(n => new Ai(w, n)).ToArray(); foreach (var a in ais) a.Deploy(); w.StartBattle(); while (w.Phase == "battle" && !stop) { foreach (var a in ais) a.Tick(0.05); w.Step(0.05); } if (stop) break; if (w.Winner == "DE") de++; else if (w.Winner == "PL") pl++; else dr++; tm += w.Time; lines.Add($"{i + 1}. {(w.Winner == "DE" ? "Deutschland" : w.Winner == "PL" ? "Polen" : "Unentschieden")} nach {w.Time / 60:0} min, Moral {w.S(Nation.DE).Morale:0}:{w.S(Nation.PL).Morale:0}, Verluste {w.S(Nation.DE).Lost:0}:{w.S(Nation.PL).Lost:0}"); result = $"Deutschland {de}, Polen {pl}, unentschieden {dr}; im Schnitt {tm / (i + 1) / 60:0} Minuten\n" + string.Join("\n", lines); } if (stop) result += "\nabgebrochen"; else result += "\nfertig"; }) { IsBackground = true }; th.Start();
    }
    public override void _Process(double d) { if (series.Text != result) series.Text = result; if (th is { IsAlive: false } && run.Text != "KI-Testserie") run.Text = "KI-Testserie"; } public override void _ExitTree() { stop = true; }
}
/// <summary>Hintergrund: Lagekarte mit Höhenlinien und Frontpfeilen</summary>
public partial class Backdrop : Control
{
    public override void _Draw() { DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.13f, 0.125f, 0.10f)); var n = new FastNoiseLite { Seed = 9, Frequency = 0.0022f, FractalOctaves = 3 }; const float S = 14; int W = (int)(Size.X / S) + 2, H = (int)(Size.Y / S) + 2; float V(int i, int j) => n.GetNoise2D(i * S, j * S) * 9; for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) { float a = V(i, j), b = V(i + 1, j), c = V(i + 1, j + 1), d = V(i, j + 1); for (int l = -6; l <= 6; l++) { var p = new List<Vector2>(); void E(float x, float y, Vector2 u, Vector2 v) { if (x < l != y < l) p.Add(u.Lerp(v, (l - x) / (y - x))); } Vector2 A = new(i * S, j * S), B = A + new Vector2(S, 0), C = A + new Vector2(S, S), D = A + new Vector2(0, S); E(a, b, A, B); E(b, c, B, C); E(c, d, C, D); E(d, a, D, A); if (p.Count >= 2) DrawLine(p[0], p[1], new Color(0.45f, 0.38f, 0.24f, l % 3 == 0 ? 0.5f : 0.24f), l % 3 == 0 ? 1.6f : 1, true); } } }
}
