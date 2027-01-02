using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

public enum WK { Rifle, Mg, HeavyMg, AtRifle, Auto, Gun, Howitzer, Mortar, Flame, Charge, Smg }
/// <summary>Geschoss im Flug</summary>
public class Shot { public Unit? By; public double X, Y, Z, VX, VY, VZ, PX, PY, PZ, Life, Dist, Max, G, SuppK, DmgK; public Weapon W = null!; public WK Kind; public Nation Side; public int Slot, Nr, From, House = -1, LastUnit = -1; public bool Tracer, Dead, Whistled; public double Age; /** Fliegerbombe (kg); Schuss in die Luft: trifft nichts am Boden, zerlegt sich als Wolke */ public int Bombe; public bool Luft; public double Wolke; }
/// <summary>Trefferkasten eines Fahrzeugs: Wanne und Turm</summary>
public class Hull { public double Len, Wid, H1, H2, TL, TW, TX; }
public class Hulk { public double X, Y, A; public Hull B = null!; }

/// <summary>
/// Geschosse der 3D-Fassung. Nichts wird mehr als «Treffer» ausgewürfelt: Jeder Schuss fliegt mit Streuung los und trifft,
/// was ihm im Weg steht (Mann je nach Haltung, Wanne, Turm, Mauer, Hauswand, Baum, Boden).
/// Die Streuung ist aus den Trefferwerten der Einheitendaten zurückgerechnet.
/// </summary>
public partial class World
{
    public readonly List<Shot> Shots = new(); public readonly List<Hulk> Hulks = new(); public Func<double, double, double>? Height; public double GH(double x, double y) => Height != null ? Height(x, y) : Map.ElevAt(x, y) + Map.DentAt(x, y);
    /// <summary>Ausgleich dafür, dass liegende Männer jetzt wirklich ein kleines Ziel sind</summary>
    public static double Hitting = 3.2, Pressing = 0.85, AimErr = 1.7;
    readonly Dictionary<int, List<int>> treeGrid = new(); readonly Dictionary<int, List<Barrier>> barGrid = new(); int barRev = -1;
    static readonly Dictionary<string, Hull> hulls = new()
    {
        ["de_pz1"] = new() { H1 = 1.28, H2 = 1.72, TL = 1.1, TW = 1.05, TX = 0.42 }, ["de_pz2"] = new() { H1 = 1.42, H2 = 1.99, TL = 1.3, TW = 1.35, TX = 0.4 }, ["de_pz38t"] = new() { H1 = 1.58, H2 = 2.2, TL = 1.5, TW = 1.5, TX = 0.3 }, ["de_pz4"] = new() { H1 = 1.64, H2 = 2.6, TL = 2.0, TW = 1.8, TX = 0.55 },
        ["pl_7tp"] = new() { H1 = 1.38, H2 = 2.1, TL = 1.6, TW = 1.3, TX = 0.35 }, ["pl_tks"] = new() { H1 = 1.2, H2 = 1.33, TL = 0.7, TW = 1.2, TX = 0.45 }, ["pl_tks20"] = new() { H1 = 1.2, H2 = 1.33, TL = 0.7, TW = 1.2, TX = 0.45 }, ["de_sdkfz222"] = new() { H1 = 1.25, H2 = 1.75, TL = 1.4, TW = 1.35, TX = -0.2 }, ["pl_wz34"] = new() { H1 = 1.7, H2 = 2.15, TL = 0.95, TW = 0.95, TX = -0.55 }, ["de_lkw"] = new() { H1 = 2.5, H2 = 2.5 }, ["pl_lkw"] = new() { H1 = 2.35, H2 = 2.35 },
    };
    public static Hull HullOf(UnitDef d) { if (!hulls.TryGetValue(d.Id, out var h) && d.Box != null) hulls[d.Id] = h = d.Box; if (h == null) hulls[d.Id] = h = new Hull { H1 = 1.5, H2 = 1.5 }; if (h.Len == 0) { h.Len = d.Look.Len ?? 4.5; h.Wid = d.Look.Wid ?? 2.1; } return h; }

    static readonly Dictionary<Weapon, WK> kinds = new();
    public static WK KindOf(Weapon w)
    {
        lock (kinds) { if (kinds.TryGetValue(w, out var k)) return k; string n = w.Name; k = w.Art != "" ? Enum.Parse<WK>(w.Art) : w.Indirect ? n.Contains("GrW") || n.Contains("mo") ? WK.Mortar : WK.Howitzer : n.Contains("Flammen") ? WK.Flame : n.Contains("Ladung") || n.Contains("granat") ? WK.Charge : w.Squad ? WK.Rifle : n.Contains("Lafette") || n.Contains("ckm") ? WK.HeavyMg : n.Contains("MG") || n.Contains("rkm") ? WK.Mg : n.Contains("Ur") ? WK.AtRifle : n.StartsWith("2 cm") || n.Contains("20 mm") ? WK.Auto : WK.Gun; if (w.Art == "" && k == WK.HeavyMg && n.Contains("wz. 25")) k = WK.Mg; return kinds[w] = k; }
    }
    /// <summary>Schüsse je Feuerstoss, Pause danach, Zeit zwischen zwei Schüssen</summary>
    (int n, double pause, double gap) Burst(WK k, Weapon w) => k switch { WK.Mg => (Rng_(4, 10), Rng.Range(1.7, 3.6), w.Name.Contains("MG") ? 0.068 : 0.10), WK.HeavyMg => (Rng_(9, 19), Rng.Range(1.8, 3.8), w.Name.Contains("MG") ? 0.068 : 0.10), WK.Auto => (Rng_(2, 5), Rng.Range(5, 9), 0.21), WK.Smg => (Rng_(3, 8), Rng.Range(1.6, 3.4), 0.12), WK.Rifle => (1, w.Mrad > 0 ? Rng.Range(5, 9.5) : w.Self ? Rng.Range(1.9, 5.2) : Rng.Range(3.4, 7.4), 1), _ => (1, 60 / w.Rof * Rng.Range(0.85, 1.15), 1) };
    int Rng_(int a, int b) => a + (int)(Rng.Next() * (b - a + 1));
    static double PerMin(WK k, Weapon w) => k switch { WK.Mg => 7 / (2.65 + 0.5) * 60, WK.HeavyMg => 14 / (2.8 + 1.1) * 60, WK.Auto => 3.5 / (7 + 0.5) * 60, WK.Smg => 5.5 / 3.1 * 60, WK.Rifle => w.Self ? 60 / 3.55 : 60 / 5.4, _ => w.Rof };
    static double Muzzle(WK k, Unit u, Weapon w) => k switch { WK.Smg => 390, WK.Rifle => 700, WK.Mg or WK.HeavyMg => 720, WK.AtRifle => w.Heat ? 95 : 1100, WK.Auto => 760, _ => u.Def.Drive.V0 ?? (w.Ap > 36 ? 720 : 385) };

    /// <summary>Höhe des Körpers über dem Boden und Halbmesser; danach richtet sich, was trifft</summary>
    public (double h, double r) BodyOf(Soldier s)
    {
        if (s.Riding) return (2.2, 0.45); string c = s.Cover >= 0 && !s.Moving ? Cover.Points[s.Cover].Kind : ""; if (s.State != SS.Ok) return (0.3, 0.5); bool act = Time - s.LastFired < 4 && s.DuckUntil < Time; if (s.DuckUntil > Time && !s.Prone && !s.Moving) return (c == "trench" ? 1.30 : s.Kneel ? 0.92 : 1.18, 0.27);
        if (c == "trench") return (act ? 1.68 : 1.42, 0.25); if (s.Prone) return (c is "rubble" ? 0.24 : 0.38, 0.45); if (c == "wall" || Things.Hard(c)) return (act ? s.Kneel ? 1.15 : 1.6 : 1.0, 0.27); if (c is "rubble") return (0.8, 0.27); if (s.Kneel) return (1.12, 0.29); return (1.72, 0.27);
    }

    // ------------------------------------------------------------ Schiessen

