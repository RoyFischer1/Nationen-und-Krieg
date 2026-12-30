"""Kriegsjahr 1942: neue Panzer und Selbstfahrlafetten, soweit möglich auf den vorhandenen Fahrwerken. x vorn, y rechts, z oben, Meter.
Aufruf: python3 neu42.py [id …], danach dreimal python3 entflechten.py"""
from teile import *
from de_rad import seite, platte_f, spiegel
from pl import quer
import de_panzer as D_, vorlagen42 as V42, sowjet as S_, usa as U_, fremd as F_, italien2 as I_, italien as I1, pl as P_
from sowjet import haken, dt, SU
from usa import b30, US
def umbenennen(f, id): f.id = f.meta['id'] = id; return f
def ohne_turm(f): f.turm = Kit(f.paint); f.rohr = Kit(f.paint); f.meta.pop('muzzle2', None); return f.turm
def bremse(g, x, r, art='kugel'):
    """Mündungsbremse: Kugelform mit einer Kammer (7,5 cm L/43) oder zwei Kammern (8,8 cm, 7,62 cm); liefert die neue Mündung"""
    if art == 'kugel': g.lathe((x, 0, 0), X, [(r * 1.0, -.03), (r * 1.22, 0), (r * 1.75, .05), (r * 1.95, .11), (r * 1.75, .17), (r * 1.2, .205), (r * .62, .205), (r * .62, .10), (0, .10)], 22); [g.lathe((x + .11, s * r * 1.72, 0), Y * s, [(r * .85, -.01), (r * .80, .012), (0, .012)], 14, BLACK) for s in (-1, 1)]; return x + .205
    g.lathe((x, 0, 0), X, [(r, -.03), (r * 1.25, 0), (r * 1.30, .06), (r * 1.72, .10), (r * 1.72, .20), (r * 1.30, .22), (r * 1.30, .27), (r * 1.66, .30), (r * 1.60, .40), (r * 1.1, .43), (r * .62, .43), (r * .62, .30), (0, .30)], 24)
    [g.hull([(x + a, s * r * e, z) for a in (d, d + .07) for e, z in ((1.12, -r * .75), (1.12, r * .75), (1.73, -r * .55), (1.73, r * .55))], BLACK, 0) for d in (.115, .315) for s in (-1, 1)]; return x + .43
# ---------------------------------------------------------------- Deutschland
def de_pz3l():
    """Panzer III Ausf. L: lange 5-cm-Kanone L/60, 20-mm-Vorpanzer an Fahrerfront und Blende"""
    f = Fahrzeug('de_pz3l', DE); R, *_ = D_._pz3wanne(f, 'j'); D_._pz3aufbau(R, 'j'); D_._pz3turm(f, 'j')
    f.rohr = g = Kit(f.paint); g.skin([[(.02 + .15 * math.cos(t), y, .21 * math.sin(t)) for t in np.linspace(-1.5, 1.5, 9)] for y in (-.56, .56)], None, False); g.hull([(x, y, z) for x in (-.03, .05) for y in (-.56, .56) for z in (-.2, .2)], None, .01); rohr(g, 2.52, .038, .056, .46, .105, x0=.12); mg(g, (.25, .27, .02), .30)
    g.skin([[(.24 + .055 * math.cos(q), y, .23 * math.sin(q)) for q in np.linspace(-1.5, 1.5, 9)] for y in (-.58, .58)], None, True, False); [g.box(.10, .25, y - .02, y + .02, -.12, .12, None, .004) for y in (-.50, .50)]; g.box(.29, .30, -.33, -.24, .02, .07, DARK); f.meta['muzzle'] = (2.64, 0, 0)
    for y0, y1, z0, z1 in ((-1.02, 1.02, 1.17, 1.265), (-1.02, 1.02, 1.545, 1.60), (-1.02, -.76, 1.26, 1.55), (-.28, .28, 1.26, 1.55), (.76, 1.02, 1.26, 1.55)): R.box(1.635, 1.66, y0, y1, z0, z1, None, .003)
    [R.box(1.50, 1.64, y - .02, y + .02, z - .02, z + .02, None, .003) for y in (-.92, 0, .92) for z in (1.22, 1.57)]; return f
def _lang75(g, x0, L, r=.050): rohr(g, L - .20, r, .064, .40, .118, x0=x0); return bremse(g, x0 + L - .21, r)
def de_pz4f2():
    """Panzer IV Ausf. F2: Ausf. F mit der 7,5-cm-KwK 40 L/43"""
    f = umbenennen(D_.de_pz4f(), 'de_pz4f2'); f.rohr = g = Kit(f.paint); g.skin([[(.02 + .17 * math.cos(q), y, .23 * math.sin(q)) for q in np.linspace(-1.5, 1.5, 11)] for y in (-.42, .56)], None, False); g.hull([(x, y, z) for x in (-.03, .06) for y in (-.42, .56) for z in (-.22, .22)], None, .01)
    g.lathe((.14, 0, 0), X, [(.155, 0), (.150, .05), (.130, .09), (.125, .30), (.10, .32)], 26); m = _lang75(g, .14, 2.62); mg(g, (.17, .33, .02), .36); f.meta['muzzle'] = (m, 0, 0); return f
def de_stug3f():
    """StuG III Ausf. F: StuK 40 L/43 in kastenförmiger Blende, geschlossene linke Wange, Lüfter auf dem Dach"""
    f = umbenennen(V42.de_stug3b(), 'de_stug3f'); k = f.rumpf; V_ = .42; z1, z2 = 1.455, 1.915; ya = -.22
    # die offene Mulde des alten Zielfernrohrs ist ab der Ausf. C/D verschlossen
    k.hull([(1.09 + V_, y, z1 + .02) for y in (-.95, ya - .03)] + [(.38 + V_, -.775, z2 + .004), (.38 + V_, ya - .03, z2 + .004), (1.02 + V_, -.90, z1 + .10), (1.02 + V_, ya - .03, z1 + .10), (.36 + V_, -.95, z1 + .02), (.36 + V_, ya - .03, z1 + .02)], None, .008)
    k.lathe((-.05, .28, z2), Z, [(.15, 0), (.15, .05), (.13, .085), (0, .10)], 26); k.box(.30, .66, -.62, -.34, z2 - .005, z2 + .05, None, .012)
    f.rohr = g = Kit(f.paint); g.hull([(x, y, z) for x, b, a, c in ((-.10, .30, -.20, .31), (.24, .27, -.19, .29), (.33, .20, -.15, .22)) for y in (-b, b) for z in (a, c)], None, .02); [g.bolt((.245, y, z), X, .013) for y in (-.21, .21) for z in (-.12, .22)]
    g.lathe((.30, 0, 0), X, [(.150, 0), (.150, .05), (.128, .07), (.122, .30), (.10, .32)], 26); m = _lang75(g, .30, 2.30); f.meta['muzzle'] = (m, 0, 0); return f
