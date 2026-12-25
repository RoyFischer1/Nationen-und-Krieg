// Einzelne Soldaten (angelehnt an Defilade).
//
// Eine Einheit bleibt für Befehle, Wegsuche, KI und Zonen ein Ganzes (der "Anker").
// Jede ungepanzerte Einheit besteht aber aus einzelnen Soldaten mit eigener Position.
//
// Ablauf pro Schritt für jede Gruppe:
//  1. Marsch: Die Soldaten folgen dem Anker als Reihe auf seiner Spur (so kommen alle über die Brücke).
//  2. Halt: Sie bilden eine Linie quer zur Bedrohung und suchen sich danach einzeln Deckung
//     im Umkreis von 16 m (Hecke, Zaun, Mauer, Baum, Hausecke, Trichter, Fensterplatz im Haus).
//     Deckung wirkt nur gegen die Seite, vor der sie schützt. Wer flankiert wird, ist offen.
//  3. Feuer: Jeder Soldat schiesst mit seiner eigenen Waffe auf einen Mann der Zielgruppe.
//     Ob er trifft, hängt von Distanz, Unterdrückung und der Deckung genau dieses Mannes ab.
//  4. Treffer: getötet oder verwundet. Verwundete verbluten, wenn sie kein Kamerad birgt.
//     Ein Kamerad läuft hin (und ist dabei ungedeckt), versorgt ihn 6 s lang, dann ist er stabil.

import { COVER, SPEED_FACTOR, terrainAt } from "./map";
import type { Point } from "./map";
import type { Weapon } from "../data/types";
import type { Unit, World } from "./world";

export type SoldierState = "ok" | "wounded" | "stable" | "dead" | "gone";

export interface Soldier {
  id: number;
  x: number;
  y: number;
  face: number;
  state: SoldierState;
  /** Sekunden bis zum Verbluten */
  bleed: number;
  /** Index des Deckungspunkts oder -1 */
  cover: number;
  prone: boolean;
  moving: boolean;
  /** Index der Waffe in def.weapons oder -1 (Munitionsträger) */
  weapon: number;
  cool: number;
  lastFired: number;
  /** ID des Verwundeten, den er gerade birgt */
  rescue: number;
  rescueT: number;
  /** Index der Grabarbeit in world.works oder -1 */
  dig: number;
  /** durch eine Explosion geschleudert: Startpunkt und Zeit (die Position ist schon die Landestelle) */
  fly?: { x0: number; y0: number; t0: number; dur: number };
  /** benommen bis zu dieser Zeit: torkelt, schiesst nicht */
  daze?: number;
  /** hat sich vor einer Granate weggeworfen: bleibt bis dann liegen */
  dive?: number;
  /** Schuss im Magazin; bei 0 wird nachgeladen */
  mag?: number;
  /** lädt nach bis zu dieser Zeit */
  reload?: number;
  /** Handgranaten */
  gren?: number;
  /** nächster Schuss nur für Bild und Ton */
  vcool?: number;
  /** nächste Gelegenheit, an eine Granate zu denken */
  gcool?: number;
  /** Zeitpunkt des letzten Wurfs (für die Wurfbewegung) */
  throwAt?: number;
  /** kriecht (niedergehalten und in Bewegung) */
  crawl?: boolean;
  // ---- Eigenarten des einzelnen Mannes (beim Aufstellen ausgewürfelt)
  /** Schrittmass: 0,9–1,1 */
  pace?: number;
  /** Reaktionszeit beim Aufbruch in s */
  lag?: number;
  /** Nerven 0..1: wer wenig hat, geht unter Feuer früher zu Boden */
  nerve?: number;
  /** eigener Versatz in der Formation (m, quer und längs) */
  offL?: number;
  offB?: number;
  /** Sprung unter Feuer: läuft bis rushRun, liegt bis rushLie */
  rushUntil?: number;
  lieUntil?: number;
  /** schaut sich um: nächste Blickrichtung und wann */
  lookAt?: number;
  lookDir?: number;
  /** kniet (in Ruhe, an Deckung, beim Sichern) */
  kneel?: boolean;
  /** aktuelle Laufgeschwindigkeit m/s (Trägheit) und Kraft 0..1 (Rennen ermüdet) */
  sp?: number;
  stam?: number;
}

/** Eigenarten für einen neuen Mann */
function traits(world: World): Partial<Soldier> {
  const r = () => world.rng.next();
  return { pace: 0.9 + r() * 0.2, lag: 0.15 + r() * r() * 1.6, nerve: r(), offL: (r() - 0.5) * 3, offB: (r() - 0.5) * 3 };
}

