// Partikeleffekte der Nahansicht: Mündungsfeuer, Leuchtspur, Einschläge, Explosionen,
// Feuer, Rauch, Staub, Trümmer. Reine Darstellung, die Simulation weiss davon nichts.
//
// Ablauf pro Bild:
//  1. Der Renderer liest die Ereignisse der Simulation (Schuss, Einschlag, Abschuss, Einsturz)
//     und ruft die passenden Erzeuger auf (muzzle, tracer, explosion ...).
//  2. update(): Partikel bewegen (Wind, Auftrieb, Schwerkraft), Emitter (brennende Wracks)
//     erzeugen neue Partikel, Geschosse fliegen weiter und lösen beim Ankommen den Einschlag aus.
//  3. drawLow() zeichnet Staub und Trümmer unter den Baumkronen, drawHigh() Rauch, Feuer und
//     Lichter darüber. Leuchtende Teile werden additiv gemischt ("lighter").

export interface Particle {
  x: number;
  y: number;
  z: number;
  vx: number;
  vy: number;
  vz: number;
  age: number;
  life: number;
  size: number;
  grow: number;
  kind: number;
  rot: number;
  alpha: number;
  /** Farbvariante */
  tone: number;
}

const K = { SMOKE: 0, FIRE: 1, SPARK: 2, DEBRIS: 3, DUST: 4, FLASH: 5, RING: 6, EMBER: 7, BRICK: 8, WATER: 9 } as const;

interface Shell {
  x0: number;
  y0: number;
  x1: number;
  y1: number;
  t: number;
  dur: number;
  color: string;
  width: number;
  len: number;
  glow: boolean;
  onHit: (() => void) | null;
}

interface Emitter {
  x: number;
  y: number;
  until: number;
  t0: number;
  acc: number;
  /** 0 = Wrack brennt, 1 = Gebäude brennt, 2 = nur Rauch */
  kind: number;
  seed: number;
}

function softSprite(r: number, g: number, b: number, hard = 0.0): HTMLCanvasElement {
  const c = document.createElement("canvas");
  c.width = c.height = 64;
  const x = c.getContext("2d")!;
  const gr = x.createRadialGradient(32, 32, 0, 32, 32, 32);
  gr.addColorStop(0, `rgba(${r},${g},${b},1)`);
  gr.addColorStop(Math.max(0.05, hard), `rgba(${r},${g},${b},0.85)`);
  gr.addColorStop(0.6, `rgba(${r},${g},${b},0.35)`);
  gr.addColorStop(1, `rgba(${r},${g},${b},0)`);
  x.fillStyle = gr;
  x.fillRect(0, 0, 64, 64);
  return c;
}

/** Rauchwolke mit unregelmässigem Rand */
function puffSprite(r: number, g: number, b: number, seed: number): HTMLCanvasElement {
  const c = document.createElement("canvas");
  c.width = c.height = 96;
  const x = c.getContext("2d")!;
  let s = seed;
  const rnd = () => ((s = (s * 16807) % 2147483647) / 2147483647);
  for (let i = 0; i < 9; i++) {
    const cx = 48 + (rnd() - 0.5) * 34, cy = 48 + (rnd() - 0.5) * 34, rr = 16 + rnd() * 18;
    const gr = x.createRadialGradient(cx, cy, 0, cx, cy, rr);
    const sh = (rnd() - 0.5) * 30;
    gr.addColorStop(0, `rgba(${r + sh},${g + sh},${b + sh},0.55)`);
    gr.addColorStop(1, `rgba(${r},${g},${b},0)`);
    x.fillStyle = gr;
    x.fillRect(0, 0, 96, 96);
  }
  return c;
}

const WIND = { x: 0.9, y: -0.35 };

export class Effects {
  parts: Particle[] = [];
  private shells: Shell[] = [];
  private emitters: Emitter[] = [];
  private spr: Record<string, HTMLCanvasElement[]>;
  private seed = 1;
  /** Schaden an einem Ort für Bodenspuren (Trichter, Brandflecken) */
  onDecal: ((kind: "crater" | "scorch" | "hole", x: number, y: number, r: number) => void) | null = null;
  time = 0;

