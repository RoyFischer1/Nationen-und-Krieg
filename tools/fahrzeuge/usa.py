"""Vereinigte Staaten bis 1941: eigene Baupläne nach Massen und Fotos. x vorn, y rechts, z oben, Meter"""
from teile import *
from de_rad import seite, platte_f, spiegel
from pl import quer, _gespann
from sowjet import haken, scheinwerfer, _plane, _pritsche
US = (0.068, 0.064, 0.030, 1)
def b30(k, p, L=.42, gier=0):
    """.30er Browning mit gelochtem Mantel in Kugelblende"""
    p = V(*p); k.ball(p, (.07, .085, .085), None, 16); mg(k, p + V(.05 * math.cos(gier), .05 * math.sin(gier), 0), L, .021, gier)
def vvss(f, xs, tc, r, w, spreiz=.36, rolle_oben=True, zp=.62, hw=.72):
    """Rollenwagen mit senkrechten Kegelfedern: Bock, zwei Schwingarme, auf Wunsch Stützrolle obenauf"""
    wh = r + .045
    for x in xs:
        for s in (-1, 1):
            y = s * (tc + .015); [f.fest.hull([V(x + a, y + d * s, z) for a, z in ((-.13, zp + .10), (.13, zp + .10), (.16, zp - .16), (-.16, zp - .16))for d in (d0, d0 + .045)], None, .012) for d0 in (-.13, .085)]; f.fest.box(x - .11, x + .11, y - .11, y + .11, zp + .02, zp + .12, None, .02); [f.fest.lathe((x + e * .062, y, zp - .15), Z, [(.052, 0), (.052, .03), (.036, .035), (.044, .07), (.036, .10), (.048, .16), (.048, .18), (0, .18)], 12, STEEL) for e in (-1, 1)]
            for e in (-1, 1):  # Schwingarme zu den Radnaben, aussen und innen
                for d0 in (-.150, .125): f.fest.hull([V(x + e * a, y + s * d0 + d, z) for a, z in ((.03, zp - .20), (.05, zp - .10), (spreiz + .05, wh + .05), (spreiz + .05, wh - .05), (spreiz - .06, wh - .06)) for d in (-.016, .016)], None, .008)
                f.fest.rod((x + e * spreiz, y - .17, wh), (x + e * spreiz, y + .17, wh), .042, None, 12)
            f.fest.box(x - .16, x + .16, min(s * hw, y), max(s * hw, y), zp - .10, zp + .06, None, .02)
    return [x + e * spreiz for x in xs for e in (1, -1)], wh
def _laufwerk(id, bogies, sp, le, tc, w, r=.255, spreiz=.36, hw=.70, rz=.93, rol=None, zp=.62, pitch=.14):
    f = Fahrzeug(id, US); p = f.paint; f.meta['tracked'] = True; f.meta['w'] = w; wx, wh = vvss(f, bogies, tc, r, w, spreiz, zp=zp, hw=hw); rol = rol or [x - .02 for x in bogies]
    f.raeder(laufrolle(r, w * .74, p, False, .80, 'speichen', 6, dicke=w * .60), wx, wh, tc, r); f.raeder(laufrolle(.085, w * .6, p, False, .995, 'scheibe', 0), rol, rz - .015, tc, .085); f.raeder(laufrolle(le[2], w * .72, p, False, .84 if le[2] > .30 else .82, 'speichen', 6, dicke=w * .60), [le[0]], le[1], tc, le[2]); f.raeder(triebrad(sp[2], w * 1.05, p, 14, 'speichen', 7, (-.42, .42)), [sp[0]], sp[1], tc, sp[2])
    f.kette(umlauf([(sp[0], sp[1], sp[2] + .03), (le[0], le[1], le[2] + .045)] + [(x, wh, r + .045) for x in wx] + [(x, rz, .115) for x in rol], .02, [(x, rz + .115) for x in rol]), tc, w, pitch, 'polster'); return f
def _nietplatte(F, u0, u1, v0, v1, nu, nv, r=.011): F.haft = True; F.bolts((u0, v0), (u1, v0), nu, r); F.bolts((u0, v1), (u1, v1), nu, r); (F.bolts((u0, v0), (u0, v1), nv, r), F.bolts((u1, v0), (u1, v1), nv, r)) if nv else None; F.haft = False
def rohr37(g, x0=.0, lang=1.60):
    """37 mm M5/M6: Wiege mit Rücklaufzylinder unter dem Lauf, Browning daneben"""
    g.lathe((x0, 0, 0), X, [(.055, 0), (.055, .30), (.036, .32), (.031, lang - .10), (.036, lang - .09), (.036, lang), (.0185, lang), (.0185, lang - .10), (0, lang - .10)], 20); g.lathe((x0, 0, -.085), X, [(.045, 0), (.045, .52), (.030, .54), (0, .54)], 16); b30(g, (x0 + .06, .155, 0), .34)
def brown_fla(t, p, hoch=.0):
    """.30er M1919 an der Fliegerhalterung"""
    p = V(*p); t.rod(p, p + V(0, 0, .34 + hoch), .017, None, 9); q = p + V(0, 0, .37 + hoch); t.box(q[0] - .22, q[0] + .10, q[1] - .032, q[1] + .032, q[2] - .06, q[2] + .055, DARK, .006); t.rod(q + V(.10, 0, .0), q + V(.60, 0, 0), .021, DARK, 10); [t.lathe(q + V(.14 + i * .055, 0, 0), X, [(.024, 0), (.024, .012)], 10, DARK) for i in range(8)]; t.rod(q + V(.6, 0, 0), q + V(.68, 0, 0), .010, STEEL, 8); t.box(q[0] - .10, q[0] + .06, q[1] + .04, q[1] + .13, q[2] - .11, q[2] + .04, None, .008)

def _wanne_leicht(f, tc, w, hw, x_heck, zd=1.48, sponson=True, kugel=True, zk=1.09):
    """Wanne der leichten Panzer M1 bis M3: runder Bug, flache Haube, Fahrerfront mit zwei Klappen, Seitenkästen über der Kette"""
    k = f.rumpf; ya = tc + w / 2 - .02
    k.prism([(1.58, .43), (1.86, .58), (1.94, .76), (1.88, .93), (1.72, 1.02), (.86, zk + .10), (x_heck, zk + .10), (x_heck - .04, .62), (x_heck + .18, .43)], -hw, hw, None, .012); [k.rod((1.80, y0, .74), (1.80, y1, .74), rr, None, 22) for y0, y1, rr in ((-.30, .30, .165), (-.60, -.42, .15), (.42, .60, .15))]
    zf = kotfluegel(k, [(x_heck - .30, .90), (x_heck - .12, zk + .005), (1.62, zk + .005), (1.98, .98), (2.12, .80)], hw - .01, tc + w / 2 + .02, .010, .035, loop=f.loop, luft=.08)
    G = k.frame((1.30, 0, 1.105), V(-.86, 0, .17), Y); G.n = norm(V(.17, 0, .86)); G.haft = True; G.luke(-.32, .30, -.30, .16, .014); G.haft = False; _nietplatte(G, -.40, .40, -hw + .05, hw - .05, 9, 0)
    # Fahrerfront
    k.hull(spiegel([(.90, .62, zk + .06), (.74, .60, zd), (.30, .62, zd), (.30, .66, zk + .06)]), None, .010); v = k.frame((.82, 0, (zk + .06 + zd) / 2), Y, V(-.16, 0, zd - zk - .06)); v.n = norm(V(zd - zk - .06, 0, .16)); v.haft = True; hh = (zd - zk - .06) / 2
    [(v.box(a, b, -hh + .05, hh - .03, 0, .022, None, .006), v.seh((a + b) / 2, hh * .30, .18, .06, .03), [v.box(q - .03, q + .03, hh - .045, hh - .015, .02, .04, STEEL, 0) for q in (a + .08, b - .08)]) for a, b in ((-.55, -.06), (.06, .55))]; v.haft = False
    if kugel: c = G.at(-.18, .38, .03); b30(k, c + V(.02, 0, .05), .34)
    # Kampfraum mit Seitenkästen
    k.hull(spiegel([(.52, ya - .05, zk + .02), (.40, ya - .05, zd - .03), (.30, ya - .05, zd), (x_heck + .95, ya - .05, zd), (x_heck + .95, ya - .05, zk + .02)]), None, .010)
    for s in (-1, 1):
        S = quer(k.frame(((.40 + x_heck + .95) / 2, s * (ya - .049), (zk + zd) / 2), X * -s, Z), s); L = (.40 - x_heck - .95) / 2; _nietplatte(S, -L + .05, L - .05, -(zd - zk) / 2 + .06, (zd - zk) / 2 - .05, 13, 4); haken(k, 1.90, s * .50, .62)
        if sponson: [b30(k, (.50, s * (ya - .20), (zk + zd) / 2 - .02), .36)]
    k.hull(spiegel([(x_heck + .98, ya - .06, zk + .02), (x_heck + .98, ya - .06, zd - .02), (x_heck + .40, ya - .06, zd - .06), (x_heck - .04, ya - .10, zd - .16), (x_heck - .04, ya - .10, zk + .02)]), None, .010); D = k.frame((x_heck + .66, 0, zd - .035), V(1, 0, .07), Y); D.haft = True; D.luke(-.24, .24, -.46, -.02, .016); D.luke(-.24, .24, .02, .46, .016); D.haft = False
    H = k.frame((x_heck - .042, 0, (zk + zd) / 2 - .10), Y, Z); H.n = V(-1, 0, 0); H.haft = True; H.luke(-.44, -.01, -.16, .20, .018); H.luke(.01, .44, -.16, .20, .018); H.haft = False
    for s in (-1, 1): k.lathe((x_heck - .06, s * (ya - .12), zk + .04), Z, [(.12, 0), (.12, .30), (.09, .33), (0, .34)], 20); k.tube([(x_heck + .10, s * .60, zd - .06), (x_heck - .16, s * .62, zd - .05), (x_heck - .30, s * .62, zk + .06)], .038, RUST, 9); [k.box(x, x + .02, s * (ya - .02) - .02, s * (ya - .02) + .02, zk + .15, zk + .18, STEEL, 0) for x in (x_heck + .5,)]
    f.meta['hook'] = [x_heck - .16, .60]; k.box(x_heck - .16, x_heck, -.08, .08, .54, .66, STEEL, .012); return zd, ya
