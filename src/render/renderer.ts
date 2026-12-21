// Zeichnet Karte, Einheiten und Effekte auf ein Canvas.
//
// Zwei Ansichten, je nach Zoom (wie Steel Division aus der Höhe, Company of Heroes von nah):
//  - Lagekarte (Zoom < DETAIL_ZOOM): taktische Zeichen auf der Karte
//  - Nahansicht (Zoom >= DETAIL_ZOOM): historische Fahrzeugmodelle, Geschütze und einzelne
//    Soldaten, Bäume, Hecken, Häuser mit Dächern aus Stroh, Schindeln oder Ziegeln, die zu
//    Trümmern werden, Granattrichter, Kettenspuren und Partikeleffekte.
//
// Ablauf pro Bild:
//  1. Ereignisse der Simulation lesen und in Effekte und Bodenspuren umsetzen
//  2. Grundbild (einmal berechnet, 2 px/m) und Bodenspuren (Trichter, Ketten, Brandflecken)
//  3. In der Nahansicht: Strassen, Fluss, Hecken, Häuser als Vektorgrafik in voller Schärfe
//  4. Einheiten mit Schatten, dann Baumkronen, dann Rauch, Feuer und Leuchtspur darüber
//  5. Wolkenschatten und Randabdunklung

import type { Nation } from "../data/types";
import { unitById } from "../data/units1939";
import { T, elevAt, type GameMap, type House, type Point } from "../sim/map";
import type { SimEvent, Unit, World } from "../sim/world";
import { Effects } from "./effects";
import { drawSprite, muzzlePoint, S, spriteRadius } from "./sprites";
import { NATION_COLOR, symbolFor } from "./symbols";

export const DETAIL_ZOOM = 4;
/** Kantenlänge einer Kachel der Nahansicht in m */
const CHUNK = 100;

/** Zustand eines Gebäudes in Stufen (für die Kacheln) */
const houseBucket = (h: House) => (h.ruined ? -1 : Math.floor((1 - h.hp / h.maxHp) * 4));
export const MAX_ZOOM = 40;
/** Auflösung des Grundbilds und der Bodenspuren in px/m */
const BASE = 2;

export interface View {
  x: number; // linke obere Ecke in m
  y: number;
  zoom: number; // Pixel pro m
}

export interface Overlay {
  selected: Set<number>;
  box: { x0: number; y0: number; x1: number; y1: number } | null;
  hoverWorld: Point | null;
  placing: string | null;
  fireMode: boolean;
  showRanges: boolean;
}

function hash(a: number, b: number) {
  let h = (a * 374761393 + b * 668265263) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}

function mkCanvas(w: number, h: number): [HTMLCanvasElement, CanvasRenderingContext2D] {
  const c = document.createElement("canvas");
  c.width = Math.ceil(w);
  c.height = Math.ceil(h);
  return [c, c.getContext("2d")!];
}

function line(ctx: CanvasRenderingContext2D, pts: Point[]) {
  ctx.beginPath();
  pts.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
  ctx.stroke();
}

// ------------------------------------------------------------------ Grundbild

const FIELD_COLOR: Record<string, [number, number, number][]> = {
  // September: Stoppeln nach der Ernte, frisch gepflügt, Wiesen, Rüben, Brache
  stubble: [[196, 176, 112], [204, 186, 122], [186, 168, 104]],
  plough: [[122, 98, 70], [132, 106, 76], [112, 90, 64]],
  meadow: [[132, 150, 86], [120, 142, 78], [140, 154, 92]],
  beet: [[104, 122, 66], [96, 116, 60]],
  scrub: [[118, 124, 78], [110, 118, 72]],
};

const rgb = (c: [number, number, number], k = 1) => `rgb(${(c[0] * k) | 0},${(c[1] * k) | 0},${(c[2] * k) | 0})`;

function paintFields(g: CanvasRenderingContext2D, m: GameMap) {
  m.fields.forEach((f, i) => {
    const cols = FIELD_COLOR[f.kind];
    const col = cols[Math.floor(hash(i, 3) * cols.length)];
    g.save();
    g.beginPath();
    f.pts.forEach((p, k) => (k ? g.lineTo(p.x, p.y) : g.moveTo(p.x, p.y)));
    g.closePath();
    g.fillStyle = rgb(col);
    g.fill();
    g.clip();
    // Furchen bzw. Reihen in Bewirtschaftungsrichtung
    const cx = f.pts.reduce((s, p) => s + p.x, 0) / 4, cy = f.pts.reduce((s, p) => s + p.y, 0) / 4;
    g.translate(cx, cy);
    g.rotate(f.ang);
    const spacing = f.kind === "plough" ? 1.1 : f.kind === "stubble" ? 0.9 : f.kind === "beet" ? 0.75 : 0;
    if (spacing) {
      for (let y = -90; y < 90; y += spacing) {
        g.strokeStyle = f.kind === "plough" ? "rgba(60,44,28,0.35)" : f.kind === "beet" ? "rgba(50,80,30,0.5)" : "rgba(255,240,180,0.22)";
        g.lineWidth = f.kind === "plough" ? 0.45 : f.kind === "beet" ? 0.4 : 0.3;
        g.beginPath();
        g.moveTo(-90, y);
        g.lineTo(90, y);
        g.stroke();
      }
      if (f.kind === "stubble") {
        // Strohschwaden und Garbenhaufen
        for (let k = 0; k < 6; k++) {
          const x = (hash(i, k + 20) - 0.5) * 70, y = (hash(i, k + 40) - 0.5) * 60;
          g.fillStyle = "rgba(225,205,140,0.8)";
          g.beginPath();
          g.arc(x, y, 0.9, 0, Math.PI * 2);
          g.fill();
          g.fillStyle = "rgba(90,70,40,0.35)";
          g.beginPath();
          g.arc(x + 0.5, y + 0.6, 0.9, 0, Math.PI * 2);
          g.fill();
        }
      }
    } else {
      // Wiese und Brache: fleckig
      for (let k = 0; k < 80; k++) {
        const x = (hash(i, k + 60) - 0.5) * 120, y = (hash(i, k + 160) - 0.5) * 120, r = 1.5 + hash(i, k + 260) * 5;
        g.fillStyle = hash(i, k + 360) > 0.5 ? "rgba(70,90,40,0.18)" : "rgba(200,200,130,0.14)";
        g.beginPath();
        g.arc(x, y, r, 0, Math.PI * 2);
        g.fill();
      }
      if (f.kind === "scrub") {
        for (let k = 0; k < 40; k++) {
          const x = (hash(i, k + 460) - 0.5) * 110, y = (hash(i, k + 560) - 0.5) * 110, r = 1 + hash(i, k + 660) * 2.2;
          g.fillStyle = "rgba(0,0,0,0.25)";
          g.beginPath();
          g.arc(x + 0.6, y + 0.8, r, 0, Math.PI * 2);
          g.fill();
          g.fillStyle = hash(i, k) > 0.5 ? "#566a36" : "#647a3e";
          g.beginPath();
          g.arc(x, y, r, 0, Math.PI * 2);
          g.fill();
        }
      }
    }
    g.restore();
    // Feldrain
    g.beginPath();
    f.pts.forEach((p, k) => (k ? g.lineTo(p.x, p.y) : g.moveTo(p.x, p.y)));
    g.closePath();
    g.strokeStyle = "rgba(110,120,70,0.5)";
    g.lineWidth = 0.8;
    g.stroke();
  });
}

/** weiche Flächen für zellbasiertes Gelände (Wald, Gärten, Sumpf) */
function paintCells(g: CanvasRenderingContext2D, m: GameMap, t: number, fill: (cx: number, cy: number) => string, r = 7.5) {
  for (let cy = 0; cy < m.h; cy++)
    for (let cx = 0; cx < m.w; cx++) {
      if (m.terrain[cy * m.w + cx] !== t) continue;
      const x = (cx + 0.5) * m.cell + (hash(cx, cy) - 0.5) * 3, y = (cy + 0.5) * m.cell + (hash(cy, cx) - 0.5) * 3;
      g.fillStyle = fill(cx, cy);
      g.beginPath();
      g.arc(x, y, r * (0.9 + hash(cx * 3, cy) * 0.3), 0, Math.PI * 2);
      g.fill();
    }
}

function drawRoadsBase(ctx: CanvasRenderingContext2D, m: GameMap) {
  ctx.lineCap = "round";
  ctx.lineJoin = "round";
  for (const r of m.roads) {
    ctx.strokeStyle = "rgba(90,75,50,0.45)";
    ctx.lineWidth = 7.5;
    line(ctx, r);
  }
  for (const r of m.roads) {
    ctx.strokeStyle = "#a8936a";
    ctx.lineWidth = 5.6;
    line(ctx, r);
  }
}

function drawRiverBase(ctx: CanvasRenderingContext2D, m: GameMap) {
  ctx.lineCap = "round";
  ctx.lineJoin = "round";
  ctx.strokeStyle = "rgba(95,90,60,0.55)";
  ctx.lineWidth = 52;
  line(ctx, m.river);
  ctx.strokeStyle = "#4f7186";
  ctx.lineWidth = 42;
  line(ctx, m.river);
  ctx.strokeStyle = "rgba(120,160,180,0.35)";
  ctx.lineWidth = 16;
  line(ctx, m.river);
}

function bakeHedges(g: CanvasRenderingContext2D, m: GameMap) {
  g.lineCap = "round";
  g.lineJoin = "round";
  for (const h of m.hedges) {
    g.strokeStyle = "rgba(0,0,0,0.3)";
    g.lineWidth = 4.2;
    g.save();
    g.translate(1, 1.4);
    line(g, h);
    g.restore();
    g.strokeStyle = "#3e5a2c";
    g.lineWidth = 3.6;
    line(g, h);
  }
}

export interface TerrainLayers {
  base: HTMLCanvasElement;
  /** Höhenlinien, nur in der Lagekarte */
  contours: HTMLCanvasElement;
  /** Baumkronen als Fläche, nur in der Lagekarte */
  forest: HTMLCanvasElement;
  /** Lagekarte fertig zusammengesetzt (1 px/m): Grundbild, Höhenlinien, Wald */
  overview: HTMLCanvasElement;
}

