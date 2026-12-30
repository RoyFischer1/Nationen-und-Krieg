"""Tiger Ausf. E, frühe Serie (Herbst 1942). x vorn, y rechts, z oben, Meter. Wanne 6,32 × 3,56 m, Laufrollen 80 cm, Rohrhöhe 2,20 m.
Merkmale dieser Serie: gummibereifte Schachtelrollen, Trommelkuppel, Pistolenklappen beidseits, Nebelbecher am Turm, Feifel-Luftfilter am Heck, senkrechte Auspufftöpfe"""
from teile import *
from de_rad import spiegel
from pl import quer
NAHT = shade(DE, .80); RUSS = (.030, .024, .020, 1); SCHL = (.034, .033, .030, 1)
def naht(k, *p, r=.0075): k.tube([V(*q) for q in p], r, NAHT, 5)
def loch(k, p, ax, r, t=.012, col=BLACK): k.lathe(p, ax, [(r * 1.18, 0), (r * 1.18, t * .35), (r, t * .4), (r, t * .1), (0, t * .1)], 14); k.lathe(V(*p) + norm(V(*ax)) * t * .12, ax, [(r * .98, 0), (0, .0005)], 12, col)
def rolle(r, w, p, fein=True):
    """Laufrolle: Vollgummireifen, gewölbte Stahlscheibe mit Bolzenkranz, Nabe mit Deckel"""
    k = Kit(p); h = w / 2; ri = r * .835
    if not fein: return k.lathe((0, 0, 0), Y, [(ri, -h * .92), (r * .97, -h), (r, -h * .6), (r, h * .6), (r * .97, h), (ri, h * .92)], 24, RUBBER).lathe((0, 0, 0), Y, [(ri, -h * .9), (ri * .5, -h * .2), (0, -h * .8)], 24).lathe((0, 0, 0), Y, [(ri, h * .9), (ri * .86, h * .4), (ri * .5, h * .2), (ri * .32, h), (0, h)], 24)
    k.lathe((0, 0, 0), Y, [(ri, -h * .92), (r * .955, -h), (r * .992, -h * .86), (r, -h * .55), (r, h * .55), (r * .992, h * .86), (r * .955, h), (ri, h * .92)], 32, RUBBER); k.lathe((0, 0, 0), Y, [(ri, -h * .9), (ri * .5, -h * .2), (0, -h * .8)], 24)
    for e in (1,):  # nur die Aussenseite ist zu sehen
        k.lathe((0, 0, 0), Y, [(ri, e * h * .96), (ri * .955, e * h * .99), (ri * .90, e * h * .80), (ri * .86, e * h * .42), (ri * .62, e * h * .10), (ri * .44, e * h * .20), (ri * .38, e * h * .72), (ri * .30, e * h * .98), (0, e * h)], 32); k.lathe((0, 0, 0), Y, [(ri * .235, e * h * .9), (ri * .235, e * h * 1.32), (ri * .20, e * h * 1.50), (ri * .06, e * h * 1.58), (0, e * h * 1.58)], 20)
        [k.bolt((ri * .925 * math.cos(a), e * h * .93, ri * .925 * math.sin(a)), Y * e, .0105, STEEL) for a in np.linspace(0, 2 * math.pi, 19)[:-1]]; [k.bolt((ri * .315 * math.cos(a), e * h * .94, ri * .315 * math.sin(a)), Y * e, .013, STEEL) for a in np.linspace(.2, 2 * math.pi + .2, 9)[:-1]]
        [k.lathe((ri * .70 * math.cos(a), e * h * .235, ri * .70 * math.sin(a)), Y * e, [(.024, 0), (.020, .002), (0, .002)], 10, BLACK) for a in np.linspace(.1, 2 * math.pi + .1, 7)[:-1]]
    return k
def kettenglied(s, w):
    """Glied der Gefechtskette Kgs 63/725/130: gegossene Platte mit Greiferstegen, zwei Führungszähne, durchgehender Bolzen"""
    k = Kit(TRACK); h = w / 2
    for a, b in ((-1, -.60), (-.56, -.14), (-.10, .10), (.14, .56), (.60, 1)): k.box(-s * .46, s * .46, a * h, b * h, -.014, .016, TRACK, 0)
    k.box(-s * .20, s * .20, -h, h, -.012, .013, TRACK, 0); k.box(s * .10, s * .26, -h, h, -.044, -.010, TRACK, 0); k.box(-s * .34, -s * .20, -h * .97, h * .97, -.036, -.010, TRACK, 0)
    for y in (-.52, -.18, .18, .52): k.box(-s * .22, s * .14, y * h - .016, y * h + .016, -.036, -.010, TRACK, 0)
    for y in (-.36, .36): k.hull([(x * s * q, y * h + d, z) for x in (-1, 1) for q, z, dd in ((.34, .014, .020), (.10, .096, .011)) for d in (-dd, dd)], TRACK)
    k.rod((s * .5, -h - .014, 0), (s * .5, h + .014, 0), .0135, STEEL, 6); return k
