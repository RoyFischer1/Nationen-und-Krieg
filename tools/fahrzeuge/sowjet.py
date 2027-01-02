"""Sowjetunion bis 1941: eigene Baupläne nach Massen und Fotos. x vorn, y rechts, z oben, Meter"""
from teile import *
from de_rad import seite, platte_f, spiegel
from pl import quer, _gespann
SU = (0.064, 0.080, 0.036, 1)
def umlack(f, alt, neu):
    """Lackfarbe eines übernommenen Fahrwerks tauschen, Verschmutzung bleibt"""
    p = np.array(alt[:3]); q = np.array(neu[:3]); seen = set()
    for k in [x[1] for x in f.parts] + [f.fest]:
        if id(k) in seen or k is None: continue
        seen.add(id(k))
        for i, c in enumerate(k.c): a = c[:, :3] @ p / (p @ p); r = np.linalg.norm(c[:, :3] - a[:, None] * p, axis=1) / np.maximum(a * np.linalg.norm(p), 1e-6); m = (r < .30) & (c[:, 3] > .9); c = c.copy(); c[m, :3] = a[m, None] * q; k.c[i] = c
        k._b = None; k.paint = neu
def dt(k, p, L=.34, y=0, gier=0):
    """Degtjarjow-MG in Kugelblende"""
    p = V(*p); k.ball(p, (.085, .095, .095), None, 16); mg(k, p + V(.05 * math.cos(gier), .05 * math.sin(gier), 0), L, .019, gier)
def haken(k, x, y, z, s=1): k.tube([(x, y, z + .05), (x + s * .07, y, z + .06), (x + s * .10, y, z), (x + s * .05, y, z - .045), (x + s * .01, y, z - .02)], .016, STEEL, 7)
def scheinwerfer(k, p, r=.085, stiel=.12): k.lampe(p, r, None, stiel, False)
def rohr45(g, x0=.0):
    """45-mm-Kanone 20-K mit Blende und gleichachsigem DT"""
    g.skin([[(x0 + .02 + .10 * math.cos(q), y, .19 * math.sin(q)) for q in np.linspace(-1.5, 1.5, 11)] for y in (-.27, .27)], None, False, True, (True, True)); g.box(x0 + .08, x0 + .135, -.10, .10, -.10, .10, None, .02)
    g.lathe((x0 + .12, 0, 0), X, [(.072, 0), (.072, .05), (.060, .07), (.058, .34), (.047, .36), (.040, .70), (.034, 1.24), (.034, 1.30), (.0225, 1.30), (.0225, 1.18), (0, 1.18)], 22); dt(g, (x0 + .11, .175, .01), .30); g.lathe((x0 + .10, -.175, .045), X, [(.030, 0), (.030, .03), (.018, .032), (0, .032)], 10, DARK)
    [g.bolt((x0 + .10, y, z), X, .012) for y in (-.23, .23) for z in (-.09, .09)]; return x0 + 1.42
def turm45(f, pos, konisch, r=.655, h=.60, heck=1.06, hb=.43, mgheck=False, handlauf=False, neig=.80):
    """Turm der T-26, BT und BA: rund mit ovalem Hecküberhang (1933) oder kegelig aus geneigten Platten (1937/38)"""
    t = f.turm; f.meta['turret'] = pos; a0 = math.asin(min(.98, hb / r)); bog = [(r * math.cos(a), r * math.sin(a)) for a in np.linspace(-math.pi + a0, math.pi - a0, 31)]; plan = bog + [(-heck + .10, hb), (-heck + .03, hb * .93), (-heck, hb * .74), (-heck, -hb * .74), (-heck + .03, -hb * .93), (-heck + .10, -hb)]
    t.lathe((0, 0, -.03), Z, [(r + .035, 0), (r + .035, .035), (r + .01, .045), (0, .045)], 44); up = lambda p, s: [(x * s, y * s) for x, y in p]; m = neig if konisch else 1.0
    ring = lambda z, s, zb=None: [(x * s, y * s, z if x > -r * .72 or zb is None else zb) for x, y in plan]
    # Überhang am Heck beginnt höher als der Turmring
    t.skin([ring(.012, 1.0, .13), ring(.03, 1.004, .145), ring(h - .035, m + (1.004 - m) * .08), ring(h - .008, m * .985), ring(h, m * .955)], None, True, True, (True, True), 40)
    for s in (-1, 1):
        n = V(.0, s, (1 - m) * r / h); q = r * (1 - (1 - m) * .52); F = quer(t.frame((.10, s * math.sqrt(max(.01, q * q - .01)) + s * .002, h * .55), X * -s, V(0, -s * (1 - m) * r, h)), s); F.haft = True; F.seh(0, 0, .17, .085, .035); F.haft = False; t.lathe((-.16, s * math.sqrt(q * q - .0256) - s * .01, h * .36), n, [(.035, 0), (.030, .022), (0, .026)], 12)
        if not konisch: [t.bolt((x, s * (hb + .001), z), V(0, s, 0), .009) for x in np.linspace(-heck + .16, -.62, 4) for z in (.19, h - .06)]
    if not konisch: [t.bolt((r * math.cos(a), r * math.sin(a), z), (math.cos(a), math.sin(a), 0), .010) for a in np.linspace(-1.9, 1.9, 21) if abs(a) > .52 for z in (.075, h - .055)]
    # Heckwand: Munitionsklappe, bei Bedarf Heck-MG
    hx = -heck * (m + (1 - m) * .45) - .002; H = t.frame((hx, 0, h * .56), Y, Z); H.n = V(-1, 0, .0); H.box(-.21, .21, -.13, .13, 0, .018, None, .006); H.bolts((-.18, -.10), (.18, -.10), 4, .009); H.bolts((-.18, .10), (.18, .10), 4, .009)
    if mgheck: t.ball((hx - .02, 0, h * .56), (.07, .09, .09), None, 14); mg(t, (hx - .06, 0, h * .56), .30, .018, math.pi)
    # Dach: zwei rechteckige Klappen, Richtschützen- und Kommandantenprisma, Lüfter
    D = t.frame((-.22, 0, h), X, Y); D.haft = True; w = .30 if konisch else .32; D.luke(-.25, .24, .015, w + .015, .018); D.luke(-.25, .24, -w - .015, -.015, .018); D.haft = False; f.meta['hatch'] = (-.22, -.17, h + .01); t.lukenmass = (-.22, -.17, h + .022, .15, 'eine')
    for s in (-1, 1): t.lathe((.27, s * .24, h - .01), Z, [(.075, 0), (.075, .02), (.050, .03), (.048, .13), (.058, .135), (.058, .20), (.03, .225), (0, .23)], 16); t.box(.30, .335, s * .24 - .028, s * .24 + .028, h + .14, h + .185, DARK, 0)
    t.lathe((.05, 0, h - .008), Z, [(.10, 0), (.10, .022), (.085, .03), (.085, .045), (0, .055)], 18)
    if handlauf:  # Handlaufantenne auf acht Stützen
        R = [(math.cos(a) * (r + .16) - .16, math.sin(a) * (r + .10), h + .16) for a in np.linspace(-2.45, 2.45, 29)] ; R = [(-heck - .06, -.36, h + .16)] + R + [(-heck - .06, .36, h + .16)]; t.tube(R, .016, None, 7); [t.rod((R[i][0], R[i][1], h + .16), (R[i][0] * .80 - .03, R[i][1] * .80, h - .10), .010, None, 6) for i in (1, 6, 11, 19, 24, 29)]
    g = f.rohr; f.meta['gun'] = (r * (m + (1 - m) * .5) - .06, 0, h * .50); L = rohr45(g); f.meta['muzzle'] = (L, 0, 0); return t

def _t26(id, konisch=False, flamm=False, handlauf=False):
    """T-26 auf dem Laufwerk der Vickers-Familie; Turm links versetzt, Fahrer rechts"""
    f, a = fahrwerk_von('pl_7tp', id, SU); umlack(f, a.paint, SU); f.meta['paint'] = list(SU[:3]); k = f.rumpf; k.paint = SU; tc, w = f.tc, f.meta['w']; hw = .86
    k.prism([(-2.05, .38), (1.48, .36), (2.02, .60), (2.10, .74), (2.04, .84), (.98, .97), (-2.05, .97), (-2.25, .74)], -hw, hw, None, .010); kotfluegel(k, [(-2.42, .64), (-2.22, .84), (1.75, .86), (2.28, .76), (2.42, .60)], .85, tc + w / 2 + .03, loop=f.loop)
    G = k.frame((1.51, 0, .905), V(-1, 0, .1226), Y); G.n = norm(V(.1226, 0, 1)); G.haft = True; G.luke(-.40, .38, -.50, .50, .014); G.haft = False; G.bolts((-.49, -.80), (.49, -.80), 9); G.bolts((-.49, .80), (.49, .80), 9); N = k.frame((2.075, 0, .69), Y, V(.08, 0, .14)); N.n = norm(V(.14, 0, -.05)); N.bolts((-.78, 0), (.78, 0), 15, .011)
    # Turmkasten: 1933 senkrecht, 1939 mit geneigten Seiten
    zt = 1.34; e = .09 if konisch else 0; x0, x1 = -.72, .74
    k.hull(spiegel([(x1 + .02, .845, .93), (x1 - (.20 if konisch else .0), .845 - e, zt), (x0, .845 - e, zt), (x0 - .02, .845, .93)]), None, .012)
    v = k.frame((x1 + (.02 if not konisch else -.09) - (0 if konisch else .009), 0, 1.13), Y, V(-(.22 if konisch else .02), 0, .41)); v.n = norm(V(.41, 0, .22 if konisch else .02)); v.haft = True; v.luke(.06, .64, -.17, .17, .018, 1); v.seh(.35, .05, .24, .075, .03); v.haft = False; v.bolts((-.78, -.18), (.0, -.18), 9, .011); v.bolts((-.72, .185), (.70, .185), 15, .011)
    for s in (-1, 1):
        S = quer(k.frame((0, s * (.845 - e * .5) + s * .002, 1.13), X * -s, V(0, -s * e, .41)), s); S.haft = True
        if not konisch: S.bolts((-.68, .17), (.68, .17), 14, .011); S.bolts((-.68, -.16), (.68, -.16), 14, .011); S.bolts((-s * .20, -.14), (-s * .20, .14), 4, .011)
        S.seh(-s * .46, .04, .17, .07, .03); S.haft = False; haken(k, 2.09, s * .52, .70); scheinwerfer(k, (1.38, s * .30, 1.02), .085, .10); T = k.frame((0, s * tc, .865), X, Y * s); T.n = Z; T.werkzeug('spaten' if s < 0 else 'stange', -.60, 0, 1.0); L = quer(k.frame((0, s * .862, .64), X * -s, Z), s); L.bolts((-1.95, .27), (1.40, .27), 26, .011); kasten(k, -1.72, -.98, min(s * .90, s * 1.16), max(s * .90, s * 1.16), .885, 1.07) if s > 0 else None
    # Motorraum mit Lufteinlass hinter dem Turm und quer liegendem Auspufftopf
    k.hull(spiegel([(-.70, .82, .92), (-.70, .80, 1.20), (-1.62, .78, 1.13), (-2.18, .76, .95)]), None, .010); D = k.frame((-1.02, .30, 1.176), V(1, 0, .076), Y); D.n = norm(V(-.076, 0, 1)); D.haft = True; D.luke(-.26, .24, -.40, .06, .014); D.luke(-.26, .24, .10, .44, .014); D.haft = False
    k.hull([V(x, y, z) for x, y, z in ((-.76, -.74, 1.16), (-.76, -.08, 1.16), (-1.32, -.74, 1.12), (-1.32, -.08, 1.12), (-.80, -.70, 1.31), (-.80, -.12, 1.31), (-1.28, -.70, 1.31), (-1.28, -.12, 1.31))], None, .012); Q = k.frame((-1.04, -.41, 1.312), X, Y); Q.haft = True; Q.gitter(-.21, .21, -.27, .27, 8, .018); Q.haft = False
    k.topf((-1.80, -.62, 1.16), (-1.80, .62, 1.16), .095); k.rod((-1.80, -.40, 1.02), (-1.80, -.40, 1.10), .035, RUST, 8); k.rod((-1.80, .62, 1.16), (-1.98, .74, 1.10), .032, RUST, 8); H = k.frame((-2.215, 0, .84), Y, V(.07, 0, .22)); H.n = norm(V(-.22, 0, .07)); H.haft = True; H.luke(-.34, .34, -.09, .08, .014); H.haft = False; [haken(k, -2.24, s * .50, .66, -1) for s in (-1, 1)]; f.meta['hook'] = [-2.32, .60]
    pos = (.02, -.20, zt + .03); turm45(f, pos, konisch, handlauf=handlauf, mgheck=konisch)
    if flamm:  # HT-133: Strahlrohr statt Kanone, DT daneben, Behälter im Kasten links
        g = f.rohr = Kit(SU); g.mgs = []; g.skin([[(.02 + .10 * math.cos(q), y, .19 * math.sin(q)) for q in np.linspace(-1.5, 1.5, 11)] for y in (-.27, .27)], None, False, True, (True, True)); g.lathe((.10, -.05, 0), X, [(.075, 0), (.075, .10), (.055, .13), (.052, .46), (.062, .47), (.062, .60), (.040, .61), (.040, .50), (0, .50)], 20); g.tube([(.10, -.05, -.10), (.30, -.05, -.095), (.56, -.05, -.06)], .013, STEEL, 7); dt(g, (.11, .175, .01), .32); f.meta['muzzle'] = (.72, -.05, 0)
    return f
def su_t26(): f = _t26('su_t26', False, handlauf=True); return aufmalen(f, f.turm, -.36, .22, '7', .17)
def su_t26s(): return _t26('su_t26s', True)
def su_ot133(): return _t26('su_ot133', True, True)

