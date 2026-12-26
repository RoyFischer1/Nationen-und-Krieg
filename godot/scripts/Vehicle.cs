using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

/// <summary>Bauplan eines Fahrzeugs: Netze mit Platz im Aufbau; wird je Typ einmal gebaut und danach nur noch aufgestellt.</summary>
public partial class VehiclePlan
{
    public class Part { public int Parent; /* 0 fest, 1 Aufbau, 2 Turm, 3 Kanone, 4 Rad */ public Mesh Mesh = null!; public Vector3 Pos; public float R; public int Side; public bool Steer; }
    public readonly List<Part> Parts = new(); public Vector3 TurretPos, GunPos, Hatch; public bool HasTurret, Tracked, OpenTop; public float GunHeight, MuzzleX, HalfTrack, Half = 2.9f, Wide = 1.4f, Rear = -3; public readonly List<Vector2> Loop = new(); public float LoopLen; public int Links; public Mesh? Link; public readonly List<Vector3> Seats = new();
    static readonly Dictionary<string, VehiclePlan> plans = new(); public static VehiclePlan Of(string id) => plans.TryGetValue(id, out var p) ? p : plans[id] = new VehiclePlan(id);

    readonly Color Grey; readonly bool german; readonly string id;
    static readonly Color Dark = new(0.012f, 0.012f, 0.013f), Steel = new(0.10f, 0.095f, 0.09f, 0.5f),
        Rubber = new(0.028f, 0.027f, 0.026f), Rust = new(0.16f, 0.085f, 0.05f), Wood = new(0.24f, 0.15f, 0.075f), White = new(0.62f, 0.61f, 0.57f), Lamp = new(0.05f, 0.055f, 0.06f), Glass = new(0.03f, 0.04f, 0.045f, 0.5f), Canvas = new(0.16f, 0.15f, 0.105f);

    Color Col(string? s) => s switch { "glass" => Glass, "canvas" => german ? Canvas : new Color(0.20f, 0.17f, 0.10f), "dark" => Dark, "metal" => Steel, "rust" => Rust, "rubber" => Rubber, "wood" => Wood, "lamp" => Lamp, _ => Grey };
    static double D(JsonElement e, string k, double def = 0) => e.TryGetProperty(k, out var q) && q.ValueKind == JsonValueKind.Number ? q.GetDouble() : def;
    static double[] A(JsonElement e) => e.EnumerateArray().Select(q => q.GetDouble()).ToArray();
    static Vector2[] Poly(JsonElement e) => e.EnumerateArray().Select(q => new Vector2((float)q[0].GetDouble(), (float)q[1].GetDouble())).ToArray();
    void Inst(int parent, MeshKit k, Material m) => Parts.Add(new Part { Parent = parent, Mesh = k.Build(m) });

    static JsonElement root; public static JsonElement Geo(string id) { if (root.ValueKind == JsonValueKind.Undefined) root = JsonDocument.Parse(FileAccess.GetFileAsString("res://data/vehiclegeo.json")).RootElement; return root.GetProperty(id.Replace("_offen", "")); }
    VehiclePlan(string id)
    {
        this.id = id; german = id.StartsWith("de_"); Grey = german ? new(0.070f, 0.077f, 0.083f) : new(0.125f, 0.120f, 0.062f); var g = Geo(id == "pl_tks20" ? "pl_tks" : id);
        var mat = Ground.Mat(1.15f, 0.6f); var matT = Ground.Mat(0.01f, 0.5f); matT.SetShaderParameter("low", 0f); var matK = Ground.Mat(6f, 0.42f);
        if (g.TryGetProperty("type", out var ty) && ty.GetString() == "wheeled") Wheeled(g, mat, matK); else { Tracked = true; Hull(g, mat); Running(g.GetProperty("run"), D(g.GetProperty("quellen"), "teilung", 0.1), matK); }
        if (g.TryGetProperty("turret", out var tu)) { HasTurret = true; BuildTurret(tu, matT); } else if (g.TryGetProperty("bowGun", out var bg)) BowGun(g, bg, matT);
    }

    void BowGun(JsonElement g, JsonElement bg, Material mat)
    {
        var fr = g.GetProperty("front"); double len = id == "pl_tks20" ? 1.15 : D(bg, "len"), r = id == "pl_tks20" ? 0.026 : 0.02; GunPos = P(D(fr, "x") - 0.03, D(bg, "y"), (D(fr, "h0") + D(fr, "h1")) / 2); GunHeight = GunPos.Y; MuzzleX = (float)(D(fr, "x") + len); var k = new MeshKit();
        k.Ball(Vector3.Zero, new Vector3(0.13f, 0.13f, 0.13f), 16, Grey); k.Rod(P(0, 0, 0), P(len * 0.6, 0, 0), r * 1.7, Dark, 12); k.Rod(P(len * 0.5, 0, 0), P(len, 0, 0), r, Steel, 10); Inst(3, k, mat);
    }

