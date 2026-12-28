"""Italienische Lastwagen mit Geschütz (Autocannoni) 1941: 90/53 auf Lancia 3Ro, 20/65 Breda auf SPA 38R, 65/17 auf erbeutetem Morris CS8"""
from italien import *
from italien import _rund, neu, neun, cv2
MESS = (0.33, 0.215, 0.070, .5); GESCH = (0.050, 0.052, 0.040, .5); KISTE = (0.105, 0.098, 0.055, 1); KANIST = (0.115, 0.100, 0.060, 1); GLAS = (0.080, 0.098, 0.100, .5); SITZ = (0.082, 0.056, 0.036, 1); BRETT = (0.140, 0.108, 0.066); LICHT = (0.20, 0.02, 0.015, .5)
KEINE_SCHEIBE = False
def bogen(b, z0, z1, r=.12, n=6, w=.0): return _rund([(-b, z0), (b, z0), (b - w, z1), (-b + w, z1)], r, n)
def ring(x, P): return [(x, y, z) for y, z in P]
def rohrring(k, c, ax, R, r, col, n=26): """Reifen aus Rundstahl (Lenkrad, Handrad)"""; ax = norm(V(*ax)); a = norm(np.cross(ax, V(0, 0, 1) if abs(ax[2]) < .9 else V(1, 0, 0))); b = np.cross(ax, a); k.tube([V(*c) + R * (a * math.cos(t) + b * math.sin(t)) for t in np.linspace(0, 6.2832, n + 1)[:-1]], r, col, 6, True); return a, b
def handrad(k, c, ax, R, col=STEEL):
    a, b = rohrring(k, c, ax, R, .011, col, 22); [k.rod(V(*c), V(*c) + R * (a * math.cos(t) + b * math.sin(t)), .007, col, 5) for t in (0, 2.094, 4.189)]; k.lathe(V(*c) - norm(V(*ax)) * .02, norm(V(*ax)), [(.028, 0), (.028, .04), (0, .045)], 10, col); g = V(*c) + R * a * .96; k.rod(g, g + norm(V(*ax)) * .07, .013, WOOD, 7)
def kotfluegel(k, x, r, y0, y1, a0, a1, lauf=None, n=16, hoch=.10):
    """gewölbter Kotflügel mit umgelegtem Rand, läuft auf Wunsch ins Trittbrett aus"""
    R = r + hoch; P = [(x + R * math.cos(a), r + .03 + R * math.sin(a), math.cos(a), math.sin(a)) for a in np.radians(np.linspace(a0, a1, n))]
    if lauf:
        xe, ze = lauf; px, pz, nx, nz = P[-1]
        for t in np.linspace(.2, 1, 5): e = t * t * (3 - 2 * t); m = norm(V(nx * (1 - e), 0, nz * (1 - e) + e)); P.append((px + (xe - px) * t, pz + (ze - pz) * (1 - (1 - t) ** 1.8), m[0], m[2]))
    w = y1 - y0; q = [(0, -.035), (.02, 0), (w * .3, .030), (w * .62, .034), (w - .06, .014), (w - .012, -.022), (w, -.060)]; q = q + [(a, h - .013) for a, h in reversed(q)]
    for s in (-1, 1): rs = [[(px + nx * h, s * (y0 + a), pz + nz * h) for a, h in q] for px, pz, nx, nz in P]; k.skin(rs, None, True, True, (True, True))
def kanister(k, x, y, z, quer_=False, col=KANIST):
    a, b = (.17, .085) if not quer_ else (.085, .17); k.box(x - a, x + a, y - b, y + b, z, z + .43, col, .030); F = k.frame((x, y - b - .001, z + .20), X, Z) if not quer_ else k.frame((x - a - .001, y, z + .20), Y, Z); F.n = V(0, -1, 0) if not quer_ else V(-1, 0, 0)
    for s in (-1, 1): F.k.rod(F.at(-.11, -.13 * s), F.at(.11, .13 * s), .010, col, 6)
    for d in (-.03, 0, .03): (k.rod((x - .07, y + d, z + .47), (x + .07, y + d, z + .47), .008, col, 6) if not quer_ else k.rod((x + d, y - .07, z + .47), (x + d, y + .07, z + .47), .008, col, 6))
    k.lathe((x + (.12 if not quer_ else 0), y + (.12 if quer_ else 0), z + .42), Z, [(.03, 0), (.03, .045), (0, .05)], 10, col)
def granate(k, p, ax, L, r, spitze=GESCH):
    """Patrone: Messinghülse mit Geschoss"""
    k.lathe(p, ax, [(0, 0), (r * 1.06, 0), (r * 1.06, .010), (r, .014), (r * .97, L * .56), (r * .70, L * .62)], 14, MESS); k.lathe(V(*p) + norm(V(*ax)) * L * .61, ax, [(r * .70, 0), (r * .68, L * .16), (r * .42, L * .31), (0, L * .39)], 14, spitze)
def muni(k, x0, x1, y0, y1, z, r, L, reihen, spalten):
    """offener Kasten mit stehenden Patronen"""
    h = L * .52; [k.box(a, b, c, d, z, z + h, KISTE, .006) for a, b, c, d in ((x0, x1, y0, y0 + .022), (x0, x1, y1 - .022, y1), (x0, x0 + .022, y0, y1), (x1 - .022, x1, y0, y1))]; k.box(x0, x1, y0, y1, z, z + .02, KISTE, .003); [k.box(x0 - .004, x1 + .004, y - .006, y + .028, z + h - .04, z + h + .004, KISTE, .003) for y in (y0, y1 - .022)]
    for i in range(reihen):
        for j in range(spalten): granate(k, (x0 + (i + .5) * (x1 - x0) / reihen, y0 + (j + .5) * (y1 - y0) / spalten, z + .02), Z, L, r)
