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
    if (burnt || !CAMO) return;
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
import GEO from "../data/tankgeo.json";
const CAMO = false;
type V2 = [number, number];
/** Laufwerk: alles in der Seitenebene (lx nach vorn, h nach oben), Masse in Metern */
interface Running {
  /** Kettenbreite */
  w: number;
  /** Treibrad vorn und Leitrad hinten: lx, h (Mitte), Radius */
  sprocket: [number, number, number];
  idler: [number, number, number];
  wheels: number[];
  wheelR: number;
  rollers: number[];
  rollerH: number;
  rollerR: number;
  /** Federung: Blattfeder-Drehgestelle (Pz IV, 38(t)), Vickers-Kästen (7TP), Viertelfedern (Pz II) */
  bogies?: { kind: "leaf" | "vickers" | "quarter"; at: number[]; span: number };
  /** aussenliegender Längsträger (Pz I, TKS): lx von, bis, Höhe */
  girder?: [number, number, number];
}
interface Block {
  /** halbe Breite */
  hw: number;
  /** Seitenprofil gegen den Uhrzeigersinn (lx nach rechts, h nach oben) */
  prof: V2[];
}
interface TurretGeo {
  x: number;
  y: number;
  /** Unterkante (Höhe Aufbaudach) */
  z: number;
  h: number;
  /** Dach im Verhältnis zur Grundfläche (geneigte Wände) */
  top: number;
  /** Grundriss um die Drehachse, x nach vorn, y nach rechts */
  plan: V2[];
  mantlet: "box" | "round" | "slit" | "plate";
  gun: { len: number; bore: number; z: number; coax?: number; twin?: number; recoil?: boolean };
  cupola?: { x: number; y: number; r: number; h: number };
}
interface TankSpec {
  run: Running & { tc: number };
  /** Unterwanne zwischen den Ketten */
  lower: Block;
  /** Aufbau, Motordeck usw. */
  upper: Block[];
  fender: { h: number; x0: number; x1: number };
  /** Fahrerfront: lx, Unter- und Oberkante (für Sehklappen, Bug-MG) */
  front: { x: number; h0: number; h1: number };
  turretZ: number;
  turret?: TurretGeo;
  /** Kuppeln der Tankette: x, y, Radius, Höhe */
  hoods?: [number, number, number, number][];
  bowGun?: { y: number; len: number; bore: number };
  driver?: number;
  radioVisor?: boolean;
  hullMG?: number;
  rivets?: boolean;
  muffler?: boolean;
  antennaAt?: [number, number];
}

/** Masse aus src/data/tankgeo.json, derselben Datei, aus der tools/risse.py die Risse zeichnet */
const SPECS: Record<string, TankSpec> = {};
for (const [k, g0] of Object.entries(GEO as Record<string, unknown>)) {
  if (k.startsWith("_")) continue;
  const g = g0 as Record<string, any>;
  SPECS[k] = {
    run: g.run, lower: g.lower, upper: g.upper, fender: g.fender, front: g.front,
    turretZ: g.turret?.z ?? Math.max(...(g.upper[0].prof as V2[]).map((p) => p[1])),
    turret: g.turret, hoods: g.hoods, bowGun: g.bowGun, driver: g.driver, radioVisor: g.radioVisor,
    hullMG: g.hullMG, rivets: g.rivets, muffler: g.muffler, antennaAt: g.antenna,
  };
}
SPECS.pl_tks20 = SPECS.pl_tks;
SPECS.generic = SPECS.de_pz2;
/** Kettendicke, wie in tools/risse.py */
const TRACK_TH = 0.07;

/** Konvexe Hülle (Andrew), Punkte gegen den Uhrzeigersinn */
function hull2(pts: V2[]): V2[] {
  const p = [...pts].sort((a, b) => a[0] - b[0] || a[1] - b[1]);
  const cr = (o: V2, a: V2, b: V2) => (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0]);
  const lo: V2[] = [], up: V2[] = [];
  for (const q of p) { while (lo.length >= 2 && cr(lo[lo.length - 2], lo[lo.length - 1], q) <= 0) lo.pop(); lo.push(q); }
  for (let i = p.length - 1; i >= 0; i--) { const q = p[i]; while (up.length >= 2 && cr(up[up.length - 2], up[up.length - 1], q) <= 0) up.pop(); up.push(q); }
  return lo.slice(0, -1).concat(up.slice(0, -1));
}

