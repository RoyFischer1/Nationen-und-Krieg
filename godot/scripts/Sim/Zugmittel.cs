using System.Collections.Generic;

namespace NationenUndKrieg.Sim;

/// <summary>Welche Zugmaschine zieht welches Geschütz, und wo sitzen Kupplung und Bug (m ab Fahrzeugmitte, wie im Modell)</summary>
public static class Zugmittel
{
    /// <summary>In der Wüste gab es keine Gespanne: dort zieht jede Armee ihre Geschütze mit Motor</summary>
    public static bool Motor(UnitDef d, Schauplatz ort) => d.Drive.Team == "truck" || d.Drive.Team != null && ort == Schauplatz.Nordafrika;
    public static double Tempo(UnitDef d, bool motor) => motor && d.Drive.Team != "truck" ? d.Tons > 2 ? 5 : d.Tons > 1.3 ? 6 : 6.5 : d.Drive.TowSpeed ?? d.Speed;
    /// <summary>nach Land und Gewicht des Geschützes</summary>
    public static string Name(UnitDef d, bool de, int year) => d.Country switch { Country.FR => d.Tons > 2 ? "fr_lkw_offen" : "fr_w15", Country.UK => "uk_quad", Country.IT => d.Tons > 2 ? "it_breda" : "it_tl37", Country.SU => d.Tons > 2.2 ? "su_stz5" : d.Tons > 1.3 ? "su_lkw_offen" : "su_t20", Country.US => d.Tons > 1.0 ? "us_lkw_offen" : "us_dodge", _ => null } is { } tr ? tr : de ? d.Tons > 4 ? "de_sdkfz7" : d.Tons > 1.4 ? "de_sdkfz11" : "de_sdkfz10" : d.Tons > 2 && year == 1939 ? "pl_c4p" : "pl_lkw_offen";
    static readonly Dictionary<string, (double, double)> masse = new()
    {
        ["de_sdkfz7"] = (3.58, 3.40), ["de_sdkfz10"] = (2.53, 2.35), ["de_sdkfz11"] = (2.93, 2.75), ["fr_w15"] = (2.40, 1.98), ["fr_lkw_offen"] = (3.12, 3.02), ["it_breda"] = (2.80, 2.72), ["it_tl37"] = (2.16, 1.90), ["pl_c4p"] = (2.86, 2.62),
        ["su_stz5"] = (2.14, 2.16), ["su_t20"] = (1.90, 1.80), ["su_lkw_offen"] = (3.19, 2.94), ["uk_quad"] = (2.22, 2.02), ["us_dodge"] = (2.24, 2.10), ["us_lkw_offen"] = (3.35, 3.22)
    };
    public static (double hinten, double vorn) Masse(string id) => masse.TryGetValue(id, out var m) ? m : (3.15, 3.0);
    /// <summary>Kreuzlafetten hängen an einer Deichsel, die vor den Ausleger ragt; bei allen anderen sitzt die Öse am Holmende</summary>
    public static double Deichsel(UnitDef d) => d.Drive.Arc >= 3 ? 0.9 : 0;
}
