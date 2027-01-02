# Nationen und Krieg – Designdokument

Stand: Prototyp 0.5 (24.12.2026). Dieses Dokument ist der gemeinsame Stand für Roy, ChatGPT und Claude.
Wer eine Grundsatzentscheidung ändert, trägt sie hier ein.

## Ziel

Echtzeit-Strategiespiel im Browser, seit 0.5 vollständig nach dem Vorbild von **Defilade** (RBGames), Modus **Front**:
kleine, generierte Karten, Hauptquartiere, Stützpunkte in Orten, physischer Nachschub, Männerpool, Moral bis zur gebrochenen Armee,
einzelne Soldaten mit Deckung, Gräben, isometrische Ansicht. Zeitraum 1914–1945 mit drei Epochen. Steel Division ist nicht mehr das Vorbild.
Keine Namen, Grafiken oder Werte aus Defilade oder Steel Division.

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

- **Nahansicht** (seit 0.7, wie Defilade): Kamera startet nah (Zoom 6), weiter weg als etwa 700 m Bildbreite geht nicht; die Übersicht
  gibt die Minikarte (Klick springt, Rechtsklick bewegt die Auswahl). Q/E dreht die Kamera um 90°; Polen spielt von Osten her gedreht.
  Nah heran sind die Figuren fast im echten Massstab (Soldat ×1,8, Fahrzeug ×1,4), weiter weg leicht vergrössert.
  Ab etwa Zoom 10 mit Stiefeln, Koppel, Gepäck, Armen, Holzschaft; Stahlhelm M35 bzw. wz. 31.
- **Zurufe und Ton** (seit 0.7): Soldaten rufen bei Verwundung, Niederhalten, Rückzug, Feind- und Panzersichtung
  («Sanitäter!», «Kryj się!»), sichtbar als Sprechblase nur nah heran. Gefechtslärm ohne Tondateien (WebAudio), nach Entfernung
  gedämpft und mit Schallverzögerung. M schaltet den Ton.
- **0.18 Risse von allen Seiten, Pz IV nach Foto**: Die Risse zeigen jetzt Seite, Draufsicht, Front und Heck.
  Abgleich mit einem Foto einer frühen Pz IV Ausf. B/C (Parade 1938): Turm grösser (Grundriss 2,0 × 1,8 m) und
  weiter vorn, Rohrwiege vor der Blendplatte (neues Feld gun.sleeve), zweiteilige Seitenluken am Turm, vorstehende
  Sehklappen an der Aufbaufront, Sehklappen an den Aufbauseiten, Scheinwerfer auf den Kotflügeln, Abschleppösen.
  Kotflügel laufen vorn schräg nach unten aus (fender.drop), bei allen Kettenfahrzeugen. Pz II, 38(t) und 7TP mit
  vorstehender Fahrersehklappe und Scheinwerfern, 7TP und Pz II mit Rohrwiege.
- **0.19 Alle Einheiten aus Daten und Rissen**: Geschütze, Granatwerfer, Handwaffen, Pferd und Krad stehen jetzt
  wie die Fahrzeuge in src/data/vehiclegeo.json (Typen "gun", "mortar", Tabellen "_waffen" und "_pferd"), mit Quellen
  bzw. markierten Schätzungen. tools/risse.py zeichnet sie massstäblich (Seite, Draufsicht in Feuerstellung, Front;
  Waffen nebeneinander, Pferd im Seitenriss) und vergleicht Länge mit Quelle: PaK 36 3,30 m (Quelle 3,40),
  leFH 18 6,01 m (6,03), Bofors 3,05 m (3,04), 100 mm 5,45 m (5,48). Spielmodelle: drawGunModel (Räder mit Speichen
  bzw. Scheibenrädern, Spreiz-, Kasten- oder Einholmlafette, Sporne, geneigter Schild mit Visierausschnitt, Wiege,
  Verschluss, Rohr nach Kaliberlänge, in Fahrt zusammengelegte Holme), drawMortarModel, drawHorseModel (Rumpf, Hals
  und Kopf als quer geschichtete Seitenrisse, gerundet; Beine mit Gelenk im Schritt bzw. Galopp), Krad als Gespann
  mit Boxerzylindern, Seitenwagen rechts und drei sitzenden Männern. Reiter und Kradbesatzung sitzen
  (neue Sitzhaltung in isoMan). Handwaffen werden aus Abschnitten gezeichnet (Holz, Stahl, Kühlmantel, Bakelit),
  mit Zweibein, Gurttrommel, Kastenmagazin, Gurt, Lafette; Längen aus den Daten (Kar98k 1,11 m, MG 34 1,22 m,
  Ur 1,76 m). Fahrzeuge: Bordwerkzeug (Spaten, Axt, Wagenheberklotz, Feuerlöscher) und gewölbte Laufrollenscheiben.
- **0.20 Fahrphysik, Richten, Protzen**: Neue Tabelle src/data/drive.ts (Beschleunigung aus dem Leistungsgewicht,
  Bremsverzögerung, Drehen auf der Stelle, Wendekreis, Turmschwenken, Seitenrichtbereich, Zugmittel, Rohrrücklauf,
  Mündungsgeschwindigkeit). Fahrzeuge haben eine Geschwindigkeit mit Trägheit (Pz IV etwa 0,4 m/s² im Gelände, rund
  8 s bis Marschtempo), bremsen vor Kurven und vor dem Ziel, fahren entlang der eigenen Fahrtrichtung: Ketten halten an
  und drehen bei grossem Winkel auf der Stelle, Räder fahren den Bogen mit Wendekreis. Der Aufbau nickt beim Anfahren
  und Bremsen, wankt in Kurven und schaukelt im Gelände (gedämpfte Feder, im Bild als Affinität um den Mittelpunkt).
  Kette und Räder laufen mit dem gefahrenen Weg. Geschwindigkeiten neu: speed ist das Gefechtstempo auf der Strasse
  (rund zwei Drittel der Höchstgeschwindigkeit), Ketten im offenen Gelände 0,6, im Wald 0,25. Infanterie 2,4 m/s
  statt 4,5. Turm schwenkt mit der Richtgeschwindigkeit, gefeuert wird erst, wenn die Waffe gerichtet ist; Panzer
  der KI und mit Angriffsbefehl schiessen die Kanone aus dem kurzen Halt. Geschütze: Seitenrichtbereich (PaK 36 ±30°,
  leFH 18 ±28°, 75 mm wz. 1897 ±3°), ausserhalb werden die Holme langsam umgesetzt, solange wird nicht geschossen.
  Weite Wege (über 70 m) nach dem Aufprotzen am Gespann (leFH 18 und polnische Feldartillerie sechsspännig, Bofors
  zweispännig, PaK 36 am Wagen), kurze Wege schiebt die Bedienung. Im Bild: Protze, Pferdepaare mit Vorreiter bzw.
  Zugwagen, Holme schliessen sich, Rohr zeigt nach hinten; Rohrrücklauf beim Schuss, Rohrerhöhung nach der Entfernung
  im Steilfeuer, Staub vor der Mündung. Soldaten laufen an und bremsen, drehen sich weich und ermüden beim Rennen.
- **0.21 Verhalten nach Vorbildern (Company of Heroes, Steel Division, Combat Mission)**: Fahrzeuge setzen
  kurze Strecken rückwärts zurück statt zu wenden (Rückwärtsgang etwa ein Drittel des Tempos), die KI zieht
  angeschlagene Panzer mit der Front zum Feind zurück. Treffer können Kette bzw. Fahrwerk lahmlegen (40–75 s
  Reparatur, ein Mann kniet am Laufwerk). Kommandanten schauen aus dem offenen Luk, solange es ruhig ist (Sicht
  +12 %), und schliessen es unter Feuer oder bei feindlicher Infanterie unter 150 m (Sicht −22 %); MG-Feuer kann
  einen offenen Kommandanten treffen (dauerhaft schlechtere Sicht, Treffsicherheit und Zögern). Kanonen schiessen
  sich ein: jeder weitere Schuss auf dasselbe Ziel aus dem Stand trifft besser (bis +54 %). Abgeschossene Fahrzeuge:
  oft steigen Überlebende aus (neue Einheiten Panzerbesatzung / Załoga) und schlagen sich zum HQ durch, wo sie
  wieder in den Männerpool gehen. Panzerangst: Infanterie ohne Panzerabwehr wird bei feindlichen Panzern unter
  200 m unruhig (Unterdrückung, ohne allein festzunageln). MG- und Panzerbüchsenschützen liegen hinter der Waffe.
  KI: Angriffe sammeln sich in einem Bereitstellungsraum gut 250 m vor dem Ziel (bevorzugt Wald oder Dorf) und
  gehen gemeinsam vor, sobald vier Einheiten bereit sind oder genug gewartet wurde; Panzer bleiben hinter der
  vordersten eigenen Infanterie; angeschlagene Einheiten lösen sich zum nächsten eigenen Stützpunkt; Panzerabwehr
  wartet im Hinterhalt, bis Panzer auf zwei Drittel der Reichweite heran sind. Bild: Kommandant im Luk (deutsche
  Schutzmütze, polnischer Lederhelm, Kopfhörer, schaut sich um), aufgeklappter Lukendeckel, Fahrspuren mit
  Kettenrippen (verblassen in 5 min), Auspuffqualm beim Anfahren.
- **0.22 Zusammenstösse**: Neues Modul src/sim/collide.ts. Fahrzeuge und Geschütze sind Kapseln (Länge × Breite,
  Massstab COLL_E = 1,7 wie im Bild), Soldaten Kreise (0,55 m), Pferde grössere Kreise (1,35 m), Häuser Rechtecke.
  Fahrzeuge schauen voraus (alle 0,15 s), bremsen hinter anderen Fahrzeugen, folgen im Konvoi, weichen nach 2 s
  (entgegenkommend sofort) rechts aus; fast am Ziel und zugestellt gilt als angekommen; zwei, die sich gegenseitig
  blockieren, übergehen sich nach 6 s kurz, das Auflösen schiebt sie auseinander. Überlappungen werden jeden Schritt
  aufgelöst (schwere Panzer werden kaum verschoben). Männer treten vor Fahrzeugen zur Seite, Fahrzeuge fahren bei
  Männern vor sich im Schritttempo. Männer halten Abstand zueinander (zehnmal pro Sekunde). Häuser: Wegsuche für
  Fahrzeuge und Geschütze legt Umwegpunkte neben Häuser, Fahrzeuge werden an Wänden entlanggeschoben, ohne
  Fortschritt wird neu geplant bzw. zurückgesetzt; Männer kommen nur in ein Haus, wenn sie es besetzen (Deckungsplatz
  darin). Ruinen sind Schutt und befahrbar. Die doppelten Fahrspuren aus 0.21 sind entfernt (effects.ts hatte
  bereits Spuren).
- **0.17 Fahrzeuge lesbarer**: Stärkeres Licht (Dach hell, Sonnenseite mittel, Schattenseite deutlich dunkler),
  Seitenwände mit Verlauf nach unten und Schmutz in Bodennähe, helle Oberkanten an Dachflächen und Turmdach, feine
  Körnung, Lüftungsgitter als Rahmen mit feinen Lamellen statt grober Streifen, Schalldämpfer dunkel. Jedes Fahrzeug
  wird ab mittlerer Zoomstufe auf eine eigene Fläche gezeichnet und mit schmalem dunklem Saum eingesetzt (klare Kontur
  gegen den Boden).
- **0.16 Alle Fahrzeuge aus den Rissen**: Auch Sd.Kfz. 222, wz. 34, Opel Blitz und Polski Fiat 621 stehen in
  `src/data/vehiclegeo.json` (Typ `wheeled`: Achsen, Reifenradius und -breite, Spur, Zwillingsreifen, Aufbaublöcke) und
  werden daraus gezeichnet, im Riss wie im Spiel. Belegt: 222 4,80 × 1,95 × 1,75 m, Radstand 2,80 m, 2 cm auf Mittelpivot
  mit MG links; wz. 34 3,62 × 1,91 × 2,20 m; Opel Blitz 6,02 × 2,26 × 2,17 m, Radstand 3,60 m aus der Typbezeichnung
  3,6-36. Polski Fiat 621 ganz geschätzt. Neu im Zeichner: Seitenwände dürfen schräg laufen (`top` = halbe Breite oben,
  für die facettierte Wanne des 222 und die verjüngten Motorhauben), Sichtbarkeit jeder Fläche über ihre Bilddrehung
  statt über die Fahrzeugseite. Anbauteile (`parts`: Kästen, eigene Profile, Querzylinder, Luken, Gitter) für alle
  Fahrzeuge: Schalldämpfer, Staukästen, Antennentopf, Nebelkerzenabwurf (Pz IV), Fahrer- und Funkerluken, Kotflügel,
  Scheinwerfer, Kühler, Stossstange, Scheiben, Tank. Teile der abgewandten Seite werden vor dem Aufbau gezeichnet.
  Offener Turm mit Granatgitter (222), Turm mit flacher Kuppel (wz. 34). Laufräder drehen sich beim Fahren mit.
