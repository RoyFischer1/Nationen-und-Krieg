"""Deutsche Panzer und Selbstfahrlafetten, die nicht als fertiges Modell geliefert wurden"""
from teile import *

def _pz3wanne(f, var):
    """Panzer III: Fahrwerk, Wanne, Kotflügel, Motordeck; var = e, f, h, j, stug"""
    p = f.paint; breit = var in 'hj' and var != ''; tc = 1.245; w = .40 if var in ('h', 'j') else .36; r = .26; wh = r + .05; wx = [1.52, .94, .36, -.22, -.80, -1.38]; sp = (2.30, .69, .33); le = (-2.22, .64, .30); rol = [1.42, .10, -1.22]
    f.raeder(laufrolle(r, w * .72, p, True, .80, 'loch', 6, .05), wx, wh, tc, r); f.raeder(laufrolle(.155, w * .55, p, True, .78, 'scheibe', 6), rol, .83, tc, .155); f.raeder(triebrad(sp[2], w * .85, p, 21, 'loch' if var in ('e', 'f', 'stug') else 'speichen', 8 if var in ('e', 'f', 'stug') else 6), [sp[0]], sp[1], tc, sp[2]); f.raeder(leitrad(le[2], w * .8, p, 'scheibe' if var in ('e', 'f', 'stug') else 'speichen', 8), [le[0]], le[1], tc, le[2])
    f.kette(umlauf([(sp[0], sp[1], sp[2] + .02), (le[0], le[1], le[2] + .035)] + [(x, wh, r + .035) for x in wx] + [(x, .83, .19) for x in rol], .025, [(x, 1.02) for x in rol]), tc, w, .12, 'offen'); f.meta['tracked'] = True
    k = f.fest
    for x in wx:  # Drehstabarme, Stossdämpfer
        for s in (-1, 1): k.hull([V(x + dx, s * y, z) for dx, z in ((-.05, wh - .05), (-.05, wh + .05), (.30, wh + .10), (.30, wh + .20)) for y in (.95, 1.02)], None, .008)
    for x in (wx[0], wx[-1]):
        for s in (-1, 1): k.rod((x + .1, s * 1.0, wh + .05), (x + .05, s * 1.0, .92), .045, None, 12)
    R = f.rumpf; hw = .955; R.prism([(-2.42, .42), (1.95, .40), (2.52, .66), (2.62, .82), (2.50, 1.02), (1.50, 1.16), (-2.55, 1.16), (-2.62, .90)], -hw, hw, None, .012); R.box(-2.5, 1.52, -hw, hw, 1.10, 1.20)
    # Bug: Bremsluken, Schleppösen, Schweissnähte
    F = R.frame((2.0, 0, 1.09), Y, norm(V(1.0, 0, -.14))); F = R.frame((2.0, 0, 1.092), V(1, 0, -.14), Y)
    for s in (-1, 1): F.luke(-.30, .22, s * .50 - .28, s * .50 + .28, .018, 0); schaekel(R, 2.62, s * .72, .80); R.lampe((2.33, s * 1.22, 1.36), .085)
    if var in ('h', 'j'): ersatzglieder(R, -.0, 0, .12, 0, 0, 0); [R.merge(glied(.12, .36, 'offen'), np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float), (2.60 - .02, y, .74)) for y in (-.38, 0, .38)]
    kotfluegel(R, [(-2.70, .98), (-2.52, 1.13), (2.18, 1.135), (2.68, .98), (2.78, .84)], .95, tc + w / 2 + .05, loop=f.loop)
    # Auspuff, Heck
    for s in (-1, 1): R.topf((-2.70, s * .20, .70), (-2.70, s * .82, .70), .09)
    R.box(-2.72, -2.55, -.14, .14, .48, .64); R.rod((-2.72, 0, .56), (-2.85, 0, .56), .03, STEEL)
    return R, tc, w, hw

