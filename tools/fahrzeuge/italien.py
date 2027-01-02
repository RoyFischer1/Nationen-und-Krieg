"""Weitere italienische Fahrzeuge bis 1941: L3 mit längerem Heck (Zwillings-MG, Solothurn, Flammenwerfer), L6/40, M11/39, Semovente 75/18, AB40, Schlepper Breda 41, Geschütze auf Lastwagen"""
from fremd import *
import fremd, cv2
from matilda import _rund
HOLZ = (0.105, 0.080, 0.050, 1); IT = (0.158, 0.137, 0.082, 1); PLANE = (0.150, 0.135, 0.095, 1); TREIB = (0.100, 0.090, 0.056, 1)
def neu(id): f = Fahrzeug(id, IT); f.meta['paint'] = [round(c, 4) for c in IT[:3]]; return f
def felder(k, S, u, v0, v1, n=9): S.bolts((u, v0), (u, v1), n, .012)
# ---------------------------------------------------------------- L3
def l3(id='it_l3', waffe='mg'):
    f = neu(id); tc = .60; w = .19; U = f.paint
    lauf(f, tc, w, [([.56, .31, .05, -.22, -.48, -.74, -1.00], .115, 'scheibe', .82)], (1.17, .55, .25), (-1.42, .36, .19), (), 0, .06, .070, 'band', 17, 'loch', 'speichen')
    for s in (-1, 1):
        y = s * tc
        # Laufwagen: zwei Schwingen mit Blattfeder, obere Holzschiene
        for c in (.31, -.48): f.fest.hull([V(c + a, y + d, z) for a, z in ((-.31, .17), (-.31, .22), (0, .40), (.31, .22), (.31, .17)) for d in (-.030, .030)], None, .008); [f.fest.hull([V(c + a, y + d, z + q * .018) for a, z in ((-.30, .36), (.30, .36), (0, .42)) for d in (-.030, .030) for q in (-.5, .5)], STEEL, .002) for _ in (0,)]
        f.fest.box(-1.10, .95, y - .022, y + .022, .645, .680, WOOD, .004); [f.fest.box(x - .02, x + .02, y - .03, y + .03, .42, .66, None, .004) for x in (.75, .05, -.62)]; f.fest.box(-1.30, .86, s * .485 - .02, s * .485 + .02, .40, .56, DARK, .006)
    k = f.rumpf; hw = .50
    k.prism([(-1.66, .46), (-1.50, .32), (1.04, .29), (1.40, .44), (1.47, .60), (1.06, .79), (-1.62, .79), (-1.72, .62)], -hw, hw, None, .008)
    # Aufbau: niedriger Kasten mit schräger Stirn, links die vorstehende Waffenblende, rechts der Fahrer
    k.hull(spiegel([(.72, .57, .77), (.46, .51, 1.25), (-.50, .54, 1.27), (-.62, .65, .77)]), None, .010); k.hull([(x, y, z) for x, z in ((.95, .79), (.84, 1.19), (.40, 1.245), (.40, .79)) for y in (-.51, .02)], None, .012)
    v = platte_f(k, (.72, .08, .77), (.72, .54, .77), (.46, .3, 1.25)); v.haft = True; v.seh(0, .32, .30, .14, .05); v.bolts((-.20, .05), (.20, .05), 5, .013); v.haft = False
    F = k.frame((.90, -.245, .985), Y, V(-.11, 0, .40)); F.n = norm(V(.40, 0, .11)); [F.bolts((-.23, a), (.23, a), 7, .012) for a in (-.17, .17)]; [F.bolts((a, -.12), (a, .12), 4, .012) for a in (-.235, .235)]
    # Dach: zwei Klappluken nebeneinander
    T = k.frame((-.05, 0, 1.262), X, Y); T.luke(-.36, .30, -.46, -.03, .018); T.luke(-.36, .30, .03, .46, .018)
    # Heck: langes, leicht abfallendes Motordeck mit Lamellen, runder Kühlerdeckel, steile Rückwand mit Klappe
    k.hull(spiegel([(-.58, .52, .78), (-.55, .49, 1.10), (-1.52, .46, .99), (-1.70, .48, .84), (-1.72, .50, .78)]), None, .012); D = k.frame((-1.03, 0, 1.052), V(1, 0, .113), Y); D.n = norm(V(-.113, 0, 1)); D.haft = True; D.gitter(-.20, .34, -.40, -.03, 9, .022); D.gitter(-.20, .34, .03, .40, 9, .022); D.haft = False
    k.lathe((-1.40, 0, .995), V(-.113, 0, 1), [(.17, 0), (.17, .018), (.14, .030), (0, .034)], 26); [k.bolt(V(-1.40 + .15 * math.cos(a), .15 * math.sin(a), 1.012), V(-.113, 0, 1), .010) for a in np.linspace(0, 6.28, 9)[:-1]]
    H = k.frame((-1.705, 0, .72), Y, V(-.02, 0, .3)); H.n = V(-1, 0, 0); H.haft = True; H.luke(-.24, .24, -.10, .10, .016); H.bolts((-.42, .13), (.42, .13), 9, .012); H.haft = False
    for s in (-1, 1):
        S = seite(k, (-.62, s * .65, .77), (.72, s * .57, .77), (0, s * .525, 1.26)); S.bolts((-.58, .05), (.58, .05), 11, .012); S.bolts((-.42, .44), (.42, .44), 8, .012); S.haft = True; S.seh(0, .30, .16, .07, .03); S.haft = False; k.lampe((1.10, s * .36, .97), .075, None, .14, False)
        k.topf((-1.58, s * .56, .86), (-.86, s * .56, .88), .055); k.rod((-.86, s * .56, .88), (-.66, s * .50, .84), .024, RUST, 9); k.box(-.60, -.10, min(s * .60, s * .72), max(s * .60, s * .72), .80, .92, None, .010); schaekel(k, 1.44, s * .36, .56, .036)
    kotfluegel(k, [(-1.72, .50), (-1.56, .66), (1.02, .775), (1.42, .72), (1.52, .55)], .52, tc + w / 2 + .03, loop=f.loop, luft=.05); k.rod((-1.70, 0, .48), (-1.84, 0, .48), .025, STEEL); f.meta['hook'] = [-1.84, .48]; werk(k, .62, .80, .15, .5)
    N = k.frame((1.255, 0, .695), Y, V(-.41, 0, .19)); N.n = norm(V(.19, 0, .41)); N.haft = True; N.luke(-.22, .22, -.12, .12, .014); N.bolts((-.44, -.18), (.44, -.18), 9, .012); N.haft = False
    f.meta['turret'] = (.89, -.245, .995); t = f.turm; t.box(-.03, .035, -.17, .17, -.12, .12, None, .02); g = f.rohr; f.meta['gun'] = (.03, 0, 0); g.ball((0, 0, 0), (.09, .13, .095), None, 18)
    if waffe == 'mg':
        for y in (-.05, .05): mg(g, (.05, y, 0), .48, .020)
        f.meta['muzzle'] = (.53, -.05, 0); f.meta['muzzle2'] = (.53, .05, 0)
    elif waffe == 'solo':
        # Solothurn S-18/1000: langer 20-mm-Lauf mit grosser Mündungsbremse, kleiner Schild
        g.box(.05, .075, -.11, .11, -.10, .12, None, .012); g.lathe((.06, 0, 0), X, [(.036, 0), (.036, .20), (.026, .22), (.022, .50), (.016, 1.02), (.030, 1.03), (.032, 1.19), (.022, 1.20), (.011, 1.20), (.011, 1.12), (0, 1.12)], 16, (.075, .074, .072, .55)); [g.box(1.11 + i * .045, 1.13 + i * .045, -.034, .034, -.034, .034, STEEL, .003) for i in range(3)]; f.meta['muzzle'] = (1.28, 0, 0)
    else:
        # Flammenwerfer: Doppelrohr im Schutzmantel, Zündlampe, Druckbehälter auf dem Heck
        g.lathe((.05, 0, 0), X, [(.055, 0), (.055, .30), (.042, .32), (.040, .74), (.058, .76), (.058, .90), (.040, .92), (.026, .92), (.026, .80), (0, .80)], 18, (.09, .085, .08, .5)); g.rod((.10, .055, .035), (.86, .045, .035), .012, STEEL, 8); g.box(.84, .95, -.02, .02, .058, .10, STEEL, .006); f.meta['muzzle'] = (.97, 0, 0)
        k.lathe((-1.62, -.30, 1.13), Y, [(0, 0), (.09, .01), (.14, .05), (.14, .55), (.09, .59), (0, .60)], 24); [k.box(-1.70, -1.54, y - .018, y + .018, .98, 1.28, STEEL, .004) for y in (-.16, .16)]; k.tube([(-1.62, .30, 1.13), (-1.40, .44, 1.10), (-.60, .47, 1.12), (-.45, .42, 1.27)], .016, DARK, 7)
    f.meta['luke'] = [-.08, .245, .385, .19, 'eine']; f.meta['luke'] = [round(-.08 - .89, 3), round(.245 + .245, 3), .285, .19, 'eine']; f.meta['hatch'] = (-.97, .49, .27); return f
