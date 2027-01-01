using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>Kollisionskörper: Kapsel mit halber Achse A und Radius R</summary>
public class Body { public int Id; public double X, Y, Heading, A, R, M, V; }

/// <summary>Niemand fährt oder läuft durch einen anderen oder durch ein Haus</summary>
public static class Collide
{
    /// <summary>Zuschlag auf die Fahrzeugmasse. 1.7 stammt aus dem 2D-Bild; in 3D sind die Modelle massstäblich.</summary>
    public static double E = 1.7;
    const double RMan = 0.55, RHorse = 1.35;

    public static bool IsVehicle(Unit u) => u.Armored || u.Lorry != null || (u.Def.Mobility == "wheel" && u.Def.Look.Kind != "moto");
    public static Body? Of(Unit u)
    {
        if (IsVehicle(u)) { double L = (u.Def.Look.Len ?? 4.5) * E, W = (u.Def.Look.Wid ?? 2.2) * E, r = W / 2; return new Body { Id = u.Id, X = u.X, Y = u.Y, Heading = u.Heading, A = Math.Max(0, L / 2 - r), R = r, M = u.Armored ? 3 : 1.5, V = u.V }; }
        if (u.Def.Mobility == "towed") { var k = u.Def.Look.Kind; double L = (k == "howitzer" || k == "fieldgun" ? 5.5 : 3.2) * E * 0.75; return new Body { Id = u.Id, X = u.X, Y = u.Y, Heading = u.Heading, A = L / 2 - 0.7, R = 0.9 * E, M = 2, V = u.V }; }
        return null;
    }

    static (double d, double px, double py, double qx, double qy) SegDist(double ax, double ay, double bx, double by, double cx, double cy, double dx, double dy)
    {
        double ux = bx - ax, uy = by - ay, vx = dx - cx, vy = dy - cy, wx = ax - cx, wy = ay - cy, a = ux * ux + uy * uy, b = ux * vx + uy * vy, c = vx * vx + vy * vy, d = ux * wx + uy * wy, e = vx * wx + vy * wy, D = a * c - b * b;
        double sN, sD = D, tN, tD = D;
        if (D < 1e-9) { sN = 0; sD = 1; tN = e; tD = c; }
        else { sN = b * e - c * d; tN = a * e - b * d; if (sN < 0) { sN = 0; tN = e; tD = c; } else if (sN > sD) { sN = sD; tN = e + b; tD = c; } }
        if (tN < 0) { tN = 0; if (-d < 0) sN = 0; else if (-d > a) sN = sD; else { sN = -d; sD = a; } }
        else if (tN > tD) { tN = tD; if (-d + b < 0) sN = 0; else if (-d + b > a) sN = sD; else { sN = -d + b; sD = a; } }
        double sc = Math.Abs(sN) < 1e-9 ? 0 : sN / Or(sD, 1), tc = Math.Abs(tN) < 1e-9 ? 0 : tN / Or(tD, 1), px = ax + ux * sc, py = ay + uy * sc, qx = cx + vx * tc, qy = cy + vy * tc;
        return (Hyp(px - qx, py - qy), px, py, qx, qy);
    }

    static (double, double, double, double) Ends(Body b, double x, double y, double h) { double ca = Math.Cos(h) * b.A, sa = Math.Sin(h) * b.A; return (x - ca, y - sa, x + ca, y + sa); }
    public static (double g, double nx, double ny) Gap(Body A, Body B) => Gap(A, B, A.X, A.Y, A.Heading);
    public static (double g, double nx, double ny) Gap(Body A, Body B, double ax, double ay, double ah)
    {
        var (a0, a1, a2, a3) = Ends(A, ax, ay, ah); var (b0, b1, b2, b3) = Ends(B, B.X, B.Y, B.Heading); var s = SegDist(a0, a1, a2, a3, b0, b1, b2, b3);
        double nx = s.px - s.qx, ny = s.py - s.qy; if (Hyp(nx, ny) < 1e-6) { nx = ax - B.X; ny = ay - B.Y; }
        double L = Or(Hyp(nx, ny), 1); return (s.d - A.R - B.R, nx / L, ny / L);
    }
    public static (double g, double nx, double ny) PointGap(Body b, double x, double y, double r)
    {
        var (x0, y0, x1, y1) = Ends(b, b.X, b.Y, b.Heading); double dx = x1 - x0, dy = y1 - y0, l2 = dx * dx + dy * dy, t = l2 > 0 ? Math.Max(0, Math.Min(1, ((x - x0) * dx + (y - y0) * dy) / l2)) : 0, qx = x0 + dx * t, qy = y0 + dy * t, nx = x - qx, ny = y - qy, d = Hyp(nx, ny);
        if (d < 1e-6) { nx = -Math.Sin(b.Heading); ny = Math.Cos(b.Heading); } else { nx /= d; ny /= d; }
        return (d - b.R - r, nx, ny);
    }