def _fahrwerk(f):
    p = f.paint; tc = 1.411; w = .725; r = .40; wh = r + .058; wx = [1.86 - i * .52 for i in range(8)]; sp = (2.60, .86, .405); le = (-2.44, .72, .30); f.meta['tracked'] = True
    ro = rolle(r, .100, p); ri_ = rolle(r, .100, p, False)
    for i, x in enumerate(wx):
        for y in ((.262, .0, -.262) if i % 2 == 0 else (.131, -.131)): f.raeder(ro if y > .1 else ri_, [x], wh, tc, r, y)
    # Triebrad: zwei Zahnkränze, gewölbte Scheibe, gepanzerte Nabe
    t = triebrad(sp[2], .62, p, 20, 'loch', 10, (-.42, .42)); t.lathe((0, 0, 0), Y, [(.20, .24), (.20, .30), (.175, .335), (.10, .355), (0, .358)], 28); [t.bolt((.172 * math.cos(a), .334, .172 * math.sin(a)), Y, .014, STEEL) for a in np.linspace(0, 2 * math.pi, 11)[:-1]]; [t.bolt((sp[2] * .84 * math.cos(a), .42 * .62 + .016, sp[2] * .84 * math.sin(a)), Y, .013, STEEL) for a in np.linspace(.15, 2 * math.pi + .15, 21)[:-1]]
    f.raeder(t, [sp[0]], sp[1], tc, sp[2]); l = leitrad(le[2], .60, p, 'scheibe'); l.lathe((0, 0, 0), Y, [(.10, .16), (.10, .25), (.08, .27), (0, .275)], 20); [l.bolt((.21 * math.cos(a), .160, .21 * math.sin(a)), Y, .013, STEEL) for a in np.linspace(0, 2 * math.pi, 13)[:-1]]; f.raeder(l, [le[0]], le[1], tc, le[2])
    f.kette(umlauf([(sp[0], sp[1], sp[2] + .022), (le[0], le[1], le[2] + .045)] + [(x, wh, r + .045) for x in wx], .010, [(x, wh + r + .045) for x in wx]), tc, w, .13, 'offen'); L = sum(np.linalg.norm(f.loop[i] - f.loop[(i + 1) % len(f.loop)]) for i in range(len(f.loop))); f.link = kettenglied(L / f.nlink, w)
    q = f.fest
    for s in (-1, 1):  # Drehstabarme, Seitenvorgelege, Leitradträger
        for i, x in enumerate(wx): d = .24 if s > 0 else -.24; q.hull([V(x + a, s * y, z) for a, z in ((-.05, wh - .06), (-.05, wh + .06), (d, wh + .06), (d, wh + .20)) for y in (.93, .99)], None, .010); q.rod((x, s * .93, wh), (x, s * (tc + .24), wh), .045, None, 12)
        q.lathe((sp[0], s * .86, sp[1]), Y * s, [(.36, 0), (.36, .10), (.30, .16), (.22, .20), (.20, .32)], 30); [q.bolt((sp[0] + .33 * math.cos(a), s * .962, sp[1] + .33 * math.sin(a)), Y * s, .017) for a in np.linspace(0, 2 * math.pi, 15)[:-1]]; q.lathe((le[0], s * .86, le[1]), Y * s, [(.20, 0), (.20, .08), (.12, .12), (.10, .36)], 22)
    return tc, w, wx
