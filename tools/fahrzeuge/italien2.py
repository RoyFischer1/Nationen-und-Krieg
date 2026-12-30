"""Italienische Fahrzeuge, zweite Fassung nach Vorlagen: L3/35 (Museumsfoto), L6/40 (3D-Bild), M11/39 (Farbtafel), Semovente 75/18 (Werkzeichnung), Schlepper Breda"""
from autocannoni import *
from autocannoni import _rund, GRAU_
import autocannoni as ac
AUSP = (0.095, 0.062, 0.043, .8); SCHEIBE = (0.100, 0.118, 0.120, .5)
def aus(k, prof, hw, scharf=30): k.skin([[(x, y, z) for x, z in prof] for y in (-hw, hw)], None, True, True, (True, True), scharf)
def kreis(cx, cz, r, a0, a1, n=8): return [(cx + r * math.cos(a), cz + r * math.sin(a)) for a in np.radians(np.linspace(a0, a1, n))]
def nieten(k, plan, z, sx=1, sy=None, dx=0, abst=.115, r=.013, steil=0.0, von=None):
    """Nietreihe rund um einen Grundriss auf der Höhe z; steil = Neigung der Wand nach oben"""
    sy = sx if sy is None else sy; P = [V(x * sx + dx, y * sy, z) for x, y in plan]; m = sum(P) / len(P)
    for a, b in zip(P, P[1:] + P[:1]):
        L = np.linalg.norm(b - a); n = max(1, int(round(L / abst)))
        if L < .03: continue
        o = norm(np.cross(b - a, Z)); o = o if o @ ((a + b) / 2 - m) > 0 else -o
        for i in range(n):
            q = a + (b - a) * (i + .5) / n
            if von is None or von(q): k.bolt(q, o + V(0, 0, steil), r)
def reihe(S, pts, abst=.10, r=.012):
    for (a, b), (c, d) in zip(pts, pts[1:]): S.bolts((a, b), (c, d), max(2, int(math.hypot(c - a, d - b) / abst) + 1), r)
def klappe(S, u0, u1, v0, v1, th=.016, scharnier='u', griff=True, nr=0):
    """aufgesetzte Panzerklappe: Platte, zwei Scharnierbänder, Griff, Nieten am Rand"""
    s, a, b = S.fuss((u0 + u1) / 2, (v0 + v1) / 2); d = (a - (u0 + u1) / 2, b - (v0 + v1) / 2); u0 += d[0]; u1 += d[0]; v0 += d[1]; v1 += d[1]; s.box(u0, u1, v0, v1, -.004, th, None, .006)
    for f in (.22, .78):
        if scharnier == 'u': u = u0 + (u1 - u0) * f; s.box(u - .022, u + .022, v1 - .10, v1 + .03, th, th + .012, None, .004); s.k.rod(s.at(u - .035, v1 + .012, th + .004), s.at(u + .035, v1 + .012, th + .004), .014, None, 8)
        else: v = v0 + (v1 - v0) * f; s.box(u0 - .03, u0 + .10, v - .022, v + .022, th, th + .012, None, .004); s.k.rod(s.at(u0 - .012, v - .035, th + .004), s.at(u0 - .012, v + .035, th + .004), .014, None, 8)
    if griff: u, v = ((u0 + u1) / 2, v0 + .05) if scharnier == 'u' else (u1 - .05, (v0 + v1) / 2); e = (.05, 0) if scharnier == 'u' else (0, .05); s.k.tube([s.at(u - e[0], v - e[1], th), s.at(u - e[0], v - e[1], th + .032), s.at(u + e[0], v + e[1], th + .032), s.at(u + e[0], v + e[1], th)], .008, STEEL, 6)
    return s
def scheinwerfer(k, p, r=.10, L=.24, ax=(1, 0, 0)):
    """grosser Rundscheinwerfer: Topf, Zierring, gewölbtes Glas"""
    p = V(*p); a = norm(V(*ax)); k.lathe(p - a * L, a, [(0, 0), (r * .42, .006), (r * .60, L * .25), (r * .86, L * .62), (r * .96, L * .80), (r * 1.07, L * .83), (r * 1.07, L * .97), (r * .92, L)], 26, None); k.lathe(p - a * .012, a, [(r * .92, 0), (r * .80, .016), (r * .45, .032), (0, .038)], 22, LAMP)
def seil(k, pts, r=.016, col=(0.085, .075, .055, .5)): k.tube([V(*p) for p in pts], r, col, 7)
def auspuff(k, x0, x1, y, z, r=.095, schutz_=True):
    """Auspufftopf mit Bändern, Hitzeschutz und Rohrstutzen"""
    k.topf((x0, y, z), (x1, y, z), r, AUSP); [k.lathe((x, y, z), X, [(r * 1.0, 0), (r * 1.10, .003), (r * 1.10, .030), (r * 1.0, .033)], 20, None) for x in np.linspace(x0 + .12, x1 - .15, 3)]; [k.box(x - .02, x + .02, y - .05, y + .05, z - r - .05, z - r + .02, None, .004) for x in (x0 + .16, x1 - .16)]
    k.tube([(x0 + .02, y, z), (x0 - .10, y, z + .01), (x0 - .16, y, z - .02)], .030, AUSP, 9)
def ersatzrolle(f, k, p, r, ax=(0, 1, 0), art='scheibe'):
    q = laufrolle(r, .20, f.paint, True, .82, art, 6); k.merge(q, basis_y(ax), p); a = norm(V(*ax)); k.rod(V(*p) - a * .15, V(*p) + a * .15, .028, STEEL, 10)
from netz import basis_y
# ---------------------------------------------------------------- Laufwerk der M-Reihe: vier Rollenpaare, zwei Blattfederpakete
def m_lauf(f, xs, sp, le, rol, rz, tc=.925, w=.26, r=.158):
    lauf(f, tc, w, [(xs, r, 'scheibe', .80)], sp, le, rol, rz, .095, .083, 'band', 22, 'scheibe', 'speichen'); q = f.fest; ra = r + .05
    for s in (-1, 1):
        y = s * (tc + w / 2 + .012); Y0, Y1 = min(y, y - s * .055), max(y, y - s * .055)
        for i in range(0, 8, 4):
            pm = [(xs[i + j] + xs[i + j + 1]) / 2 for j in (0, 2)]; c = sum(pm) / 2
            for j, pc in enumerate(pm):
                # Rollenwippe: Dreieck über beiden Achsen, Zapfen mit Mutter, oben Gelenk zur Feder
                d = abs(xs[i + 2 * j] - pc); q.prism([(pc - d - .055, ra - .035), (pc - d - .055, ra + .035), (pc - .07, ra + .185), (pc + .07, ra + .185), (pc + d + .055, ra + .035), (pc + d + .055, ra - .035), (pc + d - .02, ra - .045), (pc + .06, ra + .055), (pc - .06, ra + .055), (pc - d + .02, ra - .045)], Y0, Y1, None, .008)
                [q.lathe((a, y, ra), Y * s, [(.050, -.01), (.050, .022), (.032, .040), (0, .040)], 14) for a in (pc - d, pc + d)]; q.lathe((pc, y, ra + .135), Y * s, [(.045, -.01), (.045, .030), (.026, .044), (0, .044)], 14, STEEL)
            # Federpaket: sechs Blätter, nach unten kürzer, Bügel und Mittelbock
            z0 = ra + .235; hl = abs(pm[0] - pm[1]) / 2
            for b in range(6): L = hl * (1.10 - b * .155); zb = z0 + b * .020; ks = [(-L, 0), (-L * .5, .020), (0, .028), (L * .5, .020), (L, 0)]; [q.hull([V(c + a[0], yy, zb + a[1] + h) for a in (p0, p1) for yy in (y - s * .085, y - s * .005) for h in (0, .015)], STEEL, .002) for p0, p1 in zip(ks, ks[1:])]
            [q.box(c + e * hl * .55 - .016, c + e * hl * .55 + .016, y - s * .10, y + s * .006, z0 - .012, z0 + .085, None, .004) for e in (-1, 1)]; [q.hull([V(p_ + a, yy, z) for a, z in ((-.045, z0 + .02), (.045, z0 + .02), (.03, ra + .14), (-.03, ra + .14)) for yy in (y - s * .08, y - s * .01)], None, .006) for p_ in pm]
            q.hull([V(c + a, yy, z) for a, z in ((-.13, z0 + .025), (.13, z0 + .025), (.15, z0 + .10), (.075, z0 + .215), (-.075, z0 + .215), (-.15, z0 + .10)) for yy in (s * .72, y + s * .004)], None, .014); [q.bolt((c + a, y + s * .004, z0 + h), Y * s, .017, STEEL, .014) for a, h in ((-.08, .06), (.08, .06), (0, .17))]
        [q.rod((x, s * .70, rz), (x, s * (tc + w * .33), rz), .030, DARK, 10) for x in rol]; q.box(le[0] - .02, le[0] + .34, s * .72, s * (tc - w * .2), le[1] - .09, le[1] + .09, None, .012); [q.bolt((le[0] + a, s * (tc + .16), le[1] + h), Y * s, .014, STEEL) for a, h in ()]
        [q.lathe((x_, s * (tc + w * .37), z_), Y * s, [(r_ * .34, -.01), (r_ * .34, .030), (r_ * .20, .055), (0, .055)], 18) for x_, z_, r_ in (sp,)]
def m_bug(k, hw, x0=-2.28, zd=1.10, xk=.95, zk=1.13):
    """Wanne der M-Reihe: senkrechtes, gerundetes Bugblech, fast waagrechte Bugplatte"""
    prof = [(x0 + .30, .36), (1.58, .34)] + kreis(1.78, .74, .40, -78, -12, 7) + kreis(2.05, .90, .135, 0, 78, 5) + [(xk, zk), (xk - .10, zd), (x0 + .02, zd), (x0, .92), (x0 + .06, .56)]; aus(k, prof, hw)
    for s in (-1, 1): [k.bolt((x, s * hw, z), Y * s, .014) for x, z in [(a, .42) for a in np.arange(-1.85, 1.6, .16)] + [(a, 1.0) for a in np.arange(-2.1, 1.9, .16)]]