    public static (double free, Body? who) FreeAhead(Body me, List<Body> others, double dir, double look)
    {
        double step = Math.Max(0.8, me.R * 0.5), cx = Math.Cos(dir), cy = Math.Sin(dir), R0 = look + me.A + me.R + 2; List<Body>? near = null;
        foreach (var o in others) { if (o.Id == me.Id) continue; double R = R0 + o.A + o.R, dx = o.X - me.X, dy = o.Y - me.Y; if (dx > R || dx < -R || dy > R || dy < -R) continue; if (dx * dx + dy * dy < R * R) (near ??= new()).Add(o); }
        if (near == null) return (look, null);
        for (double s = 0; s <= look; s += step) foreach (var o in near)
        {
            double g = Gap(me, o, me.X + cx * s, me.Y + cy * s, me.Heading).g;
            if (g < 0.4) { if (s == 0 && Gap(me, o, me.X + cx * step, me.Y + cy * step, me.Heading).g >= g) continue; return (Math.Max(0, s - step), o); }
        }
        return (look, null);
    }

    public static (double g, double nx, double ny) HouseGap(House h, double x, double y, double r)
    {
        double ca = Math.Cos(h.A), sa = Math.Sin(h.A), dx = x - h.X, dy = y - h.Y, lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca, hw = h.W / 2 + 0.4, hh = h.H / 2 + 0.4, ox = Math.Abs(lx) - hw, oy = Math.Abs(ly) - hh, g, nlx, nly;
        if (ox > 0 || oy > 0) { double ex = Math.Max(ox, 0), ey = Math.Max(oy, 0); g = Hyp(ex, ey); nlx = ex * Math.Sign(lx) / Or(g, 1); nly = ey * Math.Sign(ly) / Or(g, 1); }
        else if (ox > oy) { g = ox; nlx = lx < 0 ? -1 : 1; nly = 0; } else { g = oy; nlx = 0; nly = ly < 0 ? -1 : 1; }
        return (g - r, nlx * ca - nly * sa, nlx * sa + nly * ca);
    }
    static readonly double[] T5 = { -1, -0.5, 0, 0.5, 1 };
    static double BodyHouseGap(Body b, House h, double x, double y, double hd) { double g = double.PositiveInfinity; foreach (double t in T5) g = Math.Min(g, HouseGap(h, x + Math.Cos(hd) * b.A * t, y + Math.Sin(hd) * b.A * t, b.R).g); return g; }
    public static (double free, int k) HouseAhead(Body me, GameMap map, double dir, double look)
    {
        double reach = look + me.A + me.R + 1; var ks = HousesNear(map, me.X, me.Y, reach + 1).Where(k => { var h = map.Houses[k]; return Hyp(h.X - me.X, h.Y - me.Y) < reach + Hyp(h.W, h.H) / 2 + 0.5; }).ToList(); if (ks.Count == 0) return (look, -1);
        const double step = 0.8; double cx = Math.Cos(dir), cy = Math.Sin(dir);
        for (double s = 0; s <= look; s += step) foreach (int k in ks)
        {
            var h = map.Houses[k]; double g = s == 0 ? BodyHouseGap(me, h, me.X, me.Y, me.Heading) : BodyHouseGap(me, h, me.X + cx * s, me.Y + cy * s, dir);
            if (g < 0.3) { if (s == 0 && BodyHouseGap(me, h, me.X + cx * step, me.Y + cy * step, me.Heading) >= g) continue; return (Math.Max(0, s - step), k); }
        }
        return (look, -1);
    }

