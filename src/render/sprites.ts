// Nahansicht: Fahrzeuge, Geschütze und Soldaten von oben.
// Alle Masse in Metern; der Kontext ist bereits auf Weltkoordinaten skaliert.
// Fahrzeuge werden um den Faktor S vergrössert gezeichnet, damit sie lesbar bleiben
// (wie in Company of Heroes sind die Figuren grösser als massstabsgetreu).

import type { Look, Nation } from "../data/types";

export const S = 2.8;
/** Soldaten und Pferde etwas weniger stark vergrössert */
export const MAN = 1.8;
/** Körpergrösse der Soldaten (stärker vergrössert, damit man sie erkennt) */
const BODY = 3.4;
/** Geschütze */
const GUN = 2.6;

interface Palette {
  hull: string;
  dark: string;
  camo: string[];
  uniform: string;
  helmet: string;
  gun: string;
}

const PAL: Record<Nation, Palette> = {
  // 1939: Panzergrau mit dunkelbraunen Flecken
  DE: { hull: "#58606a", dark: "#2f3439", camo: ["#6a5640"], uniform: "#5f6751", helmet: "#4a5146", gun: "#4f5650" },
  // polnisches Tarnschema 1936: Sand, Grün, Braun
  PL: { hull: "#76724a", dark: "#3c3a26", camo: ["#4f5e36", "#6e5236"], uniform: "#6f6b45", helmet: "#5a593a", gun: "#5c5d3c" },
};

export interface SpriteState {
  look: Look;
  side: Nation;
  id: number;
  x: number;
  y: number;
  heading: number;
  aim: number;
  /** verbleibende Mannschaft (weiche Ziele) */
  men: number;
  moving: boolean;
  firing: boolean;
  prone: boolean;
  time: number;
  wreck?: boolean;
}

const rnd = (a: number, b: number) => {
  let h = (a * 374761393 + b * 668265263) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
};

function rrect(ctx: CanvasRenderingContext2D, x: number, y: number, w: number, h: number, r: number) {
  ctx.beginPath();
  ctx.moveTo(x + r, y);
  ctx.lineTo(x + w - r, y);
  ctx.quadraticCurveTo(x + w, y, x + w, y + r);
  ctx.lineTo(x + w, y + h - r);
  ctx.quadraticCurveTo(x + w, y + h, x + w - r, y + h);
  ctx.lineTo(x + r, y + h);
  ctx.quadraticCurveTo(x, y + h, x, y + h - r);
  ctx.lineTo(x, y + r);
  ctx.quadraticCurveTo(x, y, x + r, y);
  ctx.closePath();
}

function flash(ctx: CanvasRenderingContext2D, x: number, y: number, size: number) {
  ctx.fillStyle = "rgba(255,230,140,0.95)";
  ctx.beginPath();
  for (let i = 0; i < 10; i++) {
    const r = i % 2 ? size * 0.35 : size;
    const a = (i / 10) * Math.PI * 2;
    ctx.lineTo(x + Math.cos(a) * r, y + Math.sin(a) * r);
  }
  ctx.fill();
}

function camo(ctx: CanvasRenderingContext2D, p: Palette, id: number, len: number, wid: number) {
  p.camo.forEach((c, k) => {
    ctx.fillStyle = c;
    for (let i = 0; i < 3; i++) {
      const cx = (rnd(id, i + k * 7) - 0.5) * len * 0.8, cy = (rnd(id + 3, i + k * 5) - 0.5) * wid * 0.7;
      ctx.beginPath();
      ctx.ellipse(cx, cy, len * (0.1 + rnd(id, i + 20) * 0.1), wid * (0.12 + rnd(id, i + 30) * 0.12), rnd(id, i) * 3, 0, Math.PI * 2);
      ctx.fill();
    }
  });
}

// ------------------------------------------------------------------ Soldaten