def kiste(k, x0, x1, y0, y1, z0, z1, col=KISTE):
    """Munitionskiste aus Holz: Leisten, Beschläge, Tragseile"""
    k.box(x0, x1, y0, y1, z0, z1, col, .008); [k.box(x - .022, x + .022, y0 - .012, y1 + .012, z0, z1 + .012, col, .004) for x in (x0 + .09, x1 - .09)]; k.box(x0 - .004, x1 + .004, y0 - .004, y1 + .004, z1 - .050, z1 - .044, BLACK, 0)
    for x, s in ((x0, -1), (x1, 1)): ym = (y0 + y1) / 2; k.tube([(x, ym - .09, z1 - .10), (x + s * .03, ym - .05, z1 - .15), (x + s * .03, ym + .05, z1 - .15), (x, ym + .09, z1 - .10)], .010, (0.16, .13, .08, 1), 6)
    for y, s in ((y0, -1), (y1, 1)): k.box((x0 + x1) / 2 - .02, (x0 + x1) / 2 + .02, min(y, y + s * .012), max(y, y + s * .012), z1 - .09, z1 - .01, STEEL, .002)
def rolle(k, x, y0, y1, z, r, col=PLANE):
    """gerollte Plane mit Riemen"""
    n = 26; ys = np.linspace(y0, y1, n); rs = []
    for i, y in enumerate(ys): e = 1 - .16 * max(0, 1 - min(i, n - 1 - i) / 2.0) + .035 * math.sin(i * 1.9); rs.append([(x + r * e * (1 + .05 * math.sin(3 * a + i * .7)) * math.cos(a), y, z + r * e * (.90 + .05 * math.cos(2 * a + i)) * math.sin(a)) for a in np.linspace(0, 6.2832, 17)[:-1]])
    k.skin(rs, col, True, True, (True, True)); [k.lathe((x, y - .018, z), Y, [(r * 1.0, 0), (r * 1.05, .004), (r * 1.05, .032), (r * 1.0, .036)], 16, SITZ) for y in np.linspace(y0 + (y1 - y0) * .18, y1 - (y1 - y0) * .18, 3)]
def polster(k, x, y, z, w, tief=.42, h=.42):
    """Sitz mit gesteppten Bahnen"""
    m = max(3, int(w / .11)); [k.box(x - tief / 2, x + tief / 2, y - w / 2 + i * w / m + .003, y - w / 2 + (i + 1) * w / m - .003, z - .10, z, SITZ, .026) for i in range(m)]; [k.hull([V(x - tief / 2 - .05 - .10 * (q - z) / h * 1 + d, yy, q) for d in (0, .075) for yy in (y - w / 2 + i * w / m + .003, y - w / 2 + (i + 1) * w / m - .003) for q in (z - .02, z + h)], SITZ, .024) for i in range(m)]
