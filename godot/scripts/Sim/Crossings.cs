using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>Brücke oder Furt: von Ufer A nach Ufer B, begehbar auf Breite W</summary>
public class Crossing { public Pt A = null!, B = null!, Mid = null!; public bool Ford; public double W, Ux, Uy, Len; /** Vorfahrt: befahrene Richtung, seit wann, letzte Nutzung, letzte Anfrage der Gegenrichtung */ public int Dir; public double Since, Used = -99, Other = -99; }

/// <summary>
/// Nur 3D-Fassung: Im 2D-Prototyp war der ganze Kartenbereich um eine Brücke begehbar. Hier führt der Weg
/// über die Fahrbahn, niemand läuft daneben durchs Wasser, und das Flusstal hat ein gleichmässiges Gefälle.
/// </summary>
public partial class GameMapRiver
{
    public const double Water = 27; // halbe Breite des Wassers
    readonly GameMap m; public readonly List<Crossing> Cross = new(); readonly bool[] near; double w0, w1;
    public GameMapRiver(GameMap map)
    {
        m = map; near = new bool[m.W * m.H]; if (m.River.Count == 0) return;
        for (int cy = 0; cy < m.H; cy++) for (int cx = 0; cx < m.W; cx++) near[cy * m.W + cx] = Dist((cx + 0.5) * m.Cell, (cy + 0.5) * m.Cell) < 56;
        // Wasserspiegel: gerades Gefälle durch die tiefsten Ufer
        double sx = 0, sy = 0, sxx = 0, sxy = 0; int n = 0; foreach (var p in m.River) { if (p.Y < 0 || p.Y > m.Height) continue; double e = m.ElevAt(p.X, p.Y), t = p.Y / m.Height; sx += t; sy += e; sxx += t * t; sxy += t * e; n++; }
        double k = (n * sxy - sx * sy) / Or(n * sxx - sx * sx, 1); k = Clamp(k, -5, 5); w0 = Math.Max(1.5, (sy - k * sx) / n - 1.5); w1 = Math.Max(1.5, w0 + k);
        for (int cy = 0; cy < m.H; cy++) for (int cx = 0; cx < m.W; cx++) { double x = (cx + 0.5) * m.Cell, y = (cy + 0.5) * m.Cell, d = Dist(x, y), s = Clamp((d - 45) / 130, 0, 1); s = s * s * (3 - 2 * s); int i = cy * m.W + cx; m.Elev[i] = (float)(Level(y) + 1.6 + (m.Elev[i] - Level(y) - 1.6) * s); }
        foreach (var r in m.Roads) for (int i = 0; i + 1 < r.Count; i++) for (int j = 0; j + 1 < m.River.Count; j++)
        {
            Pt a = r[i], b = r[i + 1], c = m.River[j], d = m.River[j + 1]; double rx = b.X - a.X, ry = b.Y - a.Y, qx = d.X - c.X, qy = d.Y - c.Y, den = rx * qy - ry * qx; if (Math.Abs(den) < 1e-6) continue; double t = ((c.X - a.X) * qy - (c.Y - a.Y) * qx) / den, u = ((c.X - a.X) * ry - (c.Y - a.Y) * rx) / den; if (t < 0 || t > 1 || u < 0 || u > 1) continue;
            var p = new Pt(a.X + rx * t, a.Y + ry * t); if (p.Y < 5 || p.Y > m.Height - 5 || Cross.Any(o => Hyp(o.Mid.X - p.X, o.Mid.Y - p.Y) < 45)) continue; double l = Hyp(rx, ry), ql = Hyp(qx, qy), ux = rx / l, uy = ry / l; double nx = -qy / ql, ny = qx / ql, dot = ux * nx + uy * ny; if (Math.Abs(dot) < 0.8) { ux = nx * Math.Sign(dot); uy = ny * Math.Sign(dot); }
            double La = 25, Lb = 25; while (La < 60 && Dist(p.X - ux * La, p.Y - uy * La) < 31) La++; while (Lb < 60 && Dist(p.X + ux * Lb, p.Y + uy * Lb) < 31) Lb++; bool ford = p.Y > m.Height * 0.75;
            Cross.Add(new Crossing { Mid = p, A = new Pt(p.X - ux * La, p.Y - uy * La), B = new Pt(p.X + ux * Lb, p.Y + uy * Lb), Ux = ux, Uy = uy, Len = La + Lb, Ford = ford, W = ford ? 20 : 6.6 });
        }
    }
    public double Dist(double x, double y) => m.River.Count == 0 ? 1e9 : GameMap.DistToPolyline(x, y, m.River);
    public double Level(double y) => w0 + (w1 - w0) * y / m.Height;
    public bool Near(double x, double y) => near[Math.Min(m.H - 1, Math.Max(0, (int)(y / m.Cell))) * m.W + Math.Min(m.W - 1, Math.Max(0, (int)(x / m.Cell)))];
    public Crossing? On(double x, double y, double extra = 0) { foreach (var c in Cross) { double dx = x - c.A.X, dy = y - c.A.Y, s = dx * c.Ux + dy * c.Uy, q = -dx * c.Uy + dy * c.Ux; if (s > -1 && s < c.Len + 1 && Math.Abs(q) < c.W / 2 + extra) return c; } return null; }

