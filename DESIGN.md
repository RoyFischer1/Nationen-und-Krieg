# Nationen und Krieg – Designdokument

Stand: Prototyp 0.3 (21.12.2026). Dieses Dokument ist der gemeinsame Stand für Roy, ChatGPT und Claude.
Wer eine Grundsatzentscheidung ändert, trägt sie hier ein.

## Ziel

Taktisches Echtzeit-Strategiespiel im Browser zwischen Company of Heroes und Steel Division:
mittelgrosse Karte, Einheiten in Zug- und Gruppengrösse, Sichtlinie, Deckung, Unterdrückung, Punkte für Verstärkungen.
Schwerpunkt seit 0.3 (Wunsch Roy): die Nahansicht. Fahrzeuge sehen aus wie die historischen Vorbilder, Effekte
sind deutlich aufwendiger, und das Gelände entscheidet das Gefecht stärker mit.
Zeitraum 1914–1945 mit drei Modi: Erster Weltkrieg, Zwischenkriegszeit, Zweiter Weltkrieg.
Keine Namen, Grafiken oder Werte aus Steel Division.

## Entscheidungen

| Thema | Entscheidung | Begründung |
|---|---|---|
| Technik | TypeScript, Vite, Canvas 2D, eine HTML-Datei als Ergebnis | läuft per Doppelklick und auf GitHub Pages, Typprüfung für die vielen Einheitenwerte |
| Kartengrösse | 1,8 × 1,2 km, Raster 10 m (vorher 3,2 × 2 km, 25 m) | zwischen CoH (rund 0,5–1 km) und Steel Division (mehrere km); feineres Raster für Hecken und Häuser |
| Darstellung | zwei Ansichten: Lagekarte mit taktischen Zeichen (milsymbol) wie Steel Division; ab Zoom 4 Nahansicht wie Company of Heroes (Zoom bis 40 px/m). Spielbeginn in der Nahansicht | Überblick und Schlachtgefühl in einem Spiel |
| Fahrzeugmodelle | eigene Draufsichten je Typ in Originalmassen (`src/render/models.ts`): Wanne und Turm getrennt, Luken, Lüftungsgitter, Werkzeug, Kuppeln, Nieten an der historischen Lage; Panzergrau mit Braun (DE), Tarnschema 1936 (PL) | Wunsch Roy: Panzer sollen aussehen wie die echten |
| Figurengrösse | wie Company of Heroes: Fahrzeuge × 1,15, Geschütze × 1,2, Soldaten × 1,3, Gruppenabstände × 1,1; Häuser massstabsgetreu. Gefechtsreichweiten verkürzt (rund halbiert) | Wunsch Roy (21.12.2026): CoH-Massstäbe statt streng massstabsgetreu; Werte geschätzt, CoH veröffentlicht keine Faktoren. Start bei 12 px/m |
| Effekte | eigenes Partikelsystem (`src/render/effects.ts`): Mündungsfeuer mit Rauch und Staub, Leuchtspur, Funken bei Treffern auf Panzerung, Explosionen mit Feuerball, Erdfontäne und Druckwelle, brennende Wracks und Häuser, Staub hinter Fahrzeugen; bleibende Trichter, Kettenspuren und Brandflecken am Boden | Wunsch Roy |
| Leistung | statische Nahansicht in Kacheln von 100 m zwischengespeichert, Häuser und Fahrzeuge als fertige Bilder | sonst zu langsam; weitere Stufe wäre PixiJS (WebGL) |
| Renderer | vorerst Canvas 2D statt PixiJS | genügt für rund 100 Einheiten; PixiJS erst, wenn es ruckelt |
| Pathfinding | eigenes A* auf einem 25-m-Raster | Geländekosten je Bewegungsklasse direkt eingebaut |
| Ablauf | Echtzeit mit Pause (Leertaste) und 1×/2×/4× | |
| Erster Modus | Zweiter Weltkrieg, Polenfeldzug 1939, Deutsches Reich gegen Polen | Wunsch Roy |
| Lizenz | noch offen | siehe offene Fragen |