def it_l3(): return l3()
def it_l3s(): return l3('it_l3s', 'solo')
def it_l3f(): return l3('it_l3f', 'flamm')
# ---------------------------------------------------------------- L6/40
def it_l6():
    """L6/40: zwei Laufwagen mit Schwingarmen, hoher Aufbau, Turm mit 20-mm-Breda"""
    f = neu('it_l6'); tc = .80; w = .26; lauf(f, tc, w, [([1.02, .52, -.42, -.92], .235, 'loch', .82)], (1.52, .68, .29), (-1.42, .44, .24), (.62, -.10, -.72), .86, .085, .080, 'band', 19, 'loch', 'speichen'); k = f.rumpf; hw = .64
    for s in (-1, 1):
        y = s * (tc + .01)
        for c in (.77, -.67): f.fest.hull([V(c + a, y + d, z) for a, z in ((-.27, .24), (-.27, .33), (-.08, .52), (.08, .52), (.27, .33), (.27, .24)) for d in (-.040, .040)], None, .012); f.fest.lathe((c, y, .50), Y * s, [(.085, 0), (.085, .07), (.05, .085), (0, .09)], 18)
    k.prism([(-1.78, .50), (-1.52, .34), (1.42, .33), (1.76, .50), (1.86, .68), (1.62, .92), (-1.74, .96), (-1.86, .74)], -hw, hw, None, .012); k.hull(spiegel([(1.10, .90, .96), (.80, .80, 1.42), (-.52, .84, 1.45), (-.66, .94, .96)]), None, .012); k.hull(spiegel([(-.60, .76, .95), (-.56, .72, 1.30), (-1.62, .68, 1.18), (-1.80, .72, .95)]), None, .012)
    v = platte_f(k, (1.10, -.86, .96), (1.10, .86, .96), (.80, 0, 1.42)); v.haft = True; v.seh(.30, .28, .40, .18, .06); v.bolts((-.78, .04), (.78, .04), 14, .014); v.bolts((-.70, .47), (.70, .47), 13, .014); v.haft = False; N = k.frame((1.72, 0, .82), Y, V(-.24, 0, .24)); N.n = norm(V(.24, 0, .24)); N.haft = True; N.luke(-.26, .26, -.11, .13, .016); N.bolts((-.58, .12), (.58, .12), 11, .014); N.haft = False
    for s in (-1, 1):
        S = seite(k, (-.66, s * .94, .96), (1.10, s * .90, .96), (.1, s * .82, 1.44)); S.bolts((-.80, .05), (.80, .05), 14, .014); S.bolts((-.62, .43), (.62, .43), 11, .014); S.haft = True; (S.luke(-.10, .42, .07, .41, .018, 0) if s > 0 else S.seh(0, .28, .20, .09)); S.haft = False; k.lampe((1.18, s * .72, 1.10), .08, None, .14, False); schaekel(k, 1.84, s * .44, .58, .042); kasten(k, -.55, .05, min(s * .82, s * 1.0), max(s * .82, s * 1.0), 1.00, 1.16)
    k.topf((-1.62, .82, 1.10), (-.80, .82, 1.12), .07); D = k.frame((-1.10, 0, 1.245), V(1, 0, .113), Y); D.n = norm(V(-.113, 0, 1)); D.haft = True; D.gitter(-.42, .40, -.56, -.04, 11, .026); D.gitter(-.42, .40, .04, .56, 11, .026); D.haft = False; k.reifen((-1.86, 0, .82), .30, .13, None, (1, 0, 0)); kotfluegel(k, [(-1.86, .62), (-1.66, .84), (1.30, .96), (1.72, .96), (1.88, .80)], .66, tc + w / 2 + .03, loop=f.loop)
    t = f.turm; f.meta['turret'] = (.10, -.10, 1.455); h = .50; pl_ = [(.52, .34), (.30, .54), (-.30, .54), (-.60, .34), (-.60, -.34), (-.30, -.54), (.30, -.54), (.52, -.34)]; t.lathe((0, 0, -.03), Z, [(.52, 0), (.52, .05)], 36, DARK); t.loft(pl_, [(.0, 1.0), (.03, 1.0), (h, .84)], cap=(True, True)); U = t.frame((-.10, 0, h), X, Y); U.haft = True; U.bolts((-.36, -.36), (.30, -.36), 6, .012); U.bolts((-.36, .36), (.30, .36), 6, .012); U.haft = False
    for s in (-1, 1): Q = quer(t.frame((0, s * .50, .25), X * -s, V(0, -s * .09, .5)), s); Q.haft = True; Q.seh(0, .05, .17, .08, .035); Q.bolts((-.26, -.19), (.26, -.19), 6, .014); Q.bolts((-.22, .20), (.22, .20), 5, .014); Q.haft = False
    f.meta['hatch'] = (-.16, .0, h); f.meta['luke'] = [-.16, 0, h + .006, .24, 'eine']; t.lathe((.22, -.22, h), Z, [(.045, 0), (.045, .08), (.03, .10), (0, .10)], 12); g = f.rohr; f.meta['gun'] = (.50, .0, .25); g.skin([[(.0 + .13 * math.cos(q), y, .15 * math.sin(q)) for q in np.linspace(-1.6, 1.6, 11)] for y in (-.24, .24)], None, False, True, (True, True)); g.lathe((.10, .02, 0), X, [(.060, 0), (.060, .05), (.040, .07), (.036, .30), (.022, .32), (.018, 1.06), (.028, 1.07), (.028, 1.16), (.012, 1.16), (0, 1.10)], 16); mg(g, (.10, -.13, 0), .34, .020); f.meta['muzzle'] = (1.26, .02, 0); t.antenne((-.46, .30, h - .06), 1.5); return f
