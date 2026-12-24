// Isometrische Ansicht (angelehnt an Defilade).
//
// Ablauf eines Bildes:
//  1. Bodenebene mit einer einzigen Transformation: Gelände, Flüsse, Strassen, Zonen, Trichter,
//     Schützenlöcher, Gräben, Gefallene, Wege, Reichweiten, Leuchtspuren.
//  2. Hecken, Zäune und Mauern als niedrige Körper.
//  3. Alle aufrechten Dinge (Häuser, Bäume, Fahrzeuge, Geschütze, Soldaten, Pferde, Wracks) werden
//     nach ihrer Tiefe sortiert (x + y = weiter vorne) und von hinten nach vorne gezeichnet.
//     So verdecken Häuser die Soldaten dahinter, und vordere Soldaten stehen vor hinteren.
//  4. Taktische Zeichen und Balken in Bildschirmkoordinaten darüber.
// Wie in Defilade gibt es keine taktischen Zeichen: Man sieht immer die Soldaten und Fahrzeuge selbst,
// mit Teamfarbe am Boden (eigene blau, feindliche rot). Weit herausgezoomt werden sie vereinfacht gezeichnet.

import type { Nation } from "../data/types";
import { unitById } from "../data/units1939";
import type { House, Point, Tree } from "../sim/map";
import type { Soldier, Work } from "../sim/soldiers";
import type { Unit, World } from "../sim/world";
import { ISO_H, type Camera } from "./camera";
import { drawCrossings, drawHouse, drawRiver, drawRoads, groundPattern, weaponLen, type Overlay, type TerrainLayers } from "./renderer";
import { PAL, drawBarrier, drawBody, type Palette } from "./sprites";
import { drawBasesGround, drawFlag, teamColor, zoneLabel } from "./bases";
import { BUILDINGS, type Building } from "../sim/world";
import type { Nation as N2 } from "../data/types";

/** ab hier volle Figuren, darunter vereinfacht */
export const ISO_DETAIL = 0.75;
/** Vergrösserung der Figuren gegenüber dem Massstab */
let E_MAN = 2.5;
let E_VEH = 2.7;
/** Blickrichtung (aus der Kamera, für Drehung mit Q/E) */
let VX = Math.SQRT1_2, VY = Math.SQRT1_2;
/** Nah heran: Figuren fast im echten Massstab wie in Defilade, weiter weg leicht vergrössert */
function setScale(cam: Camera) {
  VX = cam.vx;
  VY = cam.vy;
  const t = Math.max(0, Math.min(1, (cam.zoom - 2) / 5));
  E_MAN = 2.4 - 0.6 * t;
  E_VEH = 2.3 - 0.9 * t;
}

export interface IsoHelpers {
  terrain: TerrainLayers;
  aims: Map<number, number>;
  viewer: Nation | null;
  isShown: (u: Unit) => boolean;
  drawSymbolAt: (ctx: CanvasRenderingContext2D, u: Unit, sx: number, sy: number, alpha: number, size: number) => void;
}

let pattern: CanvasPattern | null = null;

const SHOUT: Record<Nation, Record<"medic" | "cover" | "tank" | "retreat" | "contact", string>> = {
  DE: { medic: "Sanitäter!", cover: "Deckung!", tank: "Panzer!", retreat: "Zurück!", contact: "Feind!" },
  PL: { medic: "Sanitariusz!", cover: "Kryj się!", tank: "Czołg!", retreat: "Odwrót!", contact: "Nieprzyjaciel!" },
};

function hash(a: number, b: number) {
  let h = (a * 374761393 + b * 668265263) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}

function shade(hex: string, f: number): string {
  const n = parseInt(hex.slice(1), 16);
  const r = Math.min(255, Math.round(((n >> 16) & 255) * f)), g = Math.min(255, Math.round(((n >> 8) & 255) * f)), b = Math.min(255, Math.round((n & 255) * f));
  return `rgb(${r},${g},${b})`;
}

// ------------------------------------------------------------------ Grundformen

type P3 = { x: number; y: number };

/** Prisma über einem Bodenpolygon von Höhe z0 bis z1. Sichtbar sind Seiten, die zum Betrachter (+x, +y) zeigen. */
function prism(ctx: CanvasRenderingContext2D, cam: Camera, poly: P3[], z0: number, z1: number, top: string, side: string, alpha = 1) {
  const n = poly.length;
  ctx.globalAlpha = alpha;
  // Umlaufsinn bestimmen, damit die Aussennormalen stimmen
  let area = 0;
  for (let i = 0; i < n; i++) {
    const a = poly[i], b = poly[(i + 1) % n];
    area += a.x * b.y - b.x * a.y;
  }
  const sgn = area > 0 ? 1 : -1;
  for (let i = 0; i < n; i++) {
    const a = poly[i], b = poly[(i + 1) % n];
    const nx = (b.y - a.y) * sgn, ny = -(b.x - a.x) * sgn;
    const facing = nx * VX + ny * VY;
    if (facing <= 0) continue;
    const l = Math.hypot(nx, ny) || 1;
    // linke Seiten (Normale nach +y) heller als rechte (+x)
    const light = 0.78 + 0.22 * (ny / l);
    const p0 = cam.toScreen(a.x, a.y, z0), p1 = cam.toScreen(b.x, b.y, z0), p2 = cam.toScreen(b.x, b.y, z1), p3 = cam.toScreen(a.x, a.y, z1);
    ctx.fillStyle = shade(side, light);
    ctx.beginPath();
    ctx.moveTo(p0.x, p0.y);
    ctx.lineTo(p1.x, p1.y);
    ctx.lineTo(p2.x, p2.y);
    ctx.lineTo(p3.x, p3.y);
    ctx.closePath();
    ctx.fill();
  }
  ctx.fillStyle = top;
  ctx.beginPath();
  poly.forEach((p, i) => {
    const s = cam.toScreen(p.x, p.y, z1);
    if (i) ctx.lineTo(s.x, s.y);
    else ctx.moveTo(s.x, s.y);
  });
  ctx.closePath();
  ctx.fill();
  ctx.strokeStyle = "rgba(0,0,0,0.35)";
  ctx.lineWidth = Math.max(0.5, cam.zoom * 0.08);
  ctx.stroke();
  ctx.globalAlpha = 1;
}

/** Rechteck um (cx, cy) mit Drehung a, Länge l (entlang a) und Breite w */
function rect(cx: number, cy: number, a: number, l: number, w: number, ox = 0, oy = 0): P3[] {
  const ca = Math.cos(a), sa = Math.sin(a);
  return [[-l / 2, -w / 2], [l / 2, -w / 2], [l / 2, w / 2], [-l / 2, w / 2]].map(([x, y]) => ({
    x: cx + (x + ox) * ca - (y + oy) * sa,
    y: cy + (x + ox) * sa + (y + oy) * ca,
  }));
}

function line3(ctx: CanvasRenderingContext2D, cam: Camera, x0: number, y0: number, h0: number, x1: number, y1: number, h1: number, color: string, width: number) {
  const a = cam.toScreen(x0, y0, h0), b = cam.toScreen(x1, y1, h1);
  ctx.strokeStyle = color;
  ctx.lineWidth = width;
  ctx.lineCap = "round";
  ctx.beginPath();
  ctx.moveTo(a.x, a.y);
  ctx.lineTo(b.x, b.y);
  ctx.stroke();
}

function flash(ctx: CanvasRenderingContext2D, x: number, y: number, r: number) {
  ctx.fillStyle = "rgba(255,225,130,0.95)";
  ctx.beginPath();
  for (let i = 0; i < 10; i++) {
    const rr = i % 2 ? r * 0.35 : r;
    const a = (i / 10) * Math.PI * 2;
    ctx.lineTo(x + Math.cos(a) * rr, y + Math.sin(a) * rr);
  }
  ctx.fill();
}

/** In der Bodenebene zeichnen (exakte Projektion für liegende Dinge) */
function onGround(ctx: CanvasRenderingContext2D, cam: Camera, x: number, y: number, a: number, h: number, fn: () => void) {
  const [ma, mb, mc, md, me, mf] = cam.matrix();
  ctx.save();
  ctx.setTransform(ma, mb, mc, md, me, mf - h * ISO_H * cam.zoom);
  ctx.translate(x, y);
  ctx.rotate(a);
  fn();
  ctx.restore();
}

// ------------------------------------------------------------------ Häuser und Bäume

function houseColors(h: House) {
  const seed = hash(Math.round(h.x), Math.round(h.y));
  if (h.kind === "church") return { wall: "#cfc8b8", roofA: "#7d7d76", roofB: "#5f5f59", H: 7 };
  if (h.kind === "barn") return { wall: "#6e5438", roofA: seed > 0.5 ? "#a08a58" : "#7a6a52", roofB: seed > 0.5 ? "#7c6a42" : "#5f523f", H: 3.6 };
  // Dorfhäuser 1939: Strohdach auf gekalkten Wänden, Holzhaus mit Schindeln, seltener Ziegel
  if (h.style === "thatch") return { wall: seed > 0.5 ? "#e8e2d0" : "#dcd3bb", roofA: "#a8925e", roofB: "#86724a", H: 2.7 };
  if (h.style === "wood") return { wall: seed > 0.5 ? "#8a6a48" : "#7a5c3e", roofA: "#7c776a", roofB: "#5e5a50", H: 2.8 };
  const roof = seed > 0.55 ? ["#b05a42", "#874332"] : seed > 0.25 ? ["#946050", "#6e463a"] : ["#85807a", "#64605a"];
  return { wall: seed > 0.4 ? "#e2dccb" : "#d3c7a8", roofA: roof[0], roofB: roof[1], H: 3.6 };
}

