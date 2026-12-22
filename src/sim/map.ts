// Karte: Geländeraster, Höhen, Sichtlinie.
//
// Die Karte ist ein Raster aus Zellen von 25 x 25 m. Jede Zelle hat einen Geländetyp
// und eine Höhe. Darauf bauen Bewegung (Pathfinding), Deckung und Sichtlinie auf.

import type { Mobility, Nation } from "../data/types";
import { Rng } from "./rng";

export const T = {
  OPEN: 0,
  FOREST: 1,
  TOWN: 2,
  ROAD: 3,
  RIVER: 4,
  BRIDGE: 5,
  FORD: 6,
} as const;
export type Terrain = (typeof T)[keyof typeof T];

export const TERRAIN_NAME: Record<number, string> = {
  0: "Offenes Gelände",
  1: "Wald",
  2: "Ortschaft",
  3: "Strasse",
  4: "Fluss",
  5: "Brücke",
  6: "Furt",
};

/** Höhe von Hindernissen über dem Boden (blockiert Sicht) */
const OBSTACLE: Record<number, number> = { 0: 0, 1: 14, 2: 9, 3: 0, 4: 0, 5: 0, 6: 0 };

/** Anteil der Strassengeschwindigkeit je Bewegungsklasse und Gelände. 0 = unpassierbar */
export const SPEED_FACTOR: Record<Mobility, number[]> = {
  //        OPEN  FOREST TOWN  ROAD  RIVER BRIDGE FORD
  foot:   [0.9,  0.7,   0.85, 1.0,  0,    1.0,   0.4],
  horse:  [0.9,  0.5,   0.8,  1.0,  0,    1.0,   0.5],
  wheel:  [0.5,  0.2,   0.7,  1.0,  0,    1.0,   0.2],
  track:  [0.75, 0.35,  0.7,  1.0,  0,    1.0,   0.35],
  towed:  [0.5,  0.2,   0.7,  1.0,  0,    1.0,   0.2],
};

/** Deckung: Faktor auf Treffer, Verluste und Unterdrückung */
export const COVER: Record<number, { hit: number; dmg: number; supp: number }> = {
  0: { hit: 1.0, dmg: 1.0, supp: 1.0 },
  1: { hit: 0.65, dmg: 0.7, supp: 0.7 },
  2: { hit: 0.55, dmg: 0.6, supp: 0.65 },
  3: { hit: 1.0, dmg: 1.0, supp: 1.0 },
  4: { hit: 1.0, dmg: 1.0, supp: 1.0 },
  5: { hit: 1.0, dmg: 1.0, supp: 1.0 },
  6: { hit: 1.1, dmg: 1.0, supp: 1.2 },
};

/** Tarnfaktor des Geländes auf die Entdeckungsdistanz */
export const CONCEAL: Record<number, number> = { 0: 1, 1: 0.5, 2: 0.55, 3: 1, 4: 1, 5: 1, 6: 1 };

export interface Point {
  x: number;
  y: number;
}

export interface Zone {
  id: string;
  name: string;
  x: number;
  y: number;
  r: number;
  owner: Nation | null;
}

export interface House {
  x: number;
  y: number;
  /** Länge entlang des Firsts */
  w: number;
  h: number;
  a: number;
  kind: "house" | "barn" | "church";
}

export interface Tree {
  x: number;
  y: number;
  r: number;
  conifer: boolean;
}

/** Hecke, Zaun oder Mauer: niedrige Hindernisse, hinter denen Infanterie Deckung findet */
export interface Barrier {
  x0: number;
  y0: number;
  x1: number;
  y1: number;
  kind: "hedge" | "fence" | "wall";
}

export interface GameMap {
  name: string;
  w: number; // Zellen
  h: number;
  cell: number; // m pro Zelle
  width: number; // m
  height: number;
  terrain: Uint8Array;
  elev: Float32Array;
  roads: Point[][];
  river: Point[];
  houses: House[];
  trees: Tree[];
  barriers: Barrier[];
  zones: Zone[];
  entries: Record<Nation, Point[]>;
  deploy: Record<Nation, { x0: number; x1: number }>;
}

// ------------------------------------------------------------------ Hilfsfunktionen

export const idx = (m: GameMap, cx: number, cy: number) => cy * m.w + cx;

