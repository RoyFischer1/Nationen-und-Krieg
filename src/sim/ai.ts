// Einfache Gegner-KI.
//
// Ablauf alle 2 Sekunden:
//  1. Punkte ausgeben: Bei genug Punkten wird eine Einheit nach einem Mischungsschlüssel gekauft.
//  2. Jeder Einheit ohne aktuellen Auftrag wird eine Kontrollzone zugeteilt. Zonen, die der KI
//     nicht gehören, sind wichtiger. Die KI verteilt ihre Einheiten, statt alles auf eine Zone zu werfen.
//  3. Je nach Einheitentyp wird ein Ziel in der Zone oder davor gewählt:
//     Infanterie und Panzer gehen in die Zone, Panzerabwehr und MG sichern davor,
//     Mörser stehen weiter hinten, Artillerie bleibt in der Aufstellungszone.

import type { Category, Nation, UnitDef } from "../data/types";
import type { Point, Zone } from "./map";
import { COVER, SPEED_FACTOR, terrainAt } from "./map";
import type { Unit, World } from "./world";

const MIX: Record<Category, number> = { inf: 0.36, sup: 0.16, at: 0.14, recon: 0.08, tank: 0.18, art: 0.08 };

export class AI {
  private timer = 0;
  private nextBuy = 0;
  constructor(private world: World, readonly side: Nation) {}

  private pickDef(maxCost: number): UnitDef | null {
    const w = this.world;
    const defs = w.defsFor(this.side).filter((d) => d.cost <= maxCost);
    if (!defs.length) return null;
    // Kategorie nach Mischungsschlüssel, korrigiert um das, was schon auf dem Feld steht
    const own = w.units.filter((u) => u.side === this.side);
    const total = own.reduce((s, u) => s + u.def.cost, 0) + 1;
    const share = (c: Category) => own.filter((u) => u.def.category === c).reduce((s, u) => s + u.def.cost, 0) / total;
    const cats = [...new Set(defs.map((d) => d.category))];
    const weights = cats.map((c) => Math.max(0.02, MIX[c] - share(c) + 0.05));
    let r = w.rng.next() * weights.reduce((a, b) => a + b, 0);
    let cat = cats[0];
    for (let i = 0; i < cats.length; i++) {
      r -= weights[i];
      if (r <= 0) {
        cat = cats[i];
        break;
      }
    }
    return w.rng.pick(defs.filter((d) => d.category === cat));
  }

  /** Aufstellung vor Gefechtsbeginn */
  deploy() {
    const w = this.world;
    const z = w.map.deploy[this.side];
    const front = this.side === "DE" ? z.x1 - 35 : z.x0 + 35;
    const back = this.side === "DE" ? z.x0 + 50 : z.x1 - 50;
    let guard = 0;
    while (w.sides[this.side].points >= 25 && guard++ < 200) {
      const def = this.pickDef(w.sides[this.side].points);
      if (!def) break;
      const lane = w.rng.pick(w.map.zones);
      const baseX = def.category === "art" ? back : front + (this.side === "DE" ? -1 : 1) * w.rng.range(0, 90);
      for (let tries = 0; tries < 20; tries++) {
        const x = baseX + w.rng.range(-40, 40);
        const y = lane.y + w.rng.range(-130, 130);
        if (w.buy(this.side, def.id, x, y)) break;
      }
    }
  }

  tick(dt: number) {
    const w = this.world;
    if (w.phase !== "battle") return;
    this.timer -= dt;
    if (this.timer > 0) return;
    this.timer = 2;
    this.spend();
    const own = w.units.filter((u) => u.side === this.side);
    for (const u of own) {
      if (u.state === "routed") {
        u.ai.task = "";
        continue;
      }
      // wie ein CoH-Spieler: angeschlagene Gruppen zurückziehen und auffrischen lassen
      if (u.retreating) {
        u.ai.task = "";
        continue;
      }
      if (!u.armored && u.ratio < 0.35 && w.time - u.lastShotAt < 3) {
        w.orderRetreat([u]);
        continue;
      }
      if (!u.armored && u.ratio < 0.85 && Math.hypot(w.home(u).x - u.x, w.home(u).y - u.y) < 70 && w.time - u.lastShotAt > 5) {
        u.path = [];
        u.ai.until = w.time + 4;
        continue;
      }
      if (u.order.type === "attack") continue;
      const idle = !u.path.length;
      if (!u.ai.task || w.time > u.ai.until || (idle && u.ai.task === "move" && w.time > u.ai.until - 15)) {
        this.assign(u, own);
      }
    }
  }

