// Spielzustand und Simulation.
//
// Ein Simulationsschritt (step) läuft in dieser Reihenfolge ab:
//  1. Einkommen gutschreiben
//  2. alle 0,5 s: Aufklärung (wer sieht wen) und Zielwahl
//  3. für jede Einheit: Moral erholen, bewegen, feuern
//  4. Orte: Stützpunkte bauen und einnehmen, Nachschublastwagen, Moral (wie Defilade, Modus Front)
//  5. zerstörte Einheiten entfernen
// Die Simulation kennt keine Grafik, darum läuft sie auch in Tests ohne Browser.

import { isArmored, type Nation, type UnitDef, type Weapon } from "../data/types";
import { ALL_UNITS, armySize, menCost, unitById } from "../data/units1939";
import { COVER, CONCEAL, DEFAULT_MAP, SPEED_FACTOR, cellOf, generateMap, lineOfSight, terrainAt, type GameMap, type MapOptions, type Point, type Zone } from "./map";
import { findPath } from "./pathfinding";
import { CoverGrid } from "./cover";
import { able, blast, diveAway, fireMen, initMen, isCrew, placeMen, shootSoft, updateMen, type Soldier, type Work } from "./soldiers";
import { Rng } from "./rng";
import { drive, type Drive } from "../data/drive";
import { bodyOf, freeAhead, houseAhead, houseGap, housesNear, pointGap, resolve, type Body } from "./collide";

export const RULES = {
  /** Versorgung zu Beginn. Die Wehrmacht hat mehr Material, Polen mehr Männer */
  startSupply: { DE: 700, PL: 900 } as Record<Nation, number>,
  startMen: { DE: 120, PL: 170 } as Record<Nation, number>,
  /** Männer pro Minute (der Pool füllt sich nur bis zum Startwert) */
  menPerMin: { DE: 4, PL: 6 } as Record<Nation, number>,
  /** Versorgung pro Minute aus dem Hauptquartier */
  hqIncome: 25,
  /** zusätzlich je gehaltenem Ort */
  townIncome: 8,
  /** Nachschub: alle 50 s fährt je Stützpunkt ein Lastwagen und bringt 35 Versorgung */
  lorryEvery: 50,
  lorryLoad: 35,
  armyCap: 140,
  captureTime: 8,
  buildTime: 60,
  siteRadius: 30,
  /** Moral */
  baseLoss: 12,
  bleedStart: 10 * 60,
  bleedPerBase: 2,
  hqLoss: 6,
  manLoss: 0.06,
  vehicleLoss: 0.6,
  maxTime: 45 * 60,
  spotInterval: 0.5,
  pinned: 60,
  routed: 100,
  rallied: 40,
  /** Verlustfaktor gegen ungepanzerte Ziele, um die Gefechte zu beschleunigen */
  lethality: 1.5,
};

export type UnitState = "ok" | "pinned" | "routed";

/** Gebäude nach Defilade (Kaserne, Fahrzeugpark, Sanitätszelt), von Pionieren gebaut */
export type BuildingKind = "barracks" | "depot" | "medic";

export const BUILDINGS: Record<BuildingKind, { name: string; cost: number; time: number; w: number; h: number; text: string }> = {
  barracks: { name: "Kaserne", cost: 80, time: 40, w: 22, h: 9, text: "Bildet Infanterie, MG-Trupps, Panzerabwehr, Mörser und Reiter nahe der Front aus." },
  depot: { name: "Fahrzeugpark", cost: 140, time: 60, w: 24, h: 14, text: "Stellt Panzer, Spähwagen, Kräder und Geschütze nahe der Front bereit." },
  medic: { name: "Sanitätszelt", cost: 60, time: 25, w: 10, h: 7, text: "Verwundete im Umkreis von 150 m verbluten nicht und werden in 6 statt 11,5 s versorgt." },
};

export interface Building {
  id: number;
  side: Nation;
  kind: BuildingKind;
  x: number;
  y: number;
  a: number;
  /** Baufortschritt 0..1 */
  built: number;
  /** Fortschritt der Zerstörung durch Feinde daneben (s) */
  raze: number;
  /** vom Gegner schon entdeckt */
  seen?: Partial<Record<Nation, boolean>>;
}

/** Ausbildung: eine Warteschlange je Ausbildungsort (HQ oder Gebäude) */
export interface TrainJob {
  defId: string;
  left: number;
  total: number;
}

export interface WeaponState {
  w: Weapon;
  cooldown: number;
  ammo: number;
  target: number; // Einheiten-ID oder -1
  /** Einschiessen: letztes Ziel und Zahl der Schüsse darauf */
  lastT?: number;
  streak?: number;
}

export type Order =
  | { type: "none" }
  | { type: "move" }
  | { type: "attack"; target: number }
  | { type: "fire"; x: number; y: number };

export class Unit {
  readonly id: number;
  readonly def: UnitDef;
  readonly side: Nation;
  x: number;
  y: number;
  heading: number;
  strength: number;
  supp = 0;
  state: UnitState = "ok";
  path: (Point & { detour?: boolean })[] = [];
  order: Order = { type: "none" };
  weapons: WeaponState[];
  setupLeft = 0;
  moving = false;
  lastFired = -99;
  shoutAt = -99;
  /** Aufbruchzeit und ob die Gruppe gerade in Bewegung war (Reaktionszeit der Einzelnen) */
  moveStart = 0;
  wasMoving = false;
  /** wachsam: unter Feuer, kürzlich beschossen oder mit Ziel */
  alert = false;
  /** letzter Granatwurf der Gruppe (höchstens einer alle 5 s) */
  grenAt = -99;
  /** Nebelhandgranaten der Gruppe */
  smoke = 0;
  crushAt = 0;
  lastShotAt = -99;
  holdFire = false;
  dead = false;
  /** sichtbar für die jeweilige Seite */
  visible: Record<Nation, boolean> = { DE: false, PL: false };
  lastSeen: Record<Nation, { t: number; x: number; y: number } | null> = { DE: null, PL: null };
  repathAt = 0;
  /** frei für die KI */
  ai: { task: string; until: number; dest: Point | null; dug: boolean } = { task: "", until: 0, dest: null, dug: false };
  kills = 0;
  /** einzelne Soldaten (nur ungepanzerte Einheiten) */
  men: Soldier[] = [];
  /** Anzahl Träger je Waffe */
  carriers: number[] = [];
  /** Spur des Ankers, der die Soldaten im Marsch folgen */
  trail: Point[] = [];
  /** Richtung der Bedrohung (Winkel) */
  threat = 0;
  coverAt = 0;
  /** laufender Grabauftrag */
  dig: { kind: "hole"; assigned: Set<number> } | { kind: "trench"; works: number[] } | null = null;
  rescueAt = 0;
  /** Anteil der Soldaten in Deckung */
  coverRatio = 0;
  /** Nachschublastwagen: Ziel-Ort */
  lorry: string | null = null;
  refillAt = 0;
  // ---- Fahrphysik und Richten (0.20)
  /** Geschwindigkeit entlang der Fahrtrichtung m/s */
  v = 0;
  /** Turm- bzw. Rohrrichtung (Welt), Rohrerhöhung in rad */
  aim = 0;
  aimEl = 0;
  /** letztes Steilfeuerziel, auf das gerichtet wird */
  aimPt: Point | null = null;
  /** Nicken und Wanken des Aufbaus (rad) mit Federgeschwindigkeit */
  pitch = 0;
  pitchV = 0;
  roll = 0;
  rollV = 0;
  /** zurückgelegter Weg (für Kette und Räder) */
  odo = 0;
  /** Feuerhalt eines Panzers */
  haltUntil = 0;
  nextHalt = 0;
  /** Geschütz: aufgeprotzt (am Zugmittel), Restzeit des Auf- bzw. Abprotzens, Holme werden umgesetzt */
  limbered = false;
  limberLeft = 0;
  /** Kette bzw. Fahrwerk getroffen: steht bis dann (die Besatzung repariert) */
  immobUntil = 0;
  /** Kommandant schaut aus der Luke (bessere Sicht, aber verwundbar) bzw. ist ausgefallen */
  unbuttoned = true;
  cmdrLost = false;
  btnAt = 0;
  infClose = false;
  /** wie lange ein Fahrzeug schon hinter einem Hindernis bzw. vor einer Hauswand wartet */
  blockedT = 0;
  houseT = 0;
  progD = Infinity;
  progP: Point | null = null;
  ghostId = -1;
  lookAt = 0;
  lookRev = false;
  lookOdo = 0;
  lookFa: { free: number; who: Body | null } = { free: 99, who: null };
  lookHa: { free: number; k: number } = { free: 99, k: -1 };
  detourTry = 0;
  ghostUntil = 0;
  menAt = 0;
  menAhead = false;
  /** fährt rückwärts; reverse = von der KI erzwungen (Front zum Feind) */
  reversing = false;
  reverse = false;
  /** Beschleunigung im letzten Schritt (für Auspuffqualm) */
  acc = 0;
  /** true beim Aufprotzen, false beim Abprotzen */
  limbering = false;
  shifting = false;

  constructor(id: number, def: UnitDef, side: Nation, x: number, y: number) {
    this.id = id;
    this.def = def;
    this.side = side;
    this.x = x;
    this.y = y;
    this.heading = side === "DE" ? 0 : Math.PI;
    this.aim = this.heading;
    this.threat = this.heading;
    this.strength = def.strength;
    this.weapons = def.weapons.map((w) => ({ w, cooldown: 0, ammo: w.ammo ?? Infinity, target: -1 }));
  }
  get armored() {
    return isArmored(this.def);
  }
  get ratio() {
    return this.strength / this.def.strength;
  }
  get maxRange() {
    return Math.max(...this.def.weapons.map((w) => w.range));
  }
}

/** Rauchwolke: Nebelhandgranate, Staub einer Explosion oder Rauch eines Brandes; treibt mit dem Wind */
export interface Smoke {
  x: number;
  y: number;
  /** Anfangsradius, wächst mit der Zeit */
  r: number;
  t0: number;
  dur: number;
  /** Dichte 0..1; Summe ≥ 1 entlang einer Sichtlinie nimmt die Sicht */
  dens: number;
  kind: "grenade" | "dust" | "fire";
}

/** Wind in m/s (nach Osten, leicht nach Norden) */
export const WIND = { x: 0.55, y: -0.18 };

/** Zurufe der Soldaten (wie in Defilade hört man sie nur nah heran) */
export interface Shout {
  x: number;
  y: number;
  side: Nation;
  kind: "medic" | "cover" | "tank" | "retreat" | "contact" | "grenade" | "throw";
  t: number;
}

/** Handgranate im Flug */
export interface Grenade {
  x0: number;
  y0: number;
  x1: number;
  y1: number;
  t0: number;
  dur: number;
  side: Nation;
  warned: boolean;
  /** Stielhandgranate 24 oder wz. 33 */
  stick: boolean;
}

export const GRENADE: Weapon = { name: "Handgranate", range: 30, rof: 1, acc: 1, he: 2.5, ap: 0, dmg: 0, supp: 20, aoe: 5 };

export interface Fx {
  kind: "tracer" | "boom" | "wreck" | "muzzle" | "crater" | "body";
  x0: number;
  y0: number;
  x1: number;
  y1: number;
  t0: number;
  dur: number;
  r: number;
  hit: boolean;
  side: Nation;
  /** für Wracks: Einheitentyp und Ausrichtung */
  defId?: string;
  heading?: number;
}

export interface SideState {
  /** Versorgung */
  points: number;
  /** Männerpool */
  men: number;
  morale: number;
  /** Versorgung pro Minute (für die Anzeige) */
  income: number;
  ai: boolean;
  lost: number;
  destroyed: number;
}

export interface WorldOptions {
  seed?: number;
  player: Nation | null;
  map?: MapOptions;
}

export const enemyOf = (n: Nation): Nation => (n === "DE" ? "PL" : "DE");

const angleDiff = (a: number, b: number) => {
  let d = a - b;
  while (d > Math.PI) d -= 2 * Math.PI;
  while (d < -Math.PI) d += 2 * Math.PI;
  return d;
};

/** Fahrspur am Boden (nur fürs Bild) */
export interface Rut {
  x: number;
  y: number;
  a: number;
  /** halbe Spurweite in m; 0 = Einzelspur (Krad) */
  w: number;
  t: number;
  track: boolean;
}

export class World {
  readonly map: GameMap;
  readonly rng: Rng;
  readonly player: Nation | null;
  units: Unit[] = [];
  time = 0;
  phase: "setup" | "battle" | "ended" = "setup";
  winner: Nation | "draw" | null = null;
  sides: Record<Nation, SideState>;
  fx: Fx[] = [];
  shouts: Shout[] = [];
  smokes: Smoke[] = [];
  /** Fahrspuren im Gelände */
  ruts: Rut[] = [];
  /** Kollisionskörper der Fahrzeuge und Geschütze zu Beginn des Schritts */
  collBodies: Body[] = [];
  private collAcc = 0;
  grenades: Grenade[] = [];
  messages: { t: number; text: string; side: Nation | null }[] = [];
  private nextId = 1;
  private spotTimer = 0;
  private zoneTimer = 0;
  private losCache = new Map<number, boolean>();
  readonly cover: CoverGrid;
  /** Schützenlöcher und Gräben */
  works: Work[] = [];
  private soldierSeq = 1;
  buildings: Building[] = [];
  /** Warteschlangen: Schlüssel "hq-DE", "hq-PL" oder Gebäude-ID */
  queues = new Map<string, TrainJob[]>();
  /** Frontfläche: Raster 50 m, Wert > 0 deutsch, < 0 polnisch */
  front: Float32Array = new Float32Array(0);
  frontW = 0;
  private frontTimer = 0;

