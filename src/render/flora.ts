// Bewuchs und Kleinkram wie in vorgerenderten Isometrie-Spielen: Kiefern, Fichten, Eichen, Birken,
// Büsche, Garbenhocken auf den Stoppelfeldern (September 1939), Heuschober an den Scheunen,
// Ziehbrunnen (polnisch żuraw), Holzstösse, Leiterwagen; dazu Hecken, Lattenzäune und Mauern als
// aufrechte Körper statt flacher Balken.
//
// Alles ist von der Seite gleich und wird je Zoomstufe einmal in ein Bild gezeichnet, dann kopiert.

import type { Barrier, GameMap, Tree } from "../sim/map";
import { T, distToPolyline } from "../sim/map";
import { ISO_H, ISO_Y, type Camera } from "./camera";
import { V, hash, line3, prism, shade } from "./prim";
import { fieldInfo, groundKind } from "./terrain";

// ------------------------------------------------------------------ Bildzwischenspeicher

interface Sprite {
  c: HTMLCanvasElement;
  ox: number;
  oy: number;
}
const cache = new Map<string, Sprite>();
let cacheZoom = 0;

/** Bild für ein aufrechtes Ding: w×h Meter Ausdehnung um den Fusspunkt, draw zeichnet in Pixeln */
function sprite(key: string, z: number, wM: number, hM: number, draw: (g: CanvasRenderingContext2D, ox: number, oy: number, z: number, H: number) => void): Sprite {
  const zq = Math.round(Math.log(z) * 40) / 40;
  if (zq !== cacheZoom) {
    cache.clear();
    cacheZoom = zq;
  }
  const k = key;
  let s = cache.get(k);
  if (s) return s;
  const zz = Math.exp(zq);
  const H = ISO_H * zz;
  const w = Math.ceil(wM * zz * 2 + 8), h = Math.ceil(hM * H + wM * zz + 10);
  const c = document.createElement("canvas");
  c.width = Math.max(2, w);
  c.height = Math.max(2, h);
  const g = c.getContext("2d")!;
  const ox = w / 2, oy = h - wM * zz * ISO_Y - 4;
  draw(g, ox, oy, zz, H);
  s = { c, ox, oy };
  cache.set(k, s);
  if (cache.size > 900) cache.clear();
  return s;
}

function blit(ctx: CanvasRenderingContext2D, cam: Camera, s: Sprite, x: number, y: number, alpha = 1) {
  const b = cam.toScreen(x, y, 0);
  if (alpha < 1) ctx.globalAlpha = alpha;
  ctx.drawImage(s.c, Math.round(b.x - s.ox), Math.round(b.y - s.oy));
  if (alpha < 1) ctx.globalAlpha = 1;
}

/** weicher Schatten nach Südosten am Fuss */
function footShadow(g: CanvasRenderingContext2D, ox: number, oy: number, r: number, z: number, H: number, hgt: number) {
  g.fillStyle = "rgba(15,20,10,0.22)";
  g.beginPath();
  g.ellipse(ox + hgt * 0.3 * z, oy + hgt * 0.12 * z, r * z + hgt * 0.25 * z, r * z * ISO_Y + hgt * 0.06 * z, 0.25, 0, Math.PI * 2);
  g.fill();
  void H;
}

/** Blätterballen mit Licht von links oben */
function blob(g: CanvasRenderingContext2D, x: number, y: number, rx: number, ry: number, dark: string, mid: string, light: string) {
  g.fillStyle = dark;
  g.beginPath();
  g.ellipse(x + rx * 0.12, y + ry * 0.15, rx, ry, 0, 0, Math.PI * 2);
  g.fill();
  g.fillStyle = mid;
  g.beginPath();
  g.ellipse(x, y, rx * 0.9, ry * 0.88, 0, 0, Math.PI * 2);
  g.fill();
  g.fillStyle = light;
  g.beginPath();
  g.ellipse(x - rx * 0.3, y - ry * 0.35, rx * 0.45, ry * 0.4, 0, 0, Math.PI * 2);
  g.fill();
}

// ------------------------------------------------------------------ Bäume

type Species = "pine" | "spruce" | "oak" | "birch";
function species(t: Tree): Species {
  const h = hash(Math.round(t.x * 7), Math.round(t.y * 7));
  if (t.conifer) return h < 0.7 ? "pine" : "spruce";
  return h < 0.55 ? "oak" : "birch";
}

