using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>Spielzustand: Kaufen, Bauen, Befehle, Orte, Nachschub, Moral. Bewegung und Feuer stehen in WorldCombat.cs.</summary>
public partial class World
{
    public static readonly Dictionary<string, BuildSpec> Buildable = new()
    {
        ["barracks"] = new() { Name = "Kaserne", Cost = 80, Time = 40, W = 22, H = 9, Text = "Bildet Infanterie, MG-Trupps, Panzerabwehr, Mörser und Reiter nahe der Front aus." },
        ["depot"] = new() { Name = "Fahrzeugpark", Cost = 140, Time = 60, W = 24, H = 14, Text = "Stellt Panzer, Spähwagen, Kräder und Geschütze nahe der Front bereit." },
        ["medic"] = new() { Name = "Sanitätszelt", Cost = 60, Time = 25, W = 10, H = 7, Text = "Verwundete im Umkreis von 150 m verbluten nicht und werden schneller versorgt." },
    };
    static readonly Weapon GrenadeW = new() { Name = "Handgranate", Range = 40, Rof = 1, Acc = 1, He = 2.5, Supp = 20, Aoe = 5 };
    public static readonly Nation[] Both = { Nation.DE, Nation.PL };

    public readonly GameMap Map; public readonly Rng Rng; public Nation? Player; public List<Unit> Units = new(); public double Time; public string Phase = "setup"; /** "DE", "PL", "draw" */ public string? Winner; public readonly SideState[] Sides;
    public List<Fx> FxList = new(); public List<Shout> Shouts = new(); public List<Smoke> Smokes = new(); public List<Body> CollBodies = new(); public readonly List<StatPoint> Stats = new(); double statAt = -99; public List<Grenade> Grenades = new(); public List<(double t, string text, Nation? side)> Messages = new(); public readonly CoverGrid Cover; public List<Work> Works = new(); public List<Building> Buildings = new(); public Dictionary<string, List<TrainJob>> Queues = new(); public float[] Front = Array.Empty<float>(); public int FrontW; public double[] PendingArmy = new double[4];
    /// <summary>false = genau wie der 2D-Prototyp (für den Vergleichstest), true = Verbesserungen der 3D-Fassung</summary>
    public bool Realistic = true; public Nav? Nav; public const int TowId = 1000000;
    /// <summary>neue Ereignisse für Bild und Ton; wird von der Darstellung geleert</summary>
    public List<Fx>? Events; public Action<Unit>? OnKilled;
    int nextId = 1, soldierSeq = 1, craters, bodies; double collAcc, spotTimer, zoneTimer, frontTimer, fireTimer; readonly Dictionary<long, bool> losCache = new(); Dictionary<int, Unit> byId = new(); readonly Dictionary<string, double> lorryTimers = new();

    public World(long seed, Nation? player, MapOptions map, bool realistic = true)
    {
        Realistic = realistic; Rng = new Rng(seed); Map = map is { Ort: Schauplatz.Nordafrika } && realistic ? GameMap.GenerateDry(seed, map) : map is { Ort: Schauplatz.Ukraine } && realistic ? GameMap.GenerateSteppe(seed, map) : map is { Ort: Schauplatz.Moskau } && realistic ? GameMap.GenerateMoskau(seed, map) : GameMap.Generate(seed, map); if (realistic) { Map.Flow = new GameMapRiver(Map); Map.ClearBanks(); Map.Trees.RemoveAll(t => Map.ImHaus(t.X, t.Y, 1.3)); Map.CutBarriers(); Map.Ordnen(); Map.BaeumeFrei(); Map.Massive(seed); Map.MakeFine(); Map.Furnish(seed); Map.DingeOrdnen(); foreach (var h in Map.Houses) h.Split(); Nav = new Nav(this); foreach (var p in Map.Props) if (Things.Of(p.Kind).Solid && Things.Of(p.Kind).R > 0.5) Nav.AddSolid(p.X, p.Y, p.R * 0.9); } Cover = new CoverGrid(Map); if (realistic) FurnishCover(); Player = player;
        Sides = Both.Select(n => new SideState { Points = realistic ? 860 * (n == Nation.DE ? PeriodK : 1) : Rules.StartSupply[(int)n], Men = realistic ? MenStart(n) : Rules.StartMen[(int)n], Ai = player != n }).ToArray(); if (Zwei) foreach (var n in Both) { double p0 = S(n).Points; Als(n, 1); S(n).Points = p0; S(n).Men = MenStart(n); Als(n, 0); foreach (int zi in new[] { 3, 4 }) Map.Zones[zi].Base = new Base { Side = zi == 3 ? Nation.DE : Nation.PL, Built = 1 }; }
        Map.Zones[0].Base = new Base { Side = Nation.DE, Built = 1 }; Map.Zones[2].Base = new Base { Side = Nation.PL, Built = 1 }; foreach (var z in Map.Zones) RefreshOwner(z); if (Nav != null) foreach (var z in Map.Zones) if (z.Base != null) Nav.AddSolid(z.Site.X, z.Site.Y, 3.8); UpdateFront();
    }

    /// <summary>Versorgung ist für alle Armeen gleich: gleicher Anfangsbestand, gleicher Grundzufluss, derselbe Betrag je gehaltenem Ort. SupplyK ist nur ein Versuchsregler für Messungen</summary>
    public double SupplyK = 0; double PeriodK => !Realistic ? 1 : SupplyK > 0 ? SupplyK : 1;
    double MenStart(Nation n) => Army(n).Men(); /// <summary>Armeegrenze: in der 3D-Fassung deutlich mehr Infanterie</summary>
    public double ArmyCap => Realistic ? 230 : Rules.ArmyCap;
    public SideState S(Nation n) => Sides[(int)n]; public Pt Hq(Nation n) => Map.Hq[(int)n + (Zwei ? 2 * Sides[(int)n].K : 0)];
    /// <summary>2 gegen 2: Kasse, Männer, Hauptquartier und Kaufliste gelten je Kommandeur. Als() legt fest, für wen gerade gehandelt wird; ausserhalb solcher Abschnitte ist es immer der erste</summary>
    public bool Zwei => Realistic && Map.Opt.Zwei; public void Als(Nation n, int k) => Sides[(int)n].K = Zwei ? k : 0; public int Handelt(Nation n) => Sides == null ? 0 : Sides[(int)n].K; public int Kommandeure => Zwei ? 2 : 1; public double MoralK => Zwei ? 0.55 : 1;
    int Topf(Nation n) => (int)n + 2 * Handelt(n);
    public Unit? Get(int id) => byId.GetValueOrDefault(id);
    public IEnumerable<UnitDef> DefsFor(Nation side) => Realistic ? Data.All.Where(d => d.Country == Army(side) && d.From <= Year && Year <= d.To) : Data.All.Where(d => d.Nation == side && !d.New);
    public bool InDeployZone(Nation side, double x, double y) { var hq = Hq(side); return Hyp(x - hq.X, y - hq.Y) < 180 && x > 5 && y > 5 && x < Map.Width - 5 && y < Map.Height - 5 && GameMap.Speed[0][Map.TerrainAt(x, y)] > 0; }
    public void Log(string text, Nation? side = null) { Messages.Add((Time, text, side)); if (Messages.Count > 60) Messages.RemoveAt(0); }
    public void AddFx(Fx f) { FxList.Add(f); Events?.Add(f); }
    public int NextSoldierId() => soldierSeq++;

