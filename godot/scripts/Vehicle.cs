using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;

namespace NationenUndKrieg;

/// <summary>
/// Bauplan eines Fahrzeugs: Netze mit Platz im Aufbau; wird je Typ einmal geladen und danach nur noch aufgestellt.
/// Die Netze liegen in data/modelle/*.mdl und stammen aus tools/fahrzeuge (gelieferte GLB-Modelle und eigene Baupläne nach Massen und Fotos); nur die beiden Lastwagen baut Truck.cs.
/// </summary>
public partial class VehiclePlan
{
    public class Part { public int Parent; /* 0 fest, 1 Aufbau, 2 Turm, 3 Kanone, 4 Rad, 5 zweiter Turm, 6 dessen Waffe */ public Mesh Mesh = null!; public Vector3 Pos; public float R; public int Side; public bool Steer; }
    public readonly List<Part> Parts = new(); public Vector3 TurretPos, GunPos, Hatch, Turret2Pos, Gun2Pos, Muzzle; public Vector3? Muzzle2, Hook; public bool TwinFree, HasTurret, Tracked, OpenTop, Ring, Twin, Cab; /** Höhe der Bordwand über dem Boden der Pritsche, 0 = unbekannt */ public float Bord; public float GunHeight, MuzzleX, HalfTrack, Half = 2.9f, Wide = 1.4f, Rear = -3; public readonly List<Vector2> Loop = new(); public float LoopLen; public int Links; public Mesh? Link;
    /// <summary>Sitzplätze: Lage und Blickrichtung (0 = nach vorn); der erste gehört dem Fahrer</summary>
    public readonly List<(Vector3 p, float yaw)> Seats = new();
    /// <summary>einzelne Maschinengewehre: Träger (1 Wanne, 2 Turm, 3 Kanone), Drehpunkt, Länge, Grundrichtung; dazu Luke: Lage, Halbmesser, Art</summary>
    public class MgPart { public int Parent; /** Luken-MG */ public bool Dach; public Vector3 Pos; public float L, Yaw; public Mesh Mesh = null!; } public readonly List<MgPart> Mgs = new(); public Vector3 LidPos; public float LidR; public Vector2 LidHalf; public string Lid = "";
    static readonly Dictionary<string, VehiclePlan> plans = new(); public static VehiclePlan Of(string id) => plans.TryGetValue(id, out var p) ? p : plans[id] = new VehiclePlan(id);

    readonly Color Grey; public Color Paint; readonly bool german; public bool German => german; readonly string id;
    static readonly Color Dark = new(0.012f, 0.012f, 0.013f), Steel = new(0.10f, 0.095f, 0.09f, 0.5f), Rubber = new(0.028f, 0.027f, 0.026f), Rust = new(0.075f, 0.048f, 0.036f), White = new(0.62f, 0.61f, 0.57f);
    static double D(JsonElement e, string k, double def = 0) => e.TryGetProperty(k, out var q) && q.ValueKind == JsonValueKind.Number ? q.GetDouble() : def;
    static double[] A(JsonElement e) => e.EnumerateArray().Select(q => q.GetDouble()).ToArray();
    void Inst(int parent, MeshKit k, Material m) => Parts.Add(new Part { Parent = parent, Mesh = k.Build(m) });

