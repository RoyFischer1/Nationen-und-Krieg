// Gelände im Stil vorgerenderter Isometrie-Spiele (Sudden Strike 2, Defilade): körnige, natürliche
// Böden statt flacher Farbflächen. Zwei Pixel je Meter, einmal beim Start erzeugt.
//
//  - Felder September 1939: Stoppelfelder (ocker, mit Stoppelreihen), frisch gepflügt (braun, Furchen),
//    Kartoffeln und Rüben (grüne Reihen), Wiesen und Weiden (fleckiges Grün)
//  - Wald: dunkler Boden mit Nadeln und Moos; Ortschaft: zertretenes Gras, Lehmflecken
//  - Feldwege: weiche Ränder, ausgefahrene Spurrillen, Grasstreifen in der Mitte, Pfützen
//  - Höhenschattierung von Nordwesten, dazu feines Korn über alles

import { T, distToPolyline, elevAt, terrainAt, type GameMap, type Point } from "../sim/map";
import { drawRiver } from "./renderer";

export const TERRAIN_PX = 2;

function hash(a: number, b: number) {
  let h = (a * 374761393 + b * 668265263) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}

/** Wertrauschen auf einem 256er-Gitter, glatt interpoliert */
function makeNoise(seed: number) {
  const N = 256;
  const v = new Float32Array(N * N);
  for (let i = 0; i < N * N; i++) v[i] = hash(i, seed);
  return (x: number, y: number) => {
    const xi = Math.floor(x), yi = Math.floor(y);
    const fx = x - xi, fy = y - yi;
    const sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
    const x0 = xi & 255, y0 = yi & 255, x1 = (x0 + 1) & 255, y1 = (y0 + 1) & 255;
    const a = v[y0 * N + x0], b = v[y0 * N + x1], c = v[y1 * N + x0], d = v[y1 * N + x1];
    return a + (b - a) * sx + (c - a) * sy + (a - b - c + d) * sx * sy;
  };
}

type RGB = [number, number, number];

const FIELD: { base: RGB; alt: RGB; rows: number; kind: "stubble" | "plough" | "crop" | "meadow" }[] = [
  { base: [178, 160, 98], alt: [150, 134, 80], rows: 1.2, kind: "stubble" }, // Stoppelfeld
  { base: [124, 98, 66], alt: [98, 76, 52], rows: 1.0, kind: "plough" }, // gepflügt
  { base: [104, 120, 62], alt: [128, 106, 70], rows: 1.4, kind: "crop" }, // Kartoffeln, Rüben
  { base: [112, 132, 70], alt: [92, 112, 58], rows: 0, kind: "meadow" }, // Wiese
  { base: [126, 140, 74], alt: [104, 120, 62], rows: 0, kind: "meadow" }, // Weide
  { base: [186, 168, 106], alt: [160, 142, 88], rows: 1.1, kind: "stubble" },
];

const n1 = makeNoise(11), n2 = makeNoise(23), n3 = makeNoise(37);
/** Felder: unregelmässige Streifen (Streifenflur) */
function fieldAt(x: number, y: number) {
  const wx = x + Math.sin(y / 90) * 20 + (n1(x / 60, y / 60) - 0.5) * 18;
  const fx = Math.floor(wx / 170), fy = Math.floor((y + (n2(x / 70, y / 70) - 0.5) * 16) / 120);
  return { id: fx * 1000 + fy, fx, fy };
}
/** Art des Feldes und Richtung der Reihen an einem Punkt (für Bewuchs wie Garbenhocken) */
export function fieldInfo(x: number, y: number) {
  const f = fieldAt(x, y);
  const k = FIELD[Math.floor(hash(f.fx, f.fy) * FIELD.length)];
  const ang = hash(f.fy, f.fx) > 0.5 ? 0.15 : Math.PI / 2 + 0.1;
  return { kind: k.kind, ang, id: f.id };
}
/** Geländeart wie in der Bodenfarbe (mit ausgefransten Rändern) */
export function groundKind(m: GameMap, x: number, y: number) {
  const jx = (n2(x / 11 + 50, y / 11) - 0.5) * 16, jy = (n1(x / 11, y / 11 + 50) - 0.5) * 16;
  const cx = Math.max(0, Math.min(m.w - 1, Math.floor((x + jx) / m.cell))), cy = Math.max(0, Math.min(m.h - 1, Math.floor((y + jy) / m.cell)));
  return m.terrain[cy * m.w + cx];
}