- **0.15 Panzer aus massstäblichen Rissen**: Alle Masse der sechs Kettenfahrzeuge stehen in `src/data/vehiclegeo.json`
  (mit Feld `quellen` für belegte Werte). Aus derselben Datei zeichnet `python3 tools/risse.py <ordner>` Seitenriss und
  Draufsicht mit Masslinien (Übersicht in `docs/risse-1939.png`), und das Spiel baut daraus die Modelle. Belegt aus
  US-Erkennungsheften (Lone Sentry), Wikipedia, historyofwar.org, armedconflicts.com: Länge, Breite, Höhe,
  Bodenfreiheit, Spurweite, Bodenauflage (= Abstand erste–letzte Laufrollenachse), Kettenbreite, Gliederzahl und
  Teilung, Raddurchmesser (Pz IV 470 mm, 38(t) 762 mm, Treibrad 38(t) 565 mm, Pz II Treib-/Leitrad 787/635 mm).
  Prüfung im Riss: Kettenumlauf gegen Glieder × Teilung; das Leitrad wurde so gelegt, dass es passt (Pz I +0,8 %,
  Pz II +2,2 %, weil das Leitrad sonst in die letzte Laufrolle ragen würde, Pz IV ±0 mit 120 mm Teilung als Annahme).
  Geschätzt: Lage von Treib- und Leitradhöhe, Aufbau- und Turmgrundrisse, Rohrlängen, beim 7TP Bodenauflage und
  Radgrösse, beim TKS Kettenbreite und Spur. Türme sind jetzt Stümpfe aus dem Grundriss (geneigte Wände, Dach kleiner),
  mit Blende je Modell; die Kette sitzt nach der Spurweite statt am Fahrzeugrand, die Laufrollen stehen auf der Kette.
- **0.14 Laufwerk und Wannenform neu**: Jedes Kettenfahrzeug hat ein eigenes Seitenprofil (Unterwanne mit Bugform,
  Aufbau, Motordeck, je mit eigener Breite), das in die Breite gezogen wird; jede Fläche bekommt Licht nach ihrer
  Neigung (Sonne Nordwest). Die Kette ist ein echter Umlauf: konvexe Hülle um Treibrad, Leitrad, Laufrollen und
  Stützrollen, in Gliedteilung abgetastet, jedes Glied eine eigene Fläche, Glieder laufen beim Fahren um, Kettenkante
  mit Gliedfugen. Räder sind Scheiben in der Seitenebene (Reifen, Scheibe, Nabe, Bolzen), Treibrad gezahnt und drehend,
  Leitrad mit Speichenlöchern. Federung je Modell: Blattfeder-Drehgestelle (Pz IV, 38(t)), Vickers-Federkästen (7TP),
  Viertelfedern (Pz II), Längsträger (Pz I, TKS). Laufwerksmasse nach Seitenrissen geschätzt (Radzahl, -grösse und
  -lage, Höhe von Treib- und Leitrad). Tarnmuster vorerst aus (Schalter CAMO), Grundfarben Panzergrau bzw. polnisches Oliv.
  Fehler behoben: shade() auf ein Ergebnis von shade() ergab Schwarz.
- **0.13 Panzer nach Quellen abgeglichen** (Masse aus historyofwar.org, Wikipedia, panzerworld, tanks-encyclopedia,
  armedconflicts): Länge/Breite Pz I B 4,42 × 2,06, Pz II C 4,81 × 2,22, 38(t) A 4,61 × 2,14, Pz IV B 5,92 × 2,83,
  7TP 4,56 × 2,43, TKS 2,58 × 1,78 m; Gesamthöhe (Wanne + Aufbau + Turm + Kuppel) auf 1,72 / 1,99 / 2,27 / 2,68 /
  2,27 / 1,32 m gebracht. Korrekturen: Pz IV B ohne Bug-MG (Funkersehklappe und MP-Stutzen), gerade Aufbaufront,
  Innenblende mit aufgeschraubter Aussenplatte; 38(t) A gewölbte Bugplatte, Fahrer rechts, Bug-MG links beim Funker,
  Blendplatte über die ganze Turmfront, Kuppel links, Antennentopf vorn links; 7TP Fahrer rechts, Turm nach links
  versetzt; Fahrersehklappe je nach Fahrerseite; Antenne fest an der Wanne statt je nach Blickrichtung;
  Balkenkreuz auch an der Aufbauseite.
- **0.12 Infanterie als Einzelne**: Jeder Mann bekommt Eigenarten: Schrittmass 0,9–1,1, Reaktionszeit beim Aufbruch
  0,15–1,75 s (meist kurz), Nerven 0–1, eigener Versatz in Marsch und Linie (±1,5 m), dazu langsames Pendeln im Marsch.
  In Ruhe (25 s ohne Beschuss, kein Ziel) stehen oder hocken die Männer, das Gewehr umgehängt, die Arme schwingen beim
  Gehen; sie schauen sich um (alle 2–8 s eine andere Richtung). Wachsam: liegen, an harter Deckung knien; wer gute Nerven
  hat, kniet öfter. Unter Feuer in Bewegung: sprungweise vor (2,5–5 s rennen, 1,2–3,8 s hinwerfen, jeder im eigenen Takt;
  wer wenig Nerven hat, liegt länger); die Gruppe kommt dabei mit 75 % Tempo voran.
- **0.12 Panzer nach Vorbild**: Je Modell eigene Bauvorgabe: Laufrollen (Pz I 5 + Längsträger, Pz II 5 gross, Pz 38(t)
  4 gross, Pz IV 8 paarweise, 7TP 8 klein im Vickers-Laufwerk, TKS 4 + Träger), Stützrollen, Bugform, Aufbau, Turmform und
  -lage (Pz I rechts mit Zwillings-MG, Pz II links, 38(t) mit Kuppel, Rohrvorholer und Nieten, Pz IV mit kurzer 7,5 cm und
  Kuppel hinten, 7TP mit Heckausbau und Diesel-Motordeck), Bug-MG, Schalldämpfer, Antenne. Anstrich 1939: deutsch
  Dunkelgrau RAL 7021 mit Dunkelbraun RAL 7017, polnisch das Muster von 1936 (Sand, Grün, Braun mit schwarzen
  Trennlinien); die Flecken sitzen an der Wanne und drehen mit. Sd.Kfz. 222 facettiert mit offenem Zehneckturm und
  Granatgitter, wz. 34 klein mit Kuppelturm. Teamfarbe nah heran nur als feiner Rahmen.
- **Grafik 0.11 (realitätsnäher)**:
  - Bäume nach Art: Kiefer (langer rötlicher Stamm, Krone oben), Fichte (gezackte Etagen), Eiche (dichte runde Krone),
    Birke (weisser Stamm mit schwarzen Streifen, lockere Krone, schon etwas gelb). Je Zoomstufe einmal gezeichnet.
  - Bewuchs und Kleinkram: Garbenhocken in Reihen auf den Stoppelfeldern, Büsche an Waldrändern und Feldrainen,
    Heuschober an den Scheunen, Ziehbrunnen (żuraw), Holzstösse, Leiterwagen.
  - Hecken als Blätterwand, Lattenzäune mit Pfosten, Querlatten und einzelnen fehlenden Latten, gekalkte Mauern mit
    Abdeckung; alles in der Tiefensortierung (vorher flache Balken).
  - Weiche Schatten (Weichzeichner nah heran), Kontaktschatten an den Mauern, lange Kiefernschatten.
  - Figuren: Höhe und Breite im gleichen Massstab (vorher zu gedrungen), Grösse je Mann ±5 %, Gasmaskenbüchse bzw.
    -tasche, Feldflasche, Brotbeutel; Massstab der Männer passt zu den Fahrzeugen.
  - Fahrzeuge: Schlamm an der Wannenseite, Staub auf dem Deck, Kantenlicht, Scheinwerfer, Antenne bei deutschen Panzern;
    Ketten- und Reifenspuren im Boden (verblassen in 3 min), Auspuffqualm beim Fahren.
  - Farbgebung eines Spätsommernachmittags (leicht warm), dunklere Bildränder, Dunst oben.
- **Nahkampf 0.10 (wie Defilade)**:
  - Handgranaten: Schützen von Infanterie und Aufklärung tragen je eine (aufgefüllt beim HQ oder Stützpunkt). Ist ein Ziel
    6–28 m entfernt, wirft die Gruppe höchstens alle 5 s eine (Chance 30 % je Gelegenheit, Streuung 0,6 m + 9 % der Weite).
    Flugzeit 0,8 s + 0,035 s/m, sichtbar im Bogen; Wirkung 5 m, Sprengwirkung 2,5, Niederhalten 20, beschädigt Häuser.
    Wer im Umkreis von 7 m die Granate sieht (70 %), ruft «Granate!» und wirft sich 2,5–4 m weg und bleibt bis kurz nach
    der Explosion liegen.
  - Gefechtslärm: Gewehrschützen feuern alle 3,5–8 s sichtbar und hörbar, nur für Bild und Ton; die Wirkung steckt
    weiter in den seltenen echten Schüssen (Balance unverändert). Dabei zählen Magazine: Karabiner 5 Schuss / 3,5 s
    Nachladen, MG 50 / 6 s, MP 32 / 3 s, Panzerbüchse 4 / 5 s; beim Nachladen hält der Mann die Waffe schräg vor der Brust.
  - Niedergehaltene Gruppen kriechen (30 % Tempo) statt zu laufen, mit Kriechbewegung.
  - Kleine Kanonen (ohne Wirkungsradius) schlagen bei Treffern auf Häuser Löcher (wie Wirkung 5).
  - Nahansicht bis Zoom 22.
- **Grafik 0.9 (Stil wie Defilade bzw. Sudden Strike 2, vorgerenderte Isometrie)**:
  - Gelände körnig statt flach: Grundkarte mit 2 px je m, nah heran scharfe Kacheln 96 × 96 m mit 6 px je m (nach Bedarf,
    höchstens eine je Bild). Felder wie in Polen im September: Stoppeln, Pflug mit Furchen, Kartoffeln/Rüben in Reihen, Wiesen;
    Feldraine als Grasstreifen; Wald- und Dorfränder ausgefranst. Feldwege mit weichen Rändern, Spurrillen, Mittelstreifen und
    Pfützen. Fluss mit Böschung, Schlammufer, tieferer Mitte, Strömungslinien und Schilf; Holzbrücken mit Jochen, Bohlen und
    Geländer entlang der Strasse, Furten als Kiesbank.
  - Front: nur noch ein Hauch Farbe, dazu eine helle Frontlinie (Marching Squares); nah heran nur die Linie.
  - Explosionen aus Partikeln: Lichtblitz, Feuerball, Erdbrocken und Splitter im Wurf, Funken, Druckwellenring, Staubwolke.
  - Rauch nimmt die Sicht (Summe der Dichten entlang der Sichtlinie ≥ 1): Nebelhandgranate 45 s (je Gruppe 2, geworfen beim
    Bergen unter Feuer zwischen Verwundeten und Feind), Staub nach Einschlägen (≥ 10 m Wirkung, 8–9 s, halbe Dichte),
    Brandrauch brennender Häuser, Staub einstürzender Häuser. Wind treibt nach Osten.
  - Druckwelle: Männer bis 1,4 × Wirkungsradius fliegen bis 6 m weg und sind 1,5–5 s benommen (torkeln, schiessen nicht).
  - Soldaten in realistischen Proportionen, Schatten nach Südosten, feiner Teamring statt Fläche; Liegende, Verwundete und
    Gefallene als liegende Figuren; Blutlachen wachsen unter Verwundeten und Gefallenen.
  - Bildschirmkorn auf Wänden, Dächern und Fahrzeugflächen.
- **Grafik 0.8**: Schatten von Häusern, Bäumen und Fahrzeugen (Sonne im Nordwesten), Grasbüschel, Blumen und Steine
  nah heran, Laubbäume aus mehreren Blätterballen, Häuser mit Sockel, Bretter- oder Putzstruktur, Eckbalken, Fenstern mit
  Rahmen, Kreuz und Läden, Tür, Kamin, Stroh-, Ziegel- oder Schindeldach. Panzer mit Lauf-, Treib- und Leitrad, mitlaufenden
  Kettengliedern, Kotflügeln, Bugplatte, Motordeck, Auspuff, Spaten, Turm mit Blende, Kuppel und Balkenkreuz; Staub beim Fahren.
  Lastwagen mit Plane, Führerhaus und Scheiben; Spähwagen mit Handgranatengitter.