def _pz3aufbau(R, var):
    """Kampfraum und Motordeck"""
    sw = 1.085; z1 = 1.62; k = R
    k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((1.50, sw, 1.13), (1.44, sw - .03, z1), (-.62, sw, 1.13), (-.62, sw - .03, z1))], None, .014)
    k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((-.55, 1.0, 1.13), (-.55, .98, 1.58), (-2.12, .98, 1.52), (-2.60, .96, 1.20), (-2.60, .96, 1.13))], None, .014)
    for s in (-1, 1):  # Lufteinlass seitlich mit Panzerkasten
        k.box(-2.05, -.75, s * 1.02 - .10, s * 1.02 + .10, 1.17, 1.46); F = k.frame((-1.4, s * 1.12, 1.31), X * -s, Z); F.gitter(-.55, .55, -.11, .11, 10, .02)
    D = k.frame((-1.0, 0, 1.567), V(1, 0, .038), Y); D.n = V(-.038, 0, 1)
    for x0, x1 in ((-.55, .28), (-1.05, -.62)):
        for s in (-1, 1): D.luke(x0, x1, s * .46 - .38, s * .46 + .38, .02, 0); D.gitter(x0 + .12, x1 - .12, s * .46 - .22, s * .46 + .22, 6, .03)
    v = k.frame((1.505, 0, 1.38), Y, Z)  # Stirnplatte: Fahrersehklappe links, Bug-MG rechts
    v.u = V(0, 1, 0); v.n = V(1, 0, .06); v.seh(-.52, .05, .40, .16, .06)
    if var == 'j': k.ball((1.52, .52, 1.40), .16, None, 18); k.lathe((1.46, .52, 1.40), X, [(.21, 0), (.20, .05), (.15, .07)], 24); mg(k, (1.62, .52, 1.40), .34)
    else: k.box(1.50, 1.56, .34, .70, 1.28, 1.52); k.ball((1.56, .52, 1.40), (.07, .10, .10), None, 14); mg(k, (1.60, .52, 1.40), .34)
    if var == 'h':  # aufgeschraubte Zusatzplatten
        for y0, y1 in ((-1.0, -.78), (-.28, .28), (.74, 1.0)): k.box(1.50, 1.545, y0, y1, 1.16, 1.58); k.bolts((1.545, y0 + .05, 1.2), (1.545, y0 + .05, 1.54), 3, X, .02); k.bolts((1.545, y1 - .05, 1.2), (1.545, y1 - .05, 1.54), 3, X, .02)
        k.sheet((2.66, -.9, .80), (2.66, .9, .80), (2.14, .9, .46), (2.14, -.9, .46), .03)
    for s in (-1, 1):
        S = k.frame((0.0, s * 1.075, 1.38), X * -s, Z); S.kreuz(s * .45, 0, .19, 39 if var in ('e', 'f') else 41); S.seh(-s * 1.08, .06, .24, .11)
        T = k.frame((0, s * 1.24, 1.14), X, Y * s); T.n = Z
        if s > 0: T.werkzeug('axt', -.55, 0, .75); T.werkzeug('stange', -.5, .12, 1.7)
        else: T.werkzeug('spaten', -.45, 0, 1.15); T.werkzeug('winde', 1.0, .02, .34)
        kasten(k, -2.30, -1.75, min(s * 1.10, s * 1.42), max(s * 1.10, s * 1.42), 1.15, 1.36)
    k.box(-1.9, .1, 1.20, 1.235, 1.50, 1.545, WOOD); k.antenne((-.05, 1.22, 1.52), 1.75)

def _pz3turm(f, var):
    k = f.turm; f.meta['turret'] = (.36, 0, 1.63); h = .52
    k.lathe((0, 0, -.02), Z, [(.83, 0), (.83, .04)], 40, DARK)
    # Seiten geneigt, vorn abfallendes Dach
    u = [(.80, .62), (.42, .90), (-.55, .90), (-1.02, .58)]; o = [(.66, .55, .40), (.30, .72, h), (-.52, .72, h), (-.93, .48, h - .02)]
    k.hull([(x, s * y, .03) for x, y in u for s in (-1, 1)] + [(x, s * y, z) for x, y, z in o for s in (-1, 1)], None, .012)
    for s in (-1, 1):
        a, b, c = V(-.55, s * .90, .03), V(.42, s * .90, .03), V(.30, s * .72, h); uu = (b - a) if s < 0 else (a - b); F = k.frame((a + b) / 2 + (V(-.52, s * .72, h) - a) * .5, uu, V(-.0, s * -.18, h - .03)); F.n = F.n if F.n[1] * s > 0 else -F.n; F.haft = False; turmluke_seite(k, F, 0 if s < 0 else 0, 0, .60, .40, 2); k.bolts(F.at(-.42, -.18), F.at(.42, -.18), 7, F.n, .009)
    top = kuppel(k, -.60, 0, h, .345, .30); f.meta['hatch'] = (-.60, 0, h + .30)
    D = k.frame((-.05, 0, h), X, Y); D.box(.05, .30, .22, .48, 0, .02); k.lathe((-.05, -.42, h), Z, [(.09, 0), (.09, .03), (.05, .05), (0, .05)], 16)
    if var in ('h', 'j', 'f'): k.box(-1.42, -.98, -.62, .62, .06, .40, None, .03); k.box(-1.44, -.97, -.64, .64, .36, .415, None, .012)
    f.meta['gun'] = (.74, 0, .24); g = f.rohr
    if var in ('e', 'f'):  # innenliegende Blende, 3,7 cm mit zwei MG
        k.box(.70, .80, -.52, .52, .06, .42, None, .02); g.box(.02, .09, -.36, .40, -.13, .13, None, .02); rohr(g, 1.34, .030, .042, .34, .075, x0=.05); mg(g, (.08, .20, .01), .40); mg(g, (.08, .30, .01), .40); g.box(.085, .10, -.27, -.19, .0, .05, DARK); f.meta['muzzle'] = (1.40, 0, 0)
    else:  # aussenliegende gewölbte Blende, 5 cm L/42
        g.skin([[(.02 + .15 * math.cos(t), y, .21 * math.sin(t)) for t in np.linspace(-1.5, 1.5, 9)] for y in (-.56, .56)], None, False); g.hull([(x, y, z) for x in (-.03, .05) for y in (-.56, .56) for z in (-.2, .2)], None, .01); rohr(g, 1.62, .038, .056, .46, .105, x0=.12); mg(g, (.13, .27, .02), .38); g.box(.16, .18, -.33, -.24, .02, .07, DARK); f.meta['muzzle'] = (1.74, 0, 0)

def _pz3(id, var): f = Fahrzeug(id, DE); R, *_ = _pz3wanne(f, var); _pz3aufbau(R, var); _pz3turm(f, var); return f
def de_pz3e(): return _pz3('de_pz3e', 'e')
def de_pz3f():
    f = _pz3('de_pz3f', 'f')
    for s in (-1, 1): f.rumpf.box(2.02, 2.24, s * .50 - .14, s * .50 + .14, 1.07, 1.14, None, .02)  # Bremslüfter der Ausf. F
    return f
