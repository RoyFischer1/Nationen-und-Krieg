using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Wegnetz der 3D-Fassung: 4-m-Raster statt 25 m. Kennt Hausgrundrisse mit Abstand je Fahrzeugbreite, Mauern, Hecken,
/// Zäune, Wracks, Lager, die genaue Fahrbahn und Brücken. Stehende Fahrzeuge kommen vor jeder Suche dazu.
/// </summary>
public class Nav
{
    public const double C = 4; const int K = 5; // foot, horse, wheel, track, towed
    static readonly double[] Clear = { 0.45, 1.0, 1.9, 2.1, 2.2 };
    readonly World w; readonly GameMap m; public readonly int W, H; readonly float[][] cost = new float[K][]; readonly float[] dyn, g; readonly int[] came, stamp, dynAt; int run, dynRun; readonly PriorityQueue<int, float> heap = new(); readonly List<(double x, double y, double r)> solid = new();

    public Nav(World world)
    {
        w = world; m = w.Map; W = (int)Math.Ceiling(m.Width / C); H = (int)Math.Ceiling(m.Height / C); for (int k = 0; k < K; k++) cost[k] = new float[W * H]; dyn = new float[W * H]; g = new float[W * H]; came = new int[W * H]; stamp = new int[W * H]; dynAt = new int[W * H];
        foreach (var n in World.Both) { var q = m.Hq[(int)n]; int s = n == Nation.DE ? 1 : -1; foreach (var (dx, dy, r) in new[] { (-8.0, -9.0, 4.2), (-9.0, 6.0, 4.2), (3.0, 15.0, 4.2), (9.0, 0.0, 3.6), (-2.0, -19.0, 3.4), (7.0, -11.0, 2.6) }) solid.Add((q.X + dx * s, q.Y + dy, r)); } Build(0, 0, W - 1, H - 1);
    }
    /// <summary>Hindernis dazu (Wrack, Gebäude, Stützpunkt)</summary>
    public void AddSolid(double x, double y, double r) { solid.Add((x, y, r)); Refresh(x, y, r + 4); }
    public void RemoveSolid(double x, double y) { if (solid.RemoveAll(s => Hyp(s.x - x, s.y - y) < 0.5) > 0) Refresh(x, y, 20); }
    public void Refresh(double x, double y, double r) => Build((int)((x - r) / C), (int)((y - r) / C), (int)((x + r) / C), (int)((y + r) / C));

    void Build(int x0, int y0, int x1, int y1)
    {
        x0 = Math.Max(0, x0); y0 = Math.Max(0, y0); x1 = Math.Min(W - 1, x1); y1 = Math.Min(H - 1, y1); if (x1 < x0 || y1 < y0) return;
        for (int j = y0; j <= y1; j++) for (int i = x0; i <= x1; i++)
        {
            double x = (i + 0.5) * C, y = (j + 0.5) * C; int t = m.TerrainAt(x, y); bool edge = false; if (t != GameMap.BRIDGE && t != GameMap.FORD) foreach (var (ex, ey) in new[] { (-1.6, -1.6), (1.6, -1.6), (-1.6, 1.6), (1.6, 1.6) }) if (m.TerrainAt(x + ex, y + ey) == GameMap.RIVER) edge = true; for (int k = 0; k < K; k++) { double f = edge ? 0 : GameMap.Speed[k][t] * (m.Winter ? m.Schnee(x, y, k, t) : 1); if (t == GameMap.BRIDGE && m.Flow?.On(x, y, -0.4) == null) f = 0; cost[k][j * W + i] = f <= 0 ? 0 : (float)(1 / f); }
        }
        void Area(double cx, double cy, double r, Action<int, double, double> a) { for (int j = Math.Max(y0, (int)((cy - r) / C)); j <= Math.Min(y1, (cy + r) / C); j++) for (int i = Math.Max(x0, (int)((cx - r) / C)); i <= Math.Min(x1, (cx + r) / C); i++) a(j * W + i, (i + 0.5) * C, (j + 0.5) * C); }
        foreach (var h in m.Houses) { double R = Hyp(h.W, h.H) / 2 + 6; if (h.X + R < x0 * C || h.X - R > (x1 + 1) * C || h.Y + R < y0 * C || h.Y - R > (y1 + 1) * C) continue; Area(h.X, h.Y, R, (c, x, y) => { double d = Collide.HouseGap(h, x, y, 0).g; for (int k = 0; k < K; k++) { if (h.Ruin) { if (d < 0.5) cost[k][c] *= k == 0 ? 1.8f : k == 3 ? 2.5f : 8; continue; } double r = Clear[k] + (k > 1 ? 0.6 : 0.3); if (d < r) cost[k][c] = 0; else if (d < r + 2.5) cost[k][c] *= k > 1 ? 1.7f : 1.15f; } }); }
        foreach (var b in m.Barriers)
        {
            double dx = b.X1 - b.X0, dy = b.Y1 - b.Y0, L = Hyp(dx, dy), l2 = Or(L * L, 1), mx = (b.X0 + b.X1) / 2, my = (b.Y0 + b.Y1) / 2; float[] p = b.Kind == "wall" || b.Kind == "ruin" ? new[] { 5f, 10f, 160f, 35f, 160f } : b.Kind == "wire" ? new[] { 9f, 30f, 60f, 1.6f, 60f } : b.Kind == "hedge" ? new[] { 4f, 5f, 90f, 3f, 90f } : new[] { 3.5f, 4f, 16f, 1.6f, 60f };
            Area(mx, my, L / 2 + 4, (c, x, y) => { double t = Math.Clamp(((x - b.X0) * dx + (y - b.Y0) * dy) / l2, 0, 1), d = Hyp(x - b.X0 - dx * t, y - b.Y0 - dy * t); if (d < C * 0.62) for (int k = 0; k < K; k++) cost[k][c] *= p[k]; });
        }
        // Gräben: Männer brauchen Zeit hinein und hinaus, Räder kommen gar nicht hinüber
        foreach (var q in m.Dents) { if (q.Kind != DK.Trench || q.D < 0.7) continue; double c0 = Math.Cos(q.A), s0 = Math.Sin(q.A); Area(q.X, q.Y, q.L + q.R + 3, (c, x, y) => { double t = Math.Clamp((x - q.X) * c0 + (y - q.Y) * s0, -q.L, q.L), d = Hyp(x - q.X - c0 * t, y - q.Y - s0 * t) - q.R; if (d < C * 0.55) { cost[0][c] *= 1.7f; cost[1][c] *= 4; cost[2][c] *= 12; cost[3][c] *= 1.5f; cost[4][c] *= 12; } }); }
        foreach (var (sx, sy, r) in solid) Area(sx, sy, r + 4, (c, x, y) => { double d = Hyp(x - sx, y - sy) - r; for (int k = 0; k < K; k++) if (d < Clear[k]) cost[k][c] = 0; else if (d < Clear[k] + 2) cost[k][c] *= 1.5f; });
    }