    /// <summary>Feuer eines Mannes (oder einer Bordwaffe, dann s = null)</summary>
    public void FireR(Unit u, WeaponState ws, Soldier? s, double dt)
    {
        if (u.LuftBis > Time && ws == u.Weapons[0]) return; // die Flak schiesst gerade in die Luft
        if (s is { Dig: >= 0 } or { Climbing: true }) { s.Burst = 0; return; } if (s != null && s.DuckUntil > Time && !(GunLaid(u) && s.Weapon == 0)) { s.Settle = 0; s.Burst = 0; s.Raise = Math.Max(0, s.Raise - dt * 3); return; } var w = ws.W; var k = KindOf(w); double T = Time; ref double cool = ref ws.Cooldown; if (s != null) cool = ref s.Cool; if (s == null && u.Def.Deck > 0 && DeckBusy(u, ws)) { cool = Math.Max(0, cool - dt); return; }
        // Handwaffen: erst drehen und anlegen, dann kurz ruhig zielen, erst dann fällt der Schuss
        bool hand = s != null && k is WK.Rifle or WK.Smg or WK.Mg or WK.AtRifle or WK.Flame && !(GunLaid(u) && s!.Weapon == 0); if (hand) TakeAim(u, ws, s!, k, dt);
        int left = s?.Burst ?? ws.Burst; if (left > 0 && s != null && GunLaid(u) && s.Weapon == 0 && (!Men.AtGun(u, s, Time) || Get(ws.Target >= 0 ? ws.Target : s.BurstT) is { } gt && AimPoint(u, gt) is var gp && !AimedAt(u, gp.X, gp.Y))) { s.Burst = 0; return; } if (left > 0 && s == null && Get(ws.Target >= 0 ? ws.Target : ws.BurstT) is { } bt && !Aimed(u, ws, bt.X, bt.Y)) { ws.Burst = 0; return; } if (left > 0) { double at = s?.BurstAt ?? ws.BurstAt; if (T < at) return; var tt = Get(ws.Target >= 0 ? ws.Target : s?.BurstT ?? ws.BurstT); double gap = w.Name.Contains("MG") ? 0.068 : k == WK.Auto ? 0.21 : k == WK.Smg ? 0.12 : 0.10; while (left > 0 && at <= T) { if (tt != null && !tt.Dead) Round(u, ws, s, tt, k, false, left); left--; at += gap; } if (left <= 0 && s != null) s.NextPick = true; if (left <= 0 && u.AimNext) { u.AimNext = false; u.AimMan = 0; } if (s != null) { s.Burst = left; s.BurstAt = at; } else { ws.Burst = left; ws.BurstAt = at; } return; }
        cool -= dt; if (cool > 0 || ws.Ammo <= 0 || (u.Def.Setup > 0 && u.SetupLeft > 0) || (s != null && s.Reload > T)) return;
        if (w.Indirect) { if (u.Moving) return; var p = IndirectTarget(u, w); if (p == null) return; u.AimPt = p; if (!AimedAt(u, p.X, p.Y) || s != null && GunLaid(u) && !Men.AtGun(u, s, Time)) return; if (w.Salve > 0 && u.AimEl < 0.24) return; Launch(u, ws, p, k); if (w.Salve > 0) { if (ws.Salve <= 0) ws.Salve = w.Salve; ws.Salve--; cool = ws.Salve > 0 ? Rng.Range(0.35, 0.65) : 60 / w.Rof; return; } cool = 60 / (w.Takt > 0 ? w.Takt : w.Rof) * Rng.Range(0.85, 1.15) * Short(u); return; }
        if (ws.Target < 0) return; bool forced = u.Order == OT.Attack && u.OrderTarget == ws.Target; if (u.HoldFire && !forced) return; var t = Get(ws.Target); if (t == null || t.Dead) return; { var ap = s != null && GunLaid(u) && !w.Squad ? AimPoint(u, t) : new Pt(t.X, t.Y); if (!Aimed(u, ws, ap.X, ap.Y)) return; } if (s != null && GunLaid(u) && s.Weapon == 0 && !Men.AtGun(u, s, Time)) return; if (s != null && (s.Moving && k is not WK.Smg || !(s.NahBis > Time && s.NahU == t.Id) && Hyp(t.X - s.X, t.Y - s.Y) > w.Range * 1.08)) return; if (hand && s!.Settle < Calm(s, k)) return;
        if (s == null && u.Armored && k is WK.Gun or WK.Auto && u.Moving && (u.Side != Player || u.Order == OT.Attack || S(u.Side).Ai)) { if (T >= u.NextHalt) { u.HaltUntil = T + 3.5; u.NextHalt = T + 11; } if (T < u.HaltUntil && u.V > 0.4) return; }
        if (k == WK.Charge && s != null) { cool = 60 / w.Rof * Rng.Range(0.8, 1.2); if (Hyp(t.X - s.X, t.Y - s.Y) > (t.Armored ? WurfLadung : 30)) { cool = 1; if (t.Armored && s.Hunt == 0) s.Hunt = t.Id; return; } ThrowBig(u, s, t); return; }
        if (k is WK.Flame or WK.Charge) { if (k == WK.Flame) AddFx(new Fx { Kind = "flame", X0 = s?.X ?? u.X + Math.Cos(u.Heading) * w.Mx, Y0 = s?.Y ?? u.Y + Math.Sin(u.Heading) * w.Mx, X1 = t.X, Y1 = t.Y, T0 = T, Dur = 1.6, R = s == null ? 1.6 : 1, Side = u.Side, UnitId = u.Id, Nr = s?.Id ?? 0 }); if (Realistic) { double fd = Hyp(t.X - (s?.X ?? u.X), t.Y - (s?.Y ?? u.Y)), fx = s?.X ?? u.X, fy = s?.Y ?? u.Y; Spaeter.Add((T + 0.15 + fd / (24 + fd * 0.25), () => { if (!t.Dead) ShootDirect(u, ws, t, fx, fy, 1, false); })); } else ShootDirect(u, ws, t, s?.X ?? u.X, s?.Y ?? u.Y, 1, false); if (s != null) { s.LastFired = T; s.Face = Math.Atan2(t.Y - s.Y, t.X - s.X); } cool = 60 / w.Rof * Rng.Range(0.8, 1.2); return; }
        var (n, pause, _) = Burst(k, w); if (s != null) { s.Burst = n; s.BurstAt = T; s.BurstT = t.Id; if (!hand) s.BurstM = Rng.Next(); if (k is WK.Rifle or WK.AtRifle) { if (!w.Self) s.BoltAt = T; s.Settle = w.Self ? s.Settle * 0.5 : 0; } int mag = w.Mag > 0 ? w.Mag : k == WK.Rifle ? 5 : k == WK.Smg ? 32 : k == WK.Mg ? 50 : 1000; s.Mag = (s.Mag ?? mag) - n; if (s.Mag <= 0) { s.Mag = mag; s.Reload = T + (k is WK.Rifle or WK.Smg ? 3 : 5); } } else { ws.Burst = n; ws.BurstAt = T; ws.BurstT = t.Id; ws.BurstM = Rng.Next(); } cool = pause * (s != null ? Short(u) : 1 + 0.35 * u.DeckLost); if (GunLaid(u) && Rng.Next() < 0.6) u.AimNext = true;
        if (n > 1) Ev(new Fx { Kind = "burst", X0 = s?.X ?? u.X, Y0 = s?.Y ?? u.Y, T0 = T, Dur = n, R = k == WK.Smg ? 4 : w.Name.Contains("MG") ? 1 : k == WK.Auto ? 3 : 2, Side = u.Side, UnitId = u.Id }); u.LastFired = T; FireR(u, ws, s, 0);
    }

