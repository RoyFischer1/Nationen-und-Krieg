using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Aufsitzen, Geschütze anhängen, Absitzen; dazu Führungs-, Funk- und Beobachtungsfahrzeuge.
/// Eine verladene Einheit ist nicht mehr in World.Units, sondern in der Liste Load ihres Fahrzeugs: Sie schiesst nicht, wird nicht einzeln getroffen und fährt mit.
/// </summary>
public partial class World
{
    /// <summary>Zeitraum: bestimmt, welche Fahrzeuge es gibt</summary>
    public int Year => Map.Opt.Year; public static string PeriodName(int y) => y switch { 1940 => "Frankreich, Juni 1940", 1941 => "Herbst 1941", 1942 => "Sommer 1942", _ => "Polen, September 1939" };
    public static bool Carries(UnitDef d) => d.Seats > 0 || d.Hitch > 0;
    static int Able(Unit u) => u.Men.Count(Men.Able);
    public static int SeatsLeft(Unit c) => c.Def.Seats - c.Load.Where(q => q.Def.Mobility != "towed").Sum(Able);
    /// <summary>warum diese Einheit nicht mitfahren kann; null = geht</summary>
    public string? CannotMount(Unit u, Unit c)
    {
        if (!Realistic || u == c || u.Side != c.Side || u.Armored || u.Lorry != null || c.Lorry != null || c.Dead || !Carries(c.Def)) return "kein Transportfahrzeug"; if (u.State == US.Routed) return "weicht zurück";
        if (u.Def.Mobility == "towed") return c.Def.Hitch < u.Def.Tons ? c.Def.Hitch > 0 ? "zu schwer für dieses Zugmittel" : "keine Anhängekupplung" : c.Load.Any(q => q.Def.Mobility == "towed") ? "es hängt schon ein Geschütz an" : null;
        if (u.Def.Mobility != "foot") return "kann nicht verladen werden"; int n = Able(u); return n == 0 ? "niemand einsatzfähig" : n > SeatsLeft(c) ? $"nur {SeatsLeft(c)} Plätze frei" : null;
    }
    public int OrderMount(IEnumerable<Unit> units, Unit c)
    {
        int n = 0; foreach (var u in units.OrderBy(u => Hyp(u.X - c.X, u.Y - c.Y)).ToList()) { if (CannotMount(u, c) != null) continue; if (u.Def.Mobility == "foot" && Units.Where(o => o.MountId == c.Id && o != u && o.Def.Mobility == "foot").Sum(Able) + Able(u) > SeatsLeft(c)) continue; ClearExtras(u); u.Dig = null; u.Order = OT.None; u.Path = new(); u.MountId = c.Id; u.MountT = 0; u.MountAt = -9; n++; } return n;
    }
    public int OrderUnload(IEnumerable<Unit> units) { int n = 0; foreach (var c in units) if (c.Load.Count > 0) { c.Unloading = true; c.Path = new(); c.Order = OT.None; n++; } return n; }

