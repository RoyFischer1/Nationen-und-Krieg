using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

public enum SS { Ok, Wounded, Stable, Dead, Gone }

public class Soldier
{
    /// <summary>Lage im letzten Schritt (die Darstellung blendet dazwischen über) und Zustand der Figur im Bild</summary>
    public double PX, PY; public object? View; public bool Riding; /** Fahrzeug, in dem er sitzt oder auf das er gerade steigt (-1 = eigenes Zugmittel), und sein Sitz */ public int Wagen, Platz = -1; /** letzter naher Einschlag */ public double Near = -99; public int MountI = -1, Burst, BurstT; public double BurstAt, BurstM, KX, KY;
    public int Id, Cover = -1, Weapon, Rescue, Dig = -1, Gren, Charge, Hunt, Post = -1; public bool Big; public double X, Y, Face; public SS State; public double Bleed, Cool, LastFired = -99, RescueT;
    /** Nahkampf: Gegner dieses Mannes */ public int NahU, NahM; public double NahD, NahBis = -99; public bool Prone, Moving, Crawl, Kneel, HasFly; public double FlyX, FlyY, FlyT, FlyDur, Daze, Dive, Reload, ThrowAt = -99; public int? Mag; public double? VCool, GCool;
    /** Zielen: Richtung der Waffe, wie weit sie im Anschlag ist (0..1), wie lange sie schon ruhig im Ziel liegt */ public double ZielX, ZielY, EckX, EckY, EckZx, EckZy, EckT, DuckUntil, AimA, Raise, Settle, AimSeen = -99, BoltAt = -99; public bool NextPick = true; public double Pace = 1, Lag, Nerve = 0.5, OffL, OffB, RushUntil, LieUntil, LookAt, Sp, Stam = 1; public double? LookDir; /** Übersteigen eines Hindernisses */ public string ClimbK = ""; public double ClimbT, ClimbDur, ClX0, ClY0, ClX1, ClY1; public bool Climbing => ClimbDur > 0; /** Platz hinter einem Fahrzeug */ public int LeeId, LeeI; /** Haus, in dem er ist; gewählte Tür; Weg im Graben; Schaufel in der Hand */ public int In = -1, Way = -1, WayH = -1; public double WayT, TrX, TrY, TrT, TrOut; public bool Spade;
    /** Haltung: liegt er wirklich, seit wann, bis wann bleibt er liegen, bis wann dauert der Wechsel */ public bool Lay, LastKneel, Blind; public double LayT = -99, HoldT, BusyT, KneelT = -99; /** Schussplatz: Haltung 0 liegend, 1 kniend, 2 stehend, -1 keiner; Schützenstufe */ public int Stance = -1; /** nächster Sprung: Deckung für die Pause */ public int HopNr = -1; public double HopX, HopY; public bool HopTo; /** Ausweichen vor Fahrzeugen, Umweg um ein Hindernis, eigener Ort am Geschütz */ public double WeichBis, WeichX, WeichY, StossT = -99, UmBis, UmX, UmY, RuhBis, HakT, HakX, HakY, PWinkel, PWarten, PNext, PUx, PUy, PX_, PY_; public int HakN, PNr = -1; public bool Traegt, Reicht, Holm; public double PoseAt, FireUntil = -99, FireX, FireY, BaseX, BaseY, TgX, TgY, Lift;
}

/// <summary>Erdarbeit: Schützenloch oder ein 3-m-Stück Graben</summary>
public class Work { /** Richtung zum Feind; NaN bei Verbindungsgräben */ public double F = double.NaN; public World.TW Kind; public Dent? Dent; public double X, Y, A, Progress; public bool Trench, Done; public int Digger, Unit; }
public class DigJob { public bool Trench; public HashSet<int> Assigned = new(); public List<int> Works = new(); }

/// <summary>Verhalten der einzelnen Soldaten</summary>
public static class Men
{
    static readonly HashSet<string> Crew = new() { "atgun", "fieldgun", "howitzer", "mortar", "mg", "atrifle" };
    public static bool IsCrew(Unit u) => Crew.Contains(u.Def.Look.Kind);
    /// <summary>Platz des Gruppenführers: der vorderste, der noch kann</summary>
    public static int Chef(Unit u) { for (int i = 0; i < u.Men.Count; i++) if (u.Men[i].State == SS.Ok) return i; return -1; }
    public static bool Able(Soldier s) => s.State == SS.Ok;

    static (int n, double t) MagOf(Weapon w)
    {
        if (w.Indirect) return (1000, 0);
        if (Regex.IsMatch(w.Name, @"MG ?34|ckm|rkm|wz\. ?28|wz\. ?30", RegexOptions.IgnoreCase)) return (50, 6);
        if (Regex.IsMatch(w.Name, "MP|Pistole|Thompson|PM", RegexOptions.IgnoreCase)) return (32, 3);
        if (Regex.IsMatch(w.Name, @"wz\. ?35|PzB|Ur", RegexOptions.IgnoreCase)) return (4, 5);
        return w.Squad ? (w.Mag > 0 ? w.Mag : 5, w.Self ? 2.4 : 3.5) : (1000, 0);
    }

    static void Fly(Soldier s, double t, double dur) { s.HasFly = true; s.FlyX = s.X; s.FlyY = s.Y; s.FlyT = t; s.FlyDur = dur; }

    public static void Los(World w, Soldier s) => Release(w, s);
    /// <summary>zur Seite werfen oder umgeworfen werden, auf eine feste Stelle</summary>
    public static void Hechten(World w, Soldier s, double x, double y, double until) { double d = Hyp(x - s.X, y - s.Y); Fly(s, w.Time, 0.30 + d * 0.06); s.Face = Math.Atan2(y - s.Y, x - s.X); s.X = x; s.Y = y; Release(w, s); s.Prone = true; s.Kneel = s.Moving = false; s.ClimbDur = 0; s.Sp = 0; s.Dive = until; }
    public static void DiveAway(World w, Soldier s, double gx, double gy, double until)
    {
        double a = Math.Atan2(s.Y - gy, s.X - gx) + w.Rng.Range(-0.5, 0.5), dist = w.Rng.Range(2.5, 4); Fly(s, w.Time, 0.35);
        double nx = s.X + Math.Cos(a) * dist, ny = s.Y + Math.Sin(a) * dist; if (GameMap.Speed[0][w.Map.TerrainAt(nx, ny)] > 0) { s.X = nx; s.Y = ny; }
        s.Face = a; Release(w, s); s.Prone = true; s.Moving = false; s.Dive = until;
    }

    static int[] AssignWeapons(Unit u)
    {
        int n = u.Def.Strength; var o = new int[n]; Array.Fill(o, -1); int squad = Array.FindIndex(u.Def.Weapons, w => w.Squad), k = IsCrew(u) ? 0 : 1;
        for (int i = 0; i < u.Def.Weapons.Length; i++) if (!u.Def.Weapons[i].Squad) for (int c = 0; c < u.Def.Weapons[i].Count && k < n; c++) o[k++] = i;
        if (squad >= 0) for (int i = 0; i < n; i++) if (o[i] == -1) o[i] = squad;
        return o;
    }