  private spend() {
    const w = this.world;
    if (w.time < this.nextBuy) return;
    const pts = w.sides[this.side].points;
    if (pts < 60) return;
    const def = this.pickDef(pts);
    if (!def) return;
    w.buy(this.side, def.id);
    this.nextBuy = w.time + w.rng.range(8, 20);
  }

  private zonePriority(z: Zone, own: Unit[]): number {
    const assigned = own.filter((u) => u.ai.dest && Math.hypot(u.ai.dest.x - z.x, u.ai.dest.y - z.y) < z.r * 2).length;
    const base = z.owner === this.side ? 1 : z.owner === null ? 2.5 : 3;
    return base / (1 + assigned * 0.35);
  }

  private assign(u: Unit, own: Unit[]) {
    const w = this.world;
    u.ai.until = w.time + w.rng.range(30, 50);
    if (u.def.category === "art") {
      u.ai.task = "hold";
      u.ai.dest = null;
      return;
    }
    // Zone gewichtet zufällig wählen
    const zones = w.map.zones;
    const pr = zones.map((z) => this.zonePriority(z, own));
    let r = w.rng.next() * pr.reduce((a, b) => a + b, 0);
    let zone = zones[0];
    for (let i = 0; i < zones.length; i++) {
      r -= pr[i];
      if (r <= 0) {
        zone = zones[i];
        break;
      }
    }
    const homeX = w.map.deploy[this.side].x0 + (w.map.deploy[this.side].x1 - w.map.deploy[this.side].x0) / 2;
    const dirX = Math.sign(homeX - zone.x); // Richtung zur eigenen Seite
    let dest: Point;
    switch (u.def.category) {
      case "inf":
      case "tank": {
        const a = w.rng.range(0, Math.PI * 2), d = Math.sqrt(w.rng.next()) * zone.r * 0.6;
        dest = { x: zone.x + Math.cos(a) * d, y: zone.y + Math.sin(a) * d };
        break;
      }
      case "recon":
        dest = { x: zone.x + dirX * 140, y: zone.y + w.rng.range(-90, 90) };
        break;
      case "at":
        dest = { x: zone.x + dirX * w.rng.range(35, 110), y: zone.y + w.rng.range(-100, 100) };
        break;
      case "sup":
        if (u.def.weapons.some((wp) => wp.indirect)) dest = { x: zone.x + dirX * w.rng.range(250, 400), y: zone.y + w.rng.range(-110, 110) };
        else dest = { x: zone.x + dirX * w.rng.range(55, 140), y: zone.y + w.rng.range(-100, 100) };
        break;
      default:
        dest = { x: zone.x, y: zone.y };
    }
    // Infanterie, MG und Panzerabwehr suchen in der Nähe Deckung (Haus, Hecke, Wald, Trümmer)
    const mob = SPEED_FACTOR[u.def.mobility];
    if (u.def.category !== "tank" && u.def.category !== "recon") {
      let best = dest, bestScore = COVER[terrainAt(w.map, dest.x, dest.y)].hit + (mob[terrainAt(w.map, dest.x, dest.y)] > 0 ? 0 : 9);
      for (let k = 0; k < 10; k++) {
        const c = { x: dest.x + w.rng.range(-45, 45), y: dest.y + w.rng.range(-45, 45) };
        const t = terrainAt(w.map, c.x, c.y);
        if (mob[t] <= 0) continue;
        const sc = COVER[t].hit + w.rng.range(0, 0.08);
        if (sc < bestScore) {
          bestScore = sc;
          best = c;
        }
      }
      dest = best;
    }
    // auf passierbares Gelände ziehen
    for (let i = 0; i < 8 && mob[terrainAt(w.map, dest.x, dest.y)] === 0; i++) dest.x += dirX * 20;
    u.ai.task = "move";
    u.ai.dest = dest;
    w.orderMove([u], dest);
  }
}

