// Effekte im Stil von Defilade: Explosionen aus Partikeln (Blitz, Feuerball, Erdfontäne,
// fliegende Erdbrocken und Splitter, Druckwellenring, Staubwolke), Rauchschwaden aus weichen
// Ballen, die mit dem Wind treiben, Blutlachen unter Verwundeten und Gefallenen.
// Alles hier ist reine Darstellung; die Simulation kennt nur Fx-Ereignisse und Rauchwolken.

import type { World } from "../sim/world";
import type { Camera } from "./camera";
import { hash } from "./prim";

interface Particle {
  x: number;
  y: number;
  h: number;
  vx: number;
  vy: number;
  vh: number;
  t0: number;
  life: number;
  size: number;
  kind: "dirt" | "spark" | "fire" | "smoke" | "debris";
  rot: number;
}

const puffs = new Map<string, HTMLCanvasElement>();
/** weicher Rauchballen als Bild, je Farbe einmal erzeugt */
function puff(r: number, g: number, b: number): HTMLCanvasElement {
  const key = `${r},${g},${b}`;
  let c = puffs.get(key);
  if (c) return c;
  c = document.createElement("canvas");
  c.width = c.height = 64;
  const x = c.getContext("2d")!;
  const gr = x.createRadialGradient(32, 32, 0, 32, 32, 32);
  gr.addColorStop(0, `rgba(${r},${g},${b},0.9)`);
  gr.addColorStop(0.45, `rgba(${r},${g},${b},0.55)`);
  gr.addColorStop(1, `rgba(${r},${g},${b},0)`);
  x.fillStyle = gr;
  x.fillRect(0, 0, 64, 64);
  // etwas Struktur im Ballen
  for (let k = 0; k < 6; k++) {
    const g2 = x.createRadialGradient(18 + hash(k, 1) * 28, 18 + hash(k, 2) * 28, 0, 18 + hash(k, 1) * 28, 18 + hash(k, 2) * 28, 14);
    g2.addColorStop(0, `rgba(${Math.min(255, r + 25)},${Math.min(255, g + 25)},${Math.min(255, b + 25)},0.35)`);
    g2.addColorStop(1, `rgba(${r},${g},${b},0)`);
    x.fillStyle = g2;
    x.fillRect(0, 0, 64, 64);
  }
  puffs.set(key, c);
  return c;
}

interface Mark {
  x0: number;
  y0: number;
  x1: number;
  y1: number;
  /** halber Abstand der Ketten bzw. Räder in m */
  half: number;
  t0: number;
  track: boolean;
}

export class Effects {
  private parts: Particle[] = [];
  private seen = -1;
  private last = 0;
  /** Spuren von Ketten und Rädern im Boden */
  private marks: Mark[] = [];
  private lastPos = new Map<number, { x: number; y: number; ex: number }>();
  /** Vergrösserung der Fahrzeuge (aus der Kamera), damit die Spuren unter den Ketten liegen */
  vehScale = 1.4;

  /** neue Explosionen in Partikel umsetzen und alle Partikel weiterrechnen */
  update(w: World) {
    const now = w.time;
    const dt = Math.max(0, Math.min(0.1, now - this.last));
    this.last = now;
    for (const f of w.fx) {
      if (f.kind !== "boom" || f.t0 <= this.seen || f.t0 > now) continue;
      this.spawnBoom(f.x0, f.y0, f.r, f.t0, Math.round(f.x0 * 7 + f.y0 * 13 + f.t0 * 100));
    }
    this.seen = now;
    // Fahrspuren und Auspuffqualm
    for (const u of w.units) {
      if (!u.armored && !u.lorry && u.def.mobility !== "wheel") continue;
      if (u.dead) continue;
      const lp = this.lastPos.get(u.id);
      if (!lp) {
        this.lastPos.set(u.id, { x: u.x, y: u.y, ex: now });
        continue;
      }
      const d = Math.hypot(u.x - lp.x, u.y - lp.y);
      if (d > 1.2) {
        if (d < 15) this.marks.push({ x0: lp.x, y0: lp.y, x1: u.x, y1: u.y, half: ((u.def.look.wid ?? 2.2) / 2 - 0.25) * this.vehScale, t0: now, track: u.def.mobility === "track" });
        lp.x = u.x;
        lp.y = u.y;
      }
      if (u.moving && now - lp.ex > 0.22) {
        lp.ex = now;
        const L = ((u.def.look.len ?? 4.5) / 2) * this.vehScale;
        const ex = u.x - Math.cos(u.heading) * L, ey = u.y - Math.sin(u.heading) * L;
        this.parts.push({ x: ex, y: ey, h: 1.2, vx: -Math.cos(u.heading) * 0.6, vy: -Math.sin(u.heading) * 0.6, vh: 1.2, t0: now, life: 2.2, size: 0.45, kind: "smoke", rot: 0 });
      }
    }
    if (this.marks.length > 3000) this.marks.splice(0, this.marks.length - 3000);
    const g = 9.81;
    for (const p of this.parts) {
      if (p.kind === "smoke" || p.kind === "fire") {
        p.x += (p.vx + 0.55) * dt;
        p.y += (p.vy - 0.18) * dt;
        p.h += p.vh * dt;
        p.vh *= 0.97;
        p.vx *= 0.95;
        p.vy *= 0.95;
        continue;
      }
      p.x += p.vx * dt;
      p.y += p.vy * dt;
      p.h += p.vh * dt;
      p.vh -= g * dt;
      p.rot += dt * 8;
      if (p.h < 0) {
        p.h = 0;
        p.vx *= 0.3;
        p.vy *= 0.3;
        p.vh = 0;
      }
    }
    this.parts = this.parts.filter((p) => now - p.t0 < p.life);
    if (this.parts.length > 1800) this.parts.splice(0, this.parts.length - 1800);
  }

