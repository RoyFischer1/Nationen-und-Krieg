// Nahansicht: Fahrzeuge, Geschütze und Soldaten von oben.
// Alle Masse in Metern; der Kontext ist bereits auf Weltkoordinaten skaliert.
//
// Grössen wie bei Company of Heroes: Fahrzeuge fast massstabsgetreu (x 1,15), Geschütze
// x 1,2, Soldaten deutlich vergrössert (x 1,3), Gruppen enger beisammen (Abstand x 1,1).
// So bleiben Infanteristen neben Panzern erkennbar, ohne dass die Panzer zu Spielzeug werden.
// Häuser bleiben massstabsgetreu. Die Simulation rechnet in echten Metern; die Gefechts-
// reichweiten sind verkürzt (siehe units1939.ts).

import type { Look, Nation } from "../data/types";
import { RES, gunImage, hasModel, vehicleImage } from "./models";

export const S = 1.15;
/** Abstände innerhalb einer Gruppe */
export const MAN = 1.1;
/** Körpergrösse der Soldaten */
const BODY = 1.3;
/** Geschütze */
const GUN = 1.2;

interface Palette {
  uniform: string;
  uniformDark: string;
  helmet: string;
  pack: string;
  skin: string;
}

const PAL: Record<Nation, Palette> = {
  // Feldgrau, Stahlhelm M35
  DE: { uniform: "#5e6450", uniformDark: "#454a3b", helmet: "#4c5347", pack: "#6b5a3e", skin: "#c9a183" },
  // Khaki wz. 36, Helm wz. 31
  PL: { uniform: "#71694a", uniformDark: "#544e36", helmet: "#5d5b3d", pack: "#5e5236", skin: "#c9a183" },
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
  /** Turm abgesprengt (nur Wrack) */
  turretOff?: { dx: number; dy: number; a: number } | null;
}

const rnd = (a: number, b: number) => {
  let h = (a * 374761393 + b * 668265263) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
};

function ell(ctx: CanvasRenderingContext2D, x: number, y: number, rx: number, ry: number, rot = 0) {
  ctx.beginPath();
  ctx.ellipse(x, y, rx, ry, rot, 0, Math.PI * 2);
}

function flash(ctx: CanvasRenderingContext2D, x: number, y: number, size: number) {
  ctx.save();
  ctx.globalCompositeOperation = "lighter";
  const g = ctx.createRadialGradient(x, y, 0, x, y, size * 1.4);
  g.addColorStop(0, "rgba(255,250,220,1)");
  g.addColorStop(0.3, "rgba(255,200,90,0.85)");
  g.addColorStop(1, "rgba(255,120,20,0)");
  ctx.fillStyle = g;
  ctx.beginPath();
  ctx.arc(x, y, size * 1.4, 0, Math.PI * 2);
  ctx.fill();
  // Feuerzunge nach vorn
  ctx.fillStyle = "rgba(255,220,140,0.9)";
  ctx.beginPath();
  ctx.moveTo(x - size * 0.2, -size * 0.35 + y);
  ctx.lineTo(x + size * 1.8, y);
  ctx.lineTo(x - size * 0.2, size * 0.35 + y);
  ctx.closePath();
  ctx.fill();
  ctx.restore();
}

// ------------------------------------------------------------------ Soldaten

/**
 * Ein Soldat von oben. Ursprung = Körpermitte, a = Blickrichtung.
 * pose: stehend/gehend, liegend; weapon = Waffenlänge in m (0 = keine)
 */