    void Wheeled(JsonElement g, Material mat, Material matK)
    {
        if (id.Contains("_lkw")) { Truck(g, mat, matK, id.EndsWith("_offen")); return; }
        var k = new MeshKit(); float x0 = 99, x1 = -99, wide = 0; bool open = id.EndsWith("_offen"); if (open) foreach (int s in new[] { -1, 1 }) k.Box(-2.75, -0.1, s * 0.82 - 0.2, s * 0.82 + 0.2, 1.34, 1.40, new Color(0.19f, 0.125f, 0.07f), 0.01);
        foreach (var b in g.GetProperty("blocks").EnumerateArray())
        {
            if (open && b.GetProperty("name").GetString() is "Plane") continue; if (open && b.GetProperty("name").GetString() is "Pritsche") { var q = Poly(b.GetProperty("prof")); double h = D(b, "hw"), a0 = q.Min(p => p.X), a1 = q.Max(p => p.X), b0 = q.Min(p => p.Y), b1 = q.Max(p => p.Y); Color wq = new(0.20f, 0.135f, 0.075f); k.Box(a0, a1, -h, h, b0, b0 + 0.07, wq.Darkened(0.25f), 0.01); foreach (int s in new[] { -1, 1 }) k.Box(a0, a1, s * (h - 0.025) - 0.025, s * (h - 0.025) + 0.025, b0, b1, wq, 0.01); k.Box(a0, a0 + 0.05, -h, h, b0, b1, wq, 0.01); k.Box(a1 - 0.05, a1, -h, h, b0, b1 + 0.2, wq, 0.01); x0 = Math.Min(x0, (float)a0); wide = Math.Max(wide, (float)h); continue; }
            var pr = Poly(b.GetProperty("prof")); double hw = D(b, "hw"), ya = -hw, yb = hw; if (b.TryGetProperty("y", out var yy)) { ya = yy[0].GetDouble(); yb = yy[1].GetDouble(); } float h0 = pr.Min(p => p.Y), h1 = pr.Max(p => p.Y); Func<float, double>? f = null; if (b.TryGetProperty("top", out var tp)) { double q = tp.GetDouble() / hw; f = h => 1 + (q - 1) * (h - h0) / (h1 - h0); } if (b.TryGetProperty("taper", out var ta)) { double t0 = ta[0].GetDouble(), t1 = ta[1].GetDouble(); f = h => t0 + (t1 - t0) * (h - h0) / (h1 - h0); }
            var c = Col(b.TryGetProperty("c", out var cc) ? cc.GetString() : null); k.Extrude(pr, ya, yb, c, 0.02, f); x0 = Math.Min(x0, pr.Min(p => p.X)); x1 = Math.Max(x1, pr.Max(p => p.X)); wide = Math.Max(wide, (float)Math.Max(Math.Abs(ya), Math.Abs(yb))); var name = b.TryGetProperty("name", out var nm) ? nm.GetString() : "";
            if (name == "Pritsche") { for (double x = pr.Min(p => p.X) + 0.1; x < pr.Max(p => p.X); x += 0.7) foreach (int s in new[] { -1, 1 }) k.Box(x, x + 0.06, s * hw - 0.02, s * hw + 0.02, h0 + 0.02, h1, Col("metal"), 0.004); foreach (int s in new[] { -1, 1 }) for (int i = 1; i < 3; i++) k.Box(pr.Min(p => p.X), pr.Max(p => p.X), s * hw - 0.006, s * hw + 0.006, h0 + (h1 - h0) * i / 3 - 0.006, h0 + (h1 - h0) * i / 3 + 0.006, Dark, 0.002); }
            if (name == "Plane") for (double x = pr.Min(p => p.X) + 0.3; x < pr.Max(p => p.X); x += 0.62) { foreach (int s in new[] { -1, 1 }) k.Rod(P(x, s * (hw + 0.005), h0), P(x, s * (hw + 0.005), h1 - 0.2), 0.02, c.Darkened(0.12f), 5); k.Rod(P(x, -hw + 0.12, h1 + 0.002), P(x, hw - 0.12, h1 + 0.002), 0.018, c.Darkened(0.12f), 5); }
            if (name == "Wanne oben" && german) foreach (int s in new[] { -1, 1 }) { float hm = (h0 + h1) / 2; double y = hw * f!(hm); var o = new Vector3(0, (float)(hw * (1 - f(h1))), s * (h1 - h0)).Normalized(); k.Cross(P(-0.9, s * y, hm), Vector3.Right, new Vector3(0, h1 - h0, (float)(-s * hw * (1 - f(h1)))), o, 0.14f, White); }
        }
        if (g.TryGetProperty("parts", out var ps)) Extras(k, ps, 0.8); Inst(1, k, mat); var w = g.GetProperty("wheels"); double r = D(w, "r"), wd = D(w, "w"), ga = D(w, "gauge"); Half = Math.Max(x1, -x0); Wide = wide; Rear = x0; HalfTrack = (float)ga / 2;
        Mesh Wheel(double wid) { var q = new MeshKit(); double h = wid / 2, ri = r * 0.62; q.Lathe(Vector3.Zero, new Vector3(0, 0, 1), new[] { (ri, -h * 0.8), (r * 0.93, -h), (r, -h * 0.6), (r, h * 0.6), (r * 0.93, h), (ri, h * 0.8) }, 28, Rubber); q.Lathe(Vector3.Zero, new Vector3(0, 0, 1), new[] { (0.0, -h * 0.5), (r * 0.25, -h * 0.55), (r * 0.4, -h * 0.2), (ri * 0.95, -h * 0.5), (ri, -h * 0.85), (ri, h * 0.85), (ri * 0.95, h * 0.5), (r * 0.4, h * 0.2), (r * 0.25, h * 0.55), (0.0, h * 0.5) }, 28, Grey); for (int i = 0; i < 6; i++) { float a = Mathf.Tau * i / 6; foreach (int z in new[] { -1, 1 }) q.Lathe(P(Math.Cos(a) * r * 0.32, z * h * 0.35, Math.Sin(a) * r * 0.32), new Vector3(0, 0, z), new[] { (0.018, 0.0), (0.018, 0.02), (0.0, 0.022) }, 6, Steel); } return q.Build(matK); }
        var one = Wheel(wd); var two = Wheel(wd * 2.1);
        if (w.TryGetProperty("list", out var li)) foreach (var e in li.EnumerateArray()) Parts.Add(new Part { Parent = 4, Mesh = one, Pos = P(e[0].GetDouble(), e[1].GetDouble(), r), R = (float)r });
        else { int i = 0; foreach (double x in A(w.GetProperty("axles"))) { bool dual = w.GetProperty("dual")[i].GetBoolean(); foreach (int s in new[] { -1, 1 }) Parts.Add(new Part { Parent = 4, Mesh = dual ? two : one, Pos = P(x, s * (ga / 2 - (dual ? wd * 0.3 : 0)), r), R = (float)r, Side = s, Steer = i == 0 }); i++; } }
    }

    void Rivets(MeshKit k, Vector3 a, Vector3 b, int n, Vector3 o)
    {
        for (int i = 0; i < n; i++) k.Lathe(a.Lerp(b, n == 1 ? 0.5f : i / (n - 1f)), o, new[] { (0.013, 0.0), (0.011, 0.007), (0.0, 0.010) }, 6, Grey);
    }

