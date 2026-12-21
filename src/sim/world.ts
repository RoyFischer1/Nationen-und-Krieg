// Spielzustand und Simulation.
//
// Ein Simulationsschritt (step) läuft in dieser Reihenfolge ab:
//  1. Einkommen gutschreiben
//  2. alle 0,5 s: Aufklärung (wer sieht wen) und Zielwahl
//  3. für jede Einheit: Moral erholen, bewegen, feuern
//  4. jede Sekunde: Kontrollzonen auswerten, Siegpunkte vergeben, Sieg prüfen
//  5. zerstörte Einheiten entfernen
// Die Simulation kennt keine Grafik, darum läuft sie auch in Tests ohne Browser.

import { isArmored, type Nation, type UnitDef, type Weapon } from "../data/types";
import { ALL_UNITS, unitById } from "../data/units1939";
import { COVER, CONCEAL, SPEED_FACTOR, T, cellOf, elevAt, generateMap, lineOfSight, ruinHouse, terrainAt, type GameMap, type Point } from "./map";
import { findPath } from "./pathfinding";
import { Rng } from "./rng";

export const RULES = {
  /** Szenario: Die Wehrmacht greift mit mehr Kräften an, Polen verteidigt näher an den Dörfern */
  deployBudget: { DE: 1000, PL: 850 } as Record<Nation, number>,
  incomePerSec: { DE: 0.55, PL: 0.45 } as Record<Nation, number>,
  scoreToWin: 1500,
  timeLimit: 25 * 60,
  spotInterval: 0.5,
  pinned: 60,
  routed: 100,
  rallied: 40,
  /** Verlustfaktor gegen ungepanzerte Ziele, um die Gefechte zu beschleunigen */
  lethality: 1.5,
};

export type UnitState = "ok" | "pinned" | "routed";

export interface WeaponState {
  w: Weapon;
  cooldown: number;
  ammo: number;
  target: number; // Einheiten-ID oder -1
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
  path: Point[] = [];
  order: Order = { type: "none" };
  weapons: WeaponState[];
  setupLeft = 0;
  moving = false;
  lastFired = -99;
  lastShotAt = -99;
  /** zuletzt im Rumpf-in-Deckung beschossen (Spielzeit) */
  hullDownAt = -99;
  holdFire = false;
  dead = false;
  /** sichtbar für die jeweilige Seite */
  visible: Record<Nation, boolean> = { DE: false, PL: false };
  lastSeen: Record<Nation, { t: number; x: number; y: number } | null> = { DE: null, PL: null };
  repathAt = 0;
  /** frei für die KI */
  ai: { task: string; until: number; dest: Point | null } = { task: "", until: 0, dest: null };
  kills = 0;
  /** Rückzug zum Hauptquartier (wie CoH): schneller, weniger Verluste, kein Feuer */
  retreating = false;

  constructor(id: number, def: UnitDef, side: Nation, x: number, y: number) {
    this.id = id;
    this.def = def;
    this.side = side;
    this.x = x;
    this.y = y;
    this.heading = side === "DE" ? 0 : Math.PI;
    this.strength = def.strength;
    this.weapons = def.weapons.map((w) => ({ w, cooldown: 0, ammo: w.ammo ?? Infinity, target: -1 }));
  }
  get armored() {
    return isArmored(this.def);
  }
  get ratio() {
    return this.strength / this.def.strength;
  }
  /** Veteranenstufe 0–3 nach Abschüssen (wie CoH) */
  get vet() {
    return this.kills >= 9 ? 3 : this.kills >= 5 ? 2 : this.kills >= 2 ? 1 : 0;
  }
  get maxRange() {
    return Math.max(...this.def.weapons.map((w) => w.range));
  }
}

/** Wrack eines zerstörten Fahrzeugs (bleibt liegen, blockiert aber nicht) */
export interface Wreck {
  x: number;
  y: number;
  t0: number;
  side: Nation;
  defId: string;
  heading: number;
  aim: number;
}

/** Granattrichter: bleiben liegen und geben Infanterie Deckung */
export interface Crater {
  x: number;
  y: number;
  r: number;
  t0: number;
}