def _wanne(f, tc, w):
    k = f.rumpf; hw = .90; zs = 1.335; zd = 1.785; B = 1.56; xv = 2.02; xh = -2.99
    # Unterwanne: Bugplatte 100 mm, darunter der gekantete Boden; Heck leicht nach unten eingezogen
    k.prism([(-2.88, .47), (2.22, .47), (2.82, .70), (3.05, 1.185), (2.99, 1.215), (xv - .03, zs + .04), (xh, zs + .04)], -hw, hw, None, .010); k.box(xh + .01, xv - .05, -B + .01, B - .01, zs, zs + .05, None, .004)
    # Oberwanne als Platten mit Verzahnung: Seiten, Front, Heck, Dach
    fx = lambda z: xv - .072 * (z - zs) / (zd - zs)
    for s in (-1, 1): k.hull([(x, s * y, z) for y in (B - .08, B) for x, z in ((fx(zs) - .10, zs), (fx(zd) - .10, zd), (xh + .02, zd), (xh - .02, zs))], None, .006); [k.hull([(x, s * y, z) for y in (B - .10, B) for x, z in ((fx(a) + e, a), (fx(b) + e, b), (fx(a) - .12, a), (fx(b) - .12, b))], None, .004) for a, b, e in ((zs, zs + .16, .001), (zs + .30, zd, .001))]
    k.hull([(x, y, z) for y in (-B + .012, B - .012) for x, z in ((fx(zs), zs), (fx(zd), zd), (fx(zs) - .1, zs), (fx(zd) - .1, zd))], None, .005); k.hull([(x, y, z) for y in (-B + .012, B - .012) for x, z in ((xh - .03, zs), (xh + .006, zd), (xh + .08, zs), (xh + .08, zd))], None, .005); k.box(xh + .03, fx(zd) - .03, -B + .012, B - .012, zd - .035, zd + .004, None, .004)
    [k.hull([(x, s * y, z) for y in (B - .09, B - .004) for x, z in ((fx(zs + .15) - .005, zs + .15), (fx(zs + .31) - .005, zs + .31), (fx(zs + .15) - .1, zs + .15), (fx(zs + .31) - .1, zs + .31))], None, .002) for s in (-1, 1)]
    for s in (-1, 1): naht(k, (fx(zd) - .02, s * (B - .012), zd + .003), (xh + .03, s * (B - .012), zd + .003)); naht(k, (fx(zs) + .002, s * (B - .006), zs), (fx(zd) + .002, s * (B - .006), zd))
    naht(k, (fx(zd) - .012, -B + .02, zd + .003), (fx(zd) - .012, B - .02, zd + .003)); naht(k, (3.035, -hw, 1.205), (3.035, hw, 1.205), r=.012); naht(k, (xv + .004, -hw, zs + .035), (xv + .004, hw, zs + .035), r=.012); naht(k, (.98, -B + .03, zd + .004), (.98, B - .03, zd + .004)); naht(k, (-1.17, -B + .03, zd + .004), (-1.17, B - .03, zd + .004))
    # Seitenwände der Wanne ragen vorn und hinten als Zughaken vor
    for s in (-1, 1):
        y0, y1 = sorted((s * (hw - .085), s * (hw + .005))); k.prism([(2.70, .66), (2.98, .70), (3.20, .86), (3.27, .99), (3.25, 1.10), (3.16, 1.17), (2.70, 1.20)], y0, y1, None, .012); k.lathe((3.17, s * (hw - .09), 1.00), Y * s, [(.075, 0), (.075, .10), (.045, .102), (.045, .08), (0, .08)], 18, None); k.prism([(-2.70, .60), (-3.02, .64), (-3.18, .80), (-3.20, .94), (-3.10, 1.04), (-2.70, 1.06)], y0, y1, None, .012)
        for x, d in ((3.18, 1), (-3.12, -1)):  # schwerer Schäkel
            z = 1.0 if d > 0 else .86; c = s * (hw - .04); k.tube([V(x, c - .085, z), V(x + d * .10, c - .088, z - .05), V(x + d * .17, c - .055, z - .09), V(x + d * .19, c, z - .10), V(x + d * .17, c + .055, z - .09), V(x + d * .10, c + .088, z - .05), V(x, c + .085, z)], .021, STEEL, 9); k.rod((x, c - .13, z), (x, c + .13, z), .024, STEEL, 12); [k.lathe((x, c + e * .115, z), Y * e, [(.036, 0), (.036, .022), (0, .026)], 6, STEEL) for e in (-1, 1)]
    # Fahrersehklappe 80: Führungsrahmen, zwei Schieber, Schlitz, darüber zwei Bohrungen des Fahrerfernrohrs
    v = k.frame((fx(zs + .235) + .001, -.62, zs + .235), Y, V(-.072, 0, .45)); v.n = norm(V(.45, 0, .072)); v.box(-.36, .36, -.150, .125, -.01, .028, None, .010); v.box(-.30, .30, .015, .105, .026, .098, None, .012); v.box(-.30, .30, -.130, -.012, .026, .098, None, .012); v.box(-.27, .27, -.012, .015, .030, .062, BLACK, 0); [v.box(e * .335 - .030, e * .335 + .030, -.145, .120, .026, .085, None, .008) for e in (-1, 1)]; [k.bolt(v.at(e * .335, c, .085), v.n, .015) for e in (-1, 1) for c in (-.10, 0, .08)]; [loch(k, v.at(e, .165, 0), v.n, .013, .020) for e in (-.035, .035)]; v.box(-.40, .40, -.195, -.170, 0, .050, None, .006)
    # Kugelblende 100 mit gegossenem Kragen
    c = V(fx(zs + .235), .66, zs + .235); k.lathe(c - X * .01, X, [(.255, 0), (.255, .030), (.235, .070), (.195, .105), (.150, .118), (.140, .095)], 36); k.ball(c + X * .055, (.128, .138, .138), None, 26); k.lathe(c + X * .165, X, [(.052, 0), (.050, .022), (.030, .030)], 16); mg(k, c + X * .175, .34); loch(k, c + V(.158, -.075, .055), V(1, -.4, .3), .010, .014)
    # Scheinwerfer auf den vorderen Ecken mit Kabelrohr
    for s in (-1, 1): k.lampe((1.90, s * 1.34, zd + .205), .098, None, .19); k.lathe((1.88, s * 1.34, zd), Z, [(.055, 0), (.055, .012), (.026, .024), (.022, .05), (0, .05)], 14); k.tube([(1.84, s * 1.34, zd + .012), (1.70, s * 1.32, zd + .012), (1.66, s * 1.20, zd + .010)], .009, DARK, 6)
    # Einstiegluken der Vorderen mit Winkelspiegel, Scharnierarm und Griff; Lüfterhaube dazwischen
    for s in (-1, 1):
        o = V(1.42, s * 1.03, zd); k.lathe(o - Z * .004, Z, [(.315, 0), (.315, .014), (.292, .016), (.292, .010), (.282, .010), (.282, .038), (.262, .050), (0, .052)], 40); k.hull([o + V(a, b, h) for a in (.05, .19) for b in (-.10, .10) for h in (.045, .085)] + [o + V(.10, b, .115) for b in (-.08, .08)], None, .010); k.box(o[0] + .175, o[0] + .194, o[1] - .075, o[1] + .075, zd + .058, zd + .088, DARK, 0); k.hull([o + V(a, s * b, h) for a in (-.045, .045) for b in (.16, .37) for h in (.040, .072)], None, .010); k.rod(o + V(-.075, s * .355, .040), o + V(.075, s * .355, .040), .028, None, 14); k.tube([o + V(-.16, -.05, .05), o + V(-.16, -.05, .085), o + V(-.16, .05, .085), o + V(-.16, .05, .05)], .009, STEEL, 7); [k.bolt(o + V(.225 * math.cos(a), .225 * math.sin(a), .050), Z, .010) for a in (2.4, 3.9, .5, 5.8)]
    k.lathe((1.46, 0, zd), Z, [(.185, 0), (.185, .018), (.165, .024), (.165, .075), (.190, .080), (.185, .100), (.10, .118), (0, .120)], 32); [k.bolt((1.46 + .175 * math.cos(a), .175 * math.sin(a), zd + .018), Z, .010) for a in np.linspace(0, 2 * math.pi, 9)[:-1]]
    # Dachschrauben der abnehmbaren Platte über Getriebe
    [k.bolts((x, -B + .10, zd + .004), (x, B - .10, zd + .004), 13, Z, .014) for x in (1.04, 1.86)]
    _heckdeck(k, zd, B); _heck(k, zs, zd, B, hw); _bleche(k, zs, B, hw, tc, w); _geraet(k, zs, zd, B); return zd
