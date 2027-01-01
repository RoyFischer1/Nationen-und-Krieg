using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

public enum DK { Crater, Hole, Trench, Ditch, Pit }
/// <summary>Vertiefung im Boden: Trichter, Schützenloch, Grabenstück oder Strassengraben. L = halbe Länge, R = halbe Breite bzw. Radius</summary>
public class Dent { public double X, Y, A, L, R, D, Rim; public DK Kind; public int Id; public bool Old; public double Reach => Kind == DK.Crater ? R * 1.75 : Hyp(L, 0) + R + 1.3; }
/// <summary>Ding auf dem Feld, das deckt oder die Sicht nimmt</summary>
public class Prop { public double X, Y, A, R, H; public string Kind = ""; public bool Gone; public double Hp = 100; }
public enum Field { Meadow, Plough, Stubble, Potato, Tall, Weizen, Sonne }

/// <summary>Alles, was die 3D-Fassung auf der Karte zusätzlich kennt: Bodenvertiefungen, Bewuchs, Feldgegenstände</summary>
public partial class GameMap
{
    public readonly List<Dent> Dents = new(); readonly Dictionary<int, List<Dent>> dentGrid = new(); public int DentRev; public readonly List<Dent> DentNew = new(); const double DC = 6; int dentId;
    static int DKey(double x, double y) => (int)Math.Floor(x / DC) * 4096 + (int)Math.Floor(y / DC);
    public Dent AddDent(DK k, double x, double y, double a, double l, double r, double d, double rim) { var q = new Dent { Kind = k, X = x, Y = y, A = a, L = l, R = r, D = d, Rim = rim, Id = ++dentId }; Dents.Add(q); double e = q.Reach; for (int i = (int)Math.Floor((x - e) / DC); i <= (int)Math.Floor((x + e) / DC); i++) for (int j = (int)Math.Floor((y - e) / DC); j <= (int)Math.Floor((y + e) / DC); j++) { int key = i * 4096 + j; if (!dentGrid.TryGetValue(key, out var g)) dentGrid[key] = g = new(); g.Add(q); } Touch(q); return q; }
    public void Touch(Dent q) { DentRev++; if (!DentNew.Contains(q)) DentNew.Add(q); }
    public void RemoveDent(Dent q) { Dents.Remove(q); foreach (var g in dentGrid.Values) g.Remove(q); Touch(q); }
    static double SS(double a, double b, double x) { double t = Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    /// <summary>Höhe einer Vertiefung an einer Stelle: negativ im Loch, positiv auf dem Aufwurf</summary>
    static double One(Dent q, double x, double y)
    {
        double dx = x - q.X, dy = y - q.Y; if (q.Kind == DK.Crater)
        {
            double d = Hyp(dx, dy); if (d > q.R * 1.75) return 0; double an = Math.Atan2(dy, dx), w = 1 + 0.10 * Math.Sin(an * 3 + q.Id) + 0.07 * Math.Sin(an * 7 + q.Id * 2.3), t = d / (q.R * w); if (t < 1) return -q.D * (1 - t * t) * (1 - 0.15 * t) + q.Rim * SS(0.72, 1, t); return q.Rim * (1 - SS(1, 1.7, t)) * (1 + 0.3 * Math.Sin(an * 5 + q.Id));
        }
        if (q.Kind == DK.Pit)
        {
            // Geschützstellung: ebener Boden, steiler Rand, Erdwall; hinten offen als Ausfahrt
            double d = Hyp(dx, dy), t = d / q.R; if (d > q.R + 1.5) return 0; double back = SS(0.75, 0.97, -(dx * Math.Cos(q.A) + dy * Math.Sin(q.A)) / Math.Max(d, 0.01)); if (t < 1) return -q.D * (1 - SS(0.80 - 0.45 * back, 1, t)) + q.Rim * (1 - back) * SS(0.88, 1, t); double k0 = (d - q.R) / 1.5; return q.Rim * (1 - back) * (k0 < 0.25 ? 1 : 1 - SS(0.25, 1, k0)) * (0.9 + 0.12 * Math.Sin(Math.Atan2(dy, dx) * 9 + q.Id));
        }
        double c = Math.Cos(q.A), s = Math.Sin(q.A), u = Math.Abs(dx * c + dy * s), v = Math.Abs(-dx * s + dy * c), du = Math.Max(0, u - q.L), dd = Hyp(du, v);
        if (q.Kind == DK.Ditch) { double t = dd / q.R; return t >= 1.15 ? 0 : -q.D * (1 - SS(0.15, 1.15, t)); }
        if (dd > q.R + 1.25) return 0; double wall = q.R - 0.12; if (dd < q.R + 0.12) return -q.D + (q.D + q.Rim * 0.55) * SS(wall - 0.12, q.R + 0.12, dd); double k = (dd - q.R - 0.12) / 1.13; return q.Rim * (k < 0.3 ? 0.55 + 0.45 * SS(0, 0.3, k) : 1 - SS(0.3, 1, k)) * (0.85 + 0.25 * Math.Sin(u * 4 + q.Id));
    }
    /// <summary>Gräben, Löcher und Unterstände gelten zusammen als ein Hohlraum: Abstand zur gemeinsamen Wand (negativ = drinnen). Darum gehen Stücke, Ecken und Einmündungen glatt ineinander über</summary>
    static double Wall(List<Dent> g, double x, double y, out double depth, out double rim)
    {
        double sd = 9, w = 0; depth = rim = 0; foreach (var q in g)
        {
            if (q.Kind is not (DK.Trench or DK.Hole)) continue; double dx = x - q.X, dy = y - q.Y, c = Math.Cos(q.A), s = Math.Sin(q.A), u = Math.Max(0, Math.Abs(dx * c + dy * s) - q.L), v = -dx * s + dy * c, d = Math.Sqrt(u * u + v * v) - q.R; if (d > 1.5) continue;
            double k = System.Math.Exp(-9 * Math.Max(d, -0.6)); depth += q.D * k; rim += q.Rim * k; w += k; const double K = 0.20; double h = Math.Max(K - Math.Abs(sd - d), 0) / K; sd = Math.Min(sd, d) - h * h * K * 0.25;
        }
        if (w > 0) { depth /= w; rim /= w; } return sd;
    }
    static double Profile(double sd, double D, double rim, double x, double y)
    {
        if (sd <= -0.07) return -D; if (sd >= 1.25) return 0; double r = rim * (1 + 0.10 * Math.Sin(x * 1.7) * Math.Sin(y * 1.9 + 1)); if (sd < 0.05) return -D + (D + r * 0.55) * (sd + 0.07) / 0.12; if (sd < 0.30) return r * (0.55 + 0.45 * SS(0.05, 0.30, sd)); return sd < 0.55 ? r : r * (1 - SS(0.55, 1.25, sd));
    }
    public double DentAt(double x, double y)
    {
        if (Dents.Count == 0 || !dentGrid.TryGetValue(DKey(x, y), out var g)) return 0; double lo = 0, hi = 0; bool tr = false; foreach (var q in g) { if (q.Kind is DK.Trench or DK.Hole) { tr = true; continue; } double h = One(q, x, y); if (h < lo) lo = h; else if (h > hi) hi = h; }
        if (tr) { double sd = Wall(g, x, y, out double D, out double rim); if (sd < 1.25) { double h = Profile(sd, D, rim, x, y); if (h < lo) lo = h; else if (h > hi) hi = h; if (sd > 0.05 && lo > -0.05) return hi; } } return lo < -0.05 ? lo : lo + hi;
    }
    /// <summary>liegt die Stelle an einem Graben? dort ist das Bodennetz feiner</summary>
    public bool NearTrench(double x, double y, double r) { if (Dents.Count == 0 || !dentGrid.TryGetValue(DKey(x, y), out var g)) return false; foreach (var q in g) if (q.Kind is DK.Trench or DK.Hole) { double c = Math.Cos(q.A), s = Math.Sin(q.A), dx = x - q.X, dy = y - q.Y, u = Math.Max(0, Math.Abs(dx * c + dy * s) - q.L), v = -dx * s + dy * c; if (Math.Sqrt(u * u + v * v) < q.R + r) return true; } return false; }
    /// <summary>nur was Räder und Ketten spüren: Trichter und Strassengräben, gedämpft</summary>
    public double RollAt(double x, double y) { if (Dents.Count == 0 || !dentGrid.TryGetValue(DKey(x, y), out var g)) return 0; double lo = 0; foreach (var q in g) { double h = One(q, x, y); lo = Math.Min(lo, q.Kind == DK.Pit ? h : q.Kind == DK.Crater ? h * 0.75 : q.Kind == DK.Ditch ? h * 0.8 : h * 0.12); } return lo; }
    public Dent? DentUnder(double x, double y, double deep = -0.25) { if (Dents.Count == 0 || !dentGrid.TryGetValue(DKey(x, y), out var g)) return null; Dent? b = null; double lo = deep; foreach (var q in g) { double h = One(q, x, y); if (h < lo) { lo = h; b = q; } } return b; }
    /// <summary>alte Mulden und Trichter sind überwachsen, solange nichts Frisches darin liegt</summary>
    public bool Overgrown(double x, double y) { if (!dentGrid.TryGetValue(DKey(x, y), out var g)) return false; bool old = false; foreach (var q in g) if (Math.Abs(One(q, x, y)) > 0.01) { if (!q.Old) return false; old = true; } return old; }
    public bool Dented(double x, double y) => Dents.Count > 0 && dentGrid.TryGetValue(DKey(x, y), out var g) && g.Any(q => Math.Abs(One(q, x, y)) > 0.02);

    // ------------------------------------------------------------ Fluren

    static double FHash(int a, int b) { uint q = unchecked((uint)(a * 374761393 + b * 668265263)); q = (q ^ (q >> 13)) * 1274126177; return ((q ^ (q >> 16)) & 0xffffff) / 16777216.0; }
    /// <summary>Streifenfluren: schmale Äcker quer zur Furche; edge = Abstand zum Feldrain in m. Nur im offenen Land gültig</summary>
    public Field FieldAt(double x, double y, out double edge)
    {
        if (Dry) { edge = 9; return Halfa(x, y) > 0.4 ? Field.Tall : Field.Meadow; }
        if (Steppe) return Schlag(x, y, out edge); if (Winter) return Winterfeld(x, y, out edge);
        double u = x * 0.94 - y * 0.35, v = x * 0.35 + y * 0.94; int bu = (int)Math.Floor(u / 150 + 0.25 * Math.Sin(v * 0.01)); double vv = v / 21 + FHash(bu, 7) * 5; int bv = (int)Math.Floor(vv); edge = Math.Min(vv - bv, bv + 1 - vv) * 21; if (FHash(bu / 3 + 40, bv / 6) < 0.22) return Field.Meadow; double h = FHash(bu, bv); return h < 0.22 ? Field.Plough : h < 0.46 ? Field.Stubble : h < 0.60 ? Field.Potato : h < 0.76 ? Field.Tall : Field.Meadow;
    }
    /// <summary>offene Feldflur: nicht am Waldrand, im Ort oder in der Flussaue (dort zeichnet die Ansicht Wiese)</summary>
    public bool Arable(double x, double y)
    {
        if (Flow != null && Flow.Dist(x, y) < 63) return false; double fx = x / Cell - 0.5, fy = y / Cell - 0.5; int i = (int)Math.Floor(fx), j = (int)Math.Floor(fy); double tx = fx - i, ty = fy - j; double K(int a, int b) => a < 0 || b < 0 || a >= W || b >= H ? 0 : Terrain[b * W + a] is FOREST or TOWN ? 1 : 0;
        return (K(i, j) * (1 - tx) + K(i + 1, j) * tx) * (1 - ty) + (K(i, j + 1) * (1 - tx) + K(i + 1, j + 1) * tx) * ty < 0.12;
    }
    byte[]? veg; int vw, vh; const double VC = 3; public readonly List<Prop> Props = new(); readonly Dictionary<int, List<Prop>> propGrid = new();
    /// <summary>Höhe des Bewuchses in m (hohes Gras, Kartoffelkraut, Schilf)</summary>
    public double VegAt(double x, double y) { if (veg == null) return 0; int i = (int)(x / VC), j = (int)(y / VC); return i < 0 || j < 0 || i >= vw || j >= vh ? 0 : veg[j * vw + i] / 100.0; }
    public IEnumerable<Prop> PropsNear(double x, double y, double r) { for (int i = (int)Math.Floor((x - r) / 16); i <= (int)Math.Floor((x + r) / 16); i++) for (int j = (int)Math.Floor((y - r) / 16); j <= (int)Math.Floor((y + r) / 16); j++) if (propGrid.TryGetValue(i * 4096 + j, out var g)) foreach (var p in g) if (!p.Gone && Hyp(p.X - x, p.Y - y) < r + p.R) yield return p; }
    void PropsVerschoben() { Props.RemoveAll(p => p.Gone); propGrid.Clear(); foreach (var p in Props) { int key = (int)Math.Floor(p.X / 16) * 4096 + (int)Math.Floor(p.Y / 16); if (!propGrid.TryGetValue(key, out var g)) propGrid[key] = g = new(); g.Add(p); } }
    void AddProp(string k, double x, double y, double a, double r, double h, double hp) { var p = new Prop { Kind = k, X = x, Y = y, A = a, R = r, H = h, Hp = hp }; Props.Add(p); int key = (int)Math.Floor(x / 16) * 4096 + (int)Math.Floor(y / 16); if (!propGrid.TryGetValue(key, out var g)) propGrid[key] = g = new(); g.Add(p); }
    double RoadGap(double x, double y) { double d = 99; foreach (var r in Roads) for (int i = 0; i + 1 < r.Count; i++) { double vx = r[i + 1].X - r[i].X, vy = r[i + 1].Y - r[i].Y, t = Clamp(((x - r[i].X) * vx + (y - r[i].Y) * vy) / Or(vx * vx + vy * vy, 1), 0, 1); d = Math.Min(d, Hyp(x - r[i].X - vx * t, y - r[i].Y - vy * t)); } return d; }
    public bool Clearing(double x, double y, double r) => x > 8 && y > 8 && x < Width - 8 && y < Height - 8 && TerrainAt(x, y) == OPEN && RoadGap(x, y) > 5 + r && (Flow == null || Flow.Dist(x, y) > 40 + r) && Hq.All(h => Hyp(h.X - x, h.Y - y) > 60) && Zones.All(z => Hyp(z.Site.X - x, z.Site.Y - y) > 25 + r) && Houses.All(h => Hyp(h.X - x, h.Y - y) > Math.Max(h.W, h.H) / 2 + 2 + r) && Barriers.All(b => { double vx = b.X1 - b.X0, vy = b.Y1 - b.Y0, t = Clamp(((x - b.X0) * vx + (y - b.Y0) * vy) / Or(vx * vx + vy * vy, 1), 0, 1); return Hyp(x - b.X0 - vx * t, y - b.Y0 - vy * t) > r + 1; });

    /// <summary>Strohschober, Garben, Büsche, Holzstösse, Lesesteinhaufen, Schilf und Strassengräben; eigener Zufall, damit die Grundkarte gleich bleibt</summary>
    public void Furnish(long seed)
    {
        if (Dry) { FurnishDry(seed); DentNew.Clear(); return; }
        var r = new Rng(seed * 31 + 77); vw = (int)Math.Ceiling(Width / VC); vh = (int)Math.Ceiling(Height / VC); veg = new byte[vw * vh];
        for (int j = 0; j < vh; j++) for (int i = 0; i < vw; i++)
        {
            double x = (i + 0.5) * VC, y = (j + 0.5) * VC; int t = TerrainAt(x, y); double h = 0; if (Flow != null && t == OPEN) { double d = Flow.Dist(x, y); if (d < 39 && d > 29 && Flow.Cross.All(c => Hyp(c.Mid.X - x, c.Mid.Y - y) > 45) && FHash((int)(y / 38), 5) < 0.6) h = 1.5; else if (d < 62) { veg[j * vw + i] = 0; continue; } }
            if (h == 0 && t == OPEN) { var f = FieldAt(x, y, out double e); if (!Arable(x, y)) h = 0.28; else if (e > 0.8) h = f == Field.Weizen ? 0.95 : f == Field.Sonne ? 1.65 : f == Field.Tall ? 0.85 : f == Field.Potato ? 0.5 : f == Field.Meadow ? 0.12 : 0; else h = 0.4; if (Hq.Any(q => Hyp(q.X - x, q.Y - y) < 45)) h = 0; } else if (t == FOREST) h = 0.25; veg[j * vw + i] = (byte)(h * 100);
        }
        // Garben in Reihen und Schober auf Stoppelfeldern
        for (double y = 10; y < Height - 10; y += 7) for (double x = 10; x < Width - 10; x += 7) { if (Winter || r.Next() > (Steppe ? 0.055 : 0.10)) continue; double px = x + r.Range(-1, 1), py = y + r.Range(-1, 1); if (FieldAt(px, py, out double e) != Field.Stubble || e < 3) continue; double q = r.Next(); if (!Arable(px, py) || !Clearing(px, py, 2.5)) continue; if (q < 0.10) AddProp("stack", px, py, r.Range(0, 3.1), 2.1, 3.4, 260); else for (int i = 0; i < 4; i++) { double sx = px + i * 3.6 * 0.94, sy = py - i * 3.6 * 0.35; if (FieldAt(sx, sy, out double e2) == Field.Stubble && e2 > 1.5 && Arable(sx, sy) && Clearing(sx, sy, 0.8)) AddProp("shock", sx, sy, r.Range(0, 6), 0.75, 1.45, 30); } }
        // Büsche an Feldrainen, Lesesteinhaufen
        int nb = (int)(Width * Height / 5200); for (int i = 0; i < nb * 6 && Props.Count(p => p.Kind == "bush") < nb; i++) { double x = r.Range(10, Width - 10), y = r.Range(10, Height - 10); FieldAt(x, y, out double e); if (e > 1.6 || !Clearing(x, y, 1)) continue; if (r.Next() < 0.12) { AddProp("stones", x, y, r.Range(0, 3), 1.1, 0.75, 900); continue; } int n = 1 + (int)(r.Next() * 3.5); for (int k = 0; k < n; k++) { double bx = x + k * 1.7 * 0.94 + r.Range(-0.4, 0.4), by = y - k * 1.7 * 0.35 + r.Range(-0.4, 0.4); AddProp("bush", bx, by, r.Range(0, 6), r.Range(0.9, 1.35), r.Range(1.2, 1.9), 60); } }
        // Holzstösse an Häusern
        foreach (var h in Houses) { if (h.Kind != "house" || r.Next() > 0.55) continue; double ca = Math.Cos(h.A), sa = Math.Sin(h.A), lx = r.Range(-h.W * 0.3, h.W * 0.3), ly = (h.H / 2 + 3.4) * (r.Next() < 0.5 ? 1 : -1), x = h.X + lx * ca - ly * sa, y = h.Y + lx * sa + ly * ca; if (RoadGap(x, y) < 6 || Houses.Any(o => o != h && Hyp(o.X - x, o.Y - y) < Math.Max(o.W, o.H) / 2 + 2)) continue; AddProp("wood", x, y, h.A, 1.5, 1.25, 400); }
        // Strassengräben ausserorts, stückweise auf einer Seite oder beiden
        foreach (var rd in Roads)
        {
            double acc = 0; foreach (int side in new[] { -1, 1 }) for (int i = 0; i + 1 < rd.Count; i++)
            {
                Pt a = rd[i], b = rd[i + 1]; double len = Hyp(b.X - a.X, b.Y - a.Y), an = Math.Atan2(b.Y - a.Y, b.X - a.X); for (double d = 3; d + 6 < len; d += 6) { acc += 6; if (FHash((int)(acc / 54), side * 3 + (int)(rd[0].X + rd[0].Y)) > 0.55) continue; double x = a.X + Math.Cos(an) * (d + 3) - Math.Sin(an) * side * 5.6, y = a.Y + Math.Sin(an) * (d + 3) + Math.Cos(an) * side * 5.6; if (!Ditchable(x, y)) continue; AddDent(DK.Ditch, x, y, an, 3.05, 1.15, 0.62, 0); }
            }
        }
        Clutter(seed); Weiden(seed); DentNew.Clear();
    }
    bool Ditchable(double x, double y) => x > 12 && y > 12 && x < Width - 12 && y < Height - 12 && TerrainAt(x, y) == OPEN && RoadGap(x, y) > 5.2 && (Flow == null || Flow.Dist(x, y) > 70) && Hq.All(h => Hyp(h.X - x, h.Y - y) > 70) && Zones.All(z => Hyp(z.X - x, z.Y - y) > z.R * 0.95) && Houses.All(h => Hyp(h.X - x, h.Y - y) > Math.Max(h.W, h.H) / 2 + 8);
}

public partial class World
{
    public Unit? Shooter; 
    /// <summary>Deckung aus Feldgegenständen und Strassengräben; Büsche und Garben verbergen vor allem</summary>
    void FurnishCover()
    {
        foreach (var p in Map.Props) { var td = Things.Of(p.Kind); double q = td.Q, he = td.He; int n = td.Places; if (p.Kind is "log" or "mound" or "sack") { foreach (int sd in new[] { -1, 1 }) Cover.Add(p.X - Math.Sin(p.A) * sd * (p.R + 0.45), p.Y + Math.Cos(p.A) * sd * (p.R + 0.45), q, he, Math.Sin(p.A) * sd, -Math.Cos(p.A) * sd, p.Kind); continue; } for (int i = 0; i < n; i++) { double a = p.A + Math.PI * 2 * i / n, rr = p.R + 0.55; Cover.Add(p.X + Math.Cos(a) * rr, p.Y + Math.Sin(a) * rr, q, he, -Math.Cos(a), -Math.Sin(a), p.Kind); } }
        // aussen an der Hauswand: an die Mauer gedrückt, geschützt gegen alles von der anderen Seite
        for (int hi = 0; hi < Map.Houses.Count; hi++)
        {
            var h = Map.Houses[hi]; double ca = Math.Cos(h.A), sa = Math.Sin(h.A), hw = h.W / 2, hh = h.H / 2; void Side(double ax, double ay, double bx, double by, double nx, double ny) { double L = Hyp(bx - ax, by - ay); int n = Math.Max(1, (int)(L / 1.9)); for (int i = 0; i < n; i++) { double t = (i + 0.5) / n, lx = ax + (bx - ax) * t - nx * 0.8, ly = ay + (by - ay) * t - ny * 0.8, x = h.X + lx * ca - ly * sa, y = h.Y + lx * sa + ly * ca; if (x < 3 || y < 3 || x > Map.Width - 3 || y > Map.Height - 3 || GameMap.Speed[0][Map.TerrainAt(x, y)] <= 0 || Collide.HousesNear(Map, x, y, 1.5).Any(k => k != hi && Collide.HouseGap(Map.Houses[k], x, y, 0.3).g < 0)) continue; Cover.Add(x, y, 0.15, 0.3, nx * ca - ny * sa, nx * sa + ny * ca, "hauswand"); } }
            Side(-hw, -hh, hw, -hh, 0, 1); Side(-hw, hh, hw, hh, 0, -1); Side(-hw, -hh, -hw, hh, 1, 0); Side(hw, -hh, hw, hh, -1, 0);
        }
        foreach (var (mx, my, mr) in Map.Mulden) { int n = mr > 3 ? 8 : mr > 1.6 ? 2 : 1; for (int i = 0; i < n; i++) { double a = Math.PI * 2 * i / n, rr = mr > 3 ? mr * 0.55 : n > 1 ? 0.6 : 0; Cover.Add(mx + Math.Cos(a) * rr, my + Math.Sin(a) * rr, mr > 3 ? 0.48 : 0.42, mr > 3 ? 0.55 : 0.38, 0, 0, "crater"); } }
        foreach (var d in Map.Dents) if (d.Kind == DK.Ditch) foreach (double o in new[] { -1.5, 1.5 }) Cover.Add(d.X + Math.Cos(d.A) * o, d.Y + Math.Sin(d.A) * o, 0.38, 0.45, 0, 0, "ditch");
    }
    /// <summary>Bodendeckung eines Mannes: wie tief er unter dem umgebenden Gelände steht</summary>
    public double Sunk(Soldier s) => Math.Max(0, -Map.DentAt(s.X, s.Y));
    /// <summary>Feldgegenstand getroffen: Stroh brennt, Büsche und Garben werden zerfetzt</summary>
    void HitProps(double x, double y, double r, double dmg) { foreach (var p in Map.PropsNear(x, y, r).ToList()) { double d = Hyp(p.X - x, p.Y - y); p.Hp -= dmg * (1 - Math.Max(0, d - p.R) / (r + 0.01)); if (p.Hp <= 0) RemoveProp(p, dmg > 20); } }
    public void RemoveProp(Prop p, bool blast) { if (p.Gone) return; p.Gone = true; PropRev++; Nav?.RemoveSolid(p.X, p.Y); foreach (int ci in Cover.Near(p.X, p.Y, p.R + 0.8)) { var c = Cover.Points[ci]; if (c.Kind == p.Kind) { c.Q = c.QHe = 1; } } Ev(new Fx { Kind = "prop", X0 = p.X, Y0 = p.Y, T0 = Time, R = p.R, Mat = p.Kind, Hit = blast }); if (p.Kind == "stack" && blast) AddSmoke(p.X, p.Y, "fire", 5); }
    public int PropRev, ShelterRev;
}

public partial class World
{
    /// <summary>Aushub wächst mit dem Fortschritt der Arbeit</summary>
    public void WorkDent(Work k) { double p = Math.Min(1, k.Progress), step = Math.Floor(p * 5) / 5; if (step < 0.2) return;
        if (!k.Trench && Get(k.Unit) is { Def.Mobility: "towed" } gu && !gu.Limbered && Hyp(gu.X - k.X, gu.Y - k.Y) < 7)
        {
            var pit = k.Dent ?? Map.Dents.Find(q => q.Kind == DK.Pit && Hyp(q.X - gu.X, q.Y - gu.Y) < 1.2); double D = 0.55 * step, R = gu.Def.Category == "at" ? 2.7 : 3.4; if (pit == null) pit = Map.AddDent(DK.Pit, gu.X, gu.Y, gu.Heading, 0, R, D, 0.5 * step); else if (pit.Kind == DK.Pit && D > pit.D + 0.02) { pit.D = D; pit.Rim = 0.5 * step; Map.Touch(pit); } k.Dent = pit; return;
        }
        if (k.Kind != TW.Trench) { double nd = (k.Kind == TW.Nest ? 1.15 : 1.55) * step; if (k.Dent == null) k.Dent = Map.AddDent(DK.Trench, k.X, k.Y, k.A, k.Kind == TW.Nest ? 0.55 : 1.5, k.Kind == TW.Nest ? 1.0 : 0.95, nd, 0.42 * step); else if (Math.Abs(k.Dent.D - nd) > 0.02) { k.Dent.D = nd; k.Dent.Rim = 0.42 * step; Map.Touch(k.Dent); } return; }
        if (k.Dent == null) k.Dent = k.Trench ? Map.AddDent(DK.Trench, k.X, k.Y, k.A, 1.55, 0.50, 1.3 * step, 0.34 * step) : Map.AddDent(DK.Hole, k.X, k.Y, k.A + Math.PI / 2, 0.28, 0.46, 1.2 * step, 0.30 * step); else { double d = (k.Trench ? 1.3 : 1.2) * step; if (Math.Abs(k.Dent.D - d) < 0.02) return; k.Dent.D = d; k.Dent.Rim = (k.Trench ? 0.34 : 0.30) * step; Map.Touch(k.Dent); } }
    /// <summary>Splitterschutz: im Loch fast sicher, ausser die Granate fällt hinein; liegen hilft; Mauer dazwischen hilft</summary>
    public double HeShield(Soldier s, double x, double y)
    {
        double f = s.Prone ? 0.5 : s.Kneel ? 0.8 : 1, sk = Sunk(s); if (sk > 0.2) { var a = Map.DentUnder(s.X, s.Y, -0.15); var b = Map.DentUnder(x, y, -0.15); if (a != null && a == b) return 1.3; f *= sk > 0.8 ? 0.07 : 0.55 - 0.45 * sk; } else if (s.Cover >= 0 && !s.Moving) f *= Cover.Points[s.Cover].QHe; if (Map.TerrainAt(s.X, s.Y) == GameMap.FOREST) f *= 0.85; if (Hulled(x, y, s.X, s.Y)) f *= 0.2; return f;
    }
}