/**
 * Waffenklasse für Darstellung und Ton:
 * 0 Gewehr, 1 Maschinengewehr, 2 Maschinenkanone, 3 Panzer- oder Pakgranate, 4 Sprenggranate gross, 5 Flammenwerfer
 */
export function weaponClass(w: Weapon): number {
  if (w.name.startsWith("Flamm")) return 5;
  if ((w.aoe ?? 0) >= 10) return 4;
  if (w.ap >= 25 && w.rof <= 16) return 3;
  if (w.ap >= 18) return 2;
  if (w.squad || w.rof < 18) return w.ap >= 20 ? 3 : 0;
  return 1;
}

/** Ereignisse für die Darstellung. Die Simulation schreibt sie, der Renderer liest und leert sie. */
export type SimEvent =
  | { k: "shot"; t: number; id: number; side: Nation; x0: number; y0: number; x1: number; y1: number; cls: number; res: "miss" | "hit" | "pen" | "bounce"; armored: boolean }
  | { k: "launch"; t: number; id: number; x: number; y: number; tx: number; ty: number; cls: number }
  | { k: "impact"; t: number; x: number; y: number; r: number; building: boolean }
  | { k: "kill"; t: number; id: number; x: number; y: number; armored: boolean; defId: string; heading: number }
  | { k: "collapse"; t: number; house: number; x: number; y: number }
  | { k: "burn"; t: number; house: number; x: number; y: number };

export interface SideState {
  points: number;
  score: number;
  ai: boolean;
  lost: number;
  destroyed: number;
}

export interface WorldOptions {
  seed?: number;
  player: Nation | null;
}

export const enemyOf = (n: Nation): Nation => (n === "DE" ? "PL" : "DE");

const angleDiff = (a: number, b: number) => {
  let d = a - b;
  while (d > Math.PI) d -= 2 * Math.PI;
  while (d < -Math.PI) d += 2 * Math.PI;
  return d;
};

export class World {
  readonly map: GameMap;
  readonly rng: Rng;
  readonly player: Nation | null;
  units: Unit[] = [];
  time = 0;
  phase: "setup" | "battle" | "ended" = "setup";
  winner: Nation | "draw" | null = null;
  sides: Record<Nation, SideState>;
  wrecks: Wreck[] = [];
  craters: Crater[] = [];
  events: SimEvent[] = [];
  private pending: { t: number; x: number; y: number; w: Weapon; side: Nation; shooter: Unit }[] = [];
  messages: { t: number; text: string; side: Nation | null }[] = [];
  private nextId = 1;
  private spotTimer = 0;
  private zoneTimer = 0;
  private losCache = new Map<number, boolean>();

  constructor(opts: WorldOptions) {
    this.rng = new Rng(opts.seed ?? 1939);
    this.map = generateMap(opts.seed ?? 1939);
    this.player = opts.player;
    const mk = (n: Nation): SideState => ({ points: RULES.deployBudget[n], score: 0, ai: opts.player !== n, lost: 0, destroyed: 0 });
    this.sides = { DE: mk("DE"), PL: mk("PL") };
  }

  // ------------------------------------------------------------ Abfragen

  get(id: number): Unit | undefined {
    return this.units.find((u) => u.id === id);
  }

  defsFor(side: Nation): UnitDef[] {
    return ALL_UNITS.filter((d) => d.nation === side);
  }

  inDeployZone(side: Nation, x: number, y: number): boolean {
    const z = this.map.deploy[side];
    return x >= z.x0 && x <= z.x1 && y > 20 && y < this.map.height - 20 && SPEED_FACTOR.foot[terrainAt(this.map, x, y)] > 0;
  }

  log(text: string, side: Nation | null = null) {
    this.messages.push({ t: this.time, text, side });
    if (this.messages.length > 60) this.messages.shift();
  }

  // ------------------------------------------------------------ Kaufen und Aufstellen