function soldier(ctx: CanvasRenderingContext2D, p: Palette, x: number, y: number, a: number, prone: boolean, weapon: number, fire: boolean) {
  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(a);
  ctx.scale(BODY, BODY);
  ctx.fillStyle = "rgba(0,0,0,0.25)";
  ctx.beginPath();
  ctx.ellipse(-0.15, 0.15, prone ? 0.9 : 0.42, 0.3, 0, 0, Math.PI * 2);
  ctx.fill();
  ctx.fillStyle = p.uniform;
  ctx.beginPath();
  if (prone) ctx.ellipse(-0.45, 0, 0.85, 0.27, 0, 0, Math.PI * 2);
  else ctx.ellipse(0, 0, 0.24, 0.4, 0, 0, Math.PI * 2);
  ctx.fill();
  ctx.strokeStyle = "#1c1c16";
  ctx.lineWidth = 0.09;
  ctx.beginPath();
  ctx.moveTo(0.1, 0.18);
  ctx.lineTo(0.1 + weapon, 0.18);
  ctx.stroke();
  ctx.fillStyle = p.helmet;
  ctx.beginPath();
  ctx.arc(0.05, 0, 0.22, 0, Math.PI * 2);
  ctx.fill();
  if (fire) flash(ctx, 0.15 + weapon, 0.18, 0.35);
  ctx.restore();
}

/** Formation einer Gruppe: aufgelockerte Schützenlinie, in Bewegung eher Reihe */
function squadPositions(n: number, moving: boolean, id: number): [number, number][] {
  const out: [number, number][] = [];
  const cols = moving ? 2 : 5;
  for (let i = 0; i < n; i++) {
    const c = i % cols, r = Math.floor(i / cols);
    const lat = (c - (cols - 1) / 2) * (moving ? 3 : 4.2) + (rnd(id, i) - 0.5) * 1.6;
    const back = -r * (moving ? 3.6 : 3.4) + (rnd(id, i + 50) - 0.5) * 1.6;
    out.push([back * MAN, lat * MAN]);
  }
  return out;
}

function drawSquad(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette, n: number, weapon = 0.9, dx = 0) {
  const pos = squadPositions(n, s.moving, s.id);
  const ca = Math.cos(s.heading), sa = Math.sin(s.heading);
  pos.forEach(([bx, by], i) => {
    const bob = s.moving ? Math.sin(s.time * 9 + i) * 0.15 : 0;
    const lx = bx + dx + bob;
    const x = s.x + lx * ca - by * sa, y = s.y + lx * sa + by * ca;
    const fire = s.firing && rnd(s.id + Math.floor(s.time * 8), i) < 0.35;
    soldier(ctx, p, x, y, s.moving ? s.heading : s.aim + (rnd(s.id, i + 9) - 0.5) * 0.4, s.prone && !s.moving, i === 1 ? 1.2 : weapon, fire);
  });
}

// ------------------------------------------------------------------ Fahrzeuge

