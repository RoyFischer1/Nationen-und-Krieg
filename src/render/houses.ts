// Häuser in der Nahansicht (angelehnt an Defilade): Wände mit Bretter- oder Putzstruktur, Fenster
// mit Rahmen und Läden, Tür, Kamin, Dach mit Stroh-, Ziegel- oder Schindelstruktur.
//
// Schaden ist sichtbar und folgt der Simulation (House.hp, hits, fire, ruin):
//  - jeder Einschlag hinterlässt ein Loch: in der Wand ein ausgefranstes Loch mit abgeplatztem Putz,
//    im Dach ein Loch mit freiliegenden Sparren, Fenster in der Nähe zerspringen
//  - unter 40 % Haltbarkeit bricht ein Dachstück ein
//  - Brände: Flammen aus dem Dach, Rauchsäule; danach eine geschwärzte Ruine, die nachglimmt
//  - Ruine: Mauerreste unterschiedlicher Höhe, Schutt, verkohlte Balken
// Schatten aller Häuser und Bäume fallen in einem Durchgang auf den Boden (Sonne fest im Nordwesten).

import type { House, Tree } from "../sim/map";
import type { Camera } from "./camera";
import { V, grainFill, hash, line3, onGround, prism, rect, shade, type P3 } from "./prim";

/** Schattenwurf am Boden je Meter Höhe (Sonne im Nordwesten, Schatten nach Südosten) */
const SUN = { x: 0.55, y: 0.42 };

interface Colors {
  wall: string;
  roofA: string;
  roofB: string;
  H: number;
  rh: number;
  trim: string;
  shutter: string | null;
}

export function houseColors(h: House): Colors {
  const seed = hash(Math.round(h.x), Math.round(h.y));
  const shutters = ["#4f6b4a", "#3f5a78", "#7a4a35", null];
  const sh = shutters[Math.floor(hash(Math.round(h.y), 7) * 4)];
  if (h.kind === "church") return { wall: "#d6cfbf", roofA: "#7d7d76", roofB: "#5f5f59", H: 7, rh: 5, trim: "#efe9da", shutter: null };
  if (h.kind === "barn") return { wall: "#6e5438", roofA: seed > 0.5 ? "#a08a58" : "#7a6a52", roofB: seed > 0.5 ? "#7c6a42" : "#5f523f", H: 3.6, rh: h.h * 0.55, trim: "#5a4430", shutter: null };
  // Dorfhäuser 1939: Strohdach auf gekalkten Lehmwänden, Holzhaus mit Schindeln, seltener Ziegel
  if (h.style === "thatch") return { wall: seed > 0.5 ? "#e8e2d0" : "#dcd3bb", roofA: "#a8925e", roofB: "#86724a", H: 2.7, rh: h.h * 0.62, trim: "#7a5c3e", shutter: sh };
  if (h.style === "wood") return { wall: seed > 0.5 ? "#8a6a48" : "#7a5c3e", roofA: "#7c776a", roofB: "#5e5a50", H: 2.8, rh: h.h * 0.48, trim: "#d9d0bc", shutter: sh };
  const roof = seed > 0.55 ? ["#b05a42", "#874332"] : seed > 0.25 ? ["#946050", "#6e463a"] : ["#85807a", "#64605a"];
  return { wall: seed > 0.4 ? "#e2dccb" : "#d3c7a8", roofA: roof[0], roofB: roof[1], H: 3.6, rh: h.h * 0.45, trim: "#f2ede0", shutter: sh };
}

/** Haltbarkeit 0..1 */
function health(h: House) {
  return h.maxHp ? Math.max(0, (h.hp ?? h.maxHp) / h.maxHp) : 1;
}

/** Hauskoordinaten -> Welt */
function toW(h: House, lx: number, ly: number): P3 {
  const ca = Math.cos(h.a), sa = Math.sin(h.a);
  return { x: h.x + lx * ca - ly * sa, y: h.y + lx * sa + ly * ca };
}

function polyPath(ctx: CanvasRenderingContext2D, pts: { x: number; y: number }[]) {
  ctx.beginPath();
  pts.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
  ctx.closePath();
}

// ------------------------------------------------------------------ Wände

/** Eine Wandfläche von A nach B (Hauskoordinaten) mit Normalenrichtung n; liefert eine Abbildung (u, v) -> Bildschirm */
interface Face {
  len: number;
  /** Bildschirmpunkt auf der Wand: u entlang der Wand (m), v Höhe (m) */
  at: (u: number, v: number) => { x: number; y: number };
  light: number;
  /** Längsseite (Fenster in Reihe) oder Giebelseite */
  long: boolean;
  /** Vorzeichen der Seite: Längsseiten ly = sgn*h/2, Giebel lx = sgn*w/2 */
  sgn: number;
  /** Hauskoordinate eines Punktes u auf der Wand */
  local: (u: number) => { lx: number; ly: number };
}

function faces(cam: Camera, h: House): Face[] {
  const res: Face[] = [];
  const ca = Math.cos(h.a), sa = Math.sin(h.a);
  const defs: [number, number, number, number, boolean, number][] = [
    // lx0, ly0, lx1, ly1, long, sgn  (Umlauf so, dass die Normale nach aussen zeigt)
    [-h.w / 2, h.h / 2, h.w / 2, h.h / 2, true, 1],
    [h.w / 2, -h.h / 2, -h.w / 2, -h.h / 2, true, -1],
    [h.w / 2, h.h / 2, h.w / 2, -h.h / 2, false, 1],
    [-h.w / 2, -h.h / 2, -h.w / 2, h.h / 2, false, -1],
  ];
  for (const [x0, y0, x1, y1, long, sgn] of defs) {
    // Aussennormale in Hauskoordinaten
    const nlx = long ? 0 : sgn, nly = long ? sgn : 0;
    const nx = nlx * ca - nly * sa, ny = nlx * sa + nly * ca;
    if (nx * V.x + ny * V.y <= 0.001) continue;
    const len = Math.hypot(x1 - x0, y1 - y0);
    const ux = (x1 - x0) / len, uy = (y1 - y0) / len;
    const local = (u: number) => ({ lx: x0 + ux * u, ly: y0 + uy * u });
    res.push({
      len,
      long,
      sgn,
      local,
      light: 0.8 + 0.2 * ny,
      at: (u, v) => {
        const l = local(u);
        const p = toW(h, l.lx, l.ly);
        return cam.toScreen(p.x, p.y, v);
      },
    });
  }
  return res;
}

