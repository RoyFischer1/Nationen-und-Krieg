"""Baugruppen, die mehrere Fahrzeuge teilen"""
from netz import *
import neun
X = V(1, 0, 0); Y = V(0, 1, 0); Z = V(0, 0, 1)
def fahrwerk_von(id, neu, paint=None):
    """Räder, Ketten und Federung eines gelieferten Modells für ein verwandtes Fahrzeug übernehmen"""
    a = neun.modell(id); f = Fahrzeug(neu, paint or a.paint); f.parts = a.parts; f.link = a.link; f.loop = a.loop; f.nlink = a.nlink; f.tc = a.tc; f.meta['w'] = a.meta['w']; f.fest = a.fest; f.meta['tracked'] = True; return f, a
def kotfluegel(k, path, y0, y1, d=.014, lippe=.035, loop=None, luft=.075):
    """gefaltetes Kotflügelblech auf beiden Seiten entlang [(x,z)…]; loop hebt das Blech dort an, wo die Kette sonst durchstiesse"""
    if loop is not None:
        lx, lz = loop[:, 0], loop[:, 1]; path = sorted(path); xs = np.unique(np.concatenate([np.arange(path[0][0], path[-1][0], .06), [p[0] for p in path]])); z0 = np.interp(xs, *zip(*path)); need = np.array([max([z for a, z in zip(lx, lz) if abs(a - x) < .05], default=-1) + luft for x in xs]); z1 = np.where((xs > lx.min() + .02) & (xs < lx.max() - .02), np.maximum(z0, need), z0)
        vorn = xs >= lx.max() - .02; z1 = np.where(vorn | (xs <= lx.min() + .02), np.maximum(z0, np.where(z1 > 0, z0, z0)), z1); path = [(xs[0], z1[0])]
        for i in range(1, len(xs) - 1):
            a, b = path[-1], (xs[i + 1], z1[i + 1])
            if abs(z1[i] - (a[1] + (b[1] - a[1]) * (xs[i] - a[0]) / (b[0] - a[0]))) > .004: path.append((xs[i], z1[i]))
        path.append((xs[-1], z1[-1]))
    def eine(q):
        for (xa, za), (xb, zb) in zip(path, path[1:]):
            n = norm(V(-(zb - za), 0, xb - xa)); n = n if n[2] > 0 else -n; a, b = V(xa, 0, za), V(xb, 0, zb); q.hull([p + V(0, y, 0) + n * h for p in (a, b) for y in (y0, y1) for h in (-d, 0)], None)
            if lippe: q.hull([p + V(0, y, 0) + n * h for p in (a, b) for y in (y1 - .012, y1) for h in (-lippe, 0)], None)
            L = np.linalg.norm(b - a)
            for t in np.arange(.35, L - .1, .7): c = a + (b - a) * t / L; u = (b - a) / L; q.hull([c + u * s + V(0, y, 0) + n * h for s in (-.012, .012) for y in (y0 + .02, y1 - .02) for h in (0, .010)], None)
    k.both(eine)
def kuppel(k, x, y, z, r, h, luken=2, schlitze=5):
    """Kommandantenkuppel mit Sehschlitzklappen und zweiteiligem Deckel"""
    k.lathe((x, y, z), Z, [(r * 1.06, -.04), (r * 1.06, h * .30), (r, h * .34), (r, h * .86), (r * .94, h), (r * .80, h), (r * .78, h * .97), (0, h * .97)], 32)
    for i in range(schlitze): a = 2 * math.pi * i / schlitze; F = k.frame((x + math.cos(a) * r, y + math.sin(a) * r, z + h * .60), (-math.sin(a), math.cos(a), 0), Z); F.box(-r * .30, r * .30, -h * .17, h * .17, 0, .035); F.box(-r * .22, r * .22, -.010, .010, .033, .037, DARK, 0)
    k.lathe((x, y, z + h * .93), Z, [(r * .76, 0), (0, 0)], 24, BLACK); k.lukenmass = (float(x), float(y), float(z + h * .955), float(r * .74), 'zwei')
    return z + h