export function cellOf(m: GameMap, x: number, y: number): [number, number] {
  const cx = Math.min(m.w - 1, Math.max(0, Math.floor(x / m.cell)));
  const cy = Math.min(m.h - 1, Math.max(0, Math.floor(y / m.cell)));
  return [cx, cy];
}

export function terrainAt(m: GameMap, x: number, y: number): number {
  const [cx, cy] = cellOf(m, x, y);
  return m.terrain[idx(m, cx, cy)];
}

/** bilinear interpolierte Bodenhöhe */
export function elevAt(m: GameMap, x: number, y: number): number {
  const fx = Math.min(m.w - 1.001, Math.max(0, x / m.cell - 0.5));
  const fy = Math.min(m.h - 1.001, Math.max(0, y / m.cell - 0.5));
  const x0 = Math.floor(fx), y0 = Math.floor(fy);
  const tx = fx - x0, ty = fy - y0;
  const a = m.elev[idx(m, x0, y0)], b = m.elev[idx(m, x0 + 1, y0)];
  const c = m.elev[idx(m, x0, y0 + 1)], d = m.elev[idx(m, x0 + 1, y0 + 1)];
  return (a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty;
}

/**
 * Sichtlinie zwischen zwei Punkten (Augenhöhe 2 m).
 * Blockiert, wenn Boden plus Hindernis (Wald, Häuser) über die Verbindungslinie ragt.
 * Die ersten und letzten 35 m werden ignoriert: Wer am Waldrand steht, sieht hinaus
 * und kann gesehen werden.
 */
export function lineOfSight(m: GameMap, x0: number, y0: number, x1: number, y1: number): boolean {
  const dx = x1 - x0, dy = y1 - y0;
  const dist = Math.hypot(dx, dy);
  if (dist < 70) return true;
  const z0 = elevAt(m, x0, y0) + 2;
  const z1 = elevAt(m, x1, y1) + 2;
  const step = m.cell / 2;
  const n = Math.ceil(dist / step);
  const edge = 35 / dist;
  for (let i = 1; i < n; i++) {
    const t = i / n;
    const x = x0 + dx * t, y = y0 + dy * t;
    const nearEnd = t < edge || t > 1 - edge;
    const ground = elevAt(m, x, y) + (nearEnd ? 0 : OBSTACLE[terrainAt(m, x, y)]);
    if (ground > z0 + (z1 - z0) * t) return false;
  }
  return true;
}

// ------------------------------------------------------------------ Kartengenerator

function valueNoise(rng: Rng, w: number, h: number, scale: number): Float32Array {
  const gw = Math.ceil(w / scale) + 2, gh = Math.ceil(h / scale) + 2;
  const grid = new Float32Array(gw * gh).map(() => rng.next());
  const out = new Float32Array(w * h);
  const s = (t: number) => t * t * (3 - 2 * t);
  for (let y = 0; y < h; y++)
    for (let x = 0; x < w; x++) {
      const fx = x / scale, fy = y / scale;
      const x0 = Math.floor(fx), y0 = Math.floor(fy);
      const tx = s(fx - x0), ty = s(fy - y0);
      const a = grid[y0 * gw + x0], b = grid[y0 * gw + x0 + 1];
      const c = grid[(y0 + 1) * gw + x0], d = grid[(y0 + 1) * gw + x0 + 1];
      out[y * w + x] = (a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty;
    }
  return out;
}

function distToPolyline(p: Point, line: Point[]): number {
  let best = Infinity;
  for (let i = 0; i < line.length - 1; i++) {
    const a = line[i], b = line[i + 1];
    const vx = b.x - a.x, vy = b.y - a.y;
    const l2 = vx * vx + vy * vy || 1;
    const t = Math.max(0, Math.min(1, ((p.x - a.x) * vx + (p.y - a.y) * vy) / l2));
    best = Math.min(best, Math.hypot(p.x - (a.x + vx * t), p.y - (a.y + vy * t)));
  }
  return best;
}

/** Linienzug mit leichten Kurven zwischen Stützpunkten */
function wiggle(rng: Rng, pts: Point[], amp: number): Point[] {
  const out: Point[] = [];
  for (let i = 0; i < pts.length - 1; i++) {
    const a = pts[i], b = pts[i + 1];
    const segs = Math.max(2, Math.round(Math.hypot(b.x - a.x, b.y - a.y) / 120));
    const nx = -(b.y - a.y), ny = b.x - a.x;
    const nl = Math.hypot(nx, ny) || 1;
    const phase = rng.range(0, 6.28);
    for (let s = 0; s < segs; s++) {
      const t = s / segs;
      const off = Math.sin(t * Math.PI) * Math.sin(phase + t * 5) * amp;
      out.push({ x: a.x + (b.x - a.x) * t + (nx / nl) * off, y: a.y + (b.y - a.y) * t + (ny / nl) * off });
    }
  }
  out.push(pts[pts.length - 1]);
  return out;
}

/**
 * Szenario "An der Warthe": Eine polnische Verteidigungslinie hinter einem Fluss.
 * Die Deutschen kommen von Westen und müssen über zwei Brücken oder eine Furt.
 * Drei Dörfer in der Kartenmitte sind die Kontrollzonen.
 */
export function generateMap(seed = 1939): GameMap {
  const rng = new Rng(seed);
  const cell = 25, w = 128, h = 80;
  const width = w * cell, height = h * cell;
  const n = w * h;
  const terrain = new Uint8Array(n);
  const elev = new Float32Array(n);

  // Höhen: zwei Rauschebenen, Hügelzüge bis rund 40 m
  const n1 = valueNoise(rng, w, h, 22);
  const n2 = valueNoise(rng, w, h, 8);

  // Fluss von Nord nach Süd
  const river: Point[] = [];
  for (let y = -50; y <= height + 50; y += 50) {
    river.push({ x: 1150 + 110 * Math.sin(y / 320) + 50 * Math.sin(y / 120 + 1), y });
  }

  const zones: Zone[] = [
    { id: "A", name: "Dąbrowa", x: 1600, y: 430, r: 190, owner: null },
    { id: "B", name: "Sieradz-Wola", x: 1750, y: 1000, r: 200, owner: null },
    { id: "C", name: "Kłodawa", x: 1550, y: 1600, r: 190, owner: null },
  ];

  const roads: Point[][] = [
    wiggle(rng, [{ x: 0, y: 1000 }, { x: 900, y: 980 }, { x: 1750, y: 1000 }, { x: 2600, y: 1020 }, { x: width, y: 1000 }], 40),
    wiggle(rng, [{ x: 0, y: 380 }, { x: 800, y: 420 }, { x: 1600, y: 430 }, { x: 2500, y: 560 }, { x: width, y: 620 }], 50),
    wiggle(rng, [{ x: 0, y: 1700 }, { x: 900, y: 1660 }, { x: 1550, y: 1600 }, { x: 2400, y: 1640 }, { x: width, y: 1650 }], 50),
    wiggle(rng, [{ x: 1600, y: 430 }, { x: 1720, y: 700 }, { x: 1750, y: 1000 }, { x: 1650, y: 1300 }, { x: 1550, y: 1600 }], 30),
    wiggle(rng, [{ x: 2500, y: 560 }, { x: 2600, y: 1020 }, { x: 2400, y: 1640 }], 40),
  ];

  for (let cy = 0; cy < h; cy++)
    for (let cx = 0; cx < w; cx++) {
      const i = cy * w + cx;
      const p = { x: (cx + 0.5) * cell, y: (cy + 0.5) * cell };
      let e = n1[i] * 32 + n2[i] * 9;
      const dr = distToPolyline(p, river);
      // Flusstal absenken
      e -= Math.max(0, 1 - dr / 500) * 14;
      // Dörfer leicht einebnen
      for (const z of zones) {
        const dz = Math.hypot(p.x - z.x, p.y - z.y);
        if (dz < 300) e = e * (0.6 + 0.4 * (dz / 300)) + 4 * (1 - dz / 300);
      }
      elev[i] = Math.max(0, e);
    }

  // Wald
  const forestNoise = valueNoise(rng, w, h, 10);
  const forestBig = valueNoise(rng, w, h, 30);
  for (let i = 0; i < n; i++) {
    if (forestNoise[i] * 0.6 + forestBig[i] * 0.6 > 0.78) terrain[i] = T.FOREST;
  }

  // Ortschaften mit Häusern
  const houses: House[] = [];
  for (const z of zones) {
    const rr = z.r * 0.8;
    for (let cy = 0; cy < h; cy++)
      for (let cx = 0; cx < w; cx++) {
        const px = (cx + 0.5) * cell, py = (cy + 0.5) * cell;
        if (Math.hypot(px - z.x, py - z.y) < rr * (0.85 + 0.3 * n2[cy * w + cx])) terrain[cy * w + cx] = T.TOWN;
      }
  }
  // Häuser entlang der Dorfstrassen, Giebel zur Strasse, dazu Scheunen und eine Kirche
  const fits = (hx: number, hy: number, rad: number) =>
    houses.every((o) => Math.hypot(o.x - hx, o.y - hy) > rad + Math.max(o.w, o.h) * 0.55) &&
    roads.every((r) => distToPolyline({ x: hx, y: hy }, r) > rad + 5);
  for (const z of zones) {
    const rr = z.r * 0.8;
    // Kirche nahe der Dorfmitte
    for (let t = 0; t < 40; t++) {
      const cx = z.x + rng.range(-50, 50), cy = z.y + rng.range(-50, 50);
      if (fits(cx, cy, 20)) {
        houses.push({ x: cx, y: cy, w: 34, h: 16, a: rng.range(-0.2, 0.2), kind: "church" });
        break;
      }
    }
    for (const r of roads) {
      for (let i = 0; i < r.length - 1; i++) {
        const a = r[i], b = r[i + 1];
        const len = Math.hypot(b.x - a.x, b.y - a.y);
        const ang = Math.atan2(b.y - a.y, b.x - a.x);
        for (let d = 0; d < len; d += 30) {
          const px = a.x + Math.cos(ang) * d, py = a.y + Math.sin(ang) * d;
          if (Math.hypot(px - z.x, py - z.y) > rr) continue;
          for (const side of [-1, 1]) {
            if (rng.next() < 0.2) continue;
            const hw = rng.range(16, 24), hh = rng.range(11, 15);
            const off = hh / 2 + rng.range(9, 14);
            const hx = px + Math.cos(ang + side * Math.PI / 2) * off, hy = py + Math.sin(ang + side * Math.PI / 2) * off;
            if (fits(hx, hy, Math.max(hw, hh) * 0.55)) houses.push({ x: hx, y: hy, w: hw, h: hh, a: ang, kind: "house" });
            // Scheune dahinter
            if (rng.next() < 0.45) {
              const off2 = off + hh / 2 + rng.range(14, 20);
              const bx = px + Math.cos(ang + side * Math.PI / 2) * off2, by = py + Math.sin(ang + side * Math.PI / 2) * off2;
              const bw = rng.range(22, 30), bh = rng.range(12, 16);
              if (Math.hypot(bx - z.x, by - z.y) < rr && fits(bx, by, Math.max(bw, bh) * 0.55)) houses.push({ x: bx, y: by, w: bw, h: bh, a: ang + rng.range(-0.1, 0.1), kind: "barn" });
            }
          }
        }
      }
    }
    // einzelne Höfe abseits
    for (let k = 0; k < 10; k++) {
      const a = rng.range(0, Math.PI * 2), d = rng.range(0.4, 0.9) * rr;
      const hx = z.x + Math.cos(a) * d, hy = z.y + Math.sin(a) * d;
      const hw = rng.range(16, 24), hh = rng.range(11, 15);
      if (fits(hx, hy, Math.max(hw, hh) * 0.55)) houses.push({ x: hx, y: hy, w: hw, h: hh, a: rng.range(0, Math.PI), kind: "house" });
    }
  }

  // Strassen: Wald entlang der Strasse roden. dRoad merkt sich die Distanz zur nächsten Strasse.
  const dRoad = new Float32Array(n);
  for (let cy = 0; cy < h; cy++)
    for (let cx = 0; cx < w; cx++) {
      const i = cy * w + cx;
      const p = { x: (cx + 0.5) * cell, y: (cy + 0.5) * cell };
      let d = Infinity;
      for (const r of roads) d = Math.min(d, distToPolyline(p, r));
      dRoad[i] = d;
      if (d < cell * 0.75) terrain[i] = T.ROAD;
      else if (d < cell * 1.6 && terrain[i] === T.FOREST) terrain[i] = T.OPEN;
    }

  // Fluss zuletzt. Wo eine Strasse ihn kreuzt: Brücke (im Süden eine Furt), drei Zellen breit.
  for (let cy = 0; cy < h; cy++)
    for (let cx = 0; cx < w; cx++) {
      const i = cy * w + cx;
      const p = { x: (cx + 0.5) * cell, y: (cy + 0.5) * cell };
      const d = distToPolyline(p, river);
      if (d < 30) {
        if (dRoad[i] < 40) terrain[i] = p.y > 1450 ? T.FORD : T.BRIDGE;
        else terrain[i] = T.RIVER;
      } else if (d < 60 && terrain[i] === T.FOREST) {
        terrain[i] = T.OPEN; // Uferwiesen
      }
    }

  // Bäume: einzelne Stämme, damit Soldaten dahinter Deckung finden
  const trees: Tree[] = [];
  for (let cy = 0; cy < h; cy++)
    for (let cx = 0; cx < w; cx++) {
      if (terrain[cy * w + cx] !== T.FOREST) continue;
      for (let k = 0; k < 4; k++)
        trees.push({ x: (cx + rng.next()) * cell, y: (cy + rng.next()) * cell, r: 3.5 + rng.next() * 4.5, conifer: rng.next() > 0.55 });
    }

  // Hecken entlang von Feldrändern, Zäune in den Dörfern, Mauer um die Kirche
  const barriers: Barrier[] = [];
  const openAt = (x: number, y: number) => {
    if (x < 0 || y < 0 || x >= width || y >= height) return false;
    const t = terrain[Math.floor(y / cell) * w + Math.floor(x / cell)];
    return t === T.OPEN;
  };
  for (let k = 0; k < 140; k++) {
    let x = rng.range(100, width - 100), y = rng.range(60, height - 60);
    if (!openAt(x, y)) continue;
    const ang = rng.pick([0, Math.PI / 2]) + rng.range(-0.12, 0.12);
    const len = rng.range(60, 220);
    const kind = rng.next() < 0.8 ? "hedge" : "fence";
    let x0 = x, y0 = y;
    for (let d = 0; d < len; d += 5) {
      const nx = x + Math.cos(ang) * 5, ny = y + Math.sin(ang) * 5;
      if (!openAt(nx, ny)) break;
      x = nx;
      y = ny;
    }
    if (Math.hypot(x - x0, y - y0) > 30) barriers.push({ x0, y0, x1: x, y1: y, kind });
  }
  for (const hs of houses) {
    const ca = Math.cos(hs.a), sa = Math.sin(hs.a);
    if (hs.kind === "church") {
      // Kirchhofmauer
      const W2 = hs.w / 2 + 14, H2 = hs.h / 2 + 12;
      const c = [[-W2, -H2], [W2, -H2], [W2, H2], [-W2, H2]].map(([a, b]) => ({ x: hs.x + a * ca - b * sa, y: hs.y + a * sa + b * ca }));
      for (let i = 0; i < 4; i++) {
        const a = c[i], b = c[(i + 1) % 4];
        if (i === 2) {
          // Tor
          barriers.push({ x0: a.x, y0: a.y, x1: a.x + (b.x - a.x) * 0.4, y1: a.y + (b.y - a.y) * 0.4, kind: "wall" });
          barriers.push({ x0: a.x + (b.x - a.x) * 0.6, y0: a.y + (b.y - a.y) * 0.6, x1: b.x, y1: b.y, kind: "wall" });
        } else barriers.push({ x0: a.x, y0: a.y, x1: b.x, y1: b.y, kind: "wall" });
      }
    } else if (hs.kind === "house" && rng.next() < 0.6) {
      // Gartenzaun hinter dem Haus
      const back = hs.h / 2 + 10, half = hs.w / 2 + 4;
      const p0 = { x: hs.x + -half * ca - back * sa, y: hs.y + -half * sa + back * ca };
      const p1 = { x: hs.x + half * ca - back * sa, y: hs.y + half * sa + back * ca };
      barriers.push({ x0: p0.x, y0: p0.y, x1: p1.x, y1: p1.y, kind: "fence" });
    }
  }

  return {
    name: "An der Warthe, September 1939",
    w, h, cell, width, height, terrain, elev, roads, river, houses, trees, barriers, zones,
    entries: {
      DE: [{ x: 30, y: 380 }, { x: 30, y: 1000 }, { x: 30, y: 1700 }],
      PL: [{ x: width - 30, y: 620 }, { x: width - 30, y: 1000 }, { x: width - 30, y: 1650 }],
    },
    deploy: { DE: { x0: 0, x1: 600 }, PL: { x0: 2300, x1: width } },
  };
}
