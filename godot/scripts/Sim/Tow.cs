using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

public enum TS { Parked, Leaving, Coming, Ready, Hooked }
/// <summary>Zugmittel eines Geschützes: Lastwagen oder Protze mit Gespann. Eigenes Fahrzeug, bleibt immer auf der Karte.</summary>
public class Tow
{
    public readonly Ram Ram = new(); public double BridgeT, BridgeSkip = -1, Jam, X, Y, H, V, Odo, Steer, PX, PY, PH, Hp = 100, BlockT, StuckT, Slip; public bool Truck, Dead; /** setzt rückwärts ans Geschütz zurück, seit wann */ public bool Back; public double BackT; /** Abzug ohne Geschütz: eigenes Modell, frühere Einheit, Abfahrtszeit */ public string? Modell; /** steuerbare Hülle beim Spieler; zulässige Last in t */ public Unit? Huelle; public double Kann; public int VonId, Versuche; public bool VonBegleiter; public double LosAt; /** Begleitwagen: fährt der Spur nach; S2 = Weg entlang der Spur */ public bool Second; public double SX, SY, SH, SPX, SPY, SPH, S2 = -1; public readonly List<(double s, double x, double y)> Spur = new(); public int Pairs; public TS State; public List<Pt> Path = new();
    /// <summary>Haken hinter dem Bezugspunkt; halbe Länge und Breite für Stösse und Treffer</summary>
    public double LkwHinten = 3.15, LkwVorn = 3.0; public double Rear => Truck ? LkwHinten : 0.95; public double Front => Truck ? LkwVorn : 2.2 + Pairs * 2.9; public double Half => (Rear + Front) / 2; public double Mid => (Front - Rear) / 2; public double Wide => Truck ? 1.1 : 0.95;
    public Body Body(int id) => new() { Id = World.TowId + id, X = X + Math.Cos(H) * Mid, Y = Y + Math.Sin(H) * Mid, Heading = H, A = Math.Max(0.1, Half - Wide), R = Wide, M = 3, V = V };
}
/// <summary>Reittier oder Krad: wird beim Absitzen abgestellt und muss wieder erreicht werden</summary>
public class Mount { public double X, Y, H, V, Odo, PX, PY, PH; public bool Bike, Dead; public Soldier?[] Seat = Array.Empty<Soldier?>(); }

public partial class World
{
    static double TrailOf(Unit u) => u.Def.GunTl > 0 ? u.Def.GunTl : u.Def.Look.Kind switch { "howitzer" => 4.0, "fieldgun" => 2.9, _ => 2.3 };

    /// <summary>vom Geschütz bis zur Öse am Haken</summary>
    static double ZugLaenge(Unit u) => TrailOf(u) + Zugmittel.Deichsel(u.Def);

