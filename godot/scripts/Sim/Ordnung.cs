using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Räumt die erzeugte Karte auf (nur 3D): Mauern, Zäune und Hecken laufen nicht durcheinander, liegen nicht doppelt nebeneinander,
/// treffen sich an Ecken genau, schliessen an Hauswände an und versperren keine Tür. Dazu die Suche, die solche Stellen zählt.
/// </summary>
public partial class GameMap
{
    static double Len(Barrier b) => Hyp(b.X1 - b.X0, b.Y1 - b.Y0);
    static bool Fest(Barrier b) => b.Kind is "wall" or "fence" or "hedge";
    /// <summary>Schnitt zweier Linien: Lage auf a und b in Metern ab Anfang; false, wenn (fast) parallel</summary>
    static bool Schnitt(Barrier a, Barrier b, out double ta, out double tb)
    {
        double la = Math.Max(Len(a), 1e-6), lb = Math.Max(Len(b), 1e-6), ax = (a.X1 - a.X0) / la, ay = (a.Y1 - a.Y0) / la, bx = (b.X1 - b.X0) / lb, by = (b.Y1 - b.Y0) / lb, det = ax * by - ay * bx; ta = tb = 0; if (Math.Abs(det) < 0.12) return false;
        double dx = b.X0 - a.X0, dy = b.Y0 - a.Y0; ta = (dx * by - dy * bx) / det; tb = (dx * ay - dy * ax) / det; return true;
    }
    static (double d, double t) Zur(Barrier b, double x, double y) { double L = Math.Max(Len(b), 1e-6), ux = (b.X1 - b.X0) / L, uy = (b.Y1 - b.Y0) / L, t = Clamp((x - b.X0) * ux + (y - b.Y0) * uy, 0, L); return (Hyp(x - b.X0 - ux * t, y - b.Y0 - uy * t), t); }
    static Barrier Stueck(Barrier b, double a, double e) { double L = Math.Max(Len(b), 1e-6), ux = (b.X1 - b.X0) / L, uy = (b.Y1 - b.Y0) / L; return new Barrier { X0 = b.X0 + ux * a, Y0 = b.Y0 + uy * a, X1 = b.X0 + ux * e, Y1 = b.Y0 + uy * e, Kind = b.Kind }; }
    static void Setze(Barrier b, int ende, double x, double y) { if (ende == 0) { b.X0 = x; b.Y0 = y; } else { b.X1 = x; b.Y1 = y; } }
    static Pt Ende(Barrier b, int e) => e == 0 ? new(b.X0, b.Y0) : new(b.X1, b.Y1);

    /// <summary>Überlappung zweier fast paralleler Linien, die dichter als "nah" beieinander liegen: Bereich auf a</summary>
    static bool Doppelt(Barrier a, Barrier b, double nah, out double von, out double bis)
    {
        von = bis = 0; double la = Len(a), lb = Len(b); if (la < 0.5 || lb < 0.5) return false; double ax = (a.X1 - a.X0) / la, ay = (a.Y1 - a.Y0) / la; if (Math.Abs(ax * (b.Y1 - b.Y0) - ay * (b.X1 - b.X0)) / lb > 0.30) return false;
        double T(double x, double y) => (x - a.X0) * ax + (y - a.Y0) * ay; double t0 = T(b.X0, b.Y0), t1 = T(b.X1, b.Y1); if (t0 > t1) (t0, t1) = (t1, t0); von = Math.Max(0, t0); bis = Math.Min(la, t1); if (bis - von < 0.8) return false; int n = 0; for (int i = 0; i <= 4; i++) { double t = von + (bis - von) * i / 4; if (Zur(b, a.X0 + ax * t, a.Y0 + ay * t).d < nah) n++; } return n >= 2;
    }