def de_pz3gh(): return _pz3('de_pz3gh', 'h')
def de_pz3j(): return _pz3('de_pz3j', 'j')
def de_stug3b():
    f = Fahrzeug('de_stug3b', DE); R, *_ = _pz3wanne(f, 'stug'); k = R; h = 1.94
    # niedriger Kasten bis über die Ketten, seitliche Schürzenkästen schräg, abgesetztes Motordeck
    k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((1.55, 1.02, 1.14), (1.40, .92, 1.62), (-.72, .92, 1.78), (-.72, 1.02, 1.14))], None, .014); k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((1.02, .90, 1.55), (.78, .82, 1.90), (-.62, .82, h), (-.80, .90, 1.55))], None, .014)
    for s in (-1, 1): k.hull([(x, s * y, z) for x, y, z in ((1.12, .95, 1.15), (1.12, 1.38, 1.15), (.95, .95, 1.62), (.95, 1.08, 1.62), (-.55, .95, 1.62), (-.55, 1.08, 1.62), (-.62, .95, 1.15), (-.62, 1.38, 1.15))], None, .012); k.antenne((-.50, s * 1.05, 1.60), 1.9)
    k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((-.60, 1.0, 1.13), (-.60, .98, 1.55), (-2.12, .98, 1.50), (-2.60, .96, 1.20), (-2.60, .96, 1.13))], None, .014); D = k.frame((-1.1, 0, 1.533), V(1, 0, .033), Y); D.n = V(-.033, 0, 1)
    for x0, x1 in ((-.42, .34), (-.95, -.50)):
        for s in (-1, 1): D.luke(x0, x1, s * .46 - .38, s * .46 + .38, .02, 0); D.gitter(x0 + .1, x1 - .1, s * .46 - .2, s * .46 + .2, 6, .03)
    for s in (-1, 1): F = k.frame((-1.4, s * 1.0, 1.31), X * -s, Z); F.box(-.62, .62, -.12, .12, 0, .10); F2 = k.frame((-1.4, s * 1.10, 1.31), X * -s, Z); F2.gitter(-.55, .55, -.10, .10, 10, .02); kasten(k, -2.30, -1.75, min(s * 1.10, s * 1.42), max(s * 1.10, s * 1.42), 1.15, 1.36)
    # Kanonenscharte leicht rechts der Mitte, Fahrerklappe links
    k.box(.80, 1.36, -.18, .62, 1.38, 1.86, None, .02); k.box(1.35, 1.375, -.10, .54, 1.44, 1.80, DARK, .004); fr = k.frame((1.485, -.55, 1.44), Y, V(-.15, 0, .48)); fr.n = V(.95, 0, .3); fr.seh(0, 0, .40, .17, .06); k.bolts((1.36, -.14, 1.42), (1.36, -.14, 1.82), 4, X, .016); k.bolts((1.36, .58, 1.42), (1.36, .58, 1.82), 4, X, .016)
    T = k.frame((.1, 0, 1.922), V(1, 0, -.028), Y); T.n = V(.028, 0, 1)
    T.luke(-.62, -.16, -.70, -.22, .02, 1); T.luke(-.62, -.16, .22, .70, .02, 1); T.luke(.12, .50, -.70, -.30, .02, 0); f.meta['hatch'] = (-.30, -.46, 1.95); k.box(.38, .60, -.62, -.44, 1.90, 2.0); k.box(.60, .612, -.60, -.46, 1.92, 1.98, GLASS)
    for s in (-1, 1): S = k.frame((.2, s * 1.23, 1.39), X * -s, V(0, -s * .30, .47)); S.n = S.n if S.n[1] * s > 0 else -S.n; S.kreuz(0, 0, .15, 41)
    f.meta['gun'] = (1.30, .22, 1.62); g = f.rohr; g.ball((.10, 0, 0), (.14, .22, .19), None, 20); rohr(g, 1.10, .052, .066, .50, .115, x0=.12); g.rod((.14, 0, .15), (.52, 0, .15), .042, None, 12); f.meta['muzzle'] = (1.22, 0, 0); return f

