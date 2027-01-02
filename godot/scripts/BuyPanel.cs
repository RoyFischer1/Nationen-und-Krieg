using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;
using static NationenUndKrieg.Style;

namespace NationenUndKrieg;

/// <summary>
/// Kaufmenü: oben Reiter je Gattung, darunter die Familien (Panzer III, Granatwerfer …) zum Aufklappen, darin die Ausführungen.
/// Das ganze Fenster lässt sich zu einer schmalen Lasche einklappen.
/// </summary>
public partial class BuyPanel : Control
{
    readonly Hud hud; readonly Game g; readonly Nation me; World W => g.W; readonly PanelContainer box = new(); readonly Button tab; readonly VBoxContainer list = new(), all = new(); readonly HBoxContainer tabs = new(); readonly Label head = L("", 15, Brass), queue = L("", 13, Muted); readonly ScrollContainer sc = new(); public readonly OptionButton Prod = new(); readonly Button start, start2;
    readonly List<(UnitDef d, Button b, BuyRow r)> rows = new(); readonly Dictionary<string, TabIcon> icons = new(); readonly HashSet<string> open = new(); static string cat = "inf"; static bool folded; string prodKey = "";
    public bool Folded { get => folded; set { folded = value; Layout(); } }

    public BuyPanel(Hud h, Game game, Nation n)
    {
        hud = h; g = game; me = n; MouseFilter = MouseFilterEnum.Ignore; AddChild(box); box.SetAnchorsPreset(LayoutPreset.FullRect); all.AddThemeConstantOverride("separation", 6); box.AddChild(all);
        start = B("Gefecht beginnen", () => { W.StartBattle(); g.Snd.Click(); }); start.AddThemeFontSizeOverride("font_size", 19); start.AddThemeFontOverride("font", Bold); start.AddThemeColorOverride("font_color", Brass); start.CustomMinimumSize = new Vector2(0, 42); all.AddChild(start);
        var top = new HBoxContainer(); all.AddChild(top); var t = L("Verstärkung", 18); t.AddThemeFontOverride("font", Bold); t.SizeFlagsHorizontal = SizeFlags.ExpandFill; top.AddChild(t); var hide = B("»", () => Folded = true, "Einklappen (Tab)"); hide.CustomMinimumSize = new Vector2(34, 28); top.AddChild(hide);
        tabs.AddThemeConstantOverride("separation", 2); all.AddChild(tabs); foreach (var c in Cats) { if (!Defs(c).Any()) continue; var ic = new TabIcon(c, Defs(c).First(), () => { cat = c; g.Snd.Click(); sc.ScrollVertical = 0; Fill(); }) { SizeFlagsHorizontal = SizeFlags.ExpandFill }; icons[c] = ic; tabs.AddChild(ic); } if (!icons.ContainsKey(cat)) cat = "inf";
        var ph = new HBoxContainer(); all.AddChild(ph); head.SizeFlagsHorizontal = SizeFlags.ExpandFill; ph.AddChild(head); Prod.FocusMode = FocusModeEnum.None; Prod.ClipText = true; Prod.CustomMinimumSize = new Vector2(176, 0); Prod.TooltipText = "Ausbildungsort"; Prod.AddThemeFontSizeOverride("font_size", 13); ph.AddChild(Prod); queue.AutowrapMode = TextServer.AutowrapMode.WordSmart; all.AddChild(queue);
        sc.SizeFlagsVertical = SizeFlags.ExpandFill; sc.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled; all.AddChild(sc); list.SizeFlagsHorizontal = SizeFlags.ExpandFill; list.AddThemeConstantOverride("separation", 4); sc.AddChild(list);
        tab = B("", () => Folded = false, "Verstärkung aufklappen (Tab)"); tab.AddChild(new FoldTab { MouseFilter = MouseFilterEnum.Ignore }); ((Control)tab.GetChild(0)).SetAnchorsPreset(LayoutPreset.FullRect); AddChild(tab); tab.AnchorLeft = 1; tab.AnchorRight = 1; tab.OffsetLeft = -38; tab.OffsetRight = 0; tab.OffsetTop = 0; tab.OffsetBottom = 176; start2 = B("Gefecht beginnen", () => { W.StartBattle(); g.Snd.Click(); }); start2.AddThemeFontSizeOverride("font_size", 17); start2.AddThemeColorOverride("font_color", Brass); AddChild(start2); start2.AnchorLeft = start2.AnchorRight = 1; start2.OffsetLeft = -222; start2.OffsetRight = -44; start2.OffsetBottom = 40; Fill(); Layout();
    }
    IEnumerable<UnitDef> Defs(string c) => c == "luft" ? W.LuftFuer(me).Select(m => m.Def) : W.DefsFor(me).Where(d => d.Category == c);
    public static void Test(string c) => cat = c; public void ReFill() => Fill();
    void Layout() { box.Visible = !folded; tab.Visible = folded; start2.Visible = folded && W.Phase == "setup"; }
    static string Range(IEnumerable<UnitDef> l) { double a = l.Min(d => d.Cost), b = l.Max(d => d.Cost); return a == b ? $"{a:0}" : $"{a:0}–{b:0}"; }
    void Fill()
    {
        foreach (var c in list.GetChildren()) c.QueueFree(); rows.Clear(); foreach (var (k, ic) in icons) ic.On = k == cat; head.Text = CatName[cat]; var ds = Defs(cat).ToList(); var groups = ds.GroupBy(d => d.Family == "" ? "#" + d.Id : d.Family).ToList();
        // Familien zuerst in der Reihenfolge ihres billigsten Vertreters, einzelne Typen als eigene Zeile
        foreach (var gr in groups.OrderBy(q => q.Key.StartsWith("#") ? 1 : 0).ThenBy(q => q.Min(d => d.Cost)))
        {
            var l = gr.OrderBy(d => d.Cost).ToList(); if (l.Count == 1) { Row(l[0], false); continue; } bool op = open.Contains(gr.Key) || groups.Count <= 2 || !open.Contains("-" + gr.Key) && l.Count <= 5 && groups.Count(q => q.Count() > 1) <= 2; string key = gr.Key;
            var f = B("", () => { g.Snd.Click(); if (op) { open.Remove(key); open.Add("-" + key); } else { open.Add(key); open.Remove("-" + key); } Fill(); }); f.CustomMinimumSize = new Vector2(0, 46); f.AddChild(new FamilyRow(gr.Key, l, op, Range(l)) { MouseFilter = MouseFilterEnum.Ignore }); ((Control)f.GetChild(0)).SetAnchorsPreset(LayoutPreset.FullRect); list.AddChild(f); if (op) foreach (var d in l) Row(d, true);
        }
        Refresh();
    }
    void Row(UnitDef d, bool inner)
    {
        var b = B("", () => hud.Buy(me, d)); b.CustomMinimumSize = new Vector2(0, 66); var r = new BuyRow(d) { Ort = W.Map.Opt.Ort, MouseFilter = MouseFilterEnum.Ignore }; b.AddChild(r); r.SetAnchorsPreset(LayoutPreset.FullRect); rows.Add((d, b, r)); if (!inner) { list.AddChild(b); return; } var m = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore }; m.AddThemeConstantOverride("margin_left", 14); m.AddChild(b); list.AddChild(m);
    }
    public void Refresh()
    {
        start.Visible = W.Phase == "setup"; start2.Visible = folded && start.Visible; Prod.Visible = W.Phase == "battle" && cat != "luft"; foreach (var (d, b, r) in rows) { var lm = d.Category == "luft" ? Luftmuster.Von_(d.Id) : null; var why = lm != null ? W.LuftNein(me, lm) : W.CannotBuy(me, d); b.Disabled = why != null; b.TooltipText = Hud.Tip(d) + (why != null ? "\n\n" + why : ""); r.Modulate = why != null ? new Color(1, 1, 1, 0.45f) : Colors.White; int have = lm != null ? W.FliegerVon(me).Count(f => f.M == lm) : W.Units.Count(u => u.Side == me && u.Def == d), que = W.Queues.Where(q => q.Key == "hq-" + me || W.Buildings.Any(x => x.Id.ToString() == q.Key && x.Side == me)).Sum(q => q.Value.Count(j => j.DefId == d.Id)); if (r.Have != have || r.Queue != que) { r.Have = have; r.Queue = que; r.QueueRedraw(); } }
        string key = string.Join(",", W.Buildings.Where(b => b.Side == me && b.Built >= 1 && b.Kind != "medic").Select(b => b.Id)); if (key != prodKey || Prod.ItemCount == 0) { prodKey = key; Prod.Clear(); Prod.AddItem("nächster Ausbildungsort"); Prod.SetItemMetadata(0, ""); Prod.AddItem("Hauptquartier"); Prod.SetItemMetadata(1, "hq-" + me); foreach (var b in W.Buildings.Where(b => b.Side == me && b.Built >= 1 && b.Kind != "medic")) { Prod.AddItem($"{World.Buildable[b.Kind].Name} bei {W.Map.Zones.MinBy(z => M.Hyp(z.X - b.X, z.Y - b.Y))!.Name}"); Prod.SetItemMetadata(Prod.ItemCount - 1, b.Id.ToString()); } }
        queue.Text = string.Join("\n", W.Queues.Where(q => q.Value.Count > 0 && (q.Key == "hq-" + me || W.Buildings.Any(b => b.Id.ToString() == q.Key && b.Side == me))).Select(q => $"In Ausbildung: {Sim.Data.ById(q.Value[0].DefId).Short} {Math.Ceiling(q.Value[0].Left)} s{(q.Value.Count > 1 ? $" (+{q.Value.Count - 1})" : "")}")); queue.Visible = queue.Text != "";
    }
}

