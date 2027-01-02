"""Deutsche Spähwagen, Schützenpanzerwagen, Zugkraftwagen und Kfz"""
from teile import *
def seite(k, a, b, c):
    """Ebene durch drei Punkte einer Seitenplatte: a hinten unten, b vorn unten, c oben; Normale nach aussen"""
    a, b, c = V(*a), V(*b), V(*c); s = 1 if a[1] > 0 else -1; u = (a - b) if s > 0 else (b - a); m = (a + b) / 2; F = k.frame(m, u, c - m); F.n = F.n if F.n[1] * s > 0 else -F.n; F.s = s; F.haft = True; return F
def platte_f(k, l, r, ob):
    """Ebene einer Stirn- oder Heckplatte: linke, rechte Ecke unten, Punkt oben"""
    l, r, ob = V(*l), V(*r), V(*ob); m = (l + r) / 2; F = k.frame(m, r - l, ob - m); F.haft = True; return F
def spiegel(l): return [(x, s * y, z) for x, y, z in l for s in (-1, 1)]

def _spaeh4(id):
    f = Fahrzeug(id, DE); f.meta['tracked'] = False; k = f.rumpf; r = .44; xs = (1.36, -1.44); rad4(f, r, .22, xs, 1.62)
    k.hull(spiegel([(2.16, .40, 1.0), (.72, .94, .97), (-.86, .94, .97), (-2.36, .60, 1.02), (.56, .50, 1.40), (-.78, .54, 1.40), (-1.95, .46, 1.32), (2.30, .36, .72), (.62, .56, .46), (-.72, .56, .46), (-2.28, .42, .62), (1.9, .34, .48)]), None, .012)
    kf = [(.56, 0, 1.40)]; v = platte_f(k, (2.16 - .02, -.40, 1.0), (2.16 - .02, .40, 1.0), (.56, 0, 1.40)); L = 1.65
    for y in (-.26, .26): v.seh(y, 1.36, .30, .15, .05)
    v.luke(-.24, .24, .28, .78, .014, 1, False)
    for s in (-1, 1):
        # eckige Kotflügel
        for x in xs: k.both(lambda q: None); p = [(x - .62, .72), (x - .46, .98), (x + .40, .98), (x + .60, .70)]; [k.hull([V(a[0], s * y, a[1] + h) for a in (p0, p1) for y in (.60, .975) for h in (-.012, 0)], None) for p0, p1 in zip(p, p[1:])]; k.hull([V(a, s * y, z) for a, z in p for y in (.955, .97)], None)
        S = seite(k, (-.86, s * .94, .97), (.72, s * .94, .97), (0, s * .52, 1.40)); S.luke(-.26, .22, .06, .50, .016, 0, False); S.seh(-s * .55, .26, .20, .09); S.kreuz(s * .55, .28, .14); U = seite(k, (-.72, s * .56, .46), (.62, s * .56, .46), (0, s * .94, .97)); k.lampe((2.02, s * .60, 1.03), .085, None, .12); H = seite(k, (-2.36, s * .60, 1.02), (-.86, s * .94, .97), (-1.4, s * .50, 1.36)); H.gitter(-.40, .30, .10, .34, 7)
        k.rod((2.0, s * .92, .80), (2.0, s * .92, 1.32), .006, DARK, 5); k.ball((2.0, s * .92, 1.33), .02, WHITE, 8); k.topf((-1.95, s * .80, .98), (-1.35, s * .92, .98), .05)
    hk = platte_f(k, (-2.36, .58, 1.02), (-2.36, -.58, 1.02), (-1.95, 0, 1.32)); hk.n = V(-.6, 0, .8); hk.v = norm(V(.41, 0, .30)); hk.haft = False; hk.gitter(-.40, .40, .05, .44, 10, .03); k.reifen((-.10, 1.02, .74), .40, .19); k.box(-.55, .40, -1.02, -.80, .52, .80, None, .015); k.box(2.20, 2.27, -.80, .80, .52, .60, None, .01); [k.rod((1.8, y, .56), (2.22, y, .56), .025, DARK, 8) for y in (-.28, .28)]; k.quad((2.312, -.24, .73), (2.312, .24, .73), (2.232, .24, .86), (2.232, -.24, .86), X, WHITE)
    T = k.frame((-1.25, 0, 1.37), X, Y); T.gitter(-.38, .20, -.36, .36, 7); return f, k
def de_sdkfz221(mg_=True, id='de_sdkfz221'):
    f, k = _spaeh4(id); t = f.turm; f.meta['turret'] = (-.10, 0, 1.39); pl = [(.52, .16), (.32, .44), (-.32, .44), (-.52, .16), (-.52, -.16), (-.32, -.44), (.32, -.44), (.52, -.16)]; t.loft(pl, [(0, 1.08), (.30, .92)], cap=(False, False)); t.loft(pl, [(.295, .88), (.02, 1.02)], DARK, cap=(False, False)); t.loft(pl, [(.30, .92), (.302, .88)], cap=(False, False)); t.loft(pl, [(.0, 1.0), (.01, 1.0)], DARK, cap=(False, True)); f.meta['open'] = True; f.meta['hatch'] = (-.18, 0, .30)
    F = t.frame((.51, 0, .17), Y, V(-.06, 0, .3)); F.seh(-.10, .02, .12, .06, .02)
    for s in (-1, 1): t.rod((-.36, s * .20, .30), (-.42, s * .30, .52), .012); t.hull([(x, s * y, z) for x, y, z in ((.38, .06, .31), (-.38, .06, .31), (.34, .36, .31), (-.34, .36, .31), (.30, .42, .56), (-.30, .42, .56), (.32, .40, .56))], shade(DARK, 2)) if False else [t.rod((x0, s * .37, .31), (x0 * .9, s * .47, .56), .008) for x0 in (-.34, -.17, 0, .17, .34)] + [t.rod((-.31, s * .47, .56), (.31, s * .47, .56), .010), t.rod((-.325, s * .42, .44), (.325, s * .42, .44), .008)]
    g = f.rohr; f.meta['gun'] = (.42, .04, .28); g.box(-.42, .10, -.035, .035, -.05, .05, STEEL, .01); mg(g, (.10, 0, .01), .62, .024); g.rod((-.1, 0, -.04), (-.12, 0, -.24), .03, DARK); f.meta['muzzle'] = (.72, 0, .01); return f
