using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>Loch in einer Hauswand (Seite, Lage längs, Höhe über dem Boden, Halbmesser). Deep = ganz durch, sonst Abplatzung</summary>
public struct WallHole { public int Side; public double U, Z, R; public bool Deep; }
/// <summary>Tür, Tor oder Bresche: Lage auf der Wand und Richtung nach aussen in Hauskoordinaten</summary>
public struct Door { public double X, Y, Nx, Ny, W, H; public int Side; }

public partial class House
{
    public readonly List<WallHole> Holes = new(); /** Kugelspuren seit dem letzten Bild */ public int Marks; public double[] DoorT = Array.Empty<double>(); /** nächster freier Augenblick je Tür */ public double[] Busy = Array.Empty<double>(); Door[]? doors;
    /// <summary>Fenster je Längswand und ihr Abstand</summary>
    public int WinN => Math.Max(1, (int)Math.Floor((W - 1.5) / 3.2)); public double WinStep => W / (WinN + 1);
    /// <summary>Haustür vorn, Hintertür, beim Stall zwei Tore, bei der Kirche das Portal im Turm</summary>
    public Door[] Doors
    {
        get
        {
            if (doors != null) return doors; double L = W / 2, B = H / 2; int n = WinN; double st = WinStep, dx = n > 1 ? -L + 1.5 * st : L * 0.55;
            doors = Kind switch
            {
                "church" => new[] { new Door { X = -L, Y = 0, Nx = -1, W = 1.9, H = 2.9, Side = 2 } },
                "barn" => new[] { new Door { X = 0, Y = -B, Ny = -1, W = 3.0, H = 2.8, Side = 0 }, new Door { X = 0, Y = B, Ny = 1, W = 3.0, H = 2.8, Side = 1 } },
                _ => new[] { new Door { X = dx, Y = -B, Ny = -1, W = 0.96, H = 2.02, Side = 0 }, new Door { X = n > 1 ? L - 1.5 * st : -L * 0.55, Y = B, Ny = 1, W = 0.92, H = 1.98, Side = 1 } }
            };
            DoorT = new double[doors.Length]; Array.Fill(DoorT, -99); Busy = new double[doors.Length + 64]; return doors;
        }
    }
    public (double x, double y) Out(double lx, double ly) { double c = Math.Cos(A), s = Math.Sin(A); return (X + lx * c - ly * s, Y + lx * s + ly * c); }
    /// <summary>alle Durchgänge: Türen und dazu weggeschossene Wandstücke</summary>
    public IEnumerable<(int id, Door d)> Ways()
    {
        var q = Doors; for (int i = 0; i < q.Length; i++) yield return (i, q[i]); if (Kind == "church") yield break;
        for (int i = 0; i < Walls.Length && i < 60; i++) { var w = Walls[i]; if (!w.Open) continue; double m = (w.A + w.B) / 2; yield return (q.Length + i, w.Side switch { 0 => new Door { X = m, Y = -H / 2, Ny = -1, W = 1.4, H = 2, Side = 0 }, 1 => new Door { X = m, Y = H / 2, Ny = 1, W = 1.4, H = 2, Side = 1 }, 2 => new Door { X = -W / 2, Y = m, Nx = -1, W = 1.4, H = 2, Side = 2 }, _ => new Door { X = W / 2, Y = m, Nx = 1, W = 1.4, H = 2, Side = 3 } }); }
    }
    /// <summary>Punkt (Hauskoordinaten) innerhalb der Wände</summary>
    public bool Inside(double x, double y, double rand = 0) { var (lx, ly) = Local(x, y); return Math.Abs(lx) < W / 2 - rand && Math.Abs(ly) < H / 2 - rand; }
    /// <summary>Einschlag merken; zu dicht beieinander liegende Löcher werden ein grösseres</summary>
    public void Pierce(double lx, double ly, double z, double R, bool deep)
    {
        double gy = H / 2 - Math.Abs(ly), gx = W / 2 - Math.Abs(lx); int side = gy <= gx ? (ly < 0 ? 0 : 1) : lx < 0 ? 2 : 3; double u = side < 2 ? lx : ly, half = side < 2 ? W / 2 : H / 2; R = Math.Min(R, 0.62); u = Clamp(u, -half + R + 0.3, half - R - 0.3); z = Clamp(z, 0.3 + R, Math.Max(0.35 + R, EaveH - R - 0.12));
        for (int i = 0; i < Holes.Count; i++) { var q = Holes[i]; if (q.Side != side || Hyp(q.U - u, q.Z - z) > (q.R + R) * 1.12) continue; if (deep || !q.Deep) { q.R = Math.Min(0.72, Math.Max(q.R, R) + 0.35 * Math.Min(q.R, R)); q.U = q.U * 0.7 + u * 0.3; q.Z = q.Z * 0.7 + z * 0.3; q.Deep |= deep; Holes[i] = q; } return; }
        if (Holes.Count > 70) { int k = Holes.FindIndex(q => !q.Deep); if (k < 0) return; Holes.RemoveAt(k); } Holes.Add(new WallHole { Side = side, U = u, Z = z, R = R, Deep = deep });
    }
}

