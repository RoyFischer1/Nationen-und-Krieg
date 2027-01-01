using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>niedergefahrener Feldgegenstand: bleibt als platte Spur liegen</summary>
public struct Squashed { public double X, Y, A, S; public string Kind; }

public partial class GameMap
{
    public readonly List<Squashed> Squash = new(); /** umgefahrene Bäume (Index in Trees) */ public readonly HashSet<int> Felled = new(); public int SquashRev;

    /// <summary>Alles, was in der Flussaue stünde, weg vom Wasser: Häuser rücken ans Ufer oder fallen weg, samt Hof, Zaun und Bäumen</summary>
    public void ClearBanks()
    {
        if (Flow == null || River.Count == 0) return; const double Dry = 39; double D(double x, double y) => Flow.Dist(x, y);
        double Low(House h, double x, double y) { double ca = Math.Cos(h.A), sa = Math.Sin(h.A), lo = 1e9; foreach (int i in new[] { -1, 0, 1 }) foreach (int j in new[] { -1, 0, 1 }) { double lx = i * h.W / 2, ly = j * h.H / 2; lo = Math.Min(lo, D(x + lx * ca - ly * sa, y + lx * sa + ly * ca)); } return lo; }
        foreach (var h in Houses.ToList())
        {
            double lo = Low(h, h.X, h.Y); if (lo >= Dry) continue; double ca = Math.Cos(h.A), sa = Math.Sin(h.A), rad = Hyp(h.W, h.H) / 2 + 20;
            // Hof und Zaun gehören zum Haus
            foreach (var y in Yards.Where(y => Math.Abs(y.A - h.A) < 1e-9 && Hyp(y.X - h.X, y.Y - h.Y) < 22).ToList()) { Trees.RemoveAll(t => Hyp(t.X - y.X, t.Y - y.Y) < Hyp(y.W, y.H) / 2 + 2 && Math.Abs((t.X - y.X) * Math.Cos(y.A) + (t.Y - y.Y) * Math.Sin(y.A)) < y.W / 2 + 1); Yards.Remove(y); }
            Barriers.RemoveAll(b => { double mx = (b.X0 + b.X1) / 2 - h.X, my = (b.Y0 + b.Y1) / 2 - h.Y, lx = Math.Abs(mx * ca + my * sa), ly = Math.Abs(-mx * sa + my * ca), an = Math.Atan2(b.Y1 - b.Y0, b.X1 - b.X0) - h.A; bool par = Math.Abs(Math.Sin(2 * an)) < 0.02; return par && lx < h.W / 2 + (h.Kind == "church" ? 16 : 7) && ly < h.H / 2 + 24 && Hyp(mx, my) < rad; });
            double e = 1, gx = D(h.X + e, h.Y) - D(h.X - e, h.Y), gy = D(h.X, h.Y + e) - D(h.X, h.Y - e), l = Hyp(gx, gy); if (l < 1e-6) { gx = 1; gy = 0; l = 1; } bool ok = false;
            foreach (int dir in new[] { 1, -1 }) { for (double m = 1; m < 75 && !ok; m += 2) { double x = h.X + gx / l * m * dir, y = h.Y + gy / l * m * dir; if (Low(h, x, y) < Dry) continue; if (x < 20 || y < 20 || x > Width - 20 || y > Height - 20) break; double r = Hyp(h.W, h.H) / 2; if (RoadGap(x, y) < h.H / 2 + 5 || Zones.Any(z => Hyp(z.Site.X - x, z.Site.Y - y) < r + 18) || Houses.Any(o => o != h && Hyp(o.X - x, o.Y - y) < r + Hyp(o.W, o.H) / 2 + 1) || Barriers.Any(b => DistToPolyline(x, y, new List<Pt> { new(b.X0, b.Y0), new(b.X1, b.Y1) }) < r + 0.5)) continue; h.X = x; h.Y = y; ok = true; } if (ok) break; }
            if (!ok) Houses.Remove(h);
        }
        Yards.RemoveAll(y => D(y.X, y.Y) < Hyp(y.W, y.H) / 2 + 32); Trees.RemoveAll(t => D(t.X, t.Y) < 33);
        for (int i = Barriers.Count - 1; i >= 0; i--)
        {
            // trockenen Teil des Zauns behalten
            var b = Barriers[i]; double L = Hyp(b.X1 - b.X0, b.Y1 - b.Y0); int n = Math.Max(2, (int)L); double t0 = -1, b0 = 0, b1 = 0; for (int k = 0; k <= n + 1; k++) { double t = Math.Min(1, (double)k / n); bool dry = k <= n && D(b.X0 + (b.X1 - b.X0) * t, b.Y0 + (b.Y1 - b.Y0) * t) > 33; if (dry && t0 < 0) t0 = t; if (!dry && t0 >= 0) { double te = Math.Min(1, (double)(k - 1) / n); if (te - t0 > b1 - b0) { b0 = t0; b1 = te; } t0 = -1; } }
            if (b0 <= 0 && b1 >= 1) continue; Barriers.RemoveAt(i); if ((b1 - b0) * L > 4) Barriers.Insert(i, new Barrier { X0 = b.X0 + (b.X1 - b.X0) * b0, Y0 = b.Y0 + (b.Y1 - b.Y0) * b0, X1 = b.X0 + (b.X1 - b.X0) * b1, Y1 = b.Y0 + (b.Y1 - b.Y0) * b1, Kind = b.Kind });
        }
        HouseGrid = null;
    }
    /// <summary>Zäune, Hecken und Mauern enden an der Hauswand, statt durch das Haus zu laufen</summary>
    public void CutBarriers()
    {
        HouseGrid = null; for (int i = Barriers.Count - 1; i >= 0; i--)
        {
            var b = Barriers[i]; double L = Hyp(b.X1 - b.X0, b.Y1 - b.Y0); int n = Math.Max(2, (int)(L / 0.4)); Pt At(int k) => new(b.X0 + (b.X1 - b.X0) * k / n, b.Y0 + (b.Y1 - b.Y0) * k / n); bool Free(Pt q) => !Collide.HousesNear(this, q.X, q.Y, 1).Any(h => Collide.HouseGap(Houses[h], q.X, q.Y, 0).g < (b.Kind == "hedge" ? 0.5 : 0)); var parts = new List<Barrier>(); int from = -1; bool cut = false;
            for (int k = 0; k <= n + 1; k++) { bool f = k <= n && Free(At(k)); if (k <= n && !f) cut = true; if (f && from < 0) from = k; if (!f && from >= 0) { if ((k - 1 - from) * L / n > 1) { var a = At(from); var e = At(k - 1); parts.Add(new Barrier { X0 = a.X, Y0 = a.Y, X1 = e.X, Y1 = e.Y, Kind = b.Kind }); } from = -1; } } if (!cut) continue; Barriers.RemoveAt(i); Barriers.InsertRange(i, parts);
        }
    }
    /// <summary>einige massive Bauten je Ort: Molkerei, Spritzenhaus, Schule mit Betonwänden</summary>
    public void Massive(long seed) { if (Steppe || Winter) return; var r = new Rng(seed * 17 + 5); foreach (var z in Zones) { int n = 0; foreach (var h in Houses.Where(h => h.Kind == "house" && Hyp(h.X - z.X, h.Y - z.Y) < z.R).OrderBy(h => Hyp(h.X - z.X, h.Y - z.Y)).ToList()) if (h.Style == "brick" && n < 3 && (n == 0 || r.Next() < 0.3)) { h.Style = "beton"; h.Hp = h.MaxHp = 230; n++; } } }
}