def de_sdkfz223():
    f = de_sdkfz221(id='de_sdkfz223'); k = f.rumpf; z = 1.98; p = [(.55, -.62, z), (.55, .62, z), (-1.75, .62, z - .05), (-1.75, -.62, z - .05)]; k.tube(p + [p[0]], .020, None, 7); k.rod((-.6, -.62, z - .025), (-.6, .62, z - .025), .012)
    for x, y, b in ((.50, .62, 1.38), (.50, -.62, 1.38), (-1.70, .62, 1.18), (-1.70, -.62, 1.18)): k.rod((x, y * .84, b - .12), (x, y, z - .02), .016, None, 7); k.lathe((x, y * .84, b - .10), Z, [(.03, 0), (.03, .06), (0, .07)], 8, DARK)
    k.antenne((-.95, .60, 1.28), 1.0); return f
def de_sdkfz222():
    """Turm und Räder aus dem gelieferten Modell, Wanne neu nach Foto (die gelieferte Wanne hat eine zu breite, flache Nase)"""
    f, k = _spaeh4('de_sdkfz222'); a = neun.modell('de_sdkfz222'); f.turm = a.turm; f.rohr = a.rohr; f.meta['turret'] = (-.12, 0, 1.40); f.meta['gun'] = a.meta['gun']; f.meta['muzzle'] = a.meta['muzzle']; f.meta['open'] = True; f.meta['hatch'] = (-.25, .1, .30); return f

def _acht(id):
    f = Fahrzeug(id, DE); f.meta['tracked'] = False; k = f.rumpf; r = .47; xs = (2.02, .68, -.72, -2.06); rd = rad_reifen(r, .23, f.paint, 6)
    for i, x in enumerate(xs): f.raeder_l(rd, x, r, .83, r, i < 2)
    f.meta['lenk8'] = True
    k.hull(spiegel([(2.62, .62, 1.12), (1.10, .96, 1.18), (-2.20, .96, 1.18), (-2.86, .70, 1.14), (1.42, .58, 1.72), (-.70, .66, 1.76), (-2.45, .56, 1.50), (2.76, .50, .82), (1.2, .52, .52), (-2.2, .52, .52), (-2.80, .50, .74), (2.35, .44, .52)]), None, .014)
    v = platte_f(k, (2.62, -.62, 1.12), (2.62, .62, 1.12), (1.42, 0, 1.72)); v.seh(-.27, 1.12, .36, .16, .05); v.seh(.27, 1.12, .36, .16, .05); v.luke(-.44, -.04, .30, .74, .014, 0); v.luke(.04, .44, .30, .74, .014, 0)
    for s in (-1, 1):
        p = [(2.92, .78), (2.62, 1.08), (-2.72, 1.08), (-3.0, .80)]  # durchgehende Kotflügel
        for p0, p1 in zip(p, p[1:]): k.hull([V(a[0], s * y, a[1] + h) for a in (p0, p1) for y in (.55, 1.10) for h in (-.014, 0)], None); k.hull([V(a[0], s * y, a[1] + h) for a in (p0, p1) for y in (1.088, 1.10) for h in (-.10, 0)], None)
        kasten(k, -.42, .38, min(s * .80, s * 1.08), max(s * .80, s * 1.08), .52, 1.06); S = seite(k, (-2.20, s * .96, 1.18), (1.10, s * .96, 1.18), (.0, s * .62, 1.75)); S.seh(-s * 1.15, .34, .24, .10); S.seh(s * .35, .36, .22, .10); S.luke(-s * .55 - .24, -s * .55 + .24, .05, .46, .016, 0, False); S.kreuz(s * .95, .28, .15); S.gitter(s * 1.45 - .22, s * 1.45 + .22, .10, .40, 6); k.lampe((2.52, s * .92, 1.24), .09); k.rod((2.7, s * 1.06, 1.0), (2.7, s * 1.06, 1.62), .007, DARK, 5); k.ball((2.7, s * 1.06, 1.63), .022, WHITE, 8); k.topf((-2.6, s * .95, 1.18), (-1.6, s * .98, 1.18), .07); T = k.frame((0, s * 1.02, 1.085), X, Y * s); T.n = Z; T.werkzeug('spaten' if s < 0 else 'axt', -1.35, 0, .9)
    D = k.frame((-1.55, 0, 1.64), V(1, 0, .148), Y); D.n = V(-.148, 0, 1); D.gitter(-.55, .55, -.50, -.04, 9); D.gitter(-.55, .55, .04, .50, 9); k.box(2.72, 2.82, -1.0, 1.0, .60, .70, None, .015); [k.rod((2.2, y, .62), (2.76, y, .65), .03, DARK, 8) for y in (-.35, .35)]; k.quad((2.83, -.28, .84), (2.83, .28, .84), (2.79, .28, .96), (2.79, -.28, .96), X, WHITE); k.reifen((-2.96, 0, 1.0), .42, .20, None, (1, 0, 0))
    t = f.turm; f.meta['turret'] = (.22, 0, 1.76); pl = [(.72, .34), (.18, .70), (-.40, .64), (-.72, .34)]; h = .48; t.lathe((0, 0, -.02), Z, [(.62, 0), (.62, .04)], 36, DARK); t.hull(spiegel([(x, y, .02) for x, y in pl] + [(x * .80, y * .74, h - (.05 if x > .5 else 0)) for x, y in pl]), None, .012); U = t.frame((-.16, 0, h), X, Y); U.luke(-.24, .24, -.40, -.02, .018, 1); U.luke(-.24, .24, .02, .40, .018, 1); f.meta['hatch'] = (-.16, -.20, h)
    for s in (-1, 1): Q = seite(t, (-.40, s * .64, .02), (.18, s * .70, .02), (-.1, s * .50, h)); Q.seh(0, .26, .2, .09)
    g = f.rohr; f.meta['gun'] = (.64, 0, .24); g.box(-.02, .08, -.26, .26, -.15, .15, None, .02); rohr(g, 1.05, .020, .030, .30, .052, x0=.06); mg(g, (.08, .18, 0), .38); f.meta['muzzle'] = (1.12, 0, 0); return f, k
