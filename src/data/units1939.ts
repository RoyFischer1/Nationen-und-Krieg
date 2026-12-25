// Einheiten für den Modus "Zweiter Weltkrieg", Szenario Polenfeldzug September 1939.
//
// Die Werte sind an historische Daten angelehnt (Panzerung in mm, Durchschlag auf
// kurze Distanz in mm), Reichweiten und Geschwindigkeiten sind aber für die
// Kartengrösse von 3,2 x 2 km gestaucht. Massgeblich ist das Verhältnis der Einheiten
// zueinander, nicht der Absolutwert.

import type { UnitDef, Weapon } from "./types";

// ---------------------------------------------------------------- Waffen

const kar98k: Weapon = { name: "Kar98k", range: 450, rof: 14, acc: 0.35, he: 0.3, ap: 0, dmg: 0, supp: 4, squad: true };
const mg34: Weapon = { name: "MG 34", range: 600, rof: 30, acc: 0.3, he: 0.22, ap: 8, dmg: 1, supp: 7 };
const mg34s: Weapon = { name: "MG 34 (Lafette)", range: 900, rof: 36, acc: 0.34, he: 0.28, ap: 8, dmg: 1, supp: 10 };
const mg13: Weapon = { name: "2 × MG 13", range: 550, rof: 32, acc: 0.3, he: 0.22, ap: 8, dmg: 1, supp: 7 };
const kwk30: Weapon = { name: "2 cm KwK 30", range: 750, rof: 24, acc: 0.38, he: 0.45, ap: 20, dmg: 2, supp: 8, aoe: 4 };
const kwk38t: Weapon = { name: "3,7 cm KwK 38(t)", range: 850, rof: 12, acc: 0.48, he: 0.5, ap: 40, dmg: 4, supp: 10, aoe: 5 };
const kwk37: Weapon = { name: "7,5 cm KwK 37 L/24", range: 900, rof: 9, acc: 0.42, he: 2.0, ap: 35, dmg: 6, supp: 28, aoe: 10 };
const pak36: Weapon = { name: "3,7 cm PaK 36", range: 850, rof: 14, acc: 0.55, he: 0.35, ap: 38, dmg: 4, supp: 8, aoe: 4 };
const flamm: Weapon = { name: "Flammenwerfer 35", range: 45, rof: 10, acc: 0.8, he: 2.2, ap: 6, dmg: 2, supp: 35 };
const ladung: Weapon = { name: "Geballte Ladung", range: 30, rof: 3, acc: 0.6, he: 1.0, ap: 60, dmg: 6, supp: 20 };
const gw34: Weapon = { name: "8 cm GrW 34", range: 1900, minRange: 100, rof: 12, acc: 1, he: 1.4, ap: 12, dmg: 2, supp: 26, aoe: 14, indirect: true, ammo: 60 };
const lefh18: Weapon = { name: "10,5 cm leFH 18", range: 3000, minRange: 300, rof: 6, acc: 1, he: 3.5, ap: 25, dmg: 5, supp: 50, aoe: 28, indirect: true, ammo: 30 };