    // ------------------------------------------------------------ Kaufen und Ausbildung

    public double ArmySize(Nation side) { double n = 0; foreach (var u in Units) if (u.Side == side && u.Lorry == null && (!Zwei || u.Kdr == Handelt(side))) { n += u.Armored ? 2 : u.Men.Count(m => m.State == SS.Ok || m.State == SS.Wounded); foreach (var q in u.Load) n += q.Men.Count(m => m.State == SS.Ok || m.State == SS.Wounded); } return n; }
    public string? CannotBuy(Nation side, UnitDef def)
    {
        if (Realistic && (def.Country != Army(side) || Year < def.From || Year > def.To)) return "nicht verfügbar"; if (def.Category == "log") return "nicht kaufbar"; if (Phase == "ended") return "Gefecht beendet"; if (S(side).Points < def.Cost) return "zu wenig Versorgung"; if (S(side).Men < def.MenCost) return "keine Männer"; if (Realistic && def.Max > 0 && Units.Count(u => u.Side == side && u.Def == def) + Queues.Values.Sum(q => q.Count(j => j.DefId == def.Id)) >= def.Max) return $"höchstens {def.Max} gleichzeitig";
        return ArmySize(side) + PendingArmy[Topf(side)] + def.ArmySize > ArmyCap ? "Armeegrenze erreicht" : null;
    }
    public Unit? Buy(Nation side, string defId)
    {
        var def = Data.ById(defId); if (def.Country != Army(side) || CannotBuy(side, def) != null) return null; var hq = Hq(side); int k = Units.Count(u => u.Side == side && u.Kdr == Handelt(side));
        double a = (side == Nation.DE ? 0 : Math.PI) + (k % 7 - 3) * 0.35, d = 40 + k / 7 * 25 + Rng.Range(-5, 5), px = Math.Min(Map.Width - 10, Math.Max(10, hq.X + Math.Cos(a) * d)), py = Math.Min(Map.Height - 10, Math.Max(10, hq.Y + Math.Sin(a) * d));
        S(side).Pay(def.Category, def.Cost); S(side).Bought++; S(side).Men -= def.MenCost; var u = Spawn(def, side, px, py); if (Phase == "battle" && side == Player) Log($"Verstärkung beim Hauptquartier: {def.Name}", side); return u;
    }
    public List<Producer> Producers(Nation side, UnitDef def)
    {
        var hq = Hq(side); var o = new List<Producer> { new() { Key = "hq-" + side + (Handelt(side) > 0 ? "-2" : ""), Name = "Hauptquartier", X = hq.X, Y = hq.Y } }; string kind = def.Mobility is "foot" or "horse" ? "barracks" : "depot";
        foreach (var b in Buildings) if (b.Side == side && b.Kind == kind && b.Built >= 1) o.Add(new Producer { Key = b.Id.ToString(), Name = $"{Buildable[b.Kind].Name} bei {Map.Zones.MinBy(z => Hyp(z.X - b.X, z.Y - b.Y))!.Name}", X = b.X, Y = b.Y });
        return o;
    }
    public double TrainTime(UnitDef d) => M.Round(12 + d.Cost * 0.25);
    public bool Train(Nation side, string defId, string? key = null)
    {
        var def = Data.ById(defId); if (def.Country != Army(side) || CannotBuy(side, def) != null) return false; if (Phase == "setup") return Buy(side, defId) != null;
        var ps = Producers(side, def); var p = ps.Find(q => q.Key == key) ?? ps[0]; S(side).Pay(def.Category, def.Cost); S(side).Bought++; S(side).Men -= def.MenCost; if (!Queues.TryGetValue(p.Key, out var l)) Queues[p.Key] = l = new(); double t = TrainTime(def); l.Add(new TrainJob { Side = side, Kdr = Handelt(side), DefId = defId, Left = t, Total = t }); PendingArmy[Topf(side)] += def.ArmySize; return true;
    }
    void UpdateTraining(double dt)
    {
        foreach (var (key, q) in Queues)
        {
            if (q.Count == 0) continue; var job = q[0]; job.Left -= dt; if (job.Left > 0) continue; q.RemoveAt(0); var def = Data.ById(job.DefId); var side = job.Side; Als(side, job.Kdr); PendingArmy[Topf(side)] -= def.ArmySize; double x, y;
            if (key.StartsWith("hq-")) { x = Hq(side).X + (side == Nation.DE ? 45 : -45); y = Hq(side).Y + Rng.Range(-30, 30); }
            else { var b = Buildings.Find(v => v.Id.ToString() == key); if (b == null) { Als(side, 0); continue; } double r = Buildable[b.Kind].H / 2 + 12; x = b.X + Math.Cos(b.A + Math.PI / 2) * r; y = b.Y + Math.Sin(b.A + Math.PI / 2) * r; }
            Spawn(def, side, x, y); if (side == Player && job.Kdr == 0) Log($"Bereit: {def.Name}", side); Als(side, 0);
        }
    }
    public Unit Spawn(UnitDef def, Nation side, double x, double y)
    {
        var u = new Unit(nextId++, def, side, x, y) { Kdr = Handelt(side), SetupLeft = Phase == "setup" ? 0 : def.Setup }; if (!Realistic) u.Weapons = u.Weapons.Where(q => !q.W.New).ToArray(); foreach (var ws in u.Weapons) { ws.Cooldown = Rng.Range(0, 2); ws.Aim = u.Heading; } Men.Init(this, u); if (def.Mobility == "foot" && def.Category != "art" && !u.Armored) u.Smoke = 2; u.Real = Realistic; if (Realistic && Men.IsCrew(u)) Men.Place(this, u); Units.Add(u); byId[u.Id] = u; InitTransport(u); return u;
    }
    public bool Sell(int id) { var u = Get(id); if (u == null || Phase != "setup" || IstWagen(u)) return false; if (u.Tow?.Huelle is { } zw) WagenWeg(zw); S(u.Side).Pay(u.Def.Category, -u.Def.Cost); S(u.Side).Bought--; S(u.Side).Men += u.Def.MenCost; Units.Remove(u); byId.Remove(id); return true; }
    public void StartBattle() { if (Phase != "setup") return; Phase = "battle"; Log("Das Gefecht beginnt. " + Map.Opt.Match() + "."); foreach (var z in Map.Zones) RefreshOwner(z); }

    // ------------------------------------------------------------ Gebäude