    static JsonElement root; public static JsonElement Geo(string id) { if (root.ValueKind == JsonValueKind.Undefined) root = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://data/vehiclegeo.json")).RootElement; return root.GetProperty(id.Contains("_lkw") && id[..2] != "de" ? "pl_lkw" : id.Replace("_offen", "")); }
    VehiclePlan(string id)
    {
        bool v6 = id.StartsWith("v6_"); if (v6) id = id[3..]; this.id = id; german = id.StartsWith("de_"); { var (r, g, b) = Sim.Armies.Paint(id); Paint = Grey = new(r, g, b); } var file = "res://data/modelle/" + id + ".mdl";
        if (v6 && Fleet41()) return;
        if (Lastwagen(id)) { MeshKit.Lack = Paint; Lkw(Arten[id.Replace("_offen", "")], Ground.Mat(1.15f, 0.6f), Ground.Mat(6f, 0.42f), id.EndsWith("_offen") || id == "su_gaz"); MeshKit.Lack = null; } else if (Godot.FileAccess.FileExists(file)) { Load(file); MeshKit.Lack = Paint; Zubehoer(); MeshKit.Lack = null; } else { MeshKit.Lack = Paint; Truck(Geo(id), Ground.Mat(1.15f, 0.6f), Ground.Mat(6f, 0.42f), id.EndsWith("_offen")); MeshKit.Lack = null; }
    }

    /// <summary>gepacktes Modell: Kopf als JSON, danach je Netz Lage (16 Bit), Normale, Farbe und Dreiecke; x vorn, y rechts, z oben</summary>
    /** Räder zeigen beide Seiten: die Scheiben der eigenen Baupläne sind nach innen gewickelt und wären von aussen unsichtbar */ static Shader? beidseitig;
    void Load(string file)
    {
        using var ms = new MemoryStream(); using (var gz = new GZipStream(new MemoryStream(Godot.FileAccess.GetFileAsBytes(file)), CompressionMode.Decompress)) gz.CopyTo(ms); var b = ms.GetBuffer(); int hl = BitConverter.ToInt32(b, 0), o = 4 + hl; var g = JsonDocument.Parse(new ReadOnlyMemory<byte>(b, 4, hl)).RootElement;
        Vector3 P3(JsonElement e) { var q = A(e); return new((float)q[0], (float)q[2], (float)q[1]); } Vector3? Opt(string k) => g.TryGetProperty(k, out var e) ? P3(e) : null;
        if (g.TryGetProperty("paint", out var pt)) { var q = A(pt); Paint = new((float)q[0], (float)q[1], (float)q[2]); }
        var nets = new List<(Vector3[] v, Vector3[] n, Color[] c, int[] i)>();
        foreach (var n in g.GetProperty("nets").EnumerateArray())
        {
            int nv = n.GetProperty("v").GetInt32(), ni = n.GetProperty("i").GetInt32(); var lo = A(n.GetProperty("lo")); double s = n.GetProperty("s").GetDouble(); var v = new Vector3[nv]; var nn = new Vector3[nv]; var c = new Color[nv]; var ix = new int[ni]; int on = o + nv * 6, oc = on + nv * 3, oi = oc + nv * 4;
            for (int k = 0; k < nv; k++) { v[k] = new((float)(lo[0] + s * BitConverter.ToUInt16(b, o + k * 6)), (float)(lo[2] + s * BitConverter.ToUInt16(b, o + k * 6 + 4)), (float)(lo[1] + s * BitConverter.ToUInt16(b, o + k * 6 + 2))); nn[k] = new Vector3((sbyte)b[on + k * 3], (sbyte)b[on + k * 3 + 2], (sbyte)b[on + k * 3 + 1]).Normalized(); float F(int q) { float x = b[oc + k * 4 + q] / 255f; return x * x; } c[k] = new(F(0), F(1), F(2), b[oc + k * 4 + 3] / 255f); }
            Buffer.BlockCopy(b, oi, ix, 0, ni * 4); o = oi + ni * 4; nets.Add((v, nn, c, ix));
        }
        var mats = new Dictionary<int, ShaderMaterial>(); ShaderMaterial Mt(int kind) { if (mats.TryGetValue(kind, out var m)) return m; m = kind switch { 0 => Ground.Mat(1.15f, 0.6f), 1 => Ground.Mat(0.01f, 0.5f), 3 => Ground.Mat(50f, 0.30f), _ => Ground.Mat(6f, 0.42f) }; if (kind == 1) m.SetShaderParameter("low", 0f); if (kind == 2) m.Shader = beidseitig ??= new Shader { Code = m.Shader.Code.Replace("shader_type spatial;", "shader_type spatial;\nrender_mode cull_disabled;") }; return mats[kind] = m; }
        var built = new Dictionary<(int, int), ArrayMesh>(); ArrayMesh Net(int i, int kind) { if (built.TryGetValue((i, kind), out var m)) return m; var q = nets[i]; var ar = new Godot.Collections.Array(); ar.Resize((int)Mesh.ArrayType.Max); ar[(int)Mesh.ArrayType.Vertex] = q.v; ar[(int)Mesh.ArrayType.Normal] = q.n; ar[(int)Mesh.ArrayType.Color] = q.c; ar[(int)Mesh.ArrayType.TexUV] = q.c.Select(f => Tarnung.Uv(f, Paint)).ToArray(); ar[(int)Mesh.ArrayType.Index] = q.i; m = new ArrayMesh(); m.Flaeche(ar); m.SurfaceSetMaterial(0, Mt(kind)); return built[(i, kind)] = m; }
        foreach (var e in g.GetProperty("parts").EnumerateArray()) { int par = e.GetProperty("p").GetInt32(); Parts.Add(new Part { Parent = par, Mesh = Net(e.GetProperty("n").GetInt32(), par <= 1 ? 0 : par == 4 ? 2 : 1), Pos = P3(e.GetProperty("o")), R = Math.Max(0.05f, (float)D(e, "r")), Side = e.GetProperty("s").GetInt32(), Steer = e.GetProperty("l").GetBoolean() }); }
        if (g.TryGetProperty("mgs", out var mg)) foreach (var e in mg.EnumerateArray()) Mgs.Add(new MgPart { Dach = e.TryGetProperty("d", out _), Parent = e.GetProperty("p").GetInt32(), Pos = P3(e.GetProperty("o")), L = (float)D(e, "L"), Yaw = (float)D(e, "y"), Mesh = Net(e.GetProperty("n").GetInt32(), 1) }); if (g.TryGetProperty("luke", out var lk)) { LidPos = new((float)lk[0].GetDouble(), (float)lk[2].GetDouble(), (float)lk[1].GetDouble()); LidR = (float)lk[3].GetDouble(); Lid = lk[4].GetString()!; LidHalf = lk.GetArrayLength() > 6 ? new((float)lk[5].GetDouble(), (float)lk[6].GetDouble()) : new(LidR, LidR); }
        HasTurret = g.TryGetProperty("turret", out _); TurretPos = Opt("turret") ?? Vector3.Zero; GunPos = Opt("gun") ?? Vector3.Zero; Turret2Pos = Opt("turret2") ?? Vector3.Zero; Gun2Pos = Opt("gun2") ?? Vector3.Zero; Twin = g.TryGetProperty("turret2", out _); TwinFree = Twin && Math.Abs(Turret2Pos.X - TurretPos.X) > 0.5f; Muzzle = Opt("muzzle") ?? Vector3.Zero; Muzzle2 = Opt("muzzle2"); Hatch = Opt("hatch") ?? Vector3.Zero; GunHeight = TurretPos.Y + GunPos.Y; MuzzleX = GunPos.X + Muzzle.X;
        bool B(string k) => g.TryGetProperty(k, out var e) && e.ValueKind == JsonValueKind.True; Tracked = B("tracked"); OpenTop = B("open"); Ring = B("ring"); Cab = B("kabine"); Half = (float)D(g, "half", 2.5); Wide = (float)D(g, "wide", 1); Rear = (float)D(g, "rear", -2.5); HalfTrack = (float)D(g, "tc", Wide - 0.15f); if (g.TryGetProperty("hook", out var hk)) { var q = A(hk); Hook = new((float)q[0], (float)q[1], 0); }
        if (g.TryGetProperty("seats", out var se)) foreach (var e in se.EnumerateArray()) { var q = A(e); Seats.Add((new((float)q[0], (float)q[2], (float)q[1]), q.Length > 3 ? (float)q[3] : 0)); }
        if (g.TryGetProperty("loop", out var lp)) { foreach (var e in lp.EnumerateArray()) { var q = A(e); Loop.Add(new((float)q[0], (float)q[1])); } for (int i = 0; i < Loop.Count; i++) LoopLen += Loop[i].DistanceTo(Loop[(i + 1) % Loop.Count]); Links = g.GetProperty("links").GetInt32(); Link = Net(g.GetProperty("link").GetInt32(), 3); /* eigener Staubwert: sonst verschwindet die Kette in der Wüste farblich im Boden */ }
    }
}

/// <summary>Aufgestelltes Fahrzeug nach einem Bauplan</summary>
public partial class VehicleModel : Node3D
{
    public readonly VehiclePlan Plan; public readonly Node3D Body = new(), Turret = new(), Gun = new(), Slide = new(), Turret2 = new(), Gun2 = new(); public readonly List<Node3D> Mgs = new(); readonly List<(Node3D n, int s)> lids = new(); float lid; readonly List<(Node3D n, VehiclePlan.Part p)> wheels = new(); readonly MultiMesh[] tracks = new MultiMesh[2]; float odoL, odoR; float[]? buf; public float HalfTrack => Plan.HalfTrack;
    public VehicleModel(string id)
    {
        Plan = VehiclePlan.Of(id); AddChild(Body); Body.AddChild(Turret); Turret.Position = Plan.TurretPos; Turret.AddChild(Gun); Gun.Position = Plan.GunPos; Gun.AddChild(Slide); if (Plan.Twin) { Body.AddChild(Turret2); Turret2.Position = Plan.Turret2Pos; Turret2.AddChild(Gun2); Gun2.Position = Plan.Gun2Pos; }
        foreach (var p in Plan.Parts) { var n = new MeshInstance3D { Mesh = p.Mesh, Position = p.Pos }; (p.Parent switch { 1 => Body, 2 => Turret, 3 => Slide, 5 => Turret2, 6 => Gun2, _ => this }).AddChild(n); if (p.Parent == 4) wheels.Add((n, p)); }
        foreach (var q in Plan.Mgs) { var n = new Node3D { Position = q.Pos, Rotation = new Vector3(0, -q.Yaw, 0) }; n.AddChild(new MeshInstance3D { Mesh = q.Mesh }); (q.Parent switch { 1 => Body, 2 => Turret, _ => Gun }).AddChild(n); Mgs.Add(n); } MeshKit.Lack = Plan.Paint; Lids(); MeshKit.Lack = null; Tarnung.Anlegen(this, Tarnung.Fuer(id), Plan.Half, this);
        if (Plan.Link != null) for (int i = 0; i < 2; i++) { tracks[i] = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Plan.Link, InstanceCount = Plan.Links }; AddChild(new MultiMeshInstance3D { Multimesh = tracks[i], CustomAabb = new Aabb(new Vector3(-4, -1, -3), new Vector3(8, 4, 6)) }); } Roll(0, 0);
    }
    static readonly Dictionary<string, Mesh> lidMesh = new();
    /// <summary>Lukendeckel mit Scharnier, Griff und gepolsterter Innenseite; darunter die dunkle Öffnung</summary>
    void Lids()
    {
        if (Plan.Lid == "") return; float r = Plan.LidR; bool de = Plan.German; var host = Plan.HasTurret ? Turret : Body; Color c = Plan.Paint, inn = new(0.33f, 0.32f, 0.27f), pad = new(0.055f, 0.038f, 0.026f), st = new(0.10f, 0.095f, 0.09f, 0.5f); string key = $"{Plan.Lid}{r:0.000}{c.ToHtml()}";
        if (!lidMesh.TryGetValue("o" + key, out var hole)) { var k = new MeshKit(); int N = 26; for (int i = 0; i < N; i++) { float a = Mathf.Tau * i / N, b = Mathf.Tau * (i + 1) / N; var ca = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * r; var cb = new Vector3(MathF.Cos(b), 0, MathF.Sin(b)) * r; k.Tri(Vector3.Zero, ca, cb, Vector3.Up, new Color(0.008f, 0.008f, 0.009f)); k.Quad(ca, cb, cb * 1.09f + Vector3.Up * 0.012f, ca * 1.09f + Vector3.Up * 0.012f, Vector3.Up, c.Darkened(0.25f)); } lidMesh["o" + key] = hole = k.Build(Ground.Mat(0.01f, 0.5f)); }
        Mesh Half(int s)
        {
            // Deckel liegt um den Ursprung (Scharnierachse = x), offen nach -z bzw. +z; s = 0 ganzer Deckel nach hinten
            if (lidMesh.TryGetValue(key + s, out var m)) return m; var k = new MeshKit(); int N = 16; var o = new List<Vector3>(); float R = r * 1.04f; if (s == 0) for (int i = 0; i < N * 2; i++) { float a = Mathf.Tau * i / (N * 2); o.Add(new Vector3(MathF.Cos(a) * R + R, 0, MathF.Sin(a) * R)); } else for (int i = 0; i <= N; i++) { float a = Mathf.Pi * i / N; o.Add(new Vector3(MathF.Cos(a) * R, 0, -s * (R - MathF.Sin(a) * R))); } if (s != 0) { o.Clear(); for (int i = 0; i <= N; i++) { float a = Mathf.Pi * i / N; o.Add(new Vector3(MathF.Cos(a) * R, 0, s * MathF.Sin(a) * R - s * R)); } }
            var mid = o.Aggregate(Vector3.Zero, (p, q) => p + q) / o.Count; const float T = 0.022f; for (int i = 0; i < o.Count; i++) { var a = o[i]; var b = o[(i + 1) % o.Count]; k.Tri(mid + Vector3.Up * (T + 0.008f), a + Vector3.Up * T, b + Vector3.Up * T, Vector3.Up, c); k.Tri(mid, a, b, Vector3.Down, inn); k.Quad(a, b, b + Vector3.Up * T, a + Vector3.Up * T, (a + b) / 2 - mid, c); var a2 = mid + (a - mid) * 0.62f; var b2 = mid + (b - mid) * 0.62f; k.Tri(mid + Vector3.Down * 0.022f, a2 + Vector3.Down * 0.018f, b2 + Vector3.Down * 0.018f, Vector3.Down, pad); k.Quad(a2, b2, b2 + Vector3.Down * 0.018f, a2 + Vector3.Down * 0.018f, a2 - mid, pad); }
            if (s == 0) { foreach (int e in new[] { -1, 1 }) k.Rod(new Vector3(-0.012f, 0.012f, e * R * 0.42f - 0.04f), new Vector3(-0.012f, 0.012f, e * R * 0.42f + 0.04f), 0.016, st, 8); k.Rod(new Vector3(R * 1.45f, T + 0.03f, -0.05f), new Vector3(R * 1.45f, T + 0.03f, 0.05f), 0.007, st, 6); } else { foreach (int e in new[] { -1, 1 }) k.Rod(new Vector3(e * R * 0.30f - 0.035f, 0.012f, s * 0.006f), new Vector3(e * R * 0.30f + 0.035f, 0.012f, s * 0.006f), 0.014, st, 8); k.Rod(new Vector3(-0.04f, T + 0.026f, -s * R * 0.72f), new Vector3(0.04f, T + 0.026f, -s * R * 0.72f), 0.006, st, 6); }
            return lidMesh[key + s] = k.Build(Ground.Mat(0.01f, 0.5f));
        }
        if (Plan.Lid == "heck")
        {
            // Turmhecktür (R35, H35): klappt nach unten und dient als Sitz
            var root = new Node3D { Position = Plan.LidPos, Rotation = new Vector3(0, 0, 0.22f) }; host.AddChild(root); var k = new MeshKit(); k.Box(-0.030, 0.0, -r, r, 0, r * 1.15, c, 0.01); k.Box(0.0, 0.012, -r * 0.8, r * 0.8, 0.02, r * 1.0, pad, 0.006); k.Rod(new Vector3(-0.045f, r * 0.8f, -0.05f), new Vector3(-0.045f, r * 0.8f, 0.05f), 0.007, st, 6); var h2 = new MeshKit(); h2.Box(0.004, 0.02, -r * 0.92, r * 0.92, 0.02, r * 1.08, new Color(0.008f, 0.008f, 0.009f), 0); root.AddChild(new MeshInstance3D { Mesh = h2.Build(Ground.Mat(0.01f, 0.5f)) }); var d = new MeshInstance3D { Mesh = k.Build(Ground.Mat(0.01f, 0.5f)) }; root.AddChild(d); lids.Add((d, 9)); return;
        }
        if (Plan.Lid == "eckig")
        {
            // rechteckiger Klappdeckel, Scharnier hinten; die Öffnung darunter passt genau
            float hx = Plan.LidHalf.X, hz = Plan.LidHalf.Y; string kq = $"q{hx:0.00}{hz:0.00}{c.ToHtml()}"; if (!lidMesh.TryGetValue(kq, out var dm))
            {
                var k = new MeshKit(); k.Box(0, hx * 2, -hz, hz, 0, 0.022, c, 0.006); k.Box(0.05, hx * 2 - 0.05, -hz + 0.05, hz - 0.05, -0.020, 0.002, pad, 0.006); k.Box(0.01, hx * 2 - 0.01, -hz + 0.01, hz - 0.01, -0.003, 0.001, inn, 0); foreach (int e in new[] { -1, 1 }) { k.Rod(new Vector3(-0.010f, 0.012f, e * hz * 0.55f - 0.045f), new Vector3(-0.010f, 0.012f, e * hz * 0.55f + 0.045f), 0.015, st, 8); k.Box(0.0, 0.11, e * hz * 0.55f - 0.022, e * hz * 0.55f + 0.022, 0.020, 0.032, c, 0.004); } k.Rod(new Vector3(hx * 1.7f, 0.052f, -0.05f), new Vector3(hx * 1.7f, 0.052f, 0.05f), 0.007, st, 6); foreach (int e in new[] { -1, 1 }) k.Rod(new Vector3(hx * 1.7f, 0.02f, e * 0.05f), new Vector3(hx * 1.7f, 0.052f, e * 0.05f), 0.007, st, 6); lidMesh[kq] = dm = k.Build(Ground.Mat(0.01f, 0.5f));
                var o = new MeshKit(); o.Box(-hx + 0.012, hx - 0.012, -hz + 0.012, hz - 0.012, -0.010, 0.006, new Color(0.008f, 0.008f, 0.009f), 0); foreach (int e in new[] { -1, 1 }) { o.Box(-hx, hx, e * hz - 0.012, e * hz + 0.012, -0.012, 0.010, c.Darkened(0.2f), 0.003); o.Box(e * hx - 0.012, e * hx + 0.012, -hz, hz, -0.012, 0.010, c.Darkened(0.2f), 0.003); } lidMesh["o" + kq] = o.Build(Ground.Mat(0.01f, 0.5f));
            }
            host.AddChild(new MeshInstance3D { Mesh = lidMesh["o" + kq], Position = Plan.LidPos + Vector3.Up * 0.006f }); var n = new MeshInstance3D { Mesh = dm, Position = Plan.LidPos + new Vector3(-hx, 0.012f, 0) }; host.AddChild(n); lids.Add((n, 0)); Lid(0); return;
        }
        host.AddChild(new MeshInstance3D { Mesh = hole, Position = Plan.LidPos + Vector3.Up * 0.004f }); if (Plan.Lid == "zwei") foreach (int s in new[] { -1, 1 }) { var n = new MeshInstance3D { Mesh = Half(s), Position = Plan.LidPos + new Vector3(0, 0.008f, s * r * 1.04f) }; host.AddChild(n); lids.Add((n, s)); } else { var n = new MeshInstance3D { Mesh = Half(0), Position = Plan.LidPos + new Vector3(-r * 1.04f, 0.008f, 0) }; host.AddChild(n); lids.Add((n, 0)); } Lid(0);
    }
    /// <summary>Öffnung der Luke von 0 (zu) bis 1 (offen)</summary>
    public void Lid(float q) { lid = q; float e = q * q * (3 - 2 * q); foreach (var (n, s) in lids) n.Rotation = s == 9 ? new Vector3(0, 0, e * 1.45f) : s == 0 ? new Vector3(0, 0, e * 1.92f) : new Vector3(s * e * 1.75f, 0, 0); } public bool HasLid => lids.Count > 0;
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
                Vector2 a = loop[seg], b = loop[(seg + 1) % loop.Count], e = loop[(seg + 2) % loop.Count], g = loop[(seg + loop.Count - 2) % loop.Count]; var p = a.MoveToward(b, want - acc); var t = (e - g).Normalized(); int k = i * 12;
                buf[k] = t.X; buf[k + 1] = -t.Y; buf[k + 2] = 0; buf[k + 3] = p.X; buf[k + 4] = t.Y; buf[k + 5] = t.X; buf[k + 6] = 0; buf[k + 7] = p.Y; buf[k + 8] = 0; buf[k + 9] = 0; buf[k + 10] = 1; buf[k + 11] = z;
            }
            tracks[s].Buffer = buf;
        }
    }
}
