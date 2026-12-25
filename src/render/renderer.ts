// Zeichnet Karte, Einheiten und Effekte auf ein Canvas.
//
// Zwei Ansichten, je nach Zoom (wie Steel Division aus der Höhe, Company of Heroes von nah):
//  - Lagekarte (Zoom < DETAIL_ZOOM): taktische Zeichen auf der Karte
//  - Nahansicht (Zoom >= DETAIL_ZOOM): Panzer, Geschütze und einzelne Soldaten von oben,
//    Bäume, Häuser und Strassen als Vektorgrafik, Granattrichter und brennende Wracks.
// Das Grundgelände (Felder, Schummerung, Höhenlinien) wird einmal als Bild berechnet.

import { renderTerrainTextured } from "./terrain";
import type { Nation } from "../data/types";
import { unitById } from "../data/units1939";
import { T, elevAt, type GameMap, type House, type Point } from "../sim/map";
import type { Unit, World } from "../sim/world";
import { drawBarrier, drawBody, drawSoft, drawSprite, spriteRadius, type ManView } from "./sprites";
import { drawBasesGround, drawFlag, zoneColor, zoneLabel } from "./bases";
import { symbolFor } from "./symbols";
import type { Camera } from "./camera";
import { drawIsoScene, drawWork } from "./iso";
import GEO from "../data/vehiclegeo.json";

export const DETAIL_ZOOM = 1.6;
export const MAX_ZOOM = 22;
/** Nicht weiter weg als diese Höhe: Übersicht gibt die Minikarte (wie in Defilade) */
export const MIN_ZOOM = 1.8;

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
  trenchMode: boolean;
  trenchLine: { a: Point; b: Point } | null;
  /** Bau-Modus: Stützpunkt oder Gebäude platzieren */
  build: "base" | "barracks" | "depot" | "medic" | null;
}

function hash(a: number, b: number) {
  let h = (a * 374761393 + b * 668265263) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}

function line(ctx: CanvasRenderingContext2D, pts: Point[]) {
  ctx.beginPath();
  pts.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
  ctx.stroke();
}

export function drawRoads(ctx: CanvasRenderingContext2D, m: GameMap) {
  ctx.lineCap = "round";
  ctx.lineJoin = "round";
  for (const r of m.roads) {
    ctx.strokeStyle = "#7d6a4c";
    ctx.lineWidth = 11;
    line(ctx, r);
  }
  for (const r of m.roads) {
    ctx.strokeStyle = "#c9b48a";
    ctx.lineWidth = 8;
    line(ctx, r);
  }
}

export function drawRiver(ctx: CanvasRenderingContext2D, m: GameMap) {
  if (m.river.length < 2) return;
  ctx.lineCap = "round";
  ctx.lineJoin = "round";
  // Uferböschung mit Gras und Schilf, dann Schlammufer, dann Wasser, in der Mitte tiefer
  const layers: [string, number][] = [
    ["#5d6a3c", 76],
    ["#6e6a46", 66],
    ["#7f7656", 61],
    ["#3f6680", 58],
    ["#3a5f78", 46],
    ["#335670", 30],
  ];
  for (const [col, w] of layers) {
    ctx.strokeStyle = col;
    ctx.lineWidth = w;
    line(ctx, m.river);
  }
  // Strömungslinien und Lichtreflexe
  const off = (o: number) =>
    m.river.map((p, i) => {
      const a = m.river[Math.max(0, i - 1)], b = m.river[Math.min(m.river.length - 1, i + 1)];
      const dx = b.x - a.x, dy = b.y - a.y, l = Math.hypot(dx, dy) || 1;
      return { x: p.x - (dy / l) * o, y: p.y + (dx / l) * o };
    });
  ctx.setLineDash([9, 14]);
  for (const [o, col, w] of [[-18, "rgba(170,200,215,0.22)", 0.8], [-6, "rgba(170,200,215,0.16)", 0.6], [8, "rgba(170,200,215,0.2)", 0.7], [20, "rgba(20,40,55,0.25)", 0.8]] as [number, string, number][]) {
    ctx.strokeStyle = col;
    ctx.lineWidth = w;
    line(ctx, off(o));
  }
  ctx.setLineDash([]);
  // Schilf am Ufer
  ctx.strokeStyle = "rgba(120,130,70,0.7)";
  ctx.lineWidth = 0.35;
  for (const o of [-30.5, 30.5]) {
    const pts = off(o);
    for (let i = 1; i < pts.length; i++) {
      const a = pts[i - 1], b = pts[i], len = Math.hypot(b.x - a.x, b.y - a.y);
      ctx.beginPath();
      for (let d = 0; d < len; d += 0.9) {
        const x = a.x + ((b.x - a.x) * d) / len, y = a.y + ((b.y - a.y) * d) / len;
        const j = hash(Math.round(x * 3), Math.round(y * 3));
        if (j < 0.35) continue;
        ctx.moveTo(x, y);
        ctx.lineTo(x + (j - 0.6) * 1.5, y - 1 - j);
      }
      ctx.stroke();
    }
  }
}