  constructor() {
    this.spr = {
      smoke: [puffSprite(95, 95, 92, 7), puffSprite(80, 80, 78, 11), puffSprite(110, 108, 102, 13)],
      dark: [puffSprite(35, 33, 31, 17), puffSprite(25, 24, 23, 19)],
      dust: [puffSprite(150, 132, 100, 23), puffSprite(130, 115, 88, 29), puffSprite(165, 150, 120, 31)],
      fire: [softSprite(255, 150, 40, 0.15), softSprite(255, 190, 80, 0.2), softSprite(255, 110, 25, 0.1)],
      glow: [softSprite(255, 235, 180, 0.25)],
      white: [softSprite(255, 255, 255, 0.3)],
      water: [puffSprite(190, 205, 215, 37)],
    };
  }

  private rnd() {
    this.seed = (this.seed * 16807) % 2147483647;
    return this.seed / 2147483647;
  }
  private r(a: number, b: number) {
    return a + (b - a) * this.rnd();
  }

  private add(p: Partial<Particle> & { x: number; y: number; kind: number; life: number; size: number }) {
    if (this.parts.length > 3500) this.parts.splice(0, 400);
    this.parts.push({ z: 0, vx: 0, vy: 0, vz: 0, age: 0, grow: 0, rot: this.r(0, 6.28), alpha: 1, tone: Math.floor(this.r(0, 3)), ...p });
  }

  // ------------------------------------------------------------ Erzeuger

  /** Mündungsfeuer und Rauch; cls = Waffenklasse (siehe weaponClass) */
  muzzle(x: number, y: number, dir: number, cls: number) {
    const c = Math.cos(dir), s = Math.sin(dir);
    const big = cls >= 3;
    this.add({ x, y, z: 0.8, kind: K.FLASH, life: big ? 0.12 : 0.06, size: cls === 4 ? 9 : big ? 5 : cls === 2 ? 2.2 : 1.2 });
    const n = cls === 4 ? 10 : big ? 6 : cls === 2 ? 2 : cls === 1 ? 1 : this.rnd() < 0.4 ? 1 : 0;
    for (let i = 0; i < n; i++) {
      const v = this.r(1, big ? 9 : 3);
      this.add({ x: x + c * this.r(0, 1), y: y + s * this.r(0, 1), z: 0.8, vx: c * v + this.r(-1, 1), vy: s * v + this.r(-1, 1), vz: this.r(0.2, 1), kind: K.SMOKE, life: this.r(1.2, big ? 4 : 2), size: big ? this.r(2, 3.5) : this.r(0.6, 1.2), grow: big ? 1.6 : 0.8, alpha: big ? 0.55 : 0.35 });
    }
    if (big) {
      // Druckwelle wirbelt Staub vor der Mündung auf
      for (let i = 0; i < (cls === 4 ? 10 : 5); i++) {
        const a = dir + this.r(-1.1, 1.1), v = this.r(2, 7);
        this.add({ x: x + c * 1.5, y: y + s * 1.5, vx: Math.cos(a) * v, vy: Math.sin(a) * v, kind: K.DUST, life: this.r(1.5, 3), size: this.r(1.5, 3), grow: 1.4, alpha: 0.45 });
      }
    }
  }

  /** Geschoss: Leuchtspur bzw. glühende Granate, beim Ankommen onHit */
  tracer(x0: number, y0: number, x1: number, y1: number, cls: number, side: "DE" | "PL", onHit: () => void) {
    const d = Math.hypot(x1 - x0, y1 - y0);
    // Mündungsgeschwindigkeit, für die Darstellung verlangsamt
    const v = cls === 0 ? 700 : cls === 1 ? 600 : cls === 2 ? 450 : cls === 3 ? 380 : 260;
    const visible = cls >= 2 || (cls === 1 && this.rnd() < 0.5) || (cls === 0 && this.rnd() < 0.12);
    const color = cls >= 3 ? "255,170,80" : side === "DE" ? "255,120,90" : "255,215,140";
    this.shells.push({
      x0, y0, x1, y1, t: 0, dur: Math.max(0.03, d / v), color, width: cls >= 3 ? 0.35 : cls === 2 ? 0.22 : 0.12, len: cls >= 3 ? 7 : cls === 2 ? 6 : 9, glow: visible, onHit,
    });
  }

