// Zeichnet Karte, Einheiten und Effekte auf ein Canvas.
// Das Gelände wird einmal vorberechnet (1 Pixel = 1 m) und danach nur noch skaliert.

import type { Nation } from "../data/types";
import { T, elevAt, type GameMap, type Point } from "../sim/map";
import type { Unit, World } from "../sim/world";
import { NATION_COLOR, symbolFor } from "./symbols";

export interface View {
  x: number; // linke obere Ecke in m
  y: number;
  zoom: number; // Pixel pro m
}

export interface Overlay {
  selected: Set<number>;
  box: { x0: number; y0: number; x1: number; y1: number } | null;
  hoverWorld: Point | null;
  placing: string | null;
  fireMode: boolean;
  showRanges: boolean;
}

function hash(a: number, b: number) {
  let h = (a * 374761393 + b * 668265263) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}

export function renderTerrain(m: GameMap): HTMLCanvasElement {
  const c = document.createElement("canvas");
  c.width = m.width;
  c.height = m.height;
  const ctx = c.getContext("2d")!;
  const img = ctx.createImageData(m.width, m.height);
  const d = img.data;
  const fields = [
    [176, 186, 120], // Wiese
    [196, 186, 128], // Stoppelfeld
    [160, 176, 104],
    [186, 170, 118], // Acker
    [170, 182, 112],
  ];
  for (let y = 0; y < m.height; y++) {
    for (let x = 0; x < m.width; x++) {
      const cx = Math.floor(x / m.cell), cy = Math.floor(y / m.cell);
      const t = m.terrain[cy * m.w + cx];
      const e = elevAt(m, x, y);
      const ex = elevAt(m, x + 2, y), ey = elevAt(m, x, y + 2);
      // Schummerung: Licht von Nordwesten
      const shade = Math.max(-0.25, Math.min(0.25, ((e - ex) + (e - ey)) * 0.18));
      let r: number, g: number, b: number;
      if (t === T.FOREST) {
        const n = hash(x >> 3, y >> 3) * 18;
        [r, g, b] = [64 + n, 92 + n, 52 + n * 0.5];
      } else if (t === T.TOWN) {
        [r, g, b] = [168, 170, 140];
      } else {
        // Feldermuster
        const fx = Math.floor((x + Math.sin(y / 90) * 20) / 170), fy = Math.floor(y / 120);
        [r, g, b] = fields[Math.floor(hash(fx, fy) * fields.length)];
        if (((x + y) >> 2) % 7 === 0 && hash(fx, fy) > 0.6) [r, g, b] = [r - 8, g - 8, b - 6]; // Ackerfurchen
      }
      const k = 1 + shade;
      // Höhenlinien alle 5 m
      const contour = Math.floor(e / 5) !== Math.floor(ex / 5) || Math.floor(e / 5) !== Math.floor(ey / 5);
      const cf = contour && t !== T.RIVER ? 0.85 : 1;
      const i = (y * m.width + x) * 4;
      d[i] = r * k * cf;
      d[i + 1] = g * k * cf;
      d[i + 2] = b * k * cf;
      d[i + 3] = 255;
    }
  }
  ctx.putImageData(img, 0, 0);

  // Fluss mit weichem Ufer
  ctx.lineCap = "round";
  ctx.lineJoin = "round";
  const line = (pts: Point[]) => {
    ctx.beginPath();
    pts.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
    ctx.stroke();
  };
  ctx.strokeStyle = "rgba(70,110,140,0.45)";
  ctx.lineWidth = 72;
  line(m.river);
  ctx.strokeStyle = "#5f87a6";
  ctx.lineWidth = 58;
  line(m.river);

  // Strassen
  for (const r of m.roads) {
    ctx.strokeStyle = "#7d6a4c";
    ctx.lineWidth = 11;
    line(r);
    ctx.strokeStyle = "#cdb98f";
    ctx.lineWidth = 7;
    line(r);
  }

  // Brücken und Furt
  for (let cy = 0; cy < m.h; cy++)
    for (let cx = 0; cx < m.w; cx++) {
      const t = m.terrain[cy * m.w + cx];
      if (t === T.BRIDGE) {
        ctx.fillStyle = "#6b5236";
        ctx.fillRect(cx * m.cell, cy * m.cell + 6, m.cell, m.cell - 12);
      } else if (t === T.FORD) {
        ctx.fillStyle = "rgba(214,196,150,0.75)";
        ctx.fillRect(cx * m.cell - 3, cy * m.cell + 2, m.cell + 6, m.cell - 4);
        ctx.fillStyle = "rgba(95,135,166,0.5)";
        for (let k = 0; k < 3; k++) ctx.fillRect(cx * m.cell, cy * m.cell + 5 + k * 6, m.cell, 1.5);
      }
    }

  // Baumkronen
  for (let cy = 0; cy < m.h; cy++)
    for (let cx = 0; cx < m.w; cx++) {
      if (m.terrain[cy * m.w + cx] !== T.FOREST) continue;
      for (let k = 0; k < 5; k++) {
        const x = cx * m.cell + hash(cx * 7 + k, cy) * m.cell, y = cy * m.cell + hash(cx, cy * 5 + k) * m.cell;
        const rr = 4 + hash(cx + k, cy + k) * 5;
        ctx.fillStyle = k % 2 ? "rgba(38,64,34,0.55)" : "rgba(82,116,62,0.6)";
        ctx.beginPath();
        ctx.arc(x, y, rr, 0, Math.PI * 2);
        ctx.fill();
      }
    }

  // Häuser
  for (const h of m.houses) {
    ctx.save();
    ctx.translate(h.x, h.y);
    ctx.rotate(h.a);
    ctx.fillStyle = "rgba(0,0,0,0.25)";
    ctx.fillRect(-h.w / 2 + 2, -h.h / 2 + 2, h.w, h.h);
    ctx.fillStyle = hash(Math.round(h.x), Math.round(h.y)) > 0.5 ? "#9a5a44" : "#7c6f66";
    ctx.fillRect(-h.w / 2, -h.h / 2, h.w, h.h);
    ctx.strokeStyle = "rgba(0,0,0,0.35)";
    ctx.lineWidth = 1;
    ctx.beginPath();
    ctx.moveTo(-h.w / 2, 0);
    ctx.lineTo(h.w / 2, 0);
    ctx.stroke();
    ctx.restore();
  }
  return c;
}