function drawPine(g: CanvasRenderingContext2D, ox: number, oy: number, z: number, H: number, r: number, v: number) {
  const top = 10 + v * 4;
  footShadow(g, ox, oy, r * 0.8, z, H, top * 0.6);
  // langer, rötlicher Stamm der Kiefer, oben schmaler
  const tw = 0.22 * z;
  g.fillStyle = "#8a5634";
  g.beginPath();
  g.moveTo(ox - tw, oy);
  g.lineTo(ox + tw, oy);
  g.lineTo(ox + tw * 0.45, oy - top * 0.9 * H);
  g.lineTo(ox - tw * 0.45, oy - top * 0.9 * H);
  g.fill();
  g.fillStyle = "rgba(40,20,10,0.35)";
  g.beginPath();
  g.moveTo(ox + tw * 0.1, oy);
  g.lineTo(ox + tw, oy);
  g.lineTo(ox + tw * 0.45, oy - top * 0.9 * H);
  g.lineTo(ox + tw * 0.05, oy - top * 0.9 * H);
  g.fill();
  g.fillStyle = "#4a2e1c";
  g.fillRect(ox - tw, oy - 2.2 * H, tw * 2, 2.2 * H * 0.5); // dunkle Borke unten
  // dürre Aststummel
  g.strokeStyle = "#5a3a24";
  g.lineWidth = Math.max(1, 0.06 * z);
  g.beginPath();
  for (let k = 0; k < 4; k++) {
    const y = oy - (3 + k * 1.6 + hash(k, v * 100) * 0.8) * H, sd = k % 2 ? 1 : -1;
    g.moveTo(ox, y);
    g.lineTo(ox + sd * (0.5 + hash(v * 50, k) * 0.4) * z, y - 0.4 * H);
  }
  g.stroke();
  // unregelmässige Krone aus flachen Büscheln
  const cy = oy - top * H;
  const tufts = 7 + Math.floor(v * 4);
  const pts: [number, number, number, number][] = [];
  for (let k = 0; k < tufts; k++) {
    const a = hash(k, Math.round(v * 97)) * Math.PI * 2, d = Math.sqrt(hash(Math.round(v * 31), k)) * r * 0.6;
    pts.push([ox + Math.cos(a) * d * z, cy + (Math.sin(a) * d * 0.45 + (k / tufts - 0.5) * 2.4) * H, (0.3 + hash(k, 3) * 0.22) * r * z, (0.18 + hash(k, 4) * 0.12) * r * z]);
  }
  pts.sort((a, b) => a[1] - b[1]);
  for (const [x, y, rx, ry] of pts) blob(g, x, y, rx, ry, "#1f3420", "#2e4a2c", "#4a6a40");
}

function drawSpruce(g: CanvasRenderingContext2D, ox: number, oy: number, z: number, H: number, r: number, v: number) {
  const top = 9 + v * 4;
  footShadow(g, ox, oy, r * 0.9, z, H, top * 0.5);
  g.fillStyle = "#3a2a1c";
  g.fillRect(ox - 0.15 * z, oy - 2 * H, 0.3 * z, 2 * H);
  const layers = 7;
  for (let i = 0; i < layers; i++) {
    const y0 = oy - (1.4 + i * (top - 2) / layers) * H;
    const rr = r * (1.1 - i / layers * 0.9) * z;
    const tipY = y0 - (top / layers) * 1.6 * H;
    // gezackte Etage: dunkle rechte, hellere linke Hälfte
    g.fillStyle = "#1e3220";
    g.beginPath();
    g.moveTo(ox - rr, y0);
    for (let k = 0; k <= 6; k++) g.lineTo(ox - rr + (2 * rr * k) / 6, y0 + (k % 2 ? 0.25 : -0.05) * z);
    g.lineTo(ox, tipY);
    g.closePath();
    g.fill();
    g.fillStyle = "#2f4a2e";
    g.beginPath();
    g.moveTo(ox - rr, y0);
    g.lineTo(ox - rr * 0.1, y0 + 0.15 * z);
    g.lineTo(ox, tipY);
    g.fill();
  }
}

function drawOak(g: CanvasRenderingContext2D, ox: number, oy: number, z: number, H: number, r: number, v: number) {
  const top = 6 + v * 2.5;
  const R = r * 1.15;
  footShadow(g, ox, oy, R * 0.9, z, H, top * 0.55);
  // kräftiger Stamm, Äste in die Krone
  g.fillStyle = "#4e4234";
  g.beginPath();
  g.moveTo(ox - 0.35 * z, oy);
  g.lineTo(ox + 0.35 * z, oy);
  g.lineTo(ox + 0.2 * z, oy - top * 0.55 * H);
  g.lineTo(ox - 0.2 * z, oy - top * 0.55 * H);
  g.fill();
  g.strokeStyle = "#4e4234";
  g.lineWidth = Math.max(1, 0.15 * z);
  g.beginPath();
  g.moveTo(ox, oy - top * 0.45 * H);
  g.lineTo(ox - R * 0.5 * z, oy - top * 0.75 * H);
  g.moveTo(ox, oy - top * 0.5 * H);
  g.lineTo(ox + R * 0.45 * z, oy - top * 0.8 * H);
  g.stroke();
  // runde, dichte Krone aus vielen Ballen; September: einzelne gelbe Stellen
  const cy = oy - top * 0.85 * H;
  const n = 11;
  const pts: [number, number, number][] = [];
  for (let k = 0; k < n; k++) {
    const a = hash(k, Math.round(v * 77)) * Math.PI * 2, d = Math.sqrt(hash(Math.round(v * 13), k)) * R * 0.75;
    pts.push([ox + Math.cos(a) * d * z, cy + Math.sin(a) * d * 0.6 * z - hash(k, 8) * R * 0.5 * H, (0.9 + hash(k, 5) * 0.7) * z]);
  }
  pts.sort((a, b) => a[1] - b[1]);
  for (const [x, y, rr] of pts) blob(g, x, y, rr * 1.1, rr * 0.9, "#2f4526", "#466234", "#64824a");
  g.fillStyle = "rgba(190,170,70,0.35)";
  for (let k = 0; k < 4; k++) {
    g.beginPath();
    g.arc(ox + (hash(k, 21) - 0.5) * R * z, cy + (hash(21, k) - 0.7) * R * z, 0.35 * z, 0, Math.PI * 2);
    g.fill();
  }
}