def _sechseck(t, plan, h, m, niete=True, z0=.02):
    """genieteter Vieleckturm: plan unten, oben mit Faktor m; Ecken mit Nietleisten"""
    P = plan + [(x, -y) for x, y in plan[::-1] if y > 1e-6]; t.hull([(x * a, y * a, z) for z, a in ((z0, 1.0), (h - .01, m), (h, m * .985)) for x, y in P], None, .010)
    if niete:
        for (xa, ya), (xb, yb) in zip(P, P[1:] + P[:1]):
            L = math.hypot(xb - xa, yb - ya); n = V(yb - ya, -(xb - xa), 0) / max(L, 1e-6); n = n if n @ V((xa + xb) / 2, (ya + yb) / 2, 0) > 0 else -n; c = max(2, int(L / .10))
            for i in range(c): u = (i + .5) / c; [t.bolt(V((xa + (xb - xa) * u) * a, (ya + (yb - ya) * u) * a, z) + n * .001, n, .010) for z, a in ((z0 + .05, 1 - (1 - m) * .1), (h - .05, 1 - (1 - m) * .9))]
def _leicht(id, art):
    """M1 Combat Car, M2A2 (zwei Türme), M2A4 und M3 Stuart"""
    stu = art == 'm3'; kurz = art in ('m1', 'm2a2'); tc, w, hw = .965, .295, .70
    if stu: f = _laufwerk(id, [.88, -.36], (1.62, .74, .335), (-1.46, .40, .355), tc, w, rol=[.98, .15, -.72], zp=.60, spreiz=.33)
    elif kurz: f = _laufwerk(id, [.72, -.52], (1.50, .74, .335), (-1.50, .66, .30), tc, w, rol=[.72, -.52], zp=.60, spreiz=.33)
    else: f = _laufwerk(id, [.80, -.62], (1.62, .74, .335), (-1.72, .70, .30), tc, w, rol=[.98, .10, -.80], zp=.60, spreiz=.33)
    if stu:
        for s in (-1, 1): f.fest.hull([V(x, s * (tc + e) + d, z) for x, z in ((-.88, .62), (-.88, .50), (-1.46, .34), (-1.46, .46)) for e in (.15,) for d in (-.02, .02)], None, .01); f.fest.lathe((-1.0, s * (tc - .22), .56), X, [(.05, 0), (.075, .05), (.055, .12), (.085, .20), (0, .22)], 12, STEEL)
    zd, ya = _wanne_leicht(f, tc, w, hw, -1.70 if kurz else -1.86, 1.50, not kurz, True); k = f.rumpf
    if art == 'm2a2':  # «Mae West»: links der hohe Turm mit .50, rechts der niedrige mit .30
        for s, t, g, tn, gn, h, R in ((-1, f.turm, f.rohr, 'turret', 'gun', .44, .47), (1, f.turm2, f.rohr2, 'turret2', 'gun2', .40, .43)):
            f.meta[tn] = (-.06 if s < 0 else -.02, s * .49, zd + .01); t.lathe((0, 0, -.02), Z, [(R + .02, 0), (R + .02, .03), (0, .03)], 34); pl = [(R * math.cos(a), R * math.sin(a)) for a in (math.radians(q) for q in (22, 68, 112, 158))]; _sechseck(t, pl, h, .97); [quer(t.frame((.0, e * R * .915, h * .55), X * -e, Z), e).seh(0, 0, .16, .06, .03) for e in (-1, 1)]
            if s < 0: K = [(R * .80 * math.cos(a) - .05, R * .80 * math.sin(a)) for a in (math.radians(q) for q in (22, 68, 112, 158))]; _sechseck(t, K, h + .24, .96, True, h - .02); F = t.frame((-.05, 0, h + .24), X, Y); f.meta['hatch'] = (-.05, 0, h + .24); [t.box(R * .68 - .05, R * .70 - .03, y - .07, y + .07, h + .11, h + .15, DARK, 0) for y in (0,)]
            else: F = t.frame((-.05, 0, h), X, Y)
            F.haft = True; F.luke(-.22, .22, -.24, .24, .02); F.haft = False; f.meta[gn] = (R * .92, 0, h * .55); g.box(-.03, .035, -.13, .13, -.10, .11, None, .02)
            if s < 0: g.lathe((.03, 0, 0), X, [(.045, 0), (.045, .06), (.036, .08), (.036, .52), (.018, .54), (.018, .86), (.010, .86), (0, .8)], 16, DARK); f.meta['muzzle'] = (.90, 0, 0)
            else: b30(g, (.03, 0, 0), .34)
    elif art == 'm1':
        t = f.turm; f.meta['turret'] = (.0, 0, zd + .01); h = .46; t.lathe((0, 0, -.02), Z, [(.70, 0), (.70, .03), (0, .03)], 40); pl = [(.68 * math.cos(a), .68 * math.sin(a)) for a in (math.radians(q) for q in (22, 68, 112, 158))]; _sechseck(t, pl, h, .94); D = t.frame((-.10, 0, h), X, Y); D.haft = True; D.luke(-.30, .22, -.48, -.02, .02); D.luke(-.30, .22, .02, .48, .02); D.haft = False; f.meta['hatch'] = (-.12, -.24, h + .01); [quer(t.frame((.0, s * .61, h * .55), X * -s, V(0, -s * .04, h)), s).seh(0, 0, .18, .07, .03) for s in (-1, 1)]
        g = f.rohr; f.meta['gun'] = (.60, 0, .25); g.box(-.05, .04, -.30, .30, -.13, .14, None, .03); g.lathe((.03, -.10, 0), X, [(.045, 0), (.045, .06), (.036, .08), (.036, .52), (.018, .54), (.018, .92), (.010, .92), (0, .86)], 16, DARK); b30(g, (.05, .15, 0), .34); f.meta['muzzle'] = (.95, -.10, 0); brown_fla(t, (-.46, .46, h - .05))
    else:
        t = f.turm; f.meta['turret'] = (.04, 0, zd + .02); h = .50 if not stu else .52; t.lathe((0, 0, -.035), Z, [(.74, 0), (.74, .035), (.70, .04), (0, .04)], 44)
        if stu: plan = [(.62, .34), (.44, .60), (-.42, .64), (-.72, .40)]
        else: plan = [(.60, .36), (.36, .64), (-.44, .66), (-.70, .44)]
        _sechseck(t, plan, h, .955 if stu else .93, True)
        # erhöhter Kommandantenaufsatz über die halbe Breite, schräges Vorderdach
        if stu: K = [(-.02, -.02), (-.02, -.54), (-.50, -.54), (-.60, -.36), (-.60, -.02)]; t.hull([(x * (1 if z < h + .1 else .98) + (0 if z < h + .1 else -.004), y * (1 if z < h + .1 else .98), z) for z in (h - .02, h + .20) for x, y in K], None, .010); f.meta['hatch'] = (-.30, -.28, h + .20); F = t.frame((-.30, -.28, h + .20), X, Y)
        else: K = [(.02, .60), (-.46, .61), (-.64, .42)]; P = K + [(x, -y) for x, y in K[::-1]]; t.hull([(x, y, z) for z in (h - .02, h + .17) for x, y in P] + [(.50, .30, h), (.50, -.30, h)], None, .010); f.meta['hatch'] = (-.28, 0, h + .17); F = t.frame((-.28, 0, h + .17), X, Y)
        F.haft = True; (F.luke(-.24, .22, -.22, .22, .02) if stu else (F.luke(-.24, .22, -.42, -.01, .02), F.luke(-.24, .22, .01, .42, .02))); F.haft = False
        if stu: T2 = t.frame((-.22, .28, h), X, Y); T2.haft = True; T2.luke(-.26, .24, -.22, .22, .02); T2.haft = False; [t.box(-.022, .0 - .012, -.28 + q - .07, -.28 + q + .07, h + .08, h + .13, DARK, 0) for q in (0,)]
        for s in (-1, 1): y = s * (.605 if stu else .635); Q = quer(t.frame((-.02, y, h * .55), X * -s, V(0, -s * .03, h)), s); Q.haft = True; Q.seh(-s * .12, .02, .17, .09, .035); Q.haft = False
        g = f.rohr; f.meta['gun'] = (.58, 0, .28); g.lathe((-.06, 0, 0), X, [(.215, 0), (.225, .07), (.200, .12), (.150, .16), (0, .165)], 34); [g.bolt((.075, .165 * math.cos(q), .165 * math.sin(q)), X, .013) for q in np.linspace(0, 6.283, 13)[:-1]]; rohr37(g, .08, 1.36); f.meta['muzzle'] = (1.44, 0, 0); brown_fla(t, (-.70, .34 if not stu else .52, h - .16), .06)
        [t.tube([(x, s * .30, h - .01), (x, s * .30, h + .04), (x + .05, s * .30, h + .04), (x + .05, s * .30, h - .01)], .010, None, 6) for x in (.42,) for s in (-1, 1)]
    for s in (-1, 1): scheinwerfer(k, (1.62, s * .80, 1.24), .085, .10); [k.tube([(1.74, s * .80 - .13, 1.08), (1.80, s * .80 - .13, 1.30), (1.80, s * .80 + .13, 1.30), (1.74, s * .80 + .13, 1.08)], .010, None, 6)]
    T = k.frame((0, -(tc + .02), 1.16), X, Y); return f