  constructor(opts: WorldOptions) {
    this.rng = new Rng(opts.seed ?? 1939);
    this.map = generateMap(opts.seed ?? 1939, opts.map ?? DEFAULT_MAP);
    this.cover = new CoverGrid(this.map);
    this.player = opts.player;
    const mk = (n: Nation): SideState => ({ points: RULES.startSupply[n], men: RULES.startMen[n], morale: 100, income: 0, ai: opts.player !== n, lost: 0, destroyed: 0 });
    this.sides = { DE: mk("DE"), PL: mk("PL") };
    // Ausgangslage wie in Defilade: A deutsch, C polnisch, B (und D, E) neutral
    const [A, , C] = this.map.zones;
    A.base = { side: "DE", built: 1, capture: 0, capBy: null };
    C.base = { side: "PL", built: 1, capture: 0, capBy: null };
    for (const z of this.map.zones) this.refreshOwner(z);
    this.updateFront();
  }

  // ------------------------------------------------------------ Abfragen

  get(id: number): Unit | undefined {
    return this.units.find((u) => u.id === id);
  }

  defsFor(side: Nation): UnitDef[] {
    return ALL_UNITS.filter((d) => d.nation === side);
  }

  /** vor Beginn dürfen Einheiten im Umkreis von 180 m um das eigene HQ umgestellt werden */
  inDeployZone(side: Nation, x: number, y: number): boolean {
    const hq = this.map.hq[side];
    return Math.hypot(x - hq.x, y - hq.y) < 180 && x > 5 && y > 5 && x < this.map.width - 5 && y < this.map.height - 5 && SPEED_FACTOR.foot[terrainAt(this.map, x, y)] > 0;
  }

  log(text: string, side: Nation | null = null) {
    this.messages.push({ t: this.time, text, side });
    if (this.messages.length > 60) this.messages.shift();
  }

  // ------------------------------------------------------------ Kaufen und Aufstellen

  /** In der Aufstellung: Einheit an (x, y) platzieren. Im Gefecht: am Kartenrand nahe y eintreffen lassen. */
  /** Armeegrösse einer Seite (1 je Soldat, 2 je Fahrzeug) */
  armySize(side: Nation): number {
    let n = 0;
    for (const u of this.units) if (u.side === side && !u.lorry) n += u.armored ? 2 : u.men.filter((m) => m.state === "ok" || m.state === "wounded").length;
    return n;
  }

  /** Warum eine Einheit nicht gekauft werden kann (oder null) */
  cannotBuy(side: Nation, def: UnitDef): string | null {
    if (def.category === "log") return "nicht kaufbar";
    if (this.phase === "ended") return "Gefecht beendet";
    if (this.sides[side].points < def.cost) return "zu wenig Versorgung";
    if (this.sides[side].men < menCost(def)) return "keine Männer";
    if (this.armySize(side) + this.pendingArmy[side] + armySize(def) > RULES.armyCap) return "Armeegrenze erreicht";
    return null;
  }

  /** Kaufen: Die Einheit erscheint beim eigenen Hauptquartier. */
  buy(side: Nation, defId: string, _x?: number, _y?: number): Unit | null {
    const def = unitById(defId);
    if (def.nation !== side || this.cannotBuy(side, def)) return null;
    const hq = this.map.hq[side];
    // im Halbkreis vor dem HQ verteilen
    const k = this.units.filter((u) => u.side === side).length;
    const toward = side === "DE" ? 0 : Math.PI;
    const a = toward + ((k % 7) - 3) * 0.35, d = 40 + Math.floor(k / 7) * 25 + this.rng.range(-5, 5);
    const px = Math.min(this.map.width - 10, Math.max(10, hq.x + Math.cos(a) * d));
    const py = Math.min(this.map.height - 10, Math.max(10, hq.y + Math.sin(a) * d));
    this.sides[side].points -= def.cost;
    this.sides[side].men -= menCost(def);
    const u = this.spawn(def, side, px, py);
    if (this.phase === "battle" && side === this.player) this.log(`Verstärkung beim Hauptquartier: ${def.name}`, side);
    return u;
  }

  // ------------------------------------------------------------ Ausbildung

  /** Ausbildungsorte einer Seite für eine Einheit: HQ immer, dazu fertige Kasernen bzw. Fahrzeugparks */
  producers(side: Nation, def: UnitDef): { key: string; name: string; x: number; y: number }[] {
    const hq = this.map.hq[side];
    const out = [{ key: "hq-" + side, name: "Hauptquartier", x: hq.x, y: hq.y }];
    const kind: BuildingKind = def.mobility === "foot" || def.mobility === "horse" ? "barracks" : "depot";
    for (const b of this.buildings) {
      if (b.side !== side || b.kind !== kind || b.built < 1) continue;
      const z = this.map.zones.reduce((a, c) => (Math.hypot(c.x - b.x, c.y - b.y) < Math.hypot(a.x - b.x, a.y - b.y) ? c : a));
      out.push({ key: String(b.id), name: `${BUILDINGS[b.kind].name} bei ${z.name}`, x: b.x, y: b.y });
    }
    return out;
  }

  trainTime(def: UnitDef) {
    return Math.round(12 + def.cost * 0.25);
  }

  /** Im Gefecht: Einheit in Auftrag geben. Kosten werden sofort abgezogen, die Einheit erscheint nach der Ausbildungszeit. */
  train(side: Nation, defId: string, producerKey?: string): boolean {
    const def = unitById(defId);
    if (def.nation !== side || this.cannotBuy(side, def)) return false;
    if (this.phase === "setup") return !!this.buy(side, defId);
    const prods = this.producers(side, def);
    const p = prods.find((q) => q.key === producerKey) ?? prods[0];
    this.sides[side].points -= def.cost;
    this.sides[side].men -= menCost(def);
    const q = this.queues.get(p.key) ?? [];
    const t = this.trainTime(def);
    q.push({ defId, left: t, total: t });
    this.queues.set(p.key, q);
    this.pendingArmy[side] += armySize(def);
    return true;
  }

  pendingArmy: Record<Nation, number> = { DE: 0, PL: 0 };

  private updateTraining(dt: number) {
    for (const [key, q] of this.queues) {
      if (!q.length) continue;
      const job = q[0];
      job.left -= dt;
      if (job.left > 0) continue;
      q.shift();
      const def = unitById(job.defId);
      const side = def.nation;
      this.pendingArmy[side] -= armySize(def);
      let x: number, y: number;
      if (key.startsWith("hq-")) {
        const hq = this.map.hq[side];
        x = hq.x + (side === "DE" ? 45 : -45);
        y = hq.y + this.rng.range(-30, 30);
      } else {
        const b = this.buildings.find((v) => String(v.id) === key);
        if (!b) continue;
        x = b.x + Math.cos(b.a + Math.PI / 2) * (BUILDINGS[b.kind].h / 2 + 12);
        y = b.y + Math.sin(b.a + Math.PI / 2) * (BUILDINGS[b.kind].h / 2 + 12);
      }
      this.spawn(def, side, x, y);
      if (side === this.player) this.log(`Bereit: ${def.name}`, side);
    }
  }

  // ------------------------------------------------------------ Gebäude

  /** Darf hier gebaut werden? Liefert den Grund, wenn nicht. */
  cannotPlace(side: Nation, kind: BuildingKind, x: number, y: number): string | null {
    const m = this.map;
    if (this.sides[side].points < BUILDINGS[kind].cost) return "zu wenig Versorgung";
    const hq = m.hq[side];
    const inZone = Math.hypot(x - hq.x, y - hq.y) < 160 || m.zones.some((z) => z.owner === side && Math.hypot(x - z.site.x, y - z.site.y) < 130);
    if (!inZone) return "braucht einen eigenen Stützpunkt in der Nähe";
    const t = terrainAt(m, x, y);
    if (t !== 0 && t !== 2) return "nur auf offenem Gelände oder im Ort";
    if (m.roads.some((r) => r.some((p, i) => i > 0 && distSeg(x, y, r[i - 1], p) < 14))) return "auf der Nachschubstrasse";
    if (m.houses.some((h) => Math.hypot(h.x - x, h.y - y) < Math.max(h.w, h.h) / 2 + 12)) return "zu nah an einem Haus";
    if (this.buildings.some((b) => Math.hypot(b.x - x, b.y - y) < 30)) return "zu nah an einem Gebäude";
    if (m.zones.some((z) => Math.hypot(z.site.x - x, z.site.y - y) < 25) || Math.hypot(x - hq.x, y - hq.y) < 35) return "versperrt den Stützpunkt";
    return null;
  }

  /** Pioniere bauen ein Gebäude an (x, y) */
  orderBuilding(units: Unit[], kind: BuildingKind, x: number, y: number): boolean {
    const eng = units.filter((u) => this.isEngineer(u) && u.state !== "routed");
    if (!eng.length) return false;
    const side = eng[0].side;
    if (this.cannotPlace(side, kind, x, y)) return false;
    this.sides[side].points -= BUILDINGS[kind].cost;
    const hq = this.map.hq[side];
    const a = Math.atan2(y - hq.y, x - hq.x) + Math.PI / 2;
    const b: Building = { id: this.nextId++, side, kind, x, y, a, built: 0, raze: 0 };
    this.buildings.push(b);
    this.orderMove(eng, { x: x + 12, y: y + 12 });
    if (side === this.player) this.log(`${BUILDINGS[kind].name} geplant.`, side);
    return true;
  }

  private updateBuildings(dt: number) {
    for (const b of this.buildings) {
      const enemy: Nation = b.side === "DE" ? "PL" : "DE";
      const own = this.near(b.side, b.x, b.y, 45);
      const foes = this.near(enemy, b.x, b.y, 25, (u) => u.state === "ok");
      if (b.built < 1) {
        const eng = own.filter((u) => this.isEngineer(u) && !u.moving).length;
        if (eng && !this.near(enemy, b.x, b.y, 80).length) {
          b.built = Math.min(1, b.built + (dt / BUILDINGS[b.kind].time) * (1 + 0.5 * (eng - 1)));
          if (b.built >= 1) {
            if (b.side === this.player) this.log(`${BUILDINGS[b.kind].name} fertig.`, b.side);
            // Pioniere gehen selbständig zur nächsten geplanten Baustelle
            const next = this.buildings
              .filter((o) => o.side === b.side && o.built < 1 && o !== b && Math.hypot(o.x - b.x, o.y - b.y) < 300)
              .sort((p, q) => Math.hypot(p.x - b.x, p.y - b.y) - Math.hypot(q.x - b.x, q.y - b.y))[0];
            const crew = own.filter((u) => this.isEngineer(u) && !u.moving);
            if (next && crew.length) this.orderMove(crew, { x: next.x + 12, y: next.y + 12 });
          }
        }
      }
      // Zerstörung: Feinde direkt am Gebäude, kein Verteidiger
      if (foes.length && !own.length) {
        b.raze += dt;
        if (b.raze >= 10) {
          b.built = -1; // markiert zum Entfernen
          this.log(`${BUILDINGS[b.kind].name} (${b.side === "DE" ? "deutsch" : "polnisch"}) zerstört.`, enemy);
          this.sides[b.side].morale -= 3;
          this.queues.delete(String(b.id));
          this.fx.push({ kind: "wreck", x0: b.x, y0: b.y, x1: b.x, y1: b.y, t0: this.time, dur: 120, r: 12, hit: true, side: b.side });
        }
      } else b.raze = Math.max(0, b.raze - dt);
    }
    this.buildings = this.buildings.filter((b) => b.built >= 0);
  }

  /** Steht ein Sanitätszelt der Seite in Reichweite? */
  medicNear(side: Nation, x: number, y: number): boolean {
    return this.buildings.some((b) => b.side === side && b.kind === "medic" && b.built >= 1 && Math.hypot(b.x - x, b.y - y) < 150);
  }

  // ------------------------------------------------------------ Frontfläche

  /** Wie in Defilade: blaue und rote Flächen. Jede Zelle gehört der Seite, deren Kräfte näher sind. */
  private updateFront() {
    const m = this.map;
    const C = 50;
    const W = Math.ceil(m.width / C), H = Math.ceil(m.height / C);
    if (this.front.length !== W * H) {
      this.front = new Float32Array(W * H);
      this.frontW = W;
    }
    const anchors: { x: number; y: number; s: number; w: number }[] = [];
    for (const side of ["DE", "PL"] as Nation[]) {
      const sg = side === "DE" ? 1 : -1;
      anchors.push({ ...m.hq[side], s: sg, w: 1.6 });
      for (const z of m.zones) if (z.owner === side) anchors.push({ x: z.site.x, y: z.site.y, s: sg, w: 1.3 });
    }
    for (const u of this.units) if (!u.lorry && u.state !== "routed" && u.def.category !== "art") anchors.push({ x: u.x, y: u.y, s: u.side === "DE" ? 1 : -1, w: 1 });
    for (let cy = 0; cy < H; cy++)
      for (let cx = 0; cx < W; cx++) {
        const x = (cx + 0.5) * C, y = (cy + 0.5) * C;
        let de = Infinity, pl = Infinity;
        for (const a of anchors) {
          const d = Math.hypot(a.x - x, a.y - y) / a.w;
          if (a.s > 0) de = Math.min(de, d);
          else pl = Math.min(pl, d);
        }
        // -1..1, nahe 0 an der Frontlinie
        this.front[cy * W + cx] = Math.max(-1, Math.min(1, (pl - de) / 250));
      }
  }

  private spawn(def: UnitDef, side: Nation, x: number, y: number): Unit {
    const u = new Unit(this.nextId++, def, side, x, y);
    u.heading = u.threat = side === "DE" ? 0 : Math.PI;
    u.setupLeft = this.phase === "setup" ? 0 : def.setup;
    for (const ws of u.weapons) ws.cooldown = this.rng.range(0, 2);
    initMen(this, u);
    if (def.mobility === "foot" && def.category !== "art" && !u.armored) u.smoke = 2;
    this.units.push(u);
    return u;
  }

  /** Nur vor Beginn: Einheit zurückgeben, Versorgung und Männer werden erstattet. */
  sell(id: number): boolean {
    const u = this.get(id);
    if (!u || this.phase !== "setup") return false;
    this.sides[u.side].points += u.def.cost;
    this.sides[u.side].men += menCost(u.def);
    this.units = this.units.filter((v) => v !== u);
    return true;
  }