def _heckdeck(k, zd, B):
    D = k.frame((-2.08, 0, zd + .004), X, Y); D.haft = False
    # mittlere Klappe mit zwei Luftpilzen, Scharnieren und Griffen
    D.box(-.80, .74, -.53, .53, -.002, .010, None, .003); D.box(-.76, .60, -.48, .48, .008, .030, None, .006); [k.rod(D.at(.63, e - .11, .030), D.at(.63, e + .11, .030), .020, None, 12) for e in (-.32, .32)]; [D.box(.50, .66, e - .05, e + .05, .026, .042, None, .004) for e in (-.32, .32)]
    for x in (-.40, .22): k.lathe(D.at(x, 0, .028), Z, [(.175, 0), (.175, .010), (.150, .014), (.150, .050), (.185, .056), (.180, .076), (.09, .096), (0, .098)], 30)
    [k.tube([D.at(-.66, e - .07, .030), D.at(-.66, e - .07, .062), D.at(-.66, e + .07, .062), D.at(-.66, e + .07, .030)], .009, STEEL, 7) for e in (-.30, .30)]; [D.bolts((-.785, e), (.725, e), 11, .010) for e in (-.505, .505)]
    # Kühlergrätinge: Rahmen, tiefe Lamellen, Drahtgitter darüber
    for s in (-1, 1):
        for a, b in ((-.80, -.30), (-.18, .56)):
            y0, y1 = sorted((s * .60, s * 1.40)); D.box(a, b, y0, y1, -.001, .004, BLACK, 0); [D.box(q0, q1, r0, r1, 0, .030, None, .005) for q0, q1, r0, r1 in ((a, a + .035, y0, y1), (b - .035, b, y0, y1), (a, b, y0, y0 + .035), (a, b, y1 - .035, y1))]
            n = int((b - a) / .055)
            for i in range(1, n): u = a + (b - a) * i / n; k.hull([D.at(u + d + h * .5, y, h) for d in (-.006, .006) for y in (y0 + .03, y1 - .03) for h in (.002, .022)], None)
            [k.rod(D.at(a + .03, y, .026), D.at(b - .03, y, .026), .0035, SCHL, 5) for y in np.linspace(y0 + .07, y1 - .07, 9)]; [D.k.bolt(D.at(u, y, .030), Z, .011) for u in (a + .018, b - .018) for y in np.linspace(y0 + .02, y1 - .02, 5)]
    for x, y in ((-1.32, -.72), (-1.32, .72), (-2.93, -.35), (-2.93, .35)): k.lathe((x, y, zd), Z, [(.085, 0), (.085, .022), (.062, .034), (.058, .046), (0, .048)], 20); k.box(x - .05, x + .05, y - .009, y + .009, zd + .045, zd + .060, STEEL, .002)