def wagen(id, m):
    """Fahrgestell, Haube und offenes Fahrerhaus; m = Masse"""
    f = neu(id); f.meta['tracked'] = False; k = f.rumpf; r, w, xs, spur, felge, loch = m['rad']; rad4(f, r, w, xs, spur, (1,), felge, loch); xv, xhi = xs; zr = m['zr']; rahmen(f, k, m['hinten'], m['xr'] + .02, zr, m['rb']); achse(k, xv, r, spur / 2 - .15); achse(k, xhi, r, spur / 2 - .25)
    k.rod((xv - .3, 0, zr - .12), (xhi, 0, r + .02), .038, DARK, 10); k.lathe((xhi, -.02, r), X, [(.05, -.24), (.17, -.12), (.20, 0), (.17, .12), (.05, .20)], 18, DARK)
    xr, xc, zb = m['xr'], m['xc'], m['zb']; (b0, h0), (b1, h1), B = m['front'], m['stirn'], m['B']; xi = xc - .20
    # Haube: gerundeter Querschnitt, geht weich in die Stirnwand über
    st = [(xr, b0, h0, .13), (xr - (xr - xc) * .5, (b0 + b1) / 2, (h0 + h1) / 2, .14), (xc, b1, h1, .15)]; k.skin([ring(x, bogen(b, zb, z, q)) for x, b, z, q in st], None, True, True, (True, True))
    k.skin([ring(x, bogen(b, z0, z, .16)) for x, b, z0, z in ((xc - .002, b1 + .012, zb - .01, h1 + .010), (xc - .09, b1 + (B - b1) * .45, zb - .02, h1 + .035), (xi, B - .015, zb - .03, h1 + .045), (xi - .05, B, zb - .04, h1 + .045))], None, True, True, (True, True))
    k.box(xc, xr, -.012, .012, h0 - .02, h0 - .02, None, 0) if False else k.rod((xr, 0, h0 + .004), (xc, 0, h1 + .004), .011, None, 6)
    for s in (-1, 1):
        a = V(xr, s * b0, 0); b = V(xc, s * b1, 0); u = norm(a - b); zm = zb + (h0 - zb) * .42; F = quer(k.frame((a + b) / 2 + V(0, s * .003, zm), u, Z), s); l2 = np.linalg.norm(a - b) / 2; n = m['schlitze']
        for i in range(n): c = -l2 * .70 + (i + .5) * l2 * 1.4 / n; F.k.hull([F.at(c + p, q, h) for q in (-.17, .13) for p, h in ((-.024, 0), (.024, 0), (-.018, .022), (-.012, .022))], None, .003); F.box(c - .016, c - .011, -.165, .125, .001, .006, BLACK, 0)
        F.box(-l2 * .92, l2 * .92, .235, .243, 0, .007, None, .002); [F.box(c - .012, c + .012, -.27, -.17, .0, .016, STEEL, .003) for c in (-l2 * .82, l2 * .82)]; [F.box(c - .05, c + .05, .27, .285, .0, .02, STEEL, .004) for c in (0,)]
    # Kühler mit Verkleidung, Lamellen, Verschluss
    P = bogen(b0 + .035, zb - .06, h0 + .035, .15, 7); c0 = V(0, (zb - .06 + h0 + .035) / 2); inn = [(y * .86, c0[1] + (z - c0[1]) * .87) for y, z in P]; k.skin([ring(xr - .01, P), ring(xr + .07, P), ring(xr + .095, [(y * .97, c0[1] + (z - c0[1]) * .975) for y, z in P]), ring(xr + .092, inn), ring(xr + .03, inn)], None, True, True)
    k.skin([ring(xr + .030, inn), ring(xr + .036, inn)], BLACK, True, False, (True, True)); ys = np.linspace(-(b0 + .03) * .84, (b0 + .03) * .84, 19); lo, hi = min(z for _, z in inn), max(z for _, z in inn)
    for y in ys: e = max(0, abs(y) - (b0 + .035 - .15) * .86) / .15; dz = .13 * (1 - math.sqrt(max(0, 1 - min(1, e) ** 2))); k.box(xr + .034, xr + .066, y - .005, y + .005, lo + dz, hi - dz, GRAU_, 0)
    [k.box(xr + .05, xr + .072, -(b0 + .03) * .85, (b0 + .03) * .85, z - .006, z + .006, GRAU_, 0) for z in (lo + (hi - lo) * .33, lo + (hi - lo) * .67)]; k.lathe((xr + .03, 0, h0 + .03), Z, [(.050, 0), (.050, .03), (.040, .05), (.022, .062), (0, .064)], 14, STEEL); k.rod((xr + .05, 0, lo - .10), (xr + .16, 0, lo - .10), .016, STEEL, 8)
    # Stossstange, Haken, Scheinwerfer auf Stützen, Hupe
    zs = m['zs']; k.skin([[(xs_ + dx, y, zs + dz) for dx, dz in ((0, -.07), (.035, -.07), (.05, -.05), (.05, .05), (.035, .07), (0, .07))] for y, xs_ in ((-B - .06, xr + .16), (-B * .72, xr + .235), (0, xr + .25), (B * .72, xr + .235), (B + .06, xr + .16))], None, True, True, (True, True))
    for s in (-1, 1):
        k.box(xr - .1, xr + .26, s * m['rb'] - .03, s * m['rb'] + .03, zs - .03, zs + .04, DARK, .005); k.tube([(xr + .27, s * m['rb'], zs - .02), (xr + .33, s * m['rb'], zs - .03), (xr + .35, s * m['rb'], zs + .03), (xr + .30, s * m['rb'], zs + .06)], .014, STEEL, 7); yl, zl = m['lampe']; k.rod((xr - .12, s * (b0 + .02), zl - .12), (xr - .10, s * yl, zl - .10), .016, DARK, 7)
        k.lathe((xr - .20, s * yl, zl), X, [(0, 0), (.055, .01), (.095, .06), (.112, .13), (.118, .135), (.118, .16), (.108, .165)], 22, None); k.lathe((xr - .036, s * yl, zl), X, [(.108, 0), (.09, .012), (.05, .022), (0, .025)], 18, LAMP); k.box(xr - .16, xr - .01, s * yl - .004, s * yl + .004, zl + .108, zl + .122, None, .002)
        zt = m['tritt']; xe = m['kab'] + .04; k.box(xe - .02, xv - r - .26, min(s * (B - .10), s * (B + .20)), max(s * (B - .10), s * (B + .20)), zt - .028, zt, None, .008); [k.box(x, x + .012, min(s * (B - .06), s * (B + .17)), max(s * (B - .06), s * (B + .17)), zt, zt + .006, DARK, 0) for x in np.arange(xe + .05, xv - r - .32, .07)]
    kotfluegel(k, xv, r, spur / 2 - .16, B + .20, 6, 158, (xv - r - .30, m['tritt'] - .005))
    # Fahrerhaus: niedrige Wanne mit geschwungenem Türausschnitt
    xk = m['kab']; zu, zo = m['zb'] - .06, h1 + .045; zd = zo - .30; prof = [(xk, zu), (xi, zu), (xi, zo)] + [(xi - .10 - .62 * m['tuer'] * t, zo - (zo - zd) * (math.sin(math.pi * min(1, t * 1.6) / 2) ** 2)) for t in np.linspace(0, .62, 7)]; xa = prof[-1][0]; prof += [(xa + (xk + .10 - xa) * t, zd + (zo - .04 - zd) * (t * t * (3 - 2 * t))) for t in np.linspace(.25, 1, 7)] + [(xk, zo - .04)]
    for s in (-1, 1):
        k.prism(prof, min(s * (B - .028), s * B), max(s * (B - .028), s * B), None, .004); k.tube([(x, s * (B - .014), z + .004) for x, z in prof[2:]], .018, None, 8); S = quer(k.frame(((xi + xk) / 2, s * (B + .001), (zu + zd) / 2), X, Z), s); q = (xi - xk) / 2 - .10; S.rahmen(-q, q * .82, -(zd - zu) / 2 + .04, (zd - zu) / 2 - .03, .008, .006); S.box(-q + .06, -q + .20, .04, .062, .012, .030, STEEL, .005); [S.box(q * .82 - .02, q * .82 + .05, z - .02, z + .02, 0, .02, STEEL, .004) for z in (-.14, .12)]
    k.hull([(x, y, z) for x, z in ((xk, zu), (xk + .03, zu), (xk + .03, zo - .04), (xk, zo - .04)) for y in (-B + .02, B - .02)], None, .004); k.tube([(xk + .015, y, zo - .036) for y in (-B + .02, 0, B - .02)], .018, None, 8); k.box(xk, xi, -B + .02, B - .02, zu, zu + .03, DARK, .004)
    k.box(xi - .10, xi - .055, -B + .04, B - .04, zo - .26, zo - .03, (0.09, .08, .05, 1), .012); [k.lathe((xi - .10, y, zo - .14), -X, [(.042, 0), (.042, .012), (.034, .014), (0, .014)], 14, BLACK) for y in (.18, .29, -.05)]
    zs_ = zu + .40; [polster(k, xk + .36, y, zs_, B * .84) for y in (-B * .47, B * .47)]; yl = B * .47; ax = V(-.80, 0, .60); c = V(xi - .36, yl, zs_ + .31); rohrring(k, c, ax, .20, .013, DARK); a_, b_ = norm(np.cross(ax, Z)), None; b_ = norm(np.cross(ax, a_)); [k.rod(c, c + .195 * (a_ * math.cos(t) + b_ * math.sin(t)), .008, STEEL, 5) for t in (.5, 2.6, 4.7)]; k.rod(c, (xi - .02, yl, zu + .10), .018, DARK, 8); [k.rod((xi - .42, y, zu), (xi - .50, y, zu + .42), .011, STEEL, 6) for y in (.04, -.04)]; [k.ball((xi - .50, y, zu + .43), .022, BLACK, 8) for y in (.04, -.04)]
    # Windschutzscheibe nach vorn auf die Haube geklappt, wie in der Wüste üblich
    if not KEINE_SCHEIBE:
        W = k.frame((xi + .015, 0, zo + .02), Y, norm(V(xc + .32 - xi, 0, .055))); W.n = W.n if W.n[2] > 0 else -W.n
        for s in (-1, 1): e = B * .47; W.box(s * e - e + .035, s * e + e - .035, .035, .40, .004, .010, GLAS, 0); W.rahmen(s * e - e + .012, s * e + e - .012, .010, .425, .026, .020); W.box(s * (2 * e - .06) - .02, s * (2 * e - .06) + .02, -.03, .03, -.02, .028, STEEL, .004)
        [k.rod((xi + .01, s * (B - .03), zo - .02), (xi + .01, s * (B - .03), zo + .10), .014, STEEL, 7) for s in (-1, 1)]; k.lathe((xi - .02, -B - .10, zo + .16), V(-1, 0, 0), [(.0, 0), (.07, .004), (.075, .012), (.068, .016), (0, .016)], 16, GLAS); k.rod((xi - .01, -B + .01, zo - .02), (xi - .01, -B - .10, zo + .16), .008, STEEL, 6)
    f.meta['open'] = True; f.meta['seats'] = [[xk + .38, yl, zs_ + .02]]; f.meta['beifahrer'] = [xk + .38, -yl, zs_ + .02]; k.rod((xhi + .7, m['rb'] + .12, zr - .16), (m['hinten'] + .1, m['rb'] + .12, zr - .16), .030, RUST, 9); k.lathe((xhi + 1.5, m['rb'] + .12, zr - .16), -X, [(.03, 0), (.085, .04), (.085, .55), (.03, .60)], 16, RUST)
    return f, k