## Regeln im Prototyp

- **Karte** 1,8 × 1,2 km, Raster 10 m. Gelände: offen (Felder), Wald, Gärten, Strasse, Fluss, Brücke, Furt, Hecke, Gestrüpp, Sumpf, Gebäude, Trümmer; Höhen bis rund 35 m mit Höhenzug im Osten.
- **Sichtlinie**: blockiert durch Höhen, Wald (14 m), Gebäude (8 m), Hecken (3 m), Gestrüpp und Trümmer. Die ersten und letzten 15 m zählen nicht, damit man aus Waldrand und Hecke hinaussieht.
- **Entdeckung**: Sichtweite des Beobachters × Tarnung der Einheit × Gelände (Gebäude 0,45, Wald und Hecke 0,5, Gestrüpp 0,55). Bewegung ×1,25, Feuern ×1,8 für 4 s. Wer höher steht, sieht bis 35 % weiter.
- **Treffer**: Grundgenauigkeit sinkt mit der Distanz, bei Bewegung (Infanterie ×0,35, Fahrzeuge ×0,5), Unterdrückung und Deckung. Höhenvorteil: ±1 % je m Höhenunterschied (0,8 bis 1,3).
- **Deckung** (`World.coverFor`): Standort (Gebäude 0,4, Trümmer 0,5, Hecke 0,55, Wald 0,65) plus Hindernis auf den letzten 25 m der Schusslinie: Wer hinter einer Hecke, Mauer oder einem Haus liegt, ist gegen Feuer von dieser Seite gedeckt, von der anderen Seite nicht. Infanterie in Granattrichtern: 0,72.
- **Rumpf in Deckung**: Ist ein Fahrzeug auf 0,9 m Höhe nicht sichtbar, wohl aber auf 2 m (Kuppe, Hecke), halbiert sich die Trefferchance.
- **Steigung**: Fahrzeuge bergauf bis halb so schnell, Infanterie bis 30 % langsamer.
- **Gebäude**: Strukturpunkte (Haus 70, Scheune 45, Kirche 160). Sprenggranaten beschädigen sie, Strohdächer können Feuer fangen und brennen ab. Beim Einsturz werden die Zellen zu Trümmern, die Besatzung erleidet Verluste. Infanterie im Haus wird wie bei CoH nur als Besatzungszeichen gezeigt.
- **Panzerung**: vorn/Seite (Winkel ±45°) und oben (gegen Artillerie). Durchschlag sinkt bis zur Maximaldistanz um 35 %. Kein Durchschlag = kein Schaden.
- **Unterdrückung** 0–100: ab 60 niedergehalten (halbes Tempo, schlechter treffen), ab 100 Rückzug um rund 350 m, bis sie unter 40 fällt. Fahrzeuge weichen nicht zurück.
- **Steilfeuer** (Mörser, Artillerie): braucht nur Sicht einer eigenen Einheit, Streuung 8 m + 2 % der Distanz, Splitter im Radius `aoe`, Unterdrückung bis 3 × `aoe`. Begrenzte Munition.
- **Gezogene Geschütze und sMG** brauchen nach jeder Bewegung einige Sekunden, um in Stellung zu gehen.
- **Punkte**: Aufstellung DE 1000 / PL 850, danach 33 bzw. 27 Punkte pro Minute. Verstärkungen erscheinen am Kartenrand.
- **Sieg**: Jede gehaltene Zone gibt 1 Siegpunkt pro Sekunde. 1500 Siegpunkte oder die höhere Zahl nach 25 Minuten. Eine Zone wechselt, wenn nur noch eine Seite (ohne Artillerie, ohne zurückweichende Einheiten) darin steht.
- **Verlustfaktor** gegen Infanterie: × 1,5 (`RULES.lethality`), damit Gefechte nicht zu lange dauern.

## Einheiten 1939