    static readonly List<int> Empty = new();
    public static List<int> HousesNear(GameMap map, double x, double y, double rad)
    {
        var g = map.HouseGrid; static int F(double v) => (int)Math.Floor(v / 20);
        if (g == null)
        {
            g = new();
            for (int k = 0; k < map.Houses.Count; k++) { var h = map.Houses[k]; double R = Hyp(h.W, h.H) / 2 + 1; for (int cx = F(h.X - R); cx <= F(h.X + R); cx++) for (int cy = F(h.Y - R); cy <= F(h.Y + R); cy++) { int key = cx * 65536 + cy; if (!g.TryGetValue(key, out var c)) g[key] = c = new(); c.Add(k); } }
            map.HouseGrid = g;
        }
        List<int>? o = null;
        for (int cx = F(x - rad); cx <= F(x + rad); cx++) for (int cy = F(y - rad); cy <= F(y + rad); cy++) if (g.TryGetValue(cx * 65536 + cy, out var c)) foreach (int k in c) if (!map.Houses[k].Ruin && (o == null || !o.Contains(k))) (o ??= new()).Add(k);
        return o ?? Empty;
    }

    struct Entry { public Soldier S; public Unit U; public double R; }
    static readonly Dictionary<long, List<Entry>> grid = new(); static readonly Stack<List<Entry>> pool = new();

