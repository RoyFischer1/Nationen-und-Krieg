// Steuert eine laufende Partie: Spielschleife, Kamera, Maus und Tastatur, Benutzeroberfläche.

import type { Category, Nation, UnitDef } from "../data/types";
import { armySize, menCost, unitById } from "../data/units1939";
import { MAX_ZOOM, MIN_ZOOM, Renderer, type Overlay } from "../render/renderer";
import { Camera } from "../render/camera";
import { NATION_COLOR, NATION_NAME } from "../render/symbols";
import { unitIcon } from "../render/icons";
import { Sound } from "./sound";
import { BUILDINGS, type BuildingKind } from "../sim/world";
import { AI } from "../sim/ai";
import { TERRAIN_NAME, terrainAt, type Point } from "../sim/map";
import { COVER_NAME } from "../sim/cover";
import { RULES, World, enemyOf, type Unit } from "../sim/world";
import type { GameConfig } from "./menu";

const TICK = 0.05;

const CAT_NAME: Record<Category, string> = {
  inf: "Infanterie",
  sup: "Unterstützung",
  at: "Panzerabwehr",
  recon: "Aufklärung",
  tank: "Panzer",
  art: "Artillerie",
  log: "Nachschub",
};
const CAT_ORDER: Category[] = ["inf", "sup", "at", "recon", "tank", "art"];

const fmtTime = (s: number) => `${Math.floor(s / 60)}:${String(Math.floor(s % 60)).padStart(2, "0")}`;

export class Game {
  world: World;
  private renderer: Renderer;
  cam = new Camera();
  private ov: Overlay = { selected: new Set(), box: null, hoverWorld: null, placing: null, fireMode: false, showRanges: false, trenchMode: false, trenchLine: null, build: null };
  private ais: AI[] = [];
  private speed = 1;
  private paused = false;
  private last = performance.now();
  private acc = 0;
  private raf = 0;
  private keys = new Set<string>();
  private drag: { mode: "box" | "pan" | "trench"; sx: number; sy: number; vx: number; vy: number } | null = null;
  private els: Record<string, HTMLElement> = {};
  private buyButtons = new Map<string, HTMLButtonElement>();
  private hudTimer = 0;
  private infoKey = "";
  private ended = false;
  private disposers: (() => void)[] = [];
  private sound = new Sound();

  constructor(private canvas: HTMLCanvasElement, private root: HTMLElement, cfg: GameConfig, private onMenu: () => void) {
    this.world = new World({ seed: cfg.seed, player: cfg.player, map: cfg.map });
    for (const s of ["DE", "PL"] as Nation[]) if (this.world.sides[s].ai) this.ais.push(new AI(this.world, s));
    this.ais.forEach((a) => a.deploy());
    if (!cfg.player) this.world.startBattle();

    this.resize();
    this.renderer = new Renderer(canvas, this.world);
    const m = this.world.map;
    // Start: isometrische Ansicht über der eigenen Aufstellungszone
    // Nahansicht wie in Defilade; die Übersicht gibt die Minikarte
    this.cam.zoom = 6;
    const home = cfg.player ? m.hq[cfg.player] : { x: m.width / 2, y: m.height / 2 };
    // Das eigene Hinterland liegt unten im Bild, der Feind oben: Polen sieht die Karte gedreht
    if (cfg.player === "PL") this.cam.rot = 2;
    this.cam.cx = cfg.player ? home.x + (cfg.player === "DE" ? 60 : -60) : home.x;
    this.cam.cy = home.y;
    this.clampView();
    (window as unknown as { nuk: Game; nukUnit: typeof unitById }).nuk = this; // für automatische Tests
    (window as unknown as { nukUnit: typeof unitById }).nukUnit = unitById;

    this.buildUI();
    this.bindInput();
    this.loop();
  }

  destroy() {
    cancelAnimationFrame(this.raf);
    this.sound.close();
    this.disposers.forEach((d) => d());
    this.root.innerHTML = "";
  }

  private get player(): Nation | null {
    return this.world.player;
  }

  // ------------------------------------------------------------ Schleife

  private loop = () => {
    const now = performance.now();
    const dt = Math.min(0.1, (now - this.last) / 1000);
    this.last = now;
    this.panKeys(dt);
    if (!this.paused && this.world.phase === "battle") {
      this.acc += dt * this.speed;
      while (this.acc >= TICK) {
        this.acc -= TICK;
        this.ais.forEach((a) => a.tick(TICK));
        this.world.step(TICK);
      }
    }
    // tote Einheiten aus der Auswahl entfernen
    for (const id of this.ov.selected) if (!this.world.get(id)) this.ov.selected.delete(id);
    this.renderer.draw(this.cam, this.ov);
    this.hudTimer -= dt;
    if (this.hudTimer <= 0) {
      this.hudTimer = 0.2;
      this.updateUI();
    }
    if (this.world.phase === "ended" && !this.ended) {
      this.ended = true;
      this.showEnd();
    }
    this.drawMinimap();
    this.sound.update(this.world, this.cam);
    this.raf = requestAnimationFrame(this.loop);
  };

  // ------------------------------------------------------------ Minikarte

