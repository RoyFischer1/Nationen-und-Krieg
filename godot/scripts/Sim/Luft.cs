using System;
using System.Collections.Generic;
using System.Linq;
using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

public enum LZ { Boden, Alarm, Anflug, Angriff, Abflug, Absturz }

/// <summary>ein gekauftes Flugzeug. Es steht auf einem Platz ausserhalb der Karte, fliegt einen Einsatz und braucht danach Zeit zum Aufmunitionieren.</summary>
public class Flieger
{
    public int Id, Kdr, Bomben, Anflug, Phase; public Luftmuster M = null!; public Nation Side; public LZ Z = LZ.Boden; /** ab wann einsatzbereit; Beginn der laufenden Wartezeit */ public double Bereit, Wartet; public double X, Y, H0, H, Nick, Roll, V, Hp, PX, PY, PH0, PH, PNick, PRoll; public Pt? Ziel; public Unit Huelle = null!;
    /** Jäger: steigt bei Alarm selbst auf; jagt gerade dieses Flugzeug */ public bool Abfangen = true; public Flieger? Gegner; public double T0, Feuer, Abwurf, Beschuss = -99, Brennt, Drall, MgBis, Zuletzt; public int Abschuesse, Einsaetze; public readonly Random R = new(); public double Ax, Ay, /** Bomber: Richtung des Teppichs */ Kurs; /** verfolgte Einheit: das Ziel wandert mit, solange sie gesehen wird */ public Unit? Folgt;  public bool Sirene, Abgebrochen;
    public bool Oben => Z is LZ.Anflug or LZ.Angriff or LZ.Abflug or LZ.Absturz;
}

/// <summary>
/// Luftwaffe: Kauf, Einsatz, Flugbahn, Bomben und Bordwaffen, Abfangjagd, Flak.
/// Ein Einsatz ist erst wieder möglich, wenn die Maschine gelandet und neu beladen ist. Jäger steigen bei Alarm von selbst auf.
/// </summary>
public partial class World
{
    public readonly List<Flieger> Flieger = new(); int fliegerNr = FliegerAb; public const int FliegerAb = 600000; public const int MaxFlieger = 4; readonly List<(double t, Flieger f, double dmg, Unit von)> flakTreffer = new(); double alarmAt;
    const double Draussen = 1500, Heimweg = 1100; static readonly Weapon MgBord = new() { Name = "Bord-MG", Range = 600, He = 1, Ap = 11, Dmg = 1, Supp = 9, Art = "hmg" };
    static Weapon Bombe(int kg) => new() { Name = $"{kg}-kg-Bombe", Indirect = true, Range = 9999, Aoe = kg >= 200 ? 31 : kg >= 100 ? 22 : 17, Ap = kg >= 200 ? 80 : kg >= 100 ? 55 : 32, Dmg = kg >= 200 ? 14 : kg >= 100 ? 10 : 7, He = kg >= 200 ? 8 : 7, Supp = kg >= 200 ? 95 : kg >= 100 ? 75 : 55 };

    // ------------------------------------------------------------ Kaufen

    public IEnumerable<Luftmuster> LuftFuer(Nation side) => Luftmuster.Alle.Where(m => Map.Opt.Luft && m.Land == Army(side) && m.Von <= Year && Year <= m.Bis);
    public IEnumerable<Flieger> FliegerVon(Nation side) => Flieger.Where(f => f.Side == side && f.Kdr == Handelt(side) && f.Z != LZ.Absturz);
    public string? LuftNein(Nation side, Luftmuster m)
    {
        if (!Realistic || m.Land != Army(side) || Year < m.Von || Year > m.Bis) return "nicht verfügbar"; if (Phase == "ended") return "Gefecht beendet"; if (S(side).Points < m.Preis) return "zu wenig Versorgung"; if (S(side).Men < m.Mann) return "keine Männer"; return FliegerVon(side).Count() >= MaxFlieger ? $"höchstens {MaxFlieger} Flugzeuge gleichzeitig" : null;
    }
    public Flieger? LuftKauf(Nation side, string id)
    {
        if (Luftmuster.Von_(id) is not { } m || LuftNein(side, m) != null) return null; S(side).Pay("luft", m.Preis); S(side).Bought++; S(side).Men -= m.Mann; double warten = Phase == "setup" ? 30 : 25 + m.Preis * 0.2;
        var f = new Flieger { Id = ++fliegerNr, M = m, Side = side, Kdr = Handelt(side), Hp = m.Hp, Wartet = Time, Bereit = Time + warten }; f.Huelle = new Unit(f.Id, m.Def, side, -9999, -9999) { Kdr = f.Kdr }; f.Huelle.Visible[0] = f.Huelle.Visible[1] = true; Flieger.Add(f); if (side == Player && f.Kdr == 0 && Phase == "battle") Log($"Zum Flugplatz verlegt: {m.Name}", side); return f;
    }
    public string? EinsatzNein(Flieger f) => Phase != "battle" ? "erst im Gefecht" : f.Z != LZ.Boden ? "schon im Einsatz" : Time < f.Bereit ? $"noch {f.Bereit - Time:0} s" : null;

    // ------------------------------------------------------------ Einsatz