    /// <summary>Punkt aus dem Wasser holen: auf die Brücke, wenn er dicht daneben liegt, sonst ans Ufer</summary>
    public void Keep(ref double x, ref double y, double margin)
    {
        if (!Near(x, y)) return; double d = Dist(x, y); if (d > Water + margin) return;
        foreach (var c in Cross) { double dx = x - c.A.X, dy = y - c.A.Y, s = dx * c.Ux + dy * c.Uy, q = -dx * c.Uy + dy * c.Ux, h = c.W / 2 - margin; if (s < -2 || s > c.Len + 2 || Math.Abs(q) > c.W / 2 + 9) continue; if (Math.Abs(q) <= h) return; double k = Math.Sign(q) * h - q; x += -c.Uy * k; y += c.Ux * k; return; }
        // vom Flusslauf weg
        double e = 0.5, gx = Dist(x + e, y) - Dist(x - e, y), gy = Dist(x, y + e) - Dist(x, y - e), l = Hyp(gx, gy); if (l < 1e-6) { gx = 1; gy = 0; l = 1; } x += gx / l * (Water + margin - d); y += gy / l * (Water + margin - d);
    }

    /// <summary>Weg über die nächste Brücke oder Furt führen, Ziele im Wasser ans Ufer legen</summary>
    public List<Pt> Route(List<Pt> path, Pt from)
    {
        if (Cross.Count == 0 || path.Count == 0) return path; var o = new List<Pt>(); var prev = from; bool wet = false; Pt lastDry = from; const double bank = 31;
        foreach (var p in path)
        {
            double L = Hyp(p.X - prev.X, p.Y - prev.Y); int n = Math.Max(1, (int)(L / 4)); 
            for (int i = 1; i <= n; i++)
            {
                double x = prev.X + (p.X - prev.X) * i / n, y = prev.Y + (p.Y - prev.Y) * i / n; bool w = Near(x, y) && Dist(x, y) < bank;
                if (w && !wet) { wet = true; } else if (!w && wet)
                {
                    wet = false; double mx = (x + lastDry.X) / 2, my = (y + lastDry.Y) / 2; var c = Cross.MinBy(q => Hyp(q.Mid.X - mx, q.Mid.Y - my))!; double sa = (lastDry.X - c.Mid.X) * c.Ux + (lastDry.Y - c.Mid.Y) * c.Uy, sb = (x - c.Mid.X) * c.Ux + (y - c.Mid.Y) * c.Uy;
                    if (sa * sb < 0) { o.Add(sa < 0 ? new Pt(c.A.X, c.A.Y) : new Pt(c.B.X, c.B.Y)); o.Add(sa < 0 ? new Pt(c.B.X, c.B.Y) : new Pt(c.A.X, c.A.Y)); }
                }
                if (!w) lastDry = new Pt(x, y);
            }
            if (!(Near(p.X, p.Y) && Dist(p.X, p.Y) < bank)) o.Add(p); prev = p;
        }
        if (o.Count == 0 || wet) { double x = path[^1].X, y = path[^1].Y; if (On(x, y) is { Ford: true }) o.Add(path[^1]); else o.Add(lastDry); }
        return o;
    }
}
