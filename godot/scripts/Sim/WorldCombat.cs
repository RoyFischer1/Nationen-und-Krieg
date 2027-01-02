using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

public partial class World
{
    public static readonly (double x, double y) Wind = (0.55, -0.18);

    // ------------------------------------------------------------ Schäden, Brände, Rauch

    public void AddCrater(double x, double y, double r, double t0)
    {
        if (Realistic)
        {
            // Trichter ist eine echte Vertiefung: hineinlegen schützt, Fahrzeuge schaukeln hindurch
            int tt = Map.TerrainAt(x, y); if (tt is GameMap.RIVER or GameMap.BRIDGE or GameMap.FORD || Collide.HousesNear(Map, x, y, r).Any(k => Collide.HouseGap(Map.Houses[k], x, y, r * 0.6).g < 0)) return; AddFx(new Fx { Kind = "crater", X0 = x, Y0 = y, X1 = x, Y1 = y, T0 = t0, Dur = 900, R = r }); if (r < 0.75) return; if (Map.DentUnder(x, y, -0.5) is { Kind: DK.Crater } near && near.R >= r) return;
            Map.AddDent(DK.Crater, x, y, 0, 0, r, r * 0.44, r * 0.13); if (r >= 1) foreach (double o in r >= 1.7 ? new[] { -0.6, 0.6 } : new[] { 0.0 }) Cover.Add(x + o, y, 0.42, 0.35, 0, 0, "crater"); if (++craters > 170) { var old = Map.Dents.Find(q => q.Kind == DK.Crater && !q.Old)!; Map.RemoveDent(old); foreach (int ci in Cover.Near(old.X, old.Y, 1)) if (Cover.Points[ci].Kind == "crater") Cover.Points[ci].Q = Cover.Points[ci].QHe = 1; craters--; } return;
        }
        AddFx(new Fx { Kind = "crater", X0 = x, Y0 = y, X1 = x, Y1 = y, T0 = t0, Dur = 900, R = r }); if (r >= 1.4) Cover.Add(x, y, 0.5, 0.45, 0, 0, "crater");
        if (++craters > 400) { int i = FxList.FindIndex(f => f.Kind == "crater"); if (i >= 0) FxList.RemoveAt(i); craters--; }
    }
    public void DamageHouses(double x, double y, double aoe)
    {
        if (Realistic) { StrikeHouses(x, y, aoe); return; }
        for (int hi = 0; hi < Map.Houses.Count; hi++)
        {
            var h = Map.Houses[hi]; if (h.Ruin) continue; double ca = Math.Cos(h.A), sa = Math.Sin(h.A), lx = (x - h.X) * ca + (y - h.Y) * sa, ly = -(x - h.X) * sa + (y - h.Y) * ca, d = Hyp(Math.Max(0, Math.Abs(lx) - h.W / 2), Math.Max(0, Math.Abs(ly) - h.H / 2)), R = aoe * 0.4; if (d > R) continue;
            double dmg = aoe * 2 * (1 - d / (R + 0.01)); h.Hp -= Realistic ? dmg * 0.55 : dmg; h.Rev++; bool inside = Math.Abs(lx) < h.W / 2 && Math.Abs(ly) < h.H / 2;
            h.Hits.Add(new Hit { Lx = Math.Max(-h.W / 2, Math.Min(h.W / 2, lx)), Ly = Math.Max(-h.H / 2, Math.Min(h.H / 2, ly)), R = Math.Min(2.4, 0.5 + aoe * 0.06), Roof = inside && Rng.Next() < 0.8 }); if (h.Hits.Count > 14) h.Hits.RemoveAt(0);
            double p = h.Style == "thatch" || h.Kind == "barn" ? 0.4 : h.Style == "wood" ? 0.22 : 0.06; if (h.Fire == 0 && Rng.Next() < p * (dmg / 40)) h.Fire = 0.15; if (h.Hp <= 0) Collapse(hi);
        }
    }
    void Collapse(int hi)
    {
        var h = Map.Houses[hi]; if (h.Ruin) return; h.Ruin = true; if (Realistic) Remains(hi); h.Rev++; h.Hp = 0; if (h.Fire > 0) h.Burnt = true; Nav?.Refresh(h.X, h.Y, 20); double big = Math.Max(h.W, h.H) * 0.7; AddFx(new Fx { Kind = "boom", Art = "einsturz", Mat = h.Hard ? "stone" : "wood", Heading = h.A, Z1 = hi + 1, X0 = h.X, Y0 = h.Y, X1 = h.X, Y1 = h.Y, T0 = Time, Dur = 1.2, R = big, Hit = true }); Smokes.Add(new Smoke { X = h.X, Y = h.Y, R = big, T0 = Time, Dur = 14, Dens = 0.7, Kind = "dust" });
        var inside = new HashSet<int>(); for (int ci = 0; ci < Cover.Points.Count; ci++) { var c = Cover.Points[ci]; if (c.House != hi) continue; inside.Add(ci); c.Kind = "rubble"; c.Q = 0.45; c.QHe = 0.5; c.House = -1; } if (Realistic) foreach (int ci in Cover.Near(h.X, h.Y, Math.Max(h.W, h.H))) { var c = Cover.Points[ci]; if (c.Kind != "hauswand" || Collide.HouseGap(h, c.X, c.Y, 0).g > 1.2) continue; var (lx, ly) = h.Local(c.X, c.Y); double top = h.SegAt(lx, ly)?.Top ?? 0; c.Q = top > 1.3 ? 0.2 : top > 0.7 ? 0.35 : 0.75; c.QHe = top > 1.3 ? 0.35 : 0.8; if (top <= 1.3) c.Kind = "ruin"; }
        foreach (var u in Units) { bool hit = false; foreach (var s in u.Men) if (s.State == SS.Ok && inside.Contains(s.Cover)) { hit = true; if (Rng.Next() < 0.35) Casualty(u, s); } if (hit) { u.Supp += 45; if (u.Side == Player) Log($"{u.Def.Short}: Haus eingestürzt!", u.Side); } }
    }
    public List<(Unit unit, int n)> HouseCrew(int hi) { var r = new List<(Unit, int)>(); foreach (var u in Units) { int n = 0; foreach (var s in u.Men) if (s.State != SS.Dead && s.State != SS.Gone && s.Cover >= 0 && Cover.Points[s.Cover].House == hi) n++; if (n > 0) r.Add((u, n)); } return r; }
    void UpdateFires(double dt)
    {
        fireTimer += dt; if (fireTimer < 0.5) return; double t = fireTimer; fireTimer = 0; Smokes.RemoveAll(s => Time - s.T0 >= s.Dur); var hs = Map.Houses;
        for (int hi = 0; hi < hs.Count; hi++)
        {
            var h = hs[hi]; if (h.Fire == 0) continue; if (h.Ruin) { h.Fire = Math.Max(0, h.Fire - t / 60); continue; } double fuel = h.Style == "thatch" || h.Kind == "barn" ? 1.6 : h.Style == "wood" ? 1.2 : 0.6;
            if (h.Fire > 0.35 && Rng.Next() < t / 3) AddSmoke(h.X + Wind.x * 6, h.Y + Wind.y * 6, "fire", Math.Max(h.W, h.H) * 0.6); h.Fire = Math.Min(1, h.Fire + t * 0.03 * fuel); h.Hp -= t * h.Fire * 2.2 * fuel;  if (Realistic && h.Fire > 0.3 && Rng.Next() < t * h.Fire * fuel * 0.35) { h.Roof[(int)(Rng.Next() * h.Roof.Length)] -= 0.4; h.Sag(); h.Rev++; } if (h.Hp <= 0) { h.Burnt = true; Collapse(hi); continue; }
            if (h.Fire > 0.5) foreach (var o in hs) { if (o == h || o.Ruin || o.Fire > 0) continue; double gap = Hyp(o.X - h.X, o.Y - h.Y) - (Math.Max(o.W, o.H) + Math.Max(h.W, h.H)) / 2, p = (o.Style == "thatch" || o.Kind == "barn" ? 0.03 : o.Style == "wood" ? 0.015 : 0.003) * t; if (gap < 9 && Rng.Next() < p) o.Fire = 0.1; }
            foreach (var (u, _) in HouseCrew(hi)) { u.Supp += t * 10 * h.Fire; if (h.Fire > 0.25 && u.Order != OT.Move) { double ang = Math.Atan2(u.Y - h.Y, u.X - h.X), r = Math.Max(h.W, h.H) / 2 + 14; OrderMove(new[] { u }, h.X + Math.Cos(ang) * r, h.Y + Math.Sin(ang) * r); if (u.Side == Player) Log($"{u.Def.Short}: Haus brennt, Gruppe räumt es.", u.Side); } }
        }
    }
    void CrushFences(Unit u)
    {
        double L = (u.Def.Look.Len ?? 4.5) / 2 + 0.8; var bs = Map.Barriers;
        for (int i = bs.Count - 1; i >= 0; i--)
        {
            var b = bs[i]; if (b.Kind != "fence" && !(Realistic && b.Kind == "wall" && u.Def.Mobility == "track") || Math.Max(b.X0, b.X1) < u.X - 30 || Math.Min(b.X0, b.X1) > u.X + 30 || Math.Max(b.Y0, b.Y1) < u.Y - 30 || Math.Min(b.Y0, b.Y1) > u.Y + 30) continue;
            double dx = b.X1 - b.X0, dy = b.Y1 - b.Y0, l2 = Or(dx * dx + dy * dy, 1), t = Math.Max(0, Math.Min(1, ((u.X - b.X0) * dx + (u.Y - b.Y0) * dy) / l2)), qx = b.X0 + dx * t, qy = b.Y0 + dy * t; if (Hyp(u.X - qx, u.Y - qy) > L) continue;
            if (Realistic) { BreakBarrier(b, qx, qy, 2.6); if (b.Kind == "fence") Map.Flattened.Add(new Flat { X0 = qx - dx / Math.Sqrt(l2) * 2.6, Y0 = qy - dy / Math.Sqrt(l2) * 2.6, X1 = qx + dx / Math.Sqrt(l2) * 2.6, Y1 = qy + dy / Math.Sqrt(l2) * 2.6, A = u.Heading }); else u.V *= 0.5; continue; }
            double len = Math.Sqrt(l2), cut = 2.6 / len; bs.RemoveAt(i); int at = i; if (t - cut > 0.02) bs.Insert(at++, new Barrier { X0 = b.X0, Y0 = b.Y0, X1 = b.X0 + dx * (t - cut), Y1 = b.Y0 + dy * (t - cut), Kind = b.Kind }); if (t + cut < 0.98) bs.Insert(at, new Barrier { X0 = b.X0 + dx * (t + cut), Y0 = b.Y0 + dy * (t + cut), X1 = b.X1, Y1 = b.Y1, Kind = b.Kind });
            Map.BarrierRev++; Map.Flattened.Add(new Flat { X0 = qx - dx / len * 2.6, Y0 = qy - dy / len * 2.6, X1 = qx + dx / len * 2.6, Y1 = qy + dy / len * 2.6, A = u.Heading });
            foreach (var c in Cover.Points) if (c.Kind == "fence" && Hyp(c.X - qx, c.Y - qy) < 3.2) { c.Q = 1; c.QHe = 1; }
        }
    }
    public void AddSmoke(double x, double y, string kind, double? r = null)
    {
        var (r0, dur, dens) = kind == "grenade" ? (7.0, 45.0, 1.0) : kind == "fire" ? (6.0, 22.0, 0.55) : (r ?? 5, 8.0, 0.4); Smokes.Add(new Smoke { X = x, Y = y, R = r ?? r0, T0 = Time, Dur = dur, Dens = dens, Kind = kind }); if (Smokes.Count > 120) Smokes.RemoveRange(0, Smokes.Count - 120);
    }
    public (double x, double y, double r, double d)? SmokeNow(Smoke s)
    {
        double age = Time - s.T0; if (age < 0 || age > s.Dur) return null; bool g = s.Kind == "grenade"; double f = age / s.Dur, ramp = g ? Math.Min(1, age / 2.5) : Math.Min(1, age / 0.6), fade = f > 0.65 ? 1 - (f - 0.65) / 0.35 : 1, drift = g ? 0.35 : 1; return (s.X + Wind.x * age * drift, s.Y + Wind.y * age * drift, s.R * (1 + f * (g ? 0.9 : 1.6)), s.Dens * ramp * fade);
    }
    bool SmokeBlocks(double ax, double ay, double bx, double by)
    {
        double sum = 0, dx = bx - ax, dy = by - ay, l2 = Or(dx * dx + dy * dy, 1); foreach (var s in Smokes) { if (SmokeNow(s) is not { } n || n.d < 0.05) continue; double t = Math.Max(0, Math.Min(1, ((n.x - ax) * dx + (n.y - ay) * dy) / l2)), d = Hyp(ax + dx * t - n.x, ay + dy * t - n.y); if (d >= n.r) continue; sum += n.d * 1.6 * (1 - d / n.r * (d / n.r)); if (sum >= 1) return true; }
        return false;
    }
    /// <summary>Dauer des Wurfs und der Augenblick, in dem die Hand loslässt</summary>
    public const double WurfDauer = 1.55, WurfLos = 1.02;
    /// <summary>Wurfweite in m: Handgranate, geballte Ladung</summary>
    public const double WurfHg = 40, WurfLadung = 22;
    public void ThrowGrenade(Unit u, double x0, double y0, double x1, double y1, Soldier? mann = null) { Grenades.Add(new Grenade { Mann = mann, By = u, X0 = x0, Y0 = y0, X1 = x1, Y1 = y1, T0 = Time + (Realistic ? WurfLos : 0), Dur = Realistic ? 1.35 + Hyp(x1 - x0, y1 - y0) * 0.042 : 0.8 + Hyp(x1 - x0, y1 - y0) * 0.035, Side = u.Side, Stick = u.Side == Nation.DE }); u.ShoutAt = Math.Min(u.ShoutAt, Time - 4); Shout(u, "throw"); }
    void UpdateGrenades()
    {
        if (Grenades.Count == 0) return; var cur = Grenades; var left = new List<Grenade>();
        foreach (var g in cur)
        {
            double k = (Time - g.T0) / g.Dur; if (k < 0) { if (g.Mann is { } gm && gm.State != SS.Ok) { g.X1 = g.X0 + 0.6; g.Y1 = g.Y0; g.T0 = Time; g.Mann = null; } left.Add(g); continue; }
            if (!g.Warned && k > 0.35)
            {
                g.Warned = true; foreach (var u in Units) { if (u.Side == g.Side || u.Armored || u.Dead) continue; bool near = false; foreach (var s in u.Men) { if (s.State != SS.Ok || Hyp(s.X - g.X1, s.Y - g.Y1) > 7) continue; near = true; if (Rng.Next() > 0.7 || s.Daze > Time) continue; Men.DiveAway(this, s, g.X1, g.Y1, g.T0 + g.Dur + 0.6); } if (near) { u.ShoutAt = Math.Min(u.ShoutAt, Time - 4); Shout(u, "grenade"); } }
            }
            By = g.By; if (k >= 1 && g.Big) { BigBlast(g); By = null; continue; }
            if (k >= 1) { AddFx(new Fx { Kind = "boom", Art = "gren", X0 = g.X1, Y0 = g.Y1, X1 = g.X1, Y1 = g.Y1, T0 = Time, Dur = 0.4, R = 5, Hit = true, Side = g.Side }); Men.Blast(this, g.X1, g.Y1, GrenadeW, g.Side); DamageHouses(g.X1, g.Y1, 4); } else left.Add(g); By = null;
        }
        Grenades = left;
    }
    public void Shout(Unit u, string kind) { if (Time - u.ShoutAt < 4 || u.Lorry != null) return; u.ShoutAt = Time; var men = u.Men.Where(Men.Able).ToList(); var s = men.Count > 0 ? men[(int)Math.Floor(Rng.Next() * men.Count)] : null; Shouts.Add(new Shout { X = s?.X ?? u.X, Y = s?.Y ?? u.Y, Side = u.Side, Kind = kind, T = Time }); if (Shouts.Count > 80) Shouts.RemoveAt(0); }

