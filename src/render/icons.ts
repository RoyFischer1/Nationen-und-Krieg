// Kleine Seitenansichten für das Kaufmenü (statt taktischer Zeichen).

import type { UnitDef } from "../data/types";

const cache = new Map<string, string>();

export function unitIcon(d: UnitDef): string {
  const hit = cache.get(d.id);
  if (hit) return hit;
  const c = document.createElement("canvas");
  c.width = 72;
  c.height = 40;
  const g = c.getContext("2d")!;
  const body = d.nation === "DE" ? "#68717c" : "#7c7650";
  const dark = d.nation === "DE" ? "#3a4047" : "#46432c";
  g.fillStyle = body;
  g.strokeStyle = dark;
  g.lineCap = "round";
  const man = (x: number, y: number, s = 1, gun = 10) => {
    g.fillStyle = dark;
    g.beginPath();
    g.arc(x, y - 13 * s, 3.2 * s, Math.PI, 0);
    g.fill();
    g.fillStyle = body;
    g.fillRect(x - 3 * s, y - 11 * s, 6 * s, 9 * s);
    g.fillStyle = dark;
    g.fillRect(x - 3 * s, y - 2 * s, 2.4 * s, 7 * s);
    g.fillRect(x + 0.6 * s, y - 2 * s, 2.4 * s, 7 * s);
    if (gun) {
      g.lineWidth = 1.6 * s;
      g.beginPath();
      g.moveTo(x, y - 8 * s);
      g.lineTo(x + gun * s, y - 10 * s);
      g.stroke();
    }
  };
  const wheels = (xs: number[], y: number, r: number) => {
    g.fillStyle = "#1e1c1a";
    for (const x of xs) {
      g.beginPath();
      g.arc(x, y, r, 0, Math.PI * 2);
      g.fill();
    }
  };
  const k = d.look.kind;
  if (k === "inf") {
    man(18, 32);
    man(34, 32);
    man(50, 32, 1, d.fn === "UCE---" ? 6 : 10);
  } else if (k === "mg" || k === "atrifle") {
    g.fillStyle = body;
    g.fillRect(14, 28, 26, 6);
    g.fillStyle = dark;
    g.beginPath();
    g.arc(14, 29, 4, 0, Math.PI * 2);
    g.fill();
    g.lineWidth = 2.4;
    g.beginPath();
    g.moveTo(10, 27);
    g.lineTo(k === "mg" ? 56 : 62, 25);
    g.stroke();
    man(52, 34, 0.8, 0);
  } else if (k === "mortar") {
    g.lineWidth = 3;
    g.beginPath();
    g.moveTo(28, 34);
    g.lineTo(40, 14);
    g.stroke();
    man(54, 34, 0.9, 0);
    man(16, 34, 0.9, 0);
  } else if (k === "atgun" || k === "fieldgun" || k === "howitzer") {
    g.lineWidth = k === "atgun" ? 2.5 : 4;
    g.beginPath();
    g.moveTo(26, 22);
    g.lineTo(k === "howitzer" ? 58 : 64, k === "howitzer" ? 12 : 20);
    g.stroke();
    g.fillStyle = body;
    g.fillRect(22, 14, 5, 16);
    g.beginPath();
    g.moveTo(24, 26);
    g.lineTo(6, 36);
    g.stroke();
    wheels([26], 30, 6);
  } else if (k === "horse") {
    g.fillStyle = "#5a3b25";
    g.beginPath();
    g.ellipse(34, 24, 16, 6, 0, 0, Math.PI * 2);
    g.fill();
    g.fillRect(48, 12, 5, 12);
    g.lineWidth = 2;
    g.strokeStyle = "#5a3b25";
    for (const x of [22, 28, 40, 46]) {
      g.beginPath();
      g.moveTo(x, 28);
      g.lineTo(x, 38);
      g.stroke();
    }
    man(34, 20, 0.8, 0);
  } else if (k === "moto") {
    wheels([18, 46], 32, 6);
    g.fillStyle = dark;
    g.fillRect(16, 22, 32, 6);
    g.fillStyle = body;
    g.fillRect(36, 18, 22, 10);
    man(28, 22, 0.8, 0);
  } else if (k === "car" || k === "truck") {
    g.fillStyle = body;
    g.fillRect(8, 16, 56, 14);
    g.fillRect(24, 8, 18, 10);
    wheels([18, 52], 32, 6);
    g.lineWidth = 2;
    g.beginPath();
    g.moveTo(40, 12);
    g.lineTo(58, 11);
    g.stroke();
  } else {
    // Panzer und Tankette
    const small = k === "tankette";
    g.fillStyle = dark;
    g.beginPath();
    g.roundRect(6, 26, 60, 10, 5);
    g.fill();
    g.fillStyle = body;
    g.fillRect(10, small ? 18 : 16, 52, 10);
    if (!small) g.fillRect(24, 8, 22, 9);
    g.strokeStyle = dark;
    g.lineWidth = (d.look.bore ?? 0.1) > 0.18 ? 4 : 2.2;
    g.beginPath();
    g.moveTo(small ? 52 : 44, small ? 21 : 12);
    g.lineTo(small ? 66 : 44 + (d.look.barrel ?? 1) * 14, small ? 21 : 12);
    g.stroke();
    wheels([16, 26, 36, 46, 56], 31, 3);
  }
  const url = c.toDataURL();
  cache.set(d.id, url);
  return url;
}