def de_marder3():
    """Marder III (Sd.Kfz. 139): 7,62-cm-Pak 36(r) hoch auf dem Fahrgestell des 38(t), vorn und seitlich ein Schild, hinten offen"""
    f, a = fahrwerk_von('de_pz38t', 'de_marder3'); k = f.rumpf = a.rumpf; f.meta['open'] = True; P, N, C = k.get(); q = a.meta['turret']; zt = float(q[2])
    k.lathe((q[0] - .05, 0, zt - .03), Z, [(.60, 0), (.60, .04), (.34, .05), (.30, .14), (0, .15)], 34); k.box(-1.45, -.35, -.80, .80, zt - .10, zt - .05, shade(DE, .8), .006)
    sch = lambda *p: k.sheet(*p, .015); zu, zo = zt + .02, zt + .92; xv = .62
    sch((xv, -.62, zu), (xv, -.16, zu), (xv - .26, -.15, zo), (xv - .26, -.50, zo)); sch((xv, .16, zu), (xv, .62, zu), (xv - .26, .50, zo), (xv - .26, .15, zo)); sch((xv - .19, -.16, zu + .66), (xv - .19, .16, zu + .66), (xv - .26, .15, zo), (xv - .26, -.15, zo))
    for s in (-1, 1):
        sch((xv, s * .62, zu), (.12, s * .98, zu - .04), (-.06, s * .80, zo - .03), (xv - .26, s * .50, zo)); sch((.12, s * .98, zu - .04), (-1.02, s * .98, zu - .04), (-.72, s * .82, zo - .20), (-.06, s * .80, zo - .03)); S = quer(k.frame((-.42, s * .915, zu + .34), X * -s, V(0, -s * .17, .84)), s); S.haft = True; S.kreuz(0, 0, .15, 41); S.bolts((-.46, -.30), (.46, -.30), 8, .012); S.haft = False
        k.box(-1.50, -.40, min(s * .78, s * .81), max(s * .78, s * .81), zt - .06, zt + .22, None, .004); k.rod((-1.48, s * .80, zt + .40), (-1.02, s * .82, zt + .44), .012, None, 7); k.rod((-1.48, s * .80, zt + .20), (-1.48, s * .80, zt + .40), .012, None, 7); kasten(k, -1.60, -.95, min(s * .84, s * 1.02), max(s * .84, s * 1.02), zt - .34, zt - .12)
    k.box(-1.52, -1.49, -.80, .80, zt - .05, zt + .20, None, .004); [k.box(-1.44, -1.02, y - .11, y + .11, zt - .05, zt + .12, shade(DE, .9), .01) for y in (-.52, -.26, .26, .52)]; k.antenne((-1.40, -.82, zt + .20), 1.6)
    F = k.frame((xv - .10, -.38, zu + .36), Y, V(-.26, 0, .90)); F.n = norm(V(.90, 0, .26)); F.seh(0, .12, .20, .10, .03)
    f.meta['gun'] = (.32, 0, zt + .36); g = f.rohr; g.box(-.70, .20, -.13, .13, -.13, .12, None, .02); g.box(-.92, -.66, -.12, .12, -.11, .13, STEEL, .02); g.box(.24, .29, -.24, .24, -.22, .28, None, .012); g.lathe((.10, 0, .0), X, [(.085, 0), (.085, .40), (.070, .42), (.066, 1.10), (.055, 1.14), (.046, 2.52)], 24); m = bremse(g, 2.62, .046, 'zwei'); g.rod((.10, 0, -.13), (.95, 0, -.13), .050, None, 12); [g.prism([(-.16, -.38), (.12, -.38), (.10, .02), (-.10, .04)], min(s * .15, s * .18), max(s * .15, s * .18), None, .006) for s in (-1, 1)]; g.rod((-.42, -.24, -.06), (-.42, -.24, .10), .055, STEEL, 12)
    f.meta['muzzle'] = (m, 0, 0); f.meta['hatch'] = (-.80, -.40, zt + .55); f.meta['seats'] = [(-.95, .42, zt)]; f.turm = Kit(f.paint); f.meta.pop('turret', None); f.meta['half'] = 2.32; return f
def de_tiger():
    """Tiger Ausf. E, frühe Serie: Schachtellaufwerk mit acht Achsen, senkrechte Platten, Hufeisenturm, 8,8-cm-KwK 36 L/56"""
    f = Fahrzeug('de_tiger', DE); p = f.paint; f.meta['tracked'] = True; tc = 1.411; w = .725; r = .40; wh = r + .055; wx = [1.90 - i * .525 for i in range(8)]; sp = (2.62, .84, .40); le = (-2.46, .70, .30)
    aussen = laufrolle(r, .30, p, True, .82, 'loch', 6, .06); innen = laufrolle(r, .22, p, True, .82, 'loch', 6, .05)
    f.raeder(aussen, wx[0::2], wh, tc, r, .14); f.raeder(innen, wx[0::2], wh, tc, r, -.20); f.raeder(innen, wx[1::2], wh, tc, r, .0); f.raeder(innen, wx[1::2], wh, tc, r, -.33)
    f.raeder(triebrad(sp[2], w * .82, p, 20, 'speichen', 8), [sp[0]], sp[1], tc, sp[2]); f.raeder(leitrad(le[2], w * .8, p, 'speichen', 8), [le[0]], le[1], tc, le[2]); f.kette(umlauf([(sp[0], sp[1], sp[2] + .025), (le[0], le[1], le[2] + .04)] + [(x, wh, r + .04) for x in wx], .012, [(x, wh + r + .04) for x in wx]), tc, w, .13, 'offen')
    k = f.rumpf; hw = .90; zs = 1.33; zd = 1.79; B = 1.555; xv = 2.02
    k.prism([(-2.92, .50), (2.30, .47), (2.98, .80), (3.04, 1.05), (2.96, 1.24), (xv - .02, zs + .03), (-2.98, zs + .03), (-3.06, .95)], -hw, hw, None, .012); k.box(-2.98, xv - .06, -B, B, zs, zs + .05, None, .006)
    k.hull([(x, s * B, z) for s in (-1, 1) for x, z in ((xv, zs + .01), (xv - .07, zd), (-2.98, zd), (-3.05, zs + .01))], None, .010)
    # Bug: zwei Platten mit Schweissnaht, Schleppösen in den Seitenplatten, Scheinwerfer oben auf dem Kasten
    for s in (-1, 1): k.prism([(2.80, .78), (3.24, .84), (3.26, 1.02), (3.12, 1.10), (2.80, 1.12)], min(s * (hw - .06), s * (hw + .01)), max(s * (hw - .06), s * (hw + .01)), None, .008); schaekel(k, 3.18, s * (hw - .03), .93, .055); k.lampe((1.88, s * 1.24, zd + .16), .10, None, .10); k.lathe((-.0, 0, 0), Z, [(0, 0), (0, 0)], 6) if False else None
    k.rod((3.035, -hw, 1.04), (3.035, hw, 1.04), .020, None, 8); [k.merge(glied(.13, .42, 'offen'), np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float), (2.98, y, .92)) for y in ()]
    v = k.frame((xv - .034, 0, zs + .24), Y, V(-.07, 0, .46)); v.n = norm(V(.46, 0, .07)); v.haft = True; v.box(-.95, -.33, -.13, .13, 0, .05, None, .012); v.box(-.88, -.40, -.055, .055, .05, .10, None, .010); v.box(-.82, -.46, -.014, .014, .10, .106, DARK, 0); v.haft = False; k.lathe((xv - .05, .66, zs + .23), X, [(.25, 0), (.24, .06), (.18, .11), (.12, .12)], 28); k.ball((xv + .06, .66, zs + .23), .14, None, 20); mg(k, (xv + .16, .66, zs + .23), .34)
    T = k.frame((1.42, 0, zd), X, Y); T.haft = True
    for s in (-1, 1): k.lathe((1.44, s * 1.02, zd - .005), Z, [(.27, 0), (.27, .035), (.24, .05), (0, .055)], 28); k.box(1.62, 1.76, s * 1.02 - .10, s * 1.02 + .10, zd - .01, zd + .07, None, .015)
    T.haft = False; k.lathe((1.50, 0, zd - .005), Z, [(.17, 0), (.17, .05), (.15, .07), (0, .08)], 24)
    # Motordeck: Mittelklappe, seitlich vier Gitter, zwei Einfüllstutzen
    M = k.frame((-2.0, 0, zd), X, Y); M.haft = True; M.luke(-.72, .62, -.50, .50, .022, 0); [M.gitter(a, b, s * 1.03 - .40, s * 1.03 + .40, 7, .024) for s in (-1, 1) for a, b in ((-.78, -.20), (-.02, .56))]; M.haft = False; [k.lathe((-1.72 - .55 * i, 0, zd + .02), Z, [(.16, 0), (.16, .03), (.10, .05), (0, .055)], 22) for i in range(2)]
    # Heck: senkrechte Auspufftöpfe unter Blechhauben, Winde, Vorfilterkästen
    for s in (-1, 1): k.lathe((-3.20, s * .52, .98), Z, [(.10, 0), (.10, .62), (.07, .66), (.05, .84), (0, .84)], 20, RUST); k.skin([[(-3.20 - .15 * math.cos(q), s * .52 + .17 * math.sin(q), z) for q in np.linspace(-1.5, 1.5, 9)] for z in (.94, 1.50)], None, False); k.box(-3.24, -3.04, s * 1.20 - .22, s * 1.20 + .22, 1.36, 1.74, None, .03)
    H = k.frame((-3.06, 0, .98), Y, Z); H.n = V(-1, 0, 0); H.box(-.22, .22, -.16, .20, 0, .05, None, .012); H.bolts((-.80, -.30), (.80, -.30), 11, .018); f.meta['hook'] = [-3.18, .66]; k.box(-3.20, -3.02, -.09, .09, .60, .74, STEEL, .012)
    # Seiten: Kotblech, Abschleppseil, Gerät, Balkenkreuz
    for s in (-1, 1):
        k.box(-2.95, 1.95, min(s * B, s * 1.775), max(s * B, s * 1.775), zs - .005, zs + .010, None, .003); k.sheet((1.95, s * .95, zs + .0), (1.95, s * 1.775, zs + .0), (3.02, s * 1.775, 1.36), (3.02, s * .95, 1.36), .012); k.sheet((3.02, s * .95, 1.36), (3.02, s * 1.775, 1.36), (3.16, s * 1.775, 1.16), (3.16, s * .95, 1.16), .012); k.sheet((-2.95, s * .95, zs + .0), (-2.95, s * 1.775, zs + .0), (-3.18, s * 1.775, 1.10), (-3.18, s * .95, 1.10), .012)
        S = quer(k.frame((-.4, s * B, zs + .23), X * -s, Z), s); S.haft = True; S.kreuz(-s * -.55, .0, .19, 41); S.haft = False; Q = k.frame((0, s * 1.30, zd + .004), X, Y * s); Q.n = Z
        S_ = [(1.55, s * 1.44, zd + .025), (.2, s * 1.46, zd + .025), (-1.2, s * 1.44, zd + .025), (-2.1, s * 1.47, zd + .025)] if s < 0 else [(1.45, s * 1.46, zd + .025), (.1, s * 1.44, zd + .025), (-1.9, s * 1.46, zd + .025)]; k.tube([V(*q) for q in S_], .018, STEEL, 7); Q.werkzeug('spaten' if s < 0 else 'stange', -.6, .02, 1.2)
    # Turm: Hufeisen aus einer gebogenen 80-mm-Platte, breite Blende, Trommelkuppel links hinten, Gepäckkasten
    t = f.turm; f.meta['turret'] = (.10, 0, zd + .02); h = .82; t.lathe((0, 0, -.03), Z, [(.98, 0), (.98, .035), (0, .04)], 52, DARK)
    U = [(.94, .82), (.60, .98), (-.20, 1.03)] + [(-.24 + 1.03 * math.cos(a), 1.03 * math.sin(a)) for a in np.linspace(math.pi / 2 + .12, math.pi, 12)[:-1]] + [(-1.27, 0)]; plan = U + [(x, -y) for x, y in U[-2::-1]]
    t.skin([[(x, y, z) for x, y in plan] for z in (.0, h - .03)] + [[(x * .985, y * .985, h) for x, y in plan]], None, True, False, (True, True), 34); D = t.frame((0, 0, h), X, Y)
    t.lathe((-.42, -.52, h - .005), Z, [(.39, 0), (.39, .25), (.37, .27), (.30, .275), (0, .275)], 36); [t.box(-.42 + .392 * math.cos(a) - .025, -.42 + .392 * math.cos(a) + .025, -.52 + .392 * math.sin(a) - .025, -.52 + .392 * math.sin(a) + .025, h + .13, h + .17, DARK, 0) for a in np.linspace(0, 6.283, 6)[:-1] + .3]; f.meta['hatch'] = (-.42, -.52, h + .27); t.lukenmass = (-.42, -.52, h + .272, .25, 'eine')
    D.haft = True; D.luke(-.34, .10, .36, .74, .030, 1); D.haft = False; t.lathe((-.62, .10, h), Z, [(.17, 0), (.17, .05), (.14, .08), (0, .085)], 24); t.box(.30, .42, .38, .52, h - .01, h + .07, None, .012)
    for s in (-1, 1): F = quer(t.frame((.34, s * 1.0, .50), X * -s, Z), s); F.haft = True; F.box(-.10, .10, -.045, .045, -.02, .03, None, .012); F.box(-.07, .07, -.010, .010, .03, .035, DARK, 0); F.haft = False; t.lathe((-.95, s * .80, .42), norm(V(-.7, s * .75, 0)), [(.075, -.02), (.070, .035), (.03, .05), (0, .05)], 16); [t.rod((x, s * 1.02, .66), (x, s * 1.11, .66), .035, None, 10) for x in (.10, -.55)]
    t.skin([[(-1.10 - .28 * e, y * (1.0 - .05 * e), z) for y, z in ((-.66, .16), (.66, .16), (.66, .62), (-.66, .62))] for e in (0, 1, 1.6)], None, True, True, (True, True)); [t.box(-1.56, -1.24, y - .012, y + .012, .14, .64, None, .004) for y in (-.36, .36)]
    f.meta['gun'] = (.98, 0, .41); g = f.rohr; g.hull([(x, y, z) for x, b, c in ((-.06, .82, .33), (.11, .82, .33), (.15, .79, .30)) for y in (-b, b) for z in (-c, c)], None, .015); g.hull([(x, y, z) for x, b, c in ((.10, .34, .27), (.30, .27, .22)) for y in (-b, b) for z in (-c, c)], None, .04); g.lathe((.26, 0, 0), X, [(.185, 0), (.180, .10), (.150, .14), (.142, .52), (.118, .56), (.108, 1.50), (.088, 1.54), (.074, 3.66)], 30); m = bremse(g, 3.90, .070, 'zwei')
    mg(g, (.14, .46, .03), .30); g.box(.15, .158, -.52, -.40, .02, .08, DARK, 0); f.meta['muzzle'] = (m, 0, 0); t.antenne((-1.05, .62, h - .1), 1.8) if False else k.antenne((-2.75, -1.35, zd), 1.9); f.meta['half'] = 3.16; return f
