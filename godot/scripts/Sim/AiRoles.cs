using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Rollenverteilung der KI (nur 3D): Panzer führen den Angriff an, Schützen folgen dichtauf; ungepanzerte Geschütze und Fahrzeuge wirken aus der Tiefe.
/// Pak und Flak suchen Stellungen, von denen aus sie die Anmarschwege überblicken, möglichst in die Flanke und jedes Rohr in einen anderen Abschnitt.
/// </summary>
public partial class Ai
{
    /// <summary>alte Verteilung, nur zum Vergleich in den Testgefechten</summary>
    public bool Old; bool Neu => w.Realistic && !Old;
    static double Dick(Unit u) => Math.Max(u.Def.ArmorFront, 0);
    /// <summary>führt Angriffe an: Panzer, die Gewehr- und MG-Feuer von vorn sicher aushalten</summary>
    static bool Lead(Unit u) => u.Def.Category == "tank" && u.Def.Deck == 0 && Dick(u) >= 12;
    /// <summary>dünne Haut: Geschütze, schwere Waffen, Lastwagen mit Geschütz, offene Selbstfahrlafetten, Spähwagen</summary>
    static bool Soft(Unit u) => u.Def.Deck > 0 || Men.IsCrew(u) || u.Def.Category is "at" or "sup" or "recon" or "fuehr" || u.Armored && Dick(u) < 12;
    /// <summary>bekommt eine Feuerstellung statt eines Platzes in der Angriffswelle</summary>
    static bool Fires(Unit u) => !u.Def.Command && (u.Def.Category is "at" or "sup" || u.Def.Deck > 0 || u.Armored && u.Def.Category == "tank" && (!Lead(u) || u.Ratio < 0.4));

    // ------------------------------------------------------------ Feuerstellungen