- **Dörfer** (seit 0.7, wie Defilades Ostfront-Dorf): kleine Häuser 11–16 × 7–9 m (Strohdach, Holzhaus, selten Ziegel), dicht
  an der Dorfstrasse, jedes mit Lattenzaun, Tor und Garten oder Obstwiese dahinter; Scheunen, Kirche mit Kirchhofmauer.
- **Häuser in 0.8**: Fensterplätze passen zu den gezeichneten Fenstern (Längsseiten alle ~3,2 m ein Fenster, je Giebel eines,
  je Fenster zwei Mann; ein Dorfhaus fasst 12–16 Mann, Scheunen weniger und schlechter geschützt, Ziegel und Kirche am besten).
  Über besetzten Häusern steht die Belegung «Mann/Plätze» in Teamfarbe; mit ausgewählter Infanterie zeigt die Maus das Haus als
  Ziel. Knopf «Haus verlassen» führt die Gruppe zur eigenen Seite hinaus.
  Schaden wird sichtbar: jeder Einschlag ein Loch in Wand oder Dach (Sparren sichtbar), Fenster daneben zerspringen, unter 40 %
  bricht ein Dachstück ein. Brände: Stroh und Scheunen fangen bei Sprenggranaten leicht Feuer (40 %·Schaden/40), Holz 22 %,
  Stein 6 %. Feuer wächst, frisst das Haus (Stroh am schnellsten), springt auf Häuser in < 9 m über und vertreibt die Besatzung
  ab einem Viertel Brand. Ausgebrannte Häuser bleiben als geschwärzte Ruine; Holzhäuser brennen bis auf den Sockel ab.
  Panzer walzen Lattenzäune nieder (Hecken und Mauern halten); die umgefallenen Latten bleiben liegen.
- **Häuser besetzen und zerstören** (seit 0.7): Rechtsklick auf ein Haus schickt Infanterie hinein (mehrere Gruppen verteilen sich
  auf Nachbarhäuser). Sprenggranaten ab 7,5 cm beschädigen Häuser (Holz 100, Ziegel 140, Scheune 80, Kirche 260; je Treffer
  bis 2 × Wirkungsradius). Stürzt ein Haus ein, trifft es 35 % der Besatzung, der Rest wird stark niedergehalten; die Ruine
  bleibt als Trümmerdeckung.
- **Karte** (Generator wie Defilade): quadratisch 0,9 / 1,2 / 1,5 km (Standard 1,2), Raster 25 m. Hauptquartiere am West- (DE) und Ostrand (PL).
  Orte A (deutsche Seite), B (Mitte, neutral), C (polnische Seite), bei fünf Orten D und E im Norden und Süden. Optional ein Fluss zwischen A und B
  mit Brücken, im Süden eine Furt. Wälder, Hecken, Höhen. Kartencode `Seed-Grösse-Fluss-Orte`, z. B. `1939-15-F-3`.
- **Start**: A hat einen deutschen, C einen polnischen Stützpunkt. Vor Beginn kauft man Einheiten; sie stehen beim HQ.
- **Stützpunkte**: Pioniere bauen in einem Ort ohne Stützpunkt einen neuen (60 s, weitere Gruppen helfen, Bau ruht bei Feinden im Umkreis von 120 m).
  Ein fertiger Stützpunkt macht den Ort zum eigenen.
- **Einnehmen**: Eigene Truppen (nicht niedergehalten, stehend) 8 s direkt am feindlichen Stützpunkt (30 m), kein Verteidiger im Umkreis von 60 m.
  Ein eroberter Stützpunkt wechselt die Seite; ein unfertiger wird zerstört.
- **Versorgung**: HQ 25 pro Minute, je Ort 8 pro Minute, dazu Nachschublastwagen: Alle 50 s fährt je Stützpunkt ein Lastwagen vom HQ dorthin
  und bringt 35 Versorgung und Munition für Einheiten im Umkreis von 200 m. Lastwagen können abgeschossen werden (gelbe Linie = Nachschubweg).
- **Männer**: Start DE 120 / PL 170, Zuwachs 4 bzw. 6 pro Minute plus 1 je Ort, höchstens bis zum Startwert. Jede Einheit kostet ihre Mannschaft
  (Fahrzeuge die Besatzung). Gruppen beim HQ oder einem Stützpunkt füllen sich auf (1 Mann alle 6 s, 2 Versorgung).
- **Armeegrenze**: 140, 1 je Soldat, 2 je Fahrzeug.
- **Moral** 100: −12 je verlorenem Stützpunkt (nicht, wenn er erst vor weniger als 90 s erobert wurde), −0,06 je Gefallenem, −0,6 je Fahrzeug,
  −0,5 je Lastwagen. Ab Minute 10 verliert die Seite mit weniger Stützpunkten 2 pro Minute je Stützpunkt Unterschied. Feind am eigenen HQ
  ohne Verteidiger: −6 pro Minute. Bei 0 ist die Armee gebrochen. Nach 45 Minuten gewinnt die höhere Moral.
- **Gebäude** (seit 0.6, wie in Defilade): Pioniere bauen innerhalb von 160 m ums HQ oder 130 m um einen eigenen Stützpunkt, auf offenem Gelände
  oder im Ort, nicht auf Strassen. Kaserne 80 Versorgung / 40 s (bildet Infanterie und Reiter aus), Fahrzeugpark 140 / 60 s (Fahrzeuge,
  Geschütze), Sanitätszelt 60 / 25 s (Verwundete in 150 m bluten nicht aus, Bergen dauert 6 statt 11,5 s). Mehrere Baustellen planen:
  die Pioniere gehen nach jedem fertigen Gebäude selbst zur nächsten. Feinde direkt am Gebäude ohne Verteidiger zerstören es nach 10 s (−3 Moral).
- **Ausbildung** (seit 0.6): Vor Beginn sofort verfügbar. Im Gefecht kommt jede Einheit aus einer Warteschlange: HQ, Kaserne oder Fahrzeugpark,
  Dauer 12 s + ¼ s je Versorgungspunkt. Die Auswahl «Ausbildung bei» bestimmt den Ort; voreingestellt ist der nächste zur Bildschirmmitte.
- **Front als Fläche** (seit 0.6): Alle 2 s wird für 50-m-Zellen bestimmt, wessen Truppen, Stützpunkte und Gebäude näher sind; eigene Fläche blau,
  gegnerische rot. Keine Kreise mehr um die Orte.
- **Darstellung** (seit 0.6): nur noch die isometrische Nahansicht, keine taktischen Zeichen. Soldaten und Fahrzeuge stehen auf einer blauen
  bzw. roten Bodenmarke; Balken und Namen nur bei Auswahl, Verlusten oder Beschuss. Zuletzt gesehene Feinde als rotes Fragezeichen.
  Stützpunkte als Sandsackring mit Zelt und Fahne, das HQ als Gutshof mit Zelten. Kaufmenü mit gezeichneten Seitenansichten.
- **Massstab**: Reichweiten direkt × 0,6, Steilfeuer × 0,7, Sicht × 0,62, Tempo × 0,85 gegenüber den Grundwerten in `units1939.ts`.
- **Sichtlinie, Entdeckung, Treffer, Panzerung, Unterdrückung, Steilfeuer** wie bisher (siehe unten).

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

KI gegen KI, 6 Partien (Testlauf `npm test`), Stand 0.6 (0.7 noch nicht neu ausgewertet, Balance bewusst zurückgestellt): Deutschland 4, Polen 2; Partien dauern 15–17 Minuten, die KI baut Kasernen, Sanitätszelte und Fahrzeugparks. Vorher (0.5) 3:3. Polen erhält dafür mehr Versorgung (900 statt 700) und mehr Männer. Für einen Prototyp vertretbar,
aber noch nicht ausgeglichen. Stellschrauben: Aufstellungsbudget, Einkommen, Aufstellungszone Polen (x ≥ 2300 m).

## Offene Fragen

0. **Häuser** sind besetzbar und zerstörbar (0.7). Offen: Fahrzeuge, die Zäune und Holzhäuser niederwalzen; Feuer in Strohdächern.

1. **Lizenz**: MIT (frei nutzbar) oder «All rights reserved»?
2. **Nachschub**: Artillerie hat begrenzte Munition, aber noch keine Versorgung. Versorgungsfahrzeuge einbauen?
3. **Transport**: Infanterie zu Fuss ist langsam. Lastwagen bzw. Pferdewagen als Transport einbauen?
4. **Gebäude**: Kaserne, Fahrzeugpark, Sanitätszelt sind drin (0.6). Fehlen noch: Munitionslager, Beobachtungsposten, Stacheldraht, Minen.
5. **Front als Fläche** ist drin (0.6). Soll das Gebiet selbst Einkommen geben oder nur anzeigen?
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

## 0.30 – Das Spiel in Godot (3D)

- Simulation und KI von TypeScript nach C# übersetzt. Vergleich mit gerundeten Winkelfunktionen: Karte 42 (1,5 km, 5 Orte) läuft 45 Minuten Schritt für Schritt gleich, Karte 1939 bis Minute 37, danach trennen Rundungsreste die Verläufe.
- Nur in 3D (`Realistic`): Truppen queren den Fluss über Brücke und Furt statt daneben; Formation mit Breite und Blickrichtung; Laufschritt; Wegpunkte; Haus-Schaden 55 %; kein Auffüllen, solange ein sichtbarer Feind näher als 220 m ist; Kollisionsmasse 1,1 statt 1,7.
- KI-Fehler behoben (nur 3D): Angriffe wurden nach 60–90 s abgebrochen, seit die Infanterie langsamer geht, reichte das nicht mehr bis zum Ziel. Jetzt 260–340 s, und wer näher als 190 m ist, greift weiter an.
- Zehn Testgefechte KI gegen KI (Karten 1–10): Deutschland 4, Polen 3, 3 bis zum Zeitlimit von 45 Minuten.
- Offen: Gefechte dauern lange; Soldaten im Haus sind nicht zu sehen; Uniformen und Panzer aus der Nähe noch glatt; Bildrate auf echter Grafikkarte nicht gemessen.

## 0.31 – Wege, Zugmittel, echte Geschosse

- **Wegnetz** (`Sim/Nav.cs`): 4-m-Raster statt 25 m, getrennt nach Fuss, Pferd, Rad, Kette und Zug. Kennt Hausabstände, Mauern, Hecken, Wracks, Lager; Rechtsverkehr auf Strassen; im Stau macht ein Fahrzeug Platz, Festgefahrene setzen zurück. Drei Testgefechte: festsitzende Einheiten (kein Fortschritt in 40 s) von 250 auf rund 10 gesenkt.
- **Zugmittel** (`Sim/Tow.cs`): LKW und Gespann sind eigene Fahrzeuge. Heranfahren, Aufsitzen, Ziehen als Anhänger, Abprotzen, Wegfahren in Deckung. Verloren = die Bedienung muss schieben. Unter 55 m wird geschoben. Pferde und Kräder bleiben beim Absitzen stehen und müssen wieder erreicht werden.
- **Geschosse** (`Sim/Ballistics.cs`): Jeder Schuss fliegt mit Streuung (aus den alten Trefferwerten zurückgerechnet) und trifft, was im Weg steht: Mann je nach Haltung, Wanne, Turm, Schild, Haus, Mauer, Baum, Boden. Panzertreffer nach Seite, Auftreffwinkel und Ort (Kette, Motor, Turm), Abpraller. Artillerie wirkt erst beim Einschlag. Eigene Truppen werden von Direktfeuer nicht getroffen (bewusst). Häuser und Wracks versperren die Schusslinie.
- Stellgrössen: `World.Hitting` 3.2, `World.Pressing` 0.85.
- Zehn Testgefechte (Karten 1–10): Deutschland 5, Polen 3, 2 bis zum Zeitlimit.
- Der Vergleichslauf ohne `Realistic` ist weiterhin identisch mit TypeScript (erste 400 s, Karte 1939).
- Offen: Ton nur berechnet, nicht angehört; Bildrate auf echter Grafikkarte nicht gemessen; gezogene Geschütze streifen selten ein anderes Fahrzeug.

## 0.32 – Deckung, Häuser, Taktik, Infofenster