  startBattle() {
    if (this.phase !== "setup") return;
    this.phase = "battle";
    this.log("Das Gefecht beginnt. 1. September 1939.");
    for (const z of this.map.zones) this.refreshOwner(z);
  }

  // ------------------------------------------------------------ Befehle

  private formation(n: number, i: number, dirX: number, dirY: number): Point {
    const cols = Math.ceil(Math.sqrt(n));
    const r = Math.floor(i / cols), c = i % cols;
    const sp = 35;
    const off = (c - (cols - 1) / 2) * sp, back = r * sp;
    // quer zur Marschrichtung aufreihen
    const l = Math.hypot(dirX, dirY) || 1;
    const fx = dirX / l, fy = dirY / l;
    return { x: -fy * off - fx * back, y: fx * off - fy * back };
  }

  orderMove(units: Unit[], p: Point) {
    const own = units.filter((u) => !u.dead && u.state !== "routed");
    const cx = own.reduce((s, u) => s + u.x, 0) / (own.length || 1);
    const cy = own.reduce((s, u) => s + u.y, 0) / (own.length || 1);
    own.sort((a, b) => a.id - b.id).forEach((u, i) => {
      const o = own.length > 1 ? this.formation(own.length, i, p.x - cx, p.y - cy) : { x: 0, y: 0 };
      u.order = { type: "move" };
      u.dig = null;
      this.setPath(u, { x: p.x + o.x, y: p.y + o.y });
    });
  }

  orderAttack(units: Unit[], target: Unit) {
    for (const u of units) {
      if (u.dead || u.state === "routed") continue;
      u.order = { type: "attack", target: target.id };
      u.repathAt = 0;
    }
  }

  /** Feuerauftrag für Steilfeuer-Waffen auf einen Punkt */
  orderFire(units: Unit[], p: Point) {
    for (const u of units) {
      if (u.dead || u.state === "routed") continue;
      if (!u.def.weapons.some((w) => w.indirect)) continue;
      u.order = { type: "fire", x: p.x, y: p.y };
      u.path = [];
    }
  }

  orderStop(units: Unit[]) {
    for (const u of units) {
      if (u.state === "routed") continue;
      u.order = { type: "none" };
      u.path = [];
    }
  }

  /** Eingraben: jeder Mann hebt an seiner Stelle ein Schützenloch aus (Geschütze: Stellung) */
  orderDig(units: Unit[]) {
    for (const u of units) {
      if (u.armored || u.state === "routed") continue;
      u.path = [];
      u.order = { type: "none" };
      u.dig = { kind: "hole", assigned: new Set() };
    }
  }

  /** Graben entlang einer Linie ausheben, aufgeteilt auf die gewählten Gruppen (höchstens 60 m je Gruppe) */
  orderTrench(units: Unit[], a: Point, b: Point) {
    const own = units.filter((u) => !u.armored && u.state !== "routed");
    if (!own.length) return;
    const len = Math.min(Math.hypot(b.x - a.x, b.y - a.y), 60 * own.length);
    if (len < 4) return;
    const ang = Math.atan2(b.y - a.y, b.x - a.x);
    const n = Math.max(1, Math.round(len / 3));
    const per = Math.ceil(n / own.length);
    own.forEach((u, k) => {
      const works: number[] = [];
      for (let i = k * per; i < Math.min(n, (k + 1) * per); i++) {
        const d = (i + 0.5) * (len / n);
        const x = a.x + Math.cos(ang) * d, y = a.y + Math.sin(ang) * d;
        if (SPEED_FACTOR.foot[terrainAt(this.map, x, y)] === 0) continue;
        works.push(this.addWork({ x, y, kind: "trench", a: ang, unit: u.id }));
      }
      if (!works.length) return;
      // Gruppe geht zur Mitte ihres Abschnitts, mit Front quer zum Graben
      const mid = this.works[works[Math.floor(works.length / 2)]];
      u.order = { type: "move" };
      this.setPath(u, { x: mid.x, y: mid.y });
      u.dig = { kind: "trench", works };
    });
  }

  addWork(w: { x: number; y: number; kind: "hole" | "trench"; a: number; unit: number }): number {
    this.works.push({ ...w, progress: 0, done: false, digger: 0 });
    return this.works.length - 1;
  }

  setHoldFire(units: Unit[], hold: boolean) {
    for (const u of units) u.holdFire = hold;
  }

  setPath(u: Unit, p: Point) {
    const mob = u.def.mobility;
    const x = Math.min(this.map.width - 5, Math.max(5, p.x));
    const y = Math.min(this.map.height - 5, Math.max(5, p.y));
    u.path = findPath(this.map, mob, { x: u.x, y: u.y }, { x, y });
    // erster Punkt ist die Mitte der Startzelle: weglassen, sonst dreht das Fahrzeug erst um
    if (u.path.length > 1 && Math.hypot(u.path[0].x - u.x, u.path[0].y - u.y) < this.map.cell * 1.5) u.path.shift();
  }

  // ------------------------------------------------------------ Simulation

  step(dt: number) {
    if (this.phase !== "battle") return;
    this.time += dt;
    for (const s of ["DE", "PL"] as Nation[]) {
      const st = this.sides[s];
      const towns = this.map.zones.filter((z) => z.owner === s).length;
      const perMin = RULES.hqIncome + RULES.townIncome * towns;
      st.points += (perMin / 60) * dt;
      st.income = perMin + towns * 0; // Lastwagen kommen dazu (siehe logistics)
      if (st.men < RULES.startMen[s]) st.men = Math.min(RULES.startMen[s], st.men + ((RULES.menPerMin[s] + towns) / 60) * dt);
    }
    this.updateTowns(dt);
    this.logistics(dt);
    this.updateTraining(dt);
    this.updateBuildings(dt);
    this.updateFires(dt);
    this.updateGrenades();
    this.frontTimer -= dt;
    if (this.frontTimer <= 0) {
      this.frontTimer = 2;
      this.updateFront();
    }

    this.spotTimer -= dt;
    if (this.spotTimer <= 0) {
      this.spotTimer = RULES.spotInterval;
      this.losCache.clear();
      this.updateSpotting();
      this.updateTargets();
    }

    this.collBodies = [];
    for (const u of this.units) {
      if (u.dead) continue;
      const b = bodyOf(u);
      if (b) this.collBodies.push(b);
    }
    for (const u of this.units) {
      if (u.dead) continue;
      this.updateMorale(u, dt);
      this.updateOrder(u);
      this.move(u, dt);
      this.updateAim(u, dt);
      if (u.armored) this.fire(u, dt);
      else {
        this.updateThreat(u);
        updateMen(this, u, dt);
        fireMen(this, u, dt);
      }
    }

    // niemand fährt oder läuft durch einen anderen
    // Männer zehnmal pro Sekunde, Fahrzeuge in jedem Schritt
    this.collAcc += dt;
    const menNow = this.collAcc >= 0.099;
    resolve(this.units, this.map, dt, (s, hi) => s.cover >= 0 && this.cover.points[s.cover]?.house === hi, menNow, this.collAcc);
    if (menNow) this.collAcc = 0;

    this.zoneTimer -= dt;
    if (this.zoneTimer <= 0) {
      this.zoneTimer = 1;
      this.crews();
      this.tankFear();
      this.updateMoraleSides();
      this.refill();
    }

    for (const u of this.units) {
      if (!u.dead && u.strength <= 0.01) this.kill(u);
    }
    this.units = this.units.filter((u) => !u.dead);
    if (this.fx.length) {
      const before = this.fx.length;
      this.fx = this.fx.filter((f) => this.time - f.t0 < f.dur);
      if (this.fx.length !== before) this.craters = this.fx.filter((f) => f.kind === "crater").length;
    }
  }

  private craters = 0;
  /** Granattrichter bleiben 15 Minuten sichtbar (höchstens 400 gleichzeitig) */
  private addCrater(x: number, y: number, r: number, t0: number) {
    this.fx.push({ kind: "crater", x0: x, y0: y, x1: x, y1: y, t0, dur: 900, r, hit: false, side: "DE" });
    if (r >= 1.4) this.cover.add({ x, y, q: 0.5, qHe: 0.45, nx: 0, ny: 0, kind: "crater" });
    if (++this.craters > 400) {
      const i = this.fx.findIndex((f) => f.kind === "crater");
      if (i >= 0) this.fx.splice(i, 1);
      this.craters--;
    }
  }

  /** Sprenggranaten beschädigen Häuser; ein zerstörtes Haus stürzt ein und trifft die Besatzung (wie in Defilade) */
  damageHouses(x: number, y: number, aoe: number, fromX?: number, fromY?: number) {
    const m = this.map;
    m.houses.forEach((h, hi) => {
      if (h.ruin) return;
      const ca = Math.cos(h.a), sa = Math.sin(h.a);
      const lx = (x - h.x) * ca + (y - h.y) * sa, ly = -(x - h.x) * sa + (y - h.y) * ca;
      const d = Math.hypot(Math.max(0, Math.abs(lx) - h.w / 2), Math.max(0, Math.abs(ly) - h.h / 2));
      const R = aoe * 0.4;
      if (d > R) return;
      const dmg = aoe * 2 * (1 - d / (R + 0.01));
      h.hp = (h.hp ?? 100) - dmg;
      // Einschlag festhalten: innen = Dach, aussen = nächste Wand
      const inside = Math.abs(lx) < h.w / 2 && Math.abs(ly) < h.h / 2;
      const cx = Math.max(-h.w / 2, Math.min(h.w / 2, lx)), cy = Math.max(-h.h / 2, Math.min(h.h / 2, ly));
      (h.hits ??= []).push({ lx: cx, ly: cy, r: Math.min(2.4, 0.5 + aoe * 0.06), roof: inside && this.rng.next() < 0.8 });
      if (h.hits.length > 14) h.hits.shift();
      // Stroh fängt leicht Feuer, Holz manchmal, Stein selten
      const p = h.style === "thatch" || h.kind === "barn" ? 0.4 : h.style === "wood" ? 0.22 : 0.06;
      if (!h.fire && this.rng.next() < p * (dmg / 40)) h.fire = 0.15;
      void fromX;
      void fromY;
      void hi;
      if (h.hp <= 0) this.collapseHouse(hi);
    });
  }

  /** Haus stürzt ein: Trümmerdeckung, die Besatzung wird getroffen */
  collapseHouse(hi: number) {
    const h = this.map.houses[hi];
    if (h.ruin) return;
    h.ruin = true;
    h.hp = 0;
    if (h.fire) h.burnt = true;
    this.fx.push({ kind: "boom", x0: h.x, y0: h.y, x1: h.x, y1: h.y, t0: this.time, dur: 1.2, r: Math.max(h.w, h.h) * 0.7, hit: true, side: "DE" });
    this.smokes.push({ x: h.x, y: h.y, r: Math.max(h.w, h.h) * 0.7, t0: this.time, dur: 14, dens: 0.7, kind: "dust" });
    const inside = new Set<number>();
    this.cover.points.forEach((c, ci) => {
      if (c.house !== hi) return;
      inside.add(ci);
      c.kind = "rubble";
      c.q = 0.45;
      c.qHe = 0.5;
      c.house = -1;
    });
    for (const u of this.units) {
      let hit = false;
      for (const s of u.men) if (s.state === "ok" && inside.has(s.cover)) {
        hit = true;
        if (this.rng.next() < 0.35) this.casualty(u, s);
      }
      if (hit) {
        u.supp += 45;
        if (u.side === this.player) this.log(`${u.def.short}: Haus eingestürzt!`, u.side);
      }
    }
  }

  /** Besatzung eines Hauses (Soldaten in seinen Fensterplätzen) */
  houseCrew(hi: number): { unit: Unit; n: number }[] {
    const res = new Map<Unit, number>();
    for (const u of this.units) for (const s of u.men) {
      if (s.state === "dead" || s.state === "gone" || s.cover < 0) continue;
      if (this.cover.points[s.cover].house === hi) res.set(u, (res.get(u) ?? 0) + 1);
    }
    return [...res].map(([unit, n]) => ({ unit, n }));
  }

  /** Plätze an Fenstern und Türen */
  private slots: Int16Array | null = null;
  houseSlots(hi: number) {
    if (!this.slots) {
      this.slots = new Int16Array(this.map.houses.length);
      for (const c of this.cover.points) if (c.house >= 0) this.slots[c.house]++;
    }
    return this.map.houses[hi].ruin ? 0 : this.slots[hi];
  }

  private fireTimer = 0;
  /** Brände: wachsen, fressen das Haus, springen auf Nachbarhäuser über, vertreiben die Besatzung */
  private updateFires(dt: number) {
    this.fireTimer += dt;
    if (this.fireTimer < 0.5) return;
    const t = this.fireTimer;
    this.fireTimer = 0;
    if (this.smokes.length) this.smokes = this.smokes.filter((s) => this.time - s.t0 < s.dur);
    const hs = this.map.houses;
    hs.forEach((h, hi) => {
      if (!h.fire) return;
      if (h.ruin) {
        h.fire = Math.max(0, h.fire - t / 60);
        if (!h.fire) h.fire = undefined;
        return;
      }
      const fuel = h.style === "thatch" || h.kind === "barn" ? 1.6 : h.style === "wood" ? 1.2 : 0.6;
      if (h.fire > 0.35 && this.rng.next() < t / 3) this.addSmoke(h.x + WIND.x * 6, h.y + WIND.y * 6, "fire", Math.max(h.w, h.h) * 0.6);
      h.fire = Math.min(1, h.fire + t * 0.03 * fuel);
      h.hp = (h.hp ?? 100) - t * h.fire * 2.2 * fuel;
      if (h.hp <= 0) {
        h.burnt = true;
        this.collapseHouse(hi);
        return;
      }
      // Funkenflug auf Häuser in der Nähe
      if (h.fire > 0.5) for (const o of hs) {
        if (o === h || o.ruin || o.fire) continue;
        const gap = Math.hypot(o.x - h.x, o.y - h.y) - (Math.max(o.w, o.h) + Math.max(h.w, h.h)) / 2;
        const p = (o.style === "thatch" || o.kind === "barn" ? 0.03 : o.style === "wood" ? 0.015 : 0.003) * t;
        if (gap < 9 && this.rng.next() < p) o.fire = 0.1;
      }
      // Besatzung: Rauch und Hitze, ab einem Viertel Brand räumen sie das Haus
      for (const { unit } of this.houseCrew(hi)) {
        unit.supp += t * 10 * h.fire;
        if (h.fire > 0.25 && unit.order.type !== "move") {
          const ang = Math.atan2(unit.y - h.y, unit.x - h.x) || 0;
          const r = Math.max(h.w, h.h) / 2 + 14;
          this.orderMove([unit], { x: h.x + Math.cos(ang) * r, y: h.y + Math.sin(ang) * r });
          if (unit.side === this.player) this.log(`${unit.def.short}: Haus brennt, Gruppe räumt es.`, unit.side);
        }
      }
    });
  }