def _bt(id, sieben):
    """BT-5 und BT-7: Christie-Laufwerk mit vier grossen Rollen, spitzer Bug, flache Kettenabdeckung"""
    f = Fahrzeug(id, SU); p = f.paint; f.meta['tracked'] = True; f.meta['w'] = w = .262; tc = .985; r = .415; wh = r + .035; wx = [1.60, .56, -.46, -1.46] if sieben else [1.56, .52, -.48, -1.44]; le = (2.26, .74, .245); sp = (-2.32 if sieben else -2.26, .66, .30)
    f.raeder(laufrolle(r, w * .80, p, True, .86, 'scheibe' if sieben else 'loch', 8, .045), wx, wh, tc, r); f.raeder(laufrolle(le[2], w * .7, p, True, .995, 'scheibe', 0), [le[0]], le[1], tc, le[2]); sr = Kit(p); sr.merge(laufrolle(sp[2], w * .85, p, True, .84, 'loch', 6)); [sr.rod((math.cos(a) * sp[2] * .80, -w * .20, math.sin(a) * sp[2] * .80), (math.cos(a) * sp[2] * .80, w * .20, math.sin(a) * sp[2] * .80), .034, STEEL, 9) for a in np.linspace(0, 2 * math.pi, 7)[:-1]]; f.raeder(sr, [sp[0]], sp[1], tc, sp[2])
    f.kette(umlauf([(le[0], le[1], le[2] + .03), (sp[0], sp[1], sp[2] + .03)] + [(x, wh, r + .035) for x in wx], .03, [(x, wh + r + .035) for x in wx]), tc, w, .20, 'platte')
    k = f.rumpf; hw = .80; k.box(-2.30, 1.42, -hw, hw, .39, 1.10, None, .012)
    # Bug: Pyramidenstumpf, vorn nur 0,55 m breit, darin die Fahrerklappe
    k.hull(spiegel([(1.40, hw, .42), (1.40, hw, 1.06), (1.40, .70, 1.10), (2.52, .27, .56), (2.52, .27, .78), (2.42, .25, .84)]), None, .012); k.rod((2.30, -.62, .74), (2.30, .62, .74), .052, None, 14); [k.hull([V(x, s * y, z) for x, y, z in ((2.36, .26, .66), (2.36, .26, .80), (1.55, .72, .66), (1.55, .72, .82), (2.30, .60, .70), (2.30, .60, .78))], None, .008) for s in (-1, 1)]
    B = k.frame((1.91, 0, .985), V(-1, 0, .255), Y); B.n = norm(V(.255, 0, 1)); B.haft = True; B.box(-.10, .42, -.22, .22, 0, .016, None, .005); B.haft = False
    # Fahrerhaube mit zweiteiliger Klappe
    fz = 1.42 if sieben else 1.40; k.hull(spiegel([(1.44, .30, 1.04), (1.26, .28, fz), (.80, .34, fz + .02), (.80, .36, 1.06)]), None, .012); v = k.frame((1.352, 0, 1.23), Y, V(-.18, 0, .36)); v.n = norm(V(.36, 0, .18)); v.haft = True; v.luke(-.23, .23, -.12, .17, .020, 1); v.seh(-.10, .05, .16, .06, .03); v.haft = False
    if sieben: k.hull(spiegel([(1.10, .80, 1.06), (.86, .74, fz), (-.98, .74, fz), (-1.02, .80, 1.06)]), None, .014)
    else: k.hull(spiegel([(1.02, .78, 1.06), (.84, .76, fz), (-.92, .76, fz), (-.96, .78, 1.06)]), None, .012)
    k.lathe((.12, 0, fz - .01), Z, [(.70, 0), (.70, .03), (.66, .035), (0, .035)], 44)
    # Kettenabdeckung: gerades Blech auf ganzer Länge mit Gerät, darunter die Wanne doppelwandig
    zk = wh + r + .165; kotfluegel(k, [(-2.66, zk - .20), (-2.52, zk - .02), (1.86, zk), (2.48, zk - .05), (2.66, zk - .20)], hw - .01, tc + w / 2 + .025, .010, .025)
    for s in (-1, 1):
        L = quer(k.frame((0, s * (hw + .002), .74), X * -s, Z), s); [f.fest.lathe((x + .02, s * (hw - .02), wh + .02), (0, s, 0), [(.085, 0), (.085, .06), (.055, .075), (.050, .11), (0, .11)], 18) for x in wx]; L.bolts((-2.1, .27), (1.30, .27), 24, .010); L.bolts((-2.1, -.30), (1.30, -.30), 24, .010); S = quer(k.frame((-.05, s * (.775 if not sieben else .772), 1.24), X * -s, V(0, -s * (.02 if not sieben else .06), .36)), s); S.haft = True; S.seh(-s * .62, .05, .16, .065, .028); S.haft = False; S.bolts((-.80, .14), (.78, .14), 13, .010) if not sieben else None
        T = k.frame((0, s * tc, zk + .012), X, Y * s); T.n = Z; T.werkzeug('spaten' if s < 0 else 'stange', .30, 0, 1.0); kasten(k, -1.52, -.80, min(s * .86, s * 1.10), max(s * .86, s * 1.10), zk + .01, zk + .19); scheinwerfer(k, (1.62, s * .52, 1.10), .095, .12); haken(k, 2.50, s * .19, .66); [k.box(x - .03, x + .03, min(s * .86, s * 1.10), max(s * .86, s * 1.10), zk + .008, zk + .045, TRACK, 0) for x in (-.55, -.42, -.29, -.16)]
    # Motorraum: schräge Schultern, Luftfilterpilz, Kühlergitter, Heck mit Auspuff
    if sieben: k.hull(spiegel([(-.96, .76, 1.06), (-.96, .60, fz - .02), (-1.72, .60, fz - .04), (-2.36, .74, 1.10), (-2.38, .76, 1.04)]), None, .014)
    else: k.hull(spiegel([(-.90, .76, 1.06), (-.90, .56, fz - .02), (-1.66, .56, fz - .05), (-2.30, .74, 1.10), (-2.34, .76, 1.04)]), None, .012)
    k.lathe((-1.30, 0, fz - .05), Z, [(.20, 0), (.20, .07), (.235, .08), (.235, .115), (.18, .15), (.05, .165), (0, .165)], 26); a_, b_ = V(-1.70, 0, fz - .045), V(-2.34, 0, 1.105); D = k.frame((a_ + b_) / 2, a_ - b_, Y); D.n = norm(V(-(a_ - b_)[2], 0, (a_ - b_)[0])); D.haft = True; D.gitter(-.27, .28, -.52, .52, 9, .03); D.haft = False
    if sieben: k.hull(spiegel([(-1.76, .52, fz - .02), (-1.86, .52, fz + .07), (-2.20, .52, fz - .10), (-2.32, .52, fz - .24)]), shade(p, .55), .01)
    for s in (-1, 1): k.tube([(-2.28, s * .22, .98), (-2.46, s * .22, 1.02), (-2.66, s * .22, .98)], .052, RUST, 12); haken(k, -2.36, s * .44, .62, -1)
    k.hull(spiegel([(-2.28, .76, .42), (-2.28, .76, 1.06), (-2.44, .66, .92), (-2.44, .66, .58)]), None, .012)
    if not sieben: k.topf((-2.08, -.44, 1.36), (-2.08, .44, 1.36), .12); [k.rod((-2.08, y, 1.24), (-2.04, y, 1.10), .04, RUST, 8) for y in (-.25, .25)]
    f.meta['hook'] = [-2.56, .60]; turm45(f, (.12, 0, fz + .02), sieben, .66 if sieben else .655, .60, 1.06, .42, sieben, not sieben, .79); return f
def su_bt5(): return _bt('su_bt5', False)
def su_bt7(): f = _bt('su_bt7', True); return aufmalen(f, f.turm, -.30, .30, '24', .20)

def _t34(id, f34, turm=None):
    """T-34 mit geschweisstem Zweimannturm: 1940 mit L-11, 1941 mit F-34"""
    f = Fahrzeug(id, SU); p = f.paint; f.meta['tracked'] = True; f.meta['w'] = w = .54; tc = 1.225; r = .415; wh = r + .045; wx = [1.92, 1.03, .02, -.86, -1.76]; le = (2.56, .70, .255); sp = (-2.58, .72, .315)
    f.raeder(laufrolle(r, w * .72, p, True, .865, 'loch', 10, .06), wx, wh, tc, r); f.raeder(laufrolle(le[2], w * .62, p, True, .995, 'loch', 6), [le[0]], le[1], tc, le[2]); sr = Kit(p); sr.merge(laufrolle(sp[2], w * .62, p, True, .995, 'loch', 6)); [sr.rod((math.cos(a) * sp[2] * .84, -w * .16, math.sin(a) * sp[2] * .84), (math.cos(a) * sp[2] * .84, w * .16, math.sin(a) * sp[2] * .84), .036, STEEL, 10) for a in np.linspace(0, 2 * math.pi, 7)[:-1]]; f.raeder(sr, [sp[0]], sp[1], tc, sp[2])
    f.kette(umlauf([(le[0], le[1], le[2] + .035), (sp[0], sp[1], sp[2] + .035)] + [(x, wh, r + .04) for x in wx], .03, [(x, wh + r + .04) for x in wx]), tc, w, .172, 'platte')
    k = f.rumpf; hw = .935; zo = 1.555; zs = 1.06; ys = 1.445
    k.prism([(-2.42, .42), (2.20, .42), (2.78, .86), (2.80, .96), (2.74, zs + .005), (-2.86, zs + .005), (-2.86, .92)], -hw, hw, None, .014)
    # Oberwanne: Bug 60 Grad, Seiten 40 Grad, Heck 47 Grad geneigt
    k.hull(spiegel([(2.80, .93, .95), (2.84, .60, .965), (2.70, 1.06, zs), (2.36, ys, zs), (-2.44, ys, zs), (-2.88, 1.20, zs), (1.56, .945, zo), (-2.30, .92, zo), (-2.86, .92, .98)]), None, .010)
    k.rod((2.775, -.93, .955), (2.775, .93, .955), .075, None, 16)
    B = k.frame((2.18, 0, 1.262), Y, V(-1.24, 0, .60)); B.n = norm(V(.60, 0, 1.24)); B.haft = True
    # Fahrerluke links, Kugelblende rechts, Schlepphaken, Scheinwerfer
    u = -.40; [B.box(u - .30, u + .30, -.10, .52, 0, .055, None, .03)]
    if f34: [B.box(u + q - .075, u + q + .075, .24, .40, .03, .085, None, .015) for q in (-.13, .13)]; [B.box(u + q - .05, u + q + .05, .28, .33, .08, .088, DARK, 0) for q in (-.13, .13)]
    else: B.box(u - .13, u + .13, .30, .50, .03, .12, None, .03); B.box(u - .08, u + .08, .36, .43, .115, .122, DARK, 0)
    [k.rod(B.at(u + e * .20, .53, .03), B.at(u + e * .08, .53, .03), .024, None, 8) for e in (-1, 1)]; B.bolts((u - .24, -.05), (u + .24, -.05), 4, .014); B.haft = False
    c = B.at(.42, .16, .02); k.lathe(c - B.n * .02, B.n, [(.235, 0), (.225, .03), (.17, .085), (.10, .11), (0, .11)], 28); dt(k, c + V(.10, 0, .06), .30); [k.bolt(c + (B.u * math.cos(q) + B.v * math.sin(q)) * .20 + B.n * .025, B.n, .014) for q in np.linspace(0, 6.283, 9)[:-1]]
    for s in (-1, 1): Hk = B.at(s * .60, -.50, 0); k.box(Hk[0] - .02, Hk[0] + .16, Hk[1] - .035, Hk[1] + .035, Hk[2] - .10, Hk[2] + .05, None, .02); haken(k, Hk[0] + .13, Hk[1], Hk[2] - .02); [B.bolt(s * .60 + a, -.40, .02) if hasattr(B, 'bolt') else k.bolt(B.at(s * .60 + a, -.42, 0), B.n, .016) for a in (-.09, 0, .09)]
    scheinwerfer(k, tuple(B.at(-.86, .10, .16)), .10, .10); scheinwerfer(k, tuple(B.at(.80, .10, .16)), .10, .10) if not f34 else None
    # Kettenabdeckung: schmale Bleche vorn und hinten gerundet
    kotfluegel(k, [(-3.02, .80), (-2.92, 1.00), (-2.74, zs + .03), (2.44, zs + .03), (2.76, 1.02), (2.98, .86)], hw + .02, tc + w / 2 + .01, .010, .03)
    for s in (-1, 1):
        S = quer(k.frame((-.2, s * 1.195, 1.3075), X * -s, V(0, -s * (ys - .932), zo - zs)), s); S.haft = True; [k.tube([S.at(-s * x - .10, .02, 0), S.at(-s * x - .08, .02, .05), S.at(-s * x + .08, .02, .05), S.at(-s * x + .10, .02, 0)], .012, None, 7) for x in ((1.35, .35, -.55, -1.6) if f34 else (1.3, -1.5))]; S.haft = False
        if f34:  # kantige Zusatztanks hinten seitlich
            for x in (-1.45, -.62): k.hull([V(x + a, s * y, z) for a in (-.33, .33) for y, z in ((1.425, zs + .03), (1.20, zs + .31), (1.44, zs + .33), (1.47, zs + .07))], None, .015)
        else: kasten(k, -1.55, -.75, min(s * 1.22, s * 1.46), max(s * 1.22, s * 1.46), zs + .03, zs + .21)
        T = quer(k.frame((.55, s * 1.24, zs + .22), X * -s, V(0, -s * .5, .5)), s); k.box(.30, 1.02, min(s * 1.36, s * 1.48), max(s * 1.36, s * 1.48), zs + .035, zs + .12, WOOD, .01); L = quer(k.frame((0, s * (hw + .002), .72), X * -s, Z), s); L.bolts((-2.3, -.25), (2.0, -.25), 22, .012); [f.fest.lathe((x + .10, s * (hw - .02), wh + .06), (0, s, 0), [(.10, 0), (.10, .07), (.065, .09), (.06, .12), (0, .12)], 18) for x in wx]
    if f34: seil(k, [(1.4, -1.40, zs + .06), (.2, -1.42, zs + .06), (-.3, -1.40, zs + .10), (-.4, -1.32, zs + .12), (.4, -1.33, zs + .10), (1.35, -1.33, zs + .10)], .014)
    # Motordeck: Mittelhaube, seitliche Lamellen, Netzgitter am Heck
    k.hull(spiegel([(-.80, .30, zo - .02), (-.84, .27, zo + .075), (-1.72, .27, zo + .075), (-1.76, .30, zo - .02)]), None, .012); D = k.frame((-1.28, 0, zo + .002), X, Y); D.haft = True; [D.gitter(-.42, .42, s * .60 - .22, s * .60 + .22, 10, .022) for s in (-1, 1)]; D.haft = False; k.hull(spiegel([(-1.80, .62, zo - .02), (-1.84, .60, zo + .05), (-2.24, .60, zo + .05), (-2.28, .62, zo - .02)]), shade(p, .55), .008); D2 = k.frame((-2.04, 0, zo + .052), X, Y); D2.haft = True; [D2.box(-.19, .19, y - .006, y + .006, 0, .010, None, 0) for y in np.linspace(-.54, .54, 13)]; D2.haft = False
    H = k.frame((-2.60, 0, 1.275), Y, V(.56, 0, .56)); H.n = norm(V(-1, 0, 1)); H.haft = True; k.lathe(H.at(0, .06, 0), H.n, [(.26, 0), (.26, .025), (.24, .03), (0, .03)], 28); [k.bolt(H.at(.225 * math.cos(q), .06 + .225 * math.sin(q), .03), H.n, .014) for q in np.linspace(0, 6.283, 13)[:-1]]; H.bolts((-.88, .33), (.88, .33), 11, .015); H.bolts((-1.0, -.31), (1.0, -.31), 13, .015); H.haft = False
    for s in (-1, 1): e = H.at(s * .48, .02, 0); k.tube([e, e + V(-.10, 0, .05), e + V(-.22, 0, -.01), e + V(-.27, 0, -.07)], .075, RUST, 14); haken(k, -2.90, s * .62, .80, -1)
    f.meta['hook'] = [-2.95, .72]; (turm(f, zo) if turm else _turm34(f, f34, zo)); return f
