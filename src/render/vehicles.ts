// Fahrzeuge in der Nahansicht: Laufwerk mit Lauf-, Treib- und Leitrad, Kettenglieder (laufen beim
// Fahren mit), Kotflügel mit Werkzeug, abgeschrägte Bugplatte, Motordeck mit Lüftungsgittern,
// Turm mit Rohrblende, Kommandantenkuppel und Luken, Nationalitätszeichen, Turmnummer, Staub.
// Lastwagen mit Haube, Führerhaus, Frontscheibe, Plane über Spriegeln; Panzerspähwagen mit Reifen.
//
// Alle Masse in Metern relativ zur Fahrzeugmitte (lx nach vorn, ly nach rechts), E ist die
// Vergrösserung aus der Kamera.

import type { Nation, UnitDef } from "../data/types";
import type { Camera } from "./camera";
import { V, flash, hash, line3, onGround, prism, shade, type P3 } from "./prim";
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
  return { ca, sa, W, box, side, rearVisible };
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

/** Turm: achteckig mit abgeschrägter Front, gedreht nach aim */
function turretPoly(u: VehState, E: number, aim: number, R: number, cx: number, cy: number): P3[] {
  const ca = Math.cos(aim), sa = Math.sin(aim);
  const pts: [number, number][] = [[R, -R * 0.55], [R, R * 0.55], [R * 0.45, R * 0.85], [-R * 0.85, R * 0.85], [-R, R * 0.5], [-R, -R * 0.5], [-R * 0.85, -R * 0.85], [R * 0.45, -R * 0.85]];
  void u;
  return pts.map(([lx, ly]) => ({ x: cx + (lx * ca - ly * sa) * E, y: cy + (lx * sa + ly * ca) * E }));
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

  // ------------------------------------------------ Kettenfahrzeuge
  const tankette = lk.kind === "tankette";
  const trackW = tankette ? 0.42 : 0.52;
  const trackH = tankette ? 0.6 : 0.85;
  const deck = tankette ? 1.05 : 1.35;
  const far = -F.side;
  // hintere Kette (nur ihre Oberkante ist sichtbar, von der Wanne verdeckt)
  track(ctx, cam, F, L, far * (Wd / 2 - trackW / 2), trackH, E, t, !!u.moving, "#26231f");
  // Wanne zwischen den Ketten
  prism(ctx, cam, F.box(-L / 2 + 0.25, L / 2 - 0.35, -Wd / 2 + trackW, Wd / 2 - trackW), 0.3 * E, deck * E * 0.82, hull, hull);
  // vordere Kette mit Laufrädern
  const ly = F.side * (Wd / 2 - trackW / 2);
  track(ctx, cam, F, L, F.side * (Wd / 2 - 0.02), trackH, E, t, !!u.moving, "#2c2924");
  if (near) {
    const n = tankette ? 4 : L > 5.5 ? 8 : 5;
    for (let i = 0; i < n; i++) {
      const lx = -L / 2 + 0.55 + ((L - 1.1) * i) / (n - 1);
      wheel(ctx, cam, F.W(lx, F.side * (Wd / 2 + 0.01)), 0.32 * E, (L > 5.5 ? 0.27 : 0.33) * E, "#1c1a17", shade(hull, 0.8), true);
    }
    // Treibrad vorn, Leitrad hinten
    wheel(ctx, cam, F.W(L / 2 - 0.25, F.side * (Wd / 2 + 0.01)), trackH * 0.62 * E, 0.3 * E, "#1c1a17", "#3a3631", true);
    wheel(ctx, cam, F.W(-L / 2 + 0.25, F.side * (Wd / 2 + 0.01)), trackH * 0.62 * E, 0.27 * E, "#1c1a17", "#3a3631", true);
  }
  void ly;
  // Oberwanne mit Kotflügeln über den Ketten
  const sup = F.box(-L / 2 + 0.1, L / 2 - 0.55, -Wd / 2, Wd / 2);
  prism(ctx, cam, sup, deck * 0.82 * E, deck * 0.86 * E, shade(hull, 0.9), hull);
  const body = F.box(-L / 2 + 0.2, L / 2 - 0.9, -Wd / 2 + trackW * 0.55, Wd / 2 - trackW * 0.55);
  prism(ctx, cam, body, deck * 0.86 * E, deck * E, hull, hull);
  // Bugplatte (abgeschrägt)
  const g0 = F.W(L / 2 - 0.9, -Wd / 2 + trackW * 0.55), g1 = F.W(L / 2 - 0.9, Wd / 2 - trackW * 0.55);
  const g2 = F.W(L / 2 - 0.2, Wd / 2 - trackW * 0.55), g3 = F.W(L / 2 - 0.2, -Wd / 2 + trackW * 0.55);
  const sc = [cam.toScreen(g0.x, g0.y, deck * E), cam.toScreen(g1.x, g1.y, deck * E), cam.toScreen(g2.x, g2.y, deck * 0.55 * E), cam.toScreen(g3.x, g3.y, deck * 0.55 * E)];
  ctx.fillStyle = shade(hull, 0.92);
  ctx.beginPath();
  sc.forEach((q, i) => (i ? ctx.lineTo(q.x, q.y) : ctx.moveTo(q.x, q.y)));
  ctx.closePath();
  ctx.fill();
  ctx.strokeStyle = "rgba(0,0,0,0.3)";
  ctx.lineWidth = Math.max(0.5, 0.05 * z);
  ctx.stroke();
  camo(deck * E);
  // Verschmutzung: Schlamm an der Wannenseite, Staub auf dem Deck, helle Kanten
  if (!burnt) {
    const sdy = F.side * (Wd / 2 - trackW * 0.55);
    const m0 = F.W(-L / 2 + 0.2, sdy), m1 = F.W(L / 2 - 0.9, sdy);
    const q = [cam.toScreen(m0.x, m0.y, deck * 0.86 * E), cam.toScreen(m1.x, m1.y, deck * 0.86 * E), cam.toScreen(m1.x, m1.y, deck * 0.95 * E), cam.toScreen(m0.x, m0.y, deck * 0.95 * E)];
    const mud = ctx.createLinearGradient(q[0].x, q[0].y, q[3].x, q[3].y);
    mud.addColorStop(0, "rgba(92,74,48,0.55)");
    mud.addColorStop(1, "rgba(92,74,48,0)");
    ctx.fillStyle = mud;
    ctx.beginPath();
    q.forEach((p2, i) => (i ? ctx.lineTo(p2.x, p2.y) : ctx.moveTo(p2.x, p2.y)));
    ctx.fill();
    onGround(ctx, cam, u.x, u.y, u.heading, deck * E + 0.01, () => {
      for (let k = 0; k < 7; k++) {
        ctx.fillStyle = `rgba(170,150,110,${0.1 + hash(id, k + 40) * 0.12})`;
        ctx.beginPath();
        ctx.ellipse((hash(id, k + 20) - 0.5) * L * 0.8 * E, (hash(k + 20, id) - 0.5) * Wd * 0.5 * E, 0.5 * E, 0.3 * E, hash(k, id) * 3, 0, Math.PI * 2);
        ctx.fill();
      }
    });
    if (near) {
      // Kantenlicht an der Oberkante der Wanne
      const e0 = F.W(-L / 2 + 0.2, -F.side * (Wd / 2 - trackW * 0.55)), e1 = F.W(L / 2 - 0.9, -F.side * (Wd / 2 - trackW * 0.55));
      const e2 = F.W(-L / 2 + 0.2, sdy), e3 = F.W(L / 2 - 0.9, sdy);
      line3(ctx, cam, e2.x, e2.y, deck * E, e3.x, e3.y, deck * E, "rgba(255,255,240,0.18)", Math.max(0.6, 0.04 * z));
      line3(ctx, cam, e0.x, e0.y, deck * E, e1.x, e1.y, deck * E, "rgba(255,255,240,0.1)", Math.max(0.6, 0.04 * z));
      // Scheinwerfer auf den Kotflügeln
      for (const sg of [-1, 1]) {
        const hl = F.W(L / 2 - 0.45, sg * (Wd / 2 - 0.25));
        prism(ctx, cam, circle(hl.x, hl.y, 0.12 * E, 8), deck * 0.86 * E, deck * 0.86 * E + 0.22 * E, "#2a2a26", "#4a4a44");
      }
    }
  }
  if (near) {
    // Motordeck: Lüftungsgitter, Auspuff am Heck, Werkzeug auf dem Kotflügel, Fahrersehklappe
    onGround(ctx, cam, u.x, u.y, u.heading, deck * E, () => {
      ctx.fillStyle = "rgba(0,0,0,0.35)";
      for (let k = 0; k < 4; k++) ctx.fillRect((-L / 2 + 0.4 + k * 0.22) * E, -Wd * 0.22 * E, 0.1 * E, Wd * 0.44 * E);
    });
    const ex = F.W(-L / 2 + 0.15, F.side * Wd * 0.25);
    const ex2 = F.W(-L / 2 + 0.15, -F.side * Wd * 0.05);
    line3(ctx, cam, ex.x, ex.y, deck * 0.6 * E, ex2.x, ex2.y, deck * 0.6 * E, "#3a2e24", Math.max(1.5, 0.22 * z));
    const s0 = F.W(-L * 0.3, F.side * (Wd / 2 - 0.2)), s1 = F.W(L * 0.05, F.side * (Wd / 2 - 0.2));
    line3(ctx, cam, s0.x, s0.y, deck * 0.87 * E, s1.x, s1.y, deck * 0.87 * E, "#6b4a2b", Math.max(1, 0.07 * z)); // Spaten
    const vp = F.W(L / 2 - 0.88, -Wd * 0.18);
    const v1 = F.W(L / 2 - 0.88, Wd * 0.05);
    line3(ctx, cam, vp.x, vp.y, deck * 0.97 * E, v1.x, v1.y, deck * 0.97 * E, "#151412", Math.max(1, 0.06 * z));
    // Bug-MG bei grösseren Panzern
    if (!tankette && L > 4.5) {
      const mg = F.W(L / 2 - 0.5, -Wd * 0.18), mg2 = F.W(L / 2 + 0.05, -Wd * 0.18);
      line3(ctx, cam, mg.x, mg.y, deck * 0.8 * E, mg2.x, mg2.y, deck * 0.8 * E, "#141312", Math.max(1, 0.05 * z));
    }
  }
  const ca = F.ca, sa = F.sa;
  if (tankette) {
    // Kasemattaufbau vorn mit Sehschlitzen, Waffe rechts vorn
    const sup2 = F.box(-0.1, L / 2 - 0.5, -Wd * 0.32, Wd * 0.3);
    prism(ctx, cam, sup2, deck * E, (deck + 0.45) * E, shade(hull, 1.05), hull);
    const gx = F.W(L / 2 - 0.5, Wd * 0.12);
    const bl = (lk.barrel ?? 0.4) * E;
    line3(ctx, cam, gx.x, gx.y, (deck + 0.2) * E, gx.x + ca * bl, gx.y + sa * bl, (deck + 0.2) * E, "#1f1e1b", Math.max(1.5, (lk.bore ?? 0.08) * z * 1.6));
    if (near) {
      const h0 = F.W(0.3, -Wd * 0.15), h1 = F.W(0.3, Wd * 0.15);
      for (const hp2 of [h0, h1]) prism(ctx, cam, circle(hp2.x, hp2.y, 0.22 * E, 8), (deck + 0.45) * E, (deck + 0.5) * E, shade(hull, 0.85), hull);
    }
    if (firing && !burnt) {
      const tp = cam.toScreen(gx.x + ca * bl, gx.y + sa * bl, (deck + 0.2) * E);
      flash(ctx, tp.x, tp.y, 0.9 * z);
    }
    return;
  }
  // ------------------------------------------------ Turm
  const R = lk.turret ?? 0.8;
  const tx = u.x + ca * L * 0.06 * E, ty = u.y + sa * L * 0.06 * E;
  const th = (0.65 + R * 0.25) * E;
  const ba = Math.cos(aim), bs = Math.sin(aim);
  const bl = ((lk.barrel ?? 1) + R) * E;
  const barrelW = Math.max(1.5, (lk.bore ?? 0.1) * z * 1.6);
  const bh = deck * E + th * 0.45;
  const behind = ba * V.x + bs * V.y < 0;
  const drawBarrel = () => {
    const m0 = { x: tx + ba * R * E * 0.95, y: ty + bs * R * E * 0.95 };
    // Rohrblende
    prism(ctx, cam, [
      { x: m0.x - bs * R * 0.35 * E, y: m0.y + ba * R * 0.35 * E }, { x: m0.x + ba * 0.25 * E - bs * R * 0.35 * E, y: m0.y + bs * 0.25 * E + ba * R * 0.35 * E },
      { x: m0.x + ba * 0.25 * E + bs * R * 0.35 * E, y: m0.y + bs * 0.25 * E - ba * R * 0.35 * E }, { x: m0.x + bs * R * 0.35 * E, y: m0.y - ba * R * 0.35 * E },
    ], bh - th * 0.3, bh + th * 0.3, shade(hull, 0.95), hull);
    line3(ctx, cam, m0.x, m0.y, bh, tx + ba * bl, ty + bs * bl, bh, dark, barrelW);
    if (near) {
      // Mündung etwas dicker, Koax-MG
      const e0 = { x: tx + ba * (bl - 0.15 * E), y: ty + bs * (bl - 0.15 * E) };
      line3(ctx, cam, e0.x, e0.y, bh, tx + ba * bl, ty + bs * bl, bh, "#1d1c19", barrelW * 1.35);
      const c0 = { x: m0.x - bs * R * 0.2 * E + ba * 0.2 * E, y: m0.y + ba * R * 0.2 * E + bs * 0.2 * E };
      line3(ctx, cam, c0.x, c0.y, bh, c0.x + ba * 0.45 * E, c0.y + bs * 0.45 * E, bh, "#151412", Math.max(1, 0.05 * z));
    }
  };
  if (behind) drawBarrel();
  prism(ctx, cam, turretPoly(u, E, aim, R, tx, ty), deck * E, deck * E + th, shade(hull, 1.03), hull);
  if (!behind) drawBarrel();
  if (near) {
    // Kommandantenkuppel (deutsch) bzw. Luke, Sehschlitze am Turm
    const cx = tx - ba * R * 0.55 * E, cy = ty - bs * R * 0.55 * E;
    if (u.side === "DE") prism(ctx, cam, circle(cx, cy, R * 0.32 * E, 12), deck * E + th, deck * E + th + 0.28 * E, shade(hull, 0.9), hull);
    onGround(ctx, cam, cx, cy, aim, deck * E + th + (u.side === "DE" ? 0.28 * E : 0.01), () => {
      ctx.fillStyle = shade(hull, 0.75);
      ctx.beginPath();
      ctx.arc(0, 0, R * 0.24 * E, 0, Math.PI * 2);
      ctx.fill();
      ctx.strokeStyle = "rgba(0,0,0,0.4)";
      ctx.lineWidth = 0.03 * E;
      ctx.stroke();
    });
    // Balkenkreuz an der sichtbaren Turmseite (deutsch, 1939 weiss)
    if (!burnt && u.side === "DE") {
      const sd = -bs * V.x + ba * V.y > 0 ? 1 : -1;
      const ck = cam.toScreen(tx - bs * sd * R * 0.88 * E - ba * R * 0.15 * E, ty + ba * sd * R * 0.88 * E - bs * R * 0.15 * E, deck * E + th * 0.5);
      cross(ctx, ck, 0.14 * z);
    }
  }
  // Antenne (deutsche Panzer mit Funk), leicht nach hinten gebogen
  if (u.side === "DE" && !burnt && z > 5) {
    const an = F.W(-L * 0.3, -F.side * (Wd / 2 - 0.3));
    const top = { x: an.x - F.ca * 0.4 * E, y: an.y - F.sa * 0.4 * E };
    line3(ctx, cam, an.x, an.y, deck * E, top.x, top.y, deck * E + 2.2 * E, "rgba(30,30,28,0.8)", Math.max(0.6, 0.025 * z));
  }
  if (firing && !burnt) {
    const tp = cam.toScreen(tx + ba * (bl + 0.4 * E), ty + bs * (bl + 0.4 * E), bh);
    flash(ctx, tp.x, tp.y, 1.1 * z);
  }
}