def us_m1cc(): return _leicht('us_m1cc', 'm1')
def us_m2a2(): return _leicht('us_m2a2', 'm2a2')
def us_m2a4(): return _leicht('us_m2a4', 'm2a4')
def us_stuart(): return _leicht('us_stuart', 'm3')

def us_m2med():
    """M2A1 mittel nach Foto: sechseckige Barbette mit vier Erker-MG, langer Bug, kleiner 37-mm-Turm"""
    tc, w, hw = 1.11, .365, .82; f = _laufwerk('us_m2med', [1.12, 0, -1.12], (2.02, .72, .345), (-2.16, .72, .30), tc, w, rz=1.04, zp=.66, hw=hw, pitch=.15); k = f.rumpf; ya = tc + w / 2 - .06; zk = 1.19
    k.prism([(1.95, .46), (2.28, .64), (2.34, .84), (2.22, 1.02), (2.05, zk), (-2.34, zk), (-2.40, .70), (-2.20, .46)], -hw, hw, None, .012); [k.rod((2.16, a, .80), (2.16, b, .80), .19, None, 24) for a, b in ((-.70, -.26), (-.20, .20), (.26, .70))]; kotfluegel(k, [(-2.66, .98), (-2.46, zk + .01), (2.02, zk + .01), (2.42, 1.08), (2.60, .86)], hw - .01, tc + w / 2 + .02, .010, .035, loop=f.loop, luft=.08)
    # lange schräge Bugplatte bis zur Barbette, Fahrerkasten
    k.hull(spiegel([(2.20, .80, zk - .10), (2.12, .56, zk), (1.02, .56, 1.76), (1.02, .84, 1.70), (1.02, .98, zk)]), None, .010); G = k.frame((1.60, 0, 1.470), V(-1.10, 0, .56), Y); G.n = norm(V(.56, 0, 1.10)); _nietplatte(G, -.55, .50, -.52, .52, 11, 0); G.haft = True; G.box(-.50, .48, -.012, .012, 0, .012, None, 0); G.haft = False
    k.hull(spiegel([(1.16, .48, 1.66), (1.06, .46, 1.98), (.55, .52, 2.02), (.55, .54, 1.62)]), None, .010); v = k.frame((1.118, 0, 1.83), Y, V(-.10, 0, .30)); v.n = norm(V(.30, 0, .10)); v.haft = True; [(v.seh(q, .02, .20, .07, .03)) for q in (-.24, .24)]; v.haft = False
    k.hull(spiegel([(1.10, .80, zk), (1.06, .80, 1.62), (.60, .80, 1.66), (.60, .80, zk)]), None, .010); zb = 2.02; pl = [(.78, .60), (.30, ya), (-.58, ya), (-.96, .74)]; P = pl + [(x, -y) for x, y in pl[::-1]]; k.hull([(x, y, z) for z in (zk, zb) for x, y in P], None, .010)
    for (xa, ya_), (xb, yb) in zip(P, P[1:] + P[:1]):
        L = math.hypot(xb - xa, yb - ya_); n = V(yb - ya_, -(xb - xa), 0) / L; n = n if n @ V((xa + xb) / 2, (ya_ + yb) / 2, 0) > 0 else -n
        for i in range(max(2, int(L / .13))): u = (i + .5) / max(2, int(L / .13)); [k.bolt(V(xa + (xb - xa) * u, ya_ + (yb - ya_) * u, z) + n * .001, n, .012) for z in (zk + .08, zb - .06)]
    for s in (-1, 1):  # vier Erker mit drehbarer Blende
        for x, y, g in ((.56, .84, math.radians(38)), (-.78, .96, math.radians(140))): c = V(x, s * y, 1.62); k.lathe(c - V(0, 0, .26), Z, [(.24, 0), (.26, .02), (.26, .50), (.24, .52), (0, .52)], 26); b30(k, c + V(math.cos(g), s * math.sin(g), 0) * .24, .36, s * g)
        S = quer(k.frame((-.16, s * (ya + .001), 1.66), X * -s, Z), s); S.haft = True; S.luke(-.20, .20, -.16, .24, .02); S.seh(0, .10, .18, .07, .03); S.haft = False; scheinwerfer(k, (1.92, s * .70, 1.42), .09, .12); haken(k, 2.30, s * .56, .62); [k.sheet((-1.96, s * a, 1.66), (-1.96, s * b, 1.66), (-2.10, s * b, 1.88), (-2.10, s * a, 1.88), .012) for a, b in ((.40, .84),)]; k.lathe((-1.16, s * 1.02, zk + .02), Z, [(.13, 0), (.13, .42), (.10, .46), (0, .47)], 20)
    k.hull(spiegel([(-.90, .92, zk), (-.90, .92, 1.62), (-2.02, .88, 1.58), (-2.36, .84, 1.34), (-2.36, .84, zk)]), None, .012); D = k.frame((-1.50, 0, 1.602), V(1, 0, .036), Y); D.haft = True; D.gitter(-.36, .36, -.56, .56, 9, .025); D.haft = False; [k.lathe((-1.10, y, 1.60), Z, [(.10, 0), (.10, .10), (.07, .13), (0, .13)], 16) for y in (-.72, .72)]; H = k.frame((-2.372, 0, 1.0), Y, Z); H.n = V(-1, 0, 0); H.haft = True; H.luke(-.44, -.01, -.24, .26, .018); H.luke(.01, .44, -.24, .26, .018); H.haft = False; f.meta['hook'] = [-2.52, .64]; k.box(-2.52, -2.36, -.09, .09, .58, .70, STEEL, .012)
    t = f.turm; f.meta['turret'] = (.12, 0, zb + .02); h = .62; t.lathe((0, 0, -.03), Z, [(.64, 0), (.64, .035), (0, .035)], 40); plan = [(.46, .30), (.22, .52), (-.44, .54), (-.62, .38)]; Pp = plan + [(x, -y) for x, y in plan[::-1]]; t.hull([(x * a, y * a, z) for x, y in Pp for z, a in ((.02, 1.0), (h - (.10 if x > .1 else .0), .95))], None, .010); [t.bolt(V(x, s * .535, z), V(0, s, 0), .011) for s in (-1, 1) for x in np.linspace(-.38, .16, 6) for z in (.07,)]; [t.bolt(V(x * .95, s * .505, h - .06), V(0, s, 0), .011) for s in (-1, 1) for x in np.linspace(-.38, .08, 5)]
    for s in (-1, 1): Q = quer(t.frame((-.14, s * .526, .32), X * -s, V(0, -s * .03, h)), s); Q.haft = True; Q.seh(0, .04, .17, .09, .035); Q.haft = False
    F = t.frame((-.26, 0, h), X, Y); F.haft = True; F.luke(-.24, .22, -.36, -.01, .02); F.luke(-.24, .22, .01, .36, .02); F.haft = False; f.meta['hatch'] = (-.26, -.18, h + .01); g = f.rohr; f.meta['gun'] = (.44, 0, .30); g.ball((.02, 0, 0), (.23, .29, .24), None, 26); rohr37(g, .20, 1.40); f.meta['muzzle'] = (1.60, 0, 0); return f

