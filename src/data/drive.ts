/**
 * Fahr- und Richtwerte je Einheit (Prototyp 0.19+).
 *
 * Geschwindigkeiten in m/s. "speed" in units1939.ts ist die Marschgeschwindigkeit im Gefecht auf der
 * Strasse (rund zwei Drittel der Höchstgeschwindigkeit); im Gelände gelten die Faktoren aus map.ts.
 * Beschleunigung aus dem Leistungsgewicht geschätzt: ein Panzer 1939 brauchte rund 8–12 s bis 20 km/h.
 * Drehen auf der Stelle (Kettenfahrzeuge) und Turmschwenken nach den üblichen Angaben: Pz IV elektrisch
 * etwa 14°/s, Handrichtung der leichten Türme etwa 15–25°/s.
 * Seitenrichtbereich der Geschütze nach den Datenblättern (halber Bereich):
 *   PaK 36 60° → ±30°, Bofors wz. 36 50° → ±25°, leFH 18 56° → ±28°, 75 mm wz. 1897 6° → ±3°,
 *   100 mm wz. 14/19 etwa 5° → ±2,5° (Kastenlafette).
 * Zugmittel 1939: leFH 18 und die polnische Feldartillerie sechsspännig, Bofors meist zweispännig oder
 * vom Wagen, PaK 36 in der 14. Kompanie motorisiert (Krupp-Protze, hier als Lastwagen dargestellt).
 */
export interface Drive {
  /** Beschleunigung und Bremsverzögerung m/s² */
  acc: number;
  brake: number;
  /** Drehen auf der Stelle (Kette) rad/s; 0 = nur mit Wendekreis */
  pivot: number;
  /** kleinster Wendekreis-Radius in m (Räder) */
  radius: number;
  /** Turmschwenkgeschwindigkeit rad/s; 0 = Waffe fest im Rumpf */
  turret: number;
  /** Geschütz: halber Seitenrichtbereich (rad) und Geschwindigkeit beim Umsetzen der Holme (rad/s) */
  arc?: number;
  shift?: number;
  /** Geschütz: Zugmittel, Fahrgeschwindigkeit damit, Auf- bzw. Abprotzen in s, Schieben durch die Bedienung */
  team?: "horse2" | "horse6" | "truck";
  towSpeed?: number;
  limber?: number;
  push?: number;
  /** Rohrrücklauf in m und Mündungsgeschwindigkeit in m/s (für die Rohrerhöhung beim Steilfeuer) */
  recoil?: number;
  v0?: number;
  /** Federung: wie stark der Aufbau beim Anfahren und Bremsen nickt */
  sway: number;
}

const D = (d: Partial<Drive>): Drive => ({ acc: 0.6, brake: 1.6, pivot: 0.45, radius: 0, turret: 0.3, sway: 1, ...d });

export const DRIVE: Record<string, Drive> = {
  // Kettenfahrzeuge: Gewicht / Leistung
  de_pz1: D({ acc: 0.75, pivot: 0.55, turret: 0.42, sway: 1.2 }), // 5,8 t, 100 PS
  de_pz2: D({ acc: 0.7, pivot: 0.5, turret: 0.36, sway: 1.1 }), // 8,9 t, 140 PS
  de_pz38t: D({ acc: 0.62, pivot: 0.48, turret: 0.3, sway: 1.0 }), // 9,4 t, 125 PS
  de_pz4: D({ acc: 0.5, brake: 1.3, pivot: 0.36, turret: 0.245, sway: 0.8 }), // 17,7 t, 300 PS
  pl_7tp: D({ acc: 0.48, pivot: 0.42, turret: 0.3, sway: 1.0 }), // 9,9 t, 110 PS
  pl_tks: D({ acc: 0.8, pivot: 0.65, turret: 0, sway: 1.4 }), // 2,6 t, 46 PS
  pl_tks20: D({ acc: 0.78, pivot: 0.62, turret: 0, sway: 1.4 }),
  // Räder
  de_sdkfz222: D({ acc: 0.9, brake: 2.4, pivot: 0, radius: 7, turret: 0.45, sway: 0.9 }),
  pl_wz34: D({ acc: 0.55, brake: 2.2, pivot: 0, radius: 6, turret: 0.45, sway: 1.1 }),
  de_lkw: D({ acc: 0.7, brake: 2.4, pivot: 0, radius: 9, turret: 0, sway: 0.7 }),
  pl_lkw: D({ acc: 0.6, brake: 2.2, pivot: 0, radius: 9, turret: 0, sway: 0.7 }),
  de_krad: D({ acc: 1.6, brake: 3, pivot: 0, radius: 4, turret: 0, sway: 0 }),
  // Geschütze
  de_pak36: D({ arc: 0.52, shift: 0.3, team: "truck", towSpeed: 7, limber: 8, push: 1.2, recoil: 0.36, v0: 745, turret: 0.18 }),
  pl_bofors: D({ arc: 0.44, shift: 0.3, team: "horse2", towSpeed: 3, limber: 10, push: 1.2, recoil: 0.34, v0: 800, turret: 0.18 }),
  de_lefh18: D({ arc: 0.49, shift: 0.06, team: "horse6", towSpeed: 2.6, limber: 30, push: 0.4, recoil: 1.0, v0: 470, turret: 0.08 }),
  pl_75: D({ arc: 0.052, shift: 0.08, team: "horse6", towSpeed: 2.8, limber: 22, push: 0.5, recoil: 1.2, v0: 575, turret: 0.05 }),
  pl_100: D({ arc: 0.044, shift: 0.05, team: "horse6", towSpeed: 2.5, limber: 30, push: 0.35, recoil: 1.0, v0: 400, turret: 0.05 }),
  de_grw34: D({ arc: 0.2, shift: 0.5, push: 2, turret: 0.2 }),
  pl_mozdz: D({ arc: 0.2, shift: 0.5, push: 2, turret: 0.2 }),
};

export function drive(id: string): Drive | undefined {
  return DRIVE[id];
}