function tank(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette, burnt: boolean) {
  const L = (s.look.len ?? 4.5) * S, W = (s.look.wid ?? 2.2) * S;
  ctx.save();
  ctx.translate(s.x, s.y);
  ctx.rotate(s.heading);
  ctx.fillStyle = "rgba(0,0,0,0.3)";
  rrect(ctx, -L / 2 + 0.6, -W / 2 + 0.6, L, W, 0.6);
  ctx.fill();
  // Ketten
  ctx.fillStyle = burnt ? "#1d1a18" : "#26231f";
  const tw = W * 0.24;
  rrect(ctx, -L / 2, -W / 2, L, tw, 0.5);
  ctx.fill();
  rrect(ctx, -L / 2, W / 2 - tw, L, tw, 0.5);
  ctx.fill();
  ctx.strokeStyle = "rgba(90,85,75,0.7)";
  ctx.lineWidth = 0.12;
  const off = s.moving ? (s.time * 6) % 0.8 : 0;
  for (let x = -L / 2 + off; x < L / 2; x += 0.8) {
    ctx.beginPath();
    ctx.moveTo(x, -W / 2);
    ctx.lineTo(x, -W / 2 + tw);
    ctx.moveTo(x, W / 2 - tw);
    ctx.lineTo(x, W / 2);
    ctx.stroke();
  }
  // Wanne
  ctx.fillStyle = burnt ? "#2b2622" : p.hull;
  rrect(ctx, -L * 0.47, -W * 0.33, L * 0.94, W * 0.66, 0.4);
  ctx.fill();
  if (!burnt) {
    ctx.save();
    ctx.clip();
    camo(ctx, p, s.id, L, W);
    ctx.restore();
  }
  ctx.strokeStyle = "rgba(0,0,0,0.5)";
  ctx.lineWidth = 0.12;
  ctx.stroke();
  // Motordeck
  ctx.strokeStyle = "rgba(0,0,0,0.35)";
  for (let i = 0; i < 4; i++) {
    const x = -L * 0.42 + i * 0.45;
    ctx.beginPath();
    ctx.moveTo(x, -W * 0.22);
    ctx.lineTo(x, W * 0.22);
    ctx.stroke();
  }
  // Balkenkreuz
  if (s.side === "DE" && !burnt) {
    ctx.fillStyle = "#fff";
    ctx.fillRect(-L * 0.36 - 0.25, -W * 0.33 + 0.05, 0.5, 0.15);
  }
  // Turm
  const R = (s.look.turret ?? 0.8) * S;
  ctx.translate(L * 0.06, 0);
  ctx.rotate(s.aim - s.heading);
  ctx.fillStyle = burnt ? "#1c1917" : p.dark;
  const bl = (s.look.barrel ?? 1) * S + R, bw = (s.look.bore ?? 0.1) * S * 1.6;
  ctx.fillRect(0, -bw / 2, bl, bw);
  ctx.fillStyle = burnt ? "#332c26" : p.hull;
  rrect(ctx, -R, -R * 0.85, R * 2, R * 1.7, R * 0.45);
  ctx.fill();
  ctx.strokeStyle = "rgba(0,0,0,0.55)";
  ctx.stroke();
  ctx.fillStyle = burnt ? "#111" : p.dark;
  ctx.beginPath();
  ctx.arc(-R * 0.35, 0, R * 0.32, 0, Math.PI * 2);
  ctx.fill();
  if (s.firing && !burnt) flash(ctx, bl + 0.3, 0, 1.2);
  ctx.restore();
}

function tankette(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette, burnt: boolean) {
  const L = (s.look.len ?? 2.6) * S, W = (s.look.wid ?? 1.8) * S;
  ctx.save();
  ctx.translate(s.x, s.y);
  ctx.rotate(s.heading);
  ctx.fillStyle = "rgba(0,0,0,0.3)";
  rrect(ctx, -L / 2 + 0.5, -W / 2 + 0.5, L, W, 0.5);
  ctx.fill();
  ctx.fillStyle = "#26231f";
  rrect(ctx, -L / 2, -W / 2, L, W * 0.26, 0.4);
  ctx.fill();
  rrect(ctx, -L / 2, W / 2 - W * 0.26, L, W * 0.26, 0.4);
  ctx.fill();
  ctx.fillStyle = burnt ? "#2b2622" : p.hull;
  ctx.beginPath();
  ctx.moveTo(-L * 0.46, -W * 0.3);
  ctx.lineTo(L * 0.3, -W * 0.3);
  ctx.lineTo(L * 0.48, -W * 0.15);
  ctx.lineTo(L * 0.48, W * 0.15);
  ctx.lineTo(L * 0.3, W * 0.3);
  ctx.lineTo(-L * 0.46, W * 0.3);
  ctx.closePath();
  ctx.fill();
  if (!burnt) {
    ctx.save();
    ctx.clip();
    camo(ctx, p, s.id, L, W);
    ctx.restore();
  }
  ctx.fillStyle = burnt ? "#111" : p.dark;
  ctx.beginPath();
  ctx.arc(L * 0.12, -W * 0.12, W * 0.12, 0, Math.PI * 2);
  ctx.arc(L * 0.12, W * 0.12, W * 0.12, 0, Math.PI * 2);
  ctx.fill();
  const bl = (s.look.barrel ?? 0.4) * S, bw = (s.look.bore ?? 0.07) * S * 1.6;
  ctx.fillRect(L * 0.4, W * 0.08 - bw / 2, bl, bw);
  if (s.firing && !burnt) flash(ctx, L * 0.4 + bl + 0.2, W * 0.08, 0.9);
  ctx.restore();
}