def _heck(k, zs, zd, B, hw):
    xh = -3.0
    for s in (-1, 1):
        # Auspuff: gegossener Panzerfuss, Topf, Blechmantel mit Halteringen, Regenkappe
        y = s * .47; x = xh - .20; k.lathe((x, y, .80), Z, [(.13, 0), (.165, .04), (.170, .20), (.150, .24), (.12, .25)], 26); k.hull([V(x + a, y + b, z) for a in (.05, .22) for b in (-.15, .15) for z in (.82, 1.02)], None, .02); k.lathe((x, y, 1.02), Z, [(.105, 0), (.108, .02), (.108, .58), (.090, .62), (.060, .64), (.058, .76), (.048, .76), (.046, .66), (0, .66)], 26, RUST); k.lathe((x, y, 1.775), Z, [(.047, 0), (0, .001)], 14, RUSS)
        a0, a1 = 1.15, 2 * math.pi - 1.15; Q = np.linspace(a0, a1, 17); k.skin([[(x + rr * math.cos(q), y + rr * math.sin(q), z) for q in Q] + [(x + (rr - .008) * math.cos(q), y + (rr - .008) * math.sin(q), z) for q in Q[::-1]] for z, rr in ((1.06, .150), (1.10, .152), (1.52, .152), (1.60, .150))], None, True, True, (True, True), 50)
        [k.tube([V(x + .156 * math.cos(q), y + .156 * math.sin(q), z) for q in Q], .010, None, 6) for z in (1.12, 1.52)]; [k.hull([V(x + .15 * math.cos(q) + a, y + .15 * math.sin(q) + b, z) for a in (0, .10) for b in (-.012, .012) for z in (z0 - .015, z0 + .015)], None) for q in (a0, a1) for z0 in (1.14, 1.50)]
        # Feifel-Filter: Doppelzyklon auf der Ecke, geriffelter Schlauch zur Motorklappe
        yf = s * 1.22; k.box(xh - .20, xh - .005, yf - .245, yf + .245, 1.52, 1.72, None, .020); [k.lathe((xh - .115, yf + e * .125, 1.10), Z, [(.0, 0), (.035, 0), (.040, .06), (.090, .22), (.108, .30), (.110, .60), (.095, .64), (.050, .65), (0, .65)], 24) for e in (-1, 1)]; k.box(xh - .10, xh - .005, yf - .20, yf + .20, 1.30, 1.38, None, .010); [k.bolt((xh - .20, yf + a, z), -X, .012) for a in (-.21, 0, .21) for z in (1.55, 1.69)]
        P_ = [V(xh - .10, yf - s * .27, 1.66), V(xh - .10, yf - s * .36, 1.70), V(xh - .07, yf - s * .42, 1.80), V(xh + .02, yf - s * .46, 1.865), V(xh + .16, yf - s * .52, 1.872), V(xh + .30, yf - s * .66, 1.868), V(xh + .38, yf - s * .82, 1.868), V(xh + .46, s * .30, 1.868)]; k.lathe(P_[0] + V(0, s * .04, 0), -Y * s, [(.075, 0), (.075, .07), (.06, .08)], 16)
        W = []
        for a, b in zip(P_, P_[1:]): n = max(2, int(np.linalg.norm(b - a) / .018)); W += [a + (b - a) * i / n for i in range(n)]
        W = np.array(W + [P_[-1]]); 
        for _ in range(3): W[1:-1] = (W[:-2] + 2 * W[1:-1] + W[2:]) / 4
        R = []
        for i in range(len(W)): t = norm(W[min(len(W) - 1, i + 1)] - W[max(0, i - 1)]); u = norm(np.cross(t, Z)); v = np.cross(u, t); rr = .058 if i % 2 else .049; R.append([W[i] + (u * math.cos(a) + v * math.sin(a)) * rr for a in np.linspace(0, 2 * math.pi, 13)[:-1]])
        k.skin(R, SCHL, True, True, (True, True), 60); k.lathe((xh + .46, s * .30, 1.80), Z, [(.10, 0), (.10, .055), (.08, .085), (.07, .125), (0, .135)], 20); [k.box(xh + .10, xh + .13, (yf - s * .50) - .075, (yf - s * .50) + .075, zd, zd + .05, None, .004)]
        # Rückstrahler, klappbare Heckbleche
        k.sheet((xh, s * .93, 1.33), (xh, s * 1.765, 1.33), (xh - .20, s * 1.765, 1.20), (xh - .20, s * .93, 1.20), .012); k.sheet((xh - .20, s * .93, 1.20), (xh - .20, s * 1.765, 1.20), (xh - .26, s * 1.765, .98), (xh - .26, s * .93, .98), .012); k.rod((xh - .20, s * .95, 1.205), (xh - .20, s * 1.75, 1.205), .013, None, 9); [k.hull([V(xh - a, s * q + d, z) for a, z in ((.01, 1.335), (.19, 1.21), (.19, 1.235), (.01, 1.36)) for d in (-.008, .008)], None) for q in (1.10, 1.60)]
    # Mitte: Andrehklauendeckel, Zugkupplung, Winde quer, Werkzeugkasten, Schlusslicht
    H = k.frame((xh + .015, 0, 1.02), -Y, Z); H.n = -X; H.haft = True; k.lathe((xh + .02, 0, 1.12), -X, [(.115, 0), (.115, .045), (.095, .060), (0, .062)], 26); [k.bolt((xh - .040, .088 * math.cos(a), 1.12 + .088 * math.sin(a)), -X, .012) for a in np.linspace(0, 2 * math.pi, 7)[:-1]]; H.haft = False; k.hull([(xh + a, y, z) for a, b, z0, z1 in ((.05, .17, .54, .80), (-.10, .10, .60, .74)) for y in (-b, b) for z in (z0, z1)], None, .015); k.hull([(x, y, z) for x in (xh - .19, xh - .09) for y in (-.055, .055) for z in (.63, .71)], STEEL, .012); k.lathe((xh - .19, 0, .67), -X, [(.05, 0), (.05, .02), (0, .03)], 14, STEEL); k.bolts((xh + .03, -.84, .60), (xh + .03, .84, .60), 13, -X, .018)
    k.rod((xh - .075, -.22, 1.40), (xh - .075, .22, 1.40), .052, None, 18); k.rod((xh - .075, .22, 1.40), (xh - .075, .30, 1.40), .030, STEEL, 12); k.box(xh - .13, xh - .02, -.29, -.20, 1.33, 1.47, None, .010); [k.box(xh - .135, xh, y - .014, y + .014, 1.335, 1.465, STEEL, .003) for y in (-.10, .14)]
    k.box(xh - .15, xh - .005, -.30, .30, 1.53, 1.69, None, .012); k.box(xh - .155, xh - .0, -.31, .31, 1.665, 1.70, None, .006); [k.box(xh - .162, xh - .148, y - .02, y + .02, 1.60, 1.68, STEEL, .003) for y in (-.18, .18)]; k.lathe((xh - .02, -.86, 1.54), -X, [(.03, 0), (.03, .05), (.022, .058), (0, .06)], 12); k.lathe((xh - .072, -.86, 1.54), -X, [(.020, 0), (0, .008)], 10, (.10, .012, .008, .5))
def _bleche(k, zs, B, hw, tc, w):
    ya = 1.775
    for s in (-1, 1):
        # Seitenschürze aus vier verschraubten Stücken
        r = [1.93, .96, -.02, -1.0, -1.98 - .99]
        for a, b in zip(r, r[1:]): k.hull([V(x, s * y, z) for x in (a - .006, b + .006) for y, z in ((B - .02, zs + .020), (B - .02, zs + .032), (ya, zs + .012), (ya, zs + .024))], None); k.hull([V(x, s * y, z) for x in (a - .006, b + .006) for y in (ya - .010, ya) for z in (zs - .050, zs + .022)], None); k.bolts((a - .08, s * (B + .045), zs + .032), (b + .08, s * (B + .045), zs + .032), 5, Z, .012); [k.hull([V(x + d, s * y, z) for d in (-.006, .006) for y, z in ((B - .01, zs + .03), (B - .01, zs + .10), (ya - .05, zs + .022))], None) for x in (a - .14, b + .14)]
        # vorderes Kotblech: fester Teil, gewölbte Klappe mit Federstange, hochklappbarer Aussenstreifen
        pr = [(1.93, zs + .022), (2.30, zs + .020), (2.62, zs + .005), (2.86, 1.285), (3.02, 1.215), (3.12, 1.11), (3.16, .99)]
        for y0, y1 in ((hw + .02, 1.53), (1.54, ya)):
            k.skin([[(x, s * y, z) for y in (y0, y1)] + [(x - .004, s * y, z - .012) for y in (y1, y0)] for x, z in pr], None, True, True, (True, True), 30)
        k.tube([V(x, s * ya, z - .006) for x, z in pr], .011, None, 7); k.rod((2.86, s * (hw + .03), 1.297), (2.86, s * ya, 1.297), .014, None, 10); [k.box(2.80, 2.92, s * q - .03, s * q + .03, 1.288, 1.312, None, .004) for q in (1.02, 1.32, 1.66)]; k.tube([(2.45, s * 1.60, zs + .05), (2.62, s * 1.60, zs + .06), (2.98, s * 1.60, 1.255)], .010, STEEL, 7); [k.hull([V(x, s * q + d, z + h) for x, z in ((2.02, zs + .018), (2.58, zs + .008)) for d in (-.014, .014) for h in (0, .014)], None) for q in (1.10, 1.40)]
