using System;

using static NationenUndKrieg.Sim.M;

namespace NationenUndKrieg.Sim;

/// <summary>Geschütz auf der Ladefläche: sichtbare Bedienung, die ausfallen kann; gefeuert wird nur im Stand und erst, wenn alle auf ihrem Platz sind</summary>
public partial class World
{
    /// <summary>true, solange nicht geschossen werden darf. Die KI (und ein Angriffsbefehl) hält zum Schiessen lange genug an</summary>
    bool DeckBusy(Unit u, WeaponState ws)
    {
        if (u.DeckOk <= 0) { ws.Burst = 0; return true; }
        if (u.Moving && ws.Target >= 0 && Time >= u.NextHalt && (u.Side != Player || u.Order == OT.Attack || S(u.Side).Ai) && Get(ws.Target) is { Dead: false } t && Hyp(t.X - u.X, t.Y - u.Y) < ws.W.Range * 0.95) { u.HaltUntil = Time + u.Def.Setup + 3 * 60 / Math.Max(4, Math.Min(20, ws.W.Rof)); u.NextHalt = u.HaltUntil + 12; }
        if (!u.Moving && u.V < 0.3 && u.SetupLeft <= 0) return false; ws.Burst = 0; return true;
    }
    /// <summary>zum Schiessen angehalten: die Bedienung springt an die Plätze, obwohl der Marschweg noch steht</summary>
    void DeckStand(Unit u, double dt) { if (u.Def.Deck > 0 && u.Moving && u.V < 0.2 && Time < u.HaltUntil) { u.Moving = false; u.SetupLeft = Math.Max(0, u.SetupLeft - dt); } }
    /// <summary>Männer auf der offenen Pritsche getroffen</summary>
    void DeckHit(Unit t, int n)
    {
        n = Math.Min(n, t.DeckOk); if (n <= 0) return; t.DeckLost += n; t.DeckAt = Time; S(t.Side).Von[t.Kdr].LostMen += n; if (By != null && By.Side != t.Side) { By.KillMen += n; S(By.Side).Von[By.Kdr].KillMen += n; }
        if (t.DeckOk == 0 && t.Side == Player) Log($"{t.Def.Short}: Bedienung ausgefallen.", t.Side);
    }
    /// <summary>beim Hauptquartier oder in einem eigenen Ort steigen neue Männer auf</summary>
    void DeckRefill(Unit u)
    {
        if (u.DeckLost == 0 || u.Moving || Time < u.RefillAt || Time - u.LastShotAt < 20) return; var hq = Heim(u); var st = S(u.Side); if (st.Men < 1 || st.Points < 2) return; bool near = Hyp(u.X - hq.X, u.Y - hq.Y) < 150; foreach (var z in Map.Zones) if (z.Owner == u.Side && Hyp(u.X - z.Site.X, u.Y - z.Site.Y) < 80) near = true; if (!near) return;
        u.DeckLost--; st.Men -= 1; st.Pay("ersatz", 2); u.RefillAt = Time + 8;
    }
}