def us_lee():
    """M3 Lee: 75 mm im rechten Erker, 37 mm im Gussturm links oben, MG-Kuppel obenauf"""
    tc, w, hw = 1.13, .42, .86; f = _laufwerk('us_lee', [1.22, .0, -1.22], (2.20, .76, .345), (-2.28, .62, .29), tc, w, rz=.95, zp=.66, hw=hw, pitch=.152); k = f.rumpf; ya = 1.29; zk = 1.17; zd = 1.93
    k.prism([(2.05, .46), (2.42, .66), (2.52, .88), (2.42, 1.08), (2.20, zk + .02), (-2.60, zk + .02), (-2.74, .90), (-2.62, .46)], -hw, hw, None, .012); [k.rod((2.32, a, .84), (2.32, b, .84), .215, None, 26) for a, b in ((-.78, -.28), (-.22, .22), (.28, .78))]; [k.bolt((2.32 + .20 * math.cos(q), y, .84 + .20 * math.sin(q)), (0, 1, 0), .014) for y in (-.25, .25) for q in np.linspace(-1.2, 1.2, 5)]
    for s in (-1, 1): k.sheet((2.36, s * .84, zk + .06), (2.36, s * (tc + w / 2 + .02), zk + .06), (2.72, s * (tc + w / 2 + .02), .98), (2.72, s * .84, .98), .014); k.box(-2.60, 2.36, min(s * hw, s * (tc + w / 2 + .02)), max(s * hw, s * (tc + w / 2 + .02)), zk + .045, zk + .06, None, 0); k.sheet((-2.60, s * .84, zk + .03), (-2.60, s * (tc + w / 2 + .02), zk + .03), (-2.78, s * (tc + w / 2 + .02), .98), (-2.78, s * .84, .98), .014)
    # genieteter Aufbau: schräge Bugplatte, Fahrerfront, hoher Kasten
    k.hull(spiegel([(2.34, .84, zk), (2.24, .84, zk + .08), (1.62, .84, 1.50), (1.40, .84, 1.50), (1.40, .84, zk)]), None, .010); G = k.frame((1.93, 0, 1.375), V(-.62, 0, .25), Y); G.n = norm(V(.25, 0, .62)); _nietplatte(G, -.28, .28, -.78, .78, 5, 11)
    k.hull([V(x, y, z) for x, y, z in ((1.62, -ya, zk), (1.62, .30, zk), (1.50, -ya, 1.52), (1.62, -.86, 1.50), (1.62, .30, 1.50), (1.20, -ya + .10, zd), (1.20, .30, zd), (-1.0, -ya, zk), (-1.0, .30, zk), (-1.0, -ya + .10, zd), (-1.0, .30, zd))], None, .012); k.hull([V(x, y, z) for x, y, z in ((1.40, .25, zk), (1.40, ya, zk), (1.30, .25, zd), (1.30, ya - .06, zd), (-1.0, .25, zk), (-1.0, ya, zk), (-1.0, .25, zd), (-1.0, ya - .10, zd))], None, .012)
    v = k.frame((1.41, -.20, 1.715), Y, V(-.42, 0, .43)); v.n = norm(V(.43, 0, .42)); v.haft = True; v.luke(-.30, .16, -.18, .20, .022, 0); v.seh(-.07, .04, .22, .07, .03); v.seh(-.74, .0, .20, .07, .03); v.bolts((-.98, -.24), (.44, -.24), 12, .013); v.bolts((-.96, .25), (.44, .25), 12, .013); v.haft = False; b30(k, (1.66, -.66, 1.36), .34); mg(k, (1.70, -.60, 1.31), .32, .021)
    for s in (-1, 1):
        S = quer(k.frame((.10, s * (ya - (.05 if s < 0 else .05)), 1.55), X * -s, V(0, -s * .10, .76)), s); S.haft = True; S.bolts((-1.05, -.32), (1.20 if s < 0 else 1.05, -.32), 18, .013); S.bolts((-1.02, .32), (1.02, .32), 17, .013); S.luke(-s * -.35 - .24, -s * -.35 + .24, -.28, .24, .024); S.seh(-s * -.35, .10, .16, .07, .03); S.haft = False; haken(k, 2.46, s * .56, .64); scheinwerfer(k, (2.16, s * .72, 1.52), .09, .12)
    # Heck: abfallendes Deck mit überstehenden Seitenkästen, zwei Luftfilter, Türen
    k.hull(spiegel([(-.96, ya - .03, zk + .02), (-.96, ya - .08, 1.86), (-1.30, ya - .10, 1.70), (-2.62, ya - .06, 1.42), (-2.62, ya - .04, zk + .10), (-2.50, ya - .04, zk + .02)]), None, .012); D = k.frame((-1.92, 0, 1.568), V(1, 0, .212), Y); D.n = norm(V(-.212, 0, 1)); D.haft = True; D.gitter(-.10, .46, -.50, .50, 8, .03); _nietplatte(D, -.62, .58, -.96, .96, 12, 16, .012); D.haft = False; k.box(-2.70, -2.60, -.86, .86, 1.20, 1.44, None, .012); H = k.frame((-2.702, 0, 1.32), Y, Z); H.n = V(-1, 0, 0); H.bolts((-.80, .08), (.80, .08), 15, .013); H.bolts((-.80, -.08), (.80, -.08), 15, .013); R = k.frame((-2.745, 0, .86), Y, Z); R.n = V(-1, 0, 0); R.haft = True; R.luke(-.42, -.01, -.24, .22, .02); R.luke(.01, .42, -.24, .22, .02); R.haft = False
    for s in (-1, 1): k.lathe((-2.80, s * .60, .92), Z, [(0, 0), (.09, .02), (.09, .16), (.13, .20), (.13, .36), (0, .36)], 18, DARK); T = quer(k.frame((-1.75, s * (ya - .045), 1.36), X * -s, Z), s); T.bolts((-.72, -.12), (.76, -.12), 12, .013)
    f.meta['hook'] = [-2.90, .62]; k.box(-2.90, -2.72, -.10, .10, .56, .68, STEEL, .012)
    # Erker rechts: gegossene Walze mit 75 mm M2, richtet über den eigenen Drehpunkt
    k.lathe((1.12, .86, 1.12), Z, [(.40, 0), (.43, .03), (.43, .74), (.40, .80), (0, .82)], 34); f.meta['turret2'] = (1.12, .86, 1.52); g2 = f.rohr2; f.meta['gun2'] = (.0, 0, 0); g2.lathe((0, 0, -.26), Z, [(0, 0), (.33, 0), (.36, .02), (.36, .50), (.33, .52), (0, .52)], 30) if False else None; g2.hull([(x, y, z) for x, y, z in [(.34, s * .17, z) for s in (-1, 1) for z in (-.22, .22)] + [(.56, s * .13, z) for s in (-1, 1) for z in (-.15, .15)]], None, .04); g2.lathe((.50, 0, 0), X, [(.10, 0), (.10, .06), (.078, .08), (.066, .60), (.056, 1.36), (.062, 1.37), (.062, 1.46), (.0375, 1.46), (.0375, 1.25), (0, 1.25)], 26); f.meta['muzzle2'] = (1.96, 0, 0)
    # Turm: Gussteil, hinten rund, links Kuppel
    t = f.turm; f.meta['turret'] = (.02, -.30, zd + .02); h = .60; t.lathe((0, 0, -.035), Z, [(.78, 0), (.78, .04), (0, .04)], 46); prof = lambda s_: [(.70 * math.copysign(abs(math.cos(a)) ** .80, math.cos(a)) * s_ - .02, .66 * math.copysign(abs(math.sin(a)) ** .85, math.sin(a)) * s_) for a in np.linspace(0, 2 * math.pi, 41)[:-1]]
    t.skin([[(x, y, z) for x, y in prof(s_)] for z, s_ in ((.01, .97), (.06, 1.0), (.34, .985), (h - .10, .90), (h - .03, .76), (h, .60))], None, True, True, (True, True), 60); [quer(t.frame((-.05, s * .625, .32), X * -s, V(0, -s * .10, 1)), s).seh(0, 0, .17, .11, .06) for s in (-1, 1)]
    t.lathe((-.20, -.26, h - .10), Z, [(.40, 0), (.40, .10), (.36, .14), (.36, .30), (.32, .36), (.20, .39), (0, .395)], 36); D = t.frame((-.24, -.26, h + .292), X, Y); D.haft = True; D.luke(-.20, .16, -.19, -.01, .018); D.luke(-.20, .16, .01, .19, .018); D.haft = False; f.meta['hatch'] = (-.24, -.36, h + .30); b30(t, (.18, -.26, h + .10), .34)
    g = f.rohr; f.meta['gun'] = (.60, .04, .30); g.hull([(x, y, z) for x, y, z in [(-.06, s * .26, z) for s in (-1, 1) for z in (-.19, .19)] + [(.10, s * .22, z) for s in (-1, 1) for z in (-.15, .15)]], None, .04); rohr37(g, .08, 1.40); f.meta['muzzle'] = (1.48, 0, 0); t.antenne((-.62, .20, h - .18), 1.7); return f