    Pt Platz(Flieger f, double seitlich, double weit) { bool links = Map.Hq[(int)f.Side + (Zwei ? 2 * f.Kdr : 0)].X < Map.Width / 2; return new Pt(links ? -weit : Map.Width + weit, Clamp(seitlich, -200, Map.Height + 200)); }
    double Ueber(Flieger f) => f.H0 - GH(Clamp(f.X, 0, Map.Width), Clamp(f.Y, 0, Map.Height));
    void Start(Flieger f, double y, double hoch, double weit)
    {
        var p = Platz(f, y, weit); f.X = f.PX = p.X; f.Y = f.PY = p.Y; f.H0 = f.PH0 = GH(Clamp(p.X, 0, Map.Width), Clamp(p.Y, 0, Map.Height)) + hoch; f.H = f.PH = p.X < 0 ? 0 : Math.PI; f.Nick = f.PNick = f.Roll = f.PRoll = 0; f.V = f.M.V; f.Z = LZ.Anflug; f.T0 = Time; f.Phase = 0; f.Anflug = 0; f.Abgebrochen = f.Sirene = false; f.Feuer = 0; f.Brennt = 0; f.Bomben = f.M.Bomben.Sum(b => b.n); f.Einsaetze++; f.Huelle.X = f.X; f.Huelle.Y = f.Y;
    }
    /// <summary>Angriff auf einen Punkt oder eine Einheit, die das Flugzeug verfolgt, solange sie gesehen wird. Bomber legen ihren Teppich längs der Richtung; Jäger greifen mit Bordwaffen an</summary>
    public bool OrderEinsatz(Flieger f, double x, double y, Unit? ziel = null, double? richtung = null)
    {
        if (EinsatzNein(f) != null) return false; f.Ziel = new Pt(Clamp(x, 5, Map.Width - 5), Clamp(y, 5, Map.Height - 5)); f.Gegner = null; f.Folgt = f.M.Bomber ? null : ziel;
        if (f.M.Bomber)
        {
            // gerader Anflug auf der Linie des Teppichs, immer von der eigenen Seite her
            double vorn = Platz(f, 0, 0).X <= 0 ? 0 : Math.PI, k = richtung ?? vorn; if (Math.Cos(AngleDiff(k, vorn)) < 0) k += Math.PI; f.Kurs = k; double c = Math.Cos(k), s = Math.Sin(k), rand = 1e9; if (Math.Abs(c) > 0.01) rand = Math.Min(rand, c > 0 ? f.Ziel.X / c : (f.Ziel.X - Map.Width) / c); if (Math.Abs(s) > 0.01) rand = Math.Min(rand, s > 0 ? f.Ziel.Y / s : (f.Ziel.Y - Map.Height) / s);
            Start(f, f.Ziel.Y, Flughoehe, Draussen); double weg = Math.Max(rand + 900, f.M.V * Math.Sqrt(2 * Flughoehe / 9.81) + f.M.Lang / 2 + 950); f.X = f.PX = f.Ziel.X - c * weg; f.Y = f.PY = f.Ziel.Y - s * weg; f.H = f.PH = k; f.H0 = f.PH0 = GH(f.Ziel.X, f.Ziel.Y) + Flughoehe; f.Ax = Rng.Gauss() * 11; f.Ay = Rng.Gauss() * 6;
        }
        else Start(f, f.Ziel.Y + f.R.Next(-220, 221), f.M.Art == LuftArt.Sturz ? 560 : 210, Draussen);
        if (f.Side == Player && f.Kdr == 0) Log(f.Folgt != null ? $"{f.M.Kurz} verfolgt {f.Folgt.Def.Short}" : $"{f.M.Kurz} im Anflug", f.Side); else if (Player is Nation me && f.Side != me) Log($"Feindliches Flugzeug gemeldet: {f.M.Name}", me); return true;
    }
    const double Flughoehe = 620;
    /// <summary>Zielpunkt nachführen: dorthin, wo die gesehene Einheit beim Einschlag sein dürfte</summary>
    void Nachfuehren(Flieger f)
    {
        if (f.Folgt is not { } u || f.Ziel == null || f.Phase > 1 || f.Z is not (LZ.Anflug or LZ.Angriff)) return; if (u.Dead || u.MountId > 0) { f.Folgt = null; return; } if (!u.Visible[(int)f.Side]) return;
        double d = Hyp(u.X - f.X, u.Y - f.Y); if (f.Phase == 1 && d < (f.M.Art == LuftArt.Sturz ? 110 : 330)) { f.Folgt = null; return; } double eta = Math.Min(14, d / Math.Max(60, f.V) + (f.M.Art == LuftArt.Sturz ? 3 : 1)), v = u.V * (u.Reverse ? -1 : 1), vx = Math.Cos(u.Heading) * v * eta, vy = Math.Sin(u.Heading) * v * eta; if (u.Path.Count > 0) { double g = Hyp(u.Path[^1].X - u.X, u.Path[^1].Y - u.Y), L = Hyp(vx, vy); if (L > g && L > 0) { vx *= g / L; vy *= g / L; } }
        f.Ziel = new Pt(Clamp(u.X + vx, 5, Map.Width - 5), Clamp(u.Y + vy, 5, Map.Height - 5)); if (f.M.Art == LuftArt.Tief && f.Phase == 1) { f.Ax = f.Ziel.X + Math.Cos(f.Id * 2.4) * 5; f.Ay = f.Ziel.Y + Math.Sin(f.Id * 2.4) * 5; }
    }
    /// <summary>Alarmstart: bereite Jäger steigen gegen jedes feindliche Flugzeug auf, höchstens zwei gegen einen Bomber</summary>
    void Alarm()
    {
        foreach (var ein in Flieger.Where(q => q.Oben && q.Z is LZ.Anflug or LZ.Angriff).ToList())
        {
            int dran = Flieger.Count(q => q.Gegner == ein && (q.Oben || q.Z == LZ.Alarm)), soll = ein.M.Jaeger ? 1 : 2; if (dran >= soll || Time - ein.T0 < 2) continue;
            var j = Flieger.Where(q => q.Side != ein.Side && q.M.Jaeger && q.Abfangen && q.Z == LZ.Boden && Time >= q.Bereit).OrderBy(q => q.Id).FirstOrDefault(); if (j == null) continue;
            j.Z = LZ.Alarm; j.T0 = Time + 1 + 3 * Rng.Next(); j.Gegner = ein; if (j.Side == Player) Log($"Alarmstart: {j.M.Kurz} gegen {ein.M.Kurz}", j.Side);
        }
    }
    void UpdateLuft(double dt)
    {
        if (Flieger.Count == 0) return; if (Time >= alarmAt) { alarmAt = Time + 0.5; Alarm(); }
        for (int i = flakTreffer.Count - 1; i >= 0; i--) { var (t, f, dmg, von) = flakTreffer[i]; if (Time < t) continue; flakTreffer.RemoveAt(i); if (f.Oben && f.Z != LZ.Absturz) LuftSchaden(f, dmg, von); }
        foreach (var f in Flieger.ToList())
        {
            f.PX = f.X; f.PY = f.Y; f.PH0 = f.H0; f.PH = f.H; f.PNick = f.Nick; f.PRoll = f.Roll;
            if (f.Z == LZ.Alarm && Time >= f.T0) { if (f.Gegner is { Oben: true } g && g.Z != LZ.Absturz) Start(f, g.Y + Rng.Range(-150, 150), 380, 900); else { f.Z = LZ.Boden; f.Gegner = null; } }
            if (!f.Oben) continue; if (f.Z == LZ.Absturz) { Fallen(f, dt); continue; }
            Nachfuehren(f); if (f.Gegner != null) Jagen(f, dt); else if (f.Z == LZ.Abflug) Heim_(f, dt); else if (f.M.Bomber) Teppich(f, dt); else if (f.M.Art == LuftArt.Sturz) Stuerzen(f, dt); else Tiefflug(f, dt);
            if (f.M.Heck && f.Z != LZ.Absturz) Heckschuetze(f, dt); f.Huelle.X = f.X; f.Huelle.Y = f.Y; if (f.Brennt > 0) LuftSchaden(f, f.Brennt * dt, null);
        }
        Flak(dt);
    }