function drawBirch(g: CanvasRenderingContext2D, ox: number, oy: number, z: number, H: number, r: number, v: number) {
  const top = 8 + v * 3;
  const lean = (v - 0.5) * 0.6 * z;
  footShadow(g, ox, oy, r * 0.6, z, H, top * 0.5);
  // weisser Stamm mit schwarzen Querstreifen, unten rissig dunkel
  const tw = 0.14 * z;
  g.fillStyle = "#e6e2d6";
  g.beginPath();
  g.moveTo(ox - tw, oy);
  g.lineTo(ox + tw, oy);
  g.lineTo(ox + lean + tw * 0.4, oy - top * 0.95 * H);
  g.lineTo(ox + lean - tw * 0.4, oy - top * 0.95 * H);
  g.fill();
  g.fillStyle = "#2a2622";
  g.fillRect(ox - tw, oy - 0.9 * H, tw * 2, 0.9 * H);
  for (let k = 0; k < 9; k++) {
    const f = 0.15 + k * 0.09, y = oy - top * f * H;
    g.fillRect(ox + lean * f - tw * 0.8, y, tw * (0.6 + hash(k, 2) * 0.8), Math.max(1, 0.06 * z));
  }
  g.fillStyle = "rgba(120,110,100,0.4)";
  g.fillRect(ox + tw * 0.2, oy - top * 0.9 * H, tw * 0.6, top * 0.9 * H);
  // lockere, helle Krone mit Lücken, ein wenig herbstgelb
  const cy = oy - top * 0.8 * H;
  for (let k = 0; k < 12; k++) {
    const x = ox + lean + (hash(k, Math.round(v * 41)) - 0.5) * r * 1.3 * z;
    const y = cy + (hash(Math.round(v * 41), k) - 0.6) * top * 0.45 * H;
    const yellow = hash(k, 99) > 0.75;
    blob(g, x, y, (0.18 + hash(k, 6) * 0.14) * r * z, (0.2 + hash(k, 7) * 0.14) * r * z, yellow ? "#7c7a34" : "#3d5a2c", yellow ? "#b5a64a" : "#5f8240", yellow ? "#d6c86a" : "#87a85c");
  }
}

export function drawTreeSprite(ctx: CanvasRenderingContext2D, cam: Camera, t: Tree, alpha: number) {
  const sp = species(t);
  const v = Math.floor(hash(Math.round(t.x * 3), Math.round(t.y * 3)) * 6) / 6;
  const r = Math.round(t.r * 2) / 2;
  const hM = sp === "pine" ? 16 : sp === "spruce" ? 14 : 12;
  const s = sprite(`t${sp}${v}${r}`, cam.zoom, r * 2.2 + 3, hM, (g, ox, oy, z, H) => {
    if (sp === "pine") drawPine(g, ox, oy, z, H, Math.min(r, 6), v);
    else if (sp === "spruce") drawSpruce(g, ox, oy, z, H, Math.min(r, 3.6), v);
    else if (sp === "oak") drawOak(g, ox, oy, z, H, r, v);
    else drawBirch(g, ox, oy, z, H, r, v);
  });
  blit(ctx, cam, s, t.x, t.y, alpha);
}

/** Höhe (für Schatten) */
export function treeHeight(t: Tree) {
  const sp = species(t);
  return sp === "pine" ? 12 : sp === "spruce" ? 10 : sp === "oak" ? 7 : 8;
}

// ------------------------------------------------------------------ Kleinkram und Bewuchs

export interface Prop {
  x: number;
  y: number;
  kind: "stook" | "bush" | "hay" | "well" | "wood" | "cart";
  v: number;
  a: number;
}

const propCache = new WeakMap<GameMap, { all: Prop[]; grid: Map<number, Prop[]> }>();
const CELL = 64;