  private spawnBoom(x: number, y: number, r: number, t0: number, seed: number) {
    const big = r >= 12;
    const n = Math.round(10 + r * 1.6);
    const R = (k: number, j: number) => hash(seed + k, j);
    // Erdbrocken in die Höhe
    for (let k = 0; k < n; k++) {
      const a = R(k, 1) * Math.PI * 2, sp = (2 + R(k, 2) * 6) * (0.6 + r * 0.04);
      this.parts.push({ x, y, h: 0.3, vx: Math.cos(a) * sp, vy: Math.sin(a) * sp, vh: 5 + R(k, 3) * (6 + r * 0.6), t0, life: 1.6 + R(k, 4) * 1.4, size: 0.12 + R(k, 5) * 0.28 * (big ? 1.6 : 1), kind: R(k, 6) < 0.25 ? "debris" : "dirt", rot: R(k, 7) * 6 });
    }
    // Funken
    for (let k = 0; k < 8; k++) {
      const a = R(k, 11) * Math.PI * 2, sp = 8 + R(k, 12) * 10;
      this.parts.push({ x, y, h: 0.5, vx: Math.cos(a) * sp, vy: Math.sin(a) * sp, vh: 3 + R(k, 13) * 8, t0, life: 0.35 + R(k, 14) * 0.3, size: 0.08, kind: "spark", rot: 0 });
    }
    // Feuerball
    for (let k = 0; k < (big ? 7 : 4); k++) {
      const a = R(k, 21) * Math.PI * 2, sp = 1 + R(k, 22) * 2.5;
      this.parts.push({ x, y, h: 0.6 + R(k, 23) * r * 0.15, vx: Math.cos(a) * sp, vy: Math.sin(a) * sp, vh: 1.5 + R(k, 24) * 2, t0, life: 0.45 + R(k, 25) * 0.3, size: r * (0.18 + R(k, 26) * 0.12), kind: "fire", rot: 0 });
    }
    // Staub- und Pulverdampf, steigt und treibt ab
    for (let k = 0; k < (big ? 12 : 7); k++) {
      const a = R(k, 31) * Math.PI * 2, sp = 1 + R(k, 32) * r * 0.25;
      this.parts.push({ x: x + Math.cos(a) * r * 0.15, y: y + Math.sin(a) * r * 0.15, h: 0.5 + R(k, 33) * r * 0.25, vx: Math.cos(a) * sp, vy: Math.sin(a) * sp, vh: 0.6 + R(k, 34) * 1.6, t0, life: 4 + R(k, 35) * 5, size: r * (0.25 + R(k, 36) * 0.2), kind: "smoke", rot: R(k, 37) });
    }
  }