  private mini: HTMLCanvasElement | null = null;
  private miniBase: HTMLCanvasElement | null = null;
  private miniTimer = 0;
  private static MINI = 210;

  private drawMinimap() {
    const cv = this.mini;
    if (!cv) return;
    const now = performance.now();
    if (now - this.miniTimer < 120) return;
    this.miniTimer = now;
    const w = this.world, m = w.map, S = Game.MINI;
    const k = S / Math.max(m.width, m.height);
    if (!this.miniBase) {
      this.miniBase = document.createElement("canvas");
      this.miniBase.width = this.miniBase.height = S;
      const g = this.miniBase.getContext("2d")!;
      g.imageSmoothingEnabled = true;
      g.drawImage(this.renderer.terrain.base, 0, 0, m.width * k, m.height * k);
      g.fillStyle = "rgba(90,60,45,0.9)";
      for (const h of m.houses) g.fillRect(h.x * k - 1, h.y * k - 1, 2.5, 2.5);
    }
    const g = cv.getContext("2d")!;
    g.drawImage(this.miniBase, 0, 0);
    // Front
    const W = w.frontW;
    if (W) {
      const H = w.front.length / W, C = 50 * k;
      const own = this.player ?? "DE";
      for (let i = 0; i < W * H; i++) {
        const v = w.front[i] * (own === "DE" ? 1 : -1);
        g.fillStyle = v > 0 ? `rgba(61,139,255,${0.12 + 0.25 * Math.min(1, v * 1.6)})` : `rgba(255,74,61,${0.12 + 0.25 * Math.min(1, -v * 1.6)})`;
        g.fillRect((i % W) * C, Math.floor(i / W) * C, C + 0.5, C + 0.5);
      }
    }
    const col = (side: Nation) => (!this.player || side === this.player ? "#3d8bff" : "#ff4a3d");
    // Stützpunkte und HQ
    for (const z of m.zones) {
      const b = z.base;
      g.strokeStyle = "#111";
      g.fillStyle = b && b.built >= 1 ? col(b.side) : "#ddd";
      g.beginPath();
      g.arc(z.site.x * k, z.site.y * k, 4, 0, Math.PI * 2);
      g.fill();
      g.stroke();
    }
    for (const side of ["DE", "PL"] as Nation[]) {
      g.fillStyle = col(side);
      g.fillRect(m.hq[side].x * k - 5, m.hq[side].y * k - 5, 10, 10);
      g.strokeRect(m.hq[side].x * k - 5, m.hq[side].y * k - 5, 10, 10);
    }
    for (const u of w.units) {
      if (u.dead || !this.renderer.isShown(u)) continue;
      g.fillStyle = col(u.side);
      const r = u.armored ? 2.6 : 1.8;
      g.fillRect(u.x * k - r, u.y * k - r, r * 2, r * 2);
    }
    // Bildausschnitt
    const c = this.cam;
    const pts = [c.toWorld(0, 0), c.toWorld(c.W, 0), c.toWorld(c.W, c.H), c.toWorld(0, c.H)];
    g.strokeStyle = "rgba(255,255,255,0.9)";
    g.lineWidth = 1.5;
    g.beginPath();
    pts.forEach((p, i) => (i ? g.lineTo(p.x * k, p.y * k) : g.moveTo(p.x * k, p.y * k)));
    g.closePath();
    g.stroke();
  }

  private miniJump(e: PointerEvent) {
    const m = this.world.map, k = Game.MINI / Math.max(m.width, m.height);
    const r = (e.target as HTMLElement).getBoundingClientRect();
    this.cam.cx = (e.clientX - r.left) / k;
    this.cam.cy = (e.clientY - r.top) / k;
    this.clampView();
  }

  private resize() {
    this.canvas.width = window.innerWidth;
    this.canvas.height = window.innerHeight;
    this.cam.W = this.canvas.width;
    this.cam.H = this.canvas.height;
  }

  private clampView() {
    const m = this.world.map, c = this.cam;
    c.cx = Math.max(0, Math.min(m.width, c.cx));
    c.cy = Math.max(0, Math.min(m.height, c.cy));
  }

  private toWorld(sx: number, sy: number): Point {
    return this.cam.toWorld(sx, sy);
  }

  private zoomBy(f: number, sx = this.cam.W / 2, sy = this.cam.H / 2) {
    const before = this.toWorld(sx, sy);
    this.cam.zoom = Math.max(MIN_ZOOM, Math.min(MAX_ZOOM, this.cam.zoom * f));
    const after = this.toWorld(sx, sy);
    this.cam.cx += before.x - after.x;
    this.cam.cy += before.y - after.y;
    this.clampView();
  }

  private panKeys(dt: number) {
    const sp = 600 * dt;
    let dx = 0, dy = 0;
    if (this.keys.has("a") || this.keys.has("arrowleft")) dx -= sp;
    if (this.keys.has("d") || this.keys.has("arrowright")) dx += sp;
    if (this.keys.has("w") || this.keys.has("arrowup")) dy -= sp;
    if (this.keys.has("s") || this.keys.has("arrowdown")) dy += sp;
    if (dx || dy) {
      const d = this.cam.screenDelta(dx, dy);
      this.cam.cx += d.x;
      this.cam.cy += d.y;
      this.clampView();
    }
  }