    public static void Init(World w, Unit u)
    {
        if (u.Armored) return; var ws = AssignWeapons(u); var r = w.Rng;
        foreach (int wp in ws)
        {
            var s = new Soldier { Id = w.NextSoldierId(), X = u.X, Y = u.Y, Face = u.Heading, Weapon = wp, Cool = r.Range(0, 3), Gren = (u.Def.Category is "inf" or "recon") && wp >= 0 && u.Def.Weapons[wp].Squad ? 1 : 0 };
            s.Pace = 0.9 + r.Next() * 0.2; double l1 = r.Next(), l2 = r.Next(); s.Lag = 0.15 + l1 * l2 * 1.6; s.Nerve = r.Next(); s.OffL = (r.Next() - 0.5) * 3; s.OffB = (r.Next() - 0.5) * 3; u.Men.Add(s);
        }
        if (w.Realistic && u.Def.Gren > 0) { int left = u.Def.Charges; for (int i = u.Men.Count - 1; i >= 0; i--) { var s = u.Men[i]; if (u.Def.Category is "inf" or "recon" && s.Weapon >= 0) { s.Gren = u.Def.Gren; if (left > 0 && World.KindOf(u.Def.Weapons[s.Weapon]) is WK.Rifle or WK.Smg) { s.Charge = 1; left--; } } } }
        u.Carriers = u.Def.Weapons.Select((_, i) => Math.Max(1, ws.Count(x => x == i))).ToArray(); Place(w, u);
    }

    public static void Place(World w, Unit u)
    {
        u.Trail.Clear(); for (int i = 0; i < u.Men.Count; i++) { var s = u.Men[i]; var p = HaltSlot(u, i, u.Men.Count); s.X = p.x; s.Y = p.y; s.Face = u.Threat; Release(w, s); }
    }

    public static void Free(World w, Soldier s) => Release(w, s);
    static void Release(World w, Soldier s) { if (s.Cover < 0) return; var c = w.Cover.Points[s.Cover]; if (c.Occ == s.Id) c.Occ = 0; s.Cover = -1; }

    public static (double x, double y) HaltSlot(Unit u, int i, int n) => HaltSlot(u, i, n, u.X, u.Y, u.Real && u.Def.Mobility == "towed" ? u.Heading : u.Real && u.Def.Posts.Length > 0 ? u.Aim : u.Threat, u.Files);
    static readonly (double f, double s)[] SGun = { (-0.95, -0.62), (-1.15, 0.62), (-2.1, 1.15), (-2.7, -1.3), (-3.9, 1.7), (-4.6, -1.9), (-5.6, 0.8) }, SMg = { (-0.78, 0), (-0.5, 0.85), (-2.2, -1.2), (-2.6, 1.6), (-4.4, -2.4), (-4.9, 2.6), (-6, 0) }, SMor = { (-0.35, -0.75), (0.1, 0.85), (-1.3, 1.1), (-2.4, -1), (-3.6, 1.6), (-4.4, -1.6), (-5.2, 0.4) }, SPush = { (-1.1, -0.75), (-1.1, 0.75), (-2.1, -0.5), (-2.1, 0.5), (-3.3, -1.0), (-3.6, 1.0), (-4.8, 0) };
    static (double x, double y) Loc(double x, double y, double a, (double f, double s) q) => (x + Math.Cos(a) * q.f - Math.Sin(a) * q.s, y + Math.Sin(a) * q.f + Math.Cos(a) * q.s);
    /// <summary>Platz beim Schieben eines Geschützes: Räder und Holme</summary>
    public static (double x, double y) PushSlot(Unit u, int i)
    {
        // 0/1 am Holmende, 2/3 an den Rädern, 4/5 am Zugseil vorn, Rest geht hinterher
        if (i < u.Men.Count && u.Men[i].Post >= 0) i = u.Men[i].Post; bool at = u.Def.Category == "at"; double tl = u.Def.GunTl > 0 ? u.Def.GunTl : u.Def.Look.Kind switch { "howitzer" => 3.9, "fieldgun" => 2.95, _ => 2.35 }, wy = at ? 0.92 : 1.12; return Loc(u.X, u.Y, u.Heading, i switch { 0 => (-tl - 0.42, at ? -0.32 : -0.38), 1 => (-tl - 0.42, at ? 0.32 : 0.38), 2 => (-0.62, -wy), 3 => (-0.62, wy), 4 => (at ? 2.3 : 3.2, -0.95), 5 => (at ? 2.6 : 3.5, 0.95), _ => (-tl - 2.0, i % 2 == 0 ? -0.9 : 0.9) });
    }
    /// <summary>0 Holm, 1 Rad links vom Geschütz (Rad zur Rechten), 2 Rad rechts, 3 Seil</summary>
    public static int PushRole(Unit u, int i) => (i = i < u.Men.Count && u.Men[i].Post >= 0 ? u.Men[i].Post : i) < 2 ? 0 : i == 2 ? 1 : i == 3 ? 2 : 3;
    /// <summary>Platz des i-ten Mannes; files = Männer je Glied (0 = Vorgabe), beim Aufziehen einer Formation gewählt</summary>
    public static (double x, double y) HaltSlot(Unit u, int i, int n, double ux, double uy, double a, int files)
    {
        double fx = Math.Cos(a), fy = Math.Sin(a);
        if (u.Real && u.Def.Posts.Length > 0 && i < u.Men.Count && !u.Moving) return PostAt(u, Math.Max(0, u.Men[i].Post), ux, uy, a);
        if (u.Real && IsCrew(u) && u.Def.Look.Kind != "atrifle") return Loc(ux, uy, a, (u.Def.Look.Kind switch { "mg" => SMg, "mortar" => SMor, _ => SGun })[Math.Min(i, 6)]);
        if (IsCrew(u)) { if (i == 0) return (ux - fx * 2, uy - fy * 2); double bk = -4 - (i - 1) / 2 * 4, lt = (i % 2 != 0 ? 1 : -1) * 6; return (ux + fx * bk - fy * lt, uy + fy * bk + fx * lt); }
        int per = files > 0 ? Math.Min(files, n) : n > 8 ? (int)Math.Ceiling(n / 2.0) : n, row = i / per, col = i % per; var s = i < u.Men.Count ? u.Men[i] : null;
        double lat = (col - (per - 1) / 2.0) * 5 + (files > 0 ? (row % 2) * 2.5 : row > 0 ? 2.5 : 0) + (s?.OffL ?? 0), back = -row * 6 + (s?.OffB ?? 0); return (ux + fx * back - fy * lat, uy + fy * back + fx * lat);
    }

    /// <summary>Platz p am Geschütz. Wer am Rohr arbeitet, geht mit dem Rohr mit, die übrigen bleiben bei der Lafette</summary>
    public static (double x, double y) PostAt(Unit u, int p, double ux, double uy, double a) { var q = u.Def.Posts[Math.Min(p, u.Def.Posts.Length - 1)]; return Loc(ux, uy, q.Turns && !u.Limbered && ux == u.X && uy == u.Y ? u.Aim : a, (q.F, q.S)); }
    /// <summary>Fällt ein Mann aus, rückt der hinterste nach: Richtschütze und Ladeschütze sind immer zuerst besetzt</summary>
    static void Posts(World w, Unit u, List<Soldier> fit)
    {
        if (u.Def.Posts.Length == 0 || w.Time < u.PostAt) return; u.PostAt = w.Time + 0.5; var can = fit.Where(s => s.Rescue == 0).ToList(); if (can.Count == 0) can = fit; foreach (var s in u.Men) if (!can.Contains(s)) s.Post = -1;
        for (int p = 0; p < can.Count; p++) { if (can.Any(s => s.Post == p)) continue; var s = can.Where(s => s.Post < 0 || s.Post > p).OrderByDescending(s => s.Post < 0 ? 1000 : s.Post).FirstOrDefault(); if (s != null) s.Post = p; }
        var g = can.FirstOrDefault(s => s.Post == 0); if (g != null && g.Weapon != 0) { foreach (var s in u.Men) if (s.Weapon == 0) { s.Weapon = g.Weapon; s.Burst = 0; } g.Weapon = 0; g.Cool = Math.Max(g.Cool, 1.5); }
    }
    /// <summary>Sitzt oder kniet der Richtschütze an seinem Platz?</summary>
    public static bool AtGun(Unit u, Soldier s, double t) { if (u.Def.Posts.Length == 0) return true; if (s.Post != 0 || s.State != SS.Ok || s.Riding || s.Daze > t || s.Dive > t || s.Rescue != 0 || s.Lay && u.Def.Look.Kind != "mg") return false; var q = PostAt(u, 0, u.X, u.Y, u.Def.Mobility == "towed" ? u.Heading : u.Aim); return Hyp(q.x - s.X, q.y - s.Y) < 1.1; }