export function drawCrossings(ctx: CanvasRenderingContext2D, m: GameMap, x0 = 0, y0 = 0, x1 = m.w, y1 = m.h) {
  for (let cy = Math.max(0, y0); cy < Math.min(m.h, y1); cy++)
    for (let cx = Math.max(0, x0); cx < Math.min(m.w, x1); cx++) {
      const t = m.terrain[cy * m.w + cx];
      if (t === T.BRIDGE) {
        ctx.fillStyle = "#6b5236";
        ctx.fillRect(cx * m.cell - 1, cy * m.cell + 5, m.cell + 2, m.cell - 10);
        ctx.fillStyle = "#8a6a46";
        for (let k = 0; k < 5; k++) ctx.fillRect(cx * m.cell + k * 5, cy * m.cell + 6, 3.5, m.cell - 12);
        ctx.fillStyle = "#4a3a28";
        ctx.fillRect(cx * m.cell - 1, cy * m.cell + 4, m.cell + 2, 1.5);
        ctx.fillRect(cx * m.cell - 1, cy * m.cell + m.cell - 5.5, m.cell + 2, 1.5);
      } else if (t === T.FORD) {
        ctx.fillStyle = "rgba(214,196,150,0.75)";
        ctx.fillRect(cx * m.cell - 3, cy * m.cell + 2, m.cell + 6, m.cell - 4);
        ctx.fillStyle = "rgba(95,135,166,0.5)";
        for (let k = 0; k < 3; k++) ctx.fillRect(cx * m.cell, cy * m.cell + 5 + k * 6, m.cell, 1.5);
      }
    }
}

export function drawTrees(ctx: CanvasRenderingContext2D, m: GameMap, x0: number, y0: number, x1: number, y1: number, detail: boolean) {
  const X0 = x0 * m.cell, Y0 = y0 * m.cell, X1 = x1 * m.cell, Y1 = y1 * m.cell;
  const list = m.trees.filter((t) => t.x > X0 && t.x < X1 && t.y > Y0 && t.y < Y1);
  for (const pass of detail ? [0, 1, 2] : [1]) {
    list.forEach((t, k) => {
      if (pass === 0) {
        ctx.fillStyle = "rgba(20,30,15,0.35)";
        ctx.beginPath();
        ctx.arc(t.x + 2.2, t.y + 2.2, t.r, 0, Math.PI * 2);
        ctx.fill();
      } else if (pass === 1) {
        ctx.fillStyle = t.conifer ? (k % 2 ? "#2f4a2c" : "#38553a") : k % 2 ? "#4a6a36" : "#5a7a40";
        ctx.beginPath();
        ctx.arc(t.x, t.y, t.r, 0, Math.PI * 2);
        ctx.fill();
      } else {
        ctx.fillStyle = t.conifer ? "rgba(90,120,80,0.35)" : "rgba(140,170,90,0.35)";
        ctx.beginPath();
        ctx.arc(t.x - t.r * 0.3, t.y - t.r * 0.3, t.r * 0.5, 0, Math.PI * 2);
        ctx.fill();
      }
    });
  }
}

