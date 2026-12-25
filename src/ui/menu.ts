// Startmenü: Epoche, Kartengenerator (wie Defilade), Nation.

import type { Nation } from "../data/types";
import { DEFAULT_MAP, mapCode, parseMapCode, type MapOptions } from "../sim/map";

export interface GameConfig {
  player: Nation | null; // null = KI gegen KI zuschauen
  seed: number;
  map: MapOptions;
}

const MODES = [
  { id: "WW1", name: "Erster Weltkrieg", years: "1914–1918", ready: false, text: "Bewegungskrieg 1914 und 1918, Ostfront. In Vorbereitung." },
  { id: "INTERWAR", name: "Zwischenkriegszeit", years: "1918–1939", ready: false, text: "Russischer Bürgerkrieg, Polnisch-Sowjetischer Krieg, Spanischer Bürgerkrieg. In Vorbereitung." },
  { id: "WW2", name: "Zweiter Weltkrieg", years: "1939–1945", ready: true, text: "Polenfeldzug 1939: Deutsches Reich gegen Polen." },
];

export function showMenu(root: HTMLElement, onStart: (cfg: GameConfig) => void) {
  let nation: Nation = "DE";
  let seed = 1000 + Math.floor(Math.random() * 9000);
  const opts: MapOptions = { ...DEFAULT_MAP };
  const chip = (group: string, value: string, label: string, on: boolean) => `<button class="${on ? "on" : ""}" data-g="${group}" data-v="${value}">${label}</button>`;
  root.innerHTML = `
    <div class="menu"><div class="box">
      <h1>NATIONEN UND KRIEG</h1>
      <div class="sub">Echtzeitstrategie 1914–1945 · Modus Front · Prototyp 0.16</div>
      <h2>Epoche</h2>
      <div class="cards">${MODES.map((m) => `
        <div class="card ${m.ready ? "sel" : "locked"}"><b>${m.name}</b><span>${m.years}<br>${m.text}</span></div>`).join("")}
      </div>
      <h2>Front – Polen, September 1939</h2>
      <div class="cards"><div class="card sel" style="grid-column: span 3; cursor: default">
        <span>Jede Seite hat ein Hauptquartier am Kartenrand und einen Stützpunkt im eigenen Ort. Der Ort in der Mitte ist neutral.
        Pioniere bauen Stützpunkte, Lastwagen bringen Nachschub. Wer einen feindlichen Stützpunkt 8 Sekunden lang besetzt, ohne dass ein Verteidiger
        in der Nähe ist, nimmt ihn ein. Verlorene Stützpunkte, Verluste und ein bedrohtes Hauptquartier kosten Moral. Bei 0 ist die Armee gebrochen.</span>
        <div class="gen">
          <div><label>Grösse</label>${chip("size", "900", "0,9 km", false)}${chip("size", "1200", "1,2 km", true)}${chip("size", "1500", "1,5 km", false)}</div>
          <div><label>Orte</label>${chip("towns", "3", "3", true)}${chip("towns", "5", "5", false)}</div>
          <div><label>Fluss</label>${chip("river", "1", "mit Fluss", true)}${chip("river", "0", "ohne", false)}</div>
          <div><label>Kartencode</label><input id="code" spellcheck="false"> <button id="reroll">Neu würfeln</button></div>
        </div>
      </div></div>
      <h2>Nation</h2>
      <div class="cards" id="nations">
        <div class="card sel" data-n="DE"><b style="color:var(--de)">Deutsches Reich</b><span>Stärkere Panzer und Artillerie, weniger Männer.</span></div>
        <div class="card" data-n="PL"><b style="color:var(--pl)">Polen</b><span>Mehr Männer und Versorgung, starke 37-mm-Bofors, wenige Panzer.</span></div>
        <div class="card locked"><b>Weitere Nationen</b><span>Frankreich, Grossbritannien, Sowjetunion … folgen.</span></div>
      </div>
      <div class="actions">
        <button class="primary" id="start">Gefecht beginnen</button>
        <button id="watch">KI gegen KI zuschauen</button>
      </div>
    </div></div>`;
  const code = root.querySelector<HTMLInputElement>("#code")!;
  const syncCode = () => (code.value = mapCode(seed, opts));
  syncCode();
  root.querySelectorAll<HTMLButtonElement>("[data-g]").forEach((b) =>
    b.addEventListener("click", () => {
      const g = b.dataset.g!, v = b.dataset.v!;
      if (g === "size") opts.size = Number(v);
      if (g === "towns") opts.towns = Number(v);
      if (g === "river") opts.river = v === "1";
      root.querySelectorAll<HTMLButtonElement>(`[data-g="${g}"]`).forEach((o) => o.classList.toggle("on", o === b));
      syncCode();
    }),
  );
  code.addEventListener("change", () => {
    const p = parseMapCode(code.value);
    if (!p) return void syncCode();
    seed = p.seed;
    Object.assign(opts, p.opts);
    root.querySelectorAll<HTMLButtonElement>("[data-g]").forEach((o) => {
      const g = o.dataset.g!, v = o.dataset.v!;
      o.classList.toggle("on", (g === "size" && Number(v) === opts.size) || (g === "towns" && Number(v) === opts.towns) || (g === "river" && (v === "1") === opts.river));
    });
  });
  root.querySelector("#reroll")!.addEventListener("click", () => {
    seed = 1000 + Math.floor(Math.random() * 9000);
    syncCode();
  });
  const cards = root.querySelectorAll<HTMLElement>("#nations .card[data-n]");
  cards.forEach((c) =>
    c.addEventListener("click", () => {
      nation = c.dataset.n as Nation;
      cards.forEach((o) => o.classList.toggle("sel", o === c));
    }),
  );
  root.querySelector("#start")!.addEventListener("click", () => onStart({ player: nation, seed, map: { ...opts } }));
  root.querySelector("#watch")!.addEventListener("click", () => onStart({ player: null, seed, map: { ...opts } }));
}