  /** Einschlag von Gewehr- und MG-Feuer im Boden */
  bulletHit(x: number, y: number, water = false) {
    if (this.rnd() < 0.5) return;
    if (water) {
      this.add({ x, y, vz: 3, kind: K.WATER, life: 0.5, size: 0.4, grow: 0.8, alpha: 0.6 });
      return;
    }
    this.add({ x, y, z: 0.2, vx: this.r(-0.5, 0.5), vy: this.r(-0.5, 0.5), vz: this.r(1, 2), kind: K.DUST, life: this.r(0.5, 1.0), size: this.r(0.3, 0.6), grow: 1.2, alpha: 0.6 });
  }

  /** Treffer auf Panzerung: Funken; pen = durchschlagen */
  armorHit(x: number, y: number, dir: number, pen: boolean, big: boolean) {
    const n = big ? 14 : 5;
    for (let i = 0; i < n; i++) {
      // abprallende Funken fliegen eher zurück, durchschlagende streuen
      const a = (pen ? dir + this.r(-1.5, 1.5) : dir + Math.PI + this.r(-1.2, 1.2)), v = this.r(5, big ? 18 : 10);
      this.add({ x, y, z: 1, vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: this.r(1, 5), kind: K.SPARK, life: this.r(0.15, 0.45), size: 0.25 });
    }
    this.add({ x, y, z: 1, kind: K.FLASH, life: 0.07, size: big ? 3 : 1.2 });
    if (pen && big) {
      this.add({ x, y, z: 1, kind: K.FIRE, life: 0.35, size: 2.2, grow: 2 });
      for (let i = 0; i < 4; i++) this.add({ x, y, z: 1.2, vz: this.r(1, 2), vx: WIND.x, vy: WIND.y, kind: K.SMOKE, life: this.r(2, 4), size: 1.4, grow: 1.4, alpha: 0.5, tone: 3 });
    }
  }

  /** Sprenggranate, Artillerie, Mörser. r = Splitterradius in m */
  explosion(x: number, y: number, r: number, opts: { building?: boolean; water?: boolean; air?: number } = {}) {
    const k = Math.min(2.2, Math.max(0.5, r / 14));
    if (opts.water) {
      for (let i = 0; i < 16 * k; i++) this.add({ x: x + this.r(-1, 1), y: y + this.r(-1, 1), vx: this.r(-2, 2), vy: this.r(-2, 2), vz: this.r(6, 16) * k, kind: K.WATER, life: this.r(1, 1.8), size: this.r(1, 2.5) * k, grow: 1.4, alpha: 0.75 });
      this.add({ x, y, kind: K.RING, life: 0.9, size: r * 0.9, alpha: 0.6 });
      return;
    }
    this.add({ x, y, z: 1, kind: K.FLASH, life: 0.16, size: 6 + r * 0.6 });
    this.add({ x, y, kind: K.RING, life: 0.45, size: r * 1.4, alpha: 0.5 });
    // Feuerball
    for (let i = 0; i < 8 * k; i++) {
      const a = this.r(0, 6.28), v = this.r(1, 6) * k;
      this.add({ x, y, z: this.r(0, 2), vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: this.r(1, 5), kind: K.FIRE, life: this.r(0.25, 0.6), size: this.r(2, 4) * k, grow: 1.5 });
    }
    // Erdfontäne: Brocken fliegen hoch und fallen zurück
    for (let i = 0; i < 26 * k; i++) {
      const a = this.r(0, 6.28), v = this.r(2, 12) * k;
      this.add({ x, y, z: 0.5, vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: this.r(6, 20) * k, kind: opts.building ? K.BRICK : K.DEBRIS, life: this.r(1.2, 2.4), size: this.r(0.25, 0.7) * Math.sqrt(k) });
    }
    // Staubsäule und Rauch
    for (let i = 0; i < 12 * k; i++) {
      const a = this.r(0, 6.28), v = this.r(0.5, 5) * k;
      this.add({ x: x + Math.cos(a) * this.r(0, 2), y: y + Math.sin(a) * this.r(0, 2), z: this.r(0, 4) * k, vx: Math.cos(a) * v + WIND.x, vy: Math.sin(a) * v + WIND.y, vz: this.r(1, 5) * k, kind: K.DUST, life: this.r(2.5, 6), size: this.r(2.5, 5) * k, grow: 1.6, alpha: 0.75 });
    }
    for (let i = 0; i < 6 * k; i++) {
      this.add({ x: x + this.r(-2, 2), y: y + this.r(-2, 2), z: this.r(1, 5), vx: WIND.x * this.r(0.5, 1.2), vy: WIND.y * this.r(0.5, 1.2), vz: this.r(1, 3), kind: K.SMOKE, life: this.r(4, 8), size: this.r(3, 5) * k, grow: 1.3, alpha: 0.45, tone: 3 });
    }
    for (let i = 0; i < 6; i++) {
      const a = this.r(0, 6.28), v = this.r(4, 12);
      this.add({ x, y, z: 1, vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: this.r(3, 8), kind: K.EMBER, life: this.r(0.6, 1.4), size: 0.3 });
    }
    this.onDecal?.("crater", x, y, r);
  }

