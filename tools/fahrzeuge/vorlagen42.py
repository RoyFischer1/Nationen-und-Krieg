"""Universal Carrier und StuG III Ausf. B, neu nach den Vorlagen des Spielers (Fotos fertiger Modelle), ohne Embleme"""
from italien2 import *
from teile import kotfluegel
from fremd import lauf, UKB
from de_panzer import _pz3wanne
BLECH = .012
def wand(k, a, b, c, d, innen, th=.014, col=None):
    """ebenes Blech durch vier Punkte, Dicke nach innen"""
    P = [V(*p) for p in (a, b, c, d)]; n = norm(np.cross(P[1] - P[0], P[3] - P[0])); n = n if n @ (V(*innen) - P[0]) > 0 else -n; k.hull(P + [p + n * th for p in P], col, .003); return -n
def nietung(k, a, b, n, abst=.085, r=.0105): a, b = V(*a), V(*b); k.bolts(a, b, max(2, int(round(np.linalg.norm(b - a) / abst)) + 1), n, r)
def feder(k, a, b, r, wd=.0125, gang=7):
    """Schraubenfeder um die Strecke a-b mit Führungsstange und Tellern"""
    a, b = V(*a), V(*b); u = norm(b - a); p = norm(np.cross(u, Y)); q = np.cross(u, p); L = np.linalg.norm(b - a); k.tube([a + u * L * t + (p * math.cos(w) + q * math.sin(w)) * r for t, w in ((i / (gang * 10), i * 2 * math.pi / 10) for i in range(gang * 10 + 1))], wd, None, 6); k.rod(a, b, r * .42, STEEL, 10); [k.lathe(e - u * .008, u, [(0, 0), (r * 1.25, 0), (r * 1.25, .016), (0, .016)], 16) for e in (a, b)]
