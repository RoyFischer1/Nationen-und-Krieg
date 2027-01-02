using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>Zeichnet Soldaten, Pferde, Fahrzeuge, Geschütze, Gefallene, Wracks, Fahrspuren und Bodenmarken aus dem Stand der Simulation</summary>
public partial class UnitsView : Node3D
{
    partial class Fig { public string Lag = ""; public int LagBild, LagVon; public float LagAn; public bool LagKnie; public string Clip = "stand"; public float Lift, Tilt, Phase, Blend = 1, Tint, Ox, Oy, Face; public int From, Gait; public bool Bolt; public float Mv; public bool Init; }
    class Spring { public float Y, V, P, PV, R, RV, Base; public bool Init; }
    /// <summary>Masse auf Federn: hebt und neigt den Aufbau träge gegen das Fahrgestell; k = Härte, d = Dämpfung</summary>
    static void Float(Spring s, float ground, float pitch, float roll, float sim, float k, float d) { if (!s.Init) { s.Init = true; s.Base = ground; s.P = pitch; s.R = roll; } if (sim <= 0) return; int n = Math.Max(1, (int)MathF.Ceiling(sim / 0.012f)); float h = sim / n, g0 = s.Base; for (int i = 0; i < n; i++) { float gy = Mathf.Lerp(g0, ground, (i + 1f) / n), vg = (ground - g0) / Math.Max(sim, 1e-4f); s.V += (-k * s.Y - d * s.V) * h; s.Y += (s.V - vg * 0.55f) * h; s.PV += (k * 1.2f * (pitch - s.P) - d * 1.1f * s.PV) * h; s.P += s.PV * h; s.RV += (k * 1.2f * (roll - s.R) - d * 1.1f * s.RV) * h; s.R += s.RV * h; } s.Base = ground; s.Y = Mathf.Clamp(s.Y, -0.09f, 0.09f); }
    class Veh { public readonly Spring Sp = new(); public VehicleModel M = null!; public float Rec, Rec2, Steer, SinceRut, Fire, Lid, Cmdr, El; public readonly float[] MgRec = new float[8]; public bool LidInit; public double Odo, H; public Transform3D Hatch; public Vector2 Trail; public int TrailId; public bool LidInit2; public float Stand; }
    class GunV { /** Richtung der Lafette am Boden; Platz der abgelegten Munition */ public float Fuss = float.NaN; public Transform3D? Lager; public float Yaw; public GunModel M = null!; public bool Setzt; public float Rec, Lift, Open = 1; public double Odo; }
    class TowV { public Tow? Fuer; public readonly Spring Sp = new(); public MeshInstance3D? Limber; public VehicleModel? Truck, Second; public double Odo2; public float H2; public double Odo; public Transform3D T; public float Steer, V0, Acc; public readonly Transform3D[] Horse = new Transform3D[6]; }
    readonly Dictionary<int, TowV> tows = new();
    readonly World w; readonly Ground g; public readonly ManRig Man = ManRig.Shared; readonly HorseRig horse = new(); readonly Dictionary<int, Batch> batches = new(); readonly Dictionary<int, Veh> vehs = new(); readonly Dictionary<int, GunV> guns = new(); readonly Dictionary<Fx, Node3D> wrecks = new(); readonly Batch marks, ruts, holes, trench; readonly Queue<(Transform3D t, float a)> rutQ = new(); bool rutDirty; int workKey = -1; readonly Mesh limberDe = GunModel.Limber(true), limberPl = GunModel.Limber(false); Vector3 cam; readonly Random rnd = new(3);
    public readonly HashSet<int> Selected = new(); public int Hover = -1; public bool Reveal; public List<(double x, double y, double face)>? Ghosts; public List<Vector3> Ghost2 = new();

    public UnitsView(World world, Ground ground)
    {
        w = world; g = ground; w.Height = (x, y) => g.Stand((float)x, (float)y); var q = new PlaneMesh { Size = new Vector2(2, 2) }; q.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/mark.gdshader") }; AddChild(marks = new Batch(q, true, true, false, 256));
        var rq = new QuadMesh { Size = new Vector2(1, 0.46f), Orientation = PlaneMesh.OrientationEnum.Y }; rq.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/rut.gdshader") }; AddChild(ruts = new Batch(rq, false, true, false, 512)); { var rk = new MeshKit(); rk.Rod(Vector3.Zero, Vector3.Right, 0.013, new Color(0.27f, 0.21f, 0.12f), 5); AddChild(ropes = new Batch(rk.Build(Ground.Mat(0.2f, 0.2f)), false, false, true, 16)); } AddChild(holes = new Batch(Hole(), false, false, true, 64)); AddChild(trench = new Batch(Trench(), false, false, true, 64)); Man.Warm(World.Both.SelectMany(n => w.DefsFor(n)).Where(d => !d.Armored && d.Category != "trans").SelectMany(d => Enumerable.Range(-1, 13).Select(i => KitOf(d, w.Year, i))).Concat(new[] { CrewKit(true), CrewKit(false) })); foreach (var d in Sim.Data.All) if (d.Armored || d.Category == "log" && d.Look.Kind == "truck" || d.Look.Kind == "moto") VehiclePlan.Of(d.Look.Kind == "truck" ? d.Id : d.Model);
    }
    static Mesh Hole() { var k = new MeshKit(); Color d = new(0.025f, 0.02f, 0.015f), m = new(0.155f, 0.11f, 0.065f); const int N = 18; for (int i = 0; i < N; i++) { float a = Mathf.Tau * i / N, b = Mathf.Tau * (i + 1) / N; Vector3 Q(float t, float r, float h) => new(MathF.Cos(t) * r, h * (0.7f + 0.5f * MathF.Cos(t)), MathF.Sin(t) * r); k.Tri(Vector3.Up * 0.045f, new Vector3(MathF.Cos(a) * 0.48f, 0.045f, MathF.Sin(a) * 0.48f), new Vector3(MathF.Cos(b) * 0.48f, 0.045f, MathF.Sin(b) * 0.48f), Vector3.Up, d); var r = new[] { (0.46f, 0.05f), (0.68f, 0.30f), (0.95f, 0.22f), (1.35f, -0.08f) }; for (int s = 0; s < 3; s++) k.Quad(Q(a, r[s].Item1, r[s].Item2), Q(b, r[s].Item1, r[s].Item2), Q(b, r[s + 1].Item1, r[s + 1].Item2), Q(a, r[s + 1].Item1, r[s + 1].Item2), Vector3.Up, m); } return k.Build(Ground.Mat(0.01f, 0)); }
    static Mesh Trench() { var k = new MeshKit(); Color d = new(0.025f, 0.02f, 0.015f), m = new(0.155f, 0.11f, 0.065f); k.Quad(new(-1.55f, 0.045f, -0.42f), new(1.55f, 0.045f, -0.42f), new(1.55f, 0.045f, 0.42f), new(-1.55f, 0.045f, 0.42f), Vector3.Up, d); foreach (int s in new[] { -1, 1 }) k.Extrude(new Vector2[] { new(s * 0.40f, -0.05f), new(s * 0.62f, 0.34f), new(s * 0.9f, 0.27f), new(s * 1.4f, -0.1f) }, -1.6, 1.6, m, 0.05); var o = new MeshKit(); int n = k.Count; k.Transform(0, Transform3D.Identity); return k.Build(Ground.Mat(0.01f, 0)); }

    // ------------------------------------------------------------ Abfragen für Effekte und Bedienung

    public bool Visible_(Unit u) => Reveal || w.Player == null || u.Side == w.Player || u.Visible[(int)w.Player] || w.Phase == "ended"; public bool Shown(Fx f) => Reveal || w.Player == null || f.Side == w.Player || w.Get(f.UnitId) is { } u && Visible_(u);
    /// <summary>Mündung der Waffe slot für Schuss nr: jede Bordwaffe hat ihr eigenes Rohr, Zwillinge wechseln sich ab</summary>
    public (Vector3 p, Vector3 d)? Muzzle(int id, int slot = 0, int nr = 0)
    {
        if (vehs.TryGetValue(id, out var v))
        {
            var m = v.M; var pl = m.Plan; var u = w.Get(id); var wp = u != null && slot >= 0 && slot < u.Weapons.Length ? u.Weapons[slot].W : null; (Vector3, Vector3) Of(Node3D n, Vector3 at) { var t = n.GlobalTransform; return (t * at, t.Basis.X.Normalized()); }
            int g = MgOf(pl, wp, nr); if (wp?.Sitz is "turm2" or "erker") return g >= 0 ? Of(m.Mgs[g], new Vector3(pl.Mgs[g].L, 0, 0)) : Of(m.Gun2, pl.Muzzle2 ?? pl.Muzzle); if (g >= 0) return Of(m.Mgs[g], new Vector3(pl.Mgs[g].L, 0, 0)); if (wp?.Sitz == "bug" && wp.Mx != 0) return Of(m.Body, new Vector3((float)(wp.Cx + wp.Mx), (float)wp.Mz, (float)(wp.Cy + wp.My))); return Of(m.Slide, !pl.Twin && pl.Muzzle2 is Vector3 z && nr % 2 == 1 ? z : pl.Muzzle);
        }
        if (guns.TryGetValue(id, out var gu)) { var t = gu.M.Barrel.GlobalTransform; var d = t.Basis.X.Normalized(); return (t.Origin + d * gu.M.Muzzle, d); } return null;
    }
    /// <summary>welches der einzelnen MG-Teile zu dieser Waffe gehört; -1 = Hauptrohr</summary>
    static int MgOf(VehiclePlan pl, Weapon? wp, int nr)
    {
        if (wp == null || pl.Mgs.Count == 0) return -1; int want = wp.Sitz switch { "bug" or "wheck" or "dach" => 1, "turmdach" => 2, "heck" => 2, "koax" => 3, "turm2" or "erker" => World.KindOf(wp) is WK.Mg or WK.HeavyMg ? 6 : -1, _ => World.KindOf(wp) is WK.Mg or WK.HeavyMg ? 3 : -1 }; if (want < 0) return -1; int n = 0; bool Da(VehiclePlan.MgPart q) => q.Parent == want && q.Dach == wp.Dach && (want is not (1 or 2) || Math.Abs(q.Yaw) > 1 == (wp.Sitz is "wheck" or "heck")); foreach (var q in pl.Mgs) if (Da(q)) n++; if (n == 0 && wp.Sitz == "koax") { want = 2; foreach (var q in pl.Mgs) if (Da(q)) n++; } if (n == 0) return -1; int k = nr % n; for (int i = 0; i < pl.Mgs.Count; i++) { var q = pl.Mgs[i]; if (Da(q) && k-- == 0) return i; } return -1;
    }
    /// <summary>Rückstoss: die Kanone läuft weit zurück, ein MG rüttelt nur für sich</summary>
    public void Kick(int id, float k, int slot = 0, int nr = 0)
    {
        if (vehs.TryGetValue(id, out var v)) { var u = w.Get(id); var wp = u != null && slot >= 0 && slot < u.Weapons.Length ? u.Weapons[slot].W : null; int g = MgOf(v.M.Plan, wp, nr); if (wp?.Sitz is "turm2" or "erker") v.Rec2 = World.KindOf(wp) is WK.Mg or WK.HeavyMg ? 0.03f : 0.26f; else if (g >= 0) v.MgRec[g % 8] = 0.035f; else v.Rec = wp != null && World.KindOf(wp) is WK.Mg or WK.HeavyMg ? 0.03f : 0.24f + k * 0.24f; } if (guns.TryGetValue(id, out var gu) && !gu.M.Mortar) gu.Rec = 0.25f + 0.7f * k;
    }
    public bool Werfer(int id) => w.Get(id) is { } u && u.Def.Werfer;
    public bool Heavy(int id) => w.Get(id) is { } u && (u.Def.Weapons.Any(q => q.He >= 1.5 && q.Aoe >= 10) && u.Armored || u.Def.Look.Kind is "howitzer" or "fieldgun");
    public bool IsMortar(int id) => guns.TryGetValue(id, out var u) && u.M.Mortar;
    public Vector3 Pos(Unit u, float a) { float x = (float)(u.PX + (u.X - u.PX) * a), z = (float)(u.PY + (u.Y - u.PY) * a); return new Vector3(x, g.Stand(x, z), z); }

    // ------------------------------------------------------------ Figuren

