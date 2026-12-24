import { it, expect } from "vitest";
import { generateMap } from "../src/sim/map";
import { findPath } from "../src/sim/pathfinding";
it("alle Kartenvarianten: jedes HQ erreicht jeden Ort zu Fuss, mit Rad und Kette", () => {
  for (const size of [1100, 1500, 2200]) for (const towns of [3, 5]) for (const river of [true, false]) for (let seed = 1; seed <= 4; seed++) {
    const m = generateMap(seed, { size, towns, river });
    for (const mob of ["foot", "wheel", "track"] as const) for (const side of ["DE", "PL"] as const) for (const z of m.zones)
      expect(findPath(m, mob, m.hq[side], z.site).length, `${size} ${towns} ${river} ${seed} ${mob} ${side} ${z.id}`).toBeGreaterThan(0);
  }
}, 120000);