/** Ruine: Mauerreste unterschiedlicher Höhe, Schutt, kein Dach */
function drawIsoRuin(ctx: CanvasRenderingContext2D, cam: Camera, h: House) {
  const c = houseColors(h);
  onGround(ctx, cam, h.x, h.y, h.a, 0, () => {
    ctx.fillStyle = "rgba(70,62,52,0.85)";
    ctx.fillRect(-h.w / 2 - 1.5, -h.h / 2 - 1.5, h.w + 3, h.h + 3);
    ctx.fillStyle = "rgba(120,108,92,0.9)";
    for (let k = 0; k < 14; k++) {
      const a = hash(k, Math.round(h.x)), b = hash(Math.round(h.y), k);
      ctx.fillRect((a - 0.5) * h.w, (b - 0.5) * h.h, 1 + a * 1.5, 0.8 + b);
    }
  });
  const ca = Math.cos(h.a), sa = Math.sin(h.a);
  const t = 0.45;
  const walls: [number, number, number, number][] = [
    [-h.w / 2, -h.h / 2, h.w / 2, -h.h / 2], [h.w / 2, -h.h / 2, h.w / 2, h.h / 2],
    [h.w / 2, h.h / 2, -h.w / 2, h.h / 2], [-h.w / 2, h.h / 2, -h.w / 2, -h.h / 2],
  ];
  const toW = (lx: number, ly: number) => ({ x: h.x + lx * ca - ly * sa, y: h.y + lx * sa + ly * ca });
  walls.forEach(([x0, y0, x1, y1], wi) => {
    const len = Math.hypot(x1 - x0, y1 - y0), n = Math.max(2, Math.round(len / 2.5));
    for (let k = 0; k < n; k++) {
      const hgt = c.H * (0.15 + 0.75 * hash(wi * 31 + k, Math.round(h.x + h.y)));
      if (hgt < c.H * 0.25) continue;
      const f0 = k / n, f1 = (k + 1) / n;
      const a = toW(x0 + (x1 - x0) * f0, y0 + (y1 - y0) * f0), b = toW(x0 + (x1 - x0) * f1, y0 + (y1 - y0) * f1);
      const dx = b.x - a.x, dy = b.y - a.y, l = Math.hypot(dx, dy) || 1;
      const nx = (-dy / l) * t, ny = (dx / l) * t;
      prism(ctx, cam, [{ x: a.x + nx, y: a.y + ny }, { x: b.x + nx, y: b.y + ny }, { x: b.x - nx, y: b.y - ny }, { x: a.x - nx, y: a.y - ny }], 0, hgt, c.wall, c.wall);
    }
  });
  // verkohlte Balken
  const p0 = toW(-h.w * 0.3, -h.h * 0.1), p1 = toW(h.w * 0.2, h.h * 0.2);
  line3(ctx, cam, p0.x, p0.y, 0.3, p1.x, p1.y, 1.4, "#2a2420", Math.max(1.5, 0.3 * cam.zoom));
}

/** Höfe und Gärten am Boden */
function drawYards(ctx: CanvasRenderingContext2D, m: World["map"], B: { x0: number; y0: number; x1: number; y1: number }) {
  for (const y of m.yards) {
    if (y.x < B.x0 - 30 || y.x > B.x1 + 30 || y.y < B.y0 - 30 || y.y > B.y1 + 30) continue;
    ctx.save();
    ctx.translate(y.x, y.y);
    ctx.rotate(y.a);
    if (y.kind === "garden") {
      ctx.fillStyle = "#8c7650";
      ctx.fillRect(-y.w / 2, -y.h / 2, y.w, y.h);
      ctx.fillStyle = "#6f8a45";
      for (let lx = -y.w / 2 + 1; lx < y.w / 2 - 0.5; lx += 1.8) ctx.fillRect(lx, -y.h / 2 + 0.8, 0.7, y.h - 1.6);
    } else {
      ctx.fillStyle = "rgba(120,150,80,0.7)";
      ctx.fillRect(-y.w / 2, -y.h / 2, y.w, y.h);
    }
    ctx.restore();
  }
}

function drawIsoHouse(ctx: CanvasRenderingContext2D, cam: Camera, h: House, cutaway: boolean) {
  if (h.ruin) return drawIsoRuin(ctx, cam, h);
  const c = houseColors(h);
  const foot = rect(h.x, h.y, h.a, h.w, h.h);
  prism(ctx, cam, foot, 0, c.H, c.wall, c.wall, cutaway ? 0.45 : 1);
  // Fenster auf den sichtbaren Längsseiten
  const ca = Math.cos(h.a), sa = Math.sin(h.a);
  ctx.fillStyle = "rgba(40,40,45,0.75)";
  for (const side of [-1, 1]) {
    const nx = -sa * side, ny = ca * side;
    if (nx * VX + ny * VY <= 0) continue;
    for (let lx = -h.w / 2 + 2.5; lx < h.w / 2 - 1.5; lx += 3.5) {
      const bx = h.x + lx * ca - (side * h.h / 2) * sa, by = h.y + lx * sa + (side * h.h / 2) * ca;
      const p0 = cam.toScreen(bx, by, c.H * 0.35), p1 = cam.toScreen(bx + ca * 1.1, by + sa * 1.1, c.H * 0.75);
      ctx.fillRect(Math.min(p0.x, p1.x), Math.min(p0.y, p1.y), Math.abs(p1.x - p0.x) + 1, Math.abs(p1.y - p0.y) + 1);
    }
  }
  // Satteldach: First entlang der Längsachse
  const rh = h.kind === "church" ? 5 : h.style === "thatch" ? h.h * 0.62 : h.h * 0.45;
  const r1 = { x: h.x - ca * h.w / 2, y: h.y - sa * h.w / 2 }, r2 = { x: h.x + ca * h.w / 2, y: h.y + sa * h.w / 2 };
  const alpha = cutaway ? 0.3 : 1;
  const planes = [-1, 1].map((side) => {
    const e1 = { x: r1.x - sa * side * (h.h / 2 + 0.4), y: r1.y + ca * side * (h.h / 2 + 0.4) };
    const e2 = { x: r2.x - sa * side * (h.h / 2 + 0.4), y: r2.y + ca * side * (h.h / 2 + 0.4) };
    const facing = -sa * side * VX + ca * side * VY;
    return { side, facing, pts: [cam.toScreen(e1.x, e1.y, c.H), cam.toScreen(e2.x, e2.y, c.H), cam.toScreen(r2.x, r2.y, c.H + rh), cam.toScreen(r1.x, r1.y, c.H + rh)] };
  });
  planes.sort((a, b) => a.facing - b.facing);
  // Giebeldreiecke
  for (const [rr, sign] of [[r1, -1], [r2, 1]] as const) {
    if (ca * sign * VX + sa * sign * VY <= 0) continue;
    const g1 = cam.toScreen(rr.x - sa * h.h / 2, rr.y + ca * h.h / 2, c.H), g2 = cam.toScreen(rr.x + sa * h.h / 2, rr.y - ca * h.h / 2, c.H), g3 = cam.toScreen(rr.x, rr.y, c.H + rh);
    ctx.fillStyle = shade(c.wall, 0.85);
    ctx.globalAlpha = alpha;
    ctx.beginPath();
    ctx.moveTo(g1.x, g1.y);
    ctx.lineTo(g2.x, g2.y);
    ctx.lineTo(g3.x, g3.y);
    ctx.fill();
  }
  for (const pl of planes) {
    ctx.globalAlpha = alpha;
    ctx.fillStyle = pl.facing > 0 ? c.roofA : c.roofB;
    ctx.beginPath();
    pl.pts.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
    ctx.closePath();
    ctx.fill();
    ctx.strokeStyle = "rgba(0,0,0,0.3)";
    ctx.lineWidth = Math.max(0.5, cam.zoom * 0.08);
    ctx.stroke();
  }
  ctx.globalAlpha = 1;
  if (h.kind === "church") {
    // Turm am Ende
    const tx = h.x + ca * (h.w / 2 + 3), ty = h.y + sa * (h.w / 2 + 3);
    prism(ctx, cam, rect(tx, ty, h.a, 7, 7), 0, 16, "#a9a59a", "#bdb8aa", alpha);
    const top = cam.toScreen(tx, ty, 23);
    const corners = rect(tx, ty, h.a, 7, 7).map((p) => cam.toScreen(p.x, p.y, 16));
    ctx.globalAlpha = alpha;
    ctx.fillStyle = "#4e4e49";
    ctx.beginPath();
    ctx.moveTo(corners[0].x, corners[0].y);
    for (const k of [1, 2, 3]) ctx.lineTo(corners[k].x, corners[k].y);
    ctx.closePath();
    ctx.fill();
    for (let k = 0; k < 4; k++) {
      ctx.fillStyle = k % 2 ? "#5f5f59" : "#45453f";
      ctx.beginPath();
      ctx.moveTo(corners[k].x, corners[k].y);
      ctx.lineTo(corners[(k + 1) % 4].x, corners[(k + 1) % 4].y);
      ctx.lineTo(top.x, top.y);
      ctx.fill();
    }
    ctx.globalAlpha = 1;
  }
}