const wz98: Weapon = { name: "Kb wz. 98a", range: 450, rof: 22, acc: 0.33, he: 0.3, ap: 0, dmg: 0, supp: 4, squad: true };
const wz29: Weapon = { name: "Kbk wz. 29", range: 400, rof: 14, acc: 0.33, he: 0.3, ap: 0, dmg: 0, supp: 4, squad: true };
const rkm28: Weapon = { name: "rkm wz. 28", range: 600, rof: 22, acc: 0.3, he: 0.22, ap: 8, dmg: 1, supp: 6 };
const ckm30: Weapon = { name: "ckm wz. 30", range: 900, rof: 34, acc: 0.34, he: 0.28, ap: 8, dmg: 1, supp: 10 };
const ckm25: Weapon = { name: "ckm wz. 25", range: 600, rof: 26, acc: 0.3, he: 0.22, ap: 8, dmg: 1, supp: 7 };
const nkm38: Weapon = { name: "nkm 20 mm wz. 38 FK", range: 750, rof: 24, acc: 0.38, he: 0.4, ap: 25, dmg: 2, supp: 8, aoe: 4 };
const bofors: Weapon = { name: "37 mm wz. 36 Bofors", range: 900, rof: 14, acc: 0.55, he: 0.35, ap: 42, dmg: 4, supp: 8, aoe: 4 };
const bofors7tp: Weapon = { name: "37 mm wz. 37", range: 850, rof: 12, acc: 0.5, he: 0.35, ap: 42, dmg: 4, supp: 8, aoe: 4 };
const ur: Weapon = { name: "Kb ppanc wz. 35 «Ur»", range: 400, rof: 8, acc: 0.5, he: 0.1, ap: 28, dmg: 2, supp: 3 };
const granaty: Weapon = { name: "Handgranaten wz. 33", range: 35, rof: 8, acc: 0.6, he: 1.0, ap: 10, dmg: 1, supp: 18, aoe: 6 };
const wiazka: Weapon = { name: "Gestreckte Ladung", range: 30, rof: 3, acc: 0.6, he: 1.0, ap: 55, dmg: 6, supp: 20 };
const mozdz: Weapon = { name: "81 mm moźdz. wz. 31", range: 1800, minRange: 100, rof: 12, acc: 1, he: 1.4, ap: 12, dmg: 2, supp: 26, aoe: 14, indirect: true, ammo: 60 };
const a75: Weapon = { name: "75 mm armata wz. 1897", range: 2800, minRange: 250, rof: 12, acc: 1, he: 2.2, ap: 18, dmg: 3, supp: 38, aoe: 20, indirect: true, ammo: 40 };
const h100: Weapon = { name: "100 mm haubica wz. 1914/19", range: 3000, minRange: 300, rof: 6, acc: 1, he: 3.6, ap: 25, dmg: 5, supp: 50, aoe: 28, indirect: true, ammo: 30 };

const SOFT = { front: 0, side: 0, top: 0 };

// ---------------------------------------------------------------- Deutsches Reich

