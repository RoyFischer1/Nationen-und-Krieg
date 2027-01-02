using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>Flugzeuge im Gefecht: Lage aus der Simulation, fallende Bomben, Rauchfahnen, Mündungsblitze, Wracks, Motorengeräusch und Sirene</summary>
public partial class LuftBild : Node3D
{
    readonly World w; readonly Ground g; readonly Effects fx; readonly Sound snd; readonly Dictionary<int, LuftModell> da = new(); readonly Dictionary<Shot, MeshInstance3D> bomben = new(); readonly Dictionary<Fx, LuftModell> wracks = new(); readonly Random r = new(4); readonly Ton[] toene = new Ton[5];
    class Ton { public int Id; public float Laut; public AudioStreamPlayer3D Motor = null!, Heul = null!; }
    public LuftBild(World world, Ground ground, Effects effects, Sound sound) { w = world; g = ground; fx = effects; snd = sound; }
    public override void _Ready()
    {
        // Motor: Zündfolge mit Obertönen und Luftschraubenrauschen; Sirene des Stukas: schriller, leicht verstimmter Doppelton. Beide als nahtlose Schleife
        var m = Schleife(2.0f, 22050, (t, z) => { float a = 0; for (int i = 1; i <= 7; i++) a += MathF.Sin(6.28318f * 43 * i * t + i * 1.3f) * (i == 2 ? 0.55f : 0.42f / i); return a * (0.72f + 0.28f * MathF.Sin(6.28318f * 21.5f * t)) * 0.55f + z * 0.16f; }); var h = Schleife(2.0f, 22050, (t, z) => { float a = 0; foreach (var (f, s) in new[] { (640f, 0.42f), (648f, 0.34f), (1280f, 0.20f), (1921f, 0.12f), (2561f, 0.06f) }) a += MathF.Sin(6.28318f * f * t + 0.4f * MathF.Sin(6.28318f * 6 * t)) * s; return a * 0.6f + z * 0.05f; });
        for (int i = 0; i < toene.Length; i++) { AudioStreamPlayer3D P(AudioStream s, float u) { var p = new AudioStreamPlayer3D { Stream = s, UnitSize = u, MaxDistance = 2200, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance, AttenuationFilterCutoffHz = 4200, AttenuationFilterDb = -16, VolumeDb = -80 }; AddChild(p); return p; } toene[i] = new Ton { Motor = P(m, 48), Heul = P(h, 60) }; }
    }
    static AudioStreamWav Schleife(float len, int sr, Func<float, float, float> f)
    {
        int n = (int)(len * sr); var g = new Random(7); var rausch = new float[n]; float y = 0; for (int k = 0; k < 2; k++) for (int i = 0; i < n; i++) { y += ((float)g.NextDouble() * 2 - 1 - y) * 0.22f; rausch[i] = y * 2.2f; } for (int i = 0; i < 2000; i++) { float q = i / 2000f; rausch[n - 2000 + i] = rausch[n - 2000 + i] * (1 - q) + rausch[0] * q; }
        var b = new byte[n * 2]; for (int i = 0; i < n; i++) { short q = (short)(Math.Tanh(f(i / (float)sr, rausch[i])) * 29000); b[i * 2] = (byte)q; b[i * 2 + 1] = (byte)(q >> 8); } return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = sr, Data = b, LoopMode = AudioStreamWav.LoopModeEnum.Forward, LoopBegin = 0, LoopEnd = n };
    }
    static double Mix(double a, double b, double t) => a + (b - a) * t;
    static Transform3D Lage(Vector3 p, double h, double nick, double roll) => new(new Basis(Vector3.Up, -(float)h) * new Basis(Vector3.Back, (float)nick) * new Basis(Vector3.Right, (float)roll), p);
    /// <summary>Ort eines Flugzeugs im Bild, zwischen zwei Simulationsschritten</summary>
    public static Vector3 Ort(Flieger f, float a) => new((float)Mix(f.PX, f.X, a), (float)Mix(f.PH0, f.H0, a), (float)Mix(f.PY, f.Y, a));
    float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
    public void Update(float a, float dt, float sim, bool steht)
    {
        foreach (var f in w.Flieger)
        {
            if (!f.Oben) { if (da.Remove(f.Id, out var alt)) alt.QueueFree(); continue; } if (!da.TryGetValue(f.Id, out var m)) { AddChild(da[f.Id] = m = new LuftModell(f.M, w.Year, w.Map.Dry, f.Id % 5)); }
            var p = Ort(f, a); m.Transform = Lage(p, f.PH + M.AngleDiff(f.H, f.PH) * a, Mix(f.PNick, f.Nick, a), Mix(f.PRoll, f.Roll, a)); for (int i = 0; i < m.Last.Count; i++) m.Last[i].Visible = i >= m.Last.Count - f.Bomben; if (sim <= 0) continue; var b = m.Transform.Basis; var v = b.X * (float)f.V;
            if (f.MgBis > w.Time && r.NextDouble() < 0.7) foreach (var q in m.Rohr) fx.Add(p + b * q, v, 0.05f, 0.25f, 0.55f, new Color(1, 0.72f, 0.32f, 0.9f), 6, 0);
            float hp = (float)(f.Hp / f.M.Hp); int n = f.Z == LZ.Absturz ? 3 : f.Brennt > 0 ? 2 : hp < 0.55f ? 1 : 0; for (int i = 0; i < n; i++) { var q = p - v * sim * (i / (float)n) + b.X * 1.5f; bool feuer = f.Brennt > 0; fx.Add(q, v * 0.05f + new Vector3(R(-0.8f, 0.8f), R(-0.3f, 0.8f), R(-0.8f, 0.8f)), R(3, 6), feuer ? 0.9f : 0.5f, feuer ? R(4, 7) : R(1.8f, 3), feuer ? new Color(0.03f, 0.028f, 0.027f, 0.55f) : new Color(0.55f, 0.56f, 0.58f, 0.25f), 0, 0.5f, 0.2f); if (feuer) fx.Add(q, v * 0.6f, R(0.15f, 0.4f), 0.9f, R(0.3f, 0.6f), new Color(1, 0.45f, 0.10f, 0.8f), 5, 0.5f); }
        }
        foreach (int id in da.Keys.Where(id => !w.Flieger.Exists(f => f.Id == id)).ToList()) { da[id].QueueFree(); da.Remove(id); }
        // fallende Bomben, Spitze in Flugrichtung
        foreach (var s in w.Shots) if (s.Bombe > 0 && !s.Dead) { if (!bomben.TryGetValue(s, out var n)) AddChild(bomben[s] = n = new MeshInstance3D { Mesh = LuftModell.BombeNetz(s.Bombe) }); var p = new Vector3((float)Mix(s.PX, s.X, a), (float)Mix(s.PZ, s.Z, a), (float)Mix(s.PY, s.Y, a)); n.Transform = Lage(p, Math.Atan2(s.VY, s.VX), Math.Atan2(s.VZ, M.Hyp(s.VX, s.VY)), s.Nr * 0.7); }
        foreach (var s in bomben.Keys.Where(s => s.Dead || !w.Shots.Contains(s)).ToList()) { bomben[s].QueueFree(); bomben.Remove(s); }
        foreach (var f in w.FxList) if (f.Kind == "flugwrack" && !wracks.ContainsKey(f) && Luftmuster.Von_(f.DefId!) is { } mu) { var m = new LuftModell(mu, w.Year, w.Map.Dry) { Transform = Lage(g.At(f.X0, f.Y0) + Vector3.Up * 0.35f, f.Heading, -0.14, f.UnitId % 2 == 0 ? 0.20 : -0.17) }; m.Russ(0.92f); m.Laufen(false); foreach (var s in m.Schrauben) s.Visible = false; foreach (var s in m.Last) s.Visible = false; AddChild(m); wracks[f] = m; }
        Toene(dt, steht, a);
    }
    void Toene(float dt, bool steht, float a)
    {
        var ohr = snd.Ear(); var l = steht || snd.Muted ? new List<Flieger>() : w.Flieger.Where(f => f.Oben).OrderBy(f => Ort(f, a).DistanceSquaredTo(ohr)).Take(toene.Length).ToList();
        foreach (var t in toene) { var f = l.Find(q => q.Id == t.Id); if (f == null) { t.Laut = Mathf.MoveToward(t.Laut, 0, dt * 2); if (t.Laut <= 0 && t.Id != 0) { t.Id = 0; t.Motor.Stop(); t.Heul.Stop(); } } else { t.Laut = Mathf.MoveToward(t.Laut, 1, dt * 1.5f); var p = Ort(f, a); var v = new Vector3(MathF.Cos((float)f.H), 0, MathF.Sin((float)f.H)) * (float)f.V; float zu = v.Dot((ohr - p).Normalized()), dop = Mathf.Clamp(340 / (340 - zu), 0.75f, 1.35f), last = Mathf.Clamp((float)f.V / 110, 0.7f, 1.35f); t.Motor.Position = t.Heul.Position = p; t.Motor.PitchScale = dop * last * (f.M.Jaeger ? 1.16f : 0.92f); t.Heul.PitchScale = dop * Mathf.Clamp((float)f.V / 120, 0.5f, 1.2f); t.Heul.VolumeDb = Mathf.MoveToward(t.Heul.VolumeDb, f.Sirene && f.M.Modell == "ju87" || f.Z == LZ.Absturz ? -4 : -80, dt * (f.Sirene ? 120 : 60)); } t.Motor.VolumeDb = t.Laut <= 0.01f ? -80 : Mathf.LinearToDb(t.Laut) - 3; l.RemoveAll(q => q.Id == t.Id); }
        foreach (var f in l) { var t = Array.Find(toene, q => q.Id == 0); if (t == null) break; t.Id = f.Id; t.Laut = 0.02f; t.Motor.Position = t.Heul.Position = Ort(f, a); t.Heul.VolumeDb = -80; t.Motor.Play((float)r.NextDouble()); t.Heul.Play((float)r.NextDouble()); }
    }
}