    static double DistSeg(double x, double y, Pt a, Pt b) { double vx = b.X - a.X, vy = b.Y - a.Y, l2 = Or(vx * vx + vy * vy, 1), t = Math.Max(0, Math.Min(1, ((x - a.X) * vx + (y - a.Y) * vy) / l2)); return Hyp(x - (a.X + vx * t), y - (a.Y + vy * t)); }
    bool NearRoad(double x, double y, double r) { foreach (var q in Map.Roads) for (int i = 1; i < q.Count; i++) if (DistSeg(x, y, q[i - 1], q[i]) < r) return true; return false; }
    public string? CannotPlace(Nation side, string kind, double x, double y)
    {
        if (S(side).Points < Buildable[kind].Cost) return "zu wenig Versorgung"; var hq = Hq(side); if (!(Hyp(x - hq.X, y - hq.Y) < 160 || Map.Zones.Any(z => z.Owner == side && Hyp(x - z.Site.X, y - z.Site.Y) < 130))) return "braucht einen eigenen Stützpunkt in der Nähe";
        int t = Map.TerrainAt(x, y); if (t != 0 && t != 2) return "nur auf offenem Gelände oder im Ort"; if (NearRoad(x, y, 14)) return "auf der Nachschubstrasse"; if (Map.Houses.Any(h => Hyp(h.X - x, h.Y - y) < Math.Max(h.W, h.H) / 2 + 12)) return "zu nah an einem Haus"; if (Buildings.Any(b => Hyp(b.X - x, b.Y - y) < 30)) return "zu nah an einem Gebäude";
        return Map.Zones.Any(z => Hyp(z.Site.X - x, z.Site.Y - y) < 25) || Hyp(x - hq.X, y - hq.Y) < 35 ? "versperrt den Stützpunkt" : null;
    }
    public bool OrderBuilding(IEnumerable<Unit> units, string kind, double x, double y)
    {
        var eng = units.Where(u => IsEngineer(u) && u.State != US.Routed).ToList(); if (eng.Count == 0) return false; var side = eng[0].Side; if (CannotPlace(side, kind, x, y) != null) return false; S(side).Pay("bau", Buildable[kind].Cost); var hq = Hq(side);
        Buildings.Add(new Building { Id = nextId++, Side = side, Kind = kind, X = x, Y = y, A = Math.Atan2(y - hq.Y, x - hq.X) + Math.PI / 2 }); Nav?.AddSolid(x, y, Buildable[kind].H / 2 + 1); OrderMove(eng, x + 12, y + 12); if (side == Player) Log($"{Buildable[kind].Name} geplant.", side); return true;
    }
    void UpdateBuildings(double dt)
    {
        for (int bi = 0; bi < Buildings.Count; bi++)
        {
            var b = Buildings[bi]; var en = Enemy(b.Side); var own = Near(b.Side, b.X, b.Y, 45); var foes = Near(en, b.X, b.Y, 25, u => u.State == US.Ok);
            if (b.Built < 1)
            {
                int eng = own.Count(u => IsEngineer(u) && !u.Moving);
                if (eng > 0 && Near(en, b.X, b.Y, 80).Count == 0)
                {
                    b.Built = Math.Min(1, b.Built + dt / Buildable[b.Kind].Time * (1 + 0.5 * (eng - 1)));
                    if (b.Built >= 1) { if (b.Side == Player) Log($"{Buildable[b.Kind].Name} fertig.", b.Side); var next = Buildings.Where(o => o.Side == b.Side && o.Built < 1 && o != b && Hyp(o.X - b.X, o.Y - b.Y) < 300).OrderBy(o => Hyp(o.X - b.X, o.Y - b.Y)).FirstOrDefault(); var crew = own.Where(u => IsEngineer(u) && !u.Moving).ToList(); if (next != null && crew.Count > 0) OrderMove(crew, next.X + 12, next.Y + 12); }
                }
            }
            if (foes.Count > 0 && own.Count == 0)
            {
                b.Raze += dt; if (b.Raze >= 10) { b.Built = -1; Nav?.RemoveSolid(b.X, b.Y); Log($"{Buildable[b.Kind].Name} ({Land(b.Side)}) zerstört.", en); S(b.Side).Morale -= 3 * MoralK; Queues.Remove(b.Id.ToString()); AddFx(new Fx { Kind = "wreck", X0 = b.X, Y0 = b.Y, X1 = b.X, Y1 = b.Y, T0 = Time, Dur = 120, R = 12, Hit = true, Side = b.Side }); }
            }
            else b.Raze = Math.Max(0, b.Raze - dt);
        }
        Buildings.RemoveAll(b => b.Built < 0);
    }
    public bool MedicNear(Nation side, double x, double y) { foreach (var b in Buildings) if (b.Side == side && b.Kind == "medic" && b.Built >= 1 && Hyp(b.X - x, b.Y - y) < 150) return true; return false; }

    void UpdateFront()
    {
        const double C = 50; int W = (int)Math.Ceiling(Map.Width / C), H = (int)Math.Ceiling(Map.Height / C); if (Front.Length != W * H) { Front = new float[W * H]; FrontW = W; }
        var an = new List<(double x, double y, int s, double w)>(); foreach (var side in Both) { int sg = side == Nation.DE ? 1 : -1; for (int k = 0; k < Kommandeure; k++) { var hp = Map.Hq[(int)side + 2 * k]; an.Add((hp.X, hp.Y, sg, 1.6)); } foreach (var z in Map.Zones) if (z.Owner == side) an.Add((z.Site.X, z.Site.Y, sg, 1.3)); }
        foreach (var u in Units) if (u.Lorry == null && u.State != US.Routed && u.Def.Category != "art") an.Add((u.X, u.Y, u.Side == Nation.DE ? 1 : -1, 1));
        for (int cy = 0; cy < H; cy++) for (int cx = 0; cx < W; cx++) { double x = (cx + 0.5) * C, y = (cy + 0.5) * C, de = 1e18, pl = 1e18; foreach (var a in an) { double d = Hyp(a.x - x, a.y - y) / a.w; if (a.s > 0) de = Math.Min(de, d); else pl = Math.Min(pl, d); } Front[cy * W + cx] = (float)Math.Max(-1, Math.Min(1, (pl - de) / 250)); }
    }

    // ------------------------------------------------------------ Befehle