    void UpdateTransport(double dt)
    {
        if (!Realistic) return;
        for (int i = Units.Count - 1; i >= 0; i--)
        {
            if (i >= Units.Count) continue; var u = Units[i]; if (u.Unloading && u.V < 0.25) { Unload(u, false); continue; } foreach (var q in u.Load) { q.X = q.PX = u.X; q.Y = q.PY = u.Y; q.Heading = q.PH = u.Heading; q.Supp = Math.Max(0, q.Supp - 5 * dt); }
            if (u.MountId == 0) { u.Einsteigt = false; continue; } var c = Get(u.MountId); if (c == null || c.Dead || u.Dead || CannotMount(u, c) != null || u.Order is OT.Move or OT.Attack or OT.Fire) { if (c is { Dead: false }) Aussteigen(u, c); u.MountId = 0; u.Einsteigt = false; continue; }
            bool gun = u.Def.Mobility == "towed"; double d = Hyp(c.X - u.X, c.Y - u.Y), reach = gun ? 13 : 8 + (c.Def.Look.Len ?? 4) / 2; if (gun ? d <= reach : d < 45) c.HaltUntil = Math.Max(c.HaltUntil, Time + 0.4);
            if (gun && c.Path.Count == 0 && c.V < 0.2 && d > reach) { if (Time - c.MountAt > 4) { c.MountAt = Time; OrderMove(new[] { c }, u.X - Math.Cos(u.Heading) * 9, u.Y - Math.Sin(u.Heading) * 9); } continue; }
            if (d > reach && !u.Einsteigt) { u.MountT = 0; if (!gun && Time - u.MountAt > 1.5) { u.MountAt = Time; if (u.Path.Count == 0 || Hyp(u.Path[^1].X - c.X, u.Path[^1].Y - c.Y) > 6) { SetPath(u, c.X - Math.Cos(c.Heading) * 3.5, c.Y - Math.Sin(c.Heading) * 3.5); u.Order = OT.None; } } continue; }
            u.Path = new(); if (c.V > 0.3) continue; u.MountT += dt; u.Einsteigt = u.MountT > (gun ? 3.5 : 0.2); if (u.MountT < (gun ? 7 : 0.5) || !AlleDrin(u, c)) continue; Stow(u, c);
        }
    }
    void Stow(Unit u, Unit c)
    {
        foreach (var s in u.Men) if (Men.Able(s) && s.Wagen != c.Id) { s.Platz = FreierPlatz(c); s.Wagen = c.Id; }
        foreach (var s in u.Men) { s.Riding = Men.Able(s); s.ClimbDur = 0; } u.Einsteigt = false; u.MountId = 0; u.Path = new(); u.Moving = false; u.V = 0; u.FollowId = 0; u.Limbered = u.Limbering = u.Pushing = false; foreach (var s in u.Men) { Men.Free(this, s); s.Moving = false; } Units.Remove(u); byId.Remove(u.Id); c.Load.Add(u); if (u.Tow is { Dead: false } alt) { /* das eigene Zugmittel wird nicht gebraucht und fährt ab */ Huelle(u, alt); u.Tow = null; if (!VonHand(u) || S(u.Side).Ai) InitTransport(u); }
        if (c.Side == Player) Log(u.Def.Mobility == "towed" ? $"{u.Def.Short} hängt an: {c.Def.Short}" : $"{u.Def.Short} aufgesessen: {c.Def.Short}", c.Side);
    }
    /// <summary>absitzen hinter dem Fahrzeug, bei Beschuss von vorn also gedeckt</summary>
    void Unload(Unit c, bool wrecked)
    {
        c.Unloading = false; int k = 0; double len = (c.Def.Look.Len ?? 4.5) / 2; foreach (var u in c.Load.ToList())
        {
            bool gun = u.Def.Mobility == "towed"; double back = gun ? len + 5 : len + 3.5 + k * 3, x = c.X, y = c.Y; for (int t = 0; t < 8; t++) { double a = c.Heading + Math.PI + (t % 2 == 0 ? 1 : -1) * ((t + 1) / 2) * 0.7; x = c.X + Math.Cos(a) * back; y = c.Y + Math.Sin(a) * back; if (x > 4 && y > 4 && x < Map.Width - 4 && y < Map.Height - 4 && GameMap.Speed[0][Map.TerrainAt(x, y)] > 0 && Collide.HousesNear(Map, x, y, 2).All(h => Collide.HouseGap(Map.Houses[h], x, y, 1).g > 0)) break; }
            u.X = u.PX = x; u.Y = u.PY = y; u.Heading = u.PH = u.Threat = u.Aim = u.PAim = c.Heading; u.Face = c.Heading; u.V = 0; u.Path = new(); u.Order = OT.None; u.SetupLeft = u.Def.Setup; Units.Add(u); byId[u.Id] = u; Men.Place(this, u); foreach (var s in u.Men) { s.PX = s.X; s.PY = s.Y; s.Riding = false; s.Prone = false; if (wrecked) s.Wagen = 0; else if (s.Wagen == c.Id) s.Riding = true; } if (!wrecked) Aussteigen(u, c);
            if (u.Tow != null) { u.Limbered = false; u.LimberLeft = 0; ParkTow(u); } if (wrecked) { u.Supp = 65; foreach (var s in u.Men.ToList()) if (Men.Able(s) && Rng.Next() < (c.Def.ArmorFront > 2 ? 0.3 : 0.4)) Casualty(u, s); } k++;
        }
        if (c.Load.Count > 0 && c.Side == Player && !wrecked) Log($"{c.Def.Short}: abgesessen.", c.Side); c.Load.Clear();
    }
    /// <summary>Durchschlag in ein besetztes Fahrzeug trifft auch Mitfahrer</summary>
    void HurtLoad(Unit c, bool big) { foreach (var u in c.Load) foreach (var s in u.Men) if (Men.Able(s) && Rng.Next() < (big ? 0.12 : 0.02)) { s.X = c.X; s.Y = c.Y; Casualty(u, s); } }

    // ------------------------------------------------------------ Führung, Funk, Beobachtung

    readonly double[] ledAt = new double[2]; readonly List<(double x, double y)>[] leaders = { new(), new() };
    /// <summary>Führungsfahrzeug in der Nähe: Truppe fängt sich schneller</summary>
    public bool Led(Unit u) { if (!Realistic) return false; int i = (int)u.Side; if (Time - ledAt[i] > 1 || Time < ledAt[i]) { ledAt[i] = Time; leaders[i].Clear(); foreach (var o in Units) if (o.Side == u.Side && o.Def.Command && !o.Dead) leaders[i].Add((o.X, o.Y)); } foreach (var (x, y) in leaders[i]) if (Hyp(x - u.X, y - u.Y) < 220) return true; return false; }
    /// <summary>Streuung des Steilfeuers: ein Beobachter mit Sicht auf das Ziel halbiert sie, ein Funkwagen senkt sie um ein Viertel</summary>
    public double SpotK(Nation side, Pt p) { if (!Realistic) return 1; double k = 1; foreach (var o in Units) { if (o.Side != side || o.Dead || !o.Def.Observer && !o.Def.Radio) continue; double d = Hyp(o.X - p.X, o.Y - p.Y); if (d > o.Def.Vision * 1.15) continue; double q = o.Def.Observer ? 0.5 : 0.75; if (q < k && Clear(o.X, o.Y, p.X, p.Y, -1, -1, Eye(o), 0.8)) k = q; } return k; }
}
