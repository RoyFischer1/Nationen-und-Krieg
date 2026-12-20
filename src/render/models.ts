// Fahrzeug- und Geschützmodelle für die Nahansicht, von oben gesehen.
//
// Jedes Modell wird einmal in Originalmassen (Meter) auf ein eigenes Canvas gezeichnet:
// Wanne und Turm getrennt, damit sich der Turm zum Ziel drehen kann. Beim Spielen wird nur
// noch das fertige Bild gedreht und skaliert, das ist schnell.
//
// Koordinaten beim Zeichnen: Ursprung = Mitte der Wanne, x nach vorn, y nach rechts.
// Masse nach Datenblättern und Werkzeichnungen, Details (Luken, Lüftungsgitter, Werkzeug)
// an der historischen Lage. Farben:
//  - Deutsches Reich 1939: Panzergrau (RAL 7021) mit dunkelbraunen Flecken (RAL 7017)
//  - Polen: Tarnschema von 1936, Sand, Grün und Braun mit dunklen Trennlinien

import type { Nation } from "../data/types";

/** Pixel pro Meter im zwischengespeicherten Bild */
export const RES = 32;

export interface ModelImage {
  /** Wanne inkl. Ketten bzw. Räder */
  hull: HTMLCanvasElement;
  /** Schattenriss der Wanne */
  shadow: HTMLCanvasElement;
  turret: HTMLCanvasElement | null;
  /** Bildmitte = Wannenmitte; Masse des Bildes in m */
  w: number;
  h: number;
  /** Drehpunkt des Turms relativ zur Wannenmitte (m) */
  tx: number;
  ty: number;
  /** Turmbild: Drehpunkt liegt bei (tcx, tcy) in m vom linken oberen Rand */
  tcx: number;
  tcy: number;
  /** Mündung relativ zum Turmdrehpunkt (m, x nach vorn) */
  muzzle: number;
  /** Länge und Breite (für Auswahlring) */
  len: number;
  wid: number;
}

type Ctx = CanvasRenderingContext2D;
type P = [number, number];

// ------------------------------------------------------------------ Hilfen