    void Hull(JsonElement g, Material mat)
    {
        var k = new MeshKit();
        var lo = g.GetProperty("lower"); double hw = D(lo, "hw");
        k.Extrude(Poly(lo.GetProperty("prof")), -hw, hw, Grey);
        { var lp = Poly(lo.GetProperty("prof")); Half = Math.Max(lp.Max(p => p.X), -lp.Min(p => p.X)); Rear = lp.Min(p => p.X); Wide = (float)(D(g.GetProperty("run"), "tc") / 2 + D(g.GetProperty("run"), "w") / 2); }
        foreach (var b in g.GetProperty("upper").EnumerateArray()) k.Extrude(Poly(b.GetProperty("prof")), -D(b, "hw"), D(b, "hw"), Grey, 0.016);
        // Kotflügel mit abfallendem Vorderteil, Sicke und Stützen
        var fe = g.GetProperty("fender"); double fh = D(fe, "h"), x0 = D(fe, "x0"), x1 = D(fe, "x1"), outer = D(g.GetProperty("run"), "tc") / 2 + D(g.GetProperty("run"), "w") / 2 + 0.03;
        // das Blech muss über Triebrad und oberem Kettenlauf liegen
        var ru = g.GetProperty("run"); double[] sq = A(ru.GetProperty("sprocket")); fh = Math.Max(fh, Math.Max(sq[1] + sq[2], D(ru, "rollerH") + D(ru, "rollerR")) + 0.085); x1 = Math.Max(x1, sq[0] + 0.1);
        double dl = id.StartsWith("pl_tks") ? 0.16 : 0.45, dd = id.StartsWith("pl_tks") ? 0.09 : 0.2; if (fe.TryGetProperty("drop", out var dr)) { dl = dr[0].GetDouble(); dd = dr[1].GetDouble(); }
        foreach (int s in new[] { -1, 1 })
        {
            double ya = Math.Min(s * hw, s * outer), yb = Math.Max(s * hw, s * outer);
            k.Extrude(new Vector2[] { new((float)x0, (float)fh - 0.012f), new((float)x1, (float)fh - 0.012f), new((float)(x1 + dl), (float)(fh - dd) - 0.012f), new((float)(x1 + dl), (float)(fh - dd)), new((float)x1, (float)fh), new((float)x0, (float)fh) }, ya, yb, Grey, 0.003);
            k.Box(x0, x1, s * outer - 0.012, s * outer + 0.012, fh - 0.035, fh + 0.004, Grey, 0.004);
            k.Extrude(new Vector2[] { new((float)x0, (float)fh), new((float)x0 - 0.22f, (float)fh - 0.18f), new((float)x0 - 0.22f, (float)fh - 0.195f), new((float)x0, (float)fh - 0.014f) }, ya, yb, Grey, 0.003);
            for (double x = x0 + 0.5; x < x1; x += 0.85) k.Extrude(new Vector2[] { new((float)x, (float)fh), new((float)x + 0.02f, (float)fh), new((float)x + 0.02f, (float)fh + 0.012f), new((float)x, (float)fh + 0.012f) }, ya, yb, Grey, 0.002);
        }
        // Nieten und Plattenstösse am Aufbau
        var up = g.GetProperty("upper")[0]; double uh = D(up, "hw"); var pr = Poly(up.GetProperty("prof"));
        float ux0 = pr.Min(p => p.X), ux1 = pr.Max(p => p.X), ut = pr.Max(p => p.Y), ub = pr.Min(p => p.Y);
        foreach (int s in new[] { -1, 1 })
        {
            Rivets(k, P(ux0 + 0.06, s * uh, ut - 0.05), P(FrontX(pr, ut - 0.05f) - 0.06, s * uh, ut - 0.05), 22, new Vector3(0, 0, s));
            Rivets(k, P(ux0 + 0.06, s * uh, ub + 0.07), P(ux1 - 0.06, s * uh, ub + 0.07), 22, new Vector3(0, 0, s));
            // Kreuz auf der Seitenplatte
            if (german) k.Cross(P(id == "de_pz4" ? -0.35 : ux0 + (ux1 - ux0) * 0.3, s * uh, (ut + ub) / 2 + 0.02), Vector3.Right, Vector3.Up, new Vector3(0, 0, s), Math.Min(0.2f, (ut - ub) * 0.36f), White);
            // Schäkel und Abschlepphaken
            var nose = Poly(lo.GetProperty("prof")).MaxBy(p => p.X); k.Lathe(P(nose.X + 0.02, s * hw * 0.77, nose.Y), new Vector3(0, 0, 1), new[] { (0.075, -0.018), (0.075, 0.018), (0.04, 0.018), (0.04, -0.018), (0.075, -0.018) }, 14, Steel);
        }
        Rivets(k, P(FrontX(pr, ut - 0.05f), -uh + 0.08, ut - 0.05), P(FrontX(pr, ut - 0.05f), uh - 0.08, ut - 0.05), 20, Vector3.Right);
        Extras(k, g.GetProperty("parts"), fh);
        // Fahrersehklappe, Antenne in der Holzschiene, Hauben der Tankette, Bug-MG
        if (g.TryGetProperty("driver", out var drv) && id != "de_pz4") { var f = g.GetProperty("front"); double y = drv.GetDouble() * uh * 0.45, ha = D(f, "h0"), hb = D(f, "h1"), hm = (ha + hb) / 2; double xm = FrontX(pr, (float)hm); k.Box(xm - 0.02, xm + 0.05, y - 0.2, y + 0.2, hm - 0.07, hm + 0.08, Grey, 0.01); k.Box(xm + 0.045, xm + 0.056, y - 0.15, y + 0.15, hm, hm + 0.02, Dark, 0.002); }
        if (g.TryGetProperty("hullMG", out var hm2)) { double hm = 1.28, xm = FrontX(pr, (float)hm); k.Ball(P(xm, hm2.GetDouble(), hm), Vector3.One * 0.12f, 14, Grey); k.Rod(P(xm, hm2.GetDouble(), hm), P(xm + 0.42, hm2.GetDouble(), hm), 0.024, Dark, 10); }
        if (g.TryGetProperty("hoods", out var hoods)) foreach (var h in hoods.EnumerateArray()) { double hx = h[0].GetDouble(), hy = h[1].GetDouble(), hr = h[2].GetDouble(), hh = h[3].GetDouble(); k.Lathe(P(hx, hy, ut - 0.02), Vector3.Up, new[] { (hr, 0.0), (hr * 0.94, hh), (hr * 0.8, hh + 0.03), (0.0, hh + 0.04) }, 24, Grey); k.Box(hx + hr * 0.9, hx + hr + 0.01, hy - 0.1, hy + 0.1, ut + hh * 0.45, ut + hh * 0.62, Dark, 0.003); Hatch = P(hx - 0.02, -0.3, ut + hh); }
        // Bug-MG und Ersatzkettenglieder fehlen bei der Ausf. B; Antenne in der Holzschiene rechts
        if (german) { k.Rod(P(0.6, uh + 0.05, ut - 0.02), P(-1.3, uh + 0.05, ut + 0.0), 0.011, Dark, 6); k.Box(Math.Max(-1.2, ux0), 0.5, uh + 0.0, uh + 0.05, ut - 0.09, ut - 0.04, Wood, 0.004); }
        // Ersatzkettenglieder, Schlepptau, Schweissnähte
        if (id != "pl_tks" && id != "pl_tks20") for (int i = 0; i < 5; i++) k.Box(ux0 + (ux1 - ux0) * 0.55 + i * 0.13, ux0 + (ux1 - ux0) * 0.55 + 0.1 + i * 0.13, -uh - 0.045, -uh, ub + 0.12, ub + 0.36, Steel, 0.006);
        Inst(1, k, mat);
    }