def _turm34(f, f34, zo):
    t = f.turm; f.meta['turret'] = (.60, 0, zo + .03); h = .74
    t.lathe((0, 0, -.045), Z, [(.76, 0), (.76, .045), (.72, .05), (0, .05)], 48)
    unten = [(.80, .30), (.66, .47), (.14, .745), (-.42, .70), (-.98, .46), (-1.06, .36)]; oben = [(.56, .23), (.46, .36), (.10, .52), (-.36, .50), (-.76, .355), (-.83, .28)]
    R = lambda q, z, zh=None: [(x, y, z if x > -.70 or zh is None else zh) for x, y in q] + [(x, -y, z if x > -.70 or zh is None else zh) for x, y in q[::-1]]
    mid = lambda a: [(x + (X_ - x) * a, y + (Y_ - y) * a) for (x, y), (X_, Y_) in zip(unten, oben)]
    t.skin([R(mid(.0), .005, .115), R(mid(.03), .03, .135), R(mid(.94), h - .045), R(mid(1.0), h - .015), R([(x * .985, y * .97) for x, y in oben], h)], None, True, True, (True, True), 34)
    # Nahtwülste der gebogenen Seitenplatte, Sehschlitz und Pistolenklappe
    for s in (-1, 1):
        t.tube([(a[0], s * a[1], z) for a, z in ((mid(.02)[1], .05), (mid(.5)[1], h * .5), (mid(.97)[1], h - .03))], .016, None, 7); t.tube([(a[0], s * a[1], z) for a, z in ((mid(.02)[4], .15), (mid(.5)[4], h * .5), (mid(.97)[4], h - .03))], .012, None, 7)
        n = norm(V(.18, s, .34)); c = V(.20, s * .605, h * .56); t.hull([c + V(a, s * b, z) for a, b, z in ((-.10, -.03, -.09), (.12, -.06, -.09), (-.08, -.07, .09), (.10, -.10, .09), (-.05, .065, -.03), (.08, .04, -.03), (-.05, .045, .04), (.08, .02, .04))], None, .014); t.box(c[0] - .02, c[0] + .05, min(c[1] + s * .052, c[1] + s * .058), max(c[1] + s * .052, c[1] + s * .058), c[2] - .012, c[2] + .008, DARK, 0); t.lathe((-.26, s * .625, h * .42), norm(V(-.05, s, .3)), [(.055, 0), (.050, .02), (.022, .03), (.018, .045), (0, .05)], 14)
        t.tube([(.40, s * .30, h - .01), (.40, s * .30, h + .05), (.46, s * .30, h + .05), (.46, s * .30, h - .01)], .012, None, 7)
    H = t.frame((-.97, 0, h * .56), Y, V(.23, 0, h - .13)); H.n = norm(V(-(h - .13), 0, .23)); H.haft = True; H.box(-.22, .22, -.17, .18, 0, .022, None, .02); [H.bolts((a, -.13), (a, .14), 3, .013) for a in (-.18, .18)]; H.bolts((-.09, .145), (.09, .145), 2, .013); H.haft = False
    # grosse trapezförmige Luke, Winkelspiegel, Lüfterhaube
    a, b = -.66, -.10; t.hull([(x, y, z) for x, y in ((a, .28), (a, -.28), (b, -.42), (b, .42)) for z in (h - .01, h + .035)], None, .014); t.box(b - .02, b + .035, -.40, .40, h + .01, h + .06, None, .015); t.lathe((-.36, .0, h + .034), Z, [(.085, 0), (.08, .012), (0, .014)], 18); f.meta['hatch'] = (-.36, 0, h + .03); t.lukenmass = (-.36, 0, h + .036, .27, 'eine')
    t.lathe((.22, -.26, h - .01), Z, [(.10, 0), (.10, .025), (.072, .035), (.070, .12), (.082, .125), (.082, .20), (.05, .225), (0, .23)], 18); t.box(.282, .306, -.30, -.22, h + .135, h + .185, DARK, 0); t.lathe((.24, .20, h - .01), Z, [(.13, 0), (.12, .035), (.05, .06), (0, .062)], 22); t.antenne((-.10, .62, .20), 1.5) if False else None
    g = f.rohr; f.meta['gun'] = (.66, 0, h * .47)
    if f34:
        g.hull([(x, y, z) for x, y, z in [(-.10, s * .28, z) for s in (-1, 1) for z in (-.20, .20)] + [(.20, s * .245, z) for s in (-1, 1) for z in (-.175, .165)] + [(.34, s * .15, z) for s in (-1, 1) for z in (-.15, .11)]], None, .02); g.hull([(x, y, z) for x, y, z in [(.12, s * .115, z) for s in (-1, 1) for z in (-.10, .20)] + [(.62, s * .10, z) for s in (-1, 1) for z in (-.02, .165)] + [(.62, s * .06, -.07) for s in (-1, 1)] + [(.30, s * .115, -.13) for s in (-1, 1)]], None, .02)
        g.lathe((.55, 0, .055), X, [(.082, 0), (.082, .06), (.066, .08), (.058, .55), (.053, 1.35), (.053, 1.64), (.0385, 1.64), (.0385, 1.45), (0, 1.45)], 26); f.meta['muzzle'] = (2.19, 0, .055)
    else:  # L-11: rundlicher Rüssel über dem Rücklaufzylinder
        g.hull([(x, y, z) for x, y, z in [(-.10, s * .27, z) for s in (-1, 1) for z in (-.20, .20)] + [(.12, s * .24, z) for s in (-1, 1) for z in (-.18, .17)]], None, .02); g.skin([[(x, a * math.sin(q), c + b * math.cos(q)) for q in np.linspace(0, 2 * math.pi, 21)[:-1]] for x, a, b, c in ((.08, .165, .19, .04), (.22, .150, .175, .06), (.36, .125, .150, .09), (.50, .10, .115, .12), (.57, .06, .065, .13))], None, True, True, (True, True))
        g.lathe((.30, 0, -.025), X, [(.085, 0), (.085, .10), (.068, .12), (.060, .60), (.056, 1.16), (.056, 1.22), (.0385, 1.22), (.0385, 1.05), (0, 1.05)], 26); f.meta['muzzle'] = (1.52, 0, -.025)
    dt(g, (.12, .215, .02), .28); g.lathe((.16, -.205, .07), X, [(.036, 0), (.036, .035), (.020, .037), (0, .037)], 12, DARK)
def su_t34(): f = _t34('su_t34', True); return aufmalen(f, f.turm, -.42, .26, '13', .22)
def su_t34a(): return _t34('su_t34a', False)

