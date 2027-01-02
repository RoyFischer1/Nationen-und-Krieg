using System;
using System.Collections.Generic;
using System.Linq;

namespace NationenUndKrieg.Sim;

public static class Rules
{
    public static readonly double[] StartSupply = { 700, 900 }, StartMen = { 120, 170 }, MenPerMin = { 4, 6 };
    /** 3D-Fassung: Versorgung je Minute, fest und je gehaltenem Ort */ public const double Grundstock = 50, JeOrt = 25;
    public const double HqIncome = 25, TownIncome = 8, LorryEvery = 50, LorryLoad = 35, ArmyCap = 140, CaptureTime = 8, BuildTime = 60, SiteRadius = 30, BaseLoss = 12, BleedStart = 600, BleedPerBase = 2, HqLoss = 6, ManLoss = 0.06, VehicleLoss = 0.6, MaxTime = 45 * 60, SpotInterval = 0.5, Pinned = 60, Routed = 100, Rallied = 40, Lethality = 1.5;
}

public enum US { Ok, Pinned, Routed }
public enum OT { None, Move, Attack, Fire }

public class WeaponState { /** Raketen, die von der laufenden Salve noch fehlen */ public int Salve; public Weapon W = null!; public double Cooldown, Ammo; public int Target = -1, LastT = -1, Streak, Burst, BurstT; public double BurstAt, BurstM; /** Richtung des Laufs bei eigenem Schwenkbereich; abgegebene Schüsse */ public double Aim; public int Fired; }
public class AiState { public string Task = ""; public double Until; public Pt? Dest; public bool Dug; }
/// <summary>Eingereihter Marschbefehl (Umschalt + Rechtsklick)</summary>
public struct Waypoint { public double X, Y; public double PX, PY, PH, PAim; public double? Face; public int Files; }

public class Unit
{ /** zuletzt ein Ziel vor dem Turm */ public double AimSince = -99; /** Gruppenführer zuletzt ausgefallen */ public double ChefAt = -99; /** Bedienung auf der Pritsche: ausgefallene Männer */ public int DeckLost; public double DeckAt = -99; public int DeckOk => Def.Deck - DeckLost;
    /** Kommandeur auf seiner Seite: 0 oder (2 gegen 2) 1 */ public int Kdr; public readonly int Id; public readonly UnitDef Def; public readonly Nation Side; public double X, Y, Heading, Strength, Supp; /** Stand am Ende des letzten Schritts */ public double SuppAlt; public US State; public List<Pt> Path = new(); public OT Order; public int OrderTarget; public double OrderX, OrderY; public WeaponState[] Weapons;
    /** zuletzt ein Gegner auf wenige Meter */ /** wer zuletzt einen der Männer ausgeschaltet hat */ public Unit? LetzterTaeter; /** Flak: Flugzeug im Visier, bis wann, nächster Schuss; Schusszähler der Bordwaffen */ public Flieger? LuftZiel; public double LuftBis = -99, LuftAb; public int Kills0; public double Nah = -99, /** bis dahin gilt: Ziel nahe, im Vorgehen schiessen */ ZielNah = -99; public readonly double[] NahSeen = { -99, -99 }; public double SetupLeft, LastFired = -99, ShoutAt = -99, MoveStart, GrenAt = -99, CrushAt, LastShotAt = -99, RepathAt; public bool Moving, WasMoving, Alert, HoldFire, Dead; public int Smoke, Kills; public readonly bool[] Visible = new bool[2]; public readonly Pt?[] LastSeen = new Pt?[2]; public AiState Ai = new();
    public List<Soldier> Men = new(); public int[] Carriers = Array.Empty<int>(); public List<Pt> Trail = new(); public double Threat, CoverAt, RescueAt, CoverRatio, RefillAt; public DigJob? Dig; public string? Lorry;
    /** wann die Seite die Einheit zuletzt gesehen hat */ public readonly double[] SeenAt = { -99, -99 }; public readonly double[] Tritt = new double[2]; /** steht am Fahrzeug und steigt ein */ public bool Einsteigt, RueckAus; /** Wenden in Zügen bei Radfahrzeugen: bis wann zurückgesetzt wird, seit wann es nicht weitergeht */ public double ZugBis = -1, ZugSteht, DrehT; /** Kettenfahrzeug: in diesem Zug vorwärts statt zurück */ public bool ZugVor; public int ZugN; public double RueckWeg, V, Aim, AimEl, Pitch, PitchV, Roll, RollV, Odo, HaltUntil, NextHalt, LimberLeft, ImmobUntil, BtnAt, BlockedT, HouseT, ProgD = double.PositiveInfinity, LookAt, LookOdo, DetourTry, YieldAt, StuckX, StuckY, GhostUntil, MenAt, Acc; public Pt? AimPt, ProgP; public bool Limbered, Unbuttoned = true, CmdrLost, InfClose, LookRev, MenAhead, Reversing, Reverse, Limbering, Shifting; public int GhostId = -1;
    public (double free, Body? who) LookFa = (99, null); public (double free, int k) LookHa = (99, -1);
    // ---- Bedienung wie in Total War (nur 3D-Fassung): Blickrichtung und Breite der Formation, Laufschritt, Wegpunkte
    public double PX, PY, PH, PAim, FightUntil, Slip, JamX, JamY, JamAt; public int JamN; public double? Face; public int Files; public bool Run, Real, Pushing; /** ausser Gefecht gesetzte Männer, zerstörte Fahrzeuge; wer zuletzt getroffen hat */ public int KillMen, KillVeh; public Unit? HitBy; /** Mann, auf den ein Geschütz gerade richtet */ public int AimMan; public bool AimNext; public double PostAt; public double HatchAt = -99, HuntAt; public int Gear; /** Warten an der Brücke */ public bool Aside; public Pt? AsideP; public double BridgeT, BridgeSkip = -1; public double GearT, Spread = 0.6; public bool Arriving; public Tow? Tow; /** Geschütz: bleibt am Haken, bis es abgehängt wird oder einen eigenen Befehl bekommt; Zugwagen: sein Geschütz */ public bool BleibtAn; public Unit? Zu; public double LimberAt, StillT, HoldX, HoldY, RemountAt, Burn; public bool Mounted = true, Remount; public List<Mount> Mounts = new(); public List<Waypoint> Queue = new(); public int Group; /** verladene Einheiten und Befehl zum Aufsitzen */ public readonly List<Unit> Load = new(); public int MountId; public double MountT, MountAt = -9; public bool Unloading; /** Vorrücken hinter einem Panzer */ public int FollowId, FollowN; public double FollowAt = -9, FollowFar, FollowStill, Jam; public readonly Ram Ram = new();
    public double RunK => Run && State != US.Routed && (Def.Mobility is "foot" or "horse") ? 1.6 : Real && Def.Mobility == "foot" && State == US.Ok && Def.Look.Kind == "inf" ? Alert ? 1.35 : 1.15 : 1;