  /** In der Aufstellung: Einheit an (x, y) platzieren. Im Gefecht: am Kartenrand nahe y eintreffen lassen. */
  buy(side: Nation, defId: string, x?: number, y?: number): Unit | null {
    const def = unitById(defId);
    if (def.nation !== side || this.sides[side].points < def.cost || this.phase === "ended") return null;
    let px: number, py: number;
    if (this.phase === "setup") {
      if (x === undefined || y === undefined || !this.inDeployZone(side, x, y)) return null;
      px = x;
      py = y;
    } else {
      const entries = this.map.entries[side];
      const e = y === undefined ? this.rng.pick(entries) : entries.reduce((a, b) => (Math.abs(b.y - y) < Math.abs(a.y - y) ? b : a));
      px = e.x + this.rng.range(-15, 15);
      py = e.y + this.rng.range(-25, 25);
    }
    this.sides[side].points -= def.cost;
    const u = new Unit(this.nextId++, def, side, px, py);
    u.setupLeft = this.phase === "setup" ? 0 : def.setup;
    for (const ws of u.weapons) ws.cooldown = this.rng.range(0, 2);
    this.units.push(u);
    if (this.phase === "battle" && side === this.player) this.log(`Verstärkung eingetroffen: ${def.name}`, side);
    return u;
  }

  /** Nur in der Aufstellung: Einheit zurückgeben, Punkte werden erstattet. */
  sell(id: number): boolean {
    const u = this.get(id);
    if (!u || this.phase !== "setup") return false;
    this.sides[u.side].points += u.def.cost;
    this.units = this.units.filter((v) => v !== u);
    return true;
  }

  startBattle() {
    if (this.phase !== "setup") return;
    this.phase = "battle";
    this.log("Das Gefecht beginnt. 1. September 1939.");
  }

  // ------------------------------------------------------------ Befehle