def de_sdkfz231(): return _acht('de_sdkfz231')[0]
def de_sdkfz232():
    f, k = _acht('de_sdkfz232'); z = 2.74; pts = []  # grosse Rahmenantenne, vorn schmaler, auf vier Stützen; der Turm dreht darunter
    p = [(1.20, -.52, z + .02), (1.45, -.30, z + .04), (1.45, .30, z + .04), (1.20, .52, z + .02), (-2.35, .80, z - .20), (-2.55, .55, z - .22), (-2.55, -.55, z - .22), (-2.35, -.80, z - .20)]; k.tube(p + [p[0]], .024, None, 8)
    for x, w_ in ((.55, .57), (-.45, .66), (-1.45, .74)): zz = z + .02 - (1.2 - x) / 3.55 * .22; k.rod((x, -w_, zz), (x, w_, zz), .014, None, 7)
    for s in (-1, 1): k.rod((-2.30, s * .56, 1.50), (-2.32, s * .80, z - .20), .020, None, 8); k.rod((-1.30, s * .62, 1.68), (-1.40, s * .73, z - .15), .016, None, 8); k.rod((-1.9, s * .60, 1.58), (-2.32, s * .80, z - .22), .012, None, 7)
    t = f.turm; t.rod((-.05, 0, .46), (-.05, 0, z - 1.80), .030, None, 10); t.lathe((-.05, 0, z - 1.86), Z, [(.06, 0), (.06, .05), (0, .06)], 12); return f

