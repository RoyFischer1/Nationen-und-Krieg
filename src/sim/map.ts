// Karte: Geländeraster, Höhen, Sichtlinie, Gebäude.
//
// Die Karte ist ein Raster aus Zellen von 10 x 10 m (1,8 x 1,2 km, zwischen Company of Heroes
// und Steel Division). Jede Zelle hat einen Geländetyp und eine Höhe. Darauf bauen Bewegung
// (Pathfinding), Deckung, Tarnung und Sichtlinie auf. Gebäude sind eigene Objekte mit
// Strukturpunkten; ihre Zellen werden zu Trümmern, wenn sie einstürzen.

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
  HEDGE: 7,
  SCRUB: 8,
  SWAMP: 9,
  BUILDING: 10,
  RUIN: 11,
} as const;
export type Terrain = (typeof T)[keyof typeof T];

export const TERRAIN_NAME: Record<number, string> = {
  0: "Offenes Gelände",
  1: "Wald",
  2: "Ortschaft (Gärten)",
  3: "Strasse",
  4: "Fluss",
  5: "Brücke",
  6: "Furt",
  7: "Hecke",
  8: "Gestrüpp",
  9: "Sumpf",
  10: "Gebäude",
  11: "Trümmer",
};

/** Höhe von Hindernissen über dem Boden in m (blockiert Sicht) */
export const OBSTACLE: number[] = [0, 14, 2.5, 0, 0, 0, 0, 3, 2.2, 1.2, 8, 2.5];

/** Anteil der Strassengeschwindigkeit je Bewegungsklasse und Gelände. 0 = unpassierbar */
export const SPEED_FACTOR: Record<Mobility, number[]> = {
  //        OPEN  FOREST TOWN  ROAD  RIVER BRIDGE FORD  HEDGE SCRUB SWAMP BLDG  RUIN
  foot:   [0.9,  0.7,   0.85, 1.0,  0,    1.0,   0.4,  0.45, 0.65, 0.4,  0.6,  0.55],
  horse:  [0.9,  0.5,   0.8,  1.0,  0,    1.0,   0.5,  0.25, 0.5,  0.3,  0,    0.3],
  wheel:  [0.5,  0.15,  0.7,  1.0,  0,    1.0,   0.2,  0,    0.25, 0,    0,    0.1],
  track:  [0.75, 0.3,   0.7,  1.0,  0,    1.0,   0.35, 0.3,  0.55, 0.12, 0,    0.3],
  towed:  [0.5,  0.15,  0.7,  1.0,  0,    1.0,   0.2,  0,    0.25, 0,    0,    0.1],
};

/** Deckung des Standorts: Faktor auf Treffer, Verluste und Unterdrückung */
export const COVER: { hit: number; dmg: number; supp: number }[] = [
  { hit: 1.0, dmg: 1.0, supp: 1.0 }, // offen
  { hit: 0.65, dmg: 0.7, supp: 0.7 }, // Wald
  { hit: 0.8, dmg: 0.85, supp: 0.85 }, // Gärten, Zäune
  { hit: 1.0, dmg: 1.0, supp: 1.05 }, // Strasse
  { hit: 1.0, dmg: 1.0, supp: 1.0 },
  { hit: 1.0, dmg: 1.0, supp: 1.1 }, // Brücke
  { hit: 1.1, dmg: 1.0, supp: 1.25 }, // Furt: nass und ungeschützt
  { hit: 0.55, dmg: 0.55, supp: 0.65 }, // Hecke mit Wall
  { hit: 0.85, dmg: 0.9, supp: 0.9 }, // Gestrüpp: tarnt mehr, als es schützt
  { hit: 0.9, dmg: 0.9, supp: 1.15 }, // Sumpf
  { hit: 0.4, dmg: 0.4, supp: 0.5 }, // Gebäude
  { hit: 0.5, dmg: 0.5, supp: 0.6 }, // Trümmer
];

/** Tarnfaktor des Geländes auf die Entdeckungsdistanz */
export const CONCEAL: number[] = [1, 0.5, 0.75, 1.05, 1, 1.05, 1, 0.5, 0.55, 0.75, 0.45, 0.6];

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
  /** Dachdeckung: Stroh brennt, Ziegel und Blech nicht */
  roof: "thatch" | "shingle" | "tile" | "tin";
  /** brennt (verliert laufend Strukturpunkte) */
  burning: boolean;
  hp: number;
  maxHp: number;
  ruined: boolean;
  /** Rasterzellen, die das Gebäude belegt */
  cells: number[];
}

