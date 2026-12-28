"""Matilda II nach Foto (Bovington-Fahrzeug): Schürze mit fünf offenen Schlammrutschen, quer gegossene Nase zwischen den Kettenarmen, Turm mit tiefer Blendennische, hohe Kommandantenkuppel"""
from fremd import *
import fremd
def _schnitt(P, a, b, c):
    """Vieleck an der Halbebene a·x + b·z <= c abschneiden"""
    o = []; n = len(P); f = lambda p: a * p[0] + b * p[1] - c
    for i in range(n):
        p, q = P[i], P[(i + 1) % n]; u, v = f(p), f(q)
        if u <= 0: o.append(p)
        if u * v < 0: t = u / (u - v); o.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
    return o
def _streifen(P, x0=None, x1=None, z0=None, z1=None):
    for a, b, c in ((-1, 0, None if x0 is None else -x0), (1, 0, x1), (0, -1, None if z0 is None else -z0), (0, 1, z1)):
        if c is not None: P = _schnitt(P, a, b, c)
    return P
def _rund(P, r=.1, n=5):
    """Ecken eines Vielecks runden"""
    o = []; m = len(P)
    for i in range(m):
        p = V(*P[i]); a = V(*P[i - 1]) - p; b = V(*P[(i + 1) % m]) - p; la, lb = np.linalg.norm(a), np.linalg.norm(b); d = min(r, la * .45, lb * .45); s, e = p + a / la * d, p + b / lb * d
        for t in np.linspace(0, 1, n): o.append(tuple((1 - t) ** 2 * s + 2 * t * (1 - t) * p + t * t * e))
    return o