function rand(seed: number) {
  let s = seed >>> 0;
  return () => {
    s = (s + 0x6d2b79f5) | 0;
    let t = Math.imul(s ^ (s >>> 15), 1 | s);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

function poly(c: Ctx, pts: P[]) {
  c.beginPath();
  pts.forEach(([x, y], i) => (i ? c.lineTo(x, y) : c.moveTo(x, y)));
  c.closePath();
}

function rr(c: Ctx, x: number, y: number, w: number, h: number, r: number) {
  r = Math.min(r, w / 2, h / 2);
  c.beginPath();
  c.moveTo(x + r, y);
  c.arcTo(x + w, y, x + w, y + h, r);
  c.arcTo(x + w, y + h, x, y + h, r);
  c.arcTo(x, y + h, x, y, r);
  c.arcTo(x, y, x + w, y, r);
  c.closePath();
}

function circle(c: Ctx, x: number, y: number, r: number) {
  c.beginPath();
  c.arc(x, y, r, 0, Math.PI * 2);
}

/** Kette: Glieder quer, Führungszähne in der Mitte, abgerundete Enden an Treib- und Leitrad */
function track(c: Ctx, x0: number, x1: number, yc: number, tw: number, pitch = 0.13) {
  const g = c.createLinearGradient(0, yc - tw / 2, 0, yc + tw / 2);
  g.addColorStop(0, "#2a2723");
  g.addColorStop(0.5, "#3a3630");
  g.addColorStop(1, "#24211e");
  c.fillStyle = g;
  rr(c, x0, yc - tw / 2, x1 - x0, tw, tw * 0.45);
  c.fill();
  c.strokeStyle = "rgba(10,9,8,0.75)";
  c.lineWidth = 0.035;
  for (let x = x0 + 0.06; x < x1 - 0.03; x += pitch) {
    c.beginPath();
    c.moveTo(x, yc - tw / 2 + 0.015);
    c.lineTo(x, yc + tw / 2 - 0.015);
    c.stroke();
  }
  c.fillStyle = "rgba(120,112,100,0.55)";
  for (let x = x0 + 0.1; x < x1 - 0.06; x += pitch * 2) c.fillRect(x, yc - 0.025, 0.05, 0.05);
  c.strokeStyle = "rgba(150,140,125,0.25)";
  c.lineWidth = 0.02;
  c.beginPath();
  c.moveTo(x0 + 0.1, yc - tw / 2 + 0.03);
  c.lineTo(x1 - 0.1, yc - tw / 2 + 0.03);
  c.stroke();
}

/** Rad von oben (Reifen) */
function tyre(c: Ctx, x: number, y: number, len: number, wid: number) {
  c.fillStyle = "#1d1b19";
  rr(c, x - len / 2, y - wid / 2, len, wid, wid * 0.4);
  c.fill();
  c.strokeStyle = "rgba(90,85,78,0.6)";
  c.lineWidth = 0.025;
  for (let k = -len / 2 + 0.08; k < len / 2; k += 0.11) {
    c.beginPath();
    c.moveTo(x + k, y - wid / 2 + 0.02);
    c.lineTo(x + k, y + wid / 2 - 0.02);
    c.stroke();
  }
}

/** Lüftungsgitter: parallele Lamellen */
function grille(c: Ctx, x: number, y: number, w: number, h: number, along: "x" | "y" = "y", gap = 0.07) {
  c.fillStyle = "rgba(0,0,0,0.35)";
  c.fillRect(x, y, w, h);
  c.strokeStyle = "rgba(255,255,255,0.16)";
  c.lineWidth = 0.022;
  if (along === "y")
    for (let k = x + gap / 2; k < x + w; k += gap) {
      c.beginPath();
      c.moveTo(k, y + 0.02);
      c.lineTo(k, y + h - 0.02);
      c.stroke();
    }
  else
    for (let k = y + gap / 2; k < y + h; k += gap) {
      c.beginPath();
      c.moveTo(x + 0.02, k);
      c.lineTo(x + w - 0.02, k);
      c.stroke();
    }
  c.strokeStyle = "rgba(0,0,0,0.45)";
  c.lineWidth = 0.03;
  c.strokeRect(x, y, w, h);
}

/** Luke: Deckel mit Scharnier und Griff */
function hatch(c: Ctx, x: number, y: number, w: number, h: number, round = false) {
  c.fillStyle = "rgba(255,255,255,0.07)";
  c.strokeStyle = "rgba(0,0,0,0.5)";
  c.lineWidth = 0.03;
  if (round) {
    circle(c, x, y, w / 2);
    c.fill();
    c.stroke();
    c.fillStyle = "rgba(0,0,0,0.35)";
    c.fillRect(x - w * 0.3, y - 0.02, w * 0.6, 0.04);
  } else {
    rr(c, x - w / 2, y - h / 2, w, h, 0.04);
    c.fill();
    c.stroke();
    c.fillStyle = "rgba(0,0,0,0.4)";
    c.fillRect(x - w / 2 + 0.03, y - h / 2 + 0.03, 0.08, 0.04);
    c.fillRect(x - w / 2 + 0.03, y + h / 2 - 0.07, 0.08, 0.04);
    c.fillStyle = "rgba(255,255,255,0.18)";
    c.fillRect(x + w / 2 - 0.1, y - 0.06, 0.04, 0.12);
  }
}

/** Kommandantenkuppel mit Sehschlitzen */
function cupola(c: Ctx, x: number, y: number, r: number, slits = 6) {
  c.fillStyle = "rgba(0,0,0,0.3)";
  circle(c, x + 0.03, y + 0.03, r);
  c.fill();
  const g = c.createRadialGradient(x - r * 0.3, y - r * 0.3, r * 0.1, x, y, r);
  g.addColorStop(0, "rgba(255,255,255,0.22)");
  g.addColorStop(1, "rgba(0,0,0,0.15)");
  c.fillStyle = g;
  circle(c, x, y, r);
  c.fill();
  c.strokeStyle = "rgba(0,0,0,0.55)";
  c.lineWidth = 0.03;
  c.stroke();
  c.fillStyle = "rgba(20,20,20,0.8)";
  for (let k = 0; k < slits; k++) {
    const a = (k / slits) * Math.PI * 2;
    c.save();
    c.translate(x + Math.cos(a) * r * 0.86, y + Math.sin(a) * r * 0.86);
    c.rotate(a + Math.PI / 2);
    c.fillRect(-0.05, -0.015, 0.1, 0.03);
    c.restore();
  }
  c.strokeStyle = "rgba(0,0,0,0.4)";
  c.beginPath();
  c.moveTo(x - r * 0.6, y);
  c.lineTo(x + r * 0.6, y);
  c.stroke();
}

function rivets(c: Ctx, pts: P[], step = 0.12) {
  c.fillStyle = "rgba(0,0,0,0.35)";
  for (let i = 0; i < pts.length - 1; i++) {
    const [ax, ay] = pts[i], [bx, by] = pts[i + 1];
    const l = Math.hypot(bx - ax, by - ay);
    for (let d = 0.05; d < l; d += step) {
      const x = ax + ((bx - ax) * d) / l, y = ay + ((by - ay) * d) / l;
      circle(c, x, y, 0.018);
      c.fill();
    }
  }
}

/** Rohr mit leichter Verjüngung, optional Mündungsbremse oder Feuerdämpfer */
function barrel(c: Ctx, x0: number, len: number, d: number, y = 0, tip: "none" | "brake" | "flash" = "none") {
  const g = c.createLinearGradient(0, y - d / 2, 0, y + d / 2);
  g.addColorStop(0, "#30342f");
  g.addColorStop(0.3, "#7a7f76");
  g.addColorStop(0.55, "#50554e");
  g.addColorStop(1, "#22251f");
  c.fillStyle = g;
  c.beginPath();
  c.moveTo(x0, y - d / 2);
  c.lineTo(x0 + len, y - d * 0.4);
  c.lineTo(x0 + len, y + d * 0.4);
  c.lineTo(x0, y + d / 2);
  c.closePath();
  c.fill();
  if (tip === "brake") {
    c.fillStyle = "#2c302e";
    c.fillRect(x0 + len - 0.18, y - d * 0.75, 0.18, d * 1.5);
  } else if (tip === "flash") {
    c.fillStyle = "#262a28";
    c.fillRect(x0 + len - 0.12, y - d * 0.6, 0.12, d * 1.2);
  }
  c.fillStyle = "#0c0c0c";
  circle(c, x0 + len, y, d * 0.22);
  c.fill();
}

function tools(c: Ctx, x: number, y: number, kind: "shovel" | "pick" | "jack" | "box" | "cable" | "axe", len = 0.9) {
  c.save();
  c.translate(x, y);
  if (kind === "box") {
    c.fillStyle = "rgba(0,0,0,0.25)";
    c.fillRect(-len / 2 + 0.03, -0.11, len, 0.24);
    c.fillStyle = "rgba(255,255,255,0.1)";
    c.fillRect(-len / 2, -0.13, len, 0.24);
    c.strokeStyle = "rgba(0,0,0,0.5)";
    c.lineWidth = 0.025;
    c.strokeRect(-len / 2, -0.13, len, 0.24);
  } else if (kind === "cable") {
    c.strokeStyle = "rgba(40,38,34,0.85)";
    c.lineWidth = 0.05;
    c.beginPath();
    c.moveTo(-len / 2, -0.04);
    c.lineTo(len / 2, -0.04);
    c.moveTo(-len / 2, 0.05);
    c.lineTo(len / 2, 0.05);
    c.stroke();
    c.fillStyle = "#2a2825";
    circle(c, -len / 2, 0, 0.07);
    c.fill();
    circle(c, len / 2, 0, 0.07);
    c.fill();
  } else if (kind === "jack") {
    c.fillStyle = "#3a352d";
    c.fillRect(-0.25, -0.08, 0.5, 0.16);
    c.fillStyle = "rgba(0,0,0,0.5)";
    c.fillRect(-0.25, -0.02, 0.5, 0.04);
  } else {
    // Stiel aus Holz, Blatt aus Stahl
    c.strokeStyle = "#6b5233";
    c.lineWidth = 0.045;
    c.beginPath();
    c.moveTo(-len / 2, 0);
    c.lineTo(len / 2 - 0.15, 0);
    c.stroke();
    c.fillStyle = "#34363a";
    if (kind === "shovel") c.fillRect(len / 2 - 0.2, -0.08, 0.24, 0.16);
    else if (kind === "axe") c.fillRect(len / 2 - 0.18, -0.1, 0.1, 0.2);
    else c.fillRect(len / 2 - 0.16, -0.17, 0.07, 0.34);
  }
  c.restore();
}

// ------------------------------------------------------------------ Lackierung

interface Paint {
  base: string;
  light: string;
  dark: string;
  camo: { color: string; share: number }[];
  /** dunkle Trennlinien zwischen den Farbfeldern (polnisch) */
  lines: boolean;
}

const PAINT: Record<Nation, Paint> = {
  DE: { base: "#4d545b", light: "#646c73", dark: "#2c3135", camo: [{ color: "rgba(92,76,58,0.85)", share: 0.16 }], lines: false },
  PL: {
    base: "#8f8458",
    light: "#a89c6c",
    dark: "#3a3625",
    camo: [
      { color: "#56603a", share: 0.3 },
      { color: "#6b5038", share: 0.22 },
    ],
    lines: true,
  },
};

/** Tarnflecken über die bereits gezeichnete Farbschicht (source-atop) */
function applyCamo(c: Ctx, p: Paint, seed: number, w: number, h: number) {
  const r = rand(seed);
  c.save();
  c.globalCompositeOperation = "source-atop";
  for (const cm of p.camo) {
    const n = Math.round(3 + cm.share * 10);
    for (let i = 0; i < n; i++) {
      const cx = (r() - 0.5) * w, cy = (r() - 0.5) * h;
      const rad = (0.35 + r() * 0.5) * Math.sqrt(cm.share) * Math.min(w, h) * 0.95;
      const k = 8;
      const pts: P[] = [];
      for (let j = 0; j < k; j++) {
        const a = (j / k) * Math.PI * 2;
        const rr2 = rad * (0.6 + r() * 0.7);
        pts.push([cx + Math.cos(a) * rr2 * 1.6, cy + Math.sin(a) * rr2]);
      }
      // weiche Kurve durch die Mittelpunkte
      c.beginPath();
      for (let j = 0; j <= k; j++) {
        const a = pts[j % k], b = pts[(j + 1) % k];
        const mx = (a[0] + b[0]) / 2, my = (a[1] + b[1]) / 2;
        if (j === 0) c.moveTo(mx, my);
        else c.quadraticCurveTo(a[0], a[1], mx, my);
      }
      c.closePath();
      c.fillStyle = cm.color;
      c.fill();
      if (p.lines) {
        c.strokeStyle = "rgba(25,22,15,0.7)";
        c.lineWidth = 0.03;
        c.stroke();
      }
    }
  }
  c.restore();
}

/** Lichtkante: Blechkanten oben heller, unten dunkler */
function plate(c: Ctx, pts: P[], fill: string, edge = 0.04) {
  poly(c, pts);
  c.fillStyle = fill;
  c.fill();
  c.strokeStyle = "rgba(0,0,0,0.55)";
  c.lineWidth = edge;
  c.stroke();
}

function bevel(c: Ctx, pts: P[]) {
  poly(c, pts);
  const b = pts.reduce((a, [x, y]) => [Math.min(a[0], x), Math.min(a[1], y), Math.max(a[2], x), Math.max(a[3], y)], [9, 9, -9, -9]);
  const g = c.createLinearGradient(b[0], b[1], b[2], b[3]);
  g.addColorStop(0, "rgba(255,255,255,0.12)");
  g.addColorStop(0.5, "rgba(255,255,255,0)");
  g.addColorStop(1, "rgba(0,0,0,0.18)");
  c.fillStyle = g;
  c.fill();
}

// ------------------------------------------------------------------ Modelle

interface Spec {
  len: number;
  wid: number;
  /** Turmdrehpunkt auf der Wanne */
  tx: number;
  ty: number;
  /** Ausdehnung des Turmbildes (inkl. Rohr) */
  trBack: number;
  trFront: number;
  trSide: number;
  muzzle: number;
  /** Ebenen der Wanne: running gear (unter der Farbe), paint (wird getarnt), detail (darüber) */
  gear: (c: Ctx) => void;
  paint: (c: Ctx) => void;
  detail: (c: Ctx) => void;
  /** Turm: paint und detail getrennt, Ursprung = Drehpunkt */
  tpaint?: (c: Ctx) => void;
  tdetail?: (c: Ctx) => void;
}

const SPECS: Record<string, Spec> = {
  // Panzer I Ausf. B: 4,42 x 2,06 m. Aufbau breiter als die Wanne, Turm rechts versetzt, zwei MG 13.
  pz1b: {
    len: 4.42, wid: 2.06, tx: 0.45, ty: 0.32, trBack: 0.75, trFront: 1.35, trSide: 0.75, muzzle: 1.15,
    gear(c) {
      track(c, -2.21, 2.21, -0.89, 0.28);
      track(c, -2.21, 2.21, 0.89, 0.28);
    },
    paint(c) {
      // Kettenabdeckungen
      plate(c, [[-2.0, -1.03], [1.85, -1.03], [2.05, -0.78], [-2.0, -0.78]], PAINT.DE.base, 0.03);
      plate(c, [[-2.0, 1.03], [1.85, 1.03], [2.05, 0.78], [-2.0, 0.78]], PAINT.DE.base, 0.03);
      // Bugplatte und Wanne
      plate(c, [[1.3, -0.72], [2.12, -0.62], [2.18, 0.62], [1.3, 0.72]], PAINT.DE.base);
      // Aufbau (über die Ketten hinausragend)
      plate(c, [[-0.55, -0.98], [1.3, -0.98], [1.45, -0.7], [1.45, 0.7], [1.3, 0.98], [-0.55, 0.98]], PAINT.DE.base);
      // Motordeck
      plate(c, [[-2.18, -0.72], [-0.55, -0.72], [-0.55, 0.72], [-2.18, 0.72]], PAINT.DE.base);
    },
    detail(c) {
      bevel(c, [[-0.55, -0.98], [1.3, -0.98], [1.45, -0.7], [1.45, 0.7], [1.3, 0.98], [-0.55, 0.98]]);
      hatch(c, 1.75, -0.32, 0.45, 0.42);
      hatch(c, 1.75, 0.32, 0.45, 0.42);
      // Fahrersehklappe links vorn am Aufbau
      c.fillStyle = "rgba(0,0,0,0.6)";
      c.fillRect(1.38, -0.55, 0.07, 0.28);
      grille(c, -1.85, -0.6, 0.9, 0.5, "y");
      grille(c, -1.85, 0.1, 0.9, 0.5, "y");
      hatch(c, -0.75, 0, 0.35, 1.1);
      tools(c, 0.3, -0.9, "shovel", 1.0);
      tools(c, -1.1, -0.9, "pick", 0.8);
      tools(c, -0.9, 0.9, "box", 0.7);
      c.fillStyle = "#2a2a28";
      rr(c, -2.3, -0.55, 0.18, 0.4, 0.06);
      c.fill();
      rr(c, -2.3, 0.15, 0.18, 0.4, 0.06);
      c.fill();
      c.fillStyle = "#e9e6d8";
      circle(c, 2.1, -0.82, 0.07);
      c.fill();
    },
    tpaint(c) {
      plate(c, [[-0.62, -0.42], [-0.35, -0.66], [0.45, -0.66], [0.66, -0.4], [0.66, 0.4], [0.45, 0.66], [-0.35, 0.66], [-0.62, 0.42]], PAINT.DE.base);
    },
    tdetail(c) {
      bevel(c, [[-0.62, -0.42], [-0.35, -0.66], [0.45, -0.66], [0.66, -0.4], [0.66, 0.4], [0.45, 0.66], [-0.35, 0.66], [-0.62, 0.42]]);
      c.fillStyle = "#2b2f33";
      c.fillRect(0.55, -0.32, 0.18, 0.64);
      barrel(c, 0.7, 0.45, 0.06, -0.13);
      barrel(c, 0.7, 0.45, 0.06, 0.13);
      hatch(c, -0.18, 0, 0.55, 0.62);
      c.strokeStyle = "rgba(0,0,0,0.5)";
      c.lineWidth = 0.025;
      c.beginPath();
      c.moveTo(-0.18, -0.31);
      c.lineTo(-0.18, 0.31);
      c.stroke();
    },
  },

  // Panzer II Ausf. C: 4,81 x 2,22 m. Gerundeter Bug, Turm leicht links, 2 cm KwK 30 mit MG 34 links daneben.
  pz2c: {
    len: 4.81, wid: 2.22, tx: 0.35, ty: -0.12, trBack: 0.9, trFront: 2.1, trSide: 0.8, muzzle: 1.95,
    gear(c) {
      track(c, -2.4, 2.3, -0.96, 0.3);
      track(c, -2.4, 2.3, 0.96, 0.3);
    },
    paint(c) {
      plate(c, [[-2.3, -1.11], [1.9, -1.11], [2.2, -0.82], [-2.3, -0.82]], PAINT.DE.base, 0.03);
      plate(c, [[-2.3, 1.11], [1.9, 1.11], [2.2, 0.82], [-2.3, 0.82]], PAINT.DE.base, 0.03);
      // gerundeter Bug
      c.beginPath();
      c.moveTo(1.4, -0.8);
      c.lineTo(1.9, -0.8);
      c.quadraticCurveTo(2.42, 0, 1.9, 0.8);
      c.lineTo(1.4, 0.8);
      c.closePath();
      c.fillStyle = PAINT.DE.base;
      c.fill();
      c.strokeStyle = "rgba(0,0,0,0.55)";
      c.lineWidth = 0.04;
      c.stroke();
      plate(c, [[-0.5, -1.05], [1.4, -1.05], [1.55, -0.8], [1.55, 0.8], [1.4, 1.05], [-0.5, 1.05]], PAINT.DE.base);
      plate(c, [[-2.38, -0.8], [-0.5, -0.8], [-0.5, 0.8], [-2.38, 0.8]], PAINT.DE.base);
    },
    detail(c) {
      bevel(c, [[-0.5, -1.05], [1.4, -1.05], [1.55, -0.8], [1.55, 0.8], [1.4, 1.05], [-0.5, 1.05]]);
      hatch(c, 1.85, -0.35, 0.4, 0.45);
      hatch(c, 1.85, 0.35, 0.4, 0.45);
      c.fillStyle = "rgba(0,0,0,0.6)";
      c.fillRect(1.48, -0.6, 0.07, 0.3);
      c.fillRect(1.48, 0.35, 0.07, 0.22);
      grille(c, -2.15, -0.7, 0.75, 0.42, "x");
      grille(c, -2.15, 0.28, 0.75, 0.42, "x");
      hatch(c, -1.0, -0.3, 0.7, 0.5);
      hatch(c, -1.0, 0.3, 0.7, 0.5);
      tools(c, 0.2, -1.0, "shovel", 1.05);
      tools(c, -1.3, -0.97, "cable", 1.2);
      tools(c, 0.5, 0.97, "box", 0.8);
      tools(c, -1.1, 0.97, "jack");
      c.fillStyle = "#2b2b29";
      rr(c, -2.55, -0.5, 0.2, 1.0, 0.08);
      c.fill();
      c.fillStyle = "#e9e6d8";
      circle(c, 2.05, -0.95, 0.07);
      c.fill();
    },
    tpaint(c) {
      c.beginPath();
      c.moveTo(-0.8, -0.55);
      c.lineTo(0.4, -0.7);
      c.quadraticCurveTo(0.85, -0.6, 0.85, 0);
      c.quadraticCurveTo(0.85, 0.6, 0.4, 0.7);
      c.lineTo(-0.8, 0.55);
      c.closePath();
      c.fillStyle = PAINT.DE.base;
      c.fill();
      c.strokeStyle = "rgba(0,0,0,0.55)";
      c.lineWidth = 0.04;
      c.stroke();
    },
    tdetail(c) {
      bevel(c, [[-0.8, -0.6], [0.8, -0.6], [0.8, 0.6], [-0.8, 0.6]]);
      c.fillStyle = "#2c3034";
      rr(c, 0.62, -0.32, 0.3, 0.5, 0.06);
      c.fill();
      barrel(c, 0.85, 1.15, 0.09, 0, "flash");
      barrel(c, 0.85, 0.35, 0.05, -0.2);
      hatch(c, -0.35, 0, 0.6, 0.6);
      c.fillStyle = "rgba(0,0,0,0.5)";
      c.fillRect(0.2, -0.5, 0.12, 0.06);
      c.fillRect(0.2, 0.44, 0.12, 0.06);
    },
  },

  // Panzer 38(t) Ausf. A: 4,61 x 2,14 m. Genietet, Turm mit Kuppel hinten links, MG im eigenen Lager rechts
  // der Kanone, Bug-MG links in Kugelblende, Fahrer rechts.
  pz38t: {
    len: 4.61, wid: 2.14, tx: 0.35, ty: 0, trBack: 1.0, trFront: 1.9, trSide: 0.85, muzzle: 1.75,
    gear(c) {
      track(c, -2.3, 2.25, -0.93, 0.29);
      track(c, -2.3, 2.25, 0.93, 0.29);
    },
    paint(c) {
      plate(c, [[-2.2, -1.07], [1.95, -1.07], [2.25, -0.8], [-2.2, -0.8]], PAINT.DE.base, 0.03);
      plate(c, [[-2.2, 1.07], [1.95, 1.07], [2.25, 0.8], [-2.2, 0.8]], PAINT.DE.base, 0.03);
      plate(c, [[1.45, -0.8], [2.18, -0.72], [2.25, 0.72], [1.45, 0.8]], PAINT.DE.base);
      plate(c, [[-0.55, -0.95], [1.45, -0.95], [1.45, 0.95], [-0.55, 0.95]], PAINT.DE.base);
      plate(c, [[-2.3, -0.8], [-0.55, -0.8], [-0.55, 0.8], [-2.3, 0.8]], PAINT.DE.base);
    },
    detail(c) {
      bevel(c, [[-0.55, -0.95], [1.45, -0.95], [1.45, 0.95], [-0.55, 0.95]]);
      rivets(c, [[-0.5, -0.9], [1.4, -0.9], [1.4, 0.9], [-0.5, 0.9]]);
      rivets(c, [[1.5, -0.75], [2.15, -0.68]]);
      rivets(c, [[1.5, 0.75], [2.15, 0.68]]);
      // Bug-MG links in Kugelblende, Fahrersehklappe rechts
      c.fillStyle = "#2b2f33";
      circle(c, 1.47, -0.42, 0.13);
      c.fill();
      barrel(c, 1.5, 0.35, 0.05, -0.42);
      c.fillStyle = "rgba(0,0,0,0.65)";
      c.fillRect(1.43, 0.25, 0.07, 0.35);
      hatch(c, 1.9, 0, 0.45, 0.9);
      grille(c, -2.1, -0.65, 1.0, 1.3, "x", 0.08);
      hatch(c, -0.85, -0.38, 0.45, 0.6);
      hatch(c, -0.85, 0.38, 0.45, 0.6);
      tools(c, 0.4, -1.0, "box", 1.0);
      tools(c, -1.0, -1.0, "shovel", 0.95);
      tools(c, 0.3, 1.0, "pick", 0.85);
      tools(c, -1.2, 1.0, "axe", 0.6);
      c.fillStyle = "#2b2b29";
      rr(c, -2.48, -0.7, 0.18, 1.4, 0.08);
      c.fill();
      c.fillStyle = "#e9e6d8";
      circle(c, 2.1, -0.9, 0.07);
      c.fill();
      // Antennenfuss rechts hinten
      c.fillStyle = "#111";
      circle(c, -0.45, 1.0, 0.05);
      c.fill();
    },
    tpaint(c) {
      plate(c, [[-0.95, -0.55], [-0.75, -0.78], [0.6, -0.78], [0.8, -0.55], [0.8, 0.55], [0.6, 0.78], [-0.75, 0.78], [-0.95, 0.55]], PAINT.DE.base);
    },
    tdetail(c) {
      bevel(c, [[-0.95, -0.55], [-0.75, -0.78], [0.6, -0.78], [0.8, -0.55], [0.8, 0.55], [0.6, 0.78], [-0.75, 0.78], [-0.95, 0.55]]);
      rivets(c, [[-0.9, -0.5], [-0.72, -0.73], [0.58, -0.73], [0.75, -0.5], [0.75, 0.5], [0.58, 0.73], [-0.72, 0.73], [-0.9, 0.5]], 0.14);
      c.fillStyle = "#2b2f33";
      rr(c, 0.7, -0.22, 0.28, 0.44, 0.08);
      c.fill();
      // Rückstossführung der 3,7 cm KwK 38(t)
      c.fillStyle = "#3a3f3e";
      rr(c, 0.92, -0.09, 0.3, 0.18, 0.05);
      c.fill();
      barrel(c, 1.15, 0.6, 0.075, 0);
      c.fillStyle = "#2b2f33";
      circle(c, 0.82, 0.32, 0.1);
      c.fill();
      barrel(c, 0.85, 0.3, 0.05, 0.32);
      cupola(c, -0.45, -0.3, 0.3, 6);
      hatch(c, -0.25, 0.35, 0.45, 0.35);
    },
  },

  // Panzer IV Ausf. B: 5,92 x 2,83 m. Gerade Bugplatte ohne Bug-MG, Turm leicht nach links versetzt,
  // Kuppel hinten mittig, kurze 7,5 cm KwK 37 L/24.
  pz4b: {
    len: 5.92, wid: 2.83, tx: 0.2, ty: -0.08, trBack: 1.3, trFront: 2.3, trSide: 1.05, muzzle: 2.15,
    gear(c) {
      track(c, -2.95, 2.9, -1.21, 0.38, 0.14);
      track(c, -2.95, 2.9, 1.21, 0.38, 0.14);
    },
    paint(c) {
      plate(c, [[-2.9, -1.42], [2.45, -1.42], [2.85, -1.05], [-2.9, -1.05]], PAINT.DE.base, 0.03);
      plate(c, [[-2.9, 1.42], [2.45, 1.42], [2.85, 1.05], [-2.9, 1.05]], PAINT.DE.base, 0.03);
      plate(c, [[1.8, -1.05], [2.88, -0.98], [2.9, 0.98], [1.8, 1.05]], PAINT.DE.base);
      plate(c, [[-0.9, -1.35], [1.8, -1.35], [1.8, 1.35], [-0.9, 1.35]], PAINT.DE.base);
      plate(c, [[-2.95, -1.05], [-0.9, -1.05], [-0.9, 1.05], [-2.95, 1.05]], PAINT.DE.base);
    },
    detail(c) {
      bevel(c, [[-0.9, -1.35], [1.8, -1.35], [1.8, 1.35], [-0.9, 1.35]]);
      // Fahrersehklappe links, Funker rechts (Ausf. B ohne Bug-MG)
      c.fillStyle = "rgba(0,0,0,0.65)";
      c.fillRect(1.72, -0.85, 0.08, 0.42);
      c.fillRect(1.74, 0.55, 0.06, 0.2);
      hatch(c, 2.35, -0.45, 0.5, 0.6);
      hatch(c, 2.35, 0.45, 0.5, 0.6);
      hatch(c, 1.35, -0.85, 0.55, 0.45);
      hatch(c, 1.35, 0.85, 0.55, 0.45);
      // Motordeck: Motor rechts versetzt, zwei grosse Luken, Lüfter seitlich
      hatch(c, -1.75, -0.45, 1.1, 0.75);
      hatch(c, -1.75, 0.45, 1.1, 0.75);
      grille(c, -2.75, -0.95, 0.55, 0.4, "x");
      grille(c, -2.75, 0.55, 0.55, 0.4, "x");
      tools(c, 0.6, -1.25, "box", 1.2);
      tools(c, -0.8, -1.25, "shovel", 1.1);
      tools(c, -2.1, -1.25, "cable", 1.2);
      tools(c, 0.9, 1.25, "pick", 1.0);
      tools(c, -0.5, 1.25, "jack");
      tools(c, -1.8, 1.25, "box", 0.9);
      // Antennenwanne rechts
      c.fillStyle = "rgba(0,0,0,0.35)";
      c.fillRect(-0.8, 1.36, 2.4, 0.06);
      // Auspufftopf hinten links quer
      c.fillStyle = "#2a2a28";
      rr(c, -3.15, -1.0, 0.24, 1.0, 0.1);
      c.fill();
      c.fillStyle = "#3a3a36";
      rr(c, -3.1, 0.25, 0.16, 0.45, 0.07);
      c.fill();
      c.fillStyle = "#e9e6d8";
      circle(c, 2.6, -1.25, 0.08);
      c.fill();
    },
    tpaint(c) {
      plate(c, [[-1.25, -0.72], [-1.05, -0.98], [0.75, -0.98], [1.0, -0.8], [1.0, 0.8], [0.75, 0.98], [-1.05, 0.98], [-1.25, 0.72]], PAINT.DE.base);
    },
    tdetail(c) {
      bevel(c, [[-1.25, -0.72], [-1.05, -0.98], [0.75, -0.98], [1.0, -0.8], [1.0, 0.8], [0.75, 0.98], [-1.05, 0.98], [-1.25, 0.72]]);
      // Seitenluken
      c.strokeStyle = "rgba(0,0,0,0.45)";
      c.lineWidth = 0.03;
      c.strokeRect(-0.2, -0.98, 0.6, 0.1);
      c.strokeRect(-0.2, 0.88, 0.6, 0.1);
      c.fillStyle = "#2b2f33";
      rr(c, 0.9, -0.42, 0.25, 0.84, 0.05);
      c.fill();
      barrel(c, 1.1, 1.05, 0.19, 0);
      barrel(c, 1.1, 0.25, 0.05, -0.3);
      cupola(c, -0.82, 0, 0.36, 8);
      c.fillStyle = "rgba(0,0,0,0.4)";
      circle(c, 0.35, 0.45, 0.07);
      c.fill();
      hatch(c, 0.35, -0.45, 0.3, 0.3);
    },
  },

  // 7TP jw (jednowieżowy): 4,6 x 2,43 m. Vickers-Fahrwerk, Saurer-Diesel vorn links unter erhöhtem Deck,
  // Fahrer vorn rechts, Bofors-Turm mit Funkerker hinten.
  "7tp": {
    len: 4.6, wid: 2.43, tx: -0.45, ty: 0.05, trBack: 1.25, trFront: 1.85, trSide: 0.85, muzzle: 1.7,
    gear(c) {
      track(c, -2.3, 2.3, -1.06, 0.27);
      track(c, -2.3, 2.3, 1.06, 0.27);
    },
    paint(c) {
      const p = PAINT.PL.base;
      plate(c, [[-2.2, -1.2], [1.95, -1.2], [2.25, -0.93], [-2.2, -0.93]], p, 0.03);
      plate(c, [[-2.2, 1.2], [1.95, 1.2], [2.25, 0.93], [-2.2, 0.93]], p, 0.03);
      plate(c, [[-2.3, -0.92], [1.7, -0.92], [2.28, -0.55], [2.28, 0.55], [1.7, 0.92], [-2.3, 0.92]], p);
      // erhöhter Motorraum links vorn
      plate(c, [[-0.2, -0.95], [1.7, -0.95], [1.95, -0.7], [1.95, -0.05], [-0.2, -0.05]], p);
    },
    detail(c) {
      bevel(c, [[-0.2, -0.95], [1.7, -0.95], [1.95, -0.7], [1.95, -0.05], [-0.2, -0.05]]);
      rivets(c, [[-2.25, -0.88], [1.68, -0.88], [2.24, -0.52]], 0.15);
      rivets(c, [[-2.25, 0.88], [1.68, 0.88], [2.24, 0.52]], 0.15);
      grille(c, 0.0, -0.85, 1.6, 0.7, "y", 0.08);
      // Fahrerhaube rechts vorn mit Sehklappe
      c.fillStyle = "rgba(255,255,255,0.08)";
      rr(c, 1.15, 0.12, 0.75, 0.6, 0.08);
      c.fill();
      c.strokeStyle = "rgba(0,0,0,0.55)";
      c.lineWidth = 0.035;
      c.stroke();
      c.fillStyle = "rgba(0,0,0,0.7)";
      c.fillRect(1.82, 0.25, 0.07, 0.32);
      // Auspuff links hinten auf dem Kotflügel
      c.fillStyle = "#2b2a27";
      rr(c, -1.9, -1.2, 1.2, 0.2, 0.08);
      c.fill();
      grille(c, -2.15, -0.5, 0.45, 1.0, "x");
      tools(c, 0.4, 1.08, "box", 0.9);
      tools(c, -1.0, 1.08, "shovel", 0.9);
      c.fillStyle = "#e9e6d8";
      circle(c, 2.15, 0.85, 0.07);
      c.fill();
    },
    tpaint(c) {
      // Bofors-Turm: gerundete Front, langer Erker
      c.beginPath();
      c.moveTo(-1.15, -0.5);
      c.lineTo(-0.5, -0.72);
      c.lineTo(0.35, -0.72);
      c.quadraticCurveTo(0.82, -0.6, 0.82, 0);
      c.quadraticCurveTo(0.82, 0.6, 0.35, 0.72);
      c.lineTo(-0.5, 0.72);
      c.lineTo(-1.15, 0.5);
      c.closePath();
      c.fillStyle = PAINT.PL.base;
      c.fill();
      c.strokeStyle = "rgba(0,0,0,0.55)";
      c.lineWidth = 0.04;
      c.stroke();
    },
    tdetail(c) {
      bevel(c, [[-1.15, -0.72], [0.82, -0.72], [0.82, 0.72], [-1.15, 0.72]]);
      c.fillStyle = "#30332c";
      rr(c, 0.62, -0.25, 0.32, 0.5, 0.08);
      c.fill();
      barrel(c, 0.9, 0.8, 0.075, 0, "flash");
      barrel(c, 0.85, 0.3, 0.05, 0.3);
      hatch(c, -0.2, 0.15, 0.55, 0.55);
      // Gundlach-Winkelspiegel
      c.fillStyle = "#1d1d1a";
      c.fillRect(-0.15, -0.5, 0.22, 0.14);
      c.fillStyle = "rgba(160,190,200,0.6)";
      c.fillRect(0.02, -0.48, 0.04, 0.1);
      hatch(c, -0.85, 0, 0.35, 0.6);
    },
  },

  // TKS: 2,56 x 1,76 m. Zwei Panzerhauben (Fahrer links, Schütze rechts), MG vorn rechts, Motor mittig.
  tks: {
    len: 2.56, wid: 1.76, tx: 0, ty: 0, trBack: 0, trFront: 0, trSide: 0, muzzle: 0,
    gear(c) {
      track(c, -1.28, 1.28, -0.74, 0.26, 0.11);
      track(c, -1.28, 1.28, 0.74, 0.26, 0.11);
    },
    paint(c) {
      const p = PAINT.PL.base;
      plate(c, [[-1.25, -0.6], [0.75, -0.6], [1.25, -0.42], [1.25, 0.42], [0.75, 0.6], [-1.25, 0.6]], p);
      plate(c, [[0.05, -0.6], [0.7, -0.6], [0.75, -0.08], [0.05, -0.08]], p);
      plate(c, [[0.05, 0.08], [0.7, 0.08], [0.75, 0.6], [0.05, 0.6]], p);
    },
    detail(c) {
      bevel(c, [[0.05, -0.6], [0.75, -0.6], [0.75, -0.08], [0.05, -0.08]]);
      bevel(c, [[0.05, 0.08], [0.75, 0.08], [0.75, 0.6], [0.05, 0.6]]);
      rivets(c, [[-1.2, -0.56], [0.73, -0.56], [1.2, -0.4]], 0.11);
      rivets(c, [[-1.2, 0.56], [0.73, 0.56], [1.2, 0.4]], 0.11);
      c.fillStyle = "rgba(0,0,0,0.65)";
      c.fillRect(0.68, -0.42, 0.06, 0.2);
      c.fillRect(0.68, 0.24, 0.06, 0.2);
      hatch(c, 0.35, -0.34, 0.38, 0.32);
      hatch(c, 0.35, 0.34, 0.38, 0.32);
      grille(c, -1.15, -0.48, 0.9, 0.96, "x", 0.08);
      c.fillStyle = "#2a2a27";
      circle(c, 0.77, 0.32, 0.09);
      c.fill();
      barrel(c, 0.78, 0.4, 0.05, 0.32);
      c.fillStyle = "#e9e6d8";
      circle(c, 1.15, -0.5, 0.06);
      c.fill();
    },
  },

  // TKS mit 20-mm-Maschinenkanone wz. 38 FK (etwa 24 Stück umgebaut)
  tks20: {
    len: 2.56, wid: 1.76, tx: 0, ty: 0, trBack: 0, trFront: 0, trSide: 0, muzzle: 0,
    gear(c) {
      SPECS.tks.gear(c);
    },
    paint(c) {
      SPECS.tks.paint(c);
    },
    detail(c) {
      SPECS.tks.detail(c);
      c.fillStyle = "#2a2a27";
      rr(c, 0.68, 0.2, 0.22, 0.24, 0.05);
      c.fill();
      barrel(c, 0.85, 1.05, 0.075, 0.32, "flash");
    },
  },

  // Sd.Kfz. 222: 4,8 x 1,95 m. Abgeschrägte Panzerwanne, offener zehneckiger Turm mit Drahtgitter
  // gegen Handgranaten, 2 cm KwK 30 und MG 34 auf gemeinsamer Lafette.
  sdkfz222: {
    len: 4.8, wid: 1.95, tx: -0.1, ty: 0, trBack: 0.85, trFront: 1.75, trSide: 0.85, muzzle: 1.6,
    gear(c) {
      for (const x of [1.35, -1.35]) for (const y of [-0.82, 0.82]) tyre(c, x, y, 0.95, 0.26);
    },
    paint(c) {
      const p = PAINT.DE.base;
      // Kotflügel
      for (const x of [1.35, -1.35]) for (const s of [-1, 1]) plate(c, [[x - 0.55, s * 0.98], [x + 0.55, s * 0.98], [x + 0.6, s * 0.72], [x - 0.6, s * 0.72]], p, 0.03);
      // Wanne: Bug spitz zulaufend
      plate(c, [[-2.4, -0.62], [-1.9, -0.86], [1.2, -0.86], [2.25, -0.4], [2.4, 0], [2.25, 0.4], [1.2, 0.86], [-1.9, 0.86], [-2.4, 0.62]], p);
    },
    detail(c) {
      bevel(c, [[-2.4, -0.62], [-1.9, -0.86], [1.2, -0.86], [2.25, -0.4], [2.4, 0], [2.25, 0.4], [1.2, 0.86], [-1.9, 0.86], [-2.4, 0.62]]);
      c.strokeStyle = "rgba(0,0,0,0.4)";
      c.lineWidth = 0.03;
      c.beginPath();
      c.moveTo(1.2, -0.86);
      c.lineTo(1.0, 0);
      c.lineTo(1.2, 0.86);
      c.stroke();
      hatch(c, 1.7, 0, 0.6, 0.55);
      c.fillStyle = "rgba(0,0,0,0.65)";
      c.fillRect(1.05, -0.45, 0.07, 0.3);
      c.fillRect(1.05, 0.15, 0.07, 0.3);
      grille(c, -2.25, -0.5, 0.7, 1.0, "x");
      hatch(c, -1.25, 0, 0.5, 0.9);
      tools(c, 0.3, -0.84, "shovel", 0.8);
      tools(c, 0.3, 0.84, "box", 0.7);
      c.fillStyle = "#e9e6d8";
      circle(c, 2.05, -0.62, 0.07);
      c.fill();
      circle(c, 2.05, 0.62, 0.07);
      c.fill();
    },
    tpaint(c) {
      c.beginPath();
      for (let i = 0; i < 10; i++) {
        const a = (i / 10) * Math.PI * 2 + Math.PI / 10;
        c.lineTo(Math.cos(a) * 0.78, Math.sin(a) * 0.78);
      }
      c.closePath();
      c.fillStyle = PAINT.DE.base;
      c.fill();
      c.strokeStyle = "rgba(0,0,0,0.6)";
      c.lineWidth = 0.05;
      c.stroke();
    },
    tdetail(c) {
      // offener Innenraum
      c.fillStyle = "#1e2124";
      c.beginPath();
      for (let i = 0; i < 10; i++) {
        const a = (i / 10) * Math.PI * 2 + Math.PI / 10;
        c.lineTo(Math.cos(a) * 0.68, Math.sin(a) * 0.68);
      }
      c.closePath();
      c.fill();
      // Waffen auf Lafette
      c.fillStyle = "#3a3e40";
      rr(c, -0.35, -0.22, 0.75, 0.44, 0.06);
      c.fill();
      barrel(c, 0.3, 1.25, 0.085, -0.08, "flash");
      barrel(c, 0.3, 0.55, 0.05, 0.14);
      // Besatzung
      c.fillStyle = "#4a5146";
      circle(c, -0.35, -0.35, 0.16);
      c.fill();
      circle(c, -0.35, 0.33, 0.16);
      c.fill();
      // Drahtgitter, zwei Klappen
      c.strokeStyle = "rgba(170,175,170,0.55)";
      c.lineWidth = 0.018;
      for (let k = -0.7; k <= 0.7; k += 0.09) {
        c.beginPath();
        c.moveTo(k, -0.7);
        c.lineTo(k, 0.7);
        c.moveTo(-0.7, k);
        c.lineTo(0.7, k);
        c.stroke();
      }
      c.strokeStyle = "rgba(40,42,40,0.9)";
      c.lineWidth = 0.05;
      c.beginPath();
      c.moveTo(-0.72, 0);
      c.lineTo(0.72, 0);
      c.stroke();
    },
  },

  // Samochód pancerny wz. 34: 3,62 x 1,91 m. Genietet, Motor vorn mit Kühlerjalousie, runder Turm hinten.
  wz34: {
    len: 3.62, wid: 1.91, tx: -0.55, ty: 0, trBack: 0.65, trFront: 1.15, trSide: 0.65, muzzle: 1.0,
    gear(c) {
      for (const x of [1.0, -1.05]) for (const y of [-0.8, 0.8]) tyre(c, x, y, 0.8, 0.24);
    },
    paint(c) {
      const p = PAINT.PL.base;
      for (const x of [1.0, -1.05]) for (const s of [-1, 1]) plate(c, [[x - 0.48, s * 0.95], [x + 0.48, s * 0.95], [x + 0.52, s * 0.7], [x - 0.52, s * 0.7]], p, 0.03);
      plate(c, [[-1.8, -0.75], [0.6, -0.78], [1.55, -0.58], [1.8, -0.45], [1.8, 0.45], [1.55, 0.58], [0.6, 0.78], [-1.8, 0.75]], p);
    },
    detail(c) {
      bevel(c, [[-1.8, -0.75], [0.6, -0.78], [1.55, -0.58], [1.8, -0.45], [1.8, 0.45], [1.55, 0.58], [0.6, 0.78], [-1.8, 0.75]]);
      rivets(c, [[-1.75, -0.7], [0.58, -0.73], [1.52, -0.54]], 0.12);
      rivets(c, [[-1.75, 0.7], [0.58, 0.73], [1.52, 0.54]], 0.12);
      grille(c, 1.0, -0.45, 0.7, 0.9, "x", 0.07);
      c.fillStyle = "rgba(0,0,0,0.7)";
      c.fillRect(0.58, -0.45, 0.07, 0.3);
      c.fillRect(0.58, 0.15, 0.07, 0.3);
      hatch(c, 0.2, 0, 0.45, 0.7);
      c.fillStyle = "#e9e6d8";
      circle(c, 1.7, -0.55, 0.06);
      c.fill();
      circle(c, 1.7, 0.55, 0.06);
      c.fill();
    },
    tpaint(c) {
      circle(c, 0, 0, 0.55);
      c.fillStyle = PAINT.PL.base;
      c.fill();
      c.strokeStyle = "rgba(0,0,0,0.6)";
      c.lineWidth = 0.04;
      c.stroke();
    },
    tdetail(c) {
      const g = c.createRadialGradient(-0.15, -0.15, 0.05, 0, 0, 0.55);
      g.addColorStop(0, "rgba(255,255,255,0.2)");
      g.addColorStop(1, "rgba(0,0,0,0.2)");
      c.fillStyle = g;
      circle(c, 0, 0, 0.55);
      c.fill();
      rivets(c, Array.from({ length: 17 }, (_, i) => [Math.cos((i / 16) * Math.PI * 2) * 0.5, Math.sin((i / 16) * Math.PI * 2) * 0.5] as P), 0.13);
      c.fillStyle = "#2a2a27";
      rr(c, 0.45, -0.12, 0.2, 0.24, 0.05);
      c.fill();
      barrel(c, 0.6, 0.4, 0.055, 0);
      hatch(c, -0.1, 0, 0.42, 0.42, true);
    },
  },
};

// ------------------------------------------------------------------ Geschütze

interface GunSpec {
  /** Rohrlänge ab Schild und Kaliber in m */
  barrel: number;
  bore: number;
  /** Spreizlafette oder Kastenlafette */
  trail: "split" | "box";
  trailLen: number;
  wheel: number;
  /** Holzspeichenräder (ältere Modelle) */
  wood: boolean;
  shieldW: number;
  tip: "none" | "brake" | "flash";
  /** Wiege mit Rohrrücklauf */
  cradle: number;
}

const GUNS: Record<string, GunSpec> = {
  // 3,7 cm PaK 36: Spreizlafette, niedriger Schild, Luftreifen
  pak36: { barrel: 1.66, bore: 0.075, trail: "split", trailLen: 2.2, wheel: 0.6, wood: false, shieldW: 1.4, tip: "none", cradle: 0.9 },
  // 37 mm wz. 36 (Bofors): ähnlich, etwas längeres Rohr
  bofors: { barrel: 1.7, bore: 0.075, trail: "split", trailLen: 2.3, wheel: 0.6, wood: false, shieldW: 1.35, tip: "none", cradle: 0.95 },
  // 10,5 cm leFH 18: Spreizlafette, grosse Stahlräder, breiter Schild
  lefh18: { barrel: 2.9, bore: 0.17, trail: "split", trailLen: 3.7, wheel: 1.3, wood: false, shieldW: 2.0, tip: "none", cradle: 1.9 },
  // 75 mm wz. 1897: Kastenlafette, Holzspeichenräder
  wz97: { barrel: 2.7, bore: 0.12, trail: "box", trailLen: 3.0, wheel: 1.35, wood: true, shieldW: 1.7, tip: "none", cradle: 2.0 },
  // 100 mm Haubitze wz. 1914/19 (Škoda): Kastenlafette, kurzes dickes Rohr
  wz1419: { barrel: 2.4, bore: 0.17, trail: "box", trailLen: 3.4, wheel: 1.3, wood: true, shieldW: 1.9, tip: "none", cradle: 1.6 },
};

function drawGun(c: Ctx, g: GunSpec, p: Paint, deployed: boolean) {
  const tl = g.trailLen, ww = g.wheel;
  const axleW = g.shieldW * 0.62;
  // Holme
  c.lineCap = "round";
  c.strokeStyle = p.dark;
  c.lineWidth = 0.16;
  c.beginPath();
  if (g.trail === "split" && deployed) {
    c.moveTo(0, -0.12);
    c.lineTo(-tl, -tl * 0.4);
    c.moveTo(0, 0.12);
    c.lineTo(-tl, tl * 0.4);
  } else if (g.trail === "split") {
    c.moveTo(0, -0.1);
    c.lineTo(-tl, -0.06);
    c.moveTo(0, 0.1);
    c.lineTo(-tl, 0.06);
  } else {
    c.moveTo(0, 0);
    c.lineTo(-tl, 0);
  }
  c.stroke();
  c.strokeStyle = p.base;
  c.lineWidth = 0.1;
  c.stroke();
  // Sporne
  c.fillStyle = "#2a2a28";
  if (g.trail === "split" && deployed) {
    c.fillRect(-tl - 0.15, -tl * 0.4 - 0.15, 0.25, 0.3);
    c.fillRect(-tl - 0.15, tl * 0.4 - 0.15, 0.25, 0.3);
  } else c.fillRect(-tl - 0.2, -0.18, 0.3, 0.36);
  // Achse und Räder
  c.fillStyle = "#2b2b29";
  c.fillRect(-0.06, -axleW - 0.05, 0.12, axleW * 2 + 0.1);
  for (const s of [-1, 1]) {
    if (g.wood) {
      c.fillStyle = "#5e4630";
      rr(c, -ww / 2, s * axleW - 0.07, ww, 0.14, 0.05);
      c.fill();
      c.fillStyle = "#2d2a26";
      c.fillRect(-ww / 2, s * axleW - 0.07, 0.06, 0.14);
      c.fillRect(ww / 2 - 0.06, s * axleW - 0.07, 0.06, 0.14);
    } else tyre(c, 0, s * axleW, ww, 0.2);
  }
  // Wiege und Rohr
  c.fillStyle = p.dark;
  rr(c, -g.cradle * 0.5, -g.bore * 1.4, g.cradle, g.bore * 2.8, 0.05);
  c.fill();
  barrel(c, 0.1, g.barrel, g.bore * 1.25, 0, g.tip);
  // Schild (gebogen)
  c.fillStyle = p.base;
  c.beginPath();
  c.moveTo(0.18, -g.shieldW / 2);
  c.quadraticCurveTo(0.38, 0, 0.18, g.shieldW / 2);
  c.lineTo(0.08, g.shieldW / 2);
  c.quadraticCurveTo(0.28, 0, 0.08, -g.shieldW / 2);
  c.closePath();
  c.fill();
  c.strokeStyle = "rgba(0,0,0,0.6)";
  c.lineWidth = 0.03;
  c.stroke();
  // Visieröffnung
  c.fillStyle = "#111";
  c.fillRect(0.12, -0.32, 0.1, 0.12);
}

// ------------------------------------------------------------------ Zwischenspeicher

const cache = new Map<string, ModelImage>();

function canvas(wm: number, hm: number): [HTMLCanvasElement, Ctx] {
  const cv = document.createElement("canvas");
  cv.width = Math.ceil(wm * RES);
  cv.height = Math.ceil(hm * RES);
  const c = cv.getContext("2d")!;
  return [cv, c];
}

function burn(c: Ctx) {
  c.save();
  c.globalCompositeOperation = "source-atop";
  c.fillStyle = "rgba(25,20,16,0.78)";
  c.fillRect(-10, -10, 20, 20);
  c.globalCompositeOperation = "source-atop";
  const r = rand(77);
  for (let i = 0; i < 14; i++) {
    c.fillStyle = r() > 0.5 ? "rgba(90,55,30,0.35)" : "rgba(10,8,6,0.4)";
    circle(c, (r() - 0.5) * 4, (r() - 0.5) * 2, 0.2 + r() * 0.5);
    c.fill();
  }
  c.restore();
}

/** Bild eines Fahrzeugs (variant = Tarnmuster, wreck = ausgebrannt) */
export function vehicleImage(model: string, side: Nation, variant: number, wreck: boolean): ModelImage | null {
  const sp = SPECS[model];
  if (!sp) return null;
  const key = `${model}|${side}|${variant % 4}|${wreck ? 1 : 0}`;
  const hit = cache.get(key);
  if (hit) return hit;
  const p = PAINT[side];
  const W = sp.len + 0.8, H = sp.wid + 0.6;
  // Wanne
  const [hull, c] = canvas(W, H);
  c.scale(RES, RES);
  c.translate(W / 2, H / 2);
  sp.gear(c);
  const [lay, lc] = canvas(W, H);
  lc.scale(RES, RES);
  lc.translate(W / 2, H / 2);
  sp.paint(lc);
  applyCamo(lc, p, variant * 131 + model.length * 17, sp.len, sp.wid);
  if (wreck) burn(lc);
  c.save();
  c.setTransform(1, 0, 0, 1, 0, 0);
  c.drawImage(lay, 0, 0);
  c.restore();
  sp.detail(c);
  if (wreck) burn(c);
  // Schattenriss
  const [shadow, sc] = canvas(W, H);
  sc.drawImage(hull, 0, 0);
  sc.globalCompositeOperation = "source-in";
  sc.fillStyle = "rgba(0,0,0,1)";
  sc.fillRect(0, 0, shadow.width, shadow.height);

  let turret: HTMLCanvasElement | null = null;
  const tW = sp.trBack + sp.trFront, tH = sp.trSide * 2;
  if (sp.tpaint) {
    const [tc, t] = canvas(tW, tH);
    t.scale(RES, RES);
    t.translate(sp.trBack, sp.trSide);
    // Schatten des Turms auf die Wanne
    t.save();
    t.translate(0.08, 0.1);
    t.globalAlpha = 0.35;
    sp.tpaint(t);
    t.restore();
    t.save();
    t.globalCompositeOperation = "source-in";
    t.fillStyle = "rgba(0,0,0,0.35)";
    t.fillRect(-5, -5, 10, 10);
    t.restore();
    const [tl, tlc] = canvas(tW, tH);
    tlc.scale(RES, RES);
    tlc.translate(sp.trBack, sp.trSide);
    sp.tpaint(tlc);
    applyCamo(tlc, p, variant * 71 + 5, 2, 1.6);
    if (wreck) burn(tlc);
    t.save();
    t.setTransform(1, 0, 0, 1, 0, 0);
    t.drawImage(tl, 0, 0);
    t.restore();
    sp.tdetail?.(t);
    if (wreck) burn(t);
    turret = tc;
  }
  const img: ModelImage = { hull, shadow, turret, w: W, h: H, tx: sp.tx, ty: sp.ty, tcx: sp.trBack, tcy: sp.trSide, muzzle: sp.muzzle, len: sp.len, wid: sp.wid };
  cache.set(key, img);
  return img;
}

/** Bild eines Geschützes in Stellung oder marschbereit (Ursprung = Achse) */
export function gunImage(model: string, side: Nation, deployed: boolean): { img: HTMLCanvasElement; ox: number; oy: number; muzzle: number; spec: GunSpec } | null {
  const g = GUNS[model];
  if (!g) return null;
  const key = `gun|${model}|${side}|${deployed ? 1 : 0}`;
  const hit = cache.get(key) as unknown as { img: HTMLCanvasElement; ox: number; oy: number; muzzle: number; spec: GunSpec } | undefined;
  if (hit) return hit;
  const back = g.trailLen + 0.4, front = g.barrel + 0.5, side2 = Math.max(g.shieldW / 2, g.trail === "split" && deployed ? g.trailLen * 0.4 + 0.3 : 0.5) + 0.3;
  const [cv, c] = canvas(back + front, side2 * 2);
  c.scale(RES, RES);
  c.translate(back, side2);
  drawGun(c, g, PAINT[side], deployed);
  const out = { img: cv, ox: back, oy: side2, muzzle: g.barrel + 0.1, spec: g };
  cache.set(key, out as unknown as ModelImage);
  return out;
}

export const hasModel = (model: string | undefined) => !!model && (model in SPECS || model in GUNS);