# ---------------------------------------------------------------- Fahrgestell der M-Reihe
def _m(id):
    f = fremd._m13(id, False); f.id = f.meta['id'] = id; f.paint = IT; f.meta['paint'] = [round(c, 4) for c in IT[:3]]
    for q in [f.rumpf, f.fest] + [p[1] for p in f.parts]: q.c = [np.where(np.abs(c - np.array(ITG)).max(1, keepdims=True) < .004, np.array(IT), c) for c in q.c]; q.paint = IT; q._b = None
    f.turm = Kit(IT); f.rohr = Kit(IT); f.rumpf.mgs = []; return f
def it_m11():
    """M11/39: 37-mm-Kanone rechts im Aufbau, links versetztes Türmchen mit Zwillings-MG"""
    f = neu('it_m11'); tc = .88; w = .26; lauf(f, tc, w, [([1.22, .86, .50, .14, -.50, -.86, -1.22, -1.58], .175, 'scheibe', .82)], (1.88, .72, .32), (-2.02, .52, .27), (.90, -.05, -1.0), .93, .095, .085, 'band', 20, 'speichen', 'speichen'); k = f.rumpf; hw = .70
    for s in (-1, 1):
        for c in (.68, -1.04): y = s * (tc + .02); [f.fest.hull([V(c + e * .36 + a, y + d, z) for a, z in ((-.19, .19), (-.19, .28), (.19, .28), (.19, .19), (0, .40)) for d in (-.033, .033)], None, .010) for e in (-1, 1)]; f.fest.hull([V(c + a, y + d, z) for a, z in ((-.38, .36), (-.34, .44), (.34, .44), (.38, .36), (.10, .66), (-.10, .66)) for d in (-.042, .042)], None, .012); f.fest.hull([V(c + a, y + d, z + q * .022) for a, z in ((-.60, .57), (.60, .57), (0, .65)) for d in (-.042, .042) for q in (-.4, .4)], STEEL, .002)
    k.prism([(-2.10, .40), (1.62, .36), (2.16, .54), (2.28, .73), (2.10, .96), (1.20, 1.04), (-2.18, 1.04), (-2.30, .68)], -hw, hw, None, .012); k.hull(spiegel([(1.34, .92, 1.04), (.92, .82, 1.62), (-.52, .84, 1.64), (-.66, .98, 1.04)]), None, .012); k.hull(spiegel([(-.58, .80, 1.04), (-.56, .76, 1.38), (-2.06, .70, 1.24), (-2.20, .76, 1.03)]), None, .012)
    v = platte_f(k, (1.34, -.90, 1.04), (1.34, .90, 1.04), (.92, 0, 1.62)); v.haft = True; v.seh(-.42, .40, .34, .16, .055); v.bolts((-.82, .04), (.82, .04), 14, .015); v.bolts((-.72, .66), (.72, .66), 13, .015); v.haft = False
    f.meta['turret'] = (1.14, .44, 1.36); f.meta['gun'] = (0, 0, 0); f.turm.lathe((0, 0, 0), Z, [(.05, -.05), (.05, .05)], 8, DARK); g = f.rohr; k.lathe((1.10, .44, 1.34), V(.81, 0, .58), [(.26, 0), (.25, .05), (.20, .11), (.14, .13)], 26); g.ball((.03, 0, 0), (.15, .17, .16), None, 20); g.lathe((.10, 0, 0), X, [(.075, 0), (.070, .10), (.044, .13), (.040, .42), (.030, .44), (.027, 1.02), (.034, 1.03), (.034, 1.09), (.019, 1.09), (0, 1.02)], 18); f.meta['muzzle'] = (1.19, 0, 0)
    # Türmchen links hinten, starr mit dem Aufbau gezeichnet: die Hauptwaffe sitzt im Aufbau
    tx, ty, tz = .02, -.24, 1.635; pl_ = [(tx + a * .50, ty + b * .46) for a, b in ((.92, .42), (.42, .92), (-.42, .92), (-.92, .42), (-.92, -.42), (-.42, -.92), (.42, -.92), (.92, -.42))]; k.loft(pl_, [(tz, 1.0), (tz + .03, 1.0), (tz + .46, .86)], cap=(False, True)); k.box(tx + .44, tx + .54, ty - .16, ty + .16, tz + .10, tz + .34, None, .02); mg(k, (tx + .53, ty - .05, tz + .22), .36, .020); mg(k, (tx + .53, ty + .05, tz + .22), .36, .020); [k.rod((tx + .1, ty + s * .22, tz + .45), (tx + .1, ty + s * .22, tz + .55), .03, None, 10) for s in (-1, 1)]
    for s in (-1, 1): S = seite(k, (-.66, s * .98, 1.04), (1.34, s * .92, 1.04), (.2, s * .83, 1.63)); S.bolts((-.90, .05), (.90, .05), 15, .015); S.bolts((-.66, .54), (.66, .54), 12, .015); S.haft = True; (S.luke(-.14, .42, .07, .49, .02, 0) if s < 0 else S.seh(0, .34, .22, .10)); S.haft = False; k.lampe((1.40, s * .78, 1.22), .085, None, .15, False); schaekel(k, 2.24, s * .48, .60, .045); k.topf((-2.05, s * .88, 1.20), (-1.0, s * .88, 1.22), .07)
    kotfluegel(k, [(-2.36, .70), (-2.18, .88), (1.40, 1.05), (2.10, 1.05), (2.30, .90)], .72, tc + w / 2 + .03, loop=f.loop); D = k.frame((-1.34, 0, 1.315), V(1, 0, .0933), Y); D.n = norm(V(-.0933, 0, 1)); D.haft = True; D.gitter(-.60, .56, -.62, -.05, 11); D.gitter(-.60, .56, .05, .62, 11); D.haft = False; werk(k, .88, 1.08, -.5, .8)
    f.meta['luke'] = [round(tx - .02 - 1.14, 3), round(ty - .44, 3), round(tz + .466 - 1.36, 3), .22, 'eine']; f.meta['hatch'] = (tx - .02 - 1.14, ty - .44, tz + .46 - 1.36); return f
