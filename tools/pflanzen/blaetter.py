"""Zweigbilder für Bäume und Büsche: 3 x 3 Felder zu 512 Pixel (Eiche/Linde, Birke, Kiefer / Fichte, Obst und Busch, Laub gemischt / Olive, Akazie, Dornbusch).
Helligkeit je Blatt im Bild, die Farbe kommt je Baum aus dem Spiel. Der Zweig beginnt unten in der Mitte."""
import cairocffi as c, math, random, numpy as np, os
S = 512
def feld(fn, seed):
    s = c.ImageSurface(c.FORMAT_ARGB32, S, S); x = c.Context(s); x.scale(S, S); random.seed(seed); fn(x); s.flush(); a = np.frombuffer(s.get_data(), np.uint8).reshape(S, S, 4).astype(np.float32); al = a[..., 3:] / 255; rgb = np.where(al > 0, a[..., 2::-1] / np.maximum(al, 1e-3), 0)
    # Farbe über den Rand hinausziehen, damit beim Verkleinern kein dunkler Saum entsteht
    import cv2
    m = (al[..., 0] > .5).astype(np.uint8); q = rgb.copy()
    for k in (3, 5, 9, 17, 33, 65): w = cv2.GaussianBlur(m.astype(np.float32), (k * 2 + 1,) * 2, 0); b = cv2.GaussianBlur(q * m[..., None], (k * 2 + 1,) * 2, 0) / np.maximum(w, 1e-4)[..., None]; f = (m == 0) & (w > .02); q[f] = b[f]; m = (m | f).astype(np.uint8)
    q[m == 0] = rgb[al[..., 0] > .5].mean(0); return np.concatenate([np.clip(q, 0, 255), al * 255], -1).astype(np.uint8)
def grau(x, g, w=0): x.set_source_rgb(min(1, g * (1 + .10 * w)), min(1, g), min(1, g * (1 - .12 * w)))
def ast(x, a, b, w, g=.30): x.set_line_cap(c.LINE_CAP_ROUND); x.set_line_width(w); x.set_source_rgb(g * 1.15, g * .92, g * .70); x.move_to(*a); mx, my = (a[0] + b[0]) / 2 + random.uniform(-.02, .02), (a[1] + b[1]) / 2; x.curve_to(mx, my, mx, my, *b); x.stroke()
def blatt(x, p, w, L, B, g, art='oval'):
    """ein Blatt mit Mittelrippe; eine Hälfte heller als die andere, leicht gewölbt"""
    x.save(); x.translate(*p); x.rotate(w); warm = random.uniform(-.15, .55)
    def form():
        if art == 'eiche':
            x.move_to(0, 0); n = 4
            for s in (1, -1):
                r = range(n) if s > 0 else range(n - 1, -1, -1)
                for i in r: a, b = (i + .15) / n, (i + .95) / n; h = B * (.55 + .5 * math.sin(math.pi * (i + .8) / (n + .6))); x.curve_to(*( (L * a, s * h * 1.05, L * b, s * h * 1.15, L * b, s * h * .45) if s > 0 else (L * b, s * h * 1.15, L * a, s * h * 1.05, L * a, s * h * .45)))
                if s > 0: x.curve_to(L * 1.05, B * .4, L * 1.05, -B * .4, L * .96, -B * .35)
            x.close_path()
        elif art == 'lanz': x.move_to(0, 0); x.curve_to(L * .25, B * 1.15, L * .75, B * 1.0, L, 0); x.curve_to(L * .75, -B * 1.0, L * .25, -B * 1.15, 0, 0); x.close_path()
        elif art == 'birke': x.move_to(0, 0); x.curve_to(L * .05, B * .9, L * .30, B * 1.15, L * .55, B * .62); x.line_to(L, 0); x.line_to(L * .55, -B * .62); x.curve_to(L * .30, -B * 1.15, L * .05, -B * .9, 0, 0); x.close_path()
        else: x.move_to(0, 0); x.curve_to(L * .18, B * 1.1, L * .70, B * 1.0, L, 0); x.curve_to(L * .70, -B * 1.0, L * .18, -B * 1.1, 0, 0); x.close_path()
    form(); v = c.LinearGradient(0, 0, L, 0)
    for t, k in ((0, .70), (.45, 1.0), (1, 1.10)): q = min(1, g * k); v.add_color_stop_rgb(t, min(1, q * (1 + .10 * warm)), q, q * (1 - .12 * warm))
    x.set_source(v); x.fill_preserve(); x.set_source_rgba(0, 0, 0, .16); x.set_line_width(.0022); x.stroke(); x.save(); form(); x.clip(); x.rectangle(0, 0, L * 1.1, B * 1.5); x.set_source_rgba(1, 1, .9, .10); x.fill(); x.restore()
    x.set_line_width(.0032); x.set_source_rgba(1, 1, .85, .20); x.move_to(0, 0); x.line_to(L * .93, 0); x.stroke()
    for i in range(3): t = .25 + .2 * i; x.set_line_width(.0016); x.move_to(L * t, 0); x.line_to(L * (t + .14), B * .55); x.move_to(L * t, 0); x.line_to(L * (t + .14), -B * .55); x.stroke()
    x.restore()