    /// <summary>Steht jemand am Richtplatz? Ohne ihn bewegt sich kein Rohr und fällt kein Schuss</summary>
    public static bool Manned(Unit u, double t) { if (u.Def.Posts.Length == 0) return true; foreach (var s in u.Men) if (AtGun(u, s, t)) return true; return false; }

    static (double x, double y) MarchSlot(Unit u, int i, double t)
    {
        var sm = u.Men[i]; double dist = (i + 1) * 4 + sm.OffB * 0.6 + Math.Sin(t * 0.23 + i * 1.7) * 0.8, acc = 0, px = u.X, py = u.Y;
        for (int k = u.Trail.Count - 1; k >= 0; k--)
        {
            var p = u.Trail[k]; double d = Hyp(p.X - px, p.Y - py);
            if (acc + d >= dist) { double q = (dist - acc) / Or(d, 1), x = px + (p.X - px) * q, y = py + (p.Y - py) * q, side = (i % 2 != 0 ? 1.2 : -1.2) + sm.OffL * 0.5 + Math.Sin(q * 0.31 + i * 2.3) * 0.5; return (x - Math.Sin(u.Heading) * side, y + Math.Cos(u.Heading) * side); }
            acc += d; px = p.X; py = p.Y;
        }
        return (px - Math.Cos(u.Heading) * (dist - acc), py - Math.Sin(u.Heading) * (dist - acc));
    }