- **Feuer auf Infanterie**: Streuung in Tausendsteln je Waffe, Splitter tödlicher. Aufrecht gehende Männer sind im offenen Feld auf volle Sichtweite zu sehen (vorher rund 200 m). Richtwerte: sMG gegen 18 Mann auf dem Marsch, 300 m: rund 5 Ausfälle in 30 s; Männer in Schützenlöchern bleiben gegen Direktfeuer fast unversehrt.
- **Geschütze** rollen nur mit genug Männern an Rädern und Holmen (PaK 2, Feldgeschütz 3) oder am Zugmittel. **Fahrzeuge ohne Turm** feuern nur in ±24° nach vorn; auch Männer neben dem Fahrzeug sind nicht mehr zu treffen (`InSight`).
- **Boden** (`Sim/Terrain.cs`): Trichter, Schützenlöcher, Gräben, Strassengräben und Geschützstellungen sind echte Vertiefungen; Deckung ergibt sich aus der Tiefe.
- **Karte**: Garben, Strohschober, Büsche, Holzstösse, Lesesteinhaufen, hohes Gras, Kartoffeln, Schilf. Sie nehmen Sicht oder halten Kugeln auf.
- **Häuser** (`Sim/Houses.cs`): Wandstücke und Dachfelder mit eigenem Zustand. Durch Breschen kann man sehen und schiessen.
- **KI** (`Sim/Tactics.cs`): Deckung zu Deckung, Feuer und Bewegung, Umgehen, Nebel gegen MG, Panzer setzen zurück, Häuser besetzen.
- **Infofenster** (I): Zustand, Mannschaft, Waffen, Panzerung, Durchschlag gegen jeden Gegner; mit Pfeilen durch alle Typen.
- Nur 3D: Startversorgung beide 820, Männer 150/180 (+12/min), polnische Drużyna 34 statt 30 (der Vergleichslauf rechnet mit 30).
- 8 Testgefechte (Karten 31–38): Deutschland 2, Polen 2, 4 bis zum Zeitlimit. Prüfregeln in `tools/simtest` (`STAT=1`).
- Offen: Ton nicht angehört; Bildrate auf echter Grafikkarte nicht gemessen; Gefechte dauern oft bis zum Zeitlimit.

## 0.33 – Hindernisse, Deckung an Wand und Panzer, Ruinen

- **Hindernisse** (`Sim/Obstacles.cs`): Fahrzeuge walzen nach Gewicht. Zaun ab 1,5 t, Garben 0,8 t, Büsche 1,5 t, Hecke 2,5 t (Kette) bzw. 4,5 t (Rad), Schober und Holzstoss 5 t, Mauer 8 t, Ziegelrest 7 t, Betonrest 15 t. Zu leichte Fahrzeuge halten an oder fahren herum; Zaun und Hecke reissen nach 2,5 s auf.
- **Männer** übersteigen Zäune und Mauern (1,4 bis 1,9 s), zwängen sich durch Hecken, nehmen nahe Lücken; Reiter springen.
- **Brücke**: Fahrzeuge richten sich vor der Auffahrt aus, das Geländer sperrt.
- **Karte**: Häuser, Höfe, Zäune und Bäume mindestens 33 bis 39 m von der Flussmitte (`ClearBanks`). Je Ort ein bis drei Massivbauten mit Betonwänden (`Massive`).
- **Ruinen**: heil, beschädigt, Teileinsturz, Ruine mit Wandresten, weiter zerschossene Reste. Stehende Reste halten Kugeln und Fahrzeuge auf und geben Deckung.
- **Deckung**: Hauswand, Fahrzeuge (stehend, eigene) und Wracks. **Vorrücken hinter dem Panzer** (`FollowId`): Rechtsklick auf eigenen Panzer; der Panzer fährt Schritt. Die KI bildet solche Paare beim Angriff.
- **Bild**: umgehängte Gewehre, getragene MG-, Mörser- und Munitionslasten, neues Schieben (Holm, Rad, Seil).
- **Fahrzeugmodelle** kommen von aussen, Vorgabe in `MODELLE.md`.
- Nur 3D: Startversorgung 810/860, Männer 145/190 (+12/+13 je Minute), Drużyna 32.
- Zäune und Mauern enden an der Hauswand (`CutBarriers`). Zwölf Testgefechte mit der Endabstimmung (Karten 41–48, vier davon wiederholt): leichter Vorteil Deutschland.

## 0.34 – Fahrzeugarchiv: 54 Fahrzeuge, Transport, Zeiträume

- **Modelle** liegen gepackt in `godot/data/modelle/*.mdl`, erzeugt von `tools/fahrzeuge` (`neun.py`, `de_panzer.py`, `de_rad.py`, `pl.py`, danach `daten.py`). `Vehicle.cs` lädt nur noch; die beiden Lastwagen baut weiterhin `Truck.cs`.
- **Neun GLB-Modelle V3 von ChatGPT**: Räder, Kettenglieder und Rohr als eigene Teile abgetrennt, Tarnmuster durch die Grundfarbe ersetzt (Vorgabe Roy: vorerst kein Tarnmuster). Beim Sd.Kfz. 222 stammen nur Turm und Gitter aus der Lieferung, Wanne und Räder sind neu nach Foto (die gelieferte Nase war zu breit und flach).
- **Übrige Fahrzeuge** nach Massen und Fotos des Archivs gebaut, mit eingebrannter Umgebungsverschattung. Schätzwerte überall dort, wo das Archiv keine Masse nennt. Abmessungen bis etwa 8 % unter dem Vorbild (Churchill, Valentine).
- **Zeitraum** im Menü (`MapOptions.Year`, `UnitDef.From/To`): 1939 Polen, 1940 Frankreich (R35, R40), 1941 Übungsgefecht (Valentine, Churchill; Kampfeinsatz erfunden). Polnische Infanterie, Geschütze, Łazik und Sokół sind 1940/41 Platzhalter für französisches und britisches Gerät.
- **Transport** (`Sim/Transport.cs`): Rechtsklick auf Transporter = aufsitzen oder anhängen, `U` = absitzen. Verladene stehen in `Unit.Load`, nicht in `World.Units`. Durchschläge treffen Mitfahrer, Verlust des Fahrzeugs wirft sie mit Ausfällen ab.
- **Führung und Funk**: Befehlswagen (220 m, Unterdrückung baut sich 1,5-mal so schnell ab), Funkwagen (Streuung der Artillerie × 0,75), Beobachtungswagen (× 0,5) bei Sicht auf das Ziel.
- **KI**: `AiHaul.cs` (Transport, Führungswagen); Einkauf spart auf das gewählte Stück statt immer das Billigste zu nehmen; Häufigkeit `haeufig` und Höchstzahl `max` je Typ.
- **Testgefechte** (KI gegen KI, je 4 bis 6): 1939 Deutschland 1, Polen 1, 2 Zeitlimit; 1940 je 2 und 2 Zeitlimit; 1941 Deutschland 2, Polen 3, 1 Zeitlimit.
- **Abstimmung**: ab 1940 schiesst die deutsche 3,7 cm unter 260 m mit Panzergranate 40 (Durchschlag × 1,35); deutsche Versorgung 1940 × 1,35, 1941 × 1,4.
- **Archiv, geprüft**: `pl_fr_r35_1.jpg` zeigt Renault FT, nicht R35. Sd.Kfz. 8 steht dort nur bei 1941, gab es aber schon 1939. Panzer III F ist hier die Fassung mit 3,7 cm.

## 0.35 – Infanterie, Bordwaffen, Durchbruch, Kaufmenü

- **Haltung** (`Sim/Posture.cs`): Hinlegen und Aufstehen haben Mindestzeiten und eigene Bewegungen, wer liegt, kriecht statt aufzuspringen. In Deckung sucht jeder Schütze eine Stelle mit Schussfeld und kniet oder steht dafür am Rand.
- **Hindernisse** (`Sim/Obstacles.cs`): Mauern, Zäune, Hecken und Bäume brechen nur auf der überfahrenen Breite. Das Fahrzeug bezahlt mit Bewegungsenergie und Schub; zu leichte Fahrzeuge bleiben hängen.
- **Grabensysteme** (`Sim/Trenches.cs`): Pioniere (Taste P) heben Gräben mit MG-Nestern und Unterständen aus, höchstens 48 m je Gruppe. Auch die KI.
- **Bordwaffen**: jede Waffe hat Sitz, Drehpunkt und Mündung (`sitz`, `cx…mz`). Bug-, Heck- und Zweitturmwaffen richten für sich, der Schuss beginnt an der eigenen Mündung. Luken öffnen und schliessen mit Deckel, danach oder davor bewegt sich der Kommandant.
- **Nahkampf gegen Panzer** (`Sim/Assault.cs`): bis zu zwei Männer je Gruppe gehen einen nahen Panzer von der Seite oder von hinten an und werfen auf höchstens 14,5 m eine geballte Ladung.
- **Truppen** (`tools/fahrzeuge/truppen.py`, nach `daten.py` ausführen): 44 neue Einheiten je Zeitraum. `preis` gilt in 3D, `cost` nur für den 2D-Vergleich. Armeegrenze 230.
- **Figuren** (`Figure.cs`): 21 Uniformen, Körper und Waffe sind getrennte Netze, Faltenwurf im Abstandsfeld, drei Detailstufen, im Hintergrund vorgerechnet.
- **Oberfläche**: Schrift Barlow (OFL, `fonts/`), Kaufmenü `BuyPanel.cs` mit Reitern und Familien (`familie`), einklappbar; Grösse im Pausenmenü einstellbar.
- Werte der neuen Geschütze (Masse, Reichweiten, Preise) sind geschätzt und auf den Spielmassstab gestaucht.

## 0.36

- **Geschütze:** Rohr, Schuss und Mündungsfeuer zeigen in dieselbe Richtung. Ein Geschütz richtet auf einen bestimmten Mann (`Unit.AimMan`), schiesst erst, wenn das Rohr steht (`AimedAt`), und Flak, 8,8 und Zweipfünder drehen ganz herum. Die Plätze der Bedienung stehen in den Daten (`posten` aus `truppen.py`), `Soldier.Post` ist der Platz; fällt der Richtschütze aus, rückt der hinterste Mann nach. Test: `--teil=geschuetze`.
- **Gräben:** alle Stücke gelten als ein Hohlraum (`GameMap.Wall`/`Profile`), Bodennetz dort 12,5 cm; Verschalung, Laufrost, Feuertritt, Sandsäcke und Unterstand in `Trenchworks.cs`.
- **Abschusszähler:** `Unit.KillMen`, `Unit.KillVeh` (Fahrzeuge und Zugwagen), gutgeschrieben über `World.By` und `Unit.HitBy`.
- **Armeen:** `Nation` ist nur noch die Kartenseite, `Country` das Land (`Sim/Armies.cs`). Frankreich, Grossbritannien und Italien nach der Vorlage von ChatGPT (Armeen-1941), Daten in `tools/fahrzeuge/armeen.py`, 20 neue Fahrzeugmodelle in `fremd.py`. Reihenfolge: `daten.py`, `truppen.py`, `armeen.py`.
- **Schrift:** als Abstandsfeld (MSDF), sonst rundet Godot die Buchstaben bei krummen Fenstergrössen.
- **Offen:** Balance der neuen Paarungen ist nur grob eingestellt (`Armies.Supply`). Platzhalter: Lastwagen, Kräder und einige schwere Geschütze teilen sich Modelle zwischen den Ländern.

## 0.37

- **Modelle:** britische, italienische, französische Fahrzeuge und die polnischen Importe nach den Vorlagen von ChatGPT (Fleet41 V6). Ablauf: `gptlesen.py` liest, `gpt.py` überarbeitet und schreibt `.mdl`. Eigene Modelle bleiben: alle deutschen, Churchill, AB41, Char B1, Quad, Dingo, TL37, Fiat 508, Laffly. Matilda II neu nach Foto (`matilda.py`).
- **Häuser:** `Sim/Doors.cs` – Männer kommen nur durch Türen (oder Breschen) hinein und hinaus; `Soldier.In` sagt, in welchem Haus einer ist. `Walls.cs` baut Wände mit echten Tür-, Fenster- und Einschussöffnungen; keine aufgemalten Löcher mehr.
- **Infanterie:** neue Gangarten in `Rig.cs`; Gräben sind Hindernisse, man steigt hinein und wieder hinaus. Beim Graben liegt die Waffe auf dem Rücken, geschossen wird nicht; bei Feind in der Nähe fällt die Schaufel.
- **Geschütze:** ohne Richtschützen am Platz kein Schwenken und kein Schuss (`Men.Manned`). Grosse Bedienungen fahren mit einem Begleitwagen (`Tow.Second`). Neu: 90/53. Zweipfünder: Durchschlag 60 → 46 mm (Panzer), 62 → 48 mm (Pak).
- **Karte:** `Sim/Things.cs` legt Mulden, alte Trichter, Stämme, Mieten, Findlinge, Karren, Misthaufen, Kisten, Brunnen, Tröge, Bildstöcke, Sandsackwälle, Panzersperren und Drahtverhaue; Netze in `ThingMeshes.cs`.
- **Fahrzeuge:** wer dreimal an derselben Ecke hängen bleibt, kommt nach kurzer Zeit frei (`Unit.Slip`, `Tow.Slip`).
- **Menü:** nur das Kriegsjahr, darunter die Einheiten beider Seiten in diesem Jahr. Voreinstellung ohne Fluss.
- **Tests:** `--teil=haus`, `gang`, `schaufel`, `zug`, `dinge`, `geschuetze`, `ohnefluss`.

