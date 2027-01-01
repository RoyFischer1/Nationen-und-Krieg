using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using NationenUndKrieg.Sim;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

/// <summary>Geschütz, Granatwerfer oder MG-Lafette aus vehiclegeo.json</summary>
public partial class GunModel : Node3D
{
    class Plan { public Mesh Fixed = null!, Barrel = null!; public Mesh? Cradle, Zusatz, Deko, Zwei, Axle, Trail, Wheel, Shield, Side; public bool Cross; public double Leg, Schelle, Bein; public double H, X0, Wy, Wr, Len, TrailX, TrailLen, Spread; public bool Split, Mortar; }
    static readonly Dictionary<string, Plan> plans = new(); readonly Plan p; public readonly Node3D Mount = new(), Barrel = new(), Slide = new(); readonly Node3D up = new(); readonly List<Node3D> trails = new(), wheels = new(), legs = new(); readonly Node3D? axles; float roll, open = 1; readonly Node3D? deko, zwei; /** Munition neben dem Geschütz zeigen, sobald es in Stellung ist */ public bool Beiwerk; public float Muzzle => (float)(p.X0 + p.Len); public float Height => (float)p.H; public float TrailLen => (float)p.TrailLen; public bool Mortar => p.Mortar;

    public GunModel(string id, string? form = null)
    {
        if (!plans.TryGetValue(id, out p!)) plans[id] = p = Hole(id, form); AddChild(up); up.AddChild(new MeshInstance3D { Mesh = p.Fixed }); up.AddChild(Mount); if (p.Shield != null) Mount.AddChild(new MeshInstance3D { Mesh = p.Shield }); Barrel.Position = P(0, 0, p.H); Mount.AddChild(Barrel); Barrel.AddChild(Slide); Slide.AddChild(new MeshInstance3D { Mesh = p.Barrel }); if (p.Cradle != null) Barrel.AddChild(new MeshInstance3D { Mesh = p.Cradle }); if (p.Zusatz != null) Barrel.AddChild(new MeshInstance3D { Mesh = p.Zusatz }); if (p.Zwei != null) Mount.AddChild(zwei = new MeshInstance3D { Mesh = p.Zwei }); if (p.Deko != null) AddChild(deko = new MeshInstance3D { Mesh = p.Deko, Visible = false });
        if (p.Cross) foreach (int s in new[] { -1, 1 }) { var n = new Node3D { Position = P(0, s * 0.22, p.Wr * 0.42), Rotation = new Vector3(0, s > 0 ? 0 : Mathf.Pi, 0) }; n.AddChild(new MeshInstance3D { Mesh = p.Side }); up.AddChild(n); legs.Add(n); }
        if (p.Trail != null) foreach (int s in p.Split ? new[] { -1, 1 } : new[] { 0 }) { var n = new MeshInstance3D { Mesh = p.Trail, Position = P(p.TrailX, s * 0.16, p.Wr) }; n.SetMeta("s", s); AddChild(n); trails.Add(n); }
        if (p.Wheel != null) foreach (double wx in p.Cross ? new[] { -p.TrailLen * 0.72, p.TrailLen * 0.72 } : new[] { 0.0 }) foreach (int s in new[] { -1, 1 }) { var n = new MeshInstance3D { Mesh = p.Wheel, Position = P(wx, s * p.Wy, p.Wr) }; AddChild(n); wheels.Add(n); } if (p.Axle != null) AddChild(axles = new MeshInstance3D { Mesh = p.Axle }); Set(0, 0.05f, 0, 1, 0);
        Tarnung.Anlegen(this, Tarnung.Geschuetz(id), 2.2f);
    }
    /// <summary>nach dem Verlust der Bedienung: Kisten und Hülsen verschwinden</summary>
    public void OhneBeilage() { Beiwerk = false; if (deko != null) deko.Visible = false; }
    /// <summary>Beilagen fest an einen Platz der Karte legen; null = beim Geschütz</summary>
    public void Ablage(Transform3D? welt) { if (deko == null) return; deko.TopLevel = welt != null; if (welt is { } t) deko.GlobalTransform = t; else deko.Transform = Transform3D.Identity; }
    /// <summary>yaw = Seite gegen die Lafette, el = Erhöhung, spread = Holme 0 zu, 1 gespreizt, rec = Rücklauf in m</summary>
    public void Set(float yaw, float el, float rec, float spread, float dist, float lift = 0)
    {
        Mount.Rotation = new Vector3(0, -yaw, 0); Barrel.Rotation = new Vector3(0, 0, el); if (zwei != null) { float h = (float)(p.H + p.Schelle * Math.Sin(el)); zwei.Position = P(p.Schelle * Math.Cos(el), 0, h); zwei.Rotation = new Vector3(0, 0, MathF.Acos(Math.Clamp(h / (float)p.Bein, 0.2f, 1))); } Slide.Position = new Vector3(-rec, 0, 0); open = spread; roll += dist; if (deko != null) deko.Visible = Beiwerk && spread > 0.98f && lift <= 0; if (p.Cross) { bool tow = spread < 0.5f; up.Position = new Vector3(0, (1 - spread) * (float)p.Wr * 0.75f, 0); foreach (var w in wheels) w.Visible = tow; if (axles != null) axles.Visible = tow; foreach (var l in legs) l.Rotation = new Vector3(-(1 - spread) * 1.45f, l.Rotation.Y, 0); } foreach (var w in wheels) w.Rotation = new Vector3(0, 0, -roll / (float)p.Wr);
        // Holme liegen mit dem Sporn am Boden (abgeprotzt) oder waagrecht am Haken
        foreach (var t in trails) { int s = (int)t.GetMeta("s"); float a = s * (float)Math.Asin(Math.Min(0.9, p.Spread / Math.Max(1, p.TrailLen))) * open, d = (float)Math.Asin(Math.Min(0.6, (p.Wr - 0.1) / Math.Max(1, p.TrailLen))) * (open > 0.02f ? 1 : 0.15f); if (lift > 0) d = Mathf.Lerp(d, -(float)Math.Asin(Math.Clamp((0.60 - p.Wr) / Math.Max(1, p.TrailLen), -0.5, 0.5)), lift); t.Rotation = new Vector3(0, a, d); }
    }