def _m11_turm(t):
    pl_ = [(.47, .34), (.47, -.34), (.34, -.50), (.12, -.565)] + [(-.10 + .565 * math.cos(a), .565 * math.sin(a)) for a in np.radians(np.linspace(-90, -270, 19))] + [(.12, .565), (.34, .50)]
    return pl_
def it_m11():
    """M11/39: 37-mm-Kanone starr rechts im gerundeten Aufbau, links versetzter Drehturm mit Zwillings-MG"""
    f = neu('it_m11'); m_lauf(f, [1.46, 1.13, .67, .34, -.16, -.49, -.95, -1.28], (1.97, .66, .33), (-2.10, .55, .26), (1.30, .02, -1.36), .795); k = f.rumpf; hw = .755; tc = .925; w = .26; m_bug(k, hw)
    # Bugplatte: zwei grosse Klappen, dazwischen die Naht, Nieten; Abschleppseil in Schlaufen vor dem Bugblech, Haken
    G = platte_f(k, (.95, -hw, 1.13), (.95, hw, 1.13), (2.07, 0, 1.035)); G.n = norm(V(.085, 0, 1)); 
    for s in (-1, 1): klappe(G, s * .38 - .29, s * .38 + .29, .30, .92, .014, 'v' if s > 0 else 'v'); G.haft = True; [G.fuss(s * .04, v)[0].k.bolt(G.fuss(s * .04, v)[0].at(0, 0), G.n, .012) for v in np.arange(.10, 1.05, .12)]
    G.haft = False; reihe(G, [(-.70, .10), (.70, .10)], .115); reihe(G, [(-.70, 1.05), (.70, 1.05)], .115); [reihe(G, [(s * .72, .10), (s * .72, 1.05)], .12) for s in (-1, 1)]
    for s in (-1, 1): k.box(2.06, 2.20, s * .60 - .03, s * .60 + .03, .82, .95, None, .008); k.tube([(2.18, s * .60, .90), (2.27, s * .60, .90), (2.29, s * .60, .97), (2.24, s * .60, 1.01)], .018, STEEL, 8)
    def weich(P, n=9):
        P = [V(*p) for p in P]; P = [P[0]] + P + [P[-1]]; o = []
        for a, b, c, d in zip(P, P[1:], P[2:], P[3:]): o += [.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - 3 * c + d - a) * t ** 3) for t in np.linspace(0, 1, n)[:-1]]
        return o + [P[-1]]
    for i in range(3): d = i * .030; seil(k, weich([(2.225 + .012 * (i % 2) - .015 * abs(y), y, z - d) for y, z in ((-.60, .95), (-.50, .84), (-.26, .78), (0, .84), (.26, .90), (.44, .87), (.40, .78), (.18, .76), (-.06, .83), (-.30, .89), (-.46, .84), (-.40, .76), (-.14, .74), (.16, .76), (.44, .80), (.60, .95))]), .0135)
    [k.lathe((2.20, s * .60, .93), X, [(.030, 0), (.034, .012), (.034, .028), (.022, .040), (0, .04)], 12, STEEL) for s in (-1, 1)]; k.bolts((2.17, -.68, .62), (2.17, .68, .62), 11, X, .014)
    # Aufbau: vorn rechts gerundet (Kanonenerker), links die ebene Fahrerplatte, hinten schräg eingezogen
    er = [(.46 + .54 * math.cos(a), .32 + .555 * math.sin(a)) for a in np.radians(np.linspace(2, 90, 12))]; plan = [(.97, -.70), (.97, .10)] + er + [(-.36, .875), (-.80, .64), (-.80, -.62), (-.36, -.875), (.74, -.875)]; z0, z1 = .97, 1.60; zn = 1.15
    k.skin([[(x * a + b, y * c, z) for x, y in plan] for z, a, c, b in ((z0, 1, 1, 0), (zn - .02, 1, 1, 0), (z1 - .085, .960, .935, 0), (z1 - .035, .948, .915, 0), (z1 - .008, .925, .890, 0), (z1, .890, .860, 0))], None, True, True, (True, True), 32); nieten(k, plan, zn, .998, .996, 0, .115, .014, .10); nieten(k, plan, z1 - .105, .963, .940, 0, .115, .014, .10)
    F = platte_f(k, (.97, -.66, zn - .02), (.97, .06, zn - .02), (.931, -.3, z1 - .085)); S0 = F.fuss(-.02, .23)[0]; S0.box(-.23, .23, -.135, .135, -.004, .028, None, .008); S0.box(-.15, .15, -.075, .075, .026, .060, None, .010); S0.box(-.115, .115, -.012, .012, .058, .064, BLACK, 0); [S0.k.bolt(S0.at(a, b, .028), S0.n, .012) for a in (-.19, .19) for b in (-.10, 0, .10)]; F.haft = False; reihe(F, [(.24, .08), (.24, .42)], .085); reihe(F, [(-.30, .08), (-.30, .42)], .085)
    # Dach: Luke rechts über dem Kanonier, Nietreihen
    D = k.frame((0, 0, z1), X, Y); D.luke(.10, .62, .30, .70, .018, 0); reihe(D, [(-.62, .56), (-.28, .74), (.30, .74)], .12); reihe(D, [(-.68, -.52), (-.68, .52)], .12); 
    for s in (-1, 1):
        S = seite(k, (-.36, s * .875, zn - .02), (.50, s * .875, zn - .02), (.07, s * .818, z1 - .085)); (klappe(S, -.52, .30, .04, .44, .018, 'v') if s < 0 else klappe(S, -.38, .16, .06, .42, .018, 'v')); S.seh(-.30 if s < 0 else .26, .27, .18, .13, .05); S.haft = False
        scheinwerfer(k, (.80, s * .955, 1.52), .092, .20); k.tube([(.66, s * .84, 1.44), (.66, s * .93, 1.45), (.70, s * .955, 1.50)], .020, None, 8)
        auspuff(k, -1.84, -.92, s * .905, 1.135, .092); k.box(-.98, -.80, s * .72, s * .92, 1.02, 1.22, None, .02)
        # Tritt über der Kette
        k.tube([(.34, s * 1.07, 1.01), (.34, s * 1.085, .72), (.30, s * 1.085, .67), (-.10, s * 1.085, .67), (-.14, s * 1.085, .72), (-.14, s * 1.07, 1.00)], .014, None, 7)
    # Motordeck: leicht abfallend, zwei Klappen, Querlamellen hinten, Kühlerdeckel, Lüftung
    k.hull(spiegel([(-.72, .76, .98), (-.74, .70, 1.42), (-1.62, .68, 1.34), (-2.12, .68, 1.22), (-2.26, .75, .98)]), None, .012); E = k.frame((-1.20, 0, 1.385), V(-1, 0, -.09), Y); E.n = norm(V(-.09, 0, 1)); E.haft = True
    for s in (-1, 1): E.luke(-.36, .30, s * .34 - .28, s * .34 + .28, .018, 0); E.gitter(.42, .76, s * .37 - .25, s * .37 + .25, 7, .026)
    E.haft = False; k.lathe((-1.86, 0, 1.285), V(-.2, 0, 1), [(.10, 0), (.10, .03), (.075, .045), (0, .05)], 22); k.tube([(-1.66, .10, 1.42), (-.90, .10, 1.48)], .018, WOOD, 7); k.tube([(-1.66, .0, 1.42), (-.90, .0, 1.48)], .018, STEEL, 7); [k.box(x - .02, x + .02, -.06, .16, z - .06, z + .02, None, .004) for x, z in ((-1.58, 1.42), (-.98, 1.47))]
    H = platte_f(k, (-2.26, .70, 1.10), (-2.26, -.70, 1.10), (-2.12, 0, 1.22)); H.haft = False; k.bolts((-2.29, -.68, .78), (-2.29, .68, .78), 11, -X, .014)
    for s in (-1, 1): ersatzrolle(f, k, (-2.36, s * .44, 1.02), .158); k.box(-2.38, -2.20, s * .44 - .04, s * .44 + .04, .88, .98, None, .008)
    kotfluegel_blech(k, [(-2.42, .72), (-2.32, .84), (-2.06, .93), (-.70, .985), (.90, 1.045), (1.95, 1.09), (2.22, 1.06), (2.40, .92)], .745, tc + w / 2 + .035, f)
    # Kanone 37/40 in kugeliger Wiege im Erker: eigenes Teil, schwenkt mit
    ac_ = V(.955, .38, 1.36); rahmen = lambda x0, x1, yu, yo, zu, zo, r=.010: k.hull([(x, .37 + sy * (yu if z == zu else yo), z) for x in (x0, x1) for sy in (-1, 1) for z in (zu, zo)], None, r); rahmen(.72, 1.000, .255, .215, 1.175, 1.545, .014)
    [k.hull([(x, .37 + q * y, z) for x in (.99, 1.030) for q, y, z in ((s, .255, 1.175), (s, .205, 1.175), (s, .215, 1.545), (s, .175, 1.545))], None, .008) for s in (-1, 1)]; rahmen(.99, 1.030, .255, .250, 1.175, 1.222, .008); rahmen(.99, 1.030, .220, .215, 1.498, 1.545, .008); k.hull([(1.002, .37 + s * y, z) for s in (-1, 1) for y, z in ((.200, 1.222), (.175, 1.498))] + [(.95, .37, 1.36)], DARK, 0)
    [k.bolt((1.032, .37 + s * y, z), X, .010) for s in (-1, 1) for y, z in ((.228, 1.20), (.217, 1.31), (.206, 1.41), (.196, 1.52))]; [k.bolt((1.032, .37 + y, z), X, .010) for y in (-.10, 0, .10) for z in (1.198, 1.522)]
    g = Kit(IT); g.box(-.02, .066, -.155, .140, -.122, .122, None, .022); g.ball((.045, 0, 0), (.105, .108, .108), None, 24); g.lathe((.03, 0, .072), X, [(.036, 0), (.036, .33), (.026, .345), (0, .345)], 16); g.lathe((.06, 0, 0), X, [(.092, 0), (.078, .10), (.060, .16), (.056, .36), (.043, .38), (.034, .82), (.041, .83), (.041, .89), (.020, .89), (0, .80)], 20); g.box(.03, .16, .085, .12, .05, .09, DARK, .006); k.mgs = [(g, tuple(ac_), .95, 0.0)]
    # Turm
    f.meta['turret'] = (.02, -.30, z1); t = f.turm; pl_ = _m11_turm(t); h = .545; t.lathe((-.08, 0, -.03), Z, [(.55, 0), (.55, .05)], 40, DARK)
    t.skin([[(x * a + d, y * a, z) for x, y in pl_] for z, a, d in ((.015, 1.0, 0), (.05, 1.0, 0), (h - .05, .785, .015), (h - .012, .765, .015), (h, .735, .015))], None, True, True, (True, True), 26); nieten(t, pl_, .075, 1.0, None, 0, .115, .013, .3); nieten(t, pl_, h - .095, .806, None, .014, .115, .013, .3)
    [t.bolts(V(x * .985, y * .985, .10), V(x * .81 + .013, y * .81, h - .12), 5, V(x + .1, y, .12), .012) for x, y in ((.12, .565), (.12, -.565), (-.10 - .49, .28), (-.10 - .49, -.28), (.47, .34), (.47, -.34))]
    U = t.frame((-.08, 0, h), X, Y); U.luke(-.27, .24, -.28, .28, .022, 0); U.k.bolts(U.at(-.30, -.20), U.at(-.30, .20), 5, Z, .012); t.lathe((-.30, .30, h - .06), Z, [(.050, 0), (.050, .10), (.036, .15), (.022, .20), (.022, .23), (0, .235)], 16); f.meta['hatch'] = (-.10, 0, h); f.meta['luke'] = [-.095, 0, h + .012, .27, 'eckig', .25, .27]
    for s in (-1, 1): Q = quer(t.frame((-.08, s * .50, .29), X * -s, V(0, -s * .12, .5)), s); Q.haft = True; Q.seh(0, 0, .16, .08, .03)
    # Turmblende: kräftiger Rahmen, senkrechter Schlitz, zwei Breda-MG in der Kugel
    f.meta['gun'] = (.425, 0, .27); g = f.rohr; t.hull([(x, y, z) for x, b, a, c in ((.34, .265, .09, .47), (.50, .25, .105, .45)) for y in (-b, b) for z in (a, c)], None, .012); t.k = None; [t.bolt((.50, a, b), X, .012) for a in (-.215, .215) for b in (.14, .22, .32, .41)]
    g.ball((.05, 0, 0), (.095, .175, .105), None, 22); [g.lathe((.10, y, 0), X, [(.040, 0), (.040, .05), (.030, .06)], 14) for y in (-.072, .072)]; [mg(g, (.12, y, 0), .40, .021) for y in (-.072, .072)]; f.meta['muzzle'] = (.52, -.072, 0); f.meta['muzzle2'] = (.52, .072, 0); f.meta['half'] = 2.42
    return f
