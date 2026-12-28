using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;
using static NationenUndKrieg.Style;

namespace NationenUndKrieg;

/// <summary>Statistikfenster im laufenden Gefecht (Kopfleiste oder Taste O): Verluste, Versorgung und Verlauf beider Seiten</summary>
public partial class Statistik : PanelContainer
{
    readonly Game g; World W => g.W; readonly Tafel tafel; readonly Dictionary<string, Button> tabs = new(); double t;
    /// <summary>Was der Gegner im Feld hat und wofür er ausgibt, bleibt bis zum Schluss verborgen, ausser beim Zuschauen</summary>
    bool Offen => W.Player == null || W.Phase == "ended";
    public Statistik(Game g) { this.g = g; Visible = false; tafel = new Tafel(this) { CustomMinimumSize = new Vector2(760, 556), MouseFilter = MouseFilterEnum.Ignore }; }
    public override void _Ready()
    {
        var bg = (StyleBoxFlat)Style.Theme.GetStylebox("panel", "PanelContainer").Duplicate(); bg.BgColor = new Color(0.075f, 0.072f, 0.062f, 0.97f); bg.SetContentMarginAll(14); AddThemeStyleboxOverride("panel", bg);
        var v = new VBoxContainer(); AddChild(v); var h = new HBoxContainer(); h.AddThemeConstantOverride("separation", 4); v.AddChild(h); h.AddChild(L("Statistik", 20, Brass)); h.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore }); h.AddChild(B("Schliessen", Toggle, "O oder Esc")); v.AddChild(tafel);
        var k = new HBoxContainer(); k.AddThemeConstantOverride("separation", 4); k.Position = new Vector2(0, 0); v.AddChild(k); k.AddChild(L("Verlauf:  ", 13, Muted)); foreach (var (id, n) in new[] { ("verlust", "Verluste"), ("moral", "Moral"), ("verdient", "Verdiente Versorgung"), ("feld", "Truppen im Feld") }) { var b = B(n, () => { tafel.Was = id; g.Snd.Click(); Mark(); }); b.ToggleMode = true; tabs[id] = b; k.AddChild(b); } Mark();
    }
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
            var a = W.S(Nation.DE); var b = W.S(Nation.PL); float X = Size.X, c1 = 420, c2 = 560; bool offen = s.Offen;
            // ---- Tabelle
            Tx(c1, 22, W.Land(Nation.DE), 16, DE, true, 1); Tx(c2 + 40, 22, W.Land(Nation.PL), 16, PL, true, 1); Tx(0, 22, $"Gefechtszeit {(int)(W.Time / 60)}:{(int)(W.Time % 60):00}", 13, Muted);
            float y = 26; void Kopf(string t) { y += 27; Tx(0, y, t, 13, Brass, true); DrawLine(new Vector2(0, y + 6), new Vector2(600, y + 6), new Color(Line, 0.6f), 1); y += 4; }
            void Row(string n, string p, string q, bool fett = false) { y += 21; Tx(0, y, n, 14, fett ? Text : Muted, fett, 0, 330); Tx(c1, y, p, 15, Text, fett, 1); Tx(c2 + 40, y, q, 15, Text, fett, 1); }
            Kopf("VERLUSTE"); Row("Infanterie und Bedienungen (Mann)", N(a.LostMen), N(b.LostMen)); Row("Fahrzeuge", N(a.LostVeh), N(b.LostVeh)); Row("Geschütze", N(a.LostGuns), N(b.LostGuns)); Row("Wert der Verluste", N(a.Lost), N(b.Lost), true);
            Kopf("VERSORGUNG"); Row("Startguthaben", N(a.Spent + a.Points - a.Earned), N(b.Spent + b.Points - b.Earned)); Row("Im Gefecht verdient", N(a.Earned), N(b.Earned)); Row("Eingesetzt", N(a.Spent), N(b.Spent)); Row("Übrig", N(a.Points), offen ? N(b.Points) : "–"); Row("Ausgeschalteter Wert je 100 eingesetzt", a.Spent > 0 ? N(b.Lost / a.Spent * 100) : "–", b.Spent > 0 ? N(a.Lost / b.Spent * 100) : "–");
            // ---- wofür ausgegeben
            float gx = 632, gy = 22; var seiten = offen ? new[] { a, b } : new[] { W.S(W.Player!.Value) }; var fs = offen ? new[] { DE, PL } : new[] { W.Player == Nation.DE ? DE : PL }; var keys = Cats.Concat(new[] { "bau", "ersatz" }).Where(k => seiten.Any(q => q.SpentOn.GetValueOrDefault(k) > 0.5)).ToArray(); double mx = Math.Max(1, seiten.Max(q => q.SpentOn.Values.DefaultIfEmpty(0).Max()));
            Tx(gx, gy, "EINGESETZT FÜR", 13, Brass, true); float sch = Math.Min(29, 268f / Math.Max(1, keys.Length)); if (keys.Length == 0) Tx(gx, gy + 24, "noch nichts", 13, Muted);
            for (int i = 0; i < keys.Length; i++) { float yy = gy + 16 + i * sch; string n = keys[i] == "bau" ? "Stellungen, Bauten" : keys[i] == "ersatz" ? "Ersatz" : keys[i] == "fuehr" ? "Führung" : keys[i] == "trans" ? "Transport" : CatName[keys[i]]; Tx(gx, yy + 11, n, 12, Muted); if (!offen) Tx(X, yy + 11, N(seiten[0].SpentOn.GetValueOrDefault(keys[i])), 12, Text, false, 1, 60); for (int j = 0; j < seiten.Length; j++) { double v = seiten[j].SpentOn.GetValueOrDefault(keys[i]); if (v > 0) DrawRect(new Rect2(gx, yy + 15 + j * 4, (float)(v / mx) * (X - gx), 3), fs[j]); } }
            // ---- Verlauf
            float x0 = 46, x1 = X - 96, y0 = 346, y1 = Size.Y - 26; bool zwei = offen || Was != "feld"; var pts = W.Stats; Func<StatPoint, int, double> f = Was switch { "moral" => (p, i) => p.Morale[i], "verdient" => (p, i) => p.Earned[i], "feld" => (p, i) => p.Field[i], _ => (p, i) => p.Lost[i] };
            string einheit = Was switch { "moral" => "Moral", "verdient" => "Verdiente Versorgung", "feld" => "Wert der Truppen im Feld", _ => "Wert der eigenen Verluste" }; Tx(0, y0 - 14, einheit.ToUpper(), 13, Brass, true, 0, 400); if (!zwei) Tx(x1 + 96, y0 - 14, "Gegner erst nach dem Gefecht", 12, Muted, false, 1, 300);
            int[] wer = zwei ? new[] { 0, 1 } : new[] { (int)W.Player!.Value }; double T = Math.Max(60, pts.Count > 0 ? pts[^1].T : 60), hi = Was == "moral" ? 100 : Math.Max(100, pts.Count > 0 ? pts.Max(p => wer.Max(i => f(p, i))) : 100); double st = Math.Pow(10, Math.Floor(Math.Log10(hi / 2))); while (hi / st > 4.5) st *= hi / st > 9 ? 5 : 2; hi = Math.Ceiling(hi / st - 1e-9) * st; float PX(double t) => x0 + (float)(t / T) * (x1 - x0); float PY(double v) => y1 - (float)(v / hi) * (y1 - y0);
            for (double v = 0; v <= hi + 1e-6; v += st) { DrawLine(new Vector2(x0, PY(v)), new Vector2(x1, PY(v)), new Color(Line, v == 0 ? 0.8f : 0.28f), 1); Tx(x0 - 8, PY(v) + 4, N(v), 11, Muted, false, 1, 60); } double ms = T <= 300 ? 60 : T <= 900 ? 180 : T <= 2400 ? 300 : 600; for (double q = 0; q <= T; q += ms) DrawString(Style.Font, new Vector2(PX(q) - 20, y1 + 18), $"{q / 60:0} min", HorizontalAlignment.Center, 40, 11, Muted);
            if (pts.Count < 2) { Tx(x0 + 14, (y0 + y1) / 2, "Der Verlauf erscheint, sobald das Gefecht läuft.", 13, Muted, false, 0, 500); return; }
            var ende = wer.Select(i => PY(f(pts[^1], i))).ToArray(); if (ende.Length == 2 && Math.Abs(ende[0] - ende[1]) < 15) { float m = (ende[0] + ende[1]) / 2; bool oben = ende[0] <= ende[1]; ende[0] = m + (oben ? -8 : 8); ende[1] = m + (oben ? 8 : -8); }
            int step = Math.Max(1, pts.Count / 260); for (int k = 0; k < wer.Length; k++) { int i = wer[k]; var l = new List<Vector2>(); for (int q = 0; q < pts.Count; q += step) l.Add(new Vector2(PX(pts[q].T), PY(f(pts[q], i)))); l.Add(new Vector2(PX(pts[^1].T), PY(f(pts[^1], i)))); var col = i == 0 ? DE : PL; DrawPolyline(l.ToArray(), col, 2, true); DrawCircle(l[^1], 3.5f, col); Tx(x1 + 10, ende[k] + 4, N(f(pts[^1], i)), 13, col, true, 0, 80); }
        }
    }
}