public partial class GameMapRiver
{
    /// <summary>Geländer: Kein Teil des Fahrzeugs ragt darüber hinaus; das Fahrzeug wird hineingelenkt</summary>
    public void Rails(ref double x, ref double y, ref double h, double front, double rear, double hw)
    {
        if (!Near(x, y)) return; foreach (var c in Cross)
        {
            if (c.Ford) continue; double lim = Math.Max(0.15, c.W / 2 + 0.12 - hw); foreach (double t in new[] { front, 0, -rear })
            {
                double px = x + Math.Cos(h) * t - c.A.X, py = y + Math.Sin(h) * t - c.A.Y, s = px * c.Ux + py * c.Uy, q = -px * c.Uy + py * c.Ux; if (s < -0.3 || s > c.Len + 0.3 || Math.Abs(q) > c.W / 2 + hw + 0.6) continue; double ex = Math.Abs(q) - lim; if (ex <= 0) continue; double k = -Math.Sign(q) * ex; x += -c.Uy * k * 0.7; y += c.Ux * k * 0.7;
                if (t != 0) { double nx = -c.Uy * k, ny = c.Ux * k, side = -Math.Sin(h) * nx + Math.Cos(h) * ny; h += Clamp(side / t, -0.06, 0.06); }
            }
        }
    }
    /// <summary>Männer laufen nicht durch das Geländer: entweder auf der Fahrbahn oder daneben</summary>
    public void RailMan(ref double x, ref double y) { if (!Near(x, y)) return; foreach (var c in Cross) { if (c.Ford) continue; double px = x - c.A.X, py = y - c.A.Y, s = px * c.Ux + py * c.Uy, q = -px * c.Uy + py * c.Ux, a = Math.Abs(q), w = c.W / 2 + 0.25; if (s < 0 || s > c.Len || a < w - 0.4 || a > w + 0.5) continue; double to = a < w ? w - 0.4 : w + 0.5, k = Math.Sign(q) * to - q; x += -c.Uy * k; y += c.Ux * k; } }
    /// <summary>Fahrzeuge gerade auf die Brücke führen: Punkt vor dem Kopf, beide Enden, Punkt dahinter</summary>
    public List<Pt> Align(List<Pt> path, double sx, double sy, Func<double, double, bool> pass)
    {
        if (Cross.Count == 0 || path.Count == 0) return path; var o = new List<Pt>(path); foreach (var c in Cross)
        {
            if (c.Ford) continue; double S(Pt p) => (p.X - c.A.X) * c.Ux + (p.Y - c.A.Y) * c.Uy; double Q(Pt p) => -(p.X - c.A.X) * c.Uy + (p.Y - c.A.Y) * c.Ux; int hit = -1; var prev = new Pt(sx, sy); for (int i = 0; i < o.Count; i++) { double s0 = S(prev) - c.Len / 2, s1 = S(o[i]) - c.Len / 2; if (s0 * s1 < 0) { double t = s0 / (s0 - s1), q = Q(prev) + (Q(o[i]) - Q(prev)) * t; if (Math.Abs(q) < c.W) { hit = i; break; } } prev = o[i]; } if (hit < 0) continue;
            var before = hit == 0 ? new Pt(sx, sy) : o[hit - 1]; bool fwd = S(before) < c.Len / 2; double startS = S(new Pt(sx, sy)); var ins = new List<Pt>(); double Ext(int sg) { foreach (double e in new[] { 9.0, 7, 5, 3 }) { var p = sg < 0 ? new Pt(c.A.X - c.Ux * e, c.A.Y - c.Uy * e) : new Pt(c.B.X + c.Ux * e, c.B.Y + c.Uy * e); if (pass(p.X, p.Y)) return e; } return 2; }
            Pt At(double s) => new(c.A.X + c.Ux * s, c.A.Y + c.Uy * s); var ss = new[] { -Ext(-1), 1.0, c.Len - 1, c.Len + Ext(1) }; if (!fwd) Array.Reverse(ss); foreach (double s in ss) if (fwd ? s > startS + 1 || Math.Abs(Q(new Pt(sx, sy))) > c.W : s < startS - 1 || Math.Abs(Q(new Pt(sx, sy))) > c.W) ins.Add(At(s));
            // alte Wegpunkte auf und dicht vor der Brücke ersetzen
            bool Over(Pt p) { double s = S(p); return s > -12 && s < c.Len + 12 && Math.Abs(Q(p)) < 9; } int a = hit, b = hit; while (a > 0 && Over(o[a - 1])) a--; while (b < o.Count - 1 && Over(o[b])) b++; if (b == o.Count - 1 && Over(o[b])) { double sg = S(o[b]); ins.RemoveAll(p => fwd ? S(p) > sg : S(p) < sg); } o.RemoveRange(a, b - a); o.InsertRange(a, ins);
        } return o;
    }
}