    /// <summary>Tempo der Gruppe: unter Feuer langsamer, und sie wartet auf Nachzügler</summary>
    public static double Hold(World w, Unit u)
    {
        if (w.Time >= u.LookAt) { u.LookAt = w.Time + 0.4; double free = 0; double nx = -Math.Sin(u.Heading), ny = Math.Cos(u.Heading); foreach (double o in new[] { -7.0, -4, 4, 7 }) if (w.Nav!.Pass(0, u.X + nx * o, u.Y + ny * o)) free += 0.25; bool road = w.Map.TerrainAt(u.X, u.Y) == GameMap.ROAD && !u.Alert; u.Spread += ((road ? 0.22 : u.Alert ? 1.1 : 0.8) * Math.Max(0.2, free) - u.Spread) * 0.35; } double far = 0; int n = 0; foreach (var m in u.Men) if (Able(m) && m.Rescue == 0) { far += Hyp(m.X - u.X, m.Y - u.Y); n++; } far /= Math.Max(1, n); return (w.Time - u.ChefAt < 5 ? 0.35 : 1) * (w.Time - u.LastShotAt < 5 ? 0.62 : 1) * (far > 22 ? 0.25 : far > 15 ? 0.7 : 1);
    }
    /// <summary>lockerer Keil statt Gänsemarsch: Spitze vorn, Rest gestaffelt links und rechts, jeder mit eigenem Versatz; in Gassen und auf der Strasse rückt er zusammen</summary>
    static readonly double[] Enger = { 1, 0.75, 0.5, 0.3, 0.1, 0 };
    static (double x, double y) LooseSlot(World w, Unit u, int i, double t)
    {
        var s = u.Men[i]; int row = (i + 1) / 2; double side = i == 0 ? 0 : i % 2 == 1 ? 1 : -1, back = 1.5 + row * (3.0 - 1.1 * Math.Min(1, u.Spread)) + s.OffB * 0.8, lat = side * (0.9 + row * 2.1 * u.Spread) + s.OffL * 0.7 * Math.Min(1, u.Spread + 0.3) + Math.Sin(t * 0.35 + i * 1.9) * 0.5, acc = 0, px = u.X, py = u.Y, h = u.Heading;
        for (int k = u.Trail.Count - 1; k >= 0; k--) { var p = u.Trail[k]; double d = Hyp(p.X - px, p.Y - py); if (d < 1e-3) continue; h = Math.Atan2(py - p.Y, px - p.X); if (acc + d >= back) { double q = (back - acc) / d; px += (p.X - px) * q; py += (p.Y - py) * q; acc = back; break; } acc += d; px = p.X; py = p.Y; } if (acc < back) { px -= Math.Cos(h) * (back - acc); py -= Math.Sin(h) * (back - acc); }
        double x = px - Math.Sin(h) * lat, y = py + Math.Cos(h) * lat;
        // an Häusern rückt die Reihe zusammen, und zwar schon ein paar Meter vorher: Der Platz muss vom Weg der Gruppe aus frei zu erreichen sein
        if (Math.Abs(lat) > 0.3 && w.HausQuer(px + Math.Cos(h) * 5, py + Math.Sin(h) * 5, px - Math.Cos(h), py - Math.Sin(h), Math.Abs(lat) + 1)) { double k = 1; foreach (double q in Enger) { k = q; double qx = px - Math.Sin(h) * lat * q, qy = py + Math.Cos(h) * lat * q; if (!w.HausQuer(px, py, qx, qy, 0.5) && !w.HausQuer(qx, qy, qx + Math.Cos(h) * 4, qy + Math.Sin(h) * 4, 0.5)) break; } x = px - Math.Sin(h) * lat * k; y = py + Math.Cos(h) * lat * k; }
        if (w.Nav is { } nav && (!nav.Pass(0, x, y) || w.BarrierAcross(px, py, x, y, out _, out _) != null)) { x = px - Math.Sin(h) * lat * 0.2; y = py + Math.Cos(h) * lat * 0.2; } return (x, y);
    }
    public static void Update(World w, Unit u, double dt)
    {
        if (u.Armored) return; var m = w.Map; var rng = w.Rng; double t = w.Time; string mob = u.Def.Mobility; if (w.Realistic) foreach (var q in u.Men) if (q.HasFly && t > q.FlyT + q.FlyDur) q.HasFly = false;
        if (u.Trail.Count == 0 || Hyp(u.Trail[^1].X - u.X, u.Trail[^1].Y - u.Y) > 2) { u.Trail.Add(new Pt(u.X, u.Y)); if (u.Trail.Count > 40) u.Trail.RemoveAt(0); }
        if (u.Moving && !u.WasMoving) u.MoveStart = t; u.WasMoving = u.Moving;
        if (w.Realistic && u.Moving && u.Weapons.Any(x => x.Target >= 0 && w.Get(x.Target) is { } zi && Hyp(zi.X - u.X, zi.Y - u.Y) < 150)) u.ZielNah = t + 3;
        bool underFire = t - u.LastShotAt < 5; u.Alert = underFire || t - u.LastShotAt < 25 || u.Weapons.Any(x => x.Target >= 0) || u.State != US.Ok;
        var alive = u.Men.Where(s => s.State != SS.Dead && s.State != SS.Gone).ToList(); var fit = alive.Where(Able).ToList(); bool pinned = u.State == US.Pinned, routed = u.State == US.Routed, crew = IsCrew(u);
        if (w.Realistic) w.PickHunters(u);
        if (!u.Moving && t >= u.CoverAt && !routed) { u.CoverAt = t + 3; FindCover(w, u, fit); }
        bool loose = u.Real && mob == "foot" && !crew; u.Arriving = false; if (loose && u.Moving && !routed && u.Path.Count == 1 && Hyp(u.Path[0].X - u.X, u.Path[0].Y - u.Y) < 13) { u.Arriving = true; if (t >= u.CoverAt) { u.CoverAt = t + 1.2; double ox = u.X, oy = u.Y; u.X = u.Path[0].X; u.Y = u.Path[0].Y; FindCover(w, u, fit); u.X = ox; u.Y = oy; } }
        if (u.Moving && !u.Arriving) foreach (var s in fit) { Release(w, s); if (s.Dig >= 0) { var wk = w.Works[s.Dig]; if (wk.Digger == s.Id) wk.Digger = 0; s.Dig = -1; } if (s.LeeId > 0) s.LeeId = 0; }
        // Spaten oder Gewehr: ist der Feind nah oder das Feuer zu dicht, fällt die Schaufel, und erst dann wird geschossen
        if (w.Realistic) foreach (var s in u.Men) s.Spade = false; if (w.Realistic && u.Dig != null) { if (w.DigDanger(u)) u.FightUntil = t + 9; if (t < u.FightUntil) foreach (var s in fit) if (s.Dig >= 0) { var wk = w.Works[s.Dig]; if (wk.Digger == s.Id) wk.Digger = 0; s.Dig = -1; u.CoverAt = 0; } }
        if (u.Dig != null && !u.Moving && !routed && !(w.Realistic && t < u.FightUntil)) AssignDigs(w, u, fit);
        if (t >= u.RescueAt && t - u.Nah > 4)
        {
            u.RescueAt = t + 1;
            foreach (var v in alive)
            {
                if (v.State != SS.Wounded || fit.Any(s => s.Rescue == v.Id) || routed || u.Supp >= 60) continue;
                Soldier? best = null; double bd = 50; foreach (var s in fit) { if (s.Rescue != 0 || (crew && s.Weapon >= 0)) continue; double d = Hyp(s.X - v.X, s.Y - v.Y); if (d < bd) { bd = d; best = s; } }
                if (best == null) continue; best.Rescue = v.Id; best.RescueT = 0; Release(w, best);
                if (u.Smoke > 0 && w.Time - u.LastShotAt < 5) { w.AddSmoke(v.X + Math.Cos(u.Threat) * 12, v.Y + Math.Sin(u.Threat) * 12, "grenade"); u.Smoke--; w.Shout(u, "cover"); }
            }
        }
        if (w.Realistic) Posts(w, u, fit);
        for (int wi = 0; wi < u.Def.Weapons.Length; wi++) { if (u.Def.Weapons[wi].Squad || fit.Any(s => s.Weapon == wi)) continue; var tk = fit.FirstOrDefault(s => s.Weapon == -1 || u.Def.Weapons[s.Weapon].Squad); if (tk != null) { tk.Weapon = wi; tk.Cool = 3; } }

        Span<double> ox0 = stackalloc double[64], oy0 = stackalloc double[64];
        for (int i = 0; i < u.Men.Count; i++)
        {
            var s = u.Men[i]; if (s.State == SS.Dead || s.State == SS.Gone) continue; if (w.Realistic) { ox0[i & 63] = s.X; oy0[i & 63] = s.Y; }
            if (s.State == SS.Wounded) { if (!w.MedicNear(u.Side, s.X, s.Y)) s.Bleed -= dt; s.Prone = true; s.Moving = false; if (s.Bleed <= 0) w.SoldierDies(u, s); continue; }
            if (w.Realistic && w.Seated(u, s, i, dt)) continue;
            if (s.State == SS.Stable) { s.Prone = true; if (Hyp(s.X - u.X, s.Y - u.Y) > 60) s.State = SS.Gone; continue; }
            if (s.Daze > w.Time || s.Dive > w.Time) { s.Moving = false; s.ClimbDur = 0; continue; }
            if (w.Realistic && t - s.ThrowAt < World.WurfDauer) { s.Moving = false; s.Sp = 0; continue; }
            if (s.Climbing) { s.ClimbT += dt; double q = Clamp(s.ClimbT / s.ClimbDur, 0, 1); q = s.ClimbK is "jump" or "door" ? q : s.ClimbK == "raus" ? q < 0.35 ? 0 : (q - 0.35) / 0.65 * ((q - 0.35) / 0.65) * (3 - 2 * (q - 0.35) / 0.65) : q * q * (3 - 2 * q); s.X = s.ClX0 + (s.ClX1 - s.ClX0) * q; s.Y = s.ClY0 + (s.ClY1 - s.ClY0) * q; s.Moving = true; s.Prone = s.Kneel = false; if (s.ClimbT >= s.ClimbDur) { s.ClimbDur = 0; s.Sp = s.ClimbK is "jump" or "door" ? Math.Max(s.Sp, 1.2) : 0.8; if (s.ClimbK == "auf") { s.Riding = true; s.Moving = false; s.Sp = 0; } else if (s.ClimbK == "ab") s.Wagen = 0; } continue; }
            if (w.Realistic && w.Weichen(s, dt)) continue;
            if (w.Realistic && w.NahHalt(u, s)) continue;
            if (s.LeeId > 0) { var lv = w.Get(s.LeeId); if (lv == null || lv.Dead || lv.V > 0.5 || u.Moving || s.Cover >= 0) s.LeeId = 0; }
            double tx, ty; var lead = u.FollowId > 0 && u.Path.Count == 0 ? w.Get(u.FollowId) : null;
            if (w.Realistic && w.MountGoal(u, s, i, out tx, out ty)) { }
            else if (s.Dig >= 0 && !u.Moving && s.Rescue == 0)
            {
                var wk = w.Works[s.Dig];
                if (Hyp(s.X - wk.X, s.Y - wk.Y) < 0.7)
                {
                    s.Moving = false; s.Prone = false; s.Kneel = false; s.Spade = true; if (w.Realistic) { double sw = Math.Floor((t + s.Id * 0.37) / 7); s.Face = wk.A + (((int)sw + s.Id) % 2 == 0 ? 0 : Math.PI) + 0.5 * Math.Sin(sw * 2.4 + s.Id); } else s.Face = u.Threat; double rate = 1.0 / (wk.Kind == World.TW.Shelter ? 34 : wk.Kind == World.TW.Nest ? 16 : wk.Trench ? 9 : 20); if (w.Realistic && w.IsEngineer(u)) rate *= 1.15; if (pinned) rate *= 0.3; if (!w.Realistic && w.Time - s.LastFired < 2) rate *= 0.3;
                    wk.Progress += rate * dt; if (w.Realistic) w.WorkDent(wk); if (wk.Progress >= 1) FinishWork(w, u, s); continue;
                }
                tx = wk.X; ty = wk.Y;
            }
            else if (s.Rescue != 0)
            {
                var v = u.Men.Find(o => o.Id == s.Rescue); if (v == null || v.State != SS.Wounded) { s.Rescue = 0; continue; }
                tx = v.X + 0.9; ty = v.Y;
                if (Hyp(s.X - tx, s.Y - ty) < 1.5) { s.Moving = false; s.Prone = true; s.RescueT += dt; if (s.RescueT >= (w.MedicNear(u.Side, s.X, s.Y) ? 6 : 11.5)) { v.State = SS.Stable; s.Rescue = 0; } continue; }
            }
            else if (u.Pushing) { (tx, ty) = PushSlot(u, i); }
            else if (lead != null && u.Moving) (tx, ty) = w.FollowSlot(u, lead, i);
            else if (u.Moving)
            {
                bool hop = false; if (t - u.MoveStart < (i == 0 && loose && !underFire ? Math.Max(1.0, s.Lag) : s.Lag) && !routed) { s.Moving = false; continue; }
                // Feuer und Bewegung: beschossen immer, sonst sobald ein Ziel nahe ist; im Laufschritt wird durchgelaufen
                if (loose && (underFire || !u.Run && t < u.ZielNah) && !pinned && !routed && !u.Arriving)
                {
                    // halbe Gruppe springt, die andere liegt und schiesst; Wechsel alle 6,6 s
                    int phase = (int)Math.Floor((t + u.Id * 0.7 + s.Lag * 0.9) / 6.6); if ((phase + i) % 2 == 0 && t - u.MoveStart > 1)
                    {
                        // die Pause in der nächsten Deckung machen, nicht dort, wo man gerade steht
                        if (s.HopNr != phase) { s.HopNr = phase; s.HopTo = false; double bs = 0.8, hx = Math.Cos(u.Heading), hy = Math.Sin(u.Heading), sx = u.X + Math.Cos(u.Threat) * 300, sy = u.Y + Math.Sin(u.Threat) * 300; foreach (int ci in w.Cover.Near(s.X, s.Y, 5.5)) { var c = w.Cover.Points[ci]; if (c.Occ != 0 && c.Occ != s.Id || c.Kind == "house") continue; double vor = (c.X - s.X) * hx + (c.Y - s.Y) * hy; if (vor < -1.2) continue; double sc = w.Cover.Protection(ci, sx, sy) + Hyp(c.X - s.X, c.Y - s.Y) * 0.05 - vor * 0.02; bool frei = true; foreach (var o in u.Men) if (o != s && o.HopTo && Hyp(o.HopX - c.X, o.HopY - c.Y) < 0.9) frei = false; if (frei && sc < bs && w.BarrierAcross(s.X, s.Y, c.X, c.Y, out _, out _) == null) { bs = sc; s.HopX = c.X; s.HopY = c.Y; s.HopTo = true; } } }
                        if (s.HopTo && Hyp(s.HopX - s.X, s.HopY - s.Y) > 0.7) { hop = true; goto Los; }
                        s.Moving = false; s.Sp = 0; s.Prone = s.Nerve < 0.75 || u.Supp > 25; s.Kneel = !s.Prone; s.Face = u.Threat; continue;
                    }
                }
                else if (underFire && !pinned && !routed && !crew && mob == "foot")
                {
                    if (s.LieUntil > t) { s.Moving = false; s.Prone = true; s.Face = u.Threat; continue; }
                    if (s.RushUntil < t) { if (s.LieUntil > t - 0.3) s.RushUntil = t + 2.5 + rng.Next() * 2.5; else { s.LieUntil = t + 1.2 + rng.Next() * 2 * (1.3 - s.Nerve); continue; } }
                }
                Los: if (hop) { tx = s.HopX; ty = s.HopY; }
                else if (u.Arriving) { if (s.Cover >= 0) { var c = w.Cover.Points[s.Cover]; tx = c.X; ty = c.Y; } else (tx, ty) = HaltSlot(u, i, u.Men.Count, u.Path[0].X, u.Path[0].Y, u.Threat, u.Files); } else (tx, ty) = loose ? LooseSlot(w, u, i, t) : MarchSlot(u, i, t);
            }
            else if (w.Realistic && crew && lead == null && s.Post >= 0 && u.Def.Posts.Length > 0 && !u.Limbered && !(s.Cover >= 0 && !World.AmRohr(u.Def.Posts[Math.Min(s.Post, u.Def.Posts.Length - 1)].Role) && u.Alert)) (tx, ty) = w.Postenplatz(u, s);
            else if (s.Cover >= 0) { var c = w.Cover.Points[s.Cover]; tx = c.X; ty = c.Y; }
            else if (s.LeeId > 0) (tx, ty) = w.LeeAt(w.Get(s.LeeId)!, s.LeeI);
            else (tx, ty) = lead != null ? w.FollowSlot(u, lead, i) : HaltSlot(u, i, u.Men.Count);
            bool hunt = s.Hunt > 0 && w.HuntGoal(u, s, ref tx, ref ty);
            bool fp = w.Realistic && !hunt && !u.Moving && s.Rescue == 0 && s.Dig < 0 && lead == null && !u.Pushing && !routed && (!crew || u.Def.Look.Kind == "atrifle") && !s.Riding && !u.Remount && u.MountId == 0 && w.FirePlace(u, s, ref tx, ref ty);
            // in fester Deckung oder schon unten: den Kopf einziehen, die Ruhigen kürzer als die Ängstlichen
            if (w.Realistic && t - s.Near < 0.12 && t - s.DuckUntil > 0.9 + 2.2 * s.Nerve && !routed && !s.Moving && (s.Cover >= 0 || s.Lay || s.LeeId > 0)) s.DuckUntil = t + 0.35 + (1.15 - s.Nerve) * (0.5 + 1.7 * rng.Next()) * (pinned ? 1.6 : 1);
            // beschossen: erst hinwerfen, dann weiter; wer mitten im Sprung ist, läuft ihn zu Ende
            if (w.Realistic && !hunt && !crew && mob != "horse" && !routed && lead == null && s.LeeId == 0 && t - s.Near < 0.35 + 1.6 * (1.2 - s.Nerve) && t - s.Near > 0.18 * s.Nerve && !(s.Moving && !s.Lay && t - s.LayT < 1.2 + 3 * s.Nerve) && !(s.Cover >= 0 && !s.Moving && (w.Cover.Points[s.Cover].Kind is "trench" or "house" or "wall" or "hauswand" or "ruin" or "wreck" || Things.Hard(w.Cover.Points[s.Cover].Kind)))) { s.Moving = false; s.Sp = 0; s.Prone = true; s.Kneel = false; if (!u.Moving && s.Cover < 0) s.Face = u.Threat; continue; }
            if (w.Realistic && !s.Riding && mob is not ("horse" or "wheel")) { if (w.DoorWay(u, s, ref tx, ref ty) || !(pinned && s.Lay) && w.TrenchWay(u, s, ref tx, ref ty)) continue; }
            bool amGeraet = w.Realistic && crew && !u.Moving && s.Post >= 0 && u.Def.Posts.Length > 0; if (w.Realistic && !s.Riding && mob != "horse") { if (!fp && !amGeraet && s.In < 0) w.Zielfrei(s, ref tx, ref ty); if (s.In < 0 && !u.Einsteigt && w.Haengt(u, s, ref tx, ref ty)) continue; }
            bool umweg = w.Realistic && mob == "towed" && !s.Riding && !u.Limbered && w.UmWagen(u, s, ref tx, ref ty);
            double dx = tx - s.X, dy = ty - s.Y, d = Hyp(dx, dy); s.ZielX = tx; s.ZielY = ty;
            if (d < (fp || umweg || u.Einsteigt ? 0.16 : w.Realistic && !s.Moving ? 0.7 : 0.4))
            {
                s.Moving = false; s.Sp = 0; s.Stam = Math.Min(1, s.Stam + 0.05 * dt); string? ck = s.Cover >= 0 ? w.Cover.Points[s.Cover].Kind : null; if (fp) { s.Prone = s.Stance == 0; s.Kneel = s.Stance == 1; s.Face = Math.Atan2(s.TgY - s.Y, s.TgX - s.X); continue; } bool hard = ck is "house" or "wall" or "corner" or "rubble" || w.Realistic && (ck is "trench" or "stack" or "hauswand" or "ruin" or "wreck" || ck != null && Things.Hard(ck) || s.LeeId > 0 || lead != null);
                if (crew)
                {
                    var k = u.Def.Look.Kind;
                    if (k is "mg" or "atrifle") { s.Prone = pinned || s.Weapon >= 0 || u.Alert; s.Kneel = !s.Prone; s.Face = u.Aim; if (s.Weapon >= 0 || u.Alert) s.Face = u.Threat; if (w.Realistic && k == "mg") { if (s.Post >= 0 && u.Def.Posts.Length > 0 && !World.AmRohr(u.Def.Posts[Math.Min(s.Post, u.Def.Posts.Length - 1)].Role)) w.Postenhaltung(u, s, pinned); else s.Face = u.Aim; continue; } } else { s.Prone = pinned; if (w.Realistic && u.Def.Posts.Length > 0 && s.Post >= 0) { w.Postenhaltung(u, s, pinned); continue; } }
                }
                else if (u.Alert) { s.Prone = !hard && (underFire || w.Realistic && s.Lay && t - u.LastShotAt < 16 || u.Supp > 15 + s.Nerve * 25 || s.Nerve < 0.6); s.Kneel = !s.Prone && !hard; }
                else { s.Prone = false; s.Kneel = s.Nerve > 0.55; } if (hard && w.Realistic && u.Alert) s.Kneel = ck is not ("trench" or "house" or "hauswand") || ck == "hauswand" && s.Nerve < 0.5;
                if (s.LookAt < t) { s.LookAt = t + 2 + rng.Next() * 6; s.LookDir = u.Threat + (rng.Next() - 0.5) * (u.Alert ? 1.2 : 2.6); if (w.Realistic && !u.Alert && i > 0 && i % 3 == 0) s.LookDir = u.Threat + (i % 2 == 0 ? 1 : -1) * (1.5 + 1.5 * rng.Next()); }
                s.Face = s.LookDir ?? u.Threat; continue;
            }
            if (w.Realistic && !u.Pushing && w.Nav != null && w.Vault(u, s, dx, dy, d, mob == "horse" && s.Riding ? 3.2 : 0.75, out double vx, out double vy))
            {
                if (s.Climbing) { if ((pinned || w.Realistic && s.Lay && t < s.HoldT) && !routed && !s.Riding) { s.ClimbDur = 0; s.Moving = false; s.Prone = true; s.Sp = 0; continue; } if (mob == "wheel" && s.Riding) { s.ClimbDur = 0; w.TearFence(s); } else { s.Moving = true; continue; } } else { dx = vx - s.X; dy = vy - s.Y; d = Math.Max(0.05, Hyp(dx, dy)); }
            }
            s.Kneel = false; s.Moving = true; int terr = m.TerrainAt(s.X, s.Y); double spd = (w.Realistic && !s.Riding && (mob == "horse" || mob == "wheel") ? 2.3 : u.Def.Speed) * u.RunK, vv = spd * Math.Max(0.3, GameMap.Speed[0][terr] * m.Schnee(s.X, s.Y, 0, terr));
            if (mob is "horse" or "wheel" && (s.Riding || !w.Realistic)) vv = spd * Math.Max(0.2, GameMap.Speed[u.Def.Mob][terr]);
            s.Crawl = pinned && !crew && mob == "foot"; if (pinned) vv *= s.Crawl ? 0.3 : 0.4; vv *= s.Pace; if (u.Einsteigt && !pinned) vv *= 1.55;
            if (lead != null && u.Moving) vv *= d > 4 ? 1.9 : d > 1.2 ? 1.35 : 1;
            if (d > 25 && !s.Crawl) vv *= 1.5; else if (underFire && u.Moving && d > 6 && !s.Crawl) vv *= 1.3;
            s.Prone = (pinned && !u.Moving) || s.Crawl; vv *= 0.62 + 0.38 * s.Stam; bool run = vv > u.Def.Speed * 1.15 && mob == "foot"; s.Stam = Math.Max(0, Math.Min(1, s.Stam + (run ? -0.07 : 0.015) * dt));
            double vt = Math.Min(vv, Math.Sqrt(2 * 3 * Math.Max(0, d - 0.3)) + 0.3), accM = mob == "horse" ? 1.6 : mob == "wheel" ? 1.8 : 3.2; s.Sp = vt > s.Sp ? Math.Min(vt, s.Sp + accM * dt) : Math.Max(vt, s.Sp - 5 * dt);
            double step = Math.Min(d, s.Sp * dt), nx = s.X + dx / d * step, ny = s.Y + dy / d * step;
            if (GameMap.Speed[0][m.TerrainAt(nx, ny)] > 0) { double kx = s.X, ky = s.Y; s.X = nx; s.Y = ny; if (w.Realistic && s.In < 0) w.KeepOff(s, kx, ky); } else { double ax = u.X - s.X, ay = u.Y - s.Y, al = Or(Hyp(ax, ay), 1); s.X += ax / al * step; s.Y += ay / al * step; }
            double fd = AngleDiff(Math.Atan2(dy, dx), s.Face), fr = (mob == "horse" ? 1.8 : 5) * dt; s.Face += Math.Max(-fr, Math.Min(fr, fd));
        }
        if (w.Realistic && mob != "horse" && u.Men.Count <= 64) for (int i = 0; i < u.Men.Count; i++) if (u.Men[i].State == SS.Ok) w.Calm(u, u.Men[i], ox0[i], oy0[i], dt);
        int n = 0, inC = 0; foreach (var s in u.Men) if (Able(s)) { n++; if ((s.Cover >= 0 || s.LeeId > 0) && !s.Moving) inC++; } u.Strength = n; u.CoverRatio = n > 0 ? (double)inC / n : 0;
    }

