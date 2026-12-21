import { describe, expect, it } from "vitest";
import { generateMap, lineOfSight, T } from "../src/sim/map";
import { findPath } from "../src/sim/pathfinding";
import { World } from "../src/sim/world";
import { AI } from "../src/sim/ai";
import { ALL_UNITS } from "../src/data/units1939";

describe("Karte und Wegsuche", () => {
  const m = generateMap(1939);
  it("hat Fluss, Brücken und Furt", () => {
    const count = (t: number) => m.terrain.filter((v) => v === t).length;
    expect(count(T.RIVER)).toBeGreaterThan(50);
    expect(count(T.BRIDGE)).toBeGreaterThan(2);
    expect(count(T.FORD)).toBeGreaterThan(1);
  });
  it("jede Bewegungsklasse erreicht jede Zone von beiden Seiten (alle Menü-Karten)", () => {
    for (let seed = 1939; seed <= 1945; seed++) {
      const mm = generateMap(seed);
      for (const mob of ["foot", "wheel", "track"] as const)
        for (const side of ["DE", "PL"] as const)
          for (const z of mm.zones) expect(findPath(mm, mob, mm.entries[side][1], z).length, `seed ${seed} ${mob} ${side} -> ${z.id}`).toBeGreaterThan(0);
    }
    for (const mob of ["foot", "horse", "wheel", "track", "towed"] as const)
      for (const side of ["DE", "PL"] as const)
        for (const z of m.zones) {
          const p = findPath(m, mob, m.entries[side][1], z);
          expect(p.length, `${mob} ${side} -> ${z.id}`).toBeGreaterThan(0);
        }
  });
  it("Sichtlinie wird durch Wald blockiert", () => {
    let blocked = 0;
    for (let i = 0; i < 200; i++) {
      const x = 100 + (i % 20) * 80, y = 60 + Math.floor(i / 20) * 110;
      if (!lineOfSight(m, x, y, x + 350, y + 30)) blocked++;
    }
    expect(blocked).toBeGreaterThan(10);
    expect(blocked).toBeLessThan(195);
  });
});

describe("Einheitendaten", () => {
  it("alle Einheiten sind vollständig", () => {
    for (const d of ALL_UNITS) {
      expect(d.weapons.length).toBeGreaterThan(0);
      expect(d.cost).toBeGreaterThan(0);
      expect(d.note.length).toBeGreaterThan(20);
    }
    expect(new Set(ALL_UNITS.map((d) => d.id)).size).toBe(ALL_UNITS.length);
  });
});

describe("Befehle", () => {
  it("Feuerauftrag verbraucht Munition und trifft Ziele im Wirkungsbereich", () => {
    const w = new World({ seed: 1939, player: "DE" });
    const mortar = w.buy("DE", "de_grw34", 250, 600)!;
    w.startBattle();
    const target = w.buy("PL", "pl_druzyna")!;
    target.x = 720;
    target.y = 600;
    w.orderFire([mortar], { x: 720, y: 600 });
    let maxSupp = 0;
    for (let i = 0; i < 20 * 180; i++) {
      w.step(0.05);
      maxSupp = Math.max(maxSupp, target.supp);
    }
    expect(mortar.weapons[0].ammo).toBeLessThan(60);
    expect(maxSupp).toBeGreaterThan(10);
  });
  it("Angriffsbefehl: Panzer fährt auf Schussweite heran und feuert", () => {
    const w = new World({ seed: 1939, player: "DE" });
    const tank = w.buy("DE", "de_pz38t", 250, 600)!;
    w.startBattle();
    const tks = w.buy("PL", "pl_tks")!;
    tks.x = 250 + 750;
    tks.y = 600;
    tks.lastSeen.DE = { t: 0, x: tks.x, y: tks.y };
    w.orderAttack([tank], tks);
    for (let i = 0; i < 20 * 120 && !tks.dead; i++) w.step(0.05);
    expect(tank.x).toBeGreaterThan(350);
  });
});