/** Magazin und Nachladezeit je Waffe */
export function magOf(w: { name: string; squad?: boolean; indirect?: boolean }): { n: number; t: number } {
  const n = w.name;
  if (w.indirect) return { n: 1000, t: 0 };
  if (/MG ?34|ckm|rkm|wz\. ?28|wz\. ?30/i.test(n)) return { n: 50, t: 6 };
  if (/MP|Pistole|Thompson|PM/i.test(n)) return { n: 32, t: 3 };
  if (/wz\. ?35|PzB|Ur/i.test(n)) return { n: 4, t: 5 };
  if (w.squad) return { n: 5, t: 3.5 };
  return { n: 1000, t: 0 };
}

/** Vor einer Granate wegwerfen: 2,5–4 m weg vom Einschlag und flach hinlegen */
export function diveAway(world: World, s: Soldier, gx: number, gy: number, until: number) {
  const a = Math.atan2(s.y - gy, s.x - gx) + world.rng.range(-0.5, 0.5);
  const dist = world.rng.range(2.5, 4);
  s.fly = { x0: s.x, y0: s.y, t0: world.time, dur: 0.35 };
  const nx = s.x + Math.cos(a) * dist, ny = s.y + Math.sin(a) * dist;
  if (SPEED_FACTOR.foot[terrainAt(world.map, nx, ny)] > 0) {
    s.x = nx;
    s.y = ny;
  }
  s.face = a;
  releaseCover(world, s);
  s.prone = true;
  s.moving = false;
  s.dive = until;
}

/** Erdarbeit: Schützenloch oder ein 3-m-Stück Graben */
export interface Work {
  x: number;
  y: number;
  kind: "hole" | "trench";
  /** Richtung des Grabens (für die Zeichnung) */
  a: number;
  progress: number;
  done: boolean;
  /** ID des grabenden Soldaten (0 = niemand) */
  digger: number;
  /** Einheit, der die Arbeit zugeteilt ist */
  unit: number;
}

/** Sekunden Arbeit für einen Mann */
const DIG_TIME = { hole: 20, trench: 9 };

const CREW = new Set(["atgun", "fieldgun", "howitzer", "mortar", "mg", "atrifle"]);

export const isCrew = (u: Unit) => CREW.has(u.def.look.kind);
export const able = (s: Soldier) => s.state === "ok";

/** Waffenverteilung: Sonderwaffen an die ersten Männer, Gewehre an alle anderen */
function assignWeapons(u: Unit): number[] {
  const n = u.def.strength;
  const out = new Array(n).fill(-1);
  const squad = u.def.weapons.findIndex((w) => w.squad);
  const special = u.def.weapons.map((w, i) => (w.squad ? -1 : i)).filter((i) => i >= 0);
  const crew = isCrew(u);
  // Bei Gruppen trägt der Führer (0) ein Gewehr, Sonderwaffen ab Mann 1
  let k = crew ? 0 : 1;
  for (const wi of special) if (k < n) out[k++] = wi;
  if (squad >= 0) for (let i = 0; i < n; i++) if (out[i] === -1) out[i] = squad;
  return out;
}

export function initMen(world: World, u: Unit) {
  if (u.armored) return;
  const ws = assignWeapons(u);
  u.men = ws.map((weapon) => ({
    id: world.nextSoldierId(), x: u.x, y: u.y, face: u.heading, state: "ok" as SoldierState, bleed: 0, cover: -1,
    prone: false, moving: false, weapon, cool: world.rng.range(0, 3), lastFired: -99, rescue: 0, rescueT: 0, dig: -1,
    gren: (u.def.category === "inf" || u.def.category === "recon") && u.def.weapons[weapon]?.squad ? 1 : 0,
    ...traits(world),
  }));
  // Wie viele Männer tragen jede Waffe? (für die Feuerrate pro Mann)
  u.carriers = u.def.weapons.map((_, i) => Math.max(1, ws.filter((w) => w === i).length));
  placeMen(world, u);
}

/** Soldaten sofort auf ihre Plätze setzen (nach Kauf oder Umstellen in der Aufstellung) */
export function placeMen(world: World, u: Unit) {
  u.trail = [];
  u.men.forEach((s, i) => {
    const p = haltSlot(u, i, u.men.length);
    s.x = p.x;
    s.y = p.y;
    s.face = u.threat;
    releaseCover(world, s);
  });
}

function releaseCover(world: World, s: Soldier) {
  if (s.cover >= 0) {
    const c = world.cover.points[s.cover];
    if (c.occ === s.id) c.occ = 0;
    s.cover = -1;
  }
}

