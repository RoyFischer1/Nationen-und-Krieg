using System;
using System.Collections.Generic;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>
/// Körper der Männer gegen die Dinge auf der Karte (nur 3D-Fassung): Sandsackwälle, Stämme und Mieten sind geschlossene Riegel, an denen man
/// vorbeiläuft oder über die man steigt; vor Fahrzeugen springt man zur Seite; wer hängen bleibt, sucht sich einen Weg darum herum.
/// </summary>
public class Riegel { public Prop P = null!; public Barrier B = null!; public Riegel? Vor, Nach; }

public partial class GameMap
{
    List<House>? ruinen; int ruinenRev = -1;
    /// <summary>eingestürztes Haus an dieser Stelle; Männer stehen dort auf dem Schutt</summary>
    public House? RuineAt(double x, double y) { if (ruinen == null || ruinenRev != BarrierRev) { ruinenRev = BarrierRev; ruinen = Houses.FindAll(h => h.Ruin); } foreach (var h in ruinen) { double dx = x - h.X, dy = y - h.Y, r = (h.W + h.H) / 2; if (dx > r || dx < -r || dy > r || dy < -r) continue; var (lx, ly) = h.Local(x, y); if (Math.Abs(lx) < h.W / 2 && Math.Abs(ly) < h.H / 2) return h; } return null; }

    Dictionary<Prop, Riegel>? riegel; int riegelN = -1;
    /// <summary>zu jedem Stück eines Walls die Strecke, die es sperrt, und seine Nachbarn</summary>
    public Dictionary<Prop, Riegel> Riegel
    {
        get
        {
            if (riegel != null && riegelN == Props.Count) return riegel; riegel = new(); riegelN = Props.Count; Riegel? last = null;
            foreach (var p in Props)
            {
                if (p.Kind is not ("sack" or "log" or "mound")) { last = null; continue; } double h = p.Kind == "mound" ? 0.88 : 0.69, c = Math.Cos(p.A) * h, s = Math.Sin(p.A) * h;
                var r = new Riegel { P = p, B = new Barrier { X0 = p.X - c, Y0 = p.Y - s, X1 = p.X + c, Y1 = p.Y + s, Kind = p.Kind } }; if (last != null && last.P.Kind == p.Kind && Hyp(last.P.X - p.X, last.P.Y - p.Y) < 2.1) { r.Vor = last; last.Nach = r; } riegel[p] = r; last = r;
            }
            return riegel;
        }
    }
}