export function props(m: GameMap) {
  const hit = propCache.get(m);
  if (hit) return hit;
  const all: Prop[] = [];
  const nearRoad = (x: number, y: number, d: number) => m.roads.some((r) => distToPolyline({ x, y }, r) < d);
  const nearHouse = (x: number, y: number, d: number) => m.houses.some((h) => Math.abs(h.x - x) < d + h.w && Math.abs(h.y - y) < d + h.w && Math.hypot(h.x - x, h.y - y) < d + Math.max(h.w, h.h) / 2);
  const inWater = (x: number, y: number) => m.river.length > 1 && distToPolyline({ x, y }, m.river) < 34;
  // Garbenhocken in Reihen auf den Stoppelfeldern
  for (const ang of [0.15, Math.PI / 2 + 0.1]) {
    const ca = Math.cos(ang), sa = Math.sin(ang);
    const R = Math.hypot(m.width, m.height);
    for (let v = -R; v < R; v += 12) for (let s = -R; s < R; s += 8) {
      const jx = (hash(Math.round(s), Math.round(v)) - 0.5) * 2, jy = (hash(Math.round(v), Math.round(s)) - 0.5) * 1.2;
      const x = (s + jx) * ca - (v + jy) * sa, y = (s + jx) * sa + (v + jy) * ca;
      if (x < 5 || y < 5 || x > m.width - 5 || y > m.height - 5) continue;
      const f = fieldInfo(x, y);
      if (f.kind !== "stubble" || Math.abs(f.ang - ang) > 0.01) continue;
      if (hash(Math.round(x * 3), Math.round(y * 3)) < 0.22) continue;
      if (groundKind(m, x, y) !== T.OPEN) continue;
      if (fieldInfo(x + 5, y).id !== f.id || fieldInfo(x, y + 5).id !== f.id || fieldInfo(x - 5, y).id !== f.id || fieldInfo(x, y - 5).id !== f.id) continue;
      if (inWater(x, y) || nearRoad(x, y, 8)) continue;
      all.push({ x, y, kind: "stook", v: hash(Math.round(x), 5), a: 0 });
    }
  }
  // Büsche an Waldrändern, Feldrainen und in Wiesen
  for (let y = 4; y < m.height - 4; y += 7) for (let x = 4; x < m.width - 4; x += 7) {
    const px = x + (hash(x, y) - 0.5) * 5, py = y + (hash(y, x) - 0.5) * 5;
    const gk = groundKind(m, px, py);
    if (gk !== T.OPEN && gk !== T.TOWN) continue;
    let p = 0;
    const edge = groundKind(m, px + 14, py) === T.FOREST || groundKind(m, px - 14, py) === T.FOREST || groundKind(m, px, py + 14) === T.FOREST || groundKind(m, px, py - 14) === T.FOREST;
    if (edge) p = 0.32;
    else if (gk === T.OPEN) {
      const f = fieldInfo(px, py);
      if (fieldInfo(px + 3, py).id !== f.id || fieldInfo(px, py + 3).id !== f.id) p = 0.12;
      else if (f.kind === "meadow") p = 0.025;
    } else p = 0.02;
    if (hash(Math.round(px * 5), Math.round(py * 5)) > p) continue;
    if (inWater(px, py) || nearRoad(px, py, 7) || nearHouse(px, py, 4)) continue;
    all.push({ x: px, y: py, kind: "bush", v: hash(Math.round(px), Math.round(py)), a: 0 });
  }
  // Höfe: Heuschober an den Scheunen, Holzstösse, Ziehbrunnen, Leiterwagen
  m.houses.forEach((h, i) => {
    const ca = Math.cos(h.a), sa = Math.sin(h.a);
    const at = (lx: number, ly: number) => ({ x: h.x + lx * ca - ly * sa, y: h.y + lx * sa + ly * ca });
    const r = hash(i, 17);
    if (h.kind === "barn") {
      const p = at(h.w / 2 + 5, (r - 0.5) * h.h);
      if (!nearRoad(p.x, p.y, 7) && !nearHouse(p.x, p.y, 1.5)) all.push({ x: p.x, y: p.y, kind: "hay", v: r, a: 0 });
    } else if (h.kind === "house") {
      if (r < 0.45) {
        const p = at(-h.w / 2 - 1.6, h.h * 0.2);
        if (!nearRoad(p.x, p.y, 5)) all.push({ x: p.x, y: p.y, kind: "wood", v: r, a: h.a + Math.PI / 2 });
      }
      if (i % 3 === 0) {
        const p = at(h.w * 0.3, h.h / 2 + 5);
        if (!nearRoad(p.x, p.y, 6) && !nearHouse(p.x, p.y, 1.5)) all.push({ x: p.x, y: p.y, kind: "well", v: r, a: 0 });
      }
      if (r > 0.88) {
        const p = at(h.w / 2 + 3.5, -h.h * 0.1);
        if (!nearHouse(p.x, p.y, 1)) all.push({ x: p.x, y: p.y, kind: "cart", v: r, a: h.a });
      }
    }
  });
  const grid = new Map<number, Prop[]>();
  for (const p of all) {
    const k = Math.floor(p.x / CELL) * 1000 + Math.floor(p.y / CELL);
    let l = grid.get(k);
    if (!l) grid.set(k, (l = []));
    l.push(p);
  }
  const res = { all, grid };
  propCache.set(m, res);
  return res;
}

