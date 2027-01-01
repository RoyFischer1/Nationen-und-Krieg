using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>Eigenschaften eines Feldgegenstands: Halbmesser, Höhe, Haltbarkeit, Deckung gegen Kugeln und Splitter, Deckungsplätze, Gewicht und Arbeit zum Überfahren</summary>
public readonly record struct Thing(double R, double H, double Hp, double Q, double He, int Places, double Need, double Work, bool Solid, bool Stone = false, bool Soft = false);

/// <summary>Was auf den Feldern, an den Höfen und Wegen herumsteht: jede Art deckt, sperrt oder verbirgt auf ihre Weise</summary>
public static class Things
{
    static readonly Dictionary<string, Thing> all = new()
    {
        ["shock"] = new(0.75, 1.45, 30, 0.80, 0.90, 2, 0.8, 1, false, Soft: true), ["bush"] = new(1.1, 1.5, 60, 0.75, 0.90, 2, 1.5, 7, false, Soft: true), ["stack"] = new(2.1, 3.4, 260, 0.40, 0.50, 8, 5, 85, true), ["wood"] = new(1.5, 1.25, 400, 0.35, 0.45, 4, 5, 95, true), ["stones"] = new(1.1, 0.75, 900, 0.30, 0.40, 4, 8, 150, true, true),
        // neu: liegender Stamm, Baumstumpf, Rübenmiete, Findling, Misthaufen
        ["log"] = new(0.72, 0.62, 260, 0.34, 0.50, 2, 3.5, 24, true), ["stump"] = new(0.45, 0.55, 300, 0.62, 0.75, 2, 6, 55, true), ["mound"] = new(1.0, 1.05, 700, 0.26, 0.28, 2, 3, 40, true), ["boulder"] = new(1.15, 1.25, 1e9, 0.28, 0.38, 4, 90, 1e9, true, true), ["dung"] = new(1.7, 1.05, 500, 0.36, 0.34, 6, 3, 45, true),
        // Hof und Dorf: Leiterwagen, Kisten und Fässer, Ziehbrunnen, Steintrog, Bildstock
        ["cart"] = new(1.35, 1.7, 90, 0.62, 0.80, 4, 2, 14, true), ["crates"] = new(0.85, 1.15, 90, 0.58, 0.75, 4, 2, 11, true), ["well"] = new(0.95, 1.0, 600, 0.32, 0.42, 4, 12, 130, true, true), ["trough"] = new(0.85, 0.72, 500, 0.38, 0.50, 4, 6, 60, true, true), ["shrine"] = new(0.45, 2.4, 260, 0.60, 0.80, 2, 6, 55, true, true),
        // Nordafrika: Sandhügel mit Dornbusch, Tonkrüge, Benzinfässer, Beduinenzelt, Steinmännchen
        ["nebka"] = new(1.35, 0.95, 1200, 0.30, 0.30, 4, 3, 45, true), ["krug"] = new(0.55, 0.85, 25, 0.75, 0.9, 1, 0.8, 3, true), ["fass"] = new(0.75, 0.95, 120, 0.50, 0.7, 3, 2, 14, true), ["zelt"] = new(2.3, 1.7, 40, 0.92, 0.95, 4, 1, 6, true, Soft: true), ["stein"] = new(0.5, 0.95, 500, 0.45, 0.5, 2, 5, 40, true, true),
        // Wahrzeichen und Hinterlassenschaften
        ["saeule"] = new(0.55, 3.8, 900, 0.45, 0.6, 2, 14, 120, true, true), ["tor"] = new(1.9, 6.1, 1600, 0.45, 0.6, 4, 90, 1e9, true, true), ["trommel"] = new(0.85, 0.75, 1500, 0.28, 0.4, 3, 9, 160, true, true), ["stand"] = new(1.6, 2.3, 60, 0.85, 0.95, 3, 1, 6, true, Soft: true), ["mast"] = new(0.35, 6.6, 160, 0.90, 0.97, 1, 3, 20, true), ["wrack"] = new(1.7, 2.0, 1500, 0.35, 0.45, 5, 90, 1e9, true, true), ["rippe"] = new(1.9, 1.2, 1e9, 0.24, 0.35, 5, 90, 1e9, true, true), ["kamel"] = new(1.0, 1.4, 50, 0.7, 0.85, 1, 2, 8, true),
        // Ukraine: Bockwindmühle
        ["muehle"] = new(2.7, 9.5, 1700, 0.30, 0.42, 6, 90, 1e9, true),
        // Moskau: verharschte Schneewehe, hält Splitter und bremst Kugeln
        ["wehe"] = new(1.45, 0.85, 700, 0.46, 0.50, 2, 0.5, 9, false),
        // Stellungen: Sandsackwall und Panzersperren
        ["sack"] = new(0.72, 0.95, 340, 0.26, 0.32, 2, 4, 42, true), ["igel"] = new(0.72, 1.15, 800, 0.78, 0.90, 2, 45, 1e9, true, true),
    };
    static readonly Thing None = new(1, 1, 100, 0.8, 0.9, 2, 8, 150, true);
    public static Thing Of(string k) => all.TryGetValue(k, out var t) ? t : None;
    /// <summary>harte Deckung, hinter der man kniet statt liegt</summary>
    public static bool Hard(string k) => k is "wood" or "stones" or "log" or "stump" or "mound" or "boulder" or "dung" or "well" or "trough" or "sack" or "crates" or "nebka" or "wehe" or "fass" or "stein" or "trommel" or "wrack" or "rippe";
}

