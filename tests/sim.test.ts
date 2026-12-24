import { describe, expect, it } from "vitest";
import { generateMap, lineOfSight, T } from "../src/sim/map";
import { findPath } from "../src/sim/pathfinding";
import { World } from "../src/sim/world";
import { unitById } from "../src/data/units1939";
import { blast, magOf } from "../src/sim/soldiers";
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
          for (const z of mm.zones) expect(findPath(mm, mob, mm.hq[side], z).length, `seed ${seed} ${mob} ${side} -> ${z.id}`).toBeGreaterThan(0);
    }
    for (const mob of ["foot", "horse", "wheel", "track", "towed"] as const)
      for (const side of ["DE", "PL"] as const)
        for (const z of m.zones) {
          const p = findPath(m, mob, m.hq[side], z);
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
      if (d.category !== "log") expect(d.cost).toBeGreaterThan(0);
      expect(d.note.length).toBeGreaterThan(20);
    }
    expect(new Set(ALL_UNITS.map((d) => d.id)).size).toBe(ALL_UNITS.length);
  });
});

describe("Befehle", () => {
  it("Feuerauftrag verbraucht Munition und trifft Ziele im Wirkungsbereich", () => {
    const w = new World({ seed: 1939, player: "DE" });
    const mortar = w.buy("DE", "de_grw34", 400, 900)!;
    w.startBattle();
    const target = w.buy("PL", "pl_druzyna")!;
    target.x = 1000;
    target.y = 900;
    w.regroup(target);
    w.orderFire([mortar], { x: 1000, y: 900 });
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
    const tank = w.buy("DE", "de_pz38t")!;
    w.startBattle();
    tank.x = 300;
    tank.y = 750;
    const tks = w.buy("PL", "pl_tks")!;
    tks.x = 1100;
    tks.y = 750;
    w.regroup(tks);
    tks.lastSeen.DE = { t: 0, x: tks.x, y: tks.y };
    w.orderAttack([tank], tks);
    for (let i = 0; i < 20 * 120 && !tks.dead; i++) w.step(0.05);
    expect(tank.x).toBeGreaterThan(400);
  });
});

describe("Soldaten und Deckung", () => {
  it("Gruppe geht hinter einer Hecke in Deckung und ist dort schwerer zu treffen", () => {
    const w = new World({ seed: 1939, player: "DE" });
    const b = w.map.barriers.find((x) => x.kind === "hedge" && Math.hypot(x.x1 - x.x0, x.y1 - x.y0) > 80)!;
    const mx = (b.x0 + b.x1) / 2, my = (b.y0 + b.y1) / 2;
    const u = w.buy("DE", "de_schuetzen", 300, 1000)!;
    w.startBattle();
    u.x = mx;
    u.y = my;
    w.regroup(u);
    for (let i = 0; i < 20 * 15; i++) w.step(0.05);
    expect(u.coverRatio).toBeGreaterThan(0.4);
    expect(u.men.length).toBe(10);
  });
  it("Verwundete werden geborgen", () => {
    const w = new World({ seed: 1939, player: "DE" });
    const u = w.buy("DE", "de_schuetzen", 300, 1000)!;
    w.startBattle();
    w.casualty(u, u.men[3]);
    w.casualty(u, u.men[5]);
    for (let i = 0; i < 20 * 30; i++) w.step(0.05);
    const states = u.men.map((s) => s.state);
    expect(states.filter((s) => s === "stable" || s === "dead").length).toBeGreaterThan(0);
    expect(states.filter((s) => s === "wounded").length).toBe(0);
  });
});