def rohr(k, L, r, r0=None, huelse=.3, rh=None, muend=False, col=None, x0=0):
    """Rohr: Rohrhülse, konischer Lauf, Mündung mit Bohrung"""
    r0 = r0 or r * 1.25; rh = rh or r0 * 1.5; k.lathe((x0, 0, 0), X, [(rh * 1.15, 0), (rh * 1.15, .03), (rh, .05), (rh, huelse), (r0, huelse + .02), (r, L - .09), (r * (1.22 if muend else 1.04), L - .08), (r * (1.22 if muend else 1.04), L), (r * .62, L), (r * .62, L - .10), (0, L - .10)], 20, col)
def mg(k, p, L=.42, r=.022, gier=0):
    """Maschinengewehr als eigenes Teil: Drehpunkt p, Mündung L davor; im Spiel schwenkt, zittert und feuert jedes für sich"""
    q = Kit(k.paint); q.rod((0, 0, 0), X * L * .72, r, DARK, 10); q.rod(X * L * .70, X * L, r * .55, STEEL, 8)
    for i in range(4): q.lathe(X * L * (.18 + .13 * i), X, [(r * 1.10, 0), (r * 1.10, .012)], 10, DARK)
    if not hasattr(k, 'mgs'): k.mgs = []
    k.mgs.append((q, tuple(float(e) for e in p), float(L), float(gier)))
def aufmalen(f, k, x, z, was, gr, seiten=(-1, 1)):
    """Kennzeichen auf beide Seiten, genau auf die äusserste Fläche: 'stern' oder eine Nummer"""
    for s in seiten:
        F = k.frame((x, s * 2.2, z), X * s, Z); F.n = V(0, s, 0);  # im Spiel ist y gespiegelt, darum liest man längs X * s
        F.haft = True; o = np.array(F.o); best = None
        for y in np.arange(1.6, .2, -.15):  # Strahl reicht nur 30 cm weit
            F.o = V(x, s * y, z); g = F.fuss(0, 0)
            if g[0] is not F: best = g[0]; break
        if best is None: continue
        best.haft = False; best.stern(0, 0, gr) if was == 'stern' else best.zahl(0, 0, gr, was)
    return f
DACH = 9  # Kennung statt eines Winkels: Luken-MG, vom Mann in der Luke bedient
def dachmg(k, p, fuss, art='browning'):
    """MG auf dem Dach vor der Luke: Zapfen von fuss bis p, die Waffe schwenkt und feuert als eigenes Teil"""
    p = V(*p); k.lathe((p[0], p[1], fuss), Z, [(.055, -.02), (.055, .012), (.024, .03), (0, .03)], 16); k.rod((p[0], p[1], fuss), p - V(0, 0, .07), .017, STEEL, 10)
    q = Kit(k.paint); G = (.030, .031, .030, .5); [q.box(-.045, .045, s * .036 - .004, s * .036 + .004, -.10, .012, G, .002) for s in (-1, 1)]; q.box(-.03, .03, -.036, .036, -.10, -.088, G, .002)
    if art == 'browning':
        L = .72; q.box(-.27, .11, -.030, .030, -.055, .055, G, .006); q.rod((.10, 0, 0), (.60, 0, 0), .021, G, 12); [q.lathe((.14 + i * .055, 0, 0), X, [(.0235, 0), (.0235, .012)], 12, G) for i in range(8)]; q.rod((.60, 0, 0), (L, 0, 0), .010, STEEL, 8); q.rod((-.27, 0, .01), (-.31, 0, .01), .016, G, 8); q.rod((-.29, 0, .0), (-.31, 0, -.10), .013, WOOD, 8)
        q.box(-.12, .05, -.150, -.045, -.13, .02, (.075, .078, .042, 1), .006); q.box(-.09, .02, -.05, -.028, .0, .035, (.35, .25, .08, 1), .003); q.box(.02, .035, -.006, .006, .055, .10, G, .002)
    elif art == 'breda':
        L = .66; q.box(-.24, .12, -.032, .032, -.045, .050, G, .006); q.lathe((.12, 0, .005), X, [(.028, 0), (.026, .05), (.022, .08), (.019, .46), (.026, .47), (.026, .54), (.010, .54), (0, .50)], 14, G); q.hull([(x, y, z) for x, z in ((-.06, .05), (.02, .05), (-.02, .20), (.06, .19)) for y in (-.017, .017)], G, .005); q.rod((-.24, 0, -.02), (-.28, 0, -.12), .015, WOOD, 8); q.rod((-.24, 0, .02), (-.30, 0, .02), .017, G, 8)
        q.box(-.08, .06, .035, .115, -.10, -.01, None, .006)
    else:
        L = .74; q.box(-.26, .08, -.026, .026, -.035, .040, G, .006); q.rod((.08, 0, 0), (.64, 0, 0), .021, G, 12); [q.lathe((.12 + i * .065, 0, 0), X, [(.0235, 0), (.0235, .02)], 12, G) for i in range(8)]; q.rod((.64, 0, 0), (L, 0, 0), .014, G, 10, .022); q.hull([(x, y, z) for x, z in ((-.25, .03), (-.25, -.03), (-.52, .03), (-.52, -.09)) for y in (-.019, .019)], WOOD, .008); q.rod((-.21, 0, -.03), (-.24, 0, -.12), .013, WOOD, 8); q.lathe((-.05, -.035, -.02), -Y, [(.070, 0), (.075, .01), (.075, .09), (.070, .10), (0, .10)], 18, G)
    q._b = None
    if not hasattr(k, 'mgs'): k.mgs = []
    k.mgs.append((q, tuple(float(e) for e in p), float(L), DACH))