def it_semo():
    """Semovente da 75/18: M40-Fahrgestell mit niedrigem Kasten und kurzer Haubitze"""
    f = _m('it_semo'); q = f.rumpf; q._b = None; P, N, C = q.get(); T = P.reshape(-1, 3, 3).mean(1); weg = (T[:, 2] > 1.11) & (T[:, 0] > -.72); ix = np.arange(len(P)).reshape(-1, 3)[~weg].reshape(-1); f.rumpf = k = Kit(IT).add(P[ix], N[ix], C[ix]); k.mgs = []
    k.hull(spiegel([(1.52, 1.08, 1.08), (1.10, 1.00, 1.74), (-.86, 1.00, 1.76), (-1.00, 1.08, 1.08)]), None, .014); v = platte_f(k, (1.52, -1.04, 1.08), (1.52, 1.04, 1.08), (1.10, 0, 1.74)); v.haft = True; v.seh(-.66, .48, .38, .17, .06); v.bolts((-.98, .05), (.98, .05), 16, .017); v.bolts((-.92, .74), (.92, .74), 15, .017); [v.bolts((s * .99, .12), (s * .94, .68), 6, .017) for s in (-1, 1)]; v.haft = False
    for s in (-1, 1): S = seite(k, (-1.0, s * 1.08, 1.08), (1.52, s * 1.08, 1.08), (.2, s * 1.0, 1.75)); S.bolts((-1.15, .05), (1.15, .05), 19, .017); S.bolts((-.90, .62), (.90, .62), 15, .017); S.haft = True; S.seh(-s * .55, .42, .22, .10); S.haft = False; k.lampe((1.62, s * .90, 1.26), .09, None, .16, False); kasten(k, -.9, -.2, min(s * 1.0, s * 1.16), max(s * 1.0, s * 1.16), 1.12, 1.32)
    T = k.frame((.05, 0, 1.752), X, Y); T.haft = True; T.luke(-.70, -.10, -.80, .80, .02, 1); T.luke(.10, .62, -.80, -.20, .02); T.bolts((-.85, -.94), (.95, -.94), 13, .015); T.bolts((-.85, .94), (.95, .94), 13, .015); T.haft = False; k.lathe((.78, .55, 1.75), Z, [(.07, 0), (.07, .10), (.05, .13), (0, .13)], 14); k.antenne((-.92, -.90, 1.70), 2.0)
    # Kugelblende mit Haubitze 75/18 und gelochter Mündungsbremse
    f.meta['turret'] = (1.22, .10, 1.42); f.meta['gun'] = (0, 0, 0); f.turm.lathe((0, 0, 0), Z, [(.05, -.05), (.05, .05)], 8, DARK); k.lathe((1.18, .10, 1.40), V(.90, 0, .42), [(.42, 0), (.42, .06), (.36, .12), (.28, .15)], 34); [k.bolt(V(1.235, .10, 1.426) + V(-.42 * math.sin(a), 0, .90 * math.sin(a)) * .39 + Y * math.cos(a) * .39, V(.9, 0, .42), .016) for a in np.linspace(0, 6.283, 13)[:-1]]
    g = f.rohr; g.ball((.06, 0, 0), (.27, .28, .27), None, 26); g.box(.25, .62, -.10, .10, -.17, -.02, None, .025); g.box(.25, .52, -.085, .085, .03, .13, None, .02); g.lathe((.22, 0, 0), X, [(.110, 0), (.100, .16), (.070, .18), (.064, .62), (.054, .64), (.050, 1.00), (.074, 1.01), (.076, 1.32), (.040, 1.33), (.040, 1.10), (0, 1.10)], 22)
    for i in range(4):
        for a in np.linspace(0, 6.283, 9)[:-1]: g.lathe(V(1.27 + i * .065, .0745 * math.cos(a), .0745 * math.sin(a)), V(0, math.cos(a), math.sin(a)), [(.016, 0), (.016, .003), (0, .003)], 8, BLACK)
    f.meta['muzzle'] = (1.55, 0, 0); f.meta['luke'] = [-.62 - 1.0, .40 - .10, .345, .24, 'eine']; f.meta['luke'] = [round(-.34 - 1.22, 3), .30, .345, .24, 'eine']; f.meta['hatch'] = (-1.56, .30, .33); return f