export class Renderer {
  private terrain: HTMLCanvasElement;
  constructor(private canvas: HTMLCanvasElement, private world: World) {
    this.terrain = renderTerrain(world.map);
  }

  /** aus Sicht welcher Seite gezeichnet wird (null = alles sichtbar) */
  get viewer(): Nation | null {
    return this.world.player;
  }

  isShown(u: Unit): boolean {
    const v = this.viewer;
    return !v || u.side === v || u.visible[v];
  }

  draw(view: View, ov: Overlay) {
    const ctx = this.canvas.getContext("2d")!;
    const W = this.canvas.width, H = this.canvas.height;
    const w = this.world, m = w.map;
    const z = view.zoom;
    ctx.setTransform(1, 0, 0, 1, 0, 0);
    ctx.fillStyle = "#2b2f2a";
    ctx.fillRect(0, 0, W, H);
    ctx.setTransform(z, 0, 0, z, -view.x * z, -view.y * z);
    ctx.imageSmoothingEnabled = true;
    ctx.drawImage(this.terrain, 0, 0);
    const px = 1 / z; // 1 Bildschirmpixel in m

    // Aufstellungszonen
    if (w.phase === "setup") {
      for (const side of ["DE", "PL"] as Nation[]) {
        const dz = m.deploy[side];
        ctx.fillStyle = side === w.player ? "rgba(255,255,255,0.13)" : "rgba(160,40,40,0.08)";
        ctx.fillRect(dz.x0, 0, dz.x1 - dz.x0, m.height);
        ctx.strokeStyle = side === w.player ? "rgba(255,255,255,0.6)" : "rgba(160,40,40,0.4)";
        ctx.lineWidth = 2 * px;
        ctx.setLineDash([10 * px, 6 * px]);
        ctx.strokeRect(dz.x0, 0, dz.x1 - dz.x0, m.height);
        ctx.setLineDash([]);
      }
    }

    // Eintrittspunkte für Verstärkungen
    if (w.player) {
      for (const e of m.entries[w.player]) {
        ctx.fillStyle = "rgba(255,255,255,0.7)";
        ctx.beginPath();
        const s = 9 * px, dir = w.player === "DE" ? 1 : -1;
        ctx.moveTo(e.x + dir * s, e.y);
        ctx.lineTo(e.x - dir * s, e.y - s);
        ctx.lineTo(e.x - dir * s, e.y + s);
        ctx.fill();
      }
    }

    // Kontrollzonen
    for (const zn of m.zones) {
      const col = zn.owner ? NATION_COLOR[zn.owner] : "#dddddd";
      ctx.fillStyle = col + "22";
      ctx.strokeStyle = col;
      ctx.lineWidth = 3 * px;
      ctx.beginPath();
      ctx.arc(zn.x, zn.y, zn.r, 0, Math.PI * 2);
      ctx.fill();
      ctx.strokeStyle = "rgba(0,0,0,0.45)";
      ctx.lineWidth = 5 * px;
      ctx.stroke();
      ctx.strokeStyle = col;
      ctx.lineWidth = 3 * px;
      ctx.setLineDash([14 * px, 8 * px]);
      ctx.stroke();
      ctx.setLineDash([]);
      ctx.font = `bold ${18 * px}px system-ui, sans-serif`;
      ctx.textAlign = "center";
      ctx.lineWidth = 4 * px;
      ctx.strokeStyle = "rgba(0,0,0,0.6)";
      const label = `${zn.id} · ${zn.name}`;
      ctx.strokeText(label, zn.x, zn.y - zn.r - 8 * px);
      ctx.fillStyle = col;
      ctx.fillText(label, zn.x, zn.y - zn.r - 8 * px);
    }

    // Wracks
    for (const f of w.fx) {
      if (f.kind !== "wreck") continue;
      ctx.fillStyle = "rgba(30,25,20,0.8)";
      ctx.beginPath();
      ctx.arc(f.x0, f.y0, Math.max(6, 5 * px), 0, Math.PI * 2);
      ctx.fill();
    }

    // Reichweiten und Wege der Auswahl
    for (const id of ov.selected) {
      const u = w.get(id);
      if (!u) continue;
      if (u.path.length) {
        ctx.strokeStyle = u.order.type === "attack" ? "rgba(255,120,90,0.8)" : "rgba(255,255,255,0.75)";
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
        ctx.moveTo(u.order.x - 55, u.order.y);
        ctx.lineTo(u.order.x + 55, u.order.y);
        ctx.moveTo(u.order.x, u.order.y - 55);
        ctx.lineTo(u.order.x, u.order.y + 55);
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

    // Geister: zuletzt gesehene Feinde
    const v = this.viewer;
    if (v) {
      for (const u of w.units) {
        if (u.side === v || u.visible[v]) continue;
        const ls = u.lastSeen[v];
        if (!ls || w.time - ls.t > 20) continue;
        this.drawSymbol(ctx, u, ls.x, ls.y, px, 0.35, false, z);
      }
    }

    // Einheiten
    for (const u of w.units) {
      if (!this.isShown(u)) continue;
      this.drawSymbol(ctx, u, u.x, u.y, px, 1, ov.selected.has(u.id), z);
    }

    // Effekte
    for (const f of w.fx) {
      const age = w.time - f.t0;
      if (age < 0) continue;
      const a = 1 - age / f.dur;
      if (f.kind === "tracer") {
        ctx.strokeStyle = `rgba(255,${f.r > 1 ? 200 : 235},${f.r > 1 ? 120 : 160},${a * 0.85})`;
        ctx.lineWidth = Math.max(f.r * 0.8, f.r * px);
        ctx.beginPath();
        ctx.moveTo(f.x0, f.y0);
        ctx.lineTo(f.x1, f.y1);
        ctx.stroke();
      } else if (f.kind === "boom") {
        const r = f.r * (0.6 + 0.6 * (1 - a));
        ctx.fillStyle = `rgba(255,170,60,${a * 0.7})`;
        ctx.beginPath();
        ctx.arc(f.x0, f.y0, Math.max(r, 3 * px), 0, Math.PI * 2);
        ctx.fill();
        ctx.fillStyle = `rgba(60,50,40,${a * 0.5})`;
        ctx.beginPath();
        ctx.arc(f.x0, f.y0, Math.max(r * 0.6, 2 * px), 0, Math.PI * 2);
        ctx.fill();
      } else if (f.kind === "muzzle") {
        ctx.fillStyle = `rgba(255,230,150,${a})`;
        ctx.beginPath();
        ctx.arc(f.x0, f.y0, 6 * px, 0, Math.PI * 2);
        ctx.fill();
      }
    }

    // Platzierungsvorschau
    if (ov.placing && ov.hoverWorld && w.player) {
      const ok = w.inDeployZone(w.player, ov.hoverWorld.x, ov.hoverWorld.y);
      ctx.strokeStyle = ok ? "rgba(255,255,255,0.9)" : "rgba(255,60,60,0.9)";
      ctx.lineWidth = 2 * px;
      ctx.beginPath();
      ctx.arc(ov.hoverWorld.x, ov.hoverWorld.y, 14 * px, 0, Math.PI * 2);
      ctx.stroke();
    }
    if (ov.fireMode && ov.hoverWorld) {
      ctx.strokeStyle = "rgba(255,80,50,0.9)";
      ctx.lineWidth = 2 * px;
      ctx.beginPath();
      ctx.arc(ov.hoverWorld.x, ov.hoverWorld.y, 40, 0, Math.PI * 2);
      ctx.stroke();
    }

    // Auswahlrahmen (Bildschirmkoordinaten)
    ctx.setTransform(1, 0, 0, 1, 0, 0);
    if (ov.box) {
      const { x0, y0, x1, y1 } = ov.box;
      ctx.strokeStyle = "rgba(255,255,255,0.9)";
      ctx.fillStyle = "rgba(255,255,255,0.08)";
      ctx.lineWidth = 1;
      ctx.fillRect(Math.min(x0, x1), Math.min(y0, y1), Math.abs(x1 - x0), Math.abs(y1 - y0));
      ctx.strokeRect(Math.min(x0, x1), Math.min(y0, y1), Math.abs(x1 - x0), Math.abs(y1 - y0));
    }
  }

  private drawSymbol(ctx: CanvasRenderingContext2D, u: Unit, x: number, y: number, px: number, alpha: number, selected: boolean, zoom: number) {
    const friend = !this.viewer ? u.side === "DE" : u.side === this.viewer;
    const sym = symbolFor(u.def, friend);
    const scale = Math.min(1.25, Math.max(0.7, 0.75 + zoom * 0.35));
    const sw = (sym.width / 2) * scale * px, sh = (sym.height / 2) * scale * px;
    ctx.globalAlpha = alpha;
    if (selected) {
      ctx.strokeStyle = "rgba(255,255,255,0.85)";
      ctx.lineWidth = 1.5 * px;
      ctx.beginPath();
      ctx.arc(x, y, Math.max(sw, sh) * 0.6, 0, Math.PI * 2);
      ctx.stroke();
    }
    // Fahrzeuge: Blickrichtung
    if (u.armored && alpha === 1) {
      ctx.strokeStyle = "rgba(0,0,0,0.7)";
      ctx.lineWidth = 2.5 * px;
      ctx.beginPath();
      ctx.moveTo(x, y);
      ctx.lineTo(x + Math.cos(u.heading) * 22 * px, y + Math.sin(u.heading) * 22 * px);
      ctx.stroke();
    }
    ctx.drawImage(sym, x - sw / 2, y - sh / 2, sw, sh);
    ctx.globalAlpha = 1;
    if (alpha < 1) return;

    // Stärke- und Unterdrückungsbalken
    const bw = 26 * px, bh = 3 * px, by = y + sh / 2 + 2 * px;
    ctx.fillStyle = "rgba(0,0,0,0.6)";
    ctx.fillRect(x - bw / 2 - px, by - px, bw + 2 * px, bh * 2 + 3 * px);
    const r = Math.max(0, u.ratio);
    ctx.fillStyle = r > 0.6 ? "#7ccf5a" : r > 0.3 ? "#e3c344" : "#e05a3a";
    ctx.fillRect(x - bw / 2, by, bw * r, bh);
    ctx.fillStyle = u.state === "routed" ? "#ff3b2f" : u.state === "pinned" ? "#ff9b2f" : "#f0d890";
    ctx.fillRect(x - bw / 2, by + bh + px, (bw * Math.min(100, u.supp)) / 100, bh);

    if (zoom > 0.55 || selected) {
      ctx.font = `${11 * px}px system-ui, sans-serif`;
      ctx.textAlign = "center";
      ctx.lineWidth = 3 * px;
      ctx.strokeStyle = "rgba(0,0,0,0.65)";
      const label = u.state === "routed" ? `${u.def.short} – Rückzug` : u.state === "pinned" ? `${u.def.short} – niedergehalten` : u.def.short;
      ctx.strokeText(label, x, by + bh * 2 + 13 * px);
      ctx.fillStyle = u.state === "ok" ? "#fff" : "#ffb070";
      ctx.fillText(label, x, by + bh * 2 + 13 * px);
    }
    if (u.setupLeft > 0 && !u.moving && u.def.setup > 0) {
      ctx.fillStyle = "rgba(255,255,255,0.85)";
      ctx.font = `${10 * px}px system-ui, sans-serif`;
      ctx.fillText(`in Stellung ${Math.ceil(u.setupLeft)} s`, x, y - sh / 2 - 4 * px);
    }
  }
}
