using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;
using static NationenUndKrieg.MeshKit;

namespace NationenUndKrieg;

/// <summary>Ansicht der Karte Ukraine: Pappeln und Laubbäume, Weizen und Sonnenblumen als Pflanzen, Flechtzäune</summary>
public partial class Ground
{
    bool Steppe => M.Steppe; byte[] bC = Array.Empty<byte>();

    void SteppeTrees()
    {
        var r = new RandomNumberGenerator { Seed = 78 }; Kind K(Func<bool, Mesh> f) => new() { Hi = f(false), Lo = f(true) }; Color b0 = new(0.075f, 0.105f, 0.035f), b1 = new(0.19f, 0.20f, 0.075f);
        var papp = new[] { K(l => Baum.Pappel(41, l)), K(l => Baum.Pappel(42, l)), K(l => Baum.Pappel(43, l)) }; var laub = new[] { K(l => Baum.Laub(5, 1, l)), K(l => Baum.Laub(6, 1, l)), K(l => Baum.Laub(4, 0, l)) }; var obst = new[] { K(l => Baum.Obst(8, l)), K(l => Baum.Obst(15, l)) }; var bush = new[] { K(l => Baum.Busch(9, new(1.1f, 1.2f, 1.1f), 90, l, b0, b1)), K(l => Baum.Busch(10, new(0.8f, 0.7f, 0.8f), 60, l, b0, b1, 4)) };
        vt.AddRange(M.Trees); for (int cy = 0; cy < M.H; cy++) for (int cx = 0; cx < M.W; cx++) if (M.Terrain[cy * M.W + cx] == GameMap.FOREST) for (int i = 0; i < 4; i++) { float x = (cx + r.Randf()) * 25, z = (cy + r.Randf()) * 25; if (RoadDist(x, z) > 6 && !M.ImHaus(x, z, 2)) vt.Add(new Sim.Tree { X = x, Y = z, R = r.RandfRange(3, 5.5f) }); }
        var streifen = new HashSet<(int, int)>(M.Schutz.Select(p => ((int)(p.X * 4), (int)(p.Y * 4))));
        for (int i = 0; i < vt.Count; i++)
        {
            var t = vt[i]; bool wood = M.TerrainAt(t.X, t.Y) == GameMap.FOREST, str = streifen.Contains(((int)(t.X * 4), (int)(t.Y * 4))); var k = t.Conifer ? papp[i % 3] : wood || str || t.R > 3.5 ? laub[i % 7 == 0 ? 2 : i % 2] : obst[i % 2]; float s = t.Conifer ? 0.78f + (float)t.R * 0.075f : str ? 0.36f + (float)t.R * 0.055f : wood || t.R > 3.5 ? 0.66f + (float)t.R * 0.05f : (float)t.R / 2.4f;
            k.List.Add((At(t.X, t.Y), r.Randf() * Mathf.Tau, s, i)); int key = ((int)t.X >> 3) * 4096 + ((int)t.Y >> 3); if (!treeGrid.TryGetValue(key, out var l)) treeGrid[key] = l = new(); l.Add(i);
        }
        for (int cy = 0; cy < M.H; cy++) for (int cx = 0; cx < M.W; cx++) if (M.Terrain[cy * M.W + cx] == GameMap.FOREST) for (int i = 0; i < 5; i++) { float x = (cx + r.Randf()) * 25, z = (cy + r.Randf()) * 25; if (RoadDist(x, z) < 6 || Ploughed(x, z)) continue; bush[i % 2].List.Add((At(x, z), r.Randf() * 6.28f, r.RandfRange(0.6f, 1.15f), -1)); }
        if (M.River.Count > 0) for (int i = 0; i < 500; i++) { float z = r.Randf() * D, x = (float)M.River.OrderBy(p => Math.Abs(p.Y - z)).First().X + (r.Randf() < 0.5f ? -1 : 1) * r.RandfRange(30, 44); if (Flow.Dist(x, z) < 31 || RoadDist(x, z) < 8 || x < 0 || x > W) continue; bush[i % 2].List.Add((At(x, z), r.Randf() * 6.28f, r.RandfRange(0.5f, 1.2f), -1)); }
        foreach (var k in papp.Concat(laub).Concat(bush).Concat(obst)) Tiles(k, 60, 105);
        foreach (var k in papp.Concat(laub)) k.List.Clear(); int fi = 0; foreach (var (p, s) in farTrees) { fi++; (fi % 6 == 0 ? papp[0] : laub[fi % 2]).List.Add((p, s * 5, s, -1)); } foreach (var k in new[] { papp[0], laub[0], laub[1] }) { k.Hi = k.Lo; Tiles(k, 300, 0); }
    }