    // ------------------------------------------------------------ Verluste

    /// <summary>Einheit, deren Schuss, Wurf oder Sprengung gerade wirkt: ihr werden Verluste gutgeschrieben</summary>
    public Unit? By;
    void Kill(Unit u)
    {
        u.Dead = true; if (Realistic && u.HitBy != null) By = u.HitBy; if (Realistic && Collide.IsVehicle(u) && (u.HitBy ?? By) is { } killer && killer.Side != u.Side) { killer.KillVeh++; S(killer.Side).Von[killer.Kdr].KillVeh++; } var taeter = u.HitBy ?? By ?? u.LetzterTaeter; if (taeter != null && taeter.Side != u.Side && u.Lorry == null) { var tb = S(taeter.Side).Von[taeter.Kdr]; tb.KillWert += u.Def.Cost; if (Realistic && u.Def.Mobility == "towed") tb.KillGuns++; } OnKilled?.Invoke(u); if (Realistic) { if (Collide.IsVehicle(u)) S(u.Side).Von[u.Kdr].LostVeh++; else if (u.Def.Mobility == "towed") S(u.Side).Von[u.Kdr].LostGuns++; } if (u.Lorry != null) { S(u.Side).Morale -= 0.5; if (u.Side == Player) Log("Nachschublastwagen verloren!", u.Side); return; }
        if (u.Load.Count > 0) Unload(u, true); if (u.Armored) S(u.Side).Morale -= MoralK * Rules.VehicleLoss * (u.Def.Category == "trans" ? 0.35 : 1); foreach (var s in u.Men) if (s.State is SS.Wounded or SS.Stable) AddBody(u, s); S(u.Side).Von[u.Kdr].Lost += u.Def.Cost; S(Enemy(u.Side)).Destroyed += u.Def.Cost;
        if (u.Armored)
        {
            int cnt = Units.Count; BailOut(u); bool boomed = Units.Count == cnt; AddFx(new Fx { Kind = "wreck", X0 = u.X, Y0 = u.Y, X1 = u.X, Y1 = u.Y, T0 = Time, Dur = 1e9, R = 10, Hit = true, Side = u.Side, DefId = u.Def.Id, Heading = u.Heading, UnitId = u.Id, Z0 = boomed ? 1 : 0 }); if (Realistic) { Hulks.Add(new Hulk { X = u.X, Y = u.Y, A = u.Heading, B = HullOf(u.Def) }); Nav?.AddSolid(u.X, u.Y, u.Def.Look.Wid.GetValueOrDefault(2) / 2 + 0.4); }
            if (Realistic) { var hb = HullOf(u.Def); double hc = Math.Cos(u.Heading), hs = Math.Sin(u.Heading); for (int k = 0; k < 10; k++) { var (f, q) = LeeSlot(hb, k); double nf = k < 6 ? 0 : k < 8 ? 1 : -1, nq = k < 3 ? -1 : k < 6 ? 1 : 0; Cover.Add(u.X + hc * f - hs * q, u.Y + hs * f + hc * q, 0.2, 0.35, hc * nf - hs * nq, hs * nf + hc * nq, "wreck"); } }
            else for (int k = 0; k < 4; k++) { double a = u.Heading + k * Math.PI / 2; Cover.Add(u.X + Math.Cos(a) * 6, u.Y + Math.Sin(a) * 6, 0.35, 0.5, -Math.Cos(a), -Math.Sin(a), "wreck"); }
        }
        Log($"{(u.Side == Player ? "Verloren" : "Vernichtet")}: {u.Def.Name}", u.Side);
    }
    void BailOut(Unit u)
    {
        double crew = Or(u.Def.Crew, 3); int n = Rng.Next() < 0.35 ? 0 : (int)Math.Max(0, Math.Min(crew, M.Round(crew * Rng.Range(0.3, 0.9)))); if (n == 0) return; var c = Spawn(LogDef(u.Side, true), u.Side, u.X - Math.Cos(u.Heading) * 4, u.Y - Math.Sin(u.Heading) * 4);
        c.Men = c.Men.Take(n).ToList(); c.Strength = n; c.Supp = 70; SetPath(c, Heim(u)); c.Order = OT.Move; if (u.Side == Player) Log($"{u.Def.Short}: {n} Mann der Besatzung ausgestiegen.", u.Side);
    }
    static bool IsBailed(Unit u) => u.Def.Category == "log" && u.Def.Look.Kind != "truck";
    void Crews() { foreach (var u in Units) { if (u.Dead || !IsBailed(u)) continue; var hq = Heim(u); if (Hyp(u.X - hq.X, u.Y - hq.Y) < 45) { S(u.Side).Men += u.Men.Count(Men.Able); u.Dead = true; } else if (u.Path.Count == 0 && u.State != US.Routed && Time >= u.RepathAt) { u.RepathAt = Time + 5; SetPath(u, hq); u.Order = OT.Move; } } }
    void TankFear()
    {
        foreach (var u in Units)
        {
            if (u.Armored || u.Lorry != null || u.Def.Mobility == "towed" || u.State == US.Routed || u.Def.Weapons.Any(w => w.Ap >= 20)) continue; double f = 0;
            foreach (var t in Units) { if (t.Side == u.Side || !t.Armored || !t.Visible[(int)u.Side] || t.Def.Weapons.All(w => w.Ap < 8)) continue; double d = Hyp(t.X - u.X, t.Y - u.Y); if (d < 200) f = Math.Max(f, 1 - d / 200); }
            if (f > 0 && u.Supp < Rules.Pinned - 8) u.Supp = Math.Min(Rules.Pinned - 8, u.Supp + 6 * f);
        }
    }
    public void Casualty(Unit u, Soldier s, double kx = 0, double ky = 0)
    {
        if (s.State != SS.Ok) return; if (Realistic && u.Def.Strength >= 6 && !Men.IsCrew(u) && Men.Chef(u) == u.Men.IndexOf(s)) { u.ChefAt = Time; u.Supp = Math.Min(100, u.Supp + 14); if (u.Side == Player) Log($"{u.Def.Short}: Gruppenführer ausgefallen.", u.Side); } if (By != null && By.Side != u.Side) { By.KillMen++; S(By.Side).Von[By.Kdr].KillMen++; u.LetzterTaeter = By; } S(u.Side).Von[u.Kdr].LostMen++; s.Riding = false; s.Burst = 0; s.KX = kx; s.KY = ky; if (Rng.Next() < 0.45) SoldierDies(u, s);
        else { s.State = SS.Wounded; u.ShoutAt = Math.Min(u.ShoutAt, Time - 4); Shout(u, "medic"); s.Bleed = Rng.Range(90, 115); s.Rescue = 0; FreeCover(s); u.Supp += 6; }
        u.Strength = u.Men.Count(Men.Able);
    }
    void FreeCover(Soldier s) { if (s.Cover < 0) return; var c = Cover.Points[s.Cover]; if (c.Occ == s.Id) c.Occ = 0; s.Cover = -1; }
    public void SoldierDies(Unit u, Soldier s) { s.State = SS.Dead; FreeCover(s); AddBody(u, s); S(u.Side).Morale -= MoralK * Rules.ManLoss; u.Supp += 10; foreach (var o in Units) if (o != u && o.Side == u.Side && Hyp(o.X - u.X, o.Y - u.Y) < 40) o.Supp += 3; u.Strength = u.Men.Count(Men.Able); }
    void AddBody(Unit u, Soldier s) { AddFx(new Fx { Kind = "body", X0 = s.X, Y0 = s.Y, X1 = s.HasFly && Time - s.FlyT < 0.1 ? s.FlyX : s.X - s.KX * 0.5, Y1 = s.HasFly && Time - s.FlyT < 0.1 ? s.FlyY : s.Y - s.KY * 0.5, T0 = Time, Dur = 1200, R = 1, Side = u.Side, Heading = s.Face + Rng.Range(-1, 1), DefId = u.Def.Id, Z0 = s.HasFly && Time - s.FlyT < 0.1 ? s.FlyDur : 0, Z1 = s.State == SS.Dead && !s.Prone ? 1 : 0 }); if (++bodies > 500) { int i = FxList.FindIndex(f => f.Kind == "body"); if (i >= 0) FxList.RemoveAt(i); bodies--; } }

    // ------------------------------------------------------------ Sicht und Ziele

