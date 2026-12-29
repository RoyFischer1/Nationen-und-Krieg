using System;
using Godot;

namespace NationenUndKrieg;

/// <summary>Handgranate werfen: Gewehr in die Linke, Granate vom Koppel, abziehen, ausholen, aus Hüfte und Schulter werfen, nachschwingen</summary>
public partial class ManRig
{
    /// <summary>durchgehende Kurve ohne Halt an den Stützstellen</summary>
    static Vector3 Schwung(float t, params (float t, Vector3 v)[] k)
    {
        if (t <= k[0].t) return k[0].v; int n = k.Length; if (t >= k[n - 1].t) return k[n - 1].v; int i = 1; while (t > k[i].t) i++; Vector3 M(int j) => j == 0 || j == n - 1 ? Vector3.Zero : (k[j + 1].v - k[j - 1].v) / (k[j + 1].t - k[j - 1].t);
        float h = k[i].t - k[i - 1].t, q = (t - k[i - 1].t) / h, q2 = q * q, q3 = q2 * q; return (2 * q3 - 3 * q2 + 1) * k[i - 1].v + (q3 - 2 * q2 + q) * h * M(i - 1) + (3 * q2 - 2 * q3) * k[i].v + (q3 - q2) * h * M(i);
    }
    static float Schwung(float t, params (float t, float v)[] k) { var r = new (float, Vector3)[k.Length]; for (int i = 0; i < k.Length; i++) r[i] = (k[i].t, new Vector3(k[i].v, 0, 0)); return Schwung(t, r).X; }