  /** Panzer walzen Zäune nieder (Hecken und Mauern halten) */
  private crushFences(u: Unit) {
    const m = this.map;
    const L = (u.def.look.len ?? 4.5) / 2 + 0.8;
    for (let i = m.barriers.length - 1; i >= 0; i--) {
      const b = m.barriers[i];
      if (b.kind !== "fence") continue;
      if (Math.max(b.x0, b.x1) < u.x - 30 || Math.min(b.x0, b.x1) > u.x + 30 || Math.max(b.y0, b.y1) < u.y - 30 || Math.min(b.y0, b.y1) > u.y + 30) continue;
      const dx = b.x1 - b.x0, dy = b.y1 - b.y0, l2 = dx * dx + dy * dy || 1;
      const t = Math.max(0, Math.min(1, ((u.x - b.x0) * dx + (u.y - b.y0) * dy) / l2));
      const qx = b.x0 + dx * t, qy = b.y0 + dy * t;
      if (Math.hypot(u.x - qx, u.y - qy) > L) continue;
      // Zaun an der Stelle teilen: ein Stück von ~5 m fällt um
      const len = Math.sqrt(l2), cut = 2.6 / len;
      const keep: typeof m.barriers = [];
      if (t - cut > 0.02) keep.push({ ...b, x1: b.x0 + dx * (t - cut), y1: b.y0 + dy * (t - cut) });
      if (t + cut < 0.98) keep.push({ ...b, x0: b.x0 + dx * (t + cut), y0: b.y0 + dy * (t + cut) });
      m.barriers.splice(i, 1, ...keep);
      (m.flattened ??= []).push({ x0: qx - (dx / len) * 2.6, y0: qy - (dy / len) * 2.6, x1: qx + (dx / len) * 2.6, y1: qy + (dy / len) * 2.6, a: u.heading });
      for (const c of this.cover.points) if (c.kind === "fence" && Math.hypot(c.x - qx, c.y - qy) < 3.2) {
        c.q = 1;
        c.qHe = 1;
      }
    }
  }

  /** Infanterie besetzt ein Haus: jede Gruppe in ein eigenes, nahe gelegenes Haus */
  orderGarrison(units: Unit[], hi: number) {
    const m = this.map;
    const inf = units.filter((u) => !u.dead && u.state !== "routed" && !u.armored && u.def.category !== "art" && u.def.mobility === "foot");
    const taken = new Set<number>();
    for (const u of inf.sort((a, b) => a.id - b.id)) {
      let best = -1, bd = Infinity;
      m.houses.forEach((h, k) => {
        if (h.ruin || h.kind === "barn" || taken.has(k)) return;
        const d = Math.hypot(h.x - m.houses[hi].x, h.y - m.houses[hi].y);
        if (d < 70 && d < bd) {
          bd = d;
          best = k;
        }
      });
      if (best < 0) best = hi;
      taken.add(best);
      u.order = { type: "move" };
      u.dig = null;
      this.setPath(u, { x: m.houses[best].x, y: m.houses[best].y });
    }
    const rest = units.filter((u) => !inf.includes(u));
    if (rest.length) this.orderMove(rest, { x: m.houses[hi].x, y: m.houses[hi].y + 20 });
    return inf.length > 0;
  }

  /** In welchem Haus die Gruppe überwiegend sitzt (-1: keinem) */
  unitHouse(u: Unit): number {
    const cnt = new Map<number, number>();
    for (const s of u.men) if (s.state === "ok" && s.cover >= 0) {
      const hi = this.cover.points[s.cover].house;
      if (hi >= 0) cnt.set(hi, (cnt.get(hi) ?? 0) + 1);
    }
    let best = -1, bn = 0;
    for (const [hi, n] of cnt) if (n > bn) {
      bn = n;
      best = hi;
    }
    return best;
  }

  /** Haus verlassen: zur eigenen Seite hin hinaus, hinter das Haus */
  orderLeaveHouse(units: Unit[]) {
    for (const u of units) {
      const hi = this.unitHouse(u);
      if (hi < 0) continue;
      const h = this.map.houses[hi], hq = this.map.hq[u.side];
      const a = Math.atan2(hq.y - h.y, hq.x - h.x);
      const r = Math.max(h.w, h.h) / 2 + 8;
      this.orderMove([u], { x: h.x + Math.cos(a) * r, y: h.y + Math.sin(a) * r });
    }
  }

  /** Haus an einem Weltpunkt (keine Ruinen) */
  houseAt(x: number, y: number): number {
    return this.map.houses.findIndex((h) => {
      if (h.ruin) return false;
      const ca = Math.cos(h.a), sa = Math.sin(h.a);
      const lx = (x - h.x) * ca + (y - h.y) * sa, ly = -(x - h.x) * sa + (y - h.y) * ca;
      return Math.abs(lx) < h.w / 2 + 1 && Math.abs(ly) < h.h / 2 + 1;
    });
  }

  private kill(u: Unit) {
    u.dead = true;
    if (u.lorry) {
      this.sides[u.side].morale -= 0.5;
      if (u.side === this.player) this.log("Nachschublastwagen verloren!", u.side);
      return;
    }
    if (u.armored) this.sides[u.side].morale -= RULES.vehicleLoss;
    for (const s of u.men) if (s.state === "wounded" || s.state === "stable") this.addBody(u, s);
    this.sides[u.side].lost += u.def.cost;
    this.sides[enemyOf(u.side)].destroyed += u.def.cost;
    if (u.armored) this.bailOut(u);
    if (u.armored) {
      this.fx.push({ kind: "wreck", x0: u.x, y0: u.y, x1: u.x, y1: u.y, t0: this.time, dur: 1e9, r: 10, hit: true, side: u.side, defId: u.def.id, heading: u.heading });
      for (let k = 0; k < 4; k++) {
        const a = u.heading + (k * Math.PI) / 2;
        this.cover.add({ x: u.x + Math.cos(a) * 6, y: u.y + Math.sin(a) * 6, q: 0.35, qHe: 0.5, nx: -Math.cos(a), ny: -Math.sin(a), kind: "wreck" });
      }
    }
    const who = u.side === this.player ? "Verloren" : "Vernichtet";
    this.log(`${who}: ${u.def.name}`, u.side);
  }

  private los(a: Unit, b: Unit): boolean {
    const key = a.id < b.id ? a.id * 100000 + b.id : b.id * 100000 + a.id;
    let v = this.losCache.get(key);
    if (v === undefined) {
      v = lineOfSight(this.map, a.x, a.y, b.x, b.y) && !(this.smokes.length && this.smokeBlocks(a.x, a.y, b.x, b.y));
      this.losCache.set(key, v);
    }
    return v;
  }

  /** Entdeckungsdistanz: Wie nah muss ein Beobachter sein, um diese Einheit zu sehen? */
  detectRange(observer: Unit, target: Unit): number {
    let c = target.def.stealth * CONCEAL[terrainAt(this.map, target.x, target.y)];
    if (target.moving) c *= 1.25;
    if (this.time - target.lastFired < 4) c *= 1.8;
    if (target.armored && target.moving) c *= 1.2; // Motorenlärm
    if (!target.armored) c *= 1 - 0.35 * target.coverRatio; // Hecken und Mauern verbergen
    // Panzer: mit offenem Luk sieht der Kommandant viel mehr als durch die Winkelspiegel
    const eye = observer.armored ? (observer.cmdrLost ? 0.62 : observer.unbuttoned ? 1.12 : 0.78) : 1;
    return Math.max(60, observer.def.vision * eye * Math.min(1.2, c));
  }

  private updateSpotting() {
    for (const b of this.buildings) {
      const enemy: Nation = b.side === "DE" ? "PL" : "DE";
      if (!b.seen?.[enemy] && this.units.some((u) => u.side === enemy && Math.hypot(u.x - b.x, u.y - b.y) < 250)) b.seen = { ...b.seen, [enemy]: true };
    }
    for (const side of ["DE", "PL"] as Nation[]) {
      const obs = this.units.filter((u) => u.side === side);
      for (const t of this.units) {
        if (t.side === side) continue;
        let seen = false;
        const was = t.visible[side];
        for (const o of obs) {
          const d = Math.hypot(o.x - t.x, o.y - t.y);
          if (d > o.def.vision * 1.4) continue;
          if (d <= this.detectRange(o, t) && this.los(o, t)) {
            seen = true;
            if (!was && this.phase === "battle") this.shout(o, t.armored ? "tank" : "contact");
            break;
          }
        }
        t.visible[side] = seen;
        if (seen) t.lastSeen[side] = { t: this.time, x: t.x, y: t.y };
      }
    }
  }

  /** Wirksamkeit einer Waffe gegen ein Ziel (0 = sinnlos) */
  effectiveness(w: Weapon, shooter: Unit, t: Unit, d: number): number {
    if (t.armored) {
      const pen = w.ap * (1 - 0.35 * d / w.range);
      const arm = this.facingArmor(shooter, t);
      return pen >= arm ? w.dmg / t.def.strength : 0;
    }
    return w.he * (w.squad ? shooter.ratio : 1) + w.supp * 0.02;
  }

  facingArmor(shooter: { x: number; y: number }, t: Unit): number {
    const a = Math.atan2(shooter.y - t.y, shooter.x - t.x);
    return Math.abs(angleDiff(a, t.heading)) < Math.PI / 4 ? t.def.armor.front : t.def.armor.side;
  }

  private updateTargets() {
    for (const u of this.units) {
      const forced = u.order.type === "attack" ? this.get(u.order.target) : undefined;
      for (const ws of u.weapons) {
        ws.target = -1;
        if (ws.w.indirect) continue;
        let best = -1, bestScore = 0;
        for (const t of this.units) {
          if (t.side === u.side || !t.visible[u.side]) continue;
          const d = Math.hypot(t.x - u.x, t.y - u.y);
          if (d > ws.w.range) continue;
          const eff = this.effectiveness(ws.w, u, t, d);
          if (eff <= 0) continue;
          if (!this.los(u, t)) continue;
          let score = eff / (0.3 + d / ws.w.range);
          if (forced === t) score *= 100;
          if (score > bestScore) {
            bestScore = score;
            best = t.id;
          }
        }
        ws.target = best;
      }
    }
  }

  private updateMorale(u: Unit, dt: number) {
    const calm = this.time - u.lastShotAt > 5;
    u.supp = Math.max(0, u.supp - (calm ? 7 : 1.5) * dt);
    if (u.armored) u.supp = Math.min(u.supp, RULES.routed - 1);
    if (u.state === "routed") {
      if (u.supp < RULES.rallied) {
        u.state = "ok";
        u.path = [];
        u.order = { type: "none" };
        if (u.side === this.player) this.log(`${u.def.short} hat sich wieder gesammelt.`, u.side);
      }
      return;
    }
    if (u.supp >= RULES.routed) {
      this.shout(u, "retreat");
      u.state = "routed";
      u.order = { type: "none" };
      const home = this.map.entries[u.side].reduce((a, b) => (Math.hypot(b.x - u.x, b.y - u.y) < Math.hypot(a.x - u.x, a.y - u.y) ? b : a));
      // nur ein Stück zurückweichen, nicht bis an den Kartenrand
      const dx = home.x - u.x, dy = home.y - u.y, l = Math.hypot(dx, dy) || 1;
      this.setPath(u, { x: u.x + (dx / l) * Math.min(l, 350), y: u.y + (dy / l) * Math.min(l, 350) });
      if (u.side === this.player) this.log(`${u.def.short} weicht zurück!`, u.side);
      return;
    }
    const ns = u.supp >= RULES.pinned ? "pinned" : "ok";
    if (ns === "pinned" && u.state === "ok") this.shout(u, "cover");
    u.state = ns;
  }

  addSmoke(x: number, y: number, kind: Smoke["kind"], r?: number) {
    const spec = kind === "grenade" ? { r: 7, dur: 45, dens: 1 } : kind === "fire" ? { r: 6, dur: 22, dens: 0.55 } : { r: r ?? 5, dur: 8, dens: 0.4 };
    this.smokes.push({ x, y, r: r ?? spec.r, t0: this.time, dur: spec.dur, dens: spec.dens, kind });
    if (this.smokes.length > 120) this.smokes.splice(0, this.smokes.length - 120);
  }

  /** Lage, Grösse und Dichte einer Wolke jetzt (oder null, wenn verflogen) */
  smokeNow(s: Smoke): { x: number; y: number; r: number; d: number } | null {
    const age = this.time - s.t0;
    if (age < 0 || age > s.dur) return null;
    const f = age / s.dur;
    const ramp = s.kind === "grenade" ? Math.min(1, age / 2.5) : Math.min(1, age / 0.6);
    const fade = f > 0.65 ? 1 - (f - 0.65) / 0.35 : 1;
    const drift = s.kind === "grenade" ? 0.35 : 1;
    return { x: s.x + WIND.x * age * drift, y: s.y + WIND.y * age * drift, r: s.r * (1 + f * (s.kind === "grenade" ? 0.9 : 1.6)), d: s.dens * ramp * fade };
  }