/// <summary>Zustand beim Anstemmen gegen ein Hindernis</summary>
public class Ram { public object? Key; public double E, At = -99, Since, Fx, Slow = -9, Bump = -9, Kick; public bool On; }

public partial class World
{
    // ------------------------------------------------------------ Gewicht gegen Hindernis

    /// <summary>Gefechtsgewicht in Tonnen</summary>
    public static double Tons(UnitDef d) => d.Tons > 0 ? d.Tons : d.Look.Kind == "truck" ? 3.6 : d.Mobility == "towed" ? 0.4 : 0.6;
    /// <summary>ab welchem Gewicht ein Fahrzeug das Hindernis niederwalzt</summary>
    static double Need(Barrier b, bool track) => b.Kind switch { "fence" => 1.5, "wire" => track ? 1.5 : 6, "hedge" => track ? 2.5 : 4.5, "ruin" => b.Need, _ => track ? 5.5 : 9 }; static double Need(Prop p) => Things.Of(p.Kind).Need;
    static bool Cross(double ax, double ay, double bx, double by, Barrier b, out double t, out double v) { double dx = bx - ax, dy = by - ay, rx = b.X1 - b.X0, ry = b.Y1 - b.Y0, den = dx * ry - dy * rx; t = v = 0; if (Math.Abs(den) < 1e-9) return false; t = ((b.X0 - ax) * ry - (b.Y0 - ay) * rx) / den; v = ((b.X0 - ax) * dy - (b.Y0 - ay) * dx) / den; return t >= 0 && t <= 1 && v >= 0 && v <= 1; }
    readonly List<Barrier> nearBar = new();
    List<Barrier> BarriersNear(double x, double y, double r) { Grids(); nearBar.Clear(); for (int i = (int)Math.Floor((x - r) / 20); i <= (int)Math.Floor((x + r) / 20); i++) for (int j = (int)Math.Floor((y - r) / 20); j <= (int)Math.Floor((y + r) / 20); j++) if (barGrid.TryGetValue(i * 4096 + j, out var l)) foreach (var b in l) if (!nearBar.Contains(b)) nearBar.Add(b); return nearBar; }