/** Dinge im Ausschnitt */
export function propsIn(m: GameMap, B: { x0: number; y0: number; x1: number; y1: number }): Prop[] {
  const { grid } = props(m);
  const out: Prop[] = [];
  for (let gx = Math.floor(B.x0 / CELL); gx <= Math.floor(B.x1 / CELL); gx++)
    for (let gy = Math.floor(B.y0 / CELL); gy <= Math.floor(B.y1 / CELL); gy++) {
      const l = grid.get(gx * 1000 + gy);
      if (l) for (const p of l) out.push(p);
    }
  return out;
}

function drawStook(g: CanvasRenderingContext2D, ox: number, oy: number, z: number, H: number, v: number) {
  footShadow(g, ox, oy, 0.55, z, H, 1.4);
  // 6–8 Garben, oben zusammengebunden
  const n = 6 + Math.floor(v * 3);
  for (let k = 0; k < n; k++) {
    const a = (k / n) * Math.PI * 2 + v;
    const bx = ox + Math.cos(a) * 0.55 * z, by = oy + Math.sin(a) * 0.55 * z * ISO_Y;
    const front = Math.sin(a) > 0;
    g.fillStyle = front ? (Math.cos(a) < 0 ? "#d2b264" : "#b8984c") : "#9c803e";
    g.beginPath();
    g.moveTo(bx - 0.22 * z, by);
    g.lineTo(bx + 0.22 * z, by);
    g.lineTo(ox + Math.cos(a) * 0.08 * z, oy - 1.25 * H);
    g.closePath();
    g.fill();
  }
  // Ähren oben und Bindung
  g.fillStyle = "#c8a85c";
  g.beginPath();
  g.ellipse(ox, oy - 1.35 * H, 0.28 * z, 0.22 * z, 0, 0, Math.PI * 2);
  g.fill();
  g.strokeStyle = "rgba(90,70,30,0.6)";
  g.lineWidth = Math.max(0.6, 0.05 * z);
  g.beginPath();
  g.ellipse(ox, oy - 1.0 * H, 0.15 * z, 0.08 * z, 0, 0, Math.PI * 2);
  g.stroke();
}

function drawHay(g: CanvasRenderingContext2D, ox: number, oy: number, z: number, H: number, v: number) {
  const R = 1.8 + v * 0.6, Ht = 3.4 + v;
  footShadow(g, ox, oy, R, z, H, Ht);
  const grad = g.createLinearGradient(ox - R * z, 0, ox + R * z, 0);
  grad.addColorStop(0, "#b49a5e");
  grad.addColorStop(1, "#7e6a3e");
  g.fillStyle = grad;
  g.beginPath();
  g.moveTo(ox - R * z, oy);
  g.quadraticCurveTo(ox - R * 1.05 * z, oy - Ht * 0.75 * H, ox, oy - Ht * H);
  g.quadraticCurveTo(ox + R * 1.05 * z, oy - Ht * 0.75 * H, ox + R * z, oy);
  g.ellipse(ox, oy, R * z, R * z * ISO_Y, 0, 0, Math.PI);
  g.fill();
  g.strokeStyle = "rgba(70,55,25,0.35)";
  g.lineWidth = Math.max(0.5, 0.04 * z);
  g.beginPath();
  for (let k = 0; k < 18; k++) {
    const f = (k / 18 - 0.5) * 1.8;
    g.moveTo(ox + f * R * 0.9 * z, oy - 0.1 * H);
    g.lineTo(ox + f * R * 0.35 * z, oy - Ht * (0.55 + hash(k, 3) * 0.3) * H);
  }
  g.stroke();
  g.strokeStyle = "#5a4630";
  g.lineWidth = Math.max(1, 0.1 * z);
  g.beginPath();
  g.moveTo(ox, oy - Ht * H);
  g.lineTo(ox, oy - (Ht + 0.9) * H);
  g.stroke();
}

function drawBush(g: CanvasRenderingContext2D, ox: number, oy: number, z: number, H: number, v: number) {
  const R = 0.9 + v * 1.1;
  footShadow(g, ox, oy, R * 0.8, z, H, 1.4);
  const n = 5 + Math.floor(v * 4);
  const pts: [number, number, number][] = [];
  for (let k = 0; k < n; k++) {
    const a = hash(k, Math.round(v * 61)) * Math.PI * 2, d = hash(Math.round(v * 19), k) * R * 0.6;
    pts.push([ox + Math.cos(a) * d * z, oy - (0.5 + hash(k, 2) * 0.6) * R * H + Math.sin(a) * d * 0.4 * z, (0.45 + hash(k, 4) * 0.4) * R * z]);
  }
  pts.sort((a, b) => a[1] - b[1]);
  const autumn = v > 0.8;
  for (const [x, y, r] of pts) blob(g, x, y, r, r * 0.85, autumn ? "#4a4020" : "#2b4022", autumn ? "#7a6a2c" : "#3f5a2e", autumn ? "#a08a3c" : "#5c7a42");
}