    public bool Pass(int k, double x, double y) { int i = (int)(x / C), j = (int)(y / C); return x >= 0 && y >= 0 && i < W && j < H && cost[k][j * W + i] > 0; }
    int Nearest(int k, double x, double y, int max)
    {
        int cx = Math.Clamp((int)(x / C), 0, W - 1), cy = Math.Clamp((int)(y / C), 0, H - 1); if (cost[k][cy * W + cx] > 0) return cy * W + cx; int best = -1; double bd = 1e9;
        for (int r = 1; r <= max && best < 0; r++) for (int j = Math.Max(0, cy - r); j <= Math.Min(H - 1, cy + r); j++) for (int i = Math.Max(0, cx - r); i <= Math.Min(W - 1, cx + r); i++) { if (Math.Max(Math.Abs(i - cx), Math.Abs(j - cy)) != r || cost[k][j * W + i] <= 0) continue; double d = Hyp((i + 0.5) * C - x, (j + 0.5) * C - y); if (d < bd) { bd = d; best = j * W + i; } } return best;
    }
    static readonly (int dx, int dy, float l)[] Dirs = { (1, 0, 1), (-1, 0, 1), (0, 1, 1), (0, -1, 1), (1, 1, 1.41421f), (1, -1, 1.41421f), (-1, 1, 1.41421f), (-1, -1, 1.41421f) };

