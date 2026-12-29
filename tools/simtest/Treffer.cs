using System; using System.Collections.Generic; using System.Linq;
using NationenUndKrieg.Sim;
using static NationenUndKrieg.Sim.M;
using Math = System.Math;

/// <summary>Prüft, was Deckung und Panzerung im laufenden Spiel bewirken</summary>
static class Treffer
{
    static (World w, double x, double y) Feld(long seed, double lang)
    {
        var w = new World(seed, null, new MapOptions { Year = 1941, Left = Country.DE, Right = Country.UK, River = false }, true); w.StartBattle(); w.Sides[0].Ai = w.Sides[1].Ai = false; double best = 1e9, bx = 0, by = 0;
        for (int k = 0; k < 6000; k++) { double x = 80 + k % 75 * 11, y = 80 + k / 75 * 12; if (x + lang > w.Map.Width - 60 || y > w.Map.Height - 60) continue; double e0 = w.GH(x, y), s = 0; for (int i = 0; i <= 12 && s < best; i++) { double q = x + lang * i / 12; s += Math.Abs(w.GH(q, y) - e0) * 2 + (w.Map.VegAt(q, y) > 0.3 ? 4 : 0) + (w.Map.Clearing(q, y, 8) ? 0 : 6); } if (s < best) { best = s; bx = x; by = y; } }
        return (w, bx, by);
    }
    static void Lage(World w, Unit d, string lage)
    {
        if (lage == "loch") foreach (var m in d.Men) { int i = w.AddWork(m.X, m.Y, false, Math.PI, d.Id); Fertig(w, i); m.Cover = w.Cover.Add(m.X, m.Y, 0.1, 0.08, 0, 0, "trench"); w.Cover.Points[m.Cover].Occ = m.Id; }
        if (lage == "graben") { for (int i = -4; i <= 4; i++) { int k = w.AddWork(d.X, d.Y + i * 3, true, Math.PI / 2, d.Id); Fertig(w, k); } int n = 0; foreach (var m in d.Men) { m.X = d.X; m.Y = d.Y - 8 + n * 1.9; m.PX = m.X; m.PY = m.Y; m.Cover = w.Cover.Add(m.X, m.Y, 0.1, 0.08, 0, 0, "trench"); w.Cover.Points[m.Cover].Occ = m.Id; n++; } }
        if (lage == "mauer") { w.Map.Barriers.Add(new Barrier { X0 = d.X - 1.2, Y0 = d.Y - 14, X1 = d.X - 1.2, Y1 = d.Y + 14, Kind = "wall" }); w.Map.BarrierRev++; int n = 0; foreach (var m in d.Men) { m.X = d.X - 0.35; m.Y = d.Y - 7 + n * 1.6; m.PX = m.X; m.PY = m.Y; m.Cover = w.Cover.Add(m.X, m.Y, 0.35, 0.45, -1, 0, "wall"); w.Cover.Points[m.Cover].Occ = m.Id; n++; } }
    }
    static void Fertig(World w, int i) { var k = w.Works[i]; k.Progress = 1; w.WorkDent(k); k.Done = true; }
    public static void Deckung(string[] schuetzen)
    {
        if (schuetzen[0] != "nur")
        {
        Console.WriteLine("Ausfälle einer Gruppe in 60 s je Lage (Mittel aus 12 Läufen), dazu Haltung nach 20 s"); foreach (var id in schuetzen)
        {
            var ad = Data.ById(id); foreach (double dist in ad.Category == "inf" ? new[] { 80.0, 160 } : new[] { 160.0, 300 }) { var z = new List<string>(); foreach (var lage in new[] { "offen", "loch", "graben", "mauer" }) { double sum = 0, sunk = 0, hoch = 0; int liegt = 0, da = 0; for (int r = 0; r < 12; r++) { var (w, x, y) = Feld(700 + r % 4, 330); for (int z0 = 0; z0 < r * 7; z0++) w.Rng.Next(); var a = w.Spawn(ad, Nation.DE, x, y); var d = w.Spawn(Data.ById("uk_inf"), Nation.PL, x + dist, y); a.Heading = a.Aim = a.Threat = 0; d.Heading = d.Threat = Math.PI; a.Limbered = false; Men.Place(w, a); Men.Place(w, d); d.HoldFire = true; Lage(w, d, lage); int n0 = d.Men.Count(Men.Able); w.OrderAttack(new[] { a }, d); for (int i = 0; i < 1200; i++) { a.Visible[0] = a.Visible[1] = d.Visible[0] = d.Visible[1] = true; a.Supp = 0; d.Supp = Math.Min(d.Supp, 50); w.Step(0.05); if (i == 400) foreach (var m in d.Men.Where(Men.Able)) { da++; sunk += w.Sunk(m); hoch += w.BodyOf(m).h; if (m.Prone) liegt++; } } sum += n0 - d.Men.Count(Men.Able); } z.Add($"{lage} {sum / 12:0.0} (Kopf {(hoch - sunk) / Math.Max(1, da):0.00} m über Boden, {100 * liegt / Math.Max(1, da)}% liegen)"); } Console.WriteLine($"  {id} auf {dist:0} m: {string.Join("; ", z)}"); }
        }
        }
        Console.WriteLine("Splitter: Ausfälle je Granate, Einschlag 1,5 / 4 / 8 m neben dem Mann"); foreach (var id in new[] { "de_leig18", "de_grw34", "de_lefh18" })
        {
            var u0 = Data.All.FirstOrDefault(q => q.Id == id); if (u0 == null) continue; foreach (var lage in new[] { "offen", "loch", "graben" }) { var erg = new List<string>(); foreach (double ab in new[] { 1.5, 4, 8 }) { int aus = 0, n = 0; for (int r = 0; r < 30; r++) { var (w, x, y) = Feld(700 + r % 4, 200); for (int z0 = 0; z0 < r * 7; z0++) w.Rng.Next(); var d = w.Spawn(Data.ById("uk_inf"), Nation.PL, x + 100, y); d.Heading = d.Threat = Math.PI; Men.Place(w, d); d.HoldFire = true; Lage(w, d, lage); for (int i = 0; i < 60; i++) w.Step(0.05); foreach (var m in d.Men.Where(Men.Able).Take(1).ToList()) { double q = w.Rng.Next() * 6.28; n++; Men.Blast(w, m.X + Math.Cos(q) * ab, m.Y + Math.Sin(q) * ab, u0.Weapons[0], Nation.DE); if (!Men.Able(m)) aus++; } } erg.Add($"{100.0 * aus / Math.Max(1, n):0}%"); } Console.WriteLine($"  {id} {lage}: {string.Join(" / ", erg)}"); }
        }
    }
    public static void Panzer(string liste)
    {
        // Kanone gegen Panzer aus vier Richtungen; gezählt wird, was die Geschosse im Spiel wirklich tun
        foreach (var p in liste.Split(';')) { var q = p.Split(','); var ad = Data.ById(q[0]); var dd = Data.ById(q[1]); double dist = double.Parse(q[2]); var wa = ad.Weapons.OrderByDescending(e => e.Ap).First(); Console.WriteLine($"{ad.Short} ({wa.Ap:0} mm) gegen {dd.Short} (vorn {dd.ArmorFront:0}, Seite {dd.ArmorSide:0}, oben {dd.ArmorTop:0} mm) auf {dist:0} m, rechnerisch {wa.Ap * 1.12 * (1 - 0.35 * dist / wa.Range):0} mm");
            foreach (int grad in new[] { 0, 30, 60, 90, 135, 180 }) { int durch = 0, prall = 0, ab = 0, vorbei = 0, tot = 0; double zeit = 0; var seiten = new Dictionary<string, int>(); for (int r = 0; r < 4; r++) { var (w, x, y) = Feld(700 + r, 330); for (int z0 = 0; z0 < r * 7; z0++) w.Rng.Next(); w.Events = new List<Fx>(); var a = w.Spawn(ad, Nation.DE, x, y); var d = w.Spawn(dd, Nation.PL, x + dist, y); a.Heading = a.Aim = 0; a.Limbered = false; if (a.Men.Count > 0) Men.Place(w, a); d.Heading = d.Aim = Math.PI + grad * Math.PI / 180; d.HoldFire = true; w.OrderAttack(new[] { a }, d); double hp = d.Def.Strength; int sch0 = 0; for (int i = 0; i < 2400; i++) { a.Visible[0] = a.Visible[1] = d.Visible[0] = d.Visible[1] = true; a.Supp = 0; d.Supp = 0; d.Path.Clear(); d.X = x + dist; d.Y = y; d.Heading = d.Aim = Math.PI + grad * Math.PI / 180; w.Step(0.05); foreach (var f in w.Events) if (f.Kind == "hit" && f.UnitId == d.Id && (f.R == (int)WK.Gun || f.R == (int)WK.Auto || f.R == (int)WK.AtRifle)) { if (f.Mat == "pierce") durch++; else if (f.Mat == "ricochet") ab++; else prall++; double na = Math.Abs(f.X1) + Math.Abs(f.Y1) < 0.01 ? 9 : AngleDiff(Math.Atan2(f.Y1, f.X1), d.Heading); string s = na == 9 ? "oben" : Math.Abs(na) < 0.8 ? "vorn" : Math.Abs(na) > 2.3 ? "Heck" : "Seite"; seiten[s] = seiten.GetValueOrDefault(s) + 1; } w.Events.Clear(); if (d.Dead || d.Strength <= 0) { tot++; zeit += i * 0.05; d.Strength = hp; d.Burn = 0; if (d.Dead) break; } d.Strength = Math.Max(d.Strength, 0.02); } sch0 = a.Weapons.Sum(e => e.Fired); vorbei += sch0; }
                Console.WriteLine($"  {grad,3}°: Durchschlag {durch}, aufgehalten {prall}, abgeprallt {ab} von {vorbei} Schuss; getroffen {string.Join(" ", seiten.OrderByDescending(s => s.Value).Select(s => $"{s.Key} {s.Value}"))}; ausgeschaltet {tot}/4{(tot > 0 ? $" nach {zeit / tot:0} s" : "")}"); } }
    }
}
