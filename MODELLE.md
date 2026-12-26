> **Stand 0.34:** Die neun Modelle V3 aus dem Fahrzeugarchiv sind eingebaut (Achsen dort: +Z vorn, Knoten `Hull`, `Turret`, `Gun`, `Muzzle`). `tools/fahrzeuge/glb.py` liest sie direkt; dieses Format ist also auch in Ordnung.
> Neue oder bessere GLB-Dateien nach `tools/fahrzeuge/glb/<id>.glb` legen und `neun.py` erweitern. Räder und Kettenglieder als getrennte, nicht verschmolzene Körper lassen, dann drehen sie sich im Spiel.

# Fahrzeugmodelle für «Nationen und Krieg»

Vorgabe für gelieferte 3D-Modelle (z. B. von ChatGPT), damit sie sich ohne Nacharbeit einbauen lassen.

**Format:** eine `.glb`-Datei je Fahrzeug (glTF 2.0, binär). Dateiname = Kennung aus der Tabelle.

**Massstab und Lage:** 1 Einheit = 1 m, Originalmasse. Y zeigt nach oben, das Fahrzeug fährt nach +X. Nullpunkt in der Fahrzeugmitte auf Bodenhöhe (Unterkante Kette bzw. Rad = 0).

**Einzelne Objekte, damit sich Teile bewegen können:**

| Objekt | Inhalt | Ursprung (Drehpunkt) |
|---|---|---|
| `Wanne` | Wanne, Aufbau, Kotflügel, Anbauteile | Nullpunkt |
| `Turm` | Turm samt Kuppel | Mitte des Drehkranzes |
| `Rohr` | Kanone und Koaxial-MG, Kind von `Turm` | Schildzapfen (Höhenrichtachse) |
| `Rad_L1`, `Rad_L2` … `Rad_R1` … | jedes Lauf-, Trieb- und Leitrad, von vorn nummeriert | Radnabe |
| `Kette_L`, `Kette_R` | Kettenband, Textur läuft längs | Nullpunkt |
| `Luke` | Kommandantenluke, falls beweglich | Scharnier |

Fahrzeuge ohne Drehturm (TKS, TKS 20 mm): kein `Turm`, `Rohr` direkt unter `Wanne`.

**Umfang:** 15 000 bis 40 000 Dreiecke, dazu möglichst eine grobe Fassung mit 2 000 bis 4 000 (`kennung_fern.glb`).

**Material:** höchstens zwei Materialien, Texturen 2048 × 2048 (Farbe, Normalen, Rauheit/Metall), eingebettet. Einfarbiger Anstrich ohne Tarnmuster, ohne Hoheitszeichen (die setzt das Spiel).

| Kennung | Fahrzeug | Länge × Breite × Höhe |
|---|---|---|
| `de_pz1` | Panzer I Ausf. B | 4,42 × 2,06 × 1,72 m |
| `de_pz2` | Panzer II Ausf. C | 4,81 × 2,22 × 1,99 m |
| `de_pz38t` | Panzer 38(t) Ausf. A | 4,61 × 2,14 × 2,40 m |
| `de_pz4` | Panzer IV Ausf. B | 5,92 × 2,83 × 2,68 m |
| `de_sdkfz222` | Sd.Kfz. 222 | 4,80 × 1,95 × 2,00 m |
| `de_krad` | Krad mit Beiwagen | 2,40 × 1,73 × 1,00 m |
| `de_lkw` | Opel Blitz 3 t | 6,02 × 2,27 × 2,18 m |
| `pl_tks` | TKS mit MG | 2,58 × 1,78 × 1,33 m |
| `pl_tks20` | TKS mit 20-mm-Kanone | 2,58 × 1,78 × 1,33 m |
| `pl_7tp` | 7TP, ein Turm | 4,60 × 2,40 × 2,30 m |
| `pl_wz34` | Samochód pancerny wz. 34 | 3,62 × 1,91 × 2,22 m |
| `pl_lkw` | Polski Fiat 621 | 5,80 × 2,10 × 2,60 m |

Die Masse sind Richtwerte aus gängigen Angaben; bei Abweichungen gilt die bessere Quelle.