function soldier(ctx: CanvasRenderingContext2D, p: Palette, x: number, y: number, a: number, prone: boolean, weapon: number, fire: boolean, walk: number, side: Nation) {
  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(a);
  ctx.scale(BODY, BODY);
  // Schatten
  ctx.fillStyle = "rgba(0,0,0,0.28)";
  if (prone) ell(ctx, -0.4, 0.1, 0.95, 0.3);
  else ell(ctx, 0.05, 0.12, 0.38, 0.3);
  ctx.fill();
  if (prone) {
    // Beine leicht gespreizt
    ctx.fillStyle = p.uniformDark;
    ell(ctx, -1.0, -0.12, 0.42, 0.09, 0.15);
    ctx.fill();
    ell(ctx, -1.0, 0.12, 0.42, 0.09, -0.15);
    ctx.fill();
    ctx.fillStyle = "#2a241c";
    ell(ctx, -1.38, -0.18, 0.08, 0.06);
    ctx.fill();
    ell(ctx, -1.38, 0.18, 0.08, 0.06);
    ctx.fill();
    // Rumpf
    ctx.fillStyle = p.uniform;
    ell(ctx, -0.35, 0, 0.42, 0.2);
    ctx.fill();
    ctx.fillStyle = p.pack;
    ell(ctx, -0.45, 0, 0.2, 0.13);
    ctx.fill();
    // Arme nach vorn zur Waffe
    ctx.strokeStyle = p.uniform;
    ctx.lineWidth = 0.09;
    ctx.beginPath();
    ctx.moveTo(-0.15, -0.18);
    ctx.lineTo(0.25, -0.05);
    ctx.moveTo(-0.15, 0.18);
    ctx.lineTo(0.2, 0.06);
    ctx.stroke();
  } else {
    // Füsse im Schritt
    const st = Math.sin(walk) * 0.18;
    ctx.fillStyle = "#2a241c";
    ell(ctx, st, -0.1, 0.1, 0.06);
    ctx.fill();
    ell(ctx, -st, 0.1, 0.1, 0.06);
    ctx.fill();
    // Schultern und Rumpf
    ctx.fillStyle = p.uniform;
    ell(ctx, 0, 0, 0.17, 0.27);
    ctx.fill();
    ctx.fillStyle = p.pack;
    ell(ctx, -0.12, 0, 0.1, 0.17);
    ctx.fill();
    // Koppelzeug
    ctx.strokeStyle = "rgba(30,25,18,0.6)";
    ctx.lineWidth = 0.03;
    ctx.beginPath();
    ctx.moveTo(-0.1, -0.2);
    ctx.lineTo(0.08, 0.15);
    ctx.stroke();
    // Arme
    ctx.strokeStyle = p.uniform;
    ctx.lineWidth = 0.085;
    ctx.beginPath();
    ctx.moveTo(0.02, -0.24);
    ctx.lineTo(0.28, -0.08);
    ctx.moveTo(0.02, 0.24);
    ctx.lineTo(0.24, 0.1);
    ctx.stroke();
  }
  // Waffe (in Körpermassen etwas kürzer als echt, sonst wirkt sie wie eine Lanze);
  // im Marsch umgehängt
  const wl = weapon;
  if (wl > 0 && walk !== 0 && !fire) {
    ctx.strokeStyle = "#3e2f1e";
    ctx.lineWidth = 0.05;
    ctx.beginPath();
    ctx.moveTo(-0.2, 0.16);
    ctx.lineTo(0.22, -0.2);
    ctx.stroke();
  } else if (wl > 0) {
    ctx.strokeStyle = "#4a3521";
    ctx.lineWidth = 0.065;
    const wx = prone ? 0.05 : 0.0;
    ctx.beginPath();
    ctx.moveTo(wx - 0.05, 0.05);
    ctx.lineTo(wx + wl * 0.6, 0.05);
    ctx.stroke();
    ctx.strokeStyle = "#1e1e1c";
    ctx.lineWidth = 0.04;
    ctx.beginPath();
    ctx.moveTo(wx + wl * 0.55, 0.05);
    ctx.lineTo(wx + wl, 0.05);
    ctx.stroke();
  }
  // Kopf mit Helm
  const hx = prone ? 0.15 : 0.03;
  ctx.fillStyle = p.skin;
  ell(ctx, hx + 0.08, 0, 0.08, 0.09);
  ctx.fill();
  const g = ctx.createRadialGradient(hx - 0.05, -0.05, 0.02, hx, 0, 0.19);
  g.addColorStop(0, side === "DE" ? "#6c7466" : "#7d7b55");
  g.addColorStop(1, p.helmet);
  ctx.fillStyle = g;
  ell(ctx, hx, 0, side === "DE" ? 0.17 : 0.16, side === "DE" ? 0.16 : 0.15);
  ctx.fill();
  ctx.strokeStyle = "rgba(0,0,0,0.45)";
  ctx.lineWidth = 0.025;
  ctx.stroke();
  if (side === "DE") {
    // ausgestellter Nackenschirm des M35
    ctx.beginPath();
    ctx.arc(hx, 0, 0.19, Math.PI * 0.65, Math.PI * 1.35);
    ctx.stroke();
  }
  if (fire && weapon > 0) flash(ctx, (prone ? 0.05 : 0) + wl + 0.05, 0.05, 0.16);
  ctx.restore();
}