# --- Halbkettenfahrzeuge
def _spw(id, lang, offen=True):
    """251 (lang) und 250 (kurz): Haube, geneigte Wände, Schachtellaufwerk"""
    f = Fahrzeug(id, DE); k = f.rumpf; G = 1 if lang else .82; H = 1.74 if lang else 1.64; hinten = -2.88 if lang else -2.22; vx = 1.98 if lang else 1.58; nose = 2.86 if lang else 2.34; fs = .92 if lang else .70; Wb = 1.03 if lang else .96; bz = 1.12 if lang else 1.05; ob = .80 if lang else .74
    r = .475 if lang else .42; rd = rad_reifen(r, .19, f.paint, 8); f.raeder_l(rd, vx, r, .80 if lang else .76, r, True); rr = .275 if lang else .26; wx = [.30, -.12, -.54, -.96, -1.38, -1.80] if lang else [.10, -.32, -.74, -1.16]
    halbkette(f, .80 if lang else .74, .28 if lang else .24, wx, rr, ((.82, .56, .30) if lang else (.62, .52, .28)), ((-2.24, .47, .27) if lang else (-1.60, .43, .25)), .14)
    # Motorvorbau: Nase, schräge Haube, Seiten nach innen geneigt
    k.hull(spiegel([(nose, .42, .98), (nose - .30, .66, 1.02), (fs - .05, .84, bz + .02), (nose - .06, .36, .72), (nose - .30, .46, .62), (fs, .52, .60), (nose - .42, .44, 1.14), (fs, .62, 1.34 if lang else 1.26)]), None, .012)
    NP = platte_f(k, (nose - .03, -.40, .80), (nose - .03, .40, .80), (nose - .42, 0, 1.14)); fz = 1.34 if lang else 1.26; HF = platte_f(k, (nose - .42, -.44, 1.14), (nose - .42, .44, 1.14), (fs, 0, fz)); ll = nose - .42 - fs; HF.luke(-.40, -.01, .12, ll - .15, .014, 0); HF.luke(.01, .40, .12, ll - .15, .014, 0)
    N2 = k.frame((nose - .02, 0, .86), Y, V(-.05, 0, .25)); N2.n = V(1, 0, .15); N2.box(-.30, .30, -.10, .10, 0, .02); N2.bolts((-.26, -.07), (.26, -.07), 6); N2.bolts((-.26, .07), (.26, .07), 6)
    th = .016; sx = fs - .42; hr = hinten + .30
    # Windschutzplatte mit zwei Sehklappen, Seiten, Heck
    k.hull([V(x, s * y, z) + V(d, 0, 0) for x, y, z in ((fs + .04, .84, bz + .06), (fs + .02, .62, fz - .02), (sx, .66, H)) for s in (-1, 1) for d in (0, -.02)], None); WS = platte_f(k, (fs + .02, -.6, fz - .02), (fs + .02, .6, fz - .02), (sx, 0, H)); WS.seh(-.32, .24, .38, .16, .05); WS.seh(.32, .24, .38, .16, .05)
    for s in (-1, 1):
        k.sheet((fs + .02, s * .84, bz), (hr, s * Wb, bz), (hr + .16, s * ob * .92, H), (sx, s * .66, H), th); k.sheet((fs + .02, s * .84, bz), (hr, s * Wb, bz), (hr + .10, s * .60, .62), (fs, s * .52, .62), th)
        S = seite(k, (hr, s * Wb, bz), (fs, s * .84, bz), ((hr + sx) / 2, s * (ob * .92 + .66) / 2, H)); S.kreuz(s * .62, .30, .15, 41); S.seh(-s * ((fs - hr) / 2 - .62), .36, .22, .09); S.bolts((-(fs - hr) / 2 + .1, .05), ((fs - hr) / 2 - .1, .05), 16)
        for x0, x1 in ((fs - .3, -.4), (-.45, hr + .25)) if lang else ((fs - .25, hr + .25),): kasten(k, min(x0, x1), max(x0, x1), min(s * .86, s * 1.045), max(s * .86, s * 1.045), .84, bz - .04)
        k.box(hr + .05, fs, min(s * .55, s * 1.04), max(s * .55, s * 1.04), .815, .835); R = r + .10; bogen = [(vx + math.cos(a) * R, r + .03 + math.sin(a) * R) for a in np.linspace(math.radians(15), math.radians(172), 9)]
        for p0, p1 in zip(bogen, bogen[1:]): k.hull([V(a[0], s * y, a[1] + h) for a in (p0, p1) for y in (.50, .93) for h in (-.012, 0)], None)
        k.hull([V(a[0], s * y, a[1] + h) for a in (bogen[-1], (fs - .1, .83)) for y in (.55, 1.0) for h in (-.012, 0)], None); k.lampe((vx + .20, s * .60, r + R + .12), .085); k.rod((nose - .06, s * .98, .62), (nose - .06, s * .98, 1.40), .007, DARK, 5); k.ball((nose - .06, s * .98, 1.41), .022, WHITE, 8)
        # Heckklappen
        if offen or not lang: k.sheet((hr, s * Wb, bz), (hinten, s * .02, bz + .02), (hr + .16, s * .02, H - .02), (hr + .16, s * ob * .92, H), th); k.sheet((hr, s * Wb, bz), (hinten, s * .02, bz + .02), (hr + .10, s * .02, .62), (hr + .10, s * .60, .62), th)
    B = k; B.box(nose - .12, nose - .03, -.98, .98, .52, .61, None, .02); [k.rod((nose - .6, y, .60), (nose - .08, y, .57), .028, DARK, 8) for y in (-.36, .36)]; B.quad((nose - .02, -.27, .60), (nose - .02, .27, .60), (nose - .02, .27, .71), (nose - .02, -.27, .71), X, WHITE); k.box(hr + .1, fs - .05, -.52, .52, .60, .64, shade(DE, .8), 0); k.rod((hr - .05, 0, .60), (hinten - .12, 0, .58), .035, STEEL)
    if offen:
        for s in (-1, 1):
            k.box(hr + .25, -.15 if lang else -.45, min(s * .42, s * .76), max(s * .42, s * .76), .92, .98, LEATHER, .02); k.sheet((hr + .22, s * .80, 1.0), (-.12 if lang else -.42, s * .74, 1.0), (-.12 if lang else -.42, s * .66, 1.40), (hr + .25, s * .70, 1.40), .04, LEATHER); spw_sitz(k, (.18 if lang else -.05, s * .36, .98)); k.box(hr + .3, -.2 if lang else -.5, min(s * .44, s * .70), max(s * .44, s * .70), .64, .92, shade(DE, .7))
        k.tube([(.46 if lang else .22, -.36 + .17 * math.cos(a), 1.22 + .17 * math.sin(a)) for a in np.linspace(0, 6.283, 17)], .012, DARK, 5)
    seats = [(.14 if lang else -.08, -.36, .98), (.14 if lang else -.08, .36, .98)]; n = 4 if lang else 2
    for i in range(n): x = (-.45 - i * .52) if lang else (-.80 - i * .48); seats += [(x, -.56, .98, 1.57), (x, .56, .98, -1.57)]
    f.meta['seats'] = seats; f.meta['open'] = offen; f.meta['sx'] = sx; f.meta['H'] = H; k.antenne((fs - .30, .92, bz + .05), 1.6); return f, k
def _mgstand(f, x, z, schild=True):
    t = f.turm; f.meta['turret'] = (x, 0, z); t.rod((0, 0, -.10), (0, 0, .14), .03, None, 10); g = f.rohr; f.meta['gun'] = (0, 0, .18); g.box(-.55, .18, -.035, .035, -.05, .05, STEEL, .01); g.hull([(x_, y, z_) for x_, z_ in ((-.55, .02), (-.85, .05), (-.55, -.04), (-.85, -.10)) for y in (-.022, .022)], WOOD); mg(g, (.18, 0, .01), .62, .025); g.lathe((-.15, -.09, -.01), Y, [(.08, -.05), (.08, .05), (0, .05)], 14, DARK)
    if schild:
        g.sheet((.12, -.40, -.14), (.12, -.06, -.14), (.02, -.06, .30), (.02, -.34, .30), .012); g.sheet((.12, .06, -.14), (.12, .40, -.14), (.02, .34, .30), (.02, .06, .30), .012); g.sheet((.12, -.40, -.14), (-.14, -.52, -.14), (-.18, -.44, .28), (.02, -.34, .30), .012); g.sheet((.12, .40, -.14), (-.14, .52, -.14), (-.18, .44, .28), (.02, .34, .30), .012); g.sheet((.065, -.08, .10), (.065, .08, .10), (.02, .08, .30), (.02, -.08, .30), .010)
    f.meta['muzzle'] = (.80, 0, .01); f.meta['hatch'] = (-.62, 0, -.02); f.meta['ring'] = True