export function renderTerrain(m: GameMap): TerrainLayers {
  const [c, g] = mkCanvas(m.width * BASE, m.height * BASE);
  g.scale(BASE, BASE);
  g.fillStyle = "#8c9a5a";
  g.fillRect(0, 0, m.width, m.height);
  paintFields(g, m);
  paintCells(g, m, T.SCRUB, (x, y) => (hash(x, y) > 0.5 ? "rgba(96,110,62,0.55)" : "rgba(110,118,70,0.5)"));
  paintCells(g, m, T.TOWN, (x, y) => (hash(x, y) > 0.6 ? "#909c5d" : hash(x, y) > 0.3 ? "#949f60" : "#8d985a"), 8);
  // Gemüsegärten in Parzellen
  for (let cy = 0; cy < m.h; cy++)
    for (let cx = 0; cx < m.w; cx++) {
      if (m.terrain[cy * m.w + cx] !== T.TOWN || hash(cx, cy * 7) > 0.22) continue;
      g.save();
      g.translate((cx + 0.5) * m.cell, (cy + 0.5) * m.cell);
      g.rotate(hash(cx, cy) * 0.6);
      g.globalAlpha = 0.7;
      g.fillStyle = hash(cy, cx) > 0.5 ? "#7d6a48" : "#6d7a40";
      g.fillRect(-3.5, -2.5, 7, 5);
      g.globalAlpha = 1;
      g.strokeStyle = "rgba(60,80,30,0.5)";
      g.lineWidth = 0.35;
      for (let k = -2; k <= 2; k += 0.8) {
        g.beginPath();
        g.moveTo(-3.3, k);
        g.lineTo(3.3, k);
        g.stroke();
      }
      g.restore();
    }
  paintCells(g, m, T.FOREST, (x, y) => (hash(x, y) > 0.5 ? "#4d5a34" : "#56603a"), 8.5);
  paintCells(g, m, T.SWAMP, (x, y) => (hash(x, y) > 0.5 ? "#6a7046" : "#5e6a44"), 8);
  // Wasserlachen und Schilf im Sumpf
  for (let cy = 0; cy < m.h; cy++)
    for (let cx = 0; cx < m.w; cx++) {
      if (m.terrain[cy * m.w + cx] !== T.SWAMP) continue;
      const x = (cx + hash(cx, cy * 3)) * m.cell, y = (cy + hash(cx * 5, cy)) * m.cell;
      g.fillStyle = "rgba(70,95,100,0.65)";
      g.beginPath();
      g.ellipse(x, y, 2 + hash(cx, cy) * 3, 1.2 + hash(cy, cx) * 2, hash(cx, cy) * 3, 0, Math.PI * 2);
      g.fill();
      g.strokeStyle = "rgba(150,150,90,0.6)";
      g.lineWidth = 0.25;
      for (let k = 0; k < 6; k++) {
        const rx = (cx + hash(cx, k + cy)) * m.cell, ry = (cy + hash(k + cx, cy)) * m.cell;
        g.beginPath();
        g.moveTo(rx, ry);
        g.lineTo(rx + 0.4, ry - 1.4);
        g.stroke();
      }
    }
  // Unruhe: weiche Flecken
  for (let i = 0; i < 9000; i++) {
    const x = hash(i, 1) * m.width, y = hash(i, 2) * m.height, r = 1 + hash(i, 3) * 6;
    g.fillStyle = hash(i, 4) > 0.5 ? "rgba(40,50,20,0.06)" : "rgba(255,250,210,0.05)";
    g.beginPath();
    g.arc(x, y, r, 0, Math.PI * 2);
    g.fill();
  }
  drawRiverBase(g, m);
  drawRoadsBase(g, m);
  bakeHedges(g, m);

  // Schummerung (Licht aus Nordwesten) und Höhenlinien, 1 px/m
  const [cc, cctx] = mkCanvas(m.width, m.height);
  const cimg = cctx.createImageData(m.width, m.height);
  const [hs, hctx] = mkCanvas(m.width, m.height);
  const himg = hctx.createImageData(m.width, m.height);
  const cd = cimg.data, hd = himg.data;
  for (let y = 0; y < m.height; y++) {
    for (let x = 0; x < m.width; x++) {
      const e = elevAt(m, x, y);
      const ex = elevAt(m, x + 2, y), ey = elevAt(m, x, y + 2);
      // Normale aus dem Gefälle, Sonne von Nordwesten, 40° hoch
      const sx = (e - ex) * 0.5, sy = (e - ey) * 0.5;
      const shade = Math.max(-1, Math.min(1, (sx * 0.7 + sy * 0.7) * 2.2));
      const i = (y * m.width + x) * 4;
      if (shade < 0) {
        hd[i] = 20;
        hd[i + 1] = 25;
        hd[i + 2] = 40;
        hd[i + 3] = -shade * 120;
      } else {
        hd[i] = 255;
        hd[i + 1] = 245;
        hd[i + 2] = 205;
        hd[i + 3] = shade * 70;
      }
      if (Math.floor(e / 4) !== Math.floor(ex / 4) || Math.floor(e / 4) !== Math.floor(ey / 4)) {
        cd[i] = 60;
        cd[i + 1] = 50;
        cd[i + 2] = 30;
        cd[i + 3] = 40;
      }
    }
  }
  hctx.putImageData(himg, 0, 0);
  cctx.putImageData(cimg, 0, 0);
  g.imageSmoothingEnabled = true;
  g.drawImage(hs, 0, 0, m.width, m.height);

  // Waldfläche für die Lagekarte
  const [fc, fg] = mkCanvas(m.width, m.height);
  for (let cy = 0; cy < m.h; cy++)
    for (let cx = 0; cx < m.w; cx++) {
      if (m.terrain[cy * m.w + cx] !== T.FOREST) continue;
      for (let k = 0; k < 3; k++) {
        const x = (cx + hash(cx * 7 + k, cy)) * m.cell, y = (cy + hash(cx, cy * 5 + k)) * m.cell;
        const r = 3 + hash(cx + k, cy) * 3;
        fg.fillStyle = "rgba(20,30,15,0.35)";
        fg.beginPath();
        fg.arc(x + 1.5, y + 1.5, r, 0, Math.PI * 2);
        fg.fill();
        fg.fillStyle = hash(cx * 3 + k, cy * 11) > 0.55 ? "#2f4a2c" : "#4a6a36";
        fg.beginPath();
        fg.arc(x, y, r, 0, Math.PI * 2);
        fg.fill();
      }
    }
  const [ov, og] = mkCanvas(m.width, m.height);
  og.imageSmoothingQuality = "high";
  og.drawImage(c, 0, 0, m.width, m.height);
  og.drawImage(cc, 0, 0);
  og.drawImage(fc, 0, 0);
  return { base: c, contours: cc, forest: fc, overview: ov };
}

// ------------------------------------------------------------------ Bäume

interface Tree {
  x: number;
  y: number;
  r: number;
  v: number;
  conifer: boolean;
}

function treeSprite(conifer: boolean, seed: number): HTMLCanvasElement {
  const [c, g] = mkCanvas(128, 128);
  g.translate(64, 64);
  const R = 58;
  const rnd = (k: number) => hash(seed, k);
  if (conifer) {
    // Kiefer von oben: dunkle Nadelbüschel um die Spitze
    for (let k = 0; k < 26; k++) {
      const a = rnd(k) * Math.PI * 2, d = rnd(k + 40) * R * 0.6, r = R * (0.22 + rnd(k + 80) * 0.22);
      const x = Math.cos(a) * d, y = Math.sin(a) * d;
      const gr = g.createRadialGradient(x - r * 0.3, y - r * 0.3, 0, x, y, r);
      gr.addColorStop(0, "#4e6e44");
      gr.addColorStop(1, "#22361f");
      g.fillStyle = gr;
      g.beginPath();
      for (let j = 0; j < 9; j++) {
        const aa = (j / 9) * Math.PI * 2, rr = j % 2 ? r * 0.65 : r;
        g.lineTo(x + Math.cos(aa) * rr, y + Math.sin(aa) * rr);
      }
      g.fill();
    }
  } else {
    // Laubbaum: Kronenlappen mit Licht von Nordwesten
    const gr0 = g.createRadialGradient(-R * 0.3, -R * 0.3, R * 0.1, 0, 0, R);
    gr0.addColorStop(0, "#5f7d3e");
    gr0.addColorStop(1, "#2f4422");
    g.fillStyle = gr0;
    for (let k = 0; k < 12; k++) {
      const a = (k / 12) * Math.PI * 2 + rnd(k) * 0.4, d = R * 0.55, r = R * (0.38 + rnd(k + 20) * 0.12);
      g.beginPath();
      g.arc(Math.cos(a) * d, Math.sin(a) * d, r, 0, Math.PI * 2);
      g.fill();
    }
    g.beginPath();
    g.arc(0, 0, R * 0.7, 0, Math.PI * 2);
    g.fill();
    for (let k = 0; k < 40; k++) {
      const a = rnd(k + 100) * Math.PI * 2, d = rnd(k + 140) * R * 0.85, r = R * (0.08 + rnd(k + 180) * 0.12);
      const x = Math.cos(a) * d, y = Math.sin(a) * d;
      const lit = -(x + y) / (R * 1.4);
      g.fillStyle = lit > 0.1 ? `rgba(150,180,90,${0.25 + lit * 0.4})` : `rgba(15,25,10,${0.2 - lit * 0.3})`;
      g.beginPath();
      g.arc(x, y, r, 0, Math.PI * 2);
      g.fill();
    }
  }
  return c;
}

// ------------------------------------------------------------------ Häuser

function roofKind(h: House, _i: number): House["roof"] {
  return h.roof;
}

const ROOF: Record<string, [string, string]> = {
  thatch: ["#b09a62", "#8a7646"],
  shingle: ["#7d7468", "#5c554c"],
  tile: ["#a2553e", "#7a3d2c"],
  tin: ["#8d9493", "#6a706f"],
};