def _kv(id, kv2):
    """KV: sechs gefederte Stahlrollen, breite Kette, senkrechte Seiten; Turm des KV-1 (F-32) oder KV-2 (152 mm)"""
    f = Fahrzeug(id, SU); p = f.paint; f.meta['tracked'] = True; f.meta['w'] = w = .68; tc = 1.31; r = .30; wh = r + .05; wx = [2.07, 1.27, .47, -.33, -1.13, -1.93]; le = (2.82, .82, .345); sp = (-2.86, .76, .375); rz = 1.10; rol = [1.55, .05, -1.45]
    f.raeder(laufrolle(r, w * .80, p, True, .995, 'rippen', 8, .10), wx, wh, tc, r); f.raeder(laufrolle(le[2], w * .66, p, True, .995, 'rippen', 8), [le[0]], le[1], tc, le[2]); f.raeder(laufrolle(.15, w * .55, p, True, .80), rol, rz - .02, tc, .15); f.raeder(triebrad(sp[2], w * .80, p, 16, 'loch', 8), [sp[0]], sp[1], tc, sp[2])
    f.kette(umlauf([(le[0], le[1], le[2] + .035), (sp[0], sp[1], sp[2] + .025)] + [(x, wh, r + .04) for x in wx] + [(x, rz, .17) for x in rol], .03, [(x, rz + .17) for x in rol]), tc, w, .162, 'platte')
    k = f.rumpf; hw = .955; zd = 1.62; zf = 1.345
    k.prism([(-2.75, .46), (2.35, .46), (2.98, .80), (3.02, .96), (2.30, 1.24), (2.06, zd), (-2.30, zd), (-2.92, 1.36), (-3.05, 1.06), (-3.02, .70)], -hw, hw, None, .014)
    # obere Wanne reicht über die Kettenabdeckung
    v = k.frame((2.18, 0, 1.43), Y, V(-.24, 0, .38)); v.n = norm(V(.38, 0, .24)); v.haft = True; v.box(-.30, .22, -.10, .13, 0, .055, None, .02); v.box(-.16, .08, -.02, .02, .05, .058, DARK, 0); v.haft = False; c = v.at(-.55, .02, 0); k.lathe(c - v.n * .02, v.n, [(.185, 0), (.175, .05), (.12, .09), (0, .09)], 24); dt(k, c + v.n * .06, .28); scheinwerfer(k, tuple(v.at(.62, -.16, .14)), .10, .10); G = k.frame((2.66, 0, 1.10), Y, V(-.72, 0, .28)); G.n = norm(V(.28, 0, .72)); G.bolts((-.86, -.30), (.86, -.30), 13, .018); G.bolts((-.86, .30), (.86, .30), 13, .018)
    k.lathe((1.38, .0, zd - .01), Z, [(.29, 0), (.29, .03), (.27, .04), (0, .04)], 28); [k.box(1.70, 1.82, y - .07, y + .07, zd - .01, zd + .06, None, .015) for y in (-.42, .30)]
    for s in (-1, 1):
        ya = tc + w / 2 + .02; k.box(-3.10, 2.62, min(s * hw, s * ya), max(s * hw, s * ya), zf - .018, zf, None, 0); k.sheet((2.62, s * hw, zf - .009), (2.62, s * ya, zf - .009), (3.02, s * ya, zf - .10), (3.02, s * hw, zf - .10), .014); k.sheet((3.02, s * hw, zf - .10), (3.02, s * ya, zf - .10), (3.22, s * ya, zf - .34), (3.22, s * hw, zf - .34), .014); k.sheet((-3.10, s * hw, zf - .009), (-3.10, s * ya, zf - .009), (-3.34, s * ya, zf - .20), (-3.34, s * hw, zf - .20), .014)
        [k.hull([V(x + d, s * y, z) for y, z in ((hw, zf), (hw, zf + .16), (ya - .04, zf)) for d in (-.008, .008)], None, .003) for x in (2.05, 1.05, .05, -.95, -1.95, -2.85)]; k.box(-3.10, 2.62, min(s * ya, s * (ya - .012)), max(s * ya, s * (ya - .012)), zf - .05, zf + .004, None, 0)
        kasten(k, -.02, .96, min(s * 1.0, s * 1.42), max(s * 1.0, s * 1.42), zf + .005, zf + .27); kasten(k, 1.14, 1.96, min(s * 1.0, s * 1.38), max(s * 1.0, s * 1.38), zf + .005, zf + .25) if s < 0 else seil(k, [(1.95, 1.2, zf + .03), (1.10, 1.24, zf + .03), (1.05, 1.36, zf + .04), (1.90, 1.38, zf + .04)], .018)
        T = k.frame((0, s * 1.22, zf + .006), X, Y * s); T.n = Z; T.werkzeug('spaten' if s < 0 else 'stange', -1.0, 0, 1.2); k.lathe((-1.85, s * (hw - .03), 1.16), (0, s, 0), [(.0, 0), (.0, 0)], 6) if False else None; L = quer(k.frame((0, s * (hw + .002), .86), X * -s, Z), s); L.bolts((-2.6, .20), (2.2, .20), 25, .014); [f.fest.lathe((x + .28, s * (hw - .02), .66), (0, s, 0), [(.12, 0), (.12, .10), (.075, .12), (.07, .16), (0, .16)], 18) for x in wx]; [f.fest.hull([V(x + .28, s * (hw + .11) + d, .66 + e) for d in (-.03, .03) for e in (-.07, .07)] + [V(x, s * (hw + .13) + d, wh + e) for d in (-.03, .03) for e in (-.06, .06)], None, .015) for x in wx]
        haken(k, 3.03, s * .56, .82); haken(k, -3.10, s * .56, .84, -1); k.tube([(2.90, s * .40, .98), (3.02, s * .40, 1.04), (3.06, s * .56, 1.02)], .012, STEEL, 7) if False else None
    # Motordeck: runde Luke mit Buckel, zwei Kühlerhauben, Auspuffstutzen, Heckgitter
    D = k.frame((-1.35, 0, zd), X, Y); D.haft = True; D.luke(-.42, .34, -.42, .42, .022); D.haft = False; k.lathe((-1.32, 0, zd + .015), Z, [(.24, 0), (.22, .05), (.10, .075), (0, .08)], 26); k.lathe((-2.08, -.44, zd - .01), Z, [(.21, 0), (.21, .035), (.19, .045), (0, .045)], 24); k.lathe((-2.08, .44, zd - .01), Z, [(.21, 0), (.21, .035), (.19, .045), (0, .045)], 24)
    for s in (-1, 1): k.hull(spiegel([(-.80, .0, zd)]), None) if False else None; k.hull([V(x, s * y, z) for x, y, z in ((-.92, .54, zd - .01), (-.92, .86, zd - .01), (-1.80, .54, zd - .01), (-1.80, .86, zd - .01), (-.96, .58, zd + .075), (-.96, .82, zd + .075), (-1.76, .58, zd + .075), (-1.76, .82, zd + .075))], shade(p, .6), .01); Q = k.frame((-1.36, s * .70, zd + .077), X, Y); Q.haft = True; [Q.box(x - .006, x + .006, -.12, .12, 0, .009, None, 0) for x in np.linspace(-.36, .36, 13)]; Q.haft = False; k.tube([(-2.02, s * .74, zd - .02), (-2.02, s * .74, zd + .09), (-2.16, s * .74, zd + .13)], .060, RUST, 12)
    k.hull(spiegel([(-2.40, .90, 1.60), (-2.44, .90, 1.645), (-3.02, .90, 1.385), (-3.02, .90, 1.33)]), shade(p, .55), .01); f.meta['hook'] = [-3.12, .78]
    t = f.turm; f.meta['turret'] = (.42, 0, zd + .02); t.lathe((0, 0, -.03), Z, [(.92, 0), (.92, .03), (.88, .04), (0, .04)], 48)
    if kv2:  # hoher Kasten für die Haubitze M-10T
        h = 1.40; pl = [(.86, .74), (.52, 1.03), (-1.16, 1.03), (-1.22, .96)]; plan = pl + [(x, -y) for x, y in pl[::-1]]; ring = lambda s, z, zb=None: [(x * s, y * s, z if zb is None or x > -.9 else zb) for x, y in plan]
        t.skin([ring(1.0, .01, .10), ring(1.005, .035, .13), ring(.915, h - .05), ring(.895, h - .015), ring(.87, h)], None, True, False, (True, True)); [t.tube([(x * a, s * y * a, z) for a, z in ((1.0, .04), (.905, h - .04))], .020, None, 7) for x, y in pl[:3] for s in (-1, 1)]
        for s in (-1, 1): [t.tube([(x, s * 1.0, z), (x, s * 1.045, z), (x + .26, s * 1.045, z), (x + .26, s * 1.0, z)], .014, None, 7) for x, z in ((-.60, .38), (-.60, .72))]; F = quer(t.frame((.18, s * .975, .66), X * -s, V(0, -s * .10, 1)), s); F.haft = True; F.seh(0, .0, .20, .10, .04); F.haft = False; t.lathe((-.28, s * .985, .52), (0, s, .1), [(.045, 0), (.040, .02), (0, .025)], 14)
        t.lathe((-.48, -.42, h - .01), Z, [(.27, 0), (.27, .035), (.24, .045), (0, .045)], 28); f.meta['hatch'] = (-.48, -.42, h + .04); t.lukenmass = (-.48, -.42, h + .037, .23, 'eine'); [t.lathe((x, y, h - .01), Z, [(.075, 0), (.075, .03), (.055, .04), (.052, .14), (.062, .145), (.062, .20), (0, .22)], 16) for x, y in ((.30, -.50), (.30, .50), (-.80, .44))]; t.lathe((.06, .10, h - .01), Z, [(.13, 0), (.12, .035), (0, .06)], 20)
        H = t.frame((-1.17, 0, .72), Y, V(.10, 0, 1)); H.n = V(-1, 0, .1); H.haft = True; H.box(-.42, .42, -.44, .40, 0, .035, None, .025); [H.box(-.46, -.36, v - .05, v + .05, 0, .06, None, .02) for v in (-.28, .24)]; H.haft = False; t.ball((-1.22, .68, .62), (.08, .10, .10), None, 14); mg(t, (-1.27, .68, .62), .30, .018, math.pi)
        g = f.rohr; f.meta['gun'] = (.80, 0, .60); g.box(-.06, .10, -.44, .44, -.36, .40, None, .05); g.hull([(x, y, z) for x, y, z in [(.06, s * .34, z) for s in (-1, 1) for z in (-.28, .30)] + [(.34, s * .24, z) for s in (-1, 1) for z in (-.22, .22)]], None, .05); [g.bolt((.10, y, z), X, .024) for y in (-.39, .39) for z in (-.28, -.10, .10, .30)]
        g.lathe((.30, 0, 0), X, [(.19, 0), (.19, .05), (.165, .07), (.150, .40), (.185, .42), (.185, .54), (.142, .56), (.128, 1.02), (.150, 1.04), (.150, 1.14), (.128, 1.16), (.124, 1.62), (.076, 1.62), (.076, 1.3), (0, 1.3)], 28); dt(g, (.12, .34, .06), .28); f.meta['muzzle'] = (1.92, 0, 0)
    else:
        h = .80; pl = [(1.04, .42), (.92, .60), (.36, .90), (-.70, .90), (-1.18, .72), (-1.46, .56), (-1.50, .46)]; plan = pl + [(x, -y) for x, y in pl[::-1]]; ring = lambda s, z, zb=None: [(x * s, y * s, z if zb is None or x > -.95 else zb) for x, y in plan]
        t.skin([ring(.985, .01, .16), ring(1.0, .035, .19), ring(.90, h - .06), ring(.875, h - .015), ring(.85, h)], None, True, True, (True, True), 26)
        for s in (-1, 1): [t.tube([(x, s * .92, .18), (x, s * .965, .20), (x + .22, s * .965, .20), (x + .22, s * .92, .18)], .014, None, 7) for x in (-.55,)]; F = quer(t.frame((.10, s * .868, .44), X * -s, V(0, -s * .10, .72)), s); F.haft = True; F.seh(0, .03, .20, .09, .04); F.haft = False; t.lathe((-.22, s * .875, .34), (0, s, .14), [(.05, 0), (.045, .02), (0, .026)], 14); [t.tube([(x, s * .62, h - .01), (x, s * .62, h + .05), (x + .06, s * .62, h + .05), (x + .06, s * .62, h - .01)], .014, None, 7) for x in (.30, -.90)]
        t.lathe((-.52, 0, h - .01), Z, [(.31, 0), (.31, .035), (.28, .045), (0, .045)], 30); f.meta['hatch'] = (-.52, 0, h + .035); t.lukenmass = (-.52, 0, h + .037, .27, 'eine'); [t.lathe((x, y, h - .01), Z, [(.075, 0), (.075, .03), (.055, .04), (.052, .13), (.062, .135), (.062, .19), (0, .21)], 16) for x, y in ((.36, -.40), (.36, .40), (-1.02, -.34), (-1.02, .34))]; t.lathe((.02, .20, h - .01), Z, [(.13, 0), (.12, .035), (0, .06)], 20)
        hx = -1.375; t.ball((hx, 0, .46), (.09, .12, .12), None, 16); mg(t, (hx - .06, 0, .46), .30, .018, math.pi); g = f.rohr; f.meta['gun'] = (.96, 0, .39); g.skin([[(-.04 + .20 * math.cos(q), y, .29 * math.sin(q)) for q in np.linspace(-1.5, 1.5, 13)] for y in (-.36, .36)], None, False, True, (True, True)); g.hull([(x, y, z) for x, y, z in [(.10, s * .125, z) for s in (-1, 1) for z in (-.20, .15)] + [(.58, s * .10, z) for s in (-1, 1) for z in (-.17, .06)]], None, .03)
        g.lathe((.45, 0, .03), X, [(.095, 0), (.095, .07), (.070, .09), (.060, .60), (.055, 1.30), (.055, 1.46), (.0385, 1.46), (.0385, 1.25), (0, 1.25)], 26); dt(g, (.12, .245, .02), .28); f.meta['muzzle'] = (1.91, 0, .03)
    return f
def su_kv1(): f = _kv('su_kv1', False); return aufmalen(f, f.turm, -.62, .42, '5', .28)
def su_kv2(): return _kv('su_kv2', True)

def su_t28():
    """T-28: Hauptturm mit 76-mm L-10, zwei MG-Türmchen neben dem Fahrer, zwölf kleine Rollen je Seite hinter Schürzen"""
    f = Fahrzeug('su_t28', SU); p = f.paint; f.meta['tracked'] = True; f.meta['w'] = w = .38; tc = 1.21; r = .175; wh = r + .05; wx = [2.30 - i * .405 for i in range(12)]; le = (3.22, .84, .36); sp = (-3.20, .80, .38); rz = 1.30; rol = [2.0, .7, -.6, -1.9]
    f.raeder(laufrolle(r, w * .8, p, True, .80, 'scheibe', 0), wx, wh, tc, r); f.raeder(leitrad(le[2], w * .8, p, 'speichen', 8), [le[0]], le[1], tc, le[2]); f.raeder(laufrolle(.12, w * .6, p, False, .8), rol, rz - .02, tc, .12); f.raeder(triebrad(sp[2], w * .85, p, 20, 'loch', 8), [sp[0]], sp[1], tc, sp[2])
    f.kette(umlauf([(le[0], le[1], le[2] + .035), (sp[0], sp[1], sp[2] + .025)] + [(x, wh, r + .035) for x in wx] + [(x, rz, .14) for x in rol], .03, [(x, rz + .14) for x in rol]), tc, w, .125, 'zahn')
    k = f.rumpf; hw = .96; zs = 1.52
    k.prism([(-3.05, .52), (2.55, .50), (3.42, .84), (3.55, 1.02), (3.46, 1.20), (2.10, 1.46), (-3.30, 1.46), (-3.45, 1.10)], -hw, hw, None, .014)
    for s in (-1, 1):
        ya = tc + w / 2 + .045; pr = [(2.62, .40), (3.02, .72), (2.90, 1.22), (2.55, 1.36), (-2.62, 1.36), (-2.95, 1.12), (-2.95, .66), (-2.62, .40)]; k.prism(pr, min(s * ya, s * (ya - .016)), max(s * ya, s * (ya - .016)), None, 0); S = quer(k.frame((0, s * ya, .86), X * -s, Z), s); S.haft = True; S.bolts((-2.5, .42), (2.5, .42), 28, .013); S.bolts((-2.5, -.38), (2.5, -.38), 28, .013); [S.bolts((x, -.34), (x, .38), 6, .012) for x in (-1.55, -.52, .52, 1.55)]
        [S.box(-s * x - .15, -s * x + .15, .17, .33, 0, .004, DARK, 0) for x in (2.0, .95, -.10, -1.15, -2.2)]; [k.lathe((x, s * (ya + .001), .60), (0, s, 0), [(.075, 0), (.07, .012), (.03, .018), (0, .018)], 14) for x in (2.1, 1.3, .5, -.3, -1.1, -1.9)]; S.haft = False
    kotfluegel(k, [(-3.72, .92), (-3.50, 1.22), (-3.20, zs), (2.75, zs), (3.30, 1.36), (3.72, 1.02)], hw - .02, tc + w / 2 + .06, .010, .035)
    # Aufbau: Kampfraum breit bis über die Ketten, davor Fahrerkabine
    k.hull(spiegel([(1.62, 1.22, 1.44), (1.62, 1.22, 1.96), (-.92, 1.22, 1.96), (-.92, 1.22, 1.44)]), None, .014); k.hull(spiegel([(2.62, .30, 1.30), (2.44, .30, 2.02), (1.55, .30, 2.06), (1.55, .30, 1.36)]), None, .014); v = k.frame((2.545, 0, 1.72), Y, V(-.18, 0, .72)); v.n = norm(V(.72, 0, .18)); v.haft = True; v.luke(-.24, .24, -.10, .24, .022, 1); v.seh(0, .10, .22, .08, .03); v.haft = False
    for s in (-1, 1):
        S = quer(k.frame((.35, s * 1.222, 1.70), X * -s, Z), s); S.haft = True; S.bolts((-1.22, .22), (1.22, .22), 22, .012); S.bolts((-1.22, -.22), (1.22, -.22), 22, .012); S.haft = False; kasten(k, -2.55, -1.10, min(s * .98, s * 1.36), max(s * .98, s * 1.36), zs + .01, zs + .30); haken(k, 3.50, s * .60, .92); haken(k, -3.44, s * .60, .92, -1); scheinwerfer(k, (2.30, s * .22, 2.10), .10, .08); T = k.frame((0, s * 1.33, zs + .015), X, Y * s); T.n = Z; T.werkzeug('spaten' if s < 0 else 'stange', .10, 0, 1.2)
    # Motorraum, Lüfterkasten, quer liegender Schalldämpfer
    k.hull(spiegel([(-.90, .92, 1.44), (-.90, .90, 1.90), (-2.55, .88, 1.86), (-3.40, .92, 1.44)]), None, .014); D = k.frame((-1.75, 0, 1.880), V(1, 0, .024), Y); D.haft = True; D.luke(-.55, .10, -.40, .40, .02); D.haft = False; [k.hull([V(x, s * y, z) for x, y, z in ((-1.1, .46, 1.88), (-1.1, .84, 1.88), (-2.35, .46, 1.86), (-2.35, .84, 1.86), (-1.15, .50, 2.02), (-1.15, .80, 2.02), (-2.30, .50, 2.0), (-2.30, .80, 2.0))], shade(p, .75), .012) for s in (-1, 1)]; k.lathe((-2.12, 0, 1.86), Z, [(.24, 0), (.24, .06), (.20, .10), (0, .11)], 26); k.topf((-2.78, -.62, 1.92), (-2.78, .62, 1.92), .13); [k.rod((-2.78, s * .62, 1.92), (-2.95, s * .86, 1.88), .045, RUST, 9) for s in (-1, 1)]; k.lathe((-3.02, 0, 1.52), V(-.45, 0, .9), [(.40, 0), (.40, .10), (.36, .12), (0, .12)], 30); f.meta['hook'] = [-3.58, .84]
    # MG-Türmchen: rechtes richtet als eigener Turm, das linke ist fest dargestellt
    def mgturm(q, o=(0, 0, 0), eigen=None):
        o = V(*o); q.lathe(o, Z, [(.40, 0), (.40, .03), (.37, .035), (.36, .46), (.33, .49), (0, .49)], 32); [q.bolt(o + V(.37 * math.cos(a), .37 * math.sin(a), z), (math.cos(a), math.sin(a), 0), .010) for a in np.linspace(0, 6.283, 17)[:-1] for z in (.08, .41)]; F = q.frame(o + V(-.08, 0, .49), X, Y); F.haft = True; F.luke(-.17, .15, -.18, .18, .018); F.haft = False; q.box(o[0] + .28, o[0] + .40, o[1] - .13, o[1] + .13, o[2] + .13, o[2] + .37, None, .03)
        if eigen is None: dt(q, o + V(.40, 0, .25), .30)
    mgturm(k, (2.00, -.70, 1.50)); f.meta['turret2'] = (2.00, .70, 1.50); mgturm(f.turm2, (0, 0, 0), 1); f.meta['gun2'] = (.40, 0, .25); f.rohr2.ball((0, 0, 0), (.085, .095, .095), None, 16); mg(f.rohr2, (.05, 0, 0), .30, .019); [k.lathe((2.00, s * .70, 1.44), Z, [(.46, 0), (.46, .06), (0, .06)], 32) for s in (-1, 1)]
    # Hauptturm: Zylinder mit Hecküberhang
    t = f.turm; f.meta['turret'] = (.42, 0, 1.98); R = .81; h = .66; hb = .56; hk = 1.18; a0 = math.asin(hb / R); plan = [(R * math.cos(a), R * math.sin(a)) for a in np.linspace(-math.pi + a0, math.pi - a0, 37)] + [(-hk + .12, hb), (-hk, hb * .78), (-hk, -hb * .78), (-hk + .12, -hb)]; ring = lambda z, s, zb=None: [(x * s, y * s, z if x > -R * .72 or zb is None else zb) for x, y in plan]
    t.lathe((0, 0, -.03), Z, [(R + .04, 0), (R + .04, .035), (0, .04)], 48); t.skin([ring(.012, 1.0, .12), ring(.03, 1.004, .135), ring(h - .03, 1.004), ring(h, .97)], None, True, True, (True, True), 40); [t.bolt((R * 1.003 * math.cos(a), R * 1.003 * math.sin(a), z), (math.cos(a), math.sin(a), 0), .012) for a in np.linspace(-2.2, 2.2, 27) if abs(a) > .46 for z in (.08, h - .06)]
    for s in (-1, 1): F = quer(t.frame((.10, s * math.sqrt(R * R - .01) + s * .002, .36), X * -s, Z), s); F.haft = True; F.seh(0, 0, .20, .09, .035); F.haft = False; t.lathe((.34, s * .30, h - .01), Z, [(.085, 0), (.085, .02), (.055, .03), (.052, .14), (.065, .145), (.065, .21), (0, .24)], 16); t.lathe((-.28, s * .34, h - .01), Z, [(.27, 0), (.27, .035), (.24, .045), (0, .045)], 28)
    f.meta['hatch'] = (-.28, -.34, h + .035); t.lukenmass = (-.28, -.34, h + .037, .23, 'eine'); t.ball((-hk - .01, 0, .36), (.08, .11, .11), None, 14); mg(t, (-hk - .06, 0, .36), .30, .018, math.pi); t.lathe((.05, 0, h - .01), Z, [(.12, 0), (.11, .04), (0, .06)], 18); Rr = [(-hk - .10, -.50, h + .20)] + [(math.cos(a) * (R + .14) - .06, math.sin(a) * (R + .08), h + .20) for a in np.linspace(-2.5, 2.5, 31)] + [(-hk - .10, .50, h + .20)]; t.tube(Rr, .017, None, 7); [t.rod((Rr[i][0], Rr[i][1], h + .20), (Rr[i][0] * .86, Rr[i][1] * .86, h - .06), .011, None, 6) for i in (1, 6, 12, 20, 26, 31)]
    g = f.rohr; f.meta['gun'] = (.72, 0, .33); g.skin([[(.06 + .10 * math.cos(q), y, .23 * math.sin(q)) for q in np.linspace(-1.5, 1.5, 11)] for y in (-.30, .30)], None, False, True, (True, True)); g.lathe((.10, 0, 0), X, [(.105, 0), (.105, .22), (.085, .24), (.068, .60), (.058, 1.16), (.058, 1.24), (.0385, 1.24), (.0385, 1.05), (0, 1.05)], 26); g.lathe((.10, 0, .10), X, [(.055, 0), (.055, .30), (.04, .33), (0, .335)], 14); dt(t, (.60, .52, .33), .28, 0, .40); f.meta['muzzle'] = (1.34, 0, 0); return f

