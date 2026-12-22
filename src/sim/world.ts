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
import { COVER, CONCEAL, SPEED_FACTOR, cellOf, generateMap, lineOfSight, terrainAt, type GameMap, type Point } from "./map";
import { findPath } from "./pathfinding";
import { CoverGrid } from "./cover";
import { able, blast, fireMen, initMen, isCrew, placeMen, shootSoft, updateMen, type Soldier, type Work } from "./soldiers";
import { Rng } from "./rng";

export const RULES = {
  /** Szenario: Die Wehrmacht greift mit mehr Kräften an, Polen verteidigt näher an den Dörfern */
  deployBudget: { DE: 1050, PL: 850 } as Record<Nation, number>,
  incomePerSec: { DE: 0.58, PL: 0.45 } as Record<Nation, number>,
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

  constructor(id: number, def: UnitDef, side: Nation, x: number, y: number) {
    this.id = id;
    this.def = def;
    this.side = side;
    this.x = x;
    this.y = y;
    this.heading = side === "DE" ? 0 : Math.PI;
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
  fx: Fx[] = [];
  messages: { t: number; text: string; side: Nation | null }[] = [];
  private nextId = 1;
  private spotTimer = 0;
  private zoneTimer = 0;
  private losCache = new Map<number, boolean>();
  readonly cover: CoverGrid;
  /** Schützenlöcher und Gräben */
  works: Work[] = [];
  private soldierSeq = 1;

  constructor(opts: WorldOptions) {
    this.rng = new Rng(opts.seed ?? 1939);
    this.map = generateMap(opts.seed ?? 1939);
    this.cover = new CoverGrid(this.map);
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
    initMen(this, u);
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
      this.updateOrder(u);
      this.move(u, dt);
      if (u.armored) this.fire(u, dt);
      else {
        this.updateThreat(u);
        updateMen(this, u, dt);
        fireMen(this, u, dt);
      }
    }

    this.zoneTimer -= dt;
    if (this.zoneTimer <= 0) {
      this.zoneTimer = 1;
      this.updateZones();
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

  private kill(u: Unit) {
    u.dead = true;
    for (const s of u.men) if (s.state === "wounded" || s.state === "stable") this.addBody(u, s);
    this.sides[u.side].lost += u.def.cost;
    this.sides[enemyOf(u.side)].destroyed += u.def.cost;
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
    if (!target.armored) c *= 1 - 0.35 * target.coverRatio; // Hecken und Mauern verbergen
    return Math.max(60, observer.def.vision * Math.min(1.2, c));
  }

  private updateSpotting() {
    for (const side of ["DE", "PL"] as Nation[]) {
      const obs = this.units.filter((u) => u.side === side);
      for (const t of this.units) {
        if (t.side === side) continue;
        let seen = false;
        for (const o of obs) {
          const d = Math.hypot(o.x - t.x, o.y - t.y);
          if (d > o.def.vision * 1.2) continue;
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
      this.setPath(u, { x: u.x + (dx / l) * Math.min(l, 350), y: u.y + (dy / l) * Math.min(l, 350) });
      if (u.side === this.player) this.log(`${u.def.short} weicht zurück!`, u.side);
      return;
    }
    u.state = u.supp >= RULES.pinned ? "pinned" : "ok";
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
      // stehende Fahrzeuge und Geschütze drehen die Front zum Ziel
      if (u.armored || isCrew(u)) {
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
    if (u.state === "pinned") v *= 0.5;
    if (u.state === "routed") v *= 1.2;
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
    if (u.state === "routed") return;
    for (const ws of u.weapons) {
      ws.cooldown -= dt;
      if (ws.cooldown > 0 || ws.ammo <= 0) continue;
      if (u.setupLeft > 0) continue;
      if (ws.w.indirect) {
        if (u.moving) continue;
        const p = this.indirectTarget(u, ws.w);
        if (!p) continue;
        this.shootIndirectFrom(u, ws, p);
      } else {
        if (ws.target < 0) continue;
        const forced = u.order.type === "attack" && u.order.target === ws.target;
        if (u.holdFire && !forced) continue;
        const t = this.get(ws.target);
        if (!t || t.dead) continue;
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
    if (moving) acc *= u.armored ? 0.5 : 0.35;
    acc *= 1 - u.supp / 160;
    if (t.def.stealth < 0.5) acc *= 0.85; // kleine Ziele
    u.lastFired = this.time;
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
      if (pen >= this.facingArmor({ x: ox, y: oy }, t)) {
        t.strength -= w.dmg;
        t.supp += 20;
        if (big) this.fx.push({ kind: "boom", x0: t.x, y0: t.y, x1: t.x, y1: t.y, t0: this.time, dur: 0.5, r: 8, hit: true, side: u.side });
      } else {
        t.supp += big ? 6 : 0.5;
      }
      if (t.strength <= 0.01 && !t.dead) u.kills++;
      return;
    }
    const r = shootSoft(this, { x: ox, y: oy, side: u.side }, t, w, acc, share);
    this.fx.push({ kind: "tracer", x0: ox, y0: oy, x1: r.x + this.rng.range(-2, 2), y1: r.y + this.rng.range(-2, 2), t0: this.time, dur: big ? 0.25 : 0.12, r: big ? 2 : 1, hit: r.hit, side: u.side });
    if (w.aoe) this.fx.push({ kind: "boom", x0: r.x, y0: r.y, x1: r.x, y1: r.y, t0: this.time, dur: 0.4, r: w.aoe, hit: true, side: u.side });
    if (w.aoe && w.aoe >= 10) this.addCrater(r.x, r.y, 0.8 + w.aoe * 0.08, this.time);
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
    const tImpact = this.time + Math.min(3, d / 600);
    this.fx.push({ kind: "boom", x0: ix, y0: iy, x1: ix, y1: iy, t0: tImpact, dur: 0.7, r: aoe, hit: true, side: u.side });
    this.addCrater(ix, iy, 0.8 + aoe * 0.08, tImpact);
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
      s.bleed = this.rng.range(45, 90);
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