def kotfluegel_blech(k, path, y0, y1, f=None, nur=None, luft=.055, d=.012):
    """glatter Kotflügel mit umgebördelter Kante; hebt sich über der Kette, wo nötig"""
    path = sorted(path); xs = np.unique(np.concatenate([np.arange(path[0][0], path[-1][0], .05), [p[0] for p in path]])); zs = np.interp(xs, *zip(*path))
    if f is not None:
        lx, lz = f.loop[:, 0], f.loop[:, 1]; need = np.array([max([z for a, z in zip(lx, lz) if abs(a - x) < .06], default=-1) + luft for x in xs]); inn = (xs > lx.min() + .05) & (xs < lx.max() - .05); zs = np.where(inn, np.maximum(zs, need), zs)
    P = np.stack([xs, zs], 1); n = np.zeros_like(P); t = np.gradient(P, axis=0); n = np.stack([-t[:, 1], t[:, 0]], 1); n /= np.linalg.norm(n, axis=1)[:, None]
    for s in (-1, 1):
        ring_ = [(y0, 0), (y1 - .015, 0), (y1, -.012), (y1, -.045), (y1 - .010, -.045), (y1 - .014, -d), (y0, -d)]; k.skin([[(p[0] + m[0] * h, s * y, p[1] + m[1] * h) for y, h in ring_] for p, m in zip(P, n)], None, True, True, (True, True), 34)
        [k.sheet(*[V(P[i][0] + n[i][0] * h + dx, s * y, P[i][1] + n[i][1] * h) for dx, y, h in ((-.014, y0 + .01, .004), (-.014, y1 - .02, .004), (.014, y1 - .02, .004), (.014, y0 + .01, .004))], .009) for i in range(6, len(P) - 4, 13)]
# ---------------------------------------------------------------- Semovente
def it_semo():
    """Semovente 75/18 auf Fahrgestell M40: niedriger genieteter Kasten, Haubitze in runder Blende, drei Mann"""
    f = neu('it_semo'); m_lauf(f, [1.47, 1.14, .72, .39, -.04, -.37, -.95, -1.28], (2.08, .68, .335), (-2.14, .54, .26), (1.38, .03, -1.34), .865); k = f.rumpf; hw = .755; tc = .925; w = .26; m_bug(k, hw, -2.32, 1.12, 1.18, 1.15)
    G = platte_f(k, (1.18, -hw, 1.15), (1.18, hw, 1.15), (2.07, 0, 1.035)); G.haft = False; reihe(G, [(-.70, .08), (.70, .08)], .115); reihe(G, [(-.70, .83), (.70, .83)], .115); [reihe(G, [(s * .72, .08), (s * .72, .83)], .115) for s in (-1, 1)]; reihe(G, [(-.03, .14), (-.03, .78)], .11); G.haft = True; [klappe(G, s * .40 - .27, s * .40 + .27, .24, .74, .016, 'v') for s in (-1, 1)]
    N = k.frame((2.175, 0, .78), Y, Z); N.n = X; reihe(N, [(-.68, -.20), (.68, -.20)], .115); reihe(N, [(-.68, .16), (.68, .16)], .115)
    for y in (-.50, 0, .50): k.box(2.14, 2.24, y - .055, y + .055, .60, .74, None, .010); k.tube([(2.22, y - .03, .67), (2.29, y - .025, .64), (2.31, y, .63), (2.29, y + .025, .64), (2.22, y + .03, .67)], .014, STEEL, 7)
    k.box(2.18, 2.192, -.30, .24, .79, .89, None, .004)
    # Kasten: Stirn mit Ecken, Seiten leicht geneigt, Dach nach vorn und aussen etwas abfallend
    ze, zd = 1.10, 1.655; un = [(1.24, .74), (1.02, .905), (-.30, .915), (-.56, .74)]; ob = [(1.10, .665), (.90, .775), (-.28, .785), (-.42, .64)]; ring_ = lambda l, z: [(x, y, z) for x, y in l] + [(x, -y, z) for x, y in l[::-1]]
    k.skin([ring_(un, ze), ring_(ob, zd - .015), [(x * .985, y * .965, z + .015) for x, y, z in ring_(ob, zd)]], None, True, False, (True, True)); k.hull(ring_([(x * .98, y * .96) for x, y in ob], zd + .010) + [(x, y, zd + .062) for x, y in ((.60, .34), (.60, -.34), (-.30, -.40), (-.30, .40))], None, .004)
    P = [(x, y) for x, y in un] + [(x, -y) for x, y in un[::-1]]; nieten(k, P, ze + .055, .992, .99, 0, .098, .014, .25); O = [(x, y) for x, y in ob] + [(x, -y) for x, y in ob[::-1]]; nieten(k, O, zd - .065, 1.008, 1.018, 0, .098, .014, .25)
    F = platte_f(k, (1.24, -.74, ze), (1.24, .74, ze), (1.10, 0, zd)); vi = F.fuss(-.44, .30)[0]; vi.box(-.24, .24, -.115, .115, -.004, .030, None, .008); vi.box(-.17, .17, -.014, .014, .028, .034, BLACK, 0); vi.k.rod(vi.at(-.18, .115, .028), vi.at(.18, .115, .028), .016, None, 8); [vi.k.bolt(vi.at(a, b, .03), vi.n, .012) for a in (-.20, .20) for b in (-.07, .06)]; F.haft = False; [reihe(F, [(u, .10), (u * .93, .46)], .10) for u in (-.70, .70)]
    # Drehring und Kugelblende der Haubitze, rechts der Fahrersicht
    p0 = V(1.155, .09, 1.415); ax = norm(V(.52, 0, .14)); k.lathe(p0 - ax * .05, ax, [(.268, .02), (.268, .085), (.248, .105), (.215, .108)], 36); [k.bolt(p0 + ax * .056 + (Y * math.cos(a) + np.cross(ax, Y) * math.sin(a)) * .240, ax, .013) for a in np.linspace(0, 6.283, 15)[:-1]]
    f.meta['turret'] = (1.10, .09, 1.42); g = f.rohr; f.meta['gun'] = (0, 0, 0); f.turm.box(-.05, .02, -.05, .05, -.05, .05, DARK, .01); g.ball((.03, 0, 0), (.180, .205, .205), None, 28); g.hull([(x, y, z) for x, b, a, c in ((.10, .115, -.13, .13), (.34, .100, -.115, .115)) for y in (-b, b) for z in (a, c)], None, .035)
    g.lathe((.26, 0, 0), X, [(.108, 0), (.108, .06), (.094, .075), (.090, .42), (.078, .435), (.070, .60)], 28); L = 1.085; mu = [(.070, .60), (.084, .605), (.084, .805), (.070, .815), (.046, .815), (.042, .70), (0, .70)]; g.lathe((.26, 0, 0), X, mu, 28)
    for i in range(3): [g.lathe(V(.26 + .640 + i * .052, .0835 * math.cos(a), .0835 * math.sin(a)), V(0, math.cos(a), math.sin(a)), [(.0145, 0), (.0135, .003), (0, .003)], 9, BLACK) for a in np.linspace(0, 6.283, 13)[:-1] + (i % 2) * .26]
    f.meta['muzzle'] = (L, 0, 0)
    # Dach: grosse zweiteilige Luke links und rechts, Periskope, Lüfterhaube
    zz = zd + .070; T = k.frame((0, 0, zd + .05), X, Y); T.haft = True; T.luke(-.26, .44, -.33, -.015, .020, 0); T.luke(-.26, .44, .015, .33, .020, 0); T.haft = False; [k.lathe((x, y, zd + .02), Z, [(.055, 0), (.055, .055), (.040, .085), (.034, .125), (0, .13)], 16) for x, y in ((.72, .16), (.66, -.46))]; k.lathe((-.02, .56, zd), Z, [(.10, 0), (.10, .03), (.055, .05), (0, .055)], 20)
    f.meta['luke'] = [round(.09 - 1.10, 3), round(-.17 - .09, 3), round(zd + .080 - 1.42, 3), .20, 'eckig', .34, .155]; f.meta['hatch'] = (.09 - 1.10, -.26, zd + .04 - 1.42)
    dachmg(k, (.76, -.20, zd + .30), zd + .03, 'breda')
    k.box(-.36, -.30, -.70, -.62, zd - .08, zd + .05, None, .01); k.antenne((-.33, -.66, zd + .02), 1.55); k.tube([(-.44, .60, zd - .02), (-.52, .60, zd + .06), (-.52, .30, zd + .06)], .012, None, 6)
    for s in (-1, 1):
        S = seite(k, (-.30, s * .915, ze), (1.02, s * .905, ze), (.3, s * .78, zd)); S.haft = False; [reihe(S, [(u, .12), (u * .96, .44)], .098) for u in (-.60, -.05, .60)]; S.haft = True; S.seh(-s * .32, .33, .18, .09, .035); S.haft = False
        k.tube([(1.02, s * .84, 1.40), (1.02, s * .93, 1.41)], .022, None, 8); scheinwerfer(k, (1.16, s * .955, 1.42), .088, .20); auspuff(k, -1.96, -1.02, s * .915, 1.265, .088)
        k.box(-.96, -.62, s * .78, s * 1.02, 1.13, 1.36, None, .012); k.box(-.98, -.60, s * .77, s * 1.03, 1.335, 1.37, None, .006); k.box(-.80, -.76, min(s * 1.02, s * 1.035), max(s * 1.02, s * 1.035), 1.26, 1.36, STEEL, .003)
        k.tube([(.42, s * 1.065, 1.08), (.42, s * 1.085, .84), (.38, s * 1.085, .79), (.10, s * 1.085, .79), (.06, s * 1.085, .84), (.06, s * 1.065, 1.08)], .014, None, 7)
    # Motordeck mit zwei Klappen, Querlamellen, aufgeschnalltem Gerät
    k.hull(spiegel([(-.46, .76, 1.11), (-.48, .715, 1.43), (-1.52, .70, 1.38), (-2.04, .70, 1.25), (-2.28, .73, 1.11)]), None, .012); E = k.frame((-1.0, 0, 1.405), V(-1, 0, -.048), Y); E.n = norm(V(-.048, 0, 1)); E.haft = True; [E.luke(-.42, .44, s * .36 - .30, s * .36 + .30, .018, 0) for s in (-1, 1)]; E.haft = False; [E.box(-.46, .48, v - .018, v + .018, 0, .012, None, .003) for v in (0,)]
    E2 = k.frame((-1.78, 0, 1.315), V(-1, 0, -.25), Y); E2.n = norm(V(-.25, 0, 1)); E2.haft = True; [E2.gitter(-.21, .22, s * .42 - .22, s * .42 + .22, 8, .026) for s in (-1, 1)]; E2.haft = False; k.lathe((-1.80, 0, 1.31), V(-.25, 0, 1), [(.115, 0), (.115, .03), (.085, .045), (0, .05)], 22)
    k.tube([(-1.62, .05, 1.455), (-.72, .05, 1.49)], .017, WOOD, 7); k.tube([(-1.60, -.05, 1.455), (-.72, -.05, 1.49)], .017, STEEL, 7); [k.box(x - .022, x + .022, -.10, .10, z - .06, z + .025, None, .004) for x, z in ((-1.50, 1.45), (-.84, 1.485))]; k.bolts((-2.33, -.68, .80), (-2.33, .68, .80), 11, -X, .014)
    ersatzrolle(f, k, (-2.40, .52, 1.10), .158, (0, .25, 1)); k.box(-2.42, -2.26, .46, .58, .94, 1.06, None, .008); k.box(-2.38, -2.30, -.10, .10, .66, .80, None, .01); k.tube([(-2.36, -.05, .70), (-2.46, -.04, .68), (-2.48, 0, .67), (-2.46, .04, .68), (-2.36, .05, .70)], .018, STEEL, 8)
    # Kotflügel: vorn breit und glatt bis zum Kasten, dahinter schmaler Tritt
    kotfluegel_blech(k, [(1.0, 1.11), (2.05, 1.12), (2.32, 1.06), (2.50, .94)], .745, tc + w / 2 + .055, f); kotfluegel_blech(k, [(-2.44, .84), (-2.30, .96), (-2.0, 1.08), (1.02, 1.10)], .745, tc + w / 2 + .01, f); f.meta['half'] = 2.52; return f