## 0.38

- **Italien:** ursprünglich `italien.py`, seit 0.40 grösstenteils `italien2.py` (L3 mit längerem Heck, mit Solothurn, als Flammpanzer; L6/40, M11/39, Semovente 75/18, AB40, Schlepper Breda 41) und `autocannoni.py` (90/53 auf Lancia 3Ro, 20/65 auf SPA 38R, 65/17 auf Morris CS8). Die Stückzahl von Fahrzeugen und Geschützen ist nirgends mehr begrenzt, nur Spezialtrupps haben eine Obergrenze; 8,8 und 90/53 sind dafür teuer.
- **Geschütz auf Lastwagen** (`Sim/Deck.cs`, `Pritsche.cs`): Feld `deck` = Männer am Geschütz. Schuss nur im Stand und nach der Rüstzeit (`setup`), einzelne Männer fallen aus und werden bei eigenen Orten ersetzt.
- **Frankreich:** Char B1 bis und SOMUA neu nach Fotos (`franz.py`).
- **Luken:** Kommandanten sitzen an der Luke des jeweiligen Modells (`hatch`), bei den APX-Türmen auf der Hecktür.
- **Zielen:** `World.TakeAim` dreht die Waffe zum Ziel, hält sie kurz ruhig, erst dann fällt der Schuss; danach wird repetiert.
- **Gespanne** weichen einander aus (`ApartTows`, `FreeGoal`).
- **Bild:** Bäume und Sträucher aus Blattkarten (`Baum.cs`, Atlas aus `tools/pflanzen/blaetter.py`), Werkstoff-Shader für Requisiten (`ding.gdshader`, Werkstoff in COLOR.a), Dachdeckung (`dach.gdshader`), Flammen (`flamme.gdshader`).
- **Statistik** (`Statistik.cs`, Taste O): Verluste, Versorgung, Verlauf. Ausgaben und Feldstärke des Gegners erst nach dem Gefecht.
- **KI** (`Sim/AiRoles.cs`): Panzer führen (`Spearhead`), Schützen folgen (`Behind`), Pak, Flak und weiche Fahrzeuge suchen Feuerstellungen (`Emplace`, `Rate`), die den Anmarschweg überblicken. Vergleich mit der alten KI: `KIALT=DE|PL` in `tools/simtest`; 32 Gefechte 19 zu 13, Verluste 36 000 gegen 58 000.
- **Ohne Fluss** eigener Nachschubfaktor je Paarung (`Armies.Dry`).
- **Tests:** `--teil=luken`, `flamme`, `zielen`, `gedraenge`, `baeume`, `pritsche`, `statistik`, `kaufit`.

## 0.39

- **Figuren:** sechs Spielarten je Uniform (`Outfit.Spielart`, `#0` bis `#5`): zweite Trageweise, aufgekrempelt, Gruppenführer, Netz und Laub am Helm, voll bepackt. Gesicht, Haar, Bart, Statur, Verschmutzung und Tuchton kommen je Mann aus `figure.gdshader` (Eigenart in INSTANCE_CUSTOM.w). Schwere Netzteile werden nur einmal gerechnet (`Einmal`).
- **Bewegungen** (`RigMehr.cs`): Rast, Umschau, Trinken, Fernglas, Zeichen, drei Trageweisen, Laden in drei Haltungen, Wegducken, Verbinden, vier Stürze. Auswahl je Mann in `Vielfalt.cs`.
- **Verhalten:** Sprünge enden in der nächsten Deckung (`Soldier.HopTo`), wer in Deckung liegt, zieht bei nahen Einschlägen den Kopf ein und schiesst so lange nicht (`DuckUntil`), Ausfall des Gruppenführers bremst die Gruppe (`Unit.ChefAt`), Abstand in Bewegung grösser (`Collide`).
- **Tests:** `--teil=mannschaft` (NUR, CLIPS), `verhalten`, `gefecht`.

## 0.40
- **Italienische Panzer neu** (`tools/fahrzeuge/italien2.py`): M11/39 nach der Farbtafel (37/40 im rechteckigen Rahmen auf der rechten Fahrzeugseite, Drehturm links mit Zwillings-MG), Semovente 75/18, L6/40 mit neuer Front, L3/35 mit Waffen links, Schlepper Breda 41. In `italien.py` steht nur noch der AB40. Python-Vorschaubilder sind spiegelverkehrt, im Spiel stimmen die Seiten.
- **SOMUA S35:** Kommandant steht in der Kuppel mit zweiteiligem Deckel (Umbaukuppel nach Vorlagefoto; das Original hatte eine Hecktür im Turm, die Kuppel war geschlossen).
- **Türme:** Meta `turret`/`gun` mit den Turmwaffen, Bugwaffen als eigenes `mgs`-Teil. Steht ein Panzer, schwenkt zuerst der Turm aufs Ziel, dann dreht der Fahrer die Wanne nach (nur 3D). Offen: Die Bugtürmchen von A9 und Crusader bleiben starr, nur ihre MG schwenken.
- **Effetto Pronto:** `Weapon.Heat` (Daten: `hohl`), 70 mm auf jede Entfernung, v0 425 m/s, Semovente 144 statt 124 Punkte. Quellen nennen 70 bis 100 mm, gewählt ist der vorsichtige Wert von Pignato/Cappellano.
- **Nachschub ohne Lastwagen** (nur 3D, `World.Flow`): Orte liefern laufend, Munition alle 50 s; steht der Feind am Ort, stockt beides. Der 2D-Prototyp behält die Lastwagen.
- **KI** (`Sim/AiPlan.cs`): beurteilt je Ziel eigene und erkannte feindliche Kräfte, wählt Ziel und Zeitpunkt, sammelt gedeckt, bereitet mit Feuer vor, geht überschlagend vor, stösst nach, bricht bei Misserfolg ab. Panzer sind Vorteil, nicht Voraussetzung. Der Mut steigt nach Erfolg, bei Rückstand und mit der Wartezeit seit dem letzten Angriff. Angeschlagene Trupps füllen an ruhigen Orten auf. Stichprobe gegen 0.39: 22 von 32 Gefechten gewonnen, Verluste 37k gegen 55k.
- **Schauplatz Nordafrika** (`Sim/Wueste.cs`, `WuesteBild.cs`, `shaders/wueste.gdshader`; Kartencode mit `-N`): Lehm- und Kalkhäuser mit Flachdach, Moschee, ummauerte Höfe, Palmenhaine, Olivengärten, Kaktushecken, Wadi, Dünen, Steinwüste, Zelte, Fässer; eigenes Licht und Staub. Kein Fluss. Voreinstellung Italien gegen Grossbritannien 1941.
- **Prüfung:** `--teil=wueste` (`NUR=ueber,land,ding,mauer,haus,kampf,turm`), Simulation mit `ORT=N`; `KI39=DE|PL` spielt eine Seite mit der alten KI.

## 0.41
- **Waffeneffekte:** `tools/effekte/backen.py` bäckt Rauchballen mit Licht aus sechs Richtungen, Erdgarben (4 Fassungen mal 8 Zeitpunkte) und Mündungsblitze nach `godot/data/fx_*.bin`; dazu `puff`, `garbe`, `blitz`, `streak.gdshader`. `Fx.Art` unterscheidet gren, ladung, moerser, haubitze, schwer, granate, klein, einsturz (nur Bild, keine Wirkung). Krater rauchen nach, grosse Brocken ziehen Staub.
- **Häuser:** `haus.gdshader`, der Baustoff steckt in der Deckkraft der Farbe. `Bruch.cs`: Mauern reissen lagenweise, Putz platzt weiter ab als der Kern, Balken splittern, vor Breschen liegt Schutt. Beim Einsturz sackt das alte Netz in den Staub (`Buildings.Stuerze`).
- **Karten:** `Umgebung.cs` (Wahrzeichen, Vögel, Drähte, Sandschleier). Nordafrika: römische Ruine, Felsrippen, Markt, Kamele, Wracks, Telegrafenleitung, vielfältigerer Boden. Polen: Telegrafenleitung, Wracks, Vögel.
- **Klänge:** `tools/klang` schneidet sieben CC0-Aufnahmen (Nachweis `Quellen.csv`) nach `godot/data/klang/*.klang`; Motoren und Ketten der sieben nächsten Fahrzeuge laufen als Schleifen. MG 34 und Gewehre bleiben berechnet. Vor einer Veröffentlichung Herkunft der US-Behördenaufnahmen (03 bis 06) prüfen.
- **Prüfung:** `--teil=feuer`, `--teil=hausbild` (`NUR=`, `ORT=N`), `--teil=wueste` mit `NUR=neu`.

## 0.42
- **Körper der Infanterie** (`Sim/Fussvolk.cs`): Sandsackwall, Stamm und Rübenmiete sind geschlossene Riegel (`GameMap.Riegel`, `RiegelAcross`); wer nah am Ende ist, läuft herum, sonst steigt er darüber (`VaultRiegel`). Ziele in Hindernissen rücken an den Rand (`Zielfrei`), wer hängen bleibt, sucht einen Umweg (`Haengt`). Vor Fahrzeugen weicht man aus oder wirft sich weg (`Ausweichen`), Erfasste werden umgestossen (`Angefahren`, nur Feindfahrzeuge verletzen).
- **Ruinen:** `World.Schutt` gibt die Oberfläche des Schutthaufens, Bild und Figurenhöhe benutzen dieselbe Funktion.
- **Geschützmannschaft** (`Postenplatz`, `Umstellen`, `Postenhaltung`): nur Richt- und Ladeschützen folgen dem Rohr. Die übrigen haben eigene Orte, setzen einzeln und verzögert nach, tragen Munition, packen beim Schwenken der Lafette an den Holmen an. Beim Eingraben schaufeln alle sichtbar.
- **Handgranatenwurf** (`RigWurf.cs`): 1,55 s, stehend, kniend, liegend; Loslassen nach 1,02 s, Aufprall mit Hüpfern. Fällt der Werfer vorher, bleibt die Granate bei ihm.
- **Angriffsbefehl:** Hauptwaffen schiessen nur auf das befohlene Ziel, auch ohne Aussicht auf Durchschlag; gezogene Geschütze bleiben stehen und protzen nicht auf. «Feuer nach Ermessen» (Z, auf Schweizer Tastatur auch Y) hebt Angriffsbefehl und Feuerverbot auf (`OrderFree`).
- **Werte:** 4,7-cm-Pak(t) und Panzerjäger I 48 statt 62 mm; L3 Lf 75 statt 42 m Reichweite; Flammenwerfer `he` um rund 35 % höher. Die Wirkung tritt erst ein, wenn der Strahl ankommt (`Spaeter`).
- **Wüste:** Rauschen in `ding` und `haus.gdshader` blendet Einzelheiten unter Bildpunktgrösse aus, Schatten mit fester Weichheit und mehr Normalenversatz: kein Flimmern an Balkenköpfen und Mauern. `Erdwerk.cs`: Sandsäcke, Flugsandhügel, Felsbrocken. Zweigatlas 3×3 mit Olive, Akazie, Dornbusch. Brände sitzen auf Dach und Fenstern.
- **Fahrzeuge:** Universal Carrier und StuG III Ausf. B aus `tools/fahrzeuge/vorlagen42.py`.
- **Prüfung:** `--teil=fuss` (`NUR=wurf,crew,schaufel,sack,fahr,ruine,flamm,brand,liegen,natur,befehl,flimmer`, `ORT=P`).

Nachträge: Bäume, deren Stamm im Grundriss eines Hauses läge, fallen weg (Polen rund 7, Nordafrika rund 3 je Karte). Steilfeuerwaffen schiessen bei einem Angriffsbefehl nur auf das befohlene Ziel. Schatten: Versatz so klein, dass Fahrzeuge auch aus der Ferne Schatten werfen, ohne dass die Brüstungen flimmern.