# ---------------------------------------------------------------- Sowjetunion
def _turm34s(f, zo):
    """Sechseckturm von 1942: gegossen, senkrechtere Wände, zwei runde Luken"""
    t = f.turm; f.meta['turret'] = (.60, 0, zo + .03); h = .73; t.lathe((0, 0, -.045), Z, [(.80, 0), (.80, .045), (.76, .05), (0, .05)], 48)
    un = [(.88, .36), (.10, .82), (-.36, .82), (-1.08, .44)]; ob = [(.62, .29), (.06, .66), (-.34, .66), (-.92, .36)]; R = lambda l, z, zh=None: [(x, y, z if x > -.7 or zh is None else zh) for x, y in l] + [(x, -y, z if x > -.7 or zh is None else zh) for x, y in l[::-1]]
    mi = lambda a: [(x + (q - x) * a, y + (e - y) * a) for (x, y), (q, e) in zip(un, ob)]; t.skin([R(un, .0, .10), R([(x * 1.012, y * 1.012) for x, y in mi(.02)], .035, .13), R([(x * 1.008, y * 1.008) for x, y in mi(.90)], h - .07), R([(x * .985, y * .975) for x, y in mi(1)], h - .015), R([(x * .93, y * .90) for x, y in mi(1)], h)], None, True, True, (True, True), 27)
    for s in (-1, 1):
        F = quer(t.frame((-.13, s * .755, h * .52), X * -s, V(0, -s * .16, h)), s); F.haft = True; F.seh(s * -.30, .06, .20, .09, .05); F.haft = False; t.lathe((-.34, s * .765, h * .36), norm(V(0, s, .22)), [(.055, -.01), (.050, .02), (.022, .03), (.018, .045), (0, .05)], 14); [t.tube([(x - .10, s * .735, z), (x - .10, s * .80, z + .01), (x + .10, s * .80, z + .01), (x + .10, s * .735, z)], .013, None, 7) for x, z in ((-.06, .50), (-.44, .50))]
        t.lathe((-.24, s * .30, h - .02), Z, [(.26, 0), (.26, .045), (.235, .06), (0, .062)], 30); t.tube([(.44, s * .30, h - .03), (.44, s * .30, h + .04), (.50, s * .30, h + .04), (.50, s * .30, h - .03)], .013, None, 7)
    f.meta['hatch'] = (-.24, -.30, h + .04); t.lukenmass = (-.24, -.30, h + .046, .21, 'eine'); [t.lathe((.22, y, h - .01), Z, [(.10, 0), (.10, .025), (.072, .035), (.070, .12), (.082, .125), (.082, .20), (.05, .225), (0, .23)], 18) for y in (-.24, .26)]; [t.box(.282, .306, y - .04, y + .04, h + .135, h + .185, DARK, 0) for y in (-.24, .26)]; t.lathe((-.70, 0, h - .015), Z, [(.15, 0), (.145, .05), (.08, .08), (0, .085)], 22)
    f.meta['gun'] = (.70, 0, h * .48); g = f.rohr; g.hull([(x, y, z) for x, y, z in [(-.10, s * .28, z) for s in (-1, 1) for z in (-.20, .20)] + [(.20, s * .245, z) for s in (-1, 1) for z in (-.175, .165)] + [(.34, s * .15, z) for s in (-1, 1) for z in (-.15, .11)]], None, .02); g.hull([(x, y, z) for x, y, z in [(.12, s * .115, z) for s in (-1, 1) for z in (-.10, .20)] + [(.62, s * .10, z) for s in (-1, 1) for z in (-.02, .165)] + [(.62, s * .06, -.07) for s in (-1, 1)] + [(.30, s * .115, -.13) for s in (-1, 1)]], None, .02)
    g.lathe((.55, 0, .055), X, [(.082, 0), (.082, .06), (.066, .08), (.058, .55), (.053, 1.35), (.053, 1.64), (.0385, 1.64), (.0385, 1.45), (0, 1.45)], 26); f.meta['muzzle'] = (2.19, 0, .055); dt(g, (.12, .215, .02), .28); g.lathe((.16, -.205, .07), X, [(.036, 0), (.036, .035), (.020, .037), (0, .037)], 12, DARK)
