// Wegsuche mit A* auf dem Geländeraster.
//
// Ablauf:
// 1. Start- und Zielzelle bestimmen. Ist das Ziel unpassierbar, nehmen wir die nächste passierbare Zelle.
// 2. A* expandiert immer die Zelle mit den geringsten geschätzten Gesamtkosten
//    (bisherige Kosten + Luftlinie zum Ziel). Kosten einer Zelle = 1 / Geschwindigkeitsfaktor,
//    d. h. A* sucht den schnellsten, nicht den kürzesten Weg.
// 3. Der Weg wird zurückverfolgt und geglättet: Zwischenpunkte fallen weg, solange die
//    direkte Linie nicht durch langsameres Gelände führt.

import type { Mobility } from "../data/types";
import { SPEED_FACTOR, type GameMap, type Point } from "./map";
import { houseGap, housesNear } from "./collide";

class Heap {
  private items: number[] = [];
  private prio: number[] = [];
  get size() {
    return this.items.length;
  }
  push(item: number, p: number) {
    const a = this.items, q = this.prio;
    a.push(item);
    q.push(p);
    let i = a.length - 1;
    while (i > 0) {
      const parent = (i - 1) >> 1;
      if (q[parent] <= q[i]) break;
      [a[i], a[parent]] = [a[parent], a[i]];
      [q[i], q[parent]] = [q[parent], q[i]];
      i = parent;
    }
  }
  pop(): number {
    const a = this.items, q = this.prio;
    const top = a[0];
    const lastI = a.pop()!, lastP = q.pop()!;
    if (a.length > 0) {
      a[0] = lastI;
      q[0] = lastP;
      let i = 0;
      for (;;) {
        const l = 2 * i + 1, r = l + 1;
        let m = i;
        if (l < a.length && q[l] < q[m]) m = l;
        if (r < a.length && q[r] < q[m]) m = r;
        if (m === i) break;
        [a[i], a[m]] = [a[m], a[i]];
        [q[i], q[m]] = [q[m], q[i]];
        i = m;
      }
    }
    return top;
  }
}

const DIRS = [
  [1, 0, 1], [-1, 0, 1], [0, 1, 1], [0, -1, 1],
  [1, 1, Math.SQRT2], [1, -1, Math.SQRT2], [-1, 1, Math.SQRT2], [-1, -1, Math.SQRT2],
] as const;

function nearestPassable(m: GameMap, f: number[], cx: number, cy: number): [number, number] | null {
  if (f[m.terrain[cy * m.w + cx]] > 0) return [cx, cy];
  for (let r = 1; r < 12; r++)
    for (let dy = -r; dy <= r; dy++)
      for (let dx = -r; dx <= r; dx++) {
        if (Math.max(Math.abs(dx), Math.abs(dy)) !== r) continue;
        const x = cx + dx, y = cy + dy;
        if (x < 0 || y < 0 || x >= m.w || y >= m.h) continue;
        if (f[m.terrain[y * m.w + x]] > 0) return [x, y];
      }
  return null;
}

/** Liefert eine Folge von Wegpunkten in Metern, oder [] wenn kein Weg existiert. */
export function findPath(m: GameMap, mob: Mobility, from: Point, to: Point): Point[] {
  const f = SPEED_FACTOR[mob];
  const clampC = (v: number, max: number) => Math.min(max - 1, Math.max(0, Math.floor(v)));
  const s = nearestPassable(m, f, clampC(from.x / m.cell, m.w), clampC(from.y / m.cell, m.h));
  const g = nearestPassable(m, f, clampC(to.x / m.cell, m.w), clampC(to.y / m.cell, m.h));
  if (!s || !g) return [];
  const W = m.w;
  const start = s[1] * W + s[0], goal = g[1] * W + g[0];
  const cost = new Float32Array(m.w * m.h).fill(Infinity);
  const came = new Int32Array(m.w * m.h).fill(-1);
  const closed = new Uint8Array(m.w * m.h);
  const heap = new Heap();
  cost[start] = 0;
  heap.push(start, 0);
  const hx = g[0], hy = g[1];
  while (heap.size) {
    const cur = heap.pop();
    if (cur === goal) break;
    if (closed[cur]) continue;
    closed[cur] = 1;
    const cx = cur % W, cy = (cur - cx) / W;
    for (const [dx, dy, len] of DIRS) {
      const nx = cx + dx, ny = cy + dy;
      if (nx < 0 || ny < 0 || nx >= m.w || ny >= m.h) continue;
      const ni = ny * W + nx;
      const fac = f[m.terrain[ni]];
      if (fac <= 0) continue;
      // keine Diagonale an unpassierbaren Ecken vorbei (z. B. Flussufer)
      if (dx && dy && (f[m.terrain[cy * W + nx]] <= 0 || f[m.terrain[ny * W + cx]] <= 0)) continue;
      const nc = cost[cur] + len / fac;
      if (nc < cost[ni]) {
        cost[ni] = nc;
        came[ni] = cur;
        const ddx = Math.abs(nx - hx), ddy = Math.abs(ny - hy);
        heap.push(ni, nc + (Math.max(ddx, ddy) + (Math.SQRT2 - 1) * Math.min(ddx, ddy)));
      }
    }
  }
  if (came[goal] === -1 && goal !== start) return [];

  const cells: number[] = [];
  for (let c = goal; c !== -1; c = came[c]) {
    cells.push(c);
    if (c === start) break;
  }
  cells.reverse();
  const pts = cells.map((c) => ({ x: ((c % W) + 0.5) * m.cell, y: (Math.floor(c / W) + 0.5) * m.cell }));
  // exakter Endpunkt, sofern das Ziel selbst passierbar war
  if (pts.length && f[m.terrain[goal]] > 0 && clampC(to.x / m.cell, m.w) === g[0] && clampC(to.y / m.cell, m.h) === g[1]) {
    pts[pts.length - 1] = { x: to.x, y: to.y };
  }
  // genauer Startpunkt statt Mitte der Startzelle (sonst führt das erste Stück unter Umständen ums Haus herum zurück)
  if (pts.length > 1 && f[m.terrain[start]] > 0) pts[0] = { x: from.x, y: from.y };
  const sm = smooth(m, f, pts);
  return mob === "foot" || mob === "horse" ? sm : aroundHouses(m, f, sm, mob === "towed" ? 3 : 4.5);
}