    class Weg { public Nation? Owner; public double At; public List<Pt> P = new(); }
    readonly Dictionary<string, Weg> wege = new(); readonly Dictionary<int, List<int>> blick = new(); readonly Dictionary<int, double> soft = new();
    /// <summary>Punkte auf dem wahrscheinlichen Anmarsch des Gegners zu diesem Ort (60 bis 420 m davor), dazu der Ort selbst</summary>
    List<Pt> Approach(Zone z)
    {
        if (wege.TryGetValue(z.Id, out var g) && g.Owner == z.Owner && w.Time - g.At < 240) return g.P; g = new Weg { Owner = z.Owner, At = w.Time }; wege[z.Id] = g; var mine = z.Owner == Side; var from = mine ? w.Hq(En) : w.Hq(Side); var srcs = new List<Pt> { from }; foreach (var o in w.Map.Zones) if (o != z && (mine ? o.Owner == En : o.Owner == Side)) srcs.Add(o.Site);
        g.P.Add(new(z.Site.X, z.Site.Y)); if (!mine) { double a = Math.Atan2(w.Hq(En).Y - z.Site.Y, w.Hq(En).X - z.Site.X); foreach (double o in new[] { -1.2, 0, 1.2 }) g.P.Add(new(z.Site.X + Math.Cos(a + o) * 45, z.Site.Y + Math.Sin(a + o) * 45)); return g.P; }
        foreach (var s in srcs.OrderBy(s => Hyp(s.X - z.Site.X, s.Y - z.Site.Y)).Take(2))
        {
            var way = w.Nav!.Find(3, z.Site.X, z.Site.Y, s.X, s.Y); double run = 0, x = z.Site.X, y = z.Site.Y, next = 70; foreach (var p in way) { double l = Hyp(p.X - x, p.Y - y); while (l > 0.1 && run + l >= next && next <= 420) { double t = (next - run) / l; g.P.Add(new(x + (p.X - x) * t, y + (p.Y - y) * t)); next += 70; } run += l; x = p.X; y = p.Y; if (next > 420) break; }
        }
        return g.P;
    }
    double Reach(Unit u) { double r = 0; foreach (var q in u.Def.Weapons) if (!q.Squad) r = Math.Max(r, q.Range); return r > 0 ? r : u.MaxRange; }
    /// <summary>Wert einer Feuerstellung; seen = überblickte Punkte des Anmarschs</summary>
    double Rate(Unit u, double x, double y, Zone z, List<Pt> way, bool attack, List<Pt> foes, List<int> seen)
    {
        double R = Reach(u), s = 0; var hq = w.Hq(Side); seen.Clear(); bool direct = !u.Indirect, tall = u.Def.Deck > 0 || u.Armored; double gun = tall ? 1.9 : 1.0;
        for (int i = 0; i < way.Count; i++)
        {
            var p = way[i]; double d = Hyp(p.X - x, p.Y - y); if (!direct) { if (d < R * 0.9 && d > 90) s += 0.35; if (w.Clear(p.X, p.Y, x, y, -1, -1, 1.6, 1.2)) s -= 0.5; continue; } if (d > R * 0.85 || d < 40 || !w.Clear(x, y, p.X, p.Y, -1, -1, gun, 1.4)) continue;
            // weit weg ist gut, solange die Kanone noch trifft; von der Seite trifft sie die dünne Panzerung
            seen.Add(i); double v = 1 + 0.5 * Math.Min(1, d / (R * 0.6)); if (!attack && i > 0) { var q = way[Math.Max(0, i - 1)]; double dx = q.X - p.X, dy = q.Y - p.Y, l = Or(Hyp(dx, dy), 1); double c = Math.Abs((dx * (x - p.X) + dy * (y - p.Y)) / (l * Math.Max(1, d))); v += 0.6 * (1 - c); }
            foreach (var (id, o) in blick) if (id != u.Id && o.Contains(i + w.Map.Zones.IndexOf(z) * 100)) v *= 0.55; s += v;
        }
        // Tiefe: nie näher am Feind als nötig und nicht vor der eigenen Truppe
        double near = 1e9; foreach (var f in foes) near = Math.Min(near, Hyp(f.X - x, f.Y - y)); double want = direct ? Math.Min(145, R * 0.34) : 200; if (near < want) s -= 5 * (1 - near / want); double dz = Hyp(z.Site.X - x, z.Site.Y - y); if (attack && dz < want + 25) s -= 4; if (!attack && Hyp(hq.X - x, hq.Y - y) > Hyp(hq.X - z.Site.X, hq.Y - z.Site.Y) + 25) s -= 2.5;
        s += w.Map.VegAt(x, y) * 1.4; int terr = w.Map.TerrainAt(x, y); if (terr == GameMap.FOREST) s += 0.8; if (terr == GameMap.ROAD) s -= 1.5; s += Math.Clamp((w.Map.ElevAt(x, y) - w.Map.ElevAt(z.Site.X, z.Site.Y)) * 0.10, -0.6, 1.0);
        if (!u.Armored) { double q = 0; foreach (int ci in w.Cover.Near(x, y, 9)) { double p = w.Cover.Protection(ci, z.Site.X + (z.Site.X - hq.X) * 0.4, z.Site.Y + (z.Site.Y - hq.Y) * 0.4); if (p < 0.75) q += 1 - p; } s += Math.Min(1.6, q * 0.35); }
        foreach (var o in w.Units) if (o != u && o.Side == Side && o.Def.Category != "log") { double d = Hyp((o.Ai.Dest?.X ?? o.X) - x, (o.Ai.Dest?.Y ?? o.Y) - y); if (d < (Fires(o) ? 32 : 16)) s -= 1.3; } if (Fuehrt) s -= 1.6 * Abseits(x, y, z); return s;
    }
    /// <summary>Stellung suchen oder behalten: hinter eigenen Orten, die bedroht sind, oder in Schussweite des nächsten Angriffsziels</summary>
    void Emplace(Unit u, List<Unit> own, List<Zone> held, Zone? target)
    {
        if (Fuehrt) { Beziehen(u, own, held, target); return; } var rng = w.Rng; var hq = w.Hq(Side); var e = w.Hq(En); double R = Reach(u); var foes = Seen.Select(f => new Pt(f.X, f.Y)).ToList(); foreach (var z in w.Map.Zones) if (z.Base?.Side == En) foes.Add(z.Site); u.Ai.Until = w.Time + rng.Range(80, 130); u.Reverse = false;
        var jobs = new List<(Zone z, bool attack, double k)>(); foreach (var z in held.OrderBy(z => Hyp(z.Site.X - e.X, z.Site.Y - e.Y)).Take(2)) { int there = own.Count(o => o != u && o.Ai.Task == "cover:" + z.Id), threat = foes.Count(f => Hyp(f.X - z.Site.X, f.Y - z.Site.Y) < 260); bool vorn = jobs.Count == 0; if (!vorn && threat == 0 && there > 0) continue; jobs.Add((z, false, (vorn ? 2.2 : 0.6) + Math.Min(3, threat) * 0.5 - there * 0.9)); }
        if (target != null) { int there = own.Count(o => o != u && o.Ai.Task == "support:" + target.Id); bool wave = waves.ContainsKey(target.Id) || own.Any(o => o.Ai.Task.EndsWith(":" + target.Id) && (o.Ai.Task.StartsWith("attack") || o.Ai.Task.StartsWith("escort"))); jobs.Add((target, true, (wave ? 2.4 : 1.4) + (u.Mobile() ? 0.7 : 0) - there * 0.7)); }
        if (jobs.Count == 0) { u.Ai.Task = "hold"; return; } Pt? best = null; double bs = -1e9; List<int> bo = new(), tmp = new(); (Zone z, bool attack, double k) bj = jobs[0]; double here = -1e9; bool set = u.Path.Count == 0 && (u.Ai.Task.StartsWith("cover") || u.Ai.Task.StartsWith("support")); int nk = u.Def.Mobility == "towed" ? 4 : u.Armored ? 3 : 0;
        foreach (var j in jobs)
        {
            var way = Approach(j.z); double back = Math.Atan2(hq.Y - j.z.Site.Y, hq.X - j.z.Site.X); if (set && u.Ai.Task == (j.attack ? "support:" : "cover:") + j.z.Id) here = Math.Max(here, j.k + Rate(u, u.X, u.Y, j.z, way, j.attack, foes, tmp));
            int n = jobs.Count > 2 ? 16 : 22; for (int k = 0; k < n; k++)
            {
                double a = back + rng.Range(-1.25, 1.25), d = j.attack ? u.Indirect ? rng.Range(230, Math.Min(480, R * 0.8)) : rng.Range(Math.Min(125, R * 0.35), Math.Min(360, R * 0.66)) : rng.Range(10, Math.Min(150, R * 0.45)); double x = j.z.Site.X + Math.Cos(a) * d, y = j.z.Site.Y + Math.Sin(a) * d;
                if (x < 15 || y < 15 || x > w.Map.Width - 15 || y > w.Map.Height - 15 || !w.Nav!.Pass(nk, x, y) || w.Map.TerrainAt(x, y) is GameMap.RIVER or GameMap.BRIDGE or GameMap.FORD) continue;
                double way0 = Hyp(x - u.X, y - u.Y), q = j.k + Rate(u, x, y, j.z, way, j.attack, foes, tmp) - way0 / (u.Mobile() ? 700 : 330); if (q > bs) { bs = q; best = new(x, y); bo = tmp.Select(i => i + w.Map.Zones.IndexOf(j.z) * 100).ToList(); bj = j; }
            }
        }
        // eine gute Stellung gibt man nicht für eine etwas bessere auf: Abprotzen und Eingraben kosten Zeit
        double zaeh = (u.Mobile() ? 1.4 : 2.4) * (w.Time - u.LastFired > 150 ? 0.4 : 1); if (best == null || set && here > bs - zaeh) return; u.Ai.Task = (bj.attack ? "support:" : "cover:") + bj.z.Id; blick[u.Id] = bo; u.Ai.Dug = false; if (Hyp(best.X - u.X, best.Y - u.Y) > 14) Go(u, best.X, best.Y);
    }
    /// <summary>weiches Fahrzeug in Gefahr: rückwärts aus der Sicht, danach neue Stellung</summary>
    bool SoftBack(Unit u, Unit? ne, double en)
    {
        if (soft.TryGetValue(u.Id, out double b) && w.Time < b) return true; if (!u.Armored || !Soft(u) || ne == null) return false; double R = Reach(u); bool hit = w.Time - u.LastShotAt < 4, close = en < Math.Min(120, R * 0.33), hurt = hit && (u.Ratio < 0.75 || u.Def.Deck > 0 && u.DeckLost > 0) && en < R * 0.6; if (!close && !hurt) return false;
        double a = Math.Atan2(u.Y - ne.Y, u.X - ne.X), hx = w.Hq(Side).X, hy = w.Hq(Side).Y, home = Math.Atan2(hy - u.Y, hx - u.X); a += AngleDiff(home, a) * 0.4; Pt? p = null; double ps = -1e9;
        for (int k = 0; k < 18; k++) { double aa = a + w.Rng.Range(-0.9, 0.9), d = w.Rng.Range(60, 150), x = u.X + Math.Cos(aa) * d, y = u.Y + Math.Sin(aa) * d; if (x < 15 || y < 15 || x > w.Map.Width - 15 || y > w.Map.Height - 15 || !w.Nav!.Pass(3, x, y)) continue; double s = -d / 200; if (!w.Clear(ne.X, ne.Y, x, y, -1, -1, 1.2, 1.8)) s += 1.5; s += w.Map.VegAt(x, y) - 0.5 * Abseits(x, y); if (s > ps) { ps = s; p = new(x, y); } }
        if (p == null) return false; Go(u, p.X, p.Y); u.Reverse = Math.Abs(AngleDiff(a, u.Heading)) > 1.6; soft[u.Id] = w.Time + 12; stellung.Remove(u.Id); u.Ai.Until = w.Time + 14; return true;
    }