function drawHouse(ctx: CanvasRenderingContext2D, h: House, i: number, detail: boolean, px: number, shadow = true, sunA = h.a) {
  const w = h.w, d = h.h;
  ctx.save();
  ctx.translate(h.x, h.y);
  if (h.ruined) {
    drawRuin(ctx, h, i);
    ctx.restore();
    return;
  }
  if (shadow) houseShadow(ctx, h);
  ctx.rotate(h.a);
  const kind = roofKind(h, i);
  const [lit, dark] = ROOF[kind];
  // Welche Dachseite zeigt zur Sonne (Nordwesten)?
  const ny = -Math.cos(sunA) * 0.8 + Math.sin(sunA) * 0.6;
  const [north, south] = ny > 0 ? [lit, dark] : [dark, lit];
  const g1 = ctx.createLinearGradient(0, -d / 2, 0, 0);
  g1.addColorStop(0, north);
  g1.addColorStop(1, north);
  ctx.fillStyle = north;
  ctx.fillRect(-w / 2, -d / 2, w, d / 2);
  ctx.fillStyle = south;
  ctx.fillRect(-w / 2, 0, w, d / 2);
  if (detail) {
    // Dachdeckung
    if (kind === "thatch") {
      ctx.strokeStyle = "rgba(70,55,25,0.35)";
      ctx.lineWidth = 0.12;
      for (let k = 0; k < w * 6; k++) {
        const x = -w / 2 + hash(i, k) * w, y = -d / 2 + hash(k, i) * d;
        const dir = y < 0 ? 1 : -1;
        ctx.beginPath();
        ctx.moveTo(x, y);
        ctx.lineTo(x + (hash(i + k, 5) - 0.5) * 0.3, y + dir * 0.9);
        ctx.stroke();
      }
      ctx.strokeStyle = "rgba(60,48,25,0.5)";
      ctx.lineWidth = 0.6;
      ctx.strokeRect(-w / 2 + 0.3, -d / 2 + 0.3, w - 0.6, d - 0.6);
    } else {
      ctx.strokeStyle = kind === "tile" ? "rgba(60,20,10,0.4)" : "rgba(0,0,0,0.25)";
      ctx.lineWidth = 0.1;
      const step = kind === "tin" ? 0.9 : 0.42;
      if (kind === "tin") {
        for (let x = -w / 2 + step; x < w / 2; x += step) {
          ctx.beginPath();
          ctx.moveTo(x, -d / 2);
          ctx.lineTo(x, d / 2);
          ctx.stroke();
        }
      } else {
        for (let y = -d / 2 + step; y < d / 2; y += step) {
          ctx.beginPath();
          ctx.moveTo(-w / 2, y);
          ctx.lineTo(w / 2, y);
          ctx.stroke();
        }
        for (let y = -d / 2, r = 0; y < d / 2; y += step, r++) {
          for (let x = -w / 2 + (r % 2) * 0.25; x < w / 2; x += 0.5) {
            ctx.beginPath();
            ctx.moveTo(x, y);
            ctx.lineTo(x, y + step);
            ctx.stroke();
          }
        }
      }
    }
    // Schäden: Löcher mit Dachsparren
    const dmg = 1 - h.hp / h.maxHp;
    if (dmg > 0.25) {
      const n = Math.ceil(dmg * 4);
      for (let k = 0; k < n; k++) {
        const x = (hash(i, k + 300) - 0.5) * w * 0.7, y = (hash(i, k + 400) - 0.5) * d * 0.6, r = 0.8 + hash(i, k + 500) * 1.4;
        ctx.fillStyle = "#1e1813";
        ctx.beginPath();
        ctx.ellipse(x, y, r * 1.3, r, hash(i, k) * 3, 0, Math.PI * 2);
        ctx.fill();
        ctx.strokeStyle = "#5a4630";
        ctx.lineWidth = 0.18;
        for (let s = -r; s <= r; s += 0.6) {
          ctx.beginPath();
          ctx.moveTo(x + s, y - r);
          ctx.lineTo(x + s, y + r);
          ctx.stroke();
        }
      }
    }
  }
  // First und Kanten
  ctx.strokeStyle = "rgba(0,0,0,0.55)";
  ctx.lineWidth = detail ? 0.18 : Math.max(0.4, px);
  ctx.strokeRect(-w / 2, -d / 2, w, d);
  ctx.strokeStyle = kind === "thatch" ? "rgba(80,60,30,0.9)" : "rgba(0,0,0,0.5)";
  ctx.lineWidth = detail ? (kind === "thatch" ? 0.5 : 0.25) : Math.max(0.4, px);
  ctx.beginPath();
  ctx.moveTo(-w / 2, 0);
  ctx.lineTo(w / 2, 0);
  ctx.stroke();
  if (h.kind === "house") {
    // Schornstein
    const cx = w * (hash(i, 7) > 0.5 ? 0.15 : -0.15);
    ctx.fillStyle = "rgba(0,0,0,0.35)";
    ctx.fillRect(cx - 0.4 + 0.5, -0.5 + 0.7, 0.9, 0.9);
    ctx.fillStyle = "#8a6a58";
    ctx.fillRect(cx - 0.45, -0.45, 0.9, 0.9);
    ctx.fillStyle = "#2a2522";
    ctx.fillRect(cx - 0.25, -0.25, 0.5, 0.5);
  }
  if (h.kind === "church") {
    // Turm mit Zwiebel- bzw. Pyramidenhelm
    ctx.fillStyle = "rgba(0,0,0,0.35)";
    ctx.fillRect(w / 2 - 0.5 + 3, -3.2 + 4, 6.4, 6.4);
    ctx.fillStyle = "#c9c2b0";
    ctx.fillRect(w / 2 - 0.5, -3.2, 6.4, 6.4);
    const gx = w / 2 + 2.7;
    ctx.fillStyle = "#5c6f6a";
    ctx.beginPath();
    ctx.moveTo(gx, -3);
    ctx.lineTo(gx + 3, 0);
    ctx.lineTo(gx, 3);
    ctx.lineTo(gx - 3, 0);
    ctx.closePath();
    ctx.fill();
    ctx.strokeStyle = "rgba(0,0,0,0.5)";
    ctx.lineWidth = 0.15;
    ctx.stroke();
    ctx.beginPath();
    ctx.moveTo(gx - 3, 0);
    ctx.lineTo(gx + 3, 0);
    ctx.moveTo(gx, -3);
    ctx.lineTo(gx, 3);
    ctx.stroke();
    ctx.fillStyle = "#d8c070";
    ctx.fillRect(gx - 0.15, -0.6, 0.3, 1.2);
    ctx.fillRect(gx - 0.5, -0.15, 1.0, 0.3);
  }
  ctx.restore();
}

/** Schatten nach Südosten, Länge ~ Gebäudehöhe (Ursprung = Hausmitte) */
function houseShadow(ctx: CanvasRenderingContext2D, h: House) {
  ctx.save();
  ctx.translate(2.2, 3);
  ctx.rotate(h.a);
  ctx.fillStyle = "rgba(10,15,20,0.32)";
  ctx.fillRect(-h.w / 2, -h.h / 2, h.w, h.h);
  if (h.kind === "church") ctx.fillRect(h.w / 2 - 0.5, -3.2, 6.4, 6.4);
  ctx.restore();
}

function drawRuin(ctx: CanvasRenderingContext2D, h: House, i: number) {
  ctx.rotate(h.a);
  const w = h.w, d = h.h;
  // Schuttkegel
  ctx.fillStyle = "rgba(0,0,0,0.25)";
  ctx.beginPath();
  for (let k = 0; k < 14; k++) {
    const a = (k / 14) * Math.PI * 2;
    const rx = (w / 2 + 1.5) * (0.8 + hash(i, k) * 0.35), ry = (d / 2 + 1.5) * (0.8 + hash(k, i) * 0.35);
    ctx.lineTo(Math.cos(a) * rx + 0.8, Math.sin(a) * ry + 1);
  }
  ctx.fill();
  ctx.fillStyle = "#6e6253";
  ctx.beginPath();
  for (let k = 0; k < 14; k++) {
    const a = (k / 14) * Math.PI * 2;
    const rx = (w / 2 + 1.2) * (0.8 + hash(i, k) * 0.35), ry = (d / 2 + 1.2) * (0.8 + hash(k, i) * 0.35);
    ctx.lineTo(Math.cos(a) * rx, Math.sin(a) * ry);
  }
  ctx.fill();
  // Mauerreste
  ctx.strokeStyle = "#b4a58c";
  ctx.lineWidth = 0.6;
  ctx.lineCap = "butt";
  const edges: [number, number, number, number][] = [[-w / 2, -d / 2, w / 2, -d / 2], [w / 2, -d / 2, w / 2, d / 2], [w / 2, d / 2, -w / 2, d / 2], [-w / 2, d / 2, -w / 2, -d / 2]];
  edges.forEach(([x0, y0, x1, y1], k) => {
    const a = hash(i, k + 30) * 0.5, b = a + 0.2 + hash(i, k + 40) * 0.5;
    ctx.beginPath();
    ctx.moveTo(x0 + (x1 - x0) * a, y0 + (y1 - y0) * a);
    ctx.lineTo(x0 + (x1 - x0) * Math.min(1, b), y0 + (y1 - y0) * Math.min(1, b));
    ctx.stroke();
  });
  // Ziegel, Balken, Asche
  for (let k = 0; k < 60; k++) {
    const x = (hash(i, k + 100) - 0.5) * (w + 2), y = (hash(i, k + 200) - 0.5) * (d + 2);
    ctx.fillStyle = ["#8a4a34", "#9d8b72", "#4a3f35", "#5c4a3a", "#2a2420"][Math.floor(hash(k, i) * 5)];
    ctx.save();
    ctx.translate(x, y);
    ctx.rotate(hash(i, k) * 3);
    ctx.fillRect(-0.3, -0.15, 0.6, 0.3);
    ctx.restore();
  }
  ctx.strokeStyle = "#2a1f17";
  ctx.lineWidth = 0.3;
  for (let k = 0; k < 6; k++) {
    const x = (hash(i, k + 600) - 0.5) * w, y = (hash(i, k + 700) - 0.5) * d, a = hash(i, k + 800) * 3;
    ctx.beginPath();
    ctx.moveTo(x - Math.cos(a) * 2, y - Math.sin(a) * 2);
    ctx.lineTo(x + Math.cos(a) * 2, y + Math.sin(a) * 2);
    ctx.stroke();
  }
}

// ------------------------------------------------------------------ Renderer