    // ------------------------------------------------------------ Fliegen

    /// <summary>dreht die Flugrichtung mit begrenzter Drehgeschwindigkeit zur gewünschten; die Querlage folgt aus der Kurve</summary>
    void Lenken(Flieger f, double wx, double wy, double wz, double v, double wende, double dt)
    {
        double L = Math.Sqrt(wx * wx + wy * wy + wz * wz); if (L < 1e-6) return; wx /= L; wy /= L; wz /= L; double c = Math.Cos(f.Nick), dx = Math.Cos(f.H) * c, dy = Math.Sin(f.H) * c, dz = Math.Sin(f.Nick), dot = Clamp(dx * wx + dy * wy + dz * wz, -1, 1), a = Acos_(dot), h0 = f.H;
        if (a > 1e-4) { double s = Math.Min(1, wende * dt / a); if (a > 2.8) { wx = -dy; wy = dx; wz = 0.1; } double q = Math.Sin(a); if (q < 0.05 || a > 2.8) { dx += (wx - dx) * s; dy += (wy - dy) * s; dz += (wz - dz) * s; } else { double k0 = Math.Sin((1 - s) * a) / q, k1 = Math.Sin(s * a) / q; dx = dx * k0 + wx * k1; dy = dy * k0 + wy * k1; dz = dz * k0 + wz * k1; } double n = Math.Sqrt(dx * dx + dy * dy + dz * dz); f.Nick = Math.Asin(Clamp(dz / n, -1, 1)); if (Hyp(dx, dy) > 0.05) f.H += AngleDiff(Math.Atan2(dy, dx), f.H); }
        double dreh = AngleDiff(f.H, h0) / Math.Max(1e-6, dt), roll = Clamp(Math.Atan2(f.V * dreh, 9.81), -1.15, 1.15) * Math.Cos(f.Nick); f.Roll += Clamp(roll - f.Roll, -1.6 * dt, 1.6 * dt); f.V += Clamp(v - f.V, -14 * dt, (f.Nick < -0.5 ? 22 : 10) * dt); Ruecken(f, dt);
    }
    void Ruecken(Flieger f, double dt) { double c = Math.Cos(f.Nick); f.X += Math.Cos(f.H) * c * f.V * dt; f.Y += Math.Sin(f.H) * c * f.V * dt; f.H0 += Math.Sin(f.Nick) * f.V * dt; }
    /// <summary>waagrecht zu einem Punkt, dabei auf die gewünschte Höhe über Grund</summary>
    void Zu(Flieger f, double x, double y, double hoch, double v, double wende, double dt) { double dx = x - f.X, dy = y - f.Y, k = f.H + Clamp(AngleDiff(Math.Atan2(dy, dx), f.H), -1.2, 1.2); Lenken(f, Math.Cos(k), Math.Sin(k), Clamp((hoch - Ueber(f)) / 260, -0.35, 0.45), v, wende, dt); }
    void Abdrehen(Flieger f, string? warum = null) { f.Z = LZ.Abflug; f.Gegner = null; if (warum != null && f.Side == Player && f.Kdr == 0) Log($"{f.M.Kurz} {warum}", f.Side); }
    void Heim_(Flieger f, double dt)
    {
        var p = Platz(f, f.Y, 2500); Zu(f, p.X, p.Y, f.M.Bomber ? Flughoehe : f.M.Jaeger ? 320 : 260, f.M.V * 1.05, f.M.Wende, dt); double aus = Math.Max(Math.Max(-f.X, f.X - Map.Width), Math.Max(-f.Y, f.Y - Map.Height)); if (aus < Heimweg) return;
        double schaden = 1 - f.Hp / f.M.Hp; f.Z = LZ.Boden; f.Wartet = Time; f.Bereit = Time + f.M.Pause * (1 + 0.7 * schaden); f.Hp = f.M.Hp; f.Brennt = 0; f.Ziel = null; f.Folgt = null; f.Huelle.X = f.Huelle.Y = -9999;
    }