    void Wurf()
    {
        const int N = 32; float len = (float)Sim.World.WurfDauer;
        // Loslassen bei t = 0.66
        Add("throw", N, len, u =>
        {
            float t = Math.Min(1, u * N / (N - 1f)); var p = new P0();
            p.Pel = Schwung(t, (0, V(0, 0.93f, 0)), (0.16f, V(-0.02f, 0.91f, 0.01f)), (0.34f, V(-0.07f, 0.88f, 0.03f)), (0.50f, V(-0.16f, 0.84f, 0.05f)), (0.60f, V(0.02f, 0.86f, 0.01f)), (0.68f, V(0.17f, 0.85f, -0.02f)), (0.80f, V(0.21f, 0.81f, -0.03f)), (0.92f, V(0.08f, 0.90f, 0)), (1, V(0, 0.93f, 0)));
            p.PB = RY(Schwung(t, (0, 0), (0.30f, -12), (0.50f, -38), (0.60f, -10), (0.70f, 16), (0.82f, 18), (1, 0))) * RZ(Schwung(t, (0, -2), (0.50f, 6), (0.70f, -10), (0.82f, -16), (1, -2)));
            p.CB = RY(Schwung(t, (0, 0), (0.18f, -14), (0.34f, -20), (0.50f, -62), (0.60f, -30), (0.68f, 12), (0.80f, 34), (0.90f, 14), (1, 0))) * RX(Schwung(t, (0, 0), (0.50f, 9), (0.66f, -12), (0.80f, -6), (1, 0))) * RZ(Schwung(t, (0, -4), (0.20f, -12), (0.36f, -6), (0.50f, 12), (0.60f, 4), (0.68f, -18), (0.80f, -42), (0.90f, -20), (1, -4)));
            p.HB = RY(Schwung(t, (0, 0), (0.16f, -10), (0.36f, 0), (1, 0))) * RZ(Schwung(t, (0, 0), (0.18f, -30), (0.30f, -26), (0.42f, 6), (0.62f, 0), (0.80f, -12), (1, 0)));
            p.FR = Schwung(t, (0, V(-0.03f, 0.07f, 0.11f)), (0.20f, V(-0.04f, 0.07f, 0.12f)), (0.29f, V(-0.16f, 0.13f, 0.15f)), (0.38f, V(-0.28f, 0.07f, 0.17f)), (0.56f, V(-0.28f, 0.07f, 0.17f)), (0.68f, V(-0.30f, 0.14f, 0.16f)), (0.80f, V(-0.24f, 0.17f, 0.14f)), (0.91f, V(-0.08f, 0.12f, 0.12f)), (1, V(-0.03f, 0.07f, 0.11f)));
            p.FL = Schwung(t, (0, V(0.02f, 0.07f, -0.11f)), (0.38f, V(0.02f, 0.07f, -0.11f)), (0.50f, V(0.20f, 0.20f, -0.13f)), (0.59f, V(0.44f, 0.07f, -0.13f)), (0.82f, V(0.44f, 0.07f, -0.13f)), (0.92f, V(0.20f, 0.13f, -0.12f)), (1, V(0.02f, 0.07f, -0.11f)));
            // Gewehr am Schwerpunkt in der Linken, beim Ausholen als Gegengewicht nach vorn
            p.W = Schwung(t, (0, V(0.17f, 1.10f, 0.11f)), (0.13f, V(0.10f, 1.00f, -0.12f)), (0.32f, V(0.12f, 0.98f, -0.16f)), (0.50f, V(0.26f, 1.10f, -0.28f)), (0.62f, V(0.16f, 1.02f, -0.34f)), (0.76f, V(-0.05f, 0.86f, -0.36f)), (0.90f, V(0.08f, 0.96f, -0.14f)), (1, V(0.17f, 1.10f, 0.11f)));
            p.WD = Schwung(t, (0, V(0.55f, 0.50f, -0.62f)), (0.32f, V(0.80f, 0.55f, -0.22f)), (0.50f, V(0.96f, 0.28f, -0.05f)), (0.76f, V(0.95f, -0.12f, 0.02f)), (1, V(0.55f, 0.50f, -0.62f))); p.Grip = Schwung(t, (0, 0.33f), (0.14f, 0.22f), (0.88f, 0.22f), (1, 0.33f));
            p.HR = Schwung(t, (0, V(0.155f, 1.055f, 0.11f)), (0.09f, V(0.12f, 0.96f, 0.22f)), (0.15f, V(0.10f, 0.91f, 0.24f)), (0.24f, V(0.30f, 1.16f, 0.04f)), (0.29f, V(0.31f, 1.18f, 0.03f)), (0.35f, V(0.16f, 1.24f, 0.24f)), (0.43f, V(-0.28f, 1.22f, 0.44f)), (0.51f, V(-0.58f, 1.34f, 0.32f)), (0.58f, V(-0.36f, 1.62f, 0.36f)), (0.62f, V(-0.02f, 1.78f, 0.34f)), (0.66f, V(0.42f, 1.72f, 0.20f)), (0.71f, V(0.68f, 1.34f, 0.02f)), (0.78f, V(0.58f, 0.86f, -0.16f)), (0.86f, V(0.36f, 0.84f, -0.02f)), (1, V(0.155f, 1.055f, 0.11f)));
            p.ER = Schwung(t, (0, V(-0.8f, -1, 0.4f)), (0.35f, V(-0.6f, -0.4f, 1)), (0.51f, V(-0.4f, -0.5f, 1)), (0.58f, V(0.5f, 0.3f, 1)), (0.66f, V(0.1f, -0.2f, 1)), (0.80f, V(-0.4f, 0.1f, 1)), (1, V(-0.8f, -1, 0.4f))); p.EL = V(-0.45f, -1, -0.45f); return Solve(p);
        });
        Add("throwK", N, len, u =>
        {
            float t = Math.Min(1, u * N / (N - 1f)); var p = Kneel(); float vor = Schwung(t, (0, 0), (0.50f, -0.09f), (0.68f, 0.12f), (0.80f, 0.14f), (1, 0)); p.Pel += V(vor, Schwung(t, (0, 0), (0.50f, 0.02f), (0.66f, 0.13f), (0.80f, 0.06f), (1, 0)), 0); p.FL.X += 0.06f * Schwung(t, (0, 0), (0.6f, 1), (0.8f, 1), (1, 0));
            p.CB = RY(Schwung(t, (0, 0), (0.20f, -14), (0.34f, -20), (0.50f, -58), (0.60f, -28), (0.68f, 12), (0.80f, 30), (1, 0))) * RZ(Schwung(t, (0, -8), (0.20f, -14), (0.36f, -8), (0.50f, 10), (0.60f, 2), (0.68f, -20), (0.80f, -40), (1, -8))); p.HB = RZ(Schwung(t, (0, 0), (0.18f, -26), (0.30f, -22), (0.42f, 5), (0.80f, -10), (1, 0)));
            p.W = Schwung(t, (0, V(0.24f, 0.74f, 0.10f)), (0.13f, V(0.12f, 0.60f, -0.14f)), (0.50f, V(0.24f, 0.70f, -0.28f)), (0.76f, V(0.0f, 0.52f, -0.34f)), (1, V(0.24f, 0.74f, 0.10f))); p.WD = Schwung(t, (0, V(0.8f, 0.28f, -0.35f)), (0.32f, V(0.85f, 0.45f, -0.2f)), (0.76f, V(0.97f, 0.05f, 0)), (1, V(0.8f, 0.28f, -0.35f))); p.Grip = 0.26f; float dy = p.Pel.Y - 0.93f;
            p.HR = Schwung(t, (0, V(0.22f, 0.70f, 0.10f)), (0.15f, V(0.04f, 0.50f, 0.22f)), (0.25f, V(0.27f, 0.74f, 0.04f)), (0.29f, V(0.28f, 0.75f, 0.03f)), (0.35f, V(0.12f, 0.80f, 0.24f)), (0.43f, V(-0.30f, 0.78f, 0.44f)), (0.51f, V(-0.58f, 0.90f, 0.32f)), (0.58f, V(-0.38f, 1.20f, 0.36f)), (0.62f, V(-0.06f, 1.40f, 0.34f)), (0.66f, V(0.36f, 1.36f, 0.20f)), (0.71f, V(0.60f, 1.00f, 0.02f)), (0.79f, V(0.50f, 0.52f, -0.10f)), (0.88f, V(0.32f, 0.56f, 0.02f)), (1, V(0.22f, 0.70f, 0.10f)));
            p.ER = Schwung(t, (0, V(-0.8f, -1, 0.4f)), (0.51f, V(-0.4f, -0.5f, 1)), (0.58f, V(0.5f, 0.3f, 1)), (0.66f, V(0.1f, -0.2f, 1)), (1, V(-0.8f, -1, 0.4f))); return Solve(p);
        });
        // liegend: auf den linken Ellbogen, der Arm schwingt seitlich hoch
        Add("throwL", N, len, u =>
        {
            float t = Math.Min(1, u * N / (N - 1f)); var p = Prone(); float h = Schwung(t, (0, 0), (0.18f, 0.25f), (0.40f, 0.8f), (0.54f, 1), (0.68f, 0.9f), (0.84f, 0.25f), (1, 0)); p.PB = RX(-22 * h) * RZ(-86 + 10 * h); p.Pel += V(0, 0.04f * h, 0);
            p.CB = RY(Schwung(t, (0, 0), (0.50f, -34), (0.60f, -14), (0.68f, 12), (0.80f, 10), (1, 0))) * RX(-26 * h) * RZ(-73 + 27 * h); p.HB = RZ(-6 + 6 * h); p.W = V(0.40f, 0.10f, -0.30f).Lerp(V(0.46f, 0.17f, 0.05f), Schwung(t, (0, 1), (0.14f, 0), (0.86f, 0), (1, 1))); p.WD = V(1, 0.02f, 0.05f); p.HL = V(0.36f, 0.06f, -0.24f); p.EL = V(-0.4f, -0.4f, -1);
            p.HR = Schwung(t, (0, V(0.40f, 0.13f, 0.06f)), (0.12f, V(0.02f, 0.14f, 0.32f)), (0.24f, V(0.38f, 0.24f, 0.02f)), (0.29f, V(0.38f, 0.25f, 0.0f)), (0.36f, V(0.22f, 0.30f, 0.26f)), (0.44f, V(-0.18f, 0.40f, 0.55f)), (0.52f, V(-0.36f, 0.62f, 0.56f)), (0.60f, V(-0.06f, 0.92f, 0.48f)), (0.66f, V(0.36f, 0.88f, 0.28f)), (0.73f, V(0.64f, 0.48f, 0.08f)), (0.82f, V(0.60f, 0.12f, 0.02f)), (1, V(0.40f, 0.13f, 0.06f)));
            p.ER = Schwung(t, (0, V(-0.2f, -1, 0.8f)), (0.52f, V(-0.4f, 0.1f, 1)), (0.62f, V(0.3f, 0.3f, 1)), (1, V(-0.2f, -1, 0.8f))); return Solve(p);
        });
    }
}