function quad(f: Face, u0: number, v0: number, u1: number, v1: number) {
  return [f.at(u0, v0), f.at(u1, v0), f.at(u1, v1), f.at(u0, v1)];
}

/** Ausgefranstes Loch um (u, v) mit Radius r auf der Wand */
function wallHole(ctx: CanvasRenderingContext2D, f: Face, u: number, v: number, r: number, seed: number, plaster: string) {
  const pts: { x: number; y: number }[] = [];
  const rim: { x: number; y: number }[] = [];
  for (let k = 0; k < 11; k++) {
    const a = (k / 11) * Math.PI * 2;
    const j = 0.65 + 0.55 * hash(seed, k);
    const uu = Math.max(0.05, Math.min(f.len - 0.05, u + Math.cos(a) * r * j));
    pts.push(f.at(uu, Math.max(0.05, v + Math.sin(a) * r * j * 0.9)));
    rim.push(f.at(Math.max(0.05, Math.min(f.len - 0.05, u + Math.cos(a) * r * j * 1.45)), Math.max(0.05, v + Math.sin(a) * r * j * 1.3)));
  }
  ctx.fillStyle = plaster; // abgeplatzter Putz, Mauerwerk sichtbar
  polyPath(ctx, rim);
  ctx.fill();
  ctx.fillStyle = "#1b1713";
  polyPath(ctx, pts);
  ctx.fill();
}