    void Kreuzungen()
    {
        var bs = Barriers;
        // 2. Kreuzungen: der kürzere Überstand wird abgeschnitten, sodass ein sauberer Anschluss bleibt
        for (int rep = 0, n = 1; rep < 6 && n > 0; rep++)
        {
            n = 0; for (int i = 0; i < bs.Count; i++) for (int j = i + 1; j < bs.Count; j++)
            {
                var a = bs[i]; var b = bs[j]; if (!Fest(a) || !Fest(b) || Hyp(a.X0 - b.X0, a.Y0 - b.Y0) > Len(a) + Len(b) || !Schnitt(a, b, out double ta, out double tb)) continue; double la = Len(a), lb = Len(b); if (ta < 0.02 || tb < 0.02 || ta > la - 0.02 || tb > lb - 0.02) continue;
                double ra = Math.Min(ta, la - ta), rb = Math.Min(tb, lb - tb); n++; if (ra <= rb) { double x = a.X0 + (a.X1 - a.X0) * ta / la, y = a.Y0 + (a.Y1 - a.Y0) * ta / la; Setze(a, ta < la - ta ? 0 : 1, x, y); } else { double x = b.X0 + (b.X1 - b.X0) * tb / lb, y = b.Y0 + (b.Y1 - b.Y0) * tb / lb; Setze(b, tb < lb - tb ? 0 : 1, x, y); }
            }
        }
    }
    /// <summary>über Strasse und Weg läuft nichts</summary>
    void Strassen()
    {
        var bs = Barriers; for (int i = bs.Count - 1; i >= 0; i--) { var b = bs[i]; if (b.Kind == "ruin") continue; double L = Len(b); int n = Math.Max(2, (int)(L / 0.5)); bool F(int k) => RoadGap(b.X0 + (b.X1 - b.X0) * k / n, b.Y0 + (b.Y1 - b.Y0) * k / n) > 4.2; if (Enumerable.Range(0, n + 1).All(F)) continue; bs.RemoveAt(i); int from = -1; for (int k = 0; k <= n + 1; k++) { bool f = k <= n && F(k); if (f && from < 0) from = k; if (!f && from >= 0) { if ((k - 1 - from) * L / n > 2) bs.Add(Stueck(b, from * L / n, (k - 1) * L / n)); from = -1; } } }
    }
    public void Ordnen()
    {
        HouseGrid = null; var bs = Barriers; for (int i = Houses.Count - 1; i > 0; i--) if (Houses[i].Kind != "church" && Houses.Take(i).Any(o => Hyp(o.X - Houses[i].X, o.Y - Houses[i].Y) < 30 && Beruehrt(o, Houses[i], 0.6))) Houses.RemoveAt(i);
        // 1. doppelte Linien: das überlappende Stück der kürzeren fällt weg
        for (int i = 0; i < bs.Count; i++) if (Fest(bs[i])) for (int j = bs.Count - 1; j >= 0; j--)
        {
            if (i >= bs.Count) break; if (i == j || !Fest(bs[j]) || Len(bs[j]) > Len(bs[i]) || Math.Abs(bs[i].X0 - bs[j].X0) > 260) continue; var q = bs[j]; if (!Doppelt(q, bs[i], 2.4, out double v, out double b)) continue; double L = Len(q); bs.RemoveAt(j); if (j < i) i--; if (v > 2.5) bs.Add(Stueck(q, 0, v)); if (L - b > 2.5) bs.Add(Stueck(q, b, L));
        }
        Kreuzungen(); Strassen();
        // 3. Türen: davor bleibt ein Durchgang
        foreach (var h in Houses) foreach (var d in h.Doors)
        {
            var o = h.Out(d.X + d.Nx * 1.5, d.Y + d.Ny * 1.5); for (int i = bs.Count - 1; i >= 0; i--) { var b = bs[i]; if (!Fest(b) || Math.Abs(b.X0 - o.x) + Math.Abs(b.Y0 - o.y) > 200) continue; var (dd, t) = Zur(b, o.x, o.y); if (dd > 1.5) continue; double L = Len(b); bs.RemoveAt(i); if (t - 1.7 > 1.5) bs.Add(Stueck(b, 0, t - 1.7)); if (L - t - 1.7 > 1.5) bs.Add(Stueck(b, t + 1.7, L)); }
        }
        // 4. Enden: nahe Enden treffen sich im Schnittpunkt, sonst Anschluss an die nächste Linie oder Hauswand
        for (int lauf = 0; lauf < 3; lauf++) { var neu = new List<Barrier>(); foreach (var a in bs) if (Fest(a)) for (int e = 0; e < 2; e++)
        {
            var p = Ende(a, e); if (ImHaus(p.X, p.Y, 0.08)) continue; var andere = Ende(a, 1 - e); Barrier? best = null; int be = 0; double bd = 2.2; foreach (var b in bs) if (b != a && Fest(b)) for (int f = 0; f < 2; f++) { var q = Ende(b, f); double d = Hyp(q.X - p.X, q.Y - p.Y); if (d > 0.01 && Hyp(q.X - andere.X, q.Y - andere.Y) < 0.05) continue; if (d < bd) { bd = d; best = b; be = f; } }
            if (best != null && bd > 0.001) { var q = Ende(best, be); double x = (p.X + q.X) / 2, y = (p.Y + q.Y) / 2; if (Schnitt(a, best, out double ta, out _)) { double la = Math.Max(Len(a), 1e-6), sx = a.X0 + (a.X1 - a.X0) * ta / la, sy = a.Y0 + (a.Y1 - a.Y0) * ta / la; if (Hyp(sx - p.X, sy - p.Y) < 3 && Hyp(sx - q.X, sy - q.Y) < 3) { x = sx; y = sy; } } if (!ImHaus(x, y, 0.1)) { Setze(a, e, x, y); Setze(best, be, x, y); } continue; }
            if (best != null) continue; foreach (var b in bs) if (b != a && Fest(b)) { var (d, _) = Zur(b, p.X, p.Y); if (d > 0.001 && d < bd && Schnitt(a, b, out double ta, out double tb) && tb > 0 && tb < Len(b)) { double la = Len(a), sx = a.X0 + (a.X1 - a.X0) * ta / la, sy = a.Y0 + (a.Y1 - a.Y0) * ta / la; if (Hyp(sx - p.X, sy - p.Y) < 3.2) { bd = d; best = b; Setze(a, e, sx, sy); } } } if (best != null) continue;
            { double la = Math.Max(Len(a), 1e-6), ux = (p.X - Ende(a, 1 - e).X) / la, uy = (p.Y - Ende(a, 1 - e).Y) / la; for (double s = 0; s < 2.3; s += 0.1) if (ImHaus(p.X + ux * s, p.Y + uy * s, 0)) { Setze(a, e, p.X + ux * s, p.Y + uy * s); goto fertig; } }
            // neben der Hauswand geendet: kurzer Schenkel zur Wand
            if (lauf == 0) foreach (var h in Houses) if (Hyp(h.X - p.X, h.Y - p.Y) < 24) { double c = Math.Cos(h.A), sn = Math.Sin(h.A), dx = p.X - h.X, dy = p.Y - h.Y, lx = dx * c + dy * sn, ly = -dx * sn + dy * c, qx = Clamp(lx, -h.W / 2 + 0.05, h.W / 2 - 0.05), qy = Clamp(ly, -h.H / 2 + 0.05, h.H / 2 - 0.05), d = Hyp(lx - qx, ly - qy); if (d is > 1.7 or < 0.02) continue; var w = new Pt(h.X + qx * c - qy * sn, h.Y + qx * sn + qy * c); if (d < 0.45) Setze(a, e, w.X, w.Y); else if (a.Kind == "wall") neu.Add(new Barrier { X0 = p.X, Y0 = p.Y, X1 = w.X, Y1 = w.Y, Kind = a.Kind }); break; }
            fertig:;
        }
        bs.AddRange(neu); Kreuzungen(); }
        // was dann noch knapp danebenliegt, wird an die nächste Linie gelegt
        foreach (var a in bs) if (Fest(a) && Len(a) > 4) for (int e = 0; e < 2; e++) { var p = Ende(a, e); if (ImHaus(p.X, p.Y, 0.1)) continue; foreach (var b in bs) if (b != a && Fest(b)) { var (d, t) = Zur(b, p.X, p.Y); if (d is < 0.01 or > 1.5) continue; double lb = Len(b), qx = b.X0 + (b.X1 - b.X0) * t / lb, qy = b.Y0 + (b.Y1 - b.Y0) * t / lb; if (bs.Any(o => o != a && Fest(o) && Zur(o, p.X, p.Y).d < 0.01)) break; Setze(a, e, qx, qy); break; } }
        Kreuzungen();
        bs.RemoveAll(b => Fest(b) && (Len(b) < 0.4 || Len(b) < 3 && !bs.Any(o => o != b && Fest(o) && Enumerable.Range(0, 2).Any(e => Zur(o, Ende(b, e).X, Ende(b, e).Y).d < 0.3))));
        Trees.RemoveAll(t => bs.Any(b => Fest(b) && Math.Abs(b.X0 - t.X) + Math.Abs(b.Y0 - t.Y) < 420 && Zur(b, t.X, t.Y).d < 0.75) || RoadGap(t.X, t.Y) < 3.2); BarrierRev++; Bauplatz();
    }
    /// <summary>Häuser stehen auf halbwegs ebenem Grund: die Höhenpunkte ringsum werden angeglichen, bis das Gefälle unter dem Haus klein genug ist</summary>
    void Bauplatz()
    {
        for (int rep = 0; rep < 8; rep++) { int n = 0; foreach (var h in Houses)
        {
            if (Flow != null && Flow.Dist(h.X, h.Y) < 70) continue; double lo = 1e9, hi = -1e9, mid = ElevAt(h.X, h.Y); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { var e = h.Out(a * h.W / 2, b * h.H / 2); double z = ElevAt(e.x, e.y); lo = Math.Min(lo, z); hi = Math.Max(hi, z); } if (hi - lo < 1.25) continue; n++; double f = 1 - 1.1 / (hi - lo);
            int cx = (int)Math.Floor(h.X / Cell - 0.5), cy = (int)Math.Floor(h.Y / Cell - 0.5); for (int j = cy; j <= cy + 1; j++) for (int i = cx; i <= cx + 1; i++) if (i >= 0 && j >= 0 && i < W && j < H) Elev[j * W + i] = (float)(Elev[j * W + i] + (mid - Elev[j * W + i]) * f);
        } if (n == 0) break; }
    }

