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
    turm42(f); return f

def turm42(f):
    """Gussturm nach dem Foto (Bovington, T10459): breite, fast senkrechte Front mit grossem Blendenausschnitt, gerundete Backen mit Schraubenreihe, hohe geneigte Wände,
    links die flache, weite Kommandantenkuppel mit zweiteiligem Deckel und Scheinwerfer, rechts die eckige Ladeschützenluke"""
    SACK = (0.150, 0.140, 0.100, 1); GURT = (0.075, 0.065, 0.042, 1); t = f.turm; f.meta['turret'] = (.22, 0, 1.49); h = .735; ho, hb = .605, .125; b0 = .505
    # Grundriss: vorn an die Backen anschliessend, zur Mitte breiter, hinten rund
    def riss(a, z):
        o = []
        for q in np.linspace(-math.pi, math.pi, 57)[:-1]:
            c, s = math.cos(q), math.sin(q); x = (.93 if c < 0 else 1.02) * c; y = .875 * math.copysign(abs(s) ** .92, s); o.append((min(x, .52) * (a if c < 0 else 1), y * a if c < .35 else y * (a * .55 + .45 * a)))
        return o
    t.lathe((0, 0, -.05), Z, [(.72, 0), (.72, .07)], 48, DARK); t.lathe((0, 0, -.012), Z, [(.80, 0), (.80, .018), (.76, .02), (0, .02)], 48)
    t.skin([[(x, y, z) for x, y in riss(a, z)] for z, a in ((.012, .955), (.030, .985), (.075, .995), (.30, .945), (.52, .885), (.640, .850), (.690, .825), (.720, .785), (h, .72))], None, True, True, (True, True), sharp=40)
    # Front: ein Rahmen aus Dach- und Bodenlippe und zwei Backen, Seitenriss rund gewölbt
    aus = _rund([(.30, .012), (.66, .012), (.835, .115), (.865, .34), (.835, .60), (.715, h - .004), (.30, h - .004)], .17, 7)
    def ring(y, a, bx=0): return [(.50 + (x - .50) * a + bx if x > .50 else x, y * (1 - .105 * max(0, z) / h) if abs(y) > b0 + .02 else y, .37 + (z - .37) * (1 - (1 - a) * .22)) for x, z in aus]
    for s in (-1, 1):
        t.skin([ring(s * y, a) for y, a in ((b0, .965), (b0 + .012, 1.0), (.62, 1.0), (.675, .97), (.715, .88), (.742, .72), (.756, .48), (.762, .18))], None, True, True, (True, True), sharp=48)
        # Schraubenreihe am hinteren Backenrand, Dachklötze
        yw = lambda z: .792 - .098 * (max(z, .06) / h) ** 1.15; zs = np.linspace(.035, .70, 9); t.skin([[(x, s * (yw(z) + d), z) for x, d in ((.475, -.05), (.475, .012), (.487, .022), (.523, .022), (.535, .012), (.535, -.05))] for z in zs], None, True, True, (True, True), sharp=30)
        for z in (.10, .23, .37, .51, .63): t.bolt((.505, s * (yw(z) + .022), z), V(0, s, .14), .019)
    t.prism(_streifen(aus, z0=ho), -b0 - .004, b0 + .004, None, .006); t.prism(_streifen(aus, z1=hb), -b0 - .004, b0 + .004, None, .006); t.box(.44, .52, -b0, b0, hb - .01, ho + .01, DARK, 0)
    for y in (-.40, 0, .40): t.box(.60, .72, y - .045, y + .045, h - .012, h + .016, None, .008)
    for y in np.linspace(-.42, .42, 5): t.bolt((.80, y, hb - .035), V(1, 0, -.35), .014)
    # Dach: Naht, Ladeschützenluke rechts vorn mit Polster, Winkelspiegel, Lüfter
    R = t.frame((0, 0, h), X, Y); R.box(-.12, .36, .10, .58, -.004, .022, None, .010); R.box(-.09, .33, .13, .55, .020, .036, None, .008); [R.box(x - .035, x + .035, .57, .62, .0, .045, None, .008) for x in (-.02, .26)]; [t.rod(R.at(u, .30, .036), R.at(u, .30, .062), .008, STEEL, 7) for u in (.10, .20)]; t.rod(R.at(.10, .30, .062), R.at(.20, .30, .062), .008, STEEL, 7)
    t.lathe((.42, -.16, h - .01), Z, [(.060, 0), (.060, .055), (.050, .075), (0, .08)], 16); t.lathe((-.52, .20, h - .02), Z, [(.105, 0), (.105, .045), (.090, .065), (0, .07)], 22)
    # Kuppel: flach und weit, oben Ring, Sehblöcke; Deckel aus zwei Hälften liegt auf
    cx, cy, cr, ch = -.20, -.32, .375, .185; t.lathe((cx, cy, h - .09), Z, [(cr * 1.10, 0), (cr * 1.10, .075), (cr * 1.055, .100), (cr, .115), (cr, .09 + ch - .03), (cr * 1.03, .09 + ch - .022), (cr * 1.03, .09 + ch), (cr * .90, .09 + ch + .006), (0, .09 + ch + .006)], 48); t.lukenmass = (cx, cy, h + ch + .010, cr * .84, 'zwei'); f.meta['hatch'] = (cx, cy, h + ch)
    for a in (0, 1.35, -1.35, 2.7): c, s = math.cos(a), math.sin(a); Q = t.frame((cx + c * cr, cy + s * cr, h + .10), (-s, c, 0), Z); Q.n = V(c, s, 0); Q.box(-.085, .085, -.030, .030, -.012, .024, None, .008); Q.box(-.060, .060, -.010, .010, .022, .028, DARK, 0)
    # Scheinwerfer an der Kuppel
    lx, ly, lz = cx - .04, cy - cr - .115, h + .075; t.rod((cx - .02, cy - cr * .95, h + .04), (lx - .02, ly, lz - .02), .020, None, 8); t.lathe((lx - .02, ly, lz), X, [(0, -.075), (.055, -.065), (.092, -.01), (.098, .055), (.098, .080), (.088, .084)], 22); t.lathe((lx - .02, ly, lz), X, [(.088, .070), (.05, .082), (0, .085)], 18, (0.14, 0.15, 0.155, .5)); [t.rod((lx + .064, ly + d, lz - .088), (lx + .064, ly + d, lz + .088), .004, None, 5) for d in (-.03, .03)]
    t.antenne((.02, .66, h - .06), 1.7); t.antenne((-.62, -.02, h - .04), .8)
    # Wände: gegossene Hebeöse mit zwei Bolzen, Pistolenklappe, Persenning mit Gurten hinten links, Nebelbecher rechts, Kasten am Heck
    for s in (-1, 1):
        Q = t.frame((.16, s * .806, .39), X * -s, V(0, -s * .16, .62)); Q.n = norm(V(.05, s, .24)); Q.box(-.075, .075, -.085, -.020, -.02, .022, None, .012); Q.box(-.042, .042, -.030, .085, -.02, .030, None, .018); t.lathe(Q.at(0, .052, .031), Q.n, [(.024, 0), (.024, .002), (0, .002)], 14, DARK); [t.bolt(Q.at(e * .050, -.052, .022), Q.n, .012) for e in (-1, 1)]
    Q = t.frame((-.10, .835, .33), -X, V(0, -.16, .62)); Q.n = norm(V(-.06, 1, .24)); Q.seh(0, 0, .15, .15, .035)
    for (x, y, z), r in (((-.30, -.955, .36), (.23, .115, .150)), ((-.55, -.900, .31), (.20, .150, .165)), ((-.42, -.985, .22), (.21, .110, .120)), ((-.66, -.820, .42), (.17, .140, .120))): t.ball((x, y, z), r, SACK, 22)
    for x, y in ((-.27, -.965), (-.55, -.940)): t.tube([(x, y + .20, .53), (x - .01, y + .02, .505), (x - .02, y - .10, .42), (x - .02, y - .125, .30), (x - .01, y - .095, .17), (x + .01, y + .02, .105), (x + .02, y + .16, .10)], .012, GURT, 7)
    [t.rod((.30 - i * .125, .845, .40), (.42 - i * .125, .955, .565), .043, None, 14) for i in range(2)]; [t.lathe((.42 - i * .125, .955, .565), norm(V(.12, .11, .165)), [(.034, .002), (0, .002)], 12, DARK) for i in range(2)]; t.box(.10, .36, .80, .87, .36, .43, None, .008); kasten(t, -1.20, -.93, -.36, .36, .13, .46)
    # Blende: gegossener Block mit Wulst um das Rohr, rechts davon das Auge des Besa, links das Zielfernrohr; sitzt tief im Ausschnitt
    g = f.rohr; f.meta['gun'] = (.52, 0, .365); g.skin([[(.055 + .135 * math.cos(q) * a, y, .215 * math.sin(q) * (.6 + .4 * a)) for q in np.linspace(-1.85, 1.85, 15)] for y, a in ((-.485, .55), (-.470, .80), (-.44, .92), (.44, .92), (.470, .80), (.485, .55))], None, False, True, (True, True))
    y0 = -.060; g.skin([[(.10 + x, y0 + r * 1.12 * math.cos(q), r * math.sin(q) * (1 - .10 * math.sin(q))) for q in np.linspace(0, 2 * math.pi, 29)[:-1]] for x, r in ((.00, .205), (.05, .198), (.10, .180), (.145, .150), (.185, .118), (.215, .098), (.235, .088))], None, True, True, (True, True), sharp=60)
    g.skin([[(.10 + x, .235 + r * math.cos(q), -.035 + r * .92 * math.sin(q)) for q in np.linspace(0, 2 * math.pi, 23)[:-1]] for x, r in ((0, .125), (.05, .118), (.09, .095), (.115, .064))], None, True, True, (True, True), sharp=60); g.lathe((.212, .235, -.035), X, [(.040, 0), (.040, .012), (.026, .012), (.026, .001), (0, .001)], 16); g.lathe((.175, -.33, .055), X, [(.050, 0), (.050, .030), (.030, .032), (.028, .012), (0, .012)], 16, DARK)
    g.bolts((.196, -.41, -.10), (.196, -.41, .10), 3, X, .015); g.bolts((.196, .41, -.10), (.196, .41, .10), 3, X, .015); [g.bolt((.255, y0 + .125 * math.cos(q), .125 * math.sin(q)), V(1, math.cos(q) * .8, math.sin(q) * .8), .013) for q in (.9, 2.24, 4.04, 5.38)]
    g.lathe((.31, y0, 0), X, [(.060, 0), (.060, .30), (.055, .315), (.045, .32), (.042, .62), (.037, 1.22), (.0395, 1.225), (.0395, 1.30), (.0205, 1.30), (.0205, 1.20), (0, 1.20)], 24); mg(g, (.20, .235, -.035), .26); f.meta['muzzle'] = (1.61, y0, 0)
if __name__ == '__main__':
    import cv2; f = uk_matilda(); f.verschatten(); print(f.schreiben(neun.ORT), f.meta.get('half'), f.meta['luke'] if 'luke' in f.meta else '')