/** Farbe des Bodens an (x, y) in Metern; px/py nur für das Pixelkorn */
function makeSampler(m: GameMap) {
  return (x: number, y: number, px: number, py: number, out: Uint8ClampedArray, i: number, fineScale: number) => {
    // Ränder von Wald und Dorf ausfransen statt 25-m-Kästchen
    const jx = (n2(x / 11 + 50, y / 11) - 0.5) * 16, jy = (n1(x / 11, y / 11 + 50) - 0.5) * 16;
    const cx = Math.max(0, Math.min(m.w - 1, Math.floor((x + jx) / m.cell))), cy = Math.max(0, Math.min(m.h - 1, Math.floor((y + jy) / m.cell)));
    let t = m.terrain[cy * m.w + cx];
    if (t === T.ROAD || t === T.BRIDGE || t === T.RIVER || t === T.FORD) t = T.OPEN;
    const big = n1(x / 40, y / 40), mid = n2(x / 9, y / 9), fine = n3(x * fineScale, y * fineScale);
    let r: number, g: number, b: number;
    if (t === T.FOREST) {
      const moss = n2(x / 6, y / 6);
      r = 58 + big * 16 + moss * 10;
      g = 70 + big * 18 + moss * 16;
      b = 42 + big * 8;
      if (fine > 0.72) [r, g, b] = [r + 22, g + 14, b + 4]; // Nadeln, Laub
    } else if (t === T.TOWN) {
      const worn = n2(x / 7, y / 7);
      r = 112 + big * 22 + worn * 26;
      g = 122 + big * 18 + worn * 10;
      b = 70 + big * 8 + worn * 10;
      if (worn > 0.68) [r, g, b] = [146 + fine * 14, 126 + fine * 10, 88]; // Lehm, zertreten
    } else {
      const f = fieldAt(x, y);
      const k = FIELD[Math.floor(hash(f.fx, f.fy) * FIELD.length)];
      const ang = hash(f.fy, f.fx) > 0.5 ? 0.15 : Math.PI / 2 + 0.1;
      const u = x * Math.cos(ang) + y * Math.sin(ang);
      let row = 0;
      if (k.rows) row = Math.sin((u / k.rows) * Math.PI * 2) * 0.5 + 0.5;
      const mix = k.kind === "meadow" ? mid * 0.8 + big * 0.2 : row * 0.6 + mid * 0.4;
      r = k.base[0] + (k.alt[0] - k.base[0]) * mix;
      g = k.base[1] + (k.alt[1] - k.base[1]) * mix;
      b = k.base[2] + (k.alt[2] - k.base[2]) * mix;
      if (k.kind === "crop" && row > 0.55) [r, g, b] = [96 + fine * 20, 124 + fine * 18, 58];
      if (k.kind === "stubble" && row > 0.8 && fine > 0.4) [r, g, b] = [r + 24, g + 20, b + 10]; // Stoppeln
      if (k.kind === "plough" && row < 0.2) [r, g, b] = [r - 18, g - 16, b - 12]; // Furchenschatten
      if (k.kind === "meadow" && fine > 0.8) [r, g, b] = [r + 26, g + 22, b + 6];
      // Feldrain: schmaler Grasstreifen an der Feldgrenze
      const e1 = fieldAt(x + 1.2, y).id !== f.id || fieldAt(x, y + 1.2).id !== f.id;
      if (e1) [r, g, b] = [96 + mid * 20, 112 + mid * 18, 60];
      r += (big - 0.5) * 16;
      g += (big - 0.5) * 14;
      b += (big - 0.5) * 8;
    }
    // Höhenschattierung, Licht aus Nordwesten
    const e = elevAt(m, x, y), ex = elevAt(m, x + 2, y), ey = elevAt(m, x, y + 2);
    const sh = 1 + Math.max(-0.22, Math.min(0.22, (e - ex + (e - ey)) * 0.16));
    const grain = 1 + (fine - 0.5) * 0.1 + (hash(px, py) - 0.5) * 0.08;
    out[i] = r * sh * grain;
    out[i + 1] = g * sh * grain;
    out[i + 2] = b * sh * grain;
    out[i + 3] = 255;
  };
}