  /** Abschuss eines Fahrzeugs: Explosion der Munition, danach brennt das Wrack */
  vehicleKill(x: number, y: number, big: boolean) {
    this.explosion(x, y, big ? 16 : 10);
    for (let i = 0; i < 10; i++) {
      const a = this.r(0, 6.28), v = this.r(2, 6);
      this.add({ x, y, z: 2, vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: this.r(3, 9), kind: K.FIRE, life: this.r(0.6, 1.2), size: this.r(2.5, 4.5), grow: 1.2 });
    }
    this.emitters.push({ x, y, until: this.time + this.r(70, 140), t0: this.time, acc: 0, kind: 0, seed: Math.floor(this.r(0, 1e6)) });
    this.onDecal?.("scorch", x, y, big ? 7 : 5);
  }

  /** Gebäude stürzt ein: grosse Staubwolke, Ziegel, eine Weile Brand */
  collapse(x: number, y: number, size: number) {
    for (let i = 0; i < 40; i++) {
      const a = this.r(0, 6.28), d = this.r(0, size * 0.6), v = this.r(0.5, 4);
      this.add({ x: x + Math.cos(a) * d, y: y + Math.sin(a) * d, z: this.r(0, 5), vx: Math.cos(a) * v + WIND.x, vy: Math.sin(a) * v + WIND.y, vz: this.r(0.5, 3), kind: K.DUST, life: this.r(4, 9), size: this.r(4, 8), grow: 1.2, alpha: 0.8 });
    }
    for (let i = 0; i < 40; i++) {
      const a = this.r(0, 6.28), v = this.r(1, 8);
      this.add({ x, y, z: this.r(2, 6), vx: Math.cos(a) * v, vy: Math.sin(a) * v, vz: this.r(2, 8), kind: K.BRICK, life: this.r(1, 2), size: this.r(0.3, 0.8) });
    }
    if (this.rnd() < 0.7) this.emitters.push({ x, y, until: this.time + this.r(40, 120), t0: this.time, acc: 0, kind: 1, seed: Math.floor(this.r(0, 1e6)) });
  }

  /** Strohdach brennt, bis das Haus einstürzt (Emitter endet dann über collapse) */
  houseFire(x: number, y: number, h: { ruined: boolean }) {
    const e: Emitter = { x, y, until: this.time + 600, t0: this.time, acc: 0, kind: 1, seed: Math.floor(this.r(0, 1e6)) };
    this.emitters.push(e);
    this.houseFires.push({ e, h });
  }
  private houseFires: { e: Emitter; h: { ruined: boolean } }[] = [];

  /** Flammenwerfer: Strahl aus brennendem Öl */
  flame(x0: number, y0: number, x1: number, y1: number) {
    const d = Math.hypot(x1 - x0, y1 - y0);
    const n = Math.ceil(d / 2.5);
    for (let i = 0; i < n; i++) {
      const t = i / n;
      this.add({ x: x0 + (x1 - x0) * t + this.r(-0.6, 0.6), y: y0 + (y1 - y0) * t + this.r(-0.6, 0.6), z: 1 + Math.sin(t * Math.PI) * 2, vz: this.r(0.5, 2), kind: K.FIRE, life: this.r(0.3, 0.7) + t * 0.4, size: 0.8 + t * 2.5, grow: 1.3 });
    }
    for (let i = 0; i < 4; i++) this.add({ x: x1 + this.r(-2, 2), y: y1 + this.r(-2, 2), z: 1, vz: this.r(1, 3), vx: WIND.x, vy: WIND.y, kind: K.SMOKE, life: this.r(2, 4), size: 2.5, grow: 1.4, alpha: 0.6, tone: 3 });
  }

