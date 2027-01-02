using System.Collections.Generic;
using System.Linq;

namespace NationenUndKrieg.Sim;

public enum LuftArt { Sturz, Tief, Jagd, Teppich }

/// <summary>Flugzeugmuster: Auftreten, Preis, Flugleistung, Waffen. Modell in LuftModell.cs (Feld Modell).</summary>
public class Luftmuster
{
    public string Id = "", Name = "", Kurz = "", Modell = "", Note = ""; public Country Land; public int Von = 1939, Bis = 1942, Mann = 1; public LuftArt Art; public double Preis, Hp = 80, V = 90, Wende = 0.55, Pause = 150, Streu = 16, Mg = 9, MgSchaden = 9; /** Bomben: Gewicht in kg, Anzahl */ public (int kg, int n)[] Bomben = System.Array.Empty<(int, int)>(); /** Bordkanone für Tiefangriffe (Durchschlag in mm), Zahl der Anflüge, Heckschütze */ public double Kanone; public int Anfluege = 1; public bool Heck;
    public bool Jaeger => Art == LuftArt.Jagd; public bool Bomber => Art == LuftArt.Teppich; /** Länge des Bombenteppichs in m */ public double Lang => System.Math.Clamp(Bomben.Sum(b => b.n) * 14.0, 100, 165); UnitDef? def;
    /// <summary>Hülle für Kaufmenü und Abschusszählung; steht nicht in Data.All, damit die Bodentruppen nichts davon merken</summary>
    public UnitDef Def => def ??= new UnitDef { Id = Id, Name = Name, Short = Kurz, Category = "luft", Country = Land, Cost = Preis, Strength = Mann, Crew = Mann, From = Von, To = Bis, Model = Modell, Note = Note, Look = new Look { Kind = "luft" }, Speed = V, Vision = 400 };
    public string Waffen => string.Join(", ", Bomben.Select(b => $"{b.n}× {b.kg} kg").Concat(Bomber ? new[] { "Abwehr-MG" } : Art == LuftArt.Sturz ? new[] { "Heck-MG" } : new[] { Kanone > 0 ? "Bordkanonen, MG" : "MG" }.Concat(Heck ? new[] { "Heck-MG" } : System.Array.Empty<string>())));
    static Luftmuster L(string id, string name, string kurz, Country land, string modell, LuftArt art, double preis, int von, int bis, string note) => new() { Id = id, Name = name, Kurz = kurz, Land = land, Modell = modell, Art = art, Preis = preis, Von = von, Bis = bis, Note = note, V = art == LuftArt.Jagd ? 118 : 86, Wende = art == LuftArt.Jagd ? 0.85 : 0.5, Hp = art == LuftArt.Jagd ? 62 : 85, Pause = art == LuftArt.Jagd ? 100 : 150, Anfluege = art == LuftArt.Jagd ? 2 : 1 };
    static Luftmuster B(Luftmuster m, double streu, int mann, bool heck, params (int, int)[] bomben) { m.Streu = streu; m.Mann = mann; m.Heck = heck; m.Bomben = bomben; return m; }
    static Luftmuster T(Luftmuster m, double v, double hp, double streu, int mann, params (int, int)[] bomben) { m.V = v; m.Hp = hp; m.Streu = streu; m.Mann = mann; m.Heck = true; m.Wende = 0.24; m.Pause = 240; m.Bomben = bomben; return m; }
    static Luftmuster J(Luftmuster m, double v, double wende, double mg, double hp, double kanone = 0) { m.V = v; m.Wende = wende; m.MgSchaden = mg; m.Hp = hp; m.Kanone = kanone; return m; }
    public static readonly List<Luftmuster> Alle = Bauen();
    static List<Luftmuster> Bauen()
    {
        var l = new List<Luftmuster>
        {
            B(L("de_ju87", "Junkers Ju 87 B «Stuka»", "Ju 87", Country.DE, "ju87", LuftArt.Sturz, 145, 1939, 1942, "Sturzkampfflugzeug: trifft genauer als jedes andere, ist aber langsam und leichte Beute für Jäger."), 7.5, 2, true, (250, 1), (50, 4)),
            J(L("de_bf109e", "Messerschmitt Bf 109 E", "Bf 109 E", Country.DE, "bf109e", LuftArt.Jagd, 90, 1939, 1940, "Schneller Jäger mit zwei 2-cm-Kanonen. Fängt feindliche Flugzeuge ab."), 128, 0.82, 12, 62, 18),
            J(L("de_bf109f", "Messerschmitt Bf 109 F", "Bf 109 F", Country.DE, "bf109f", LuftArt.Jagd, 105, 1941, 1942, "Der beste Jäger seiner Zeit: schnell und wendig, Kanone in der Nabe."), 138, 0.90, 13, 64, 20),
            B(L("pl_karas", "PZL.23 Karaś", "Karaś", Country.PL, "karas", LuftArt.Tief, 90, 1939, 1939, "Leichter Bomber der polnischen Brigada Bombowa. Langsam, aber mit Heckschützen."), 10.5, 3, true, (50, 6)),
            J(L("pl_p11", "PZL P.11c", "P.11c", Country.PL, "p11", LuftArt.Jagd, 55, 1939, 1939, "Wendiger Hochdecker von 1934. Langsamer als die deutschen Maschinen, im Kurvenkampf gefährlich."), 102, 1.05, 7, 55),
            B(L("pl_hurrib", "Hurricane II (Polnische Staffel, Bomben)", "Hurri. B", Country.PL, "hurricane", LuftArt.Tief, 95, 1940, 1942, "Jagdbomber einer polnischen Staffel in der Royal Air Force."), 9, 1, false, (110, 2)),
            J(L("pl_hurri", "Hurricane I (303. Staffel)", "Hurricane", Country.PL, "hurricane", LuftArt.Jagd, 80, 1940, 1942, "Jäger der polnischen 303. Staffel: acht MG, robust."), 118, 0.95, 10, 70),
            B(L("fr_br693", "Breguet 693", "Br 693", Country.FR, "br693", LuftArt.Tief, 110, 1939, 1942, "Zweimotoriges Schlachtflugzeug für den Tiefflug, mit Kanone im Bug."), 10, 2, true, (50, 8)),
            J(L("fr_ms406", "Morane-Saulnier M.S. 406", "M.S. 406", Country.FR, "ms406", LuftArt.Jagd, 70, 1939, 1942, "Zahlreichster französischer Jäger: zuverlässig, aber untermotorisiert."), 112, 0.90, 9, 60, 18),
            B(L("uk_battle", "Fairey Battle", "Battle", Country.UK, "battle", LuftArt.Tief, 90, 1939, 1940, "Leichter Tagbomber, 1940 bereits veraltet und verlustreich."), 10.5, 3, true, (110, 4)),
            B(L("uk_hurrib", "Hawker Hurricane IIB (Bomben)", "Hurri. B", Country.UK, "hurricane", LuftArt.Tief, 95, 1941, 1942, "«Hurribomber» mit zwei 250-Pfund-Bomben, kann sich gegen Jäger wehren."), 9, 1, false, (110, 2)),
            J(L("uk_hurri", "Hawker Hurricane I", "Hurricane", Country.UK, "hurricane", LuftArt.Jagd, 80, 1939, 1942, "Robuster Jäger mit acht MG, das Rückgrat der Wüstenluftwaffe."), 118, 0.95, 10, 70),
            B(L("it_ba65", "Breda Ba.65", "Ba.65", Country.IT, "ba65", LuftArt.Tief, 70, 1939, 1940, "Italienisches Schlachtflugzeug der ersten Monate in Libyen."), 10, 1, false, (100, 2), (50, 2)),
            B(L("it_cr42", "Fiat CR.42 AS Falco", "CR.42", Country.IT, "cr42", LuftArt.Tief, 80, 1941, 1942, "Wendiger Doppeldecker, ab Frühling 1941 in Libyen als Jagdbomber eingesetzt. Billig und schnell wieder bereit."), 9, 1, false, (100, 2)),
            B(L("it_ju87", "Ju 87 B «Picchiatello»", "Picchiat.", Country.IT, "ju87", LuftArt.Sturz, 145, 1941, 1942, "Von Deutschland gelieferte Stukas der Regia Aeronautica."), 8, 2, true, (250, 1), (50, 4)),
            J(L("it_c200", "Macchi C.200 Saetta", "C.200", Country.IT, "c200", LuftArt.Jagd, 72, 1939, 1942, "Sehr wendiger Jäger, aber nur mit zwei schweren MG bewaffnet."), 114, 1.02, 7.5, 66),
            B(L("su_i153", "Polikarpow I-153 (Bomben)", "I-153", Country.SU, "i153", LuftArt.Tief, 75, 1939, 1940, "Doppeldecker «Tschaika» als leichtes Schlachtflugzeug."), 10, 1, false, (50, 4)),
            B(L("su_il2", "Iljuschin Il-2 «Schturmowik»", "Il-2", Country.SU, "il2", LuftArt.Tief, 165, 1941, 1942, "Gepanzertes Schlachtflugzeug: hält Flakfeuer aus und greift zweimal an, erst mit Bomben, dann mit Bordkanonen."), 8.5, 1, false, (100, 4)),
            J(L("su_i16", "Polikarpow I-16", "I-16", Country.SU, "i16", LuftArt.Jagd, 65, 1939, 1942, "Kleiner, äusserst wendiger Jäger; 1941 immer noch das häufigste sowjetische Muster."), 108, 1.10, 9, 56),
            B(L("us_p40b", "Curtiss P-40 (Jagdbomber)", "P-40 B", Country.US, "p40", LuftArt.Tief, 105, 1939, 1942, "P-40 mit 500-Pfund-Bombe unter dem Rumpf."), 8.5, 1, false, (225, 1)),
            J(L("us_p40", "Curtiss P-40 Warhawk", "P-40", Country.US, "p40", LuftArt.Jagd, 85, 1939, 1942, "Sechs schwere MG und ein zäher Rumpf; im Sturz schnell, in der Kurve träge."), 122, 0.84, 12, 74),
            T(L("de_he111", "Heinkel He 111 H", "He 111", Country.DE, "he111", LuftArt.Teppich, 240, 1939, 1942, "Standardbomber der Luftwaffe. Wirft acht schwere Bomben in Reihe."), 84, 135, 7, 5, (250, 8)),
            T(L("it_sm79", "Savoia-Marchetti SM.79 Sparviero", "SM.79", Country.IT, "sm79", LuftArt.Teppich, 190, 1939, 1942, "Dreimotoriger «Sperber» der Regia Aeronautica, schnell und zäh. Berühmt als Torpedoflugzeug, über Land mit zwölf 100-kg-Bomben."), 92, 130, 7, 5, (100, 12)),
            T(L("pl_los", "PZL.37 Łoś", "Łoś", Country.PL, "los", LuftArt.Teppich, 180, 1939, 1939, "Der modernste polnische Bomber: schnell und schwer beladen, aber nur schwach bewaffnet."), 92, 95, 7, 4, (110, 12)),
            T(L("pl_wellington", "Vickers Wellington (300. Staffel)", "Wellington", Country.PL, "wellington", LuftArt.Teppich, 235, 1940, 1942, "Bomber der polnischen 300. Staffel in der Royal Air Force."), 82, 145, 7, 6, (225, 8)),
            T(L("fr_leo451", "Lioré et Olivier LeO 451", "LeO 451", Country.FR, "leo451", LuftArt.Teppich, 205, 1939, 1942, "Schnellster französischer Bomber, mit Kanone im Rückenstand."), 98, 112, 7, 4, (200, 7)),
            T(L("uk_wellington", "Vickers Wellington", "Wellington", Country.UK, "wellington", LuftArt.Teppich, 235, 1939, 1942, "Mit Stoff bespanntes Geflecht aus Leichtmetall: steckt erstaunlich viel ein."), 82, 145, 7, 6, (225, 8)),
            T(L("su_sb2", "Tupolew SB-2", "SB-2", Country.SU, "sb2", LuftArt.Teppich, 125, 1939, 1940, "Schneller Bomber der dreissiger Jahre mit sechs 100-kg-Bomben. Billig, aber leicht brennbar."), 90, 82, 7, 3, (100, 6)),
            T(L("su_il4", "Iljuschin Il-4 (DB-3F)", "Il-4", Country.SU, "il4", LuftArt.Teppich, 170, 1941, 1942, "Fernbomber, 1941 oft am Tag gegen vorrückende Kolonnen eingesetzt. Zehn 100-kg-Bomben."), 86, 115, 7, 4, (100, 10)),
            T(L("us_b25", "North American B-25 Mitchell", "B-25", Country.US, "b25", LuftArt.Teppich, 215, 1939, 1942, "Stark bewaffneter mittlerer Bomber, ab Sommer 1942 über Nordafrika."), 94, 140, 6.5, 5, (225, 6)),
        };
        foreach (var m in l) if (m.Id == "su_il2") { m.Hp = 250; m.V = 92; m.Kanone = 34; m.Anfluege = 2; m.Mg = 16; } else if (m.Id == "fr_br693") { m.V = 96; m.Kanone = 20; m.Hp = 95; } else if (m.Art == LuftArt.Tief && m.Mann == 1) { m.V = 106; m.Wende = 0.68; m.MgSchaden = 8; m.Hp = 70; } else if (m.Id == "pl_karas") m.V = 78; else if (m.Id == "uk_battle") m.V = 82;
        var cr = l.First(m => m.Id == "it_cr42"); cr.V = 104; l.First(m => m.Id == "it_ba65").V = 104; cr.Wende = 0.85; cr.Hp = 62; cr.Pause = 125; l.First(m => m.Id == "fr_leo451").Kanone = 0; return l;
    }
    public static Luftmuster? Von_(string id) => Alle.Find(m => m.Id == id);
}