    public void InitTransport(Unit u)
    {
        if (!Realistic) return; if (u.Def.Mobility == "towed" && u.Def.Drive.Team is { } tm) { bool mot = Zugmittel.Motor(u.Def, Map.Opt.Ort); u.Tow = new Tow { Truck = mot, Pairs = mot ? 0 : tm == "horse6" ? 3 : tm == "horse2" ? 1 : 0 }; (u.Tow.LkwHinten, u.Tow.LkwVorn) = Zugmittel.Masse(Zugmittel.Name(u.Def, u.Side == Nation.DE, Year)); u.Tow.Second = u.Tow.Truck && u.Def.Strength > (u.Def.Country switch { Country.UK => 5, Country.FR => u.Def.Tons > 2 ? 10 : 7, Country.IT => u.Def.Tons > 2 ? 9 : 7, Country.SU => u.Def.Tons > 1.3 ? 10 : 6, Country.US => u.Def.Tons > 1.0 ? 12 : 6, Country.DE => u.Def.Tons > 4 ? 12 : 8, _ => 10 }); ParkTow(u); NeuerWagen(u); }
        bool bike = u.Def.Look.Kind == "moto"; if (u.Def.Mobility == "horse" || bike) { int cap = bike && u.Def.Model is not ("uk_moto" or "it_moto" or "us_moto") ? 3 : 1, n = (u.Men.Count + cap - 1) / cap; for (int i = 0; i < n; i++) u.Mounts.Add(new Mount { Bike = bike, Seat = new Soldier?[cap] }); SeatAll(u); }
    }
    /// <summary>in der Aufstellung sofort hinter das Geschütz stellen</summary>
    public void ParkTow(Unit u) { var t = u.Tow; if (t == null) return; var p = ParkSpot(u); t.X = t.PX = p.X; t.Y = t.PY = p.Y; t.H = t.PH = u.Heading + (t.Truck && !t.Second ? Math.PI : 0); /* Wagen stehen mit der Nase nach hinten: so setzen sie nur noch ans Geschütz zurück */ t.V = 0; t.State = TS.Parked; t.Back = false; t.Path.Clear(); if (t.Second) { t.Spur.Clear(); double c = Math.Cos(t.H), s = Math.Sin(t.H), b = t.Rear + 4.6; t.Spur.Add((t.Odo - b - 1, t.X - c * (b + 1), t.Y - s * (b + 1))); t.Spur.Add((t.Odo, t.X, t.Y)); t.S2 = t.Odo - b; t.SX = t.SPX = t.X - c * b; t.SY = t.SPY = t.Y - s * b; t.SH = t.SPH = t.H; } }
    /// <summary>Begleitwagen auf der Spur nachziehen; hinter einem angehängten Geschütz mit mehr Abstand</summary>
    public void TrailSecond(Unit u, double dt)
    {
        var t = u.Tow!; t.SPX = t.SX; t.SPY = t.SY; t.SPH = t.SH; if (t.Spur.Count == 0 || Hyp(t.Spur[^1].x - t.X, t.Spur[^1].y - t.Y) > 0.6) { t.Spur.Add((t.Odo, t.X, t.Y)); if (t.Spur.Count > 90) t.Spur.RemoveAt(0); }
        double gap = t.Rear + 5.2 + (u.Limbered ? ZugLaenge(u) + 1.5 : 0), want = t.Odo - gap; if (want <= t.S2) return; double v = Math.Min(Math.Max(1.2, t.V * 1.25), (want - t.S2) / 0.5); t.S2 = Math.Min(want, t.S2 + v * dt); for (int i = t.Spur.Count - 1; i > 0; i--) { var (s0, x0, y0) = t.Spur[i - 1]; if (s0 > t.S2 && i > 1) continue; var (s1, x1, y1) = t.Spur[i]; double k = Clamp((t.S2 - s0) / Or(s1 - s0, 1), 0, 1); t.SX = x0 + (x1 - x0) * k; t.SY = y0 + (y1 - y0) * k; double a = Math.Atan2(y1 - y0, x1 - x0); t.SH += Clamp(AngleDiff(a, t.SH), -1.2 * dt, 1.2 * dt); break; }
    }
    /// <summary>Zugmittel und Geschütze sind feste Körper: wer sich zu nahe kommt, weicht seitlich aus, statt durch den anderen hindurchzufahren</summary>
    void ApartTows(double dt)
    {
        var l = Units.Where(u => !u.Dead && u.Tow is { Dead: false }).ToList(); if (l.Count == 0) return; var other = new List<(Unit u, Body b, bool tow)>(); foreach (var u in Units) { if (u.Dead) continue; if (u.Tow is { Dead: false } t) other.Add((u, t.Body(u.Id), true)); if (Collide.Of(u) is { } b) other.Add((u, b, false)); }
        foreach (var u in l)
        {
            var t = u.Tow!; double sx = 0, sy = 0; for (int part = 0; part < (u.Limbered ? 2 : 1); part++)
            {
                var me = part == 0 ? t.Body(u.Id) : Collide.Of(u); if (me == null) continue; if (part == 0) me.R = t.Wide + 0.25; foreach (var (o, b, tow) in other)
                {
                    if (o == u || Math.Abs(b.X - me.X) + Math.Abs(b.Y - me.Y) > 22 || o.MountId == u.Id || u.MountId == o.Id) continue; var (g, nx, ny) = Collide.Gap(me, b); if (g >= 0) continue;
                    // ausweichen: überwiegend quer zur eigenen Fahrt, nach der freien Seite; genau aufeinander entscheidet die Nummer
                    double c = Math.Cos(t.H), s = Math.Sin(t.H), q = -nx * s + ny * c; if (Math.Abs(q) < 0.15) q = u.Id < o.Id ? 0.6 : -0.6; double k = Math.Min(-g, 2) * (tow && !o.Limbered && o.Tow!.State == TS.Parked || !tow ? 1.4 : 0.8); sx += (nx * 0.35 - s * q) * k; sy += (ny * 0.35 + c * q) * k;
                }
            }
            double m = Hyp(sx, sy); if (m < 1e-6) continue; double st = Math.Min(m, 1.3 * dt), px = t.X + sx / m * st, py = t.Y + sy / m * st; if (GameMap.Speed[t.Truck ? 2 : 4][Map.TerrainAt(px, py)] <= 0 || Collide.HousesNear(Map, px, py, 3).Any(k => Collide.HouseGap(Map.Houses[k], px, py, 1.3).g < 0)) continue; t.X = px; t.Y = py; if (t.State == TS.Parked) t.Odo += st;
        }
    }
    /// <summary>Marschziel eines Geschützes so verschieben, dass es nicht auf einem anderen Geschütz oder Fahrzeug zu stehen kommt</summary>
    Pt FreeGoal(Unit u, Pt p)
    {
        var busy = new List<(double x, double y, double r)>(); foreach (var o in Units) { if (o == u || o.Dead || o.Side != u.Side || o.Def.Mobility != "towed" && !Collide.IsVehicle(o)) continue; var e = o.Path.Count > 0 ? o.Path[^1] : new Pt(o.X, o.Y); busy.Add((e.X, e.Y, o.Def.Mobility == "towed" ? 13 : 8)); }
        double Near(double x, double y) { double w = 99; foreach (var (bx, by, r) in busy) w = Math.Min(w, Hyp(bx - x, by - y) - r); return w; } if (busy.Count == 0 || Near(p.X, p.Y) >= 0) return p; double dir = Math.Atan2(p.Y - u.Y, p.X - u.X); Pt best = p; double bs = 1e9; int mob = u.Tow is { Truck: true } ? 2 : u.Def.Mob;
        for (int ring = 1; ring <= 4; ring++) { for (int i = 0; i < 12; i++) { double a = dir + Math.PI / 2 + i * Math.PI / 6, x = p.X + Math.Cos(a) * ring * 9, y = p.Y + Math.Sin(a) * ring * 9; if (x < 10 || y < 10 || x > Map.Width - 10 || y > Map.Height - 10 || Nav != null && !Nav.Pass(mob, x, y) || Near(x, y) < 0) continue; double s = ring * 9 + 6 * Math.Abs(Math.Cos(a - dir)) + (Map.TerrainAt(x, y) != Map.TerrainAt(p.X, p.Y) ? 8 : 0); if (s < bs) { bs = s; best = new Pt(x, y); } } if (bs < 1e8) break; } return best;
    }
    Pt ParkSpot(Unit u)
    {
        double f = u.Heading; Pt best = new(u.X - Math.Cos(f) * 26, u.Y - Math.Sin(f) * 26); double bs = 1e9; int k = u.Tow!.Truck ? 2 : 4; for (int i = 0; i < 36; i++) { double a = f + Math.PI + (i % 9 - 4) * 0.2, d = 21 + i / 9 * 9, x = u.X + Math.Cos(a) * d, y = u.Y + Math.Sin(a) * d; if (x < 6 || y < 6 || x > Map.Width - 6 || y > Map.Height - 6 || Nav != null && (!Nav.Pass(k, x, y) || !Nav.Pass(k, x + Math.Cos(f) * u.Tow.Front, y + Math.Sin(f) * u.Tow.Front))) continue; double s = Math.Abs(i % 9 - 4) + i / 9 * 3 + (Map.TerrainAt(x, y) switch { 1 => -3, 3 => 4, _ => 0 }); foreach (var o in Units) { if (o != u && Hyp(o.X - x, o.Y - y) < 10) s += 30; if (o != u && o.Tow is { Dead: false } ot && Hyp(ot.X - x, ot.Y - y) < 10) s += 30; } if (s < bs) { bs = s; best = new(x, y); } } return best;
    }