/// <summary>Reiter einer Gattung mit taktischem Zeichen</summary>
public partial class TabIcon : Control
{
    readonly UnitDef d; readonly Action act; readonly string cat; bool on, hov; public bool On { set { on = value; QueueRedraw(); } }
    static readonly Dictionary<string, string> Kurz = new() { ["inf"] = "Inf", ["sup"] = "Unterst.", ["at"] = "Pz-Abw.", ["recon"] = "Aufkl.", ["tank"] = "Panzer", ["art"] = "Artill.", ["fuehr"] = "Führung", ["trans"] = "Transp.", ["luft"] = "Luft" };
    public TabIcon(string c, UnitDef def, Action a) { cat = c; d = def; act = a; CustomMinimumSize = new Vector2(36, 46); TooltipText = CatName[c]; MouseEntered += () => { hov = true; QueueRedraw(); }; MouseExited += () => { hov = false; QueueRedraw(); }; }
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { act(); AcceptEvent(); } }
    public override void _Draw() { var r = new Rect2(Vector2.Zero, Size); DrawRect(r, on ? new Color(0.36f, 0.29f, 0.14f) : hov ? new Color(0.20f, 0.185f, 0.14f) : new Color(0.12f, 0.115f, 0.095f)); if (on) DrawRect(new Rect2(0, Size.Y - 3, Size.X, 3), Brass); Symbol(this, d, new Rect2(MathF.Round(Size.X / 2 - 14), 7, 28, 18), on ? Colors.White : hov ? Style.Text : Muted, 1.5f); DrawString(Cond, new Vector2(0, 39), Kurz[cat], HorizontalAlignment.Center, Size.X, 12, on ? Colors.White : Muted); }
}

