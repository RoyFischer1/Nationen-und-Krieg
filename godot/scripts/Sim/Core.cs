// Simulation ohne Grafik, übersetzt aus src/sim und src/data des 2D-Prototyps (gleiche Reihenfolge, gleiche Zahlen).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace NationenUndKrieg.Sim;

public enum Nation { DE, PL }

/// <summary>Punkt in Metern (Klasse, weil Wegpunkte über ihre Identität verglichen werden)</summary>
public class Pt
{
    public double X, Y; public bool Detour;
    public Pt(double x, double y, bool detour = false) { X = x; Y = y; Detour = detour; }
}

/// <summary>mulberry32 wie im 2D-Prototyp: gleiche Startzahl, gleiche Partie</summary>
public class Rng
{
    uint s;
    public Rng(long seed) { s = unchecked((uint)seed); }
    public double Next()
    {
        unchecked
        {
            s += 0x6d2b79f5; uint t = s;
            t = (t ^ (t >> 15)) * (t | 1);
            t ^= t + (t ^ (t >> 7)) * (t | 61);
            return (t ^ (t >> 14)) / 4294967296.0;
        }
    }
    public double Range(double a, double b) => a + (b - a) * Next();
    public double Gauss() { double u = Math.Max(1e-9, Next()), v = Next(); return Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v); }
    public T Pick<T>(IReadOnlyList<T> a) => a[(int)Math.Floor(Next() * a.Count)];
}

public class Weapon
{
    public string Name = ""; public double Range, MinRange, Rof, Acc, He, Ap, Dmg, Supp, Aoe; public bool Indirect, Squad; /** Raketenwerfer: Schuss je Salve, dann Rof für die nächste */ public int Salve; /** Selbstladegewehr: schneller Schuss ohne Repetieren */ public bool Self; public double? Ammo;
    /** Sitz im Fahrzeug: haupt, koax, bug, turm2, heck (Turm), wheck (Wanne); Drehpunkt und Mündung in m */ public string Sitz = ""; public double Cx, Cy, Mx, My, Mz; /** nur 3D-Fassung: Schuss je Minute bei unbegrenzter Munition, 0 = rof und ammo gelten */ public double Takt; /** nur 3D-Fassung */ public bool New; /** Netz in den Händen, Waffenart, Zahl der Träger, eigene Streuung in Tausendsteln, Magazin */ public string Mesh = "", Art = ""; public int Count = 1, Mag; public double Mrad;
    /** eigener Schwenkbereich: Mitte gegen Wanne oder Turm, halbe Breite */ /** Hohlladung (Effetto Pronto): Durchschlag unabhängig von der Entfernung */ public bool Heat; /** mittlerer Durchschlag auf die Entfernung d */ public double Pen(double d) => Heat ? Ap : Ap * (1 - 0.35 * Math.Min(1, d / Range)); public bool Own => Sitz is "bug" or "heck" or "wheck" or "turm2" or "erker" || Dach; /** Luken-MG auf Wanne (dach) oder Turm (turmdach): schiesst nur, solange ein Mann aus der Luke schaut */ public bool Dach => Sitz is "dach" or "turmdach"; public double Arc => Dach ? 1.2 : Sitz == "bug" ? 0.30 : Sitz == "erker" ? 0.26 : 0.36;
}

public class Look { public string Kind = "inf"; public double? Len, Wid; }

public class Drive
{
    public double Acc, Brake, Pivot, Radius, Turret, Sway; public double? Arc, Shift, TowSpeed, Limber, Push, Recoil, V0; public string? Team;
}

