# Nationen und Krieg (Godot 4.8, C#)

Das ganze Spiel in 3D: Karte, alle Einheiten, KI, Bedienung nach Art von Total War, Zuschauermodus und KI-Testserie.

- `scripts/Sim/` Simulation ohne Grafik, übersetzt aus `src/sim` (TypeScript). `World(realistic: false)` rechnet genau wie der 2D-Prototyp, `true` ist die 3D-Fassung (Brücken, Formationen, Laufschritt, entschlossenere KI).
- `scripts/Ground.cs` Gelände, Fluss, Pflanzen · `Buildings.cs` Häuser und Lager · `Vehicle.cs`, `GunModel.cs`, `Rig.cs` Modelle · `UnitsView.cs` Truppen im Bild · `Effects.cs`, `Sound.cs` Gefecht · `Game.cs`, `Hud.cs`, `Menu.cs` Bedienung
- `data/units1939.json` wird aus dem TypeScript-Projekt erzeugt (`tools/export-godot-data.mjs`), nicht von Hand ändern.

Prüfen: `dotnet build tools/simtest -c Release -o /tmp/simtest`, dann im Hauptordner
`simtest trace 1939 400` (Vergleich mit `tools/simtest/trace.ts`) oder `simtest play 1 2700` (ein Gefecht KI gegen KI).
Bilder: `godot --windowed -- --test=ORDNER --teil=menue|spieler|ki` und `--galerie=ORDNER`.

Die Windows-Fassung baut GitHub Actions (`godot.yml`) als einzelne EXE.