    /// <summary>Arbeit in kJ, um 1 m Hindernis umzulegen, bzw. ein ganzes Feldding</summary>
    static double Work1(Barrier b) => b.Kind switch { "fence" => 3.5, "wire" => 5, "hedge" => 13, "ruin" => (b.Need > 10 ? 120 : 62) * Math.Min(1.6, b.Top / 1.2), _ => 62 };
    static double WorkOf(Prop p) => Things.Of(p.Kind).Work;
    /// <summary>
    /// Durchstossen ist eine Frage der Energie: Schwung (halbe Masse mal Tempo im Quadrat) zuerst, dann schiebt die Kette mit voller Kraft weiter.
    /// Reicht beides noch nicht, steht das Fahrzeug an und drückt; true = Hindernis bricht.
    /// </summary>
    readonly object?[] treeKey = new object?[512];
    bool Ramming(Ram r, object key, double need, double tons, ref double v, double dt, double x, double y, string kind)
    {
        if (r.Key != key || Time - r.At > 1.5) { r.E = 0; r.Key = key; r.Since = Time; } r.At = Time; double ke = 0.5 * tons * v * v, left = need - r.E; if (ke >= left) { double k1 = Math.Max(0, ke - Math.Max(0, left)); v = Math.Max(0.6, Math.Sqrt(2 * k1 / tons)); r.E = 0; r.Key = null; return true; }
        r.E += ke + 1.9 * tons * dt; v = 0; if (Time - r.Fx > 0.3) { r.Fx = Time; Ev(new Fx { Kind = "strain", X0 = x, Y0 = y, T0 = Time, R = Math.Min(1, r.E / need), Mat = kind }); } return false;
    }