export function drawHouse(ctx: CanvasRenderingContext2D, h: House, detail: boolean) {
  ctx.save();
  ctx.translate(h.x, h.y);
  ctx.rotate(h.a);
  const w = h.w, d = h.h;
  ctx.fillStyle = "rgba(0,0,0,0.3)";
  ctx.fillRect(-w / 2 + 3, -d / 2 + 3, w, d);
  const seed = hash(Math.round(h.x), Math.round(h.y));
  let a: string, b: string;
  if (h.kind === "church") [a, b] = ["#8f8f88", "#6e6e68"];
  else if (h.kind === "barn") [a, b] = seed > 0.5 ? ["#7a6a52", "#5f523f"] : ["#8a7a55", "#6c5e42"];
  else [a, b] = seed > 0.55 ? ["#a5553f", "#7f3f2f"] : seed > 0.25 ? ["#8b5a48", "#6a4235"] : ["#7c776c", "#5e5a52"];
  // Dachflächen: hell zur Sonne, dunkel abgewandt
  ctx.fillStyle = a;
  ctx.fillRect(-w / 2, -d / 2, w, d / 2);
  ctx.fillStyle = b;
  ctx.fillRect(-w / 2, 0, w, d / 2);
  ctx.strokeStyle = "rgba(0,0,0,0.45)";
  ctx.lineWidth = detail ? 0.4 : 1;
  ctx.strokeRect(-w / 2, -d / 2, w, d);
  ctx.beginPath();
  ctx.moveTo(-w / 2, 0);
  ctx.lineTo(w / 2, 0);
  ctx.stroke();
  if (detail && h.kind !== "barn") {
    ctx.strokeStyle = "rgba(0,0,0,0.12)";
    ctx.lineWidth = 0.2;
    for (let x = -w / 2 + 1; x < w / 2; x += 1.2) {
      ctx.beginPath();
      ctx.moveTo(x, -d / 2);
      ctx.lineTo(x, d / 2);
      ctx.stroke();
    }
    ctx.fillStyle = "#5a4a42";
    ctx.fillRect(w * 0.18, -d * 0.22, 1.4, 1.4);
  }
  if (h.kind === "church") {
    ctx.fillStyle = "#5c5c57";
    ctx.fillRect(w / 2 - 1, -5, 9, 10);
    ctx.fillStyle = "#3f3f3b";
    ctx.beginPath();
    ctx.moveTo(w / 2 + 3.5, -5);
    ctx.lineTo(w / 2 + 8, 0);
    ctx.lineTo(w / 2 + 3.5, 5);
    ctx.lineTo(w / 2 - 1, 0);
    ctx.fill();
  }
  ctx.restore();
}

export interface TerrainLayers {
  base: HTMLCanvasElement;
  /** Höhenlinien, nur in der Lagekarte */
  contours: HTMLCanvasElement;
}

