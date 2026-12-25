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
import { WEAPONS, drawHouse, weaponLen, type Overlay, type TerrainLayers } from "./renderer";
import { PAL, drawBarrier, type Palette } from "./sprites";
import { drawBasesGround, drawFlag, teamColor, zoneLabel } from "./bases";
import { BUILDINGS, type Building } from "../sim/world";
import { V, flash, hash, line3, onGround, prism, rect, shade } from "./prim";
import { drawBikeModel, drawGunModel, drawHorseModel, drawMortarModel, drawVehicle, gunTeam } from "./vehicles";
import { drawBarrierPiece, drawProp, drawTreeSprite, propsIn } from "./flora";
import { TerrainTiles, crossingSpans, grainTexture } from "./terrain";
import { Effects, bloodPool } from "./effects";
import { drawIsoHouse, drawYards, drawHouseShadows, houseOverlay } from "./houses";
import type { Nation as N2 } from "../data/types";

/** ab hier volle Figuren, darunter vereinfacht */
export const ISO_DETAIL = 0.75;
/** Vergrösserung der Figuren gegenüber dem Massstab */
let E_MAN = 2.5;
let E_VEH = 2.7;
const HORSE = ["#5a3b24", "#3b2a1c", "#7a5232"];
/** Blickrichtung (aus der Kamera, für Drehung mit Q/E) */
/** Nah heran: Figuren fast im echten Massstab wie in Defilade, weiter weg leicht vergrössert */
function setScale(cam: Camera) {
  V.x = cam.vx;
  V.y = cam.vy;
  V.zoom = cam.zoom;
  const t = Math.max(0, Math.min(1, (cam.zoom - 2) / 5));
  E_MAN = 2.2 - 0.72 * t;
  E_VEH = 2.3 - 0.9 * t;
}

export interface IsoHelpers {
  terrain: TerrainLayers;
  aims: Map<number, number>;
  viewer: Nation | null;
  isShown: (u: Unit) => boolean;
  drawSymbolAt: (ctx: CanvasRenderingContext2D, u: Unit, sx: number, sy: number, alpha: number, size: number) => void;
}

let detailPat: CanvasPattern | null = null;
let vignette: HTMLCanvasElement | null = null;
let effects = new Effects();
let effectsWorld: unknown = null;
let tiles: TerrainTiles | null = null;
let tilesMap: unknown = null;

let hoverHouse = -1;

const SHOUT: Record<Nation, Record<"medic" | "cover" | "tank" | "retreat" | "contact" | "grenade" | "throw", string>> = {
  DE: { medic: "Sanitäter!", cover: "Deckung!", tank: "Panzer!", retreat: "Zurück!", contact: "Feind!", grenade: "Granate!", throw: "Handgranate!" },
  PL: { medic: "Sanitariusz!", cover: "Kryj się!", tank: "Czołg!", retreat: "Odwrót!", contact: "Nieprzyjaciel!", grenade: "Granat!", throw: "Rzucam!" },
};

// ------------------------------------------------------------------ Häuser und Bäume

export function drawIsoTree(ctx: CanvasRenderingContext2D, cam: Camera, t: Tree, k: number, alpha: number) {
  const z = cam.zoom;
  const trunkH = t.conifer ? 2.5 : 3.5;
  line3(ctx, cam, t.x, t.y, 0, t.x, t.y, trunkH + 1, "#4a3826", Math.max(1, 0.45 * z));
  ctx.globalAlpha = alpha;
  const sh = hash(Math.round(t.x * 3), Math.round(t.y * 3));
  if (t.conifer) {
    // Kiefern und Fichten: Etagen, Schattenseite dunkler
    for (let i = 0; i < 4; i++) {
      const base = cam.toScreen(t.x, t.y, trunkH + i * 2.1), tip = cam.toScreen(t.x, t.y, trunkH + i * 2.1 + 3.6);
      const r = t.r * (1 - i * 0.2) * z * 0.8;
      ctx.fillStyle = "#2a4228";
      ctx.beginPath();
      ctx.moveTo(base.x - r, base.y);
      ctx.lineTo(base.x + r, base.y + r * 0.12);
      ctx.lineTo(tip.x, tip.y);
      ctx.fill();
      ctx.fillStyle = sh > 0.5 ? "#3c5c38" : "#36553a";
      ctx.beginPath();
      ctx.moveTo(base.x - r, base.y);
      ctx.lineTo(base.x - r * 0.05, base.y + r * 0.08);
      ctx.lineTo(tip.x, tip.y);
      ctx.fill();
    }
  } else {
    // Laubbaum: mehrere Blätterballen, oben links Licht, unten rechts Schatten
    const c = cam.toScreen(t.x, t.y, trunkH + t.r * 0.8);
    const r = t.r * z * 0.8;
    const base = k % 2 ? "#4c6c37" : "#577a40";
    const blobs: [number, number, number][] = [[0, 0, 1], [-0.45, 0.15, 0.7], [0.45, 0.2, 0.7], [0.05, -0.45, 0.65], [-0.2, 0.4, 0.55]];
    ctx.fillStyle = "#3b5530";
    for (const [dx, dy, rr] of blobs) {
      ctx.beginPath();
      ctx.arc(c.x + dx * r + r * 0.08, c.y + dy * r + r * 0.1, r * rr * 0.75, 0, Math.PI * 2);
      ctx.fill();
    }
    ctx.fillStyle = base;
    for (const [dx, dy, rr] of blobs) {
      ctx.beginPath();
      ctx.arc(c.x + dx * r, c.y + dy * r, r * rr * 0.68, 0, Math.PI * 2);
      ctx.fill();
    }
    ctx.fillStyle = "rgba(160,190,100,0.45)";
    for (const [dx, dy, rr] of blobs.slice(0, 4)) {
      ctx.beginPath();
      ctx.arc(c.x + dx * r - r * rr * 0.2, c.y + dy * r - r * rr * 0.25, r * rr * 0.3, 0, Math.PI * 2);
      ctx.fill();
    }
    if (z > 6) {
      // einzelne Blattflecken
      ctx.fillStyle = "rgba(40,60,30,0.35)";
      for (let i = 0; i < 8; i++) {
        ctx.beginPath();
        ctx.arc(c.x + (hash(k, i) - 0.5) * r * 1.4, c.y + (hash(i, k) - 0.5) * r * 1.2, r * 0.08, 0, Math.PI * 2);
        ctx.fill();
      }
    }
  }
  ctx.globalAlpha = 1;
}

// ------------------------------------------------------------------ Soldaten und Fahrzeuge

/** aktuelle Spielzeit für Animationen (Flug, Taumeln) */
let NOW = 0;
/** Geschützbedienung hält keine Gewehre im Anschlag */
function isCrewUnit(u: { def: { look: { kind: string } } }) {
  return ["atgun", "fieldgun", "howitzer", "mortar"].includes(u.def.look.kind);
}