GRAU_ = (0.115, 0.105, 0.070, 1)
def heck(k, x, z, b):
    """Rücklicht, Nummernschild, Anhängerkupplung"""
    k.box(x - .03, x, -b + .06, -b + .20, z - .26, z - .14, None, .006); k.lathe((x - .03, -b + .13, z - .20), -X, [(.038, 0), (.038, .02), (0, .026)], 12, LICHT); k.box(x - .022, x - .004, b - .56, b - .14, z - .30, z - .17, (0.52, .51, .46, 1), .003); k.box(x - .026, x - .02, b - .53, b - .42, z - .27, z - .20, (0.36, .03, .02, 1), 0); [k.box(x - .026, x - .02, b - .385 + i * .052, b - .355 + i * .052, z - .27, z - .20, BLACK, 0) for i in range(4)]
def spa(id, wueste=False):
    f, k = wagen(id, dict(rad=(.44, .20, (1.72, -1.42), 1.62, .60, 6), zr=.72, rb=.38, hinten=-2.62, xr=2.18, xc=1.14, zb=.80, front=(.33, 1.36), stirn=(.47, 1.44), B=.80, schlitze=12, zs=.62, lampe=(.58, 1.10), tritt=.54, kab=.10, tuer=.55)); z = 1.04; x0, x1, b = -2.72, .02, .98
    # Pritsche aus Brettern, Rahmen aus Winkeleisen, heruntergeklappte Bordwände
    n = 11
    for i in range(n): y0 = -b + i * 2 * b / n; t = .86 + .28 * ((i * 37 % 11) / 10); k.box(x0, x1, y0 + .004, y0 + 2 * b / n - .004, z - .05 - .004 * (i % 3), z - .003 * (i * 7 % 3), tuple(c * t for c in BRETT) + (1,), .005)
    [k.box(x - .045, x + .045, -b + .04, b - .04, z - .17, z - .05, DARK, .006) for x in (-2.5, -1.85, -1.2, -.55, -.08)]; k.box(x1 - .02, x1 + .02, -b, b, z - .06, z + .44, None, .008); [k.box(x1 + .018, x1 + .034, y - .02, y + .02, z - .06, z + .44, None, .004) for y in (-.7, -.24, .24, .7)]
    for s in (-1, 1):
        k.box(x0, x1, min(s * b, s * (b + .035)), max(s * b, s * (b + .035)), z - .075, z + .006, None, .005)
        for i in range(3): t = .88 + .12 * i; k.box(x0 + .02, x1 - .06, min(s * (b + .036), s * (b + .062)), max(s * (b + .036), s * (b + .062)), z - .10 - .125 * i - .115, z - .10 - .125 * i, tuple(c * t for c in BRETT) + (1,), .005)
        for x in (-2.45, -1.75, -1.05, -.30): k.box(x - .026, x + .026, min(s * (b + .058), s * (b + .072)), max(s * (b + .058), s * (b + .072)), z - .47, z - .03, STEEL, .003); k.rod((x - .05, s * (b + .05), z - .05), (x + .05, s * (b + .05), z - .05), .017, STEEL, 8)
        k.box(-2.02, -.82, min(s * .62, s * .97), max(s * .62, s * .97), .93, .955, None, .004) if False else None; T = quer(k.frame((-.62, s * (b + .080), z - .27), X, Z), s); T.werkzeug('spaten' if s > 0 else 'axt', -.30, 0, .85) if not wueste or s > 0 else None
    k.box(x0 - .03, x0 - .004, -b, b, z - .44, z - .06, tuple(BRETT) + (1,), .005); [k.box(x0 - .045, x0 - .028, y - .025, y + .025, z - .45, z - .02, STEEL, .003) for y in (-.7, 0, .7)]; heck(k, x0 - .03, z - .04, b)
    [k.box(x - .28, x + .28, min(s * .50, s * .86), max(s * .50, s * .86), .56, .86, None, .02) for x, s in ((-.30, -1),)]; k.lathe((-.30, -.56, .86), Z, [(.05, 0), (.05, .03), (0, .035)], 12, STEEL); f.meta['hook'] = [-2.8, .70]; f.meta['deck'] = z; return f, k, z
