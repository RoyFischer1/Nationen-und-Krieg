"""Bäckt die Bildvorlagen der Waffeneffekte: Rauchballen mit Beleuchtung aus sechs Richtungen, Erdgarben als Ablauf, Mündungsblitze.
Aufruf: python3 backen.py [rauch] [garbe] [blitz]  ->  godot/data/fx_*.bin (PNG)"""
import os, sys
import numpy as np
from scipy.ndimage import zoom, gaussian_filter, map_coordinates
from PIL import Image
Z = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../godot/data')
def speich(name, a): Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(f'{Z}/{name}.bin', 'PNG', optimize=True); print(name, a.shape, os.path.getsize(f'{Z}/{name}.bin') // 1024, 'kB')
def rausch(rg, form, zelle):
    n = [int(np.ceil(s / zelle)) + 3 for s in form]; g = rg.random(n, dtype=np.float32); sl = zoom(g, [(s + zelle * 2) / a for s, a in zip(form, n)], order=2, mode='nearest', prefilter=False); return sl[tuple(slice(0, s) for s in form)]
def rauch():
    """16 Ballen; A: Licht von rechts, oben, vorn, Deckkraft; B: links, unten, hinten, Hitze im Kern"""
    T = 256; D = 96; A = np.zeros((4 * T, 4 * T, 4), np.float32); B = np.zeros_like(A); y, x, z = np.meshgrid(np.linspace(1, -1, T), np.linspace(-1, 1, T), np.linspace(-1, 1, D), indexing='ij'); y, x, z = [q.astype(np.float32) for q in (y, x, z)]
    for i in range(16):
        rg = np.random.default_rng(40 + i); form = (T, T, D * 2)
        def fein(c): return rausch(rg, form, c)[:, :, ::2]
        w = [(fein(70) - .5) * .55 for _ in range(3)]; b = np.zeros_like(x); am = 0
        for c, a in ((64, 1), (32, .62), (16, .36), (8, .20), (5, .10)): n = fein(c); b += a * (1 - np.abs(2 * n - 1) * 1.6); am += a
        b /= am; k = 1 - np.sqrt(((x + w[0]) * 1.36) ** 2 + ((y + w[1]) * 1.36) ** 2 + ((z + w[2]) * 1.36) ** 2); rand = np.clip((1 - np.maximum(np.abs(x), np.abs(y))) / .12, 0, 1); d = np.clip((k * 1.35 + (b - .52) * 1.15 - .10) * 3.2, 0, 1) * rand
        s = 7.5 * 2 / T; sz = 7.5 * 2 / D; cum = lambda q, ax: np.cumsum(q, ax) - q * .5; rev = lambda q, ax: np.flip(cum(np.flip(q, ax), ax), ax)
        L = [np.exp(-rev(d, 1) * s), np.exp(-cum(d, 0) * s), None, np.exp(-cum(d, 1) * s), np.exp(-rev(d, 0) * s), None]; vorn = np.exp(-rev(d, 2) * sz * .8); L[2] = vorn; L[5] = np.exp(-cum(d, 2) * sz)
        vis = np.exp(-rev(d, 2) * sz * 1.6) * d * sz * 1.6; al = vis.sum(2); al_ = np.maximum(al, 1e-4); r, c = i // 4 * T, i % 4 * T
        # Streulicht: innen nie ganz schwarz
        for j in range(3): A[r:r + T, c:c + T, j] = (vis * (L[j] * .85 + .15 * vorn)).sum(2) / al_; B[r:r + T, c:c + T, j] = (vis * (L[j + 3] * .85 + .15 * vorn)).sum(2) / al_
        A[r:r + T, c:c + T, 3] = np.clip(al * 1.02, 0, 1); heiss = np.clip(k * 1.5 + (b - .5) * .9, 0, 1); B[r:r + T, c:c + T, 3] = (vis * heiss).sum(2) / al_
    # Farbe unter durchsichtigen Rändern auffüllen, sonst säumen sie beim Verkleinern dunkel
    speich('fx_rauch_a', A); speich('fx_rauch_b', B)
def garbe():
    """Erdgarbe von der Seite, Fuss in der Mitte unten: 4 Fassungen (Zeilen) mal 8 Zeitpunkte; R Helligkeit, G Anteil grober Brocken, A Deckkraft"""
    T = 256; S = 2; H = T * S; A = np.zeros((4 * T, 8 * T, 4), np.float32)
    for v in range(4):
        rg = np.random.default_rng(7 + v); N = 60000; strahl = 26 + v * 5; mitte = rg.normal(0, .46, strahl); kraft = rg.uniform(.45, 1.0, strahl) * np.clip(1.08 - .55 * np.abs(mitte), .25, 1); s = rg.integers(0, strahl, N); f = rg.random(N) ** .55
        w = mitte[s] + rg.normal(0, .075, N) * (1.5 - f * .9); sp = kraft[s] * f * rg.uniform(.9, 1.05, N); gr = rg.random(N) ** 14; tief = rg.random(N); verz = rg.exponential(.025, N)
        # Wurf mit Luftwiderstand: kleine Krumen bleiben früher stehen
        for t in range(8):
            q = np.maximum(0, (t + .55) / 8 * 1.18 - verz); k = 2.6 - 1.9 * gr; weg = (1 - np.exp(-k * q)) / k; X = np.sin(w) * sp * weg * 3.0; Y = np.cos(w) * sp * weg * 2.75 - .74 * (q - weg) * 2 / k * (0.55 + .75 * gr); ok = Y > -.02
            px = ((X * .5 + .5) * H); py = H - 1 - Y * H * .93; fein, _, _ = np.histogram2d(py[ok], px[ok], H, [[0, H], [0, H]]); gewicht = tief[ok]; hell, _, _ = np.histogram2d(py[ok], px[ok], H, [[0, H], [0, H]], weights=gewicht); alt = t / 7
            staub = gaussian_filter(fein, 2.2 + 5 * alt) * (1.5 - .6 * alt) + gaussian_filter(fein, 9 + 12 * alt) * 1.8 * (1 - .35 * alt); korn = np.zeros((H, H)); kh = np.zeros((H, H)); g = np.where(ok & (gr > .30))[0]
            for i in g[:900]:
                r = .9 + gr[i] ** 3 * 3.6 * rg.uniform(.5, 1); cx, cy = px[i], py[i]; x0, x1, y0, y1 = int(cx - r - 1), int(cx + r + 2), int(cy - r - 1), int(cy + r + 2)
                if x0 < 0 or y0 < 0 or x1 >= H or y1 >= H: continue
                yy, xx = np.mgrid[y0:y1, x0:x1]; e = rg.uniform(.45, 1.8); m = np.clip(r - np.hypot((xx - cx) * e, (yy - cy) / e) + .5, 0, 1); hl = .30 + .45 * np.clip(.5 - (yy - cy) / r * .5 + (xx - cx) / r * .25, 0, 1); korn[y0:y1, x0:x1] = np.maximum(korn[y0:y1, x0:x1], m); kh[y0:y1, x0:x1] = np.where(m > .3, hl, kh[y0:y1, x0:x1])
            punkt = np.clip(gaussian_filter(fein, .7) * .9, 0, 1); al = 1 - (1 - np.clip(1 - np.exp(-staub * .85), 0, 1)) * (1 - punkt * .45) * (1 - korn); n = rausch(rg, (H, H), 22) * .55 + rausch(rg, (H, H), 9) * .3 + rausch(rg, (H, H), 4) * .15; dichte = gaussian_filter(fein, 9); oben = np.clip(1 - np.exp(-np.cumsum(gaussian_filter(fein, 4), 0) / H * 14), 0, 1); li = np.clip(.88 - .55 * oben + (n - .5) * .55 - .10 * np.clip(dichte, 0, 1), .08, 1); li = li * (1 - korn) + kh * korn; al *= np.clip(1.15 - .25 * alt - (n < .42 + .10 * alt) * .22 * alt, 0, 1)
            rand = np.clip(np.minimum(np.arange(H), np.arange(H)[::-1]) / 24, 0, 1)[None, :] * np.clip(np.arange(H) / 16, 0, 1)[:, None]; kl = lambda q: q.reshape(T, 2, T, 2).mean((1, 3)); al = al * rand; r, c = v * T, t * T; A[r:r + T, c:c + T, 0] = kl(li * al) / np.maximum(kl(al), 1e-3); A[r:r + T, c:c + T, 1] = kl(korn); A[r:r + T, c:c + T, 3] = kl(al)
    speich('fx_garbe', A)
def blitz():
    """Mündungsblitz: obere Reihe vier Zungen (von links nach rechts), untere vier Sterne von vorn; R Hitze, G Glühhof"""
    T = 256; A = np.zeros((2 * T, 4 * T, 3), np.float32); y, x = np.mgrid[0:T, 0:T].astype(np.float32); u = x / T; v = (y / T - .5) * 2
    for i in range(4):
        rg = np.random.default_rng(90 + i); n = rausch(rg, (T, T), 46) * .5 + rausch(rg, (T, T), 21) * .3 + rausch(rg, (T, T), 9) * .2; sch = (rausch(rg, (T, T), 60) - .5) * .35 * u; q = v + sch
        breit = .07 + .30 * np.sin(np.clip(u * 1.02, 0, 1) ** .62 * np.pi).clip(0) ** 1.4 * (1 - .35 * u); h = 1 - np.abs(q) / np.maximum(breit, .02) + (n - .5) * (.9 + 2.6 * u) - np.clip(u - .40, 0, 1) * 1.5; h *= np.clip(u / .03, 0, 1) * np.clip((1 - u) / .10, 0, 1) * np.clip((1 - np.abs(v)) / .15, 0, 1); hof = np.exp(-((u - .32) / .34) ** 2 * 1.6 - (v / .40) ** 2 * 1.9) * np.clip((1 - np.abs(v)) / .3, 0, 1) * np.clip(u / .2, 0, 1); A[:T, i * T:(i + 1) * T, 0] = np.clip(h, 0, 1); A[:T, i * T:(i + 1) * T, 1] = hof
        r = np.hypot(u * 2 - 1, v); a = np.arctan2(v, u * 2 - 1); z = 5 + i % 3; ph = rg.uniform(0, 6.28); l = np.abs(np.cos((a + ph) * z / 2)) ** 9 * (.50 + .42 * np.sin(a * 2 + ph)) + .26; h = 1 - r / np.maximum(l * .92, .05) + (n - .5) * 1.5 - r * .35; h = np.maximum(h, 1 - r / .24) * np.clip((1 - r) / .15, 0, 1); A[T:, i * T:(i + 1) * T, 0] = np.clip(h, 0, 1); A[T:, i * T:(i + 1) * T, 1] = np.exp(-(r / .48) ** 2 * 1.7) * np.clip((1 - r) / .3, 0, 1)
    speich('fx_blitz', A)
if __name__ == '__main__':
    for n in sys.argv[1:] or ['rauch', 'garbe', 'blitz']: globals()[n]()