export class Renderer {
  private terrain: TerrainLayers;
  private decals: HTMLCanvasElement;
  private dctx: CanvasRenderingContext2D;
  private ground: CanvasPattern | null = null;
  private clouds: CanvasPattern | null = null;
  private aims = new Map<number, number>();
  private lastDraw = performance.now();
  private fx = new Effects();
  private trees: Tree[] = [];
  private treeGrid = new Map<number, number[]>();
  private treeImg: { d: HTMLCanvasElement[]; c: HTMLCanvasElement[] };
  private treeShadow: HTMLCanvasElement;
  private tracks = new Map<number, { x: number; y: number; h: number }>();
  private lastFireSeen = new Map<number, number>();
  private time = 0;
  /** Kacheln der statischen Nahansicht (Boden, Wege, Fluss, Hecken, Häuser, Baumschatten) */
  private chunks = new Map<string, HTMLCanvasElement>();
  private chunkPx = 0;
  private houseImgs = new Map<number, { c: HTMLCanvasElement; w: number; h: number }>();

  constructor(private canvas: HTMLCanvasElement, private world: World) {
    const m = world.map;
    this.terrain = renderTerrain(m);
    [this.decals, this.dctx] = mkCanvas(m.width * BASE, m.height * BASE);
    this.dctx.scale(BASE, BASE);
    const ctx = canvas.getContext("2d")!;
    this.ground = ctx.createPattern(groundPattern(), "repeat");
    this.clouds = ctx.createPattern(cloudPattern(), "repeat");
    this.treeImg = { d: [0, 1, 2, 3, 4].map((k) => treeSprite(false, k + 1)), c: [0, 1, 2].map((k) => treeSprite(true, k + 11)) };
    this.treeShadow = softShadow();
    this.buildTrees();
    this.fx.onDecal = (k, x, y, r) => this.decal(k, x, y, r);
  }

  // ------------------------------------------------------------ Kacheln

  private chunk(res: number, cx: number, cy: number, allowNew: boolean): HTMLCanvasElement | null {
    const key = `${res}:${cx}:${cy}`;
    const hit = this.chunks.get(key);
    if (hit) {
      this.chunks.delete(key);
      this.chunks.set(key, hit);
      return hit;
    }
    if (!allowNew) return null;
    const c = this.renderChunk(res, cx, cy);
    this.chunks.set(key, c);
    this.chunkPx += c.width * c.height;
    // höchstens rund 40 Megapixel im Speicher halten (älteste zuerst verwerfen)
    while (this.chunkPx > 60e6 && this.chunks.size > 1) {
      const [k0, c0] = this.chunks.entries().next().value as [string, HTMLCanvasElement];
      this.chunks.delete(k0);
      this.chunkPx -= c0.width * c0.height;
    }
    return c;
  }

  private renderChunk(res: number, cx: number, cy: number): HTMLCanvasElement {
    const [c, g] = mkCanvas(CHUNK * res, CHUNK * res);
    const x0 = cx * CHUNK, y0 = cy * CHUNK;
    g.scale(res, res);
    g.translate(-x0, -y0);
    g.imageSmoothingEnabled = true;
    g.imageSmoothingQuality = "high";
    g.drawImage(this.terrain.base, x0 * BASE, y0 * BASE, CHUNK * BASE, CHUNK * BASE, x0, y0, CHUNK, CHUNK);
    const rect = { x0, y0, x1: x0 + CHUNK, y1: y0 + CHUNK };
    if (this.ground) {
      this.ground.setTransform(new DOMMatrix().scale(1 / 24, 1 / 24));
      g.fillStyle = this.ground;
      g.globalAlpha = 0.85;
      g.fillRect(x0, y0, CHUNK, CHUNK);
      g.globalAlpha = 1;
    }
    this.drawWaterAndRoads(g, rect);
    this.drawHedges(g, rect);
    // Baumschatten
    g.globalAlpha = 0.45;
    for (const t of this.treesIn(rect, 12)) g.drawImage(this.treeShadow, t.x - t.r + t.r * 0.7, t.y - t.r + t.r * 0.9, t.r * 2.1, t.r * 2.1);
    g.globalAlpha = 1;
    return c;
  }

  /** Gebäude als Bild (je Schadensstufe), Ursprung = Mitte, unrotiert */
  private houseSprite(h: House, i: number): { c: HTMLCanvasElement; w: number; h: number } {
    const b = houseBucket(h);
    const key = i * 10 + b + 1;
    const hit = this.houseImgs.get(key);
    if (hit) return hit;
    const R = 10;
    const ww = h.w + 14, hh = Math.max(h.h, h.kind === "church" ? 8 : 0) + 6;
    const [c, g] = mkCanvas(ww * R, hh * R);
    g.scale(R, R);
    g.translate(ww / 2 - (h.kind === "church" ? -0 : 0), hh / 2);
    // drawHouse dreht selbst; hier ohne Drehung und ohne Schatten zeichnen
    drawHouse(g, { ...h, x: 0, y: 0, a: 0 }, i, true, 0.1, false, h.a);
    const out = { c, w: ww, h: hh };
    this.houseImgs.set(key, out);
    return out;
  }

  private treesIn(r: { x0: number; y0: number; x1: number; y1: number }, pad: number): Tree[] {
    const bx0 = Math.floor((r.x0 - pad) / 50), bx1 = Math.floor((r.x1 + pad) / 50);
    const by0 = Math.floor((r.y0 - pad) / 50), by1 = Math.floor((r.y1 + pad) / 50);
    const list: Tree[] = [];
    for (let by = by0; by <= by1; by++)
      for (let bx = bx0; bx <= bx1; bx++) {
        const b = this.treeGrid.get(bx + by * 1000);
        if (b) for (const i of b) list.push(this.trees[i]);
      }
    return list;
  }

  get viewer(): Nation | null {
    return this.world.player;
  }

  isShown(u: Unit): boolean {
    const v = this.viewer;
    return !v || u.side === v || u.visible[v];
  }

  /** Klickradius einer Einheit in m */
  hitRadius(u: Unit, zoom: number): number {
    return zoom >= DETAIL_ZOOM ? Math.max(16 / zoom, spriteRadius(u.def.look)) : 16 / zoom;
  }

  // ------------------------------------------------------------ Vorbereitung

  private buildTrees() {
    const m = this.world.map;
    const add = (x: number, y: number, r: number, conifer: boolean, v: number) => {
      const t: Tree = { x, y, r, conifer, v };
      const key = Math.floor(x / 50) + Math.floor(y / 50) * 1000;
      let b = this.treeGrid.get(key);
      if (!b) this.treeGrid.set(key, (b = []));
      b.push(this.trees.length);
      this.trees.push(t);
    };
    for (let cy = 0; cy < m.h; cy++)
      for (let cx = 0; cx < m.w; cx++) {
        const t = m.terrain[cy * m.w + cx];
        if (t === T.FOREST) {
          const conifer = hash(Math.floor(cx / 6), Math.floor(cy / 6)) > 0.45;
          for (let k = 0; k < 3; k++) {
            const x = (cx + hash(cx * 7 + k, cy)) * m.cell, y = (cy + hash(cx, cy * 5 + k)) * m.cell;
            add(x, y, conifer ? 2.6 + hash(cx + k, cy) * 1.4 : 3.2 + hash(cx + k, cy) * 2.2, conifer && hash(k, cx + cy) > 0.15, Math.floor(hash(cx, cy + k) * 5));
          }
        } else if (t === T.TOWN && hash(cx * 3, cy * 7) < 0.35) {
          // Obstbäume in den Gärten
          add((cx + hash(cx, cy)) * m.cell, (cy + hash(cy, cx)) * m.cell, 2.2 + hash(cx, cy * 2) * 1.2, false, Math.floor(hash(cy, cx * 3) * 5));
        }
      }
    // einzelne grosse Bäume in den Hecken
    m.hedges.forEach((h, i) => {
      for (let k = 0; k < h.length - 1; k++) {
        if (hash(i, k) > 0.45) continue;
        const t = hash(k, i);
        add(h[k].x + (h[k + 1].x - h[k].x) * t, h[k].y + (h[k + 1].y - h[k].y) * t, 3.5 + hash(i, k + 9) * 2, false, Math.floor(hash(i, k + 3) * 5));
      }
    });
  }

  private decal(kind: "crater" | "scorch" | "hole", x: number, y: number, r: number) {
    const g = this.dctx;
    if (kind === "crater") {
      const cr = 0.35 + r * 0.045;
      const er = cr * 2.2;
      // Auswurf
      for (let k = 0; k < 14; k++) {
        const a = Math.random() * Math.PI * 2, d = cr + Math.random() * er;
        g.fillStyle = `rgba(${70 + Math.random() * 20},${55 + Math.random() * 15},${38},${0.25 + Math.random() * 0.25})`;
        g.beginPath();
        g.arc(x + Math.cos(a) * d, y + Math.sin(a) * d, 0.3 + Math.random() * cr * 0.4, 0, Math.PI * 2);
        g.fill();
      }
      const gr = g.createRadialGradient(x, y, 0, x, y, er);
      gr.addColorStop(0, "rgba(45,34,24,0.55)");
      gr.addColorStop(0.3, "rgba(65,50,34,0.35)");
      gr.addColorStop(1, "rgba(70,55,40,0)");
      g.fillStyle = gr;
      g.beginPath();
      g.arc(x, y, er, 0, Math.PI * 2);
      g.fill();
      // Rand hell zur Sonne, Mulde dunkel
      g.fillStyle = "rgba(25,18,12,0.85)";
      g.beginPath();
      g.arc(x + cr * 0.1, y + cr * 0.12, cr, 0, Math.PI * 2);
      g.fill();
      g.strokeStyle = "rgba(150,130,95,0.55)";
      g.lineWidth = cr * 0.25;
      g.beginPath();
      g.arc(x, y, cr * 1.05, Math.PI * 0.1, Math.PI * 1.1);
      g.stroke();
    } else if (kind === "scorch") {
      const gr = g.createRadialGradient(x, y, 0, x, y, r * 1.6);
      gr.addColorStop(0, "rgba(10,8,6,0.75)");
      gr.addColorStop(0.6, "rgba(25,20,15,0.35)");
      gr.addColorStop(1, "rgba(30,25,20,0)");
      g.fillStyle = gr;
      g.beginPath();
      g.arc(x, y, r * 1.6, 0, Math.PI * 2);
      g.fill();
    }
  }