/** Feld für die Darstellung: Viereck aus dem verschobenen Raster */
export interface Field {
  pts: Point[];
  kind: "stubble" | "plough" | "meadow" | "beet" | "scrub";
  /** Richtung der Furchen */
  ang: number;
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
  /** Gebäude-Index je Zelle, -1 = kein Gebäude */
  bldg: Int16Array;
  roads: Point[][];
  river: Point[];
  houses: House[];
  hedges: Point[][];
  fields: Field[];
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
 * Sichtlinie zwischen zwei Punkten. h0/h1 = Höhe über Boden an Start und Ziel
 * (Augenhöhe 2 m; für "Rumpf in Deckung" prüft die Simulation zusätzlich 0,8 m).
 * Blockiert, wenn Boden plus Hindernis (Wald, Häuser, Hecken) über die Verbindungslinie ragt.
 * Die ersten und letzten 15 m werden ignoriert: Wer am Waldrand oder hinter der Hecke steht,
 * sieht hinaus und kann gesehen werden.
 */
export function lineOfSight(m: GameMap, x0: number, y0: number, x1: number, y1: number, h0 = 2, h1 = 2): boolean {
  const dx = x1 - x0, dy = y1 - y0;
  const dist = Math.hypot(dx, dy);
  if (dist < 30) return true;
  const z0 = elevAt(m, x0, y0) + h0;
  const z1 = elevAt(m, x1, y1) + h1;
  const step = m.cell / 2;
  const n = Math.ceil(dist / step);
  const edge = 15 / dist;
  for (let i = 1; i < n; i++) {
    const t = i / n;
    const x = x0 + dx * t, y = y0 + dy * t;
    const nearEnd = t < edge || t > 1 - edge;
    const ground = elevAt(m, x, y) + (nearEnd ? 0 : OBSTACLE[terrainAt(m, x, y)]);
    if (ground > z0 + (z1 - z0) * t) return false;
  }
  return true;
}

/** Gebäude einstürzen lassen: Zellen werden zu Trümmern */
export function ruinHouse(m: GameMap, h: House) {
  h.ruined = true;
  h.burning = false;
  h.hp = 0;
  for (const c of h.cells) m.terrain[c] = T.RUIN;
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

export function distToSegment(p: Point, a: Point, b: Point): number {
  const vx = b.x - a.x, vy = b.y - a.y;
  const l2 = vx * vx + vy * vy || 1;
  const t = Math.max(0, Math.min(1, ((p.x - a.x) * vx + (p.y - a.y) * vy) / l2));
  return Math.hypot(p.x - (a.x + vx * t), p.y - (a.y + vy * t));
}

export function distToPolyline(p: Point, line: Point[]): number {
  let best = Infinity;
  for (let i = 0; i < line.length - 1; i++) best = Math.min(best, distToSegment(p, line[i], line[i + 1]));
  return best;
}

/** Linienzug mit leichten Kurven zwischen Stützpunkten */
function wiggle(rng: Rng, pts: Point[], amp: number): Point[] {
  const out: Point[] = [];
  for (let i = 0; i < pts.length - 1; i++) {
    const a = pts[i], b = pts[i + 1];
    const segs = Math.max(2, Math.round(Math.hypot(b.x - a.x, b.y - a.y) / 60));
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

function insideRotRect(px: number, py: number, h: { x: number; y: number; w: number; h: number; a: number }, pad = 0) {
  const c = Math.cos(-h.a), s = Math.sin(-h.a);
  const dx = px - h.x, dy = py - h.y;
  const lx = dx * c - dy * s, ly = dx * s + dy * c;
  return Math.abs(lx) <= h.w / 2 + pad && Math.abs(ly) <= h.h / 2 + pad;
}

function pointInQuad(p: Point, q: Point[]): boolean {
  let sign = 0;
  for (let i = 0; i < 4; i++) {
    const a = q[i], b = q[(i + 1) % 4];
    const cr = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
    const sg = Math.sign(cr);
    if (sg === 0) continue;
    if (sign === 0) sign = sg;
    else if (sg !== sign) return false;
  }
  return true;
}

/**
 * Szenario "An der Warthe": Eine polnische Stellung auf dem Höhenzug östlich des Flusses.
 * Die Deutschen kommen von Westen durch Felder und Hecken und müssen über zwei Brücken
 * oder eine Furt. Drei Dörfer sind die Kontrollzonen.
 */
export function generateMap(seed = 1939): GameMap {
  const rng = new Rng(seed);
  const cell = 10, w = 180, h = 120;
  const width = w * cell, height = h * cell;
  const n = w * h;
  const terrain = new Uint8Array(n);
  const elev = new Float32Array(n);
  const bldg = new Int16Array(n).fill(-1);

  const n1 = valueNoise(rng, w, h, 30);
  const n2 = valueNoise(rng, w, h, 9);
  const n3 = valueNoise(rng, w, h, 4);

  // Fluss von Nord nach Süd
  const river: Point[] = [];
  const rp = rng.range(0, 6);
  for (let y = -40; y <= height + 40; y += 20) {
    river.push({ x: 760 + 70 * Math.sin(y / 260 + rp) + 28 * Math.sin(y / 90 + 1 + rp), y });
  }

  const zones: Zone[] = [
    { id: "A", name: "Dąbrowa", x: 1020, y: 250, r: 115, owner: null },
    { id: "B", name: "Wola", x: 1120, y: 610, r: 125, owner: null },
    { id: "C", name: "Kłodawa", x: 990, y: 960, r: 115, owner: null },
  ];

  const roads: Point[][] = [
    wiggle(rng, [{ x: 0, y: 600 }, { x: 500, y: 590 }, { x: 1120, y: 610 }, { x: 1500, y: 630 }, { x: width, y: 610 }], 18),
    wiggle(rng, [{ x: 0, y: 240 }, { x: 480, y: 262 }, { x: 1020, y: 250 }, { x: 1550, y: 330 }, { x: width, y: 360 }], 22),
    wiggle(rng, [{ x: 0, y: 1000 }, { x: 520, y: 980 }, { x: 990, y: 960 }, { x: 1480, y: 990 }, { x: width, y: 980 }], 22),
    wiggle(rng, [{ x: 1020, y: 250 }, { x: 1100, y: 430 }, { x: 1120, y: 610 }, { x: 1060, y: 800 }, { x: 990, y: 960 }], 14),
    wiggle(rng, [{ x: 1550, y: 330 }, { x: 1500, y: 630 }, { x: 1480, y: 990 }], 18),
    wiggle(rng, [{ x: 500, y: 590 }, { x: 430, y: 800 }, { x: 520, y: 980 }], 16),
  ];

  // Höhen: Hügelland, Flusstal, Höhenzug im Osten (polnische Stellung), Kuppe im Westen
  for (let cy = 0; cy < h; cy++)
    for (let cx = 0; cx < w; cx++) {
      const i = cy * w + cx;
      const p = { x: (cx + 0.5) * cell, y: (cy + 0.5) * cell };
      let e = n1[i] * 20 + n2[i] * 6 + n3[i] * 1.2;
      const dr = distToPolyline(p, river);
      e -= Math.max(0, 1 - dr / 320) * 12;
      e += 16 * Math.exp(-(((p.x - 1340) / 170) ** 2)) * (0.65 + 0.5 * n1[i]);
      e += 12 * Math.exp(-((Math.hypot(p.x - 360, p.y - 430) / 230) ** 2));
      for (const z of zones) {
        const dz = Math.hypot(p.x - z.x, p.y - z.y);
        if (dz < 200) e = e * (0.65 + 0.35 * (dz / 200)) + 3 * (1 - dz / 200);
      }
      elev[i] = Math.max(0, e);
    }

  // Felder: verschobenes Raster aus Vierecken, auf einigen Kanten Hecken
  const SP = 85;
  const gx = Math.ceil(width / SP) + 2, gy = Math.ceil(height / SP) + 2;
  const lat: Point[] = [];
  for (let j = 0; j < gy; j++)
    for (let i = 0; i < gx; i++) lat.push({ x: (i - 0.5) * SP + rng.range(-26, 26), y: (j - 0.5) * SP + rng.range(-26, 26) });
  const L = (i: number, j: number) => lat[j * gx + i];
  const fields: Field[] = [];
  const fieldOf = new Int16Array(n).fill(-1);
  const kinds: Field["kind"][] = ["stubble", "stubble", "stubble", "plough", "plough", "meadow", "meadow", "beet", "scrub"];
  for (let j = 0; j < gy - 1; j++)
    for (let i = 0; i < gx - 1; i++) {
      const pts = [L(i, j), L(i + 1, j), L(i + 1, j + 1), L(i, j + 1)];
      fields.push({ pts, kind: rng.pick(kinds), ang: Math.atan2(pts[1].y - pts[0].y, pts[1].x - pts[0].x) + (rng.next() < 0.5 ? 0 : Math.PI / 2) });
    }
  for (let cy = 0; cy < h; cy++)
    for (let cx = 0; cx < w; cx++) {
      const p = { x: (cx + 0.5) * cell, y: (cy + 0.5) * cell };
      const fi = Math.floor((p.x + SP / 2) / SP), fj = Math.floor((p.y + SP / 2) / SP);
      search: for (let dj = -1; dj <= 1; dj++)
        for (let di = -1; di <= 1; di++) {
          const ii = fi + di, jj = fj + dj;
          if (ii < 0 || jj < 0 || ii >= gx - 1 || jj >= gy - 1) continue;
          const k = jj * (gx - 1) + ii;
          if (pointInQuad(p, fields[k].pts)) {
            fieldOf[cy * w + cx] = k;
            break search;
          }
        }
    }

  // Wald
  const forestNoise = valueNoise(rng, w, h, 9);
  const forestBig = valueNoise(rng, w, h, 26);
  for (let i = 0; i < n; i++) {
    if (forestNoise[i] * 0.6 + forestBig[i] * 0.65 > 0.8) terrain[i] = T.FOREST;
    else if (fieldOf[i] >= 0 && fields[fieldOf[i]].kind === "scrub") terrain[i] = T.SCRUB;
  }

  // Ortschaften: Gärten
  for (const z of zones) {
    const rr = z.r * 0.95;
    for (let cy = 0; cy < h; cy++)
      for (let cx = 0; cx < w; cx++) {
        const px = (cx + 0.5) * cell, py = (cy + 0.5) * cell;
        if (Math.hypot(px - z.x, py - z.y) < rr * (0.85 + 0.3 * n2[cy * w + cx])) terrain[cy * w + cx] = T.TOWN;
      }
  }

  // Hecken auf Feldkanten (im Westen dichter), mit Lücken
  const hedges: Point[][] = [];
  const nearRoad = (p: Point, d: number) => roads.some((r) => distToPolyline(p, r) < d);
  const nearTown = (p: Point) => zones.some((z) => Math.hypot(p.x - z.x, p.y - z.y) < z.r * 0.9);
  const addEdge = (a: Point, b: Point) => {
    const mid = { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 };
    if (mid.x < 30 || mid.y < 30 || mid.x > width - 30 || mid.y > height - 30) return;
    if (distToPolyline(mid, river) < 60 || nearTown(mid)) return;
    const prob = mid.x < 700 ? 0.42 : 0.26;
    if (rng.next() > prob) return;
    // in Stücke teilen, an Strassen und zufällig Lücken lassen (Durchfahrten)
    const parts = 4;
    let cur: Point[] = [];
    for (let k = 0; k <= parts; k++) {
      const t = k / parts;
      const p = { x: a.x + (b.x - a.x) * t + (k > 0 && k < parts ? rng.range(-3, 3) : 0), y: a.y + (b.y - a.y) * t + (k > 0 && k < parts ? rng.range(-3, 3) : 0) };
      const gap = nearRoad(p, 16) || (k > 0 && rng.next() < 0.16);
      if (gap) {
        if (cur.length > 1) hedges.push(cur);
        cur = [];
      } else cur.push(p);
    }
    if (cur.length > 1) hedges.push(cur);
  };
  for (let j = 0; j < gy; j++)
    for (let i = 0; i < gx; i++) {
      if (i < gx - 1) addEdge(L(i, j), L(i + 1, j));
      if (j < gy - 1) addEdge(L(i, j), L(i, j + 1));
    }

  // Häuser entlang der Dorfstrassen, Giebel zur Strasse, dazu Scheunen und eine Kirche
  const houses: House[] = [];
  const mk = (x: number, y: number, hw: number, hh: number, a: number, kind: House["kind"]): House => {
    const maxHp = kind === "church" ? 160 : kind === "barn" ? 45 : 70;
    const r = rng.next();
    const roof: House["roof"] = kind === "church" ? "tin" : kind === "barn" ? (r < 0.6 ? "thatch" : "shingle") : r < 0.42 ? "thatch" : r < 0.68 ? "shingle" : "tile";
    return { x, y, w: hw, h: hh, a, kind, roof, burning: false, hp: maxHp, maxHp, ruined: false, cells: [] };
  };
  const fits = (hx: number, hy: number, rad: number) =>
    houses.every((o) => Math.hypot(o.x - hx, o.y - hy) > rad + Math.max(o.w, o.h) * 0.55) &&
    roads.every((r) => distToPolyline({ x: hx, y: hy }, r) > rad + 4);
  for (const z of zones) {
    const rr = z.r * 0.85;
    for (let t = 0; t < 40; t++) {
      const cx = z.x + rng.range(-35, 35), cy = z.y + rng.range(-35, 35);
      if (fits(cx, cy, 15)) {
        houses.push(mk(cx, cy, 26, 12, rng.range(-0.2, 0.2), "church"));
        break;
      }
    }
    for (const r of roads) {
      for (let i = 0; i < r.length - 1; i++) {
        const a = r[i], b = r[i + 1];
        const len = Math.hypot(b.x - a.x, b.y - a.y);
        const ang = Math.atan2(b.y - a.y, b.x - a.x);
        for (let d = 0; d < len; d += 22) {
          const px = a.x + Math.cos(ang) * d, py = a.y + Math.sin(ang) * d;
          if (Math.hypot(px - z.x, py - z.y) > rr) continue;
          for (const side of [-1, 1]) {
            if (rng.next() < 0.2) continue;
            const hw = rng.range(11, 15), hh = rng.range(7.5, 9.5);
            const off = hh / 2 + rng.range(6, 9);
            const hx = px + Math.cos(ang + side * Math.PI / 2) * off, hy = py + Math.sin(ang + side * Math.PI / 2) * off;
            if (fits(hx, hy, Math.max(hw, hh) * 0.55)) houses.push(mk(hx, hy, hw, hh, ang, "house"));
            if (rng.next() < 0.45) {
              const off2 = off + hh / 2 + rng.range(10, 14);
              const bx = px + Math.cos(ang + side * Math.PI / 2) * off2, by = py + Math.sin(ang + side * Math.PI / 2) * off2;
              const bw = rng.range(16, 22), bh = rng.range(8, 10);
              if (Math.hypot(bx - z.x, by - z.y) < rr && fits(bx, by, Math.max(bw, bh) * 0.55)) houses.push(mk(bx, by, bw, bh, ang + rng.range(-0.1, 0.1), "barn"));
            }
          }
        }
      }
    }
    for (let k = 0; k < 6; k++) {
      const a = rng.range(0, Math.PI * 2), d = rng.range(0.4, 0.9) * rr;
      const hx = z.x + Math.cos(a) * d, hy = z.y + Math.sin(a) * d;
      const hw = rng.range(11, 15), hh = rng.range(7.5, 9.5);
      if (fits(hx, hy, Math.max(hw, hh) * 0.55)) houses.push(mk(hx, hy, hw, hh, rng.range(0, Math.PI), "house"));
    }
  }
  // Einzelhöfe im Westen
  for (let k = 0; k < 14; k++) {
    const hx = rng.range(120, 680), hy = rng.range(80, height - 80);
    if (distToPolyline({ x: hx, y: hy }, river) < 80) continue;
    if (fits(hx, hy, 22)) {
      const a = rng.range(0, Math.PI);
      houses.push(mk(hx, hy, rng.range(11, 14), rng.range(7.5, 9), a, "house"));
      const bx = hx + Math.cos(a + Math.PI / 2) * 16, by = hy + Math.sin(a + Math.PI / 2) * 16;
      if (fits(bx, by, 10)) houses.push(mk(bx, by, rng.range(16, 20), 9, a, "barn"));
    }
  }

  // Strassen: Wald und Gestrüpp entlang der Strasse roden. dRoad merkt sich die Distanz zur Strasse.
  const dRoad = new Float32Array(n);
  for (let cy = 0; cy < h; cy++)
    for (let cx = 0; cx < w; cx++) {
      const i = cy * w + cx;
      const p = { x: (cx + 0.5) * cell, y: (cy + 0.5) * cell };
      let d = Infinity;
      for (const r of roads) d = Math.min(d, distToPolyline(p, r));
      dRoad[i] = d;
      if (d < cell * 0.6) terrain[i] = T.ROAD;
      else if (d < cell * 1.3 && (terrain[i] === T.FOREST || terrain[i] === T.SCRUB)) terrain[i] = T.OPEN;
    }

  // Hecken ins Raster
  for (const hd of hedges) {
    for (let k = 0; k < hd.length - 1; k++) {
      const a = hd[k], b = hd[k + 1];
      const x0 = Math.floor((Math.min(a.x, b.x) - 10) / cell), x1 = Math.ceil((Math.max(a.x, b.x) + 10) / cell);
      const y0 = Math.floor((Math.min(a.y, b.y) - 10) / cell), y1 = Math.ceil((Math.max(a.y, b.y) + 10) / cell);
      for (let cy = Math.max(0, y0); cy < Math.min(h, y1); cy++)
        for (let cx = Math.max(0, x0); cx < Math.min(w, x1); cx++) {
          const i = cy * w + cx;
          if (terrain[i] !== T.OPEN && terrain[i] !== T.SCRUB) continue;
          if (distToSegment({ x: (cx + 0.5) * cell, y: (cy + 0.5) * cell }, a, b) < 6.2) terrain[i] = T.HEDGE;
        }
    }
  }

  // Fluss: Brücken (im Süden eine Furt), Uferwiesen, Sumpf in der Flussaue im Süden
  const swampNoise = valueNoise(rng, w, h, 6);
  for (let cy = 0; cy < h; cy++)
    for (let cx = 0; cx < w; cx++) {
      const i = cy * w + cx;
      const p = { x: (cx + 0.5) * cell, y: (cy + 0.5) * cell };
      const d = distToPolyline(p, river);
      if (d < 22) {
        if (dRoad[i] < 16) terrain[i] = p.y > 850 ? T.FORD : T.BRIDGE;
        else terrain[i] = T.RIVER;
      } else if (d < 120 && p.y > 680 && dRoad[i] > 25 && swampNoise[i] > 0.52 && terrain[i] !== T.TOWN) {
        terrain[i] = T.SWAMP;
      } else if (d < 45 && (terrain[i] === T.FOREST || terrain[i] === T.HEDGE)) {
        terrain[i] = T.OPEN;
      }
    }

  // Gebäude ins Raster
  houses.forEach((hs, hi) => {
    const r = Math.ceil(Math.max(hs.w, hs.h) / cell) + 1;
    const [ccx, ccy] = [Math.floor(hs.x / cell), Math.floor(hs.y / cell)];
    for (let cy = ccy - r; cy <= ccy + r; cy++)
      for (let cx = ccx - r; cx <= ccx + r; cx++) {
        if (cx < 0 || cy < 0 || cx >= w || cy >= h) continue;
        const i = cy * w + cx;
        if (terrain[i] === T.ROAD || terrain[i] === T.RIVER || terrain[i] === T.BRIDGE) continue;
        if (insideRotRect((cx + 0.5) * cell, (cy + 0.5) * cell, hs, 1)) {
          terrain[i] = T.BUILDING;
          bldg[i] = hi;
          hs.cells.push(i);
        }
      }
    if (!hs.cells.length && ccx >= 0 && ccy >= 0 && ccx < w && ccy < h) {
      const i = ccy * w + ccx;
      if (terrain[i] !== T.ROAD && terrain[i] !== T.RIVER) {
        terrain[i] = T.BUILDING;
        bldg[i] = hi;
        hs.cells.push(i);
      }
    }
  });

  return {
    name: "An der Warthe, September 1939",
    w, h, cell, width, height, terrain, elev, bldg, roads, river, houses, hedges, fields, zones,
    entries: {
      DE: [{ x: 20, y: 240 }, { x: 20, y: 600 }, { x: 20, y: 1000 }],
      PL: [{ x: width - 20, y: 360 }, { x: width - 20, y: 610 }, { x: width - 20, y: 980 }],
    },
    deploy: { DE: { x0: 0, x1: 330 }, PL: { x0: 1450, x1: width } },
  };
}