public partial class World
{
    Riegel? RiegelAcross(double x0, double y0, double x1, double y1, out double qx, out double qy)
    {
        qx = qy = 0; Riegel? best = null; double at = 2; foreach (var p in Map.PropsNear((x0 + x1) / 2, (y0 + y1) / 2, Hyp(x1 - x0, y1 - y0) / 2 + 0.2)) if (Map.Riegel.TryGetValue(p, out var r) && Cross(x0, y0, x1, y1, r.B, out double u, out double v) && u < at) { at = u; best = r; qx = r.B.X0 + (r.B.X1 - r.B.X0) * v; qy = r.B.Y0 + (r.B.Y1 - r.B.Y0) * v; }
        return best;
    }
    /// <summary>Wall im Weg: am nahen Ende vorbei, sonst darüber. Stämme und Mieten sind niedrig, Sandsäcke brauchen beide Hände</summary>
    bool VaultRiegel(Unit u, Soldier s, double ux, double uy, double look, out double gx, out double gy)
    {
        gx = gy = 0; var r = RiegelAcross(s.X, s.Y, s.X + ux * look, s.Y + uy * look, out double qx, out double qy); if (r == null) return false; var b = r.B; double L = Or(Hyp(b.X1 - b.X0, b.Y1 - b.Y0), 1), nx = -(b.Y1 - b.Y0) / L, ny = (b.X1 - b.X0) / L; if (nx * ux + ny * uy < 0) { nx = -nx; ny = -ny; }
        double bd = u.Alert ? 2.6 : 4.2; bool um = false; foreach (int d in new[] { -1, 1 })
        {
            double w = d < 0 ? Hyp(qx - b.X0, qy - b.Y0) : Hyp(qx - b.X1, qy - b.Y1); var e = r; while ((d < 0 ? e.Vor : e.Nach) is { } n && !n.P.Gone) { e = n; w += L; } double ex = d < 0 ? e.B.X0 : e.B.X1, ey = d < 0 ? e.B.Y0 : e.B.Y1, ax = (d < 0 ? e.B.X0 - e.B.X1 : e.B.X1 - e.B.X0) / L, ay = (d < 0 ? e.B.Y0 - e.B.Y1 : e.B.Y1 - e.B.Y0) / L;
            if (w >= bd) continue; double px = ex + ax * 0.62, py = ey + ay * 0.62; if (!Frei(px, py, 0.3) || RiegelAcross(s.X, s.Y, px, py, out _, out _) != null) continue; bd = w; gx = px; gy = py; um = true;
        }
        if (um) return true; if (Hyp(qx - s.X, qy - s.Y) > 0.95) return false; double tx = qx + nx * 0.72, ty = qy + ny * 0.72; if (!Frei(tx, ty, 0.1)) return false;
        s.ClimbK = b.Kind == "sack" ? "wall" : "fence"; s.ClimbDur = (b.Kind == "sack" ? 1.45 : 1.15) * (1.15 - 0.3 * s.Stam) * s.Pace; s.ClimbT = 0; s.ClX0 = s.X; s.ClY0 = s.Y; s.ClX1 = tx; s.ClY1 = ty; s.Face = Math.Atan2(ny, nx); gx = tx; gy = ty; return true;
    }
    /// <summary>Kann an dieser Stelle ein Mann stehen? Gelände, Häuser, feste Dinge</summary>
    public bool Frei(double x, double y, double r)
    {
        if (x < 2 || y < 2 || x > Map.Width - 2 || y > Map.Height - 2 || GameMap.Speed[0][Map.TerrainAt(x, y)] <= 0) return false; foreach (int k in Collide.HousesNear(Map, x, y, 1)) if (Collide.HouseGap(Map.Houses[k], x, y, r).g < 0) return false;
        foreach (var p in Map.PropsNear(x, y, 0.4)) { if (!Things.Of(p.Kind).Solid) continue; if (Map.Riegel.TryGetValue(p, out var q)) { if (Abstand(q.B, x, y, out _, out _) < 0.45 + r * 0.3) return false; } else if (Hyp(p.X - x, p.Y - y) < p.R * 0.78 + 0.2) return false; } return true;
    }
    static double Abstand(Barrier b, double x, double y, out double nx, out double ny) { double vx = b.X1 - b.X0, vy = b.Y1 - b.Y0, t = Clamp(((x - b.X0) * vx + (y - b.Y0) * vy) / Math.Max(vx * vx + vy * vy, 1e-6), 0, 1); nx = x - b.X0 - vx * t; ny = y - b.Y0 - vy * t; double d = Hyp(nx, ny); if (d < 1e-4) { double L = Hyp(vx, vy); nx = -vy / L; ny = vx / L; } else { nx /= d; ny /= d; } return d; }
    /// <summary>Männer laufen um feste Dinge herum, nicht hindurch</summary>
    public void KeepOff(Soldier s, double x0, double y0)
    {
        if (RiegelAcross(x0, y0, s.X, s.Y, out _, out _) != null) { s.X = x0; s.Y = y0; s.Sp *= 0.5; }
        foreach (var p in Map.PropsNear(s.X, s.Y, 0.4))
        {
            if (!Things.Of(p.Kind).Solid) continue; double nx, ny, k; if (Map.Riegel.TryGetValue(p, out var r)) { k = (p.Kind == "mound" ? 0.62 : 0.5) - Abstand(r.B, s.X, s.Y, out nx, out ny); if (k <= 0) continue; } else { double dx = s.X - p.X, dy = s.Y - p.Y, d = Hyp(dx, dy); k = p.R * 0.78 + 0.26 - d; if (k <= 0) continue; if (d < 1e-3) { dx = 1; dy = 0; d = 1; } nx = dx / d; ny = dy / d; }
            // sanft hinaus statt mit einem Satz, und am Rand entlang weiter
            k = Math.Min(k, 0.12); double mx = s.X - x0, my = s.Y - y0, st = Hyp(mx, my), ax = s.X + nx * k, ay = s.Y + ny * k; if (st > 1e-4) { double sd = -ny * mx + nx * my >= 0 ? 1 : -1; ax += -ny * sd * st * 0.7; ay += nx * sd * st * 0.7; }
            if (GameMap.Speed[0][Map.TerrainAt(ax, ay)] > 0 && RiegelAcross(s.X, s.Y, ax, ay, out _, out _) == null) { s.X = ax; s.Y = ay; }
        }
    }
    /// <summary>Ein Ziel mitten in einem Hindernis an dessen Rand rücken, auf die Seite, von der der Mann kommt</summary>
    public void Zielfrei(Soldier s, ref double tx, ref double ty)
    {
        foreach (var p in Map.PropsNear(tx, ty, 0.4)) { if (!Things.Of(p.Kind).Solid) continue; double nx, ny, d, min; if (Map.Riegel.TryGetValue(p, out var r)) { d = Abstand(r.B, tx, ty, out nx, out ny); min = 0.6; if (d < 0.3 && (s.X - tx) * nx + (s.Y - ty) * ny < 0) { nx = -nx; ny = -ny; d = -d; } } else { nx = tx - p.X; ny = ty - p.Y; d = Hyp(nx, ny); min = p.R * 0.78 + 0.34; if (d < 0.05) { nx = s.X - p.X; ny = s.Y - p.Y; double l = Or(Hyp(nx, ny), 1); nx /= l; ny /= l; } else { nx /= d; ny /= d; } } if (d >= min) continue; tx += nx * (min - d); ty += ny * (min - d); }
        foreach (int k in Collide.HousesNear(Map, tx, ty, 1)) { if (s.In == k || s.WayH == k) continue; var (g, nx, ny) = Collide.HouseGap(Map.Houses[k], tx, ty, 0.35); if (g < 0) { tx -= nx * g; ty -= ny * g; } }
    }
    /// <summary>Läuft einer auf der Stelle, geht er ein paar Schritte seitwärts oder bleibt stehen; true = in diesem Schritt nicht weiter</summary>
    public bool Haengt(Unit u, Soldier s, ref double tx, ref double ty)
    {
        double t = Time; if (t < s.UmBis) { if (Hyp(s.UmX - s.X, s.UmY - s.Y) < 0.35) s.UmBis = 0; else { tx = s.UmX; ty = s.UmY; } return false; } if (t < s.RuhBis) { if (u.Moving) s.RuhBis = 0; else { s.Moving = false; s.Sp = 0; return true; } }
        if (!s.Moving || s.Crawl || s.Climbing) { s.HakT = t; s.HakX = s.X; s.HakY = s.Y; return false; } if (t - s.HakT < 1.3) return false; double weit = Hyp(s.X - s.HakX, s.Y - s.HakY); s.HakT = t; s.HakX = s.X; s.HakY = s.Y; if (weit > 0.45) { s.HakN = 0; return false; }
        s.HakN++; double d = Or(Hyp(tx - s.X, ty - s.Y), 1), ux = (tx - s.X) / d, uy = (ty - s.Y) / d; if (!u.Moving && (d < 1.6 || s.HakN > 3)) { s.RuhBis = t + 6 + s.Nerve * 6; s.HakN = 0; s.Moving = false; s.Sp = 0; return true; }
        double sd = (s.Id + s.HakN) % 2 == 0 ? 1 : -1, w = 1.4 + 0.7 * s.HakN; foreach (double f in new[] { 0.3, -0.5 }) foreach (double e in new[] { sd, -sd }) { double x = s.X - uy * e * w + ux * f, y = s.Y + ux * e * w + uy * f; if (!Frei(x, y, 0.3) || BarrierAcross(s.X, s.Y, x, y, out _, out _) != null) continue; s.UmX = x; s.UmY = y; s.UmBis = t + 1.8; tx = x; ty = y; return false; } return false;
    }