/**
 * Fahrzeuge und Geschütze: Teilstücke, die durch ein Haus führen, bekommen Umweg-Punkte neben dem Haus
 * (auf der Seite, auf der die Linie ohnehin vorbeigeht). clear = halbe Fahrzeugbreite plus Abstand.
 */
function aroundHouses(m: GameMap, f: number[], pts: Point[], clear: number): Point[] {
  if (!m.houses.length) return pts;
  const hit = (a: Point, b: Point): number => {
    const d = Math.hypot(b.x - a.x, b.y - a.y);
    const near = housesNear(m, (a.x + b.x) / 2, (a.y + b.y) / 2, d / 2 + clear + 2);
    if (!near.length) return -1;
    const n = Math.max(1, Math.ceil(d / 1.5));
    for (let i = 0; i <= n; i++) {
      const x = a.x + ((b.x - a.x) * i) / n, y = a.y + ((b.y - a.y) * i) / n;
      for (const k of near) if (houseGap(m.houses[k], x, y, clear).g < 0) return k;
    }
    return -1;
  };
  const passable = (p: Point) => {
    const cx = Math.min(m.w - 1, Math.max(0, Math.floor(p.x / m.cell))), cy = Math.min(m.h - 1, Math.max(0, Math.floor(p.y / m.cell)));
    if (f[m.terrain[cy * m.w + cx]] <= 0) return false;
    for (const k of housesNear(m, p.x, p.y, clear + 2)) if (houseGap(m.houses[k], p.x, p.y, clear).g < 0) return false;
    return true;
  };
  const out = pts.slice();
  const used = new Map<number, number>();
  for (let guard = 0, i = 0; i < out.length - 1 && guard < 40; guard++) {
    const k = hit(out[i], out[i + 1]);
    if (k < 0 || (used.get(k) ?? 0) >= 2) {
      i++;
      continue;
    }
    used.set(k, (used.get(k) ?? 0) + 1);
    const h = m.houses[k];
    const a = out[i], b = out[i + 1];
    const dx = b.x - a.x, dy = b.y - a.y, L = Math.hypot(dx, dy) || 1;
    const nx = -dy / L, ny = dx / L;
    // ein Umwegpunkt seitlich neben dem Haus, auf der Seite, auf der die Linie ohnehin vorbeigeht
    const side0 = (h.x - a.x) * nx + (h.y - a.y) * ny > 0 ? -1 : 1;
    const R = Math.hypot(h.w, h.h) / 2 + clear + 3;
    let done = false;
    for (const side of [side0, -side0]) {
      const p1 = { x: h.x + nx * side * R, y: h.y + ny * side * R };
      if (passable(p1)) {
        out.splice(i + 1, 0, p1);
        done = true;
        break;
      }
    }
    if (!done) i++;
  }
  return out;
}

/** Entfernt Zwischenpunkte, solange die Abkürzung nicht durch langsameres Gelände führt. */
function smooth(m: GameMap, f: number[], pts: Point[]): Point[] {
  if (pts.length <= 2) return pts;
  const slowest = (a: Point, b: Point) => {
    const d = Math.hypot(b.x - a.x, b.y - a.y);
    const n = Math.max(1, Math.ceil(d / (m.cell / 3)));
    let mn = Infinity;
    for (let i = 0; i <= n; i++) {
      const x = a.x + ((b.x - a.x) * i) / n, y = a.y + ((b.y - a.y) * i) / n;
      const cx = Math.min(m.w - 1, Math.max(0, Math.floor(x / m.cell)));
      const cy = Math.min(m.h - 1, Math.max(0, Math.floor(y / m.cell)));
      mn = Math.min(mn, f[m.terrain[cy * m.w + cx]]);
    }
    return mn;
  };
  const out: Point[] = [pts[0]];
  let anchor = 0;
  while (anchor < pts.length - 1) {
    // langsamstes Gelände auf dem ursprünglichen Weg bis j
    let worstOrig = Infinity;
    let next = anchor + 1;
    for (let j = anchor + 1; j < pts.length; j++) {
      worstOrig = Math.min(worstOrig, slowest(pts[j - 1], pts[j]));
      if (j - anchor > 24) break;
      const s = slowest(pts[anchor], pts[j]);
      if (s > 0 && s >= worstOrig) next = j;
    }
    out.push(pts[next]);
    anchor = next;
  }
  return out;
}