  /** Nimmt Rauch die Sicht zwischen zwei Punkten? */
  smokeBlocks(ax: number, ay: number, bx: number, by: number): boolean {
    let sum = 0;
    const dx = bx - ax, dy = by - ay, l2 = dx * dx + dy * dy || 1;
    for (const s of this.smokes) {
      const n = this.smokeNow(s);
      if (!n || n.d < 0.05) continue;
      const t = Math.max(0, Math.min(1, ((n.x - ax) * dx + (n.y - ay) * dy) / l2));
      const d = Math.hypot(ax + dx * t - n.x, ay + dy * t - n.y);
      if (d >= n.r) continue;
      sum += n.d * 1.6 * (1 - (d / n.r) ** 2);
      if (sum >= 1) return true;
    }
    return false;
  }

  /** Handgranate werfen (Flugzeit nach Weite) */
  throwGrenade(u: Unit, x0: number, y0: number, x1: number, y1: number) {
    const d = Math.hypot(x1 - x0, y1 - y0);
    this.grenades.push({ x0, y0, x1, y1, t0: this.time, dur: 0.8 + d * 0.035, side: u.side, warned: false, stick: u.side === "DE" });
    u.shoutAt = Math.min(u.shoutAt, this.time - 4);
    this.shout(u, "throw");
  }

  /** Flug, Warnung («Granate!» – wer sie sieht, wirft sich weg) und Explosion */
  private updateGrenades() {
    if (!this.grenades.length) return;
    const left: Grenade[] = [];
    for (const g of this.grenades) {
      const k = (this.time - g.t0) / g.dur;
      if (!g.warned && k > 0.35) {
        g.warned = true;
        for (const u of this.units) {
          if (u.side === g.side || u.armored || u.dead) continue;
          let near = false;
          for (const s of u.men) {
            if (s.state !== "ok") continue;
            const d = Math.hypot(s.x - g.x1, s.y - g.y1);
            if (d > 7) continue;
            near = true;
            if (this.rng.next() > 0.7 || (s.daze && s.daze > this.time)) continue;
            diveAway(this, s, g.x1, g.y1, g.t0 + g.dur + 0.6);
          }
          if (near) {
            u.shoutAt = Math.min(u.shoutAt, this.time - 4);
            this.shout(u, "grenade");
          }
        }
      }
      if (k >= 1) {
        this.fx.push({ kind: "boom", x0: g.x1, y0: g.y1, x1: g.x1, y1: g.y1, t0: this.time, dur: 0.4, r: GRENADE.aoe!, hit: true, side: g.side });
        blast(this, g.x1, g.y1, GRENADE, g.side);
        this.damageHouses(g.x1, g.y1, 4);
      } else left.push(g);
    }
    this.grenades = left;
  }

  /** Ein Soldat der Einheit ruft etwas (höchstens alle 4 s je Einheit) */
  shout(u: Unit, kind: Shout["kind"]) {
    if (this.time - u.shoutAt < 4 || u.lorry) return;
    u.shoutAt = this.time;
    const men = u.men.filter((m) => m.state === "ok");
    const s = men.length ? men[Math.floor(this.rng.next() * men.length)] : null;
    this.shouts.push({ x: s ? s.x : u.x, y: s ? s.y : u.y, side: u.side, kind, t: this.time });
    if (this.shouts.length > 80) this.shouts.splice(0, this.shouts.length - 80);
  }

  private updateOrder(u: Unit) {
    if (u.order.type !== "attack" || u.state === "routed") return;
    const t = this.get(u.order.target);
    if (!t || t.dead) {
      u.order = { type: "none" };
      u.path = [];
      return;
    }
    const d = Math.hypot(t.x - u.x, t.y - u.y);
    const range = Math.max(...u.def.weapons.filter((w) => !w.indirect).map((w) => w.range), 0);
    const canShoot = t.visible[u.side] && d <= range * 0.9 && this.los(u, t);
    if (canShoot) {
      u.path = [];
    } else if (this.time >= u.repathAt) {
      u.repathAt = this.time + 2;
      const p = t.visible[u.side] ? t : t.lastSeen[u.side];
      if (p) this.setPath(u, { x: p.x, y: p.y });
    }
  }

  /** Fahrwerte; ohne Eintrag nach Bewegungsklasse */
  driveOf(u: Unit): Drive {
    const d = drive(u.def.id);
    if (d) return d;
    const mob = u.def.mobility;
    return { acc: mob === "track" ? 0.6 : 0.8, brake: 2, pivot: mob === "track" ? 0.45 : 0, radius: mob === "wheel" ? 8 : 0, turret: 0.3, sway: 1 };
  }

  private isVehicle(u: Unit) {
    return u.armored || u.lorry !== null || (u.def.mobility === "wheel" && u.def.look.kind !== "moto");
  }

  private move(u: Unit, dt: number) {
    if (this.isVehicle(u)) return this.moveVehicle(u, dt);
    if (isCrew(u) && (u.def.mobility === "towed")) return this.moveGun(u, dt);
    if (!u.path.length) {
      u.moving = false;
      u.v = 0;
      u.setupLeft = Math.max(0, u.setupLeft - dt);
      return;
    }
    u.moving = true;
    u.setupLeft = u.def.setup;
    const p = u.path[0];
    const dx = p.x - u.x, dy = p.y - u.y;
    const d = Math.hypot(dx, dy);
    const terr = terrainAt(this.map, u.x, u.y);
    let v = u.def.speed * Math.max(0.15, SPEED_FACTOR[u.def.mobility][terr]);
    if (u.state === "pinned") v *= 0.5;
    if (u.state === "routed") v *= 1.25;
    // Infanterie unter Feuer geht sprungweise vor und kommt langsamer voran
    else if (u.def.mobility === "foot" && this.time - u.lastShotAt < 5) v *= 0.75;
    u.v = v;
    const stepLen = v * dt;
    u.heading = Math.atan2(dy, dx);
    if (d <= stepLen) {
      u.x = p.x;
      u.y = p.y;
      u.path.shift();
      if (!u.path.length && u.order.type === "move") u.order = { type: "none" };
    } else {
      u.x += (dx / d) * stepLen;
      u.y += (dy / d) * stepLen;
    }
  }

  /** Fahrzeuge: beschleunigen, bremsen, vor Kurven langsamer werden, mit Wendekreis bzw. auf der Stelle drehen */
  private moveVehicle(u: Unit, dt: number) {
    const dr = this.driveOf(u);
    const tracked = u.def.mobility === "track";
    const terr = terrainAt(this.map, u.x, u.y);
    const tf = Math.max(0.15, SPEED_FACTOR[u.def.mobility][terr]);
    let vt = 0;
    let turnWant: number | null = null;
    const immob = this.time < u.immobUntil;
    if (u.path.length) {
      const p = u.path[0];
      const dx = p.x - u.x, dy = p.y - u.y;
      const dist = Math.hypot(dx, dy);
      let rest = dist;
      for (let i = 1; i < Math.min(u.path.length, 6); i++) rest += Math.hypot(u.path[i].x - u.path[i - 1].x, u.path[i].y - u.path[i - 1].y);
      if (u.path.length > 6) rest += 200;
      // Wegpunkt im Haus (z. B. Ziel auf ein Haus geklickt): überspringen bzw. davor anhalten
      if (u.path.length > 1 && housesNear(this.map, p.x, p.y, 8).some((k) => houseGap(this.map.houses[k], p.x, p.y, 2).g < 0)) {
        u.path.shift();
        return;
      }
      // Rückwärts: kurzes Stück nach hinten oder von der KI befohlen (Front bleibt beim Feind)
      const toP = Math.atan2(dy, dx);
      const wantRev = u.reverse || (Math.abs(angleDiff(toP, u.heading)) > 2.3 && rest < 70);
      if (wantRev !== u.reversing && u.v < 0.3) u.reversing = wantRev;
      const modeOk = wantRev === u.reversing;
      const want = u.reversing ? toP + Math.PI : toP;
      turnWant = want;
      const diff = Math.abs(angleDiff(want, u.heading));
      let vmax = u.def.speed * tf;
      if (u.reversing) vmax *= tracked ? 0.32 : 0.4; // Rückwärtsgang: Pz IV etwa 5 km/h
      if (u.state === "pinned") vmax *= 0.6;
      if (this.cmdrOut(u)) vmax *= 0.85; // ohne Kommandant zögerlicher
      vt = Math.min(vmax, Math.sqrt(2 * dr.brake * 0.8 * Math.max(0, rest - 1.5)));
      // vor der nächsten Kurve abbremsen
      if (u.path.length > 1) {
        const q = u.path[1];
        const turnNext = Math.abs(angleDiff(Math.atan2(q.y - p.y, q.x - p.x), want));
        const vc = vmax * Math.max(0.25, 1 - turnNext / 1.7);
        vt = Math.min(vt, Math.sqrt(vc * vc + 2 * dr.brake * 0.8 * Math.max(0, dist - 5)));
      }
      // schief zur Fahrtrichtung: Kette hält an und dreht, Räder fahren langsam den Bogen
      if (tracked) vt = Math.min(vt, vmax * Math.max(0, 1 - Math.max(0, diff - 0.35) / 0.7));
      else vt = Math.min(vt, Math.max(1.2, vmax * (1 - diff / 1.6)));
      if (this.time < u.haltUntil || immob || !modeOk) vt = 0;
      // Wegpunkt erreicht? (auch knapp vorbei oder innerhalb des Wendekreises)
      const mdir = u.reversing ? u.heading + Math.PI : u.heading;
      const ahead = dx * Math.cos(mdir) + dy * Math.sin(mdir);
      const reach = Math.max(2.5, u.v * dt * 2);
      const last = u.path.length === 1;
      if (dist < reach || (ahead < 0 && dist < (last ? 4 : 10)) || (!tracked && dist < dr.radius * 0.9 && diff > 1.1)) {
        u.path.shift();
        if (!u.path.length && u.order.type === "move") u.order = { type: "none" };
      }
    } else {
      u.setupLeft = Math.max(0, u.setupLeft - dt);
      // stehende Fahrzeuge drehen die Front zum Ziel (nur auf der Stelle drehende Ketten)
      if (tracked && u.v < 0.3) {
        const tid = u.weapons.find((w) => w.target >= 0)?.target;
        const t = tid !== undefined ? this.get(tid) : undefined;
        if (t) turnWant = Math.atan2(t.y - u.y, t.x - u.x);
      }
    }
    // Vorausschau: hinter einem Fahrzeug oder Geschütz abbremsen; wer länger festsitzt, weicht rechts aus
    const me = bodyOf(u);
    if (me && (vt > 0 || u.v > 0.05)) {
      const dir = u.reversing ? u.heading + Math.PI : u.heading;
      const look = (u.v * u.v) / (2 * dr.brake) + 5;
      // Vorausschau alle 0,15 s neu; dazwischen um die gefahrene Strecke verkürzt
      if (this.time >= u.lookAt || u.lookRev !== u.reversing) {
        u.lookAt = this.time + 0.15;
        u.lookRev = u.reversing;
        u.lookOdo = u.odo;
        u.lookFa = freeAhead(me, this.collBodies, dir, look);
        u.lookHa = houseAhead(me, this.map, dir, look);
      }
      const moved = Math.abs(u.odo - u.lookOdo);
      const fa0 = u.lookFa.who ? { free: Math.max(0, u.lookFa.free - moved), who: u.lookFa.who } : u.lookFa;
      // Verklemmt (zwei Wagen blockieren sich gegenseitig): dieses eine Hindernis kurz übergehen, das Auflösen schiebt sie auseinander
      const fa = fa0.who && this.time < u.ghostUntil && fa0.who.id === u.ghostId ? { free: look, who: null } : fa0;
      // Hauswand voraus: abbremsen und einen neuen Weg um das Haus suchen; klappt das nicht, ein Stück zurück
      const ha = u.lookHa.k >= 0 ? { free: Math.max(0, u.lookHa.free - moved), k: u.lookHa.k } : u.lookHa;
      // Hauswand voraus: langsam heran, die Wand schiebt das Fahrzeug seitlich entlang (siehe resolve)
      if (ha.k >= 0) vt = Math.min(vt, Math.max(1.2, Math.sqrt(2 * dr.brake * Math.max(0, ha.free - 0.4))));
      // kein Fortschritt zum nächsten Wegpunkt: neu planen, später ein Stück zurücksetzen und neu planen
      if (u.path.length) {
        const dNow = Math.hypot(u.path[0].x - u.x, u.path[0].y - u.y);
        if (dNow < u.progD - 1 || u.path[0] !== u.progP) {
          u.progD = dNow;
          u.progP = u.path[0];
          u.houseT = 0;
        } else u.houseT += dt;
        if (u.houseT > 4 && this.time >= u.repathAt && this.time >= u.immobUntil) {
          u.repathAt = this.time + 3;
          const goal = u.path[u.path.length - 1];
          if (u.houseT > 9) {
            const bx = u.x - Math.cos(dir) * 8, by = u.y - Math.sin(dir) * 8;
            this.setPath(u, goal);
            u.path.unshift({ x: bx, y: by });
            u.houseT = 0;
          } else this.setPath(u, goal);
          u.progD = Infinity;
        }
      }
      if (fa.who) {
        vt = Math.min(vt, Math.sqrt(2 * dr.brake * Math.max(0, fa.free - 0.6)));
        const other = fa.who.id >= 0 ? this.get(fa.who.id) : undefined;
        const otherStill = fa.who.id < 0 || !other || other.v < 0.5;
        u.blockedT = Math.max(0, u.blockedT + (vt < 0.4 ? dt : -dt));
        // entgegenkommend? Dann beide sofort rechts ausweichen
        const headOn = !!other && other.v > 0.5 && Math.cos(angleDiff(other.reversing ? other.heading + Math.PI : other.heading, dir)) < -0.5;
        // fast am Ziel und zugestellt: hier ist gut genug (Parkplatz am Depot, Sammelraum)
        const goal = u.path[u.path.length - 1];
        if (goal && u.blockedT > 2.5 && Math.hypot(goal.x - u.x, goal.y - u.y) < me.a + me.r + 22) {
          u.path = [];
          if (u.order.type === "move") u.order = { type: "none" };
          u.blockedT = 0;
        } else if (u.blockedT > 6) {
          u.ghostId = fa.who.id;
          u.ghostUntil = this.time + 5;
          u.blockedT = 0;
        } else if (u.path.length && !u.path[0].detour && u.blockedT > (headOn ? 0.6 : otherStill ? 2 : 4) && this.time >= u.detourTry) {
          u.detourTry = this.time + 3;
          const o = fa.who;
          const off = me.r + o.r + Math.max(o.a, me.a) * 0.6 + 2;
          const past = o.a + o.r + me.a + me.r + 3;
          const ca = Math.cos(dir), sa = Math.sin(dir);
          for (const side of [1, -1]) {
            // rechts vorbei (Rechtsverkehr), sonst links
            const rx = -sa * side, ry = ca * side;
            const p1 = { x: o.x + rx * off - ca * (o.a * 0.5), y: o.y + ry * off - sa * (o.a * 0.5) };
            const p2 = { x: o.x + rx * off + ca * past, y: o.y + ry * off + sa * past };
            const ok = (p: Point) =>
              SPEED_FACTOR[u.def.mobility][terrainAt(this.map, p.x, p.y)] > 0 &&
              !this.collBodies.some((b) => b.id !== u.id && b.id !== o.id && Math.hypot(b.x - p.x, b.y - p.y) < b.a + b.r + me.r) &&
              !housesNear(this.map, p.x, p.y, me.r + 3).some((k) => houseGap(this.map.houses[k], p.x, p.y, me.r + 1).g < 0);
            if (ok(p1) && ok(p2)) {
              u.reversing = false;
              u.path.unshift({ ...p1, detour: true }, { ...p2, detour: true });
              break;
            }
          }
        }
      } else u.blockedT = Math.max(0, u.blockedT - dt);
      // eigene oder fremde Männer vor dem Fahrzeug: im Schritttempo, damit sie zur Seite gehen können
      if (vt > 2 && me && this.time >= u.menAt) {
        u.menAt = this.time + 0.3;
        let men = false;
        for (const o of this.units) {
          if (o.dead || o === u || !o.men.length || Math.abs(o.x - u.x) > 45 || Math.abs(o.y - u.y) > 45) continue;
          for (const m of o.men) {
            if (m.state !== "ok") continue;
            const ahead = (m.x - u.x) * Math.cos(dir) + (m.y - u.y) * Math.sin(dir);
            if (ahead < 0 || ahead > me.a + me.r + 8) continue;
            if (pointGap(me, m.x, m.y, 0.5).g < 2.5) { men = true; break; }
          }
          if (men) break;
        }
        u.menAhead = men;
      }
      if (u.menAhead && vt > 2) {
        vt = 2;
      }
    }
    // Geschwindigkeit: Trägheit, im weichen Gelände zieht der Motor schwächer
    const accel = dr.acc * (0.45 + 0.55 * tf);
    const v0 = u.v;
    if (vt > u.v) u.v = Math.min(vt, u.v + accel * dt);
    else u.v = Math.max(vt, u.v - dr.brake * dt);
    const a = (u.v - v0) / Math.max(dt, 1e-3);
    // Lenken
    let rate = 0;
    if (turnWant !== null) {
      const diff = angleDiff(turnWant, u.heading);
      if (tracked) rate = dr.pivot * (u.v < 1 ? 1 : 0.7) * (u.def.speed > 0 ? Math.max(0.5, 1 - u.v / (u.def.speed * 2.5)) : 1);
      else rate = u.v / Math.max(2, dr.radius);
      if (tracked && u.path.length === 0 && u.v >= 0.3) rate = 0;
      if (immob) rate = 0;
      const turn = Math.max(-rate * dt, Math.min(rate * dt, diff));
      u.heading += turn;
      rate = turn / Math.max(dt, 1e-3);
    }
    // Vorwärts entlang der eigenen Fahrtrichtung
    const step = u.v * dt;
    const sgn = u.reversing ? -1 : 1;
    if (!u.path.length && u.v < 0.05) u.reversing = false;
    if (step > 0) {
      const nx = u.x + Math.cos(u.heading) * step * sgn, ny = u.y + Math.sin(u.heading) * step * sgn;
      if (SPEED_FACTOR[u.def.mobility][terrainAt(this.map, nx, ny)] > 0) {
        u.x = nx;
        u.y = ny;
      } else {
        // Hindernis (Fluss): anhalten; Ketten drehen weiter, Räder rangieren langsam zum Wegpunkt
        u.v = 0;
        const p = u.path[0];
        if (p && !tracked) {
          const dd = Math.hypot(p.x - u.x, p.y - u.y) || 1;
          u.x += ((p.x - u.x) / dd) * 0.8 * dt;
          u.y += ((p.y - u.y) / dd) * 0.8 * dt;
          u.heading += angleDiff(Math.atan2(p.y - u.y, p.x - u.x), u.heading) * Math.min(1, dt * 0.6);
        }
      }
      u.odo += step * sgn;
    }
    u.acc = a;
    u.moving = (u.path.length > 0 && !immob) || u.v > 0.3;
    if (u.moving) u.setupLeft = u.def.setup;
    if (u.def.mobility === "track" && u.v > 0.5 && (u.crushAt = (u.crushAt ?? 0) - dt) <= 0) {
      u.crushAt = 0.3;
      this.crushFences(u);
    }
    // Aufbau nickt beim Anfahren (Bug hoch) und beim Bremsen (Bug runter), wankt in Kurven und auf Feldern
    const rough = terr === 0 ? 1 : terr === 1 ? 1.6 : 0.3;
    const bump = u.v > 0.5 ? Math.sin(u.odo * 1.3 + u.id) * Math.sin(u.odo * 0.37) * 0.012 * rough : 0;
    this.spring(u, a * sgn * 0.03 * dr.sway + bump * dr.sway, u.v * sgn * rate * 0.035 * dr.sway, dt);
    // Kommandant: offen, solange es ruhig ist; unter Feuer oder mit feindlicher Infanterie in der Nähe zu
    if (u.armored) {
      let close = this.time - u.lastShotAt < 15;
      if (!close && this.time - u.btnAt > 1) {
        u.btnAt = this.time;
        for (const e of this.units) {
          if (e.side === u.side || e.armored || !e.visible[u.side] || e.lorry) continue;
          if (Math.hypot(e.x - u.x, e.y - u.y) < 150) { close = true; break; }
        }
        u.infClose = close;
      } else if (!close) close = u.infClose;
      u.unbuttoned = !close && !u.cmdrLost;
    }
  }

