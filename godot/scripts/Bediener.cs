using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>Bedienung an allen von aussen sichtbaren Fahrzeugwaffen: Richt- und Ladeschützen auf Selbstfahrlafetten, Schützen an Drehstütze und Luke</summary>
public partial class UnitsView
{
    /// <summary>Mann an der Kanone: Tätigkeit, Platz gegen den Drehpunkt (vorn, rechts), Höhe der Füsse über dem Boden, Drehung zum Verschluss</summary>
    record Kanonier(string Rolle, float X, float Y, float Fuss, float Zu);
    /// <summary>Mann am MG: Haltung, Griff hinter dem Drehpunkt; der Platz folgt der Waffe innerhalb des Kampfraums</summary>
    record Schuetze(string Clip, float Griff, bool Dach = false);
    /// <summary>Kampfraum (von, bis, halbe Breite), Zahl der gezeichneten Sitzenden (-1: wie bisher), Kanoniere und MG-Schützen</summary>
    record Bedienung(float X0, float X1, float B, int Sitze, Kanonier[] K, Schuetze[] S);
    static readonly Dictionary<string, Bedienung> bedient = new()
    {
        ["de_pzj1"] = new(-0.62f, 0.10f, 0.50f, 0, new Kanonier[] { new("layS", -0.62f, -0.40f, 0.62f, 0), new("loadS", -0.90f, 0.40f, 0.62f, 0.5f) }, Array.Empty<Schuetze>()),
        ["de_sdkfz25110"] = new(-1.20f, -0.20f, 0.52f, 2, new Kanonier[] { new("layS", -0.72f, -0.40f, 0.74f, 0), new("loadS", -1.05f, 0.40f, 0.70f, 0.5f) }, Array.Empty<Schuetze>()),
        ["su_zis30"] = new(-1.36f, -0.55f, 0.62f, 0, new Kanonier[] { new("lay", -0.52f, -0.46f, 1.08f, 0), new("load", -0.80f, 0.46f, 1.08f, 0.6f) }, Array.Empty<Schuetze>()),
        ["us_m3gmc"] = new(-2.85f, -0.80f, 0.74f, 2, new Kanonier[] { new("layS", -0.55f, -0.44f, 0.90f, 0), new("loadS", -1.02f, 0.46f, 0.90f, 0.6f), new("passS", -1.65f, 0.30f, 0.90f, 0.3f) }, Array.Empty<Schuetze>()),
        ["de_marder3"] = new(-1.36f, -0.22f, 0.52f, 0, new Kanonier[] { new("layS", -0.66f, -0.40f, 1.00f, 0), new("loadS", -1.02f, 0.40f, 1.00f, 0.5f) }, Array.Empty<Schuetze>()),
        ["us_priest"] = new(-0.86f, 1.30f, 1.0f, 1, new Kanonier[] { new("layS", -0.86f, -0.46f, 1.02f, 0), new("loadS", -1.30f, 0.44f, 1.02f, 0.6f), new("passS", -1.66f, -0.52f, 1.02f, 0.3f) }, new Schuetze[] { new("mgsteh", 0.30f, true) }),
        ["uk_priest"] = new(-0.86f, 1.30f, 1.0f, 1, new Kanonier[] { new("layS", -0.86f, -0.46f, 1.02f, 0), new("loadS", -1.30f, 0.44f, 1.02f, 0.6f), new("passS", -1.66f, -0.52f, 1.02f, 0.3f) }, new Schuetze[] { new("mgsteh", 0.30f, true) }),
        ["it_semo47"] = new(-0.66f, 0.40f, 0.60f, 0, new Kanonier[] { new("lay", -0.68f, -0.30f, 0.84f, 0), new("load", -0.72f, 0.46f, 0.84f, 0.7f) }, Array.Empty<Schuetze>()),
        ["it_semo90"] = new(-2.50f, -1.0f, 0.86f, 0, new Kanonier[] { new("layS", -0.40f, -0.60f, 1.14f, 0), new("loadS", -0.80f, 0.58f, 1.14f, 0.5f) }, Array.Empty<Schuetze>()),
        ["us_sherman"] = new(-9, 9, 9, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("mgsteh", 0.30f, true) }),
        ["us_scout"] = new(-0.72f, -0.30f, 0.62f, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("mgsteh", 0.31f) }),
        ["us_m2ht"] = new(-2.40f, 0.02f, 0.62f, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("mgsteh", 0.22f) }),
        ["us_m3ht"] = new(-2.80f, 0.02f, 0.62f, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("mgsteh", 0.31f) }),
        ["de_sdkfz251b"] = new(-1.20f, 0.0f, 0.55f, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("aim", 0.40f) }),
        ["de_sdkfz250"] = new(-1.20f, 0.0f, 0.55f, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("aim", 0.40f) }),
        ["de_sdkfz221"] = new(-0.62f, 0.30f, 0.30f, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("kneelaim", 0.40f) }),
        ["de_sdkfz223"] = new(-0.62f, 0.30f, 0.30f, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("kneelaim", 0.40f) }),
        ["uk_dingo"] = new(-0.62f, 0.30f, 0.30f, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("kneelaim", 0.24f) }),
        ["uk_carrier"] = new(-1.44f, 0.95f, 0.60f, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("gunseat", 0.24f), new("kneelaim", 0.22f, true) }),
        ["de_sdkfz253"] = new(-9, 9, 9, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("aim", 0.24f, true) }),
        ["it_semo"] = new(-9, 9, 9, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("mgsteh", 0.29f, true) }),
        ["us_m1cc"] = new(-9, 9, 9, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("mgsteh", 0.30f, true) }),
        ["us_m2a4"] = new(-9, 9, 9, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("mgsteh", 0.30f, true) }),
        ["us_stuart"] = new(-9, 9, 9, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("mgsteh", 0.30f, true) }),
        ["uk_stuart"] = new(-9, 9, 9, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("mgsteh", 0.30f, true) }),
        ["su_stuart"] = new(-9, 9, 9, -1, Array.Empty<Kanonier>(), new Schuetze[] { new("mgsteh", 0.30f, true) }),
    };
    /// <summary>Griff der Haltung gegen die Füsse (vorn, hoch, rechts)</summary>
    static Vector3 GriffVon(string clip) => clip switch { "aim" => new(0.35f, 1.452f, 0.085f), "kneelaim" => new(0.33f, 1.036f, 0.085f), "gunseat" => new(0.40f, 0.34f, 0.0f), _ => new(0.42f, 1.235f, 0) };

    static string Misch(string kit, int i) => i % 3 == 1 && Outfit.Two(kit.TrimEnd('!')) ? kit + "#1" : kit;
    /// <summary>Bedienung in Ruhe für das Bild in der Kaufleiste: Haltung, Platz am Fahrzeug, Blick</summary>
    public static List<(string clip, string kit, Vector3 p, float yaw)> Ruhebild(UnitDef d, VehiclePlan pl)
    {
        var r = new List<(string, string, Vector3, float)>(); string kit = CrewOf(d, d.From) ?? CrewKit(d.Country, d.Nation == Nation.DE, d.From); var tp = pl.HasTurret ? pl.TurretPos : pl.GunPos;
        if (decks.TryGetValue(d.Model, out var dk)) { for (int i = 0; i < dk.P.Length; i++) { var p = dk.P[i]; bool sitzt = p.Rolle == "sitzt"; var K = p.Rohr ? tp + new Vector3(p.X, sitzt ? p.Z : dk.Z - tp.Y, p.Y) : new Vector3(p.X, p.Z, p.Y); if (!sitzt) K = new Vector3(Mathf.Clamp(K.X, dk.X0, dk.X1), dk.Z, Mathf.Clamp(K.Z, -dk.B, dk.B)); r.Add((sitzt ? "gunseat" : p.Rolle == "richt" ? "lay" : p.Rolle is "lade" or "reicht" ? "crew" : "standF", Misch(kit, i), K, p.Rohr ? -p.Zu : 0)); } return r; }
        if (!bedient.TryGetValue(d.Model, out var bd) || !pl.OpenTop && bd.K.Length == 0) return r;
        for (int i = 0; i < bd.K.Length; i++) { var p = bd.K[i]; r.Add((p.Rolle is "lay" or "layS" ? p.Rolle : p.Rolle.EndsWith("S") ? "standF" : "crew", Misch(kit, i), new Vector3(Mathf.Clamp(tp.X + p.X, bd.X0, bd.X1), p.Fuss, Mathf.Clamp(tp.Z + p.Y, -bd.B, bd.B)), p.Zu)); }
        foreach (var s in bd.S)
        {
            Vector3 g; if (s.Dach) { var q = pl.Mgs.FirstOrDefault(x => x.Dach); if (q == null) continue; g = q.Pos + (q.Parent == 2 ? pl.TurretPos : Vector3.Zero); } else g = pl.HasTurret ? pl.TurretPos + pl.GunPos : pl.GunPos;
            var h = GriffVon(s.Clip); r.Add((s.Clip, kit, new Vector3(Mathf.Clamp(g.X - s.Griff - h.X, bd.X0, bd.X1), g.Y - h.Y, Mathf.Clamp(g.Z - h.Z, -bd.B, bd.B)), 0));
        }
        return r;
    }

    /// <summary>zeichnet die Bedienung; wahr, wenn damit auch der Mann in der Luke erledigt ist</summary>
    bool Bediener(Unit u, Veh v, float tief)
    {
        if (!bedient.TryGetValue(u.Def.Model, out var bd)) return false; var m = v.M; if (m.Position.DistanceSquaredTo(cam) > 220 * 220) return true;
        var pl = m.Plan; var body = m.Body.GlobalTransform; var zur = body.AffineInverse(); string kit = CrewOf(u); float T = (float)w.Time; bool offen = pl.OpenTop; int nr = 0;
        // im offenen Wagen duckt sich der Schütze unter Beschuss, solange er selber nicht feuert
        float duck = !offen ? 0 : T - u.LastFired < 6 || T - u.LastShotAt > 6 ? 0 : 0.30f; v.Stand = Mathf.MoveToward(v.Stand, duck, 0.03f);
        float gier = pl.HasTurret ? m.Turret.Rotation.Y : m.Gun.Rotation.Y; var tp = pl.HasTurret ? pl.TurretPos : pl.GunPos;
        for (int i = 0; i < bd.K.Length; i++)
        {
            if (u.CmdrLost && i == bd.K.Length - 1 && bd.K.Length > 1) continue; var p = bd.K[i]; var q = new Vector3(p.X, 0, p.Y).Rotated(Vector3.Up, gier); var K = new Vector3(Mathf.Clamp(tp.X + q.X, bd.X0, bd.X1), p.Fuss, Mathf.Clamp(tp.Z + q.Z, -bd.B, bd.B)); float cd = (float)u.Weapons[0].Cooldown, ph = T / 4 + i * 0.37f + u.Id * 0.21f; string clip = p.Rolle; bool steht = clip.EndsWith("S");
            if (clip.StartsWith("load") || clip.StartsWith("pass")) { bool reicht = clip.StartsWith("pass"); if (T - u.LastFired < 14 && cd > 0 && cd < (reicht ? 4.4f : 3.3f)) ph = Mathf.Clamp(1 - (cd - (reicht ? 1.1f : 0)) / 3.2f, 0.02f, 0.98f); else clip = steht ? "standF" : "crew"; }
            Pose(clip, Misch(kit, i), clip.StartsWith("load") && Mathf.PosMod(ph, 1) is > 0.02f and < 0.50f || clip.StartsWith("pass") && ph < 0.8f ? "+A" : "", body * new Transform3D(new Basis(Vector3.Up, gier + p.Zu), K), ph, 0.3f + 0.11f * i);
        }
        foreach (var s in bd.S)
        {
            Node3D? n = null; if (s.Dach) { for (int j = 0; j < pl.Mgs.Count; j++) if (pl.Mgs[j].Dach) n = m.Mgs[j]; } else n = m.Gun; if (n == null) continue; if (u.CmdrLost && nr == bd.S.Length - 1 && offen) continue; if (s.Dach && !offen && v.Cmdr < 0.03f) return true;
            var t = zur * n.GlobalTransform; var x = t.Basis.X; float yaw = MathF.Atan2(-x.Z, x.X); var g = t * new Vector3(-s.Griff, 0, 0); var h = GriffVon(s.Clip); var f = g - new Vector3(h.X, 0, h.Z).Rotated(Vector3.Up, yaw); f.Y = g.Y - h.Y;
            if (s.Dach && !offen)
            {
                // aus der Luke: der Mann lehnt sich nach, bleibt aber in der Öffnung
                var l = zur * ((pl.HasTurret ? m.Turret : m.Body).GlobalTransform * (pl.Lid != "" ? pl.LidPos : pl.Hatch)); var d = new Vector2(f.X - l.X, f.Z - l.Z); float r = Math.Max(0.03f, Math.Min(pl.LidHalf.X, pl.LidHalf.Y) - 0.10f); if (d.Length() > r) d = d.Normalized() * r; f.X = l.X + d.X; f.Z = l.Z + d.Y; f.Y = Math.Min(f.Y, l.Y - 0.86f) - tief;
            }
            else { f.X = Mathf.Clamp(f.X, bd.X0, bd.X1); f.Z = Mathf.Clamp(f.Z, -bd.B, bd.B); f.Y -= v.Stand; }
            var zu = new Vector2(g.X - f.X, g.Z - f.Z); if (zu.Length() > 0.12f) yaw = MathF.Atan2(-zu.Y, zu.X) + MathF.Atan2(h.Z, h.X); Pose(s.Clip, kit, "", body * new Transform3D(new Basis(Vector3.Up, yaw), f), T / 5 + u.Id * 0.37f, 0.5f + 0.1f * nr++);
        }
        return true;
    }
}
