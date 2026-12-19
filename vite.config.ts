import { defineConfig } from "vite";
import { viteSingleFile } from "vite-plugin-singlefile";

// base "./" damit die Seite sowohl auf GitHub Pages als auch per Doppelklick läuft
export default defineConfig({
  base: "./",
  plugins: [viteSingleFile()],
  build: { outDir: "dist", target: "es2022" },
});
