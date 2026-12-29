# Nationen und Krieg

Echtzeit-Strategiespiel 1914–1945 im Browser nach dem Vorbild von Defilade (Modus Front). Prototyp 0.22: Zweiter Weltkrieg,
Polen September 1939, Deutsches Reich gegen Polen, auf generierten Karten von 0,9 bis 1,5 km, in der Nahansicht wie Defilade.

## Spielen

- **Online:** über GitHub Pages (Link im Repository rechts unter «Deployments» bzw. «github-pages»).
- **Offline:** unter «Actions» den letzten Lauf öffnen, das Artefakt `nationen-und-krieg-html` herunterladen,
  entpacken und `index.html` per Doppelklick öffnen.

## Steuerung

| Eingabe | Wirkung |
|---|---|
| Linksklick / Rahmen ziehen | Einheiten auswählen (Shift: hinzufügen), Doppelklick: alle gleichen |
| Rechtsklick | bewegen, auf sichtbaren Feind: angreifen, auf ein Haus: besetzen |
| F, dann Klick | Feuerauftrag für Mörser und Artillerie |
| H | Feuer halten (Hinterhalt) |
| Z | Feuer nach Ermessen: Angriffsbefehl oder Feuerverbot aufheben |
| B, dann Klick | Pioniere: Stützpunkt im Ort bauen; Kaserne, Fahrzeugpark, Sanitätszelt über die Knöpfe im Infofeld (Shift: mehrere planen, Esc: abbrechen) |
| G | Eingraben (Schützenlöcher) |
| T, dann Linie ziehen | Graben ausheben |
| X | Halt |
| R | Reichweiten aller ausgewählten Einheiten |
| Leertaste, 1/2/3 | Pause, Tempo 1×/2×/4× |
| WASD, Pfeile, Mausrad, mittlere Maustaste | Kamera |
| Q / E | Kamera drehen |
| Minikarte | Klick: hinspringen, Rechtsklick: Auswahl dorthin |
| M | Ton ein/aus |
| F1 | Steuerung anzeigen |

## Entwicklung

```
npm install
npm run dev     # lokaler Server mit Neuladen
npm test        # Tests inkl. KI-gegen-KI-Stichprobe
npm run build   # erzeugt dist/index.html
```

Grundsatzentscheidungen und offene Fragen: siehe [DESIGN.md](DESIGN.md).

## Godot-Probe

Im Ordner `godot/` liegt eine Testszene für den Umstieg auf Godot 4.8 mit C# (siehe `godot/README.md`).