  // ------------------------------------------------------------ Eingabe

  private on<K extends keyof WindowEventMap>(t: Window, ev: K, fn: (e: WindowEventMap[K]) => void): void;
  private on<K extends keyof HTMLElementEventMap>(t: HTMLElement, ev: K, fn: (e: HTMLElementEventMap[K]) => void): void;
  private on(t: Window | HTMLElement, ev: string, fn: (e: Event) => void) {
    t.addEventListener(ev, fn);
    this.disposers.push(() => t.removeEventListener(ev, fn));
  }

  private unitAt(sx: number, sy: number, filter: (u: Unit) => boolean): Unit | null {
    const p = this.toWorld(sx, sy);
    let best: Unit | null = null, bd = Infinity;
    for (const u of this.world.units) {
      if (!filter(u) || !this.renderer.isShown(u)) continue;
      const d = Math.hypot(u.x - p.x, u.y - p.y);
      if (d < this.renderer.hitRadius(u, this.cam.zoom) && d < bd) {
        bd = d;
        best = u;
      }
    }
    return best;
  }

  private isOwn = (u: Unit) => (!this.player || u.side === this.player) && !u.lorry;
  private isEnemy = (u: Unit) => !!this.player && u.side !== this.player;

  private selectedUnits(): Unit[] {
    return [...this.ov.selected].map((id) => this.world.get(id)).filter((u): u is Unit => !!u);
  }

  private bindInput() {
    const c = this.canvas;
    this.on(window, "resize", () => {
      this.resize();
      this.clampView();
    });
    this.on(c, "contextmenu", (e) => e.preventDefault());
    this.on(window, "pointerdown", () => this.sound.unlock());
    this.on(c, "wheel", (e) => {
      e.preventDefault();
      this.zoomBy(e.deltaY < 0 ? 1.15 : 1 / 1.15, e.offsetX, e.offsetY);
    });
    this.on(c, "mousedown", (e) => {
      if (e.button === 1) {
        e.preventDefault();
        this.drag = { mode: "pan", sx: e.offsetX, sy: e.offsetY, vx: this.cam.cx, vy: this.cam.cy };
      } else if (e.button === 0 && this.ov.trenchMode) {
        const p = this.toWorld(e.offsetX, e.offsetY);
        this.drag = { mode: "trench", sx: e.offsetX, sy: e.offsetY, vx: 0, vy: 0 };
        this.ov.trenchLine = { a: p, b: p };
      } else if (e.button === 0) {
        this.drag = { mode: "box", sx: e.offsetX, sy: e.offsetY, vx: 0, vy: 0 };
      } else if (e.button === 2) {
        this.command(e.offsetX, e.offsetY);
      }
    });
    this.on(window, "mousemove", (e) => {
      const r = c.getBoundingClientRect();
      const sx = e.clientX - r.left, sy = e.clientY - r.top;
      this.ov.hoverWorld = this.toWorld(sx, sy);
      if (!this.drag) return;
      if (this.drag.mode === "trench" && this.ov.trenchLine) {
        this.ov.trenchLine.b = this.toWorld(sx, sy);
        return;
      }
      if (this.drag.mode === "pan") {
        const dd = this.cam.screenDelta(sx - this.drag.sx, sy - this.drag.sy);
        this.cam.cx = this.drag.vx - dd.x;
        this.cam.cy = this.drag.vy - dd.y;
        this.clampView();
      } else if (Math.hypot(sx - this.drag.sx, sy - this.drag.sy) > 5 && !this.ov.placing && !this.ov.fireMode) {
        this.ov.box = { x0: this.drag.sx, y0: this.drag.sy, x1: sx, y1: sy };
      }
    });
    this.on(window, "mouseup", (e) => {
      if (!this.drag) return;
      const d = this.drag;
      this.drag = null;
      if (d.mode === "trench") {
        const l = this.ov.trenchLine;
        if (l) this.world.orderTrench(this.selectedUnits(), l.a, l.b);
        this.ov.trenchLine = null;
        this.ov.trenchMode = false;
        this.updateUI(true);
        return;
      }
      if (d.mode !== "box" || e.button !== 0) return;
      const r = c.getBoundingClientRect();
      const sx = e.clientX - r.left, sy = e.clientY - r.top;
      if (this.ov.box) {
        // Auswahl im Bildschirmrechteck (funktioniert in beiden Ansichten)
        const x0 = Math.min(d.sx, sx), x1 = Math.max(d.sx, sx), y0 = Math.min(d.sy, sy), y1 = Math.max(d.sy, sy);
        if (!e.shiftKey) this.ov.selected.clear();
        for (const u of this.world.units) {
          if (!this.isOwn(u)) continue;
          const p = this.cam.toScreen(u.x, u.y);
          if (p.x >= x0 && p.x <= x1 && p.y >= y0 && p.y <= y1) this.ov.selected.add(u.id);
        }
        this.ov.box = null;
        return;
      }
      this.click(sx, sy, e.shiftKey);
    });
    this.on(c, "dblclick", (e) => {
      const u = this.unitAt(e.offsetX, e.offsetY, this.isOwn);
      if (!u) return;
      for (const v of this.world.units) if (this.isOwn(v) && v.def.id === u.def.id && this.cam.visible(v.x, v.y, 0)) this.ov.selected.add(v.id);
    });
    this.on(window, "keydown", (e) => {
      if ((e.target as HTMLElement)?.tagName === "INPUT") return;
      const k = e.key.toLowerCase();
      this.keys.add(k);
      const sel = this.selectedUnits();
      if (k === " ") {
        e.preventDefault();
        this.paused = !this.paused;
      } else if (k === "1" || k === "2" || k === "3") this.speed = k === "1" ? 1 : k === "2" ? 2 : 4;
      else if (k === "escape") {
        if (this.ov.placing || this.ov.fireMode || this.ov.trenchMode || this.ov.build) {
          this.ov.build = null;
          this.ov.placing = null;
          this.ov.fireMode = false;
          this.ov.trenchMode = false;
        } else this.ov.selected.clear();
      } else if (k === "s" && !e.shiftKey) this.world.orderStop(sel);
      else if (k === "h") this.world.setHoldFire(sel, !sel.every((u) => u.holdFire));
      else if (k === "f") this.ov.fireMode = sel.some((u) => u.def.weapons.some((w) => w.indirect));
      else if (k === "r") this.ov.showRanges = !this.ov.showRanges;
      else if (k === "+" || k === "=") this.zoomBy(1.2);
      else if (k === "-") this.zoomBy(1 / 1.2);
      else if (k === "f1") {
        e.preventDefault();
        const hp = this.root.querySelector<HTMLElement>("#help")!;
        hp.style.display = hp.style.display === "none" ? "block" : "none";
      } else if (k === "m") this.sound.muted = !this.sound.muted;
      else if (k === "q" || k === "e") this.cam.rot = (this.cam.rot + (k === "q" ? 3 : 1)) % 4;

      else if (k === "g") this.world.orderDig(sel);
      else if (k === "b") this.ov.build = sel.some((u) => this.world.isEngineer(u)) ? "base" : null;
      else if (k === "t") this.ov.trenchMode = sel.some((u) => !u.armored);
      this.updateUI(true);
    });
    this.on(window, "keyup", (e) => this.keys.delete(e.key.toLowerCase()));
    this.on(window, "blur", () => this.keys.clear());
  }