    /// <summary>lenken wie ein Wagen: Bogen mit Mindestradius, vor Kurven langsamer</summary>
    void DriveTow(Unit u, Tow t, List<Pt> path, double vmax, double dt)
    {
        double R = t.Truck ? 6.5 : 5; double vt = 0, want = t.H; if (path.Count > 0)
        {
            var p = path[0]; double dx = p.X - t.X, dy = p.Y - t.Y, d = Hyp(dx, dy), rest = d; for (int i = 1; i < path.Count; i++) rest += Hyp(path[i].X - path[i - 1].X, path[i].Y - path[i - 1].Y); want = Math.Atan2(dy, dx); double diff = Math.Abs(AngleDiff(want, t.H)), brake = 1.4; vt = Math.Min(vmax, Math.Sqrt(2 * brake * Math.Max(0, rest - 0.3))); vt = Math.Min(vt, Math.Max(1.1, vmax * (1 - diff / 1.3))); if (path.Count > 1) { double tn = Math.Abs(AngleDiff(Math.Atan2(path[1].Y - p.Y, path[1].X - p.X), want)); double vc = Math.Max(1.3, vmax * (1 - tn / 1.4)); vt = Math.Min(vt, Math.Sqrt(vc * vc + 2 * brake * Math.Max(0, d - 3))); }
            if (d < (path.Count == 1 ? 0.7 : 2.4) || (diff > 1.35 && d < R * 1.05)) path.RemoveAt(0);
            // nicht auf andere auffahren
            var me = t.Body(u.Id); var fa = Collide.FreeAhead(me, CollBodies.Where(b => b.Id != u.Id).ToList(), t.H, t.V * t.V / 2.8 + 4); if (fa.who != null) { t.BlockT += dt; if (t.BlockT < 5) vt = Math.Min(vt, Math.Sqrt(2.4 * Math.Max(0, fa.free - 0.8))); else if (t.BlockT > 9) t.BlockT = 0; } else t.BlockT = Math.Max(0, t.BlockT - dt);
        }
        { double bw = Time < t.BridgeSkip ? 1e9 : BridgeWait(t.X, t.Y, path, out _); if (bw < 1e8) { vt = Math.Min(vt, Math.Sqrt(2 * bw)); if ((t.BridgeT += dt) > 45) { t.BridgeT = 0; t.BridgeSkip = Time + 25; } } } double acc = t.Truck ? 0.9 : 0.6; t.V = vt > t.V ? Math.Min(vt, t.V + acc * dt) : Math.Max(vt, t.V - 1.7 * dt); double rate = Math.Max(t.V, 0) / R, turn = Clamp(AngleDiff(want, t.H), -rate * dt, rate * dt); t.H += turn; t.Steer = dt > 0 ? turn / dt : 0; double st = t.V * dt, nx = t.X + Math.Cos(t.H) * st, ny = t.Y + Math.Sin(t.H) * st; foreach (int k in Collide.HousesNear(Map, nx, ny, 3)) { var (g, hx, hy) = Collide.HouseGap(Map.Houses[k], nx, ny, 1.3); if (g < 0) { nx -= hx * g * 0.5; ny -= hy * g * 0.5; } } double tx0 = t.X, ty0 = t.Y; t.X = nx; t.Y = ny; double hw = t.Wide;
        // festgefahren: erst neu planen, dann rangiert der Fahrer sich frei
        if (path.Count > 0 && t.Jam > 0 && t.V < 0.3 && Time > t.Slip) { double st0 = t.StuckT; t.StuckT += dt; if (st0 < 3 && t.StuckT >= 3) { var g = path[^1]; var np = Nav!.Find(t.Truck ? 2 : 4, t.X, t.Y, g.X, g.Y, u.Id); if (np.Count > 0) { path.Clear(); path.AddRange(np); } } if (t.StuckT > 6) { t.StuckT = 0; t.Slip = Time + 4; t.Jam = 0; } } else if (t.V > 0.8) t.StuckT = 0;
        if (Time >= t.Slip && !Meet(ref t.X, ref t.Y, tx0, ty0, t.H, t.Front, t.Rear, hw, t.Truck ? 3.6 : 1.2, false, false, ref t.V, ref t.Jam, t.Ram, dt)) st = 0; Map.Flow?.Rails(ref t.X, ref t.Y, ref t.H, t.Front, t.Rear, hw); t.Odo += st;
    }

