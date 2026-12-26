/**
 * Zusammenstösse: Fahrzeuge und Geschütze sind Kapseln (Rumpflänge × Breite), Soldaten und Pferde Kreise.
 * Niemand fährt oder läuft durch einen anderen hindurch:
 *  - Fahrzeuge schauen voraus, bremsen hinter einem Hindernis, warten kurz und weichen dann rechts aus.
 *  - Überlappungen werden aufgelöst; schwere Fahrzeuge werden kaum verschoben, Soldaten treten zur Seite.
 *  - Männer halten untereinander Abstand, Pferde mehr.
 * Massstab: Fahrzeuge erscheinen im Bild vergrössert (E_VEH 1,4–2,3); die Kollision rechnet mit COLL_E.
 */
import type { Soldier } from "./soldiers";
import { SPEED_FACTOR, terrainAt, type GameMap, type House } from "./map";

/** Vergrösserung der Fahrzeugmasse für die Kollision (Mitte der Bildmassstäbe) */
export const COLL_E = 1.7;
/** Pferd und Mann (Radius in m, wie gross sie im Bild etwa erscheinen) */
export const R_MAN = 0.55;
export const R_HORSE = 1.35;

export interface Body {
  id: number;
  x: number;
  y: number;
  heading: number;
  /** halbe Länge der Mittellinie und Radius */
  a: number;
  r: number;
  /** Masse für das Auflösen: Panzer schwer, Lastwagen leichter */
  m: number;
}

interface CollUnit {
  id: number;
  x: number;
  y: number;
  heading: number;
  armored: boolean;
  lorry: string | null;
  dead: boolean;
  moving: boolean;
  v: number;
  side: string;
  men: Soldier[];
  def: { mobility: string; look: { kind: string; len?: number; wid?: number }; category: string };
}

export function isVehicleUnit(u: CollUnit) {
  return u.armored || u.lorry !== null || (u.def.mobility === "wheel" && u.def.look.kind !== "moto");
}

export function bodyOf(u: CollUnit): Body | null {
  if (isVehicleUnit(u)) {
    const L = (u.def.look.len ?? 4.5) * COLL_E, W = (u.def.look.wid ?? 2.2) * COLL_E;
    const r = W / 2;
    return { id: u.id, x: u.x, y: u.y, heading: u.heading, a: Math.max(0, L / 2 - r), r, m: u.armored ? 3 : 1.5 };
  }
  if (u.def.mobility === "towed") {
    // Geschütz: Holme und Rohr; schmaler Körper entlang der Lafette
    const k = u.def.look.kind;
    const L = (k === "howitzer" || k === "fieldgun" ? 5.5 : 3.2) * COLL_E * 0.75;
    return { id: u.id, x: u.x, y: u.y, heading: u.heading, a: L / 2 - 0.7, r: 0.9 * COLL_E, m: 2 };
  }
  return null;
}

/** nächster Abstand zweier Strecken (Mittellinien der Kapseln), mit den Punkten */
function segDist(ax: number, ay: number, bx: number, by: number, cx: number, cy: number, dx: number, dy: number) {
  const ux = bx - ax, uy = by - ay, vx = dx - cx, vy = dy - cy, wx = ax - cx, wy = ay - cy;
  const a = ux * ux + uy * uy, b = ux * vx + uy * vy, c = vx * vx + vy * vy, d = ux * wx + uy * wy, e = vx * wx + vy * wy;
  const D = a * c - b * b;
  let sN, sD = D, tN, tD = D;
  if (D < 1e-9) {
    sN = 0; sD = 1; tN = e; tD = c;
  } else {
    sN = b * e - c * d;
    tN = a * e - b * d;
    if (sN < 0) { sN = 0; tN = e; tD = c; } else if (sN > sD) { sN = sD; tN = e + b; tD = c; }
  }
  if (tN < 0) {
    tN = 0;
    if (-d < 0) sN = 0; else if (-d > a) sN = sD; else { sN = -d; sD = a; }
  } else if (tN > tD) {
    tN = tD;
    if (-d + b < 0) sN = 0; else if (-d + b > a) sN = sD; else { sN = -d + b; sD = a; }
  }
  const sc = Math.abs(sN) < 1e-9 ? 0 : sN / (sD || 1), tc = Math.abs(tN) < 1e-9 ? 0 : tN / (tD || 1);
  const px = ax + ux * sc, py = ay + uy * sc, qx = cx + vx * tc, qy = cy + vy * tc;
  return { d: Math.hypot(px - qx, py - qy), px, py, qx, qy };
}

