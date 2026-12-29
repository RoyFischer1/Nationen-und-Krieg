using Godot;
using System;
using System.Linq;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

public partial class SelfTest
{
    /// <summary>Stand 0.42: Wurf, Geschützmannschaft, Graben, Sandsackwall, Ausweichen, Ruine, Flammenwerfer, brennendes Haus. NUR wählt, ORT=P für Polen</summary>
    async System.Threading.Tasks.Task Fuss()
    {
        string nur = System.Environment.GetEnvironmentVariable("NUR") ?? "wurf,crew,schaufel,sack,fahr,ruine,flamm,brand,liegen"; bool af = System.Environment.GetEnvironmentVariable("ORT") != "P"; g = Host.Start(new GameConfig { Player = Nation.DE, Seed = 41, Map = new MapOptions { River = false, Ort = af ? Schauplatz.Nordafrika : Schauplatz.Polen, Year = 1941, Left = Country.IT, Right = Country.UK } }); g.Manual = true; await Frames(2); g.Ui.Visible = false; var W = g.W; var mp = W.Map; W.StartBattle(); W.S(Nation.PL).Ai = W.S(Nation.DE).Ai = false; g.SetAuto(Nation.DE, false); g.SetAuto(Nation.PL, false); void Leer() { foreach (var o in W.Units.ToList()) o.Dead = true; g.Frame(0.05); W.Units.Clear(); } void Sicht() { foreach (var u in W.Units) u.Visible[0] = u.Visible[1] = true; } Leer();
        var fl = Enumerable.Range(0, 1600).Select(i => (x: 150 + i % 40 * (mp.Width - 300) / 40, y: 150 + i / 40 * (mp.Height - 300) / 40)).Where(q => mp.TerrainAt(q.x, q.y) == GameMap.OPEN && mp.VegAt(q.x, q.y) < 0.3).OrderBy(q => mp.Props.Count(o => M.Hyp(o.X - q.x, o.Y - q.y) < 40) + mp.Trees.Count(o => M.Hyp(o.X - q.x, o.Y - q.y) < 40) + 30 * mp.Houses.Count(o => M.Hyp(o.X - q.x, o.Y - q.y) < 60) + 3 * Math.Abs(mp.ElevAt(q.x, q.y) - mp.ElevAt(q.x + 20, q.y + 20))).First(); double cx = fl.x, cy = fl.y;
        bool Mit(string k) => nur.Split(',').Contains(k); Unit Neu(string id, Nation n, double x, double y, double h = 0) { var u = W.Spawn(Sim.Data.ById(id), n, x, y); u.Heading = u.PH = u.Aim = u.PAim = u.Threat = h; if (u.Men.Count > 0) Men.Place(W, u); return u; }
        if (Mit("wurf"))
        {
            // drei Haltungen nebeneinander, zehn Augenblicke
            foreach (var (clip, z) in new[] { ("throw", 0), ("throwK", 1), ("throwL", 2) }) { g.View.Demo.Clear(); for (int i = 0; i < 10; i++) { float ph = i / 9f * 0.96f; g.View.Demo.Add(("it_inf", ph is > 0.13f and < 0.655f ? "Carcano+G" : "Carcano", clip, (float)cx + i * 1.35f, (float)cy, 1.0f, ph, 0.3f)); } View(cx + 6, cy, 1.57f, 11.5f, 0.02f); await Snap("u_wurf" + z); } g.View.Demo.Clear();
            var sq = Neu("it_inf", Nation.DE, cx, cy); for (int i = 0; i < 20; i++) g.Frame(0.05); var m = sq.Men[2]; m.Prone = m.Kneel = false; W.ThrowGrenade(sq, m.X, m.Y, m.X + 17, m.Y + 2, m); m.ThrowAt = W.Time; m.Face = 0.1; View(m.X + 5, m.Y, 1.45f, 9.5f, 0.05f); double t0 = W.Time; int k = 0; double[] zt = { 0.25, 0.55, 0.8, 1.02, 1.12, 1.3, 1.6, 2.2 }; while (k < zt.Length) { g.Frame(0.02); if (W.Time - t0 >= zt[k]) await Snap("u_flug" + k++); } Leer();
        }
        if (Mit("crew"))
        {
            foreach (var id in (System.Environment.GetEnvironmentVariable("ID") ?? "it_47,uk_2pfd,it_mg,it_75").Split(','))
            {
                var u = Neu(id, Nation.DE, cx, cy); u.Limbered = false; Unit t = Neu("uk_light", Nation.PL, cx + 130, cy, Math.PI); t.HoldFire = true; View(cx - 0.5, cy, 1.1f, 12, 0.28f); for (int i = 0; i < 400; i++) { Sicht(); t.Strength = 90; g.Frame(0.05); } await Snap($"u_{id}_0"); var weg = u.Men.Select(q => (q.X, q.Y)).ToList(); double a0 = u.Aim; for (int k = 1; k < 5; k++) { double a = 0.55 * k; for (int i = 0; i < 90; i++) { t.X = cx + Math.Cos(a) * 130; t.Y = cy + Math.Sin(a) * 130; t.Strength = 90; Sicht(); g.Frame(0.05); } await Snap($"u_{id}_{k}"); } GD.Print($"{id}: Rohr um {M.AngleDiff(u.Aim, a0):0.00} gedreht; Weg je Mann {string.Join(" ", u.Men.Select((q, i) => $"{q.Post}:{M.Hyp(q.X - weg[i].X, q.Y - weg[i].Y):0.0}"))}, Schüsse {u.LastFired:0}"); Leer();
            }
        }
        if (Mit("schaufel")) { var u = Neu("it_75", Nation.DE, cx, cy); u.Limbered = false; for (int i = 0; i < 30; i++) g.Frame(0.05); W.OrderDig(new[] { u }); for (int i = 0; i < 160; i++) { Sicht(); g.Frame(0.05); } View(cx - 1, cy, 1.0f, 10, 0.2f); for (int k = 0; k < 4; k++) { for (int i = 0; i < 8; i++) g.Frame(0.05); await Snap("u_graben" + k); } GD.Print("Schaufeln: " + u.Men.Count(q => q.Spade)); Leer(); }
        if (Mit("sack"))
        {
            var r = mp.Riegel.Values.Where(q => q.P.Kind == "sack" && q.Vor != null && q.Nach != null && q.Vor.Vor != null && !q.P.Gone).OrderBy(q => mp.Trees.Count(t => M.Hyp(t.X - q.P.X, t.Y - q.P.Y) < 12)).First(); var p = r.P; double nx = -Math.Sin(p.A), ny = Math.Cos(p.A); View(p.X, p.Y, (float)p.A + 0.6f, 7.5f, 0.10f); await Snap("u_sack"); var u = Neu("it_inf", Nation.DE, p.X + nx * 14, p.Y + ny * 14, Math.Atan2(-ny, -nx)); W.OrderMove(new[] { u }, p.X - nx * 16, p.Y - ny * 16); int st = 0, durch = 0, k = 0; for (int i = 0; i < 500; i++) { Sicht(); g.Frame(0.05); foreach (var m in u.Men) { if (m.Climbing) st++; else if (M.Hyp(m.X - m.PX, m.Y - m.PY) < 1 && W.BarrierAcross(m.PX, m.PY, m.X, m.Y, out _, out _) != null) durch++; } if (u.Men.Any(m => m.Climbing && m.ClimbT > m.ClimbDur * 0.4 && M.Hyp(m.X - p.X, m.Y - p.Y) < 4) && k < 3 && i % 6 == 0) await Snap("u_sackweg" + k++); } GD.Print($"Sandsackwall: {st} Schritte im Steigen, {durch} hindurch"); W.OrderStop(new[] { u }); Leer();
        }
        if (Mit("fahr"))
        {
            foreach (var (n, nm) in new[] { (Nation.PL, "feind"), (Nation.DE, "freund") }) { var u = Neu("it_inf", Nation.DE, cx + 24, cy); u.HoldFire = true; var t = Neu(n == Nation.PL ? "uk_crusader" : "it_m13", n, cx, cy); t.HoldFire = true; W.OrderMove(new[] { t }, cx + 60, cy); int k = 0; double w0 = W.Time; for (int i = 0; i < 520; i++) { Sicht(); g.Frame(0.05); if (u.Men.Any(m => m.WeichBis > W.Time || m.StossT > W.Time - 1) && k < 6 && i % 9 == 0) { View(t.X + 4, t.Y, 1.1f, 12, 0.18f); await Snap($"u_{nm}{k++}"); } } GD.Print($"{nm}: ausser Gefecht {u.Men.Count(m => m.State != SS.Ok)}, Tempo {t.V:0.0}, Wagen {t.X - cx:0} m"); Leer(); }
        }
        if (Mit("ruine"))
        {
            int hi = Enumerable.Range(0, mp.Houses.Count).Where(i => mp.Houses[i].Kind == "house").OrderBy(i => mp.Houses.Count(o => M.Hyp(o.X - mp.Houses[i].X, o.Y - mp.Houses[i].Y) < 18)).First(); var h = mp.Houses[hi]; for (int i = 0; i < 40 && !h.Ruin; i++) { var (sx, sy) = h.Out((i % 5 - 2) * h.W * 0.2, (i % 3 - 1) * h.H * 0.4); W.DamageHouses(sx, sy, 14); } for (int i = 0; i < 200; i++) g.Frame(0.05); var u = Neu("it_inf", Nation.DE, h.X, h.Y, h.A); for (int i = 0; i < 120; i++) { Sicht(); g.Frame(0.05); } View(h.X, h.Y, (float)h.A + 0.8f, 13, 0.35f); await Snap("u_ruine0"); foreach (var m in u.Men) { u.LastShotAt = W.Time; m.Near = W.Time; } for (int i = 0; i < 60; i++) { u.LastShotAt = W.Time; g.Frame(0.05); } await Snap("u_ruine1"); Leer();
        }
        if (Mit("flamm")) { var u = Neu("it_l3f", Nation.DE, cx, cy); var t = Neu("uk_inf", Nation.PL, cx + 70, cy, Math.PI); t.HoldFire = true; int k = 0; double t1 = -1; for (int i = 0; i < 400 && k < 5; i++) { Sicht(); g.Frame(0.05); if (t1 < 0 && W.FxList.Concat(W.Events!).Any(f => f.Kind == "flame")) t1 = W.Time; if (t1 > 0 && W.Time - t1 > 0.4 + k * 0.55) { View(cx + 35, cy, 1.5f, 48, 0.08f); await Snap("u_flamm" + k++); } } GD.Print($"L3 Flamm auf 70 m: {(t1 > 0 ? "schiesst" : "schiesst NICHT")}, ausser Gefecht {t.Men.Count(m => m.State != SS.Ok)}"); View(cx + 70, cy, 1.1f, 12, 0.10f); await Snap("u_flammziel"); Leer(); }
        if (Mit("brand")) foreach (var sty in af ? new[] { "lehm", "weiss" } : new[] { "brick", "thatch" }) { var h = mp.Houses.Where(q => q.Kind == "house" && q.Style == sty && !q.Ruin).OrderBy(q => mp.Houses.Count(o => M.Hyp(o.X - q.X, o.Y - q.Y) < 18)).First(); View(h.X, h.Y, (float)h.A + 1.0f, 17, 0.14f); await Snap("u_haus_" + sty); h.Fire = 0.85; for (int i = 0; i < 90; i++) g.Frame(0.05); await Snap("u_brand_" + sty); }
        if (Mit("befehl"))
        {
            // Angriffsbefehl: ein Geschütz ohne Durchschlagschance schiesst trotzdem auf das befohlene Ziel und bleibt stehen, auch wenn ein lohnenderes da ist
            foreach (var id in new[] { "it_47", "it_65", "it_mg", "it_solo", "it_m13" }) { var u = Neu(id, Nation.DE, cx, cy); u.Limbered = false; var ziel = Neu("uk_matilda", Nation.PL, cx + 190, cy + 25, Math.PI); var nah = Neu("uk_light", Nation.PL, cx + 120, cy - 40, Math.PI); ziel.HoldFire = nah.HoldFire = true; for (int i = 0; i < 100; i++) { Sicht(); g.Frame(0.05); } double x0 = u.X, y0 = u.Y; W.OrderAttack(new[] { u }, ziel); int auf = 0, neben = 0, protzt = 0; for (int i = 0; i < 700; i++) { nah.Strength = nah.Def.Strength; ziel.Strength = ziel.Def.Strength; u.Supp = 0; Sicht(); if (i is > 300 and < 420) ziel.Visible[0] = false; g.Frame(0.05); if (u.Weapons[0].Target == ziel.Id) auf++; else if (u.Weapons[0].Target == nah.Id) neben++; if (u.Limbering || u.Limbered) protzt++; } int sh = u.Weapons[0].Fired > 0 ? 1 : 0; string z1 = $"Hauptwaffe {auf} Schritte auf das Ziel, {neben} auf anderes, protzt {protzt}, Weg {M.Hyp(u.X - x0, u.Y - y0):0.0} m, geschossen {sh}, Ordnung {u.Order}"; W.OrderFree(new[] { u }); for (int i = 0; i < 60; i++) { Sicht(); g.Frame(0.05); } GD.Print($"{id}: {z1}; nach Ermessen: Ziel {(u.Weapons[0].Target == nah.Id ? "nahes" : u.Weapons[0].Target == ziel.Id ? "altes" : "keines")}, Ordnung {u.Order}"); Leer(); }
            g.Ui.Visible = true; var pk = Neu("it_47", Nation.DE, cx, cy); pk.Limbered = false; var zz = Neu("uk_matilda", Nation.PL, cx + 150, cy, Math.PI); g.View.Selected.Clear(); g.View.Selected.Add(pk.Id); W.OrderAttack(new[] { pk }, zz); for (int i = 0; i < 40; i++) { Sicht(); g.Frame(0.05); } View(cx, cy, 1.1f, 16, 0.2f); await Snap("u_befehl"); g.Ui.Visible = false; Leer();
        }
        if (Mit("flimmer")) { var h = mp.Houses.Where(q => q.Kind == "house" && q.Style == "weiss").OrderBy(q => mp.Barriers.Where(b => b.Kind == "wall").Min(b => M.Hyp(b.X0 - q.X, b.Y0 - q.Y))).First(); foreach (float d in new[] { 14f, 38f }) { View(h.X, h.Y, (float)h.A + 1.2f, d, 0.10f); for (int i = 0; i < 6; i++) { g.Cam.Yaw += 0.0011f; g.Cam.Apply(0.0001f); await Snap($"flim_{d:0}_{i}"); } } }
        if (Mit("natur"))
        {
            var fr = mp.Trees.Where(t => t.X > 60 && t.Y > 60 && t.X < mp.Width - 60 && t.Y < mp.Height - 60).ToList(); Sim.Tree T(Func<Sim.Tree, bool> f) => fr.Where(f).OrderBy(t => fr.Count(o => M.Hyp(o.X - t.X, o.Y - t.Y) < 9)).First(); bool Hof(Sim.Tree t) => mp.Yards.Any(y => Math.Abs(y.X - t.X) + Math.Abs(y.Y - t.Y) < 40);
            foreach (var (n, t, d) in af ? new[] { ("olive", T(t => !t.Conifer && Hof(t)), 11f), ("akazie", T(t => !t.Conifer && !Hof(t) && mp.TerrainAt(t.X, t.Y) != GameMap.FOREST), 13f), ("palme", T(t => t.Conifer), 15f) } : new[] { ("laub", T(t => !t.Conifer), 15f), ("nadel", T(t => t.Conifer), 15f) }) { View(t.X, t.Y, 0.7f, d, 0.02f); g.Cam.Pivot += Vector3.Up * 2; g.Cam.Apply(0.0001f); await Snap("u_baum_" + n); g.Cam.Dist = g.Cam.WantDist = d * 0.4f; g.Cam.Apply(0.0001f); await Snap("u_baum_" + n + "2"); }
            foreach (var kind in af ? new[] { "nebka", "boulder", "stones", "stein", "bush", "log", "sack" } : new[] { "boulder", "stones", "sack", "log", "bush" }) { var ps = mp.Props.Where(q => q.Kind == kind && !q.Gone).OrderBy(q => fr.Count(o => M.Hyp(o.X - q.X, o.Y - q.Y) < 12) + mp.Houses.Count(o => M.Hyp(o.X - q.X, o.Y - q.Y) < 20)).FirstOrDefault(); if (ps == null) continue; View(ps.X, ps.Y, 0.7f, 5.5f, 0.08f); await Snap("u_ding_" + kind); }
            if (af) { var b = mp.Barriers.Where(q => q.Kind == "wall" && M.Hyp(q.X1 - q.X0, q.Y1 - q.Y0) > 8).First(); double a = Math.Atan2(b.Y1 - b.Y0, b.X1 - b.X0); View(b.X0 + 3 * Math.Cos(a), b.Y0 + 3 * Math.Sin(a), (float)a + 1.0f, 8, 0.02f); await Snap("u_mauer1"); View(b.X0 + 3 * Math.Cos(a), b.Y0 + 3 * Math.Sin(a), (float)a + 0.6f, 32, 0.0f); await Snap("u_mauer2"); }
            foreach (var sty in af ? new[] { "lehm", "weiss" } : new[] { "brick", "wood" }) { var h = mp.Houses.First(q => q.Kind == "house" && q.Style == sty); View(h.X, h.Y, (float)h.A + 1.9f, 9.5f, -0.05f); await Snap("u_wand_" + sty); View(h.X, h.Y, (float)h.A + 1.9f, 45, 0.05f); await Snap("u_wand_" + sty + "2"); g.Cam.Yaw += 0.004f; g.Cam.Apply(0.0001f); await Snap("u_wand_" + sty + "3"); }
        }
        if (Mit("liegen"))
        {
            // hinlegen und aufstehen in kleinen Schritten
            var u = Neu("it_inf", Nation.DE, cx, cy); for (int i = 0; i < 60; i++) g.Frame(0.05); View(u.Men[1].X, u.Men[1].Y, 1.3f, 7, 0.05f); for (int k = 0; k < 7; k++) { u.LastShotAt = W.Time; u.State = US.Pinned; foreach (var m in u.Men) m.Near = W.Time; g.Frame(0.1); g.Frame(0.05); await Snap("u_hin" + k); }
            for (int i = 0; i < 400 && u.Men[1].Lay; i++) { u.State = US.Ok; u.Supp = 0; u.LastShotAt = -99; g.Frame(0.05); } for (int k = 0; k < 7; k++) { g.Frame(0.1); g.Frame(0.06); await Snap("u_auf" + k); } Leer();
        }
    }
}
