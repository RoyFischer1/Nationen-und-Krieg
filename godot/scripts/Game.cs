using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

public class GameConfig { public Nation? Player = Nation.DE; public long Seed = 1939; public MapOptions Map = new(); }
public enum Mode { None, Fire, Trench, Base, Build, System, Luft }

/// <summary>Eine laufende Partie: Spielschleife, Auswahl, Befehle</summary>
public partial class Game : Node3D
{
    public const double Tick = 0.05; public readonly GameConfig Cfg; public World W = null!; public Ground G = null!; public UnitsView View = null!; public Effects Fx = null!; public Umgebung Umwelt = null!; public LuftBild Luft = null!; /** Flugzeug, für das gerade ein Ziel gewählt wird */ public Flieger? LuftWahl; /** nur für die Prüfung: fester Mauspunkt */ public Vector3? LuftMausTest; public Buildings Houses = null!; public Sound Snd = null!; public RangeView Range = null!; public bool ShowRange = true; public RtsCamera Cam = new(); public Hud Ui = null!; readonly List<Ai> ais = new(); double acc; public double Speed = 1; public bool Paused; public Action OnMenu = () => { }; public Action<GameConfig> OnAgain = _ => { };
    public Mode Mode; public string BuildKind = ""; public readonly HashSet<int> Sel; Vector2? boxFrom, rFrom; Vector3? rWorld, lWorld; ulong lastClick, lastR; public Rect2? Box; public bool Follow; readonly HashSet<int>[] groups = Enumerable.Range(0, 10).Select(_ => new HashSet<int>()).ToArray(); int lastGroup = -1; ulong lastGroupT; public Vector3? Mouse3; public bool Direct; double directT; public bool Manual;

    public Game(GameConfig c) { Cfg = c; Sel = null!; Data_(); Collide.E = 1.1; W = new World(c.Seed, c.Player, c.Map); foreach (var n in World.Both) { if (W.S(n).Ai) ais.Add(new Ai(W, n)); if (W.Zwei) ais.Add(new Ai(W, n, 1)); } foreach (var a in ais) a.Deploy(); G = new Ground(W.Map); View = new UnitsView(W, G); Sel = View.Selected; Snd = new Sound(); Fx = new Effects(W, G, View, Snd) { Cam = Cam }; Houses = new Buildings(W, G); View.Spaten = Fx.Schaufel; if (c.Player == null) W.StartBattle(); }
    public static void Data_() => Sim.Data.Load(FileAccess.GetFileAsString("res://data/units1939.json"));

    public override void _Ready()
    {
        Range = new RangeView(W, G); foreach (var n in new Node[] { G, Range, View, Houses, Fx, Snd, Cam }) AddChild(n); AddChild(Umwelt = new Umgebung(W, G)); AddChild(Luft = new LuftBild(W, G, Fx, Snd)); AddChild(new Weite(G)); Snd.Ear = () => Cam.Pivot.Lerp(Cam.GlobalPosition, 0.5f); Cam.G = G; Cam.Fov = 42; Cam.Far = 2600; Cam.Near = 0.3f; Cam.MakeCurrent(); Cam.Follow = () => (Follow || Direct) && FollowPoint is { } p ? p : null;
        var h = W.Player is Nation me ? W.Hq(me) : new Pt(W.Map.Width / 2, W.Map.Height / 2); Cam.Yaw = W.Player == Nation.PL ? Mathf.Pi : 0; Cam.Pivot = new Vector3((float)h.X + (W.Player == Nation.PL ? -30 : W.Player == null ? 0 : 30), 0, (float)h.Y); Cam.Dist = Cam.WantDist = W.Player == null ? 260 : 85; Ui = new Hud(this); AddChild(Ui); Cam.Apply(0.001f); for (int i = 0; i < 60; i++) G.Update(Cam.Pivot, 0); View.Update(Cam.GlobalPosition, 1, 0.01f, 0); Houses.Update(); Fx.Update(0, 0); GC.Collect(2, GCCollectionMode.Aggressive, true, true); // beim Aufbau fällt viel Abfall an
    }
    Vector3? FollowPoint { get { if (Direct) return directP; var l = Selected(); if (l.Count == 0) return null; var c = Vector3.Zero; foreach (var u in l) c += new Vector3((float)u.X, 0, (float)u.Y); return c / l.Count; } } Vector3 directP;
    /// <summary>Regie im Zuschauermodus: Kamera geht dorthin, wo gerade gekämpft wird</summary>
    void Director(double dt) { directT -= dt; if (directT > 0) return; directT = 9; var hot = W.Units.Where(u => W.Time - u.LastFired < 6).ToList(); var t = hot.Count > 0 ? hot[(int)(GD.Randi() % (uint)hot.Count)] : W.Units.Count > 0 ? W.Units[(int)(GD.Randi() % (uint)W.Units.Count)] : null; if (t != null) { directP = new Vector3((float)t.X, 0, (float)t.Y); Cam.WantDist = (float)GD.RandRange(28, 95); } }