def laub(art, L, B, n, zw=7, haeng=0):
    def f(x):
        sp = [((.5, .99), (.5 + random.uniform(-.05, .05), .16))]; ends = []
        for i in range(zw): t = .12 + .80 * i / (zw - 1); s = 1 if i % 2 else -1; y = .97 - .78 * t; l = .40 * (1 - .55 * t) * random.uniform(.8, 1.1); sp.append(((.5, y), (.5 + s * l, y - l * random.uniform(.25, .65) + haeng * l)))
        for a, b in sp: ast(x, a, b, .011 if a[1] > .98 else .006)
        P = []
        for k, (a, b) in enumerate(sp):
            m = n * 2 if k == 0 else n
            for i in range(m): t = random.uniform(.12, 1.04); P.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, math.atan2(b[1] - a[1], b[0] - a[0]) + random.choice((-1, 1)) * random.uniform(.25, 1.25)))
        for lage, (g0, g1) in enumerate(((.36, .46), (.48, .62), (.60, .82))):
            for p in P[lage::3]:
                l = L * random.uniform(.72, 1.15); q = (min(.97, max(.03, p[0])), min(.98, max(.03, p[1]))); e = (q[0] + math.cos(p[2]) * l, q[1] + math.sin(p[2]) * l)
                if not (.01 < e[0] < .99 and .01 < e[1] < .99): continue
                blatt(x, q, p[2], l, B * random.uniform(.8, 1.1), random.uniform(g0, g1), art)
    return f
def kiefer(x):
    # büschelige Triebe: lange Nadeln strahlen vom Zweigende aus
    tr = [((.5, .99), (.5, .30))] + [((.5, .92 - .13 * i), (.5 + (1 if i % 2 else -1) * (.36 - .035 * i), .66 - .125 * i)) for i in range(5)]
    for a, b in tr: ast(x, a, b, .014 if a[1] > .98 else .009, .34)
    for lage, (g0, g1) in enumerate(((.30, .46), (.48, .70), (.68, .98))):
        for a, b in tr:
            w0 = math.atan2(b[1] - a[1], b[0] - a[0])
            for i in range(95): t = random.uniform(.38, 1.0); p = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t); w = w0 + random.gauss(0, .85) * (1.15 - .35 * t); l = random.uniform(.11, .20); g = random.uniform(g0, g1); x.set_line_width(random.uniform(.0030, .0046)); x.set_source_rgb(g * .92, g, g * .80); x.move_to(*p); x.line_to(min(.99, max(.01, p[0] + math.cos(w) * l)), min(.99, max(.01, p[1] + math.sin(w) * l))); x.stroke()
def fichte(x):
    # flacher Wedel mit hängenden Seitenzweigen, kurze dichte Nadeln
    tr = [((.5, .99), (.5, .05))] + [((.5, .95 - .075 * i), (.5 + s * (.44 * (1 - i / 13.5)), .95 - .075 * i - .13)) for i in range(12) for s in (-1, 1)]
    for a, b in tr: ast(x, a, b, .012 if a[1] > .98 else .006, .30)
    for g0, g1 in ((.30, .46), (.50, .72), (.70, .96)):
        for a, b in tr:
            L = math.hypot(b[0] - a[0], b[1] - a[1]); w0 = math.atan2(b[1] - a[1], b[0] - a[0])
            for i in range(int(L * 150)): t = random.random(); s = random.choice((-1, 1)); p = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t); w = w0 + s * random.uniform(.5, 1.1); l = random.uniform(.030, .052); g = random.uniform(g0, g1); x.set_line_width(.0050); x.set_source_rgb(g * .88, g, g * .86); x.move_to(*p); x.line_to(p[0] + math.cos(w) * l, p[1] + math.sin(w) * l); x.stroke()
def olive(x):
    # schmale Blätter paarweise an rutenförmigen Zweigen, Unterseite silbrig
    tr = [((.5, .99), (.5, .06))] + [((.5, .94 - .085 * i), (.5 + (1 if i % 2 else -1) * (.43 - .026 * i) * random.uniform(.85, 1.05), .70 - .078 * i)) for i in range(9)]
    for a, b in tr: ast(x, a, b, .010 if a[1] > .98 else .0055, .36)
    for lage, (g0, g1) in enumerate(((.36, .46), (.48, .60), (.58, .74))):
        for a, b in tr:
            w0 = math.atan2(b[1] - a[1], b[0] - a[0]); n = int(math.hypot(b[0] - a[0], b[1] - a[1]) / .017)
            for i in range(n):
                if (i + lage) % 3: continue
                t = .10 + .92 * i / n; q = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
                for s_ in (-1, 1):
                    w = w0 + s_ * random.uniform(.45, 1.0) * (1.1 - .5 * t); l = random.uniform(.075, .115); e = (q[0] + math.cos(w) * l, q[1] + math.sin(w) * l)
                    if .01 < e[0] < .99 and .01 < e[1] < .99: blatt(x, q, w, l, random.uniform(.0085, .0125), random.uniform(g0, g1) * (1.18 if random.random() < .22 else 1), 'lanz')