# ---------------------------------------------------------------- L6/40
def it_l6(id='it_l6', semo=None):
    """L6/40 nach dem 3D-Bild: senkrechtes Bugblech, glatte Bugplatte mit Klappe, hohe Fahrerstirn, zwei Schwingarmpaare"""
    f = neu(id); tc = .80; w = .27; r = .222; wx = [.90, .42, -.26, -.74]; lauf(f, tc, w, [(wx, r, 'scheibe', .80)], (1.40, .62, .31), (-1.36, .41, .26), (1.02, .12, -.72), .885, .080, .088, 'zahn', 18, 'scheibe', 'loch'); k = f.rumpf; q = f.fest; hw = .635
    for s in (-1, 1):
        y = s * (tc + w / 2 + .015)
        for c, d in ((.66, 1), (-.50, -1)):
            # halbrunde Schwinge hinter den Rollen, Drehpunkt mit Nabe, davor die Wippe mit zwei Achsen
            m = (c + d * .16, .43); a0 = kreis(m[0], m[1], .335, -4, 184, 17); a1 = kreis(m[0] - d * .02, m[1] - .03, .205, 180, 0, 13); yy = sorted((s * (tc + .025), s * (tc + w * .36))); q.prism(a0 + a1, yy[0], yy[1], None, .010); n = V(m[0] + d * .275, y - s * .05, .435)
            q.lathe(n, Y * s, [(.085, -.10), (.085, .03), (.062, .05), (.040, .055), (.036, .075), (0, .075)], 20); [q.bolt(n + V(.064 * math.cos(a), s * .032, .064 * math.sin(a)), Y * s, .010, STEEL) for a in np.linspace(0, 6.283, 7)[:-1]]
            ra = r + .05; e = .24; q.prism([(c - e - .06, ra - .03), (c - e - .05, ra + .045), (c - .05, ra + .165), (c + .05, ra + .165), (c + e + .05, ra + .045), (c + e + .06, ra - .03), (c + e, ra - .065), (c - e, ra - .065)], min(y, y + s * .038), max(y, y + s * .038), None, .010)
            [q.lathe((c + a, y + s * .036, ra + b), Y * s, [(.042, 0), (.042, .022), (.026, .036), (0, .036)], 14) for a, b in ((-e, 0), (e, 0), (0, .095))]; q.box(c - .06, c + .06, y + s * .036, y + s * .050, ra - .03, ra - .005, STEEL, .003)
        q.lathe((1.40, s * (tc + w * .38), .62), Y * s, [(.095, 0), (.095, .030), (.062, .050), (.05, .075), (0, .075)], 18); [q.rod((x, s * .62, .885), (x, s * tc, .885), .030, DARK, 9) for x in (1.02, .12, -.72)]
        q.hull([V(a, s * b, z) for a, z in ((-1.36, .49), (-1.36, .33), (-.98, .46), (-.98, .56)) for b in (tc + w * .40, tc + w * .52)], None, .010); [q.lathe((-1.36 + .165 * math.cos(a), s * (tc + w * .30), .41 + .165 * math.sin(a)), Y * s, [(.036, .0), (.034, .004), (0, .004)], 12, BLACK) for a in np.linspace(0, 6.283, 8)[:-1]]; q.lathe((-1.36, s * (tc + w * .5), .41), Y * s, [(.055, 0), (.055, .03), (.03, .045), (0, .045)], 14)
    # Wanne: breites Bugblech, darunter eingezogen, Bugplatte glatt ansteigend
    aus(k, [(-1.45, .34), (1.36, .33), (1.62, .40), (1.76, .50), (1.80, .56), (1.815, .86), (1.80, .895), (1.02, 1.085), (-1.60, 1.06), (-1.80, .92), (-1.78, .56)], hw, 24)
    G = platte_f(k, (1.02, -hw, 1.085), (1.02, hw, 1.085), (1.80, 0, .895)); G.n = norm(V(.24, 0, 1)); G.haft = False; G.box(-.36, .36, .20, .64, -.002, .016, None, .006); [G.box(u - .05, u + .05, .175, .21, .012, .026, None, .004) for u in (-.24, .24)]; [k.bolt(G.at(u, .60, .016), G.n, .012) for u in (-.30, -.10, .10, .30)]
    for s in (-1, 1): p = G.at(s * .47, .70); k.box(p[0] - .055, p[0] + .055, p[1] - .055, p[1] + .055, p[2] - .015, p[2] + .012, None, .005); k.tube([p + V(-.03, 0, .0), p + V(.02, 0, .05), p + V(.03, 0, .10), p + V(-.005, 0, .135), p + V(-.05, 0, .125)], .017, None, 9); reihe(G, [(s * .60, .06), (s * .60, .74)], .11)
    B = k.frame((1.812, 0, .70), Y, Z); B.n = X; B.box(-.05, .05, -.06, .06, 0, .03, None, .006); ro = [(1.86 + .055 * math.cos(a) + .02, .0 + .012 * math.cos(a), .66 + .055 * math.sin(a)) for a in np.linspace(0, 6.283, 15)[:-1]]; k.tube([(1.85, .062 * math.cos(a), .66 + .062 * math.sin(a)) for a in np.linspace(0, 6.283, 17)[:-1]], .016, None, 8, True); [B.box(u - .15, u + .15, .0, .10, 0, .006, None, .002) for u in (-.42, .42)]; reihe(B, [(-.58, .16), (.58, .16)], .115); reihe(B, [(-.58, -.13), (.58, -.13)], .115)
    # Aufbau: schmale hohe Fahrerstirn, Seiten laufen schräg nach hinten auseinander und neigen sich nach innen
    echt = k; kd = Kit(f.paint) if semo else k; k = kd  # der offene Kasten der Selbstfahrlafette ersetzt den Aufbau
    un = [(1.06, .56), (.50, .885), (-.74, .895), (-.80, .80)]; ob = [(.915, .50), (.42, .72), (-.62, .735), (-.68, .66)]; zu, zo = 1.045, 1.565; rg = lambda l, z: [(x, y, z) for x, y in l] + [(x, -y, z) for x, y in l[::-1]]; k.skin([rg(un, zu), rg(ob, zo - .012), [(x * .985, y * .98, zo) for x, y, z in rg(ob, zo)]], None, True, False, (True, True))
    F = platte_f(k, (1.06, -.56, zu), (1.06, .56, zu), (.915, 0, zo)); S0 = F.fuss(.20, .315)[0]; S0.box(-.225, .225, -.145, .145, -.004, .024, None, .010); S0.box(-.175, .175, -.105, .105, .022, .045, None, .010); S0.box(-.125, .125, -.034, .034, .043, .066, None, .010); S0.box(-.110, .110, -.013, .013, .064, .070, BLACK, 0); [S0.k.bolt(S0.at(a, b, .024), S0.n, .010) for a in (-.20, .20) for b in (-.12, 0, .12)]
    F.haft = False; F.box(-.02, .40, .500, .528, -.002, .030, None, .005); [reihe(F, [(u, .10), (u * .92, .47)], .10) for u in (-.50, .50)]; reihe(F, [(-.44, .075), (.44, .075)], .11)
    for s in (-1, 1):
        k = kd
        V_ = seite(k, (.50, s * .885, zu), (1.06, s * .56, zu), (.67, s * .61, zo)); V_.haft = False; reihe(V_, [(-.26, .08), (.27, .08)], .11); reihe(V_, [(-.22, .46), (.20, .46)], .11)
        S = seite(k, (-.74, s * .895, zu), (.50, s * .885, zu), (-.1, s * .73, zo)); S.haft = False; reihe(S, [(-.57, .06), (.57, .06)], .115); reihe(S, [(-.52, .49), (.50, .49)], .115); S.haft = True; (klappe(S, -.34, .30, .07, .46, .018, 'v') if s > 0 else S.seh(.10, .32, .20, .09, .035)); S.haft = False
        k.lathe((.70, s * .665, 1.42), X, [(.055, 0), (.075, .02), (.080, .20), (.108, .235), (.112, .30), (.100, .315)], 26); k.lathe((1.005, s * .665, 1.42), X, [(.100, 0), (.085, .018), (.048, .034), (0, .040)], 22, LAMP); k.box(.74, .86, min(s * .56, s * .66), max(s * .56, s * .66), 1.375, 1.445, None, .01)
        # flache Kotflügel, vorn gerade abgeschnitten, mit schrägem Knotenblech zur Wanne
        k = echt
        k.hull([(x, s * y, z) for x, y in ((1.60, .625), (1.70, .985), (-1.72, .985), (-1.72, .625)) for z in (1.035, 1.049)], None, .003); k.box(-1.72, 1.69, min(s * .972, s * .986), max(s * .972, s * .986), 1.005, 1.045, None, .003); k.hull([V(a, s * b, z) for a, b, z in ((1.60, .63, 1.04), (1.02, .63, 1.04), (1.60, .63, .90), (1.36, .63, .90), (1.62, .72, 1.04), (1.04, .72, 1.04))], None, .003); k.sheet((1.63, s * .64, .86), (1.70, s * .98, 1.04), (1.60, s * .64, 1.04), (1.62, s * .64, .95), .010)
        [k.box(x - .014, x + .014, min(s * .65, s * .97), max(s * .65, s * .97), 1.049, 1.060, None, .002) for x in (1.2, .75, -1.0, -1.45)]
        k.tube([(.36, s * .985, 1.02), (.36, s * 1.005, .60), (.33, s * 1.005, .565), (.09, s * 1.005, .565), (.06, s * 1.005, .60), (.06, s * .985, 1.02)], .013, None, 7)
    # Werkzeug: Winde rechts, Axt und Brechstange links
    k.box(1.18, 1.40, .72, .90, 1.05, 1.075, None, .006); k.lathe((1.30, .81, 1.075), Z, [(.075, 0), (.075, .05), (.050, .06), (.050, .15), (.060, .155), (.060, .20), (.042, .21), (.042, .235), (0, .24)], 18); k.lathe((1.36, .81, 1.13), X, [(.040, 0), (.040, .08), (.028, .09), (0, .09)], 14)
    k.lathe((.95, -.80, 1.095), X, [(0, 0), (.030, .01), (.036, .05), (.036, .32), (.028, .34), (.024, .55), (0, .55)], 14, DARK); k.lathe((1.12, -.80, 1.095), X, [(.040, 0), (.040, .13)], 14, WOOD); [k.box(x - .014, x + .014, -.86, -.74, 1.05, 1.135, None, .003) for x in (1.08, 1.29)]; k.tube([(.78, -.92, 1.08), (1.45, -.92, 1.08)], .012, STEEL, 6)
    k.box(.60, .78, .58, .72, zo, zo + .10, None, .008) if False else None; k = kd; k.box(.66, .80, .42, .56, zo - .01, zo + .10, None, .010); k.lathe((.52, .52, zo), Z, [(.050, 0), (.050, .19), (.038, .21), (.018, .24), (.012, .27)], 16); k.rod((.52, .52, zo + .26), (.52, .52, zo + 1.55), .010, None, 7, .004)
    k = echt
    # Heck: Motordeck mit Lamellen, Kisten, doppelte Ersatzrolle auf Bock, Auspuff
    k.hull(spiegel([(-.70, .70, 1.05), (-.72, .66, 1.36), (-1.36, .64, 1.30), (-1.66, .64, 1.18), (-1.78, .66, 1.05)]), None, .012); D = k.frame((-1.05, 0, 1.33), V(1, 0, .09), Y); D.n = norm(V(-.09, 0, 1)); D.haft = True; [D.gitter(-.26, .28, s * .32 - .25, s * .32 + .25, 9, .026) for s in (-1, 1)]; D.haft = False
    k.box(-1.10, -.80, -.95, -.70, 1.05, 1.36, None, .010); k.box(-1.12, -.78, -.96, -.69, 1.345, 1.375, None, .005); ersatzrolle(f, k, (-1.46, -.78, 1.33), r); [k.prism([(-1.60, 1.05), (-1.32, 1.05), (-1.42, 1.37), (-1.50, 1.37)], y - .010, y + .010, None, .004) for y in (-.93, -.63)]; auspuff(k, -1.66, -.86, .82, 1.16, .075); k.box(-1.87, -1.79, -.08, .08, .56, .70, None, .010); k.tube([(-1.86, -.04, .62), (-1.95, -.035, .60), (-1.97, 0, .59), (-1.95, .035, .60), (-1.86, .04, .62)], .016, STEEL, 8); f.meta['hook'] = [-1.97, .60]
    if semo: semo(f, k, tc, w); return f
    # Turm: achteckig mit gefalteten Ecken, vorn der Blendenkasten
    f.meta['turret'] = (.10, -.06, zo + .02); t = f.turm; h = .515; t.lathe((-.08, 0, -.04), Z, [(.54, 0), (.54, .05)], 40, DARK)
    bu = [(.46, .40), (.14, .60), (-.44, .60), (-.76, .36)]; bo = [(.40, .335), (.10, .40), (-.34, .40), (-.56, .25)]; t.hull(rg(bu, .005) + rg([(x * .995, y * .995) for x, y in bu], .04) + rg(bo, h), None, .008)
    for s in (-1, 1):
        V1 = quer(t.frame((.30, s * .50, .02), V(.32, -s * .20, 0), V(-.02, -s * .13, .5)), s); V1.haft = True; [V1.fuss(u, v)[0].k.bolt(V1.fuss(u, v)[0].at(0, 0), V1.fuss(u, v)[0].n, .013) for u in (-.13, .12) for v in np.linspace(.07, .44, 5)]
        Q = quer(t.frame((-.15, s * .60, .0), X * -s, V(0, -s * .20, .51)), s); Q.haft = True; [Q.fuss(u, .06)[0].k.bolt(Q.fuss(u, .06)[0].at(0, 0), Q.fuss(u, .06)[0].n, .013) for u in np.linspace(-.26, .26, 6)]; [Q.fuss(u, .47)[0].k.bolt(Q.fuss(u, .47)[0].at(0, 0), Q.fuss(u, .47)[0].n, .013) for u in np.linspace(-.19, .19, 5)]; q0 = Q.fuss(0, .30)[0]; q0.box(-.075, .075, -.030, .030, .0, .012, None, .006); q0.box(-.055, .055, -.014, .014, .010, .015, BLACK, 0)
    U = t.frame((0, 0, h), X, Y); U.luke(-.42, .16, -.27, .27, .022, 0); [U.box(a - .03, a + .03, -.30, -.25, .018, .038, None, .004) for a in (-.30, .04)]; t.lathe((.02, -.33, h - .05), Z, [(.062, 0), (.062, .12), (.050, .16), (.034, .185), (.016, .19), (.016, .215), (0, .22)], 18); f.meta['hatch'] = (-.16, 0, h); f.meta['luke'] = [-.13, 0, h + .012, .27, 'eckig', .28, .26]
    t.hull([(x, y, z) for x, b, a, c in ((.38, .345, .035, .46), (.555, .325, .055, .445)) for y in (-b, b) for z in (a, c)], None, .008); [t.box(.50, .575, s * .325 - .014, s * .325 + .014, .055, .445, None, .004) for s in (-1, 1)]; t.box(.50, .580, -.33, .33, .430, .456, None, .004); t.box(.50, .580, -.33, .33, .042, .070, None, .004); t.box(.548, .560, -.31, .31, .07, .43, DARK, 0); [t.bolt((.50, s * .345, z), V(.1, s, 0), .013) for s in (-1, 1) for z in np.linspace(.09, .41, 5)]
    # Walzenblende, Rohrblock mit Schraubdeckel, kurzes 20-mm-Rohr, MG daneben
    f.meta['gun'] = (.50, 0, .25); g = f.rohr; g.lathe((.035, -.295, 0), Y, [(0, 0), (.150, 0), (.158, .012), (.158, .578), (.150, .59), (0, .59)], 30); [g.lathe((.035, y, 0), Y, [(.158, 0), (.165, .003), (.165, .018), (.158, .021)], 30) for y in (-.26, -.03, .235)]
    g.skin([[(.10 + dx, y, z) for y, z in _rund([(.02, -.095), (.21, -.095), (.21, .095), (.02, .095)], .035, 4)] for dx in (0, .20, .205)], None, True, True, (True, True)); g.lathe((.30, .115, .015), X, [(.070, 0), (.070, .05), (.056, .06), (.048, .065)], 22); g.lathe((.30, .115, .015), X, [(.044, .05), (.040, .58), (.034, .60), (.034, .72), (.018, .72), (0, .64)], 20); g.lathe((.30, .165, -.055), X, [(.034, 0), (.034, .035), (.022, .042), (0, .042)], 14)
    g.lathe((.185, -.14, .01), X, [(.030, 0), (.030, .02), (.020, .024)], 14, DARK); mg(g, (.12, -.14, .01), .26, .019); f.meta['muzzle'] = (1.02, .115, .015); f.meta['half'] = 1.95; return f
