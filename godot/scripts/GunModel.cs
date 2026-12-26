using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

/// <summary>Geschütz, Granatwerfer oder MG-Lafette aus vehiclegeo.json</summary>
public partial class GunModel : Node3D
{
    class Plan { public Mesh Fixed = null!, Barrel = null!; public Mesh? Trail, Wheel, Shield; public double H, X0, Wy, Wr, Len, TrailX, TrailLen, Spread; public bool Split, Mortar; }
    static readonly Dictionary<string, Plan> plans = new(); readonly Plan p; public readonly Node3D Mount = new(), Barrel = new(), Slide = new(); readonly List<Node3D> trails = new(), wheels = new(); float roll, open = 1; public float Muzzle => (float)(p.X0 + p.Len); public float Height => (float)p.H; public float TrailLen => (float)p.TrailLen; public bool Mortar => p.Mortar;

    public GunModel(string id)
    {
        if (!plans.TryGetValue(id, out p!)) plans[id] = p = Make(id); AddChild(new MeshInstance3D { Mesh = p.Fixed }); AddChild(Mount); if (p.Shield != null) Mount.AddChild(new MeshInstance3D { Mesh = p.Shield }); Barrel.Position = P(0, 0, p.H); Mount.AddChild(Barrel); Barrel.AddChild(Slide); Slide.AddChild(new MeshInstance3D { Mesh = p.Barrel });
        if (p.Trail != null) foreach (int s in p.Split ? new[] { -1, 1 } : new[] { 0 }) { var n = new MeshInstance3D { Mesh = p.Trail, Position = P(p.TrailX, s * 0.16, p.Wr) }; n.SetMeta("s", s); AddChild(n); trails.Add(n); }
        if (p.Wheel != null) foreach (int s in new[] { -1, 1 }) { var n = new MeshInstance3D { Mesh = p.Wheel, Position = P(0, s * p.Wy, p.Wr) }; AddChild(n); wheels.Add(n); } Set(0, 0.05f, 0, 1, 0);
    }
    /// <summary>yaw = Seite gegen die Lafette, el = Erhöhung, spread = Holme 0 zu, 1 gespreizt, rec = Rücklauf in m</summary>
    public void Set(float yaw, float el, float rec, float spread, float dist, float lift = 0)
    {
        Mount.Rotation = new Vector3(0, -yaw, 0); Barrel.Rotation = new Vector3(0, 0, el); Slide.Position = new Vector3(-rec, 0, 0); open = spread; roll += dist; foreach (var w in wheels) w.Rotation = new Vector3(0, 0, -roll / (float)p.Wr);
        // Holme liegen mit dem Sporn am Boden (abgeprotzt) oder waagrecht am Haken
        foreach (var t in trails) { int s = (int)t.GetMeta("s"); float a = s * (float)Math.Asin(Math.Min(0.9, p.Spread / Math.Max(1, p.TrailLen))) * open, d = (float)Math.Asin(Math.Min(0.6, (p.Wr - 0.1) / Math.Max(1, p.TrailLen))) * (open > 0.02f ? 1 : 0.15f); if (lift > 0) d = Mathf.Lerp(d, -(float)Math.Asin(Math.Clamp((0.60 - p.Wr) / Math.Max(1, p.TrailLen), -0.5, 0.5)), lift); t.Rotation = new Vector3(0, a, d); }
    }

