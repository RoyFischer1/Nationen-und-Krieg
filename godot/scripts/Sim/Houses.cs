using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>Wandstück: Seite 0/1 = Längswand (y klein/gross), 2/3 = Giebelwand (x klein/gross); von A bis B in Hauskoordinaten</summary>
public class WallSeg { public int Side; public double A, B, Hp = 1; /** Höhe des Rests in m, wenn das Stück offen oder das Haus eine Ruine ist */ public double Top = -1; public bool Open => Hp <= 0; }

public partial class House
{
    public WallSeg[] Walls = Array.Empty<WallSeg>(); /** Dachfelder: [i * 2 + Seite] */ public double[] Roof = Array.Empty<double>(); public int RoofN => Roof.Length / 2;
    public void Split()
    {
        var o = new List<WallSeg>(); void Side(int s, double half) { int n = Math.Max(2, (int)Math.Round(half * 2 / 1.9)); for (int i = 0; i < n; i++) o.Add(new WallSeg { Side = s, A = -half + half * 2 * i / n, B = -half + half * 2 * (i + 1) / n }); }
        Side(0, W / 2); Side(1, W / 2); Side(2, H / 2); Side(3, H / 2); Walls = o.ToArray(); Roof = Enumerable.Repeat(1.0, Math.Max(2, (int)Math.Round(W / 2.0)) * 2).ToArray();
    }
    public (double x, double y) Local(double x, double y) { double c = Math.Cos(A), s = Math.Sin(A); return ((x - X) * c + (y - Y) * s, -(x - X) * s + (y - Y) * c); }
    public WallSeg? SegAt(double lx, double ly) { double gy = H / 2 - Math.Abs(ly), gx = W / 2 - Math.Abs(lx); int side = gy <= gx ? (ly < 0 ? 0 : 1) : lx < 0 ? 2 : 3; double u = side < 2 ? lx : ly; foreach (var w in Walls) if (w.Side == side && u >= w.A - 0.01 && u <= w.B + 0.01) return w; return null; }
    public double Broken => Walls.Length == 0 ? 0 : Walls.Count(w => w.Open) / (double)Walls.Length;
    double Tough => Kind == "church" ? 2.2 : Kind == "barn" ? 0.6 : Style == "beton" ? 2.1 : Style is "brick" or "weiss" ? 1.35 : Style == "lehm" ? 1.15 : 1;
    /// <summary>gemauert oder betoniert: Wände bleiben als Reste stehen</summary>
    public bool Hard => Kind == "church" || Kind == "house" && Style is "brick" or "beton" or "lehm" or "weiss"; public double EaveH => Kind == "church" ? 6.2 : Kind == "barn" ? 3.3 : Style == "beton" ? 3.2 : Style is "lehm" or "weiss" ? 2.95 : 2.75;
    /** wie oft die Ruine weiter zerschossen wurde */ public double Pound; /** ein Ende des Hauses ist eingestürzt: 0 nein, -1/1 Seite */ public int Fallen;
    public double Breakdown => Style == "beton" ? 0.8 : Hard ? 0.7 : 0.62;

