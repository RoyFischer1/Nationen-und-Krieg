using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Gegner für den Modus Front. Alle 2 Sekunden: einkaufen, dann Aufgaben verteilen
/// (Stützpunkte bauen, eigene besetzen, in Wellen angreifen, angeschlagene Einheiten zurückziehen).
/// </summary>
public partial class Ai
{
    static readonly Dictionary<string, double> Mix = new() { ["inf"] = 0.4, ["sup"] = 0.16, ["at"] = 0.12, ["recon"] = 0.06, ["tank"] = 0.18, ["art"] = 0.08, ["log"] = 0, ["fuehr"] = 0.03, ["trans"] = 0.06 };
    class Wave { public Pt At = null!; public double Since = -1, Moved; }
    readonly World w; public readonly Nation Side; double timer, nextBuy; int turn; readonly Dictionary<string, Wave> waves = new(); Nation En => Enemy(Side);
    public readonly int Kdr; /** Kommandeur 1 führt die zweite Armee seiner Seite und hat das gegenüberliegende Hauptquartier vor sich */ public Ai(World world, Nation side, int kdr = 0) { w = world; Side = side; Kdr = kdr; }
    void Rolle(bool an) { w.Als(Side, an ? Kdr : 0); w.Als(En, an ? Kdr : 0); }

    UnitDef? PickDef()
    {
        var own = w.Units.Where(u => u.Side == Side && u.Kdr == Kdr && u.Lorry == null).ToList(); int nt = own.Count(u => u.Def.Category == "trans"), nf = own.Count(u => u.Def.Category == "fuehr"); var defs = w.DefsFor(Side).Where(d => w.CannotBuy(Side, d) == null && !(Klug && d.Fn == "UCE---" && own.Count(w.IsEngineer) >= 3) && !(d.Category == "trans" && nt >= (Klug && !V42 ? 5 : 4)) && !(d.Category == "fuehr" && nf >= 1)).ToList(); if (defs.Count == 0) return null;
        if (w.Map.Zones.Any(z => z.Base == null || (z.Base.Side == Side && z.Base.Built < 1)) && !own.Any(w.IsEngineer)) { var e = defs.Find(d => d.Fn == "UCE---"); if (e != null) return e; }
        var mix = Klug ? Bedarf() : Mix; double total = own.Sum(u => u.Def.Cost) + 1; var cats = defs.Select(d => d.Category).Distinct().ToList(); var ws = cats.Select(c => Math.Max(0.02, mix[c] - own.Where(u => u.Def.Category == c).Sum(u => u.Def.Cost) / total + 0.05)).ToList();
        double r = w.Rng.Next() * ws.Aggregate(0.0, (a, b) => a + b); string cat = cats[0]; for (int i = 0; i < cats.Count; i++) { r -= ws[i]; if (r <= 0) { cat = cats[i]; break; } } var pick = defs.Where(d => d.Category == cat).ToList(); if (!w.Realistic) return w.Rng.Pick(pick); double Fq(UnitDef d) => d.Freq * (d.Category is "tank" or "at" && w.Year > 1939 && d.Armored && d.Weapons.Max(q => q.Ap) < 24 + 12 * (w.Year - 1939) ? 0.35 : 1); double fr = w.Rng.Next() * pick.Sum(Fq); foreach (var d in pick) { fr -= Fq(d); if (fr <= 0) return d; } return pick[^1];
    }
    public void Deploy() { Rolle(true); try { Aufstellen(); } finally { Rolle(false); } }
    void Aufstellen() { double keep = w.S(Side).Points * 0.25; int guard = 0; while (w.S(Side).Points > keep && guard++ < 60) { var d = PickDef(); if (d == null || w.S(Side).Points - d.Cost < keep * 0.5) break; w.Buy(Side, d.Id); } }