def _schwimm(id, art):
    """T-38, T-40 und T-60: kleine Panzer mit einem Mann im Turm links"""
    f = Fahrzeug(id, SU); p = f.paint; f.meta['tracked'] = True
    if art == 't38':
        f.meta['w'] = w = .20; tc = .96; r = .235; wh = r + .035; wx = [1.02, .50, -.42, -.94]; le = (-1.52, .50, .22); sp = (1.56, .62, .235); rz = .80; rol = [.95, .05, -.80]
        f.raeder(laufrolle(r, w * .9, p, False, .82, 'speichen', 6), wx, wh, tc, r); f.raeder(laufrolle(.085, w * .7, p, False, .8), rol, rz, tc, .085); f.raeder(laufrolle(le[2], w * .9, p, False, .82, 'speichen', 6), [le[0]], le[1], tc, le[2]); f.raeder(triebrad(sp[2], w * .8, p, 18, 'speichen', 6), [sp[0]], sp[1], tc, sp[2])
        f.kette(umlauf([(le[0], le[1], le[2] + .025), (sp[0], sp[1], sp[2] + .02)] + [(x, wh, r + .03) for x in wx] + [(x, rz, .11) for x in rol], .015, [(x, rz + .11) for x in rol]), tc, w, .087, 'band')
        for s in (-1, 1):
            for a, b in ((1.02, .50), (-.42, -.94)): m = (a + b) / 2; y = s * (tc - .13); f.fest.hull([V(x, y + d, z) for x, z in ((a, .32), (b, .32), (m + .10, .62), (m - .10, .62), (a, .22), (b, .22)) for d in (-.025, .025)], None, .008); f.fest.rod((a, y, .40), (b, y, .40), .035, None, 10); f.fest.rod((m, s * .78, .56), (m, y + s * .06, .56), .05, None, 12)
        k = f.rumpf; hw = .80; k.prism([(1.62, .52), (1.88, .74), (1.86, .86), (1.40, .98), (-1.55, 1.02), (-1.82, .86), (-1.70, .42), (1.20, .30), (-1.30, .30)], -hw, hw, None, .010); k.hull(spiegel([(.92, .76, .98), (.70, .70, 1.18), (-1.30, .72, 1.16), (-1.62, .76, .98)]), None, .010); kotfluegel(k, [(-1.92, .74), (-1.72, .92), (1.55, .96), (1.90, .84)], hw - .01, tc + w / 2 + .06, .008, .03); v = k.frame((.815, .30, 1.08), Y, V(-.22, 0, .20)); v.n = norm(V(.20, 0, .22)); v.haft = True; v.luke(-.24, .24, -.10, .13, .016); v.seh(0, .02, .16, .06, .025); v.haft = False; zt = 1.18; pos = (-.06, -.28, zt)
        k.rod((-1.84, 0, .50), (-2.02, 0, .50), .04, STEEL, 10); [k.hull([V(-1.98, 0, .50) + V(d, math.cos(a) * q - math.sin(a) * e, math.sin(a) * q + math.cos(a) * e) for d in (-.012, .012) for q, e in ((.02, -.02), (.02, .02), (.17, -.05), (.17, .05))], STEEL, .004) for a in (0, 2.09, 4.19)]; k.box(-2.06, -1.86, -.012, .012, .62, .86, None, .005)
        D = k.frame((-.80, .34, 1.172), X, Y); D.haft = True; D.gitter(-.26, .26, -.24, .24, 8, .02); D.haft = False; k.topf((-1.30, .72, 1.10), (-.70, .72, 1.10), .06); t = f.turm; t.lathe((0, 0, -.02), Z, [(.46, 0), (.46, .03), (.43, .04), (.41, .38), (.38, .41), (0, .42)], 34); [t.bolt((.43 * math.cos(a), .43 * math.sin(a), .07), (math.cos(a), math.sin(a), 0), .009) for a in np.linspace(0, 6.283, 19)[:-1]]; F = t.frame((-.06, 0, .40), X, Y); F.haft = True; F.luke(-.22, .22, -.24, .24, .02); F.haft = False; f.meta['hatch'] = (-.06, 0, .41); g = f.rohr; f.meta['gun'] = (.42, 0, .20); g.box(-.05, .06, -.14, .14, -.12, .12, None, .03); dt(g, (.06, 0, 0), .32); f.meta['muzzle'] = (.43, 0, 0)
    else:
        t60 = art == 't60'; f.meta['w'] = w = .26; tc = 1.02; r = .255; wh = r + .035; wx = [1.12, .38, -.36, -1.10]; sp = (1.66, .62, .26); le = (-1.72, .52, .255); rz = .90; rol = [1.05, .05, -.95]
        f.raeder(laufrolle(r, w * .62, p, False, .84, 'loch' if t60 else 'scheibe', 6), wx, wh, tc, r); f.raeder(laufrolle(.085, w * .6, p, False, .8), rol, rz - .02, tc, .085); f.raeder(laufrolle(le[2], w * .62, p, False, .84, 'loch' if t60 else 'scheibe', 6), [le[0]], le[1], tc, le[2]); f.raeder(triebrad(sp[2], w * .8, p, 15, 'scheibe'), [sp[0]], sp[1], tc, sp[2])
        f.kette(umlauf([(le[0], le[1], le[2] + .03), (sp[0], sp[1], sp[2] + .02)] + [(x, wh, r + .035) for x in wx] + [(x, rz, .11) for x in rol], .02, [(x, rz + .11) for x in rol]), tc, w, .098, 'zahn'); k = f.rumpf; hw = .84
        for s in (-1, 1): [f.fest.hull([V(x + .16, s * (hw + .03) + d, .42 + e) for d in (-.02, .02) for e in (-.05, .05)] + [V(x, s * (hw + .05) + d, wh + e) for d in (-.02, .02) for e in (-.04, .04)], None, .01) for x in wx]
        if t60:
            k.prism([(1.62, .36), (2.06, .66), (2.04, .76), (1.02, .99), (-1.90, .99), (-2.02, .78), (-1.80, .36)], -hw, hw, None, .010); zt = 1.33
            k.hull(spiegel([(1.16, .84, .96), (.62, .62, zt), (-1.36, .62, zt - .02), (-1.92, .80, .98)]), None, .010); G = k.frame((1.52, 0, .882), V(-1, 0, .225), Y); G.n = norm(V(.225, 0, 1)); G.haft = True; G.luke(-.34, .30, -.40, .40, .016); G.haft = False; k.hull([V(x, y, z) for x, y, z in ((1.12, -.24, .98), (1.12, .24, .98), (.94, -.22, 1.32), (.94, .22, 1.32), (.55, -.24, 1.36), (.55, .24, 1.36), (.5, -.26, 1.0), (.5, .26, 1.0))], None, .012); v = k.frame((1.03, 0, 1.15), Y, V(-.18, 0, .34)); v.n = norm(V(.34, 0, .18)); v.haft = True; v.luke(-.18, .18, -.12, .15, .020); v.seh(0, .04, .16, .06, .03); v.haft = False
            D = k.frame((-.62, .36, zt - .005), X, Y); D.haft = True; D.gitter(-.36, .36, -.20, .20, 9, .02); D.haft = False; k.lathe((-1.10, -.30, zt - .03), Z, [(.17, 0), (.17, .03), (.14, .045), (0, .05)], 24); k.topf((-1.45, .74, 1.12), (-.85, .74, 1.14), .055); kotfluegel(k, [(-2.10, .74), (-1.92, .98), (1.75, 1.0), (2.12, .80)], hw - .01, tc + w / 2 + .03, .008, .03, loop=f.loop, luft=.05); pos = (-.02, -.26, zt + .01)
        else:
            k.prism([(1.50, .34), (2.05, .82), (2.04, .92), (1.02, 1.05), (-1.95, 1.05), (-2.05, .94), (-1.80, .34)], -hw, hw, None, .010); zt = 1.40
            k.hull(spiegel([(1.10, 1.12, .985), (1.02, .86, 1.10), (-1.90, 1.12, .985), (-1.86, .86, 1.18)]), None, .010); k.hull(spiegel([(1.06, .66, 1.03), (.70, .50, zt), (-1.40, .56, zt), (-1.92, .86, 1.04), (.40, .86, 1.05)]), None, .012); G = k.frame((1.53, 0, .985), V(-1, 0, .1275), Y); G.n = norm(V(.1275, 0, 1)); G.haft = True; G.box(-.44, .40, -.72, .72, 0, .008, None, .003); G.haft = False
            v = k.frame((.885, .12, 1.21), Y, V(-.36, 0, .37)); v.n = norm(V(.37, 0, .36)); v.haft = True; v.luke(-.22, .20, -.14, .16, .022); v.seh(-.02, .04, .20, .07, .04); v.haft = False; k.lathe((1.10, -.62, 1.16), X, [(0, -.06), (.07, -.04), (.095, .02), (.09, .035), (0, .04)], 20); k.rod((1.08, -.62, 1.02), (1.08, -.62, 1.10), .015, None, 7); D = k.frame((-.70, .30, zt), X, Y); D.haft = True; D.gitter(-.40, .30, -.18, .18, 9, .02); D.haft = False; D2 = k.frame((-1.64, 0, 1.22), V(1, 0, .69), Y); D2.n = norm(V(-.69, 0, 1)); D2.haft = True; D2.gitter(-.18, .18, -.42, .42, 5, .025); D2.haft = False
            kotfluegel(k, [(-2.12, .70), (-1.95, .96), (1.20, .97), (1.85, .95), (2.14, .80)], hw - .01, tc + w / 2 + .03, .008, .03, loop=f.loop, luft=.05); k.rod((-2.02, 0, .52), (-2.20, 0, .52), .04, STEEL, 10); k.lathe((-2.12, 0, .52), X, [(.26, -.06), (.27, -.06), (.27, .06), (.26, .06), (.26, -.06)], 26); [k.hull([V(-2.14, 0, .52) + V(d, math.cos(a) * q - math.sin(a) * e, math.sin(a) * q + math.cos(a) * e) for d in (-.012, .012) for q, e in ((.02, -.02), (.02, .02), (.23, -.05), (.23, .05))], STEEL, .004) for a in (0, 1.571, 3.142, 4.712)]; k.topf((-1.50, .80, 1.20), (-.90, .80, 1.20), .06); pos = (-.02, -.24, zt + .01)
        t = f.turm; h = .44 if not t60 else .42; n = 8 if t60 else 14; R0 = .60 if t60 else .56; R1 = .42 if t60 else .40; t.lathe((0, 0, -.02), Z, [(.60, 0), (.60, .03), (0, .035)], 36); plan = [(math.cos(a), math.sin(a)) for a in np.linspace(math.pi / n, 2 * math.pi + math.pi / n, n + 1)[:-1]]; t.skin([[(x * R0, y * R0, .01) for x, y in plan], [(x * R0, y * R0, .035) for x, y in plan], [(x * R1 * 1.02, y * R1 * 1.02, h - .02) for x, y in plan], [(x * R1 * .97, y * R1 * .97, h) for x, y in plan]], None, True, False, (True, True)); F = t.frame((-.04, 0, h), X, Y); F.haft = True; F.luke(-.22, .20, -.24, .24, .022); F.haft = False; f.meta['hatch'] = (-.05, 0, h + .01); t.lukenmass = (-.05, 0, h + .024, .19, 'eine'); t.lathe((.22, .20, h - .01), Z, [(.055, 0), (.055, .02), (.04, .03), (.04, .09), (.048, .095), (.048, .14), (0, .15)], 14)
        for s in (-1, 1): F = quer(t.frame((.04, s * (R0 * .5 + R1 * .5) * .985, h * .55), X * -s, V(0, -s * (R0 - R1), h)), s); F.haft = True; F.seh(0, 0, .13, .06, .03); F.haft = False
        g = f.rohr; f.meta['gun'] = (.46, 0, h * .50); g.hull([(x, y, z) for x, y, z in [(-.08, s * .22, z) for s in (-1, 1) for z in (-.15, .15)] + [(.09, s * .16, z) for s in (-1, 1) for z in (-.11, .11)]], None, .02)
        if t60: g.lathe((.08, -.02, 0), X, [(.045, 0), (.045, .10), (.030, .13), (.024, .62), (.019, 1.06), (.026, 1.07), (.026, 1.16), (.011, 1.16), (0, 1.10)], 16); f.meta['muzzle'] = (1.24, -.02, 0)
        else: g.lathe((.08, -.02, 0), X, [(.042, 0), (.042, .10), (.026, .12)] + [q for i in range(9) for q in ((.028, .14 + i * .045), (.028, .155 + i * .045), (.020, .16 + i * .045))] + [(.016, .60), (.016, .78), (.034, .79), (.034, .87), (.009, .87), (0, .80)], 14, DARK); f.meta['muzzle'] = (.95, -.02, 0)
        dt(g, (.09, .11, .0), .26)
    if art == 't38': pass
    f.meta['turret'] = pos
    for s in (-1, 1): haken(f.rumpf, 1.84 if art == 't38' else 2.02, s * .50, .66 if art == 't38' else .68); scheinwerfer(f.rumpf, ((1.30, s * .62, 1.08) if art == 't38' else (1.45, s * .60, 1.06)), .075, .10) if art != 't40' else None; kasten(f.rumpf, -.70, -.15, min(s * .90, s * 1.10), max(s * .90, s * 1.10), 1.0, 1.14) if art == 't60' and s > 0 else None
    f.meta['hook'] = [-2.05, .55]; return f