  /** Kettenspuren und Radspuren auf den Boden zeichnen */
  private trackMarks(u: Unit) {
    const mob = u.def.mobility;
    if (mob !== "track" && mob !== "wheel" && mob !== "towed") return;
    const last = this.tracks.get(u.id);
    if (!last) {
      this.tracks.set(u.id, { x: u.x, y: u.y, h: u.heading });
      return;
    }
    const d = Math.hypot(u.x - last.x, u.y - last.y);
    if (d < 0.8) return;
    if (d > 8) {
      this.tracks.set(u.id, { x: u.x, y: u.y, h: u.heading });
      return;
    }
    const t = this.world.cellTerrain(u.x, u.y);
    if (t === T.ROAD || t === T.BRIDGE || t === T.RIVER || t === T.FORD) {
      this.tracks.set(u.id, { x: u.x, y: u.y, h: u.heading });
      return;
    }
    const g = this.dctx;
    const wid = mob === "towed" ? 1.6 : (u.def.look.wid ?? 2) * S;
    const tw = mob === "track" ? 0.28 * S : 0.2 * S;
    const off = wid / 2 - tw / 2 - (mob === "track" ? 0.1 : 0.25);
    const soft = t === T.SWAMP ? 0.4 : t === T.OPEN || t === T.SCRUB ? 0.16 : 0.1;
    g.strokeStyle = `rgba(55,42,28,${soft})`;
    g.lineWidth = tw;
    g.lineCap = "butt";
    for (const s of [-1, 1]) {
      const nx = -Math.sin(u.heading) * off * s, ny = Math.cos(u.heading) * off * s;
      const lx = -Math.sin(last.h) * off * s, ly = Math.cos(last.h) * off * s;
      g.beginPath();
      g.moveTo(last.x + lx, last.y + ly);
      g.lineTo(u.x + nx, u.y + ny);
      g.stroke();
    }
    this.tracks.set(u.id, { x: u.x, y: u.y, h: u.heading });
  }

  /** Turm bzw. Geschütz dreht sich weich zum aktuellen Ziel */
  private updateAims(dt: number) {
    const w = this.world;
    for (const u of w.units) {
      let want = u.heading;
      const tid = u.weapons.find((ws) => ws.target >= 0)?.target;
      const t = tid !== undefined ? w.get(tid) : undefined;
      if (t) want = Math.atan2(t.y - u.y, t.x - u.x);
      else if (u.order.type === "fire") want = Math.atan2(u.order.y - u.y, u.order.x - u.x);
      else if (u.order.type === "attack") {
        const a = w.get(u.order.target);
        if (a) want = Math.atan2(a.y - u.y, a.x - u.x);
      }
      const cur = this.aims.get(u.id) ?? u.heading;
      let d = want - cur;
      while (d > Math.PI) d -= 2 * Math.PI;
      while (d < -Math.PI) d += 2 * Math.PI;
      this.aims.set(u.id, cur + Math.max(-2.5 * dt, Math.min(2.5 * dt, d)));
    }
  }

  // ------------------------------------------------------------ Ereignisse

  private consume() {
    const w = this.world, fx = this.fx;
    for (const e of w.events) this.handle(e);
    w.events.length = 0;
    void fx;
  }

  private handle(e: SimEvent) {
    const w = this.world, fx = this.fx, m = w.map;
    switch (e.k) {
      case "shot": {
        const u = w.get(e.id);
        const aim = u ? this.aims.get(u.id) ?? Math.atan2(e.y1 - e.y0, e.x1 - e.x0) : 0;
        const from = u ? muzzlePoint(u.def.look, u.side, u.x, u.y, u.heading, aim) : { x: e.x0, y: e.y0 };
        const dir = Math.atan2(e.y1 - from.y, e.x1 - from.x);
        if (u) this.lastFireSeen.set(u.id, this.time);
        if (e.cls === 5) {
          fx.flame(from.x, from.y, e.x1, e.y1);
          break;
        }
        fx.muzzle(from.x, from.y, dir, e.cls);
        const water = m.terrain[Math.floor(e.y1 / m.cell) * m.w + Math.floor(e.x1 / m.cell)] === T.RIVER;
        fx.tracer(from.x, from.y, e.x1, e.y1, e.cls, e.side, () => {
          if (e.armored && (e.res === "pen" || e.res === "bounce")) {
            fx.armorHit(e.x1, e.y1, dir, e.res === "pen", e.cls >= 2);
            if (e.cls >= 4 && e.res === "pen") fx.explosion(e.x1, e.y1, 6);
          } else if (e.cls >= 4) fx.explosion(e.x1, e.y1, 10, { water });
          else if (e.cls === 3) fx.explosion(e.x1, e.y1, 3, { water });
          else if (e.cls === 2) {
            for (let k = 0; k < 3; k++) fx.bulletHit(e.x1 + (Math.random() - 0.5) * 2, e.y1 + (Math.random() - 0.5) * 2, water);
          } else fx.bulletHit(e.x1, e.y1, water);
        });
        break;
      }
      case "launch": {
        const u = w.get(e.id);
        const dir = Math.atan2(e.ty - e.y, e.tx - e.x);
        const from = u ? muzzlePoint(u.def.look, u.side, u.x, u.y, u.heading, this.aims.get(u.id) ?? dir) : { x: e.x, y: e.y };
        if (u) this.lastFireSeen.set(u.id, this.time);
        fx.muzzle(from.x, from.y, dir, e.cls >= 4 && u?.def.look.kind !== "mortar" ? 4 : 3);
        break;
      }
      case "impact": {
        const water = m.terrain[Math.floor(e.y / m.cell) * m.w + Math.floor(e.x / m.cell)] === T.RIVER;
        fx.explosion(e.x, e.y, e.r, { building: e.building, water });
        break;
      }
      case "kill":
        if (e.armored) fx.vehicleKill(e.x, e.y, (unitById(e.defId).look.len ?? 4) > 4.5);
        break;
      case "burn":
        this.fx.houseFire(e.x, e.y, m.houses[e.house]);
        break;
      case "collapse": {
        const h = m.houses[e.house];
        fx.collapse(e.x, e.y, Math.max(h.w, h.h));
        this.decal("scorch", e.x, e.y, Math.max(h.w, h.h) * 0.45);
        break;
      }
    }
  }

  // ------------------------------------------------------------ Zeichnen

