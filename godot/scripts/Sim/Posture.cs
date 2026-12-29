using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Haltung der Soldaten in der 3D-Fassung: ruhige Wechsel zwischen Liegen, Knien und Stehen und die Suche nach Schussfeld.
/// Hinlegen und Aufstehen kosten Zeit; wer liegt, bleibt einige Sekunden liegen und kriecht lieber, als gleich wieder aufzuspringen.
/// </summary>
public partial class World
{
    /// <summary>Höhe des Laufs über dem Boden: liegend, kniend, stehend</summary>
    public static readonly double[] Barrel = { 0.32, 1.0, 1.41 }; public const double DownT = 0.75, UpT = 1.05;

    /// <summary>gewünschte Haltung aus Men.Update gegen Mindestzeiten prüfen; x0, y0 = Lage vor diesem Schritt</summary>
    public void Calm(Unit u, Soldier s, double x0, double y0, double dt)
    {
        double t = Time; bool stay = false; if (s.State != SS.Ok || s.Riding || s.Climbing || s.HasFly || s.Daze > t || s.Dive > t || u.Pushing || u.Limbering) { if (s.Daze > t || s.Dive > t) s.Prone = true; if (s.Lay != s.Prone) { s.Lay = s.Prone; s.LayT = t; s.HoldT = t + 2; } s.LastKneel = s.Kneel; return; }
        if (s.WeichBis > t) { s.Lay = false; s.LayT = -99; s.LastKneel = false; return; } bool near = t - s.Near < 2 || u.State == US.Pinned, routed = u.State == US.Routed; if (!s.Moving && !s.Prone) s.Crawl = false;
        if (s.Prone && !s.Lay) { if (!near && t - s.LayT < 3 && !s.Moving) { s.Prone = false; s.Kneel = true; } else { s.Lay = true; s.LayT = t; s.HoldT = t + (near ? 3.6 : 2.8) + 2.6 * (1.2 - s.Nerve); s.BusyT = t + DownT; } }
        else if (!s.Prone && s.Lay)
        {
            if (t < s.HoldT && (!routed || t - s.LayT < 1.3))
            {
                // noch nicht hoch: kurze Wege kriechend, sonst liegen bleiben
                s.Prone = true; s.Kneel = false; double st = Hyp(s.X - x0, s.Y - y0); if (s.Moving && st > 1e-4 && u.Alert) { double k = Math.Min(1, 0.55 * dt / st); s.X = x0 + (s.X - x0) * k; s.Y = y0 + (s.Y - y0) * k; s.Crawl = true; s.Sp = 0.5; } else stay = true;
            }
            else { s.Lay = false; s.LayT = t; s.BusyT = t + (routed ? 0.6 : UpT); }
        }
        else if (s.Prone && s.Moving && !s.Crawl) { s.Crawl = true; double st = Hyp(s.X - x0, s.Y - y0), k = st > 1e-4 ? Math.Min(1, 0.6 * dt / st) : 1; s.X = x0 + (s.X - x0) * k; s.Y = y0 + (s.Y - y0) * k; s.Sp = 0.6; }
        else if (s.Prone && near) s.HoldT = Math.Max(s.HoldT, t + 1.6);
        if (!s.Prone && !s.Moving && s.Kneel != s.LastKneel) { if (t - s.KneelT < 2.2) s.Kneel = s.LastKneel; else s.KneelT = t; } s.LastKneel = s.Kneel;
        if (stay || t < s.BusyT) { s.X = x0; s.Y = y0; s.Moving = false; s.Crawl = false; s.Sp = 0; }
    }