    /// <summary>so lange muss die Waffe ruhig im Ziel liegen; nervöse und beschossene Männer brauchen länger</summary>
    static double Calm(Soldier s, WK k) => k switch { WK.Smg => 0.10, WK.Mg => 0.25, WK.Flame => 0.35, WK.AtRifle => 0.8, _ => 0.22 + 0.36 * (1 - Math.Clamp(s.Nerve, 0, 1)) };
    /// <summary>Waffe in Anschlag bringen und auf den gewählten Mann schwenken</summary>
    void TakeAim(Unit u, WeaponState ws, Soldier s, WK k, double dt)
    {
        var t = Get(ws.Target); bool forced = t != null && u.Order == OT.Attack && u.OrderTarget == ws.Target; if (t == null || t.Dead || u.HoldFire && !forced || s.Moving && k is not WK.Smg || !(s.NahBis > Time && s.NahU == t.Id) && Hyp(t.X - s.X, t.Y - s.Y) > ws.W.Range * 1.08) { if (Time - s.AimSeen > 1.5 || s.Moving) { s.Raise = Math.Max(0, s.Raise - dt / 0.5); s.Settle = 0; } return; }
        if (s.NextPick && s.Burst <= 0) { s.NextPick = false; s.BurstM = Rng.Next(); } double tx = t.X, ty = t.Y; if (!t.Armored && t.Men.Count > 0) { int cnt = 0; foreach (var m in t.Men) if (Men.Able(m)) cnt++; if (cnt > 0) { int pick = (int)(s.BurstM * cnt) % cnt; foreach (var m in t.Men) if (Men.Able(m) && pick-- == 0) { tx = m.X; ty = m.Y; break; } if (s.NahBis > Time && s.NahU == t.Id) foreach (var m in t.Men) if (m.Id == s.NahM && Men.Able(m)) { tx = m.X; ty = m.Y; } } }
        if (s.Raise <= 0) s.AimA = s.Face; s.AimSeen = Time; double want = Math.Atan2(ty - s.Y, tx - s.X), off = AngleDiff(want, s.AimA), rate = (k is WK.Mg or WK.AtRifle or WK.Flame ? 1.7 : 3.0) * (s.Prone ? 0.6 : 1) * dt; s.AimA += Math.Clamp(off, -rate, rate); s.Raise = Math.Min(1, s.Raise + dt / (s.Prone ? 0.35 : 0.5));
        if (Math.Abs(off) < 0.05 && s.Raise >= 1) s.Settle += dt; else if (Math.Abs(off) > 0.10) s.Settle = 0;
    }
    /// <summary>mit zu wenigen Händen am Geschütz dauert das Laden länger</summary>
    static double Short(Unit u) { if (!GunLaid(u)) return 1; int n = 0; foreach (var m in u.Men) if (Men.Able(m) && m.Rescue == 0) n++; return 1 + 0.35 * Math.Max(0, Math.Min(4, u.Def.Strength - 1) - n); }
    /// <summary>Liegt der Punkt wirklich vor dem Rohr? Das Rohr zeigt auf die Mitte der Gruppe; Männer seitlich oder hinter dem Fahrzeug sind damit nicht zu treffen</summary>
    static bool InSight(Unit u, WeaponState ws, double x, double y) => !u.Armored || Math.Abs(AngleDiff(Math.Atan2(y - u.Y, x - u.X), ws.W.Own ? ws.Aim : u.Aim)) < 0.16 + 1.5 / Math.Max(4, Hyp(x - u.X, y - u.Y));
    bool Aimed(Unit u, WeaponState ws, double x, double y) => ws.W.Own && u.Armored ? Math.Abs(AngleDiff(Math.Atan2(y - u.Y, x - u.X), ws.Aim)) < 0.07 : AimedAt(u, x, y);
    /// <summary>ein einzelner Schuss mit Streuung</summary>
    void Round(Unit u, WeaponState ws, Soldier? s, Unit t, WK k, bool first, int left)
    {
        var w = ws.W; double ox = s?.X ?? u.X, oy = s?.Y ?? u.Y, tx, ty, tz, aHalf; int srcHouse = s?.In ?? -1; Soldier? man = null; double d;
        if (s == null && (t.Armored || t.Men.Count == 0) && !InSight(u, ws, t.X, t.Y)) return; if (t.Armored || t.Men.Count == 0) { tx = t.X; ty = t.Y; tz = GH(tx, ty) + (k is WK.Mg or WK.HeavyMg or WK.Rifle or WK.Smg ? 1.2 : 0.95); aHalf = 1.15; }
        else { int cnt = 0; foreach (var m in t.Men) if (Men.Able(m)) cnt++; if (cnt == 0) return; int pick = (int)((s?.BurstM ?? ws.BurstM) * cnt) % cnt; foreach (var m in t.Men) if (Men.Able(m) && pick-- == 0) { man = m; break; } if (s != null && s.Weapon == 0 && GunLaid(u)) foreach (var m in t.Men) if (m.Id == u.AimMan && Men.Able(m)) { man = m; break; } if (s != null && s.NahBis > Time && s.NahU == t.Id && !(s.Weapon == 0 && GunLaid(u) && w == u.Def.Weapons[0])) foreach (var m in t.Men) if (m.Id == s.NahM && Men.Able(m)) { man = m; break; } if (s == null && !InSight(u, ws, man!.X, man.Y)) { man = null; double best = 1e9; foreach (var m in t.Men) if (Men.Able(m) && InSight(u, ws, m.X, m.Y)) { double q = Hyp(m.X - ox, m.Y - oy); if (q < best) { best = q; man = m; } } if (man == null) return; } tx = man!.X; ty = man.Y; var (bh, _) = BodyOf(man); double sk = Sunk(man); tz = GH(tx, ty) + (k == WK.Gun ? sk + 0.12 : sk > 0.2 ? (Math.Min(bh, sk) + bh) / 2 : bh * 0.58); aHalf = k is WK.Gun or WK.Auto ? 1.2 : 0.42; if (man.Moving) { double lead = Hyp(tx - ox, ty - oy) / Muzzle(k, u, w); tx += (man.X - man.PX) * 20 * lead; ty += (man.Y - man.PY) * 20 * lead; } }
        double dx = tx - ox, dy = ty - oy; d = Math.Max(1, Hyp(dx, dy)); double dir = Math.Atan2(dy, dx), v = Muzzle(k, u, w), oz, mf = 0; if (s != null && Time - s.AimSeen < 1 && !(GunLaid(u) && s.Weapon == 0) && Math.Abs(AngleDiff(dir, s.AimA)) > 0.14) { s.NextPick = true; s.Burst = 0; return; } if (s != null && !(Men.IsCrew(u) && u.Def.Mobility == "towed")) { var (bh, _) = BodyOf(s); string c = s.Cover >= 0 ? Cover.Points[s.Cover].Kind : ""; oz = GH(ox, oy) + (srcHouse >= 0 ? 1.45 : k == WK.HeavyMg ? 0.6 : s.Stance >= 0 && !s.Moving ? Barrel[s.Prone ? 0 : s.Kneel ? 1 : 2] + s.Lift : c == "trench" ? 1.52 : s.Prone ? 0.32 : s.Kneel ? 1.0 : 1.41); mf = 0.7; s.LastFired = Time; s.Face = dir; } else if (s != null) { ox = u.X; oy = u.Y; oz = GH(ox, oy) + (u.Def.GunH > 0 ? u.Def.GunH + u.Def.GunM * u.AimEl : 0.75); mf = u.Def.GunM > 0 ? Math.Min(u.Def.GunM, d * 0.5) : 1.2; s.LastFired = Time; } else { var hb = HullOf(u.Def); oz = GH(ox, oy) + (hb.TL > 0 ? (hb.H1 + hb.H2) / 2 : 1.2); mf = hb.Len * 0.4; }
        ox += Math.Cos(dir) * mf; oy += Math.Sin(dir) * mf; int slot = Array.IndexOf(u.Weapons, ws); ws.Fired++;
        if (s == null && w.Mx != 0)
        {
            // Bordwaffe: der Schuss beginnt an ihrer eigenen Mündung und geht von dort zum Ziel
            double hc = Math.Cos(u.Heading), hs = Math.Sin(u.Heading), aa = w.Own ? ws.Aim - (w.Sitz == "heck" ? 2.36 : 0) : u.Aim, ac = Math.Cos(aa), as_ = Math.Sin(aa), cx = w.Cx, cy = w.Cy; if (w.Sitz == "turmdach") { var t0 = u.Def.Weapons[0]; double q = AngleDiff(u.Aim, u.Heading), qx = cx - t0.Cx, qy = cy - t0.Cy; cx = t0.Cx + qx * Math.Cos(q) - qy * Math.Sin(q); cy = t0.Cy + qx * Math.Sin(q) + qy * Math.Cos(q); } ox = u.X + hc * cx - hs * cy + ac * w.Mx - as_ * w.My; oy = u.Y + hs * cx + hc * cy + as_ * w.Mx + ac * w.My; oz = GH(u.X, u.Y) + w.Mz; dir = Math.Atan2(ty - oy, tx - ox); d = Math.Max(1.5, Hyp(tx - ox, ty - oy)) + mf;
        }
        // Trefferaussicht aus den Einheitendaten, auf die wirkliche Schusszahl umgerechnet, dann in Streuung übersetzt
        double acc = w.Acc * (1 - 0.55 * Math.Min(1, d / w.Range)); bool mv = s?.Moving ?? u.Moving; if (k is WK.Gun or WK.Auto) { if (left == 1 || k == WK.Gun) { ws.Streak = ws.LastT == t.Id && !mv ? Math.Min(3, ws.Streak + 1) : 0; ws.LastT = t.Id; } acc *= 1 + 0.18 * ws.Streak; } if (u.Armored && u.CmdrLost) acc *= 0.85; if (mv) acc *= u.Armored ? 0.5 : 0.35; acc *= 1 - Math.Min(90, u.Supp) / 160; if (t.Def.Stealth < 0.5) acc *= 0.9;
        double events = w.Squad ? w.Rof / Math.Max(1, u.Carriers.Length > 0 && s is { Weapon: >= 0 } ? u.Carriers[s.Weapon] : 1) : w.Rof, ratio = Math.Min(1, events / PerMin(k, w)), p = man != null && k is not (WK.Gun or WK.Auto) ? acc * w.He * Rules.Lethality * ratio * Hitting : k is WK.Gun or WK.Auto ? acc : acc * 1.0; p = Clamp(p, 0.002, 0.93); double sig = Clamp(aHalf / Math.Sqrt(-2 * Math.Log(1 - p)), 0.05, k is WK.Rifle or WK.Smg or WK.Mg or WK.HeavyMg ? 0.006 * d + 3.2 : 0.02 * d + 1.5);
        if (k is WK.Rifle or WK.Smg or WK.Mg or WK.HeavyMg or WK.AtRifle)
        {
            // Streuung in Tausendsteln: Waffe und Auflage, dann Aufregung, Bewegung, Sicht auf das Ziel
            double mr = (w.Mrad > 0 ? w.Mrad : k switch { WK.HeavyMg => 2.5, WK.Smg => 9.0, WK.AtRifle => 2.2, WK.Mg => s == null ? 3.4 : 4.4, _ => 4.0 }) * AimErr * (1 + Math.Min(95, u.Supp) / 50); if (s != null && k is WK.Rifle or WK.Smg or WK.Mg && !s.Prone && !s.Kneel && s.Cover < 0) mr *= 1.35; if (mv) mr *= 2.6;
            if (man != null) { if (man.Moving) mr *= 1.3; double veg = Map.VegAt(tx, ty), low = man.Prone ? 1 : man.Kneel ? 0.5 : 0.12; mr *= 1 + 1.3 * low * Math.Min(1.2, veg / 0.45); if (man.Cover >= 0 && !man.Moving && Cover.Points[man.Cover].Kind is "bush" or "shock" or "hedge") mr *= 1.5; } sig = Math.Sqrt(mr * d / 1000 * (mr * d / 1000) + 0.012);
        }
        double e1 = Rng.Gauss() * sig; if (GunLaid(u) && k is WK.Gun or WK.Auto) e1 = Clamp(e1, -0.03 * d, 0.03 * d); double e2 = Rng.Gauss() * sig * (k == WK.Gun ? 0.6 : 0.55), len = d - mf; double hx = tx - Math.Sin(dir) * e1, hy = ty + Math.Cos(dir) * e1, hz = tz + e2; double ex = hx - ox, ey = hy - oy, L = Math.Max(1, Hyp(ex, ey)), tf = L / v, g = k is WK.Gun or WK.Auto ? 9.81 : 0;
        bool mg = k is WK.Mg or WK.HeavyMg; ws.Ammo -= 1; u.LastFired = Time; Shots.Add(new Shot { X = ox, Y = oy, Z = oz, PX = ox, PY = oy, PZ = oz, VX = ex / L * v, VY = ey / L * v, VZ = (hz - oz + 0.5 * g * tf * tf) / tf, G = g, W = w, Kind = k, Side = u.Side, From = u.Id, House = srcHouse, Max = Math.Max(d * 1.25 + 40, w.Range * 1.15), Life = 4, By = u, Slot = slot, Nr = ws.Fired, Tracer = mg ? left % 2 == 0 : k is WK.Gun or WK.Auto || k == WK.AtRifle, SuppK = w.Supp * ratio * Pressing * (w.Squad ? 1.0 / Math.Max(1, s != null && u.Carriers.Length > 0 ? 1 : 1) : 1), DmgK = k is WK.Gun or WK.AtRifle or WK.Auto ? 1 : Math.Max(ratio, 0.05) });
        Ev(new Fx { Kind = "round", X0 = ox, Y0 = oy, Z0 = oz, X1 = ox + Math.Cos(dir), Y1 = oy + Math.Sin(dir), T0 = Time, Dur = 0.1, R = (int)k, Side = u.Side, UnitId = u.Id, Hit = s == null, Slot = slot, Nr = ws.Fired });
        if (k == WK.Gun) { Recoil(u, u.Armored ? 0.9 : 0.3, w); if (u.Def.Mobility == "towed") Smokes.Add(new Smoke { X = u.X + Math.Cos(dir) * 4, Y = u.Y + Math.Sin(dir) * 4, R = 3.5, T0 = Time, Dur = 4, Dens = 0.08, Kind = "dust" }); }
    }
    /// <summary>Rückstoss: Impuls des Schusses gegen die Masse des Fahrzeugs</summary>
    static void Recoil(Unit u, double k, Weapon w) { double rel = AngleDiff(u.Aim, u.Heading), mass = Math.Max(1, u.Def.Drive.Sway > 0 ? 1 / u.Def.Drive.Sway : 1), j = k * (w.He >= 1 ? 1.5 : 0.8) / mass; u.PitchV += 0.42 * j * Math.Cos(rel); u.RollV -= 0.36 * j * Math.Sin(rel); }

