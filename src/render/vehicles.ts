// Fahrzeuge in der Nahansicht: Laufwerk mit Lauf-, Treib- und Leitrad, Kettenglieder (laufen beim
// Fahren mit), Kotflügel mit Werkzeug, abgeschrägte Bugplatte, Motordeck mit Lüftungsgittern,
// Turm mit Rohrblende, Kommandantenkuppel und Luken, Nationalitätszeichen, Turmnummer, Staub.
// Lastwagen mit Haube, Führerhaus, Frontscheibe, Plane über Spriegeln; Panzerspähwagen mit Reifen.
//
// Alle Masse in Metern relativ zur Fahrzeugmitte (lx nach vorn, ly nach rechts), E ist die
// Vergrösserung aus der Kamera.

import type { Nation, UnitDef } from "../data/types";
import type { Camera } from "./camera";
import { V, flash, hash, line3, onGround, prism, rect, shade, type P3 } from "./prim";
import { PAL } from "./sprites";

export interface VehState {
  def: UnitDef;
  side: Nation;
  x: number;
  y: number;
  heading: number;
  moving?: boolean;
}

/** Hilfsfunktionen für ein Fahrzeug: lokale Koordinaten -> Welt / Bildschirm */
function frame(u: VehState, E: number) {
  const ca = Math.cos(u.heading), sa = Math.sin(u.heading);
  const W = (lx: number, ly: number): P3 => ({ x: u.x + (lx * ca - ly * sa) * E, y: u.y + (lx * sa + ly * ca) * E });
  const box = (lx0: number, lx1: number, ly0: number, ly1: number): P3[] => [W(lx0, ly0), W(lx1, ly0), W(lx1, ly1), W(lx0, ly1)];
  /** sichtbare Längsseite: +1 rechts, -1 links */
  const side = -sa * V.x + ca * V.y > 0 ? 1 : -1;
  /** zeigt das Heck zum Betrachter? */
  const rearVisible = -(ca * V.x + sa * V.y) > 0;
  return { ca, sa, W, box, side, rearVisible, E };
}

function wheel(ctx: CanvasRenderingContext2D, cam: Camera, p: P3, h: number, r: number, tire: string, hub: string, spokes: boolean) {
  const c = cam.toScreen(p.x, p.y, h);
  const R = r * cam.zoom;
  ctx.fillStyle = tire;
  ctx.beginPath();
  ctx.ellipse(c.x, c.y, R * 0.92, R, 0, 0, Math.PI * 2);
  ctx.fill();
  ctx.fillStyle = hub;
  ctx.beginPath();
  ctx.ellipse(c.x, c.y, R * 0.55, R * 0.6, 0, 0, Math.PI * 2);
  ctx.fill();
  if (spokes && R > 4) {
    ctx.fillStyle = "rgba(0,0,0,0.5)";
    ctx.beginPath();
    ctx.arc(c.x, c.y, R * 0.16, 0, Math.PI * 2);
    ctx.fill();
  }
}

/** Kette als Band entlang der Seite: oben, vorn und hinten gerundet, mit Gliedern */
function track(ctx: CanvasRenderingContext2D, cam: Camera, F: ReturnType<typeof frame>, len: number, ly: number, h: number, E: number, t: number, moving: boolean, dark: string) {
  const z = cam.zoom;
  const n = 18;
  const top: { x: number; y: number }[] = [], bot: { x: number; y: number }[] = [];
  for (let i = 0; i <= n; i++) {
    const lx = -len / 2 + (len * i) / n;
    const p = F.W(lx, ly);
    top.push(cam.toScreen(p.x, p.y, h * E));
    bot.push(cam.toScreen(p.x, p.y, 0.05 * E));
  }
  ctx.fillStyle = dark;
  ctx.beginPath();
  top.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
  for (let i = n; i >= 0; i--) ctx.lineTo(bot[i].x, bot[i].y);
  ctx.closePath();
  ctx.fill();
  if (z * E < 6) return;
  // Glieder, laufen beim Fahren mit
  const off = moving ? (t * 3) % 0.3 : 0;
  ctx.strokeStyle = "rgba(0,0,0,0.45)";
  ctx.lineWidth = Math.max(0.5, 0.03 * z * E);
  ctx.beginPath();
  for (let lx = -len / 2 + off; lx < len / 2; lx += 0.3) {
    const p = F.W(lx, ly);
    const a = cam.toScreen(p.x, p.y, h * E), b = cam.toScreen(p.x, p.y, h * E - 0.12 * E);
    ctx.moveTo(a.x, a.y);
    ctx.lineTo(b.x, b.y);
    const c = cam.toScreen(p.x, p.y, 0.05 * E), d = cam.toScreen(p.x, p.y, 0.18 * E);
    ctx.moveTo(c.x, c.y);
    ctx.lineTo(d.x, d.y);
  }
  ctx.stroke();
}

function circle(cx: number, cy: number, r: number, n = 10): P3[] {
  return Array.from({ length: n }, (_, i) => ({ x: cx + Math.cos((i / n) * Math.PI * 2) * r, y: cy + Math.sin((i / n) * Math.PI * 2) * r }));
}

function cross(ctx: CanvasRenderingContext2D, c: { x: number; y: number }, s: number) {
  // Balkenkreuz 1939: weisses Kreuz (oft nur weisse Balken)
  ctx.strokeStyle = "#f2f2ee";
  ctx.lineWidth = Math.max(1.2, s * 0.32);
  ctx.beginPath();
  ctx.moveTo(c.x - s, c.y);
  ctx.lineTo(c.x + s, c.y);
  ctx.moveTo(c.x, c.y - s);
  ctx.lineTo(c.x, c.y + s);
  ctx.stroke();
}

