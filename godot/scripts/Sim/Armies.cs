namespace NationenUndKrieg.Sim;

/// <summary>Land einer Armee. Nation bleibt die Kartenseite (DE links, PL rechts), Country bestimmt, welche Truppen dort kämpfen</summary>
public enum Country { DE, PL, FR, UK, IT, SU, US }

public static class Armies
{
    public static readonly Country[] Left = { Country.DE, Country.IT, Country.SU }, Right = { Country.PL, Country.FR, Country.UK, Country.SU, Country.US };
    public static string Title(this Country a) => a switch { Country.DE => "Deutschland", Country.IT => "Italien", Country.FR => "Frankreich", Country.UK => "Grossbritannien", Country.SU => "Sowjetunion", Country.US => "USA", _ => "Polen" };
    public static string Trait(this Country a) => a switch { Country.DE => "Starke Panzer und Artillerie, weniger Männer", Country.IT => "Viele leichte Geschütze und Handgranaten, schwache Panzer", Country.FR => "Dick gepanzerte Panzer, beste Panzerabwehr, langsam", Country.UK => "Standfeste Infanterie, schnelle und schwere Panzer", Country.SU => "Viele Männer, viele leichte Panzer, ab 1940 T-34 und KW, starke Artillerie", Country.US => "Selbstladegewehre und Halbkettenwagen, viele Fahrzeuge, ab 1942 mit Sherman", _ => "Viele Männer, starke Panzerabwehr" };
    public static string Code(this Country a) => a == Country.UK ? "GB" : a.ToString();
    /// <summary>Männer zu Beginn und Obergrenze der Verstärkung</summary>
    public static double Men(this Country a) => a switch { Country.DE => 255, Country.UK => 265, Country.IT => 285, Country.SU => 320, Country.US => 255, _ => 290 };
    /// <summary>Nachschub der linken Seite, damit die Paarung ungefähr ausgeglichen ist (aus Testgefechten der KI)</summary>
    public static double Supply(Country l, Country r, int year) => (l, r, year) switch
    {
        (Country.DE, Country.PL, 1940) => 1.35, (Country.DE, Country.PL, 1941) => 1.45, (Country.DE, Country.PL, _) => 1.28,
        (Country.DE, Country.FR, 1941) => 1.4, (Country.DE, Country.FR, _) => 1.46, (Country.DE, Country.UK, 1942) => 1.26, (Country.DE, Country.UK, _) => 1.24, (Country.IT, Country.FR, _) => 1.55, (Country.IT, Country.UK, 1941) => 1.52, (Country.IT, Country.UK, 1942) => 1.75, (Country.IT, Country.US, 1942) => 1.55,
        (Country.DE, Country.SU, 1941) => 1.70, (Country.DE, Country.SU, 1942) => 1.42, (Country.DE, Country.US, 1942) => 1.44, (Country.DE, Country.SU, _) => 1.76, (Country.DE, Country.US, _) => 1.74, (Country.IT, Country.US, _) => 1.45, (Country.SU, Country.PL, _) => 1.08, _ => 1.6
    };
    /// <summary>ohne Fluss fehlt der rechten Seite das Hindernis vor der Front; dann bekommt die linke entsprechend weniger</summary>
    public static double Dry(Country l, Country r) => (l, r) switch { (Country.DE, Country.PL) => 0.88, (Country.DE, Country.FR) => 0.88, (Country.DE, Country.UK) => 0.87, (Country.IT, Country.FR) => 0.74, (Country.IT, Country.UK) => 0.70, _ => 0.8 };
    /// <summary>worum es in dieser Paarung geht; erfundene Lagen sind als solche benannt</summary>
    public static string Scene(Country l, Country r, int year) => (l, r, year) switch
    {
        (Country.DE, Country.PL, 1939) => "Polen, September 1939", (Country.DE, Country.PL, 1940) => "Frankreich, Juni 1940", (Country.DE, Country.PL, 1941) => "Übungsgefecht, Herbst 1941",
        (Country.DE, Country.FR, 1939) => "Saaroffensive, September 1939", (Country.DE, Country.FR, 1940) => "Westfeldzug, Mai 1940", (Country.DE, Country.UK, 1940) => "Westfeldzug, Mai 1940", (Country.DE, Country.UK, 1941) => "Nordafrika und Griechenland, 1941",
        (Country.IT, Country.FR, 1940) => "Alpenfront, Juni 1940", (Country.IT, Country.UK, 1940) => "Nordafrika, Ende 1940", (Country.IT, Country.UK, 1941) => "Nordafrika, 1941", (Country.DE, Country.SU, 1941) => "Unternehmen Barbarossa, Sommer 1941", (Country.DE, Country.SU, 1942) => "Ostfront, Sommer 1942", (Country.IT, Country.SU, 1942) => "Italienische 8. Armee am Don, 1942", (Country.DE, Country.UK, 1942) => "Nordafrika, Gazala und El Alamein 1942", (Country.IT, Country.UK, 1942) => "Nordafrika, El Alamein 1942", (Country.DE, Country.FR, 1942) => "Nordafrika, Freie Franzosen bei Bir Hakeim 1942", (Country.IT, Country.FR, 1942) => "Nordafrika, Freie Franzosen bei Bir Hakeim 1942", (Country.DE, Country.US, 1942) => "Nordafrika, Tunesien Ende 1942", (Country.SU, Country.PL, 1939) => "Ostpolen, September 1939", (Country.IT, Country.SU, 1941) => "Italienisches Expeditionskorps in der Ukraine, Herbst 1941", _ => $"Übungsgefecht {year}, erfunden"
    };
    public static string Match(this MapOptions o) => o.Zwei ? $"{o.Left.Title()} und {o.Left2.Title()} gegen {o.Right.Title()} und {o.Right2.Title()}" : $"{o.Left.Title()} gegen {o.Right.Title()} · {Scene(o)}";
    /// <summary>passt der gewählte Boden nicht zur Paarung, ist es ein erfundenes Gefecht</summary>
    public static string Scene(MapOptions o)
    {
        var s = Scene(o.Left, o.Right, o.Year); bool afrika = s.StartsWith("Nordafrika");
        if (o.Ort == Schauplatz.Nordafrika) return afrika ? s.Replace(" und Griechenland", "") : $"Übungsgefecht {o.Year} in Nordafrika, erfunden";
        if (o.Ort == Schauplatz.Ukraine) return o.Left == Country.DE && o.Right == Country.SU && o.Year == 1941 ? "Ukraine, Sommer 1941" : o.Left == Country.DE && o.Right == Country.SU && o.Year == 1942 ? "Charkow und Donbogen, Sommer 1942" : o.Left == Country.SU && o.Right == Country.PL && o.Year == 1939 || o.Left == Country.IT && o.Right == Country.SU && o.Year >= 1941 ? s : $"Übungsgefecht {o.Year} in der Ukraine, erfunden";
        if (o.Left == Country.DE && o.Right == Country.SU && o.Year == 1941) return "Weissrussland, Sommer 1941"; if (o.Left == Country.DE && o.Right == Country.SU && o.Year == 1942) return "Rschew, Sommer 1942"; if (o.Left == Country.IT && o.Right == Country.SU) return $"Übungsgefecht {o.Year} auf der Polenkarte, erfunden";
        return !afrika ? s : o.Left == Country.DE && o.Right == Country.UK && o.Year == 1941 ? "Griechenland, Frühjahr 1941" : $"Übungsgefecht {o.Year} auf der Polenkarte, erfunden";
    }
    /// <summary>Anstrich von Geschützen und Lastwagen nach dem Kürzel der Einheit</summary>
    public static (float r, float g, float b) Paint(string id) => id[..2] switch { "de" => (0.070f, 0.077f, 0.083f), "fr" => (0.088f, 0.098f, 0.052f), "uk" => (0.105f, 0.100f, 0.055f), "su" => (0.064f, 0.080f, 0.036f), "us" => (0.068f, 0.064f, 0.030f), "it" => (0.120f, 0.118f, 0.078f), _ => (0.125f, 0.120f, 0.062f) };
}