/// <summary>
/// Wege der Männer durch Türen und Gräben. Häuser haben feste Wände: hinein und hinaus geht es nur einzeln durch eine Tür (oder eine Bresche).
/// Gräben überquert man nicht im Laufschritt: Wer hinüber will, steigt hinein und auf der anderen Seite wieder heraus; im Graben folgt man seinem Verlauf.
/// </summary>
public partial class World
{
    /// <summary>führt die Strecke durch ein stehendes Haus? r = Abstand zur Wand</summary>
    public bool HausQuer(double ax, double ay, double bx, double by, double r, bool nachgiebig = false)
    {
        double d = Hyp(bx - ax, by - ay); foreach (int k in Collide.HousesNear(Map, (ax + bx) / 2, (ay + by) / 2, d / 2 + r + 0.5)) { var h = Map.Houses[k]; if (!h.Ruin && Across(h, ax, ay, bx, by, nachgiebig ? Spielraum(h, ax, ay, bx, by, r) : r, out _)) return true; } return false;
    }
    /// <summary>Abstand, den ein Mann zur Wand hält; wer schon näher steht oder dicht an die Wand will, darf näher heran</summary>
    static double Spielraum(House h, double ax, double ay, double bx, double by, double r) { double Frei(double px, double py) { var (lx, ly) = h.Local(px, py); return Math.Max(Math.Abs(lx) - h.W / 2, Math.Abs(ly) - h.H / 2); } return Math.Max(0, Math.Min(r, Math.Min(Frei(ax, ay), Frei(bx, by)) - 0.03)); }
    readonly List<(House h, double r)> umHaus = new(); readonly List<(double x, double y)> umEck = new();
    /// <summary>
    /// Umweg um Häuser: Führt die gerade Linie durch ein Haus, sucht der Mann den kürzesten Weg über die Hausecken und geht von Anfang an auf die richtige Ecke zu,
    /// statt erst an der Wand abzubiegen. Der Entscheid hält eine Weile, damit niemand hin- und herpendelt.
    /// </summary>
    bool Umweg(Soldier s, ref double tx, ref double ty)
    {
        double x = s.X, y = s.Y, d = Hyp(tx - x, ty - y); if (d < 0.3) return false; if (!HausQuer(x, y, tx, ty, 0.55, true)) { s.EckT = 0; return false; }
        if (Time < s.EckT && Hyp(s.EckZx - tx, s.EckZy - ty) < 4) { if (Hyp(s.EckX - x, s.EckY - y) > 0.45 && !HausQuer(x, y, s.EckX, s.EckY, 0.55, true)) { tx = s.EckX; ty = s.EckY; return true; } }
        umHaus.Clear(); umEck.Clear(); double zx = tx, zy = ty; foreach (int k in Collide.HousesNear(Map, (x + tx) / 2, (y + ty) / 2, d / 2 + 14))
        {
            var h = Map.Houses[k]; if (h.Ruin) continue;
            umHaus.Add((h, Spielraum(h, x, y, tx, ty, 0.55))); if (umHaus.Count >= 12) break;
        }
        umEck.Add((x, y)); umEck.Add((tx, ty)); foreach (var (h, _) in umHaus) foreach (var (sx, sy) in Ecken) { var (cx, cy) = h.Out(sx * (h.W / 2 + 0.7), sy * (h.H / 2 + 0.7)); if (GameMap.Speed[0][Map.TerrainAt(cx, cy)] <= 0) continue; bool zu = false; foreach (var (o, _) in umHaus) if (o != h && o.Inside(cx, cy, -0.35)) { zu = true; break; } if (!zu) umEck.Add((cx, cy)); }
        int n = umEck.Count; Span<double> w = stackalloc double[n]; Span<int> von = stackalloc int[n]; Span<bool> fertig = stackalloc bool[n]; for (int i = 0; i < n; i++) { w[i] = 1e9; von[i] = -1; } w[0] = 0;
        for (; ; )
        {
            int b = -1; for (int i = 0; i < n; i++) if (!fertig[i] && w[i] < 1e8 && (b < 0 || w[i] + Hyp(umEck[i].x - zx, umEck[i].y - zy) < w[b] + Hyp(umEck[b].x - zx, umEck[b].y - zy))) b = i; if (b < 0) return false; if (b == 1) break; fertig[b] = true;
            for (int i = 1; i < n; i++) { if (fertig[i]) continue; double e = w[b] + Hyp(umEck[i].x - umEck[b].x, umEck[i].y - umEck[b].y) + (i > 1 ? 0.3 : 0); if (e >= w[i]) continue; bool zu = false; foreach (var (h, r) in umHaus) if (Across(h, umEck[b].x, umEck[b].y, umEck[i].x, umEck[i].y, r, out _)) { zu = true; break; } if (zu) continue; w[i] = e; von[i] = b; }
        }
        int z = 1; while (von[z] > 0) { z = von[z]; } if (z == 1) { s.EckT = 0; return false; } if (Hyp(umEck[z].x - x, umEck[z].y - y) < 0.45) { int q = 1; while (von[q] != z) q = von[q]; z = q; }
        tx = umEck[z].x; ty = umEck[z].y; s.EckX = tx; s.EckY = ty; s.EckZx = zx; s.EckZy = zy; s.EckT = Time + 2.5; return true;
    }
    static readonly (int, int)[] Ecken = { (-1, -1), (1, -1), (1, 1), (-1, 1) };
    /// <summary>führt die Strecke durch den um r erweiterten Grundriss?</summary>
    static bool Across(House h, double ax, double ay, double bx, double by, double r, out double t)
    {
        var p = h.Local(ax, ay); var q = h.Local(bx, by); double t0 = 0, t1 = 1, dx = q.x - p.x, dy = q.y - p.y; t = 0; foreach (var (o, v, half) in new[] { (p.x, dx, h.W / 2 + r), (p.y, dy, h.H / 2 + r) }) { if (Math.Abs(v) < 1e-9) { if (Math.Abs(o) > half) return false; continue; } double a = (-half - o) / v, b = (half - o) / v; if (a > b) (a, b) = (b, a); t0 = Math.Max(t0, a); t1 = Math.Min(t1, b); } t = t0; return t1 - t0 > 1e-3;
    }
    /// <summary>Lenkt den Mann zur Tür; true = er wartet oder geht gerade hindurch</summary>
    public bool DoorWay(Unit u, Soldier s, ref double tx, ref double ty)
    {
        if (s.In >= 0) { var h0 = Map.Houses[s.In]; if (h0.Ruin || !h0.Inside(s.X, s.Y, -0.9)) s.In = -1; }
        int to = -1; if (s.Cover >= 0 && Cover.Points[s.Cover] is { House: >= 0 } cp && Hyp(cp.X - tx, cp.Y - ty) < 0.6) to = cp.House;
        if (to < 0)
        {
            // Zielpunkt liegt zufällig in einem Haus: davor stehen bleiben
            foreach (int k in Collide.HousesNear(Map, tx, ty, 1)) { var h = Map.Houses[k]; if (h.Ruin || !h.Inside(tx, ty, -0.3)) continue; var (g, nx, ny) = Collide.HouseGap(h, tx, ty, 0.25); if (g < 0) { tx -= nx * g; ty -= ny * g; } }
            if (s.In < 0) { Umweg(s, ref tx, ref ty); return false; }
        }
        if (s.In == to) return false; int hi = s.In >= 0 ? s.In : to; var hs = Map.Houses[hi]; if (hs.Ruin) return false; bool leave = s.In >= 0; double ox = s.X, oy = s.Y;
        if (s.WayH != hi || s.Way < 0 || Time > s.WayT)
        {
            // Tür wählen: kurzer Weg, aber nicht die dem Feind zugewandte, wenn geschossen wird; nach langem Warten eine andere
            int old = s.WayH == hi && Time > s.WayT ? s.Way : -1; double best = 1e9; s.WayH = hi; s.Way = -1; s.WayT = Time + 16 + 6 * s.Nerve; double fx = Math.Cos(u.Threat), fy = Math.Sin(u.Threat), ca = Math.Cos(hs.A), sa = Math.Sin(hs.A);
            foreach (var (id, d) in hs.Ways()) { var a = hs.Out(d.X + d.Nx * 0.9, d.Y + d.Ny * 0.9); double face = (d.Nx * ca - d.Ny * sa) * fx + (d.Nx * sa + d.Ny * ca) * fy, e = Hyp(a.x - ox, a.y - oy) + (leave ? 0.8 : 0.4) * Hyp(a.x - tx, a.y - ty) + (u.Alert && face > 0.35 ? 9 : 0) + (id == old ? 30 : 0) + (GameMap.Speed[0][Map.TerrainAt(a.x, a.y)] <= 0 ? 60 : 0) + (BarrierAcross(ox, oy, a.x, a.y, out _, out _) != null ? 5 : 0); if (e < best) { best = e; s.Way = id; } } if (s.Way < 0) return false;
        }
        Door w = default; foreach (var (id, d) in hs.Ways()) if (id == s.Way) w = d; if (w.H == 0) { s.Way = -1; return false; } double side = w.W > 2 ? ((s.Id % 3) - 1) * w.W * 0.28 : 0, px = w.X - w.Ny * side, py = w.Y + w.Nx * side; var outer = hs.Out(px + w.Nx * 0.85, py + w.Ny * 0.85); var inner = hs.Out(px - w.Nx * 0.85, py - w.Ny * 0.85); var (from, dest) = leave ? (inner, outer) : (outer, inner); double dd = Hyp(from.x - s.X, from.y - s.Y);
        if (dd > 0.45) { tx = from.x; ty = from.y; if (!leave) Umweg(s, ref tx, ref ty); if (dd < 3.2 && dd > 1.0 && s.Way < hs.Busy.Length && Time < hs.Busy[s.Way] && s.Id % 2 == 0) { s.Moving = false; s.Sp = 0; s.Prone = false; s.Kneel = u.Alert; return true; } return false; }
        if (Time < hs.Busy[s.Way]) { s.Moving = false; s.Sp = 0; s.Prone = false; s.Kneel = u.Alert; s.Face = Math.Atan2(dest.y - s.Y, dest.x - s.X); return true; }
        bool run = u.Alert && u.State != US.Pinned; hs.Busy[s.Way] = Time + (w.W > 1.2 ? 0.30 : run ? 0.55 : 0.85); if (s.Way < hs.DoorT.Length) hs.DoorT[s.Way] = Time; s.ClimbK = "door"; s.ClimbDur = run ? 0.75 : 1.25; s.ClimbT = 0; s.ClX0 = s.X; s.ClY0 = s.Y; s.ClX1 = dest.x; s.ClY1 = dest.y; s.Face = Math.Atan2(dest.y - s.Y, dest.x - s.X); s.In = leave ? -1 : hi; s.Way = -1; s.Moving = true; return true;
    }