def turmluke_seite(k, F, u, v, w=.46, h=.42, teil=1):
    F.luke(u - w / 2, u + w / 2, v - h / 2, v + h / 2, .022, teil - 1, False); F.seh(u - (w / 4 if teil == 2 else 0), v + h * .12, .20, .09, .03)
    for e in ((-1, 1) if teil == 2 else (1,)): F.box(u + e * .05 - .02, u + e * .05 + .02, v - h * .22, v - h * .16, .02, .05, STEEL)
def platte(pts): return None
def schaekel(k, x, y, z, r=.05): k.box(x - .10, x, y - .02, y + .02, z - .06, z + .06); k.tube([(x, y - .035, z), (x + r, y - .035, z + .01), (x + r * 1.9, y, z), (x + r, y + .035, z - .01), (x, y + .035, z)], .014, STEEL, 7); k.rod((x, y - .05, z), (x, y + .05, z), .016, STEEL, 8)
def kasten(k, x0, x1, y0, y1, z0, z1, paint=None):
    k.box(x0, x1, y0, y1, z0, z1, paint, .010); k.box(x0 - .006, x1 + .006, y0 - .006, y1 + .006, z1 - .035, z1 + .006, paint, .004); s = 1 if (y0 + y1) > 0 else -1; ya = y1 if s > 0 else y0
    for t in (.25, .75): x = x0 + (x1 - x0) * t; k.box(x - .02, x + .02, min(ya, ya + s * .014), max(ya, ya + s * .014), z1 - .085, z1 - .02, STEEL)
def seil(k, pts, r=.012): k.tube(pts, r, STEEL, 6)
def ersatzglieder(k, x0, n, step, y0, y1, z, art='zahn'):
    for i in range(n): k.merge(glied(step, y1 - y0, art), np.diag([1, 1, -1]), (x0 + i * step, (y0 + y1) / 2, z))