/** Formation einer Gruppe: aufgelockerte Schützenlinie, in Bewegung eher Reihe */
function squadPositions(n: number, moving: boolean, id: number): [number, number][] {
  const out: [number, number][] = [];
  const cols = moving ? 2 : Math.min(6, Math.ceil(n / 2));
  for (let i = 0; i < n; i++) {
    const c = i % cols, r = Math.floor(i / cols);
    const lat = (c - (cols - 1) / 2) * (moving ? 2.4 : 3.2) + (rnd(id, i) - 0.5) * 1.4;
    const back = -r * (moving ? 2.8 : 2.6) + (rnd(id, i + 50) - 0.5) * 1.4;
    out.push([back * MAN, lat * MAN]);
  }
  return out;
}

function drawSquad(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette, n: number, weapon = 1.1, dx = 0) {
  const pos = squadPositions(n, s.moving, s.id);
  const ca = Math.cos(s.heading), sa = Math.sin(s.heading);
  pos.forEach(([bx, by], i) => {
    const lx = bx + dx;
    const x = s.x + lx * ca - by * sa, y = s.y + lx * sa + by * ca;
    const fire = s.firing && rnd(s.id + Math.floor(s.time * 8), i) < 0.35;
    const a = s.moving ? s.heading : s.aim + (rnd(s.id, i + 9) - 0.5) * 0.35;
    soldier(ctx, p, x, y, a, s.prone && !s.moving, i === 1 ? 1.25 : weapon, fire, s.moving ? s.time * 9 + i * 1.7 : 0, s.side);
  });
}

// ------------------------------------------------------------------ Fahrzeuge

function vehicle(ctx: CanvasRenderingContext2D, s: SpriteState) {
  const img = vehicleImage(s.look.model!, s.side, s.id, !!s.wreck);
  if (!img) return;
  const k = S / RES;
  ctx.save();
  ctx.translate(s.x, s.y);
  // Schatten nach Südosten (Sonne im Nordwesten)
  ctx.save();
  ctx.translate(0.35 * S, 0.45 * S);
  ctx.rotate(s.heading);
  ctx.globalAlpha = 0.38;
  ctx.drawImage(img.shadow, (-img.w / 2) * S, (-img.h / 2) * S, img.w * S, img.h * S);
  ctx.restore();
  ctx.rotate(s.heading);
  ctx.drawImage(img.hull, (-img.w / 2) * S, (-img.h / 2) * S, img.w * S, img.h * S);
  if (img.turret) {
    ctx.save();
    if (s.turretOff) {
      ctx.rotate(-s.heading);
      ctx.translate(s.turretOff.dx, s.turretOff.dy);
      ctx.rotate(s.turretOff.a);
    } else {
      ctx.translate(img.tx * S, img.ty * S);
      ctx.rotate(s.aim - s.heading);
    }
    ctx.scale(k, k);
    ctx.drawImage(img.turret, -img.tcx * RES, -img.tcy * RES);
    ctx.restore();
    if (s.firing && !s.wreck) {
      ctx.translate(img.tx * S, img.ty * S);
      ctx.rotate(s.aim - s.heading);
      flash(ctx, img.muzzle * S, 0, 0.55 * S);
    }
  } else if (s.firing && !s.wreck) {
    // Tankette: MG starr in der Wanne
    flash(ctx, (s.look.model === "tks20" ? 1.95 : 1.2) * S, 0.32 * S, 0.4 * S);
  }
  ctx.restore();
}