def it_ab40():
    """AB40: wie AB41, im Turm aber zwei 8-mm-MG"""
    f = fremd.it_ab41(); f.id = f.meta['id'] = 'it_ab40'; f.rohr = Kit(f.paint); g = f.rohr; g.skin([[(.0 + .12 * math.cos(q), y, .14 * math.sin(q)) for q in np.linspace(-1.6, 1.6, 11)] for y in (-.22, .22)], None, False, True, (True, True)); [mg(g, (.09, y, .0), .44, .021) for y in (-.07, .07)]; f.meta['muzzle'] = (.53, -.07, 0); f.meta['muzzle2'] = (.53, .07, 0); return f
# ---------------------------------------------------------------- Lastwagen
def rahmen(f, k, x0, x1, z, b=.40): [k.box(x0, x1, s * b - .045, s * b + .045, z - .11, z + .07, DARK, .008) for s in (-1, 1)]; [k.box(x - .05, x + .05, -b, b, z - .07, z + .03, DARK, .006) for x in np.linspace(x0 + .1, x1 - .2, 5)]
def achse(k, x, r, y): k.rod((x, -y, r), (x, y, r), .055, DARK, 10); k.ball((x, 0, r), (.17, .15, .16), DARK, 14); [k.hull([V(x + a, s * .40 + d, z) for a, z in ((-.52, r + .20), (-.52, r + .16), (0, r + .06), (.52, r + .16), (.52, r + .20)) for d in (-.04, .04)], STEEL, .004) for s in (-1, 1)]
def schutz(k, x, r, y0, y1, a0=20, a1=165, n=9):
    p = [(x + math.cos(math.radians(a)) * (r + .11), r + .06 + math.sin(math.radians(a)) * (r + .11)) for a in np.linspace(a0, a1, n)]
    for s in (-1, 1): [k.sheet((a[0], s * y0, a[1]), (b[0], s * y0, b[1]), (b[0], s * y1, b[1]), (a[0], s * y1, a[1]), .016) for a, b in zip(p, p[1:])]
def lancia(id, bett=True, dach=True):
    """Lancia 3Ro: hoher runder Kühler, kurze Haube, gerades Fahrerhaus, Zwillingsreifen hinten"""
    f = neu(id); f.meta['tracked'] = False; k = f.rumpf; r = .52; rad4(f, r, .24, (2.28, -1.92), 1.88, (1,), .56, 8); rahmen(f, k, -3.35, 3.05, .84, .42); achse(k, 2.28, r, .8); achse(k, -1.92, r, .7)
    # Haube, Kühler mit Rippen, Kotflügel, Stossstange, Trittbrett
    k.hull([(x, y, z) for x, b, z0, z1 in ((3.02, .36, .92, 1.62), (1.80, .60, .90, 1.80)) for y in (-b, b) for z in (z0, z1)], None, .05); k.skin([[(x, y * e, 1.28 + (z - 1.28) * e) for y, z in _rund([(-.36, .84), (.36, .84), (.40, 1.52), (.24, 1.74), (-.24, 1.74), (-.40, 1.52)], .10, 4)] for x, e in ((3.0, 1.0), (3.12, 1.0), (3.14, .94))], None, True, True, (True, True)); G = k.frame((3.142, 0, 1.26), Y, Z); G.n = V(1, 0, 0); G.box(-.30, .30, -.36, .34, 0, .004, BLACK, 0); [G.box(-.30 + i * .05 - .006, -.30 + i * .05 + .006, -.36, .34, .0, .018, None, .002) for i in range(13)]; k.lathe((3.07, 0, 1.73), Z, [(.05, 0), (.05, .05), (.03, .07), (0, .07)], 12)
    for s in (-1, 1): L = quer(k.frame((2.42, s * .487, 1.30), V(-s * 1.22, .0, 0) + V(0, .24 * 1, 0) * 1, Z), s); L.n = norm(V(.19, s, 0)); L.gitter(-.42, .42, -.22, .14, 9, .016); k.lampe((2.98, s * .62, 1.16), .11, None, .14, False)
    schutz(k, 2.28, r, .66, 1.12, 5, 170, 10); k.box(3.16, 3.24, -1.02, 1.02, .66, .82, None, .015); [k.box(3.0, 3.18, s * .42 - .04, s * .42 + .04, .70, .80, DARK, .005) for s in (-1, 1)]; [k.box(.72, 1.66, min(s * .72, s * 1.10), max(s * .72, s * 1.10), .60, .64, None, .008) for s in (-1, 1)]
    # Fahrerhaus: unten Blech, oben Pfosten; Dach aus Blech oder umgelegtes Verdeck
    k.box(.70, 1.80, -.98, .98, .92, 1.52, None, .03); k.box(.70, .76, -.98, .98, 1.50, 2.28 if dach else 1.72, None, .012); W = k.frame((1.78, 0, 1.52), Y, V(-.10, 0, .74)); W.n = norm(V(.74, 0, .10))
    for s in (-1, 1):
        W.box(s * .47 - .43, s * .47 + .43, .04, .62, 0, .008, GLASS, 0); W.rahmen(s * .47 - .45, s * .47 + .45, .02, .64, .030, .020); S = quer(k.frame((1.26, s * .982, 1.20), X * -s, Z), s); S.rahmen(-.40, .42, -.26, .30, .014, .010); S.box(-.03, .10, .10, .125, .01, .035, STEEL, .003)
        if dach: S.box(-.42, .38, .36, .98, -.04, -.03, GLASS, 0); [k.box(x - .03, x + .03, min(s * .92, s * .98), max(s * .92, s * .98), 1.50, 2.28, None, .006) for x in (.74, 1.70)]
    if dach: k.hull([(x, y, z) for x, z, b in ((1.86, 2.24, .96), (1.70, 2.36, .92), (.68, 2.38, .92), (.66, 2.24, .98)) for y in (-b, b)], None, .04)
    else: k.skin([[(.66 + .10 * math.cos(a), y, 1.78 + .085 * math.sin(a)) for a in np.linspace(0, 6.283, 13)[:-1]] for y in (-.95, -.90, .90, .95)], PLANE, True, True, (True, True)); [k.box(1.02, 1.42, y - .30, y + .30, 1.36, 1.50, LEATHER, .04) for y in (-.45, .45)]; k.lathe((1.60, .45, 1.66), V(-.75, 0, .66), [(.19, 0), (.205, .012), (.19, .024), (.178, .012), (.19, 0)], 22, DARK)
    [k.box(-.9, -.2, min(s * .55, s * .92), max(s * .55, s * .92), .62, .98, None, .02) for s in (-1, 1)]; k.reifen((.42, 0, 1.46), r * .96, .22, None, (1, 0, 0)) if dach else None; k.rod((-3.35, 0, .82), (-3.55, 0, .82), .04, STEEL); f.meta['hook'] = [-3.55, .82]
    schutz(k, -1.92, r, .62, 1.14, 20, 160, 8) if not bett else None; f.meta['open'] = True; f.meta['seats'] = [[1.18, .45, 1.50]]; return f, k