  /** Staub hinter fahrenden Fahrzeugen (trockener September) */
  dust(x: number, y: number, amount: number) {
    if (this.rnd() > amount) return;
    this.add({ x: x + this.r(-1, 1), y: y + this.r(-1, 1), z: 0.3, vx: WIND.x * 0.6 + this.r(-0.4, 0.4), vy: WIND.y * 0.6 + this.r(-0.4, 0.4), vz: this.r(0.2, 0.8), kind: K.DUST, life: this.r(2, 4), size: this.r(1.2, 2.2), grow: 1.1, alpha: 0.35 });
  }

  /** Rauch aus einem beschädigten Fahrzeug */
  damageSmoke(x: number, y: number, amount: number) {
    if (this.rnd() > amount) return;
    this.add({ x: x + this.r(-0.5, 0.5), y: y + this.r(-0.5, 0.5), z: 1.5, vx: WIND.x, vy: WIND.y, vz: this.r(1, 2), kind: K.SMOKE, life: this.r(2, 4), size: 1, grow: 1.2, alpha: 0.5, tone: 3 });
  }

  // ------------------------------------------------------------ Ablauf

  update(dt: number) {
    this.time += dt;
    const drag = Math.exp(-dt * 1.8);
    for (const p of this.parts) {
      p.age += dt;
      switch (p.kind) {
        case K.DEBRIS:
        case K.BRICK:
        case K.SPARK:
        case K.EMBER:
        case K.WATER:
          p.vz -= (p.kind === K.EMBER ? 4 : 22) * dt;
          p.x += p.vx * dt;
          p.y += p.vy * dt;
          p.z += p.vz * dt;
          if (p.z < 0) {
            p.z = 0;
            p.vx *= 0.3;
            p.vy *= 0.3;
            p.vz = 0;
            if (p.kind === K.SPARK || p.kind === K.WATER) p.age = p.life;
          }
          break;
        default:
          p.vx = p.vx * drag + WIND.x * (1 - drag);
          p.vy = p.vy * drag + WIND.y * (1 - drag);
          p.vz *= drag;
          p.x += p.vx * dt;
          p.y += p.vy * dt;
          p.z += p.vz * dt + (p.kind === K.SMOKE || p.kind === K.FIRE ? 1.2 * dt : 0);
          p.size += p.grow * dt;
      }
    }
    this.parts = this.parts.filter((p) => p.age < p.life);

    for (const s of this.shells) {
      s.t += dt;
      if (s.t >= s.dur && s.onHit) {
        s.onHit();
        s.onHit = null;
      }
    }
    this.shells = this.shells.filter((s) => s.t < s.dur + 0.05);

    // brennende Wracks und Häuser
    for (const e of this.emitters) {
      const age = this.time - e.t0, left = e.until - this.time;
      const fire = e.kind !== 2 && age < (e.until - e.t0) * 0.7;
      const rate = (fire ? 14 : 5) * Math.min(1, left / 15);
      e.acc += rate * dt;
      while (e.acc >= 1) {
        e.acc -= 1;
        const off = e.kind === 1 ? 5 : 1.2;
        const x = e.x + this.r(-off, off), y = e.y + this.r(-off, off);
        if (fire && this.rnd() < 0.55) this.add({ x, y, z: this.r(0.5, 1.5), vz: this.r(1.5, 3.5), vx: WIND.x * 0.5, vy: WIND.y * 0.5, kind: K.FIRE, life: this.r(0.4, 0.9), size: this.r(1, 2.2) * (e.kind === 1 ? 1.5 : 1), grow: 0.6 });
        else this.add({ x, y, z: this.r(1.5, 3), vz: this.r(1.5, 3), vx: WIND.x, vy: WIND.y, kind: K.SMOKE, life: this.r(5, 10), size: this.r(1.5, 2.5), grow: 1.1, alpha: fire ? 0.6 : 0.4, tone: fire ? 3 : 0 });
        if (fire && this.rnd() < 0.08) this.add({ x, y, z: 2, vz: this.r(2, 5), vx: this.r(-2, 2), vy: this.r(-2, 2), kind: K.EMBER, life: 1.2, size: 0.25 });
      }
    }
    // brennendes Haus eingestürzt: Feuer brennt in den Trümmern noch eine Weile
    for (const hf of this.houseFires) if (hf.h.ruined && hf.e.until > this.time + 60) hf.e.until = this.time + 60;
    this.houseFires = this.houseFires.filter((hf) => hf.e.until > this.time);
    this.emitters = this.emitters.filter((e) => e.until > this.time);
  }

