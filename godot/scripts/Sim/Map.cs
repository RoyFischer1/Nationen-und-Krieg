using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

public class Base { public Nation Side; public double Built, Capture; public Nation? CapBy; public double? TakenAt; }
public class Zone { public string Id = "", Name = ""; public double X, Y, R; public Nation? Owner; public Pt Site = new(0, 0); public Base? Base; public List<Pt> Supply = new(); }
public struct Hit { public double Lx, Ly, R; public bool Roof; }
public partial class House { public double X, Y, W, H, A; public string Kind = "house", Style = ""; public double Hp, MaxHp; public bool Ruin, Burnt; public List<Hit> Hits = new(); public double Fire; public double Side; /** Zähler für das Bild: ändert sich bei Schaden */ public int Rev; }
public class Yard { public double X, Y, A, W, H; public string Kind = ""; }
public struct Tree { public double X, Y, R; public bool Conifer; }
public class Barrier
{
    public double X0, Y0, X1, Y1; public string Kind = ""; /** Anfang und Länge der ursprünglichen Linie: Steine, Latten und Büsche behalten ihren Platz, wenn ein Stück herausbricht */ public double OX, OY, OL = -1;
    public Barrier Piece(double a, double b) { double L = Math.Max(1e-6, Math.Sqrt((X1 - X0) * (X1 - X0) + (Y1 - Y0) * (Y1 - Y0))), ux = (X1 - X0) / L, uy = (Y1 - Y0) / L; return new Barrier { X0 = X0 + ux * a, Y0 = Y0 + uy * a, X1 = X0 + ux * b, Y1 = Y0 + uy * b, Kind = Kind, OX = OL < 0 ? X0 : OX, OY = OL < 0 ? Y0 : OY, OL = OL < 0 ? L : OL, House = House, Seg = Seg, Top = Top, Need = Need }; }
    /** nur Mauerreste ("ruin"): Haus, Wandstück, Höhe in m und Gewicht, das sie umwirft */ public int House = -1, Seg; public double Top = 1.2, Need = 8; }
public struct Flat { public double X0, Y0, X1, Y1, A; public bool Hedge; /** Trümmer: Art und zugehörige Linie, damit genau die herausgebrochenen Steine und Latten daliegen */ public string? Kind; public double OX, OY, OL, V; }
public class MapOptions { public Country Left = Country.DE, Right = Country.PL; public Country Army(Nation n) => n == Nation.DE ? Left : Right; /** 2 gegen 2: zweiter Kommandeur je Seite mit eigener Armee */ public bool Zwei; public Country Left2 = Country.DE, Right2 = Country.PL; public Country Army(Nation n, int k) => k == 0 || !Zwei ? Army(n) : n == Nation.DE ? Left2 : Right2; public MapOptions Copy() => (MapOptions)MemberwiseClone(); public Schauplatz Ort = Schauplatz.Polen; public int Size = 1200; public bool River = true, Luft = true; public int Towns = 3; /** Zeitraum 1939, 1940 oder 1941; ändert die Karte nicht */ public int Year = 1939; }

public partial class GameMap
{
    public MapOptions Opt = new();
    public string Name = "", Code = ""; public int W, H; public double Cell = 25, Width, Height; public byte[] Terrain = null!; public float[] Elev = null!;
    public List<List<Pt>> Roads = new(); public List<Pt> River = new(); public List<House> Houses = new(); public List<Tree> Trees = new(); public List<Barrier> Barriers = new(); public List<Zone> Zones = new(); public List<Yard> Yards = new(); public List<Flat> Flattened = new();
    public Pt[] Hq = new Pt[2]; public GameMapRiver? Flow; public int BarrierRev; public Dictionary<int, List<int>>? HouseGrid;

    public const int OPEN = 0, FOREST = 1, TOWN = 2, ROAD = 3, RIVER = 4, BRIDGE = 5, FORD = 6;
    public static readonly string[] TerrainName = { "Offenes Gelände", "Wald", "Ortschaft", "Strasse", "Fluss", "Brücke", "Furt" };
    static readonly double[] Obstacle = { 0, 14, 9, 0, 0, 0, 0 };
    /// <summary>[foot, horse, wheel, track, towed][Gelände]</summary>
    public static readonly double[][] Speed = { new[] { 0.9, 0.7, 0.85, 1.0, 0, 1.0, 0.4 }, new[] { 0.9, 0.5, 0.8, 1.0, 0, 1.0, 0.5 }, new[] { 0.5, 0.2, 0.7, 1.0, 0, 1.0, 0.2 }, new[] { 0.6, 0.25, 0.7, 1.0, 0, 1.0, 0.35 }, new[] { 0.5, 0.2, 0.7, 1.0, 0, 1.0, 0.2 } };
    public static readonly double[] CoverHit = { 1, 0.65, 0.55, 1, 1, 1, 1.1 };
    public static readonly double[] Conceal = { 1, 0.5, 0.55, 1, 1, 1, 1 };