def uk_matilda():
    U = (0.108, 0.106, 0.062, 1); f = Fahrzeug('uk_matilda', U); tc = 1.095; w = .356; wx = [1.62, 1.28, .86, .52, .10, -.24, -.66, -1.00, -1.42, -1.76]
    lauf(f, tc, w, [(wx, .165, 'scheibe', .86)], (-2.44, .66, .31), (2.36, .66, .30), (), 0, .1, .125, 'platte', 19, 'scheibe', 'scheibe'); f.meta['w'] = w; f.meta['paint'] = list(U[:3]); k = f.rumpf; HELL = shade(U, 1.0); SACK = (0.135, 0.122, 0.082, 1); MATT = (0.115, 0.095, 0.066, 1)
    # Schürze: eine Platte mit fünf Öffnungen, dahinter die schräge Rutsche
    aus = _rund([(2.30, .74), (2.40, .96), (2.26, 1.115), (-2.52, 1.115), (-2.66, .98), (-2.60, .70), (-2.16, .165), (1.84, .165)], .14, 6); zu, zo = .665, .955; oe = [(.86, 1.50), (.30, .76), (-.26, .20), (-.82, -.36), (-1.40, -.94)]; ya, yi = tc + w / 2 + .075, tc + w / 2 + .055
    for s in (-1, 1):
        y0, y1 = sorted((s * yi, s * ya)); teile_ = [_streifen(aus, z1=zu), _streifen(aus, z0=zo)]; r = [2.5] + [q for a, b in oe for q in (b, a)] + [-2.8]
        for i in range(0, len(r), 2): teile_.append(_streifen(aus, x0=r[i + 1], x1=r[i], z0=zu, z1=zo))
        for q in teile_: k.prism(q, y0, y1, None, 0)
        yb = s * (tc - w / 2 - .02)
        for a, b in oe:
            k.sheet((a - .02, s * ya, zu + .005), (b + .02, s * ya, zu + .005), (b + .02, yb, zu + .17), (a - .02, yb, zu + .17), .012, MATT); k.box(a - .02, b + .02, min(yb, yb + s * .01), max(yb, yb + s * .01), zu + .15, zo + .12, DARK, 0)
            for x in (a - .012, b + .012): k.sheet((x, s * yi, zu), (x, s * yi, zo + .06), (x, yb, zo + .12), (x, yb, zu + .1), .012)
            k.box(a - .03, b + .03, min(yb, s * yi), max(yb, s * yi), zo + .01, zo + .02, DARK, 0); S = k.frame((0, s * ya, 0), X * -s, Z); S.n = V(0, s, 0)
            for u0, u1, v0, v1 in ((a - .025, b + .025, zo, zo + .02), (a - .025, b + .025, zu - .02, zu), (a - .025, a, zu, zo), (b, b + .025, zu, zo)): k.box(u0, u1, min(s * ya, s * (ya + .012)), max(s * ya, s * (ya + .012)), v0, v1, None, .004)
        # untere Klappen mit Griff, Bolzenreihen, senkrechte Stösse
        S = k.frame((0, s * ya, 0), X, Z); S.n = V(0, s, 0)
        for i, (a, b) in enumerate(oe): m = (a + b) / 2 + .06 * (i % 2); S.rahmen(m - .17, m + .17, .33, .56, .012, .008); S.box(m - .06, m + .06, .50, .525, 0, .028, None, .004); [k.rod(S.at(m + e * .11, .335, .010), S.at(m + e * .11 + .05, .335, .010), .012, None, 7) for e in (-1, 1)]
        S.bolts((-2.30, 1.06), (2.20, 1.06), 27, .013); S.bolts((-2.05, .285), (1.78, .285), 25, .013); S.bolts((1.66, .36), (1.66, 1.02), 8, .012); S.bolts((1.90, .40), (2.24, .78), 5, .014); S.bolts((-1.62, .36), (-1.62, 1.02), 8, .012)
        for x in (1.16, .04, -1.10): S.box(x - .006, x + .006, .25, zu - .03, 0, .006, DARK, 0)
        # Kettenabdeckung: hinten flach, vorn über dem Leitrad abfallend; Kotflügelkante, Lampenbock und Bügel vorn
        for (xa, za), (xb, zb) in zip([(-2.66, 1.00), (-2.50, 1.115), (1.95, 1.115), (2.30, 1.10)], [(-2.50, 1.115), (1.95, 1.115), (2.30, 1.10), (2.52, 1.01)]): k.sheet((xa, s * .86, za), (xb, s * .86, zb), (xb, s * ya, zb), (xa, s * ya, za), .016)
        for x in (2.00, 2.28): k.rod((x, s * 1.20, 1.10), (x, s * 1.20, 1.24), .013, None, 7); k.rod((x, s * 1.03, 1.10), (x, s * 1.03, 1.24), .013, None, 7)
        k.box(2.08, 2.20, min(s * .93, s * 1.02), max(s * .93, s * 1.02), 1.10, 1.25, None, .01); k.lathe((2.34, s * .845, .90), X, [(0, -.12), (.07, -.10), (.105, -.02), (.105, .05), (.095, .055)], 20); k.lathe((2.34, s * .845, .90), X, [(.095, .05), (.05, .062), (0, .066)], 18, (0.10, 0.11, 0.115, .5))
        # Gerätekästen neben dem Fahrer: schliessen Bug und Kettenarm zusammen
        k.hull([(x, s * y, z) for x, z in ((1.20, 1.30), (1.45, 1.27), (2.18, 1.03), (2.30, .92), (2.30, .70), (1.20, .70)) for y in (.40 if x < 2.2 else .47, .84)], None, .02); G = k.frame((1.82, s * .62, 1.15), V(1, 0, -.33), Y); G.haft = True; G.luke(-.30, .28, -.15, .15, .018, 0, True); G.haft = False
        # Wannenoberteil über der Schürze: geneigte Seitenpanzerung
        k.hull([(x, s * y, z) for x, y, z in ((1.42, .97, 1.10), (1.05, .74, 1.435), (-.98, .74, 1.435), (-1.10, .97, 1.10), (1.42, .60, 1.10), (1.05, .60, 1.435), (-.98, .60, 1.435), (-1.10, .60, 1.10))], None, .012)
        kasten(k, -1.95, -1.30, min(s * .90, s * 1.26), max(s * .90, s * 1.26), 1.13, 1.33) if s > 0 else (k.box(-1.70, -.62, -1.27, -.90, 1.12, 1.20, None, .02), k.skin([[(x, -1.085 + .185 * math.cos(a), 1.20 + .115 * math.sin(a)) for a in np.linspace(0, math.pi, 9)] for x in (-1.70, -.62)], SACK, False, True, (True, True)), [k.box(x - .02, x + .02, -1.28, -.89, 1.195, 1.325, LEATHER, .003) for x in (-1.45, -.88)])
        k.topf((-1.55, s * .80, 1.36), (-2.50, s * .80, 1.22), .075); k.rod((-2.50, s * .80, 1.22), (-2.68, s * .80, 1.10), .045, RUST, 10)
    # Gussnase: quer liegende Walze, Stösse, Schleppösen, Schraubenreihe
    prof = [(2.20, .30), (2.42, .33), (2.56, .43), (2.62, .55), (2.60, .67), (2.52, .765), (2.36, .82), (1.30, 1.13), (-1.0, 1.13), (-1.0, .30)]; guss(k, prof, .72, .62, .11, (.90, .965, .99))
    for y in (-.36, .36): k.skin([[(x * 1.0005 + .004 * math.cos(q), y + e, z + .004) for x, z, q in ((2.50, .385, 0), (2.60, .47, 0), (2.625, .55, 0), (2.605, .68, 0), (2.52, .775, 0), (2.30, .845, 0))] for e in (-.012, .012)], shade(U, .55), False)
    for y in (-.55, .55): schaekel(k, 2.66, y, .52, .045)
    for y in np.linspace(-.60, .60, 7): k.bolt((2.33, y, .838), V(.28, 0, 1), .016)
    k.box(1.86, 2.02, -.13, .13, .965, .990, None, .008)
    # Fahrerhaube mit Sehklappe, Luke darüber, Winkelspiegel
    k.hull([(x, y, z) for x, z in ((1.60, 1.03), (1.52, 1.33), (1.42, 1.44), (.90, 1.46), (.90, 1.03)) for y in (-.30, .30)] , None, .035); F = k.frame((1.565, 0, 1.19), Y, V(-.08, 0, .30)); F.n = norm(V(.30, 0, .08)); F.seh(0, .02, .36, .15, .05); F.bolts((-.26, -.09), (.26, -.09), 6, .013); k.lathe((1.18, 0, 1.455), Z, [(.24, 0), (.24, .025), (.21, .04), (0, .045)], 26); k.box(1.28, 1.38, -.05, .05, 1.45, 1.53, None, .01)
    k.box(-1.0, 1.05, -.66, .66, 1.10, 1.45, None, .015); k.lathe((.22, 0, 1.44), Z, [(.80, 0), (.80, .045), (.74, .05), (0, .05)], 48)
    # Motordeck mit Lüftergittern, Klappen, Heck
    k.hull([(x, y, z) for x, z, b in ((-.96, 1.41, .80), (-2.30, 1.27, .74), (-2.58, 1.12, .74), (-2.70, .80, .70), (-2.52, .42, .70), (-.96, .42, .80)) for y in (-b, b)], None, .02); D = k.frame((-1.60, 0, 1.352), V(1, 0, .1045), Y); D.n = norm(V(-.1045, 0, 1)); D.haft = True; D.gitter(-.66, -.14, -.60, -.04, 9, .045); D.gitter(-.66, -.14, .04, .60, 9, .045); D.luke(-.06, .52, -.60, -.02, .022); D.luke(-.06, .52, .02, .60, .022); D.haft = False
    H = k.frame((-2.655, 0, .92), Y, Z); H.n = V(-1, 0, 0)
    for y in (-.42, .42): schaekel(k, -2.70, y, .62, .05)
    k.box(-2.80, -2.60, -.09, .09, .50, .60, None, .015); f.meta['hook'] = [-2.80, .56]
    # Turm: unten rund, vorn eben für die Blende, Wände geneigt, Dachkante gerundet
    t = f.turm; f.meta['turret'] = (.22, 0, 1.49); h = .60; pl_ = []
    for q in np.linspace(0, 2 * math.pi, 49)[:-1]:
        c, s = math.cos(q), math.sin(q); r = .86 if c > 0 else .86 + .16 * (-c) ** 1.5; x, y = r * c, .84 * s; pl_.append((min(x, .62), y))
    t.lathe((0, 0, -.045), Z, [(.73, 0), (.73, .06)], 44, DARK); t.skin([[(x * a if x > 0 or a > .97 else x * (a + .02), y * a, z) for x, y in pl_] for z, a in ((.0, .97), (.03, 1.0), (.42, .885), (.53, .845), (.575, .80), (.597, .73), (.60, .60))], None, True, True, (True, True), sharp=33)
    # Nische der Blende: zwei gewölbte Backen, Dach- und Bodenlippe
    bogen = [(.40, .055)] + [(.62 + .255 * math.cos(a) * (1.0 if math.cos(a) > 0 else .3), .30 + .245 * math.sin(a)) for a in np.linspace(-1.5, 1.5, 13)] + [(.40, .545)]
    for s in (-1, 1): t.prism(bogen, min(s * .47, s * .60), max(s * .47, s * .60), None, .012); t.bolts((.70, s * .604, .12), (.70, s * .604, .48), 4, V(0, s, 0), .014)
    t.hull([(x, y, z) for x, z in ((.40, .50), (.40, .60), (.62, .585), (.80, .50), (.78, .475)) for y in (-.47, .47)], None, .01); t.hull([(x, y, z) for x, z in ((.40, .03), (.40, .10), (.80, .10), (.76, .03)) for y in (-.47, .47)], None, .01); t.box(.40, .63, -.47, .47, .10, .50, DARK, 0)
    # Dach: Ladeschützenluke rechts, hohe Kuppel links mit zweiteiligem Deckel, Suchscheinwerfer, Winkelspiegel, Antennen
    R = t.frame((0, 0, h), X, Y); R.luke(-.34, .10, .10, .50, .022); t.lathe((.30, .22, h - .01), Z, [(.06, 0), (.06, .06), (.05, .08), (0, .085)], 14); cx, cy, cr, ch = -.22, -.27, .285, .29; t.lathe((cx, cy, h - .06), Z, [(cr * 1.10, 0), (cr * 1.10, .09), (cr * 1.02, .11), (cr, ch), (cr * .985, ch + .045), (cr * .88, ch + .06), (0, ch + .06)], 36); t.lukenmass = (cx, cy, h + ch + .004, cr * .86, 'zwei')
    for a in (0, 2.1, -2.1): c, s = math.cos(a), math.sin(a); Q = t.frame((cx + c * cr, cy + s * cr, h + .15), (-s, c, 0), Z); Q.n = V(c, s, 0); Q.box(-.09, .09, -.035, .035, -.01, .03); Q.box(-.065, .065, -.012, .012, .028, .034, DARK, 0)
    f.meta['hatch'] = (cx, cy, h + ch); t.rod((cx + .20, cy - .27, h + .10), (cx + .20, cy - .36, h + .13), .016, None, 8); t.lathe((cx + .16, cy - .38, h + .15), X, [(0, 0), (.06, .01), (.085, .07), (.085, .12), (.078, .125)], 18); t.lathe((cx + .16, cy - .38, h + .15), X, [(.078, .118), (.04, .128), (0, .13)], 16, (0.10, 0.11, 0.115, .5))
    t.antenne((-.72, .30, h - .06), 1.9); t.antenne((-.80, .05, h - .06), .9)
    # Turmseiten: Pistolenklappe, Säcke links hinten, Nebelbecher rechts, Kasten am Heck
    for s in (-1, 1): Q = t.frame((.18, s * .80, .26), X * -s, V(0, -s * .13, .45)); Q.n = norm(V(.12, s, .22)); Q.haft = True; Q.seh(0, 0, .15, .15, .04); Q.haft = False; [t.bolt((.34 - i * .30, s * (.835 - .014 * i * (i > 1)), .05), V(0, s, .1), .015) for i in range(4)]
    for x, y, z, a, b, c in ((-.34, -.93, .22, .20, .11, .13), (-.56, -.86, .20, .17, .12, .14), (-.42, -.88, .40, .21, .10, .10), (-.74, -.72, .24, .15, .13, .15)): t.ball((x, y, z), (a, b, c), SACK, 16)
    t.tube([(-.10, -.84, .34), (-.30, -.99, .30), (-.62, -.98, .28), (-.86, -.66, .30)], .010, LEATHER, 6); [t.rod((.22 - i * .13, .84, .30), (.34 - i * .13, .93, .47), .042, None, 12) for i in range(2)]; t.box(.02, .30, .80, .86, .27, .33, None, .006); kasten(t, -1.16, -.94, -.34, .34, .10, .40)
    # Blende: Walze mit dickem Wulst um das Rohr, Besa daneben, Zielfernrohr
    g = f.rohr; f.meta['gun'] = (.58, 0, .30); g.skin([[(.10 + .17 * math.cos(q), y, .185 * math.sin(q)) for q in np.linspace(-1.75, 1.75, 13)] for y in (-.455, .455)], None, False, True, (True, True)); g.lathe((.18, -.03, 0), X, [(.165, 0), (.165, .06), (.150, .10), (.115, .20), (.085, .27), (.070, .29), (0, .29)], 26); g.both(lambda q: None) if False else None
    g.bolts((.262, .30, -.09), (.262, .30, .09), 3, X, .014); g.bolts((.262, -.32, -.09), (.262, -.32, .09), 3, X, .014); g.lathe((.22, .20, .02), X, [(.062, 0), (.062, .10), (.045, .12), (0, .12)], 16); g.lathe((.24, -.24, .05), X, [(.035, 0), (.035, .05), (.024, .05), (0, .02)], 12, DARK)
    g.lathe((.40, -.03, 0), X, [(.052, 0), (.050, .22), (.042, .25), (.036, 1.18), (.039, 1.185), (.039, 1.24), (.022, 1.24), (.022, 1.14), (0, 1.14)], 18); mg(g, (.24, .20, .02), .30); f.meta['muzzle'] = (1.64, -.03, 0); return f
if __name__ == '__main__':
    import cv2; f = uk_matilda(); f.verschatten(); print(f.schreiben(neun.ORT), f.meta.get('half'), f.meta['luke'] if 'luke' in f.meta else '')
    q = cv2.resize(cv2.imread('/mnt/user-data/uploads/b51eb9f0-image.png'), (960, 640)); im = [f.bild(None, yaw=y, pitch=p, dist=8.3, W=960, H=640, fov=30) for y, p in ((-.62, .10), (-.62, .4), (2.55, .35), (.0, .1), (-1.57, .1))]; cv2.imwrite('/tmp/mat.jpg', np.concatenate([np.concatenate([q[:, ::-1], *im[:2]], 1), np.concatenate(im[2:], 1)], 0))
