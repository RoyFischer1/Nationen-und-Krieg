using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>Transport und Führung durch die KI: Trupps und Geschütze mit langem Weg fahren mit, abgesessen wird vor dem Feind; Führungswagen bleiben hinter der Truppe</summary>
public partial class Ai
{
    class Trip { public int Unit; public Pt Dest = null!; public double Since; public string Task = ""; public double Until; }
    readonly Dictionary<int, Trip> trips = new();
    static double Rest(Unit u) { double d = 0, x = u.X, y = u.Y; foreach (var p in u.Path) { d += Hyp(p.X - x, p.Y - y); x = p.X; y = p.Y; } return d; }
    void Haul(List<Unit> own)
    {
        var hq = w.Hq(Side);
        foreach (var c in own.Where(u => u.Def.Category == "trans").ToList())
        {
            if (InKolonne(c)) continue; double foe = 1e9; foreach (var e in w.Units) if (e.Side == En && e.Visible[(int)Side]) foe = Math.Min(foe, Hyp(e.X - c.X, e.Y - c.Y));
            if (trips.TryGetValue(c.Id, out var t))
            {
                var u = c.Load.FirstOrDefault(q => q.Id == t.Unit);
                if (u == null) { var o = w.Get(t.Unit); if (o == null || o.MountId != c.Id || w.Time - t.Since > 45) { if (o is { MountId: > 0 } && o.MountId == c.Id) { o.MountId = 0; Go(o, t.Dest.X, t.Dest.Y); } trips.Remove(c.Id); } continue; }
                if (c.Unloading) continue; double left = Hyp(c.X - t.Dest.X, c.Y - t.Dest.Y); bool fire = w.Time - c.LastShotAt < 3;
                if (left < 28 || foe < (V42 ? 380 : c.Armored ? 240 : 320) || fire || c.Path.Count == 0 && w.Time - t.Since > 20 && c.V < 0.2) { w.OrderUnload(new[] { c }); trips.Remove(c.Id); after.Add((u, t, w.Time)); continue; }
                if (c.Path.Count == 0) w.OrderMove(new[] { c }, t.Dest.X, t.Dest.Y); continue;
            }
            if (c.Load.Count > 0) { w.OrderUnload(new[] { c }); continue; }
            var best = foe < (V42 ? 440 : c.Armored ? 290 : 380) ? null : own.Where(u => u.MountId == 0 && u.FollowId == 0 && u.State == US.Ok && !w.IsEngineer(u) && u.Path.Count > 0 && w.Time - u.LastShotAt > 20 && Hyp(u.X - c.X, u.Y - c.Y) < 170 && Rest(u) > (V42 ? 330 : 260) && w.CannotMount(u, c) == null && !u.Limbered).OrderBy(u => Hyp(u.X - c.X, u.Y - c.Y)).FirstOrDefault();
            if (best != null) { var d = best.Path[^1]; var tr = new Trip { Unit = best.Id, Dest = d, Since = w.Time, Task = best.Ai.Task, Until = best.Ai.Until }; if (w.OrderMount(new[] { best }, c) > 0) { trips[c.Id] = tr; continue; } }
            if (c.Path.Count == 0 && (Hyp(c.X - hq.X, c.Y - hq.Y) > 190 || foe < 300)) { double a = w.Rng.Range(0, 6.28); w.OrderMove(new[] { c }, hq.X + Math.Cos(a) * 60, hq.Y + Math.Sin(a) * 60); c.Reverse = false; }
        }
        // Abgesessene führen ihren Auftrag zu Fuss weiter
        for (int i = after.Count - 1; i >= 0; i--) { var (u, t, at) = after[i]; if (w.Get(u.Id) == u) { u.Ai.Task = t.Task; u.Ai.Until = Math.Max(t.Until, w.Time + 60); if (Hyp(u.X - t.Dest.X, u.Y - t.Dest.Y) > 15) Go(u, t.Dest.X, t.Dest.Y); after.RemoveAt(i); } else if (w.Time - at > 30) after.RemoveAt(i); }
    }
    readonly List<(Unit u, Trip t, double at)> after = new();
    /// <summary>Führungs- und Beobachtungswagen 120 bis 170 m hinter der vordersten Truppe, mit Sicht nach vorn</summary>
    void Command(Unit u, List<Unit> own)
    {
        var e = w.Hq(En); var front = own.Where(o => o != u && o.Def.Category is "inf" or "tank").OrderBy(o => Hyp(o.X - e.X, o.Y - e.Y)).Skip(1).FirstOrDefault(); if (front == null) return; double dx = u.X - e.X, dy = u.Y - e.Y, l = Or(Hyp(dx, dy), 1), back = u.Def.Observer ? 70 : 140; double x = front.X + dx / l * back, y = front.Y + dy / l * back;
        var p = Spot(u, x, y, 45, front.X, front.Y, u.Def.Observer); if (Hyp(p.X - u.X, p.Y - u.Y) > 40) Go(u, p.X, p.Y);
    }
}