function drawWell(g: CanvasRenderingContext2D, ox: number, oy: number, z: number, H: number) {
  footShadow(g, ox, oy, 0.9, z, H, 1);
  // Brunnenkasten aus Holz
  const bw = 0.65 * z, bh = 0.9 * H, bd = 0.65 * z * ISO_Y;
  g.fillStyle = "#6a5236";
  g.fillRect(ox - bw, oy - bh, bw * 2, bh);
  g.fillStyle = "#806444";
  g.beginPath();
  g.moveTo(ox - bw, oy - bh);
  g.lineTo(ox, oy - bh - bd);
  g.lineTo(ox + bw, oy - bh);
  g.lineTo(ox, oy - bh + bd);
  g.fill();
  g.fillStyle = "#1a1612";
  g.beginPath();
  g.ellipse(ox, oy - bh, bw * 0.6, bd * 0.6, 0, 0, Math.PI * 2);
  g.fill();
  g.strokeStyle = "rgba(0,0,0,0.3)";
  g.lineWidth = Math.max(0.5, 0.04 * z);
  for (let k = 1; k < 3; k++) {
    g.beginPath();
    g.moveTo(ox - bw, oy - bh * (k / 3));
    g.lineTo(ox + bw, oy - bh * (k / 3));
    g.stroke();
  }
  // Ziehbrunnen: Gabelpfosten mit langem Schwengel, am kurzen Ende ein Gewicht
  const px = ox + 2.2 * z, py = oy - 0.4 * z;
  g.strokeStyle = "#4e3a26";
  g.lineWidth = Math.max(1.5, 0.18 * z);
  g.beginPath();
  g.moveTo(px, py);
  g.lineTo(px, py - 3.6 * H);
  g.stroke();
  g.lineWidth = Math.max(1, 0.12 * z);
  g.beginPath();
  g.moveTo(px + 1.8 * z, py - 1.4 * H);
  g.lineTo(ox - 0.1 * z, oy - 6.4 * H);
  g.stroke();
  g.fillStyle = "#3a3a36";
  g.fillRect(px + 1.6 * z, py - 1.5 * H, 0.5 * z, 0.5 * H);
  g.strokeStyle = "#2a2018";
  g.lineWidth = Math.max(0.5, 0.04 * z);
  g.beginPath();
  g.moveTo(ox - 0.1 * z, oy - 6.4 * H);
  g.lineTo(ox - 0.1 * z, oy - bh - 0.4 * H);
  g.stroke();
  g.fillStyle = "#5a4a3a";
  g.fillRect(ox - 0.25 * z, oy - bh - 0.75 * H, 0.3 * z, 0.35 * H);
}

function drawWood(g: CanvasRenderingContext2D, ox: number, oy: number, z: number, H: number, v: number) {
  footShadow(g, ox, oy, 1, z, H, 1);
  // Holzstoss: Scheite, Stirnseiten zum Betrachter
  const w = 1.8 * z, h = (0.9 + v * 0.5) * H;
  g.fillStyle = "#5e4630";
  g.fillRect(ox - w / 2, oy - h, w, h);
  const r = 0.13 * z;
  for (let y = oy - r; y > oy - h + r * 0.5; y -= r * 1.8) {
    for (let x = ox - w / 2 + r; x < ox + w / 2 - r * 0.5; x += r * 2) {
      g.fillStyle = hash(Math.round(x), Math.round(y)) > 0.5 ? "#c4a074" : "#a8845a";
      g.beginPath();
      g.arc(x + (hash(Math.round(y), Math.round(x)) - 0.5) * r * 0.4, y, r * 0.85, 0, Math.PI * 2);
      g.fill();
    }
  }
  g.fillStyle = "#4a4640";
  g.fillRect(ox - w / 2 - 0.1 * z, oy - h - 0.15 * H, w + 0.2 * z, 0.18 * H); // Brett obenauf
}