    public Unit(int id, UnitDef def, Nation side, double x, double y)
    {
        Id = id; Def = def; Side = side; X = x; Y = y; Heading = side == Nation.DE ? 0 : Math.PI; Aim = Threat = Heading; Strength = def.Strength;
        Weapons = def.Weapons.Select(w => new WeaponState { W = w, Ammo = w.Ammo ?? double.PositiveInfinity }).ToArray();
    }
    public bool Armored => Def.Armored; public double Ratio => Strength / Def.Strength; public double MaxRange => Def.Weapons.Length == 0 ? 0 : Def.Weapons.Max(w => w.Range); public bool Indirect => Def.Weapons.Any(w => w.Indirect);
}

public class Smoke { public double X, Y, R, T0, Dur, Dens; public string Kind = ""; }
public class Shout { public double X, Y, T; public Nation Side; public string Kind = ""; }
public class Grenade { public int Aufschlag; /** Werfer: fällt er vor dem Loslassen, bleibt sie bei ihm liegen */ public Soldier? Mann; public double X0, Y0, X1, Y1, T0, Dur; public Nation Side; public bool Warned, Stick, Big; public Unit? By; public int Tank; }
public class Fx { public string Kind = ""; /** Art der Ladung, nur für das Bild: gren, ladung, moerser, haubitze, schwer, granate, klein */ public string Art = ""; public double X0, Y0, X1, Y1, T0, Dur, R, Heading, Z0, Z1; /** Waffe des Schützen und Nummer des Schusses */ public int Slot, Nr; public string Mat = ""; public bool Hit; public Nation Side; public string? DefId; public int UnitId; }
/// <summary>Zwischenstand für das Statistikfenster: Zeit, Moral und eingesetzter Wert beider Seiten</summary>
public class StatPoint { public double T; /** je Seite; im Spiel 2 gegen 2 je Kommandeur unter Seite + 2 × Kommandeur */ public readonly double[] Morale = new double[2], Field = new double[4], Earned = new double[4], Lost = new double[4]; }
/// <summary>Bilanz eines Kommandeurs: eigene Verluste, was seine Truppen ausgeschaltet haben, Versorgung</summary>
public class Bilanz { /** Flugzeuge verloren und abgeschossen */ public int LostLuft, KillLuft; public int LostMen, LostVeh, LostGuns, KillMen, KillVeh, KillGuns, Bought; public double Lost, KillWert, Earned, Spent; /** eingesetzt je Gattung */ public readonly Dictionary<string, double> SpentOn = new(); }
public class SideState { public readonly Bilanz[] Von = { new(), new() }; /** eigene Verluste der ganzen Seite; Versorgung verdient und eingesetzt, je Gattung */ public int LostMen => Von[0].LostMen + Von[1].LostMen; public int LostVeh => Von[0].LostVeh + Von[1].LostVeh; public int LostGuns => Von[0].LostGuns + Von[1].LostGuns; public int KillMen => Von[0].KillMen + Von[1].KillMen; public int KillVeh => Von[0].KillVeh + Von[1].KillVeh; public int KillGuns => Von[0].KillGuns + Von[1].KillGuns; public double Lost => Von[0].Lost + Von[1].Lost; public double Earned { get => Von[0].Earned + Von[1].Earned; set => Von[K].Earned += value - Earned; } public double Spent => Von[0].Spent + Von[1].Spent; public int Bought { get => Von[0].Bought + Von[1].Bought; set => Von[K].Bought += value - Bought; } public double Rest(int k) => pts[k]; public void Pay(string kind, double cost) { Points -= cost; var b = Von[K]; b.Spent += cost; b.SpentOn[kind] = b.SpentOn.GetValueOrDefault(kind) + cost; } public double Morale = 100, Income, Destroyed; public bool Ai; /** Kasse und Männer je Kommandeur; K ist der, der gerade handelt (2 gegen 2) */ public int K; readonly double[] pts = new double[2], men = new double[2]; public double Points { get => pts[K]; set => pts[K] = value; } public double Men { get => men[K]; set => men[K] = value; } }
public class Building { public int Id; public Nation Side; public string Kind = ""; public double X, Y, A, Built, Raze; public readonly bool[] Seen = new bool[2]; }
public class BuildSpec { public string Name = "", Text = ""; public double Cost, Time, W, H; }
public class TrainJob { public Nation Side; public int Kdr; public string DefId = ""; public double Left, Total; }
public class Producer { public string Key = "", Name = ""; public double X, Y; }