def _haube(k, p, x0, x1, zb, zh, b0=.62, b1=.50, lamellen=True):
    """gepanzerte Haube von White: seitliche Klappen, vorn waagrechte Panzerlamellen"""
    k.hull(spiegel([(x0, b0, zb), (x0, b0, zh), (x1, b1, zh - .10), (x1, b1, zb)]), None, .010); D = k.frame(((x0 + x1) / 2, 0, zh - .048), V(-(x1 - x0), 0, .10), Y); D.haft = True; D.box(-(x1 - x0) / 2 + .03, (x1 - x0) / 2 - .03, -.008, .008, 0, .010, None, 0); D.haft = False
    G = k.frame((x1 + .001, 0, (zb + zh - .10) / 2), Y, Z); G.n = X; G.haft = True; h = (zh - .10 - zb) / 2; G.box(-b1 + .06, b1 - .06, -h + .05, h - .05, 0, .006, DARK, 0); [k.hull([V(x1 + .006, s * (b1 - .07), z + .045) for s in (-1, 1)] + [V(x1 + .055, s * (b1 - .07), z - .035) for s in (-1, 1)] + [V(x1 + .016, s * (b1 - .07), z + .045) for s in (-1, 1)] + [V(x1 + .065, s * (b1 - .07), z - .035) for s in (-1, 1)], None, 0) for z in np.linspace(zb + .12, zh - .22, 5)] if lamellen else None; G.haft = False
def _white(f, k, vx, r, zb, zh, hwk, cab0, zs, spur):
    """gemeinsamer Vorderwagen von Scout Car und Halbkettenwagen: Haube, Kotflügel, Panzerscheibe, Türen"""
    x1 = vx + r + .14; x0 = vx - .98; _haube(k, f.paint, x0, x1, zb, zh)
    for s in (-1, 1):
        R = r + .13; bg = [(vx + math.cos(a) * R, r + .05 + math.sin(a) * R) for a in np.linspace(math.radians(25), math.radians(150), 12)] + [(x0 + .02, .62), (x0 - .10, .52)]; ob = spur / 2 + .15; k.skin([[(a, s * y, c + d) for a, c in bg] for y, d in ((.48, 0), (ob - .03, 0), (ob, -.05))], None, False); k.skin([[(a, s * y, c - .014) for a, c in bg] for y in (.48, ob)], DARK, False); scheinwerfer(k, (vx + r * .7, s * (spur / 2 - .02), zh - .14), .095, .10); k.tube([(vx + r * .7 + .16, s * (spur / 2 - .02) - .13, zh - .30), (vx + r * .7 + .18, s * (spur / 2 - .02), zh + .0), (vx + r * .7 + .16, s * (spur / 2 - .02) + .13, zh - .30)], .010, None, 6)
    k.hull(spiegel([(x0 + .02, .62, zb - .10), (x0 + .02, .62, zh), (x0 - .16, hwk, zh + .01), (x0 - .16, hwk, zb - .10)]), None, .010); v = k.frame((x0 - .10, 0, zs - .17), Y, V(-.14, 0, .36)); v.n = norm(V(.36, 0, .14)); tief = -(zs - .17 - zh) / .932; k.hull([v.at(a, b, c) for a in (-hwk + .04, hwk - .04) for b in (tief, .19) for c in (-.008, .008)], None, .003); v.haft = True; [(v.box(s * .42 - .18, s * .42 + .18, -.06, .03, .006, .014, DARK, 0), v.box(s * .42 - .22, s * .42 + .22, .06, .16, .006, .020, None, .004)) for s in (-1, 1)]; v.haft = False; v.bolts((-hwk + .08, -.17), (hwk - .08, -.17), 16, .010); return x0 - .16
def _brown50(f, p):
    """.50er M2 HB auf Zapfenlafette, schwenkt und feuert als eigenes Teil"""
    f.meta['gun'] = tuple(float(e) for e in p); f.meta['muzzle'] = (1.02, 0, 0); k = f.rohr; k.box(-.30, .16, -.035, .035, -.06, .06, DARK, .006); k.rod((.16, 0, 0), (.42, 0, 0), .030, DARK, 12); [k.lathe((.18 + i * .045, 0, 0), X, [(.033, 0), (.033, .012)], 10, DARK) for i in range(5)]; k.rod((.42, 0, 0), (1.02, 0, 0), .018, DARK, 10); k.box(-.06, .14, -.16, -.04, -.10, .06, None, .006); f.rumpf.rod(V(*p) + V(.02, 0, -.06), V(*p) + V(.02, 0, -.27), .025, None, 9)