    public bool LosFree(Unit a, Unit b) => Los(a, b);
    public bool Los(Unit a, Unit b) { long key = a.Id < b.Id ? a.Id * 10000000L + b.Id : b.Id * 10000000L + a.Id; if (!losCache.TryGetValue(key, out bool v)) losCache[key] = v = (Realistic ? Clear(a.X, a.Y, b.X, b.Y, UnitHouse(a), UnitHouse(b), Eye(a), Eye(b)) : Map.LineOfSight(a.X, a.Y, b.X, b.Y)) && !(Smokes.Count > 0 && SmokeBlocks(a.X, a.Y, b.X, b.Y)); return v; }
    /// <summary>freie Schusslinie: Gelände, Wald und in der 3D-Fassung auch Häuser (ausser dem eigenen und dem des Ziels; dicht an der Ecke zählt nicht)</summary>
    public bool Clear(double ax, double ay, double bx, double by, int ha = -1, int hb = -1, double za = 1.6, double zb = 1.3)
    {
        if (!Map.LineOfSight(ax, ay, bx, by, !Realistic)) return false; double d = Hyp(bx - ax, by - ay); if (d < 14) return true; { double z0 = Map.ElevAt(ax, ay) + za + 0.15, z1 = Map.ElevAt(bx, by) + zb + 0.15; int m = (int)(d / 12.5) + 1; for (int i = 1; i < m; i++) { double t = (double)i / m; if (Map.ElevAt(ax + (bx - ax) * t, ay + (by - ay) * t) > z0 + (z1 - z0) * t) return false; } } double cs = (bx - ax) / d, sn = (by - ay) / d; foreach (var h in Hulks) { double rx = h.X - ax, ry = h.Y - ay, t = rx * cs + ry * sn; if (t > 5 && t < d - 2.5 && Math.Abs(-rx * sn + ry * cs) < h.B.Wid * 0.5) return false; } foreach (var (h, i) in HousesOn(ax, ay, bx, by)) { if (i == ha || i == hb || h.Ruin) continue; double rx = h.X - ax, ry = h.Y - ay, t = rx * cs + ry * sn; if (t < 5 || t > d - 5) continue; double off = Math.Abs(-rx * sn + ry * cs), da = h.A - Math.Atan2(sn, cs), half = Math.Abs(Math.Sin(da)) * h.W / 2 + Math.Abs(Math.Cos(da)) * h.H / 2; if (off < half - 0.8 && !SeeThrough(h, ax, ay, bx, by)) return false; }
        // Büsche, Schober und Hecken nehmen die Sicht, wenn die Sehlinie darunter durchgeht
        double ea = Map.ElevAt(ax, ay) + za, eb = Map.ElevAt(bx, by) + zb; for (double q = 8; q < d + 8; q += 16) { double m = Math.Min(q, d); foreach (var p in Map.PropsNear(ax + cs * m, ay + sn * m, 9)) { double t = (p.X - ax) * cs + (p.Y - ay) * sn; if (t < 3.5 || t > d - 3.5 || Math.Abs(-(p.X - ax) * sn + (p.Y - ay) * cs) > p.R * 0.85) continue; if (ea + (eb - ea) * t / d < Map.ElevAt(p.X, p.Y) + p.H * 0.92) return false; } }
        Grids(); int k0 = int.MinValue; for (double q = 0; q < d + 10; q += 10) { double m = Math.Min(q, d); int k = Key(ax + cs * m, ay + sn * m, 20); if (k == k0) continue; k0 = k; if (!barGrid.TryGetValue(k, out var bl)) continue; foreach (var b in bl) { if (b.Kind is "fence" or "wire") continue; double rx = b.X1 - b.X0, ry = b.Y1 - b.Y0, den = cs * ry - sn * rx; if (Math.Abs(den) < 1e-9) continue; double t = ((b.X0 - ax) * ry - (b.Y0 - ay) * rx) / den, v = ((b.X0 - ax) * sn - (b.Y0 - ay) * cs) / den; if (t < 4 || t > d - 4 || v < 0 || v > 1) continue; if (ea + (eb - ea) * t / d < Map.ElevAt(ax + cs * t, ay + sn * t) + (b.Kind == "hedge" ? 1.4 : b.Kind == "ruin" ? b.Top : 1.1)) return false; } }
        return true;
    }
    /// <summary>Augenhöhe bzw. sichtbare Höhe einer Einheit</summary>
    double Eye(Unit u) { if (IstWagen(u)) return u.Def.Mobility == "horse" ? 2.2 : 1.9; if (u.Armored) return u.Def.New ? Clamp(HullOf(u.Def).H2, 1.2, 2.4) : u.Def.Id.StartsWith("pl_tk") ? 1.35 : 2.0; if (UnitHouse(u) >= 0) return 1.9; if (u.Mounted && u.Def.Mobility == "horse") return 2.3; double h = 0; int n = 0; foreach (var s in u.Men) if (s.State == SS.Ok) { h = Math.Max(h, s.Prone ? 0.75 : s.Kneel ? 1.15 : 1.6); n++; } /* am Geschütz zählt die Höhe von Visier und Rohr, nicht der Kopf des gerade knienden oder liegenden Richtschützen: sonst verdecken ihm Mauerreste und Trümmer ein Ziel, über die das Rohr längst hinwegreicht */ if (Realistic && GunLaid(u) && u.Def.Mobility == "towed") h = Math.Max(h, Math.Max(1.45, u.Def.GunH + 0.2)); return n == 0 ? 1.3 : h; }
    readonly Dictionary<int, List<int>> houseGrid = new(); readonly List<(House, int)> onLine = new(); int[] houseSeen = Array.Empty<int>(); int houseRun;
    List<(House h, int i)> HousesOn(double ax, double ay, double bx, double by)
    {
        const double C = 40; if (houseSeen.Length == 0 && Map.Houses.Count > 0) { houseSeen = new int[Map.Houses.Count]; for (int i = 0; i < Map.Houses.Count; i++) { var h = Map.Houses[i]; double r = Hyp(h.W, h.H) / 2; for (int gx = (int)((h.X - r) / C); gx <= (h.X + r) / C; gx++) for (int gy = (int)((h.Y - r) / C); gy <= (h.Y + r) / C; gy++) { int k = gx * 4096 + gy; if (!houseGrid.TryGetValue(k, out var l)) houseGrid[k] = l = new(); l.Add(i); } } }
        onLine.Clear(); houseRun++; double d = Hyp(bx - ax, by - ay); int n = (int)(d / 20) + 1, last = int.MinValue; for (int i = 0; i <= n; i++) { int k = (int)((ax + (bx - ax) * i / n) / C) * 4096 + (int)((ay + (by - ay) * i / n) / C); if (k == last) continue; last = k; if (houseGrid.TryGetValue(k, out var l)) foreach (int j in l) if (houseSeen[j] != houseRun) { houseSeen[j] = houseRun; onLine.Add((Map.Houses[j], j)); } } return onLine;
    }
    double DetectRange(Unit o, Unit t)
    {
        double c = t.Def.Stealth * GameMap.Conceal[Map.TerrainAt(t.X, t.Y)]; if (t.Moving) c *= 1.25; if (Time - t.LastFired < 4) c *= 1.8; if (t.Armored && t.Moving) c *= 1.2; if (!t.Armored) c *= 1 - 0.35 * t.CoverRatio; if (Realistic && Time - t.LastFired > 4) { double veg = Map.VegAt(t.X, t.Y); if (!t.Armored) { double low = t.Men.Count == 0 ? 0 : t.Men.Count(m => m.Prone || m.Kneel) / (double)t.Men.Count, sunk = t.Men.Count == 0 ? 0 : Math.Min(1, t.Men.Average(Sunk)); c *= 1 + (t.Moving ? 0.38 : 0.28) * (1 - low) * (1 - Math.Min(1, t.CoverRatio)); c *= 1 - (t.Moving ? 0.15 : 0.5) * Math.Min(1, veg / 0.8) * (0.4 + 0.6 * low); c *= 1 - 0.35 * sunk; } else if (veg > 1) c *= 0.85; } double eye = o.Armored ? (o.CmdrLost ? 0.62 : o.Unbuttoned ? 1.12 : 0.78) : 1; return Math.Max(60, o.Def.Vision * eye * Math.Min(1.2, c));
    }
    void UpdateSpotting()
    {
        foreach (var b in Buildings) { var en = Enemy(b.Side); if (!b.Seen[(int)en] && Units.Any(u => u.Side == en && Hyp(u.X - b.X, u.Y - b.Y) < 250)) b.Seen[(int)en] = true; }
        var alle = MitWagen(); foreach (var side in Both) foreach (var t in alle)
        {
            if (t.Side == side) continue; bool seen = Realistic && Time - t.NahSeen[(int)side] < 1.5, was = t.Visible[(int)side];
            if (!seen) foreach (var o in alle) { if (o.Side != side) continue; double d = Hyp(o.X - t.X, o.Y - t.Y); if (d > o.Def.Vision * 1.4) continue; if (d <= DetectRange(o, t) && Los(o, t)) { seen = true; if (!was && Phase == "battle" && !IstWagen(o) && !IstWagen(t)) Shout(o, t.Armored ? "tank" : "contact"); break; } }
            t.Visible[(int)side] = seen; if (seen) { t.LastSeen[(int)side] = new Pt(t.X, t.Y); t.SeenAt[(int)side] = Time; }
        }
        // ein Zug ist ein Ganzes: wer das Geschütz sieht, sieht auch den Wagen davor
        foreach (var h in Wagen) if (h.Zu is { Limbered: true } g) { int e = 1 - (int)h.Side; if (g.Visible[e] != h.Visible[e]) { var q = g.Visible[e] ? h : g; q.Visible[e] = true; q.LastSeen[e] = new Pt(q.X, q.Y); q.SeenAt[e] = Time; } }
    }
    double Effectiveness(Weapon w, Unit s, Unit t, double d) { if (t.Armored) return (w.Heat ? w.Ap : ApOf(w, t.Side, d) * (1 - 0.35 * d / w.Range)) >= FacingArmor(s.X, s.Y, t) ? w.Dmg / t.Def.Strength : 0; return w.He * (w.Squad ? s.Ratio : 1) + w.Supp * 0.02; }
    /// <summary>Lohnt der Schuss? Wie Effectiveness, aber Geschütze und Panzer schiessen auch auf einen Panzer, dessen Front hält, solange seine Seite nachgäbe: er dreht sich, verliert Ketten und Nerven. Eine unentdeckte Pak wartet damit, bis er näher ist</summary>
    double Lohnt(Weapon w, Unit s, Unit t, double d)
    {
        double e = Effectiveness(w, s, t, d); if (e > 0 || !Realistic || !t.Armored || w.Squad || KindOf(w) is not (WK.Gun or WK.Auto or WK.AtRifle or WK.Howitzer)) return e; double ap = w.Heat ? w.Ap : ApOf(w, t.Side, d) * (1 - 0.35 * d / w.Range); if (ap * 1.05 < t.Def.ArmorSide) return 0;
        return s.Def.Mobility == "towed" && !s.Visible[1 - (int)s.Side] && d > w.Range * 0.45 ? 0 : 0.3 * w.Dmg / t.Def.Strength;
    }
    /// <summary>Pak und Panzerjäger nehmen zuerst Fahrzeuge aufs Korn, ausser Infanterie steht schon vor dem Rohr</summary>
    static double Vorrang(Unit u, Weapon w, Unit t, double d) => u.Def.Category != "at" || w.Ap < 14 || w.Squad ? 1 : Collide.IsVehicle(t) ? 12 : IstWagen(t) ? 5 : d < 55 ? 40 : 1;
    static double FacingArmor(double sx, double sy, Unit t) => Math.Abs(AngleDiff(Math.Atan2(sy - t.Y, sx - t.X), t.Heading)) < Math.PI / 4 ? t.Def.ArmorFront : t.Def.ArmorSide;
    /// <summary>Waffen, um die es bei einem Angriffsbefehl geht: Geschütz, Bordkanone, MG der Bedienung; Gewehre gegen einen Panzer gehören nicht dazu</summary>
    static bool Hauptwaffe(Unit u, Weapon w) => Men.IsCrew(u) && !w.Squad || u.Armored && (w.Ap >= 8 || w == u.Def.Weapons[0]);
    /// <summary>befohlenes Ziel: auch kurz nachdem es aus der Sicht geraten ist, wird weiter dorthin geschossen</summary>
    bool Befohlen(Unit u, Unit t) => t.Visible[(int)u.Side] || Time - t.SeenAt[(int)u.Side] < 9;
    /// <summary>steht zum Schiessen und bleibt stehen: Geschütze immer, MG und Mörser, sobald das Ziel in Reichweite ist</summary>
    static bool Standwaffe(Unit u, double d) => u.Def.Mobility == "towed" || u.Def.Look.Kind is "mg" or "mortar" && d <= u.MaxRange;
    /// <summary>Angriffsbefehl aufheben: die Einheit wählt ihre Ziele wieder selbst</summary>
    public void OrderFree(IEnumerable<Unit> units) { foreach (var u in units) { u.HoldFire = false; if (u.Order is OT.Attack or OT.Fire) { u.Order = OT.None; u.Path = new(); u.AimPt = null; } } }
    void UpdateTargets()
    {
        var alle = MitWagen(); foreach (var u in Units) { var forced = u.Order == OT.Attack ? Get(u.OrderTarget) : null; foreach (var ws in u.Weapons) { ws.Target = -1; if (ws.W.Indirect || !Bemannt(u, ws.W)) continue; if (Realistic && forced is { Dead: false } && Hauptwaffe(u, ws.W)) { if (Befohlen(u, forced) && Hyp(forced.X - u.X, forced.Y - u.Y) <= ws.W.Range && !(ws.W.Own && !InArc(u, ws, forced.X, forced.Y)) && Los(u, forced)) { ws.Target = forced.Id; continue; } if (Men.IsCrew(u) || ws.W == u.Def.Weapons[0]) continue; } int best = -1; double bs = 0; foreach (var t in alle) { if (t.Side == u.Side || !t.Visible[(int)u.Side]) continue; double d = Hyp(t.X - u.X, t.Y - u.Y); if (d > ws.W.Range) continue; double eff = Lohnt(ws.W, u, t, d); if (IstWagen(t)) eff = WagenWert(ws.W, t, eff); if (Realistic && ws.W.Own && !InArc(u, ws, t.X, t.Y)) continue; if (eff <= 0 || !Los(u, t)) continue; double sc = eff / (0.3 + d / ws.W.Range); if (Realistic) sc *= Vorrang(u, ws.W, t, d); if (forced == t) sc *= 100; if (sc > bs) { bs = sc; best = t.Id; } } ws.Target = best; } }
    }
    void UpdateMorale(Unit u, double dt) { Moral(u, dt); u.SuppAlt = u.Supp; }
    /// <summary>Infanterie «in Deckung», wie es auch die Einheitenkarte anzeigt: die Mehrheit liegt in Graben, Haus, Trichter, hinter Mauer oder Fahrzeug, und mehr als ein Drittel der Leute steht noch</summary>
    public bool InDeckung(Unit u) => Realistic && !u.Armored && !Men.IsCrew(u) && u.Men.Count > 0 && u.CoverRatio > 0.5 && u.State != US.Routed && u.Strength > u.Men.Count * 0.34;
    void Moral(Unit u, double dt)
    {
        if (Realistic && !u.Armored)
        {
            // Ein Trupp in fester Deckung lässt sich nicht festnageln: Er duckt sich und schiesst weiter. Erst wenn zwei Drittel ausgefallen sind, bricht auch er
            bool haelt = InDeckung(u);
            // Truppe im Feuer gewöhnt sich: jeder weitere Schreck zählt weniger, in Deckung nochmals; erst schwere Verluste oder Dauerfeuer halten sie nieder
            double zu = u.Supp - u.SuppAlt; if (zu > 0) u.Supp = u.SuppAlt + zu * (Men.IsCrew(u) ? 0.72 : 0.62) * (1 - 0.40 * Clamp(u.SuppAlt / Rules.Pinned, 0, 1)) * (1 - 0.15 * u.CoverRatio); if (haelt) u.Supp = Math.Min(u.Supp, 44); u.Supp = Math.Max(0, u.Supp - (Time - u.LastShotAt > 4 ? 8 : 2.4) * (Led(u) ? 1.5 : 1) * dt);
        }
        else u.Supp = Math.Max(0, u.Supp - (Time - u.LastShotAt > 5 ? 7 : 1.5) * (Led(u) ? 1.5 : 1) * dt); if (u.Armored) u.Supp = Math.Min(u.Supp, Rules.Routed - 1);
        if (u.State == US.Routed) { if (u.Supp < Rules.Rallied) { u.State = US.Ok; u.Path = new(); u.Order = OT.None; if (u.Side == Player) Log($"{u.Def.Short} hat sich wieder gesammelt.", u.Side); } return; }
        if (u.Supp >= Rules.Routed) { Shout(u, "retreat"); u.State = US.Routed; u.Order = OT.None; ClearExtras(u); var home = Heim(u); double dx = home.X - u.X, dy = home.Y - u.Y, l = Or(Hyp(dx, dy), 1); SetPath(u, u.X + dx / l * Math.Min(l, 350), u.Y + dy / l * Math.Min(l, 350)); if (u.Side == Player) Log($"{u.Def.Short} weicht zurück!", u.Side); return; }
        var ns = u.Supp >= Rules.Pinned - (Realistic && u.State == US.Pinned ? 6 : 0) ? US.Pinned : US.Ok; if (ns == US.Pinned && u.State == US.Ok) Shout(u, "cover"); u.State = ns;
    }
    void UpdateOrder(Unit u)
    {
        if (u.Order != OT.Attack || u.State == US.Routed) return; var t = Get(u.OrderTarget); if (t == null || t.Dead) { u.Order = OT.None; u.Path = new(); return; } double d = Hyp(t.X - u.X, t.Y - u.Y), range = 0; foreach (var w in u.Def.Weapons) if (!w.Indirect) range = Math.Max(range, w.Range);
        if (Realistic && Standwaffe(u, d)) { if (u.Path.Count > 0) { u.Path = new(); u.Moving = false; } return; }
        // reine Steilfeuerwaffen gehen auf ihre eigene Schussweite, statt in den Feind zu laufen
        if (Realistic && t.Armored && !u.Armored) { range = 0; foreach (var w in u.Def.Weapons) if (!w.Indirect && KindOf(w) != WK.Charge && w.Ap * 1.12 >= t.Def.ArmorSide) range = Math.Max(range, w.Range * 0.8); if (range == 0 && u.Men.Any(m => Men.Able(m) && AntiTank(m, u)) && !u.Indirect) range = 32; if (range == 0 && !u.Indirect) range = 140; }
        if (Realistic && range == 0 && u.Indirect && d <= u.MaxRange * 0.95) { u.Path = new(); return; }
        if (t.Visible[(int)u.Side] && d <= range * 0.9 && Los(u, t)) u.Path = new(); else if (Time >= u.RepathAt) { u.RepathAt = Time + 2; var p = t.Visible[(int)u.Side] ? new Pt(t.X, t.Y) : t.LastSeen[(int)u.Side]; if (p != null) SetPath(u, p); }
    }
    void UpdateThreat(Unit u)
    {
        Unit? best = null; double bd = 1200; foreach (var t in Units) { if (t.Side == u.Side || !t.Visible[(int)u.Side]) continue; double d = Hyp(t.X - u.X, t.Y - u.Y); if (d < bd) { bd = d; best = t; } }
        if (u.Order == OT.Fire) u.Threat = Math.Atan2(u.OrderY - u.Y, u.OrderX - u.X); else if (Realistic && u.Face is double f && !u.Moving && Time - u.LastShotAt > 5 && bd > 350) u.Threat = f; else if (best != null) u.Threat = Math.Atan2(best.Y - u.Y, best.X - u.X); else if (u.Moving) u.Threat = u.Heading;
    }

