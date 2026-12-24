// Gefechtsgeräusche mit WebAudio, ohne Tondateien: Rauschen und Schwingungen, nach Entfernung
// zur Bildmitte gedämpft und verzögert (Schall 340 m/s). Nah heran laut, weit weg leise und dumpf,
// wie in Defilade.

import type { World } from "../sim/world";
import type { Camera } from "../render/camera";

export class Sound {
  private ac: AudioContext | null = null;
  private noise: AudioBuffer | null = null;
  private master: GainNode | null = null;
  private lastT = 0;
  private budget = 0;
  muted = false;

  /** Browser erlauben Ton erst nach einer Nutzeraktion */
  unlock() {
    if (this.ac) {
      if (this.ac.state === "suspended") void this.ac.resume();
      return;
    }
    try {
      this.ac = new AudioContext();
    } catch {
      return;
    }
    const n = this.ac.sampleRate;
    this.noise = this.ac.createBuffer(1, n, n);
    const d = this.noise.getChannelData(0);
    for (let i = 0; i < n; i++) d[i] = Math.random() * 2 - 1;
    this.master = this.ac.createGain();
    this.master.gain.value = 0.5;
    this.master.connect(this.ac.destination);
  }

  close() {
    void this.ac?.close();
    this.ac = null;
  }

  /** Neue Ereignisse seit dem letzten Aufruf vertonen */
  update(w: World, cam: Camera) {
    const t0 = this.lastT;
    this.lastT = w.time;
    if (!this.ac || this.muted || w.time <= t0) return;
    this.budget = 18;
    const hear = 260 + 900 / Math.max(1, cam.zoom); // nah heran hört man nur die Umgebung
    const zf = Math.max(0.35, Math.min(1, cam.zoom / 6));
    for (const f of w.fx) {
      if (f.t0 <= t0 || f.t0 > w.time) continue;
      if (f.kind === "tracer") this.play(f.x0, f.y0, f.r > 1 ? "cannon" : "shot", cam, hear, zf);
      else if (f.kind === "muzzle") this.play(f.x0, f.y0, "gun", cam, hear * 1.6, zf);
      else if (f.kind === "boom") this.play(f.x0, f.y0, f.r >= 14 ? "big" : "boom", cam, hear * 1.8, zf, f.t0 - w.time);
    }
  }

  private play(x: number, y: number, kind: "shot" | "cannon" | "gun" | "boom" | "big", cam: Camera, hear: number, zf: number, later = 0) {
    if (this.budget-- <= 0 || !this.ac || !this.noise || !this.master) return;
    const d = Math.hypot(x - cam.cx, y - cam.cy);
    if (d > hear) return;
    const near = 1 - d / hear;
    const vol = near * near * zf * (kind === "shot" ? 0.25 : kind === "cannon" ? 0.7 : 0.9);
    if (vol < 0.01) return;
    const ac = this.ac;
    const at = ac.currentTime + Math.max(0, later) + d / 340;
    const src = ac.createBufferSource();
    src.buffer = this.noise;
    src.playbackRate.value = 0.8 + Math.random() * 0.4;
    const filt = ac.createBiquadFilter();
    filt.type = "lowpass";
    // weit weg dumpfer
    const base = kind === "shot" ? 3200 : kind === "cannon" ? 1400 : kind === "gun" ? 900 : kind === "boom" ? 700 : 380;
    filt.frequency.value = base * (0.35 + 0.65 * near);
    const g = ac.createGain();
    const len = kind === "shot" ? 0.09 : kind === "cannon" ? 0.45 : kind === "gun" ? 0.7 : kind === "boom" ? 0.8 : 1.6;
    g.gain.setValueAtTime(0, at);
    g.gain.linearRampToValueAtTime(vol, at + 0.004);
    g.gain.exponentialRampToValueAtTime(0.001, at + len);
    src.connect(filt).connect(g).connect(this.master);
    src.start(at, Math.random() * 0.5, len + 0.05);
    if (kind === "big" || kind === "boom" || kind === "cannon") {
      // tiefer Wumms
      const o = ac.createOscillator();
      o.type = "sine";
      o.frequency.setValueAtTime(kind === "big" ? 70 : 95, at);
      o.frequency.exponentialRampToValueAtTime(30, at + len * 0.8);
      const og = ac.createGain();
      og.gain.setValueAtTime(vol * 0.8, at);
      og.gain.exponentialRampToValueAtTime(0.001, at + len);
      o.connect(og).connect(this.master);
      o.start(at);
      o.stop(at + len + 0.05);
    }
  }
}