  private click(sx: number, sy: number, shift: boolean) {
    const w = this.world;
    const p = this.toWorld(sx, sy);
    if (this.ov.placing && this.player && w.phase === "setup") {
      const u = w.buy(this.player, this.ov.placing, p.x, p.y);
      if (u && !shift) this.ov.selected = new Set([u.id]);
      if (w.sides[this.player].points < unitById(this.ov.placing).cost) this.ov.placing = null;
      this.updateUI(true);
      return;
    }
    if (this.ov.fireMode) {
      w.orderFire(this.selectedUnits(), p);
      this.ov.fireMode = false;
      return;
    }
    if (this.ov.build) {
      const sel = this.selectedUnits();
      let ok = false;
      if (this.ov.build === "base") {
        const z = w.map.zones.find((q) => Math.hypot(q.x - p.x, q.y - p.y) < q.r);
        ok = !!z && w.orderBuildBase(sel, z, p);
      } else ok = w.orderBuilding(sel, this.ov.build, p.x, p.y);
      if (ok && !shift) this.ov.build = null;
      this.updateUI(true);
      return;
    }
    const u = this.unitAt(sx, sy, this.isOwn);
    if (!shift) this.ov.selected.clear();
    if (u) {
      if (shift && this.ov.selected.has(u.id)) this.ov.selected.delete(u.id);
      else this.ov.selected.add(u.id);
    }
    this.updateUI(true);
  }

  /** Rechtsklick: bewegen, angreifen, Feuerauftrag; in der Aufstellung umstellen oder zurückgeben */
  private command(sx: number, sy: number) {
    const w = this.world;
    const p = this.toWorld(sx, sy);
    if (this.ov.placing || this.ov.build) {
      this.ov.placing = null;
      this.ov.build = null;
      this.updateUI(true);
      return;
    }
    if (!this.player) return;
    const sel = this.selectedUnits();
    if (w.phase === "setup") {
      const own = this.unitAt(sx, sy, this.isOwn);
      if (own && !sel.length) {
        w.sell(own.id);
        this.updateUI(true);
        return;
      }
      // in der Aufstellungszone umstellen
      sel.forEach((u, i) => {
        const q = { x: p.x + (i % 4) * 30 - 45, y: p.y + Math.floor(i / 4) * 30 };
        if (w.inDeployZone(this.player!, q.x, q.y)) {
          u.x = q.x;
          u.y = q.y;
          w.regroup(u);
        }
      });
      return;
    }
    if (!sel.length) return;
    if (this.ov.fireMode) {
      w.orderFire(sel, p);
      this.ov.fireMode = false;
      return;
    }
    const enemy = this.unitAt(sx, sy, this.isEnemy);
    const hi = enemy ? -1 : w.houseAt(p.x, p.y);
    if (enemy) w.orderAttack(sel, enemy);
    else if (hi >= 0 && w.orderGarrison(sel, hi)) return;
    else w.orderMove(sel, p);
  }