def de_pz1a():
    f = Fahrzeug('de_pz1a', DE); p = f.paint; tc = .835; w = .28; r = .265; wh = r + .045; wx = [1.02, .42, -.18, -.78]; sp = (1.62, .53, .27); le = (-1.42, .35, .30); rol = [.95, .22, -.50]
    f.raeder(laufrolle(r, w * .42, p, False, .82, 'speichen', 5), wx, wh, tc, r); f.raeder(laufrolle(.085, w * .5, p, False, .8), rol, .70, tc, .085); f.raeder(triebrad(sp[2], w * .8, p, 19, 'speichen', 7), [sp[0]], sp[1], tc, sp[2]); f.raeder(laufrolle(le[2], w * .42, p, False, .84, 'speichen', 5), [le[0]], le[1], tc, le[2])
    f.kette(umlauf([(sp[0], sp[1], sp[2] + .015), (le[0], le[1], le[2] + .03)] + [(x, wh, r + .03) for x in wx] + [(x, .70, .115) for x in rol], .02, [(x, .815) for x in rol]), tc, w, .09, 'band'); f.meta['tracked'] = True
    for s in (-1, 1):  # Längsträger aussen über drei Rollen, Blattfedern
        y = s * (tc + .115); f.fest.box(-1.55, .50, y - .018, y + .018, wh - .05, wh + .05, None, .01); f.fest.bolts((-1.4, y + s * .018, wh), (.4, y + s * .018, wh), 7, Y * s, .012)
        for x in (.12, -.48, -1.08): f.fest.hull([V(x + a, s * (tc - .02) + b, z) for a, z in ((-.24, wh + .30), (.24, wh + .30), (.03, wh + .16), (-.03, wh + .16)) for b in (-.03, .03)], STEEL)
        f.fest.tube([(1.02 + .10 * math.cos(t), s * tc + .04 * 0, wh + .10 + .20 * t / 12) for t in np.linspace(0, 12, 40)], .012, STEEL, 5)
    k = f.rumpf; hw = .66; k.prism([(-1.62, .34), (1.30, .30), (1.78, .56), (1.80, .72), (1.02, .92), (-1.50, .92), (-1.78, .70)], -hw, hw, None, .01); k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((.98, .78, .90), (.55, .68, 1.24), (-.50, .68, 1.26), (-.72, .80, .90))], None, .012); k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((-.6, .64, .88), (-.6, .62, 1.12), (-1.40, .60, 1.05), (-1.78, .58, .80))], None, .01)
    D = k.frame((-1.02, 0, 1.095), V(1, 0, .085), Y); D.n = V(-.085, 0, 1); D.gitter(-.34, .30, -.52, -.04, 7); D.gitter(-.34, .30, .04, .52, 7); G = k.frame((1.42, 0, .815), V(-1, 0, .25), Y); G.n = V(.25, 0, 1); G.luke(-.28, .28, -.40, .40, .015)
    vf = k.frame((.77, -.28, 1.07), Y, V(-.43, 0, .34)); vf.n = V(.62, 0, .78); vf.seh(0, 0, .34, .13); vf.seh(.52, 0, .20, .10)
    for s in (-1, 1): S = k.frame((-.05, s * .748, 1.07), X * -s, V(0, -s * .11, .35)); S.n = S.n if S.n[1] * s > 0 else -S.n; S.kreuz(s * .28, 0, .13); S.seh(-s * .35, .03, .2, .09); k.lampe((1.38, s * .84, .98), .075); k.topf((-1.75, s * .62, .80), (-1.20, s * .74, .84), .055); T = k.frame((0, s * .85, .875), X, Y * s); T.n = Z; T.werkzeug('spaten' if s < 0 else 'stange', -.6, 0, 1.0); schaekel(k, 1.80, s * .48, .60, .04)
    kotfluegel(k, [(-1.90, .72), (-1.72, .86), (1.42, .87), (1.88, .74), (1.96, .62)], .64, tc + w / 2 + .03, loop=f.loop); k.antenne((.1, .84, .92), 1.35)
    t = f.turm; f.meta['turret'] = (.08, .24, 1.26); a = [(.52, .30), (.30, .50), (-.28, .50), (-.52, .30)]; t.lathe((0, 0, -.02), Z, [(.46, 0), (.46, .04)], 32, DARK); t.hull([(x, s * y, .02) for x, y in a for s in (-1, 1)] + [(x * .82, s * y * .80, .40 if x > .4 else .44) for x, y in a for s in (-1, 1)], None, .01)
    U = t.frame((-.12, 0, .44), X, Y); U.luke(-.26, .20, -.32, .32, .02, 0); f.meta['hatch'] = (-.14, .0, .44)
    for s in (-1, 1): Q = t.frame((0, s * .45, .24), X * -s, V(0, -s * .1, .4)); Q.n = Q.n if Q.n[1] * s > 0 else -Q.n; Q.seh(0, .03, .18, .09); Q.kreuz(s * .19, -.02, .10)
    g = f.rohr; f.meta['gun'] = (.47, 0, .22); g.skin([[(.0 + .10 * math.cos(q), y, .14 * math.sin(q)) for q in np.linspace(-1.5, 1.5, 9)] for y in (-.28, .28)], None, False); mg(g, (.08, -.12, 0), .46, .021); mg(g, (.08, .12, 0), .40, .021); f.meta['muzzle'] = (.52, -.12, 0); f.meta['muzzle2'] = (.46, .12, 0); return f

def _pz1b(id):
    f, a = fahrwerk_von('de_pz1', id); k = f.rumpf; tc, w = f.tc, f.meta['w']; hw = .70
    k.prism([(-1.98, .32), (1.50, .30), (2.02, .52), (2.06, .68), (1.20, .90), (-1.90, .92), (-2.12, .72)], -hw, hw, None, .01); kotfluegel(k, [(-2.28, .70), (-2.05, .82), (1.62, .84), (2.10, .73), (2.22, .60)], .68, tc + w / 2 + .03, loop=f.loop)
    for s in (-1, 1): schaekel(k, 2.06, s * .50, .60, .04); k.lampe((1.62, s * .90, .99), .075); k.topf((-1.95, s * .58, .84), (-1.35, s * .80, .92), .06); T = k.frame((0, s * .88, .845), X, Y * s); T.n = Z; T.werkzeug('spaten' if s < 0 else 'axt', -.4, 0, .9)
    G = k.frame((1.63, 0, .79), V(-1, 0, .256), Y); G.n = V(.25, 0, 1); G.luke(-.30, .28, -.42, .42, .015); k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((-.75, .68, .90), (-.75, .66, 1.16), (-1.72, .64, 1.10), (-2.14, .62, .80))], None, .01); D = k.frame((-1.25, 0, 1.13), V(1, 0, .062), Y); D.n = V(-.062, 0, 1); D.gitter(-.44, .36, -.56, -.04, 8); D.gitter(-.44, .36, .04, .56, 8); return f
