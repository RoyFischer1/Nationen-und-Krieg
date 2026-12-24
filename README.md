# Nationen und Krieg

Echtzeit-Strategiespiel 1914–1945 im Browser nach dem Vorbild von Defilade (Modus Front). Prototyp 0.6: Zweiter Weltkrieg,
Polen September 1939, Deutsches Reich gegen Polen, auf generierten Karten von 1,1 bis 2,2 km.

## Spielen

- **Online:** über GitHub Pages (Link im Repository rechts unter «Deployments» bzw. «github-pages»).
- **Offline:** unter «Actions» den letzten Lauf öffnen, das Artefakt `nationen-und-krieg-html` herunterladen,
  entpacken und `index.html` per Doppelklick öffnen.

## Steuerung

| Eingabe | Wirkung |
|---|---|
| Linksklick / Rahmen ziehen | Einheiten auswählen (Shift: hinzufügen), Doppelklick: alle gleichen |
| Rechtsklick | bewegen, auf sichtbaren Feind: angreifen |
| F, dann Klick | Feuerauftrag für Mörser und Artillerie |
| H | Feuer halten (Hinterhalt) |
| B, dann Klick | Pioniere: Stützpunkt im Ort bauen; Kaserne, Fahrzeugpark, Sanitätszelt über die Knöpfe im Infofeld (Shift: mehrere planen, Esc: abbrechen) |
| G | Eingraben (Schützenlöcher) |
| T, dann Linie ziehen | Graben ausheben |
| X | Halt |
| R | Reichweiten aller ausgewählten Einheiten |
| Leertaste, 1/2/3 | Pause, Tempo 1×/2×/4× |
| WASD, Pfeile, Mausrad, mittlere Maustaste | Kamera |

## Entwicklung

```
npm install
npm run dev     # lokaler Server mit Neuladen
npm test        # Tests inkl. KI-gegen-KI-Stichprobe
npm run build   # erzeugt dist/index.html
```

Grundsatzentscheidungen und offene Fragen: siehe [DESIGN.md](DESIGN.md).