def us_scout():
    """M3A1 Scout Car von White nach Foto: offener Kasten mit umlaufender MG-Schiene, Stosswalze vorn"""
    f = Fahrzeug('us_scout', US); p = f.paint; k = f.rumpf; f.meta['tracked'] = False; r = .44; vx = 1.62; rad4(f, r, .23, (vx, -1.71), 1.60, felge=.58, loch=6); k.box(-2.4, 2.35, -.36, .36, .54, .68, DARK, .02); zs = 1.95; xb = _white(f, k, vx, r, .72, 1.42, .92, 0, zs, 1.60); zw = 1.48
    k.box(-2.60, xb + .01, -.90, .90, .66, .70, None, .006)
    for s in (-1, 1):  # Seitenwände mit Radausschnitt, vorn zur Scheibe hochgezogen
        W = [(xb, .56), (xb, 1.78), (xb - .22, 1.78), (xb - .62, zw), (-2.62, zw), (-2.62, .92), (-2.30, .92), (-2.20, 1.02), (-1.24, 1.02), (-1.12, .86), (-1.05, .56)]; k.prism(W, min(s * .905, s * .925), max(s * .905, s * .925), None, 0); S = quer(k.frame((-.9, s * .926, 1.0), X * -s, Z), s); S.haft = True; S.bolts((-1.6, .40), (1.2, .40), 24, .010); a = -s * (.9 + xb - .36); S.rahmen(a - .34, a + .34, -.42, .44, .014, .008); S.haft = False; [f.fest.box(-2.62, xb - .4, 0, 0, 0, 0)] if False else None; k.box(-.98, -.02, min(s * .62, s * .92), max(s * .62, s * .92), .52, .56, None, .006)
        k.tube([(-1.71 + math.cos(a) * .55, s * .915, .47 + math.sin(a) * .55) for a in np.linspace(math.radians(20), math.radians(160), 12)], .016, None, 7)
    k.box(-2.63, -2.60, -.92, .92, .66, zw, None, .008); rail = [(xb - .10, -.84), (xb - .02, 0), (xb - .10, .84), (-2.45, .84), (-2.52, 0), (-2.45, -.84)]; k.tube([(x, y, zw + .13) for x, y in rail], .032, None, 9, True); [k.rod((x, s * .84, zw - .10), (x, s * .84, zw + .13), .018, None, 7) for x in (.2, -.7, -1.6, -2.4) for s in (-1, 1)]
    for x in (-.02, -1.02, -1.78): [(k.box(x - .20, x + .22, y - .22, y + .22, .98, 1.08, LEATHER, .03), k.box(x - .28, x - .20, y - .22, y + .22, 1.08, 1.46, LEATHER, .03)) for y in (-.50, .50)]
    _brown50(f, (xb - .20, .30, zw + .40)); k.lathe((2.52, -.62, .56), Y, [(0, 0), (.14, 0), (.15, .02), (.15, 1.22), (.14, 1.24), (0, 1.24)], 24); [k.rod((2.25, s * .5, .62), (2.52, s * .5, .56), .035, DARK, 8) for s in (-1, 1)]; k.antenne((-2.50, .80, zw), 1.6); k.box(-2.78, -2.6, -.10, .10, .56, .68, STEEL, .012)
    f.meta['seats'] = [(-.02, -.50, 1.08), (-.02, .50, 1.08), (-1.02, -.50, 1.08), (-1.02, .50, 1.08), (-1.78, -.50, 1.08), (-1.78, .50, 1.08)]; f.meta['open'] = True; f.meta['hook'] = [-2.76, .62]; return f
def _halb(id, art):
    """Halbkettenwagen M2, M3 und Selbstfahrlafette M3 mit 75-mm-Kanone M1897A4"""
    f = Fahrzeug(id, US); p = f.paint; k = f.rumpf; f.meta['tracked'] = True; f.meta['w'] = w = .305; r = .44; vx = 1.98; rv = rad_reifen(r, .22, p, 6, .58); f.raeder_l(rv, vx, r, .82, r, True); tc = .82; rr = .165; wh = rr + .05; wx = [-.92, -1.16, -1.44, -1.68]; sp = (-.42, .52, .235); le = (-2.24, .44, .235)
    f.raeder(laufrolle(rr, w * .8, p, True, .82, 'scheibe', 0), wx, wh, tc, rr); f.raeder(triebrad(sp[2], w * .9, p, 14, 'speichen', 8, (-.36, .36)), [sp[0]], sp[1], tc, sp[2]); f.raeder(laufrolle(le[2], w * .8, p, True, .995, 'speichen', 6), [le[0]], le[1], tc, le[2]); f.raeder(laufrolle(.075, w * .7, p, False, .995), [-1.30], .72, tc, .075); f.kette(umlauf([(sp[0], sp[1], sp[2] + .035), (le[0], le[1], le[2] + .035)] + [(x, wh, rr + .035) for x in wx] + [(-1.30, .72, .11)], .02, [(sp[0], .79), (-1.30, .83), (le[0], .71)]), tc, w, .102, 'polster')
    for s in (-1, 1): y = s * (tc + .0); f.fest.hull([V(x, y + d, z) for x, z in ((-.98, .24), (-1.62, .24), (-1.46, .54), (-1.14, .54)) for d in (-.05, .05)], None, .012); f.fest.box(-1.40, -1.20, min(s * .5, y), max(s * .5, y), .48, .62, None, .015); f.fest.lathe((-1.30, y, .30), Z, [(.06, 0), (.045, .05), (.06, .10), (.045, .15), (.06, .20), (0, .21)], 12, STEEL)
    k.box(-2.7 if art == 'm2' else -3.04, 2.7, -.38, .38, .56, .72, DARK, .02); zs = 2.10; hw = .98; xb = _white(f, k, vx, r, .78, 1.52, hw, 0, zs, 1.64); zw = 1.66; lang = -3.02 if art != 'm2' else -2.72; k.box(lang, xb, -hw + .02, hw - .02, .86, .90, None, .006)
    for s in (-1, 1):
        W = [(xb, .60), (xb, 1.90), (xb - .22, 1.90), (xb - .34, zw + .02), (lang, zw), (lang, .86), (-.02, .86), (.10, .60)]; k.prism(W, min(s * (hw - .012), s * (hw + .008)), max(s * (hw - .012), s * (hw + .008)), None, 0); S = quer(k.frame((-.9, s * (hw + .009), 1.26), X * -s, Z), s); S.haft = True; S.bolts((-1.55, .36), (1.8, .36), 30, .010); S.bolts((-2.0 if s < 0 else -1.0, -.36), (1.0 if s < 0 else 2.0, -.36), 26, .010); a = -s * (.9 + xb - .42); S.rahmen(a - .38, a + .38, -.60, .34, .014, .008); S.haft = False; k.box(.0, xb + .1, min(s * .66, s * (hw)), max(s * .66, s * hw), .50, .54, None, .006)
        if art == 'm2': k.box(xb - .98 - .5, xb - .92, s * (hw + .01) - .0, s * (hw + .01) + s * .02, 1.0, 1.56, None, .004) if False else None; S2 = quer(k.frame((-.36, s * (hw + .010), 1.28), X * -s, Z), s); S2.haft = True; S2.luke(-.34, .34, -.26, .30, .018); S2.haft = False
        else: [k.box(x - .20, x + .20, min(s * (hw + .02), s * (hw + .12)), max(s * (hw + .02), s * (hw + .12)), .92, 1.04, None, .01) for x in (-2.55,)] if False else None; k.tube([(-.30, s * (hw + .10), 1.0), (-.30, s * (hw + .10), 1.02), (-2.9, s * (hw + .10), 1.02), (-2.9, s * (hw + .10), 1.0)], .010, None, 6) if art == 'm3' else None
    k.box(lang - .01, lang + .012, -hw, hw, .86, zw, None, .006); H = k.frame((lang - .012, 0, 1.24), Y, Z); H.n = V(-1, 0, 0); H.haft = True; H.luke(-.36, .36, -.34, .38, .018); H.haft = False; k.lathe((3.02 - .22, -.62, .60), Y, [(0, 0), (.15, 0), (.16, .02), (.16, 1.22), (.15, 1.24), (0, 1.24)], 24); [k.rod((2.55, s * .5, .66), (2.80, s * .5, .60), .035, DARK, 8) for s in (-1, 1)]; k.box(lang - .18, lang, -.10, .10, .58, .70, STEEL, .012); f.meta['hook'] = [lang - .16, .64]; f.meta['open'] = True
    sitz = lambda x, y: (k.box(x - .20, x + .22, y - .22, y + .22, 1.10, 1.20, LEATHER, .03), k.box(x - .28, x - .20, y - .22, y + .22, 1.20, 1.60, LEATHER, .03)); [sitz(.38, y) for y in (-.56, 0, .56)]; vorn = [(.38, -.56, 1.20), (.38, .56, 1.20), (.38, 0, 1.20)]
    if art == 'gmc':  # 75 mm auf Sockel hinter der Scheibe, breiter Schild
        t = f.turm; f.meta['turret'] = (-.72, 0, .92); t.lathe((0, 0, 0), Z, [(.42, 0), (.42, .06), (.30, .12), (.26, .52), (.30, .60), (0, .60)], 28); t.hull([V(x, y, z) for x, y, z in ((.62, -.30, .62), (.62, .30, .62), (.50, -.95, 1.30), (.50, .95, 1.30), (.60, -.95, .80), (.60, .95, .80))] + [V(x - .014, y, z) for x, y, z in ((.62, -.30, .62), (.62, .30, .62), (.50, -.95, 1.30), (.50, .95, 1.30), (.60, -.95, .80), (.60, .95, .80))], None, 0); [t.hull([V(x, s * y, z) for x, y, z in ((.60, .95, .80), (.50, .95, 1.30), (.02, 1.02, 1.24), (.10, 1.02, .82))] + [V(x, s * (y - .012), z) for x, y, z in ((.60, .95, .80), (.50, .95, 1.30), (.02, 1.02, 1.24), (.10, 1.02, .82))], None, 0) for s in (-1, 1)]; t.hull([V(x, s * y, z) for s in (-1, 1) for x, y, z in ((.50, .94, 1.29), (.10, .98, 1.33), (.50, .94, 1.305), (.10, .98, 1.345))], None, 0); [t.hull([V(x, s * .20 + d, z) for x, z in ((-.18, .56), (.22, .56), (.14, .92), (-.12, .92)) for d in (-.02, .02)], None, .008) for s in (-1, 1)]
        g = f.rohr; f.meta['gun'] = (0, 0, .92); g.box(-.70, .85, -.11, .11, -.16, -.03, None, .02); g.lathe((-.78, 0, .06), X, [(0, 0), (.115, 0), (.115, .26), (.085, .28), (.078, 1.2), (.058, 2.20), (.068, 2.24), (.068, 2.40), (.0375, 2.40), (.0375, 2.2), (0, 2.2)], 26); f.meta['muzzle'] = (1.62, 0, .06); f.meta['seats'] = vorn[:2]
    else:
        for s in (-1, 1): k.box(lang + .15, -.30, min(s * .52, s * .92), max(s * .52, s * .92), 1.22, 1.28, LEATHER, .02); k.box(lang + .15, -.30, min(s * .90, s * .96), max(s * .90, s * .96), 1.28, 1.60, LEATHER, .02)
        n = 5 if art == 'm3' else 4; f.meta['seats'] = vorn + [(-.55 - (abs(lang) - 1.0) * i / (n - 1), s * .72, 1.28, 1.571 * s) for i in range(n) for s in (-1, 1)]
        if art == 'm2': rail = [(xb - .14, -.90), (xb - .06, 0), (xb - .14, .90), (lang + .1, .90), (lang + .06, 0), (lang + .1, -.90)]; k.tube([(x, y, zw + .14) for x, y in rail], .032, None, 9, True); [k.rod((x, s * .90, zw - .10), (x, s * .90, zw + .14), .018, None, 7) for x in (.2, -.8, -1.8, -2.5) for s in (-1, 1)]; mp = (xb - .26, .38, zw + .42)
        else: k.rod((-.18, 0, .90), (-.18, 0, zw + .16), .055, None, 14); mp = (-.18, 0, zw + .44)
        _brown50(f, mp)
    return f