    /// <summary>genaues Gelände im 3-m-Raster (nur 3D): Fahrbahn, Wasser und Brücke so, wie man sie sieht</summary>
    byte[]? fine; int fw, fh; const double FC = 3;
    public void MakeFine()
    {
        var o = new byte[(int)Math.Ceiling(Width / FC) * (int)Math.Ceiling(Height / FC)]; int w0 = (int)Math.Ceiling(Width / FC), h0 = (int)Math.Ceiling(Height / FC); var rd = new float[o.Length]; Array.Fill(rd, 99f);
        foreach (var r in Roads) for (int s = 0; s + 1 < r.Count; s++) { Pt a = r[s], b = r[s + 1]; double vx = b.X - a.X, vy = b.Y - a.Y, l2 = Or(vx * vx + vy * vy, 1); for (int j = Math.Max(0, (int)((Math.Min(a.Y, b.Y) - 8) / FC)); j <= Math.Min(h0 - 1, (Math.Max(a.Y, b.Y) + 8) / FC); j++) for (int i = Math.Max(0, (int)((Math.Min(a.X, b.X) - 8) / FC)); i <= Math.Min(w0 - 1, (Math.Max(a.X, b.X) + 8) / FC); i++) { double x = (i + 0.5) * FC, y = (j + 0.5) * FC, t = Math.Clamp(((x - a.X) * vx + (y - a.Y) * vy) / l2, 0, 1); rd[j * w0 + i] = (float)Math.Min(rd[j * w0 + i], Hyp(x - a.X - vx * t, y - a.Y - vy * t)); } }
        for (int j = 0; j < h0; j++) for (int i = 0; i < w0; i++) { double x = (i + 0.5) * FC, y = (j + 0.5) * FC; int t = Terrain[Math.Min(H - 1, (int)(y / Cell)) * W + Math.Min(W - 1, (int)(x / Cell))]; if (t is ROAD or RIVER or BRIDGE or FORD) t = OPEN; if (rd[j * w0 + i] < 4) t = ROAD; if (Flow != null && Flow.Near(x, y) && Flow.Dist(x, y) < 28.5) t = Flow.On(x, y, 1.6) is { } c ? c.Ford ? FORD : BRIDGE : RIVER; o[j * w0 + i] = (byte)t; } fw = w0; fh = h0; fine = o;
    }
    public int TerrainAt(double x, double y)
    {
        if (fine != null) return fine[Math.Min(fh - 1, Math.Max(0, (int)(y / FC))) * fw + Math.Min(fw - 1, Math.Max(0, (int)(x / FC)))];
        int cx = Math.Min(W - 1, Math.Max(0, (int)Math.Floor(x / Cell))), cy = Math.Min(H - 1, Math.Max(0, (int)Math.Floor(y / Cell)));
        return Terrain[cy * W + cx];
    }

    public double ElevAt(double x, double y)
    {
        double fx = Math.Min(W - 1.001, Math.Max(0, x / Cell - 0.5)), fy = Math.Min(H - 1.001, Math.Max(0, y / Cell - 0.5));
        int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy); double tx = fx - x0, ty = fy - y0;
        double a = Elev[y0 * W + x0], b = Elev[y0 * W + x0 + 1], c = Elev[(y0 + 1) * W + x0], d = Elev[(y0 + 1) * W + x0 + 1];
        return (a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty;
    }

    /// <summary>orte = bebautes Gebiet sperrt als Ganzes (2D-Fassung); in 3D zählen stattdessen die einzelnen Häuser, Mauern und Trümmer</summary>
    public bool LineOfSight(double x0, double y0, double x1, double y1, bool orte = true)
    {
        double dx = x1 - x0, dy = y1 - y0, dist = Hyp(dx, dy);
        if (dist < 70) return true;
        double z0 = ElevAt(x0, y0) + 2, z1 = ElevAt(x1, y1) + 2, step = Cell / 2; int n = (int)Math.Ceiling(dist / step); double edge = 35 / dist;
        for (int i = 1; i < n; i++)
        {
            double t = (double)i / n, x = x0 + dx * t, y = y0 + dy * t; bool nearEnd = t < edge || t > 1 - edge; int tt = TerrainAt(x, y);
            double ground = ElevAt(x, y) + (nearEnd || tt == TOWN && !orte ? 0 : Obstacle[tt]);
            if (ground > z0 + (z1 - z0) * t) return false;
        }
        return true;
    }

