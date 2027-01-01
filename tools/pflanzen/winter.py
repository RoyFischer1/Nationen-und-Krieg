"""Zweigbilder für den Winter, gleiche Feldordnung wie blaetter.py: 0 kahle Eiche, 1 kahle Birke, 2 Kiefer mit Schnee / 3 Fichte mit Schnee, 4 kahler Obstzweig, 5 kahler Busch, sonst leer.
Schnee ist reines Blau (0, 0, 1); baum.gdshader erkennt ihn daran und färbt ihn weiss, alles andere nimmt die Farbe des Baumes an."""
import math, random, os, numpy as np, cairocffi as c
import blaetter
from blaetter import feld, ast
SCH = (.02, .02, 1.0)
# Verkleinerungsstufe: kahle Zweige werden je Stufe neu gezeichnet, nie dünner als gut ein Bildpunkt, dafür ohne die feinsten Ruten. So bleiben es in der Ferne Zweige statt eines grauen Schleiers
DUENN, AB = 0.0, 0
def holz(x, a, b, w, g, schnee=0):
    x.set_line_cap(c.LINE_CAP_ROUND); x.set_line_width(w); x.set_source_rgb(g * 1.08, g * .95, g * .88); x.move_to(*a); x.line_to(*b); x.stroke()
    # Schnee liegt auf der Oberseite waagrechter Zweige
    flach = abs(b[0] - a[0]) / (math.hypot(b[0] - a[0], b[1] - a[1]) + 1e-6)
    if schnee and random.random() < schnee * flach: x.set_line_width(w * .75); x.set_source_rgb(*SCH); x.move_to(a[0], a[1] - w * .55); x.line_to(b[0], b[1] - w * .55); x.stroke()
def kahl(w0, d0, tiefe, haeng, gabel, schnee, laenge=.86, streu=.30, feinst=.0042):
    def f(x):
        def trieb(p, w, l, d, t):
            n = max(4, int(l / .045)); s = 1
            for i in range(n):
                w += random.uniform(-streu, streu) * .5; w += haeng * (1 - t / (tiefe + .01)) * math.sin(math.pi / 2 - w) * .22 * (1 if math.cos(w) * 1 > -2 else 0)
                q = (p[0] + math.cos(w) * l / n, p[1] + math.sin(w) * l / n)
                if not (.015 < q[0] < .985 and .015 < q[1] < .995): return
                g = random.uniform(.34, .58); zs = random.getstate()
                if t >= min(AB, tiefe): holz(x, p, q, max(feinst, DUENN, d * (1 - .65 * i / n)), g, schnee)
                random.setstate(zs); random.random()
                if t > 0 and i > 0 and (i % gabel == 0 or t == 1): s = -s; trieb(q, w + s * random.uniform(.40, .95), l * random.uniform(.34, .56) * (1.05 - .45 * i / n), d * .58, t - 1)
                p = q
        for w in w0: trieb((.5 + random.uniform(-.015, .015), .99), w, laenge * (1 if abs(w + 1.57) < .3 else .78), d0, tiefe)
    return f
def nadeln(x, p, w, l, g, br): x.set_line_width(br); x.set_source_rgb(g * .90, g, g * .86); x.move_to(*p); x.line_to(min(.99, max(.01, p[0] + math.cos(w) * l)), min(.99, max(.01, p[1] + math.sin(w) * l))); x.stroke()
def polster(x, a, b, w, dicht):
    """Schneepolster auf einem Zweig: aneinandergereihte ungleiche Ballen, an den Nadelspitzen ausgefranst"""
    L = math.hypot(b[0] - a[0], b[1] - a[1]); n = max(3, int(L / .011)); t0 = random.uniform(0, .25); luecke = 0; x.set_source_rgb(*SCH)
    for i in range(n):
        t = t0 + (1 - t0) * i / n
        if luecke > 0: luecke -= 1; continue
        if random.random() > dicht: luecke = random.randint(1, 4); continue
        r = w * random.uniform(.55, 1.1) * (1 - .45 * t); px, py = a[0] + (b[0] - a[0]) * t + random.uniform(-.006, .006), a[1] + (b[1] - a[1]) * t + random.uniform(-.006, .006)
        x.arc(px, py, r, 0, 6.3); x.fill()
        for _ in range(2): q = random.uniform(0, 6.28); x.arc(px + math.cos(q) * r * 1.25, py + math.sin(q) * r * 1.25, r * .35, 0, 6.3); x.fill()
