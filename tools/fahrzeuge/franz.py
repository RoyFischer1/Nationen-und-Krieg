"""Char B1 bis und SOMUA S35 nach Fotos (Bovington, zeitgenössisches Bild, Modell): Gusstürme APX 4 und APX 1 CE, umlaufende Kette mit gewölbten Gliedern, Gusswanne mit Federschutz"""
from fremd import *
from matilda import _rund, _schnitt, _streifen
import cv2
FRN = (0.098, 0.110, 0.055, 1)
def turm(f, pos, q=1.0, h=.62, lang=1.20, r=.032, offen=False):
    """APX-Gussturm: vorn die kantige Rohrwiege, links davon die MG-Kugel, geneigte Wände, runde Kuppel mit Sehkästen, Tür im Heck"""
    t = f.turm; f.meta['turret'] = pos; U = f.paint; pl_ = _rund([(.62, .27), (.40, .57), (-.30, .62), (-.66, .47), (-.80, .20), (-.80, -.20), (-.66, -.47), (-.30, -.62), (.40, -.57), (.62, -.27)], .22, 6); pl_ = [(x * q, y * q) for x, y in pl_]
    t.lathe((0, 0, -.05), Z, [(.60 * q, 0), (.60 * q, .07)], 48, DARK)
    # Wände: unten ein kurzer senkrechter Fuss, dann nach innen geneigt, Dachkante gerundet
    t.skin([[(-.06 + (x + .06) * a, y * b, z) for x, y in pl_] for z, a, b in ((.0, .965, .965), (.035, 1.0, 1.0), (.10, .995, .995), (h * .45, .915, .885), (h * .80, .825, .765), (h * .90, .780, .710), (h * .965, .71, .63), (h, .57, .50))], None, True, True, (True, True), sharp=36)
    # Kuppel, leicht nach links versetzt
    cx, cy, cr = -.12, -.03, .265; t.skin([[(cx + cr * a * math.cos(w) * (1.06 if abs(math.sin(w)) < .8 else 1), cy + cr * a * math.sin(w), h - .03 + z) for w in np.linspace(0, 6.2832, 25)[:-1]] for z, a in (((0, 1.10), (.045, 1.08), (.055, 1.0), (.155, .97), (.180, .95), (.190, .90)) if offen else ((0, 1.10), (.045, 1.08), (.055, 1.0), (.165, .93), (.215, .80), (.245, .56), (.255, .25)))], None, True, True, (True, True), sharp=40)
    for w, b in ((0, .11), (2.05, .085), (-2.05, .085)): c, s = math.cos(w), math.sin(w); K = t.frame((cx + c * cr * .97, cy + s * cr * .97, h + .075), (-s, c, 0), V(-c * .25, -s * .25, 1)); K.n = norm(V(c, s, .25)); K.box(-b, b, -.045, .045, -.03, .045, None, .010); K.box(-b * .72, b * .72, -.008, .008, .040, .047, DARK, 0)
    # Seiten: Tür links hinten, Sehklappen, Hebeösen, Gussnaht
    for s in (-1, 1):
        S = quer(t.frame((-.26 * q, s * .595 * q, h * .42), X * -s, V(0, -s * .16, .5)), s); S.haft = True
        if s < 0: S.rahmen(-.17, .17, -.15, .17, .014, .010); S.box(-.155, .155, -.135, .155, 0, .012, None, .004)
        S.seh(0, .05, .17, .085, .032); S.haft = False; G = quer(t.frame((.16 * q, s * .600 * q, h * .46), norm(V(-s * .97, .10, 0)), V(0, -s * .16, .5)), s); G.haft = True; G.seh(0, 0, .15, .075, .030); G.haft = False
        for x, z in ((.30, .10), (-.46, .10)): t.tube([(x - .03, s * .60 * q, z), (x - .03, s * .645 * q, z + .02), (x + .03, s * .645 * q, z + .02), (x + .03, s * .60 * q, z)], .010, STEEL, 6)
    hx = -.80 * q + .035; f.meta['luke'] = [round(hx - .01, 3), 0, .13, .255, 'heck']; f.meta['hatch'] = (hx + .15, 0, .42); H = t.frame((hx + .005, 0, .28), -Y, V(.10, 0, .5)); H.n = norm(V(-1, 0, .20)); H.haft = True; H.rahmen(-.275, .275, -.17, .19, .018, .010); H.haft = False
    if offen:  # Kuppel mit zwei seitlichen Klappdeckeln: der Kommandant steht darin
        H.haft = True; H.luke(-.24, .24, -.14, .16, .014, 0); H.haft = False; zk = h - .03 + .190; t.lathe((cx, cy, zk - .012), Z, [(cr * .95, 0), (cr * .95, .018), (cr * .84, .018), (cr * .84, .002)], 30); [t.box(cx - .06, cx + .06, cy + s * cr * .97 - .02, cy + s * cr * .97 + .02, zk - .05, zk + .012, None, .005) for s in (-1, 1)]; f.meta['luke'] = [cx, cy, round(zk + .004, 3), .215, 'zwei']; f.meta['hatch'] = (cx, cy, zk + .02)
    # Rohrwiege: Kasten mit gerundeter Oberkante und vier Schrauben; daneben die MG-Blende als halbe Kugel
    g = f.rohr; f.meta['gun'] = (.56 * q, .06, h * .47); g.prism([(-.10, -.17), (.20, -.17), (.255, -.10), (.265, .06), (.225, .155), (.12, .205), (-.10, .215)], -.165, .165, None, .022); [g.lathe((.262, y, z), X, [(.017, 0), (.017, .010), (0, .013)], 8, DARK) for y in (-.105, .105) for z in (-.095, .035)]
    g.lathe((.25, 0, -.015), X, [(.095, 0), (.095, .025), (.072, .040), (.070, .10), (.052, .12), (.047, .125), (r * 1.18, lang * .72), (r, lang * .74), (r, lang - .075), (r * 1.28, lang - .07), (r * 1.28, lang), (r * .68, lang), (r * .68, lang - .10), (0, lang - .10)], 22)
    g.skin([[(-.06 + .22 * math.cos(w) ** .8 * b if math.cos(w) > 0 else -.06, -.30 + .125 * a, .165 * math.sin(w) * b) for w in np.linspace(-1.57, 1.57, 13)] for a, b in ((-1.0, .62), (-.92, .84), (-.6, .97), (0, 1), (.7, .98), (1.0, .95))], None, False, True, (True, True)); g.lathe((.145, -.31, .05), X, [(.030, 0), (.030, .02), (.018, .022), (0, .012)], 12, DARK); mg(g, (.11, -.30, -.04), .28, .020); f.meta['muzzle'] = (.25 + lang, 0, -.015); return h