    public void Tick(double dt) { if (!w.Zwei) { Takt(dt); return; } Rolle(true); try { Takt(dt); } finally { Rolle(false); } }
    void Takt(double dt)
    {
        if (w.Phase != "battle") return; timer -= dt; if (timer > 0) return; int slot = -1; if (w.Realistic) { timer = 0.2; slot = turn++ % 10; } else timer = 2; if (slot <= 0) { Spend(); Luftwaffe(); } var own = w.Units.Where(u => u.Side == Side && u.Kdr == Kdr && u.Lorry == null && u.Def.Category != "log").ToList(); if (w.Realistic) { if (slot <= 0) { if (Klug && !V42) Mechanisiert(own); Haul(own); } own.RemoveAll(u => u.Def.Category == "trans" || u.MountId > 0 || InKolonne(u)); } if (slot <= 0) { if (Klug) Planen(own); Ambush(own); Launch(own); if (Fuehrt) Fuehren(own); if (Klug) Halten(own); else if (w.Realistic) Defend(own); }
        foreach (var u in own)
        {
            if (slot >= 0 && u.Id % 10 != slot) continue;
            if (Klug) Hinschauen(u); if (u.State == US.Routed) { u.Ai.Task = ""; continue; } if (Battered(u) && !u.Ai.Task.StartsWith("withdraw") && !(Klug && Trotzdem(u))) { Withdraw(u); continue; } if (w.Realistic && Tactic(u, own)) continue; if (Klug && u.Ai.Task.StartsWith("attack:")) Nachstossen(u, own); if (u.Ai.Task.StartsWith("escort") && SturmVon(u) == null) Escort(u, own); if (u.Order == OT.Attack) continue;
            if (u.Path.Count == 0 && !u.Armored && u.Dig == null && !u.Ai.Dug && (u.Ai.Task.StartsWith("garrison") || u.Ai.Task.StartsWith("secure") || Neu && u.Tow is null or { Dead: true } or { State: TS.Parked } && (u.Ai.Task.StartsWith("cover") || u.Ai.Task.StartsWith("support")))) { w.OrderDig(new[] { u }); u.Ai.Dug = true; } if (u.Ai.Task == "" || w.Time > u.Ai.Until || !Valid(u)) Assign(u, own);
        }
    }
    UnitDef? saving; double saveTill;
    /// <summary>erst entscheiden, was die Truppe braucht, dann darauf sparen; sonst reicht es immer nur für das Billigste</summary>
    UnitDef? Plan()
    {
        var st = w.S(Side); double p = st.Points; st.Points = 1e6; try { return PickDef(); } finally { st.Points = p; }
    }
    void Spend()
    {
        if (w.Time < nextBuy) return; if (w.Realistic && (saving == null || w.Time > saveTill || w.CannotBuy(Side, saving) is { } no && no != "zu wenig Versorgung")) { saving = Plan(); saveTill = w.Time + 100; } var d = w.Realistic ? saving : PickDef(); if (d == null || w.S(Side).Points < d.Cost + (w.Realistic ? 5 : 20)) return; if (Klug && w.S(Side).Points < d.Cost + 5 + Math.Min(70, 2 * w.Units.Where(u => u.Side == Side && !u.Armored && u.Ai.Task == "withdraw").Sum(u => u.Men.Count - u.Men.Count(Men.Able)))) return; saving = null; var e = w.Hq(En); w.Train(Side, d.Id, w.Producers(Side, d).OrderBy(a => Hyp(a.X - e.X, a.Y - e.Y)).First().Key); nextBuy = w.Time + w.Rng.Range(6, 15);
    }
    readonly HashSet<string> entrenched = new();
    static bool Battered(Unit u) => u.Def.Deck > 0 && u.DeckOk * 2 < u.Def.Deck || u.Def.Category != "art" && (u.Armored ? u.Ratio < 0.4 : u.Men.Count > 3 && (double)u.Men.Count(Men.Able) / u.Men.Count < (u.Real ? 0.5 : 0.4));
    void Withdraw(Unit u)
    {
        var e = w.Hq(En); var bases = w.Map.Zones.Where(z => z.Owner == Side).Select(z => z.Site).ToList(); bases.Add(w.Hq(Side)); double dE = Hyp(u.X - e.X, u.Y - e.Y); var back = bases.Where(b => Hyp(b.X - e.X, b.Y - e.Y) >= dE - 50).ToList(); if (Klug) { var ruhig = bases.Where(b => !known.Values.Any(k => w.Time - k.T < 70 && Hyp(k.X - b.X, k.Y - b.Y) < 290)).ToList(); if (ruhig.Count == 0) ruhig.Add(w.Hq(Side)); back = ruhig; } var pick = (back.Count > 0 ? back : bases).OrderBy(a => Hyp(a.X - u.X, a.Y - u.Y)).First(); u.Ai.Task = "withdraw"; u.Ai.Until = w.Time + 90;
        bool near = w.Units.Any(x => x.Side == En && x.Visible[(int)Side] && Hyp(x.X - u.X, x.Y - u.Y) < 350); u.Reverse = u.Armored && near && Hyp(pick.X - u.X, pick.Y - u.Y) < 160; double rx = w.Rng.Range(-20, 20), ry = w.Rng.Range(-20, 20); Go(u, pick.X + rx, pick.Y + ry);
    }
    void Ambush(List<Unit> own) { foreach (var u in own) { if (u.Def.Category != "at" || u.Armored) continue; double r = u.MaxRange; bool tank = w.Units.Any(e => e.Side == En && Collide.IsVehicle(e) && e.Visible[(int)Side] && Hyp(e.X - u.X, e.Y - u.Y) < r * 0.85); u.HoldFire = !tank && w.Time - u.LastShotAt > 8 && w.Time - u.LastFired > 6; } }
    void Launch(List<Unit> own)
    {
        foreach (var (zid, wave) in waves.ToList())
        {
            var z = ZoneOf(zid); var group = own.Where(u => u.Ai.Task == "stage:" + zid).ToList(); if (z == null || z.Base?.Side != En) { foreach (var u in group) u.Ai.Task = ""; waves.Remove(zid); continue; }
            var there = group.Where(u => Klug ? Hyp(u.X - wave.At.X, u.Y - wave.At.Y) < 135 : Hyp(u.X - wave.At.X, u.Y - wave.At.Y) < (Neu ? 95 : 70) && u.Path.Count == 0).ToList(); if (there.Count > 0 && wave.Since < 0) wave.Since = w.Time; double waited = wave.Since >= 0 ? w.Time - wave.Since : 0; if (Klug) { if (there.Count > 1 && there.Count(u => w.Time - u.LastShotAt < 6) * 2 >= there.Count) { wave.Since -= 2.5; if (wave.Moved == 0 && ziele.TryGetValue(zid, out var zg) && Lage(zg, there, own) < 0.7) { wave.Moved = w.Time; wave.At = Sammeln(z, own, 300, 430); wave.Since = -1; foreach (var u in group) { double a = w.Rng.Range(0, 6.28), d = w.Rng.Range(5, 32); Go(u, wave.At.X + Math.Cos(a) * d, wave.At.Y + Math.Sin(a) * d); } continue; } } if (Bereit(zid, own, there, group, waited)) { var los = group.Where(u => there.Contains(u) || Hyp(u.X - wave.At.X, u.Y - wave.At.Y) < 190).ToList(); waves.Remove(zid); Beginnen(z, los, own); } continue; }
            if (Neu ? Ready(zid, own, there, waited) : there.Count >= 4 || (there.Count >= 2 && waited > 75) || (there.Count > 0 && waited > 140))
            {
                Attacks++; if (!there.Any(u => u.Armored)) OnFoot++; int nr = w.Realistic ? w.Rng.Next() < 0.5 ? 0 : 1 : 0; if (Neu) { there = there.OrderByDescending(q => Lead(q) ? Dick(q) : -1).ToList(); nr = 0; } foreach (var u in there) { u.Ai.Until = w.Time + (w.Realistic ? w.Rng.Range(260, 340) : w.Rng.Range(60, 90)); u.Ai.Task = (u.Armored ? "escort:" : "attack:") + zid; if (w.Realistic) { Assault(u, z, nr++); if (Neu && u.Def.Category == "inf" && u.Path.Count > 0 && there.Any(Lead)) { resume[u.Id] = u.Path[^1]; until[u.Id] = w.Time + w.Rng.Range(4, 9); u.Path = new(); } continue; } double a = w.Rng.Range(0, Math.PI * 2), d = w.Rng.Range(0, 25); Go(u, z.Site.X + Math.Cos(a) * d, z.Site.Y + Math.Sin(a) * d); } wave.Since = -1; if (w.Realistic) PairUp(there);
            }
        }
    }
    void Escort(Unit u, List<Unit> own)
    {
        string zid = u.Ai.Task.Split(':')[1]; var z = ZoneOf(zid); if (z == null) return; if (Neu) { if (Lead(u)) { Spearhead(u, own, z); return; } } if (w.Time - u.FollowAt < 1) return; var inf = own.Where(o => !o.Armored && o.Def.Category == "inf" && o.Ai.Task == "attack:" + zid).ToList(); if (inf.Count == 0) return; double Dz(Unit p) => Hyp(p.X - z.Site.X, p.Y - z.Site.Y); double lead = inf.Min(Dz), me = Dz(u);
        if (me < lead - 30 && u.Path.Count > 0) { u.Path = new(); u.Ai.Dest = null; } else if (me > lead + 80 && u.Path.Count == 0) { double a = w.Rng.Range(0, Math.PI * 2); Go(u, z.Site.X + Math.Cos(a) * 20, z.Site.Y + Math.Sin(a) * 20); }
    }
    Zone? ZoneOf(string id) => w.Map.Zones.Find(z => z.Id == id);
    bool Valid(Unit u)
    {
        var t = u.Ai.Task.Split(':'); string kind = t[0]; string? id = t.Length > 1 ? t[1] : null; var z = id != null ? ZoneOf(id) : null; if (kind == "construct") return w.Buildings.Any(b => b.Id.ToString() == id && b.Built < 1); if (kind == "build") return z != null && (z.Base == null || (z.Base.Side == Side && z.Base.Built < 1)); if (kind == "secure") return z != null && z.Owner == null && z.Base?.Side != En; if (kind == "cover") return z != null && z.Owner == Side; if (kind == "support") return z != null && z.Base?.Side == En; if (kind == "garrison") return z != null && z.Owner == Side; if (kind is "attack" or "escort" or "stage") return z != null && z.Base?.Side == En; if (kind == "withdraw") return w.Time < u.Ai.Until || u.Path.Count > 0; return true;
    }
    void Assign(Unit u, List<Unit> own)
    {
        var m = w.Map; var rng = w.Rng; u.Ai.Until = w.Time + rng.Range(35, 60); var hq = w.Hq(Side); var held = m.Zones.Where(z => z.Owner == Side).ToList(); double Front(Zone p) { double d = Hyp(p.X - hq.X, p.Y - hq.Y); foreach (var z in held) d = Math.Min(d, Hyp(p.X - z.X, p.Y - z.Y)); return d; } string cat = u.Def.Category;
        // wer schon nah am Ziel ist, setzt den Angriff fort, statt zur Bereitstellung zurückzulaufen
        if (w.Realistic && (u.Ai.Task.StartsWith("attack:") || u.Ai.Task.StartsWith("escort:")) && Valid(u)) { var z = ZoneOf(u.Ai.Task.Split(':')[1])!; if (Hyp(u.X - z.Site.X, u.Y - z.Site.Y) < 190) { u.Ai.Until = w.Time + 90; if (u.Path.Count == 0 && SturmVon(u) == null) { double a = rng.Range(0, Math.PI * 2), d = rng.Range(0, 22); Go(u, z.Site.X + Math.Cos(a) * d, z.Site.Y + Math.Sin(a) * d); } return; } }
        if (cat == "fuehr") { u.Ai.Task = "hold"; u.Ai.Until = w.Time + rng.Range(60, 100); Command(u, own); return; } if (cat == "art") { u.Ai.Task = "hold"; if (w.Realistic && w.Units.Any(o => o != u && o.Side == Side && o.Lorry == null && Hyp(o.X - u.X, o.Y - u.Y) < 15)) { var e = w.Hq(En); double a = rng.Range(0, 6.28), r = rng.Range(25, 70); var p = Spot(u, hq.X + Math.Cos(a) * r, hq.Y + Math.Sin(a) * r, 40, e.X, e.Y, false); u.Ai.Until = w.Time + 70; u.Ai.Dug = false; if (Hyp(p.X - u.X, p.Y - u.Y) > 12) { Go(u, p.X, p.Y); return; } } if (!u.Ai.Dug) { w.OrderDig(new[] { u }); u.Ai.Dug = true; } return; } bool dug = u.Ai.Dug; u.Ai.Dug = false; u.Reverse = false;
        if (w.IsEngineer(u))
        {
            var sites = m.Zones.Where(z => z.Base == null || (z.Base.Side == Side && z.Base.Built < 1)).OrderBy(Front).ToList(); var z = sites.Find(s => !own.Any(o => o != u && o.Ai.Task == "build:" + s.Id)) ?? sites.FirstOrDefault(); if (z != null && w.OrderBuildBase(new[] { u }, z)) { u.Ai.Task = "build:" + z.Id; return; }
            var open = w.Buildings.Find(b => b.Side == Side && b.Built < 1); if (open != null && !(Klug && own.Count(o => o != u && o.Ai.Task == "construct:" + open.Id) >= 2)) { u.Ai.Task = "construct:" + open.Id; Go(u, open.X + 10, open.Y + 10); return; } var want = WantBuilding();
            if (want != null && !(Klug && (open != null || own.Any(o => o != u && o.Ai.Task.StartsWith("construct"))))) { var e = w.Hq(En); var c = held.OrderBy(a => Hyp(a.X - e.X, a.Y - e.Y)).FirstOrDefault()?.Site ?? hq; for (int t = 0; t < 30; t++) { double a = rng.Range(0, Math.PI * 2), d = rng.Range(40, 110), x = c.X + Math.Cos(a) * d, y = c.Y + Math.Sin(a) * d; if (w.CannotPlace(Side, want, x, y) == null && w.OrderBuilding(new[] { u }, want, x, y)) { u.Ai.Task = "construct:" + w.Buildings[^1].Id; return; } } }
        }
        if (w.Realistic && w.IsEngineer(u)) { if (u.Dig is { Trench: true }) { u.Ai.Until = w.Time + 30; return; } var e = w.Hq(En); foreach (var z in held.OrderBy(z => Hyp(z.X - e.X, z.Y - e.Y))) { if (entrenched.Contains(z.Id)) continue; double ta = Math.Atan2(e.Y - z.Site.Y, e.X - z.Site.X), cx = z.Site.X + Math.Cos(ta) * 42, cy = z.Site.Y + Math.Sin(ta) * 42; entrenched.Add(z.Id); if (w.Units.Any(o => o.Side == En && o.Visible[(int)Side] && Hyp(o.X - cx, o.Y - cy) < 200)) continue; if (w.OrderTrenchSystem(new[] { u }, cx - Math.Sin(ta) * 20, cy + Math.Cos(ta) * 20, cx + Math.Sin(ta) * 20, cy - Math.Cos(ta) * 20)) { u.Ai.Task = "dig:" + z.Id; u.Ai.Until = w.Time + 200; return; } } }
        if (Neu && Fires(u)) { if (Fuehrt) u.Ai.Dug = dug; Emplace(u, own, held, Klug && ZoneOf(schwer) is { } sz ? sz : m.Zones.Where(z => z.Base?.Side == En).OrderBy(Front).FirstOrDefault()); return; }
        if (Klug && cat is "inf" or "tank" && Klug && Sichern(u, own)) return;
        if (!u.Armored && cat != "recon") foreach (var z in held) if (own.Count(o => o.Ai.Task == "garrison:" + z.Id) < (Klug ? Wache(z, own) : Neu ? Need(z, own) : 2)) { u.Ai.Task = "garrison:" + z.Id; if (w.Realistic) { var e = w.Hq(En); var p = Spot(u, z.Site.X, z.Site.Y, Men.IsCrew(u) ? 70 : 42, z.Site.X + (e.X - z.Site.X) * 0.25, z.Site.Y + (e.Y - z.Site.Y) * 0.25, Men.IsCrew(u) && !u.Indirect, 6); Go(u, p.X, p.Y); return; } double a = rng.Range(0, Math.PI * 2), d = rng.Range(8, 35); Go(u, z.Site.X + Math.Cos(a) * d, z.Site.Y + Math.Sin(a) * d); return; }
        if (Klug && (cat is "inf" or "tank" ? Einsetzen(u, own) : cat == "recon" && Vorhut(u, own, held))) return;
        var tz = m.Zones.Where(z => z.Base?.Side == En).OrderBy(Front).FirstOrDefault(); var tgt = tz != null ? tz.Site : w.Hq(En); u.Ai.Task = tz != null ? "attack:" + tz.Id : "attack-hq"; double dx = hq.X - tgt.X, dy = hq.Y - tgt.Y, l = Or(Hyp(dx, dy), 1);
        Pt Back(double d) { double rx = rng.Range(-40, 40), ry = rng.Range(-40, 40); return new(tgt.X + dx / l * d + rx, tgt.Y + dy / l * d + ry); } void GoP(Pt p) => Go(u, p.X, p.Y);
        if (w.Realistic && cat is "at" or "sup" or "recon") { double r0 = cat == "at" ? 150 : u.Indirect ? 330 : cat == "sup" ? 170 : 200; var c = Back(r0); var p = Spot(u, c.X, c.Y, 60, tgt.X, tgt.Y, !u.Indirect); u.Ai.Until = w.Time + rng.Range(90, 150); if (Hyp(p.X - u.X, p.Y - u.Y) > 25) GoP(p); return; }
        if (cat == "at") GoP(Back(rng.Range(80, 150))); else if (cat == "sup") GoP(u.Indirect ? Back(rng.Range(300, 450)) : Back(rng.Range(60, 120))); else if (cat == "recon") GoP(Back(rng.Range(150, 220)));
        else
        {
            if (tz != null && (cat == "inf" || u.Armored))
            {
                if (!waves.TryGetValue(tz.Id, out var wave)) { var best = Back(260); int bq = -1; for (int k = 0; k < 12; k++) { var c = Back(rng.Range(220, 320)); int t = m.TerrainAt(c.X, c.Y), q = t == 1 ? 3 : t == 2 ? 2 : t == 0 ? 1 : 0; if (q > bq) { bq = q; best = c; } } waves[tz.Id] = wave = new Wave { At = best }; }
                u.Ai.Task = "stage:" + tz.Id; u.Ai.Until = w.Time + 200; double a1 = rng.Range(0, Math.PI * 2), d1 = rng.Range(5, 35); Go(u, wave.At.X + Math.Cos(a1) * d1, wave.At.Y + Math.Sin(a1) * d1); return;
            }
            double a2 = rng.Range(0, Math.PI * 2), d2 = rng.Range(0, 20); Go(u, tgt.X + Math.Cos(a2) * d2, tgt.Y + Math.Sin(a2) * d2);
        }
    }
    string? WantBuilding() { bool Has(string k) => w.Buildings.Any(b => b.Side == Side && b.Kind == k); double p = w.S(Side).Points; if (!Has("barracks") && p > 150) return "barracks"; if (!Has("medic") && p > 120) return "medic"; if (!Has("depot") && p > 260) return "depot"; return null; }
    void Go(Unit u, double x, double y)
    {
        double dx = Math.Min(w.Map.Width - 10, Math.Max(10, x)), dy = Math.Min(w.Map.Height - 10, Math.Max(10, y)); for (int i = 0; i < 8 && GameMap.Speed[0][w.Map.TerrainAt(dx, dy)] == 0; i++) dx += 25; u.Ai.Dest = new Pt(dx, dy); w.OrderMove(new[] { u }, dx, dy);
    }
}
