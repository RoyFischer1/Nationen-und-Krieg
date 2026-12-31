using Godot;
using System;
using NationenUndKrieg.Sim;

namespace NationenUndKrieg;

/// <summary>
/// Körpergefühl: erst wandern Kopf und Oberkörper, dann treten die Füsse nach; im Laufen bleibt der Blick beim Feind,
/// Männer legen sich in Kurven und lehnen beim Anlaufen nach vorn und beim Bremsen nach hinten.
/// </summary>
public partial class UnitsView
{
    partial class Fig { /** Stolpern im Lauf; Rückstoss */ public float Stolper, Stoss; public float Dreh, Kopf, KopfZiel, Vor, Seit, VAlt, FAlt; public double KopfNeu; public bool Tritt, Quer; }
    static float Wickel(float a) => Mathf.Wrap(a, -Mathf.Pi, Mathf.Pi);
    static bool Gangart(string c) => c.StartsWith("walk") || c.StartsWith("jog") || c.StartsWith("run") || c.StartsWith("sneak") || c == "aimwalk";
    /// <summary>Haltungen, deren Kopf schon in der Bewegung geführt ist</summary>
    static bool KopfFest(string c) => c is "spaeh" or "trink" or "helm" or "glas" or "glasK" or "zeig" or "zeigK" or "wink" or "winkK" or "walkL" or "dig" or "crew" or "load" or "loadS" or "pass" or "passS" or "lay" or "layS" or "belt" or "wounded" or "wunde2" or "verbind" or "crawl" or "dead1" || c.StartsWith("duck") || c.StartsWith("throw") || c.StartsWith("laden") || c.StartsWith("rad") || c is "holm" or "seil" or "gunseat";