export const GERMAN_1939: UnitDef[] = [
  {
    id: "de_schuetzen", nation: "DE", epoch: "WW2", name: "Schützengruppe", short: "Schützen",
    category: "inf", fn: "UCI---", echelon: "-B", cost: 30, strength: 10, armor: SOFT,
    mobility: "foot", speed: 2.4, vision: 550, stealth: 0.6, setup: 0, weapons: [kar98k, mg34], look: { kind: "inf" },
    note: "10 Mann mit Karabiner 98k, das MG 34 war das Rückgrat der Gruppe. Die Taktik baute ganz auf das Maschinengewehr.",
  },
  {
    id: "de_pioniere", nation: "DE", epoch: "WW2", name: "Pioniergruppe", short: "Pioniere",
    category: "inf", fn: "UCE---", echelon: "-B", cost: 50, strength: 9, armor: SOFT,
    mobility: "foot", speed: 2.4, vision: 500, stealth: 0.6, setup: 0, weapons: [kar98k, flamm, ladung], look: { kind: "inf" },
    note: "Sturmpioniere mit Flammenwerfer 35 und geballten Ladungen, gedacht zum Aufbrechen von Bunkern und Ortschaften.",
  },
  {
    id: "de_krad", nation: "DE", epoch: "WW2", name: "Kradschützengruppe", short: "Kradschützen",
    category: "recon", fn: "UCR---", echelon: "-B", cost: 40, strength: 7, armor: SOFT,
    mobility: "wheel", speed: 9, vision: 800, stealth: 0.65, setup: 0, weapons: [kar98k, mg34], look: { kind: "moto" },
    note: "Motorradschützen der Aufklärungsabteilungen. Schnell auf der Strasse, abseits davon langsam.",
  },
  {
    id: "de_smg", nation: "DE", epoch: "WW2", name: "sMG-Trupp", short: "sMG 34",
    category: "sup", fn: "UCI---", echelon: "-A", cost: 35, strength: 6, armor: SOFT,
    mobility: "foot", speed: 2, vision: 550, stealth: 0.55, setup: 4, weapons: [mg34s], look: { kind: "mg" },
    note: "Schweres Maschinengewehr auf der Lafette 34 mit Zielfernrohr, wirksam bis weit über 1000 m.",
  },
  {
    id: "de_grw34", nation: "DE", epoch: "WW2", name: "8 cm Granatwerfer 34", short: "GrW 34",
    category: "sup", fn: "UCFM--", echelon: "-A", cost: 45, strength: 5, armor: SOFT,
    mobility: "foot", speed: 1.9, vision: 400, stealth: 0.55, setup: 6, weapons: [gw34], look: { kind: "mortar" },
    note: "Der Standardmörser der Infanteriebataillone. Steilfeuer, braucht Sicht durch eine andere Einheit.",
  },
  {
    id: "de_pak36", nation: "DE", epoch: "WW2", name: "3,7 cm PaK 36", short: "PaK 36",
    category: "at", fn: "UCAA--", echelon: "-A", cost: 45, strength: 5, armor: SOFT,
    mobility: "towed", speed: 7, vision: 600, stealth: 0.45, setup: 8, weapons: [pak36], look: { kind: "atgun", barrel: 1.7, bore: 0.12 },
    note: "1939 die Standard-Panzerabwehrkanone. Gegen polnische Panzer völlig ausreichend, klein und leicht zu tarnen.",
  },
  {
    id: "de_sdkfz222", nation: "DE", epoch: "WW2", name: "Sd.Kfz. 222", short: "Sd.Kfz. 222",
    category: "recon", fn: "UCR---", echelon: "-A", cost: 45, strength: 6, armor: { front: 8, side: 5, top: 5 },
    mobility: "wheel", speed: 10, vision: 900, stealth: 0.75, setup: 0, weapons: [kwk30, mg34], look: { kind: "car", len: 4.8, wid: 1.95, turret: 0.75, barrel: 1.0, bore: 0.1 },
    note: "Leichter Panzerspähwagen mit 2-cm-Kanone. Gute Optik, aber nur gegen Gewehrfeuer geschützt.",
  },
  {
    id: "de_pz1", nation: "DE", epoch: "WW2", name: "Panzer I Ausf. B", short: "Pz I",
    category: "tank", fn: "UCA---", echelon: "-A", cost: 40, strength: 8, armor: { front: 13, side: 13, top: 8 },
    mobility: "track", speed: 6.5, vision: 600, stealth: 0.85, setup: 0, weapons: [mg13], look: { kind: "tank", len: 4.42, wid: 2.06, turret: 0.7, barrel: 0.5, bore: 0.08 },
    note: "Eigentlich ein Ausbildungspanzer, 1939 aber zahlenmässig der häufigste deutsche Panzer. Nur zwei MG.",
  },
  {
    id: "de_pz2", nation: "DE", epoch: "WW2", name: "Panzer II Ausf. C", short: "Pz II",
    category: "tank", fn: "UCA---", echelon: "-A", cost: 60, strength: 9, armor: { front: 15, side: 15, top: 10 },
    mobility: "track", speed: 7, vision: 600, stealth: 0.85, setup: 0, weapons: [kwk30, mg34], look: { kind: "tank", len: 4.81, wid: 2.22, turret: 0.8, barrel: 1.3, bore: 0.1 },
    note: "2-cm-Kanone und MG. Gegen TKS und 7TP brauchbar, gegen die polnische 37-mm-Bofors zu schwach gepanzert.",
  },
  {
    id: "de_pz38t", nation: "DE", epoch: "WW2", name: "Panzer 38(t) Ausf. A", short: "Pz 38(t)",
    category: "tank", fn: "UCA---", echelon: "-A", cost: 90, strength: 10, armor: { front: 25, side: 15, top: 10 },
    mobility: "track", speed: 7, vision: 600, stealth: 0.85, setup: 0, weapons: [kwk38t, mg34], look: { kind: "tank", len: 4.61, wid: 2.14, turret: 0.85, barrel: 1.6, bore: 0.12 },
    note: "Tschechische Konstruktion, 1939 in der 3. leichten Division. Zuverlässig, mit guter 3,7-cm-Kanone.",
  },
  {
    id: "de_pz4", nation: "DE", epoch: "WW2", name: "Panzer IV Ausf. B", short: "Pz IV",
    category: "tank", fn: "UCA---", echelon: "-A", cost: 110, strength: 12, armor: { front: 30, side: 15, top: 10 },
    mobility: "track", speed: 6.2, vision: 600, stealth: 0.9, setup: 0, weapons: [kwk37, mg34], look: { kind: "tank", len: 5.92, wid: 2.83, turret: 1.1, barrel: 1.5, bore: 0.22 },
    note: "Unterstützungspanzer mit kurzer 7,5-cm-Kanone, gebaut für Sprenggranaten gegen Stellungen, nicht gegen Panzer.",
  },
  {
    id: "de_lefh18", nation: "DE", epoch: "WW2", name: "10,5 cm leFH 18", short: "leFH 18",
    category: "art", fn: "UCF---", echelon: "-A", cost: 90, strength: 6, armor: SOFT,
    mobility: "towed", speed: 2.6, vision: 400, stealth: 0.8, setup: 20, weapons: [lefh18], look: { kind: "howitzer", barrel: 2.8, bore: 0.2 },
    note: "Die Standard-Feldhaubitze der Divisionsartillerie, meist noch von Pferden gezogen. Begrenzte Munition.",
  },
];

