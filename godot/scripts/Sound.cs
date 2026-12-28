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
        bank["shot"] = Make(4, 0.55f, (i, g) => Shot(g, 5200, 0.0028f, 0.09f, 0, 0.18f)); bank["smg"] = Make(3, 0.22f, (i, g) => Shot(g, 2600, 0.0022f, 0.045f, 170, 0.05f)); bank["cannon"] = Make(3, 1.3f, (i, g) => Shot(g, 2600, 0.012f, 0.30f, 85, 0.3f)); bank["gun"] = Make(3, 2.2f, (i, g) => Shot(g, 1500, 0.03f, 0.55f, 52, 0.35f)); bank["mortar"] = Make(2, 0.8f, (i, g) => Shot(g, 900, 0.02f, 0.12f, 120, 0.1f)); bank["boom"] = Make(4, 1.9f, (i, g) => Shot(g, 1300, 0.02f, 0.45f, 60, 0.4f)); bank["big"] = Make(3, 3.2f, (i, g) => Shot(g, 800, 0.04f, 0.8f, 42, 0.5f)); bank["click"] = Make(1, 0.05f, (i, g) => { var f = new float[(int)(SR * 0.05)]; for (int n = 0; n < f.Length; n++) f[n] = MathF.Sin(n * 0.35f) * MathF.Exp(-n / 160f) * 0.3f; return f; });
        // Feuerstösse als Ganzes gerechnet: MG 34 etwa 14 Schuss je Sekunde, ckm und rkm 9 bis 10, 2 cm rund 5
        foreach (var (k, gap, cut, bass, tail) in new[] { ("mg1", 0.068f, 4300f, 150f, 0.045f), ("mg2", 0.10f, 3300f, 115f, 0.055f), ("mg3", 0.21f, 2400f, 80f, 0.13f) }) foreach (int c in k == "mg3" ? new[] { 2, 3, 4, 5 } : new[] { 4, 6, 8, 11, 14, 17, 19 }) { int cc = c; bank[k + "_" + c] = Make(2, gap * c + 0.75f, (i, g) => BurstWave(g, cc, gap, cut, bass, tail)); }
        bank["flamme"] = Make(2, 2.1f, (i, g) => { var o = new float[(int)(SR * len)]; float a = 0, b = 0, c = 0; for (int n = 0; n < o.Length; n++) { float t = n / (float)SR, w = (float)g.NextDouble() * 2 - 1, env = Math.Min(1, t / 0.12f) * Math.Min(1, (len - t) / 0.55f); a += (w - a) * (0.10f + 0.03f * MathF.Sin(t * 11 + i)); b += (a - b) * 0.18f; c += (w - c) * 0.012f; o[n] = env * (b * 1.5f + c * 3.2f + (w - a) * 0.05f) * (0.85f + 0.15f * MathF.Sin(t * 37 + 3 * MathF.Sin(t * 9))); } return o; }); bank["thud"] = Make(3, 0.4f, (i, g) => Shot(g, 700, 0.01f, 0.07f, 90, 0)); bank["clang"] = Make(4, 0.9f, (i, g) => Ring(g, 620 + 170 * i, 0.22f, 0.5f)); bank["ping"] = Make(4, 0.35f, (i, g) => Ring(g, 1900 + 500 * i, 0.07f, 0.25f));
        bank["zing"] = Make(4, 0.55f, (i, g) => { var o = new float[(int)(SR * len)]; float ph = 0, f0 = 2600 + 500 * i, y = 0; for (int n = 0; n < o.Length; n++) { float t = n / (float)SR, q = t / len; ph += 6.283f * f0 * (1 - 0.62f * q) * (1 + 0.02f * MathF.Sin(t * 160)) / SR; y += ((float)g.NextDouble() * 2 - 1 - y) * 0.5f; o[n] = (MathF.Sin(ph) * 0.35f + y * 0.25f) * MathF.Min(1, t * 90) * (1 - q) * (1 - q) * 0.6f; } return o; });
        bank["whistle"] = Make(2, 1.15f, (i, g) => { var o = new float[(int)(SR * len)]; float ph = 0, y = 0; for (int n = 0; n < o.Length; n++) { float t = n / (float)SR, q = t / len; ph += 6.283f * (1500 - 820 * q + 60 * i) / SR; y += ((float)g.NextDouble() * 2 - 1 - y) * 0.35f; o[n] = (MathF.Sin(ph) * 0.22f + y * 0.5f) * q * q * MathF.Min(1, (1 - q) * 12); } return o; });
        AddChild(ui = new AudioStreamPlayer { VolumeDb = -14 });
    }
    AudioStreamPlayer ui = null!; public void Click() { if (Muted) return; ui.Stream = bank["click"][0]; ui.Play(); }
    float len; AudioStreamWav[] Make(int n, float l, Func<int, Random, float[]> f) { len = l; var o = new AudioStreamWav[n]; for (int i = 0; i < n; i++) { var s = f(i, new Random(i * 13 + (int)(l * 100))); var b = new byte[s.Length * 2]; for (int k = 0; k < s.Length; k++) { short q = (short)(Math.Tanh(s[k] * 1.6) * 30000); b[k * 2] = (byte)q; b[k * 2 + 1] = (byte)(q >> 8); } o[i] = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = SR, Data = b }; } return o; }
    float[] BurstWave(Random g, int c, float gap, float cut, float bass, float tail)
    {
        int n = (int)(SR * len); var o = new float[n]; for (int j = 0; j < c; j++)
        {
            int s = (int)(SR * gap * (j + 0.05f * (float)g.NextDouble())); float y = 0, y2 = 0, amp = 0.85f + 0.25f * (float)g.NextDouble(); int m = Math.Min(n - s, (int)(SR * 0.28f)); for (int i = 0; i < m; i++) { float t = i / (float)SR, w = (float)g.NextDouble() * 2 - 1, k = 1 - MathF.Exp(-6.283f * cut * (0.3f + 0.7f * MathF.Exp(-t / 0.02f)) / SR); y += (w - y) * k; y2 += (y - y2) * k; o[s + i] += amp * ((y2 * 1.9f + w * MathF.Exp(-t / 0.0012f) * 0.6f) * (MathF.Exp(-t / 0.004f) * 1.4f + MathF.Exp(-t / tail) * 0.5f) + MathF.Sin(6.283f * bass * t) * MathF.Exp(-t / (tail * 0.8f)) * 0.75f * Math.Min(1, t * 400)); }
        }
        foreach (var (d, a) in new[] { (0.13f, 0.2f), (0.29f, 0.13f) }) { int s = (int)(d * SR); for (int i = s; i < n; i++) o[i] += o[i - s] * a * 0.7f; } for (int i = 0; i < 2000 && i < n; i++) o[n - 1 - i] *= i / 2000f; return o;
    }
    float[] Ring(Random g, float f, float tail, float noise) { int n = (int)(SR * len); var o = new float[n]; var pr = new[] { 1f, 1.83f, 2.71f, 3.94f, 5.2f }; for (int i = 0; i < n; i++) { float t = i / (float)SR, v = 0; for (int j = 0; j < pr.Length; j++) v += MathF.Sin(6.283f * f * pr[j] * t + j) * MathF.Exp(-t / (tail / (1 + j * 0.6f))) / (1 + j * 0.5f); o[i] = v * 0.3f + ((float)g.NextDouble() * 2 - 1) * MathF.Exp(-t / 0.006f) * noise * 2; } return o; }
    /// <summary>Feuerstoss: art 1 = MG 34, 2 = ckm/rkm, 3 = 2 cm</summary>
    public void Burst(int art, int n, Vector3 p) { int[] c = art == 3 ? new[] { 2, 3, 4, 5 } : new[] { 4, 6, 8, 11, 14, 17, 19 }; int best = c[0]; foreach (int q in c) if (Math.Abs(q - n) < Math.Abs(best - n)) best = q; At($"mg{art}_{best}", p); }
    /// <summary>Knall: scharfer Anstieg, gefiltertes Rauschen mit Ausklang, tiefer Wumms, Nachhall</summary>
    float[] Shot(Random g, float cut, float crack, float tail, float bass, float echo)
    {
        int n = (int)(SR * len); var o = new float[n]; float y = 0, y2 = 0, jit = 0.85f + 0.3f * (float)g.NextDouble(); for (int i = 0; i < n; i++) { float t = i / (float)SR, w = (float)g.NextDouble() * 2 - 1, e = MathF.Exp(-t / crack) * 1.3f + MathF.Exp(-t / (tail * jit)) * 0.55f, c = cut * (0.25f + 0.75f * MathF.Exp(-t / tail)), k = 1 - MathF.Exp(-6.283f * c / SR); y += (w - y) * k; y2 += (y - y2) * k; o[i] = (y2 * 1.9f + w * MathF.Exp(-t / 0.0015f) * 0.5f) * e; if (bass > 0) o[i] += MathF.Sin(6.283f * bass * (t - t * t * 0.35f / len)) * MathF.Exp(-t / (tail * 0.9f)) * 0.8f * Math.Min(1, t * 200); }
        foreach (var (d, a) in new[] { (0.11f, echo), (0.23f, echo * 0.6f), (0.41f, echo * 0.35f) }) { int s = (int)(d * jit * SR); float z = 0; for (int i = n - 1; i >= s; i--) o[i] += o[i - s] * a; for (int i = s; i < n; i++) { z += (o[i] - z) * 0.65f; o[i] = z; } } for (int i = 0; i < 400 && i < n; i++) o[n - 1 - i] *= i / 400f; return o;
    }
    public void At(string k, Vector3 p) { if (Muted) return; float d = p.DistanceTo(Ear()); if (d > (k is "shot" or "smg" ? 420 : k is "thud" or "ping" or "zing" ? 160 : k.StartsWith("mg") ? 900 : k is "clang" or "whistle" ? 450 : 1500)) return; if (wait.Count < 80) wait.Add((t + d / 340, k, p)); }
    public override void _Process(double dt)
    {
        t += dt; budget = 7; for (int i = 0; i < wait.Count && budget > 0; i++) if (wait[i].at <= t) { var (_, k, p) = wait[i]; wait.RemoveAt(i--); budget--; var b = bank[k]; var s = pool[next++ % pool.Length]; if (s.Playing && k == "shot") s = pool[next++ % pool.Length]; s.Position = p; s.Stream = b[r.Next(b.Length)]; s.PitchScale = k.StartsWith("mg") ? 0.96f + 0.08f * (float)r.NextDouble() : 0.9f + 0.2f * (float)r.NextDouble(); s.VolumeDb = k.StartsWith("mg3") ? 1 : k.StartsWith("mg") ? -3 : k switch { "shot" => -7, "smg" => -9, "thud" => -8, "clang" => 0, "ping" => -9, "zing" => -11, "whistle" => -3, "cannon" => 0, "gun" => 6, "mortar" => -4, "boom" => 3, "big" => 8, _ => 0 }; s.Play(); }
    }
}