def fichte(x):
    tr = [((.5, .99), (.5, .05))] + [((.5, .95 - .075 * i), (.5 + s * (.44 * (1 - i / 13.5)), .95 - .075 * i - .13)) for i in range(12) for s in (-1, 1)]
    for a, b in tr: ast(x, a, b, .012 if a[1] > .98 else .006, .30)
    for g0, g1 in ((.30, .46), (.50, .72), (.70, .96)):
        for a, b in tr:
            L = math.hypot(b[0] - a[0], b[1] - a[1]); w0 = math.atan2(b[1] - a[1], b[0] - a[0])
            for i in range(int(L * 150)): t = random.random(); s = random.choice((-1, 1)); nadeln(x, (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t), w0 + s * random.uniform(.5, 1.1), random.uniform(.030, .052), random.uniform(g0, g1), .0050)
    for a, b in tr: polster(x, a, b, .024 if a[1] > .98 else .0215, .93)
def kiefer(x):
    tr = [((.5, .99), (.5, .30))] + [((.5, .92 - .13 * i), (.5 + (1 if i % 2 else -1) * (.36 - .035 * i), .66 - .125 * i)) for i in range(5)]
    for a, b in tr: ast(x, a, b, .014 if a[1] > .98 else .009, .34)
    def lage(g0, g1, n):
        for a, b in tr:
            w0 = math.atan2(b[1] - a[1], b[0] - a[0])
            for i in range(n): t = random.uniform(.38, 1.0); nadeln(x, (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t), w0 + random.gauss(0, .85) * (1.15 - .35 * t), random.uniform(.11, .20), random.uniform(g0, g1), random.uniform(.0030, .0046))
    lage(.30, .46, 95); lage(.48, .72, 95)
    for a, b in tr:
        m = (a[0] + (b[0] - a[0]) * .82, a[1] + (b[1] - a[1]) * .82)
        for i in range(58): q = random.uniform(0, 6.28); r = abs(random.gauss(0, .050)); x.set_source_rgb(*SCH); x.arc(m[0] + math.cos(q) * r * 1.3, m[1] + math.sin(q) * r, random.uniform(.007, .019), 0, 6.3); x.fill()
    lage(.66, .98, 38)
leer = lambda x: (x.set_source_rgb(.4, .4, .4), x.rectangle(.45, .45, .1, .1), x.fill())
F = [kahl((-1.57, -2.1, -1.04), .013, 3, 0, 2, .55), kahl((-1.57, -1.90, -1.24), .0085, 3, .9, 2, .25, .92, .22, .0038), kiefer, fichte, kahl((-1.57, -2.2, -.94), .011, 3, 0, 1, .55, .80, .42), kahl((-1.57, -2.0, -1.14, -2.5, -.64), .0085, 3, -.15, 2, .50, .86, .34), leer, leer, leer]
if __name__ == '__main__':
    import cv2
    def atlas(fs): a = [feld(f, i + 3) for i, f in enumerate(fs)]; return np.concatenate([np.concatenate(a[:3], 1), np.concatenate(a[3:6], 1), np.concatenate(a[6:], 1)], 0)
    null = atlas(F); blatt = np.zeros((2304, 1536, 4), np.uint8); blatt[:1536] = null; kahle = (0, 1, 4, 5); x0 = 0
    for st in range(1, 8):
        S2 = 512 >> st; klein = cv2.resize(null, (S2 * 3, S2 * 3), interpolation=cv2.INTER_AREA); blaetter.S = S2; DUENN = 1.30 / S2; AB = 0 if st <= 1 else 1 if st <= 2 else 2 if st <= 4 else 3
        for k in kahle: y, x = k // 3 * S2, k % 3 * S2; klein[y:y + S2, x:x + S2] = feld(F[k], k + 3)
        blatt[1536:1536 + S2 * 3, x0:x0 + S2 * 3] = klein; x0 += S2 * 3
    ziel = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../godot/data/zweige_winter.bin'); open(ziel, 'wb').write(cv2.imencode('.png', blatt[..., [2, 1, 0, 3]], [cv2.IMWRITE_PNG_COMPRESSION, 9])[1].tobytes()); print(blatt.shape, os.path.getsize(ziel))
    f = blatt[..., :3].astype(float) / 255; s = np.clip(f[..., 2:] - f[..., 1:2], 0, 1); al = blatt[..., 3:] / 255.; v = (f * np.array([.25, .35, .22]) * 1.3 * (1 - s) + s * .95) * al + np.array([.55, .6, .68]) * (1 - al); cv2.imwrite('/tmp/zw.jpg', (v[:, :, ::-1] * 255).astype(np.uint8))