    static double D(JsonElement e, string k, double def = 0) => e.TryGetProperty(k, out var q) && q.ValueKind == JsonValueKind.Number ? q.GetDouble() : def;
    static Plan Make(string id, string farbe)
    {
        bool de = id.StartsWith("de_"); var (cr_, cg_, cb_) = Armies.Paint(farbe); Color c = new(cr_, cg_, cb_), dark = new(0.026f, 0.026f, 0.028f, 0.5f), steel = new(0.10f, 0.095f, 0.09f, 0.5f), rub = new(0.028f, 0.027f, 0.026f), wood = new(0.17f, 0.105f, 0.055f); var mat = Ground.Mat(0.5f, 0.55f); var pl = new Plan();
        if (id is "su_maxim" or "su_dschk")
        {
            // Maxim M1910 auf der Räderlafette von Sokolow, DSchK 38 auf der Lafette von Kolesnikow: zwei Räder, Bügel nach hinten, Schutzschild
            bool dk = id == "su_dschk"; var f = new MeshKit(); double rr = dk ? 0.29 : 0.205, wy = dk ? 0.33 : 0.25, ax = 0.04; pl.H = dk ? 0.50 : 0.385; Color brass = new(0.3f, 0.2f, 0.07f, 0.5f), band = new(0.17f, 0.15f, 0.10f);
            foreach (int e in new[] { -1, 1 })
            {
                var m = P(ax, e * wy, rr); var ach = new Vector3(0, 0, 1);
                if (dk) { f.Lathe(m, ach, new[] { (rr - 0.035, -0.022), (rr, -0.022), (rr, 0.022), (rr - 0.035, 0.022), (rr - 0.035, -0.022) }, 30, c); for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; f.Rod(m, P(ax + Math.Cos(a) * (rr - 0.02), e * wy, rr + Math.Sin(a) * (rr - 0.02)), 0.013, c, 6); } }
                else { f.Lathe(m, ach, new[] { (rr - 0.022, -0.020), (rr, -0.020), (rr, 0.020), (rr - 0.022, 0.020), (rr - 0.022, -0.020) }, 28, c); for (int i = 0; i < 6; i++) { double a = i * Math.PI / 3 + 0.3; f.Extrude(new Vector2[] { new((float)(ax + Math.Cos(a - 0.16) * 0.05), (float)(rr + Math.Sin(a - 0.16) * 0.05)), new((float)(ax + Math.Cos(a - 0.10) * (rr - 0.015)), (float)(rr + Math.Sin(a - 0.10) * (rr - 0.015))), new((float)(ax + Math.Cos(a + 0.10) * (rr - 0.015)), (float)(rr + Math.Sin(a + 0.10) * (rr - 0.015))), new((float)(ax + Math.Cos(a + 0.16) * 0.05), (float)(rr + Math.Sin(a + 0.16) * 0.05)) }, e * wy - 0.006, e * wy + 0.006, c, 0.003); } }
                f.Lathe(m, ach, new[] { (0.0, -0.034), (0.044, -0.034), (0.044, 0.034), (0.0, 0.034) }, 14, c.Darkened(0.1f));
                // Holme des Bügels, hinten mit Querstück und Sporn verbunden
                double tl = dk ? -1.20 : -0.86, ty = dk ? 0.16 : 0.12; f.Rod(P(ax, e * 0.13, rr), P(tl + 0.16, e * ty, 0.13), dk ? 0.024 : 0.018, c, 10); f.Rod(P(tl + 0.16, e * ty, 0.13), P(tl, e * 0.05, 0.045), dk ? 0.022 : 0.017, c, 10); if (!dk) f.Rod(P(-0.10, e * 0.055, 0.235), P(0.20, e * 0.055, 0.235), 0.012, c, 8);
            }
            f.Rod(P(ax, -wy, rr), P(ax, wy, rr), 0.022, c, 12); { double tl = dk ? -1.20 : -0.86; f.Rod(P(tl, -0.07, 0.045), P(tl, 0.07, 0.045), 0.020, c, 10); f.Box(tl - 0.03, tl + 0.03, -0.05, 0.05, 0, 0.05, c.Darkened(0.1f), 0.006); }
            f.Box(-0.20, 0.14, -0.085, 0.085, rr + 0.02, rr + 0.055, c, 0.010); f.Lathe(P(-0.02, 0, rr + 0.055), Vector3.Up, new[] { (0.10, 0.0), (0.10, 0.02), (0.0, 0.02) }, 22, c.Darkened(0.12f)); f.Rod(P(-0.02, 0, rr + 0.06), P(-0.02, 0, pl.H - 0.05), 0.035, c, 14); f.Rod(P(-0.22, 0, rr + 0.05), P(-0.20, 0, pl.H - 0.03), 0.013, steel, 8); f.Lathe(P(-0.21, 0, rr + 0.10), Vector3.Up, new[] { (0.030, -0.006), (0.045, -0.006), (0.045, 0.006), (0.030, 0.006), (0.030, -0.006) }, 16, steel);
            Kasten(f, -0.10, 0.18, 0.40, 0.52, 0.19, c.Darkened(0.06f), !dk); Gurt(f, 0.455, 0.20, 0.07, pl.H, dk ? 0.0125 : 0.0066, dk ? 0.150 : 0.082, !dk); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 5; i++) Schraube(f, P(-0.17 + i * 0.07, e * 0.072, rr + 0.055), Vector3.Up, 0.007f, steel); pl.Fixed = Fertig(f, mat, 0.018f, 0.20f);
            var b = new MeshKit(); double sx = dk ? 0.16 : 0.13, sw = dk ? 0.36 : 0.255, z0 = dk ? -0.24 : -0.20, z1 = dk ? 0.34 : 0.215; foreach (int e in new[] { -1, 1 }) b.Box(sx, sx + 0.009, e > 0 ? 0.062 : -sw, e > 0 ? sw : -0.062, z0, z1, c, 0.004); b.Box(sx, sx + 0.009, -0.063, 0.063, 0.085, z1 - (dk ? 0.0 : 0.0), c, 0.003); b.Box(sx, sx + 0.009, -0.063, 0.063, z0, -0.070, c, 0.003); foreach (int e in new[] { -1, 1 }) { foreach (double h in new[] { z0 + 0.025, z1 - 0.025 }) for (int i = 0; i < 4; i++) Niete(b, P(sx + 0.009, e * (0.075 + (sw - 0.10) * i / 3.0), h), Vector3.Right, 0.007f, c); for (int i = 0; i < 4; i++) Niete(b, P(sx + 0.009, e * (sw - 0.022), z0 + 0.07 + (z1 - z0 - 0.14) * i / 3.0), Vector3.Right, 0.007f, c); b.Rod(P(sx - 0.004, e * 0.075, z0 + 0.03), P(sx - 0.004, e * 0.075, z1 - 0.03), 0.007, c, 6); }
            if (dk) { MgKasten(b, -0.52, 0.10, 0.045, -0.060, 0.060); b.Rod(P(0.10, 0, 0.0), P(1.00, 0, 0.0), 0.026, dark, 16, 0.022); for (int i = 0; i < 16; i++) b.Rod(P(0.21 + i * 0.026, 0, 0), P(0.222 + i * 0.026, 0, 0), 0.040, dark, 18); b.Rod(P(0.12, 0, -0.050), P(0.86, 0, -0.040), 0.013, dark, 10); b.Lathe(P(1.00, 0, 0), Vector3.Right, new[] { (0.022, 0.0), (0.050, 0.02), (0.050, 0.05), (0.028, 0.065), (0.050, 0.08), (0.046, 0.12), (0.016, 0.125) }, 20, dark); b.Rod(P(0.84, 0, 0.02), P(0.84, 0, 0.085), 0.006, dark, 6); b.Rod(P(-0.08, 0, 0.055), P(0.04, 0, 0.055), 0.075, dark.Lightened(0.01f), 16); Griffe(b, -0.60, 0.060, -0.05, 0.06, -0.52); pl.Len = 1.12; }
            else { MgKasten(b, -0.32, 0.10, 0.037, -0.075, 0.060); b.Rod(P(0.10, 0, 0.0), P(0.69, 0, 0.0), 0.049, c, 22); for (int i = 0; i < 18; i++) b.Rod(P(0.155 + i * 0.029, 0, 0), P(0.168 + i * 0.029, 0, 0), 0.0525, c, 20); b.Rod(P(0.40, 0, 0.045), P(0.40, 0, 0.066), 0.020, c, 12); b.Rod(P(0.69, 0, 0), P(0.75, 0, 0), 0.018, dark, 12, 0.030); Griffe(b, -0.40, 0.045, -0.055, 0.045, -0.32); b.Rod(P(0.62, 0, -0.045), P(0.55, 0.10, -0.33), 0.010, new Color(0.03f, 0.028f, 0.026f), 7); pl.Len = 0.76; }
            pl.Barrel = Fertig(b, Hoch(0.6), 0.012f, 0.12f); return pl;
        }
        if (id is "us_m1917" or "us_m1919" or "us_m2hb")
        {
            // Dreibeine M1917A1, M2 und M3: vorn ein Bein, hinten zwei mit Querschiene
            bool hv = id == "us_m2hb", wa = id == "us_m1917"; var f = new MeshKit(); pl.H = hv ? 0.42 : wa ? 0.42 : 0.33; double k = pl.H - 0.10, qx = -0.50; Color brass = new(0.3f, 0.2f, 0.07f, 0.5f), band = new(0.17f, 0.15f, 0.10f); double rb = hv ? 0.026 : wa ? 0.022 : 0.016;
            Bein(f, P(0.06, 0, k), P(hv ? 0.66 : 0.52, 0, 0.02), rb, c); foreach (int e in new[] { -1, 1 }) { Bein(f, P(-0.02, e * 0.035, k), P(-0.74, e * 0.36, 0.02), rb, c); }
            double qy = 0.035 + (0.36 - 0.035) * (-0.02 - qx) / 0.72, qz = k + (0.02 - k) * (-0.02 - qx) / 0.72; f.Rod(P(qx, -qy, qz), P(qx, qy, qz), 0.012, steel, 10); f.Rod(P(0, 0, k - 0.05), P(0, 0, pl.H - 0.045), wa ? 0.050 : 0.036, c, 18, wa ? 0.040 : 0.030); f.Rod(P(qx, 0.02, qz), P(-0.26, 0, pl.H - 0.04), 0.012, steel, 8); f.Lathe(P(qx + 0.08, 0.016, qz + 0.05), Vector3.Up, new[] { (0.022, -0.006), (0.036, -0.006), (0.036, 0.006), (0.022, 0.006), (0.022, -0.006) }, 16, steel);
            // Patronenkasten M1 aus Holz (M1917) oder Blech, links mit einlaufendem Gurt
            Color kc = wa ? wood : c.Darkened(0.06f); Kasten(f, -0.06, hv ? 0.26 : 0.22, -0.46, -0.34, 0.18, kc, wa); Gurt(f, -0.40, 0.19, -0.06, pl.H + 0.005, hv ? 0.0125 : 0.0062, hv ? 0.138 : 0.084, !hv); f.Lathe(P(0, 0, k - 0.02), Vector3.Up, new[] { (0.030, -0.03), (0.062, -0.025), (0.062, 0.012), (0.040, 0.022) }, 20, c); if (wa) Kanne(f, P(0.56, -0.02, 0.405), 0.62, -0.34, c); pl.Fixed = Fertig(f, mat, 0.018f, 0.20f);
            var b = new MeshKit(); double g0 = hv ? -0.58 : -0.36; MgKasten(b, g0, 0.10, hv ? 0.048 : 0.036, hv ? -0.070 : -0.060, hv ? 0.065 : 0.055);
            if (wa) { b.Rod(P(0.10, 0, 0), P(0.68, 0, 0), 0.043, c, 22); foreach (double x in new[] { 0.115, 0.655 }) b.Rod(P(x, 0, 0), P(x + 0.030, 0, 0), 0.047, c.Darkened(0.12f), 20); b.Rod(P(0.68, 0, 0), P(0.73, 0, 0), 0.013, dark, 12);  pl.Len = 0.73; }
            else if (hv) { b.Rod(P(0.10, 0, 0), P(0.36, 0, 0), 0.036, dark, 18); for (int i = 0; i < 4; i++) foreach (int e in new[] { -1, 1 }) b.Ball(P(0.14 + i * 0.056, e * 0.034, 0.004), new Vector3(0.017f, 0.009f, 0.005f), 8, new Color(0.006f, 0.006f, 0.006f)); b.Rod(P(0.36, 0, 0), P(1.08, 0, 0), 0.021, dark, 16, 0.019); pl.Len = 1.08; }
            else { b.Rod(P(0.10, 0, 0), P(0.61, 0, 0), 0.0235, dark.Lightened(0.012f), 16); for (int r = 0; r < 4; r++) for (int i = 0; i < 8; i++) { double a = r * Math.PI / 2 + i % 2 * Math.PI / 4, x = 0.14 + i * 0.057; Loch(b, x, 0, a, 0.0232, 0.0080); } b.Rod(P(0.61, 0, 0), P(0.67, 0, 0), 0.0125, dark, 12, 0.017); pl.Len = 0.67; }
            if (hv) { Griffe(b, g0 - 0.10, 0.055, -0.060, 0.050, g0); } else b.Extrude(new Vector2[] { new((float)g0, -0.045f), new((float)g0 + 0.035f, -0.045f), new((float)g0 + 0.010f, -0.150f), new((float)g0 - 0.030f, -0.145f) }, -0.014, 0.014, wood, 0.006);
            { double kx = hv ? 1.02 : wa ? 0.66 : 0.10; if (!hv) b.Box(kx - 0.006, kx + 0.006, -0.003, 0.003, wa ? 0.043 : 0.055, wa ? 0.085 : 0.095, steel, 0.001); } if (hv) b.Lathe(P(1.02, 0, 0), Vector3.Right, new[] { (0.020, 0.0), (0.024, 0.002), (0.024, 0.055), (0.0085, 0.060), (0.0085, 0.02), (0.0, 0.02) }, 18, dark); pl.Barrel = Fertig(b, Hoch(0.6), 0.012f, 0.12f); return pl;
        }
        if (id is "de_smg" or "pl_ckm" or "pl_fr_hotch" or "pl_uk_vickers")
        {
            // Dreibein mit MG: Lafette 34, wz. 34, Hotchkiss-Dreibein, Vickers Mk IV
            var f = new MeshKit(); bool m34 = id == "de_smg", hk = id == "pl_fr_hotch"; pl.H = m34 ? 0.42 : 0.40; Color brass = new(0.3f, 0.2f, 0.07f, 0.5f), web = new(0.17f, 0.15f, 0.10f), cl = c.Lightened(0.01f);
            if (m34) { Bein(f, P(0.10, 0, 0.27), P(0.62, 0, 0.01), 0.018, c); foreach (int s in new[] { -1, 1 }) { Bein(f, P(-0.12, s * 0.09, 0.25), P(-0.62, s * 0.36, 0.01), 0.017, c); f.Rod(P(-0.20, s * 0.09, 0.25), P(0.16, s * 0.07, 0.27), 0.012, c, 8); f.Rod(P(-0.16, s * 0.045, 0.35), P(0.20, s * 0.045, 0.35), 0.012, c, 8); } f.Rod(P(-0.14, -0.10, 0.25), P(-0.14, 0.10, 0.25), 0.014, c, 8); f.Rod(P(-0.14, 0, 0.25), P(-0.16, 0, 0.36), 0.020, steel, 10); f.Box(-0.30, -0.18, -0.035, 0.035, 0.23, 0.30, c.Darkened(0.1f), 0.008); foreach (double x in new[] { 0.25, 0.32, 0.39 }) f.Box(x - 0.02, x + 0.02, -0.045, 0.045, 0.32 - (x - 0.1) * 0.52, 0.345 - (x - 0.1) * 0.52, web, 0.008); }
            else { Bein(f, P(0.04, 0, 0.27), P(hk ? 0.55 : 0.62, 0, 0.01), 0.022, c); foreach (int s in new[] { -1, 1 }) { Bein(f, P(-0.03, s * 0.05, 0.27), P(-0.62, s * 0.36, 0.01), 0.021, c); } f.Rod(P(0, 0, 0.22), P(0, 0, 0.33), 0.055, c, 16, 0.045); if (hk) f.Box(-0.72, -0.60, -0.14, 0.14, 0.20, 0.235, wood, 0.012); f.Rod(P(-0.20, 0, 0.20), P(-0.17, 0, 0.34), 0.012, steel, 8); f.Lathe(P(-0.19, 0.0, 0.25), Vector3.Up, new[] { (0.035, -0.006), (0.050, -0.006), (0.050, 0.006), (0.035, 0.006), (0.035, -0.006) }, 16, steel); }
            // Gurtkasten mit einlaufendem Gurt
            Kasten(f, -0.02, 0.26, 0.34, 0.45, 0.17, c.Darkened(0.06f), id == "pl_uk_vickers"); if (!hk) Gurt(f, 0.395, 0.18, 0.05, pl.H, 0.0062, 0.082, !m34); if (!hk && !m34) Kanne(f, P(0.58, 0.03, 0.385), 0.66, 0.34, c); pl.Fixed = Fertig(f, mat, 0.018f, 0.20f);
            var b = new MeshKit(); if (m34) { MgKasten(b, -0.36, 0.10, 0.026, -0.030, 0.036, false); b.Extrude(new Vector2[] { new(-0.58f, -0.075f), new(-0.60f, 0.030f), new(-0.42f, 0.026f), new(-0.36f, 0.022f), new(-0.36f, -0.018f), new(-0.44f, -0.026f) }, -0.020, 0.020, wood, 0.008); b.Extrude(new Vector2[] { new(-0.26f, -0.03f), new(-0.215f, -0.03f), new(-0.245f, -0.125f), new(-0.285f, -0.118f) }, -0.013, 0.013, wood, 0.005); b.Lathe(P(-0.185, 0, -0.052), Quer, new[] { (0.020, -0.004), (0.026, -0.004), (0.026, 0.004), (0.020, 0.004), (0.020, -0.004) }, 16, steel); b.Rod(P(0.10, 0, 0.012), P(0.63, 0, 0.012), 0.024, new Color(0.075f, 0.075f, 0.078f), 14); for (int q = 0; q < 4; q++) for (int i = 0; i < 9; i++) { double a = q * Math.PI / 2 + i % 2 * Math.PI / 4, x = 0.14 + i * 0.053; Loch(b, x, 0.012, a, 0.0236, 0.0085); } b.Rod(P(0.63, 0, 0.012), P(0.67, 0, 0.012), 0.018, dark, 12); b.Rod(P(0.67, 0, 0.012), P(0.75, 0, 0.012), 0.013, dark, 12, 0.022); b.Box(-0.20, -0.06, -0.085, -0.050, 0.03, 0.11, dark, 0.008); b.Rod(P(-0.09, -0.068, 0.085), P(0.0, -0.068, 0.085), 0.017, dark, 12); pl.Len = 0.75; }
            else if (hk) { MgKasten(b, -0.30, 0.12, 0.030, -0.060, 0.050, false); b.Rod(P(0.12, 0, 0.0), P(0.86, 0, 0.0), 0.020, dark, 14, 0.015); for (int i = 0; i < 5; i++) b.Rod(P(0.13 + i * 0.030, 0, 0), P(0.142 + i * 0.030, 0, 0), 0.050, dark, 18); b.Rod(P(0.12, 0, -0.045), P(0.62, 0, -0.035), 0.012, dark, 10); b.Rod(P(0.86, 0, 0), P(0.90, 0, 0), 0.018, dark, 12, 0.024); b.Box(-0.02, 0.05, -0.20, 0.20, 0.005, 0.010, brass, 0.001); for (int i = 0; i < 12; i++) b.Rod(P(-0.02, -0.19 + i * 0.034, 0.014), P(0.06, -0.19 + i * 0.034, 0.014), 0.0060, brass, 6, 0.004); b.Extrude(new Vector2[] { new(-0.24f, -0.05f), new(-0.19f, -0.05f), new(-0.22f, -0.15f), new(-0.27f, -0.14f) }, -0.014, 0.014, wood, 0.006); pl.Len = 0.90; }
            else { bool vk = id == "pl_uk_vickers"; MgKasten(b, -0.34, 0.10, 0.040, -0.075, 0.065); b.Rod(P(0.10, 0, 0.0), P(0.70, 0, 0.0), 0.050, cl, 20); if (vk) for (int i = 0; i < 12; i++) b.Rod(P(0.13 + i * 0.045, 0, 0), P(0.152 + i * 0.045, 0, 0), 0.054, cl, 20); else foreach (double x in new[] { 0.13, 0.40, 0.67 }) b.Rod(P(x - 0.012, 0, 0), P(x + 0.012, 0, 0), 0.055, cl.Darkened(0.12f), 20); b.Rod(P(0.70, 0, 0), P(0.80, 0, 0), 0.018, dark, 12, vk ? 0.036 : 0.028); Griffe(b, -0.41, 0.045, -0.055, 0.055, -0.34); pl.Len = 0.8; }
            pl.Barrel = Fertig(b, Hoch(0.6), 0.012f, 0.12f); return pl;
        }
        var g = VehiclePlan.Geo(id);
        if (g.GetProperty("type").GetString() == "mortar")
        {
            return Moerser(id, g, c, mat);
        }
        return Geschuetz(id, g, c, mat, de);
    }

    /// <summary>zweirädrige Protze</summary>
    public static Mesh Limber(bool de) { var k = new MeshKit(); Color c = de ? new(0.070f, 0.077f, 0.083f) : new(0.125f, 0.120f, 0.062f), wood = new(0.17f, 0.105f, 0.055f); k.Box(-0.55, 0.45, -0.55, 0.55, 0.72, 1.18, c, 0.03); k.Rod(P(0.4, 0, 0.62), P(3.4, 0, 0.85), 0.05, wood, 8, 0.04); k.Rod(P(-0.9, 0, 0.6), P(0, 0, 0.62), 0.05, c, 8); k.Rod(P(0, -0.78, 0.6), P(0, 0.78, 0.6), 0.045, c, 8); foreach (int s in new[] { -1, 1 }) { k.Lathe(P(0, s * 0.78, 0.6), new Vector3(0, 0, 1), new[] { (0.52, -0.035), (0.6, -0.04), (0.6, 0.04), (0.52, 0.035), (0.52, -0.035) }, 32, wood); for (int i = 0; i < 12; i++) { float a = Mathf.Tau * i / 12; k.Rod(P(0, s * 0.78, 0.6), P(Math.Cos(a) * 0.53, s * 0.78, 0.6 + Math.Sin(a) * 0.53), 0.026, wood, 5); } } return k.Build(Ground.Mat(0.6f, 0.5f)); }
}