export function renderTerrain(m: GameMap): TerrainLayers {
  const c = document.createElement("canvas");
  c.width = m.width;
  c.height = m.height;
  const ctx = c.getContext("2d")!;
  const img = ctx.createImageData(m.width, m.height);
  const d = img.data;
  const cc = document.createElement("canvas");
  cc.width = m.width;
  cc.height = m.height;
  const cctx = cc.getContext("2d")!;
  const cimg = cctx.createImageData(m.width, m.height);
  const cd = cimg.data;
  const fields = [
    [176, 186, 120],
    [196, 186, 128],
    [160, 176, 104],
    [186, 170, 118],
    [170, 182, 112],
  ];
  for (let y = 0; y < m.height; y++) {
    for (let x = 0; x < m.width; x++) {
      const cx = Math.floor(x / m.cell), cy = Math.floor(y / m.cell);
      const t = m.terrain[cy * m.w + cx];
      const e = elevAt(m, x, y);
      const ex = elevAt(m, x + 2, y), ey = elevAt(m, x, y + 2);
      const shade = Math.max(-0.25, Math.min(0.25, (e - ex + (e - ey)) * 0.18));
      let r: number, g: number, b: number;
      if (t === T.FOREST) {
        const n = hash(x >> 3, y >> 3) * 18;
        [r, g, b] = [64 + n, 92 + n, 52 + n * 0.5];
      } else if (t === T.TOWN) {
        // Gärten und Wiesen im Dorf, ohne harte Zellkanten
        const n = hash(x >> 2, y >> 2) * 10;
        [r, g, b] = [158 + n, 170 + n, 112 + n * 0.6];
      } else {
        const fx = Math.floor((x + Math.sin(y / 90) * 20) / 170), fy = Math.floor(y / 120);
        [r, g, b] = fields[Math.floor(hash(fx, fy) * fields.length)];
        if (((x + y) >> 2) % 7 === 0 && hash(fx, fy) > 0.6) [r, g, b] = [r - 8, g - 8, b - 6];
      }
      const k = 1 + shade;
      const i = (y * m.width + x) * 4;
      d[i] = r * k;
      d[i + 1] = g * k;
      d[i + 2] = b * k;
      d[i + 3] = 255;
      if (Math.floor(e / 5) !== Math.floor(ex / 5) || Math.floor(e / 5) !== Math.floor(ey / 5)) {
        cd[i] = 60;
        cd[i + 1] = 50;
        cd[i + 2] = 30;
        cd[i + 3] = 36;
      }
    }
  }
  ctx.putImageData(img, 0, 0);
  cctx.putImageData(cimg, 0, 0);
  drawRiver(ctx, m);
  drawRoads(ctx, m);
  drawCrossings(ctx, m);
  for (const b of m.barriers) drawBarrier(ctx, b, false);
  drawTrees(ctx, m, 0, 0, m.w, m.h, false);
  return { base: c, contours: cc };
}

/** Bodenstruktur für die Nahansicht: Grasbüschel und Erde, 64 x 64 m gross, wiederholt */
export function groundPattern(): HTMLCanvasElement {
  const c = document.createElement("canvas");
  c.width = c.height = 512;
  const g = c.getContext("2d")!;
  for (let i = 0; i < 2600; i++) {
    const x = hash(i, 1) * 512, y = hash(i, 2) * 512, r = 1 + hash(i, 3) * 3.5;
    const dark = hash(i, 4) > 0.5;
    g.fillStyle = dark ? "rgba(40,60,20,0.18)" : "rgba(255,250,200,0.12)";
    g.beginPath();
    g.arc(x, y, r, 0, Math.PI * 2);
    g.fill();
  }
  for (let i = 0; i < 500; i++) {
    const x = hash(i, 5) * 512, y = hash(i, 6) * 512, l = 4 + hash(i, 7) * 8, a = hash(i, 8) * 6.28;
    g.strokeStyle = "rgba(60,80,30,0.2)";
    g.lineWidth = 1.2;
    g.beginPath();
    g.moveTo(x, y);
    g.lineTo(x + Math.cos(a) * l, y + Math.sin(a) * l);
    g.stroke();
  }
  return c;
}

/** Länge der Waffe in der Zeichnung */
export interface WeaponGeo { len: number; seg: [number, number, number, string][]; bipod?: number; drum?: number; mag?: number; belt?: number; tripod?: boolean }
export const WEAPONS = (GEO as unknown as { _waffen: Record<string, WeaponGeo> })._waffen;
/** Länge vor dem Anschlagpunkt (der Kolben ragt 0,22 m dahinter) */
export function weaponLen(name: string | undefined): number {
  if (!name) return 0;
  const w = WEAPONS[name];
  if (w) return w.len - 0.22;
  if (/MG|rkm|ckm/i.test(name)) return 1.4;
  if (/Ur|ppanc/.test(name)) return 1.9;
  if (/Flamm/.test(name)) return 0.8;
  if (/Ladung|Granat/.test(name)) return 0.5;
  return 0.9;
}

export class Renderer {
  readonly terrain: TerrainLayers;
  private ground: CanvasPattern | null = null;
  private aims = new Map<number, number>();
  private lastDraw = performance.now();

