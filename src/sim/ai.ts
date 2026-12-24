// Gegner-KI für den Modus Front (nach Defilade).
//
// Ablauf alle 2 Sekunden:
//  1. Kaufen: nach Mischungsschlüssel, solange Versorgung, Männer und Armeegrenze reichen.
//     Gibt es einen Ort ohne Stützpunkt und keine Pioniere, werden zuerst Pioniere gekauft.
//  2. Aufgaben verteilen, in dieser Reihenfolge:
//     - Pioniere bauen Stützpunkte in neutralen Orten.
//     - Jeder eigene Stützpunkt bekommt zwei Gruppen als Besatzung; sie graben sich ein.
//     - Alle anderen greifen den nächsten feindlichen Stützpunkt an (stehen sie darauf und
//       ist kein Verteidiger mehr da, ist er nach 8 s eingenommen). Gibt es keinen, das feindliche HQ.
//     - Panzerabwehr und MG sichern 60–150 m vor dem Ziel, Mörser 300–450 m dahinter,
//       Artillerie bleibt beim HQ.

import type { Category, Nation, UnitDef } from "../data/types";
import type { Point, Zone } from "./map";
import { SPEED_FACTOR, terrainAt } from "./map";
import type { BuildingKind, Unit, World } from "./world";

const MIX: Record<Category, number> = { inf: 0.4, sup: 0.16, at: 0.12, recon: 0.06, tank: 0.18, art: 0.08, log: 0 };

export class AI {
  private timer = 0;
  private nextBuy = 0;
  constructor(private world: World, readonly side: Nation) {}

  private get enemy(): Nation {
    return this.side === "DE" ? "PL" : "DE";
  }