// ---------------------------------------------------------------- Republik Polen

export const POLISH_1939: UnitDef[] = [
  {
    id: "pl_druzyna", nation: "PL", epoch: "WW2", name: "Drużyna strzelecka", short: "Strzelcy",
    category: "inf", fn: "UCI---", echelon: "-B", cost: 30, strength: 18, armor: SOFT,
    mobility: "foot", speed: 2.3, vision: 550, stealth: 0.6, setup: 0, weapons: [wz98, rkm28], look: { kind: "inf" },
    note: "Die polnische Schützengruppe war mit rund 18 Mann fast doppelt so gross wie die deutsche, hatte aber nur ein leichtes MG (wz. 28, abgeleitet vom BAR).",
  },
  {
    id: "pl_saperzy", nation: "PL", epoch: "WW2", name: "Drużyna saperów", short: "Saperzy",
    category: "inf", fn: "UCE---", echelon: "-B", cost: 45, strength: 12, armor: SOFT,
    mobility: "foot", speed: 2.3, vision: 500, stealth: 0.6, setup: 0, weapons: [wz98, granaty, wiazka], look: { kind: "inf" },
    note: "Pioniere mit Handgranaten und gestreckten Ladungen, im Nahkampf auch gegen Panzer einsetzbar.",
  },
  {
    id: "pl_ulani", nation: "PL", epoch: "WW2", name: "Pluton ułanów", short: "Ułani",
    category: "recon", fn: "UCRH--", echelon: "-D", cost: 40, strength: 14, armor: SOFT,
    mobility: "horse", speed: 4.5, vision: 700, stealth: 0.7, setup: 3, weapons: [wz29, rkm28], look: { kind: "horse" },
    note: "Die Kavallerie ritt zum Gefecht und kämpfte abgesessen wie Infanterie. Angriffe mit Lanzen auf Panzer sind ein Propagandamythos.",
  },
  {
    id: "pl_ckm", nation: "PL", epoch: "WW2", name: "Ckm wz. 30", short: "ckm wz. 30",
    category: "sup", fn: "UCI---", echelon: "-A", cost: 30, strength: 6, armor: SOFT,
    mobility: "foot", speed: 2, vision: 550, stealth: 0.55, setup: 4, weapons: [ckm30], look: { kind: "mg" },
    note: "Schweres MG, eine polnische Weiterentwicklung des Browning M1917, wassergekühlt und sehr ausdauernd.",
  },
  {
    id: "pl_ur", nation: "PL", epoch: "WW2", name: "Kb ppanc wz. 35 «Ur»", short: "Ur",
    category: "at", fn: "UCAA--", echelon: "-A", cost: 25, strength: 2, armor: SOFT,
    mobility: "foot", speed: 2.3, vision: 500, stealth: 0.4, setup: 1, weapons: [ur], look: { kind: "atrifle" },
    note: "Panzerbüchse, bis Kriegsbeginn so geheim, dass kaum ein Soldat daran ausgebildet war. Durchschlägt alle leichten deutschen Panzer auf kurze Distanz.",
  },
  {
    id: "pl_mozdz", nation: "PL", epoch: "WW2", name: "81 mm moździerz wz. 31", short: "Moździerz",
    category: "sup", fn: "UCFM--", echelon: "-A", cost: 40, strength: 5, armor: SOFT,
    mobility: "foot", speed: 1.8, vision: 400, stealth: 0.55, setup: 6, weapons: [mozdz], look: { kind: "mortar" },
    note: "Lizenzbau des französischen Brandt-Mörsers. Steilfeuer, braucht Sicht durch eine andere Einheit.",
  },
  {
    id: "pl_bofors", nation: "PL", epoch: "WW2", name: "37 mm armata ppanc wz. 36", short: "Bofors 37",
    category: "at", fn: "UCAA--", echelon: "-A", cost: 40, strength: 5, armor: SOFT,
    mobility: "towed", speed: 3, vision: 600, stealth: 0.45, setup: 8, weapons: [bofors], look: { kind: "atgun", barrel: 1.8, bore: 0.12 },
    note: "Die schwedische Bofors-Kanone, in Polen in Lizenz gebaut. Eine der besten Panzerabwehrwaffen von 1939, durchschlägt jeden deutschen Panzer.",
  },
  {
    id: "pl_wz34", nation: "PL", epoch: "WW2", name: "Samochód pancerny wz. 34", short: "wz. 34",
    category: "recon", fn: "UCR---", echelon: "-A", cost: 30, strength: 6, armor: { front: 8, side: 6, top: 5 },
    mobility: "wheel", speed: 8, vision: 850, stealth: 0.75, setup: 0, weapons: [ckm25], look: { kind: "car", len: 3.6, wid: 1.9, turret: 0.6, barrel: 0.5, bore: 0.08 },
    note: "Leichter Panzerwagen der Kavalleriebrigaden, technisch veraltet, aber nützlich zur Aufklärung.",
  },
  {
    id: "pl_tks", nation: "PL", epoch: "WW2", name: "TKS", short: "TKS",
    category: "tank", fn: "UCA---", echelon: "-A", cost: 25, strength: 6, armor: { front: 10, side: 8, top: 5 },
    mobility: "track", speed: 7.5, vision: 550, stealth: 0.6, setup: 0, weapons: [ckm25], look: { kind: "tankette", len: 2.58, wid: 1.78, barrel: 0.4, bore: 0.07 },
    note: "Tankette mit nur einem MG und zwei Mann Besatzung. Sehr niedrig und darum schwer zu entdecken.",
  },
  {
    id: "pl_tks20", nation: "PL", epoch: "WW2", name: "TKS z nkm 20 mm", short: "TKS 20mm",
    category: "tank", fn: "UCA---", echelon: "-A", cost: 50, strength: 6, armor: { front: 10, side: 8, top: 5 },
    mobility: "track", speed: 7.5, vision: 550, stealth: 0.6, setup: 0, weapons: [nkm38], look: { kind: "tankette", len: 2.58, wid: 1.78, barrel: 1.3, bore: 0.1 },
    note: "Nur rund zwei Dutzend TKS wurden 1939 noch mit der 20-mm-Kanone umgerüstet. Sie konnten Panzer I und II ausschalten.",
  },
  {
    id: "pl_7tp", nation: "PL", epoch: "WW2", name: "7TP", short: "7TP",
    category: "tank", fn: "UCA---", echelon: "-A", cost: 85, strength: 10, armor: { front: 17, side: 13, top: 10 },
    mobility: "track", speed: 6, vision: 600, stealth: 0.85, setup: 0, weapons: [bofors7tp, ckm25], look: { kind: "tank", len: 4.56, wid: 2.43, turret: 0.9, barrel: 1.6, bore: 0.12 },
    note: "Polnische Weiterentwicklung des Vickers 6-ton mit 37-mm-Bofors-Kanone. Den Panzern I und II überlegen, aber nur rund 130 Stück.",
  },
  {
    id: "pl_75", nation: "PL", epoch: "WW2", name: "75 mm armata wz. 1897", short: "75 mm",
    category: "art", fn: "UCF---", echelon: "-A", cost: 70, strength: 6, armor: SOFT,
    mobility: "towed", speed: 2.8, vision: 400, stealth: 0.8, setup: 15, weapons: [a75], look: { kind: "fieldgun", barrel: 2.6, bore: 0.15 },
    note: "Die französische «Soixante-quinze» aus dem Ersten Weltkrieg, schnellfeuernd, aber mit leichter Granate.",
  },
  {
    id: "pl_100", nation: "PL", epoch: "WW2", name: "100 mm haubica wz. 1914/19", short: "100 mm",
    category: "art", fn: "UCF---", echelon: "-A", cost: 85, strength: 6, armor: SOFT,
    mobility: "towed", speed: 2.5, vision: 400, stealth: 0.8, setup: 20, weapons: [h100], look: { kind: "howitzer", barrel: 2.4, bore: 0.2 },
    note: "Österreichische Skoda-Haubitze, die Polen nach 1918 übernahm und weiterbaute.",
  },
];