function ends(b: Body, x = b.x, y = b.y, h = b.heading) {
  const ca = Math.cos(h) * b.a, sa = Math.sin(h) * b.a;
  return [x - ca, y - sa, x + ca, y + sa] as const;
}

/** Abstand Körper–Körper (negativ = Überlappung) samt Trennrichtung von B nach A */
export function gap(A: Body, B: Body, ax = A.x, ay = A.y, ah = A.heading) {
  const [a0x, a0y, a1x, a1y] = ends(A, ax, ay, ah);
  const [b0x, b0y, b1x, b1y] = ends(B);
  const s = segDist(a0x, a0y, a1x, a1y, b0x, b0y, b1x, b1y);
  let nx = s.px - s.qx, ny = s.py - s.qy;
  const l = Math.hypot(nx, ny);
  if (l < 1e-6) {
    nx = ax - B.x;
    ny = ay - B.y;
  }
  const L = Math.hypot(nx, ny) || 1;
  return { g: s.d - A.r - B.r, nx: nx / L, ny: ny / L };
}

/** Abstand eines Punktes (Kreis r) zu einem Körper */
export function pointGap(b: Body, x: number, y: number, r: number) {
  const [x0, y0, x1, y1] = ends(b);
  const dx = x1 - x0, dy = y1 - y0, l2 = dx * dx + dy * dy;
  const t = l2 > 0 ? Math.max(0, Math.min(1, ((x - x0) * dx + (y - y0) * dy) / l2)) : 0;
  const qx = x0 + dx * t, qy = y0 + dy * t;
  let nx = x - qx, ny = y - qy;
  const d = Math.hypot(nx, ny);
  if (d < 1e-6) {
    nx = -Math.sin(b.heading);
    ny = Math.cos(b.heading);
  } else {
    nx /= d;
    ny /= d;
  }
  return { g: d - b.r - r, nx, ny };
}

/**
 * Freie Strecke vor einem Fahrzeug: wie weit es entlang seiner Fahrtrichtung fahren kann, bis es einen anderen
 * Körper berührt (bis look Meter). Liefert auch, wer im Weg steht.
 */
export function freeAhead(me: Body, others: Body[], dir: number, look: number): { free: number; who: Body | null } {
  const step = Math.max(0.8, me.r * 0.5);
  const cx = Math.cos(dir), cy = Math.sin(dir);
  let who: Body | null = null;
  const R0 = look + me.a + me.r + 2;
  const near: Body[] = [];
  for (const o of others) {
    if (o.id === me.id) continue;
    const R = R0 + o.a + o.r, dx = o.x - me.x, dy = o.y - me.y;
    if (dx > R || dx < -R || dy > R || dy < -R) continue;
    if (dx * dx + dy * dy < R * R) near.push(o);
  }
  if (!near.length) return { free: look, who };
  for (let s = 0; s <= look; s += step) {
    for (const o of near) {
      const g = gap(me, o, me.x + cx * s, me.y + cy * s, me.heading).g;
      if (g < 0.4) {
        // nur zählen, wenn es nach vorn enger wird (nicht beim Wegfahren von einem Nachbarn)
        if (s === 0 && gap(me, o, me.x + cx * step, me.y + cy * step, me.heading).g >= g) continue;
        who = o;
        return { free: Math.max(0, s - step), who };
      }
    }
  }
  return { free: look, who };
}

/** Häuser sind feste Rechtecke (Grundriss plus Dachüberstand); Ruinen sind Schutt und befahrbar */
export function solidHouse(h: House) {
  return !h.ruin;
}

/** Abstand eines Kreises zum Hausgrundriss (negativ = drin) und Richtung nach aussen */
export function houseGap(h: House, x: number, y: number, r: number) {
  const ca = Math.cos(h.a), sa = Math.sin(h.a);
  const dx = x - h.x, dy = y - h.y;
  const lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca;
  const hw = h.w / 2 + 0.4, hh = h.h / 2 + 0.4;
  const ox = Math.abs(lx) - hw, oy = Math.abs(ly) - hh;
  let g: number, nlx: number, nly: number;
  if (ox > 0 || oy > 0) {
    const ex = Math.max(ox, 0), ey = Math.max(oy, 0);
    g = Math.hypot(ex, ey);
    nlx = (ex * Math.sign(lx)) / (g || 1);
    nly = (ey * Math.sign(ly)) / (g || 1);
  } else if (ox > oy) {
    g = ox;
    nlx = Math.sign(lx) || 1;
    nly = 0;
  } else {
    g = oy;
    nlx = 0;
    nly = Math.sign(ly) || 1;
  }
  return { g: g - r, nx: nlx * ca - nly * sa, ny: nlx * sa + nly * ca };
}