def su_t38(): return _schwimm('su_t38', 't38')
def su_t40(): return _schwimm('su_t40', 't40')
def su_t60(): return _schwimm('su_t60', 't60')

def _kom(id, zis30=False):
    """T-20 Komsomolez nach Dreiseitenriss; als SiS-30 mit der 57-mm-Pak ZiS-2 auf dem Heck"""
    f = Fahrzeug(id, SU); p = f.paint; f.meta['tracked'] = True; f.meta['w'] = w = .20; tc = .82; r = .20; wh = r + .035; wx = [.80, .26, -.46, -1.00]; sp = (1.36, .47, .25); le = (-1.50, .42, .215); rz = .62; rol = [.42, -.62]
    f.raeder(laufrolle(r, w * .85, p, False, .82, 'speichen', 5), wx, wh, tc, r); f.raeder(laufrolle(.075, w * .7, p, False, .8), rol, rz, tc, .075); f.raeder(laufrolle(le[2], w * .85, p, False, .82, 'speichen', 6), [le[0]], le[1], tc, le[2]); f.raeder(triebrad(sp[2], w * .8, p, 18, 'loch', 5), [sp[0]], sp[1], tc, sp[2])
    f.kette(umlauf([(le[0], le[1], le[2] + .025), (sp[0], sp[1], sp[2] + .02)] + [(x, wh, r + .03) for x in wx] + [(x, rz, .10) for x in rol], .012, [(x, rz + .10) for x in rol]), tc, w, .087, 'band')
    for s in (-1, 1):
        for a, b in ((.80, .26), (-.46, -1.00)): m = (a + b) / 2; y = s * (tc + .115); f.fest.hull([V(x, y + d, z) for x, z in ((a + .04, .25), (b - .04, .25), (a, .33), (b, .33), (m - .12, .40), (m + .12, .40)) for d in (-.018, .018)], None, .006); f.fest.rod((m, s * .66, .42), (m, y, .42), .045, None, 12); [f.fest.box(m - .13, m + .13, s * (tc - .13) - .02, s * (tc - .13) + .02, .40 + i * .02, .413 + i * .02, STEEL, 0) for i in range(3)]
    k = f.rumpf; hw = .66; k.prism([(1.10, .30), (1.70, .52), (1.68, .60), (1.02, .80), (-1.72, .74), (-1.72, .52), (-1.46, .30)], -hw, hw, None, .010)
    G = k.frame((1.35, 0, .70), V(-.66, 0, .20), Y); G.n = norm(V(.20, 0, .66)); G.haft = True; G.box(-.24, .24, -.40, .40, 0, .010, None, .003); G.bolts((-.28, -.60), (-.28, .60), 11, .011); G.bolts((.28, -.60), (.28, .60), 11, .011); G.haft = False; N = k.frame((1.685, 0, .555), Y, Z); N.n = X; N.bolts((-.6, 0), (.6, 0), 11, .010)
    # gepanzertes Führerhaus: vorn schmaler, Fahrer links, MG-Schütze rechts in ausladender Blende
    k.hull(spiegel([(1.04, .78, .78), (.94, .58, 1.36), (.12, .70, 1.42), (.10, .90, .78)]), None, .010); v = k.frame((.99, 0, 1.07), Y, V(-.10, 0, .58)); v.n = norm(V(.58, 0, .10)); v.haft = True; v.luke(-.50, -.12, -.06, .16, .018); v.seh(-.31, .06, .20, .06, .03); v.bolts((-.66, -.25), (.66, -.25), 13, .010); v.haft = False
    k.lathe((.96, .34, 1.12), X, [(.24, 0), (.24, .06), (.20, .11), (.12, .15), (0, .15)], 26); dt(k, (1.12, .34, 1.12), .32)
    for s in (-1, 1): S = quer(k.frame((.56, s * .742, 1.10), V(-s * .86, 0, 0) + V(0, .12, 0) * 0, V(0, -s * .16, .6)), s); S.haft = True; S.seh(0, .05, .28, .08, .03); S.bolts((-.36, -.24), (.36, -.24), 8, .010); S.bolts((-.32, .22), (.32, .22), 8, .010); S.haft = False; scheinwerfer(k, (1.16, s * .66, 1.0), .075, .20)
    T = k.frame((.52, 0, 1.388), V(-1, 0, .073), Y); T.n = norm(V(.073, 0, 1)); T.haft = True; T.luke(-.30, .32, -.54, -.03, .018); T.luke(-.30, .32, .03, .54, .018); T.haft = False; kotfluegel(k, [(-1.74, .48), (-1.62, .66), (1.30, .74), (1.66, .70), (1.76, .56)], hw - .01, tc + w / 2 + .02, .008, .03, loop=f.loop, luft=.05)
    # Heckteil: Motor längs unter den Sitzbänken
    k.box(-1.62, .10, -.90, .90, .74, .96, None, .010); k.box(-1.60, .06, -.16, .16, .96, 1.05, None, .010); k.box(-1.72, -1.54, -.90, .90, .72, 1.32, None, .012); H = k.frame((-1.725, 0, .86), Y, Z); H.n = V(-1, 0, 0); H.haft = True; H.gitter(-.44, .20, -.11, .12, 7, .02); H.haft = False; k.lathe((-1.74, -.40, .92), (-1, 0, 0), [(0, 0), (.14, 0), (.17, .02), (.17, .06), (.10, .07), (0, .07)], 20, RUBBER) if False else None; k.box(-1.92, -1.70, -.07, .07, .48, .60, STEEL, .012); f.meta['hook'] = [-1.90, .54]; k.topf((-1.40, .96, .82), (-.70, .96, .82), .05)
    if not zis30:
        for s in (-1, 1): [(k.box(x - .24, x + .24, min(s * .20, s * .58), max(s * .20, s * .58), .97, 1.06, LEATHER, .025), k.box(x - .24, x + .24, min(s * .08, s * .155), max(s * .08, s * .155), 1.06, 1.42, LEATHER, .025)) for x in (-.18, -.70, -1.22)]
        for x in (.06, -1.50): k.rod((x, 0, 1.05), (x, 0, 1.98), .016, None, 7); [k.rod((x, 0, 1.70), (x, s * .52, 1.98), .012, None, 6) for s in (-1, 1)]; k.rod((x, -.52, 1.98), (x, .52, 1.98), .012, None, 6)
        pl = [[(x, y, 2.055 - .045 * (y / .56) ** 2 - .030 * math.sin((x + 1.52) / 1.60 * 3 * math.pi) ** 2 * (1 - abs(y) / .56)) for y in np.linspace(-.56, .56, 11)] for x in np.linspace(.08, -1.52, 13)]; pl = [[(r[0][0], -.565, 1.90)] + r + [(r[0][0], .565, 1.90)] for r in pl]; k.skin(pl, CANVAS_D, False, True); k.skin([[(x, y * .98, z - .015) for x, y, z in r] for r in pl], shade(CANVAS_D, .45), False, True, innen=True); [k.rod((.06, s * .52, 1.98), (-1.50, s * .52, 1.98), .012, None, 6) for s in (-1, 1)]
        f.meta['seats'] = [(x, s * .40, 1.06, 1.571 * -s) for x in (-.18, -.70, -1.22) for s in (-1, 1)]; f.meta['open'] = True; f.meta['kabine'] = True
    else:
        k.box(-1.55, .06, -.70, .70, 1.04, 1.08, WOOD, .008); t = f.turm; f.meta['turret'] = (-.42, 0, 1.08); t.lathe((0, 0, 0), Z, [(.34, 0), (.34, .06), (.24, .10), (.20, .34), (0, .34)], 26); f.meta['gun'] = (0, 0, .52); [t.hull([V(x, s * .16 + d, z) for x, z in ((-.24, .10), (.18, .10), (.10, .60), (-.12, .60)) for d in (-.02, .02)], None, .008) for s in (-1, 1)]
        # Schild der ZiS-2: gewellte Oberkante, Mittelteil mit Ausschnitt
        for s in (-1, 1): t.hull([V(x, s * y, z) for x, y, z in ((.46, .16, -.06), (.46, .52, -.02), (.40, .88, .10), (.30, .90, .62), (.34, .56, .92), (.36, .16, .84))] + [V(x - .012, s * y, z) for x, y, z in ((.46, .16, -.06), (.46, .52, -.02), (.40, .88, .10), (.30, .90, .62), (.34, .56, .92), (.36, .16, .84))], None, 0)
        t.hull([V(x, y, z) for x, z in ((.352, .74), (.34, .74), (.342, .90), (.33, .90)) for y in (-.17, .17)], None, 0); g = f.rohr; g.box(-.62, .30, -.085, .085, -.13, -.02, None, .02); g.lathe((-.60, 0, .04), X, [(0, 0), (.10, 0), (.10, .26), (.075, .28), (.072, .9), (.056, .92), (.044, 2.2), (.040, 3.10), (.046, 3.11), (.046, 3.20), (.0285, 3.20), (.0285, 3.0), (0, 3.0)], 24); g.lathe((-.18, 0, -.075), X, [(.05, 0), (.05, .95), (.03, .98), (0, .98)], 14); f.meta['muzzle'] = (2.60, 0, .04); [k.rod((-1.55, s * .45, .98), (-1.98, s * .55, .22), .03, None, 9) for s in (-1, 1)]; [k.box(-2.06, -1.92, s * .55 - .10, s * .55 + .10, .16, .20, None, .006) for s in (-1, 1)]
    return f
def su_t20(): return _kom('su_t20')
def su_zis30(): return _kom('su_zis30', True)