/** Haltepositionen: Linie quer zur Bedrohung, ab 9 Mann in zwei Reihen. Geschützbedienung hinter dem Geschütz. */
function haltSlot(u: Unit, i: number, n: number): Point {
  const a = u.threat;
  const fx = Math.cos(a), fy = Math.sin(a);
  if (isCrew(u)) {
    // Mann 0 am Geschütz, die anderen dahinter versetzt
    if (i === 0) return { x: u.x - fx * 2, y: u.y - fy * 2 };
    const back = -4 - Math.floor((i - 1) / 2) * 4;
    const lat = (i % 2 ? 1 : -1) * 6;
    return { x: u.x + fx * back - fy * lat, y: u.y + fy * back + fx * lat };
  }
  const perRow = n > 8 ? Math.ceil(n / 2) : n;
  const row = Math.floor(i / perRow), col = i % perRow;
  // lockere Schützenlinie: jeder steht etwas anders, nicht wie auf dem Exerzierplatz
  const s = u.men[i];
  const lat = (col - (perRow - 1) / 2) * 5 + (row ? 2.5 : 0) + (s?.offL ?? 0);
  const back = -row * 6 + (s?.offB ?? 0);
  return { x: u.x + fx * back - fy * lat, y: u.y + fy * back + fx * lat };
}

/** Marschposition: Punkt auf der Spur des Ankers, Abstand je Mann 4 m */
function marchSlot(u: Unit, i: number, t = 0): Point {
  const sm = u.men[i];
  // Abstände schwanken, jeder geht etwas versetzt und pendelt langsam hin und her
  const dist = (i + 1) * 4 + (sm?.offB ?? 0) * 0.6 + Math.sin(t * 0.23 + i * 1.7) * 0.8;
  let acc = 0;
  let prev: Point = { x: u.x, y: u.y };
  for (let k = u.trail.length - 1; k >= 0; k--) {
    const p = u.trail[k];
    const d = Math.hypot(p.x - prev.x, p.y - prev.y);
    if (acc + d >= dist) {
      const t = (dist - acc) / (d || 1);
      const x = prev.x + (p.x - prev.x) * t, y = prev.y + (p.y - prev.y) * t;
      const side = (i % 2 ? 1.2 : -1.2) + (sm?.offL ?? 0) * 0.5 + Math.sin(t * 0.31 + i * 2.3) * 0.5;
      return { x: x - Math.sin(u.heading) * side, y: y + Math.cos(u.heading) * side };
    }
    acc += d;
    prev = p;
  }
  return { x: prev.x - Math.cos(u.heading) * (dist - acc), y: prev.y - Math.sin(u.heading) * (dist - acc) };
}