def de_sdkfz251b():
    f, k = _spw('de_sdkfz251b', True); _mgstand(f, f.meta['sx'] - .02, f.meta['H'] + .02); k.rod((-2.3, 0, 1.74), (-2.45, 0, 2.02), .02); return f
def de_sdkfz25110():
    f, k = _spw('de_sdkfz25110', True); t = f.turm; f.meta['turret'] = (.42, 0, 1.76); t.lathe((0, 0, -.05), Z, [(.30, 0), (.30, .05), (.16, .08), (.12, .16)], 20); f.meta['gun'] = (.10, 0, .30); g = f.rohr; g.box(-.60, .16, -.09, .09, -.08, .08, None, .015); g.box(-.76, -.56, -.08, .08, -.08, .09, STEEL, .015); rohr(g, 1.50, .026, .036, .55, .050, True, x0=.12)
    g.sheet((.20, -.72, -.26), (.20, -.10, -.26), (.0, -.10, .34), (.0, -.52, .34), .014); g.sheet((.20, .10, -.26), (.20, .72, -.26), (.0, .52, .34), (.0, .10, .34), .014); g.sheet((.115, -.12, .0 + .10), (.115, .12, .10), (.0, .12, .34), (.0, -.12, .34), .014); [g.bolts((.02 + .18 * q, s * .42, .28 - .5 * q), (.02 + .18 * q, s * .16, .28 - .5 * q), 3, X) for q in (.1, .9) for s in (-1, 1)]; f.meta['muzzle'] = (1.62, 0, 0); f.meta['hatch'] = (-.62, -.30, -.02); f.meta['seats'] = f.meta['seats'][:5]; f.meta['ring'] = True
    k.box(-1.6, -1.0, -.30, .30, .64, .95, shade(DE, .9), .01); return f
def de_sdkfz250(): f, k = _spw('de_sdkfz250', False); _mgstand(f, f.meta['sx'] - .02, f.meta['H'] + .02); return f
def de_sdkfz253():
    f, k = _spw('de_sdkfz253', False, False); H = f.meta['H']; sx = f.meta['sx']; k.hull(spiegel([(sx + .01, .67, H - .02), (sx - .1, .60, H + .06), (-1.75, .68, H - .02), (-1.60, .58, H + .06)]), None, .012); k.lathe((-.42, 0, H + .05), Z, [(.42, 0), (.42, .09), (.38, .12), (0, .12)], 28); D = k.frame((-.42, 0, H + .17), X, Y); D.luke(-.24, .24, -.26, .26, .015, 1); k.lathe((-1.15, .30, H + .06), Z, [(.20, 0), (.20, .05), (0, .06)], 20); k.rod((-.05, -.16, H + .1), (-.05, -.16, H + .38), .03, DARK, 8); k.box(-.09, .02, -.20, -.12, H + .32, H + .42, DARK, .01)
    f.meta['hatch'] = (-.42, 0, H + .17); f.meta['seats'] = []; dachmg(k, (.33, 0, H + .42), H + .05, 'mg34'); f.meta['gun'] = (.33, 0, H + .42); f.meta['muzzle'] = (.74, 0, 0); k.antenne((-1.45, -.60, H), 1.8); return f