  private pickDef(): UnitDef | null {
    const w = this.world;
    const defs = w.defsFor(this.side).filter((d) => !w.cannotBuy(this.side, d));
    if (!defs.length) return null;
    const own = w.units.filter((u) => u.side === this.side && !u.lorry);
    // Pioniere, wenn ein Ort ohne Stützpunkt wartet
    const needEng = w.map.zones.some((z) => !z.base || (z.base.side === this.side && z.base.built < 1));
    if (needEng && own.filter((u) => w.isEngineer(u)).length < 1) {
      const eng = defs.find((d) => d.fn === "UCE---");
      if (eng) return eng;
    }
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

  /** Einkauf vor Beginn: rund drei Viertel der Versorgung */
  deploy() {
    const w = this.world;
    const keep = w.sides[this.side].points * 0.25;
    let guard = 0;
    while (w.sides[this.side].points > keep && guard++ < 60) {
      const d = this.pickDef();
      if (!d || w.sides[this.side].points - d.cost < keep * 0.5) break;
      w.buy(this.side, d.id);
    }
  }

  tick(dt: number) {
    const w = this.world;
    if (w.phase !== "battle") return;
    this.timer -= dt;
    if (this.timer > 0) return;
    this.timer = 2;
    this.spend();
    const own = w.units.filter((u) => u.side === this.side && !u.lorry);
    for (const u of own) {
      if (u.state === "routed") {
        u.ai.task = "";
        continue;
      }
      if (u.order.type === "attack") continue;
      const idle = !u.path.length;
      if (idle && !u.armored && !u.dig && !u.ai.dug && u.ai.task.startsWith("garrison")) {
        w.orderDig([u]);
        u.ai.dug = true;
      }
      if (!u.ai.task || w.time > u.ai.until || !this.taskValid(u)) this.assign(u, own);
    }
  }

  private spend() {
    const w = this.world;
    if (w.time < this.nextBuy) return;
    const d = this.pickDef();
    if (!d || w.sides[this.side].points < d.cost + 20) return;
    // am Ausbildungsort, der am nächsten beim Feind liegt
    const ehq = w.map.hq[this.enemy];
    const prods = w.producers(this.side, d).sort((a, b) => Math.hypot(a.x - ehq.x, a.y - ehq.y) - Math.hypot(b.x - ehq.x, b.y - ehq.y));
    w.train(this.side, d.id, prods[0].key);
    this.nextBuy = w.time + w.rng.range(6, 15);
  }

  private zone(id: string): Zone | undefined {
    return this.world.map.zones.find((z) => z.id === id);
  }

  private taskValid(u: Unit): boolean {
    const [kind, id] = u.ai.task.split(":");
    const z = id ? this.zone(id) : undefined;
    if (kind === "construct") return this.world.buildings.some((b) => String(b.id) === id && b.built < 1);
    if (kind === "build") return !!z && (!z.base || (z.base.side === this.side && z.base.built < 1));
    if (kind === "garrison") return !!z && z.owner === this.side;
    if (kind === "attack") return !!z && z.base?.side === this.enemy;
    return true;
  }

  private assign(u: Unit, own: Unit[]) {
    const w = this.world;
    const m = w.map;
    u.ai.until = w.time + w.rng.range(35, 60);
    const hq = m.hq[this.side];
    const front = (p: Point) => Math.min(Math.hypot(p.x - hq.x, p.y - hq.y), ...m.zones.filter((z) => z.owner === this.side).map((z) => Math.hypot(p.x - z.x, p.y - z.y)));

    if (u.def.category === "art") {
      u.ai.task = "hold";
      if (!u.ai.dug) {
        w.orderDig([u]);
        u.ai.dug = true;
      }
      return;
    }
    u.ai.dug = false;
    // 1. Pioniere bauen
    if (w.isEngineer(u)) {
      const sites = m.zones.filter((z) => !z.base || (z.base.side === this.side && z.base.built < 1)).sort((a, b) => front(a) - front(b));
      const z = sites.find((s) => !own.some((o) => o !== u && o.ai.task === "build:" + s.id)) ?? sites[0];
      if (z && w.orderBuildBase([u], z)) {
        u.ai.task = "build:" + z.id;
        return;
      }
    }
    // Pioniere ohne Bauplatz: Gebäude beim vordersten eigenen Stützpunkt
    if (w.isEngineer(u)) {
      const open = w.buildings.find((b) => b.side === this.side && b.built < 1);
      if (open) {
        u.ai.task = "construct:" + open.id;
        this.go(u, { x: open.x + 10, y: open.y + 10 });
        return;
      }
      const want = this.wantBuilding();
      if (want) {
        const own = m.zones.filter((z) => z.owner === this.side);
        const ehq = m.hq[this.enemy];
        const base = own.sort((a, b) => Math.hypot(a.x - ehq.x, a.y - ehq.y) - Math.hypot(b.x - ehq.x, b.y - ehq.y))[0];
        const c = base ? base.site : hq;
        for (let t = 0; t < 30; t++) {
          const a = w.rng.range(0, Math.PI * 2), d = w.rng.range(40, 110);
          const x = c.x + Math.cos(a) * d, y = c.y + Math.sin(a) * d;
          if (!w.cannotPlace(this.side, want, x, y) && w.orderBuilding([u], want, x, y)) {
            u.ai.task = "construct:" + w.buildings[w.buildings.length - 1].id;
            return;
          }
        }
      }
    }
    // 2. Besatzung für eigene Stützpunkte
    if (!u.armored && u.def.category !== "recon") {
      for (const z of m.zones.filter((q) => q.owner === this.side)) {
        const n = own.filter((o) => o.ai.task === "garrison:" + z.id).length;
        if (n < 2) {
          u.ai.task = "garrison:" + z.id;
          const a = w.rng.range(0, Math.PI * 2), d = w.rng.range(8, 35);
          this.go(u, { x: z.site.x + Math.cos(a) * d, y: z.site.y + Math.sin(a) * d });
          return;
        }
      }
    }
    // 3. Angriff auf den nächsten feindlichen Stützpunkt (bzw. Bau), sonst auf das feindliche HQ
    const targets = m.zones.filter((z) => z.base?.side === this.enemy).sort((a, b) => front(a) - front(b));
    const tz = targets[0];
    const tgt: Point = tz ? tz.site : m.hq[this.enemy];
    u.ai.task = tz ? "attack:" + tz.id : "attack-hq";
    const dx = hq.x - tgt.x, dy = hq.y - tgt.y, l = Math.hypot(dx, dy) || 1;
    const back = (d: number) => ({ x: tgt.x + (dx / l) * d + w.rng.range(-40, 40), y: tgt.y + (dy / l) * d + w.rng.range(-40, 40) });
    switch (u.def.category) {
      case "at":
        this.go(u, back(w.rng.range(80, 150)));
        break;
      case "sup":
        this.go(u, u.def.weapons.some((wp) => wp.indirect) ? back(w.rng.range(300, 450)) : back(w.rng.range(60, 120)));
        break;
      case "recon":
        this.go(u, back(w.rng.range(150, 220)));
        break;
      default: {
        const a = w.rng.range(0, Math.PI * 2), d = w.rng.range(0, 20);
        this.go(u, { x: tgt.x + Math.cos(a) * d, y: tgt.y + Math.sin(a) * d });
      }
    }
  }

  /** Welches Gebäude fehlt? Kaserne zuerst, dann Sanitätszelt, dann Fahrzeugpark */
  private wantBuilding(): BuildingKind | null {
    const w = this.world;
    const has = (k: BuildingKind) => w.buildings.some((b) => b.side === this.side && b.kind === k);
    const pts = w.sides[this.side].points;
    if (!has("barracks") && pts > 150) return "barracks";
    if (!has("medic") && pts > 120) return "medic";
    if (!has("depot") && pts > 260) return "depot";
    return null;
  }

  private go(u: Unit, p: Point) {
    const w = this.world;
    const dest = { x: Math.min(w.map.width - 10, Math.max(10, p.x)), y: Math.min(w.map.height - 10, Math.max(10, p.y)) };
    for (let i = 0; i < 8 && SPEED_FACTOR.foot[terrainAt(w.map, dest.x, dest.y)] === 0; i++) dest.x += 25;
    u.ai.dest = dest;
    w.orderMove([u], dest);
  }
}