  /** Boden: Fahrspuren, Druckwellenring */
  drawGround(ctx: CanvasRenderingContext2D, w: World) {
    // Ketten- und Reifenspuren, nach drei Minuten verblasst
    if (this.marks.length) {
      ctx.lineCap = "butt";
      for (const mk of this.marks) {
        const age = w.time - mk.t0;
        if (age > 180) continue;
        const a = (1 - age / 180) * (mk.track ? 0.32 : 0.22);
        const dx = mk.x1 - mk.x0, dy = mk.y1 - mk.y0, l = Math.hypot(dx, dy) || 1;
        const nx = (-dy / l) * mk.half, ny = (dx / l) * mk.half;
        ctx.strokeStyle = `rgba(62,50,34,${a})`;
        ctx.lineWidth = mk.track ? 0.42 * (this.vehScale / 1.4) : 0.25;
        ctx.beginPath();
        ctx.moveTo(mk.x0 + nx, mk.y0 + ny);
        ctx.lineTo(mk.x1 + nx, mk.y1 + ny);
        ctx.moveTo(mk.x0 - nx, mk.y0 - ny);
        ctx.lineTo(mk.x1 - nx, mk.y1 - ny);
        ctx.stroke();
        if (mk.track) {
          // Stollenabdrücke
          ctx.strokeStyle = `rgba(40,32,22,${a * 0.8})`;
          ctx.lineWidth = 0.08;
          ctx.beginPath();
          for (let d = 0; d < l; d += 0.35) {
            const x = mk.x0 + (dx * d) / l, y = mk.y0 + (dy * d) / l;
            for (const sg of [-1, 1]) {
              ctx.moveTo(x + nx * sg - (nx / mk.half) * 0.2, y + ny * sg - (ny / mk.half) * 0.2);
              ctx.lineTo(x + nx * sg + (nx / mk.half) * 0.2, y + ny * sg + (ny / mk.half) * 0.2);
            }
          }
          ctx.stroke();
        }
      }
      ctx.lineCap = "round";
    }
    for (const f of w.fx) {
      if (f.kind !== "boom") continue;
      const age = w.time - f.t0;
      if (age < 0 || age > 0.5) continue;
      const k = age / 0.5;
      ctx.strokeStyle = `rgba(255,240,210,${0.5 * (1 - k)})`;
      ctx.lineWidth = f.r * 0.12 * (1 - k) + 0.1;
      ctx.beginPath();
      ctx.arc(f.x0, f.y0, f.r * (0.3 + k * 1.6), 0, Math.PI * 2);
      ctx.stroke();
    }
  }

  /** Blitz, Feuerball, Brocken, Funken und Rauch über allem */
  draw(ctx: CanvasRenderingContext2D, cam: Camera, w: World) {
    const z = cam.zoom;
    const now = w.time;
    // Mündungsblitz der Explosion: kurzer, sehr heller Kern
    for (const f of w.fx) {
      if (f.kind !== "boom") continue;
      const age = now - f.t0;
      if (age < 0 || age > 0.18) continue;
      const k = 1 - age / 0.18;
      const c = cam.toScreen(f.x0, f.y0, f.r * 0.2);
      const R = f.r * z * (0.5 + 0.5 * (1 - k)) * 0.9;
      const g = ctx.createRadialGradient(c.x, c.y, 0, c.x, c.y, R);
      g.addColorStop(0, `rgba(255,255,235,${k})`);
      g.addColorStop(0.35, `rgba(255,220,120,${0.85 * k})`);
      g.addColorStop(1, "rgba(255,150,40,0)");
      ctx.fillStyle = g;
      ctx.fillRect(c.x - R, c.y - R, R * 2, R * 2);
    }
    const grey = puff(120, 112, 100), dust = puff(150, 132, 104), fireP = puff(255, 150, 50), exhaust = puff(70, 68, 64);
    // erst Rauch (hinten), dann Feuer, dann Brocken
    const sorted = this.parts;
    for (const p of sorted) {
      const age = now - p.t0;
      if (age < 0) continue;
      const k = age / p.life;
      const c = cam.toScreen(p.x, p.y, p.h);
      if (p.kind === "smoke") {
        const s = p.size * (1 + k * 2.2) * z;
        const small = p.size < 1;
        ctx.globalAlpha = Math.min(1, age * 4) * (1 - k) * (small ? 0.4 : 0.55);
        ctx.drawImage(small ? exhaust : k < 0.25 ? grey : dust, c.x - s, c.y - s, s * 2, s * 2);
      } else if (p.kind === "fire") {
        const s = p.size * (1 + k * 1.4) * z;
        ctx.globalAlpha = (1 - k) * 0.95;
        ctx.drawImage(fireP, c.x - s, c.y - s, s * 2, s * 2);
        if (k > 0.5) {
          ctx.globalAlpha = (k - 0.5) * 0.8;
          ctx.drawImage(puff(60, 55, 50), c.x - s, c.y - s * 1.1, s * 2, s * 2);
        }
      }
    }
    ctx.globalAlpha = 1;
    for (const p of sorted) {
      const age = now - p.t0;
      if (age < 0) continue;
      const k = age / p.life;
      if (p.kind === "dirt" || p.kind === "debris") {
        const c = cam.toScreen(p.x, p.y, p.h);
        const s = Math.max(1, p.size * z);
        ctx.globalAlpha = k > 0.8 ? (1 - k) * 5 : 1;
        ctx.fillStyle = p.kind === "dirt" ? "#4e3e2c" : "#2a2622";
        ctx.save();
        ctx.translate(c.x, c.y);
        ctx.rotate(p.rot);
        ctx.fillRect(-s, -s * 0.6, s * 2, s * 1.2);
        ctx.restore();
        // Erdschleier hinter fliegenden Brocken
        if (p.h > 0.5 && p.kind === "dirt") {
          ctx.globalAlpha = 0.18 * (1 - k);
          ctx.fillStyle = "#6a5840";
          ctx.beginPath();
          ctx.arc(c.x, c.y + s * 2, s * 2.2, 0, Math.PI * 2);
          ctx.fill();
        }
      } else if (p.kind === "spark") {
        const c = cam.toScreen(p.x, p.y, p.h), c2 = cam.toScreen(p.x - p.vx * 0.04, p.y - p.vy * 0.04, p.h - p.vh * 0.04);
        ctx.globalAlpha = 1 - k;
        ctx.strokeStyle = "#ffe9a0";
        ctx.lineWidth = Math.max(1, 0.06 * z);
        ctx.beginPath();
        ctx.moveTo(c.x, c.y);
        ctx.lineTo(c2.x, c2.y);
        ctx.stroke();
      }
    }
    ctx.globalAlpha = 1;
  }

