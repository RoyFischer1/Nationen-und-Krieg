using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>Zeichnet Soldaten, Pferde, Fahrzeuge, Geschütze, Gefallene, Wracks, Fahrspuren und Bodenmarken aus dem Stand der Simulation</summary>
public partial class UnitsView : Node3D
{
    class Fig { public string Clip = "stand"; public float Phase, Blend = 1, Tint, Ox, Oy, Face; public int From; public bool Init; }
    class Veh { public VehicleModel M = null!; public float Rec, Steer, SinceRut, Fire; public double Odo, H; public Transform3D Hatch; }
    class GunV { public GunModel M = null!; public float Rec, Open = 1; public double Odo; public MeshInstance3D? Limber; public VehicleModel? Truck; }
    readonly World w; readonly Ground g; public readonly ManRig Man = new(); readonly HorseRig horse = new(); readonly Dictionary<int, Batch> batches = new(); readonly Dictionary<int, Veh> vehs = new(); readonly Dictionary<int, GunV> guns = new(); readonly Dictionary<Fx, Node3D> wrecks = new(); readonly Batch marks, ruts, holes, trench; readonly Queue<(Transform3D t, float a)> rutQ = new(); bool rutDirty; int workKey = -1; readonly Mesh limberDe = GunModel.Limber(true), limberPl = GunModel.Limber(false); Vector3 cam; readonly Random rnd = new(3);
    public readonly HashSet<int> Selected = new(); public int Hover = -1; public bool Reveal; public List<(double x, double y, double face)>? Ghosts; public List<Vector3> Ghost2 = new();

    public UnitsView(World world, Ground ground)
    {
        w = world; g = ground; var q = new PlaneMesh { Size = new Vector2(2, 2) }; q.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/mark.gdshader") }; AddChild(marks = new Batch(q, true, true, false, 256));
        var rq = new QuadMesh { Size = new Vector2(1, 0.46f), Orientation = PlaneMesh.OrientationEnum.Y }; rq.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/rut.gdshader") }; AddChild(ruts = new Batch(rq, false, true, false, 512)); AddChild(holes = new Batch(Hole(), false, false, true, 64)); AddChild(trench = new Batch(Trench(), false, false, true, 64)); foreach (var d in Sim.Data.All) if (d.Armored || d.Category == "log" && d.Look.Kind == "truck" || d.Look.Kind == "moto") VehiclePlan.Of(d.Id);
    }
    static Mesh Hole() { var k = new MeshKit(); Color d = new(0.025f, 0.02f, 0.015f), m = new(0.155f, 0.11f, 0.065f); const int N = 18; for (int i = 0; i < N; i++) { float a = Mathf.Tau * i / N, b = Mathf.Tau * (i + 1) / N; Vector3 Q(float t, float r, float h) => new(MathF.Cos(t) * r, h * (0.7f + 0.5f * MathF.Cos(t)), MathF.Sin(t) * r); k.Tri(Vector3.Up * 0.045f, new Vector3(MathF.Cos(a) * 0.48f, 0.045f, MathF.Sin(a) * 0.48f), new Vector3(MathF.Cos(b) * 0.48f, 0.045f, MathF.Sin(b) * 0.48f), Vector3.Up, d); var r = new[] { (0.46f, 0.05f), (0.68f, 0.30f), (0.95f, 0.22f), (1.35f, -0.08f) }; for (int s = 0; s < 3; s++) k.Quad(Q(a, r[s].Item1, r[s].Item2), Q(b, r[s].Item1, r[s].Item2), Q(b, r[s + 1].Item1, r[s + 1].Item2), Q(a, r[s + 1].Item1, r[s + 1].Item2), Vector3.Up, m); } return k.Build(Ground.Mat(0.01f, 0)); }
    static Mesh Trench() { var k = new MeshKit(); Color d = new(0.025f, 0.02f, 0.015f), m = new(0.155f, 0.11f, 0.065f); k.Quad(new(-1.55f, 0.045f, -0.42f), new(1.55f, 0.045f, -0.42f), new(1.55f, 0.045f, 0.42f), new(-1.55f, 0.045f, 0.42f), Vector3.Up, d); foreach (int s in new[] { -1, 1 }) k.Extrude(new Vector2[] { new(s * 0.40f, -0.05f), new(s * 0.62f, 0.34f), new(s * 0.9f, 0.27f), new(s * 1.4f, -0.1f) }, -1.6, 1.6, m, 0.05); var o = new MeshKit(); int n = k.Count; k.Transform(0, Transform3D.Identity); return k.Build(Ground.Mat(0.01f, 0)); }

    // ------------------------------------------------------------ Abfragen für Effekte und Bedienung