  draw(view: View, ov: Overlay) {
    const now = performance.now();
    const rdt = Math.min(0.1, (now - this.lastDraw) / 1000);
    this.lastDraw = now;
    this.time += rdt;
    this.updateAims(rdt);
    this.consume();
    const w = this.world, m = w.map;
    // Effekte laufen mit der Spielzeit (Pause hält sie an)
    const simDt = w.phase === "battle" ? Math.max(0, w.time - this.fx.time) : 0;
    this.fx.update(Math.min(0.25, simDt));
    if (w.phase !== "battle") this.fx.time = w.time;

    const ctx = this.canvas.getContext("2d")!;
    const W = this.canvas.width, H = this.canvas.height;
    const z = view.zoom;
    const detail = z >= DETAIL_ZOOM;
    const px = 1 / z;
    const vr = { x0: view.x, y0: view.y, x1: view.x + W / z, y1: view.y + H / z };
    const inView = (x: number, y: number, r: number) => x + r > vr.x0 && x - r < vr.x1 && y + r > vr.y0 && y - r < vr.y1;

    ctx.setTransform(1, 0, 0, 1, 0, 0);
    ctx.fillStyle = "#2b2f2a";
    ctx.fillRect(0, 0, W, H);
    ctx.setTransform(z, 0, 0, z, -view.x * z, -view.y * z);
    ctx.imageSmoothingEnabled = true;
    ctx.imageSmoothingQuality = "high";
    if (detail) {
      // statische Nahansicht aus Kacheln; fehlende werden nach und nach erzeugt
      const res = z >= 16 ? 24 : z >= 8 ? 12 : 6;
      const cx0 = Math.max(0, Math.floor(vr.x0 / CHUNK)), cx1 = Math.min(Math.ceil(m.width / CHUNK) - 1, Math.floor(vr.x1 / CHUNK));
      const cy0 = Math.max(0, Math.floor(vr.y0 / CHUNK)), cy1 = Math.min(Math.ceil(m.height / CHUNK) - 1, Math.floor(vr.y1 / CHUNK));
      let budget = 3;
      const missing: [number, number][] = [];
      for (let cy = cy0; cy <= cy1; cy++)
        for (let cx = cx0; cx <= cx1; cx++) {
          let c = this.chunk(res, cx, cy, false);
          if (!c && budget > 0) {
            budget--;
            c = this.chunk(res, cx, cy, true);
          }
          if (c) ctx.drawImage(c, cx * CHUNK, cy * CHUNK, CHUNK, CHUNK);
          else missing.push([cx, cy]);
        }
      for (const [cx, cy] of missing) {
        // Ersatz: andere Auflösung oder Grundbild
        const alt = [24, 12, 6].map((r) => (r === res ? null : this.chunk(r, cx, cy, false))).find((c) => c) ?? null;
        if (alt) ctx.drawImage(alt, cx * CHUNK, cy * CHUNK, CHUNK, CHUNK);
        else ctx.drawImage(this.terrain.base, cx * CHUNK * BASE, cy * CHUNK * BASE, CHUNK * BASE, CHUNK * BASE, cx * CHUNK, cy * CHUNK, CHUNK, CHUNK);
      }
    } else ctx.drawImage(this.terrain.overview, 0, 0);
    {
      // nur den sichtbaren Ausschnitt der Bodenspuren zeichnen
      const sx = Math.max(0, Math.floor(vr.x0)), sy = Math.max(0, Math.floor(vr.y0));
      const sw = Math.min(m.width, Math.ceil(vr.x1) + 1) - sx, sh = Math.min(m.height, Math.ceil(vr.y1) + 1) - sy;
      if (sw > 0 && sh > 0) ctx.drawImage(this.decals, sx * BASE, sy * BASE, sw * BASE, sh * BASE, sx, sy, sw, sh);
    }

    // Lichtschein von Bränden auf dem Boden
    if (detail) this.fx.drawGroundLight(ctx, vr);

    if (!detail)
      m.houses.forEach((h, i) => {
        if (inView(h.x, h.y, 30)) drawHouse(ctx, h, i, false, px);
      });
    else
      m.houses.forEach((h, i) => {
        if (!inView(h.x, h.y, 30)) return;
        if (!h.ruined) {
          ctx.save();
          ctx.translate(h.x, h.y);
          houseShadow(ctx, h);
          ctx.restore();
        }
        const sp = this.houseSprite(h, i);
        ctx.save();
        ctx.translate(h.x, h.y);
        ctx.rotate(h.a);
        ctx.drawImage(sp.c, -sp.w / 2, -sp.h / 2, sp.w, sp.h);
        ctx.restore();
      });

    if (w.phase === "setup") {
      for (const side of ["DE", "PL"] as Nation[]) {
        const dz = m.deploy[side];
        ctx.fillStyle = side === w.player ? "rgba(255,255,255,0.13)" : "rgba(160,40,40,0.08)";
        ctx.fillRect(dz.x0, 0, dz.x1 - dz.x0, m.height);
        ctx.strokeStyle = side === w.player ? "rgba(255,255,255,0.6)" : "rgba(160,40,40,0.4)";
        ctx.lineWidth = 2 * px;
        ctx.setLineDash([10 * px, 6 * px]);
        ctx.strokeRect(dz.x0, 0, dz.x1 - dz.x0, m.height);
        ctx.setLineDash([]);
      }
    }

    if (w.player) {
      for (const e of m.entries[w.player]) {
        ctx.fillStyle = "rgba(255,255,255,0.7)";
        ctx.beginPath();
        const s = 9 * px, dir = w.player === "DE" ? 1 : -1;
        ctx.moveTo(e.x + dir * s, e.y);
        ctx.lineTo(e.x - dir * s, e.y - s);
        ctx.lineTo(e.x - dir * s, e.y + s);
        ctx.fill();
      }
    }

    for (const zn of m.zones) {
      const col = zn.owner ? NATION_COLOR[zn.owner] : "#dddddd";
      ctx.fillStyle = col + (detail ? "0c" : "22");
      ctx.beginPath();
      ctx.arc(zn.x, zn.y, zn.r, 0, Math.PI * 2);
      ctx.fill();
      ctx.strokeStyle = "rgba(0,0,0,0.45)";
      ctx.lineWidth = 5 * px;
      ctx.stroke();
      ctx.strokeStyle = col;
      ctx.lineWidth = 3 * px;
      ctx.setLineDash([14 * px, 8 * px]);
      ctx.stroke();
      ctx.setLineDash([]);
      ctx.font = `bold ${18 * px}px system-ui, sans-serif`;
      ctx.textAlign = "center";
      ctx.lineWidth = 4 * px;
      ctx.strokeStyle = "rgba(0,0,0,0.6)";
      const label = `${zn.id} · ${zn.name}`;
      ctx.strokeText(label, zn.x, zn.y - zn.r - 8 * px);
      ctx.fillStyle = col;
      ctx.fillText(label, zn.x, zn.y - zn.r - 8 * px);
    }

    // Wracks
    for (const wr of w.wrecks) {
      if (!inView(wr.x, wr.y, 20)) continue;
      const def = unitById(wr.defId);
      if (detail) {
        const pop = hash(Math.round(wr.x * 7), Math.round(wr.y * 3)) < 0.3;
        const off = pop ? { dx: Math.cos(wr.aim * 3) * 3.5, dy: Math.sin(wr.aim * 3) * 3.5, a: wr.aim * 2 } : null;
        drawSprite(ctx, { look: def.look, side: def.nation, id: Math.round(wr.x * 7 + wr.y), x: wr.x, y: wr.y, heading: wr.heading, aim: wr.aim, men: 0, moving: false, firing: false, prone: false, time: w.time, wreck: true, turretOff: off });
      } else {
        ctx.fillStyle = "rgba(30,25,20,0.85)";
        ctx.beginPath();
        ctx.arc(wr.x, wr.y, Math.max(4, 5 * px), 0, Math.PI * 2);
        ctx.fill();
      }
    }

    for (const id of ov.selected) {
      const u = w.get(id);
      if (!u) continue;
      if (u.path.length) {
        ctx.strokeStyle = u.order.type === "attack" ? "rgba(255,120,90,0.8)" : "rgba(255,255,255,0.75)";
        ctx.lineWidth = 2 * px;
        ctx.setLineDash([8 * px, 6 * px]);
        ctx.beginPath();
        ctx.moveTo(u.x, u.y);
        for (const p of u.path) ctx.lineTo(p.x, p.y);
        ctx.stroke();
        ctx.setLineDash([]);
      }
      if (u.order.type === "fire") {
        ctx.strokeStyle = "rgba(255,90,60,0.9)";
        ctx.lineWidth = 2 * px;
        ctx.beginPath();
        ctx.arc(u.order.x, u.order.y, 25, 0, Math.PI * 2);
        ctx.moveTo(u.order.x - 35, u.order.y);
        ctx.lineTo(u.order.x + 35, u.order.y);
        ctx.moveTo(u.order.x, u.order.y - 35);
        ctx.lineTo(u.order.x, u.order.y + 35);
        ctx.stroke();
      }
      if (ov.showRanges || ov.selected.size === 1) {
        for (const wp of u.def.weapons) {
          ctx.strokeStyle = wp.indirect ? "rgba(255,140,60,0.45)" : "rgba(255,230,120,0.45)";
          ctx.lineWidth = 1.5 * px;
          ctx.beginPath();
          ctx.arc(u.x, u.y, wp.range, 0, Math.PI * 2);
          ctx.stroke();
        }
      }
    }

    const v = this.viewer;
    if (v) {
      for (const u of w.units) {
        if (u.side === v || u.visible[v]) continue;
        const ls = u.lastSeen[v];
        if (!ls || w.time - ls.t > 20) continue;
        this.drawSymbol(ctx, u, ls.x, ls.y, px, 0.35, false, z, detail ? 0.6 : 1);
      }
    }

    if (detail) {
      this.fx.drawLow(ctx, vr);
      for (const u of w.units) {
        if (w.phase === "battle") this.trackMarks(u);
        if (!this.isShown(u) || !inView(u.x, u.y, 30)) continue;
        if (ov.selected.has(u.id)) {
          const r = Math.max(spriteRadius(u.def.look) * 1.05, 9 * px);
          ctx.strokeStyle = "rgba(255,255,255,0.85)";
          ctx.lineWidth = 1.6 * px;
          ctx.beginPath();
          ctx.ellipse(u.x, u.y, r, r * 0.9, 0, 0, Math.PI * 2);
          ctx.stroke();
        }
        const firing = (this.lastFireSeen.get(u.id) ?? -9) > this.time - 0.09;
        // Infantrie im Haus: wie bei CoH unsichtbar, dafür Besatzungszeichen am Gebäude
        if (!u.armored && u.def.mobility === "foot" && w.houseAt(u.x, u.y) >= 0) {
          this.garrisonMark(ctx, u, px, firing);
          continue;
        }
        drawSprite(ctx, {
          look: u.def.look, side: u.side, id: u.id, x: u.x, y: u.y, heading: u.heading,
          aim: this.aims.get(u.id) ?? u.heading, men: Math.max(1, u.strength), moving: u.moving,
          firing, prone: u.state !== "ok" || !u.moving, time: w.time,
        });
        if (w.phase === "battle") {
          if (u.armored && u.ratio < 0.5) this.fx.damageSmoke(u.x, u.y, (0.5 - u.ratio) * 0.8);
          if (u.moving && (u.def.mobility === "track" || u.def.mobility === "wheel")) {
            const t = w.cellTerrain(u.x, u.y);
            const dusty = t === T.ROAD ? 0.35 : t === T.OPEN || t === T.SCRUB ? 0.22 : 0.05;
            this.fx.dust(u.x - Math.cos(u.heading) * 3, u.y - Math.sin(u.heading) * 3, dusty);
          }
        }
      }
    } else {
      for (const u of w.units) {
        if (!this.isShown(u)) continue;
        this.drawSymbol(ctx, u, u.x, u.y, px, 1, ov.selected.has(u.id), z, 1);
      }
    }

    if (detail) {
      this.drawTrees(ctx, vr, z);
      this.fx.drawHigh(ctx, vr, px);
      for (const u of w.units) {
        if (!this.isShown(u) || !inView(u.x, u.y, 40)) continue;
        this.drawSymbol(ctx, u, u.x, u.y - Math.max(spriteRadius(u.def.look), 6 * px) - 14 * px, px, 1, false, z, z > 12 ? 0.42 : 0.5);
      }
    } else {
      // Mündungsfeuer und Einschläge auch in der Lagekarte sichtbar
      this.fx.drawHigh(ctx, vr, px);
    }

    // Deckungsanzeige wie bei CoH: grün = schwere, gelb = leichte, rot = keine bzw. ungünstige Deckung
    if (detail && ov.hoverWorld && w.phase === "battle" && !ov.fireMode) {
      const inf = [...ov.selected].map((id) => w.get(id)).filter((u): u is Unit => !!u && !u.armored);
      if (inf.length) {
        const p = ov.hoverWorld;
        const fake = { x: p.x, y: p.y, armored: false } as Unit;
        const c = w.coverFor(null, fake);
        const house = w.houseAt(p.x, p.y);
        const col = c.hit <= 0.6 ? "#5fd35a" : c.hit <= 0.86 ? "#f0d040" : c.hit > 1.02 || c.supp > 1.02 ? "#e04a3a" : null;
        if (col) this.coverMark(ctx, p.x, p.y, col, px, house >= 0);
      }
    }

    if (ov.placing && ov.hoverWorld && w.player) {
      const ok = w.inDeployZone(w.player, ov.hoverWorld.x, ov.hoverWorld.y);
      ctx.strokeStyle = ok ? "rgba(255,255,255,0.9)" : "rgba(255,60,60,0.9)";
      ctx.lineWidth = 2 * px;
      ctx.beginPath();
      ctx.arc(ov.hoverWorld.x, ov.hoverWorld.y, 14 * px, 0, Math.PI * 2);
      ctx.stroke();
    }
    if (ov.fireMode && ov.hoverWorld) {
      ctx.strokeStyle = "rgba(255,80,50,0.9)";
      ctx.lineWidth = 2 * px;
      ctx.beginPath();
      ctx.arc(ov.hoverWorld.x, ov.hoverWorld.y, 25, 0, Math.PI * 2);
      ctx.stroke();
    }

    // Wolkenschatten ziehen mit dem Wind
    if (this.clouds) {
      this.clouds.setTransform(new DOMMatrix().translate(w.time * 1.5, -w.time * 0.6).scale(2.5, 2.5));
      ctx.fillStyle = this.clouds;
      ctx.globalCompositeOperation = "multiply";
      ctx.fillRect(vr.x0, vr.y0, vr.x1 - vr.x0, vr.y1 - vr.y0);
      ctx.globalCompositeOperation = "source-over";
    }

    ctx.setTransform(1, 0, 0, 1, 0, 0);
    // Randabdunklung
    const vg = ctx.createRadialGradient(W / 2, H / 2, Math.min(W, H) * 0.45, W / 2, H / 2, Math.max(W, H) * 0.75);
    vg.addColorStop(0, "rgba(0,0,0,0)");
    vg.addColorStop(1, "rgba(0,0,0,0.35)");
    ctx.fillStyle = vg;
    ctx.fillRect(0, 0, W, H);
    if (ov.box) {
      const { x0, y0, x1, y1 } = ov.box;
      ctx.strokeStyle = "rgba(255,255,255,0.9)";
      ctx.fillStyle = "rgba(255,255,255,0.08)";
      ctx.lineWidth = 1;
      ctx.fillRect(Math.min(x0, x1), Math.min(y0, y1), Math.abs(x1 - x0), Math.abs(y1 - y0));
      ctx.strokeRect(Math.min(x0, x1), Math.min(y0, y1), Math.abs(x1 - x0), Math.abs(y1 - y0));
    }
  }