    // ------------------------------------------------------------ Kulturen

    const float KG = 2.5f, KZ = 30f; readonly Dictionary<(int, int), (MultiMesh[] m, int i, Transform3D t)> kultur = new(); readonly HashSet<(int, int)> platt = new(); public int Kulturzahl => kultur.Count;
    /// <summary>
    /// Weizen und Sonnenblumen in Kacheln von 2,5 m, ausgerichtet nach den Saatreihen. Je Block von 30 m gibt es bis zu drei Stufen:
    /// ganz nah jede Blüte einzeln, dann einfache Pflanzen, in der Ferne nur noch Blattwerk mit Blütentupfen; dahinter übernimmt die Bodenfarbe
    /// </summary>
    void Kulturen()
    {
        if (!Steppe) return; var arten = new (Mesh[][] stufe, float[] bis)[] { (new[] { new[] { Sonnenblumen(3, 0), Sonnenblumen(4, 0) }, new[] { Sonnenblumen(3, 1), Sonnenblumen(4, 1) }, new[] { Sonnenblumen(3, 2) } }, new[] { 17f + 21, 72f + 21, 230f }), (new[] { new[] { Weizen(5, false), Weizen(6, false) }, new[] { Weizen(5, true) } }, new[] { 20f + 21, 135f }) };
        double umax = 0.94 * W, vmax = 0.35 * W + 0.94 * D; var l = new Dictionary<(int art, int cx, int cz), List<((int, int) key, Transform3D t, int v)>>();
        for (int i = (int)(-0.35 * D / KG) - 1; i <= umax / KG; i++) for (int j = 0; j <= vmax / KG; j++)
        {
            double u = (i + 0.5) * KG, v = (j + 0.5) * KG; float x = (float)((0.94 * u + 0.35 * v) / 1.0061), z = (float)((-0.35 * u + 0.94 * v) / 1.0061); if (x < 3 || z < 3 || x > W - 3 || z > D - 3) continue; int a = Kultur(x, z, 1.7); if (a < 0) continue;
            var n = Normal(x, z); var fw = new Vector3(0.94f, 0, -0.35f).Normalized(); fw = (fw - n * n.Dot(fw)).Normalized(); int q = (int)(Hash(i, j) * 4); var b = new Basis(fw, n, fw.Cross(n)); if (a == 1 && (q & 1) == 1) b = b * new Basis(Vector3.Up, Mathf.Pi); float s = 0.90f + 0.20f * Hash(i / 5 + 31, j / 5); b = b * Basis.FromScale(new Vector3(1, s, 1)); var key = (a, (int)(x / KZ), (int)(z / KZ)); if (!l.TryGetValue(key, out var g)) l[key] = g = new(); g.Add(((i, j), new Transform3D(b, new Vector3(x, H(x, z), z)), q >> 1));
        }
        foreach (var ((a, cx, cz), g) in l)
        {
            var (stufe, bis) = arten[a]; var c = new Vector3((cx + 0.5f) * KZ, g.Average(q => q.t.Origin.Y), (cz + 0.5f) * KZ); var mm = new MultiMesh[g.Count][]; var nr = new int[g.Count]; for (int k = 0; k < g.Count; k++) mm[k] = new MultiMesh[stufe.Length];
            for (int st = 0; st < stufe.Length; st++) for (int v = 0; v < stufe[st].Length; v++)
            {
                var hier = Enumerable.Range(0, g.Count).Where(k => g[k].v % stufe[st].Length == v).ToList(); if (hier.Count == 0) continue; var m = MM(stufe[st][v], hier.Select(k => g[k].t with { Origin = g[k].t.Origin - c }).ToList());
                AddChild(new MultiMeshInstance3D { Multimesh = m, Position = c, VisibilityRangeBegin = st == 0 ? 0 : bis[st - 1], VisibilityRangeEnd = bis[st], CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); for (int q = 0; q < hier.Count; q++) { mm[hier[q]][st] = m; stufenNr[(m, g[hier[q]].key)] = q; }
            }
            for (int k = 0; k < g.Count; k++) kultur[g[k].key] = (mm[k], k, g[k].t with { Origin = g[k].t.Origin - c });
        }
    }
    readonly Dictionary<(MultiMesh, (int, int)), int> stufenNr = new();
    /// <summary>0 Sonnenblumen, 1 Weizen, sonst -1; rand = Abstand zum Feldweg</summary>
    int Kultur(double x, double z, double rand)
    {
        var f = M.FieldAt(x, z, out double e); if (f is not (Field.Sonne or Field.Weizen) || e < rand || RoadDist((float)x, (float)z) < 7.5f || !M.Arable(x, z) || M.VegAt(x, z) < 0.5) return -1; if (M.River.Count > 0 && Flow.Dist(x, z) < 64) return -1;
        if (M.ImHaus(x, z, 4) || M.PropsNear(x, z, 0.7).Any(p => p.Kind != "bush") || M.Hq.Any(q => M_.Hyp(q.X - x, q.Y - z) < 46) || M.Zones.Any(q => M_.Hyp(q.Site.X - x, q.Site.Y - z) < 13)) return -1; foreach (var y in M.Yards) if (M_.Hyp(y.X - x, y.Y - z) < Math.Max(y.W, y.H) * 0.72 + 2) return -1; return f == Field.Sonne ? 0 : 1;
    }
    /// <summary>Halme und Stängel im Umkreis knicken; weg = ganz verschwunden (Trichter, Graben)</summary>
    public void Knicken(float x, float z, float half, float wide, float h, bool weg)
    {
        if (kultur.Count == 0) return; float R = half + 1.8f; double u0 = x * 0.94 - z * 0.35, v0 = x * 0.35 + z * 0.94; float ch = MathF.Cos(h), sh = MathF.Sin(h);
        for (int i = (int)Math.Floor((u0 - R) / KG); i <= (u0 + R) / KG; i++) for (int j = (int)Math.Floor((v0 - R) / KG); j <= (v0 + R) / KG; j++)
        {
            if (platt.Contains((i, j)) && !weg || !kultur.TryGetValue((i, j), out var k)) continue; double u = (i + 0.5) * KG - u0, v = (j + 0.5) * KG - v0; float dx = (float)((0.94 * u + 0.35 * v) / 1.0061), dz = (float)((-0.35 * u + 0.94 * v) / 1.0061), a = dx * ch + dz * sh, q = -dx * sh + dz * ch; if (Math.Abs(a) > half + 0.6f || Math.Abs(q) > wide + 0.55f) continue;
            platt.Add((i, j)); var t = weg ? new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), Vector3.Down * 60) : k.t with { Basis = k.t.Basis * (M.FieldAt(x + dx, z + dz, out _) == Field.Sonne ? /* geknickt: Stängel liegen, Blätter hängen seitlich */ new Basis(new Vector3(0.42f, -0.22f, 0), new Vector3(0.80f, 0.20f, 0.10f), new Vector3(0, 0.10f, 0.85f)) : new Basis(new Vector3(1.05f, 0, 0), new Vector3(0.55f, 0.13f, 0), new Vector3(0, 0, 1.05f))) }; foreach (var m in k.m) if (m != null && stufenNr.TryGetValue((m, (i, j)), out int nr)) m.SetInstanceTransform(nr, t);
        }
    }
    /** wächst am Rand der Sichtweite sanft aus dem Boden, statt kachelweise aufzutauchen */ static ShaderMaterial Saat(float von, float bis) { var m = Plant(0.05f); m.SetShaderParameter("bunt", 0.22f); m.SetShaderParameter("fade_from", von); m.SetShaderParameter("fade_to", bis); m.SetShaderParameter("nur_hoehe", true); return m; }
    static readonly Color Blatt = new(0.072f, 0.118f, 0.030f), BlattH = new(0.150f, 0.195f, 0.052f), Gelb = new(0.62f, 0.385f, 0.020f), Korb = new(0.090f, 0.052f, 0.020f), Halmf = new(0.40f, 0.290f, 0.115f), Aehre = new(0.47f, 0.335f, 0.130f);
    /// <summary>
    /// drei Reihen Sonnenblumen, Köpfe nach Südosten, manche schwer nach unten geneigt. Unten im Bestand ist es dunkel, das ersetzt den Schattenwurf.
    /// stufe 0 = jedes Blatt und jede Zunge, 1 = einfache Pflanze mit Blütenscheibe, 2 = Blattwand mit Tupfen
    /// </summary>
    static Mesh Sonnenblumen(int seed, int stufe)
    {
        var k = new MeshKit(); var r = new Random(seed); float N() => (float)r.NextDouble(); Color Tief(Color c, float y) => c.Darkened(0.68f * MathF.Pow(1 - Mathf.Clamp(y / 1.35f, 0, 1), 1.3f)); void Tag(float y) => k.Tag = new Vector2(0, Math.Max(0, y) * 0.55f);
        for (int reihe = 0; reihe < 3; reihe++)
        {
            float zr = (reihe - 1) * 0.833f; if (stufe == 2)
            {
                // Ferne: gezackte Blattwand je Reihe, dazu die Blüten als Tupfen
                for (int i = 0; i < 4; i++) { float x0 = -KG / 2 + i * KG / 4, x1 = x0 + KG / 4, h = 1.15f + 0.20f * N(), vz = 0.24f; Color Erd(Color c) => c.Lerp(new Color(0.098f, 0.066f, 0.036f), 0.15f); k.N0 = new Vector3(0.2f, 1, 0.3f).Normalized(); Tag(0.6f); var m = new Vector3((x0 + x1) / 2, h, zr); k.Tri(new(x0 - 0.12f, 0.05f, zr + vz), new(x1 + 0.12f, 0.05f, zr + vz), m, Vector3.Up, Erd(Tief(Blatt, 0.80f))); k.Tri(new(x0 - 0.12f, 0.05f, zr - vz), m, new(x1 + 0.12f, 0.05f, zr - vz), Vector3.Up, Erd(Tief(Blatt, 0.70f))); k.Tri(new(x0, h * 0.62f, zr - vz), new(x1, h * 0.62f, zr + vz), m, Vector3.Up, Erd(BlattH.Darkened(0.20f))); }
            }
            for (int i = 0; i < 4; i++)
            {
                float x = -KG / 2 + (i + 0.5f + (N() - 0.5f) * 0.55f) * KG / 4, z = zr + (N() - 0.5f) * 0.14f, H = 1.40f + 0.46f * N(); var fuss = new Vector3(x, -0.12f, z); var neig = new Vector3((N() - 0.5f) * 0.14f, 0, (N() - 0.5f) * 0.14f); var hals = fuss + neig + Vector3.Up * (H + 0.05f); float dreh = 0.72f + 0.9f * (N() - 0.5f), tief = N() < 0.35f ? -0.25f - 0.35f * N() : 0.12f + 0.40f * N(); var blick = new Vector3(MathF.Cos(dreh), tief, MathF.Sin(dreh)).Normalized(); var kopf = hals + new Vector3(blick.X, 0, blick.Z) * 0.07f + Vector3.Up * (tief < 0 ? -0.02f : 0.02f); float R0 = 0.066f + 0.026f * N(), R1 = R0 + 0.070f + 0.015f * N(); var ux = blick.Cross(Vector3.Up).Normalized(); var uy = ux.Cross(blick); Vector3 Rd(float w0, float rr) => kopf + (ux * MathF.Cos(w0) + uy * MathF.Sin(w0)) * rr;
                if (stufe == 2) { Tag(H); k.N0 = (blick + Vector3.Up * 0.4f).Normalized(); float q = R1 * 1.25f; k.Quad(Rd(0.8f, q), Rd(2.37f, q), Rd(3.94f, q), Rd(5.51f, q), blick, Gelb.Darkened(0.16f + 0.12f * N())); continue; }
                bool hi = stufe == 0; float w = hi ? 0.0145f : 0.024f;
                foreach (var s in hi ? new[] { Vector3.Right, Vector3.Back } : new[] { new Vector3(0.7f, 0, 0.7f) })
                {
                    // Stängel unten im Schatten, oben hell; der Hals biegt sich zum Kopf
                    k.N0 = (Vector3.Up + s).Normalized(); var mi = fuss.Lerp(hals, 0.5f); Tag(0); k.Quad(fuss - s * w, fuss + s * w, mi + s * w * 0.9f, mi - s * w * 0.9f, Vector3.Up, Tief(Blatt, 0.30f)); Tag(H * 0.6f); k.Quad(mi - s * w * 0.9f, mi + s * w * 0.9f, hals + s * w * 0.7f, hals - s * w * 0.7f, Vector3.Up, Tief(BlattH.Darkened(0.1f), 1.0f)); if (hi) { Tag(H); k.Quad(hals - s * w * 0.7f, hals + s * w * 0.7f, kopf + s * w * 0.6f, kopf - s * w * 0.6f, Vector3.Up, BlattH.Darkened(0.1f)); }
                }
                // Herzblätter an Stielen: breit am Ansatz, spitz, zur Spitze hin hängend; oben kleiner und steiler
                int nb = hi ? 9 : 7; for (int b = 0; b < nb; b++)
                {
                    float t = 0.20f + 0.70f * b / (nb - 1f), a = b * 2.4f + x * 9 + z * 5, L = (hi ? 0.31f : 0.33f) * (1.18f - 0.52f * t) * (0.9f + 0.2f * N()), br = L * (hi ? 0.44f : 0.40f); var p = fuss.Lerp(hals, t); var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var sd = new Vector3(-d.Z, 0, d.X); float auf = 0.10f + 0.10f * t; var an = p + d * L * 0.22f + Vector3.Up * auf * 0.8f; var m = p + d * L * 0.62f + Vector3.Up * auf; var e = p + d * L * 1.22f + Vector3.Up * (auf - 0.16f - 0.10f * N()); var c = Tief(Blatt.Lerp(BlattH, 0.20f + 0.65f * t + 0.25f * (N() - 0.5f)), p.Y); var c2 = c.Darkened(0.14f); Tag(p.Y); k.N0 = (Vector3.Up + d * 0.40f).Normalized();
                    if (!hi) { k.Tri(p, m + sd * br, e, Vector3.Up, c); k.Tri(p, e, m - sd * br, Vector3.Up, c2); continue; }
                    var l0 = an + sd * br * 0.95f + Vector3.Up * 0.02f; var r0 = an - sd * br * 0.95f + Vector3.Up * 0.02f; var l1 = m + sd * br * 0.72f + Vector3.Up * 0.015f; var r1 = m - sd * br * 0.72f + Vector3.Up * 0.015f; k.Tri(p, l0, an, Vector3.Up, c); k.Tri(p, an, r0, Vector3.Up, c2); k.Quad(an, l0, l1, m, Vector3.Up, c); k.Quad(an, m, r1, r0, Vector3.Up, c2); k.Tri(m, l1, e, Vector3.Up, c); k.Tri(m, e, r1, Vector3.Up, c2);
                }
                Tag(H); if (!hi)
                {
                    k.N0 = (blick + Vector3.Up * 0.3f).Normalized(); for (int b = 0; b < 2; b++) { float a0 = b * 0.785f; k.Quad(Rd(a0, R1), Rd(a0 + 1.571f, R1), Rd(a0 + 3.142f, R1), Rd(a0 + 4.712f, R1), blick, Gelb.Darkened(0.06f + 0.12f * b)); } k.N0 = blick; k.Quad(Rd(0.3f, R0 * 1.1f) + blick * 0.014f, Rd(1.87f, R0 * 1.1f) + blick * 0.014f, Rd(3.44f, R0 * 1.1f) + blick * 0.014f, Rd(5.01f, R0 * 1.1f) + blick * 0.014f, blick, Korb); k.Quad(Rd(0.3f, R0 * 1.1f) - blick * 0.02f, Rd(5.01f, R0 * 1.1f) - blick * 0.02f, Rd(3.44f, R0 * 1.1f) - blick * 0.02f, Rd(1.87f, R0 * 1.1f) - blick * 0.02f, -blick, BlattH); continue;
                }
                // Korb: dunkle Mitte, hellerer Kranz aus Röhrenblüten, leicht gewölbt; zwei Reihen spitzer Zungen, dahinter der grüne Kelch
                k.N0 = blick; const int NK = 10; var mitte = kopf + blick * 0.030f; for (int b = 0; b < NK; b++) { float a0 = Mathf.Tau * b / NK, a1 = Mathf.Tau * (b + 1) / NK; var i0 = Rd(a0, R0 * 0.55f) + blick * 0.027f; var i1 = Rd(a1, R0 * 0.55f) + blick * 0.027f; k.Tri(mitte, i0, i1, blick, Korb.Darkened(0.30f)); k.Quad(i0, Rd(a0, R0) + blick * 0.012f, Rd(a1, R0) + blick * 0.012f, i1, blick, Korb.Lerp(Gelb, 0.16f)); }
                const int NZ = 13; for (int ring = 0; ring < 2; ring++) for (int b = 0; b < NZ; b++) { float a0 = Mathf.Tau * (b + ring * 0.5f) / NZ + 0.12f * (N() - 0.5f), br = 0.205f, L = R1 * (ring == 0 ? 1.04f : 0.90f) * (0.93f + 0.14f * N()); var c = Gelb.Darkened(ring == 0 ? 0.16f + 0.10f * N() : 0.08f * N()); k.N0 = (blick + Vector3.Up * 0.3f).Normalized(); float hoch = ring == 0 ? 0 : 0.010f; k.Tri(Rd(a0 - br, R0 * 0.92f) + blick * hoch, Rd(a0 + br, R0 * 0.92f) + blick * hoch, Rd(a0, L) + blick * (hoch - 0.012f), blick, c); }
                k.N0 = -blick; for (int b = 0; b < 7; b++) { float a0 = Mathf.Tau * b / 7, a1 = Mathf.Tau * (b + 1) / 7; k.Tri(kopf - blick * 0.034f, Rd(a1, R0 * 1.22f) - blick * 0.004f, Rd(a0, R0 * 1.22f) - blick * 0.004f, -blick, BlattH.Darkened(0.15f)); }
            }
        }
        k.N0 = null; return k.Build(Saat(158, 205));
    }
    /// <summary>Weizen in Saatreihen: Halme mit geneigten Ähren</summary>
    static Mesh Weizen(int seed, bool lo)
    {
        var k = new MeshKit(); var r = new Random(seed); float N() => (float)r.NextDouble(); int reihen = lo ? 5 : 9, je = lo ? 12 : 19; for (int a = 0; a < reihen; a++) for (int i = 0; i < je; i++)
        {
            float x = -KG / 2 + (i + N()) * KG / je, z = -KG / 2 + (a + 0.5f + (N() - 0.5f) * (lo ? 0.9f : 0.5f)) * KG / reihen, H = 0.78f + 0.20f * N(), w = lo ? 0.034f : 0.0085f, an = N() * 3.14f; var s = new Vector3(MathF.Cos(an), 0, MathF.Sin(an)) * w; var p = new Vector3(x, -0.06f, z); var nei = new Vector3(0.10f + 0.10f * N(), 0, 0.05f * (N() - 0.5f)); var o = p + Vector3.Up * H + nei; var c = Halmf.Darkened(0.30f * N()); k.N0 = (Vector3.Up * 1.6f + s / w * 0.4f).Normalized(); k.Tag = new Vector2(0, 0.05f); k.Quad(p - s, p + s, o + s * 0.7f, o - s * 0.7f, Vector3.Up, c); k.Tag = new Vector2(0, 0.75f);
            var e = o + new Vector3(0.05f + 0.05f * N(), 0.075f - 0.05f * N(), 0.02f * (N() - 0.5f)); var ce = Aehre.Darkened(0.22f * N()); if (lo) k.Tri(o - s, o + s, e, Vector3.Up, ce);
            // Ähre als schmale Spindel mit Grannen
            else { var ar = (e - o).Normalized(); var qu = ar.Cross(new Vector3(MathF.Sin(an), 0.3f, MathF.Cos(an))).Normalized() * 0.0095f; var m = o + ar * 0.040f; var sp = o + ar * 0.115f; k.Quad(o, m + qu, sp, m - qu, Vector3.Up, ce); var gr = ar.Cross(qu).Normalized() * 0.008f; k.Tri(m - gr, m + gr, sp + ar * 0.05f, Vector3.Up, ce.Lightened(0.06f)); }
            if (!lo && i % 4 == 0) { var bl = p.Lerp(o, 0.45f); k.Tag = new Vector2(0, 0.35f); k.Tri(bl - s * 0.8f, bl + s * 0.8f, bl + new Vector3(MathF.Sin(an) * 0.16f, -0.04f, MathF.Cos(an) * 0.16f), Vector3.Up, c.Darkened(0.15f)); }
        }
        k.N0 = null; return k.Build(Saat(66, 106));
    }

    /// <summary>Flechtzaun: Staken, um die Weidenruten laufen, oben ausgefranst; hie und da ein Topf auf dem Pfahl</summary>
    static Mesh Flechtzaun()
    {
        var k = new MeshKit { Grain = true, Werk = 0.8f }; var r = new Random(6); double N() => r.NextDouble(); Color ru = new(0.185f, 0.142f, 0.095f), st = new(0.150f, 0.112f, 0.075f); int n = 5; double d = 2.5 / n; for (int i = 0; i < n; i++) k.Rod(P(i * d, 0, -0.35), P(i * d + (N() - 0.5) * 0.05, (N() - 0.5) * 0.03, 1.16 + 0.16 * N()), 0.027, st.Darkened(0.2f * (float)N()), 6, 0.020);
        for (int row = 0; row < 10; row++) { double z = 0.06 + row * 0.102, zv = z; for (int i = 0; i < n; i++) { double y = ((i + row) % 2 == 0 ? 1 : -1) * 0.034, z1 = z + (N() - 0.5) * 0.022, dick = 0.036 + 0.010 * N(); var c = ru.Darkened(0.32f * (float)N()).Lightened(0.05f * (float)N()); k.Rute(P(i * d - 0.02, y * -0.3, zv), P(i * d + d * 0.5, y, (zv + z1) / 2), dick, c, 4); k.Rute(P(i * d + d * 0.5, y, (zv + z1) / 2), P(i * d + d + 0.02, y * -0.3, z1), dick, c, 4); zv = z1; } }
        for (int i = 0; i < 9; i++) { double x = N() * 2.45; k.Rod(P(x, 0, 1.0), P(x + (N() - 0.5) * 0.2, (N() - 0.5) * 0.08, 1.12 + 0.14 * N()), 0.010, ru.Darkened(0.1f), 4, 0.004); } return k.Build(ThingMeshes.Stoff());
    }
}
