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
import { grainFill } from "./prim";

export interface VehState {
  def: UnitDef;
  side: Nation;
  x: number;
  y: number;
  heading: number;
  moving?: boolean;
  /** Fahrphysik aus der Simulation */
  pitch?: number;
  roll?: number;
  odo?: number;
  v?: number;
  acc?: number;
  unbuttoned?: boolean;
  reversing?: boolean;
}

/** Kommandant im offenen Luk: deutsche Panzermänner 1939 mit schwarzer Schutzmütze (Barett) und schwarzer Jacke,
 *  polnische mit Lederhelm und dunkler Kombination; Kopfhörer, Arme auf dem Lukenrand */
export function hatchMan(ctx: CanvasRenderingContext2D, cam: Camera, x: number, y: number, h: number, face: number, side: Nation, E: number, t: number, k: number) {
  const z = cam.zoom * E;
  const de = side === "DE";
  const jacket = de ? "#1f1f22" : "#4a4434";
  const skin = "#c8a07c";
  const look = face + Math.sin(t * 0.35 + k) * 0.6; // schaut sich um
  const b = cam.toScreen(x, y, h), top = cam.toScreen(x, y, h + 0.42 * E);
  const sx = -Math.sin(look) * 0.17 * z * 0.6;
  // Schultern und Oberkörper
  ctx.fillStyle = jacket;
  ctx.beginPath();
  ctx.moveTo(b.x - 0.2 * z, b.y);
  ctx.lineTo(b.x - 0.19 * z, top.y + 0.12 * z);
  ctx.quadraticCurveTo(b.x, top.y + 0.04 * z, b.x + 0.19 * z, top.y + 0.12 * z);
  ctx.lineTo(b.x + 0.2 * z, b.y);
  ctx.closePath();
  ctx.fill();
  // Arme auf dem Rand
  ctx.strokeStyle = jacket;
  ctx.lineWidth = 0.09 * z;
  ctx.lineCap = "round";
  ctx.beginPath();
  ctx.moveTo(b.x - 0.17 * z, top.y + 0.16 * z);
  ctx.lineTo(b.x - 0.28 * z + sx, b.y - 0.02 * z);
  ctx.moveTo(b.x + 0.17 * z, top.y + 0.16 * z);
  ctx.lineTo(b.x + 0.28 * z + sx, b.y - 0.02 * z);
  ctx.stroke();
  // Kopf
  const hx = b.x + sx * 0.4, hy = top.y - 0.04 * z;
  ctx.fillStyle = skin;
  ctx.beginPath();
  ctx.arc(hx, hy, 0.1 * z, 0, Math.PI * 2);
  ctx.fill();
  if (de) {
    // Schutzmütze: flaches schwarzes Barett, leicht zur Seite
    ctx.fillStyle = "#121214";
    ctx.beginPath();
    ctx.ellipse(hx + 0.02 * z, hy - 0.07 * z, 0.15 * z, 0.07 * z, -0.15, 0, Math.PI * 2);
    ctx.fill();
  } else {
    // Lederhelm mit Polsterwulst
    ctx.fillStyle = "#3b2a1c";
    ctx.beginPath();
    ctx.arc(hx, hy - 0.02 * z, 0.115 * z, Math.PI * 1.05, Math.PI * 1.95);
    ctx.lineTo(hx + 0.115 * z, hy + 0.02 * z);
    ctx.lineTo(hx - 0.115 * z, hy + 0.02 * z);
    ctx.closePath();
    ctx.fill();
  }
  // Kopfhörer
  ctx.fillStyle = "#2a2a28";
  ctx.fillRect(hx - 0.12 * z, hy - 0.02 * z, 0.05 * z, 0.06 * z);
  ctx.lineCap = "butt";
}

