using Godot;
using System;

namespace NationenUndKrieg;

/// <summary>
/// Anstriche nach Armee, Jahr und Schauplatz. Das Muster rechnet vehicle.gdshader aus der Lage am ganzen Fahrzeug, darum läuft es ohne Versatz
/// über Kanten, Turm und Rohr; bemalt wird nur, was Lack ist (UV.x = 1, UV.y = Abdunkelung aus dem Modell), nicht Gummi, Holz, Ketten oder Planen.
/// Deutschland: Dunkelgrau mit Dunkelbraun bis Mitte 1940, danach nur Dunkelgrau; Afrika Gelbbraun mit Graugrün. Polen: graues Sandgelb, Olivgrün, Dunkelbraun.
/// Frankreich: Ocker, Grün, Braun, bei Renault und Hotchkiss mit schwarzen Trennlinien. Grossbritannien: Khakigrün mit dunkelgrünen Bändern; Afrika Caunter-Muster, Valentine Sand mit dunklen Flecken.
/// Italien: Sandgelb mit grünen und braunen Flecken, Afrika Kaki sahariano, die frühen Panzer grün gesprenkelt.
/// Sowjetunion: Schutzgrün 4BO, 1941 einzelne ältere Panzer mit Gelbbraun 7K und Dunkelbraun 6K. USA: Olive Drab, in der Wüste mit Erdgelb überstrichen.
/// </summary>
public static class Tarnung
{
    public static bool Wueste; public static int Jahr = 1939;
    public static string Schluessel => (Wueste ? "w" : "e") + (Jahr <= 1940 ? "0" : "1");
    public const int Einfarbig = 100;
    public static int Fuer(string id)
    {
        if (id.StartsWith("pl_uk_")) id = id[3..]; else if (id.StartsWith("pl_fr_")) id = id[3..]; string land = id[..2], t = id.Length > 3 ? id[3..] : ""; bool lkw = t.StartsWith("lkw") || t.Contains("truck") || t is "moto" or "krad" or "quad" or "breda" or "tl37" or "508" or "w15" or "lazik" or "sokol";
        return land switch
        {
            "de" => Wueste ? 3 : Jahr <= 1940 ? 1 : 2, "pl" => 4,
            "fr" => lkw ? 6 : t is "s35" or "amd" ? 7 : 5,
            "uk" => !Wueste ? 8 : t is "val" or "churchill" ? 10 : lkw ? 15 : 9,
            "su" => Wueste ? 21 : Jahr >= 1941 && t is "bt7" or "t26s" or "ba10" ? 21 : 0, "us" => Wueste ? 23 : 0,
            "it" => Wueste ? (t is "m13" or "m11" or "l3" or "l3s" or "l3f" ? 12 : 11) : lkw || t.StartsWith("l3") ? 14 : 13, _ => 0
        };
    }
    /// <summary>Geschütze: ruhiger Anstrich in den Grundtönen</summary>
    public static int Geschuetz(string id) => id[..2] switch { "de" => Wueste ? 16 : 2, "pl" => id.StartsWith("pl_uk") ? Wueste ? 15 : 17 : id.StartsWith("pl_fr") ? 18 : 4, "su" => 0, "us" => Wueste ? 23 : 0, "uk" => Wueste ? 15 : 17, "fr" => 18, "it" => Wueste ? 11 : 14, _ => 0 };
    /// <summary>gehört die Farbe zum Lack? Vergleicht den Farbton und merkt sich die Helligkeit gegenüber dem Grundton</summary>
    public static Vector2 Uv(Color c, Color lack)
    {
        if (c.A < 0.99f) return Vector2.Zero; float pp = lack.R * lack.R + lack.G * lack.G + lack.B * lack.B, a = (c.R * lack.R + c.G * lack.G + c.B * lack.B) / pp; if (a < 0.20f || a > 1.7f) return Vector2.Zero; float dr = c.R - a * lack.R, dg = c.G - a * lack.G, db = c.B - a * lack.B, n = MathF.Sqrt((dr * dr + dg * dg + db * db) / pp) / a; return n < 0.055f ? new Vector2(1, Math.Min(a, 1.25f)) : Vector2.Zero;
    }
    /// <summary>allen Teilen eines aufgestellten Fahrzeugs Muster und Ruhelage geben</summary>
    public static void Anlegen(Node3D wurzel, int art, float halb, Node3D? raeder = null)
    {
        float k = 2.7f / Math.Clamp(halb, 1.4f, 3.6f); void Lauf(Node n, Vector3 o, bool einfarbig) { foreach (var c in n.GetChildren()) if (c is Node3D d) { var q = o + d.Position; if (d is GeometryInstance3D gi) { bool rad = n == raeder; gi.SetInstanceShaderParameter("tarn", art + (rad ? Einfarbig : 0)); gi.SetInstanceShaderParameter("lage", new Vector4(q.X, q.Y, q.Z, k)); } Lauf(d, q, einfarbig); } }
        Lauf(wurzel, Vector3.Zero, false);
    }
}
