using Godot;
using System;
using System.Collections.Generic;

namespace NationenUndKrieg;

/// <summary>Gefechtslärm ohne Tondateien: Klänge werden beim Start berechnet und räumlich abgespielt</summary>
public partial class Sound : Node3D
{
    readonly Dictionary<string, AudioStreamWav[]> bank = new(); readonly AudioStreamPlayer3D[] pool = new AudioStreamPlayer3D[40]; int next, budget; public bool Muted; public Func<Vector3> Ear = () => Vector3.Zero; readonly List<(double at, string k, Vector3 p)> wait = new(); double t; const int SR = 22050; readonly Random r = new(1);
    public override void _Ready()
    {
        for (int i = 0; i < pool.Length; i++) AddChild(pool[i] = new AudioStreamPlayer3D { UnitSize = 26, MaxDistance = 1600, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance, AttenuationFilterCutoffHz = 3500, AttenuationFilterDb = -20, MaxPolyphony = 1 });
        bank["shot"] = Make(4, 0.55f, (i, g) => Shot(g, 5200, 0.0028f, 0.09f, 0, 0.18f)); bank["cannon"] = Make(3, 1.3f, (i, g) => Shot(g, 2600, 0.012f, 0.30f, 85, 0.3f)); bank["gun"] = Make(3, 2.2f, (i, g) => Shot(g, 1500, 0.03f, 0.55f, 52, 0.35f)); bank["mortar"] = Make(2, 0.8f, (i, g) => Shot(g, 900, 0.02f, 0.12f, 120, 0.1f)); bank["boom"] = Make(4, 1.9f, (i, g) => Shot(g, 1300, 0.02f, 0.45f, 60, 0.4f)); bank["big"] = Make(3, 3.2f, (i, g) => Shot(g, 800, 0.04f, 0.8f, 42, 0.5f)); bank["click"] = Make(1, 0.05f, (i, g) => { var f = new float[(int)(SR * 0.05)]; for (int n = 0; n < f.Length; n++) f[n] = MathF.Sin(n * 0.35f) * MathF.Exp(-n / 160f) * 0.3f; return f; });
        AddChild(ui = new AudioStreamPlayer { VolumeDb = -14 });
    }
    AudioStreamPlayer ui = null!; public void Click() { if (Muted) return; ui.Stream = bank["click"][0]; ui.Play(); }
    float len; AudioStreamWav[] Make(int n, float l, Func<int, Random, float[]> f) { len = l; var o = new AudioStreamWav[n]; for (int i = 0; i < n; i++) { var s = f(i, new Random(i * 13 + (int)(l * 100))); var b = new byte[s.Length * 2]; for (int k = 0; k < s.Length; k++) { short q = (short)(Math.Tanh(s[k] * 1.6) * 30000); b[k * 2] = (byte)q; b[k * 2 + 1] = (byte)(q >> 8); } o[i] = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = SR, Data = b }; } return o; }
    /// <summary>Knall: scharfer Anstieg, gefiltertes Rauschen mit Ausklang, tiefer Wumms, Nachhall</summary>
    float[] Shot(Random g, float cut, float crack, float tail, float bass, float echo)
    {
        int n = (int)(SR * len); var o = new float[n]; float y = 0, y2 = 0, jit = 0.85f + 0.3f * (float)g.NextDouble(); for (int i = 0; i < n; i++) { float t = i / (float)SR, w = (float)g.NextDouble() * 2 - 1, e = MathF.Exp(-t / crack) * 1.3f + MathF.Exp(-t / (tail * jit)) * 0.55f, c = cut * (0.25f + 0.75f * MathF.Exp(-t / tail)), k = 1 - MathF.Exp(-6.283f * c / SR); y += (w - y) * k; y2 += (y - y2) * k; o[i] = (y2 * 1.9f + w * MathF.Exp(-t / 0.0015f) * 0.5f) * e; if (bass > 0) o[i] += MathF.Sin(6.283f * bass * (t - t * t * 0.35f / len)) * MathF.Exp(-t / (tail * 0.9f)) * 0.8f * Math.Min(1, t * 200); }
        foreach (var (d, a) in new[] { (0.11f, echo), (0.23f, echo * 0.6f), (0.41f, echo * 0.35f) }) { int s = (int)(d * jit * SR); float z = 0; for (int i = n - 1; i >= s; i--) o[i] += o[i - s] * a; for (int i = s; i < n; i++) { z += (o[i] - z) * 0.65f; o[i] = z; } } for (int i = 0; i < 400 && i < n; i++) o[n - 1 - i] *= i / 400f; return o;
    }
    public void At(string k, Vector3 p) { if (Muted) return; float d = p.DistanceTo(Ear()); if (d > (k == "shot" ? 420 : 1500)) return; if (wait.Count < 80) wait.Add((t + d / 340, k, p)); }
    public override void _Process(double dt)
    {
        t += dt; budget = 7; for (int i = 0; i < wait.Count && budget > 0; i++) if (wait[i].at <= t) { var (_, k, p) = wait[i]; wait.RemoveAt(i--); budget--; var b = bank[k]; var s = pool[next++ % pool.Length]; if (s.Playing && k == "shot") s = pool[next++ % pool.Length]; s.Position = p; s.Stream = b[r.Next(b.Length)]; s.PitchScale = 0.9f + 0.2f * (float)r.NextDouble(); s.VolumeDb = k switch { "shot" => -9, "cannon" => 0, "gun" => 6, "mortar" => -4, "boom" => 3, "big" => 8, _ => 0 }; s.Play(); }
    }
}