    // ------------------------------------------------------------ Bewegung

    static void Arrived(Unit u) { if (u.Path.Count == 0 && u.Order == OT.Move) u.Order = OT.None; }
    void Move(Unit u, double dt)
    {
        if (Collide.IsVehicle(u)) { MoveVehicle(u, dt); return; } if (Realistic && u.FollowId > 0 && FollowMove(u, dt)) return; if (Realistic && u.Def.Mobility == "towed" && MoveTowed(u, dt)) return; if (Realistic && u.Mounts.Count > 0 && UpdateMounts(u, dt)) { u.Moving = false; u.V = 0; return; } if (Men.IsCrew(u) && u.Def.Mobility == "towed") { MoveGun(u, dt); return; }
        if (u.Path.Count == 0) { u.Moving = false; u.V = 0; u.SetupLeft = Math.Max(0, u.SetupLeft - dt); return; } u.Moving = true; double bk = Realistic && u.Men.Count > 0 && u.Def.Mobility == "foot" ? Men.Hold(this, u) : 1; u.SetupLeft = u.Def.Setup; var p = u.Path[0]; double dx = p.X - u.X, dy = p.Y - u.Y, d = Hyp(dx, dy), v = u.Def.Speed * u.RunK * Math.Max(0.15, GameMap.Speed[u.Def.Mob][Map.TerrainAt(u.X, u.Y)]);
        if (u.State == US.Pinned) v *= 0.5; if (u.State == US.Routed) v *= 1.25; else if (u.Def.Mobility == "foot" && Time - u.LastShotAt < 5) v *= 0.75;
        // die Gruppe wartet auf ihre langsamsten Leute, statt den Anker allein vorauszuschicken
        if (Realistic && u.State != US.Routed && u.Men.Count > 0) { double lag = 0; int n = 0; foreach (var s in u.Men) if (Men.Able(s) && s.Rescue == 0) { lag += Hyp(s.X - u.X, s.Y - u.Y); n++; } if (n > 0 && lag / n > 22 + n * 2) v *= 0.45; if (u.State == US.Ok) v *= bk; }
        u.V = v; double st = v * dt; u.Heading = Math.Atan2(dy, dx); if (d <= st) { u.X = p.X; u.Y = p.Y; u.Path.RemoveAt(0); Arrived(u); } else { u.X += dx / d * st; u.Y += dy / d * st; }
    }