def gewoelbt(step, w):
    """Glied des Char B1: Platte mit breitem, halbrundem Greiferwulst, Enden abgeschrägt"""
    k = Kit(TRACK); h = w / 2; s = step; k.box(-s * .49, s * .49, -h, h, -.008, .014, TRACK, 0)
    k.skin([[(-s * .36 * math.cos(a), y, -.006 - .046 * math.sin(a) * e) for a in np.linspace(0, math.pi, 9)] for y, e in ((-h, .25), (-h * .90, .85), (-h * .78, 1), (h * .78, 1), (h * .90, .85), (h, .25))], TRACK, False, True, (True, True)); k.box(s * .42, s * .56, -h * .96, h * .96, -.012, .012, STEEL, 0)
    for y in (-.09, .09): k.hull([(x * s * p, y + d, z) for x in (-1, 1) for p, z in ((.30, .012), (.12, .060)) for d in (-.012, .012)], TRACK)
    return k
def fr_b1():
    f = Fahrzeug('fr_b1', FRN); U = f.paint; f.meta['paint'] = [round(c, 4) for c in U[:3]]; tc = 1.02; w = .48; r = .135; f.meta['tracked'] = True
    # Kettenweg: vorn hoch geführt, oben ein langer Bogen über die ganze Wanne, hinten das Triebrad
    wx = [1.72 - i * .255 for i in range(15)]; ks = [(2.56, 1.02, .50), (-2.66, .90, .47), (2.36, .70, .47), (2.10, .46, .38), (-2.40, .62, .42), (-2.10, .42, .34), (1.90, 1.50, .08), (1.05, 1.63, .08), (.10, 1.655, .08), (-.9, 1.60, .08), (-1.8, 1.47, .08)] + [(x, r + .05, r + .03) for x in wx]; loop = umlauf(ks, 0)
    f.raeder(laufrolle(r, w * .6, U, False, .99, 'scheibe', 6), wx, r + .05, tc, r); f.raeder(leitrad(.46, w * .62, U, 'scheibe'), [2.56], 1.02, tc, .46); f.raeder(triebrad(.43, w * .74, U, 17, 'scheibe'), [-2.66], .90, tc, .43); f.kette(loop, tc, w, .20, 'platte'); f.link = gewoelbt(f.link_teilung if hasattr(f, 'link_teilung') else np.linalg.norm(np.diff(np.vstack([loop, loop[:1]]), axis=0), axis=1).sum() / f.nlink, w)
    k = f.rumpf; ya = tc + w / 2 + .03; yi = tc - w / 2 - .035
    # Seitenplatte zwischen den Kettensträngen: vorn abgeschrägt, unten waagrecht, hinten hochgezogen
    sp = [(2.36, .90), (2.14, 1.30), (1.62, 1.50), (.9, 1.60), (-.2, 1.625), (-1.2, 1.56), (-1.98, 1.40), (-2.16, 1.18), (-2.18, .70), (-1.96, .235), (1.80, .235), (2.26, .58)]
    for s in (-1, 1):
        k.prism(sp, min(s * (ya - .055), s * ya), max(s * (ya - .055), s * ya), None, .008); k.prism([(x * .97, .90 + (z - .90) * .94) for x, z in sp], min(s * yi, s * (ya - .05)), max(s * yi, s * (ya - .05)), DARK, 0)
        S = quer(k.frame((0, s * ya, 0), X * -s, Z), s); m = -s
        def B(a, b, n, S=S, m=m): S.bolts((m * a[0], a[1]), (m * b[0], b[1]), n, .0145)
        # Nietreihen dem Umriss entlang und an den Plattenstössen
        rand = [(x * .965, .90 + (z - .90) * .90) for x, z in sp]
        for a, b in zip(rand, rand[1:] + rand[:1]): B(a, b, max(3, int(math.hypot(a[0] - b[0], a[1] - b[1]) / .105)))
        for x in (1.46, .62, -.30, -1.22): S.box(m * x - .030, m * x + .030, .34, 1.45, 0, .010, None, .003); B((x - .055, .40), (x - .055, 1.40), 11); B((x + .055, .40), (x + .055, 1.40), 11)
        B((-1.85, .52), (1.70, .52), 32)
        # Schlammklappen in Rahmen, Zurröse vorn, kleiner Kasten
        for x, z in ((1.02, .42), (.16, .42), (-.76, .42), (-1.66, .42), (-1.66, 1.02)): S.rahmen(m * x - .13, m * x + .13, z - .055, z + .055, .016, .012); S.box(m * x - .11, m * x + .11, z - .035, z + .035, 0, .010, None, .003); S.box(m * x - .03, m * x + .03, z + .035, z + .055, .008, .022, STEEL, .002)
        S.box(m * 1.80 - .10, m * 1.80 + .10, .86, .93, 0, .016, None, .02); S.rahmen(m * 1.16 - .055, m * 1.16 + .055, .84, 1.10, .014, .03); S.box(m * 1.16 - .04, m * 1.16 + .04, .86, 1.08, 0, .02, DARK, 0); S.rahmen(m * 1.42 - .08, m * 1.42 + .08, .98, 1.13, .016, .016); S.box(m * 1.42 - .065, m * 1.42 + .065, 1.0, 1.11, 0, .004, BLACK, 0)
        if s < 0:
            # grosses Luftgitter links: waagrechte Lamellen
            S.rahmen(m * -.76 - .37, m * -.76 + .37, .66, 1.34, .030, .018); S.box(m * -.76 - .34, m * -.76 + .34, .69, 1.31, 0, .004, BLACK, 0)
            for i in range(13): z = .705 + i * .0475; k.hull([S.at(m * -.76 + u, z + v, h) for u in (-.34, .34) for v, h in ((0, .004), (.036, .026), (.044, .020), (.006, .0))], None, 0)
        else:
            # Einstiegstür rechts mit Scharnieren und Griff
            S.box(m * -.02 - .33, m * -.02 + .33, .70, 1.33, 0, .022, None, .008); S.rahmen(m * -.02 - .36, m * -.02 + .36, .67, 1.36, .022, .010); [S.box(m * .30 - .05, m * .30 + .05, z - .035, z + .035, .015, .045, None, .006) for z in (.82, 1.20)]; S.box(m * -.22 - .05, m * -.22 + .05, 1.0, 1.02, .02, .05, STEEL, .003); [S.box(m * x - .012, m * x + .012, .62, 1.40, 0, .010, None, .003) for x in (-.52, -.66, -.80, -.94, -1.08)]
        # Kotflügel: breites gebogenes Blech über dem oberen Kettenstrang, beginnt neben dem Turm und endet hinten frei
        fl = [(1.42, 1.735), (1.10, 1.775), (.5, 1.815), (-.2, 1.822), (-1.0, 1.785), (-1.8, 1.675), (-2.45, 1.50), (-2.98, 1.30)]
        for (xa, za), (xb, zb) in zip(fl, fl[1:]):
            k.sheet((xa, s * (yi - .02), za), (xb, s * (yi - .02), zb), (xb, s * (ya + .05), zb - .02), (xa, s * (ya + .05), za - .02), .014); k.sheet((xa, s * (ya + .05), za - .02), (xb, s * (ya + .05), zb - .02), (xb, s * (ya + .05), zb - .055), (xa, s * (ya + .05), za - .055), .010)
        k.sheet((1.42, s * (yi - .02), 1.735), (1.42, s * (ya + .05), 1.715), (1.62, s * (ya + .02), 1.64), (1.66, s * (yi - .02), 1.65), .014)
    # Wannenkörper: Bugplatte zwischen den Kettenhörnern, Oberwanne, abfallendes Heck
    prof = [(-2.86, .66), (-2.42, .40), (1.90, .38), (2.42, .52), (2.66, .74), (2.62, .90), (1.66, 1.66), (1.42, 1.80), (-.72, 1.815), (-1.30, 1.79), (-2.55, 1.52), (-2.98, 1.14)]; k.prism(prof, -yi, yi, None, .012)
    # Oberwanne über den Kettenkästen, seitlich abgeschrägt
    k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((1.50, .80, 1.70), (1.20, .72, 1.83), (-.70, .72, 1.84), (-1.25, .72, 1.81), (-1.60, .80, 1.66), (1.50, .60, 1.70), (-1.60, .60, 1.66))], None, .012); G = k.frame((2.14, 0, 1.28), Y, V(-.785, 0, .62)); G.n = norm(V(.62, 0, .785)); G.haft = True
    G.bolts((-yi + .06, -.50), (yi - .06, -.50), 17, .016); G.bolts((-yi + .06, .44), (yi - .06, .44), 17, .016); [G.bolts((s * (yi - .06), -.44), (s * (yi - .06), .40), 9, .016) for s in (-1, 1)]; G.box(-.02, .02, -.50, .46, 0, .010, None, .003); G.bolts((-.07, -.44), (-.07, .40), 9, .015); G.haft = False
    N = k.frame((2.40, 0, .52), Y, V(.24, 0, .22)); N.n = norm(V(.22, 0, -.24)); N.bolts((-yi + .06, -.10), (yi - .06, -.10), 15, .016); k.box(2.52, 2.78, -.055, .055, .60, .70, None, .015); k.lathe((2.76, 0, .56), Z, [(.075, 0), (.075, .18), (.055, .19), (0, .19)], 18); [schaekel(k, 2.70, y, .70, .055) for y in (-.50, .50)]
    # Fahrerhaus links: vorstehender Kasten mit Sehklappe
    k.hull([(x, y, z) for x, z in ((1.98, 1.36), (1.92, 1.62), (1.84, 1.84), (1.70, 1.93), (1.06, 1.93), (1.06, 1.72)) for y in (-.62, -.10)], None, .022); F = k.frame((1.905, -.36, 1.72), Y, V(-.10, 0, .30)); F.n = norm(V(.30, 0, .10)); F.haft = True; F.seh(0, -.02, .30, .19, .075); F.haft = False; F.bolts((-.22, .125), (.22, .125), 5, .014); F.bolts((-.22, -.20), (.22, -.20), 5, .014)
    for y, a in ((-.62, -1), (-.10, 1)): Q = quer(k.frame((1.60, y, 1.78), X * -a, Z), a); Q.seh(0, .0, .20, .09, .035); Q.bolts((-.25, -.12), (.25, -.12), 5, .013)
    # Haubitze 7,5 cm rechts: Kugelblende, kurzes dickes Rohr mit Wiege
    k.lathe((1.96, .36, 1.28), V(.80, 0, .30), [(.33, 0), (.33, .10), (.30, .17), (.24, .24), (.16, .275)], 32); H = Kit(U); H.lathe((0, 0, 0), X, [(.150, 0), (.150, .20), (.128, .22), (.118, .40), (.080, .42), (.078, .72), (.092, .73), (.092, .84), (.050, .84), (.050, .60), (0, .60)], 26); H.box(.04, .36, -.055, .055, -.165, -.10, None, .012); k.merge(H, None, (2.14, .36, 1.34))
    for i in range(8): a = i * math.pi / 4; k.bolt(V(2.045, .36, 1.312) + V(-math.sin(a) * .35, 0, math.cos(a) * .937) * .285 + Y * math.sin(a + 0) * 0 + Y * (math.cos(a + math.pi / 2) * .285), V(.80, 0, .30), .016)
    k.lampe((2.10, -.68, 1.42), .075, None, .10, False)
    # Heckdeck: Lüfterlamellen, Klappen, zwei lange Auspufftöpfe zum Heck, Antennentopf, Reling
    D = k.frame((-1.92, 0, 1.655), V(1, 0, .216), Y); D.n = norm(V(-.216, 0, 1)); D.haft = True; D.gitter(-.48, .12, -.46, -.05, 11, .032); D.gitter(-.48, .12, .05, .46, 11, .032); D.luke(.18, .58, -.44, -.02, .02); D.luke(.18, .58, .02, .44, .02); D.haft = False
    for s in (-1, 1):
        k.skin([[(x, s * .60 + .085 * math.cos(a) * e, z + .085 * math.sin(a) * e) for a in np.linspace(0, 6.2832, 17)[:-1]] for x, z, e in ((-1.10, 1.90, .4), (-1.16, 1.90, .95), (-1.30, 1.895, 1), (-2.30, 1.70, 1), (-2.90, 1.50, 1), (-3.02, 1.42, .9), (-3.05, 1.40, .5))], RUST if False else shade(U, .62), True, True, (True, True)); [k.skin([[(x + d, s * .60 + .094 * math.cos(a), z - d * .2 + .094 * math.sin(a)) for a in np.linspace(0, 6.2832, 17)[:-1]] for d in (-.02, .02)], STEEL, True, True, (True, True)) for x, z in ((-1.55, 1.845), (-2.55, 1.625))]
        k.tube([(-.92, s * .74, 1.80), (-.92, s * .74, 1.97), (-1.25, s * .74, 1.97), (-1.25, s * .74, 1.78)], .014, STEEL, 7)
    k.lathe((-1.34, .40, 1.78), Z, [(.085, 0), (.085, .14), (.06, .15), (.055, .19), (.066, .20), (.055, .22), (.066, .24), (.04, .26), (0, .27)], 18); k.rod((-1.34, .40, 2.02), (-1.34, .40, 3.30), .008, DARK, 6, r2=.004)
    R = k.frame((-2.93, 0, .92), Y, V(-.12, 0, .48)); R.n = norm(V(-.48, 0, -.10)); R.haft = True; R.bolts((-.62, .18), (.62, .18), 13, .015); R.box(-.30, .30, -.10, .10, 0, .018, None, .006); R.haft = False
    for s in (-1, 1): schaekel(k, -2.86, s * .50, .72, -.055)
    f.meta['hook'] = [-3.05, .72]; turm(f, (.42, 0, 1.86), 1.02, .62, 1.12, .031); f.meta['radbasis'] = 1; return f