  private formation(n: number, i: number, dirX: number, dirY: number): Point {
    const cols = Math.ceil(Math.sqrt(n));
    const r = Math.floor(i / cols), c = i % cols;
    const sp = 24;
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
      u.retreating = false;
      this.setPath(u, { x: p.x + o.x, y: p.y + o.y });
    });
  }

  orderAttack(units: Unit[], target: Unit) {
    for (const u of units) {
      if (u.dead || u.state === "routed") continue;
      u.retreating = false;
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

  /** Rückzug: Truppe läuft zum nächsten eigenen Eintrittspunkt und frischt dort auf */
  orderRetreat(units: Unit[]) {
    for (const u of units) {
      if (u.dead || u.armored) continue;
      const home = this.home(u);
      u.retreating = true;
      u.state = u.state === "routed" ? "routed" : "ok";
      u.order = { type: "move" };
      this.setPath(u, home);
      if (u.side === this.player) this.log(`${u.def.short}: Rückzug!`, u.side);
    }
  }

  /** nächster eigener Eintrittspunkt, leicht ins Feld versetzt (dort wird aufgefrischt) */
  home(u: Unit): Point {
    const e = this.map.entries[u.side].reduce((a, b) => (Math.hypot(b.x - u.x, b.y - u.y) < Math.hypot(a.x - u.x, a.y - u.y) ? b : a));
    return { x: e.x + (u.side === "DE" ? 40 : -40), y: e.y };
  }

  /** Gebäude besetzen: Infanterie geht ins Haus (eine Gruppe pro Haus, zwei in der Kirche) */
  orderGarrison(units: Unit[], house: number): boolean {
    const h = this.map.houses[house];
    if (!h || h.ruined) return false;
    const inf = units.filter((u) => !u.dead && !u.armored && u.def.mobility === "foot" && u.state !== "routed");
    if (!inf.length) return false;
    const cap = h.kind === "church" ? 2 : 1;
    const inside = this.units.filter((o) => !o.dead && o.side === inf[0].side && this.houseAt(o.x, o.y) === house && !inf.includes(o)).length;
    const n = Math.max(0, cap - inside);
    inf.slice(0, n).forEach((u, i) => {
      const c = h.cells[i % h.cells.length];
      const cx = (c % this.map.w + 0.5) * this.map.cell, cy = (Math.floor(c / this.map.w) + 0.5) * this.map.cell;
      u.order = { type: "move" };
      u.retreating = false;
      this.setPath(u, { x: cx, y: cy });
    });
    if (n < inf.length) this.orderMove(inf.slice(n), { x: h.x, y: h.y + h.h + 10 });
    return n > 0;
  }

  setHoldFire(units: Unit[], hold: boolean) {
    for (const u of units) u.holdFire = hold;
  }

  setPath(u: Unit, p: Point) {
    const mob = u.def.mobility;
    const x = Math.min(this.map.width - 5, Math.max(5, p.x));
    const y = Math.min(this.map.height - 5, Math.max(5, p.y));
    u.path = findPath(this.map, mob, { x: u.x, y: u.y }, { x, y });
  }

  // ------------------------------------------------------------ Simulation

  step(dt: number) {
    if (this.phase !== "battle") return;
    this.time += dt;
    for (const s of ["DE", "PL"] as Nation[]) this.sides[s].points += RULES.incomePerSec[s] * dt;

    this.spotTimer -= dt;
    if (this.spotTimer <= 0) {
      this.spotTimer = RULES.spotInterval;
      this.losCache.clear();
      this.updateSpotting();
      this.updateTargets();
    }

    for (const u of this.units) {
      if (u.dead) continue;
      this.updateMorale(u, dt);
      this.updateRetreat(u, dt);
      this.updateOrder(u);
      this.move(u, dt);
      this.fire(u, dt);
    }

    if (this.pending.length) {
      const due = this.pending.filter((p) => p.t <= this.time);
      if (due.length) {
        this.pending = this.pending.filter((p) => p.t > this.time);
        for (const p of due) this.impact(p);
      }
    }

    this.burnHouses(dt);
    this.zoneTimer -= dt;
    if (this.zoneTimer <= 0) {
      this.zoneTimer = 1;
      this.updateZones();
    }

    for (const u of this.units) {
      if (!u.dead && u.strength <= 0.01) this.kill(u);
    }
    this.units = this.units.filter((u) => !u.dead);
    // ohne Renderer (Tests) nicht unbegrenzt wachsen lassen
    if (this.events.length > 3000) this.events.splice(0, this.events.length - 1500);
  }

  emit(e: SimEvent) {
    this.events.push(e);
  }

  /** Granattrichter bleiben liegen (höchstens 500, die ältesten verschwinden) */
  private addCrater(x: number, y: number, r: number, t0: number) {
    this.craters.push({ x, y, r, t0 });
    if (this.craters.length > 500) this.craters.shift();
  }

  /** Sprengwirkung auf Gebäude im Radius. Einsturz: Trümmer, Verluste bei Besatzung. */
  private blast(x: number, y: number, radius: number, amount: number) {
    const m = this.map;
    const hit = new Set<number>();
    for (let dy = -radius; dy <= radius; dy += m.cell / 2)
      for (let dx = -radius; dx <= radius; dx += m.cell / 2) {
        if (dx * dx + dy * dy > radius * radius) continue;
        const [cx, cy] = cellOf(m, x + dx, y + dy);
        const b = m.bldg[cy * m.w + cx];
        if (b >= 0) hit.add(b);
      }
    for (const b of hit) {
      const h = m.houses[b];
      if (h.ruined) continue;
      h.hp -= amount;
      // Strohdächer fangen Feuer
      if (!h.burning && h.roof === "thatch" && h.hp > 0 && this.rng.next() < Math.min(0.6, amount / 25)) {
        h.burning = true;
        this.emit({ k: "burn", t: this.time, house: b, x: h.x, y: h.y });
      }
      if (h.hp <= 0) this.collapse(b);
    }
  }

  /** Brennende Gebäude verlieren laufend Strukturpunkte, die Besatzung wird niedergehalten */
  private burnHouses(dt: number) {
    const m = this.map;
    m.houses.forEach((h, b) => {
      if (!h.burning || h.ruined) return;
      h.hp -= 1.4 * dt;
      for (const u of this.units) {
        if (u.dead || u.armored || this.houseAt(u.x, u.y) !== b) continue;
        u.supp += 9 * dt;
        u.lastShotAt = this.time;
        u.strength -= 0.02 * dt * u.def.strength;
      }
      if (h.hp <= 0) this.collapse(b);
    });
  }

  private collapse(b: number) {
    const m = this.map, h = m.houses[b];
    ruinHouse(m, h);
    this.emit({ k: "collapse", t: this.time, house: b, x: h.x, y: h.y });
    for (const u of this.units) {
      if (u.dead || u.armored) continue;
      const [ux, uy] = cellOf(m, u.x, u.y);
      if (h.cells.includes(uy * m.w + ux)) {
        u.strength -= Math.max(1, u.def.strength * 0.3);
        u.supp += 70;
        u.lastShotAt = this.time;
      }
    }
    this.log(`${h.kind === "church" ? "Kirche" : h.kind === "barn" ? "Scheune" : "Haus"} eingestürzt`);
  }


  /** Gebäude, in dessen Zellen der Punkt liegt, oder -1 */
  houseAt(x: number, y: number): number {
    const [cx, cy] = cellOf(this.map, x, y);
    return this.map.bldg[cy * this.map.w + cx];
  }

  /**
   * Deckung eines Ziels gegen einen Schützen. Bestimmt durch:
   *  - das Gelände am Standort (Gebäude, Hecke, Wald ...)
   *  - Hindernisse auf den letzten 25 m der Schusslinie (Hecke, Mauerreste, Haus vor dem Ziel)
   *  - Granattrichter, in denen Infanterie liegt
   * Für Steilfeuer zählen nur Standort und Trichter.
   */
  coverFor(shooter: Point | null, t: Unit): { hit: number; dmg: number; supp: number; src: number } {
    const m = this.map;
    const here = terrainAt(m, t.x, t.y);
    const base = COVER[here];
    let hit = base.hit, dmg = base.dmg, supp = base.supp, src = here;
    if (!t.armored) {
      for (const c of this.craters) {
        if (c.t0 > this.time) continue;
        const d = Math.hypot(c.x - t.x, c.y - t.y);
        if (d < c.r * 1.6 + 2) {
          if (0.7 < hit) src = -1;
          hit = Math.min(hit, 0.72);
          dmg = Math.min(dmg, 0.6);
          supp = Math.min(supp, 0.75);
          break;
        }
      }
    }
    if (shooter) {
      const dx = shooter.x - t.x, dy = shooter.y - t.y, l = Math.hypot(dx, dy) || 1;
      for (let s = 4; s <= 25; s += 3) {
        const tt = terrainAt(m, t.x + (dx / l) * s, t.y + (dy / l) * s);
        if (tt === here) continue;
        if (tt === T.HEDGE || tt === T.BUILDING || tt === T.RUIN) {
          const c = tt === T.HEDGE ? COVER[T.HEDGE] : COVER[T.RUIN];
          if (t.armored) {
            if (0.8 < hit) src = tt;
            hit = Math.min(hit, 0.8);
          } else {
            if (c.hit < hit) src = tt;
            hit = Math.min(hit, c.hit);
            dmg = Math.min(dmg, c.dmg);
            supp = Math.min(supp, c.supp);
          }
          break;
        }
      }
    }
    return { hit, dmg, supp, src };
  }

  private kill(u: Unit) {
    u.dead = true;
    this.sides[u.side].lost += u.def.cost;
    this.sides[enemyOf(u.side)].destroyed += u.def.cost;
    if (u.armored) this.wrecks.push({ x: u.x, y: u.y, t0: this.time, side: u.side, defId: u.def.id, heading: u.heading, aim: u.heading + this.rng.range(-1.2, 1.2) });
    this.emit({ k: "kill", t: this.time, id: u.id, x: u.x, y: u.y, armored: u.armored, defId: u.def.id, heading: u.heading });
    const who = u.side === this.player ? "Verloren" : "Vernichtet";
    this.log(`${who}: ${u.def.name}`, u.side);
  }

  private los(a: Unit, b: Unit): boolean {
    const key = a.id < b.id ? a.id * 100000 + b.id : b.id * 100000 + a.id;
    let v = this.losCache.get(key);
    if (v === undefined) {
      v = lineOfSight(this.map, a.x, a.y, b.x, b.y);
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
    // Wer höher steht, sieht weiter
    const dz = elevAt(this.map, observer.x, observer.y) - elevAt(this.map, target.x, target.y);
    const height = 1 + Math.max(0, Math.min(0.35, dz / 50));
    return Math.max(35, observer.def.vision * height * Math.min(1.2, c));
  }

  private updateSpotting() {
    for (const side of ["DE", "PL"] as Nation[]) {
      const obs = this.units.filter((u) => u.side === side);
      for (const t of this.units) {
        if (t.side === side) continue;
        let seen = false;
        for (const o of obs) {
          const d = Math.hypot(o.x - t.x, o.y - t.y);
          if (d > o.def.vision * 1.7) continue;
          if (d <= this.detectRange(o, t) && this.los(o, t)) {
            seen = true;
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
      u.state = "routed";
      u.order = { type: "none" };
      const home = this.map.entries[u.side].reduce((a, b) => (Math.hypot(b.x - u.x, b.y - u.y) < Math.hypot(a.x - u.x, a.y - u.y) ? b : a));
      // nur ein Stück zurückweichen, nicht bis an den Kartenrand
      const dx = home.x - u.x, dy = home.y - u.y, l = Math.hypot(dx, dy) || 1;
      this.setPath(u, { x: u.x + (dx / l) * Math.min(l, 200), y: u.y + (dy / l) * Math.min(l, 200) });
      if (u.side === this.player) this.log(`${u.def.short} weicht zurück!`, u.side);
      return;
    }
    u.state = u.supp >= RULES.pinned ? "pinned" : "ok";
  }

  /**
   * Rückzug und Auffrischung wie bei CoH:
   *  - auf dem Rückzug: Unterdrückung zählt nicht, Gruppe läuft weiter
   *  - am Eintrittspunkt angekommen: Rückzug beendet, Unterdrückung weg
   *  - Infanterie in der Nähe des Eintrittspunkts und 5 s ohne Beschuss ergänzt Verluste,
   *    ein Mann alle 4 s, gegen Punkte (Anteil am Kaufpreis)
   */
  private updateRetreat(u: Unit, dt: number) {
    if (u.armored) return;
    const home = this.home(u);
    const atHome = Math.hypot(home.x - u.x, home.y - u.y) < 70;
    if (u.retreating) {
      u.supp = Math.min(u.supp, RULES.pinned - 1);
      if (u.state === "routed") u.state = "ok";
      if (atHome && !u.path.length) {
        u.retreating = false;
        u.supp = 0;
        u.order = { type: "none" };
      } else if (!u.path.length) this.setPath(u, home);
      return;
    }
    if (atHome && u.strength < u.def.strength && this.time - u.lastShotAt > 5 && !u.moving) {
      const man = (u.def.cost / u.def.strength) * 0.8;
      const sp = this.sides[u.side];
      const rate = dt / 4;
      if (sp.points >= man * rate) {
        sp.points -= man * rate;
        u.strength = Math.min(u.def.strength, u.strength + rate);
      }
    }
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

  private move(u: Unit, dt: number) {
    if (!u.path.length) {
      u.moving = false;
      u.setupLeft = Math.max(0, u.setupLeft - dt);
      // stehende Fahrzeuge drehen die Front zum Ziel
      if (u.armored) {
        const tid = u.weapons.find((w) => w.target >= 0)?.target;
        const t = tid !== undefined ? this.get(tid) : undefined;
        if (t) this.turn(u, Math.atan2(t.y - u.y, t.x - u.x), dt);
      }
      return;
    }
    u.moving = true;
    u.setupLeft = u.def.setup;
    const p = u.path[0];
    const dx = p.x - u.x, dy = p.y - u.y;
    const d = Math.hypot(dx, dy);
    const terr = terrainAt(this.map, u.x, u.y);
    let v = u.def.speed * Math.max(0.15, SPEED_FACTOR[u.def.mobility][terr]);
    // Steigung: bergauf langsamer, besonders für Fahrzeuge
    if (d > 0.1) {
      const grade = (elevAt(this.map, u.x + (dx / d) * 4, u.y + (dy / d) * 4) - elevAt(this.map, u.x, u.y)) / 4;
      const foot = u.def.mobility === "foot" || u.def.mobility === "horse";
      v *= foot ? Math.max(0.7, Math.min(1.06, 1 - grade * 1.5)) : Math.max(0.5, Math.min(1.12, 1 - grade * 3));
    }
    if (u.state === "pinned") v *= 0.5;
    if (u.state === "routed") v *= 1.2;
    if (u.retreating) v *= 1.35;
    const stepLen = v * dt;
    const want = Math.atan2(dy, dx);
    if (u.armored) {
      const diff = Math.abs(angleDiff(want, u.heading));
      this.turn(u, want, dt);
      if (diff > Math.PI / 2) return; // erst wenden
    } else {
      u.heading = want;
    }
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

  private turn(u: Unit, want: number, dt: number) {
    const diff = angleDiff(want, u.heading);
    const rate = 1.4 * dt;
    u.heading += Math.max(-rate, Math.min(rate, diff));
  }

  private fire(u: Unit, dt: number) {
    if (u.state === "routed" || u.retreating) return;
    for (const ws of u.weapons) {
      ws.cooldown -= dt;
      if (ws.cooldown > 0 || ws.ammo <= 0) continue;
      if (u.setupLeft > 0) continue;
      if (ws.w.indirect) {
        if (u.moving) continue;
        const p = this.indirectTarget(u, ws.w);
        if (!p) continue;
        this.shootIndirect(u, ws, p);
      } else {
        if (ws.target < 0) continue;
        const forced = u.order.type === "attack" && u.order.target === ws.target;
        if (u.holdFire && !forced) continue;
        const t = this.get(ws.target);
        if (!t || t.dead) continue;
        this.shootDirect(u, ws, t);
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

  private shootDirect(u: Unit, ws: WeaponState, t: Unit) {
    const w = ws.w;
    const d = Math.hypot(t.x - u.x, t.y - u.y);
    const cover = this.coverFor(u, t);
    let acc = w.acc * (1 - 0.55 * d / w.range) * (1 + 0.1 * u.vet);
    // Höhenvorteil: von oben trifft man besser
    const dz = elevAt(this.map, u.x, u.y) - elevAt(this.map, t.x, t.y);
    acc *= Math.max(0.8, Math.min(1.3, 1 + dz / 45));
    // Rumpf in Deckung: nur der Turm ragt über die Kuppe oder die Hecke
    if (t.armored && d > 60 && !lineOfSight(this.map, u.x, u.y, t.x, t.y, 2, 0.9)) {
      acc *= 0.5;
      t.hullDownAt = this.time;
    }
    if (u.moving) acc *= u.armored ? 0.5 : 0.35;
    acc *= 1 - u.supp / 160;
    acc *= t.armored ? Math.sqrt(cover.hit) : cover.hit;
    if (t.armored && t.moving) acc *= 0.8;
    if (t.def.stealth < 0.5) acc *= 0.85; // kleine Ziele
    const hit = this.rng.next() < acc;
    u.lastFired = this.time;
    t.lastShotAt = this.time;
    ws.ammo -= 1;
    const big = w.he >= 1 || w.ap >= 30;
    const cls = weaponClass(w);
    // Fehlschüsse landen vor, hinter oder neben dem Ziel
    const spread = hit ? 1.5 : 4 + d * 0.03;
    const ix = t.x + this.rng.gauss() * spread, iy = t.y + this.rng.gauss() * spread;
    const shot = { k: "shot" as const, t: this.time, id: u.id, side: u.side, x0: u.x, y0: u.y, x1: ix, y1: iy, cls, res: (hit ? "hit" : "miss") as "miss" | "hit" | "pen" | "bounce", armored: t.armored };
    this.emit(shot);

    if (t.armored) {
      if (!hit) return;
      const pen = w.ap * (1 - 0.35 * d / w.range);
      if (pen >= this.facingArmor(u, t)) {
        shot.res = "pen";
        t.strength -= w.dmg;
        t.supp += 20;
      } else {
        shot.res = "bounce";
        t.supp += big ? 6 : 0.5;
      }
      if (t.strength <= 0.01 && !t.dead) u.kills++;
      return;
    }
    const sq = w.squad ? u.ratio : 1;
    if (hit) {
      const prone = t.state !== "ok" ? 0.8 : 1;
      // auf dem Rückzug halbe Verluste (CoH), Veteranen lassen sich weniger niederhalten
      t.strength -= w.he * sq * cover.dmg * prone * RULES.lethality * (t.retreating ? 0.5 : 1);
      t.supp += w.supp * sq * cover.supp * (1 - 0.1 * t.vet);
      if (w.aoe && w.aoe >= 10) {
        this.addCrater(ix, iy, 0.6 + w.aoe * 0.07, this.time);
        this.blast(ix, iy, w.aoe * 0.4, w.he * 2.5);
      }
      if (t.strength <= 0.01 && !t.dead) u.kills++;
    } else {
      t.supp += w.supp * 0.5 * sq * cover.supp;
      if (w.aoe && w.aoe >= 10) this.addCrater(ix, iy, 0.6 + w.aoe * 0.07, this.time);
    }
  }

  private shootIndirect(u: Unit, ws: WeaponState, p: Point) {
    const w = ws.w;
    const d = Math.hypot(p.x - u.x, p.y - u.y);
    const disp = 6 + 0.02 * d;
    const ix = p.x + this.rng.gauss() * disp;
    const iy = p.y + this.rng.gauss() * disp;
    ws.ammo -= 1;
    u.lastFired = this.time;
    const tImpact = this.time + Math.min(3, 0.6 + d / 500);
    this.emit({ k: "launch", t: this.time, id: u.id, x: u.x, y: u.y, tx: ix, ty: iy, cls: weaponClass(w) });
    this.pending.push({ t: tImpact, x: ix, y: iy, w, side: u.side, shooter: u });
    if (ws.ammo === 0 && u.side === this.player) this.log(`${u.def.short}: keine Munition mehr.`, u.side);
  }

  /** Einschlag einer Steilfeuer-Granate nach ihrer Flugzeit */
  private impact(f: { x: number; y: number; w: Weapon; side: Nation; shooter: Unit }) {
    const { x: ix, y: iy, w } = f;
    const aoe = w.aoe ?? 10;
    this.emit({ k: "impact", t: this.time, x: ix, y: iy, r: aoe, building: this.houseAt(ix, iy) >= 0 });
    this.addCrater(ix, iy, 0.6 + aoe * 0.07, this.time);
    this.blast(ix, iy, aoe * 0.45, w.he * 5);
    for (const t of this.units) {
      if (t.side === f.side || t.dead) continue;
      const dd = Math.hypot(t.x - ix, t.y - iy);
      if (dd > aoe * 3) continue; // Splitter wirken eng, Unterdrückung breiter
      t.lastShotAt = this.time;
      const cover = this.coverFor(null, t);
      if (t.armored) {
        if (dd < aoe * 0.25 && w.ap >= t.def.armor.top) t.strength -= w.dmg;
        t.supp += w.supp * 0.3 * (1 - dd / (3 * aoe));
      } else {
        if (dd < aoe) t.strength -= w.he * (1 - dd / aoe) * cover.dmg * (t.state !== "ok" ? 0.7 : 1) * RULES.lethality;
        t.supp += w.supp * (1 - dd / (3 * aoe)) * cover.supp;
      }
      if (t.strength <= 0.01 && !t.dead) f.shooter.kills++;
    }
  }

  private updateZones() {
    for (const z of this.map.zones) {
      let de = 0, pl = 0;
      for (const u of this.units) {
        if (u.state === "routed" || u.def.category === "art") continue;
        if (Math.hypot(u.x - z.x, u.y - z.y) > z.r) continue;
        if (u.side === "DE") de++;
        else pl++;
      }
      const prev = z.owner;
      if (de > 0 && pl === 0) z.owner = "DE";
      else if (pl > 0 && de === 0) z.owner = "PL";
      if (z.owner && z.owner !== prev) this.log(`${z.name} (${z.id}) eingenommen durch ${z.owner === "DE" ? "Deutschland" : "Polen"}`, z.owner);
      if (z.owner) this.sides[z.owner].score += 1;
    }
    const de = this.sides.DE.score, pl = this.sides.PL.score;
    if (de >= RULES.scoreToWin || pl >= RULES.scoreToWin) this.end(de > pl ? "DE" : "PL");
    else if (this.time >= RULES.timeLimit) this.end(de > pl ? "DE" : pl > de ? "PL" : "draw");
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