export function drawVehicle(ctx: CanvasRenderingContext2D, cam: Camera, u: VehState, aim: number, firing: boolean, burnt: boolean, id: number, E: number, t: number) {
  const p = PAL[u.side];
  const lk = u.def.look;
  const L = lk.len ?? 4.5, Wd = lk.wid ?? 2.2;
  const hull = burnt ? "#2b2622" : p.hull, dark = burnt ? "#1a1714" : p.dark;
  const z = cam.zoom * E;
  const near = z > 7;
  const F = frame(u, E);
  // Schatten (Sonne im Nordwesten wie bei den Häusern)
  onGround(ctx, cam, u.x + 0.9 * E, u.y + 0.7 * E, u.heading, 0, () => {
    ctx.fillStyle = "rgba(15,20,12,0.32)";
    ctx.beginPath();
    ctx.roundRect((-L / 2) * E, (-Wd / 2) * E, L * E, Wd * E, 0.4 * E);
    ctx.fill();
  });
  // Staub beim Fahren
  if (u.moving && !burnt) {
    for (let k = 0; k < 5; k++) {
      const life = (t * 1.6 + hash(id, k)) % 1;
      const q = F.W(-L / 2 - life * 3, (hash(k, id) - 0.5) * Wd);
      const c = cam.toScreen(q.x, q.y, 0.3 * E + life * 1.2 * E);
      ctx.fillStyle = `rgba(170,150,115,${(1 - life) * 0.3})`;
      ctx.beginPath();
      ctx.arc(c.x, c.y, (0.5 + life * 1.4) * z, 0, Math.PI * 2);
      ctx.fill();
    }
  }
  const camo = (deckH: number) => {
    if (burnt) return;
    onGround(ctx, cam, u.x, u.y, u.heading, deckH, () => {
      for (let i = 0; i < (u.side === "PL" ? 5 : 3); i++) {
        ctx.fillStyle = p.camo[i % p.camo.length];
        ctx.beginPath();
        ctx.ellipse((hash(id, i) - 0.5) * L * 0.7 * E, (hash(id + 1, i) - 0.5) * Wd * 0.5 * E, L * 0.13 * E, Wd * 0.13 * E, hash(id, i + 9) * 3, 0, Math.PI * 2);
        ctx.fill();
      }
    });
  };

  if (lk.kind === "truck") return truck(ctx, cam, u, F, L, Wd, E, hull, burnt, t);
  if (lk.kind === "car") return armouredCar(ctx, cam, u, F, L, Wd, E, aim, firing, burnt, id, hull, dark, camo);

  // ------------------------------------------------ Kettenfahrzeuge nach Vorbild
  const spec = SPECS[u.def.id] ?? SPECS.generic;
  drawTracked(ctx, cam, u, F, spec, L, Wd, E, aim, firing, burnt, id, t, near, z);
}

/** Bauvorgabe eines Kettenfahrzeugs (Masse in m, wie das Original) */
interface TankSpec {
  /** Laufrollen je Seite, Radius, paarweise (Drehgestelle) */
  wheels: number;
  wheelR: number;
  bogie?: boolean;
  /** Stützrollen oben */
  rollers: number;
  /** aussenliegender Längsträger über den Laufrollen (Pz I, TKS) */
  girder?: boolean;
  trackW: number;
  trackH: number;
  /** Oberkante der Wanne */
  deck: number;
  /** Aufbau: vorn bis hinten (lx), halbe Breite, Höhe über dem Deck, abgeschrägte Front */
  sup: { x0: number; x1: number; hw: number; h: number; slope: number };
  /** Bugform */
  nose: "rounded" | "stepped" | "flat" | "wedge";
  turret?: {
    x: number;
    y: number;
    R: number;
    h: number;
    shape: "hex" | "box" | "round" | "bustle";
    cupola?: boolean;
    /** Zwillings-MG (Pz I) */
    twinMG?: boolean;
    /** Rohrvorholer unter dem Rohr (38(t)) */
    recoil?: boolean;
    mantlet: "box" | "round" | "slit" | "plate";
    /** Lage der Kuppel bzw. Luke im Turm, Anteile von R (x vorn+, y rechts+) */
    hatch?: [number, number];
  };
  /** Fahrerplatz: -1 links (Pz I, II, IV), 1 rechts (38(t), 7TP) */
  driver?: number;
  /** zweite Sehklappe des Funkers (Pz IV B: Sehklappe und MP-Stutzen statt Bug-MG) */
  radioVisor?: boolean;
  /** Antennenfuss: Lage längs (Anteil von L) und Seite (-1 links, 1 rechts) */
  antennaAt?: [number, number];
  /** Kampfraum der Tankette: zwei kleine Kuppeln */
  hoods?: boolean;
  hullMG?: number;
  rivets?: boolean;
  /** grosser Schalldämpfer am Heck (Pz IV, 7TP) */
  muffler?: boolean;
  /** Motordeck erhöht mit Lüftern (7TP, Diesel) */
  engineBox?: boolean;
  antenna?: boolean;
}
const CUPOLA_H = 0.22;

const SPECS: Record<string, TankSpec> = {
  // Höhen nach den Tabellenwerten (Wanne + Aufbau + Turm + Kuppel): Pz I B 1,72 m, Pz II C 1,99 m,
  // 38(t) A 2,25–2,31 m, Pz IV B 2,68 m, 7TP 2,27 m, TKS 1,32 m.
  // Panzer I Ausf. B: 4,42 × 2,06 m, 5 Laufrollen, Längsträger, Turm rechts versetzt, zwei MG 13, Fahrer links
  de_pz1: { wheels: 5, wheelR: 0.27, rollers: 4, girder: true, trackW: 0.28, trackH: 0.56, deck: 0.9, sup: { x0: -0.55, x1: 1.75, hw: 0.78, h: 0.38, slope: 0.35 }, nose: "stepped",
    turret: { x: 0.5, y: 0.28, R: 0.6, h: 0.44, shape: "hex", twinMG: true, mantlet: "slit" }, driver: -1, antenna: true, antennaAt: [-0.2, -1] },
  // Panzer II Ausf. C: 4,81 × 2,22 m, 5 grosse Laufrollen an Blattfedern, runder Bug, Turm leicht links, 2 cm KwK 30 + MG 34
  de_pz2: { wheels: 5, wheelR: 0.34, rollers: 4, trackW: 0.3, trackH: 0.68, deck: 1.0, sup: { x0: -0.7, x1: 1.6, hw: 0.86, h: 0.45, slope: 0.25 }, nose: "rounded",
    turret: { x: 0.35, y: -0.18, R: 0.72, h: 0.54, shape: "box", mantlet: "box" }, driver: -1, antenna: true, antennaAt: [0.05, -1] },
  // Panzer 38(t) Ausf. A: 4,61 × 2,14 m, 4 grosse Laufrollen, 2 Stützrollen vorn, genietet, gewölbte Bugplatte (nur Ausf. A),
  // Fahrer rechts, Bug-MG beim Funker links, Turm mittig mit Blendplatte über die ganze Front, Turm-MG rechts der Kanone,
  // Kuppel links, Antennentopf vorn links über der Kette
  de_pz38t: { wheels: 4, wheelR: 0.39, bogie: true, rollers: 2, trackW: 0.29, trackH: 0.78, deck: 1.1, sup: { x0: -0.7, x1: 1.55, hw: 1.0, h: 0.45, slope: 0.15 }, nose: "rounded",
    turret: { x: 0.3, y: 0, R: 0.8, h: 0.5, shape: "box", cupola: true, hatch: [-0.15, -0.45], recoil: true, mantlet: "plate" }, driver: 1, hullMG: -0.4, rivets: true, antenna: true, antennaAt: [0.32, -1] },
  // Panzer IV Ausf. B: 5,92 × 2,83 m, 8 kleine Laufrollen paarweise, gerade Aufbaufront ohne Bug-MG (Sehklappe und
  // MP-Stutzen), Innenblende mit aufgeschraubter Aussenplatte, kurze 7,5 cm KwK 37, Kuppel hinten mittig
  de_pz4: { wheels: 8, wheelR: 0.25, bogie: true, rollers: 4, trackW: 0.38, trackH: 0.8, deck: 1.25, sup: { x0: -1.2, x1: 2.0, hw: 1.12, h: 0.55, slope: 0.05 }, nose: "flat",
    turret: { x: 0.15, y: -0.07, R: 1.05, h: 0.66, shape: "box", cupola: true, hatch: [-0.6, 0], mantlet: "plate" }, driver: -1, radioVisor: true, muffler: true, antenna: true, antennaAt: [0.0, 1] },
  // 7TP: 4,56 × 2,43 m, Vickers-Laufwerk (je Seite zwei Drehgestelle mit 2 × 2 kleinen Rollen, 4 Stützrollen),
  // Fahrer vorn rechts, Bofors-Turm etwas nach links versetzt mit Hecknische (Funkgerät), 37 mm Bofors + ckm wz. 30
  pl_7tp: { wheels: 8, wheelR: 0.2, bogie: true, rollers: 4, trackW: 0.27, trackH: 0.64, deck: 1.1, sup: { x0: -0.3, x1: 1.55, hw: 0.82, h: 0.5, slope: 0.3 }, nose: "wedge",
    turret: { x: 0.5, y: -0.2, R: 0.78, h: 0.67, shape: "bustle", hatch: [-0.3, 0], mantlet: "round" }, driver: 1, rivets: true, muffler: true, engineBox: true },
  // TKS: 2,58 × 1,78 × 1,32 m, sehr niedrig, zwei Kuppeln für Fahrer und Schützen, Waffe rechts vorn
  pl_tks: { wheels: 4, wheelR: 0.19, bogie: true, rollers: 2, girder: true, trackW: 0.27, trackH: 0.48, deck: 0.82, sup: { x0: 0.05, x1: 1.05, hw: 0.72, h: 0.38, slope: 0.4 }, nose: "wedge", hoods: true, rivets: true },
  pl_tks20: { wheels: 4, wheelR: 0.19, bogie: true, rollers: 2, girder: true, trackW: 0.27, trackH: 0.48, deck: 0.82, sup: { x0: 0.05, x1: 1.05, hw: 0.72, h: 0.38, slope: 0.4 }, nose: "wedge", hoods: true, rivets: true },
  generic: { wheels: 5, wheelR: 0.3, rollers: 3, trackW: 0.32, trackH: 0.75, deck: 1.15, sup: { x0: -0.6, x1: 1.5, hw: 0.85, h: 0.5, slope: 0.2 }, nose: "flat",
    turret: { x: 0.3, y: 0, R: 0.8, h: 0.65, shape: "box", mantlet: "box" } },
};