  private coverMark(ctx: CanvasRenderingContext2D, x: number, y: number, col: string, px: number, house: boolean) {
    const r = 9 * px;
    ctx.save();
    ctx.translate(x, y - 16 * px);
    ctx.fillStyle = "rgba(0,0,0,0.6)";
    ctx.strokeStyle = col;
    ctx.lineWidth = 2 * px;
    ctx.beginPath();
    // Schild
    ctx.moveTo(0, -r);
    ctx.lineTo(r, -r * 0.6);
    ctx.lineTo(r * 0.8, r * 0.4);
    ctx.lineTo(0, r);
    ctx.lineTo(-r * 0.8, r * 0.4);
    ctx.lineTo(-r, -r * 0.6);
    ctx.closePath();
    ctx.fill();
    ctx.stroke();
    ctx.fillStyle = col;
    ctx.font = `bold ${10 * px}px system-ui, sans-serif`;
    ctx.textAlign = "center";
    ctx.fillText(house ? "⌂" : col === "#e04a3a" ? "!" : "", 0, r * 0.35);
    ctx.restore();
  }

  private garrisonMark(ctx: CanvasRenderingContext2D, u: Unit, px: number, firing: boolean) {
    const h = this.world.map.houses[this.world.houseAt(u.x, u.y)];
    // Mündungsfeuer aus den Fenstern
    if (firing) {
      ctx.save();
      ctx.globalCompositeOperation = "lighter";
      for (let k = 0; k < 2; k++) {
        const a = h.a + (Math.random() < 0.5 ? 0 : Math.PI) + Math.PI / 2;
        const x = h.x + Math.cos(a) * h.h * 0.5 + Math.cos(h.a) * (Math.random() - 0.5) * h.w * 0.8;
        const y = h.y + Math.sin(a) * h.h * 0.5 + Math.sin(h.a) * (Math.random() - 0.5) * h.w * 0.8;
        const g = ctx.createRadialGradient(x, y, 0, x, y, 1.2);
        g.addColorStop(0, "rgba(255,240,190,1)");
        g.addColorStop(1, "rgba(255,150,40,0)");
        ctx.fillStyle = g;
        ctx.fillRect(x - 1.2, y - 1.2, 2.4, 2.4);
      }
      ctx.restore();
    }
    const s = 11 * px;
    const x = h.x, y = h.y;
    ctx.fillStyle = NATION_COLOR[u.side];
    ctx.strokeStyle = "rgba(0,0,0,0.75)";
    ctx.lineWidth = 1.5 * px;
    ctx.beginPath();
    ctx.moveTo(x - s, y + s * 0.6);
    ctx.lineTo(x - s, y - s * 0.2);
    ctx.lineTo(x, y - s);
    ctx.lineTo(x + s, y - s * 0.2);
    ctx.lineTo(x + s, y + s * 0.6);
    ctx.closePath();
    ctx.fill();
    ctx.stroke();
    ctx.fillStyle = "#111";
    ctx.font = `bold ${10 * px}px system-ui, sans-serif`;
    ctx.textAlign = "center";
    ctx.fillText(String(Math.max(1, Math.ceil(u.strength))), x, y + s * 0.4);
  }

  private drawWaterAndRoads(ctx: CanvasRenderingContext2D, vr: { x0: number; y0: number; x1: number; y1: number }) {
    const m = this.world.map;
    ctx.save();
    ctx.beginPath();
    ctx.rect(vr.x0 - 60, vr.y0 - 60, vr.x1 - vr.x0 + 120, vr.y1 - vr.y0 + 120);
    ctx.clip();
    ctx.lineCap = "round";
    ctx.lineJoin = "round";
    // Fluss: Ufer, Wasser, Strömungslinien
    ctx.strokeStyle = "#6d6648";
    ctx.lineWidth = 48;
    line(ctx, m.river);
    ctx.strokeStyle = "#3f6377";
    ctx.lineWidth = 42;
    line(ctx, m.river);
    ctx.strokeStyle = "#4b7489";
    ctx.lineWidth = 30;
    line(ctx, m.river);
    // Strömung: feine, unregelmässige Lichtreflexe
    ctx.lineDashOffset = 0;
    ctx.lineWidth = 0.25;
    for (let k = 0; k < 7; k++) {
      const off = (k - 3) * 4.5 + Math.sin(k * 2.3) * 1.5;
      ctx.setLineDash([2 + (k % 3) * 2, 9 + (k % 4) * 5]);
      ctx.strokeStyle = `rgba(200,225,235,${0.08 + (k % 3) * 0.04})`;
      ctx.save();
      ctx.translate(off * 0.35, off);
      line(ctx, m.river);
      ctx.restore();
    }
    ctx.setLineDash([]);
    // Uferkante mit Schilf
    for (const s of [-1, 1]) {
      ctx.save();
      ctx.translate(s * 20.2, 0);
      ctx.strokeStyle = "rgba(60,70,45,0.6)";
      ctx.lineWidth = 1.6;
      line(ctx, m.river);
      ctx.restore();
    }
    const rv = m.river;
    for (let i = 0; i < rv.length - 1; i++) {
      const a = rv[i], b = rv[i + 1];
      if (Math.max(a.y, b.y) < vr.y0 - 30 || Math.min(a.y, b.y) > vr.y1 + 30) continue;
      const len = Math.hypot(b.x - a.x, b.y - a.y);
      for (let d = 0; d < len; d += 0.8) {
        const t = d / len;
        for (const sd of [-1, 1]) {
          const hh = hash(i * 97 + Math.round(d * 10), sd + 5);
          if (hh > 0.55) continue;
          const x = a.x + (b.x - a.x) * t + sd * (20 + hh * 2.5), y = a.y + (b.y - a.y) * t;
          ctx.strokeStyle = hh > 0.3 ? "rgba(140,140,80,0.8)" : "rgba(95,110,60,0.8)";
          ctx.lineWidth = 0.18;
          ctx.beginPath();
          ctx.moveTo(x, y);
          ctx.lineTo(x + sd * (0.3 + hh), y - 0.8 - hh * 1.2);
          ctx.stroke();
        }
      }
    }
    // Feldwege: Erde mit Fahrspuren und Grasnarbe in der Mitte
    for (const r of m.roads) {
      ctx.strokeStyle = "rgba(80,65,42,0.5)";
      ctx.lineWidth = 6.4;
      line(ctx, r);
    }
    for (const r of m.roads) {
      ctx.strokeStyle = "#a89170";
      ctx.lineWidth = 5.2;
      line(ctx, r);
    }
    for (const r of m.roads) {
      for (const off of [-1.3, 1.3]) {
        ctx.strokeStyle = "rgba(110,90,62,0.55)";
        ctx.lineWidth = 0.7;
        ctx.save();
        ctx.translate(off * 0.2, off);
        line(ctx, r);
        ctx.restore();
      }
      ctx.strokeStyle = "rgba(130,140,80,0.35)";
      ctx.lineWidth = 0.8;
      line(ctx, r);
    }
    // Brücken und Furt
    const x0 = Math.max(0, Math.floor(vr.x0 / m.cell) - 2), x1 = Math.min(m.w, Math.ceil(vr.x1 / m.cell) + 2);
    const y0 = Math.max(0, Math.floor(vr.y0 / m.cell) - 2), y1 = Math.min(m.h, Math.ceil(vr.y1 / m.cell) + 2);
    for (let cy = y0; cy < y1; cy++)
      for (let cx = x0; cx < x1; cx++) {
        const t = m.terrain[cy * m.w + cx];
        const x = cx * m.cell, y = cy * m.cell;
        if (t === T.BRIDGE) {
          ctx.fillStyle = "rgba(0,0,0,0.35)";
          ctx.fillRect(x + 1, y + 2.5, m.cell + 0.2, m.cell - 3);
          ctx.fillStyle = "#6b5236";
          ctx.fillRect(x - 0.1, y + 1.5, m.cell + 0.2, m.cell - 3);
          ctx.fillStyle = "#8a6a46";
          for (let k = 0; k < m.cell; k += 0.7) ctx.fillRect(x + k, y + 1.8, 0.55, m.cell - 3.6);
          ctx.fillStyle = "#3f3122";
          ctx.fillRect(x - 0.1, y + 1.2, m.cell + 0.2, 0.5);
          ctx.fillRect(x - 0.1, y + m.cell - 1.7, m.cell + 0.2, 0.5);
        } else if (t === T.FORD) {
          ctx.fillStyle = "rgba(196,180,140,0.7)";
          ctx.fillRect(x - 1, y + 1, m.cell + 2, m.cell - 2);
          ctx.fillStyle = "rgba(75,116,137,0.4)";
          for (let k = 0; k < 4; k++) ctx.fillRect(x, y + 2 + k * 2, m.cell, 0.5);
        }
      }
    ctx.restore();
  }