const loopCache = new Map<string, { outer: V2[]; inner: V2[]; len: number }>();
/** Kettenumlauf: Hülle um Treibrad, Leitrad, Laufrollen (Unterkante) und Stützrollen, in Gliedteilung neu abgetastet */
function trackLoop(key: string, R: Running, pitch: number, shift: number) {
  let c = loopCache.get(key);
  if (!c) {
    const th = TRACK_TH;
    const pts: V2[] = [];
    const circ = (x: number, h: number, r: number) => { for (let k = 0; k < 24; k++) { const a = (k / 24) * Math.PI * 2; pts.push([x + Math.cos(a) * r, h + Math.sin(a) * r]); } };
    circ(R.sprocket[0], R.sprocket[1], R.sprocket[2] + th);
    circ(R.idler[0], R.idler[1], R.idler[2] + th);
    for (const x of R.wheels) circ(x, R.wheelR + th, R.wheelR + th);
    for (const x of R.rollers) circ(x, R.rollerH, R.rollerR + th);
    const hl = hull2(pts);
    let len = 0;
    for (let i = 0; i < hl.length; i++) { const a = hl[i], b = hl[(i + 1) % hl.length]; len += Math.hypot(b[0] - a[0], b[1] - a[1]); }
    c = { outer: hl, inner: [], len };
    loopCache.set(key, c);
  }
  // gleichmässig in Gliedteilung abtasten, mit Verschiebung beim Fahren
  const hl = c.outer, n = Math.max(12, Math.round(c.len / pitch)), step = c.len / n;
  const out: V2[] = [], nrm: V2[] = [];
  let seg = 0, segPos = 0, acc = 0;
  let target = ((shift % step) + step) % step;
  const segLen = (i: number) => { const a = hl[i], b = hl[(i + 1) % hl.length]; return Math.hypot(b[0] - a[0], b[1] - a[1]); };
  while (out.length < n) {
    const sl = segLen(seg);
    if (acc + sl - segPos >= target - 1e-9 || seg === hl.length - 1 && acc + sl >= c.len - 1e-9) {
      const d = target - acc + segPos;
      const a = hl[seg], b = hl[(seg + 1) % hl.length];
      const f = Math.min(1, Math.max(0, d / sl));
      out.push([a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f]);
      nrm.push([(b[1] - a[1]) / sl, -(b[0] - a[0]) / sl]);
      target += step;
    } else {
      acc += sl - segPos;
      segPos = 0;
      seg = (seg + 1) % hl.length;
    }
    if (target > c.len + step) break;
  }
  const inner = out.map((p, i) => [p[0] - nrm[i][0] * 0.07, p[1] - nrm[i][1] * 0.07] as V2);
  return { outer: out, inner };
}

const LIGHT = (() => { const l = Math.hypot(0.6, 0.5, 0.8); return [-0.6 / l, -0.5 / l, 0.8 / l]; })();

function area2(pts: { x: number; y: number }[]) {
  let a = 0;
  for (let i = 0; i < pts.length; i++) { const p = pts[i], q = pts[(i + 1) % pts.length]; a += p.x * q.y - q.x * p.y; }
  return a;
}
function fillPoly(ctx: CanvasRenderingContext2D, pts: { x: number; y: number }[], col: string, edge?: string, ew = 0.6) {
  ctx.fillStyle = col;
  ctx.beginPath();
  pts.forEach((q, i) => (i ? ctx.lineTo(q.x, q.y) : ctx.moveTo(q.x, q.y)));
  ctx.closePath();
  ctx.fill();
  if (edge) { ctx.strokeStyle = edge; ctx.lineWidth = ew; ctx.stroke(); }
}

/** Werkzeuge in der Fahrzeugebene */
function tools(cam: Camera, F: ReturnType<typeof frame>, E: number) {
  const P = (lx: number, ly: number, h: number) => { const w = F.W(lx, ly); return cam.toScreen(w.x, w.y, h * E); };
  /** sichtbare Seite eines Körpers (+1 rechts) aus dem Bild bestimmt */
  const shadeN = (base: string, nlx: number, nly: number, nh: number) => {
    const wx = nlx * F.ca - nly * F.sa, wy = nlx * F.sa + nly * F.ca;
    const d = wx * LIGHT[0] + wy * LIGHT[1] + nh * LIGHT[2];
    return shade(base, 0.8 + 0.38 * Math.max(0, d) - 0.12 * Math.max(0, -d));
  };
  /** Seitenprofil zwischen y0 und y1 extrudieren, nur sichtbare Flächen, mit Licht */
  const extrude = (ctx: CanvasRenderingContext2D, prof: V2[], y0: number, y1: number, base: string, edge = true) => {
    const n = prof.length;
    const pp = prof.map(([x, h]) => P(x, y1, h)), pm = prof.map(([x, h]) => P(x, y0, h));
    const aP = area2(pp);
    const vis = F.side > 0 ? Math.sign(aP) : -Math.sign(aP);
    const ew = Math.max(0.5, 0.025 * cam.zoom * E);
    for (let i = 0; i < n; i++) {
      const j = (i + 1) % n;
      const q = [pp[i], pm[i], pm[j], pp[j]];
      if (Math.sign(area2(q)) !== vis) continue;
      const dx = prof[j][0] - prof[i][0], dh = prof[j][1] - prof[i][1], l = Math.hypot(dx, dh) || 1;
      fillPoly(ctx, q, shadeN(base, dh / l, 0, -dx / l), edge ? "rgba(0,0,0,0.28)" : undefined, ew);
    }
    const sideP = F.side > 0 ? pp : pm;
    fillPoly(ctx, sideP, shadeN(base, 0, F.side, 0), edge ? "rgba(0,0,0,0.3)" : undefined, ew);
    return sideP;
  };
  /** Scheibe in der Seitenebene */
  const disc = (ctx: CanvasRenderingContext2D, lx: number, ly: number, h: number, r: number, col: string, n = 16) => {
    const pts = [];
    for (let k = 0; k < n; k++) { const a = (k / n) * Math.PI * 2; pts.push(P(lx + Math.cos(a) * r, ly, h + Math.sin(a) * r)); }
    fillPoly(ctx, pts, col);
    return pts;
  };
  return { P, extrude, disc, shadeN };
}