def uk_carrier():
    """Universal Carrier Mk I: Wanne zwischen den Ketten, hinten breite Kästen über den Ketten, in der Mitte der Motor, vorn rechts der Fahrer, links das Bren-MG im vorgezogenen Erker"""
    f = Fahrzeug('uk_carrier', UKB); tc = .90; w = .245; r = .25; rz = r + .05; xs = (.62, .06, -.66)
    lauf(f, tc, w, [(xs, r, 'speichen', .84)], (-1.42, .50, .235), (1.40, .52, .225), (), 0, .08, .082, 'band', 20, 'speichen', 'speichen')
    q = f.fest
    for s in (-1, 1):  # Laufwerk: vorn Doppelwagen mit zwei Federn am Dreiecksträger, hinten Einzelrolle
        y = s * (tc + .150); a, b = min(y, y - s * .05), max(y, y - s * .05); ob = .755
        q.prism([(.34 - .11, ob - .02), (.34 + .11, ob - .02), (.34 + .055, .44), (.34 - .055, .44)], a, b, None, .008); q.lathe((.34, y, ob - .10), Y * s, [(.055, -.01), (.055, .02), (.034, .034), (0, .034)], 16); q.lathe((.34, y, .46), Y * s, [(.070, -.02), (.070, .022), (.040, .038), (0, .038)], 18)
        q.prism([(.06, rz - .032), (.06, rz + .032), (.30, .50), (.38, .50), (.62, rz + .032), (.62, rz - .032), (.36, .42), (.32, .42)], a, b, None, .006)
        for x, e in ((.62, 1), (.06, -1)): feder(q, (.34 + e * .06, y + s * .012, .70), (x - e * .02, y + s * .012, rz + .10), .040)
        q.prism([(-.30, ob - .02), (-.12, ob - .02), (-.16, .50), (-.24, .50)], a, b, None, .008); q.lathe((-.20, y, .55), Y * s, [(.062, -.02), (.062, .022), (.036, .036), (0, .036)], 18); q.prism([(-.66, rz - .034), (-.66, rz + .034), (-.22, .59), (-.16, .54), (-.20, .49)], a, b, None, .006); feder(q, (-.25, y + s * .012, .70), (-.62, y + s * .012, rz + .10), .040)
        for x in xs: q.lathe((x, y, rz), Y * s, [(.046, -.02), (.046, .012), (.028, .030), (0, .030)], 14)
        q.rod((.34, s * .70, ob - .10), (.34, y, ob - .10), .030, STEEL); q.rod((-.20, s * .70, .55), (-.20, y, .55), .030, STEEL)
    k = f.rumpf; hw = .755
    # Wanne, Bug mit gerundeter Querplatte
    k.prism([(-1.66, .40), (-1.60, .34), (1.30, .34), (1.58, .42), (1.74, .56), (1.765, .66), (1.72, .745), (1.64, .775), (1.05, .80), (1.05, .60), (-1.66, .60)], -hw, hw, None, .010)
    for z, x, n in ((.70, 1.752, V(1, 0, .35)), (.50, 1.665, V(.6, 0, -.6))): nietung(k, (x, -hw + .06, z), (x, hw - .06, z), n, .11, .012)
    for s in (-1, 1): schaekel(k, 1.76, s * .52, .52, .045)
    kotfluegel(k, [(-1.84, .56), (-1.66, .76), (-1.2, .80), (1.05, .80), (1.42, .805), (1.68, .735), (1.82, .60)], .735, tc + w / 2 + .045, loop=f.loop, luft=.045)
    for s in (-1, 1):
        for x0, x1 in ((.95, 1.40),): nietung(k, (x0, s * .80, .812), (x1, s * .80, .812), Z, .09, .009)
    m = (.4, 0, 1.1); ob = 1.385; yh = .945; xs_ = .335; xh = -1.625
    # hintere Seitenwände über den Ketten
    for s in (-1, 1):
        n = wand(k, (xs_, s * yh, .80), (xh, s * yh, .80), (xh - .02, s * yh, ob), (xs_, s * yh, ob), (0, 0, 1.1)); [nietung(k, (xs_ - .035, s * yh, z), (xh + .02, s * yh, z), n) for z in (.835, ob - .035)]; [nietung(k, (x, s * yh, .90), (x, s * yh, ob - .09), n) for x in (xs_ - .035, -.60, xh + .035)]
        k.box(xh - .02, xs_, min(s * (yh - .035), s * (yh + .004)), max(s * (yh - .035), s * (yh + .004)), ob - .006, ob + .010, None, .003)  # Randwinkel
        k.box(xh, xs_, min(s * .74, s * yh), max(s * .74, s * yh), .795, .812, None, .003); wand(k, (xs_, s * .74, .80), (xs_, s * yh, .80), (xs_, s * yh, ob), (xs_, s * .74, ob), (0, s * .8, 1)); nietung(k, (xs_ + .001, s * .79, .86), (xs_ + .001, s * .79, ob - .05), X, .10); wand(k, (xh, s * .74, .60), (xh, s * .74, .80), (xs_, s * .74, .80), (xs_, s * .74, .60), (0, 0, .7))
    # Heck: Platte, Ablage mit Planenrolle, Werkzeugkasten, Kupplung
    n = wand(k, (xh, -yh, .80), (xh, yh, .80), (xh - .02, yh, ob), (xh - .02, -yh, ob), (0, 0, 1)); [nietung(k, (xh - .008, -yh + .04, z), (xh - .008, yh - .04, z), n) for z in (.90, ob - .035)]; [nietung(k, (xh - .01, y, .93), (xh - .015, y, ob - .08), n) for y in (-yh + .04, 0, yh - .04)]
    k.box(-1.92, xh + .01, -.70, .70, .775, .795, None, .004); k.box(-1.92, -1.90, -.70, .70, .795, .835, None, .004); [k.hull([(-1.90, s * .69, .775), (-1.64, s * .69, .775), (-1.64, s * .69, .60), (-1.90, s * .675, .775), (-1.64, s * .675, .775), (-1.64, s * .675, .60)], None, .002) for s in (-1, 1)]
    PL_ = (.052, .058, .030, 1); GURT = (.16, .10, .055, 1); rng = np.random.default_rng(4)
    ringe = []
    for i in range(23):
        t = i / 22; y = -.60 + 1.20 * t; b = [abs(t - g) for g in (.16, .5, .84)]; e = .108 * (1 - .16 * max(0, 1 - min(b) / .035)) * (1 + .03 * math.sin(i * 2.3)); ringe.append([(-1.775 + e * (1 + .05 * math.sin(3 * w_ + i)) * math.cos(w_), y, .905 + e * .95 * (1 + .04 * math.sin(4 * w_ + i * 1.7)) * math.sin(w_)) for w_ in np.linspace(0, 2 * math.pi, 19)[:-1]])
    k.skin(ringe, PL_, True, True, (True, True), 60); [k.lathe((-1.775, s * .60, .905), Y * s, [(.095, 0), (.080, .004), (.070, -.012), (.052, .003), (.038, -.010), (.018, .002), (0, 0)], 18, PL_) for s in (-1, 1)]
    for t in (.16, .5, .84): k.lathe((-1.775, -.60 + 1.2 * t - .016, .905), Y, [(.100, 0), (.104, .003), (.104, .029), (.100, .032)], 20, GURT); k.box(-1.90, -1.875, -.60 + 1.2 * t - .02, -.60 + 1.2 * t + .02, .89, .93, STEEL, .004)
    H = k.frame((-1.665, 0, .60), Y, Z); H.n = V(-1, 0, 0); H.box(-.46, .46, -.10, .10, 0, .03, None, .006); H.werkzeug('spaten', -.42, .045, .82); H.werkzeug('stange', -.40, -.045, .8); H.box(-.44, -.36, -.03, .03, .03, .07, STEEL); k.rod((-1.66, 0, .44), (-1.84, 0, .44), .028, STEEL); k.lathe((-1.86, 0, .44), Z, [(.05, -.012), (.05, .012), (.026, .012), (.026, -.012), (.05, -.012)], 16, STEEL)
    for s in (-1, 1): k.lampe((-1.64, s * .82, .90), .035, None, .04)
    # Mannschaftsraum: Trennwände, Motorkasten mit Deckeln, Schott
    zb = 1.21; k.box(-1.60, .30, -.285, .285, .60, zb, None, .02); [wand(k, (xh + .01, s * .30, .60), (.32, s * .30, .60), (.32, s * .30, ob), (xh + .01, s * .30, ob), (0, 0, 1), .010) for s in (-1, 1)]; [nietung(k, (xh + .05, s * .301, ob - .03), (.28, s * .301, ob - .03), Y * s, .11, .009) for s in (-1, 1)]
    D = k.frame((-.65, 0, zb), X, Y); D.haft = False; D.luke(-.86, -.30, -.25, .25, .014); D.luke(-.26, .30, -.25, .25, .014); D.gitter(.38, .86, -.22, .22, 9)
    wand(k, (.32, -yh, .80), (.32, yh, .80), (.32, yh, ob), (.32, -yh, ob), (0, 0, 1), .012); k.box(.300, .345, -yh, yh, ob - .004, ob + .014, None, .003); [nietung(k, (.334, -yh + .05, z), (.334, yh - .05, z), X, .10, .009) for z in (ob - .04,)]
    k.box(-1.58, .28, -yh + .03, yh - .03, .60, .625, None, .004)  # Boden
    for s in (-1, 1): k.box(-1.50, -.10, min(s * .52, s * .92), max(s * .52, s * .92), .80, .87, LEATHER, .02); k.box(-1.52, -.08, min(s * .50, s * .93), max(s * .50, s * .93), .775, .80, None, .004)
    # Bren-MG in der Halterung, Boys-Panzerbüchse und Munitionskästen auf dem Motorkasten
    G = (.030, .031, .030, .5)
    def bren(x, y, z, gier=0):
        n0 = Kit(f.paint); n0.box(-.26, .06, -.024, .024, -.035, .035, G, .008); n0.hull([(-.26, -.02, .02), (-.26, .02, .02), (-.26, -.02, -.03), (-.26, .02, -.03), (-.52, -.018, -.005), (-.52, .018, -.005), (-.52, -.018, -.11), (-.52, .018, -.11)], WOOD, .008); n0.rod((.06, 0, .006), (.46, 0, .006), .013, G, 10); n0.rod((.46, 0, .006), (.53, 0, .006), .012, G, 10, .021); n0.rod((.04, 0, -.024), (.36, 0, -.018), .009, G, 8); n0.tube([(-.10, 0, .035), (-.09, 0, .10), (-.05, 0, .16), (.02, 0, .20)], .014, G, 6); n0.box(-.115, .005, -.013, .013, .035, .17, G, .006); n0.rod((-.20, 0, -.03), (-.23, 0, -.12), .014, WOOD, 8); n0.rod((.10, 0, .02), (.10, -.05, .07), .009, WOOD, 6); [n0.rod((.36, 0, -.01), (.06, s * .035, -.05), .007, G, 6) for s in (-1, 1)]
        c, sn = math.cos(gier), math.sin(gier); k.merge(n0, np.array([[c, -sn, 0], [sn, c, 0], [0, 0, 1]]), (x, y, z))
    k.rod((-.95, -.30, ob), (-.95, -.30, ob + .10), .020, STEEL); k.lathe((-.95, -.30, ob), Z, [(.045, 0), (.045, .014), (0, .014)], 14); bren(-.90, -.30, ob + .13, -.35)
    n1 = Kit(f.paint); n1.rod((-.10, 0, 0), (.92, 0, 0), .017, G, 10, .013); n1.lathe((.92, 0, 0), X, [(0, 0), (.026, 0), (.026, .07), (.013, .07)], 12, G); n1.box(-.42, -.02, -.028, .028, -.03, .03, G, .008); n1.box(-.66, -.42, -.024, .024, -.07, .025, (.055, .045, .03, 1), .012); n1.box(-.26, -.16, -.018, .018, .03, .15, G, .006); n1.rod((-.38, 0, -.03), (-.41, 0, -.13), .015, (.055, .045, .03, 1), 8); k.merge(n1, np.array([[.995, .08, 0], [-.08, .995, 0], [0, 0, 1]]), (-.70, .10, zb + .10)); [k.box(x - .02, x + .02, .05, .16, zb, zb + .085, WOOD, .006) for x in (-1.02, -.15)]
    OL = (.075, .078, .042, 1)
    for x, y in ((-1.36, .12), (-1.36, -.12)): k.box(x - .11, x + .11, y - .085, y + .085, zb + .014, zb + .20, OL, .012); k.tube([(x - .04, y, zb + .20), (x - .04, y, zb + .225), (x + .04, y, zb + .225), (x + .04, y, zb + .20)], .006, STEEL, 5); k.box(x - .113, x + .113, y - .088, y + .088, zb + .165, zb + .178, OL, .002)
    for s, x in ((1, -.55), (1, -1.15), (-1, -.40)): k.hull([(x + a, s * .72 + b, z) for z, e in ((.87, 1), (1.02, 1.04), (1.08, .8)) for a in (-.15 * e, .15 * e) for b in (-.11 * e, .11 * e)], (.115, .098, .058, 1), .03)
    # vorderer Kampfraum: schmalere Seitenwände, Fahrerplatte rechts, MG-Erker links
    zf = 1.355; xv = 1.115
    for s in (-1, 1):
        xe = xv if s > 0 else 1.30; n = wand(k, (.33, s * .80, .80), (xe, s * hw, .80), (xe - .03, s * (hw - .02), zf - .03), (.33, s * .80, ob - .02), (.6, 0, 1.1)); nietung(k, (.37, s * .802, .845), (xe - .04, s * (hw + .004), .845), n); nietung(k, (.37, s * .797, ob - .055), (xe - .06, s * (hw - .012), zf - .065), n); nietung(k, (xe - .055, s * (hw + .001), .90), (xe - .07, s * (hw - .012), zf - .10), n)
    n = wand(k, (xv, .02, .80), (xv, hw, .80), (xv - .06, hw - .02, zf - .03), (xv - .06, .02, zf - .03), (.3, 0, 1)); [nietung(k, (xv - .006, .05, .845), (xv - .006, hw - .04, .845), n), nietung(k, (xv - .052, .05, zf - .065), (xv - .052, hw - .05, zf - .065), n)]
    F = k.frame((xv - .035, .42, 1.17), Y, V(-.10, 0, 1)); F.n = V(1, 0, .10); F.haft = False; klappe(F, -.17, .17, -.085, .085, .018, 'u', False); F.box(-.11, .11, -.012, .012, .018, .021, DARK, 0); klappe(F, -.12, .02, -.29, -.19, .014, 'v')
    # Erker
    xg = 1.345; g0, g1 = -hw, .02
    n = wand(k, (xg, -.60, .80), (xg, -.08, .80), (xg - .05, -.08, zf + .03), (xg - .05, -.60, zf + .03), (.5, -.3, 1)); nietung(k, (xg - .003, -.57, .845), (xg - .003, -.11, .845), n); nietung(k, (xg - .046, -.57, zf - .005), (xg - .046, -.11, zf - .005), n)
    nl = wand(k, (xg, -.60, .80), (1.27, -hw, .80), (1.24, -hw + .02, zf - .01), (xg - .05, -.60, zf + .03), (.5, 0, 1)); nr = wand(k, (xg, -.08, .80), (xv, .03, .80), (xv - .06, .03, zf + .03), (xg - .05, -.08, zf + .03), (.8, -.4, 1)); nietung(k, (xg - .05, -.055, .86), (xg - .09, -.055, zf - .02), nr, .10); nietung(k, (xg - .025, -.63, .86), (xg - .06, -.63, zf - .02), nl, .10)
    F = k.frame((xg - .022, -.34, 1.08), Y, V(-.09, 0, 1)); F.n = V(1, 0, .09); F.haft = False; F.box(-.15, .15, -.10, .13, 0, .012, None, .004); F.box(-.10, .10, -.055, .085, .012, .014, DARK, 0); [F.box(e * .13 - .012, e * .13 + .012, -.09, .12, .012, .030, None, .003) for e in (-1, 1)]; F.box(-.14, .14, .115, .135, .010, .034, None, .003)
    # Netzbündel auf dem Bugblech, Wartungsklappe, Scheinwerfer
    k.skin([[(1.50 + (.062 + .012 * math.sin(5 * w_ + i)) * math.cos(w_) * e, -.56 + .36 * i / 8, .838 + (.050 + .010 * math.sin(4 * w_ + i * 2)) * math.sin(w_) * e) for w_ in np.linspace(0, 2 * math.pi, 15)[:-1]] for i, e in enumerate((.35, .85, 1.05, .95, 1.1, .92, 1.06, .8, .3))], (.070, .066, .038, 1), True, True, (True, True), 60)
    k.hull([(xv + .02, .14, .80), (xv + .02, .62, .80), (1.46, .14, .80), (1.46, .62, .80), (xv + .02, .14, .915), (xv + .02, .62, .915), (1.42, .16, .815), (1.42, .60, .815)], None, .006); F = k.frame((1.28, .38, .868), V(1, 0, -.33), Y); F.n = norm(V(.33, 0, 1)); F.haft = False; nietung(k, (1.40, .18, .826), (1.40, .58, .826), F.n, .10, .009); F.box(-.10, .06, -.18, .18, 0, .012, None, .004)
    k.lampe((1.50, -.90, .90), .070, None, .10)
    # Fahrerplatz: Lenkrad, Sitze, Armaturenbrett
    for y in (-.36, .40): k.box(.46, .84, y - .21, y + .21, .66, .76, LEATHER, .03); k.box(.40, .47, y - .21, y + .21, .76, 1.10, LEATHER, .03)
    k.tube([(.965 + .10 * math.sin(a) * .45, .40 + .16 * math.cos(a), 1.08 + .16 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 19)], .012, DARK, 7); k.rod((.965, .40, 1.08), (1.06, .40, .85), .016, DARK); k.box(1.02, 1.06, .10, .70, .95, 1.08, DARK, .008); k.box(.36, 1.10, -.74, .74, .60, .625, None, .004)
    k.antenne((-1.50, -yh + .05, ob), 1.7)
    f.meta['seats'] = [(.62, .40, .76), (.60, -.36, .76), (-.45, -.70, .87, -1.57), (-.75, .70, .87, 1.57), (-1.15, -.70, .87, -1.57)]; f.meta['open'] = True; f.meta['hook'] = [-1.86, .44]
    f.meta['turret'] = (1.28, -.34, 1.115); f.meta['ring'] = True; f.turm.ball((0, 0, 0), .04, None, 12); g = f.rohr; f.meta['gun'] = (.02, 0, 0); g.box(-.30, .02, -.024, .024, -.035, .035, DARK, .008); g.box(-.13, -.03, -.013, .013, .035, .17, DARK, .006); g.rod((-.24, 0, -.03), (-.27, 0, -.12), .014, WOOD, 8); g.hull([(-.30, -.018, .015), (-.30, .018, .015), (-.30, -.018, -.03), (-.30, .018, -.03), (-.50, -.016, -.01), (-.50, .016, -.01), (-.50, -.016, -.10), (-.50, .016, -.10)], WOOD, .008); mg(g, (0, 0, 0), .50, .017); f.meta['muzzle'] = (.50, 0, 0); f.meta['hatch'] = (-.7, .1, -.1); return f