def _zgkw(id, L, W, vx, r, nase, haube, trieb, wx, rr, leit, tc, kw, reihen, wandz=1.45, haubz=1.62, plane=True, steh=True, heck=None, kisten=False):
    """Zugkraftwagen: runde Haube, Kühler, geschwungene Kotflügel, offene Sitzreihen, zurückgeklapptes Verdeck"""
    f = Fahrzeug(id, DE); p = f.paint; k = f.rumpf; heck = heck or -L / 2 + .05; hw = W / 2; rd = rad_reifen(r, .19 if L < 5.6 else .24, p, 8 if L < 5.6 else 6); f.raeder_l(rd, vx, r, hw - .16, r, True); halbkette(f, tc, kw, wx, rr, trieb, leit, .14 if L < 5 else .16)
    sec = []; sch = haube  # x der Spritzwand
    for t in np.linspace(0, 1, 9):
        x = sch + (nase - sch) * t; b = (.50 + .06 * (L > 5.6)) * (1 - .22 * t); top = haubz - .10 * t ** 2; sec.append([(x, y, z) for y, z in [(b, .80), (b, top - .22), (b * .96, top - .10), (b * .82, top - .03), (b * .55, top), (0, top + .015), (-b * .55, top), (-b * .82, top - .03), (-b * .96, top - .10), (-b, top - .22), (-b, .80)]])
    k.skin(sec, None, False); b = (.50 + .06 * (L > 5.6)) * .80; zt = haubz - .11; k.box(nase - .05, nase + .03, -b - .02, b + .02, .72, zt, None, .025); k.box(nase + .025, nase + .035, -b + .05, b - .05, .80, zt - .08, DARK, 0)
    for y in np.linspace(-b + .07, b - .07, 13): k.box(nase + .032, nase + .05, y - .010, y + .010, .80, zt - .08, None, 0)
    for s in (-1, 1):
        for i in range(9): x = sch + .25 + i * .075; t = (x - sch) / (nase - sch); bb = (.50 + .06 * (L > 5.6)) * (1 - .22 * t); k.box(x, x + .022, s * bb - .008, s * bb + .012 * s, 1.02, haubz - .32, shade(p, .8), 0)
        R = r + .13; bg = [(vx + math.cos(a) * R, r + .02 + math.sin(a) * R) for a in np.linspace(math.radians(5), math.radians(150), 13)]; tx = trieb[0] + trieb[2] + .10; bg += [(tx + .05, .62)] if bg[-1][0] > tx + .1 else []
        yi = (.46 if L < 5.6 else .52)
        def blech(q, y0, y1):
            q = [(a, s * y0 + 0, c) for a, c in q]; n_ = 6; rings = []
            for a, _, c in q: rings.append([(a, s * (y0 + (y1 - y0) * j / n_), c - (.05 * max(0, (j / n_ - .7) / .3) ** 2)) for j in range(n_ + 1)])
            k.skin(rings, None, False); k.skin([[(a, y, c - .012) for a, y, c in g_] for g_ in rings], DARK, False)
        blech(bg, yi, hw); zk = trieb[1] + trieb[2] + .13; kt = [(tx + .02, .60), (trieb[0] + trieb[2] * .8, zk - .10), (trieb[0], zk), (heck + .25, zk - .02), (heck + .02, zk - .16)]; blech(kt, tc - kw * .9, hw); k.lampe((vx + .12, s * (yi + .05), r + R + .17), .10, None, .16, L < 5); k.box(nase - .1, nase + .24, s * .40 - .04, s * .40 + .04, .56, .66, DARK, .01); k.rod((nase + .1, s * (hw - .04), .72), (nase + .1, s * (hw - .04), 1.5), .008, DARK, 5); k.ball((nase + .1, s * (hw - .04), 1.51), .024, WHITE, 8)
        zf = zk + .02; k.box(heck + .05, sch, min(s * (hw - .10), s * (hw - .06)), max(s * (hw - .10), s * (hw - .06)), zf - .04, zf + .20, None, .008)  # niedrige Bordwand, dazwischen offene Einstiege
        rl = [sch - .55 - i * (.78 if L > 5 else .74) for i in range(reihen)]
        for x in rl: k.hull([(a, s * y, z) for a, z in ((x - .32, zf), (x + .10, zf), (x + .02, zf + .52), (x - .30, zf + .58)) for y in (hw - .10, hw - .06)], None, .006)
    zf = zk + .02; k.box(heck + .05, sch + .02, -hw + .08, hw - .08, zf - .06, zf, shade(p, .85), 0); k.box(nase + .16, nase + .25, -hw + .04, hw - .04, .56, .68, None, .02); k.quad((nase + .255, -.56, .70), (nase + .255, -.06, .70), (nase + .255, -.06, .81), (nase + .255, -.56, .81), X, WHITE); k.box(heck, nase, -.36, .36, .52, .70, DARK, .02)
    k.box(sch - .06, sch, -hw + .10, hw - .10, zf, haubz + .02, None, .01)
    ws = haubz + .02; k.hull([(x, y, z) for x, z in ((sch - .02, ws), (sch - .04, ws), (sch - .16, ws + .46), (sch - .18, ws + .46)) for y in (-hw + .14, hw - .14)], GLASS); [k.rod((sch - .02, y, ws), (sch - .17, y, ws + .47), .016, None, 7) for y in (-hw + .14, 0, hw - .14)]; k.rod((sch - .17, -hw + .14, ws + .47), (sch - .17, hw - .14, ws + .47), .016, None, 7)
    seats = []
    for i, x in enumerate(rl):
        bz = zf + .38
        for a, b_ in (((-hw + .16, -.06), (.06, hw - .16)) if i == 0 else ((-hw + .16, hw - .16),)): k.box(x - .24, x + .24, a, b_, bz - .10, bz, LEATHER, .03); k.box(x - .32, x - .23, a, b_, bz, bz + .46, LEATHER, .03); k.box(x - .22, x + .20, a + .02, b_ - .02, zf, bz - .10, shade(p, .8), 0)
        ys = (-hw * .45, hw * .45) if (i == 0 or W < 2.05 and False) else ((-hw * .60, 0, hw * .60) if W > 2.2 else (-hw * .5, hw * .5)); seats += [(x - .02, y, bz) for y in ys]
    k.tube([(sch - .20 - .05 * math.sin(a), -hw * .45 + .20 * math.cos(a), ws - .10 + .19 * math.sin(a)) for a in np.linspace(0, 6.283, 19)], .013, DARK, 5); x1 = rl[-1] - .36
    if x1 - heck > .5: kasten(k, heck + .06, x1, -hw + .10, -.02, zf, zf + .55); kasten(k, heck + .06, x1, .02, hw - .10, zf, zf + .55)
    if plane:  # zusammengelegtes Verdeck auf dem Heck
        zp = zf + (.62 if x1 - heck > .5 else .95); xp = (heck + .30) if x1 - heck > .5 else rl[-1] - .38; rs = []
        for y in np.linspace(-hw + .12, hw - .12, 15): e = .012 * math.sin(y * 23); rs.append([(xp + (.15 + e) * math.cos(a), y, zp + (.10 + e) * math.sin(a)) for a in np.linspace(0, 6.283, 13)[:-1]])
        k.skin(rs, CANVAS_D, True, caps=(True, True))
    k.box(heck - .10, heck + .02, -.10, .10, .50, .66, STEEL, .015); k.rod((heck - .10, 0, .60), (heck - .22, 0, .60), .03, STEEL); f.meta['seats'] = seats; f.meta['open'] = True; f.meta['hook'] = [round(heck - .20, 2), .60]; return f, k
def de_sdkfz10():
    f, k = _zgkw('de_sdkfz10', 4.75, 1.93, 1.62, .39, 2.12, .98, (.62, .56, .28), [.08, -.36, -.80, -1.24], .265, (-1.72, .46, .26), .76, .24, 3, haubz=1.34); return f
def de_sdkfz11():
    f, k = _zgkw('de_sdkfz11', 5.55, 2.00, 1.92, .42, 2.44, 1.18, (.72, .58, .30), [.16, -.28, -.72, -1.16, -1.60], .28, (-2.06, .48, .27), .78, .28, 2, haubz=1.52); hw = 1.0  # hinten hohe Pritsche mit Munitionsfächern
    k.box(-2.68, -.72, -.92, .92, 1.03, 1.08, WOOD); [k.box(-2.68, -.72, s * .92 - .02, s * .92 + .02, 1.05, 1.52, None, .008) for s in (-1, 1)]; k.box(-2.70, -2.66, -.92, .92, 1.05, 1.52, None, .008); [k.box(-2.62, -.78, y - .02, y + .02, 1.06, 1.40, WOOD) for y in (-.3, .3)]; return f