Werte in `src/data/units1939.ts`. Panzerung in mm nach historischen Angaben, Reichweiten auf die Kartengrösse gestaucht.

**Deutsches Reich**: Schützengruppe, Pioniergruppe, Kradschützen, sMG-Trupp, 8 cm GrW 34, 3,7 cm PaK 36, Sd.Kfz. 222, Panzer I B, Panzer II C, Panzer 38(t) A, Panzer IV B, 10,5 cm leFH 18.

**Polen**: Drużyna strzelecka (18 Mann), Saperzy, Ułani, ckm wz. 30, Panzerbüchse Ur wz. 35, 81 mm Mörser wz. 31, 37 mm Bofors wz. 36, Panzerwagen wz. 34, TKS, TKS mit 20 mm, 7TP, 75 mm wz. 1897, 100 mm wz. 1914/19.

## Balance-Stand

KI gegen KI, 4 Partien auf der neuen Karte (Testlauf `npm test`): 2 : 2. Kleine Stichprobe, nur als Plausibilitätsprüfung.
Stellschrauben: Aufstellungsbudget, Einkommen, Aufstellungszone Polen (x ≥ 1450 m).

## Offene Fragen

0. **Gebäude besetzen per Befehl** (wie CoH: Rechtsklick aufs Haus, Truppe verteilt sich an die Fenster)? Heute zählt nur, ob die Gruppe im Haus steht.
0. **Bodenauflösung**: Grundbild und Bodenspuren haben 2 px/m und wirken bei starkem Zoom unscharf. Lösung wäre feinere Bodenkacheln oder Trichter als Vektorgrafik.
0. **Renderer auf PixiJS (WebGL)** umstellen? Die Nahansicht ist jetzt deutlich aufwendiger; im Testbrowser ohne Grafikkarte rund 20–30 Bilder pro Sekunde.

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
src/render    Zeichnen: renderer.ts (Karte, Kacheln), models.ts (Fahrzeuge, Geschütze),
              sprites.ts (Soldaten, Pferde, Einheiten), effects.ts (Partikel)
dev           Testseite models.html: alle Fahrzeugmodelle nebeneinander (npm run dev, /dev/models.html)
src/ui        Menü, Spielsteuerung, Oberfläche
tests         automatische Tests inkl. KI-gegen-KI-Stichprobe
```

## Anlehnung an Company of Heroes (seit 21.12.2026)

Umgesetzt:
- **Rückzug** (T): Infanterie läuft zum nächsten eigenen Eintrittspunkt, 35 % schneller, halbe Verluste, schiesst nicht. Die KI zieht Gruppen unter 35 % Stärke ebenso zurück.
- **Auffrischen**: am Eintrittspunkt, 5 s ohne Beschuss, ein Mann alle 4 s für 80 % des anteiligen Kaufpreises.
- **Gebäude besetzen**: Rechtsklick auf ein Haus, eine Gruppe pro Haus (Kirche zwei). Schwere Deckung, Mündungsfeuer aus den Fenstern.
- **Deckungsanzeige** am Mauszeiger: grün schwer, gelb leicht, rot ungünstig.
- **Veteranen**: Stufe 1/2/3 ab 2/5/9 Abschüssen; je Stufe +10 % Treffer, −10 % Unterdrückung.
- **Massstäbe**: Fahrzeuge × 1,15, Geschütze × 1,2, Soldaten × 1,3 (geschätzt, CoH veröffentlicht keine Faktoren).

Offen (Entscheid Roy):
1. **Drei Ressourcen wie CoH** (Mannschaft, Munition, Treibstoff) statt einer Punktekasse, dazu Sektoren mit Nachschublinien statt drei Zonen? Grösster Umbau, verändert das ganze Spiel.
2. **Fähigkeiten** für Truppen gegen Munition (Handgranate, Sprengladung, Nebel)?
3. **Hauptquartier und Produktion** wie CoH (Gebäude bauen, Einheiten in Warteschlange) oder bei Steel Division bleiben (Einheiten aus dem Deck rufen)?