def su_t34m42(): f = S_._t34('su_t34m42', True, _turm34s); return aufmalen(f, f.turm, -.52, .24, '27', .20)
def su_kw1s():
    """KW-1S: leichterer Schwerer Panzer mit kleinem Gussturm, Kommandantenkuppel und SiS-5"""
    f = S_._kv('su_kw1s', False); t = ohne_turm(f); zd = 1.62; f.meta['turret'] = (.42, 0, zd + .02); h = .78; t.lathe((0, 0, -.03), Z, [(.88, 0), (.88, .03), (.84, .04), (0, .04)], 48)
    pl = [(1.0, .40), (.84, .60), (.30, .84), (-.55, .84), (-1.05, .66), (-1.32, .44)]; plan = pl + [(x, -y) for x, y in pl[::-1]]; ring = lambda a, z, zb=None: [(x * a, y * a, z if zb is None or x > -.9 else zb) for x, y in plan]
    t.skin([ring(.98, .01, .15), ring(1.0, .05, .19), ring(.985, .22, .30), ring(.89, h - .08), ring(.85, h - .02), ring(.80, h)], None, True, True, (True, True), 48)
    t.lathe((-.62, -.30, h - .03), Z, [(.29, 0), (.29, .06), (.26, .20), (.23, .235), (0, .24)], 34); [t.box(-.62 + .275 * math.cos(a) - .03, -.62 + .275 * math.cos(a) + .03, -.30 + .275 * math.sin(a) - .03, -.30 + .275 * math.sin(a) + .03, h + .07, h + .11, DARK, 0) for a in np.linspace(0, 6.283, 6)[:-1]]
    t.lathe((-.28, .34, h - .02), Z, [(.27, 0), (.27, .04), (.245, .055), (0, .056)], 30); f.meta['hatch'] = (-.28, .34, h + .035); t.lukenmass = (-.28, .34, h + .038, .22, 'eine'); [t.lathe((.34, y, h - .02), Z, [(.085, 0), (.085, .03), (.06, .04), (.058, .13), (.068, .135), (.068, .19), (0, .21)], 16) for y in (-.30, .30)]; t.lathe((.05, 0, h - .01), Z, [(.13, 0), (.12, .035), (0, .06)], 20)
    for s in (-1, 1): F = quer(t.frame((.10, s * .80, .42), X * -s, V(0, -s * .12, .72)), s); F.haft = True; F.seh(0, .03, .18, .08, .04); F.haft = False; t.lathe((-.30, s * .79, .34), (0, s, .18), [(.05, -.01), (.045, .02), (0, .026)], 14); t.tube([(-.75, s * .72, .42), (-.75, s * .82, .43), (-.50, s * .85, .43), (-.50, s * .76, .42)], .014, None, 7)
    t.ball((-1.22, 0, .44), (.09, .12, .12), None, 16); mg(t, (-1.28, 0, .44), .30, .018, math.pi); g = f.rohr; f.meta['gun'] = (.92, 0, .38); g.skin([[(-.04 + .20 * math.cos(q), y, .27 * math.sin(q)) for q in np.linspace(-1.5, 1.5, 13)] for y in (-.34, .34)], None, False, True, (True, True)); g.hull([(x, y, z) for x, y, z in [(.10, s * .125, z) for s in (-1, 1) for z in (-.20, .15)] + [(.58, s * .10, z) for s in (-1, 1) for z in (-.17, .06)]], None, .03)
    g.lathe((.45, 0, .03), X, [(.095, 0), (.095, .07), (.070, .09), (.060, .70), (.053, 1.60), (.053, 1.82), (.0385, 1.82), (.0385, 1.6), (0, 1.6)], 26); dt(g, (.12, .235, .02), .28); f.meta['muzzle'] = (2.27, 0, .03); return aufmalen(f, t, -.55, .36, '12', .24)
def su_t70():
    """T-70: verlängertes Fahrwerk des T-60 mit fünf Rollen, Fahrerkasten links, 45-mm-Turm nach links versetzt"""
    f = Fahrzeug('su_t70', SU); p = f.paint; f.meta['tracked'] = True; f.meta['w'] = w = .30; tc = 1.03; r = .255; wh = r + .035; wx = [1.24, .62, .0, -.62, -1.24]; sp = (1.80, .62, .26); le = (-1.86, .50, .255); rz = .90; rol = [1.05, .0, -1.05]
    f.raeder(laufrolle(r, w * .60, p, False, .84, 'loch', 6), wx, wh, tc, r); f.raeder(laufrolle(.085, w * .6, p, False, .8), rol, rz - .02, tc, .085); f.raeder(laufrolle(le[2], w * .60, p, False, .84, 'loch', 6), [le[0]], le[1], tc, le[2]); f.raeder(triebrad(sp[2], w * .8, p, 15, 'scheibe'), [sp[0]], sp[1], tc, sp[2])
    f.kette(umlauf([(le[0], le[1], le[2] + .03), (sp[0], sp[1], sp[2] + .02)] + [(x, wh, r + .035) for x in wx] + [(x, rz, .11) for x in rol], .02, [(x, rz + .11) for x in rol]), tc, w, .098, 'zahn'); k = f.rumpf; hw = .845; zt = 1.40
    for s in (-1, 1): [f.fest.hull([V(x + .16, s * (hw + .03) + d, .42 + e) for d in (-.02, .02) for e in (-.05, .05)] + [V(x, s * (hw + .05) + d, wh + e) for d in (-.02, .02) for e in (-.04, .04)], None, .01) for x in wx]
    k.prism([(1.76, .34), (2.16, .66), (2.15, .80), (1.02, 1.05), (-2.02, 1.05), (-2.14, .84), (-1.92, .34)], -hw, hw, None, .010); k.hull(spiegel([(1.10, .84, 1.02), (.86, .70, zt), (-1.55, .68, zt), (-2.08, .82, 1.04)]), None, .010)
    G = k.frame((1.60, 0, .925), V(-1, 0, .221), Y); G.n = norm(V(.221, 0, 1)); G.haft = True; G.luke(-.30, .26, .04, .62, .016); G.haft = False; k.hull([V(x, y, z) for x, y, z in ((1.22, -.60, 1.0), (1.22, -.08, 1.0), (1.02, -.56, 1.46), (1.02, -.12, 1.46), (.62, -.58, 1.46), (.62, -.10, 1.46), (.6, -.60, 1.0), (.6, -.08, 1.0))], None, .012); v = k.frame((1.122, -.34, 1.22), Y, V(-.20, 0, .46)); v.n = norm(V(.46, 0, .20)); v.haft = True; v.luke(-.19, .19, -.16, .20, .022); v.seh(0, .08, .17, .06, .03); v.haft = False
    D = k.frame((-1.02, .22, zt), X, Y); D.haft = True; D.gitter(-.40, .30, -.36, .36, 10, .02); D.haft = False; D2 = k.frame((-1.80, 0, 1.235), V(1, 0, .68), Y); D2.n = norm(V(-.68, 0, 1)); D2.haft = True; D2.luke(-.16, .16, -.52, .52, .016, 0); D2.haft = False; k.topf((-1.40, .80, 1.16), (-.70, .80, 1.16), .06); k.topf((-1.40, .92, 1.10), (-.70, .92, 1.10), .05)
    kotfluegel(k, [(-2.22, .74), (-2.04, .98), (1.88, 1.0), (2.24, .80)], hw - .01, tc + w / 2 + .03, .008, .03, loop=f.loop, luft=.05)
    for s in (-1, 1): haken(k, 2.14, s * .50, .66); k.lampe((1.62, s * .70, 1.06), .075, None, .10); kasten(k, -.55, .20, min(s * .90, s * 1.14), max(s * .90, s * 1.14), 1.02, 1.18)
    t = f.turm; f.meta['turret'] = (.02, -.13, zt + .01); h = .52; t.lathe((0, 0, -.02), Z, [(.66, 0), (.66, .03), (0, .035)], 40); un = [(.70, .30), (.40, .60), (-.36, .62), (-.70, .34)]; ob = [(.50, .24), (.30, .43), (-.26, .44), (-.50, .27)]; R = lambda l, z: [(x, y, z) for x, y in l] + [(x, -y, z) for x, y in l[::-1]]
    t.skin([R(un, .01), R(un, .04), R(ob, h - .015), R([(x * .97, y * .97) for x, y in ob], h)], None, True, False, (True, True)); t.lathe((-.12, -.06, h - .01), Z, [(.25, 0), (.25, .035), (.22, .05), (0, .052)], 28); f.meta['hatch'] = (-.12, -.06, h + .03); t.lukenmass = (-.12, -.06, h + .036, .20, 'eine'); t.lathe((.22, .20, h - .01), Z, [(.06, 0), (.06, .02), (.045, .03), (.045, .11), (.055, .115), (.055, .17), (0, .19)], 14)
    for s in (-1, 1): F = quer(t.frame((.02, s * .525, h * .55), X * -s, V(0, -s * .18, h)), s); F.haft = True; F.seh(0, 0, .15, .07, .035); F.haft = False; [t.tube([(x, s * (.60 - .17 * z / h), z) for x, z in ((a, .05), (b, h - .04))], .012, None, 7) for a, b in ((.40, .30), (-.36, -.26))]
    f.meta['gun'] = (.58, .06, h * .48); g = f.rohr; g.hull([(x, y, z) for x, b, c in ((-.08, .27, .17), (.08, .25, .16), (.17, .15, .11)) for y in (-b, b) for z in (-c, c)], None, .03); g.lathe((.12, 0, 0), X, [(.072, 0), (.072, .05), (.058, .07), (.052, .36), (.042, .40), (.034, 1.30), (.034, 1.38), (.0225, 1.38), (.0225, 1.24), (0, 1.24)], 22); dt(g, (.12, -.16, .01), .28); f.meta['muzzle'] = (1.50, 0, 0); f.meta['hook'] = [-2.18, .55]; return aufmalen(f, t, -.05, .24, '4', .18, (1,))