/** Wege, Wasser, Furten und Brücken auf eine Fläche zeichnen, dazu Korn darüber */
function overlays(ctx: CanvasRenderingContext2D, m: GameMap, W: number, H: number, scale: number, ox: number, oy: number) {
  ctx.save();
  ctx.scale(scale, scale);
  ctx.translate(-ox, -oy);
  drawRiver(ctx, m);
  drawDirtRoads(ctx, m);
  drawCrossingGround(ctx, m);
  ctx.restore();
  const img2 = ctx.getImageData(0, 0, W, H);
  const d2 = img2.data;
  for (let i = 0, p = 0; i < d2.length; i += 4, p++) {
    const k = 1 + (hash(p, 7) - 0.5) * 0.07;
    d2[i] *= k;
    d2[i + 1] *= k;
    d2[i + 2] *= k;
  }
  ctx.putImageData(img2, 0, 0);
}

export function renderTerrainTextured(m: GameMap): { base: HTMLCanvasElement; contours: HTMLCanvasElement } {
  const S = TERRAIN_PX;
  const W = m.width * S, H = m.height * S;
  const c = document.createElement("canvas");
  c.width = W;
  c.height = H;
  const ctx = c.getContext("2d")!;
  const img = ctx.createImageData(W, H);
  const sample = makeSampler(m);
  for (let py = 0; py < H; py++) for (let px = 0; px < W; px++) sample(px / S, py / S, px, py, img.data, (py * W + px) * 4, 0.9);
  ctx.putImageData(img, 0, 0);
  overlays(ctx, m, W, H, S, 0, 0);
  const cc = document.createElement("canvas");
  cc.width = m.width;
  cc.height = m.height;
  return { base: c, contours: cc };
}

/**
 * Scharfe Kacheln für die Nahansicht: 96 × 96 m mit 6 px je m, nach Bedarf erzeugt (höchstens eine
 * je Bild, damit nichts ruckelt) und im Speicher gehalten; bis sie fertig sind, gilt die Grundkarte.
 */
export class TerrainTiles {
  static readonly TILE = 96;
  static readonly PX = 6;
  private cache = new Map<string, HTMLCanvasElement>();
  private order: string[] = [];
  private sample: ReturnType<typeof makeSampler>;
  constructor(private m: GameMap) {
    this.sample = makeSampler(m);
  }

  /** Kachel holen; wenn nötig und erlaubt erzeugen */
  get(tx: number, ty: number, mayBuild: boolean): HTMLCanvasElement | null {
    const key = tx + "," + ty;
    const hit = this.cache.get(key);
    if (hit) return hit;
    if (!mayBuild) return null;
    const T0 = TerrainTiles.TILE, P = TerrainTiles.PX, N = T0 * P;
    const c = document.createElement("canvas");
    c.width = c.height = N;
    const ctx = c.getContext("2d")!;
    const img = ctx.createImageData(N, N);
    const x0 = tx * T0, y0 = ty * T0;
    for (let py = 0; py < N; py++) for (let px = 0; px < N; px++) this.sample(x0 + px / P, y0 + py / P, px + tx * N, py + ty * N, img.data, (py * N + px) * 4, 2.2);
    ctx.putImageData(img, 0, 0);
    overlays(ctx, this.m, N, N, P, x0, y0);
    this.cache.set(key, c);
    this.order.push(key);
    if (this.order.length > 50) this.cache.delete(this.order.shift()!);
    return c;
  }
}