/// <summary>Platz eines Mannes am Geschütz: vorn, rechts, Aufgabe, Blickrichtung gegen das Rohr, Sitzhöhe; Turns = wandert mit dem Rohr</summary>
public class GunPost { public double F, S, Face, Seat; public string Role = ""; public bool Turns; public bool Kneels => Role is "richt" or "lade" or "reicht" or "kniet" or "sitzt"; }
public class UnitDef
{
    /** Land; Vorlage für Modell und Geschützform */ public Country Country; public string Model = ""; public string Id = "", Name = "", Short = "", Category = "", Fn = "", Mobility = "", Note = ""; public Nation Nation;
    public double Cost, Speed, Vision, Stealth, Setup; public int Strength, Crew, Deck; /** oben offen: die Bedienung steht im Freien */ public bool Open; public double ArmorFront, ArmorSide, ArmorTop;
    public Weapon[] Weapons = Array.Empty<Weapon>(); public Look Look = new(); public int Mob; public Drive Drive = new();
    /// <summary>Zeitraum, Gewicht in t, Häufigkeit im Einkauf der KI, Höchstzahl; Sitzplätze für Mitfahrer, Anhängelast in t; Funktionen</summary>
    public int From = 1939, To = 1942, Max, Seats; public double Tons, Freq = 1, Hitch; public bool New, Radio, Observer, Command; /** Plätze der Bedienung; Rohrhöhe, Mündungsabstand, Holmlänge */ public GunPost[] Posts = Array.Empty<GunPost>(); public double GunH, GunM, GunTl; /** Uniform, Fahrzeugfamilie im Kaufmenü; Preis des 2D-Prototyps; Handgranaten je Mann, geballte Ladungen je Gruppe */ public string Uniform = "", Family = ""; public double Cost2D; public int Gren = 2, Charges; public Hull? Box;
    public bool Armored => ArmorFront > 0; /** Raketenwerfer auf Fahrzeug */ public bool Werfer => Weapons.Length > 0 && Weapons[0].Salve > 0;
    /// <summary>Männer aus dem Pool</summary>
    public int MenCost => Armored ? Crew : Strength;
    /// <summary>Platz in der Armeegrenze</summary>
    public int ArmySize => Category == "log" ? 0 : Armored ? 2 : Strength;
}

public static class Data
{
    public static List<UnitDef> All = new();
    public static UnitDef ById(string id) => All.First(u => u.Id == id);
    public static readonly string[] Mobs = { "foot", "horse", "wheel", "track", "towed" };