    /// <summary>Männer, die ein fahrender Wagen erfasst hat (wertet die Welt aus)</summary>
    public static readonly List<(Unit v, Unit u, Soldier s, double nx, double ny, double g)> Treffer = new();
    public static void Resolve(List<Unit> units, GameMap map, double dt, CoverGrid cover, bool men, double dtMen, bool real = false, double now = 0)
    {
        var bodies = new List<(Unit u, Body b)>(); foreach (var u in units) { if (u.Dead) continue; var b = Of(u); if (b != null) bodies.Add((u, b)); }
        bool PassV(Unit u, double x, double y) => GameMap.Speed[u.Def.Mob][map.TerrainAt(x, y)] > 0;
        for (int i = 0; i < bodies.Count; i++) for (int j = i + 1; j < bodies.Count; j++)
        {
            var (Au, Ab) = bodies[i]; var (Bu, Bb) = bodies[j]; if (Math.Abs(Ab.X - Bb.X) > 40 || Math.Abs(Ab.Y - Bb.Y) > 40) continue;
            var (g, nx, ny) = Gap(Ab, Bb); if (g >= 0) continue;
            double pen = -g, wa = (Au.Moving ? 2 : 1) / Ab.M, wb = (Bu.Moving ? 2 : 1) / Bb.M, ka = wa / (wa + wb), kb = 1 - ka, zz = 0, push = Math.Min(pen, 3 * dt + pen * 0.6);
            // abgeprotzte Geschütze lassen sich nicht wegdrücken
            if (real) { bool fa = Au.Def.Mobility == "towed" && !Au.Limbered, fb = Bu.Def.Mobility == "towed" && !Bu.Limbered; if (fa && !fb) (ka, kb) = (0, 1); else if (fb && !fa) (ka, kb) = (1, 0); }
            double ax = Au.X + nx * push * ka, ay = Au.Y + ny * push * ka, bx = Bu.X - nx * push * kb, by = Bu.Y - ny * push * kb;
            if (PassV(Au, ax, ay)) { Au.X = ax; Au.Y = ay; } if (PassV(Bu, bx, by)) { Bu.X = bx; Bu.Y = by; }
            if (real)
            {
                // seitlich streifen bremst kaum, frontal schon; verkeilte Wagen (nach langem Stau) schieben sich aneinander vorbei
                bool free = Au.GhostUntil > now && Au.GhostId == Bu.Id || Bu.GhostUntil > now && Bu.GhostId == Au.Id; double Into(Unit u, double qx, double qy) { double d = u.Reversing ? u.Heading + Math.PI : u.Heading; return Math.Max(0, Math.Cos(d) * qx + Math.Sin(d) * qy); }
                if (!free) { Au.V *= 1 - 0.4 * Into(Au, -nx, -ny); Bu.V *= 1 - 0.4 * Into(Bu, nx, ny); }
                else { double side = -Math.Sin(Au.Heading) * nx + Math.Cos(Au.Heading) * ny >= 0 ? 0.6 * dt : -0.6 * dt; double qx = Au.X - Math.Sin(Au.Heading) * side, qy = Au.Y + Math.Cos(Au.Heading) * side; if (PassV(Au, qx, qy)) { Au.X = qx; Au.Y = qy; } }
            }
            else { Au.V *= 0.6; Bu.V *= 0.6; }
            Ab.X = Au.X; Ab.Y = Au.Y; Bb.X = Bu.X; Bb.Y = Bu.Y;
        }
        foreach (var (u, b) in bodies) foreach (int k in HousesNear(map, b.X, b.Y, b.A + b.R + 2))
        {
            var h = map.Houses[k]; if (Hyp(h.X - b.X, h.Y - b.Y) > b.A + b.R + Hyp(h.W, h.H) / 2 + 0.5) continue;
            foreach (double t in T5) { double px = b.X + Math.Cos(b.Heading) * b.A * t, py = b.Y + Math.Sin(b.Heading) * b.A * t; var (g, nx, ny) = HouseGap(h, px, py, b.R); if (g >= 0) continue; double push = Math.Min(-g, 4 * dt + -g * 0.7); u.X += nx * push; u.Y += ny * push; b.X = u.X; b.Y = u.Y; u.V *= 0.5; }
        }
        if (!men) return;
        dt = dtMen; const double CELL = 6; static long Key(long gx, long gy) => (gx & 0xffff) * 65536 + (gy & 0xffff); static int F(double v) => (int)Math.Floor(v / CELL);
        foreach (var c in grid.Values) { c.Clear(); pool.Push(c); } grid.Clear();
        foreach (var u in units)
        {
            if (u.Dead || IsVehicle(u)) continue; double r = u.Def.Mobility == "horse" ? RHorse : RMan;
            foreach (var s in u.Men) { if (s.State == SS.Gone || s.State == SS.Dead || real && (World.Steigt(s) || s.Riding && s.Wagen != 0)) continue; long k = Key(F(s.X), F(s.Y)); if (!grid.TryGetValue(k, out var c)) grid[k] = c = pool.Count > 0 ? pool.Pop() : new(); c.Add(new Entry { S = s, U = u, R = s.State != SS.Ok ? RMan : real && s.Moving && r == RMan && !s.Riding && !s.Climbing && s.In < 0 && s.WayH < 0 && s.LeeId == 0 && u.FollowId == 0 && !u.Einsteigt && u.Spread > 0.45 && !Men.IsCrew(u) && u.State != US.Routed ? 1.15 : real && !u.Moving && s.Post >= 0 && Men.IsCrew(u) ? 0.36 : r }); }
        }
        var foot = GameMap.Speed[0]; bool PassF(double x, double y) => foot[map.TerrainAt(x, y)] > 0;
        foreach (var (u, b) in bodies)
        {
            double reach = b.A + b.R + RHorse + 1; bool moving = u.Moving && u.V > 0.3; double fx = Math.Cos(b.Heading), fy = Math.Sin(b.Heading);
            for (int gx = F(b.X - reach); gx <= F(b.X + reach); gx++) for (int gy = F(b.Y - reach); gy <= F(b.Y + reach); gy++)
            {
                if (!grid.TryGetValue(Key(gx, gy), out var c)) continue;
                foreach (var e in c)
                {
                    if (e.U == u) continue; var (g, nx, ny) = PointGap(b, e.S.X, e.S.Y, e.R); if (real && !e.S.Riding && e.S.State == SS.Ok && g < 0.1 && u.V > 0.5 && IsVehicle(u)) { if (g < -0.12) Treffer.Add((u, e.U, e.S, nx, ny, g)); if (map.DentAt(e.S.X, e.S.Y) < -0.6 || e.S.WeichBis > now) continue; } double margin = moving && (e.S.X - b.X) * fx + (e.S.Y - b.Y) * fy > 0 ? 1.2 : 0.1; if (g >= margin) continue;
                    double ox = nx, oy = ny; if (moving) { int side = -fy * nx + fx * ny >= 0 ? 1 : -1; ox = nx * 0.4 + -fy * side * 0.9; oy = ny * 0.4 + fx * side * 0.9; double l = Or(Hyp(ox, oy), 1); ox /= l; oy /= l; }
                    double push = Math.Min(margin - g, (moving ? 4 : 2) * dt + Math.Max(0, -g) * 0.8), x = e.S.X + ox * push, y = e.S.Y + oy * push; if (PassF(x, y)) { e.S.X = x; e.S.Y = y; }
                }
            }
        }
        foreach (var c in grid.Values) foreach (var e in c) foreach (int k in HousesNear(map, e.S.X, e.S.Y, e.R + 1))
        {
            var h = map.Houses[k]; double R = (h.W + h.H) * 0.5 + 1; if (Math.Abs(e.S.X - h.X) > R || Math.Abs(e.S.Y - h.Y) > R) continue; if (real ? e.S.In == k || e.S.Climbing : e.S.Cover >= 0 && cover.Points[e.S.Cover].House == k) continue;
            var (g, nx, ny) = HouseGap(h, e.S.X, e.S.Y, real && e.R < RHorse + 0.3 && e.U.Def.Mobility != "horse" ? 0.1 : e.R * 0.6); if (g >= 0) continue; double push = Math.Min(-g, 3 * dt + -g * 0.7), x = e.S.X + nx * push, y = e.S.Y + ny * push; if (PassF(x, y)) { e.S.X = x; e.S.Y = y; }
        }
        void Pair(in Entry a, in Entry b)
        {
            double dx = a.S.X - b.S.X, dy = a.S.Y - b.S.Y, min = a.R + b.R; if (dx > min || dx < -min || dy > min || dy < -min) return; double d = Hyp(dx, dy); if (d >= min) return;
            if (real && (a.S.Moving || b.S.Moving) && !a.S.Riding && !b.S.Riding)
            {
                // Zwei, die einander entgegenkommen oder sich kreuzen, weichen beide nach rechts aus, statt sich Brust an Brust zu schieben; an einem Stehenden geht man seitlich vorbei
                static (double x, double y) Hin(Soldier s) { double x = s.ZielX - s.X, y = s.ZielY - s.Y, l = Hyp(x, y); return s.Moving && l > 0.3 ? (x / l, y / l) : (0, 0); }
                var (ux, uy) = Hin(a.S); var (vx, vy) = Hin(b.S); if (ux * vx + uy * vy < 0.3 && (-(ux * dx + uy * dy) > 0.2 * d || vx * dx + vy * dy > 0.2 * d))
                {
                    if (d >= 0.95) return; double w = Math.Min((0.95 - d) / 2 + 0.02, 1.1 * dt); void Seit(Soldier s, double rx, double ry) { double qx = s.X - ry * w, qy = s.Y + rx * w; if (PassF(qx, qy)) { s.X = qx; s.Y = qy; } } Seit(a.S, ux, uy); Seit(b.S, vx, vy); return;
                }
            }
            double nx = d > 1e-4 ? dx / d : Math.Cos(a.S.Id), ny = d > 1e-4 ? dy / d : Math.Sin(a.S.Id), push = real && d > 2 * RMan ? Math.Min((min - d) / 2, 0.8 * dt) : Math.Min((min - d) / 2, real ? 1.5 * dt + (min - d) * 0.1 : 2.5 * dt + (min - d) * 0.25), ax = a.S.X + nx * push, ay = a.S.Y + ny * push, bx = b.S.X - nx * push, by = b.S.Y - ny * push;
            if (PassF(ax, ay)) { a.S.X = ax; a.S.Y = ay; } if (PassF(bx, by)) { b.S.X = bx; b.S.Y = by; }
        }
        foreach (var (k, c) in grid)
        {
            for (int i = 0; i < c.Count; i++) for (int j = i + 1; j < c.Count; j++) Pair(c[i], c[j]);
            long gx = k / 65536, gy = k % 65536; foreach (var (ox, oy) in NB) if (grid.TryGetValue(Key(gx + ox, gy + oy), out var n)) foreach (var a in c) foreach (var b in n) Pair(a, b);
        }
    }
    static readonly (int, int)[] NB = { (1, 0), (1, 1), (0, 1), (-1, 1) };
}