  /** Besatzung eines abgeschossenen Fahrzeugs: wer überlebt, steigt aus und schlägt sich zum HQ durch */
  private bailOut(u: Unit) {
    const crew = u.def.crew ?? 3;
    // Brand oder Munitionsexplosion: oft kommt niemand heraus
    const n = this.rng.next() < 0.35 ? 0 : Math.max(0, Math.min(crew, Math.round(crew * this.rng.range(0.3, 0.9))));
    if (!n) return;
    const def = ALL_UNITS.find((d) => d.id === (u.side === "DE" ? "de_besatzung" : "pl_zaloga"));
    if (!def) return;
    const c = this.spawn(def, u.side, u.x - Math.cos(u.heading) * 4, u.y - Math.sin(u.heading) * 4);
    const alive = c.men.slice(0, n);
    for (const m of c.men.slice(n)) m.state = "gone";
    c.men = alive;
    c.strength = n;
    c.supp = 70;
    this.setPath(c, this.map.hq[u.side]);
    c.order = { type: "move" };
    if (u.side === this.player) this.log(`${u.def.short}: ${n} Mann der Besatzung ausgestiegen.`, u.side);
  }

  /** ausgestiegene Besatzungen: zurück zum HQ, dort gehen sie wieder in den Männerpool */
  private crews() {
    for (const u of this.units) {
      if (u.dead || (u.def.id !== "de_besatzung" && u.def.id !== "pl_zaloga")) continue;
      const hq = this.map.hq[u.side];
      if (Math.hypot(u.x - hq.x, u.y - hq.y) < 45) {
        this.sides[u.side].men += u.men.filter((m) => m.state === "ok").length;
        u.dead = true;
      } else if (!u.path.length && u.state !== "routed" && this.time >= u.repathAt) {
        u.repathAt = this.time + 5;
        this.setPath(u, hq);
        u.order = { type: "move" };
      }
    }
  }

  /** Panzerangst: Infanterie ohne Panzerabwehr wird in der Nähe feindlicher Panzer unruhig (1939 oft entscheidend) */
  private tankFear() {
    for (const u of this.units) {
      if (u.armored || u.lorry || u.def.mobility === "towed" || u.state === "routed") continue;
      if (u.def.weapons.some((w) => w.ap >= 20)) continue;
      let f = 0;
      for (const t of this.units) {
        if (t.side === u.side || !t.armored || !t.visible[u.side] || t.def.weapons.every((w) => w.ap < 8)) continue;
        const d = Math.hypot(t.x - u.x, t.y - u.y);
        if (d < 200) f = Math.max(f, 1 - d / 200);
      }
      // allein reicht das nicht zum Festnageln, aber es macht empfindlich für Beschuss
      if (f > 0 && u.supp < RULES.pinned - 8) u.supp = Math.min(RULES.pinned - 8, u.supp + 6 * f);
    }
  }

  /** Kommandant ausgefallen */
  cmdrOut(u: Unit) {
    return u.cmdrLost;
  }

  private spring(u: Unit, pT: number, rT: number, dt: number) {
    const w0 = 5.5, z = 0.32;
    const n = Math.max(1, Math.ceil(dt / 0.02)), h = dt / n;
    for (let i = 0; i < n; i++) {
      u.pitchV += ((pT - u.pitch) * w0 * w0 - 2 * z * w0 * u.pitchV) * h;
      u.pitch += u.pitchV * h;
      u.rollV += ((rT - u.roll) * w0 * w0 - 2 * z * w0 * u.rollV) * h;
      u.roll += u.rollV * h;
    }
    u.pitch = Math.max(-0.08, Math.min(0.08, u.pitch));
    u.roll = Math.max(-0.06, Math.min(0.06, u.roll));
  }

  /** Geschütze: kurze Strecken schiebt die Bedienung, weite Strecken nach dem Aufprotzen am Gespann bzw. Wagen */
  private moveGun(u: Unit, dt: number) {
    const dr = this.driveOf(u);
    if (!u.path.length) {
      if (u.limbered) {
        // Abprotzen: Gespann ab, Holme spreizen
        u.limbered = false;
        u.limberLeft = dr.limber ?? 0;
        u.setupLeft = u.def.setup;
        u.limbering = false;
      }
      if (u.limberLeft > 0) {
        u.limberLeft = Math.max(0, u.limberLeft - dt);
        u.moving = false;
        u.v = 0;
        return;
      }
      u.moving = false;
      u.v = 0;
      u.setupLeft = Math.max(0, u.setupLeft - dt);
      return;
    }
    let rest = 0;
    let px = u.x, py = u.y;
    for (const q of u.path) {
      rest += Math.hypot(q.x - px, q.y - py);
      px = q.x;
      py = q.y;
    }
    // Aufprotzen für weitere Wege
    if (!u.limbered && dr.team && rest > 70) {
      if (u.limberLeft <= 0 && !u.moving) {
        u.limberLeft = dr.limber ?? 10;
        u.limbering = true;
      }
      u.limberLeft -= dt;
      u.moving = false;
      u.setupLeft = u.def.setup;
      if (u.limberLeft > 0) return;
      u.limberLeft = 0;
      u.limbered = true;
    }
    u.moving = true;
    u.setupLeft = u.def.setup;
    const p = u.path[0];
    const dx = p.x - u.x, dy = p.y - u.y;
    const d = Math.hypot(dx, dy);
    const terr = terrainAt(this.map, u.x, u.y);
    const tf = Math.max(0.15, SPEED_FACTOR.towed[terr]);
    const want = Math.atan2(dy, dx);
    let vt: number;
    if (u.limbered) {
      vt = (dr.towSpeed ?? u.def.speed) * tf;
      vt = Math.min(vt, Math.sqrt(2 * 1.2 * Math.max(0, rest - 1)));
      // Gespann fährt Bögen
      const diff = angleDiff(want, u.heading);
      const rate = Math.max(0.15, u.v / 6);
      u.heading += Math.max(-rate * dt, Math.min(rate * dt, diff));
      vt = Math.min(vt, Math.max(0.8, vt * (1 - Math.abs(diff) / 1.6)));
    } else {
      // die Bedienung schiebt: Holme vorn, langsam, dreht mühsam
      vt = (dr.push ?? 1) * Math.max(0.3, SPEED_FACTOR.foot[terr]);
      if (u.state === "pinned") vt *= 0.3;
      const diff = angleDiff(want, u.heading);
      const rate = (dr.shift ?? 0.3) * 2;
      u.heading += Math.max(-rate * dt, Math.min(rate * dt, diff));
      if (Math.abs(diff) > 0.6) vt *= 0.3;
    }
    if (vt > u.v) u.v = Math.min(vt, u.v + 0.5 * dt);
    else u.v = Math.max(vt, u.v - 1.5 * dt);
    const step = u.v * dt;
    if (d <= Math.max(step, 1.5)) {
      u.path.shift();
      if (!u.path.length && u.order.type === "move") u.order = { type: "none" };
    }
    const nx = u.x + Math.cos(u.heading) * step, ny = u.y + Math.sin(u.heading) * step;
    if (SPEED_FACTOR.towed[terrainAt(this.map, nx, ny)] > 0) {
      u.x = nx;
      u.y = ny;
    } else {
      u.x += (dx / (d || 1)) * step * 0.5;
      u.y += (dy / (d || 1)) * step * 0.5;
    }
    u.odo += step;
  }