    static (double x, double y) Formation(int n, int i, double dirX, double dirY)
    {
        int cols = (int)Math.Ceiling(Math.Sqrt(n)), r = i / cols, c = i % cols; double off = (c - (cols - 1) / 2.0) * 35, back = r * 35.0, l = Or(Hyp(dirX, dirY), 1), fx = dirX / l, fy = dirY / l; return (-fy * off - fx * back, fx * off - fy * back);
    }
    static void ClearExtras(Unit u) { u.BleibtAn = false; u.FollowId = 0; u.MountId = 0; u.Face = null; u.Files = 0; u.Queue.Clear(); }
    public void OrderMove(IEnumerable<Unit> units, double x, double y)
    {
        var own = units.Where(u => !u.Dead && u.State != US.Routed).ToList(); if (own.Count == 0) return; double cx = own.Aggregate(0.0, (s, u) => s + u.X) / own.Count, cy = own.Aggregate(0.0, (s, u) => s + u.Y) / own.Count; int i = 0;
        foreach (var u in own.OrderBy(u => u.Id)) { var o = own.Count > 1 ? Formation(own.Count, i, x - cx, y - cy) : (0, 0); u.Order = OT.Move; u.Dig = null; ClearExtras(u); SetPath(u, x + o.Item1, y + o.Item2); i++; }
    }

    /// <summary>Plätze für eine mit der Maus aufgezogene Linie von a nach b; Front quer zur Linie, wie in Total War</summary>
    public List<(Unit u, double x, double y, double face, int files)> PlanFormation(IEnumerable<Unit> units, double ax, double ay, double bx, double by)
    {
        var res = new List<(Unit, double, double, double, int)>(); var own = units.Where(u => !u.Dead && u.State != US.Routed).ToList(); int n = own.Count; if (n == 0) return res;
        double dx = bx - ax, dy = by - ay, len = Math.Max(1, Hyp(dx, dy)), ux = dx / len, uy = dy / len, fx = uy, fy = -ux, face = Math.Atan2(fy, fx);
        int cols = Math.Clamp((int)Math.Round(len / 28), 1, n); double w = len / cols;
        // Panzer, Geschütze und Trupps mischen sich so, wie sie jetzt von links nach rechts stehen; Artillerie und Mörser nach hinten
        var order = own.OrderBy(u => u.Indirect ? 1 : 0).ToList(); int k = 0, row = 0;
        while (k < n)
        {
            int m = Math.Min(cols, n - k); var line = order.GetRange(k, m).OrderBy(u => u.X * ux + u.Y * uy).ToList(); double lw = m < cols ? len / m : w;
            for (int i = 0; i < m; i++) { var u = line[i]; double off = (i + 0.5) * lw; int files = u.Men.Count > 0 && !Men.IsCrew(u) ? Math.Clamp((int)Math.Round(Math.Min(lw, w) * 0.9 / 5), 2, Math.Max(2, u.Men.Count)) : 0; res.Add((u, M.Clamp(ax + ux * off - fx * row * 32, 6, Map.Width - 6), M.Clamp(ay + uy * off - fy * row * 32, 6, Map.Height - 6), face, files)); }
            k += m; row++;
        }
        return res;
    }
    public void OrderFormation(IEnumerable<Unit> units, double ax, double ay, double bx, double by, bool queue)
    {
        foreach (var (u, x, y, face, files) in PlanFormation(units, ax, ay, bx, by))
        {
            if (Phase == "setup") { if (!InDeployZone(u.Side, x, y)) continue; u.X = x; u.Y = y; u.Heading = u.Threat = u.Aim = face; u.Files = files; u.Face = face; Men.Place(this, u); ParkTow(u); if (u.Mounts.Count > 0) SeatAll(u); continue; }
            var wp = new Waypoint { X = x, Y = y, Face = face, Files = files }; if (queue && u.Path.Count > 0) u.Queue.Add(wp); else { ClearExtras(u); Go(u, wp); }
        }
    }
    public void QueueMove(IEnumerable<Unit> units, double x, double y)
    {
        var own = units.Where(u => !u.Dead && u.State != US.Routed).ToList(); int i = 0; foreach (var u in own.OrderBy(u => u.Id)) { var o = own.Count > 1 ? Formation(own.Count, i++, x - u.X, y - u.Y) : (0, 0); if (u.Path.Count == 0) { ClearExtras(u); Go(u, new Waypoint { X = x + o.Item1, Y = y + o.Item2 }); } else u.Queue.Add(new Waypoint { X = x + o.Item1, Y = y + o.Item2 }); }
    }
    void Go(Unit u, Waypoint w) { u.Order = OT.Move; u.Dig = null; u.Face = w.Face; u.Files = w.Files; SetPath(u, w.X, w.Y); }
    void NextWaypoints() { foreach (var u in Units) if (u.Queue.Count > 0 && u.Path.Count == 0 && !u.Dead && u.State != US.Routed) { var w = u.Queue[0]; u.Queue.RemoveAt(0); Go(u, w); } }
    public void SetRun(IEnumerable<Unit> units, bool run) { foreach (var u in units) u.Run = run; }
    /// <summary>Nebelhandgranaten vor die eigene Linie werfen</summary>
    public int OrderSmoke(IEnumerable<Unit> units) { int n = 0; foreach (var u in units) if (u.Smoke > 0 && u.State != US.Routed) { u.Smoke--; n++; AddSmoke(u.X + Math.Cos(u.Threat) * 22, u.Y + Math.Sin(u.Threat) * 22, "grenade"); } return n; }