    void Launch(Unit u, WeaponState ws, Pt p, WK k)
    {
        var w = ws.W; double d = Hyp(p.X - u.X, p.Y - u.Y), disp = (w.Salve > 0 ? 12 + 0.035 * d : 8 + 0.02 * d) * SpotK(u.Side, p), a0 = Math.Atan2(p.Y - u.Y, p.X - u.X), lang = Rng.Gauss() * disp * (w.Salve > 0 ? 1.05 : 1.5), quer = Rng.Gauss() * disp * 0.6, ix = p.X + Math.Cos(a0) * lang - Math.Sin(a0) * quer, iy = p.Y + Math.Sin(a0) * lang + Math.Cos(a0) * quer, a = d > 60 ? Math.Atan2(iy - u.Y, ix - u.X) : a0, m = k == WK.Mortar ? 0.4 : 1.6, seit = w.Salve > 0 ? (ws.Salve / 2 % 8 - 3.5) * 0.27 : 0, ox = u.X + Math.Cos(a) * m - Math.Sin(a) * seit, oy = u.Y + Math.Sin(a) * m + Math.Cos(a) * seit, oz = GH(ox, oy) + (k == WK.Mortar ? 1.1 : w.Salve > 0 ? 2.9 : 1.5), T = k == WK.Mortar ? Clamp(3.5 + d / 220, 4, 8) : w.Salve > 0 ? Clamp(3.2 + d / 230, 4, 13) : Clamp(1.8 + d / 330, 2.2, 7), g = 9.81; if (k != WK.Mortar) T = UeberKamm(ox, oy, oz, ix, iy, T); if (w.Takt <= 0) ws.Ammo -= 1; u.LastFired = Time;
        Shots.Add(new Shot { X = ox, Y = oy, Z = oz, PX = ox, PY = oy, PZ = oz, VX = (ix - ox) / T, VY = (iy - oy) / T, VZ = (GH(ix, iy) - oz + 0.5 * g * T * T) / T, G = g, W = w, Kind = k, Side = u.Side, From = u.Id, By = u, Max = 1e9, Life = T + 3, DmgK = 1 }); Ev(new Fx { Kind = "round", X0 = ox, Y0 = oy, Z0 = oz, X1 = ox + Math.Cos(a), Y1 = oy + Math.Sin(a), T0 = Time, Dur = 0.1, R = (int)k, Side = u.Side, UnitId = u.Id, Hit = true }); foreach (var s in u.Men) if (s.Weapon >= 0) s.LastFired = Time;
        if (w.Salve > 0) Smokes.Add(new Smoke { X = u.X - Math.Cos(u.Aim) * 5, Y = u.Y - Math.Sin(u.Aim) * 5, R = 4, T0 = Time, Dur = 6, Dens = 0.10, Kind = "dust" }); else if (k == WK.Howitzer) { Recoil(u, 0.5, w); Smokes.Add(new Smoke { X = u.X + Math.Cos(u.Aim) * 6, Y = u.Y + Math.Sin(u.Aim) * 6, R = 5, T0 = Time, Dur = 5, Dens = 0.12, Kind = "dust" }); } if (ws.Ammo == 0 && u.Side == Player) Log($"{u.Def.Short}: keine Munition mehr.", u.Side);
    }

    // ------------------------------------------------------------ Flug und Treffer

