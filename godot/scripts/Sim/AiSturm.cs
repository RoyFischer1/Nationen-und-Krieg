using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Geführter Angriff der KI (nur 3D): Alle Trupps rücken zuerst auf eine gemeinsame Ausgangslinie mit Sicht aufs Ziel, ein Teil davon seitlich herausgesetzt.
/// Dort halten sie den Verteidiger nieder, dann stürmen zwei Staffeln abwechselnd: Die eine springt, die andere schiesst. Erst am Ort wird gesäubert.
/// </summary>
public partial class Ai
{
    class Sturm { public Zone Z = null!; public int Phase, Zug; public double Start, Seit, Sprung, Erste = -1, R = 120; public readonly Dictionary<int, Pt> Platz = new(); public readonly Dictionary<int, int> Staffel = new(); }
    readonly Dictionary<string, Sturm> sturm = new(); bool Fuehrt => Klug && !V44;
    /// <summary>der geführte Angriff, zu dem diese Einheit gehört</summary>
    Sturm? SturmVon(Unit u) { if (!Fuehrt) return null; string t = u.Ai.Task; if (!t.StartsWith("attack:") && !t.StartsWith("escort:")) return null; return sturm.GetValueOrDefault(t[7..]); }

    /// <summary>Plätze auf der Ausgangslinie verteilen: nach dem Winkel sortiert, damit sich die Wege nicht kreuzen; ab fünf Trupps umfasst ein Teil über die Flanke</summary>
    void Aufreihen(Zone z, List<Unit> there, List<Unit> own)
    {
        double T = w.Time, sx = z.Site.X, sy = z.Site.Y; bool neu = !sturm.TryGetValue(z.Id, out var s); if (neu) sturm[z.Id] = s = new Sturm { Z = z, Start = T, Seit = T }; if (there.Count == 0) return;
        double cx = there.Average(u => u.X), cy = there.Average(u => u.Y), achse = Math.Atan2(cy - sy, cx - sx); var foes = known.Values.Where(k => T - k.T < 90 && Hyp(k.X - sx, k.Y - sy) < 170).ToList();
        // Abstand der Linie: nahe genug zum Schiessen, aber nicht auf Wurfweite vor dem vordersten Verteidiger
        double r = 118; foreach (var f in foes) { double q = (f.X - sx) * Math.Cos(achse) + (f.Y - sy) * Math.Sin(achse); r = Math.Max(r, q + 88); } r = Math.Min(r, 205); if (s!.Phase >= 2) r = Math.Min(r, 110); s.R = r;
        var los = there.OrderBy(u => AngleDiff(Math.Atan2(u.Y - sy, u.X - sx), achse)).ToList(); int n = los.Count, flanke = n >= 5 ? Math.Max(1, n / 4) : 0; bool links = w.Rng.Next() < 0.5; double breit = 27 / r;
        // die Flanke nimmt die Seite, auf der weniger bekannte Feinde stehen
        if (foes.Count > 0) { double q = foes.Sum(f => Math.Sin(AngleDiff(Math.Atan2(f.Y - sy, f.X - sx), achse)) * f.V); if (Math.Abs(q) > 8) links = q > 0; }
        for (int i = 0; i < n; i++)
        {
            var u = los[i]; bool fl = flanke > 0 && (links ? i < flanke : i >= n - flanke); int fi = links ? i : i - (n - flanke), mi = links ? i - flanke : i, mn = n - flanke; double a = fl ? achse + (links ? -1 : 1) * (1.05 + breit * fi) : achse + (mi - (mn - 1) / 2.0) * breit; double rr = r + (u.Armored && !Lead(u) ? 25 : 0);
            double px = Math.Clamp(sx + Math.Cos(a) * rr, 16, w.Map.Width - 16), py = Math.Clamp(sy + Math.Sin(a) * rr, 16, w.Map.Height - 16); var p = Spot(u, px, py, 20, sx, sy, true); s.Platz[u.Id] = p; s.Staffel[u.Id] = u.Armored ? 0 : i % 2; u.Ai.Until = T + w.Rng.Range(280, 340); u.Ai.Task = (u.Armored ? "escort:" : "attack:") + z.Id; resume.Remove(u.Id); u.FollowId = 0;
            double nah = Hyp(u.X - sx, u.Y - sy); if (nah < r - 25) { u.Path = new(); s.Platz[u.Id] = new(u.X, u.Y); continue; }
            if (fl && Hyp(p.X - u.X, p.Y - u.Y) > 90) { double ma = achse + AngleDiff(a, achse) * 0.6, mr = r + 60, vx = sx + Math.Cos(ma) * mr, vy = sy + Math.Sin(ma) * mr; if (vx > 15 && vy > 15 && vx < w.Map.Width - 15 && vy < w.Map.Height - 15 && w.Nav!.Pass(u.Armored ? 3 : 0, vx, vy)) { GoVia(u, new(vx, vy), p); continue; } } Go(u, p.X, p.Y);
        }
        if (s.Phase == 2 && there.Count > 0) s.Sprung = Math.Min(s.Sprung, T + 4);
    }
    /// <summary>alle 2 s: laufende Angriffe führen</summary>
    void Fuehren(List<Unit> own)
    {
        double T = w.Time; foreach (var (zid, s) in sturm.ToList())
        {
            var z = s.Z; var at = own.Where(u => Stuermt(u, zid) && u.State != US.Routed).ToList(); if (z.Base?.Side != En || at.Count == 0) { Spur?.Invoke($"STURM {T / 60:0.0} {Side} {zid} Ende in Phase {s.Phase} nach {T - s.Start:0} s, noch {at.Count}, Ort {z.Owner}"); sturm.Remove(zid); continue; } double sx = z.Site.X, sy = z.Site.Y; double Dz(Unit u) => Hyp(u.X - sx, u.Y - sy);
            foreach (var u in at) if (!s.Platz.ContainsKey(u.Id)) { s.Platz[u.Id] = new(u.X, u.Y); s.Staffel[u.Id] = u.Armored ? 0 : u.Id % 2; }
            var feind = Seen.Where(e => Hyp(e.X - sx, e.Y - sy) < 190).ToList();
            if (s.Phase == 0)
            {
                int da = at.Count(u => Hyp(u.X - s.Platz[u.Id].X, u.Y - s.Platz[u.Id].Y) < 30 || Dz(u) < s.R + 32); if (da > 0 && s.Erste < 0) s.Erste = T; foreach (var u in at) if (u.Path.Count == 0 && !resume.ContainsKey(u.Id) && u.State == US.Ok && Hyp(u.X - s.Platz[u.Id].X, u.Y - s.Platz[u.Id].Y) is > 26 and < 900 && Dz(u) > 110 && T - u.FollowAt > 7) { u.FollowAt = T; Go(u, s.Platz[u.Id].X, s.Platz[u.Id].Y); }
                if (da >= at.Count * 0.72 && da > 0 || s.Erste >= 0 && T - s.Erste > (da * 2 >= at.Count ? 25 : 75) || T - s.Start > 190) { Spur?.Invoke($"STURM {T / 60:0.0} {Side} {zid} Linie nach {T - s.Start:0} s, da {da}/{at.Count} ({at.Count(q => q.Armored)} Pz), Feinde {feind.Count}, Lage {Lage(ziele[zid], at, own):0.00}, Kraft {at.Sum(Kraft):0}: " + string.Join(" ", at.Select(u => $"{u.Def.Short}{Dz(u):0}/{Hyp(u.X - s.Platz[u.Id].X, u.Y - s.Platz[u.Id].Y):0}{(u.Path.Count > 0 ? "L" : "")}{(resume.ContainsKey(u.Id) ? "D" : "")}{(u.State == US.Pinned ? "P" : "")}{(u.Order == OT.Attack ? "A" : "")}{(w.UnitHouse(u) >= 0 ? "H" : "")}{(u.Dig != null ? "G" : "")}s{T - u.LastShotAt:0}"))); s.Phase = 1; s.Seit = T; Feuerschlag(z, own); foreach (var u in at) if (Dz(u) < 240) { u.Threat = Math.Atan2(sy - u.Y, sx - u.X); if (u.Path.Count > 0 && Hyp(u.X - s.Platz[u.Id].X, u.Y - s.Platz[u.Id].Y) < 40) u.Path = new(); } }
                continue;
            }
            if (s.Phase == 1)
            {
                // Feuer überlegen? Dann stürmen: die Verteidiger liegen, es ist keiner zu sehen, oder langes Warten bringt nichts mehr
                double warte = T - s.Seit, stark = feind.Sum(e => e.Def.Cost + 1.0), liegt = feind.Where(e => e.State != US.Ok || e.Supp > 16).Sum(e => e.Def.Cost + 1.0); bool los = feind.Count == 0 ? warte > 5 : liegt > stark * 0.5 && warte > 8; if (!ziele.TryGetValue(zid, out var g)) continue; double lage = Lage(g, at, own), genug = 0.80 - 0.18 * Math.Min(1, mut);
                // zu schwach für den Sturm: aus der Linie weiterfeuern, auf Verstärkung warten, sonst geordnet zurück
                if (lage < genug && !(liegt > stark * 0.7 && stark > 0)) { if (warte > 85) Abbrechen(g, own, at, at.Sum(Kraft), stark, true); continue; }
                if (!los && warte < 26 + 10 * (1 - Math.Min(1, mut))) continue; Spur?.Invoke($"STURM {T / 60:0.0} {Side} {zid} los nach {warte:0} s, liegt {liegt:0}/{stark:0}, Kraft {at.Sum(Kraft):0}"); s.Phase = 2; s.Seit = T; s.Sprung = 0; s.Zug = 0;
                var mg = feind.Where(e => IsMg(e) || UnitHoused(e)).OrderBy(e => Hyp(e.X - sx, e.Y - sy)).FirstOrDefault() ?? feind.FirstOrDefault(); int nebel = 0; if (mg != null) foreach (var u in at.Where(u => u.Smoke > 0 && T > smoked.GetValueOrDefault(u.Id) + 45).OrderBy(Dz)) { u.Threat = Math.Atan2(mg.Y - u.Y, mg.X - u.X); if (w.OrderSmoke(new[] { u }) > 0) { smoked[u.Id] = T; if (++nebel >= 2) break; } }
            }
            if (T < s.Sprung) continue; bool leer = feind.Count == 0 && !at.Any(u => T - u.LastShotAt < 8); s.Sprung = T + w.Rng.Range(8.5, 11); int dran = s.Zug++ % 2; if (!at.Any(u => s.Staffel[u.Id] == dran && Dz(u) > 60 && u.State == US.Ok)) dran = 1 - dran; bool panzer = at.Any(u => Lead(u) && Dz(u) < 260);
            foreach (var u in at)
            {
                double me = Dz(u); if (u.State != US.Ok || u.Limbered || w.UnitHouse(u) >= 0 && me < 70) continue; if (u.Armored)
                {
                    // Panzer begleiten den Sturm auf gleicher Höhe und schiessen im Halt
                    if (me < 42 || u.Path.Count > 0 && me > 60 && leer) continue; if (backed.TryGetValue(u.Id, out double bt) && T < bt) continue; var fuss = at.Where(o => !o.Armored).ToList(); double vorn = fuss.Count > 0 ? fuss.Min(Dz) : 0; if (fuss.Count > 0 && me < vorn - 35) { u.HaltUntil = Math.Max(u.HaltUntil, T + 5); continue; } double weit = leer ? me - 38 : Math.Min(me - 38, 48); if (weit < 8) continue; Go(u, u.X + (sx - u.X) / me * weit, u.Y + (sy - u.Y) / me * weit); continue;
                }
                if (u.FollowId > 0) continue; if (me < 62) { if (u.Path.Count == 0 && me > 30) { var q = Spot(u, sx, sy, 20, 2 * sx - u.X, 2 * sy - u.Y, false); Go(u, q.X, q.Y); u.Run = true; } continue; }
                if (leer || me > 240) { if (u.Path.Count == 0 || me > 240 && Hyp(u.Path[^1].X - sx, u.Path[^1].Y - sy) > 60) { var q = Spot(u, sx, sy, 22, 2 * sx - u.X, 2 * sy - u.Y, false); Go(u, q.X, q.Y); u.Run = me < 150; } continue; }
                if (s.Staffel[u.Id] == dran) { double weit = me < 100 ? me - 14 : 44, gx = u.X + (sx - u.X) / me * weit, gy = u.Y + (sy - u.Y) / me * weit; var q = Spot(u, gx, gy, me < 100 ? 14 : 12, sx, sy, false); Go(u, q.X, q.Y); u.Run = true; }
                else if (u.Path.Count > 0 && T - u.FollowAt > 0) { u.Path = new(); u.CoverAt = 0; u.Threat = Math.Atan2(sy - u.Y, sx - u.X); }
            }
        }
    }
}