/** liegender Mann (Deckung, verwundet, gefallen, nach dem Wegschleudern), in der Bodenebene */
function lyingMan(ctx: CanvasRenderingContext2D, cam: Camera, p: Palette, s: Soldier, x: number, y: number, h: number, face: number, wlen: number, firing: boolean, roll: number, wname?: string) {
  const dead = s.state === "dead";
  const down = s.state !== "ok";
  onGround(ctx, cam, x, y, face, h, () => {
    ctx.scale(E_MAN, E_MAN);
    // Schatten nach Südosten
    if (h < 0.2) {
      ctx.fillStyle = "rgba(10,14,8,0.28)";
      ctx.beginPath();
      ctx.ellipse(-0.25, 0.22, 0.95, 0.32, 0, 0, Math.PI * 2);
      ctx.fill();
    }
    ctx.rotate(roll);
    // Beine (gespreizt), Stiefel; beim Kriechen wird abwechselnd ein Knie angezogen
    ctx.lineCap = "round";
    ctx.strokeStyle = shade(p.uniform, 0.72);
    ctx.lineWidth = 0.15;
    const crawling = !!s.crawl && s.moving && !down;
    const ph = crawling ? Math.sin(NOW * 5 + s.id) : 0;
    ctx.beginPath();
    if (crawling) {
      for (const sg of [-1, 1]) {
        const bend = Math.max(0, ph * sg);
        ctx.moveTo(-0.25, sg * 0.07);
        ctx.lineTo(-0.55 + bend * 0.15, sg * (0.18 + bend * 0.3));
        ctx.lineTo(-0.98 + bend * 0.3, sg * 0.14);
      }
    } else {
      ctx.moveTo(-0.25, -0.07);
      ctx.lineTo(-0.98, down ? -0.3 : -0.16);
      ctx.moveTo(-0.25, 0.07);
      ctx.lineTo(-0.98, down ? 0.22 : 0.16);
    }
    ctx.stroke();
    ctx.strokeStyle = "#1e1a16";
    ctx.lineWidth = 0.16;
    ctx.beginPath();
    ctx.moveTo(-0.86, down ? -0.27 : -0.15);
    ctx.lineTo(-1.04, down ? -0.32 : -0.17);
    ctx.moveTo(-0.86, down ? 0.2 : 0.15);
    ctx.lineTo(-1.04, down ? 0.24 : 0.17);
    ctx.stroke();
    // Rumpf mit Koppel
    ctx.fillStyle = p.uniform;
    ctx.beginPath();
    ctx.ellipse(0.05, 0, 0.36, 0.2, 0, 0, Math.PI * 2);
    ctx.fill();
    ctx.strokeStyle = "rgba(0,0,0,0.35)";
    ctx.lineWidth = 0.03;
    ctx.stroke();
    ctx.fillStyle = "#2a241c";
    ctx.fillRect(-0.26, -0.18, 0.06, 0.36);
    ctx.fillStyle = shade(p.uniform, 0.6); // Gepäck
    ctx.fillRect(-0.05, -0.12, 0.26, 0.24);
    // Arme nach vorn zur Waffe
    ctx.strokeStyle = shade(p.uniform, 0.9);
    ctx.lineWidth = 0.1;
    ctx.beginPath();
    if (crawling) {
      // Ellbogen abwechselnd vor
      ctx.moveTo(0.3, -0.17);
      ctx.lineTo(0.5 + 0.15 * ph, -0.3);
      ctx.moveTo(0.3, 0.17);
      ctx.lineTo(0.5 - 0.15 * ph, 0.3);
    } else if (!down) {
      ctx.moveTo(0.3, -0.17);
      ctx.lineTo(0.62, -0.09);
      ctx.moveTo(0.3, 0.17);
      ctx.lineTo(0.55, 0.12);
    } else {
      ctx.moveTo(0.3, -0.17);
      ctx.lineTo(0.45, -0.45);
      ctx.moveTo(0.3, 0.17);
      ctx.lineTo(0.12, 0.42);
    }
    ctx.stroke();
    // Kopf und Helm
    ctx.fillStyle = "#c9a88a";
    ctx.beginPath();
    ctx.arc(0.5, 0, 0.1, 0, Math.PI * 2);
    ctx.fill();
    if (!dead || hash(s.id, 3) > 0.3) {
      ctx.fillStyle = p.helmet;
      ctx.beginPath();
      ctx.ellipse(dead ? 0.47 : 0.5, 0, 0.15, 0.14, 0, 0, Math.PI * 2);
      ctx.fill();
      ctx.strokeStyle = "rgba(0,0,0,0.35)";
      ctx.lineWidth = 0.025;
      ctx.stroke();
    }
    if (wlen) {
      const wx = down ? 0.1 : 0.4, wy = down ? 0.5 : 0.04;
      const Wd = wname ? WEAPONS[wname] : undefined;
      const a0 = wx - 0.3, a1 = wx + wlen;
      if (Wd) for (const [f0, f1, th, mat] of Wd.seg) {
        ctx.strokeStyle = WMAT[mat] ?? WMAT.metal;
        ctx.lineWidth = th * 1.4;
        ctx.beginPath();
        ctx.moveTo(a0 + (a1 - a0) * f0, wy);
        ctx.lineTo(a0 + (a1 - a0) * f1, wy);
        ctx.stroke();
      }
      else {
        ctx.strokeStyle = WMAT.wood; ctx.lineWidth = 0.08;
        ctx.beginPath(); ctx.moveTo(a0, wy); ctx.lineTo(wx + wlen * 0.45, wy); ctx.stroke();
        ctx.strokeStyle = WMAT.metal; ctx.lineWidth = 0.05;
        ctx.beginPath(); ctx.moveTo(wx + wlen * 0.4, wy); ctx.lineTo(a1, wy); ctx.stroke();
      }
      if (Wd?.tripod && !down) {
        // Lafette bzw. Dreibein unter dem Gehäuse: zwei Beine nach vorn, eins nach hinten
        const tx = a0 + (a1 - a0) * 0.35;
        ctx.strokeStyle = WMAT.metal; ctx.lineWidth = 0.045;
        ctx.beginPath();
        ctx.moveTo(tx, wy); ctx.lineTo(tx + 0.45, wy - 0.4);
        ctx.moveTo(tx, wy); ctx.lineTo(tx + 0.45, wy + 0.4);
        ctx.moveTo(tx, wy); ctx.lineTo(tx - 0.6, wy);
        ctx.stroke();
      }
      if (Wd?.bipod && !down) {
        // Zweibein liegt auf: zwei kurze Striche zur Seite
        const bx = a0 + (a1 - a0) * Wd.bipod;
        ctx.strokeStyle = WMAT.metal; ctx.lineWidth = 0.03;
        ctx.beginPath(); ctx.moveTo(bx, wy); ctx.lineTo(bx + 0.08, wy - 0.18); ctx.moveTo(bx, wy); ctx.lineTo(bx + 0.08, wy + 0.18); ctx.stroke();
      }
      if (firing && !down) {
        ctx.fillStyle = "rgba(255,225,130,0.95)";
        ctx.beginPath();
        ctx.arc(wx + wlen + 0.15, wy, 0.18, 0, Math.PI * 2);
        ctx.fill();
      }
    }
  });
}

/**
 * Soldat in realistischen Proportionen (Kopf etwa ein Achtel der Grösse), wie die vorgerenderten
 * Figuren in Defilade und Sudden Strike: Stiefel, Hose, Feldbluse mit Koppel und Patronentaschen,
 * Gepäck, Arme an der Waffe, Holzschaft, Stahlhelm M35 bzw. wz. 31, Schatten nach Südosten.
 */
/** Handwaffe nach den Abschnitten in vehiclegeo.json (_waffen) entlang von a nach b zeichnen */
const WMAT: Record<string, string> = { wood: "#6a4628", metal: "#1d1d1a", jacket: "#2a2a26", bakelite: "#2b211b" };
function drawGunArm(ctx: CanvasRenderingContext2D, a: { x: number; y: number }, b: { x: number; y: number }, name: string | undefined, z: number, legs = false) {
  const W = name ? WEAPONS[name] : undefined;
  const dx = b.x - a.x, dy = b.y - a.y;
  const L = Math.hypot(dx, dy) || 1;
  const nx = -dy / L, ny = dx / L;
  ctx.lineCap = "butt";
  if (!W) {
    ctx.strokeStyle = WMAT.wood;
    ctx.lineWidth = Math.max(1.2, 0.09 * z);
    ctx.beginPath(); ctx.moveTo(a.x, a.y); ctx.lineTo(a.x + dx * 0.55, a.y + dy * 0.55); ctx.stroke();
    ctx.strokeStyle = WMAT.metal;
    ctx.lineWidth = Math.max(0.8, 0.05 * z);
    ctx.beginPath(); ctx.moveTo(a.x + dx * 0.5, a.y + dy * 0.5); ctx.lineTo(b.x, b.y); ctx.stroke();
    ctx.lineCap = "round";
    return;
  }
  // Kolben unter die Linie, Lauf darauf: Stärke in Metern, auf mindestens einen Pixel
  for (const [f0, f1, th, mat] of W.seg) {
    ctx.strokeStyle = WMAT[mat] ?? WMAT.metal;
    ctx.lineWidth = Math.max(mat === "metal" ? 0.8 : 1.1, th * 1.5 * z);
    ctx.beginPath();
    ctx.moveTo(a.x + dx * f0, a.y + dy * f0);
    ctx.lineTo(a.x + dx * f1, a.y + dy * f1);
    ctx.stroke();
    if (mat === "jacket" && z > 10) {
      // Kühlmantel mit Löchern
      ctx.fillStyle = "rgba(120,120,110,0.5)";
      for (let k = 0; k < 6; k++) {
        const f = f0 + ((k + 0.5) / 6) * (f1 - f0);
        ctx.fillRect(a.x + dx * f - 0.01 * z, a.y + dy * f - 0.01 * z, Math.max(1, 0.02 * z), Math.max(1, 0.02 * z));
      }
    }
  }
  // Holzschaft mit hellerer Oberkante
  if (z > 10) {
    ctx.strokeStyle = "rgba(255,230,190,0.18)";
    ctx.lineWidth = Math.max(0.5, 0.02 * z);
    const s0 = W.seg[0];
    if (s0[3] === "wood") { ctx.beginPath(); ctx.moveTo(a.x + nx * 0.02 * z, a.y + ny * 0.02 * z - 0.02 * z); ctx.lineTo(a.x + dx * s0[1], a.y + dy * s0[1] - 0.02 * z); ctx.stroke(); }
  }
  ctx.strokeStyle = WMAT.metal;
  ctx.lineWidth = Math.max(0.7, 0.03 * z);
  if (W.mag) {
    // Kastenmagazin nach unten (rkm wz. 28)
    const m = { x: a.x + dx * W.mag, y: a.y + dy * W.mag };
    ctx.beginPath(); ctx.moveTo(m.x, m.y); ctx.lineTo(m.x, m.y + 0.12 * z); ctx.stroke();
  }
  if (W.drum) {
    // Gurttrommel am MG 34
    const m = { x: a.x + dx * W.drum, y: a.y + dy * W.drum };
    ctx.fillStyle = "#3a3a30";
    ctx.beginPath(); ctx.ellipse(m.x, m.y + 0.07 * z, 0.06 * z, 0.06 * z, 0, 0, Math.PI * 2); ctx.fill();
  }
  if (W.belt) {
    const m = { x: a.x + dx * W.belt, y: a.y + dy * W.belt };
    ctx.strokeStyle = "#8a6a2a";
    ctx.lineWidth = Math.max(0.7, 0.035 * z);
    ctx.beginPath(); ctx.moveTo(m.x, m.y); ctx.quadraticCurveTo(m.x - nx * 0.1 * z, m.y + 0.2 * z, m.x + nx * 0.05 * z, m.y + 0.3 * z); ctx.stroke();
  }
  if (legs && W.bipod) {
    const m = { x: a.x + dx * W.bipod, y: a.y + dy * W.bipod };
    ctx.strokeStyle = WMAT.metal;
    ctx.lineWidth = Math.max(0.6, 0.025 * z);
    ctx.beginPath();
    ctx.moveTo(m.x, m.y); ctx.lineTo(m.x - 0.08 * z, m.y + 0.3 * z);
    ctx.moveTo(m.x, m.y); ctx.lineTo(m.x + 0.08 * z, m.y + 0.3 * z);
    ctx.stroke();
  }
  ctx.lineCap = "round";
}

