using System; using System.IO; using System.Linq; using System.Globalization;
using NationenUndKrieg.Sim;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Data.Load(File.ReadAllText("godot/data/units1939.json"));
string mode = args[0]; long seed = long.Parse(args[1]); double end = double.Parse(args[2]); NationenUndKrieg.Sim.Math.Round32 = mode == "trace"; bool real = mode == "play"; if (real) Collide.E = 1.1;
var o = new MapOptions { Size = args.Length > 3 ? int.Parse(args[3]) : 1200, Towns = args.Length > 4 ? int.Parse(args[4]) : 3 };
var w = new World(seed, null, o, real); var ais = World.Both.Select(s => new Ai(w, s)).ToArray();
double H(double v) => System.Math.Round(v, 4);
if (mode == "trace") { var m = w.Map; Console.WriteLine($"map {m.Terrain.Sum(t => (int)t)} {H(m.Elev.Sum(e => (double)e)):0.####} h{m.Houses.Count} b{m.Barriers.Count} t{m.Trees.Count} y{m.Yards.Count} c{w.Cover.Points.Count} {string.Join(",", m.Zones.Select(z => z.Name))}"); }
foreach (var a in ais) a.Deploy(); w.StartBattle(); var sw = System.Diagnostics.Stopwatch.StartNew(); double worst = 0; int k = 0;
while (w.Phase == "battle" && w.Time < end)
{
    double t0 = sw.Elapsed.TotalMilliseconds; foreach (var a in ais) a.Tick(0.05); w.Step(0.05); if (Environment.GetEnvironmentVariable("LOG") != null && k % 3600 == 0) Console.WriteLine($"-- {w.Time / 60:0} min {string.Join(" ", w.Map.Zones.Select(z => z.Id + (z.Owner?.ToString() ?? "-")))} Moral {w.S(Nation.DE).Morale:0}/{w.S(Nation.PL).Morale:0} Punkte {w.S(Nation.DE).Points:0}/{w.S(Nation.PL).Points:0} Männer {w.S(Nation.DE).Men:0}/{w.S(Nation.PL).Men:0} Armee {w.ArmySize(Nation.DE)}/{w.ArmySize(Nation.PL)} DE[{string.Join(" ", w.Units.Where(u => u.Side == Nation.DE && u.Lorry == null).GroupBy(u => u.Ai.Task).Select(g => g.Key + "×" + g.Count()))}] PL[{string.Join(" ", w.Units.Where(u => u.Side == Nation.PL && u.Lorry == null).GroupBy(u => u.Ai.Task).Select(g => g.Key + "×" + g.Count()))}]"); worst = System.Math.Max(worst, sw.Elapsed.TotalMilliseconds - t0); k++;
    if (mode == "trace" && k % 200 == 0) { double q = w.Rng.Next(); Console.WriteLine($"{w.Time:0} n{w.Units.Count} x{H(w.Units.Sum(u => u.X)):0.###} m{H(w.Units.Sum(u => u.Men.Sum(s => s.X + s.Y))):0.###} s{H(w.Units.Sum(u => u.Supp)):0.###} DE{H(w.S(Nation.DE).Morale):0.###} PL{H(w.S(Nation.PL).Morale):0.###} r{q:0.000000}"); }
}
if (Environment.GetEnvironmentVariable("LOG") != null) foreach (var (t, text, side) in w.Messages) Console.WriteLine($"{t / 60:0.0} {side} {text}");
if (mode != "trace") { Console.WriteLine($"{seed}: {w.Winner ?? "-"} nach {w.Time / 60:0.0} min, Moral {w.S(Nation.DE).Morale:0}/{w.S(Nation.PL).Morale:0}, verloren {w.S(Nation.DE).Lost}/{w.S(Nation.PL).Lost}, {sw.Elapsed.TotalMilliseconds / k:0.00} ms je Schritt, max {worst:0} ms"); }