    public void OrderAttack(IEnumerable<Unit> units, Unit t) { foreach (var u in units) { if (u.Dead || u.State == US.Routed) continue; ClearExtras(u); u.Order = OT.Attack; u.OrderTarget = t.Id; u.RepathAt = 0; if (Realistic) { u.CoverAt = Time + 3; if (u.Side == Player && u.Def.Mobility == "towed" && Hyp(t.X - u.X, t.Y - u.Y) > u.MaxRange) Log($"{u.Def.Short}: Ziel ausser Reichweite, bleibt in Stellung.", u.Side); } } }
    public void OrderFire(IEnumerable<Unit> units, double x, double y) { foreach (var u in units) { if (u.Dead || u.State == US.Routed || !u.Indirect) continue; u.Order = OT.Fire; u.OrderX = x; u.OrderY = y; u.Path.Clear(); u.Queue.Clear(); } }
    public void OrderStop(IEnumerable<Unit> units) { foreach (var u in units) { if (u.State == US.Routed) continue; u.FollowId = 0; u.Order = OT.None; u.Path = new(); u.Queue.Clear(); } }
    /// <summary>Schützenlöcher gibt es nur noch im alten 2D-Vergleich; im Spiel graben allein Gräben und Grabensysteme den Boden um</summary>
    public void OrderDig(IEnumerable<Unit> units) { if (Realistic) return; foreach (var u in units) { if (u.Armored || u.State == US.Routed) continue; u.FollowId = 0; u.Path = new(); u.Queue.Clear(); u.Order = OT.None; u.Dig = new DigJob(); } }
    public void OrderTrench(IEnumerable<Unit> units, double ax, double ay, double bx, double by)
    {
        var own = units.Where(u => !u.Armored && u.State != US.Routed).ToList(); if (own.Count == 0) return; double len = Math.Min(Hyp(bx - ax, by - ay), 60 * own.Count); if (len < 4) return; double ang = Math.Atan2(by - ay, bx - ax); int n = Math.Max(1, M.Round(len / 3)), per = (int)Math.Ceiling((double)n / own.Count);
        for (int k = 0; k < own.Count; k++)
        {
            var u = own[k]; var ws = new List<int>(); for (int i = k * per; i < Math.Min(n, (k + 1) * per); i++) { double d = (i + 0.5) * (len / n), x = ax + Math.Cos(ang) * d, y = ay + Math.Sin(ang) * d; if (GameMap.Speed[0][Map.TerrainAt(x, y)] == 0) continue; ws.Add(AddWork(x, y, true, ang, u.Id)); }
            if (ws.Count == 0) continue; var mid = Works[ws[ws.Count / 2]]; ClearExtras(u); u.Order = OT.Move; SetPath(u, mid.X, mid.Y); u.Dig = new DigJob { Trench = true, Works = ws };
        }
    }
    public int AddWork(double x, double y, bool trench, double a, int unit) { Works.Add(new Work { X = x, Y = y, Trench = trench, A = a, Unit = unit }); return Works.Count - 1; }
    public void SetHoldFire(IEnumerable<Unit> units, bool hold) { foreach (var u in units) u.HoldFire = hold; }
    public void SetPath(Unit u, double x, double y) => SetPath(u, new Pt(x, y));
    public void SetPath(Unit u, Pt p)
    {
        if (Nav != null)
        {
            if (u.Def.Mobility == "towed") p = FreeGoal(u, p); double tx = Clamp(p.X, 5, Map.Width - 5), ty = Clamp(p.Y, 5, Map.Height - 5), sx = u.X, sy = u.Y; int mob = u.Def.Mob; if (u.Limbered && u.Tow != null) { sx = u.Tow.X; sy = u.Tow.Y; } if (mob == 4 && u.Tow is { Truck: true }) mob = 2; if (mob == 3 && Tons(u.Def) < 4) mob = 2;
            // Haus besetzen: bis an die Tür über das Netz, dann hinein
            int hi = u.Def.Mobility == "foot" ? HouseAt(tx, ty) : -1; u.Path = Nav.Find(mob, sx, sy, tx, ty, u.Id); if (hi >= 0 && u.Path.Count > 0) u.Path.Add(new Pt(tx, ty)); return;
        }
        u.Path = Path.Find(Map, u.Def.Mob, new Pt(u.X, u.Y), new Pt(Math.Min(Map.Width - 5, Math.Max(5, p.X)), Math.Min(Map.Height - 5, Math.Max(5, p.Y)))); if (u.Path.Count > 1 && Hyp(u.Path[0].X - u.X, u.Path[0].Y - u.Y) < Map.Cell * 1.5) u.Path.RemoveAt(0); if (Map.Flow != null) u.Path = Map.Flow.Route(u.Path, new Pt(u.X, u.Y));
    }

    public bool OrderGarrison(IEnumerable<Unit> units, int hi)
    {
        var all = units.ToList(); var hs = Map.Houses; var inf = all.Where(u => !u.Dead && u.State != US.Routed && !u.Armored && u.Def.Category != "art" && u.Def.Mobility == "foot").ToList(); var taken = new HashSet<int>();
        foreach (var u in inf.OrderBy(u => u.Id)) { int best = -1; double bd = 1e18; for (int k = 0; k < hs.Count; k++) { var h = hs[k]; if (h.Ruin || h.Kind == "barn" || taken.Contains(k)) continue; double d = Hyp(h.X - hs[hi].X, h.Y - hs[hi].Y); if (d < 70 && d < bd) { bd = d; best = k; } } if (best < 0) best = hi; taken.Add(best); ClearExtras(u); u.Order = OT.Move; u.Dig = null; SetPath(u, hs[best].X, hs[best].Y); }
        var rest = all.Where(u => !inf.Contains(u)).ToList(); if (rest.Count > 0) OrderMove(rest, hs[hi].X, hs[hi].Y + 20); return inf.Count > 0;
    }
    public int UnitHouse(Unit u) { var g = u.Men.Where(s => s.State == SS.Ok && s.Cover >= 0 && Cover.Points[s.Cover].House >= 0).GroupBy(s => Cover.Points[s.Cover].House).MaxBy(x => x.Count()); return g?.Key ?? -1; }
    public void OrderLeaveHouse(IEnumerable<Unit> units) { foreach (var u in units.ToList()) { int hi = UnitHouse(u); if (hi < 0) continue; var h = Map.Houses[hi]; double a = Math.Atan2(Heim(u).Y - h.Y, Heim(u).X - h.X), r = Math.Max(h.W, h.H) / 2 + 8; OrderMove(new[] { u }, h.X + Math.Cos(a) * r, h.Y + Math.Sin(a) * r); } }
    public int HouseAt(double x, double y) => Map.Houses.FindIndex(h => { if (h.Ruin) return false; double ca = Math.Cos(h.A), sa = Math.Sin(h.A), lx = (x - h.X) * ca + (y - h.Y) * sa, ly = -(x - h.X) * sa + (y - h.Y) * ca; return Math.Abs(lx) < h.W / 2 + 1 && Math.Abs(ly) < h.H / 2 + 1; });

    // ------------------------------------------------------------ Aufsitzen

