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
  track:  [0.6,  0.25,  0.7,  1.0,  0,    1.0,   0.35],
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

/** Stützpunkt in einem Ort (Defilade: forward base) */
export interface Base {
  side: Nation;
  /** Baufortschritt 0..1, erst bei 1 gehört der Ort der Seite */
  built: number;
  /** Fortschritt der feindlichen Einnahme in Sekunden */
  capture: number;
  capBy: Nation | null;
  /** Zeitpunkt der letzten Einnahme: Wer einen frisch eroberten Stützpunkt gleich wieder verliert, verliert keine Moral */
  takenAt?: number;
}

/** Ort mit Bauplatz für einen Stützpunkt */
export interface Zone {
  id: string;
  name: string;
  x: number;
  y: number;
  r: number;
  /** Besitzer = Seite mit fertigem Stützpunkt */
  owner: Nation | null;
  /** Bauplatz des Stützpunkts */
  site: Point;
  base: Base | null;
  /** Weg der Nachschublastwagen vom eigenen HQ */
  supply: Point[];
}

export interface House {
  x: number;
  y: number;
  /** Länge entlang des Firsts */
  w: number;
  h: number;
  a: number;
  kind: "house" | "barn" | "church";
  /** Bauweise: gekalktes Haus mit Ziegeldach, Holzhaus, Strohdach */
  style?: "brick" | "wood" | "thatch";
  /** Haltbarkeit gegen Sprenggranaten; bei 0 Ruine */
  hp?: number;
  /** Anfangswert von hp, für die Schadensstufen */
  maxHp?: number;
  ruin?: boolean;
  /** Einschläge in Hauskoordinaten (lx entlang w, ly entlang h), für Löcher in Wand und Dach */
  hits?: { lx: number; ly: number; r: number; roof: boolean }[];
  /** Brand 0..1; brennt weiter, bis das Haus fällt, dann glimmt es aus */
  fire?: number;
  /** ausgebrannt (geschwärzte Ruine) */
  burnt?: boolean;
  /** nur beim Erzeugen: auf welcher Strassenseite (Garten dahinter) */
  side?: number;
}

/** Hof oder Garten hinter einem Haus (nur Darstellung, Zaun ist eine Barriere) */
export interface Yard {
  x: number;
  y: number;
  a: number;
  w: number;
  h: number;
  /** Gemüsebeete oder Obstwiese */
  kind: "garden" | "orchard";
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
  yards: Yard[];
  /** niedergewalzte Zaunstücke (nur Darstellung) */
  flattened?: { x0: number; y0: number; x1: number; y1: number; a: number }[];
  elev: Float32Array;
  roads: Point[][];
  river: Point[];
  houses: House[];
  trees: Tree[];
  barriers: Barrier[];
  zones: Zone[];
  /** Hauptquartier je Seite */
  hq: Record<Nation, Point>;
  entries: Record<Nation, Point[]>;
  deploy: Record<Nation, { x0: number; x1: number }>;
  /** Kartencode zum Teilen */
  code: string;
}

export interface MapOptions {
  /** Kantenlänge in m: 900, 1200 oder 1500 (wie Defilade: klein und dicht) */
  size: number;
  river: boolean;
  /** 3 oder 5 Orte */
  towns: number;
}

export const DEFAULT_MAP: MapOptions = { size: 1200, river: true, towns: 3 };

const TOWN_NAMES = ["Dąbrowa", "Wola", "Kłodawa", "Zelów", "Brzeziny", "Łęki", "Strzelce", "Bielawy", "Rogów", "Chełmno", "Sobota", "Mokra", "Wizna", "Lipniki", "Borowo"];