/**
 * Tarnanstrich 1939, an der Wanne festgemacht (Flecken drehen sich mit dem Fahrzeug):
 * deutsch Dunkelgrau RAL 7021 mit Dunkelbraun RAL 7017; polnisch das Muster von 1936 aus
 * Sandgelb, Grün und Braun mit schwarzen Trennlinien.
 */
function camoPainter(ctx: CanvasRenderingContext2D, cam: Camera, u: VehState, F: ReturnType<typeof frame>, L: number, Wd: number, top: number, id: number, burnt: boolean) {
  if (burnt) return undefined;
  const pl = u.side === "PL";
  const n = pl ? 14 : 6;
  const cols = pl ? ["#b09c66", "#6e5538", "#b09c66", "#4f5a34"] : ["#5a4b3b"];
  const patches = Array.from({ length: n }, (_, k) => ({
    lx: (hash(id, k) - 0.5) * L * 1.05,
    ly: (hash(k, id + 3) - 0.5) * Wd * 1.1,
    h: hash(id + 7, k) * top,
    r: (pl ? 0.45 : 0.4) + hash(k, id + 11) * (pl ? 0.45 : 0.4),
    a: hash(id + 13, k) * 3,
    c: cols[k % cols.length],
  }));
  return (pts: { x: number; y: number }[]) => {
    ctx.save();
    ctx.beginPath();
    pts.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
    ctx.closePath();
    ctx.clip();
    for (const q of patches) {
      const w = F.W(q.lx, q.ly);
      const c = cam.toScreen(w.x, w.y, q.h);
      ctx.fillStyle = q.c;
      ctx.beginPath();
      // unregelmässiger Fleck
      for (let i = 0; i < 7; i++) {
        const a = (i / 7) * Math.PI * 2 + q.a, rr = q.r * (0.7 + 0.5 * hash(i, Math.round(q.lx * 10))) * cam.zoom * (F.E);
        const px = c.x + Math.cos(a) * rr, py = c.y + Math.sin(a) * rr * 0.75;
        if (i) ctx.lineTo(px, py);
        else ctx.moveTo(px, py);
      }
      ctx.closePath();
      ctx.fill();
      if (pl) {
        ctx.strokeStyle = "rgba(15,15,12,0.7)";
        ctx.lineWidth = Math.max(0.5, 0.03 * cam.zoom * F.E);
        ctx.stroke();
      }
    }
    ctx.restore();
  };
}

