// Stützpunkte, Hauptquartiere und Nachschublinien (Modus Front nach Defilade).

import type { Nation } from "../data/types";
import type { Zone } from "../sim/map";
import type { World } from "../sim/world";
import { NATION_COLOR, NATION_NAME } from "./symbols";

/** Beschriftung eines Orts mit Zustand */
export function zoneLabel(w: World, z: Zone): string {
  const b = z.base;
  let state = "neutral";
  if (b) {
    if (b.built < 1) state = `${b.side === "DE" ? "deutscher" : "polnischer"} Bau ${Math.round(b.built * 100)} %`;
    else state = NATION_NAME[b.side];
    if (b.capture > 0 && b.capBy) state += ` · Einnahme ${Math.ceil(8 - b.capture)} s`;
  }
  void w;
  return `${z.id} · ${z.name} – ${state}`;
}

/** Teamfarben wie in Defilade: eigene blau, feindliche rot (beim Zuschauen DE blau, PL rot) */
export function teamColor(side: Nation, viewer: Nation | null): string {
  const own = viewer ? side === viewer : side === "DE";
  return own ? "#3d8bff" : "#ff4a3d";
}

export function zoneColor(z: Zone): string {
  return z.owner ? NATION_COLOR[z.owner] : "#dddddd";
}

/** In Bodenkoordinaten: Nachschublinien, Sandsackringe, Fortschrittsbögen, HQ-Fläche */
export function drawBasesGround(ctx: CanvasRenderingContext2D, w: World, px: number, viewer: Nation | null) {
  const m = w.map;
  // Nachschublinien
  for (const z of m.zones) {
    if (!z.owner || !z.supply.length) continue;
    if (viewer && z.owner !== viewer) continue;
    ctx.strokeStyle = "rgba(240,200,60,0.75)";
    ctx.lineWidth = 3 * px;
    ctx.setLineDash([10 * px, 7 * px]);
    ctx.beginPath();
    z.supply.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)));
    ctx.stroke();
    ctx.setLineDash([]);
  }
  // Bauplätze
  for (const z of m.zones) {
    const s = z.site;
    const b = z.base;
    if (b) {
      // festgetretener Platz
      ctx.fillStyle = "rgba(120,100,70,0.45)";
      ctx.beginPath();
      ctx.arc(s.x, s.y, 14, 0, Math.PI * 2);
      ctx.fill();
    }
    if (b && b.built < 1) {
      ctx.strokeStyle = NATION_COLOR[b.side];
      ctx.lineWidth = 4 * px;
      ctx.beginPath();
      ctx.arc(s.x, s.y, 22, -Math.PI / 2, -Math.PI / 2 + b.built * Math.PI * 2);
      ctx.stroke();
    }
    if (b && b.capture > 0 && b.capBy) {
      ctx.strokeStyle = NATION_COLOR[b.capBy];
      ctx.lineWidth = 5 * px;
      ctx.beginPath();
      ctx.arc(s.x, s.y, 30, -Math.PI / 2, -Math.PI / 2 + (b.capture / 8) * Math.PI * 2);
      ctx.stroke();
    }
  }
}

/** Flagge in Bildschirmkoordinaten (Fuss bei x, y; Höhe in Pixeln) */
export function drawFlag(ctx: CanvasRenderingContext2D, x: number, y: number, h: number, side: Nation | null) {
  ctx.strokeStyle = "#3a3026";
  ctx.lineWidth = Math.max(1.5, h * 0.04);
  ctx.beginPath();
  ctx.moveTo(x, y);
  ctx.lineTo(x, y - h);
  ctx.stroke();
  const fw = h * 0.5, fh = h * 0.3;
  if (side === "DE") {
    // Reichskriegsflagge vermeiden: neutrale Truppenkennung in Feldgrau mit weissem Kreuz
    ctx.fillStyle = "#6b7686";
    ctx.fillRect(x, y - h, fw, fh);
    ctx.strokeStyle = "#fff";
    ctx.lineWidth = Math.max(1, fh * 0.15);
    ctx.beginPath();
    ctx.moveTo(x + fw * 0.5, y - h + fh * 0.15);
    ctx.lineTo(x + fw * 0.5, y - h + fh * 0.85);
    ctx.moveTo(x + fw * 0.25, y - h + fh * 0.5);
    ctx.lineTo(x + fw * 0.75, y - h + fh * 0.5);
    ctx.stroke();
  } else if (side === "PL") {
    ctx.fillStyle = "#f4f2ee";
    ctx.fillRect(x, y - h, fw, fh / 2);
    ctx.fillStyle = "#c8102e";
    ctx.fillRect(x, y - h + fh / 2, fw, fh / 2);
  } else {
    ctx.fillStyle = "#cfcfcf";
    ctx.fillRect(x, y - h, fw, fh);
  }
}