function drawWalls(ctx: CanvasRenderingContext2D, cam: Camera, h: House, c: Colors, alpha: number, t: number) {
  const z = cam.zoom;
  const near = z > 5;
  const hits = h.hits ?? [];
  const wood = h.style === "wood" || h.kind === "barn";
  const plinth = h.kind === "barn" ? 0.25 : 0.45;
  // Tür auf der Längsseite mit ly < 0 (zur Dorfstrasse), Scheunentor bei Scheunen
  for (const f of faces(cam, h)) {
    ctx.globalAlpha = alpha;
    // Sockel
    ctx.fillStyle = shade(wood ? "#4a3a28" : "#8f877a", f.light);
    polyPath(ctx, quad(f, 0, 0, f.len, plinth));
    ctx.fill();
    // Wand
    ctx.fillStyle = shade(c.wall, f.light);
    polyPath(ctx, quad(f, 0, plinth, f.len, c.H));
    ctx.fill();
    grainFill(ctx, 0.6);
    // Giebeldreieck auf der Giebelseite
    if (!f.long) {
      const top = f.at(f.len / 2, c.H + c.rh);
      ctx.fillStyle = shade(wood || h.style === "thatch" ? "#7a5c3e" : c.wall, f.light * 0.92);
      ctx.beginPath();
      const a = f.at(0, c.H), b = f.at(f.len, c.H);
      ctx.moveTo(a.x, a.y);
      ctx.lineTo(b.x, b.y);
      ctx.lineTo(top.x, top.y);
      ctx.fill();
      if (near) {
        // senkrechte Giebelbretter
        ctx.strokeStyle = "rgba(0,0,0,0.18)";
        ctx.lineWidth = Math.max(0.5, 0.05 * z);
        ctx.beginPath();
        for (let u = 0.5; u < f.len; u += 0.5) {
          const hh = c.rh * (1 - Math.abs(u - f.len / 2) / (f.len / 2));
          const p0 = f.at(u, c.H), p1 = f.at(u, c.H + hh);
          ctx.moveTo(p0.x, p0.y);
          ctx.lineTo(p1.x, p1.y);
        }
        ctx.stroke();
      }
    }
    if (near) {
      ctx.strokeStyle = wood ? "rgba(30,20,10,0.28)" : "rgba(90,80,60,0.18)";
      ctx.lineWidth = Math.max(0.5, 0.045 * z);
      ctx.beginPath();
      if (wood) {
        // liegende Balken bzw. Bretter
        for (let v = plinth + 0.3; v < c.H; v += 0.3) {
          const p0 = f.at(0, v), p1 = f.at(f.len, v);
          ctx.moveTo(p0.x, p0.y);
          ctx.lineTo(p1.x, p1.y);
        }
      } else {
        // Putzflecken und Risse
        for (let k = 0; k < 4; k++) {
          const u = hash(k, Math.round(h.x) + f.sgn * 7) * f.len, v = plinth + hash(Math.round(h.y), k) * (c.H - plinth);
          const p0 = f.at(u, v), p1 = f.at(Math.min(f.len, u + 0.3), v - 0.45);
          ctx.moveTo(p0.x, p0.y);
          ctx.lineTo(p1.x, p1.y);
        }
      }
      ctx.stroke();
      // Eckbalken
      if (h.style === "thatch" || wood) {
        ctx.fillStyle = shade(c.trim, f.light);
        polyPath(ctx, quad(f, 0, plinth, 0.25, c.H));
        ctx.fill();
        polyPath(ctx, quad(f, f.len - 0.25, plinth, f.len, c.H));
        ctx.fill();
      }
    }
    // Öffnungen
    const openings: { u: number; door: boolean }[] = [];
    if (f.long) {
      const n = Math.max(1, Math.floor((f.len - 1.5) / 3.2));
      const step = f.len / (n + 1);
      for (let k = 1; k <= n; k++) openings.push({ u: k * step, door: false });
      if (f.sgn < 0 && openings.length) openings[Math.min(openings.length - 1, Math.floor(openings.length / 2))].door = true;
    } else if (h.kind !== "barn" && f.len > 5) openings.push({ u: f.len / 2, door: false });
    for (const o of openings) {
      const loc = f.local(o.u);
      const broken = hits.some((ht) => Math.hypot(ht.lx - loc.lx, ht.ly - loc.ly) < ht.r + 2.2);
      if (h.kind === "barn" && o.door) {
        // Scheunentor
        ctx.fillStyle = shade("#4e3a26", f.light);
        polyPath(ctx, quad(f, o.u - 1.6, 0, o.u + 1.6, 2.8));
        ctx.fill();
        ctx.strokeStyle = "rgba(0,0,0,0.35)";
        ctx.lineWidth = Math.max(0.5, 0.06 * z);
        ctx.stroke();
        continue;
      }
      if (h.kind === "barn") continue;
      if (o.door) {
        ctx.fillStyle = broken ? "#1b1713" : shade("#5a3e28", f.light);
        polyPath(ctx, quad(f, o.u - 0.5, plinth * 0.4, o.u + 0.5, 2.1));
        ctx.fill();
        if (near && !broken) {
          ctx.fillStyle = shade(c.trim, f.light);
          polyPath(ctx, quad(f, o.u - 0.62, 2.1, o.u + 0.62, 2.25));
          ctx.fill();
        }
        continue;
      }
      const v0 = h.kind === "church" ? 2 : 1.0, v1 = h.kind === "church" ? 5.2 : Math.min(c.H - 0.4, 2.1);
      const hw = h.kind === "church" ? 0.45 : 0.55;
      if (near) {
        // Rahmen
        ctx.fillStyle = shade(c.trim, f.light);
        polyPath(ctx, quad(f, o.u - hw - 0.12, v0 - 0.12, o.u + hw + 0.12, v1 + 0.1));
        ctx.fill();
      }
      ctx.fillStyle = broken ? "#141210" : `rgba(${45 + 10 * Math.sin(o.u)},${55},${68},0.95)`;
      polyPath(ctx, quad(f, o.u - hw, v0, o.u + hw, v1));
      ctx.fill();
      if (near && !broken) {
        // Fensterkreuz und Lichtreflex
        ctx.strokeStyle = shade(c.trim, f.light);
        ctx.lineWidth = Math.max(0.6, 0.07 * z);
        const m0 = f.at(o.u, v0), m1 = f.at(o.u, v1), c0 = f.at(o.u - hw, (v0 + v1) * 0.55), c1 = f.at(o.u + hw, (v0 + v1) * 0.55);
        ctx.beginPath();
        ctx.moveTo(m0.x, m0.y);
        ctx.lineTo(m1.x, m1.y);
        ctx.moveTo(c0.x, c0.y);
        ctx.lineTo(c1.x, c1.y);
        ctx.stroke();
        ctx.fillStyle = "rgba(200,215,230,0.22)";
        polyPath(ctx, quad(f, o.u - hw, v1 - (v1 - v0) * 0.35, o.u - hw * 0.2, v1));
        ctx.fill();
        if (c.shutter) {
          ctx.fillStyle = shade(c.shutter, f.light);
          polyPath(ctx, quad(f, o.u - hw - 0.55, v0, o.u - hw - 0.14, v1));
          ctx.fill();
          polyPath(ctx, quad(f, o.u + hw + 0.14, v0, o.u + hw + 0.55, v1));
          ctx.fill();
        }
      }
      if (broken && near) {
        // Splitter am Rahmen
        ctx.strokeStyle = "rgba(220,230,240,0.5)";
        ctx.lineWidth = Math.max(0.5, 0.04 * z);
        const p0 = f.at(o.u - hw, v1), p1 = f.at(o.u - hw * 0.3, v1 - 0.4), p2 = f.at(o.u + hw, v0), p3 = f.at(o.u + hw * 0.4, v0 + 0.3);
        ctx.beginPath();
        ctx.moveTo(p0.x, p0.y);
        ctx.lineTo(p1.x, p1.y);
        ctx.moveTo(p2.x, p2.y);
        ctx.lineTo(p3.x, p3.y);
        ctx.stroke();
      }
    }
    // Einschläge in dieser Wand
    hits.forEach((ht, k) => {
      if (ht.roof) return;
      const onThis = f.long ? Math.abs(ht.ly - f.sgn * h.h / 2) < 0.6 : Math.abs(ht.lx - f.sgn * h.w / 2) < 0.6;
      if (!onThis) return;
      // u auf der Wand bestimmen
      let best = 0, bd = Infinity;
      for (let u = 0; u <= f.len; u += 0.25) {
        const l = f.local(u);
        const d = Math.hypot(l.lx - ht.lx, l.ly - ht.ly);
        if (d < bd) {
          bd = d;
          best = u;
        }
      }
      const v = Math.min(c.H - ht.r * 0.5, 0.9 + hash(k, Math.round(h.x)) * 1.2);
      wallHole(ctx, f, best, v, ht.r * 0.75, k * 13 + Math.round(h.y), wood ? "#3a2a1a" : h.style === "brick" ? "#a0604a" : "#b8ad98");
    });
    // Russspuren über Fenstern bei Brand
    if (h.fire && h.fire > 0.3) {
      ctx.fillStyle = `rgba(20,18,16,${0.35 * h.fire})`;
      polyPath(ctx, quad(f, 0, c.H * 0.55, f.len, c.H));
      ctx.fill();
    }
    void t;
  }
  ctx.globalAlpha = 1;
}

// ------------------------------------------------------------------ Dach

interface RoofPlane {
  side: number;
  facing: number;
  /** Bildschirmpunkt auf der Dachfläche: s entlang des Firsts 0..1, q von der Traufe (0) zum First (1) */
  at: (s: number, q: number) => { x: number; y: number };
}

function roofPlanes(cam: Camera, h: House, c: Colors): RoofPlane[] {
  const over = 0.45;
  const ca = Math.cos(h.a), sa = Math.sin(h.a);
  return [-1, 1].map((side) => {
    const facing = -sa * side * V.x + ca * side * V.y;
    return {
      side,
      facing,
      at: (s: number, q: number) => {
        const lx = -h.w / 2 - over + (h.w + 2 * over) * s;
        const ly = side * (h.h / 2 + over) * (1 - q);
        const p = toW(h, lx, ly);
        return cam.toScreen(p.x, p.y, c.H - over * 0.5 * (1 - q) + c.rh * q);
      },
    };
  });
}