    // ------------------------------------------------------------ Graben

    /// <summary>Lenkt den Mann am und im Graben; true = er steigt gerade hinein oder hinaus</summary>
    public bool TrenchWay(Unit u, Soldier s, ref double tx, ref double ty)
    {
        if (Map.Dents.Count == 0) return false; double d = Hyp(tx - s.X, ty - s.Y); if (d < 0.15) return false; double here = Map.TrenchGap(s.X, s.Y, out double deep), ux = (tx - s.X) / d, uy = (ty - s.Y) / d;
        if (here < -0.08 && deep > 0.55)
        {
            double goal = Map.TrenchGap(tx, ty, out double gd); if (goal < 0.02 && gd > 0.5)
            {
                // beide im Graben: gerade, wenn die Linie drin bleibt, sonst von Stück zu Stück
                if (Straight(s.X, s.Y, tx, ty)) return false; if (Time >= s.TrT || s.TrX == 0) { s.TrT = Time + 0.9; (s.TrX, s.TrY) = AlongTrench(s.X, s.Y, tx, ty); } if (s.TrX != 0) { if (Hyp(s.TrX - s.X, s.TrY - s.Y) < 0.4) { s.TrT = 0; (s.TrX, s.TrY) = AlongTrench(s.X, s.Y, tx, ty); } if (s.TrX != 0) { tx = s.TrX; ty = s.TrY; return false; } }
            }
            // hinaus: erst wenn die Wand vor ihm steht
            if (Map.TrenchGap(s.X + ux * 0.42, s.Y + uy * 0.42, out _) < -0.02) return false; double e = 0.4; while (e < 2.2 && Map.TrenchGap(s.X + ux * e, s.Y + uy * e, out _) < 0.34) e += 0.1; double lx = s.X + ux * e, ly = s.Y + uy * e; if (!Free(lx, ly)) return false;
            if (Time < s.TrOut) { s.Moving = false; s.Sp = 0; return true; } Step(s, "raus", (0.7 + 0.85 * deep) * (1.2 - 0.3 * s.Stam) * s.Pace, lx, ly); return true;
        }
        // draussen: Kante voraus?
        double next = Map.TrenchGap(s.X + ux * 0.5, s.Y + uy * 0.5, out double dn); if (next > 0.10 || dn < 0.55 || here < next) return false; double q = 0.4; while (q < 1.8 && Map.TrenchGap(s.X + ux * q, s.Y + uy * q, out _) > -0.30 && q < d + 0.9) q += 0.1; double ix = s.X + ux * q, iy = s.Y + uy * q; if (Map.TrenchGap(ix, iy, out double di) > -0.12) { (ix, iy) = Map.TrenchMid(ix, iy); if (Map.TrenchGap(ix, iy, out di) > -0.12) return false; }
        Step(s, "rein", (0.55 + 0.45 * di) * s.Pace, ix, iy); s.TrOut = Time + s.ClimbDur + 0.25 + 0.5 * s.Nerve; return true;
    }
    bool Free(double x, double y) => GameMap.Speed[0][Map.TerrainAt(x, y)] > 0 && !Collide.HousesNear(Map, x, y, 1).Any(k => Collide.HouseGap(Map.Houses[k], x, y, 0.15).g < 0);
    static void Step(Soldier s, string k, double dur, double x, double y) { s.ClimbK = k; s.ClimbDur = dur; s.ClimbT = 0; s.ClX0 = s.X; s.ClY0 = s.Y; s.ClX1 = x; s.ClY1 = y; s.Face = Math.Atan2(y - s.Y, x - s.X); s.Moving = true; s.Prone = s.Kneel = false; }
    bool Straight(double ax, double ay, double bx, double by) { double L = Hyp(bx - ax, by - ay); int n = (int)(L / 0.3) + 1; for (int i = 1; i < n; i++) if (Map.TrenchGap(ax + (bx - ax) * i / n, ay + (by - ay) * i / n, out _) > -0.02) return false; return true; }
    /// <summary>Breitensuche über die Grabenstücke; nächster Punkt auf dem Weg, (0, 0) wenn keine Verbindung besteht</summary>
    (double, double) AlongTrench(double x, double y, double tx, double ty)
    {
        var l = Map.TrenchesNear((x + tx) / 2, (y + ty) / 2, Hyp(tx - x, ty - y) / 2 + 14); if (l.Count == 0) return (0, 0); int a = -1, b = -1; double da = 9e9, db = 9e9; for (int i = 0; i < l.Count; i++) { double p = Seg(l[i], x, y, out _, out _), q = Seg(l[i], tx, ty, out _, out _); if (p < da) { da = p; a = i; } if (q < db) { db = q; b = i; } } if (a == b) { return (0, 0); }
        var from = new int[l.Count]; Array.Fill(from, -1); var qu = new Queue<int>(); qu.Enqueue(b); from[b] = b; while (qu.Count > 0) { int c = qu.Dequeue(); if (c == a) break; for (int j = 0; j < l.Count; j++) { if (from[j] >= 0) continue; if (Join(l[c], l[j], out _, out _) < l[c].R * 0.6 + l[j].R * 0.6 + 0.35) { from[j] = c; qu.Enqueue(j); } } } if (from[a] < 0) return (0, 0);
        // so weit voraus wie möglich, ohne die Wand zu schneiden
        double bx = 0, by = 0; int cur = a; for (int guard = 0; guard < 6 && cur != b; guard++) { int nx = from[cur]; Join(l[cur], l[nx], out double jx, out double jy); if (guard > 0 && !Straight(x, y, jx, jy)) break; bx = jx; by = jy; cur = nx; if (Straight(x, y, l[cur].X, l[cur].Y)) { bx = l[cur].X; by = l[cur].Y; } } return (bx, by);
    }
    static double Seg(Dent q, double x, double y, out double px, out double py) { double c = Math.Cos(q.A), s = Math.Sin(q.A), t = Clamp((x - q.X) * c + (y - q.Y) * s, -q.L, q.L); px = q.X + c * t; py = q.Y + s * t; return Hyp(px - x, py - y); }
    static double Join(Dent a, Dent b, out double x, out double y) { double best = 1e9; x = y = 0; foreach (double t in new[] { -1.0, -0.5, 0, 0.5, 1 }) { double ax = a.X + Math.Cos(a.A) * a.L * t, ay = a.Y + Math.Sin(a.A) * a.L * t, d = Seg(b, ax, ay, out double px, out double py); if (d < best) { best = d; x = (ax + px) / 2; y = (ay + py) / 2; } double bx = b.X + Math.Cos(b.A) * b.L * t, by = b.Y + Math.Sin(b.A) * b.L * t; d = Seg(a, bx, by, out px, out py); if (d < best) { best = d; x = (bx + px) / 2; y = (by + py) / 2; } } return best; }
}