## 0.43
- **Karte aufräumen** (`Sim/Ordnung.cs`): `Ordnen()` läuft nach dem Aufbau jeder Karte: doppelte und kreuzende Mauern und Zäune weg, Enden schliessen aneinander und an Hauswände an, Türen und Strassen frei, Häuser nicht ineinander und nicht am Steilhang. `Pruefen()` zählt die Reste (`tools/simtest`, Betrieb `karte`).
- **Lehmmauern** (`Lehmmauer.cs`): ein durchgehendes Netz je 48-m-Feld mit Gehrung an den Ecken, abgerundeten Enden und Bruchkanten. Polen erhält Pfeiler und Pfosten an Mauer- und Zaunenden.
- **Flackern:** Ursache waren deckungsgleiche Flächen, vor allem Deckenbalken, die genau in der Wandebene endeten. `Flaechen.Suche` (`NUR=flaechen`) findet solche Stellen; `tools/fahrzeuge/entflechten.py` hebt sie in den Fahrzeugmodellen um 2,5 mm auseinander und muss **nach jedem Modellbau** laufen, mehrmals, bis nichts mehr gemeldet wird. Balkenschatten rechnet `haus.gdshader` selbst.
- **Mechanisierter Stoss der KI** (`Sim/AiMech.cs`): aufsitzen, Flankenweg nach Einsicht des Feindes, Panzer voraus, absitzen am Ziel oder sobald die Kolonne gefasst wird, dann Angriff. Neu je Armee ein Mannschaftslastwagen für eine ganze Gruppe (`tools/fahrzeuge/mannschaft.py`, Datenkette endet neu damit).
- **Treffer geprüft** (`tools/simtest/Treffer.cs`, `DECKUNG=`, `PANZER=`): Splitter dicht neben Loch und Graben trafen vorher fast immer, jetzt 20 bis 30 % (`Schirm`). Trefferkästen von Semovente und L3 waren zu niedrig.
- **Körpergefühl der Infanterie** (`Blick.cs`): Oberkörper und Kopf drehen im Shader unabhängig von den Beinen; die Winkel stecken in der Nachkommastelle der Bildnummern. Beim Wenden wandert erst der Blick, dann der Oberkörper, dann treten die Füsse nach (`tritt`, `trittA`). Im Vorgehen bleibt die Waffe beim Feind, der Kopf sucht in Sprüngen statt zu pendeln, dazu Neigung aus Beschleunigung und Kurve.
- **Fahrzeuge:** Matilda-Turm (`matilda.py`, `turm42`) und Valentine (`vorlagen43.py`) nach den Bildern neu. `Tarnung.cs`: 18 Anstriche nach Nation, Jahr und Schauplatz, nur auf Lackflächen (UV.x = 1).
- **2 gegen 2:** `MapOptions.Zwei`, 1600 × 1600 m, sieben Orte, Kartencode mit `-7`. Je Seite zwei Kommandeure mit eigenen Punkten, Männern und Hauptquartier (`SideState.K`, `Unit.Kdr`, `World.Als`). Der Verbündete ist immer KI, reines KI-Gefecht wie bei 1 gegen 1.
- **Wüstenhäuser:** Lehmverputz mit Regenrinnen, abblätterndem Kalk und Lehmziegeln, Gitterfenster mit Läden, gewalztes Lehmdach.
- **Prüfung:** `--teil=fuss` mit `NUR=ecken,haus,balken,flaechen,farben,gang,menue2,zwei,speicher`.

## 0.44
- **Sowjetunion und Vereinigte Staaten** (Ausrüstung bis Ende 1941): 50 und 38 Einheiten in `tools/fahrzeuge/armeen44.py` (**neuer letzter Schritt der Datenkette**, benutzt den Einbau aus `armeen.py`), Modelle in `sowjet.py` (24) und `usa.py` (15), nach jedem Bau `entflechten.py`. In den Daten stehen beide rechts (`nation: PL`); im Spiel zählt nur `land`, darum kann die Sowjetunion auch links antreten (Ostpolen 1939). Rot gegen Rot verhindert `Menu.Rot`.
- **Panzerwerte:** geneigte Platten stehen mit ihrer Wirkung in den Daten (T-34 vorn 70 bis 72 statt 45 mm). Nicht im Feld gewesen und im Text so benannt: M2A1, Fallschirmjäger, amerikanische Gefechte vor Dezember 1941.
- **Neue Waffenfelder:** `selbst` (Selbstlader M1 und SWT-40: kein Repetieren, schnellere Folge), `mag`, `salve` (Raketen je Salve). Sitz `erker` (75 mm im M3 Lee, 15° Seite), Muzzle2 gilt bei Fahrzeugen mit zweitem Turm für diesen, `TwinFree` für Haupttürme, die der zweite nicht sperrt.
- **BM-13:** `UnitDef.Werfer`; rangiert, bis das Ziel vor dem Gestell liegt, richtet hoch, 16 Raketen in rund 8 s, dann 110 s Laden.
- **Figuren:** Uniformen `su…`, `us…`, neun Kopfbedeckungen, elf Handwaffen, MG-Lafetten (Sokolow, Kolesnikow, M1917A1, M2, M3) in `GunModel.cs`. 1939 trägt die Rote Armee den SSch-36.
- **Anstriche:** 4BO einfarbig, 1941 BT-7, T-26 und BA-10 mit Gelbbraun und Dunkelbraun; Olive Drab, in der Wüste mit Erdgelb.
- **Schauplatz Ukraine** (`Sim/Ukraine.cs`, `Steppe.cs`, Kartencode mit `-U`): Schläge von 176 × 124 m (`Schlag`) statt Streifenfluren, `Field.Weizen` und `Field.Sonne`, Schluchten (`Balki`), Strassendörfer, Kolchoshöfe, Windschutzstreifen, Pappeln. `Hofland` hält Äcker von Häusern, Gärten, Dörfern und Schluchten fern. Kulturen stehen als Kacheln von 2,5 m (`Kulturen`, `Knicken` beim Überfahren), ab 135 bzw. 215 m trägt nur noch der Boden die Farbe (`splat_c`).
- **Häuser der Ukraine:** Stil `thatch` erscheint dort als gekalktes Lehmhaus mit Walmdach (`Chata`, `Walme`), Kirche mit Zwiebelkuppeln, Flechtzäune.
- **Alle Karten:** Himmel mit gerechneten Wolken (`Himmel.cs`), Strohwülste auf First und Grat (`Wulst`), in Polen Kopfweiden an Wegen und eine Bockwindmühle.
- **Prüfung:** `--teil=fuss` mit `NUR=ukraine` (`TEIL=ueber,haus,kirche,muehle,sonne,weizen,balka,streifen,hof,zaun`), `NUR=salve`, `NUR=truppen` (`LAND=su,us`), `ORT=U`, `LINKS=`, `RECHTS=`; Galerie `FIG=fno` (Uniformen) und `FIG=go` (Geschütze).

**Nachträge zur Darstellung.** Rauch, Erdgarben und Flammen blenden weich gegen den Boden aus. Die Tiefe dafür wurde doppelt transformiert, weil Godot `VERTEX` nach `vertex()` auch bei gesetztem `POSITION` noch umrechnet; je nach Blickrichtung fehlte Rauch oder die Garben hatten Schnittkanten. Jetzt trägt ein eigenes `varying` die Tiefe. Steilfeuer richtet höher, bis die Bahn jeden Geländekamm überfliegt (`UeberKamm`). Raketenwerfer drehen im Stand auf das Ziel, bevor sie schiessen. Nordafrika hat Tafelberge aus gerechnetem Gelände (`ferne.gdshader`). Der Prüflauf `NUR=flaechen` nutzt die echten Normalen und fand bündige Fenstersimse, Laibungen und Balken, die nun Abstand haben.

## 0.45
- **Absturz:** `ArrayMesh.AddSurfaceFromArrays` mit kurzlebigen Listen: die Speicherbereinigung konnte das Array während der Übergabe freigeben (nur im Release-Code). Alle Netze laufen jetzt über `Netz.Flaeche`, das die Daten festhält.
- **Bediener** (`Bediener.cs`): Tabelle `bedient` je Fahrzeugmodell mit Kanonieren (Platz gegen den Drehpunkt) und MG-Schützen (Haltung und Griffabstand; der Mann folgt der Waffe). Neuer Sitz `dach`/`turmdach`: Luken-MG mit eigenem Schwenkbereich, schiesst nur bei offener Luke (`World.Bemannt`), im Modell `mgs` mit Kennung `d`. Betrifft Semovente (neu mit Breda-MG, 154 statt 144), Sd.Kfz. 253, M1 Combat Car, M2A4, Stuart, Carrier hinten.
- **KI, Geschütze** (`Sim/AiStellung.cs`): Stellung wird einmal gründlich gewählt (`Schussfeld` als Fächer) und gehalten. Wechsel nur, wenn die Front weitergerückt ist, die Stellung nichts mehr bewirkt oder überrannt würde.
- **KI, Angriff** (`Sim/AiSturm.cs`): Ausgangslinie mit eigenem Platz je Trupp und Flankengruppe, Feuerkampf, Sturm in zwei Staffeln, geordneter Abbruch. Angriff erst bei örtlicher Überlegenheit. Alter Stand als `Ai.V44` (`KI44=DE|PL` im simtest).
- **Niederhalten:** `World.Moral` dämpft neuen Beschuss je Schritt (Schützen 62 %, abnehmend), Erholung schneller, kein Flackern an der Schwelle.
- **Anstriche:** Muster 21, 22, 24 (Sowjetunion) und 25, 26 (USA), Sterne und Turmnummern über `teile.aufmalen`.
- **Sonnenblumen:** drei Stufen je Block von 30 m (`Steppe.cs`), dunkler Bestand unten statt Schattenwurf. Flechtzaun mit weniger Dreiecken.
- **2 gegen 2:** zweiter Gegner gelb, Verbündeter hellgrün, Legende in der Minikarte (`Overlay.Ton2`).
- **Prüfung:** `NUR=bediener` (`ID=`, `BLICK=`, `NAH=`), `NUR=sonne` (Bilder und Zahl der Dreiecke).

## 0.46
- **Keine Schützenlöcher mehr:** Der Befehl «Eingraben» (Taste G) ist weg, die KI gräbt nicht mehr (`World.OrderDig` kehrt im Spiel sofort zurück; nur der 2D-Vergleich nutzt es noch). Gräben, Grabensysteme und Stützpunkte der Pioniere sowie Granattrichter bleiben.
- **Kriegsjahr 1942** (`tools/fahrzeuge/armeen46.py`, **neuer letzter Schritt der Datenkette**, beliebig wiederholbar): `RAUS` nennt alle Einheiten, die 1942 ausscheiden, alle übrigen mit `bis` 1941 laufen bis 1942 weiter. Fehlt `bis`, gilt 1942 (`Core.cs`).
- **Neue Modelle** (`neu42.py`): Panzer III L, IV F2, StuG III F, Marder III, Tiger, T-34/42, KW-1S, T-70, Sherman, Priest, Grant, Crusader III, Churchill III, Semovente 47/32 und 90/53. Dazu dieselben Panzer der Leih-Pacht im eigenen Anstrich (`su_val`, `su_stuart`, `su_lee`, `uk_stuart`, `uk_sherman`, `uk_priest`).
- **Neue Waffen:** 7,5 cm PaK 40, SiS-3 (direkter Schuss), Sechspfünder, Bazooka (Art `AtRifle` mit `hohl`, 95 m/s), MG 42.
- **Aussehen 1942:** britische Panzer in der Wüste Sand mit dunklen Flecken statt Caunter, Amerikaner mit Stahlhelm M1 (Uniformschlüssel mit `!`).
- **Erfunden oder früh:** polnische Verbände 1942 in Schottland, Tiger erst ab Ende August, Sherman und Priest ab Oktober, Semovente 90/53 nie an der Ostfront.

## 0.47
- **Tiger** (`tiger.py`): Neubau nach der frühen Serie 1942, rund 139 000 Dreiecke. Schachtellaufwerk mit fünf Rollenreihen (nur die äusseren mit Bolzen), eigenes Kettenglied Kgs 63/725/130, Feifel-Filter mit Schläuchen, Nebelbecher, Pistolenklappen, angepasster Gepäckkasten, Blende mit Zieloptik, zweikammrige Mündungsbremse.
- **Bedienung auch im Kaufbild:** `UnitsView.Ruhebild` stellt Kanoniere und MG-Schützen aus den Tabellen `bedient` und `decks` in die Bilder der Kaufleiste. Neue offene Fahrzeuge brauchen dort zwingend einen Eintrag.
- **Uniformen:** Panzerjäger und Selbstfahrartillerie in Feldgrau bzw. Dienstuniform (`CrewOf`), nicht in der Panzerkombination. Kaufbilder im Anstrich des ersten Einsatzjahrs.
- **Prüfung:** `NUR=parade` (`ID=`, `AB=`, `NAH=`) zeigt Fahrzeuge mit Besatzung nebeneinander.