function drawRoof(ctx: CanvasRenderingContext2D, cam: Camera, h: House, c: Colors, alpha: number) {
  const z = cam.zoom;
  const near = z > 4.5;
  const hp = health(h);
  const hits = (h.hits ?? []).filter((x) => x.roof);
  // eingestürztes Stück bei schweren Schäden: um den letzten Dacheinschlag
  let gap: [number, number] | null = null;
  if (hp < 0.4) {
    const last = hits[hits.length - 1] ?? { lx: 0 };
    const s = (last.lx + h.w / 2) / h.w;
    const half = 0.18 + (0.4 - hp) * 0.5;
    gap = [Math.max(0, s - half), Math.min(1, s + half)];
  }
  const planes = roofPlanes(cam, h, c).sort((a, b) => a.facing - b.facing);
  const thatch = h.style === "thatch" || (h.kind === "barn" && c.roofA === "#a08a58");
  for (const pl of planes) {
    ctx.globalAlpha = alpha;
    const col = pl.facing > 0 ? c.roofA : c.roofB;
    const segs: [number, number][] = gap ? [[0, gap[0]], [gap[1], 1]] : [[0, 1]];
    if (gap) {
      // Dachstuhl in der Lücke: Sparren und Pfette, dahinter dunkel
      ctx.fillStyle = "rgba(25,20,16,0.9)";
      polyPath(ctx, [pl.at(gap[0], 0), pl.at(gap[1], 0), pl.at(gap[1], 1), pl.at(gap[0], 1)]);
      ctx.fill();
      ctx.strokeStyle = h.fire ? "#2a1a10" : "#6b4a2b";
      ctx.lineWidth = Math.max(1, 0.14 * z);
      ctx.beginPath();
      for (let s = gap[0]; s <= gap[1]; s += 0.9 / h.w) {
        const a = pl.at(s, 0), b = pl.at(s, 1 - hash(Math.round(s * 100), pl.side) * 0.5);
        ctx.moveTo(a.x, a.y);
        ctx.lineTo(b.x, b.y);
      }
      ctx.stroke();
    }
    for (const [s0, s1] of segs) {
      if (s1 - s0 < 0.01) continue;
      ctx.fillStyle = col;
      polyPath(ctx, [pl.at(s0, 0), pl.at(s1, 0), pl.at(s1, 1), pl.at(s0, 1)]);
      ctx.fill();
      grainFill(ctx, 0.8);
      ctx.strokeStyle = "rgba(0,0,0,0.3)";
      ctx.lineWidth = Math.max(0.5, z * 0.08);
      ctx.stroke();
      if (!near) continue;
      // Struktur
      ctx.lineWidth = Math.max(0.5, 0.05 * z);
      ctx.beginPath();
      if (thatch) {
        // Strohhalme in Fallrichtung, ungleichmässig
        ctx.strokeStyle = "rgba(60,45,20,0.25)";
        const n = Math.round((s1 - s0) * h.w * 3);
        for (let k = 0; k <= n; k++) {
          const s = s0 + ((s1 - s0) * k) / n;
          const a = pl.at(s, 0.02 * hash(k, 3)), b = pl.at(s, 0.6 + 0.4 * hash(k, 9));
          ctx.moveTo(a.x, a.y);
          ctx.lineTo(b.x, b.y);
        }
        ctx.stroke();
        // dicker Wulst an der Traufe
        ctx.strokeStyle = "rgba(70,55,25,0.45)";
        ctx.lineWidth = Math.max(1, 0.18 * z);
        ctx.beginPath();
        const e0 = pl.at(s0, 0.03), e1 = pl.at(s1, 0.03);
        ctx.moveTo(e0.x, e0.y);
        ctx.lineTo(e1.x, e1.y);
      } else {
        // Ziegel- oder Schindelreihen parallel zum First, dazu versetzte Stossfugen
        ctx.strokeStyle = "rgba(0,0,0,0.2)";
        const rows = Math.max(3, Math.round(c.rh * 2.6));
        for (let r = 1; r < rows; r++) {
          const q = r / rows;
          const a = pl.at(s0, q), b = pl.at(s1, q);
          ctx.moveTo(a.x, a.y);
          ctx.lineTo(b.x, b.y);
        }
        if (z > 9) {
          const cols = Math.round((s1 - s0) * h.w * 2.5);
          for (let r = 0; r < rows; r++) for (let k = 0; k < cols; k++) {
            const s = s0 + ((s1 - s0) * (k + (r % 2) * 0.5)) / cols;
            if (s > s1) continue;
            const a = pl.at(s, r / rows), b = pl.at(s, (r + 1) / rows);
            ctx.moveTo(a.x, a.y);
            ctx.lineTo(b.x, b.y);
          }
        }
      }
      ctx.stroke();
    }
    // Löcher von Einschlägen auf dieser Dachseite
    hits.forEach((ht, k) => {
      if (Math.sign(ht.ly || 1) !== pl.side && Math.abs(ht.ly) > 0.5) return;
      const s = (ht.lx + h.w / 2) / h.w;
      if (gap && s > gap[0] && s < gap[1]) return;
      const q = Math.max(0.15, Math.min(0.85, 1 - Math.abs(ht.ly) / (h.h / 2)));
      const rs = (ht.r * 0.9) / h.w, rq = (ht.r * 0.9) / (h.h / 2);
      const pts: { x: number; y: number }[] = [];
      for (let i = 0; i < 9; i++) {
        const a = (i / 9) * Math.PI * 2, j = 0.6 + 0.6 * hash(k, i);
        pts.push(pl.at(Math.max(0, Math.min(1, s + Math.cos(a) * rs * j)), Math.max(0, Math.min(1, q + Math.sin(a) * rq * j))));
      }
      ctx.fillStyle = "#1d1814";
      polyPath(ctx, pts);
      ctx.fill();
      if (near) {
        ctx.strokeStyle = "#6b4a2b";
        ctx.lineWidth = Math.max(0.8, 0.1 * z);
        ctx.beginPath();
        const a = pl.at(s - rs * 0.3, q - rq * 0.8), b = pl.at(s - rs * 0.3, q + rq * 0.8);
        ctx.moveTo(a.x, a.y);
        ctx.lineTo(b.x, b.y);
        ctx.stroke();
      }
    });
    if (h.fire && h.fire > 0.15) {
      ctx.fillStyle = `rgba(15,12,10,${Math.min(0.7, h.fire)})`;
      polyPath(ctx, [pl.at(0.15, 0.1), pl.at(0.85, 0.1), pl.at(0.8, 0.95), pl.at(0.2, 0.95)]);
      ctx.fill();
    }
  }
  // Firstlinie
  if (near) {
    const pl = planes[planes.length - 1];
    ctx.strokeStyle = thatch ? "rgba(70,55,25,0.6)" : "rgba(40,30,25,0.5)";
    ctx.lineWidth = Math.max(1, 0.15 * z);
    ctx.beginPath();
    const a = pl.at(gap ? gap[0] : 1, 1), b = pl.at(0, 1);
    ctx.moveTo(a.x, a.y);
    ctx.lineTo(b.x, b.y);
    if (gap) {
      const c2 = pl.at(gap[1], 1), d2 = pl.at(1, 1);
      ctx.moveTo(c2.x, c2.y);
      ctx.lineTo(d2.x, d2.y);
    }
    ctx.stroke();
  }
  // Kamin
  if (h.kind === "house" && h.style !== "thatch" && !(gap && gap[0] < 0.4 && gap[1] > 0.25)) {
    const p = toW(h, -h.w * 0.18, 0);
    prism(ctx, cam, rect(p.x, p.y, h.a, 0.8, 0.8), c.H + c.rh * 0.7, c.H + c.rh + 0.9, "#5a4a40", h.style === "brick" ? "#9a5a44" : "#8a8070", alpha);
  } else if (h.kind === "house" && !gap) {
    // Strohdach: Rauchabzug als Lehmkamin
    const p = toW(h, h.w * 0.12, 0);
    prism(ctx, cam, rect(p.x, p.y, h.a, 0.7, 0.7), c.H + c.rh * 0.8, c.H + c.rh + 0.6, "#6a5a4a", "#b8ad98", alpha);
  }
  ctx.globalAlpha = 1;
}