    /// <summary>
    /// Platz und Haltung zum Schiessen: Wie hoch ragt vor dem Lauf auf, was die Kugel aufhält (Trichterrand, Aufwurf, Mauer, Holzstoss)?
    /// Der Mann rückt an den Rand, kniet, steht oder tritt auf die Schützenstufe. Ohne Ziel und unter schwerem Feuer bleibt er unten.
    /// </summary>
    public bool FirePlace(Unit u, Soldier s, ref double tx, ref double ty)
    {
        double t = Time; if (t >= s.PoseAt || Math.Abs(s.BaseX - tx) + Math.Abs(s.BaseY - ty) > 0.6)
        {
            bool same = Math.Abs(s.BaseX - tx) + Math.Abs(s.BaseY - ty) < 0.6; s.PoseAt = t + 1.4 + s.Nerve; s.BaseX = tx; s.BaseY = ty; Unit? g = null; if (s.Weapon >= 0 && s.Weapon < u.Weapons.Length && !u.HoldFire && u.State == US.Ok) { var ws = u.Weapons[s.Weapon]; if (!ws.W.Indirect) g = Get(ws.Target); }
            if (g is { Dead: false }) { s.FireUntil = t + 6; s.TgX = g.X; s.TgY = g.Y; }
            if (t >= s.FireUntil || u.State == US.Pinned) { s.Stance = -1; s.Lift = 0; } else if (!(same && Keep(u, s))) Choose(u, s, tx, ty);
        }
        if (s.Stance < 0) return false; tx = s.FireX; ty = s.FireY; return true;
    }
    /// <summary>der bisherige Schussplatz taugt noch: nicht wegen Kleinigkeiten umziehen</summary>
    bool Keep(Unit u, Soldier s) { if (s.Stance < 0) return false; if (s.Cover >= 0 && Cover.Points[s.Cover].House >= 0) return true; double a = Math.Atan2(s.TgY - s.FireY, s.TgX - s.FireX), n = Need(u, s.FireX, s.FireY, Math.Cos(a), Math.Sin(a), Math.Max(5, Hyp(s.TgX - s.FireX, s.TgY - s.FireY))); return n < Barrel[s.Stance] + s.Lift - 0.03 && n > (s.Stance == 0 ? -9 : Barrel[s.Stance - 1] - 0.35); }
    void Choose(Unit u, Soldier s, double bx, double by)
    {
        double a = Math.Atan2(s.TgY - by, s.TgX - bx), c = Math.Cos(a), n = Math.Sin(a), dist = Math.Max(5, Hyp(s.TgX - bx, s.TgY - by)), best = 1e9; string k = s.Cover >= 0 ? Cover.Points[s.Cover].Kind : ""; var dent = Map.DentUnder(bx, by, -0.2); bool dug = dent is { Kind: DK.Hole or DK.Trench or DK.Pit }, house = s.Cover >= 0 && Cover.Points[s.Cover].House >= 0; s.Stance = -1; s.Lift = 0; s.Blind = false;
        if (house) { s.Stance = 2; s.FireX = bx; s.FireY = by; return; }
        double fwd = dent is { Kind: DK.Crater } cr ? Math.Max(0, cr.R * 1.05 + (cr.X - bx) * c + (cr.Y - by) * n) : dent is { Kind: DK.Ditch } ? 1.3 : 0, side = k is "stack" or "hauswand" or "ruin" or "wreck" or "wood" or "corner" or "boulder" or "dung" or "well" or "crates" or "cart" || s.LeeId > 0 ? 2.7 : 0; bool calm = Time - u.LastShotAt > 12;
        for (double f = 0; f <= fwd + 1e-6; f += 0.2) for (int j = 0; j <= (int)(side / 0.45); j++) foreach (int sg in j == 0 ? new[] { 1 } : new[] { 1, -1 })
        {
            double l = j * 0.45 * sg, x = bx + c * f - n * l, y = by + n * f + c * l; if (GameMap.Speed[0][Map.TerrainAt(x, y)] <= 0) continue; if (j > 0 && Collide.HousesNear(Map, x, y, 1).Any(h => Collide.HouseGap(Map.Houses[h], x, y, 0.15).g < 0)) continue; double need = Need(u, x, y, c, n, dist), lift = 0; int st = need < Barrel[0] - 0.05 ? 0 : need < Barrel[1] - 0.07 ? 1 : need < Barrel[2] - 0.06 ? 2 : 3;
            if (st == 3) { if (!dug || need > Barrel[2] + 0.42) continue; lift = need - Barrel[2] + 0.08; st = 2; }
            // frei stehende Männer liegen; hinter einer Deckung kostet Höhe wenig, solange sie verdeckt ist
            double sc = (dug ? 0 : new[] { 0, 0.35, 0.65 }[st]) + f * 0.10 + Math.Abs(l) * 0.16 + (st > 0 && need < 0.12 ? 0.8 : 0); if (st == 0 && k is "wall" or "corner" && l != 0) sc += 0.3; if (st == 0 && Map.VegAt(x, y) > 0.45) { st = 1; sc += 0.12; } if (st == 0 && calm && s.Nerve > 0.7 && !dug && need < 0.1) st = 1; if (sc < best) { best = sc; s.Stance = st; s.Lift = lift; s.FireX = x; s.FireY = y; }
        }
        if (s.Stance < 0) s.Blind = true;
    }
    /// <summary>nötige Höhe des Laufs, damit die Schusslinie auf den ersten Metern über Boden und Hindernisse geht</summary>
    double Need(Unit u, double x, double y, double c, double n, double dist)
    {
        double z = GH(x, y), slope = Clamp((GH(x + c * dist, y + n * dist) + 0.8 - z - 0.8) / dist, -0.2, 0.3), hi = -1; for (double q = 0.35; q < 5.2; q += q < 2.4 ? 0.22 : 0.45) { double px = x + c * q, py = y + n * q, h = GH(px, py) - z - slope * q; if (h > hi) hi = h; if (Collide.HousesNear(Map, px, py, 0.6).Any(k => !Map.Houses[k].Ruin && Collide.HouseGap(Map.Houses[k], px, py, 0).g < -0.42)) return 9; }
        foreach (var b in BarriersNear(x + c * 2, y + n * 2, 2.4)) { if (b.Kind is "fence" or "hedge" or "wire") continue; if (!Cross(x, y, x + c * 4.5, y + n * 4.5, b, out double at, out _)) continue; double q = at * 4.5, h = GH(x + c * q, y + n * q) - z + (b.Kind == "ruin" ? b.Top : 1.2) - slope * q; if (h > hi) hi = h; }
        foreach (var p in Map.PropsNear(x + c * 2, y + n * 2, 2.6)) { if (Things.Of(p.Kind).Soft || p.Kind == "igel") continue; double q = (p.X - x) * c + (p.Y - y) * n, o = Math.Abs(-(p.X - x) * n + (p.Y - y) * c); if (q < 0.2 || o > p.R * 0.85) continue; double h = GH(p.X, p.Y) - z + p.H * (1 - 0.35 * o / p.R) - slope * q; if (h > hi) hi = h; }
        foreach (var b in CollBodies) { if (Math.Abs(b.X - x) + Math.Abs(b.Y - y) > 12 || b.Id == u.Id) continue; for (double q = 0.5; q < 6; q += 0.7) if (Collide.PointGap(b, x + c * q, y + n * q, 0).g < -0.15) return 9; } foreach (var h in Hulks) if (Hyp(h.X - x, h.Y - y) < 8 && Box(x, y, 0.8, c * 7, n * 7, 0, h.X, h.Y, h.A, h.B.Len / 2, h.B.Wid / 2, 0, 2, out _, out _)) return 9;
        return hi;
    }
}