def breda90(g, L=4.72, r=.052):
    """90/53: Rohr mit Vorholer und Bremse"""
    g.lathe((-1.10, 0, 0), X, [(0, 0), (.15, .0), (.17, .04), (.17, .36), (.125, .38), (.120, 1.60), (.100, 1.62), (.092, 3.0), (r * 1.25, 4.2), (r, L - .10), (r * 1.25, L - .09), (r * 1.25, L), (r * .9, L), (r * .9, L - .2), (0, L - .2)], 26); g.box(-1.22, -.86, -.17, .17, -.17, .17, STEEL, .025); g.lathe((-.70, 0, -.24), X, [(0, 0), (.085, .01), (.085, 1.75), (.06, 1.80), (0, 1.80)], 18); g.lathe((-.70, 0, .23), X, [(0, 0), (.075, .01), (.075, 1.45), (.05, 1.50), (0, 1.50)], 18); [g.box(x - .05, x + .05, -.13, .13, -.32, .31, None, .02) for x in (-.55, .15, .75)]; return L - 1.10
def it_ac90():
    """Autocannone da 90/53 auf Lancia 3Ro"""
    f, k = lancia('it_ac90', True, False); z = 1.12
    # niedrige Stahlplattform mit klappbaren Seiten, vier Stützspindeln
    k.box(-3.45, .56, -1.12, 1.12, z - .10, z, None, .012); [k.box(x - .05, x + .05, -1.10, 1.10, z - .20, z - .08, DARK, .008) for x in (-3.1, -2.4, -1.4, -.6, .2)]
    for s in (-1, 1):
        for x in (-3.15, .20): k.box(x - .06, x + .06, min(s * .8, s * 1.22), max(s * .8, s * 1.22), z - .24, z - .12, None, .012); k.rod((x, s * 1.20, z - .02), (x, s * 1.20, .42), .038, STEEL, 12); k.lathe((x, s * 1.20, .36), Z, [(.13, 0), (.13, .03), (.05, .06), (0, .06)], 16)
        for a, b in ((-3.40, -2.16), (-2.12, -.86), (-.82, .50)): k.box(a, b, min(s * 1.10, s * 1.135), max(s * 1.10, s * 1.135), z - .46, z - .02, None, .008); T = quer(k.frame(((a + b) / 2, s * 1.136, z - .24), X * -s, Z), s); T.bolts((-.5, .16), (.5, .16), 6, .012); T.box(-.42, .42, -.03, .03, 0, .014, None, .004)
    kasten(k, .14, .52, -.98, .98, z, z + .34); k.lathe((-1.30, 0, z - .02), Z, [(.62, 0), (.62, .05), (.56, .08), (0, .08)], 34)
    f.meta['turret'] = (-1.30, 0, z + .04); t = f.turm; t.lathe((0, 0, 0), Z, [(.46, 0), (.46, .10), (.32, .20), (.27, .62), (.30, .66), (0, .66)], 30); [t.prism([(-.34, .58), (.26, .58), (.20, 1.12), (-.14, 1.14)], min(s * .19, s * .23), max(s * .19, s * .23), None, .012) for s in (-1, 1)]
    for s in (-1, 1): t.lathe((-.10, s * .24, .62), Y * s, [(.19, 0), (.205, .012), (.19, .024), (.178, .012), (.19, 0)], 22, STEEL); [t.rod((-.10, s * .255, .62), (-.10 + .19 * math.cos(a), s * .255, .62 + .19 * math.sin(a)), .010, STEEL, 6) for a in (0, 2.09, 4.19)]; t.box(-.62, -.34, s * .42 - .15, s * .42 + .15, .46, .50, LEATHER, .02); t.rod((-.48, s * .42, .46), (-.20, s * .20, .30), .024, None, 8)
    f.meta['gun'] = (0, 0, 1.06); f.meta['muzzle'] = (breda90(f.rohr), 0, 0); f.meta['hatch'] = (-.80, -.52, 1.0); f.meta['half'] = 3.4; return f
