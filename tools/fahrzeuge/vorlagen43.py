"""Valentine Mk II nach Vorlage (Modell der 8. Armee): Sandschürzen mit Stössen und vorn abfallenden Klappen, gestufter Bug, schräges Motordeck mit Querlamellen,
kleiner kantiger Turm mit zwei runden Wangenscheiben, Blende dazwischen, Bren an der Lakeman-Lafette, Kasten und Trommel am Turmheck"""
from matilda import *
from matilda import _rund, _streifen
import pl
def uk_val(id='uk_val', wueste=True):
    U = (0.112, 0.106, 0.060, 1); f = Fahrzeug(id, U); p = f.paint; tc = 1.09; w = .355; f.meta['tracked'] = True; f.meta['w'] = w; f.meta['paint'] = list(U[:3]); g_ = .305; q_ = .245; gx = [1.44, -1.42]; kx = [.90, .32, -.28, -.86]; sp = (-2.12, .66, .33); le = (2.08, .58, .29); rol = [1.05, 0, -1.05]
    f.raeder(laufrolle(g_, w * .72, p, True, .84, 'scheibe', 6), gx, g_ + .05, tc, g_); f.raeder(laufrolle(q_, w * .72, p, True, .84, 'scheibe', 6), kx, q_ + .05, tc, q_); f.raeder(laufrolle(.11, w * .5, p, False, .8), rol, .95, tc, .11); f.raeder(triebrad(sp[2], w * .85, p, 21, 'scheibe'), [sp[0]], sp[1], tc, sp[2]); f.raeder(leitrad(le[2], w * .75, p, 'scheibe'), [le[0]], le[1], tc, le[2])
    f.kette(umlauf([(sp[0], sp[1], sp[2] + .02), (le[0], le[1], le[2] + .035)] + [(x, g_ + .05, g_ + .035) for x in gx] + [(x, q_ + .05, q_ + .035) for x in kx] + [(x, .95, .145) for x in rol], .02, [(x, 1.095) for x in rol]), tc, w, .11, 'zahn')
    for s in (-1, 1):
        for a, b, c in ((1.44, .90, .32), (-1.42, -.86, -.28)):
            y = s * (tc + .02); f.fest.hull([V(x, y + d, z) for x, z in ((a, .32), (a, .42), ((b + c) / 2, .42), ((b + c) / 2, .32), ((a + b) / 2, .66)) for d in (-.045, .045)], None, .012); f.fest.hull([V(x, y + d, z) for x, z in ((b, .25), (b, .34), (c, .34), (c, .25), ((b + c) / 2, .46)) for d in (-.035, .035)], None, .01); f.fest.rod((a * .9, y, .62), ((b + c) / 2 * 1.3, y, .78), .055, None, 14)
            A, B = V(a * .9, y, .62), V((b + c) / 2 * 1.3, y, .78)
            for t in np.linspace(.12, .88, 10): f.fest.lathe(A + (B - A) * (t - .02), norm(B - A), [(.075, 0), (.078, .012), (.075, .024)], 14, STEEL)
    k = f.rumpf; hw = .88
    # Wanne: gestufter Bug aus genieteten Platten
    k.prism([(-2.25, .44), (1.86, .42), (2.36, .58), (2.46, .72), (2.44, .84), (2.02, .99), (1.42, 1.07), (-1.0, 1.12), (-2.40, .92), (-2.45, .66)], -hw, hw, None, .012)
    N = k.frame((2.235, 0, .918), Y, V(-.42, 0, .15)); N.n = norm(V(.15, 0, .42)); N.bolts((-.80, -.17), (.80, -.17), 13, .017); N.bolts((-.80, .16), (.80, .16), 13, .017); [N.box(-.62, .62, v - .012, v + .012, 0, .014, None, .004) for v in (-.07, .05)]
    B = k.frame((2.455, 0, .78), Y, Z); B.n = V(1, 0, .1); B.bolts((-.80, 0), (.80, 0), 11, .017)
    for y in (-.60, .60): schaekel(k, 2.47, y, .70, .05)
    # Fahrerraum: Stirnplatte mit Sehklappe, schräge Seitenschultern, Luken im Dach
    k.hull(spiegel([(1.50, .80, 1.0), (1.20, .62, 1.40), (1.02, .70, 1.43), (-.92, .84, 1.43), (-.95, .88, 1.0), (1.02, .87, 1.05)]), None, .014); v = k.frame((1.352, 0, 1.20), Y, V(-.30, 0, .40)); v.n = norm(V(.40, 0, .30)); v.seh(0, .02, .40, .16, .06); v.bolts((-.60, -.19), (.60, -.19), 9, .016); v.bolts((-.52, .19), (.52, .19), 8, .016)
    T = k.frame((.86, 0, 1.432), X, Y); T.haft = True; T.luke(-.20, .16, -.58, -.12, .022); T.luke(-.20, .16, .12, .58, .022); T.haft = False; [k.box(1.02, 1.12, s * .30 - .05, s * .30 + .05, 1.42, 1.50, None, .010) for s in (-1, 1)]; k.lathe((.16, 0, 1.40), Z, [(.72, 0), (.72, .045), (.68, .05), (0, .05)], 48)
    # Motordeck: schräge Flächen mit fünf kräftigen Querrippen, vorn die Lamellen, seitlich Einfüllstutzen
    k.hull(spiegel([(-.90, .84, 1.0), (-.90, .80, 1.40), (-1.30, .76, 1.385), (-2.12, .74, 1.13), (-2.42, .74, .92)]), None, .014); D = k.frame((-1.72, 0, 1.258), V(1, 0, .311), Y); D.n = norm(V(-.311, 0, 1)); D.haft = True
    for u in np.linspace(-.34, .36, 7): D.box(u - .030, u + .030, -.66, -.06, 0, .040, None, .014); D.box(u - .030, u + .030, .06, .66, 0, .040, None, .014)
    D.box(-.40, .42, -.045, .045, 0, .050, None, .010); D.haft = False; D2 = k.frame((-1.10, 0, 1.392), X, Y); D2.haft = True; D2.luke(-.15, .15, -.62, -.06, .022); D2.luke(-.15, .15, .06, .62, .022); D2.haft = False
    for y in (-.50, .50): k.tube([(-2.02, y - .10, 1.18), (-2.05, y - .10, 1.25), (-2.05, y + .10, 1.25), (-2.02, y + .10, 1.18)], .013, None, 7)
    H = k.frame((-2.44, 0, .78), Y, Z); H.n = V(-1, 0, 0); H.bolts((-.80, .08), (.80, .08), 11, .016); k.box(-2.60, -2.40, -.09, .09, .66, .76, None, .015); k.box(-2.47, -2.42, -.16, .16, .60, .82, None, .008); f.meta['hook'] = [-2.60, .71]; [k.box(-2.52, -2.40, y - .03, y + .03, .70, .80, None, .010) for y in (-.52, .52)]; [k.tube([(-2.50, y - .045, .75), (-2.58, y - .045, .73), (-2.62, y, .72), (-2.58, y + .045, .73), (-2.50, y + .045, .75)], .012, STEEL, 7) for y in (-.52, .52)]
    # Kettenabdeckung mit Schürze: gerade Oberkante, Stösse mit Nietleisten, Wulst unten; vorn und hinten nach unten gezogen
    ya = tc + w / 2 + .055; oben = [(-2.68, .80), (-2.60, 1.00), (-2.44, 1.125), (1.86, 1.125), (2.36, 1.02), (2.62, .80), (2.66, .66)]
    for s in (-1, 1):
        for (xa, za), (xb, zb) in zip(oben, oben[1:]): k.sheet((xa, s * .86, za), (xb, s * .86, zb), (xb, s * ya, zb), (xa, s * ya, za), .016)
        aus = [(2.66, .66), (2.62, .80), (2.36, 1.02), (1.86, 1.125), (-2.44, 1.125), (-2.60, 1.00), (-2.68, .80), (-2.62, .74), (-2.40, .81), (1.90, .81), (2.34, .70), (2.54, .58)]
        r = [2.7, 1.78, .66, -.44, -1.54, -2.7]
        for a, b in zip(r, r[1:]): q = _streifen(_streifen(aus, x1=a), x0=b); k.prism(q, min(s * ya, s * (ya - .014)), max(s * ya, s * (ya - .014)), None, 0)
        S = k.frame((0, s * ya, 0), X, Z); S.n = V(0, s, 0)
        for x in r[1:-1]: S.box(x - .030, x + .030, .815, 1.12, 0, .012, None, .004); [S.bolt(x + e * .015, z, .010) if hasattr(S, 'bolt') else k.bolt((x + e * .015, s * (ya + .012), z), V(0, s, 0), .009) for z in (.85, .93, 1.01, 1.09) for e in (-1, 1)]
        S.box(-2.38, 1.90, .885, .905, 0, .012, None, .005); k.rod((-2.40, s * ya, .812), (1.90, s * ya, .812), .011, None, 7)
        # vordere Klappe: Winkelblech aussen
        k.sheet((2.36, s * (ya + .004), 1.02), (2.62, s * (ya + .004), .80), (2.62, s * (ya - .10), .80), (2.36, s * (ya - .10), 1.02), .012)
        # Kästen und Gerät auf der Abdeckung
        kasten(k, -.62, .52, min(s * .90, s * 1.29), max(s * .90, s * 1.29), 1.13, 1.40)
        for x in (.60, .88, 1.16): k.rod((x, s * 1.28, 1.13), (x, s * 1.28, 1.33), .010, None, 6); k.rod((x, s * .94, 1.13), (x, s * .94, 1.33), .010, None, 6)
        for z in (1.23, 1.33): k.rod((.60, s * 1.28, z), (1.16, s * 1.28, z), .009, None, 6); k.rod((.60, s * .94, z), (.60, s * 1.28, z), .009, None, 6); k.rod((1.16, s * .94, z), (1.16, s * 1.28, z), .009, None, 6)
        k.box(.66, 1.10, min(s * .99, s * 1.24), max(s * .99, s * 1.24), 1.135, 1.29, CANVAS_D, .05); [k.box(x - .014, x + .014, min(s * .985, s * 1.245), max(s * .985, s * 1.245), 1.13, 1.296, LEATHER, .003) for x in (.77, .99)]
        # Scheinwerfer mit Tarnkappe, Positionslampe, Stange
        lx, ly = 2.12, s * .74; k.rod((lx - .05, ly, .97), (lx - .05, ly, 1.07), .018, None, 8); k.lathe((lx - .06, ly, 1.13), X, [(0, -.06), (.055, -.045), (.082, .0), (.088, .055), (.088, .070), (0, .072)], 20); k.box(lx + .010, lx + .016, ly - .045, ly + .045, 1.12, 1.140, DARK, 0); k.lathe((lx - .10, s * .94, 1.17), X, [(0, -.03), (.03, -.02), (.034, .03), (0, .034)], 12); k.rod((lx - .10, s * .94, 1.08), (lx - .10, s * .94, 1.15), .009, None, 6); k.rod((2.30, s * 1.27, 1.02), (2.30, s * 1.27, 1.30), .007, None, 6); k.ball((2.30, s * 1.27, 1.31), (.016,) * 3, None, 8)
        T = k.frame((0, s * 1.12, 1.150), X, Y * s); T.n = Z; T.werkzeug('spaten' if s < 0 else 'axt', -1.35, 0, .95)
    k.topf((-1.55, -1.10, 1.24), (-2.35, -1.10, 1.22), .095); k.rod((-2.35, -1.10, 1.22), (-2.60, -1.10, 1.16), .040, RUST, 10); k.tube([(-1.55, -1.10, 1.24), (-1.42, -1.02, 1.27), (-1.36, -.80, 1.30)], .042, RUST, 8)
    turm_val(f); return f