def spw_sitz(k, p, w=.42, col=LEATHER): p = V(*p); k.box(p[0] - .2, p[0] + .22, p[1] - w / 2, p[1] + w / 2, p[2] - .10, p[2], col, .03); k.box(p[0] - .27, p[0] - .17, p[1] - w / 2, p[1] + w / 2, p[2], p[2] + .42, col, .03)
def rad4(f, r, w, xs, spur, doppel=(), felge=.60, loch=8, lenk=1, z=None):
    """Radsätze: xs von vorn nach hinten, die ersten 'lenk' Achsen lenken"""
    k = rad_reifen(r, w, f.paint, loch, felge); kd = None
    for i, x in enumerate(xs):
        kk = k; y = spur / 2
        if i in doppel:
            if kd is None: kd = Kit(f.paint); kd.merge(k, None, (0, -w * .55, 0)).merge(k, None, (0, w * .55, 0))
            kk = kd; y -= w * .3
        f.raeder_l(kk, x, z or r, y, r, i < lenk)
def _rl(s, k, x, z, y, r, st):
    for sd in (-1, 1): s.rad(k if sd > 0 else _m(k), (x, sd * y, z), r, sd, st)
from netz import _mir as _m
Fahrzeug.raeder_l = _rl
def halbkette(f, tc, w, wx, r, trieb, leit, teilung=.14, art='polster', versatz=None, rolle='loch', paarweise=True, zaehne=12):
    """Schachtellaufwerk der Zugkraftwagen: Triebrad vorn, überlappende Laufrollen, Leitrad hinten"""
    p = f.paint; f.meta['tracked'] = True; out = laufrolle(r, w * .30, p, False, .86, rolle, 6); inn = laufrolle(r, w * .30, p, False, .86, rolle, 6)
    aussen = Kit(p); aussen.merge(out, None, (0, w * .33, 0)).merge(out, None, (0, -w * .33, 0)); aussen.rod((0, -w * .4, 0), (0, w * .4, 0), r * .16, None, 10); innen = Kit(p); innen.merge(inn, None, (0, w * .0, 0)); innen.rod((0, -w * .3, 0), (0, w * .3, 0), r * .18, None, 10); d = .055
    for i, x in enumerate(wx): f.raeder(aussen if i % 2 == 0 else innen, [x], r + d, tc, r)
    tr = triebrad(trieb[2], w * .92, p, zaehne, 'loch', 6, (-.36, .36)); f.raeder(tr, [trieb[0]], trieb[1], tc, trieb[2]); le = aussen if abs(leit[2] - r) < .02 else laufrolle(leit[2], w * .8, p, True, .9, rolle, 6); f.raeder(le, [leit[0]], leit[1], tc, leit[2])
    f.kette(umlauf([(trieb[0], trieb[1], trieb[2] + .03), (leit[0], leit[1], leit[2] + .035)] + [(x, r + d, r + .035) for x in wx]), tc, w, teilung, art)
    for s in (-1, 1): f.fest.box(min(wx) - .1, trieb[0], s * (tc - w * .62) - .05, s * (tc - w * .62) + .05, r + d - .05, r + d + .16, DARK, .02)
def speichern_alle(liste, vorschau=None, dist=None, yaws=(-.65,), spalten=3, W=900, H=560):
    ims = []; os.makedirs(neun.ORT, exist_ok=True)
    for fn in liste:
        f = fn(); f.verschatten(); n = f.schreiben(neun.ORT); print(f.id, 'Dreiecke', n, 'halb', f.meta.get('half'), 'kB', os.path.getsize(os.path.join(neun.ORT, f.id + '.mdl')) // 1000, flush=True)
        if vorschau:
            for y in yaws: ims.append(f.bild(None, yaw=y, dist=dist or max(6.0, 1.75 * max(abs(q) for q in f.szene()[0][:, 0]) * 2 * .95), W=W, H=H))
    if vorschau:
        import cv2
        while len(ims) % spalten: ims.append(np.full_like(ims[0], 230))
        cv2.imwrite(vorschau, np.concatenate([np.concatenate(ims[i:i + spalten], 1) for i in range(0, len(ims), spalten)], 0))
def main(liste, vs):
    import sys; a = sys.argv[1:]; L = [f for f in liste if not a or f.__name__ in a]; speichern_alle(L, vs, yaws=(-.65,) if len(L) > 5 else (-.65, 2.6), spalten=3 if len(L) > 5 else 2)
