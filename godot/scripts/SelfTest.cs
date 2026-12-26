using Godot;
using System;
using System.Linq;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>Selbsttest mit Bildern: --test=Ordner spielt Menü, Aufstellung, Befehle und Gefecht durch</summary>
public partial class SelfTest : Node
{
    public string Dir = ""; public Main Host = null!; Game g = null!;
    async System.Threading.Tasks.Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
    async System.Threading.Tasks.Task Snap(string n) { if (g != null) { g.Frame(0.0001); g.Ui.Refresh(1); } await Frames(3); GetViewport().GetTexture().GetImage().SavePng($"{Dir}/{n}.png"); GD.Print("Bild ", n); }
    void View(double x, double y, float yaw, float dist, float tilt = 0) { g.Cam.Pivot = new Vector3((float)x, 0, (float)y); g.Cam.Yaw = yaw; g.Cam.Dist = g.Cam.WantDist = dist; g.Cam.Tilt = tilt; g.Cam.Apply(0.0001f); for (int i = 0; i < 40; i++) g.G.Update(g.Cam.Pivot, 0, 3); }
    void Run(double s) { for (double t = 0; t < s; t += 0.05) g.Step(0.05); g.Fx.Update(0.05f, 0.05f); }
    void Press(MouseButton b, Vector2 p, bool down, bool dbl = false) { GetViewport().WarpMouse(p); Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = b, Pressed = down, Position = p, GlobalPosition = p, DoubleClick = dbl }); }
    async System.Threading.Tasks.Task Click(MouseButton b, Vector2 p) { Press(b, p, true); await Frames(1); Press(b, p, false); await Frames(2); }
    public override async void _Ready()
    {
        try { await Play(); } catch (Exception e) { GD.PrintErr(e.ToString()); } GetTree().Quit();
    }
    async System.Threading.Tasks.Task Play()
    {
        string part = Main.Arg("teil") ?? "alles"; while (Portraits.Tex.Count < Sim.Data.All.Count || Sim.Data.All.Count == 0) await Frames(1);
        if (part is "alles" or "menue") { Host.ShowMenu(); await Frames(4); await SnapRaw("0_menue");
            Button Btn(string t) => GetTree().Root.FindChildren("*", "Button", true, false).Cast<Button>().Last(b => b.Text == t && b.IsVisibleInTree()); Btn("KI-Testserie").EmitSignal(BaseButton.SignalName.Pressed); await ToSignal(GetTree().CreateTimer(20), SceneTreeTimer.SignalName.Timeout); await SnapRaw("0_testserie");
            // Ablauf: zuschauen, Menü, neu beginnen, wieder ins Menü
            Btn("KI gegen KI zuschauen").EmitSignal(BaseButton.SignalName.Pressed); await Frames(12); g = GetTree().Root.FindChildren("*", "Node3D", true, false).OfType<Game>().Last(); GD.Print($"Zuschauen läuft: {g.W.Time:0.0} s"); g.Speed = 16; g.Direct = true; await Frames(15); GD.Print($"mit 16×: {g.W.Time:0.0} s"); g.OnAgain(g.Cfg); await Frames(6); g = GetTree().Root.FindChildren("*", "Node3D", true, false).OfType<Game>().Last(); GD.Print($"neu begonnen: {g.W.Time:0.0} s"); g.OnMenu(); await Frames(6); GD.Print("Menü: " + Btn("Gefecht beginnen").Text); g = null!; }
        if (part is "alles" or "spieler")
        {
            var sw = System.Diagnostics.Stopwatch.StartNew(); g = Host.Start(new GameConfig { Player = Nation.DE, Seed = 1939 }); GD.Print($"Laden {sw.ElapsedMilliseconds} ms"); g.Manual = true; await Frames(2); var W = g.W; var hq = W.Hq(Nation.DE);
            foreach (var id in new[] { "de_pz4", "de_pz38t", "de_schuetzen", "de_schuetzen", "de_pioniere", "de_smg", "de_pak36" }) W.Buy(Nation.DE, id); foreach (var u in W.Units) if (u.Side == Nation.DE) g.Sel.Add(u.Id); W.OrderFormation(g.Selected(), hq.X + 70, hq.Y - 90, hq.X + 70, hq.Y + 90, false); View(hq.X + 40, hq.Y, 0.15f, 95); await Snap("1_aufstellung");
            W.StartBattle(); g.Frame(0.01); var inf = W.Units.Where(u => u.Def.Id == "de_schuetzen").ToList(); g.Sel.Clear(); await Frames(1);
            // echte Mauseingaben: anklicken, Formation aufziehen
            View(inf[0].X, inf[0].Y, 0, 60); g.Frame(0.01); await Frames(2); var m0 = inf[0].Men[4]; var sp = g.Cam.UnprojectPosition(g.G.At(m0.X, m0.Y) + Vector3.Up * 0.8f); await Click(MouseButton.Left, sp); GD.Print($"Klick auf Mann: {(g.Sel.Contains(inf[0].Id) ? "ausgewählt" : "NICHT ausgewählt " + g.Ui.Over)}"); foreach (var u in inf) g.Sel.Add(u.Id);
            var a = g.G.At(inf[0].X + 25, inf[0].Y - 25); var b = g.G.At(inf[0].X + 25, inf[0].Y + 30); Vector2 pa = g.Cam.UnprojectPosition(a), pb = g.Cam.UnprojectPosition(b); Press(MouseButton.Right, pa, true); await Frames(1); GetViewport().WarpMouse(pb); Input.ParseInputEvent(new InputEventMouseMotion { Position = pb, GlobalPosition = pb }); await Frames(1); g.Frame(0.001); await Snap("2_formation_ziehen"); Press(MouseButton.Right, pb, false); await Frames(2); GD.Print($"Formation: Befehl {inf[0].Order}, Blick {inf[0].Face:0.00}, je Glied {inf[0].Files}, Ziel {(inf[0].Path.Count > 0 ? $"{inf[0].Path[^1].X - a.X:0.0} m neben der Linie" : "-")}");
            Run(4); g.Frame(0.01); var c = inf[0]; View(c.X, c.Y, -0.9f, 16, 0.05f); await Snap("3_marsch_nah"); Run(30); View(c.X, c.Y, 0.3f, 45); await Snap("4_linie"); GD.Print($"Linie: Front {c.Threat:0.00} zu Befehl {c.Face:0.00}"); var pz = W.Units.First(u => u.Def.Id == "de_pz4"); W.OrderMove(new[] { pz }, pz.X + 120, pz.Y); Run(6); g.Frame(0.01); View(pz.X, pz.Y, (float)pz.Heading + 2.5f, 13, -0.05f); await Snap("5_panzer"); g.Sel.Clear(); g.Sel.Add(W.Units.First(u => W.IsEngineer(u) && u.Side == Nation.DE).Id); await Snap("5b_pioniere");
        }
        if (part is "alles" or "feuer")
        {
            // gestellte Lage: Schussbereiche, Gespanne, Aufsitzen, MG- und Kanonenfeuer aus der Nähe
            g = Host.Start(new GameConfig { Player = Nation.DE, Seed = 1939 }); g.Manual = true; await Frames(2); var W = g.W; var hq = W.Hq(Nation.DE); foreach (var id in new[] { "de_pak36", "de_pz4", "de_smg", "de_grw34", "de_lefh18", "de_krad", "de_schuetzen" }) { W.S(Nation.DE).Points = 9999; W.S(Nation.DE).Men = 999; W.Buy(Nation.DE, id); }
            Unit D(string id) => W.Units.First(u => u.Side == Nation.DE && u.Def.Id == id); var pak = D("de_pak36"); W.OrderFormation(new[] { pak }.ToList(), hq.X + 80, hq.Y - 6, hq.X + 80, hq.Y + 6, false); g.Sel.Add(pak.Id); View(hq.X + 190, hq.Y, 0.2f, 330, 0.25f); await Snap("a_bereich_pak"); View(pak.X, pak.Y, 2.6f, 26, 0.1f); await Snap("a_pak_mit_lkw"); g.Sel.Clear(); g.Sel.Add(D("de_grw34").Id); g.Sel.Add(D("de_pz4").Id); View(hq.X + 150, hq.Y, 0.2f, 380, 0.25f); await Snap("a_bereich_zwei"); g.Sel.Clear();
            W.StartBattle(); W.Player = null; g.Frame(0.01); W.Player = Nation.DE; var how = D("de_lefh18"); var krad = D("de_krad"); W.OrderMove(new[] { pak }, hq.X + 330, hq.Y + 40); W.OrderMove(new[] { how }, hq.X + 330, hq.Y - 60); W.OrderMove(new[] { krad }, hq.X + 130, hq.Y + 60);
            async System.Threading.Tasks.Task Tick(double s) { for (double t = 0; t < s; t += 0.05) g.Frame(0.05); await Frames(1); } int ph = 0; for (int i = 0; i < 1600 && ph < 3; i++) { g.Frame(0.05); if (ph == 0 && pak.Tow!.State == TS.Ready && pak.Men.Count(m => m.Riding) >= 2) { ph = 1; View(pak.X, pak.Y, (float)pak.Heading + 0.9f, 15); await Snap("b_aufsitzen"); GD.Print($"aufsitzen bei {W.Time:0} s"); } if (ph == 1 && pak.Limbered && pak.V > 3) { ph = 2; View(pak.Tow!.X, pak.Tow.Y, (float)pak.Tow.H + 2.2f, 15); await Snap("b_gezogen"); } if (ph == 2 && how.Limbered && how.V > 1) { ph = 3; View(how.Tow!.X, how.Tow.Y, (float)how.Tow.H + 2.0f, 22); await Snap("b_gespann"); } }
            GD.Print($"Zugphasen {ph}/3 bei {W.Time:0} s"); View(krad.X, krad.Y, 2.2f, 14); await Snap("b_kraeder");
            var smg = D("de_smg"); var pz = D("de_pz4"); double bx = hq.X + 70, by = hq.Y - 40; for (int k = 0; k < 4000; k++) { double tx = 100 + k % 60 * 12, ty = 100 + k / 60 * 12; if (tx + 230 > W.Map.Width || ty > W.Map.Height - 100) continue; bool ok = true; foreach (var (o, q) in new[] { (130.0, 8.0), (190.0, -30.0), (150.0, 45.0) }) foreach (double z in new[] { 0.0, 25, -22 }) ok &= W.Clear(tx, ty + z, tx + o, ty + q) && W.Nav!.Pass(3, tx, ty + z) && W.Nav.Pass(3, tx + o, ty + q) && W.Map.TerrainAt(tx + o, ty + q) == 0; if (ok) { bx = tx; by = ty; break; } } foreach (var (u, dy) in new[] { (smg, 0.0), (D("de_schuetzen"), 25.0), (pz, -22.0) }) { u.Path.Clear(); double ox = bx - u.X, oy = by + dy - u.Y; u.X = bx; u.Y = by + dy; u.Heading = u.Aim = 0; u.Threat = 0; foreach (var m in u.Men) { m.X += ox; m.Y += oy; m.Cover = -1; } u.Order = OT.None; } W.Snapshot();
            var f1 = W.Spawn(Sim.Data.ById("pl_druzyna"), Nation.PL, bx + 130, by + 8); var f2 = W.Spawn(Sim.Data.ById("pl_7tp"), Nation.PL, bx + 190, by - 30); var f3 = W.Spawn(Sim.Data.ById("pl_ulani"), Nation.PL, bx + 150, by + 45); foreach (var u in new[] { f1, f2, f3 }) u.Visible[0] = true;
            string last = ""; int got = 0; for (int i = 0; i < 2400 && got < 9; i++)
            {
                g.Frame(0.02); if (W.Shots.Count == 0 && i % 5 != 0) continue; if (last != "mg" && smg.Weapons[0].Target >= 0 && W.Shots.Count(q => q.From == smg.Id) > 1) { last = "mg"; got++; for (int j = 0; j < 40 && !W.Shots.Any(q => q.From == smg.Id && q.Age < 0.06); j++) g.Frame(0.02); View(smg.X + 1.5, smg.Y - 1, 1.0f, 8, 0.12f); await Snap($"c_mg_{got}"); View(smg.X + 45, smg.Y, 0.9f, 60); await Snap($"c_mg_weit_{got}"); await Tick(0.6); View(f1.X, f1.Y, 0.4f, 17); await Snap($"c_mg_ziel_{got}"); }
                else if (last != "pz" && W.Time - pz.LastFired < 0.06 && W.Shots.Any(q => q.From == pz.Id && q.Kind == WK.Gun)) { last = "pz"; got++; View(pz.X + 3, pz.Y, 1.1f, 17); await Snap($"d_kanone_{got}"); }
            }
            GD.Print($"sMG: Ziel {smg.Weapons[0].Target} Aufbau {smg.SetupLeft:0} Weg {smg.Path.Count} Zustand {smg.State} Muni {smg.Weapons[0].Ammo} ab {M.Hyp(f1.X - smg.X, f1.Y - smg.Y):0} m gesehen {f1.Visible[0]} Männer {string.Join(",", smg.Men.Select(m => $"{m.State}/{m.Weapon}/{m.Moving}"))} hold {smg.HoldFire} Bereich {smg.Weapons[0].W.Range}, frei {W.Clear(smg.X, smg.Y, f1.X, f1.Y)}"); W.AddFx(new Fx { Kind = "boom", X0 = bx + 60, Y0 = by, T0 = W.Time, R = 28, Mat = "dirt" }); g.Frame(0.05); View(bx + 60, by, 0.5f, 26); g.Frame(0.05); await Snap("e_granate_0"); for (int i = 0; i < 6; i++) g.Frame(0.05); await Snap("e_granate_1"); for (int i = 0; i < 20; i++) g.Frame(0.05); await Snap("e_granate_2");
            f2.Strength = 0.01; f2.Strength = 0; View(f2.X, f2.Y, 0.5f, 24); for (int i = 0; i < 9; i++) g.Frame(0.05); await Snap("f_turm_0"); for (int i = 0; i < 12; i++) g.Frame(0.05); await Snap("f_turm_1"); for (int i = 0; i < 40; i++) g.Frame(0.05); await Snap("f_turm_2"); var ho = f3.Mounts.FirstOrDefault(m => !m.Dead); if (ho != null) { View(ho.X, ho.Y, 0.6f, 30); await Snap("g_ulanen"); GD.Print($"Pferde {f3.Mounts.Count(m => !m.Dead)}/{f3.Mounts.Count}, Reiter {f3.Men.Count(Men.Able)}"); };
        }
        if (part is "alles" or "ki")
        {
            g = Host.Start(new GameConfig { Player = null, Seed = 1939 }); g.Manual = true; await Frames(2); var W = g.W; var B = W.Map.Zones[1]; View(B.X, B.Y, 0.6f, 330); await Snap("6_karte"); View(B.X, B.Y, 2.2f, 75); await Snap("7_dorf"); if (g.G.Flow.Cross.Count > 0) { var c = g.G.Flow.Cross[0]; View(c.Mid.X, c.Mid.Y, 0.9f, 60); await Snap("8_bruecke"); }
            double worst = 0; var sw = new System.Diagnostics.Stopwatch(); int shots = 0; for (int k = 0; k < 90 && shots < 7; k++)
            {
                Run(12); var hot = W.Units.Where(u => W.Time - u.LastFired < 2 && u.Lorry == null).OrderByDescending(u => W.Units.Count(o => M.Hyp(o.X - u.X, o.Y - u.Y) < 60)).FirstOrDefault(); if (hot == null || k < 6 || k % 6 != 0) continue; for (int i = 0; i < 25; i++) { sw.Restart(); g.Frame(0.05); worst = Math.Max(worst, sw.Elapsed.TotalMilliseconds); } View(hot.X, hot.Y, (float)hot.Threat + 0.5f + shots, shots % 3 == 0 ? 15 : shots % 3 == 1 ? 32 : 70); for (int i = 0; i < 4; i++) g.Frame(0.05); shots++; await Snap($"9_gefecht_{shots}"); GD.Print($"{W.Time / 60:0.0} min, {W.Units.Count} Einheiten, {W.Units.Sum(u => u.Men.Count(Men.Able))} Mann, Moral {W.S(Nation.DE).Morale:0}/{W.S(Nation.PL).Morale:0}");
            }
            GD.Print($"Bildaufbau (nur Rechnen) höchstens {worst:0.0} ms"); for (int i = 0; i < 60; i++) { sw.Restart(); g.Frame(0.016); worst = i == 0 ? 0 : worst + sw.Elapsed.TotalMilliseconds; } GD.Print($"im Mittel {worst / 59:0.0} ms je Bild"); while (W.Phase == "battle") Run(30); g.Frame(0.01); await Snap("10_ende"); GD.Print($"Ende: {W.Winner} nach {W.Time / 60:0.0} min");
        }
    }
    async System.Threading.Tasks.Task SnapRaw(string n) { await Frames(3); GetViewport().GetTexture().GetImage().SavePng($"{Dir}/{n}.png"); GD.Print("Bild ", n); }
}