    static void AssignDigs(World w, Unit u, List<Soldier> fit)
    {
        var d = u.Dig!; int open = 0;
        for (int i = 0; i < fit.Count; i++)
        {
            var s = fit[i]; if (s.Rescue != 0) continue; if (s.Dig >= 0) { open++; continue; }
            if (!d.Trench)
            {
                if (s.Cover >= 0 && w.Cover.Points[s.Cover].Kind == "trench") continue; if (!d.Assigned.Add(s.Id)) continue; double x, y; if (s.Cover >= 0) { var c = w.Cover.Points[s.Cover]; x = c.X; y = c.Y; } else (x, y) = HaltSlot(u, i, u.Men.Count);
                Release(w, s); s.Dig = w.AddWork(x, y, false, u.Threat, u.Id); w.Works[s.Dig].Digger = s.Id; open++;
            }
            else { int k = d.Works.FindIndex(wi => !w.Works[wi].Done && w.Works[wi].Digger == 0); if (k < 0) continue; if (w.Realistic) { double bd = 1e9; for (int q = 0; q < d.Works.Count; q++) { var o = w.Works[d.Works[q]]; if (o.Done || o.Digger != 0) continue; double e = Hyp(o.X - s.X, o.Y - s.Y) + q * 0.15; if (e < bd) { bd = e; k = q; } } } Release(w, s); s.Dig = d.Works[k]; w.Works[s.Dig].Digger = s.Id; open++; }
        }
        if (open == 0 && !(d.Trench && d.Works.Any(wi => !w.Works[wi].Done))) { u.Dig = null; u.CoverAt = 0; }
    }