    void Ev(Fx f) => Events?.Add(f);
    static int Key(double x, double y, double c) => (int)Math.Floor(x / c) * 4096 + (int)Math.Floor(y / c);
    void Grids()
    {
        if (treeGrid.Count == 0) for (int i = 0; i < Map.Trees.Count; i++) { int k = Key(Map.Trees[i].X, Map.Trees[i].Y, 10); if (!treeGrid.TryGetValue(k, out var l)) treeGrid[k] = l = new(); l.Add(i); }
        if (barRev != Map.BarrierRev) { barRev = Map.BarrierRev; barGrid.Clear(); foreach (var b in Map.Barriers) { double L = Hyp(b.X1 - b.X0, b.Y1 - b.Y0); int last = int.MinValue; for (double d = 0; d <= L; d += 5) { int k = Key(b.X0 + (b.X1 - b.X0) * d / L, b.Y0 + (b.Y1 - b.Y0) * d / L, 20); if (k == last) continue; last = k; if (!barGrid.TryGetValue(k, out var l)) barGrid[k] = l = new(); if (!l.Contains(b)) l.Add(b); } } }
    }
    void UpdateShots(double dt)
    {
        if (Shots.Count == 0) return; Grids(); for (int i = 0; i < Shots.Count; i++) { var s = Shots[i]; s.PX = s.X; s.PY = s.Y; s.PZ = s.Z; s.Age += dt; double nz = s.Z + s.VZ * dt - 0.5 * s.G * dt * dt; double nx = s.X + s.VX * dt, ny = s.Y + s.VY * dt; if ((s.Life -= dt) < 0) { s.Dead = true; if (s.Luft && s.Wolke > 0) Ev(new Fx { Kind = "flakwolke", X0 = s.X, Y0 = s.Y, Z0 = s.Z, T0 = Time, Dur = 0.1, R = s.Wolke, Side = s.Side }); continue; } if (s.Luft) { bool neu = s.Age <= dt * 1.5; s.X = nx; s.Y = ny; s.Z = nz; Ev(new Fx { Kind = "seg", X0 = s.PX, Y0 = s.PY, Z0 = s.PZ, X1 = nx, Y1 = ny, Z1 = nz, T0 = Time, Dur = dt, R = (int)s.Kind, Hit = true, Side = s.Side, UnitId = neu ? s.From : 0, Slot = 0, Nr = s.Nr }); continue; } if (s.Kind is WK.Howitzer or WK.Mortar && !s.Whistled && s.VZ < 0 && nz - GH(nx, ny) < -s.VZ * 1.1) { s.Whistled = true; Ev(new Fx { Kind = "whistle", X0 = nx + s.VX, Y0 = ny + s.VY, T0 = Time, Dur = 0.1, Side = s.Side }); } bool first = s.Age <= dt * 1.5; if (s.Bombe > 0 && nz > 90) { s.X = nx; s.Y = ny; s.Z = nz; s.VZ -= s.G * dt; continue; } By = s.By; Trace(s, nx, ny, nz); By = null; if (s.Kind is not (WK.Howitzer or WK.Mortar)) Ev(new Fx { Kind = "seg", X0 = s.PX, Y0 = s.PY, Z0 = s.PZ, X1 = s.X, Y1 = s.Y, Z1 = s.Z, T0 = Time, Dur = dt, R = (int)s.Kind, Hit = s.Tracer, Side = s.Side, UnitId = first ? s.From : 0, Slot = s.Slot, Nr = s.Nr, DefId = s.Dead ? "x" : null }); s.VZ -= s.G * dt; if ((nx < 0 || ny < 0 || nx > Map.Width || ny > Map.Height) && (s.Bombe == 0 || nz < -60) || s.Dist > s.Max) s.Dead = true; } Shots.RemoveAll(s => s.Dead);
    }
    /// <summary>Weg eines Schritts prüfen und das nächste Hindernis treffen</summary>
    void Trace(Shot s, double nx, double ny, double nz)
    {
        double x0 = s.X, y0 = s.Y, z0 = s.Z, dx = nx - x0, dy = ny - y0, dz = nz - z0, L = Math.Sqrt(dx * dx + dy * dy + dz * dz), L2 = Hyp(dx, dy); if (L < 1e-6) return; double best = 2; Action? act = null; bool bullet = s.Kind is WK.Rifle or WK.Smg or WK.Mg or WK.HeavyMg or WK.AtRifle, arc = s.Kind is WK.Howitzer or WK.Mortar; void Take(double t, Action a) { if (t < best && t >= 0) { best = t; act = a; } } (double x, double y, double z) At(double t) => (x0 + dx * t, y0 + dy * t, z0 + dz * t);
        bool high = arc && Math.Min(z0, nz) - GH(nx, ny) > 24; if (!high)
        {
            // Boden
            int n = Math.Max(1, (int)(L2 / 3)); double grace = bullet ? 0.35 : 0.1; for (int i = 1; i <= n; i++) { double t = (double)i / n; var (x, y, z) = At(t); if (s.Dist + L2 * t < 7 && !arc) continue; double gh = GH(x, y); if (z < gh - (s.Dist + L2 * t < 25 ? grace : 0.02)) { double t1 = t; Take(Math.Max(0, t1 - 0.5 / n), () => { var (hx, hy, hz) = At(t1); Impact(s, hx, hy, GH(hx, hy), Map.TerrainAt(hx, hy) == GameMap.RIVER ? "water" : "dirt", 0, 0, 1); s.Dead = true; }); break; } }
            // Fahrzeuge: Wanne und Turm als gedrehte Kästen
            foreach (var ab in Abzug) if (ab.Side != s.Side && ab.Tow is { Dead: false } aw && Math.Abs(aw.X - (x0 + nx) / 2) < L2 / 2 + 8 && Math.Abs(aw.Y - (y0 + ny) / 2) < L2 / 2 + 8) { double gz = GH(aw.X, aw.Y); if (Box(x0, y0, z0, dx, dy, dz, aw.X + Math.Cos(aw.H) * aw.Mid, aw.Y + Math.Sin(aw.H) * aw.Mid, aw.H, aw.Half, aw.Wide, gz, gz + 1.8, out double t, out _)) Take(t, () => { var (hx, hy, hz) = At(t); Impact(s, hx, hy, hz, aw.Truck ? "metal" : "flesh", -dx / L, -dy / L, 0.3); HurtTow(ab, bullet ? 2.2 : 45); s.Dead = true; }); }
            foreach (var u in Units)
            {
                if (u.Dead || u.Id == s.From) continue;
                // der Wagen steht oft weit weg vom Geschütz und wird deshalb an seinem eigenen Ort geprüft
                if (u.Tow is { Dead: false } tw && u.Side != s.Side && Math.Abs(tw.X - (x0 + nx) / 2) < L2 / 2 + 8 && Math.Abs(tw.Y - (y0 + ny) / 2) < L2 / 2 + 8) { double gz = GH(tw.X, tw.Y); if (Box(x0, y0, z0, dx, dy, dz, tw.X + Math.Cos(tw.H) * tw.Mid, tw.Y + Math.Sin(tw.H) * tw.Mid, tw.H, tw.Half, tw.Wide, gz, gz + 1.8, out double t, out _)) { var uu = u; Take(t, () => { var (hx, hy, hz) = At(t); Impact(s, hx, hy, hz, tw.Truck ? "metal" : "flesh", -dx / L, -dy / L, 0.3); HurtTow(uu, bullet ? 2.2 : 45); s.Dead = true; }); } }
                double r = L2 / 2 + 6; if (Math.Abs(u.X - (x0 + nx) / 2) > r || Math.Abs(u.Y - (y0 + ny) / 2) > r) { continue; }
                if (u.Side == s.Side && !arc) continue;
                if (u.Armored) { var hb = HullOf(u.Def); double gz = GH(u.X, u.Y); if (Box(x0, y0, z0, dx, dy, dz, u.X, u.Y, u.Heading, hb.Len / 2, hb.Wid / 2, gz + 0.15, gz + hb.H1, out double t, out int f)) { var uu = u; int ff = f; Take(t, () => HitVehicle(s, uu, At(t), ff, false)); } if (hb.TL > 0) { double c = Math.Cos(u.Heading), q = Math.Sin(u.Heading); if (Box(x0, y0, z0, dx, dy, dz, u.X + c * hb.TX, u.Y + q * hb.TX, u.Def.Drive.Turret > 0 ? u.Aim : u.Heading, hb.TL / 2, hb.TW / 2, gz + hb.H1, gz + hb.H2, out double t2, out int f2)) { var uu = u; int ff = f2; Take(t2, () => HitVehicle(s, uu, At(t2), ff, true)); } } }
                // Geschützschild und Rohr
                if (u.Def.Mobility == "towed" && u.Side != s.Side && !arc) { double gz = GH(u.X, u.Y); if (Box(x0, y0, z0, dx, dy, dz, u.X + Math.Cos(u.Heading) * 0.35, u.Y + Math.Sin(u.Heading) * 0.35, u.Heading, 0.12, 0.8, gz + 0.3, gz + (u.Def.Category == "at" ? 1.1 : 1.6), out double t, out _)) { Take(t, () => { var (hx, hy, hz) = At(t); Impact(s, hx, hy, hz, "metal", -dx / L, -dy / L, 0.2); s.Dead = true; if (!bullet && s.W.Aoe >= 4) Men.Blast(this, hx, hy, s.W, s.Side); }); } }
            }
            foreach (var h in Hulks) if (Box(x0, y0, z0, dx, dy, dz, h.X, h.Y, h.A, h.B.Len / 2, h.B.Wid / 2, GH(h.X, h.Y), GH(h.X, h.Y) + h.B.H1, out double t, out _)) Take(t, () => { var (hx, hy, hz) = At(t); Impact(s, hx, hy, hz, "metal", -dx / L, -dy / L, 0.3); s.Dead = true; });
            // Häuser
            foreach (int k in Collide.HousesNear(Map, (x0 + nx) / 2, (y0 + ny) / 2, L2 / 2 + 1))
            {
                if (k == s.House) continue; var h = Map.Houses[k]; double gz = GH(h.X, h.Y), hh = h.Kind == "church" ? 6.5 : h.Style == "beton" ? 3.4 : h.Kind == "barn" ? 3.6 : 3.1; if (arc) hh += h.H * 0.35; if (!Box(x0, y0, z0, dx, dy, dz, h.X, h.Y, h.A, h.W / 2, h.H / 2, gz - 1, gz + hh, out double t, out _)) continue; int kk = k;
                Take(t, () => { var (hx, hy, hz) = At(t); { var (qx, qy) = h.Local(hx, hy); if (!arc && h.SegAt(qx, qy) is { } ws) { if (ws.Open) { s.X = hx; s.Y = hy; s.Z = hz; s.House = kk; bool through = SeeThrough(h, hx - dx / L2 * 40, hy - dy / L2 * 40, hx + dx / L2 * 60, hy + dy / L2 * 60); if (!through && Rng.Next() < 0.8) s.Max = Math.Min(s.Max, s.Dist + L2 * t + Math.Min(h.W, h.H)); return; } } } if (bullet) { if (!arc && Rng.Next() < (s.Kind == WK.AtRifle ? 1 : s.Kind is WK.HeavyMg or WK.Mg ? 0.30 : 0.16)) { var (px, py) = h.Local(hx, hy); h.Pierce(px, py, hz - gz, s.Kind == WK.AtRifle ? 0.10 : 0.035 + 0.03 * Rng.Next(), s.Kind == WK.AtRifle || !h.Hard); h.Marks++; } double pass = h.Style is "wood" or "thatch" || h.Kind == "barn" ? 0.42 : 0.22; Impact(s, hx, hy, hz, h.Style == "wood" || h.Kind == "barn" ? "wood" : "stone", -dx / L, -dy / L, 0); if (Rng.Next() < pass) { s.House = kk; s.X = hx; s.Y = hy; s.Z = hz; s.DmgK *= 0.8; } else s.Dead = true; if (HouseUnits(kk, s)) { } } else { hitZ = hz - gz; Impact(s, hx, hy, hz, "stone", -dx / L, -dy / L, 0); if (s.W.Aoe < 10) DamageHouses(hx + dx / L * 0.4, hy + dy / L * 0.4, Math.Max(5, s.W.Aoe)); hitZ = -1; s.Dead = true; } });
            }
            // Bäume, Mauern, Hecken
            if (!arc) for (int gx = (int)Math.Floor(Math.Min(x0, nx) / 10); gx <= (int)Math.Floor(Math.Max(x0, nx) / 10); gx++) for (int gy = (int)Math.Floor(Math.Min(y0, ny) / 10); gy <= (int)Math.Floor(Math.Max(y0, ny) / 10); gy++) if (treeGrid.TryGetValue(gx * 4096 + gy, out var tl)) foreach (int ti in tl) { if (Map.Felled.Contains(ti)) continue; var tr = Map.Trees[ti]; double t = ((tr.X - x0) * dx + (tr.Y - y0) * dy) / (L2 * L2); if (t < 0 || t > 1 || s.Dist + t * L2 < 2.5) continue; if (Hyp(x0 + dx * t - tr.X, y0 + dy * t - tr.Y) > (tr.R > 3 ? 0.24 : 0.12)) continue; Take(t, () => { var (hx, hy, hz) = At(t); Impact(s, hx, hy, hz, "wood", -dx / L, -dy / L, 0); s.Dead = true; }); }
            if (!arc) { int k0 = int.MinValue; for (double d = 0; ; d += 10) { double q = Math.Min(d, L2); int k = Key(x0 + dx * q / L2, y0 + dy * q / L2, 20); if (k != k0) { k0 = k; if (barGrid.TryGetValue(k, out var bl)) foreach (var b in bl) { double rx = b.X1 - b.X0, ry = b.Y1 - b.Y0, den = dx * ry - dy * rx; if (Math.Abs(den) < 1e-9) continue; double t = ((b.X0 - x0) * ry - (b.Y0 - y0) * rx) / den, v = ((b.X0 - x0) * dy - (b.Y0 - y0) * dx) / den; if (t < 0 || t > 1 || v < 0 || v > 1 || s.Dist + t * L2 < 3) continue; double zt = z0 + dz * t - GH(x0 + dx * t, y0 + dy * t); bool wall = b.Kind is "wall" or "ruin"; if (zt > (b.Kind == "ruin" ? b.Top : wall ? 1.18 : b.Kind == "hedge" ? 1.5 : 1.1) || !wall && Rng.Next() > (b.Kind == "hedge" ? 0.2 : 0.06)) continue; var bb = b; Take(t, () => { var (hx, hy, hz) = At(t); Impact(s, hx, hy, hz, wall ? "stone" : "wood", -dx / L, -dy / L, 0); s.Dead = true; if (bb.Kind == "ruin") { if (!bullet) BatterWall(bb, s.W.Aoe); } else if (s.W.Aoe >= 10 && !bullet) { blastX = hx - dx; blastY = hy - dy; BreakBarrier(bb, hx, hy, 0.95); } }); } } if (d >= L2) break; } }
            // Schober, Holz, Steine halten Kugeln auf; Büsche und Garben kaum
            if (!arc) foreach (var p in Map.PropsNear((x0 + nx) / 2, (y0 + ny) / 2, L2 / 2 + 1))
            {
                double t = ((p.X - x0) * dx + (p.Y - y0) * dy) / (L2 * L2); if (t < 0 || t > 1 || s.Dist + t * L2 < 3.5) continue; double off = Hyp(x0 + dx * t - p.X, y0 + dy * t - p.Y); if (off > p.R * 0.9 || z0 + dz * t > GH(p.X, p.Y) + p.H * (1 - 0.35 * off / p.R)) continue; bool soft = Things.Of(p.Kind).Soft || p.Kind == "igel" && Rng.Next() < 0.7; if (soft && Rng.Next() > 0.05) continue; var pp = p; double t2 = Math.Max(0, t - p.R / L2 * 0.8); Take(t2, () => { var (hx, hy, hz) = At(t2); Impact(s, hx, hy, hz, p.Kind == "igel" ? "metal" : p.Kind is "mound" or "dung" or "sack" ? "dirt" : Things.Of(p.Kind).Stone ? "stone" : "wood", -dx / L, -dy / L, 0); s.Dead = true; if (!bullet) HitProps(hx, hy, 1.5, 60); });
            }
            // Männer
            double SQ(double a) => a * a; foreach (var u in Units)
            {
                if (u.Dead || u.Side == s.Side || u.Men.Count == 0 || Math.Abs(u.X - (x0 + nx) / 2) > L2 / 2 + 95 || Math.Abs(u.Y - (y0 + ny) / 2) > L2 / 2 + 95) continue; bool near = false;
                foreach (var m in u.Men)
                {
                    if (m.State == SS.Dead || m.State == SS.Gone) continue; double t = Clamp(((m.X - x0) * dx + (m.Y - y0) * dy) / (L2 * L2), 0, 1), d2 = SQ(x0 + dx * t - m.X) + SQ(y0 + dy * t - m.Y); if (d2 > 25) continue; double zt = z0 + dz * t - GH(m.X, m.Y); if (d2 < 20 && zt < 5 && t <= best) { near = true; if (d2 < 5) m.Near = Time; } if (arc) continue; int mh = m.In; if (mh >= 0 && mh != s.House && bullet) continue; var (bh, br) = BodyOf(m); if (d2 > br * br || zt < -0.1 || zt > bh) continue; double sk = Sunk(m); if (sk > 0.15 && zt < sk - 0.04) continue; var uu = u; var mm = m; Take(Math.Max(0, t - 0.2 / L2), () => { Impact(s, mm.X, mm.Y, z0 + dz * t, "flesh", -dx / L, -dy / L, 0); if (bullet || s.W.Aoe < 4) { if (mm.State == SS.Ok) Casualty(uu, mm, dx / L, dy / L); else if (Rng.Next() < 0.5) SoldierDies(uu, mm); if (Rng.Next() < 0.75) s.Dead = true; if (uu.Strength <= 0 && Get(s.From) is { } sh) sh.Kills++; } else s.Dead = true; });
                }
                if (near && s.LastUnit != u.Id && bullet) { s.LastUnit = u.Id; u.Supp += s.SuppK * (1 - 0.35 * u.CoverRatio); u.LastShotAt = Time; }
            }
        }
        if (act != null) { var o = (s.X, s.Y); act(); if (s.Dead) { var (hx, hy, hz) = At(Math.Min(1, best)); s.X = hx; s.Y = hy; s.Z = hz; return; } if (s.X != o.X || s.Y != o.Y) { s.Dist += Hyp(s.X - o.X, s.Y - o.Y); return; } } s.X = nx; s.Y = ny; s.Z = nz; s.Dist += L2;
    }
    bool HouseUnits(int hi, Shot s) { foreach (var (u, _) in HouseCrew(hi)) if (u.Side != s.Side && s.LastUnit != u.Id) { s.LastUnit = u.Id; u.Supp += s.SuppK * 0.7; u.LastShotAt = Time; return true; } return false; }
    static bool Box(double ox, double oy, double oz, double dx, double dy, double dz, double cx, double cy, double a, double hl, double hw, double z0, double z1, out double t, out int face)
    {
        double c = Math.Cos(a), s = Math.Sin(a), rx = ox - cx, ry = oy - cy, px = rx * c + ry * s, py = -rx * s + ry * c, vx = dx * c + dy * s, vy = -dx * s + dy * c; double t0 = 0, t1 = 1; t = 0; face = 0; bool ok = true; int fc = 0; void Slab(double p, double v, double lo, double hi, int fl, int fh) { if (Math.Abs(v) < 1e-9) { if (p < lo || p > hi) ok = false; return; } double a0 = (lo - p) / v, a1 = (hi - p) / v; int f = fl; if (a0 > a1) { (a0, a1) = (a1, a0); f = fh; } if (a0 > t0) { t0 = a0; fc = f; } if (a1 < t1) t1 = a1; if (t0 > t1) ok = false; } Slab(px, vx, -hl, hl, 1, 0); if (ok) Slab(py, vy, -hw, hw, 2, 3); if (ok) Slab(oz, dz, z0, z1, 5, 4); t = t0; face = fc; return ok; // 0 vorn, 1 hinten, 2/3 Seite, 4 oben
    }