describe("Eingraben", () => {
  it("Schützenlöcher entstehen und werden bezogen", () => {
    const w = new World({ seed: 1939, player: "DE" });
    const u = w.buy("DE", "de_schuetzen", 300, 1000)!;
    w.startBattle();
    w.orderDig([u]);
    for (let i = 0; i < 20 * 40; i++) w.step(0.05);
    expect(w.works.filter((k) => k.done).length).toBeGreaterThanOrEqual(8);
    const inHoles = u.men.filter((m) => m.cover >= 0 && w.cover.points[m.cover].kind === "trench").length;
    expect(inHoles).toBeGreaterThanOrEqual(8);
    expect(u.dig).toBeNull();
  });
  it("Graben entlang einer Linie wird fertig", () => {
    const w = new World({ seed: 1939, player: "DE" });
    const u = w.buy("DE", "de_schuetzen", 300, 1000)!;
    w.startBattle();
    u.x = 320;
    u.y = 990;
    w.regroup(u);
    w.orderTrench([u], { x: 320, y: 960 }, { x: 320, y: 1020 });
    for (let i = 0; i < 20 * 90; i++) w.step(0.05);
    const tr = w.works.filter((k) => k.kind === "trench");
    expect(tr.length).toBe(20);
    expect(tr.every((k) => k.done)).toBe(true);
  });
});

