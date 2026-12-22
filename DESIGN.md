# Nationen und Krieg – Designdokument

Stand: Prototyp 0.4 (22.12.2026). Dieses Dokument ist der gemeinsame Stand für Roy, ChatGPT und Claude.
Wer eine Grundsatzentscheidung ändert, trägt sie hier ein.

## Ziel

Taktisches Echtzeit-Strategiespiel im Browser, angelehnt an das Grundprinzip von Steel Division:
grosse Karte, Einheiten in Zug- und Gruppengrösse, Sichtlinie, Deckung, Unterdrückung, Punkte für Verstärkungen.
Zeitraum 1914–1945 mit drei Modi: Erster Weltkrieg, Zwischenkriegszeit, Zweiter Weltkrieg.
Keine Namen, Grafiken oder Werte aus Steel Division.

## Entscheidungen

| Thema | Entscheidung | Begründung |
|---|---|---|
| Technik | TypeScript, Vite, Canvas 2D, eine HTML-Datei als Ergebnis | läuft per Doppelklick und auf GitHub Pages, Typprüfung für die vielen Einheitenwerte |
| Darstellung | zwei Ansichten: Lagekarte mit taktischen Zeichen (milsymbol) wie Steel Division; ab Zoom 1,6 Nahansicht mit Panzern, Geschützen und Soldaten von oben wie Company of Heroes (Zoom bis 12 px/m) | Überblick und Schlachtgefühl in einem Spiel |
| Figurengrösse | Fahrzeuge × 2,8, Soldaten × 3,4, Geschütze × 2,6 gegenüber dem Massstab | massstabsgetreu wären Panzer neben den Häusern kaum erkennbar; reine Darstellung, die Simulation rechnet unverändert |
| Renderer | vorerst Canvas 2D statt PixiJS | genügt für rund 100 Einheiten; PixiJS erst, wenn es ruckelt |
| Pathfinding | eigenes A* auf einem 25-m-Raster | Geländekosten je Bewegungsklasse direkt eingebaut |
| Ablauf | Echtzeit mit Pause (Leertaste) und 1×/2×/4× | |
| Vorgehen nach Defilade | schrittweise: 1. Soldaten mit Deckung (0.3), 2. Gräben ausheben (0.4), 3. isometrische Ansicht (0.4) | Wunsch Roy |
| Ansicht | isometrisch als Standard (Boden mit einer Canvas-Transformation, aufrechte Körper nach Tiefe sortiert), Draufsicht mit V umschaltbar; unter Zoom 1,1 nur taktische Zeichen | Defilade-Gefühl, ohne gezeichnete Sprites aus 8 Richtungen |
| Erster Modus | Zweiter Weltkrieg, Polenfeldzug 1939, Deutsches Reich gegen Polen | Wunsch Roy |
| Lizenz | noch offen | siehe offene Fragen |

## Regeln im Prototyp

- **Karte** 3,2 × 2 km, Raster 25 m. Gelände: offen, Wald, Ortschaft, Strasse, Fluss, Brücke, Furt; dazu Höhen bis rund 40 m.
- **Sichtlinie**: blockiert durch Höhen, Wald (14 m) und Häuser (9 m). Die ersten und letzten 35 m zählen nicht, damit man am Waldrand hinaus- und hineinsieht.
- **Entdeckung**: Sichtweite des Beobachters × Tarnung der Einheit × Gelände (Wald 0,5, Ort 0,55). Bewegung ×1,25, Feuern ×1,8 für 4 s.
- **Treffer**: Grundgenauigkeit sinkt mit der Distanz, bei Bewegung (Infanterie ×0,35, Fahrzeuge ×0,5), Unterdrückung und Deckung.
- **Panzerung**: vorn/Seite (Winkel ±45°) und oben (gegen Artillerie). Durchschlag sinkt bis zur Maximaldistanz um 35 %. Kein Durchschlag = kein Schaden.
- **Unterdrückung** 0–100: ab 60 niedergehalten (halbes Tempo, schlechter treffen), ab 100 Rückzug um rund 350 m, bis sie unter 40 fällt. Fahrzeuge weichen nicht zurück.
- **Steilfeuer** (Mörser, Artillerie): braucht nur Sicht einer eigenen Einheit, Streuung 8 m + 2 % der Distanz, Splitter im Radius `aoe`, Unterdrückung bis 3 × `aoe`. Begrenzte Munition.
- **Gezogene Geschütze und sMG** brauchen nach jeder Bewegung einige Sekunden, um in Stellung zu gehen.
- **Punkte**: Aufstellung DE 1050 / PL 850, danach 35 bzw. 27 Punkte pro Minute. Verstärkungen erscheinen am Kartenrand.
- **Sieg**: Jede gehaltene Zone gibt 1 Siegpunkt pro Sekunde. 1500 Siegpunkte oder die höhere Zahl nach 25 Minuten. Eine Zone wechselt, wenn nur noch eine Seite (ohne Artillerie, ohne zurückweichende Einheiten) darin steht.
- **Verlustfaktor** gegen Infanterie: × 1,5 (`RULES.lethality`), damit Gefechte nicht zu lange dauern.

## Einzelne Soldaten und Deckung (seit 0.3, angelehnt an Defilade)

