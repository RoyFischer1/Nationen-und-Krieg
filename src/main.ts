import "./style.css";
import { Game } from "./ui/game";
import { showMenu } from "./ui/menu";

const canvas = document.getElementById("game") as HTMLCanvasElement;
const ui = document.getElementById("ui") as HTMLDivElement;

let game: Game | null = null;

function openMenu() {
  game?.destroy();
  game = null;
  showMenu(ui, (cfg) => {
    ui.innerHTML = `<div class="loading">Karte wird gezeichnet …</div>`;
    // kurz warten, damit der Ladehinweis erscheint
    setTimeout(() => {
      game = new Game(canvas, ui, cfg, openMenu);
    }, 30);
  });
}

openMenu();