/** kleinster Abstand eines Fahrzeugkörpers (an Position x, y) zu einem Haus */
export function bodyHouseGap(b: Body, h: House, x = b.x, y = b.y, hd = b.heading) {
  let g = Infinity;
  for (const t of [-1, -0.5, 0, 0.5, 1]) {
    const px = x + Math.cos(hd) * b.a * t, py = y + Math.sin(hd) * b.a * t;
    g = Math.min(g, houseGap(h, px, py, b.r).g);
  }
  return g;
}

/** freie Strecke bis zur nächsten Hauswand (genauer Grundriss) */
export function houseAhead(me: Body, map: GameMap, dir: number, look: number): { free: number; k: number } {
  const reach = look + me.a + me.r + 1;
  const ks = housesNear(map, me.x, me.y, reach + 1).filter((k) => {
    const h = map.houses[k];
    return Math.hypot(h.x - me.x, h.y - me.y) < reach + Math.hypot(h.w, h.h) / 2 + 0.5;
  });
  if (!ks.length) return { free: look, k: -1 };
  const step = 0.8;
  const cx = Math.cos(dir), cy = Math.sin(dir);
  for (let s = 0; s <= look; s += step) {
    for (const k of ks) {
      const h = map.houses[k];
      // vorausgedacht in Fahrtrichtung ausgerichtet (beim Drehen auf der Stelle schwenkt der Rumpf erst noch ein)
      const g = s === 0 ? bodyHouseGap(me, h) : bodyHouseGap(me, h, me.x + cx * s, me.y + cy * s, dir);
      if (g < 0.3) {
        if (s === 0 && bodyHouseGap(me, h, me.x + cx * step, me.y + cy * step) >= g) continue;
        return { free: Math.max(0, s - step), k };
      }
    }
  }
  return { free: look, k: -1 };
}

/** Haus als Kapsel für die Vorausschau (etwas grösser als das Rechteck, damit Ecken sicher umfahren werden) */
export function houseBody(h: House, k: number): Body {
  const long = h.w >= h.h;
  const L = Math.max(h.w, h.h) + 0.8, S = Math.min(h.w, h.h) + 0.8;
  return { id: -1000 - k, x: h.x, y: h.y, heading: long ? h.a : h.a + Math.PI / 2, a: (L - S) / 2, r: (S / 2) * 1.12, m: 1e9 };
}

const EMPTY: number[] = [];
/** Häuser in der Nähe (Rasterindex wird pro Karte einmal gebaut) */
const HGRID = new WeakMap<GameMap, Map<number, number[]>>();
export function housesNear(map: GameMap, x: number, y: number, rad: number): number[] {
  let g = HGRID.get(map);
  if (!g) {
    g = new Map();
    map.houses.forEach((h, k) => {
      const R = Math.hypot(h.w, h.h) / 2 + 1;
      for (let cx = Math.floor((h.x - R) / 20); cx <= Math.floor((h.x + R) / 20); cx++)
        for (let cy = Math.floor((h.y - R) / 20); cy <= Math.floor((h.y + R) / 20); cy++) {
          const key = cx * 65536 + cy;
          let c = g!.get(key);
          if (!c) g!.set(key, (c = []));
          c.push(k);
        }
    });
    HGRID.set(map, g);
  }
  const x0 = Math.floor((x - rad) / 20), x1 = Math.floor((x + rad) / 20), y0 = Math.floor((y - rad) / 20), y1 = Math.floor((y + rad) / 20);
  if (x0 === x1 && y0 === y1) {
    const c = g.get(x0 * 65536 + y0);
    if (!c) return EMPTY;
    return c.filter((k) => solidHouse(map.houses[k]));
  }
  const out: number[] = [];
  for (let cx = x0; cx <= x1; cx++)
    for (let cy = y0; cy <= y1; cy++) {
      const c = g.get(cx * 65536 + cy);
      if (c) for (const k of c) if (!out.includes(k) && solidHouse(map.houses[k])) out.push(k);
    }
  return out;
}