# ---------------------------------------------------------------- L3/35
def l3(id='it_l3', waffe='mg'):
    """L3/35 nach dem Museumsfoto: flache Bugplatte, geschwungene Kotflügel nur vorn, Kette oben frei, breiter Sehschlitz, vorstehender Waffenerker links"""
    f = neu(id); tc = .60; w = .19; r = .112; wx = [.80, .44, .20, -.04, -.36, -.60, -.84]; k = f.rumpf; q = f.fest; hw = .49
    lauf(f, tc, w, [(wx, r, 'scheibe', .74), ([-1.10], .095, 'scheibe', .74)], (1.24, .49, .265), (-1.44, .46, .20), (), 0, .06, .066, 'band', 18, 'scheibe', 'speichen', zug=0)
    for s in (-1, 1):
        y = s * (tc + w / 2 + .006); ra = r + .05; ya, yb = sorted((y, y - s * .035))
        # langer Längsträger, vorn die Einzelrolle an der Schwinge, dahinter zwei Dreierwagen mit kleinen Wippen, hinten Blattfeder
        q.hull([V(a, yy, z) for a, z in ((.66, .345), (.70, .425), (-.98, .445), (-1.04, .40), (-1.02, .365)) for yy in (ya, yb)], None, .006); [q.bolt((a, y, .395), Y * s, .013, STEEL) for a in np.linspace(-.90, .60, 9)]
        q.hull([V(a, yy, z) for a, z in ((.80 - .045, ra - .03), (.80 + .045, ra - .03), (.80 + .035, ra + .05), (.60, .43), (.54, .36)) for yy in (y - s * .012, y + s * .018)], None, .006); q.lathe((.80, y + s * .016, ra), Y * s, [(.036, 0), (.036, .018), (.02, .028), (0, .028)], 12)
        for c in (.20, -.60):
            q.prism([(c - .285, ra - .025), (c - .28, ra + .045), (c - .05, .345), (c + .05, .345), (c + .28, ra + .045), (c + .285, ra - .025), (c + .05, ra + .04), (c - .05, ra + .04)], min(y, y + s * .022), max(y, y + s * .022), None, .005); [q.lathe((c + a, y + s * .02, b), Y * s, [(.032, 0), (.032, .016), (.018, .026), (0, .026)], 12) for a, b in ((-.24, ra), (.24, ra), (0, .315))]; q.box(c - .06, c + .06, ya, yb, .33, .44, None, .006)
        [q.hull([V(-.62 + a, yy, .475 + b * .016 + abs(a) * -.04 + h) for a in (-.30 + b * .045, 0, .30 - b * .045) for yy in (y - s * .07, y - s * .012) for h in (0, .012)], STEEL, .002) for b in range(5)]; q.box(-.67, -.57, y - s * .08, y, .465, .565, None, .005)
        q.hull([V(a, yy, z) for a, z in ((-1.02, .36), (-1.02, .44), (-1.12, .19), (-1.08, .12)) for yy in (ya, yb)], None, .006); q.hull([V(a, yy, z) for a, z in ((-1.02, .37), (-1.02, .44), (-1.44, .50), (-1.44, .42)) for yy in (ya, yb)], None, .006); q.lathe((-1.44, y, .46), Y * s, [(.045, -.01), (.045, .02), (.026, .032), (0, .032)], 14)
        q.lathe((1.24, s * (tc + w * .38), .49), Y * s, [(.062, 0), (.062, .020), (.045, .040), (.030, .052), (0, .054)], 18); [q.bolt((1.24 + .215 * math.cos(a), s * (tc + w * .33), .49 + .215 * math.sin(a)), Y * s, .010, STEEL) for a in np.linspace(0, 6.283, 13)[:-1]]
        # Staukasten an der Wanne unter dem oberen Kettentrum
        q.box(.10, .92, min(s * .485, s * .655), max(s * .485, s * .655), .47, .665, None, .010); S = quer(q.frame((.51, s * .657, .57), X * -s, Z), s); S.box(-.36, .36, -.075, .085, 0, .008, None, .002); [S.box(a - .02, a + .02, .055, .095, .0, .018, STEEL, .003) for a in (-.24, .24)]; q.box(-1.20, .10, min(s * .48, s * .54), max(s * .48, s * .54), .46, .62, None, .008); q.box(-1.12, .92, s * tc - .035, s * tc + .035, .672, .692, HOLZ, .003)
    # Wanne: niedriges, senkrechtes Bugblech, lange flache Bugplatte
    aus(k, [(-1.62, .36), (-1.50, .29), (1.12, .28), (1.40, .36), (1.505, .42), (1.515, .655), (1.49, .685), (.78, .845), (-1.60, .84), (-1.70, .70)], hw, 24)
    B = k.frame((1.513, 0, .54), Y, Z); B.n = X; reihe(B, [(-.46, .09), (.46, .09)], .105); reihe(B, [(-.46, -.10), (.46, -.10)], .105); k.box(1.51, 1.55, -.06, .06, .50, .60, STEEL, .008); k.box(1.54, 1.60, -.035, .035, .525, .555, STEEL, .006); k.tube([(1.55, -.045, .58), (1.60, -.045, .575), (1.62, 0, .57), (1.60, .045, .575), (1.55, .045, .58)], .014, STEEL, 7)
    G = platte_f(k, (.78, -hw, .845), (.78, hw, .845), (1.49, 0, .685)); G.n = norm(V(.22, 0, 1)); G.haft = False; G.box(-.33, .33, .06, .66, -.002, .010, None, .003); [reihe(G, [(s * .30, .10), (s * .30, .62)], .17, .011) for s in (-1, 1)]; reihe(G, [(-.44, .05), (.44, .05)], .11); [k.tube([(1.46, s * .40, .70), (1.50, s * .40, .74), (1.55, s * .40, .735), (1.565, s * .40, .69), (1.535, s * .40, .665)], .015, DARK, 7) for s in (-1, 1)]
    # Kasten: schräge Stirn, dreieckige Eckbleche, Seiten über den Ketten leicht geneigt
    un = [(.80, .485), (.24, .665), (-.56, .665), (-.62, .60)]; ob = [(.335, .475), (.17, .565), (-.50, .570), (-.54, .53)]; zu, zo = .835, 1.235; rg = lambda l, z: [(x, y, z) for x, y in l] + [(x, -y, z) for x, y in l[::-1]]
    k.skin([rg(un, zu), rg(ob, zo - .012), [(x * .985, y * .985, zo) for x, y, z in rg(ob, zo)]], None, True, False, (True, True))
    F = platte_f(k, (.80, -.485, zu), (.80, .485, zu), (.335, 0, zo)); F.haft = False; T0 = .612; reihe(F, [(-.43, .06), (.43, .06)], .105); [reihe(F, [(s * .45, .06), (s * .45, .56)], .10) for s in (-1, 1)]
    F.box(-.44, .44, .475, .560, -.002, .012, None, .004); F.box(-.405, .405, .494, .542, .010, .014, BLACK, 0); F.box(-.42, .42, .556, .590, .0, .050, None, .006); [F.box(u - .015, u + .015, .490, .548, .008, .030, None, .003) for u in (-.02, .20)]; F.box(.05, .40, .505, .530, .012, .020, SCHEIBE, 0)
    # Waffenerker links: gewölbter Sockel mit Nietkranz, darüber die Schwenkblende
    ex, ey = .50, -.215; bogen_ = lambda R: [(ex + R * .92 * math.cos(a), ey + R * math.sin(a)) for a in np.radians(np.linspace(-90, 90, 15))]
    k.skin([[(x, y, z) for x, y in bogen_(R)] + [(.30, ey + R, z), (.30, ey - R, z)] for R, z in ((.205, .92), (.235, .965), (.235, 1.035), (.222, 1.050))], None, True, True, (True, True), 34); [k.bolt((x, y, 1.0), V(x - ex, y - ey, 0), .012) for x, y in bogen_(.236)[1:-1:2]]; k.hull([(.62, ey - .20, 1.045), (.62, ey + .20, 1.045), (.30, ey - .22, 1.045), (.30, ey + .22, 1.045), (.36, ey - .20, 1.150), (.36, ey + .20, 1.150)], None, .008); k.lathe((.60, ey + .275, .985), norm(V(.4, 0, .46)), [(.05, 0), (.05, .018), (.028, .030), (0, .03)], 16)
    # Seiten: dichte Nietreihen, Sehschlitz, senkrechte Naht
    for s in (-1, 1):
        S = seite(k, (-.56, s * .665, zu), (.24, s * .665, zu), (-.1, s * .568, zo)); S.haft = False; [reihe(S, [(-.36, v), (.38, v)], .085) for v in (.045, .355)]; [reihe(S, [(u, .045), (u * .98, .355)], .080) for u in (-.37, .0, .38)]; [S.k.bolt(S.at(u, v), S.n, .011) for u in (-.19, .19) for v in (.12, .28)]; m = S.at(-s * .19, .22); S.box(-s * .19 - .055, -s * .19 + .055, .19, .225, 0, .014, None, .003); S.box(-s * .19 - .04, -s * .19 + .04, .202, .213, .012, .017, BLACK, 0)
        E = seite(k, (.24, s * .665, zu), (.80, s * .485, zu), (.17 + .08, s * .54, zo - .03)); E.haft = True
        for u, v in [(-.22, .05), (-.11, .05), (.0, .05), (.11, .05), (.20, .05), (-.20, .15), (-.20, .25), (-.10, .27), (.02, .19), (.11, .12)]:
            e, a, b = E.fuss(u, v)
            if (a, b) == (0, 0): k.bolt(e.at(0, 0), e.n, .011)
        k.box(.31, .37, s * .50 - .035, s * .50 + .035, 1.10, 1.155, None, .008); scheinwerfer(k, (.50, s * .525, 1.13), .072, .16)
        # Kotflügel: vorn breit nach unten gezogen, läuft geschwungen in die Eckbleche aus
        pr = [(1.57, .655, .700, .06), (1.50, .735, .708, .03), (1.38, .800, .712, .012), (1.20, .845, .712, .004), (.95, .862, .710, 0), (.70, .862, .702, 0), (.45, .858, .690, 0), (.22, .852, .678, 0)]; o = []
        for x, z, ya_, dr in pr: o.append([(x, s * .487, z - .005 + (.012 if x > .8 else 0)), (x, s * .54, z + .010), (x, s * .63, z + .006), (x, s * (ya_ - .012), z - .012), (x, s * ya_, z - .034), (x, s * (ya_ - .010), z - .036), (x, s * (ya_ - .022), z - .022), (x, s * .63, z - .006), (x, s * .54, z - .002), (x, s * .487, z - .017)])
        k.skin(o, None, True, True, (True, True), 60)
        k.topf((-1.62, s * .60, .955), (-.92, s * .60, .955), .068, AUSP); k.lathe((-1.62, s * .60, .955), -X, [(.045, 0), (.050, .02), (.050, .14), (.040, .14), (.036, .02), (0, .02)], 16, DARK); k.tube([(-.92, s * .60, .955), (-.80, s * .60, .94), (-.72, s * .52, .90)], .026, AUSP, 8); [k.lathe((x, s * .60, .955), X, [(.068, 0), (.076, .003), (.076, .022), (.068, .025)], 18, None) for x in (-1.48, -1.06)]; ersatzrolle(f, k, (-.76, s * .665, 1.02), .085, (0, 1, 0)) if s < 0 else k.box(-.84, -.62, .54, .68, .86, 1.04, None, .010)
    # Dach: zwei leicht gewölbte Klappdeckel nebeneinander, Griffknöpfe, Bänder
    for s in (-1, 1): k.hull([(x, s * y, z) for x, y, z in [(-.46, .03, zo), (.24, .03, zo), (.24, .49, zo), (-.46, .50, zo), (-.44, .045, zo + .022), (.22, .045, zo + .022), (.22, .47, zo + .022), (-.44, .48, zo + .022), (-.30, .15, zo + .034), (.10, .15, zo + .034), (.10, .36, zo + .034), (-.30, .36, zo + .034)]], None, .003); k.lathe((-.10, s * .26, zo + .032), Z, [(.075, 0), (.075, .012), (.05, .016), (.046, .034), (.030, .046), (0, .048)], 20); [k.rod((-.47, s * y - .05, zo + .012), (-.47, s * y + .05, zo + .012), .016, None, 8) for y in (.14, .38)]; k.bolts((-.42, s * .06, zo + .020), (.20, s * .06, zo + .020), 6, Z, .009); k.bolts((-.42, s * .46, zo + .020), (.20, s * .46, zo + .020), 6, Z, .009)
    # Heck: langer Motorkasten, Lamellen, Kühlerdeckel, Rückwand mit Klappe
    k.hull(spiegel([(-.56, .50, .83), (-.56, .47, 1.13), (-1.46, .44, 1.03), (-1.68, .46, .88), (-1.70, .48, .80)]), None, .012); D = k.frame((-1.0, 0, 1.081), V(1, 0, .111), Y); D.n = norm(V(-.111, 0, 1)); D.haft = True; [D.gitter(-.16, .36, s * .215 - .19, s * .215 + .19, 9, .022) for s in (-1, 1)]; D.haft = False; D.bolts((-.46, -.42), (.42, -.42), 9, .011); D.bolts((-.46, .42), (.42, .42), 9, .011)
    k.lathe((-1.34, 0, 1.040), V(-.111, 0, 1), [(.14, 0), (.14, .016), (.11, .028), (0, .032)], 26); H = k.frame((-1.66, 0, .60), Y, Z); H.n = -X; H.haft = True; H.luke(-.24, .24, -.10, .12, .016); H.haft = False; k.bolts((-1.69, -.42, .76), (-1.69, .42, .76), 9, -X, .012)
    for s in (-1, 1): S = seite(k, (-1.68, s * .47, .86), (-.60, s * .49, .86), (-1.0, s * .455, 1.07)); S.haft = False; reihe(S, [(-.45, .06), (.45, .10)], .10, .011)
    k.rod((-1.68, 0, .50), (-1.84, 0, .50), .026, STEEL); k.lathe((-1.84, 0, .455), Z, [(.05, 0), (.05, .09), (0, .10)], 12, STEEL); f.meta['hook'] = [-1.86, .50]; k.antenne((.02, .52, zo), 1.15)
    f.meta['turret'] = (.60, ey, 1.115); t = f.turm; t.box(-.10, .0, -.14, .14, -.055, .055, None, .015); g = f.rohr; f.meta['gun'] = (.0, 0, 0); g.ball((-.01, 0, 0), (.075, .145, .070), None, 20)
    if waffe == 'mg':
        for y in (-.062, .062): g.lathe((.03, y, 0), X, [(.044, 0), (.044, .05), (.034, .065), (.030, .10)], 14); mg(g, (.10, y, 0), .36, .021)
        f.meta['muzzle'] = (.46, -.062, 0); f.meta['muzzle2'] = (.46, .062, 0)
    elif waffe == 'solo':
        g.box(.05, .068, -.13, .13, -.075, .115, None, .012); [g.bolt((.068, a, b), X, .010) for a in (-.105, .105) for b in (-.05, .09)]; g.lathe((.06, 0, 0), X, [(.036, 0), (.036, .20), (.026, .22), (.022, .50), (.016, 1.02), (.030, 1.03), (.032, 1.19), (.022, 1.20), (.011, 1.20), (.011, 1.12), (0, 1.12)], 16, (.075, .074, .072, .55)); [g.box(1.11 + i * .045, 1.13 + i * .045, -.034, .034, -.034, .034, STEEL, .003) for i in range(3)]; f.meta['muzzle'] = (1.28, 0, 0)
    else:
        g.lathe((.05, 0, 0), X, [(.055, 0), (.055, .30), (.042, .32), (.040, .74), (.058, .76), (.058, .90), (.040, .92), (.026, .92), (.026, .80), (0, .80)], 18, (.09, .085, .08, .5)); g.rod((.10, .055, .035), (.86, .045, .035), .012, STEEL, 8); g.box(.84, .95, -.02, .02, .058, .10, STEEL, .006); f.meta['muzzle'] = (.97, 0, 0)
        k.lathe((-1.50, -.30, 1.17), Y, [(0, 0), (.09, .01), (.14, .05), (.14, .55), (.09, .59), (0, .60)], 24); [k.box(-1.58, -1.42, y - .018, y + .018, 1.01, 1.32, STEEL, .004) for y in (-.16, .16)]; k.tube([(-1.50, .30, 1.17), (-1.28, .42, 1.14), (-.66, .44, 1.15), (-.54, .40, 1.22)], .016, DARK, 7)
    f.meta['luke'] = [round(-.10 - .60, 3), round(.26 - ey, 3), round(zo + .040 - 1.115, 3), .22, 'eckig', .33, .21]; f.meta['hatch'] = (-.70, .26 - ey, zo - 1.115 + .01); return f
