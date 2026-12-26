using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>
/// Schussbereich auf dem Boden: hell, wohin die Waffe wirken kann; dunkel, wo Geländekante, Wald oder Haus davor steht.
/// Rand = grösste Schussweite, Strahlen = Schwenkbereich ohne Umsetzen, Innenkreis = Mindestweite der Granatwerfer.
/// </summary>
public partial class RangeView : MeshInstance3D
{
    readonly World w; readonly Ground g; string key = ""; ulong at; readonly ArrayMesh mesh = new();
    static readonly Color Free = new(0.50f, 0.86f, 0.36f, 0.115f), Dead = new(0.05f, 0.04f, 0.05f, 0.20f), Edge = new(0.72f, 1, 0.5f, 0.9f), Arc = new(1, 0.86f, 0.4f, 0.75f), Mg = new(1, 0.9f, 0.55f, 0.5f), Ind = new(1, 0.62f, 0.28f, 0.11f), IndE = new(1, 0.66f, 0.3f, 0.9f);
    public RangeView(World world, Ground ground) { w = world; g = ground; Mesh = mesh; CastShadow = ShadowCastingSetting.Off; ExtraCullMargin = 16384; MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/range.gdshader"), RenderPriority = -1 }; }

    /// <summary>Waffe, deren Reichweite zählt: die weiteste; beim Panzer dazu das MG als Innenring</summary>
    public static Weapon? Main(Unit u) => u.Def.Category == "log" || !u.Armored && !Men.IsCrew(u) ? null : u.Def.Weapons.Where(x => !x.Name.Contains("Ladung") && !x.Name.Contains("Flammen") && !x.Name.Contains("granat")).OrderByDescending(x => x.Range).FirstOrDefault();
    public void Show(List<(Unit u, double x, double y, double face)> l)
    {
        l = l.Where(q => Main(q.u) != null).Take(8).ToList(); Visible = l.Count > 0; if (l.Count == 0) { key = ""; return; } string k = string.Join(";", l.Select(q => $"{q.u.Def.Id},{q.x / 1.5:0},{q.y / 1.5:0},{q.face * 12:0}")); ulong now = Time.GetTicksMsec(); if (k == key || now - at < 90) return; key = k; at = now; Build(l);
    }
    readonly List<Vector3> v = new(); readonly List<Color> c = new();
    void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color q) { v.Add(a); v.Add(b); v.Add(d); v.Add(a); v.Add(d); v.Add(e); for (int i = 0; i < 6; i++) c.Add(q); }
    Vector3 P(double x, double y, double a, double r) { double px = x + Math.Cos(a) * r, py = y + Math.Sin(a) * r; var p = g.At(px, py); return p + Vector3.Up * 0.22f; }
    void Ring(double x, double y, double r, float wd, Color q, double a0 = 0, double a1 = Math.PI * 2, bool dash = false) { int n = Math.Max(24, (int)(r * Math.Abs(a1 - a0) / 4)); for (int i = 0; i < n; i++) { if (dash && i % 2 == 1) continue; double a = a0 + (a1 - a0) * i / n, b = a0 + (a1 - a0) * (i + 1) / n; if (!In(x + Math.Cos(a) * r, y + Math.Sin(a) * r)) continue; Quad(P(x, y, a, r - wd), P(x, y, b, r - wd), P(x, y, b, r), P(x, y, a, r), q); } }
    void Ray(double x, double y, double a, double r0, double r1, Color q) { for (double r = r0; r < r1; r += 6) { double e = Math.Min(r + 6, r1), h = 0.28; if (!In(x + Math.Cos(a) * e, y + Math.Sin(a) * e)) return; Vector3 A = P(x, y, a, r), B = P(x, y, a, e), s = new Vector3((float)-Math.Sin(a), 0, (float)Math.Cos(a)) * (float)h; Quad(A - s, B - s, B + s, A + s, q); } }
    bool In(double x, double y) => x > 0 && y > 0 && x < w.Map.Width && y < w.Map.Height;

    void Build(List<(Unit u, double x, double y, double face)> l)
    {
        v.Clear(); c.Clear(); bool one = l.Count <= 3; foreach (var (u, x, y, face) in l)
        {
            var m = Main(u)!; double R = m.Range; float a = l.Count > 1 ? 1f / MathF.Sqrt(l.Count) : 1; Color free = m.Indirect ? Ind : Free, edge = m.Indirect ? IndE : Edge; int N = R > 350 ? 150 : 120; double step = Math.Max(5, R / 55); int M_ = (int)Math.Ceiling(R / step);
            // je Strahl einmal nach aussen laufen und den Horizont mitführen
            for (int i = 0; i < N; i++)
            {
                double b0 = Math.PI * 2 * i / N, b1 = Math.PI * 2 * (i + 1) / N, bm = (b0 + b1) / 2; bool? st = null; double from = 0; double cs = Math.Cos(bm), sn = Math.Sin(bm);
                void Close(double to) { if (st == null || to <= from) return; var q = st.Value ? free : Dead; q.A *= a; for (double r = from; r < to; r += 24) { double e = Math.Min(to, r + 24); Quad(P(x, y, b0, r), P(x, y, b1, r), P(x, y, b1, e), P(x, y, b0, e), q); } }
                for (int j = 0; j < M_; j++) { double r = (j + 0.5) * step, px = x + cs * r, py = y + sn * r; if (!In(px, py)) { Close(j * step); st = null; break; } bool ok = r >= m.MinRange && (m.Indirect || w.Clear(x, y, px, py)); if (st != ok) { Close(j * step); st = ok; from = j * step; } }
                if (st != null) Close(R);
            }
            Ring(x, y, R, 1.1f, edge); if (m.MinRange > 0) Ring(x, y, m.MinRange, 0.7f, IndE);
            if (one) { if (u.Def.Mobility == "towed" && u.Def.Drive.Arc is double ac) { Ray(x, y, face - ac, 6, R, Arc); Ray(x, y, face + ac, 6, R, Arc); Ring(x, y, R + 2.4, 1.6f, Arc, face - ac, face + ac); } if (u.Armored) foreach (double r in u.Def.Weapons.Where(q => !q.Indirect && q.Range < R - 15).Select(q => q.Range).Distinct()) Ring(x, y, r, 0.6f, Mg, dash: true); }
        }
        mesh.ClearSurfaces(); if (v.Count == 0) return; var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Color] = c.ToArray(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
    }
}