// ------------------------------------------------------------------ Kirche, Ruine, Ganzes Haus

function drawTower(ctx: CanvasRenderingContext2D, cam: Camera, h: House, alpha: number) {
  const ca = Math.cos(h.a), sa = Math.sin(h.a);
  const tx = h.x + ca * (h.w / 2 + 3), ty = h.y + sa * (h.w / 2 + 3);
  const hp = health(h);
  const H = hp < 0.4 ? 9 : 16;
  prism(ctx, cam, rect(tx, ty, h.a, 7, 7), 0, H, "#a9a59a", "#cfc9ba", alpha);
  if (hp < 0.4) return;
  // Schallfenster
  ctx.globalAlpha = alpha;
  for (const sgn of [-1, 1]) {
    const nx = -sa * sgn, ny = ca * sgn;
    if (nx * V.x + ny * V.y <= 0) continue;
    const b = { x: tx + nx * 3.55, y: ty + ny * 3.55 };
    const p0 = cam.toScreen(b.x - ca * 0.6, b.y - sa * 0.6, 12), p1 = cam.toScreen(b.x + ca * 0.6, b.y + sa * 0.6, 14.5);
    ctx.fillStyle = "#2a2a28";
    ctx.fillRect(Math.min(p0.x, p1.x), Math.min(p0.y, p1.y), Math.abs(p1.x - p0.x) + 1, Math.abs(p1.y - p0.y) + 1);
  }
  const top = cam.toScreen(tx, ty, 23);
  const corners = rect(tx, ty, h.a, 7.4, 7.4).map((p) => cam.toScreen(p.x, p.y, 16));
  for (let k = 0; k < 4; k++) {
    ctx.fillStyle = k % 2 ? "#5f5f59" : "#45453f";
    ctx.beginPath();
    ctx.moveTo(corners[k].x, corners[k].y);
    ctx.lineTo(corners[(k + 1) % 4].x, corners[(k + 1) % 4].y);
    ctx.lineTo(top.x, top.y);
    ctx.fill();
  }
  // Kreuz
  line3(ctx, cam, tx, ty, 23, tx, ty, 25, "#3a3a36", Math.max(1, 0.15 * cam.zoom));
  line3(ctx, cam, tx - ca * 0.5, ty - sa * 0.5, 24.3, tx + ca * 0.5, ty + sa * 0.5, 24.3, "#3a3a36", Math.max(1, 0.15 * cam.zoom));
  ctx.globalAlpha = 1;
}