def _geraet(k, zs, zd, B):
    """Abschleppseile, Kettenseil, Rohrwischer und Werkzeug an den Plätzen der frühen Serie"""
    def seil_(P, r):
        W = [V(*p) for p in P]; k.tube(W, r, STEEL, 9)
        for e, n in ((0, 1), (-1, -2)): t = norm(W[e] - W[n]); k.lathe(W[e] - t * .02, t, [(r * 1.5, 0), (r * 1.6, .03), (r * 1.5, .16)], 10, STEEL); m = W[e] + t * .22; u = norm(np.cross(t, Z)); k.tube([m + t * .085 * math.cos(a) + u * .055 * math.sin(a) for a in np.linspace(0, 2 * math.pi, 15)[:-1]], r * .9, STEEL, 7, True)
    def halter(x, y): k.box(x - .022, x + .022, y - .045, y + .045, zd + .002, zd + .062, None, .005); k.bolt((x, y, zd + .062), Z, .011, STEEL)
    for s in (-1, 1):
        seil_([(1.02, s * 1.40, zd + .030), (.55, s * 1.42, zd + .030), (-.10, s * 1.45, zd + .030), (-.80, s * 1.46, zd + .030), (-1.02, s * 1.47, zd + .030)], .017); [halter(x, s * 1.44) for x in (.60, -.15, -.85)]
        S = quer(k.frame((0, s * B, zs + .23), X * -s, Z), s); x = lambda q: -s * q; S.haft = True; S.kreuz(x(-.62), .005, .185, 41); S.haft = False
    # links Kettenseil in Bügeln an der Seitenwand, rechts Rohrwischerstangen und Brechstange
    P = []
    for i in range(3): zz = zs + .12 + i * .10; P += [(1.55, zz), (-.10, zz)] if i % 2 == 0 else [(-.10, zz), (1.55, zz)]
    W = [V(P[0][0], -B - .018, P[0][1])]
    for (a, z0), (b, z1) in zip(P, P[1:]):
        if a == b: d = 1 if a > 1 else -1; W += [V(a + d * .05 * math.sin(q), -B - .018, (z0 + z1) / 2 - (z1 - z0) / 2 * math.cos(q)) for q in np.linspace(.3, math.pi - .3, 6)]
        else: W.append(V(b, -B - .018, z1))
    k.tube(W, .010, STEEL, 7); [k.box(x - .014, x + .014, -B - .034, -B + .002, zs + .095, zs + .345, None, .004) for x in (1.36, .72, .08)]
    [k.rod((.98 - i * .02, B + .022, zs + .15 + i * .060), (-.18, B + .022, zs + .15 + i * .060), .015, WOOD if i < 2 else STEEL, 9) for i in range(3)]; [k.box(x - .015, x + .015, B - .002, B + .044, zs + .115, zs + .305, None, .004) for x in (.86, .40, -.06)]
    # auf der Bugplatte Spaten und Vorschlaghammer, auf dem Dach Axt, Bolzenschneider, Feuerlöscher, Holzklotz
    G = k.frame((2.52, 0, 1.297), Y, V(-1, 0, .16)); G.n = norm(V(.16, 0, 1)); G.werkzeug('spaten', -.62, -.12, 1.05); k.rod(G.at(-.45, .12, .035), G.at(.36, .12, .035), .017, WOOD, 9); k.rod(G.at(.36, .03, .035), G.at(.36, .21, .035), .036, STEEL, 10); [G.box(u - .015, u + .015, .09, .15, 0, .055) for u in (-.30, .18)]
    T = k.frame((0, 0, zd + .004), X, Y); T.werkzeug('axt', .98 - 1.86, 1.24, .82); T.werkzeug('stange', -.92, -1.27, 1.45); k.lathe((-1.03, 1.05, zd + .075), X, [(0, -.03), (.030, -.03), (.030, 0), (.062, .02), (.062, .30), (.040, .33), (0, .33)], 18); [k.box(x - .012, x + .012, .98, 1.12, zd, zd + .142, None, .003) for x in (-.97, -.78)]
    k.antenne((-1.28, -1.33, zd), 1.9)
