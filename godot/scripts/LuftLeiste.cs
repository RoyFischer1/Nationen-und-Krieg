using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;
using static NationenUndKrieg.Style;

namespace NationenUndKrieg;

/// <summary>Flugplatz: eine Zeile je Flugzeug mit Zustand und Wartezeit. Linksklick wählt das Ziel, Rechtsklick stellt bei Jägern das Abfangen an und ab</summary>
public partial class LuftLeiste : Control
{
    readonly Game g; readonly Nation me; int hov = -1; const float H = 44, B = 248; public LuftLeiste(Game game, Nation n) { g = game; me = n; MouseExited += () => { hov = -1; QueueRedraw(); }; }
    List<Flieger> L => g.W.Flieger.Where(f => f.Side == me && f.Kdr == 0 && f.Z != LZ.Absturz).ToList();
    public void Tick() { int n = L.Count; Visible = n > 0; OffsetTop = OffsetBottom - 22 - n * (H + 3); QueueRedraw(); }
    int Zeile(Vector2 p) { int i = (int)((p.Y - 22) / (H + 3)); return p.Y < 22 || i >= L.Count ? -1 : i; }
    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion m) { int i = Zeile(m.Position); if (i != hov) { hov = i; TooltipText = i < 0 ? "" : Tip(L[i]); QueueRedraw(); } } if (e is not InputEventMouseButton { Pressed: true } b) return; int z = Zeile(b.Position); if (z < 0) return; var f = L[z]; AcceptEvent(); g.Snd.Click();
        if (b.ButtonIndex == MouseButton.Right) { if (f.M.Jaeger) { f.Abfangen = !f.Abfangen; g.Ui.Say(f.Abfangen ? $"{f.M.Kurz} steigt bei Alarm selbst auf" : $"{f.M.Kurz} wartet auf deinen Befehl"); } return; } if (b.ButtonIndex == MouseButton.Left) { if (f.Oben) g.Mitflug(f); else g.LuftWahlen(f); }
    }
    static string Tip(Flieger f) => $"{f.M.Name}\n{f.M.Waffen}\nEinsätze {f.Einsaetze}" + (f.Abschuesse > 0 ? $", Abschüsse {f.Abschuesse}" : "") + (f.M.Jaeger ? "\nLinksklick: Tiefangriff auf ein Ziel\nRechtsklick: Abfangen an oder aus" : f.M.Bomber ? "\nLinksklick: Bombenteppich legen, Richtung mit der Maus ziehen" : "\nLinksklick: Ziel wählen; eine angeklickte feindliche Einheit wird verfolgt") + "\nIn der Luft: Linksklick fliegt mit";
    string Stand(Flieger f) => f.Z switch { LZ.Alarm => "Alarmstart", LZ.Abflug => "Rückflug", LZ.Anflug or LZ.Angriff when f.Gegner != null => $"jagt {f.Gegner.M.Kurz}", LZ.Anflug => f.Folgt != null ? $"verfolgt {f.Folgt.Def.Short}" : "im Anflug", LZ.Angriff => "greift an", _ => g.W.Phase == "setup" ? "startklar nach Beginn" : g.W.Time < f.Bereit ? $"{(f.Einsaetze == 0 ? "trifft ein" : "wird beladen")}, {f.Bereit - g.W.Time:0} s" : f.M.Jaeger && f.Abfangen ? "bereit, fängt ab" : "einsatzbereit" };
    public override void _Draw()
    {
        var l = L; DrawRect(new Rect2(0, 0, B, 20), new Color(0.06f, 0.058f, 0.05f, 0.82f)); DrawString(Bold, new Vector2(8, 15), "Flugplatz", HorizontalAlignment.Left, -1, 13, Brass); DrawString(Cond, new Vector2(B - 128, 15), "G: nächstes Flugzeug", HorizontalAlignment.Right, 120, 11, Muted);
        for (int i = 0; i < l.Count; i++)
        {
            var f = l[i]; float y = 22 + i * (H + 3); bool wahl = g.Mode == Mode.Luft && g.LuftWahl == f, ber = f.Z == LZ.Boden && g.W.Time >= f.Bereit && g.W.Phase == "battle"; DrawRect(new Rect2(0, y, B, H), wahl ? new Color(0.36f, 0.29f, 0.14f, 0.95f) : hov == i ? new Color(0.20f, 0.185f, 0.14f, 0.95f) : new Color(0.10f, 0.095f, 0.08f, 0.90f)); DrawRect(new Rect2(0, y, 4, H), ber ? Good : f.Oben ? Brass : Muted);
            if (Portraits.Tex.TryGetValue(f.M.Id, out var t)) DrawTextureRect(t, new Rect2(6, y + 1, 63, 42), false); Fit(this, new Vector2(74, y + 17), f.M.Kurz + (f.Abschuesse > 0 ? $"  ×{f.Abschuesse}" : ""), B - 80, 14, Style.Text); DrawString(Cond, new Vector2(74, y + 32), Stand(f), HorizontalAlignment.Left, B - 80, 12, ber ? Good : Muted);
            float q = f.Oben || f.Z == LZ.Alarm ? (float)(f.Hp / f.M.Hp) : ber ? 1 : (float)Math.Clamp((g.W.Time - f.Wartet) / Math.Max(1, f.Bereit - f.Wartet), 0, 1); DrawRect(new Rect2(74, y + 37, B - 82, 3), new Color(0, 0, 0, 0.7f)); DrawRect(new Rect2(74, y + 37, (B - 82) * q, 3), f.Oben ? q > 0.6f ? Good : Bad : ber ? Good : Brass);
        }
    }
}