function offset(r: Point[], o: number): Point[] {
  return r.map((p, i) => {
    const a = r[Math.max(0, i - 1)], b = r[Math.min(r.length - 1, i + 1)];
    const dx = b.x - a.x, dy = b.y - a.y, l = Math.hypot(dx, dy) || 1;
    return { x: p.x - (dy / l) * o, y: p.y + (dx / l) * o };
  });
}

function stroke(ctx: CanvasRenderingContext2D, r: Point[], color: string, width: number) {
  ctx.strokeStyle = color;
  ctx.lineWidth = width;
  ctx.beginPath();
  r.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
  ctx.stroke();
}

/** Ungepflasterte Feldwege, wie im Polen von 1939 üblich */
export function drawDirtRoads(ctx: CanvasRenderingContext2D, m: GameMap) {
  ctx.lineCap = "round";
  ctx.lineJoin = "round";
  for (const r of m.roads) stroke(ctx, r, "rgba(120,104,70,0.35)", 13.5); // abgefahrene Ränder
  for (const r of m.roads) stroke(ctx, r, "rgba(140,120,84,0.7)", 10);
  for (const r of m.roads) stroke(ctx, r, "#a48d66", 8);
  for (const r of m.roads) {
    stroke(ctx, offset(r, 1.7), "rgba(96,78,52,0.55)", 1.1); // Spurrillen
    stroke(ctx, offset(r, -1.7), "rgba(96,78,52,0.55)", 1.1);
    stroke(ctx, offset(r, 1.9), "rgba(190,172,130,0.35)", 0.5);
    stroke(ctx, offset(r, -1.5), "rgba(190,172,130,0.35)", 0.5);
    stroke(ctx, r, "rgba(110,122,66,0.45)", 0.9); // Grasstreifen in der Mitte
  }
  // Pfützen und Schlaglöcher
  for (const r of m.roads) {
    for (let i = 1; i < r.length; i++) {
      const a = r[i - 1], b = r[i];
      const len = Math.hypot(b.x - a.x, b.y - a.y);
      for (let s = 0; s < len; s += 9) {
        if (hash(Math.round(a.x + s), Math.round(a.y)) > 0.18) continue;
        const t = s / len, side = hash(Math.round(a.y), Math.round(s)) > 0.5 ? 1.7 : -1.7;
        const dx = (b.x - a.x) / len, dy = (b.y - a.y) / len;
        const x = a.x + (b.x - a.x) * t - dy * side, y = a.y + (b.y - a.y) * t + dx * side;
        ctx.fillStyle = "rgba(80,70,55,0.6)";
        ctx.beginPath();
        ctx.ellipse(x, y, 1.6, 0.9, Math.atan2(dy, dx), 0, Math.PI * 2);
        ctx.fill();
        ctx.fillStyle = "rgba(120,140,150,0.45)";
        ctx.beginPath();
        ctx.ellipse(x, y, 1.1, 0.55, Math.atan2(dy, dx), 0, Math.PI * 2);
        ctx.fill();
      }
    }
  }
}

/** feines Korn für die Nahansicht: 32 × 32 m, 8 px je m; Grashalme, Erdkrümel, Steinchen */
export function grainTexture(): HTMLCanvasElement {
  const c = document.createElement("canvas");
  c.width = c.height = 256;
  const g = c.getContext("2d")!;
  const img = g.createImageData(256, 256);
  const d = img.data;
  for (let i = 0; i < 256 * 256; i++) {
    const v = hash(i, 99);
    const light = v > 0.5;
    d[i * 4] = light ? 230 : 30;
    d[i * 4 + 1] = light ? 225 : 40;
    d[i * 4 + 2] = light ? 190 : 20;
    d[i * 4 + 3] = Math.abs(v - 0.5) * 46;
  }
  g.putImageData(img, 0, 0);
  g.lineCap = "round";
  for (let k = 0; k < 1400; k++) {
    const x = hash(k, 1) * 256, y = hash(k, 2) * 256;
    g.strokeStyle = hash(k, 3) < 0.6 ? "rgba(40,55,25,0.28)" : "rgba(200,205,140,0.22)";
    g.lineWidth = 0.8;
    g.beginPath();
    g.moveTo(x, y);
    g.lineTo(x + (hash(k, 5) - 0.5) * 2.5, y - 2 - hash(k, 4) * 3.5);
    g.stroke();
  }
  for (let k = 0; k < 60; k++) {
    const x = hash(k, 21) * 256, y = hash(k, 22) * 256;
    g.fillStyle = "rgba(140,132,120,0.5)";
    g.beginPath();
    g.ellipse(x, y, 1 + hash(k, 23) * 1.4, 0.7 + hash(k, 24) * 0.8, hash(k, 25) * 3, 0, Math.PI * 2);
    g.fill();
    g.fillStyle = "rgba(0,0,0,0.2)";
    g.beginPath();
    g.ellipse(x + 0.6, y + 0.5, 1 + hash(k, 23) * 1.2, 0.5, hash(k, 25) * 3, 0, Math.PI * 2);
    g.fill();
  }
  return c;
}