export function updateMen(world: World, u: Unit, dt: number) {
  if (u.armored) return;
  const m = world.map;
  // Spur des Ankers aufzeichnen
  const last = u.trail[u.trail.length - 1];
  if (!last || Math.hypot(last.x - u.x, last.y - u.y) > 2) {
    u.trail.push({ x: u.x, y: u.y });
    if (u.trail.length > 40) u.trail.shift();
  }

  const t = world.time;
  // Aufbruch merken (für die Reaktionszeit der Einzelnen) und Lage: unter Feuer oder ruhig
  if (u.moving && !u.wasMoving) u.moveStart = t;
  u.wasMoving = u.moving;
  const underFire = t - u.lastShotAt < 5;
  u.alert = underFire || t - u.lastShotAt < 25 || u.weapons.some((w) => w.target >= 0) || u.state !== "ok";
  const alive = u.men.filter((s) => s.state !== "dead" && s.state !== "gone");
  const fit = alive.filter(able);
  const pinned = u.state === "pinned";
  const routed = u.state === "routed";

  // Deckung suchen, sobald die Gruppe steht (alle 3 s neu bewerten)
  if (!u.moving && t >= u.coverAt && !routed) {
    u.coverAt = t + 3;
    findCover(world, u, fit);
  }
  if (u.moving) for (const s of fit) {
    releaseCover(world, s);
    stopDig(world, s);
  }
  if (u.dig && !u.moving && !routed) assignDigs(world, u, fit);

  // Verwundete bergen
  if (t >= u.rescueAt) {
    u.rescueAt = t + 1;
    for (const w of alive) {
      if (w.state !== "wounded") continue;
      if (fit.some((s) => s.rescue === w.id)) continue;
      if (routed || u.supp >= 60) continue;
      let best: Soldier | null = null, bd = 50;
      for (const s of fit) {
        if (s.rescue) continue;
        // Geschützführer bleibt am Geschütz
        if (isCrew(u) && s.weapon >= 0) continue;
        const d = Math.hypot(s.x - w.x, s.y - w.y);
        if (d < bd) {
          bd = d;
          best = s;
        }
      }
      if (best) {
        best.rescue = w.id;
        best.rescueT = 0;
        releaseCover(world, best);
        // unter Feuer: Nebelhandgranate zwischen den Verwundeten und den Feind (wie in Defilade)
        if (u.smoke > 0 && world.time - u.lastShotAt < 5) {
          const a = u.threat;
          world.addSmoke(w.x + Math.cos(a) * 12, w.y + Math.sin(a) * 12, "grenade");
          u.smoke--;
          world.shout(u, "cover");
        }
      }
    }
  }

  // Ausgefallene Waffe aufnehmen (MG, Geschütz)
  const needed = u.def.weapons.map((w, i) => (!w.squad ? i : -1)).filter((i) => i >= 0);
  for (const wi of needed) {
    if (fit.some((s) => s.weapon === wi)) continue;
    const taker = fit.find((s) => s.weapon === -1 || u.def.weapons[s.weapon]?.squad);
    if (taker) {
      taker.weapon = wi;
      taker.cool = 3;
    }
  }

  for (let i = 0; i < u.men.length; i++) {
    const s = u.men[i];
    if (s.state === "dead" || s.state === "gone") continue;
    if (s.state === "wounded") {
      if (!world.medicNear(u.side, s.x, s.y)) s.bleed -= dt;
      s.prone = true;
      s.moving = false;
      if (s.bleed <= 0) world.soldierDies(u, s, "verblutet");
      continue;
    }
    if (s.state === "stable") {
      s.prone = true;
      // abtransportiert, sobald die Gruppe weitergezogen ist
      if (Math.hypot(s.x - u.x, s.y - u.y) > 60) s.state = "gone";
      continue;
    }
    // benommen nach einer Explosion: torkelt auf der Stelle; nach dem Wegwerfen liegen bleiben
    if ((s.daze && s.daze > world.time) || (s.dive && s.dive > world.time)) {
      s.moving = false;
      continue;
    }
    // Ziel bestimmen
    let target: Point;
    if (s.dig >= 0 && !u.moving && !s.rescue) {
      const wk = world.works[s.dig];
      if (Math.hypot(s.x - wk.x, s.y - wk.y) < 0.7) {
        s.moving = false;
        s.prone = false;
        s.face = u.threat;
        let rate = 1 / DIG_TIME[wk.kind];
        if (pinned) rate *= 0.3;
        if (world.time - s.lastFired < 2) rate *= 0.3;
        wk.progress += rate * dt;
        if (wk.progress >= 1) finishWork(world, u, s);
        continue;
      }
      target = { x: wk.x, y: wk.y };
    } else if (s.rescue) {
      const w = u.men.find((o) => o.id === s.rescue);
      if (!w || w.state !== "wounded") {
        s.rescue = 0;
        continue;
      }
      target = { x: w.x + 0.9, y: w.y };
      if (Math.hypot(s.x - target.x, s.y - target.y) < 1.5) {
        s.moving = false;
        s.prone = true;
        s.rescueT += dt;
        // Defilade: ein Sanitäter braucht 6 s, andere 11,5 s
        if (s.rescueT >= (world.medicNear(u.side, s.x, s.y) ? 6 : 11.5)) {
          w.state = "stable";
          s.rescue = 0;
        }
        continue;
      }
    } else if (u.moving) {
      // erst nach der eigenen Reaktionszeit los
      if (t - u.moveStart < (s.lag ?? 0) && !routed) {
        s.moving = false;
        continue;
      }
      // Sprünge unter Feuer: laufen, hinwerfen, weiterlaufen; jeder in seinem eigenen Takt
      if (underFire && !pinned && !routed && !isCrew(u) && u.def.mobility === "foot") {
        if ((s.lieUntil ?? 0) > t) {
          s.moving = false;
          s.prone = true;
          s.face = u.threat;
          continue;
        }
        if ((s.rushUntil ?? 0) < t) {
          if ((s.lieUntil ?? 0) > t - 0.3) s.rushUntil = t + 2.5 + world.rng.next() * 2.5;
          else {
            s.lieUntil = t + 1.2 + world.rng.next() * 2 * (1.3 - (s.nerve ?? 0.5));
            continue;
          }
        }
      }
      target = marchSlot(u, i, t);
    } else if (s.cover >= 0) {
      const c = world.cover.points[s.cover];
      target = { x: c.x, y: c.y };
    } else {
      target = haltSlot(u, i, u.men.length);
    }
    const dx = target.x - s.x, dy = target.y - s.y;
    const d = Math.hypot(dx, dy);
    if (d < 0.4) {
      s.moving = false;
      s.sp = 0;
      s.stam = Math.min(1, (s.stam ?? 1) + 0.05 * dt);
      const ck = s.cover >= 0 ? world.cover.points[s.cover].kind : null;
      const hard = ck === "house" || ck === "wall" || ck === "corner" || ck === "rubble";
      if (isCrew(u)) {
        // MG- und Panzerbüchsenschützen liegen hinter ihrer Waffe, die Träger knien oder liegen daneben
        const k = u.def.look.kind;
        if (k === "mg" || k === "atrifle") {
          s.prone = pinned || s.weapon >= 0 || u.alert;
          s.kneel = !s.prone;
          s.face = u.aim ?? u.threat;
          if (s.weapon >= 0 || u.alert) s.face = u.threat;
        } else s.prone = pinned;
      }
      else if (u.alert) {
        // unter Feuer bzw. in Erwartung: liegen, an harter Deckung knien oder stehen; wer gute Nerven hat, kniet öfter
        s.prone = !hard && (underFire || u.supp > 15 + (s.nerve ?? 0.5) * 25 || (s.nerve ?? 0.5) < 0.6);
        s.kneel = !s.prone && !hard;
      } else {
        // in Ruhe: stehen oder hocken, ein paar setzen sich
        s.prone = false;
        s.kneel = (s.nerve ?? 0.5) > 0.55;
      }
      // umschauen: jeder blickt ab und zu in eine andere Richtung um die Feindrichtung
      if ((s.lookAt ?? 0) < t) {
        s.lookAt = t + 2 + world.rng.next() * 6;
        s.lookDir = u.threat + (world.rng.next() - 0.5) * (u.alert ? 1.2 : 2.6);
      }
      s.face = s.lookDir ?? u.threat;
      continue;
    }
    s.kneel = false;
    s.moving = true;
    const terr = terrainAt(m, s.x, s.y);
    let v = u.def.speed * Math.max(0.3, SPEED_FACTOR.foot[terr]);
    if (u.def.mobility === "horse" || u.def.mobility === "wheel") v = u.def.speed * Math.max(0.2, SPEED_FACTOR[u.def.mobility][terr]);
    // niedergehalten: kriechen statt laufen
    s.crawl = pinned && !isCrew(u) && u.def.mobility === "foot";
    if (pinned) v *= s.crawl ? 0.3 : 0.4;
    v *= s.pace ?? 1;
    if (d > 25 && !s.crawl) v *= 1.5; // aufschliessen
    else if (underFire && u.moving && d > 6 && !s.crawl) v *= 1.3; // im Sprung rennen
    s.prone = (pinned && !u.moving) || s.crawl;
    // müde Männer laufen langsamer; rennen kostet Kraft, gehen erholt langsam
    const stam = s.stam ?? 1;
    v *= 0.62 + 0.38 * stam;
    const run = v > u.def.speed * 1.15 && u.def.mobility === "foot";
    s.stam = Math.max(0, Math.min(1, stam + (run ? -0.07 : 0.015) * dt));
    // anlaufen und abbremsen statt sofort voller Geschwindigkeit; kurz vor dem Ziel langsamer
    const vt = Math.min(v, Math.sqrt(2 * 3 * Math.max(0, d - 0.3)) + 0.3);
    const accM = u.def.mobility === "horse" ? 1.6 : u.def.mobility === "wheel" ? 1.8 : 3.2;
    const sp0 = s.sp ?? 0;
    s.sp = vt > sp0 ? Math.min(vt, sp0 + accM * dt) : Math.max(vt, sp0 - 5 * dt);
    const step = Math.min(d, s.sp * dt);
    const nx = s.x + (dx / d) * step, ny = s.y + (dy / d) * step;
    if (SPEED_FACTOR.foot[terrainAt(m, nx, ny)] > 0) {
      s.x = nx;
      s.y = ny;
    } else {
      // nicht in den Fluss: zum Anker ziehen
      const ax = u.x - s.x, ay = u.y - s.y, al = Math.hypot(ax, ay) || 1;
      s.x += (ax / al) * step;
      s.y += (ay / al) * step;
    }
    // Blickrichtung dreht weich (ein Mann dreht sich nicht in einem Bild um 180°)
    const fw = Math.atan2(dy, dx);
    let fd = fw - s.face;
    while (fd > Math.PI) fd -= 2 * Math.PI;
    while (fd < -Math.PI) fd += 2 * Math.PI;
    const fr = (u.def.mobility === "horse" ? 1.8 : 5) * dt;
    s.face += Math.max(-fr, Math.min(fr, fd));
  }

  const fitNow = u.men.filter(able);
  u.strength = fitNow.length;
  const inCover = fitNow.filter((s) => s.cover >= 0 && !s.moving).length;
  u.coverRatio = fitNow.length ? inCover / fitNow.length : 0;
}