    readonly Dictionary<string, int> meshKey = new(); int Key_(string k) { if (!meshKey.TryGetValue(k, out int i)) meshKey[k] = i = meshKey.Count + 5000; return i; }
    /// <summary>Uniform eines Mannes: aus den Einheitendaten, sonst die der Nation im Spieljahr</summary>
    public static string KitOf(UnitDef d, int year, int i = -1) { bool de = d.Nation == Nation.DE; if (d.Country == Country.SU && year < 1940 && d.Uniform == "su") return "su36" + Art(d, "su36", i); if (d.Country is Country.FR or Country.UK or Country.IT or Country.SU or Country.US) return d.Uniform + (d.Country == Country.US && year >= 1942 ? "!" : "") + Art(d, d.Uniform, i); string k = d.Category == "log" && d.Look.Kind != "truck" ? de ? "de_pz" : year >= 1941 ? "pl_ukpz" : "pl_pz" : d.Uniform != "" ? d.Uniform : de ? "de" : year >= 1941 ? "pl_uk" : year == 1940 ? "pl_fr" : "pl"; return k + Art(d, k, i); }
    /// <summary>Spielart des Mannes i: vorn der Gruppenführer, die übrigen bunt gemischt, aber in jeder Gruppe gleich verteilt</summary>
    static readonly int[] Mix = { 0, 4, 1, 2, 5, 0, 1, 4, 2, 0, 5, 1 };
    static string Art(UnitDef d, string k, int i) { if (i < 0) return ""; if (Outfit.Arten(k) == 1) return Outfit.Two(k) && i % 3 == 1 ? "#1" : ""; int n = i == 0 && d.Strength >= 6 && d.Category is "inf" or "sup" or "at" or "art" ? 3 : Mix[(i + d.Id.Length) % Mix.Length]; return n == 0 ? "" : "#" + n; }
    /// <summary>Bedienung: auf den italienischen Autocannoni sitzen Artilleristen in Graugrün, keine Panzerleute</summary>
    string CrewOf(Unit u) => CrewOf(u.Def, w.Year) ?? CrewKit(u.Def.Country, u.Side == Nation.DE);
    /// <summary>Panzerjäger und Artillerie auf Selbstfahrlafetten tragen Feldgrau oder Dienstuniform statt der Panzerkombination</summary>
    static string? CrewOf(UnitDef d, int year) => d.Id switch { "de_marder3" or "de_pzj1" or "de_sdkfz25110" => "de_art", "it_semo47" or "it_semo90" => "it", "su_bm13" or "su_zis30" => "su", "us_m3gmc" or "us_priest" => year >= 1942 ? "us!" : "us", "uk_priest" => "pl_uk", _ => d.Id.StartsWith("it_ac") ? "it" : null };
    string CrewKit(bool de) => CrewKit(w.Army(de ? Nation.DE : Nation.PL), de); string CrewKit(Country land, bool de) => CrewKit(land, de, w.Year); static string CrewKit(Country land, bool de, int year) => land switch { Country.FR => "fr_pz", Country.UK => "pl_ukpz", Country.IT => "it_pz", Country.SU => "su_pz", Country.US => "us_pz", _ => null } is { } ck ? ck : de ? "de_pz" : year >= 1941 ? "pl_ukpz" : "pl_pz";
    /// <summary>Körper und Waffe sind zwei Netze mit derselben Haltung</summary>
    void Fig_(string kit, string wpn, in Transform3D t, int fa, int fb, float bl, float tint, float dreh = 0, float kopf = 0)
    {
        float ba = Bild(fa, dreh), bb = Bild(fb, kopf);
        float d = t.Origin.DistanceSquaredTo(cam); int lod = d > 60 * 60 ? 2 : d > 13 * 13 ? 1 : 0; if (lod == 2 && !Outfit.Winter && kit.IndexOf('#') is > 0 and var gk && kit[^1] != '3') kit = kit[..gk]; /* im Winter entscheidet die Spielart über Weiss oder Tuch: sie gilt auf jede Entfernung */ if (!Man.Ready(kit, lod)) for (int q = 0; q < 3; q++) if (Man.Ready(kit, (lod + 1 + q) % 3)) { lod = (lod + 1 + q) % 3; break; } int key = Key_(kit + "|" + lod); if (!batches.TryGetValue(key, out var b)) AddChild(batches[key] = b = new Batch(Man.Figure(kit, lod), false, true, true)); b.Add(t, default, ba, bb, bl, tint); if (wpn == "") return;
        bool lo = lod == 2; int k2 = Key_("w" + ManRig.CarryKey(kit, wpn) + lo); if (!batches.TryGetValue(k2, out var c)) AddChild(batches[k2] = c = new Batch(Man.Carry(kit, wpn, lo), false, true, true)); c.Add(t, default, ba, bb, bl, tint);
    }
    void Horse_(bool saddle, in Transform3D t, string clip, float phase, float tint) { bool lo = t.Origin.DistanceSquaredTo(cam) > 70 * 70; int key = 1000 + (saddle ? 2 : 0) + (lo ? 1 : 0); if (!batches.TryGetValue(key, out var b)) AddChild(batches[key] = b = new Batch(horse.Horse(saddle, lo), false, true, true)); var c = horse.Clips[clip]; float f = Mathf.PosMod(phase, 1) * c.Count; int i = (int)f % c.Count; b.Add(t, default, c.Start + i, c.Start + (i + 1) % c.Count, f - (int)f, tint); }
    static Transform3D Yaw(Vector3 p, float a, float s = 1) { float c = MathF.Cos(a) * s, n = MathF.Sin(a) * s; return new Transform3D(new Vector3(c, 0, n), Vector3.Up * s, new Vector3(-n, 0, c), p); }
    /// <summary>was ein Mann trägt: Waffe in der Hand, dahinter mit + Umgehängtes (S Gewehr, M MG, T Rohr, P Bodenplatte, L/D Gestell, B Kästen, W Pistole)</summary>
    public static string RifleOf(string kit) => kit.StartsWith("de") ? "Kar98k" : kit.StartsWith("su") ? "Mosin" : kit.StartsWith("us") ? "Springfield" : kit.StartsWith("it") ? "Carcano" : kit.StartsWith("pl_uk") ? "Enfield" : kit.StartsWith("pl_fr") ? "Berthier" : kit is "pl_ulan" ? "Kar98k" : "Kb";
    public static string MeshOf(Weapon w, string rifle) => w.Mesh != "" ? w.Mesh : w.Name.StartsWith("MG 34") ? "MG34" : w.Name.StartsWith("MG 42") ? "MG42" : w.Name.StartsWith("rkm") ? "rkm" : w.Name.StartsWith("Flammen") ? "Flammen+F" : rifle;
    static string Weapon(Unit u, Soldier s, string kit, int i = 0)
    {
        if (u.Def.Category == "log") return "+W"; string rifle = RifleOf(kit); if (Men.IsCrew(u))
        {
            string kd = u.Def.Look.Kind; bool light = u.Def.Weapons[0].Range < 700 && kd == "mortar"; if (kd == "atrifle") return s.Weapon >= 0 ? MeshOf(u.Def.Weapons[s.Weapon], "Ur") : rifle; if (u.Def.Mobility == "towed") return s.Post < 0 || u.Moving || u.Limbered || u.Limbering || s.Reicht || s.Holm || World.AmRohr(u.Def.Posts[Math.Min(s.Post, u.Def.Posts.Length - 1)].Role) ? "+S" : s.Traegt ? "+S+B" : rifle; bool carry = u.Moving; if (kd == "mg") return i == 0 ? carry ? "+M" : "" : i == 1 ? carry ? "+L+B" : rifle : carry && i < 4 ? "+S+B" : rifle; if (light) return i == 0 ? carry ? "+S+t" : "+S" : i == 1 && carry ? "+S+B" : rifle; return i == 0 ? carry ? "+T" : "+S" : i == 1 ? carry ? "+P" : "+S" : i == 2 && carry ? "+D" : carry ? "+S+B" : i < 4 ? "+S" : rifle;
        } return s.Weapon >= 0 ? MeshOf(u.Def.Weapons[s.Weapon], rifle) : rifle;
    }
    static bool GunHand(Unit u, Soldier s) => World.GunLaid(u) && s.Weapon == 0;
    static string FreeHands(string clip, string wpn) { if (!wpn.StartsWith("+")) return clip; bool b = wpn.Contains("+B"), sh = wpn.Contains("+T") || wpn.Contains("+M"); return clip switch { "walk" => sh ? "walkT" : b ? "walkB" : "walkF", "run" => sh ? "walkT" : b ? "walkB" : "runF", "jog" => sh ? "walkT" : b ? "walkB" : "jogF", "sneak" => sh ? "walkT" : b ? "walkB" : "sneakF", "stand" or "ease" or "aim" or "wand" => sh ? "standT" : "standF", "kneelaim" or "kneel" => "crew", _ => clip }; }