    public List<Unit> Selected() => Sel.Select(W.Get).Where(u => u != null).ToList()!; public bool Own(Unit u) => (W.Player == null || u.Side == W.Player && u.Kdr == 0) && u.Lorry == null; /** Truppe des verbündeten Kommandeurs (2 gegen 2) */ public bool Partner(Unit u) => W.Player != null && u.Side == W.Player && u.Kdr == 1; bool Foe(Unit u) => W.Player != null && u.Side != W.Player;
    /// <summary>KI übernimmt oder gibt die eigene Seite wieder her</summary>
    public void SetAuto(Nation n, bool on) { W.S(n).Ai = on; ais.RemoveAll(a => a.Side == n && a.Kdr == 0); if (on) { foreach (var u in W.Units) if (u.Side == n && u.Kdr == 0) { u.Ai.Task = ""; u.Queue.Clear(); } ais.Add(new Ai(W, n)); } }
    public bool IsAuto(Nation n) => ais.Any(a => a.Side == n && a.Kdr == 0);
    public void Step(double dt) { foreach (var a in ais) a.Tick(dt); W.Step(dt); }

    public override void _Process(double delta) { if (!Manual) Frame(Math.Min(delta, 0.1)); }
    public void Frame(double dt)
    {
        bool run = !Paused && W.Phase == "battle"; float sim = 0; if (run) { acc += dt * Speed; sim = (float)(dt * Speed); int n = 0; while (acc >= Tick && n++ < 24) { acc -= Tick; Step(Tick); } if (acc > Tick) acc = 0; } Sel.RemoveWhere(id => W.Get(id) == null); if (Direct && run) Director(dt); Cam.Apply((float)dt); if (Cam.Moved) { Follow = false; Direct = false; }
        if (W.Phase == "setup") W.UpdateWagen(); Hover(); float a = W.Phase == "battle" ? (float)(acc / Tick) : 1; if (Cam.Frei != null) Cam.Stell((float)dt); Cam.Far = Cam.Frei != null ? 27000 : 2600; View.Update(Cam.GlobalPosition, a, (float)dt, sim); Marks(); View.MarkenZeigen(); Houses.Update(); Luft.Update(a, (float)dt, sim, !run); Fx.Alpha = a; Fx.Update((float)dt, sim); Umwelt.Update(sim, Fx, Cam.Pivot, Cam.GlobalPosition); G.Update(Cam.GlobalPosition.Lerp(Cam.Pivot, 0.6f), sim); Ui.Refresh(dt);
    }

    // ------------------------------------------------------------ Maus

    Vector3? Pick(Vector2 m) => G.Ray(Cam.ProjectRayOrigin(m), Cam.ProjectRayNormal(m));
    /// <summary>Einheit unter der Maus: im Bild nächster Mann oder nächstes Fahrzeug</summary>
    Unit? UnitAt(Vector2 m, Func<Unit, bool> f)
    {
        Unit? best = null; float bd = 1; foreach (var u in W.Units) { if (!f(u) || !View.Visible_(u)) continue; void T(double x, double y, float h, float rad) { var p = new Vector3((float)x, G.Stand((float)x, (float)y) + h, (float)y); if (Cam.IsPositionBehind(p)) return; var s = Cam.UnprojectPosition(p); float px = Math.Max(13, rad * 0.5f * GetViewport().GetVisibleRect().Size.Y / (MathF.Tan(Mathf.DegToRad(Cam.Fov / 2)) * p.DistanceTo(Cam.GlobalPosition))), d = s.DistanceTo(m) / px; if (d < bd) { bd = d; best = u; } } if (u.Armored || u.Men.Count == 0 || Collide.IsVehicle(u)) T(u.X, u.Y, 1.1f, 2.6f); else { if (Men.IsCrew(u)) T(u.X, u.Y, 0.7f, 1.6f); foreach (var s in u.Men) if (s.State == SS.Ok) T(s.X, s.Y, 0.8f, 1.2f); } }
        // eigene Zugwagen und Gespanne: über ihre ganze Länge anklickbar
        foreach (var h in W.Wagen) if (h.Tow is { Dead: false } t && f(h) && View.Visible_(h)) for (double q = -t.Rear + 0.8; q < t.Front; q += 1.4) { var p = new Vector3((float)(t.X + Math.Cos(t.H) * q), 0, (float)(t.Y + Math.Sin(t.H) * q)); p.Y = G.Stand(p.X, p.Z) + 1.1f; if (Cam.IsPositionBehind(p)) continue; float px = Math.Max(11, 1.4f * 0.5f * GetViewport().GetVisibleRect().Size.Y / (MathF.Tan(Mathf.DegToRad(Cam.Fov / 2)) * p.DistanceTo(Cam.GlobalPosition))), d = Cam.UnprojectPosition(p).DistanceTo(m) / px; if (d < bd) { bd = d; best = h; } } return best ?? Ui.BannerAt(m, f);
    }
    void Hover() { var m = GetViewport().GetMousePosition(); if (Ui.Over && LuftMausTest == null) { View.Hover = -1; Mouse3 = null; return; } Mouse3 = LuftMausTest ?? Pick(m); View.Hover = Box == null && rFrom == null ? UnitAt(m, u => u.Lorry == null)?.Id ?? -1 : -1; }