def us_m2ht(): return _halb('us_m2ht', 'm2')
def us_m3ht(): return _halb('us_m3ht', 'm3')
def us_m3gmc(): return _halb('us_m3gmc', 'gmc')

def _gmc(id, offen):
    """GMC CCKW 2½ t mit geschlossenem Fahrerhaus der ersten Serie"""
    f = Fahrzeug(id, US); p = f.paint; k = f.rumpf; f.meta['tracked'] = False; r = .455; vx = 2.30; rad4(f, r, .19, (vx, -1.30, -2.42), 1.60, (1, 2), .58, 6); x0 = -3.18; k.box(x0 + .1, 3.05, -.38, .38, .66, .80, DARK, .02); sec = []
    for t in np.linspace(0, 1, 7): x = 1.42 + 1.36 * t; b = .58 - .12 * t; top = 1.62 - .10 * t; sec.append([(x, y, z) for y, z in ((b, .84), (b, top - .22), (b * .86, top - .07), (b * .5, top), (0, top + .01), (-b * .5, top), (-b * .86, top - .07), (-b, top - .22), (-b, .84))])
    k.skin(sec, None, False); k.box(2.74, 2.80, -.44, .44, .84, 1.50, None, .04); [k.box(2.80, 2.86, y - .012, y + .012, .82, 1.50, None, .004) for y in np.linspace(-.42, .42, 11)]; [k.box(2.80, 2.865, -.50, .50, z - .014, z + .014, None, .004) for z in (.84, 1.16, 1.48)]
    k.hull(spiegel([(1.46, .82, .80), (1.46, .86, 1.52), (1.24, .80, 2.12), (1.08, .74, 2.18), (.34, .76, 2.20), (.22, .82, 2.12), (.20, .88, 1.50), (.20, .86, .80)]), None, .05); W = platte_f(k, (1.47, -.82, 1.54), (1.47, .82, 1.54), (1.26, 0, 2.10)); W.haft = False; [(W.box(s * .39 - .34, s * .39 + .34, .06, .46, 0, .006, GLASS, 0), W.rahmen(s * .39 - .36, s * .39 + .36, .04, .48)) for s in (-1, 1)]
    for s in (-1, 1):
        S = quer(k.frame((.84, s * .868, 1.30), X * -s, Z), s); S.haft = True; S.rahmen(-.44, .44, -.44, .22, .012, .006); S.box(-s * .30 - .05, -s * .30 + .05, .10, .13, 0, .03, STEEL); S.haft = False; S2 = quer(k.frame((.84, s * .845, 1.80), X * -s, V(0, -s * .07, .56)), s); S2.haft = True; S2.box(-.36, .30, -.20, .20, 0, .006, GLASS, 0); S2.haft = False
        R = r + .13; bg = [(vx + math.cos(a) * R, r + .05 + math.sin(a) * R) for a in np.linspace(math.radians(18), math.radians(150), 13)] + [(1.44, .62), (.22, .56)]; k.skin([[(a, s * y, c + d) for a, c in bg] for y, d in ((.46, 0), (.92, 0), (.96, -.05))], None, False); k.skin([[(a, s * y, c - .014) for a, c in bg] for y in (.46, .95)], DARK, False); scheinwerfer(k, (2.62, s * .70, 1.24), .10, .12); k.box(-.55, .10, min(s * .52, s * .92), max(s * .52, s * .92), .62, .96, None, .03)
    k.box(3.06, 3.16, -1.0, 1.0, .62, .80, None, .02); k.box(x0 - .06, x0 + .1, -.10, .10, .62, .76, STEEL, .015); f.meta['hook'] = [x0 - .04, .68]; _pritsche(k, f, x0, .10, 1.06, 1.16, 1.86, None or p, offen, 6); f.meta['kabine'] = True
    if offen: f.meta['open'] = True
    else: _plane(k, x0 + .02, .08, 1.06, 1.84, 2.72, (0.105, 0.098, 0.055, 1)); f.meta.pop('seats', None)
    return f