    static double D(JsonElement e, string k, double def = 0) => e.TryGetProperty(k, out var q) && q.ValueKind == JsonValueKind.Number ? q.GetDouble() : def;
    static Plan Make(string id)
    {
        bool de = id.StartsWith("de_"); Color c = de ? new(0.070f, 0.077f, 0.083f) : new(0.125f, 0.120f, 0.062f), dark = new(0.012f, 0.012f, 0.013f), steel = new(0.10f, 0.095f, 0.09f, 0.5f), rub = new(0.028f, 0.027f, 0.026f), wood = new(0.17f, 0.105f, 0.055f); var mat = Ground.Mat(0.5f, 0.55f); var pl = new Plan();
        if (id is "de_smg" or "pl_ckm")
        {
            // Dreibein: Lafette 34 bzw. wz. 34, Waffe in 0,4 m Höhe
            var f = new MeshKit(); bool m34 = id == "de_smg"; pl.H = 0.40; f.Rod(P(0.42, 0, 0.0), P(0.05, 0, 0.32), 0.02, c, 8); foreach (int s in new[] { -1, 1 }) f.Rod(P(-0.62, s * 0.38, 0), P(-0.05, s * 0.04, 0.32), 0.02, c, 8); f.Box(-0.2, 0.2, -0.05, 0.05, 0.28, 0.33, c, 0.01); f.Box(0.1, 0.42, 0.42, 0.55, 0, 0.18, c.Darkened(0.1f), 0.01); pl.Fixed = f.Build(mat);
            var b = new MeshKit(); if (m34) { b.Box(-0.36, 0.12, -0.03, 0.03, -0.035, 0.04, dark, 0.006); b.Rod(P(0.12, 0, 0.01), P(0.64, 0, 0.01), 0.025, new Color(0.075f, 0.075f, 0.078f), 10); b.Rod(P(0.64, 0, 0.01), P(0.74, 0, 0.01), 0.018, dark, 8, 0.023); b.Box(-0.06, 0.02, 0.03, 0.2, -0.05, 0.01, new Color(0.3f, 0.2f, 0.07f, 0.5f), 0.006); pl.Len = 0.74; }
            else { b.Box(-0.3, 0.1, -0.045, 0.045, -0.07, 0.07, dark, 0.008); b.Rod(P(0.1, 0, 0.0), P(0.68, 0, 0.0), 0.052, c, 16); b.Rod(P(0.68, 0, 0), P(0.8, 0, 0), 0.02, dark, 8, 0.028); b.Box(-0.06, 0.02, 0.04, 0.24, -0.03, 0.01, new Color(0.3f, 0.2f, 0.07f, 0.5f), 0.006); pl.Len = 0.8; } pl.Barrel = b.Build(mat); return pl;
        }
        var g = VehiclePlan.Geo(id);
        if (g.GetProperty("type").GetString() == "mortar")
        {
            pl.Mortar = true; var ba = g.GetProperty("base"); var tu = g.GetProperty("tube"); var bi = g.GetProperty("bipod"); double L = D(tu, "len"), od = D(tu, "od") / 2; pl.H = 0.10; var f = new MeshKit(); f.Box(-D(ba, "l") / 2, D(ba, "l") / 2, -D(ba, "w") / 2, D(ba, "w") / 2, 0, 0.05, c, 0.012); f.Box(-D(ba, "l") / 2 + 0.05, D(ba, "l") / 2 - 0.05, -0.02, 0.02, 0.05, 0.09, c, 0.006); foreach (int s in new[] { -1, 1 }) f.Rod(P(D(bi, "x"), s * D(bi, "spread"), 0), P(0.36, s * 0.03, 0.62), 0.018, c, 8); f.Rod(P(D(bi, "x") - 0.1, -D(bi, "spread") * 0.7, 0.18), P(D(bi, "x") - 0.1, D(bi, "spread") * 0.7, 0.18), 0.01, steel, 6); f.Box(-0.2, 0.5, 0.75, 1.0, 0, 0.18, c.Darkened(0.1f), 0.01); for (int i = 0; i < 4; i++) f.Rod(P(-0.1 + i * 0.13, 1.12, 0.05), P(-0.1 + i * 0.13, 1.4, 0.05), 0.04, c, 8, 0.012); pl.Fixed = f.Build(mat);
            var b = new MeshKit(); b.Ball(Vector3.Zero, Vector3.One * (float)od * 1.1f, 12, c); b.Lathe(Vector3.Zero, Vector3.Right, new[] { (0.0, 0.0), (od * 1.15, 0.0), (od * 1.15, 0.12), (od, 0.13), (od, L - 0.05), (od * 1.12, L - 0.04), (od * 1.12, L), (od * 0.85, L), (od * 0.85, L - 0.2), (0.0, L - 0.2) }, 20, c); b.Lathe(P(L * 0.55, 0, 0), Vector3.Right, new[] { (od, 0.0), (od * 1.3, 0.01), (od * 1.3, 0.07), (od, 0.08) }, 16, steel); pl.Barrel = b.Build(mat); pl.Len = L; return pl;
        }
        {
            var w = g.GetProperty("wheels"); double r = pl.Wr = D(w, "r"), wd = D(w, "w"); pl.Wy = D(w, "y"); int sp = (int)D(w, "spokes"); var q = new MeshKit(); double hh = wd / 2;
            if (sp > 0) { q.Lathe(Vector3.Zero, new Vector3(0, 0, 1), new[] { (r * 0.86, -hh * 0.8), (r, -hh), (r, hh), (r * 0.86, hh * 0.8), (r * 0.86, -hh * 0.8) }, 36, de ? c : wood); q.Lathe(Vector3.Zero, new Vector3(0, 0, 1), new[] { (r * 0.99, -hh), (r * 1.02, -hh), (r * 1.02, hh), (r * 0.99, hh) }, 36, steel); for (int i = 0; i < sp; i++) { float a = Mathf.Tau * i / sp; q.Rod(P(Math.Cos(a) * r * 0.12, 0, Math.Sin(a) * r * 0.12), P(Math.Cos(a) * r * 0.88, 0, Math.Sin(a) * r * 0.88), 0.032, de ? c : wood, 6, 0.024); } }
            else { q.Lathe(Vector3.Zero, new Vector3(0, 0, 1), new[] { (r * 0.68, -hh * 0.8), (r * 0.93, -hh), (r, -hh * 0.5), (r, hh * 0.5), (r * 0.93, hh), (r * 0.68, hh * 0.8) }, 28, rub); q.Lathe(Vector3.Zero, new Vector3(0, 0, 1), new[] { (0.0, -hh * 0.4), (r * 0.6, -hh * 0.2), (r * 0.7, -hh * 0.8), (r * 0.7, hh * 0.8), (r * 0.6, hh * 0.2), (0.0, hh * 0.4) }, 28, c); }
            q.Lathe(Vector3.Zero, new Vector3(0, 0, 1), new[] { (0.0, -hh - 0.03), (r * 0.17, -hh - 0.03), (r * 0.17, hh + 0.03), (0.0, hh + 0.03) }, 16, c); pl.Wheel = q.Build(mat);
            var tr = g.GetProperty("trail"); pl.Split = tr.GetProperty("kind").GetString() == "split"; pl.TrailX = D(tr, "x0"); pl.TrailLen = D(tr, "len"); pl.Spread = D(tr, "spread"); double tw = D(tr, "w") / 2, tt = D(tr, "t"); var t = new MeshKit(); double tl = pl.TrailLen;
            if (tr.GetProperty("kind").GetString() == "box") foreach (int s in new[] { -1, 1 }) t.Extrude(new Vector2[] { new(0.2f, (float)-tt / 2), new(0.2f, (float)tt / 2), new((float)-tl, (float)tt * 0.3f), new((float)-tl, (float)-tt * 0.4f) }, s > 0 ? tw * 0.7 : -tw, s > 0 ? tw : -tw * 0.7, c, 0.01); else t.Extrude(new Vector2[] { new(0.15f, (float)-tt / 2), new(0.15f, (float)tt / 2), new((float)-tl, (float)tt * 0.3f), new((float)-tl, (float)-tt * 0.3f) }, -tw, tw, c, 0.012);
            t.Box(-tl - 0.02, -tl + 0.03, -tw * 2.6, tw * 2.6, -0.24, tt * 0.3, c, 0.008); t.Rod(P(-tl + 0.25, -tw * 2.2, 0.1), P(-tl + 0.25, tw * 2.2, 0.1), 0.014, steel, 6); pl.Trail = t.Build(mat);
            var f = new MeshKit(); var ax = g.GetProperty("axle"); f.Rod(P(0, -pl.Wy, D(ax, "h")), P(0, pl.Wy, D(ax, "h")), D(ax, "w"), c, 12); double bh = pl.H = D(g.GetProperty("barrel"), "h"); f.Box(-0.22, 0.2, -0.2, 0.2, D(ax, "h") - 0.08, bh - 0.14, c, 0.02); pl.Fixed = f.Build(mat);
            var sh = g.GetProperty("shield"); double sx = D(sh, "x"), lean = D(sh, "lean"); var sk = new MeshKit(); var pr = sh.GetProperty("prof").EnumerateArray().Select(e => new Vector2((float)e[0].GetDouble(), (float)e[1].GetDouble())).ToArray(); var tri = Geometry2D.TriangulatePolygon(pr); float hb = pr.Min(e => e.Y), ht = pr.Max(e => e.Y); Vector3 V(Vector2 e, double o) => P(sx - lean * (e.Y - hb) / (ht - hb) * 1.3 + o, e.X, e.Y);
            for (int i = 0; i + 2 < tri.Length; i += 3) { sk.Tri(V(pr[tri[i]], 0.008), V(pr[tri[i + 1]], 0.008), V(pr[tri[i + 2]], 0.008), Vector3.Right, c); sk.Tri(V(pr[tri[i]], -0.008), V(pr[tri[i + 1]], -0.008), V(pr[tri[i + 2]], -0.008), Vector3.Left, c.Darkened(0.15f)); } var mid = V(new Vector2(0, (hb + ht) / 2), 0); for (int i = 0; i < pr.Length; i++) { var a = pr[i]; var b = pr[(i + 1) % pr.Length]; sk.Quad(V(a, 0.008), V(b, 0.008), V(b, -0.008), V(a, -0.008), (V(a, 0) + V(b, 0)) / 2 - mid, c); } pl.Shield = sk.Build(mat);
            var ba = g.GetProperty("barrel"); double x0 = pl.X0 = D(ba, "x0"), len = pl.Len = D(ba, "len"), od = D(ba, "od") / 2, bo = D(ba, "bore") / 2; var cr = ba.GetProperty("cradle"); var bk = new MeshKit(); bk.Box(x0 - 0.22, x0 + 0.1, -od * 1.7, od * 1.7, -od * 1.6, od * 1.5, steel, 0.015); bk.Lathe(P(x0, 0, 0), Vector3.Right, new[] { (od, 0.0), (od * 0.98, len * 0.45), (od * 0.72, len * 0.5), (od * 0.6, len - 0.07), (od * 0.75, len - 0.06), (od * 0.75, len), (bo, len), (bo, len - 0.25), (0.0, len - 0.25) }, 24, c); double c0 = cr[0].GetDouble(), c1 = cr[1].GetDouble(), crr = cr[2].GetDouble(); bk.Rod(P(c0, 0, -od - crr * 0.6), P(c1, 0, -od - crr * 0.6), crr, c, 14); if (id == "de_lefh18") bk.Rod(P(c0 + 0.1, 0, od + crr * 0.7), P(c1 - 0.05, 0, od + crr * 0.7), crr * 0.8, c, 14); pl.Barrel = bk.Build(mat); return pl;
        }
    }

