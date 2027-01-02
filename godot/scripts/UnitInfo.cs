using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;
using static NationenUndKrieg.Style;

namespace NationenUndKrieg;

/// <summary>Datenblatt einer Einheit (Taste I): Zustand der gewählten Einheit und alle Kennwerte; mit den Pfeilen durch alle Typen blättern</summary>
public partial class UnitInfo : PanelContainer
{
    readonly Game g; readonly Sheet sheet; readonly Label head = L("", 24, Brass), sub = L("", 14, Muted); int browse = -1; double t;
    public UnitInfo(Game game)
    {
        g = game; Visible = false; sheet = new Sheet(game) { CustomMinimumSize = new Vector2(880, 520), MouseFilter = MouseFilterEnum.Ignore }; var v = new VBoxContainer(); AddChild(v); var h = new HBoxContainer(); h.AddThemeConstantOverride("separation", 8); v.AddChild(h); var hv = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; h.AddChild(hv); hv.AddChild(head); hv.AddChild(sub);
        h.AddChild(B("‹", () => Step(-1), "vorheriger Typ")); h.AddChild(B("›", () => Step(1), "nächster Typ")); h.AddChild(B("Auswahl", () => { browse = -1; Update(); }, "zurück zur gewählten Einheit")); h.AddChild(B("Schliessen  I", Toggle)); v.AddChild(new HSeparator()); v.AddChild(sheet);
    }
    List<UnitDef> All => World.Both.SelectMany(n => Sim.Data.All.Where(d => d.Country == g.W.Army(n))).Where(d => d.Category != "log" || d.Look.Kind == "truck").OrderBy(d => d.Nation).ThenBy(d => { int i = Array.IndexOf(Cats, d.Category); return i < 0 ? 99 : i; }).ThenBy(d => d.From).ToList();
    Unit? Unit { get { if (g.View.Hover >= 0 && g.Sel.Count == 0) return g.W.Get(g.View.Hover) is { } hv && !World.IstWagen(hv) ? hv : null; return g.Selected().FirstOrDefault(u => !World.IstWagen(u)); } }
    void Step(int d) { var l = All; int i = browse >= 0 ? browse : Unit is { } u ? l.FindIndex(x => x.Id == u.Def.Id) : -1; browse = ((i + d) % l.Count + l.Count) % l.Count; Update(); }
    public void Toggle() { if (Visible) { Visible = false; return; } browse = Unit == null ? 0 : -1; Visible = true; Update(); }
    public void Select() { if (Visible) { browse = -1; Update(); } }
    public void Tick(double dt) { if (!Visible || (t -= dt) > 0) return; t = 0.25; Update(); }
    void Update()
    {
        var u = browse < 0 ? Unit : null; if (u == null && browse < 0) browse = 0; var d = u?.Def ?? All[browse]; if (u != null && g.W.Player is Nation me && u.Side != me && !g.View.Visible_(u)) u = null; sheet.D = d; sheet.U = u; head.Text = d.Name; sub.Text = $"{d.Country.Title()}  ·  {(d.Look.Kind == "truck" ? "Nachschub" : CatName.GetValueOrDefault(d.Category, ""))}  ·  Kosten {d.Cost:0} Versorgung, {d.MenCost} Männer{(u != null ? "" : "  ·  Typenblatt")}  ·  {(d.From == d.To ? d.From.ToString() : d.From + " bis " + d.To)}"; sheet.QueueRedraw();
    }