def it_ac20():
    """20/65 Breda auf SPA 38R"""
    f, k, z = spa('it_ac20'); kiste(k, -.42, -.04, -.90, -.34, z, z + .30); kiste(k, -.42, -.04, .34, .90, z, z + .30); kiste(k, -.40, -.06, .40, .84, z + .31, z + .55); kiste(k, -2.66, -2.24, -.88, -.44, z, z + .27); kanister(k, -2.42, .78, z); kanister(k, -2.42, .58, z); rolle(k, -.23, -.92, .24, z + .43, .115)
    f.meta['turret'] = (-1.36, 0, z); t = f.turm
    # Drehlafette auf Dreibein: Teller, Säule, Wiege mit Zahnbogen, Sitz, Fussabzug
    for a in (0.0, 2.094, 4.189): d = V(math.cos(a), math.sin(a), 0); t.hull([d * q + V(-d[1], d[0], 0) * w * s + V(0, 0, h) for q, w, h in ((.12, .05, .30), (.12, .05, .16), (.74, .028, .03), (.74, .028, .075)) for s in (-1, 1)], None, .008); t.lathe(d * .76, Z, [(.075, 0), (.075, .022), (.03, .035), (0, .035)], 14); t.rod(d * .76, d * .76 + V(0, 0, .12), .017, STEEL, 8)
    t.lathe((0, 0, .06), Z, [(.16, 0), (.17, .04), (.13, .10), (.115, .30), (.15, .32), (.15, .38), (.11, .40), (0, .40)], 24); [t.prism([(-.16, .44), (.15, .44), (.12, .70), (.05, .88), (-.05, .88), (-.13, .70)], min(s * .085, s * .108), max(s * .085, s * .108), None, .006) for s in (-1, 1)]; [t.lathe((0, s * .108, .82), Y * s, [(.05, 0), (.05, .02), (.02, .03), (0, .03)], 14, STEEL) for s in (-1, 1)]
    t.hull([V(-.60, 0, .42) + V(.17 * math.cos(a), .18 * math.sin(a), h) for a in np.linspace(0, 6.283, 13)[:-1] for h in (0, .035)], SITZ, .012); t.tube([(-.60, 0, .42), (-.55, 0, .30), (-.36, 0, .22), (-.10, 0, .22)], .026, None, 9); t.box(-.86, -.80, -.13, .13, .62, .74, SITZ, .02); t.tube([(-.62, 0, .40), (-.80, 0, .42), (-.86, 0, .55), (-.85, 0, .66)], .014, None, 7); handrad(t, (-.10, .20, .62), (0, 1, 0), .10); handrad(t, (-.10, -.20, .66), (0, -1, 0), .09); t.box(-.22, -.05, .06, .14, .05, .075, None, .004)
    f.meta['gun'] = (0, 0, .82); g = f.rohr
    g.hull([(x, y, h) for x, b, a, c in ((-.62, .036, -.045, .045), (-.55, .056, -.075, .075), (.30, .056, -.075, .078), (.37, .044, -.055, .060)) for y in (-b, b) for h in (a, c)], GESCH, .012); g.lathe((.34, 0, 0), X, [(.040, 0), (.040, .10), (.034, .12), (.032, .30), (.0235, .33), (.0195, 1.06), (.030, 1.10), (.036, 1.24), (.036, 1.28), (.014, 1.28), (0, 1.2)], 18, GESCH); [g.lathe((.38 + i * .045, 0, 0), X, [(.034, 0), (.042, .004), (.042, .018), (.034, .022)], 14, GESCH) for i in range(6)]
    g.box(-.34, .30, -.070, .070, -.125, -.070, None, .010); g.rod((-.30, 0, -.15), (.46, 0, -.15), .026, STEEL, 12); g.box(-.17, .17, -.44, .30, -.012, .022, GESCH, .004); [granate(g, (-.13, -.42 + i * .045, .042), X, .22, .0145) for i in range(12)]; g.box(-.16, .06, .056, .070, -.03, .04, BLACK, .002)
    g.rod((-.18, .10, .04), (-.18, .10, .20), .010, STEEL, 6); a, b = rohrring(g, (-.10, .10, .27), (1, 0, 0), .072, .005, STEEL, 20); g.rod((-.18, .10, .20), (-.10, .10, .20), .006, STEEL, 5); [g.rod(V(-.10, .10, .27) - .07 * q, V(-.10, .10, .27) + .07 * q, .003, STEEL, 4) for q in (V(0, 1, 0), V(0, 0, 1))]; [g.tube([(-.56, s * .05, -.02), (-.70, s * .14, -.03), (-.76, s * .16, .02)], .013, STEEL, 7) for s in (-1, 1)]
    f.meta['muzzle'] = (1.62, 0, 0); f.meta['half'] = 2.7; return f