def fr_s35():
    f = Fahrzeug('fr_s35', FRN); U = f.paint; f.meta['paint'] = [round(c, 4) for c in U[:3]]; tc = .88; w = .36; r = .150; wx = [1.60 - i * .375 for i in range(9)]
    lauf(f, tc, w, [(wx, r, 'scheibe', .82)], (-2.20, .66, .34), (2.12, .60, .29), (.98, -.78), .965, .105, .10, 'zahn', 21, 'scheibe', 'speichen', zug=.012); k = f.rumpf; ya = tc + w / 2 + .03
    # Federschutz: zwei Doppelpaare gewölbter Klappen, dazwischen sieht man die Stützrollen; darunter der Rollenträger
    for s in (-1, 1):
        for x0, x1 in ((1.86, 1.06), (1.045, .36), (.06, -.62), (-.635, -1.26), (-1.60, -1.98)):
            pts = [(ya - .15, .88), (ya - .065, .875), (ya - .018, .845), (ya, .79), (ya, .44)]; f.fest.skin([[(x, s * y, z) for y, z in pts] + [(x, s * (y - .020), z - .012) for y, z in pts[::-1]] for x in ((x1, x0) if s > 0 else (x0, x1))], None, True, True, (True, True), 30)
            m = (x0 + x1) / 2; [f.fest.bolt((x, s * ya, .50), Y * s, .015) for x in np.linspace(x1 + .06, x0 - .06, 4)]; f.fest.box(m - .05, m + .05, s * ya - .012, s * ya + .012, .80, .83, None, .003)
        f.fest.prism([(1.98, .60), (1.90, .74), (1.62, .60), (-1.80, .60), (-1.95, .44), (-1.72, .30)] + [(wx[i] + d, .30 if d else .255) for i in range(8, -1, -1) for d in (-.10, 0, .10)] + [(1.76, .34)], min(s * (ya - .035), s * (ya - .06)), max(s * (ya - .035), s * (ya - .06)), None, .004); f.fest.bolts((-1.6, s * (ya - .03), .38), (1.6, s * (ya - .03), .38), 18, Y * s, .013)
        f.fest.box(-1.8, 1.8, min(s * (tc - .26), s * (tc - .20)), max(s * (tc - .26), s * (tc - .20)), .35, .85, DARK, 0)
    # Gusswanne: Unterteil mit runder Nase, darüber die nach innen geneigte Oberwanne
    guss(k, [(-2.42, .62), (-2.05, .40), (1.70, .38), (2.16, .46), (2.42, .62), (2.50, .82), (2.44, 1.00), (2.20, 1.10), (-2.42, 1.10), (-2.52, .86)], .60, .78, .10, (.84, .95, .99))
    rn = [(1.0, 2.30, -2.36), ]; ob = []
    for z, xv, xh, b in ((.98, 2.40, -2.44, .985), (1.06, 2.36, -2.42, .985), (1.14, 2.14, -2.36, .955), (1.205, 1.86, -2.31, .930), (1.25, 1.775, -2.27, .912), (1.46, 1.64, -2.06, .805), (1.535, 1.56, -1.96, .745), (1.575, 1.42, -1.86, .68), (1.585, 1.20, -1.70, .55)):
        ob.append([(x, y, z) for x, y in _rund([(xv, b * .52), (xv - .42, b), (xh + .10, b), (xh, b * .86), (xh, -b * .86), (xh + .10, -b), (xv - .42, -b), (xv, -b * .52)], .26, 6)])
    k.skin(ob, None, True, True, (True, True), sharp=40)
    # Fahrerstand: ebene Stirn mit drei Sehklappen
    for y, a in ((-.34, 0), (.30, 0)): v = k.frame((1.712, y, 1.365), Y, V(-.135, 0, .21)); v.n = norm(V(.21, 0, .135)); v.v = norm(V(-.135, 0, .21)); v.haft = True; v.seh(0, 0, .30, .16, .055); v.haft = False
    for s in (-1, 1): v = k.frame((1.545, s * .73, 1.36), norm(V(-s * .75, .66, 0)), V(-.18, -s * .22, .5)); v.n = norm(V(.62, s * .70, .36)); v.haft = True; v.seh(0, 0, .24, .15, .05); v.haft = False
    # Naht der Gussteile mit versenkten Schrauben am unteren Rand
    for s in (-1, 1):
        for x in np.linspace(-2.05, 1.55, 11): k.hull([(x + d, s * y, z) for d, y, z in ((-.05, .985, 1.02), (.05, .985, 1.02), (-.05, 1.0, 1.045), (.05, 1.0, 1.045), (-.012, .955, 1.13), (.012, .955, 1.13))], shade(U, .8), 0); k.bolt((x, s * .99, 1.05), V(0, s, .5), .018)
        S = quer(k.frame((0, s * .90, 1.27), X * -s, V(0, -s * .24, .50)), s); S.haft = True; m = -s
        if s < 0: S.box(m * .72 - .25, m * .72 + .25, -.16, .19, 0, .018, None, .02); S.rahmen(m * .72 - .27, m * .72 + .27, -.18, .21, .014, .010); S.box(m * .72 - .10, m * .72 + .10, .02, .035, .02, .045, STEEL, .003); [S.box(m * .98 - .03, m * .98 + .03, z - .03, z + .03, .01, .04, None, .005) for z in (-.09, .12)]
        for x in (-.42, -1.18) if s < 0 else (.40, -.42, -1.18): S.box(m * x - .20, m * x + .20, -.10, .17, 0, .016, None, .015); [S.box(m * x + d - .02, m * x + d + .02, -.06, -.02, .015, .035, STEEL, .003) for d in (-.13, .13)]; S.bolts((m * x - .17, .14), (m * x + .17, .14), 3, .012)
        S.haft = False
    for y in np.linspace(-.44, .44, 5): k.hull([(x, y + d, z) for d, x, z in ((-.045, 2.37, 1.03), (.045, 2.37, 1.03), (-.045, 2.34, 1.06), (.045, 2.34, 1.06), (0, 2.20, 1.15))], shade(U, .8), 0); k.bolt((2.385, y, 1.04), V(1, 0, .4), .018)
    k.box(2.10, 2.25, -.12, .12, 1.115, 1.150, None, .010); [schaekel(k, 2.46, y, .66, .05) for y in (-.40, .40)]
    kotfluegel(k, [(-2.66, .70), (-2.56, .92), (-2.34, 1.055), (1.96, 1.065), (2.30, 1.00), (2.52, .82)], .66, tc + w / 2 + .055, loop=f.loop)
    # vorn rechts grosser vergitterter Scheinwerfer und Antennentopf, links zwei kleine Leuchten
    k.lathe((2.10, .90, 1.24), X, [(.02, 0), (.10, .02), (.115, .08), (.115, .20), (.10, .205)], 26); k.lathe((2.10, .90, 1.24), X, [(.10, .19), (.05, .215), (0, .22)], 20, (.30, .30, .27, .5)); [k.rod((2.318, .90 + d, 1.24 - .09), (2.318, .90 + d, 1.24 + .09), .005, DARK, 5) for d in (-.05, 0, .05)]; k.box(2.12, 2.26, .86, .94, 1.06, 1.14, None, .01)
    k.lathe((1.80, .92, 1.10), Z, [(.07, 0), (.07, .10), (.05, .11), (.045, .15), (.058, .16), (.045, .18), (.058, .20), (.03, .23), (0, .24)], 16); k.lampe((2.12, -.98, 1.12), .06, None, .08, False); k.lathe((2.02, -.78, 1.15), X, [(.05, 0), (.055, .02), (.055, .13), (.045, .135), (0, .12)], 16)
    # Motordeck: aufgesetzter Lamellenkasten, Klappen, Auspuff quer am Heck
    k.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((-.86, .58, 1.55), (-.90, .56, 1.69), (-1.92, .54, 1.60), (-2.02, .56, 1.45), (-2.02, .56, 1.40), (-.86, .58, 1.45))], None, .014); D = k.frame((-1.41, 0, 1.650), V(1, 0, .088), Y); D.n = norm(V(-.088, 0, 1)); D.haft = True; D.gitter(-.42, .42, -.50, -.03, 13, .034); D.gitter(-.42, .42, .03, .50, 13, .034); D.haft = False; D2 = k.frame((-.62, 0, 1.585), X, Y); D2.luke(-.18, .14, -.40, -.02, .018); D2.luke(-.18, .14, .02, .40, .018)
    k.topf((-2.14, .52, 1.52), (-2.14, -.34, 1.52), .085); k.rod((-2.14, -.34, 1.52), (-2.16, -.60, 1.50), .042, RUST, 12); k.rod((-1.95, .50, 1.44), (-2.14, .55, 1.52), .040, RUST, 10); werk(k, .99, 1.10, -.9, .9); kasten(k, .55, 1.12, .80, 1.02, 1.12, 1.27)
    k.antenne((-1.0, -.62, 1.50), 1.9); R = k.frame((-2.43, 0, .92), Y, V(0, 0, 1)); R.n = V(-1, 0, 0); R.box(-.34, .34, -.14, .12, -.02, .025, None, .015); R.bolts((-.30, .09), (.30, .09), 6, .014); [schaekel(k, -2.42, y, .62, -.05) for y in (-.44, .44)]; f.meta['hook'] = [-2.62, .62]
    turm(f, (.30, 0, 1.63), 1.0, .64, 1.02, .031, True); return f
if __name__ == '__main__':
    import sys
    for fn, bild in ((fr_b1, '800d9d94'), (fr_s35, 'befdde3b')):
        if len(sys.argv) > 1 and fn.__name__ not in sys.argv: continue
        f = fn(); f.verschatten(); print(f.id, f.schreiben(neun.ORT), f.meta.get('half'), f.meta.get('muzzle')); ims = [f.bild(None, yaw=y, pitch=p, dist=d, W=960, H=640, fov=30) for y, p, d in ((-.62, .14, 9.6), (.62, .35, 9.6), (2.5, .35, 9.6), (-1.57, .05, 10.5), (-3.9, .3, 9.6))]
        import glob; q = cv2.imread(glob.glob('/mnt/user-data/uploads/%s*' % bild)[0]); q = cv2.resize(q, (960, 640), interpolation=cv2.INTER_AREA); cv2.imwrite('/tmp/%s.jpg' % f.id, np.concatenate([np.concatenate([q, *ims[:2]], 1), np.concatenate(ims[2:], 1)], 0))
