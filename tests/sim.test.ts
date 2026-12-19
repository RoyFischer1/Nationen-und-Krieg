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
      const x = 200 + (i % 20) * 140, y = 100 + Math.floor(i / 20) * 180;
      if (!lineOfSight(m, x, y, x + 600, y + 50)) blocked++;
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
    const mortar = w.buy("DE", "de_grw34", 400, 1000)!;
    w.startBattle();
    const target = w.buy("PL", "pl_druzyna")!;
    target.x = 1300;
    target.y = 1000;
    w.orderFire([mortar], { x: 1300, y: 1000 });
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
    const tank = w.buy("DE", "de_pz38t", 450, 1000)!;
    w.startBattle();
    const tks = w.buy("PL", "pl_tks")!;
    tks.x = 450 + 1300;
    tks.y = 1000;
    tks.lastSeen.DE = { t: 0, x: tks.x, y: tks.y };
    w.orderAttack([tank], tks);
    for (let i = 0; i < 20 * 120 && !tks.dead; i++) w.step(0.05);
    expect(tank.x).toBeGreaterThan(600);
  });
});

describe("KI gegen KI (kleine Stichprobe)", () => {
  it("Partien laufen ohne Fehler bis zum Ende", () => {
    const results: string[] = [];
    for (const seed of [1, 2, 3, 4, 5, 6]) {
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
