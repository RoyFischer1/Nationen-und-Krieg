// Gegenstück zu Program.cs im Modus trace: gleiche Ausgabe aus dem TypeScript-Original
const f = Math.fround; for (const n of ["sin", "cos", "atan2", "asin", "log", "pow"] as const) { const o = Math[n] as (...a: number[]) => number; (Math as any)[n] = (...a: number[]) => f(o(...a)); }
Math.hypot = (...a: number[]) => Math.sqrt(a[0] * a[0] + (a[1] ?? 0) * (a[1] ?? 0));
import { World } from "../../src/sim/world"; import { AI } from "../../src/sim/ai";
const [, , seed, end, size, towns] = process.argv; const w = new World({ seed: +seed, player: null, map: { size: +(size ?? 1200), river: true, towns: +(towns ?? 3) } as any }); const ais = [new AI(w, "DE"), new AI(w, "PL")];
const r = (v: number) => String(+v.toFixed(3)); const sum = (a: Iterable<number>) => { let s = 0; for (const v of a) s += v; return s; }; const m = w.map;
console.log(`map ${sum(m.terrain)} ${+sum(m.elev).toFixed(4)} h${m.houses.length} b${m.barriers.length} t${m.trees.length} y${m.yards.length} c${w.cover.points.length} ${m.zones.map((z) => z.name).join(",")}`);
ais.forEach((a) => a.deploy()); w.startBattle(); let k = 0;
while (w.phase === "battle" && w.time < +end) { ais.forEach((a) => a.tick(0.05)); w.step(0.05); if (++k % 200 === 0) { const q = w.rng.next(); console.log(`${w.time.toFixed(0)} n${w.units.length} x${r(sum(w.units.map((u) => u.x)))} m${r(sum(w.units.map((u) => sum(u.men.map((s) => s.x + s.y)))))} s${r(sum(w.units.map((u) => u.supp)))} DE${r(w.sides.DE.morale)} PL${r(w.sides.PL.morale)} r${q.toFixed(6)}`); } }