/** Kartencode: Seed, Grösse, Fluss, Orte, z. B. "1939-15-F-3" */
export const mapCode = (seed: number, o: MapOptions) => `${seed}-${Math.round(o.size / 100)}-${o.river ? "F" : "O"}-${o.towns}`;
export function parseMapCode(code: string): { seed: number; opts: MapOptions } | null {
  const m = /^(\d+)-(\d+)-([FO])-(\d)$/.exec(code.trim());
  if (!m) return null;
  const size = Number(m[2]) * 100;
  if (![900, 1100, 1200, 1500, 2200].includes(size)) return null;
  return { seed: Number(m[1]), opts: { size, river: m[3] === "F", towns: Number(m[4]) === 5 ? 5 : 3 } };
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

export function distToPolyline(p: Point, line: Point[]): number {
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
 * Kartengenerator nach dem Vorbild von Defilade (Modus Front):
 * quadratische Karte von 1,1 bis 2,2 km, Hauptquartiere am West- und Ostrand,
 * Orte A (deutsche Seite), B (umkämpfte Mitte) und C (polnische Seite), bei fünf Orten zwei weitere
 * im Norden und Süden. Optional ein Fluss zwischen A und B mit Brücken und einer Furt.
 */
export function generateMap(seed = 1939, opts: MapOptions = DEFAULT_MAP): GameMap {
  const rng = new Rng(seed);
  const cell = 25;
  const S = opts.size;
  const w = Math.round(S / cell), h = w;
  const width = w * cell, height = h * cell;
  const n = w * h;
  const terrain = new Uint8Array(n);
  const elev = new Float32Array(n);
  const k = w / 60; // Massstab der Rauschebenen relativ zur 1,5-km-Karte

  const n1 = valueNoise(rng, w, h, Math.max(6, 12 * k));
  const n2 = valueNoise(rng, w, h, Math.max(3, 5 * k));

  // Hauptquartiere und Orte
  const hq: Record<Nation, Point> = {
    DE: { x: 70, y: height * rng.range(0.35, 0.65) },
    PL: { x: width - 70, y: height * rng.range(0.35, 0.65) },
  };
  const names = [...TOWN_NAMES].sort(() => rng.next() - 0.5);
  const r = Math.max(100, S * 0.085);
  const zone = (id: string, x: number, y: number): Zone => ({ id, name: names.pop()!, x, y, r, owner: null, site: { x, y }, base: null, supply: [] });
  const zones: Zone[] = [
    zone("A", width * rng.range(0.25, 0.3), height * rng.range(0.3, 0.7)),
    zone("B", width * rng.range(0.47, 0.53), height * rng.range(0.3, 0.7)),
    zone("C", width * rng.range(0.7, 0.75), height * rng.range(0.3, 0.7)),
  ];
  if (opts.towns === 5) {
    zones.push(zone("D", width * rng.range(0.4, 0.6), height * rng.range(0.1, 0.18)));
    zones.push(zone("E", width * rng.range(0.4, 0.6), height * rng.range(0.82, 0.9)));
  }
  const [A, B, C] = zones;

  // Fluss zwischen A und B, von Nord nach Süd
  const river: Point[] = [];
  if (opts.river) {
    const rx = (A.x + B.x) / 2, amp = S * 0.04;
    const ph = rng.range(0, 6);
    for (let y = -50; y <= height + 50; y += 40) river.push({ x: rx + amp * Math.sin(y / (S * 0.18) + ph) + amp * 0.4 * Math.sin(y / (S * 0.07)), y });
  }

  // Strassen: HQ – A – B – C – HQ als Hauptachse, dazu Querverbindungen und Feldwege
  const roads: Point[][] = [
    wiggle(rng, [hq.DE, { x: hq.DE.x + 60, y: hq.DE.y }, A, B, C, { x: hq.PL.x - 60, y: hq.PL.y }, hq.PL], S * 0.02),
    wiggle(rng, [{ x: A.x, y: 0 }, A, { x: A.x + rng.range(-80, 80), y: height }], S * 0.025),
    wiggle(rng, [{ x: C.x, y: 0 }, C, { x: C.x + rng.range(-80, 80), y: height }], S * 0.025),
  ];
  if (opts.towns === 5) {
    const [, , , D, E] = zones;
    roads.push(wiggle(rng, [A, D, C], S * 0.02), wiggle(rng, [A, E, C], S * 0.02), wiggle(rng, [D, B, E], S * 0.015));
  } else {
    roads.push(wiggle(rng, [B, { x: B.x + rng.range(-100, 100), y: rng.next() < 0.5 ? 0 : height }], S * 0.02));
  }
  // Bauplatz: am Strassenrand nahe der Ortsmitte
  for (const z of zones) z.site = { x: z.x + rng.range(-20, 20), y: z.y + 28 };

  for (let cy = 0; cy < h; cy++)
    for (let cx = 0; cx < w; cx++) {
      const i = cy * w + cx;
      const p = { x: (cx + 0.5) * cell, y: (cy + 0.5) * cell };
      let e = n1[i] * 32 + n2[i] * 9;
      const dr = river.length ? distToPolyline(p, river) : Infinity;
      // Flusstal absenken
      e -= Math.max(0, 1 - dr / (S * 0.2)) * 14;
      // Dörfer leicht einebnen
      for (const z of zones) {
        const dz = Math.hypot(p.x - z.x, p.y - z.y), R = z.r * 1.6;
        if (dz < R) e = e * (0.6 + 0.4 * (dz / R)) + 4 * (1 - dz / R);
      }
      elev[i] = Math.max(0, e);
    }

  // Wald
  const forestNoise = valueNoise(rng, w, h, Math.max(4, 6 * k));
  const forestBig = valueNoise(rng, w, h, Math.max(8, 15 * k));
  for (let i = 0; i < n; i++) {
    if (forestNoise[i] * 0.6 + forestBig[i] * 0.6 > 0.8) terrain[i] = T.FOREST;
  }
  // um die Hauptquartiere frei
  for (let cy = 0; cy < h; cy++)
    for (let cx = 0; cx < w; cx++) {
      const px = (cx + 0.5) * cell, py = (cy + 0.5) * cell;
      if (Math.hypot(px - hq.DE.x, py - hq.DE.y) < 140 || Math.hypot(px - hq.PL.x, py - hq.PL.y) < 140) terrain[cy * w + cx] = T.OPEN;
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
    zones.every((z) => Math.hypot(z.site.x - hx, z.site.y - hy) > rad + 22) &&
    roads.every((r) => distToPolyline({ x: hx, y: hy }, r) > rad + 5);
  for (const z of zones) {
    const rr = z.r * 0.8;
    // Kirche nahe der Dorfmitte
    for (let t = 0; t < 40; t++) {
      const cx = z.x + rng.range(-50, 50), cy = z.y + rng.range(-50, 50);
      if (fits(cx, cy, 20)) {
        houses.push({ x: cx, y: cy, w: 26, h: 13, a: rng.range(-0.2, 0.2), kind: "church" });
        break;
      }
    }
    for (const r of roads) {
      for (let i = 0; i < r.length - 1; i++) {
        const a = r[i], b = r[i + 1];
        const len = Math.hypot(b.x - a.x, b.y - a.y);
        const ang = Math.atan2(b.y - a.y, b.x - a.x);
        for (let d = 0; d < len; d += 21) {
          const px = a.x + Math.cos(ang) * d, py = a.y + Math.sin(ang) * d;
          if (Math.hypot(px - z.x, py - z.y) > rr) continue;
          for (const side of [-1, 1]) {
            if (rng.next() < 0.12) continue;
            // Polnische Dorfhäuser: klein, Giebel oder Traufe zur Strasse
            const hw = rng.range(11, 16), hh = rng.range(7, 9.5);
            const off = hh / 2 + rng.range(7, 11);
            const hx = px + Math.cos(ang + side * Math.PI / 2) * off, hy = py + Math.sin(ang + side * Math.PI / 2) * off;
            if (fits(hx, hy, Math.max(hw, hh) * 0.55)) {
              const st = rng.next();
              houses.push({ x: hx, y: hy, w: hw, h: hh, a: ang, kind: "house", style: st < 0.35 ? "thatch" : st < 0.65 ? "wood" : "brick", side });
            }
            // Scheune dahinter
            if (rng.next() < 0.45) {
              const off2 = off + hh / 2 + rng.range(16, 24);
              const bx = px + Math.cos(ang + side * Math.PI / 2) * off2, by = py + Math.sin(ang + side * Math.PI / 2) * off2;
              const bw = rng.range(14, 20), bh = rng.range(8, 11);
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
      const hw = rng.range(11, 15), hh = rng.range(7, 9);
      if (fits(hx, hy, Math.max(hw, hh) * 0.55)) houses.push({ x: hx, y: hy, w: hw, h: hh, a: rng.range(0, Math.PI), kind: "house", style: rng.next() < 0.5 ? "thatch" : "wood" });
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
      const d = river.length ? distToPolyline(p, river) : Infinity;
      if (d < 30) {
        // Querstrassen im Süden: Furt, sonst Brücke
        if (dRoad[i] < 40) terrain[i] = p.y > height * 0.75 ? T.FORD : T.BRIDGE;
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
  const hedgeCount = Math.round(110 * (S / 1500) ** 2);
  for (let q = 0; q < hedgeCount; q++) {
    let x = rng.range(100, width - 100), y = rng.range(60, height - 60);
    if (!openAt(x, y)) continue;
    const ang = rng.pick([0, Math.PI / 2]) + rng.range(-0.12, 0.12);
    const len = rng.range(50, 180);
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
  const yards: Yard[] = [];
  // Zaun nicht über Strassen oder durch andere Häuser
  const yardFree = (a: Point, b: Point) => {
    for (let t = 0; t <= 1; t += 0.25) {
      const q = { x: a.x + (b.x - a.x) * t, y: a.y + (b.y - a.y) * t };
      if (roads.some((r) => distToPolyline(q, r) < 6)) return false;
      if (houses.some((o) => Math.abs((q.x - o.x) * Math.cos(o.a) + (q.y - o.y) * Math.sin(o.a)) < o.w / 2 + 0.5 && Math.abs(-(q.x - o.x) * Math.sin(o.a) + (q.y - o.y) * Math.cos(o.a)) < o.h / 2 + 0.5)) return false;
    }
    return true;
  };
  for (const hs of houses) {
    hs.hp = hs.maxHp = hs.kind === "church" ? 260 : hs.kind === "barn" ? 80 : hs.style === "brick" ? 140 : 100;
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
    } else if (hs.kind === "house") {
      // Hof mit Lattenzaun ums Haus und Garten dahinter, zur Strasse ein Tor (wie in Defilades Ostfront-Dorf)
      const sd = hs.side ?? 1;
      const front = hs.h / 2 + 3, back = hs.h / 2 + rng.range(14, 22), half = hs.w / 2 + rng.range(3, 6);
      const L = (lx: number, ly: number) => ({ x: hs.x + lx * ca - ly * sd * sa, y: hs.y + lx * sa + ly * sd * ca });
      const c = [L(-half, -front), L(half, -front), L(half, back), L(-half, back)];
      const segs: [Point, Point][] = [[c[1], c[2]], [c[2], c[3]], [c[3], c[0]]];
      // Strassenseite mit Tor
      const g0 = { x: c[0].x + (c[1].x - c[0].x) * 0.55, y: c[0].y + (c[1].y - c[0].y) * 0.55 };
      const g1 = { x: c[0].x + (c[1].x - c[0].x) * 0.75, y: c[0].y + (c[1].y - c[0].y) * 0.75 };
      segs.push([c[0], g0], [g1, c[1]]);
      for (const [a, b] of segs) if (yardFree(a, b)) barriers.push({ x0: a.x, y0: a.y, x1: b.x, y1: b.y, kind: rng.next() < 0.85 ? "fence" : "hedge" });
      const gy = (hs.h / 2 + back) / 2;
      const gc = L(0, gy);
      yards.push({ x: gc.x, y: gc.y, a: hs.a, w: half * 2 - 2, h: back - hs.h / 2 - 2, kind: rng.next() < 0.6 ? "garden" : "orchard" });
      delete hs.side;
    }
  }

  // Obstbäume in den Obstgärten (geben auch Deckung)
  for (const y of yards) if (y.kind === "orchard") {
    const ca = Math.cos(y.a), sa = Math.sin(y.a);
    for (let lx = -y.w / 2 + 3; lx < y.w / 2 - 1; lx += 6) for (let ly = -y.h / 2 + 3; ly < y.h / 2 - 1; ly += 6)
      if (rng.next() < 0.8) trees.push({ x: y.x + lx * ca - ly * sa, y: y.y + lx * sa + ly * ca, r: 2 + rng.next() * 1.2, conifer: false });
  }
  return {
    name: `Polen, September 1939 · ${(S / 1000).toFixed(1).replace(".", ",")} km`,
    w, h, cell, width, height, terrain, elev, roads, river, houses, trees, barriers, zones, hq, yards,
    entries: { DE: [hq.DE], PL: [hq.PL] },
    deploy: { DE: { x0: 0, x1: 200 }, PL: { x0: width - 200, x1: width } },
    code: mapCode(seed, opts),
  };
}