function drawTracked(ctx: CanvasRenderingContext2D, cam: Camera, u: VehState, F: ReturnType<typeof frame>, S: TankSpec, L: number, Wd: number, E: number, aim: number, firing: boolean, burnt: boolean, id: number, t: number, near: boolean, z: number) {
  const base = burnt ? "#2b2622" : u.side === "DE" ? "#4c5156" : "#626a45";
  const dark = burnt ? "#1a1714" : "#26282a";
  const steel = burnt ? "#221e1a" : "#4a443c";
  const rubber = "#1b1916";
  const R = S.run;
  const sd = F.side;
  const T = tools(cam, F, E);
  const { P, extrude, disc } = T;
  /** Kettenaussenkante aus der Spurweite */
  const halfW = R.tc / 2 + R.w / 2;
  const key = u.def.id;
  const pitch = R.w > 0.35 ? 0.16 : 0.13;
  void id;
  const shift = u.moving ? -t * 2.2 : 0;
  const loop = trackLoop(key, R, pitch, shift);
  const ew = Math.max(0.5, 0.025 * z);

  const drawTrack = (s: number) => {
    const yo = s * halfW, yi = s * (halfW - R.w);
    const nearSide = s === sd;
    const yv = nearSide ? yo : yi; // sichtbare Kante
    // Innenraum des Umlaufs dunkel (Schatten, Wannenseite)
    fillPoly(ctx, loop.outer.map(([x, h]) => P(x, yi, h)), shade(base, 0.42));
    // Lauffläche: jedes Glied eine Fläche, nur die zum Betrachter gewandten
    const n = loop.outer.length;
    const po = loop.outer.map(([x, h]) => P(x, yo, h)), pi = loop.outer.map(([x, h]) => P(x, yi, h));
    const ref = area2(s > 0 ? po : pi) * (s > 0 ? 1 : -1);
    const vis = (sd > 0 ? 1 : -1) * Math.sign(ref);
    for (let i = 0; i < n; i++) {
      const j = (i + 1) % n;
      const q = s > 0 ? [po[i], pi[i], pi[j], po[j]] : [pi[i], po[i], po[j], pi[j]];
      if (Math.sign(area2(q)) !== vis * (s > 0 ? 1 : 1)) continue;
      const dx = loop.outer[j][0] - loop.outer[i][0], dh = loop.outer[j][1] - loop.outer[i][1], l = Math.hypot(dx, dh) || 1;
      fillPoly(ctx, q, T.shadeN(i % 2 ? steel : shade(steel, 0.82), dh / l, 0, -dx / l));
    }
    if (nearSide && z > 2.5) wheelsAt(s);
    // Kettenkante (Glieder im Profil) auf der sichtbaren Seite
    const ring = loop.outer.map(([x, h]) => P(x, yv, h)).concat(loop.inner.map(([x, h]) => P(x, yv, h)).reverse());
    ctx.fillStyle = nearSide ? "#36312b" : "#24201c";
    ctx.beginPath();
    ring.forEach((q, i) => (i ? ctx.lineTo(q.x, q.y) : ctx.moveTo(q.x, q.y)));
    ctx.closePath();
    ctx.fill("evenodd");
    if (near && nearSide) {
      // Gliedfugen und Führungszähne
      ctx.strokeStyle = "rgba(0,0,0,0.55)";
      ctx.lineWidth = ew;
      ctx.beginPath();
      for (let i = 0; i < n; i++) {
        const a = P(loop.outer[i][0], yv, loop.outer[i][1]), b = P(loop.inner[i][0], yv, loop.inner[i][1]);
        ctx.moveTo(a.x, a.y);
        ctx.lineTo(b.x, b.y);
      }
      ctx.stroke();
    }
  };

  const wheelsAt = (s: number) => {
    const wh = R.wheelR + TRACK_TH;
    const yo = s * (halfW - 0.02), yin = s * (halfW - R.w * 0.85);
    const hub = burnt ? "#2b2622" : shade(base, 1.08);
    // Federung hinter den Rädern
    if (R.bogies && near) {
      for (const c of R.bogies.at) {
        const sp = R.bogies.span;
        if (R.bogies.kind === "leaf") {
          // Drehgestell mit Blattfeder darüber
          T.extrude(ctx, [[c - sp * 0.9, wh * 0.75], [c + sp * 0.9, wh * 0.75], [c + sp * 0.5, wh * 1.65], [c - sp * 0.5, wh * 1.65]], s * (halfW - R.w * 0.5), s * (halfW - R.w * 0.2), shade(base, 0.8), false);
          for (let k = 0; k < 3; k++) {
            const hh = wh * 1.7 + k * 0.035, ww = sp * (1.15 - k * 0.22);
            const a = P(c - ww, yo, hh), b = P(c + ww, yo, hh);
            ctx.strokeStyle = "#1d1b18";
            ctx.lineWidth = Math.max(1, 0.03 * z);
            ctx.beginPath();
            ctx.moveTo(a.x, a.y);
            ctx.lineTo(b.x, b.y);
            ctx.stroke();
          }
        } else if (R.bogies.kind === "vickers") {
          // Federkasten mit vier Rollen
          T.extrude(ctx, [[c - sp, wh * 0.9], [c + sp, wh * 0.9], [c + sp * 0.8, wh * 2.6], [c - sp * 0.8, wh * 2.6]], s * (halfW - R.w * 0.6), s * (halfW - R.w * 0.1), shade(base, 0.82), true);
        } else {
          // Viertelelliptische Feder je Rad
          const a = P(c, yo, wh), b = P(c - sp, yo, wh + R.wheelR * 1.1);
          ctx.strokeStyle = "#1d1b18";
          ctx.lineWidth = Math.max(1, 0.06 * z);
          ctx.beginPath();
          ctx.moveTo(a.x, a.y);
          ctx.lineTo(b.x, b.y);
          ctx.stroke();
        }
      }
    }
    const nn = near ? 18 : 10;
    // Laufrollen: Reifen, Scheibe, Nabe
    for (const x of R.wheels) {
      disc(ctx, x, yin, wh, R.wheelR, "#141210", nn);
      disc(ctx, x, yo, wh, R.wheelR, rubber, nn);
      disc(ctx, x, yo + s * 0.02, wh, R.wheelR * 0.8, T.shadeN(hub, 0, s, 0), nn);
      if (near) {
        disc(ctx, x, yo + s * 0.04, wh, R.wheelR * 0.28, shade(hub, 0.75), 10);
        if (R.wheelR > 0.25) {
          ctx.fillStyle = "rgba(0,0,0,0.45)";
          for (let k = 0; k < 6; k++) {
            const a = (k / 6) * Math.PI * 2;
            const c = P(x + Math.cos(a) * R.wheelR * 0.5, yo + s * 0.03, wh + Math.sin(a) * R.wheelR * 0.5);
            ctx.fillRect(c.x - 0.5, c.y - 0.5, Math.max(1, 0.04 * z), Math.max(1, 0.04 * z));
          }
        }
      }
    }
    // Stützrollen
    for (const x of R.rollers) {
      disc(ctx, x, yo - s * 0.06, R.rollerH, R.rollerR, rubber, 10);
      if (near) disc(ctx, x, yo - s * 0.04, R.rollerH, R.rollerR * 0.5, shade(hub, 0.8), 8);
    }
    // Treibrad: gezahnt, dreht sich beim Fahren
    {
      const [x, h, r] = R.sprocket;
      const rot = u.moving ? t * 5 : 0;
      const teeth = 12, pts = [];
      for (let k = 0; k < teeth * 2; k++) {
        const a = (k / (teeth * 2)) * Math.PI * 2 + rot, rr = k % 2 ? r * 0.86 : r * 1.06;
        pts.push(P(x + Math.cos(a) * rr, yo, h + Math.sin(a) * rr));
      }
      fillPoly(ctx, pts, "#24211d");
      disc(ctx, x, yo + s * 0.02, h, r * 0.72, T.shadeN(hub, 0, s, 0), nn);
      disc(ctx, x, yo + s * 0.05, h, r * 0.3, shade(hub, 0.7), 10);
    }
    // Leitrad: Speichenrad
    {
      const [x, h, r] = R.idler;
      disc(ctx, x, yo, h, r, "#24211d", nn);
      disc(ctx, x, yo + s * 0.02, h, r * 0.82, T.shadeN(hub, 0, s, 0), nn);
      if (near) {
        ctx.fillStyle = "#1a1815";
        for (let k = 0; k < 5; k++) {
          const a = (k / 5) * Math.PI * 2 + 0.3;
          const c = P(x + Math.cos(a) * r * 0.5, yo + s * 0.03, h + Math.sin(a) * r * 0.5);
          ctx.beginPath();
          ctx.arc(c.x, c.y, Math.max(0.8, r * 0.16 * z), 0, Math.PI * 2);
          ctx.fill();
        }
      }
      disc(ctx, x, yo + s * 0.04, h, r * 0.25, shade(hub, 0.7), 8);
    }
    // Längsträger aussen über den Rollen
    if (R.girder) {
      const [x0, x1, h] = R.girder;
      T.extrude(ctx, [[x0, h - 0.07], [x1, h - 0.07], [x1 + 0.05, h + 0.07], [x0 - 0.05, h + 0.07]], s * (halfW - 0.04), s * (halfW + 0.04), shade(base, 0.85), true);
    }
  };

  // ---- Zeichenreihenfolge: ferne Kette, Unterwanne, nahe Kette, Kotflügel, Aufbau, Turm
  drawTrack(-sd);
  extrude(ctx, S.lower.prof, -S.lower.hw, S.lower.hw, shade(base, 0.95));
  drawTrack(sd);
  // Kotflügel: dünne Platten über beiden Ketten
  const fh = S.fender.h;
  for (const s of [-sd, sd]) {
    const fo = Math.max(halfW + 0.02, Wd / 2);
    const y0 = s > 0 ? S.lower.hw : -fo, y1 = s > 0 ? fo : -S.lower.hw;
    extrude(ctx, [[S.fender.x0, fh - 0.03], [S.fender.x1, fh - 0.03], [S.fender.x1 + 0.12, fh + 0.08], [S.fender.x1, fh + 0.01], [S.fender.x0, fh + 0.01]], y0, y1, shade(base, 0.92));
  }
  // Aufbau und Motordeck, hinten zuerst wenn das Heck zum Betrachter zeigt
  const blocks = [...S.upper].sort((a, b) => {
    const ca = (a.prof.reduce((s, p) => s + p[0], 0) / a.prof.length), cb = (b.prof.reduce((s, p) => s + p[0], 0) / b.prof.length);
    return F.rearVisible ? cb - ca : ca - cb;
  });
  const supTop = S.turretZ;
  for (const b of blocks) extrude(ctx, b.prof, -b.hw, b.hw, base);
  const supB = S.upper[0];
  const su = { x0: Math.min(...supB.prof.map((p) => p[0])), x1: S.front.x, hw: supB.hw };

  if (near) {
    const fr = S.front;
    const dv = S.driver ?? -1;
    // Sehklappen der Fahrerfront
    for (const side of S.radioVisor ? [dv, -dv] : [dv]) {
      const hh = fr.h0 + (fr.h1 - fr.h0) * (side === dv ? 0.62 : 0.55);
      const a = P(fr.x + 0.02, side * su.hw * 0.62, hh), b = P(fr.x + 0.02, side * su.hw * 0.18, hh);
      line3s(ctx, a, b, "#121110", Math.max(1, (side === dv ? 0.07 : 0.05) * z));
      if (side !== dv) {
        const pp = F.W(fr.x + 0.02, side * su.hw * 0.4);
        prism(ctx, cam, circle(pp.x, pp.y, 0.06 * E, 6), (fr.h0 + 0.06) * E, (fr.h0 + 0.16) * E, shade(base, 0.8), base);
      }
    }
    if (S.hullMG !== undefined) {
      const hh = (fr.h0 + fr.h1) / 2;
      const m0 = F.W(fr.x, S.hullMG * su.hw), m1 = F.W(fr.x + 0.5, S.hullMG * su.hw);
      prism(ctx, cam, circle(m0.x, m0.y, 0.12 * E, 8), (hh - 0.1) * E, (hh + 0.1) * E, shade(base, 0.85), base);
      line3(ctx, cam, m0.x, m0.y, hh * E, m1.x, m1.y, hh * E, "#141312", Math.max(1, 0.05 * z));
    }
    // Nieten an den Plattenkanten des Aufbaus
    if (S.rivets) {
      ctx.fillStyle = "rgba(15,15,13,0.6)";
      const ly = sd * su.hw * 1.005;
      const hs = [Math.min(...supB.prof.map((p) => p[1])) + 0.05, supTop - 0.05];
      for (let lx = su.x0 + 0.1; lx < su.x1 - 0.1; lx += 0.2) for (const hh of hs) {
        const c = P(lx, ly, hh);
        ctx.fillRect(c.x - 0.5, c.y - 0.5, Math.max(1, 0.035 * z), Math.max(1, 0.035 * z));
      }
    }
    // Lüftungsgitter auf dem Motordeck
    const eng = S.upper[1];
    if (eng) {
      const top = eng.prof.filter((p) => p[1] > fh + 0.1);
      const ex0 = Math.min(...top.map((p) => p[0])) + 0.25, ex1 = Math.max(...top.map((p) => p[0])) - 0.3;
      const eh = Math.max(...top.map((p) => p[1]));
      ctx.fillStyle = "rgba(0,0,0,0.4)";
      for (let k = 0; k < 4; k++) {
        const x = ex0 + ((ex1 - ex0) * (k + 0.3)) / 4;
        const q = [P(x, -eng.hw * 0.4, eh), P(x + (ex1 - ex0) / 16, -eng.hw * 0.4, eh), P(x + (ex1 - ex0) / 16, eng.hw * 0.4, eh), P(x, eng.hw * 0.4, eh)];
        fillPoly(ctx, q, "rgba(0,0,0,0.22)");
      }
    }
    // Auspuff bzw. Schalldämpfer quer am Heck
    const rx = Math.min(...S.lower.prof.map((p) => p[0])) - 0.08;
    if (S.muffler) {
      const a = P(rx, -S.lower.hw * 0.75, fh * 0.82), b = P(rx, S.lower.hw * 0.75, fh * 0.82);
      line3s(ctx, a, b, "#3e3024", Math.max(2, 0.18 * z));
      line3s(ctx, a, b, "rgba(150,100,60,0.3)", Math.max(1, 0.05 * z));
    } else {
      const a = P(rx, sd * S.lower.hw * 0.5, fh * 0.75), b = P(rx, sd * S.lower.hw * 0.1, fh * 0.75);
      line3s(ctx, a, b, "#3a2e24", Math.max(1.5, 0.14 * z));
    }
    // Werkzeug auf dem Kotflügel
    const s0 = P(S.fender.x0 + 0.5, sd * (halfW - 0.12), fh + 0.05), s1 = P(S.fender.x0 + 1.6, sd * (halfW - 0.12), fh + 0.05);
    line3s(ctx, s0, s1, "#6b4a2b", Math.max(1, 0.06 * z));
    // Scheinwerfer vorn auf den Kotflügeln
    for (const s2 of [-1, 1]) {
      const hl = F.W(S.fender.x1 - 0.2, s2 * (halfW - R.w * 0.5));
      prism(ctx, cam, circle(hl.x, hl.y, 0.09 * E, 8), (fh + 0.02) * E, (fh + 0.2) * E, "#2a2a26", "#4a4a44");
    }
    // Balkenkreuz 1939 an der Aufbauseite
    if (!burnt && u.side === "DE") {
      const ch = (Math.min(...supB.prof.map((p) => p[1])) + supTop) / 2;
      cross(ctx, P((su.x0 + su.x1) / 2 - 0.15, sd * su.hw * 1.01, ch), 0.12 * z);
    }
  }
  // ---- Tankette: zwei Kuppeln, Waffe rechts vorn
  if (S.hoods) {
    for (const [hx, hy, hr, hh] of S.hoods) {
      const c = F.W(hx, hy);
      prism(ctx, cam, circle(c.x, c.y, hr * E, 12), supTop * E, (supTop + hh) * E, shade(base, 1.05), base);
      if (near) prism(ctx, cam, rect(c.x, c.y, u.heading, 0.12 * E, 0.1 * E), (supTop + hh) * E, (supTop + hh + 0.06) * E, "#2a2a26", "#3a3a34");
    }
    const bg = S.bowGun ?? { y: 0.32, len: 0.45, bore: 0.04 };
    const hh = (S.front.h0 + S.front.h1) / 2;
    const g0 = F.W(S.front.x, bg.y);
    const bl = Math.max(bg.len, u.def.look.barrel ?? 0) * E;
    line3(ctx, cam, g0.x, g0.y, hh * E, g0.x + F.ca * bl, g0.y + F.sa * bl, hh * E, "#1f1e1b", Math.max(1.5, Math.max(bg.bore, u.def.look.bore ?? 0) * z * 1.6));
    if (firing && !burnt) {
      const tp = cam.toScreen(g0.x + F.ca * bl, g0.y + F.sa * bl, hh * E);
      flash(ctx, tp.x, tp.y, z * 0.8);
    }
    return;
  }
  drawTurret(ctx, cam, u, F, S, E, aim, firing, burnt, near, z, base, dark, supTop, L, Wd);
}