    /// <summary>Festgefahren: ein Stück zurück auf freien Boden, dann neu ansetzen</summary>
    void BackOff(Unit u, Body me)
    {
        Pt? best = null; double bs = 1e9; int k = u.Def.Mob; for (int i = 0; i < 24; i++) { double a = u.Heading + Math.PI + (i % 12 - 5.5) * 0.26, d = i < 12 ? 7 : 11, x = u.X + Math.Cos(a) * d, y = u.Y + Math.Sin(a) * d; if (!Nav!.Pass(k, x, y) || Collide.HousesNear(Map, x, y, me.R + 2).Any(h => Collide.HouseGap(Map.Houses[h], x, y, me.R + 0.6).g < 0)) continue; bool ok = !CollBodies.Any(b => b.Id != u.Id && Hyp(b.X - x, b.Y - y) < b.A + b.R + me.R + 0.5); double s = Math.Abs(i % 12 - 5.5) + (ok ? 0 : 20) + (i < 12 ? 0 : 1); if (s < bs) { bs = s; best = new Pt(x, y, true); } }
        if (best is not { } p || u.Path.Count == 0) return; var goal = u.Path[^1]; u.Path = Nav!.Find(k, p.X, p.Y, goal.X, goal.Y, u.Id); u.Path.Insert(0, p); u.HouseT = -4; u.YieldAt = Time + 6;
    }
    /// <summary>Stau auflösen: ein stehendes eigenes Fahrzeug macht Platz, bei zwei fahrenden weicht eines zur Seite aus und wartet</summary>
    void Yield(Unit u, Body me, Body who, double dir)
    {
        bool tow = who.Id >= World.TowId; var o = Get(tow ? who.Id - World.TowId : who.Id); if (o == null) return; if (tow || !Collide.IsVehicle(o) || o.Side != u.Side) { if (u.Path.Count == 0 || Time < u.YieldAt) return; o = u; } Unit y; if (o == u) y = u; else if (o.Path.Count == 0) { if (o.V > 0.3 || Time < o.ImmobUntil || Time < o.YieldAt) return; foreach (var ws in o.Weapons) if (ws.Target >= 0) return; y = o; } else { if (o.BlockedT < 0.8 && o.V > 0.4 || Time < o.YieldAt || Time < u.YieldAt) return; y = u.Id > o.Id ? u : o; if (Time < y.ImmobUntil) y = y == u ? o : u; if (Time < y.ImmobUntil) return; }
        var b = Collide.Of(y)!; int k = y.Def.Mob; Pt? best = null; double bs = 1e9; double hd = y.Heading; for (int i = 0; i < 24; i++) { double a = hd + i % 12 * Math.PI / 6, d = i < 12 ? 9 : 15, x = y.X + Math.Cos(a) * d, z = y.Y + Math.Sin(a) * d; if (!Nav!.Pass(k, x, z) || x < 8 || z < 8 || x > Map.Width - 8 || z > Map.Height - 8) continue; double s = d * 0.15 + Math.Abs(Math.Sin(a - hd)) * -1.5 + (Map.TerrainAt(x, z) == 3 ? 4 : 0); if (y != u) s += Math.Max(0, 7 - Math.Abs(-(x - u.X) * Math.Sin(dir) + (z - u.Y) * Math.Cos(dir))); bool ok = true; foreach (var c in CollBodies) { if (c.Id == y.Id) continue; double q = Hyp(c.X - x, c.Y - z) - c.A - c.R - b.R; if (q < 0.5) { ok = false; break; } if (q < 4) s += 1; if (Collide.PointGap(c, (x + y.X) / 2, (z + y.Y) / 2, b.R).g < 0) s += 4; } if (ok && s < bs) { bs = s; best = new Pt(x, z, true); } }
        u.DetourTry = Time + 2; y.HouseT = -5; if (best is not { } p) return; y.YieldAt = Time + 9; y.BlockedT = 0; if (y.Path.Count == 0) { y.Path = new List<Pt> { p }; } else { var goal = y.Path[^1]; y.Path = Nav!.Find(k, p.X, p.Y, goal.X, goal.Y, y.Id); y.Path.Insert(0, p); }
    }
    /// <summary>längstes Stück, das ein Fahrzeug am Stück rückwärts fährt (m)</summary>
    public const double RueckMax = 32;
    void MoveVehicle(Unit u, double dt)
    {
        var dr = u.Def.Drive; bool tracked = u.Def.Mobility == "track"; var sp = GameMap.Speed[u.Def.Mob]; int terr = Map.TerrainAt(u.X, u.Y); double tf = Math.Max(0.15, sp[terr] * Map.Schnee(u.X, u.Y, u.Def.Mob, terr)), vt = 0; double? turnWant = null; bool immob = Time < u.ImmobUntil;
        if (u.Path.Count > 0)
        {
            var p = u.Path[0]; double dx = p.X - u.X, dy = p.Y - u.Y, dist = Hyp(dx, dy), rest = dist; for (int i = 1; i < Math.Min(u.Path.Count, 6); i++) rest += Hyp(u.Path[i].X - u.Path[i - 1].X, u.Path[i].Y - u.Path[i - 1].Y); if (u.Path.Count > 6) rest += 200;
            if (u.Path.Count > 1 && Collide.HousesNear(Map, p.X, p.Y, 8).Any(k => Collide.HouseGap(Map.Houses[k], p.X, p.Y, 2).g < 0)) { u.Path.RemoveAt(0); return; }
            double toP = Math.Atan2(dy, dx); // rückwärts nur für kurze Stücke: aus dem Schussfeld heraus oder zum Rangieren. Danach wendet der Fahrer und fährt vorwärts weiter
            double weg = Math.Abs(AngleDiff(toP, u.Heading)); if (u.RueckWeg >= RueckMax) u.RueckAus = true; else if (u.RueckWeg < 8) u.RueckAus = false; /* ausgereizt: erst nach gut 20 m Vorwärtsfahrt wieder erlaubt, sonst pendelt das Fahrzeug an der Grenze hin und her */ bool wantRev = Realistic ? !u.RueckAus && (u.Reverse ? weg > 1.2 : weg > (u.Reversing ? 1.6 : 2.3) && (p.Detour ? dist : rest) < (u.Reversing ? 30 : 22)) : u.Reverse || weg > 2.3 && rest < 70; if (wantRev != u.Reversing && u.V < 0.3) u.Reversing = wantRev; bool modeOk = wantRev == u.Reversing; /* Wenden in Zügen: zurücksetzen und dabei weiter zum Ziel hin einschlagen */ bool zug = Realistic && Time < u.ZugBis, zugRev = !tracked || !u.ZugVor; if (zug) { if (u.V < 0.3) u.Reversing = zugRev; modeOk = u.Reversing == zugRev; } double want = zug && tracked ? u.Heading : u.Reversing && !zug ? toP + Math.PI : toP; turnWant = want; double diff = Math.Abs(AngleDiff(want, u.Heading)), vmax = u.Def.Speed * tf; if (Realistic && Time - u.FollowAt < 0.4) vmax = Math.Min(vmax, u.FollowFar > 14 ? 0.5 : u.FollowFar > 6 ? 1.1 : 1.75);
            if (u.Reversing) vmax *= tracked ? 0.32 : 0.4; if (u.State == US.Pinned) vmax *= 0.6; if (u.CmdrLost) vmax *= 0.85; vt = Math.Min(vmax, Math.Sqrt(2 * dr.Brake * 0.8 * Math.Max(0, rest - 1.5)));
            if (u.Path.Count > 1) { var q = u.Path[1]; double tn = Math.Abs(AngleDiff(Math.Atan2(q.Y - p.Y, q.X - p.X), want)), vc = vmax * Math.Max(0.25, 1 - tn / 1.7); vt = Math.Min(vt, Math.Sqrt(vc * vc + 2 * dr.Brake * 0.8 * Math.Max(0, dist - 5))); }
            if (tracked) vt = Math.Min(vt, vmax * Math.Max(0, 1 - Math.Max(0, diff - 0.35) / 0.7)); else vt = zug ? 1.5 : Math.Min(vt, Math.Max(Realistic ? 1.8 : 1.2, vmax * (1 - diff / 1.6))); if (zug && tracked) vt = Math.Min(vmax, 1.3); if (Time < u.HaltUntil || immob || !modeOk) vt = 0;
            double md = u.Reversing ? u.Heading + Math.PI : u.Heading, ahead = dx * Math.Cos(md) + dy * Math.Sin(md), reach = Math.Max(2.5, u.V * dt * 2); bool last = u.Path.Count == 1;
            if (Realistic && !tracked && diff > 0.7 && (zug || !u.Reversing) && Time >= u.HaltUntil && !immob && modeOk) { u.ZugSteht = u.V < 0.15 ? u.ZugSteht + dt : 0; if (u.ZugSteht > 0.9) { u.ZugSteht = 0; u.ZugBis = zug ? -1 : Time + 2.8; } } else u.ZugSteht = 0;
            if (!zug && (dist < reach || (ahead < 0 && dist < (last ? 4 : 10)) || (!tracked && dist < dr.Radius * 0.9 && diff > 1.1))) { u.Path.RemoveAt(0); Arrived(u); }
        }
        else
        {
            u.SetupLeft = Math.Max(0, u.SetupLeft - dt); if (tracked && u.V < 0.3) { Unit? t = null; foreach (var ws in u.Weapons) if (ws.Target >= 0) { t = Get(ws.Target); break; } t ??= HullGunTarget(u); if (t != null) { double zu = Math.Atan2(t.Y - u.Y, t.X - u.X); if (!Realistic || u.Def.Drive.Turret <= 0 || Math.Abs(AngleDiff(zu, u.Aim)) < 0.12 || Math.Abs(AngleDiff(zu, u.Heading)) > 1.9) turnWant = zu; /* erst schwenkt der Turm aufs Ziel, dann dreht der Fahrer die Wanne nach */ } else if (Realistic && u.Face is double f && Math.Abs(AngleDiff(f, u.Heading)) > 0.02) turnWant = f; }
        }
        // Radfahrzeuge drehen nicht auf der Stelle: der Fahrer rangiert langsam in die befohlene Blickrichtung
        bool rangiert = false; if (Realistic && !tracked && !u.Def.Werfer && !immob && u.Path.Count == 0 && u.V < 0.1 && u.Face is double rf && Math.Abs(AngleDiff(rf, u.Heading)) > 0.12) { turnWant = rf; rangiert = true; }
        // Raketenwerfer: der Fahrer rangiert, bis das Ziel vor dem Startgestell liegt
        if (u.Def.Werfer && u.Path.Count == 0 && u.V < 0.1 && !u.HoldFire && AimWant(u) is { } wz && Math.Atan2(wz.Y - u.Y, wz.X - u.X) is var wr && Math.Abs(AngleDiff(wr, u.Heading)) > HullArc * 0.8) turnWant = wr;
        /* ohne Turm richtet der Fahrer im Schiesshalt die Wanne aufs Ziel; sonst geht der Fahrbefehl vor. Früher galt das auch beim Wenden auf der Stelle, dann kam ein Sturmgeschütz mit Ziel vor sich nie vom Fleck */
        if (Realistic && u.Armored && dr.Turret == 0 && u.Path.Count > 0 && Time < u.HaltUntil) foreach (var ws in u.Weapons) if (ws.Target >= 0 && Get(ws.Target) is { } ht) { turnWant = Math.Atan2(ht.Y - u.Y, ht.X - u.X); break; }
        var me = Collide.Of(u);
        if (me != null && (vt > 0 || u.V > 0.05))
        {
            double dir = u.Reversing ? u.Heading + Math.PI : u.Heading, look = u.V * u.V / (2 * dr.Brake) + 5; if (Time >= u.LookAt || u.LookRev != u.Reversing) { u.LookAt = Time + 0.15; u.LookRev = u.Reversing; u.LookOdo = u.Odo; u.LookFa = Collide.FreeAhead(me, CollBodies, dir, look); u.LookHa = Collide.HouseAhead(me, Map, dir, look); }
            double moved = Math.Abs(u.Odo - u.LookOdo); var fa = u.LookFa; if (fa.who != null) { fa.free = Math.Max(0, fa.free - moved); if (Realistic && fa.free < 0.1 && Collide.Gap(me, fa.who).g < -0.3) { u.GhostId = fa.who.Id; u.GhostUntil = Time + 3; } if (Time < u.GhostUntil && fa.who.Id == u.GhostId) fa = (look, null); } var ha = u.LookHa; if (ha.k >= 0) { ha.free = Math.Max(0, ha.free - moved); vt = Math.Min(vt, Math.Max(1.2, Math.Sqrt(2 * dr.Brake * Math.Max(0, ha.free - 0.4)))); }
            if (u.Path.Count > 0)
            {
                double dNow = Hyp(u.Path[0].X - u.X, u.Path[0].Y - u.Y); if (dNow < u.ProgD - 1 || u.Path[0] != u.ProgP) { u.ProgD = dNow; u.ProgP = u.Path[0]; u.HouseT = 0; } else u.HouseT += dt;
                if (u.HouseT > 4 && Time >= u.RepathAt && Time >= u.ImmobUntil) { u.RepathAt = Time + 3; var goal = u.Path[^1]; if (Realistic) { bool same = Hyp(u.X - u.StuckX, u.Y - u.StuckY) < 3; u.StuckX = u.X; u.StuckY = u.Y; SetPath(u, goal); u.HouseT = 0; if (same) BackOff(u, me); } else if (u.HouseT > 9) { double bx = u.X - Math.Cos(dir) * 8, by = u.Y - Math.Sin(dir) * 8; SetPath(u, goal); u.Path.Insert(0, new Pt(bx, by)); u.HouseT = 0; } else SetPath(u, goal); u.ProgD = double.PositiveInfinity; }
            }
            if (fa.who != null)
            {
                vt = Math.Min(vt, Math.Sqrt(2 * dr.Brake * Math.Max(0, fa.free - 0.6))); var other = fa.who.Id >= 0 ? Get(fa.who.Id) : null; bool still = fa.who.Id < 0 || other == null || other.V < 0.5; u.BlockedT = Math.Max(0, u.BlockedT + (vt < 0.4 ? dt : -dt)); bool headOn = other != null && other.V > 0.5 && Math.Cos(AngleDiff(other.Reversing ? other.Heading + Math.PI : other.Heading, dir)) < -0.5; var goal = u.Path.Count > 0 ? u.Path[^1] : null;
                if (Realistic && u.BlockedT > 1.5 && Time >= u.DetourTry) Yield(u, me, fa.who, dir);
                if (goal != null && u.BlockedT > 2.5 && Hyp(goal.X - u.X, goal.Y - u.Y) < me.A + me.R + 22) { u.Path = new(); if (u.Order == OT.Move) u.Order = OT.None; u.BlockedT = 0; }
                else if (u.BlockedT > 6) { u.GhostId = fa.who.Id; u.GhostUntil = Time + 5; u.BlockedT = 0; }
                else if (u.Path.Count > 0 && !u.Path[0].Detour && u.BlockedT > (headOn ? 0.6 : still ? 2 : 4) && Time >= u.DetourTry)
                {
                    u.DetourTry = Time + 3; var o = fa.who; double off = me.R + o.R + Math.Max(o.A, me.A) * 0.6 + 2, past = o.A + o.R + me.A + me.R + 3, ca = Math.Cos(dir), sa = Math.Sin(dir);
                    foreach (int side in new[] { 1, -1 })
                    {
                        double rx = -sa * side, ry = ca * side; Pt p1 = new(o.X + rx * off - ca * (o.A * 0.5), o.Y + ry * off - sa * (o.A * 0.5), true), p2 = new(o.X + rx * off + ca * past, o.Y + ry * off + sa * past, true);
                        bool OkP(Pt p) => sp[Map.TerrainAt(p.X, p.Y)] > 0 && !CollBodies.Any(b => b.Id != u.Id && b.Id != o.Id && Hyp(b.X - p.X, b.Y - p.Y) < b.A + b.R + me.R) && !Collide.HousesNear(Map, p.X, p.Y, me.R + 3).Any(k => Collide.HouseGap(Map.Houses[k], p.X, p.Y, me.R + 1).g < 0);
                        if (OkP(p1) && OkP(p2)) { u.Reversing = false; u.Path.Insert(0, p2); u.Path.Insert(0, p1); break; }
                    }
                }
            }
            else u.BlockedT = Math.Max(0, u.BlockedT - dt);
            if (vt > 2 && Time >= u.MenAt)
            {
                u.MenAt = Time + 0.3; bool men = false; double cd = Math.Cos(dir), sd = Math.Sin(dir);
                foreach (var o in Units) { if (o.Dead || o == u || o.Men.Count == 0 || Realistic && o.Side != u.Side || Math.Abs(o.X - u.X) > 45 || Math.Abs(o.Y - u.Y) > 45) continue; foreach (var m in o.Men) { if (m.State != SS.Ok) continue; double ah = (m.X - u.X) * cd + (m.Y - u.Y) * sd; if (ah < 0 || ah > me.A + me.R + 8) continue; if (Collide.PointGap(me, m.X, m.Y, 0.5).g < 2.5) { men = true; break; } } if (men) break; }
                u.MenAhead = men;
            }
            if (u.MenAhead && vt > 2) vt = 2;
        }
        if (Realistic && vt > 0 && u.V > 0.2)
        {
            // Steigung: bergauf fehlt Leistung, bergab rollt es etwas schneller
            double h2 = u.Reversing ? u.Heading + Math.PI : u.Heading, grade = (GH(u.X + Math.Cos(h2) * 4, u.Y + Math.Sin(h2) * 4) - GH(u.X - Math.Cos(h2) * 2, u.Y - Math.Sin(h2) * 2)) / 6; vt *= Clamp(1 - grade * 2.6, 0.35, 1.12);
        }
        if (Realistic && u.Path.Count > 0)
        {
            // Gegenverkehr auf der Brücke: neben der Auffahrt warten, damit die anderen herunterkommen
            Pt? aside = null; double bw = Time < u.BridgeSkip ? 1e9 : BridgeWait(u.X, u.Y, u.Path, out aside); if (bw < 1e8) { u.BridgeT += dt; if (u.BridgeT > 50) { u.BridgeSkip = Time + 25; u.BridgeT = 0; } if (!u.Aside && aside != null && bw < 14) { u.Aside = true; u.Path.Insert(0, aside); u.AsideP = aside; } if (u.Path.Count == 0 || u.Path[0] != u.AsideP) { vt = Math.Min(vt, Math.Sqrt(2 * dr.Brake * 0.7 * bw)); u.HouseT = 0; u.BlockedT = 0; } } else if (u.Aside) { u.Aside = false; u.BridgeT = 0; if (u.Path.Count > 1 && u.Path[0] == u.AsideP) u.Path.RemoveAt(0); }
        }
        if (Realistic) { if (Time < u.Ram.Slow) vt = Math.Min(vt, 2.1); if (u.Ram.Kick > 0) { u.PitchV += 0.55 * (u.Reversing ? -1 : 1); u.Ram.Kick = 0; } }
        double accel = dr.Acc * (0.45 + 0.55 * tf), v0 = u.V; if (Realistic && u.Def.Speed > 3) { if (u.GearT > 0) { u.GearT -= dt; if (vt > u.V) vt = Math.Max(0, u.V - 0.25 * dt); } else { while (u.Gear > 0 && u.V < Gears[u.Gear - 1] - 0.7) u.Gear--; if (u.Gear < Gears.Length && u.V >= Gears[u.Gear] && vt > Gears[u.Gear] + 0.6) { u.Gear++; u.GearT = 0.45; } } } if (vt > u.V) u.V = Math.Min(vt, u.V + accel * dt); else u.V = Math.Max(vt, u.V - dr.Brake * dt); double a = (u.V - v0) / Math.Max(dt, 1e-3), rate = 0;
        if (turnWant is double tw)
        {
            double diff = AngleDiff(tw, u.Heading); rate = tracked ? dr.Pivot * (u.V < 1 ? 1 : 0.7) * (u.Def.Speed > 0 ? Math.Max(0.5, 1 - u.V / (u.Def.Speed * 2.5)) : 1) : u.Def.Werfer && u.Path.Count == 0 && u.V < 0.1 ? dr.Pivot : rangiert ? 0.17 : u.V / Math.Max(2, dr.Radius); if (tracked && u.Path.Count == 0 && u.V >= 0.3) rate = 0; if (immob) rate = 0; double turn = Math.Max(-rate * dt, Math.Min(rate * dt, diff)); u.Heading += turn; rate = turn / Math.Max(dt, 1e-3);
        }
        double step = u.V * dt; int sgn = u.Reversing ? -1 : 1; if (u.Path.Count == 0 && u.V < 0.05) { u.Reversing = false; u.RueckWeg = 0; u.RueckAus = false; u.ZugN = 0; u.DrehT = 0; if (Realistic && u.Side == Player && !S(u.Side).Ai) u.Reverse = false; }
        if (step > 0)
        {
            double nx = u.X + Math.Cos(u.Heading) * step * sgn, ny = u.Y + Math.Sin(u.Heading) * step * sgn, ox = u.X, oy = u.Y; if (sp[Map.TerrainAt(nx, ny)] > 0) { u.X = nx; u.Y = ny; if (Realistic) { double hl = (u.Def.Look.Len ?? 4.5) / 2, hw = (u.Def.Look.Wid ?? 2.2) / 2; if (Time >= u.Slip && !Meet(ref u.X, ref u.Y, ox, oy, u.Heading, hl, hl, hw, Tons(u.Def), tracked, u.Reversing, ref u.V, ref u.Jam, u.Ram, dt)) { step = 0; if (u.Ram.On) { u.HouseT = 0; u.PitchV += 0.05 * sgn; } if (u.Jam > 1.5 && u.HouseT < 4) { u.HouseT = 4.1; /* dreimal an derselben Ecke hängen geblieben: der Fahrer zirkelt daran vorbei */ if (Hyp(u.X - u.JamX, u.Y - u.JamY) > 8 || Time - u.JamAt > 60) { u.JamN = 0; u.JamX = u.X; u.JamY = u.Y; } u.JamAt = Time; if (++u.JamN >= 3) { u.JamN = 0; u.Slip = Time + 5; u.Jam = 0; } } } } }
            else { u.V = 0; if (u.Path.Count > 0 && !tracked) { var p = u.Path[0]; double dd = Or(Hyp(p.X - u.X, p.Y - u.Y), 1); u.X += (p.X - u.X) / dd * 0.8 * dt; u.Y += (p.Y - u.Y) / dd * 0.8 * dt; u.Heading += AngleDiff(Math.Atan2(p.Y - u.Y, p.X - u.X), u.Heading) * Math.Min(1, dt * 0.6); } }
            u.Odo += step * sgn; u.RueckWeg = u.Reversing ? u.RueckWeg + step : Math.Max(0, u.RueckWeg - step);
        }
        if (Realistic && step <= 0 && Math.Abs(rate) > 0.01) { double hl = (u.Def.Look.Len ?? 4.5) / 2, zv = 0, zj = 0; if (!Meet(ref u.X, ref u.Y, u.X, u.Y, u.Heading, hl, hl, (u.Def.Look.Wid ?? 2.2) / 2, Tons(u.Def), tracked, false, ref zv, ref zj, u.Ram, dt) && Time >= u.Slip)
            {
                u.Heading -= rate * dt; // Die Wanne stösst beim Drehen an: ein Stück zurück oder vor, dann weiterdrehen. Früher blieb das Fahrzeug hier für immer stehen
                if (tracked && u.Path.Count > 0 && Time >= u.ZugBis && (u.DrehT += dt) > 0.6) { u.DrehT = 0; u.ZugVor = !u.ZugVor; u.ZugBis = Time + 1.9; if (++u.ZugN >= 5) { u.ZugN = 0; u.Slip = Time + 5; } }
            }
            else if (rangiert) { /* in Zügen vor und zurück */ double zug = 0.9 * Math.Sin(Time * 1.4 + u.Id), qx = u.X + Math.Cos(u.Heading) * zug * dt, qy = u.Y + Math.Sin(u.Heading) * zug * dt; if (Nav!.Pass(3, qx, qy) && sp[Map.TerrainAt(qx, qy)] > 0) { u.X = qx; u.Y = qy; u.Odo += zug * dt; } } }
        if (Realistic) Map.Flow?.Rails(ref u.X, ref u.Y, ref u.Heading, (u.Def.Look.Len ?? 4.5) / 2, (u.Def.Look.Len ?? 4.5) / 2, (u.Def.Look.Wid ?? 2.2) / 2);
        u.Acc = a; u.Moving = (u.Path.Count > 0 && !immob) || u.V > 0.3; DeckStand(u, dt); if (u.Moving) u.SetupLeft = u.Def.Setup; if (tracked && !Realistic && u.V > 0.5 && (u.CrushAt -= dt) <= 0) { u.CrushAt = 0.3; CrushFences(u); }
        double rough = terr == 0 ? 1 : terr == 1 ? 1.6 : 0.3, bump = u.V > 0.5 ? Math.Sin(u.Odo * 1.3 + u.Id) * Math.Sin(u.Odo * 0.37) * 0.012 * rough : 0; Spring(u, a * sgn * 0.03 * dr.Sway + bump * dr.Sway, u.V * sgn * rate * 0.035 * dr.Sway, dt);
        if (u.Armored)
        {
            bool lmg = Realistic && LukenMg(u); if (Realistic && u.CmdrLost && u.Def.Open && u.Def.Crew > 1 && Time - u.HatchAt > 18) u.CmdrLost = false; bool close = Time - u.LastShotAt < (lmg ? 5 : 15); if (!close && Time - u.BtnAt > 1) { u.BtnAt = Time; foreach (var e in Units) { if (e.Side == u.Side || e.Armored || !e.Visible[(int)u.Side] || e.Lorry != null) continue; if (Hyp(e.X - u.X, e.Y - u.Y) < (lmg ? 60 : 150)) { close = true; break; } } u.InfClose = close; } else if (!close) close = u.InfClose; { bool open = !close && !u.CmdrLost; if (!Realistic || u.CmdrLost || open != u.Unbuttoned && Time - u.HatchAt > (open ? 7 : 1.5)) { if (open != u.Unbuttoned) u.HatchAt = Time; u.Unbuttoned = open; } }
        }
    }
    static readonly double[] Gears = { 1.6, 3.6, 6.2, 9.5 };
    static void Spring(Unit u, double pT, double rT, double dt)
    {
        const double w0 = 5.5, z = 0.32; int n = Math.Max(1, (int)Math.Ceiling(dt / 0.02)); double h = dt / n; for (int i = 0; i < n; i++) { u.PitchV += ((pT - u.Pitch) * w0 * w0 - 2 * z * w0 * u.PitchV) * h; u.Pitch += u.PitchV * h; u.RollV += ((rT - u.Roll) * w0 * w0 - 2 * z * w0 * u.RollV) * h; u.Roll += u.RollV * h; }
        u.Pitch = Math.Max(-0.08, Math.Min(0.08, u.Pitch)); u.Roll = Math.Max(-0.06, Math.Min(0.06, u.Roll));
    }
    /// <summary>Männer, die an Rädern und Holmen stehen</summary>
    public static int PushHands(Unit u) { int n = 0; for (int i = 0; i < u.Men.Count && i < 6; i++) { var m = u.Men[i]; if (m.State != SS.Ok || m.Riding || m.Prone) continue; var q = Men.PushSlot(u, i); if (Hyp(m.X - q.x, m.Y - q.y) < 1.2) n++; } return Math.Min(4, n); }
    /// <summary>Anteil der Schwenkgeschwindigkeit beim Umsetzen: ohne Männer an den Holmen bewegt sich nichts</summary>
    double TrailHands(Unit u) { if (!Realistic || u.Def.Mobility != "towed") return 1; int n = 0; foreach (var m in u.Men) if (m.State == SS.Ok && !m.Riding && m.Daze < Time && m.Dive < Time && Hyp(m.X - u.X, m.Y - u.Y) < 4) n++; return n == 0 || u.State == US.Pinned ? 0 : Math.Min(1, 0.25 + n * 0.25); }
    void MoveGun(Unit u, double dt)
    {
        var dr = u.Def.Drive;
        if (u.Path.Count == 0)
        {
            u.Pushing = false; if (u.Limbered) { u.Limbered = false; u.LimberLeft = dr.Limber ?? 0; u.SetupLeft = u.Def.Setup; u.Limbering = false; } u.Moving = false; u.V = 0; if (u.LimberLeft > 0) { u.LimberLeft = Math.Max(0, u.LimberLeft - dt); return; } u.SetupLeft = Math.Max(0, u.SetupLeft - dt);
            if (Realistic && u.Face is double f && !u.Shifting && AimWant(u) == null) { double df = AngleDiff(f, u.Heading), r = (dr.Shift ?? 0.2) * dt; if (Math.Abs(df) > 0.03) u.Heading += Math.Max(-r, Math.Min(r, df)); } return;
        }
        double rest = 0, px = u.X, py = u.Y; foreach (var q in u.Path) { rest += Hyp(q.X - px, q.Y - py); px = q.X; py = q.Y; }
        if (!Realistic && !u.Limbered && dr.Team != null && rest > 70) { if (u.LimberLeft <= 0 && !u.Moving) { u.LimberLeft = dr.Limber ?? 10; u.Limbering = true; } u.LimberLeft -= dt; u.Moving = false; u.SetupLeft = u.Def.Setup; if (u.LimberLeft > 0) return; u.LimberLeft = 0; u.Limbered = true; }
        double hands = 1; if (Realistic && u.Def.Mobility == "towed" && !u.Limbered)
        {
            int need = u.Def.Category == "at" ? 2 : 3, able = u.Men.Count(Men.Able); if (able < need) { u.Path = new(); u.Pushing = false; u.Moving = false; u.V = 0; if (u.Order == OT.Move) u.Order = OT.None; if (u.Side == Player) Log($"{u.Def.Short}: zu wenig Männer, um das Geschütz zu schieben.", u.Side); return; }
            u.Pushing = true; int at = PushHands(u); if (at < need || u.State == US.Pinned) { u.V = 0; u.Moving = false; u.SetupLeft = u.Def.Setup; return; } hands = Math.Min(1, at / 4.0);
        }
        u.Moving = true; u.SetupLeft = u.Def.Setup; var p = u.Path[0]; double dx = p.X - u.X, dy = p.Y - u.Y, d = Hyp(dx, dy); int terr = Map.TerrainAt(u.X, u.Y); double tf = Math.Max(0.15, GameMap.Speed[4][terr] * Map.Schnee(u.X, u.Y, 4, terr)), want = Math.Atan2(dy, dx), diff = AngleDiff(want, u.Heading), vt;
        if (u.Limbered) { vt = Math.Min((dr.TowSpeed ?? u.Def.Speed) * tf, Math.Sqrt(2 * 1.2 * Math.Max(0, rest - 1))); double rate = Math.Max(0.15, u.V / 6); u.Heading += Math.Max(-rate * dt, Math.Min(rate * dt, diff)); vt = Math.Min(vt, Math.Max(0.8, vt * (1 - Math.Abs(diff) / 1.6))); }
        else { vt = (dr.Push ?? 1) * hands * Math.Max(0.3, GameMap.Speed[0][terr]); if (u.State == US.Pinned) vt *= 0.3; double rate = (dr.Shift ?? 0.3) * 2; u.Heading += Math.Max(-rate * dt, Math.Min(rate * dt, diff)); if (Math.Abs(diff) > 0.6) vt *= 0.3; }
        if (vt > u.V) u.V = Math.Min(vt, u.V + 0.5 * dt); else u.V = Math.Max(vt, u.V - 1.5 * dt); double step = u.V * dt; if (d <= Math.Max(step, 1.5)) { u.Path.RemoveAt(0); Arrived(u); }
        double nx = u.X + Math.Cos(u.Heading) * step, ny = u.Y + Math.Sin(u.Heading) * step; if (GameMap.Speed[4][Map.TerrainAt(nx, ny)] > 0) { u.X = nx; u.Y = ny; } else { u.X += dx / Or(d, 1) * step * 0.5; u.Y += dy / Or(d, 1) * step * 0.5; } u.Odo += step;
    }