def su_ba10():
    """BA-10 auf GAS-AAA: genietet, kegeliger 45-mm-Turm, Ersatzräder drehbar an den Seiten"""
    f = Fahrzeug('su_ba10', SU); p = f.paint; f.meta['tracked'] = False; r = .42; rad4(f, r, .19, (1.62, -1.02, -1.96), 1.50, (1, 2), .60, 6); k = f.rumpf
    for s in (-1, 1): k.reifen((.72, s * .90, .66), .40, .17)
    # Haube, Fahrerhaus, Kampfraum
    k.hull(spiegel([(2.20, .40, .62), (2.22, .40, 1.10), (2.12, .38, 1.20), (.95, .56, 1.28), (.95, .60, .62)]), None, .012); G = k.frame((2.215, 0, .88), Y, Z); G.n = X; G.haft = True; G.luke(-.30, -.01, -.20, .20, .018); G.luke(.01, .30, -.20, .20, .018); G.haft = False; D = k.frame((1.52, 0, 1.246), V(-1, 0, .068), Y); D.n = norm(V(.068, 0, 1)); D.haft = True; D.luke(-.48, .46, -.38, -.01, .014); D.luke(-.48, .46, .01, .38, .014); D.haft = False
    k.hull(spiegel([(1.00, .66, .58), (1.00, .70, 1.28), (.86, .64, 1.66), (.10, .70, 1.74), (.06, .90, 1.30), (.06, .88, .58)]), None, .012); v = k.frame((.942, 0, 1.45), Y, V(-.14, 0, .38)); v.n = norm(V(.38, 0, .14)); v.haft = True; v.luke(-.50, -.08, -.08, .14, .022); v.seh(-.29, .05, .20, .06, .03); v.bolts((-.62, -.15), (.62, -.15), 13, .010); v.haft = False; k.lathe((.95, .32, 1.44), X, [(.15, 0), (.13, .05), (.08, .08), (0, .08)], 20); dt(k, (1.02, .32, 1.44), .28)
    k.hull(spiegel([(.12, .90, .62), (.12, .92, 1.20), (.06, .80, 1.56), (-2.02, .80, 1.50), (-2.30, .92, 1.16), (-2.30, .90, .98), (-.45, .90, .92)]), None, .012); k.box(-2.2, 2.0, -.34, .34, .50, .64, DARK, .02)
    for s in (-1, 1):
        S = quer(k.frame((.50, s * .895 if False else s * .80, 1.0), X * -s, Z), s); T_ = quer(k.frame((.50, s * .815, 1.12), X * -s, V(0, -s * .06, .9)), s); T_.haft = True; T_.luke(-.26, .24, -.42, .40, .016); T_.seh(0, .28, .18, .07, .025); T_.haft = False; Q = quer(k.frame((-1.0, s * .858, 1.36), X * -s, V(0, -s * .12, .34)), s); Q.haft = True; Q.bolts((-1.0, -.12), (1.0, -.12), 18, .010); Q.bolts((-.95, .14), (.95, .14), 17, .010); Q.haft = False
        # Kotflügel vorn gebogen, hinten langes Schutzblech mit Kette darauf
        R = r + .11; bg = [(1.62 + math.cos(a) * R, r + .03 + math.sin(a) * R) for a in np.linspace(math.radians(8), math.radians(150), 13)] + [(.95, .70)]; k.skin([[(a, s * y, c + d) for a, c in bg] for y, d in ((.46, 0), (.80, .01), (.93, -.02), (.94, -.07))], None, False); k.skin([[(a, s * y, c - .014) for a, c in bg] for y in (.46, .93)], DARK, False)
        hb = [(-.30, .70), (-.48, .94), (-.70, 1.02), (-2.30, 1.02), (-2.52, .92), (-2.62, .74)]; k.skin([[(a, s * y, c + d) for a, c in hb] for y, d in ((.70, 0), (.98, 0), (1.03, -.05))], None, False); k.skin([[(a, s * y, c - .014) for a, c in hb] for y in (.70, 1.02)], DARK, False); [k.box(x - .045, x + .045, min(s * .93, s * 1.02), max(s * .93, s * 1.02), 1.025, 1.06, TRACK, 0) for x in np.linspace(-.8, -2.2, 12)]
        scheinwerfer(k, (2.18, s * .60, 1.02), .10, .14); k.rod((2.35, s * .55, .62), (2.0, s * .30, .58), .025, DARK, 8); k.rod((.72, s * .70, .66), (.72, s * .86, .66), .05, None, 10); haken(k, 2.36, s * .36, .62)
    k.box(2.32, 2.38, -.72, .72, .56, .68, None, .015); H = k.frame((-2.17, 0, 1.33), Y, V(.28, 0, .34)); H.n = norm(V(-.34, 0, .28)); H.haft = True; H.luke(-.30, .30, -.14, .14, .016); H.haft = False; f.meta['hook'] = [-2.42, .58]; turm45(f, (-1.02, 0, 1.55), True, .60, .56, .60, .40, False, False, .80); return f

def su_ba20():
    """BA-20 auf dem Fahrgestell des GAS-M1"""
    f = Fahrzeug('su_ba20', SU); p = f.paint; f.meta['tracked'] = False; r = .37; rad4(f, r, .16, (1.36, -1.38), 1.44, felge=.58, loch=8); k = f.rumpf; k.box(-1.9, 1.8, -.34, .34, .42, .54, DARK, .02)
    k.hull(spiegel([(1.90, .24, .56), (1.92, .24, 1.06), (1.80, .24, 1.14), (.78, .50, 1.24), (.78, .56, .56)]), None, .012); G = k.frame((1.915, 0, .84), Y, Z); G.n = X; G.haft = True; G.gitter(-.19, .19, -.22, .20, 9, .02); G.haft = False
    k.hull(spiegel([(.84, .62, .50), (.84, .66, 1.24), (.62, .54, 1.70), (-.72, .56, 1.72), (-1.42, .50, 1.36), (-1.86, .44, .92), (-1.84, .50, .50), (-.7, .80, 1.18), (.4, .80, 1.18), (.4, .76, .50), (-.8, .76, .50)]), None, .012); v = k.frame((.735, 0, 1.47), Y, V(-.22, 0, .46)); v.n = norm(V(.46, 0, .22)); v.haft = True; [v.luke(a, b, -.08, .12, .020) for a, b in ((-.46, -.06), (.06, .46))]; [v.seh(q, .03, .18, .05, .03) for q in (-.26, .26)]; v.haft = False
    for s in (-1, 1):
        S = quer(k.frame((-.12, s * .79, .86), X * -s, Z), s); S.haft = True; S.luke(-.30, .28, -.32, .30, .016); S.haft = False; S2 = quer(k.frame((-.10, s * .68, 1.45), X * -s, V(0, -s * .25, .54)), s); S2.haft = True; S2.seh(0, 0, .20, .07, .03); S2.haft = False
        for x, a0, a1, ex, vor in ((1.36, 5, 150, [(.72, .52), (.30, .46)], 1), (-1.38, 25, 185, [(-.70, .46)], 0)):
            R = r + .09; bg = [(x + math.cos(a) * R, r + .03 + math.sin(a) * R) for a in np.linspace(math.radians(a0), math.radians(a1), 13)]; bg = bg + ex if vor else ex + bg; k.skin([[(a, s * y, c + d) for a, c in bg] for y, d in ((.40, 0), (.70, .03), (.84, .0), (.86, -.06))], None, False); k.skin([[(a, s * y, c - .014) for a, c in bg] for y in (.40, .85)], DARK, False)
        scheinwerfer(k, (1.78, s * .46, .92), .095, .14); k.box(-.72, .32, min(s * .74, s * .86), max(s * .74, s * .86), .44, .47)
    k.box(2.02, 2.08, -.70, .70, .46, .56, None, .015); [k.rod((1.7, y, .5), (2.04, y, .5), .02, DARK, 7) for y in (-.3, .3)]; k.reifen((-1.86, 0, .84), .34, .15, ax=(1, 0, .25)); k.antenne((-.55, -.40, 1.68), 1.7); f.meta['hook'] = [-1.98, .5]
    t = f.turm; f.meta['turret'] = (-.10, 0, 1.72); t.lathe((0, 0, -.02), Z, [(.46, 0), (.46, .03), (.43, .04), (.40, .36), (.37, .39), (0, .40)], 34); [t.bolt((.43 * math.cos(a), .43 * math.sin(a), .07), (math.cos(a), math.sin(a), 0), .009) for a in np.linspace(0, 6.283, 17)[:-1]]; F = t.frame((-.06, 0, .38), X, Y); F.haft = True; F.luke(-.22, .20, -.24, .24, .02); F.haft = False; f.meta['hatch'] = (-.06, 0, .39); g = f.rohr; f.meta['gun'] = (.41, 0, .20); g.box(-.05, .05, -.12, .12, -.11, .11, None, .03); dt(g, (.05, 0, 0), .32); f.meta['muzzle'] = (.42, 0, 0); return f

def _plane(k, x0, x1, hw, zb, zh, col=CANVAS_P):
    """Plane über Spriegeln"""
    rs = []
    for x in np.linspace(x1, x0, 17): e = -.022 * math.sin((x - x0) / (x1 - x0) * 4 * math.pi) ** 2; rs.append([(x, y * hw, z + e * (z > zh - .5)) for y, z in ((1.0, zb), (1.0, zh - .42), (.93, zh - .18), (.50, zh - .03), (0, zh), (-.50, zh - .03), (-.93, zh - .18), (-1.0, zh - .42), (-1.0, zb))])
    k.skin(rs, col, False); k.skin([[(x, y * .985, z - .02) for x, y, z in r] for r in rs], shade(col, .45), False, innen=True); k.stirn(rs[0], X, shade(col, .85)); k.stirn(rs[-1], -X, shade(col, .85))
def _pritsche(k, f, x0, x1, hw, zf, zb, col, baenke=True, n=6):
    """hölzerne Ladefläche mit klappbaren Bordwänden, Bänken und Sitzplätzen"""
    k.box(x0, x1, -hw, hw, zf - .05, zf, WOOD, .006); [k.box(x, x + .08, -hw + .02, hw - .02, zf - .13, zf - .05, shade(WOOD, .6), 0) for x in np.linspace(x0 + .2, x1 - .3, 5)]
    for s in (-1, 1):
        for i in range(3): z0 = zf + i * (zb - zf) / 3; k.box(x0, x1, s * hw - .018, s * hw + .018, z0 + .006, z0 + (zb - zf) / 3 - .004, col, .004)
        [k.box(x - .02, x + .02, s * hw - .028, s * hw + .028, zf - .06, zb + .01, STEEL, 0) for x in np.linspace(x0 + .25, x1 - .25, 5)]
        if baenke: k.box(x0 + .12, x1 - .12, min(s * (hw - .06), s * (hw - .38)), max(s * (hw - .06), s * (hw - .38)), zf + .40, zf + .44, WOOD, .006); [k.box(x - .02, x + .02, s * (hw - .20) - .02, s * (hw - .20) + .02, zf, zf + .40, shade(WOOD, .7), 0) for x in np.linspace(x0 + .4, x1 - .4, 4)]
    for x in (x0, x1): [k.box(x - .018, x + .018, -hw, hw, zf + i * (zb - zf) / 3 + .006, zf + (i + 1) * (zb - zf) / 3 - .004, col, .004) for i in range(3)]
    if baenke: f.meta['seats'] = [(x1 - .32 - (x1 - x0 - .64) * i / (n - 1), s * (hw - .24), zf + .42, 1.571 * s) for i in range(n) for s in (-1, 1)]
def _lastwagen(id, art, offen):
    """Holzfahrerhaus der Kriegszeit: ZiS-5 (Dreitonner) und GAS-AA (Anderthalbtonner)"""
    f = Fahrzeug(id, SU); p = f.paint; k = f.rumpf; f.meta['tracked'] = False; z5 = art == 'zis5'
    r, wv, wh_, spur = (.45, 1.98, -1.83, 1.62) if z5 else (.42, 1.72, -1.62, 1.50); rad4(f, r, .19, (wv, wh_), spur, (1,), .60, 6); x0 = -3.02 if z5 else -2.68; nase = 2.46 if z5 else 2.10; k.box(x0 + .1, nase + .30, -.38, .38, .62, .76, DARK, .02)
    # Haube mit Lüftungsschlitzen, Kühler
    hh = 1.62 if z5 else 1.52; hv = 1.10 if z5 else .98; sec = []
    for t in np.linspace(0, 1, 6): x = hv + (nase - hv) * t; b = (.46 if z5 else .42) - .07 * t; top = hh - .07 * t; sec.append([(x, y, z) for y, z in ((b, .80), (b, top - .16), (b * .88, top - .05), (b * .55, top), (0, top + .015), (-b * .55, top), (-b * .88, top - .05), (-b, top - .16), (-b, .80))])
    k.skin(sec, None, False); k.box(nase - .05, nase + .05, -.40 if z5 else -.36, .40 if z5 else .36, .76, hh - .06, None, .03); [k.box(nase + .050, nase + .058, y - .008, y + .008, .84, hh - .15, DARK, 0) for y in np.linspace(-.30, .30, 16)]; k.lathe((nase, 0, hh - .07), Z, [(.05, 0), (.05, .05), (0, .07)], 12)
    # Fahrerhaus: Bretter, gerade Scheibe, kantiges Dach
    c0, c1 = (.02, 1.12) if z5 else (-.02, 1.00); hw = .84 if z5 else .78; dach = 2.16 if z5 else 1.98; zf = 1.46 if z5 else 1.38; hz = shade(p, 1.06); k.box(c0, c1, -hw, hw, .74, zf, hz, .012); k.box(c0 - .06, c1 + .14, -hw - .04, hw + .04, dach - .05, dach, hz, .02)
    for s in (-1, 1): k.box(c1 - .07, c1, s * hw - .035, s * hw + .035, zf, dach - .04, hz, .004); k.box(c0, c0 + .07, s * hw - .035, s * hw + .035, zf, dach - .04, hz, .004); k.box(c0 + .07, c1 - .07, s * (hw - .01) - .008, s * (hw - .01) + .008, zf + .02, dach - .08, GLASS, 0); S = quer(k.frame(((c0 + c1) / 2, s * (hw + .001), 1.10), X * -s, Z), s); S.haft = True; [S.box(-.52, .52, z - .004, z + .004, 0, .006, DARK, 0) for z in np.linspace(-.28, .28, 5)]; S.box(-s * .36 - .06, -s * .36 + .06, .18, .21, 0, .03, STEEL); S.haft = False
    k.box(c0, c0 + .03, -hw, hw, zf, dach - .04, hz, .004); k.box(c1 - .035, c1 - .025, -hw + .03, hw - .03, zf + .02, dach - .07, GLASS, 0); k.box(c1 - .045, c1 - .005, -.02, .02, zf, dach - .05, hz, 0); k.box(c1 - .05, c1, -hw, hw, zf, zf + .04, hz, 0); k.box(c0 + .1, c0 + .5, -.7, .7, 1.10, 1.22, LEATHER, .02); k.box(c0 + .05, c0 + .13, -.7, .7, 1.22, 1.66, LEATHER, .02)
    for s in (-1, 1):  # kantige Blechkotflügel
        bg = [(wv + r + .16, .70), (wv + r + .08, .86), (wv + .30, r + .55), (wv - .42, r + .55), (c1 - .02, .60), (c0 + .1, .56)]; k.skin([[(a, s * y, c) for a, c in bg] for y in (.44, spur / 2 + .16)], None, False, False); k.skin([[(a, s * y, c - .014) for a, c in bg] for y in (.44, spur / 2 + .16)], DARK, False, False); k.skin([[(a, s * (spur / 2 + .16), c - d) for a, c in bg] for d in (0, .05)], None, False, False); scheinwerfer(k, (nase + .02, s * .56, 1.10), .105, .22)
    k.box(nase + .34, nase + .42, -.92, .92, .60, .72, None, .02); [k.rod((nase, y, .68), (nase + .36, y, .66), .03, DARK, 8) for y in (-.38, .38)]; k.box(x0 - .06, x0 + .1, -.10, .10, .60, .74, STEEL, .015); f.meta['hook'] = [x0 - .06, .68]; [k.box(-.9, -.35, s * .62 - .16, s * .62 + .16, .62, .92, None, .02) for s in (1,)]
    b1 = c0 - .10; hb = 1.04 if z5 else .96; fb = 1.16 if z5 else 1.10; _pritsche(k, f, x0, b1, hb, fb, fb + .58, shade(p, .95), offen, 6 if z5 else 5); f.meta['kabine'] = True
    if offen: f.meta['open'] = True
    else: _plane(k, x0 + .02, b1 - .02, hb, fb + .56, 2.52 if z5 else 2.36, CANVAS_D); f.meta.pop('seats', None)
    return f