def it_l3(): return l3()
def it_l3s(): return l3('it_l3s', 'solo')
def it_l3f(): return l3('it_l3f', 'flamm')
# ---------------------------------------------------------------- Trattore pesante Breda
def it_breda():
    """Schwerer Schlepper Breda: gerundete Haube, geschwungene Kotflügel, Doppelkabine mit Türen, Bretterpritsche, Plane auf Spriegeln, Seilwinde"""
    return _breda_wagen()
def _plane(k, x0, x1, b, zu, zo, felder, col=PLANE, hinten=True, durch=.040):
    """Plane über Spriegeln: zwischen den Bögen durchhängend, Seiten straff bis zur Bordwand, unten umgenäht und verschnürt"""
    n = felder * 6; xs = np.linspace(x0, x1, n + 1); R = []
    def q(b, zo): return [(-b, zu), (-b, zu + (zo - zu) * .30), (-b + .004, zu + (zo - zu) * .55)] + [(-b + .30 - .296 * math.cos(a), zo - .27 + .25 * math.sin(a)) for a in np.linspace(.15, 1.45, 6)] + [(-b * .35, zo), (0, zo + .015)]
    for i, x in enumerate(xs):
        t = i % 6 / 6; d = durch * math.sin(math.pi * t) ** .8; p = q(b - d * .30, zo - d); p = p + [(-y, z) for y, z in p[-2::-1]]; R.append([(x, y + .006 * math.sin(9 * z + 3 * x) * (z < zo - .2), z + (.012 * math.sin(x * 11 + y * 4) if t else 0)) for y, z in p])
    k.skin(R, col, False, True, (False, False), 70); k.skin([[(x, y * .984, z - .016) for x, y, z in r] for r in R[::-1]], shade(col, .50), False, True, (False, False), 70)
    for x in xs[::6]: p = [(y * 1.004, z + .006) for _, y, z in R[int(round((x - x0) / (x1 - x0) * n))]]; k.tube([(x, y, z) for y, z in p], .014, shade(col, .86), 6)
    for s in (-1, 1):
        k.tube([(x, s * (b + .004), zu + .02 + .006 * math.sin(x * 17)) for x in xs], .013, shade(col, .80), 6)
        for x in xs[3::6]: k.rod((x, s * (b + .010), zu + .05), (x + .03, s * (b + .014), zu - .13), .007, (0.16, .13, .08, 1), 5); k.lathe((x, s * (b + .004), zu + .05), Y * s, [(.018, 0), (.018, .006), (.008, .007)], 10, STEEL)
    if hinten:
        r = R[0] if abs(x0) > abs(x1) else R[-1]; xe = r[0][0]; m = [(xe - .01, y, z) for _, y, z in r]; [k.tri(m[i], m[i + 1], (xe - .02, 0, zu + .4), V(-1, 0, 0), shade(col, .93)) for i in range(len(m) - 1)]; k.tri(m[-1], m[0], (xe - .02, 0, zu + .4), V(-1, 0, 0), shade(col, .93)); [k.tube([(xe - .03, y, zu + .02), (xe - .035, y, zo - .10)], .012, shade(col, .78), 6) for y in (-.30, .30)]; k.box(xe - .032, xe - .024, -.24, .24, zo - .52, zo - .30, SCHEIBE, .004)
