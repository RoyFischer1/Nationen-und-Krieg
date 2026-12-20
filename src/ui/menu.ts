// Startmenü: Epoche, Szenario und Nation wählen.

import type { Nation } from "../data/types";

export interface GameConfig {
  player: Nation | null; // null = KI gegen KI zuschauen
  seed: number;
}

const MODES = [
  { id: "WW1", name: "Erster Weltkrieg", years: "1914–1918", ready: false, text: "Bewegungskrieg 1914 und 1918, Ostfront. In Vorbereitung." },
  { id: "INTERWAR", name: "Zwischenkriegszeit", years: "1918–1939", ready: false, text: "Russischer Bürgerkrieg, Polnisch-Sowjetischer Krieg, Spanischer Bürgerkrieg. In Vorbereitung." },
  { id: "WW2", name: "Zweiter Weltkrieg", years: "1939–1945", ready: true, text: "Polenfeldzug 1939: Deutsches Reich gegen Polen." },
];

export function showMenu(root: HTMLElement, onStart: (cfg: GameConfig) => void) {
  let nation: Nation = "DE";
  root.innerHTML = `
    <div class="menu"><div class="box">
      <h1>NATIONEN UND KRIEG</h1>
      <div class="sub">Taktische Echtzeitstrategie 1914–1945 · Prototyp 0.2</div>
      <h2>Epoche</h2>
      <div class="cards">${MODES.map((m) => `
        <div class="card ${m.ready ? "sel" : "locked"}"><b>${m.name}</b><span>${m.years}<br>${m.text}</span></div>`).join("")}
      </div>
      <h2>Szenario</h2>
      <div class="cards"><div class="card sel" style="grid-column: span 3">
        <b>Fall Weiss – An der Warthe, September 1939</b>
        <span>Polnische Truppen verteidigen drei Dörfer hinter einem Fluss. Die Wehrmacht greift von Westen über zwei Brücken und eine Furt an.
        Wer die Dörfer hält, sammelt Siegpunkte. 1500 Siegpunkte oder die höhere Punktzahl nach 25 Minuten gewinnen.</span>
      </div></div>
      <h2>Nation</h2>
      <div class="cards" id="nations">
        <div class="card sel" data-n="DE"><b style="color:var(--de)">Deutsches Reich</b><span>Stärkere Panzer und Artillerie, aber der Fluss liegt vor euch.</span></div>
        <div class="card" data-n="PL"><b style="color:var(--pl)">Polen</b><span>Grosse Infanteriegruppen, starke 37-mm-Bofors, wenige Panzer. Näher an den Dörfern.</span></div>
        <div class="card locked"><b>Weitere Nationen</b><span>Frankreich, Grossbritannien, Sowjetunion … folgen.</span></div>
      </div>
      <div class="actions">
        <button class="primary" id="start">Gefecht beginnen</button>
        <button id="watch">KI gegen KI zuschauen</button>
      </div>
    </div></div>`;
  const cards = root.querySelectorAll<HTMLElement>("#nations .card[data-n]");
  cards.forEach((c) =>
    c.addEventListener("click", () => {
      nation = c.dataset.n as Nation;
      cards.forEach((o) => o.classList.toggle("sel", o === c));
    }),
  );
  const seed = Math.floor(Math.random() * 100000);
  root.querySelector("#start")!.addEventListener("click", () => onStart({ player: nation, seed: 1939 + (seed % 7) }));
  root.querySelector("#watch")!.addEventListener("click", () => onStart({ player: null, seed: 1939 + (seed % 7) }));
}