/** Ruine: Mauerreste unterschiedlicher Höhe, Schutt, verkohlte Balken */
function drawRuin(ctx: CanvasRenderingContext2D, cam: Camera, h: House, t: number) {
  const c = houseColors(h);
  const wallCol = h.burnt ? shade(c.wall, 0.55).replace("rgb", "rgb") : c.wall;
  const hexWall = h.burnt ? "#5a524a" : c.wall;
  void wallCol;
  onGround(ctx, cam, h.x, h.y, h.a, 0, () => {
    ctx.fillStyle = h.burnt ? "rgba(35,30,26,0.9)" : "rgba(70,62,52,0.85)";
    ctx.fillRect(-h.w / 2 - 1.8, -h.h / 2 - 1.8, h.w + 3.6, h.h + 3.6);
    for (let k = 0; k < 26; k++) {
      const a = hash(k, Math.round(h.x)), b = hash(Math.round(h.y), k);
      ctx.fillStyle = k % 3 ? "rgba(130,118,100,0.95)" : h.style === "brick" ? "rgba(150,85,65,0.95)" : "rgba(95,80,60,0.95)";
      ctx.save();
      ctx.translate((a - 0.5) * (h.w + 2), (b - 0.5) * (h.h + 2));
      ctx.rotate(a * 6);
      ctx.fillRect(-0.4, -0.3, 0.5 + a * 1.4, 0.4 + b * 0.8);
      ctx.restore();
    }
  });
  const t0 = 0.45;
  const walls: [number, number, number, number][] = [
    [-h.w / 2, -h.h / 2, h.w / 2, -h.h / 2], [h.w / 2, -h.h / 2, h.w / 2, h.h / 2],
    [h.w / 2, h.h / 2, -h.w / 2, h.h / 2], [-h.w / 2, h.h / 2, -h.w / 2, -h.h / 2],
  ];
  // Holzhäuser und Scheunen brennen bis auf die Grundmauern ab
  const keepH = h.style === "wood" || h.kind === "barn" ? 0.35 : h.kind === "church" ? 0.8 : 0.75;
  walls.forEach(([x0, y0, x1, y1], wi) => {
    const len = Math.hypot(x1 - x0, y1 - y0), n = Math.max(2, Math.round(len / 1.6));
    for (let k = 0; k < n; k++) {
      const hgt = c.H * keepH * (0.15 + 0.85 * hash(wi * 31 + k, Math.round(h.x + h.y)));
      if (hgt < 0.35) continue;
      const f0 = k / n, f1 = (k + 1) / n;
      const a = toW(h, x0 + (x1 - x0) * f0, y0 + (y1 - y0) * f0), b = toW(h, x0 + (x1 - x0) * f1, y0 + (y1 - y0) * f1);
      const dx = b.x - a.x, dy = b.y - a.y, l = Math.hypot(dx, dy) || 1;
      const nx = (-dy / l) * t0, ny = (dx / l) * t0;
      prism(ctx, cam, [{ x: a.x + nx, y: a.y + ny }, { x: b.x + nx, y: b.y + ny }, { x: b.x - nx, y: b.y - ny }, { x: a.x - nx, y: a.y - ny }], 0, hgt, hexWall, hexWall);
    }
  });
  // verkohlte Balken
  for (let k = 0; k < 4; k++) {
    const p0 = toW(h, (hash(k, 1) - 0.5) * h.w * 0.8, (hash(k, 2) - 0.5) * h.h * 0.8);
    const p1 = toW(h, (hash(k, 3) - 0.5) * h.w * 0.8, (hash(k, 4) - 0.5) * h.h * 0.8);
    line3(ctx, cam, p0.x, p0.y, 0.2, p1.x, p1.y, 0.6 + hash(k, 5) * 1.5, "#2a2420", Math.max(1.5, 0.25 * cam.zoom));
  }
  if (h.kind === "church") drawTower(ctx, cam, h, 1);
  if (h.fire) drawFlames(ctx, cam, h, t, 0.6, h.fire * 0.5);
}

/** Flammen und Rauch über einem brennenden Haus */
function drawFlames(ctx: CanvasRenderingContext2D, cam: Camera, h: House, t: number, height: number, f: number) {
  const z = cam.zoom;
  const c = houseColors(h);
  const n = Math.max(3, Math.round(h.w / 2.2));
  for (let k = 0; k < n; k++) {
    if (hash(k, Math.round(h.x)) > f * 1.4 + 0.2) continue;
    const lx = -h.w / 2 + ((k + 0.5) / n) * h.w;
    const p = toW(h, lx, (hash(k, 4) - 0.5) * h.h * 0.4);
    const base = cam.toScreen(p.x, p.y, (c.H + c.rh * 0.6) * height);
    const fl = 0.6 + 0.4 * Math.sin(t * 11 + k * 2.3) * Math.sin(t * 7.3 + k);
    const hh = (1.2 + 2.6 * f) * fl * z, ww = (0.6 + 0.7 * f) * z;
    const g = ctx.createLinearGradient(base.x, base.y, base.x, base.y - hh);
    g.addColorStop(0, "rgba(255,210,90,0.95)");
    g.addColorStop(0.45, "rgba(255,120,30,0.85)");
    g.addColorStop(1, "rgba(200,40,10,0)");
    ctx.fillStyle = g;
    ctx.beginPath();
    ctx.moveTo(base.x - ww, base.y);
    ctx.quadraticCurveTo(base.x - ww * 0.6, base.y - hh * 0.6, base.x + Math.sin(t * 5 + k) * ww * 0.4, base.y - hh);
    ctx.quadraticCurveTo(base.x + ww * 0.6, base.y - hh * 0.6, base.x + ww, base.y);
    ctx.fill();
  }
  // Rauchsäule, vom Wind nach Osten getragen
  const top = cam.toScreen(h.x, h.y, c.H + c.rh);
  for (let k = 0; k < 10; k++) {
    const life = (t * 0.22 + hash(Math.round(h.x), k)) % 1;
    const p = cam.toScreen(h.x + life * 14, h.y - life * 5, c.H + c.rh + life * 30);
    ctx.fillStyle = `rgba(45,42,40,${(1 - life) * 0.45 * Math.min(1, f + 0.3)})`;
    ctx.beginPath();
    ctx.arc(p.x, p.y, (1.5 + life * 7) * z, 0, Math.PI * 2);
    ctx.fill();
  }
  // Glutschein auf dem Haus
  const glow = ctx.createRadialGradient(top.x, top.y, 0, top.x, top.y, h.w * z * 0.8);
  glow.addColorStop(0, `rgba(255,140,50,${0.25 * f})`);
  glow.addColorStop(1, "rgba(255,140,50,0)");
  ctx.fillStyle = glow;
  ctx.fillRect(top.x - h.w * z, top.y - h.w * z, h.w * z * 2, h.w * z * 2);
}