    // ------------------------------------------------------------ Fahrzeuge und Fussvolk

    /// <summary>Wirkungen, die erst eintreten, wenn der Strahl oder Wurf angekommen ist</summary>
    readonly List<(double t, Action a)> Spaeter = new();
    void Faellig() { for (int i = 0; i < Spaeter.Count; i++) if (Time >= Spaeter[i].t) { var a = Spaeter[i].a; Spaeter.RemoveAt(i--); a(); } }

    double weichT;
    /// <summary>Wer im Weg eines fahrenden Wagens steht, läuft zur Seite; reicht die Zeit nicht, wirft er sich weg</summary>
    void Ausweichen(double dt)
    {
        weichT -= dt; if (weichT > 0) return; weichT = 0.1;
        foreach (var v in Units)
        {
            if (v.Dead || v.V < 0.7 || !Collide.IsVehicle(v)) continue; var b = Collide.Of(v); if (b == null) continue; double h = v.Reversing ? v.Heading + Math.PI : v.Heading, c = Math.Cos(h), n = Math.Sin(h), vorn = b.A + b.R, weit = vorn + v.V * 2 + 1;
            foreach (var o in Units)
            {
                if (o == v || o.Dead || o.Men.Count == 0 || Math.Abs(o.X - v.X) > weit + 45 || Math.Abs(o.Y - v.Y) > weit + 45) continue;
                foreach (var m in o.Men)
                {
                    if (m.State != SS.Ok || m.Riding || m.Climbing || m.HasFly || m.In >= 0 || m.WeichBis > Time || m.Dive > Time || m.Daze > Time) continue; double x = m.X - v.X, y = m.Y - v.Y, a = x * c + y * n, q = -x * n + y * c, halb = b.R + 0.55; if (a < -b.A * 0.5 || a > weit || Math.Abs(q) > halb) continue;
                    if (Sunk(m) > 0.6 && v.Armored) { m.DuckUntil = Math.Max(m.DuckUntil, Time + 1); continue; } double eta = Math.Max(0, a - vorn) / v.V, sg = Math.Abs(q) > 0.15 ? Math.Sign(q) : m.Id % 2 == 0 ? 1 : -1; bool los = false;
                    foreach (double e in new[] { sg, -sg }) foreach (double f in new[] { 0.5, 1.8, -0.8 }) { if (los) break; double r = e * (halb + 0.7) - q, gx = m.X - n * r + c * f, gy = m.Y + c * r + n * f; if (!Frei(gx, gy, 0.2) || BarrierAcross(m.X, m.Y, gx, gy, out _, out _) != null) continue; los = true; double brauch = Math.Abs(r) / 3.8 + (m.Lay ? 0.75 : 0.3); Men.Los(this, m); if (eta < brauch && v.V > 1.8) { Men.Hechten(this, m, gx, gy, Time + 0.9); m.WeichBis = Time + 0.85; m.RuhBis = Time + 5; } else { m.WeichX = gx; m.WeichY = gy; m.WeichBis = Time + 2.2; m.RuhBis = Time + 5; m.HoldT = 0; m.HopNr = -1; } }
                }
            }
        }
    }
    /// <summary>ein Schritt zur Seite im Lauf; true, solange er läuft</summary>
    public bool Weichen(Soldier s, double dt)
    {
        if (s.WeichBis <= Time) return false; double dx = s.WeichX - s.X, dy = s.WeichY - s.Y, d = Hyp(dx, dy); if (d < 0.2 || s.Dive > Time) { s.WeichBis = 0; return false; } s.Prone = s.Kneel = s.Crawl = false; s.Moving = true; s.Sp = Math.Min(4.2, s.Sp + 7 * dt); double st = Math.Min(d, s.Sp * dt), x0 = s.X, y0 = s.Y; s.X += dx / d * st; s.Y += dy / d * st; KeepOff(s, x0, y0); double fd = AngleDiff(Math.Atan2(dy, dx), s.Face), fr = 9 * dt; s.Face += Clamp(fd, -fr, fr); return true;
    }
    /// <summary>Vom Wagen erfasst: umgestossen und zur Seite geworfen; ein fahrender Feindpanzer verletzt oder tötet</summary>
    void Angefahren()
    {
        foreach (var (v, u, s, nx, ny, g) in Collide.Treffer)
        {
            if (s.State != SS.Ok || s.HasFly || Time - s.StossT < 1.5 || s.In >= 0 || Sunk(s) > 0.6) continue; bool feind = u.Side != v.Side; if (v.V < (feind ? 1.2 : 2.4)) continue; s.StossT = Time; double tief = Math.Min(1, -g / 0.8), wucht = v.V * (v.Armored ? 1 : 0.7); double p = feind ? Clamp((s.Lay ? 0.35 : 0.1) + (wucht - 1.5) * 0.11 + tief * 0.25, 0, 0.9) : 0; if (p > 0 && Rng.Next() < p) { By = v; Casualty(u, s); By = null; u.Supp += 10; if (s.State != SS.Ok) continue; }
            double w = 0.9 + Math.Min(2.2, v.V * 0.35), x = s.X + nx * w, y = s.Y + ny * w; if (!Frei(x, y, 0.1) || BarrierAcross(s.X, s.Y, x, y, out _, out _) != null) { x = s.X + nx * 0.5; y = s.Y + ny * 0.5; } Men.Hechten(this, s, x, y, Time + 1.2 + Rng.Next()); s.Daze = Time + 1.0 + Rng.Next() * 1.5;
        }
        Collide.Treffer.Clear();
    }