public partial class GameMap
{
    /// <summary>zweite Lage Einzelheiten mit eigenem Zufall; die bisherige Karte bleibt darunter unverändert</summary>
    void Clutter(long seed)
    {
        var r = new Rng(seed * 53 + 911); double F() => r.Next() * Math.PI * 2; bool Put(string k, double x, double y, double a, double luft = 0.3, bool ort = false)
        {
            var t = Things.Of(k); if (x < 9 || y < 9 || x > Width - 9 || y > Height - 9) return false; int tt = TerrainAt(x, y); if (GameMap.Speed[0][tt] <= 0 || tt is ROAD or BRIDGE or FORD) return false; if (RoadGap(x, y) < 3.6 + t.R || Flow != null && Flow.Dist(x, y) < 33 + t.R || Hq.Any(h => Hyp(h.X - x, h.Y - y) < 34)) return false;
            if (!ort && !Clearing(x, y, t.R * 0.6)) return false; if (Collide.HousesNear(this, x, y, t.R + 1.5).Any(h => Collide.HouseGap(Houses[h], x, y, t.R + 0.35).g < 0) || Houses.Any(h => h.Doors.Any(d => { var o = h.Out(d.X + d.Nx * 1.4, d.Y + d.Ny * 1.4); return Hyp(o.x - x, o.y - y) < t.R + 1.3; }))) return false;
            foreach (var b in Barriers) { double vx = b.X1 - b.X0, vy = b.Y1 - b.Y0, q = Clamp(((x - b.X0) * vx + (y - b.Y0) * vy) / Or(vx * vx + vy * vy, 1), 0, 1); if (Hyp(x - b.X0 - vx * q, y - b.Y0 - vy * q) < t.R + 0.25) return false; } if (PropsNear(x, y, t.R + luft).Any()) return false; if (Zones.Any(z => Hyp(z.Site.X - x, z.Site.Y - y) < 12)) return false; AddProp(k, x, y, a, t.R, t.H, t.Hp); return true;
        }
        /** mehrere Stücke hintereinander: Stamm, Miete, Sandsackwall */ int Row(string k, double x, double y, double a, int n, double seg, double curve = 0, bool ort = false) { int c = 0; double px = x - Math.Cos(a) * seg * (n - 1) / 2, py = y - Math.Sin(a) * seg * (n - 1) / 2; for (int i = 0; i < n; i++) { double b = a + curve * (i - (n - 1) / 2.0); if (Put(k, px, py, b, -9, ort)) c++; double b2 = a + curve * (i + 0.5 - (n - 1) / 2.0); px += Math.Cos(b2) * seg; py += Math.Sin(b2) * seg; } return c; }
        double area = Width * Height / 1.0e6; if (Steppe) FurnishSteppe(r, (k, x, y, a, l, ort) => Put(k, x, y, a, l, ort)); if (Winter) FurnishMoskau(r, (k, x, y, a, l, ort) => Put(k, x, y, a, l, ort));

        // flache Mulden und Kuppen im offenen Feld: hinter dem Rand liegt eine Gruppe im toten Winkel
        for (int i = 0, n = 0; i < 400 && n < 15 * area; i++) { double x = r.Range(25, Width - 25), y = r.Range(25, Height - 25), R = r.Range(4.5, 8.5); if (!Clearing(x, y, R * 1.3) || Dents.Any(d => Hyp(d.X - x, d.Y - y) < d.Reach + R * 1.8)) continue; AddDent(DK.Crater, x, y, 0, 0, R, r.Range(0.7, 1.15), r.Range(0.05, 0.22)).Old = true; Mulden.Add((x, y, R)); n++; }
        // alte Trichter um die umkämpften Orte
        foreach (var z in Zones) for (int i = 0, n = 0; i < 60 && n < 5; i++) { double a = F(), d = z.R * r.Range(0.75, 1.7), x = z.X + Math.Cos(a) * d, y = z.Y + Math.Sin(a) * d, R = r.Range(1.0, 2.2); if (!Clearing(x, y, R) || Dents.Any(q => Hyp(q.X - x, q.Y - y) < q.Reach + R)) continue; AddDent(DK.Crater, x, y, 0, 0, R, R * 0.42, R * 0.12).Old = true; Mulden.Add((x, y, R)); n++; }
        // Waldränder: umgestürzte Stämme und Stümpfe
        var wald = Trees.Where(t => t.X > 12 && t.Y > 12 && t.X < Width - 12 && t.Y < Height - 12).ToList(); for (int i = 0, n = 0; i < 900 && n < 34 * area && wald.Count > 0; i++) { var t = wald[(int)(r.Next() * wald.Count)]; if (Steppe && TerrainAt(t.X, t.Y) != FOREST) continue; double a = F(), x = t.X + Math.Cos(a) * r.Range(4, 11), y = t.Y + Math.Sin(a) * r.Range(4, 11); if (r.Next() < 0.62) { double b = F(); if (Row("log", x, y, b, 3 + (int)(r.Next() * 2), 1.36) > 0) n++; if (r.Next() < 0.7) Put("stump", x - Math.Cos(b) * 4.2, y - Math.Sin(b) * 4.2, F()); } else if (Put("stump", x, y, F())) n++; }
        // Felder: Rübenmieten am Rain, Findlinge, einzelne Leiterwagen bei den Garben
        for (int i = 0, n = 0; i < 900 && n < 15 * area; i++) { double x = r.Range(20, Width - 20), y = r.Range(20, Height - 20); var f = FieldAt(x, y, out double e); if (f is not (Field.Potato or Field.Plough) || e is < 1.2 or > 3.5 || !Arable(x, y)) continue; if (Row("mound", x, y, -0.357, 4 + (int)(r.Next() * 4), 1.72) > 2) n++; }
        for (int i = 0, n = 0; i < 500 && n < (Steppe ? 6 : 24) * area; i++) { double x = r.Range(20, Width - 20), y = r.Range(20, Height - 20); if (FieldAt(x, y, out double e) != Field.Meadow && e > 2) continue; if (!Put("boulder", x, y, F())) continue; n++; if (r.Next() < 0.45) { double a = F(); Put("boulder", x + Math.Cos(a) * 2.5, y + Math.Sin(a) * 2.5, F(), 0.05); } }
        for (int i = 0, n = 0; i < 700 && n < 9 * area; i++) { double x = r.Range(20, Width - 20), y = r.Range(20, Height - 20); if (FieldAt(x, y, out double e) != Field.Stubble || e < 2.5 || !Arable(x, y)) continue; if (Put("cart", x, y, F())) n++; }
        // Höfe: Misthaufen und Wagen am Stall, Kisten, Trog, Brunnen im Ort
        foreach (var h in Houses.ToList()) { double ca = Math.Cos(h.A), sa = Math.Sin(h.A); (double x, double y) At(double lx, double ly) => (h.X + lx * ca - ly * sa, h.Y + lx * sa + ly * ca); double s1 = r.Next() < 0.5 ? 1 : -1, s2 = r.Next() < 0.5 ? 1 : -1; if (h.Kind == "barn") { var a = At(h.W * 0.32 * s1, (h.H / 2 + 2.6) * s2); if (r.Next() < 0.65) Put("dung", a.x, a.y, h.A, 0.2, true); var b = At(-h.W * 0.30 * s1, (h.H / 2 + 3.0) * s2); if (r.Next() < 0.5) Put("cart", b.x, b.y, h.A + r.Range(-0.4, 0.4), 0.2, true); } else if (h.Kind == "house") { var a = At((h.W / 2 + 1.6) * s1, h.H * 0.2 * s2); double q = r.Next(); if (q < 0.34) Put("crates", a.x, a.y, h.A + r.Range(-0.3, 0.3), 0.2, true); else if (q < 0.5) Put("trough", a.x, a.y, h.A + Math.PI / 2, 0.2, true); } }
        foreach (var z in Zones) for (int i = 0, n = 0; i < 80 && n < 2; i++) { double a = F(), d = z.R * r.Range(0.15, 0.8); double wx = z.X + Math.Cos(a) * d, wy = z.Y + Math.Sin(a) * d; if (Props.Any(q => q.Kind == "well" && Hyp(q.X - wx, q.Y - wy) < 45) || Barriers.Any(b => { double vx = b.X1 - b.X0, vy = b.Y1 - b.Y0, t = Clamp(((wx - b.X0) * vx + (wy - b.Y0) * vy) / Math.Max(vx * vx + vy * vy, 1e-6), 0, 1); return Hyp(wx - b.X0 - vx * t, wy - b.Y0 - vy * t) < 5.5; })) continue; if (Put("well", wx, wy, F(), 0.8, true)) n++; }
        // Bildstöcke an den Wegen ausserorts
        if (!Steppe && !Winter) foreach (var rd in Roads) for (int i = 0, n = 0; i < 30 && n < 2 && rd.Count > 1; i++) { int k = (int)(r.Next() * (rd.Count - 1)); Pt p = rd[k], q = rd[k + 1]; double t = r.Next(), an = Math.Atan2(q.Y - p.Y, q.X - p.X), sd = r.Next() < 0.5 ? 1 : -1, x = p.X + (q.X - p.X) * t - Math.Sin(an) * 4.6 * sd, y = p.Y + (q.Y - p.Y) * t + Math.Cos(an) * 4.6 * sd; if (Put("shrine", x, y, an - sd * Math.PI / 2, 0.3, true)) n++; }
        // Feldstellungen vor den Orten: Sandsackbogen nach Westen und Osten, davor Draht, daneben Panzersperren an der Strasse
        foreach (var z in Zones) foreach (int side in new[] { -1, 1 })
        {
            for (int i = 0; i < 40; i++) { double a = (side < 0 ? Math.PI : 0) + r.Range(-0.8, 0.8), d = z.R * r.Range(0.85, 1.25), x = z.X + Math.Cos(a) * d, y = z.Y + Math.Sin(a) * d; if (!Clearing(x, y, 3.5)) continue; if (Row("sack", x, y, a + Math.PI / 2, 5, 1.34, 0.34) < 3) continue; for (int w0 = 0; w0 < 2; w0++) { double dx = x + Math.Cos(a) * (13 + w0 * 4), dy = y + Math.Sin(a) * (13 + w0 * 4), off = r.Range(-7, 7), L = r.Range(4, 7); Wire(dx - Math.Sin(a) * (off - L), dy + Math.Cos(a) * (off - L), dx - Math.Sin(a) * (off + L), dy + Math.Cos(a) * (off + L)); } break; }
        }
        Masten((k, x, y, a, l) => Put(k, x, y, a, l, true)); for (int i = 0, n = 0; i < 300 && n < 5 * area; i++) { double x = r.Range(30, Width - 30), y = r.Range(30, Height - 30); if (RoadGap(x, y) > 16 || !Put("wrack", x, y, F(), 0.6)) continue; n++; }
        foreach (var rd in Roads) for (int i = 0, n = 0; i < 40 && n < 2 && rd.Count > 1; i++) { int k = (int)(r.Next() * (rd.Count - 1)); Pt p = rd[k], q = rd[k + 1]; double t = r.Next(), an = Math.Atan2(q.Y - p.Y, q.X - p.X), x = p.X + (q.X - p.X) * t, y = p.Y + (q.Y - p.Y) * t; if (!Zones.Any(z => Hyp(z.X - x, z.Y - y) is var e && e > z.R * 0.9 && e < z.R * 1.7)) continue; int c = 0; foreach (int sd in new[] { -1, 1 }) for (int j = 0; j < 3; j++) if (Put("igel", x - Math.Sin(an) * sd * (6.4 + j * 2.1) + Math.Cos(an) * (j % 2) * 1.2, y + Math.Cos(an) * sd * (6.4 + j * 2.1) + Math.Sin(an) * (j % 2) * 1.2, F(), 0.1, true)) c++; if (c > 1) n++; }
    }
    /// <summary>Polen: Kopfweiden in Reihen an Wegen und Gräben, eine Bockwindmühle auf der Höhe; eigener Zufall. Conifer ausserhalb des Waldes = Kopfweide</summary>
    void Weiden(long seed)
    {
        if (Dry || Steppe || Winter) return; var r = new Rng(seed * 71 + 313); foreach (var rd in Roads) { double acc = 0; int reihe = 0; for (int i = 0; i + 1 < rd.Count; i++) { Pt a = rd[i], b = rd[i + 1]; double L = Hyp(b.X - a.X, b.Y - a.Y), an = Math.Atan2(b.Y - a.Y, b.X - a.X); for (double d = 0; d < L; d += 7.5) { acc += 7.5; if (FHash((int)(acc / 60), (int)(rd[0].X + rd[0].Y) + 3) > 0.26) continue; int sd = FHash((int)(acc / 60), 17) < 0.5 ? 1 : -1; double o = 8.4 + r.Range(-0.4, 0.4), x = a.X + Math.Cos(an) * d - Math.Sin(an) * o * sd, y = a.Y + Math.Sin(an) * d + Math.Cos(an) * o * sd; if (r.Next() < 0.12 || TerrainAt(x, y) != OPEN || !Clearing(x, y, 1.2) || PropsNear(x, y, 1.2).Any() || Trees.Any(t => Hyp(t.X - x, t.Y - y) < 4)) continue; Trees.Add(new Tree { X = x, Y = y, R = 2.0 + r.Next() * 0.7, Conifer = true }); reihe++; } } }
        int n = 0; foreach (var z in Zones) { if (n >= (Zones.Count > 5 ? 2 : 1)) break; double bx = 0, by = 0, hoch = -1e9; for (int i = 0; i < 50; i++) { double a = r.Next() * Math.PI * 2, d = z.R * r.Range(1.05, 1.6), x = z.X + Math.Cos(a) * d, y = z.Y + Math.Sin(a) * d; if (!Clearing(x, y, 6) || RoadGap(x, y) < 12 || PropsNear(x, y, 5).Any() || Trees.Any(t => Hyp(t.X - x, t.Y - y) < 11)) continue; double e = ElevAt(x, y); if (e > hoch) { hoch = e; bx = x; by = y; } } if (hoch < -1e8) continue; var t0 = Things.Of("muehle"); AddProp("muehle", bx, by, r.Range(2.6, 3.7), t0.R, t0.H, t0.Hp); n++; }
    }
    /// <summary>Telegrafenleitung längs der Hauptstrasse</summary>
    void Masten(Func<string, double, double, double, double, bool> put)
    {
        var rd = Roads.OrderByDescending(q => { double l = 0; for (int i = 0; i + 1 < q.Count; i++) l += Hyp(q[i + 1].X - q[i].X, q[i + 1].Y - q[i].Y); return l; }).FirstOrDefault(); if (rd == null) return; double rest = 18; for (int i = 0; i + 1 < rd.Count; i++) { Pt a = rd[i], b = rd[i + 1]; double L = Hyp(b.X - a.X, b.Y - a.Y), an = Math.Atan2(b.Y - a.Y, b.X - a.X); while (rest < L) { double x = a.X + (b.X - a.X) * rest / L, y = a.Y + (b.Y - a.Y) * rest / L; foreach (double o in new[] { 5.2, 6.2, 7.4 }) if (put("mast", x - Math.Sin(an) * o, y + Math.Cos(an) * o, an, 0.2)) break; rest += 38; } rest -= L; }
    }
    /// <summary>Mulden und alte Trichter: Lage und Halbmesser, für die Deckungsplätze</summary>
    public readonly List<(double x, double y, double r)> Mulden = new();
    /// <summary>Drahthindernis, sofern Platz ist</summary>
    void Wire(double x0, double y0, double x1, double y1) { double L = Hyp(x1 - x0, y1 - y0); int n = Math.Max(2, (int)(L / 1.5)); for (int i = 0; i <= n; i++) { double x = x0 + (x1 - x0) * i / n, y = y0 + (y1 - y0) * i / n; if (!Clearing(x, y, 1.2) || PropsNear(x, y, 0.8).Any()) return; } Barriers.Add(new Barrier { X0 = x0, Y0 = y0, X1 = x1, Y1 = y1, Kind = "wire" }); }
}