function drawTracked(ctx: CanvasRenderingContext2D, cam: Camera, u: VehState, F: ReturnType<typeof frame>, S: TankSpec, L: number, Wd: number, E: number, aim: number, firing: boolean, burnt: boolean, id: number, t: number, near: boolean, z: number) {
  const p = PAL[u.side];
  const base = burnt ? "#2b2622" : u.side === "DE" ? "#4c5156" : "#6b7046";
  const dark = burnt ? "#1a1714" : "#26282a";
  const steel = "#2d2a26";
  const deck = S.deck;
  const tw = S.trackW;
  const deco = camoPainter(ctx, cam, u, F, L, Wd, (deck + 1) * E, id, burnt);
  const sd = F.side;
  // ---- hintere Kette (verdeckt bis auf die Oberkante)
  track(ctx, cam, F, L, -sd * (Wd / 2 - tw / 2), S.trackH, E, t, !!u.moving, "#24211d");
  // ---- Wanne zwischen den Ketten
  prism(ctx, cam, F.box(-L / 2 + 0.2, L / 2 - 0.3, -Wd / 2 + tw, Wd / 2 - tw), 0.32 * E, deck * 0.9 * E, base, base, 1, deco);
  // ---- vordere Kette mit Laufwerk
  const tly = sd * (Wd / 2 - 0.02);
  track(ctx, cam, F, L, tly, S.trackH, E, t, !!u.moving, steel);
  const rubber = "#1b1916", hub = burnt ? "#2b2622" : shade(base, 0.85);
  if (z > 3) {
    const span = L - 1.1;
    for (let i = 0; i < S.wheels; i++) {
      let lx: number;
      if (S.bogie) {
        // paarweise: Paare gleichmässig verteilt, innerhalb eng
        const pairs = S.wheels / 2, k = Math.floor(i / 2), pos = -L / 2 + 0.7 + (span * (k + 0.5)) / pairs;
        lx = pos + (i % 2 ? 1 : -1) * S.wheelR * 1.08;
      } else lx = -L / 2 + 0.6 + (span * i) / (S.wheels - 1);
      wheel(ctx, cam, F.W(lx, sd * (Wd / 2 + 0.01)), S.wheelR * E + 0.03 * E, S.wheelR * E, rubber, hub, true);
    }
    // Drehgestelle mit Blattfedern
    if (S.bogie && near) {
      const pairs = S.wheels / 2;
      for (let k = 0; k < pairs; k++) {
        const pos = -L / 2 + 0.7 + (span * (k + 0.5)) / pairs;
        const a = F.W(pos - S.wheelR * 1.4, sd * (Wd / 2 + 0.03)), b = F.W(pos + S.wheelR * 1.4, sd * (Wd / 2 + 0.03));
        line3(ctx, cam, a.x, a.y, S.wheelR * 1.9 * E, b.x, b.y, S.wheelR * 1.9 * E, "#1f1d1a", Math.max(1, 0.07 * z));
      }
    }
    // Längsträger
    if (S.girder) {
      const a = F.W(-L / 2 + 0.45, sd * (Wd / 2 + 0.04)), b = F.W(L / 2 - 0.55, sd * (Wd / 2 + 0.04));
      line3(ctx, cam, a.x, a.y, S.wheelR * 2.2 * E, b.x, b.y, S.wheelR * 2.2 * E, shade(base, 0.7), Math.max(1.5, 0.12 * z));
    }
    // Stützrollen oben
    for (let i = 0; i < S.rollers; i++) {
      const lx = -L / 2 + 0.9 + ((L - 1.8) * (i + 0.5)) / S.rollers;
      wheel(ctx, cam, F.W(lx, sd * (Wd / 2)), S.trackH * 0.86 * E, 0.09 * E, rubber, "#3a3631", false);
    }
    // Treibrad vorn (gezahnt), Leitrad hinten
    const fr = F.W(L / 2 - 0.25, sd * (Wd / 2 + 0.01)), rr = F.W(-L / 2 + 0.25, sd * (Wd / 2 + 0.01));
    wheel(ctx, cam, fr, S.trackH * 0.6 * E, 0.3 * E, "#1c1a17", "#3a3631", true);
    if (near) {
      const c = cam.toScreen(fr.x, fr.y, S.trackH * 0.6 * E);
      ctx.strokeStyle = "#141210";
      ctx.lineWidth = Math.max(0.5, 0.04 * z);
      ctx.beginPath();
      for (let k = 0; k < 10; k++) {
        const a = (k / 10) * Math.PI * 2 + (u.moving ? t * 4 : 0);
        ctx.moveTo(c.x + Math.cos(a) * 0.25 * z * 0.92, c.y + Math.sin(a) * 0.25 * z);
        ctx.lineTo(c.x + Math.cos(a) * 0.33 * z * 0.92, c.y + Math.sin(a) * 0.33 * z);
      }
      ctx.stroke();
    }
    wheel(ctx, cam, rr, S.trackH * (S.girder ? 0.7 : 0.58) * E, 0.26 * E, "#1c1a17", "#3a3631", true);
  }
  // ---- Kotflügel über den Ketten
  const fender = F.box(-L / 2 + 0.15, L / 2 - 0.35, -Wd / 2, Wd / 2);
  prism(ctx, cam, fender, deck * 0.9 * E, deck * 0.93 * E, shade(base, 0.92), base, 1, deco);
  // ---- Oberwanne
  const hw = Wd / 2 - tw * 0.6;
  const nose = S.nose === "wedge" ? 0.75 : S.nose === "rounded" ? 0.55 : S.nose === "stepped" ? 0.45 : 0.3;
  prism(ctx, cam, F.box(-L / 2 + 0.2, L / 2 - nose, -hw, hw), deck * 0.93 * E, deck * E, base, base, 1, deco);
  // Bug: schräge Platte bzw. runder Bug
  {
    const x0 = L / 2 - nose, x1 = L / 2 - 0.12;
    const g = [F.W(x0, -hw), F.W(x0, hw), F.W(x1, hw), F.W(x1, -hw)];
    const lowH = S.nose === "rounded" ? deck * 0.62 : S.nose === "wedge" ? deck * 0.45 : deck * 0.7;
    const sc = [cam.toScreen(g[0].x, g[0].y, deck * E), cam.toScreen(g[1].x, g[1].y, deck * E), cam.toScreen(g[2].x, g[2].y, lowH * E), cam.toScreen(g[3].x, g[3].y, lowH * E)];
    ctx.fillStyle = shade(base, 0.95);
    ctx.beginPath();
    sc.forEach((q, i) => (i ? ctx.lineTo(q.x, q.y) : ctx.moveTo(q.x, q.y)));
    ctx.closePath();
    ctx.fill();
    if (deco) deco(sc);
    ctx.strokeStyle = "rgba(0,0,0,0.35)";
    ctx.lineWidth = Math.max(0.5, 0.04 * z);
    ctx.stroke();
    if (S.nose === "rounded" && near) {
      const a = F.W(x1, -hw), b = F.W(x1, hw);
      line3(ctx, cam, a.x, a.y, lowH * E * 1.05, b.x, b.y, lowH * E * 1.05, "rgba(255,255,240,0.15)", Math.max(1, 0.1 * z));
    }
  }
  // ---- Aufbau (Fahrer- und Kampfraum)
  const su = S.sup;
  const supTop = deck + su.h;
  const supPoly = [F.W(su.x0, -su.hw), F.W(su.x1 - su.slope, -su.hw), F.W(su.x1 - su.slope, su.hw), F.W(su.x0, su.hw)];
  prism(ctx, cam, supPoly, deck * E, supTop * E, shade(base, 1.03), base, 1, deco);
  // schräge Frontplatte des Aufbaus
  if (su.slope > 0.05) {
    const g = [F.W(su.x1 - su.slope, -su.hw), F.W(su.x1 - su.slope, su.hw), F.W(su.x1, su.hw), F.W(su.x1, -su.hw)];
    const sc = [cam.toScreen(g[0].x, g[0].y, supTop * E), cam.toScreen(g[1].x, g[1].y, supTop * E), cam.toScreen(g[2].x, g[2].y, deck * E), cam.toScreen(g[3].x, g[3].y, deck * E)];
    ctx.fillStyle = shade(base, 0.97);
    ctx.beginPath();
    sc.forEach((q, i) => (i ? ctx.lineTo(q.x, q.y) : ctx.moveTo(q.x, q.y)));
    ctx.closePath();
    ctx.fill();
    if (deco) deco(sc);
  }
  if (near) {
    // Fahrersehklappe und Sehschlitze
    const dv = S.driver ?? -1;
    for (const side of S.radioVisor ? [dv, -dv] : [dv]) {
      const vp = F.W(su.x1 - su.slope * 0.5 + 0.01, side * su.hw * 0.55), v1 = F.W(su.x1 - su.slope * 0.5 + 0.01, side * su.hw * 0.12);
      const vh = (deck + su.h * (side === dv ? 0.58 : 0.5)) * E;
      line3(ctx, cam, vp.x, vp.y, vh, v1.x, v1.y, vh, "#121110", Math.max(1, (side === dv ? 0.07 : 0.05) * z));
      if (side !== dv) {
        // MP-Stutzen unter der Funkersehklappe
        const pp = F.W(su.x1 - su.slope * 0.5 + 0.01, side * su.hw * 0.33);
        prism(ctx, cam, circle(pp.x, pp.y, 0.06 * E, 6), (deck + su.h * 0.22) * E, (deck + su.h * 0.32) * E, shade(base, 0.8), base);
      }
    }
    // Bug-MG
    if (S.hullMG !== undefined) {
      const m0 = F.W(su.x1 - su.slope * 0.5, S.hullMG * su.hw), m1 = F.W(su.x1 + 0.45, S.hullMG * su.hw);
      prism(ctx, cam, circle(m0.x, m0.y, 0.12 * E, 8), (deck + su.h * 0.35) * E, (deck + su.h * 0.65) * E, shade(base, 0.85), base);
      line3(ctx, cam, m0.x, m0.y, (deck + su.h * 0.5) * E, m1.x, m1.y, (deck + su.h * 0.5) * E, "#141312", Math.max(1, 0.05 * z));
    }
    // Nieten an den Kanten
    if (S.rivets) {
      ctx.fillStyle = "rgba(20,20,18,0.55)";
      for (const ly of [-su.hw, su.hw]) {
        if (Math.sign(ly) !== sd) continue;
        for (let lx = su.x0 + 0.15; lx < su.x1 - su.slope; lx += 0.22) {
          for (const hh of [deck + 0.06, supTop - 0.06]) {
            const w = F.W(lx, ly * 1.01);
            const c = cam.toScreen(w.x, w.y, hh * E);
            ctx.fillRect(c.x - 0.6, c.y - 0.6, Math.max(1, 0.035 * z), Math.max(1, 0.035 * z));
          }
        }
      }
    }
    // Motordeck: Lüftungsgitter, beim 7TP erhöhter Kasten
    if (S.engineBox) {
      prism(ctx, cam, F.box(-L / 2 + 0.35, su.x0 - 0.1, -hw * 0.8, hw * 0.8), deck * E, (deck + 0.22) * E, shade(base, 1.02), base, 1, deco);
    }
    onGround(ctx, cam, u.x, u.y, u.heading, (deck + (S.engineBox ? 0.22 : 0)) * E + 0.01, () => {
      ctx.fillStyle = "rgba(0,0,0,0.38)";
      const gx0 = (-L / 2 + 0.45) * E, gl = (su.x0 - 0.2 - (-L / 2 + 0.45)) * E;
      for (let k = 0; k < 5; k++) ctx.fillRect(gx0 + (k * gl) / 5, -hw * 0.55 * E, gl / 9, hw * 1.1 * E);
    });
    // Schalldämpfer am Heck
    if (S.muffler) {
      const m0 = F.W(-L / 2 + 0.05, -hw * 0.7), m1 = F.W(-L / 2 + 0.05, hw * 0.7);
      line3(ctx, cam, m0.x, m0.y, deck * 0.7 * E, m1.x, m1.y, deck * 0.7 * E, "#3e3024", Math.max(2, 0.3 * z));
      line3(ctx, cam, m0.x, m0.y, deck * 0.78 * E, m1.x, m1.y, deck * 0.78 * E, "rgba(140,90,50,0.35)", Math.max(1, 0.08 * z));
    } else {
      const ex = F.W(-L / 2 + 0.1, sd * hw * 0.5), ex2 = F.W(-L / 2 + 0.1, sd * hw * 0.05);
      line3(ctx, cam, ex.x, ex.y, deck * 0.65 * E, ex2.x, ex2.y, deck * 0.65 * E, "#3a2e24", Math.max(1.5, 0.16 * z));
    }
    // Werkzeug: Spaten, Wagenheber, Abschleppseil auf dem Kotflügel
    const s0 = F.W(-L * 0.3, sd * (Wd / 2 - 0.15)), s1 = F.W(L * 0.05, sd * (Wd / 2 - 0.15));
    line3(ctx, cam, s0.x, s0.y, deck * 0.95 * E, s1.x, s1.y, deck * 0.95 * E, "#6b4a2b", Math.max(1, 0.06 * z));
    const c0 = F.W(L * 0.1, sd * (Wd / 2 - 0.12)), c1 = F.W(L * 0.32, sd * (Wd / 2 - 0.12));
    line3(ctx, cam, c0.x, c0.y, deck * 0.96 * E, c1.x, c1.y, deck * 0.96 * E, "#2a2824", Math.max(1, 0.09 * z));
    // Scheinwerfer
    for (const s2 of [-1, 1]) {
      const hl = F.W(L / 2 - 0.45, s2 * (Wd / 2 - 0.22));
      prism(ctx, cam, circle(hl.x, hl.y, 0.1 * E, 8), deck * 0.93 * E, deck * 0.93 * E + 0.2 * E, "#2a2a26", "#4a4a44");
    }
  }
  // Schlamm an der Seite und Staub obenauf
  if (!burnt) {
    const m0 = F.W(-L / 2 + 0.2, sd * hw), m1 = F.W(L / 2 - nose, sd * hw);
    const q = [cam.toScreen(m0.x, m0.y, deck * 0.9 * E), cam.toScreen(m1.x, m1.y, deck * 0.9 * E), cam.toScreen(m1.x, m1.y, deck * E), cam.toScreen(m0.x, m0.y, deck * E)];
    const mud = ctx.createLinearGradient(q[0].x, q[0].y, q[3].x, q[3].y);
    mud.addColorStop(0, "rgba(96,78,50,0.6)");
    mud.addColorStop(1, "rgba(96,78,50,0)");
    ctx.fillStyle = mud;
    ctx.beginPath();
    q.forEach((p2, i) => (i ? ctx.lineTo(p2.x, p2.y) : ctx.moveTo(p2.x, p2.y)));
    ctx.fill();
  }
  // ---- Tankette: zwei Kuppeln, Waffe rechts vorn
  if (S.hoods) {
    for (const ly of [-0.32, 0.32]) {
      const c = F.W(su.x0 + 0.45, ly);
      prism(ctx, cam, circle(c.x, c.y, 0.28 * E, 10), supTop * E, (supTop + 0.18) * E, shade(base, 1.05), base, 1, deco);
      if (near) prism(ctx, cam, rect(c.x, c.y, u.heading, 0.12 * E, 0.1 * E), (supTop + 0.18) * E, (supTop + 0.3) * E, "#2a2a26", "#3a3a34");
    }
    const g0 = F.W(su.x1 - 0.1, 0.32);
    const bl = (u.def.look.barrel ?? 0.4) * E;
    line3(ctx, cam, g0.x, g0.y, (deck + su.h * 0.5) * E, g0.x + F.ca * bl, g0.y + F.sa * bl, (deck + su.h * 0.5) * E, "#1f1e1b", Math.max(1.5, (u.def.look.bore ?? 0.08) * z * 1.6));
    if (firing && !burnt) {
      const tp = cam.toScreen(g0.x + F.ca * bl, g0.y + F.sa * bl, (deck + su.h * 0.5) * E);
      flash(ctx, tp.x, tp.y, 0.9 * z);
    }
    return;
  }
  // Balkenkreuz 1939 auch an der Aufbauseite
  if (near && !burnt && u.side === "DE") {
    const hc = F.W((su.x0 + su.x1) * 0.5 - 0.2, sd * su.hw * 1.01);
    cross(ctx, cam.toScreen(hc.x, hc.y, (deck + su.h * 0.5) * E), 0.12 * z);
  }
  // ---- Turm
  const T0 = S.turret!;
  const c0 = F.W(T0.x, T0.y);
  const tx = c0.x, ty = c0.y;
  const ba = Math.cos(aim), bs = Math.sin(aim);
  const tb = supTop * E, tt = (supTop + T0.h) * E;
  const R = T0.R;
  const shapePts: [number, number][] =
    T0.shape === "hex" ? [[R, -R * 0.45], [R, R * 0.45], [R * 0.3, R * 0.8], [-R * 0.8, R * 0.7], [-R * 0.8, -R * 0.7], [R * 0.3, -R * 0.8]]
    : T0.shape === "bustle" ? [[R, -R * 0.6], [R, R * 0.6], [R * 0.5, R * 0.85], [-R * 0.6, R * 0.85], [-R * 1.45, R * 0.55], [-R * 1.45, -R * 0.55], [-R * 0.6, -R * 0.85], [R * 0.5, -R * 0.85]]
    : T0.shape === "round" ? Array.from({ length: 10 }, (_, i) => [Math.cos((i / 10) * Math.PI * 2) * R, Math.sin((i / 10) * Math.PI * 2) * R * 0.9] as [number, number])
    : [[R * 0.95, -R * 0.7], [R * 0.95, R * 0.7], [R * 0.6, R * 0.9], [-R * 0.9, R * 0.85], [-R * 0.9, -R * 0.85], [R * 0.6, -R * 0.9]];
  const tpoly = shapePts.map(([lx, ly]) => ({ x: tx + (lx * ba - ly * bs) * E, y: ty + (lx * bs + ly * ba) * E }));
  const bh = tb + (tt - tb) * 0.5;
  const bore = u.def.look.bore ?? 0.1;
  const barrelW = Math.max(1.5, bore * z * 1.6);
  const bl = ((u.def.look.barrel ?? 1) + R) * E;
  const behind = ba * V.x + bs * V.y < 0;
  const drawGun = () => {
    const m0 = { x: tx + ba * R * 0.95 * E, y: ty + bs * R * 0.95 * E };
    if (T0.twinMG) {
      for (const off of [-0.12, 0.12]) {
        const o = { x: m0.x - bs * off * E, y: m0.y + ba * off * E };
        line3(ctx, cam, o.x, o.y, bh, o.x + ba * 0.65 * E, o.y + bs * 0.65 * E, bh, "#151412", Math.max(1, 0.05 * z));
      }
      prism(ctx, cam, rect(m0.x, m0.y, aim, 0.18 * E, 0.42 * E), bh - 0.12 * E, bh + 0.12 * E, shade(base, 0.9), base);
      return;
    }
    // Blende
    if (T0.mantlet === "plate") {
      // Blendplatte über die ganze Turmfront (38(t)) bzw. aufgeschraubte Aussenblende (Pz IV B)
      prism(ctx, cam, rect(m0.x + ba * 0.05 * E, m0.y + bs * 0.05 * E, aim, 0.12 * E, R * 1.25 * E), tb + T0.h * 0.12 * E, tt - T0.h * 0.1 * E, shade(base, 0.97), base, 1, deco);
      prism(ctx, cam, circle(m0.x + ba * 0.14 * E, m0.y + bs * 0.14 * E, Math.max(0.09, bore * 1.1) * E, 8), bh - 0.1 * E, bh + 0.1 * E, shade(base, 0.85), base);
    } else if (T0.mantlet === "round") prism(ctx, cam, circle(m0.x + ba * 0.08 * E, m0.y + bs * 0.08 * E, R * 0.32 * E, 10), bh - R * 0.28 * E, bh + R * 0.28 * E, shade(base, 0.95), base, 1, deco);
    else prism(ctx, cam, rect(m0.x + ba * 0.1 * E, m0.y + bs * 0.1 * E, aim, 0.25 * E, R * 0.8 * E), bh - R * 0.3 * E, bh + R * 0.3 * E, shade(base, 0.95), base, 1, deco);
    // Rohr; beim 38(t) der Rohrvorholer darunter, Koax-MG daneben
    line3(ctx, cam, m0.x, m0.y, bh, tx + ba * bl, ty + bs * bl, bh, dark, barrelW);
    if (T0.recoil) line3(ctx, cam, m0.x, m0.y, bh - 0.12 * E, m0.x + ba * bl * 0.45, m0.y + bs * bl * 0.45, bh - 0.12 * E, dark, barrelW * 1.4);
    if (near) {
      const e0 = { x: tx + ba * (bl - 0.12 * E), y: ty + bs * (bl - 0.12 * E) };
      line3(ctx, cam, e0.x, e0.y, bh, tx + ba * bl, ty + bs * bl, bh, "#1d1c19", barrelW * (bore > 0.18 ? 1.15 : 1.3));
      const k0 = { x: m0.x - bs * R * 0.28 * E, y: m0.y + ba * R * 0.28 * E };
      line3(ctx, cam, k0.x, k0.y, bh, k0.x + ba * 0.4 * E, k0.y + bs * 0.4 * E, bh, "#151412", Math.max(1, 0.05 * z));
    }
  };
  if (behind) drawGun();
  prism(ctx, cam, tpoly, tb, tt, shade(base, 1.04), base, 1, deco);
  if (!behind) drawGun();
  if (near) {
    // Kommandantenkuppel hinten bzw. Luken, Sehklappen am Turm
    const [hx, hy] = T0.hatch ?? [-0.55, 0];
    const cx = tx + (ba * hx - bs * hy) * R * E, cy = ty + (bs * hx + ba * hy) * R * E;
    if (T0.cupola) {
      prism(ctx, cam, circle(cx, cy, R * 0.3 * E, 12), tt, tt + CUPOLA_H * E, shade(base, 0.92), base, 1, deco);
      ctx.fillStyle = "#121110";
      for (let k = 0; k < 6; k++) {
        const a = (k / 6) * Math.PI * 2;
        const c = cam.toScreen(cx + Math.cos(a) * R * 0.3 * E, cy + Math.sin(a) * R * 0.3 * E, tt + CUPOLA_H * 0.6 * E);
        ctx.fillRect(c.x - 0.1 * z * 0.5, c.y - 0.03 * z, 0.1 * z, 0.05 * z);
      }
    }
    onGround(ctx, cam, cx, cy, aim, tt + (T0.cupola ? CUPOLA_H * E : 0.01), () => {
      ctx.fillStyle = shade(base, 0.75);
      ctx.beginPath();
      ctx.arc(0, 0, R * 0.22 * E, 0, Math.PI * 2);
      ctx.fill();
      ctx.strokeStyle = "rgba(0,0,0,0.4)";
      ctx.lineWidth = 0.03 * E;
      ctx.stroke();
    });
    // Seitenluken (Pz IV) bzw. Sehklappen
    const ss = -bs * V.x + ba * V.y > 0 ? 1 : -1;
    const sl = { x: tx - bs * ss * R * 0.9 * E, y: ty + ba * ss * R * 0.9 * E };
    line3(ctx, cam, sl.x - ba * 0.15 * E, sl.y - bs * 0.15 * E, tb + T0.h * 0.6 * E, sl.x + ba * 0.15 * E, sl.y + bs * 0.15 * E, tb + T0.h * 0.6 * E, "#121110", Math.max(1, 0.05 * z));
    if (S.rivets) {
      ctx.fillStyle = "rgba(20,20,18,0.55)";
      for (let k = -3; k <= 3; k++) {
        const w = { x: sl.x + ba * k * 0.18 * E, y: sl.y + bs * k * 0.18 * E };
        const c = cam.toScreen(w.x, w.y, tt - 0.06 * E);
        ctx.fillRect(c.x - 0.6, c.y - 0.6, Math.max(1, 0.035 * z), Math.max(1, 0.035 * z));
      }
    }
    // Balkenkreuz 1939: weiss, an der Turmseite
    if (!burnt && u.side === "DE") {
      const ck = cam.toScreen(tx - bs * ss * R * 0.92 * E - ba * R * 0.25 * E, ty + ba * ss * R * 0.92 * E - bs * R * 0.25 * E, tb + T0.h * 0.45 * E);
      cross(ctx, ck, 0.13 * z);
    }
  }
  // Antenne
  if (S.antenna && !burnt && z > 5) {
    const [ax, ay] = S.antennaAt ?? [-0.28, -1];
    const an = F.W(L * ax, ay * (Wd / 2 - 0.3));
    line3(ctx, cam, an.x, an.y, deck * E, an.x - F.ca * 0.4 * E, an.y - F.sa * 0.4 * E, (deck + 2) * E, "rgba(30,30,28,0.8)", Math.max(0.6, 0.025 * z));
  }
  if (firing && !burnt) {
    const tp = cam.toScreen(tx + ba * (bl + 0.4 * E), ty + bs * (bl + 0.4 * E), bh);
    flash(ctx, tp.x, tp.y, (bore > 0.18 ? 1.5 : 1.1) * z);
  }
  void p;
}

