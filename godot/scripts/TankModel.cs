using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

/// <summary>Baut ein Kettenfahrzeug aus data/vehiclegeo.json (dieselben Masse wie die Risse des Browserspiels).</summary>
public partial class TankModel : Node3D
{
    public Node3D Body = new(), Turret = new(), Gun = new();
    public float GunHeight, MuzzleX, HalfTrack, Half = 2.9f;
    readonly List<(Node3D node, float r)> wheels = new();
    readonly MultiMesh[] tracks = new MultiMesh[2];
    readonly List<Vector2> loop = new(); float loopLen; int links;

    static readonly Color Grey = new(0.070f, 0.077f, 0.083f), Dark = new(0.012f, 0.012f, 0.013f), Steel = new(0.10f, 0.095f, 0.09f, 0.5f),
        Rubber = new(0.028f, 0.027f, 0.026f), Rust = new(0.16f, 0.085f, 0.05f), Wood = new(0.24f, 0.15f, 0.075f), White = new(0.62f, 0.61f, 0.57f), Lamp = new(0.05f, 0.055f, 0.06f);

    static Color Col(string? s) => s switch { "dark" => Dark, "metal" => Steel, "rust" => Rust, "rubber" => Rubber, "wood" => Wood, "lamp" => Lamp, _ => Grey };
    static double D(JsonElement e, string k, double def = 0) => e.TryGetProperty(k, out var q) && q.ValueKind == JsonValueKind.Number ? q.GetDouble() : def;
    static double[] A(JsonElement e) => e.EnumerateArray().Select(q => q.GetDouble()).ToArray();
    static Vector2[] Poly(JsonElement e) => e.EnumerateArray().Select(q => new Vector2((float)q[0].GetDouble(), (float)q[1].GetDouble())).ToArray();
    static MeshInstance3D Inst(MeshKit k, Material m) => new() { Mesh = k.Build(m) };