    static float FrontX(Vector2[] p, float h) { float x = -99; for (int i = 0; i < p.Length; i++) { Vector2 a = p[i], b = p[(i + 1) % p.Length]; if ((a.Y - h) * (b.Y - h) > 0 || a.Y == b.Y) continue; x = Math.Max(x, a.X + (b.X - a.X) * (h - a.Y) / (b.Y - a.Y)); } return x; }
    void Extras(MeshKit k, JsonElement ps, double fh)
    {
        foreach (var p in ps.EnumerateArray())
        {
            var t = p.GetProperty("t").GetString(); var col = Col(p.TryGetProperty("c", out var cc) ? cc.GetString() : null);
            switch (t)
            {
                case "box":
                    double[] X = A(p.GetProperty("x")), Y = A(p.GetProperty("y")), H = A(p.GetProperty("h"));
                    if (col == Lamp) { var m = P(X[0], (Y[0] + Y[1]) / 2, (H[0] + H[1]) / 2 + 0.05); k.Rod(P(X[0] + 0.05, (Y[0] + Y[1]) / 2, fh - 0.05), m, 0.015, Grey); k.Lathe(m, Vector3.Right, new[] { (0.0, -0.1), (0.05, -0.08), (0.085, 0.0), (0.09, 0.03), (0.09, 0.045), (0.0, 0.045) }, 16, Lamp); k.Lathe(m + Vector3.Right * 0.046f, Vector3.Right, new[] { (0.075, 0.0), (0.04, 0.012), (0.0, 0.016) }, 16, new Color(0.35f, 0.36f, 0.34f, 0.5f)); }
                    else if (H[1] - H[0] < 0.1 && X[1] - X[0] > 0.8) { double y = (Y[0] + Y[1]) / 2; k.Rod(P(X[0], y, H[0] + 0.04), P(X[1] - 0.25, y, H[0] + 0.04), 0.018, Wood); k.Box(X[1] - 0.27, X[1], y - 0.09, y + 0.09, H[0] + 0.03, H[0] + 0.05, Steel, 0.003); }
                    else k.Box(X[0], X[1], Y[0], Y[1], H[0], H[1], col);
                    break;
                case "prof": double[] py = A(p.GetProperty("y")); k.Extrude(Poly(p.GetProperty("prof")), py[0], py[1], col, 0.01); break;
                case "cyly": double[] yy = A(p.GetProperty("y")); double r = D(p, "r"), L = yy[1] - yy[0]; k.Lathe(P(D(p, "x"), yy[0], D(p, "h")), new Vector3(0, 0, 1), new[] { (0.0, 0.0), (r * 0.85, 0.0), (r, 0.03), (r, L - 0.03), (r * 0.85, L), (0.0, L) }, 24, col); break;
                case "hatch":
                    double[] hx = A(p.GetProperty("x")), hy = A(p.GetProperty("y")); double hh = D(p, "h");
                    k.Box(hx[0], hx[1], hy[0], hy[1], hh, hh + 0.022, Grey, 0.008); k.Rod(P(hx[0] - 0.01, hy[0] + 0.08, hh + 0.02), P(hx[0] - 0.01, hy[1] - 0.08, hh + 0.02), 0.016, Grey, 8);
                    k.Rod(P(hx[1] - 0.12, (hy[0] + hy[1]) / 2 - 0.06, hh + 0.045), P(hx[1] - 0.12, (hy[0] + hy[1]) / 2 + 0.06, hh + 0.045), 0.009, Steel, 6); break;
                case "grill":
                    double[] gx = A(p.GetProperty("x")), gy = A(p.GetProperty("y")); double gh = D(p, "h"); if (D(p, "n", 6) < 2) break; int gn = (int)D(p, "n", 6);
                    foreach (var (a, b2) in new[] { (gy[0], -0.06), (0.06, gy[1]) }) { k.Box(gx[0], gx[1], a, b2, gh - 0.01, gh + 0.025, Grey, 0.008); k.Box(gx[0] + 0.05, gx[1] - 0.05, a + 0.06, b2 - 0.06, gh, gh + 0.027, Dark, 0.002);
                        for (int i = 0; i < gn; i++) { double q = gx[0] + 0.08 + (gx[1] - gx[0] - 0.16) * i / Math.Max(1, gn - 1); k.Box(q - 0.03, q + 0.03, a + 0.05, b2 - 0.05, gh + 0.026, gh + 0.036, Grey, 0.003); } }
                    break;
            }
        }
    }