function stopDig(world: World, s: Soldier) {
  if (s.dig >= 0) {
    const wk = world.works[s.dig];
    if (wk.digger === s.id) wk.digger = 0;
    s.dig = -1;
  }
}

/** Arbeit verteilen: Schützenlöcher an der eigenen Stelle, Grabenstücke reihum */
function assignDigs(world: World, u: Unit, fit: Soldier[]) {
  const d = u.dig!;
  let open = 0;
  fit.forEach((s, i) => {
    if (s.rescue) return;
    if (s.dig >= 0) {
      open++;
      return;
    }
    if (d.kind === "hole") {
      // schon in einem fertigen Loch oder Graben?
      if (s.cover >= 0 && world.cover.points[s.cover].kind === "trench") return;
      if (d.assigned.has(s.id)) return;
      d.assigned.add(s.id);
      const slot = s.cover >= 0 ? world.cover.points[s.cover] : haltSlot(u, i, u.men.length);
      releaseCover(world, s);
      s.dig = world.addWork({ x: slot.x, y: slot.y, kind: "hole", a: u.threat, unit: u.id });
      world.works[s.dig].digger = s.id;
      open++;
    } else {
      const idx = d.works.find((wi) => !world.works[wi].done && !world.works[wi].digger);
      if (idx === undefined) return;
      releaseCover(world, s);
      s.dig = idx;
      world.works[idx].digger = s.id;
      open++;
    }
  });
  const pending = d.kind === "trench" && d.works.some((wi) => !world.works[wi].done);
  if (!open && !pending) {
    u.dig = null;
    u.coverAt = 0; // sofort die neue Deckung beziehen
  }
}