    /// <summary>
    /// Fahrzeug nach seinem Schritt gegen Zäune, Hecken, Mauern und Feldgegenstände prüfen. Schwer genug: bricht genau auf seiner Breite durch und verliert dabei Schwung.
    /// Zu leicht: bleibt davor stehen; Zaun und Hecke werden nach ein paar Sekunden aufgerissen, Mauern nicht.
    /// </summary>
    bool Meet(ref double x, ref double y, double ox, double oy, double h, double front, double rear, double hw, double tons, bool track, bool reverse, ref double v, ref double jam, Ram ram, double dt)
    {
        double c = Math.Cos(h), s = Math.Sin(h); bool blocked = false, touched = false, pushing = false; double cx = x + c * (front - rear) / 2, cy = y + s * (front - rear) / 2, R = (front + rear) / 2 + hw + 1, side = hw + 0.07;
        for (int guard = 0; guard < 8; guard++)
        {
            // Teil des Hindernisses, der unter dem Fahrzeug liegt (Strecke gegen Rechteck)
            Barrier? hit = null; double ha = 0, he = 0, hl = 0; foreach (var b in BarriersNear(cx, cy, R))
            {
                double rx = b.X0 - x, ry = b.Y0 - y, dx = b.X1 - b.X0, dy = b.Y1 - b.Y0, L = Hyp(dx, dy); if (L < 1e-6) continue; double p0 = rx * c + ry * s, q0 = -rx * s + ry * c, dp = dx * c + dy * s, dq = -dx * s + dy * c, t0 = 0, t1 = 1; bool ok = true; void Slab(double p, double d, double lo, double hi) { if (Math.Abs(d) < 1e-9) { if (p < lo || p > hi) ok = false; return; } double a = (lo - p) / d, e = (hi - p) / d; if (a > e) (a, e) = (e, a); t0 = Math.Max(t0, a); t1 = Math.Min(t1, e); if (t0 >= t1) ok = false; } Slab(p0, dp, -rear, front); if (ok) Slab(q0, dq, -side, side); if (!ok || (t1 - t0) * L < Math.Min(0.22, L * 0.9)) continue; hit = b; ha = t0 * L; he = t1 * L; hl = L; break;
            }
            if (hit == null) break; touched = true; double mid = (ha + he) / 2, ux = (hit.X1 - hit.X0) / hl, uy = (hit.Y1 - hit.Y0) / hl, qx = hit.X0 + ux * mid, qy = hit.Y0 + uy * mid; bool soft = hit.Kind is "fence" or "hedge";
            if (tons >= Need(hit, track) || soft && jam > 2.5 || jam > 14)
            {
                double w = he - ha; if (Ramming(ram, hit, Work1(hit) * w, tons, ref v, dt, qx, qy, hit.Kind)) { if (!soft) { ram.Slow = Time + 1.5; if (ram.Bump < Time) { ram.Bump = Time + 2; ram.Kick = 1; } } Flatten(hit, ha, he, reverse ? h + Math.PI : h, Math.Max(v, 0.5)); jam = 0; continue; }
                pushing = true; blocked = true; break;
            }
            double fw = (qx - x) * c + (qy - y) * s; if (reverse ? fw < 0.2 : fw > -0.2) blocked = true; break;
        }
        foreach (var p in Map.PropsNear(cx, cy, R).ToList())
        {
            if (pushing) break; double dx = p.X - x, dy = p.Y - y, f = dx * c + dy * s, l = -dx * s + dy * c, r = p.R * (p.Kind == "bush" ? 0.55 : 0.85); if (f > front + r || f < -rear - r || Math.Abs(l) > hw + r) continue; touched = true;
            if (tons >= Need(p) || p.Kind is "shock" or "bush" && jam > 1.5) { if (Ramming(ram, p, WorkOf(p), tons, ref v, dt, p.X, p.Y, p.Kind)) { if (Things.Of(p.Kind).Work > 20) { ram.Slow = Time + 1.2; ram.Kick = 1; } Crush(p, h); continue; } pushing = blocked = true; break; }
            // zu schwer für dieses Fahrzeug: seitlich daran entlang oder stehen bleiben
            double over = hw + r - Math.Abs(l), sd = l >= 0 ? -1 : 1, st = Math.Min(over, 1.4 * dt); x += -s * sd * st; y += c * sd * st; bool ahead = reverse ? f < 0 : f > 0; if (ahead && over > 0.5) blocked = true;
        }
        // Bäume: junge Stämme knicken, kosten aber Schwung
        if (!pushing && tons > 2) for (int gx = (int)Math.Floor((cx - R) / 10); gx <= (int)Math.Floor((cx + R) / 10) && !pushing; gx++) for (int gy = (int)Math.Floor((cy - R) / 10); gy <= (int)Math.Floor((cy + R) / 10) && !pushing; gy++) if (treeGrid.TryGetValue(gx * 4096 + gy, out var tl)) foreach (int ti in tl)
        {
            if (Map.Felled.Contains(ti)) continue; var tr = Map.Trees[ti]; double dx = tr.X - x, dy = tr.Y - y, f = dx * c + dy * s, l = -dx * s + dy * c; if (f > front || f < -rear || Math.Abs(l) > hw) continue; double e = Math.Clamp(tr.R * tr.R * 0.9, 3, 26); if (Ramming(ram, treeKey[ti % 512] ??= new object(), e, tons, ref v, dt, tr.X, tr.Y, "tree")) Map.Felled.Add(ti); else { pushing = blocked = true; touched = true; break; }
        }
        ram.On = pushing; if (!touched) { jam = Math.Max(0, jam - dt); return true; } if (!blocked) return true; double bx0 = x - c * (reverse ? -1 : 1) * 0.02, by0 = y - s * (reverse ? -1 : 1) * 0.02; x = ox == x ? bx0 : ox; y = oy == y ? by0 : oy; v = 0; if (!pushing) jam += dt; return false;
    }
    /// <summary>Abschnitt a bis e (in m ab Anfang) umlegen; dir = Fahrtrichtung, v = Tempo dabei</summary>
    void Flatten(Barrier b, double a, double e, double dir, double v) => CutBarrier(b, a, e, dir, v);
    void Crush(Prop p, double dir) { Map.Squash.Add(new Squashed { X = p.X, Y = p.Y, A = dir, S = p.Kind == "bush" ? p.H / 1.5 : 1, Kind = p.Kind }); Map.SquashRev++; RemoveProp(p, false); }