    static void FinishWork(World w, Unit u, Soldier s)
    {
        var wk = w.Works[s.Dig]; wk.Done = true; wk.Digger = 0; wk.Progress = 1; if (w.Realistic && wk.Trench) w.Nav?.Refresh(wk.X, wk.Y, 6); int ci = w.Cover.Add(wk.X, wk.Y, w.Realistic ? 0.1 : 0.25, w.Realistic ? wk.Kind == World.TW.Shelter ? 0.02 : 0.08 : 0.25, 0, 0, "trench"); s.Dig = -1;
        if (w.Realistic && wk.Trench) { double ca = Math.Cos(wk.A), sa = Math.Sin(wk.A), o = wk.Kind == World.TW.Trench ? 0.78 : 0.7; if (ci >= 0) { w.Cover.Points[ci].X -= ca * o; w.Cover.Points[ci].Y -= sa * o; } w.Cover.Add(wk.X + ca * o, wk.Y + sa * o, 0.1, wk.Kind == World.TW.Shelter ? 0.02 : 0.08, 0, 0, "trench"); if (wk.Kind == World.TW.Shelter) w.ShelterRev++; }
        if (!wk.Trench && ci >= 0) { Release(w, s); w.Cover.Points[ci].Occ = s.Id; s.Cover = ci; } u.CoverAt = 0;
    }