    public TankModel(string id)
    {
        var g = JsonDocument.Parse(FileAccess.GetFileAsString("res://data/vehiclegeo.json")).RootElement.GetProperty(id);
        var sh = GD.Load<Shader>("res://shaders/vehicle.gdshader");
        var mat = new ShaderMaterial { Shader = sh }; mat.SetShaderParameter("dust_height", 1.15f); mat.SetShaderParameter("dust", 0.6f);
        var matT = new ShaderMaterial { Shader = sh }; matT.SetShaderParameter("dust_height", 0.01f); matT.SetShaderParameter("dust", 0.5f); matT.SetShaderParameter("low", 0f);
        var matK = new ShaderMaterial { Shader = sh }; matK.SetShaderParameter("dust_height", 6f); matK.SetShaderParameter("dust", 0.42f);
        AddChild(Body); Body.AddChild(Turret); Turret.AddChild(Gun);
        Hull(g, mat); BuildTurret(g.GetProperty("turret"), matT); Running(g.GetProperty("run"), D(g.GetProperty("quellen"), "teilung", 0.1), matK);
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
        foreach (var b in g.GetProperty("upper").EnumerateArray()) k.Extrude(Poly(b.GetProperty("prof")), -D(b, "hw"), D(b, "hw"), Grey, 0.016);
        // Kotflügel mit abfallendem Vorderteil, Sicke und Stützen
        var fe = g.GetProperty("fender"); double fh = D(fe, "h"), x0 = D(fe, "x0"), x1 = D(fe, "x1"), outer = D(g.GetProperty("run"), "tc") / 2 + D(g.GetProperty("run"), "w") / 2 + 0.03;
        // das Blech muss über Triebrad und oberem Kettenlauf liegen
        var ru = g.GetProperty("run"); double[] sq = A(ru.GetProperty("sprocket")); fh = Math.Max(fh, Math.Max(sq[1] + sq[2], D(ru, "rollerH") + D(ru, "rollerR")) + 0.085); x1 = Math.Max(x1, sq[0] + 0.1);
        double dl = 0.45, dd = 0.2; if (fe.TryGetProperty("drop", out var dr)) { dl = dr[0].GetDouble(); dd = dr[1].GetDouble(); }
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
            Rivets(k, P(ux0 + 0.06, s * uh, ut - 0.05), P(ux1 - 0.06, s * uh, ut - 0.05), 22, new Vector3(0, 0, s));
            Rivets(k, P(ux0 + 0.06, s * uh, ub + 0.07), P(ux1 - 0.06, s * uh, ub + 0.07), 22, new Vector3(0, 0, s));
            // Kreuz auf der Seitenplatte
            k.Cross(P(-0.35, s * uh, (ut + ub) / 2 + 0.02), Vector3.Right, Vector3.Up, new Vector3(0, 0, s), 0.2f, White);
            // Schäkel und Abschlepphaken
            k.Lathe(P(2.98, s * 0.76, 0.6), new Vector3(0, 0, 1), new[] { (0.075, -0.018), (0.075, 0.018), (0.04, 0.018), (0.04, -0.018), (0.075, -0.018) }, 14, Steel);
        }
        Rivets(k, P(ux1, -uh + 0.08, ut - 0.05), P(ux1, uh - 0.08, ut - 0.05), 20, Vector3.Right);
        // Luken, Kästen, Auspuff
        foreach (var p in g.GetProperty("parts").EnumerateArray())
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
                case "cyly": double[] yy = A(p.GetProperty("y")); double r = D(p, "r"), L = yy[1] - yy[0]; k.Lathe(P(D(p, "x"), yy[0], D(p, "h")), new Vector3(0, 0, 1), new[] { (0.0, 0.0), (r * 0.85, 0.0), (r, 0.03), (r, L - 0.03), (r * 0.85, L), (0.0, L) }, 24, col); break;
                case "hatch":
                    double[] hx = A(p.GetProperty("x")), hy = A(p.GetProperty("y")); double hh = D(p, "h");
                    k.Box(hx[0], hx[1], hy[0], hy[1], hh, hh + 0.022, Grey, 0.008); k.Rod(P(hx[0] - 0.01, hy[0] + 0.08, hh + 0.02), P(hx[0] - 0.01, hy[1] - 0.08, hh + 0.02), 0.016, Grey, 8);
                    k.Rod(P(hx[1] - 0.12, (hy[0] + hy[1]) / 2 - 0.06, hh + 0.045), P(hx[1] - 0.12, (hy[0] + hy[1]) / 2 + 0.06, hh + 0.045), 0.009, Steel, 6); break;
                case "grill":
                    double[] gx = A(p.GetProperty("x")), gy = A(p.GetProperty("y")); double gh = D(p, "h"); int gn = (int)D(p, "n", 6);
                    foreach (var (a, b2) in new[] { (gy[0], -0.06), (0.06, gy[1]) }) { k.Box(gx[0], gx[1], a, b2, gh - 0.01, gh + 0.025, Grey, 0.008); k.Box(gx[0] + 0.05, gx[1] - 0.05, a + 0.06, b2 - 0.06, gh, gh + 0.027, Dark, 0.002);
                        for (int i = 0; i < gn; i++) { double q = gx[0] + 0.08 + (gx[1] - gx[0] - 0.16) * i / (gn - 1); k.Box(q - 0.03, q + 0.03, a + 0.05, b2 - 0.05, gh + 0.026, gh + 0.036, Grey, 0.003); } }
                    break;
            }
        }
        // Bug-MG und Ersatzkettenglieder fehlen bei der Ausf. B; Antenne in der Holzschiene rechts
        k.Rod(P(0.6, uh + 0.05, ut - 0.02), P(-1.3, uh + 0.05, ut + 0.0), 0.011, Dark, 6); k.Box(-1.2, 0.5, uh + 0.0, uh + 0.05, ut - 0.09, ut - 0.04, Wood, 0.004);
        Body.AddChild(Inst(k, mat));
    }

    void BuildTurret(JsonElement t, Material mat)
    {
        double h = D(t, "h"), top = D(t, "top", 0.9); var plan = Poly(t.GetProperty("plan"));
        Turret.Position = P(D(t, "x"), D(t, "y"), D(t, "z"));
        var k = new MeshKit();
        k.Lathe(P(0, 0, -0.01), Vector3.Up, new[] { (0.0, 0.0), (0.84, 0.0), (0.84, 0.03), (0.0, 0.03) }, 40, Dark);
        k.Loft(plan, 0.03, h, top, Grey);
        // Seitenplatten: Luke, Sehklappe und Kreuz liegen genau in der geneigten Ebene
        for (int i = 0; i < plan.Length; i++)
        {
            Vector2 a = plan[i], b = plan[(i + 1) % plan.Length]; if (a.DistanceTo(b) < 1.0f || Math.Abs(a.Y + b.Y) < 1f) continue;
            if (a.X < b.X) (a, b) = (b, a); // a vorn
            Vector3 L(double s, double q) { double f = 1 + (top - 1) * q; var m = a.Lerp(b, (float)s); return P(m.X * f, m.Y * f, 0.03 + (h - 0.03) * q); }
            var o = (L(1, 0) - L(0, 0)).Cross(L(0, 1) - L(0, 0)).Normalized(); if (o.Z * (a.Y + b.Y) < 0) o = -o;
            void Plate(double s0, double s1, double q0, double q1, float th, Color c)
            {
                Vector3[] e = { L(s0, q0), L(s1, q0), L(s1, q1), L(s0, q1) }; var f = e.Select(z => z + o * th).ToArray(); k.Quad(f[0], f[1], f[2], f[3], o, c); var mid = (e[0] + e[2]) / 2;
                for (int j = 0; j < 4; j++) { int n = (j + 1) % 4; k.Quad(e[j], e[n], f[n], f[j], (e[j] + e[n]) / 2 - mid, c); }
            }
            Plate(0.10, 0.47, 0.16, 0.86, 0.022f, Grey); Plate(0.185, 0.385, 0.55, 0.72, 0.04f, Grey); Plate(0.20, 0.37, 0.625, 0.65, 0.043f, Dark);
            k.Rod(L(0.10, 0.25) + o * 0.02f, L(0.10, 0.4) + o * 0.02f, 0.016, Grey, 8); k.Rod(L(0.10, 0.62) + o * 0.02f, L(0.10, 0.77) + o * 0.02f, 0.016, Grey, 8);
            k.Cross(L(0.72, 0.5), L(1, 0.5) - L(0, 0.5), L(0.7, 1) - L(0.7, 0), o, 0.17f, White);
            Rivets(k, L(0.03, 0.93), L(0.97, 0.93), 14, o); Rivets(k, L(0.03, 0.07), L(0.97, 0.07), 14, o);
        }
        // Dach: Lüfter, Signalklappe, Kuppel mit Sehschlitzen
        k.Lathe(P(0.35, 0.35, h), Vector3.Up, new[] { (0.13, 0.0), (0.13, 0.03), (0.09, 0.055), (0.0, 0.06) }, 20, Grey);
        k.Box(0.15, 0.4, -0.5, -0.25, h, h + 0.02, Grey);
        var cu = t.GetProperty("cupola"); double cr = D(cu, "r"), ch = D(cu, "h"); var co = P(D(cu, "x"), D(cu, "y"), h - 0.32);
        k.Lathe(co, Vector3.Up, new[] { (cr, 0.0), (cr, 0.32 + ch - 0.13), (cr - 0.02, 0.32 + ch - 0.11), (cr - 0.02, 0.32 + ch - 0.03), (cr - 0.05, 0.32 + ch), (0.0, 0.32 + ch) }, 36, Grey);
        for (int i = 0; i < 8; i++) { float an = Mathf.Tau * (i + 0.5f) / 8; var dv = new Vector3(MathF.Cos(an), 0, MathF.Sin(an)); var sv = new Vector3(-dv.Z, 0, dv.X); var m = co + dv * (float)(cr + 0.004) + Vector3.Up * (float)(0.32 + ch * 0.38); k.Quad(m - sv * 0.075f, m + sv * 0.075f, m + sv * 0.075f + Vector3.Up * 0.022f, m - sv * 0.075f + Vector3.Up * 0.022f, dv, Dark); }
        k.Rod(co + new Vector3(0, (float)(0.32 + ch) + 0.012f, -0.24f), co + new Vector3(0, (float)(0.32 + ch) + 0.012f, 0.24f), 0.013, Steel, 6);
        Turret.AddChild(Inst(k, mat));
        // Kanone: Blende, Rohrwiege, Rohr, Turm-MG
        var gn = t.GetProperty("gun"); double gz = D(gn, "z"), len = D(gn, "len"), r = D(gn, "bore") / 2, fx = plan.Max(p => p.X) * (1 + (top - 1) * gz / h);
        GunHeight = (float)(D(t, "z") + gz); MuzzleX = (float)(fx + len + 0.05);
        Gun.Position = P(fx - 0.05, 0, gz);
        var q2 = new MeshKit();
        q2.Box(0.0, 0.09, -0.34, 0.44, -0.2, 0.22, Grey, 0.025);
        q2.Lathe(P(0.05, 0, 0), Vector3.Right, new[] { (0.17, 0.0), (0.16, 0.06), (0.135, 0.09), (0.0, 0.09) }, 28, Grey);
        double sl = 0.42, sr = 0.13; if (gn.TryGetProperty("sleeve", out var se)) { sl = se[0].GetDouble(); sr = se[1].GetDouble(); }
        q2.Lathe(P(0.1, 0, 0), Vector3.Right, new[] { (sr * 0.8, 0.0), (sr * 0.8, sl - 0.03), (sr * 0.7, sl), (0.0, sl) }, 24, Grey);
        q2.Lathe(P(0.1, 0, 0), Vector3.Right, new[] { (r, sl), (r * 0.94, len - 0.06), (r * 1.05, len - 0.05), (r * 1.05, len), (0.038, len), (0.038, len - 0.18), (0.0, len - 0.18) }, 24, Grey);
        q2.Rod(P(0.08, D(gn, "coax", 0.3), 0), P(0.42, D(gn, "coax", 0.3), 0), 0.026, Dark, 10); q2.Rod(P(0.42, D(gn, "coax", 0.3), 0), P(0.5, D(gn, "coax", 0.3), 0), 0.016, Dark, 8);
        q2.Box(0.085, 0.1, -0.26, -0.18, 0.04, 0.09, Dark, 0.003);
        Gun.AddChild(Inst(q2, mat));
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
        void Place(ArrayMesh m, double x, double hh, double rad) { foreach (int s in new[] { -1, 1 }) { var n = new MeshInstance3D { Mesh = m, Position = P(x, s * tc, hh) }; AddChild(n); wheels.Add((n, (float)rad)); } }
        var road = Wheel(wr, w * 0.62, true, true).Build(mat); foreach (var x in wx) Place(road, x, wh, wr);
        var rol = Wheel(rr, w * 0.5, true, true).Build(mat); foreach (var x in rx) Place(rol, x, rh, rr);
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
        AddChild(Inst(kb, mat));
        // Kettenlauf: Hülle um Triebrad, Leitrad, Laufrollen und Stützrollen, oben leicht durchhängend
        var pts = new List<Vector2>(); void Circ(double x, double hh, double ra) { for (int i = 0; i < 64; i++) pts.Add(new Vector2((float)(x + Math.Cos(i * Math.Tau / 64) * ra), (float)(hh + Math.Sin(i * Math.Tau / 64) * ra))); }
        double t2 = 0.035; Circ(sp[0], sp[1], sp[2] + t2 * 0.6); Circ(id[0], id[1], id[2] + t2); foreach (var x in wx) Circ(x, wh, wr + t2); foreach (var x in rx) Circ(x, rh, rr + t2);
        var hull = Geometry2D.ConvexHull(pts.ToArray()).ToList(); if (hull[0] == hull[^1]) hull.RemoveAt(hull.Count - 1);
        var fine = new List<Vector2>(); var ups = rx.OrderBy(q => q).ToArray();
        for (int i = 0; i < hull.Count; i++) { Vector2 a = hull[i], b = hull[(i + 1) % hull.Count]; int m = Math.Max(1, (int)(a.DistanceTo(b) / 0.02f)); for (int j = 0; j < m; j++) { var q = a.Lerp(b, j / (float)m); if (q.Y > rh) for (int z = 0; z + 1 < ups.Length; z++) if (q.X > ups[z] && q.X < ups[z + 1]) q.Y -= 0.03f * MathF.Sin(Mathf.Pi * (float)((q.X - ups[z]) / (ups[z + 1] - ups[z]))); fine.Add(q); } }
        for (int i = 0; i < fine.Count; i++) loopLen += fine[i].DistanceTo(fine[(i + 1) % fine.Count]);
        loop.AddRange(fine); links = (int)Math.Round(loopLen / pitch); float step = loopLen / links;
        var kl = new MeshKit(); double lw = w / 2;
        kl.Box(-step * 0.46, step * 0.46, -lw, lw, -0.012, 0.012, Steel, 0.004); kl.Box(-step * 0.12, step * 0.12, -lw + 0.01, lw - 0.01, -0.032, -0.01, Steel, 0.005);
        kl.Extrude(new Vector2[] { new(-step * 0.3f, 0.01f), new(step * 0.3f, 0.01f), new(step * 0.1f, 0.085f), new(-step * 0.1f, 0.085f) }, -0.014, 0.014, Steel, 0.003);
        kl.Rod(P(step * 0.5, -lw - 0.008, 0), P(step * 0.5, lw + 0.008, 0), 0.013, Steel, 6);
        var lm = kl.Build(mat);
        for (int i = 0; i < 2; i++) { tracks[i] = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = lm, InstanceCount = links }; AddChild(new MultiMeshInstance3D { Multimesh = tracks[i], CustomAabb = new Aabb(new Vector3(-4, -1, -3), new Vector3(8, 4, 6)) }); }
        Roll(0, 0);
    }

    float odoL, odoR;
    /// <summary>Ketten und Räder um die gefahrene Strecke je Seite weiterdrehen</summary>
    public void Roll(float dl, float dr)
    {
        odoL += dl; odoR += dr;
        for (int i = 0; i < wheels.Count; i++) wheels[i].node.Rotation = new Vector3(0, 0, -((i & 1) == 0 ? odoL : odoR) / wheels[i].r);
        for (int s = 0; s < 2; s++)
        {
            float step = loopLen / links, off = Mathf.PosMod(s == 0 ? -odoL : -odoR, step), z = (s == 0 ? -1 : 1) * HalfTrack; int seg = 0; float acc = 0;
            for (int i = 0; i < links; i++)
            {
                float want = i * step + off;
                while (true) { float d = loop[seg].DistanceTo(loop[(seg + 1) % loop.Count]); if (acc + d >= want || seg >= loop.Count - 1) break; acc += d; seg++; }
                Vector2 a = loop[seg], b = loop[(seg + 1) % loop.Count], e = loop[(seg + 4) % loop.Count], g = loop[(seg + loop.Count - 4) % loop.Count];
                var p = a.MoveToward(b, want - acc); var t = (e - g).Normalized();
                // Hülle läuft gegen den Uhrzeigersinn: innen liegt links von der Laufrichtung
                tracks[s].SetInstanceTransform(i, new Transform3D(new Vector3(t.X, t.Y, 0), new Vector3(-t.Y, t.X, 0), new Vector3(0, 0, 1), new Vector3(p.X, p.Y, z)));
            }
        }
    }
}