    // ------------------------------------------------------------ Männer am Zaun

    public Barrier? BarrierAcross(double x0, double y0, double x1, double y1, out double qx, out double qy) { qx = qy = 0; foreach (var b in BarriersNear((x0 + x1) / 2, (y0 + y1) / 2, Hyp(x1 - x0, y1 - y0) / 2 + 0.1)) if (Cross(x0, y0, x1, y1, b, out _, out double v)) { qx = b.X0 + (b.X1 - b.X0) * v; qy = b.Y0 + (b.Y1 - b.Y0) * v; return b; } return Realistic ? RiegelAcross(x0, y0, x1, y1, out qx, out qy)?.B : null; }
    /// <summary>Übersteigen beginnen oder am nahen Ende vorbei; false = kein Hindernis im Weg</summary>
    public bool Vault(Unit u, Soldier s, double dx, double dy, double d, double look, out double gx, out double gy)
    {
        gx = gy = 0; double ux = dx / d, uy = dy / d; look = Math.Min(look, d); if (Realistic && !s.Riding && RiegelAcross(s.X, s.Y, s.X + ux * Math.Min(d, 1.1), s.Y + uy * Math.Min(d, 1.1), out _, out _) is { } rg && BarrierAcross(s.X, s.Y, s.X + ux * look, s.Y + uy * look, out _, out _) is var b0 && (b0 == null || b0.Kind == rg.B.Kind)) return VaultRiegel(u, s, ux, uy, Math.Min(d, 1.1), out gx, out gy); var b = BarrierAcross(s.X, s.Y, s.X + ux * look, s.Y + uy * look, out double qx, out double qy); if (b == null) return false; double L = Or(Hyp(b.X1 - b.X0, b.Y1 - b.Y0), 1), ex = (b.X1 - b.X0) / L, ey = (b.Y1 - b.Y0) / L, at = (qx - b.X0) * ex + (qy - b.Y0) * ey;
        foreach (int end in at < L / 2 ? new[] { -1, 1 } : new[] { 1, -1 }) { double gap = end < 0 ? at : L - at; if (gap > 3.2) continue; double px = (end < 0 ? b.X0 : b.X1) + ex * end * 0.8, py = (end < 0 ? b.Y0 : b.Y1) + ey * end * 0.8; if (GameMap.Speed[0][Map.TerrainAt(px, py)] <= 0 || Collide.HousesNear(Map, px, py, 1).Any(k => Collide.HouseGap(Map.Houses[k], px, py, 0.2).g < 0) || BarrierAcross((end < 0 ? b.X0 : b.X1) + ex * end * 0.05, (end < 0 ? b.Y0 : b.Y1) + ey * end * 0.05, px, py, out _, out _) != null) continue; if (BarrierAcross(s.X, s.Y, px, py, out _, out _) is { } o && o != b) continue; gx = px; gy = py; return true; }
        bool horse = u.Def.Mobility == "horse" && s.Riding; double nx = -ey, ny = ex; if (nx * ux + ny * uy < 0) { nx = -nx; ny = -ny; } double land = horse ? 2.6 : 0.62, tx = qx + nx * land, ty = qy + ny * land; if (Collide.HousesNear(Map, tx, ty, 1).Any(k => Collide.HouseGap(Map.Houses[k], tx, ty, 0.1).g < 0)) { tx = qx + nx * 0.4; ty = qy + ny * 0.4; }
        s.ClimbK = horse ? "jump" : b.Kind is "hedge" or "wire" ? "hedge" : b.Kind == "fence" ? "fence" : "wall"; s.ClimbDur = horse ? 0.75 : b.Kind switch { "fence" => 1.35, "hedge" => 2.2, "wire" => 5.5, "ruin" => 1.9, _ => 1.7 } * (1.15 - 0.3 * s.Stam) * s.Pace; s.ClimbT = 0; s.ClX0 = s.X; s.ClY0 = s.Y; s.ClX1 = tx; s.ClY1 = ty; s.Face = Math.Atan2(ny, nx); gx = tx; gy = ty; return true;
    }