public partial class GameMap
{
    /// <summary>Abstand zur Grabenwand (negativ = im Graben) und Tiefe dort; 9 = kein Graben in der Nähe</summary>
    public double TrenchGap(double x, double y, out double depth) { depth = 0; return Dents.Count == 0 || !dentGrid.TryGetValue(DKey(x, y), out var g) ? 9 : Wall(g, x, y, out depth, out _); }
    public (double x, double y) TrenchMid(double x, double y) { double best = 1e9, bx = x, by = y; if (dentGrid.TryGetValue(DKey(x, y), out var g)) foreach (var q in g) { if (q.Kind is not (DK.Trench or DK.Hole)) continue; double c = Math.Cos(q.A), s = Math.Sin(q.A), t = Clamp((x - q.X) * c + (y - q.Y) * s, -q.L, q.L), px = q.X + c * t, py = q.Y + s * t, d = Hyp(px - x, py - y); if (d < best) { best = d; bx = px; by = py; } } return (bx, by); }
    public List<Dent> TrenchesNear(double x, double y, double r) { var o = new List<Dent>(); foreach (var q in Dents) if (q.Kind is DK.Trench or DK.Hole && q.D > 0.4 && Math.Abs(q.X - x) < r + 3 && Math.Abs(q.Y - y) < r + 3) o.Add(q); return o; }
}