    // ------------------------------------------------------------ Richten und Feuern

    /// <summary>Richtpunkt eines Geschützes: ein bestimmter Mann der Gruppe, damit das Rohr dorthin zeigt, wohin geschossen wird</summary>
    Pt AimPoint(Unit u, Unit t)
    {
        if (t.Armored || t.Men.Count == 0) return new Pt(t.X, t.Y); Soldier? m = null; foreach (var s in t.Men) if (s.Id == u.AimMan && Men.Able(s)) { m = s; break; } if (m == null) { int n = t.Men.Count(Men.Able); if (n == 0) return new Pt(t.X, t.Y); int k = (int)(Rng.Next() * n); foreach (var s in t.Men) if (Men.Able(s) && k-- == 0) { m = s; break; } u.AimMan = m!.Id; } return new Pt(m.X, m.Y);
    }
    /// <summary>Neigung des schweren MG zum Ziel</summary>
    public double MgTilt(Unit u) { foreach (var ws in u.Weapons) if (Get(ws.Target) is { } t) { double d = Math.Max(5, Hyp(t.X - u.X, t.Y - u.Y)); return (GH(t.X, t.Y) + 0.8 - GH(u.X, u.Y) - 0.4) / d; } return 0.01; }
    public static bool GunLaid(Unit u) => u.Real && u.Def.Posts.Length > 0;
    Pt? AimWant(Unit u)
    {
        if (GunLaid(u)) foreach (var ws in u.Weapons) if (ws.Target >= 0 && !ws.W.Indirect && !ws.W.Squad && Get(ws.Target) is { } gt) return AimPoint(u, gt);
        foreach (var ws in u.Weapons) if (ws.Target >= 0 && !ws.W.Indirect && !(Realistic && ws.W.Own)) { var t = Get(ws.Target); if (t != null) return new Pt(t.X, t.Y); break; } if (u.Order == OT.Fire) return new Pt(u.OrderX, u.OrderY); if (u.Order == OT.Attack) { var a = Get(u.OrderTarget); if (Realistic && a != null && !Befohlen(u, a) && a.LastSeen[(int)u.Side] is { } ls) return ls; if (a != null) return new Pt(a.X, a.Y); } return u.AimPt;
    }
    /// <summary>Mitte des eigenen Schwenkbereichs einer Waffe</summary>
    static double MountDir(Unit u, Weapon w) => w.Sitz switch { "wheck" => u.Heading + Math.PI, "heck" => u.Aim + 2.36, "turmdach" => u.Aim, _ => u.Heading };
    /// <summary>am Luken-MG steht nur dann jemand, wenn die Luke offen ist; auf offenen Wagen immer</summary>
    public static bool Bemannt(Unit u, Weapon w) => !w.Dach || !u.CmdrLost && (u.Unbuttoned || u.Def.Open);
    static bool LukenMg(Unit u) { foreach (var w in u.Def.Weapons) if (w.Dach) return true; return false; }
    static bool InArc(Unit u, WeaponState ws, double x, double y) { double a = AngleDiff(Math.Atan2(y - u.Y, x - u.X), MountDir(u, ws.W)); return ws.W.Sitz == "turm2" ? a > -1.1 && a < 2.2 : Math.Abs(a) < ws.W.Arc; }
    /// <summary>Bug-, Heck- und Zweitturmwaffen richten unabhängig vom Hauptturm</summary>
    void AimMounts(Unit u, double dt)
    {
        foreach (var ws in u.Weapons) { if (!ws.W.Own) continue; double mid = MountDir(u, ws.W), want = mid; if (ws.Target >= 0 && Get(ws.Target) is { } t) want = Math.Atan2(t.Y - u.Y, t.X - u.X); double lo = ws.W.Sitz == "turm2" ? -1.2 : -ws.W.Arc, hi = ws.W.Sitz == "turm2" ? 2.3 : ws.W.Arc, off = AngleDiff(ws.Aim, mid), r = (ws.W.Sitz == "turm2" ? 0.5 : ws.W.Sitz == "erker" ? 0.25 : 1.3) * dt; off += Clamp(Clamp(AngleDiff(want, mid), lo, hi) - off, -r, r); ws.Aim = mid + Clamp(off, lo, hi); }
    }
    void UpdateAim(Unit u, double dt)
    {
        if (GunLaid(u) && !u.Moving && !u.Limbered && u.LimberLeft <= 0 && !Men.Manned(u, Time)) { u.Shifting = false; return; } if (u.LuftBis > Time) return;
        if (Realistic && u.Armored) AimMounts(u, dt);
        if (GunLaid(u) && u.Def.Look.Kind == "mg") { double w0 = u.Threat; if (!u.Moving && AimWant(u) is { } mp) w0 = Math.Atan2(mp.Y - u.Y, mp.X - u.X); double r0 = (u.Moving ? 3 : 0.8) * dt; u.Aim += Clamp(AngleDiff(w0, u.Aim), -r0, r0); return; }
        var dr = u.Def.Drive; bool gun = Men.IsCrew(u) && dr.Arc != null; if (!u.Armored && !gun) return; var p = AimWant(u); void TurnTo(double want, double rate) { u.Aim += Math.Max(-rate * dt, Math.Min(rate * dt, AngleDiff(want, u.Aim))); } double elWant = 0;
        if (p != null && u.Indirect) { double d = Hyp(p.X - u.X, p.Y - u.Y), v0 = dr.V0 ?? 450; elWant = u.Def.Look.Kind == "mortar" ? Math.PI / 2 - 0.5 * Math.Asin(Math.Min(1, 9.81 * d / (211 * 211))) : 0.5 * Math.Asin(Math.Min(1, 9.81 * d * 1.6 / (v0 * v0))); }
        if (u.Def.Werfer) u.AimEl += Clamp((u.Moving ? 0 : Math.Max(0.26, elWant)) - u.AimEl, -0.12 * dt, 0.12 * dt);
        // Ziel kurz verdeckt: der Turm bleibt noch 9 s in dieser Richtung stehen, statt sofort zurückzuschwenken
        if (u.Def.Deck > 0 && (u.Moving || u.DeckOk <= 0)) { if (u.Moving) TurnTo(u.Heading, dr.Turret * 1.5); return; }
        // Flammpanzer: steht niemand in Reichweite des Werfers, dreht der Turm sein Heck-MG auf die nächste Infanterie
        if (Realistic && p == null && u.Armored && dr.Turret > 0 && u.Def.Weapons.Length > 1 && KindOf(u.Def.Weapons[0]) == WK.Flame && u.Def.Weapons[1] is { Sitz: "heck" } hm) { Unit? n = null; double bd = hm.Range; foreach (var q in Units) { if (q.Side == u.Side || q.Dead || q.Armored || !q.Visible[(int)u.Side]) continue; double qd = Hyp(q.X - u.X, q.Y - u.Y); if (qd < bd) { bd = qd; n = q; } } if (n != null) { TurnTo(Math.Atan2(n.Y - u.Y, n.X - u.X) - 2.36, dr.Turret); return; } }
        if (Realistic && u.Armored && dr.Turret > 0) { if (p != null) u.AimSince = Time; else if (Time - u.AimSince < 9) return; }
        if (u.Armored) { if (dr.Turret > 0) TurnTo(p != null ? Math.Atan2(p.Y - u.Y, p.X - u.X) : u.Heading, dr.Turret); else if (Realistic) { double w0 = p != null ? AngleDiff(Math.Atan2(p.Y - u.Y, p.X - u.X), u.Heading) : 0, off = AngleDiff(u.Aim, u.Heading); if (Math.Abs(w0) > HullArc) w0 = p != null && Math.Abs(w0) < 1.2 ? Math.Sign(w0) * HullArc : 0; off += Clamp(w0 - off, -0.7 * dt, 0.7 * dt); u.Aim = u.Heading + Clamp(off, -HullArc, HullArc); } else u.Aim = u.Heading; return; }
        if (GunLaid(u) && p != null && !u.Indirect) { double d = Math.Max(5, Hyp(p.X - u.X, p.Y - u.Y)); elWant = Clamp((GH(p.X, p.Y) + 0.9 - GH(u.X, u.Y) - u.Def.GunH) / d + 0.5 * 9.81 * d / ((dr.V0 ?? 700) * (dr.V0 ?? 700)), -0.12, 0.35); u.AimEl += Clamp(elWant - u.AimEl, -0.2 * dt, 0.2 * dt); }
        if (GunLaid(u) && (u.Moving || u.Limbered || u.LimberLeft > 0)) { u.Shifting = false; if (u.Limbered) u.Aim = u.Heading; else TurnTo(u.Heading, 1.4); u.AimEl += (0 - u.AimEl) * Math.Min(1, dt); return; }
        if (u.Moving || u.Limbered || u.LimberLeft > 0) { u.Aim = u.Heading; u.Shifting = false; u.AimEl += (0 - u.AimEl) * Math.Min(1, dt * 0.5); return; }
        u.AimEl += Math.Max(-0.05 * dt, Math.Min(0.05 * dt, elWant - u.AimEl)); if (p == null) { u.Shifting = false; TurnTo(GunLaid(u) && dr.Arc >= 3 ? u.Threat : u.Heading, dr.Turret); return; }
        double wantA = Math.Atan2(p.Y - u.Y, p.X - u.X), rel = AngleDiff(wantA, u.Heading), arc = dr.Arc!.Value; if (arc < 3 && Math.Abs(rel) > arc * 0.95) { u.Shifting = true; double r = (dr.Shift ?? 0.2) * TrailHands(u); u.Heading += Math.Max(-r * dt, Math.Min(r * dt, rel)); u.SetupLeft = Math.Max(u.SetupLeft, Math.Min(4, u.Def.Setup * 0.4)); } else u.Shifting = false;
        TurnTo(u.Heading + Math.Max(-arc, Math.Min(arc, AngleDiff(wantA, u.Heading))), dr.Turret);
    }
    public bool AimedAt(Unit u, double x, double y) { if (GunLaid(u) && u.Def.Look.Kind == "mg") return !u.Moving && Math.Abs(AngleDiff(Math.Atan2(y - u.Y, x - u.X), u.Aim)) < 0.05; var dr = u.Def.Drive; bool gun = Men.IsCrew(u) && dr.Arc != null; if (!u.Armored && !gun) return true; if (gun && (u.Shifting || u.Limbered || u.LimberLeft > 0)) return false; return Math.Abs(AngleDiff(Math.Atan2(y - u.Y, x - u.X), u.Aim)) < (u.Armored && dr.Turret == 0 && !Realistic ? 0.3 : 0.05); }
    /// <summary>Schwenkbereich einer Bugwaffe (TKS: rund 24 Grad je Seite)</summary>
    public const double HullArc = 0.42;
    /// <summary>Kanone im Bug, während der Turm nur MG trägt oder nichts ausrichtet: die Wanne dreht sich zum Panzer, den sie durchschlagen kann (M11, Char B1)</summary>
    Unit? HullGunTarget(Unit u)
    {
        if (!Realistic) return null; Weapon? g = null; foreach (var w in u.Def.Weapons) if (w.Sitz == "bug" && w.Ap >= 20) g = w; if (g == null) return null; Unit? best = null; double bd = g.Range;
        foreach (var t in Units) { if (t.Side == u.Side || t.Dead || !t.Armored || !t.Visible[(int)u.Side]) continue; double d = Hyp(t.X - u.X, t.Y - u.Y); if (d < bd && Lohnt(g, u, t, d) > 0 && Los(u, t)) { bd = d; best = t; } } return best;
    }
    void FireVehicle(Unit u, double dt)
    {
        if (u.State == US.Routed) return;
        foreach (var ws in u.Weapons)
        {
            if (Realistic) { FireR(u, ws, null, dt); continue; }
            ws.Cooldown -= dt; if (ws.Cooldown > 0 || ws.Ammo <= 0 || u.SetupLeft > 0) continue;
            if (ws.W.Indirect) { if (u.Moving) continue; var p = IndirectTarget(u, ws.W); if (p == null) continue; u.AimPt = p; if (!AimedAt(u, p.X, p.Y)) continue; ShootIndirect(u, ws, p); }
            else
            {
                if (ws.Target < 0) continue; bool forced = u.Order == OT.Attack && u.OrderTarget == ws.Target; if (u.HoldFire && !forced) continue; var t = Get(ws.Target); if (t == null || t.Dead || !AimedAt(u, t.X, t.Y)) continue; bool main = ws.W.Ap >= 20 || ws.W.He >= 0.4;
                if (main && u.Moving && (u.Side != Player || u.Order == OT.Attack)) { if (Time >= u.NextHalt) { u.HaltUntil = Time + 3.5; u.NextHalt = Time + 11; } if (Time < u.HaltUntil && u.V > 0.4) continue; } ShootDirect(u, ws, t, u.X, u.Y, 1, u.Moving);
            }
            ws.Cooldown = 60 / ws.W.Rof * Rng.Range(0.8, 1.2);
        }
    }
    public Pt? IndirectTarget(Unit u, Weapon w)
    {
        if (u.Order == OT.Fire) { double d = Hyp(u.OrderX - u.X, u.OrderY - u.Y); return d <= w.Range && d >= w.MinRange ? new Pt(u.OrderX, u.OrderY) : null; } if (u.HoldFire && u.Order != OT.Attack) return null; Unit? best = null; double bs = 0;
        // Angriffsbefehl: nur das befohlene Ziel, auch an der zuletzt gesehenen Stelle
        if (Realistic && u.Order == OT.Attack && Get(u.OrderTarget) is { Dead: false } bz) { var q = bz.Visible[(int)u.Side] ? new Pt(bz.X, bz.Y) : Befohlen(u, bz) ? bz.LastSeen[(int)u.Side] : null; if (q == null) return null; double d = Hyp(q.X - u.X, q.Y - u.Y); return d <= w.Range && d >= w.MinRange ? q : null; }
        foreach (var t in MitWagen()) { if (t.Side == u.Side || t.Dead || !t.Visible[(int)u.Side]) continue; double d = Hyp(t.X - u.X, t.Y - u.Y); if (d > w.Range || d < w.MinRange) continue; double sc = t.Armored ? 0.2 : IstWagen(t) ? 0.5 : 1; if (!t.Moving) sc *= 1.5; if (u.Order == OT.Attack && u.OrderTarget == t.Id) sc *= 100; sc /= 0.5 + d / w.Range; if (sc > bs) { bs = sc; best = t; } }
        return best != null ? new Pt(best.X, best.Y) : null;
    }
    public void ShootDirect(Unit u, WeaponState ws, Unit t, double ox, double oy, double share, bool moving)
    { By = Realistic ? u : null; if (Realistic && t.Armored) t.HitBy = u;
        var w = ws.W; double d = Hyp(t.X - ox, t.Y - oy), acc = w.Acc * (1 - 0.55 * d / w.Range); bool big = w.He >= 1 || w.Ap >= 30; if (big) { ws.Streak = ws.LastT == t.Id && !moving ? Math.Min(3, ws.Streak + 1) : 0; ws.LastT = t.Id; acc *= 1 + 0.18 * ws.Streak; }
        if (u.Armored && u.CmdrLost) acc *= 0.85; if (moving) acc *= u.Armored ? 0.5 : 0.35; acc *= 1 - u.Supp / 160; if (t.Def.Stealth < 0.5) acc *= 0.85; u.LastFired = Time;
        if (u.Def.Mobility == "towed" && share >= 1) Smokes.Add(new Smoke { X = u.X + Math.Cos(u.Aim) * 4, Y = u.Y + Math.Sin(u.Aim) * 4, R = 3.5, T0 = Time, Dur = 4, Dens = 0.08, Kind = "dust" }); t.LastShotAt = Time; ws.Ammo -= 1;
        if (t.Armored)
        {
            acc *= Math.Sqrt(GameMap.CoverHit[Map.TerrainAt(t.X, t.Y)]); if (t.Moving) acc *= 0.8; bool hit = Rng.Next() < acc; AddFx(new Fx { Kind = "tracer", X0 = ox, Y0 = oy, X1 = t.X + Rng.Range(-4, 4), Y1 = t.Y + Rng.Range(-4, 4), T0 = Time, Dur = big ? 0.25 : 0.12, R = big ? 2 : 1, Hit = hit, Side = u.Side, UnitId = u.Id }); if (!hit) return;
            bool through = w.Ap * (1 - 0.35 * d / w.Range) >= FacingArmor(ox, oy, t); if (through) { t.Strength -= w.Dmg; t.Supp += 20; if (big) AddFx(new Fx { Kind = "boom", X0 = t.X, Y0 = t.Y, X1 = t.X, Y1 = t.Y, T0 = Time, Dur = 0.5, R = 8, Hit = true, Side = u.Side }); } else t.Supp += big ? 6 : 0.5;
            if (big && t.Strength > 0.01 && Time >= t.ImmobUntil && Rng.Next() < (through ? 0.22 : 0.07)) { t.ImmobUntil = Time + Rng.Range(40, 75); t.Path = new(); if (t.Side == Player) Log($"{t.Def.Short}: {(t.Def.Mobility == "track" ? "Kette getroffen" : "Fahrwerk beschädigt")}, Reparatur läuft.", t.Side); }
            if (!big && t.Unbuttoned && !t.CmdrLost && Rng.Next() < 0.05) { t.CmdrLost = true; t.Unbuttoned = false; if (t.Side == Player) Log($"{t.Def.Short}: Kommandant ausgefallen.", t.Side); } if (t.Strength <= 0.01 && !t.Dead) u.Kills++; return;
        }
        if (IstWagen(t)) { if (Rng.Next() < acc * 1.5) HurtTow(t, big ? 60 : 18); return; } // Flammen und geworfene Ladungen
        var r = Men.ShootSoft(this, ox, oy, u.Side, t, w, acc, share); AddFx(new Fx { Kind = "tracer", X0 = ox, Y0 = oy, X1 = r.x + Rng.Range(-2, 2), Y1 = r.y + Rng.Range(-2, 2), T0 = Time, Dur = big ? 0.25 : 0.12, R = big ? 2 : 1, Hit = r.hit, Side = u.Side, UnitId = u.Id });
        if (w.Aoe > 0) AddFx(new Fx { Kind = "boom", X0 = r.x, Y0 = r.y, X1 = r.x, Y1 = r.y, T0 = Time, Dur = 0.4, R = w.Aoe, Hit = true, Side = u.Side }); if (w.Aoe >= 10) { AddCrater(r.x, r.y, 0.8 + w.Aoe * 0.08, Time); AddSmoke(r.x, r.y, "dust", w.Aoe * 0.4); DamageHouses(r.x, r.y, w.Aoe); } else if (big && !w.Squad) DamageHouses(r.x, r.y, Math.Max(w.Aoe, 5)); if (t.Strength <= 0 && !t.Dead) u.Kills++;
    }
    public void ShootIndirect(Unit u, WeaponState ws, Pt p)
    {
        var w = ws.W; double d = Hyp(p.X - u.X, p.Y - u.Y), disp = 8 + 0.02 * d, ix = p.X + Rng.Gauss() * disp, iy = p.Y + Rng.Gauss() * disp, aoe = Or(w.Aoe, 10); ws.Ammo -= 1; u.LastFired = Time; AddFx(new Fx { Kind = "muzzle", X0 = u.X, Y0 = u.Y, X1 = ix, Y1 = iy, T0 = Time, Dur = 0.3, R = 4, Side = u.Side, UnitId = u.Id });
        if (u.Def.Mobility == "towed") Smokes.Add(new Smoke { X = u.X + Math.Cos(u.Aim) * 6, Y = u.Y + Math.Sin(u.Aim) * 6, R = 5, T0 = Time, Dur = 5, Dens = 0.12, Kind = "dust" }); double ti = Time + Math.Min(3, d / 600); AddFx(new Fx { Kind = "boom", X0 = ix, Y0 = iy, X1 = ix, Y1 = iy, T0 = ti, Dur = 0.7, R = aoe, Hit = true, Side = u.Side });
        AddCrater(ix, iy, 0.8 + aoe * 0.08, ti); if (aoe >= 10) Smokes.Add(new Smoke { X = ix, Y = iy, R = aoe * 0.45, T0 = ti, Dur = 9, Dens = 0.35, Kind = "dust" }); DamageHouses(ix, iy, aoe); if (ws.Ammo == 0 && u.Side == Player) Log($"{u.Def.Short}: keine Munition mehr.", u.Side);
        foreach (var t in Units) { if (t.Side == u.Side || t.Dead || !t.Armored) continue; double dd = Hyp(t.X - ix, t.Y - iy); if (dd > aoe * 3) continue; t.LastShotAt = Time; if (dd < aoe * 0.25 && w.Ap >= t.Def.ArmorTop) t.Strength -= w.Dmg; t.Supp += w.Supp * 0.3 * (1 - dd / (3 * aoe)); if (t.Strength <= 0.01 && !t.Dead) u.Kills++; }
        Men.Blast(this, ix, iy, w, u.Side);
    }
}