## 0.48
- **Nahkampf je Mann** (`Nahkampf.cs`): Alle 0,2 s sucht jeder den nächsten Gegner (Halt 38 m, Gehen 18 m, Laufen 11 m, Flucht 9 m; unter 15 m auch durch Rauch und unentdeckt). Verwundetenbergung, «Feuer halten» und Ducken zählen dann nicht. Mauern, Hecken und fremde Häuser trennen weiterhin.
- **In Deckung nicht festzunageln** (`World.InDeckung`): Unterdrückung höchstens 44, solange die Mehrheit in Deckung liegt und mehr als ein Drittel der Leute steht. Bedienungen ausgenommen.
- **Weiter werfen:** Handgranate 40 m (`WurfHg`), geballte Ladung 22 m (`WurfLadung`). Handflammenwerfer +15 m (40 bis 42 m).
- **Angriffslustiger:** Feuer und Bewegung auch ohne Beschuss, sobald ein Ziel näher als 150 m ist; KI stürmt früher.
- **Bilanz je Kommandeur** (`SideState.Von[k]`): Verluste, Abschüsse, Versorgung; Statistikfenster, Schlussbild und Beobachterleiste mit vier Spalten im 2 gegen 2.
- **KI-Stellungen** (`AiStellung.cs`): `Abseits` wertet Kartenrand und Alleinsein ab, `Hinschauen` dreht stehende Fahrzeuge und Geschütze zum erwarteten Feind; Radfahrzeuge rangieren dafür.
- **Preise:** `PREIS` in `armeen46.py`. Nachschub 1942: DE–UK 1.26, IT–UK 1.75, IT–US 1.55 (noch nicht nachgemessen).
- **Prüfung:** `NAHTEST=it_bers,uk_inf,8`, Zähler `NAH`, `ABSEITS`, `SCHAUT WEG` in simtest; `NUR=nah`; `ZWEI=1 SCHLUSS=1` mit Teil `statistik`.

## 0.49
- **Infanteristen neu** (`Figure.cs`, `Rig.cs`, `figure.gdshader`): kräftigere Glieder und weites Tuch, kürzerer Hals (`Kopfansatz`), Kragen, Taschen und Knöpfe liegen über `Snap` auf dem Stoff. `MeshKit.Verschatten` rechnet Umgebungsschatten ins Netz (Achseln, Schritt, unter Koppel und Helm). Tuch ohne Glanz, mit Falten auch auf Entfernung, Staub, Schlamm und Schweiss je Mann.
- **Haltungen:** Im Anschlag liegt die Wange am Kolben (`Ziel`, `KnieZiel`); neue Haltungen `standb`, `standc`, geduckter Lauf unter Feuer `runG`, Luft holen nach langem Lauf `schnauf`. Rückstoss und Stolpern in `Blick.cs`. Wer den Anschlag ändert, muss `Bediener.GriffVon` nachziehen.
- **Raketen** (`Schweif.cs`, `schweif.gdshader`): durchgehendes Rauchband vom Gestell bis zum Einschlag, 8,5 s sichtbar.
- **Zielwahl** (`World.Lohnt`, `Vorrang`): Geschütze und Panzer schiessen auch auf Panzer, deren Front hält, solange die Seite nachgäbe. Unentdeckte gezogene Pak wartet damit bis 45 % der Reichweite. Pak und Panzerjäger ziehen Fahrzeuge vor, ausser Infanterie steht näher als 55 m.
- **Werte:** Sherman frontal 73 mm, Semovente 75/18 Durchschlag 75 mm. Nachschub DE–UK 1942 1.36.
- **Prüfung:** `PAKTEST=de_pak36,uk_sherman` in simtest; Teil `mannschaft` mit `CLIPS=runG:0.1:0.17,schnauf`.

## 0.50
- **Preise neu** (`tools/fahrzeuge/preise.py`, **neuer letzter Schritt der Datenkette**): vollständige Liste aller Kaufpreise («preis», 3D-Fassung). Fahrzeuge, Geschütze rund 15 bis 20 Prozent, Infanterie rund 8 Prozent billiger. Gleicher Panzer kostet in jedem Land gleich viel, die bessere Ausführung mehr. «cost» gilt nur für den 2D-Prototyp: Die Senkungen aus 0.48 bei 90/53, PaK 40, SiS-3, Sechspfünder und Bazooka standen nur dort und wirkten im Spiel erst ab 0.50.
- Nachschub DE–US 1942 1.60.

## 0.51
- **Geschütze neu** (`Geschuetzbau.cs`): Baukasten für Räder, Rohr, Wiege, Oberlafette, Schild, Holme, Kreuzlafette, Granatwerfer und MG. Masse weiter aus `vehiclegeo.json`, Bauart je Form aus der Tabelle `bau`. Das Rohr gleitet auf der Wiege, das Zweibein der Granatwerfer folgt der Erhöhung und steht immer auf dem Boden. Schilde werden an den Rädern ausgeschnitten. Munition und Hülsen (`Deko`) nur in Feuerstellung (`Beiwerk`).
- **Rechnen im Hintergrund:** `GunModel.Bereit` baut die Netze auf einem Nebenfaden, der Hauptfaden füllt sie nur noch. `MeshKit.Lack` gilt deshalb je Faden. `dust_base` im Fahrzeugshader: Höhe des Teils, damit Rohre nicht wie Räder verstauben.
- **Versorgung für alle gleich:** Anfang 860, 25 je Minute Grundzufluss, 50 je Minute und Ort, 23 Mann je Minute. Die Zuschläge der linken Seite (DE +24 bis +76 %, IT +45 bis +75 %, ohne Fluss etwas weniger) sind gestrichen; `Armies.Supply` und `Dry` gibt es nicht mehr. Unterschiede zwischen den Armeen nur noch über Einheiten, Preise und Zahl der Männer.
- **Preise:** Semovente 75/18 118; Cannone da 90/53 159, Autocannone 90/53 163, Semovente 90/53 179.
- **Katjuscha:** unbegrenzte Munition, 180 s Nachladen je Salve; Anzeige im Einheitenfeld.
- **Prüfung:** `FIG=k` (`ID=`, `ZU=1` für Transport) zeigt Geschütze einzeln von vorn und hinten.

## 0.52
- **Versorgung umgekehrt:** 50 je Minute fest, 25 je Minute und Ort (`Rules.Grundstock`, `JeOrt`, `World.Zufluss`). Wer Orte verliert, fällt weniger schnell zurück. Im 2 gegen 2 zählt ein Ort je Kommandeur weiter 55 %.
- **Preise:** Semovente 75/18 113, Cannone 90/53 154, Autocannone 90/53 158, Semovente 90/53 174.

## 0.53
- **Zugmittel** (`Sim/Zugmittel.cs`): jede Zugmaschine hat eigene Masse für Kupplung und Bug statt eines Pauschalwerts. Neue Zugmaschinen brauchen dort einen Eintrag. Kreuzlafetten hängen an einer Deichsel (0,9 m).
- **Bedienung am Zugmittel:** macht Platz, wenn der Schlepper ansetzt, ein Mann kuppelt neben dem Haken, `World.UmWagen` führt alle um den Wagen herum. Die Anzeige zieht niemanden mehr aus der Ferne an seinen Geschützplatz (nur noch bis 1,1 m).
- **Sitzplätze:** Sitze unter geschlossener Plane gibt es nicht mehr (Breda 41), wer keinen offenen Platz hat, wird nicht gezeichnet. Drehung einer Längsbank nach innen: `+1.571 * s`. C4P sass verkehrt herum.
- **Am Boden bleibt liegen, was am Boden liegt:** Munition und Hülsen (`GunModel.Ablage`), Bodenplatte der Granatwerfer und Dreibein der MG (`GunV.Fuss`) drehen sich nicht mit. Das MG setzt sein Dreibein erst ab 23 Grad Schwenk um.
- **Kotflügel** der erzeugten Lastwagen (`Truck.cs`) enden unter dem Ladeboden.
- **Prüfung:** `ZUGTEST=alle` in simtest misst, wie lange jemand im Zugmittel steht (Soll unter 1 s); `NUR=schlepper` und `NUR=schwenk` (`ID=`); Galerie `FIG=l` zeigt Ladeflächen von oben.

## 0.54
- **Ein- und Aussteigen** (`Sim/Einsteigen.cs`, `Einstieg.cs`, Haltungen `aufsitz`/`absitz` in `Rig.cs`): Jeder Mann geht an die Klappe (Lastwagen, `Heckklappe`) oder an die Bordwand, wartet am Tritt (`Unit.Tritt`) und steigt auf genau den Sitz (`Soldier.Platz`), auf dem er mitfährt. Beim Absitzen springt einer nach dem anderen ab (`ClimbT` beginnt negativ = Wartezeit). `Soldier.Wagen` = Fahrzeug, -1 = eigenes Zugmittel. Solange jemand klettert, steht das Fahrzeug (`HaltUntil`). Wird der Befehl abgebrochen, steigen die Aufgesessenen wieder aus. Abschuss: weiterhin alle sofort draussen.
- **Fusswege um Häuser:** `World.Umweg` sucht über die Hausecken den kürzesten Weg und hält ihn 2,5 s, statt an der Wand abzubiegen. `LooseSlot` rückt die Reihe schon vor dem Haus zusammen. Wandabstand der Männer fest 0,5 m (`Collide`). Entgegenkommende weichen beide nach rechts aus. Messung: `HAUSTEST=30 simtest play 1 10`.
- **Rückwärts:** nur bis 22 m oder auf Befehl, höchstens `RueckMax` = 32 m am Stück, dann wendet der Fahrer. Messung: `FAHRTEST=25`.
- **Haubitzen:** `takt` in den Einheitendaten (Tabelle `TAKT` in `preise.py`) = Schuss je Minute bei unbegrenzter Munition, nur 3D. `rof`/`ammo` gelten weiter für die 2D-Fassung. Messung: `HAUBTEST=id,id`.
- **Lastwagen** (`Lastwagen.cs`): Renault, Bedford, Fiat 626, ZiS-5, GAZ-AA und GMC aus einem Baukasten, Masse in der Tabelle `Arten`; ersetzt die .mdl-Dateien. Hinterkante und Kupplung müssen zu `Zugmittel.Masse` passen. `Zubehoer.cs` schnallt Kanister, Schanzzeug, Planen und Gepäck an die Geländewagen.
- **Glas** erkennt der Fahrzeugshader an der bläulichen Grundfarbe mit Metallanteil: glatt, ohne Blechunruhe.
- **Waffen ohne Bedienung:** verladene Waffen hinterlassen nichts, verwaiste kippen um und verschwinden nach 25 s (gezogene Geschütze 150 s). Auswahlrahmen folgt dem Boden.

## 0.55
- **Karte «Vor Moskau»** (`Sim/Moskau.cs`, `Winter.cs`, Kürzel `-M`, Schauplatz `Moskau`): Waldland westlich von Moskau im Dezember 1941. Knapp 30 % Fichten- und Birkenwald, Strassendörfer aus Blockhäusern mit dem Giebel zum Weg, Kuppelkirchen, zugefrorener Bach und Teiche, Schneewehen (`wehe`, Deckung 0,46), Panzerigel beidseits der Hauptstrasse. Nur 3D.
- **Schnee im Gelände** (`GameMap.Schnee`): abseits von Strasse und Eis Fussvolk 90 %, Ketten 92 %, Räder 78 % des üblichen Tempos, in Dörfern 97 % zu Fuss. Für beide Seiten gleich. Das Eis trägt alles, Brechen gibt es nicht.
- **Darstellung:** globaler Shaderwert `winter` (Häuser, Dächer, Bäume, Dinge, Fahrzeuge, Figuren, Fahrspuren), eigener Boden `winter.gdshader`. Zweigbilder `zweige_winter.bin` aus `tools/pflanzen/winter.py`; reines Blau im Bild = Schnee. Heile Dachfelder tragen eine Schneelage aus Geometrie, zerschossene verlieren sie.
- **Tarnung und Uniformen:** Muster 30 (gekalkt) und 31 (deutsche Panzer und Geschütze 1941, nur fleckig). `Outfit.Kalt` zieht jeder Uniform Winterzeug an; der Zwischenspeicher führt den Winter im Schlüssel (`*`).
- **Leuchtspur:** Eine Spur lebt 0,05 s. Bei unter 20 Bildern je Sekunde oder schnellem Spieltempo war sie vorbei, bevor sie gezeichnet wurde; jetzt ist jede mindestens ein Bild lang zu sehen. Vickers .50 (Mk VI) und Bren (Carrier der Freien Franzosen) waren als Kanone eingestuft und sind jetzt MG. OT-133 dreht ohne Flammziel sein Heck-MG auf Infanterie. Prüfung: `LEUCHTTEST=alle`, `NUR=muendung,spuren` (`STOCK=` Zeit je Bild).
- **Geschütze schweigen nicht mehr:** (1) Ortsgebiet sperrte ab 70 m jede Schusslinie wie eine 9 m hohe Wand (Erbe der 2D-Fassung); in 3D zählen nur noch die einzelnen Häuser, Mauern und Trümmer. (2) Am Geschütz gilt die Höhe von Visier und Rohr statt der Kopfhöhe knieender Männer. (3) Wurde der Abmarsch abgebrochen, während schon Männer auf dem Zugwagen sassen, blieb der Richtschütze dort; jetzt sitzen alle ab, auch von einem zerstörten Zugwagen. Einheitenfeld meldet «keine freie Schusslinie». Prüfung: `FLAKTEST=id|alle`, `STUMM=Gefechte`.