    static void FindCover(World w, Unit u, List<Soldier> fit)
    {
        bool target = u.Real && !u.HoldFire && u.Supp < 52 && u.Weapons.Any(q => q.Target >= 0), hide = u.Real && u.Alert && !target;
        if (IsCrew(u) && !(u.Real && u.Def.Look.Kind == "atrifle")) return; var g = w.Cover; double sx = u.X + Math.Cos(u.Threat) * 300, sy = u.Y + Math.Sin(u.Threat) * 300; var hs = w.Map.Houses;
        int house = hs.FindIndex(h => !h.Ruin && Hyp(h.X - u.X, h.Y - u.Y) < Math.Max(h.W, h.H) / 2 + 6 && h.Kind != "barn"); if (u.Def.Mobility == "horse" && w.Realistic) house = -1;
        for (int i = 0; i < fit.Count; i++)
        {
            var s = fit[i]; if (s.Rescue != 0 || s.Dig >= 0) continue; var (lx, ly) = HaltSlot(u, i, u.Men.Count);
            if (s.Cover >= 0) { if (g.Protection(s.Cover, sx, sy) < 0.8 && !(target && g.Points[s.Cover].Kind == "hauswand" && s.Nerve > 0.35)) continue; Release(w, s); } if (s.LeeId > 0) { if (w.LeeGood(u, s)) continue; s.LeeId = 0; }
            int best = -1; double bs = 0.85; var cands = g.Near(lx, ly, w.Realistic ? u.Alert ? 22 : 17 : 16); if (house >= 0) { var c0 = g.Near(hs[house].X, hs[house].Y, 18); c0.AddRange(cands); cands = c0; }
            foreach (int ci in cands) { var c = g.Points[ci]; if (c.Occ != 0 || (c.Kind == "house" && house >= 0 && c.House != house)) continue; if (c.Kind == "house" && u.Def.Mobility == "horse" && w.Realistic) continue; double sc = g.Protection(ci, sx, sy) + Hyp(c.X - lx, c.Y - ly) * 0.012; if (house >= 0 && c.House == house) sc -= 0.2; if (u.Real) { if (c.Kind == "hauswand") sc += hide ? 0.02 : target ? 0.5 : 0.22; else if (c.Kind is "corner" or "ruin" && target) sc -= 0.08; if (c.Kind != "house" && sc < bs && w.BarrierAcross(lx, ly, c.X, c.Y, out _, out _) is { } ob && ob.Kind != "hedge") sc += c.Kind == ob.Kind ? 0.12 : 0.25; } if (sc < bs) { bs = sc; best = ci; } }
            if (u.Real && u.Alert && u.Def.Mobility != "horse") { var lee = w.FindLee(u, lx, ly, 20, u.Threat); if (lee.id > 0 && lee.score < bs) { s.LeeId = lee.id; s.LeeI = lee.slot; continue; } }
            if (best >= 0) { g.Points[best].Occ = s.Id; s.Cover = best; }
        }
    }

    static (double hit, double he) Exposure(World w, Soldier s, double sx, double sy)
    {
        if (s.Cover >= 0 && !s.Moving) { var c = w.Cover.Points[s.Cover]; if (Hyp(c.X - s.X, c.Y - s.Y) < 1.5) return (w.Cover.Protection(s.Cover, sx, sy), c.QHe); }
        double th = GameMap.CoverHit[w.Map.TerrainAt(s.X, s.Y)]; return ((s.Prone ? 0.6 : 1) * (th < 1 ? 0.85 : 1) * (s.Moving ? 0.9 : 1), s.Prone ? 0.6 : 1);
    }

    public static (bool hit, double x, double y) ShootSoft(World w, double ox, double oy, Nation side, Unit t, Weapon wp, double acc, double share)
    {
        var fit = t.Men.Where(Able).ToList(); if (fit.Count == 0) return (false, t.X, t.Y); var s = fit[(int)Math.Floor(w.Rng.Next() * fit.Count)]; double p = Math.Min(0.95, acc * Exposure(w, s, ox, oy).hit * wp.He * Rules.Lethality); bool hit = w.Rng.Next() < p; double supp = wp.Supp * share * (1 - 0.35 * t.CoverRatio); t.LastShotAt = w.Time;
        if (wp.Aoe >= 4) { double off = hit ? 0 : 6 + w.Rng.Next() * 10, a = w.Rng.Next() * 6.28, ix = s.X + Math.Cos(a) * off, iy = s.Y + Math.Sin(a) * off; Blast(w, ix, iy, wp, side, hit ? s.Id : 0); t.Supp += supp; return (hit, ix, iy); }
        if (hit) { w.Casualty(t, s); t.Supp += supp; } else t.Supp += supp * 0.5; return (hit, s.X, s.Y);
    }