describe("KI gegen KI (kleine Stichprobe)", () => {
  it("Partien laufen ohne Fehler bis zum Ende", () => {
    const results: string[] = [];
    for (const seed of [1, 2, 3, 4]) {
      const w = new World({ seed, player: null });
      const ais = [new AI(w, "DE"), new AI(w, "PL")];
      ais.forEach((a) => a.deploy());
      w.startBattle();
      let steps = 0;
      while (w.phase === "battle" && steps < 30 * 60 * 20) {
        ais.forEach((a) => a.tick(0.05));
        w.step(0.05);
        steps++;
      }
      results.push(`seed ${seed}: ${w.winner} nach ${(w.time / 60).toFixed(1)} min, Punkte DE ${w.sides.DE.score} PL ${w.sides.PL.score}, Verluste DE ${w.sides.DE.lost} PL ${w.sides.PL.lost}`);
      expect(w.phase).toBe("ended");
    }
    console.log(results.join("\n"));
  }, 240000);
});

describe("Gelände", () => {
  it("Hecke vor dem Ziel gibt Deckung, von hinten nicht", () => {
    const w = new World({ seed: 1939, player: "DE" });
    const m = w.map;
    // eine Heckenzelle mit offenem Gelände auf beiden Seiten suchen
    let found: { x: number; y: number; nx: number; ny: number } | null = null;
    for (let cy = 5; cy < m.h - 5 && !found; cy++)
      for (let cx = 5; cx < m.w - 5 && !found; cx++) {
        if (m.terrain[cy * m.w + cx] !== T.HEDGE) continue;
        if (m.terrain[cy * m.w + cx - 1] === T.OPEN && m.terrain[cy * m.w + cx + 1] === T.OPEN && m.terrain[cy * m.w + cx + 2] === T.OPEN && m.terrain[cy * m.w + cx - 2] === T.OPEN)
          found = { x: (cx + 0.5) * m.cell, y: (cy + 0.5) * m.cell, nx: 1, ny: 0 };
      }
    expect(found).not.toBeNull();
    const f = found!;
    w.startBattle();
    const inf = w.buy("PL", "pl_druzyna")!;
    inf.x = f.x + 9;
    inf.y = f.y;
    const behind = w.coverFor({ x: f.x - 200, y: f.y }, inf);
    const front = w.coverFor({ x: f.x + 200, y: f.y }, inf);
    expect(behind.hit).toBeLessThan(0.7);
    expect(front.hit).toBeGreaterThan(0.9);
  });
  it("Artillerie bringt Häuser zum Einsturz", () => {
    const w = new World({ seed: 1939, player: null });
    w.startBattle();
    const art = w.buy("DE", "de_lefh18")!;
    const h = w.map.houses.find((x) => x.kind === "house" && x.x > 700)!;
    art.x = h.x - 600;
    art.y = h.y;
    art.setupLeft = 0;
    w.orderFire([art], { x: h.x, y: h.y });
    for (let i = 0; i < 20 * 240 && !h.ruined; i++) w.step(0.05);
    expect(h.ruined).toBe(true);
    expect(w.map.terrain[h.cells[0]]).toBe(T.RUIN);
  });
});

describe("Wie Company of Heroes", () => {
  it("Rückzug zum Eintrittspunkt und Auffrischen gegen Punkte", () => {
    const w = new World({ seed: 1939, player: "DE" });
    w.startBattle();
    const inf = w.buy("DE", "de_schuetzen")!;
    inf.x = 600;
    inf.y = 600;
    inf.strength = inf.def.strength * 0.4;
    w.sides.DE.points = 500;
    w.orderRetreat([inf]);
    for (let i = 0; i < 20 * 120; i++) w.step(0.05);
    expect(inf.retreating).toBe(false);
    expect(inf.ratio).toBeGreaterThan(0.95);
    expect(w.sides.DE.points).toBeLessThan(500 + 120 * 0.55);
  });
  it("Infanterie besetzt ein Haus und hat dort schwere Deckung", () => {
    const w = new World({ seed: 1939, player: "PL" });
    w.startBattle();
    const z = w.map.zones[1];
    const hi = w.map.houses.findIndex((h) => h.kind === "house" && Math.hypot(h.x - z.x, h.y - z.y) < 100);
    const inf = w.buy("PL", "pl_druzyna")!;
    const h = w.map.houses[hi];
    inf.x = h.x + 25;
    inf.y = h.y + 25;
    expect(w.orderGarrison([inf], hi)).toBe(true);
    for (let i = 0; i < 20 * 30; i++) w.step(0.05);
    expect(w.houseAt(inf.x, inf.y)).toBe(hi);
    expect(w.coverFor({ x: 0, y: 0 }, inf).hit).toBeLessThanOrEqual(0.45);
  });
});