def su_lkw(): return _lastwagen('su_lkw', 'zis5', False)
def su_lkw_offen(): return _lastwagen('su_lkw_offen', 'zis5', True)
def su_gaz(): return _lastwagen('su_gaz', 'gaz', True)

def su_bm13():
    """BM-13 «Katjuscha» auf ZiS-6: acht Schienen, sechzehn Raketen M-13; das Startgestell richtet in Höhe und Seite"""
    f = Fahrzeug('su_bm13', SU); q = _lastwagen('x', 'zis5', True); p = f.paint; k = f.rumpf; f.meta['tracked'] = False; f.meta['kabine'] = True; r = .45; rad4(f, r, .19, (1.98, -1.38, -2.46), 1.62, (1, 2), .60, 6)
    # Vorderwagen übernehmen, Ladefläche weglassen
    P, N, C = q.rumpf.get(); T = P.reshape(-1, 3, 3).mean(1); ix = np.arange(len(P)).reshape(-1, 3)[T[:, 0] > -.03].reshape(-1); k.add(P[ix], N[ix], C[ix]); k.box(-3.30, .1, -.38, .38, .62, .78, DARK, .02); k.box(-3.0, -.12, -.95, .95, .98, 1.04, None, .010); [k.box(x, x + .10, -.95, .95, .84, .98, None, .01) for x in (-2.95, -1.95, -.5)]
    for s in (-1, 1): bg = [(-.80, .86), (-1.0, 1.0), (-2.85, 1.0), (-3.05, .84)]; k.skin([[(a, s * y, c) for a, c in bg] for y in (.60, 1.02)], None, False, False); kasten(k, -.70, -.16, min(s * .52, s * .95), max(s * .52, s * .95), 1.04, 1.34); k.rod((-3.05, s * .55, .92), (-3.05, s * .55, .35), .035, STEEL, 9); k.box(-3.15, -2.95, s * .55 - .10, s * .55 + .10, .30, .34, STEEL, .006); [k.sheet((1.14, s * a, 1.50), (1.14, s * b, 1.50), (1.06, s * b, 2.10), (1.06, s * a, 2.10), .008) for a, b in ((.06, .78),)]
    k.box(-3.36, -3.26, -.10, .10, .60, .74, STEEL, .015); f.meta['hook'] = [-3.34, .68]; k.box(-.02, .02, -.90, .90, 1.5, 2.20, None, .006) if False else None
    t = f.turm; f.meta['turret'] = (-2.05, 0, 1.04); t.lathe((0, 0, 0), Z, [(.55, 0), (.55, .08), (.40, .12), (0, .12)], 32); [t.rod((x, s * .55, .10), (-.35, s * .42, .92), .035, None, 9) for x in (-.55, .45) for s in (-1, 1)]; t.rod((-.35, -.62, .92), (-.35, .62, .92), .045, None, 12); t.rod((.40, 0, .12), (.70, 0, .84), .05, STEEL, 12); [t.rod((x, -.55, .14), (x, .55, .14), .035, None, 9) for x in (-.55, .45)]
    g = f.rohr; f.meta['gun'] = (-.35, 0, .92); [g.rod((x, -1.02, .06), (x, 1.02, .06), .038, None, 9) for x in (-.2, .95, 2.2)]; [g.rod((-.25, y, .02), (2.3, y, .02), .036, None, 9) for y in (-.48, .48)]
    for i in range(8):
        y = -.98 + i * .28; g.box(-1.05, 3.95, y - .035, y + .035, .10, .115, None, 0); g.box(-1.05, 3.95, y - .008, y + .008, .115, .205, None, 0); g.box(-1.05, 3.95, y - .035, y + .035, .205, .22, None, 0); [g.lathe((x, y, .16), (0, e, 0), [(.022, 0), (.022, .012), (0, .012)], 8, DARK) for x in np.linspace(-.8, 3.7, 12) for e in (-1, 1)]
        for z in (.285, .035):  # Raketen oben und unten
            g.lathe((-1.02, y, z), X, [(0, 0), (.040, 0), (.052, .05), (.052, .82), (.066, .86), (.066, 1.20), (.052, 1.34), (.022, 1.42), (0, 1.43)], 14, shade(p, 1.25)); [g.hull([V(x, y, z) + V(0, math.cos(a) * q_, math.sin(a) * q_) + V(0, -math.sin(a) * d, math.cos(a) * d) for x, q_ in ((-1.02, .05), (-.88, .05), (-1.02, .125), (-.94, .125)) for d in (-.004, .004)], shade(p, 1.1), 0) for a in (.785, 2.356, 3.927, 5.498)]
    f.meta['muzzle'] = (3.95, 0, .16); f.meta['raketen'] = 16; f.meta['open'] = True; f.meta.pop('seats', None); return f

def su_stz5():
    """STZ-5: Schlepper mit kastigem Fahrerhaus über dem Motor und Ladefläche"""
    f = Fahrzeug('su_stz5', SU); p = f.paint; f.meta['tracked'] = True; f.meta['w'] = w = .31; tc = .72; r = .22; wh = r + .04; wx = [1.02, .42, -.40, -1.00]; sp = (-1.66, .58, .26); le = (1.72, .52, .23); rz = .84; rol = [.72, -.70]
    f.raeder(laufrolle(r, w * .8, p, True, .82, 'loch', 6), wx, wh, tc, r); f.raeder(laufrolle(.09, w * .7, p, False, .8), rol, rz - .02, tc, .09); f.raeder(laufrolle(le[2], w * .7, p, True, .995, 'speichen', 6), [le[0]], le[1], tc, le[2]); f.raeder(triebrad(sp[2], w * .85, p, 14, 'scheibe'), [sp[0]], sp[1], tc, sp[2]); f.kette(umlauf([(le[0], le[1], le[2] + .03), (sp[0], sp[1], sp[2] + .02)] + [(x, wh, r + .035) for x in wx] + [(x, rz, .11) for x in rol], .015, [(x, rz + .11) for x in rol]), tc, w, .12, 'zahn')
    for s in (-1, 1): [(f.fest.hull([V(x, s * .72 + d, z) for x, z in ((m - .34, .24), (m + .34, .24), (m + .10, .52), (m - .10, .52)) for d in (-.02, .02)], None, .01), f.fest.rod((m, s * .45, .50), (m, s * .74, .50), .05, None, 10)) for m in (.72, -.70)]
    k = f.rumpf; k.box(-1.95, 1.85, -.50, .50, .44, .92, None, .015); k.box(-2.05, 1.98, -.92, .92, .985, 1.03, None, .006); hz = shade(p, 1.05)
    k.hull(spiegel([(2.02, .84, 1.03), (2.02, .84, 1.62), (1.90, .80, 2.30), (1.82, .76, 2.36), (.66, .80, 2.36), (.62, .86, 2.28), (.62, .88, 1.03)]), hz, .02); v = k.frame((1.962, 0, 1.96), Y, V(-.12, 0, .68)); v.n = norm(V(.68, 0, .12)); v.haft = True; [(v.box(a, b, -.20, .20, 0, .005, GLASS, 0), v.rahmen(a - .02, b + .02, -.22, .22)) for a, b in ((-.70, -.06), (.06, .70))]; v.haft = False; G = k.frame((2.022, 0, 1.30), Y, Z); G.n = X; G.haft = True; G.gitter(-.36, .36, -.20, .22, 9, .025); G.haft = False
    for s in (-1, 1): S = quer(k.frame((1.28, s * .868, 1.60), X * -s, V(0, -s * .03, 1)), s); S.haft = True; S.rahmen(-.36, .36, -.50, .60, .014, .008); S.box(-.28, .28, .10, .52, 0, .005, GLASS, 0); S.box(-s * .24 - .05, -s * .24 + .05, -.08, -.05, 0, .03, STEEL); S.haft = False; scheinwerfer(k, (2.06, s * .66, 1.24), .10, .10); haken(k, 1.90, s * .36, .62)
    _pritsche(k, f, -2.05, .54, .90, 1.10, 1.58, hz, True, 4); _plane(k, -2.03, .52, .90, 1.56, 2.40, CANVAS_D); f.meta.pop('seats', None); k.box(-2.16, -1.95, -.08, .08, .50, .64, STEEL, .012); f.meta['hook'] = [-2.14, .57]; f.meta['kabine'] = True; return f

def su_gaz64():
    """GAS-64, der leichte Geländewagen vom Herbst 1941: schmale Spur, gerade Front"""
    f = Fahrzeug('su_gaz64', SU); p = f.paint; k = f.rumpf; f.meta['tracked'] = False; r = .38; rad4(f, r, .17, (1.18, -.92), 1.26, felge=.56, loch=6); k.box(-1.55, 1.52, -.34, .34, .44, .56, DARK, .02); hw = .66
    k.hull(spiegel([(1.44, .36, .56), (1.44, .36, 1.04), (1.36, .36, 1.09), (.50, .46, 1.14), (.50, .48, .56)]), None, .02); G = k.frame((1.442, 0, .80), Y, Z); G.n = X; G.haft = True; [G.box(y - .012, y + .012, -.18, .20, 0, .006, DARK, 0) for y in np.linspace(-.26, .26, 11)]; G.haft = False; k.box(-1.50, .52, -hw, hw, .50, .57, None, .01); k.hull(spiegel([(.52, .60, .55), (.52, .60, 1.12), (.44, .60, 1.16), (.40, .62, .55)]), None, .01)
    for s in (-1, 1):
        k.hull([V(x, s * y, z) for x, z in ((.44, .55), (.44, 1.12), (.32, 1.02), (.24, .74), (-.34, .74), (-.44, .98), (-1.50, .98), (-1.50, .55)) for y in (hw - .02, hw + .01)], None, .004) if False else [k.box(a, b, s * hw - .014, s * hw + .014, .55, z, None, .004) for a, b, z in ((.30, .46, 1.08), (-.36, .30, .72), (-1.50, -.36, .97))]
        bg = [(1.18 + .56, .74), (1.18 + .44, .90), (1.18 - .40, .90), (.44, .56)]; k.skin([[(a, s * y, c) for a, c in bg] for y in (.40, .76)], None, False, False); k.skin([[(a, s * y, c - .012) for a, c in bg] for y in (.40, .76)], DARK, False, False); k.box(-1.40, -.44, min(s * .48, s * .74), max(s * .48, s * .74), .83, .86, None, .006); scheinwerfer(k, (1.44, s * .50, .98), .085, .08)
    k.box(-1.52, -1.48, -hw, hw, .55, .97, None, .006); k.reifen((-1.60, .0, .80), .36, .15, ax=(1, 0, 0)); k.box(1.60, 1.66, -.62, .62, .46, .56, None, .012); [k.rod((1.4, y, .5), (1.62, y, .5), .02, DARK, 7) for y in (-.28, .28)]; [k.rod(a, b, .012, None, 6) for a, b in (((.48, -.58, 1.12), (.38, -.58, 1.52)), ((.48, .58, 1.12), (.38, .58, 1.52)), ((.38, -.58, 1.52), (.38, .58, 1.52)))]; k.hull([(x, y, z) for x, z in ((.485, 1.13), (.475, 1.13), (.385, 1.51), (.375, 1.51)) for y in (-.57, .57)], GLASS)
    for x, ys in ((-.06, (-.30, .30)), (-.86, (-.30, .30))): [(k.box(x - .20, x + .22, y - .21, y + .21, .62, .72, LEATHER, .03), k.box(x - .27, x - .20, y - .21, y + .21, .72, 1.12, LEATHER, .03)) for y in ys]
    k.tube([(.24 - .03 * math.sin(a), -.30 + .18 * math.cos(a), 1.04 + .17 * math.sin(a)) for a in np.linspace(0, 6.283, 17)], .012, DARK, 5); f.meta['seats'] = [(-.06, -.30, .72), (-.06, .30, .72), (-.86, -.30, .72), (-.86, .30, .72)]; f.meta['open'] = True; f.meta['hook'] = [-1.70, .5]; return f
def su_moto(): return _gespann('su_moto', SU, False)
ALLE = [su_t26, su_t26s, su_ot133, su_bt5, su_bt7, su_t28, su_t34a, su_t34, su_kv1, su_kv2, su_t38, su_t40, su_t60, su_t20, su_zis30, su_ba10, su_ba20, su_lkw, su_lkw_offen, su_gaz, su_bm13, su_stz5, su_gaz64, su_moto]
if __name__ == '__main__': main(ALLE, '/tmp/su.jpg')