function drawCart(g: CanvasRenderingContext2D, ox: number, oy: number, z: number, H: number) {
  footShadow(g, ox, oy, 1.4, z, H, 1);
  // Leiterwagen: Bodenbrett, Leitern an den Seiten, vier Speichenräder, Deichsel
  const L = 1.9 * z, W = 0.55 * z * ISO_Y;
  const wheel = (x: number, y: number, r: number) => {
    g.strokeStyle = "#3a2c1e";
    g.lineWidth = Math.max(1, 0.08 * z);
    g.beginPath();
    g.ellipse(x, y, r * 0.35, r, 0, 0, Math.PI * 2);
    g.stroke();
    g.lineWidth = Math.max(0.5, 0.04 * z);
    g.beginPath();
    for (let k = 0; k < 4; k++) {
      const a = (k / 4) * Math.PI;
      g.moveTo(x - Math.cos(a) * r * 0.35, y - Math.sin(a) * r);
      g.lineTo(x + Math.cos(a) * r * 0.35, y + Math.sin(a) * r);
    }
    g.stroke();
  };
  wheel(ox - L * 0.7, oy - W - 0.45 * H, 0.45 * H);
  wheel(ox + L * 0.6, oy - W - 0.55 * H, 0.55 * H);
  g.fillStyle = "#7a5e3e";
  g.beginPath();
  g.moveTo(ox - L, oy - 0.7 * H);
  g.lineTo(ox + L, oy - 0.7 * H - W);
  g.lineTo(ox + L, oy - 0.9 * H - W);
  g.lineTo(ox - L, oy - 0.9 * H);
  g.fill();
  g.strokeStyle = "#5e4630";
  g.lineWidth = Math.max(0.8, 0.06 * z);
  g.beginPath();
  for (const off of [0, 1]) {
    const yo = off ? -W * 1.6 : W * 0.4;
    g.moveTo(ox - L, oy - 0.9 * H + yo);
    g.lineTo(ox + L, oy - 0.9 * H - W + yo);
    g.moveTo(ox - L * 1.05, oy - 1.6 * H + yo);
    g.lineTo(ox + L * 1.05, oy - 1.6 * H - W + yo);
    for (let k = 0; k <= 8; k++) {
      const x = ox - L + (2 * L * k) / 8, y = oy - 0.9 * H - (W * k) / 8 + yo;
      g.moveTo(x, y);
      g.lineTo(x + (k - 4) * 0.02 * z, y - 0.7 * H);
    }
  }
  g.stroke();
  wheel(ox - L * 0.6, oy + W * 0.3 - 0.45 * H, 0.45 * H);
  wheel(ox + L * 0.7, oy + W * 0.3 - 0.55 * H, 0.55 * H);
  g.strokeStyle = "#5e4630";
  g.lineWidth = Math.max(1, 0.08 * z);
  g.beginPath();
  g.moveTo(ox + L, oy - 0.75 * H - W * 0.5);
  g.lineTo(ox + L * 1.9, oy - 0.1 * H - W);
  g.stroke();
}

export function drawProp(ctx: CanvasRenderingContext2D, cam: Camera, p: Prop) {
  const v = Math.round(p.v * 5) / 5;
  const size = p.kind === "hay" ? 3 : p.kind === "well" ? 4.5 : p.kind === "cart" ? 4.5 : p.kind === "bush" ? 2.5 : 1.5;
  const hM = p.kind === "hay" ? 5 : p.kind === "well" ? 7.5 : p.kind === "bush" ? 2.5 : 2.2;
  const s = sprite(`p${p.kind}${v}`, cam.zoom, size, hM, (g, ox, oy, z, H) => {
    if (p.kind === "stook") drawStook(g, ox, oy, z, H, v);
    else if (p.kind === "hay") drawHay(g, ox, oy, z, H, v);
    else if (p.kind === "bush") drawBush(g, ox, oy, z, H, v);
    else if (p.kind === "well") drawWell(g, ox, oy, z, H);
    else if (p.kind === "wood") drawWood(g, ox, oy, z, H, v);
    else drawCart(g, ox, oy, z, H);
  });
  blit(ctx, cam, s, p.x, p.y);
}

// ------------------------------------------------------------------ Hecken, Zäune, Mauern