def akazie(x):
    # doppelt gefiederte Blättchen in Büscheln, weisse Dornen
    tr = [((.5, .99), (.5, .10))] + [((.5, .92 - .09 * i), (.5 + (1 if i % 2 else -1) * (.42 - .03 * i), .74 - .085 * i)) for i in range(8)]
    for a, b in tr: ast(x, a, b, .012 if a[1] > .98 else .007, .34)
    for a, b in tr:
        for i in range(5): t = random.uniform(.1, .9); p = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t); w = random.uniform(0, 6.28); x.set_line_width(.003); x.set_source_rgb(.85, .83, .74); x.move_to(*p); x.line_to(p[0] + math.cos(w) * .035, p[1] + math.sin(w) * .035); x.stroke()
    for g0, g1 in ((.36, .46), (.48, .60), (.58, .76)):
        for a, b in tr:
            w0 = math.atan2(b[1] - a[1], b[0] - a[0])
            for i in range(9):
                t = random.uniform(.15, 1.02); p = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t); w = w0 + random.uniform(-1.4, 1.4); l = random.uniform(.085, .135); x.set_line_width(.0028); x.set_source_rgb(.36, .33, .22); x.move_to(*p); x.line_to(p[0] + math.cos(w) * l, p[1] + math.sin(w) * l); x.stroke(); g = random.uniform(g0, g1)
                for j in range(11):
                    q = (p[0] + math.cos(w) * l * (j + 1) / 11, p[1] + math.sin(w) * l * (j + 1) / 11); f = .024 * math.sin(math.pi * (j + 2) / 14)
                    for s_ in (-1, 1): e = (q[0] + math.cos(w + s_ * 1.15) * f, q[1] + math.sin(w + s_ * 1.15) * f); x.set_line_cap(c.LINE_CAP_ROUND); x.set_line_width(.0078); grau(x, g * random.uniform(.9, 1.1), random.uniform(0, .5)); x.move_to(*q); x.line_to(min(.99, max(.01, e[0])), min(.99, max(.01, e[1]))); x.stroke()
def dorn(x):
    # sparriger Busch: mehrere Triebe aus dem Fuss, verzweigt, winzige Blätter und helle Dornen
    bl = []
    def zweig(a, w0, l, d, tiefe):
        p = a; n = 7; w = w0
        for i in range(n):
            w = w0 + .6 * (w - w0) + random.uniform(-.38, .38); q = (p[0] + math.cos(w) * l / n, p[1] + math.sin(w) * l / n)
            if not (.03 < q[0] < .97 and .03 < q[1] < .985): return
            ast(x, p, q, max(.0028, d * (1 - .55 * i / n)), .42)
            for k in range(2): ww = w + random.choice((-1, 1)) * random.uniform(.7, 1.5); x.set_line_width(.0024); x.set_source_rgb(.66, .60, .48); x.move_to(*q); x.line_to(q[0] + math.cos(ww) * .024, q[1] + math.sin(ww) * .024); x.stroke()
            for k in range(2 + (2 - tiefe)): t = random.random(); bl.append(((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t), w + random.uniform(-1.4, 1.4)))
            if tiefe > 0 and i > 0: zweig(q, w + (1 if i % 2 else -1) * random.uniform(.45, .95), l * random.uniform(.36, .50), d * .6, tiefe - 1) if i % 2 or tiefe == 2 else None
            p = q
    for w, l in ((-1.57, .88), (-1.95, .80), (-1.18, .80), (-2.35, .62), (-.78, .62)): zweig((.5 + random.uniform(-.02, .02), .98), w, l, .010, 2)
    for o, w in bl: blatt(x, o, w, random.uniform(.020, .036), random.uniform(.008, .013), random.uniform(.40, .78), 'oval')
F = [laub('eiche', .155, .042, 15, 8), laub('birke', .088, .034, 22, 9, .55), kiefer, fichte, laub('oval', .100, .030, 20, 8), laub('oval', .125, .052, 12, 8), olive, akazie, dorn]
if __name__ == '__main__':
    import cv2
    a = [feld(f, i + 3) for i, f in enumerate(F)]; bild = np.concatenate([np.concatenate(a[:3], 1), np.concatenate(a[3:6], 1), np.concatenate(a[6:], 1)], 0); ziel = os.path.join(os.path.dirname(__file__), '../../godot/data/zweige.bin'); open(ziel, 'wb').write(cv2.imencode('.png', bild[..., [2, 1, 0, 3]], [cv2.IMWRITE_PNG_COMPRESSION, 9])[1].tobytes()); print(bild.shape, os.path.getsize(ziel) // 1000, 'kB')
    v = bild[..., :3] * (bild[..., 3:] / 255.) * np.array([.45, .75, .30]) + 235 * (1 - bild[..., 3:] / 255.); cv2.imwrite('/tmp/zweige.jpg', v[..., ::-1])