def de_sdkfz7():
    f, k = _zgkw('de_sdkfz7', 6.85, 2.35, 2.42, .50, 3.08, 1.52, (1.02, .66, .36), [.38, -.14, -.66, -1.18, -1.70, -2.22], .33, (-2.74, .58, .33), .90, .36, 3, haubz=1.76); return f
def de_sdkfz8():
    f, k = _zgkw('de_sdkfz8', 7.35, 2.50, 2.60, .56, 3.34, 1.62, (1.05, .74, .40), [.34, -.20, -.74, -1.28, -1.82, -2.36], .37, (-2.92, .64, .37), .95, .40, 3, haubz=1.90)
    # Verdeck aufgespannt wie auf dem Archivfoto: vorn am Scheibenrahmen, über drei Bügel gespannt, hinten geschlossen, seitlich offen
    hw = 1.13; bg = [(1.44, 2.43), (.95, 2.69), (.08, 2.73), (-.80, 2.69)]; zu = lambda zt: [(-hw, zt - .44), (-hw, zt - .27), (-hw * .975, zt - .16), (-hw * .90, zt - .075), (-hw * .62, zt - .02), (0, zt)]; voll = lambda zt: zu(zt) + [(-y, z) for y, z in zu(zt)[-2::-1]]; rs = []
    for (xa, za), (xb, zb) in zip(bg, bg[1:]):
        for t in np.linspace(0, 1, 7)[(0 if xa == bg[0][0] else 1):]: d = .032 * math.sin(math.pi * t) ** 2; rs.append([(xa + (xb - xa) * t, y * (1 - .010 * math.sin(math.pi * t) ** 2), z - d * (1 if abs(y) < hw * .95 else .35)) for y, z in voll(za + (zb - za) * t)])
    k.skin(rs, CANVAS_D, False, sharp=60); k.skin([[(x, y * .985, z - .018) for x, y, z in r] for r in rs], shade(CANVAS_D, .45), False, sharp=60, innen=True)
    for r in (rs[0], rs[-1]): k.tube(r, .014, shade(CANVAS_D, .8), 6)  # Saum vorn und hinten
    for s in (0, -1): k.tube([r[s] for r in rs], .012, shade(CANVAS_D, .8), 6)
    hi = rs[-1]; fuss = [(-1.02, y, 1.86) for y in np.linspace(-hw + .02, hw - .02, len(hi))]; rw = [[tuple(np.asarray(a, float) * (1 - t) + np.asarray(b, float) * t) for a, b in zip(hi, fuss)] for t in (0, .5, 1)]; k.skin(rw, shade(CANVAS_D, .9), False, sharp=60); k.skin([[(x + .015, y * .985, z) for x, y, z in r] for r in rw], shade(CANVAS_D, .45), False, sharp=60, innen=True)
    k.quad((-.935, -.34, 2.18), (-.935, .34, 2.18), (-.895, .34, 2.42), (-.895, -.34, 2.42), -X, GLASS)
    for x, zt in bg[1:]: k.tube([(x, -hw + .05, 1.46)] + [(x, y * .955, z - .035) for y, z in voll(zt)] + [(x, hw - .05, 1.46)], .016, None, 7)
    return f
def de_sdkfz2():
    """Kettenkrad: Vorderradgabel, Wanne, zwei kurze Ketten mit Schachtellaufwerk"""
    f = Fahrzeug('de_sdkfz2', DE); p = f.paint; k = f.rumpf; tc = .41; r = .29; f.rad(rad_reifen(r, .10, p, 6, .72), (1.12, 0, r), r, 0, True); halbkette(f, tc, .17, [-.02, -.36, -.70], .17, (.34, .36, .18), (-1.04, .28, .17), .10, zaehne=10)
    k.hull(spiegel([(.62, .26, .52), (.55, .30, .72), (-1.40, .30, .70), (-1.42, .28, .34), (.30, .24, .30)]), None, .02); k.skin([[(x, y, z + .10 * math.exp(-((x - .30) / .30) ** 2) * 0) for x in np.linspace(.62, -1.42, 8)] for y, z in ((.22, .70), (.34, .72), (.50, .70), (.505, .62))], None, False); k.skin([[(x, y, z) for x in np.linspace(.62, -1.42, 8)] for y, z in ((-.22, .70), (-.34, .72), (-.50, .70), (-.505, .62))], None, False)
    k.hull(spiegel([(.10, .30, .72), (-.05, .28, .98), (-.55, .28, 1.0), (-.62, .32, .72)]), None, .03); [k.box(x, x + .05, -.22, .22, .985, 1.002, DARK, 0) for x in np.linspace(-.48, -.14, 6)]; k.box(-1.36, -.98, -.42, .42, .78, .88, LEATHER, .03); k.box(-.98, -.93, -.42, .42, .84, 1.16, LEATHER, .02); k.box(.02, .36, -.16, .16, .80, .90, LEATHER, .04)
    for s in (-1, 1): k.rod((1.12, s * .10, r), (.72, s * .10, .92), .028, None, 10); k.rod((.74, 0, 1.0), (.58, s * .34, 1.05), .014, DARK, 7); k.rod((.60, s * .30, 1.045), (.55, s * .42, 1.06), .02, RUBBER, 7); k.rod((-1.40, s * .44, .72), (-1.40, s * .44, 1.02), .014, None, 6)
    k.tube([(-1.40, -.44, 1.02), (-1.40, .44, 1.02)], .014, None, 6); k.lathe((.80, 0, 1.02), X, [(0, -.12), (.08, -.08), (.095, 0), (.09, .02), (0, .03)], 18); k.hull([(x, y, z) for x, z in ((.62, .70), (.78, .92), (.70, 1.0), (.56, .78)) for y in (-.09, .09)], None, .01); R = r + .06; k.skin([[(1.12 + math.cos(a) * R, y, r + math.sin(a) * R) for a in np.linspace(math.radians(-10), math.radians(150), 12)] for y in (-.075, 0, .075)], None, False)
    k.quad((1.12 + R * .95, -.02, .52), (1.12 + R * .95, .02, .52), (1.12 + R * .7, .02, .62), (1.12 + R * .7, -.02, .62), X, WHITE); k.rod((-1.42, 0, .40), (-1.56, 0, .40), .025, STEEL); f.meta['seats'] = [(.12, 0, .90), (-1.10, -.20, .88, 3.14), (-1.10, .20, .88, 3.14)]; f.meta['open'] = True; f.meta['hook'] = [-1.55, .40]; return f