def de_bef1():
    f = _pz1b('de_bef1'); k = f.rumpf; k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((1.18, .80, .88), (.62, .70, 1.72), (-.72, .68, 1.72), (-.92, .80, .88))], None, .014)
    v = k.frame((.90, 0, 1.30), Y, V(-.56, 0, .84)); v.n = V(.83, 0, .55); v.seh(-.34, .02, .34, .13); v.bolts((-.66, -.42), (.66, -.42), 9); k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((.10, .36, 1.70), (.06, .32, 1.94), (-.56, .32, 1.94), (-.62, .36, 1.70))], None, .012); T = k.frame((-.25, 0, 1.94), X, Y); T.luke(-.26, .26, -.27, .27, .018, 1); f.meta['hatch'] = (-.25, 0, 1.94)
    for s in (-1, 1): S = k.frame((-.05, s * .75, 1.30), X * -s, V(0, -s * .11, .84)); S.n = S.n if S.n[1] * s > 0 else -S.n; S.kreuz(s * .48, -.05, .16); S.seh(-s * .28, .12, .22, .10); S.bolts((-.70, -.36), (.70, -.36), 10)
    S = k.frame((-.25, -.74, 1.28), X, V(0, .11, .84)); S.n = V(0, -1, .1); S.luke(-.22, .26, -.30, .22, .02, 0, False); k.antenne((-.60, .82, .95), 2.6); f.meta['gun'] = (.93, .36, 1.42); g = f.rohr; k.lathe((.80, .36, 1.42), norm(V(.83, 0, .4)), [(.18, 0), (.17, .07), (.12, .09)], 22); g.ball((0, 0, 0), .115, None, 16); mg(g, (.06, 0, 0), .46); f.meta['muzzle'] = (.52, 0, 0); return f
def de_pzj1():
    f = _pz1b('de_pzj1'); k = f.rumpf; f.meta['open'] = True; k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((1.12, .80, .88), (.72, .72, 1.20), (-.80, .72, 1.20), (-.92, .80, .88))], None, .012); v = k.frame((.92, -.34, 1.04), Y, V(-.40, 0, .32)); v.n = V(.62, 0, .78); v.seh(0, 0, .30, .12)
    # hoher offener Schutzschild: Stirn und Seiten, hinten offen
    def sch(a, b, c, d): k.sheet(a, b, c, d, .016)
    ob = 2.16; sch((.74, -.52, 1.18), (.74, .52, 1.18), (.42, .46, ob), (.42, -.46, ob))
    for s in (-1, 1): sch((.74, s * .52, 1.18), (.20, s * .90, 1.18), (.06, s * .76, ob - .02), (.42, s * .46, ob)); sch((.20, s * .90, 1.18), (-.72, s * .88, 1.18), (-.42, s * .72, ob - .10), (.06, s * .76, ob - .02)); S = k.frame((-.18, s * .85, 1.55), X * -s, V(0, -s * .15, .92)); S.n = S.n if S.n[1] * s > 0 else -S.n; S.kreuz(0, -.14, .14, 41); S.bolts((-.36, -.33), (.36, -.33), 7); S.bolts((-.18, .5), (.2, .5), 4)
    F = k.frame((.58, 0, 1.67), Y, V(-.32, 0, .98)); F.n = V(.95, 0, .31); F.seh(-.34, .22, .22, .10, .03); F.bolts((-.44, -.42), (.44, -.42), 8); k.box(-.78, .2, -.80, .80, 1.19, 1.205, shade(DE, .8)); k.box(-.76, -.44, .30, .70, 1.2, 1.46, shade(DE, .9), .01); k.rod((-.72, -.75, 1.22), (-.72, .75, 1.22), .02, None, 8); kasten(k, -1.95, -1.0, -.62, .62, 1.12, 1.30); k.antenne((-.40, .80, 2.0), .9)
    f.meta['gun'] = (.42, 0, 1.58); g = f.rohr; g.box(-.62, .10, -.13, .13, -.12, .13, None, .02); g.box(-.78, -.55, -.11, .11, -.10, .12, STEEL, .02); g.box(.14, .19, -.30, .30, -.22, .26, None, .012); rohr(g, 1.86, .036, .050, .75, .062, True, x0=.10); g.rod((.10, 0, .115), (1.10, 0, .115), .045, None, 12); g.rod((-.5, -.2, -.02), (-.5, -.2, .10), .06, STEEL, 12); f.meta['muzzle'] = (1.96, 0, 0); f.meta['hatch'] = (-.42, -.42, 2.25); f.meta['seats'] = [(-.40, .40, 1.2)]; return f