/** Nicken und Wanken als Bildschirm-Affinität um den Fahrzeugmittelpunkt (wirkt auf Wanne und Turm) */
function swayTransform(cam: Camera, u: VehState, E: number): [number, number, number, number, number, number] | null {
  const pitch = u.pitch ?? 0, roll = u.roll ?? 0;
  if (Math.abs(pitch) < 2e-4 && Math.abs(roll) < 2e-4) return null;
  const ca = Math.cos(u.heading), sa = Math.sin(u.heading);
  const S0 = cam.toScreen(u.x, u.y, 0);
  const f = cam.toScreen(u.x + ca * E, u.y + sa * E, 0), r = cam.toScreen(u.x - sa * E, u.y + ca * E, 0), hh = cam.toScreen(u.x, u.y, E);
  const fx = f.x - S0.x, fy = f.y - S0.y, rx = r.x - S0.x, ry = r.y - S0.y, hx = hh.x - S0.x, hy = hh.y - S0.y;
  const det = fx * ry - rx * fy;
  if (Math.abs(det) < 1e-9) return null;
  // Zeilen der Inversen von [f r]
  const i00 = ry / det, i01 = -rx / det, i10 = -fy / det, i11 = fx / det;
  const lx = pitch * i00 + roll * i10, ly = pitch * i01 + roll * i11;
  const a = 1 + hx * lx, c = hx * ly, b = hy * lx, d = 1 + hy * ly;
  const k = lx * S0.x + ly * S0.y;
  return [a, b, c, d, -hx * k, -hy * k];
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


function circle(cx: number, cy: number, r: number, n = 10): P3[] {
  return Array.from({ length: n }, (_, i) => ({ x: cx + Math.cos((i / n) * Math.PI * 2) * r, y: cy + Math.sin((i / n) * Math.PI * 2) * r }));
}

/** Weisses Kreuz 1939 in der Ebene der Panzerplatte: map(a, b) bildet a (längs, m) und b (Höhe, m) auf den Bildschirm ab,
 *  damit das Kreuz mit der Platte verkürzt und geneigt wird. Balken gleich breit, etwa ein Fünftel der Spannweite. */
function cross(ctx: CanvasRenderingContext2D, map: (a: number, b: number) => { x: number; y: number }, r: number, z: number) {
  const t = r * 0.2;
  const P2: [number, number][] = [[-t, r], [t, r], [t, t], [r, t], [r, -t], [t, -t], [t, -r], [-t, -r], [-t, -t], [-r, -t], [-r, t], [-t, t]];
  const pts = P2.map(([a, b]) => map(a, b));
  // fast von der Kante gesehen: nicht zeichnen
  let ar = 0;
  for (let i = 0; i < pts.length; i++) {
    const p = pts[i], q = pts[(i + 1) % pts.length];
    ar += p.x * q.y - q.x * p.y;
  }
  if (Math.abs(ar) < 1.5) return;
  ctx.fillStyle = "rgba(236,234,226,0.92)";
  ctx.strokeStyle = "rgba(0,0,0,0.25)";
  ctx.lineWidth = Math.max(0.4, 0.012 * z);
  ctx.beginPath();
  pts.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
  ctx.closePath();
  ctx.fill();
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
  // Auspuffqualm beim Anfahren und unter Last (Benzinmotoren 1939: grau-blau)
  if (!burnt && ((u.acc ?? 0) > 0.12 || (u.moving && (u.v ?? 0) < 1.5))) {
    const strong = Math.min(1, (u.acc ?? 0) / 0.5 + 0.3);
    for (let k = 0; k < 4; k++) {
      const life = (t * 1.1 + hash(id + 3, k)) % 1;
      const q = F.W(-L / 2 - 0.2 - life * 1.6, (k % 2 ? 0.25 : -0.25) * Wd);
      const c = cam.toScreen(q.x - life * 1.5, q.y, (1.0 + life * 1.8) * E);
      ctx.fillStyle = `rgba(70,72,74,${(1 - life) * 0.32 * strong})`;
      ctx.beginPath();
      ctx.arc(c.x, c.y, (0.25 + life * 0.9) * z, 0, Math.PI * 2);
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

  void camo;
  const body = (c: CanvasRenderingContext2D) => {
    if (lk.kind === "truck" || lk.kind === "car") {
      const ws = WSPECS[u.def.id] ?? (lk.kind === "truck" ? WSPECS.de_lkw : WSPECS.de_sdkfz222);
      drawWheeled(c, cam, u, F, ws, E, aim, firing, burnt, near, z, hull, dark, t);
    } else drawTracked(c, cam, u, F, SPECS[u.def.id] ?? SPECS.generic, L, Wd, E, aim, firing, burnt, id, t, near, z);
  };
  // Nah heran: Fahrzeug auf eine eigene Fläche zeichnen und mit dunklem Saum einsetzen (klare Kontur wie bei Defilade)
  const swt = swayTransform(cam, u, E);
  if (z < 3) {
    if (!swt) return body(ctx);
    ctx.save();
    ctx.transform(...swt);
    body(ctx);
    ctx.restore();
    return;
  }
  const m = ctx.getTransform();
  const c0 = cam.toScreen(u.x, u.y, 0);
  const R = (Math.max(L, Wd) / 2 + 1.6) * z;
  const bx0 = c0.x - R, by0 = c0.y - R - 3.5 * z, bw = 2 * R, bh = 2 * R + 3.5 * z;
  const dw = Math.ceil(bw * m.a) + 4, dh = Math.ceil(bh * m.d) + 4;
  if (!OFF || OFF.width < dw || OFF.height < dh) {
    OFF = document.createElement("canvas");
    OFF.width = Math.max(dw, OFF?.width ?? 0);
    OFF.height = Math.max(dh, OFF?.height ?? 0);
    OCTX = OFF.getContext("2d")!;
  }
  const o = OCTX!;
  o.setTransform(1, 0, 0, 1, 0, 0);
  o.clearRect(0, 0, dw, dh);
  o.setTransform(m.a, 0, 0, m.d, -bx0 * m.a + 2, -by0 * m.d + 2);
  if (swt) o.transform(...swt);
  body(o);
  ctx.save();
  ctx.setTransform(1, 0, 0, 1, 0, 0);
  ctx.shadowColor = "rgba(8,8,6,0.9)";
  ctx.shadowBlur = Math.max(1.5, Math.min(6, 0.05 * z * m.a));
  const ox = bx0 * m.a + m.e - 2, oy = by0 * m.d + m.f - 2;
  ctx.drawImage(OFF, 0, 0, dw, dh, ox, oy, dw, dh);
  ctx.shadowColor = "transparent";
  ctx.restore();
}
let OFF: HTMLCanvasElement | null = null;
let OCTX: CanvasRenderingContext2D | null = null;

/** Bauvorgabe eines Kettenfahrzeugs (Masse in m, wie das Original) */
import GEO from "../data/vehiclegeo.json";
import { drive } from "../data/drive";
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
/** Anbauteil in Fahrzeugkoordinaten (Meter) */
type Part =
  | { t: "box"; x: [number, number]; y: [number, number]; h: [number, number]; c?: string }
  | { t: "prof"; prof: V2[]; y: [number, number]; c?: string }
  | { t: "cyly"; x: number; h: number; r: number; y: [number, number]; c?: string }
  | { t: "hatch"; x: [number, number]; y: [number, number]; h: number }
  | { t: "grill"; x: [number, number]; y: [number, number]; h: number; n: number };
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
  /** sleeve: Rohrwiege vor der Blende (Länge, Radius) */
  gun: { len: number; bore: number; z: number; coax?: number; twin?: number; recoil?: boolean; sleeve?: [number, number] };
  /** zweiteilige Seitenluken (Pz IV) bzw. Sehklappen an den Turmseiten */
  sideHatches?: boolean;
  visors?: boolean;
  cupola?: { x: number; y: number; r: number; h: number };
  /** offener Turm (Sd.Kfz. 222) mit Granatgitter der angegebenen Firsthöhe */
  open?: boolean;
  screen?: number;
  /** flache Kuppel auf dem Dach (wz. 34) */
  dome?: number;
}
interface GunSpec {
  wheels: { r: number; w: number; y: number; spokes: number; tyre: string };
  trail: { kind: "split" | "box" | "pole"; x0: number; len: number; spread?: number; w: number; t: number; spade?: boolean; pads?: boolean };
  shield: { x: number; lean: number; prof: V2[] };
  barrel: { h: number; x0: number; len: number; bore: number; od: number; cradle: [number, number, number]; elev: number };
  axle: { h: number; w: number };
}
interface MortarSpec {
  base: { w: number; l: number; t: number };
  tube: { len: number; od: number; angle: number };
  bipod: { at: number; spread: number; x: number };
}
interface WheeledSpec {
  /** list: frei gesetzte Räder [x, y] (Krad mit Seitenwagen) */
  wheels: { axles: number[]; r: number; w: number; gauge: number; dual: boolean[]; list?: V2[] };
  blocks: (Block & { c?: string; top?: number; name?: string; y?: [number, number]; taper?: [number, number] })[];
  turret?: TurretGeo;
  parts?: Part[];
  /** Antennenfuss x, y, h */
  antenna?: [number, number, number];
}
interface TankSpec {
  run: Running & { tc: number };
  /** Unterwanne zwischen den Ketten */
  lower: Block;
  /** Aufbau, Motordeck usw. */
  upper: Block[];
  /** drop: vorderes Kotflügelstück schräg nach unten (Länge, Abfall) */
  fender: { h: number; x0: number; x1: number; drop?: [number, number] };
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
  parts?: Part[];
}

/** Masse aus src/data/vehiclegeo.json, derselben Datei, aus der tools/risse.py die Risse zeichnet */
const SPECS: Record<string, TankSpec> = {};
const WSPECS: Record<string, WheeledSpec> = {};
const GSPECS: Record<string, GunSpec> = {};
const MSPECS: Record<string, MortarSpec> = {};
for (const [k, g0] of Object.entries(GEO as Record<string, unknown>)) {
  if (k.startsWith("_")) continue;
  const g = g0 as Record<string, any>;
  if (g.type === "wheeled") { WSPECS[k] = g as WheeledSpec; continue; }
  if (g.type === "gun") { GSPECS[k] = g as GunSpec; continue; }
  if (g.type === "mortar") { MSPECS[k] = g as MortarSpec; continue; }
  SPECS[k] = {
    run: g.run, lower: g.lower, upper: g.upper, fender: g.fender, front: g.front,
    turretZ: g.turret?.z ?? Math.max(...(g.upper[0].prof as V2[]).map((p) => p[1])),
    turret: g.turret, hoods: g.hoods, bowGun: g.bowGun, driver: g.driver, radioVisor: g.radioVisor,
    hullMG: g.hullMG, rivets: g.rivets, muffler: g.muffler, antennaAt: g.antenna, parts: g.parts,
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

function rgbOf(c: string): [number, number, number] {
  if (c.charCodeAt(0) === 114) { const m = c.slice(c.indexOf("(") + 1, -1).split(","); return [+m[0], +m[1], +m[2]]; }
  const n = parseInt(c.slice(1), 16);
  return [(n >> 16) & 255, (n >> 8) & 255, n & 255];
}
/** Farbe a zu b mischen (t = 0..1) */
function mixCol(a: string, b: string, t: number) {
  const x = rgbOf(a), y = rgbOf(b);
  return `rgb(${Math.round(x[0] + (y[0] - x[0]) * t)},${Math.round(x[1] + (y[1] - x[1]) * t)},${Math.round(x[2] + (y[2] - x[2]) * t)})`;
}
const MUD = "#4d4232";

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
  const zz = cam.zoom * E;
  const close = zz > 7;
  /** alle gezeichneten Bildpunkte, für den Umriss */
  const seen: { x: number; y: number }[] = [];
  /** Fläche füllen: Seitenwände mit Verlauf nach unten (Schatten am Boden, Schmutz), Dach mit Körnung */
  const face = (ctx: CanvasRenderingContext2D, q: { x: number; y: number }[], col: string, nh: number, hLow: number, edge: boolean, ew: number) => {
    for (const p of q) seen.push(p);
    if (close && nh < 0.55) {
      let y0 = Infinity, y1 = -Infinity;
      for (const p of q) { y0 = Math.min(y0, p.y); y1 = Math.max(y1, p.y); }
      const g = ctx.createLinearGradient(0, y0, 0, y1 + 0.01);
      g.addColorStop(0, col);
      // je näher am Boden, desto mehr Schmutz und Schatten
      const dirt = Math.max(0, Math.min(0.55, 0.55 - hLow * 0.45));
      g.addColorStop(1, mixCol(shade(col, 0.78), MUD, dirt));
      ctx.fillStyle = g;
    } else ctx.fillStyle = col;
    ctx.beginPath();
    q.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
    ctx.closePath();
    ctx.fill();
    if (close && V.grain) grainFill(ctx, 0.14);
    if (edge) { ctx.strokeStyle = "rgba(0,0,0,0.32)"; ctx.lineWidth = ew; ctx.stroke(); }
  };
  /** sichtbare Seite eines Körpers (+1 rechts) aus dem Bild bestimmt */
  const shadeN = (base: string, nlx: number, nly: number, nh: number) => {
    const wx = nlx * F.ca - nly * F.sa, wy = nlx * F.sa + nly * F.ca;
    const d = wx * LIGHT[0] + wy * LIGHT[1] + nh * LIGHT[2];
    return shade(base, 0.6 + 0.62 * Math.max(0, d) - 0.1 * Math.max(0, -d));
  };
  /**
   * Seitenprofil zwischen y0 und y1 extrudieren, nur sichtbare Flächen, mit Licht.
   * Mit taper laufen die Seitenwände schräg: unten y0..y1, oben (höchster Profilpunkt) taper[0]..taper[1].
   */
  const extrude = (ctx: CanvasRenderingContext2D, prof: V2[], y0: number, y1: number, base: string, edge = true, taper?: [number, number]) => {
    const n = prof.length;
    let hMin = Infinity, hMax = -Infinity;
    for (const p of prof) { hMin = Math.min(hMin, p[1]); hMax = Math.max(hMax, p[1]); }
    const f = (h: number) => (hMax > hMin ? (h - hMin) / (hMax - hMin) : 0);
    const yl = (h: number) => (taper ? y0 + (taper[0] - y0) * f(h) : y0);
    const yr = (h: number) => (taper ? y1 + (taper[1] - y1) * f(h) : y1);
    const pp = prof.map(([x, h]) => P(x, yr(h), h)), pm = prof.map(([x, h]) => P(x, yl(h), h));
    // Bezug: die am stärksten nach oben zeigende Fläche ist immer sichtbar
    let best = -1, bestNh = -2;
    for (let i = 0; i < n; i++) {
      const j = (i + 1) % n;
      const dx = prof[j][0] - prof[i][0], dh = prof[j][1] - prof[i][1], l = Math.hypot(dx, dh) || 1;
      if (-dx / l > bestNh) { bestNh = -dx / l; best = i; }
    }
    const qOf = (i: number) => { const j = (i + 1) % n; return [pp[i], pm[i], pm[j], pp[j]]; };
    const vis = Math.sign(area2(qOf(best)));
    const ew = Math.max(0.5, 0.025 * cam.zoom * E);
    const tops: { x: number; y: number }[][] = [];
    for (let i = 0; i < n; i++) {
      const j = (i + 1) % n;
      const q = qOf(i);
      if (Math.sign(area2(q)) !== vis) continue;
      const dx = prof[j][0] - prof[i][0], dh = prof[j][1] - prof[i][1], l = Math.hypot(dx, dh) || 1;
      const nh = -dx / l;
      face(ctx, q, shadeN(base, dh / l, 0, nh), nh, Math.min(prof[i][1], prof[j][1]), edge, ew);
      if (nh > 0.6) tops.push(q);
    }
    // Seitenwände (bei Schräge Normale mit Höhenanteil)
    const lean = taper ? ((taper[1] - y1) / Math.max(0.01, hMax - hMin)) : 0;
    let sideP = pp;
    if (Math.sign(area2(pp)) === vis) face(ctx, pp, shadeN(base, 0, 1, -lean), 0, hMin, edge, ew);
    const pmr = [...pm].reverse();
    if (Math.sign(area2(pmr)) === vis) { face(ctx, pmr, shadeN(base, 0, -1, lean), 0, hMin, edge, ew); sideP = pm; }
    // helle Kanten an den Dachflächen: Licht fängt sich an der Kante
    if (close && edge) {
      ctx.strokeStyle = "rgba(255,252,235,0.28)";
      ctx.lineWidth = Math.max(0.8, 0.03 * cam.zoom * E);
      for (const q of tops) {
        ctx.beginPath();
        q.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
        ctx.closePath();
        ctx.stroke();
      }
    }
    return sideP;
  };
  /** Quader mit beliebiger Lage: 8 Ecken in Fahrzeugkoordinaten, unten 4 dann oben 4 */
  const hexa = (ctx: CanvasRenderingContext2D, c: [number, number, number][], base: string, edge = true) => {
    // Grundfläche im Gegenuhrzeigersinn von oben sicherstellen
    const ar = (c[1][0] - c[0][0]) * (c[2][1] - c[0][1]) - (c[1][1] - c[0][1]) * (c[2][0] - c[0][0]);
    const k = ar >= 0 ? c : [c[3], c[2], c[1], c[0], c[7], c[6], c[5], c[4]];
    const S3 = k.map(([x, y, h]) => P(x, y, h));
    for (const p of S3) seen.push(p);
    const faces = [[4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7], [3, 2, 1, 0]];
    const ref = Math.sign(area2(faces[0].map((i) => S3[i])));
    const ew = Math.max(0.5, 0.025 * cam.zoom * E);
    for (const f of faces) {
      const q = f.map((i) => S3[i]);
      const a = area2(q);
      if (Math.sign(a) !== ref || Math.abs(a) < 0.01) continue;
      // Normale in Fahrzeugkoordinaten
      const A = k[f[0]], B = k[f[1]], C = k[f[2]];
      const u1 = [B[0] - A[0], B[1] - A[1], B[2] - A[2]], u2 = [C[0] - A[0], C[1] - A[1], C[2] - A[2]];
      let nx = u1[1] * u2[2] - u1[2] * u2[1], ny = u1[2] * u2[0] - u1[0] * u2[2], nz = u1[0] * u2[1] - u1[1] * u2[0];
      const l = Math.hypot(nx, ny, nz) || 1;
      nx /= l; ny /= l; nz /= l;
      fillPoly(ctx, q, shadeN(base, nx, ny, nz), edge ? "rgba(0,0,0,0.3)" : undefined, ew);
    }
  };
  /** Balken von a nach b mit halber Breite hw und halber Dicke ht */
  const beam = (ctx: CanvasRenderingContext2D, a: [number, number, number], b: [number, number, number], hw: number, ht: number, base: string) => {
    const dx = b[0] - a[0], dy = b[1] - a[1];
    const l = Math.hypot(dx, dy) || 1;
    const lx = (-dy / l) * hw, ly = (dx / l) * hw;
    const c: [number, number, number][] = [
      [a[0] - lx, a[1] - ly, a[2] - ht], [b[0] - lx, b[1] - ly, b[2] - ht], [b[0] + lx, b[1] + ly, b[2] - ht], [a[0] + lx, a[1] + ly, a[2] - ht],
      [a[0] - lx, a[1] - ly, a[2] + ht], [b[0] - lx, b[1] - ly, b[2] + ht], [b[0] + lx, b[1] + ly, b[2] + ht], [a[0] + lx, a[1] + ly, a[2] + ht],
    ];
    hexa(ctx, c, base);
  };
  /** Scheibe in der Seitenebene */
  const disc = (ctx: CanvasRenderingContext2D, lx: number, ly: number, h: number, r: number, col: string, n = 16) => {
    const pts = [];
    for (let k = 0; k < n; k++) { const a = (k / n) * Math.PI * 2; pts.push(P(lx + Math.cos(a) * r, ly, h + Math.sin(a) * r)); }
    for (const p of pts) seen.push(p);
    fillPoly(ctx, pts, col);
    return pts;
  };
  return { P, extrude, disc, shadeN, seen, hexa, beam };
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
  const shift = -((u.odo ?? 0) / E);
  void t;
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
    for (let i = 0; i < loop.outer.length; i += 2) T.seen.push(ring[i]);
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
        // gewölbte Radscheibe: Glanz zum Licht, Schatten unten
        disc(ctx, x - 0.02, yo + s * 0.025, wh + 0.025, R.wheelR * 0.62, "rgba(255,250,230,0.1)", nn);
        disc(ctx, x + 0.015, yo + s * 0.026, wh - 0.02, R.wheelR * 0.55, "rgba(0,0,0,0.08)", nn);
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
      const rot = (u.odo ?? 0) / E / r;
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
    const [ddx, ddh] = S.fender.drop ?? [0.12, -0.1];
    extrude(ctx, [[S.fender.x0, fh - 0.03], [S.fender.x1, fh - 0.03], [S.fender.x1 + ddx, fh - ddh - 0.03], [S.fender.x1 + ddx, fh - ddh + 0.01], [S.fender.x1, fh + 0.01], [S.fender.x0, fh + 0.01]], y0, y1, shade(base, 0.92));
  }
  // Aufbau und Motordeck, hinten zuerst wenn das Heck zum Betrachter zeigt
  const blocks = [...S.upper].sort((a, b) => {
    const ca = (a.prof.reduce((s, p) => s + p[0], 0) / a.prof.length), cb = (b.prof.reduce((s, p) => s + p[0], 0) / b.prof.length);
    return F.rearVisible ? cb - ca : ca - cb;
  });
  const supTop = S.turretZ;
  if (S.parts) drawParts(ctx, cam, F, T, S.parts, base, z, near, burnt, u.side, "far");
  for (const b of blocks) extrude(ctx, b.prof, -b.hw, b.hw, base);
  if (S.parts) drawParts(ctx, cam, F, T, S.parts, base, z, near, burnt, u.side, "near");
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
    // Werkzeug auf dem Kotflügel
    // Bordwerkzeug wie auf den Fotos: Spaten mit Blatt, Axt, Wagenheberklotz, Feuerlöscher
    {
      const ty = sd * (halfW - 0.12), th = fh + 0.04;
      const xa = S.fender.x0 + 0.45;
      line3s(ctx, P(xa, ty, th), P(xa + 0.85, ty, th), "#6b4a2b", Math.max(1, 0.05 * z));
      line3s(ctx, P(xa + 0.85, ty, th), P(xa + 1.12, ty, th), "#2b2b27", Math.max(1.2, 0.14 * z));
      if (near) {
        line3s(ctx, P(xa + 1.25, ty - sd * 0.05, th), P(xa + 1.95, ty - sd * 0.05, th), "#6b4a2b", Math.max(1, 0.045 * z));
        line3s(ctx, P(xa + 1.92, ty - sd * 0.12, th), P(xa + 1.92, ty + sd * 0.04, th), "#2b2b27", Math.max(1, 0.06 * z));
        T.hexa(ctx, [[xa + 2.1, ty - 0.08, fh], [xa + 2.35, ty - 0.08, fh], [xa + 2.35, ty + 0.08, fh], [xa + 2.1, ty + 0.08, fh], [xa + 2.1, ty - 0.08, fh + 0.12], [xa + 2.35, ty - 0.08, fh + 0.12], [xa + 2.35, ty + 0.08, fh + 0.12], [xa + 2.1, ty + 0.08, fh + 0.12]], "#5f4a33");
        if (u.side === "DE") line3s(ctx, P(S.fender.x1 - 0.7, ty, th + 0.06), P(S.fender.x1 - 0.35, ty, th + 0.06), "#7a2a22", Math.max(1.5, 0.12 * z));
      }
    }
    // Scheinwerfer vorn auf den Kotflügeln (falls nicht als Teil angegeben)
    if (!S.parts?.some((p) => p.t === "box" && p.c === "lamp")) for (const s2 of [-1, 1]) {
      const hl = F.W(S.fender.x1 - 0.2, s2 * (halfW - R.w * 0.5));
      prism(ctx, cam, circle(hl.x, hl.y, 0.09 * E, 8), (fh + 0.02) * E, (fh + 0.2) * E, "#2a2a26", "#4a4a44");
    }
    // Balkenkreuz 1939 an der Aufbauseite
    if (!burnt && u.side === "DE") {
      const ch = (Math.min(...supB.prof.map((p) => p[1])) + supTop) / 2;
      const cx = (su.x0 + su.x1) / 2 - 0.15, cy = sd * su.hw * 1.01;
      cross(ctx, (a, b) => P(cx + a, cy, ch + b), Math.min(0.28, (supTop - ch) * 0.8), z);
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
  const ant: [number, number, number] | undefined = S.antennaAt ? [S.antennaAt[0], S.antennaAt[1] * (S.run.tc / 2 + S.run.w / 2 - 0.12), S.fender.h] : undefined;
  drawTurret(ctx, cam, u, F, S.turret!, E, aim, firing, burnt, near, z, base, dark, supTop, { rivets: S.rivets, antenna: ant });
  void L;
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


function drawTurret(ctx: CanvasRenderingContext2D, cam: Camera, u: VehState, F: ReturnType<typeof frame>, T0: TurretGeo, E: number, aim: number, firing: boolean, burnt: boolean, near: boolean, z: number, base: string, dark: string, supTop: number, S: { rivets?: boolean; antenna?: [number, number, number] }) {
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
    if (gun.sleeve) {
      // Rohrwiege: dicker Zylinder vor der Blende
      const [sl, sr] = gun.sleeve;
      const s0 = TW(front + 0.08, 0), s1 = TW(front + 0.08 + sl, 0);
      line3(ctx, cam, s0.x, s0.y, bh, s1.x, s1.y, bh, shade(base, 0.9), Math.max(2, sr * 2 * z));
      if (near) line3(ctx, cam, s0.x, s0.y, bh + sr * 0.5 * E, s1.x, s1.y, bh + sr * 0.5 * E, "rgba(255,252,235,0.22)", Math.max(0.8, sr * 0.5 * z));
      const sc = cam.toScreen(s1.x, s1.y, bh);
      ctx.fillStyle = shade(base, 0.7);
      ctx.beginPath();
      ctx.ellipse(sc.x, sc.y, Math.max(1, sr * z * 0.55), Math.max(1, sr * z), 0, 0, Math.PI * 2);
      ctx.fill();
    }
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
    fillPoly(ctx, q, shade(base, 0.6 + 0.62 * Math.max(0, d) - 0.1 * Math.max(0, -d)), "rgba(0,0,0,0.3)", ew);
    if (near && V.grain) grainFill(ctx, 0.14);
  }
  if (!T0.open && near) {
    ctx.strokeStyle = "rgba(255,252,235,0.3)";
    ctx.lineWidth = Math.max(0.8, 0.03 * z);
    ctx.beginPath();
    topS.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
    ctx.closePath();
    ctx.stroke();
  }
  if (T0.open) {
    // offener Turm: Innenraum dunkel, oben Rand
    fillPoly(ctx, topS, "#1c1b18", shade(base, 1.15), Math.max(1, 0.05 * z));
  } else fillPoly(ctx, topS, shade(base, 1.1), "rgba(0,0,0,0.3)", ew);
  if (T0.dome) {
    const dR = ring(T0.top * 0.6, tt + T0.dome * E).map(scr);
    fillPoly(ctx, dR, shade(base, 1.15), "rgba(0,0,0,0.3)", ew);
  }
  if (!behind) drawGun();
  if (T0.screen && !burnt) {
    // Granatgitter: zwei schräge Drahtflächen mit First in Längsrichtung
    const k = T0.top, sh = tt + T0.screen * E;
    const xs = T0.plan.map((p) => p[0]), ys = T0.plan.map((p) => p[1]);
    const fx = Math.max(...xs) * k, bx = Math.min(...xs) * k, sy = Math.max(...ys) * k;
    const rf = TW(fx * 0.85, 0), rb = TW(bx * 0.85, 0);
    for (const side of [-1, 1]) {
      const e0 = TW(fx * 0.7, side * sy), e1 = TW(bx * 0.7, side * sy);
      const q = [cam.toScreen(rf.x, rf.y, sh), cam.toScreen(rb.x, rb.y, sh), cam.toScreen(e1.x, e1.y, tt), cam.toScreen(e0.x, e0.y, tt)];
      fillPoly(ctx, q, "rgba(40,40,36,0.28)", "rgba(25,25,22,0.85)", Math.max(0.7, 0.03 * z));
      if (near) {
        ctx.strokeStyle = "rgba(25,25,22,0.55)";
        ctx.lineWidth = Math.max(0.5, 0.012 * z);
        ctx.beginPath();
        for (let i = 1; i < 6; i++) {
          const f = i / 6;
          const a = { x: q[0].x + (q[1].x - q[0].x) * f, y: q[0].y + (q[1].y - q[0].y) * f }, b = { x: q[3].x + (q[2].x - q[3].x) * f, y: q[3].y + (q[2].y - q[3].y) * f };
          ctx.moveTo(a.x, a.y);
          ctx.lineTo(b.x, b.y);
        }
        for (let i = 1; i < 4; i++) {
          const f = i / 4;
          const a = { x: q[0].x + (q[3].x - q[0].x) * f, y: q[0].y + (q[3].y - q[0].y) * f }, b = { x: q[1].x + (q[2].x - q[1].x) * f, y: q[1].y + (q[2].y - q[1].y) * f };
          ctx.moveTo(a.x, a.y);
          ctx.lineTo(b.x, b.y);
        }
        ctx.stroke();
      }
    }
  }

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
    const open = !burnt && !!u.unbuttoned;
    if (open) {
      // Lukendeckel hochgeklappt nach hinten, Kommandant schaut heraus
      const lr = (cp ? cp.r * 0.75 : 0.22);
      const hb = TW((cp ? cp.x : cx0 - 0.2) - lr * 1.05, cp ? cp.y : 0);
      const ht = tt + (cp ? cp.h * E : 0.01);
      const pts: { x: number; y: number }[] = [];
      for (let k = 0; k <= 10; k++) {
        const a = (k / 10) * Math.PI;
        const q = { x: hb.x + (-bs * Math.cos(a)) * lr * E, y: hb.y + (ba * Math.cos(a)) * lr * E };
        pts.push(cam.toScreen(q.x, q.y, ht + Math.sin(a) * lr * 1.6 * E));
      }
      fillPoly(ctx, pts, shade(base, 0.8), "rgba(0,0,0,0.45)", Math.max(0.6, 0.02 * z));
      const back = hb.x - ba * 0.01 > 0;
      void back;
      ctx.fillStyle = "#0e0d0c";
      const hole = cam.toScreen(hc.x, hc.y, ht);
      ctx.beginPath();
      ctx.ellipse(hole.x, hole.y, lr * z, lr * z * 0.55, 0, 0, Math.PI * 2);
      ctx.fill();
      hatchMan(ctx, cam, hc.x, hc.y, ht - 0.05 * E, aim, u.side, E, performance.now() / 1000, (u.x * 7) | 0);
    } else onGround(ctx, cam, hc.x, hc.y, aim, tt + (cp ? cp.h * E : 0.01), () => {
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
    if (T0.sideHatches) {
      // zweiteilige Seitenluke mit Sehklappe, dazu Sehklappe vorn an der Seite
      const hx0 = cx0 - 0.25, hx1 = cx0 + 0.25, hz0 = tb + T0.h * 0.12 * E, hz1 = tb + T0.h * 0.88 * E;
      const a = TW(hx0, ss * sw * 1.01), b = TW(hx1, ss * sw * 1.01), m = TW((hx0 + hx1) / 2, ss * sw * 1.01);
      const q = [cam.toScreen(a.x, a.y, hz0), cam.toScreen(b.x, b.y, hz0), cam.toScreen(b.x, b.y, hz1), cam.toScreen(a.x, a.y, hz1)];
      fillPoly(ctx, q, "rgba(0,0,0,0.08)", "rgba(0,0,0,0.5)", Math.max(0.7, 0.025 * z));
      line3(ctx, cam, m.x, m.y, hz0, m.x, m.y, hz1, "rgba(0,0,0,0.5)", Math.max(0.7, 0.025 * z));
      const f0 = TW(cx0 + 0.45, ss * sw * 1.01), f1 = TW(cx0 + 0.62, ss * sw * 1.01);
      line3(ctx, cam, f0.x, f0.y, tb + T0.h * 0.62 * E, f1.x, f1.y, tb + T0.h * 0.62 * E, "#121110", Math.max(1, 0.05 * z));
    } else line3(ctx, cam, v0.x, v0.y, tb + T0.h * 0.6 * E, v1.x, v1.y, tb + T0.h * 0.6 * E, "#121110", Math.max(1, 0.05 * z));
    if (S.rivets) {
      ctx.fillStyle = "rgba(20,20,18,0.55)";
      for (let k = -3; k <= 3; k++) {
        const w = TW(cx0 + k * 0.16, ss * sideW * T0.top * 0.98);
        const c = cam.toScreen(w.x, w.y, tt - 0.05 * E);
        ctx.fillRect(c.x - 0.6, c.y - 0.6, Math.max(1, 0.035 * z), Math.max(1, 0.035 * z));
      }
    }
    if (!burnt && u.side === "DE") {
      // auf der Turmseite: die Seite neigt sich mit dem Dachfaktor nach innen
      const hc0 = tb + T0.h * 0.48 * E;
      const r = Math.min(0.24, T0.h * 0.34);
      cross(ctx, (a, b) => {
        const yw = ss * sideW * (1 - (1 - T0.top) * (0.48 + b / T0.h)) * 1.02;
        const q = TW(cx0 - 0.25 + a, yw);
        return cam.toScreen(q.x, q.y, hc0 + b * E);
      }, r, z);
    }
  }
  // Antenne an der Wanne
  if (S.antenna && !burnt && z > 5) {
    const [ax, ay, ah] = S.antenna;
    const an = F.W(ax, ay);
    line3(ctx, cam, an.x, an.y, ah * E, an.x - F.ca * 0.4 * E, an.y - F.sa * 0.4 * E, (ah + 2) * E, "rgba(30,30,28,0.8)", Math.max(0.6, 0.025 * z));
  }
  if (firing && !burnt) {
    const tp = cam.toScreen(TW(front + gl + 0.4, 0).x, TW(front + gl + 0.4, 0).y, bh);
    flash(ctx, tp.x, tp.y, (bore > 0.09 ? 1.5 : 1.1) * z);
  }
}

const PARTCOL: Record<string, string> = { metal: "#3d3a35", rust: "#3f3832", rubber: "#1c1a17", wood: "#6f5a3c", glass: "#26303a", lamp: "#4a4a44" };

/** Anbauteile, nach Tiefe sortiert */
function drawParts(ctx: CanvasRenderingContext2D, cam: Camera, F: ReturnType<typeof frame>, T: ReturnType<typeof tools>, parts: Part[], base: string, z: number, near: boolean, burnt: boolean, side: string, which: "far" | "near") {
  const col = (c?: string) => {
    if (burnt) return "#2b2622";
    if (!c || c === "body") return base;
    if (c === "dark") return shade(base, 0.55);
    if (c === "canvas") return side === "DE" ? "#6c6a55" : "#7a7553";
    return PARTCOL[c] ?? base;
  };
  const cen = (p: Part) => {
    if (p.t === "cyly") return [p.x, (p.y[0] + p.y[1]) / 2];
    if (p.t === "prof") return [p.prof.reduce((a, q) => a + q[0], 0) / p.prof.length, (p.y[0] + p.y[1]) / 2];
    return [(p.x[0] + p.x[1]) / 2, (p.y[0] + p.y[1]) / 2];
  };
  // Teile auf der abgewandten Seite vor dem Aufbau zeichnen, die übrigen danach
  const isFar = (p: Part) => cen(p)[1] * F.side < -0.25;
  const sorted = parts.filter((p) => isFar(p) === (which === "far")).map((p) => { const [x, y] = cen(p); const w = F.W(x, y); return { p, d: cam.depth(w.x, w.y) }; }).sort((a, b) => a.d - b.d);
  const ew = Math.max(0.5, 0.025 * z);
  for (const { p } of sorted) {
    if (p.t === "box") {
      T.extrude(ctx, [[p.x[0], p.h[0]], [p.x[1], p.h[0]], [p.x[1], p.h[1]], [p.x[0], p.h[1]]], p.y[0], p.y[1], col(p.c));
    } else if (p.t === "prof") {
      T.extrude(ctx, p.prof, p.y[0], p.y[1], col(p.c));
    } else if (p.t === "cyly") {
      const pr: V2[] = [];
      for (let k = 0; k < 10; k++) { const a = (k / 10) * Math.PI * 2; pr.push([p.x + Math.cos(a) * p.r, p.h + Math.sin(a) * p.r]); }
      T.extrude(ctx, pr, p.y[0], p.y[1], col(p.c), false);
    } else if (p.t === "hatch") {
      if (!near) continue;
      const q = [T.P(p.x[0], p.y[0], p.h), T.P(p.x[1], p.y[0], p.h), T.P(p.x[1], p.y[1], p.h), T.P(p.x[0], p.y[1], p.h)];
      fillPoly(ctx, q, shade(base, 0.92), "rgba(0,0,0,0.5)", ew);
      const a = T.P(p.x[0] + (p.x[1] - p.x[0]) * 0.15, (p.y[0] + p.y[1]) / 2, p.h), b = T.P(p.x[0] + (p.x[1] - p.x[0]) * 0.15, p.y[1] - (p.y[1] - p.y[0]) * 0.1, p.h);
      line3s(ctx, a, b, "rgba(0,0,0,0.45)", Math.max(1, 0.04 * z));
    } else if (p.t === "grill") {
      if (!near || !p.n) continue;
      // Gitterfeld: Rahmen und feine Lamellen
      const hh = p.h + 0.005;
      fillPoly(ctx, [T.P(p.x[0], p.y[0], hh), T.P(p.x[1], p.y[0], hh), T.P(p.x[1], p.y[1], hh), T.P(p.x[0], p.y[1], hh)], "rgba(0,0,0,0.12)", "rgba(0,0,0,0.38)", Math.max(0.6, 0.025 * z));
      ctx.strokeStyle = "rgba(0,0,0,0.22)";
      ctx.lineWidth = Math.max(0.5, 0.015 * z);
      ctx.beginPath();
      const m = p.n * 2;
      for (let k = 1; k < m; k++) {
        const x = p.x[0] + ((p.x[1] - p.x[0]) * k) / m;
        const a = T.P(x, p.y[0] + 0.05, hh), b = T.P(x, p.y[1] - 0.05, hh);
        ctx.moveTo(a.x, a.y);
        ctx.lineTo(b.x, b.y);
      }
      ctx.stroke();
    }
  }
}

/** Rad-Fahrzeuge (Panzerspähwagen, Lastwagen) aus vehiclegeo.json */
function drawWheeled(ctx: CanvasRenderingContext2D, cam: Camera, u: VehState, F: ReturnType<typeof frame>, G: WheeledSpec, E: number, aim: number, firing: boolean, burnt: boolean, near: boolean, z: number, hull: string, dark: string, t: number) {
  const base = burnt ? "#2b2622" : hull;
  const T = tools(cam, F, E);
  const sd = F.side;
  const Wh = G.wheels;
  const rubber = burnt ? "#141210" : "#1c1a17";
  const rim = burnt ? "#2b2622" : shade(base, 1.0);
  const col = (c?: string) => {
    if (burnt) return "#2b2622";
    if (!c || c === "body") return base;
    if (c === "dark") return shade(base, 0.55);
    if (c === "canvas") return u.side === "DE" ? "#6c6a55" : "#7a7553";
    return PARTCOL[c] ?? base;
  };
  const inner = Wh.gauge / 2 - Wh.w / 2;
  const nn = near ? 18 : 10;
  const rot = (u.odo ?? (u.moving ? t * 6 : 0)) / E / Wh.r;
  // Rad: Reifen mit Lauffläche, Felge, Nabe; s = Seite, y = Mitte des Reifens
  const tyre = (x: number, y: number, s: number, visibleOuter: boolean) => {
    const yo = y + s * Wh.w / 2, yi = y - s * Wh.w / 2;
    T.disc(ctx, x, yi, Wh.r, Wh.r, "#121110", nn);
    // Lauffläche als Band zwischen innen und aussen
    const n = 16;
    for (let k = 0; k < n; k++) {
      const a0 = (k / n) * Math.PI * 2, a1 = ((k + 1) / n) * Math.PI * 2;
      const q = [T.P(x + Math.cos(a0) * Wh.r, yo, Wh.r + Math.sin(a0) * Wh.r), T.P(x + Math.cos(a1) * Wh.r, yo, Wh.r + Math.sin(a1) * Wh.r), T.P(x + Math.cos(a1) * Wh.r, yi, Wh.r + Math.sin(a1) * Wh.r), T.P(x + Math.cos(a0) * Wh.r, yi, Wh.r + Math.sin(a0) * Wh.r)];
      fillPoly(ctx, q, k % 2 ? rubber : "#24211d");
    }
    if (!visibleOuter) return;
    T.disc(ctx, x, yo, Wh.r, Wh.r, rubber, nn);
    T.disc(ctx, x, yo + s * 0.01, Wh.r, Wh.r * 0.6, T.shadeN(rim, 0, s, 0), nn);
    T.disc(ctx, x, yo + s * 0.03, Wh.r, Wh.r * 0.22, shade(rim, 0.75), 10);
    if (near) {
      ctx.fillStyle = "rgba(0,0,0,0.5)";
      for (let k = 0; k < 6; k++) {
        const a = (k / 6) * Math.PI * 2 + rot;
        const c = T.P(x + Math.cos(a) * Wh.r * 0.4, yo + s * 0.02, Wh.r + Math.sin(a) * Wh.r * 0.4);
        ctx.fillRect(c.x - 0.5, c.y - 0.5, Math.max(1, 0.035 * z), Math.max(1, 0.035 * z));
      }
    }
  };
  const wheelsOn = (s: number) => {
    Wh.axles.forEach((x, i) => {
      const y = s * Wh.gauge / 2;
      if (Wh.dual[i]) tyre(x, y - s * Wh.w * 1.05, s, false);
      tyre(x, y, s, s === sd);
    });
  };
  if (Wh.list) {
    // frei gesetzte Räder und Blöcke (Krad mit Seitenwagen): von der fernen zur nahen Seite
    const els: { y: number; f: () => void }[] = [];
    for (const [x, y] of Wh.list) els.push({ y, f: () => tyre(x, y, y >= 0 ? 1 : -1, true) });
    for (const b of G.blocks) {
      const [y0, y1] = b.y ?? [-b.hw, b.hw];
      els.push({ y: (y0 + y1) / 2, f: () => T.extrude(ctx, b.prof, y0, y1, col(b.c), true, b.taper) });
    }
    els.sort((a, b) => a.y * sd - b.y * sd);
    for (const e of els) e.f();
    if (G.parts) { drawParts(ctx, cam, F, T, G.parts, base, z, near, burnt, u.side, "far"); drawParts(ctx, cam, F, T, G.parts, base, z, near, burnt, u.side, "near"); }
    return;
  }
  // ferne Räder, Innenteile, nahe Räder, Aufbau
  wheelsOn(-sd);
  const sortBlocks = (bs: WheeledSpec["blocks"]) => [...bs].sort((a, b) => {
    const ca = a.prof.reduce((q, p) => q + p[0], 0) / a.prof.length, cb = b.prof.reduce((q, p) => q + p[0], 0) / b.prof.length;
    return F.rearVisible ? cb - ca : ca - cb;
  });
  const isInner = (b: WheeledSpec["blocks"][number]) => Math.max(b.hw, b.top ?? 0) < inner - 0.02;
  for (const b of sortBlocks(G.blocks.filter(isInner))) T.extrude(ctx, b.prof, -b.hw, b.hw, col(b.c), true, b.top !== undefined ? [-b.top, b.top] : undefined);
  if (G.parts) drawParts(ctx, cam, F, T, G.parts, base, z, near, burnt, u.side, "far");
  wheelsOn(sd);
  for (const b of sortBlocks(G.blocks.filter((b) => !isInner(b)))) T.extrude(ctx, b.prof, -b.hw, b.hw, col(b.c), true, b.top !== undefined ? [-b.top, b.top] : undefined);
  if (G.parts) drawParts(ctx, cam, F, T, G.parts, base, z, near, burnt, u.side, "near");
  // Balkenkreuz bzw. keine Kennung bei Lastwagen
  if (near && !burnt && u.side === "DE" && G.turret) {
    const b = G.blocks[G.blocks.length - 1];
    const hh = (Math.min(...b.prof.map((p) => p[1])) + Math.max(...b.prof.map((p) => p[1]))) / 2;
    const yy = sd * ((b.hw + (b.top ?? b.hw)) / 2 + 0.02);
    cross(ctx, (a, c) => T.P(-1.3 + a, yy, hh + c), 0.22, z);
  }
  if (G.turret) drawTurret(ctx, cam, u, F, G.turret, E, aim, firing, burnt, near, z, base, dark, G.turret.z, { antenna: G.antenna });
  else if (G.antenna && !burnt && z > 5) {
    const an = F.W(G.antenna[0], G.antenna[1]);
    line3(ctx, cam, an.x, an.y, G.antenna[2] * E, an.x - F.ca * 0.4 * E, an.y - F.sa * 0.4 * E, (G.antenna[2] + 1.8) * E, "rgba(30,30,28,0.8)", Math.max(0.6, 0.025 * z));
  }
}

/** Geschütz nach vehiclegeo.json; Rückgabe false, wenn es keine Daten gibt */
export interface GunState {
  def: UnitDef;
  side: Nation;
  x: number;
  y: number;
  heading: number;
  moving?: boolean;
  limbered?: boolean;
  limberLeft?: number;
  limbering?: boolean;
  aimEl?: number;
  lastFired?: number;
  odo?: number;
}

/** Anteil Marschlage 0..1 (1 = aufgeprotzt: Holme geschlossen, Rohr nach hinten) */
export function gunFold(u: GunState): number {
  const lim = drive(u.def.id)?.limber ?? 0;
  if (u.limbered) return 1;
  if ((u.limberLeft ?? 0) > 0 && lim > 0) {
    const r = Math.min(1, (u.limberLeft ?? 0) / lim);
    return u.limbering ? 1 - r : r;
  }
  return 0;
}

export function drawGunModel(ctx: CanvasRenderingContext2D, cam: Camera, u: GunState, aim0: number, firing: boolean, E: number, time = 0): boolean {
  const G = GSPECS[u.def.id];
  if (!G) return false;
  const dr = drive(u.def.id);
  const fold = gunFold(u);
  // aufgeprotzt zeigen die Holme in Fahrtrichtung; beim Auf- und Abprotzen schwenkt die Bedienung das Geschütz herum
  const tow = u.heading + Math.PI;
  let dA = tow - aim0;
  while (dA > Math.PI) dA -= 2 * Math.PI;
  while (dA < -Math.PI) dA += 2 * Math.PI;
  const aim = aim0 + dA * Math.min(1, fold * 1.6);
  const F = frame({ ...u, heading: aim } as VehState, E);
  const T = tools(cam, F, E);
  const z = cam.zoom * E;
  const near = z > 7;
  const base = PAL[u.side].gun;
  const metal = shade(base, 0.7);
  const wood = "#6b5135";
  const sd = F.side;
  const W = G.wheels, B = G.barrel, TR = G.trail, SH = G.shield;
  const towed = fold > 0.4;
  const facing = F.ca * V.x + F.sa * V.y > 0; // Mündung zum Betrachter
  const spread = 1 - Math.min(1, fold * 1.4);
  const wrot = (u.odo ?? 0) / E / W.r;
  // Rohrrücklauf: schlagartig zurück, dann langsam vor
  const since = time - (u.lastFired ?? -99);
  const rl = dr?.recoil ?? 0.3;
  const rec = since < 0 || since > 2.5 ? 0 : since < 0.06 ? rl * (since / 0.06) : rl * Math.exp(-(since - 0.06) * 2.4);
  // Schatten
  onGround(ctx, cam, u.x + 0.5 * E, u.y + 0.4 * E, aim, 0, () => {
    ctx.fillStyle = "rgba(15,20,12,0.22)";
    ctx.beginPath();
    ctx.ellipse(-TR.len * 0.4 * E, 0, (TR.len * 0.55 + 0.35) * E, (W.y + 0.15) * E, 0, 0, Math.PI * 2);
    ctx.fill();
  });
  const wheel = (s: number) => {
    const y = s * W.y, yo = y + s * W.w / 2, yi = y - s * W.w / 2;
    const tyreCol = W.tyre === "steel" ? "#3a3835" : "#1c1a17";
    T.disc(ctx, 0, yi, W.r, W.r, "#141210", near ? 18 : 10);
    T.disc(ctx, 0, yo, W.r, W.r, tyreCol, near ? 18 : 10);
    if (W.spokes) {
      T.disc(ctx, 0, yo + s * 0.005, W.r, W.r * 0.9, wood, near ? 18 : 10);
      T.disc(ctx, 0, yo + s * 0.006, W.r, W.r * 0.8, "rgba(20,16,10,0.85)", near ? 18 : 10);
      ctx.strokeStyle = shade(wood, 1.1);
      ctx.lineWidth = Math.max(1, 0.035 * z);
      ctx.beginPath();
      for (let k = 0; k < W.spokes; k++) {
        const a = (k / W.spokes) * Math.PI * 2 + wrot;
        const p0 = T.P(Math.cos(a) * W.r * 0.15, yo + s * 0.01, W.r + Math.sin(a) * W.r * 0.15), p1 = T.P(Math.cos(a) * W.r * 0.82, yo + s * 0.01, W.r + Math.sin(a) * W.r * 0.82);
        ctx.moveTo(p0.x, p0.y);
        ctx.lineTo(p1.x, p1.y);
      }
      ctx.stroke();
      T.disc(ctx, 0, yo + s * 0.03, W.r, W.r * 0.16, metal, 10);
    } else {
      T.disc(ctx, 0, yo + s * 0.01, W.r, W.r * 0.68, T.shadeN(base, 0, s, 0), near ? 16 : 10);
      if (near) for (let k = 0; k < 6; k++) {
        const a = (k / 6) * Math.PI * 2;
        T.disc(ctx, Math.cos(a) * W.r * 0.4, yo + s * 0.015, W.r + Math.sin(a) * W.r * 0.4, W.r * 0.08, shade(base, 0.6), 6);
      }
      T.disc(ctx, 0, yo + s * 0.03, W.r, W.r * 0.2, metal, 10);
    }
  };
  const trails = () => {
    const h0 = G.axle.h * 0.9;
    const endH = TR.t * 0.6 + (0.35 - TR.t * 0.6) * Math.min(1, fold * 1.4);
    const L = TR.len;
    if (TR.kind === "split") {
      for (const s of [-1, 1]) {
        const ey = s * (0.13 + ((TR.spread ?? 0.8) - 0.13) * spread);
        T.beam(ctx, [TR.x0, s * 0.12, h0], [TR.x0 - L, ey, endH], TR.w / 2, TR.t / 2, base);
        if (TR.spade && !towed) T.hexa(ctx, [[TR.x0 - L - 0.05, ey - 0.15, 0], [TR.x0 - L + 0.08, ey - 0.15, 0], [TR.x0 - L + 0.08, ey + 0.15, 0], [TR.x0 - L - 0.05, ey + 0.15, 0], [TR.x0 - L - 0.05, ey - 0.15, 0.3], [TR.x0 - L + 0.08, ey - 0.15, 0.3], [TR.x0 - L + 0.08, ey + 0.15, 0.3], [TR.x0 - L - 0.05, ey + 0.15, 0.3]], metal);
        if (TR.pads && near) T.beam(ctx, [TR.x0 - L * 0.5, ey * 0.5 + s * 0.06, (h0 + endH) / 2 + 0.06], [TR.x0 - L * 0.75, ey * 0.75 + s * 0.06, (h0 + endH) * 0.35 + 0.06], 0.08, 0.04, "#5a4a32");
      }
    } else {
      T.beam(ctx, [TR.x0, 0, h0], [TR.x0 - L, 0, endH], TR.w / 2, TR.t / 2, base);
      if (TR.spade) T.hexa(ctx, [[TR.x0 - L - 0.08, -0.25, 0], [TR.x0 - L + 0.05, -0.25, 0], [TR.x0 - L + 0.05, 0.25, 0], [TR.x0 - L - 0.08, 0.25, 0], [TR.x0 - L - 0.08, -0.25, 0.35], [TR.x0 - L + 0.05, -0.25, 0.35], [TR.x0 - L + 0.05, 0.25, 0.35], [TR.x0 - L - 0.08, 0.25, 0.35]], metal);
    }
  };
  const el = Math.max((B.elev * Math.PI) / 180, u.aimEl ?? 0) * spread;
  const ce = Math.cos(el), se = Math.sin(el);
  /** Punkt auf der Seelenachse; r = Rücklauf (nur Rohr und Verschluss) */
  const bp = (x: number, r = 0): [number, number, number] => [(x - r) * ce, 0, B.h + (x - r) * se];
  const gunRear = () => {
    const [c0, c1, cr] = B.cradle;
    const a = bp(c0), b = bp(c1);
    T.beam(ctx, [a[0], 0, a[2] - B.od * 0.6], [b[0], 0, b[2] - B.od * 0.6], cr, cr * 0.8, shade(base, 0.9));
    // Verschluss
    const r0 = bp(B.x0 - 0.05, rec), r1 = bp(B.x0 + 0.22, rec);
    T.beam(ctx, r0, r1, B.od * 0.9, B.od * 0.9, shade(base, 0.8));
  };
  const barrel = (from: number) => {
    const a = bp(Math.max(B.x0, from), from > B.x0 ? 0 : rec), m = bp(B.x0 + B.len, rec);
    const pa = T.P(...a), pm = T.P(...m);
    line3s(ctx, pa, pm, shade(base, 0.75), Math.max(1.5, B.od * z));
    if (near) line3s(ctx, T.P(a[0], 0, a[2] + B.od * 0.3), T.P(m[0], 0, m[2] + B.od * 0.3), "rgba(255,252,235,0.2)", Math.max(0.7, B.od * 0.25 * z));
    const mz = T.P(m[0] + 0.02, 0, m[2]);
    ctx.fillStyle = "#161512";
    ctx.beginPath();
    ctx.arc(mz.x, mz.y, Math.max(1, B.bore * 0.5 * z), 0, Math.PI * 2);
    ctx.fill();
    return m;
  };
  const shield = () => {
    const h0 = Math.min(...SH.prof.map((p) => p[1]));
    const pts = SH.prof.map(([y, h]) => T.P(SH.x - SH.lean * (h - h0), y, h));
    const col = shade(base, facing ? 1.0 : 0.78);
    fillPoly(ctx, pts, col, "rgba(0,0,0,0.45)", Math.max(0.6, 0.03 * z));
    if (near) {
      // Schildrand und Nieten
      ctx.fillStyle = "rgba(0,0,0,0.35)";
      for (const [y, h] of SH.prof) {
        const c = T.P(SH.x - SH.lean * (h - h0) + (facing ? 0.01 : -0.01), y * 0.92, h0 + (h - h0) * 0.92);
        ctx.fillRect(c.x - 0.6, c.y - 0.6, Math.max(1, 0.03 * z), Math.max(1, 0.03 * z));
      }
    }
  };
  const axle = () => T.beam(ctx, [0, -W.y, G.axle.h], [0, W.y, G.axle.h], G.axle.w, G.axle.w, metal);
  wheel(-sd);
  if (facing) {
    trails();
    axle();
    gunRear();
    barrel(B.x0);
    shield();
    const m = barrel(SH.x);
    if (firing) { const t = T.P(m[0] + 0.4, 0, m[2]); flash(ctx, t.x, t.y, (B.bore > 0.07 ? 1.5 : 1.0) * z); }
  } else {
    const m = barrel(SH.x);
    if (firing) { const t = T.P(m[0] + 0.4, 0, m[2]); flash(ctx, t.x, t.y, (B.bore > 0.07 ? 1.5 : 1.0) * z); }
    shield();
    axle();
    gunRear();
    barrel(B.x0);
    trails();
  }
  wheel(sd);
  // Protze (Munitionswagen) zwischen Geschütz und Pferden
  if (dr?.team && dr.team !== "truck" && fold > 0.5) {
    const lx = TR.x0 - TR.len - 1.25;
    const lr = 0.62;
    for (const s of [-sd, sd]) {
      if (s === sd) T.hexa(ctx, [[lx - 0.5, -0.6, 0.55], [lx + 0.5, -0.6, 0.55], [lx + 0.5, 0.6, 0.55], [lx - 0.5, 0.6, 0.55], [lx - 0.5, -0.55, 1.15], [lx + 0.5, -0.55, 1.15], [lx + 0.5, 0.55, 1.15], [lx - 0.5, 0.55, 1.15]], shade(base, 0.92));
      T.disc(ctx, lx, s * 0.78, lr, lr, "#3a3835", 12);
      T.disc(ctx, lx, s * 0.79, lr, lr * 0.82, wood, 12);
      ctx.strokeStyle = shade(wood, 0.6);
      ctx.lineWidth = Math.max(0.8, 0.03 * z);
      ctx.beginPath();
      for (let k = 0; k < 10; k++) {
        const a = (k / 10) * Math.PI * 2 + (u.odo ?? 0) / E / lr;
        const p0 = T.P(lx, s * 0.8, lr), p1 = T.P(lx + Math.cos(a) * lr * 0.8, s * 0.8, lr + Math.sin(a) * lr * 0.8);
        ctx.moveTo(p0.x, p0.y);
        ctx.lineTo(p1.x, p1.y);
      }
      ctx.stroke();
    }
    // Deichsel nach vorn zu den Pferden
    line3s(ctx, T.P(lx - 0.5, 0, 0.75), T.P(lx - 3.2, 0, 0.9), wood, Math.max(1, 0.07 * z));
  }
  return true;
}

/** Zugmittel eines aufgeprotzten Geschützes: Lage der Pferdepaare bzw. des Wagens (Welt), Blickrichtung */
export function gunTeam(u: GunState, Eg: number, Em: number): { kind: "horse" | "truck"; x: number; y: number; face: number }[] {
  const dr = drive(u.def.id);
  const G = GSPECS[u.def.id];
  if (!dr?.team || !G || gunFold(u) <= 0.5) return [];
  const ca = Math.cos(u.heading), sa = Math.sin(u.heading);
  const hook = (G.trail.len - G.trail.x0) * Eg; // Holmende vor der Achse in Fahrtrichtung
  const out: { kind: "horse" | "truck"; x: number; y: number; face: number }[] = [];
  if (dr.team === "truck") {
    const d = hook + 3.2 * Eg;
    out.push({ kind: "truck", x: u.x + ca * d, y: u.y + sa * d, face: u.heading });
    return out;
  }
  const pairs = dr.team === "horse6" ? 3 : 1;
  const d0 = hook + 1.25 * Eg + 0.6 * Eg + 1.4 * Em;
  for (let k = 0; k < pairs; k++) {
    const d = d0 + k * 2.6 * Em;
    for (const s of [-1, 1]) out.push({ kind: "horse", x: u.x + ca * d - sa * s * 0.42 * Em, y: u.y + sa * d + ca * s * 0.42 * Em, face: u.heading });
  }
  return out;
}

/** Granatwerfer nach vehiclegeo.json */
export function drawMortarModel(ctx: CanvasRenderingContext2D, cam: Camera, u: { def: UnitDef; side: Nation; x: number; y: number; aimEl?: number }, aim: number, firing: boolean, E: number): boolean {
  const M = MSPECS[u.def.id];
  if (!M) return false;
  const F = frame({ ...u, heading: aim } as VehState, E);
  const T = tools(cam, F, E);
  const z = cam.zoom * E;
  const base = PAL[u.side].gun;
  const { w, l, t } = M.base;
  T.hexa(ctx, [[-l / 2, -w / 2, 0], [l / 2, -w / 2, 0], [l / 2, w / 2, 0], [-l / 2, w / 2, 0], [-l / 2, -w / 2, t], [l / 2, -w / 2, t], [l / 2, w / 2, t], [-l / 2, w / 2, t]], shade(base, 0.85));
  const a = (u.aimEl ?? 0) > 0.6 ? u.aimEl! : (M.tube.angle * Math.PI) / 180;
  const top: [number, number, number] = [Math.cos(a) * M.tube.len, 0, t + Math.sin(a) * M.tube.len];
  const at: [number, number, number] = [top[0] * M.bipod.at, 0, t + (top[2] - t) * M.bipod.at];
  const legs = () => {
    for (const s of [-1, 1]) line3s(ctx, T.P(...at), T.P(M.bipod.x, s * M.bipod.spread, 0), shade(base, 0.7), Math.max(1, 0.035 * z));
    // Richtaufsatz und Querstange
    line3s(ctx, T.P(M.bipod.x * 0.85, -M.bipod.spread * 0.7, 0.25), T.P(M.bipod.x * 0.85, M.bipod.spread * 0.7, 0.25), shade(base, 0.7), Math.max(0.8, 0.025 * z));
    T.beam(ctx, [at[0] - 0.05, 0, at[2] - 0.06], [at[0] + 0.05, 0, at[2] - 0.06], 0.1, 0.05, shade(base, 0.8));
  };
  const tube = () => {
    line3s(ctx, T.P(0, 0, t), T.P(...top), shade(base, 0.8), Math.max(1.5, M.tube.od * z));
    const m = T.P(...top);
    ctx.fillStyle = "#151411";
    ctx.beginPath();
    ctx.arc(m.x, m.y, Math.max(1, M.tube.od * 0.4 * z), 0, Math.PI * 2);
    ctx.fill();
    if (firing) flash(ctx, m.x, m.y - 0.2 * z, 0.9 * z);
  };
  if (F.ca * V.x + F.sa * V.y > 0) { tube(); legs(); } else { legs(); tube(); }
  return true;
}

/** Krad mit Seitenwagen nach vehiclegeo.json */
export function drawBikeModel(ctx: CanvasRenderingContext2D, cam: Camera, u: { def: UnitDef; side: Nation; x: number; y: number; heading: number; moving?: boolean }, E: number, t: number) {
  const G = WSPECS[u.def.id] ?? WSPECS.de_krad;
  if (!G) return;
  const F = frame(u as VehState, E);
  const z = cam.zoom * E;
  drawWheeled(ctx, cam, u as VehState, F, G, E, u.heading, false, false, z > 7, z, PAL[u.side].gun, PAL[u.side].dark, t);
}

/** Pferd: Rumpf, Hals und Kopf als Seitenrisse, in Schichten quer gestapelt und zur Mitte gerundet; Beine mit Gelenk */
const HORSE = (GEO as unknown as { _pferd: { body: V2[]; neck: V2[]; bodyHW: number; neckHW: number; legs: number[]; legY: number } })._pferd;
const HORSE_BODY = HORSE.body, HORSE_NECK = HORSE.neck;
export function drawHorseModel(ctx: CanvasRenderingContext2D, cam: Camera, x: number, y: number, face: number, col: string, k: number, moving: boolean, E: number) {
  const F = frame({ x, y, heading: face } as VehState, E);
  const T = tools(cam, F, E);
  const z = cam.zoom * E;
  const now = performance.now() / 1000;
  const ph = now * (moving ? 7 : 0) + k;
  const legs = (s: number) => {
    for (const [lx, o] of [[HORSE.legs[0], 0], [HORSE.legs[1], Math.PI]] as [number, number][]) {
      const sw = moving ? Math.sin(ph + o + (s > 0 ? Math.PI / 2 : 0)) * 0.22 : 0;
      const knee: [number, number, number] = [lx + sw * 0.5 + (lx < 0 ? -0.08 : 0), s * 0.16, 0.5];
      T.beam(ctx, [lx, s * 0.16, 1.0], knee, 0.07, 0.07, shade(col, s === F.side ? 0.92 : 0.7));
      T.beam(ctx, knee, [lx + sw, s * 0.16, 0.08], 0.04, 0.045, shade(col, s === F.side ? 0.85 : 0.62));
      const hoof = T.P(lx + sw, s * 0.16, 0.04);
      ctx.fillStyle = "#1d1814";
      ctx.fillRect(hoof.x - 0.06 * z, hoof.y - 0.05 * z, 0.12 * z, 0.07 * z);
    }
  };
  onGround(ctx, cam, x + 0.5 * E, y + 0.4 * E, face, 0, () => {
    ctx.fillStyle = "rgba(15,20,12,0.3)";
    ctx.beginPath();
    ctx.ellipse(0, 0, 1.25 * E, 0.4 * E, 0, 0, Math.PI * 2);
    ctx.fill();
  });
  const loft = (prof: V2[], hw: number, c: string) => {
    const cx = prof.reduce((a, p) => a + p[0], 0) / prof.length, ch = prof.reduce((a, p) => a + p[1], 0) / prof.length;
    const n = 6;
    const sd = F.side;
    // von der fernen zur nahen Seite; die Mittelschicht zuletzt hell, damit der Körper rund wirkt
    for (let i = 0; i <= n; i++) {
      const t = -1 + (2 * i) / n;
      const yy = -sd * t * hw;
      const f = 0.6 + 0.4 * Math.sqrt(Math.max(0, 1 - t * t));
      const pts = prof.map(([px, ph2]) => T.P(cx + (px - cx) * (0.9 + 0.1 * f), yy, ch + (ph2 - ch) * f));
      for (const q of pts) T.seen.push(q);
      fillPoly(ctx, pts, shade(c, 0.62 + 0.42 * Math.max(0, -t * 0.4 + 0.6 * f)));
    }
  };
  legs(-F.side);
  const headFirst = F.ca * V.x + F.sa * V.y < 0; // Kopf vom Betrachter weg: Kopf zuerst
  if (headFirst) loft(HORSE_NECK, HORSE.neckHW, col);
  // Schweif auf der fernen Seite des Rumpfs
  const tw = moving ? Math.sin(ph * 0.5) * 0.08 : 0;
  line3s(ctx, T.P(-0.98, 0, 1.4), T.P(-1.15, tw, 0.72), "#1e1611", Math.max(1, 0.08 * z));
  loft(HORSE_BODY, HORSE.bodyHW, col);
  if (!headFirst) loft(HORSE_NECK, HORSE.neckHW, col);
  // Mähne
  line3s(ctx, T.P(0.62, 0, 1.56), T.P(1.2, 0, 1.8), "#1e1611", Math.max(1, 0.06 * z));
  // Sattel mit Decke
  T.hexa(ctx, [[-0.36, -0.31, 1.32], [0.2, -0.31, 1.32], [0.2, 0.31, 1.32], [-0.36, 0.31, 1.32], [-0.36, -0.24, 1.48], [0.2, -0.24, 1.48], [0.2, 0.24, 1.48], [-0.36, 0.24, 1.48]], "#3a2a1c");
  legs(F.side);
}
