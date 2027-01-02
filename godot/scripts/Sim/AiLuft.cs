using System;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>Luftwaffe der KI: wenige Maschinen kaufen, lohnende Ziele suchen, Jäger gegen feindliche Flieger halten</summary>
public partial class Ai
{
    double luftAt, luftKauf = -1;
    void Luftwaffe()
    {
        if (!w.Realistic || w.Time < luftAt) return; luftAt = w.Time + w.Rng.Range(3, 7); var mein = w.FliegerVon(Side).ToList(); var fremd = w.Flieger.Where(f => f.Side != Side && f.Z != LZ.Absturz).ToList(); if (luftKauf < 0) luftKauf = w.Rng.Range(150, 420);
        // ein Flugzeug auf etwa fünf Minuten, erst der Erdkämpfer oder, wenn der Gegner schon fliegt, der Jäger
        if (w.Time > luftKauf && mein.Count < Math.Min(World.MaxFlieger, 1 + (int)(w.Time / 420)))
        {
            int angr = mein.Count(f => !f.M.Jaeger), jg = mein.Count - angr, feind = fremd.Count(f => !f.M.Jaeger); bool jaeger = feind > jg && jg <= angr || feind > 0 && jg == 0 && w.Rng.Next() < 0.6; bool bomber = !jaeger && w.Time > 600 && !mein.Any(f => f.M.Bomber) && w.LuftFuer(Side).Any(q => q.Bomber && q.Preis + 15 < w.S(Side).Points) && w.Rng.Next() < 0.7; var wahl = w.LuftFuer(Side).Where(q => q.Jaeger == jaeger && q.Bomber == bomber).ToList(); var m = wahl.Count == 0 ? null : wahl[(int)(w.Rng.Next() * wahl.Count)]; bool knapp = w.ArmySize(Side) < 0.35 * w.ArmyCap;
            if (m != null && !knapp && w.S(Side).Points >= m.Preis + 15 && w.LuftNein(Side, m) == null) { w.LuftKauf(Side, m.Id); luftKauf = w.Time + w.Rng.Range(150, 330); }
        }
        foreach (var f in mein)
        {
            if (f.M.Jaeger || w.EinsatzNein(f) != null) continue; double best = f.M.Bomber ? 95 : 40, kurs = 0; Pt? z = null; Unit? fest = null; var sicht = w.Units.Concat(w.Wagen).Where(e => e.Side == En && !e.Dead && e.Lorry == null && e.Visible[(int)Side]).ToList();
            foreach (var e in sicht)
            {
                if (f.M.Bomber)
                {
                    // Teppich: von acht Richtungen die lohnendste; eigene Truppen mindestens 110 m weg
                    if (w.Units.Any(o => o.Side == Side && !o.Dead && Hyp(o.X - e.X, o.Y - e.Y) < 110 + f.M.Lang * 0.35)) continue;
                    for (int k = 0; k < 8; k++) { double ka = Math.PI * k / 8, c = Math.Cos(ka), n = Math.Sin(ka), sum = 0; foreach (var q in sicht) { double qx = q.X - e.X, qy = q.Y - e.Y, la = qx * c + qy * n, br = -qx * n + qy * c; if (Math.Abs(la) < f.M.Lang / 2 + 8 && Math.Abs(br) < 26) sum += q.Def.Cost * (q.V > 1 || q.Moving ? 0.3 : q.Def.Category is "art" or "at" ? 1.3 : 1); } if (sum > best) { best = sum; z = new Pt(e.X, e.Y); kurs = ka; } } continue;
                }
                double Wert(Unit q) => q.Def.Cost * (f.M.Bomber && (q.V > 1 || q.Moving) ? 0.3 : q.V > 1 ? 0.8 : 1) * (q.Def.Category is "art" or "at" ? 1.5 : q.Armored ? 0.75 : q.Men.Count > 0 && w.UnitHouse(q) >= 0 ? 0.6 : 1); double v = Wert(e); foreach (var q in sicht) if (q != e && Hyp(q.X - e.X, q.Y - e.Y) < 24) v += 0.7 * Wert(q);
                if (w.Units.Any(o => o.Side == Side && !o.Dead && Hyp(o.X - e.X, o.Y - e.Y) < 48)) continue; v *= 1 / (1 + 0.5 * sicht.Count(q => World.IstFlak(q.Def) && Hyp(q.X - e.X, q.Y - e.Y) < 380)); if (v > best) { best = v; z = new Pt(e.X, e.Y); fest = e; }
            }
            if (z != null && w.OrderEinsatz(f, z.X, z.Y, fest, kurs)) return;
        }
    }
}