    /// <summary>Flugzeit der Steilfeuerbahn: so lange steiler richten, bis sie jeden Geländekamm vor dem Ziel mit 3 m Luft überfliegt</summary>
    double UeberKamm(double ox, double oy, double oz, double ix, double iy, double T)
    {
        double iz = GH(ix, iy); int n = Math.Max(4, (int)(Hyp(ix - ox, iy - oy) / 12)); for (; T < 14; T += 0.4) { bool frei = true; double vz = (iz - oz + 0.5 * 9.81 * T * T) / T; for (int i = 1; i < n - 1 && frei; i++) { double q = i / (double)n, t = q * T; frei = oz + vz * t - 0.5 * 9.81 * t * t > GH(ox + (ix - ox) * q, oy + (iy - oy) * q) + 3 * Math.Min(1, Math.Min(q, 1 - q) * 6); } if (frei) break; } return T;
    }
    void Impact(Shot s, double x, double y, double z, string mat, double nx, double ny, double nz)
    {
        bool shell = s.Kind is WK.Gun or WK.Howitzer or WK.Mortar or WK.Auto; if (shell && s.W.Aoe >= 4 && mat != "armor") { Explode(s, x, y, z, mat); return; } Ev(new Fx { Kind = "hit", X0 = x, Y0 = y, Z0 = z, X1 = nx, Y1 = ny, Z1 = nz, T0 = Time, Dur = 0.1, R = (int)s.Kind, Mat = mat, Side = s.Side });
    }
    public void Explode(Shot s, double x, double y, double z, string mat)
    {
        var w = s.W; double aoe = w.Aoe; AddFx(new Fx { Kind = "boom", Art = s.Kind == WK.Mortar ? "moerser" : s.Kind == WK.Howitzer ? aoe >= 17 ? "schwer" : "haubitze" : aoe < 7 ? "klein" : "granate", Heading = Math.Atan2(s.VY, s.VX), X0 = x, Y0 = y, Z0 = z, X1 = x, Y1 = y, T0 = Time, Dur = 0.5, R = aoe, Hit = true, Side = s.Side, Mat = mat }); if (aoe >= 10 && mat is "dirt" or "wood" && z < GH(x, y) + 1) AddCrater(x, y, 0.6 + aoe * 0.05, Time); if (aoe >= 8) HitProps(x, y, aoe * 0.3, aoe * 9); if (aoe >= 10) { Smokes.Add(new Smoke { X = x, Y = y, R = aoe * 0.42, T0 = Time, Dur = 9, Dens = 0.35, Kind = "dust" }); DamageHouses(x, y, aoe); }
        for (int i = Abzug.Count - 1; i >= 0; i--) if (Abzug[i].Tow is { Dead: false } aw) { double d = Hyp(aw.X - x, aw.Y - y); if (d < aoe * 0.55 + 2) HurtTow(Abzug[i], 130 * (1 - d / (aoe * 0.55 + 2)) * (aoe / 14)); }
        var from = Get(s.From); foreach (var t in Units)
        {
            if (t.Dead) continue; if (t.Tow is { Dead: false } tw) { double d = Hyp(tw.X - x, tw.Y - y); if (d < aoe * 0.55 + 2) HurtTow(t, 130 * (1 - d / (aoe * 0.55 + 2)) * (aoe / 14)); } foreach (var m in t.Mounts) if (!m.Dead && Hyp(m.X - x, m.Y - y) < aoe * 0.35 && Rng.Next() < 0.5) KillMount(t, m); if (!t.Armored) continue; double dd = Hyp(t.X - x, t.Y - y); if (dd > aoe * 3) continue; if (dd < aoe * 1.2) { double k = (1 - dd / (aoe * 1.2)) * Math.Min(1.6, aoe / 14), a = AngleDiff(Math.Atan2(y - t.Y, x - t.X), t.Heading); t.PitchV += 0.6 * k * Math.Cos(a); t.RollV += 0.6 * k * Math.Sin(a); } if (t.Side == s.Side) continue; if (t.Def.Deck > 0 && dd < aoe * 1.1) { int hit = 0; for (int i = t.DeckOk; i > 0; i--) if (Rng.Next() < 0.5 * (1 - dd / (aoe * 1.1))) hit++; DeckHit(t, hit); } t.LastShotAt = Time; t.Supp += w.Supp * 0.3 * (1 - dd / (3 * aoe));
            if (s.Kind is WK.Howitzer or WK.Mortar && dd < Math.Max(2.2, aoe * 0.22)) { if (w.Ap * 1.1 >= t.Def.ArmorTop) { t.HitBy = s.By; t.Strength -= w.Dmg; if (Rng.Next() < 0.25) t.Burn = Math.Max(t.Burn, Rng.Range(6, 14)); } if (Rng.Next() < 0.5) Immobilize(t); if (t.Strength <= 0.01 && from != null) from.Kills++; }
        }
        Men.Blast(this, x, y, w, s.Side); blastX = x; blastY = y; if (aoe >= 10) for (int i = Map.Barriers.Count - 1; i >= 0; i--) { var b = Map.Barriers[i]; if (b.Kind == "hedge" || b.Kind == "ruin") continue; double vx = b.X1 - b.X0, vy = b.Y1 - b.Y0, t = Clamp(((x - b.X0) * vx + (y - b.Y0) * vy) / Or(vx * vx + vy * vy, 1), 0, 1), qx = b.X0 + vx * t, qy = b.Y0 + vy * t; if (Hyp(qx - x, qy - y) < aoe * (b.Kind == "fence" ? 0.24 : 0.12)) BreakBarrier(b, qx, qy, b.Kind == "fence" ? 2.6 : 1.4); }
    }
    /// <summary>Lücke in Zaun oder Mauer</summary>
    void BreakBarrier(Barrier b, double x, double y, double half)
    {
        int i = Map.Barriers.IndexOf(b); if (i < 0) return; if (b.Kind == "ruin") { Map.Barriers.RemoveAt(i); Map.BarrierRev++; Nav?.Refresh(x, y, 6); var rh = Map.Houses[b.House]; rh.Walls[b.Seg].Top = 0.12 + 0.2 * Rng.Next(); rh.Rev++; foreach (int ci in Cover.Near(x, y, 2.4)) if (Cover.Points[ci].Kind == "ruin") { Cover.Points[ci].Q = Math.Max(Cover.Points[ci].Q, 0.75); Cover.Points[ci].QHe = 0.8; } Ev(new Fx { Kind = "wall", X0 = x, Y0 = y, T0 = Time, R = 1.2, Mat = "stone" }); return; } double dx = b.X1 - b.X0, dy = b.Y1 - b.Y0, L = Or(Hyp(dx, dy), 1), t = Clamp(((x - b.X0) * dx + (y - b.Y0) * dy) / (L * L), 0, 1) * L; CutBarrier(b, t - half, t + half, Math.Atan2(y - blastY, x - blastX), 3);
    }
    /** Ort der letzten Sprengung: Trümmer fliegen davon weg */ double blastX, blastY;
    /// <summary>genau den Abschnitt a bis e (Meter ab Anfang) herausbrechen; der Rest bleibt stehen, die Trümmer bleiben liegen</summary>
    void CutBarrier(Barrier b, double a, double e, double dir, double v)
    {
        if (b.Kind == "ruin") { BreakBarrier(b, (b.X0 + b.X1) / 2, (b.Y0 + b.Y1) / 2, 1); return; } int i = Map.Barriers.IndexOf(b); if (i < 0) return; double L = Or(Hyp(b.X1 - b.X0, b.Y1 - b.Y0), 1), ux = (b.X1 - b.X0) / L, uy = (b.Y1 - b.Y0) / L; a = Clamp(a, 0, L); e = Clamp(e, 0, L); if (a < 0.3) a = 0; if (L - e < 0.3) e = L; var gone = b.Piece(a, e); Map.Barriers.RemoveAt(i); if (a > 0) Map.Barriers.Insert(i++, b.Piece(0, a)); if (e < L) Map.Barriers.Insert(i, b.Piece(e, L)); Map.BarrierRev++;
        Map.Flattened.Add(new Flat { X0 = gone.X0, Y0 = gone.Y0, X1 = gone.X1, Y1 = gone.Y1, OX = gone.OX, OY = gone.OY, OL = gone.OL, A = dir, V = v, Hedge = b.Kind == "hedge", Kind = b.Kind }); double x = b.X0 + ux * (a + e) / 2, y = b.Y0 + uy * (a + e) / 2, half = (e - a) / 2; Nav?.Refresh(x, y, half + 5);
        foreach (int ci in Cover.Near(x, y, half + 1.4)) { var c = Cover.Points[ci]; if (c.Kind != b.Kind && !(b.Kind == "wall" && c.Kind == "corner")) continue; double at = (c.X - b.X0) * ux + (c.Y - b.Y0) * uy; if (at > a - 0.35 && at < e + 0.35) { c.Q = 1; c.QHe = 1; } }
        Ev(new Fx { Kind = "break", X0 = x, Y0 = y, X1 = ux, Y1 = uy, Heading = dir, Z0 = v, T0 = Time, Dur = 0.1, R = half, Mat = b.Kind });
    }
    /// <summary>steht eine Hauswand zwischen Einschlag und Mann?</summary>
    public bool Shielded(double x, double y, Soldier s)
    {
        double d = Hyp(s.X - x, s.Y - y); if (d < 1) return false; int own = s.In; foreach (int k in Collide.HousesNear(Map, (x + s.X) / 2, (y + s.Y) / 2, d / 2)) { if (k == own) continue; for (double t = 1; t < d - 0.5; t += 1) if (Collide.HouseGap(Map.Houses[k], x + (s.X - x) * t / d, y + (s.Y - y) * t / d, 0).g < -0.3) return true; } return false;
    }
    void HurtTow(Unit u, double dmg) { var t = u.Tow!; if (t.Dead) return; t.Hp -= dmg; if (t.Hp > 0) { if (t.Huelle is { } hw) WagenGetroffen(hw); return; } t.Dead = true; if (t.Truck) S(u.Side).Von[u.Kdr].LostVeh++; if (t.Truck && By != null && By.Side != u.Side) { By.KillVeh++; S(By.Side).Von[By.Kdr].KillVeh++; } BegleiterFaehrtAb(u); t.V = 0; AddFx(new Fx { Kind = "tow", X0 = t.X, Y0 = t.Y, X1 = t.X, Y1 = t.Y, T0 = Time, Dur = 1e9, R = 1, Side = u.Side, Heading = t.H, UnitId = u.Id, Hit = t.Truck, DefId = t.Pairs.ToString() }); Nav?.AddSolid(t.X, t.Y, 1.6); if (u.Limbered) { u.Limbered = false; Dismount(u); u.Path = new(); foreach (var m in u.Men) if (m.State == SS.Ok && Rng.Next() < (t.Truck ? 0.3 : 0.2)) Casualty(u, m); } u.Limbering = false; if (u.Side == Player && u.Id < AbzugAb) Log($"{u.Def.Short}: {(t.Truck ? "Zugwagen" : "Gespann")} verloren, die Bedienung muss schieben.", u.Side); }
    void KillMount(Unit u, Mount m) { m.Dead = true; m.V = 0; AddFx(new Fx { Kind = "tow", X0 = m.X, Y0 = m.Y, X1 = m.X, Y1 = m.Y, T0 = Time, Dur = 900, R = m.Bike ? 2 : 0, Side = u.Side, Heading = m.H, UnitId = u.Id }); foreach (var s in m.Seat) if (s != null) { s.MountI = -1; s.Riding = false; } }
    void Immobilize(Unit t) { if (Time < t.ImmobUntil) return; t.ImmobUntil = Time + Rng.Range(40, 75); t.Path = new(); if (t.Side == Player) Log($"{t.Def.Short}: {(t.Def.Mobility == "track" ? "Kette getroffen" : "Fahrwerk beschädigt")}, Reparatur läuft.", t.Side); }

