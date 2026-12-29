"""Schneidet aus den sieben CC0-Aufnahmen (quellen/, Nachweis in Quellen.csv) die Klänge für das Spiel.
Aufruf: python3 schneiden.py   ->  godot/data/klang/*.klang (WAV, mono, 16 Bit; eigene Endung, damit Godot sie unverändert ins Paket nimmt)"""
import os, subprocess, wave
import numpy as np
from scipy.signal import butter, sosfilt, resample
Q = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'quellen'); Z = os.path.join(Q, '../../../godot/data/klang'); SR = 32000
def lade(f): return np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{Q}/{f}.mp3', '-ac', '1', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True, check=True).stdout, np.float32).astype(float)
def teil(x, a, b, ein=.002, aus=.25):
    s = x[int(a * SR):int(b * SR)].copy(); n = int(ein * SR); m = int(aus * SR); s[:n] *= np.linspace(0, 1, n); s[-m:] *= np.linspace(1, 0, m) ** 2; return s
def filt(x, art, f): return sosfilt(butter(2, f, art, fs=SR, output='sos'), x)
def tempo(x, k): return resample(x, int(len(x) / k))
def schreib(name, x, spitze=.92):
    x = np.tanh(x / np.abs(x).max() * 1.15) ; x = x / np.abs(x).max() * spitze; os.makedirs(Z, exist_ok=True)
    with wave.open(f'{Z}/{name}.klang', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype('<i2').tobytes())
    print(f'{name:12} {len(x) / SR:5.2f} s')
def schleife(x, a, b, blende=.7):
    """nahtlos: das Ende wird leistungsgleich in den Anfang geblendet; Pegelschwankung geglättet"""
    n = int(blende * SR); s = x[int(a * SR):int(b * SR) + n].copy(); h = np.sqrt(np.convolve(s ** 2, np.ones(SR // 2) / (SR // 2), 'same')) + 1e-4; s *= np.median(h) / h
    t = np.linspace(0, np.pi / 2, n); L = len(s) - n; s[:n] = s[:n] * np.sin(t) + s[L:] * np.cos(t); return s[:L]
if __name__ == '__main__':
    k, a, m, r = lade('04_Kanone'), lade('05_Artillerie'), lade('06_Schweres_MG'), lade('07_K98_Nachladen')
    # Kanonen: zwei Schüsse, dazu eine hellere, kürzere Fassung für 2 cm bis 4,7 cm
    for i, (t0, t1) in enumerate([(.13, 3.4), (6.36, 9.6)]): s = teil(k, t0, t1, .001, 1.2); schreib(f'gun_{i}', s); schreib(f'cannon_{i}', filt(tempo(s[:int(1.7 * SR)] * np.exp(-np.arange(int(1.7 * SR)) / SR * 1.6), 1.28), 'high', 90))
    # Haubitzen: drei Abschüsse; tiefer und dumpfer sind es die grossen Einschläge
    for i, (t0, t1) in enumerate([(.0, 3.02), (3.07, 5.05), (5.10, 6.90)]): s = teil(a, t0, t1, .001, .5); schreib(f'howitzer_{i}', s); d = filt(tempo(s, .66), 'low', 2600); schreib(f'big_{i}', d); schreib(f'boom_{i}', filt(tempo(s, .92)[:int(1.9 * SR)] * np.exp(-np.arange(min(len(tempo(s, .92)), int(1.9 * SR))) / SR * 1.3), 'low', 5200))
    # Schweres MG: sauberer Einzelschuss mit Mechanik, davor der Nachhall eines Stosses; daraus baut das Spiel Stösse in der Schussfolge der Waffe
    ein = [31.527, 31.637, 31.770, 31.889, 32.020, 32.152, 32.287, 32.420, 32.548]
    for i in range(4): schreib(f'mgschuss_{i}', teil(m, ein[i * 2] - .004, ein[i * 2] + .105, .001, .03))
    schreib('mghall', teil(m, 12.205, 12.95, .001, .4))
    # Repetieren
    for i, (t0, t1) in enumerate([(5.03, 6.36), (15.02, 16.06), (17.72, 18.80)]): schreib(f'bolt_{i}', filt(teil(r, t0, t1, .004, .08), 'high', 160), .8)
    # Fahrzeuge: Leerlauf, Fahrt auf Ketten, Motor
    t26, leer, mot = lade('01_T26_Fahrt'), lade('02_Panzer_Leerlauf'), lade('03_Panzermotor')
    schreib('kette', schleife(t26, 7.4, 12.6, .6), .7); schreib('leerlauf', filt(schleife(leer, 52.5, 60.5, 1), 'high', 45), .7); schreib('motor', schleife(mot, .1, 4.8, .7), .7); schreib('fahrt', filt(schleife(leer, 80, 88, 1), 'high', 45), .7)