    public static void Load(string json)
    {
        if (All.Count > 0) return;
        var root = JsonDocument.Parse(json).RootElement;
        double D(JsonElement e, string k, double d = 0) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : d;
        double? N(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;
        string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
        bool B(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;
        var drv = root.GetProperty("drive");
        foreach (var e in root.GetProperty("units").EnumerateArray())
        {
            var ar = e.GetProperty("armor"); var lk = e.GetProperty("look");
            var u = new UnitDef
            {
                Id = S(e, "id"), Name = S(e, "name"), Short = S(e, "short"), Category = S(e, "category"), Fn = S(e, "fn"), Mobility = S(e, "mobility"), Note = S(e, "note"),
                Nation = S(e, "nation") == "DE" ? Nation.DE : Nation.PL, Cost = D(e, "cost"), Speed = D(e, "speed"), Vision = D(e, "vision"), Stealth = D(e, "stealth"), Setup = D(e, "setup"),
                Strength = (int)D(e, "strength"), Crew = (int)D(e, "crew"), ArmorFront = D(ar, "front"), ArmorSide = D(ar, "side"), ArmorTop = D(ar, "top"),
                Look = new Look { Kind = S(lk, "kind"), Len = N(lk, "len"), Wid = N(lk, "wid") },
                Weapons = e.GetProperty("weapons").EnumerateArray().Select(w => new Weapon { Name = S(w, "name"), Range = D(w, "range"), MinRange = D(w, "minRange"), Rof = D(w, "rof"), Acc = D(w, "acc"), He = D(w, "he"), Ap = D(w, "ap"), Dmg = D(w, "dmg"), Supp = D(w, "supp"), Aoe = D(w, "aoe"), Indirect = B(w, "indirect"), Squad = B(w, "squad"), Ammo = N(w, "ammo"), Sitz = S(w, "sitz"), Cx = D(w, "cx"), Cy = D(w, "cy"), Mx = D(w, "mx"), My = D(w, "my"), Mz = D(w, "mz"), New = B(w, "neu"), Mesh = S(w, "bild"), Art = S(w, "art"), Count = (int)D(w, "zahl", 1), Mag = (int)D(w, "mag"), Mrad = D(w, "mrad"), Heat = B(w, "hohl"), Self = B(w, "selbst"), Salve = (int)D(w, "salve"), Takt = D(w, "takt") }).ToArray(),
            };
            u.Country = S(e, "land") switch { "FR" => Country.FR, "UK" => Country.UK, "IT" => Country.IT, "SU" => Country.SU, "US" => Country.US, _ => u.Nation == Nation.DE ? Country.DE : Country.PL }; u.Model = S(e, "modell") is { Length: > 0 } mo ? mo : u.Id; u.From = (int)D(e, "von", 1939); u.To = (int)D(e, "bis", 1942); u.Max = (int)D(e, "max"); u.Seats = (int)D(e, "seats"); u.Deck = (int)D(e, "deck"); u.Open = e.TryGetProperty("open", out var of) && of.ValueKind == JsonValueKind.Number && of.GetInt32() == 1; u.Tons = D(e, "tons"); u.Freq = D(e, "haeufig", 1); u.Hitch = D(e, "hitch"); u.New = B(e, "neu"); u.Uniform = S(e, "uniform"); if (e.TryGetProperty("posten", out var po)) u.Posts = po.EnumerateArray().Select(q => new GunPost { F = q[0].GetDouble(), S = q[1].GetDouble(), Role = q[2].GetString()!, Face = q[3].GetDouble() * Math.PI / 180, Turns = q[4].GetInt32() == 1, Seat = q.GetArrayLength() > 5 ? q[5].GetDouble() : 0 }).ToArray(); if (e.TryGetProperty("rohr", out var ro)) { u.GunH = ro[0].GetDouble(); u.GunM = ro[1].GetDouble(); } u.GunTl = D(e, "holm"); u.Family = S(e, "familie"); u.Cost2D = u.Cost; u.Cost = D(e, "preis", u.Cost); u.Gren = (int)D(e, "gren", 2); u.Charges = (int)D(e, "ladungen", u.Category == "inf" ? 2 : 0); u.Radio = D(e, "radio") > 0; u.Observer = D(e, "observer") > 0; u.Command = D(e, "command") > 0;
            if (e.TryGetProperty("box", out var bx)) u.Box = new Hull { H1 = D(bx, "h1"), H2 = D(bx, "h2"), TL = D(bx, "tl"), TW = D(bx, "tw"), TX = D(bx, "tx") };
            u.Mob = Array.IndexOf(Mobs, u.Mobility);
            if (drv.TryGetProperty(u.Id, out var d))
                u.Drive = new Drive { Acc = D(d, "acc"), Brake = D(d, "brake"), Pivot = D(d, "pivot"), Radius = D(d, "radius"), Turret = D(d, "turret"), Sway = D(d, "sway"), Arc = N(d, "arc"), Shift = N(d, "shift"), TowSpeed = N(d, "towSpeed"), Limber = N(d, "limber"), Push = N(d, "push"), Recoil = N(d, "recoil"), V0 = N(d, "v0"), Team = d.TryGetProperty("team", out var t) ? t.GetString() : null };
            else u.Drive = new Drive { Acc = u.Mobility == "track" ? 0.6 : 0.8, Brake = 2, Pivot = u.Mobility == "track" ? 0.45 : 0, Radius = u.Mobility == "wheel" ? 8 : 0, Turret = 0.3, Sway = 1 };
            All.Add(u);
        }
    }
}

public static class M
{
    public static double Hyp(double a, double b) => Math.Sqrt(a * a + b * b);
    public static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
    public static double AngleDiff(double a, double b) { double d = a - b; while (d > Math.PI) d -= 2 * Math.PI; while (d < -Math.PI) d += 2 * Math.PI; return d; }
    public static Nation Enemy(Nation n) => n == Nation.DE ? Nation.PL : Nation.DE;
    public static double Or(double v, double d) => v == 0 ? d : v;
    public static int Round(double v) => (int)Math.Floor(v + 0.5);
}
