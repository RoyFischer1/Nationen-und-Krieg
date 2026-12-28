using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Grabensystem der Pioniere: gezackter Kampfgraben mit Schulterwehren, MG-Nester an den Enden, Verbindungsgraben nach hinten und ein gedeckter Unterstand.
/// Die Pioniere graben Stück um Stück; jede andere Truppe kann die fertigen Teile besetzen.
/// </summary>
public partial class World
{
    public enum TW { Trench, Nest, Shelter }
    public struct TrenchPiece { public double X, Y, A, F; public TW Kind; }
    public const double SystemMax = 48;
    /// <summary>Plan für eine Linie von a nach b; die Rückseite zeigt zum eigenen Hauptquartier</summary>
    public List<TrenchPiece> PlanTrenches(Nation side, double ax, double ay, double bx, double by, int groups = 1)
    {
        var o = new List<TrenchPiece>(); double L = Hyp(bx - ax, by - ay); if (L < 8) return o; double ux = (bx - ax) / L, uy = (by - ay) / L; L = Math.Min(L, SystemMax * Math.Max(1, groups)); double nx = -uy, ny = ux; var hq = Hq(side); if ((hq.X - ax) * nx + (hq.Y - ay) * ny < 0) { nx = -nx; ny = -ny; }
        (double x, double y) P(double s, double r) => (ax + ux * s + nx * r, ay + uy * s + ny * r); double fa = Math.Atan2(-ny, -nx); void Run((double x, double y) p, (double x, double y) q, bool front = false) { double d = Hyp(q.x - p.x, q.y - p.y), a = Math.Atan2(q.y - p.y, q.x - p.x); int n = Math.Max(1, (int)Math.Round(d / 3)); for (int i = 0; i < n; i++) { double t = (i + 0.5) / n; double x = p.x + (q.x - p.x) * t, y = p.y + (q.y - p.y) * t; if (Diggable(x, y)) o.Add(new TrenchPiece { X = x, Y = y, A = a, F = front ? fa : double.NaN }); } }
        // Kampfgraben: Feuerstände vorn, dazwischen zurückgesetzte Schulterwehren gegen Längsfeuer und Splitter
        int bays = Math.Max(1, (int)Math.Round((L + 3) / 12)); double w = (L - (bays - 1) * 3.0) / bays, s0 = 0; for (int i = 0; i < bays; i++) { Run(P(s0, 0), P(s0 + w, 0), true); if (i < bays - 1) { Run(P(s0 + w, 0.2), P(s0 + w + 0.8, 3.2)); Run(P(s0 + w + 0.8, 3.2), P(s0 + w + 2.2, 3.2)); Run(P(s0 + w + 2.2, 3.2), P(s0 + w + 3, 0.2)); } s0 += w + 3; }
        foreach (double e in new[] { -1.6, L + 1.6 }) { var p = P(e, -1.2); if (Diggable(p.x, p.y)) o.Add(new TrenchPiece { X = p.x, Y = p.y, A = Math.Atan2(uy, ux), F = fa, Kind = TW.Nest }); }
        // Verbindungsgraben im Zickzack zum Unterstand
        double m = bays % 2 == 0 ? w * (bays / 2) + 3 * (bays / 2) - 1.5 : L / 2; double r0 = bays % 2 == 0 ? 3.2 : 0.2; var k0 = P(m, r0); int zz = L > 20 ? 4 : 2; for (int i = 1; i <= zz; i++) { var k1 = P(m + (i % 2 == 1 ? 2.2 : -2.2), r0 + i * 4.6); Run(k0, k1); k0 = k1; } var sh = (k0.x + nx * 1.2, k0.y + ny * 1.2); if (Diggable(sh.Item1, sh.Item2)) o.Add(new TrenchPiece { X = sh.Item1, Y = sh.Item2, A = Math.Atan2(uy, ux), F = fa, Kind = TW.Shelter }); return o;
    }
    bool Diggable(double x, double y) { if (x < 6 || y < 6 || x > Map.Width - 6 || y > Map.Height - 6) return false; int t = Map.TerrainAt(x, y); return GameMap.Speed[0][t] > 0 && t is not (GameMap.ROAD or GameMap.BRIDGE or GameMap.FORD) && (Map.Flow == null || Map.Flow.Dist(x, y) > 34) && Collide.HousesNear(Map, x, y, 2.5).All(k => Collide.HouseGap(Map.Houses[k], x, y, 1.2).g > 0); }
    public bool OrderTrenchSystem(IEnumerable<Unit> units, double ax, double ay, double bx, double by)
    {
        var eng = units.Where(u => IsEngineer(u) && u.State != US.Routed && !u.Dead).ToList(); if (eng.Count == 0) return false; var plan = PlanTrenches(eng[0].Side, ax, ay, bx, by, eng.Count); if (plan.Count < 3) return false; var ids = new List<int>(); foreach (var p in plan) { int i = AddWork(p.X, p.Y, true, p.A, eng[0].Id); Works[i].Kind = p.Kind; Works[i].F = p.F; ids.Add(i); }
        // jede Gruppe beginnt an ihrem Abschnitt und hilft danach bei den übrigen
        for (int k = 0; k < eng.Count; k++) { var u = eng[k]; var own = ids.Skip(k * ids.Count / eng.Count).Concat(ids.Take(k * ids.Count / eng.Count)).ToList(); var first = Works[own[Math.Min(own.Count - 1, 3)]]; ClearExtras(u); u.Order = OT.Move; SetPath(u, first.X, first.Y); u.Dig = new DigJob { Trench = true, Works = own }; } return true;
    }
    /// <summary>so nah oder so heftig, dass man die Schaufel wegwirft</summary>
    public bool DigDanger(Unit u) { if (u.State != US.Ok || u.Supp > 34) return true; if (Time - u.LastShotAt > 6 && !u.Weapons.Any(q => q.Target >= 0)) return false; foreach (var e in Units) if (e.Side != u.Side && !e.Dead && e.Visible[(int)u.Side] && Hyp(e.X - u.X, e.Y - u.Y) < (e.Armored ? 70 : 60)) return true; return false; }
    /// <summary>Anteil fertiger Arbeit am laufenden Auftrag</summary>
    public double DigShare(Unit u) => u.Dig is { Trench: true } d && d.Works.Count > 0 ? d.Works.Average(i => Math.Min(1, Works[i].Progress)) : -1;
}