function car(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette, burnt: boolean) {
  const L = (s.look.len ?? 4.5) * S, W = (s.look.wid ?? 2) * S;
  ctx.save();
  ctx.translate(s.x, s.y);
  ctx.rotate(s.heading);
  ctx.fillStyle = "rgba(0,0,0,0.3)";
  rrect(ctx, -L / 2 + 0.5, -W / 2 + 0.5, L, W, 0.8);
  ctx.fill();
  ctx.fillStyle = "#1e1c1a";
  for (const fx of [-0.3, 0.3]) for (const sy of [-1, 1]) {
    rrect(ctx, fx * L - 0.55 * S / 1.7, sy * W * 0.5 - 0.25, 1.1, 0.5, 0.2);
    ctx.fill();
  }
  ctx.fillStyle = burnt ? "#2b2622" : p.hull;
  ctx.beginPath();
  ctx.moveTo(-L / 2, -W * 0.4);
  ctx.lineTo(L * 0.3, -W * 0.4);
  ctx.lineTo(L / 2, -W * 0.22);
  ctx.lineTo(L / 2, W * 0.22);
  ctx.lineTo(L * 0.3, W * 0.4);
  ctx.lineTo(-L / 2, W * 0.4);
  ctx.closePath();
  ctx.fill();
  if (!burnt) {
    ctx.save();
    ctx.clip();
    camo(ctx, p, s.id, L, W);
    ctx.restore();
  }
  ctx.strokeStyle = "rgba(0,0,0,0.5)";
  ctx.lineWidth = 0.12;
  ctx.stroke();
  const R = (s.look.turret ?? 0.7) * S;
  ctx.translate(-L * 0.05, 0);
  ctx.rotate(s.aim - s.heading);
  const bl = (s.look.barrel ?? 0.8) * S + R * 0.8, bw = (s.look.bore ?? 0.1) * S * 1.6;
  ctx.fillStyle = burnt ? "#111" : p.dark;
  ctx.fillRect(0, -bw / 2, bl, bw);
  ctx.fillStyle = burnt ? "#332c26" : p.hull;
  ctx.beginPath();
  for (let i = 0; i < 6; i++) ctx.lineTo(Math.cos((i / 6) * Math.PI * 2) * R, Math.sin((i / 6) * Math.PI * 2) * R);
  ctx.closePath();
  ctx.fill();
  ctx.strokeStyle = "rgba(0,0,0,0.6)";
  ctx.stroke();
  if (s.firing && !burnt) flash(ctx, bl + 0.2, 0, 0.9);
  ctx.restore();
}

function motorcycles(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette) {
  const n = Math.max(1, Math.ceil(s.men / 3));
  const ca = Math.cos(s.heading), sa = Math.sin(s.heading);
  if (!s.moving) {
    // abgesessen: Gruppe kämpft zu Fuss, Maschinen dahinter
    drawSquad(ctx, s, p, Math.ceil(s.men), 0.9, 4);
  }
  for (let i = 0; i < n; i++) {
    const bx = (s.moving ? -i * 7 : -8 - (i % 2) * 3) * MAN, by = (s.moving ? (i % 2) * 1.5 : (i - n / 2) * 3) * MAN;
    const x = s.x + bx * ca - by * sa, y = s.y + bx * sa + by * ca;
    ctx.save();
    ctx.translate(x, y);
    ctx.rotate(s.heading);
    ctx.scale(MAN, MAN);
    ctx.fillStyle = "rgba(0,0,0,0.3)";
    ctx.fillRect(-1.6, -0.4, 3.4, 2.2);
    ctx.fillStyle = "#2a2a26";
    ctx.fillRect(-1.7, -0.35, 3.4, 0.7);
    ctx.fillStyle = p.gun;
    rrect(ctx, -1.2, 0.55, 2.4, 1.1, 0.4);
    ctx.fill();
    if (s.moving) {
      ctx.fillStyle = p.helmet;
      ctx.beginPath();
      ctx.arc(-0.3, 0, 0.32, 0, Math.PI * 2);
      ctx.arc(0, 1.1, 0.32, 0, Math.PI * 2);
      ctx.fill();
    }
    ctx.restore();
  }
}

