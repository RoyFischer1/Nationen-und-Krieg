using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Ein- und Aussteigen Mann für Mann. Zum Aufsitzen geht jeder an die Ladeklappe oder an die Bordwand, wartet, bis Platz ist, und steigt auf seinen Sitz;
/// zum Absitzen springt einer nach dem anderen ab und läuft auf seinen Platz in der Gruppe. Solange jemand klettert, bleibt das Fahrzeug stehen.
/// </summary>
public partial class World
{
    /// <summary>Lastwagen besteigt man über die Ladeklappe hinten, offene Zugkraftwagen, Geländewagen und Schützenpanzer über die Bordwand</summary>
    static bool Heckklappe(UnitDef d) => d.Id.EndsWith("lkw") || d.Id is "su_gaz";
    /// <summary>klettert der Mann gerade auf ein Fahrzeug oder hinunter?</summary>
    public static bool Steigt(Soldier s) => s.Climbing && s.ClimbK is "auf" or "ab";
    static (double x, double y) Ort(double X, double Y, double h, double f, double s) => (X + Math.Cos(h) * f - Math.Sin(h) * s, Y + Math.Sin(h) * f + Math.Cos(h) * s);
    /// <summary>Standplatz neben dem Fahrzeug, von dem aus Sitz k bestiegen wird</summary>
    (double x, double y) Tritt(Unit c, int k, double seite)
    {
        double hl = (c.Def.Look.Len ?? 4.5) / 2, hw = (c.Def.Look.Wid ?? 2) / 2; if (Heckklappe(c.Def)) return Ort(c.X, c.Y, c.Heading, -hl - 0.75, seite * 0.5);
        int n = Math.Max(1, (c.Def.Seats + 1) / 2); return Ort(c.X, c.Y, c.Heading, hl * (0.15 - 0.85 * (k / 2 % n) / Math.Max(1, n - 1.0)), seite * (hw + 0.7));
    }
    /// <summary>Abstand eines Punktes zum Fahrzeug (negativ = innerhalb)</summary>
    public static double Abstand(Unit c, double x, double y) { double ca = Math.Cos(c.Heading), sa = Math.Sin(c.Heading), f = (x - c.X) * ca + (y - c.Y) * sa, q = -(x - c.X) * sa + (y - c.Y) * ca; return Math.Max(Math.Abs(f) - (c.Def.Look.Len ?? 4.5) / 2, Math.Abs(q) - (c.Def.Look.Wid ?? 2) / 2); }
    int FreierPlatz(Unit c) { var weg = new HashSet<int>(); foreach (var q in c.Load) foreach (var s in q.Men) weg.Add(s.Platz); foreach (var u in Units) if (u.MountId == c.Id) foreach (var s in u.Men) if (s.Wagen == c.Id) weg.Add(s.Platz); int k = 0; while (weg.Contains(k)) k++; return k; }
    /// <summary>Weg des Mannes zum Fahrzeug; an der Klappe beginnt er zu steigen</summary>
    bool ZumWagen(Unit u, Soldier s, out double x, out double y)
    {
        x = s.X; y = s.Y; if (Get(u.MountId) is not { Dead: false } c) return false; if (s.Wagen != c.Id) { s.Platz = FreierPlatz(c); s.Wagen = c.Id; }
        double ca = Math.Cos(c.Heading), sa = Math.Sin(c.Heading), f = (s.X - c.X) * ca + (s.Y - c.Y) * sa, q = -(s.X - c.X) * sa + (s.Y - c.Y) * ca, hl = (c.Def.Look.Len ?? 4.5) / 2, hw = (c.Def.Look.Wid ?? 2) / 2; bool heck = Heckklappe(c.Def); double sd = heck ? s.Platz % 2 == 0 ? 1 : -1 : Math.Abs(q) > 0.4 ? Math.Sign(q) : s.Platz % 2 == 0 ? 1 : -1;
        (x, y) = Tritt(c, s.Platz, sd); int t = sd > 0 ? 1 : 0; double d = Hyp(x - s.X, y - s.Y);
        if (d < 0.95) { if (Time < c.Tritt[t]) { (x, y) = (s.X, s.Y); s.Face = Math.Atan2(c.Y - s.Y, c.X - s.X); return true; } c.Tritt[t] = Time + 0.55; s.ClimbK = "auf"; s.ClimbDur = (heck ? 2.0 : 1.7) * (1.1 - 0.2 * s.Stam) * s.Pace; s.ClimbT = 0; (s.ClX0, s.ClY0) = (s.X, s.Y); (s.ClX1, s.ClY1) = (c.X, c.Y); s.Face = heck ? c.Heading : c.Heading - sd * Math.PI / 2; s.Prone = s.Kneel = false; s.Sp = 0; Men.Free(this, s); return true; }
        // nicht quer durch den Wagen: erst an die Ecke
        double ys = q >= 0 ? 1 : -1; if (heck && f > -hl - 0.3) (x, y) = f > hl + 0.2 && Math.Abs(q) < hw + 0.5 ? Ort(c.X, c.Y, c.Heading, hl + 0.5, ys * (hw + 0.9)) : Ort(c.X, c.Y, c.Heading, -hl - 0.7, ys * (hw + 0.9)); else if (!heck && Math.Abs(f) > hl && Math.Abs(q) < hw + 0.4) (x, y) = Ort(c.X, c.Y, c.Heading, Math.Sign(f) * (hl + 0.3), sd * (hw + 0.9));
        return true;
    }
    /// <summary>sitzen alle? Wer nach langer Zeit noch draussen steht, wird hereingezogen</summary>
    bool AlleDrin(Unit u, Unit c) { bool alle = true; foreach (var s in u.Men) if (Men.Able(s) && !(s.Riding && s.Wagen == c.Id)) alle = false; return alle || u.MountT > 20; }
    /// <summary>die Männer verlassen das Fahrzeug der Reihe nach</summary>
    void Aussteigen(Unit u, Unit c)
    {
        int n = 0; double lang = 0; bool heck = Heckklappe(c.Def); var fit = u.Men.Where(s => Men.Able(s) && s.Wagen == c.Id && (s.Riding || Steigt(s))).OrderByDescending(s => heck ? s.Platz : -s.Platz).ToList();
        foreach (var s in fit)
        {
            double sd = s.Platz % 2 == 0 ? 1 : -1; var (x, y) = Tritt(c, s.Platz, sd); if (!Free(x, y)) { var (x2, y2) = Tritt(c, s.Platz, -sd); (x, y) = Free(x2, y2) ? (x2, y2) : (u.X, u.Y); }
            s.Riding = false; s.X = s.PX = c.X; s.Y = s.PY = c.Y; s.ClimbK = "ab"; s.ClimbDur = (heck ? 1.75 : 1.35) * s.Pace; s.ClimbT = -(0.25 + (n / 2) * (heck ? 0.62 : 0.42) + (n % 2) * 0.2 + 0.12 * s.Nerve); s.ClX0 = c.X; s.ClY0 = c.Y; s.ClX1 = x; s.ClY1 = y; s.Face = heck ? c.Heading + Math.PI : Math.Atan2(y - c.Y, x - c.X); s.Moving = true; s.Prone = s.Kneel = false; s.Sp = 0; lang = Math.Max(lang, s.ClimbDur - s.ClimbT); n++;
        }
        if (n > 0) c.HaltUntil = Math.Max(c.HaltUntil, Time + lang - 0.3);
    }
    /// <summary>Bedienung am eigenen Zugmittel: aufsitzen von der Seite</summary>
    void AufZug(Unit u, Soldier s, int i) { var t = u.Tow!; var z = SeatOf(t, i); s.Wagen = -1; s.Platz = i; s.ClimbK = "auf"; s.ClimbDur = 1.6 * s.Pace; s.ClimbT = 0; s.ClX0 = s.X; s.ClY0 = s.Y; s.ClX1 = z.x; s.ClY1 = z.y; s.Face = Math.Atan2(z.y - s.Y, z.x - s.X); s.Prone = s.Kneel = false; s.Sp = 0; s.Moving = true; }
    void VomZug(Unit u)
    {
        var t = u.Tow!; int n = 0; for (int i = 0; i < u.Men.Count; i++)
        {
            var s = u.Men[i]; if (!s.Riding || s.Wagen > 0) continue; s.Riding = false; if (s.State != SS.Ok) continue; var z = SeatOf(t, i); double sd = z.side >= 0 ? 1 : -1, b = t.Truck ? -0.9 - i / 2 * 0.75 : z.fwd; var (x, y) = Ort(t.X, t.Y, t.H, b, sd * 1.75); s.X = s.PX = z.x; s.Y = s.PY = z.y;
            s.Wagen = -1; s.Platz = i; s.ClimbK = "ab"; s.ClimbDur = 1.3 * s.Pace; s.ClimbT = -(0.1 + n / 2 * 0.35 + n % 2 * 0.15); s.ClX0 = z.x; s.ClY0 = z.y; s.ClX1 = x; s.ClY1 = y; s.Face = Math.Atan2(y - z.y, x - z.x); s.Moving = true; s.Prone = s.Kneel = false; s.Sp = 0; n++;
        }
    }
}