# ---------------------------------------------------------------- USA
def _unterbau(id):
    """Fahrgestell des M3/M4: drei Rollenwagen je Seite, dreiteiliger verschraubter Bug, Kettenabdeckung"""
    tc, w, hw = 1.13, .42, .86; f = U_._laufwerk(id, [1.22, .0, -1.22], (2.20, .76, .345), (-2.28, .62, .29), tc, w, rz=.95, zp=.66, hw=hw, pitch=.152); k = f.rumpf; zk = 1.17
    k.prism([(2.05, .46), (2.42, .66), (2.52, .88), (2.42, 1.08), (2.20, zk + .02), (-2.60, zk + .02), (-2.74, .90), (-2.62, .46)], -hw, hw, None, .012); [k.rod((2.32, a, .84), (2.32, b, .84), .215, None, 26) for a, b in ((-.78, -.28), (-.22, .22), (.28, .78))]; [k.bolt((2.32 + .20 * math.cos(q), y, .84 + .20 * math.sin(q)), (0, 1, 0), .014) for y in (-.25, .25) for q in np.linspace(-1.2, 1.2, 5)]
    for s in (-1, 1):
        ya = tc + w / 2 + .02; k.sheet((2.30, s * .84, zk + .06), (2.30, s * ya, zk + .06), (2.68, s * ya, .98), (2.68, s * .84, .98), .014); k.box(-2.60, 2.30, min(s * hw, s * ya), max(s * hw, s * ya), zk + .045, zk + .06, None, 0); k.sheet((-2.60, s * .84, zk + .05), (-2.60, s * ya, zk + .05), (-2.80, s * ya, .98), (-2.80, s * .84, .98), .014); haken(k, 2.48, s * .56, .64)
    R = k.frame((-2.745, 0, .86), Y, Z); R.n = V(-1, 0, 0); R.haft = True; R.luke(-.42, -.01, -.24, .22, .02); R.luke(.01, .42, -.24, .22, .02); R.haft = False; f.meta['hook'] = [-2.90, .62]; k.box(-2.90, -2.72, -.10, .10, .56, .68, STEEL, .012); return f, tc, w, hw, zk
def us_sherman():
    """M4A1 Sherman: gegossene, rundum gerundete Wanne, runder Gussturm mit schmaler Blende M34, 75-mm-Kanone M3"""
    f, tc, w, hw, zk = _unterbau('us_sherman'); k = f.rumpf; ya = 1.30
    def quers(b, zt, rr, zu, wo=0.0):
        """halber Querschnitt der Gusswanne: senkrechte Seite, grosse Schulterrundung, leicht gewölbtes Dach"""
        n = 9; q = [(b, zu)] + [(b - rr + rr * math.cos(a), zt - rr + rr * math.sin(a)) for a in np.linspace(0, math.pi / 2, n)] + [(b * .3, zt + wo)]; return q + [(-y, z) for y, z in q[::-1]]
    zu = zk + .04; F = [(2.40, 1.12, 1.215, .02), (2.30, 1.20, 1.30, .07), (2.02, 1.27, 1.50, .16), (1.62, ya, 1.72, .26), (1.30, ya, 1.86, .32), (.95, ya, 1.90, .32), (-.70, ya, 1.90, .30), (-1.30, ya, 1.84, .28), (-2.10, ya - .02, 1.70, .24), (-2.58, ya - .06, 1.60, .22), (-2.68, ya - .16, 1.54, .20)]
    k.skin([[(x, y, z) for y, z in quers(b, zt, rr, zu)] for x, b, zt, rr in F], None, True, True, (True, True), 50)
    # Fahrerhauben mit Winkelspiegeln, Luken, Bug-MG rechts
    for s in (-1, 1):
        k.skin([[(x, s * .56 + e * .27 * math.sin(q), z0 + (z1 - z0) * max(0, math.cos(q)) ** .55) for q in np.linspace(-1.571, 1.571, 13)] for x, e, z0, z1 in ((1.80, .55, 1.55, 1.60), (1.70, .92, 1.56, 1.86), (1.55, 1.0, 1.58, 1.955), (1.18, 1.0, 1.70, 1.965), (.92, .92, 1.80, 1.93))], None, False, True, (True, True), 50)
        k.lathe((1.30, s * .56, 1.945), Z, [(.24, 0), (.24, .035), (.21, .05), (0, .052)], 26); k.lathe((1.28, s * .56, 1.99), Z, [(.075, 0), (.075, .03), (.05, .04), (0, .042)], 14); k.box(1.24, 1.33, s * .56 - .06, s * .56 + .06, 2.02, 2.08, None, .01); k.box(1.725, 1.745, s * .56 - .10, s * .56 + .10, 1.76, 1.80, DARK, 0); k.lampe((2.10, s * .86, 1.62), .085, None, .12); [k.tube([(2.02, s * .86 + e * .14, 1.46), (2.22, s * .86 + e * .14, 1.52), (2.20, s * .86 + e * .14, 1.72), (2.0, s * .86 + e * .14, 1.70)], .010, None, 6) for e in (-1, 1)]
    k.ball((1.90, .60, 1.50), (.15, .18, .17), None, 22); b30(k, (2.02, .60, 1.50), .32); k.tube([(1.98, -.16, 1.50), (2.06, -.16, 1.58), (2.06, .16, 1.58), (1.98, .16, 1.50)], .012, STEEL, 6); k.lathe((1.36, 0, 1.86), Z, [(.13, 0), (.13, .05), (.10, .08), (0, .09)], 20)
    D = k.frame((-1.62, 0, 1.79), V(1, 0, .17), Y); D.n = norm(V(-.17, 0, 1)); D.haft = True; D.luke(-.46, .44, -.52, -.01, .018); D.luke(-.46, .44, .01, .52, .018); [D.gitter(-.30, .34, s * .27 - .20, s * .27 + .20, 9, .012) for s in (-1, 1)]; D.haft = False; k.hull(spiegel([(-.78, .60, 1.88), (-.80, .58, 1.945), (-1.06, .58, 1.93), (-1.08, .60, 1.85)]), None, .012)
    for s in (-1, 1): k.lathe((-.98, s * .82, 1.86), Z, [(.10, 0), (.10, .04), (.08, .05), (0, .055)], 18); k.lathe((-2.80, s * .60, .98), Z, [(0, 0), (.09, .02), (.09, .16), (.13, .20), (.13, .36), (0, .36)], 18, DARK); S = quer(k.frame((-1.35, s * ya, 1.40), X * -s, Z), s); S.haft = True; S.werkzeug('spaten' if s < 0 else 'axt', -.45, .02, .95); S.haft = False
    t = f.turm; f.meta['turret'] = (.08, 0, 1.915); h = .70; t.lathe((0, 0, -.035), Z, [(.90, 0), (.90, .04), (0, .045)], 50)
    prof = lambda a_, b_, d: [(a_ * math.copysign(abs(math.cos(a)) ** .86, math.cos(a)) + d - (.22 if math.cos(a) < -.3 else 0) * abs(min(0, math.cos(a) + .3)), b_ * math.copysign(abs(math.sin(a)) ** .90, math.sin(a))) for a in np.linspace(0, 2 * math.pi, 49)[:-1]]
    t.skin([[(x, y, z if x > -.80 else max(z, .14)) for x, y in prof(a_, b_, d)] for z, a_, b_, d in ((.0, .93, .86, 0), (.05, .97, .90, 0), (.30, .97, .90, -.01), (h - .22, .90, .83, -.03), (h - .08, .78, .70, -.05), (h - .015, .62, .55, -.06), (h, .45, .40, -.06))], None, True, True, (True, True), 62)
    t.lathe((-.20, .34, h - .07), Z, [(.34, 0), (.34, .10), (.31, .125), (.27, .13), (0, .13)], 34); T = t.frame((-.20, .34, h + .06), X, Y); T.haft = True; T.luke(-.21, .21, -.22, -.01, .018); T.luke(-.21, .21, .01, .22, .018); T.haft = False; f.meta['hatch'] = (-.20, .34, h + .065); t.lukenmass = (-.20, .34, h + .072, .23, 'zwei')
    dachmg(t, (.16, .34, h + .26), h + .03); t.lathe((.20, -.34, h - .04), Z, [(.09, 0), (.09, .04), (.06, .05), (.06, .11), (0, .12)], 16); t.lathe((-.62, .0, h - .08), Z, [(.14, 0), (.14, .04), (.09, .07), (0, .075)], 20); [t.tube([(-.10, s * .82, .40), (-.10, s * .91, .42), (-.28, s * .91, .42), (-.28, s * .82, .40)], .012, None, 7) for s in (-1,)]; t.lathe((-.36, -.80, .30), norm(V(-.1, -1, .1)), [(.12, -.03), (.11, .03), (0, .035)], 18); t.antenne((-.92, -.26, h - .16), 1.8)
    f.meta['gun'] = (.84, 0, .33); g = f.rohr; g.skin([[(-.02 + .15 * math.cos(q), y, .24 * math.sin(q)) for q in np.linspace(-1.5, 1.5, 11)] for y in (-.34, .34)], None, False); g.hull([(x, y, z) for x, b, c in ((.08, .17, .19), (.30, .13, .15)) for y in (-b, b) for z in (-c, c)], None, .035); g.lathe((.26, 0, 0), X, [(.105, 0), (.105, .06), (.082, .08), (.070, .55), (.056, 1.72), (.062, 1.73), (.062, 1.80), (.0375, 1.80), (.0375, 1.6), (0, 1.6)], 28); b30(g, (.10, .235, .02), .30); f.meta['muzzle'] = (2.06, 0, 0); return aufmalen(f, f.rumpf, -.35, 1.52, 'stern', .20)