  private drawHedges(ctx: CanvasRenderingContext2D, vr: { x0: number; y0: number; x1: number; y1: number }) {
    const m = this.world.map;
    ctx.lineCap = "round";
    ctx.lineJoin = "round";
    const visible = m.hedges.filter((h) => h.some((p) => p.x > vr.x0 - 20 && p.x < vr.x1 + 20 && p.y > vr.y0 - 20 && p.y < vr.y1 + 20));
    // Erdwall und Schatten
    for (const h of visible) {
      ctx.save();
      ctx.translate(1.2, 1.6);
      ctx.strokeStyle = "rgba(15,20,10,0.35)";
      ctx.lineWidth = 4.2;
      line(ctx, h);
      ctx.restore();
      ctx.strokeStyle = "#6b5e40";
      ctx.lineWidth = 4.4;
      line(ctx, h);
    }
    // Büsche
    visible.forEach((h, hi) => {
      for (let k = 0; k < h.length - 1; k++) {
        const a = h[k], b = h[k + 1];
        const len = Math.hypot(b.x - a.x, b.y - a.y);
        for (let d = 0; d < len; d += 0.55) {
          const t = d / len;
          const sx = Math.round(a.x * 3 + d * 7), sy = Math.round(a.y * 3 + hi);
          const x = a.x + (b.x - a.x) * t + (hash(sx, sy) - 0.5) * 1.8, y = a.y + (b.y - a.y) * t + (hash(sy, sx) - 0.5) * 1.8;
          const r = 0.6 + hash(sx, sy + 1) ** 2 * 1.6;
          const k = hash(sx + 1, sy);
          ctx.fillStyle = k > 0.66 ? "#34502a" : k > 0.33 ? "#40602e" : "#4d6a34";
          ctx.beginPath();
          ctx.ellipse(x, y, r, r * (0.75 + hash(sy, sx + 2) * 0.3), k * 3, 0, Math.PI * 2);
          ctx.fill();
          if (k > 0.4) {
            ctx.fillStyle = "rgba(160,185,95,0.3)";
            ctx.beginPath();
            ctx.arc(x - r * 0.35, y - r * 0.4, r * 0.4, 0, Math.PI * 2);
            ctx.fill();
          }
        }
      }
    });
  }

  private drawTrees(ctx: CanvasRenderingContext2D, vr: { x0: number; y0: number; x1: number; y1: number }, z: number) {
    const list = this.treesIn(vr, 8);
    // Kronen leicht durchsichtig, damit Einheiten darunter erkennbar bleiben (wie CoH)
    ctx.globalAlpha = z > 6 ? 0.72 : 0.82;
    const sway = Math.sin(this.time * 0.8) * 0.02;
    for (const t of list) {
      const im = t.conifer ? this.treeImg.c[t.v % 3] : this.treeImg.d[t.v % 5];
      ctx.save();
      ctx.translate(t.x, t.y);
      ctx.rotate(sway + t.v);
      ctx.drawImage(im, -t.r, -t.r, t.r * 2, t.r * 2);
      ctx.restore();
    }
    ctx.globalAlpha = 1;
  }

  private drawSymbol(ctx: CanvasRenderingContext2D, u: Unit, x: number, y: number, px: number, alpha: number, selected: boolean, zoom: number, size: number) {
    const friend = !this.viewer ? u.side === "DE" : u.side === this.viewer;
    const sym = symbolFor(u.def, friend);
    const scale = size * Math.min(1.25, Math.max(0.7, 0.75 + Math.min(zoom, 1.5) * 0.35));
    const sw = (sym.width / 2) * scale * px, sh = (sym.height / 2) * scale * px;
    ctx.globalAlpha = alpha;
    if (selected) {
      ctx.strokeStyle = "rgba(255,255,255,0.85)";
      ctx.lineWidth = 1.5 * px;
      ctx.beginPath();
      ctx.arc(x, y, Math.max(sw, sh) * 0.6, 0, Math.PI * 2);
      ctx.stroke();
    }
    if (u.armored && alpha === 1 && size === 1) {
      ctx.strokeStyle = "rgba(0,0,0,0.7)";
      ctx.lineWidth = 2.5 * px;
      ctx.beginPath();
      ctx.moveTo(x, y);
      ctx.lineTo(x + Math.cos(u.heading) * 22 * px, y + Math.sin(u.heading) * 22 * px);
      ctx.stroke();
    }
    ctx.drawImage(sym, x - sw / 2, y - sh / 2, sw, sh);
    ctx.globalAlpha = 1;
    if (alpha < 1) return;

    const bw = (size < 1 ? 20 : 26) * px, bh = (size < 1 ? 2.5 : 3) * px, by = y + sh / 2 + 2 * px;
    ctx.fillStyle = "rgba(0,0,0,0.6)";
    ctx.fillRect(x - bw / 2 - px, by - px, bw + 2 * px, bh * 2 + 3 * px);
    const r = Math.max(0, u.ratio);
    ctx.fillStyle = r > 0.6 ? "#7ccf5a" : r > 0.3 ? "#e3c344" : "#e05a3a";
    ctx.fillRect(x - bw / 2, by, bw * r, bh);
    ctx.fillStyle = u.state === "routed" ? "#ff3b2f" : u.state === "pinned" ? "#ff9b2f" : "#f0d890";
    ctx.fillRect(x - bw / 2, by + bh + px, (bw * Math.min(100, u.supp)) / 100, bh);

    const hullDown = u.armored && this.world.time - u.hullDownAt < 3;
    if ((zoom > 0.55 && size === 1) || selected || (size < 1 && (u.state !== "ok" || hullDown || u.retreating || u.vet > 0))) {
      ctx.font = `${11 * px}px system-ui, sans-serif`;
      ctx.textAlign = "center";
      ctx.lineWidth = 3 * px;
      ctx.strokeStyle = "rgba(0,0,0,0.65)";
      let label = u.retreating ? `${u.def.short} – zieht sich zurück` : u.state === "routed" ? `${u.def.short} – flieht` : u.state === "pinned" ? `${u.def.short} – niedergehalten` : u.def.short;
      if (u.vet) label = "★".repeat(u.vet) + " " + label;
      if (hullDown) label += " – Rumpf in Deckung";
      ctx.strokeText(label, x, by + bh * 2 + 13 * px);
      ctx.fillStyle = u.state === "ok" ? "#fff" : "#ffb070";
      ctx.fillText(label, x, by + bh * 2 + 13 * px);
    }
    if (u.setupLeft > 0 && !u.moving && u.def.setup > 0) {
      ctx.fillStyle = "rgba(255,255,255,0.85)";
      ctx.font = `${10 * px}px system-ui, sans-serif`;
      ctx.fillText(`in Stellung ${Math.ceil(u.setupLeft)} s`, x, y - sh / 2 - 4 * px);
    }
  }
}

/** Bodenstruktur für die Nahansicht: Grashalme, Erdkrumen, Steinchen; 512 px = 21 m */
function groundPattern(): HTMLCanvasElement {
  const [c, g] = mkCanvas(512, 512);
  for (let i = 0; i < 3500; i++) {
    const x = hash(i, 1) * 512, y = hash(i, 2) * 512, r = 0.8 + hash(i, 3) * 3;
    g.fillStyle = hash(i, 4) > 0.5 ? "rgba(40,50,20,0.14)" : "rgba(255,250,210,0.1)";
    g.beginPath();
    g.arc(x, y, r, 0, Math.PI * 2);
    g.fill();
  }
  for (let i = 0; i < 2200; i++) {
    const x = hash(i, 5) * 512, y = hash(i, 6) * 512, l = 3 + hash(i, 7) * 6, a = -1.2 + hash(i, 8) * 0.8;
    g.strokeStyle = hash(i, 9) > 0.5 ? "rgba(60,75,30,0.22)" : "rgba(220,210,150,0.16)";
    g.lineWidth = 0.9;
    g.beginPath();
    g.moveTo(x, y);
    g.lineTo(x + Math.cos(a) * l, y + Math.sin(a) * l);
    g.stroke();
  }
  for (let i = 0; i < 160; i++) {
    const x = hash(i, 10) * 512, y = hash(i, 11) * 512, r = 1 + hash(i, 12) * 1.8;
    g.fillStyle = "rgba(0,0,0,0.18)";
    g.beginPath();
    g.arc(x + 0.8, y + 1, r, 0, Math.PI * 2);
    g.fill();
    g.fillStyle = "rgba(170,160,140,0.5)";
    g.beginPath();
    g.arc(x, y, r, 0, Math.PI * 2);
    g.fill();
  }
  return c;
}

/** Weiche Wolkenschatten, kachelbar */
function cloudPattern(): HTMLCanvasElement {
  const [c, g] = mkCanvas(256, 256);
  g.fillStyle = "#fff";
  g.fillRect(0, 0, 256, 256);
  for (let i = 0; i < 18; i++) {
    const x = hash(i, 21) * 256, y = hash(i, 22) * 256, r = 25 + hash(i, 23) * 50;
    for (const dx of [-256, 0, 256])
      for (const dy of [-256, 0, 256]) {
        const gr = g.createRadialGradient(x + dx, y + dy, 0, x + dx, y + dy, r);
        gr.addColorStop(0, "rgba(150,155,170,0.22)");
        gr.addColorStop(1, "rgba(150,155,170,0)");
        g.fillStyle = gr;
        g.fillRect(x + dx - r, y + dy - r, r * 2, r * 2);
      }
  }
  return c;
}

function softShadow(): HTMLCanvasElement {
  const [c, g] = mkCanvas(64, 64);
  const gr = g.createRadialGradient(32, 32, 4, 32, 32, 32);
  gr.addColorStop(0, "rgba(10,15,8,0.8)");
  gr.addColorStop(0.7, "rgba(10,15,8,0.5)");
  gr.addColorStop(1, "rgba(10,15,8,0)");
  g.fillStyle = gr;
  g.fillRect(0, 0, 64, 64);
  return c;
}