def it_ac65():
    """65/17 Gebirgshaubitze auf Drehkranz hinter eigenem Schild"""
    f, k, z = spa('it_ac65', True); muni(k, -.44, -.06, -.90, -.30, z, .037, .46, 3, 5); kiste(k, -.44, -.06, .01, .46, z, z + .32); kiste(k, -.44, -.06, .49, .94, z, z + .32); kanister(k, -2.44, -.80, z); kanister(k, -2.44, -.60, z); muni(k, -2.64, -2.30, .40, .90, z, .037, .46, 3, 4); f.meta['turret'] = (-1.24, 0, z); t = f.turm
    t.lathe((0, 0, 0), Z, [(.70, 0), (.70, .035), (.66, .05), (0, .05)], 40, None); [t.bolt((.62 * math.cos(a), .62 * math.sin(a), .05), Z, .016, STEEL, .012) for a in np.linspace(0, 6.283, 15)[:-1]]
    # Lafette: genietete Wangen, Querriegel, Wiege mit Bremse
    for s in (-1, 1): t.prism([(-1.04, .05), (.24, .05), (.30, .20), (.18, .50), (.02, .60), (-.12, .56), (-.36, .26), (-1.04, .13)], min(s * .21, s * .235), max(s * .21, s * .235), None, .005); t.bolts((-.95, s * .236, .09), (.20, s * .236, .09), 14, V(0, s, 0), .010); t.lathe((0, s * .235, .50), Y * s, [(.07, 0), (.07, .02), (.035, .035), (0, .035)], 16, STEEL); t.lathe((.02, s * .30, .22), Y * s, [(.20, 0), (.20, .03), (.05, .04), (.05, .07), (0, .07)], 20, None)
    [t.box(x - .03, x + .03, -.21, .21, .06, .15, None, .006) for x in (-.95, -.45, .15)]; handrad(t, (-.34, .30, .46), (0, 1, 0), .115); handrad(t, (-.30, -.29, .42), (0, -1, 0), .10);
    # Schild: geknickte Platte mit gerundeten Ecken, Rohrausschnitt, Verstrebungen
    def sx(h): return .33 - .16 * max(0, h - .45) / .75
    for s in (-1, 1):
        ys, hs = [.12, .20, .32, .44, .54, .60, .63], []; top = [1.20, 1.20, 1.20, 1.19, 1.16, 1.09, .98]; N = 7
        for a, b_, ta, tb in zip(ys, ys[1:], top, top[1:]):
            for j in range(N):
                za, zb_ = .14 + (ta - .14) * j / N, .14 + (ta - .14) * (j + 1) / N; zc, zd = .14 + (tb - .14) * j / N, .14 + (tb - .14) * (j + 1) / N; kn = lambda y: -.10 * max(0, y - .40); t.sheet((sx(za) + kn(a), s * a, za), (sx(zc) + kn(b_), s * b_, zc), (sx(zd) + kn(b_), s * b_, zd), (sx(zb_) + kn(a), s * a, zb_), .008)
        t.bolts((sx(.25) - .012, s * .56, .25), (sx(1.0) - .012, s * .56, 1.0), 8, V(-1, 0, -.2), .010); t.bolts((sx(.25) + .012, s * .56, .25), (sx(1.0) + .012, s * .56, 1.0), 8, V(1, 0, .2), .010); t.rod((sx(.95) - .01, s * .40, .95), (-.20, s * .235, .34), .014, None, 7); t.tube([(sx(h) + (0 if y < .4 else -.1 * (y - .4)), s * y, h) for y, h in ((.12, 1.205), (.32, 1.205), (.44, 1.195), (.54, 1.165), (.60, 1.095), (.63, .985), (.63, .5), (.63, .14))], .010, None, 7)
    t.sheet((sx(.14), -.12, .14), (sx(.14), .12, .14), (sx(.36), .12, .36), (sx(.36), -.12, .36), .008); t.sheet((sx(.90), -.12, .90), (sx(.90), .12, .90), (sx(1.2), .12, 1.20), (sx(1.2), -.12, 1.20), .008); F = t.frame((sx(.80) + .008, .34, .80), Y, V(-.2, 0, 1)); F.n = V(1, 0, .2); F.box(-.07, .07, -.035, .035, 0, .010, None, .002)
    f.meta['gun'] = (0, 0, .62); g = f.rohr; g.lathe((-.36, 0, 0), X, [(0, 0), (.070, 0), (.082, .02), (.082, .30), (.066, .33), (.060, .70), (.052, .72), (.047, 1.16), (.055, 1.17), (.055, 1.23), (.034, 1.23), (0, 1.1)], 24); g.box(-.46, -.26, -.095, .095, -.095, .090, STEEL, .014); g.rod((-.38, .095, .03), (-.38, .19, .06), .013, STEEL, 7); g.hull([(x, y, h) for x, q in ((-.24, .085), (.60, .070)) for y in (-q, q) for h in (-.18, -.07)], None, .018); g.rod((.60, 0, -.125), (.74, 0, -.125), .030, STEEL, 12); [g.box(x - .02, x + .02, -.085, .085, -.10, .075, None, .008) for x in (-.05, .42)]; g.rod((-.12, .13, .10), (-.12, .13, .26), .018, GESCH, 8); g.rod((-.18, .13, .25), (-.04, .13, .25), .020, GESCH, 8); g.rod((-.12, .085, .06), (-.12, .13, .12), .012, STEEL, 6)
    f.meta['muzzle'] = (.88, 0, 0); f.meta['half'] = 2.7; return f