function finishWork(world: World, u: Unit, s: Soldier) {
  const wk = world.works[s.dig];
  wk.done = true;
  wk.digger = 0;
  wk.progress = 1;
  // Schützenloch und Graben: rundum gute Deckung, auch gegen Splitter
  const ci = world.cover.add({ x: wk.x, y: wk.y, q: 0.25, qHe: 0.25, nx: 0, ny: 0, kind: "trench" });
  s.dig = -1;
  if (wk.kind === "hole" && ci >= 0) {
    releaseCover(world, s);
    world.cover.points[ci].occ = s.id;
    s.cover = ci;
  }
  u.coverAt = 0;
}

function findCover(world: World, u: Unit, fit: Soldier[]) {
  if (isCrew(u)) return; // Bedienung bleibt am Geschütz
  if (u.def.mobility === "horse" && u.moving) return;
  const g = world.cover;
  const src = { x: u.x + Math.cos(u.threat) * 300, y: u.y + Math.sin(u.threat) * 300 };
  // Steht die Gruppe in oder an einem Haus, besetzt sie es zuerst
  const house = world.map.houses.findIndex((h) => !h.ruin && Math.hypot(h.x - u.x, h.y - u.y) < Math.max(h.w, h.h) / 2 + 6 && h.kind !== "barn");
  fit.forEach((s, i) => {
    if (s.rescue || s.dig >= 0) return;
    const slot = haltSlot(u, i, u.men.length);
    if (s.cover >= 0) {
      // behalten, wenn die Deckung zur aktuellen Bedrohung noch passt
      if (g.protection(s.cover, src.x, src.y) < 0.8) return;
      releaseCover(world, s);
    }
    let best = -1, bestScore = 0.85;
    const cands = house >= 0 ? g.near(world.map.houses[house].x, world.map.houses[house].y, 18).concat(g.near(slot.x, slot.y, 16)) : g.near(slot.x, slot.y, 16);
    for (const ci of cands) {
      const c = g.points[ci];
      if (c.occ) continue;
      if (c.kind === "house" && house >= 0 && c.house !== house) continue;
      const dist = Math.hypot(c.x - slot.x, c.y - slot.y);
      let score = g.protection(ci, src.x, src.y) + dist * 0.012;
      if (house >= 0 && c.house === house) score -= 0.2;
      if (score < bestScore) {
        bestScore = score;
        best = ci;
      }
    }
    if (best >= 0) {
      g.points[best].occ = s.id;
      s.cover = best;
    }
  });
}

