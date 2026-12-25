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
  /** Bereitstellung je Angriffsziel: Sammelpunkt und Zeit des ersten Eintreffens */
  private waves = new Map<string, { at: Point; since: number }>();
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
    const own = w.units.filter((u) => u.side === this.side && !u.lorry && u.def.category !== "log");
    this.ambush(own);
    this.launchWaves(own);
    for (const u of own) {
      if (u.state === "routed") {
        u.ai.task = "";
        continue;
      }
      // angeschlagene Einheiten lösen sich vom Feind und gehen zum nächsten eigenen Stützpunkt (dort Nachschub)
      if (this.battered(u) && !u.ai.task.startsWith("withdraw")) {
        this.withdraw(u);
        continue;
      }
      if (u.ai.task.startsWith("escort")) this.escort(u, own);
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

  private battered(u: Unit) {
    if (u.def.category === "art") return false;
    if (u.armored) return u.ratio < 0.4;
    return u.men.length > 3 && u.men.filter((m) => m.state === "ok").length / u.men.length < 0.4;
  }

  private withdraw(u: Unit) {
    const w = this.world;
    const ehq = w.map.hq[this.enemy];
    const bases = w.map.zones.filter((z) => z.owner === this.side).map((z) => z.site);
    bases.push(w.map.hq[this.side]);
    // nächster eigener Stützpunkt, der nicht näher am Feind liegt als die Einheit
    const dE = Math.hypot(u.x - ehq.x, u.y - ehq.y);
    const back = bases.filter((b) => Math.hypot(b.x - ehq.x, b.y - ehq.y) >= dE - 50);
    const pick = (back.length ? back : bases).sort((a, b) => Math.hypot(a.x - u.x, a.y - u.y) - Math.hypot(b.x - u.x, b.y - u.y))[0];
    u.ai.task = "withdraw";
    u.ai.until = w.time + 90;
    // Panzer setzen mit der Front zum Feind zurück, wenn der Feind nah ist
    const near = w.units.some((e) => e.side === this.enemy && e.visible[this.side] && Math.hypot(e.x - u.x, e.y - u.y) < 350);
    u.reverse = u.armored && near && Math.hypot(pick.x - u.x, pick.y - u.y) < 160;
    this.go(u, { x: pick.x + w.rng.range(-20, 20), y: pick.y + w.rng.range(-20, 20) });
  }

  /** Panzerabwehr im Hinterhalt: Feuer erst, wenn Panzer nah genug sind oder man selbst beschossen wird */
  private ambush(own: Unit[]) {
    const w = this.world;
    for (const u of own) {
      if (u.def.category !== "at" || u.armored) continue;
      const r = Math.max(...u.def.weapons.map((x) => x.range));
      const tankNear = w.units.some((e) => e.side === this.enemy && e.armored && e.visible[this.side] && Math.hypot(e.x - u.x, e.y - u.y) < r * 0.65);
      u.holdFire = !tankNear && w.time - u.lastShotAt > 8 && w.time - u.lastFired > 6;
    }
  }

  /** Bereitstellung voll oder lange genug gewartet: gemeinsam los; Panzer folgen der Infanterie */
  private launchWaves(own: Unit[]) {
    const w = this.world;
    for (const [zid, wave] of this.waves) {
      const z = this.zone(zid);
      const group = own.filter((u) => u.ai.task === "stage:" + zid);
      if (!z || z.base?.side !== this.enemy) {
        for (const u of group) u.ai.task = "";
        this.waves.delete(zid);
        continue;
      }
      const there = group.filter((u) => Math.hypot(u.x - wave.at.x, u.y - wave.at.y) < 70 && !u.path.length);
      if (there.length && wave.since < 0) wave.since = w.time;
      const waited = wave.since >= 0 ? w.time - wave.since : 0;
      if (there.length >= 4 || (there.length >= 2 && waited > 75) || (there.length && waited > 140)) {
        for (const u of there) {
          u.ai.until = w.time + w.rng.range(60, 90);
          if (u.armored) {
            u.ai.task = "escort:" + zid;
          } else u.ai.task = "attack:" + zid;
          const a = w.rng.range(0, Math.PI * 2), d = w.rng.range(0, 25);
          this.go(u, { x: z.site.x + Math.cos(a) * d, y: z.site.y + Math.sin(a) * d });
        }
        wave.since = -1;
      }
    }
  }

  /** Panzer im Angriff bleiben hinter der vordersten eigenen Infanterie (nicht allein in die Panzerabwehr) */
  private escort(u: Unit, own: Unit[]) {
    const w = this.world;
    const zid = u.ai.task.split(":")[1];
    const z = this.zone(zid);
    if (!z) return;
    const inf = own.filter((o) => !o.armored && o.def.category === "inf" && o.ai.task === "attack:" + zid);
    if (!inf.length) return;
    const dz = (p: Point) => Math.hypot(p.x - z.site.x, p.y - z.site.y);
    const lead = Math.min(...inf.map(dz));
    const me = dz(u);
    if (me < lead - 30 && u.path.length) {
      u.path = [];
      u.ai.dest = null;
    } else if (me > lead + 80 && !u.path.length) {
      const a = w.rng.range(0, Math.PI * 2);
      this.go(u, { x: z.site.x + Math.cos(a) * 20, y: z.site.y + Math.sin(a) * 20 });
    }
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
    if (kind === "attack" || kind === "escort" || kind === "stage") return !!z && z.base?.side === this.enemy;
    if (kind === "withdraw") return this.world.time < u.ai.until || !!u.path.length;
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
    u.reverse = false;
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
        // Infanterie und Panzer sammeln sich zuerst gut 250 m vor dem Ziel, möglichst im Wald oder Dorf
        if (tz && (u.def.category === "inf" || u.armored)) {
          let wave = this.waves.get(tz.id);
          if (!wave) {
            let best = back(260), bestQ = -1;
            for (let k = 0; k < 12; k++) {
              const c = back(w.rng.range(220, 320));
              const t = terrainAt(w.map, c.x, c.y);
              const q = t === 1 ? 3 : t === 2 ? 2 : t === 0 ? 1 : 0;
              if (q > bestQ) {
                bestQ = q;
                best = c;
              }
            }
            wave = { at: best, since: -1 };
            this.waves.set(tz.id, wave);
          }
          u.ai.task = "stage:" + tz.id;
          u.ai.until = w.time + 200;
          const a = w.rng.range(0, Math.PI * 2), d = w.rng.range(5, 35);
          this.go(u, { x: wave.at.x + Math.cos(a) * d, y: wave.at.y + Math.sin(a) * d });
          break;
        }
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