export interface Span {
  x0: number;
  y0: number;
  x1: number;
  y1: number;
  kind: "bridge" | "ford";
}
const spanCache = new WeakMap<GameMap, Span[]>();
/** Wo Strassen den Fluss queren: Brücke oder Furt, entlang der Strasse */
export function crossingSpans(m: GameMap): Span[] {
  const hit = spanCache.get(m);
  if (hit) return hit;
  const out: Span[] = [];
  if (m.river.length > 1) for (const r of m.roads) {
    let run: Point[] = [];
    const flush = () => {
      if (run.length > 3) {
        const a = run[0], b = run[run.length - 1];
        const dx = b.x - a.x, dy = b.y - a.y, l = Math.hypot(dx, dy) || 1;
        const mid = { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 };
        const t = terrainAt(m, mid.x, mid.y);
        const kind = t === T.FORD ? "ford" : "bridge";
        out.push({ x0: a.x - (dx / l) * 3, y0: a.y - (dy / l) * 3, x1: b.x + (dx / l) * 3, y1: b.y + (dy / l) * 3, kind });
      }
      run = [];
    };
    for (let i = 1; i < r.length; i++) {
      const a = r[i - 1], b = r[i], len = Math.hypot(b.x - a.x, b.y - a.y);
      for (let d = 0; d < len; d += 1) {
        const p = { x: a.x + ((b.x - a.x) * d) / len, y: a.y + ((b.y - a.y) * d) / len };
        if (distToPolyline(p, m.river) < 31) run.push(p);
        else flush();
      }
    }
    flush();
  }
  spanCache.set(m, out);
  return out;
}

/** Furten als Kiesbank, unter Brücken der Schatten auf dem Wasser */
export function drawCrossingGround(ctx: CanvasRenderingContext2D, m: GameMap) {
  ctx.lineCap = "butt";
  for (const s of crossingSpans(m)) {
    if (s.kind === "ford") {
      ctx.strokeStyle = "rgba(196,180,140,0.85)";
      ctx.lineWidth = 10;
      ctx.beginPath();
      ctx.moveTo(s.x0, s.y0);
      ctx.lineTo(s.x1, s.y1);
      ctx.stroke();
      // Wellen über der Furt
      const dx = s.x1 - s.x0, dy = s.y1 - s.y0, l = Math.hypot(dx, dy);
      ctx.strokeStyle = "rgba(110,150,175,0.6)";
      ctx.lineWidth = 0.5;
      ctx.beginPath();
      for (let d = 2; d < l; d += 2.2) {
        const x = s.x0 + (dx * d) / l, y = s.y0 + (dy * d) / l;
        ctx.moveTo(x - (dy / l) * 4.5, y + (dx / l) * 4.5);
        ctx.lineTo(x + (dy / l) * 4.5, y - (dx / l) * 4.5);
      }
      ctx.stroke();
    } else {
      ctx.strokeStyle = "rgba(20,30,40,0.35)";
      ctx.lineWidth = 7;
      ctx.beginPath();
      ctx.moveTo(s.x0 + 1, s.y0 + 0.8);
      ctx.lineTo(s.x1 + 1, s.y1 + 0.8);
      ctx.stroke();
    }
  }
  ctx.lineCap = "round";
}