    /// <summary>Wirkung eines Einschlags auf Wandstücke und Dachfelder; Dach ohne Wand darunter sackt ab</summary>
    public void Strike(double lx, double ly, double aoe, bool top, Rng rng)
    {
        double R = 0.35 + aoe * 0.13, k = (aoe < 6 ? 0.42 : 0.55 + aoe * 0.06) / Tough; foreach (var w in Walls) { double cx = w.Side < 2 ? Math.Clamp(lx, w.A, w.B) : (w.Side == 2 ? -W / 2 : W / 2), cy = w.Side < 2 ? (w.Side == 0 ? -H / 2 : H / 2) : Math.Clamp(ly, w.A, w.B), d = Hyp(lx - cx, ly - cy); if (d > R) continue; w.Hp -= k * (1 - 0.8 * d / R) * rng.Range(0.8, 1.2); if (w.Hp < 0.12) w.Hp = 0; }
        if (aoe >= 8 || top) for (int i = 0; i < RoofN; i++) for (int s = 0; s < 2; s++) { double cx = -W / 2 + W * (i + 0.5) / RoofN, cy = (s == 0 ? -1 : 1) * H / 4, d = Hyp(Math.Max(0, Math.Abs(lx - cx) - W / RoofN / 2), Math.Max(0, Math.Abs(ly - cy) - H / 4)), rr = R * (top ? 1.1 : 0.8); if (d < rr) Roof[i * 2 + s] -= k * (top ? 1.1 : 0.45) * (1 - 0.7 * d / rr) * rng.Range(0.7, 1.2); } Sag();
    }
    public void Sag()
    {
        for (int i = 0; i < RoofN; i++)
        {
            double x = -W / 2 + W * (i + 0.5) / RoofN; bool a = Walls.Any(w => w.Side == 0 && w.Open && x >= w.A && x <= w.B), b = Walls.Any(w => w.Side == 1 && w.Open && x >= w.A && x <= w.B); if (a && b) Roof[i * 2] = Roof[i * 2 + 1] = 0; else { if (a) Roof[i * 2] = Math.Min(Roof[i * 2], 0.4); if (b) Roof[i * 2 + 1] = Math.Min(Roof[i * 2 + 1], 0.4); }
        }
        for (int i = 0; i < Roof.Length; i++) if (Roof[i] < 0.12) Roof[i] = 0;
    }
}