def us_priest():
    """M7 Priest: 105-mm-Haubitze vorn rechts der Mitte im offenen Kampfraum, Kanzel mit .50er rechts vorn"""
    f, tc, w, hw, zk = _unterbau('us_priest'); k = f.rumpf; f.meta['open'] = True; ya = 1.29; zo = 1.94; zb = 1.12
    k.hull(spiegel([(2.34, .84, zk), (2.24, .84, zk + .08), (1.78, .84, 1.42), (1.40, .84, 1.42), (1.40, .84, zk)]), None, .010); k.box(-.92, 1.42, -.86, .86, zb - .02, zb + .03, shade(US, .8), .004)
    sch = lambda *p: k.sheet(*p, .016)
    # Frontschild mit Rohrschlitz, Seitenwände, Rückwand
    ys = .10; sch((1.66, -ya, zk + .05), (1.66, ys - .34, zk + .05), (1.28, ys - .32, zo), (1.28, -ya + .02, zo)); sch((1.66, ys + .34, zk + .05), (1.66, .62, zk + .05), (1.28, .62, zo), (1.28, ys + .32, zo)); v = k.frame((1.49, -.66, 1.62), Y, V(-.38, 0, .72)); v.n = norm(V(.72, 0, .38)); v.haft = True; v.luke(-.24, .24, -.14, .16, .02, 0); v.seh(0, .03, .20, .07, .03); v.haft = False
    for s in (-1, 1): sch((1.66 if s < 0 else 1.30, s * ya, zk + .05), (-1.02, s * ya, zk + .05), (-1.02, s * ya, 1.72), (1.40 if s < 0 else 1.30, s * ya, 1.72)); sch((1.40 if s < 0 else 1.30, s * ya, 1.72), (-.10, s * ya, 1.72), (-.10, s * (ya - .01), zo), (1.29, s * (ya - .01), zo)); S = quer(k.frame((.1, s * (ya + .008), 1.44), X * -s, Z), s); S.haft = True; S.bolts((-1.05, -.18), (1.1, -.18), 15, .012); S.bolts((-1.05, .22), (1.1, .22), 15, .012); S.haft = False; [k.box(x - .012, x + .012, min(s * (ya - .06), s * (ya - .01)), max(s * (ya - .06), s * (ya - .01)), zk + .06, 1.70, None, .002) for x in (-.6, .1, .8)]
    sch((-1.02, -ya, zk + .05), (-1.02, ya, zk + .05), (-1.02, ya, 1.72), (-1.02, -ya, 1.72))
    # Kanzel mit Drehring
    c = V(1.12, .92, 0); k.skin([[(c[0] + .41 * math.cos(q), c[1] + .41 * math.sin(q), z) for q in np.linspace(0, 2 * math.pi, 33)[:-1]] for z in (zk + .06, 2.14)], None, True, True, (False, False)); k.skin([[(c[0] + .385 * math.cos(q), c[1] + .385 * math.sin(q), z) for q in np.linspace(0, 2 * math.pi, 33)[:-1]] for z in (2.14, 1.30)], shade(US, .75), True, True, (False, False)); k.lathe((c[0], c[1], 2.13), Z, [(.38, 0), (.43, 0), (.43, .05), (.38, .05), (.38, 0)], 34); k.lathe((c[0], c[1], 1.32), Z, [(.38, 0), (0, 0)], 24, shade(US, .7))
    dachmg(k, (c[0] + .38, c[1], 2.36), 2.17)
    # Munition an der linken Wand, Motordeck wie beim M3
    [k.lathe((-.86 + .16 * i, -.72 - .17 * j, zb + .03), Z, [(.065, 0), (.065, .46), (.055, .48), (0, .48)], 12, (.075, .078, .042, 1)) for i in range(5) for j in range(3)]; k.box(-.90, -.30, .62, 1.22, zb + .03, zb + .42, shade(US, .9), .01)
    k.hull(spiegel([(-1.03, ya - .03, zk + .02), (-1.03, ya - .06, 1.66), (-1.34, ya - .08, 1.64), (-2.62, ya - .06, 1.42), (-2.62, ya - .04, zk + .10), (-2.50, ya - .04, zk + .02)]), None, .012); D = k.frame((-1.96, 0, 1.533), V(1, 0, .172), Y); D.n = norm(V(-.172, 0, 1)); D.haft = True; D.gitter(-.10, .46, -.50, .50, 8, .03); D.luke(-.56, -.14, -.50, .50, .016, 0); D.haft = False
    for s in (-1, 1): k.lampe((2.10, s * .72, 1.46), .085, None, .12); k.lathe((-2.80, s * .60, .92), Z, [(0, 0), (.09, .02), (.09, .16), (.13, .20), (.13, .36), (0, .36)], 18, DARK); k.box(-2.55, -1.50, min(s * .80, s * 1.18), max(s * .80, s * 1.18), 1.60, 1.80, (.085, .082, .046, .95), .05)
    f.meta['gun'] = (.98, ys, 1.72); g = f.rohr; g.box(-.95, -.55, -.15, .15, -.17, .13, STEEL, .02); g.box(-.75, 1.18, -.15, .15, -.30, -.10, None, .025); g.lathe((-.75, 0, .21), X, [(.085, 0), (.085, 1.50), (.07, 1.53), (0, 1.53)], 18); g.lathe((-.60, 0, 0), X, [(.13, 0), (.13, .55), (.105, .58), (.092, 1.40), (.080, 2.12), (.080, 2.16), (.0525, 2.16), (.0525, 1.9), (0, 1.9)], 28); [g.prism([(-.30, -.62), (.12, -.62), (.10, .05), (-.12, .08)], min(s * .17, s * .20), max(s * .17, s * .20), None, .006) for s in (-1, 1)]; g.hull([(x, y, z) for x, b in ((.36, .30), (.40, .30)) for y in (-b, b) for z in (-.34, .38)], None, .008); g.rod((-.40, -.28, -.10), (-.40, -.28, .10), .06, STEEL, 12)
    f.meta['muzzle'] = (1.56, 0, 0); f.meta['hatch'] = (-.50, -.40, 1.9); f.meta['seats'] = [(.92, -.60, 1.20), (-.75, .30, 1.15), (-.75, -.20, 1.15)]; f.meta['half'] = 2.9; return aufmalen(f, f.rumpf, -.35, 1.44, 'stern', .19)