  // ------------------------------------------------------------ Oberfläche

  private buildUI() {
    const w = this.world;
    const pl = this.player;
    this.root.innerHTML = `
      <div class="top">
        <span class="title">NATIONEN UND KRIEG</span>
        <span>${w.map.name}</span>
        <span class="grow"></span>
        ${pl ? `<span class="pts" title="Versorgung: Hauptquartier, gehaltene Orte und Nachschublastwagen">Versorgung <b id="pts">0</b> <small id="inc"></small></span>
        <span class="pts" title="Männerpool: füllt sich langsam bis zum Startwert">Männer <b id="men">0</b></span>
        <span class="pts" title="Armeegrenze: 1 je Soldat, 2 je Fahrzeug">Armee <b id="army">0</b>/${RULES.armyCap}</span>` : ""}
        <span class="score" title="Moral: Bei 0 ist die Armee gebrochen"><span style="color:var(--de)">DE <b id="sde">100</b></span><span class="bar"><i id="bde" style="left:0;background:var(--de)"></i><i id="bpl" style="right:0;background:var(--pl)"></i></span><span style="color:var(--pl)"><b id="spl">100</b> PL</span></span>
        <span id="clock">0:00</span>
        <span class="speed"><button id="pause">❚❚</button> <button data-sp="1">1×</button><button data-sp="2">2×</button><button data-sp="4">4×</button></span>
        <button id="menu">Menü</button>
      </div>
      ${pl ? `<div class="buy" id="buy"></div>` : ""}
      <div class="info" id="info" style="display:none"></div>
      <div class="log" id="log"></div>
      <button class="helpbtn" id="helpbtn" title="Steuerung (F1)">?</button>
      <div class="help" id="help" style="display:none">
        <b>Steuerung</b><br>
        Linksklick / Rahmen: auswählen · Doppelklick: alle gleichen<br>
        Rechtsklick: bewegen · auf Feind: angreifen · auf Haus: besetzen<br>
        <kbd>F</kbd> Feuerauftrag (Mörser, Artillerie) · <kbd>H</kbd> Feuer halten<br>
        <kbd>G</kbd> Eingraben · <kbd>T</kbd> + Linie ziehen: Graben ausheben<br>
        <kbd>B</kbd> Pioniere: Stützpunkt im Ort bauen (grüne Fläche), Gebäude im Infofeld<br>

        <kbd>X</kbd> Halt · <kbd>R</kbd> Reichweiten · <kbd>Leertaste</kbd> Pause<br>
        <kbd>WASD</kbd>/Pfeile, mittlere Maustaste: Kamera · <kbd>Q</kbd>/<kbd>E</kbd> drehen · <kbd>M</kbd> Ton<br>Mausrad: zoomen · Minikarte: Klick springt, Rechtsklick bewegt<br>
        <a href="#" id="hidehelp" style="color:var(--muted)">ausblenden</a>
      </div>
      <div class="paused" id="paused" style="display:none">PAUSE</div>
      <div class="minimap"><canvas id="minimap" width="${Game.MINI}" height="${Game.MINI}"></canvas><div class="rot"><button id="rotq" title="Kamera drehen (Q)">⟲</button><button id="rote" title="Kamera drehen (E)">⟳</button></div></div>`;
    const $ = (id: string) => this.root.querySelector<HTMLElement>("#" + id)!;
    for (const id of ["sde", "spl", "bde", "bpl", "clock", "info", "log", "paused", "pause"]) this.els[id] = $(id);
    if (pl) for (const id of ["pts", "inc", "men", "army"]) this.els[id] = $(id);
    $("menu").addEventListener("click", () => this.onMenu());
    this.mini = this.root.querySelector<HTMLCanvasElement>("#minimap");
    let miniDrag = false;
    this.mini!.addEventListener("pointerdown", (e) => {
      e.stopPropagation();
      miniDrag = true;
      this.mini!.setPointerCapture(e.pointerId);
      if (e.button === 2 && this.ov.selected.size) {
        const m = this.world.map, k = Game.MINI / Math.max(m.width, m.height);
        const r = this.mini!.getBoundingClientRect();
        this.world.orderMove(this.selectedUnits(), { x: (e.clientX - r.left) / k, y: (e.clientY - r.top) / k });
        miniDrag = false;
      } else this.miniJump(e);
    });
    this.mini!.addEventListener("pointermove", (e) => miniDrag && this.miniJump(e));
    this.mini!.addEventListener("pointerup", () => (miniDrag = false));
    this.mini!.addEventListener("contextmenu", (e) => e.preventDefault());
    $("rotq").addEventListener("click", () => (this.cam.rot = (this.cam.rot + 3) % 4));
    $("rote").addEventListener("click", () => (this.cam.rot = (this.cam.rot + 1) % 4));
    $("pause").addEventListener("click", () => (this.paused = !this.paused));
    $("helpbtn").addEventListener("click", () => ($("help").style.display = $("help").style.display === "none" ? "block" : "none"));
    $("hidehelp").addEventListener("click", (e) => {
      e.preventDefault();
      $("help").style.display = "none";
    });
    this.root.querySelectorAll<HTMLButtonElement>("[data-sp]").forEach((b) => b.addEventListener("click", () => (this.speed = Number(b.dataset.sp))));

    // Befehlsknöpfe im Infofeld per Delegation (das Feld wird laufend neu gezeichnet)
    this.els.info.addEventListener("pointerdown", (e) => {
      const a = (e.target as HTMLElement).closest<HTMLElement>("[data-act]")?.dataset.act;
      const sel = this.selectedUnits();
      if (a === "stop") this.world.orderStop(sel);
      if (a === "hold") this.world.setHoldFire(sel, !sel.every((u) => u.holdFire));
      if (a === "fire") this.ov.fireMode = true;
      if (a === "dig") this.world.orderDig(sel);
      if (a === "leave") this.world.orderLeaveHouse(sel);
      if (a === "build") this.ov.build = "base";
      if (a === "barracks" || a === "depot" || a === "medic") this.ov.build = a;
      if (a === "trench") this.ov.trenchMode = true;
      this.updateUI(true);
    });

    if (pl) this.buildBuy(pl);
  }