    /// <summary>Geschütz mit Zugmittel: heranholen, aufprotzen und aufsitzen, ziehen wie ein Anhänger, abprotzen, Zugmittel fährt in Deckung</summary>
    bool MoveTowed(Unit u, double dt)
    {
        var t = u.Tow; if (t == null || t.Dead) { u.BleibtAn = false; if (u.Limbered || Realistic && u.Men.Any(m => m.Riding)) { u.Limbered = false; Dismount(u); } return false; } var dr = u.Def.Drive; double L = ZugLaenge(u); double Speed(double x, double y) => Zugmittel.Tempo(u.Def, t.Truck) * Math.Max(0.2, GameMap.Speed[t.Truck ? 2 : 4][Map.TerrainAt(x, y)] * Map.Schnee(x, y, 2, Map.TerrainAt(x, y)));
        if (u.Limbered)
        {
            if (u.State == US.Pinned && u.Supp > 85) t.V *= 0.98; double v0 = t.V; DriveTow(u, t, u.Path, Speed(t.X, t.Y), dt); double hx = t.X - Math.Cos(t.H) * t.Rear, hy = t.Y - Math.Sin(t.H) * t.Rear, dx = hx - u.X, dy = hy - u.Y, a = Math.Atan2(dy, dx), px = u.X, py = u.Y; u.X = hx - Math.Cos(a) * L; u.Y = hy - Math.Sin(a) * L; u.Heading = a + Math.PI; u.Aim = u.Heading; u.V = t.V; u.Odo -= Hyp(u.X - px, u.Y - py); u.Moving = u.Path.Count > 0 || t.V > 0.2; u.SetupLeft = u.Def.Setup; Arrived(u);
            if (u.Path.Count == 0 && t.V < 0.15 && !u.BleibtAn) { u.Limbered = false; u.LimberLeft = dr.Limber ?? 8; u.Limbering = false; u.Face ??= t.H; Dismount(u); t.V = 0; t.State = TS.Hooked; } return true;
        }
        // Zugmittel unterwegs, während das Geschütz steht
        if (t.State == TS.Coming && t.Back) ZurueckAnsGeschuetz(u, t, dt); else if (t.State == TS.Leaving || t.State == TS.Coming) { DriveTow(u, t, t.Path, Math.Min(t.Truck ? 5.5 : 3, Speed(t.X, t.Y)), dt); if (t.Path.Count == 0 && t.V < 0.2) { if (t.State == TS.Leaving) t.State = TS.Parked; else { double want = u.Heading + Math.PI, d = AngleDiff(want, t.H), tx = u.X - Math.Cos(u.Heading) * (L + t.Rear), ty = u.Y - Math.Sin(u.Heading) * (L + t.Rear); t.H += Clamp(d, -0.7 * dt, 0.7 * dt); double e = Hyp(tx - t.X, ty - t.Y), k = Math.Min(1, 0.9 * dt / Math.Max(e, 1e-3)); t.X += (tx - t.X) * k; t.Y += (ty - t.Y) * k; t.Odo += Math.Min(e, 0.9 * dt); if (Math.Abs(d) < 0.04 && e < 0.1) t.State = TS.Ready; } } }
        if (u.Path.Count == 0 && !u.BleibtAn)
        {
            u.Moving = false; u.Pushing = false; u.V = 0; u.Limbering = false; /* Marsch abgebrochen, während ein Teil der Bedienung schon auf dem Zugwagen sass: alle wieder absitzen, sonst fährt der Richtschütze mit weg und das Geschütz schweigt */ if (Realistic && u.Men.Any(m => m.Riding && m.Wagen <= 0)) Dismount(u); if (t.State is TS.Hooked or TS.Ready or TS.Coming && u.LimberLeft <= (dr.Limber ?? 8) * 0.6 && !(Realistic && u.Men.Any(Steigt))) SendAway(u, t); if (u.LimberLeft > 0) { u.LimberLeft = Math.Max(0, u.LimberLeft - dt); return true; }
            // die Bedienung schwenkt das Geschütz in die befohlene Richtung
            double? face = AimWant(u) == null ? u.Face : null; if (face is double f && Math.Abs(AngleDiff(f, u.Heading)) > 0.03) { double r = Math.Max(dr.Shift ?? 0.1, 0.16) * dt * TrailHands(u); u.Heading += Clamp(AngleDiff(f, u.Heading), -r, r); u.Aim = u.Heading; u.SetupLeft = Math.Max(u.SetupLeft, 2); return true; } u.SetupLeft = Math.Max(0, u.SetupLeft - dt); return true;
        }
        double rest = 0, qx = u.X, qy = u.Y; foreach (var q in u.Path) { rest += Hyp(q.X - qx, q.Y - qy); qx = q.X; qy = q.Y; } if (!u.BleibtAn && rest < ((dr.Push ?? 1) < 0.2 ? 13 : 55) && t.State != TS.Ready) return false;
        u.Moving = false; u.Pushing = false; u.V = 0; u.SetupLeft = u.Def.Setup; u.Limbering = true;
        if (t.State is TS.Parked or TS.Leaving or TS.Hooked)
        {
            double c = Math.Cos(u.Heading), s = Math.Sin(u.Heading); int side = -(t.X - u.X) * s + (t.Y - u.Y) * c >= 0 ? 1 : -1; var goal = new Pt(u.X - c * (L + t.Rear + 0.4), u.Y - s * (L + t.Rear + 0.4)); var via = new Pt(u.X + c * 1.5 - s * side * 6, u.Y + s * 1.5 + c * side * 6); int k = t.Truck ? 2 : 4;
            t.Back = false; if (t.State == TS.Hooked) t.State = TS.Ready; else if (KannZuruecksetzen(u, t, goal)) { t.Back = true; t.BackT = 0; t.V = 0; t.Path = new() { goal }; t.State = TS.Coming; } else { var pa = Nav!.Find(k, t.X, t.Y, via.X, via.Y, u.Id); t.Path = pa; if (Nav.Pass(k, via.X, via.Y)) t.Path.Add(via); t.Path.Add(goal); t.State = TS.Coming; } u.LimberLeft = dr.Limber ?? 10; u.LimberAt = Time;
        }
        if (t.State == TS.Ready) { u.LimberLeft = Math.Max(0, u.LimberLeft - dt); bool all = u.Men.All(m => m.State != SS.Ok || m.Riding); if (u.LimberLeft <= 0 && (all || Time - u.LimberAt > 60)) { foreach (var m in u.Men) if (m.State == SS.Ok) m.Riding = true; u.Limbered = true; u.Limbering = false; t.State = TS.Hooked; if (u.Path.Count == 0) return true; var g = u.Path[^1]; SetPath(u, g); if (u.Path.Count == 0) u.Path.Add(g); } }
        return true;
    }
    /// <summary>Die Bedienung geht um ihr Zugmittel herum statt hindurch; liegt der Platz unter dem Wagen, wartet der Mann daneben, bis er weggefahren ist. true = Zwischenziel auf dem Umweg</summary>
    public bool UmWagen(Unit u, Soldier s, ref double tx, ref double ty)
    {
        if (u.Tow is not { Dead: false } t || Hyp(s.X - t.X, s.Y - t.Y) > 14) return false; double c = Math.Cos(t.H), n = Math.Sin(t.H), B = t.Wide + 0.2, h = -t.Rear - 0.10, v = t.Front + 0.35, X = t.X, Y = t.Y; double F(double x, double y) => (x - X) * c + (y - Y) * n; double Q(double x, double y) => -(x - X) * n + (y - Y) * c;
        double mf = F(s.X, s.Y), mq = Q(s.X, s.Y), zf = F(tx, ty), zq = Q(tx, ty); (double, double) Welt(double f, double q) => (X + c * f - n * q, Y + n * f + c * q); double sm = mq >= 0 ? 1 : -1; bool In(double f, double q) => f > h && f < v && Math.Abs(q) < B;
        // vom Wagen erfasst: seitlich heraus
        if (In(mf, mq)) { (tx, ty) = Welt(mf, sm * (B + 0.4)); return true; }
        if (In(zf, zq)) { zq = (Math.Abs(mq) >= B ? sm : zq >= 0 ? 1 : -1) * (B + 0.3); (tx, ty) = Welt(zf, zq); }
        // führt der gerade Weg durch den Wagen, dann über die nähere Ecke
        double a = 0, b = 1; bool Schnitt(double p, double d, double lo, double hi) { if (Math.Abs(d) < 1e-6) return p > lo && p < hi; double k0 = (lo - p) / d, k1 = (hi - p) / d; if (k0 > k1) (k0, k1) = (k1, k0); a = Math.Max(a, k0); b = Math.Min(b, k1); return a < b - 1e-4; }
        if (!Schnitt(mf, zf - mf, h, v) || !Schnitt(mq, zq - mq, -B, B)) return false;
        if (Math.Abs(mq) >= B - 0.02) { double hinten = Math.Abs(mf - h) + Math.Abs(zf - h), vorn = Math.Abs(mf - v) + Math.Abs(zf - v); (tx, ty) = Welt(hinten <= vorn ? h - 0.35 : v + 0.35, sm * (B + 0.15)); }
        else (tx, ty) = Welt(mf <= h ? Math.Min(mf, h - 0.25) : Math.Max(mf, v + 0.25), (Math.Abs(zq) >= 0.3 ? zq >= 0 ? 1 : -1 : sm) * (B + 0.15));
        return true;
    }
    void SendAway(Unit u, Tow t) { var p = ParkSpot(u); t.Path = Nav!.Find(t.Truck ? 2 : 4, t.X, t.Y, p.X, p.Y, u.Id); t.State = TS.Leaving; t.Back = false; }
    /// <summary>steht der Wagen hinter dem Geschütz mit der Nase nach hinten und ist der Weg frei, setzt er einfach zurück</summary>
    bool KannZuruecksetzen(Unit u, Tow t, Pt goal)
    {
        if (!Realistic || !t.Truck || t.Second) return false; double dx = t.X - goal.X, dy = t.Y - goal.Y, d = Hyp(dx, dy), zu = Math.Atan2(dy, dx); if (d < 1 || d > 70 || Math.Abs(AngleDiff(zu, t.H)) > 0.9 || Math.Abs(AngleDiff(zu, u.Heading + Math.PI)) > 0.9) return false;
        for (double s = 0; s <= d; s += 1.5) { double x = goal.X + dx / d * s, y = goal.Y + dy / d * s; if (!Nav!.Pass(2, x, y) || Collide.HousesNear(Map, x, y, 4).Any(k => Collide.HouseGap(Map.Houses[k], x, y, 2.2).g < 0) || CollBodies.Any(b => b.Id != u.Id && b.Id != TowId + u.Id && Hyp(b.X - x, b.Y - y) < b.A + b.R + 1.6)) return false; } return true;
    }
    /// <summary>rückwärts auf einer Kurve, die in der Verlängerung der Holme endet; klappt es nicht, fährt er wie früher im Bogen vor</summary>
    void ZurueckAnsGeschuetz(Unit u, Tow t, double dt)
    {
        double L = ZugLaenge(u), c = Math.Cos(u.Heading), s = Math.Sin(u.Heading), gx = u.X - c * (L + t.Rear + 0.3), gy = u.Y - s * (L + t.Rear + 0.3), d = Hyp(gx - t.X, gy - t.Y); t.BackT += dt;
        bool da = d < 0.35 || (gx - t.X) * -Math.Cos(t.H) + (gy - t.Y) * -Math.Sin(t.H) < 0 && d < 2; var fa = Collide.FreeAhead(t.Body(u.Id), CollBodies.Where(b => b.Id != u.Id && b.Id != TowId + u.Id).ToList(), t.H + Math.PI, 5); if (da || t.BackT > 45) { t.Back = false; t.V = 0; t.Steer = 0; if (da) t.Path.Clear(); return; }
        double ax = gx - c * d * 0.45, ay = gy - s * d * 0.45, want = Math.Atan2(ay - t.Y, ax - t.X) + Math.PI, vt = Math.Min(2.4, Math.Sqrt(2 * 0.7 * d) + 0.25); if (fa.who != null) vt = Math.Min(vt, Math.Sqrt(2 * Math.Max(0, fa.free - 0.6))); t.V = vt > t.V ? Math.Min(vt, t.V + 0.8 * dt) : Math.Max(vt, t.V - 1.7 * dt);
        double turn = Clamp(AngleDiff(want, t.H), -t.V / 5.5 * dt, t.V / 5.5 * dt); t.H += turn; t.Steer = dt > 0 ? -turn / dt : 0; double st = t.V * dt; t.X -= Math.Cos(t.H) * st; t.Y -= Math.Sin(t.H) * st; t.Odo -= st;
    }
    void Dismount(Unit u) { if (Realistic && u.Tow != null) { VomZug(u); return; } int i = 0; foreach (var m in u.Men) if (m.Riding) { m.Riding = false; var t = u.Tow; if (t != null) { double sd = i % 2 == 0 ? 1.7 : -1.7, b = -1.2 - i / 2 * 1.2; m.X = m.PX = t.X + Math.Cos(t.H) * b - Math.Sin(t.H) * sd; m.Y = m.PY = t.Y + Math.Sin(t.H) * b + Math.Cos(t.H) * sd; } m.Lag = 0.2 + i * 0.35; i++; } }
    /// <summary>Sitzplatz im Zug: Lastwagen Pritsche; Gespann: Reiter auf den linken Pferden, Rest auf der Protze</summary>
    public (double x, double y, double fwd, double side, bool horse) SeatOf(Tow t, int i)
    {
        double f, s; bool ho = false; if (t.Truck) { f = -0.55 - i / 2 * 0.62; s = i % 2 == 0 ? -0.62 : 0.62; } else if (i < t.Pairs) { f = 2.5 + i * 2.9; s = -0.55; ho = true; } else { int j = i - t.Pairs; if (j < 3) { f = -0.05; s = (j - 1) * 0.42; } else { f = 2.5; s = 0.55; ho = true; } } return (t.X + Math.Cos(t.H) * f - Math.Sin(t.H) * s, t.Y + Math.Sin(t.H) * f + Math.Cos(t.H) * s, f, s, ho);
    }