# ---------------------------------------------------------------- Grossbritannien
def uk_grant():
    """M3 Grant: Wanne des Lee mit britischem Turm, Funk im Hecküberhang, keine MG-Kuppel"""
    f = umbenennen(U_._lee(), 'uk_grant'); t = ohne_turm(f); zd = 1.93; f.meta['turret'] = (.02, -.30, zd + .02); h = .62; t.lathe((0, 0, -.035), Z, [(.80, 0), (.80, .04), (0, .04)], 46)
    un = lambda s_, d=0: [((.76 if math.cos(a) > 0 else 1.10) * math.copysign(abs(math.cos(a)) ** .74, math.cos(a)) * s_ - .02 + d, .72 * math.copysign(abs(math.sin(a)) ** .72, math.sin(a)) * s_) for a in np.linspace(0, 2 * math.pi, 45)[:-1]]
    t.skin([[(x, y, z if x > -.70 else max(z, .13)) for x, y in un(s_)] for z, s_ in ((.01, .97), (.06, 1.0), (.38, .985), (h - .10, .91), (h - .03, .80), (h, .66))], None, True, True, (True, True), 60)
    t.lathe((-.16, -.18, h - .05), Z, [(.34, 0), (.34, .11), (.31, .14), (0, .145)], 32); T = t.frame((-.16, -.18, h + .095), X, Y); T.haft = True; T.luke(-.22, .22, -.23, -.01, .018); T.luke(-.22, .22, .01, .23, .018); T.haft = False; f.meta['hatch'] = (-.16, -.18, h + .10); t.lukenmass = (-.16, -.18, h + .108, .24, 'zwei'); [quer(t.frame((-.05, s * .685, .34), X * -s, V(0, -s * .10, 1)), s).seh(0, 0, .17, .11, .06) for s in (-1, 1)]; t.lathe((-.62, .30, h - .06), Z, [(.10, 0), (.10, .05), (.07, .07), (0, .075)], 16); t.rod((.30, -.44, h - .06), (.40, -.50, h + .06), .035, None, 9)
    g = f.rohr; f.meta['gun'] = (.64, .04, .32); g.hull([(x, y, z) for x, y, z in [(-.06, s * .28, z) for s in (-1, 1) for z in (-.20, .20)] + [(.10, s * .24, z) for s in (-1, 1) for z in (-.16, .16)]], None, .04); U_.rohr37(g, .08, 1.40); f.meta['muzzle'] = (1.48, 0, 0); t.antenne((-.86, .34, h - .14), 1.8); t.box(-1.36, -1.04, -.42, .42, .20, .50, None, .02); return f
def _sechspf(g, x0, L=2.0): rohr(g, L, .034, .052, .42, .078, True, x0=x0); return x0 + L
def uk_crusader3():
    """Crusader III: Sechspfünder in flacher Blende, kein Bugturm mehr"""
    f = F_.uk_crusader('uk_crusader3', False); f.rohr = g = Kit(f.paint); f.meta['gun'] = (.60, 0, .31); g.hull([(x, y, z) for x, b, a, c in ((-.10, .38, -.20, .21), (.12, .38, -.20, .21), (.20, .34, -.16, .16)) for y in (-b, b) for z in (a, c)], None, .02); m = _sechspf(g, .18, 1.98); g.lathe((.18, 0, 0), X, [(.105, 0), (.105, .07), (.08, .09)], 24); mg(g, (.18, .235, .02), .26); [g.bolt((.202, y, z), X, .016) for y in (-.28, .28) for z in (-.11, .11)]; f.meta['muzzle'] = (m, 0, 0); return f
def uk_churchill3():
    """Churchill III: grosser geschweisster Turm mit Sechspfünder"""
    f = umbenennen(P_.pl_uk_churchill(), 'uk_churchill3'); t = ohne_turm(f); f.meta['turret'] = (.62, 0, 1.61); h = .80; t.lathe((0, 0, -.02), Z, [(.88, 0), (.88, .04)], 44, DARK); pl = [(1.0, .74), (.88, .88), (-1.02, .90), (-1.22, .80)]; plan = pl + [(x, -y) for x, y in pl[::-1]]; t.hull([(x * a, y * a, z) for z, a in ((.03, .985), (.08, 1.0), (h - .02, .955), (h, .94)) for x, y in plan], None, .012)
    for x, y, rr in ((-.42, -.38, .32), (-.10, .42, .26)): t.lathe((x, y, h - .01), Z, [(rr, 0), (rr, .06), (rr * .92, .08), (0, .085)], 28); U = t.frame((x, y, h + .07), X, Y); U.luke(-rr * .72, rr * .72, -rr * .72, rr * .72, .02, 1)
    f.meta['hatch'] = (-.42, -.38, h + .07); t.box(.46, .58, -.44, -.32, h - .02, h + .08, None, .01); t.lathe((.40, .10, h - .01), Z, [(.13, 0), (.12, .04), (0, .06)], 20); t.box(-1.52, -1.18, -.64, .64, .14, .54, None, .03); t.antenne((-.92, .52, h - .02), 1.9)
    for s in (-1, 1): F = quer(t.frame((.20, s * .885, .42), X * -s, V(0, -s * .04, h)), s); F.haft = True; F.seh(s * -.30, .06, .20, .12, .05); [F.bolts((-s * .62, q), (s * 1.10, q), 9, .020) for q in (-.30, .30)]; F.haft = False
    f.meta['gun'] = (.94, 0, .40); g = f.rohr; g.box(-.04, .085, -.36, .36, -.24, .24, DARK, .02); g.hull([(x, y, z) for x, b, c in ((.03, .30, .20), (.13, .24, .16)) for y in (-b, b) for z in (-c, c)], None, .03); m = _sechspf(g, .10, 2.02); mg(g, (.10, .20, .02), .26); f.meta['muzzle'] = (m, 0, 0); return f