  /** Rauchwolken der Simulation (Nebel, Staub, Brandrauch): viele weiche Ballen, nah heran dicht */
  drawSmokes(ctx: CanvasRenderingContext2D, cam: Camera, w: World) {
    const z = cam.zoom;
    const colors = { grenade: puff(228, 228, 222), dust: puff(158, 142, 116), fire: puff(72, 68, 64) };
    for (let i = 0; i < w.smokes.length; i++) {
      const s = w.smokes[i];
      const n = w.smokeNow(s);
      if (!n || n.d < 0.03 || !cam.visible(n.x, n.y, n.r + 10)) continue;
      const age = w.time - s.t0;
      const count = Math.min(22, 6 + Math.round(n.r / 1.3));
      const img = colors[s.kind];
      for (let k = 0; k < count; k++) {
        const a = hash(i * 31 + Math.round(s.t0 * 10), k) * Math.PI * 2;
        const rr = Math.sqrt(hash(k, Math.round(s.t0 * 10) + i)) * n.r * 0.75;
        // jeder Ballen wallt langsam
        const wob = Math.sin(age * 0.6 + k * 1.7) * 0.6;
        const x = n.x + Math.cos(a) * rr + wob, y = n.y + Math.sin(a) * rr * 0.8;
        const h = (s.kind === "fire" ? 3 + k * 0.6 : 0.8) + hash(k, 5) * n.r * 0.35 + (s.kind === "fire" ? age * 0.4 : 0);
        const c = cam.toScreen(x, y, h);
        const size = (n.r * 0.45 + hash(k, 9) * n.r * 0.35) * z;
        ctx.globalAlpha = Math.min(1, n.d) * (s.kind === "grenade" ? 0.62 : 0.45);
        ctx.drawImage(img, c.x - size, c.y - size, size * 2, size * 2);
      }
    }
    ctx.globalAlpha = 1;
  }
}

/** Blutlache am Boden (Bodentransformation aktiv): wächst mit der Zeit */
export function bloodPool(ctx: CanvasRenderingContext2D, x: number, y: number, seed: number, grow: number) {
  const g = Math.max(0.15, Math.min(1, grow));
  ctx.fillStyle = "rgba(92,14,12,0.62)";
  ctx.beginPath();
  for (let k = 0; k < 9; k++) {
    const a = (k / 9) * Math.PI * 2;
    const r = (0.35 + 0.45 * hash(seed, k)) * g;
    const px = x + Math.cos(a) * r * 1.2, py = y + Math.sin(a) * r * 0.9;
    if (k) ctx.lineTo(px, py);
    else ctx.moveTo(px, py);
  }
  ctx.closePath();
  ctx.fill();
  ctx.fillStyle = "rgba(60,8,8,0.5)";
  ctx.beginPath();
  ctx.ellipse(x + 0.1, y + 0.05, 0.3 * g, 0.22 * g, 0.4, 0, Math.PI * 2);
  ctx.fill();
}