/// <summary>Kopf einer Familie: Bild, Name, Zahl der Ausführungen, Preisspanne, Pfeil</summary>
public partial class FamilyRow : Control
{
    readonly string name, price; readonly List<UnitDef> l; readonly bool open; public FamilyRow(string n, List<UnitDef> ds, bool op, string p) { name = n; l = ds; open = op; price = p; }
    public override void _Draw()
    {
        float y = Size.Y / 2; var c = Brass; var p = open ? new[] { new Vector2(12, y - 3), new Vector2(22, y - 3), new Vector2(17, y + 4) } : new[] { new Vector2(14, y - 5), new Vector2(21, y), new Vector2(14, y + 5) }; DrawColoredPolygon(p, c); var d = l[^1]; if (Portraits.Tex.TryGetValue(d.Id, out var t)) DrawTextureRect(t, new Rect2(28, 2, 63, 42), false); else GetTree().CreateTimer(0.5).Timeout += QueueRedraw;
        Fit(this, new Vector2(98, 20), name, Size.X - 180, 15, Style.Text); DrawString(Style.Font, new Vector2(98, 37), $"{l.Count} Ausführungen", HorizontalAlignment.Left, -1, 12, Muted); DrawString(Cond, new Vector2(Size.X - 84, 29), price, HorizontalAlignment.Right, 74, 16, Brass);
    }
}