    // ------------------------------------------------------------ Angriff

    void Stuerzen(Flieger f, double dt)
    {
        var z = f.Ziel!; double dx = z.X - f.X, dy = z.Y - f.Y, d = Hyp(dx, dy), zz = GH(z.X, z.Y), h = f.H0 - zz;
        if (f.Phase == 0) { Zu(f, z.X, z.Y, 560, f.M.V, f.M.Wende, dt); if (d < h * 0.27 + 78) { f.Phase = 1; f.Z = LZ.Angriff; Ev(new Fx { Kind = "sirene", X0 = f.X, Y0 = f.Y, Z0 = f.H0, T0 = Time, Dur = 0.1, UnitId = f.Id, Side = f.Side }); } return; }
        if (f.Phase == 1) { f.Sirene = true; Lenken(f, dx, dy, zz - f.H0, 138, 0.95, dt); if (h < 262 || Time - f.T0 > 70) { var b = f.M.Bomben; int nr = 0; foreach (var (kg, n) in b) for (int i = 0; i < n; i++) Werfen(f, kg, z.X + Rng.Gauss() * f.M.Streu * (kg >= 200 ? 1 : 1.7) * Ruhe(f), z.Y + Rng.Gauss() * f.M.Streu * (kg >= 200 ? 1 : 1.7) * Ruhe(f), nr++); f.Bomben = 0; f.Phase = 2; f.Sirene = false; } return; }
        Lenken(f, Math.Cos(f.H), Math.Sin(f.H), 0.42, 110, 0.85, dt); if (f.Nick > 0.15) Abdrehen(f);
    }
    /// <summary>unter Beschuss zielt niemand ruhig</summary>
    double Ruhe(Flieger f) => 1 + (Time - f.Beschuss < 6 ? 0.45 : 0) + 0.5 * (1 - f.Hp / f.M.Hp);
    void Tiefflug(Flieger f, double dt)
    {
        var z = f.Ziel!; double dx = z.X - f.X, dy = z.Y - f.Y, d = Hyp(dx, dy), zz = GH(z.X, z.Y), h = f.H0 - zz, vor = dx * Math.Cos(f.H) + dy * Math.Sin(f.H), v = f.M.V;
        if (f.Phase == 0) { Zu(f, z.X, z.Y, 200, v, f.M.Wende, dt); if (d < 720 && vor > d * 0.97) { f.Phase = 1; f.Z = LZ.Angriff; f.Ax = z.X + Rng.Gauss() * 6; f.Ay = z.Y + Rng.Gauss() * 6; f.Abwurf = 0; } else if (d < 400 && vor < d * 0.9) { f.Phase = 3; f.T0 = Time; } return; }
        if (f.Phase == 1)
        {
            // flacher Sturz auf einen Punkt über dem Ziel, dabei Bordwaffen; die Bomben fallen als Reihe längs der Flugbahn
            bool bomben = f.Bomben > 0; Lenken(f, f.Ax - f.X, f.Ay - f.Y, zz + (bomben ? 62 : 22) - f.H0, v * 1.08, f.M.Wende, dt); if (d < 560 && d > 210) Bordwaffen(f, dt);
            if (bomben) { double vz = Math.Sin(f.Nick) * f.V, vh = Math.Cos(f.Nick) * f.V, T = (vz + Math.Sqrt(vz * vz + 2 * 9.81 * Math.Max(1, h))) / 9.81; int n = f.M.Bomben.Sum(b => b.n), i = n - f.Bomben; double reihe = Math.Min(12, 80.0 / n), ziel = (i - (n - 1) / 2.0) * reihe; if (vh * T - vor >= ziel) { int kg = f.M.Bomben[0].kg, k = i; foreach (var (g, m) in f.M.Bomben) { if (k < m) { kg = g; break; } k -= m; } double s = f.M.Streu * Ruhe(f), a = Rng.Gauss() * s, q = Rng.Gauss() * s * 0.75, c = Math.Cos(f.H), e = Math.Sin(f.H), w = ziel; Werfen(f, kg, f.X + c * (vh * T + a) - e * q, f.Y + e * (vh * T + a) + c * q, i); f.Bomben--; } }
            if (vor < (bomben ? -70 : 120) || Ueber(f) < 34 || f.Bomben == 0 && f.M.Bomben.Length > 0 && f.Anflug == 0 && vor < 60) { f.Phase = 2; f.T0 = Time; f.Anflug++; f.Bomben = 0; } return;
        }
        if (f.Phase == 2) { Lenken(f, Math.Cos(f.H), Math.Sin(f.H), Ueber(f) < 130 ? 0.34 : 0.02, v, f.M.Wende * 1.2, dt); if (f.Anflug >= f.M.Anfluege) { if (Ueber(f) > 90) Abdrehen(f); } else if (Time - f.T0 > 5) { f.Phase = 3; f.T0 = Time; } return; }
        // Kehre für den nächsten Anflug: weit genug weg, dann zurück
        if (d < 760 && Time - f.T0 < 14) Lenken(f, -dx, -dy, Clamp((210 - Ueber(f)) / 260, -0.3, 0.4) * d, v, f.M.Wende, dt); else { f.Phase = 0; f.Z = LZ.Anflug; } if (Time - f.T0 > 30) Abdrehen(f);
    }
    /// <summary>waagrechter Anflug auf der Linie des Teppichs; die Bomben fallen in gleichen Abständen, lange bevor die Maschine über dem Ziel ist</summary>
    void Teppich(Flieger f, double dt)
    {
        var z = f.Ziel!; double c = Math.Cos(f.Kurs), s = Math.Sin(f.Kurs), dx = z.X - f.X, dy = z.Y - f.Y, vor = dx * c + dy * s, quer = -dx * s + dy * c, h = Math.Max(1, f.H0 - GH(z.X, z.Y)), T = Math.Sqrt(2 * h / 9.81), k = f.Kurs + Clamp(quer / 320, -0.5, 0.5);
        Lenken(f, Math.Cos(k), Math.Sin(k), Clamp((Flughoehe - h) / 400, -0.2, 0.2), f.M.V, f.M.Wende, dt); int n = f.M.Bomben.Sum(b => b.n), i = n - f.Bomben; if (f.Phase == 2) { if (Time - f.T0 > 4) Abdrehen(f); return; }
        double wurf = vor - f.V * T, L = f.M.Lang; if (wurf < L * 0.5 + 260) f.Z = LZ.Angriff; if (i >= n) { f.Phase = 2; f.T0 = Time; return; } if (wurf > L * 0.5 - L * i / Math.Max(1, n - 1)) return; f.Phase = 1;
        double st = f.M.Streu * Ruhe(f), a = -L * 0.5 + L * i / Math.Max(1, n - 1) + f.Ax * Ruhe(f) + Rng.Gauss() * st, q = f.Ay * Ruhe(f) + Rng.Gauss() * st; Werfen(f, f.M.Bomben[0].kg, z.X + c * a - s * q, z.Y + s * a + c * q, i); f.Bomben--;
    }
    /// <summary>Bombe auf ihrer natürlichen Bahn; die Streuung verschiebt den Einschlag ein wenig</summary>
    void Werfen(Flieger f, int kg, double ix, double iy, int nr)
    {
        double vz = Math.Sin(f.Nick) * f.V, zz = GH(ix, iy), h = Math.Max(4, f.H0 - zz), T = (vz + Math.Sqrt(vz * vz + 2 * 9.81 * h)) / 9.81; T = Math.Max(0.4, T);
        Shots.Add(new Shot { X = f.X, Y = f.Y, Z = f.H0 - 1.5, PX = f.X, PY = f.Y, PZ = f.H0 - 1.5, VX = (ix - f.X) / T, VY = (iy - f.Y) / T, VZ = vz, G = 9.81, W = Bombe(kg), Kind = WK.Howitzer, Side = f.Side, From = f.Id, By = f.Huelle, Max = 1e9, Life = T + 2, DmgK = 1, Bombe = kg, Nr = nr }); Ev(new Fx { Kind = "abwurf", X0 = f.X, Y0 = f.Y, Z0 = f.H0, T0 = Time, Dur = 0.1, UnitId = f.Id, R = kg, Side = f.Side });
    }
    void Bordwaffen(Flieger f, double dt)
    {
        f.Feuer -= dt; if (f.Feuer > 0) return; bool kan = f.M.Kanone > 0; f.Feuer += 1 / (f.M.Mg * (kan ? 1.3 : 1.6)); f.MgBis = Time + 0.12; f.Zuletzt = Time; int nr = f.Huelle.Kills0++; bool gross = kan && nr % 2 == 0;
        // die Garbe läuft vor der Maschine her durch das Ziel
        double c = Math.Cos(f.Nick), rx = Math.Cos(f.H), ry = Math.Sin(f.H), q = nr % 2 == 0 ? 1.6 : -1.6, ox = f.X + rx * 3 - ry * q, oy = f.Y + ry * 3 + rx * q, z = f.Ziel!.X, d = Hyp(f.Ziel.X - f.X, f.Ziel.Y - f.Y), lauf = Clamp(1 - (d - 210) / 350, 0, 1), tx = f.Ziel.X + rx * (lauf * 64 - 36) + Rng.Gauss() * 2.6, ty = f.Ziel.Y + ry * (lauf * 64 - 36) + Rng.Gauss() * 2.6, tz = GH(tx, ty), L = Math.Sqrt((tx - ox) * (tx - ox) + (ty - oy) * (ty - oy) + (tz - f.H0) * (tz - f.H0)), v = 760;
        var w = gross ? new Weapon { Name = "Bordkanone", Range = 700, Ap = f.M.Kanone, Dmg = 4, He = 2, Supp = 12, Aoe = 2 } : MgBord; Shots.Add(new Shot { X = ox, Y = oy, Z = f.H0 - 0.6, PX = ox, PY = oy, PZ = f.H0 - 0.6, VX = (tx - ox) / L * v, VY = (ty - oy) / L * v, VZ = (tz - f.H0) / L * v, G = 0, W = w, Kind = gross ? WK.Auto : WK.HeavyMg, Side = f.Side, From = f.Id, By = f.Huelle, Max = 900, Life = 2, DmgK = 1, SuppK = 14, Tracer = nr % 2 == 0, Nr = nr });
    }