    /// <summary>dicht neben dem Loch oder Graben: die Erdwand fängt das meiste ab, erst ein Einschlag im Graben selbst trifft voll</summary>
    static double Schirm(World w, Soldier s, double x, double y, double d, double kern) { double h = w.HeShield(s, x, y); return h > 0.3 || d < 0.7 ? 1 : Math.Max(h, 0.42 * (1 - 0.6 * (d - 0.7) / Math.Max(0.1, kern - 0.7))); }
    public static void Blast(World w, double x, double y, Weapon wp, Nation side, int direct = 0)
    {
        double aoe = Or(wp.Aoe, 8), center = Math.Min(0.9, 0.15 + wp.He * 0.1); var rng = w.Rng;
        for (int ui = 0; ui < w.Units.Count; ui++)
        {
            var u = w.Units[ui]; if (u.Side == side || u.Dead || u.Armored || Hyp(u.X - x, u.Y - y) > aoe * 3 + 50) continue; double near = 0;
            foreach (var s in u.Men)
            {
                if (s.State == SS.Dead || s.State == SS.Gone) continue; double d = Hyp(s.X - x, s.Y - y); if (d > aoe * 3) continue; near = Math.Max(near, 1 - d / (aoe * 3)); if (w.Realistic && s.Id != direct && w.Shielded(x, y, s)) continue; double tr = aoe * 1.4;
                if (d < tr && s.State == SS.Ok && !s.HasFly)
                {
                    double k = 1 - d / tr, dist = k * Math.Min(6, aoe * 0.4) * (0.6 + 0.4 * rng.Next()); if (w.Realistic && w.Sunk(s) > 0.6 && d > 1.2) dist = 0;
                    if (dist > 0.8) { double ang = d > 0.2 ? Math.Atan2(s.Y - y, s.X - x) : rng.Range(0, Math.PI * 2); Fly(s, w.Time, 0.35 + dist * 0.07); s.X = Math.Max(1, Math.Min(w.Map.Width - 1, s.X + Math.Cos(ang) * dist)); s.Y = Math.Max(1, Math.Min(w.Map.Height - 1, s.Y + Math.Sin(ang) * dist)); s.Face = ang; Release(w, s); s.Prone = true; s.Daze = w.Time + 1.5 + k * 3.5; }
                    else if (k > 0.2) s.Daze = w.Time + 0.8 + k * 2;
                }
                if (d > aoe && s.Id != direct) continue; double p; if (w.Realistic) p = s.Id == direct ? 0.97 : d < aoe * 0.13 + 0.4 ? 0.95 * Schirm(w, s, x, y, d, aoe * 0.13 + 0.4) : 0.95 * Math.Min(1, 0.5 + wp.He * 0.24) * Math.Pow(1 - d / aoe, 1.15) * w.HeShield(s, x, y); else { p = s.Id == direct ? 0.85 : center * Math.Pow(1 - d / aoe, 1.2); p *= Exposure(w, s, x, y).he; }
                if (s.State == SS.Ok && rng.Next() < p) w.Casualty(u, s); else if (s.State != SS.Ok && rng.Next() < p * 0.5) w.SoldierDies(u, s);
            }
            if (near > 0) { u.Supp += wp.Supp * near * (1 - 0.3 * u.CoverRatio); u.LastShotAt = w.Time; }
        }
    }

    static (double x, double y) RandomMan(World w, Unit t) { int n = t.Men.Count(Able); if (n == 0) return (t.X, t.Y); int k = (int)Math.Floor(w.Rng.Next() * n); foreach (var m in t.Men) if (Able(m) && k-- == 0) return (m.X, m.Y); return (t.X, t.Y); }

    public static void Fire(World w, Unit u, double dt)
    {
        if (u.State == US.Routed && !w.Realistic) return; var rng = w.Rng; double T = w.Time; bool flucht = u.State == US.Routed;
        foreach (var s in u.Men)
        {
            if (w.Realistic && Able(s)) { bool nah = w.ImNahkampf(s) && !(s.Gren > 0 && s.NahD > 9 && s.GCool <= 0); if (nah && w.NahFeuer(u, s, dt)) { s.GCool = (s.GCool ?? rng.Range(0, 3)) - dt; continue; } if (flucht) continue; }
            if (w.Realistic && (s.Dig >= 0 || s.Climbing)) continue; if (!Able(s) || s.Weapon < 0 || s.Riding || s.Rescue != 0 || w.Realistic && (T < s.BusyT || s.Blind && !s.Moving && !IsCrew(u)) || s.Daze > T || s.Dive > T) continue; var ws = u.Weapons[s.Weapon]; var wp = ws.W;
            s.GCool = (s.GCool ?? rng.Range(0, 3)) - dt;
            if (w.Realistic && w.CloseAssault(u, s)) continue;
            if (s.Gren > 0 && s.GCool <= 0 && !s.Moving && !u.HoldFire && wp.Squad)
            {
                s.GCool = rng.Range(1.5, 3); var t = ws.Target >= 0 ? w.Get(ws.Target) : null;
                if (t != null && !t.Dead && !t.Armored)
                {
                    var (ax, ay) = RandomMan(w, t); double d = Hyp(ax - s.X, ay - s.Y);
                    if (d < (w.Realistic ? World.WurfHg : 28) && d > 6 && T - u.GrenAt > (w.Realistic ? 2.4 : 5) && rng.Next() < (w.Realistic ? 0.6 : 0.3)) { u.GrenAt = T; double sp = w.Realistic ? 0.6 + d * 0.065 : 0.6 + d * 0.09, gx = ax + rng.Gauss() * sp, gy = ay + rng.Gauss() * sp; w.ThrowGrenade(u, s.X, s.Y, gx, gy, s); s.Gren--; s.ThrowAt = T; s.Face = Math.Atan2(ay - s.Y, ax - s.X); s.Cool = Math.Max(s.Cool, 2.5); continue; }
                }
            }
            if (w.Realistic) { w.FireR(u, ws, s, dt); continue; }
            if (wp.Squad && ws.Target >= 0 && !u.HoldFire && !(s.Reload > T) && !s.Moving)
            {
                s.VCool = (s.VCool ?? rng.Range(0, 6)) - dt;
                if (s.VCool <= 0)
                {
                    s.VCool = rng.Range(3.5, 8); var t = w.Get(ws.Target);
                    if (t != null && !t.Dead && Hyp(t.X - s.X, t.Y - s.Y) < wp.Range)
                    {
                        var (ax, ay) = RandomMan(w, t); double e1 = ax + rng.Gauss() * 1.5, e2 = ay + rng.Gauss() * 1.5; w.AddFx(new Fx { Kind = "tracer", X0 = s.X, Y0 = s.Y, X1 = e1, Y1 = e2, T0 = T, Dur = 0.12, R = 1, Side = u.Side, UnitId = u.Id }); s.LastFired = T; s.Face = Math.Atan2(ay - s.Y, ax - s.X);
                        var mg = MagOf(wp); s.Mag = (s.Mag ?? mg.n) - 1; if (s.Mag <= 0) { s.Mag = mg.n; s.Reload = T + mg.t; }
                    }
                }
            }
            s.Cool -= dt; if (s.Cool > 0 || ws.Ammo <= 0 || (u.Def.Setup > 0 && u.SetupLeft > 0)) continue; double rof = wp.Squad ? wp.Rof / u.Carriers[s.Weapon] : wp.Rof;
            if (wp.Indirect) { if (u.Moving) continue; var p = w.IndirectTarget(u, wp); if (p == null) continue; u.AimPt = p; if (!w.AimedAt(u, p.X, p.Y)) continue; w.ShootIndirect(u, ws, p); }
            else
            {
                if (ws.Target < 0) continue; bool forced = u.Order == OT.Attack && u.OrderTarget == ws.Target; if (u.HoldFire && !forced) continue; var t = w.Get(ws.Target); if (t == null || t.Dead || (u.Def.Mobility == "horse" && u.Moving) || !w.AimedAt(u, t.X, t.Y)) continue;
                w.ShootDirect(u, ws, t, s.X, s.Y, wp.Squad ? 1.0 / u.Carriers[s.Weapon] : 1, s.Moving);
            }
            s.LastFired = T; s.Cool = 60 / rof * rng.Range(0.8, 1.2);
        }
    }
}