    void BuildTurret(JsonElement t, Material mat)
    {
        double h = D(t, "h"), top = D(t, "top", 0.9); var plan = Poly(t.GetProperty("plan"));
        TurretPos = P(D(t, "x"), D(t, "y"), D(t, "z")); bool open = t.TryGetProperty("open", out _); double ring = plan.Max(p => Math.Abs(p.Y)) * 0.93; double front = plan.Max(p => p.X);
        var k = new MeshKit();
        k.Lathe(P(0, 0, -0.01), Vector3.Up, new[] { (0.0, 0.0), (ring, 0.0), (ring, 0.03), (0.0, 0.03) }, 40, Dark);
        k.Loft(plan, 0.03, h, top, Grey);
        // Seitenplatten: Luke, Sehklappe und Kreuz liegen genau in der geneigten Ebene
        for (int i = 0; i < plan.Length; i++)
        {
            Vector2 a = plan[i], b = plan[(i + 1) % plan.Length]; if (a.DistanceTo(b) < 0.55f || Math.Abs(a.Y + b.Y) < 0.7f || open) continue;
            if (a.X < b.X) (a, b) = (b, a); // a vorn
            Vector3 L(double s, double q) { double f = 1 + (top - 1) * q; var m = a.Lerp(b, (float)s); return P(m.X * f, m.Y * f, 0.03 + (h - 0.03) * q); }
            var o = (L(1, 0) - L(0, 0)).Cross(L(0, 1) - L(0, 0)).Normalized(); if (o.Z * (a.Y + b.Y) < 0) o = -o;
            void Plate(double s0, double s1, double q0, double q1, float th, Color c)
            {
                Vector3[] e = { L(s0, q0), L(s1, q0), L(s1, q1), L(s0, q1) }; var f = e.Select(z => z + o * th).ToArray(); k.Quad(f[0], f[1], f[2], f[3], o, c); var mid = (e[0] + e[2]) / 2;
                for (int j = 0; j < 4; j++) { int n = (j + 1) % 4; k.Quad(e[j], e[n], f[n], f[j], (e[j] + e[n]) / 2 - mid, c); }
            }
            Rivets(k, L(0.03, 0.93), L(0.97, 0.93), 14, o); Rivets(k, L(0.03, 0.07), L(0.97, 0.07), 14, o); if (id != "de_pz4") { if (id == "de_pz2" || id == "de_pz38t") Plate(0.4, 0.6, 0.5, 0.68, 0.03f, Grey); continue; }
            Plate(0.10, 0.47, 0.16, 0.86, 0.022f, Grey); Plate(0.185, 0.385, 0.55, 0.72, 0.04f, Grey); Plate(0.20, 0.37, 0.625, 0.65, 0.043f, Dark);
            k.Rod(L(0.10, 0.25) + o * 0.02f, L(0.10, 0.4) + o * 0.02f, 0.016, Grey, 8); k.Rod(L(0.10, 0.62) + o * 0.02f, L(0.10, 0.77) + o * 0.02f, 0.016, Grey, 8);
            k.Cross(L(0.72, 0.5), L(1, 0.5) - L(0, 0.5), L(0.7, 1) - L(0.7, 0), o, 0.17f, White);
        }
        double rear = plan.Min(p => p.X); Hatch = P(rear * 0.35, 0, h);
        if (open)
        {
            // oben offen: dunkler Innenraum, geteiltes Drahtgitter
            OpenTop = true; k.Loft(plan.Select(p => p * (float)(top * 0.93)).ToArray(), h - 0.02, h + 0.004, 1, Dark, 0.002); double sc = D(t, "screen"); Hatch = P(-0.25, 0.1, h);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i <= 5; i++) { double x = -0.42 + i * 0.17; k.Rod(P(x, s * 0.55 * (1 - Math.Abs(x) * 0.5), h), P(x * 0.9, s * 0.42, h + sc * 0.55), 0.012, Grey, 5); if (i < 5) k.Rod(P(x * 0.9, s * 0.42, h + sc * 0.55), P((x + 0.17) * 0.9, s * 0.42, h + sc * 0.55), 0.014, Grey, 5); }
        }
        else
        {
            if (t.TryGetProperty("dome", out var dm)) { k.Loft(plan.Select(p => p * (float)(top * 0.97)).ToArray(), h, h + dm.GetDouble(), 0.5, Grey, 0.02); Hatch.Y += (float)dm.GetDouble(); }
            if (plan.Max(p => p.X) - rear > 1.25) k.Lathe(P(front * 0.36, plan.Max(p => p.Y) * 0.4, h), Vector3.Up, new[] { (0.13, 0.0), (0.13, 0.03), (0.09, 0.055), (0.0, 0.06) }, 20, Grey);
            if (id == "de_pz4") k.Box(0.15, 0.4, -0.5, -0.25, h, h + 0.02, Grey); double cr = 0.24, ch = 0.03, cx = Hatch.X, cy = 0; bool cup = t.TryGetProperty("cupola", out var cu); if (cup) { cr = D(cu, "r"); ch = D(cu, "h"); cx = D(cu, "x"); cy = D(cu, "y"); }
            if (cup && cr > 0.2)
            {
                double dn = id == "de_pz4" ? 0.32 : 0.05; var co = P(cx, cy, h - dn); k.Lathe(co, Vector3.Up, new[] { (cr, 0.0), (cr, dn + ch - Math.Min(0.13, ch * 0.4)), (cr - 0.02, dn + ch - Math.Min(0.11, ch * 0.34)), (cr - 0.02, dn + ch - 0.03), (cr - 0.05, dn + ch), (0.0, dn + ch) }, 36, Grey);
                for (int i = 0; i < 8; i++) { float an = Mathf.Tau * (i + 0.5f) / 8; var dv = new Vector3(MathF.Cos(an), 0, MathF.Sin(an)); var sv = new Vector3(-dv.Z, 0, dv.X); var m = co + dv * (float)(cr + 0.004) + Vector3.Up * (float)(dn + ch * 0.38); k.Quad(m - sv * 0.075f, m + sv * 0.075f, m + sv * 0.075f + Vector3.Up * 0.022f, m - sv * 0.075f + Vector3.Up * 0.022f, dv, Dark); } Hatch = P(cx, cy, h + ch);
            }
            else if (cup) { k.Lathe(P(cx, cy, h), Vector3.Up, new[] { (0.07, 0.0), (0.07, ch * 0.7), (0.095, ch * 0.72), (0.095, ch), (0.0, ch) }, 16, Grey); k.Box(cx + 0.09, cx + 0.1, cy - 0.05, cy + 0.05, h + ch * 0.78, h + ch * 0.92, Dark, 0.002); }
            if (!cup || cr <= 0.2) { double s = Math.Min(0.28, plan.Max(p => p.Y) * 0.5); k.Box(Hatch.X - s, Hatch.X + s, -s, -0.01, Hatch.Y, Hatch.Y + 0.022, Grey, 0.008); k.Box(Hatch.X - s, Hatch.X + s, 0.01, s, Hatch.Y, Hatch.Y + 0.022, Grey, 0.008); }
        }
        Inst(2, k, mat);
        // Kanone: Blende je Bauart, Rohrwiege, Rohr, Turm-MG
        var gn = t.GetProperty("gun"); double gz = D(gn, "z"), len = D(gn, "len"), r = D(gn, "bore") / 2, fx = front * (1 + (top - 1) * gz / h); GunHeight = (float)(D(t, "z") + gz); MuzzleX = (float)(fx + len); GunPos = P(fx - 0.05, 0, gz); var q2 = new MeshKit(); string man = t.TryGetProperty("mantlet", out var mt) ? mt.GetString()! : "plate"; double fw = plan.Where(p => p.X > front - 0.05).Max(p => Math.Abs(p.Y)), coax = D(gn, "coax", 0);
        if (gn.TryGetProperty("twin", out var tw)) { double y = tw.GetDouble(); q2.Box(0.02, 0.075, -y - 0.1, y + 0.1, -0.09, 0.09, Grey, 0.015); foreach (int s in new[] { -1, 1 }) { q2.Rod(P(0.03, s * y, 0), P(len * 0.62, s * y, 0), 0.027, Dark, 12); q2.Rod(P(len * 0.62, s * y, 0), P(len, s * y, 0), 0.013, Steel, 8); } Inst(3, q2, mat); return; }
        if (man == "round") q2.Ball(P(0.02, 0, 0), new Vector3(0.14f, 0.2f, 0.24f), 20, Grey); else if (id == "de_pz4") q2.Box(0.0, 0.09, -0.34, 0.44, -0.2, 0.22, Grey, 0.025); else { double y0 = Math.Min(-0.16, coax < 0 ? coax - 0.09 : -0.16), y1 = Math.Max(0.16, coax > 0 ? coax + 0.09 : 0.16); q2.Box(0.0, man == "box" ? 0.13 : 0.075, Math.Max(-fw, y0), Math.Min(fw, y1), -Math.Min(0.17, gz * 0.7), Math.Min(0.17, (h - gz) * 0.7), Grey, 0.02); }
        double sl = 0.24, sr = r + 0.035; if (gn.TryGetProperty("sleeve", out var se)) { sl = se[0].GetDouble(); sr = se[1].GetDouble(); } q2.Lathe(P(0.05, 0, 0), Vector3.Right, new[] { (sr * 1.3, 0.0), (sr * 1.23, 0.06), (sr * 1.04, 0.09), (0.0, 0.09) }, 28, Grey);
        q2.Lathe(P(0.1, 0, 0), Vector3.Right, new[] { (sr * 0.8, 0.0), (sr * 0.8, sl - 0.03), (sr * 0.7, sl), (0.0, sl) }, 24, Grey); q2.Lathe(P(0.05, 0, 0), Vector3.Right, new[] { (r * 0.95, sl), (r * 0.8, len - 0.06), (r * 0.9, len - 0.05), (r * 0.9, len), (r * 0.6, len), (r * 0.6, len - 0.18), (0.0, len - 0.18) }, 24, Grey);
        if (gn.TryGetProperty("recoil", out _)) q2.Rod(P(0.08, 0, 0.09), P(0.62, 0, 0.09), 0.04, Grey, 14); if (coax != 0) { q2.Rod(P(0.08, coax, 0), P(0.42, coax, 0), 0.026, Dark, 10); q2.Rod(P(0.42, coax, 0), P(0.5, coax, 0), 0.016, Dark, 8); } if (id == "de_pz4") q2.Box(0.085, 0.1, -0.26, -0.18, 0.04, 0.09, Dark, 0.003);
        Inst(3, q2, mat);
    }

    void Running(JsonElement r, double pitch, Material mat)
    {
        double tc = D(r, "tc") / 2, w = D(r, "w"), th = 0.07, wr = D(r, "wheelR"); HalfTrack = (float)tc;
        double[] sp = A(r.GetProperty("sprocket")), id = A(r.GetProperty("idler")), wx = A(r.GetProperty("wheels")), rx = A(r.GetProperty("rollers")); double rh = D(r, "rollerH"), rr = D(r, "rollerR");
        double wh = wr + th;
        MeshKit Wheel(double rad, double wid, bool dual, bool rubber)
        {
            var k = new MeshKit(); double hw = wid / 2, gap = dual ? 0.035 : 0;
            foreach (int s in dual ? new[] { -1, 1 } : new[] { 0 })
            {
                double c0 = s * (gap + hw / 2), h2 = dual ? hw / 2 - 0.004 : hw, ri = rubber ? rad * 0.8 : rad * 0.88;
                if (rubber) k.Lathe(P(0, c0, 0), new Vector3(0, 0, 1), new[] { (ri, -h2), (rad - 0.012, -h2), (rad, -h2 + 0.012), (rad, h2 - 0.012), (rad - 0.012, h2), (ri, h2) }, 32, Rubber);
                k.Lathe(P(0, c0, 0), new Vector3(0, 0, 1), new[] { (0.0, -h2 * 0.7), (rad * 0.24, -h2 * 0.7), (rad * 0.3, -h2 * 0.35), (ri * 0.86, -h2 * 0.35), (ri, -h2 * 0.95), (ri, h2 * 0.95), (ri * 0.86, h2 * 0.35), (rad * 0.3, h2 * 0.35), (rad * 0.24, h2 * 0.7), (0.0, h2 * 0.7) }, 32, Grey);
                for (int i = 0; i < 6; i++) { float a = Mathf.Tau * i / 6; foreach (int z in new[] { -1, 1 }) k.Lathe(P(Math.Cos(a) * rad * 0.42, c0 + z * h2 * 0.35, Math.Sin(a) * rad * 0.42), new Vector3(0, 0, z), new[] { (rad * 0.05, 0.0), (rad * 0.05, 0.012), (0.0, 0.014) }, 6, Steel); }
            }
            foreach (int z in new[] { -1, 1 }) k.Lathe(P(0, 0, 0), new Vector3(0, 0, z), new[] { (rad * 0.2, 0.0), (rad * 0.2, hw + 0.015), (rad * 0.13, hw + 0.035), (0.0, hw + 0.035) }, 16, Grey);
            return k;
        }
        void Place(ArrayMesh m, double x, double hh, double rad) { foreach (int s in new[] { -1, 1 }) Parts.Add(new Part { Parent = 4, Mesh = m, Pos = P(x, s * tc, hh), R = (float)rad, Side = s }); }
        bool dualW = this.id != "de_pz38t" && this.id != "de_pz2";
        var road = Wheel(wr, w * (dualW ? 0.62 : 0.4), dualW, true).Build(mat); foreach (var x in wx) Place(road, x, wh, wr);
        var rol = Wheel(rr, w * 0.5, rr > 0.09, true).Build(mat); foreach (var x in rx) Place(rol, x, rh, rr);
        // Triebrad: zwei Zahnkränze mit Speichenarmen; Leitrad: Rohrring mit Speichen
        var ks = new MeshKit();
        foreach (int s in new[] { -1, 1 })
        {
            double y = s * w * 0.3; ks.Lathe(P(0, y, 0), new Vector3(0, 0, 1), new[] { (sp[2] * 0.72, -0.016), (sp[2] * 0.96, -0.016), (sp[2] * 0.96, 0.016), (sp[2] * 0.72, 0.016), (sp[2] * 0.72, -0.016) }, 40, Grey);
            for (int i = 0; i < 20; i++) { float a = Mathf.Tau * i / 20, d = 0.045f; Vector3 q(float an, double ra, double yy) => P(Math.Cos(an) * ra, yy, Math.Sin(an) * ra); double R0 = sp[2] * 0.94, R1 = sp[2] * 1.1; var f0 = q(a - d, R0, y - 0.014); var f1 = q(a + d, R0, y - 0.014); var f2 = q(a + d * 0.4f, R1, y - 0.014); var f3 = q(a - d * 0.4f, R1, y - 0.014); var zz = new Vector3(0, 0, 0.028f); ks.Quad(f0, f1, f2, f3, -zz, Steel); ks.Quad(f0 + zz, f1 + zz, f2 + zz, f3 + zz, zz, Steel); var rad = q(a, 1, 0); var tan = q(a + 1.5708f, 1, 0); ks.Quad(f1, f1 + zz, f2 + zz, f2, tan, Steel); ks.Quad(f0, f0 + zz, f3 + zz, f3, -tan, Steel); ks.Quad(f2, f2 + zz, f3 + zz, f3, rad, Steel); }
            for (int i = 0; i < 6; i++) { float a = Mathf.Tau * i / 6; ks.Rod(P(0, y * 0.75, 0), P(Math.Cos(a) * sp[2] * 0.75, y, Math.Sin(a) * sp[2] * 0.75), 0.05, Grey, 8, 0.035); }
        }
        foreach (int z in new[] { -1, 1 }) ks.Lathe(Vector3.Zero, new Vector3(0, 0, z), new[] { (0.15, 0.0), (0.15, w * 0.3), (0.11, w * 0.42), (0.0, w * 0.42) }, 20, Grey);
        Place(ks.Build(mat), sp[0], sp[1], sp[2]);
        var ki = new MeshKit();
        foreach (int s in new[] { -1, 1 }) { double y = s * w * 0.18; ki.Lathe(P(0, y, 0), new Vector3(0, 0, 1), new[] { (id[2] * 0.82, -0.035), (id[2] * 0.95, -0.045), (id[2], -0.02), (id[2], 0.02), (id[2] * 0.95, 0.045), (id[2] * 0.82, 0.035), (id[2] * 0.82, -0.035) }, 32, Grey); for (int i = 0; i < 7; i++) { float a = Mathf.Tau * i / 7; ki.Rod(P(0, y, 0), P(Math.Cos(a) * id[2] * 0.85, y, Math.Sin(a) * id[2] * 0.85), 0.022, Grey, 8); } }
        ki.Rod(P(0, -w * 0.36, 0), P(0, w * 0.36, 0), 0.075, Grey, 16);
        Place(ki.Build(mat), id[0], id[1], id[2]);
        // Laufwerkträger: Doppelrollen an Viertelfedern
        var kb = new MeshKit();
        if (r.TryGetProperty("bogies", out var bo)) foreach (var x in A(bo.GetProperty("at"))) foreach (int s in new[] { -1, 1 })
        {
            double yi = s * (tc - w * 0.42), yo = s * (tc + w * 0.36); double ya = Math.Min(yi, yo), yb = Math.Max(yi, yo);
            kb.Extrude(new Vector2[] { new((float)x - 0.13f, (float)wh + 0.02f), new((float)x + 0.13f, (float)wh + 0.02f), new((float)x + 0.09f, (float)wh + 0.2f), new((float)x - 0.09f, (float)wh + 0.2f) }, s > 0 ? ya - 0.1 : ya + 0.12, s > 0 ? yb - 0.12 : yb + 0.1, Grey);
            foreach (int e in new[] { -1, 1 }) { double xx = x + e * 0.25; kb.Extrude(new Vector2[] { new((float)x, (float)wh + 0.05f), new((float)xx, (float)wh - 0.035f), new((float)xx, (float)wh + 0.035f), new((float)x, (float)wh + 0.14f) }, yo - 0.02, yo + 0.02, Grey); }
            for (int i = 0; i < 4; i++) kb.Box(x - 0.24 + i * 0.05, x + 0.24 - i * 0.05, yo - s * 0.05 - 0.03, yo - s * 0.05 + 0.03, wh + 0.06 + i * 0.022, wh + 0.078 + i * 0.022, Steel, 0.003);
        }
        if (r.TryGetProperty("girder", out var gi)) foreach (int s in new[] { -1, 1 }) { double y = s * (tc + w * 0.34); kb.Box(gi[0].GetDouble(), gi[1].GetDouble(), Math.Min(y, y + s * 0.03), Math.Max(y, y + s * 0.03), gi[2].GetDouble() - 0.045, gi[2].GetDouble() + 0.045, Grey, 0.008); foreach (var x in wx) kb.Box(x - 0.025, x + 0.025, Math.Min(y, y - s * 0.03), Math.Max(y, y - s * 0.03), wh, gi[2].GetDouble(), Grey, 0.005); }
        kb.Tri(Vector3.Zero, new Vector3(0.001f, 0, 0), new Vector3(0, 0.001f, 0), Vector3.Back, Grey); Inst(0, kb, mat);
        // Kettenlauf: Hülle um Triebrad, Leitrad, Laufrollen und Stützrollen, oben leicht durchhängend
        var pts = new List<Vector2>(); void Circ(double x, double hh, double ra) { for (int i = 0; i < 64; i++) pts.Add(new Vector2((float)(x + Math.Cos(i * Math.Tau / 64) * ra), (float)(hh + Math.Sin(i * Math.Tau / 64) * ra))); }
        double t2 = 0.035; Circ(sp[0], sp[1], sp[2] + t2 * 0.6); Circ(id[0], id[1], id[2] + t2); foreach (var x in wx) Circ(x, wh, wr + t2); foreach (var x in rx) Circ(x, rh, rr + t2);
        var hull = Geometry2D.ConvexHull(pts.ToArray()).ToList(); if (hull[0] == hull[^1]) hull.RemoveAt(hull.Count - 1);
        var fine = new List<Vector2>(); var ups = rx.OrderBy(q => q).ToArray();
        for (int i = 0; i < hull.Count; i++) { Vector2 a = hull[i], b = hull[(i + 1) % hull.Count]; int m = Math.Max(1, (int)(a.DistanceTo(b) / 0.02f)); for (int j = 0; j < m; j++) { var q = a.Lerp(b, j / (float)m); if (q.Y > rh) for (int z = 0; z + 1 < ups.Length; z++) if (q.X > ups[z] && q.X < ups[z + 1]) q.Y -= 0.03f * MathF.Sin(Mathf.Pi * (float)((q.X - ups[z]) / (ups[z + 1] - ups[z]))); fine.Add(q); } }
        for (int i = 0; i < fine.Count; i++) LoopLen += fine[i].DistanceTo(fine[(i + 1) % fine.Count]);
        Loop.AddRange(fine); Links = (int)Math.Round(LoopLen / pitch); float step = LoopLen / Links;
        var kl = new MeshKit(); double lw = w / 2;
        kl.Box(-step * 0.46, step * 0.46, -lw, lw, -0.012, 0.012, Steel, 0.004); kl.Box(-step * 0.12, step * 0.12, -lw + 0.01, lw - 0.01, -0.032, -0.01, Steel, 0.005);
        kl.Extrude(new Vector2[] { new(-step * 0.3f, 0.01f), new(step * 0.3f, 0.01f), new(step * 0.1f, 0.085f), new(-step * 0.1f, 0.085f) }, -0.014, 0.014, Steel, 0.003);
        kl.Rod(P(step * 0.5, -lw - 0.008, 0), P(step * 0.5, lw + 0.008, 0), 0.013, Steel, 6);
        Link = kl.Build(mat);
    }
}