    /// <summary>Aufgesessene Männer bewegen sich mit ihrem Fahrzeug, Zugmittel oder Pferd</summary>
    public bool Seated(Unit u, Soldier s, int i, double dt)
    {
        if (!s.Riding) return false; s.Prone = s.Kneel = false; if (s.Wagen > 0) { if (Get(s.Wagen) is { Dead: false } wg && u.MountId == s.Wagen) { s.X = wg.X; s.Y = wg.Y; s.Face = wg.Heading; s.Moving = false; return true; } if (Get(s.Wagen) is { Dead: false } wc) { Aussteigen(u, wc); return true; } s.Riding = false; s.Wagen = 0; return false; } if (u.Tow is { } t && u.Def.Mobility == "towed") { int k = 0; foreach (var o in u.Men) { if (o == s) break; if (o.Riding) k++; } var q = SeatOf(t, Realistic ? i : k); s.X = q.x; s.Y = q.y; s.Face = t.H; s.Moving = false; return true; }
        if (s.MountI >= 0 && s.MountI < u.Mounts.Count) { var m = u.Mounts[s.MountI]; if (m.Seat[0] != s) { double b = m.Seat.Length > 1 && m.Seat[1] == s ? -0.7 : -0.3, sd = m.Seat.Length > 2 && m.Seat[2] == s ? 0.8 : -0.3; s.X = m.X + Math.Cos(m.H) * b - Math.Sin(m.H) * sd; s.Y = m.Y + Math.Sin(m.H) * b + Math.Cos(m.H) * sd; s.Face = m.H; s.Moving = false; return true; } if (!u.Mounted) { s.Moving = false; return true; } } return false;
    }
    /// <summary>Ziel beim Aufsitzen: Ladefläche, Protze, eigenes Pferd oder Krad</summary>
    public bool MountGoal(Unit u, Soldier s, int i, out double x, out double y)
    {
        x = y = 0; if (Realistic && u.Einsteigt && u.MountId > 0 && ZumWagen(u, s, out x, out y)) return true; if (u.Def.Mobility == "towed" && u.Limbering && u.Tow is { State: TS.Ready, Dead: false } t) { double sd = (t.Truck ? -(s.X - t.X) * Math.Sin(t.H) + (s.Y - t.Y) * Math.Cos(t.H) >= 0 : i % 2 == 0) ? 1.5 : -1.5, b = t.Truck ? -t.Rear + 0.4 : 0; if (i == 0 && u.LimberLeft > 1.5) { b = -t.Rear - 0.15; sd = Math.Sign(sd) * 0.85; }  x = t.X + Math.Cos(t.H) * b - Math.Sin(t.H) * sd; y = t.Y + Math.Sin(t.H) * b + Math.Cos(t.H) * sd; if (Hyp(s.X - x, s.Y - y) < 1.2 && !(i == 0 && u.LimberLeft > 1.5)) { if (Realistic && !SeatOf(t, i).horse) AufZug(u, s, i); else s.Riding = true; } return true; }
        // kommt das Zugmittel zurückgesetzt, macht die Bedienung hinter dem Geschütz Platz und wartet neben den Holmen
        if (u.Def.Mobility == "towed" && u.Limbering && u.Tow is { State: TS.Coming, Dead: false } tk) { double L = ZugLaenge(u), c = Math.Cos(u.Heading), sn = Math.Sin(u.Heading); if (Hyp(tk.X - (u.X - c * (L + tk.Rear)), tk.Y - (u.Y - sn * (L + tk.Rear))) > 22) return false; double f = -L * 0.55 - i / 2 * 0.95, q = i % 2 == 0 ? 2.3 : -2.3; x = u.X + c * f - sn * q; y = u.Y + sn * f + c * q; return true; }
        if (u.Remount && s.MountI >= 0) { var m = u.Mounts[s.MountI]; x = m.X; y = m.Y; return true; } return false;
    }

    // ------------------------------------------------------------ Schritt

    public void Snapshot() { foreach (var u in Units) { u.PX = u.X; u.PY = u.Y; u.PH = u.Heading; u.PAim = u.Aim; foreach (var s in u.Men) { s.PX = s.X; s.PY = s.Y; } if (u.Tow is { } t) { if (t.Second && !t.Dead) TrailSecond(u, 0.05); t.PX = t.X; t.PY = t.Y; t.PH = t.H; } foreach (var m in u.Mounts) { m.PX = m.X; m.PY = m.Y; m.PH = m.H; } } foreach (var a in Abzug) { var t = a.Tow!; if (t.Second && !t.Dead) TrailSecond(a, 0.05); t.PX = t.X; t.PY = t.Y; t.PH = t.H; } }

    public void Step(double dt)
    { By = null;
        if (Phase != "battle") return; Snapshot(); Time += dt;
        foreach (var s in Both) for (int kk = 0; kk < Kommandeure; kk++) { Als(s, kk); var st = S(s); int towns = Map.Zones.Count(z => z.Owner == s); double pm = (Realistic ? Zufluss(s) : Rules.HqIncome + Rules.TownIncome * towns * (Zwei ? 0.55 : 1)) * (s == Nation.DE ? PeriodK : 1); st.Points += pm / 60 * dt; st.Earned += pm / 60 * dt; st.Income = pm; if (st.Men < (Realistic ? MenStart(s) : Rules.StartMen[(int)s])) st.Men = Math.Min(Realistic ? MenStart(s) : Rules.StartMen[(int)s], st.Men + ((Realistic ? 23 : Rules.MenPerMin[(int)s]) + towns) / 60 * dt); Als(s, 0); }
        UpdateTowns(dt); Logistics(dt); UpdateTraining(dt); UpdateBuildings(dt); UpdateFires(dt); UpdateGrenades(); UpdateTransport(dt);
        frontTimer -= dt; if (frontTimer <= 0) { frontTimer = 2; UpdateFront(); }
        if (Realistic) NextWaypoints();
        spotTimer -= dt; if (spotTimer <= 0) { spotTimer = Rules.SpotInterval; losCache.Clear(); UpdateSpotting(); UpdateTargets(); }
        if (Realistic) Nahkampf(dt);
        CollBodies = new(); foreach (var u in Units) { if (u.Dead) continue; var b = Collide.Of(u); if (b != null) CollBodies.Add(b); if (u.Tow is { Dead: false } tw) CollBodies.Add(tw.Body(u.Id)); } foreach (var ab in Abzug) if (ab.Tow is { Dead: false } at) CollBodies.Add(at.Body(ab.Id));
        for (int i = 0; i < Units.Count; i++) { var u = Units[i]; if (u.Dead) continue; UpdateMorale(u, dt); UpdateOrder(u); Move(u, dt); UpdateAim(u, dt); if (Realistic) UpdateBurn(u, dt); if (u.Armored) FireVehicle(u, dt); else { UpdateThreat(u); Men.Update(this, u, dt); Men.Fire(this, u, dt); } }
        if (Realistic) UpdateShots(dt); if (Realistic) UpdateLuft(dt);
        if (Realistic && Time - statAt >= 10) { statAt = Time; var sp = new StatPoint { T = Time }; foreach (var n in Both) { int i = (int)n; sp.Morale[i] = S(n).Morale; for (int kk = 0; kk < 2; kk++) { sp.Earned[i + 2 * kk] = S(n).Von[kk].Earned; sp.Lost[i + 2 * kk] = S(n).Von[kk].Lost; } } foreach (var u in Units) if (!u.Dead && u.Def.Category != "log") sp.Field[(int)u.Side + 2 * (Zwei ? u.Kdr : 0)] += u.Def.Cost * (u.Men.Count > 0 ? u.Men.Count(Men.Able) / (double)u.Men.Count : 1); Stats.Add(sp); }
        collAcc += dt; bool menNow = collAcc >= 0.099; if (Realistic) { Faellig(); Ausweichen(dt); } Collide.Resolve(Units, Map, dt, Cover, menNow, collAcc, Realistic, Time); if (Realistic) Angefahren(); if (Realistic) { ApartTows(dt); UpdateAbzug(dt); UpdateWagen(); } if (menNow) collAcc = 0;
        if (Map.Flow is { } fl) foreach (var u in Units) { bool veh = u.Men.Count == 0 || Collide.IsVehicle(u); if (veh || u.Def.Mobility == "towed") fl.Keep(ref u.X, ref u.Y, 1.6); foreach (var s in u.Men) { if (Realistic && Steigt(s)) continue; fl.Keep(ref s.X, ref s.Y, 0.5); if (Realistic && !s.Riding) fl.RailMan(ref s.X, ref s.Y); } }
        if (Realistic) foreach (var u in Units) foreach (var s in u.Men) if (s.State == SS.Ok && !s.Riding && !s.Climbing && !s.HasFly && s.PX != 0 && (s.X != s.PX || s.Y != s.PY) && Math.Abs(s.X - s.PX) + Math.Abs(s.Y - s.PY) < 1.5 && BarrierAcross(s.PX, s.PY, s.X, s.Y, out _, out _) != null) { s.X = s.PX; s.Y = s.PY; }
        zoneTimer -= dt; if (zoneTimer <= 0) { zoneTimer = 1; Crews(); TankFear(); UpdateMoraleSides(); Refill(); }
        for (int i = 0; i < Units.Count; i++) if (!Units[i].Dead && Units[i].Strength <= 0.01) Kill(Units[i]);
        bool any = false; foreach (var u in Units) if (u.Dead) { any = true; byId.Remove(u.Id); if (u.Tow != null) ZugFaehrtAb(u); } if (any) Units = Units.Where(u => !u.Dead).ToList();
        if (FxList.Count > 0) { int before = FxList.Count; FxList.RemoveAll(f => Time - f.T0 >= f.Dur); if (FxList.Count != before) craters = FxList.Count(f => f.Kind == "crater"); }
    }