    // ------------------------------------------------------------ Deckung hinter Fahrzeugen

    /// <summary>Plätze rund um ein Fahrzeug (Fahrzeugkoordinaten: längs, quer)</summary>
    static (double f, double s) LeeSlot(Hull b, int i) { double hl = b.Len / 2, hw = b.Wid / 2 + 0.55; return i switch { 0 => (hl * 0.62, hw), 1 => (0, hw), 2 => (-hl * 0.62, hw), 3 => (hl * 0.62, -hw), 4 => (0, -hw), 5 => (-hl * 0.62, -hw), 6 => (-hl - 0.6, b.Wid * 0.26), 7 => (-hl - 0.6, -b.Wid * 0.26), 8 => (hl + 0.7, b.Wid * 0.26), _ => (hl + 0.7, -b.Wid * 0.26) }; }
    public (double x, double y) LeeAt(Unit v, int i) { var (f, s) = LeeSlot(HullOf(v.Def), i); return (v.X + Math.Cos(v.Heading) * f - Math.Sin(v.Heading) * s, v.Y + Math.Sin(v.Heading) * f + Math.Cos(v.Heading) * s); }
    /// <summary>1 = Platz liegt ganz im Schatten des Fahrzeugs gegen Feuer aus Richtung a</summary>
    static double LeeOf(Hull b, double heading, int i, double a) { var (f, s) = LeeSlot(b, i); double rel = AngleDiff(a, heading), n = i < 3 ? Math.Sin(rel) : i < 6 ? -Math.Sin(rel) : i < 8 ? -Math.Cos(rel) : Math.Cos(rel); return -n; }
    /// <summary>nächster freier Platz hinter einem stehenden eigenen Fahrzeug</summary>
    public (int id, int slot, double score) FindLee(Unit u, double lx, double ly, double r, double threat)
    {
        (int, int, double) best = (0, 0, 9); foreach (var v in Units) { if (v.Dead || v.Side != u.Side || v.V > 0.4 || v.Lorry != null || !Collide.IsVehicle(v) || Hyp(v.X - lx, v.Y - ly) > r + 4) continue; var b = HullOf(v.Def); for (int i = 0; i < 10; i++) { double lee = LeeOf(b, v.Heading, i, threat); if (lee < 0.4) continue; var (x, y) = LeeAt(v, i); double d = Hyp(x - lx, y - ly); if (d > r) continue; bool taken = false; foreach (var o in Units) { if (o.Side != u.Side || o.Men.Count == 0 || Hyp(o.X - v.X, o.Y - v.Y) > 60) continue; foreach (var m in o.Men) if (m.LeeId == v.Id && m.LeeI == i && m.State == SS.Ok) { taken = true; break; } if (taken) break; } if (taken) continue; double sc = 0.42 - 0.12 * lee + d * 0.012; if (sc < best.Item3) best = (v.Id, i, sc); } } return best;
    }
    public bool LeeGood(Unit u, Soldier s) => Get(s.LeeId) is { Dead: false } v && v.V < 0.5 && LeeOf(HullOf(v.Def), v.Heading, s.LeeI, u.Threat) > 0.2;
    /// <summary>Kradfahrer reissen den Zaun auf, statt hinüberzufahren</summary>
    public void TearFence(Soldier s) { double h = Math.Atan2(s.ClY1 - s.ClY0, s.ClX1 - s.ClX0); if (BarrierAcross(s.X, s.Y, s.ClX1, s.ClY1, out double qx, out double qy) is { } b && b.Kind is "fence" or "hedge") { double at = Hyp(qx - b.X0, qy - b.Y0); Flatten(b, at - 0.75, at + 0.75, h, 1.5); } s.Sp *= 0.3; }
    /// <summary>Splitter und Kugeln, die ein Panzer oder Wrack abhält</summary>
    bool Hulled(double x, double y, double tx, double ty) { double d = Hyp(tx - x, ty - y); if (d < 1.5) return false; foreach (var v in Units) if (v.Armored && !v.Dead && Hyp(v.X - tx, v.Y - ty) < 7) { var b = HullOf(v.Def); if (Box(x, y, 0.7, tx - x, ty - y, 0, v.X, v.Y, v.Heading, b.Len / 2, b.Wid / 2, 0, 2, out double t, out _) && t > 0.02) return true; } foreach (var h in Hulks) if (Hyp(h.X - tx, h.Y - ty) < 7 && Box(x, y, 0.7, tx - x, ty - y, 0, h.X, h.Y, h.A, h.B.Len / 2, h.B.Wid / 2, 0, 2, out double t2, out _) && t2 > 0.02) return true; return false; }