def it_ac20():
    """20/65 Breda auf SPA 38R: leichter Lastwagen mit Flak auf der Pritsche"""
    f = neu('it_ac20'); f.meta['tracked'] = False; k = f.rumpf; r = .44; rad4(f, r, .20, (1.72, -1.42), 1.62, (1,), .58, 6); rahmen(f, k, -2.55, 2.25, .72, .38); achse(k, 1.72, r, .7); achse(k, -1.42, r, .6)
    k.hull([(x, y, z) for x, b, z0, z1 in ((2.28, .32, .76, 1.36), (1.20, .52, .74, 1.50)) for y in (-b, b) for z in (z0, z1)], None, .05); G = k.frame((2.285, 0, 1.06), Y, Z); G.n = V(1, 0, 0); G.rahmen(-.29, .29, -.29, .30, .035, .03); G.box(-.27, .27, -.27, .28, 0, .004, BLACK, 0); [G.box(-.26 + i * .052 - .006, -.26 + i * .052 + .006, -.27, .28, 0, .016, None, .002) for i in range(11)]
    for s in (-1, 1): k.lampe((2.24, s * .56, 1.02), .10, None, .14, False); L = quer(k.frame((1.72, s * .425, 1.10), V(-s * 1.08, .20, 0), Z), s); L.n = norm(V(.18, s, 0)); L.gitter(-.34, .34, -.16, .12, 8, .014)
    schutz(k, 1.72, r, .56, .98, 5, 170, 9); k.box(2.36, 2.43, -.88, .88, .56, .68, None, .012); [k.box(.36, 1.18, min(s * .60, s * .96), max(s * .60, s * .96), .50, .54, None, .008) for s in (-1, 1)]
    k.box(.34, 1.20, -.84, .84, .76, 1.24, None, .03); k.box(.34, .40, -.84, .84, 1.20, 1.50, None, .01); W = k.frame((1.19, 0, 1.24), Y, V(-.08, 0, .54)); W.n = norm(V(.54, 0, .08)); [(W.box(s * .40 - .37, s * .40 + .37, .03, .46, 0, .008, GLASS, 0), W.rahmen(s * .40 - .39, s * .40 + .39, .01, .48, .026, .018)) for s in (-1, 1)]; [k.box(.56, .92, y - .27, y + .27, 1.10, 1.22, LEATHER, .04) for y in (-.40, .40)]; k.lathe((1.02, .40, 1.36), V(-.75, 0, .66), [(.18, 0), (.195, .012), (.18, .024), (.168, .012), (.18, 0)], 22, DARK)
    z = 1.02; k.box(-2.55, .28, -.98, .98, z - .08, z, HOLZ, .01); [k.box(x - .05, x + .05, -.94, .94, z - .18, z - .07, DARK, .006) for x in (-2.3, -1.5, -.7, .1)]
    for s in (-1, 1): k.box(-2.53, .26, min(s * .955, s * .985), max(s * .955, s * .985), z - .34, z - .03, HOLZ, .006); [k.box(x - .03, x + .03, min(s * .98, s * 1.0), max(s * .98, s * 1.0), z - .36, z + .02, STEEL, .003) for x in (-2.4, -1.6, -.8, .1)]
    kasten(k, -.12, .24, -.86, -.10, z, z + .30, TREIB); kasten(k, -.12, .24, .10, .86, z, z + .30, TREIB); [k.lathe((-2.2, y, z), Z, [(.10, 0), (.10, .32), (.08, .36), (0, .36)], 14, TREIB) for y in (-.72, .72)]
    f.meta['turret'] = (-1.20, 0, z); t = f.turm; [t.rod((0, 0, .34), (.62 * math.cos(a), .62 * math.sin(a), .03), .030, None, 9) for a in (0, 2.09, 4.19)]; t.lathe((0, 0, .02), Z, [(.20, 0), (.20, .05), (.12, .30), (.12, .52), (0, .52)], 22); [t.prism([(-.18, .46), (.16, .46), (.10, .88), (-.08, .88)], min(s * .10, s * .125), max(s * .10, s * .125), None, .008) for s in (-1, 1)]; t.box(-.72, -.44, -.17, .17, .42, .46, LEATHER, .02); t.rod((-.58, 0, .42), (-.05, 0, .26), .026, None, 9)
    f.meta['gun'] = (0, 0, .82); g = f.rohr; g.box(-.52, .36, -.055, .055, -.075, .075, DARK, .014); g.lathe((.34, 0, 0), X, [(.036, 0), (.034, .22), (.024, .24), (.020, 1.10), (.034, 1.24), (.034, 1.28), (.012, 1.28), (0, 1.2)], 16, DARK); g.box(-.10, .10, -.30, -.05, .0, .05, TREIB, .004); g.rod((.02, .12, .06), (.02, .12, .22), .010, STEEL, 6); g.lathe((.02, .12, .27), X, [(.055, 0), (.062, .005), (.055, .01), (.05, .005), (.055, 0)], 18, STEEL); f.meta['muzzle'] = (1.62, 0, 0); f.meta['hatch'] = (-.70, .42, 1.02); f.meta['open'] = True; f.meta['seats'] = [[.72, .40, 1.22]]; f.meta['hook'] = [-2.7, .70]; return f
def it_ac65():
    """65/17 auf erbeutetem Morris CS8: kleine offene Haubitze auf der Pritsche hinter eigenem Schild"""
    f = it_ac20(); f.id = f.meta['id'] = 'it_ac65'; f.turm = t = Kit(IT); f.rohr = g = Kit(IT); z = 1.02; f.meta['turret'] = (-1.10, 0, z); t.lathe((0, 0, 0), Z, [(.66, 0), (.66, .05), (.60, .07), (0, .07)], 32); [t.prism([(-1.05, .06), (.30, .06), (.30, .34), (.10, .52), (-.16, .52), (-.40, .24), (-1.05, .15)], min(s * .24, s * .30), max(s * .24, s * .30), None, .010) for s in (-1, 1)]
    for s in (-1, 1): t.prism([(.24, .20), (.30, .20), (.16, 1.12), (.10, 1.12)], min(s * .10, s * .58), max(s * .10, s * .58), None, .006); t.bolts((.255, s * .53, .30), (.165, s * .53, 1.05), 7, V(1, 0, .15), .012)
    t.prism([(.24, .20), (.30, .20), (.27, .42), (.21, .42)], -.12, .12, None, .004); t.prism([(.15, .86), (.21, .86), (.16, 1.12), (.10, 1.12)], -.12, .12, None, .004); f.meta['gun'] = (0, 0, .62); g.lathe((-.34, 0, 0), X, [(0, 0), (.085, 0), (.085, .30), (.062, .32), (.056, 1.14), (.064, 1.15), (.064, 1.22), (.034, 1.22), (0, 1.1)], 20); g.box(-.42, -.24, -.10, .10, -.09, .09, STEEL, .015); g.box(-.20, .62, -.075, .075, -.17, -.06, None, .02); f.meta['muzzle'] = (.88, 0, 0); f.meta['hatch'] = (-.62, .40, 1.02); return f