function line3s(ctx: CanvasRenderingContext2D, a: { x: number; y: number }, b: { x: number; y: number }, col: string, w: number) {
  ctx.strokeStyle = col;
  ctx.lineWidth = w;
  ctx.lineCap = "round";
  ctx.beginPath();
  ctx.moveTo(a.x, a.y);
  ctx.lineTo(b.x, b.y);
  ctx.stroke();
  ctx.lineCap = "butt";
}

/**
 * Tarnanstrich 1939, an der Wanne festgemacht (Flecken drehen sich mit dem Fahrzeug):
 * deutsch Dunkelgrau RAL 7021 mit Dunkelbraun RAL 7017; polnisch das Muster von 1936 aus
 * Sandgelb, Grün und Braun mit schwarzen Trennlinien.
 */
function camoPainter(ctx: CanvasRenderingContext2D, cam: Camera, u: VehState, F: ReturnType<typeof frame>, L: number, Wd: number, top: number, id: number, burnt: boolean) {
  if (burnt || !CAMO) return undefined;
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

function drawTurret(ctx: CanvasRenderingContext2D, cam: Camera, u: VehState, F: ReturnType<typeof frame>, S: TankSpec, E: number, aim: number, firing: boolean, burnt: boolean, near: boolean, z: number, base: string, dark: string, supTop: number, L: number, Wd: number) {
  const T0 = S.turret!;
  const c0 = F.W(T0.x, T0.y);
  const tx = c0.x, ty = c0.y;
  const ba = Math.cos(aim), bs = Math.sin(aim);
  const tb = supTop * E, tt = (supTop + T0.h) * E;
  // Punkt im Turm (x nach vorn, y nach rechts) in Weltkoordinaten
  const TW = (lx: number, ly: number) => ({ x: tx + (lx * ba - ly * bs) * E, y: ty + (lx * bs + ly * ba) * E });
  const front = Math.max(...T0.plan.map((p) => p[0]));
  const fw = Math.max(...T0.plan.filter((p) => p[0] > front - 0.12).map((p) => Math.abs(p[1])));
  const sideW = Math.max(...T0.plan.map((p) => Math.abs(p[1])));
  const cx0 = T0.plan.reduce((a, p) => a + p[0], 0) / T0.plan.length, cy0 = T0.plan.reduce((a, p) => a + p[1], 0) / T0.plan.length;
  const gun = T0.gun;
  const bh = tb + gun.z * E;
  const bore = Math.max(gun.bore, u.def.look.bore ?? 0);
  const barrelW = Math.max(1.5, bore * z * 1.25);
  const gl = Math.max(gun.len, (u.def.look.barrel ?? 0) * 0.6);
  const m0 = TW(front, 0);
  const tip = TW(front + gl, 0);
  const behind = ba * V.x + bs * V.y < 0;

  const drawGun = () => {
    if (gun.twin) {
      for (const off of [-gun.twin, gun.twin]) {
        const a0 = TW(front, off), a1 = TW(front + gl, off);
        line3(ctx, cam, a0.x, a0.y, bh, a1.x, a1.y, bh, "#151412", Math.max(1, 0.05 * z));
      }
      prism(ctx, cam, rect(m0.x, m0.y, aim, 0.16 * E, (gun.twin * 2 + 0.16) * E), bh - 0.1 * E, bh + 0.1 * E, shade(base, 0.9), base);
      return;
    }
    if (T0.mantlet === "plate") {
      // Blendplatte über die ganze Turmfront (38(t)) bzw. aufgeschraubte Aussenblende (Pz IV B)
      const pc = TW(front + 0.05, 0);
      prism(ctx, cam, rect(pc.x, pc.y, aim, 0.1 * E, fw * 1.9 * E), tb + T0.h * 0.12 * E, tt - T0.h * 0.1 * E, shade(base, 0.97), base);
      const bc = TW(front + 0.14, 0);
      prism(ctx, cam, circle(bc.x, bc.y, Math.max(0.09, bore * 1.1) * E, 8), bh - 0.1 * E, bh + 0.1 * E, shade(base, 0.85), base);
    } else if (T0.mantlet === "round") {
      const mc = TW(front + 0.06, 0);
      prism(ctx, cam, circle(mc.x, mc.y, fw * 0.55 * E, 10), bh - fw * 0.45 * E, bh + fw * 0.45 * E, shade(base, 0.95), base);
    } else {
      const mc = TW(front + 0.1, 0);
      prism(ctx, cam, rect(mc.x, mc.y, aim, 0.22 * E, fw * 1.2 * E), bh - T0.h * 0.32 * E, bh + T0.h * 0.32 * E, shade(base, 0.95), base);
    }
    line3(ctx, cam, m0.x, m0.y, bh, tip.x, tip.y, bh, dark, barrelW);
    if (gun.recoil) {
      const r1 = TW(front + gl * 0.42, 0);
      line3(ctx, cam, m0.x, m0.y, bh - 0.11 * E, r1.x, r1.y, bh - 0.11 * E, dark, barrelW * 1.4);
    }
    if (near) {
      const e0 = TW(front + gl - 0.12, 0);
      line3(ctx, cam, e0.x, e0.y, bh, tip.x, tip.y, bh, "#1d1c19", barrelW * 1.25);
      if (gun.coax) {
        const k0 = TW(front, gun.coax), k1 = TW(front + 0.35, gun.coax);
        line3(ctx, cam, k0.x, k0.y, bh, k1.x, k1.y, bh, "#151412", Math.max(1, 0.05 * z));
      }
    }
  };

  // Turmkörper als Stumpf: Grundriss unten, verkleinerter Grundriss als Dach
  const ring = (k: number, h: number) => T0.plan.map(([lx, ly]) => { const w = TW(cx0 + (lx - cx0) * k, cy0 + (ly - cy0) * k); return { x: w.x, y: w.y, h }; });
  const lowR = ring(1, tb), topR = ring(T0.top, tt);
  const scr = (p: { x: number; y: number; h: number }) => cam.toScreen(p.x, p.y, p.h);
  const topS = topR.map(scr);
  const refSign = Math.sign(area2(topS));
  const ew = Math.max(0.5, 0.025 * z);
  if (behind) drawGun();
  const n = lowR.length;
  for (let i = 0; i < n; i++) {
    const j = (i + 1) % n;
    const q = [scr(lowR[i]), scr(lowR[j]), scr(topR[j]), scr(topR[i])];
    if (Math.sign(area2(q)) !== refSign) continue;
    // Licht nach der Wandnormalen
    let nx = lowR[j].y - lowR[i].y, ny = -(lowR[j].x - lowR[i].x);
    const mx = (lowR[i].x + lowR[j].x) / 2 - tx, my = (lowR[i].y + lowR[j].y) / 2 - ty;
    if (nx * mx + ny * my < 0) { nx = -nx; ny = -ny; }
    const l = Math.hypot(nx, ny) || 1;
    const d = (nx / l) * LIGHT[0] + (ny / l) * LIGHT[1] + (1 - T0.top) * 0.8 * LIGHT[2];
    fillPoly(ctx, q, shade(base, 0.8 + 0.38 * Math.max(0, d) - 0.12 * Math.max(0, -d)), "rgba(0,0,0,0.3)", ew);
  }
  fillPoly(ctx, topS, shade(base, 1.1), "rgba(0,0,0,0.3)", ew);
  if (!behind) drawGun();

  if (near) {
    // Kuppel bzw. Dachluke
    const cp = T0.cupola;
    const hc = cp ? TW(cp.x, cp.y) : TW(cx0 - 0.2, 0);
    if (cp) {
      prism(ctx, cam, circle(hc.x, hc.y, cp.r * E, 14), tt, tt + cp.h * E, shade(base, 0.92), base);
      ctx.fillStyle = "#121110";
      for (let k = 0; k < 6; k++) {
        const a = (k / 6) * Math.PI * 2;
        const c = cam.toScreen(hc.x + Math.cos(a) * cp.r * E, hc.y + Math.sin(a) * cp.r * E, tt + cp.h * 0.6 * E);
        ctx.fillRect(c.x - 0.05 * z, c.y - 0.03 * z, 0.1 * z, 0.05 * z);
      }
    }
    onGround(ctx, cam, hc.x, hc.y, aim, tt + (cp ? cp.h * E : 0.01), () => {
      ctx.fillStyle = shade(base, 0.75);
      ctx.beginPath();
      ctx.arc(0, 0, (cp ? cp.r * 0.75 : 0.22) * E, 0, Math.PI * 2);
      ctx.fill();
      ctx.strokeStyle = "rgba(0,0,0,0.4)";
      ctx.lineWidth = 0.03 * E;
      ctx.stroke();
    });
    // Sehklappe, Nieten und Balkenkreuz an der sichtbaren Turmseite
    const ss = -bs * V.x + ba * V.y > 0 ? 1 : -1;
    const sw = sideW * (1 + T0.top) / 2;
    const v0 = TW(cx0 + 0.1, ss * sw), v1 = TW(cx0 + 0.35, ss * sw);
    line3(ctx, cam, v0.x, v0.y, tb + T0.h * 0.6 * E, v1.x, v1.y, tb + T0.h * 0.6 * E, "#121110", Math.max(1, 0.05 * z));
    if (S.rivets) {
      ctx.fillStyle = "rgba(20,20,18,0.55)";
      for (let k = -3; k <= 3; k++) {
        const w = TW(cx0 + k * 0.16, ss * sideW * T0.top * 0.98);
        const c = cam.toScreen(w.x, w.y, tt - 0.05 * E);
        ctx.fillRect(c.x - 0.6, c.y - 0.6, Math.max(1, 0.035 * z), Math.max(1, 0.035 * z));
      }
    }
    if (!burnt && u.side === "DE") cross(ctx, cam.toScreen(TW(cx0 - 0.25, ss * sw * 1.02).x, TW(cx0 - 0.25, ss * sw * 1.02).y, tb + T0.h * 0.45 * E), 0.13 * z);
  }
  // Antenne an der Wanne
  if (S.antennaAt && !burnt && z > 5) {
    const [ax, ay] = S.antennaAt;
    const an = F.W(ax, ay * (S.run.tc / 2 + S.run.w / 2 - 0.12));
    line3(ctx, cam, an.x, an.y, S.fender.h * E, an.x - F.ca * 0.4 * E, an.y - F.sa * 0.4 * E, (S.fender.h + 2) * E, "rgba(30,30,28,0.8)", Math.max(0.6, 0.025 * z));
  }
  if (firing && !burnt) {
    const tp = cam.toScreen(TW(front + gl + 0.4, 0).x, TW(front + gl + 0.4, 0).y, bh);
    flash(ctx, tp.x, tp.y, (bore > 0.09 ? 1.5 : 1.1) * z);
  }
  void L;
  void Wd;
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