def turm_val(f):
    p = f.paint; t = f.turm; f.meta['turret'] = (.16, 0, 1.45); h = .60; B = .665
    t.lathe((0, 0, -.045), Z, [(.66, 0), (.66, .05)], 44, DARK); t.lathe((0, 0, -.010), Z, [(.72, 0), (.72, .022), (.69, .026), (0, .026)], 48)
    # Körper: gerade geneigte Seitenplatten, hinten gebrochen, Dach nach vorn und hinten leicht abfallend
    riss = [(.42, B), (-.36, B), (-.74, .47), (-.90, .36), (-.90, -.36), (-.74, -.47), (-.36, -B), (.42, -B)]
    t.hull([(x * (1 if x > 0 else a), y * a, z + (0 if z < .4 else (-.045 if x > .3 else -.055 if x < -.6 else 0))) for z, a in ((.015, .94), (.075, 1.0), (h - .02, .845), (h, .815)) for x, y in riss], None, .010)
    # Vorderteil: Dachlippe und Bodenlippe, dazwischen offen; aussen je eine runde Wangenscheibe mit Schraubenkranz
    t.hull([(x, y, z) for x, z in ((.38, .555), (.38, .47), (.66, .47), (.70, .505), (.60, .553)) for y in (-.50, .50)], None, .012); t.hull([(x, y, z) for x, z in ((.38, .02), (.38, .10), (.70, .10), (.66, .03)) for y in (-.52, .52)], None, .012); t.box(.36, .43, -.46, .46, .08, .50, DARK, 0)
    for s in (-1, 1):
        t.lathe((.475, s * .385, .285), (0, s, 0), [(0, 0), (.225, 0), (.245, .012), (.250, .035), (.250, .125), (.243, .150), (.205, .185), (.120, .205), (0, .210)], 40)
        for q in np.linspace(-1.35, 1.35, 7): t.bolt((.475 + .185 * math.cos(q), s * .577, .285 + .185 * math.sin(q)), V(math.cos(q) * .5, s, math.sin(q) * .5), .014)
        t.hull([(x, s * y, z) for x, y, z in ((.40, B * .97, .09), (.40, B * .865, h - .075), (.52, .56, .10), (.52, .52, h - .10), (.40, .45, .09), (.40, .45, h - .075))], None, .008); t.bolts((.36, s * .645, .13), (.36, s * .592, .50), 4, V(0, s, .2), .015)
        # Pistolenklappe, Hebeöse, Nieten an der hinteren Kante
        Q = t.frame((-.16, s * .628, .285), X * -s, V(0, -s * .105, .50)); Q.n = norm(V(0, s, .21)); Q.haft = True; Q.seh(0, .02, .17, .13, .045); Q.haft = False; Q.bolts((-.40, -.20), (.40, -.20), 7, .014); Q.bolts((-.32, .22), (.32, .22), 6, .014); t.tube([(-.55, s * .60, .30), (-.56, s * .655, .33), (-.56, s * .655, .40), (-.55, s * .575, .42)], .014, None, 8)
        t.box(.30, .40, s * .24 - .05, s * .24 + .05, h - .05, h + .035, None, .010); t.box(.396, .402, s * .24 - .035, s * .24 + .035, h - .015, h + .020, DARK, 0)
    # Dach: grosse runde Luke mit zwei Halbdeckeln, Lüfter
    cx, cy, cr = -.26, 0, .300; t.lathe((cx, cy, h - .015), Z, [(cr * 1.10, 0), (cr * 1.10, .030), (cr, .042), (cr, .070), (cr * .95, .080), (0, .080)], 40); t.lukenmass = (cx, cy, h + .072, cr * .92, 'zwei'); f.meta['hatch'] = (cx, cy, h + .065); t.lathe((.22, -.28, h - .03), Z, [(.075, 0), (.075, .045), (.060, .06), (0, .062)], 20)
    # Heck: Funkkasten, darauf die Trommel auf ihrem Bock, Signallampe
    kasten(t, -1.16, -.86, -.34, .34, .12, .43); t.lathe((-1.02, .20, .60), (0, -1, 0), [(0, 0), (.13, .002), (.152, .02), (.152, .42), (.13, .438), (0, .44)], 28); [t.lathe((-1.02, .20 - y, .60), (0, -1, 0), [(.152, 0), (.158, .004), (.158, .016), (.152, .02)], 28) for y in (.10, .32)]; [t.tube([(-1.17, y, .44), (-1.18, y, .60), (-1.02, y, .765), (-.86, y, .60), (-.86, y, .44)], .010, STEEL, 6) for y in (.06, -.10)]; t.antenne((-.74, .34, h - .06), 1.6); t.antenne((-.74, -.34, h - .06), .8)
    # Bren an der Lakeman-Lafette: Mast, Ausleger mit Federn, Gewehr waagrecht
    m = (.02, .36, h - .02); t.rod(m, (m[0], m[1], h + .44), .016, None, 9); t.rod((m[0] - .03, m[1], h + .43), (m[0] + .40, m[1] - .10, h + .30), .010, None, 7); t.rod((m[0] - .03, m[1], h + .43), (m[0] - .14, m[1], h + .02), .008, STEEL, 6); t.rod((m[0] + .40, m[1] - .10, h + .30), (m[0] + .36, m[1] - .10, h + .16), .006, STEEL, 6)
    b = V(.20, .26, h + .155); t.rod(b + V(.02, 0, 0), b + V(.62, 0, 0), .011, DARK, 9); t.lathe(b + V(.60, 0, 0), X, [(.012, 0), (.019, .05), (.019, .06), (0, .06)], 10, DARK); t.box(b[0] - .24, b[0] + .06, b[1] - .020, b[1] + .020, b[2] - .030, b[2] + .024, DARK, .005); t.hull([b + V(x, y, z) for x, z in ((-.24, .015), (-.24, -.03), (-.46, -.085), (-.46, .0)) for y in (-.018, .018)], WOOD, .006); t.box(b[0] - .19, b[0] - .16, b[1] - .014, b[1] + .014, b[2] - .11, b[2] - .02, WOOD, .004); t.tube([b + V(-.06, 0, .02), b + V(-.05, 0, .09), b + V(.0, 0, .15)], .017, DARK, 7); t.rod(b + V(.30, 0, .012), b + V(.30, 0, .06), .006, DARK, 6)
    # Blende: Walze zwischen den Wangen, Rohrwiege, Besa daneben
    g = f.rohr; f.meta['gun'] = (.52, 0, .285); g.skin([[(.02 + .160 * math.cos(q), y, .160 * math.sin(q)) for q in np.linspace(-1.9, 1.9, 15)] for y in (-.375, .375)], None, False, True, (True, True)); g.box(.10, .235, -.165, .070, -.105, .105, None, .030); g.bolts((.180, -.30, -.07), (.180, -.30, .07), 2, X, .014); g.bolts((.180, .33, -.07), (.180, .33, .07), 2, X, .014)
    g.lathe((.20, -.048, 0), X, [(.095, 0), (.095, .05), (.080, .075), (.062, .085), (.062, .30), (.054, .315), (.044, .32), (.041, .62), (.0365, 1.16), (.039, 1.165), (.039, 1.24), (.0205, 1.24), (.0205, 1.14), (0, 1.14)], 24); g.lathe((.150, .20, .0), X, [(.070, 0), (.070, .06), (.050, .085), (.030, .085), (.030, .06), (0, .06)], 18); g.lathe((.165, -.26, .045), X, [(.034, 0), (.034, .035), (.022, .036), (.020, .01), (0, .01)], 12, DARK); mg(g, (.17, .20, 0), .27); f.meta['muzzle'] = (1.44, -.048, 0)
def pl_uk_val(): return uk_val('pl_uk_val')
if __name__ == '__main__':
    for F in (uk_val, pl_uk_val): f = F(); f.verschatten(); print(f.schreiben(neun.ORT), f.id)