    static float[] ValueNoise(Rng rng, int w, int h, double scale)
    {
        int gw = (int)Math.Ceiling(w / scale) + 2, gh = (int)Math.Ceiling(h / scale) + 2; var grid = new float[gw * gh]; for (int i = 0; i < grid.Length; i++) grid[i] = (float)rng.Next();
        var o = new float[w * h]; static double S(double t) => t * t * (3 - 2 * t);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            double fx = x / scale, fy = y / scale; int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy); double tx = S(fx - x0), ty = S(fy - y0);
            double a = grid[y0 * gw + x0], b = grid[y0 * gw + x0 + 1], c = grid[(y0 + 1) * gw + x0], d = grid[(y0 + 1) * gw + x0 + 1];
            o[y * w + x] = (float)((a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty);
        }
        return o;
    }

    public static double DistToPolyline(double px, double py, List<Pt> line)
    {
        double best = double.PositiveInfinity;
        for (int i = 0; i < line.Count - 1; i++)
        {
            Pt a = line[i], b = line[i + 1]; double vx = b.X - a.X, vy = b.Y - a.Y, l2 = Or(vx * vx + vy * vy, 1), t = Math.Max(0, Math.Min(1, ((px - a.X) * vx + (py - a.Y) * vy) / l2));
            best = Math.Min(best, Hyp(px - (a.X + vx * t), py - (a.Y + vy * t)));
        }
        return best;
    }

    static List<Pt> Wiggle(Rng rng, Pt[] pts, double amp)
    {
        var o = new List<Pt>();
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Pt a = pts[i], b = pts[i + 1]; int segs = Math.Max(2, Round(Hyp(b.X - a.X, b.Y - a.Y) / 120)); double nx = -(b.Y - a.Y), ny = b.X - a.X, nl = Or(Hyp(nx, ny), 1), phase = rng.Range(0, 6.28);
            for (int s = 0; s < segs; s++) { double t = (double)s / segs, off = Math.Sin(t * Math.PI) * Math.Sin(phase + t * 5) * amp; o.Add(new Pt(a.X + (b.X - a.X) * t + nx / nl * off, a.Y + (b.Y - a.Y) * t + ny / nl * off)); }
        }
        o.Add(pts[^1]); return o;
    }

    static readonly string[] TownNames = { "Dąbrowa", "Wola", "Kłodawa", "Zelów", "Brzeziny", "Łęki", "Strzelce", "Bielawy", "Rogów", "Chełmno", "Sobota", "Mokra", "Wizna", "Lipniki", "Borowo" };

    /// <summary>Mischt wie Array.sort(() => rng - 0.5) in V8 (Lauf erkennen, dann binäres Einfügen), damit die Karten übereinstimmen</summary>
    static List<string> ShuffleLikeV8(string[] src, Rng rng)
    {
        var a = src.ToList(); int n = a.Count, run = 2; double C() => rng.Next() - 0.5; bool desc = C() < 0;
        for (int i = 2; i < n; i++) { double o = C(); if (desc ? o >= 0 : o < 0) break; run++; }
        if (desc) a.Reverse(0, run);
        for (int st = run; st < n; st++) { var p = a[st]; int l = 0, r = st; while (l < r) { int mid = l + ((r - l) >> 1); if (C() < 0) r = mid; else l = mid + 1; } a.RemoveAt(st); a.Insert(l, p); }
        return a;
    }

    public static string MapCode(long seed, MapOptions o) => $"{seed}-{Round(o.Size / 100.0)}-{(o.River ? "F" : "O")}-{o.Towns}{(o.Ort switch { Schauplatz.Nordafrika => "-N", Schauplatz.Ukraine => "-U", Schauplatz.Moskau => "-M", _ => "" })}";
    public static (long seed, MapOptions o)? ParseCode(string c)
    {
        var m = System.Text.RegularExpressions.Regex.Match(c.Trim(), @"^(\d{1,9})-(\d+)-([FO])-(\d)(-[NUM])?$"); if (!m.Success) return null; int size = int.Parse(m.Groups[2].Value) * 100;
        if (!new[] { 900, 1100, 1200, 1500, 1600, 2200 }.Contains(size)) return null;
        return (long.Parse(m.Groups[1].Value), new MapOptions { Size = size, River = m.Groups[3].Value == "F", Towns = m.Groups[4].Value == "7" ? 7 : m.Groups[4].Value == "5" ? 5 : 3, Zwei = m.Groups[4].Value == "7", Ort = m.Groups[5].Value switch { "-N" => Schauplatz.Nordafrika, "-U" => Schauplatz.Ukraine, "-M" => Schauplatz.Moskau, _ => Schauplatz.Polen } });
    }

    // ------------------------------------------------------------ 2 gegen 2: quadratisch angelegte Karte mit sieben Orten

    /// <summary>A und D gehören links, C und E rechts; B liegt in der Mitte, F oben, G unten</summary>
    static readonly (string id, double fx, double fy)[] Orte7 = { ("A", 0.235, 0.27), ("B", 0.50, 0.50), ("C", 0.765, 0.73), ("D", 0.235, 0.73), ("E", 0.765, 0.27), ("F", 0.50, 0.15), ("G", 0.50, 0.85) };
    /// <summary>vier Hauptquartiere: links oben, rechts unten, links unten, rechts oben (Reihenfolge: Seite + 2 × Kommandeur)</summary>
    static Pt[] Lager(double w, double h, Rng r) => new[] { new Pt(70, h * r.Range(0.22, 0.32)), new Pt(w - 70, h * r.Range(0.68, 0.78)), new Pt(70, h * r.Range(0.68, 0.78)), new Pt(w - 70, h * r.Range(0.22, 0.32)) };
    static List<List<Pt>> Strassen7(Rng r, List<Zone> z, Pt[] hq, double S, double h)
    {
        Pt P(int i) => new(z[i].X, z[i].Y); Pt A = P(0), B = P(1), C = P(2), D = P(3), E = P(4), F = P(5), G = P(6); Pt Vor(int i, int s) => new(hq[i].X + 60 * s, hq[i].Y); List<Pt> W(double k, params Pt[] p) => Wiggle(r, p, S * k);
        return new() { W(0.02, hq[0], Vor(0, 1), A, B, C, Vor(1, -1), hq[1]), W(0.02, hq[2], Vor(2, 1), D, B, E, Vor(3, -1), hq[3]), W(0.018, A, F, E), W(0.018, D, G, C), W(0.018, new Pt(A.X + r.Range(-50, 50), 0), A, D, new Pt(D.X + r.Range(-50, 50), h)), W(0.018, new Pt(E.X + r.Range(-50, 50), 0), E, C, new Pt(C.X + r.Range(-50, 50), h)) };
    }

    public static GameMap Generate(long seed, MapOptions opts)
    {
        var rng = new Rng(seed); const double cell = 25; double S = opts.Size; int w = Round(S / cell), h = w; double width = w * cell, height = h * cell; int n = w * h;
        var terrain = new byte[n]; var elev = new float[n]; double k = w / 60.0;
        var n1 = ValueNoise(rng, w, h, Math.Max(6, 12 * k)); var n2 = ValueNoise(rng, w, h, Math.Max(3, 5 * k));
        var hqDE = new Pt(70, height * rng.Range(0.35, 0.65)); var hqPL = new Pt(width - 70, height * rng.Range(0.35, 0.65));
        var names = ShuffleLikeV8(TownNames, rng); double r = Math.Max(100, S * 0.085);
        Zone Z(string id, double x, double y) { var nm = names[^1]; names.RemoveAt(names.Count - 1); return new Zone { Id = id, Name = nm, X = x, Y = y, R = r, Site = new Pt(x, y) }; }
        var zones = new List<Zone>(); void AddZone(string id, double xa, double xb, double ya, double yb) { double x = width * rng.Range(xa, xb), y = height * rng.Range(ya, yb); zones.Add(Z(id, x, y)); }
        Pt[] hqs = { hqDE, hqPL }; if (opts.Zwei) { opts.Towns = 7; hqs = Lager(width, height, rng); hqDE = hqs[0]; hqPL = hqs[1]; foreach (var (id, fx, fy) in Orte7) AddZone(id, fx - 0.025, fx + 0.025, fy - 0.03, fy + 0.03); }
        else { AddZone("A", 0.25, 0.3, 0.3, 0.7); AddZone("B", 0.47, 0.53, 0.3, 0.7); AddZone("C", 0.7, 0.75, 0.3, 0.7);
        if (opts.Towns == 5) { AddZone("D", 0.4, 0.6, 0.1, 0.18); AddZone("E", 0.4, 0.6, 0.82, 0.9); } }
        Pt A = new(zones[0].X, zones[0].Y), B = new(zones[1].X, zones[1].Y), C = new(zones[2].X, zones[2].Y);
        var river = new List<Pt>();
        if (opts.River) { double rx = (A.X + B.X) / 2, amp = S * 0.04, ph = rng.Range(0, 6); for (double y = -50; y <= height + 50; y += 40) river.Add(new Pt(rx + amp * Math.Sin(y / (S * 0.18) + ph) + amp * 0.4 * Math.Sin(y / (S * 0.07)), y)); }
        var roads = opts.Zwei ? Strassen7(rng, zones, hqs, S, height) : new List<List<Pt>> { Wiggle(rng, new[] { hqDE, new Pt(hqDE.X + 60, hqDE.Y), A, B, C, new Pt(hqPL.X - 60, hqPL.Y), hqPL }, S * 0.02) };
        if (!opts.Zwei) {
        roads.Add(Wiggle(rng, new[] { new Pt(A.X, 0), A, new Pt(A.X + rng.Range(-80, 80), height) }, S * 0.025));
        roads.Add(Wiggle(rng, new[] { new Pt(C.X, 0), C, new Pt(C.X + rng.Range(-80, 80), height) }, S * 0.025));
        if (opts.Towns == 5) { Pt D = new(zones[3].X, zones[3].Y), E = new(zones[4].X, zones[4].Y); roads.Add(Wiggle(rng, new[] { A, D, C }, S * 0.02)); roads.Add(Wiggle(rng, new[] { A, E, C }, S * 0.02)); roads.Add(Wiggle(rng, new[] { D, B, E }, S * 0.015)); }
        else { double bx = B.X + rng.Range(-100, 100), by = rng.Next() < 0.5 ? 0 : height; roads.Add(Wiggle(rng, new[] { B, new Pt(bx, by) }, S * 0.02)); }
        }
        foreach (var z in zones) z.Site = new Pt(z.X + rng.Range(-20, 20), z.Y + 28);
        for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++)
        {
            int i = cy * w + cx; double px = (cx + 0.5) * cell, py = (cy + 0.5) * cell, e = n1[i] * 32.0 + n2[i] * 9.0, dr = river.Count > 0 ? DistToPolyline(px, py, river) : double.PositiveInfinity;
            e -= Math.Max(0, 1 - dr / (S * 0.2)) * 14;
            foreach (var z in zones) { double dz = Hyp(px - z.X, py - z.Y), R = z.R * 1.6; if (dz < R) e = e * (0.6 + 0.4 * (dz / R)) + 4 * (1 - dz / R); }
            elev[i] = (float)Math.Max(0, e);
        }
        var fn = ValueNoise(rng, w, h, Math.Max(4, 6 * k)); var fb = ValueNoise(rng, w, h, Math.Max(8, 15 * k));
        for (int i = 0; i < n; i++) if (fn[i] * 0.6 + fb[i] * 0.6 > 0.8) terrain[i] = FOREST;
        for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++) { double px = (cx + 0.5) * cell, py = (cy + 0.5) * cell; if (hqs.Any(q => Hyp(px - q.X, py - q.Y) < 140)) terrain[cy * w + cx] = OPEN; }
        var houses = new List<House>();
        foreach (var z in zones) { double rr = z.R * 0.8; for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++) { double px = (cx + 0.5) * cell, py = (cy + 0.5) * cell; if (Hyp(px - z.X, py - z.Y) < rr * (0.85 + 0.3 * n2[cy * w + cx])) terrain[cy * w + cx] = TOWN; } }
        bool Fits(double hx, double hy, double rad) => houses.All(o => Hyp(o.X - hx, o.Y - hy) > rad + Math.Max(o.W, o.H) * 0.55) && zones.All(z => Hyp(z.Site.X - hx, z.Site.Y - hy) > rad + 22) && roads.All(q => DistToPolyline(hx, hy, q) > rad + 5);
        foreach (var z in zones)
        {
            double rr = z.R * 0.8;
            for (int t = 0; t < 40; t++) { double cx = z.X + rng.Range(-50, 50), cy = z.Y + rng.Range(-50, 50); if (Fits(cx, cy, 20)) { houses.Add(new House { X = cx, Y = cy, W = 26, H = 13, A = rng.Range(-0.2, 0.2), Kind = "church" }); break; } }
            foreach (var rd in roads) for (int i = 0; i < rd.Count - 1; i++)
            {
                Pt a = rd[i], b = rd[i + 1]; double len = Hyp(b.X - a.X, b.Y - a.Y), ang = Math.Atan2(b.Y - a.Y, b.X - a.X);
                for (double d = 0; d < len; d += 21)
                {
                    double px = a.X + Math.Cos(ang) * d, py = a.Y + Math.Sin(ang) * d; if (Hyp(px - z.X, py - z.Y) > rr) continue;
                    foreach (int side in new[] { -1, 1 })
                    {
                        if (rng.Next() < 0.12) continue;
                        double hw = rng.Range(11, 16), hh = rng.Range(7, 9.5), off = hh / 2 + rng.Range(7, 11), hx = px + Math.Cos(ang + side * Math.PI / 2) * off, hy = py + Math.Sin(ang + side * Math.PI / 2) * off;
                        if (Fits(hx, hy, Math.Max(hw, hh) * 0.55)) { double st = rng.Next(); houses.Add(new House { X = hx, Y = hy, W = hw, H = hh, A = ang, Style = st < 0.35 ? "thatch" : st < 0.65 ? "wood" : "brick", Side = side }); }
                        if (rng.Next() < 0.45)
                        {
                            double off2 = off + hh / 2 + rng.Range(16, 24), bx = px + Math.Cos(ang + side * Math.PI / 2) * off2, by = py + Math.Sin(ang + side * Math.PI / 2) * off2, bw = rng.Range(14, 20), bh = rng.Range(8, 11);
                            if (Hyp(bx - z.X, by - z.Y) < rr && Fits(bx, by, Math.Max(bw, bh) * 0.55)) houses.Add(new House { X = bx, Y = by, W = bw, H = bh, A = ang + rng.Range(-0.1, 0.1), Kind = "barn" });
                        }
                    }
                }
            }
            for (int q = 0; q < 10; q++) { double a = rng.Range(0, Math.PI * 2), d = rng.Range(0.4, 0.9) * rr, hx = z.X + Math.Cos(a) * d, hy = z.Y + Math.Sin(a) * d, hw = rng.Range(11, 15), hh = rng.Range(7, 9); if (Fits(hx, hy, Math.Max(hw, hh) * 0.55)) houses.Add(new House { X = hx, Y = hy, W = hw, H = hh, A = rng.Range(0, Math.PI), Style = rng.Next() < 0.5 ? "thatch" : "wood" }); }
        }
        var dRoad = new float[n];
        for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++) { int i = cy * w + cx; double px = (cx + 0.5) * cell, py = (cy + 0.5) * cell, d = double.PositiveInfinity; foreach (var q in roads) d = Math.Min(d, DistToPolyline(px, py, q)); dRoad[i] = (float)d; if (d < cell * 0.75) terrain[i] = ROAD; else if (d < cell * 1.6 && terrain[i] == FOREST) terrain[i] = OPEN; }
        for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++) { int i = cy * w + cx; double px = (cx + 0.5) * cell, py = (cy + 0.5) * cell, d = river.Count > 0 ? DistToPolyline(px, py, river) : double.PositiveInfinity; if (d < 30) terrain[i] = dRoad[i] < 40 ? (py > height * 0.75 ? (byte)FORD : (byte)BRIDGE) : (byte)RIVER; else if (d < 60 && terrain[i] == FOREST) terrain[i] = OPEN; }
        var trees = new List<Tree>();
        for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++) { if (terrain[cy * w + cx] != FOREST) continue; for (int q = 0; q < 4; q++) { double tx = (cx + rng.Next()) * cell, ty = (cy + rng.Next()) * cell, tr = 3.5 + rng.Next() * 4.5; trees.Add(new Tree { X = tx, Y = ty, R = tr, Conifer = rng.Next() > 0.55 }); } }
        var barriers = new List<Barrier>(); bool OpenAt(double x, double y) => !(x < 0 || y < 0 || x >= width || y >= height) && terrain[(int)Math.Floor(y / cell) * w + (int)Math.Floor(x / cell)] == OPEN;
        int hedges = Round(110 * Math.Pow(S / 1500, 2));
        for (int q = 0; q < hedges; q++)
        {
            double x = rng.Range(100, width - 100), y = rng.Range(60, height - 60); if (!OpenAt(x, y)) continue;
            double ang = rng.Pick(new[] { 0, Math.PI / 2 }) + rng.Range(-0.12, 0.12), len = rng.Range(50, 180); string kind = rng.Next() < 0.8 ? "hedge" : "fence"; double x0 = x, y0 = y;
            for (double d = 0; d < len; d += 5) { double nx = x + Math.Cos(ang) * 5, ny = y + Math.Sin(ang) * 5; if (!OpenAt(nx, ny)) break; x = nx; y = ny; }
            if (Hyp(x - x0, y - y0) > 30) barriers.Add(new Barrier { X0 = x0, Y0 = y0, X1 = x, Y1 = y, Kind = kind });
        }
        var yards = new List<Yard>();
        bool YardFree(Pt a, Pt b)
        {
            for (double t = 0; t <= 1; t += 0.25)
            {
                double qx = a.X + (b.X - a.X) * t, qy = a.Y + (b.Y - a.Y) * t; if (roads.Any(q => DistToPolyline(qx, qy, q) < 6)) return false;
                if (houses.Any(o => Math.Abs((qx - o.X) * Math.Cos(o.A) + (qy - o.Y) * Math.Sin(o.A)) < o.W / 2 + 0.5 && Math.Abs(-(qx - o.X) * Math.Sin(o.A) + (qy - o.Y) * Math.Cos(o.A)) < o.H / 2 + 0.5)) return false;
            }
            return true;
        }
        foreach (var hs in houses)
        {
            hs.Hp = hs.MaxHp = hs.Kind == "church" ? 260 : hs.Kind == "barn" ? 80 : hs.Style == "brick" ? 140 : 100; double ca = Math.Cos(hs.A), sa = Math.Sin(hs.A);
            if (hs.Kind == "church")
            {
                double W2 = hs.W / 2 + 14, H2 = hs.H / 2 + 12; var c = new[] { (-W2, -H2), (W2, -H2), (W2, H2), (-W2, H2) }.Select(p => new Pt(hs.X + p.Item1 * ca - p.Item2 * sa, hs.Y + p.Item1 * sa + p.Item2 * ca)).ToArray();
                for (int i = 0; i < 4; i++) { Pt a = c[i], b = c[(i + 1) % 4]; if (i == 2) { barriers.Add(new Barrier { X0 = a.X, Y0 = a.Y, X1 = a.X + (b.X - a.X) * 0.4, Y1 = a.Y + (b.Y - a.Y) * 0.4, Kind = "wall" }); barriers.Add(new Barrier { X0 = a.X + (b.X - a.X) * 0.6, Y0 = a.Y + (b.Y - a.Y) * 0.6, X1 = b.X, Y1 = b.Y, Kind = "wall" }); } else barriers.Add(new Barrier { X0 = a.X, Y0 = a.Y, X1 = b.X, Y1 = b.Y, Kind = "wall" }); }
            }
            else if (hs.Kind == "house")
            {
                double sd = hs.Side == 0 ? 1 : hs.Side, front = hs.H / 2 + 3, back = hs.H / 2 + rng.Range(14, 22), half = hs.W / 2 + rng.Range(3, 6);
                Pt L(double lx, double ly) => new(hs.X + lx * ca - ly * sd * sa, hs.Y + lx * sa + ly * sd * ca);
                var c = new[] { L(-half, -front), L(half, -front), L(half, back), L(-half, back) };
                Pt g0 = new(c[0].X + (c[1].X - c[0].X) * 0.55, c[0].Y + (c[1].Y - c[0].Y) * 0.55), g1 = new(c[0].X + (c[1].X - c[0].X) * 0.75, c[0].Y + (c[1].Y - c[0].Y) * 0.75);
                foreach (var (a, b) in new[] { (c[1], c[2]), (c[2], c[3]), (c[3], c[0]), (c[0], g0), (g1, c[1]) }) if (YardFree(a, b)) barriers.Add(new Barrier { X0 = a.X, Y0 = a.Y, X1 = b.X, Y1 = b.Y, Kind = rng.Next() < 0.85 ? "fence" : "hedge" });
                var gc = L(0, (hs.H / 2 + back) / 2); yards.Add(new Yard { X = gc.X, Y = gc.Y, A = hs.A, W = half * 2 - 2, H = back - hs.H / 2 - 2, Kind = rng.Next() < 0.6 ? "garden" : "orchard" });
            }
        }
        foreach (var y in yards) if (y.Kind == "orchard")
        {
            double ca = Math.Cos(y.A), sa = Math.Sin(y.A);
            for (double lx = -y.W / 2 + 3; lx < y.W / 2 - 1; lx += 6) for (double ly = -y.H / 2 + 3; ly < y.H / 2 - 1; ly += 6) if (rng.Next() < 0.8) trees.Add(new Tree { X = y.X + lx * ca - ly * sa, Y = y.Y + lx * sa + ly * ca, R = 2 + rng.Next() * 1.2 });
        }
        return new GameMap { Opt = opts, Name = $"{opts.Match()} · {(S / 1000).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',')} km", Code = MapCode(seed, opts), W = w, H = h, Width = width, Height = height, Terrain = terrain, Elev = elev, Roads = roads, River = river, Houses = houses, Trees = trees, Barriers = barriers, Zones = zones, Yards = yards, Hq = hqs };
    }
}