function horses(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette) {
  const n = Math.ceil(s.men);
  const ca = Math.cos(s.heading), sa = Math.sin(s.heading);
  const horse = (x: number, y: number, a: number, rider: boolean, k: number) => {
    ctx.save();
    ctx.translate(x, y);
    ctx.rotate(a);
    ctx.scale(MAN, MAN);
    ctx.fillStyle = "rgba(0,0,0,0.25)";
    ctx.beginPath();
    ctx.ellipse(0.3, 0.3, 1.5, 0.55, 0, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillStyle = ["#5a3b25", "#6e4a2c", "#3d2a1d", "#7a5a3a"][k % 4];
    ctx.beginPath();
    ctx.ellipse(0, 0, 1.3, 0.45, 0, 0, Math.PI * 2);
    ctx.fill();
    ctx.beginPath();
    ctx.ellipse(1.45, 0, 0.5, 0.2, 0, 0, Math.PI * 2);
    ctx.fill();
    if (rider) {
      ctx.fillStyle = p.uniform;
      ctx.beginPath();
      ctx.ellipse(-0.1, 0, 0.28, 0.42, 0, 0, Math.PI * 2);
      ctx.fill();
      ctx.fillStyle = p.helmet;
      ctx.beginPath();
      ctx.arc(-0.05, 0, 0.22, 0, Math.PI * 2);
      ctx.fill();
    }
    ctx.restore();
  };
  if (s.moving) {
    const pos = squadPositions(n, true, s.id);
    pos.forEach(([bx, by], i) => {
      const gal = Math.sin(s.time * 12 + i) * 0.25;
      const lx = bx * 1.4 + gal;
      horse(s.x + lx * ca - by * 1.3 * sa, s.y + lx * sa + by * 1.3 * ca, s.heading, true, i);
    });
  } else {
    drawSquad(ctx, s, p, n);
    // Pferdehalter hinter der Linie
    for (let i = 0; i < Math.min(4, Math.ceil(n / 4)); i++) {
      const bx = (-14 - (i % 2) * 2) * MAN, by = (i - 1.5) * 2.2 * MAN;
      horse(s.x + bx * ca - by * sa, s.y + bx * sa + by * ca, s.heading + 0.2, i === 0, i);
    }
  }
}

// ------------------------------------------------------------------ Geschütze

function gun(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette) {
  const big = s.look.kind === "howitzer" || s.look.kind === "fieldgun";
  const sc = (big ? 1.3 : 1) * GUN;
  ctx.save();
  ctx.translate(s.x, s.y);
  ctx.rotate(s.aim);
  // Lafettenholme
  ctx.strokeStyle = p.dark;
  ctx.lineWidth = 0.25 * sc;
  ctx.beginPath();
  if (s.moving) {
    ctx.moveTo(0, 0);
    ctx.lineTo(-3.5 * sc, 0);
  } else {
    ctx.moveTo(0, -0.3);
    ctx.lineTo(-3.4 * sc, -1.4 * sc);
    ctx.moveTo(0, 0.3);
    ctx.lineTo(-3.4 * sc, 1.4 * sc);
  }
  ctx.stroke();
  // Räder
  ctx.fillStyle = "#1e1c1a";
  ctx.fillRect(-0.45 * sc, -1.25 * sc, 0.9 * sc, 0.3 * sc);
  ctx.fillRect(-0.45 * sc, 0.95 * sc, 0.9 * sc, 0.3 * sc);
  // Rohr
  const bl = (s.look.barrel ?? 2) * GUN * 1.2, bw = (s.look.bore ?? 0.12) * GUN * 2;
  ctx.fillStyle = p.dark;
  ctx.fillRect(-0.6, -bw / 2, bl + 0.6, bw);
  // Schild
  ctx.fillStyle = p.gun;
  ctx.fillRect(0.1, -1.0 * sc, 0.25, 2.0 * sc);
  if (s.firing) flash(ctx, bl + 0.4, 0, 1.3 * sc);
  ctx.restore();
  // Bedienung
  if (!s.moving) {
    const ca = Math.cos(s.aim), sa = Math.sin(s.aim);
    for (let i = 0; i < Math.ceil(s.men); i++) {
      const bx = (-1.5 - (i % 3) * 1.2 - rnd(s.id, i) * 0.6) * GUN * 1.1, by = (Math.floor(i / 3) * 2 - 1) * (1.1 + (i % 3) * 0.3) * GUN * 1.1;
      soldier(ctx, p, s.x + bx * ca - by * sa, s.y + bx * sa + by * ca, s.aim, false, 0, false);
    }
  } else {
    // Zugpferde bzw. Mannschaft vor dem Geschütz
    const back = Object.assign({}, s, { heading: s.aim, moving: true });
    drawSquad(ctx, back, p, Math.ceil(s.men), 0, 5);
  }
}

function mortar(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette) {
  ctx.save();
  ctx.translate(s.x, s.y);
  ctx.rotate(s.aim);
  ctx.scale(GUN, GUN);
  ctx.fillStyle = p.dark;
  ctx.fillRect(-0.4, -0.4, 0.8, 0.8);
  ctx.strokeStyle = p.dark;
  ctx.lineWidth = 0.18;
  ctx.beginPath();
  ctx.moveTo(0, 0);
  ctx.lineTo(1.1, 0);
  ctx.stroke();
  if (s.firing) flash(ctx, 1.2, 0, 0.8);
  ctx.restore();
  const ca = Math.cos(s.aim), sa = Math.sin(s.aim);
  for (let i = 0; i < Math.ceil(s.men); i++) {
    const bx = (-1.4 - (i % 2) * 1.6) * GUN, by = (i - (s.men - 1) / 2) * 1.3 * GUN;
    soldier(ctx, p, s.x + bx * ca - by * sa, s.y + bx * sa + by * ca, s.aim, false, 0, false);
  }
}

function mg(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette) {
  if (s.moving) return drawSquad(ctx, s, p, Math.ceil(s.men));
  const ca = Math.cos(s.aim), sa = Math.sin(s.aim);
  // Schütze liegend am MG
  soldier(ctx, p, s.x, s.y, s.aim, true, 1.4, s.firing);
  ctx.save();
  ctx.translate(s.x, s.y);
  ctx.rotate(s.aim);
  ctx.scale(BODY, BODY);
  ctx.strokeStyle = "#1c1c16";
  ctx.lineWidth = 0.08;
  ctx.beginPath();
  ctx.moveTo(1.0, -0.4);
  ctx.lineTo(0.6, 0);
  ctx.lineTo(1.0, 0.4);
  ctx.stroke();
  ctx.restore();
  for (let i = 1; i < Math.ceil(s.men); i++) {
    const bx = (-2 - (i % 2) * 1.6) * GUN, by = (i - s.men / 2) * 1.4 * GUN;
    soldier(ctx, p, s.x + bx * ca - by * sa, s.y + bx * sa + by * ca, s.aim, s.prone, 0.8, false);
  }
}

function atrifle(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette) {
  if (s.moving) return drawSquad(ctx, s, p, Math.ceil(s.men), 1.4);
  const ca = Math.cos(s.aim), sa = Math.sin(s.aim);
  soldier(ctx, p, s.x, s.y, s.aim, true, 1.9, s.firing);
  if (s.men > 1) soldier(ctx, p, s.x + (-0.6 * ca + 1.2 * sa) * GUN, s.y + (-0.6 * sa - 1.2 * ca) * GUN, s.aim, true, 0.8, false);
}

// ------------------------------------------------------------------ Einstieg

export function drawSprite(ctx: CanvasRenderingContext2D, s: SpriteState) {
  const p = PAL[s.side];
  const burnt = !!s.wreck;
  switch (s.look.kind) {
    case "tank":
      return tank(ctx, s, p, burnt);
    case "tankette":
      return tankette(ctx, s, p, burnt);
    case "car":
      return car(ctx, s, p, burnt);
    case "moto":
      return motorcycles(ctx, s, p);
    case "horse":
      return horses(ctx, s, p);
    case "atgun":
    case "fieldgun":
    case "howitzer":
      return gun(ctx, s, p);
    case "mortar":
      return mortar(ctx, s, p);
    case "mg":
      return mg(ctx, s, p);
    case "atrifle":
      return atrifle(ctx, s, p);
    default:
      return drawSquad(ctx, s, p, Math.max(1, Math.ceil(s.men)));
  }
}

/** ungefährer Radius der Figur in m (für Auswahlring und Klickfläche) */
export function spriteRadius(look: Look): number {
  if (look.len) return (look.len * S) / 2 + 0.5;
  if (look.kind === "inf" || look.kind === "horse" || look.kind === "moto") return 9 * MAN;
  return 5 * MAN;
}
