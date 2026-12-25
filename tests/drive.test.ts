import { describe, expect, it } from "vitest";
import { World } from "../src/sim/world";

/** Fahrphysik: Panzer beschleunigen langsam, bremsen vor dem Ziel, Geschütze protzen auf */
describe("Fahrphysik", () => {
  const setup = (id: string) => {
    const w = new World({ seed: 7, player: "DE" });
    const h = w.map.hq.DE;
    const u = w.buy("DE", id, h.x + 60, h.y)!;
    w.startBattle();
    for (const o of w.units) if (o !== u) o.x = -9999;
    return { w, u, h };
  };
  it("Pz IV braucht Sekunden bis zur Marschgeschwindigkeit und hält am Ziel an", () => {
    const { w, u } = setup("de_pz4");
    u.heading = 0;
    u.path = [{ x: u.x + 150, y: u.y }];
    const log: number[] = [];
    for (let i = 0; i < 600; i++) {
      w.step(0.1);
      if (i % 10 === 9) log.push(+u.v.toFixed(2));
    }
    console.log("Pz IV v/s:", log.slice(0, 40).join(" "));
    expect(log[0]).toBeLessThan(1.0); // nach 1 s noch keine 4 km/h
    expect(Math.max(...log)).toBeGreaterThan(2.5);
    expect(u.v).toBeLessThan(0.05);
  });
  it("leFH 18 protzt für weite Wege auf und fährt mit dem Gespann", () => {
    const { w, u } = setup("de_lefh18");
    w.orderMove([u], { x: u.x + 260, y: u.y + 30 });
    let lim = false, t = 0;
    for (let i = 0; i < 3000 && (u.moving || u.path.length || u.limberLeft > 0 || i < 50); i++) {
      w.step(0.1);
      if (u.limbered) lim = true;
      t += 0.1;
    }
    console.log("leFH Fahrzeit", t.toFixed(0), "s");
    expect(lim).toBe(true);
    expect(u.limbered).toBe(false);
  });
});