  /** gewünschte Rohrrichtung: aktuelles Ziel, Feuerbefehl, Angriffsziel oder letztes Steilfeuerziel */
  private aimWant(u: Unit): Point | null {
    const tid = u.weapons.find((ws) => ws.target >= 0 && !ws.w.indirect)?.target;
    const t = tid !== undefined ? this.get(tid) : undefined;
    if (t) return t;
    if (u.order.type === "fire") return { x: u.order.x, y: u.order.y };
    if (u.order.type === "attack") {
      const a = this.get(u.order.target);
      if (a) return a;
    }
    return u.aimPt;
  }

  /** Turm schwenken bzw. Geschütz richten; ausserhalb des Seitenrichtbereichs werden die Holme umgesetzt */
  private updateAim(u: Unit, dt: number) {
    const dr = this.driveOf(u);
    const gun = isCrew(u) && dr.arc !== undefined;
    if (!u.armored && !gun) return;
    const p = this.aimWant(u);
    const turnTo = (want: number, rate: number) => {
      const d = angleDiff(want, u.aim);
      u.aim += Math.max(-rate * dt, Math.min(rate * dt, d));
    };
    // Rohrerhöhung: flach im Direktschuss, im Steilfeuer nach der Entfernung
    const ind = u.weapons.find((ws) => ws.w.indirect);
    let elWant = 0;
    if (p && ind) {
      const d = Math.hypot(p.x - u.x, p.y - u.y);
      if (u.def.look.kind === "mortar") elWant = Math.PI / 2 - 0.5 * Math.asin(Math.min(1, (9.81 * d) / (211 * 211)));
      else elWant = 0.5 * Math.asin(Math.min(1, (9.81 * d * 1.6) / ((dr.v0 ?? 450) ** 2)));
    }
    if (u.armored) {
      if (dr.turret > 0) turnTo(p ? Math.atan2(p.y - u.y, p.x - u.x) : u.heading, dr.turret);
      else u.aim = u.heading;
      return;
    }
    // Geschütz
    if (u.moving || u.limbered || u.limberLeft > 0) {
      u.aim = u.heading;
      u.shifting = false;
      u.aimEl += (0 - u.aimEl) * Math.min(1, dt * 0.5);
      return;
    }
    u.aimEl += Math.max(-0.05 * dt, Math.min(0.05 * dt, elWant - u.aimEl));
    if (!p) {
      u.shifting = false;
      turnTo(u.heading, dr.turret);
      return;
    }
    const want = Math.atan2(p.y - u.y, p.x - u.x);
    const rel = angleDiff(want, u.heading);
    const arc = dr.arc!;
    if (Math.abs(rel) > arc * 0.95) {
      // Holme umsetzen: die ganze Lafette dreht, langsam, und es wird nicht geschossen
      u.shifting = true;
      const r = dr.shift ?? 0.2;
      u.heading += Math.max(-r * dt, Math.min(r * dt, rel));
      u.setupLeft = Math.max(u.setupLeft, Math.min(4, u.def.setup * 0.4));
    } else u.shifting = false;
    const relAim = Math.max(-arc, Math.min(arc, angleDiff(want, u.heading)));
    turnTo(u.heading + relAim, dr.turret);
  }

  /** Waffe gerichtet? Kleine Toleranz für Turm und Lafette; feste Rumpfwaffen haben einen kleinen Seitenbereich */
  aimedAt(u: Unit, x: number, y: number) {
    const dr = this.driveOf(u);
    const gun = isCrew(u) && dr.arc !== undefined;
    if (!u.armored && !gun) return true;
    if (gun && (u.shifting || u.limbered || u.limberLeft > 0)) return false;
    const want = Math.atan2(y - u.y, x - u.x);
    const tol = u.armored && dr.turret === 0 ? 0.3 : 0.05;
    return Math.abs(angleDiff(want, u.aim)) < tol;
  }



  private fire(u: Unit, dt: number) {
    if (u.state === "routed") return;
    for (const ws of u.weapons) {
      ws.cooldown -= dt;
      if (ws.cooldown > 0 || ws.ammo <= 0) continue;
      if (u.setupLeft > 0) continue;
      if (ws.w.indirect) {
        if (u.moving) continue;
        const p = this.indirectTarget(u, ws.w);
        if (!p) continue;
        u.aimPt = p;
        if (!this.aimedAt(u, p.x, p.y)) continue;
        this.shootIndirectFrom(u, ws, p);
      } else {
        if (ws.target < 0) continue;
        const forced = u.order.type === "attack" && u.order.target === ws.target;
        if (u.holdFire && !forced) continue;
        const t = this.get(ws.target);
        if (!t || t.dead) continue;
        if (!this.aimedAt(u, t.x, t.y)) continue;
        // Kanone: aus dem kurzen Halt schiessen (KI und Angriffsbefehl); MG feuern auch in der Fahrt
        const main = ws.w.ap >= 20 || ws.w.he >= 0.4;
        if (main && u.moving && (u.side !== this.player || u.order.type === "attack")) {
          if (this.time >= u.nextHalt) {
            u.haltUntil = this.time + 3.5;
            u.nextHalt = this.time + 11;
          }
          if (this.time < u.haltUntil && u.v > 0.4) continue;
        }
        this.shootDirectFrom(u, ws, t);
      }
      ws.cooldown = (60 / ws.w.rof) * this.rng.range(0.8, 1.2);
    }
  }

  private indirectTarget(u: Unit, w: Weapon): Point | null {
    if (u.order.type === "fire") {
      const d = Math.hypot(u.order.x - u.x, u.order.y - u.y);
      return d <= w.range && d >= (w.minRange ?? 0) ? { x: u.order.x, y: u.order.y } : null;
    }
    if (u.holdFire && u.order.type !== "attack") return null;
    let best: Unit | null = null, bestScore = 0;
    for (const t of this.units) {
      if (t.side === u.side || !t.visible[u.side]) continue;
      const d = Math.hypot(t.x - u.x, t.y - u.y);
      if (d > w.range || d < (w.minRange ?? 0)) continue;
      // Steilfeuer lohnt sich vor allem gegen stehende Infanterie und Geschütze
      let score = t.armored ? 0.2 : 1;
      if (!t.moving) score *= 1.5;
      if (u.order.type === "attack" && u.order.target === t.id) score *= 100;
      score /= 0.5 + d / w.range;
      if (score > bestScore) {
        bestScore = score;
        best = t;
      }
    }
    return best ? { x: best.x, y: best.y } : null;
  }

  /** Direktfeuer aus (ox, oy). share = Anteil des Schützen an der Gruppenfeuerkraft */
  shootDirectFrom(u: Unit, ws: WeaponState, t: Unit, ox = u.x, oy = u.y, share = 1, moving = u.moving) {
    const w = ws.w;
    const d = Math.hypot(t.x - ox, t.y - oy);
    let acc = w.acc * (1 - 0.55 * d / w.range);
    // Einschiessen: Kanonen treffen mit jedem Schuss auf dasselbe Ziel besser
    if (w.he >= 1 || w.ap >= 30) {
      ws.streak = ws.lastT === t.id && !moving ? Math.min(3, (ws.streak ?? 0) + 1) : 0;
      ws.lastT = t.id;
      acc *= 1 + 0.18 * (ws.streak ?? 0);
    }
    if (u.armored && u.cmdrLost) acc *= 0.85;
    if (moving) acc *= u.armored ? 0.5 : 0.35;
    acc *= 1 - u.supp / 160;
    if (t.def.stealth < 0.5) acc *= 0.85; // kleine Ziele
    u.lastFired = this.time;
    if (u.def.mobility === "towed" && share >= 1) this.smokes.push({ x: u.x + Math.cos(u.aim) * 4, y: u.y + Math.sin(u.aim) * 4, r: 3.5, t0: this.time, dur: 4, dens: 0.08, kind: "dust" });
    t.lastShotAt = this.time;
    ws.ammo -= 1;
    const big = w.he >= 1 || w.ap >= 30;

    if (t.armored) {
      const cover = COVER[terrainAt(this.map, t.x, t.y)];
      acc *= Math.sqrt(cover.hit);
      if (t.moving) acc *= 0.8;
      const hit = this.rng.next() < acc;
      this.fx.push({ kind: "tracer", x0: ox, y0: oy, x1: t.x + this.rng.range(-4, 4), y1: t.y + this.rng.range(-4, 4), t0: this.time, dur: big ? 0.25 : 0.12, r: big ? 2 : 1, hit, side: u.side });
      if (!hit) return;
      const pen = w.ap * (1 - 0.35 * d / w.range);
      const through = pen >= this.facingArmor({ x: ox, y: oy }, t);
      if (through) {
        t.strength -= w.dmg;
        t.supp += 20;
        if (big) this.fx.push({ kind: "boom", x0: t.x, y0: t.y, x1: t.x, y1: t.y, t0: this.time, dur: 0.5, r: 8, hit: true, side: u.side });
      } else {
        t.supp += big ? 6 : 0.5;
      }
      // Kette oder Laufwerk getroffen: steht, bis die Besatzung es geflickt hat
      if (big && t.strength > 0.01 && this.time >= t.immobUntil && this.rng.next() < (through ? 0.22 : 0.07)) {
        t.immobUntil = this.time + this.rng.range(40, 75);
        t.path = [];
        if (t.side === this.player) this.log(`${t.def.short}: ${t.def.mobility === "track" ? "Kette getroffen" : "Fahrwerk beschädigt"}, Reparatur läuft.`, t.side);
      }
      // MG-Feuer auf einen Kommandanten im offenen Luk
      if (!big && t.unbuttoned && !t.cmdrLost && this.rng.next() < 0.05) {
        t.cmdrLost = true;
        t.unbuttoned = false;
        if (t.side === this.player) this.log(`${t.def.short}: Kommandant ausgefallen.`, t.side);
      }
      if (t.strength <= 0.01 && !t.dead) u.kills++;
      return;
    }
    const r = shootSoft(this, { x: ox, y: oy, side: u.side }, t, w, acc, share);
    this.fx.push({ kind: "tracer", x0: ox, y0: oy, x1: r.x + this.rng.range(-2, 2), y1: r.y + this.rng.range(-2, 2), t0: this.time, dur: big ? 0.25 : 0.12, r: big ? 2 : 1, hit: r.hit, side: u.side });
    if (w.aoe) this.fx.push({ kind: "boom", x0: r.x, y0: r.y, x1: r.x, y1: r.y, t0: this.time, dur: 0.4, r: w.aoe, hit: true, side: u.side });
    if (w.aoe && w.aoe >= 10) {
      this.addCrater(r.x, r.y, 0.8 + w.aoe * 0.08, this.time);
      this.addSmoke(r.x, r.y, "dust", w.aoe * 0.4);
      this.damageHouses(r.x, r.y, w.aoe);
    } else if (big && !w.squad) {
      // auch kleine Kanonen schlagen Löcher in Wände
      this.damageHouses(r.x, r.y, Math.max(w.aoe ?? 0, 5));
    }
    if (t.strength <= 0 && !t.dead) u.kills++;
  }

  shootIndirectFrom(u: Unit, ws: WeaponState, p: Point) {
    const w = ws.w;
    const d = Math.hypot(p.x - u.x, p.y - u.y);
    const disp = 8 + 0.02 * d;
    const ix = p.x + this.rng.gauss() * disp;
    const iy = p.y + this.rng.gauss() * disp;
    const aoe = w.aoe ?? 10;
    ws.ammo -= 1;
    u.lastFired = this.time;
    this.fx.push({ kind: "muzzle", x0: u.x, y0: u.y, x1: ix, y1: iy, t0: this.time, dur: 0.3, r: 4, hit: false, side: u.side });
    // Mündungsknall wirbelt Staub auf und verrät die Stellung (Feldgeschütze, nicht Granatwerfer)
    if (u.def.mobility === "towed") this.smokes.push({ x: u.x + Math.cos(u.aim) * 6, y: u.y + Math.sin(u.aim) * 6, r: 5, t0: this.time, dur: 5, dens: 0.12, kind: "dust" });
    const tImpact = this.time + Math.min(3, d / 600);
    this.fx.push({ kind: "boom", x0: ix, y0: iy, x1: ix, y1: iy, t0: tImpact, dur: 0.7, r: aoe, hit: true, side: u.side });
    this.addCrater(ix, iy, 0.8 + aoe * 0.08, tImpact);
    if (aoe >= 10) this.smokes.push({ x: ix, y: iy, r: aoe * 0.45, t0: tImpact, dur: 9, dens: 0.35, kind: "dust" });
    this.damageHouses(ix, iy, aoe);
    if (ws.ammo === 0 && u.side === this.player) this.log(`${u.def.short}: keine Munition mehr.`, u.side);
    // gepanzerte Ziele: Volltreffer von oben
    for (const t of this.units) {
      if (t.side === u.side || t.dead || !t.armored) continue;
      const dd = Math.hypot(t.x - ix, t.y - iy);
      if (dd > aoe * 3) continue;
      t.lastShotAt = this.time;
      if (dd < aoe * 0.25 && w.ap >= t.def.armor.top) t.strength -= w.dmg;
      t.supp += w.supp * 0.3 * (1 - dd / (3 * aoe));
      if (t.strength <= 0.01 && !t.dead) u.kills++;
    }
    // Soldaten: Splitter einzeln
    blast(this, ix, iy, w, u.side);
  }

  // ------------------------------------------------------------ Soldaten

  get lethality() {
    return RULES.lethality;
  }

  nextSoldierId() {
    return this.soldierSeq++;
  }

  indirectTargetFor(u: Unit, w: Weapon) {
    return this.indirectTarget(u, w);
  }