/** Überlappungen auflösen: Fahrzeuge untereinander, Männer an Fahrzeugen und Geschützen, Männer untereinander */
export function resolve(units: CollUnit[], map: GameMap, dt: number, inHouse: (s: Soldier, hi: number) => boolean, men = true, dtMen = dt) {
  const bodies: { u: CollUnit; b: Body }[] = [];
  for (const u of units) {
    if (u.dead) continue;
    const b = bodyOf(u);
    if (b) bodies.push({ u, b });
  }
  const passV = (u: CollUnit, x: number, y: number) => SPEED_FACTOR[u.def.mobility as keyof typeof SPEED_FACTOR]?.[terrainAt(map, x, y)] > 0;
  // Fahrzeug gegen Fahrzeug
  for (let i = 0; i < bodies.length; i++) {
    for (let j = i + 1; j < bodies.length; j++) {
      const A = bodies[i], B = bodies[j];
      if (Math.abs(A.b.x - B.b.x) > 40 || Math.abs(A.b.y - B.b.y) > 40) continue;
      const { g, nx, ny } = gap(A.b, B.b);
      if (g >= 0) continue;
      const pen = -g;
      // wer fährt, wird mehr verschoben; ein stehender schwerer Panzer kaum
      const wa = (A.u.moving ? 2 : 1) / A.b.m, wb = (B.u.moving ? 2 : 1) / B.b.m;
      const ka = wa / (wa + wb), kb = 1 - ka;
      const push = Math.min(pen, 3 * dt + pen * 0.6);
      const ax = A.u.x + nx * push * ka, ay = A.u.y + ny * push * ka;
      const bx = B.u.x - nx * push * kb, by = B.u.y - ny * push * kb;
      if (passV(A.u, ax, ay)) { A.u.x = ax; A.u.y = ay; }
      if (passV(B.u, bx, by)) { B.u.x = bx; B.u.y = by; }
      // Aufprall: beide verlieren Fahrt
      A.u.v *= 0.6;
      B.u.v *= 0.6;
      A.b.x = A.u.x; A.b.y = A.u.y; B.b.x = B.u.x; B.b.y = B.u.y;
    }
  }
  // Fahrzeuge und Geschütze aus Häusern hinaus (an der Achse mehrere Kreise)
  for (const { u, b } of bodies) {
    for (const k of housesNear(map, b.x, b.y, b.a + b.r + 2)) {
      const h = map.houses[k];
      if (Math.hypot(h.x - b.x, h.y - b.y) > b.a + b.r + Math.hypot(h.w, h.h) / 2 + 0.5) continue;
      for (const t of [-1, -0.5, 0, 0.5, 1]) {
        const px = b.x + Math.cos(b.heading) * b.a * t, py = b.y + Math.sin(b.heading) * b.a * t;
        const { g, nx, ny } = houseGap(h, px, py, b.r);
        if (g >= 0) continue;
        const push = Math.min(-g, 4 * dt + -g * 0.7);
        u.x += nx * push;
        u.y += ny * push;
        b.x = u.x;
        b.y = u.y;
        u.v *= 0.5;
      }
    }
  }
  if (!men) return;
  dt = dtMen;
  // Männer: Raster für die Nachbarsuche
  const CELL = 6;
  const grid = new Map<number, { s: Soldier; u: CollUnit; r: number }[]>();
  const key = (x: number, y: number) => (Math.floor(x / CELL) & 0xffff) * 65536 + (Math.floor(y / CELL) & 0xffff);
  for (const u of units) {
    if (u.dead || isVehicleUnit(u)) continue;
    const r = u.def.mobility === "horse" ? R_HORSE : R_MAN;
    for (const s of u.men) {
      if (s.state === "gone" || s.state === "dead") continue;
      const k = key(s.x, s.y);
      let c = grid.get(k);
      if (!c) grid.set(k, (c = []));
      c.push({ s, u, r: s.state === "ok" ? r : R_MAN });
    }
  }
  const passF = (x: number, y: number) => SPEED_FACTOR.foot[terrainAt(map, x, y)] > 0;
  // Männer aus Fahrzeugen und Geschützen heraus (die Bedienung eines Geschützes darf an ihrem Geschütz stehen)
  for (const { u, b } of bodies) {
    const reach = b.a + b.r + R_HORSE + 1;
    const cx0 = Math.floor((b.x - reach) / CELL), cx1 = Math.floor((b.x + reach) / CELL);
    const cy0 = Math.floor((b.y - reach) / CELL), cy1 = Math.floor((b.y + reach) / CELL);
    const moving = u.moving && u.v > 0.3;
    const fx = Math.cos(b.heading), fy = Math.sin(b.heading);
    for (let gx = cx0; gx <= cx1; gx++) for (let gy = cy0; gy <= cy1; gy++) {
      const c = grid.get((gx & 0xffff) * 65536 + (gy & 0xffff));
      if (!c) continue;
      for (const e of c) {
        if (e.u === u) continue;
        const { g, nx, ny } = pointGap(b, e.s.x, e.s.y, e.r);
        // vor einem fahrenden Fahrzeug springen die Männer schon etwas früher zur Seite
        const margin = moving && (e.s.x - b.x) * fx + (e.s.y - b.y) * fy > 0 ? 1.2 : 0.1;
        if (g >= margin) continue;
        let ox = nx, oy = ny;
        if (moving) {
          // seitlich weg, nicht vor dem Fahrzeug herlaufen
          const side = -fy * nx + fx * ny >= 0 ? 1 : -1;
          ox = nx * 0.4 + -fy * side * 0.9;
          oy = ny * 0.4 + fx * side * 0.9;
          const l = Math.hypot(ox, oy) || 1;
          ox /= l;
          oy /= l;
        }
        const push = Math.min(margin - g, (moving ? 4 : 2) * dt + Math.max(0, -g) * 0.8);
        const x = e.s.x + ox * push, y = e.s.y + oy * push;
        if (passF(x, y)) {
          e.s.x = x;
          e.s.y = y;
        }
      }
    }
  }
  // Männer nicht durch Wände; wer das Haus besetzt (Deckungsplatz darin), darf hinein
  for (const c of grid.values()) for (const e of c) {
    for (const k of housesNear(map, e.s.x, e.s.y, e.r + 1)) {
      const h = map.houses[k];
      const R = (h.w + h.h) * 0.5 + 1;
      if (Math.abs(e.s.x - h.x) > R || Math.abs(e.s.y - h.y) > R) continue;
      if (inHouse(e.s, k)) continue;
      const { g, nx, ny } = houseGap(h, e.s.x, e.s.y, e.r * 0.6);
      if (g >= 0) continue;
      const push = Math.min(-g, 3 * dt + -g * 0.7);
      const x = e.s.x + nx * push, y = e.s.y + ny * push;
      if (passF(x, y)) {
        e.s.x = x;
        e.s.y = y;
      }
    }
  }
  // Männer untereinander (Pferde brauchen mehr Platz): Zelle mit sich selbst und vier Nachbarn (halbe Umgebung)
  const pair = (a: { s: Soldier; r: number }, b: { s: Soldier; r: number }) => {
    const dx = a.s.x - b.s.x, dy = a.s.y - b.s.y;
    const min = a.r + b.r;
    if (dx > min || dx < -min || dy > min || dy < -min) return;
    const d = Math.hypot(dx, dy);
    if (d >= min) return;
    const nx = d > 1e-4 ? dx / d : Math.cos(a.s.id), ny = d > 1e-4 ? dy / d : Math.sin(a.s.id);
    const push = Math.min((min - d) / 2, 2.5 * dt + (min - d) * 0.25);
    const ax = a.s.x + nx * push, ay = a.s.y + ny * push, bx = b.s.x - nx * push, by = b.s.y - ny * push;
    if (passF(ax, ay)) { a.s.x = ax; a.s.y = ay; }
    if (passF(bx, by)) { b.s.x = bx; b.s.y = by; }
  };
  const NB: [number, number][] = [[1, 0], [1, 1], [0, 1], [-1, 1]];
  for (const [k, c] of grid) {
    for (let i = 0; i < c.length; i++) for (let j = i + 1; j < c.length; j++) pair(c[i], c[j]);
    const gx = Math.floor(k / 65536), gy = k % 65536;
    for (const [ox, oy] of NB) {
      const n = grid.get(((gx + ox) & 0xffff) * 65536 + ((gy + oy) & 0xffff));
      if (n) for (const a of c) for (const b of n) pair(a, b);
    }
  }
}