    // ------------------------------------------------------------ Vorrücken hinter dem Panzer

    public bool OrderFollow(IEnumerable<Unit> units, Unit tank)
    {
        if (!tank.Armored || tank.Dead) return false; int n = 0; foreach (var u in units) { if (u == tank || u.Dead || u.State == US.Routed || u.Side != tank.Side || u.Def.Mobility != "foot" || Men.IsCrew(u) && u.Def.Look.Kind != "atrifle") continue; ClearExtras(u); u.Path = new(); u.Dig = null; u.Order = OT.None; u.FollowId = tank.Id; u.FollowN = Units.Count(o => o != u && o.FollowId == tank.Id); n++; } return n > 0;
    }
    /// <summary>Richtung des Schattens: hinter dem Heck, zum Feind hin verschoben</summary>
    static double Shade(Unit t, Unit u) { double k = u.Alert ? Clamp(AngleDiff(u.Threat, t.Heading), -0.75, 0.75) : 0; return t.Heading + Math.PI + k; }
    public (double x, double y) FollowSlot(Unit u, Unit t, int i)
    {
        var b = HullOf(t.Def); double a = Shade(t, u), rel = AngleDiff(a, t.Heading + Math.PI); int cols = b.Wid > 2.2 ? 3 : 2, row = i / cols, col = i % cols; double lat = (col - (cols - 1) / 2.0) * Math.Min(0.95, b.Wid / cols) + Math.Sin(u.Men[Math.Min(i, u.Men.Count - 1)].Id * 1.7) * 0.12, back = b.Len / 2 * Math.Abs(Math.Cos(rel)) + b.Wid / 2 * Math.Abs(Math.Sin(rel)) + 1.0 + row * 1.25 + u.FollowN * (5.5 + 0.5 * u.Men.Count / cols); double ca = Math.Cos(a), sa = Math.Sin(a);
        return (t.X + ca * back - sa * lat, t.Y + sa * back + ca * lat);
    }
    /// <summary>true = Bewegung erledigt; die Gruppe hängt am Panzer</summary>
    bool FollowMove(Unit u, double dt)
    {
        var t = Get(u.FollowId); if (t == null || t.Dead || t.Lorry != null || u.State == US.Routed || t.Reversing && t.V > 0.5) { u.FollowId = 0; u.CoverAt = 0; u.Moving = false; u.V = 0; return false; } var b = HullOf(t.Def); double a = Shade(t, u), back = b.Len / 2 + 2.2 + u.FollowN * 7, gx = t.X + Math.Cos(a) * back, gy = t.Y + Math.Sin(a) * back, d = Hyp(gx - u.X, gy - u.Y);
        if (d > 22) { if (Time >= u.RepathAt || u.Path.Count == 0) { u.RepathAt = Time + 2.5; SetPath(u, gx, gy); } t.FollowAt = Time; t.FollowFar = Math.Max(t.FollowFar * 0.98, d); return false; }
        u.Path = new(); double far = 0; int n = 0; for (int i = 0; i < u.Men.Count; i++) { var m = u.Men[i]; if (!Men.Able(m) || m.Rescue != 0) continue; var q = FollowSlot(u, t, i); far += Hyp(q.x - m.X, q.y - m.Y); n++; } far /= Math.Max(1, n); t.FollowAt = Time; t.FollowFar = Math.Max(far, t.FollowFar - 2 * dt);
        double v = Math.Min(u.Def.Speed * 1.5, d / 0.6), st = Math.Min(d, v * dt); if (d > 1e-3) { double nx = u.X + (gx - u.X) / d * st, ny = u.Y + (gy - u.Y) / d * st; if (GameMap.Speed[0][Map.TerrainAt(nx, ny)] > 0) { u.X = nx; u.Y = ny; } } u.V = Math.Min(v, u.Def.Speed); u.Heading = t.Heading; if (t.V > 0.15) u.FollowStill = 0; else u.FollowStill += dt; bool settle = t.V < 0.15 && u.FollowStill > (u.Alert ? 1.2 : 3) && d < 6; if (settle && u.Moving) u.CoverAt = 0; u.Moving = !settle; u.SetupLeft = u.Def.Setup; return true;
    }
}