  constructor(private canvas: HTMLCanvasElement, private world: World) {
    this.terrain = renderTerrainTextured(world.map);
    this.ground = canvas.getContext("2d")!.createPattern(groundPattern(), "repeat");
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
      // Panzer und Geschütze: Turm bzw. Rohr richtet die Simulation (Schwenkgeschwindigkeit, Seitenrichtbereich)
      if (u.armored || u.def.mobility === "towed" || u.def.look.kind === "mortar") {
        this.aims.set(u.id, u.aim);
        continue;
      }
      const cur = this.aims.get(u.id) ?? u.heading;
      let d = want - cur;
      while (d > Math.PI) d -= 2 * Math.PI;
      while (d < -Math.PI) d += 2 * Math.PI;
      this.aims.set(u.id, cur + Math.max(-2.5 * dt, Math.min(2.5 * dt, d)));
    }
  }

  draw(cam: Camera, ov: Overlay) {
    if (cam.iso) return this.drawIso(cam, ov);
    const view: View = { x: cam.cx - cam.W / 2 / cam.zoom, y: cam.cy - cam.H / 2 / cam.zoom, zoom: cam.zoom };
    const now = performance.now();
    const rdt = Math.min(0.1, (now - this.lastDraw) / 1000);
    this.lastDraw = now;
    this.updateAims(rdt);

    const ctx = this.canvas.getContext("2d")!;
    const W = this.canvas.width, H = this.canvas.height;
    const w = this.world, m = w.map;
    const z = view.zoom;
    const detail = z >= DETAIL_ZOOM;
    ctx.setTransform(1, 0, 0, 1, 0, 0);
    ctx.fillStyle = "#2b2f2a";
    ctx.fillRect(0, 0, W, H);
    ctx.setTransform(z, 0, 0, z, -view.x * z, -view.y * z);
    ctx.imageSmoothingEnabled = true;
    ctx.drawImage(this.terrain.base, 0, 0, this.world.map.width, this.world.map.height);
    const px = 1 / z;
    if (!detail) ctx.drawImage(this.terrain.contours, 0, 0);
    else if (this.ground) {
      // Bodenstruktur: Muster in Weltkoordinaten (512 px = 64 m)
      this.ground.setTransform(new DOMMatrix().scale(0.125, 0.125));
      ctx.fillStyle = this.ground;
      ctx.fillRect(view.x, view.y, W / z, H / z);
    }

    const vx0 = Math.floor(view.x / m.cell) - 1, vy0 = Math.floor(view.y / m.cell) - 1;
    const vx1 = Math.ceil((view.x + W / z) / m.cell) + 1, vy1 = Math.ceil((view.y + H / z) / m.cell) + 1;
    const inView = (x: number, y: number, r: number) => x + r > view.x && x - r < view.x + W / z && y + r > view.y && y - r < view.y + H / z;

    if (detail) {
      ctx.save();
      ctx.beginPath();
      ctx.rect(view.x - 80, view.y - 80, W / z + 160, H / z + 160);
      ctx.clip();
      drawRiver(ctx, m);
      drawRoads(ctx, m);
      drawCrossings(ctx, m, vx0, vy0, vx1, vy1);
      ctx.restore();
    }

    // Granattrichter
    for (const f of w.fx) {
      if (f.kind !== "crater" || w.time < f.t0 || !inView(f.x0, f.y0, f.r * 2)) continue;
      const a = Math.min(1, 1.5 - (w.time - f.t0) / f.dur);
      ctx.fillStyle = `rgba(70,55,40,${0.55 * a})`;
      ctx.beginPath();
      ctx.arc(f.x0, f.y0, f.r * 1.5, 0, Math.PI * 2);
      ctx.fill();
      ctx.fillStyle = `rgba(40,32,25,${0.8 * a})`;
      ctx.beginPath();
      ctx.arc(f.x0, f.y0, f.r * 0.8, 0, Math.PI * 2);
      ctx.fill();
    }

    for (const wk of w.works) if ((wk.done || wk.progress > 0) && inView(wk.x, wk.y, 4)) drawWork(ctx, wk);
    if (ov.trenchLine) {
      ctx.strokeStyle = "rgba(230,200,120,0.95)";
      ctx.lineWidth = 3 * px;
      ctx.beginPath();
      ctx.moveTo(ov.trenchLine.a.x, ov.trenchLine.a.y);
      ctx.lineTo(ov.trenchLine.b.x, ov.trenchLine.b.y);
      ctx.stroke();
    }
    for (const h of m.houses) if (inView(h.x, h.y, 30)) drawHouse(ctx, h, detail);
    if (detail) {
      for (const b of m.barriers) if (inView((b.x0 + b.x1) / 2, (b.y0 + b.y1) / 2, Math.hypot(b.x1 - b.x0, b.y1 - b.y0))) drawBarrier(ctx, b, true);
      for (const f of w.fx) if (f.kind === "body" && inView(f.x0, f.y0, 5)) drawBody(ctx, f.side, f.x0, f.y0, f.heading ?? 0);
    }

    if (w.phase === "setup" && w.player) {
      // vor Beginn: Umstellen im Umkreis von 180 m um das eigene HQ
      const hq = m.hq[w.player];
      ctx.fillStyle = "rgba(255,255,255,0.12)";
      ctx.beginPath();
      ctx.arc(hq.x, hq.y, 180, 0, Math.PI * 2);
      ctx.fill();
    }
    drawBasesGround(ctx, w, px, w.player);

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
      const col = zoneColor(zn);
      ctx.fillStyle = col + (detail ? "10" : "22");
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
      const label = zoneLabel(w, zn);
      ctx.strokeText(label, zn.x, zn.y - zn.r - 8 * px);
      ctx.fillStyle = col;
      ctx.fillText(label, zn.x, zn.y - zn.r - 8 * px);
      drawFlag(ctx, zn.site.x, zn.site.y, Math.max(14, 26 * px), zn.base && zn.base.built >= 1 ? zn.base.side : null);
    }
    for (const side of ["DE", "PL"] as Nation[]) drawFlag(ctx, m.hq[side].x, m.hq[side].y, Math.max(20, 36 * px), side);

    // Wracks
    for (const f of w.fx) {
      if (f.kind !== "wreck" || !inView(f.x0, f.y0, 20)) continue;
      if (detail && f.defId) {
        const def = unitById(f.defId);
        drawSprite(ctx, { look: def.look, side: def.nation, id: Math.round(f.x0 * 7 + f.y0), x: f.x0, y: f.y0, heading: f.heading ?? 0, aim: (f.heading ?? 0) + 0.6, men: 0, moving: false, firing: false, prone: false, time: w.time, wreck: true });
      } else {
        ctx.fillStyle = "rgba(30,25,20,0.85)";
        ctx.beginPath();
        ctx.arc(f.x0, f.y0, Math.max(6, 5 * px), 0, Math.PI * 2);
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
        ctx.arc(u.order.x, u.order.y, 40, 0, Math.PI * 2);
        ctx.moveTo(u.order.x - 55, u.order.y);
        ctx.lineTo(u.order.x + 55, u.order.y);
        ctx.moveTo(u.order.x, u.order.y - 55);
        ctx.lineTo(u.order.x, u.order.y + 55);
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
        this.drawSymbol(ctx, u, ls.x, ls.y, px, 0.35, false, z, 1);
      }
    }

    if (detail) {
      for (const u of w.units) {
        if (!this.isShown(u) || !inView(u.x, u.y, 30)) continue;
        if (ov.selected.has(u.id)) {
          const r = spriteRadius(u.def.look) * 1.1;
          ctx.strokeStyle = "rgba(255,255,255,0.8)";
          ctx.lineWidth = 2 * px;
          ctx.beginPath();
          ctx.arc(u.x, u.y, r, 0, Math.PI * 2);
          ctx.stroke();
        }
        const aim = this.aims.get(u.id) ?? u.heading;
        if (u.armored) {
          drawSprite(ctx, {
            look: u.def.look, side: u.side, id: u.id, x: u.x, y: u.y, heading: u.heading,
            aim, men: Math.max(1, u.strength), moving: u.moving,
            firing: w.time - u.lastFired < 0.12, prone: false, time: w.time,
          });
        } else {
          const men: ManView[] = u.men.map((s) => ({
            x: s.x, y: s.y, face: s.face, prone: s.prone, state: s.state, moving: s.moving, rescuing: !!s.rescue,
            weaponLen: weaponLen(u.def.weapons[s.weapon]?.name), firing: w.time - s.lastFired < 0.12,
          }));
          drawSoft(ctx, { look: u.def.look, side: u.side, id: u.id, x: u.x, y: u.y, heading: u.heading, aim, moving: u.moving, firing: w.time - u.lastFired < 0.12, time: w.time, men });
        }
        if (u.armored && u.ratio < 0.5) this.smoke(ctx, u.x, u.y, w.time, u.id, 0.5);
      }
      for (const f of w.fx) if (f.kind === "wreck" && w.time - f.t0 < 120 && inView(f.x0, f.y0, 20)) this.smoke(ctx, f.x0, f.y0, w.time, Math.round(f.x0), 1, w.time - f.t0 < 40);
    } else {
      for (const u of w.units) {
        if (!this.isShown(u)) continue;
        this.drawSymbol(ctx, u, u.x, u.y, px, 1, ov.selected.has(u.id), z, 1);
      }
    }

    // Effekte
    for (const f of w.fx) {
      const age = w.time - f.t0;
      if (age < 0) continue;
      const a = 1 - age / f.dur;
      if (f.kind === "tracer") {
        ctx.strokeStyle = `rgba(255,${f.r > 1 ? 200 : 235},${f.r > 1 ? 120 : 160},${a * 0.85})`;
        ctx.lineWidth = detail ? f.r * 0.35 : Math.max(f.r * 0.8, f.r * px);
        ctx.beginPath();
        const t0 = Math.min(1, age / f.dur), t1 = Math.min(1, t0 + 0.35);
        ctx.moveTo(f.x0 + (f.x1 - f.x0) * t0, f.y0 + (f.y1 - f.y0) * t0);
        ctx.lineTo(f.x0 + (f.x1 - f.x0) * t1, f.y0 + (f.y1 - f.y0) * t1);
        ctx.stroke();
      } else if (f.kind === "boom") {
        const r = f.r * (0.6 + 0.6 * (1 - a));
        ctx.fillStyle = `rgba(255,170,60,${a * 0.7})`;
        ctx.beginPath();
        ctx.arc(f.x0, f.y0, Math.max(r, 3 * px), 0, Math.PI * 2);
        ctx.fill();
        ctx.fillStyle = `rgba(60,50,40,${a * 0.5})`;
        ctx.beginPath();
        ctx.arc(f.x0, f.y0, Math.max(r * 0.6, 2 * px), 0, Math.PI * 2);
        ctx.fill();
        if (detail) {
          ctx.fillStyle = `rgba(90,75,55,${a * 0.6})`;
          for (let k = 0; k < 6; k++) {
            const ang = hash(Math.round(f.x0), k) * 6.28, dd = r * (0.6 + (1 - a) * 0.8);
            ctx.beginPath();
            ctx.arc(f.x0 + Math.cos(ang) * dd, f.y0 + Math.sin(ang) * dd, r * 0.18, 0, Math.PI * 2);
            ctx.fill();
          }
        }
      } else if (f.kind === "muzzle" && !detail) {
        ctx.fillStyle = `rgba(255,230,150,${a})`;
        ctx.beginPath();
        ctx.arc(f.x0, f.y0, 6 * px, 0, Math.PI * 2);
        ctx.fill();
      }
    }

    // In der Nahansicht: Baumkronen halbtransparent über allem, Einheiten im Wald bleiben erkennbar
    if (detail) {
      ctx.globalAlpha = 0.5;
      drawTrees(ctx, m, vx0, vy0, vx1, vy1, true);
      ctx.globalAlpha = 1;
      for (const u of w.units) {
        if (!this.isShown(u) || !inView(u.x, u.y, 40)) continue;
        this.drawSymbol(ctx, u, u.x, u.y - spriteRadius(u.def.look) - 16 * px, px, 1, false, z, 0.5);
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
      ctx.arc(ov.hoverWorld.x, ov.hoverWorld.y, 40, 0, Math.PI * 2);
      ctx.stroke();
    }

    ctx.setTransform(1, 0, 0, 1, 0, 0);
    if (ov.box) {
      const { x0, y0, x1, y1 } = ov.box;
      ctx.strokeStyle = "rgba(255,255,255,0.9)";
      ctx.fillStyle = "rgba(255,255,255,0.08)";
      ctx.lineWidth = 1;
      ctx.fillRect(Math.min(x0, x1), Math.min(y0, y1), Math.abs(x1 - x0), Math.abs(y1 - y0));
      ctx.strokeRect(Math.min(x0, x1), Math.min(y0, y1), Math.abs(x1 - x0), Math.abs(y1 - y0));
    }
  }

  private drawIso(cam: Camera, ov: Overlay) {
    const now = performance.now();
    const rdt = Math.min(0.1, (now - this.lastDraw) / 1000);
    this.lastDraw = now;
    this.updateAims(rdt);
    drawIsoScene(this.canvas.getContext("2d")!, cam, this.world, ov, {
      terrain: this.terrain,
      aims: this.aims,
      viewer: this.viewer,
      isShown: (u) => this.isShown(u),
      drawSymbolAt: (ctx, u, sx, sy, alpha, size) => this.drawSymbolScreen(ctx, u, sx, sy, alpha, size, ov.selected.has(u.id), cam.zoom),
    });
  }

  /** taktisches Zeichen samt Balken in Bildschirmkoordinaten */
  drawSymbolScreen(ctx: CanvasRenderingContext2D, u: Unit, sx: number, sy: number, alpha: number, size: number, selected: boolean, zoom: number) {
    ctx.save();
    ctx.setTransform(1, 0, 0, 1, 0, 0);
    this.drawSymbol(ctx, u, sx, sy, 1, alpha, selected, zoom, size);
    ctx.restore();
  }

  private smoke(ctx: CanvasRenderingContext2D, x: number, y: number, t: number, seed: number, amount: number, fire = false) {
    for (let k = 0; k < 6; k++) {
      const life = (t * 0.4 + hash(seed, k)) % 1;
      const r = 2 + life * 7 * amount;
      const dx = life * 10 + Math.sin(t + k) * 1.5, dy = -life * 4;
      ctx.fillStyle = `rgba(60,60,58,${(1 - life) * 0.45 * amount})`;
      ctx.beginPath();
      ctx.arc(x + dx, y + dy, r, 0, Math.PI * 2);
      ctx.fill();
    }
    if (fire) {
      const fl = 0.6 + 0.4 * Math.sin(t * 20 + seed);
      ctx.fillStyle = `rgba(255,140,40,${0.6 * fl})`;
      ctx.beginPath();
      ctx.arc(x, y, 1.6 + fl, 0, Math.PI * 2);
      ctx.fill();
    }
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

    const bw = 26 * px, bh = 3 * px, by = y + sh / 2 + 2 * px;
    ctx.fillStyle = "rgba(0,0,0,0.6)";
    ctx.fillRect(x - bw / 2 - px, by - px, bw + 2 * px, bh * 2 + 3 * px);
    const r = Math.max(0, u.ratio);
    ctx.fillStyle = r > 0.6 ? "#7ccf5a" : r > 0.3 ? "#e3c344" : "#e05a3a";
    ctx.fillRect(x - bw / 2, by, bw * r, bh);
    ctx.fillStyle = u.state === "routed" ? "#ff3b2f" : u.state === "pinned" ? "#ff9b2f" : "#f0d890";
    ctx.fillRect(x - bw / 2, by + bh + px, (bw * Math.min(100, u.supp)) / 100, bh);

    if (zoom > 0.55 || selected) {
      ctx.font = `${11 * px}px system-ui, sans-serif`;
      ctx.textAlign = "center";
      ctx.lineWidth = 3 * px;
      ctx.strokeStyle = "rgba(0,0,0,0.65)";
      const label = u.state === "routed" ? `${u.def.short} – Rückzug` : u.state === "pinned" ? `${u.def.short} – niedergehalten` : u.def.short;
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