def _turm(f, zd):
    t = f.turm; f.meta['turret'] = (.10, 0, zd + .022); h = .80; t.lathe((0, 0, -.035), Z, [(1.0, 0), (1.0, .040), (0, .045)], 60, DARK)
    # 82-mm-Platte zum Hufeisen gebogen; Dach vorn leicht abfallend
    bog = [(-.24 + 1.035 * math.cos(a), 1.035 * math.sin(a)) for a in np.linspace(math.pi / 2, math.pi, 17)]; U = [(.42, .955)] + bog; plan = U + [(x, -y) for x, y in U[-2::-1]]
    t.skin([[(x, y, z) for x, y in plan] for z in (.0, h - .012)] + [[(x * .992, y * .992, h) for x, y in plan]], None, True, True, (True, True), 30); yk = .870
    for s in (-1, 1): t.hull([(x, s * y, z) for x, a, b, z1 in ((.40, .87, .957, h), (1.02, .785, yk, h - .062)) for y in (a, b) for z in (0, z1)], None, .005); naht(t, (.42, s * .957, .01), (.42, s * .957, h - .01), r=.006)
    t.hull([(x, s * y, z) for s in (-1, 1) for x, y, z in ((.38, .95, h - .04), (.38, .95, h), (1.02, .862, h - .102), (1.02, .862, h - .062))], None, .004); t.box(.90, 1.02, -.80, .80, .0, .115, None, .006); t.box(.93, 1.00, -.80, .80, .10, h - .09, DARK, 0); naht(t, (.40, -.94, h + .002), (.40, .94, h + .002)); naht(t, *[(x * .988, y * .988, h + .001) for x, y in plan[1:-1]], r=.006); t.bolts((.52, -.86, h - .008), (.52, .86, h - .008), 9, Z, .013)
    # Trommelkuppel: fünf Sehschlitze mit Schutzklappen, Deckel mit Federarm
    c = V(-.42, -.52, h); t.lathe(c, Z, [(.415, -.004), (.415, .020), (.392, .030), (.392, .235), (.382, .256), (.345, .262), (.345, .250), (.322, .250), (.322, .264)], 44)
    for i in range(5): a = 2 * math.pi * i / 5 + .15; F = t.frame(c + V(.391 * math.cos(a), .391 * math.sin(a), .150), V(-math.sin(a), math.cos(a), 0), Z); F.n = V(math.cos(a), math.sin(a), 0); F.box(-.135, .135, -.042, .042, -.03, .022, None, .010); F.box(-.105, .105, -.009, .009, .021, .024, BLACK, 0); [t.bolt(F.at(e * .118, 0, .022), F.n, .010) for e in (-1, 1)]
    t.lathe(c + Z * .250, Z, [(.318, 0), (0, 0)], 30, BLACK); t.lukenmass = (float(c[0]), float(c[1]), h + .258, .305, 'eine'); f.meta['hatch'] = (float(c[0]), float(c[1]), h + .255); t.rod(c + V(-.36, -.10, .255), c + V(-.36, .10, .255), .026, None, 14); t.box(c[0] - .43, c[0] - .345, c[1] - .06, c[1] + .06, h + .02, h + .25, None, .010)
    # Luke des Ladeschützen, Lüfter, Hebeösen
    D = t.frame((-.10, .50, h), X, Y); D.box(-.30, .26, -.235, .235, -.002, .012, None, .004); D.box(-.265, .225, -.205, .205, .010, .042, None, .014); [D.box(-.33, -.18, e - .035, e + .035, .036, .060, None, .008) for e in (-.13, .13)]; t.rod(D.at(-.315, -.19, .040), D.at(-.315, .19, .040), .022, None, 12); [t.tube([D.at(e, -.05, .042), D.at(e, -.05, .072), D.at(e, .05, .072), D.at(e, .05, .042)], .009, STEEL, 7) for e in (.12,)]; [t.lathe(D.at(.17, e, .042), Z, [(.022, 0), (.020, .012), (0, .014)], 10, STEEL) for e in (-.15, .15)]
    t.lathe((-.78, .16, h), Z, [(.205, 0), (.205, .014), (.170, .020), (.170, .062), (.200, .068), (.192, .090), (.10, .108), (0, .110)], 32); [t.bolt((-.78 + .188 * math.cos(a), .16 + .188 * math.sin(a), h + .014), Z, .010) for a in np.linspace(0, 2 * math.pi, 9)[:-1]]
    for x, y in ((.12, .985), (.12, -.985), (-1.02, .66), (-1.02, -.66)): n = norm(V(.02 if x > 0 else x + .24, y, 0)); t.lathe(V(x, y, .655) - n * .02, n, [(.034, 0), (.034, .095), (.050, .10), (.050, .118), (0, .122)], 16)
    for s in (-1, 1):
        # Sehschlitz im Seitenblech, Pistolenklappe hinten, dreifache Nebelbecher
        F = quer(t.frame((.62, s * .927, .47), V(-s * 1, -.0, 0) + V(0, .15 * -1, 0) * 0, Z), s); F.n = norm(V(.14, s, 0)); F.u = norm(np.cross(Z, F.n)); F.box(-.115, .115, -.055, .055, -.03, .030, None, .012); F.box(-.085, .085, -.010, .010, .029, .033, BLACK, 0); F.box(-.10, .10, .058, .070, -.02, .045, None, .003)
        a = math.radians(122) * s; n = V(math.cos(a), math.sin(a), 0); p = V(-.24, 0, .40) + n * 1.030; t.lathe(p, n, [(.120, -.01), (.115, .018), (.075, .038), (.070, .070), (.045, .082), (0, .085)], 26); t.rod(p + V(0, 0, .06) + n * .05, p + V(0, 0, .13) + n * .02, .012, STEEL, 8)
        b = V(.50, s * 1.03, .60); t.hull([b + V(x, y, z) for x in (-.17, .17) for y in (-.075 * s, -.055 * s) for z in (-.09, .05)], None, .005)
        for i in (-1, 0, 1): o = b + V(i * .115 - .05, s * .005, -.03); d = norm(V(.72, s * (.40 + .12 * i), .58)); t.lathe(o, d, [(0, 0), (.044, .004), (.047, .02), (.047, .19), (.050, .192), (.050, .212), (.040, .212), (.040, .15), (0, .15)], 16); t.lathe(o + d * .152, d, [(.039, 0), (0, .001)], 12, BLACK)
        t.rod(b + V(-.17, -s * .02, -.045), b + V(.17, -s * .02, -.045), .012, STEEL, 8)
    # Gepäckkasten, der Rundung angepasst: Boden, Deckel zweiteilig, Bänder und Schlösser
    A = np.linspace(math.radians(180 - 41), math.radians(180 + 41), 15); bo = lambda ri, ra, a0, a1: [(-.24 + ra * math.cos(a), ra * math.sin(a)) for a in np.linspace(a0, a1, 9)] + [(-.24 + ri * math.cos(a), ri * math.sin(a)) for a in np.linspace(a1, a0, 9)]
    q = bo(1.045, 1.365, A[0], A[-1]); t.skin([[(x, y, z) for x, y in q] for z in (.135, .20, .36, .50, .575)], None, True, True, (True, True), 26)
    for a0, a1 in ((A[0] - .012, math.pi - .004), (math.pi + .004, A[-1] + .012)): q = bo(1.05, 1.382, a0, a1); t.skin([[(x, y, z) for x, y in q] for z in (.548, .592)], None, True, True, (True, True), 26); [t.rod(V(-.24 + 1.062 * math.cos(e - .07), 1.062 * math.sin(e - .07), .598), V(-.24 + 1.062 * math.cos(e + .07), 1.062 * math.sin(e + .07), .598), .014, None, 8) for e in (a0 + (a1 - a0) * .25, a0 + (a1 - a0) * .75)]; e = (a0 + a1) / 2; n = V(math.cos(e), math.sin(e), 0); F = t.frame(V(-.24, 0, .52) + n * 1.366, V(-n[1], n[0], 0), Z); F.n = n; F.box(-.028, .028, -.055, .055, 0, .022, STEEL, .004); t.lathe(F.at(0, -.05, .022), n, [(.020, 0), (.018, .014), (0, .016)], 10, STEEL)
    for a in (A[2], A[7], A[12]): n = V(math.cos(a), math.sin(a), 0); F = t.frame(V(-.24, 0, .34) + n * 1.366, V(-n[1], n[0], 0), Z); F.n = n; F.box(-.012, .012, -.20, .20, 0, .010, None, .002)
    # Blende: breite Gussplatte, um das Rohr verstärkt; links zwei Zielfernrohrbohrungen, rechts das Achs-MG
    f.meta['gun'] = (1.02, 0, .41); g = f.rohr; pr = [(-.055, -.305), (.075, -.305), (.115, -.285), (.135, -.24), (.135, .24), (.115, .285), (.075, .305), (-.055, .305)]
    g.skin([[(x * (e if x > 0 else 1), y, z * e2) for x, z in pr] for y, e, e2 in ((-.835, .70, .95), (-.815, .93, .99), (-.79, 1, 1), (.79, 1, 1), (.815, .93, .99), (.835, .70, .95))], None, True, True, (True, True), 34); g.hull([(x, y, z) for x, b, a in ((.12, .47, .262), (.185, .43, .232)) for y in (-b, b) for z in (-a, a)], None, .016)
    g.lathe((.17, 0, 0), X, [(.262, 0), (.258, .020), (.232, .050), (.208, .075), (.200, .160), (.178, .185), (.152, .195)], 40); g.hull([(x, y, z) for x, b in ((.13, .105), (.172, .085)) for y in (-.60 - b, -.60 + b) for z in (-.02 - b * .62, .04 + b * .62)], None, .012); [loch(g, (.172, -.60 + e, .012), X, .019, .016) for e in (-.033, .033)]
    g.hull([(x, .56 + y, .012 + z) for x, b in ((.13, .080), (.180, .055)) for y in (-b, b) for z in (-b, b)], None, .012); g.lathe((.178, .56, .012), X, [(.040, 0), (.038, .02), (.026, .024)], 14); mg(g, (.14, .56, .012), .32)
    # Rohr L/56: Mantelrohr in Stufen, konisches Vorderteil, Mündungsbremse mit zwei Kammern
    g.lathe((.34, 0, 0), X, [(.150, 0), (.150, .30), (.143, .315), (.128, .33), (.124, .345), (.118, 1.34), (.116, 1.36), (.106, 1.375), (.098, 1.42), (.071, 3.52), (.071, 3.56)], 36); x = 3.88; g.lathe((x, 0, 0), X, [(.071, -.02), (.092, 0), (.094, .035), (.086, .045)], 28)
    g.lathe((x, 0, 0), X, [(.086, .045), (.092, .060), (.120, .080), (.126, .095), (.126, .118), (.110, .122), (.086, .128), (.086, .205), (.110, .212), (.122, .220), (.122, .245), (.104, .250), (.084, .256), (.084, .335), (.104, .342), (.110, .352), (.108, .385), (.082, .405), (.046, .405), (.044, .28), (0, .28)], 32); g.lathe((x + .285, 0, 0), X, [(.044, 0), (0, .001)], 16, BLACK)
    for x0 in (.130, .258):
        for s in (-1, 1): g.skin([[(x + x0 + a, s * .0868 * math.cos(q), .0868 * math.sin(q)) for q in np.linspace(-.72, .72, 7)] for a in (.006, .070)], RUSS, False)
        [g.hull([(x + x0 + a, y, z * e) for a in (-.004, .080) for y in (-.030, .030) for z in (.080, .112)], None, .004) for e in (-1, 1)]
    f.meta['muzzle'] = (x + .405, 0, 0)
def de_tiger():
    f = Fahrzeug('de_tiger', DE); tc, w, _ = _fahrwerk(f); zd = _wanne(f, tc, w); _turm(f, zd); aufmalen(f, f.turm, -.08, .40, '100', .24); f.meta['half'] = 3.16; return f