function isoMan(ctx: CanvasRenderingContext2D, cam: Camera, p: Palette, s: Soldier, wlen: number, firing: boolean, kneel: boolean, ready = true, lift = 0, wname?: string) {
  const z = cam.zoom * E_MAN;
  const cs = (px: number, py: number, h = 0) => cam.toScreen(px, py, h + lift);
  const down = s.state !== "ok";
  // durch die Luft geschleudert
  if (s.fly && NOW - s.fly.t0 < s.fly.dur) {
    const k = Math.max(0, (NOW - s.fly.t0) / s.fly.dur);
    const x = s.fly.x0 + (s.x - s.fly.x0) * k, y = s.fly.y0 + (s.y - s.fly.y0) * k;
    const peak = Math.hypot(s.x - s.fly.x0, s.y - s.fly.y0) * 0.45;
    lyingMan(ctx, cam, p, s, x, y, 4 * k * (1 - k) * peak / E_MAN, s.face, 0, false, k * 5);
    return;
  }
  if (s.prone || down) {
    lyingMan(ctx, cam, p, s, s.x, s.y, 0, s.face, wlen, firing, 0, wname);
    return;
  }
  const dazed = !!s.daze && s.daze > NOW;
  const sway = dazed ? Math.sin(NOW * 3.1 + s.id) * 0.35 : 0;
  const x = s.x + sway * 0.5, y = s.y;
  // Höhen und Breiten im gleichen Massstab (vorher waren die Figuren zu gedrungen)
  const sz = E_MAN * (0.95 + hash(s.id, 77) * 0.1);
  const H = (v: number) => cs(x, y, v * sz * (kneel ? 0.72 : 1));
  const foot = cs(x, y, 0);
  const hip = H(0.92), chest = H(1.25), shoulder = H(1.42), head = H(1.62);
  const near = z > 9;
  const de = p === PAL.DE;
  const fx = Math.cos(s.face), fy = Math.sin(s.face);
  const away = fx * V.x + fy * V.y < 0;
  const scr = cs(x + fx, y + fy, 0);
  const sideX = Math.sign(scr.x - foot.x) || 1;
  const lean = (dazed ? sway * 0.25 : 0) * z;
  // Schatten, nach Südosten gestreckt wie bei Häusern und Bäumen
  ctx.fillStyle = lift ? "rgba(0,0,0,0)" : "rgba(10,14,8,0.3)";
  ctx.beginPath();
  ctx.ellipse(foot.x + 0.45 * z, foot.y + 0.08 * z, 0.55 * z, 0.16 * z, 0.35, 0, Math.PI * 2);
  ctx.fill();
  // Beine mit Schrittbewegung
  ctx.lineCap = "round";
  const step = s.moving ? Math.sin(NOW * 9 + s.id) * 0.16 * z : 0;
  const legW = 0.15 * z;
  const seated = lift !== 0;
  if (seated && lift > -0.3 * E_MAN) {
    // sitzend (Sattel, Kradsitz, Seitenwagen): Oberschenkel nach vorn, Unterschenkel nach unten
    for (const sg of [-1, 1]) {
      const kq = cs(x + fx * 0.38 * E_MAN - fy * sg * 0.14 * E_MAN, y + fy * 0.38 * E_MAN + fx * sg * 0.14 * E_MAN, 0.78 * sz);
      const fq = cs(x + fx * 0.32 * E_MAN - fy * sg * 0.16 * E_MAN, y + fy * 0.32 * E_MAN + fx * sg * 0.16 * E_MAN, 0.36 * sz);
      ctx.strokeStyle = shade(p.uniform, 0.72);
      ctx.lineWidth = legW;
      ctx.beginPath();
      ctx.moveTo(hip.x + sg * 0.07 * z, hip.y);
      ctx.lineTo(kq.x, kq.y);
      ctx.lineTo(fq.x, fq.y);
      ctx.stroke();
      ctx.strokeStyle = de ? "#1d1915" : "#3b2d20";
      ctx.lineWidth = legW * 1.08;
      ctx.beginPath();
      ctx.moveTo(kq.x + (fq.x - kq.x) * 0.4, kq.y + (fq.y - kq.y) * 0.4);
      ctx.lineTo(fq.x, fq.y);
      ctx.stroke();
    }
  }
  for (const sg of seated ? [] : [-1, 1]) {
    const fxp = foot.x + sg * 0.09 * z - sg * step, kx = hip.x + sg * 0.07 * z;
    if (kneel) {
      // ein Knie am Boden, das andere aufgestellt
      const knee = { x: hip.x + sg * 0.2 * z * sideX, y: hip.y + (foot.y - hip.y) * (sg > 0 ? 0.55 : 0.95) };
      ctx.strokeStyle = shade(p.uniform, 0.72);
      ctx.lineWidth = legW;
      ctx.beginPath();
      ctx.moveTo(kx, hip.y);
      ctx.lineTo(knee.x, knee.y);
      ctx.lineTo(knee.x - sg * 0.12 * z * sideX, foot.y);
      ctx.stroke();
      continue;
    }
    const knee = { x: (kx + fxp) / 2 + sg * step * 0.15, y: hip.y + (foot.y - hip.y) * 0.5 };
    ctx.strokeStyle = shade(p.uniform, 0.72);
    ctx.lineWidth = legW;
    ctx.beginPath();
    ctx.moveTo(kx, hip.y);
    ctx.lineTo(knee.x, knee.y);
    ctx.lineTo(fxp, foot.y - 0.05 * z);
    ctx.stroke();
    // Marschstiefel (deutsch) bzw. Schnürschuhe mit Wickelgamaschen (polnisch)
    ctx.strokeStyle = de ? "#1d1915" : "#3b2d20";
    ctx.lineWidth = legW * 1.08;
    ctx.beginPath();
    ctx.moveTo(knee.x + (fxp - knee.x) * (de ? 0.35 : 0.6), knee.y + (foot.y - knee.y) * (de ? 0.35 : 0.6));
    ctx.lineTo(fxp + sideX * 0.06 * z, foot.y - 0.02 * z);
    ctx.stroke();
  }
  // Gepäck (Tornister, Brotbeutel, Spaten), auf der Rückenseite
  const pack = () => {
    ctx.fillStyle = shade(p.uniform, 0.62);
    ctx.beginPath();
    ctx.roundRect(chest.x - sideX * 0.26 * z - 0.12 * z + lean, chest.y - 0.14 * z, 0.24 * z, 0.3 * z, 0.05 * z);
    ctx.fill();
    if (near) {
      ctx.strokeStyle = "#5b4a32"; // Spatenstiel
      ctx.lineWidth = 0.05 * z;
      ctx.beginPath();
      ctx.moveTo(hip.x - sideX * 0.2 * z, hip.y + 0.05 * z);
      ctx.lineTo(hip.x - sideX * 0.24 * z, hip.y - 0.25 * z);
      ctx.stroke();
    }
  };
  // Gasmaskenbüchse (deutsch, geriffelte Blechdose) bzw. Gasmaskentasche, Feldflasche, Brotbeutel
  const gear = () => {
    if (!near) return;
    const gx = hip.x - sideX * 0.2 * z + lean, gy = hip.y - 0.02 * z;
    if (de) {
      ctx.fillStyle = "#59604e";
      ctx.beginPath();
      ctx.roundRect(gx - 0.07 * z, gy - 0.05 * z, 0.14 * z, 0.3 * z, 0.06 * z);
      ctx.fill();
      ctx.strokeStyle = "rgba(0,0,0,0.3)";
      ctx.lineWidth = Math.max(0.5, 0.015 * z);
      for (let k = 1; k < 4; k++) {
        ctx.beginPath();
        ctx.moveTo(gx - 0.07 * z, gy - 0.05 * z + k * 0.075 * z);
        ctx.lineTo(gx + 0.07 * z, gy - 0.05 * z + k * 0.075 * z);
        ctx.stroke();
      }
    } else {
      ctx.fillStyle = "#6a6440";
      ctx.fillRect(gx - 0.09 * z, gy - 0.02 * z, 0.18 * z, 0.18 * z);
    }
    // Feldflasche und Brotbeutel an der anderen Seite
    ctx.fillStyle = "#4a4434";
    ctx.beginPath();
    ctx.ellipse(hip.x + sideX * 0.2 * z + lean, hip.y + 0.06 * z, 0.06 * z, 0.09 * z, 0, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillStyle = shade(p.uniform, 0.8);
    ctx.fillRect(hip.x + sideX * 0.05 * z - 0.07 * z + lean, hip.y + 0.02 * z, 0.14 * z, 0.12 * z);
  };
  if (!away) {
    pack();
    gear();
  }
  // Feldbluse: Schultern breiter als die Hüfte, links etwas heller (Licht von Nordwesten)
  const torso = (col: string) => {
    ctx.fillStyle = col;
    ctx.beginPath();
    ctx.moveTo(shoulder.x - 0.22 * z + lean, shoulder.y);
    ctx.lineTo(shoulder.x + 0.22 * z + lean, shoulder.y);
    ctx.lineTo(hip.x + 0.17 * z, hip.y + 0.06 * z);
    ctx.lineTo(hip.x - 0.17 * z, hip.y + 0.06 * z);
    ctx.closePath();
    ctx.fill();
  };
  torso(p.uniform);
  ctx.strokeStyle = "rgba(0,0,0,0.38)";
  ctx.lineWidth = Math.max(0.6, 0.03 * z);
  ctx.stroke();
  ctx.fillStyle = "rgba(255,255,240,0.1)";
  ctx.beginPath();
  ctx.moveTo(shoulder.x - 0.22 * z + lean, shoulder.y);
  ctx.lineTo(shoulder.x + lean, shoulder.y);
  ctx.lineTo(hip.x, hip.y + 0.06 * z);
  ctx.lineTo(hip.x - 0.17 * z, hip.y + 0.06 * z);
  ctx.fill();
  // Koppel mit Patronentaschen
  ctx.fillStyle = "#29231b";
  ctx.fillRect(hip.x - 0.18 * z, hip.y - 0.05 * z, 0.36 * z, 0.06 * z);
  if (near) {
    ctx.fillStyle = "#3e3324";
    ctx.fillRect(hip.x - 0.16 * z, hip.y - 0.1 * z, 0.1 * z, 0.09 * z);
    ctx.fillRect(hip.x + 0.06 * z, hip.y - 0.1 * z, 0.1 * z, 0.09 * z);
  }
  if (away) {
    gear();
    pack();
  }
  // Waffe und Arme
  const aimH = kneel ? 1.0 : 1.3;
  const throwing = s.throwAt !== undefined && NOW - s.throwAt < 0.55;
  const reloading = !!s.reload && s.reload > NOW && !throwing;
  if (throwing) {
    // Wurf: Arm holt hinter dem Kopf aus und schnellt nach vorn, die Waffe hängt in der anderen Hand
    const k = (NOW - s.throwAt!) / 0.55;
    const swing = -1.2 + k * 2.6; // Winkel von hinten nach vorn
    const sh = { x: shoulder.x + sideX * 0.15 * z + lean, y: shoulder.y };
    const hand = { x: sh.x + Math.sin(swing) * 0.5 * z * sideX, y: sh.y - Math.cos(swing) * 0.5 * z };
    ctx.strokeStyle = shade(p.uniform, 0.88);
    ctx.lineWidth = 0.09 * z;
    ctx.beginPath();
    ctx.moveTo(sh.x, sh.y);
    ctx.lineTo(hand.x, hand.y);
    ctx.moveTo(shoulder.x - sideX * 0.17 * z + lean, shoulder.y + 0.05 * z);
    ctx.lineTo(hip.x - sideX * 0.22 * z, hip.y);
    ctx.stroke();
    if (k < 0.55) {
      ctx.strokeStyle = de ? "#4a4030" : "#3c4a30";
      ctx.lineWidth = Math.max(1, 0.06 * z);
      ctx.beginPath();
      ctx.moveTo(hand.x, hand.y);
      ctx.lineTo(hand.x + 0.15 * z * sideX, hand.y - 0.2 * z);
      ctx.stroke();
    }
  } else if (reloading && wlen) {
    // Nachladen: Gewehr schräg vor der Brust, Hand am Verschluss bzw. am Magazin
    const top = { x: chest.x + sideX * 0.45 * z, y: chest.y - 0.55 * z };
    const bot = { x: chest.x - sideX * 0.25 * z, y: hip.y + 0.05 * z };
    ctx.strokeStyle = "#5b3e24";
    ctx.lineWidth = Math.max(1.2, 0.09 * z);
    ctx.beginPath();
    ctx.moveTo(bot.x, bot.y);
    ctx.lineTo((bot.x + top.x) / 2, (bot.y + top.y) / 2);
    ctx.stroke();
    ctx.strokeStyle = "#181814";
    ctx.lineWidth = Math.max(0.8, 0.05 * z);
    ctx.beginPath();
    ctx.moveTo((bot.x + top.x) / 2, (bot.y + top.y) / 2);
    ctx.lineTo(top.x, top.y);
    ctx.stroke();
    const bolt = Math.sin(NOW * 7 + s.id) * 0.06 * z;
    ctx.strokeStyle = shade(p.uniform, 0.88);
    ctx.lineWidth = 0.09 * z;
    ctx.beginPath();
    ctx.moveTo(shoulder.x - 0.17 * z + lean, shoulder.y + 0.05 * z);
    ctx.lineTo((bot.x + top.x) / 2 + bolt, (bot.y + top.y) / 2 + 0.05 * z);
    ctx.moveTo(shoulder.x + 0.17 * z + lean, shoulder.y + 0.05 * z);
    ctx.lineTo(bot.x + (top.x - bot.x) * 0.3, bot.y + (top.y - bot.y) * 0.3);
    ctx.stroke();
  } else if (wlen && !dazed && ready) {
    const dir = cs(x + fx * wlen * E_MAN, y + fy * wlen * E_MAN, aimH * sz);
    const back = cs(x - fx * 0.22 * E_MAN, y - fy * 0.22 * E_MAN, (aimH - 0.06) * sz);
    drawGunArm(ctx, back, dir, wname, z);
    const grip = { x: back.x + (dir.x - back.x) * 0.48, y: back.y + (dir.y - back.y) * 0.48 };
    ctx.strokeStyle = shade(p.uniform, 0.88);
    ctx.lineWidth = 0.09 * z;
    ctx.beginPath();
    ctx.moveTo(shoulder.x - 0.17 * z + lean, shoulder.y + 0.05 * z);
    ctx.lineTo(back.x, back.y + 0.03 * z);
    ctx.moveTo(shoulder.x + 0.17 * z + lean, shoulder.y + 0.05 * z);
    ctx.lineTo(grip.x, grip.y);
    ctx.stroke();
    if (firing) flash(ctx, dir.x, dir.y, 0.4 * z);
  } else {
    // Arme hängen, Gewehr umgehängt bzw. gesenkt
    ctx.strokeStyle = shade(p.uniform, 0.88);
    ctx.lineWidth = 0.09 * z;
    ctx.beginPath();
    for (const sg of [-1, 1]) {
      ctx.moveTo(shoulder.x + sg * 0.19 * z + lean, shoulder.y + 0.05 * z);
      // beim Gehen schwingen die Arme gegengleich zu den Beinen
      const swing = s.moving ? Math.sin(NOW * 9 + s.id) * sg * 0.1 * z : 0;
      ctx.lineTo(hip.x + sg * 0.24 * z + lean * 1.5 + swing, hip.y - 0.05 * z + (dazed ? Math.sin(NOW * 4 + sg) * 0.05 * z : 0));
    }
    ctx.stroke();
    if (wlen) {
      // umgehängt, Mündung nach oben; Länge im Bildmassstab der Figur
      const L = (wlen + 0.22) * z;
      const b0 = { x: hip.x - sideX * 0.14 * z, y: hip.y + 0.2 * z };
      const ang = Math.atan2(shoulder.y - 0.1 * z - b0.y, shoulder.x + sideX * 0.15 * z - b0.x);
      drawGunArm(ctx, b0, { x: b0.x + Math.cos(ang) * L, y: b0.y + Math.sin(ang) * L }, wname, z);
    }
  }
  // Kopf und Helm
  const hx = head.x + lean * 1.4;
  ctx.fillStyle = "#c4a184";
  ctx.beginPath();
  ctx.arc(hx, head.y + 0.02 * z, 0.1 * z, 0, Math.PI * 2);
  ctx.fill();
  ctx.fillStyle = p.helmet;
  ctx.beginPath();
  if (de) {
    // Stahlhelm M35: hohe Glocke, ausgestellter Nackenschirm
    ctx.moveTo(hx - 0.16 * z, head.y + 0.03 * z);
    ctx.quadraticCurveTo(hx - 0.15 * z, head.y - 0.15 * z, hx, head.y - 0.16 * z);
    ctx.quadraticCurveTo(hx + 0.15 * z, head.y - 0.15 * z, hx + 0.16 * z, head.y + 0.03 * z);
    ctx.lineTo(hx + 0.11 * z, head.y - 0.01 * z);
    ctx.lineTo(hx - 0.11 * z, head.y - 0.01 * z);
    ctx.closePath();
  } else {
    // wz. 31: runder, mit schmalem Rand
    ctx.ellipse(hx, head.y - 0.03 * z, 0.14 * z, 0.12 * z, 0, Math.PI, 0);
    ctx.rect(hx - 0.155 * z, head.y - 0.04 * z, 0.31 * z, 0.035 * z);
  }
  ctx.fill();
  ctx.strokeStyle = "rgba(0,0,0,0.4)";
  ctx.lineWidth = Math.max(0.5, 0.025 * z);
  ctx.stroke();
  ctx.fillStyle = "rgba(255,255,255,0.12)";
  ctx.beginPath();
  ctx.arc(hx - 0.05 * z, head.y - 0.08 * z, 0.05 * z, 0, Math.PI * 2);
  ctx.fill();
  if (dazed) {
    // benommen: kleine Sterne über dem Kopf vermeiden wir, stattdessen schwankt er sichtbar und hält sich den Kopf
    ctx.strokeStyle = shade(p.uniform, 0.88);
    ctx.lineWidth = 0.08 * z;
    ctx.beginPath();
    ctx.moveTo(shoulder.x + 0.15 * z + lean, shoulder.y);
    ctx.lineTo(hx + 0.1 * z, head.y);
    ctx.stroke();
  }
}


function isoVehicle(ctx: CanvasRenderingContext2D, cam: Camera, u: { def: Unit["def"]; side: Nation; x: number; y: number; heading: number; moving?: boolean }, aim: number, firing: boolean, burnt: boolean, id: number) {
  drawVehicle(ctx, cam, u, aim, firing, burnt, id, E_VEH, performance.now() / 1000);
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
  const behind = ca * V.x + sa * V.y < 0;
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
function drawFront(ctx: CanvasRenderingContext2D, w: World, viewer: N2 | null, lineOnly = false) {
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
      if (v > 0) img.data.set([61, 139, 255, 22 * a], i * 4);
      else img.data.set([255, 74, 61, 28 * a], i * 4);
    }
    fc.putImageData(img, 0, 0);
  }
  ctx.imageSmoothingEnabled = true;
  if (!lineOnly) ctx.drawImage(frontCanvas, 0, 0, W * 50, H * 50);
  // Frontlinie als weiche Kontur (Marching Squares über die Zellmitten)
  const ownDE = viewer ? viewer === "DE" : true;
  const v = (x: number, y: number) => w.front[Math.min(H - 1, y) * W + Math.min(W - 1, x)] * (ownDE ? 1 : -1);
  const segs: number[] = [];
  for (let y = 0; y < H - 1; y++) for (let x = 0; x < W - 1; x++) {
    const a = v(x, y), b = v(x + 1, y), c = v(x + 1, y + 1), d = v(x, y + 1);
    const pts: [number, number][] = [];
    const edge = (va: number, vb: number, xa: number, ya: number, xb: number, yb: number) => {
      if ((va > 0) === (vb > 0)) return;
      const t = va / (va - vb);
      pts.push([(xa + (xb - xa) * t + 0.5) * 50, (ya + (yb - ya) * t + 0.5) * 50]);
    };
    edge(a, b, x, y, x + 1, y);
    edge(b, c, x + 1, y, x + 1, y + 1);
    edge(c, d, x + 1, y + 1, x, y + 1);
    edge(d, a, x, y + 1, x, y);
    if (pts.length >= 2) segs.push(pts[0][0], pts[0][1], pts[1][0], pts[1][1]);
    if (pts.length === 4) segs.push(pts[2][0], pts[2][1], pts[3][0], pts[3][1]);
  }
  const line = (col: string, width: number, off: number) => {
    ctx.strokeStyle = col;
    ctx.lineWidth = width;
    ctx.beginPath();
    for (let i = 0; i < segs.length; i += 4) {
      ctx.moveTo(segs[i] + off, segs[i + 1] + off);
      ctx.lineTo(segs[i + 2] + off, segs[i + 3] + off);
    }
    ctx.stroke();
  };
  ctx.lineCap = "round";
  line("rgba(0,0,0,0.25)", 3.5, 0);
  line("rgba(255,240,200,0.7)", 1.6, 0);
}