def de_pz2f():
    f, a = fahrwerk_von('de_pz2', 'de_pz2f'); k = f.rumpf; tc, w = f.tc, f.meta['w']; hw = .77
    # Ausf. F: senkrechte 35-mm-Bugplatte, gerade Fahrerfront über die ganze Breite
    k.prism([(-2.10, .36), (1.72, .34), (2.14, .54), (2.20, .92), (1.38, 1.04), (-2.18, 1.04), (-2.34, .80)], -hw, hw, None, .012); k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((1.30, .93, 1.0), (1.24, .91, 1.40), (-.68, .91, 1.42), (-.68, .93, 1.0))], None, .014); k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((-.62, .90, 1.0), (-.62, .88, 1.36), (-1.80, .86, 1.28), (-2.30, .84, 1.0))], None, .012)
    G = k.frame((1.80, 0, .985), V(-1, 0, .146), Y); G.n = V(.146, 0, 1)
    for s in (-1, 1): G.luke(-.26, .24, s * .40 - .26, s * .40 + .26, .016); schaekel(k, 2.20, s * .62, .72, .045); k.lampe((1.88, s * 1.0, 1.17), .078)
    v = k.frame((1.275, 0, 1.21), Y, V(-.06, 0, .4)); v.n = V(.99, 0, .14); v.seh(-.42, .02, .34, .14, .055); v.seh(.42, .02, .34, .14, .045); v.bolts((-.86, -.15), (.86, -.15), 12, .014); v.bolts((-.86, .15), (.86, .15), 12, .014)
    D = k.frame((-1.25, 0, 1.322), V(1, 0, .068), Y); D.n = V(-.068, 0, 1); D.gitter(-.50, .50, .06, .74, 9); D.luke(-.44, .44, -.74, -.06, .02)
    for s in (-1, 1): S = k.frame((.2, s * .925, 1.21), X * -s, Z); S.kreuz(s * .72, 0, .13, 41); S.seh(-s * .78, .02, .22, .10); S.bolts((-.85, -.16), (.85, -.16), 12); T = k.frame((0, s * 1.03, .975), X, Y * s); T.n = Z; T.werkzeug('spaten' if s < 0 else 'axt', -.4, 0, .95); kasten(k, -1.9, -1.35, min(s * .88, s * 1.13), max(s * .88, s * 1.13), .98, 1.17)
    kotfluegel(k, [(-2.45, .83), (-2.25, .965), (1.85, .97), (2.32, .86), (2.42, .74)], .76, tc + w / 2 + .03, loop=f.loop); k.topf((-2.44, -.62, .84), (-2.44, .30, .84), .085); k.antenne((-.1, -1.02, 1.32), 1.5); [k.merge(glied(.10, .28, 'band'), np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float), (2.215, y, .66)) for y in (-.3, 0, .3)]
    t = f.turm; f.meta['turret'] = (.08, -.10, 1.41); p = [(.66, .46), (.36, .70), (-.36, .70), (-.72, .42)]; h = .46; t.lathe((0, 0, -.02), Z, [(.64, 0), (.64, .04)], 36, DARK); t.hull([(x, s * y, .02) for x, y in p for s in (-1, 1)] + [(x * .84, s * y * .80, h - (.08 if x > .5 else 0)) for x, y in p for s in (-1, 1)], None, .012)
    kuppel(t, -.24, .02, h, .30, .17, 2, 8); f.meta['hatch'] = (-.24, .02, h + .17)
    for s in (-1, 1): Q = t.frame((0, s * .63, .25), X * -s, V(0, -s * .14, .44)); Q.n = Q.n if Q.n[1] * s > 0 else -Q.n; Q.seh(0, .04, .2, .1); Q.bolts((-.32, -.18), (.32, -.18), 6)
    g = f.rohr; f.meta['gun'] = (.60, 0, .23); g.skin([[(.0 + .14 * math.cos(q), y, .17 * math.sin(q)) for q in np.linspace(-1.5, 1.5, 9)] for y in (-.44, .44)], None, False); rohr(g, 1.22, .020, .030, .30, .055, x0=.10); mg(g, (.12, .24, 0), .36); f.meta['muzzle'] = (1.32, 0, 0); return f

