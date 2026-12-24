// Deckungspunkte für einzelne Soldaten (angelehnt an Defilade).
//
// Jeder Deckungspunkt ist eine Stelle, an die sich ein Soldat legen kann: hinter einer Hecke,
// einem Zaun, einer Mauer, einem Baumstamm, an einer Hausecke, in einem Granattrichter oder
// im Inneren eines Hauses. Er hat
//  - q: Faktor auf die Trefferwahrscheinlichkeit (kleiner = bessere Deckung)
//  - qHe: Faktor gegen Splitter
//  - (nx, ny): Richtung, aus der die Deckung schützt. (0, 0) = rundum.
// Schiesst der Gegner von der ungeschützten Seite (Flanke), wirkt die Deckung kaum.

import type { GameMap } from "./map";

export type CoverKind = "hedge" | "fence" | "wall" | "tree" | "house" | "corner" | "crater" | "wreck" | "trench" | "rubble";

export interface CoverPoint {
  x: number;
  y: number;
  q: number;
  qHe: number;
  nx: number;
  ny: number;
  kind: CoverKind;
  /** ID des Soldaten, der hier liegt (0 = frei) */
  occ: number;
  /** Index des Hauses bei Gebäuden */
  house: number;
}

export const COVER_NAME: Record<CoverKind, string> = {
  hedge: "Hecke",
  fence: "Zaun",
  wall: "Mauer",
  tree: "Baum",
  house: "Gebäude",
  corner: "Hausecke",
  crater: "Trichter",
  wreck: "Wrack",
  trench: "Schützenloch/Graben",
  rubble: "Trümmer",
};

const CELL = 20;

export class CoverGrid {
  points: CoverPoint[] = [];
  private grid: number[][];
  private gw: number;
  private gh: number;

  constructor(private m: GameMap) {
    this.gw = Math.ceil(m.width / CELL);
    this.gh = Math.ceil(m.height / CELL);
    this.grid = Array.from({ length: this.gw * this.gh }, () => []);
    this.build();
  }

  add(p: Omit<CoverPoint, "occ" | "house"> & { house?: number }): number {
    if (p.x < 0 || p.y < 0 || p.x >= this.m.width || p.y >= this.m.height) return -1;
    const i = this.points.length;
    this.points.push({ ...p, occ: 0, house: p.house ?? -1 });
    this.grid[Math.floor(p.y / CELL) * this.gw + Math.floor(p.x / CELL)].push(i);
    return i;
  }

  /** alle Deckungspunkte im Umkreis r */
  near(x: number, y: number, r: number): number[] {
    const out: number[] = [];
    const x0 = Math.max(0, Math.floor((x - r) / CELL)), x1 = Math.min(this.gw - 1, Math.floor((x + r) / CELL));
    const y0 = Math.max(0, Math.floor((y - r) / CELL)), y1 = Math.min(this.gh - 1, Math.floor((y + r) / CELL));
    for (let gy = y0; gy <= y1; gy++)
      for (let gx = x0; gx <= x1; gx++)
        for (const i of this.grid[gy * this.gw + gx]) {
          const p = this.points[i];
          if ((p.x - x) ** 2 + (p.y - y) ** 2 <= r * r) out.push(i);
        }
    return out;
  }

  /**
   * Wirkung der Deckung gegen einen Schützen bei (sx, sy).
   * Liefert den Faktor auf die Trefferwahrscheinlichkeit.
   */
  protection(i: number, sx: number, sy: number): number {
    const p = this.points[i];
    if (!p.nx && !p.ny) return p.q;
    const dx = sx - p.x, dy = sy - p.y, l = Math.hypot(dx, dy) || 1;
    const dot = (dx / l) * p.nx + (dy / l) * p.ny;
    // frontal voll, schräg teilweise, von der Flanke kaum
    if (dot > 0.35) return p.q;
    if (dot > -0.1) return p.q + (1 - p.q) * 0.5;
    return 0.9;
  }

  private build() {
    const m = this.m;
    // Hecken, Zäune, Mauern: alle 3 m ein Punkt auf jeder Seite
    const Q = { hedge: [0.55, 0.85], fence: [0.75, 0.95], wall: [0.3, 0.55] } as const;
    for (const b of m.barriers) {
      const dx = b.x1 - b.x0, dy = b.y1 - b.y0, len = Math.hypot(dx, dy);
      const ux = dx / len, uy = dy / len, nx = -uy, ny = ux;
      const [q, qHe] = Q[b.kind];
      for (let d = 1.5; d < len; d += 3) {
        const x = b.x0 + ux * d, y = b.y0 + uy * d;
        // Punkt auf der Seite +n schützt gegen Schützen auf der Seite -n
        this.add({ x: x + nx * 1.3, y: y + ny * 1.3, q, qHe, nx: -nx, ny: -ny, kind: b.kind });
        this.add({ x: x - nx * 1.3, y: y - ny * 1.3, q, qHe, nx, ny, kind: b.kind });
      }
    }
    // Baumstämme: Deckung in Richtung des Stammes
    for (const t of m.trees) {
      const a = ((t.x * 13.7 + t.y * 7.3) % 6.28);
      this.add({ x: t.x + Math.cos(a) * 1.2, y: t.y + Math.sin(a) * 1.2, q: 0.6, qHe: 0.8, nx: -Math.cos(a), ny: -Math.sin(a), kind: "tree" });
    }
    // Häuser: Ecken aussen, Fensterplätze innen
    m.houses.forEach((h, hi) => {
      const ca = Math.cos(h.a), sa = Math.sin(h.a);
      const toW = (lx: number, ly: number) => ({ x: h.x + lx * ca - ly * sa, y: h.y + lx * sa + ly * ca });
      const hw = h.w / 2, hh = h.h / 2;
      for (const [sx, sy] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) {
        const p = toW(sx * (hw + 1.5), sy * (hh + 1.5));
        // Ecke schützt gegen Feuer von der Hausseite her
        const n = { x: h.x - p.x, y: h.y - p.y }, l = Math.hypot(n.x, n.y);
        this.add({ x: p.x, y: p.y, q: 0.4, qHe: 0.6, nx: n.x / l, ny: n.y / l, kind: "corner" });
      }
      // Fensterplätze wie in der Darstellung: Längsseiten alle ~3,2 m ein Fenster, je Giebel eines,
      // je Fenster zwei Mann; Scheunen nur Tor und Luken, schlechter geschützt
      const q = h.kind === "barn" ? 0.45 : h.kind === "church" || h.style === "brick" ? 0.25 : 0.32;
      const qHe = h.kind === "barn" ? 0.7 : h.style === "brick" || h.kind === "church" ? 0.45 : 0.55;
      const n = Math.max(1, Math.floor((h.w - 1.5) / 3.2));
      const step = h.w / (n + 1);
      const at = (lx: number, ly: number) => {
        const p = toW(lx, ly);
        this.add({ x: p.x, y: p.y, q, qHe, nx: 0, ny: 0, kind: "house", house: hi });
      };
      for (let k = 1; k <= n; k++) {
        if (h.kind === "barn" && k % 2 === 0) continue;
        for (const sy of [-1, 1]) for (const d of [-0.55, 0.55]) at(-hw + k * step + d, sy * (hh - 1));
      }
      if (h.kind !== "barn") for (const sx of [-1, 1]) for (const d of [-0.55, 0.55]) at(sx * (hw - 1), d);
    });
  }
}