/** Boden im Inneren (bei abgedecktem Dach sieht man die Dielen) */
function drawFloor(ctx: CanvasRenderingContext2D, cam: Camera, h: House) {
  onGround(ctx, cam, h.x, h.y, h.a, 0.05, () => {
    ctx.fillStyle = h.style === "brick" ? "#7a6a58" : "#6b5440";
    ctx.fillRect(-h.w / 2, -h.h / 2, h.w, h.h);
    ctx.strokeStyle = "rgba(0,0,0,0.25)";
    ctx.lineWidth = 0.06;
    ctx.beginPath();
    for (let y = -h.h / 2 + 0.6; y < h.h / 2; y += 0.6) {
      ctx.moveTo(-h.w / 2, y);
      ctx.lineTo(h.w / 2, y);
    }
    // Zwischenwand
    ctx.moveTo(-h.w * 0.1, -h.h / 2);
    ctx.lineTo(-h.w * 0.1, h.h / 2);
    ctx.stroke();
    ctx.fillStyle = "rgba(0,0,0,0.25)";
    ctx.fillRect(-h.w * 0.1 - 0.12, -h.h / 2, 0.24, h.h * 0.4);
    ctx.fillRect(-h.w * 0.1 - 0.12, h.h * 0.1, 0.24, h.h * 0.4);
  });
}

/**
 * Ein Haus zeichnen. cutaway: Dach abgedeckt und Wände halb durchsichtig (eigene Besatzung drin,
 * Einheit dahinter oder Maus darüber), damit man die Soldaten an den Fenstern sieht.
 */
export function drawIsoHouse(ctx: CanvasRenderingContext2D, cam: Camera, h: House, cutaway: boolean, t = 0) {
  if (h.ruin) return drawRuin(ctx, cam, h, t);
  const c = houseColors(h);
  if (cutaway) drawFloor(ctx, cam, h);
  drawWalls(ctx, cam, h, c, cutaway ? 0.45 : 1, t);
  if (!cutaway) drawRoof(ctx, cam, h, c, 1);
  else {
    // nur die Mauerkrone, damit der Grundriss lesbar bleibt
    ctx.strokeStyle = "rgba(60,50,40,0.8)";
    ctx.lineWidth = Math.max(1, 0.25 * cam.zoom);
    const pts = rect(h.x, h.y, h.a, h.w, h.h).map((p) => cam.toScreen(p.x, p.y, c.H));
    polyPath(ctx, pts);
    ctx.stroke();
  }
  if (h.kind === "church") drawTower(ctx, cam, h, cutaway ? 0.5 : 1);
  if (h.fire) drawFlames(ctx, cam, h, t, 1, h.fire);
}

// ------------------------------------------------------------------ Boden: Höfe, Schatten

/** Höfe und Gärten am Boden */
export function drawYards(ctx: CanvasRenderingContext2D, m: { yards: { x: number; y: number; a: number; w: number; h: number; kind: string }[] }, B: { x0: number; y0: number; x1: number; y1: number }) {
  for (const y of m.yards) {
    if (y.x < B.x0 - 30 || y.x > B.x1 + 30 || y.y < B.y0 - 30 || y.y > B.y1 + 30) continue;
    ctx.save();
    ctx.translate(y.x, y.y);
    ctx.rotate(y.a);
    if (y.kind === "garden") {
      ctx.fillStyle = "#8c7650";
      ctx.fillRect(-y.w / 2, -y.h / 2, y.w, y.h);
      // Beete mit Kohl und Kartoffeln, dazwischen Wege (in einem Pfad, das spart viel Zeit)
      ctx.fillStyle = "#6f8a45";
      ctx.beginPath();
      for (let lx = -y.w / 2 + 1; lx < y.w / 2 - 0.5; lx += 1.8) ctx.rect(lx, -y.h / 2 + 0.8, 0.7, y.h - 1.6);
      ctx.fill();
      if (V.zoom > 4) {
        ctx.fillStyle = "rgba(90,120,55,0.9)";
        ctx.beginPath();
        for (let lx = -y.w / 2 + 1; lx < y.w / 2 - 0.5; lx += 1.8)
          for (let ly = -y.h / 2 + 1.2; ly < y.h / 2 - 1; ly += 0.9) {
            ctx.moveTo(lx + 0.67, ly);
            ctx.arc(lx + 0.35, ly, 0.32, 0, Math.PI * 2);
          }
        ctx.fill();
      }
    } else {
      ctx.fillStyle = "rgba(120,150,80,0.7)";
      ctx.fillRect(-y.w / 2, -y.h / 2, y.w, y.h);
      ctx.fillStyle = "rgba(240,235,200,0.35)"; // Fallobst und Blüten im Gras
      ctx.beginPath();
      for (let k = 0; k < 20; k++) ctx.rect((hash(k, Math.round(y.x)) - 0.5) * y.w, (hash(Math.round(y.y), k) - 0.5) * y.h, 0.25, 0.25);
      ctx.fill();
    }
    ctx.restore();
  }
}

/** Konvexe Hülle (monotone Kette) */
function hull(pts: P3[]): P3[] {
  const p = [...pts].sort((a, b) => a.x - b.x || a.y - b.y);
  const cross = (o: P3, a: P3, b: P3) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
  const lo: P3[] = [], hi: P3[] = [];
  for (const q of p) {
    while (lo.length >= 2 && cross(lo[lo.length - 2], lo[lo.length - 1], q) <= 0) lo.pop();
    lo.push(q);
  }
  for (let i = p.length - 1; i >= 0; i--) {
    const q = p[i];
    while (hi.length >= 2 && cross(hi[hi.length - 2], hi[hi.length - 1], q) <= 0) hi.pop();
    hi.push(q);
  }
  return lo.slice(0, -1).concat(hi.slice(0, -1));
}

/**
 * Schatten aller Häuser und Bäume im Ausschnitt, in Weltkoordinaten (Bodentransformation aktiv).
 * Weiche Ränder: die Formen werden weit ausserhalb gezeichnet und nur ihr verwischter Schatten
 * (shadowBlur) ins Bild verschoben.
 */