/** Stück einer Barriere von d0 bis d1 Meter entlang der Linie als aufrechter Körper */
export function drawBarrierPiece(ctx: CanvasRenderingContext2D, cam: Camera, b: Barrier, d0: number, d1: number) {
  const z = cam.zoom;
  const len = Math.hypot(b.x1 - b.x0, b.y1 - b.y0) || 1;
  const ux = (b.x1 - b.x0) / len, uy = (b.y1 - b.y0) / len;
  const P = (d: number) => ({ x: b.x0 + ux * d, y: b.y0 + uy * d });
  if (b.kind === "hedge") {
    // dichte Hecke aus Blätterballen, unten dunkel und verholzt
    const a = P(d0), c = P(d1);
    const nx = -uy * 0.6, ny = ux * 0.6;
    if (z < 4) {
      // weiter weg reicht ein grüner Wall
      V.grain = false;
      prism(ctx, cam, [{ x: a.x + nx * 1.6, y: a.y + ny * 1.6 }, { x: c.x + nx * 1.6, y: c.y + ny * 1.6 }, { x: c.x - nx * 1.6, y: c.y - ny * 1.6 }, { x: a.x - nx * 1.6, y: a.y - ny * 1.6 }], 0, 1.8, "#38542a", "#4a6a36");
      V.grain = true;
      return;
    }
    V.grain = false;
    prism(ctx, cam, [{ x: a.x + nx, y: a.y + ny }, { x: c.x + nx, y: c.y + ny }, { x: c.x - nx, y: c.y - ny }, { x: a.x - nx, y: a.y - ny }], 0, 0.9, "#2a3a20", "#2e4224");
    V.grain = true;
    const step = z > 8 ? 0.9 : 1.3;
    for (let d = d0; d < d1; d += step) {
      const p = P(d);
      const j = hash(Math.round(p.x * 4), Math.round(p.y * 4));
      const h = 1.2 + j * 0.7;
      const sc = cam.toScreen(p.x + (j - 0.5) * 0.5, p.y + (0.5 - j) * 0.5, h);
      const r = (0.7 + j * 0.35) * z * (step / 0.9) ** 0.5;
      blob(ctx, sc.x, sc.y, r, r * 0.85, "#263a1e", "#38542a", "#56763e");
    }
    return;
  }
  if (b.kind === "wall") {
    // gekalkte Feldsteinmauer mit Abdeckung
    const a = P(d0), c = P(d1);
    const nx = -uy * 0.3, ny = ux * 0.3;
    const poly = [{ x: a.x + nx, y: a.y + ny }, { x: c.x + nx, y: c.y + ny }, { x: c.x - nx, y: c.y - ny }, { x: a.x - nx, y: a.y - ny }];
    prism(ctx, cam, poly, 0, 1.4, "#b8b2a4", "#d2ccbe");
    const cap = [{ x: a.x + nx * 1.4, y: a.y + ny * 1.4 }, { x: c.x + nx * 1.4, y: c.y + ny * 1.4 }, { x: c.x - nx * 1.4, y: c.y - ny * 1.4 }, { x: a.x - nx * 1.4, y: a.y - ny * 1.4 }];
    prism(ctx, cam, cap, 1.4, 1.55, "#7a746a", "#8c867a");
    if (z > 5) {
      ctx.strokeStyle = "rgba(90,85,75,0.35)";
      ctx.lineWidth = Math.max(0.5, 0.04 * z);
      ctx.beginPath();
      for (let d = d0 + 0.4; d < d1; d += 0.55) {
        const p = P(d);
        const s0 = cam.toScreen(p.x + nx * 1.01, p.y + ny * 1.01, 0.2 + hash(Math.round(d * 10), 1) * 0.5);
        const s1 = cam.toScreen(p.x + nx * 1.01 + ux * 0.4, p.y + ny * 1.01 + uy * 0.4, 0.2 + hash(Math.round(d * 10), 1) * 0.5);
        ctx.moveTo(s0.x, s0.y);
        ctx.lineTo(s1.x, s1.y);
      }
      ctx.stroke();
    }
    return;
  }
  // Lattenzaun: Pfosten, zwei Querlatten, senkrechte Latten (verwittertes Holz)
  const h = 1.15;
  if (z < 4) {
    const a0 = P(d0), c0 = P(d1);
    line3(ctx, cam, a0.x, a0.y, h * 0.6, c0.x, c0.y, h * 0.6, "#6e5a3e", Math.max(1, 0.5 * z));
    return;
  }
  for (let d = Math.ceil(d0 / 2.4) * 2.4; d <= d1; d += 2.4) {
    const p = P(d);
    line3(ctx, cam, p.x, p.y, 0, p.x, p.y, h + 0.1, "#4a3a26", Math.max(1, 0.14 * z));
  }
  const a = P(d0), c = P(d1);
  if (z > 4.5) {
    ctx.strokeStyle = "#8c7a5c";
    ctx.lineWidth = Math.max(0.6, 0.06 * z);
    ctx.beginPath();
    for (let d = d0; d <= d1; d += 0.16) {
      const p = P(d);
      const tip = h - (hash(Math.round(d * 20), Math.round(b.x0)) > 0.93 ? 0.5 : 0) + (Math.round(d / 0.16) % 2) * 0.04;
      if (hash(Math.round(d * 13), Math.round(b.y0)) > 0.96) continue; // fehlende Latte
      const s0 = cam.toScreen(p.x, p.y, 0.08), s1 = cam.toScreen(p.x, p.y, tip);
      ctx.moveTo(s0.x, s0.y);
      ctx.lineTo(s1.x, s1.y);
    }
    ctx.stroke();
  }
  line3(ctx, cam, a.x, a.y, h * 0.8, c.x, c.y, h * 0.8, "#6e5a3e", Math.max(1, 0.09 * z));
  line3(ctx, cam, a.x, a.y, h * 0.3, c.x, c.y, h * 0.3, "#6e5a3e", Math.max(1, 0.09 * z));
  void shade;
}