    public bool Visible_(Unit u) => Reveal || w.Player == null || u.Side == w.Player || u.Visible[(int)w.Player] || w.Phase == "ended"; public bool Shown(Fx f) => Reveal || w.Player == null || f.Side == w.Player || w.Get(f.UnitId) is { } u && Visible_(u);
    public (Vector3 p, Vector3 d)? Muzzle(int id, bool big) { if (vehs.TryGetValue(id, out var v)) { var t = v.M.Gun.GlobalTransform; var d = t.Basis.X.Normalized(); return (t.Origin + d * (v.M.Plan.MuzzleX - v.M.Plan.GunPos.X - (v.M.Plan.HasTurret ? 0 : 0)), d); } if (guns.TryGetValue(id, out var u)) { var t = u.M.Barrel.GlobalTransform; var d = t.Basis.X.Normalized(); return (t.Origin + d * u.M.Muzzle, d); } return null; }
    public void Kick(int id, float k) { if (vehs.TryGetValue(id, out var v)) { v.Rec = 0.22f + k * 0.2f; if (w.Get(id) is { } u) { float rel = Mathf.Wrap((float)(u.Aim - u.Heading), -Mathf.Pi, Mathf.Pi), s = 2.2f / Math.Max(1.6f, v.M.Plan.Half) * k; u.PitchV += 0.5f * s * MathF.Cos(rel); u.RollV -= 0.45f * s * MathF.Sin(rel); } } if (guns.TryGetValue(id, out var gu) && !gu.M.Mortar) gu.Rec = 0.25f + 0.7f * k; }
    public bool IsMortar(int id) => guns.TryGetValue(id, out var u) && u.M.Mortar;
    public Vector3 Pos(Unit u, float a) { float x = (float)(u.PX + (u.X - u.PX) * a), z = (float)(u.PY + (u.Y - u.PY) * a); return new Vector3(x, g.Stand(x, z), z); }

    // ------------------------------------------------------------ Figuren

    int Kind(bool de, bool tanker, string wpn) => (de ? 0 : 1) + (tanker ? 2 : 0) + wpn switch { "Kar98k" or "Kb" => 4, "MG34" => 8, "rkm" => 12, "Ur" => 16, _ => 0 };
    void Fig_(bool de, bool tanker, string wpn, in Transform3D t, int fa, int fb, float bl, float tint)
    {
        bool lo = t.Origin.DistanceSquaredTo(cam) > 55 * 55; int key = Kind(de, tanker, wpn) * 2 + (lo ? 1 : 0); if (!batches.TryGetValue(key, out var b)) AddChild(batches[key] = b = new Batch(Man.Figure(de, tanker, wpn, lo), false, true, true)); b.Add(t, default, fa, fb, bl, tint);
    }
    void Horse_(bool saddle, in Transform3D t, string clip, float phase, float tint) { bool lo = t.Origin.DistanceSquaredTo(cam) > 70 * 70; int key = 1000 + (saddle ? 2 : 0) + (lo ? 1 : 0); if (!batches.TryGetValue(key, out var b)) AddChild(batches[key] = b = new Batch(horse.Horse(saddle, lo), false, true, true)); var c = horse.Clips[clip]; float f = Mathf.PosMod(phase, 1) * c.Count; int i = (int)f % c.Count; b.Add(t, default, c.Start + i, c.Start + (i + 1) % c.Count, f - (int)f, tint); }
    static Transform3D Yaw(Vector3 p, float a, float s = 1) { float c = MathF.Cos(a) * s, n = MathF.Sin(a) * s; return new Transform3D(new Vector3(c, 0, n), Vector3.Up * s, new Vector3(-n, 0, c), p); }
    static string Weapon(Unit u, Soldier s) { if (u.Def.Category == "log") return ""; bool de = u.Side == Nation.DE; if (Men.IsCrew(u)) return u.Def.Look.Kind == "atrifle" && s.Weapon >= 0 ? "Ur" : u.Def.Mobility == "towed" || s.Weapon >= 0 ? "" : de ? "Kar98k" : "Kb"; string n = s.Weapon >= 0 ? u.Def.Weapons[s.Weapon].Name : ""; return n.StartsWith("MG 34") ? "MG34" : n.StartsWith("rkm") ? "rkm" : de ? "Kar98k" : "Kb"; }