export function drawHouseShadows(ctx: CanvasRenderingContext2D, houses: House[], trees: Tree[], B: { x0: number; y0: number; x1: number; y1: number }, extra: { x: number; y: number; a: number; w: number; h: number; H: number }[] = []) {
  const T = ctx.getTransform();
  const scale = Math.hypot(T.a, T.b);
  // weiche Ränder nur nah heran (der Weichzeichner ist teuer); weiter weg einfache Flächen
  const soft = scale > 3;
  const OFF = soft ? 100000 : 0;
  ctx.save();
  const setShadow = (col: string, blur: number) => {
    if (soft) {
      ctx.shadowOffsetX = -T.a * OFF;
      ctx.shadowOffsetY = -T.b * OFF;
      ctx.shadowBlur = blur;
      ctx.shadowColor = col;
      ctx.fillStyle = "#000";
    } else ctx.fillStyle = col;
  };
  setShadow("rgba(18,24,14,0.34)", Math.max(1.5, scale * 0.9));
  ctx.beginPath();
  const add = (x: number, y: number, a: number, w: number, hh: number, H: number) => {
    const foot = rect(x + OFF, y, a, w, hh);
    const top = foot.map((p) => ({ x: p.x + SUN.x * H, y: p.y + SUN.y * H }));
    const hl = hull(foot.concat(top));
    hl.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
    ctx.closePath();
  };
  for (const h of houses) {
    if (h.x < B.x0 - 40 || h.x > B.x1 + 20 || h.y < B.y0 - 40 || h.y > B.y1 + 20) continue;
    const c = houseColors(h);
    const H = h.ruin ? c.H * 0.4 : c.H + c.rh * 0.65;
    add(h.x, h.y, h.a, h.w, h.h, H);
    if (h.kind === "church" && !h.ruin) {
      const ca = Math.cos(h.a), sa = Math.sin(h.a);
      add(h.x + ca * (h.w / 2 + 3), h.y + sa * (h.w / 2 + 3), h.a, 7, 7, 20);
    }
  }
  for (const e of extra) add(e.x, e.y, e.a, e.w, e.h, e.H);
  ctx.fill();
  // Kontaktschatten direkt an den Mauern (Umgebungsverdeckung)
  setShadow("rgba(10,14,8,0.35)", Math.max(1, scale * 0.5));
  ctx.beginPath();
  for (const h of houses) {
    if (h.ruin || h.x < B.x0 - 20 || h.x > B.x1 + 20 || h.y < B.y0 - 20 || h.y > B.y1 + 20) continue;
    rect(h.x + OFF, h.y, h.a, h.w + 0.8, h.h + 0.8).forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
    ctx.closePath();
  }
  ctx.fill();
  // Bäume: Kronenschatten, für Kiefern lang gestreckt
  setShadow("rgba(18,24,14,0.28)", Math.max(2, scale * 1.4));
  ctx.beginPath();
  if (scale > 2.2) for (const t of trees) {
    if (t.x < B.x0 - 25 || t.x > B.x1 + 10 || t.y < B.y0 - 25 || t.y > B.y1 + 10) continue;
    const H = t.conifer ? 11 : 6.5;
    const cx = t.x + SUN.x * H + OFF, cy = t.y + SUN.y * H;
    ctx.moveTo(cx + t.r * 1.2, cy);
    ctx.ellipse(cx, cy, t.r * 1.2, t.r * 0.9, 0.6, 0, Math.PI * 2);
    // Stammschatten
    ctx.moveTo(t.x + OFF, t.y);
    ctx.lineTo(t.x + OFF + SUN.x * H * 0.8 + 0.2, t.y + SUN.y * H * 0.8);
    ctx.lineTo(t.x + OFF + SUN.x * H * 0.8 - 0.2, t.y + SUN.y * H * 0.8 + 0.3);
    ctx.closePath();
  }
  ctx.fill();
  ctx.restore();
}

/** Abzeichen über einem besetzten Haus: Männer drin / Plätze, in Teamfarbe; dazu Brandwarnung */
export function houseOverlay(ctx: CanvasRenderingContext2D, cam: Camera, h: House, men: number, slots: number, color: string | null, hover: boolean) {
  const c = houseColors(h);
  const p = cam.toScreen(h.x, h.y, c.H + c.rh + 2);
  if (hover) {
    // Umriss des Hauses als Ziel zum Besetzen
    ctx.strokeStyle = "rgba(255,255,255,0.95)";
    ctx.lineWidth = 2;
    ctx.setLineDash([6, 4]);
    polyPath(ctx, rect(h.x, h.y, h.a, h.w + 1, h.h + 1).map((q) => cam.toScreen(q.x, q.y, 0)));
    ctx.stroke();
    ctx.setLineDash([]);
  }
  if (!men && !hover && !h.fire) return;
  const txt = h.fire && h.fire > 0.25 ? `Brand ${men ? "· " + men + "/" + slots : ""}` : `${men}/${slots}`;
  ctx.font = "600 12px system-ui, sans-serif";
  const tw = ctx.measureText(txt).width + 26;
  ctx.fillStyle = "rgba(20,22,18,0.82)";
  ctx.beginPath();
  ctx.roundRect(p.x - tw / 2, p.y - 20, tw, 18, 9);
  ctx.fill();
  ctx.strokeStyle = h.fire && h.fire > 0.25 ? "#ff8a3d" : color ?? "#ddd";
  ctx.lineWidth = 1.5;
  ctx.stroke();
  // Männchen
  const ix = p.x - tw / 2 + 10, iy = p.y - 11;
  ctx.fillStyle = color ?? "#ddd";
  ctx.beginPath();
  ctx.arc(ix, iy - 3, 2.4, 0, Math.PI * 2);
  ctx.fill();
  ctx.fillRect(ix - 2.5, iy, 5, 5);
  ctx.fillStyle = "#f2efe6";
  ctx.textAlign = "left";
  ctx.fillText(txt, ix + 7, p.y - 7);
  ctx.textAlign = "center";
}

/** Flammen auch für Ruinen von aussen aufrufbar */
export function drawHouseFire(ctx: CanvasRenderingContext2D, cam: Camera, h: House, t: number) {
  if (h.fire) drawFlames(ctx, cam, h, t, h.ruin ? 0.6 : 1, h.ruin ? h.fire * 0.5 : h.fire);
}