    /// <summary>Haltungen mit freien Händen: ein Gewehr gehört dabei auf den Rücken, sonst schwebt es vor dem Mann</summary>
    static readonly HashSet<string> Haende = new() { "crew", "lay", "layS", "load", "loadS", "pass", "passS", "belt", "gunseat", "standF", "walkF", "jogF", "runF", "sneakF", "walkB", "walkT", "standT", "holm", "seil", "radL", "radR", "verbind", "mgsteh", "hatch", "hecksitz" };
    static string Umhaengen(string clip, string wpn) => wpn != "" && !wpn.StartsWith("+") && Haende.Contains(clip) ? "+S" : wpn;
    /// <summary>ein Wurf Erde: Ort und Richtung</summary>
    public Action<Vector3, Vector3>? Spaten;
    void Soldier_(Unit u, Soldier s, int i, float a, float dt, float sim, GunV? gun)
    {
        var f = (Fig?)s.View; if (f == null) { var r = new Random(s.Id * 7919); s.View = f = new Fig { Tint = (float)r.NextDouble(), Phase = (float)r.NextDouble(), Face = (float)s.Face }; }
        double T = w.Time; float x = (float)(s.PX + (s.X - s.PX) * a), z = (float)(s.PY + (s.Y - s.PY) * a); if (!f.Init && s.PX == 0) { x = (float)s.X; z = (float)s.Y; } f.Init = true; float mv = sim > 0 ? (float)M.Hyp(s.X - s.PX, s.Y - s.PY) * 20 : 0; string mob = u.Def.Mobility; bool tanker = u.Def.Category == "log"; string kit = KitOf(u.Def, w.Year, i), kind = u.Def.Look.Kind;
        float face = (float)s.Face, want0 = 0, wantO = 0; string clip; float sp = mv; int cover = s.Cover; string ck = cover >= 0 ? w.Cover.Points[cover].Kind : ""; float lower = 0; if (s.Wagen != 0 && Einsteiger(u, s, i, a)) return; if (s.Riding && u.Tow != null) { Seat(u, s, f); return; } bool crewGun = gun != null && !u.Moving && !u.Limbered && !(u.Limbering && u.Tow is { State: TS.Ready } && (s.Post > 0 || u.LimberLeft <= 1.5)) && s.Post >= 0 && u.Def.Posts.Length > 0 && s.State == SS.Ok && s.Rescue == 0 && !(s.Daze > T || s.Dive > T) && !s.Spade && s.Dig < 0 && s.WeichBis <= T && World.AmRohr(u.Def.Posts[Math.Min(s.Post, u.Def.Posts.Length - 1)].Role);
        if (s.Climbing && s.ClimbK is "rein" or "raus" && s.State == SS.Ok)
        {
            // Höhe folgt der Bewegung an der Wand, nicht dem Boden darunter
            float q = Mathf.Clamp((float)((s.ClimbT - (1 - a) * 0.05) / s.ClimbDur), 0, 1), y0 = g.Stand((float)s.ClX0, (float)s.ClY0), y1 = g.Stand((float)s.ClX1, (float)s.ClY1), k0 = s.ClimbK == "rein" ? Mathf.Clamp((q - 0.30f) / 0.38f, 0, 1) : Mathf.Clamp((q - 0.24f) / 0.44f, 0, 1); k0 = s.ClimbK == "rein" ? k0 * k0 : k0 * k0 * (3 - 2 * k0); var cc = Man.Clips[s.ClimbK]; float fq = q * (cc.Count - 1); int i0 = Math.Min((int)fq, cc.Count - 2); f.Face += Mathf.Wrap((float)s.Face - f.Face, -Mathf.Pi, Mathf.Pi) * Math.Min(1, sim * 10); f.Ox = f.Oy = 0; f.Clip = s.ClimbK; f.Phase = q; f.Blend = 1; Fig_(kit, Weapon(u, s, kit, i), Koerper(new Vector3(x, Mathf.Lerp(y0, y1, k0), z), f.Face, f.Tint), cc.Start + i0, cc.Start + i0 + 1, fq - i0, f.Tint); if (Selected.Contains(u.Id) || Hover == u.Id) Mark(x, z, 0.5f, 0, Selected.Contains(u.Id) ? Green : Hov(u)); return;
        }
        if (s.Climbing && s.ClimbK is not ("hedge" or "door") && s.State == SS.Ok)
        {
            float q = Mathf.Clamp((float)((s.ClimbT - (1 - a) * 0.05) / s.ClimbDur), 0, 1); var cc = Man.Clips["climb"]; float fq = q * (cc.Count - 1); int i0 = Math.Min((int)fq, cc.Count - 2); f.Face += Mathf.Wrap((float)s.Face - f.Face, -Mathf.Pi, Mathf.Pi) * Math.Min(1, sim * 12); f.Ox = f.Oy = 0; f.Clip = "climb"; f.Phase = q; f.Blend = 1; Fig_(kit, Weapon(u, s, kit, i), Koerper(new Vector3(x, g.Stand(x, z), z), f.Face, f.Tint), cc.Start + i0, cc.Start + i0 + 1, fq - i0, f.Tint); if (Selected.Contains(u.Id) || Hover == u.Id) Mark(x, z, 0.5f, 0, Selected.Contains(u.Id) ? Green : Hov(u)); return;
        }
        // im Haus: auf den Dielen, am Fenster; die Wand deckt ihn wirklich
        float? floor = null; bool amFenster = false; if (s.In >= 0 || s.Climbing && s.ClimbK == "door") { int hi = s.In >= 0 ? s.In : s.WayH; var hs = w.Map.Houses[hi]; if (!hs.Ruin) { float fy = g.At(hs.X, hs.Y).Y + 0.235f, gy = g.Stand(x, z), k = s.Climbing && s.ClimbK == "door" ? Mathf.Clamp((float)(s.ClimbT / s.ClimbDur), 0, 1) : 1; if (s.In < 0) k = 1 - k; floor = Mathf.Lerp(gy, fy, k); if (!s.Climbing && cover >= 0 && w.Cover.Points[cover].House == hi && !s.Moving && hs.Kind == "house") { var (lx, ly) = hs.Local(s.X, s.Y); bool lang = hs.H / 2 - Math.Abs(ly) < hs.W / 2 - Math.Abs(lx); double st = hs.WinStep, wu = 0; if (lang) { int wi = Math.Clamp((int)Math.Round((lx + hs.W / 2) / st), 1, hs.WinN); wu = -hs.W / 2 + wi * st; } double off = ((lang ? lx : ly) < wu ? -1 : 1) * 0.24, tx = lang ? wu + off : Math.Sign(lx) * (hs.W / 2 - 0.62), ty = lang ? Math.Sign(ly) * (hs.H / 2 - 0.62) : wu + off; var q = hs.Out(tx, ty); want0 = (float)q.x - x; wantO = (float)q.y - z; amFenster = true; double nx = lang ? 0 : Math.Sign(lx), ny = lang ? Math.Sign(ly) : 0; face = (float)(Math.Atan2(ny, nx) + hs.A); } } }
        if (s.State is SS.Wounded or SS.Stable) clip = "wounded"; else if (s.HasFly && T < s.FlyT + s.FlyDur) { float k = Mathf.Clamp((float)((T - s.FlyT) / s.FlyDur), 0, 1); x = Mathf.Lerp((float)s.FlyX, (float)s.X, k); z = Mathf.Lerp((float)s.FlyY, (float)s.Y, k); lower = -4 * k * (1 - k) * (0.3f + (float)M.Hyp(s.X - s.FlyX, s.Y - s.FlyY) * 0.18f); clip = "dead1"; }
        else if (s.Daze > T || s.Dive > T) clip = "prone";
        else if (crewGun)
        {
            // fester Platz am Geschütz, aus den Einheitendaten; wer am Rohr arbeitet, wandert mit dem Rohr
            var gp = u.Def.Posts[Math.Min(s.Post, u.Def.Posts.Length - 1)]; float am = mob == "towed" && u.Def.Drive.Arc != null || kind == "mg" || kind == "mortar" ? Lerp(u.PAim, u.Aim, a) : (float)u.Aim, hd = gp.Role.StartsWith("lade") || gp.Role == "gurt" ? (float)s.PWinkel : gp.Turns ? am : Lerp(u.PH, u.Heading, a); bool busy = T - u.LastFired < 14;
            clip = gp.Role switch { "richt" => "lay", "richtS" => "layS", "lade" => kind == "mortar" ? "crew" : busy ? "load" : "crew", "ladeS" => busy ? "loadS" : "standF", "reicht" => kind == "mortar" ? "crew" : busy ? "pass" : "crew", "reichtS" => busy ? "passS" : "standF", "sitzt" => "gunseat", "mg" => "proneaim", "gurt" => "belt", "liegt" => u.Alert ? "prone" : "kneel", "steht" => "standF", _ => "crew" }; face = am + (float)gp.Face; if (gp.Role == "liegt" && u.Alert == false) face = am;
            if (u.State == US.Pinned && gp.Role != "sitzt") clip = "prone"; var q = new Vector2((float)gp.F, (float)gp.S).Rotated(hd); want0 = (float)u.X + q.X - x; wantO = (float)u.Y + q.Y - z; float off = want0 * want0 + wantO * wantO; if (off > 1.3f) { want0 = wantO = 0; clip = mv > 0.2f ? "walk" : u.State == US.Pinned ? "prone" : "standF"; face = (float)s.Face; }
            if (gp.Role == "sitzt" && off < 0.6f) { var st = gun!.M.GlobalTransform * new Transform3D(new Basis(Vector3.Up, -gun.Yaw), Vector3.Zero) * new Transform3D(Basis.Identity, new Vector3((float)gp.F, (float)gp.Seat + 0.10f, (float)gp.S)); var gc = Man.Clips["gunseat"]; f.Phase += sim / gc.Len; float gf = Mathf.PosMod(f.Phase, 1) * gc.Count; int g0 = (int)gf % gc.Count; f.Clip = "gunseat"; f.Blend = 1; f.Ox = f.Oy = 0; f.Face = am; Fig_(kit, "", st, gc.Start + g0, gc.Start + (g0 + 1) % gc.Count, gf - (int)gf, f.Tint); if (Selected.Contains(u.Id) || Hover == u.Id) Mark(x, z, 0.5f, 0, Selected.Contains(u.Id) ? Green : Hov(u)); return; }
        }
        else if (amFenster)
        {
            // Fenster: aufrecht mit dem Gewehr auf dem Sims, sonst seitlich in Deckung
            bool aim = T - s.AimSeen < 2.5; if (aim) { float df = Mathf.Wrap((float)s.AimA - face, -Mathf.Pi, Mathf.Pi); face += Mathf.Clamp(df, -1.3f, 1.3f); } if (false) { float df = Mathf.Wrap((float)s.Face - face, -Mathf.Pi, Mathf.Pi); face += Mathf.Clamp(df, -0.7f, 0.7f); } clip = u.State == US.Pinned ? "kneel" : T - s.ThrowAt < World.WurfDauer ? "throw" : aim ? "aim" : f.Tint > 0.5f ? "ease" : "stand";
        }
        else if (mv > 0.15f && s.Moving)
        {
            if (s.Crawl) clip = "crawl"; else if (mob == "towed" && u.Pushing && i < 6) { clip = Men.PushRole(u, i) switch { 0 => "holm", 1 => "radR", 2 => "radL", _ => "seil" }; var q = Men.PushSlot(u, i); want0 = (float)q.x - x; wantO = (float)q.y - z; if (want0 * want0 + wantO * wantO > 60) want0 = wantO = 0; else face = (float)u.Heading; }
            else { f.Mv = f.Mv <= 0 ? mv : Mathf.Lerp(f.Mv, mv, Math.Min(1, sim * 6)); float hy = 0.12f; int g1 = f.Gait; g1 = f.Mv > 3.35f + (g1 == 2 ? -hy : hy) ? 2 : f.Mv > 2.25f + (g1 >= 1 ? -hy : hy) ? 1 : 0; f.Gait = g1; clip = g1 == 2 ? "run" : u.Alert && T - u.LastShotAt < 12 && f.Mv < 2.7f && !u.Moving ? "sneak" : g1 == 1 ? "jog" : u.Alert && T - u.LastShotAt < 12 ? "sneak" : "walk"; }
        }
        else if (s.Spade) { clip = "dig"; } else if (s.Dig >= 0) clip = "stand"; else if (s.Rescue != 0) clip = "crew"; else if (T - s.ThrowAt < World.WurfDauer) clip = s.Prone ? "throwL" : s.Kneel && ck != "trench" ? "throwK" : "throw"; else if (s.Holm && !s.Moving) { clip = "holm"; face = (float)Math.Atan2(u.Y - s.Y, u.X - s.X); var hq = u.Def.GunTl > 0 ? u.Def.GunTl : 2.6; var hp = World.Um(u, u.Heading, -hq - 0.5, -(s.X - u.X) * Math.Sin(u.Heading) + (s.Y - u.Y) * Math.Cos(u.Heading) < 0 ? -0.55 : 0.55); want0 = (float)hp.x - x; wantO = (float)hp.y - z; if (want0 * want0 + wantO * wantO > 1) want0 = wantO = 0; } else if (s.Reicht && !s.Prone && s.Post >= 0 && u.Def.Posts.Length > 0) clip = u.Def.Posts[Math.Min(s.Post, u.Def.Posts.Length - 1)].Role.EndsWith("S") ? "passS" : "pass"; else if (tanker) clip = "stand";
        else { bool aim = T - s.AimSeen < 2.5 || GunHand(u, s) && T - s.LastFired < 5; if (s.Stance >= 0) { clip = s.Prone ? aim ? "proneaim" : "prone" : s.Kneel ? aim ? "kneelaim" : "kneel" : aim ? "aim" : "stand"; face = (float)s.Face; } else clip = ck == "hauswand" && !s.Prone && !s.Kneel && !aim ? "wand" : ck == "trench" && !s.Prone ? aim ? "aim" : "stand" : s.Prone ? aim ? "proneaim" : "prone" : s.Kneel || ck is "wall" or "corner" or "rubble" ? aim ? "kneelaim" : "kneel" : aim ? "aim" : f.Tint > 0.5f ? "ease" : "stand"; if (clip == "wand") { var wp = w.Cover.Points[cover]; face = MathF.Atan2(-(float)wp.Ny, -(float)wp.Nx); float dd = 0.38f; want0 = (float)wp.Nx * dd; wantO = (float)wp.Ny * dd; } if (aim && T - s.AimSeen < 2.5) face = (float)s.AimA; }
        if (s.Lift > 0.1 && s.Stance == 2 && ck == "trench") { want0 += MathF.Cos(face) * 0.16f; wantO += MathF.Sin(face) * 0.16f; } string wpn = Weapon(u, s, kit, kind == "mg" || kind == "mortar" ? Math.Max(0, s.Post) : i); if (s.Dig >= 0) wpn = "Spaten+S"; if (T - s.BoltAt is > 0.22 and < 1.25 && (clip is "aim" or "kneelaim" or "proneaim") && !wpn.StartsWith("+") && Man.Clips.ContainsKey(clip + "B")) clip += "B"; if (clip is "walk" or "sneak" or "jog" && s.Moving && T - s.AimSeen < 0.4 && s.Raise > 0.4 && mv < 3) { clip = "aimwalk"; face = (float)s.AimA; } Eigen(u, s, i, f, T, mv, crewGun, amFenster, ck, ref clip, ref wpn); clip = FreeHands(clip, wpn); if (clip is "load" or "loadS" or "pass" or "passS") { float lp = Mathf.PosMod(f.Phase, 1); if (clip.StartsWith("load") ? lp is > 0.02f and < 0.50f : lp is < 0.80f) wpn += "+A"; } if (clip.StartsWith("throw")) { if (T - s.ThrowAt is > 0.20 and < World.WurfLos) wpn += s.Big ? "+K" : "+G"; } else if (T - s.ThrowAt > 2) s.Big = false; if (s.Hunt > 0 && s.Charge > 0 && clip == "run") wpn += "+K";
        f.Ox = Mathf.MoveToward(f.Ox, want0, 2.4f * sim); f.Oy = Mathf.MoveToward(f.Oy, wantO, 2.4f * sim); x += f.Ox; z += f.Oy; if (crewGun && (Math.Abs(f.Ox - want0) > 0.3f || Math.Abs(f.Oy - wantO) > 0.3f)) clip = "walk";
        Wenden(u, s, f, ref clip, wpn, face, mv, sim, T, !crewGun && !s.Moving && s.State == SS.Ok && s.Rescue == 0 && !s.Spade && clip != "wand"); wpn = Umhaengen(clip, wpn); var c = Man.Clips[clip]; if (s.Spade && Spaten != null && f.Clip == "dig") { float p0 = Mathf.PosMod(f.Phase, 1), p1 = p0 + sim / c.Len; if (p0 < 0.70f && p1 >= 0.70f) { float w0 = f.Face - 1.25f; Spaten(new Vector3(x + MathF.Cos(w0) * 0.7f, Boden(x, z) + 1.1f, z + MathF.Sin(w0) * 0.7f), new Vector3(MathF.Cos(w0), 0.8f, MathF.Sin(w0))); } }
        // Haltungswechsel: aus dem letzten Bild überblenden
        var pc = Man.Clips[f.Clip]; if (clip != f.Clip) { f.From = pc.Start + (int)(Mathf.PosMod(f.Phase, 1) * pc.Count) % pc.Count; f.Bolt = f.Clip.EndsWith("B") && f.Clip.Contains("aim"); f.Clip = clip; f.Blend = 0; if (clip.StartsWith("throw")) f.Phase = (float)((T - s.ThrowAt) / World.WurfDauer); else if (clip.EndsWith("aimB")) f.Phase = 0; }
        // Hinlegen und Aufstehen als eigene Bewegung statt als Sprung zwischen zwei Haltungen
        float lay = (float)(T - s.LayT + a * 0.05), dur = (float)(s.Lay ? World.DownT : World.UpT); bool low = clip is "prone" or "throwL" or "proneaim" or "proneaimB" or "crawl" or "duckL" or "ladenL"; f.Lift = Mathf.MoveToward(f.Lift, s.Stance == 2 && !s.Moving ? (float)s.Lift : 0, sim * 0.6f);
        float Boden(float px, float pz) => floor is float fl ? fl : g.Stand(px, pz); float tl = 0; if (low && s.State == SS.Ok && floor == null) { float cf = MathF.Cos(f.Face), sf = MathF.Sin(f.Face); tl = Mathf.Clamp(MathF.Atan2(g.Stand(x + cf * 0.35f, z + sf * 0.35f) - g.Stand(x - cf * 1.1f, z - sf * 1.1f), 1.45f), -0.65f, 0.65f); } f.Tilt = Mathf.MoveToward(f.Tilt, tl, sim * 1.8f);
        if (lay < dur && s.State == SS.Ok && !crewGun && !(s.Daze > T || s.Dive > T) && s.Lay == low)
        {
            string nk = s.Lay ? "nieder" : "auf"; var tc = Man.Clips[nk]; if (f.Lag != nk) { f.Lag = nk; f.LagVon = f.LagBild; f.LagAn = !s.Lay ? 0 : f.LagKnie ? 0.30f : 0; } bool knie = !s.Lay && clip.StartsWith("kneel"); float qe = Mathf.Clamp(lay / dur, 0, 1), fq2 = (s.Lay ? Mathf.Lerp(f.LagAn, 1, qe) : knie ? qe * 0.70f : qe) * (tc.Count - 1); int j0 = Math.Min((int)fq2, tc.Count - 2), ba = tc.Start + j0, bb = ba + 1; float bq = fq2 - j0; if (lay < 0.24f && f.LagVon > 0) { bb = bq > 0.5f ? bb : ba; ba = f.LagVon; bq = Mathf.SmoothStep(0, 1, lay / 0.24f); }
            f.Clip = nk; f.Phase = fq2 / tc.Count; f.Blend = 1; f.LagBild = tc.Start + (int)MathF.Round(fq2); f.LagKnie = knie; Fig_(kit, wpn, Koerper(new Vector3(x, Boden(x, z) + f.Lift, z), f.Face, f.Tint) * new Transform3D(new Basis(Vector3.Back, f.Tilt), Vector3.Zero), ba, bb, bq, f.Tint); if (Selected.Contains(u.Id) || Hover == u.Id) Mark(x, z, 0.5f, 0, Selected.Contains(u.Id) ? Green : Hov(u)); return;
        }
        f.Phase += clip switch { "walk" or "walkF" or "walkB" or "walkT" or "walkU" or "walkR" => mv * sim / ManRig.CWalk, "walkL" => mv * sim / ManRig.CWalk / 3, "jog" or "jogF" or "jogR" => mv * sim / ManRig.CJog, "run" or "runF" or "runR" or "runG" => mv * sim / ManRig.CRun, "sneak" or "sneakF" or "aimwalk" => mv * sim / ManRig.CSneak, "holm" when s.Holm => sim * 0.55f, "tritt" or "trittA" => 0, "holm" or "seil" => mv * sim / 0.98f, "radL" or "radR" => mv * sim / 0.91f, "crawl" => mv * sim / 0.9f, _ => sim / c.Len }; f.Blend = Math.Min(1, f.Blend + sim / (clip.EndsWith("B") || f.Bolt ? 0.16f : clip.StartsWith("duck") ? 0.20f : clip is "hocke" or "knieruht" || f.Bolt == false && clip is "beifuss" or "trink" or "helm" or "spaeh" or "glas" ? 0.75f : clip is "prone" or "proneaim" or "wounded" ? 0.45f : clip is "aim" or "kneelaim" ? 0.42f : 0.28f));
        float fr = Mathf.PosMod(f.Phase, 1) * c.Count; int fi = (int)fr % c.Count, fn = c.Count == 1 ? fi : clip.StartsWith("throw") ? Math.Min(fi + 1, c.Count - 1) : (fi + 1) % c.Count; int A = c.Start + fi, B = c.Start + fn; float bl = fr - (int)fr; f.Lag = ""; f.LagBild = A; f.LagKnie = clip.Contains("kneel") || clip is "crew" or "duckK" or "hocke" or "knieruht" or "throwK" or "ladenK"; if (f.Blend < 1) { B = bl > 0.5f ? B : A; A = f.From; bl = f.Blend * f.Blend * (3 - 2 * f.Blend); }
        { var tf = Koerper(new Vector3(x, Boden(x, z) - lower + f.Lift, z), f.Face, f.Tint); if (clip == "proneaim" && f.Tilt > 0.02f && f.Blend >= 1) { B = Man.Clips["proneaimS"].Start; bl = Math.Min(1, f.Tilt / 0.42f); } else if (Math.Abs(f.Tilt) > 0.01f) tf *= new Transform3D(new Basis(Vector3.Back, clip == "proneaim" ? f.Tilt * (1 - f.Blend) : f.Tilt), Vector3.Zero); tf *= Neigung(f); Fig_(kit, wpn, tf, A, B, bl, f.Tint, f.Dreh, f.Kopf); }
        if (Selected.Contains(u.Id) || Hover == u.Id) Mark(x, z, 0.5f, 0, Selected.Contains(u.Id) ? Green : Hov(u));
    }
    static readonly System.Collections.Generic.Dictionary<string, string> Ende = new() { ["sturz0"] = "dead1", ["sturz1"] = "dead0", ["sturz2"] = "dead1", ["sturz3"] = "dead2" };
    static readonly Color Green = new(0.45f, 0.95f, 0.35f, 0.75f); Color Hov(Unit u) => w.Player != null && u.Side != w.Player ? w.Zwei && u.Kdr == 1 ? new Color(1, 0.84f, 0.10f, 0.8f) : new Color(1, 0.25f, 0.18f, 0.7f) : new Color(1, 1, 0.9f, 0.45f);
    void Mark(float x, float z, float s, float kind, Color c, float yaw = 0, float sz = 0) { var n = g.Normal(x, z); var f = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw)); f = (f - n * n.Dot(f)).Normalized(); marks.Add(new Transform3D(new Basis(f * s, n, f.Cross(n) * (sz > 0 ? sz : s)), new Vector3(x, g.Stand(x, z), z)), c, kind); }

    /// <summary>Auswahlrahmen grosser Dinge: viele kurze Striche, jeder für sich auf den Boden gelegt; eine einzige Scheibe würde am Hang durch das Fahrzeug schneiden</summary>
    void Rahmen(float x, float z, float lang, float breit, float yaw, Color c)
    {
        const int N = 44; float ca = MathF.Cos(yaw), sa = MathF.Sin(yaw); Vector3 P(int i) { float t = Mathf.Tau * i / N, a = MathF.Cos(t), b = MathF.Sin(t), u = MathF.Sign(a) * MathF.Pow(Math.Abs(a), 0.55f) * lang, v = MathF.Sign(b) * MathF.Pow(Math.Abs(b), 0.55f) * breit, px = x + ca * u - sa * v, pz = z + sa * u + ca * v; return new Vector3(px, g.Stand(px, pz) + 0.02f, pz); }
        var p = P(0); for (int i = 1; i <= N; i++) { var q = P(i); var d = q - p; float L = d.Length(); if (L > 0.01f) { var m = (p + q) / 2; var n = g.Normal(m.X, m.Z); var f = d / L; var s = f.Cross(n).Normalized(); marks.Add(new Transform3D(new Basis(f * (L * 0.53f), s.Cross(f), s * 0.055f), m), c, 5); } p = q; }
    }

    /// <summary>Figuren zum Ansehen (Selbsttest): Uniform, Waffe, Haltung, Ort, Blick, Phase, Eigenart</summary>
    public readonly List<(string kit, string wpn, string clip, float x, float z, float face, float ph, float tint)> Demo = new();
    void ShowDemo() { foreach (var q in Demo) Pose(q.clip, q.kit, q.wpn, Koerper(new Vector3(q.x, g.Stand(q.x, q.z), q.z), q.face, q.tint), q.ph, q.tint); }
    /// <summary>jeder Mann hat seine eigene Grösse und Statur</summary>
    static Transform3D Koerper(Vector3 p, float a, float tint) { float h = MathF.Abs(tint * 17.31f) % 1, b = MathF.Abs(tint * 41.7f) % 1, sy = 0.945f + 0.105f * h, sx = 0.955f + 0.105f * b; float c = MathF.Cos(a), n = MathF.Sin(a); return new Transform3D(new Vector3(c, 0, n) * sx, Vector3.Up * sy, new Vector3(-n, 0, c) * sx, p); }
    void Pose(string clip, string kit, string wpn, in Transform3D t, float phase, float tint) { var c = Man.Clips[clip]; float f = Mathf.PosMod(phase, 1) * c.Count; int i = (int)f % c.Count; Fig_(kit, wpn, t, c.Start + i, c.Start + (i + 1) % c.Count, f - (int)f, tint); }

    /// <summary>Reiter: das Pferd gehört zum Mann, bleibt nach dem Absitzen stehen und wird nach hinten geführt</summary>
    void Rider(Unit u, Soldier s, int i, float a, float sim, float dt)
    {
        if (!s.Riding || s.State != SS.Ok || s.MountI < 0) { Soldier_(u, s, i, a, dt, sim, null); return; } var m = u.Mounts[s.MountI]; var (t, c, ph) = HorseAt(m, a, Leap(s, a)); var f = Fg(s); Pose("ride", KitOf(u.Def, w.Year, i), Weapon(u, s, "pl_ulan"), t * new Transform3D(Basis.Identity, new Vector3(-0.1f, 1.56f + (c is "trot" or "gallop" ? 0.05f * MathF.Sin(ph * 12.57f) : 0), 0)), c is "trot" or "gallop" ? ph * 2 : 0, f.Tint); f.Ox = f.Oy = 0; f.Face = (float)m.H; if (Selected.Contains(u.Id) || Hover == u.Id) Mark(t.Origin.X, t.Origin.Z, 1.1f, 0, Selected.Contains(u.Id) ? Green : Hov(u));
    }
    static Fig Fg(Soldier s) { if (s.View is Fig f) return f; var r = new Random(s.Id * 7919); s.View = f = new Fig { Tint = (float)r.NextDouble(), Phase = (float)r.NextDouble(), Face = (float)s.Face }; return f; }
    static float Leap(Soldier? s, float a) { if (s is not { Climbing: true, ClimbK: "jump" }) return 0; float q = Mathf.Clamp((float)((s.ClimbT - (1 - a) * 0.05) / s.ClimbDur), 0, 1); return 4 * q * (1 - q); }
    (Transform3D t, string c, float ph) HorseAt(Mount m, float a, float leap = 0)
    {
        float x = (float)(m.PX + (m.X - m.PX) * a), z = (float)(m.PY + (m.Y - m.PY) * a), h = Lerp(m.PH, m.H, a), v = (float)m.V; string c = v < 0.35f ? "stand" : v < 2.4f ? "walk" : v < 5.2f ? "trot" : "gallop"; float ph = c == "stand" ? (float)w.Time / 6 + (float)m.X * 0.7f : (float)(m.Odo - (1 - a) * v * 0.05) / (c == "walk" ? 1.55f : c == "trot" ? 2.4f : 3.8f); if (leap > 0) { c = "gallop"; ph = 0.55f + 0.25f * leap; } return (Yaw(new Vector3(x, g.Stand(x, z) + leap * 1.0f, z), h), c, ph);
    }
    void Horses(Unit u, float a) { int i = 0; foreach (var m in u.Mounts) { i++; if (m.Dead || m.Bike) continue; if (m.PX == 0) { m.PX = m.X; m.PY = m.Y; m.PH = m.H; } var (t, c, ph) = HorseAt(m, a, Leap(m.Seat.Length > 0 ? m.Seat[0] : null, a)); Horse_(true, t, c, ph, (u.Id * 13 + i * 37) % 100 / 100f); } }
    /// <summary>Aufgesessene Geschützbedienung: Bänke auf der Pritsche, Protzkasten oder Zugpferd</summary>
    void Seat(Unit u, Soldier s, Fig f)
    {
        if (!tows.TryGetValue(u.Id, out var v)) return; int k = u.Men.IndexOf(s); var t = u.Tow!; var q = w.SeatOf(t, k); string kit = KitOf(u.Def, w.Year, k), ri = RifleOf(kit); f.Ox = f.Oy = 0; f.Face = (float)t.H;
        if (q.horse) { int hi = Math.Min(5, (int)Math.Round((q.fwd - 2.5) / 2.9) * 2 + (q.side < 0 ? 0 : 1)); Pose("ride", kit, "+S", v.Horse[hi] * new Transform3D(Basis.Identity, new Vector3(-0.1f, 1.5f, 0)), t.V > 2.4 ? (float)t.Odo : 0, f.Tint); }
        // wer keinen offenen Platz hat, sitzt im Fahrerhaus, unter der Plane oder im Begleitwagen und ist nicht zu sehen
        else if (t.Truck) { var sitze = v.Truck!.Plan.Seats; if (k >= sitze.Count) return; var st = sitze[k]; Pose("seat", kit, Math.Abs(st.yaw) > 0.1f ? "+S" : k == 0 || u.Def.Country == Country.IT && u.Def.Tons > 2 ? "" : ri, v.T * v.Truck.Body.Transform * new Transform3D(new Basis(Vector3.Up, st.yaw), st.p + Vector3.Up * 0.05f), 0, f.Tint); }
        else Pose("seat", kit, "+S", v.T * new Transform3D(Basis.Identity, new Vector3((float)q.fwd, 1.24f, (float)q.side)), 0, f.Tint);
    }
    void DrawTow(Unit u, float a, float sim)
    {
        var t = u.Tow!; tows.TryGetValue(u.Id, out var v);
        // der Wagen hat das Geschütz gewechselt: sein Modell geht mit
        if (v == null || v.Fuer != null && v.Fuer != t) { int alt = tows.Where(q => q.Value.Fuer == t && q.Key != u.Id).Select(q => q.Key).DefaultIfEmpty(-1).First(); if (v != null) { v.Truck?.QueueFree(); v.Limber?.QueueFree(); v.Second?.QueueFree(); } if (alt >= 0) { v = tows[alt]; tows.Remove(alt); } else v = new TowV { Odo = t.Odo }; tows[u.Id] = v; } v.Fuer = t; bool de = u.Side == Nation.DE; if (t.PX == 0) { t.PX = t.X; t.PY = t.Y; t.PH = t.H; } if (t.Dead) { Hide(v); return; }
        float x = (float)(t.PX + (t.X - t.PX) * a), z = (float)(t.PY + (t.Y - t.PY) * a), h = Lerp(t.PH, t.H, a), d = (float)(t.Odo - v.Odo); v.Odo = t.Odo; var f = new Vector2(MathF.Cos(h), MathF.Sin(h)); var r = new Vector2(-f.Y, f.X);
        if (t.Truck) { v.Truck ??= Attach(new VehicleModel(t.Modell ?? Zugmittel.Name(u.Def, de, w.Year))); v.Truck.Visible = true; v.T = Settle(x, z, h, 1.7f, 0.8f); v.Steer = Mathf.Lerp(v.Steer, t.V > 0.2 ? Mathf.Clamp((float)Math.Atan(t.Steer / t.V * 3.6), -0.55f, 0.55f) : 0, 0.12f); v.Truck.GroundAt ??= q => g.Roll(q.X, q.Z); { float gp = MathF.Asin(Mathf.Clamp(v.T.Basis.X.Y, -1, 1)), gr = MathF.Asin(Mathf.Clamp(v.T.Basis.Z.Y, -1, 1)), ac = (float)(t.V - v.V0) / Math.Max(sim, 0.01f); if (sim > 0) { v.Acc = Mathf.Lerp(v.Acc, Mathf.Clamp(ac, -2, 2), Math.Min(1, sim * 5)); v.V0 = (float)t.V; } Float(v.Sp, v.T.Origin.Y, gp + v.Acc * 0.018f, gr - (float)(t.V * t.Steer) * 0.022f, sim, 55, 5); v.Truck.Body.Position = new Vector3(0, v.Sp.Y, 0); v.Truck.Body.Rotation = new Vector3(Mathf.Clamp(v.Sp.R - gr, -0.07f, 0.07f), 0, Mathf.Clamp(v.Sp.P - gp, -0.07f, 0.07f)); } v.Truck.Transform = v.T; v.Truck.Roll(d, d, v.Steer); if (d > 0 && rnd.NextDouble() < d * 2) Rut(x, z, h, 1.5f, 0.82f, 0.22f); }
        else
        {
            v.Limber ??= Attach(new MeshInstance3D { Mesh = de ? limberDe : limberPl }); v.Limber.Visible = true; v.T = Settle(x, z, h, 0.5f, 0.7f); v.Limber.Transform = v.T; float mv = (float)t.V; string c = mv < 0.3f ? "stand" : mv < 2.4f ? "walk" : "trot";
            for (int i = 0; i < t.Pairs * 2; i++) { var o = new Vector2(x, z) + f * (2.5f + i / 2 * 2.9f) + r * (i % 2 == 0 ? -0.55f : 0.55f); float ph = c == "stand" ? (float)w.Time / 6 + i * 0.31f : (float)t.Odo / (c == "walk" ? 1.55f : 2.4f) + i * 0.31f; v.Horse[i] = Yaw(new Vector3(o.X, g.Stand(o.X, o.Y), o.Y), h + (c == "stand" ? 0.05f * MathF.Sin(i * 2.1f) : 0)); Horse_(false, v.Horse[i], c, ph, 0.3f + 0.12f * i); }
        }
        if (t.Second)
        {
            // Begleitwagen mit Munition und dem Rest der Bedienung: fährt in der Spur der Zugmaschine hinterher
            string cc = u.Def.Country switch { Country.FR => "fr_lkw", Country.UK => "uk_lkw", Country.IT => "it_lkw", Country.DE => "de_lkw", Country.SU => "su_lkw", Country.US => "us_lkw", _ => "pl_lkw" }; v.Second ??= Attach(new VehicleModel(cc)); v.Second.Visible = true; float x2 = (float)(t.SPX + (t.SX - t.SPX) * a), z2 = (float)(t.SPY + (t.SY - t.SPY) * a), h2 = Lerp(t.SPH, t.SH, a), d2 = (float)(t.S2 - v.Odo2); v.Odo2 = t.S2; v.Second.GroundAt ??= q => g.Roll(q.X, q.Z); v.Second.Transform = Settle(x2, z2, h2, 1.8f, 0.85f); if (d2 > 0) v.Second.Roll(d2, d2, Mathf.Clamp(Mathf.Wrap(h2 - v.H2, -Mathf.Pi, Mathf.Pi) / Math.Max(d2, 0.02f) * 3.4f, -0.5f, 0.5f)); v.H2 = h2;
        }
        int hu = t.Huelle?.Id ?? -1; if (Selected.Contains(u.Id) || Hover == u.Id || hu >= 0 && (Selected.Contains(hu) || Hover == hu)) Rahmen(x + f.X * (float)t.Mid, z + f.Y * (float)t.Mid, (float)t.Half + 0.3f, 1.5f, h, new Color(Selected.Contains(u.Id) || hu >= 0 && Selected.Contains(hu) ? Green : Hov(u), hu >= 0 && Selected.Contains(hu) ? 0.8f : 0.35f));
    }
    static void Hide(TowV v) { if (v.Second != null) v.Second.Visible = false; if (v.Truck != null) v.Truck.Visible = false; if (v.Limber != null) v.Limber.Visible = false; }
    readonly Dictionary<int, VehicleModel> bikes = new();
    void Bike(Unit u, float a, float sim, float dt, HashSet<int> used)
    {
        for (int b = 0; b < u.Mounts.Count; b++)
        {
            var mo = u.Mounts[b]; if (mo.Dead) continue; int key = u.Id * 8 + b; used.Add(key); if (!bikes.TryGetValue(key, out var m)) { AddChild(bikes[key] = m = new VehicleModel(u.Def.Model)); } if (mo.PX == 0) { mo.PX = mo.X; mo.PY = mo.Y; mo.PH = mo.H; } float x = (float)(mo.PX + (mo.X - mo.PX) * a), z = (float)(mo.PY + (mo.Y - mo.PY) * a); m.Transform = Settle(x, z, Lerp(mo.PH, mo.H, a), 0.7f, 0.5f); float d = (float)mo.V * sim; m.Roll(d, d);
            for (int j = 0; j < mo.Seat.Length; j++) { if (mo.Seat[j] is not { Riding: true, State: SS.Ok }) continue; var o = mo.Seat.Length == 1 ? new Vector3(-0.24f, 0.93f, 0) : j switch { 0 => new Vector3(-0.2f, 0.93f, -0.3f), 1 => new Vector3(-0.72f, 0.97f, -0.3f), _ => new Vector3(-0.35f, 0.55f, 0.81f) }; Pose(j == 0 ? "steer" : j == 1 ? "ride" : "seat", KitOf(u.Def, w.Year), mo.Seat.Length == 1 ? "+S" : RifleOf(KitOf(u.Def, w.Year)), m.Transform * new Transform3D(Basis.Identity, o), 0, 0.4f + 0.1f * j); } if (Selected.Contains(u.Id) || Hover == u.Id) Mark(x, z, 1.4f, 0, Selected.Contains(u.Id) ? Green : Hov(u));
        }
        for (int i = 0; i < u.Men.Count; i++) if (u.Men[i].State is not (SS.Dead or SS.Gone) && !u.Men[i].Riding) Soldier_(u, u.Men[i], i, a, dt, sim, null);
    }

    // ------------------------------------------------------------ Fahrzeuge und Geschütze

    Transform3D Settle(float x, float z, float h, float lx, float ly)
    {
        Vector2 f = Vector2.FromAngle(h), r = new(-f.Y, f.X), p = new(x, z); float S(float i, float j) { var q = p + f * lx * i + r * ly * j; return g.Roll(q.X, q.Y); } float a = S(1, -1), b = S(1, 1), c = S(-1, -1), d = S(-1, 1);
        var fw = new Vector3(f.X * 2 * lx, (a + b - c - d) / 2, f.Y * 2 * lx).Normalized(); var rt = new Vector3(r.X * 2 * ly, (b + d - a - c) / 2, r.Y * 2 * ly).Normalized(); var up = rt.Cross(fw).Normalized(); rt = fw.Cross(up); return new Transform3D(fw, up, rt, new Vector3(x, (a + b + c + d) / 4, z));
    }
    static float Lerp(double p, double c, float a) => (float)(p + M.AngleDiff(c, p) * a);
    void Vehicle(Unit u, float a, float sim, float dt)
    {
        if (!vehs.TryGetValue(u.Id, out var v)) { vehs[u.Id] = v = new Veh { M = new VehicleModel(u.Def.Look.Kind == "truck" ? u.Def.Id : u.Def.Model), Odo = u.Odo, H = u.Heading }; AddChild(v.M); } var m = v.M; var pl = m.Plan; var p = Pos(u, a); float h = Lerp(u.PH, u.Heading, a); m.Visible = true; m.GroundAt ??= q => g.Roll(q.X, q.Z); var ch = Settle(p.X, p.Z, h, pl.Half * 0.6f, pl.HalfTrack); m.Transform = ch; bool wheeled = !pl.Tracked; float gp = MathF.Asin(Mathf.Clamp(ch.Basis.X.Y, -1, 1)), gr = MathF.Asin(Mathf.Clamp(ch.Basis.Z.Y, -1, 1)); Float(v.Sp, ch.Origin.Y, gp, gr, sim, wheeled ? 60 : 85, wheeled ? 5.5f : 8);
        // Aufbau folgt dem Boden verzögert, dazu Nicken und Wanken aus der Fahrt und das Zittern des laufenden Motors
        float idle = u.Path.Count > 0 || u.V > 0.1 ? 1 : 0.35f, tr = MathF.Sin((float)w.Time * 71 + u.Id) * 0.0007f * idle; m.Body.Position = new Vector3(0, v.Sp.Y + tr * 2, 0); m.Body.Rotation = new Vector3((float)u.Roll * (wheeled ? 1.5f : 1) + Mathf.Clamp(gr - v.Sp.R, -0.05f, 0.05f) * -1, 0, (float)u.Pitch * (wheeled ? 1.4f : 1) + Mathf.Clamp(v.Sp.P - gp, -0.06f, 0.06f) + tr); m.Turret.Rotation = new Vector3(0, -Mathf.Wrap(Lerp(u.PAim, u.Aim, a) - h, -Mathf.Pi, Mathf.Pi), 0); if (!pl.HasTurret) { m.Turret.Rotation = Vector3.Zero; float gy = Mathf.Wrap(Lerp(u.PAim, u.Aim, a) - h, -Mathf.Pi, Mathf.Pi); m.Gun.Rotation = new Vector3(0, u.Def.Drive.Turret > 0.5 ? -gy : -Mathf.Clamp(gy, -0.45f, 0.45f), 0); } if (pl.Twin && !pl.TwinFree) { float ya = m.Turret.Rotation.Y; m.Turret.Rotation = new Vector3(0, Mathf.Clamp(ya, -1.2f, 2.3f), 0); }
        // jede Waffe richtet für sich: Bug- und Heck-MG schwenken im Kugellager, der zweite Turm folgt seinem eigenen Ziel
        for (int i = 0; i < u.Weapons.Length; i++)
        {
            var ws = u.Weapons[i]; if (ws.W.Sitz is "turm2" or "erker") { m.Turret2.Rotation = new Vector3(0, -Mathf.LerpAngle(-m.Turret2.Rotation.Y, (float)M.AngleDiff(ws.Aim, u.Heading), Math.Min(1, sim * 12)), 0); v.Rec2 = Math.Max(0, v.Rec2 - dt * 0.6f); m.Gun2.Position = pl.Gun2Pos - new Vector3(v.Rec2, 0, 0); continue; }
            int g0 = MgOf(pl, ws.W, 0), n = 0; foreach (var q in pl.Mgs) if (g0 >= 0 && q.Parent == pl.Mgs[g0].Parent) n++; for (int k = 0; k < Math.Max(1, n) && g0 >= 0; k++) { int j = MgOf(pl, ws.W, k); if (j < 0) break; var q = pl.Mgs[j]; v.MgRec[j % 8] = Math.Max(0, v.MgRec[j % 8] - dt * 0.55f); float rc = v.MgRec[j % 8], yaw = q.Yaw; if (ws.W.Sitz is "bug" or "wheck") yaw = (float)M.AngleDiff(ws.Aim, u.Heading); else if (ws.W.Sitz == "heck") yaw = (float)M.AngleDiff(ws.Aim, u.Aim); else if (ws.W.Sitz == "dach") yaw = (float)M.AngleDiff(ws.Aim, u.Heading); else if (ws.W.Sitz == "turmdach") yaw = (float)M.AngleDiff(ws.Aim, u.Aim); float cur = -m.Mgs[j].Rotation.Y; yaw = ws.W.Own ? Mathf.LerpAngle(cur, yaw, Math.Min(1, sim * 14)) : yaw; float el = 0; if (ws.W.Own && ws.Target >= 0 && w.Get(ws.Target) is { } tg) el = Mathf.Clamp((g.H((float)tg.X, (float)tg.Y) + 0.8f - p.Y - (float)ws.W.Mz) / Math.Max(4, (float)M.Hyp(tg.X - u.X, tg.Y - u.Y)), -0.2f, 0.25f); float zi = rc > 0.005f ? (float)(rnd.NextDouble() - 0.5) * 0.02f : 0; m.Mgs[j].Rotation = new Vector3(0, -yaw + zi, Mathf.Lerp(m.Mgs[j].Rotation.Z, el + zi, Math.Min(1, sim * 8))); m.Mgs[j].Position = q.Pos - new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw)) * rc; }
        }
        // Höhenrichten des Hauptrohrs
        { float el = 0; foreach (var ws in u.Weapons) if (!ws.W.Own && ws.Target >= 0 && w.Get(ws.Target) is { } tg) { float dd = Math.Max(5, (float)M.Hyp(tg.X - u.X, tg.Y - u.Y)); el = Mathf.Clamp((g.H((float)tg.X, (float)tg.Y) + 0.9f - p.Y - pl.GunHeight) / dd + dd * 0.00001f - m.Body.Rotation.Z, -0.14f, 0.3f); break; } if (u.Def.Werfer) el = u.Moving ? 0.02f : Math.Max(0.02f, (float)u.AimEl); v.El = Mathf.MoveToward(v.El, el, sim * 0.09f); m.Gun.Rotation = new Vector3(0, m.Gun.Rotation.Y, v.El); } v.Rec = Math.Max(0, v.Rec - dt * 0.55f); m.Slide.Position = new Vector3(-v.Rec * (pl.HasTurret ? 0.6f : 0.15f), 0, 0);
        float dh = (float)M.AngleDiff(u.Heading, v.H), dOdo = (float)(u.Odo - v.Odo); v.Odo = u.Odo; v.H = u.Heading; if ((dOdo != 0 || dh != 0) && p.DistanceSquaredTo(cam) < 260 * 260) { v.Steer = Mathf.Lerp(v.Steer, Mathf.Clamp(Math.Abs(dOdo) > 1e-4f ? MathF.Atan(dh / dOdo * pl.Half * 1.2f) : 0, -0.55f, 0.55f), 0.15f); m.Roll(dOdo + dh * pl.HalfTrack, dOdo - dh * pl.HalfTrack, v.Steer); }
        if (u.V > 0.3) { if (u.Lorry_()) g.Knicken(p.X, p.Z, pl.Half, pl.Wide, h, false); else g.Fell(p.X, p.Z, h, pl.Half + 0.1f, pl.Wide, null); } v.SinceRut += Math.Abs(dOdo) + Math.Abs(dh) * 0.8f; if (v.SinceRut > 0.42f) { v.SinceRut = 0; Rut(p.X, p.Z, h, pl.Half * 0.55f, pl.HalfTrack, pl.Tracked ? 0.36f : 0.22f); }
        // Luke: der Kommandant taucht erst ab, dann fällt der Deckel; beim Öffnen umgekehrt
        bool auf = u.Unbuttoned && !u.CmdrLost; if (!v.LidInit) { v.LidInit = true; v.Lid = v.Cmdr = auf ? 1 : 0; m.Lid(v.Lid); } if (auf) { v.Lid = Mathf.MoveToward(v.Lid, 1, sim / 0.8f); if (v.Lid > 0.75f || !m.HasLid) v.Cmdr = Mathf.MoveToward(v.Cmdr, 1, sim / 1.1f); } else { v.Cmdr = u.CmdrLost && v.Cmdr > 0 ? Mathf.MoveToward(v.Cmdr, 0, sim / 0.35f) : Mathf.MoveToward(v.Cmdr, 0, sim / 0.6f); if (v.Cmdr < 0.25f) v.Lid = Mathf.MoveToward(v.Lid, u.CmdrLost ? 0.8f : 0, sim / 0.55f); } if (m.HasLid) m.Lid(v.Lid); float tief = (1 - v.Cmdr * v.Cmdr * (3 - 2 * v.Cmdr)) * 0.85f;
        Crew(u, v, a, sim); if (Bediener(u, v, tief)) goto Weiter; if (u.Def.Deck > 0) { DeckCrew(u, v, sim); goto Weiter; } if (u.Armored && v.Cmdr > 0.02f && pl.Hatch != Vector3.Zero && p.DistanceSquaredTo(cam) < 200 * 200) { if (pl.Lid == "heck") { float e = tief / 0.85f; Pose("hecksitz", CrewOf(u), "", m.Turret.GlobalTransform * new Transform3D(Basis.Identity, pl.LidPos + new Vector3(-0.20f + 0.55f * e, 0.115f - 0.10f * e, 0)), (float)w.Time / 6 + u.Id * 0.37f, 0.5f); goto Weiter; } var t = (pl.HasTurret ? m.Turret.GlobalTransform : m.Body.GlobalTransform) * new Transform3D(Basis.Identity, pl.Hatch + new Vector3(0, (pl.OpenTop ? -1.02f : -1.13f) - (pl.OpenTop ? tief * 0.45f : tief), 0)); Pose("hatch", CrewOf(u), "", t, (float)w.Time / 6 + u.Id * 0.37f, 0.5f); if (pl.OpenTop && pl.HasTurret && !pl.Ring && u.Def.Crew > 2) Pose("hatch", CrewOf(u), "", t * new Transform3D(Basis.Identity, new Vector3(0.1f, -0.05f, -0.4f)), (float)w.Time / 7, 0.6f); } Weiter:
        if (Selected.Contains(u.Id) || Hover == u.Id) Rahmen(p.X, p.Z, pl.Half + 0.55f, pl.Wide + 0.6f, h, Selected.Contains(u.Id) ? Green : Hov(u));
    }
    /// <summary>Fahrer, Besatzung und Mitfahrer auf offenen Fahrzeugen; angehängtes Geschütz läuft hinterher</summary>
    void Crew(Unit u, Veh v, float a, float sim)
    {
        var m = v.M; var pl = m.Plan; bool de = u.Side == Nation.DE; var pos = m.Position; if (pl.Seats.Count > 0 && pos.DistanceSquaredTo(cam) < 260 * 260)
        {
            var bt = m.Body.GlobalTransform; int own = Eigene(u, pl), si = 0; void Sit(bool tk, string wpn, string clip = "seat") { if (si >= pl.Seats.Count) return; var s = pl.Seats[si++]; Pose(clip, tk ? CrewOf(u) : KitOf(u.Def, w.Year, si), wpn, bt * new Transform3D(new Basis(Vector3.Up, s.yaw), s.p + Vector3.Up * 0.05f), 0, 0.3f + 0.07f * si); }
            for (int i = 0; i < own; i++) Sit(u.Def.Look.Kind is "spw" or "tank", "", u.Def.Id == "de_sdkfz2" ? "steer" : "seat"); foreach (var q in u.Load) for (int i = 0; i < q.Men.Count; i++) if (Men.Able(q.Men[i])) Mitfahrer(q, q.Men[i], i, m, bt, own + q.Men[i].Platz);
        }
        var gun = u.Load.FirstOrDefault(q => q.Def.Mobility == "towed"); if (gun == null) { v.TrailId = 0; return; }
        if (!guns.TryGetValue(gun.Id, out var gv)) { guns[gun.Id] = gv = new GunV { M = new GunModel(gun.Def.Id, gun.Def.Model) }; AddChild(gv.M); }
        var f = m.Transform.Basis.X; float hk = pl.Hook is Vector3 h ? h.X : pl.Rear - 0.15f, L = (gun.Def.GunTl > 0 ? (float)gun.Def.GunTl : 2.6f) + (float)Zugmittel.Deichsel(gun.Def); var hook = new Vector2(pos.X + f.X * hk, pos.Z + f.Z * hk); if (v.TrailId != gun.Id) { v.TrailId = gun.Id; v.Trail = hook - new Vector2(f.X, f.Z).Normalized() * L; }
        var d = hook - v.Trail; var n = d.LengthSquared() < 0.01f ? new Vector2(f.X, f.Z).Normalized() : d.Normalized(); var at = hook - n * L; float go = at.DistanceTo(v.Trail) * Math.Sign((at - v.Trail).Dot(n)); v.Trail = at; gv.M.Visible = true; gv.M.Transform = Settle(at.X, at.Y, n.Angle() + Mathf.Pi, 0.5f, 0.6f); gv.M.Set(0, 0.03f, 0, 0, -go); gv.Odo = (float)gun.Odo; carried.Add(gun.Id);
    }
    readonly HashSet<int> carried = new();
    void Rut(float x, float z, float h, float back, float half, float width)
    {
        if (g.Flow.Near(x, z) && g.Flow.On(x, z, 1) != null) return; Vector2 f = Vector2.FromAngle(h), r = new(-f.Y, f.X); foreach (int s in new[] { -1, 1 }) { var q = new Vector2(x, z) - f * back + r * s * half; var n = g.Normal(q.X, q.Y); var fw = new Vector3(f.X, 0, f.Y); var rt = fw.Cross(n).Normalized(); fw = n.Cross(rt); rutQ.Enqueue((new Transform3D(rt * width, n, -fw, g.At(q.X, q.Y) + n * 0.035f), g.RoadDist(q.X, q.Y) < 3 ? 0.45f : 1)); if (rutQ.Count > 9000) rutQ.Dequeue(); } rutDirty = true;
    }
    /// <summary>Seitenrichtung gegen die Lafette, nur so weit wie das Geschütz wirklich schwenkt; Rundumlafetten drehen ganz</summary>
    static float YawOf(Unit u, float a, float h) { float y = Mathf.Wrap(Lerp(u.PAim, u.Aim, a) - h, -Mathf.Pi, Mathf.Pi), arc = (float)(u.Def.Drive.Arc ?? 0.6); return arc >= 3 ? y : Mathf.Clamp(y, -arc, arc); }
    /// <summary>Munition und Hülsen bleiben liegen, wo sie abgelegt wurden, auch wenn das Geschütz schwenkt; erst nach einem Stellungswechsel kommen sie an den neuen Platz</summary>
    static void Ablegen(GunV v, GunModel m) { if (v.Lager is not { } l || l.Origin.DistanceSquaredTo(m.Transform.Origin) > 2.6f * 2.6f) v.Lager = m.Transform; m.Ablage(v.Lager); }
    GunV Gun(Unit u, float a, float sim, float dt)
    {
        if (!guns.TryGetValue(u.Id, out var v)) { guns[u.Id] = v = new GunV { M = new GunModel(u.Def.Id, u.Def.Model) { Beiwerk = true }, Odo = u.Odo }; AddChild(v.M); } var m = v.M; bool towed = u.Def.Mobility == "towed"; var p = Pos(u, a); v.Rec = Math.Max(0, v.Rec - dt * (v.Rec > 0.4f ? 2.5f : 0.7f)); float dOdo = (float)(u.Odo - v.Odo); v.Odo = u.Odo;
        if (!towed) { /* aufgebaut ist die Waffe erst, wenn jemand daneben steht, nicht solange die Bedienung noch auf dem Wagen sitzt oder einsteigt */ bool up = !u.Moving && !u.Einsteigt && u.Men.Any(q => Men.Able(q) && q.Wagen == 0 && M.Hyp(q.X - u.X, q.Y - u.Y) < 2.2); m.Visible = up; if (!up) { v.Fuss = float.NaN; v.Lager = null; m.Ablage(null); }
            if (up)
            {
                // Bodenplatte und Dreibein bleiben stehen, nur Rohr und Zweibein schwenken; reicht der Schwenk des MG nicht, setzt die Bedienung das Dreibein um
                float am = Lerp(u.PAim, u.Aim, a); if (float.IsNaN(v.Fuss)) v.Fuss = am; float weg = Mathf.Wrap(am - v.Fuss, -Mathf.Pi, Mathf.Pi); if (!m.Mortar && Math.Abs(weg) > 0.40f) v.Setzt = true; if (v.Setzt) { v.Fuss += Mathf.Clamp(weg, -sim * 1.6f, sim * 1.6f); weg = Mathf.Wrap(am - v.Fuss, -Mathf.Pi, Mathf.Pi); if (Math.Abs(weg) < 0.03f) v.Setzt = false; }
                v.Yaw = weg; m.Transform = m.Mortar ? Yaw(p, v.Fuss) : Settle(p.X, p.Z, v.Fuss, 0.35f, 0.3f); Ablegen(v, m); float el = m.Mortar ? Mathf.Clamp((float)u.AimEl, 0.85f, 1.45f) : Mathf.Clamp((float)w.MgTilt(u), -0.15f, 0.25f); if (m.Mortar && u.AimEl < 0.5) el = 1.05f; m.Set(v.Yaw, el, v.Rec * (m.Mortar ? 0 : 0.05f), 1, 0); } return v; }
        float h = Lerp(u.PH, u.Heading, a); bool lim = u.Limbered; v.Open = Mathf.MoveToward(v.Open, lim || u.Moving || u.Limbering && u.Tow is not { State: TS.Coming } ? 0 : 1, sim * 0.35f); m.Visible = true;
        if (lim) { m.Transform = Settle(p.X, p.Z, h, 0.5f, 0.6f); m.Set(0, 0.03f, 0, 0, dOdo); v.Lager = null; }
        else { m.Transform = Settle(p.X, p.Z, h, 0.5f, 0.6f); m.Set(v.Yaw = YawOf(u, a, h), u.Indirect ? Math.Max(0.03f, (float)u.AimEl) : (float)u.AimEl, v.Rec, v.Open, dOdo, v.Lift = Mathf.MoveToward(v.Lift, u.Pushing && u.V > 0.02 ? 1 : 0, sim * 1.3f)); if (u.Pushing && u.V > 0.05) Ropes(u, m); if (v.Open > 0.98f && v.Lift <= 0) Ablegen(v, m); else if (v.Open < 0.5f) v.Lager = null; }
        if (Selected.Contains(u.Id) || Hover == u.Id) Rahmen(p.X, p.Z, 2.2f, 2.0f, (float)u.Heading, Selected.Contains(u.Id) ? Green : Hov(u)); return v;
    }
    readonly Batch ropes;
    /// <summary>Zugseile von der Achse über die Schulter der vorderen Männer</summary>
    void Ropes(Unit u, GunModel m)
    {
        for (int i = 4; i < Math.Min(6, u.Men.Count); i++) { var s = u.Men[i]; if (s.State != SS.Ok || !s.Moving) continue; var q = Men.PushSlot(u, i); if (M.Hyp(q.x - s.X, q.y - s.Y) > 0.8) continue; float h = (float)u.Heading; var b = new Vector3((float)s.X, g.Stand((float)s.X, (float)s.Y) + 1.22f, (float)s.Y) + new Vector3(MathF.Cos(h), 0, MathF.Sin(h)) * 0.10f; var a = m.Transform * new Vector3(0.15f, 0.55f, i % 2 == 0 ? -0.5f : 0.5f); var d = b - a; float L = d.Length(); d /= L; var up = d.Cross(Vector3.Up).Normalized(); ropes.Add(new Transform3D(new Basis(d * L, up, d.Cross(up)), a)); }
    }
    T Attach<T>(T n) where T : Node { AddChild(n); return n; }

    /// <summary>Staub und Auspuff, vom Teilchensystem 20-mal je Sekunde abgefragt</summary>
    public void Motoren(Sound s) { foreach (var (id, v) in vehs) { var u = w.Get(id); if (u == null || u.Dead || !v.M.Visible || u.Def.Speed <= 0) continue; s.Wagen(id, v.M.Position + Vector3.Up, (float)Math.Abs(u.V), u.Def.Mobility == "track", Mathf.Clamp(((float)u.Def.Look.Len - 3.2f) / 4, 0, 1)); } }
    public void Dust(Effects e, Vector3 cp)
    {
        foreach (var (id, v) in vehs) { var u = w.Get(id); if (u == null || !v.M.Visible || v.M.Position.DistanceSquaredTo(cp) > 220 * 220) continue; var pl = v.M.Plan; float k = Mathf.Clamp((float)u.V / 5, 0, 1); if (u.V > 0.5 && rnd.NextDouble() < 0.25 + k * 0.6) e.Trail(v.M.Transform * new Vector3(-pl.Half * 0.85f, 0.25f, (rnd.Next(2) * 2 - 1) * pl.HalfTrack), k, false); if (u.Def.Speed > 0 && rnd.NextDouble() < 0.10 + Math.Max(0, u.Acc) * 0.9) e.Trail(v.M.Transform * new Vector3(pl.Rear - 0.15f, 0.7f, 0), (float)Math.Max(0, u.Acc), true); }
        foreach (var v in tows.Values) if (v.Truck is { Visible: true } tm && v.Steer != 0 && tm.Position.DistanceSquaredTo(cp) < 220 * 220 && rnd.NextDouble() < 0.35) e.Trail(tm.Transform * new Vector3(-2, 0.25f, rnd.Next(2) * 1.6f - 0.8f), 0.5f, false);
        foreach (var (k, m) in bikes) if (w.Get(k / 8) is { Moving: true } && rnd.NextDouble() < 0.3 && m.Visible) e.Trail(m.Position + Vector3.Up * 0.2f, 0.3f, false);
    }

    // ------------------------------------------------------------ Bild

    readonly HashSet<int> bikesUsed = new();
    public void Update(Vector3 camera, float a, float dt, float sim)
    {
        cam = camera; foreach (var b in batches.Values) b.Clear(); marks.Clear(); ropes.Clear(); bikesUsed.Clear(); carried.Clear();
        foreach (var u in w.Units)
        {
            if (u.Dead) continue; if (u.PX == 0 && u.PY == 0) { u.PX = u.X; u.PY = u.Y; u.PH = u.Heading; u.PAim = u.Aim; foreach (var s in u.Men) { s.PX = s.X; s.PY = s.Y; } } bool show = Visible_(u);
            if (!show) { if (vehs.TryGetValue(u.Id, out var v0)) v0.M.Visible = false; if (guns.TryGetValue(u.Id, out var g0)) { g0.M.Visible = false; } if (u.Tow is { Dead: false, Huelle: { } hs } && Visible_(hs)) DrawTow(u, a, sim); else if (tows.TryGetValue(u.Id, out var t0)) Hide(t0); foreach (var q in u.Load) if (guns.TryGetValue(q.Id, out var g1)) { carried.Add(q.Id); g1.M.Visible = false; } continue; }
            if (Collide.IsVehicle(u)) { Vehicle(u, a, sim, dt); continue; } if (u.Def.Look.Kind == "moto") { Bike(u, a, sim, dt, bikesUsed); continue; } if (u.Tow != null) { if (u.Tow.Huelle is { } hs && !Visible_(hs)) { if (tows.TryGetValue(u.Id, out var t0)) Hide(t0); } else DrawTow(u, a, sim); } if (u.Mounts.Count > 0) Horses(u, a); GunV? gv = Men.IsCrew(u) && u.Def.Look.Kind != "atrifle" ? Gun(u, a, sim, dt) : null;
            if (u.FollowId > 0 && Selected.Contains(u.Id) && w.Get(u.FollowId) is { } ft) Rahmen((float)ft.X, (float)ft.Y, 3.6f, 2.2f, (float)ft.Heading, new Color(0.45f, 0.95f, 0.35f, 0.45f));
            for (int i = 0; i < u.Men.Count; i++) { var s = u.Men[i]; if (s.State is SS.Dead or SS.Gone) continue; if (u.Def.Mobility == "horse") Rider(u, s, i, a, sim, dt); else Soldier_(u, s, i, a, dt, sim, gv); }
        }
        foreach (var u in w.Abzug)
        {
            // Zugmittel ohne Geschütz fährt ab: dasselbe Modell weiterführen, damit nichts springt
            var t = u.Tow!; if (!tows.ContainsKey(u.Id) && tows.TryGetValue(t.VonId, out var alt)) { if (!t.VonBegleiter) { tows.Remove(t.VonId); tows[u.Id] = alt; } else if (alt.Second != null) { tows[u.Id] = new TowV { Truck = alt.Second, Odo = alt.Odo2 }; alt.Second = null; } }
            if (Visible_(u)) DrawTow(u, a, sim); else if (tows.TryGetValue(u.Id, out var t0)) Hide(t0);
        }
        foreach (int id in vehs.Keys.Where(id => w.Get(id) == null).ToList()) { if (!wreckIds.Contains(id)) vehs[id].M.QueueFree(); vehs.Remove(id); } foreach (int id in guns.Keys.Where(id => w.Get(id) == null && !carried.Contains(id)).ToList()) Verwaist(id); foreach (int id in tows.Keys.Where(id => w.Get(id) == null && !w.Abzug.Exists(q => q.Id == id)).ToList()) { tows[id].Truck?.QueueFree(); tows[id].Limber?.QueueFree(); tows[id].Second?.QueueFree(); tows.Remove(id); }
        foreach (var (k, m) in bikes.ToList()) { bool gone = w.Get(k / 8) == null; if (gone) { m.QueueFree(); bikes.Remove(k); } else m.Visible = bikesUsed.Contains(k); }
        if (Demo.Count > 0) ShowDemo();
        foreach (var f in w.FxList) if (f.Kind == "body")
        {
            int hsh = (int)(f.X0 * 131 + f.Y0 * 71); string dn = f.Z0 == 0 ? Ende[f.Z1 > 0 ? "sturz2" : new[] { "sturz0", "sturz1", "sturz3", "sturz0" }[Math.Abs(hsh / 7) % 4]] : "dead" + Math.Abs(hsh) % 3; var c = Man.Clips[dn]; bool de = f.Side == Nation.DE, log = f.DefId is "de_besatzung" or "pl_zaloga" or "fr_crew" or "uk_crew" or "it_crew"; float x = (float)f.X0, z = (float)f.Y0, age = (float)(w.Time - f.T0), bl = 0, up = 0, spin = 0; int fa = c.Start;
            if (f.Z0 > 0 && age < f.Z0) { float k = Math.Max(0, age) / (float)f.Z0; float L = (float)M.Hyp(f.X0 - f.X1, f.Y0 - f.Y1); x = Mathf.Lerp((float)f.X1, x, k); z = Mathf.Lerp((float)f.Y1, z, k); up = 4 * k * (1 - k) * (0.4f + L * 0.28f); spin = (1 - k) * 2.6f; }
            else if (f.Z0 == 0 && age < 0.95f && Man.Clips.TryGetValue(f.Z1 > 0 ? "sturz2" : new[] { "sturz0", "sturz1", "sturz3", "sturz0" }[Math.Abs(hsh / 7) % 4], out var sc) && !log)
            {
                // Sturz als eigene Bewegung, endet in der Lage, in der er liegen bleibt
                string sn = f.Z1 > 0 ? "sturz2" : new[] { "sturz0", "sturz1", "sturz3", "sturz0" }[Math.Abs(hsh / 7) % 4]; c = Man.Clips[Ende[sn]]; float k = Mathf.Clamp(age / 0.95f, 0, 1), q = k * (sc.Count - 1); int q0 = Math.Min((int)q, sc.Count - 2); float e2 = 1 - (1 - k) * (1 - k); x = Mathf.Lerp((float)f.X1, x, e2); z = Mathf.Lerp((float)f.Y1, z, e2); var n2 = Vector3.Up; string kt2 = f.DefId is { } di2 && Sim.Data.All.FirstOrDefault(z0 => z0.Id == di2) is { } fd2 ? KitOf(fd2, w.Year, 1 + Math.Abs(hsh) % 8) : de ? "de" : "pl"; Fig_(kt2, RifleOf(kt2), Yaw(new Vector3(x, g.Stand(x, z) - 0.02f, z), (float)f.Heading), sc.Start + q0, sc.Start + q0 + 1, q - q0, (Math.Abs(hsh) % 10) / 10f); continue;
            }
            var n = g.Normal(x, z); var fw = new Vector3(MathF.Cos((float)f.Heading), 0, MathF.Sin((float)f.Heading)); fw = (fw - n * n.Dot(fw)).Normalized(); var bs = new Basis(fw, n, fw.Cross(n)); if (spin != 0) bs = bs * new Basis(Vector3.Back, spin) * new Basis(Vector3.Up, spin * 0.6f);
            { string kt = f.DefId is { } di && Sim.Data.All.FirstOrDefault(z0 => z0.Id == di) is { } fd ? KitOf(fd, w.Year, 1 + Math.Abs(hsh) % 8) : de ? "de" : "pl"; Fig_(kt, log ? "" : RifleOf(kt), new Transform3D(bs, new Vector3(x, g.Stand(x, z) - 0.02f + up, z)), fa, c.Start, bl, (Math.Abs(hsh) % 10) / 10f); } if (age > 1 && new Vector2(x - cam.X, z - cam.Z).LengthSquared() < 60 * 60) Mark(x, z, 0.55f * Math.Min(1, age / 6), 3, new Color(0.11f, 0.012f, 0.01f, 0.55f));
        }
        else if (f.Kind == "tow" && f.R == 0) { var c = horse.Clips["dead"]; float x = (float)f.X0, z = (float)f.Y0; Horse_(true, Yaw(new Vector3(x, g.Stand(x, z), z), (float)f.Heading), "dead", 0, 0.4f); }
        else if (f.Kind == "tow" && f.R == 1 && !f.Hit) { int pairs = int.Parse(f.DefId ?? "1"); var d = new Vector2(MathF.Cos((float)f.Heading), MathF.Sin((float)f.Heading)); for (int i = 0; i < pairs * 2; i++) { var o = new Vector2((float)f.X0, (float)f.Y0) + d * (2.5f + i / 2 * 2.9f) + new Vector2(-d.Y, d.X) * (i % 2 == 0 ? -0.6f : 0.6f); Horse_(false, Yaw(new Vector3(o.X, g.Stand(o.X, o.Y), o.Y), (float)f.Heading + i * 1.3f), "dead", 0, 0.3f + 0.1f * i); } }
        Overlay(); foreach (var b in batches.Values) b.Push(); ropes.Push(); if (rutDirty) { rutDirty = false; ruts.Clear(); foreach (var (t, al) in rutQ) ruts.Add(t, default, al); ruts.Push(); }
        Herrenlos(sim); Shelters(); Wrecks(); FlyTurrets(sim);
    }
    readonly List<(GunModel m, float t, bool klein, Transform3D von, float roll)> verlassen = new();
    /// <summary>Waffe ohne Einheit: verladen und mitgenommen = weg; Bedienung gefallen = umgekippt, später verschwunden</summary>
    void Verwaist(int id)
    {
        var v = guns[id]; guns.Remove(id); bool mit = w.Units.Any(c => c.Load.Any(q => q.Id == id)); if (mit || !v.M.Visible || v.M.Mortar && v.Lager == null) { v.M.QueueFree(); return; }
        bool klein = float.IsFinite(v.Fuss); v.M.OhneBeilage(); verlassen.Add((v.M, 0, klein, v.M.Transform, (id % 2 == 0 ? 1 : -1) * (klein ? v.M.Mortar ? 1.25f : 1.05f : 0.10f)));
    }
    void Herrenlos(float sim)
    {
        for (int i = verlassen.Count - 1; i >= 0; i--)
        {
            var q = verlassen[i]; q.t += sim; verlassen[i] = q; float ende = q.klein ? 25 : 150; if (q.t > ende + 4) { q.m.QueueFree(); verlassen.RemoveAt(i); continue; } float k = Mathf.Clamp(q.t / 0.55f, 0, 1); k *= k; if (q.t < 0.8f) { q.m.Transform = q.von * new Transform3D(new Basis(Vector3.Right, q.roll * k), new Vector3(0, q.klein ? 0.03f * k : 0, 0)); if (!q.klein) q.m.Set(q.roll * 2.5f, -0.10f * k, 0, 1, 0); }
            if (q.t > ende) q.m.Position += Vector3.Down * sim * 0.35f;
        }
    }
    readonly HashSet<int> wreckIds = new(); static StandardMaterial3D? burnt;
    class Flying { public Node3D N = null!; public Vector3 V, Ax; public float W; } readonly List<Flying> fly = new();
    /// <summary>abgesprengter Turm: Wurf, Drehung, Aufprall mit kleinem Rückprall</summary>
    void FlyTurrets(float sim)
    {
        for (int i = fly.Count - 1; i >= 0; i--)
        {
            var t = fly[i]; t.V.Y -= 9.8f * sim; t.N.GlobalPosition += t.V * sim; t.N.GlobalRotate(t.Ax, t.W * sim); var p = t.N.GlobalPosition; float gh = g.H(p.X, p.Z) + 0.32f; if (p.Y > gh || t.V.Y > 0) continue; p.Y = gh; t.N.GlobalPosition = p; if (t.V.Y < -3.5f) { t.V = new Vector3(t.V.X * 0.45f, -t.V.Y * 0.22f, t.V.Z * 0.45f); t.W *= 0.5f; continue; }
            // liegt: aufrecht schief oder auf dem Dach
            var up = t.N.GlobalBasis.Y; var want = (up.Y >= 0 ? Vector3.Up : Vector3.Down) + new Vector3(0.18f, 0, 0.1f); var ax = up.Cross(want.Normalized()); if (ax.Length() > 0.01f) t.N.GlobalRotate(ax.Normalized(), up.AngleTo(want.Normalized())); if (up.Y < 0) t.N.GlobalPosition += Vector3.Up * 0.35f; fly.RemoveAt(i);
        }
    }
    void Wrecks()
    {
        foreach (var f in w.FxList) if (f.Kind == "tow" && (f.R == 2 || f.R == 1) && !wrecks.ContainsKey(f))
        {
            burnt ??= new StandardMaterial3D { VertexColorUseAsAlbedo = true, AlbedoColor = new Color(0.34f, 0.27f, 0.23f), Roughness = 1 }; Node3D n; float x = (float)f.X0, z = (float)f.Y0, h = (float)f.Heading; if (f.R == 1 && !f.Hit) { n = new MeshInstance3D { Mesh = f.Side == Nation.DE ? limberDe : limberPl }; AddChild(n); n.Transform = Settle(x, z, h, 0.5f, 0.7f) * new Transform3D(new Basis(Vector3.Right, 0.22f), Vector3.Down * 0.1f); }
            else { var m = new VehicleModel(f.R == 2 ? w.Army(f.Side) switch { Country.DE => "de_krad", Country.UK => "uk_moto", Country.IT => "it_moto", Country.SU => "su_moto", Country.US => "us_moto", _ => "pl_sokol" } : Sim.Data.All.FirstOrDefault(q => q.Id == w.Get(f.UnitId)?.Def.Id) is { } td ? Zugmittel.Name(td, f.Side == Nation.DE, w.Year) : f.Side == Nation.DE ? "de_sdkfz10" : "pl_lkw_offen"); AddChild(m); m.Transform = Settle(x, z, h, 1, 0.6f); if (f.R == 2) m.Transform *= new Transform3D(new Basis(Vector3.Right, 0.5f), Vector3.Zero); foreach (var q in m.FindChildren("*", "GeometryInstance3D", true, false)) ((GeometryInstance3D)q).MaterialOverride = burnt; n = m; } wrecks[f] = n;
        }
        foreach (var f in w.FxList) if (f.Kind == "wreck" && f.DefId != null && !wrecks.ContainsKey(f))
        {
            VehicleModel m; if (vehs.TryGetValue(f.UnitId, out var v)) { m = v.M; vehs.Remove(f.UnitId); } else { m = new VehicleModel(Sim.Data.ById(f.DefId!) is { Look.Kind: not "truck" } fd ? fd.Model : f.DefId!); AddChild(m); } m.Transform = Settle((float)f.X0, (float)f.Y0, (float)f.Heading, m.Plan.Half * 0.6f, m.Plan.HalfTrack); m.Position += Vector3.Down * 0.06f; m.Visible = true; if (f.Z0 == 0) m.Lid(1); wrecks[f] = m; burnt ??= new StandardMaterial3D { VertexColorUseAsAlbedo = true, AlbedoColor = new Color(0.34f, 0.27f, 0.23f), Roughness = 1 }; foreach (var n in m.FindChildren("*", "GeometryInstance3D", true, false)) ((GeometryInstance3D)n).MaterialOverride = burnt; if (f.Z0 > 0 && m.Plan.HasTurret && w.Time - f.T0 < 2) { fly.Add(new Flying { N = m.Turret, V = new Vector3((float)rnd.NextDouble() * 5 - 2.5f, 8.5f + (float)rnd.NextDouble() * 4, (float)rnd.NextDouble() * 5 - 2.5f), Ax = new Vector3((float)rnd.NextDouble() - 0.5f, 0.2f, (float)rnd.NextDouble() - 0.5f).Normalized(), W = 2.2f + (float)rnd.NextDouble() * 2.5f }); m.Gun.Rotation = new Vector3(0, 0, -0.1f); continue; } int s = f.UnitId % 4; m.Turret.Rotation += new Vector3(0, s * 0.7f - 1, 0); if (s == 1) { m.Turret.Position += new Vector3(-0.25f, 0.05f, 0.35f); m.Turret.Rotation += new Vector3(0.14f, 0, 0.08f); } m.Gun.Rotation = new Vector3(0, 0, -0.12f);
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
    /// <summary>nach den Zielmarken des Spiels aufrufen: erst dann wird gezeichnet</summary>
    public void MarkenZeigen() => marks.Push();
    public void MarkAt(float x, float z, float s, float kind, Color c, float yaw = 0, float sz = 0) => Mark(x, z, s, kind, c, yaw, sz);
}
static class UnitExt { public static bool Lorry_(this Unit u) => u.Lorry != null; }