    /// <summary>Panzertreffer: Seite, Winkel, Durchschlag oder Abpraller; der Ort entscheidet über die Folgen</summary>
    /// <summary>Durchschlag; ab 1940 verschiessen die deutschen 3,7-cm-Kanonen auf kurze Entfernung die Panzergranate 40 mit Hartkern</summary>
    public double ApOf(Weapon w, Nation target, double d) => Realistic && Year >= 1940 && target == Nation.PL && d < 260 && w.Name.StartsWith("3,7 cm") ? w.Ap * 1.35 : w.Ap;
    void HitVehicle(Shot s, Unit t, (double x, double y, double z) p, int face, bool turret)
    {
        var w = s.W; bool big = s.Kind is WK.Gun or WK.Auto or WK.AtRifle or WK.Howitzer or WK.Mortar; double a = (turret && t.Def.Drive.Turret > 0 ? t.Aim : t.Heading) + face switch { 0 => 0, 1 => Math.PI, 2 => -Math.PI / 2, 3 => Math.PI / 2, _ => 0 }, v = Math.Sqrt(s.VX * s.VX + s.VY * s.VY + s.VZ * s.VZ), nx = face >= 4 ? 0 : Math.Cos(a), ny = face >= 4 ? 0 : Math.Sin(a), nz = face >= 4 ? 1 : 0, cos = Math.Abs(s.VX * nx + s.VY * ny + s.VZ * nz) / v; double arm = face switch { 0 => t.Def.ArmorFront, 1 => t.Def.ArmorSide * 0.85, 4 or 5 => t.Def.ArmorTop, _ => t.Def.ArmorSide }, eff = arm / Math.Max(0.3, Math.Pow(cos, 0.9)), pen = (w.Heat ? w.Ap * Rng.Range(0.94, 1.06) : ApOf(w, t.Side, s.Dist) * 1.12 * (1 - 0.35 * Math.Min(1, s.Dist / w.Range)) * Rng.Range(0.9, 1.1)); var from = Get(s.From); t.LastShotAt = Time; if (s.By != null && pen >= eff) t.HitBy = s.By;
        if (s.Kind is WK.Howitzer or WK.Mortar) { Explode(s, p.x, p.y, p.z, "armor"); s.Dead = true; return; } bool through = pen >= eff; if (through && t.Load.Count > 0) HurtLoad(t, big); bool rico = !through && cos < 0.42; Ev(new Fx { Kind = "hit", X0 = p.x, Y0 = p.y, Z0 = p.z, X1 = nx, Y1 = ny, Z1 = nz, T0 = Time, Dur = 0.1, R = (int)s.Kind, Mat = through ? "pierce" : rico ? "ricochet" : "armor", Side = s.Side, UnitId = t.Id }); s.Dead = true;
        // Stoss auf die Federung
        if (big) { double rel = AngleDiff(Math.Atan2(-s.VY, -s.VX), t.Heading), j = w.He >= 1 ? 0.7 : 0.35; t.PitchV += j * Math.Cos(rel); t.RollV += j * Math.Sin(rel); }
        double low = p.z - GH(t.X, t.Y), rx = (p.x - t.X) * Math.Cos(t.Heading) + (p.y - t.Y) * Math.Sin(t.Heading);
        if (t.Def.Deck > 0 && t.DeckOk > 0 && (turret || low > 0.9) && Rng.Next() < (face == 0 && turret ? 0.25 : 0.42)) DeckHit(t, big && w.He >= 1 ? 1 + (int)(Rng.Next() * 3) : 1); if (!big) { if (through) t.Strength -= w.Dmg * s.DmgK; t.Supp += 0.25; if (t.Unbuttoned && !t.CmdrLost && turret && Rng.Next() < 0.03) { t.CmdrLost = true; t.HatchAt = Time; t.Unbuttoned = false; if (t.Side == Player) Log($"{t.Def.Short}: Kommandant ausgefallen.", t.Side); } if (t.Strength <= 0.01 && from != null) from.Kills++; return; }
        if (through)
        {
            t.Strength -= w.Dmg * Rng.Range(0.75, 1.35) * (turret ? 1.05 : 1); t.Supp += 20; bool engine = !turret && rx < -t.Def.Look.Len.GetValueOrDefault(4.5) * 0.15; if (engine && Rng.Next() < 0.4) { t.Burn = Math.Max(t.Burn, Rng.Range(7, 16)); if (t.Side == Player) Log($"{t.Def.Short}: Motor brennt!", t.Side); } if (turret && !t.CmdrLost && Rng.Next() < 0.3) { t.CmdrLost = true; t.HatchAt = Time; t.Unbuttoned = false; if (t.Side == Player) Log($"{t.Def.Short}: Kommandant ausgefallen.", t.Side); } if (t.Side == Player && t.Strength > 0) Log($"{t.Def.Short}: Durchschlag {(turret ? "im Turm" : face == 0 ? "vorn" : face == 1 ? "im Heck" : "in der Seite")}.", t.Side);
        }
        else t.Supp += 6; if (!turret && low < 0.75 && face is 2 or 3 && Rng.Next() < (through ? 0.4 : 0.22) && t.Strength > 0.01) Immobilize(t); if (w.Aoe >= 10) Men.Blast(this, p.x, p.y, w, s.Side); if (t.Strength <= 0.01 && from != null) from.Kills++;
    }
    void UpdateBurn(Unit u, double dt) { if (u.Burn <= 0) return; u.Burn -= dt; u.Strength -= 0.35 * dt; u.Supp += 6 * dt; if (u.Strength <= 0.01) u.Strength = 0; }
}
