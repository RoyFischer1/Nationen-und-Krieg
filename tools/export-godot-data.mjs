// Schreibt Einheiten- und Fahrwerte aus dem TypeScript-Projekt nach godot/data (gemeinsame Quelle für beide Spiele).
// Aufruf: npx rolldown tools/export-godot-data.mjs --file /tmp/x.mjs --format esm && node /tmp/x.mjs
import { writeFileSync, copyFileSync } from "node:fs";
import { ALL_UNITS } from "../src/data/units1939.ts";
import { DRIVE } from "../src/data/drive.ts";
writeFileSync("godot/data/units1939.json", JSON.stringify({ units: ALL_UNITS, drive: DRIVE }, null, 1));
copyFileSync("src/data/vehiclegeo.json", "godot/data/vehiclegeo.json");
console.log(ALL_UNITS.length, "Einheiten");