/** Trefferfaktor für einen Soldaten gegen einen Schützen bei (sx, sy) */
export function soldierExposure(world: World, s: Soldier, sx: number, sy: number): { hit: number; he: number } {
  if (s.cover >= 0 && !s.moving) {
    const c = world.cover.points[s.cover];
    if (Math.hypot(c.x - s.x, c.y - s.y) < 1.5) return { hit: world.cover.protection(s.cover, sx, sy), he: c.qHe };
  }
  const terr = COVER[terrainAt(world.map, s.x, s.y)];
  const base = s.prone ? 0.6 : 1;
  return { hit: base * (terr.hit < 1 ? 0.85 : 1) * (s.moving ? 0.9 : 1), he: s.prone ? 0.6 : 1 };
}

/** Ein Schuss auf eine weiche Einheit: Ziel ist ein bestimmter Soldat */
export function shootSoft(world: World, shooter: { x: number; y: number; side: Unit["side"] }, t: Unit, w: Weapon, accBase: number, share: number) {
  const fit = t.men.filter(able);
  if (!fit.length) return { hit: false, x: t.x, y: t.y };
  const s = fit[Math.floor(world.rng.next() * fit.length)];
  const exp = soldierExposure(world, s, shooter.x, shooter.y);
  const p = Math.min(0.95, accBase * exp.hit * w.he * world.lethality);
  const hit = world.rng.next() < p;
  const supp = w.supp * share * (1 - 0.35 * t.coverRatio);
  t.lastShotAt = world.time;
  if (w.aoe && w.aoe >= 4) {
    // Sprenggranate: Einschlag beim Ziel oder knapp daneben
    const off = hit ? 0 : 6 + world.rng.next() * 10;
    const a = world.rng.next() * 6.28;
    const ix = s.x + Math.cos(a) * off, iy = s.y + Math.sin(a) * off;
    blast(world, ix, iy, w, shooter.side, hit ? s.id : 0);
    t.supp += supp;
    return { hit, x: ix, y: iy };
  }
  if (hit) {
    world.casualty(t, s);
    t.supp += supp;
  } else t.supp += supp * 0.5;
  return { hit, x: s.x, y: s.y };
}

/** Splitterwirkung auf alle Soldaten im Umkreis */
export function blast(world: World, x: number, y: number, w: Weapon, side: Unit["side"], directHit = 0) {
  const aoe = w.aoe ?? 8;
  const center = Math.min(0.9, 0.15 + w.he * 0.1);
  for (const u of world.units) {
    if (u.side === side || u.dead || u.armored) continue;
    if (Math.hypot(u.x - x, u.y - y) > aoe * 3 + 50) continue;
    let near = 0;
    for (const s of u.men) {
      if (s.state === "dead" || s.state === "gone") continue;
      const d = Math.hypot(s.x - x, s.y - y);
      if (d > aoe * 3) continue;
      near = Math.max(near, 1 - d / (aoe * 3));
      // Druckwelle: Männer nah am Einschlag fliegen weg, Überlebende sind benommen
      const throwR = aoe * 1.4;
      if (d < throwR && s.state === "ok" && !s.fly) {
        const k = 1 - d / throwR;
        const dist = k * Math.min(6, aoe * 0.4) * (0.6 + 0.4 * world.rng.next());
        if (dist > 0.8) {
          const ang = d > 0.2 ? Math.atan2(s.y - y, s.x - x) : world.rng.range(0, Math.PI * 2);
          s.fly = { x0: s.x, y0: s.y, t0: world.time, dur: 0.35 + dist * 0.07 };
          s.x = Math.max(1, Math.min(world.map.width - 1, s.x + Math.cos(ang) * dist));
          s.y = Math.max(1, Math.min(world.map.height - 1, s.y + Math.sin(ang) * dist));
          s.face = ang;
          releaseCover(world, s);
          s.prone = true;
          s.daze = world.time + 1.5 + k * 3.5;
        } else if (k > 0.2) s.daze = world.time + 0.8 + k * 2;
      }
      if (d > aoe && s.id !== directHit) continue;
      const exp = soldierExposure(world, s, x, y);
      let p = s.id === directHit ? 0.85 : center * Math.pow(1 - d / aoe, 1.2);
      p *= exp.he;
      if (s.state === "ok" && world.rng.next() < p) world.casualty(u, s);
      else if (s.state !== "ok" && world.rng.next() < p * 0.5) world.soldierDies(u, s, "Splitter");
    }
    if (near > 0) {
      u.supp += w.supp * near * (1 - 0.3 * u.coverRatio);
      u.lastShotAt = world.time;
    }
  }
}