    /// <summary>Fussrichtung, Oberkörper und Kopf nachführen. face = wohin er sich wendet, weg = Laufrichtung</summary>
    void Wenden(Unit u, Soldier s, Fig f, ref string clip, string wpn, float face, float mv, float sim, double T, bool frei)
    {
        if (sim <= 0) return; bool geht = Gangart(clip) && mv > 0.15f, zielt = T - s.AimSeen < 2.5; float dz = 0, kz = 0, bedroh = Wickel((float)u.Threat - f.Face); bool wach = u.Alert && s.State == SS.Ok && !World.GunLaid(u);
        if (geht)
        {
            float weg = clip == "aimwalk" ? (float)Math.Atan2(s.Y - s.PY, s.X - s.PX) : face, rel = Wickel((float)s.AimA - weg);
            // im Anschlag vorgehen: Beine in Laufrichtung, Waffe zum Ziel; geht es zu weit herum, dreht er sich ganz
            if (clip == "aimwalk" && (f.Quer ? Math.Abs(rel) < 1.15f : Math.Abs(rel) < 0.9f)) { f.Quer = true; f.Face += Wickel(weg - f.Face) * Math.Min(1, sim * 7); dz = Wickel((float)s.AimA - f.Face); }
            else { f.Quer = false; f.Face += Wickel(face - f.Face) * Math.Min(1, sim * (zielt ? 12 : 7)); if (wach && Math.Abs(bedroh) < 1.9f) dz = Mathf.Clamp(bedroh, -1, 1) * (clip.StartsWith("sneak") ? 0.45f : clip.StartsWith("run") ? 0.12f : 0.28f); }
            f.Tritt = false;
        }
        else if (frei)
        {
            float d = Wickel(face - f.Face), grenze = zielt ? clip.StartsWith("kneel") ? 0.42f : 0.55f : 0.40f; bool steht = clip is "stand" or "standb" or "standc" or "ease" or "aim" or "beifuss" or "aimB";
            if (Math.Abs(d) > grenze) f.Tritt = true; else if (Math.Abs(d) < 0.05f) f.Tritt = false;
            if (f.Tritt) { float v = Math.Min(Math.Abs(d), Math.Min(sim * (zielt ? 5.5f : 3.4f), Math.Abs(d) * sim * 9 + 0.004f)); f.Face += Math.Sign(d) * v; if (steht && Math.Abs(d) > 0.12f && !wpn.StartsWith("+") && Man.Clips.ContainsKey("tritt")) clip = clip.StartsWith("aim") ? "trittA" : "tritt"; f.Phase += clip.StartsWith("tritt") ? v / 1.1f + sim * 0.35f : 0; d = Wickel(face - f.Face); }
            dz = zielt ? Mathf.Clamp(d, -1.1f, 1.1f) : clip.StartsWith("prone") ? 0 : Mathf.Clamp(d, -0.6f, 0.6f) * 0.7f;
        }
        else { f.Face += Wickel(face - f.Face) * Math.Min(1, sim * (zielt ? 14 : 6)); f.Tritt = false; }
        // Blick: kurze Sprünge mit Pausen statt gleichmässigem Pendeln
        if (!KopfFest(clip) && !clip.Contains("aim") && !clip.StartsWith("trittA") && s.State == SS.Ok)
        {
            if (T > f.KopfNeu || f.KopfNeu > T + 9)
            {
                float a = Random.Shared.NextSingle(), b = Random.Shared.NextSingle(); f.KopfNeu = T + (geht ? 0.9 : 1.4) + 3.6 * b * b + (wach ? 0 : 0.8); float weit = geht ? 0.75f : clip.StartsWith("prone") ? 0.7f : 0.95f; f.KopfZiel = a < 0.34f ? 0 : (a < 0.67f ? -1 : 1) * (0.25f + 0.75f * b) * weit;
                if (wach && Math.Abs(bedroh) < 1.7f && a < 0.72f) f.KopfZiel = Mathf.Clamp(bedroh - dz, -1, 1) + (b - 0.5f) * 0.3f;
            }
            kz = clip.StartsWith("run") && !wach ? f.KopfZiel * 0.45f : f.KopfZiel;
        }
        if (clip is "wounded" or "wunde2" or "dead1") dz = 0; f.Dreh += Mathf.Clamp(dz - f.Dreh, -4.5f * sim, 4.5f * sim) * (zielt ? 1 : 0.6f); f.Kopf += Mathf.Clamp((kz - f.Kopf) * Math.Min(1, sim * 9), -6 * sim, 6 * sim);
        // Rückstoss: Schulter und Kopf gehen mit dem Schuss kurz nach hinten
        float seitS = (float)(T - s.LastFired); f.Stoss = clip.Contains("aim") && seitS is >= 0 and < 0.30f ? (clip.StartsWith("prone") ? 0.012f : clip.StartsWith("kneel") ? 0.040f : 0.050f) * MathF.Exp(-seitS * 11) : 0;
        // Neigung aus Beschleunigung und Kurve
        float vv = f.VAlt + (mv - f.VAlt) * Math.Min(1, sim * 10), acc = (vv - f.VAlt) / sim, gier = Wickel(f.Face - f.FAlt) / sim; f.VAlt = vv; f.FAlt = f.Face; float vor = geht || mv > 0.1f ? Mathf.Clamp(acc * 0.040f, -0.11f, 0.11f) : Mathf.Clamp(acc * 0.025f, -0.07f, 0), seit = geht ? Mathf.Clamp(gier * mv * 0.016f, -0.10f, 0.10f) : 0; if (clip.StartsWith("prone") || clip == "crawl") vor = seit = 0; if (geht && mv > 3 && f.Stolper <= 0 && Random.Shared.NextSingle() < sim * 0.03f) f.Stolper = 1; if (f.Stolper > 0) { f.Stolper -= sim * 2.2f; vor += 0.30f * MathF.Sin(Mathf.Clamp(f.Stolper, 0, 1) * Mathf.Pi); } f.Vor += (vor - f.Vor) * Math.Min(1, sim * 7); f.Seit += (seit - f.Seit) * Math.Min(1, sim * 6);
    }
    static Transform3D Neigung(Fig f) => Math.Abs(f.Vor) + Math.Abs(f.Seit) + f.Stoss < 0.004f ? Transform3D.Identity : new Transform3D(new Basis(Vector3.Back, f.Stoss - f.Vor) * new Basis(Vector3.Right, f.Seit), Vector3.Zero);
    static readonly bool Fein = RenderingServer.GetCurrentRenderingMethod() != "gl_compatibility";
    static float Bild(int nr, float winkel) => Fein && Math.Abs(winkel) > 0.008f ? nr + 0.5f + Mathf.Clamp(winkel, -1.25f, 1.25f) / 3 : nr;
}