/// <summary>Deckungspunkte für einzelne Soldaten</summary>
public class CoverPoint { public double X, Y, Q, QHe, Nx, Ny; public string Kind = ""; public int Occ, House = -1; }

public class CoverGrid
{
    public readonly List<CoverPoint> Points = new(); readonly List<int>[] grid; readonly int gw, gh; readonly GameMap m; const double CELL = 20;
    public CoverGrid(GameMap map) { m = map; gw = (int)Math.Ceiling(m.Width / CELL); gh = (int)Math.Ceiling(m.Height / CELL); grid = Enumerable.Range(0, gw * gh).Select(_ => new List<int>()).ToArray(); Build(); }
    public int Add(double x, double y, double q, double qHe, double nx, double ny, string kind, int house = -1)
    {
        if (x < 0 || y < 0 || x >= m.Width || y >= m.Height) return -1; int i = Points.Count; Points.Add(new CoverPoint { X = x, Y = y, Q = q, QHe = qHe, Nx = nx, Ny = ny, Kind = kind, House = house }); grid[(int)Math.Floor(y / CELL) * gw + (int)Math.Floor(x / CELL)].Add(i); return i;
    }
    public List<int> Near(double x, double y, double r)
    {
        var o = new List<int>(); int x0 = Math.Max(0, (int)Math.Floor((x - r) / CELL)), x1 = Math.Min(gw - 1, (int)Math.Floor((x + r) / CELL)), y0 = Math.Max(0, (int)Math.Floor((y - r) / CELL)), y1 = Math.Min(gh - 1, (int)Math.Floor((y + r) / CELL));
        for (int gy = y0; gy <= y1; gy++) for (int gx = x0; gx <= x1; gx++) foreach (int i in grid[gy * gw + gx]) { var p = Points[i]; if ((p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y) <= r * r) o.Add(i); }
        return o;
    }
    public double Protection(int i, double sx, double sy)
    {
        var p = Points[i]; if (p.Nx == 0 && p.Ny == 0) return p.Q; double dx = sx - p.X, dy = sy - p.Y, l = Or(Hyp(dx, dy), 1), dot = dx / l * p.Nx + dy / l * p.Ny;
        if (dot > 0.35) return p.Q; if (dot > -0.1) return p.Q + (1 - p.Q) * 0.5; return 0.9;
    }
    void Build()
    {
        foreach (var b in m.Barriers)
        {
            if (b.Kind == "wire") continue; double dx = b.X1 - b.X0, dy = b.Y1 - b.Y0, len = Hyp(dx, dy), ux = dx / len, uy = dy / len, nx = -uy, ny = ux; var (q, qHe) = b.Kind == "hedge" ? (0.55, 0.85) : b.Kind == "fence" ? (0.75, 0.95) : (0.3, 0.55);
            for (double d = 1.5; d < len; d += 3) { double x = b.X0 + ux * d, y = b.Y0 + uy * d; Add(x + nx * 1.3, y + ny * 1.3, q, qHe, -nx, -ny, b.Kind); Add(x - nx * 1.3, y - ny * 1.3, q, qHe, nx, ny, b.Kind); }
        }
        foreach (var t in m.Trees) { double a = (t.X * 13.7 + t.Y * 7.3) % 6.28; Add(t.X + Math.Cos(a) * 1.2, t.Y + Math.Sin(a) * 1.2, 0.6, 0.8, -Math.Cos(a), -Math.Sin(a), "tree"); }
        for (int hi = 0; hi < m.Houses.Count; hi++)
        {
            var h = m.Houses[hi]; double ca = Math.Cos(h.A), sa = Math.Sin(h.A); Pt W(double lx, double ly) => new(h.X + lx * ca - ly * sa, h.Y + lx * sa + ly * ca); double hw = h.W / 2, hh = h.H / 2;
            foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) { var p = W(sx * (hw + 1.5), sy * (hh + 1.5)); double ax = h.X - p.X, ay = h.Y - p.Y, l = Hyp(ax, ay); Add(p.X, p.Y, 0.4, 0.6, ax / l, ay / l, "corner"); }
            bool solid = h.Kind == "church" || h.Style is "brick" or "beton" or "lehm" or "weiss"; double q = h.Kind == "barn" ? 0.45 : solid ? 0.25 : 0.32, qHe = h.Kind == "barn" ? 0.7 : solid ? 0.45 : 0.55; int n = Math.Max(1, (int)Math.Floor((h.W - 1.5) / 3.2)); double step = h.W / (n + 1);
            void At(double lx, double ly) { var p = W(lx, ly); Add(p.X, p.Y, q, qHe, 0, 0, "house", hi); }
            for (int k = 1; k <= n; k++) { if (h.Kind == "barn" && k % 2 == 0) continue; foreach (int sy in new[] { -1, 1 }) foreach (double d in new[] { -0.55, 0.55 }) At(-hw + k * step + d, sy * (hh - 1)); }
            if (h.Kind != "barn") foreach (int sx in new[] { -1, 1 }) foreach (double d in new[] { -0.55, 0.55 }) At(sx * (hw - 1), d);
        }
    }
}