- Jede ungepanzerte Einheit besteht aus einzelnen Soldaten. Befehle, Wegsuche, KI und Zonen laufen weiter über die Einheit (den «Anker»).
- **Marsch**: Die Soldaten folgen dem Anker als Reihe auf seiner Spur.
- **Halt**: Linie quer zur Bedrohung, danach sucht jeder Mann im Umkreis von 16 m Deckung. Steht die Gruppe an einem Haus, besetzt sie zuerst die Fensterplätze.
- **Deckungspunkte** (`src/sim/cover.ts`): Hecke (Trefferfaktor 0,55), Zaun (0,75), Mauer (0,3), Baumstamm (0,6), Hausecke (0,4), Fensterplatz im Haus (0,3, rundum), Granattrichter (0,5, rundum), Wrack (0,35). Deckung schützt nur gegen die Seite, auf die sie zeigt; wer flankiert wird, ist fast offen (0,9).
- **Feuer**: Jeder Mann schiesst mit seiner Waffe auf einen bestimmten Gegner. Gewehre teilen sich die Feuerrate der Gruppe, MG und Geschütze haben einen eigenen Schützen. Fällt er aus, übernimmt nach 3 s ein anderer.
- **Treffer**: 45 % tot, 55 % verwundet. Verwundete verbluten nach 45–90 s, wenn sie niemand birgt. Ein Kamerad läuft hin, versorgt 6 s lang, danach ist der Verwundete stabil und wird abtransportiert, sobald die Gruppe weiterzieht.
- **Splitter**: wirken auf jeden Soldaten einzeln, je nach Abstand und Deckung.
- **Tarnung**: Eine Gruppe in Deckung wird bis zu 35 % später entdeckt.

## Eingraben (seit 0.4)

- **G – Eingraben**: Jeder Mann hebt an seiner Stelle ein Schützenloch aus (20 s). Geschützbedienungen graben Stellungen.
- **T – Graben ziehen**: Linie auf die Karte ziehen; die gewählten Gruppen teilen sie auf (höchstens 60 m je Gruppe). Jedes 3-m-Stück braucht 9 s Arbeit eines Mannes.
- Fertige Löcher und Grabenstücke sind Deckung für alle: Trefferfaktor 0,25, Splitter 0,25, rundum.
- Unter Feuer oder beim eigenen Schiessen gräbt man nur mit 30 % Tempo. Wer sich bewegt, hört auf; begonnene Arbeit bleibt erhalten.
- Die KI gräbt sich ein, sobald eine Gruppe ihr Ziel erreicht hat (ausser Aufklärung).

## Einheiten 1939

Werte in `src/data/units1939.ts`. Panzerung in mm nach historischen Angaben, Reichweiten auf die Kartengrösse gestaucht.

**Deutsches Reich**: Schützengruppe, Pioniergruppe, Kradschützen, sMG-Trupp, 8 cm GrW 34, 3,7 cm PaK 36, Sd.Kfz. 222, Panzer I B, Panzer II C, Panzer 38(t) A, Panzer IV B, 10,5 cm leFH 18.

**Polen**: Drużyna strzelecka (18 Mann), Saperzy, Ułani, ckm wz. 30, Panzerbüchse Ur wz. 35, 81 mm Mörser wz. 31, 37 mm Bofors wz. 36, Panzerwagen wz. 34, TKS, TKS mit 20 mm, 7TP, 75 mm wz. 1897, 100 mm wz. 1914/19.

## Balance-Stand

KI gegen KI, 6 Partien (Testlauf `npm test`), Stand 0.3: Deutschland gewinnt 4, Polen 2. Deckung stärkt die Verteidiger, darum wurde das deutsche Budget erhöht. Für einen Prototyp vertretbar,
aber noch nicht ausgeglichen. Stellschrauben: Aufstellungsbudget, Einkommen, Aufstellungszone Polen (x ≥ 2300 m).

## Offene Fragen

0. **Häuser als Deckung wie in Company of Heroes** (Infanterie besetzt einzelne Gebäude) statt nur Ortschaftszellen?

1. **Lizenz**: MIT (frei nutzbar) oder «All rights reserved»?
2. **Nachschub**: Artillerie hat begrenzte Munition, aber noch keine Versorgung. Versorgungsfahrzeuge einbauen?
3. **Transport**: Infanterie zu Fuss ist langsam. Lastwagen bzw. Pferdewagen als Transport einbauen?
4. **Phasen wie bei Steel Division** (A/B/C mit unterschiedlichem Einkommen) oder einfaches Dauereinkommen?
5. **Frontlinie** statt Kontrollzonen?
6. **Luftwaffe** (Stuka, PZL P.11) als Fähigkeit statt als Einheit?
7. **Erster Weltkrieg**: Mechanik für Gräben, Feuerwalze, Gas, Stosstrupps.
8. **Zwischenkriegszeit**: welches Szenario zuerst (Polnisch-Sowjetischer Krieg 1920 oder Spanischer Bürgerkrieg)?

## Ordnerstruktur

```
src/data      Einheiten und Typen (keine Logik)
src/sim       Simulation: Karte, Wegsuche, Kampf, KI (läuft ohne Browser)
src/render    Zeichnen der Karte und Einheiten
src/ui        Menü, Spielsteuerung, Oberfläche
tests         automatische Tests inkl. KI-gegen-KI-Stichprobe
```