    // ------------------------------------------------------------ Geschützmannschaft

    /// <summary>Oberfläche des Schutthaufens über dem Hausgrund, in Hauskoordinaten; Bild und Spielregeln benutzen dieselbe</summary>
    public static double Schutt(House h, double x, double y)
    {
        double ax = Math.Abs(x) / (h.W * 0.51), ay = Math.Abs(y) / (h.H * 0.51); if (ax >= 1 || ay >= 1) return 0.10; double p1 = h.X * 0.37 % 6, p2 = h.Y * 0.53 % 6; return 0.2 + (h.Kind == "church" ? 1.1 : 0.75) / (1 + 0.4 * h.Pound) * Math.Pow((1 - ax * ax) * (1 - ay * ay), 0.6) * (0.75 + 0.35 * Math.Sin(x * 1.7 + p1) * Math.Cos(y * 2.1 + p2) + 0.18 * Math.Sin(x * 4.3 + y * 3.1));
    }
    /// <summary>arbeitet unmittelbar am Rohr und muss mit ihm mitgehen</summary>
    public static bool AmRohr(string role) => role.StartsWith("richt") || role.StartsWith("lade") || role is "sitzt" or "mg" or "gurt";
    public static (double x, double y) Um(Unit u, double a, double f, double q) => (u.X + Math.Cos(a) * f - Math.Sin(a) * q, u.Y + Math.Sin(a) * f + Math.Cos(a) * q);
    /// <summary>
    /// Platz eines Mannes am Geschütz. Richt- und Ladeschütze bleiben am Rohr, der Ladeschütze setzt erst nach, wenn es merklich weggeschwenkt ist.
    /// Alle anderen haben einen eigenen Ort: sie bleiben, wo sie sind, bis das Geschütz deutlich anders steht, gehen dann jeder für sich, holen Munition, helfen an den Holmen oder suchen Deckung.
    /// </summary>
    public (double x, double y) Postenplatz(Unit u, Soldier s)
    {
        var gp = u.Def.Posts[Math.Min(s.Post, u.Def.Posts.Length - 1)]; double t = Time, basis = gp.Turns ? u.Aim : u.Heading; string kind = u.Def.Look.Kind; bool neu = s.PNr != s.Post || Hyp(s.PUx - u.X, s.PUy - u.Y) > 0.5; if (neu) { s.PNr = s.Post; s.PUx = u.X; s.PUy = u.Y; } s.Traegt = s.Reicht = s.Holm = false;
        if (AmRohr(gp.Role)) { if (neu || !gp.Role.StartsWith("lade") && gp.Role != "gurt" || Math.Abs(AngleDiff(basis, s.PWinkel)) > 0.20) s.PWinkel = basis; return Um(u, s.PWinkel, gp.F, gp.S); }
        double ab = Math.Abs(AngleDiff(basis, s.PWinkel)); bool feuer = t - u.LastFired < 16;
        if (neu) Umstellen(u, s, gp, basis); else if (ab > 0.65 + 0.5 * s.Nerve) { if (s.PWarten <= 0) s.PWarten = t + 0.5 + Rng.Next() * 2.6; else if (t >= s.PWarten) Umstellen(u, s, gp, basis); } else { s.PWarten = 0; if (t >= s.PNext && (!u.Alert || t - u.LastShotAt > 8)) Umstellen(u, s, gp, basis); }
        // Lafette herumwerfen: zwei Mann an die Holme
        if (u.Shifting && kind is "atgun" or "fieldgun" or "howitzer" && u.State == US.Ok) { int r = 0; foreach (var o in u.Men) if (o != s && Men.Able(o) && o.Post >= 0 && o.Post < s.Post && !AmRohr(u.Def.Posts[Math.Min(o.Post, u.Def.Posts.Length - 1)].Role)) r++; if (r < 2) { s.Holm = true; double tl = u.Def.GunTl > 0 ? u.Def.GunTl : 2.6; return Um(u, u.Heading, -tl - 0.5, r == 0 ? -0.55 : 0.55); } }
        if (gp.Role.StartsWith("reicht") && feuer && u.State == US.Ok)
        {
            // Munition vom Stapel an das Geschütz tragen
            double ph = (t * (kind == "mortar" ? 1.0 : 0.8) + s.Id * 3.7) % 11, k = Math.Sign(gp.S) * 0.6; if (ph is > 6.2 and < 8.6) return Um(u, s.PWinkel, gp.F - 2.3, gp.S * 1.15 + k); s.Traegt = ph is >= 8.6 or < 0.6; s.Reicht = !s.Traegt; return Um(u, Math.Abs(ab) > 0.35 ? basis : s.PWinkel, gp.F, gp.S);
        }
        return (s.PX_, s.PY_);
    }
    void Umstellen(Unit u, Soldier s, GunPost gp, double basis)
    {
        double t = Time; s.PWinkel = basis; s.PWarten = 0; s.PNext = t + (u.Alert ? 18 : 10) + Rng.Next() * 26; double best = 1e9; bool deck = u.Alert && t - u.LastShotAt < 40; var pts = deck ? Cover.Near(u.X, u.Y, 8) : null; double sx = u.X + Math.Cos(u.Threat) * 300, sy = u.Y + Math.Sin(u.Threat) * 300;
        void Pruef(double x, double y, double sc)
        {
            if (sc >= best || !Frei(x, y, 0.3) || BarrierAcross(u.X, u.Y, x, y, out _, out _) != null) return; double ax = x - u.X, ay = y - u.Y, vor = ax * Math.Cos(u.Aim) + ay * Math.Sin(u.Aim), quer = Math.Abs(-ax * Math.Sin(u.Aim) + ay * Math.Cos(u.Aim)); if (vor > -0.3 && quer < 1.6 + vor * 0.5) return;
            foreach (var o in u.Men) { if (o == s || o.State == SS.Dead || o.State == SS.Gone) continue; double d = Math.Min(Hyp(o.X - x, o.Y - y), o.PNr >= 0 ? Hyp(o.PX_ - x, o.PY_ - y) : 9); if (d < 1.25) return; sc += d < 2 ? 0.4 : 0; } if (sc < best) { best = sc; s.PX_ = x; s.PY_ = y; }
        }
        // in Reichweite des Geschützes, aber nicht auf festen Punkten
        for (int i = 0; i < 9; i++) { double f = gp.F - 0.3 - Rng.Next() * 2.6, q = gp.S * (0.7 + Rng.Next() * 1.1) + (Rng.Next() - 0.5) * 1.4; var (x, y) = Um(u, basis, f, q); Pruef(x, y, 0.5 + Hyp(x - s.X, y - s.Y) * 0.05 + Rng.Next() * 0.5); }
        if (pts != null) foreach (int ci in pts) { var c = Cover.Points[ci]; if (c.Occ != 0 && c.Occ != s.Id || c.Kind == "house") continue; Pruef(c.X, c.Y, Cover.Protection(ci, sx, sy) * 0.6 + Hyp(c.X - u.X, c.Y - u.Y) * 0.05); }
        if (best > 1e8) (s.PX_, s.PY_) = Um(u, basis, gp.F, gp.S);
    }
    /// <summary>Haltung der Männer, die gerade nichts am Rohr zu tun haben; true = erledigt</summary>
    public void Postenhaltung(Unit u, Soldier s, bool pinned)
    {
        var gp = u.Def.Posts[Math.Min(s.Post, u.Def.Posts.Length - 1)]; double t = Time; if (AmRohr(gp.Role)) { s.Prone = pinned; s.Kneel = !pinned && gp.Kneels; s.Face = u.Aim + gp.Face; return; }
        if (s.Reicht) { s.Prone = pinned; s.Kneel = !pinned && gp.Kneels; s.Face = Math.Atan2(u.Y - s.Y, u.X - s.X) + (gp.S > 0 ? 0.25 : -0.25); return; }
        bool nah = t - u.LastShotAt < 6; if (u.Alert) { s.Prone = pinned || nah && s.Nerve < 0.75 || s.Lay && t - u.LastShotAt < 14; s.Kneel = !s.Prone; } else { s.Prone = false; s.Kneel = (int)(s.PNext * 1.3 + s.Id) % 3 == 0; }
        if (s.LookAt < t) { s.LookAt = t + 2.5 + Rng.Next() * 6; double z = Rng.Next(); s.LookDir = z < 0.45 ? u.Threat + (Rng.Next() - 0.5) * 1.1 : z < 0.75 ? Math.Atan2(u.Y - s.Y, u.X - s.X) : u.Threat + (s.Id % 2 == 0 ? 1 : -1) * (0.9 + Rng.Next() * 1.4); } s.Face = s.LookDir ?? u.Threat;
    }
}