    // ------------------------------------------------------------ Orte, Nachschub, Moral

    void RefreshOwner(Zone z) { var prev = z.Owner; z.Owner = z.Base != null && z.Base.Built >= 1 ? z.Base.Side : null; if (z.Owner is Nation n && z.Owner != prev) { if (Nav != null) { z.Supply = Nav.Find(2, Hq(n).X, Hq(n).Y, z.Site.X + 9, z.Site.Y + 5, -1, false); z.Supply.Insert(0, Hq(n)); } else z.Supply = Path.Find(Map, 2, Hq(n), z.Site); } if (z.Owner == null) z.Supply = new(); }
    public bool IsEngineer(Unit u) => u.Def.Fn == "UCE---";
    public string? CannotPlaceBase(Nation side, Zone z, double x, double y)
    {
        if (z.Base != null && z.Base.Side != side) return "feindlicher Stützpunkt im Ort"; if (z.Base != null && z.Base.Built > 0) return "schon ein Stützpunkt im Ort"; if (Hyp(x - z.X, y - z.Y) > z.R * 0.9) return "nur innerhalb des Orts"; int t = Map.TerrainAt(x, y); if (t != 0 && t != 2) return "nur auf offenem Gelände oder im Ort";
        if (Map.Houses.Any(h => Hyp(h.X - x, h.Y - y) < Math.Max(h.W, h.H) / 2 + 10)) return "zu nah an einem Haus"; if (NearRoad(x, y, 10)) return "auf der Strasse"; return Buildings.Any(b => Hyp(b.X - x, b.Y - y) < 25) ? "zu nah an einem Gebäude" : null;
    }
    public bool OrderBuildBase(IEnumerable<Unit> units, Zone z, Pt? at = null)
    {
        var eng = units.Where(u => IsEngineer(u) && u.State != US.Routed).ToList(); if (eng.Count == 0) return false; var side = eng[0].Side; if (z.Base != null && z.Base.Side != side) return false;
        if (z.Base == null || z.Base.Built == 0)
        {
            var p = at; if (p != null && CannotPlaceBase(side, z, p.X, p.Y) != null) return false;
            if (p == null) { if (CannotPlaceBase(side, z, z.Site.X, z.Site.Y) == null) p = z.Site; for (int t = 0; t < 60 && p == null; t++) { double a = Rng.Range(0, Math.PI * 2), d = Rng.Range(10, z.R * 0.7); var q = new Pt(z.X + Math.Cos(a) * d, z.Y + Math.Sin(a) * d); if (CannotPlaceBase(side, z, q.X, q.Y) == null) p = q; } }
            if (p == null) return false; z.Site = new Pt(p.X, p.Y); z.Base ??= new Base { Side = side }; Nav?.AddSolid(p.X, p.Y, 3.8);
        }
        if (side == Player) Log($"Stützpunkt in {z.Name} geplant.", side); OrderMove(eng, z.Site.X + 14, z.Site.Y + 10); return true;
    }
    List<Unit> Near(Nation side, double x, double y, double r, Func<Unit, bool>? f = null) { var o = new List<Unit>(); foreach (var u in Units) if (u.Side == side && u.Lorry == null && u.State != US.Routed && u.Def.Category != "art" && Hyp(u.X - x, u.Y - y) < r && (f == null || f(u))) o.Add(u); return o; }
    public Country Army(Nation n) => Map.Opt.Army(n, Handelt(n)); /** Hauptquartier des eigenen Kommandeurs */ public Pt Heim(Unit u) => Map.Hq[(int)u.Side + (Zwei ? 2 * u.Kdr : 0)]; public string Land(Nation n) => Army(n).Title();
    /// <summary>Nachschubwagen und ausgebootete Besatzung der jeweiligen Armee</summary>
    public UnitDef LogDef(Nation n, bool crew) => Data.ById(Army(n) switch { Country.DE => crew ? "de_besatzung" : "de_lkw", Country.PL => crew ? "pl_zaloga" : "pl_lkw", var a => a.ToString().ToLowerInvariant() + (crew ? "_crew" : "_lkw") });
    void UpdateTowns(double dt)
    {
        foreach (var z in Map.Zones)
        {
            var b = z.Base; if (b == null) continue; var en = Enemy(b.Side); var att = Near(en, z.Site.X, z.Site.Y, Rules.SiteRadius, u => u.State == US.Ok && !u.Moving); var def = Near(b.Side, z.Site.X, z.Site.Y, Rules.SiteRadius * 2);
            if (b.Built < 1)
            {
                int eng = def.Count(IsEngineer), help = def.Count - eng; if (eng > 0 && Near(en, z.Site.X, z.Site.Y, 120).Count == 0) { b.Built = Math.Min(1, b.Built + dt / Rules.BuildTime * (1 + 0.5 * (eng - 1) + 0.2 * help)); if (b.Built >= 1) { RefreshOwner(z); Log($"Stützpunkt in {z.Name} ({z.Id}) fertig: {Land(b.Side)}", b.Side); } }
            }
            if (att.Count > 0 && def.Count == 0)
            {
                if (b.Capture == 0 && b.Side == Player) Log($"{z.Name} wird angegriffen! Verteidiger zum Stützpunkt.", b.Side); b.Capture += dt; b.CapBy = en;
                if (b.Capture >= Rules.CaptureTime)
                {
                    if (b.Built >= 1) { if (b.TakenAt == null || Time - b.TakenAt > 90) S(b.Side).Morale -= Rules.BaseLoss * MoralK; Log($"{z.Name} ({z.Id}) eingenommen durch {Land(en)}", en); z.Base = new Base { Side = en, Built = 1, TakenAt = Time }; } else { Log($"Bau in {z.Name} zerstört.", en); z.Base = null; }
                    RefreshOwner(z);
                }
            }
            else { b.Capture = Math.Max(0, b.Capture - dt * 2); if (b.Capture == 0) b.CapBy = null; }
        }
    }
    readonly Dictionary<string, double> stocked = new();
    /// <summary>Versorgung je Minute und Kommandeur: fester Grundstock, dazu ein kleinerer Betrag je Ort. Steht der Feind am Ort, stockt dessen Anteil</summary>
    public double Zufluss(Nation n) => Rules.Grundstock + Rules.JeOrt * Map.Zones.Count(z => z.Owner == n && z.Base is not { Capture: > 0 }) * (Zwei ? 0.55 : 1);
    /// <summary>Jeder gehaltene Ort füllt alle 50 s die Munition der Truppen in der Nähe nach, ausser der Feind steht am Ort</summary>
    void Flow(double dt)
    {
        foreach (var z in Map.Zones)
        {
            if (z.Owner is not Nation n || z.Base is { Capture: > 0 }) continue;
            double t = stocked.GetValueOrDefault(z.Id, Rules.LorryEvery * 0.5) - dt; if (t > 0) { stocked[z.Id] = t; continue; } stocked[z.Id] = Rules.LorryEvery;
            foreach (var o in Units) { if (o.Side != n || Hyp(o.X - z.Site.X, o.Y - z.Site.Y) > 200) continue; foreach (var ws in o.Weapons) if (ws.W.Ammo is double am) ws.Ammo = Math.Min(am, ws.Ammo + Math.Ceiling(am / 3)); }
        }
    }
    void Logistics(double dt)
    {
        if (Realistic) { Flow(dt); return; }
        foreach (var z in Map.Zones)
        {
            if (z.Owner is not Nation n) continue; string key = z.Id + n; double t = lorryTimers.GetValueOrDefault(key, Rules.LorryEvery * 0.3) - dt; if (t > 0) { lorryTimers[key] = t; continue; } lorryTimers[key] = Rules.LorryEvery;
            var u = Spawn(LogDef(n, false), n, Hq(n).X, Hq(n).Y); u.Lorry = z.Id; u.HoldFire = true; u.Path = z.Supply.Count > 0 ? z.Supply.Skip(1).ToList() : Path.Find(Map, 2, Hq(n), z.Site); u.Order = OT.Move;
        }
        foreach (var u in Units)
        {
            if (u.Lorry == null || u.Dead || u.Path.Count > 0) continue; var z = Map.Zones.Find(q => q.Id == u.Lorry)!;
            if (z.Owner == u.Side && Hyp(u.X - z.Site.X, u.Y - z.Site.Y) < 40) { S(u.Side).Points += Rules.LorryLoad; S(u.Side).Earned += Rules.LorryLoad; foreach (var o in Units) { if (o.Side != u.Side || Hyp(o.X - z.Site.X, o.Y - z.Site.Y) > 200) continue; foreach (var ws in o.Weapons) if (ws.W.Ammo is double am) ws.Ammo = Math.Min(am, ws.Ammo + Math.Ceiling(am / 3)); } }
            u.Dead = true;
        }
    }
    public double LorryIncome(Nation side) => Realistic ? 0 : Map.Zones.Count(z => z.Owner == side) * Rules.LorryLoad * (60 / Rules.LorryEvery);
    void Refill()
    {
        foreach (var u in Units)
        {
            if (Realistic && u.Def.Deck > 0) DeckRefill(u); if (u.Armored || u.Lorry != null || Time < u.RefillAt || Time - u.LastShotAt < 15 || (Realistic && Units.Any(e => e.Side != u.Side && e.Visible[(int)u.Side] && Hyp(e.X - u.X, e.Y - u.Y) < 220))) continue; var hq = Heim(u); if (!(Hyp(u.X - hq.X, u.Y - hq.Y) < 150 || Map.Zones.Any(z => z.Owner == u.Side && Hyp(u.X - z.Site.X, u.Y - z.Site.Y) < 80))) continue;
            if (u.Men.Count > 0 && u.Def.Mobility == "foot" && u.Def.Category != "art") { foreach (var m in u.Men) if (m.State == SS.Ok && m.Gren == 0 && (u.Def.Category is "inf" or "recon") && m.Weapon >= 0 && u.Def.Weapons[m.Weapon].Squad) m.Gren = 1; if (Realistic) { int have = u.Men.Count(m => m.State == SS.Ok && m.Charge > 0); foreach (var m in u.Men) { if (m.State != SS.Ok) continue; if (u.Def.Category is "inf" or "recon" && m.Weapon >= 0) m.Gren = Math.Max(m.Gren, u.Def.Gren); if (have < u.Def.Charges && m.Charge == 0 && m.Weapon >= 0 && u.Def.Weapons[m.Weapon].Squad) { m.Charge = 1; have++; } } } u.Smoke = 2; }
            var slot = u.Men.Find(m => m.State == SS.Dead || m.State == SS.Gone); if (slot == null) continue; Als(u.Side, u.Kdr); var st = S(u.Side); if (st.Men < 1 || st.Points < 2) { Als(u.Side, 0); continue; }
            slot.State = SS.Ok; slot.X = u.X; slot.Y = u.Y; if (Realistic) slot.Prone = slot.Lay = slot.Crawl = false; slot.Cover = -1; slot.Dig = -1; slot.Rescue = 0; st.Men -= 1; st.Pay("ersatz", 2); Als(u.Side, 0); u.Strength = u.Men.Count(Men.Able); u.RefillAt = Time + 6;
        }
    }
    void UpdateMoraleSides()
    {
        foreach (var side in Both)
        {
            var st = S(side); var en = Enemy(side); if (Time > Rules.BleedStart) { int own = Map.Zones.Count(z => z.Owner == side), their = Map.Zones.Count(z => z.Owner == en); if (their > own) st.Morale -= (their - own) * Rules.BleedPerBase / 60 * MoralK; }
            for (int k = 0; k < Kommandeure; k++) { var hq = Map.Hq[(int)side + 2 * k]; if (Near(en, hq.X, hq.Y, 120).Count > 0 && Near(side, hq.X, hq.Y, 120).Count == 0) st.Morale -= Rules.HqLoss / 60 * MoralK; } st.Morale = Math.Max(0, st.Morale);
        }
        double de = S(Nation.DE).Morale, pl = S(Nation.PL).Morale; if (de <= 0 || pl <= 0) { Log($"Die Armee von {Land(de <= 0 ? Nation.DE : Nation.PL)} ist gebrochen."); End(de <= 0 ? "PL" : "DE"); } else if (Time >= Rules.MaxTime) End(de > pl ? "DE" : pl > de ? "PL" : "draw");
    }
    void End(string w) { Phase = "ended"; Winner = w; Log(w == "draw" ? "Unentschieden." : $"Sieg für {Land(w == "DE" ? Nation.DE : Nation.PL)}."); }
}