/** Feuer der einzelnen Soldaten */
export function fireMen(world: World, u: Unit, dt: number) {
  if (u.state === "routed") return;
  for (const s of u.men) {
    if (!able(s) || s.weapon < 0 || s.rescue || (s.daze && s.daze > world.time) || (s.dive && s.dive > world.time)) continue;
    const ws = u.weapons[s.weapon];
    const w = ws.w;
    // Handgranate, wenn der Feind nah genug ist (wie in Defilade: Häuser und Gräben ausräuchern)
    s.gcool = (s.gcool ?? world.rng.range(0, 3)) - dt;
    if ((s.gren ?? 0) > 0 && s.gcool <= 0 && !s.moving && !u.holdFire && w.squad) {
      s.gcool = world.rng.range(1.5, 3);
      const t = ws.target >= 0 ? world.get(ws.target) : undefined;
      if (t && !t.dead && !t.armored) {
        const men = t.men.filter((m) => m.state === "ok");
        const aim = men.length ? men[Math.floor(world.rng.next() * men.length)] : t;
        const d = Math.hypot(aim.x - s.x, aim.y - s.y);
        if (d < 28 && d > 6 && world.time - u.grenAt > 5 && world.rng.next() < 0.3) {
          u.grenAt = world.time;
          const spread = 0.6 + d * 0.09;
          world.throwGrenade(u, s.x, s.y, aim.x + world.rng.gauss() * spread, aim.y + world.rng.gauss() * spread);
          s.gren = (s.gren ?? 1) - 1;
          s.throwAt = world.time;
          s.face = Math.atan2(aim.y - s.y, aim.x - s.x);
          s.cool = Math.max(s.cool, 2.5);
          continue;
        }
      }
    }
    // Gefechtslärm: Gewehrschützen feuern sichtbar und hörbar öfter, als die Simulation Treffer
    // auswürfelt (die Wirkung steckt in den seltenen echten Schüssen). Magazin und Nachladen hier.
    if (w.squad && ws.target >= 0 && !u.holdFire && !(s.reload && s.reload > world.time) && !s.moving) {
      s.vcool = (s.vcool ?? world.rng.range(0, 6)) - dt;
      if (s.vcool <= 0) {
        s.vcool = world.rng.range(3.5, 8);
        const t = world.get(ws.target);
        if (t && !t.dead && Math.hypot(t.x - s.x, t.y - s.y) < w.range) {
          const men = t.men.filter((m) => m.state === "ok");
          const tm = men.length ? men[Math.floor(world.rng.next() * men.length)] : t;
          world.fx.push({ kind: "tracer", x0: s.x, y0: s.y, x1: tm.x + world.rng.gauss() * 1.5, y1: tm.y + world.rng.gauss() * 1.5, t0: world.time, dur: 0.12, r: 1, hit: false, side: u.side });
          s.lastFired = world.time;
          s.face = Math.atan2(tm.y - s.y, tm.x - s.x);
          const mg = magOf(w);
          s.mag = (s.mag ?? mg.n) - 1;
          if (s.mag <= 0) {
            s.mag = mg.n;
            s.reload = world.time + mg.t;
          }
        }
      }
    }
    s.cool -= dt;
    if (s.cool > 0) continue;
    if (ws.ammo <= 0) continue;
    if (u.def.setup > 0 && u.setupLeft > 0) continue;
    const rof = w.squad ? w.rof / u.carriers[s.weapon] : w.rof;
    if (w.indirect) {
      if (u.moving) continue;
      const p = world.indirectTargetFor(u, w);
      if (!p) continue;
      u.aimPt = p;
      if (!world.aimedAt(u, p.x, p.y)) continue;
      world.shootIndirectFrom(u, ws, p);
    } else {
      if (ws.target < 0) continue;
      const forced = u.order.type === "attack" && u.order.target === ws.target;
      if (u.holdFire && !forced) continue;
      const t = world.get(ws.target);
      if (!t || t.dead) continue;
      // Reiter schiessen nicht vom Pferd
      if (u.def.mobility === "horse" && u.moving) continue;
      if (!world.aimedAt(u, t.x, t.y)) continue;
      world.shootDirectFrom(u, ws, t, s.x, s.y, w.squad ? 1 / u.carriers[s.weapon] : 1, s.moving);
    }
    s.lastFired = world.time;
    s.cool = (60 / rof) * world.rng.range(0.8, 1.2);
  }
}