    // ------------------------------------------------------------ Luftkampf

    void Jagen(Flieger f, double dt)
    {
        var g = f.Gegner!; double wo = Time - f.T0; bool weg = !g.Oben || g.Z == LZ.Absturz || g.Z == LZ.Abflug && Math.Max(Math.Max(-g.X, g.X - Map.Width), Math.Max(-g.Y, g.Y - Map.Height)) > 250; if (weg || wo > 75 || f.Hp < f.M.Hp * 0.35) { f.Gegner = null; var n = weg && wo < 50 && f.Hp > f.M.Hp * 0.6 ? Flieger.FirstOrDefault(q => q.Side != f.Side && q.Z is LZ.Anflug or LZ.Angriff && !Flieger.Any(p => p.Gegner == q)) : null; if (n != null) f.Gegner = n; else Abdrehen(f, weg ? null : "dreht ab"); return; }
        double dx = g.X - f.X, dy = g.Y - f.Y, dz = g.H0 - f.H0, d = Math.Sqrt(dx * dx + dy * dy + dz * dz), vor = Clamp(d / 480, 0, 1.2) + (d > 500 ? Clamp(d / (f.V + 1) * 0.55, 0, 7) : 0), gc = Math.Cos(g.Nick); double tx = dx + Math.Cos(g.H) * gc * g.V * vor, ty = dy + Math.Sin(g.H) * gc * g.V * vor, tz = dz + Math.Sin(g.Nick) * g.V * vor;
        if (d < 42) { tx = Math.Cos(f.H) - Math.Sin(f.H) * 0.5; ty = Math.Sin(f.H) + Math.Cos(f.H) * 0.5; tz = 0.35; } else if (Ueber(f) < 55) tz = Math.Max(tz, d * 0.25); f.Z = d < 900 ? LZ.Angriff : LZ.Anflug;
        double v = d < 170 && Math.Cos(AngleDiff(f.H, g.H)) > 0.5 ? Math.Max(f.M.V * 0.72, g.V + 4) : f.M.V; Lenken(f, tx, ty, tz, v, f.M.Wende, dt);
        double c = Math.Cos(f.Nick), aus = Acos_(Clamp((dx * Math.Cos(f.H) * c + dy * Math.Sin(f.H) * c + dz * Math.Sin(f.Nick)) / Math.Max(1, d), -1, 1)); if (d < 300 && d > 30 && aus < 0.13) { f.Zuletzt = Time; Garbe(f, g, 9, dt); if (Rng.Next() < dt * 1.45 * (1 - d / 420) * (1 - aus / 0.2)) { if (LuftSchaden(g, f.M.MgSchaden * Rng.Range(0.6, 1.5), f.Huelle)) f.Abschuesse++; } }
        // Jäger wehrt sich: der Verfolgte nimmt den Kampf auf
        if (g.M.Jaeger && g.Gegner == null && g.Z != LZ.Abflug && g.Ziel != null && d < 500 && f.Side != g.Side) g.Gegner = f;
    }
    void Garbe(Flieger f, Flieger g, double rate, double dt) { f.Feuer -= dt; if (f.Feuer > 0) return; f.Feuer = 1 / rate; f.MgBis = Time + 0.12; int nr = f.Huelle.Kills0++; double q = nr % 2 == 0 ? 1.5 : -1.5; LuftSchuss(f.X + Math.Cos(f.H) * 3 - Math.Sin(f.H) * q, f.Y + Math.Sin(f.H) * 3 + Math.Cos(f.H) * q, f.H0 - 0.4, g, 780, 5, WK.HeavyMg, f.Side, f.Id, nr, 0, null); }
    void Heckschuetze(Flieger f, double dt)
    {
        Flieger? j = null; double bd = 260; foreach (var q in Flieger) if (q.Side != f.Side && q.Oben && q.Z != LZ.Absturz) { double d = Math.Sqrt(SQ_(q.X - f.X) + SQ_(q.Y - f.Y) + SQ_(q.H0 - f.H0)), a = Math.Abs(AngleDiff(Math.Atan2(q.Y - f.Y, q.X - f.X), f.H)); if (a > (f.M.Bomber ? 0.8 : 1.5) && d < bd) { bd = d; j = q; } } if (j == null || f.Sirene) return;
        Garbe(f, j, f.M.Bomber ? 9 : 5, dt); if (Rng.Next() < dt * (f.M.Bomber ? 0.5 : 0.33)) LuftSchaden(j, Rng.Range(4, 9), f.Huelle);
    }
    static double SQ_(double a) => a * a; static double Acos_(double c) => Math.Atan2(Math.Sqrt(Math.Max(0, 1 - c * c)), c);
    /// <summary>Leuchtspur in der Luft: fliegt auf den Vorhaltepunkt zu, trifft nichts am Boden; wolke > 0 zerlegt sich am Ende</summary>
    double LuftSchuss(double x, double y, double z, Flieger g, double v, double streu, WK kind, Nation side, int from, int nr, double wolke, Weapon? w)
    {
        double d = Math.Sqrt(SQ_(g.X - x) + SQ_(g.Y - y) + SQ_(g.H0 - z)), T = d / v, c = Math.Cos(g.Nick); for (int i = 0; i < 2; i++) { d = Math.Sqrt(SQ_(g.X + Math.Cos(g.H) * c * g.V * T - x) + SQ_(g.Y + Math.Sin(g.H) * c * g.V * T - y) + SQ_(g.H0 + Math.Sin(g.Nick) * g.V * T - z)); T = d / v; } double tx = g.X + Math.Cos(g.H) * c * g.V * T + Rng.Gauss() * streu, ty = g.Y + Math.Sin(g.H) * c * g.V * T + Rng.Gauss() * streu, tz = g.H0 + Math.Sin(g.Nick) * g.V * T + Rng.Gauss() * streu;
        Shots.Add(new Shot { X = x, Y = y, Z = z, PX = x, PY = y, PZ = z, VX = (tx - x) / T, VY = (ty - y) / T, VZ = (tz - z) / T, W = w ?? MgBord, Kind = kind, Side = side, From = from, Life = T * (wolke > 0 ? 1 : 1.5), Max = 1e9, Luft = true, Wolke = wolke, Tracer = true, Nr = nr }); return T;
    }
    /// <summary>true, wenn das Flugzeug dadurch abstürzt</summary>
    public bool LuftSchaden(Flieger f, double dmg, Unit? von)
    {
        if (f.Z == LZ.Absturz) return false; f.Hp -= dmg; if (von != null) { f.Beschuss = Time; f.Huelle.LetzterTaeter = von; if (f.Hp < f.M.Hp * 0.4 && f.Brennt <= 0 && Rng.Next() < 0.25) f.Brennt = 2.2; }
        if (f.Hp <= 0)
        {
            f.Z = LZ.Absturz; f.Brennt = 1; f.Drall = Rng.Next() < 0.5 ? 1 : -1; f.Gegner = null; f.Sirene = false; f.T0 = Time; var b = S(f.Side).Von[f.Kdr]; b.LostLuft++; b.Lost += f.M.Preis; von ??= f.Huelle.LetzterTaeter; if (von != null && von.Side != f.Side) { var k = S(von.Side).Von[von.Kdr]; k.KillLuft++; k.KillWert += f.M.Preis; von.KillVeh++; } Log($"{f.M.Name} abgeschossen", null); return true;
        }
        if (von != null && f.Hp < f.M.Hp * 0.5 && !f.Abgebrochen && f.Z is LZ.Anflug or LZ.Angriff && f.Gegner == null && !f.M.Jaeger) { f.Abgebrochen = true; if (Rng.Next() < 0.55 && f.Phase < 2) { if (f.Bomben > 0) f.Bomben = 0; Abdrehen(f, "bricht den Angriff ab"); } } return false;
    }
    void Fallen(Flieger f, double dt)
    {
        f.Nick = Math.Max(-1.15, f.Nick - 0.42 * dt); f.Roll += f.Drall * (0.6 + Math.Min(2.2, (Time - f.T0) * 0.7)) * dt; f.H += f.Drall * 0.22 * dt; f.V = Math.Min(135, f.V + 6 * dt); Ruecken(f, dt); f.Huelle.X = f.X; f.Huelle.Y = f.Y; bool drin = f.X > 2 && f.Y > 2 && f.X < Map.Width - 2 && f.Y < Map.Height - 2; if (Ueber(f) > 1 && Time - f.T0 < 40) return; Flieger.Remove(f); if (!drin) return;
        double z = GH(f.X, f.Y); By = f.Huelle.LetzterTaeter; Explode(new Shot { X = f.X, Y = f.Y, Z = z, VX = Math.Cos(f.H), VY = Math.Sin(f.H), W = Bombe(f.Bomben > 0 ? 250 : 100), Kind = WK.Howitzer, Side = Enemy(f.Side), From = -1, By = By }, f.X, f.Y, z, "dirt"); By = null; AddFx(new Fx { Kind = "flugwrack", X0 = f.X, Y0 = f.Y, X1 = f.X, Y1 = f.Y, T0 = Time, Dur = 1e9, R = 5, Side = f.Side, Heading = f.H, UnitId = f.Id, DefId = f.M.Id }); Nav?.AddSolid(f.X, f.Y, 2.2);
    }

