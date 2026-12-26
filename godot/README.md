# Nationen und Krieg: Godot-Probe

Testszene für den Umstieg vom Browser auf Godot 4.8 (.NET, C#). Das Browserspiel im Hauptordner bleibt davon unberührt.

**Öffnen:** Godot 4.8 .NET und das .NET 10 SDK installieren, in der Projektliste «Importieren», diese `project.godot` wählen, dann F5.
**Ohne Godot:** GitHub, Actions, «Godot-Probe (Windows)», neuester Lauf, Artefakt `nationen-und-krieg-windows` laden, `NationenUndKrieg.exe` starten (eine einzige Datei, weder Godot noch .NET nötig).

| Datei | Inhalt |
|---|---|
| `data/vehiclegeo.json` | Kopie der Fahrzeugmasse aus `src/data/` (Quelle für alle Modelle) |
| `scripts/MeshKit.cs` | baut Körper aus Massen (Profile, Drehkörper, Fasen, Kreuz auf der Platte) |
| `scripts/TankModel.cs` | Kettenfahrzeug aus den Daten: Wanne, Turm, Laufwerk, einzelne Kettenglieder |
| `scripts/Tank.cs` | Fahrphysik aus Prototyp 0.20, Turm, Feuer, Bäume umfahren, Kettenspuren |
| `scripts/Soldiers.cs` | Soldaten als MultiMesh, Gehbewegung im Shader |
| `scripts/Terrain.cs` | Gelände, Gras, Bäume, Bauernhaus |
| `scripts/Main.cs` | Licht, Bedienung, Anzeige, Testbilder |

Testbilder und Selbsttest: `godot -- --shots=<Ordner>`