    void Marks()
    {
        View.Ghosts = null; var l = Selected().Where(u => !World.IstWagen(u)).ToList(); var rg = new List<(Unit, double, double, double)>(); if (ShowRange) foreach (var u in l) if (l.Count == 1 || W.Phase == "setup" || l.Count <= 4) rg.Add((u, u.X, u.Y, u.Limbered ? u.Face ?? u.Heading : u.Heading)); if (Mouse3 is Vector3 p)
        {
            if (rFrom != null && rWorld is Vector3 a && l.Count > 0 && a.DistanceTo(p) > 4) { var g = new List<(double, double, double)>(); rg.Clear(); foreach (var (u, x, y, face, files) in W.PlanFormation(l, a.X, a.Z, p.X, p.Z)) { rg.Add((u, x, y, face)); int n = u.Men.Count(Men.Able); if (n == 0 || Collide.IsVehicle(u)) g.Add((x, y, face)); else for (int i = 0; i < n; i++) { var s = Men.HaltSlot(u, i, n, x, y, face, files); g.Add((s.x, s.y, face)); } } View.Ghosts = g; }
            if (rFrom == null && Mode == Mode.None && W.Phase == "setup" && ShowRange && l.Count == 1 && l[0].Side == W.Player && Input.IsKeyPressed(Key.Alt)) { rg.Clear(); rg.Add((l[0], p.X, p.Z, W.Player == Nation.PL ? Math.PI : 0)); } if (Mode == Mode.Fire) View.MarkAt(p.X, p.Z, 9, 0, new Color(1, 0.35f, 0.2f, 0.9f)); if (Mode == Mode.Luft && LuftWahl is { } lw) LuftMarke(p, lw); if (Mode == Mode.Trench && lWorld is Vector3 t) { float L = t.DistanceTo(p); for (float d = 0; d < L; d += 3) { var q = t.Lerp(p, d / L); View.MarkAt(q.X, q.Z, 0.9f, 2, new Color(1, 0.85f, 0.4f, 0.9f)); } }
            if (Mode == Mode.System && lWorld is Vector3 t2) { int gn = l.Count(W.IsEngineer); foreach (var q in W.PlanTrenches(l.FirstOrDefault()?.Side ?? Nation.DE, t2.X, t2.Z, p.X, p.Z, gn)) View.MarkAt((float)q.X, (float)q.Y, q.Kind == World.TW.Trench ? 1.5f : q.Kind == World.TW.Nest ? 1.6f : 2.2f, q.Kind == World.TW.Trench ? 4 : 0, q.Kind == World.TW.Shelter ? new Color(0.5f, 0.85f, 1, 0.9f) : new Color(1, 0.85f, 0.4f, 0.9f), (float)q.A, q.Kind == World.TW.Trench ? 0.5f : 0); }
            if (Mode == Mode.Build) { var s = World.Buildable[BuildKind]; var hq = W.Hq(W.Player ?? Nation.DE); View.MarkAt(p.X, p.Z, (float)s.W / 2, 4, W.CannotPlace(W.Player ?? Nation.DE, BuildKind, p.X, p.Z) == null ? new Color(0.4f, 1, 0.4f, 0.9f) : new Color(1, 0.25f, 0.2f, 0.9f), MathF.Atan2(p.Z - (float)hq.Y, p.X - (float)hq.X) + 1.571f, (float)s.H / 2); }
            if (Mode == Mode.Base) { var z = ZoneAt(p); View.MarkAt(p.X, p.Z, 4, 0, z != null && W.CannotPlaceBase(W.Player ?? Nation.DE, z, p.X, p.Z) == null ? new Color(0.4f, 1, 0.4f, 0.9f) : new Color(1, 0.25f, 0.2f, 0.9f)); }
        }
        if (W.Player is Nation ich) foreach (var f in W.Flieger) if (f.Side == ich && f.Kdr == 0 && f.Ziel is { } z && f.Gegner == null && f.Phase < 2 && f.Z is LZ.Anflug or LZ.Angriff && f.Ziel != null && f.Side == ich && f.Phase < 2) for (int i = 0; i < 20; i++) { float w = Mathf.Tau * i / 20, rr = f.Folgt != null ? 6 : 8; View.MarkAt((float)f.Ziel.X + MathF.Cos(w) * rr, (float)f.Ziel.Y + MathF.Sin(w) * rr, 0.4f, 2, f.Folgt != null ? new Color(1, 0.28f, 0.18f, 0.8f) : new Color(1, 0.55f, 0.15f, 0.8f)); }
        Range.Show(rg.OrderByDescending(q => RangeView.Main(q.Item1)?.Range ?? 0).ToList());
        if (W.Phase == "setup" && W.Player is Nation me) { var h = W.Hq(me); for (int i = 0; i < 120; i++) { float a = Mathf.Tau * i / 120, x = (float)h.X + MathF.Cos(a) * 180, z = (float)h.Y + MathF.Sin(a) * 180; if (x > 2 && z > 2 && x < W.Map.Width && z < W.Map.Height) View.MarkAt(x, z, 1.3f, 2, new Color(0.5f, 0.85f, 1, 0.6f)); } }
        if (Mode == Mode.Base) foreach (var z in W.Map.Zones) if (z.Base == null || z.Base.Side == W.Player && z.Base.Built < 1) for (int i = 0; i < 70; i++) { float a = Mathf.Tau * i / 70; View.MarkAt((float)(z.X + Math.Cos(a) * z.R * 0.9), (float)(z.Y + Math.Sin(a) * z.R * 0.9), 1.1f, 2, new Color(0.5f, 1, 0.5f, 0.7f)); }
    }
    Zone? ZoneAt(Vector3 p) => W.Map.Zones.Find(z => M.Hyp(z.X - p.X, z.Y - p.Z) < z.R);

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton b)
        {
            bool shift = b.ShiftPressed, ctrl = b.CtrlPressed; var m = b.Position;
            if (b.ButtonIndex == MouseButton.Left)
            {
                if (b.Pressed) { boxFrom = m; lWorld = Pick(m); return; } if (boxFrom is not Vector2 f) return; boxFrom = null; var bx = Box; Box = null; var p = Pick(m);
                if (Mode == Mode.Luft && LuftWahl is { M.Bomber: true } bo) { if (lWorld is Vector3 z0) { if (W.EinsatzNein(bo) is { } nein) Ui.Say($"{bo.M.Kurz}: {nein}"); else W.OrderEinsatz(bo, z0.X, z0.Z, null, p is Vector3 z1 && z1.DistanceTo(z0) > 8 ? Math.Atan2(z1.Z - z0.Z, z1.X - z0.X) : null); } Mode = Mode.None; LuftWahl = null; lWorld = null; Snd.Click(); return; }
                if (Mode == Mode.Trench) { if (lWorld is Vector3 a && p is Vector3 q) W.OrderTrench(Selected(), a.X, a.Z, q.X, q.Z); Mode = Mode.None; lWorld = null; return; } if (Mode == Mode.System) { if (lWorld is Vector3 a2 && p is Vector3 q2) { if (W.OrderTrenchSystem(Orderable(), a2.X, a2.Z, q2.X, q2.Z)) Ui.Say("Grabensystem abgesteckt"); else Ui.Say("Linie länger ziehen, mindestens 8 m auf freiem Boden"); } Mode = Mode.None; lWorld = null; return; } lWorld = null; if (Mode != Mode.None && p is Vector3 w) { ModeClick(w, shift); return; }
                if (bx is Rect2 r) { if (!shift && !ctrl) Sel.Clear(); foreach (var u in W.Units) if (Own(u) && View.Visible_(u) && InRect(u, r)) Sel.Add(u.Id); if (Sel.Count == 0) foreach (var h in W.Wagen) if (Own(h) && InRect(h, r)) Sel.Add(h.Id); return; }
                var hit = UnitAt(m, Own); bool dbl = Time.GetTicksMsec() - lastClick < 330; lastClick = Time.GetTicksMsec(); if (hit == null) { if (!shift && !ctrl) Sel.Clear(); return; } if (dbl) { var full = GetViewport().GetVisibleRect(); foreach (var u in W.Units) if (Own(u) && u.Side == hit.Side && u.Def.Id == hit.Def.Id && InRect(u, full)) Sel.Add(u.Id); return; } if (!shift && !ctrl) Sel.Clear(); if ((shift || ctrl) && Sel.Contains(hit.Id)) Sel.Remove(hit.Id); else Sel.Add(hit.Id); Snd.Click();
            }
            else if (b.ButtonIndex == MouseButton.Right)
            {
                if (b.Pressed) { if (Mode != Mode.None) { Mode = Mode.None; return; } rFrom = m; rWorld = Pick(m); return; } if (rFrom is not Vector2 f) return; rFrom = null; var p = Pick(m); if (p is not Vector3 q || rWorld is not Vector3 a) return; var l = Orderable(); var wa = Wagenwahl().Where(h => h.Zu == null || !l.Contains(h.Zu)).ToList(); if (wa.Count > 0) { WagenBefehl(wa, m, q); if (l.Count == 0) Snd.Click(); } if (l.Count == 0) return; Snd.Click();
                if (f.DistanceTo(m) > 9 && a.DistanceTo(q) > 4) { W.OrderFormation(l, a.X, a.Z, q.X, q.Z, shift); return; } bool dbl = Time.GetTicksMsec() - lastR < 380; lastR = Time.GetTicksMsec(); Command(l, m, q, shift, dbl);
            }
        }
        if (e is InputEventMouseMotion mm && boxFrom is Vector2 s && Mode != Mode.Trench && Mode != Mode.System && Mode != Mode.Luft && s.DistanceTo(mm.Position) > 6) Box = new Rect2(s, mm.Position - s).Abs();
        if (e is InputEventKey { Pressed: true, Echo: false } k) KeyDown(k);
    }
    bool InRect(Unit u, Rect2 r) { bool T(double x, double y) { var p = new Vector3((float)x, G.H((float)x, (float)y) + 0.8f, (float)y); return !Cam.IsPositionBehind(p) && r.HasPoint(Cam.UnprojectPosition(p)); } return T(u.X, u.Y) || u.Men.Any(s => s.State == SS.Ok && T(s.X, s.Y)); }
    /// <summary>Einheiten, denen der Spieler befehlen darf; im Zuschauermodus alle, solange die KI diese Seite nicht führt</summary>
    /// <summary>gewählte Zugwagen des Spielers</summary>
    List<Unit> Wagenwahl() => Selected().Where(u => World.IstWagen(u) && u.Side == W.Player && !IsAuto(u.Side)).ToList();
    /// <summary>Rechtsklick mit Zugwagen: auf ein Geschütz anhängen, sonst dorthin fahren</summary>
    void WagenBefehl(List<Unit> l, Vector2 m, Vector3 p)
    {
        if (W.Phase != "battle") { Ui.Say("Zugwagen fahren erst im Gefecht, bis dahin stehen sie beim Geschütz"); return; }
        if (UnitAt(m, u => Own(u) && u.Def.Mobility == "towed") is { } g) { var h = l.OrderBy(q => q.Zu == g ? 0 : q.Zu == null ? 1 : 2).ThenBy(q => M.Hyp(q.X - g.X, q.Y - g.Y)).First(); var nein = W.AnhaengenNein(h, g); if (nein == null && W.OrderAnhaengen(h, g)) Ui.Say($"{h.Def.Short} hängt {g.Def.Short} an"); else Ui.Say($"{g.Def.Short}: {nein}"); return; }
        int i = 0; foreach (var h in l) { if (!W.OrderWagen(h, p.X + i % 3 * 7, p.Z + i / 3 * 9)) Ui.Say($"{h.Def.Short}: kein Weg dorthin"); i++; }
    }
    List<Unit> Orderable() => Selected().Where(u => !World.IstWagen(u) && (u.Side == W.Player && u.Kdr == 0 || W.Player == null && !IsAuto(u.Side))).ToList();
    void ModeClick(Vector3 p, bool keep)
    {
        if (Mode == Mode.Luft) { if (LuftWahl is { } lw) { var nein = W.EinsatzNein(lw); if (nein != null) Ui.Say($"{lw.M.Kurz}: {nein}"); else { var m = GetViewport().GetMousePosition(); W.OrderEinsatz(lw, p.X, p.Z, UnitAt(m, u => u.Side != lw.Side && View.Visible_(u))); } } Mode = Mode.None; LuftWahl = null; Snd.Click(); return; }
        var l = Orderable(); bool ok = true; if (Mode == Mode.Fire) W.OrderFire(l, p.X, p.Z); if (Mode == Mode.Base) { var z = ZoneAt(p); var why = z == null ? "nur innerhalb eines Orts" : W.CannotPlaceBase(l.FirstOrDefault()?.Side ?? Nation.DE, z, p.X, p.Z); ok = z != null && W.OrderBuildBase(l, z, new Pt(p.X, p.Z)); if (!ok) Ui.Say(why ?? "hier nicht möglich"); }
        if (Mode == Mode.Build) { ok = W.OrderBuilding(l, BuildKind, p.X, p.Z); if (!ok) Ui.Say(W.CannotPlace(l.FirstOrDefault()?.Side ?? Nation.DE, BuildKind, p.X, p.Z) ?? "braucht Pioniere"); } if (ok && !keep) Mode = Mode.None; Snd.Click();
    }
    void Command(List<Unit> l, Vector2 m, Vector3 p, bool queue, bool run)
    {
        if (W.Phase == "setup") { double fx = W.Player == Nation.PL ? -1 : 1, w = Math.Max(20, Math.Min(6, l.Count) * 28); W.OrderFormation(l, p.X, p.Z - w / 2 * fx, p.X, p.Z + w / 2 * fx, false); return; }
        if (UnitAt(m, u => World.IstWagen(u) && u.Side == l[0].Side) is { } zw && l.Where(u => u.Def.Mobility == "towed").OrderBy(u => zw.Zu == u ? 0 : 1).ThenBy(u => M.Hyp(u.X - zw.X, u.Y - zw.Y)).FirstOrDefault() is { } ge) { if (W.Phase != "battle") return; var nein = W.AnhaengenNein(zw, ge); if (nein == null && W.OrderAnhaengen(zw, ge)) Ui.Say($"{zw.Def.Short} hängt {ge.Def.Short} an"); else Ui.Say($"{ge.Def.Short}: {nein}"); l = l.Where(u => u != ge).ToList(); if (l.Count == 0) return; }
        if (!queue) W.SetRun(l, run); var foe = UnitAt(m, u => u.Side != l[0].Side); if (foe != null && View.Visible_(foe)) { W.OrderAttack(l, foe); return; } if (queue) { W.QueueMove(l, p.X, p.Z); return; } var lead = UnitAt(m, u => u.Side == l[0].Side && u.Armored && !l.Contains(u)); if (lead != null && World.Carries(lead.Def) && l.Any(u => !u.Armored)) { var why = l.Where(u => !u.Armored).Select(u => W.CannotMount(u, lead)).FirstOrDefault(q => q != null); int n = W.OrderMount(l, lead); if (n > 0) { Ui.Say(l.Any(u => u.MountId == lead.Id && u.Def.Mobility == "towed") ? $"Anhängen an {lead.Def.Short}" : $"Aufsitzen: {lead.Def.Short}"); l = l.Where(u => u.MountId != lead.Id).ToList(); if (l.Count == 0) return; } else if (why != null) { Ui.Say(char.ToUpper(why[0]) + why[1..]); return; } } if (lead != null && l.Any(u => u.Def.Mobility == "foot")) { var foot = l.Where(u => u.Def.Mobility == "foot").ToList(); if (W.OrderFollow(foot, lead)) { Ui.Say($"Vorrücken hinter {lead.Def.Short}"); l = l.Where(u => u.FollowId != lead.Id).ToList(); if (l.Count == 0) return; } } int hi = W.HouseAt(p.X, p.Z); if (hi < 0) hi = HouseRay(m); if (hi >= 0 && l.Any(u => u.Def.Mobility == "foot") && W.OrderGarrison(l, hi)) return; W.OrderMove(l, p.X, p.Z);
    }
    /// <summary>Klick auf Wand oder Dach statt auf den Boden</summary>
    int HouseRay(Vector2 m) { var o = Cam.ProjectRayOrigin(m); var d = Cam.ProjectRayNormal(m); for (float t = 1; t < 900; t += 0.4f + t * 0.002f) { var p = o + d * t; float h = p.Y - G.H(p.X, p.Z); if (h < 0) return -1; if (h < 6 && W.HouseAt(p.X, p.Z) is var i and >= 0) return i; } return -1; }

    // ------------------------------------------------------------ Tasten und Knöpfe

    void KeyDown(InputEventKey k)
    {
        var key = k.PhysicalKeycode; if (key is >= Key.Key0 and <= Key.Key9) { Group((int)(key - Key.Key0), k.CtrlPressed, k.ShiftPressed); return; } if (k.CtrlPressed) { if (key == Key.A) foreach (var u in W.Units) if (Own(u) && u.Def.Category != "log") Sel.Add(u.Id); return; }
        switch (k.Keycode) { case Key.Plus: case Key.KpAdd: Faster(1); return; case Key.Minus: case Key.KpSubtract: Faster(-1); return; }
        switch (key) { case Key.Space: Paused = !Paused; break; case Key.Escape: if (Ui.Stat.Visible) Ui.Stat.Toggle(); else if (Ui.Data.Visible) Ui.Data.Toggle(); else if (Mode != Mode.None) Mode = Mode.None; else if (Sel.Count > 0) Sel.Clear(); else Ui.ToggleMenu(); break; case Key.F1: Ui.ToggleHelp(); break; case Key.Tab: Ui.ToggleBuy(); break; case Key.M: Snd.Muted = !Snd.Muted; Ui.Say(Snd.Muted ? "Ton aus" : "Ton an"); break; case Key.C: Follow = !Follow; break; case Key.Home: Center(); break; case Key.F10: Ui.Visible = !Ui.Visible; break; case Key.F11: DisplayServer.WindowSetMode(DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen ? DisplayServer.WindowMode.Maximized : DisplayServer.WindowMode.Fullscreen); break; case Key.Delete: foreach (int id in Sel.ToList()) W.Sell(id); break; case Key.I: Ui.Data.Toggle(); break; case Key.O: Ui.Stat.Toggle(); break; case Key.K: ShowRange = !ShowRange; Ui.Say(ShowRange ? "Schussbereiche an" : "Schussbereiche aus"); break; case Key.J: View.GrassToggle(G); break;
            case Key.X: case Key.Backspace: Do("stop"); break; case Key.H: Do("hold"); break; case Key.Z: case Key.Y: Do("free"); break; case Key.R: Do("run"); break; case Key.T: Do("trench"); break; case Key.F: Do("fire"); break; case Key.B: Do("base"); break; case Key.N: Do("smoke"); break; case Key.V: Do("reverse"); break; case Key.L: Do("leave"); break; case Key.U: Do("unload"); break; case Key.P: Do("system"); break; case Key.G: { var l = W.Flieger.Where(f => f.Side == W.Player && f.Kdr == 0 && W.EinsatzNein(f) == null).OrderBy(f => f.M.Jaeger ? 1 : 0).ToList(); if (l.Count == 0) Ui.Say("kein Flugzeug einsatzbereit"); else LuftWahlen(l[(Mode == Mode.Luft && LuftWahl != null ? l.IndexOf(LuftWahl) + 1 : 0) % l.Count]); break; } }
    }
    /// <summary>Zielwahl für ein Flugzeug beginnen; noch einmal dasselbe Flugzeug bricht ab</summary>
    public void LuftWahlen(Flieger f) { if (Mode == Mode.Luft && LuftWahl == f) { Mode = Mode.None; LuftWahl = null; return; } if (W.EinsatzNein(f) is { } nein) { Ui.Say($"{f.M.Kurz}: {nein}"); return; } Mode = Mode.Luft; LuftWahl = f; }
    /// <summary>Kamera fliegt mit, bis man sie verschiebt oder noch einmal klickt</summary>
    public void Mitflug(Flieger f) { if (Cam.Frei != null) { Cam.Frei = null; return; } Follow = Direct = false; Cam.WantDist = Math.Min(Cam.WantDist, 32); Cam.Frei = () => f.Oben && W.Flieger.Contains(f) ? LuftBild.Ort(f, W.Phase == "battle" ? (float)(acc / Tick) : 1) : null; }
    /// <summary>Zielmarke am Boden: Kreis mit Anflugpfeil, beim Bomber der ganze Teppich in gezogener Richtung; eine feindliche Einheit unter der Maus wird umringt und verfolgt</summary>
    void LuftMarke(Vector3 p, Flieger f)
    {
        var c = new Color(1, 0.55f, 0.15f, 0.95f); float vorn = W.Hq(f.Side).X < W.Map.Width / 2 ? 0 : Mathf.Pi; void Punkt(float x, float z, float s, float al = 1) { if (x > 1 && z > 1 && x < W.Map.Width - 1 && z < W.Map.Height - 1) View.MarkAt(x, z, s, 2, new Color(c, 0.95f * al)); }
        if (f.M.Bomber)
        {
            var m = lWorld ?? p; float k = lWorld is Vector3 a && a.DistanceTo(p) > 8 ? MathF.Atan2(p.Z - a.Z, p.X - a.X) : vorn; if (MathF.Cos(k - vorn) < 0) k += Mathf.Pi; var d = new Vector2(MathF.Cos(k), MathF.Sin(k)); var q = new Vector2(-d.Y, d.X); float L = (float)f.M.Lang / 2 + 8, B = 20; void Lage(float u, float v, float s, float al = 1) => Punkt(m.X + d.X * u + q.X * v, m.Z + d.Y * u + q.Y * v, s, al);
            for (float u = -L; u <= L; u += 3.2f) { Lage(u, -B, 0.55f); Lage(u, B, 0.55f); } for (float v = -B; v <= B; v += 3.2f) { Lage(-L, v, 0.55f); Lage(L, v, 0.55f); } int n = f.M.Bomben.Sum(b => b.n); for (int i = 0; i < n; i++) Lage(-(L - 8) + 2 * (L - 8) * i / (n - 1), 0, 1.3f, 0.75f); for (int i = 0; i < 9; i++) Lage(-L - 7 - i * 8, 0, 1.7f - i * 0.12f, 1 - i * 0.09f); return;
        }
        if (UnitAt(GetViewport().GetMousePosition(), u => u.Side != f.Side && View.Visible_(u)) is { } ziel) { p = new Vector3((float)ziel.X, 0, (float)ziel.Y); c = new Color(1, 0.28f, 0.18f, 0.95f); }
        float rr = f.M.Art == LuftArt.Sturz ? 16 : f.M.Jaeger ? 10 : 20; for (int i = 0; i < 56; i++) { float w = Mathf.Tau * i / 56; Punkt(p.X + MathF.Cos(w) * rr, p.Z + MathF.Sin(w) * rr, 0.55f); } Punkt(p.X, p.Z, 1.2f); for (int i = 0; i < 9; i++) Punkt(p.X - MathF.Cos(vorn) * (rr + 5 + i * 7), p.Z, 1.5f - i * 0.1f, 0.95f - i * 0.09f);
    }
    static readonly double[] Speeds = { 0.5, 1, 2, 4, 8, 16 }; public void Faster(int d) { int i = Array.IndexOf(Speeds, Speed); Speed = Speeds[Math.Clamp(i + d, 0, Speeds.Length - 1)]; }
    public void Center() { var l = Selected(); if (l.Count == 0) return; Cam.Pivot = new Vector3((float)l.Average(u => u.X), 0, (float)l.Average(u => u.Y)); }
    void Group(int n, bool set, bool add) { var g = groups[n]; if (set) { foreach (var q in groups) if (q != g) q.ExceptWith(Sel); g.Clear(); g.UnionWith(Sel); foreach (var u in W.Units) { if (u.Group == n) u.Group = 0; if (g.Contains(u.Id)) u.Group = n; } return; } if (g.Count == 0) return; if (!add) Sel.Clear(); foreach (int id in g) if (W.Get(id) != null) Sel.Add(id); if (lastGroup == n && Time.GetTicksMsec() - lastGroupT < 400) Center(); lastGroup = n; lastGroupT = Time.GetTicksMsec(); }
    public void Do(string a)
    {
        if (a.StartsWith("kind:")) { if (Orderable().Any(W.IsEngineer)) { BuildKind = a[5..]; Mode = Mode.Build; } return; } var l = Orderable(); var wa = Wagenwahl(); if (a == "stop") foreach (var h in wa) W.WagenHalt(h);
        if (a == "unload") { var zug = wa.Concat(l).Where(u => World.IstWagen(u) ? u.Zu != null : u.Tow is { Dead: false, Huelle: not null }).ToList(); if (zug.Count > 0) { Snd.Click(); if (W.Phase != "battle") return; if (W.OrderAbhaengen(zug) > 0) Ui.Say("abgehängt"); else foreach (var u in zug) { var h = World.IstWagen(u) ? u : u.Tow!.Huelle!; W.OrderAnhaengen(h, h.Zu!); } if (l.All(u => u.Load.Count == 0)) return; } }
        if (l.Count == 0) return; Snd.Click();
        switch (a) { case "stop": W.OrderStop(l); break; case "free": W.OrderFree(l); break; case "hold": W.SetHoldFire(l, !l.All(u => u.HoldFire)); break; case "run": W.SetRun(l, !l.All(u => u.Run)); break; case "trench": if (l.Any(u => !u.Armored)) Mode = Mode.Trench; break; case "system": if (l.Any(W.IsEngineer)) Mode = Mode.System; else Ui.Say("braucht Pioniere"); break; case "fire": if (l.Any(u => u.Indirect)) Mode = Mode.Fire; break; case "base": if (l.Any(W.IsEngineer)) Mode = Mode.Base; break; case "smoke": if (W.OrderSmoke(l) == 0) Ui.Say("keine Nebelhandgranaten"); break; case "leave": W.OrderLeaveHouse(l); break; case "unload": if (W.OrderUnload(l) == 0) Ui.Say("niemand an Bord"); break; case "reverse": foreach (var u in l.Where(u => u.Armored)) { double bx = u.X - Math.Cos(u.Heading) * 60, by = u.Y - Math.Sin(u.Heading) * 60; W.OrderMove(new[] { u }, bx, by); u.Reverse = true; } break; }
    }
}