## 0.56

Verbesserungsrunde: KI-Gefechte auf allen vier Karten messen (`UNTAETIG=n`), wer ohne Grund steht, und die gefundenen Ursachen beheben.

- **Turmlose Fahrzeuge** (StuG, Panzerjäger, M3 Lee) richten die Wanne nur noch im Schiesshalt aufs Ziel. Vorher drehten sie mit einem Ziel vor sich trotz Fahrbefehl immer wieder zurück und kamen nicht weg (`WEGTEST`: alle 42 Fälle kommen nun an).
- **Drehen an einem Hindernis:** Stösst die Wanne an, fährt das Kettenfahrzeug ein Stück zurück oder vor und dreht weiter (`ZugBis`, `DrehT`). Vorher blieb es für immer stehen. Radfahrzeuge wenden in Zügen.
- **Rückwärts-Grenze** aus 0.54 mit Hysterese (`RueckAus`), kein Pendeln mehr bei 32 m.
- **Geschütze an fremde Fahrzeuge hängen:** `MoveTowed` warf die Bedienung bei jedem Schritt wieder vom fremden Wagen, sobald das Geschütz ein eigenes Zugmittel hatte. Die KI brach nach 45 s ab. Jetzt zählen nur Männer auf dem eigenen Zug (`Wagen <= 0`). `HAENGTEST=1`: alle 51 Geschütze mit passendem Zugfahrzeug hängen nach 17–19 s.
- **Eigene Zugwagen setzen zurück** (`Tow.Back`, `ZurueckAnsGeschuetz`): Sie parken mit der Nase nach hinten und stossen rückwärts ans Geschütz, statt eine Schleife zu fahren. Pak 36: rollt nach 22 statt 48 s. Mit Begleitwagen (`Second`) gilt weiter der alte Weg.
- **Zugmittel:** Britische und amerikanische Geschütze haben keine Pferde mehr, ebenso ZiS-2, ZiS-3 und Breda 20 mm. In Nordafrika zieht jede Armee mit Motor (`Zugmittel.Motor`). Die 15,2-cm-Haubitze der Briten hängt am Quad, weil ein AEC Matador als Modell fehlt.
- **Begleitwagen** eines zerstörten Geschützes blieben als Geisterwagen auf dem Feld stehen; sie verschwinden nun mit dem Zugwagen (`UnitsView`).

## 0.57

- **Abzug** (`Sim/Abzug.cs`): Zugwagen, Gespanne und Begleitwagen ohne Geschütz verschwinden nicht mehr. Sie warten 2–5 s, wenden und fahren zum eigenen Kartenrand und darüber hinaus. Das gilt, wenn das Geschütz ausfällt, wenn nur der Zugwagen zerstört wird (der Begleitwagen fährt allein ab) und wenn das Geschütz an ein fremdes Fahrzeug gehängt wird. Sie stehen in `World.Abzug`, nicht in `Units`: nicht wählbar, kein Ziel der Gegner, aber durch Treffer zerstörbar. Prüfung: `ABZUGTEST=1` (96 von 96 kommen vom Feld), im Bild `--teil=abzug`.
- Nach dem Abladen von einem fremden Fahrzeug steht das eigene Zugmittel wie bisher sofort wieder hinter dem Geschütz.

## 0.58

Grafikfehler auf der Karte «Vor Moskau», von Roy gemeldet.

- **Blockhäuser** (`Walls.cs`): An den Ecken endeten Längs- und Giebelwand stumpf nebeneinander, dazwischen blieb ein heller Spalt. Die Giebelbalken greifen nun in die Längswand, und beide Wände stossen als Rundhölzer mit Hirnholz über die Ecke vor. Die Giebelbretter sind schräg nach der Dachlinie gesägt statt treppenförmig (`Giebelbrett`). Gilt für alle Karten.
- **Weisse Winteruniformen:** Ab 60 m zeichnete die Fernstufe jede Spielart (`#1`, `#4` …) als Grunduniform. Im Winter entscheidet aber die Spielart über Weiss oder Tuch. `Outfit.Winter` behält sie nun auf jede Entfernung (`UnitsView.Fig_`, `ManRig.Warm`).
- **Planen und Verdecke:** Die Unterseite zeigte wie die Oberseite nach aussen und war von innen unsichtbar, darum sah man durch das Dach. `netz.skin(innen=True)` dreht sie um, `netz.stirn` schliesst die Enden genau am Rand. Sd.Kfz. 8 hat ein neues Verdeck mit Bügeln, Rückwand und Fenster; T-20 ein volles Sonnendach statt eines schmalen Streifens; STZ-5 und C7P ohne Spalt an der Stirnseite.
- Prüfbilder: `NUR=winter BILD=ecke,zoom,plane` (`VOLL=1` mit aufgesessener Gruppe), Galerie `EINZEL=id,id`.

## 0.59: Flugzeuge

- Kauf in eigener Gattung «luft», Flugplatz ausserhalb der Karte, höchstens 4 je Kommandeur. Je Armee und Jahr ein Erdkämpfer und ein Jäger (`Sim/Luftmuster.cs`). Abschaltbar im Menü (`MapOptions.Luft`).
- Einsatz (`Sim/Luft.cs`): Ziel anklicken, Anflug, Angriff (Sturz, Tief oder Bordwaffen), Rückflug, danach `Pause` Sekunden Beladen. Jäger steigen bei gemeldeten Feindflugzeugen selbst auf (`Abfangen`) oder fliegen auf Befehl Tiefangriffe. Flak (2 cm bis 8,8 cm) und Heckschützen schiessen zurück. Abgeschossene Maschinen sind weg und fallen als Wrack auf die Karte.
- KI: `Sim/AiLuft.cs`, erster Kauf nach 2½ bis 7 Minuten, danach etwa eines je 5 Minuten.
- Bild: `LuftModell.cs` (Netze aus Masstabellen, keine fremden Modelle), `LuftBild.cs`, `LuftLeiste.cs`. Kamera fliegt mit über `RtsCamera.Frei`. `Weite.cs` zeichnet Land bis zum Horizont, damit aus der Luft kein Kartenrand ins Leere zeigt.
- Stichprobe (8 KI-Gefechte je mit und ohne Flugzeuge, gleiche Karten): gleiche Sieger in 6 von 8 Fällen, in 2 Fällen ging das Gefecht mit Flugzeugen über die volle Zeit statt vorzeitig verloren. Ein Erdkämpfer bringt je Einsatz auf ein gutes Ziel rund 20 bis 35 Punkte.
- Nebenbei behoben: Zielmarken (Feuerauftrag, Bauplatz, Stützpunkt, Aufstellungskreis) wurden nach dem Zeichnen gesetzt und erschienen nie; Absturz des Bildaufbaus, wenn ein Munitionsschütze seinen Posten verlor.

## 0.60: schwere Bomber, CR.42, Ziele verfolgen

- Jede Armee hat in jedem Jahr einen Jäger, ein Schlachtflugzeug und einen Bomber (`LuftArt.Teppich`): He 111, SM.79, Łoś (1939), Wellington (Polen ab 1940, Grossbritannien), LeO 451, SB-2 (bis 1940), Il-4 (ab 1941), B-25. Die B-25 steht auch vor 1941 bereit, obwohl sie da noch nicht im Dienst war.
- Teppich (`World.Teppich`): gerader Anflug in 620 m Höhe auf einer Linie von der eigenen Seite her, Bomben in gleichen Abständen, 100 bis 165 m lang. Richtung mit der Maus ziehen. Vom Befehl bis zum ersten Abwurf 10 bis 12 s, letzter Einschlag nach 22 bis 24 s, danach 4 min Pause.
- Schlachtflieger, Stukas und Jäger verfolgen eine angeklickte feindliche Einheit mit Vorhalt, solange sie gesehen wird (`World.Nachfuehren`). Gegen einen fahrenden Panzer sinkt der Abstand des nächsten Einschlags von rund 50 auf 6 bis 9 m.
- Italien ab 1941 zusätzlich Fiat CR.42 AS. Preise: Ba.65 70, Hurricane B 95, P-40 B 105, CR.42 80.
- KI kauft Bomber ab 10 min, sucht die lohnendste von acht Richtungen und hält Abstand zu eigenen Truppen.
- Prüfungen: `BOMBTEST=n`, `LAGETEST=1`, `FOLGTEST=1`, `ABWURF=1` in tools/simtest; Bilder `--teil=bomber`.

## 0.61: Zugwagen als eigene Einheit

- Jedes gezogene Geschütz des Spielers kommt mit einem eigenen Zugwagen oder Gespann, den man anklicken und fahren kann (`Sim/Wagen.cs`). Preis und Armeelimit bleiben gleich, der Wagen zählt nicht mit. Umsetzung als Hülle über dem vorhandenen `Tow`, nicht über `OrderMount`: so bleiben Aufprotzen, Deichsel und Pferde unverändert.
- Rechtsklick mit dem Wagen auf ein Geschütz hängt an, `U` hängt an oder ab. Fährt der Wagen, bleibt das Geschütz am Haken (`Unit.BleibtAn`); ein Marschbefehl ans Geschütz selbst holt den Wagen wie bisher und protzt am Ziel ab.
- Verliert der Spieler das Geschütz, bleibt der Wagen stehen und kann ein Geschütz ohne Wagen übernehmen, bis zur zulässigen Last (`Tow.Kann`). Wird ein Geschütz an ein anderes Fahrzeug gehängt, bleibt sein Wagen frei zurück.
- KI: unverändert automatisch; ein Geschütz ohne Zugmittel übernimmt neu einen herrenlosen Wagen im Umkreis von 220 m.
- Wagen besetzen keine Orte. Sicht und gezielter Beschuss kamen mit 0.62 dazu (siehe unten).
- Flugzeuge: CR.42 und Ba.65 gleich schnell; Waffenangaben «Heck-MG» und «Abwehr-MG». Prüfung: `WAGENTEST=1`, Bilder `--teil=wagen`.

## 0.62: Zugwagen sehen begrenzt und sind Ziele

Auf Roys Wunsch sind Zugwagen und Gespanne auf beiden Seiten gewöhnliche Einheiten.

- **Sicht:** Lastwagen 220, Gespann 180 (Nennwert). Gemessen: Schützengruppe auf 60 m sicher, auf 90 m meist, auf 120 m selten, ab 150 m nicht.
- **Aufklärung:** Wagen werden gesehen wie andere Fahrzeuge. Hängt der Wagen am Geschütz, sind beide gemeinsam sichtbar.
- **Beschuss:** von selbst und per Rechtsklick. Infanterie und Geschütze gehen vor; ein abgestellter Wagen ist wenig wert, ein ziehender mehr (`WagenWert`). Panzerabwehr nimmt Wagen nur ohne besseres Ziel.
- **Reaktion:** KI-Wagen fahren rund 85 m vom Schützen weg. Beim Spieler kommt höchstens alle 20 s «… wird beschossen».
- **Haltbarkeit:** Kugel 2,2, Granate 45 von 100.
- **Behobener Fehler aus 0.61:** Geschosse prüften den Wagen nur, wenn sein Geschütz nahe an der Flugbahn stand. Ein weggefahrener Wagen war dadurch unverwundbar (`Trace` in Ballistics.cs).
- **Tests:** `ZIELTEST=1`, `FLUCHT=1`, `WAGENTEST=1` mit `play 1 1`; Bilder mit SelfTest `wagenziel` und `wagen`.

### Erledigt in 0.61: Zugmittel als eigene Einheiten (ursprünglicher Plan)

- Geschütz und Zugwagen kommen zusammen und angehängt; der Wagen ist danach frei steuerbar. Ersetzt `Unit.Tow` durch das vorhandene Transportsystem (`OrderMount`, `Stow`), auch für Pferdegespanne.
- Vorschlag Claude, von Roy noch nicht entschieden: Gesamtpreis bleibt gleich, Wagen zählt nicht zum Armeelimit; ein weiter Marschbefehl ans Geschütz holt den Wagen weiterhin automatisch; nach Verlust des Geschützes bleibt der Wagen beim Spieler (`Abzug.cs` entfällt dann).
- Aufwand geschätzt 1½–2 Stunden, am meisten für KI (holen, abstellen, neu zuteilen) und Tests. Am besten vor der Stadtkarte.