function armouredCar(ctx: CanvasRenderingContext2D, cam: Camera, u: VehState, F: ReturnType<typeof frame>, L: number, Wd: number, E: number, aim: number, firing: boolean, burnt: boolean, id: number, hull: string, dark: string, camo: (h: number) => void) {
  const z = cam.zoom * E;
  const lk = u.def.look;
  const de = u.side === "DE";
  const base = burnt ? "#2b2622" : de ? "#4c5156" : "#6b7046";
  const deco = camoPainter(ctx, cam, u, F, L, Wd, 2 * E, id, burnt);
  const r = de ? 0.45 : 0.38;
  // Räder: hintere Seite zuerst; wz. 34 mit Speichenrädern, 222 mit Geländereifen
  for (const sd of [-F.side, F.side]) {
    if (sd === F.side) {
      // Wanne vor den vorderen Rädern
      const low = F.box(-L / 2, L / 2, -Wd / 2 + 0.2, Wd / 2 - 0.2);
      prism(ctx, cam, low, 0.45 * E, 1.0 * E, base, base, 1, deco);
      // Kotflügel über den Rädern
      for (const fx of [-0.3, 0.3]) {
        const c = F.W(fx * L, sd * (Wd / 2 - 0.12));
        prism(ctx, cam, rect(c.x, c.y, u.heading, 1.1 * E, 0.32 * E), 0.95 * E, 1.0 * E, shade(base, 0.9), base, 1, deco);
      }
    }
    for (const fx of [-0.3, 0.3]) wheel(ctx, cam, F.W(fx * L, sd * (Wd / 2 - 0.08)), r * E, r * E, "#191816", de ? "#3e3a34" : "#55503e", true);
  }
  if (de) {
    // Sd.Kfz. 222: facettierter Panzerkörper, oben schmaler (schräge Platten)
    const lowP = [F.W(-L * 0.46, -Wd * 0.4), F.W(L * 0.36, -Wd * 0.4), F.W(L * 0.47, -Wd * 0.22), F.W(L * 0.47, Wd * 0.22), F.W(L * 0.36, Wd * 0.4), F.W(-L * 0.46, Wd * 0.4)];
    prism(ctx, cam, lowP, 1.0 * E, 1.25 * E, shade(base, 1.02), base, 1, deco);
    const topP = [F.W(-L * 0.42, -Wd * 0.3), F.W(L * 0.3, -Wd * 0.3), F.W(L * 0.38, -Wd * 0.15), F.W(L * 0.38, Wd * 0.15), F.W(L * 0.3, Wd * 0.3), F.W(-L * 0.42, Wd * 0.3)];
    prism(ctx, cam, topP, 1.25 * E, 1.55 * E, shade(base, 1.05), base, 1, deco);
  } else {
    // wz. 34: kleiner, kantiger Aufbau, Motorhaube vorn
    prism(ctx, cam, F.box(L * 0.1, L * 0.48, -Wd * 0.3, Wd * 0.3), 1.0 * E, 1.3 * E, shade(base, 1.02), base, 1, deco);
    prism(ctx, cam, F.box(-L * 0.46, L * 0.12, -Wd * 0.38, Wd * 0.38), 1.0 * E, 1.6 * E, shade(base, 1.04), base, 1, deco);
    if (z > 7) {
      const g0 = F.W(L * 0.48, -Wd * 0.18), g1 = F.W(L * 0.48, Wd * 0.18);
      line3(ctx, cam, g0.x, g0.y, 1.15 * E, g1.x, g1.y, 1.15 * E, "#1d1c19", Math.max(1, 0.2 * z));
    }
  }
  const top = de ? 1.55 : 1.6;
  // Turm: 222 offen, zehneckig, mit Drahtgitter; wz. 34 kleiner Turm mit Kuppeldach
  const R = lk.turret ?? 0.7;
  const tc = F.W(de ? -L * 0.05 : -L * 0.15, 0);
  const tx = tc.x, ty = tc.y;
  const ba = Math.cos(aim), bs = Math.sin(aim);
  const n = de ? 10 : 8;
  const tpoly = Array.from({ length: n }, (_, i) => {
    const a = (i / n) * Math.PI * 2 + aim;
    return { x: tx + Math.cos(a) * R * 0.85 * E, y: ty + Math.sin(a) * R * 0.85 * E };
  });
  const th = de ? 0.42 : 0.55;
  const bl = ((lk.barrel ?? 0.8) + R) * E;
  const gh = (top + th * 0.55) * E;
  const behind = ba * V.x + bs * V.y < 0;
  const gun = () => line3(ctx, cam, tx + ba * R * 0.7 * E, ty + bs * R * 0.7 * E, gh, tx + ba * bl, ty + bs * bl, gh, dark, Math.max(1.5, (lk.bore ?? 0.1) * z * 1.6));
  if (behind) gun();
  prism(ctx, cam, tpoly, top * E, (top + th) * E, de ? "#262624" : shade(base, 1.05), base, 1, deco);
  if (!behind) gun();
  if (z > 6 && de) {
    // Drahtgitter gegen Handgranaten, aufgeklappt in zwei Hälften
    const pts = tpoly.map((q) => cam.toScreen(q.x, q.y, (top + th + 0.25) * E));
    ctx.strokeStyle = "rgba(40,40,38,0.65)";
    ctx.lineWidth = Math.max(0.5, 0.035 * z);
    ctx.beginPath();
    pts.forEach((q, i) => (i ? ctx.lineTo(q.x, q.y) : ctx.moveTo(q.x, q.y)));
    ctx.closePath();
    for (let i = 0; i < n / 2; i++) {
      ctx.moveTo(pts[i].x, pts[i].y);
      ctx.lineTo(pts[i + n / 2].x, pts[i + n / 2].y);
    }
    for (let i = 0; i < n; i++) {
      const b0 = cam.toScreen(tpoly[i].x, tpoly[i].y, (top + th) * E);
      ctx.moveTo(b0.x, b0.y);
      ctx.lineTo(pts[i].x, pts[i].y);
    }
    ctx.stroke();
  }
  if (!de && z > 6) {
    const c = cam.toScreen(tx, ty, (top + th) * E);
    ctx.fillStyle = shade(base, 0.85);
    ctx.beginPath();
    ctx.ellipse(c.x, c.y, R * 0.6 * z, R * 0.35 * z, 0, Math.PI, 0);
    ctx.fill();
  }
  if (z > 7 && de && !burnt) {
    const mk = F.W(-L * 0.2, F.side * Wd * 0.4);
    cross(ctx, cam.toScreen(mk.x, mk.y, 1.12 * E), 0.16 * z);
  }
  if (firing && !burnt) {
    const tp = cam.toScreen(tx + ba * (bl + 0.3 * E), ty + bs * (bl + 0.3 * E), gh);
    flash(ctx, tp.x, tp.y, 0.9 * z);
  }
  void hull;
  void camo;
}