    // ------------------------------------------------------------ Flak

    /// <summary>Flugabwehrwaffe: Reichweite schräg in m, Schuss je Sekunde, Schaden je Treffer, Trefferaussicht je Schuss, Geschossgeschwindigkeit, Sprengwolke</summary>
    record struct FlakW(double R, double Takt, double Dmg, double P, double V, double Wolke, bool Gross);
    static FlakW? FlakVon(UnitDef d) => d.Id switch
    {
        "de_flak30" or "it_20" or "it_ac20" or "de_sdkfz222" => new(950, 4.0, 11, 0.062, 830, 0.5, false), "pl_bofors40" or "uk_bofors" or "us_40" => new(1350, 1.9, 30, 0.028, 850, 1.3, false), "su_37" => new(1300, 1.9, 28, 0.028, 860, 1.2, false),
        "de_flak88" or "it_90" or "it_ac90" or "su_85" or "us_90" => new(2300, 0.26, 36, 0.12, 800, 3.6, true), "su_dschk" => new(900, 5.0, 7, 0.018, 840, 0, false), _ => null
    };
    public static bool IstFlak(UnitDef d) => FlakVon(d) != null;
    void Flak(double dt)
    {
        if (!Flieger.Any(f => f.Oben && f.Z != LZ.Absturz)) return;
        foreach (var u in Units)
        {
            if (u.Dead || FlakVon(u.Def) is not { } w || u.State is US.Routed or US.Pinned || u.Limbered || u.Limbering || u.MountId > 0 || u.SetupLeft > 0 || u.Moving && !u.Armored || u.Order == OT.Attack && u.LuftBis < Time && Time - u.LastFired < 4) continue; if (!u.Armored && u.Def.Mobility == "towed" && !Men.Manned(u, Time) || u.Men.Count > 0 && u.Men.Count(Men.Able) < 2 || u.Def.Deck > 0 && (u.DeckOk <= 0 || u.Moving)) continue;
            Flieger? z = null; double bd = 1e9, z0 = GH(u.X, u.Y) + 1.4; foreach (var f in Flieger) { if (f.Side == u.Side || !f.Oben || f.Z == LZ.Absturz) continue; double q = Hyp(f.X - u.X, f.Y - u.Y), dd = Math.Sqrt(q * q + SQ_(f.H0 - z0)); if (dd > w.R || w.Gross && dd < 320 || f.H0 - z0 > q * 11) continue; if (f == u.LuftZiel) dd *= 0.7; if (dd < bd) { bd = dd; z = f; } }
            if (z == null) continue; if (u.LuftZiel != z || Time > u.LuftBis) { u.LuftZiel = z; if (Time > u.LuftBis + 2) u.LuftAb = Time + (w.Gross ? 2.2 : 1.1) + Rng.Next(); } u.LuftBis = Time + 1.2; double hd = Hyp(z.X - u.X, z.Y - u.Y), want = Math.Atan2(z.Y - u.Y + Math.Sin(z.H) * z.V * hd / w.V, z.X - u.X + Math.Cos(z.H) * z.V * hd / w.V), rate = (w.Gross ? 0.45 : 1.2) * dt; u.Aim += Clamp(AngleDiff(want, u.Aim), -rate, rate); if (!u.Armored) u.Threat = u.Aim; double el = Clamp(Math.Atan2(z.H0 - z0, hd), 0.02, 1.35); u.AimEl += Clamp(el - u.AimEl, -rate * 0.8, rate * 0.8);
            if (Time < u.LuftAb || Math.Abs(AngleDiff(want, u.Aim)) > 0.10 || Math.Abs(el - u.AimEl) > 0.12) continue; var ws = u.Weapons[0]; u.LuftAb = Time + 1 / w.Takt * Rng.Range(0.8, 1.2); ws.Fired++; u.LastFired = Time; double L = u.Def.GunM > 0 ? u.Def.GunM : w.Gross ? 3.6 : 1.5, ce = Math.Cos(u.AimEl), ox = u.X + Math.Cos(u.Aim) * L * ce, oy = u.Y + Math.Sin(u.Aim) * L * ce, oz = z0 + Math.Sin(u.AimEl) * L;
            double fern = bd / w.R, T = LuftSchuss(ox, oy, oz, z, w.V, 4 + bd * 0.012, w.Dmg < 10 ? WK.HeavyMg : w.Gross ? WK.Gun : WK.Auto, u.Side, u.Id, ws.Fired, w.Wolke, ws.W); Ev(new Fx { Kind = "round", X0 = ox, Y0 = oy, Z0 = oz, X1 = ox + Math.Cos(u.Aim), Y1 = oy + Math.Sin(u.Aim), Z1 = oz + Math.Sin(u.AimEl), T0 = Time, Dur = 0.1, R = (int)(w.Gross ? WK.Gun : w.Dmg < 10 ? WK.HeavyMg : WK.Auto), Side = u.Side, UnitId = u.Id, Slot = 0, Nr = ws.Fired });
            double p = w.P * (1 - 0.6 * fern) * (1 - Math.Min(0.7, u.Supp / 130)); z.Beschuss = bd < w.R * 0.7 ? Time : z.Beschuss; if (Rng.Next() < p) flakTreffer.Add((Time + T, z, w.Dmg * Rng.Range(0.6, 1.5), u));
        }
    }
}
