using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;
using static NationenUndKrieg.Style;

namespace NationenUndKrieg;

/// <summary>Statistikfenster im laufenden Gefecht (Kopfleiste oder Taste O): Verluste, Abschüsse, Versorgung und Verlauf beider Seiten; im Spiel 2 gegen 2 für jeden der vier Kommandeure getrennt</summary>
public partial class Statistik : PanelContainer
{
    readonly Game g; World W => g.W; readonly Tafel tafel; readonly Dictionary<string, Button> tabs = new(); double t;
    /// <summary>Was der Gegner im Feld hat und wofür er ausgibt, bleibt bis zum Schluss verborgen, ausser beim Zuschauen</summary>
    bool Offen => W.Player == null || W.Phase == "ended";
    public Statistik(Game g) { this.g = g; Visible = false; tafel = new Tafel(this) { CustomMinimumSize = new Vector2(g.W.Zwei ? 900 : 760, 566), MouseFilter = MouseFilterEnum.Ignore }; }
    public override void _Ready()
    {
        var bg = (StyleBoxFlat)Style.Theme.GetStylebox("panel", "PanelContainer").Duplicate(); bg.BgColor = new Color(0.075f, 0.072f, 0.062f, 0.97f); bg.SetContentMarginAll(14); AddThemeStyleboxOverride("panel", bg);
        var v = new VBoxContainer(); AddChild(v); var h = new HBoxContainer(); h.AddThemeConstantOverride("separation", 4); v.AddChild(h); h.AddChild(L("Statistik", 20, Brass)); h.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore }); h.AddChild(B("Schliessen", Toggle, "O oder Esc")); v.AddChild(tafel);
        var k = new HBoxContainer(); k.AddThemeConstantOverride("separation", 4); k.Position = new Vector2(0, 0); v.AddChild(k); k.AddChild(L("Verlauf:  ", 13, Muted)); foreach (var (id, n) in new[] { ("verlust", "Verluste"), ("moral", "Moral"), ("verdient", "Verdiente Versorgung"), ("feld", "Truppen im Feld") }) { var b = B(n, () => { tafel.Was = id; g.Snd.Click(); Mark(); }); b.ToggleMode = true; tabs[id] = b; k.AddChild(b); } Mark();
    }
    /// <summary>Farbe eines Kommandeurs, im Spiel 2 gegen 2 dieselbe wie auf Karte und Fähnchen</summary>
    public static Color Farbe(World w, Nation n, int k) => w.Zwei ? Overlay.Ton2(n == (w.Player ?? Nation.DE) ? Own : Foe, k, true) : n == Nation.DE ? DE : PL;
    void Mark() { foreach (var (id, b) in tabs) b.SetPressedNoSignal(id == tafel.Was); tafel.QueueRedraw(); }
    public void Zeige(string was) { tafel.Was = was; Mark(); }
    public void Toggle() { Visible = !Visible; if (Visible) { MoveToFront(); tafel.QueueRedraw(); } }
    public void Tick(double dt) { if (!Visible || (t -= dt) > 0) return; t = 0.5; tafel.QueueRedraw(); }

    partial class Tafel : Control
    {
        readonly Statistik s; public string Was = "verlust"; World W => s.W; public Tafel(Statistik s) => this.s = s;
        static string N(double v) => Math.Round(v).ToString("# ##0").Trim();
        void Tx(float x, float y, string t, int size, Color c, bool bold = false, int al = 0, float w = 200) { var f = bold ? Bold : Style.Font; var a = al == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right; DrawString(f, new Vector2(al == 0 ? x : x - w, y), t, a, w, size, c); }
        public override void _Draw()
        {
            bool offen = s.Offen, vier = W.Zwei; float X = Size.X, rand = vier ? 690 : 600;
            // ---- Tabelle: eine Spalte je Kommandeur, die Verbündeten nebeneinander
            var sp = new List<(Nation n, int k, float x)>(); foreach (var n in World.Both) for (int k = 0; k < W.Kommandeure; k++) sp.Add((n, k, vier ? 356 + 108 * sp.Count + ((int)n) * 10 : sp.Count == 0 ? 420 : 600)); Bilanz Q(int i) => W.S(sp[i].n).Von[sp[i].k];
            for (int i = 0; i < sp.Count; i++) Tx(sp[i].x, 20, W.Map.Opt.Army(sp[i].n, sp[i].k).Title(), vier ? 13 : 16, Farbe(W, sp[i].n, sp[i].k), true, 1); Tx(0, 20, $"Gefechtszeit {(int)(W.Time / 60)}:{(int)(W.Time % 60):00}", 13, Muted); if (vier) DrawLine(new Vector2(474, 6), new Vector2(474, 340), new Color(Line, 0.5f), 1);
            float y = 22; void Kopf(string t) { y += 24; Tx(0, y, t, 13, Brass, true); DrawLine(new Vector2(0, y + 5), new Vector2(rand, y + 5), new Color(Line, 0.6f), 1); y += 4; }
            void Row(string n, Func<int, string> w, bool fett = false) { y += 17; Tx(0, y, n, 14, fett ? Text : Muted, fett, 0, 330); for (int i = 0; i < sp.Count; i++) Tx(sp[i].x, y, w(i), 15, Text, fett, 1, 100); }
            Kopf("VERLUSTE"); Row("Männer", i => N(Q(i).LostMen)); Row("Fahrzeuge", i => N(Q(i).LostVeh)); Row("Geschütze", i => N(Q(i).LostGuns)); Row("Flugzeuge", i => N(Q(i).LostLuft)); Row("Wert der Verluste", i => N(Q(i).Lost), true);
            Kopf("AUSGESCHALTET"); Row("Männer", i => N(Q(i).KillMen)); Row("Fahrzeuge", i => N(Q(i).KillVeh)); Row("Geschütze", i => N(Q(i).KillGuns)); Row("Flugzeuge", i => N(Q(i).KillLuft)); Row("Wert der Abschüsse", i => N(Q(i).KillWert), true);
            Kopf("VERSORGUNG"); Row("Im Gefecht verdient", i => N(Q(i).Earned)); Row("Eingesetzt", i => N(Q(i).Spent)); Row("Übrig", i => offen || sp[i].n == W.Player ? N(W.S(sp[i].n).Rest(sp[i].k)) : "–"); Row("Wert der Abschüsse je 100 eingesetzt", i => Q(i).Spent > 0 ? N(Q(i).KillWert / Q(i).Spent * 100) : "–");
            // ---- wofür ausgegeben
            float gx = vier ? 722 : 632, gy = 20; var sicht = Enumerable.Range(0, sp.Count).Where(i => offen || sp[i].n == W.Player).ToArray(); var keys = Cats.Concat(new[] { "bau", "ersatz" }).Where(k => sicht.Any(i => Q(i).SpentOn.GetValueOrDefault(k) > 0.5)).ToArray(); double mx = Math.Max(1, sicht.Max(i => Q(i).SpentOn.Values.DefaultIfEmpty(0).Max()));
            Tx(gx, gy, "EINGESETZT FÜR", 13, Brass, true); float sch = Math.Min(20 + 4 * sicht.Length, 312f / Math.Max(1, keys.Length)); if (keys.Length == 0) Tx(gx, gy + 24, "noch nichts", 13, Muted);
            for (int i = 0; i < keys.Length; i++) { float yy = gy + 12 + i * sch; string n = keys[i] == "bau" ? "Stellungen, Bauten" : keys[i] == "ersatz" ? "Ersatz" : keys[i] == "fuehr" ? "Führung" : keys[i] == "trans" ? "Transport" : CatName[keys[i]]; Tx(gx, yy + 11, n, 12, Muted); if (sicht.Length == 1) Tx(X, yy + 11, N(Q(sicht[0]).SpentOn.GetValueOrDefault(keys[i])), 12, Text, false, 1, 60); for (int j = 0; j < sicht.Length; j++) { double v = Q(sicht[j]).SpentOn.GetValueOrDefault(keys[i]); if (v > 0) DrawRect(new Rect2(gx, yy + 15 + j * 4, (float)(v / mx) * (X - gx), 3), Farbe(W, sp[sicht[j]].n, sp[sicht[j]].k)); } }
            // ---- Verlauf
            float x0 = 46, x1 = X - 96, y0 = 376, y1 = Size.Y - 26; bool zwei = offen || Was != "feld"; var pts = W.Stats; Func<StatPoint, int, double> f = Was switch { "moral" => (p, i) => p.Morale[i], "verdient" => (p, i) => p.Earned[i], "feld" => (p, i) => p.Field[i], _ => (p, i) => p.Lost[i] };
            string einheit = Was switch { "moral" => "Moral", "verdient" => "Verdiente Versorgung", "feld" => "Wert der Truppen im Feld", _ => "Wert der eigenen Verluste" }; Tx(0, y0 - 14, einheit.ToUpper(), 13, Brass, true, 0, 400); if (!zwei) Tx(x1 + 96, y0 - 14, "Gegner erst nach dem Gefecht", 12, Muted, false, 1, 300);
            int[] wer = Enumerable.Range(0, vier && Was != "moral" ? 4 : 2).Where(i => zwei || i % 2 == (int)W.Player!.Value).ToArray(); double T = Math.Max(60, pts.Count > 0 ? pts[^1].T : 60), hi = Was == "moral" ? 100 : Math.Max(100, pts.Count > 0 ? pts.Max(p => wer.Max(i => f(p, i))) : 100); double st = Math.Pow(10, Math.Floor(Math.Log10(hi / 2))); while (hi / st > 4.5) st *= hi / st > 9 ? 5 : 2; hi = Math.Ceiling(hi / st - 1e-9) * st; float PX(double t) => x0 + (float)(t / T) * (x1 - x0); float PY(double v) => y1 - (float)(v / hi) * (y1 - y0);
            for (double v = 0; v <= hi + 1e-6; v += st) { DrawLine(new Vector2(x0, PY(v)), new Vector2(x1, PY(v)), new Color(Line, v == 0 ? 0.8f : 0.28f), 1); Tx(x0 - 8, PY(v) + 4, N(v), 11, Muted, false, 1, 60); } double ms = T <= 300 ? 60 : T <= 900 ? 180 : T <= 2400 ? 300 : 600; for (double q = 0; q <= T; q += ms) DrawString(Style.Font, new Vector2(PX(q) - 20, y1 + 18), $"{q / 60:0} min", HorizontalAlignment.Center, 40, 11, Muted);
            if (pts.Count < 2) { Tx(x0 + 14, (y0 + y1) / 2, "Der Verlauf erscheint, sobald das Gefecht läuft.", 13, Muted, false, 0, 500); return; }
            var ende = wer.Select(i => PY(f(pts[^1], i))).ToArray(); var rang = Enumerable.Range(0, ende.Length).OrderBy(i => ende[i]).ToArray(); for (int i = 1; i < rang.Length; i++) ende[rang[i]] = Math.Max(ende[rang[i]], ende[rang[i - 1]] + 15); float tief = rang.Length > 0 ? Math.Max(0, ende[rang[^1]] - y1 - 2) : 0; for (int i = rang.Length - 1; i >= 0 && tief > 0; i--) { float grenze = y1 + 2 - 15 * (rang.Length - 1 - i); ende[rang[i]] = Math.Min(ende[rang[i]], grenze); }
            int step = Math.Max(1, pts.Count / 260); for (int k = 0; k < wer.Length; k++) { int i = wer[k]; var l = new List<Vector2>(); for (int q = 0; q < pts.Count; q += step) l.Add(new Vector2(PX(pts[q].T), PY(f(pts[q], i)))); l.Add(new Vector2(PX(pts[^1].T), PY(f(pts[^1], i)))); var col = Farbe(W, (Nation)(i % 2), i / 2); DrawPolyline(l.ToArray(), col, 2, true); DrawCircle(l[^1], 3.5f, col); Tx(x1 + 10, ende[k] + 4, N(f(pts[^1], i)), 13, col, true, 0, 80); }
        }
    }
}