function truck(ctx: CanvasRenderingContext2D, cam: Camera, u: VehState, F: ReturnType<typeof frame>, L: number, Wd: number, E: number, hull: string, burnt: boolean, t: number) {
  const z = cam.zoom * E;
  const r = 0.48;
  for (const sd of [-F.side, F.side]) for (const fx of [-0.3, -0.18, 0.32]) {
    if (fx === -0.18 && L < 6) continue;
    wheel(ctx, cam, F.W(fx * L, sd * (Wd / 2 - 0.1)), r * E, r * E, "#191816", "#3e3a34", true);
  }
  // Fahrgestell
  prism(ctx, cam, F.box(-L / 2, L / 2 - 0.2, -Wd * 0.35, Wd * 0.35), 0.55 * E, 0.8 * E, "#2a2824", "#2a2824");
  // Ladefläche mit Bordwänden und Plane über Spriegeln
  const canvas = burnt ? "#2b2622" : u.side === "DE" ? "#8a8468" : "#7f7a58";
  prism(ctx, cam, F.box(-L / 2, L * 0.12, -Wd / 2, Wd / 2), 0.8 * E, 1.25 * E, shade(hull, 1.0), hull);
  if (!burnt) {
    prism(ctx, cam, F.box(-L / 2 + 0.05, L * 0.1, -Wd / 2 + 0.05, Wd / 2 - 0.05), 1.25 * E, 2.35 * E, canvas, canvas);
    if (z > 6) {
      // Spriegel als Falten
      ctx.strokeStyle = "rgba(0,0,0,0.18)";
      ctx.lineWidth = Math.max(0.5, 0.05 * z);
      ctx.beginPath();
      for (let lx = -L / 2 + 0.7; lx < L * 0.1; lx += 0.8) {
        const a = F.W(lx, -F.side * Wd / 2), b = F.W(lx, F.side * Wd / 2), c = F.W(lx, F.side * Wd / 2);
        const pa = cam.toScreen(a.x, a.y, 2.35 * E), pb = cam.toScreen(b.x, b.y, 2.35 * E), pc = cam.toScreen(c.x, c.y, 1.3 * E);
        ctx.moveTo(pa.x, pa.y);
        ctx.lineTo(pb.x, pb.y);
        ctx.lineTo(pc.x, pc.y);
      }
      ctx.stroke();
    }
  }
  // Führerhaus und Motorhaube
  prism(ctx, cam, F.box(L * 0.14, L * 0.32, -Wd * 0.45, Wd * 0.45), 0.8 * E, 2.0 * E, shade(hull, 0.95), hull);
  prism(ctx, cam, F.box(L * 0.32, L / 2, -Wd * 0.33, Wd * 0.33), 0.8 * E, 1.45 * E, hull, hull);
  if (z > 5 && !burnt) {
    // Frontscheibe und Seitenfenster
    const w0 = F.W(L * 0.32, -Wd * 0.4), w1 = F.W(L * 0.32, Wd * 0.4);
    const q = [cam.toScreen(w0.x, w0.y, 1.45 * E), cam.toScreen(w1.x, w1.y, 1.45 * E), cam.toScreen(w1.x, w1.y, 1.9 * E), cam.toScreen(w0.x, w0.y, 1.9 * E)];
    ctx.fillStyle = "rgba(60,75,90,0.85)";
    ctx.beginPath();
    q.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
    ctx.fill();
    const s0 = F.W(L * 0.17, F.side * Wd * 0.45), s1 = F.W(L * 0.29, F.side * Wd * 0.45);
    const sq = [cam.toScreen(s0.x, s0.y, 1.45 * E), cam.toScreen(s1.x, s1.y, 1.45 * E), cam.toScreen(s1.x, s1.y, 1.85 * E), cam.toScreen(s0.x, s0.y, 1.85 * E)];
    ctx.beginPath();
    sq.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
    ctx.fill();
    // Kühlergrill
    const gl = F.W(L / 2, -Wd * 0.2), gr = F.W(L / 2, Wd * 0.2);
    line3(ctx, cam, gl.x, gl.y, 1.1 * E, gr.x, gr.y, 1.1 * E, "#1d1c19", Math.max(1, 0.25 * z));
  }
  void t;
}
