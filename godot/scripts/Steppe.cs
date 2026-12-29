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

    const float KG = 2.5f; readonly Dictionary<(int, int), (MultiMesh hi, MultiMesh lo, int i, Transform3D t)> kultur = new(); readonly HashSet<(int, int)> platt = new(); public int Kulturzahl => kultur.Count;
    /// <summary>Weizen und Sonnenblumen in Kacheln von 2,5 m, ausgerichtet nach den Saatreihen; weiter weg übernimmt die Bodenfarbe</summary>
    void Kulturen()
    {
        if (!Steppe) return; var arten = new (Field f, Mesh[] hi, Mesh lo, float nah, float fern)[] { (Field.Sonne, new[] { Sonnenblumen(3, false), Sonnenblumen(4, false) }, Sonnenblumen(3, true), 34, 215), (Field.Weizen, new[] { Weizen(5, false), Weizen(6, false) }, Weizen(5, true), 28, 135) };
        double umax = 0.94 * W, vmax = 0.35 * W + 0.94 * D; var l = new Dictionary<(int art, int cx, int cz, int v), List<((int, int) key, Transform3D t)>>();
        for (int i = (int)(-0.35 * D / KG) - 1; i <= umax / KG; i++) for (int j = 0; j <= vmax / KG; j++)
        {
            double u = (i + 0.5) * KG, v = (j + 0.5) * KG; float x = (float)((0.94 * u + 0.35 * v) / 1.0061), z = (float)((-0.35 * u + 0.94 * v) / 1.0061); if (x < 3 || z < 3 || x > W - 3 || z > D - 3) continue; int a = Kultur(x, z, 1.7); if (a < 0) continue;
            var n = Normal(x, z); var fw = new Vector3(0.94f, 0, -0.35f).Normalized(); fw = (fw - n * n.Dot(fw)).Normalized(); int q = (int)(Hash(i, j) * 4); var b = new Basis(fw, n, fw.Cross(n)); if (a == 1 && (q & 1) == 1) b = b * new Basis(Vector3.Up, Mathf.Pi); float s = 0.90f + 0.20f * Hash(i / 5 + 31, j / 5); b = b * Basis.FromScale(new Vector3(1, s, 1)); var key = (a, (int)(x / 40), (int)(z / 40), q >> 1); if (!l.TryGetValue(key, out var g)) l[key] = g = new(); g.Add(((i, j), new Transform3D(b, new Vector3(x, H(x, z), z))));
        }
        foreach (var ((a, cx, cz, v), g) in l)
        {
            var (_, hi, lo, nah, fern) = arten[a]; var c = g.Aggregate(Vector3.Zero, (s, q) => s + q.t.Origin) / g.Count; var mh = MM(hi[v], g.Select(q => q.t with { Origin = q.t.Origin - c }).ToList()); var ml = MM(lo, g.Select(q => q.t with { Origin = q.t.Origin - c }).ToList());
            AddChild(new MultiMeshInstance3D { Multimesh = mh, Position = c, VisibilityRangeEnd = nah + 28, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); AddChild(new MultiMeshInstance3D { Multimesh = ml, Position = c, VisibilityRangeBegin = nah + 28, VisibilityRangeEnd = fern, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); for (int i = 0; i < g.Count; i++) kultur[g[i].key] = (mh, ml, i, g[i].t with { Origin = g[i].t.Origin - c });
        }
    }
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
            platt.Add((i, j)); var t = weg ? new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), Vector3.Down * 60) : k.t with { Basis = k.t.Basis * (M.FieldAt(x + dx, z + dz, out _) == Field.Sonne ? /* geknickt: Stängel liegen, Blätter hängen seitlich */ new Basis(new Vector3(0.42f, -0.22f, 0), new Vector3(0.80f, 0.20f, 0.10f), new Vector3(0, 0.10f, 0.85f)) : new Basis(new Vector3(1.05f, 0, 0), new Vector3(0.55f, 0.13f, 0), new Vector3(0, 0, 1.05f))) }; k.hi.SetInstanceTransform(k.i, t); k.lo.SetInstanceTransform(k.i, t);
        }
    }
    /** wächst am Rand der Sichtweite sanft aus dem Boden, statt kachelweise aufzutauchen */ static ShaderMaterial Saat(float von, float bis) { var m = Plant(0.05f); m.SetShaderParameter("bunt", 0.22f); m.SetShaderParameter("fade_from", von); m.SetShaderParameter("fade_to", bis); m.SetShaderParameter("nur_hoehe", true); return m; }
    static readonly Color Blatt = new(0.072f, 0.118f, 0.030f), BlattH = new(0.150f, 0.195f, 0.052f), Gelb = new(0.62f, 0.385f, 0.020f), Korb = new(0.090f, 0.052f, 0.020f), Halmf = new(0.40f, 0.290f, 0.115f), Aehre = new(0.47f, 0.335f, 0.130f);
    /// <summary>drei Reihen Sonnenblumen, Köpfe nach Südosten und leicht geneigt</summary>
    static Mesh Sonnenblumen(int seed, bool lo)
    {
        var k = new MeshKit(); var r = new Random(seed); float N() => (float)r.NextDouble(); for (int reihe = 0; reihe < 3; reihe++) for (int i = 0; i < 4; i++)
        {
            float x = -KG / 2 + (i + 0.5f + (N() - 0.5f) * 0.55f) * KG / 4, z = (reihe - 1) * 0.833f + (N() - 0.5f) * 0.12f, H = 1.42f + 0.42f * N(), w = 0.013f; var fuss = new Vector3(x, -0.12f, z); var kopf = fuss + new Vector3((N() - 0.5f) * 0.12f, H, (N() - 0.5f) * 0.12f); var blick = new Vector3(0.70f + 0.25f * (N() - 0.5f), 0.30f + 0.3f * N(), 0.62f + 0.3f * (N() - 0.5f)).Normalized(); var ge = Blatt.Lerp(BlattH, N());
            void Tag(float y) => k.Tag = new Vector2(0, Math.Max(0, y) * 0.55f);
            // Stängel als schmales Kreuz
            foreach (var s in lo ? new[] { new Vector3(0.7f, 0, 0.7f) } : new[] { Vector3.Right, Vector3.Back }) { Tag(0); k.N0 = Vector3.Up + s; var q = s * (lo ? w * 1.7f : w); k.Quad(fuss - q, fuss + q, kopf + q * 0.8f, kopf - q * 0.8f, Vector3.Up, Blatt.Darkened(0.05f)); }
            // Blätter: gefaltete Herzen, unten grösser
            int nb = lo ? 3 : 7; for (int b = 0; b < nb; b++) { float t = 0.18f + 0.68f * b / (nb - 1f), a = b * 2.4f + x * 9, L = (lo ? 0.40f : 0.30f) * (1.15f - 0.45f * t), br = L * 0.42f; var p = fuss.Lerp(kopf, t); var d = new Vector3(MathF.Cos(a), 0.10f, MathF.Sin(a)); var sd = new Vector3(-d.Z, 0, d.X); var m = p + d * L * 0.55f + Vector3.Up * 0.05f; var e = p + d * L * 1.15f + Vector3.Down * 0.09f; var c = Blatt.Lerp(BlattH, 0.25f + 0.6f * t + 0.2f * N()); Tag(p.Y); k.N0 = (Vector3.Up + d * 0.35f).Normalized(); if (lo) { k.Tri(p, m + sd * br, e, Vector3.Up, c); k.Tri(p, e, m - sd * br, Vector3.Up, c.Darkened(0.08f)); continue; } k.Tri(p, m + sd * br + Vector3.Up * 0.03f, m, Vector3.Up, c); k.Tri(p, m, m - sd * br + Vector3.Up * 0.03f, Vector3.Up, c.Darkened(0.08f)); k.Tri(m, m + sd * br + Vector3.Up * 0.03f, e, Vector3.Up, c); k.Tri(m, e, m - sd * br + Vector3.Up * 0.03f, Vector3.Up, c.Darkened(0.08f)); }
            // Blüte: Korb, Kranz aus gelben Zungen, grüner Kelch dahinter
            Tag(H); var ux = blick.Cross(Vector3.Up).Normalized(); var uy = ux.Cross(blick); float R0 = 0.062f + 0.022f * N(), R1 = R0 + 0.075f; int nk = lo ? 0 : 9; k.N0 = blick; var mi = kopf + blick * 0.035f; Vector3 Rd(float w0, float rr) => kopf + (ux * MathF.Cos(w0) + uy * MathF.Sin(w0)) * rr; for (int b = 0; b < nk; b++) { float a0 = Mathf.Tau * b / nk, a1 = Mathf.Tau * (b + 1) / nk; k.Tri(mi, Rd(a0, R0) + blick * 0.02f, Rd(a1, R0) + blick * 0.02f, blick, Korb); }
            if (lo) { k.Quad(Rd(0.6f, R1 * 1.05f), Rd(2.17f, R1 * 1.05f), Rd(3.74f, R1 * 1.05f), Rd(5.31f, R1 * 1.05f), blick, Gelb.Darkened(0.12f)); k.Tri(Rd(0.2f, R0) + blick * 0.012f, Rd(2.29f, R0) + blick * 0.012f, Rd(4.39f, R0) + blick * 0.012f, blick, Korb); } int nz = lo ? 0 : 14; for (int b = 0; b < nz; b++) { float a0 = Mathf.Tau * b / nz + 0.1f, br = lo ? 0.52f : 0.20f; var c = Gelb.Darkened(0.18f * N()); k.N0 = (blick + Vector3.Up * 0.3f).Normalized(); k.Tri(Rd(a0 - br, R0 * 0.95f), Rd(a0 + br, R0 * 0.95f), Rd(a0, R1) - blick * 0.012f, blick, c); } if (!lo) { k.N0 = -blick; for (int b = 0; b < 6; b++) k.Tri(kopf - blick * 0.03f, Rd(Mathf.Tau * (b + 1) / 6, R0 * 1.15f), Rd(Mathf.Tau * b / 6, R0 * 1.15f), -blick, ge); }
        }
        k.N0 = null; return k.Build(Saat(140, 186));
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
        for (int row = 0; row < 10; row++) { double z = 0.06 + row * 0.102, zv = z; for (int i = 0; i < n; i++) { double y = ((i + row) % 2 == 0 ? 1 : -1) * 0.034, z1 = z + (N() - 0.5) * 0.022, dick = 0.036 + 0.010 * N(); var c = ru.Darkened(0.32f * (float)N()).Lightened(0.05f * (float)N()); k.Rod(P(i * d - 0.02, y * -0.3, zv), P(i * d + d * 0.5, y, (zv + z1) / 2), dick, c, 4); k.Rod(P(i * d + d * 0.5, y, (zv + z1) / 2), P(i * d + d + 0.02, y * -0.3, z1), dick, c, 4); zv = z1; } }
        for (int i = 0; i < 9; i++) { double x = N() * 2.45; k.Rod(P(x, 0, 1.0), P(x + (N() - 0.5) * 0.2, (N() - 0.5) * 0.08, 1.12 + 0.14 * N()), 0.010, ru.Darkened(0.1f), 4, 0.004); } return k.Build(ThingMeshes.Stoff());
    }
}
