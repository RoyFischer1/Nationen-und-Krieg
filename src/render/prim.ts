// Grundformen für die isometrische Ansicht: Prismen, Linien, Bodenebene.

import { ISO_H, type Camera } from "./camera";

/** Blickrichtung der Kamera (für Drehung mit Q/E) und Zoom des aktuellen Bildes */
export const V = { x: Math.SQRT1_2, y: Math.SQRT1_2, zoom: 1, grain: true };

export function hash(a: number, b: number) {
  let h = (a * 374761393 + b * 668265263) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}

export function shade(hex: string, f: number): string {
  let r0: number, g0: number, b0: number;
  if (hex.charCodeAt(0) === 114) {
    // "rgb(r,g,b)" aus einem früheren shade()
    const m = hex.slice(4, -1).split(",");
    r0 = +m[0]; g0 = +m[1]; b0 = +m[2];
  } else {
    const n = parseInt(hex.slice(1), 16);
    r0 = (n >> 16) & 255; g0 = (n >> 8) & 255; b0 = n & 255;
  }
  const r = Math.min(255, Math.round(r0 * f)), g = Math.min(255, Math.round(g0 * f)), b = Math.min(255, Math.round(b0 * f));
  return `rgb(${r},${g},${b})`;
}

// ------------------------------------------------------------------ Grundformen

export type P3 = { x: number; y: number };

/** Prisma über einem Bodenpolygon von Höhe z0 bis z1. Sichtbar sind Seiten, die zum Betrachter (+x, +y) zeigen. */
export function prism(ctx: CanvasRenderingContext2D, cam: Camera, poly: P3[], z0: number, z1: number, top: string, side: string, alpha = 1, deco?: (pts: { x: number; y: number }[]) => void) {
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
    const facing = nx * V.x + ny * V.y;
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
    if (deco) {
      deco([p0, p1, p2, p3]);
      ctx.beginPath();
      ctx.moveTo(p0.x, p0.y);
      ctx.lineTo(p1.x, p1.y);
      ctx.lineTo(p2.x, p2.y);
      ctx.lineTo(p3.x, p3.y);
      ctx.closePath();
    }
    if (V.zoom > 4 && V.grain) grainFill(ctx, 0.5);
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
  if (deco) {
    deco(poly.map((p) => cam.toScreen(p.x, p.y, z1)));
    ctx.beginPath();
    poly.forEach((p, i) => {
      const s = cam.toScreen(p.x, p.y, z1);
      if (i) ctx.lineTo(s.x, s.y);
      else ctx.moveTo(s.x, s.y);
    });
    ctx.closePath();
  }
  ctx.strokeStyle = "rgba(0,0,0,0.35)";
  ctx.lineWidth = Math.max(0.5, cam.zoom * 0.08);
  ctx.stroke();
  ctx.globalAlpha = 1;
}

/** Rechteck um (cx, cy) mit Drehung a, Länge l (entlang a) und Breite w */
export function rect(cx: number, cy: number, a: number, l: number, w: number, ox = 0, oy = 0): P3[] {
  const ca = Math.cos(a), sa = Math.sin(a);
  return [[-l / 2, -w / 2], [l / 2, -w / 2], [l / 2, w / 2], [-l / 2, w / 2]].map(([x, y]) => ({
    x: cx + (x + ox) * ca - (y + oy) * sa,
    y: cy + (x + ox) * sa + (y + oy) * ca,
  }));
}

export function line3(ctx: CanvasRenderingContext2D, cam: Camera, x0: number, y0: number, h0: number, x1: number, y1: number, h1: number, color: string, width: number) {
  const a = cam.toScreen(x0, y0, h0), b = cam.toScreen(x1, y1, h1);
  ctx.strokeStyle = color;
  ctx.lineWidth = width;
  ctx.lineCap = "round";
  ctx.beginPath();
  ctx.moveTo(a.x, a.y);
  ctx.lineTo(b.x, b.y);
  ctx.stroke();
}

export function flash(ctx: CanvasRenderingContext2D, x: number, y: number, r: number) {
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
export function onGround(ctx: CanvasRenderingContext2D, cam: Camera, x: number, y: number, a: number, h: number, fn: () => void) {
  const [ma, mb, mc, md, me, mf] = cam.matrix();
  ctx.save();
  ctx.setTransform(ma, mb, mc, md, me, mf - h * ISO_H * cam.zoom);
  ctx.translate(x, y);
  ctx.rotate(a);
  fn();
  ctx.restore();
}


let grainPat: CanvasPattern | null = null;
/** Bildschirmkorn über Flächen (Putz, Stroh, Ziegel, Stahl), wie bei vorgerenderten Grafiken */
export function grainFill(ctx: CanvasRenderingContext2D, alpha = 0.5) {
  if (!grainPat) {
    const c = document.createElement("canvas");
    c.width = c.height = 128;
    const g = c.getContext("2d")!;
    const img = g.createImageData(128, 128);
    for (let i = 0; i < 128 * 128; i++) {
      const v = hash(i, 4242), w = hash(i >> 2, 99);
      const l = v > 0.5 ? 255 : 0;
      img.data.set([l, l, l, Math.abs(v - 0.5) * 60 + w * 14], i * 4);
    }
    g.putImageData(img, 0, 0);
    grainPat = ctx.createPattern(c, "repeat");
  }
  if (!grainPat) return;
  const a = ctx.globalAlpha;
  ctx.globalAlpha = a * alpha;
  ctx.fillStyle = grainPat;
  ctx.fill();
  ctx.globalAlpha = a;
}