// ---------------------------------------------------------------- Nachschub (nicht kaufbar)

export const LORRIES: UnitDef[] = [
  {
    id: "de_lkw", nation: "DE", epoch: "WW2", name: "Opel Blitz 3 t", short: "Lkw", category: "log", fn: "UUS---", echelon: "-A",
    cost: 0, strength: 4, armor: { front: 1, side: 1, top: 1 }, mobility: "wheel", speed: 10, vision: 300, stealth: 0.9, setup: 0,
    weapons: [{ name: "keine", range: 1, rof: 0.01, acc: 0, he: 0, ap: 0, dmg: 0, supp: 0 }], look: { kind: "truck", len: 6.0, wid: 2.3 },
    note: "Nachschublastwagen. Fährt Munition und Material vom Hauptquartier zu den Stützpunkten.",
  },
  {
    id: "pl_lkw", nation: "PL", epoch: "WW2", name: "Polski Fiat 621", short: "Lkw", category: "log", fn: "UUS---", echelon: "-A",
    cost: 0, strength: 4, armor: { front: 1, side: 1, top: 1 }, mobility: "wheel", speed: 9, vision: 300, stealth: 0.9, setup: 0,
    weapons: [{ name: "keine", range: 1, rof: 0.01, acc: 0, he: 0, ap: 0, dmg: 0, supp: 0 }], look: { kind: "truck", len: 5.8, wid: 2.2 },
    note: "Polnischer Lizenzbau eines Fiat-Lastwagens, Rückgrat des motorisierten Nachschubs 1939.",
  },
];