def _breda_wagen():
    m = dict(rad=(.60, .28, (1.62, -1.50), 1.84, .56, 10), zr=.98, rb=.42, hinten=-2.60, xr=2.36, xc=1.10, zb=1.06, front=(.42, 1.80), stirn=(.60, 1.88), B=1.0, schlitze=13, zs=.86, lampe=(.72, 1.38), tritt=.76, kab=-.16, tuer=.60)
    ac.KEINE_SCHEIBE = True; f, k = wagen('it_breda', m); ac.KEINE_SCHEIBE = False; B = m['B']; xi = m['xc'] - .20; zo = m['stirn'][1] + .045; xk = m['kab']; zu = m['zb'] - .06; f.meta['seats'] = []; f.meta.pop('beifahrer', None)
    # stehende, leicht geneigte Scheibe mit zwei Feldern, Wischer, Spiegel
    W = k.frame((xi - .02, 0, zo - .01), Y, V(-.10, 0, .60)); W.n = norm(V(.60, 0, .10)); hs_ = .50
    for s in (-1, 1): e = B * .465; W.box(s * e - e + .04, s * e + e - .04, .04, hs_, -.004, .004, SCHEIBE, 0); W.rahmen(s * e - e + .012, s * e + e - .012, .012, hs_ + .03, .032, .022); W.k.rod(W.at(s * e, hs_ - .01, .014), W.at(s * e - .16, .16, .014), .006, BLACK, 5)
    k.lathe((xi - .02, -B - .16, zo + .26), V(-1, 0, 0), [(0, 0), (.080, .004), (.086, .012), (.078, .016), (0, .016)], 18, SCHEIBE); k.tube([(xi - .02, -B + .01, zo + .10), (xi, -B - .10, zo + .16), (xi, -B - .16, zo + .26)], .009, STEEL, 6)
    # zweite Reihe: Seitenwände mit geschwungenem Türausschnitt, Trennwand, Bank
    xh = -1.02; zt = zo - .30; pr = [(xh, zu), (xk + .01, zu), (xk + .01, zo - .04)] + [(xk - .06 - .52 * t, zo - .04 - (zo - .04 - zt) * math.sin(math.pi * min(1, t * 1.8) / 2) ** 2) for t in np.linspace(.05, 1, 9)] + [(xh + .16, zt + .02), (xh + .08, zt + .14), (xh, zo - .04)]
    for s in (-1, 1):
        k.prism(pr, min(s * (B - .028), s * B), max(s * (B - .028), s * B), None, .004); k.tube([(x, s * (B - .014), z + .004) for x, z in pr[2:]], .018, None, 8); S = quer(k.frame(((xk + xh) / 2, s * (B + .001), (zu + zt) / 2), X, Z), s); q = (xk - xh) / 2 - .09; S.rahmen(-q, q * .92, -(zt - zu) / 2 + .04, (zt - zu) / 2 - .03, .008, .006); S.box(-q + .06, -q + .20, .04, .062, .012, .030, STEEL, .005); [S.box(q * .92 - .02, q * .92 + .05, z - .02, z + .02, 0, .02, STEEL, .004) for z in (-.14, .12)]
        [k.rod((x, s * (B - .02), zo - .10), (x, s * (B - .02), zo + .52), .017, STEEL, 8) for x in (xi - .10, xk + .01, xh + .02)]
    k.box(xh, xk, -B + .02, B - .02, zu, zu + .03, DARK, .004); k.box(xh - .03, xh, -B, B, zu, zo + .02, None, .006); [polster(k, xh + .36, y, zu + .40, B * .60) for y in (-B * .63, 0, B * .63)]
    # Verdeck der Kabine
    _plane(k, xi - .02, xh - .02, B - .005, zo + .36, zo + .64, 3, PLANE, False, .022)
    # Pritsche: Bretterboden, Bordwände mit Brettern und Beschlägen, Bänke
    x0, x1, b = -2.62, xh - .06, 1.06; z = 1.34; nb = 11
    for i in range(nb): y0 = -b + i * 2 * b / nb; t = .86 + .28 * ((i * 37 % 11) / 10); k.box(x0, x1, y0 + .004, y0 + 2 * b / nb - .004, z - .05, z, tuple(c * t for c in BRETT) + (1,), .005)
    [k.box(x - .045, x + .045, -b + .06, b - .06, z - .20, z - .05, DARK, .006) for x in (-2.45, -1.95, -1.50, -1.15)]; [k.box(x0 + .02, x1, s * .42 - .05, s * .42 + .05, z - .34, z - .19, DARK, .006) for s in (-1, 1)]
    def wand(p0, p1, o):
        F = k.frame(p0, V(*p1) - V(*p0), Z); F.n = V(*o); L = np.linalg.norm(V(*p1) - V(*p0))
        for i in range(4): F.box(.006, L - .006, .005 + i * .125, .125 + i * .125, -.014, .014, tuple(c * (.95 + .10 * ((i * 7 + 3) % 4) / 3) for c in IT[:3]) + (1,), .005)
        F.box(0, L, .500, .524, -.020, .020, None, .005)
        for u in np.linspace(.12, L - .12, 3 if L < 1.8 else 4): F.box(u - .028, u + .028, -.06, .505, .013, .026, None, .004); [F.k.bolt(F.at(u, v, .026), F.n, .012, STEEL) for v in (.06, .19, .31, .44)]; F.k.rod(F.at(u - .05, -.02, .02), F.at(u + .05, -.02, .02), .018, STEEL, 8)
        return F
    for s in (-1, 1): wand((x1, s * b, z), (x0, s * b, z), (0, s, 0)); k.box(x0 + .12, x1 - .04, min(s * .62, s * .98), max(s * .62, s * .98), z + .30, z + .345, BRETT + (1,), .006); [k.box(x - .02, x + .02, s * .66 - .02, s * .66 + .02, z, z + .30, STEEL, .004) for x in (-2.35, -1.85, -1.35)]
    wand((x0, -b, z), (x0, b, z), (-1, 0, 0)); k.box(x1, x1 + .02, -b, b, z - .04, z + .52, None, .006); [k.rod((x0 - .03, s * b, z + .40), (x0 - .03, s * (b - .10), z + .40), .016, STEEL, 8) for s in (-1, 1)]; heck(k, x0 - .026, z + .24, b)
    _plane(k, x0 + .02, x1 + .01, b - .005, z + .50, 2.56, 3, PLANE, True)
    # hintere Kotflügel, Seilwinde, Haken, Kanister, Werkzeug, Tank
    ac.kotfluegel(k, -1.50, .60, .70, 1.16, 22, 158, None, 14, .09)
    k.lathe((-2.40, -.30, 1.02), Y, [(.15, 0), (.15, .02), (.085, .03), (.085, .57), (.15, .58), (.15, .60)], 24, STEEL); [k.lathe((-2.40, -.25 + i * .062, 1.02), Y, [(.085, 0), (.104, .016), (.104, .046), (.085, .060)], 18, DARK) for i in range(8)]; [k.box(-2.52, -2.28, y - .02, y + .02, .86, 1.12, DARK, .006) for y in (-.34, .34)]; k.rod((-2.55, 0, .92), (-2.80, 0, .92), .050, STEEL); k.lathe((-2.80, 0, .85), Z, [(.07, 0), (.07, .13), (0, .14)], 14, STEEL); k.tube([(-2.80, -.05, .99), (-2.86, 0, 1.03), (-2.80, .05, .99)], .014, STEEL, 7); f.meta['hook'] = [-2.80, .92]
    k.box(-.80, -.12, -.96, -.62, .66, .96, None, .03); k.lathe((-.30, -.97, .86), -Y, [(.05, 0), (.05, .03), (0, .035)], 14, STEEL); [k.box(x - .02, x + .02, -.975, -.61, .65, .97, DARK, .004) for x in (-.66, -.26)]
    T = quer(k.frame((-1.86, b + .030, z + .25), X, Z), 1); T.werkzeug('spaten', -.42, 0, .95); T2 = quer(k.frame((-1.86, -b - .030, z + .25), X, Z), -1); T2.werkzeug('axt', -.42, 0, .90)
    f.meta['open'] = True; ys_ = B * .47; zs = zu + .42; f.meta['seats'] = [[xk + .38, ys_, zs], [xk + .38, -ys_, zs]] + [[xh + .38, y, zs] for y in (.58, 0, -.58)] + [[-1.45 - .62 * i, s * .78, z + .36, 1.571 * -s] for i in range(2) for s in (-1, 1)]; f.meta['half'] = 2.9; return f
ALLE = [it_m11, it_semo, it_l6, it_l3, it_l3s, it_l3f, it_breda]
if __name__ == '__main__':
    import sys
    for fn in ALLE:
        if len(sys.argv) > 1 and fn.__name__ not in sys.argv: continue
        f = fn(); f.verschatten(); print(f.id, f.schreiben(neun.ORT), f.meta.get('half'), f.meta.get('muzzle'), flush=True)