  /** Feuerschein der Emitter für das Licht am Boden */
  get fires(): { x: number; y: number; k: number }[] {
    return this.emitters.filter((e) => e.kind !== 2 && this.time - e.t0 < (e.until - e.t0) * 0.7).map((e) => ({ x: e.x, y: e.y, k: e.kind === 1 ? 1.6 : 1 }));
  }

  private inView(p: Particle, v: { x0: number; y0: number; x1: number; y1: number }) {
    const m = p.size * 2 + 4;
    return p.x > v.x0 - m && p.x < v.x1 + m && p.y - p.z > v.y0 - m && p.y - p.z < v.y1 + m;
  }

  /** Bodennahe Teile: Staub, Trümmer, Wasser */
  drawLow(ctx: CanvasRenderingContext2D, v: { x0: number; y0: number; x1: number; y1: number }) {
    for (const p of this.parts) {
      if (!this.inView(p, v)) continue;
      const t = p.age / p.life;
      const y = p.y - p.z * 0.6;
      if (p.kind === K.DEBRIS || p.kind === K.BRICK) {
        // Schatten am Boden, Brocken darüber
        ctx.globalAlpha = 0.3 * (1 - t);
        ctx.fillStyle = "#000";
        ctx.fillRect(p.x - p.size / 2 + 0.3, p.y - p.size / 2 + 0.3, p.size, p.size);
        ctx.globalAlpha = Math.min(1, (1 - t) * 3);
        ctx.fillStyle = p.kind === K.BRICK ? ["#8a4a34", "#9d8b72", "#6f3a2a"][p.tone] : ["#4b3b28", "#5d4a33", "#3a2e20"][p.tone];
        ctx.save();
        ctx.translate(p.x, y);
        ctx.rotate(p.rot + p.age * 5);
        ctx.fillRect(-p.size / 2, -p.size / 2, p.size, p.size * 0.7);
        ctx.restore();
      } else if (p.kind === K.DUST) {
        const a = p.alpha * Math.min(1, t * 6) * (1 - t);
        ctx.globalAlpha = a;
        const im = this.spr.dust[p.tone % 3];
        ctx.drawImage(im, p.x - p.size, y - p.size, p.size * 2, p.size * 2);
      } else if (p.kind === K.WATER) {
        ctx.globalAlpha = p.alpha * (1 - t);
        ctx.drawImage(this.spr.water[0], p.x - p.size, y - p.size, p.size * 2, p.size * 2);
      } else if (p.kind === K.RING) {
        ctx.globalAlpha = p.alpha * (1 - t);
        ctx.strokeStyle = "rgba(230,220,190,1)";
        ctx.lineWidth = Math.max(0.2, p.size * 0.08 * (1 - t));
        ctx.beginPath();
        ctx.arc(p.x, p.y, p.size * (0.2 + t * 0.8), 0, Math.PI * 2);
        ctx.stroke();
      }
    }
    ctx.globalAlpha = 1;
  }