// ---------------------------------------------------------------- Ausgestiegene Panzerbesatzungen (nicht kaufbar)

const p08: Weapon = { name: "Pistole 08", range: 30, rof: 10, acc: 0.25, he: 0.2, ap: 0, dmg: 0, supp: 2, squad: true };
const vis: Weapon = { name: "Vis wz. 35", range: 30, rof: 10, acc: 0.25, he: 0.2, ap: 0, dmg: 0, supp: 2, squad: true };
export const CREWS: UnitDef[] = [
  {
    id: "de_besatzung", nation: "DE", epoch: "WW2", name: "Panzerbesatzung", short: "Besatzung", category: "log", fn: "UCI---", echelon: "-A",
    cost: 0, strength: 5, armor: SOFT, mobility: "foot", speed: 2.2, vision: 250, stealth: 0.6, setup: 0, weapons: [p08], look: { kind: "inf" },
    note: "Ausgestiegene Besatzung eines abgeschossenen Fahrzeugs. Schlägt sich zum Hauptquartier durch und steht dort wieder zur Verfügung.",
  },
  {
    id: "pl_zaloga", nation: "PL", epoch: "WW2", name: "Załoga czołgu", short: "Załoga", category: "log", fn: "UCI---", echelon: "-A",
    cost: 0, strength: 5, armor: SOFT, mobility: "foot", speed: 2.1, vision: 250, stealth: 0.6, setup: 0, weapons: [vis], look: { kind: "inf" },
    note: "Ausgestiegene Besatzung eines abgeschossenen Fahrzeugs. Schlägt sich zum Hauptquartier durch.",
  },
];

// ---------------------------------------------------------------- Massstab nach Defilade
//
// Defilade spielt auf Karten von 1,1 bis 2,2 km mit kurzen Kampfdistanzen. Die Werte oben sind
// historisch angelehnt; hier werden Reichweiten, Sicht und Tempo auf diesen Massstab gebracht.
const RANGE_DIRECT = 0.6, RANGE_INDIRECT = 0.7, VISION = 0.62, SPEED = 0.85;
function rescale(d: UnitDef): UnitDef {
  d.vision = Math.round(d.vision * VISION);
  d.speed = Math.round(d.speed * SPEED * 10) / 10;
  d.weapons = d.weapons.map((w) => ({
    ...w,
    range: Math.round(w.range * (w.indirect ? RANGE_INDIRECT : RANGE_DIRECT)),
    minRange: w.minRange ? Math.round(w.minRange * RANGE_INDIRECT) : undefined,
  }));
  if (d.armor.front > 1 && d.crew === undefined) d.crew = d.category === "recon" ? 3 : d.id === "pl_tks" || d.id === "pl_tks20" ? 2 : d.id === "de_pz4" ? 5 : 3;
  return d;
}
[...GERMAN_1939, ...POLISH_1939].forEach(rescale);

/** Männer, die eine Einheit aus dem Pool braucht */
export const menCost = (d: UnitDef) => (d.armor.front > 0 ? d.crew ?? 0 : d.strength);
/** Platz in der Armeegrenze: 1 je Soldat, 2 je Fahrzeug */
export const armySize = (d: UnitDef) => (d.category === "log" ? 0 : d.armor.front > 0 ? 2 : d.strength);

export const ALL_UNITS: UnitDef[] = [...GERMAN_1939, ...POLISH_1939, ...LORRIES, ...CREWS];

export const unitById = (id: string): UnitDef => {
  const d = ALL_UNITS.find((u) => u.id === id);
  if (!d) throw new Error(`Unbekannte Einheit: ${id}`);
  return d;
};