/// <summary>Wegsuche: A* auf dem Raster, geglättet, für Fahrzeuge um Häuser herum</summary>
public static class Path
{
    static readonly (int dx, int dy, double l)[] Dirs = { (1, 0, 1), (-1, 0, 1), (0, 1, 1), (0, -1, 1), (1, 1, 1.4142135623730951), (1, -1, 1.4142135623730951), (-1, 1, 1.4142135623730951), (-1, -1, 1.4142135623730951) };
    static (int, int)? Nearest(GameMap m, double[] f, int cx, int cy)
    {
        if (f[m.Terrain[cy * m.W + cx]] > 0) return (cx, cy);
        for (int r = 1; r < 12; r++) for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) { if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue; int x = cx + dx, y = cy + dy; if (x < 0 || y < 0 || x >= m.W || y >= m.H) continue; if (f[m.Terrain[y * m.W + x]] > 0) return (x, y); }
        return null;
    }
    static void Push(List<(int i, double p)> h, int item, double p) { h.Add((item, p)); int i = h.Count - 1; while (i > 0) { int q = (i - 1) >> 1; if (h[q].p <= h[i].p) break; (h[i], h[q]) = (h[q], h[i]); i = q; } }
    static int Pop(List<(int i, double p)> h) { int top = h[0].i; var last = h[^1]; h.RemoveAt(h.Count - 1); if (h.Count > 0) { h[0] = last; int i = 0; for (; ; ) { int l = 2 * i + 1, r = l + 1, m = i; if (l < h.Count && h[l].p < h[m].p) m = l; if (r < h.Count && h[r].p < h[m].p) m = r; if (m == i) break; (h[i], h[m]) = (h[m], h[i]); i = m; } } return top; }

    public static List<Pt> Find(GameMap m, int mob, Pt from, Pt to)
    {
        var f = GameMap.Speed[mob]; int Cl(double v, int max) => Math.Min(max - 1, Math.Max(0, (int)Math.Floor(v))); int tcx = Cl(to.X / m.Cell, m.W), tcy = Cl(to.Y / m.Cell, m.H);
        var s = Nearest(m, f, Cl(from.X / m.Cell, m.W), Cl(from.Y / m.Cell, m.H)); var g = Nearest(m, f, tcx, tcy); if (s == null || g == null) return new();
        int W = m.W, start = s.Value.Item2 * W + s.Value.Item1, goal = g.Value.Item2 * W + g.Value.Item1, N = m.W * m.H; var cost = new float[N]; Array.Fill(cost, float.PositiveInfinity); var came = new int[N]; Array.Fill(came, -1); var closed = new bool[N]; var heap = new List<(int, double)>();
        cost[start] = 0; Push(heap, start, 0); int hx = g.Value.Item1, hy = g.Value.Item2;
        while (heap.Count > 0)
        {
            int cur = Pop(heap); if (cur == goal) break; if (closed[cur]) continue; closed[cur] = true; int cx = cur % W, cy = (cur - cx) / W;
            foreach (var (dx, dy, len) in Dirs)
            {
                int nx = cx + dx, ny = cy + dy; if (nx < 0 || ny < 0 || nx >= m.W || ny >= m.H) continue; int ni = ny * W + nx; double fac = f[m.Terrain[ni]]; if (fac <= 0) continue;
                if (dx != 0 && dy != 0 && (f[m.Terrain[cy * W + nx]] <= 0 || f[m.Terrain[ny * W + cx]] <= 0)) continue;
                double nc = cost[cur] + len / fac; if (nc < cost[ni]) { cost[ni] = (float)nc; came[ni] = cur; int ddx = Math.Abs(nx - hx), ddy = Math.Abs(ny - hy); Push(heap, ni, nc + (Math.Max(ddx, ddy) + (1.4142135623730951 - 1) * Math.Min(ddx, ddy))); }
            }
        }
        if (came[goal] == -1 && goal != start) return new();
        var cells = new List<int>(); for (int c = goal; c != -1; c = came[c]) { cells.Add(c); if (c == start) break; } cells.Reverse();
        var pts = cells.Select(c => new Pt((c % W + 0.5) * m.Cell, (c / W + 0.5) * m.Cell)).ToList();
        if (pts.Count > 0 && f[m.Terrain[goal]] > 0 && tcx == hx && tcy == hy) pts[^1] = new Pt(to.X, to.Y);
        if (pts.Count > 1 && f[m.Terrain[start]] > 0) pts[0] = new Pt(from.X, from.Y);
        var sm = Smooth(m, f, pts); return mob <= 1 ? sm : AroundHouses(m, f, sm, mob == 4 ? 3 : 4.5);
    }

    static List<Pt> AroundHouses(GameMap m, double[] f, List<Pt> pts, double clear)
    {
        if (m.Houses.Count == 0) return pts;
        int Hits(Pt a, Pt b) { double d = Hyp(b.X - a.X, b.Y - a.Y); var near = Collide.HousesNear(m, (a.X + b.X) / 2, (a.Y + b.Y) / 2, d / 2 + clear + 2); if (near.Count == 0) return -1; int n = Math.Max(1, (int)Math.Ceiling(d / 1.5)); for (int i = 0; i <= n; i++) { double x = a.X + (b.X - a.X) * i / n, y = a.Y + (b.Y - a.Y) * i / n; foreach (int k in near) if (Collide.HouseGap(m.Houses[k], x, y, clear).g < 0) return k; } return -1; }
        bool Pass(Pt p) { if (f[m.TerrainAt(p.X, p.Y)] <= 0) return false; foreach (int k in Collide.HousesNear(m, p.X, p.Y, clear + 2)) if (Collide.HouseGap(m.Houses[k], p.X, p.Y, clear).g < 0) return false; return true; }
        var o = pts.ToList(); var used = new Dictionary<int, int>();
        for (int guard = 0, i = 0; i < o.Count - 1 && guard < 40; guard++)
        {
            int k = Hits(o[i], o[i + 1]); if (k < 0 || used.GetValueOrDefault(k) >= 2) { i++; continue; } used[k] = used.GetValueOrDefault(k) + 1;
            var h = m.Houses[k]; Pt a = o[i], b = o[i + 1]; double dx = b.X - a.X, dy = b.Y - a.Y, L = Or(Hyp(dx, dy), 1), nx = -dy / L, ny = dx / L; int side0 = (h.X - a.X) * nx + (h.Y - a.Y) * ny > 0 ? -1 : 1; double R = Hyp(h.W, h.H) / 2 + clear + 3; bool done = false;
            foreach (int side in new[] { side0, -side0 }) { var p1 = new Pt(h.X + nx * side * R, h.Y + ny * side * R); if (Pass(p1)) { o.Insert(i + 1, p1); done = true; break; } }
            if (!done) i++;
        }
        return o;
    }

    static List<Pt> Smooth(GameMap m, double[] f, List<Pt> pts)
    {
        if (pts.Count <= 2) return pts;
        double Slowest(Pt a, Pt b) { double d = Hyp(b.X - a.X, b.Y - a.Y); int n = Math.Max(1, (int)Math.Ceiling(d / (m.Cell / 3))); double mn = double.PositiveInfinity; for (int i = 0; i <= n; i++) mn = Math.Min(mn, f[m.TerrainAt(a.X + (b.X - a.X) * i / n, a.Y + (b.Y - a.Y) * i / n)]); return mn; }
        var o = new List<Pt> { pts[0] }; int anchor = 0;
        while (anchor < pts.Count - 1) { double worst = double.PositiveInfinity; int next = anchor + 1; for (int j = anchor + 1; j < pts.Count; j++) { worst = Math.Min(worst, Slowest(pts[j - 1], pts[j])); if (j - anchor > 24) break; double s = Slowest(pts[anchor], pts[j]); if (s > 0 && s >= worst) next = j; } o.Add(pts[next]); anchor = next; }
        return o;
    }
}
