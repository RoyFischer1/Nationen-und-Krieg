using Godot;
using System;
using System.Threading.Tasks;

namespace NationenUndKrieg;

/// <summary>Himmel je Schauplatz. Das Wolkenbild wird einmal gerechnet: Rauschen auf einer Wolkenebene, von der Sonne her beleuchtet, unten grau</summary>
public class Himmel
{
    public readonly ShaderMaterial Mat = new() { Shader = GD.Load<Shader>("res://shaders/himmel.gdshader") }; readonly ImageTexture?[] bild = new ImageTexture?[4];
    public Color SkyTopColor { set => Mat.SetShaderParameter("oben", value); } public Color SkyHorizonColor { set { Mat.SetShaderParameter("horizont", value); Mat.SetShaderParameter("dunst", value.Lightened(0.12f)); } } public Color GroundHorizonColor { set => Mat.SetShaderParameter("boden_h", value); } public Color GroundBottomColor { set => Mat.SetShaderParameter("boden", value); }
    /// <summary>art: 0 Polen (Haufenwolken im Spätsommer), 1 Nordafrika (dünne Schleier), 2 Ukraine (kleine Schönwetterwolken)</summary>
    public void Wolken(int art, Vector3 sonne)
    {
        Mat.SetShaderParameter("wolken", bild[art] ??= Rechnen(art, sonne)); Mat.SetShaderParameter("deckung", art == 1 ? 0.55f : art == 3 ? 0.80f : 0.95f);
    }
    static ImageTexture Rechnen(int art, Vector3 sonne)
    {
        const int B = 2048, H = 512; var px = new byte[B * H * 4]; var n = new FastNoiseLite { Seed = 77 + art, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Frequency = 1, FractalOctaves = 6, FractalGain = 0.52f, FractalLacunarity = 2.1f }; var gr = new FastNoiseLite { Seed = 5 + art, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Frequency = 1, FractalOctaves = 2 }; var so = new Vector2(sonne.X, sonne.Z).Normalized();
        float Dicht(float x, float z) => art switch { 1 => n.GetNoise2D(x * 0.22f + z * 0.05f, z * 0.85f) * 0.8f + gr.GetNoise2D(x * 0.10f, z * 0.10f) * 0.5f, 3 => n.GetNoise2D(x * 0.30f + z * 0.08f, z * 0.52f) * 0.75f + gr.GetNoise2D(x * 0.09f + 2, z * 0.09f) * 0.7f, 0 => n.GetNoise2D(x * 0.42f, z * 0.42f) + gr.GetNoise2D(x * 0.13f + 9, z * 0.13f) * 0.55f, _ => n.GetNoise2D(x * 0.70f, z * 0.70f) + gr.GetNoise2D(x * 0.16f + 4, z * 0.16f) * 0.60f };
        var (ab, voll) = art switch { 0 => (0.10f, 0.26f), 1 => (0.02f, 0.75f), 3 => (-0.22f, 0.62f), _ => (0.17f, 0.24f) };
        Parallel.For(0, H, j =>
        {
            float pol = (j + 0.5f) / H * Mathf.Pi / 2, y = MathF.Cos(pol), r = MathF.Sin(pol); for (int i = 0; i < B; i++)
            {
                // SKY_COORDS: u = atan(x, -z) / 2π + 0,5
                float a = ((i + 0.5f) / B - 0.5f) * Mathf.Tau, dx = MathF.Sin(a) * r, dz = -MathF.Cos(a) * r, k = 1f / (y + 0.10f), x = dx * k * 2.2f, z = dz * k * 2.2f; float d = Dicht(x, z), al = Mathf.SmoothStep(ab, ab + voll, d); if (al <= 0) { int o0 = (j * B + i) * 4; px[o0] = px[o0 + 1] = px[o0 + 2] = 230; continue; }
                // Dicke Richtung Sonne und die Höhe der Wolke geben Licht und graue Unterseite
                float hin = Math.Max(0, Dicht(x + so.X * 0.16f, z + so.Y * 0.16f) - ab) + 0.7f * Math.Max(0, Dicht(x + so.X * 0.42f, z + so.Y * 0.42f) - ab), eig = Math.Max(0, d - ab); float licht = art == 1 ? 0.95f : art == 3 ? Mathf.Clamp(0.92f - 0.30f * hin - 0.20f * eig, 0.5f, 1) : Mathf.Clamp(1.06f - 0.62f * hin - 0.42f * eig, 0.42f, 1); var c = new Color(0.60f, 0.635f, 0.69f).Lerp(new Color(0.985f, 0.965f, 0.935f), licht); int o = (j * B + i) * 4; px[o] = (byte)(c.R * 255); px[o + 1] = (byte)(c.G * 255); px[o + 2] = (byte)(c.B * 255); px[o + 3] = (byte)(al * 255);
            }
        });
        // Naht: die Ebene schliesst sich von selbst, weil x und z aus dem Winkel kommen
        return ImageTexture.CreateFromImage(Image.CreateFromData(B, H, false, Image.Format.Rgba8, px));
    }
}