    /// <summary>Weg ohne Startpunkt; goalHouse = Haus, das betreten werden soll</summary>
    public List<Pt> Find(int k, double sx, double sy, double tx, double ty, int self = -1, bool avoid = true)
    {
        var f = cost[k]; int start = Nearest(k, sx, sy, 8), goal = Nearest(k, tx, ty, 14); if (start < 0 || goal < 0) return new(); bool exact = Pass(k, tx, ty); dynRun++;
        if (avoid) foreach (var b in w.CollBodies)
        {
            // stehende Fahrzeuge umfahren, fahrende machen selbst Platz
            if (b.Id == self || b.Id == self + World.TowId || b.V > 0.6) continue; double R = b.A + b.R + (k <= 1 ? 0.4 : 1.6); if (Hyp(b.X - sx, b.Y - sy) > 260) continue;
            for (int j = Math.Max(0, (int)((b.Y - R) / C)); j <= Math.Min(H - 1, (b.Y + R) / C); j++) for (int i = Math.Max(0, (int)((b.X - R) / C)); i <= Math.Min(W - 1, (b.X + R) / C); i++) if (Collide.PointGap(b, (i + 0.5) * C, (j + 0.5) * C, 0).g < (k <= 1 ? 0.3 : 1.7)) { int c = j * W + i; dynAt[c] = dynRun; dyn[c] = k <= 1 ? 3 : 14; }
        }
        run++; heap.Clear(); g[start] = 0; stamp[start] = run; came[start] = -1; int hx = goal % W, hy = goal / W; heap.Enqueue(start, 0); bool ok = false; int n = 0;
        while (heap.TryDequeue(out int cur, out float pr))
        {
            if (cur == goal) { ok = true; break; } int cx = cur % W, cy = cur / W; float gc = g[cur]; float h0 = Heur(cx, cy, hx, hy); if (pr > gc + h0 + 0.01f) continue; if (++n > 90000) break;
            foreach (var (dx, dy, l) in Dirs)
            {
                int nx = cx + dx, ny = cy + dy; if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue; int ni = ny * W + nx; float c = f[ni]; if (c <= 0) continue; if (dx != 0 && dy != 0 && (f[cy * W + nx] <= 0 || f[ny * W + cx] <= 0)) continue; if (dynAt[ni] == dynRun) c *= dyn[ni];
                float q = gc + l * (c + f[cur]) * 0.5f; if (stamp[ni] == run && q >= g[ni]) continue; g[ni] = q; stamp[ni] = run; came[ni] = cur; heap.Enqueue(ni, q + Heur(nx, ny, hx, hy));
            }
        }
        if (!ok) return new(); var cells = new List<int>(); for (int c = goal; c != -1; c = came[c]) cells.Add(c); cells.Reverse(); var pts = cells.Select(c => new Pt((c % W + 0.5) * C, (c / W + 0.5) * C)).ToList(); pts[0] = new Pt(sx, sy); if (exact) { if (pts.Count > 1) pts[^1] = new Pt(tx, ty); else pts.Add(new Pt(tx, ty)); }
        var res = Pull(k, pts); return k >= 2 && m.Flow != null ? m.Flow.Align(res, sx, sy, (x, y) => Pass(k, x, y)) : res;
    }
    static float Heur(int x, int y, int hx, int hy) { int a = Math.Abs(x - hx), b = Math.Abs(y - hy); return (Math.Max(a, b) + 0.41421f * Math.Min(a, b)) * 1.04f; }
    /// <summary>Kosten der geraden Strecke oder unendlich, wenn sie blockiert ist</summary>
    double Line(int k, Pt a, Pt b)
    {
        double L = Hyp(b.X - a.X, b.Y - a.Y), s = 0; int n = Math.Max(1, (int)Math.Ceiling(L / 1.6)); for (int i = 0; i <= n; i++) { double x = a.X + (b.X - a.X) * i / n, y = a.Y + (b.Y - a.Y) * i / n; int c = Math.Clamp((int)(y / C), 0, H - 1) * W + Math.Clamp((int)(x / C), 0, W - 1); float q = cost[k][c]; if (q <= 0) return i == 0 ? L * 4 : double.PositiveInfinity; if (dynAt[c] == dynRun) q *= dyn[c]; s += q; } return s / (n + 1) * L;
    }
    List<Pt> Pull(int k, List<Pt> p)
    {
        var o = new List<Pt>(); int a = 0; while (a < p.Count - 1) { int best = a + 1; double run = 0; for (int j = a + 1; j < p.Count && j - a < 70; j++) { run += Line(k, p[j - 1], p[j]); if (Line(k, p[a], p[j]) <= run * 1.015 + 0.05) best = j; } o.Add(p[best]); a = best; }
        // auf der Strasse rechts fahren, damit Gegenverkehr aneinander vorbeikommt
        if (k >= 2) { var r = new List<Pt>(o); for (int i = 0; i < o.Count - 1; i++) { var q0 = i == 0 ? p[0] : o[i - 1]; var q1 = o[i]; var q2 = o[i + 1]; double L1 = Or(Hyp(q1.X - q0.X, q1.Y - q0.Y), 1), L2 = Or(Hyp(q2.X - q1.X, q2.Y - q1.Y), 1), dx = (q1.X - q0.X) / L1 + (q2.X - q1.X) / L2, dy = (q1.Y - q0.Y) / L1 + (q2.Y - q1.Y) / L2, l = Hyp(dx, dy); if (l < 0.5 || m.TerrainAt(q1.X, q1.Y) != 3) continue; for (double off = 1.9; off > 0.5; off -= 0.6) { double x = q1.X - dy / l * off, y = q1.Y + dx / l * off; if (!Pass(k, x, y) || cost[k][(int)(y / C) * W + (int)(x / C)] > 3) continue; r[i] = new Pt(x, y); break; } } o = r; }
        return o;
    }
}