function armouredCar(ctx: CanvasRenderingContext2D, cam: Camera, u: VehState, F: ReturnType<typeof frame>, L: number, Wd: number, E: number, aim: number, firing: boolean, burnt: boolean, id: number, hull: string, dark: string, camo: (h: number) => void) {
  const z = cam.zoom * E;
  const lk = u.def.look;
  const r = 0.45;
  // Räder: hintere Seite zuerst
  for (const sd of [-F.side, F.side]) {
    if (sd === F.side) {
      // Wanne vor den vorderen Rädern
      const low = F.box(-L / 2, L / 2, -Wd / 2 + 0.15, Wd / 2 - 0.15);
      prism(ctx, cam, low, 0.45 * E, 1.05 * E, hull, hull);
    }
    for (const fx of [-0.3, 0.3]) wheel(ctx, cam, F.W(fx * L, sd * (Wd / 2 - 0.05)), r * E, r * E, "#191816", "#4a4640", true);
  }
  // abgeschrägter Aufbau
  const top = F.box(-L * 0.38, L * 0.32, -Wd * 0.32, Wd * 0.32);
  prism(ctx, cam, top, 1.05 * E, 1.5 * E, shade(hull, 1.05), hull);
  camo(1.5 * E);
  // Turm (Sd.Kfz. 222: offen mit Gitter; wz. 34: Kuppel)
  const R = lk.turret ?? 0.7;
  const tx = u.x, ty = u.y;
  const ba = Math.cos(aim), bs = Math.sin(aim);
  prism(ctx, cam, turretPoly(u, E, aim, R * 0.9, tx, ty), 1.5 * E, 1.95 * E, shade(hull, 1.05), hull);
  if (z > 7 && u.side === "DE") {
    // Drahtgitter gegen Handgranaten
    const pts = turretPoly(u, E, aim, R * 0.95, tx, ty).map((q) => cam.toScreen(q.x, q.y, 2.15 * E));
    ctx.strokeStyle = "rgba(30,30,30,0.6)";
    ctx.lineWidth = Math.max(0.5, 0.04 * z);
    ctx.beginPath();
    pts.forEach((q, i) => (i ? ctx.lineTo(q.x, q.y) : ctx.moveTo(q.x, q.y)));
    ctx.closePath();
    for (let i = 0; i < 4; i++) {
      ctx.moveTo(pts[i].x, pts[i].y);
      ctx.lineTo(pts[i + 4].x, pts[i + 4].y);
    }
    ctx.stroke();
  }
  const bl = ((lk.barrel ?? 0.8) + R) * E;
  line3(ctx, cam, tx, ty, 1.75 * E, tx + ba * bl, ty + bs * bl, 1.75 * E, dark, Math.max(1.5, (lk.bore ?? 0.1) * z * 1.6));
  if (z > 7 && u.side === "DE" && !burnt) {
    const mk = F.W(-L * 0.2, F.side * Wd * 0.33);
    cross(ctx, cam.toScreen(mk.x, mk.y, 1.25 * E), 0.18 * z);
  }
  if (firing && !burnt) {
    const tp = cam.toScreen(tx + ba * (bl + 0.3 * E), ty + bs * (bl + 0.3 * E), 1.75 * E);
    flash(ctx, tp.x, tp.y, 0.9 * z);
  }
  void id;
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
