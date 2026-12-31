using Godot;
using System;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>Macht aus der Haltung der Simulation die Bewegung des einzelnen Mannes: jeder hat eigene Angewohnheiten beim Warten, Marschieren und Rennen</summary>
public partial class UnitsView
{
    static float Zufall(float a, float b) { float s = MathF.Sin(a * 127.1f + b * 311.7f) * 43758.547f; return s - MathF.Floor(s); }
    static readonly string[] Ruhe = { "stand", "standb", "beifuss", "standc", "spaeh", "ease", "trink", "helm", "beifuss", "hocke", "knieruht", "standb", "hocke", "standc" };
    /// <summary>clip und Waffe anpassen; i = Platz in der Gruppe, 0 ist der Gruppenführer</summary>
    void Eigen(Unit u, Soldier s, int i, Fig f, double T, float mv, bool crewGun, bool fenster, string ck, ref string clip, ref string wpn)
    {
        if (s.State is SS.Wounded or SS.Stable) { if (f.Tint > 0.5f) clip = "wunde2"; return; } if (s.State != SS.Ok || crewGun || s.Spade || s.Dig >= 0 || s.Climbing || u.Def.Category == "log") return;
        if (s.Rescue != 0 && clip == "crew") { clip = "verbind"; return; }
        bool fuehrer = i == Men.Chef(u) && u.Def.Strength >= 6, frei = wpn.StartsWith("+"), gewehr = !frei && wpn.Length > 0 && wpn is not ("MG34" or "MG42" or "Bazooka" or "rkm" or "Bren" or "FM24" or "Breda30" or "DP27" or "BAR") && !wpn.Contains('+');
        // unten bleiben, solange es pfeift
        if (s.DuckUntil > T && clip is "stand" or "ease" or "aim" or "kneel" or "kneelaim" or "prone" or "proneaim" or "wand") { clip = clip.StartsWith("prone") ? "duckL" : clip.StartsWith("kneel") ? "duckK" : "duckS"; return; }
        // Magazin leer
        if (s.Reload > T && !frei && !World.GunLaid(u) && clip is "aim" or "stand" or "ease" or "kneel" or "kneelaim" or "prone" or "proneaim") { clip = clip.StartsWith("prone") ? "ladenL" : clip.StartsWith("kneel") ? "ladenK" : "ladenS"; if (f.Clip != clip) f.Phase = 0; return; }
        // der Gruppenführer gibt Zeichen
        if (fuehrer && !s.Moving && !s.Prone && !fenster && T - s.AimSeen > 1.2) { bool kn = clip.StartsWith("kneel"); if (u.Moving && T - u.MoveStart < 1.9) { clip = kn ? "winkK" : "wink"; return; } if (u.Alert && u.State == US.Ok && (T + u.Id * 1.7) % 13 < 2.2 && u.Weapons.Length > 0 && u.Weapons[0].Target >= 0 && clip is "stand" or "ease" or "kneel") { clip = kn ? "zeigK" : "zeig"; return; } if (!frei && (T + u.Id * 2.3) % 23 is > 14 and < 20 && clip is "stand" or "ease" or "kneel") { clip = kn ? "glasK" : "glas"; wpn = "+S+O"; return; } }
        if (mv > 0.15f && s.Moving)
        {
            if (u.Alert && T - u.LastShotAt < 14 && !frei && clip is "run" or "jog" && (clip == "run" || f.Tint < 0.7f)) { clip = "runG"; return; } if (u.Alert && T - u.LastShotAt < 25) { if (clip is "run" or "jog" && gewehr && f.Tint > 0.55f) clip += "R"; return; }
            if (clip == "walk" && !frei) { float r = Zufall(f.Tint, u.Id * 0.013f + 1); bool schwer = !gewehr && wpn is "MG34" or "MG42" or "Bazooka" or "rkm" or "Bren" or "FM24" or "Breda30" or "DP27" or "BAR"; clip = schwer ? r < 0.7f ? "walkU" : "walk" : r < 0.26f ? "walk" : r < 0.46f ? "walkL" : r < 0.68f ? "walkR" : r < 0.84f && gewehr ? "walkU" : gewehr ? "walkF" : "walk"; if (clip == "walkF") wpn = "+S"; }
            else if (clip is "run" or "jog" && gewehr && f.Tint > 0.45f) clip += "R"; return;
        }
        // nach einem langen Lauf erst einmal Luft holen
        if (!u.Alert && !s.Moving && gewehr && !fenster && s.In < 0 && clip is "stand" or "ease" or "kneel" && s.Stam < 0.55 + 0.3 * f.Tint) { clip = "schnauf"; return; }
        // Rast und Sicherung: alle paar Sekunden etwas anderes, nie alle gleichzeitig
        if (u.Alert || s.Moving || frei || fenster || clip is not ("stand" or "ease" or "kneel") || ck is "wall" or "hauswand" || s.In >= 0) return; float takt = 8 + 7 * f.Tint, nr = MathF.Floor((float)T / takt + f.Tint * 11), z = Zufall(f.Tint, nr); if (clip == "kneel") { clip = z < 0.45f ? "knieruht" : z < 0.62f && ck != "trench" ? "hocke" : "kneel"; return; }
        clip = ck == "trench" ? z < 0.3f ? "ease" : z < 0.5f ? "helm" : "stand" : gewehr ? Ruhe[(int)(z * Ruhe.Length)] : z < 0.3f ? "ease" : "stand"; if (clip == "trink") wpn += "+C"; if (clip == "trink" && f.Clip != clip) f.Phase = 0;
    }
}