  private buildBuy(side: Nation) {
    const box = this.root.querySelector<HTMLElement>("#buy")!;
    const defs = this.world.defsFor(side).filter((d) => d.category !== "log");
    box.innerHTML = `
      <div id="buyhint" class="hint"></div>
      <div id="prodbox" class="hint" style="display:none">Ausbildung bei <select id="producer"></select></div>
      <div id="queues" class="hint"></div>
      <button class="primary start" id="startbtn">Beginnen</button>
      ${CAT_ORDER.map((c) => {
        const list = defs.filter((d) => d.category === c);
        if (!list.length) return "";
        return `<h3>${CAT_NAME[c]}</h3>${list.map((d) => `
          <button class="unitbtn" data-def="${d.id}" title="${d.note.replace(/"/g, "&quot;")}">
            <img src="${unitIcon(d)}" alt=""><span class="n">${d.name}<br><small style="color:var(--muted)">${menCost(d)} Mann · Armee ${armySize(d)}</small></span><span class="c">${d.cost}</span>
          </button>`).join("")}`;
      }).join("")}`;
    box.querySelector("#startbtn")!.addEventListener("click", () => {
      this.world.startBattle();
      this.ov.placing = null;
      this.updateUI(true);
    });
    box.querySelectorAll<HTMLButtonElement>(".unitbtn").forEach((b) => {
      this.buyButtons.set(b.dataset.def!, b);
      b.addEventListener("click", () => {
        const id = b.dataset.def!;
        if (this.world.phase === "setup") {
          const u = this.world.buy(side, id);
          if (u) this.ov.selected = new Set([u.id]);
        } else if (this.world.phase === "battle") {
          const def = unitById(id);
          const prods = this.world.producers(side, def);
          const choice = (this.root.querySelector<HTMLSelectElement>("#producer")?.value ?? "auto");
          let key = prods.find((q) => q.key === choice)?.key;
          if (!key) key = prods.sort((a, b) => Math.hypot(a.x - this.cam.cx, a.y - this.cam.cy) - Math.hypot(b.x - this.cam.cx, b.y - this.cam.cy))[0].key;
          this.world.train(side, id, key);
        }
        this.updateUI(true);
      });
      b.addEventListener("mouseenter", () => this.showDefInfo(unitById(b.dataset.def!)));
      b.addEventListener("mouseleave", () => (this.infoKey = ""));
    });
  }