def de_kubel():
    f = Fahrzeug('de_kubel', DE); p = f.paint; k = f.rumpf; f.meta['tracked'] = False; r = .34; rad4(f, r, .15, (1.18, -1.22), 1.36, loch=8); h = .60
    k.hull(spiegel([(1.80, .30, .52), (1.80, .34, .72), (.52, .60, .98), (.52, .62, .40), (1.60, .40, .36)]), None, .02); k.box(-1.45, .52, -.66, .66, .34, .44, None, .01)
    for s in (-1, 1):
        # Türen mit Längssicken, Kotflügel
        k.box(-1.30, .50, s * .67 - .015, s * .67 + .015, .40, .98, None, .006); [k.box(x0 + .06, x1 - .06, s * .685, s * .697, z, z + .035, None, 0) for x0, x1 in ((-.36, .46), (-1.12, -.40)) for z in (.50, .62, .74, .86)]; [k.box(x - .004, x + .004, s * .684, s * .690, .42, .97, DARK, 0) for x in (-.38, .47, -1.14)]
        for x, w0 in ((1.18, 0), (-1.22, 0)): R = r + .09; k.skin([[(x + math.cos(a) * R, s * y, r + .02 + math.sin(a) * R + dz) for a in np.linspace(math.radians(-5), math.radians(185), 14)] for y, dz in ((.52, 0), (.78, 0), (.80, -.03))], None, False); k.skin([[(x + math.cos(a) * (R - .012), s * y, r + .02 + math.sin(a) * (R - .012)) for a in np.linspace(math.radians(-5), math.radians(185), 14)] for y in (.52, .79)], DARK, False)
        k.lampe((1.42, s * .60, .88), .085, None, .14, False); k.box(.62, .72, s * .74 - .03, s * .74 + .03, .74, .78)
    k.reifen((1.28, 0, .90), .32, .14, None, norm(V(.20, 0, 1))); k.hull(spiegel([(-1.30, .66, .96), (-1.30, .66, .42), (-1.86, .52, .72), (-1.80, .54, .46), (-1.45, .60, .98)]), None, .02); [k.box(-1.72 + i * .05, -1.70 + i * .05, -.3, .3, .80 + i * .035, .815 + i * .035, DARK, 0) for i in range(5)]
    ws = platte_f(k, (.54, -.60, .98), (.54, .60, .98), (.40, 0, 1.42)); k.hull([(x, y, z) for x, z in ((.545, .98), (.535, .98), (.405, 1.42), (.395, 1.42)) for y in (-.60, .60)], GLASS); [k.rod((.54, y, .98), (.40, y, 1.42), .013, None, 6) for y in (-.6, .6)]; k.rod((.40, -.6, 1.42), (.40, .6, 1.42), .013, None, 6); k.rod((.54, -.6, .98), (.54, .6, .98), .013, None, 6)
    for x in (.0, -.92): [(k.box(x - .20, x + .22, y - .22, y + .22, .56, .66, LEATHER, .03), k.box(x - .28, x - .20, y - .22, y + .22, .66, 1.06, LEATHER, .03)) for y in (-.32, .32)]
    rs = [[(-1.42 + (.10 + .012 * math.sin(y * 21)) * math.cos(a), y, 1.05 + .11 * math.sin(a)) for a in np.linspace(0, 6.283, 11)[:-1]] for y in np.linspace(-.64, .64, 11)]; k.skin(rs, CANVAS_D, True, caps=(True, True)); k.tube([(.30 - .03 * math.sin(a), -.32 + .17 * math.cos(a), .96 + .16 * math.sin(a)) for a in np.linspace(0, 6.283, 17)], .011, DARK, 5); k.box(1.80, 1.86, -.46, .46, .42, .49, None, .015); [k.rod((1.55, y, .44), (1.82, y, .45), .02, DARK, 7) for y in (-.25, .25)]; k.quad((1.815, -.24, .56), (1.815, .24, .56), (1.815, .24, .66), (1.815, -.24, .66), X, WHITE)
    f.meta['seats'] = [(.0, -.32, .66), (.0, .32, .66), (-.92, -.32, .66), (-.92, .32, .66)]; f.meta['open'] = True; f.meta['hook'] = [-1.88, .45]; return f
ALLE = [de_sdkfz221, de_sdkfz222, de_sdkfz223, de_sdkfz231, de_sdkfz232, de_sdkfz251b, de_sdkfz25110, de_sdkfz250, de_sdkfz253, de_sdkfz2, de_sdkfz10, de_sdkfz11, de_sdkfz7, de_sdkfz8, de_kubel]
if __name__ == '__main__': main(ALLE, '/tmp/der.jpg')