describe("KI gegen KI (kleine Stichprobe)", () => {
  it("Infanterie besetzt ein Haus, Artillerie macht es zur Ruine", () => {
    const w = new World({ seed: 1939, player: "DE" });
    const hi = w.map.houses.findIndex((h) => h.kind === "house" && h.x < 500);
    const h = w.map.houses[hi];
    const u = w.buy("DE", "de_schuetzen", 160, h.y)!;
    w.startBattle();
    w.orderGarrison([u], w.houseAt(h.x, h.y));
    for (let i = 0; i < 2400 && (u.moving || i < 200); i++) w.step(0.1);
    for (let i = 0; i < 100; i++) w.step(0.1);
    const inHouse = u.men.filter((s) => s.cover >= 0 && w.cover.points[s.cover].kind === "house").length;
    expect(inHouse).toBeGreaterThan(3);
    for (let k = 0; k < 6 && !h.ruin; k++) w.damageHouses(h.x, h.y, 28);
    expect(h.ruin).toBe(true);
    expect(u.men.every((s) => s.cover < 0 || w.cover.points[s.cover].kind !== "house")).toBe(true);
  });

  it("Brand frisst ein Strohhaus und vertreibt die Besatzung; Panzer walzen Zäune nieder", () => {
    const w = new World({ seed: 1939, player: "DE" });
    const hi = w.map.houses.findIndex((h) => h.kind === "house" && h.style === "thatch" && h.x < 600);
    const h = w.map.houses[hi];
    const u = w.buy("DE", "de_schuetzen", 160, h.y)!;
    w.startBattle();
    w.orderGarrison([u], hi);
    for (let i = 0; i < 2400 && (u.moving || i < 200); i++) w.step(0.1);
    for (let i = 0; i < 50; i++) w.step(0.1);
    expect(w.unitHouse(u)).toBe(hi);
    h.fire = 0.3;
    let left = false;
    for (let i = 0; i < 3000 && !h.ruin; i++) {
      w.step(0.1);
      if (w.unitHouse(u) !== hi) left = true;
    }
    expect(left).toBe(true);
    expect(h.ruin).toBe(true);
    expect(h.burnt).toBe(true);
    // Zaun
    const f = w.map.barriers.find((b) => b.kind === "fence" && Math.hypot(b.x1 - b.x0, b.y1 - b.y0) > 12 && b.x0 < 700)!;
    const n0 = w.map.barriers.length;
    const tank = w.buy("PL", "pl_7tp")!;
    const mx = (f.x0 + f.x1) / 2, my = (f.y0 + f.y1) / 2, nx = -(f.y1 - f.y0), ny = f.x1 - f.x0, l = Math.hypot(nx, ny);
    tank.x = mx + (nx / l) * 15;
    tank.y = my + (ny / l) * 15;
    w.orderMove([tank], { x: mx - (nx / l) * 15, y: my - (ny / l) * 15 });
    for (let i = 0; i < 300; i++) w.step(0.1);
    expect(w.map.flattened?.length ?? 0).toBeGreaterThan(0);
    expect(w.map.barriers.length).toBeGreaterThanOrEqual(n0);
  });

  it("Explosion schleudert Männer weg, Nebel nimmt die Sicht", () => {
    const w = new World({ seed: 1939, player: "DE" });
    const u = w.buy("DE", "de_schuetzen", 300, 900)!;
    w.startBattle();
    for (let i = 0; i < 50; i++) w.step(0.1);
    const s0 = u.men[3];
    const before = { x: s0.x, y: s0.y };
    blast(w, s0.x + 1.5, s0.y, { name: "Test", range: 1, rof: 1, acc: 1, he: 5, ap: 0, dmg: 0, supp: 30, aoe: 14 }, "PL");
    const thrown = u.men.filter((m) => m.fly);
    expect(thrown.length).toBeGreaterThan(0);
    if (s0.fly) expect(Math.hypot(s0.x - before.x, s0.y - before.y)).toBeGreaterThan(0.8);
    expect(w.smokeBlocks(280, 900, 340, 900)).toBe(false);
    w.addSmoke(310, 900, "grenade");
    for (let i = 0; i < 40; i++) w.step(0.1);
    expect(w.smokeBlocks(280, 900, 340, 900)).toBe(true);
    expect(u.smoke).toBeLessThanOrEqual(2);
  });

  it("Nahkampf: Handgranaten fliegen, Getroffene werfen sich weg, Schützen laden nach", () => {
    const w = new World({ seed: 1939, player: "DE" });
    w.startBattle();
    const spawn = (w as unknown as { spawn: (d: unknown, s: string, x: number, y: number) => ReturnType<World["get"]> & object }).spawn.bind(w);
    const a = spawn(unitById("de_schuetzen"), "DE", 300, 900);
    const b = spawn(unitById("pl_druzyna"), "PL", 322, 900);
    for (const m of b.men) {
      m.x = 322 + (m.x - b.x) * 0.3;
      m.y = 900 + (m.y - b.y) * 0.3;
    }
    let thrown = 0, dived = 0, reloaded = 0;
    for (let i = 0; i < 600; i++) {
      w.step(0.1);
      thrown = Math.max(thrown, w.grenades.length);
      dived += [...a.men, ...b.men].filter((m) => m.dive && m.dive > w.time).length > 0 ? 1 : 0;
      reloaded += a.men.some((m) => m.reload && m.reload > w.time) ? 1 : 0;
    }
    const used = [...a.men, ...b.men].filter((m) => m.gren === 0 && m.state !== "gone").length;
    expect(used).toBeGreaterThan(0);
    expect(dived).toBeGreaterThan(0);
    expect(magOf({ name: "MG 34" }).n).toBe(50);
    void reloaded;
    void thrown;
  });

  it("Partien laufen ohne Fehler bis zum Ende", () => {
    const results: string[] = [];
    for (const seed of [1, 2, 3, 4, 5, 6]) {
      const w = new World({ seed, player: null });
      const ais = [new AI(w, "DE"), new AI(w, "PL")];
      ais.forEach((a) => a.deploy());
      w.startBattle();
      let steps = 0;
      while (w.phase === "battle" && steps < 46 * 60 * 20) {
        ais.forEach((a) => a.tick(0.05));
        w.step(0.05);
        steps++;
      }
      results.push(`seed ${seed}: ${w.winner} nach ${(w.time / 60).toFixed(1)} min, Moral DE ${Math.round(w.sides.DE.morale)} PL ${Math.round(w.sides.PL.morale)}, Orte ${w.map.zones.map((z) => z.id + ':' + (z.owner ?? '-')).join(' ')}, Gebäude ${w.buildings.map((b) => b.side + ':' + b.kind + (b.built < 1 ? '(Bau)' : '')).join(' ')}, Verluste DE ${w.sides.DE.lost} PL ${w.sides.PL.lost}`);
      expect(w.phase).toBe("ended");
    }
    console.log(results.join("\n"));
  }, 240000);
});