    // ------------------------------------------------------------ Pferde und Kräder

    void SeatAll(Unit u) { foreach (var m in u.Mounts) Array.Clear(m.Seat); var ok = u.Men.Where(Men.Able).ToList(); int cap = u.Mounts.Count > 0 ? u.Mounts[0].Seat.Length : 1, k = 0; foreach (var s in ok) { s.MountI = -1; while (k / cap < u.Mounts.Count && u.Mounts[k / cap].Dead) k = (k / cap + 1) * cap; if (k / cap >= u.Mounts.Count) break; s.MountI = k / cap; u.Mounts[k / cap].Seat[k % cap] = s; s.Riding = u.Mounted; k++; } if (u.Mounted) foreach (var m in u.Mounts) if (m.Seat[0] is { } d) { m.X = m.PX = d.X; m.Y = m.PY = d.Y; m.H = m.PH = d.Face; } }
    /// <summary>true = die Gruppe wartet noch auf ihre Reittiere</summary>
    bool UpdateMounts(Unit u, double dt)
    {
        if (u.Mounts.Count == 0) return false; bool bike = u.Mounts[0].Bike, routed = u.State == US.Routed; bool go = u.Path.Count > 0;
        if (u.Mounted)
        {
            if (!go) { u.StillT += dt; if (u.StillT > (bike ? 1.0 : 0.6) && (bike || u.Alert || Time - u.LastFired < 15 || u.Dig != null || u.StillT > 25 || UnitHouse(u) >= 0)) { u.Mounted = false; foreach (var s in u.Men) s.Riding = false; double a = u.Threat + Math.PI; u.HoldX = u.X + Math.Cos(a) * 34; u.HoldY = u.Y + Math.Sin(a) * 34; if (Nav != null && !Nav.Pass(1, u.HoldX, u.HoldY)) { u.HoldX = u.X + Math.Cos(a) * 15; u.HoldY = u.Y + Math.Sin(a) * 15; } } } else u.StillT = 0;
            foreach (var m in u.Mounts) { if (m.Seat[0] is not { } d || d.State != SS.Ok || !d.Riding) { for (int i = 0; i < m.Seat.Length; i++) if (m.Seat[i] is { State: SS.Ok, Riding: true } o) { (m.Seat[0], m.Seat[i]) = (o, m.Seat[0]); break; } if (m.Seat[0] is not { State: SS.Ok, Riding: true }) { Drift(u, m, dt); continue; } d = m.Seat[0]!; } double v = Hyp(d.X - m.X, d.Y - m.Y) / Math.Max(dt, 1e-3); m.V = v; m.Odo += v * dt; m.X = d.X; m.Y = d.Y; m.H = d.Face; }
            return false;
        }
        if (go && !u.Remount) { u.Remount = true; u.RemountAt = Time; SeatAll(u); } if (!go) u.Remount = false; bool all = true;
        for (int i = 0; i < u.Mounts.Count; i++)
        {
            var m = u.Mounts[i]; if (m.Dead) continue; if (u.Remount) { bool any = false; foreach (var s in m.Seat) if (s is { State: SS.Ok }) { any = true; double d = Hyp(s.X - m.X, s.Y - m.Y); if (d < 1.7) s.Riding = true; else if (!s.Riding) all = false; } if (!any) continue; if (!bike && m.Seat[0] is { } r && !r.Riding) Trot(m, r.X, r.Y, 5, dt); else m.V = 0; }
            else if (!bike) { double th = u.Threat, lat = (i % 5 - 2) * 2.3, bk = i / 5 * 3.4; Trot(m, u.HoldX - Math.Cos(th) * bk - Math.Sin(th) * lat, u.HoldY - Math.Sin(th) * bk + Math.Cos(th) * lat, 3.2, dt); } else m.V = 0;
        }
        if (u.Remount && (all || Time - u.RemountAt > 14)) { foreach (var s in u.Men) if (s.State == SS.Ok) s.Riding = true; u.Mounted = true; u.Remount = false; u.StillT = 0; return false; } return u.Remount;
    }
    void Drift(Unit u, Mount m, double dt) { if (m.Dead) return; if (!m.Bike && Hyp(m.X - u.X, m.Y - u.Y) > 30) Trot(m, u.X, u.Y, 4, dt); else m.V = 0; }
    static void Trot(Mount m, double tx, double ty, double vmax, double dt) { double dx = tx - m.X, dy = ty - m.Y, d = Hyp(dx, dy); if (d < 0.8) { m.V = Math.Max(0, m.V - 4 * dt); return; } double vt = Math.Min(vmax, Math.Sqrt(3 * d)), a = AngleDiff(Math.Atan2(dy, dx), m.H); m.H += Clamp(a, -2.6 * dt, 2.6 * dt); vt *= Math.Max(0.15, Math.Cos(a)); m.V = vt > m.V ? Math.Min(vt, m.V + 2 * dt) : Math.Max(vt, m.V - 4 * dt); double s = Math.Min(d, m.V * dt); m.X += (Math.Cos(m.H) * 0.4 + dx / d * 0.6) * s; m.Y += (Math.Sin(m.H) * 0.4 + dy / d * 0.6) * s; m.Odo += s; }
}