/// <summary>Aufgestelltes Fahrzeug nach einem Bauplan</summary>
public partial class VehicleModel : Node3D
{
    public readonly VehiclePlan Plan; public readonly Node3D Body = new(), Turret = new(), Gun = new(), Slide = new(); readonly List<(Node3D n, VehiclePlan.Part p)> wheels = new(); readonly MultiMesh[] tracks = new MultiMesh[2]; float odoL, odoR; float[]? buf; public float HalfTrack => Plan.HalfTrack;
    public VehicleModel(string id)
    {
        Plan = VehiclePlan.Of(id); AddChild(Body); Body.AddChild(Turret); Turret.Position = Plan.TurretPos; Turret.AddChild(Gun); Gun.Position = Plan.GunPos; Gun.AddChild(Slide);
        foreach (var p in Plan.Parts) { var n = new MeshInstance3D { Mesh = p.Mesh, Position = p.Pos }; (p.Parent switch { 1 => Body, 2 => Turret, 3 => Slide, _ => this }).AddChild(n); if (p.Parent == 4) wheels.Add((n, p)); }
        if (Plan.Link != null) for (int i = 0; i < 2; i++) { tracks[i] = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Plan.Link, InstanceCount = Plan.Links }; AddChild(new MultiMeshInstance3D { Multimesh = tracks[i], CustomAabb = new Aabb(new Vector3(-4, -1, -3), new Vector3(8, 4, 6)) }); } Roll(0, 0);
    }
    /// <summary>Einfederung je Rad (Radfahrzeuge): Bodenhöhe unter dem Rad gegen die Wagenebene, von der Darstellung gesetzt</summary>
    public Func<Vector3, float>? GroundAt; readonly Dictionary<VehiclePlan.Part, float> sus = new();
    float Susp(VehiclePlan.Part p) { if (GroundAt == null || Plan.Tracked) return 0; var g = GlobalTransform * new Vector3(p.Pos.X, 0, p.Pos.Z); float want = Mathf.Clamp(GroundAt(g) - g.Y, -0.10f, 0.11f); sus.TryGetValue(p, out float v); return sus[p] = Mathf.Lerp(v, want, 0.45f); }
    /// <summary>Ketten und Räder um die gefahrene Strecke je Seite weiterdrehen; steer = Einschlag der Vorderräder</summary>
    public void Roll(float dl, float dr, float steer = 0)
    {
        odoL += dl; odoR += dr; foreach (var (n, p) in wheels) { float a = -(p.Side == 0 ? (odoL + odoR) / 2 : p.Side < 0 ? odoL : odoR) / p.R; n.Position = p.Pos + Vector3.Up * Susp(p); n.Basis = p.Steer ? new Basis(Vector3.Up, -steer) * new Basis(Vector3.Back, a) : new Basis(Vector3.Back, a); }
        if (Plan.Link == null) return; var loop = Plan.Loop; int links = Plan.Links; float step = Plan.LoopLen / links; buf ??= new float[links * 12];
        for (int s = 0; s < 2; s++)
        {
            float off = Mathf.PosMod(s == 0 ? -odoL : -odoR, step), z = (s == 0 ? -1 : 1) * HalfTrack; int seg = 0; float acc = 0;
            for (int i = 0; i < links; i++)
            {
                float want = i * step + off; while (true) { float d = loop[seg].DistanceTo(loop[(seg + 1) % loop.Count]); if (acc + d >= want || seg >= loop.Count - 1) break; acc += d; seg++; }
                Vector2 a = loop[seg], b = loop[(seg + 1) % loop.Count], e = loop[(seg + 4) % loop.Count], g = loop[(seg + loop.Count - 4) % loop.Count]; var p = a.MoveToward(b, want - acc); var t = (e - g).Normalized(); int k = i * 12;
                buf[k] = t.X; buf[k + 1] = -t.Y; buf[k + 2] = 0; buf[k + 3] = p.X; buf[k + 4] = t.Y; buf[k + 5] = t.X; buf[k + 6] = 0; buf[k + 7] = p.Y; buf[k + 8] = 0; buf[k + 9] = 0; buf[k + 10] = 1; buf[k + 11] = z;
            }
            tracks[s].Buffer = buf;
        }
    }
}