function drawIsoTree(ctx: CanvasRenderingContext2D, cam: Camera, t: Tree, k: number, alpha: number) {
  const z = cam.zoom;
  const trunkH = t.conifer ? 2.5 : 3.5;
  line3(ctx, cam, t.x, t.y, 0, t.x, t.y, trunkH + 1, "#4a3826", Math.max(1, 0.45 * z));
  ctx.globalAlpha = alpha;
  if (t.conifer) {
    for (let i = 0; i < 3; i++) {
      const base = cam.toScreen(t.x, t.y, trunkH + i * 2.6), tip = cam.toScreen(t.x, t.y, trunkH + i * 2.6 + 4.2);
      const r = (t.r * (1 - i * 0.25)) * z * 0.75;
      ctx.fillStyle = i % 2 ? "#2f4a2c" : "#3a5838";
      ctx.beginPath();
      ctx.moveTo(base.x - r, base.y);
      ctx.lineTo(base.x + r, base.y);
      ctx.lineTo(tip.x, tip.y);
      ctx.fill();
    }
  } else {
    const c = cam.toScreen(t.x, t.y, trunkH + t.r * 0.8);
    const r = t.r * z * 0.8;
    ctx.fillStyle = k % 2 ? "#4c6c37" : "#577a40";
    ctx.beginPath();
    ctx.arc(c.x, c.y, r, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillStyle = "rgba(150,180,95,0.4)";
    ctx.beginPath();
    ctx.arc(c.x - r * 0.3, c.y - r * 0.35, r * 0.5, 0, Math.PI * 2);
    ctx.fill();
  }
  ctx.globalAlpha = 1;
}

// ------------------------------------------------------------------ Soldaten und Fahrzeuge

function isoMan(ctx: CanvasRenderingContext2D, cam: Camera, p: Palette, s: Soldier, wlen: number, firing: boolean, kneel: boolean) {
  const z = cam.zoom * E_MAN;
  const down = s.state !== "ok";
  if (s.prone || down) {
    onGround(ctx, cam, s.x, s.y, s.face, 0, () => {
      ctx.scale(E_MAN, E_MAN);
      ctx.fillStyle = "rgba(0,0,0,0.25)";
      ctx.beginPath();
      ctx.ellipse(-0.3, 0.2, 0.95, 0.35, 0, 0, Math.PI * 2);
      ctx.fill();
      ctx.fillStyle = p.uniform;
      ctx.beginPath();
      ctx.ellipse(-0.4, 0, 0.85, 0.28, 0, 0, Math.PI * 2);
      ctx.fill();
      ctx.fillStyle = p.helmet;
      ctx.beginPath();
      ctx.arc(0.5, 0, 0.24, 0, Math.PI * 2);
      ctx.fill();
      if (!down && wlen) {
        ctx.strokeStyle = "#1c1c16";
        ctx.lineWidth = 0.1;
        ctx.beginPath();
        ctx.moveTo(0.4, 0.2);
        ctx.lineTo(0.5 + wlen, 0.2);
        ctx.stroke();
        if (firing) {
          ctx.fillStyle = "rgba(255,225,130,0.95)";
          ctx.beginPath();
          ctx.arc(0.6 + wlen, 0.2, 0.35, 0, Math.PI * 2);
          ctx.fill();
        }
      }
      if (down) {
        ctx.fillStyle = s.state === "wounded" ? "#c4302b" : "#f2f2ee";
        ctx.beginPath();
        ctx.arc(-0.3, 0, 0.3, 0, Math.PI * 2);
        ctx.fill();
      }
    });
    return;
  }
  const hBody = kneel ? 0.75 : 1.15;
  const foot = cam.toScreen(s.x, s.y, 0);
  const hip = cam.toScreen(s.x, s.y, kneel ? 0.45 : 0.9);
  const head = cam.toScreen(s.x, s.y, hBody + 0.55);
  // Schatten
  ctx.fillStyle = "rgba(0,0,0,0.25)";
  ctx.beginPath();
  ctx.ellipse(foot.x + 0.3 * z, foot.y, 0.4 * z, 0.18 * z, 0, 0, Math.PI * 2);
  ctx.fill();
  const near = z > 13; // Nahansicht: Stiefel, Koppel, Gepäck, Arme
  const de = p === PAL.DE;
  // Blickrichtung auf dem Bildschirm: dreht der Mann sich von uns weg, liegt das Gepäck vorne
  const fx = Math.cos(s.face), fy = Math.sin(s.face);
  const away = fx * VX + fy * VY < 0;
  const scr = cam.toScreen(s.x + fx, s.y + fy, 0);
  const sideX = Math.sign(scr.x - foot.x) || 1;
  // Beine
  ctx.lineCap = "round";
  const step = s.moving ? Math.sin(performance.now() / 90 + s.id) * 0.12 * z : 0;
  const legs = (col: string, from: number, w: number) => {
    ctx.strokeStyle = col;
    ctx.lineWidth = w * z;
    ctx.beginPath();
    for (const sg of [-1, 1]) {
      const fxp = foot.x + sg * 0.1 * z - sg * step, kx = hip.x + sg * 0.08 * z;
      ctx.moveTo(kx + (fxp - kx) * from, hip.y + (foot.y - hip.y) * from);
      ctx.lineTo(fxp, foot.y);
    }
    ctx.stroke();
  };
  legs(shade(p.uniform, 0.7), 0, 0.22);
  if (near) legs(de ? "#1e1a16" : "#3a2c20", 0.62, 0.24); // Marschstiefel bzw. Schnürschuhe mit Gamaschen
  // Gepäck hinten (sichtbar, wenn er von uns weg schaut)
  const body = cam.toScreen(s.x, s.y, hBody);
  const pack = () => {
    if (!near) return;
    ctx.fillStyle = shade(p.uniform, 0.6);
    ctx.beginPath();
    ctx.ellipse(body.x - sideX * 0.18 * z, body.y - 0.05 * z, 0.2 * z, 0.26 * z, 0, 0, Math.PI * 2);
    ctx.fill();
  };
  if (!away) pack();
  // Rock: oben breiter, unten Koppel
  ctx.fillStyle = p.uniform;
  ctx.beginPath();
  ctx.moveTo(body.x - 0.3 * z, body.y - 0.35 * z);
  ctx.lineTo(body.x + 0.3 * z, body.y - 0.35 * z);
  ctx.lineTo(body.x + 0.24 * z, body.y + 0.42 * z);
  ctx.lineTo(body.x - 0.24 * z, body.y + 0.42 * z);
  ctx.closePath();
  ctx.fill();
  if (near) {
    ctx.fillStyle = "#2a241c";
    ctx.fillRect(body.x - 0.25 * z, body.y + 0.18 * z, 0.5 * z, 0.08 * z);
    ctx.fillStyle = "#4a3e2c";
    ctx.fillRect(body.x - 0.2 * z, body.y + 0.14 * z, 0.12 * z, 0.14 * z); // Patronentaschen
    ctx.fillRect(body.x + 0.08 * z, body.y + 0.14 * z, 0.12 * z, 0.14 * z);
  }
  if (away) pack();
  // Waffe in Blickrichtung, Arme dazu
  if (wlen) {
    const dir = cam.toScreen(s.x + fx * wlen * E_MAN, s.y + fy * wlen * E_MAN, hBody + 0.1);
    const back = cam.toScreen(s.x - fx * 0.25 * E_MAN, s.y - fy * 0.25 * E_MAN, hBody - 0.05);
    if (near) {
      // Holzschaft und Lauf
      ctx.strokeStyle = "#6b4a2b";
      ctx.lineWidth = Math.max(1.5, 0.13 * z);
      ctx.beginPath();
      ctx.moveTo(back.x, back.y);
      ctx.lineTo(back.x + (dir.x - back.x) * 0.55, back.y + (dir.y - back.y) * 0.55);
      ctx.stroke();
    }
    ctx.strokeStyle = "#1c1c16";
    ctx.lineWidth = Math.max(1, 0.08 * z);
    ctx.beginPath();
    ctx.moveTo(near ? back.x + (dir.x - back.x) * 0.5 : body.x, near ? back.y + (dir.y - back.y) * 0.5 : body.y);
    ctx.lineTo(dir.x, dir.y);
    ctx.stroke();
    if (near) {
      const grip = { x: back.x + (dir.x - back.x) * 0.45, y: back.y + (dir.y - back.y) * 0.45 };
      ctx.strokeStyle = shade(p.uniform, 0.9);
      ctx.lineWidth = 0.13 * z;
      ctx.beginPath();
      ctx.moveTo(body.x - 0.2 * z, body.y - 0.28 * z);
      ctx.lineTo(back.x, back.y);
      ctx.moveTo(body.x + 0.2 * z, body.y - 0.28 * z);
      ctx.lineTo(grip.x, grip.y);
      ctx.stroke();
    }
    if (firing) flash(ctx, dir.x, dir.y, 0.45 * z);
  }
  // Kopf mit Helm
  ctx.fillStyle = "#c9a88a";
  ctx.beginPath();
  ctx.arc(head.x, head.y + 0.05 * z, 0.17 * z, 0, Math.PI * 2);
  ctx.fill();
  ctx.fillStyle = p.helmet;
  ctx.beginPath();
  if (near && de) {
    // Stahlhelm M35: hohe Glocke, ausgestellter Nackenschirm
    ctx.moveTo(head.x - 0.27 * z, head.y + 0.04 * z);
    ctx.quadraticCurveTo(head.x - 0.25 * z, head.y - 0.26 * z, head.x, head.y - 0.27 * z);
    ctx.quadraticCurveTo(head.x + 0.25 * z, head.y - 0.26 * z, head.x + 0.27 * z, head.y + 0.04 * z);
    ctx.lineTo(head.x + 0.18 * z, head.y - 0.02 * z);
    ctx.lineTo(head.x - 0.18 * z, head.y - 0.02 * z);
    ctx.closePath();
  } else if (near) {
    // wz. 31: rund, schmaler Rand
    ctx.ellipse(head.x, head.y - 0.06 * z, 0.23 * z, 0.19 * z, 0, Math.PI, 0);
    ctx.rect(head.x - 0.26 * z, head.y - 0.07 * z, 0.52 * z, 0.05 * z);
  } else ctx.ellipse(head.x, head.y - 0.05 * z, 0.24 * z, 0.16 * z, 0, Math.PI, 0);
  ctx.fill();
}

function isoHorse(ctx: CanvasRenderingContext2D, cam: Camera, p: Palette, x: number, y: number, face: number, rider: boolean, k: number) {
  const z = cam.zoom * E_MAN;
  const col = ["#5a3b25", "#6e4a2c", "#3d2a1d", "#7a5a3a"][k % 4];
  const fx = Math.cos(face) * 1.1 * E_MAN, fy = Math.sin(face) * 1.1 * E_MAN;
  const back = cam.toScreen(x - fx, y - fy, 1.2), front = cam.toScreen(x + fx, y + fy, 1.2);
  const t = performance.now() / 80 + k;
  ctx.strokeStyle = shade(col, 0.7);
  ctx.lineWidth = 0.18 * z;
  for (const [px, py, ph] of [[x - fx * 0.8, y - fy * 0.8, 0], [x + fx * 0.8, y + fy * 0.8, 1]]) {
    const top = cam.toScreen(px, py, 1.1), bot = cam.toScreen(px, py, 0);
    ctx.beginPath();
    ctx.moveTo(top.x, top.y);
    ctx.lineTo(bot.x + Math.sin(t + ph * 3) * 0.2 * z, bot.y);
    ctx.stroke();
  }
  ctx.strokeStyle = col;
  ctx.lineWidth = 0.75 * z;
  ctx.beginPath();
  ctx.moveTo(back.x, back.y);
  ctx.lineTo(front.x, front.y);
  ctx.stroke();
  const head = cam.toScreen(x + fx * 1.35, y + fy * 1.35, 1.9);
  ctx.lineWidth = 0.35 * z;
  ctx.beginPath();
  ctx.moveTo(front.x, front.y);
  ctx.lineTo(head.x, head.y);
  ctx.stroke();
  if (rider) {
    const seat = cam.toScreen(x, y, 1.5), hd = cam.toScreen(x, y, 2.6);
    ctx.fillStyle = p.uniform;
    ctx.beginPath();
    ctx.ellipse(seat.x, (seat.y + hd.y) / 2 + 0.1 * z, 0.26 * z, 0.4 * z, 0, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillStyle = p.helmet;
    ctx.beginPath();
    ctx.arc(hd.x, hd.y, 0.2 * z, 0, Math.PI * 2);
    ctx.fill();
  }
}

function isoVehicle(ctx: CanvasRenderingContext2D, cam: Camera, u: { def: Unit["def"]; side: Nation; x: number; y: number; heading: number; moving?: boolean }, aim: number, firing: boolean, burnt: boolean, id: number) {
  const p = PAL[u.side];
  const lk = u.def.look;
  const L = (lk.len ?? 4.5) * E_VEH, W = (lk.wid ?? 2.2) * E_VEH;
  const hull = burnt ? "#2b2622" : p.hull, dark = burnt ? "#1a1714" : p.dark;
  const camo = burnt ? "#2b2622" : p.camo[0];
  // Schatten
  onGround(ctx, cam, u.x, u.y, u.heading, 0, () => {
    ctx.fillStyle = "rgba(0,0,0,0.3)";
    ctx.fillRect(-L / 2 + 0.8, -W / 2 + 0.8, L, W);
  });
  if (lk.kind === "truck") {
    const ca0 = Math.cos(u.heading), sa0 = Math.sin(u.heading);
    for (const fx of [-0.32, 0.3]) for (const sy of [-0.5, 0.5]) {
      const wx = u.x + fx * L * ca0 - sy * W * sa0, wy = u.y + fx * L * sa0 + sy * W * ca0;
      const c = cam.toScreen(wx, wy, 0.45 * E_VEH);
      ctx.fillStyle = "#1e1c1a";
      ctx.beginPath();
      ctx.ellipse(c.x, c.y, 0.45 * E_VEH * cam.zoom, 0.45 * E_VEH * cam.zoom, 0, 0, Math.PI * 2);
      ctx.fill();
    }
    // Ladefläche mit Plane, Führerhaus vorn
    prism(ctx, cam, rect(u.x - ca0 * L * 0.15, u.y - sa0 * L * 0.15, u.heading, L * 0.68, W), 0.5 * E_VEH, 1.9 * E_VEH, burnt ? hull : "#8a8468", burnt ? hull : "#7a7458");
    prism(ctx, cam, rect(u.x + ca0 * L * 0.33, u.y + sa0 * L * 0.33, u.heading, L * 0.28, W * 0.9), 0.5 * E_VEH, 1.6 * E_VEH, hull, hull);
    return;
  }
  if (lk.kind === "car") {
    for (const fx of [-0.3, 0.3]) for (const sy of [-0.5, 0.5]) {
      const ca = Math.cos(u.heading), sa = Math.sin(u.heading);
      const wx = u.x + fx * L * ca - sy * W * sa, wy = u.y + fx * L * sa + sy * W * ca;
      const c = cam.toScreen(wx, wy, 0.45 * E_VEH);
      ctx.fillStyle = "#1e1c1a";
      ctx.beginPath();
      ctx.ellipse(c.x, c.y, 0.5 * E_VEH * cam.zoom, 0.45 * E_VEH * cam.zoom, 0, 0, Math.PI * 2);
      ctx.fill();
    }
    prism(ctx, cam, rect(u.x, u.y, u.heading, L, W * 0.9), 0.35 * E_VEH, 1.4 * E_VEH, hull, hull);
  } else {
    // Ketten und Wanne
    const tankette = lk.kind === "tankette";
    prism(ctx, cam, rect(u.x, u.y, u.heading, L, W), 0, 0.55 * E_VEH, dark, "#2a2622");
    prism(ctx, cam, rect(u.x, u.y, u.heading, L * 0.94, W * 0.7), 0.55 * E_VEH, (tankette ? 0.95 : 1.15) * E_VEH, hull, hull);
    // Tarnflecken auf dem Deck
    if (!burnt) onGround(ctx, cam, u.x, u.y, u.heading, (tankette ? 0.95 : 1.15) * E_VEH, () => {
      ctx.fillStyle = camo;
      for (let i = 0; i < 3; i++) {
        ctx.beginPath();
        ctx.ellipse((hash(id, i) - 0.5) * L * 0.7, (hash(id + 1, i) - 0.5) * W * 0.5, L * 0.12, W * 0.12, hash(id, i + 9) * 3, 0, Math.PI * 2);
        ctx.fill();
      }
    });
  }
  const deck = (lk.kind === "car" ? 1.4 : lk.kind === "tankette" ? 0.95 : 1.15) * E_VEH;
  const ca = Math.cos(u.heading), sa = Math.sin(u.heading);
  if (lk.kind === "tankette") {
    // Aufbau vorn, Waffe rechts vorne
    const fx = u.x + ca * L * 0.15, fy = u.y + sa * L * 0.15;
    prism(ctx, cam, rect(fx, fy, u.heading, L * 0.4, W * 0.6), deck, deck + 0.45 * E_VEH, hull, hull);
    const gx = u.x + ca * L * 0.35 - sa * W * 0.12, gy = u.y + sa * L * 0.35 + ca * W * 0.12;
    const bl = (lk.barrel ?? 0.4) * E_VEH;
    line3(ctx, cam, gx, gy, deck + 0.2 * E_VEH, gx + ca * bl, gy + sa * bl, deck + 0.2 * E_VEH, dark, Math.max(1.5, (lk.bore ?? 0.08) * E_VEH * cam.zoom * 1.6));
    if (firing && !burnt) {
      const t = cam.toScreen(gx + ca * bl, gy + sa * bl, deck + 0.2 * E_VEH);
      flash(ctx, t.x, t.y, 1.0 * cam.zoom * E_VEH);
    }
    return;
  }
  // Turm
  const R = (lk.turret ?? 0.8) * E_VEH;
  const tx = u.x + ca * L * 0.06, ty = u.y + sa * L * 0.06;
  const th = (lk.kind === "car" ? 0.55 : 0.75) * E_VEH;
  const bl = (lk.barrel ?? 1) * E_VEH + R;
  const ba = Math.cos(aim), bs = Math.sin(aim);
  const barrelW = Math.max(1.5, (lk.bore ?? 0.1) * E_VEH * cam.zoom * 1.8);
  const bh = deck + th * 0.5;
  // Rohr nach hinten zeigend zuerst zeichnen (wird vom Turm verdeckt), sonst danach
  const behind = ba + bs < 0;
  const drawBarrel = () => line3(ctx, cam, tx, ty, bh, tx + ba * bl, ty + bs * bl, bh, dark, barrelW);
  if (behind) drawBarrel();
  prism(ctx, cam, rect(tx, ty, aim, R * 2, R * 1.7), deck, deck + th, hull, hull);
  if (!behind) drawBarrel();
  if (u.side === "DE" && !burnt) {
    const c = cam.toScreen(tx - ba * R * 0.2, ty - bs * R * 0.2, deck + th);
    ctx.strokeStyle = "#fff";
    ctx.lineWidth = Math.max(1, 0.12 * cam.zoom * E_VEH);
    const s = 0.3 * cam.zoom * E_VEH;
    ctx.beginPath();
    ctx.moveTo(c.x - s, c.y);
    ctx.lineTo(c.x + s, c.y);
    ctx.moveTo(c.x, c.y - s * 0.6);
    ctx.lineTo(c.x, c.y + s * 0.6);
    ctx.stroke();
  }
  if (firing && !burnt) {
    const t = cam.toScreen(tx + ba * (bl + 0.4), ty + bs * (bl + 0.4), bh);
    flash(ctx, t.x, t.y, 1.1 * cam.zoom * E_VEH);
  }
}

function isoGun(ctx: CanvasRenderingContext2D, cam: Camera, u: Unit, aim: number, firing: boolean) {
  const p = PAL[u.side];
  const lk = u.def.look;
  const big = lk.kind === "howitzer" || lk.kind === "fieldgun";
  const sc = (big ? 1.3 : 1) * E_VEH;
  const ca = Math.cos(aim), sa = Math.sin(aim);
  // Holme am Boden
  onGround(ctx, cam, u.x, u.y, aim, 0, () => {
    ctx.strokeStyle = p.dark;
    ctx.lineWidth = 0.25 * sc;
    ctx.beginPath();
    if (u.moving) {
      ctx.moveTo(0, 0);
      ctx.lineTo(-3.4 * sc, 0);
    } else {
      ctx.moveTo(0, -0.3);
      ctx.lineTo(-3.2 * sc, -1.3 * sc);
      ctx.moveTo(0, 0.3);
      ctx.lineTo(-3.2 * sc, 1.3 * sc);
    }
    ctx.stroke();
  });
  const wheelH = 0.6 * sc;
  for (const side of [-1, 1]) {
    const c = cam.toScreen(u.x - sa * side * 0.9 * sc, u.y + ca * side * 0.9 * sc, wheelH);
    ctx.fillStyle = "#1e1c1a";
    ctx.beginPath();
    ctx.ellipse(c.x, c.y, 0.22 * sc * cam.zoom, wheelH * cam.zoom * 0.9, 0, 0, Math.PI * 2);
    ctx.fill();
  }
  const bl = (lk.barrel ?? 2) * E_VEH * 1.1;
  const bh = 0.95 * sc;
  const barrel = () => line3(ctx, cam, u.x - ca * 0.5, u.y - sa * 0.5, bh, u.x + ca * bl, u.y + sa * bl, bh + (big ? 0.6 : 0.1), p.dark, Math.max(1.5, (lk.bore ?? 0.12) * E_VEH * cam.zoom * 2));
  const behind = ca * VX + sa * VY < 0;
  if (behind) barrel();
  // Schild
  const s0 = { x: u.x + ca * 0.3 - sa * 1.0 * sc, y: u.y + sa * 0.3 + ca * 1.0 * sc };
  const s1 = { x: u.x + ca * 0.3 + sa * 1.0 * sc, y: u.y + sa * 0.3 - ca * 1.0 * sc };
  const q = [cam.toScreen(s0.x, s0.y, 0.4 * sc), cam.toScreen(s1.x, s1.y, 0.4 * sc), cam.toScreen(s1.x, s1.y, 1.5 * sc), cam.toScreen(s0.x, s0.y, 1.5 * sc)];
  ctx.fillStyle = p.gun;
  ctx.beginPath();
  q.forEach((pt, i) => (i ? ctx.lineTo(pt.x, pt.y) : ctx.moveTo(pt.x, pt.y)));
  ctx.closePath();
  ctx.fill();
  ctx.strokeStyle = "rgba(0,0,0,0.4)";
  ctx.stroke();
  if (!behind) barrel();
  if (firing) {
    const t = cam.toScreen(u.x + ca * (bl + 0.5), u.y + sa * (bl + 0.5), bh);
    flash(ctx, t.x, t.y, 1.3 * cam.zoom * sc / 2);
  }
}

function isoMortar(ctx: CanvasRenderingContext2D, cam: Camera, u: Unit, aim: number) {
  const p = PAL[u.side];
  const ca = Math.cos(aim), sa = Math.sin(aim);
  onGround(ctx, cam, u.x, u.y, aim, 0, () => {
    ctx.fillStyle = p.dark;
    ctx.fillRect(-0.6, -0.6, 1.2, 1.2);
  });
  line3(ctx, cam, u.x, u.y, 0.2, u.x + ca * 0.6, u.y + sa * 0.6, 1.8, p.dark, Math.max(1.5, 0.22 * cam.zoom * E_VEH));
}

// ------------------------------------------------------------------ Erdarbeiten

export function drawWork(ctx: CanvasRenderingContext2D, wk: Work) {
  ctx.save();
  ctx.translate(wk.x, wk.y);
  ctx.rotate(wk.a);
  const f = wk.done ? 1 : Math.max(0.15, wk.progress);
  if (wk.kind === "hole") {
    ctx.fillStyle = "rgba(150,120,80,0.9)"; // Aushub
    ctx.beginPath();
    ctx.ellipse(1.6, 0, 1.0 * f + 0.3, 2.2 * f + 0.4, 0, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillStyle = "#3e3022";
    ctx.beginPath();
    ctx.ellipse(0, 0, 1.3 * f, 1.0 * f, 0, 0, Math.PI * 2);
    ctx.fill();
  } else {
    ctx.fillStyle = "rgba(150,120,80,0.9)";
    ctx.fillRect(-1.8, 1.0, 3.6, 1.1 * f + 0.3); // Brustwehr
    ctx.fillStyle = "#3e3022";
    ctx.fillRect(-1.8, -0.9 * f, 3.6, 1.8 * f);
  }
  ctx.restore();
}

// ------------------------------------------------------------------ Front, Gebäude

/** Grund, warum am Mauszeiger nicht gebaut werden kann (für die Anzeige) */
export let placeHint: string | null = null;

function onGroundRaw(ctx: CanvasRenderingContext2D, x: number, y: number, a: number, fn: () => void) {
  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(a);
  fn();
  ctx.restore();
}

let frontCanvas: HTMLCanvasElement | null = null;
let frontDrawn = 0;

/** Front als weiche blaue und rote Fläche (Bodenebene) */
function drawFront(ctx: CanvasRenderingContext2D, w: World, viewer: N2 | null) {
  const W = w.frontW;
  if (!W) return;
  const H = w.front.length / W;
  if (!frontCanvas || frontCanvas.width !== W) {
    frontCanvas = document.createElement("canvas");
    frontCanvas.width = W;
    frontCanvas.height = H;
  }
  const now = performance.now();
  if (now - frontDrawn > 500) {
    frontDrawn = now;
    const fc = frontCanvas.getContext("2d")!;
    const img = fc.createImageData(W, H);
    const ownDE = viewer ? viewer === "DE" : true;
    for (let i = 0; i < W * H; i++) {
      const v = w.front[i] * (ownDE ? 1 : -1); // > 0 eigene Seite
      const a = Math.min(1, Math.abs(v) * 1.6);
      // an der Linie (v nahe 0) fast durchsichtig, dahinter kräftiger
      if (v > 0) img.data.set([61, 139, 255, 70 * a], i * 4);
      else img.data.set([255, 74, 61, 70 * a], i * 4);
    }
    fc.putImageData(img, 0, 0);
  }
  ctx.imageSmoothingEnabled = true;
  ctx.drawImage(frontCanvas, 0, 0, W * 50, H * 50);
}

function drawBuilding(ctx: CanvasRenderingContext2D, cam: Camera, b: Building) {
  const spec = BUILDINGS[b.kind];
  const done = b.built >= 1;
  if (b.built < 0.15) {
    // Baustelle: abgesteckter Grundriss mit Pflöcken und Baumaterial
    const pts = rect(b.x, b.y, b.a, spec.w, spec.h);
    const sp = pts.map((p) => cam.toScreen(p.x, p.y));
    ctx.setLineDash([5, 4]);
    ctx.strokeStyle = "rgba(240,230,190,0.9)";
    ctx.lineWidth = 1.5;
    ctx.beginPath();
    sp.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
    ctx.closePath();
    ctx.stroke();
    ctx.setLineDash([]);
    for (const p of pts) line3(ctx, cam, p.x, p.y, 0, p.x, p.y, 1.4, "#6b4a2b", Math.max(1.5, 0.35 * cam.zoom));
    prism(ctx, cam, rect(b.x, b.y, b.a, 4, 2), 0, 0.8, "#a07a4c", "#7a5a36");
    const c = cam.toScreen(b.x, b.y, 3);
    progressBar(ctx, c, b.built, "#e8c860");
    return;
  }
  ctx.globalAlpha = done ? 1 : 0.45 + 0.4 * b.built;
  if (b.kind === "medic") {
    drawTent(ctx, cam, b.x, b.y, b.a, "#e8e6de");
    const c = cam.toScreen(b.x, b.y, 3.6);
    const s = 1.2 * cam.zoom;
    ctx.fillStyle = "#c8102e";
    ctx.fillRect(c.x - s * 1.5, c.y - s * 0.5, s * 3, s);
    ctx.fillRect(c.x - s * 0.5, c.y - s * 1.5, s, s * 3);
  } else {
    const house: House = { x: b.x, y: b.y, w: spec.w, h: spec.h, a: b.a, kind: "barn" };
    if (b.kind === "depot") {
      // offener Schuppen: Dach auf Pfosten, darunter Fahrzeugspuren
      onGround(ctx, cam, b.x, b.y, b.a, 0, () => {
        ctx.fillStyle = "rgba(60,50,40,0.45)";
        ctx.fillRect(-spec.w / 2, -spec.h / 2, spec.w, spec.h);
      });
      const pts = rect(b.x, b.y, b.a, spec.w, spec.h);
      for (const p of pts) line3(ctx, cam, p.x, p.y, 0, p.x, p.y, 4, "#4a3826", Math.max(1.5, 0.3 * cam.zoom));
      const roof = pts.map((p) => cam.toScreen(p.x, p.y, 4.6));
      ctx.fillStyle = "#6e6a5e";
      ctx.beginPath();
      roof.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
      ctx.closePath();
      ctx.fill();
      ctx.strokeStyle = "rgba(0,0,0,0.4)";
      ctx.stroke();
    } else drawIsoHouse(ctx, cam, house, false);
  }
  ctx.globalAlpha = 1;
  if (!done) progressBar(ctx, cam.toScreen(b.x, b.y, 9), b.built, "#e8c860");
  if (b.raze > 0) progressBar(ctx, cam.toScreen(b.x, b.y, 11), b.raze / 10, "#ff4a3d");
}

/** Stützpunkt: Sandsackring, Gefechtsstand-Zelt, Funkmast */
function drawOutpost(ctx: CanvasRenderingContext2D, cam: Camera, x: number, y: number, built: number, col: string) {
  const n = 14;
  for (let i = 0; i < Math.round(n * Math.max(0.15, built)); i++) {
    const a = (i / n) * Math.PI * 2 + 0.3;
    if (i === 3) continue; // Eingang
    const cx = x + Math.cos(a) * 10, cy = y + Math.sin(a) * 10;
    prism(ctx, cam, rect(cx, cy, a + Math.PI / 2, 4.6, 1.6), 0, 1.1, "#b9a77c", "#a8966b");
  }
  if (built >= 0.5) drawTent(ctx, cam, x - 2, y - 1, 0.5, col);
  if (built >= 1) line3(ctx, cam, x + 4, y - 4, 0, x + 4, y - 4, 11, "#3a3026", Math.max(1, 0.18 * cam.zoom));
}

function progressBar(ctx: CanvasRenderingContext2D, c: Point, f: number, col: string) {
  ctx.fillStyle = "rgba(0,0,0,0.6)";
  ctx.fillRect(c.x - 21, c.y - 3, 42, 6);
  ctx.fillStyle = col;
  ctx.fillRect(c.x - 20, c.y - 2, 40 * Math.max(0, Math.min(1, f)), 4);
}

// ------------------------------------------------------------------ Szene

export function drawIsoScene(ctx: CanvasRenderingContext2D, cam: Camera, w: World, ov: Overlay, hp: IsoHelpers) {
  setScale(cam);
  const m = w.map;
  const z = cam.zoom;
  const detail = true;
  const simple = z < ISO_DETAIL;
  const viewer = hp.viewer;
  const ground = cam.matrix();
  const B = cam.bounds(40);
  const inB = (x: number, y: number, r = 0) => x + r > B.x0 && x - r < B.x1 && y + r > B.y0 && y - r < B.y1;
  const px = 1 / z;

  ctx.setTransform(1, 0, 0, 1, 0, 0);
  ctx.fillStyle = "#23271f";
  ctx.fillRect(0, 0, cam.W, cam.H);

  // ---------------------------------------------------------- 1. Boden
  ctx.setTransform(...ground);
  ctx.imageSmoothingEnabled = true;
  ctx.drawImage(hp.terrain.base, 0, 0);
  if (simple) ctx.drawImage(hp.terrain.contours, 0, 0);
  else {
    if (!pattern) pattern = ctx.createPattern(groundPattern(), "repeat");
    if (pattern) {
      pattern.setTransform(new DOMMatrix().scale(0.125, 0.125));
      ctx.fillStyle = pattern;
      ctx.fillRect(B.x0, B.y0, B.x1 - B.x0, B.y1 - B.y0);
    }
    ctx.save();
    ctx.beginPath();
    ctx.rect(B.x0, B.y0, B.x1 - B.x0, B.y1 - B.y0);
    ctx.clip();
    drawRiver(ctx, m);
    drawYards(ctx, m, B);
    drawRoads(ctx, m);
    drawCrossings(ctx, m, Math.floor(B.x0 / m.cell), Math.floor(B.y0 / m.cell), Math.ceil(B.x1 / m.cell), Math.ceil(B.y1 / m.cell));
    ctx.restore();
  }
  // Rand der Karte
  ctx.strokeStyle = "rgba(0,0,0,0.6)";
  ctx.lineWidth = 6 * px;
  ctx.strokeRect(0, 0, m.width, m.height);

  // Front als Fläche: eigene Seite blau, Gegner rot (wie Defilade)
  // nah heran nur ein Hauch von Farbe, damit das Gelände lesbar bleibt
  ctx.globalAlpha = Math.max(0.35, Math.min(1, 1.25 - z * 0.13));
  drawFront(ctx, w, viewer);
  ctx.globalAlpha = 1;
  if (w.phase === "setup" && w.player) {
    const hq = m.hq[w.player];
    ctx.fillStyle = "rgba(255,255,255,0.12)";
    ctx.beginPath();
    ctx.arc(hq.x, hq.y, 180, 0, Math.PI * 2);
    ctx.fill();
  }
  // Bauzonen (grün) im Bau-Modus
  if (ov.build && w.player) {
    ctx.fillStyle = "rgba(90,220,110,0.16)";
    ctx.strokeStyle = "rgba(90,220,110,0.7)";
    ctx.lineWidth = 2 * px;
    const zonesToShow: [number, number, number][] = [];
    if (ov.build === "base") {
      for (const zn of m.zones) if (!zn.base || (zn.base.side === w.player && zn.base.built === 0)) zonesToShow.push([zn.x, zn.y, zn.r * 0.9]);
    } else {
      zonesToShow.push([m.hq[w.player].x, m.hq[w.player].y, 160]);
      for (const zn of m.zones) if (zn.owner === w.player) zonesToShow.push([zn.site.x, zn.site.y, 130]);
    }
    for (const [x, y, r] of zonesToShow) {
      ctx.beginPath();
      ctx.arc(x, y, r, 0, Math.PI * 2);
      ctx.fill();
      ctx.stroke();
    }
    if (ov.hoverWorld) {
      const hv = ov.hoverWorld;
      let why: string | null;
      if (ov.build === "base") {
        const zn = m.zones.find((q) => Math.hypot(q.x - hv.x, q.y - hv.y) < q.r);
        why = zn ? w.cannotPlaceBase(w.player, zn, hv.x, hv.y) : "nur in einem Ort";
      } else why = w.cannotPlace(w.player, ov.build, hv.x, hv.y);
      ctx.fillStyle = why ? "rgba(255,70,60,0.4)" : "rgba(90,220,110,0.5)";
      ctx.beginPath();
      ctx.arc(hv.x, hv.y, ov.build === "base" ? 14 : Math.max(BUILDINGS[ov.build].w, BUILDINGS[ov.build].h) / 2, 0, Math.PI * 2);
      ctx.fill();
      placeHint = why;
    }
  }
  drawBasesGround(ctx, w, px, w.player);
  // Teamfarbe am Boden unter jeder Figur
  for (const u of w.units) {
    if (!hp.isShown(u) || !inB(u.x, u.y, 30)) continue;
    ctx.fillStyle = teamColor(u.side, viewer) + (simple ? "cc" : "70");
    if (u.armored) {
      onGroundRaw(ctx, u.x, u.y, u.heading, () => ctx.fillRect(-(u.def.look.len ?? 4) * E_VEH * 0.6, -(u.def.look.wid ?? 2) * E_VEH * 0.65, (u.def.look.len ?? 4) * E_VEH * 1.2, (u.def.look.wid ?? 2) * E_VEH * 1.3));
    } else {
      for (const sl of u.men) {
        if (sl.state === "dead" || sl.state === "gone") continue;
        ctx.beginPath();
        ctx.ellipse(sl.x, sl.y, simple ? 3.2 : 1.1 * E_MAN, simple ? 3.2 : 1.1 * E_MAN, 0, 0, Math.PI * 2);
        ctx.fill();
      }
    }
    if (ov.selected.has(u.id)) {
      ctx.strokeStyle = "rgba(255,255,255,0.9)";
      ctx.lineWidth = 2 * px;
      ctx.beginPath();
      ctx.arc(u.x, u.y, u.armored ? (u.def.look.len ?? 4) * E_VEH * 0.75 : 14, 0, Math.PI * 2);
      ctx.stroke();
    }
  }
  // Trichter, Erdarbeiten, Gefallene
  for (const f of w.fx) {
    if (f.kind !== "crater" || w.time < f.t0 || !inB(f.x0, f.y0, 5)) continue;
    ctx.fillStyle = "rgba(70,55,40,0.55)";
    ctx.beginPath();
    ctx.arc(f.x0, f.y0, f.r * 1.5, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillStyle = "rgba(40,32,25,0.8)";
    ctx.beginPath();
    ctx.arc(f.x0, f.y0, f.r * 0.8, 0, Math.PI * 2);
    ctx.fill();
  }
  for (const wk of w.works) if ((wk.done || wk.progress > 0) && inB(wk.x, wk.y, 4)) drawWork(ctx, wk);
  if (!simple) for (const f of w.fx) if (f.kind === "body" && inB(f.x0, f.y0, 3)) drawBody(ctx, f.side, f.x0, f.y0, f.heading ?? 0);
  // geplante Grabenstücke, Grabenlinie in Arbeit
  ctx.strokeStyle = "rgba(255,255,255,0.5)";
  ctx.lineWidth = 1.5 * px;
  ctx.setLineDash([4 * px, 4 * px]);
  for (const wk of w.works) {
    if (wk.done || wk.progress > 0 || !inB(wk.x, wk.y, 4)) continue;
    ctx.beginPath();
    ctx.moveTo(wk.x - Math.cos(wk.a) * 1.6, wk.y - Math.sin(wk.a) * 1.6);
    ctx.lineTo(wk.x + Math.cos(wk.a) * 1.6, wk.y + Math.sin(wk.a) * 1.6);
    ctx.stroke();
  }
  ctx.setLineDash([]);
  if (ov.trenchLine) {
    ctx.strokeStyle = "rgba(230,200,120,0.95)";
    ctx.lineWidth = 3 * px;
    ctx.beginPath();
    ctx.moveTo(ov.trenchLine.a.x, ov.trenchLine.a.y);
    ctx.lineTo(ov.trenchLine.b.x, ov.trenchLine.b.y);
    ctx.stroke();
  }
  // Flache Häuser in der Weitsicht
  void drawHouse;
  // Wege, Feueraufträge, Reichweiten der Auswahl
  for (const id of ov.selected) {
    const u = w.get(id);
    if (!u) continue;
    if (u.path.length) {
      ctx.strokeStyle = u.order.type === "attack" ? "rgba(255,120,90,0.85)" : "rgba(255,255,255,0.8)";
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
  if (ov.fireMode && ov.hoverWorld) {
    ctx.strokeStyle = "rgba(255,80,50,0.9)";
    ctx.lineWidth = 2 * px;
    ctx.beginPath();
    ctx.arc(ov.hoverWorld.x, ov.hoverWorld.y, 40, 0, Math.PI * 2);
    ctx.stroke();
  }

  // ---------------------------------------------------------- 2. Hecken, Zäune, Mauern
  ctx.setTransform(1, 0, 0, 1, 0, 0);
  if (detail) {
    for (const b of m.barriers) {
      const mx = (b.x0 + b.x1) / 2, my = (b.y0 + b.y1) / 2;
      if (!inB(mx, my, Math.hypot(b.x1 - b.x0, b.y1 - b.y0) / 2)) continue;
      const h = b.kind === "hedge" ? 1.8 : b.kind === "wall" ? 1.4 : 1.1;
      const col = b.kind === "hedge" ? "#3d5a2c" : b.kind === "wall" ? "#a09c92" : "#6e5638";
      if (b.kind === "fence") {
        const len = Math.hypot(b.x1 - b.x0, b.y1 - b.y0);
        for (let d = 0; d <= len; d += 2.5) {
          const x = b.x0 + ((b.x1 - b.x0) * d) / len, y = b.y0 + ((b.y1 - b.y0) * d) / len;
          line3(ctx, cam, x, y, 0, x, y, h, "#4a3a26", Math.max(1, 0.15 * z));
        }
        line3(ctx, cam, b.x0, b.y0, h * 0.85, b.x1, b.y1, h * 0.85, col, Math.max(1, 0.12 * z));
        line3(ctx, cam, b.x0, b.y0, h * 0.4, b.x1, b.y1, h * 0.4, col, Math.max(1, 0.12 * z));
        continue;
      }
      const th = b.kind === "hedge" ? 1.3 : 0.6;
      const dx = b.x1 - b.x0, dy = b.y1 - b.y0, l = Math.hypot(dx, dy);
      const nx = (-dy / l) * th / 2, ny = (dx / l) * th / 2;
      prism(ctx, cam, [{ x: b.x0 + nx, y: b.y0 + ny }, { x: b.x1 + nx, y: b.y1 + ny }, { x: b.x1 - nx, y: b.y1 - ny }, { x: b.x0 - nx, y: b.y0 - ny }], 0, h, shade(col, 1.2), col);
    }
  } else {
    ctx.setTransform(...ground);
    for (const b of m.barriers) drawBarrier(ctx, b, false);
    ctx.setTransform(1, 0, 0, 1, 0, 0);
  }

  // ---------------------------------------------------------- 3. Aufrechte Dinge nach Tiefe
  
  if (detail) {
    const items: { d: number; f: () => void }[] = [];
    // Häuser: durchsichtiges Dach, wenn eigene Soldaten drin sind
    const occupied = new Set<number>();
    for (const u of w.units) {
      if (viewer && u.side !== viewer) continue;
      for (const s of u.men) if (s.cover >= 0) {
        const c = w.cover.points[s.cover];
        if (c.kind === "house" && c.house >= 0) occupied.add(c.house);
      }
    }
    // Einheiten hinter einem Haus: Haus durchsichtig, damit man sie sieht
    const shownUnits = w.units.filter((u) => hp.isShown(u) && inB(u.x, u.y, 30));
    m.houses.forEach((h, hi) => {
      if (!inB(h.x, h.y, 30)) return;
      const depth = cam.depth(h.x, h.y);
      const corners = rect(h.x, h.y, h.a, h.w, h.h);
      const sp = corners.flatMap((c) => [cam.toScreen(c.x, c.y, 0), cam.toScreen(c.x, c.y, 12)]);
      const x0 = Math.min(...sp.map((p) => p.x)), x1 = Math.max(...sp.map((p) => p.x));
      const y0 = Math.min(...sp.map((p) => p.y)), y1 = Math.max(...sp.map((p) => p.y));
      const hidesUnit = shownUnits.some((u) => {
        if (cam.depth(u.x, u.y) >= depth) return false;
        const c = cam.toScreen(u.x, u.y, 1);
        return c.x > x0 && c.x < x1 && c.y > y0 && c.y < y1;
      });
      items.push({ d: depth - Math.min(h.w, h.h) * 0.3, f: () => drawIsoHouse(ctx, cam, h, occupied.has(hi) || hidesUnit) });
    });
    // Bäume: halbtransparent, wenn eigene Einheiten im Wald stehen
    m.trees.forEach((t, k) => {
      if (!inB(t.x, t.y, 10)) return;
      items.push({ d: cam.depth(t.x, t.y), f: () => drawIsoTree(ctx, cam, t, k, z > 2.5 ? 0.8 : 0.95) });
    });
    // Hauptquartier: Gutshaus als Gefechtsstand, Zelte, Lastwagenplatz
    for (const side of ["DE", "PL"] as Nation[]) {
      const h = m.hq[side];
      if (!inB(h.x, h.y, 60)) continue;
      const manor: House = { x: h.x - 4, y: h.y - 26, w: 20, h: 12, a: 0, kind: "house" };
      items.push({ d: cam.depth(manor.x, manor.y), f: () => drawIsoHouse(ctx, cam, manor, false) });
      const tents: [number, number, number][] = [[-24, 10, 0.2], [20, 14, -0.3], [-4, 26, 0.5]];
      for (const [ox, oy, a] of tents) {
        const tx = h.x + ox, ty = h.y + oy;
        items.push({ d: cam.depth(tx, ty), f: () => drawTent(ctx, cam, tx, ty, a, PAL[side].hull) });
      }
    }
    // Stützpunkte in den Orten
    for (const zn of m.zones) {
      const b = zn.base;
      if (!b || b.built <= 0 || !inB(zn.site.x, zn.site.y, 15)) continue;
      const col = PAL[b.side].hull;
      items.push({ d: cam.depth(zn.site.x, zn.site.y), f: () => drawOutpost(ctx, cam, zn.site.x, zn.site.y, b.built, col) });
    }
    // Gebäude
    for (const bd of w.buildings) {
      if (viewer && bd.side !== viewer && !bd.seen?.[viewer]) continue;
      if (!inB(bd.x, bd.y, 20)) continue;
      items.push({ d: cam.depth(bd.x, bd.y), f: () => drawBuilding(ctx, cam, bd) });
    }
    // Wracks
    for (const f of w.fx) {
      if (f.kind !== "wreck" || !f.defId || !inB(f.x0, f.y0, 10)) continue;
      const def = unitById(f.defId);
      items.push({ d: cam.depth(f.x0, f.y0), f: () => {
        isoVehicle(ctx, cam, { def, side: def.nation, x: f.x0, y: f.y0, heading: f.heading ?? 0 }, (f.heading ?? 0) + 0.6, false, true, Math.round(f.x0));
        smoke(ctx, cam, f.x0, f.y0, w.time, Math.round(f.x0), w.time - f.t0 < 120 ? 1 : 0.3, w.time - f.t0 < 40);
      } });
    }
    for (const u of w.units) {
      if (!hp.isShown(u) || !inB(u.x, u.y, 30)) continue;
      const aim = hp.aims.get(u.id) ?? u.heading;
      const firing = w.time - u.lastFired < 0.12;
      if (u.armored) {
        items.push({ d: cam.depth(u.x, u.y), f: () => {
          isoVehicle(ctx, cam, u, aim, firing, false, u.id);
          if (u.ratio < 0.5) smoke(ctx, cam, u.x, u.y, w.time, u.id, 0.5, false);
        } });
        continue;
      }
      const k = u.def.look.kind;
      const pal = PAL[u.side];
      if (k === "atgun" || k === "fieldgun" || k === "howitzer") items.push({ d: cam.depth(u.x, u.y), f: () => isoGun(ctx, cam, u, aim, firing) });
      if (k === "mortar") items.push({ d: cam.depth(u.x, u.y), f: () => isoMortar(ctx, cam, u, aim) });
      if (k === "horse" && !u.moving) {
        const ca = Math.cos(aim), sa = Math.sin(aim);
        for (let i = 0; i < 3; i++) {
          const hx = u.x - ca * 24 - sa * (i - 1) * 5, hy = u.y - sa * 24 + ca * (i - 1) * 5;
          items.push({ d: cam.depth(hx, hy), f: () => isoHorse(ctx, cam, pal, hx, hy, aim + 0.3, i === 0, i) });
        }
      }
      u.men.forEach((s, i) => {
        if (s.state === "dead" || s.state === "gone") return;
        const wl = weaponLen(u.def.weapons[s.weapon]?.name);
        const fire = w.time - s.lastFired < 0.12;
        if (k === "horse" && u.moving && s.state === "ok" && !s.rescue) {
          items.push({ d: cam.depth(s.x, s.y), f: () => isoHorse(ctx, cam, pal, s.x, s.y, s.face, true, i) });
          return;
        }
        if (k === "moto" && u.moving && s.state === "ok" && !s.rescue) {
          if (i % 3) return;
          items.push({ d: cam.depth(s.x, s.y), f: () => isoBike(ctx, cam, pal, s.x, s.y, s.face) });
          return;
        }
        const kneel = s.dig >= 0 || !!s.rescue || (s.cover >= 0 && ["wall", "corner"].includes(w.cover.points[s.cover].kind));
        items.push({ d: cam.depth(s.x, s.y), f: () => isoMan(ctx, cam, pal, s, wl, fire, kneel) });
      });
    }
    items.sort((a, b) => a.d - b.d);
    for (const it of items) it.f();
  }

  // Effekte
  for (const f of w.fx) {
    const age = w.time - f.t0;
    if (age < 0 || age > f.dur) continue;
    const a = 1 - age / f.dur;
    if (f.kind === "tracer") {
      const t0 = Math.min(1, age / f.dur), t1 = Math.min(1, t0 + 0.35);
      const p0 = cam.toScreen(f.x0 + (f.x1 - f.x0) * t0, f.y0 + (f.y1 - f.y0) * t0, 1.2);
      const p1 = cam.toScreen(f.x0 + (f.x1 - f.x0) * t1, f.y0 + (f.y1 - f.y0) * t1, 1.2);
      ctx.strokeStyle = `rgba(255,${f.r > 1 ? 200 : 235},${f.r > 1 ? 120 : 160},${a * 0.9})`;
      ctx.lineWidth = Math.max(1, (detail ? f.r * 0.35 : f.r * 0.8) * (detail ? z : 1));
      ctx.beginPath();
      ctx.moveTo(p0.x, p0.y);
      ctx.lineTo(p1.x, p1.y);
      ctx.stroke();
    } else if (f.kind === "boom") {
      const r = f.r * (0.6 + 0.6 * (1 - a));
      const c = cam.toScreen(f.x0, f.y0, 0);
      ctx.fillStyle = `rgba(255,170,60,${a * 0.7})`;
      ctx.beginPath();
      ctx.ellipse(c.x, c.y, Math.max(3, r * z * 0.8), Math.max(2, r * z * 0.4), 0, 0, Math.PI * 2);
      ctx.fill();
      // Erdfontäne nach oben
      const up = cam.toScreen(f.x0, f.y0, r * (1.2 - a * 0.5));
      ctx.fillStyle = `rgba(90,75,55,${a * 0.65})`;
      ctx.beginPath();
      ctx.ellipse(up.x, up.y, Math.max(2, r * z * 0.45), Math.max(2, r * z * 0.6), 0, 0, Math.PI * 2);
      ctx.fill();
    } else if (f.kind === "muzzle" && !detail) {
      const c = cam.toScreen(f.x0, f.y0);
      ctx.fillStyle = `rgba(255,230,150,${a})`;
      ctx.beginPath();
      ctx.arc(c.x, c.y, 5, 0, Math.PI * 2);
      ctx.fill();
    }
  }

  // ---------------------------------------------------------- 4. Beschriftungen (keine taktischen Zeichen)
  const flagH = Math.min(42, Math.max(18, 8 * ISO_H * z));
  for (const zn of m.zones) {
    const owner = zn.base && zn.base.built >= 1 ? zn.base.side : null;
    if (zn.base && zn.base.built > 0) {
      const f = cam.toScreen(zn.site.x, zn.site.y);
      drawFlag(ctx, f.x + 4 * z, f.y - 4 * z, flagH, owner);
      if (zn.base.built < 1) progressBar(ctx, cam.toScreen(zn.site.x, zn.site.y, 14), zn.base.built, "#e8c860");
      if (zn.base.capture > 0) progressBar(ctx, cam.toScreen(zn.site.x, zn.site.y, 17), zn.base.capture / 8, "#ff4a3d");
    }
    const c = cam.toScreen(zn.x, zn.y - zn.r * 0.8);
    ctx.font = "600 14px system-ui, sans-serif";
    ctx.textAlign = "center";
    ctx.lineWidth = 4;
    ctx.strokeStyle = "rgba(0,0,0,0.65)";
    const label = zoneLabel(w, zn);
    ctx.strokeText(label, c.x, c.y);
    ctx.fillStyle = owner ? teamColor(owner, viewer) : "#e8e4d4";
    ctx.fillText(label, c.x, c.y);
  }
  for (const side of ["DE", "PL"] as Nation[]) {
    const f = cam.toScreen(m.hq[side].x + 10, m.hq[side].y - 10);
    drawFlag(ctx, f.x, f.y, flagH * 1.5, side);
    ctx.font = "600 13px system-ui, sans-serif";
    ctx.textAlign = "center";
    ctx.lineWidth = 4;
    ctx.strokeStyle = "rgba(0,0,0,0.65)";
    ctx.strokeText("Hauptquartier", f.x, f.y + 16);
    ctx.fillStyle = teamColor(side, viewer);
    ctx.fillText("Hauptquartier", f.x, f.y + 16);
  }
  // zuletzt gesehene Feinde: rotes Fragezeichen
  if (viewer) {
    for (const u of w.units) {
      if (u.side === viewer || u.visible[viewer]) continue;
      const ls = u.lastSeen[viewer];
      if (!ls || w.time - ls.t > 20) continue;
      const c = cam.toScreen(ls.x, ls.y, 2);
      ctx.globalAlpha = 1 - (w.time - ls.t) / 20;
      ctx.fillStyle = "rgba(255,74,61,0.85)";
      ctx.beginPath();
      ctx.arc(c.x, c.y, 8, 0, Math.PI * 2);
      ctx.fill();
      ctx.fillStyle = "#fff";
      ctx.font = "bold 11px system-ui, sans-serif";
      ctx.fillText("?", c.x, c.y + 4);
      ctx.globalAlpha = 1;
    }
  }
  // Balken nur für ausgewählte und bedrängte Einheiten, wie in Defilade
  for (const u of w.units) {
    if (!hp.isShown(u) || !cam.visible(u.x, u.y, 20) || u.lorry) continue;
    const sel = ov.selected.has(u.id);
    const hurt = u.ratio < 1 || u.supp > 15;
    if (!sel && !hurt) continue;
    const c = cam.toScreen(u.x, u.y, u.armored ? 7 : 5);
    const bw = 34, y0 = c.y - 14;
    ctx.fillStyle = "rgba(0,0,0,0.6)";
    ctx.fillRect(c.x - bw / 2 - 1, y0 - 1, bw + 2, 9);
    const r = Math.max(0, u.ratio);
    ctx.fillStyle = r > 0.6 ? "#7ccf5a" : r > 0.3 ? "#e3c344" : "#e05a3a";
    ctx.fillRect(c.x - bw / 2, y0, bw * r, 3);
    ctx.fillStyle = u.state === "routed" ? "#ff3b2f" : u.state === "pinned" ? "#ff9b2f" : "#f0d890";
    ctx.fillRect(c.x - bw / 2, y0 + 4, (bw * Math.min(100, u.supp)) / 100, 3);
    if (sel || u.state !== "ok") {
      ctx.font = "12px system-ui, sans-serif";
      ctx.textAlign = "center";
      ctx.lineWidth = 3;
      ctx.strokeStyle = "rgba(0,0,0,0.7)";
      const label = u.state === "routed" ? `${u.def.short} – Rückzug` : u.state === "pinned" ? `${u.def.short} – NIEDERGEHALTEN` : `${u.def.short}${u.armored ? "" : " · " + u.strength}`;
      ctx.strokeText(label, c.x, y0 - 4);
      ctx.fillStyle = u.state === "ok" ? "#fff" : "#ffb070";
      ctx.fillText(label, c.x, y0 - 4);
    }
  }
  // Zurufe als Sprechblasen, nur nah heran (wie man sie in Defilade hört)
  if (z >= 3.2) {
    ctx.font = "600 12px system-ui, sans-serif";
    ctx.textAlign = "center";
    for (const sh of w.shouts) {
      const age = w.time - sh.t;
      if (age < 0 || age > 2.6 || !cam.visible(sh.x, sh.y, 5)) continue;
      if (viewer && sh.side !== viewer && !w.units.some((u) => u.side === sh.side && u.visible[viewer] && Math.hypot(u.x - sh.x, u.y - sh.y) < 40)) continue;
      const txt = SHOUT[sh.side][sh.kind];
      const c = cam.toScreen(sh.x, sh.y, 2.6 * E_MAN + age * 1.2);
      const tw = ctx.measureText(txt).width + 12;
      ctx.globalAlpha = Math.min(1, (2.6 - age) * 2);
      ctx.fillStyle = "rgba(250,248,240,0.92)";
      ctx.beginPath();
      ctx.roundRect(c.x - tw / 2, c.y - 22, tw, 18, 5);
      ctx.moveTo(c.x - 4, c.y - 4.5);
      ctx.lineTo(c.x, c.y + 2);
      ctx.lineTo(c.x + 4, c.y - 4.5);
      ctx.fill();
      ctx.fillStyle = sh.kind === "medic" || sh.kind === "tank" ? "#a8201a" : "#222";
      ctx.fillText(txt, c.x, c.y - 9);
      ctx.globalAlpha = 1;
    }
  }
  if (placeHint && ov.build && ov.hoverWorld) {
    const c = cam.toScreen(ov.hoverWorld.x, ov.hoverWorld.y);
    ctx.font = "600 13px system-ui, sans-serif";
    ctx.textAlign = "center";
    ctx.lineWidth = 4;
    ctx.strokeStyle = "rgba(0,0,0,0.7)";
    ctx.strokeText(placeHint.toUpperCase(), c.x, c.y - 22);
    ctx.fillStyle = "#ff8070";
    ctx.fillText(placeHint.toUpperCase(), c.x, c.y - 22);
  }
  if (!ov.build) placeHint = null;

  if (ov.box) {
    const { x0, y0, x1, y1 } = ov.box;
    ctx.strokeStyle = "rgba(255,255,255,0.9)";
    ctx.fillStyle = "rgba(255,255,255,0.08)";
    ctx.lineWidth = 1;
    ctx.fillRect(Math.min(x0, x1), Math.min(y0, y1), Math.abs(x1 - x0), Math.abs(y1 - y0));
    ctx.strokeRect(Math.min(x0, x1), Math.min(y0, y1), Math.abs(x1 - x0), Math.abs(y1 - y0));
  }
}

function drawTent(ctx: CanvasRenderingContext2D, cam: Camera, x: number, y: number, a: number, col: string) {
  const L = 7, W = 5, H = 3.2;
  const ca = Math.cos(a), sa = Math.sin(a);
  const r1 = { x: x - ca * L / 2, y: y - sa * L / 2 }, r2 = { x: x + ca * L / 2, y: y + sa * L / 2 };
  const side = (s: number) => [
    cam.toScreen(r1.x - sa * s * W / 2, r1.y + ca * s * W / 2, 0),
    cam.toScreen(r2.x - sa * s * W / 2, r2.y + ca * s * W / 2, 0),
    cam.toScreen(r2.x, r2.y, H),
    cam.toScreen(r1.x, r1.y, H),
  ];
  const order = (-sa * VX + ca * VY) > 0 ? [-1, 1] : [1, -1];
  for (const sgn of order) {
    const pts = side(sgn);
    ctx.fillStyle = shade(col, sgn > 0 ? 1.15 : 0.85);
    ctx.beginPath();
    pts.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
    ctx.closePath();
    ctx.fill();
    ctx.strokeStyle = "rgba(0,0,0,0.3)";
    ctx.stroke();
  }
}

function isoBike(ctx: CanvasRenderingContext2D, cam: Camera, p: Palette, x: number, y: number, face: number) {
  const ca = Math.cos(face), sa = Math.sin(face);
  prism(ctx, cam, rect(x, y, face, 2.1 * E_MAN, 0.5 * E_MAN), 0.3, 1.0 * E_MAN, "#2a2a26", "#2a2a26");
  prism(ctx, cam, rect(x - sa * 1.0 * E_MAN, y + ca * 1.0 * E_MAN, face, 1.6 * E_MAN, 0.8 * E_MAN), 0.3, 0.9 * E_MAN, p.gun, p.gun);
  for (const [ox, oy] of [[0, 0], [-sa * 1.0 * E_MAN, ca * 1.0 * E_MAN]]) {
    const hd = cam.toScreen(x + ox, y + oy, 2.3 * E_MAN * 0.8);
    ctx.fillStyle = p.uniform;
    ctx.beginPath();
    ctx.ellipse(hd.x, hd.y + 0.4 * cam.zoom * E_MAN, 0.25 * cam.zoom * E_MAN, 0.38 * cam.zoom * E_MAN, 0, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillStyle = p.helmet;
    ctx.beginPath();
    ctx.arc(hd.x, hd.y, 0.2 * cam.zoom * E_MAN, 0, Math.PI * 2);
    ctx.fill();
  }
}

function smoke(ctx: CanvasRenderingContext2D, cam: Camera, x: number, y: number, t: number, seed: number, amount: number, fire: boolean) {
  const z = cam.zoom;
  if (fire) {
    const fl = 0.6 + 0.4 * Math.sin(t * 20 + seed);
    const c = cam.toScreen(x, y, 3);
    ctx.fillStyle = `rgba(255,140,40,${0.7 * fl})`;
    ctx.beginPath();
    ctx.ellipse(c.x, c.y, (1.2 + fl) * z, (2 + fl) * z, 0, 0, Math.PI * 2);
    ctx.fill();
  }
  for (let k = 0; k < 7; k++) {
    const life = (t * 0.35 + hash(seed, k)) % 1;
    const c = cam.toScreen(x + life * 6, y - life * 3, 3 + life * 22);
    ctx.fillStyle = `rgba(55,55,52,${(1 - life) * 0.5 * amount})`;
    ctx.beginPath();
    ctx.arc(c.x, c.y, (1.5 + life * 6) * z, 0, Math.PI * 2);
    ctx.fill();
  }
}

export type { Point };
