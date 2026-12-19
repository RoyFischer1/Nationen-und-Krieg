// Taktische Zeichen nach MIL-STD-2525C, erzeugt mit milsymbol.
// Form = Freund/Feind aus Sicht des Spielers (Rechteck/Raute), Farbe = Nation.

import ms from "milsymbol";
import type { Nation, UnitDef } from "../data/types";

export const NATION_COLOR: Record<Nation, string> = {
  DE: "#8a9bb0", // feldgrau-blau
  PL: "#c2b56e", // khaki
};

export const NATION_NAME: Record<Nation, string> = { DE: "Deutsches Reich", PL: "Polen" };

const cache = new Map<string, HTMLCanvasElement>();

export function sidc(def: UnitDef, friend: boolean): string {
  return `S${friend ? "F" : "H"}GP${def.fn}${def.echelon}---`.slice(0, 15).padEnd(15, "-");
}

export function symbolFor(def: UnitDef, friend: boolean, size = 22): HTMLCanvasElement {
  const key = `${def.id}|${friend}|${size}`;
  let c = cache.get(key);
  if (!c) {
    let sym = new ms.Symbol(sidc(def, friend), { size, fillColor: NATION_COLOR[def.nation], frameColor: undefined, outlineWidth: 3, outlineColor: "rgba(255,255,255,0.8)" });
    if (!sym.isValid()) {
      // Rückfallebene: allgemeines Bodentruppen-Zeichen
      sym = new ms.Symbol(`S${friend ? "F" : "H"}GPU---------`, { size, fillColor: NATION_COLOR[def.nation] });
    }
    c = sym.asCanvas(2);
    cache.set(key, c);
  }
  return c;
}

export function symbolDataUrl(def: UnitDef, friend: boolean, size = 18): string {
  return symbolFor(def, friend, size).toDataURL();
}