public partial class World
{
    /// <summary>Vorfahrt auf der einspurigen Brücke: Meter bis zum Haltepunkt, wenn gerade Gegenverkehr die Fahrbahn hat; sonst sehr gross</summary>
    double BridgeWait(double x, double y, List<Pt> path, out Pt? side)
    {
        side = null; if (Map.Flow == null || path.Count == 0) return 1e9; foreach (var c in Map.Flow.Cross)
        {
            if (c.Ford) continue; double s = (x - c.A.X) * c.Ux + (y - c.A.Y) * c.Uy, q = -(x - c.A.X) * c.Uy + (y - c.A.Y) * c.Ux; if (s < -60 || s > c.Len + 60 || Math.Abs(q) > 45) continue; bool on = s > -1.5 && s < c.Len + 1.5 && Math.Abs(q) < c.W / 2 + 1.5; int dir = 0; double at = s; for (int i = 0; i < Math.Min(path.Count, 12); i++) { double e = (path[i].X - c.A.X) * c.Ux + (path[i].Y - c.A.Y) * c.Uy; if (at < c.Len / 2 && e > c.Len / 2) { dir = 1; break; } if (at > c.Len / 2 && e < c.Len / 2) { dir = -1; break; } } if (on) { if (dir == 0) { double e = (path[^1].X - c.A.X) * c.Ux + (path[^1].Y - c.A.Y) * c.Uy; dir = e > s ? 1 : -1; } if (c.Dir == 0) { c.Dir = dir; c.Since = Time; } c.Used = Time; continue; }
            if (dir == 0) continue; double gap = dir > 0 ? -s : s - c.Len; if (gap > 45) continue; if (c.Dir != 0 && Time - c.Used > 3) c.Dir = 0; if (c.Dir == 0) { c.Dir = dir; c.Since = Time; c.Used = Time; }
            // zu lange nur eine Richtung: neue Wagen warten, bis die andere Seite durch ist
            if (c.Dir == dir && (Time - c.Other > 6 || Time - c.Since < 25)) { if (gap < 22) c.Used = Time; continue; } if (c.Dir != dir) c.Other = Time; { double back = gap < 4 ? 22 : 16, ex = dir > 0 ? c.A.X : c.B.X, ey = dir > 0 ? c.A.Y : c.B.Y; foreach (double r in new[] { 7.0, -7, 10, -10 }) { double wx = ex - c.Ux * dir * back - c.Uy * dir * r, wy = ey - c.Uy * dir * back + c.Ux * dir * r; if (Nav!.Pass(2, wx, wy) && !CollBodies.Any(b => b.V < 0.3 && Hyp(b.X - wx, b.Y - wy) < 5)) { side = new Pt(wx, wy, true); break; } } return Math.Max(0, gap - 15); }
        } return 1e9;
    }
}