/// <summary>Zeile der Kaufliste: Bild, Name, Kennwerte, Preis</summary>
public partial class BuyRow : Control
{
    readonly UnitDef d; public int Have, Queue; public Schauplatz Ort; public BuyRow(UnitDef def) { d = def; }
    static string Facts(UnitDef d)
    {
        if (Luftmuster.Von_(d.Id) is { } m) return m.Bomber ? $"Teppich {m.Lang:0} m  ·  alle {m.Pause / 60:0.#} Min.".Replace(".", ",").Replace("Min,", "Min.") : m.Jaeger ? $"{m.V * 3.6:0} km/h  ·  fängt Flugzeuge ab" : $"{m.V * 3.6:0} km/h  ·  alle {m.Pause / 60:0.#} Min. ein Einsatz".Replace(".", ",").Replace("Min,", "Min.");
        if (d.Category == "trans") return string.Join("  ·  ", new[] { d.Seats > 0 ? $"{d.Seats} Plätze" : "", d.Hitch > 0 ? $"zieht {d.Hitch:0.#} t".Replace(".", ",") : "", d.Armored && d.ArmorFront > 2 ? $"{d.ArmorFront:0} mm" : "" }.Where(s => s != "")); var w = d.Weapons.Where(q => q.Range > 30).DefaultIfEmpty(d.Weapons[0]).OrderByDescending(q => q.Ap >= 20 ? 1000 + q.Ap : q.Squad ? 0 : q.Range).First();
        return d.Armored ? $"Panzer {d.ArmorFront:0}/{d.ArmorSide:0} mm  ·  " + (w.Ap >= 15 ? $"durchschlägt {w.Ap:0} mm" : "nur MG") : w.Indirect ? $"Reichweite {w.Range:0} m  ·  Splitter {w.Aoe:0} m" : w.Ap >= 20 && d.Category != "inf" ? $"durchschlägt {w.Ap:0} mm  ·  {w.Range:0} m" : d.Charges > 0 ? $"{d.Charges} geballte Ladung{(d.Charges > 1 ? "en" : "")}  ·  {w.Range:0} m" : $"Reichweite {w.Range:0} m";
    }
    static string Arms(UnitDef d, Schauplatz ort) { if (Luftmuster.Von_(d.Id) is { } lm) return lm.Waffen; if (d.Mobility == "towed") return $"{d.Tons:0.0#} t".Replace(".", ",") + "  ·  " + (Zugmittel.Motor(d, ort) ? "Zugkraftwagen" : d.Drive.Team == "horse2" ? "zwei Pferde" : "Gespann") + ((d.Drive.Push ?? 1) >= 0.5 ? ", schiebbar" : ""); if (d.Weapons.Length == 1 && !d.Armored && d.Weapons[0].Range < 1400 && d.Category is "sup" or "at") return d.Setup >= 5 ? $"feuerbereit nach {d.Setup:0} s" : "schnell feuerbereit"; var l = d.Weapons.Where(q => q.Range > 5).Select(q => q.Name.Split(" (")[0]).Distinct().ToList(); return l.Count == 0 ? "unbewaffnet" : string.Join(", ", l); }
    public override void _Draw()
    {
        if (Portraits.Tex.TryGetValue(d.Id, out var t)) DrawTextureRect(t, new Rect2(3, 3, 90, 60), false); else { Symbol(this, d, new Rect2(26, 21, 40, 25), Muted); GetTree().CreateTimer(0.5).Timeout += QueueRedraw; } float x = 98, w = Size.X - x - 54;
        Fit(this, new Vector2(x, 19), d.Name, w, 15, Style.Text); DrawString(Cond, new Vector2(x, 37), Arms(d, Ort), HorizontalAlignment.Left, w, 13, new Color(0.78f, 0.75f, 0.66f)); DrawString(Cond, new Vector2(x, 54), Facts(d), HorizontalAlignment.Left, w, 13, Muted);
        DrawString(Bold, new Vector2(Size.X - 54, 24), d.Cost.ToString("0"), HorizontalAlignment.Right, 46, 20, Brass); DrawString(Cond, new Vector2(Size.X - 64, 43), $"{d.MenCost} Mann", HorizontalAlignment.Right, 56, 13, Muted); if (Have + Queue > 0) DrawString(Cond, new Vector2(Size.X - 74, 58), (Have > 0 ? d.Category == "luft" ? $"{Have} gekauft" : $"{Have} im Feld" : "") + (Queue > 0 ? $" +{Queue}" : ""), HorizontalAlignment.Right, 66, 12, Good);
    }
}
/// <summary>eingeklapptes Kaufmenü: senkrechte Lasche</summary>
public partial class FoldTab : Control
{
    public override void _Draw() { DrawString(Bold, new Vector2(0, 24), "«", HorizontalAlignment.Center, Size.X, 18, Brass); DrawSetTransform(new Vector2(Size.X / 2 + 5, Size.Y - 14), -Mathf.Pi / 2); DrawString(Bold, Vector2.Zero, "Verstärkung", HorizontalAlignment.Left, -1, 16, Style.Text); DrawSetTransform(Vector2.Zero); }
}