  private updateUI(force = false) {
    const w = this.world;
    const e = this.els;
    if (this.player) {
      const st = w.sides[this.player];
      e.pts.textContent = String(Math.floor(st.points));
      e.inc.textContent = `+${Math.round(st.income + w.lorryIncome(this.player))}/min`;
      e.men.textContent = String(Math.floor(st.men));
      e.army.textContent = String(w.armySize(this.player));
    }
    e.sde.textContent = String(Math.ceil(w.sides.DE.morale));
    e.spl.textContent = String(Math.ceil(w.sides.PL.morale));
    e.bde.style.width = `${w.sides.DE.morale / 2}%`;
    e.bpl.style.width = `${w.sides.PL.morale / 2}%`;
    e.clock.textContent = w.phase === "setup" ? "Vorbereitung" : fmtTime(w.time);
    e.paused.style.display = this.paused && w.phase === "battle" ? "block" : "none";
    this.root.querySelectorAll<HTMLButtonElement>("[data-sp]").forEach((b) => b.classList.toggle("on", Number(b.dataset.sp) === this.speed));

    if (this.player) {
      for (const [id, b] of this.buyButtons) {
        const why = w.cannotBuy(this.player, unitById(id));
        b.disabled = !!why;
        b.title = why ?? "";
      }
      const prodbox = this.root.querySelector<HTMLElement>("#prodbox")!;
      prodbox.style.display = w.phase === "battle" ? "block" : "none";
      const sel = this.root.querySelector<HTMLSelectElement>("#producer")!;
      const hq = { key: "hq-" + this.player, name: "Hauptquartier" };
      const opts = [{ key: "auto", name: "nächster zur Bildschirmmitte" }, hq, ...w.buildings.filter((b) => b.side === this.player && b.built >= 1 && b.kind !== "medic").map((b) => ({ key: String(b.id), name: BUILDINGS[b.kind].name + " (" + w.map.zones.reduce((a, c) => (Math.hypot(c.x - b.x, c.y - b.y) < Math.hypot(a.x - b.x, a.y - b.y) ? c : a)).name + ")" }))];
      const sig = opts.map((o) => o.key).join(",");
      if (sel.dataset.sig !== sig) {
        const cur = sel.value || "auto";
        sel.innerHTML = opts.map((o) => `<option value="${o.key}">${o.name}</option>`).join("");
        sel.value = opts.some((o) => o.key === cur) ? cur : "auto";
        sel.dataset.sig = sig;
      }
      const qbox = this.root.querySelector<HTMLElement>("#queues")!;
      const lines: string[] = [];
      for (const [key, q] of w.queues) {
        if (!q.length || !(key === "hq-" + this.player || w.buildings.some((b) => String(b.id) === key && b.side === this.player))) continue;
        const name = key.startsWith("hq-") ? "HQ" : BUILDINGS[w.buildings.find((b) => String(b.id) === key)!.kind].name;
        lines.push(`<b>${name}:</b> ${unitById(q[0].defId).short} ${Math.ceil(q[0].left)} s${q.length > 1 ? ` (+${q.length - 1})` : ""}`);
      }
      qbox.innerHTML = lines.join("<br>");
      const hint = this.root.querySelector<HTMLElement>("#buyhint")!;
      const start = this.root.querySelector<HTMLElement>("#startbtn")!;
      start.style.display = w.phase === "setup" ? "block" : "none";
      hint.innerHTML =
        w.phase === "setup"
          ? `<b>Vorbereitung.</b> Einheiten kaufen, sie stehen beim Hauptquartier bereit. Rechtsklick auf eigene Einheit: zurückgeben.<br><b>Ziel:</b> Stützpunkte des Gegners einnehmen (8 s darauf stehen, kein Verteidiger in 60 m), bis seine Moral bei 0 ist. Pioniere bauen neue Stützpunkte in neutralen Orten (B).`
          : `<b>Ausbildung</b> im HQ oder in Kasernen (Infanterie) und Fahrzeugparks (Fahrzeuge, Geschütze). Pioniere bauen diese Gebäude nahe den Stützpunkten. Lastwagen bringen Versorgung – schützt die Nachschublinien.`;
    }

    // Meldungen
    const msgs = w.messages.slice(-8);
    e.log.innerHTML = msgs.map((m) => `<div class="${m.side === "DE" ? "de" : m.side === "PL" ? "pl" : ""}">${fmtTime(m.t)} · ${m.text}</div>`).join("");

    // Infofeld
    const sel = this.selectedUnits();
    if (!sel.length) {
      if (this.infoKey !== "def") e.info.style.display = "none";
      return;
    }
    const key = sel.map((u) => u.id).join(",");
    if (!force && this.infoKey === "def") return;
    this.infoKey = key;
    e.info.style.display = "block";
    if (sel.length === 1) e.info.innerHTML = this.unitHtml(sel[0]);
    else {
      const counts = new Map<string, number>();
      sel.forEach((u) => counts.set(u.def.name, (counts.get(u.def.name) ?? 0) + 1));
      e.info.innerHTML = `<h4>${sel.length} Einheiten ausgewählt</h4><div class="note" style="font-style:normal">${[...counts].map(([n, c]) => `${c} × ${n}`).join(" · ")}</div>${this.buttonsHtml(sel)}`;
    }
  }

  private buttonsHtml(sel: Unit[]): string {
    if (this.world.phase !== "battle" || !this.player) return "";
    const hold = sel.every((u) => u.holdFire);
    const arty = sel.some((u) => u.def.weapons.some((w) => w.indirect));
    const inHouse = sel.some((u) => this.world.unitHouse(u) >= 0);
    return `<div class="btns"><button data-act="stop">Halt (X)</button>${inHouse ? `<button data-act="leave">Haus verlassen</button>` : ""}<button data-act="hold" class="${hold ? "on" : ""}">Feuer halten (H)</button>${arty ? `<button data-act="fire" class="${this.ov.fireMode ? "on" : ""}">Feuerauftrag (F)</button>` : ""}${sel.some((u) => this.world.isEngineer(u)) ? `<button data-act="build" class="${this.ov.build === "base" ? "on" : ""}">Stützpunkt (B)</button>${(["barracks", "depot", "medic"] as BuildingKind[]).map((k) => `<button data-act="${k}" class="${this.ov.build === k ? "on" : ""}" title="${BUILDINGS[k].text}">${BUILDINGS[k].name} ${BUILDINGS[k].cost}</button>`).join("")}` : ""}${sel.some((u) => !u.armored) ? `<button data-act="dig" class="${sel.some((u) => u.dig?.kind === "hole") ? "on" : ""}">Eingraben (G)</button><button data-act="trench" class="${this.ov.trenchMode ? "on" : ""}">Graben ziehen (T)</button>` : ""}</div>`;
  }