    /// <summary>Suche nach Ungereimtheiten: Art, Anzahl, eine Stelle als Beispiel</summary>
    public Dictionary<string, (int n, double x, double y)> Pruefen()
    {
        var r = new Dictionary<string, (int n, double x, double y)>(); void Add(string k, double x, double y) { r.TryGetValue(k, out var o); r[k] = o.n == 0 ? (1, x, y) : (o.n + 1, o.x, o.y); } var bs = Barriers.Where(b => b.Kind != "ruin").ToList(); var ps = Props.Where(p => !p.Gone).ToList();
        for (int i = 0; i < bs.Count; i++)
        {
            var a = bs[i]; double la = Len(a); for (int j = i + 1; j < bs.Count; j++) { var b = bs[j]; if (Schnitt(a, b, out double ta, out double tb) && ta > 0.1 && tb > 0.1 && ta < la - 0.1 && tb < Len(b) - 0.1) Add($"{(Fest(a) && Fest(b) ? "Linien" : "Draht")} kreuzen sich", a.X0 + (a.X1 - a.X0) * ta / la, a.Y0 + (a.Y1 - a.Y0) * ta / la); if (Doppelt(a, b, 1.8, out double v, out _)) Add("Linien liegen doppelt", a.X0 + (a.X1 - a.X0) * v / la, a.Y0 + (a.Y1 - a.Y0) * v / la); }
            if (Fest(a)) for (int e = 0; e < 2; e++) { var p = Ende(a, e); if (ImHaus(p.X, p.Y, 0.12)) continue; var o = Ende(a, 1 - e); double m = 99; foreach (var b in bs) if (b != a && Fest(b) && (Zur(b, p.X, p.Y).d < 0.02 || Zur(b, o.X, o.Y).d > 0.05)) m = Math.Min(m, Zur(b, p.X, p.Y).d); if (m is > 0.02 and < 1.5) Add("Lücke unter 1,5 m zwischen Linien", p.X, p.Y); else if (m >= 1.5 && !ImHaus(p.X, p.Y, 0.12) && ImHaus(p.X, p.Y, 1.0)) Add("Lücke unter 1 m zur Hauswand", p.X, p.Y); }
            for (double t = 0.8; t < la - 0.8; t += 0.5) if (ImHaus(a.X0 + (a.X1 - a.X0) * t / la, a.Y0 + (a.Y1 - a.Y0) * t / la, -0.3)) { Add("Linie im Haus", a.X0, a.Y0); break; } for (double t = 0; t < la; t += 0.5) if (RoadGap(a.X0 + (a.X1 - a.X0) * t / la, a.Y0 + (a.Y1 - a.Y0) * t / la) < 2.5) { Add("Linie auf der Strasse", a.X0 + (a.X1 - a.X0) * t / la, a.Y0 + (a.Y1 - a.Y0) * t / la); break; }
        }
        foreach (var p in ps) { if (ImHaus(p.X, p.Y, p.Kind == "bush" ? -0.2 : p.R * 0.5)) Add(p.Kind + " im Haus", p.X, p.Y); if (RoadGap(p.X, p.Y) < 2.5) Add(p.Kind + " auf der Strasse", p.X, p.Y); foreach (var b in bs) if (Zur(b, p.X, p.Y).d < p.R * 0.55) { Add(p.Kind + " in Linie", p.X, p.Y); break; } }
        for (int i = 0; i < ps.Count; i++) for (int j = i + 1; j < ps.Count; j++) { double d = Hyp(ps[i].X - ps[j].X, ps[i].Y - ps[j].Y); if (d > 3 || ps[i].Kind == ps[j].Kind && ps[i].Kind is "log" or "sack" or "mound" or "nebka" or "wehe" or "igel" or "rippe" or "bush" or "trommel") continue; if (d < (ps[i].R + ps[j].R) * 0.6) Add($"{(string.CompareOrdinal(ps[i].Kind, ps[j].Kind) < 0 ? ps[i].Kind + "/" + ps[j].Kind : ps[j].Kind + "/" + ps[i].Kind)} ineinander", ps[i].X, ps[i].Y); }
        foreach (var t in Trees) { if (ImHaus(t.X, t.Y, 0.8)) Add("Baum im Haus", t.X, t.Y); if (RoadGap(t.X, t.Y) < 2.5) Add("Baum auf der Strasse", t.X, t.Y); if (bs.Any(b => Zur(b, t.X, t.Y).d < 0.6)) Add("Baum in Linie", t.X, t.Y); var q = ps.FirstOrDefault(p => Hyp(p.X - t.X, p.Y - t.Y) < p.R * 0.7); if (q != null) Add("Baum in " + q.Kind, t.X, t.Y); }
        for (int i = 0; i < Houses.Count; i++) { var h = Houses[i]; for (int j = i + 1; j < Houses.Count; j++) { var o = Houses[j]; if (Hyp(h.X - o.X, h.Y - o.Y) < 30) for (int k = 0; k < 40; k++) { var e = h.Out((k % 8 / 7.0 - 0.5) * h.W, (k / 8 / 4.0 - 0.5) * h.H); if (ImHaus2(o, e.x, e.y)) { Add("Häuser ineinander", h.X, h.Y); break; } } } if (RoadGap(h.X, h.Y) < h.H / 2 + 1) Add("Haus auf der Strasse", h.X, h.Y); double lo = 1e9, hi = -1e9; foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { var e = h.Out(a * h.W / 2, b * h.H / 2); double z = ElevAt(e.x, e.y); lo = Math.Min(lo, z); hi = Math.Max(hi, z); } if (hi - lo > 1.7) Add("Haus am Steilhang (über 1,7 m)", h.X, h.Y); foreach (var d in h.Doors) { var e = h.Out(d.X + d.Nx * 1.3, d.Y + d.Ny * 1.3); if (bs.Any(b => Zur(b, e.x, e.y).d < 0.9)) Add("Tür versperrt (Linie)", e.x, e.y); if (ps.Any(p => Hyp(p.X - e.x, p.Y - e.y) < p.R + 0.3)) Add("Tür versperrt (Ding)", e.x, e.y); if (Houses.Any(o => o != h && ImHaus2(o, e.x, e.y))) Add("Tür versperrt (Haus)", e.x, e.y); } }
        return r;
    }
    static bool Beruehrt(House a, House b, double luft) { for (int k = 0; k < 63; k++) { var e = b.Out((k % 9 / 8.0 - 0.5) * (b.W + luft), (k / 9 / 6.0 - 0.5) * (b.H + luft)); if (ImHaus2(a, e.x, e.y)) return true; e = a.Out((k % 9 / 8.0 - 0.5) * (a.W + luft), (k / 9 / 6.0 - 0.5) * (a.H + luft)); if (ImHaus2(b, e.x, e.y)) return true; } return false; }
    /// <summary>Gegenstände, die ineinander, in einer Linie oder in einem Haus stehen: beiseite rücken, sonst weglassen; Bäume weichen Gegenständen</summary>
    public void DingeOrdnen()
    {
        static int Rang(string k) => k switch { "tor" or "saeule" or "well" or "sack" or "igel" or "mast" => 5, "wrack" or "zelt" or "stand" or "rippe" or "stack" or "wood" => 4, "cart" or "dung" or "log" or "trommel" or "fass" => 3, "boulder" or "stones" or "mound" or "crates" or "trough" => 2, _ => 1 };
        bool Reihe(Prop a, Prop b) => a.Kind == b.Kind && a.Kind is "log" or "sack" or "mound" or "nebka" or "wehe" or "igel" or "rippe" or "bush" or "trommel";
        foreach (var p in Props) if (!p.Gone) foreach (var b in Barriers) { var (d, t) = Zur(b, p.X, p.Y); double soll = p.R * 0.8 + 0.3; if (d >= p.R * 0.6) continue; double L = Math.Max(Len(b), 1e-6), fx = b.X0 + (b.X1 - b.X0) * t / L, fy = b.Y0 + (b.Y1 - b.Y0) * t / L, nx = -(b.Y1 - b.Y0) / L, ny = (b.X1 - b.X0) / L; if ((p.X - fx) * nx + (p.Y - fy) * ny < 0) { nx = -nx; ny = -ny; } double x = fx + nx * soll, y = fy + ny * soll; if (ImHaus(x, y, p.R * 0.7) || Barriers.Any(q => q != b && Zur(q, x, y).d < p.R * 0.6) || RoadGap(x, y) < 3) { p.Gone = true; break; } p.X = x; p.Y = y; }
        foreach (var p in Props) if (!p.Gone && (RoadGap(p.X, p.Y) < 2.5 || ImHaus(p.X, p.Y, p.Kind == "bush" ? 0.2 : p.R * 0.5))) p.Gone = true;
        var ps = Props.Where(p => !p.Gone).ToList(); for (int i = 0; i < ps.Count; i++) for (int j = i + 1; j < ps.Count; j++) { var a = ps[i]; var b = ps[j]; if (a.Gone || b.Gone || Math.Abs(a.X - b.X) > 4 || Hyp(a.X - b.X, a.Y - b.Y) >= (a.R + b.R) * 0.62 || Reihe(a, b)) continue; if (Rang(a.Kind) >= Rang(b.Kind)) b.Gone = true; else a.Gone = true; }
        Trees.RemoveAll(t => Props.Any(p => !p.Gone && Math.Abs(p.X - t.X) < 4 && Hyp(p.X - t.X, p.Y - t.Y) < p.R * 0.75 + 0.2)); PropsVerschoben();
    }
    static bool ImHaus2(House o, double x, double y) { double c = Math.Cos(o.A), s = Math.Sin(o.A), dx = x - o.X, dy = y - o.Y; return Math.Abs(dx * c + dy * s) < o.W / 2 && Math.Abs(-dx * s + dy * c) < o.H / 2; }
}
