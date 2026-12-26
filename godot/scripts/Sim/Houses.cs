using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>Wandstück: Seite 0/1 = Längswand (y klein/gross), 2/3 = Giebelwand (x klein/gross); von A bis B in Hauskoordinaten</summary>
public class WallSeg { public int Side; public double A, B, Hp = 1; public bool Open => Hp <= 0; }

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
    double Tough => Kind == "church" ? 2.2 : Kind == "barn" ? 0.6 : Style == "brick" ? 1.35 : 1;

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
    void StrikeHouses(double x, double y, double aoe)
    {
        foreach (int hi in Collide.HousesNear(Map, x, y, aoe * 0.45 + 2)) { var h = Map.Houses[hi]; if (h.Ruin) continue; var (lx, ly) = h.Local(x, y); double d = Hyp(Math.Max(0, Math.Abs(lx) - h.W / 2), Math.Max(0, Math.Abs(ly) - h.H / 2)), R = 0.35 + aoe * 0.13; if (d > R) continue; bool inside = Math.Abs(lx) < h.W / 2 - 0.3 && Math.Abs(ly) < h.H / 2 - 0.3; double b0 = h.Broken; h.Strike(lx, ly, aoe, inside, Rng); h.Rev++; double dmg = aoe * (1 - 0.6 * d / R); h.Hp -= dmg * 0.75; if (h.Broken > b0) Ev(new Fx { Kind = "wall", X0 = x, Y0 = y, T0 = Time, R = R, Mat = h.Style == "wood" || h.Style == "thatch" || h.Kind == "barn" ? "wood" : "stone" }); HouseCover(hi);
            double p = h.Style == "thatch" || h.Kind == "barn" ? 0.4 : h.Style == "wood" ? 0.22 : 0.06; if (h.Fire == 0 && Rng.Next() < p * (dmg / 40)) h.Fire = 0.15; if (h.Hp <= 0 || h.Broken > 0.62) Collapse(hi); }
    }
    /// <summary>hinter weggeschossenen Wandstücken deckt nichts mehr</summary>
    void HouseCover(int hi) { var h = Map.Houses[hi]; foreach (int ci in Cover.Near(h.X, h.Y, Math.Max(h.W, h.H))) { var c = Cover.Points[ci]; if (c.House != hi) continue; var (lx, ly) = h.Local(c.X, c.Y); if (h.SegAt(lx, ly) is { Open: true }) { c.Q = Math.Max(c.Q, 0.7); c.QHe = Math.Max(c.QHe, 0.8); } } }
    /// <summary>Eintritt und Austritt einer Geraden durch ein Haus: offen, wenn beide Wandstücke fehlen</summary>
    static bool SeeThrough(House h, double ax, double ay, double bx, double by) { if (h.Broken == 0) return false; if (!Box(ax, ay, 1, bx - ax, by - ay, 0, h.X, h.Y, h.A, h.W / 2, h.H / 2, 0, 2, out double t0, out _) || !Box(bx, by, 1, ax - bx, ay - by, 0, h.X, h.Y, h.A, h.W / 2, h.H / 2, 0, 2, out double t1, out _)) return false; var p = h.Local(ax + (bx - ax) * t0, ay + (by - ay) * t0); var q = h.Local(bx + (ax - bx) * t1, by + (ay - by) * t1); return h.SegAt(p.x, p.y) is { Open: true } && h.SegAt(q.x, q.y) is { Open: true }; }
}