    void Soldier_(Unit u, Soldier s, int i, float a, float dt, float sim, GunV? gun)
    {
        var f = (Fig?)s.View; if (f == null) { var r = new Random(s.Id * 7919); s.View = f = new Fig { Tint = (float)r.NextDouble(), Phase = (float)r.NextDouble(), Face = (float)s.Face }; }
        double T = w.Time; float x = (float)(s.PX + (s.X - s.PX) * a), z = (float)(s.PY + (s.Y - s.PY) * a); if (!f.Init && s.PX == 0) { x = (float)s.X; z = (float)s.Y; } f.Init = true; float mv = sim > 0 ? (float)M.Hyp(s.X - s.PX, s.Y - s.PY) * 20 : 0; string mob = u.Def.Mobility; bool de = u.Side == Nation.DE, tanker = u.Def.Category == "log"; string kind = u.Def.Look.Kind;
        float face = (float)s.Face, want0 = 0, wantO = 0; string clip; float sp = mv; int cover = s.Cover; string ck = cover >= 0 ? w.Cover.Points[cover].Kind : ""; float lower = 0; bool crewGun = gun != null && !u.Moving && i < 4 && s.State == SS.Ok && s.Rescue == 0 && !(s.Daze > T || s.Dive > T);
        if (cover >= 0 && w.Cover.Points[cover].House >= 0 && s.State == SS.Ok && M.Hyp(w.Cover.Points[cover].X - s.X, w.Cover.Points[cover].Y - s.Y) < 1.3) return; // im Haus, hinter dem Fenster
        if (s.State is SS.Wounded or SS.Stable) clip = "wounded"; else if (s.HasFly && T < s.FlyT + s.FlyDur) { float k = Mathf.Clamp((float)((T - s.FlyT) / s.FlyDur), 0, 1); x = Mathf.Lerp((float)s.FlyX, (float)s.X, k); z = Mathf.Lerp((float)s.FlyY, (float)s.Y, k); lower = -4 * k * (1 - k) * (0.3f + (float)M.Hyp(s.X - s.FlyX, s.Y - s.FlyY) * 0.18f); clip = "dead1"; }
        else if (s.Daze > T || s.Dive > T) clip = "prone";
        else if (crewGun)
        {
            // feste Plätze am Geschütz
            float am = (float)u.Aim, hd = (float)u.Heading; Vector2 slot; if (kind == "mg") { slot = i switch { 0 => new(-0.78f, 0), 1 => new(-0.5f, 0.85f), 2 => new(-2.2f, -1.2f), _ => new(-2.6f, 1.6f) }; clip = i == 0 ? "proneaim" : i == 1 ? "prone" : u.Alert ? "prone" : "kneel"; hd = am; face = am; } else if (kind == "mortar") { slot = i switch { 0 => new(-0.35f, -0.75f), 1 => new(0.1f, 0.85f), 2 => new(-1.3f, 1.1f), _ => new(-2.4f, -1) }; clip = i < 2 ? "lay" : "crew"; hd = am; face = i == 1 ? am - 1.57f : i == 0 ? am + 0.7f : am; }
            else { slot = i switch { 0 => new(-0.95f, -0.62f), 1 => new(-1.15f, 0.62f), 2 => new(-2.1f, 1.15f), _ => new(-2.7f, -1.3f) }; clip = i < 2 ? "lay" : "crew"; face = am; }
            if (u.State == US.Pinned) clip = "prone"; var q = slot.Rotated(hd); want0 = (float)u.X + q.X - x; wantO = (float)u.Y + q.Y - z; if (want0 * want0 + wantO * wantO > 60) { want0 = wantO = 0; clip = "walk"; }
        }
        else if (mv > 0.15f && s.Moving)
        {
            if (s.Crawl) clip = "crawl"; else if (mob == "towed" && !u.Limbered && i < 4) { clip = "push"; var q = (i switch { 0 => new Vector2(-1.1f, -0.75f), 1 => new(-1.1f, 0.75f), 2 => new(-2.1f, -0.5f), _ => new(-2.1f, 0.5f) }).Rotated((float)u.Heading); want0 = (float)u.X + q.X - x; wantO = (float)u.Y + q.Y - z; if (want0 * want0 + wantO * wantO > 60) want0 = wantO = 0; else face = (float)u.Heading; }
            else clip = mv > 2.35f ? "run" : u.Alert && T - u.LastShotAt < 12 ? "sneak" : "walk";
        }
        else if (s.Dig >= 0) clip = "dig"; else if (s.Rescue != 0) clip = "crew"; else if (T - s.ThrowAt < 1.1) clip = "throw"; else if (tanker) clip = "stand";
        else { bool aim = T - s.LastFired < 5 || s.Weapon >= 0 && u.Weapons.Length > s.Weapon && u.Weapons[s.Weapon].Target >= 0 && !u.HoldFire; if (aim) face = T - s.LastFired < 5 ? (float)s.Face : (float)u.Threat; clip = ck == "trench" && !s.Prone ? aim ? "aim" : "stand" : s.Prone ? aim ? "proneaim" : "prone" : s.Kneel || ck is "wall" or "corner" or "rubble" ? aim ? "kneelaim" : "kneel" : aim ? "aim" : f.Tint > 0.5f ? "ease" : "stand"; if (ck == "trench") lower = clip is "aim" or "stand" ? 0.72f : clip.StartsWith("kneel") ? 0.25f : 0; }
        f.Ox = Mathf.MoveToward(f.Ox, want0, 2.4f * sim); f.Oy = Mathf.MoveToward(f.Oy, wantO, 2.4f * sim); x += f.Ox; z += f.Oy; if (crewGun && (Math.Abs(f.Ox - want0) > 0.3f || Math.Abs(f.Oy - wantO) > 0.3f)) clip = "walk";
        f.Face += Mathf.Wrap(face - f.Face, -Mathf.Pi, Mathf.Pi) * Math.Min(1, sim * 9); var c = Man.Clips[clip];
        // Haltungswechsel: aus dem letzten Bild überblenden
        var pc = Man.Clips[f.Clip]; if (clip != f.Clip) { f.From = pc.Start + (int)(Mathf.PosMod(f.Phase, 1) * pc.Count) % pc.Count; f.Clip = clip; f.Blend = 0; if (clip == "throw") f.Phase = 0; }
        f.Phase += clip switch { "walk" => mv * sim / 1.10f, "run" => mv * sim / 1.95f, "sneak" => mv * sim / 1.10f, "push" => mv * sim / 1.0f, "crawl" => mv * sim / 0.9f, _ => sim / c.Len }; f.Blend = Math.Min(1, f.Blend + sim / (clip is "prone" or "proneaim" or "wounded" ? 0.45f : 0.28f));
        float fr = Mathf.PosMod(f.Phase, 1) * c.Count; int fi = (int)fr % c.Count, fn = c.Count == 1 ? fi : clip == "throw" ? Math.Min(fi + 1, c.Count - 1) : (fi + 1) % c.Count; int A = c.Start + fi, B = c.Start + fn; float bl = fr - (int)fr; if (f.Blend < 1) { B = A; A = f.From; bl = f.Blend * f.Blend * (3 - 2 * f.Blend); }
        Fig_(de, tanker, Weapon(u, s), Yaw(new Vector3(x, g.Stand(x, z) - lower, z), f.Face, 0.97f + 0.06f * f.Tint), A, B, bl, f.Tint);
        if (Selected.Contains(u.Id) || Hover == u.Id) Mark(x, z, 0.5f, 0, Selected.Contains(u.Id) ? Green : Hov(u));
    }
    static readonly Color Green = new(0.45f, 0.95f, 0.35f, 0.75f); Color Hov(Unit u) => w.Player != null && u.Side != w.Player ? new Color(1, 0.25f, 0.18f, 0.7f) : new Color(1, 1, 0.9f, 0.45f);
    void Mark(float x, float z, float s, float kind, Color c, float yaw = 0, float sz = 0) { var n = g.Normal(x, z); var f = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw)); f = (f - n * n.Dot(f)).Normalized(); marks.Add(new Transform3D(new Basis(f * s, n, f.Cross(n) * (sz > 0 ? sz : s)), new Vector3(x, g.Stand(x, z), z)), c, kind); }

    void Pose(string clip, bool de, bool tanker, string wpn, in Transform3D t, float phase, float tint) { var c = Man.Clips[clip]; float f = Mathf.PosMod(phase, 1) * c.Count; int i = (int)f % c.Count; Fig_(de, tanker, wpn, t, c.Start + i, c.Start + (i + 1) % c.Count, f - (int)f, tint); }

    /// <summary>Kavallerie: im Marsch beritten; unter Feuer abgesessen, Pferde bleiben hinter der Gruppe</summary>
    void Rider(Unit u, Soldier s, int i, float a, float sim, float dt)
    {
        var f = (Fig?)s.View; if (f == null) { var r = new Random(s.Id * 7919); s.View = f = new Fig { Tint = (float)r.NextDouble(), Phase = (float)r.NextDouble(), Face = (float)s.Face }; } bool mounted = s.State == SS.Ok && (u.Moving || s.Moving || !u.Alert && w.Time - u.LastFired > 20) && !s.Crawl;
        if (mounted) { float x = (float)(s.PX + (s.X - s.PX) * a), z = (float)(s.PY + (s.Y - s.PY) * a), mv = sim > 0 ? (float)M.Hyp(s.X - s.PX, s.Y - s.PY) * 20 : 0; f.Face += Mathf.Wrap((float)s.Face - f.Face, -Mathf.Pi, Mathf.Pi) * Math.Min(1, sim * 3); string c = mv < 0.3f ? "stand" : mv < 2.4f ? "walk" : mv < 5.2f ? "trot" : "gallop"; f.Phase += c == "stand" ? sim / 6 : mv * sim / (c == "walk" ? 1.55f : c == "trot" ? 2.4f : 3.8f); var t = Yaw(new Vector3(x, g.Stand(x, z), z), f.Face); Horse_(true, t, c, f.Phase, f.Tint); Pose("ride", false, false, Weapon(u, s), t * new Transform3D(Basis.Identity, new Vector3(-0.1f, 1.56f + (c is "trot" or "gallop" ? 0.05f * MathF.Sin(f.Phase * 12.57f) : 0), 0)), c is "trot" or "gallop" ? f.Phase * 2 : 0, f.Tint); if (Selected.Contains(u.Id) || Hover == u.Id) Mark(x, z, 1.1f, 0, Selected.Contains(u.Id) ? Green : Hov(u)); f.Ox = f.Oy = 0; return; }
        Soldier_(u, s, i, a, dt, sim, null); if (s.State == SS.Ok) { float th = (float)u.Threat, x = (float)u.X - MathF.Cos(th) * (20 + i / 5 * 3.2f) - MathF.Sin(th) * (i % 5 - 2) * 2.1f, z = (float)u.Y - MathF.Sin(th) * (20 + i / 5 * 3.2f) + MathF.Cos(th) * (i % 5 - 2) * 2.1f; if (GameMap.Speed[0][w.Map.TerrainAt(x, z)] > 0) Horse_(true, Yaw(new Vector3(x, g.H(x, z), z), th + 0.4f * MathF.Sin(i * 2.3f)), "stand", (float)w.Time / 6 + i * 0.37f, f.Tint); }
    }
    readonly Dictionary<int, VehicleModel> bikes = new(); readonly Dictionary<int, Transform3D> bikeT = new();
    void Bike(Unit u, float a, float sim, float dt, HashSet<int> used)
    {
        var ok = u.Men.Where(Men.Able).ToList(); bool ride = u.Moving;
        for (int b = 0; b * 3 < ok.Count; b++)
        {
            int key = u.Id * 8 + b; used.Add(key); if (!bikes.TryGetValue(key, out var m)) { AddChild(bikes[key] = m = new VehicleModel("de_krad")); } var s = ok[b * 3]; if (ride || !bikeT.ContainsKey(key)) { float x = (float)(s.PX + (s.X - s.PX) * a), z = (float)(s.PY + (s.Y - s.PY) * a); var fg = (Fig)(s.View ??= new Fig { Face = (float)s.Face }); fg.Face += Mathf.Wrap((float)s.Face - fg.Face, -Mathf.Pi, Mathf.Pi) * Math.Min(1, sim * 4); m.Transform = Settle(x, z, fg.Face, 0.7f, 0.5f); m.Roll((float)M.Hyp(s.X - s.PX, s.Y - s.PY) * 20 * sim, (float)M.Hyp(s.X - s.PX, s.Y - s.PY) * 20 * sim); bikeT[key] = m.Transform; }
            if (ride) for (int j = 0; j < 3 && b * 3 + j < ok.Count; j++) { var o = j switch { 0 => new Vector3(-0.2f, 0.93f, -0.3f), 1 => new Vector3(-0.72f, 0.97f, -0.3f), _ => new Vector3(-0.35f, 0.55f, 0.81f) }; Pose(j == 0 ? "steer" : j == 1 ? "ride" : "seat", true, false, Weapon(u, ok[b * 3 + j]) == "MG34" ? "Kar98k" : "Kar98k", m.Transform * new Transform3D(Basis.Identity, o), 0, 0.4f + 0.1f * j); }
        }
        if (!ride) for (int i = 0; i < u.Men.Count; i++) if (u.Men[i].State is not (SS.Dead or SS.Gone)) Soldier_(u, u.Men[i], i, a, dt, sim, null); if (ride) { foreach (var s in u.Men) if (s.State is SS.Wounded or SS.Stable) Soldier_(u, s, 0, a, dt, sim, null); if (Selected.Contains(u.Id) || Hover == u.Id) for (int b = 0; b * 3 < ok.Count; b++) { var o = bikeT[u.Id * 8 + b].Origin; Mark(o.X, o.Z, 1.4f, 0, Selected.Contains(u.Id) ? Green : Hov(u)); } }
    }

    // ------------------------------------------------------------ Fahrzeuge und Geschütze

    Transform3D Settle(float x, float z, float h, float lx, float ly)
    {
        Vector2 f = Vector2.FromAngle(h), r = new(-f.Y, f.X), p = new(x, z); float S(float i, float j) { var q = p + f * lx * i + r * ly * j; return g.Stand(q.X, q.Y); } float a = S(1, -1), b = S(1, 1), c = S(-1, -1), d = S(-1, 1);
        var fw = new Vector3(f.X * 2 * lx, (a + b - c - d) / 2, f.Y * 2 * lx).Normalized(); var rt = new Vector3(r.X * 2 * ly, (b + d - a - c) / 2, r.Y * 2 * ly).Normalized(); var up = rt.Cross(fw).Normalized(); rt = fw.Cross(up); return new Transform3D(fw, up, rt, new Vector3(x, (a + b + c + d) / 4, z));
    }
    static float Lerp(double p, double c, float a) => (float)(p + M.AngleDiff(c, p) * a);
    void Vehicle(Unit u, float a, float sim, float dt)
    {
        if (!vehs.TryGetValue(u.Id, out var v)) { vehs[u.Id] = v = new Veh { M = new VehicleModel(u.Def.Id), Odo = u.Odo, H = u.Heading }; AddChild(v.M); } var m = v.M; var pl = m.Plan; var p = Pos(u, a); float h = Lerp(u.PH, u.Heading, a); m.Visible = true; m.Transform = Settle(p.X, p.Z, h, pl.Half * 0.6f, pl.HalfTrack);
        m.Body.Rotation = new Vector3((float)u.Roll, 0, (float)u.Pitch); m.Turret.Rotation = new Vector3(0, -Mathf.Wrap(Lerp(u.PAim, u.Aim, a) - h, -Mathf.Pi, Mathf.Pi), 0); if (!pl.HasTurret) m.Turret.Rotation = Vector3.Zero; v.Rec = Math.Max(0, v.Rec - dt * 0.55f); m.Slide.Position = new Vector3(-v.Rec * (pl.HasTurret ? 0.6f : 0.15f), 0, 0);
        float dh = (float)M.AngleDiff(u.Heading, v.H), dOdo = (float)(u.Odo - v.Odo); v.Odo = u.Odo; v.H = u.Heading; if ((dOdo != 0 || dh != 0) && p.DistanceSquaredTo(cam) < 260 * 260) { v.Steer = Mathf.Lerp(v.Steer, Mathf.Clamp(Math.Abs(dOdo) > 1e-4f ? MathF.Atan(dh / dOdo * pl.Half * 1.2f) : 0, -0.55f, 0.55f), 0.15f); m.Roll(dOdo + dh * pl.HalfTrack, dOdo - dh * pl.HalfTrack, v.Steer); }
        if (u.V > 0.3 && !u.Lorry_()) g.Fell(p.X, p.Z, h, pl.Half + 0.1f, pl.Wide, null); v.SinceRut += Math.Abs(dOdo) + Math.Abs(dh) * 0.8f; if (v.SinceRut > 0.42f) { v.SinceRut = 0; Rut(p.X, p.Z, h, pl.Half * 0.55f, pl.HalfTrack, pl.Tracked ? 0.36f : 0.22f); }
        // Kommandant im offenen Luk
        if (u.Armored && u.Unbuttoned && !u.CmdrLost && p.DistanceSquaredTo(cam) < 200 * 200) { var t = (pl.HasTurret ? m.Turret.GlobalTransform : m.Body.GlobalTransform) * new Transform3D(Basis.Identity, pl.Hatch + new Vector3(0, pl.OpenTop ? -1.02f : -1.13f, 0)); Pose("hatch", u.Side == Nation.DE, true, "", t, (float)w.Time / 6 + u.Id * 0.37f, 0.5f); if (pl.OpenTop) Pose("hatch", true, true, "", t * new Transform3D(Basis.Identity, new Vector3(0.1f, -0.05f, -0.4f)), (float)w.Time / 7, 0.6f); }
        if (Selected.Contains(u.Id) || Hover == u.Id) Mark(p.X, p.Z, pl.Half + 0.9f, 0, Selected.Contains(u.Id) ? Green : Hov(u), h, pl.Wide + 1.1f);
    }
    void Rut(float x, float z, float h, float back, float half, float width)
    {
        if (g.Flow.Near(x, z) && g.Flow.On(x, z, 1) != null) return; Vector2 f = Vector2.FromAngle(h), r = new(-f.Y, f.X); foreach (int s in new[] { -1, 1 }) { var q = new Vector2(x, z) - f * back + r * s * half; var n = g.Normal(q.X, q.Y); var fw = new Vector3(f.X, 0, f.Y); var rt = fw.Cross(n).Normalized(); fw = n.Cross(rt); rutQ.Enqueue((new Transform3D(rt * width, n, -fw, g.At(q.X, q.Y) + n * 0.035f), g.RoadDist(q.X, q.Y) < 3 ? 0.45f : 1)); if (rutQ.Count > 9000) rutQ.Dequeue(); } rutDirty = true;
    }
    GunV Gun(Unit u, float a, float sim, float dt)
    {
        if (!guns.TryGetValue(u.Id, out var v)) { guns[u.Id] = v = new GunV { M = new GunModel(u.Def.Id), Odo = u.Odo }; AddChild(v.M); } var m = v.M; bool towed = u.Def.Mobility == "towed"; var p = Pos(u, a); v.Rec = Math.Max(0, v.Rec - dt * (v.Rec > 0.4f ? 2.5f : 0.7f)); float dOdo = (float)(u.Odo - v.Odo); v.Odo = u.Odo;
        if (!towed) { bool up = !u.Moving && u.Men.Any(Men.Able); m.Visible = up; if (up) { float am = Lerp(u.PAim, u.Def.Drive.Arc != null ? u.Aim : u.Threat, a); if (u.Def.Drive.Arc == null) u.Aim = u.Threat; m.Transform = Settle(p.X, p.Z, am, 0.35f, 0.3f); float el = m.Mortar ? Mathf.Clamp((float)u.AimEl, 0.85f, 1.45f) : 0.02f; if (m.Mortar && u.AimEl < 0.5) el = 1.05f; m.Set(0, el, v.Rec * (m.Mortar ? 0 : 0.05f), 1, 0); } return v; }
        float h = Lerp(u.PH, u.Heading, a); bool lim = u.Limbered; v.Open = Mathf.MoveToward(v.Open, lim || u.Moving || u.Limbering && u.LimberLeft > 0 ? 0 : 1, sim * 0.5f); m.Visible = true;
        if (lim)
        {
            // Rohr nach hinten, Holme am Haken; davor Protze mit Gespann oder Lastwagen
            float L = m.TrailLen + 0.3f; m.Transform = Settle(p.X, p.Z, h + Mathf.Pi, 0.5f, 0.6f); m.Set(0, 0.03f, 0, 0, -dOdo); var f = new Vector2(MathF.Cos(h), MathF.Sin(h)); bool de = u.Side == Nation.DE; string team = u.Def.Drive.Team ?? "horse2";
            if (team == "truck") { v.Truck ??= Attach(new VehicleModel(de ? "de_lkw" : "pl_lkw")); var q = new Vector2(p.X, p.Z) + f * (L + 2.9f); v.Truck.Visible = true; v.Truck.Transform = Settle(q.X, q.Y, h, 1.7f, 0.8f); v.Truck.Roll(dOdo, dOdo); }
            else { v.Limber ??= Attach(new MeshInstance3D { Mesh = de ? limberDe : limberPl }); v.Limber.Visible = true; var q = new Vector2(p.X, p.Z) + f * (L + 0.8f); v.Limber.Transform = Settle(q.X, q.Y, h, 0.5f, 0.7f); int pairs = team == "horse6" ? 3 : 1; float mv = sim > 0 ? (float)u.V : 0; string c = mv < 0.3f ? "stand" : mv < 2.4f ? "walk" : "trot"; var r = new Vector2(-f.Y, f.X); for (int i = 0; i < pairs * 2; i++) { var o = q + f * (2.6f + i / 2 * 2.9f) + r * (i % 2 == 0 ? -0.55f : 0.55f); float ph = (float)u.Odo / (c == "walk" ? 1.55f : 2.4f) + i * 0.31f + (c == "stand" ? (float)w.Time / 6 : 0); var t = Yaw(new Vector3(o.X, g.Stand(o.X, o.Y), o.Y), h); Horse_(false, t, c, ph, 0.3f + 0.12f * i); if (i % 2 == 0) Pose("ride", de, false, "", t * new Transform3D(Basis.Identity, new Vector3(-0.1f, 1.5f, 0)), 0, 0.5f); } }
        }
        else { if (v.Truck != null) v.Truck.Visible = false; if (v.Limber != null) v.Limber.Visible = false; m.Transform = Settle(p.X, p.Z, h, 0.5f, 0.6f); m.Set(Mathf.Clamp(Mathf.Wrap(Lerp(u.PAim, u.Aim, a) - h, -Mathf.Pi, Mathf.Pi), -0.6f, 0.6f), Math.Max(0.03f, (float)u.AimEl), v.Rec, v.Open, dOdo); }
        if (Selected.Contains(u.Id) || Hover == u.Id) Mark(p.X, p.Z, 2.4f, 0, Selected.Contains(u.Id) ? Green : Hov(u)); return v;
    }
    T Attach<T>(T n) where T : Node { AddChild(n); return n; }

    /// <summary>Staub und Auspuff, vom Teilchensystem 20-mal je Sekunde abgefragt</summary>
    public void Dust(Effects e, Vector3 cp)
    {
        foreach (var (id, v) in vehs) { var u = w.Get(id); if (u == null || !v.M.Visible || v.M.Position.DistanceSquaredTo(cp) > 220 * 220) continue; var pl = v.M.Plan; float k = Mathf.Clamp((float)u.V / 5, 0, 1); if (u.V > 0.5 && rnd.NextDouble() < 0.25 + k * 0.6) e.Trail(v.M.Transform * new Vector3(-pl.Half * 0.85f, 0.25f, (rnd.Next(2) * 2 - 1) * pl.HalfTrack), k, false); if (u.Def.Speed > 0 && rnd.NextDouble() < 0.10 + Math.Max(0, u.Acc) * 0.9) e.Trail(v.M.Transform * new Vector3(pl.Rear - 0.15f, 0.7f, 0), (float)Math.Max(0, u.Acc), true); }
        foreach (var (k, m) in bikes) if (w.Get(k / 8) is { Moving: true } && rnd.NextDouble() < 0.3 && m.Visible) e.Trail(m.Position + Vector3.Up * 0.2f, 0.3f, false);
    }

    // ------------------------------------------------------------ Bild

    readonly HashSet<int> bikesUsed = new();
    public void Update(Vector3 camera, float a, float dt, float sim)
    {
        cam = camera; foreach (var b in batches.Values) b.Clear(); marks.Clear(); bikesUsed.Clear();
        foreach (var u in w.Units)
        {
            if (u.Dead) continue; if (u.PX == 0 && u.PY == 0) { u.PX = u.X; u.PY = u.Y; u.PH = u.Heading; u.PAim = u.Aim; foreach (var s in u.Men) { s.PX = s.X; s.PY = s.Y; } } bool show = Visible_(u);
            if (!show) { if (vehs.TryGetValue(u.Id, out var v0)) v0.M.Visible = false; if (guns.TryGetValue(u.Id, out var g0)) { g0.M.Visible = false; if (g0.Truck != null) g0.Truck.Visible = false; if (g0.Limber != null) g0.Limber.Visible = false; } continue; }
            if (Collide.IsVehicle(u)) { Vehicle(u, a, sim, dt); continue; } if (u.Def.Look.Kind == "moto") { Bike(u, a, sim, dt, bikesUsed); continue; } GunV? gv = Men.IsCrew(u) && u.Def.Look.Kind != "atrifle" ? Gun(u, a, sim, dt) : null;
            for (int i = 0; i < u.Men.Count; i++) { var s = u.Men[i]; if (s.State is SS.Dead or SS.Gone) continue; if (u.Def.Mobility == "horse") Rider(u, s, i, a, sim, dt); else Soldier_(u, s, i, a, dt, sim, gv); }
        }
        foreach (int id in vehs.Keys.Where(id => w.Get(id) == null).ToList()) { if (!wreckIds.Contains(id)) vehs[id].M.QueueFree(); vehs.Remove(id); } foreach (int id in guns.Keys.Where(id => w.Get(id) == null).ToList()) { var v = guns[id]; if (v.M.Mortar || w.Player == null || v.M.Visible) { } v.Truck?.QueueFree(); v.Limber?.QueueFree(); guns.Remove(id); }
        foreach (var (k, m) in bikes.ToList()) { bool gone = w.Get(k / 8) == null; if (gone) { m.QueueFree(); bikes.Remove(k); } else m.Visible = bikesUsed.Contains(k); }
        foreach (var f in w.FxList) if (f.Kind == "body") { int hsh = (int)(f.X0 * 131 + f.Y0 * 71); var c = Man.Clips["dead" + Math.Abs(hsh) % 3]; bool de = f.Side == Nation.DE, log = f.DefId is "de_besatzung" or "pl_zaloga"; float x = (float)f.X0, z = (float)f.Y0; var n = g.Normal(x, z); var fw = new Vector3(MathF.Cos((float)f.Heading), 0, MathF.Sin((float)f.Heading)); fw = (fw - n * n.Dot(fw)).Normalized(); Fig_(de, log, log ? "" : de ? "Kar98k" : "Kb", new Transform3D(new Basis(fw, n, fw.Cross(n)), new Vector3(x, g.Stand(x, z) - 0.02f, z)), c.Start, c.Start, 0, (Math.Abs(hsh) % 10) / 10f); if (new Vector2(x - cam.X, z - cam.Z).LengthSquared() < 60 * 60) Mark(x, z, 0.55f, 3, new Color(0.11f, 0.012f, 0.01f, 0.55f)); }
        Overlay(); foreach (var b in batches.Values) b.Push(); marks.Push(); if (rutDirty) { rutDirty = false; ruts.Clear(); foreach (var (t, al) in rutQ) ruts.Add(t, default, al); ruts.Push(); }
        int wk = w.Works.Count * 1000 + w.Works.Sum(x => (int)(x.Progress * 5)); if (wk != workKey) { workKey = wk; holes.Clear(); trench.Clear(); foreach (var q in w.Works) { if (q.Progress < 0.05) continue; float s = 0.35f + 0.65f * (float)q.Progress, x = (float)q.X, z = (float)q.Y; var n = g.Normal(x, z); var fw = new Vector3(MathF.Cos((float)q.A), 0, MathF.Sin((float)q.A)); fw = (fw - n * n.Dot(fw)).Normalized(); var rt = fw.Cross(n); if (q.Trench) trench.Add(new Transform3D(new Basis(fw, n * s, rt * s), g.At(x, z))); else holes.Add(new Transform3D(new Basis(fw * s, n * s, rt * s), g.At(x, z))); } holes.Push(); trench.Push(); }
        Wrecks();
    }
    readonly HashSet<int> wreckIds = new(); static StandardMaterial3D? burnt;
    void Wrecks()
    {
        foreach (var f in w.FxList) if (f.Kind == "wreck" && f.DefId != null && !wrecks.ContainsKey(f))
        {
            VehicleModel m; if (vehs.TryGetValue(f.UnitId, out var v)) { m = v.M; vehs.Remove(f.UnitId); } else { m = new VehicleModel(f.DefId); AddChild(m); } m.Transform = Settle((float)f.X0, (float)f.Y0, (float)f.Heading, m.Plan.Half * 0.6f, m.Plan.HalfTrack); m.Position += Vector3.Down * 0.06f; m.Visible = true; wrecks[f] = m; burnt ??= new StandardMaterial3D { VertexColorUseAsAlbedo = true, AlbedoColor = new Color(0.34f, 0.27f, 0.23f), Roughness = 1 }; foreach (var n in m.FindChildren("*", "GeometryInstance3D", true, false)) ((GeometryInstance3D)n).MaterialOverride = burnt; int s = f.UnitId % 4; m.Turret.Rotation += new Vector3(0, s * 0.7f - 1, 0); if (s == 1) { m.Turret.Position += new Vector3(-0.25f, 0.05f, 0.35f); m.Turret.Rotation += new Vector3(0.14f, 0, 0.08f); } m.Gun.Rotation = new Vector3(0, 0, -0.12f);
        }
    }

    static readonly Color Route = new(0.95f, 0.9f, 0.55f, 0.55f), GhostC = new(0.5f, 0.85f, 1f, 0.8f), Goal = new(0.55f, 0.95f, 0.45f, 0.75f), Attack = new(1, 0.3f, 0.2f, 0.8f);
    public bool ShowRoutes = true;
    void Overlay()
    {
        if (Ghosts != null) foreach (var (x, y, face) in Ghosts) Mark((float)x, (float)y, 0.55f, 1, GhostC, (float)face); if (!ShowRoutes) return;
        foreach (int id in Selected)
        {
            var u = w.Get(id); if (u == null || Selected.Count > 24) continue; var pts = new List<Vector2> { new((float)u.X, (float)u.Y) }; foreach (var p in u.Path) pts.Add(new((float)p.X, (float)p.Y)); foreach (var q in u.Queue) pts.Add(new((float)q.X, (float)q.Y));
            for (int i = 0; i + 1 < pts.Count; i++) { float L = pts[i].DistanceTo(pts[i + 1]); for (float d = 3; d < L; d += 5) { var p = pts[i].Lerp(pts[i + 1], d / L); Mark(p.X, p.Y, 0.18f, 2, Route); } } if (pts.Count > 1) { var e = pts[^1]; double fc = u.Queue.Count > 0 ? u.Queue[^1].Face ?? double.NaN : u.Face ?? double.NaN; Mark(e.X, e.Y, 1.1f, double.IsNaN(fc) ? 0 : 1, Goal, double.IsNaN(fc) ? 0 : (float)fc); } if (u.Order == OT.Attack && w.Get(u.OrderTarget) is { } t && Visible_(t)) Mark((float)t.X, (float)t.Y, 2.2f, 0, Attack); if (u.Order == OT.Fire) Mark((float)u.OrderX, (float)u.OrderY, 4, 0, Attack);
        }
    }
    public void GrassToggle(Ground gr) => gr.GrassOn = !gr.GrassOn;
    public void MarkAt(float x, float z, float s, float kind, Color c, float yaw = 0, float sz = 0) => Mark(x, z, s, kind, c, yaw, sz);
}
static class UnitExt { public static bool Lorry_(this Unit u) => u.Lorry != null; }
