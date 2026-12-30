using Godot;

namespace NationenUndKrieg;

/// <summary>
/// Netzflächen sicher an Godot übergeben. AddSurfaceFromArrays legt für die weggelassenen Felder kurzlebige Listen an und hält sie während des
/// Aufrufs nicht fest; räumt die Speicherbereinigung genau dann auf, greift Godot auf freigegebenen Speicher zu und das Spiel stürzt ab.
/// Hier bleiben die leeren Listen für immer bestehen und die Daten bis nach dem Aufruf.
/// </summary>
public static class Netz
{
    static readonly Godot.Collections.Array<Godot.Collections.Array> KeineFormen = new(); static readonly Godot.Collections.Dictionary KeineStufen = new();
    public static void Flaeche(this ArrayMesh m, Godot.Collections.Array daten) { m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten, KeineFormen, KeineStufen); System.GC.KeepAlive(daten); System.GC.KeepAlive(m); }
}
