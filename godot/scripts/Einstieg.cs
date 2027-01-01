using Godot;
using System;
using System.Collections.Generic;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>Darstellung des Ein- und Aussteigens: Der Mann steigt vom Boden über Klappe oder Bordwand auf genau den Sitz, auf dem er danach mitfährt, und springt von dort wieder ab.</summary>
public partial class UnitsView
{
    /// <summary>wie viele Plätze die eigene Besatzung belegt; dahinter sitzen die Mitfahrer</summary>
    int Eigene(Unit u, VehiclePlan pl) => bedient.TryGetValue(u.Def.Model, out var bd) && bd.Sitze >= 0 ? bd.Sitze : u.Def.Deck > 0 ? 1 : u.Def.Category == "at" ? Math.Min(pl.Seats.Count, u.Def.Crew - 1) : pl.Cab ? 0 : 1;
    void Mitfahrer(Unit u, Soldier s, int i, VehicleModel m, in Transform3D bt, int platz) { var pl = m.Plan; if (platz < 0 || platz >= pl.Seats.Count) return; var st = pl.Seats[platz]; var f = Fg(s); f.Face = -(bt.Basis * new Basis(Vector3.Up, st.yaw)).GetEuler().Y; Pose("seat", KitOf(u.Def, w.Year, i), "+S", bt * new Transform3D(new Basis(Vector3.Up, st.yaw), st.p + Vector3.Up * 0.05f), 0, f.Tint); }
    static float Glatt(float t, float a, float b) { t = Mathf.Clamp((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    /// <summary>true = der Mann sitzt im oder klettert am Fahrzeug und ist gezeichnet</summary>
    bool Einsteiger(Unit u, Soldier s, int i, float a)
    {
        if (s.Wagen == 0 || s.State != SS.Ok || !(s.Riding && s.Wagen > 0 || World.Steigt(s))) return false; VehicleModel? m; Transform3D bt, ch; Vector3 sitz; float gier; bool sichtbar = true; var f = Fg(s); float half, wide, rear, wand; string kit = KitOf(u.Def, w.Year, i);
        if (s.Wagen > 0)
        {
            if (w.Get(s.Wagen) is not { } c || !vehs.TryGetValue(c.Id, out var v)) return s.Riding; m = v.M; bt = m.Body.GlobalTransform; ch = m.GlobalTransform; var pl = m.Plan; int k = Eigene(c, pl) + s.Platz; if (s.Riding) { Mitfahrer(u, s, i, m, bt, k); return true; }
            sichtbar = k < pl.Seats.Count; half = pl.Half; wide = pl.Wide; rear = pl.Rear; if (sichtbar) { sitz = pl.Seats[k].p; gier = pl.Seats[k].yaw; } else { sitz = new Vector3(rear * 0.45f, pl.Seats.Count > 0 ? pl.Seats[^1].p.Y : 1.15f, 0); gier = 0; } wand = pl.Bord > 0 ? pl.Bord + 0.02f : c.Def.Look.Kind == "spw" ? 0.62f : 0.36f;
        }
        else
        {
            if (u.Tow is not { Dead: false } t || !tows.TryGetValue(u.Id, out var v)) return false; if (t.Truck && v.Truck is { } tm) { m = tm; bt = v.T * tm.Body.Transform; ch = v.T; var pl = m.Plan; sichtbar = s.Platz < pl.Seats.Count; half = pl.Half; wide = pl.Wide; rear = pl.Rear; if (sichtbar) { sitz = pl.Seats[s.Platz].p; gier = pl.Seats[s.Platz].yaw; } else { sitz = new Vector3(-0.4f, 1.15f, 0); gier = 0; } wand = pl.Bord > 0 ? pl.Bord + 0.02f : 0.30f; }
            else { bt = ch = v.T; var q = w.SeatOf(t, s.Platz); if (q.horse) return false; sitz = new Vector3((float)q.fwd, 1.24f, (float)q.side); gier = 0; half = 0.7f; wide = 0.75f; rear = -0.7f; wand = 0.05f; }
        }
        bool auf = s.ClimbK == "auf"; float p = Mathf.Clamp((float)((s.ClimbT - (1 - a) * 0.05) / s.ClimbDur), 0, 1); float gx = (float)(auf ? s.ClX0 : s.ClX1), gz = (float)(auf ? s.ClY0 : s.ClY1); var G = new Vector3(gx, g.Stand(gx, gz), gz); var lo = ch.AffineInverse() * G;
        var S = bt * (sitz + new Vector3(0, 0.05f - 0.42f, 0)); bool heck = lo.X < rear - 0.1f && Math.Abs(lo.Z) < wide; var kl = heck ? new Vector3(rear - 0.02f, 0, Mathf.Clamp(lo.Z, -wide * 0.6f, wide * 0.6f)) : new Vector3(Mathf.Clamp(Mathf.Lerp(lo.X, sitz.X, 0.5f), -half, half), 0, Math.Sign(lo.Z) * (wide - 0.06f)); kl.Y = sitz.Y - 0.37f + wand; var K = bt * kl;
        Vector3 o; float face; float sitzYaw = -(bt.Basis * new Basis(Vector3.Up, gier)).GetEuler().Y, rein = MathF.Atan2(K.Z - G.Z, K.X - G.X), d0 = Mathf.Wrap(sitzYaw - rein, -Mathf.Pi, Mathf.Pi);
        if (auf)
        {
            float h1 = Glatt(p, 0.24f, 0.50f), h2 = Glatt(p, 0.48f, 0.84f), y1 = Glatt(p, 0.24f, 0.50f), y2 = Glatt(p, 0.54f, 0.72f); var R = G.Lerp(K, h1 * 0.96f).Lerp(S, h2); o = new Vector3(R.X, Mathf.Lerp(Mathf.Lerp(G.Y, K.Y, y1), S.Y, y2), R.Z); face = rein + d0 * Glatt(p, 0.62f, 0.94f);
            // der letzte Schritt an die Wand: das Modell beginnt dort, wo der Mann wirklich steht
        }
        else
        {
            float h1 = Glatt(p, 0.10f, 0.46f), y1 = Glatt(p, 0.18f, 0.42f), t2 = Mathf.Clamp((p - 0.50f) / 0.24f, 0, 1); var R = S.Lerp(K, h1).Lerp(G, t2); o = new Vector3(R.X, Mathf.Lerp(S.Y, K.Y, y1) + (G.Y - K.Y) * t2 * t2 + 0.35f * t2 * (1 - t2), R.Z); float raus = rein + Mathf.Pi, d1 = Mathf.Wrap(raus - sitzYaw, -Mathf.Pi, Mathf.Pi); face = sitzYaw + d1 * Glatt(p, 0.06f, 0.40f);
        }
        if (!sichtbar && (auf ? p > 0.80f : p < 0.14f)) return true; var cc = Man.Clips[auf ? "aufsitz" : "absitz"]; float fq = p * (cc.Count - 1); int i0 = Math.Min((int)fq, cc.Count - 2); f.Face = face; f.Ox = f.Oy = 0; f.Clip = auf ? "aufsitz" : "absitz"; f.Phase = p; f.Blend = 1; f.Mv = 0;
        string wpn = Weapon(u, s, kit, i); if (!wpn.StartsWith("+")) wpn = "+S"; Fig_(kit, wpn, Yaw(o, face), cc.Start + i0, cc.Start + i0 + 1, fq - i0, f.Tint); return true;
    }
}