  /** Geschosse, Rauch, Feuer, Lichter (über Einheiten und Bäumen) */
  drawHigh(ctx: CanvasRenderingContext2D, v: { x0: number; y0: number; x1: number; y1: number }, px: number) {
    // Rauch zuerst (normal gemischt)
    for (const p of this.parts) {
      if (p.kind !== K.SMOKE || !this.inView(p, v)) continue;
      const t = p.age / p.life;
      ctx.globalAlpha = p.alpha * Math.min(1, t * 5) * (1 - t) ** 1.3;
      const im = p.tone === 3 ? this.spr.dark[p.rot > 3.14 ? 1 : 0] : this.spr.smoke[p.tone % 3];
      const y = p.y - p.z * 0.6;
      ctx.drawImage(im, p.x - p.size, y - p.size, p.size * 2, p.size * 2);
    }
    ctx.globalAlpha = 1;
    // Geschosse
    ctx.lineCap = "round";
    for (const s of this.shells) {
      if (!s.glow) continue;
      const d = Math.hypot(s.x1 - s.x0, s.y1 - s.y0) || 1;
      const t1 = Math.min(1, s.t / s.dur), t0 = Math.max(0, t1 - s.len / d);
      const ax = s.x0 + (s.x1 - s.x0) * t0, ay = s.y0 + (s.y1 - s.y0) * t0;
      const bx = s.x0 + (s.x1 - s.x0) * t1, by = s.y0 + (s.y1 - s.y0) * t1;
      ctx.globalCompositeOperation = "lighter";
      ctx.strokeStyle = `rgba(${s.color},0.25)`;
      ctx.lineWidth = Math.max(s.width * 4, 3 * px);
      ctx.beginPath();
      ctx.moveTo(ax, ay);
      ctx.lineTo(bx, by);
      ctx.stroke();
      const g = ctx.createLinearGradient(ax, ay, bx, by);
      g.addColorStop(0, `rgba(${s.color},0)`);
      g.addColorStop(1, `rgba(255,250,230,1)`);
      ctx.strokeStyle = g;
      ctx.lineWidth = Math.max(s.width, 1.2 * px);
      ctx.beginPath();
      ctx.moveTo(ax, ay);
      ctx.lineTo(bx, by);
      ctx.stroke();
      ctx.globalCompositeOperation = "source-over";
    }
    // Leuchtende Teile additiv
    ctx.globalCompositeOperation = "lighter";
    for (const p of this.parts) {
      if (!this.inView(p, v)) continue;
      const t = p.age / p.life;
      const y = p.y - p.z * 0.6;
      if (p.kind === K.FIRE) {
        ctx.globalAlpha = Math.min(1, (1 - t) * 1.6) * 0.85;
        const im = this.spr.fire[p.tone % 3];
        const sz = p.size * (1 - t * 0.4);
        ctx.drawImage(im, p.x - sz, y - sz, sz * 2, sz * 2);
      } else if (p.kind === K.FLASH) {
        ctx.globalAlpha = 1 - t;
        const sz = p.size * (0.6 + t * 0.8);
        ctx.drawImage(this.spr.glow[0], p.x - sz, y - sz, sz * 2, sz * 2);
        ctx.globalAlpha = (1 - t) * 0.9;
        ctx.drawImage(this.spr.white[0], p.x - sz * 0.35, y - sz * 0.35, sz * 0.7, sz * 0.7);
      } else if (p.kind === K.SPARK || p.kind === K.EMBER) {
        ctx.globalAlpha = 1 - t;
        ctx.strokeStyle = p.kind === K.SPARK ? "rgba(255,235,170,1)" : "rgba(255,150,60,1)";
        ctx.lineWidth = Math.max(p.size * 0.6, 1.2 * px);
        ctx.beginPath();
        ctx.moveTo(p.x, y);
        ctx.lineTo(p.x - p.vx * 0.03, y - p.vy * 0.03 + p.vz * 0.02);
        ctx.stroke();
      }
    }
    ctx.globalAlpha = 1;
    ctx.globalCompositeOperation = "source-over";
  }

  /** Lichtschein von Bränden und Explosionen auf dem Boden (vor den Einheiten) */
  drawGroundLight(ctx: CanvasRenderingContext2D, v: { x0: number; y0: number; x1: number; y1: number }) {
    ctx.globalCompositeOperation = "lighter";
    for (const f of this.fires) {
      if (f.x < v.x0 - 30 || f.x > v.x1 + 30 || f.y < v.y0 - 30 || f.y > v.y1 + 30) continue;
      const fl = 0.75 + 0.25 * Math.sin(this.time * 13 + f.x) * Math.sin(this.time * 7.3 + f.y);
      ctx.globalAlpha = 0.22 * fl;
      const r = 14 * f.k;
      ctx.drawImage(this.spr.fire[2], f.x - r, f.y - r, r * 2, r * 2);
    }
    for (const p of this.parts) {
      if (p.kind !== K.FLASH || !this.inView(p, v)) continue;
      const t = p.age / p.life;
      ctx.globalAlpha = 0.35 * (1 - t);
      const r = p.size * 3;
      ctx.drawImage(this.spr.fire[1], p.x - r, p.y - r, r * 2, r * 2);
    }
    ctx.globalAlpha = 1;
    ctx.globalCompositeOperation = "source-over";
  }
}