  /** Bedrohungsrichtung: zum nächsten sichtbaren Feind, sonst Marschrichtung */
  private updateThreat(u: Unit) {
    let best: Unit | null = null, bd = 1200;
    for (const t of this.units) {
      if (t.side === u.side || !t.visible[u.side]) continue;
      const d = Math.hypot(t.x - u.x, t.y - u.y);
      if (d < bd) {
        bd = d;
        best = t;
      }
    }
    if (u.order.type === "fire") u.threat = Math.atan2(u.order.y - u.y, u.order.x - u.x);
    else if (best) u.threat = Math.atan2(best.y - u.y, best.x - u.x);
    else if (u.moving) u.threat = u.heading;
  }

  /** Treffer auf einen Soldaten: tot oder verwundet */
  casualty(u: Unit, s: Soldier) {
    if (s.state !== "ok") return;
    if (this.rng.next() < 0.45) this.soldierDies(u, s, "gefallen");
    else {
      s.state = "wounded";
      u.shoutAt = Math.min(u.shoutAt, this.time - 4);
      this.shout(u, "medic");
      s.bleed = this.rng.range(90, 115); // Defilade: rund 104 s
      s.rescue = 0;
      if (s.cover >= 0) {
        const c = this.cover.points[s.cover];
        if (c.occ === s.id) c.occ = 0;
        s.cover = -1;
      }
      u.supp += 6;
    }
    u.strength = u.men.filter(able).length;
  }

  soldierDies(u: Unit, s: Soldier, _why: string) {
    s.state = "dead";
    if (s.cover >= 0) {
      const c = this.cover.points[s.cover];
      if (c.occ === s.id) c.occ = 0;
      s.cover = -1;
    }
    this.addBody(u, s);
    this.sides[u.side].morale -= RULES.manLoss;
    u.supp += 10;
    for (const o of this.units) if (o !== u && o.side === u.side && Math.hypot(o.x - u.x, o.y - u.y) < 40) o.supp += 3;
    u.strength = u.men.filter(able).length;
  }

  private bodies = 0;
  addBody(u: Unit, s: Soldier) {
    this.fx.push({ kind: "body", x0: s.x, y0: s.y, x1: s.x, y1: s.y, t0: this.time, dur: 1200, r: 1, hit: false, side: u.side, heading: s.face + this.rng.range(-1, 1) });
    if (++this.bodies > 500) {
      const i = this.fx.findIndex((f) => f.kind === "body");
      if (i >= 0) this.fx.splice(i, 1);
      this.bodies--;
    }
  }

  /** Soldaten neu aufstellen (nach Umstellen in der Aufstellungsphase) */
  regroup(u: Unit) {
    placeMen(this, u);
  }

  // ------------------------------------------------------------ Orte, Stützpunkte, Nachschub, Moral

  private refreshOwner(z: Zone) {
    const prev = z.owner;
    z.owner = z.base && z.base.built >= 1 ? z.base.side : null;
    if (z.owner && z.owner !== prev) z.supply = findPath(this.map, "wheel", this.map.hq[z.owner], z.site);
    if (!z.owner) z.supply = [];
  }

  isEngineer(u: Unit) {
    return u.def.fn === "UCE---";
  }

  /** Darf hier ein Stützpunkt gebaut werden? (grüne Fläche im Ort wie in Defilade) */
  cannotPlaceBase(side: Nation, z: Zone, x: number, y: number): string | null {
    if (z.base && z.base.side !== side) return "feindlicher Stützpunkt im Ort";
    if (z.base && z.base.built > 0) return "schon ein Stützpunkt im Ort";
    if (Math.hypot(x - z.x, y - z.y) > z.r * 0.9) return "nur innerhalb des Orts";
    const t = terrainAt(this.map, x, y);
    if (t !== 0 && t !== 2) return "nur auf offenem Gelände oder im Ort";
    if (this.map.houses.some((h) => Math.hypot(h.x - x, h.y - y) < Math.max(h.w, h.h) / 2 + 10)) return "zu nah an einem Haus";
    if (this.map.roads.some((r) => r.some((p, i) => i > 0 && distSeg(x, y, r[i - 1], p) < 10))) return "auf der Strasse";
    if (this.buildings.some((b) => Math.hypot(b.x - x, b.y - y) < 25)) return "zu nah an einem Gebäude";
    return null;
  }

  /** Pioniere bauen in einem Ort einen Stützpunkt, an der gewählten Stelle oder einer freien nahe der Ortsmitte */
  orderBuildBase(units: Unit[], z: Zone, at?: Point): boolean {
    const eng = units.filter((u) => this.isEngineer(u) && u.state !== "routed");
    if (!eng.length) return false;
    const side = eng[0].side;
    if (z.base && z.base.side !== side) return false;
    if (!z.base || z.base.built === 0) {
      let p = at;
      if (p && this.cannotPlaceBase(side, z, p.x, p.y)) return false;
      if (!p) {
        if (!this.cannotPlaceBase(side, z, z.site.x, z.site.y)) p = z.site;
        for (let t = 0; t < 60 && !p; t++) {
          const a = this.rng.range(0, Math.PI * 2), d = this.rng.range(10, z.r * 0.7);
          const q = { x: z.x + Math.cos(a) * d, y: z.y + Math.sin(a) * d };
          if (!this.cannotPlaceBase(side, z, q.x, q.y)) p = q;
        }
      }
      if (!p) return false;
      z.site = { x: p.x, y: p.y };
      if (!z.base) z.base = { side, built: 0, capture: 0, capBy: null };
    }
    if (side === this.player) this.log(`Stützpunkt in ${z.name} geplant.`, side);
    this.orderMove(eng, { x: z.site.x + 14, y: z.site.y + 10 });
    return true;
  }

  private near(side: Nation | null, x: number, y: number, r: number, filter: (u: Unit) => boolean = () => true) {
    return this.units.filter((u) => (side === null || u.side === side) && !u.lorry && u.state !== "routed" && u.def.category !== "art" && Math.hypot(u.x - x, u.y - y) < r && filter(u));
  }

  private updateTowns(dt: number) {
    for (const z of this.map.zones) {
      const b = z.base;
      if (!b) continue;
      const enemy = b.side === "DE" ? "PL" : "DE";
      // Einnehmen nur mit Truppen direkt am Stützpunkt, die nicht niedergehalten sind;
      // verteidigt ist er, solange eigene Truppen im Umkreis von 60 m stehen
      const attackers = this.near(enemy, z.site.x, z.site.y, RULES.siteRadius, (u) => u.state === "ok" && !u.moving);
      const defenders = this.near(b.side, z.site.x, z.site.y, RULES.siteRadius * 2);
      // Bau: Pioniere am Bauplatz, kein Feind in der Nähe
      if (b.built < 1) {
        const eng = defenders.filter((u) => this.isEngineer(u)).length;
        const helpers = defenders.length - eng;
        const threat = this.near(enemy, z.site.x, z.site.y, 120).length;
        if (eng && !threat) {
          b.built = Math.min(1, b.built + (dt / RULES.buildTime) * (1 + 0.5 * (eng - 1) + 0.2 * helpers));
          if (b.built >= 1) {
            this.refreshOwner(z);
            this.log(`Stützpunkt in ${z.name} (${z.id}) fertig: ${b.side === "DE" ? "Deutschland" : "Polen"}`, b.side);
          }
        }
      }
      // Einnahme: Angreifer am Stützpunkt und kein Verteidiger mehr
      if (attackers.length && !defenders.length) {
        if (b.capture === 0 && b.side === this.player) this.log(`${z.name} wird angegriffen! Verteidiger zum Stützpunkt.`, b.side);
        b.capture += dt;
        b.capBy = enemy;
        if (b.capture >= RULES.captureTime) {
          if (b.built >= 1) {
            if (b.takenAt === undefined || this.time - b.takenAt > 90) this.sides[b.side].morale -= RULES.baseLoss;
            this.log(`${z.name} (${z.id}) eingenommen durch ${enemy === "DE" ? "Deutschland" : "Polen"}`, enemy);
            // eingenommener Stützpunkt wechselt die Seite
            z.base = { side: enemy, built: 1, capture: 0, capBy: null, takenAt: this.time };
          } else {
            this.log(`Bau in ${z.name} zerstört.`, enemy);
            z.base = null;
          }
          this.refreshOwner(z);
        }
      } else {
        b.capture = Math.max(0, b.capture - dt * 2);
        if (!b.capture) b.capBy = null;
      }
    }
  }

  private lorryTimers = new Map<string, number>();

  /** Nachschub: Lastwagen fahren vom HQ zu jedem eigenen Stützpunkt, liefern Versorgung und Munition */
  private logistics(dt: number) {
    for (const z of this.map.zones) {
      if (!z.owner) continue;
      const key = z.id + z.owner;
      const t = (this.lorryTimers.get(key) ?? RULES.lorryEvery * 0.3) - dt;
      if (t > 0) {
        this.lorryTimers.set(key, t);
        continue;
      }
      this.lorryTimers.set(key, RULES.lorryEvery);
      const def = unitById(z.owner === "DE" ? "de_lkw" : "pl_lkw");
      const hq = this.map.hq[z.owner];
      const u = this.spawn(def, z.owner, hq.x, hq.y);
      u.lorry = z.id;
      u.holdFire = true;
      u.path = z.supply.length ? z.supply.slice(1) : findPath(this.map, "wheel", hq, z.site);
      u.order = { type: "move" };
    }
    for (const u of this.units) {
      if (!u.lorry || u.dead) continue;
      const z = this.map.zones.find((q) => q.id === u.lorry)!;
      if (u.path.length) continue;
      if (z.owner === u.side && Math.hypot(u.x - z.site.x, u.y - z.site.y) < 40) {
        this.sides[u.side].points += RULES.lorryLoad;
        for (const o of this.units) {
          if (o.side !== u.side || Math.hypot(o.x - z.site.x, o.y - z.site.y) > 200) continue;
          for (const ws of o.weapons) if (ws.w.ammo) ws.ammo = Math.min(ws.w.ammo, ws.ammo + Math.ceil(ws.w.ammo / 3));
        }
      }
      u.dead = true; // abgeladen bzw. umgekehrt
    }
  }

  /** Lastwagen pro Minute je Seite (für die Anzeige) */
  lorryIncome(side: Nation) {
    return this.map.zones.filter((z) => z.owner === side).length * RULES.lorryLoad * (60 / RULES.lorryEvery);
  }

  /** Gruppen in der Nähe von HQ oder Stützpunkt füllen sich auf (Männer und Versorgung) */
  private refill() {
    for (const u of this.units) {
      if (u.armored || u.lorry || this.time < u.refillAt) continue;
      if (this.time - u.lastShotAt < 15) continue;
      const hq = this.map.hq[u.side];
      const atBase = Math.hypot(u.x - hq.x, u.y - hq.y) < 150 || this.map.zones.some((z) => z.owner === u.side && Math.hypot(u.x - z.site.x, u.y - z.site.y) < 80);
      if (!atBase) continue;
      // Handgranaten und Nebel auffüllen
      if (u.men.length && u.def.mobility === "foot" && u.def.category !== "art") {
        for (const m of u.men) if (m.state === "ok" && m.gren === 0 && (u.def.category === "inf" || u.def.category === "recon") && u.def.weapons[m.weapon]?.squad) m.gren = 1;
        u.smoke = 2;
      }
      const missing = u.men.filter((m) => m.state === "dead" || m.state === "gone").length;
      if (!missing) continue;
      const st = this.sides[u.side];
      if (st.men < 1 || st.points < 2) continue;
      const slot = u.men.find((m) => m.state === "dead" || m.state === "gone")!;
      slot.state = "ok";
      slot.x = u.x;
      slot.y = u.y;
      slot.cover = -1;
      slot.dig = -1;
      slot.rescue = 0;
      st.men -= 1;
      st.points -= 2;
      u.strength = u.men.filter(able).length;
      u.refillAt = this.time + 6;
    }
  }

  private updateMoraleSides() {
    for (const side of ["DE", "PL"] as Nation[]) {
      const st = this.sides[side];
      const enemy: Nation = side === "DE" ? "PL" : "DE";
      // Ab 10 Minuten: Wer weniger Stützpunkte hat, verliert laufend Moral
      if (this.time > RULES.bleedStart) {
        const own = this.map.zones.filter((z) => z.owner === side).length;
        const their = this.map.zones.filter((z) => z.owner === enemy).length;
        if (their > own) st.morale -= ((their - own) * RULES.bleedPerBase) / 60;
      }
      // Feind am eigenen HQ
      const hq = this.map.hq[side];
      if (this.near(enemy, hq.x, hq.y, 120).length && !this.near(side, hq.x, hq.y, 120).length) {
        st.morale -= RULES.hqLoss / 60;
      }
      st.morale = Math.max(0, st.morale);
    }
    const de = this.sides.DE.morale, pl = this.sides.PL.morale;
    if (de <= 0 || pl <= 0) {
      this.log(`Die Armee ${de <= 0 ? "des Deutschen Reiches" : "Polens"} ist gebrochen.`);
      this.end(de <= 0 ? "PL" : "DE");
    } else if (this.time >= RULES.maxTime) this.end(de > pl ? "DE" : pl > de ? "PL" : "draw");
  }

  private end(w: Nation | "draw") {
    this.phase = "ended";
    this.winner = w;
    this.log(w === "draw" ? "Unentschieden." : `Sieg für ${w === "DE" ? "Deutschland" : "Polen"}.`);
  }

  /** Hilfsfunktion für UI und KI */
  cellTerrain(x: number, y: number) {
    const [cx, cy] = cellOf(this.map, x, y);
    return this.map.terrain[cy * this.map.w + cx];
  }
}

function distSeg(x: number, y: number, a: Point, b: Point) {
  const vx = b.x - a.x, vy = b.y - a.y, l2 = vx * vx + vy * vy || 1;
  const t = Math.max(0, Math.min(1, ((x - a.x) * vx + (y - a.y) * vy) / l2));
  return Math.hypot(x - (a.x + vx * t), y - (a.y + vy * t));
}
