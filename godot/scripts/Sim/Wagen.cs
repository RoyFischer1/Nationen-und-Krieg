using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Zugwagen und Gespanne als eigene Einheit: beim Spieler steuerbar, auf beiden Seiten sichtbar, mit begrenzter eigener Sicht und als Ziel wählbar. Der Wagen kommt mit seinem Geschütz, fährt aber auch allein, zieht das Geschütz weg,
/// hängt es ab, überlebt es und lässt sich an ein anderes hängen. Die Hülle steht nicht in Units: sie zählt nicht zur Armeegrenze und besetzt keine Orte.
/// </summary>
public partial class World
{
    /// <summary>alle Wagen beider Seiten, angehängt oder frei</summary>
    public readonly List<Unit> Wagen = new(); static readonly Dictionary<string, UnitDef> wagenDef = new();
    public static bool IstWagen(Unit u) => u.Id >= AbzugAb && u.Id < FliegerAb;
    /// <summary>führt der Spieler diese Einheit selbst?</summary>
    bool VonHand(Unit u) => Realistic && Player == u.Side && u.Kdr == 0;
    /// <summary>zulässige Last: nach dem Muster, sonst nach dem Geschütz, mit dem der Wagen kam</summary>
    static double Zuglast(UnitDef gun, Tow t, string modell) => t.Truck ? Math.Max(gun.Tons * 1.15, Data.All.FirstOrDefault(d => d.Category == "trans" && (d.Id == modell || d.Model == modell))?.Hitch ?? 3.5) : t.Pairs >= 3 ? 2.6 : t.Pairs == 0 ? 0.8 : 1.1;
    static UnitDef WagenDef(UnitDef gun, Tow t, string modell)
    {
        string id = t.Truck ? "zug_" + modell : $"zug_{gun.Country}_{t.Pairs}"; if (wagenDef.TryGetValue(id, out var d)) return d; var v = t.Truck ? Data.All.FirstOrDefault(q => q.Category == "trans" && (q.Id == modell || q.Model == modell)) ?? Data.All.FirstOrDefault(q => q.Category == "trans" && q.Country == gun.Country && q.Id.EndsWith("_mlkw")) : null;
        return wagenDef[id] = new UnitDef { Id = id, Model = v?.Id ?? "", Name = v?.Name ?? (t.Pairs > 1 ? $"Gespann mit {t.Pairs * 2} Pferden" : t.Pairs == 1 ? "Zweispänner" : "Protze"), Short = v?.Short ?? (t.Pairs > 0 ? $"{t.Pairs * 2} Pferde" : "Protze"), Category = "zug", Mobility = t.Truck ? "wheel" : "horse", Country = gun.Country, Nation = gun.Nation, Speed = t.Truck ? 7 : 3.4, Strength = 1, Crew = 1, Tons = v?.Tons ?? 2, Look = new Look { Kind = t.Truck ? "truck" : "horse", Len = t.Rear + t.Front, Wid = t.Wide * 2 }, Note = v?.Note ?? "", Cost = v?.Cost ?? 8 + 5 * t.Pairs, Vision = t.Truck ? 220 : 180, Stealth = t.Truck ? 0.8 : 0.85 };
    }
    List<Unit> ziele = new();
    /// <summary>Truppen und Wagen zusammen, für Aufklärung und Zielwahl</summary>
    List<Unit> MitWagen() { if (Wagen.Count == 0) return Units; ziele = new List<Unit>(Units.Count + Wagen.Count); ziele.AddRange(Units); ziele.AddRange(Wagen); return ziele; }
    /// <summary>was ein Schuss auf einen Wagen wert ist: fahrende und ziehende zuerst, abgestellte erst, wenn nichts Gefährlicheres da ist</summary>
    static double WagenWert(Weapon w, Unit h, double e) => w.Squad && KindOf(w) == WK.Charge ? 0 : e * (h.Zu is { Limbered: true } ? 1.1 : h.Moving ? 0.9 : 0.45);
    /// <summary>beschossen: der Spieler wird gewarnt, Fahrer der KI setzen sich aus dem Feuer ab</summary>
    void WagenGetroffen(Unit h)
    {
        h.LastShotAt = Time; if (h.Tow is not { Dead: false } t) return; if (VonHand(h) && !S(h.Side).Ai) { if (Time > h.ShoutAt + 20) { h.ShoutAt = Time; Log($"{h.Def.Short} wird beschossen", h.Side); } return; }
        if (t.State != TS.Parked || Time < h.RepathAt || h.Zu is { Limbering: true } or { Limbered: true }) return; h.RepathAt = Time + 15; double ax = By?.X ?? Map.Width - Heim(h).X, ay = By?.Y ?? h.Y, a = Math.Atan2(h.Y - ay, h.X - ax); for (int i = 0; i < 7; i++) { double b = a + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 0.35, x = h.X + Math.Cos(b) * 85, y = h.Y + Math.Sin(b) * 85; if (x > 8 && y > 8 && x < Map.Width - 8 && y < Map.Height - 8 && Nav!.Pass(t.Truck ? 2 : 4, x, y) && OrderWagen(h, x, y)) return; }
    }
    /// <summary>zu jedem Geschütz gehört ein Wagen als eigene Einheit; auch ein herrenloser Begleitwagen ist eine</summary>
    void NeuerWagen(Unit u, Tow? eigener = null)
    {
        if (!Realistic || (eigener ?? u.Tow) is not { Huelle: null } t) return; string mo = t.Modell ?? Zugmittel.Name(u.Def, u.Side == Nation.DE, Year); t.Modell = t.Truck ? mo : null; t.Kann = Zuglast(u.Def, t, mo); var h = new Unit(++abzugNr, WagenDef(u.Def, t, mo), u.Side, t.X, t.Y) { Kdr = u.Kdr, Heading = t.H, Tow = t, Zu = eigener == null ? u : null }; h.Visible[0] = u.Visible[0]; h.Visible[1] = u.Visible[1]; h.Visible[(int)u.Side] = true; t.Huelle = h; Wagen.Add(h); byId[h.Id] = h;
    }
    void WagenWeg(Unit h) { h.Dead = true; Wagen.Remove(h); byId.Remove(h.Id); if (h.Tow != null) h.Tow.Huelle = null; }
    /// <summary>Hüllen folgen ihrem Wagen, damit Auswahl, Wegmarken und Anzeige stimmen</summary>
    public void UpdateWagen()
    {
        for (int i = Wagen.Count - 1; i >= 0; i--)
        {
            var h = Wagen[i]; var t = h.Tow!; if (t.Dead || h.Zu is { Dead: true } && h.Zu.Tow != t && !Abzug.Contains(h)) { if (t.Dead && h.Zu == null && VonHand(h)) Log($"{h.Def.Short} verloren", h.Side); WagenWeg(h); continue; }
            h.X = t.X; h.Y = t.Y; h.Heading = t.H; h.V = t.V; h.Moving = t.V > 0.2; h.Path = h.Zu is { } g && (g.Limbered || g.BleibtAn) ? g.Path : t.Path; if (h.Zu == null && t.State == TS.Leaving && t.Path.Count == 0 && t.V < 0.2) t.State = TS.Parked;
            if (Phase == "battle" && (S(h.Side).Ai || !VonHand(h)) && h.Zu == null && t.LosAt > 1e8) t.LosAt = Time + 20; // übernimmt die KI, fahren herrenlose Wagen ab oder holt ein Geschütz sie
        }
    }
    /// <summary>der Wagen fährt an eine Stelle; hängt ein Geschütz daran oder wird es gerade angehängt, kommt es mit und bleibt am Haken</summary>
    public bool OrderWagen(Unit h, double x, double y)
    {
        if (Phase != "battle" || h.Tow is not { Dead: false } t) return false;
        if (h.Zu is { } g) { if (g.Limbered || g.BleibtAn) { OrderMove(new[] { g }, x, y); g.BleibtAn = true; return true; } Loesen(g, t); }
        int k = t.Truck ? 2 : 4; t.Back = false; t.Path = Nav!.Find(k, t.X, t.Y, Clamp(x, 6, Map.Width - 6), Clamp(y, 6, Map.Height - 6), (h.Zu ?? h).Id); t.State = TS.Leaving; h.Path = t.Path; return t.Path.Count > 0;
    }
    /// <summary>halbes Aufprotzen abbrechen</summary>
    void Loesen(Unit g, Tow t) { g.BleibtAn = false; if (g.Limbering) { g.Path = new(); g.Limbering = false; g.LimberLeft = 0; if (g.Men.Any(m => m.Riding && m.Wagen <= 0)) Dismount(g); } }
    public string? AnhaengenNein(Unit h, Unit g)
    {
        if (h.Tow is not { Dead: false } t || g.Dead || g.Def.Mobility != "towed" || g.Side != h.Side || g.Kdr != h.Kdr) return "kein Geschütz"; if (h.Zu == g) return null; if (g.State == US.Routed) return "weicht zurück";
        if (g.Tow is { Dead: false }) return "hat einen eigenen Zugwagen"; if (h.Zu is { Limbered: true }) return "zieht schon ein Geschütz"; return g.Def.Tons > t.Kann ? $"zu schwer, zieht nur {t.Kann:0.0} t" : null;
    }
    /// <summary>Geschütz holen und am Haken behalten; ein Geschütz ohne Zugwagen bekommt diesen</summary>
    public bool OrderAnhaengen(Unit h, Unit g)
    {
        if (AnhaengenNein(h, g) != null) return false; var t = h.Tow!; if (h.Zu != g) Zuteilen(h, g); ClearExtras(g); g.Order = OT.None; g.Dig = null; if (!g.Limbered && !g.Limbering) { g.Path = new(); if (t.State == TS.Coming) t.State = TS.Parked; } g.BleibtAn = true; return true;
    }
    void Zuteilen(Unit h, Unit g)
    {
        var t = h.Tow!; if (h.Zu is { } alt) { Loesen(alt, t); alt.Tow = null; t.VonId = alt.Id; } else t.VonId = h.Id; if (g.Tow is { Huelle: { } tot }) WagenWeg(tot); Abzug.Remove(h); g.Tow = t; h.Zu = g; t.Path = new(); t.State = TS.Parked; t.Back = false;
    }
    /// <summary>abhängen: das Geschütz geht an Ort und Stelle in Stellung, der Wagen fährt von selbst in Deckung</summary>
    public int OrderAbhaengen(IEnumerable<Unit> l)
    {
        int n = 0; foreach (var u in l) { var g = IstWagen(u) ? u.Zu : u; if (g is not { Dead: false } || !(g.Limbered || g.BleibtAn || g.Limbering)) continue; if (!g.Limbered && g.Tow is { } t) Loesen(g, t); g.BleibtAn = false; g.Path = new(); g.Queue.Clear(); g.Order = OT.None; n++; } return n;
    }
    public void WagenHalt(Unit h) { if (h.Zu is { Limbered: true } g) { g.Path = new(); return; } if (h.Tow is { State: TS.Leaving } t) t.Path = new(); }
    /// <summary>nur für die Prüfung: Zugmittel zerstören</summary>
    public void WagenZerstoeren(Unit g) { if (g.Tow != null) HurtTow(g, 1e4); }
    /// <summary>KI: ein Geschütz ohne Zugmittel übernimmt einen herrenlosen Wagen in der Nähe</summary>
    bool NeuesGeschuetz(Unit a, Tow t)
    {
        if (t.VonBegleiter || t.Dead || VonHand(a) && !S(a.Side).Ai) return false; if (t.Kann <= 0) t.Kann = Zuglast(a.Def, t, t.Modell ?? Zugmittel.Name(a.Def, a.Side == Nation.DE, Year));
        var g = Units.Where(u => u.Side == a.Side && u.Kdr == a.Kdr && !u.Dead && u.Def.Mobility == "towed" && u.Def.Drive.Team != null && u.Tow is null or { Dead: true } && u.State == US.Ok && u.Def.Tons <= t.Kann && Hyp(u.X - t.X, u.Y - t.Y) < 220).OrderBy(u => Hyp(u.X - t.X, u.Y - t.Y)).FirstOrDefault(); if (g == null) return false;
        t.Modell ??= Zugmittel.Name(a.Def, a.Side == Nation.DE, Year); Zuteilen(a, g); return true;
    }
}