    partial class Sheet : Control
    {
        readonly Game g; public UnitDef? D; public Unit? U; public Sheet(Game game) => g = game; Font F => Style.Font;
        void T(float x, float y, string s, int size = 14, Color? c = null, float w = -1, HorizontalAlignment a = HorizontalAlignment.Left) => DrawString(F, new Vector2(x, y), s, a, w, size, c ?? Text);
        void Bar(float x, float y, float w, double v, Color c, float h = 7) { DrawRect(new Rect2(x, y, w, h), new Color(0, 0, 0, 0.55f)); DrawRect(new Rect2(x, y, w * (float)Math.Clamp(v, 0, 1), h), c); }
        void Head(float x, float y, string s, float w) { T(x, y, s.ToUpper(), 12, Brass); DrawLine(new Vector2(x, y + 5), new Vector2(x + w, y + 5), Line, 1); }
        static Color Heat(double v) => v > 0.6 ? Good : v > 0.35 ? Brass : Bad;
        public override void _Draw()
        {
            if (D is not { } d) return; const float X2 = 330; float y = 0; if (Portraits.Tex.TryGetValue(d.Id, out var tx)) { DrawRect(new Rect2(0, 6, 300, 170), new Color(0.13f, 0.125f, 0.10f)); float s = Math.Min(290f / tx.GetWidth(), 162f / tx.GetHeight()); var sz = new Vector2(tx.GetWidth(), tx.GetHeight()) * s; DrawTextureRect(tx, new Rect2(new Vector2(150, 91) - sz / 2, sz), false); }
            // ---- linke Spalte: Zustand oder Kurzbeschreibung
            y = 200; if (U is { } u)
            {
                Head(0, y, "Zustand", 300); y += 24; void Row(string n, string v, double? b = null, Color? c = null) { T(0, y, n, 13, Muted); T(120, y, v, 13); if (b is double q) Bar(205, y - 8, 95, q, c ?? Heat(q)); y += 20; }
                if (u.Armored) Row("Zustand", $"{u.Ratio * 100:0} %", u.Ratio); else { int ok = u.Men.Count(Men.Able), wo = u.Men.Count(m => m.State is SS.Wounded or SS.Stable); Row("Einsatzfähig", $"{ok} von {d.Strength}", ok / (double)Math.Max(1, d.Strength)); if (wo > 0) Row("Verwundet", wo.ToString()); }
                Row("Unterdrückung", u.State switch { US.Pinned => "niedergehalten", US.Routed => "weicht zurück", _ => u.Supp < 15 ? "ruhig" : "unter Druck" }, u.Supp / 100, u.Supp > 60 ? Bad : u.Supp > 25 ? Brass : Good); Row("Bewegung", u.FollowId > 0 && g.W.Get(u.FollowId) is { } lead ? $"hinter {lead.Def.Short}" : u.Limbered ? $"gezogen, {u.V * 3.6:0} km/h" : u.Pushing ? "wird geschoben" : u.Limbering ? "protzt auf" : u.Moving ? $"{u.V * 3.6:0} km/h" : u.Dig != null ? "gräbt sich ein" : "steht"); Row("Gelände", GameMap.TerrainName[g.W.Map.TerrainAt(u.X, u.Y)] + (g.W.Map.VegAt(u.X, u.Y) > 0.4 && g.W.Map.TerrainAt(u.X, u.Y) == 0 ? ", bewachsen" : ""));
                if (!u.Armored) Row("Deckung", g.W.UnitHouse(u) >= 0 ? "im Haus" : u.CoverRatio > 0 ? $"{u.CoverRatio * 100:0} %" : "keine", u.CoverRatio); if (u.Armored) { Row("Luke", u.CmdrLost ? "Kommandant gefallen" : u.Unbuttoned ? "offen, gute Sicht" : "geschlossen"); if (g.W.Time < u.ImmobUntil) Row("Laufwerk", $"beschädigt, noch {u.ImmobUntil - g.W.Time:0} s"); if (u.Burn > 0) Row("Motor", "brennt"); }
                if (u.Tow is { } tw) Row("Zugmittel", tw.Dead ? "verloren" : (tw.Truck ? "Zugkraftwagen" : $"Gespann, {tw.Pairs * 2} Pferde") + (tw.State == TS.Hooked && u.Limbered ? ", angehängt" : ", bereit")); if (World.Carries(d)) { Row("An Bord", u.Load.Count == 0 ? "niemand" : string.Join(", ", u.Load.Select(q => q.Def.Short))); if (d.Seats > 0) Row("Freie Plätze", $"{World.SeatsLeft(u)} von {d.Seats}"); } if (!u.Armored && g.W.Led(u)) Row("Führung", "Führungswagen nahe"); if (u.Mounts.Count > 0) Row(u.Mounts[0].Bike ? "Kräder" : "Pferde", $"{u.Mounts.Count(m => !m.Dead)} von {u.Mounts.Count}, {(u.Mounted ? "aufgesessen" : "abgesessen")}"); if (u.Smoke > 0) Row("Nebel", $"{u.Smoke} Handgranaten"); if (World.ChargesLeft(u) > 0) Row("Geballte Ladungen", World.ChargesLeft(u).ToString()); Row("Ausgeschaltet", $"{u.KillMen} Mann, {(u.KillVeh == 1 ? "1 Fahrzeug" : u.KillVeh + " Fahrzeuge")}");
                if (!u.Armored && u.Men.Count > 0 && y < 440) { y += 6; Head(0, y, "Mannschaft", 300); y += 20; int i = 0; foreach (var m in u.Men) { if (y > 516) break; string wn = m.Weapon >= 0 ? d.Weapons[m.Weapon].Name : Men.IsCrew(u) ? "Bedienung" : ""; string st = m.State switch { SS.Ok => m.Riding ? "aufgesessen" : m.Prone ? "liegt" : m.Kneel ? "kniet" : m.Moving ? "läuft" : "bereit", SS.Wounded => $"blutet, {m.Bleed:0} s", SS.Stable => "versorgt", SS.Dead => "gefallen", _ => "abtransportiert" }; var c = m.State == SS.Ok ? Good : m.State is SS.Wounded or SS.Stable ? Brass : Bad; float cx = i % 2 * 152; DrawCircle(new Vector2(cx + 4, y - 4), 3.5f, c); T(cx + 13, y, $"{Short(wn)} {st}", 11, m.State == SS.Ok ? Text : Muted, 138); if (i++ % 2 == 1) y += 15; } }
            }
            else { Head(0, y, "Eignung", 300); y += 26; void Fit(string n, double v) { T(0, y, n, 13, Muted); Bar(140, y - 9, 160, v, Heat(v), 9); y += 24; } double soft = d.Weapons.Max(w => w.Indirect ? w.He * w.Aoe / 60 : w.He * w.Rof * w.Acc / 4.2 + w.Aoe * w.He / 40), ap = Math.Max(d.Weapons.Max(w => w.Ap) / 70, d.Charges * 0.11); Fit("gegen Infanterie", soft); Fit("gegen Panzer", ap); Fit("Schutz", d.Armored ? d.ArmorFront / 32 : 0.08); Fit("Beweglichkeit", d.Speed / 9); Fit("Sicht", d.Vision / 560); Fit("Tarnung", 1.35 - d.Stealth); Fit("Reichweite", d.Weapons.Max(w => w.Range) / 900); }
            // ---- rechte Spalte: Bewaffnung
            float x = X2, W = 550; y = 14; Head(x, y, "Bewaffnung", W); y += 20; foreach (var (cx, n) in new[] { (x + 190, "Reichweite"), (x + 278, "Schuss/min"), (x + 360, "Durchschlag"), (x + 452, "Wirkung") }) T(cx, y, n, 11, Muted); y += 18;
            foreach (var w in d.Weapons.Where(w => w.Range > 5)) { T(x, y, w.Name, 13, Text, 186); T(x + 190, y, (w.MinRange > 0 ? $"{w.MinRange:0}–" : "bis ") + $"{w.Range:0} m", 13); T(x + 278, y, Rate(w), 13); T(x + 360, y, w.Ap >= 8 ? $"{w.Ap:0} mm" : "–", 13); T(x + 452, y, w.Indirect ? $"Splitter {w.Aoe:0} m" : w.Heat ? "Effetto Pronto, Hohlladung" : w.Aoe >= 8 ? $"Spreng {w.Aoe:0} m" : w.Ap >= 20 ? "Panzergranate" : w.Name.Contains("Flammen") ? "Flamme" : w.Supp >= 6 ? "hält nieder" : "Einzelschuss", 13); if (U is { } uu) { var ws = uu.Weapons.FirstOrDefault(q => q.W == w); if (ws != null && !double.IsInfinity(ws.Ammo) && ws.Ammo < 1e6) T(x + 452, y + 14, $"Munition {ws.Ammo:0}", 11, ws.Ammo < 6 ? Bad : Muted); } y += 26; }
            // ---- Schutz
            y += 8; Head(x, y, "Schutz", W * 0.47f); Head(x + W * 0.53f, y, "Beweglichkeit und Aufklärung", W * 0.47f); float ya = y + 24, yb = ya, xb = x + W * 0.53f; void L1(string n, string v) { T(x, ya, n, 13, Muted); T(x + 130, ya, v, 13); ya += 20; } void L2(string n, string v) { T(xb, yb, n, 13, Muted); T(xb + 140, yb, v, 13, null, 130); yb += 20; }
            if (d.Armored) { L1("Front", $"{d.ArmorFront:0} mm"); L1("Seite", $"{d.ArmorSide:0} mm"); L1("Heck", $"{d.ArmorSide * 0.85:0} mm"); L1("Oben", $"{d.ArmorTop:0} mm"); L1("Besatzung", $"{d.Crew} Mann"); L1("Waffe", d.Weapons.All(w => w.Range < 5) ? "keine" : d.Look.Kind == "spw" && d.Drive.Turret > 0 ? "offene Drehlafette" : d.Drive.Turret > 0 ? $"Drehturm, {Mathf.RadToDeg((float)d.Drive.Turret):0}°/s" : $"im Bug, {Mathf.RadToDeg((float)World.HullArc):0}° je Seite"); }
            else { L1("Stärke", $"{d.Strength} Mann"); L1("Panzerung", d.Look.Kind is "atgun" or "fieldgun" or "howitzer" ? "Schutzschild vorn" : "keine"); if (d.Gren > 0 && d.Category is "inf" or "recon" or "sup" or "fuehr") L1("Nahkampf", $"{d.Gren} Handgranaten je Mann"); if (d.Charges > 0) L1("Panzer nah", $"{d.Charges} geballte Ladung{(d.Charges > 1 ? "en" : "")}"); if (d.Drive.Arc is double ar && d.Mobility == "towed") L1("Seitenrichtfeld", $"{Mathf.RadToDeg((float)ar):0}° je Seite"); if (d.Setup > 0) L1("Aufbauzeit", $"{d.Setup:0} s"); }
            L2("Höchsttempo", $"{Zugmittel.Tempo(d, Zugmittel.Motor(d, g.W.Map.Opt.Ort)) * 3.6:0} km/h"); L2("Antrieb", d.Mobility switch { "track" => "Gleisketten", "wheel" => "Räder", "horse" => "Pferde", "towed" => Zugmittel.Motor(d, g.W.Map.Opt.Ort) ? "LKW-gezogen" : "Pferdegespann", _ => "zu Fuss" }); if (d.Mobility == "towed") L2("Schieben", $"ab {(d.Category == "at" ? 2 : 3)} Männern"); if (d.Tons > 0) L2("Gewicht", $"{d.Tons:0.0#} t"); if (d.Seats > 0) L2("Mitfahrer", $"{d.Seats} Mann"); if (d.Hitch > 0) L2("Anhängelast", $"{d.Hitch:0.0} t"); if (d.Command) L2("Führung", "220 m Umkreis"); if (d.Observer) L2("Beobachter", "Streuung halbiert"); else if (d.Radio) L2("Funk", "Artillerie genauer"); L2("Sichtweite", $"{d.Vision:0} m"); L2("Auffälligkeit", d.Stealth < 0.5 ? "gering" : d.Stealth < 0.8 ? "mittel" : "hoch"); L2("Armeegrösse", d.ArmySize.ToString());
            // ---- Durchschlag gegen gegnerische Panzer
            y = Math.Max(ya, yb) + 14; var ap2 = d.Weapons.Where(w => w.Ap >= 8 && !w.Indirect).OrderByDescending(w => w.Ap).FirstOrDefault(); if (ap2 is { Ap: >= 15 } && y < 430) { Head(x, y, $"{ap2.Name} gegen Panzer: durchschlägt vorn bis …", W); y += 22; int i = 0; foreach (var e in Sim.Data.All.Where(e => e.Armored && e.Country == g.W.Army(d.Nation == Nation.DE ? Nation.PL : Nation.DE) && e.Category is not ("log" or "trans") && e.From <= Math.Max(d.From, g.W.Year) && e.To >= Math.Min(d.To, g.W.Year) && e.From <= g.W.Year && g.W.Year <= e.To)) { double r = PenRange(ap2, e.ArmorFront); float cx = x + i % 3 * 184; T(cx, y, e.Short, 12, Muted, 100); T(cx + 100, y, r <= 0 ? "nie" : r >= ap2.Range ? $"{ap2.Range:0} m" : $"{r:0} m", 12, r <= 0 ? Bad : r > ap2.Range * 0.6 ? Good : Brass); if (i++ % 3 == 2) y += 18; } if (i % 3 != 0) y += 18; y += 8; }
            Head(x, y, "Beschreibung", W); y += 20; DrawMultilineString(F, new Vector2(x, y), d.Note == "" ? "Noch keine Beschreibung." : d.Note, HorizontalAlignment.Left, W, 13, Math.Max(2, (int)((516 - y) / 18)), Text);
        }
        static string Short(string n) => n.Length > 12 ? n[..11] + "…" : n;
        static string Rate(Weapon w) => w.Salve > 0 ? $"{w.Salve} / {60 / w.Rof:0} s" : World.KindOf(w) switch { WK.Mg or WK.HeavyMg => w.Name.Contains("MG") ? "880" : "600", WK.Rifle => "rund 11", WK.Smg => "500", _ => $"{(w.Takt > 0 ? w.Takt : w.Rof):0.#}" };
        /// <summary>grösste Entfernung, auf der der Durchschlag im Mittel reicht (senkrechter Auftreffwinkel)</summary>
        static double PenRange(Weapon w, double arm) { if (w.Heat) return w.Ap >= arm ? w.Range : 0; double k = w.Ap * 1.12; if (k < arm) return 0; if (k * 0.65 >= arm) return w.Range; return (1 - arm / k) / 0.35 * w.Range; }
    }
}