public partial class World
{
    /** Höhe des Einschlags über dem Boden, -1 = unbekannt */ double hitZ = -1;
    void StrikeHouses(double x, double y, double aoe)
    {
        foreach (int hi in Collide.HousesNear(Map, x, y, aoe * 0.45 + 2)) { var h = Map.Houses[hi]; if (h.Ruin) continue; var (lx, ly) = h.Local(x, y); double d = Hyp(Math.Max(0, Math.Abs(lx) - h.W / 2), Math.Max(0, Math.Abs(ly) - h.H / 2)), R = 0.35 + aoe * 0.13; if (d > R) continue; bool inside = Math.Abs(lx) < h.W / 2 - 0.3 && Math.Abs(ly) < h.H / 2 - 0.3; double b0 = h.Broken; h.Strike(lx, ly, aoe, inside, Rng); h.Rev++; if (!inside && !h.Ruin) { double z = hitZ >= 0 ? hitZ : 0.5 + 1.5 * Rng.Next(); h.Pierce(lx, ly, z, (0.10 + aoe * 0.022) * Rng.Range(0.8, 1.15) / (h.Hard ? 1 : 0.85), true); int sp = aoe < 8 ? 2 : 5; for (int i = 0; i < sp; i++) h.Pierce(lx + Rng.Range(-1.4, 1.4) * (Math.Abs(ly) > h.H / 2 - 0.6 ? 1 : 0), ly + Rng.Range(-1.4, 1.4) * (Math.Abs(ly) > h.H / 2 - 0.6 ? 0 : 1), z + Rng.Range(-0.9, 0.9), Rng.Range(0.04, 0.11), false); } double dmg = aoe * (1 - 0.6 * d / R); h.Hp -= dmg * 0.75; if (h.Broken > b0) Ev(new Fx { Kind = "wall", X0 = x, Y0 = y, T0 = Time, R = R, Mat = h.Style == "wood" || h.Style == "thatch" || h.Kind == "barn" ? "wood" : "stone" }); HouseCover(hi);
            double p = h.Style == "thatch" || h.Kind == "barn" ? 0.4 : h.Style == "wood" ? 0.22 : 0.06; if (h.Fire == 0 && Rng.Next() < p * (dmg / 40)) h.Fire = 0.15; if (h.Fallen == 0 && h.Kind != "church" && (h.Hp < h.MaxHp * 0.42 || h.Broken > 0.34)) HalfDown(hi, lx); if (h.Hp <= 0 || h.Broken > h.Breakdown) Collapse(hi); }
        // Ruinen: Mauerreste fallen, der Schutt wird flacher
        for (int hi = 0; hi < Map.Houses.Count; hi++) { var h = Map.Houses[hi]; if (!h.Ruin || aoe < 6 || Math.Abs(h.X - x) > 22 || Math.Abs(h.Y - y) > 22) continue; var (lx, ly) = h.Local(x, y); double d = Hyp(Math.Max(0, Math.Abs(lx) - h.W / 2), Math.Max(0, Math.Abs(ly) - h.H / 2)); if (d > 0.5 + aoe * 0.12) continue; h.Pound += aoe / 14; h.Rev++; foreach (var b in Map.Barriers.Where(b => b.House == hi).ToList()) { double q = Hyp((b.X0 + b.X1) / 2 - x, (b.Y0 + b.Y1) / 2 - y); if (q < 0.8 + aoe * 0.13) BatterWall(b, aoe * (1 - 0.5 * q / (0.8 + aoe * 0.13))); } }
    }
    /// <summary>Treffer auf einen Mauerrest: bröckelt von oben, Beton hält länger</summary>
    void BatterWall(Barrier b, double aoe) { var h = Map.Houses[b.House]; double k = aoe / 14 * (h.Style == "beton" ? 0.55 : 1.5) * Rng.Range(0.6, 1.3); b.Top -= k; h.Walls[b.Seg].Top = Math.Max(0.1, b.Top); h.Rev++; if (b.Top < 0.65) BreakBarrier(b, (b.X0 + b.X1) / 2, (b.Y0 + b.Y1) / 2, 1); else Ev(new Fx { Kind = "wall", X0 = (b.X0 + b.X1) / 2, Y0 = (b.Y0 + b.Y1) / 2, T0 = Time, R = 0.7, Mat = "stone" }); }
    /// <summary>Teileinsturz: das getroffene Ende fällt, der Rest steht noch</summary>
    void HalfDown(int hi, double lx)
    {
        var h = Map.Houses[hi]; int e = h.Fallen = lx < 0 ? -1 : 1; double cut = h.W * Rng.Range(0.14, 0.24); foreach (var w in h.Walls) { bool there = w.Side < 2 ? (w.A + w.B) / 2 * e > cut : w.Side == (e < 0 ? 2 : 3); if (!there || w.Open) continue; if (Rng.Next() < (h.Hard ? 0.55 : 0.8)) w.Hp = 0; else w.Hp = Math.Min(w.Hp, 0.45); } for (int i = 0; i < h.RoofN; i++) if ((-h.W / 2 + h.W * (i + 0.5) / h.RoofN) * e > cut) h.Roof[i * 2] = h.Roof[i * 2 + 1] = 0; h.Sag(); h.Rev++; HouseCover(hi);
        double x = h.X + Math.Cos(h.A) * e * h.W * 0.3, y = h.Y + Math.Sin(h.A) * e * h.W * 0.3; Smokes.Add(new Smoke { X = x, Y = y, R = 5, T0 = Time, Dur = 10, Dens = 0.55, Kind = "dust" }); Ev(new Fx { Kind = "wall", X0 = x, Y0 = y, T0 = Time, R = 3, Mat = h.Hard ? "stone" : "wood" });
        foreach (var (u, _) in HouseCrew(hi)) { foreach (var s in u.Men) { if (s.State != SS.Ok || s.Cover < 0 || Cover.Points[s.Cover].House != hi) continue; var q = h.Local(s.X, s.Y); if (q.x * e > cut && Rng.Next() < 0.3) Casualty(u, s); } u.Supp += 25; }
    }
    /// <summary>Was nach dem Einsturz stehen bleibt: Beton fast ganz, Ziegel teils bis zur Traufe, Holz nur Stümpfe</summary>
    void Remains(int hi)
    {
        var h = Map.Houses[hi]; double e = h.EaveH, prev = 0.5; bool fire = h.Fire > 0; double ca = Math.Cos(h.A), sa = Math.Sin(h.A); for (int i = 0; i < h.Walls.Length; i++)
        {
            var w = h.Walls[i]; double r = Rng.Next(), t = h.Style == "beton" && h.Kind == "house" ? w.Open ? 0.1 + 0.3 * r : r < 0.72 ? 1 : 0.45 + 0.5 * r : h.Hard ? w.Open ? r < 0.7 ? 0.08 + 0.3 * r : 0.45 + 0.5 * Rng.Next() : fire ? 0.6 + 0.4 * r : 0.28 + 0.75 * r : w.Open ? 0.05 : fire ? 0.06 + 0.12 * r : 0.08 + 0.4 * r * r; if (h.Hard && !w.Open) t = t * 0.65 + prev * 0.35; prev = t; w.Top = Math.Clamp(t, 0.04, 1) * e; if (!h.Hard || w.Top < 0.8) continue;
            Pt P(double u) { double lx = w.Side < 2 ? u : w.Side == 2 ? -h.W / 2 + 0.14 : h.W / 2 - 0.14, ly = w.Side < 2 ? (w.Side == 0 ? -h.H / 2 + 0.14 : h.H / 2 - 0.14) : u; return new(h.X + lx * ca - ly * sa, h.Y + lx * sa + ly * ca); } var a = P(w.A); var b = P(w.B); Map.Barriers.Add(new Barrier { X0 = a.X, Y0 = a.Y, X1 = b.X, Y1 = b.Y, Kind = "ruin", House = hi, Seg = i, Top = w.Top, Need = h.Style == "beton" ? 15 : 7 });
            // Deckung innen und aussen an der stehenden Wand
            double mx = (a.X + b.X) / 2, my = (a.Y + b.Y) / 2, nx = w.Side < 2 ? -sa * (w.Side == 0 ? 1 : -1) : ca * (w.Side == 2 ? 1 : -1), ny = w.Side < 2 ? ca * (w.Side == 0 ? 1 : -1) : sa * (w.Side == 2 ? 1 : -1); Cover.Add(mx + nx * 0.8, my + ny * 0.8, 0.25, 0.4, -nx, -ny, "ruin");
        } Map.BarrierRev++;
    }
    /// <summary>hinter weggeschossenen Wandstücken deckt nichts mehr</summary>
    void HouseCover(int hi) { var h = Map.Houses[hi]; foreach (int ci in Cover.Near(h.X, h.Y, Math.Max(h.W, h.H))) { var c = Cover.Points[ci]; if (c.House != hi) continue; var (lx, ly) = h.Local(c.X, c.Y); if (h.SegAt(lx, ly) is { Open: true }) { c.Q = Math.Max(c.Q, 0.7); c.QHe = Math.Max(c.QHe, 0.8); } } foreach (int ci in Cover.Near(h.X, h.Y, Math.Max(h.W, h.H))) { var c = Cover.Points[ci]; if (c.Kind != "hauswand" || Collide.HouseGap(h, c.X, c.Y, 0).g > 1.2) continue; var (lx, ly) = h.Local(c.X, c.Y); if (h.SegAt(lx, ly) is { Open: true }) { c.Q = 0.8; c.QHe = 0.85; } } }
    /// <summary>Eintritt und Austritt einer Geraden durch ein Haus: offen, wenn beide Wandstücke fehlen</summary>
    static bool SeeThrough(House h, double ax, double ay, double bx, double by) { if (h.Broken == 0) return false; if (!Box(ax, ay, 1, bx - ax, by - ay, 0, h.X, h.Y, h.A, h.W / 2, h.H / 2, 0, 2, out double t0, out _) || !Box(bx, by, 1, ax - bx, ay - by, 0, h.X, h.Y, h.A, h.W / 2, h.H / 2, 0, 2, out double t1, out _)) return false; var p = h.Local(ax + (bx - ax) * t0, ay + (by - ay) * t0); var q = h.Local(bx + (ax - bx) * t1, by + (ay - by) * t1); return h.SegAt(p.x, p.y) is { Open: true } && h.SegAt(q.x, q.y) is { Open: true }; }
}