def it_ac90():
    """90/53 auf Lancia 3Ro"""
    f, k = wagen('it_ac90', dict(rad=(.52, .24, (2.28, -1.92), 1.88, .58, 8), zr=.84, rb=.42, hinten=-3.42, xr=2.92, xc=1.74, zb=.94, front=(.36, 1.66), stirn=(.55, 1.74), B=.98, schlitze=14, zs=.74, lampe=(.66, 1.26), tritt=.64, kab=.62, tuer=.62)); z = 1.12; x0, x1, b = -3.50, .54, 1.14
    # Stahlplattform aus Riffelblech, Bordklappen, vier Stützspindeln mit Tellern
    k.box(x0, x1, -b, b, z - .09, z, None, .008); [k.box(x - .05, x + .05, -b + .03, b - .03, z - .20, z - .08, DARK, .008) for x in (-3.2, -2.5, -1.5, -.6, .3)]; [k.box(x - .003, x + .003, -b + .02, b - .02, z, z + .003, DARK, 0) for x in (-2.62, -.62)]
    for i, x in enumerate(np.arange(x0 + .12, x1 - .1, .14)):
        for j, y in enumerate(np.arange(-b + .10 + (i % 2) * .07, b - .06, .14)):
            if math.hypot(x + 1.30, y) > .70: e = .030 if (i + j) % 2 else -.030; k.box(x - .030, x + .030, y - .005 , y + .005, z, z + .005, GRAU_, 0) if e > 0 else k.box(x - .005, x + .005, y - .030, y + .030, z, z + .005, GRAU_, 0)
    for s in (-1, 1):
        k.rod((x0, s * (b + .01), z - .02), (x1, s * (b + .01), z - .02), .020, STEEL, 8)
        for a, c in ((x0 + .03, -2.20), (-2.14, -.84), (-.78, x1 - .03)):
            k.box(a, c, min(s * (b + .020), s * (b + .040)), max(s * (b + .020), s * (b + .040)), z - .44, z - .045, None, .006); T = quer(k.frame(((a + c) / 2, s * (b + .041), z - .245), X, Z), s); q = (c - a) / 2; T.rahmen(-q + .05, q - .05, -.15, .15, .022, .010); [T.k.rod(T.at(-q + .10, e * .13, .006), T.at(q - .10, -e * .13, .006), .010, None, 6) for e in (-1, 1)]; T.box(-.06, .06, .155, .175, .0, .026, STEEL, .004); T.bolts((-q + .02, -.185), (q - .02, -.185), 8, .009)
        for x in (-3.30, .32):
            k.hull([(x + d, s * y, h) for d in (-.05, .05) for y, h in ((.6, z - .11), (.6, z - .20), (b + .20, z - .13), (b + .20, z - .22))], None, .006); k.lathe((x, s * (b + .16), z - .30), Z, [(.062, 0), (.062, .34), (.05, .36), (0, .36)], 16); k.lathe((x, s * (b + .16), .40), Z, [(.028, 0), (.028, .62)], 12, STEEL); k.lathe((x, s * (b + .16), .36), Z, [(.16, 0), (.16, .02), (.12, .04), (.045, .07), (0, .07)], 20); k.rod((x - .12, s * (b + .16), z + .08), (x + .12, s * (b + .16), z + .08), .012, STEEL, 7)
    # vorn an der Plattform: Bereitschaftsmunition stehend, Kisten, Kanister; gerollte Plane am Fahrerhaus
    muni(k, .10, .50, -1.04, -.40, z, .060, .84, 2, 4); muni(k, .10, .50, .40, 1.04, z, .060, .84, 2, 4); kiste(k, .10, .50, -.36, .36, z, z + .34); kanister(k, -3.30, .94, z); kanister(k, -3.30, .74, z); kiste(k, -3.44, -3.02, -1.02, -.50, z, z + .30); rolle(k, .56, -.86, .86, z + .86, .13); [k.rod((.55, y, z), (.55, y, z + .74), .018, None, 7) for y in (-.6, .6)]; heck(k, x0, z - .10, b); [k.box(-.92, -.22, min(s * .56, s * .98), max(s * .56, s * .98), .58, .94, None, .02) for s in (-1, 1)]; k.reifen((-3.10, 0, .62), .46, .20, None, (0, 0, 1)); f.meta['hook'] = [-3.58, .82]
    # Sockellafette: Fuss mit Rippen, Drehkörper, Wangen mit Schildzapfen, Richtsitze, Ausgleicher
    f.meta['turret'] = (-1.30, 0, z); t = f.turm; k.lathe((-1.30, 0, z), Z, [(.66, 0), (.66, .035), (.62, .05), (0, .05)], 40); [k.bolt((-1.30 + .60 * math.cos(a), .60 * math.sin(a), z + .05), Z, .020, STEEL, .016) for a in np.linspace(0, 6.283, 17)[:-1]]
    t.lathe((0, 0, .05), Z, [(.46, 0), (.46, .06), (.36, .10), (.29, .22), (.26, .42), (.30, .46), (.34, .47), (.34, .54), (.28, .57), (0, .57)], 36); [t.hull([V(math.cos(a), math.sin(a), 0) * q + V(-math.sin(a), math.cos(a), 0) * e + V(0, 0, h) for q, h in ((.24, .06), (.44, .06), (.44, .13), (.27, .42), (.24, .42)) for e in (-.012, .012)], None, .003) for a in np.linspace(0, 6.283, 9)[:-1]]
    for s in (-1, 1):
        t.prism([(-.40, .58), (.30, .58), (.24, .86), (.11, 1.18), (-.09, 1.20), (-.22, .92)], min(s * .205, s * .235), max(s * .205, s * .235), None, .008); t.lathe((0, s * .235, 1.10), Y * s, [(.095, 0), (.095, .02), (.055, .035), (.055, .055), (0, .055)], 20, STEEL); t.bolts((-.34, s * .236, .62), (.25, s * .236, .62), 6, V(0, s, 0), .012); t.rod((.22, s * .16, .60), (.52, s * .16, .94), .045, None, 12); t.rod((.50, s * .16, .92), (.60, s * .16, 1.03), .024, STEEL, 9)
        t.box(-.12, .16, min(s * .235, s * .36), max(s * .235, s * .36), .66, .90, None, .02); handrad(t, (-.16, s * .46, .82), (-1, 0, .1), .135); t.rod((-.16, s * .46, .82), (.02, s * .32, .80), .016, STEEL, 7); t.hull([V(-.62, s * .50, .46) + V(.18 * math.cos(a), .18 * math.sin(a), h) for a in np.linspace(0, 6.283, 13)[:-1] for h in (0, .04)], SITZ, .014); t.tube([(-.62, s * .50, .46), (-.58, s * .48, .34), (-.36, s * .38, .26), (-.18, s * .24, .30)], .028, None, 9); t.box(-.36, -.12, min(s * .38, s * .62), max(s * .38, s * .62), .10, .122, None, .004); t.rod((-.24, s * .48, .11), (-.12, s * .24, .20), .020, None, 7)
    f.meta['gun'] = (0, 0, 1.10); g = f.rohr; L = 4.72
    g.lathe((-1.10, 0, 0), X, [(0, .02), (.13, .02), (.150, .04), (.150, .30), (.118, .34), (.116, 1.55), (.098, 1.60), (.090, 2.9), (.066, 4.1), (.058, L - .16), (.074, L - .14), (.078, L - .02), (.072, L), (.047, L), (.045, L - .22), (0, L - .22)], 30); g.box(-1.26, -.88, -.185, .185, -.185, .185, STEEL, .022); g.box(-1.275, -1.24, -.09, .09, -.12, .20, DARK, .008); g.lathe((-1.262, 0, 0), -X, [(.075, 0), (.070, .010), (.045, .012), (0, .012)], 20, BLACK); g.rod((-1.10, -.19, .04), (-1.10, -.30, .10), .016, STEEL, 7); g.ball((-1.10, -.31, .105), .026, BLACK, 9)
    g.hull([(x, y, h) for x, q in ((-.80, .155), (1.02, .135)) for y in (-q, q) for h in (-.27, -.10)], None, .025); [g.lathe((-.74, y, h), X, [(0, 0), (.066, .008), (.066, .05), (.058, .06), (.058, 1.62), (.066, 1.64), (.066, 1.70), (.030, 1.74), (0, 1.74)], 18) for y, h in ((-.075, .200), (.075, .200))]; g.lathe((-.74, 0, -.30), X, [(0, 0), (.080, .01), (.080, 1.55), (.050, 1.62), (0, 1.62)], 20); [g.skin([[(x + d, y, h) for y, h in _rund([(-.175, -.38), (.175, -.38), (.175, .275), (-.175, .275)], .06, 4)] for d in (-.035, .035)], None, True, True, (True, True)) for x in (-.52, .12, .82)]
    g.hull([(x, y, h) for x in (-1.72, -1.28) for y, h in ((-.12, -.12), (.12, -.12), (.10, -.10), (-.10, -.10))], STEEL, .004); g.tube([(-.30, .20, .16), (-.30, .30, .22), (-.42, .32, .30)], .014, STEEL, 7); g.rod((-.50, .32, .31), (-.18, .32, .31), .030, GESCH, 12); g.lathe((-.50, .32, .31), -X, [(.036, 0), (.036, .03), (.022, .035), (0, .035)], 12, BLACK); g.box(-.44, -.30, -.34, -.20, .10, .24, GESCH, .014)
    f.meta['muzzle'] = (L - 1.10, 0, 0); f.meta['half'] = 3.45; return f
ALLE = [it_ac90, it_ac20, it_ac65]
if __name__ == '__main__':
    import sys; ims = []
    for fn in ALLE:
        if len(sys.argv) > 1 and fn.__name__ not in sys.argv: continue
        f = fn(); f.verschatten(); print(f.id, f.schreiben(neun.ORT), {q: f.meta.get(q) for q in ('seats', 'beifahrer', 'turret', 'gun', 'muzzle', 'half')}, flush=True); L = max(abs(e) for e in f.szene()[0][:, 0]); ims += [f.bild(None, yaw=y, pitch=p, dist=max(5.2, L * 2.5), W=1000, H=660, fov=30) for y, p in ((-.62, .22), (2.45, .42))]
    cv2.imwrite('/tmp/ac.jpg', np.concatenate([np.concatenate(ims[i:i + 2], 1) for i in range(0, len(ims), 2)], 0))