    /// <summary>zweirädrige Protze</summary>
    public static Mesh Limber(bool de) { var k = new MeshKit(); Color c = de ? new(0.070f, 0.077f, 0.083f) : new(0.125f, 0.120f, 0.062f), wood = new(0.17f, 0.105f, 0.055f); k.Box(-0.55, 0.45, -0.55, 0.55, 0.72, 1.18, c, 0.03); k.Rod(P(0.4, 0, 0.62), P(3.4, 0, 0.85), 0.05, wood, 8, 0.04); k.Rod(P(-0.9, 0, 0.6), P(0, 0, 0.62), 0.05, c, 8); k.Rod(P(0, -0.78, 0.6), P(0, 0.78, 0.6), 0.045, c, 8); foreach (int s in new[] { -1, 1 }) { k.Lathe(P(0, s * 0.78, 0.6), new Vector3(0, 0, 1), new[] { (0.52, -0.035), (0.6, -0.04), (0.6, 0.04), (0.52, 0.035), (0.52, -0.035) }, 32, wood); for (int i = 0; i < 12; i++) { float a = Mathf.Tau * i / 12; k.Rod(P(0, s * 0.78, 0.6), P(Math.Cos(a) * 0.53, s * 0.78, 0.6 + Math.Sin(a) * 0.53), 0.026, wood, 5); } } return k.Build(Ground.Mat(0.6f, 0.5f)); }
}