/** Stück einer Holzbrücke (Joch und Fahrbahn) */
function drawBridgePiece(ctx: CanvasRenderingContext2D, cam: Camera, x0: number, y0: number, x1: number, y1: number, first: boolean, last: boolean) {
  const dx = x1 - x0, dy = y1 - y0, l = Math.hypot(dx, dy) || 1;
  const nx = -dy / l, ny = dx / l, W = 3.2;
  const deck = [{ x: x0 + nx * W, y: y0 + ny * W }, { x: x1 + nx * W, y: y1 + ny * W }, { x: x1 - nx * W, y: y1 - ny * W }, { x: x0 - nx * W, y: y0 - ny * W }];
  // Pfähle des Jochs
  for (const s of [-1, 1]) line3(ctx, cam, x0 + nx * W * 0.8 * s, y0 + ny * W * 0.8 * s, -0.5, x0 + nx * W * 0.8 * s, y0 + ny * W * 0.8 * s, 0.9, "#3a2c1e", Math.max(1.5, 0.35 * cam.zoom));
  prism(ctx, cam, deck, 0.9, 1.25, "#7a5e3e", "#5a4430");
  if (cam.zoom > 3) {
    // Bohlen quer zur Fahrbahn
    ctx.strokeStyle = "rgba(40,28,18,0.45)";
    ctx.lineWidth = Math.max(0.5, 0.05 * cam.zoom);
    ctx.beginPath();
    for (let d = 0.4; d < l; d += 0.6) {
      const a = cam.toScreen(x0 + (dx * d) / l + nx * W, y0 + (dy * d) / l + ny * W, 1.25), b = cam.toScreen(x0 + (dx * d) / l - nx * W, y0 + (dy * d) / l - ny * W, 1.25);
      ctx.moveTo(a.x, a.y);
      ctx.lineTo(b.x, b.y);
    }
    ctx.stroke();
  }
  // Geländer
  for (const s of [-1, 1]) {
    const px0 = x0 + nx * W * s, py0 = y0 + ny * W * s, px1 = x1 + nx * W * s, py1 = y1 + ny * W * s;
    line3(ctx, cam, px0, py0, 1.25, px0, py0, 2.3, "#4a3826", Math.max(1, 0.12 * cam.zoom));
    if (last) line3(ctx, cam, px1, py1, 1.25, px1, py1, 2.3, "#4a3826", Math.max(1, 0.12 * cam.zoom));
    line3(ctx, cam, px0, py0, 2.2, px1, py1, 2.2, "#5a4430", Math.max(1, 0.1 * cam.zoom));
  }
  void first;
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
  NOW = w.time;
  if (effectsWorld !== w) {
    effects = new Effects();
    effectsWorld = w;
  }
  effects.vehScale = E_VEH;
  effects.update(w);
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
  ctx.globalAlpha = 1;
  ctx.globalCompositeOperation = "source-over";
  ctx.fillStyle = "#23271f";
  ctx.fillRect(0, 0, cam.W, cam.H);

  // ---------------------------------------------------------- 1. Boden
  ctx.setTransform(...ground);
  ctx.imageSmoothingEnabled = true;
  // Nah heran scharfe Bodenkacheln (6 px je m); die Grundkarte nur, wo noch Kacheln fehlen
  let allTiles = false;
  if (z > 4.5) {
    if (!tiles || tilesMap !== m) {
      tiles = new TerrainTiles(m);
      tilesMap = m;
    }
    const TS0 = TerrainTiles.TILE;
    allTiles = true;
    for (let ty = Math.max(0, Math.floor(B.y0 / TS0)); allTiles && ty <= Math.min(Math.ceil(m.height / TS0) - 1, Math.floor(B.y1 / TS0)); ty++)
      for (let tx = Math.max(0, Math.floor(B.x0 / TS0)); tx <= Math.min(Math.ceil(m.width / TS0) - 1, Math.floor(B.x1 / TS0)); tx++)
        if (!tiles.get(tx, ty, false)) {
          allTiles = false;
          break;
        }
  }
  if (!allTiles) {
    // nur den sichtbaren Ausschnitt der Grundkarte kopieren
    const S = hp.terrain.base.width / m.width;
    const x0 = Math.max(0, Math.floor(B.x0)), y0 = Math.max(0, Math.floor(B.y0));
    const x1 = Math.min(m.width, Math.ceil(B.x1)), y1 = Math.min(m.height, Math.ceil(B.y1));
    if (x1 > x0 && y1 > y0) ctx.drawImage(hp.terrain.base, x0 * S, y0 * S, (x1 - x0) * S, (y1 - y0) * S, x0, y0, x1 - x0, y1 - y0);
  }
  if (z > 4.5) {
    if (!tiles || tilesMap !== m) {
      tiles = new TerrainTiles(m);
      tilesMap = m;
    }
    const TS = TerrainTiles.TILE;
    let built = 0;
    const cx = cam.cx, cy = cam.cy;
    const list: [number, number][] = [];
    for (let ty = Math.max(0, Math.floor(B.y0 / TS)); ty <= Math.min(Math.ceil(m.height / TS) - 1, Math.floor(B.y1 / TS)); ty++)
      for (let tx = Math.max(0, Math.floor(B.x0 / TS)); tx <= Math.min(Math.ceil(m.width / TS) - 1, Math.floor(B.x1 / TS)); tx++) list.push([tx, ty]);
    // von der Bildmitte nach aussen
    list.sort((a, b) => Math.hypot((a[0] + 0.5) * TS - cx, (a[1] + 0.5) * TS - cy) - Math.hypot((b[0] + 0.5) * TS - cx, (b[1] + 0.5) * TS - cy));
    for (const [tx, ty] of list) {
      const had = tiles.get(tx, ty, false);
      const t = had ?? tiles.get(tx, ty, built < 1);
      if (!t) continue;
      if (!had) built++;
      ctx.drawImage(t, tx * TS, ty * TS, TS, TS);
    }
  }
  if (simple) ctx.drawImage(hp.terrain.contours, 0, 0);
  else {
    // Nah heran: feines Korn, Grashalme, Steinchen
    if (z > 2.5 && z <= 4.5) {
      if (!detailPat) detailPat = ctx.createPattern(grainTexture(), "repeat");
      if (detailPat) {
        detailPat.setTransform(new DOMMatrix().scale(1 / 8, 1 / 8));
        ctx.globalAlpha = Math.min(1, (z - 2.5) / 2.5);
        ctx.fillStyle = detailPat;
        ctx.fillRect(B.x0, B.y0, B.x1 - B.x0, B.y1 - B.y0);
        ctx.globalAlpha = 1;
      }
    }
    ctx.save();
    ctx.beginPath();
    ctx.rect(B.x0, B.y0, B.x1 - B.x0, B.y1 - B.y0);
    ctx.clip();
    drawYards(ctx, m, B);
    // niedergewalzte Zäune: umgefallene Latten
    if (m.flattened) {
      ctx.strokeStyle = "rgba(90,70,45,0.9)";
      ctx.lineWidth = 0.18;
      ctx.beginPath();
      for (const f of m.flattened) {
        if (!inB(f.x0, f.y0, 6)) continue;
        const len = Math.hypot(f.x1 - f.x0, f.y1 - f.y0);
        for (let d = 0; d <= len; d += 0.6) {
          const x = f.x0 + ((f.x1 - f.x0) * d) / len, y = f.y0 + ((f.y1 - f.y0) * d) / len;
          const a = f.a + (hash(Math.round(x * 10), Math.round(y * 10)) - 0.5) * 0.6;
          ctx.moveTo(x, y);
          ctx.lineTo(x + Math.cos(a) * 1.1, y + Math.sin(a) * 1.1);
        }
      }
      ctx.stroke();
    }
    drawHouseShadows(ctx, m.houses, m.trees, B, w.buildings.filter((b) => b.built > 0.15).map((b) => ({ x: b.x, y: b.y, a: b.a, w: BUILDINGS[b.kind].w, h: BUILDINGS[b.kind].h, H: b.kind === "medic" ? 2.4 : 4 })));
    ctx.restore();
  }
  // Rand der Karte
  ctx.strokeStyle = "rgba(0,0,0,0.6)";
  ctx.lineWidth = 6 * px;
  ctx.strokeRect(0, 0, m.width, m.height);

  // Front als Fläche: eigene Seite blau, Gegner rot (wie Defilade)
  // nah heran nur ein Hauch von Farbe, damit das Gelände lesbar bleibt
  ctx.globalAlpha = Math.max(0.35, Math.min(1, 1.25 - z * 0.13));
  drawFront(ctx, w, viewer, z > 5);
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
      // nah heran ein feiner Rahmen in Teamfarbe statt einer Fläche
      const Lr = (u.def.look.len ?? 4) * E_VEH, Wr = (u.def.look.wid ?? 2) * E_VEH;
      if (z < 3.5) onGroundRaw(ctx, u.x, u.y, u.heading, () => ctx.fillRect(-Lr * 0.6, -Wr * 0.65, Lr * 1.2, Wr * 1.3));
      else
        onGroundRaw(ctx, u.x, u.y, u.heading, () => {
          ctx.strokeStyle = teamColor(u.side, viewer) + "b0";
          ctx.lineWidth = 0.18;
          ctx.beginPath();
          ctx.roundRect(-Lr * 0.6, -Wr * 0.62, Lr * 1.2, Wr * 1.24, 0.8);
          ctx.stroke();
        });
    } else {
      if (z < 3.5) {
        for (const sl of u.men) {
          if (sl.state === "dead" || sl.state === "gone") continue;
          ctx.beginPath();
          ctx.ellipse(sl.x, sl.y, simple ? 3.2 : 0.9 * E_MAN, simple ? 3.2 : 0.9 * E_MAN, 0, 0, Math.PI * 2);
          ctx.fill();
        }
      } else {
        // nah heran nur ein feiner Ring in Teamfarbe unter jedem Mann
        ctx.strokeStyle = teamColor(u.side, viewer) + "b0";
        ctx.lineWidth = 0.14;
        ctx.beginPath();
        for (const sl of u.men) {
          if (sl.state === "dead" || sl.state === "gone") continue;
          ctx.moveTo(sl.x + 0.55 * E_MAN, sl.y);
          ctx.ellipse(sl.x, sl.y, 0.55 * E_MAN, 0.55 * E_MAN, 0, 0, Math.PI * 2);
        }
        ctx.stroke();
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
  // Fahrspuren: Ketten drücken zwei breite, gerippte Bahnen in den Boden, Räder schmalere
  if (w.ruts.length) {
    ctx.lineCap = "butt";
    for (const r of w.ruts) {
      if (!inB(r.x, r.y, 4)) continue;
      const age = w.time - r.t;
      const al = Math.max(0, 0.2 * (1 - age / 300));
      if (al < 0.02) continue;
      const ca = Math.cos(r.a), sa = Math.sin(r.a);
      const wd = r.w * E_VEH;
      ctx.strokeStyle = `rgba(52,42,28,${al})`;
      ctx.lineWidth = (r.track ? 0.32 : 0.2) * E_VEH;
      ctx.beginPath();
      for (const s2 of wd > 0 ? [-1, 1] : [0]) {
        const ox = -sa * wd * s2, oy = ca * wd * s2;
        ctx.moveTo(r.x + ox - ca * 1.1, r.y + oy - sa * 1.1);
        ctx.lineTo(r.x + ox + ca * 1.1, r.y + oy + sa * 1.1);
      }
      ctx.stroke();
      if (r.track && z > 4) {
        // Querrippen der Kettenglieder
        ctx.strokeStyle = `rgba(35,28,18,${al * 0.8})`;
        ctx.lineWidth = 0.05 * E_VEH;
        ctx.beginPath();
        for (const s2 of [-1, 1]) for (let k = -2; k <= 2; k++) {
          const cx = r.x - sa * wd * s2 + ca * k * 0.45, cy = r.y + ca * wd * s2 + sa * k * 0.45;
          ctx.moveTo(cx + sa * 0.16 * E_VEH, cy - ca * 0.16 * E_VEH);
          ctx.lineTo(cx - sa * 0.16 * E_VEH, cy + ca * 0.16 * E_VEH);
        }
        ctx.stroke();
      }
    }
    ctx.lineCap = "round";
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
  effects.drawGround(ctx, w);
  // Blut unter Gefallenen und Verwundeten
  if (z > 2.5) {
    for (const f of w.fx) if (f.kind === "body" && inB(f.x0, f.y0, 3)) bloodPool(ctx, f.x0, f.y0, Math.round(f.x0 * 31 + f.y0), 0.4 + (w.time - f.t0) / 30);
    for (const u of w.units) for (const sl of u.men) {
      if (sl.state !== "wounded" && sl.state !== "stable") continue;
      if (!inB(sl.x, sl.y, 3) || !hp.isShown(u)) continue;
      bloodPool(ctx, sl.x - 0.2, sl.y + 0.1, sl.id, 0.3 + (115 - sl.bleed) / 80);
    }
  }
  if (!simple) for (const f of w.fx) {
    if (f.kind !== "body" || !inB(f.x0, f.y0, 3)) continue;
    const dead = { id: Math.round(f.x0 * 17 + f.y0 * 3), state: "dead" } as Soldier;
    lyingMan(ctx, cam, PAL[f.side], dead, f.x0, f.y0, 0, f.heading ?? 0, hash(dead.id, 1) > 0.5 ? 1.1 : 0, false, 0);
  }
  ctx.setTransform(...ground);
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
    // als aufrechte Körper in der Tiefensortierung (Abschnitt 3)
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
    // Haus unter der Maus abdecken, wenn Infanterie ausgewählt ist (Vorschau zum Besetzen)
    const selInf = [...ov.selected].some((id) => { const u = w.get(id); return !!u && !u.armored && u.def.mobility === "foot" && u.def.category !== "art"; });
    hoverHouse = selInf && ov.hoverWorld ? w.houseAt(ov.hoverWorld.x, ov.hoverWorld.y) : -1;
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
      items.push({ d: depth - Math.min(h.w, h.h) * 0.3, f: () => drawIsoHouse(ctx, cam, h, occupied.has(hi) || hidesUnit || hoverHouse === hi, w.time) });
    });
    // Bäume: halbtransparent, wenn eigene Einheiten im Wald stehen
    m.trees.forEach((t) => {
      if (!inB(t.x, t.y, 10)) return;
      items.push({ d: cam.depth(t.x, t.y), f: () => drawTreeSprite(ctx, cam, t, z > 2.5 ? 0.85 : 0.95) });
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
    // Hecken, Lattenzäune, Mauern in Stücken von höchstens 4 m, damit die Tiefe stimmt
    for (const b of m.barriers) {
      const len = Math.hypot(b.x1 - b.x0, b.y1 - b.y0);
      if (!inB((b.x0 + b.x1) / 2, (b.y0 + b.y1) / 2, len / 2 + 4)) continue;
      const n = Math.max(1, Math.ceil(len / 4));
      for (let k = 0; k < n; k++) {
        const d0 = (len * k) / n, d1 = (len * (k + 1)) / n, dm = (d0 + d1) / 2;
        const x = b.x0 + ((b.x1 - b.x0) * dm) / len, y = b.y0 + ((b.y1 - b.y0) * dm) / len;
        if (!inB(x, y, 3)) continue;
        items.push({ d: cam.depth(x, y), f: () => drawBarrierPiece(ctx, cam, b, d0, d1) });
      }
    }
    // Bewuchs und Kleinkram: Garbenhocken, Büsche, Heuschober, Brunnen, Holzstösse, Wagen
    if (z > 2.6) for (const p of propsIn(m, B)) {
      if (p.kind === "stook" && z < 3.4) continue;
      if (!inB(p.x, p.y, 6)) continue;
      items.push({ d: cam.depth(p.x, p.y), f: () => drawProp(ctx, cam, p) });
    }
    // Holzbrücken: Fahrbahn mit Bohlen, Geländer, Joche im Wasser
    for (const sp of crossingSpans(m)) {
      if (sp.kind !== "bridge" || !inB((sp.x0 + sp.x1) / 2, (sp.y0 + sp.y1) / 2, 50)) continue;
      const pieces = Math.max(1, Math.round(Math.hypot(sp.x1 - sp.x0, sp.y1 - sp.y0) / 6));
      for (let k = 0; k < pieces; k++) {
        const a0 = k / pieces, a1 = (k + 1) / pieces;
        const x0 = sp.x0 + (sp.x1 - sp.x0) * a0, y0 = sp.y0 + (sp.y1 - sp.y0) * a0;
        const x1 = sp.x0 + (sp.x1 - sp.x0) * a1, y1 = sp.y0 + (sp.y1 - sp.y0) * a1;
        items.push({ d: cam.depth((x0 + x1) / 2, (y0 + y1) / 2) - 3, f: () => drawBridgePiece(ctx, cam, x0, y0, x1, y1, k === 0, k === pieces - 1) });
      }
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
        // Kette getroffen: ein Mann der Besatzung flickt kniend am Laufwerk
        if (w.time < u.immobUntil && u.def.mobility === "track") {
          const ca = Math.cos(u.heading), sa = Math.sin(u.heading);
          const sd = -sa * V.x + ca * V.y > 0 ? 1 : -1;
          const off = ((u.def.look.wid ?? 2.2) / 2 + 0.6) * E_VEH * sd;
          const mx = u.x - sa * off + ca * 1.2 * E_VEH, my = u.y + ca * off + sa * 1.2 * E_VEH;
          const pal = PAL[u.side];
          items.push({ d: cam.depth(mx, my), f: () => isoMan(ctx, cam, pal, { id: u.id * 31, x: mx, y: my, face: u.heading + Math.PI / 2 * -sd, state: "ok", moving: false, prone: false, kneel: true } as Soldier, 0, false, true, false) });
        }
        continue;
      }
      const k = u.def.look.kind;
      const pal = PAL[u.side];
      if (k === "atgun" || k === "fieldgun" || k === "howitzer") {
        items.push({ d: cam.depth(u.x, u.y), f: () => { if (!drawGunModel(ctx, cam, u, aim, firing, E_VEH, w.time)) isoGun(ctx, cam, u, aim, firing); } });
        // Zugmittel: Pferdepaare mit Vorreiter auf dem linken Pferd bzw. Zugwagen
        gunTeam(u, E_VEH, E_MAN).forEach((t, j) => {
          if (t.kind === "truck") {
            const ld = unitById(u.side === "DE" ? "de_lkw" : "pl_lkw");
            if (ld) items.push({ d: cam.depth(t.x, t.y), f: () => drawVehicle(ctx, cam, { def: ld, side: u.side, x: t.x, y: t.y, heading: t.face, moving: u.moving, odo: u.odo, pitch: u.pitch, roll: 0 }, t.face, false, false, u.id + 7, E_VEH, w.time) });
            return;
          }
          items.push({ d: cam.depth(t.x, t.y), f: () => {
            drawHorseModel(ctx, cam, t.x, t.y, t.face, HORSE[(j + u.id) % 3], j + u.id, u.moving, E_MAN);
            if (j % 2 === 0) isoMan(ctx, cam, pal, { id: u.id * 100 + j, x: t.x, y: t.y, face: t.face, state: "ok", moving: false, prone: false } as Soldier, 0, false, false, false, 0.53 * E_MAN);
          } });
        });
      }
      if (k === "mortar") items.push({ d: cam.depth(u.x, u.y), f: () => { if (!drawMortarModel(ctx, cam, { ...u, aimEl: u.aimEl }, aim, w.time - u.lastFired < 0.12, E_MAN)) isoMortar(ctx, cam, u, aim); } });
      if (k === "horse" && !u.moving) {
        const ca = Math.cos(aim), sa = Math.sin(aim);
        for (let i = 0; i < 3; i++) {
          const hx = u.x - ca * 24 - sa * (i - 1) * 5, hy = u.y - sa * 24 + ca * (i - 1) * 5;
          items.push({ d: cam.depth(hx, hy), f: () => drawHorseModel(ctx, cam, hx, hy, aim + 0.3, HORSE[i % 3], i, false, E_MAN) });
        }
      }
      u.men.forEach((s, i) => {
        if (s.state === "dead" || s.state === "gone") return;
        const wn = u.def.weapons[s.weapon]?.name;
        const wl = weaponLen(wn);
        const fire = w.time - s.lastFired < 0.12;
        if (k === "horse" && u.moving && s.state === "ok" && !s.rescue) {
          items.push({ d: cam.depth(s.x, s.y), f: () => { drawHorseModel(ctx, cam, s.x, s.y, s.face, HORSE[i % 3], i, true, E_MAN); isoMan(ctx, cam, pal, { ...s, moving: false } as Soldier, wl, false, false, false, 0.53 * E_MAN, wn); } });
          return;
        }
        if (k === "moto" && u.moving && s.state === "ok" && !s.rescue) {
          if (i % 3) return;
          // Gespann: Fahrer, Beifahrer auf dem Soziussitz, Schütze im Seitenwagen
          const crew = [0, 1, 2].map((j) => u.men[i + j]).filter((m) => m && m.state === "ok");
          const ca = Math.cos(s.face), sa = Math.sin(s.face);
          const at = (lx: number, ly: number) => ({ x: s.x + (ca * lx - sa * ly) * E_MAN, y: s.y + (sa * lx + ca * ly) * E_MAN });
          const seats = [{ lx: -0.22, ly: -0.3, lift: -0.08 }, { lx: -0.55, ly: -0.3, lift: -0.13 }, { lx: -0.25, ly: 0.8, lift: -0.4 }];
          items.push({ d: cam.depth(s.x, s.y), f: () => {
            const far = (j: number) => { if (j === 2) return false; const q = at(seats[j].lx, seats[j].ly); return cam.depth(q.x, q.y) < cam.depth(s.x, s.y); };
            const man = (j: number) => {
              const m = crew[j];
              if (!m) return;
              const q = at(seats[j].lx, seats[j].ly);
              const mw = u.def.weapons[m.weapon]?.name;
              isoMan(ctx, cam, pal, { ...m, x: q.x, y: q.y, face: s.face, moving: false } as Soldier, weaponLen(mw), false, false, false, seats[j].lift * E_MAN, mw);
            };
            for (let j = 0; j < 3; j++) if (far(j)) man(j);
            drawBikeModel(ctx, cam, { def: u.def, side: u.side, x: s.x, y: s.y, heading: s.face, moving: true }, E_MAN, w.time);
            for (let j = 0; j < 3; j++) if (!far(j)) man(j);
          } });
          return;
        }
        const kneel = s.dig >= 0 || !!s.rescue || !!s.kneel || (s.cover >= 0 && ["wall", "corner"].includes(w.cover.points[s.cover].kind));
        const ready = u.alert || fire || isCrewUnit(u);
        items.push({ d: cam.depth(s.x, s.y), f: () => isoMan(ctx, cam, pal, s, wl, fire, kneel, ready, 0, wn) });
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
    } else if (f.kind === "muzzle" && !detail) {
      const c = cam.toScreen(f.x0, f.y0);
      ctx.fillStyle = `rgba(255,230,150,${a})`;
      ctx.beginPath();
      ctx.arc(c.x, c.y, 5, 0, Math.PI * 2);
      ctx.fill();
    }
  }

  // Handgranaten im Flug: Stielhandgranate dreht sich im Bogen
  for (const g of w.grenades) {
    const k = (w.time - g.t0) / g.dur;
    if (k < 0 || k > 1) continue;
    const d = Math.hypot(g.x1 - g.x0, g.y1 - g.y0);
    const hgt = 1.6 * (1 - k) + 4 * k * (1 - k) * (1.5 + d * 0.18);
    const c = cam.toScreen(g.x0 + (g.x1 - g.x0) * k, g.y0 + (g.y1 - g.y0) * k, hgt);
    const sh = cam.toScreen(g.x0 + (g.x1 - g.x0) * k, g.y0 + (g.y1 - g.y0) * k, 0);
    ctx.fillStyle = "rgba(0,0,0,0.3)";
    ctx.beginPath();
    ctx.ellipse(sh.x, sh.y, 0.15 * z, 0.07 * z, 0, 0, Math.PI * 2);
    ctx.fill();
    const a = w.time * 14;
    const L = Math.max(3, 0.38 * z);
    ctx.strokeStyle = "#4a3e2c";
    ctx.lineWidth = Math.max(1.2, 0.07 * z);
    ctx.beginPath();
    ctx.moveTo(c.x - Math.cos(a) * L * 0.5, c.y - Math.sin(a) * L * 0.5);
    ctx.lineTo(c.x + Math.cos(a) * L * 0.5, c.y + Math.sin(a) * L * 0.5);
    ctx.stroke();
    if (g.stick) {
      ctx.fillStyle = "#3e4438";
      ctx.beginPath();
      ctx.arc(c.x + Math.cos(a) * L * 0.5, c.y + Math.sin(a) * L * 0.5, Math.max(1.5, 0.09 * z), 0, Math.PI * 2);
      ctx.fill();
    }
  }
  effects.draw(ctx, cam, w);
  effects.drawSmokes(ctx, cam, w);
  // Farbgebung wie ein Spätsommernachmittag: leicht warm, Ränder etwas dunkler, ferne Dinge im Dunst
  ctx.setTransform(1, 0, 0, 1, 0, 0);
  ctx.globalCompositeOperation = "multiply";
  ctx.fillStyle = "rgb(255,247,234)";
  ctx.fillRect(0, 0, cam.W, cam.H);
  ctx.globalCompositeOperation = "source-over";
  if (!vignette || vignette.width !== cam.W || vignette.height !== cam.H) {
    vignette = document.createElement("canvas");
    vignette.width = cam.W;
    vignette.height = cam.H;
    const vg = vignette.getContext("2d")!;
    const gr = vg.createRadialGradient(cam.W / 2, cam.H / 2, Math.min(cam.W, cam.H) * 0.35, cam.W / 2, cam.H / 2, Math.hypot(cam.W, cam.H) * 0.6);
    gr.addColorStop(0, "rgba(0,0,0,0)");
    gr.addColorStop(1, "rgba(10,12,8,0.32)");
    vg.fillStyle = gr;
    vg.fillRect(0, 0, cam.W, cam.H);
    // oben ein Hauch Dunst (weiter weg)
    const hz = vg.createLinearGradient(0, 0, 0, cam.H * 0.35);
    hz.addColorStop(0, "rgba(210,215,215,0.12)");
    hz.addColorStop(1, "rgba(210,215,215,0)");
    vg.fillStyle = hz;
    vg.fillRect(0, 0, cam.W, cam.H * 0.35);
  }
  ctx.drawImage(vignette, 0, 0);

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
  // Besatzung der Häuser und Brände
  if (z >= 2.2) {
    const crew = new Map<number, { n: number; side: Nation }>();
    for (const u of w.units) {
      if (viewer && u.side !== viewer && !u.visible[viewer]) continue;
      for (const s of u.men) {
        if (s.state === "dead" || s.state === "gone" || s.cover < 0) continue;
        const hi = w.cover.points[s.cover].house;
        if (hi < 0) continue;
        const e = crew.get(hi);
        if (e) e.n++;
        else crew.set(hi, { n: 1, side: u.side });
      }
    }
    m.houses.forEach((h, hi) => {
      if (!inB(h.x, h.y, 10)) return;
      const e = crew.get(hi);
      if (!e && hi !== hoverHouse && !(h.fire && !h.ruin)) return;
      houseOverlay(ctx, cam, h, e?.n ?? 0, w.houseSlots(hi), e ? teamColor(e.side, viewer) : null, hi === hoverHouse);
    });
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
      ctx.fillStyle = sh.kind === "medic" || sh.kind === "tank" || sh.kind === "grenade" ? "#a8201a" : "#222";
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
  const order = (-sa * V.x + ca * V.y) > 0 ? [-1, 1] : [1, -1];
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
