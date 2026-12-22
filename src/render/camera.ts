// Kamera mit zwei Projektionen:
//  - Draufsicht: Bildschirm = (Welt - Mitte) * Zoom
//  - Isometrisch (wie Defilade): Karte um 45° gedreht und senkrecht halb gestaucht.
//    Die Bodenebene bleibt eine lineare Abbildung, darum kann das ganze Gelände mit einer
//    einzigen Canvas-Transformation gezeichnet werden. Aufrechte Dinge (Häuser, Bäume,
//    Soldaten, Panzer) werden in Bildschirmkoordinaten mit ihrer Höhe gezeichnet.

import type { Point } from "../sim/map";

const C = Math.SQRT1_2; // cos 45°
/** Senkrechte Stauchung der Bodenebene */
export const ISO_Y = 0.5;
/** Wie stark 1 m Höhe auf dem Bildschirm nach oben zeigt (relativ zum Zoom) */
export const ISO_H = 0.9;

export class Camera {
  cx = 0;
  cy = 0;
  zoom = 1;
  iso = true;
  W = 1;
  H = 1;

  /** Bodenmatrix [a, b, c, d, e, f] für ctx.setTransform: x' = a x + c y + e, y' = b x + d y + f */
  matrix(): [number, number, number, number, number, number] {
    const z = this.zoom;
    if (!this.iso) return [z, 0, 0, z, this.W / 2 - this.cx * z, this.H / 2 - this.cy * z];
    const a = C * z, b = C * ISO_Y * z, c = -C * z, d = C * ISO_Y * z;
    return [a, b, c, d, this.W / 2 - (a * this.cx + c * this.cy), this.H / 2 - (b * this.cx + d * this.cy)];
  }

  /** Welt (Boden, Höhe h in m) → Bildschirm */
  toScreen(x: number, y: number, h = 0): Point {
    const [a, b, c, d, e, f] = this.matrix();
    return { x: a * x + c * y + e, y: b * x + d * y + f - (this.iso ? h * ISO_H * this.zoom : 0) };
  }

  /** Bildschirm → Welt auf Bodenhöhe */
  toWorld(sx: number, sy: number): Point {
    const [a, b, c, d, e, f] = this.matrix();
    const det = a * d - b * c;
    const X = sx - e, Y = sy - f;
    return { x: (d * X - c * Y) / det, y: (-b * X + a * Y) / det };
  }

  /** Verschiebung auf dem Bildschirm → Verschiebung in der Welt */
  screenDelta(dx: number, dy: number): Point {
    const [a, b, c, d] = this.matrix();
    const det = a * d - b * c;
    return { x: (d * dx - c * dy) / det, y: (-b * dx + a * dy) / det };
  }

  /** Weltausschnitt, der auf dem Bildschirm sichtbar ist (umhüllendes Rechteck), mit Rand */
  bounds(margin = 0): { x0: number; y0: number; x1: number; y1: number } {
    const pts = [this.toWorld(0, 0), this.toWorld(this.W, 0), this.toWorld(0, this.H), this.toWorld(this.W, this.H)];
    // aufrechte Dinge ragen nach oben ins Bild: unten etwas mehr Rand
    const extra = this.iso ? 30 : 0;
    return {
      x0: Math.min(...pts.map((p) => p.x)) - margin,
      y0: Math.min(...pts.map((p) => p.y)) - margin,
      x1: Math.max(...pts.map((p) => p.x)) + margin + extra,
      y1: Math.max(...pts.map((p) => p.y)) + margin + extra,
    };
  }

  /** Sichtbarkeitstest für einen Punkt mit Radius r in m */
  visible(x: number, y: number, r: number): boolean {
    const p = this.toScreen(x, y);
    const rr = r * this.zoom + 40;
    return p.x > -rr && p.x < this.W + rr && p.y > -rr - 60 && p.y < this.H + rr;
  }
}