def us_lkw(): return _gmc('us_lkw', False)
def us_lkw_offen(): return _gmc('us_lkw_offen', True)
def us_jeep():
    """Jeep von 1941 mit Stabgitter"""
    f = Fahrzeug('us_jeep', US); p = f.paint; k = f.rumpf; f.meta['tracked'] = False; r = .37; rad4(f, r, .16, (1.02, -1.02), 1.24, felge=.56, loch=5); k.box(-1.45, 1.42, -.36, .36, .42, .54, DARK, .02); hw = .74
    k.hull(spiegel([(1.36, .42, .56), (1.38, .42, .96), (1.30, .42, 1.00), (.42, .52, 1.06), (.42, .54, .56)]), None, .025); k.box(1.36, 1.40, -.52, .52, .54, .98, None, .015); G = k.frame((1.402, 0, .76), Y, Z); G.n = X; G.haft = True; [G.box(y - .018, y + .018, -.17, .18, 0, .006, DARK, 0) for y in np.linspace(-.28, .28, 9)]; G.haft = False
    k.box(-1.46, .44, -hw, hw, .48, .55, None, .01); k.hull(spiegel([(.44, .60, .55), (.44, .62, 1.05), (.36, .62, 1.08), (.32, .62, .55)]), None, .01)
    for s in (-1, 1):
        [k.hull([V(x, s * y, z) for x, z in q for y in (hw - .025, hw)], None, .004) for q in ([(.44, .55), (.44, 1.0), (.30, .96), (.16, .70), (.12, .55)], [(.12, .55), (.12, .64), (-.38, .64), (-.38, .55)], [(-.38, .55), (-.38, .64), (-.52, .90), (-1.46, .94), (-1.46, .55)])]; k.box(-1.40, -.62, min(s * .52, s * .74), max(s * .52, s * .74), .84, .87, None, .006)
        bg = [(1.02 + .50, .78), (1.02 + .42, .86), (1.02 - .36, .87), (.44, .74)]; k.skin([[(a, s * y, c) for a, c in bg] for y in (.42, .77)], None, False, False); k.skin([[(a, s * y, c - .012) for a, c in bg] for y in (.42, .77)], DARK, False, False); k.skin([[(a, s * .77, c - d) for a, c in bg] for d in (0, .05)], None, False, False); k.lathe((1.385, s * .40, .80), X, [(.085, 0), (.085, .02), (.075, .03), (0, .035)], 18, LAMP)
    k.box(-1.48, -1.45, -hw, hw, .55, .94, None, .006); k.reifen((-1.57, .24, .80), .35, .15, ax=(1, 0, 0)); k.box(1.50, 1.56, -.66, .66, .46, .55, None, .012); [k.rod((1.3, y, .5), (1.52, y, .5), .02, DARK, 7) for y in (-.28, .28)]; [k.rod(a, b, .014, None, 6) for a, b in (((.40, -.60, 1.06), (.28, -.60, 1.46)), ((.40, .60, 1.06), (.28, .60, 1.46)), ((.28, -.60, 1.46), (.28, .60, 1.46)), ((.40, -.60, 1.08), (.40, .60, 1.08)))]; k.hull([(x, y, z) for x, z in ((.405, 1.08), (.395, 1.08), (.285, 1.45), (.275, 1.45)) for y in (-.59, .59)], GLASS)
    [(k.box(-.30, .10, y - .21, y + .21, .66, .74, (0.090, 0.083, 0.045, 1), .03), k.box(-.38, -.30, y - .21, y + .21, .74, 1.10, (0.090, 0.083, 0.045, 1), .03)) for y in (-.36, .36)]; k.box(-1.18, -.78, -.44, .44, .66, .74, (0.090, 0.083, 0.045, 1), .03); k.box(-1.26, -1.18, -.44, .44, .74, 1.08, (0.090, 0.083, 0.045, 1), .03); k.tube([(.16 - .04 * math.sin(a), -.36 + .19 * math.cos(a), 1.0 + .18 * math.sin(a)) for a in np.linspace(0, 6.283, 17)], .012, DARK, 5); k.box(-1.62, -1.46, -.05, .05, .46, .54, STEEL, .01); f.meta['seats'] = [(-.10, -.36, .74), (-.10, .36, .74), (-.98, -.22, .74), (-.98, .22, .74)]; f.meta['open'] = True; f.meta['hook'] = [-1.60, .50]; return f
def us_dodge():
    """Dodge ½ t, offener Kommando- und Waffenträger von 1941, auch Zugwagen der 37-mm-Pak"""
    f = Fahrzeug('us_dodge', US); p = f.paint; k = f.rumpf; f.meta['tracked'] = False; r = .42; rad4(f, r, .19, (1.42, -1.42), 1.52, felge=.58, loch=5); k.box(-2.15, 2.0, -.36, .36, .54, .68, DARK, .02); sec = []
    for t in np.linspace(0, 1, 7): x = .62 + 1.22 * t; b = .54 - .14 * t; top = 1.40 - .08 * t; sec.append([(x, y, z) for y, z in ((b, .72), (b, top - .22), (b * .86, top - .07), (b * .5, top), (0, top + .01), (-b * .5, top), (-b * .86, top - .07), (-b, top - .22), (-b, .72))])
    k.skin(sec, None, False); k.box(1.80, 1.88, -.38, .38, .72, 1.30, None, .05); G = k.frame((1.882, 0, 1.0), Y, Z); G.n = X; G.haft = True; [G.box(-.28, .28, z - .012, z + .012, 0, .006, DARK, 0) for z in np.linspace(-.20, .20, 9)]; G.haft = False; k.hull(spiegel([(.64, .78, .66), (.64, .80, 1.36), (.52, .80, 1.42), (.50, .82, .66)]), None, .02); hw = .88; k.box(-2.12, .56, -hw, hw, .66, .74, None, .01)
    for s in (-1, 1):
        [k.box(a, b, min(s * (hw - .03), s * hw), max(s * (hw - .03), s * hw), .70, z, None, .005) for a, b, z in ((.30, .56, 1.34), (-.38, .30, .84), (-2.12, -.38, 1.26))]; R = r + .12
        for x, a0, a1, ex in ((1.42, 15, 150, [(.62, .54), (-.30, .50)]), (-1.42, 20, 165, [])): bg = [(x + math.cos(a) * R, r + .05 + math.sin(a) * R) for a in np.linspace(math.radians(a0), math.radians(a1), 12)] + ex; k.skin([[(a, s * y, c + d) for a, c in bg] for y, d in ((.46 if x > 0 else .86, 0), (.94, 0), (.97, -.05))], None, False); k.skin([[(a, s * y, c - .014) for a, c in bg] for y in (.46 if x > 0 else .86, .96)], DARK, False)
        scheinwerfer(k, (1.72, s * .62, 1.12), .10, .10)
    k.box(-2.13, -2.09, -hw, hw, .70, 1.26, None, .008); k.box(2.02, 2.10, -.86, .86, .56, .70, None, .015); [k.rod(a, b, .015, None, 6) for a, b in (((.56, -.74, 1.42), (.46, -.74, 1.86)), ((.56, .74, 1.42), (.46, .74, 1.86)), ((.46, -.74, 1.86), (.46, .74, 1.86)))]; k.hull([(x, y, z) for x, z in ((.565, 1.44), (.555, 1.44), (.465, 1.85), (.455, 1.85)) for y in (-.73, .73)], GLASS); [(k.box(-.32, .10, y - .24, y + .24, .92, 1.02, LEATHER, .03), k.box(-.40, -.32, y - .24, y + .24, 1.02, 1.42, LEATHER, .03)) for y in (-.40, .40)]
    [k.box(-2.0, -.52, min(s * .46, s * .82), max(s * .46, s * .82), 1.08, 1.13, WOOD, .008) for s in (-1, 1)]; k.box(-2.26, -2.1, -.08, .08, .56, .68, STEEL, .012); k.reifen((.0, 1.03, .92), .38, .16) if False else None; f.meta['seats'] = [(-.10, -.40, 1.02), (-.10, .40, 1.02)] + [(-.85 - .75 * i, s * .64, 1.13, 1.571 * s) for i in range(2) for s in (-1, 1)]; f.meta['open'] = True; f.meta['hook'] = [-2.24, .62]; return f
def us_moto():
    """Harley-Davidson WLA: das V2-Gespann ohne Beiwagen, in die Mitte gerückt"""
    q = _gespann('us_moto', US, True); f = Fahrzeug('us_moto', US); f.meta.update(tracked=False, open=True, seats=[(-.16, 0, .85)]); r = .33; R = [p_ for p_ in q.parts if p_[0] == 4][0][1]; f.rad(R, (.78, 0, .34), .34, 0, True); f.rad(R, (-.64, 0, .34), .34, 0, False); P, N, C = q.rumpf.get(); T = P.reshape(-1, 3, 3); ix = np.arange(len(P)).reshape(-1, 3)[T[:, :, 1].max(1) < .24].reshape(-1); f.rumpf.add(P[ix] + V(0, .30, 0), N[ix], C[ix]); f.rumpf.box(-.98, -.60, -.13, .13, .72, .86, LEATHER, .03); f.meta['half'] = 1.12; return f
ALLE = [us_m1cc, us_m2a2, us_m2a4, us_stuart, us_m2med, us_lee, us_scout, us_m2ht, us_m3ht, us_m3gmc, us_lkw, us_lkw_offen, us_jeep, us_dodge, us_moto]
if __name__ == '__main__': main(ALLE, '/tmp/us.jpg')