def de_stug3b():
    """StuG III Ausf. B: Kasten über den Ketten, offener Schartentrichter mit gerippter Abweisfläche, kurzes 7,5-cm-StuK leicht rechts der Mitte, Fahrer links"""
    f = Fahrzeug('de_stug3b', DE); R0, tc, w, hw = _pz3wanne(f, 'stug'); VOR = .42; k = Kit(f.paint)  # der Aufbau entsteht in eigenen Koordinaten und rückt dann um VOR nach vorn: Frontplatte über der ersten Stützrolle
    gy = .12; z0 = 1.15; z1 = 1.455; z2 = 1.915; xv = 1.10; xr = -1.06; ya = -.22; yb = .48; B = .985; xd = .40
    # Frontplatte mit U-förmiger Scharte, die bis dicht über das Bugblech reicht; rechts die glatte Wange, links Platz für den Fahrer
    kx = lambda z: xv - .035 * (z - z0) / (z1 - z0); us = z0 + .065
    for a, b in ((yb, B), (-B, ya)): k.hull([(x, y, z) for x, z in ((xv, z0), (kx(z1), z1), (xr, z1), (xr, z0)) for y in (a, b)], None, .010)
    k.hull([(x, y, z) for x, z in ((xv, z0), (kx(us), us), (xv - .06, us), (xv - .06, z0)) for y in (ya, yb)], None, .004); [k.hull([(x, y, z) for x in (xv - .008, xv - .06) for y, z in ((e, us - .005), (e + q * .10, us - .005), (e + q * .045, us + .045), (e, us + .10))], None, 0) for e, q in ((ya, 1), (yb, -1))]
    k.box(.20, xv - .07, ya, yb, z0, us - .02, DARK, 0); k.box(.20, .24, ya, yb, z0, z2 - .02, DARK, 0)
    # Dach und Seiten hinter dem Schartentrichter
    for q in (-1, 1): k.hull([(x, q * y, z) for x in (xd, xr) for y, z in ((B, z1 - .005), (.05 if q < 0 else yb, z1 - .005))] + [(x, q * y, z2) for x in (xd, xr + .08) for y in (.775, .05 if q < 0 else yb)], None, .008) if q > 0 else k.hull([(x, y, z1 - .005) for x in (xd, xr) for y in (-B, ya)] + [(x, y, z2) for x in (xd, xr + .08) for y in (-.775, ya)], None, .008)
    k.hull([(x, y, z) for x, z in ((.24, z1 - .01), (.24, z2 + .003), (xr + .08, z2 + .003), (xr, z1 - .01)) for y in (ya - .01, yb + .01)], None, .004); k.box(.22, xd + .012, ya - .02, yb + .02, z2 - .045, z2 + .006, None, .006); T = k.frame((-.30, 0, z2), X, Y); T.haft = False
    for s in (-1, 1): k.bolts((.34, s * .745, z2 + .001), (xr + .12, s * .745, z2 + .001), 10, Z, .011)
    # rechte Wange: eine ebene, schräg zurückgelegte Platte
    k.hull([(kx(z1), yb, z1 - .005), (kx(z1), B, z1 - .005), (kx(z1) - .012, yb, z1 + .03), (kx(z1) - .012, B - .01, z1 + .03), (xd, yb, z2), (xd, .775, z2), (xd, yb, z1 - .005), (xd, B, z1 - .005)], None, .009)
    # links: Schartenwand, gerippte Mulde vor dem Zielfernrohr, schräg nach hinten einlaufende Aussenwange
    wd = .032; k.prism([(kx(z1), z1 - .01), (kx(z1) - .012, z1 + .03), (xd, z2), (xd, z1 - .01)], ya - wd, ya, None, .004); yd = lambda x: -.935 + (kx(z1) - x) / (kx(z1) - xd) * .37; oben = lambda x: z1 + .03 + (kx(z1) - .012 - x) / (kx(z1) - .012 - xd) * (z2 - z1 - .03)
    k.hull([(kx(z1), -B, z1 - .005), (kx(z1), yd(kx(z1)), z1 - .005), (kx(z1) - .012, -B + .01, z1 + .03), (kx(z1) - .012, yd(kx(z1)), z1 + .03), (xd, -.775, z2), (xd, yd(xd), z2), (xd, -B, z1 - .005), (xd, yd(xd), z1 - .005)], None, .007)
    n = 12; dx = (kx(z1) - .015 - xd) / n
    for i in range(n): x = kx(z1) - .015 - i * dx; z = z1 + .006 + i * .0185; k.hull([(a, y, h) for a in (x, x - dx) for y, h in ((ya - wd, z1 - .02), (yd(a) - .02, z1 - .02), (ya - wd, z if a == x else z + .004), (yd(a) - .02, z if a == x else z + .004))], None, .002)
    for i in range(9): x = kx(z1) - .09 - i * .062; k.box(x - .011, x + .011, ya - wd - .011, ya - wd + .002, z1 + .01, oben(x) - .02, None, .002)
    for i in range(7): x = kx(z1) - .10 - i * .075; k.hull([(a, yd(a) + e, h) for a in (x - .010, x + .010) for e in (-.004, .011) for h in (z1 + .01, oben(a) - .025)], None, 0)
    k.box(xd - .002, xd + .008, yd(xd) + .05, ya - wd - .05, z1 + .27, z2 - .05, DARK, 0); k.box(xd, xd + .05, yd(xd), ya - wd, z2 - .035, z2 + .004, None, .004); k.rod((xd - .05, -.42, z1 + .345), (xd + .045, -.42, z1 + .345), .030, STEEL, 14); k.lathe((xd + .045, -.42, z1 + .345), X, [(.023, 0), (0, .001)], 12, GLASS)
    # Schrauben an der Frontplatte
    k.bolts((kx(z1 - .04) + .001, yb + .05, z1 - .04), (kx(z1 - .04) + .001, B - .06, z1 - .04), 4, X, .011); k.bolts((xv - .002, yb + .05, z0 + .04), (xv - .002, B - .06, z0 + .04), 4, X, .011)
    # Fahrerfront links: Sehklappe mit schwerem Lid, zwei Bohrungen des Fahrerfernrohrs
    F = k.frame((xv - .016, -.61, 1.315), Y, V(-.10, 0, 1)); F.n = V(1, 0, .10); F.haft = False; F.box(-.25, .25, -.090, .005, 0, .060, None, .012); F.box(-.17, .17, -.060, -.026, .059, .062, DARK, 0); F.box(-.265, .265, .004, .058, 0, .118, None, .016); k.rod(F.at(-.275, .058, .035), F.at(.275, .058, .035), .017, None, 10); [F.box(e - .02, e + .02, -.10, .06, .0, .035, None, .004) for e in (-.285, .285)]; k.hull([(xv + .045, y, z0 + .006) for y in (-.88, -.34)] + [(xv + .085, y, z0 + .006) for y in (-.88, -.34)] + [(xv + .055, y, z0 + .045) for y in (-.88, -.34)] + [(xv + .068, y, z0 + .045) for y in (-.88, -.34)], None, .003); [F.k.lathe(F.at(e, .105, 0), F.n, [(.026, 0), (.026, .008), (.017, .008), (.017, .001), (0, .001)], 14) for e in (-.04, .04)]; [F.k.lathe(F.at(e, .105, .002), F.n, [(.016, 0), (0, .001)], 12, DARK) for e in (-.04, .04)]
    # Seiten: links schräge Vorpanzer und Funkkasten, rechts durchgehende Schräge
    def schraege(s, x0, x1): k.hull([(x, s * y, z) for x, e in ((x0, .13), (x1, .03)) for y, z in ((B - .01, z0), (1.40, z0 + .005))] + [(x, s * y, z) for x in (x0 - .16, x1 + .03) for y, z in ((B - .01, z1), (B + .05, z1))], None, .010)
    schraege(-1, .98, .02); schraege(1, .98, -.92)
    k.hull([(x, -y, z) for x, z in ((.04, z0), (.02, z0 + .37), (-.90, z0 + .37), (-.92, z0)) for y in (B - .01, 1.375)], None, .012); D = k.frame((-.44, -1.18, z0 + .372), X, Y); D.haft = False; D.luke(-.38, .38, -.16, .16, .014, 0); nietung(k, (-.02, -1.377, z0 + .05), (-.86, -1.377, z0 + .05), -Y, .14, .011); nietung(k, (-.02, -1.377, z0 + .32), (-.86, -1.377, z0 + .32), -Y, .14, .011); k.antenne((-.80, -1.22, z0 + .37), 1.9); k.antenne((-.80, 1.10, z1 - .05), 1.9)
    # Dach: aufgestellte Klappen über Richtoptik und Lüfter, Luken, Scherenfernrohr
    for y, x in ((-.47, .10), (.60, .02)): K = k.frame((x, y, z2 + .050), V(1, 0, .16), Y); K.n = norm(V(-.16, 0, 1)); K.haft = False; K.box(-.20, .20, -.17, .17, 0, .020, None, .005); [K.box(a - .02, a + .02, b - .05, b + .05, .020, .034, None, .003) for a in (-.14,) for b in (-.09, .09)]; [k.box(x + a - .012, x + a + .012, y + b - .012, y + b + .012, z2 - .01, z2 + .05 + a * .16, STEEL, .003) for a in (-.15, .15) for b in (-.12, .12)]
    T.luke(-.66, -.10, -.70, -.20, .020, 1); T.luke(-.66, -.10, .24, .72, .020, 1); T.luke(.12, .36, .06, .28, .014, 0, False); f.meta['hatch'] = (-.68 + VOR, -.45, z2 + .02); f.meta['luke_r'] = .25
    for e in (-.055, .055): k.rod((-.16, -.42 + e, z2), (-.16, -.42 + e, z2 + .13), .024, None, 12); k.lathe((-.185, -.42 + e, z2 + .155), X, [(0, 0), (.036, .002), (.036, .062), (.030, .066), (0, .060)], 16); k.lathe((-.119, -.42 + e, z2 + .155), X, [(.028, 0), (0, .002)], 14, GLASS)
    R0.merge(k, None, (VOR, 0, 0)); k = R0; xr += VOR
    # Motordeck mit Klappen, seitlich Einlasskästen
    k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((xr + .04, .985, 1.13), (xr + .04, .97, 1.47), (-2.10, .97, 1.44), (-2.58, .955, 1.20), (-2.58, .955, 1.13))], None, .014); D = k.frame((-1.52, 0, 1.456), V(1, 0, .029), Y); D.n = V(-.029, 0, 1)
    for x0, x1 in ((-.50, -.06), (.02, .46)):
        for s in (-1, 1): D.luke(x0, x1, s * .47 - .40, s * .47 + .40, .018, 0); D.gitter(x0 + .10, x1 - .08, s * .47 - .22, s * .47 + .22, 6, .028)
    for s in (-1, 1): F = k.frame((-1.36, s * .985, 1.30), X * -s, Z); F.n = Y * s; F.haft = False; F.box(-.56, .56, -.11, .13, 0, .11, None, .010); F2 = k.frame((-1.36, s * 1.095, 1.31), X * -s, Z); F2.n = Y * s; F2.haft = False; F2.gitter(-.50, .50, -.09, .09, 11, .02)
    # Gepäck: Holzkiste, Kanister, Planen unter Riemen
    KI = (.120, .058, .030, 1); PL_ = (.066, .070, .036, 1); k.box(-1.06, -.78, .10, .66, 1.46, 1.80, KI, .010); [k.box(-1.065, -.775, .095, .665, z, z + .045, shade(KI, .8), .004) for z in (1.50, 1.74)]
    for i, y in enumerate((-.66, -.47)): x = -.92; k.box(x - .17, x + .17, y - .08, y + .08, 1.47, 1.90, shade(DE, 1.15), .022); [k.hull([(x + a, y + s * .083, z) for a, z in ((-.12, 1.52), (-.09, 1.52), (.12, 1.84), (.09, 1.84))] + [(x + a, y + s * .076, z) for a, z in ((-.12, 1.52), (-.09, 1.52), (.12, 1.84), (.09, 1.84))], shade(DE, .8)) for s in (-1, 1)]; [k.rod((x - .07, y + e, 1.935), (x + .07, y + e, 1.935), .010, DE, 7) for e in (-.04, 0, .04)]; k.box(x + .09, x + .15, y - .03, y + .03, 1.90, 1.93, STEEL, .006)
    for j, (x, e0) in enumerate(((-1.34, .165), (-1.65, .145), (-1.50, .125))):
        zc = 1.45 + e0 + (.20 if j == 2 else -.02); R_ = []
        for i in range(27): t = i / 26; y = -.68 + 1.36 * t; e = e0 * (1 - .20 * max(0, 1 - min(abs(t - g) for g in (.2, .5, .8)) / .04)) * (1 + .05 * math.sin(i * 1.9 + j)); R_.append([(x + e * (1 + .08 * math.sin(3 * a + i * .7 + j)) * math.cos(a), y, zc + e * .88 * (1 + .07 * math.sin(4 * a + i + j)) * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 21)[:-1]])
        k.skin(R_, shade(PL_, 1 - .12 * j), True, True, (True, True), 60); [k.lathe((x, -.68 + 1.36 * g - .016, zc), Y, [(e0 * .86, 0), (e0 * .90, .004), (e0 * .90, .028), (e0 * .86, .032)], 18, LEATHER) for g in (.2, .5, .8)]
    for s in (-1, 1): k.tube([(-.76, s * .86, 1.47), (-.76, s * .86, 1.64), (-1.84, s * .86, 1.61), (-1.84, s * .86, 1.44)], .012, STEEL, 7); k.rod((-1.30, s * .86, 1.45), (-1.30, s * .86, 1.62), .010, STEEL, 7)
    k.rod((-1.84, -.86, 1.61), (-1.84, .86, 1.61), .012, STEEL, 7)
    # Kettenabdeckung links: Kasten, Werkzeug, Feuerlöscher, Abschleppseil; rechts Spaten, Winde, Holzklotz
    def bahn(s, x, y): F = k.frame((x, s * y, z0 + .003), X, Y * s); F.n = Z; F.haft = False; return F
    kasten(k, -2.56, -2.06, -1.43, -1.02, 1.16, 1.50); L_ = bahn(-1, 0, 1.26); L_.werkzeug('spaten', -1.98, -.02, 1.0); L_.werkzeug('axt', -1.92, .12, .85); k.lathe((-1.72, -1.10, 1.29), X, [(0, -.03), (.030, -.03), (.030, 0), (.066, .02), (.066, .34), (.040, .37), (0, .37)], 18); [k.box(x - .012, x + .012, -1.18, -1.02, 1.15, 1.30, None, .003) for x in (-1.64, -1.45)]
    seil(k, [(1.36, -1.43, 1.17), (.70, -1.43, 1.17), (0, -1.43, 1.17), (-.75, -1.43, 1.17)], .017, STEEL); [k.lathe((x, -1.43, 1.17), X, [(.024, -.05), (.030, -.02), (.030, .05), (.018, .08)], 10, STEEL) for x in (1.32, -.72)]; k.tube([(1.44, -1.10, 1.46), (1.48, -1.18, 1.40), (1.49, -1.22, 1.24), (1.47, -1.25, 1.17)], .014, DARK, 7); k.tube([(1.42, -1.06, 1.47), (1.47, -1.12, 1.38), (1.48, -1.14, 1.24), (1.46, -1.16, 1.17)], .014, DARK, 7)
    BX = (.030, .028, .026, 1); q = Kit(f.paint); q.box(-.17, .17, -.07, .07, -.20, .20, BX, .014); [q.box(-.172, .172, .068, .082, z, z + .03, BX, .004) for z in (-.14, .10)]; q.box(-.03, .03, .070, .095, -.05, .05, LEATHER, .004); a = .80; k.merge(q, np.array([[1, 0, 0], [0, -math.cos(a), -math.sin(a)], [0, math.sin(a), -math.cos(a)]]), (.30 + VOR, -1.285, 1.385))
    R_ = bahn(1, 0, 1.30); R_.werkzeug('spaten', -1.95, .08, 1.0); R_.werkzeug('stange', -1.95, -.06, 1.5); R_.werkzeug('winde', -2.42, 0, .40); k.box(-2.52 + .60, -1.62, 1.03, 1.16, 1.15, 1.26, WOOD, .008)
    # Bug: Reservekettenglieder auf Bug- und Nasenblech mit Haltestange, Scheinwerfer unter Panzerhauben
    G_ = glied(.12, .34, 'offen'); N_ = glied(.12, .25, 'offen'); u = norm(V(1, 0, -.14)); nn = norm(V(.14, 0, 1)); M1 = np.stack([Y, -u, nn], 1); u2 = norm(V(-.53, 0, -.85)); n2 = norm(np.cross(Y, -u2)); n2 = n2 if n2[0] > 0 else -n2; M2 = np.stack([Y, -u2 if np.cross(Y, -u2) @ n2 > 0 else u2, n2], 1)
    for i in range(10): y = -.54 + i * .12; k.merge(G_, M1, V(2.18, y, 1.072) + nn * .030); k.merge(N_, M2, V(2.575, y, .745) + n2 * .026)
    k.rod((2.40, -.66, 1.105), (2.40, .66, 1.105), .013, STEEL, 8)
    for s in (-1, 1):
        y = s * .80; k.skin([[(x, y + .115 * math.cos(a) * e, 1.04 + (.145 + .115 * math.sin(a) if a > 0 else .02) * (1 if a > 0 else 1) - (0 if e > .9 else .01)) for a in np.linspace(-.001, math.pi + .001, 13)] for x, e in ((2.26, .55), (2.30, .86), (2.34, 1), (2.46, 1), (2.475, .95))], None, True, True, (True, True), 50); k.box(2.474, 2.480, y - .045, y + .045, 1.185, 1.203, DARK, 0)
        for dx, yy in ((0, 1.10), (-.02, 1.30)) if s > 0 else ((0, 1.12),): k.lampe((2.10 + dx, s * yy, 1.32), .045, None, .13)
    k.rod((1.86, -1.30, 1.14), (1.86, -1.30, 1.27), .022, None, 10); k.lathe((1.86, -1.30, 1.26), Z, [(.05, -.01), (.088, 0), (.088, .022), (.060, .058), (0, .066)], 18); k.box(1.86, 1.955, -1.36, -1.24, 1.235, 1.275, None, .010); k.box(1.954, 1.958, -1.345, -1.255, 1.243, 1.262, LAMP, 0)
    # Kanone: stehender Schild mit runden Ecken, gerundetes Panzergehäuse der Rohrwiege, kurzes Rohr
    f.meta['gun'] = (.44 + VOR, gy + .01, 1.615); g = f.rohr
    def loch(b, u, o, e, n=6):
        """Querschnitt: unten eckig, oben rund"""
        return [(-b, u), *[(-b + e - e * math.cos(a), o - e + e * math.sin(a)) for a in np.linspace(0, math.pi / 2, n)], *[(b - e + e * math.sin(a), o - e + e * math.cos(a)) for a in np.linspace(0, math.pi / 2, n)], (b, u)]
    g.skin([[(x, y, z) for y, z in loch(.325, -.18, .255, .07)] for x in (-.045, -.005)], None, True, False, (True, True)); [g.bolt((-.005, y, z), X, .013) for y in (-.29, .29) for z in (-.08, .06, .17)]
    g.skin([[(x, y * e, z * e + (1 - e) * .02) for y, z in loch(.245, -.175, .195, .11, 8)] for x, e in ((-.01, 1), (.27, 1), (.325, .975), (.355, .90), (.365, .80))], None, True, True, (True, True), 40); g.skin([[(x, y, z) for y, z in loch(.250, -.18, .200, .112, 8)] for x in (.095, .125)], None, True, True, (True, True), 40)
    g.lathe((.355, 0, 0), X, [(.165, 0), (.160, .018), (.135, .032), (.128, .05), (.122, .20), (.114, .225), (.098, .24), (.092, .33), (.084, .36), (.076, .37), (.071, .60), (.080, .615), (.080, .70), (.072, .712), (.041, .712), (.041, .50), (0, .50)], 28); g.lathe((.355, 0, 0), X, [(.0405, .58), (0, .58)], 18, DARK); f.meta['muzzle'] = (1.07, 0, 0); return f
ALLE = [uk_carrier, de_stug3b]
if __name__ == '__main__':
    import sys, neun
    for fn in ALLE:
        if len(sys.argv) > 1 and fn.__name__ not in sys.argv: continue
        f = fn(); f.verschatten(); print(f.id, f.schreiben(neun.ORT), f.meta.get('half'), f.meta.get('muzzle'), flush=True)
