using Godot;
using System;
using System.Collections.Generic;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>Bedienung auf den Lastwagen mit Geschütz: im Stand jeder an seinem Platz am Rohr, auf dem Marsch sitzen alle ab vom Geschütz</summary>
public partial class UnitsView
{
    /// <summary>Platz im Gefecht (am Rohr oder fest auf der Ladefläche) und Platz auf dem Marsch; Lage in m: vorn, rechts, oben</summary>
    record Platz(string Rolle, bool Rohr, float X, float Y, float Z, float Zu, bool MRohr, float MX, float MY, float MZ, float MBlick, string MClip = "seat");
    record Deck(float Z, float X0, float X1, float B, float Fuss, Platz[] P);
    static readonly Dictionary<string, Deck> decks = new()
    {
        ["it_ac90"] = new(1.12f, -3.25f, -0.18f, 0.94f, 0.80f, new Platz[] {
            new("sitzt", true, -0.62f, 0.50f, 0.60f, 0, true, -0.62f, 0.50f, 0.60f, 0, "gunseat"), new("sitzt", true, -0.62f, -0.50f, 0.60f, 0, false, 1.0f, -0.46f, 1.37f, 0),
            new("ladeS", true, -1.46f, 0.60f, 0, -1.2f, false, 0.24f, 0.25f, 1.55f, Mathf.Pi), new("reichtS", true, -1.80f, -0.32f, 0, 0.7f, false, 0.24f, -0.25f, 1.55f, Mathf.Pi), new("steht", false, -3.05f, 0.16f, 1.12f, 0, false, -3.18f, -0.76f, 1.51f, 0) }),
        ["it_ac20"] = new(1.04f, -2.52f, -0.62f, 0.80f, 0.45f, new Platz[] {
            new("sitzt", true, -0.60f, 0, 0.555f, 0, true, -0.60f, 0, 0.555f, 0, "gunseat"), new("lade", true, -0.22f, -0.84f, 0, 1.45f, false, 0.48f, -0.38f, 1.23f, 0), new("steht", false, -2.40f, 0.08f, 1.04f, 0, false, -2.42f, -0.66f, 1.38f, 0) }),
        ["it_ac65"] = new(1.04f, -2.46f, -0.62f, 0.80f, 0.72f, new Platz[] {
            new("richt", true, -0.76f, 0.54f, 0, 0, false, 0.48f, -0.38f, 1.23f, 0), new("lade", true, -0.98f, -0.56f, 0, 0.75f, false, -0.26f, 0.23f, 1.43f, Mathf.Pi), new("reicht", true, -1.22f, 0.44f, 0, -0.9f, false, -0.26f, 0.72f, 1.43f, Mathf.Pi) }),
    };
    void DeckCrew(Unit u, Veh v, float sim)
    {
        if (!decks.TryGetValue(u.Def.Model, out var dk) || v.M.Position.DistanceSquaredTo(cam) > 260 * 260) return; var m = v.M; bool marsch = u.Moving || u.V > 0.3; if (!v.LidInit2) { v.LidInit2 = true; v.Stand = marsch ? 0 : 1; } v.Stand = Mathf.MoveToward(v.Stand, marsch ? 0 : 1, sim / 2.4f); float e = v.Stand;
        var body = m.Body.GlobalTransform; var tp = m.Plan.TurretPos; float gier = m.Turret.Rotation.Y; var ws = u.Weapons[0]; float cd = (float)ws.Cooldown, T = (float)w.Time; bool auto = ws.W.Name.StartsWith("20") || ws.W.Name.Contains("Breda") || ws.W.Rof > 20, feuer = T - u.LastFired < 14; int n = u.DeckOk;
        for (int i = 0; i < dk.P.Length; i++)
        {
            var p = dk.P[i]; string kit = i % 3 == 1 ? "it#1" : "it"; float ph = T / 4 + i * 0.37f + u.Id * 0.21f, tint = 0.3f + 0.09f * i;
            // Kampfplatz in Wagenkoordinaten: wandert mit dem Rohr, bleibt aber auf der Ladefläche und neben dem Sockel
            Vector3 K; float blick; if (p.Rohr) { var q = new Vector3(p.X, p.Rolle == "sitzt" ? p.Z : dk.Z - tp.Y, p.Y).Rotated(Vector3.Up, gier); K = tp + q; blick = gier - p.Zu; } else { K = new Vector3(p.X, p.Z, p.Y); blick = gier; }
            if (p.Rolle != "sitzt") { float kx = Mathf.Clamp(K.X, dk.X0, dk.X1), kz = Mathf.Clamp(K.Z, -dk.B, dk.B); var ab = new Vector2(kx - tp.X, kz - tp.Z); if (ab.Length() < dk.Fuss && ab.Length() > 0.01f) { ab = ab.Normalized() * dk.Fuss; kx = tp.X + ab.X; kz = Mathf.Clamp(tp.Z + ab.Y, -dk.B, dk.B); } if (p.Rohr && (Math.Abs(kx - K.X) > 0.05f || Math.Abs(kz - K.Z) > 0.05f)) { var zu = tp + new Vector3(p.X * 0.55f, 0, 0).Rotated(Vector3.Up, gier); blick = MathF.Atan2(-(zu.Z - kz), zu.X - kx); } K = new Vector3(kx, dk.Z, kz); }
            if (i >= n) { Pose("dead" + i % 3, kit, "", body * new Transform3D(new Basis(Vector3.Up, 0.12f + i * Mathf.Pi), new Vector3(Mathf.Clamp(K.X, dk.X0 + 0.6f, dk.X1), dk.Z + 0.02f, K.Z < 0 ? -dk.B * 0.72f : dk.B * 0.72f)), 0.2f + i * 0.31f, tint); continue; }
            if (e >= 0.999f)
            {
                string clip = p.Rolle switch { "sitzt" => "gunseat", "richt" => "lay", "steht" => "standF", "lade" => "crew", "reicht" => "crew", _ => "standF" }; if (p.Rolle is "lade" or "ladeS" or "reicht" or "reichtS") { bool reicht = p.Rolle.StartsWith("reicht"); string cl = reicht ? p.Rolle == "reicht" ? "pass" : "passS" : p.Rolle == "lade" ? "load" : "loadS"; if (auto ? feuer : cd > 0 && cd < (reicht ? 4.4f : 3.3f) || feuer && cd <= 0) { clip = cl; ph = auto ? T / 3.2f : cd <= 0 ? 0.08f : Mathf.Clamp(1 - (cd - (reicht ? 1.1f : 0)) / 3.2f, 0.02f, 0.98f); } }
                Pose(clip, kit, "", body * new Transform3D(new Basis(Vector3.Up, blick), K), ph, tint); continue;
            }
            Vector3 R; float rb = p.MBlick; if (p.MRohr) { R = tp + new Vector3(p.MX, p.MZ, p.MY).Rotated(Vector3.Up, gier); rb += gier; } else R = new Vector3(p.MX, p.MZ, p.MY);
            if (e <= 0.001f || p.MRohr) { Pose(p.MClip, kit, "", body * new Transform3D(new Basis(Vector3.Up, rb), R), ph, tint); continue; }
            // dazwischen: aufstehen und über die Ladefläche gehen
            float s = Mathf.SmoothStep(0.12f, 0.9f, e); var a0 = new Vector3(Mathf.Clamp(R.X, dk.X0, dk.X1 + 0.1f), dk.Z, Mathf.Clamp(R.Z, -dk.B, dk.B)); var a1 = new Vector3(K.X, dk.Z, K.Z); var at = a0.Lerp(a1, s); if (e < 0.12f) at = R.Lerp(a0, 0.5f) with { Y = dk.Z }; if (Math.Min(new Vector2(at.X - tp.X, at.Z - tp.Z).Length(), 9) is var l && l < dk.Fuss) { var ab = new Vector2(at.X - tp.X, at.Z - tp.Z + (at.Z >= tp.Z ? 0.02f : -0.02f)).Normalized() * dk.Fuss; at.X = tp.X + ab.X; at.Z = tp.Z + ab.Y; }
            var d = (a1 - a0) * (marsch ? -1 : 1); Pose(d.Length() < 0.4f ? "standF" : "walkF", kit, "", body * new Transform3D(new Basis(Vector3.Up, MathF.Atan2(-d.Z, d.X)), at), s * d.Length() / 1.3f + i * 0.3f, tint);
        }
    }
}