    /// <summary>so viele Schützengruppen braucht ein Ort: stehen Geschütze davor und ist kein Feind in der Nähe, genügt eine; hinten gar keine</summary>
    int Need(Zone z, List<Unit> own)
    {
        var e = w.Hq(En); int foes = Seen.Count(f => Hyp(f.X - z.Site.X, f.Y - z.Site.Y) < 240), guns = own.Count(o => o.Ai.Task == "cover:" + z.Id); bool vorn = !w.Map.Zones.Any(o => o != z && o.Owner == Side && Hyp(o.Site.X - e.X, o.Site.Y - e.Y) < Hyp(z.Site.X - e.X, z.Site.Y - e.Y)); return foes > 2 ? 3 : foes > 0 ? 2 : vorn ? guns >= 2 ? 1 : 2 : guns > 0 ? 0 : 1;
    }

    // ------------------------------------------------------------ Angriff

    /// <summary>Panzer führen: sie dürfen vor den Schützen fahren, warten aber, wenn der Abstand zu gross wird</summary>
    void Spearhead(Unit u, List<Unit> own, Zone z)
    {
        string zid = z.Id; double Dz(Unit p) => Hyp(p.X - z.Site.X, p.Y - z.Site.Y); double lead = 1e9; foreach (var o in own) if (!o.Armored && o.Def.Category == "inf" && o.Ai.Task == "attack:" + zid && o.State != US.Routed) lead = Math.Min(lead, Dz(o)); double me = Dz(u); if (lead > 1e8) { if (Klug && Nahlage(u, own) > 1.1) { if (u.Path.Count == 0 && me > 24 && w.Time - u.FollowAt > 6) { u.FollowAt = w.Time; double a = w.Rng.Range(0, Math.PI * 2); Go(u, z.Site.X + Math.Cos(a) * 14, z.Site.Y + Math.Sin(a) * 14); } return; } if (me < 120 && u.Path.Count > 0) u.HaltUntil = Math.Max(u.HaltUntil, w.Time + 2.5); return; }
        if (u.Path.Count > 0 && me < lead - 55 && me < 380) u.HaltUntil = Math.Max(u.HaltUntil, w.Time + 2.2); else if (u.Path.Count == 0 && me > Math.Max(38, lead - 12) && w.Time - u.FollowAt > 6) { u.FollowAt = w.Time; double a = w.Rng.Range(0, Math.PI * 2), d = me > 150 ? 35 : 18; Go(u, z.Site.X + Math.Cos(a) * d, z.Site.Y + Math.Sin(a) * d); }
    }
    /// <summary>Schützen im Angriff bleiben hinter dem führenden Panzer, bis der Einbruch bevorsteht</summary>
    bool Behind(Unit u, List<Unit> own, double en)
    {
        if (SturmVon(u) != null) return false; if (!u.Ai.Task.StartsWith("attack:") || u.Path.Count == 0 || en < 95 || w.Time - u.LastShotAt < 6 || u.FollowId > 0 || resume.ContainsKey(u.Id)) return false; string zid = u.Ai.Task[7..]; var z = ZoneOf(zid); if (z == null) return false; double me = Hyp(u.X - z.Site.X, u.Y - z.Site.Y); if (me < 110) return false; double best = 1e9; foreach (var o in own) if (Lead(o) && o.Ai.Task == "escort:" + zid && o.Path.Count > 0 && w.Time >= o.ImmobUntil && Hyp(o.X - u.X, o.Y - u.Y) < 170) best = Math.Min(best, Hyp(o.X - z.Site.X, o.Y - z.Site.Y)); if (best > 1e8 || me > best + 8) return false;
        resume[u.Id] = u.Path[^1]; until[u.Id] = w.Time + 5; u.Path = new(); u.CoverAt = 0; return true;
    }
    /// <summary>Kann die Welle los? Ein Panzer an der Spitze, sobald einer verfügbar ist, und Feuerschutz in Stellung</summary>
    bool Ready(string zid, List<Unit> own, List<Unit> there, double waited)
    {
        if (there.Count == 0) return false; bool lead = there.Any(Lead), foot = there.Any(u => u.Def.Category == "inf"), coming = own.Any(u => Lead(u) && u.Ai.Task == "stage:" + zid && !there.Contains(u)), gun = own.Any(u => u.Ai.Task == "support:" + zid && u.Path.Count == 0); int n = there.Count;
        if (n >= 5 && lead && foot && (gun || waited > 12)) return true; if (n >= 3 && lead && foot && waited > 30) return true; if (n >= 5 && !coming && waited > 15) return true; return waited > (coming ? 80 : 55) && n >= 2 || waited > 120;
    }
}
public static class AiExt { /** beweglich genug für Stellungswechsel im Gefecht */ public static bool Mobile(this Unit u) => u.Armored; }