def de_pz35t():
    f = Fahrzeug('de_pz35t', DE); p = f.paint; tc = .905; w = .30; r = .19; wh = r + .045; wx = [1.24, .84, .42, .02, -.42, -.82, -1.22, -1.62]; sp = (-2.02, .62, .33); le = (1.98, .62, .29); rol = [1.15, .35, -.45, -1.25]
    f.raeder(laufrolle(r, w * .62, p, True, .80, 'scheibe', 0), wx, wh, tc, r); f.raeder(laufrolle(.24, w * .5, p, True, .82, 'scheibe', 0), [1.62], .36, tc, .24); f.raeder(laufrolle(.095, w * .5, p, False, .8), rol, .93, tc, .095); f.raeder(triebrad(sp[2], w * .8, p, 19, 'speichen', 8), [sp[0]], sp[1], tc, sp[2]); f.raeder(leitrad(le[2], w * .75, p, 'speichen', 9), [le[0]], le[1], tc, le[2])
    f.kette(umlauf([(sp[0], sp[1], sp[2] + .02), (le[0], le[1], le[2] + .035), (1.62, .36, .275)] + [(x, wh, r + .035) for x in wx] + [(x, .93, .13) for x in rol], .02, [(x, 1.06) for x in rol]), tc, w, .105, 'zahn'); f.meta['tracked'] = True
    for s in (-1, 1):
        for c, L in ((.63, .72), (-1.02, .72)):  # Vierrollenwagen mit Halbelliptikfedern
            y = s * (tc + .135); f.fest.hull([V(c + a, y + b, z) for a, z in ((-.16, .60), (.16, .60), (.26, .40), (-.26, .40)) for b in (-.03, .03)], None, .01); [f.fest.hull([V(c + sg * a, y + b, z) for a, z in ((.10, .52), (.12, .42), (.62, .27), (.62, .22)) for b in (-.022, .022)], None, .006) for sg in (-1, 1)]
            for i in range(5): f.fest.hull([V(c + a, s * (tc + .02) + b, z + i * .018) for a, z in ((-.52 + i * .08, .36), (0, .42), (.52 - i * .08, .36), (0, .435)) for b in (-.03, .03)], STEEL)
    k = f.rumpf; hw = .72; k.prism([(-1.95, .38), (1.70, .36), (2.22, .58), (2.28, .86), (2.02, 1.06), (-2.12, 1.10), (-2.32, .80)], -hw, hw, None, .012); k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((1.30, .90, 1.04), (1.26, .88, 1.52), (-.70, .88, 1.52), (-.70, .90, 1.04))], None, .012); k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((-.65, .86, 1.04), (-.65, .84, 1.46), (-1.95, .82, 1.36), (-2.32, .80, 1.02))], None, .012)
    k.hull([(x, s * .70, z) for s in (-1, 1) for x, z in ((2.02, 1.04), (1.28, 1.04), (1.28, 1.16))], None, .008); v = k.frame((1.285, 0, 1.28), Y, Z); v.n = X; v.seh(.42, .04, .36, .15, .05); k.lathe((1.26, -.42, 1.30), X, [(.17, 0), (.15, .06), (.11, .09)], 20); k.ball((1.34, -.42, 1.30), .10, None, 14); mg(k, (1.40, -.42, 1.30), .36); v.bolts((-.84, -.20), (.84, -.20), 16, .013); v.bolts((-.84, .20), (.84, .20), 16, .013); v.bolts((0, -.18), (0, .18), 6, .013)
    for s in (-1, 1):
        S = k.frame((.3, s * .892, 1.28), X * -s, Z); S.bolts((-.95, .20), (.95, .20), 18, .013); S.bolts((-.95, -.20), (.95, -.20), 18, .013); S.kreuz(s * .62, 0, .14); S.seh(-s * .72, .05, .2, .09); L = k.frame((0, s * .725, .82), X * -s, Z); L.bolts((-1.8, .18), (1.9, .18), 26, .012); schaekel(k, 2.30, s * .55, .70, .045); k.lampe((1.85, s * .86, 1.28), .08); kasten(k, -1.75, -.9, min(s * .92, s * 1.10), max(s * .92, s * 1.10), 1.10, 1.30); T = k.frame((0, s * 1.0, 1.095), X, Y * s); T.n = Z; T.werkzeug('spaten' if s < 0 else 'stange', .1, .02, 1.0)
    D = k.frame((-1.35, 0, 1.412), V(1, 0, .077), Y); D.n = V(-.077, 0, 1); D.gitter(-.50, .52, -.70, -.06, 9); D.gitter(-.50, .52, .06, .70, 9); kotfluegel(k, [(-2.50, .93), (-2.30, 1.08), (1.80, 1.09), (2.30, .97), (2.42, .80)], .72, tc + w / 2 + .04, loop=f.loop); k.topf((-2.42, -.70, .92), (-2.42, .20, .92), .085); k.antenne((1.05, -.98, 1.30), 1.5)
    t = f.turm; f.meta['turret'] = (.32, 0, 1.53); h = .55; pl = [(.74 * math.cos(a) if a < 1.2 or a > 5.08 else .74 * math.cos(a), .68 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 17)[:-1]]; pl = [(.66, -.38), (.66, .38), (.46, .58), (.10, .68), (-.34, .66), (-.70, .50), (-.90, .30), (-.90, -.30), (-.70, -.50), (-.34, -.66), (.10, -.68), (.46, -.58)]
    t.lathe((0, 0, -.02), Z, [(.64, 0), (.64, .04)], 36, DARK); t.loft(pl, [(.02, 1.0), (.04, 1.01), (h - .02, .97), (h, .95)], cap=(True, True)); [t.bolt((x * .985, y * .985, h - .05), norm(V(x, y, 0)), .012) for i in range(12) for q in (.2, .5, .8) for x, y in [np.array(pl[i]) * (1 - q) + np.array(pl[(i + 1) % 12]) * q]]; [t.bolt((x, y, .08), norm(V(x, y, 0)), .012) for i in range(12) for q in (.2, .5, .8) for x, y in [np.array(pl[i]) * (1 - q) + np.array(pl[(i + 1) % 12]) * q]]
    kuppel(t, -.18, -.26, h, .25, .22, 2, 4); f.meta['hatch'] = (-.18, -.26, h + .22); U = t.frame((.05, .30, h), X, Y); U.box(-.12, .12, -.1, .1, 0, .05); g = f.rohr; f.meta['gun'] = (.66, 0, .28); g.box(.0, .06, -.36, .36, -.19, .19, None, .02); g.ball((.05, .23, .0), .10, None, 14); mg(g, (.12, .23, 0), .36); rohr(g, 1.36, .028, .040, .52, .062, True, x0=.05); g.rod((.06, 0, .10), (.80, 0, .10), .035, None, 12); g.bolts((.06, -.33, -.16), (.06, -.33, .16), 4, X, .012); f.meta['muzzle'] = (1.42, 0, 0); return f