def it_breda():
    """Breda 41: schwerer Allradschlepper mit langer Haube, zwei Sitzreihen, Kasten mit Plane und Seilwinde"""
    f = neu('it_breda'); f.meta['tracked'] = False; k = f.rumpf; r = .60; rad4(f, r, .28, (1.55, -1.45), 1.86, (1,), .54, 10); rahmen(f, k, -2.50, 2.45, .96, .44); achse(k, 1.55, r, .8); achse(k, -1.45, r, .7)
    k.hull([(x, y, z) for x, b, z0, z1 in ((2.42, .46, .98, 1.78), (1.02, .66, .96, 1.94)) for y in (-b, b) for z in (z0, z1)], None, .06); G = k.frame((2.43, 0, 1.38), Y, Z); G.n = V(1, 0, 0); G.box(-.44, .44, -.42, .44, -.02, .05, None, .04); G.box(-.36, .36, -.34, .36, .05, .055, BLACK, 0); [G.box(-.36 + i * .06 - .008, -.36 + i * .06 + .008, -.34, .36, .05, .072, None, .003) for i in range(13)]; k.lathe((2.36, 0, 1.80), Z, [(.05, 0), (.05, .05), (0, .07)], 12)
    for s in (-1, 1): L = quer(k.frame((1.72, s * .575, 1.42), V(-s * 1.40, .20, 0), Z), s); L.n = norm(V(.14, s, 0)); L.gitter(-.46, .46, -.22, .20, 10, .018); k.lampe((2.36, s * .70, 1.24), .12, None, .16, False)
    schutz(k, 1.55, r, .64, 1.16, 5, 170, 10); schutz(k, -1.45, r, .60, 1.18, 15, 165, 9); k.box(2.50, 2.60, -1.08, 1.08, .72, .90, None, .018); [k.box(.10, .90, min(s * .72, s * 1.12), max(s * .72, s * 1.12), .66, .70, None, .008) for s in (-1, 1)]
    # Aufbau: offener Mannschaftsteil mit Türausschnitten, hinten Kasten, Verdeck auf Spriegeln
    k.box(-.92, 1.02, -1.02, 1.02, .98, 1.10, None, .02); k.box(.94, 1.02, -1.0, 1.0, 1.08, 1.72, None, .015); k.box(-2.48, -.86, -1.06, 1.06, 1.36, 1.44, None, .012)
    for s in (-1, 1):
        for a, b in ((-.92, -.76), (.02, .16)): k.box(a, b, min(s * .97, s * 1.02), max(s * .97, s * 1.02), 1.08, 1.70, None, .008)
        k.box(-.80, .06, min(s * .97, s * 1.015), max(s * .97, s * 1.015), 1.08, 1.42, None, .010); k.box(.10, .98, min(s * .97, s * 1.015), max(s * .97, s * 1.015), 1.08, 1.42, None, .010); k.box(-2.48, -.86, min(s * 1.02, s * 1.06), max(s * 1.02, s * 1.06), 1.42, 1.94, None, .010); S = quer(k.frame((-1.67, s * 1.062, 1.68), X * -s, Z), s); [S.box(q - .025, q + .025, -.25, .25, 0, .018, None, .004) for q in (-.70, -.23, .23, .70)]
    k.box(-2.50, -2.44, -1.06, 1.06, 1.42, 1.94, None, .010); k.box(-.92, -.86, -1.02, 1.02, 1.08, 1.94, None, .010); [(k.box(x - .22, x + .22, -.88, .88, 1.36, 1.48, LEATHER, .04), k.box(x - .30, x - .20, -.88, .88, 1.46, 1.86, LEATHER, .03), k.box(x - .20, x + .16, -.86, .86, 1.10, 1.36, DARK, .01)) for x in (.52, -.44)]
    W = k.frame((.99, 0, 1.72), Y, V(-.12, 0, .60)); W.n = norm(V(.60, 0, .12)); [(W.box(s * .47 - .44, s * .47 + .44, .03, .56, 0, .008, GLASS, 0), W.rahmen(s * .47 - .46, s * .47 + .46, .01, .58, .030, .020)) for s in (-1, 1)]; k.lathe((.82, .48, 1.80), V(-.72, 0, .70), [(.21, 0), (.225, .014), (.21, .028), (.196, .014), (.21, 0)], 24, DARK)
    # Verdeck: durchhängende Plane über vier Spriegeln, hinten geschlossen
    xs = np.linspace(.86, -2.50, 17); ring = []
    for i, x in enumerate(xs): d = .035 * (1 - math.cos(i % 4 / 4 * 6.283)) / 2; ring.append([(x, y, z - d * (1 if z > 2.0 else .3)) for y, z in [(-1.04, 1.93), (-1.03, 2.16), (-.96, 2.36), (-.74, 2.46), (-.36, 2.50), (0, 2.51), (.36, 2.50), (.74, 2.46), (.96, 2.36), (1.03, 2.16), (1.04, 1.93)]])
    k.skin(ring, PLANE, False, True, (False, False), 60); k.skin([[(x, y * .985, z - .02) for x, y, z in q] for q in ring], shade(PLANE, .55), False, True, (False, False), 60, innen=True); k.quad((-2.50, -1.04, 1.93), (-2.50, 1.04, 1.93), (-2.50, .96, 2.38), (-2.50, -.96, 2.38), V(-1, 0, 0), PLANE); [k.rod((x, s * 1.0, 1.44), (x, s * 1.0, 2.20), .018, STEEL, 7) for x in (.84, .02, -.84) for s in (-1, 1)]
    k.reifen((-.98, .0, 1.12), .01, .01) if False else None; k.lathe((-2.40, -.30, 1.10), Y, [(.13, 0), (.13, .04), (.08, .05), (.08, .55), (.13, .56), (.13, .60)], 20, STEEL); k.rod((-2.50, 0, .92), (-2.78, 0, .92), .05, STEEL); k.lathe((-2.78, 0, .86), Z, [(.07, 0), (.07, .12), (0, .13)], 12, STEEL); f.meta['hook'] = [-2.78, .92]; f.meta['open'] = True
    f.meta['seats'] = [[.55, .48, 1.50], [.55, -.48, 1.50]] + [[-.42, y, 1.50] for y in (.56, 0, -.56)] + [[-1.30 - .55 * i, s * .70, 1.52, 1.571 * -s] for i in range(2) for s in (-1, 1)]; return f
ALLE = [it_ab40]  # L3, L6, M11, Semovente und Breda stehen in italien2.py
if __name__ == '__main__':
    import sys; ims = []
    for fn in ALLE:
        if len(sys.argv) > 1 and fn.__name__ not in sys.argv: continue
        f = fn(); f.verschatten(); print(f.id, f.schreiben(neun.ORT), f.meta.get('half'), f.meta.get('muzzle'), flush=True); L = max(abs(e) for e in f.szene()[0][:, 0]); ims += [cv2.putText(np.ascontiguousarray(f.bild(None, yaw=y, pitch=p, dist=max(5.2, L * 3.1), W=760, H=500, fov=30)), f.id, (10, 30), 0, .8, (0, 0, 160), 2) for y, p in ((-.62, .22), (2.55, .35))]
    while len(ims) % 4: ims.append(np.full_like(ims[0], 230))
    for s in range(0, len(ims), 12): cv2.imwrite('/tmp/it%d.jpg' % (s // 12), np.concatenate([np.concatenate(ims[i:i + 4], 1) for i in range(s, min(len(ims), s + 12), 4)], 0))