function motorcycles(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette) {
  const n = Math.max(1, Math.ceil(s.men / 3));
  const ca = Math.cos(s.heading), sa = Math.sin(s.heading);
  if (!s.moving) drawSquad(ctx, s, p, Math.ceil(s.men), 1.1, 3);
  for (let i = 0; i < n; i++) {
    const bx = (s.moving ? -i * 5 : -6 - (i % 2) * 2) * MAN, by = (s.moving ? (i % 2) * 1.2 : (i - n / 2) * 2.2) * MAN;
    const x = s.x + bx * ca - by * sa, y = s.y + bx * sa + by * ca;
    ctx.save();
    ctx.translate(x, y);
    ctx.rotate(s.heading);
    ctx.fillStyle = "rgba(0,0,0,0.3)";
    ctx.fillRect(-1.0, -0.2, 2.2, 1.5);
    // BMW R 12 mit Beiwagen
    ctx.fillStyle = "#1c1c1a";
    ctx.fillRect(-1.05, -0.06, 0.25, 0.12);
    ctx.fillRect(0.85, -0.06, 0.25, 0.12);
    ctx.fillStyle = "#3d4238";
    ctx.beginPath();
    ctx.ellipse(0, 0, 0.9, 0.17, 0, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillStyle = "#4b5246";
    ctx.beginPath();
    ctx.ellipse(0.05, 0.75, 0.75, 0.3, 0, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillStyle = "#1c1c1a";
    ctx.fillRect(-0.15, 1.02, 0.3, 0.1);
    ctx.strokeStyle = "#222";
    ctx.lineWidth = 0.05;
    ctx.beginPath();
    ctx.moveTo(0.65, -0.32);
    ctx.lineTo(0.65, 0.32);
    ctx.stroke();
    ctx.restore();
    if (s.moving) {
      soldier(ctx, p, x + (-0.25 * ca) * S, y + (-0.25 * sa) * S, s.heading, false, 0, false, 0, s.side);
      soldier(ctx, p, x + (-0.85 * sa * -1) * S * 0.9 - 0.1 * ca, y + (0.85 * ca) * S * 0.9, s.heading, false, 0, false, 0, s.side);
    }
  }
}

function horse(ctx: CanvasRenderingContext2D, p: Palette, x: number, y: number, a: number, rider: boolean, k: number, t: number, moving: boolean, side: Nation) {
  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(a);
  ctx.fillStyle = "rgba(0,0,0,0.25)";
  ell(ctx, 0.15, 0.25, 1.35, 0.45);
  ctx.fill();
  const col = ["#5a3b25", "#6e4a2c", "#3d2a1d", "#7a5a3a", "#2f2018"][k % 5];
  // Beine im Trab
  ctx.fillStyle = "#2a1c12";
  const g = moving ? Math.sin(t * 11 + k) * 0.25 : 0;
  for (const [lx, ly] of [[0.7 + g, -0.18], [0.7 - g, 0.18], [-0.7 - g, -0.18], [-0.7 + g, 0.18]]) {
    ell(ctx, lx, ly, 0.1, 0.07);
    ctx.fill();
  }
  ctx.fillStyle = col;
  ell(ctx, 0, 0, 1.0, 0.34);
  ctx.fill();
  // Hals und Kopf
  ell(ctx, 1.05, 0, 0.42, 0.15);
  ctx.fill();
  ell(ctx, 1.45, 0, 0.26, 0.11);
  ctx.fill();
  ctx.fillStyle = "#1d140d";
  ell(ctx, 1.0, 0, 0.32, 0.05);
  ctx.fill();
  // Schweif
  ctx.strokeStyle = "#1d140d";
  ctx.lineWidth = 0.08;
  ctx.beginPath();
  ctx.moveTo(-0.95, 0);
  ctx.quadraticCurveTo(-1.25, 0.05 + g * 0.3, -1.4, 0.1);
  ctx.stroke();
  // Sattel
  ctx.fillStyle = "#3b2a1a";
  ell(ctx, 0.05, 0, 0.3, 0.3);
  ctx.fill();
  ctx.restore();
  if (rider) soldier(ctx, p, x - Math.cos(a) * 0.05, y - Math.sin(a) * 0.05, a, false, 0, false, 0, side);
}

function horses(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette) {
  const n = Math.ceil(s.men);
  const ca = Math.cos(s.heading), sa = Math.sin(s.heading);
  if (s.moving) {
    const pos = squadPositions(n, true, s.id);
    pos.forEach(([bx, by], i) => {
      const lx = bx * 1.5;
      horse(ctx, p, s.x + lx * ca - by * 1.3 * sa, s.y + lx * sa + by * 1.3 * ca, s.heading, true, i, s.time, true, s.side);
    });
  } else {
    drawSquad(ctx, s, p, n);
    // Pferdehalter hinter der Linie: ein Mann hält vier Pferde
    for (let i = 0; i < Math.min(4, Math.ceil(n / 4)); i++) {
      const bx = (-12 - (i % 2) * 2) * MAN, by = (i - 1.5) * 2.4 * MAN;
      horse(ctx, p, s.x + bx * ca - by * sa, s.y + bx * sa + by * ca, s.heading + 0.2, i === 0, i, s.time, false, s.side);
    }
  }
}

// ------------------------------------------------------------------ Geschütze

/** Bedienmannschaft: im Halbkreis hinter dem Schild, Ladeschütze am Verschluss */
function crew(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette, n: number, depth: number) {
  const ca = Math.cos(s.aim), sa = Math.sin(s.aim);
  for (let i = 0; i < n; i++) {
    const side = i % 2 ? 1 : -1;
    const row = Math.floor(i / 2);
    const bx = (-0.9 - row * 1.1 - rnd(s.id, i) * 0.4) * GUN * depth, by = side * (0.9 + row * 0.35 + rnd(s.id, i + 3) * 0.3) * GUN;
    const recoil = s.firing && i < 2 ? -0.2 : 0;
    soldier(ctx, p, s.x + (bx + recoil) * ca - by * sa, s.y + (bx + recoil) * sa + by * ca, s.aim + side * 0.2, i >= 4, 0, false, 0, s.side);
  }
}

function gun(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette) {
  const model = s.look.model ?? "pak36";
  const deployed = !s.moving;
  const big = s.look.kind === "howitzer" || s.look.kind === "fieldgun";
  const gi = gunImage(model, s.side, deployed);
  if (!gi) return;
  const k = GUN / RES;
  if (s.moving && big) return limberTeam(ctx, s, p, gi);
  const a = s.moving ? s.heading + Math.PI : s.aim;
  ctx.save();
  ctx.translate(s.x, s.y);
  ctx.save();
  ctx.translate(0.3 * GUN, 0.4 * GUN);
  ctx.rotate(a);
  ctx.globalAlpha = 0.3;
  ctx.filter = "brightness(0)";
  ctx.scale(k, k);
  ctx.drawImage(gi.img, -gi.ox * RES, -gi.oy * RES);
  ctx.restore();
  ctx.rotate(a);
  // Rückstoss: Rohr kurz zurück (ganzes Bild leicht versetzt)
  const rec = s.firing ? -0.25 : 0;
  ctx.translate(rec, 0);
  ctx.scale(k, k);
  ctx.drawImage(gi.img, -gi.ox * RES, -gi.oy * RES);
  ctx.restore();
  if (s.firing) {
    ctx.save();
    ctx.translate(s.x, s.y);
    ctx.rotate(a);
    flash(ctx, gi.muzzle * GUN, 0, (big ? 1.0 : 0.6) * GUN);
    ctx.restore();
  }
  if (deployed) crew(ctx, s, p, Math.ceil(s.men), big ? 1.3 : 1);
  else {
    // Panzerabwehrkanone: Mannschaft schiebt und zieht am Holm
    const ca = Math.cos(s.heading), sa = Math.sin(s.heading);
    for (let i = 0; i < Math.ceil(s.men); i++) {
      const side = i % 2 ? 1 : -1;
      const bx = (i < 2 ? 1.2 * GUN + 1.4 : -0.6 - Math.floor(i / 2) * 0.9) * 1.0, by = side * (i < 2 ? 0.5 : 1.0) * GUN;
      soldier(ctx, p, s.x + bx * ca - by * sa, s.y + bx * sa + by * ca, s.heading, false, 0, false, s.time * 8 + i, s.side);
    }
  }
}

/** Feldartillerie auf dem Marsch: Sechsergespann, Protze, Geschütz mit dem Holm an der Protze */
function limberTeam(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette, gi: { img: HTMLCanvasElement; ox: number; oy: number }) {
  const ca = Math.cos(s.heading), sa = Math.sin(s.heading);
  const at = (bx: number, by: number) => [s.x + bx * ca - by * sa, s.y + bx * sa + by * ca] as const;
  const spacing = 3.0;
  for (let pair = 0; pair < 3; pair++) {
    for (const side of [-1, 1]) {
      const [x, y] = at(4.5 + pair * spacing, side * 0.65);
      horse(ctx, p, x, y, s.heading, side === -1, pair * 2 + (side + 1) / 2 + s.id, s.time, true, s.side);
    }
  }
  // Protze (Munitionswagen)
  const [lx, ly] = at(1.3, 0);
  ctx.save();
  ctx.translate(lx, ly);
  ctx.rotate(s.heading);
  ctx.scale(GUN, GUN);
  ctx.fillStyle = "rgba(0,0,0,0.3)";
  ctx.fillRect(-0.55, -0.7, 1.3, 1.6);
  ctx.fillStyle = "#1e1c1a";
  ctx.fillRect(-0.55, -0.85, 1.1, 0.14);
  ctx.fillRect(-0.55, 0.71, 1.1, 0.14);
  ctx.fillStyle = s.side === "DE" ? "#4d545b" : "#7d7350";
  ctx.fillRect(-0.45, -0.6, 0.9, 1.2);
  ctx.strokeStyle = "rgba(0,0,0,0.5)";
  ctx.lineWidth = 0.04;
  ctx.strokeRect(-0.45, -0.6, 0.9, 1.2);
  ctx.strokeStyle = "#5e4630";
  ctx.lineWidth = 0.08;
  ctx.beginPath();
  ctx.moveTo(0.45, 0);
  ctx.lineTo(2.0, 0);
  ctx.stroke();
  ctx.restore();
  // zwei Kanoniere auf der Protze
  for (const side of [-1, 1]) {
    const [x, y] = at(1.3, side * 0.4 * GUN);
    soldier(ctx, p, x, y, s.heading, false, 0, false, 0, s.side);
  }
  // Geschütz, Holm nach vorn
  const [gx, gy] = at(-gi.ox * GUN * 0.95, 0);
  ctx.save();
  ctx.translate(gx, gy);
  ctx.rotate(s.heading + Math.PI);
  ctx.scale(GUN / RES, GUN / RES);
  ctx.drawImage(gi.img, -gi.ox * RES, -gi.oy * RES);
  ctx.restore();
}

function mortar(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette) {
  if (s.moving) return drawSquad(ctx, s, p, Math.ceil(s.men), 0.9);
  ctx.save();
  ctx.translate(s.x, s.y);
  ctx.rotate(s.aim);
  ctx.scale(GUN, GUN);
  // Bodenplatte, Zweibein, Rohr steil nach vorn
  ctx.fillStyle = "rgba(0,0,0,0.3)";
  ell(ctx, 0.05, 0.1, 0.4, 0.35);
  ctx.fill();
  ctx.fillStyle = "#33372f";
  ell(ctx, 0, 0, 0.3, 0.3);
  ctx.fill();
  ctx.strokeStyle = "#2a2d27";
  ctx.lineWidth = 0.05;
  ctx.beginPath();
  ctx.moveTo(0.55, 0);
  ctx.lineTo(0.75, -0.3);
  ctx.moveTo(0.55, 0);
  ctx.lineTo(0.75, 0.3);
  ctx.stroke();
  ctx.fillStyle = "#4a4f47";
  ctx.fillRect(0, -0.05, 0.75, 0.1);
  ctx.fillStyle = "#111";
  ell(ctx, 0.75, 0, 0.05, 0.05);
  ctx.fill();
  if (s.firing) flash(ctx, 0.8, 0, 0.35);
  // Munitionskisten
  ctx.fillStyle = "#5b4a30";
  ctx.fillRect(-1.6, -0.5, 0.45, 0.3);
  ctx.fillRect(-1.6, 0.2, 0.45, 0.3);
  ctx.restore();
  const ca = Math.cos(s.aim), sa = Math.sin(s.aim);
  for (let i = 0; i < Math.ceil(s.men); i++) {
    const bx = (-0.8 - (i % 2) * 1.0 - Math.floor(i / 2) * 0.7) * GUN, by = (i % 2 ? 1 : -1) * (0.6 + Math.floor(i / 2) * 0.4) * GUN;
    soldier(ctx, p, s.x + bx * ca - by * sa, s.y + bx * sa + by * ca, s.aim, i > 2, 0, false, 0, s.side);
  }
}

function mg(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette) {
  if (s.moving) return drawSquad(ctx, s, p, Math.ceil(s.men));
  const ca = Math.cos(s.aim), sa = Math.sin(s.aim);
  // Schütze liegend hinter dem MG auf Lafette bzw. Dreibein
  soldier(ctx, p, s.x - ca * 0.6, s.y - sa * 0.6, s.aim, true, 0, false, 0, s.side);
  ctx.save();
  ctx.translate(s.x, s.y);
  ctx.rotate(s.aim);
  ctx.scale(BODY, BODY);
  ctx.strokeStyle = "#1c1c16";
  ctx.lineWidth = 0.05;
  ctx.beginPath();
  ctx.moveTo(0.1, -0.35);
  ctx.lineTo(0.25, 0);
  ctx.lineTo(0.1, 0.35);
  ctx.moveTo(0.25, 0);
  ctx.lineTo(-0.15, 0);
  ctx.stroke();
  ctx.fillStyle = s.side === "PL" ? "#4b4e40" : "#2a2c28";
  ctx.fillRect(0.0, -0.05, s.side === "PL" ? 0.55 : 0.45, s.side === "PL" ? 0.12 : 0.08);
  ctx.strokeStyle = "#1a1a18";
  ctx.lineWidth = 0.035;
  ctx.beginPath();
  ctx.moveTo(0.4, 0);
  ctx.lineTo(0.95, 0);
  ctx.stroke();
  // Munitionsgurt
  ctx.strokeStyle = "#a08040";
  ctx.lineWidth = 0.03;
  ctx.beginPath();
  ctx.moveTo(0.15, 0.06);
  ctx.quadraticCurveTo(0.05, 0.35, -0.2, 0.4);
  ctx.stroke();
  if (s.firing) flash(ctx, 1.0, 0, 0.2);
  ctx.restore();
  for (let i = 1; i < Math.ceil(s.men); i++) {
    const bx = (-1.4 - (i % 2) * 1.1 - Math.floor(i / 3) * 0.8) * GUN, by = ((i % 3) - 1) * 1.3 * GUN + 0.4;
    soldier(ctx, p, s.x + bx * ca - by * sa, s.y + bx * sa + by * ca, s.aim, s.prone, i === 1 ? 0 : 1.1, false, 0, s.side);
  }
}

function atrifle(ctx: CanvasRenderingContext2D, s: SpriteState, p: Palette) {
  if (s.moving) return drawSquad(ctx, s, p, Math.ceil(s.men), 1.5);
  const ca = Math.cos(s.aim), sa = Math.sin(s.aim);
  soldier(ctx, p, s.x, s.y, s.aim, true, 1.75, s.firing, 0, s.side);
  if (s.men > 1) soldier(ctx, p, s.x + (-0.6 * ca + 1.4 * sa) * GUN, s.y + (-0.6 * sa - 1.4 * ca) * GUN, s.aim, true, 1.1, false, 0, s.side);
}

// ------------------------------------------------------------------ Einstieg

export function drawSprite(ctx: CanvasRenderingContext2D, s: SpriteState) {
  const p = PAL[s.side];
  const k = s.look.kind;
  if ((k === "tank" || k === "tankette" || k === "car") && hasModel(s.look.model)) return vehicle(ctx, s);
  switch (k) {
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

/** Position der Mündung in Weltkoordinaten (für Mündungsrauch) */
export function muzzlePoint(look: Look, side: Nation, x: number, y: number, heading: number, aim: number): { x: number; y: number } {
  if (look.model && (look.kind === "tank" || look.kind === "car")) {
    const img = vehicleImage(look.model, side, 0, false);
    if (img) {
      const tx = x + (img.tx * Math.cos(heading) - img.ty * Math.sin(heading)) * S;
      const ty = y + (img.tx * Math.sin(heading) + img.ty * Math.cos(heading)) * S;
      return { x: tx + Math.cos(aim) * img.muzzle * S, y: ty + Math.sin(aim) * img.muzzle * S };
    }
  }
  if (look.kind === "tankette") return { x: x + Math.cos(heading) * 1.6 * S, y: y + Math.sin(heading) * 1.6 * S };
  if (look.kind === "atgun" || look.kind === "fieldgun" || look.kind === "howitzer") {
    const l = ((look.barrel ?? 2) + 0.2) * GUN;
    return { x: x + Math.cos(aim) * l, y: y + Math.sin(aim) * l };
  }
  return { x: x + Math.cos(aim) * 2, y: y + Math.sin(aim) * 2 };
}

/** ungefährer Radius der Figur in m (für Auswahlring und Klickfläche) */
export function spriteRadius(look: Look): number {
  if (look.len) return (look.len * S) / 2 + 0.6;
  if (look.kind === "inf" || look.kind === "horse" || look.kind === "moto") return 7 * MAN;
  if (look.kind === "howitzer" || look.kind === "fieldgun") return 4 * GUN;
  return 3.5 * GUN;
}