def de_pz4f():
    f, a = fahrwerk_von('de_pz4', 'de_pz4f'); k = f.rumpf; tc = f.tc; w = .40; f.meta['w'] = w; hw = .985; f.kette(f.loop, tc, w, .122, 'offen')
    k.prism([(-2.75, .42), (2.30, .40), (2.80, .62), (2.90, .82), (2.72, 1.04), (1.78, 1.14), (-2.80, 1.14), (-2.92, .85)], -hw, hw, None, .012); sw = 1.30; kotfluegel(k, [(-3.0, .92), (-2.80, 1.06), (2.42, 1.07), (2.88, .95), (3.0, .82)], .97, tc + w / 2 + .04, loop=f.loop)
    k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((1.74, sw, 1.10), (1.70, sw - .02, 1.70), (-.86, sw - .02, 1.70), (-.86, sw, 1.10))], None, .014); k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((-.80, 1.12, 1.10), (-.80, 1.10, 1.66), (-2.55, 1.08, 1.60), (-2.90, 1.05, 1.20), (-2.90, 1.05, 1.10))], None, .014)
    G = k.frame((2.25, 0, 1.095), V(-1, 0, .106), Y); G.n = V(.106, 0, 1); G.luke(-.34, .30, -.30, .30, .018)
    for s in (-1, 1): G.luke(-.24, .20, s * .66 - .24, s * .66 + .24, .018); schaekel(k, 2.90, s * .76, .80); k.lampe((2.46, s * 1.20, 1.28), .088)
    v = k.frame((1.73, 0, 1.41), Y, Z); v.n = X; v.seh(-.62, .05, .42, .17, .07); k.lathe((1.71, .62, 1.42), X, [(.21, 0), (.20, .05), (.15, .08)], 24); k.ball((1.79, .62, 1.42), .135, None, 18); mg(k, (1.88, .62, 1.42), .34); [k.merge(glied(.12, .36, 'offen'), np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float), (2.89, y, .74)) for y in (-.38, 0, .38)]
    Q = k.frame((1.28, 0, 1.70), X, Y)
    for s in (-1, 1):
        Q.luke(-.30, .22, s * .82 - .26, s * .82 + .26, .02); S = k.frame((.3, s * 1.292, 1.42), X * -s, Z); S.kreuz(s * .55, -.02, .20, 41); S.seh(-s * 1.10, .06, .26, .11); F = k.frame((-1.72, s * 1.115, 1.40), X * -s, Z); F.gitter(-.72, .72, -.14, .14, 12, .03); F.box(-.78, .78, .15, .20, 0, .16); T = k.frame((0, s * 1.36, 1.075), X, Y * s); T.n = Z; kasten(k, .55, 1.35, min(s * 1.32, s * 1.56), max(s * 1.32, s * 1.56), 1.08, 1.30); T.werkzeug('spaten' if s < 0 else 'axt', -1.0, .04, 1.0)
    D = k.frame((-1.55, 0, 1.635), V(1, 0, .034), Y); D.n = V(-.034, 0, 1)
    for s in (-1, 1): D.luke(-.70, .55, s * .53 - .46, s * .53 + .46, .02); D.gitter(-.55, .10, s * .53 - .30, s * .53 + .30, 7, .03)
    k.topf((-3.05, -.30, .90), (-3.05, .72, .90), .16); k.topf((-3.02, -.78, .82), (-3.02, -.42, .82), .07); k.antenne((-.2, 1.42, 1.60), 1.9); k.box(-1.6, .2, 1.36, 1.40, 1.56, 1.61, WOOD)
    t = f.turm; f.meta['turret'] = (.24, -.03, 1.71); h = .56; u = [(.98, .66), (.55, 1.0), (-.72, .98), (-1.15, .62)]; o = [(.80, .60, .46), (.46, .82, h), (-.70, .80, h), (-1.06, .52, h - .02)]; t.lathe((0, 0, -.02), Z, [(.92, 0), (.92, .04)], 40, DARK); t.hull([(x, s * y, .03) for x, y in u for s in (-1, 1)] + [(x, s * y, z) for x, y, z in o for s in (-1, 1)], None, .014)
    for s in (-1, 1): a_ = V(-.70, s * .985, .03); b_ = V(.52, s * 1.0, .03); F = t.frame((a_ + b_) / 2 + V(0, -s * .09, h / 2), (b_ - a_) * -s, V(0, -s * .18, h)); F.n = F.n if F.n[1] * s > 0 else -F.n; F.haft = False; turmluke_seite(t, F, -s * -.05, 0, .62, .42, 2); F.seh(-s * .50 * 1, .05, .2, .1); F.bolts((-.55, -.2), (.55, -.2), 8)
    kuppel(t, -.72, 0, h, .36, .30); f.meta['hatch'] = (-.72, 0, h + .30); t.box(-1.62, -1.10, -.72, .72, .05, .42, None, .04); t.box(-1.64, -1.09, -.74, .74, .38, .435, None, .012); U = t.frame((0, 0, h), X, Y); U.luke(.02, .34, -.62, -.28, .018); t.lathe((-.05, .45, h), Z, [(.11, 0), (.11, .03), (.06, .05), (0, .05)], 16)
    g = f.rohr; f.meta['gun'] = (.90, 0, .27); g.skin([[(.02 + .17 * math.cos(q), y, .23 * math.sin(q)) for q in np.linspace(-1.5, 1.5, 11)] for y in (-.42, .56)], None, False); g.hull([(x, y, z) for x in (-.03, .06) for y in (-.42, .56) for z in (-.22, .22)], None, .01); rohr(g, 1.05, .052, .066, .42, .125, x0=.14); g.rod((.16, 0, .14), (.60, 0, .14), .045, None, 12); mg(g, (.17, .33, .02), .36); f.meta['muzzle'] = (1.19, 0, 0); return f
ALLE = [de_pz1a, de_bef1, de_pzj1, de_pz2f, de_pz35t, de_pz3e, de_pz3f, de_pz3gh, de_pz3j, de_stug3b, de_pz4f]
if __name__ == '__main__': main(ALLE, '/tmp/dep.jpg')