# ---------------------------------------------------------------- Italien
def it_semo47():
    """Semovente 47/32 auf Fahrgestell des L6: oben offener Kasten, 47-mm-Kanone links vorn"""
    def kasten_(f, k, tc, w):
        f.meta['open'] = True; zu, zo = 1.045, 1.70; B, b = .92, .80; xv, xh = 1.06, -.78; sch = lambda *p: k.sheet(*p, .018); gy = -.30
        o = lambda z: (z - zu) / (zo - zu); xf = lambda z: xv - .16 * o(z); ys = lambda z: B - (B - b) * o(z)
        # Front mit Ausschnitt für die Blende, Fahrerklappe rechts
        for y0, y1, z0, z1 in ((-1, gy - .24, zu, zo), (gy + .24, 1, zu, zo), (gy - .24, gy + .24, zu, 1.19), (gy - .24, gy + .24, 1.62, zo)): e = lambda y, z: -ys(z) if y == -1 else ys(z) if y == 1 else y; sch((xf(z0), e(y0, z0), z0), (xf(z0), e(y1, z0), z0), (xf(z1), e(y1, z1), z1), (xf(z1), e(y0, z1), z1))
        for s in (-1, 1): sch((xv, s * B, zu), (xh, s * B, zu), (xh + .08, s * b, zo - .02), (xv - .16, s * b, zo)); S = quer(k.frame((.10, s * (B + b) / 2 + s * .010, 1.37), X * -s, V(0, -s * (B - b), zo - zu)), s); S.haft = True; [S.bolts((-.80, v), (.80, v), 15, .012) for v in (-.26, .26)]; [S.bolts((u, -.22), (u, .22), 5, .012) for u in (-.36, .36)]; S.haft = False; I_.scheinwerfer(k, (1.10, s * .84, 1.24), .075, .18)
        sch((xh, -B, zu), (xh, B, zu), (xh + .08, b, zo - .02), (xh + .08, -b, zo - .02)); k.box(xh + .02, xv - .04, -B + .03, B - .03, zu - .03, zu + .01, shade(f.paint, .8), .003); F = k.frame((xf(1.42) + .010, .40, 1.42), Y, V(-.16, 0, zo - zu)); F.n = norm(V(zo - zu, 0, .16)); F.haft = True; F.box(-.24, .24, -.11, .12, 0, .028, None, .008); F.box(-.15, .15, -.014, .014, .028, .034, BLACK, 0); F.haft = False
        [k.rod((x, .82 * s, zo - .01), (x + .0, .82 * s, zo + .015), .012, None, 6) for x in (.3, -.3) for s in (-1, 1)]; k.box(-.70, -.20, .46, .80, zu + .01, zu + .34, shade(f.paint, .9), .01); k.antenne((-.66, -.80, zo - .02), 1.5)
        f.meta['gun'] = (.86, gy, 1.40); g = f.rohr; g.hull([(x, y, z) for x, b_, c in ((.0, .235, .205), (.10, .22, .195), (.16, .12, .12)) for y in (-b_, b_) for z in (-c, c)], None, .02); g.box(-.62, .02, -.075, .075, -.09, .07, STEEL, .015); g.lathe((.12, 0, 0), X, [(.070, 0), (.070, .10), (.050, .12), (.045, .50), (.036, .98), (.036, 1.02), (.0235, 1.02), (.0235, .9), (0, .9)], 22); f.meta['muzzle'] = (1.14, 0, 0); f.meta['hatch'] = (-.20, -.40, 1.62); f.meta['seats'] = [(.42, .40, 1.05)]; f.meta['half'] = 1.95
    return I_.it_l6('it_semo47', kasten_)
def it_semo90():
    """Semovente 90/53: verlängertes Fahrgestell M41, Motor in der Mitte, die lange 90-mm-Kanone am Heck hinter einem Schild"""
    f = I1.neu('it_semo90'); I_.m_lauf(f, [1.67, 1.34, .84, .51, -.33, -.66, -1.16, -1.49], (2.30, .68, .335), (-2.34, .54, .26), (1.55, .03, -1.52), .865); k = f.rumpf; hw = .755; tc = .925; w = .26; f.meta['open'] = True; q = Kit(f.paint); I_.m_bug(q, hw, -2.32, 1.12, 1.18, 1.15); k.merge(q, None, (.22, 0, 0)); I_.aus(k, [(-2.56, .52), (-2.30, .38), (-1.6, .36), (-1.6, 1.12), (-2.58, 1.12)], hw, 24)
    G = platte_f(k, (1.40, -hw, 1.15), (1.40, hw, 1.15), (2.29, 0, 1.035)); G.haft = True; [I_.klappe(G, s * .40 - .27, s * .40 + .27, .24, .74, .016, 'v') for s in (-1, 1)]; G.haft = False; I_.reihe(G, [(-.70, .08), (.70, .08)], .115)
    # niedriger Fahrerraum über die ganze Breite, dahinter das Motordeck
    zd = 1.42; k.hull(spiegel([(1.42, .90, 1.10), (1.20, .84, zd), (.10, .84, zd), (.0, .92, 1.10)]), None, .012); v = platte_f(k, (1.42, -.90, 1.10), (1.42, .90, 1.10), (1.20, 0, zd)); [v.seh(y, .20, .34, .12, .05) for y in (-.42, .42)]; I_.reihe(v, [(-.80, .05), (.80, .05)], .11); T = k.frame((.62, 0, zd), X, Y); T.haft = True; [T.luke(-.30, .34, s * .40 - .30, s * .40 + .30, .018, 0) for s in (-1, 1)]; T.haft = False
    k.hull(spiegel([(.06, .80, 1.10), (.04, .76, 1.36), (-.98, .76, 1.34), (-1.02, .80, 1.10)]), None, .012); E = k.frame((-.46, 0, 1.352), X, Y); E.haft = True; [E.gitter(-.40, .38, s * .38 - .30, s * .38 + .30, 12, .024) for s in (-1, 1)]; E.haft = False
    k.box(-2.56, -1.0, -.98, .98, 1.10, 1.135, None, .006); k.lathe((-1.62, 0, 1.13), Z, [(.52, 0), (.52, .05), (.46, .08), (0, .08)], 34); I_.kotfluegel_blech(k, [(-2.66, .84), (-2.54, .98), (-2.2, 1.08), (1.3, 1.11), (2.27, 1.12), (2.54, 1.06), (2.72, .94)], .745, tc + w / 2 + .05, f)
    for s in (-1, 1): I_.scheinwerfer(k, (1.44, s * .98, 1.38), .085, .20); I_.auspuff(k, -.90, .0, s * .92, 1.24, .08); k.box(2.34, 2.46, s * .50 - .05, s * .50 + .05, .60, .74, None, .010); k.box(-2.60, -2.48, s * .30 - .05, s * .30 + .05, .60, .74, None, .010); k.box(-2.45, -1.30, min(s * .97, s * 1.0), max(s * .97, s * 1.0), 1.12, 1.24, None, .004)
    k.antenne((.16, -.80, zd), 1.5); f.meta['hook'] = [-2.62, .66]
    f.meta['turret'] = (-1.62, 0, 1.20); t = f.turm; t.lathe((0, 0, 0), Z, [(.44, 0), (.44, .08), (.30, .16), (.27, .36), (0, .36)], 30); [t.prism([(-.32, .30), (.24, .30), (.20, .78), (-.14, .80)], min(s * .19, s * .23), max(s * .19, s * .23), None, .012) for s in (-1, 1)]
    # Schild: Stirn und schräge Seiten
    sch = lambda *p: t.sheet(*p, .014); zu, zo = .24, 1.30
    for s in (-1, 1): sch((.86, s * .22, zu), (.86, s * .60, zu), (.52, s * .52, zo), (.52, s * .20, zo)); sch((.86, s * .60, zu), (.10, s * .98, zu), (-.02, s * .80, zo - .10), (.52, s * .52, zo)); t.rod((.20, s * .22, .55), (.72, s * .40, .62), .020, None, 8); t.lathe((-.10, s * .24, .50), Y * s, [(.17, 0), (.185, .012), (.17, .024), (.158, .012), (.17, 0)], 22, STEEL)
    sch((.60, -.22, 1.06), (.60, .22, 1.06), (.52, .20, zo), (.52, -.20, zo)); f.meta['gun'] = (0, 0, .72); f.meta['muzzle'] = (I1.breda90(f.rohr), 0, 0); f.meta['hatch'] = (-.50, -.52, 1.0); f.meta['seats'] = []; f.meta['half'] = 2.75; return f
# ---------------------------------------------------------------- Leih-Pacht: dieselben Panzer in anderem Anstrich, ohne amerikanische Sterne
def _lack(fn, farbe, modul=U_):
    alt = modul.US; modul.US = farbe
    try: f = fn()
    finally: modul.US = alt
    f.meta['paint'] = [round(c, 4) for c in farbe[:3]]; return f
def su_val():
    from vorlagen43 import uk_val
    return umbenennen(uk_val('su_val', False), 'su_val')
def su_stuart(): return umbenennen(_lack(lambda: U_._leicht('su_stuart', 'm3'), SU), 'su_stuart')
def su_lee(): return umbenennen(_lack(U_._lee, SU), 'su_lee')
def uk_stuart(): return umbenennen(_lack(lambda: U_._leicht('uk_stuart', 'm3'), F_.UKB), 'uk_stuart')
def uk_sherman():
    global aufmalen; alt = aufmalen; aufmalen = lambda f, *a, **k: f
    try: return umbenennen(_lack(us_sherman, F_.UKB), 'uk_sherman')
    finally: aufmalen = alt
def uk_priest():
    global aufmalen; alt = aufmalen; aufmalen = lambda f, *a, **k: f
    try: return umbenennen(_lack(us_priest, F_.UKB), 'uk_priest')
    finally: aufmalen = alt
ALLE = [uk_priest, su_val, su_stuart, su_lee, uk_stuart, uk_sherman, de_pz3l, de_pz4f2, de_stug3f, de_marder3, de_tiger, su_t34m42, su_kw1s, su_t70, us_sherman, us_priest, uk_grant, uk_crusader3, uk_churchill3, it_semo47, it_semo90]
if __name__ == '__main__': main(ALLE, '/tmp/neu42.jpg')