  private unitHtml(u: Unit): string {
    const d = u.def;
    const state = u.state === "routed" ? "Rückzug" : u.state === "pinned" ? "Niedergehalten" : u.moving ? "In Bewegung" : u.setupLeft > 0 && d.setup > 0 ? "Geht in Stellung" : "Bereit";
    const strength = u.armored ? `${Math.max(0, Math.ceil(u.strength))}/${d.strength} Strukturpunkte` : `${Math.max(0, Math.ceil(u.strength))}/${d.strength} Mann`;
    const terr = TERRAIN_NAME[terrainAt(this.world.map, u.x, u.y)];
    const wounded = u.men.filter((m) => m.state === "wounded").length;
    const fallen = u.men.filter((m) => m.state === "dead").length;
    const kinds = new Map<string, number>();
    for (const m of u.men) if (m.state === "ok" && m.cover >= 0) {
      const k = COVER_NAME[this.world.cover.points[m.cover].kind];
      kinds.set(k, (kinds.get(k) ?? 0) + 1);
    }
    const coverTxt = u.armored ? "" : `<div class="row"><span>In Deckung: <b>${Math.round(u.coverRatio * 100)} %</b>${kinds.size ? " (" + [...kinds].map(([k, n]) => `${n} ${k}`).join(", ") + ")" : ""}</span>${wounded ? `<span style="color:#e0634a">Verwundet: ${wounded}</span>` : ""}${fallen ? `<span>Gefallen: ${fallen}</span>` : ""}</div>`;
    return `<h4 style="color:${NATION_COLOR[d.nation]}">${d.name}</h4>
      <div class="row"><span>${strength}</span><span>Zustand: <b>${state}</b></span><span>Unterdrückung: <b>${Math.round(u.supp)}</b></span><span>Gelände: ${terr}</span>${u.kills ? `<span>Abschüsse: ${u.kills}</span>` : ""}</div>
      ${coverTxt}
      ${this.statsHtml(d, u)}
      <div class="note">${d.note}</div>
      ${this.buttonsHtml([u])}`;
  }

  private statsHtml(d: UnitDef, u?: Unit): string {
    const armor = d.armor.front ? `Panzerung ${d.armor.front}/${d.armor.side}/${d.armor.top} mm (vorn/Seite/oben)` : "ungepanzert";
    return `<div class="row"><span>${armor}</span><span>Tempo ${Math.round(d.speed * 3.6)} km/h (Strasse)</span><span>Sicht ${d.vision} m</span></div>
      <table><tr><th>Waffe</th><th>Reichweite</th><th>Durchschlag</th><th>Munition</th></tr>
      ${d.weapons.map((w, i) => `<tr><td>${w.name}${w.indirect ? " (Steilfeuer)" : ""}</td><td>${w.range} m</td><td>${w.ap ? w.ap + " mm" : "–"}</td><td>${w.ammo ? (u ? u.weapons[i].ammo : w.ammo) : "∞"}</td></tr>`).join("")}
      </table>`;
  }

  private showDefInfo(d: UnitDef) {
    this.infoKey = "def";
    const e = this.els.info;
    e.style.display = "block";
    e.innerHTML = `<h4 style="color:${NATION_COLOR[d.nation]}">${d.name} · ${d.cost} Punkte</h4>
      <div class="row"><span>${CAT_NAME[d.category]}</span><span>${d.armor.front ? d.strength + " Strukturpunkte" : d.strength + " Mann"}</span></div>
      ${this.statsHtml(d)}<div class="note">${d.note}</div>`;
  }

  private showEnd() {
    const w = this.world;
    const div = document.createElement("div");
    div.className = "menu";
    const win = w.winner;
    const title = win === "draw" ? "Unentschieden" : this.player ? (win === this.player ? "Sieg" : "Niederlage") : `Sieg: ${NATION_NAME[win as Nation]}`;
    const row = (s: Nation) => `<tr><td style="color:${NATION_COLOR[s]}">${NATION_NAME[s]}</td><td>${Math.ceil(w.sides[s].morale)}</td><td>${w.map.zones.filter((z) => z.owner === s).length}</td><td>${w.sides[s].destroyed}</td><td>${w.sides[s].lost}</td></tr>`;
    div.innerHTML = `<div class="box" style="width:min(520px,94vw)">
      <h1>${title}</h1><div class="sub">${w.map.name} · nach ${fmtTime(w.time)}</div>
      <table style="width:100%;font-size:15px"><tr style="color:var(--muted)"><td>Nation</td><td>Moral</td><td>Orte</td><td>Vernichtet</td><td>Verloren</td></tr>${row("DE")}${row(enemyOf("DE"))}</table>
      <div class="actions"><button class="primary" id="again">Zum Menü</button><button id="stay">Karte ansehen</button></div></div>`;
    this.root.appendChild(div);
    div.querySelector("#again")!.addEventListener("click", () => this.onMenu());
    div.querySelector("#stay")!.addEventListener("click", () => div.remove());
  }
}
