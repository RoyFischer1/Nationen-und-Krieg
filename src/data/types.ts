// Grundtypen für Einheiten und Waffen.
// Alle Distanzen in Metern, Geschwindigkeiten in Metern pro Spielsekunde.

export type Nation = "DE" | "PL";

export type Epoch = "WW1" | "INTERWAR" | "WW2";

/** Kategorien wie im Kaufmenü */
export type Category = "inf" | "sup" | "at" | "recon" | "tank" | "art" | "log";

/**
 * Bewegungsklasse: bestimmt, wie schnell sich eine Einheit in welchem Gelände bewegt.
 * towed = gezogenes Geschütz (Pferde oder Zugmaschine), muss nach Bewegung erst in Stellung gehen.
 */
export type Mobility = "foot" | "horse" | "wheel" | "track" | "towed";

export interface Weapon {
  name: string;
  /** maximale Kampfdistanz */
  range: number;
  /** Mindestdistanz (nur Steilfeuer) */
  minRange?: number;
  /** Schuss bzw. Feuerstösse pro Minute */
  rof: number;
  /** Grund-Trefferwahrscheinlichkeit auf kurze Distanz (0..1) */
  acc: number;
  /** Wirkung gegen ungepanzerte Ziele: Ausfälle pro Treffer */
  he: number;
  /** Durchschlag in mm auf kurze Distanz (sinkt mit der Distanz) */
  ap: number;
  /** Schaden an einem Fahrzeug, wenn die Panzerung durchschlagen wird */
  dmg: number;
  /** Unterdrückung pro Schuss */
  supp: number;
  /** Splitterradius in m (Sprenggeschosse) */
  aoe?: number;
  /** Steilfeuer: braucht nur Sicht irgendeiner eigenen Einheit aufs Ziel */
  indirect?: boolean;
  /** begrenzte Munition (nur wo es spielentscheidend ist) */
  ammo?: number;
  /** Feuerkraft skaliert mit der verbleibenden Mannschaftsstärke (Gewehre) */
  squad?: boolean;
}

export interface Armor {
  front: number;
  side: number;
  top: number;
}

/** Aussehen in der Nahansicht (Masse in m, ungefähr historisch) */
export interface Look {
  kind: "inf" | "tank" | "tankette" | "car" | "truck" | "moto" | "horse" | "atgun" | "atrifle" | "mortar" | "mg" | "fieldgun" | "howitzer";
  len?: number;
  wid?: number;
  /** Turmradius */
  turret?: number;
  /** Rohrlänge ab Turm bzw. Schild */
  barrel?: number;
  /** Rohrdicke */
  bore?: number;
}

export interface UnitDef {
  id: string;
  nation: Nation;
  epoch: Epoch;
  name: string;
  /** Kurzname für die Karte */
  short: string;
  category: Category;
  /** Funktionscode für das taktische Zeichen (MIL-STD-2525C, Stellen 5–10) */
  fn: string;
  /** Grössenangabe des Zeichens (Stellen 11–12), z. B. "-B" = Gruppe */
  echelon: string;
  cost: number;
  /** Mannschaft (weiche Ziele) bzw. Strukturpunkte (Fahrzeuge) */
  strength: number;
  armor: Armor;
  mobility: Mobility;
  /** Geschwindigkeit auf der Strasse */
  speed: number;
  /** Sichtweite */
  vision: number;
  /** Tarnung: Faktor auf die Entdeckungsdistanz (kleiner = schwerer zu sehen) */
  stealth: number;
  /** Sekunden, um nach einer Bewegung feuerbereit zu sein */
  setup: number;
  weapons: Weapon[];
  look: Look;
  /** Besatzung bei Fahrzeugen (zählt gegen den Männerpool) */
  crew?: number;
  /** historische Einordnung, wird im Spiel angezeigt */
  note: string;
}

export const isArmored = (d: UnitDef): boolean => d.armor.front > 0;
