"""Baukasten für Fahrzeugnetze. Koordinaten: x nach vorn, y nach rechts, z nach oben, Meter. Alles sind lose Dreiecke mit Normale und Farbe je Ecke."""
import json, struct, gzip, math, ctypes, os, subprocess
import numpy as np
from numpy.ctypeslib import ndpointer

_so = '/tmp/strahl.so'
if not os.path.exists(_so) or os.path.getmtime(_so) < os.path.getmtime(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'strahl.c')):
    subprocess.check_call(['gcc', '-O3', '-march=native', '-ffast-math', '-shared', '-fPIC', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'strahl.c'), '-o', _so, '-lm'])
_lib = ctypes.CDLL(_so); _f = ndpointer(np.float32, flags='C_CONTIGUOUS')
_lib.ao.argtypes = [_f, ctypes.c_int, _f, ctypes.c_int, ctypes.c_int, ctypes.c_float, _f]
_lib.bild.argtypes = [_f, _f, _f, ctypes.c_int, _f, ctypes.c_float, ctypes.c_int, ctypes.c_int, _f, _f]

# Farben linear; vierter Wert 0.5 = blankes Metall
DE = (0.070, 0.077, 0.083, 1); PL = (0.125, 0.120, 0.062, 1); FR = (0.090, 0.105, 0.060, 1); UK = (0.100, 0.093, 0.050, 1)
DARK = (0.012, 0.012, 0.013, 1); STEEL = (0.10, 0.095, 0.09, .5); RUBBER = (0.028, 0.027, 0.026, 1); RUST = (0.075, 0.048, 0.036, 1); WOOD = (0.17, 0.11, 0.06, 1); WHITE = (0.62, 0.61, 0.57, 1); BLACK = (0.02, 0.02, 0.02, 1)
GLASS = (0.03, 0.04, 0.045, .5); LAMP = (0.40, 0.40, 0.36, .5); CANVAS_D = (0.175, 0.165, 0.115, 1); CANVAS_P = (0.215, 0.185, 0.115, 1); LEATHER = (0.055, 0.038, 0.026, 1); TRACK = (0.082, 0.074, 0.066, .5)

def V(*a): return np.array(a, float)
def norm(v): v = np.asarray(v, float); return v / max(1e-12, np.linalg.norm(v))
def shade(c, f): return (c[0] * f, c[1] * f, c[2] * f, c[3])

def earclip(p):
    p = [tuple(q) for q in p]; n = len(p); idx = list(range(n)); A = sum(p[i][0] * p[(i + 1) % n][1] - p[(i + 1) % n][0] * p[i][1] for i in range(n))
    if A < 0: idx.reverse()
    def cr(a, b, c): return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    out = []; g = 0
    while len(idx) > 3 and g < 4000:
        g += 1; done = False
        for i in range(len(idx)):
            a, b, c = idx[i - 1], idx[i], idx[(i + 1) % len(idx)]
            if cr(p[a], p[b], p[c]) <= 1e-12: continue
            if any(cr(p[a], p[b], p[q]) >= -1e-12 and cr(p[b], p[c], p[q]) >= -1e-12 and cr(p[c], p[a], p[q]) >= -1e-12 for q in idx if q not in (a, b, c)): continue
            out.append((a, b, c)); idx.pop(i); done = True; break
        if not done: idx.pop(0)
    if len(idx) == 3: out.append(tuple(idx))
    return out

class Kit:
    def __init__(s, paint=DE): s.p = []; s.n = []; s.c = []; s.paint = paint; s._b = None
    def __len__(s): return sum(len(a) for a in s.p)
    def add(s, P, N, C): s.p.append(np.asarray(P, float).reshape(-1, 3)); s.n.append(np.asarray(N, float).reshape(-1, 3)); s.c.append(np.asarray(C, float).reshape(-1, 4)); return s
    def get(s):
        if not s.p: return np.zeros((0, 3)), np.zeros((0, 3)), np.zeros((0, 4))
        s.p = [np.concatenate(s.p)]; s.n = [np.concatenate(s.n)]; s.c = [np.concatenate(s.c)]; return s.p[0], s.n[0], s.c[0]
    def merge(s, o, M=None, t=(0, 0, 0), tint=None):
        P, N, C = o.get(); P = P.copy(); N = N.copy()
        if M is not None:
            M = np.asarray(M, float); P = P @ M.T; N = N @ np.linalg.inv(M); N /= np.maximum(1e-9, np.linalg.norm(N, axis=1))[:, None]
            if np.linalg.det(M) < 0: P = P.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3); N = N.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3); C = C.reshape(-1, 3, 4)[:, ::-1].reshape(-1, 4)
        return s.add(P + np.asarray(t, float), N, C if tint is None else C * tint)
    def mirror(s, o): return s.merge(o).merge(o, np.diag([1, -1, 1]))
    def both(s, f):
        k = Kit(s.paint); f(k); return s.mirror(k)
    # --- Grundflächen
    def tri(s, a, b, c, hint, col):
        a, b, c = map(np.asarray, (a, b, c)); n = np.cross(b - a, c - a); l = np.linalg.norm(n)
        if l < 1e-10: return s
        n = n / l
        if n @ np.asarray(hint) < 0: b, c = c, b; n = -n
        return s.add([a, b, c], [n] * 3, [col] * 3)
    def quad(s, a, b, c, d, hint, col=None): col = col or s.paint; s.tri(a, b, c, hint, col); return s.tri(a, c, d, hint, col)
    def sheet(s, a, b, c, d, th=0.012, col=None):
        """Blech mit Dicke zwischen vier Ecken"""
        a, b, c, d = map(lambda q: np.asarray(q, float), (a, b, c, d)); n = norm(np.cross(b - a, d - a)) * th / 2; return s.hull([q + e * n for q in (a, b, c, d) for e in (-1, 1)], col)
    def hull(s, pts, col=None, bevel=0.0):
        """konvexer Körper aus Eckpunkten, ebene Flächen zusammengefasst, Kanten gefast"""
        from scipy.spatial import ConvexHull
        col = col or s.paint; pts = np.asarray(pts, float); ctr = pts.mean(0)
        def faces(pts):
            h = ConvexHull(pts, qhull_options='QJ1e-7' if False else 'Qt'); out = []
            for sim, eq in zip(h.simplices, h.equations):
                for f in out:
                    if f[0][:3] @ eq[:3] > 0.99995 and abs(f[0][3] - eq[3]) < 2e-4: f[1].update(sim); break
                else: out.append((eq, set(sim)))
            r = []
            for eq, ix in out:
                n = eq[:3]; ix = list(ix); q = pts[ix]; m = q.mean(0); u = norm(q[0] - m); w = np.cross(n, u); a = np.arctan2((q - m) @ w, (q - m) @ u); r.append((n, q[np.argsort(a)]))
            return r
        fs = faces(pts)
        if bevel > 0:
            np_ = []
            for n, q in fs:
                k = len(q); m = []
                for i in range(k):
                    e0 = norm(q[i] - q[i - 1]); e1 = norm(q[(i + 1) % k] - q[i]); a = np.cross(n, e0); b = np.cross(n, e1); d = a + b; g = max(0.35, d @ b); m.append(q[i] + d * bevel / g)
                np_ += m
            fs = faces(np.array(np_))
        for n, q in fs:
            if (q.mean(0) - ctr) @ n < 0: n = -n
            for i in range(1, len(q) - 1): s.tri(q[0], q[i], q[i + 1], n, col)
        return s
    def box(s, x0, x1, y0, y1, z0, z1, col=None, b=None):
        x0, x1 = min(x0, x1), max(x0, x1); y0, y1 = min(y0, y1), max(y0, y1); z0, z1 = min(z0, z1), max(z0, z1); col = col or s.paint
        if b is None: b = min(0.012, (x1 - x0) * .2, (y1 - y0) * .2, (z1 - z0) * .2)
        if b < 0.002:
            o = V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); h = V((x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2)
            for ax in range(3):
                for sg in (-1, 1):
                    n = np.zeros(3); n[ax] = sg; u = np.zeros(3); u[(ax + 1) % 3] = h[(ax + 1) % 3]; w = np.zeros(3); w[(ax + 2) % 3] = h[(ax + 2) % 3]; m = o + n * h; s.quad(m - u - w, m + u - w, m + u + w, m - u + w, n, col)
            return s
        return s.hull([(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)], col, b)
    def prism(s, prof, y0, y1, col=None, b=0.0, top=None):
        """Seitenprofil [(x,z)…] über die Breite; top(z) -> Faktor der Breite"""
        col = col or s.paint; q = [tuple(map(float, p)) for p in prof]; A = sum(q[i][0] * q[(i + 1) % len(q)][1] - q[(i + 1) % len(q)][0] * q[i][1] for i in range(len(q)))
        if A < 0: q.reverse()
        n = len(q); ym = (y0 + y1) / 2; f = top or (lambda z: 1)
        def in_(b):
            r = []
            for i in range(n):
                e0 = norm(V(q[i][0] - q[i - 1][0], q[i][1] - q[i - 1][1])); e1 = norm(V(q[(i + 1) % n][0] - q[i][0], q[(i + 1) % n][1] - q[i][1])); m = V(-e0[1] - e1[1], e0[0] + e1[0]); g = max(.35, m @ V(-e1[1], e1[0])); r.append((q[i][0] + m[0] * b / g, q[i][1] + m[1] * b / g))
            return r
        qi = in_(b) if b > 0 else q; Y = lambda y, z: ym + (y - ym) * f(z); T = earclip(qi)
        for y, sg in ((y0, -1), (y1, 1)):
            for t in T: s.tri(*[V(qi[i][0], Y(y, qi[i][1]), qi[i][1]) for i in t], V(0, sg, 0), col)
        for i in range(n):
            j = (i + 1) % n; o = V(q[j][1] - q[i][1], 0, -(q[j][0] - q[i][0])); yb0, yb1 = y0 + b, y1 - b
            s.quad(V(q[i][0], Y(yb0, q[i][1]), q[i][1]), V(q[j][0], Y(yb0, q[j][1]), q[j][1]), V(q[j][0], Y(yb1, q[j][1]), q[j][1]), V(q[i][0], Y(yb1, q[i][1]), q[i][1]), o, col)
            if b > 0:
                for ya, yb, sg in ((y0, yb0, -1), (y1, yb1, 1)): s.quad(V(qi[i][0], Y(ya, qi[i][1]), qi[i][1]), V(qi[j][0], Y(ya, qi[j][1]), qi[j][1]), V(q[j][0], Y(yb, q[j][1]), q[j][1]), V(q[i][0], Y(yb, q[i][1]), q[i][1]), norm(o) + V(0, sg, 0), col)
        return s
    def skin(s, rings, col=None, closed=True, smooth=True, caps=(False, False), sharp=38, innen=False):
        """Haut über Ringe gleicher Punktzahl; smooth mittelt Normalen, ausser an Knicken über 'sharp' Grad; innen=True zeigt die Fläche nach innen (Unterseite einer Plane)"""
        col = col or s.paint; R = np.asarray(rings, float); m = R.shape[1]; ctr = R.reshape(-1, 3).mean(0); F = []; vol = 0
        for i in range(len(R) - 1):
            for j in range(m if closed else m - 1):
                l = (j + 1) % m
                for t in (((i, j), (i, l), (i + 1, l)), ((i, j), (i + 1, l), (i + 1, j))):
                    a, b, c = (R[k] for k in t); n = np.cross(b - a, c - a); ln = np.linalg.norm(n)
                    if ln < 1e-11: continue
                    F.append((t, n / ln, ln)); vol += n @ ((a + b + c) / 3 - ctr)
        sg = (1 if vol > 0 else -1) * (-1 if innen else 1); key = {}
        for t, n, w in F:
            for k in t: key.setdefault(tuple(np.round(R[k], 4)), []).append((n * sg, w))
        cs = math.cos(math.radians(sharp))
        for t, n, w in F:
            n = n * sg; P = [R[k] for k in t]; N = []
            for k in t:
                if not smooth: N.append(n); continue
                a = sum((q * w2 for q, w2 in key[tuple(np.round(R[k], 4))] if q @ n > cs), np.zeros(3)); N.append(norm(a) if np.linalg.norm(a) > 0 else n)
            if sg < 0: P = P[::-1]; N = N[::-1]
            s.add(P, N, [col] * 3)
        for e, c in ((0, caps[0]), (-1, caps[1])):
            if c:
                r = R[e]; mid = r.mean(0); o = mid - R[1 if e == 0 else -2].mean(0)
                if np.linalg.norm(o) < 1e-6: o = mid - ctr
                nn = np.zeros(3)
                for j in range(m): nn += np.cross(r[j] - mid, r[(j + 1) % m] - mid)
                u = norm(r[0] - mid); w = np.cross(norm(nn), u); fl = [((q - mid) @ u, (q - mid) @ w) for q in r]
                for a, b, c_ in earclip(fl): s.tri(r[a], r[b], r[c_], o, col)
        return s
    def loft(s, plan, levels, col=None, cap=(False, True), smooth=False, off=None):
        """Grundriss [(x,y)…] mit [(z, Massstab)…] oder [(z, sx, sy, dx)…]"""
        R = []
        for l in levels: z, sx = l[0], l[1]; sy = l[2] if len(l) > 2 else sx; dx = l[3] if len(l) > 3 else 0; R.append([(p[0] * sx + dx, p[1] * sy, z) for p in plan])
        return s.skin(R, col, True, smooth, cap)
    def lathe(s, c, axis, prof, n=24, col=None, smooth=True, sharp=30):
        """Drehkörper: prof = [(Radius, Höhe längs Achse)…]"""
        c = np.asarray(c, float); a = norm(axis); u = norm(np.cross(a, V(0, 0, 1) if abs(a[2]) < .9 else V(1, 0, 0))); w = np.cross(a, u); col = col or s.paint
        R = [[c + a * h + (u * math.cos(2 * math.pi * i / n) + w * math.sin(2 * math.pi * i / n)) * max(r, 1e-6) for i in range(n)] for r, h in prof]; return s.skin(R, col, True, smooth, sharp=sharp)
    def stirn(s, ring, n, col):
        """schliesst das Ende einer Plane genau an ihrem Rand: Fächer über den letzten Ring, von beiden Seiten sichtbar"""
        R = [np.asarray(p, float) for p in ring]; m = (R[0] + R[-1]) / 2; n = np.asarray(n, float)
        for a, b in zip(R, R[1:]): s.tri(m, a, b, n, col); s.tri(m - n * .012, a - n * .012, b - n * .012, -n, shade(col, .45))
        return s
    def rod(s, a, b, r, col=None, n=10, r2=None, cap=True):
        a = np.asarray(a, float); b = np.asarray(b, float); L = np.linalg.norm(b - a); r2 = r if r2 is None else r2; return s.lathe(a, b - a, ([(0, 0)] if cap else []) + [(r, 0), (r2, L)] + ([(0, L)] if cap else []), n, col)
    def tube(s, path, r, col=None, n=8, closed=False):
        P = [np.asarray(p, float) for p in path]; R = []; up = V(0, 0, 1)
        for i in range(len(P)):
            t = norm(P[min(len(P) - 1, i + 1)] - P[max(0, i - 1)]); u = np.cross(t, up); u = norm(u) if np.linalg.norm(u) > .05 else V(0, 1, 0); w = np.cross(u, t); R.append([P[i] + (u * math.cos(2 * math.pi * k / n) + w * math.sin(2 * math.pi * k / n)) * r for k in range(n)])
        return s.skin(R, col, True, True, (True, True))
    def ball(s, c, r, col=None, n=16, lo=-90, hi=90):
        r = (r, r, r) if np.isscalar(r) else r; R = []; m = max(4, int(n * (hi - lo) / 360) + 1)
        for i in range(m + 1): e = math.radians(lo + (hi - lo) * i / m); R.append([(c[0] + r[0] * max(1e-5, math.cos(e)) * math.cos(2 * math.pi * k / n), c[1] + r[1] * max(1e-5, math.cos(e)) * math.sin(2 * math.pi * k / n), c[2] + r[2] * math.sin(e)) for k in range(n)])
        return s.skin(R, col)
    def bolt(s, p, o, r=0.012, col=None, h=0.008): return s.lathe(p, o, [(r, 0), (r * .8, h * .8), (0, h)], 6, col, True)
    def bolts(s, a, b, n, o, r=0.012, col=None):
        a = np.asarray(a, float); b = np.asarray(b, float)
        for i in range(n): s.bolt(a + (b - a) * (i / (n - 1) if n > 1 else .5), o, r, col)
        return s
    def frame(s, o, u, v): return Frame(s, o, u, v)
    # --- Zubehör
    def lampe(s, p, r=0.09, col=None, stiel=0.16, tarn=True):
        p = np.asarray(p, float); s.rod(p + V(-.02, 0, -stiel), p + V(-.02, 0, -r * .6), .014, col, 8); s.lathe(p + V(-.13, 0, 0), V(1, 0, 0), [(0, 0), (r * .55, .012), (r * .95, .08), (r, .13), (r, .15), (r * .88, .155)], 20, col); s.lathe(p + V(.02, 0, 0), V(1, 0, 0), [(r * .88, 0), (r * .5, .012), (0, .016)], 20, LAMP if not tarn else shade(LAMP, .12))
        if tarn: s.box(p[0] + .024, p[0] + .04, p[1] - r * .5, p[1] + r * .5, p[2] - .012, p[2] + .014, LAMP, 0)
        return s
    def antenne(s, p, h=1.6, col=None): p = np.asarray(p, float); s.lathe(p, V(0, 0, 1), [(.03, 0), (.03, .05), (.018, .08), (0, .09)], 10, col); return s.rod(p + V(0, 0, .07), p + V(0, 0, h), .008, DARK, 6, .004)
    def topf(s, a, b, r=0.1, col=RUST):
        a = np.asarray(a, float); b = np.asarray(b, float); L = np.linalg.norm(b - a); return s.lathe(a, b - a, [(0, 0), (r * .8, .01), (r, .04), (r, L - .04), (r * .8, L - .01), (0, L)], 18, col)
    def reifen(s, p, r, w, col=None, ax=(0, 1, 0)): return s.merge(rad_reifen(r, w, col or s.paint), basis_y(ax), p)

def basis_y(ax):
    y = norm(ax); x = norm(np.cross(y, V(0, 0, 1))) if abs(y[2]) < .9 else V(1, 0, 0); z = np.cross(x, y); return np.stack([x, y, z], 1)

class Frame:
    """Ebene auf einer Panzerplatte: u, v in der Fläche, n nach aussen; Zubehör liegt damit genau an schrägen Blechen an"""
    def __init__(s, k, o, u, v): s.k = k; s.o = np.asarray(o, float); s.u = norm(u); v = np.asarray(v, float); s.v = norm(v - s.u * (v @ s.u)); s.n = np.cross(s.u, s.v)
    def at(s, a, b, h=0): return s.o + s.u * a + s.v * b + s.n * h
    def flip(s): s.n = -s.n; return s
    haft = False
    def fuss(s, a, b):
        """Frame genau auf dem Blech unter Punkt (a, b): Strahl von aussen auf das bisher gebaute Netz"""
        if not s.haft: return s, a, b
        P = s.k.get()[0].reshape(-1, 3, 3); o = s.at(a, b, .30); d = -s.n; e1 = P[:, 1] - P[:, 0]; e2 = P[:, 2] - P[:, 0]; h = np.cross(d, e2); q = (e1 * h).sum(1); q = np.where(abs(q) < 1e-12, 1e-12, q); t0 = o - P[:, 0]; u = (t0 * h).sum(1) / q; c = np.cross(t0, e1); v = (c @ d) / q; t = (e2 * c).sum(1) / q; gross = np.linalg.norm(np.cross(e1, e2), axis=1) > .02; ok = (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1 + 1e-6) & (t > 0) & (t < .6) & gross
        if not ok.any(): return s, a, b
        i = np.flatnonzero(ok)[np.argmin(t[ok])]; n = norm(np.cross(e1[i], e2[i])); n = n if n @ s.n > 0 else -n; u_ = norm(s.u - n * (s.u @ n)); f = Frame(s.k, o + d * t[i], u_, s.v); f.v = norm(np.cross(n, u_)); f.v = f.v if f.v @ s.v > 0 else -f.v; f.n = n; return f, 0, 0
    def box(s, u0, u1, v0, v1, h0, h1, col=None, b=0.004): return s.k.hull([s.at(a, c, h) for a in (u0, u1) for c in (v0, v1) for h in (h0, h1)], col, min(b, abs(u1 - u0) * .2, abs(v1 - v0) * .2, abs(h1 - h0) * .3)) and s
    def quad(s, u0, u1, v0, v1, h, col): s.k.quad(s.at(u0, v0, h), s.at(u1, v0, h), s.at(u1, v1, h), s.at(u0, v1, h), s.n, col); return s
    def bolts(s, a, b, n, r=0.012): s.k.bolts(s.at(*a), s.at(*b), n, s.n, r); return s
    def seh(s, u, v, w=0.28, h=0.14, tief=0.04):
        """Sehklappe mit Schlitz, Scharnier und Regenrinne"""
        s, u, v = s.fuss(u, v); s.box(u - w / 2, u + w / 2, v - h / 2, v + h / 2, -.01, tief, None, .008); s.box(u - w * .36, u + w * .36, v - .012, v + .010, tief - .002, tief + .002, DARK, 0); s.k.rod(s.at(u - w * .4, v + h / 2, tief * .7), s.at(u + w * .4, v + h / 2, tief * .7), .011, None, 7)
        for e in (-1, 1): s.k.bolt(s.at(u + e * w * .42, v - h * .3, tief), s.n, .010)
        return s
    def luke(s, u0, u1, v0, v1, th=0.018, teil=0, griff=True):
        """Lukendeckel, ein- oder zweiteilig, mit Scharnieren und Griff"""
        if s.haft: m = ((u0 + u1) / 2, (v0 + v1) / 2); s, a, b = s.fuss(*m); u0 += a - m[0]; u1 += a - m[0]; v0 += b - m[1]; v1 += b - m[1]
        n = 2 if teil else 1
        for i in range(n):
            a = u0 + (u1 - u0) * i / n + (.004 if i else 0); c = u0 + (u1 - u0) * (i + 1) / n - (.004 if i < n - 1 else 0); s.box(a, c, v0, v1, 0, th, None, .006); e = a if i == 0 else c
            for f in (.25, .75): s.k.rod(s.at(e, v0 + (v1 - v0) * f - .035, th), s.at(e, v0 + (v1 - v0) * f + .035, th), .013, None, 7)
            if griff: g = c - .06 if i == 0 else a + .06; m = (v0 + v1) / 2; s.k.tube([s.at(g, m - .05, th), s.at(g, m - .05, th + .03), s.at(g, m + .05, th + .03), s.at(g, m + .05, th)], .007, STEEL, 5)
        return s
    def gitter(s, u0, u1, v0, v1, n=8, th=0.03):
        if s.haft: m = ((u0 + u1) / 2, (v0 + v1) / 2); s, a, b = s.fuss(*m); u0 += a - m[0]; u1 += a - m[0]; v0 += b - m[1]; v1 += b - m[1]
        s.box(u0, u1, v0, v1, 0, th * .5); s.box(u0 + .035, u1 - .035, v0 + .035, v1 - .035, th * .45, th * .5 + .002, DARK, 0)
        for i in range(n): a = u0 + .05 + (u1 - u0 - .1) * (i + .5) / n; d = (u1 - u0 - .1) / n * .30; s.box(a - d, a + d, v0 + .03, v1 - .03, th * .5, th, None, .003)
        return s
    def rahmen(s, u0, u1, v0, v1, w=.02, h=.012):
        for a in ((u0, u1, v0, v0 + w), (u0, u1, v1 - w, v1), (u0, u0 + w, v0, v1), (u1 - w, u1, v0, v1)): s.box(*a, 0, h, None, .003)
        return s
    def stern(s, u, v, r=.15, col=None):
        """fünfzackiger Stern, aufgemalt"""
        s, u, v = s.fuss(u, v); col = col or WHITE; P = lambda i, q: (u + q * math.sin(math.pi * i / 5), v + q * math.cos(math.pi * i / 5))
        for i in range(5): a, b, c = P(2 * i - 1, r * .382), P(2 * i, r), P(2 * i + 1, r * .382); s.k.quad(s.at(u, v, .007), s.at(*a, .007), s.at(*b, .007), s.at(*c, .007), s.n, col)
        return s
    def zahl(s, u, v, h, text, col=None):
        """Turmnummer von Hand: Ziffern aus Pinselstrichen"""
        s, u, v = s.fuss(u, v); col = col or WHITE; Z = {'0': [(0, 0, 0, 1), (0, 1, 1, 1), (1, 1, 1, 0), (1, 0, 0, 0)], '1': [(.55, 0, .55, 1), (.55, 1, .15, .72)], '2': [(0, .8, 0, 1), (0, 1, 1, 1), (1, 1, 1, .52), (1, .52, 0, 0), (0, 0, 1, 0)], '3': [(0, 1, 1, 1), (1, 1, 1, 0), (1, 0, 0, 0), (.3, .52, 1, .52)], '4': [(.75, 0, .75, 1), (.75, 1, 0, .35), (0, .35, 1, .35)], '5': [(1, 1, 0, 1), (0, 1, 0, .55), (0, .55, 1, .55), (1, .55, 1, 0), (1, 0, 0, 0)], '7': [(0, 1, 1, 1), (1, 1, .35, 0)]}
        w = h * .52; d = h * .075; x = u - (len(text) * w + (len(text) - 1) * h * .22) / 2; n = 0
        for c in text:
            for a, b, e, g in Z[c]:
                p, q = np.array([x + a * w, v + (b - .5) * h]), np.array([x + e * w, v + (g - .5) * h]); t = (q - p) / np.linalg.norm(q - p); m = np.array([-t[1], t[0]]) * d; p = p - t * d; q = q + t * d; hh = .006 + .0008 * (n % 5); n += 1; s.k.quad(*[s.at(*o, hh) for o in (p - m, q - m, q + m, p + m)], s.n, col)
            x += w + h * .22
        return s
    def kreuz(s, u, v, r=0.18, art=39):
        s, u, v = s.fuss(u, v); t = r * .21; R = lambda a, b, c, d, h, col: s.quad(u + a, u + b, v + c, v + d, h, col)
        if art == 39: R(-r, r, -t, t, .006, WHITE); R(-t, t, t, r, .006, WHITE); R(-t, t, -r, -t, .006, WHITE); return s
        w = r * .16; t = r * .26  # Balkenkreuz: weisse Winkel, dunkler Kern bleibt Grundfarbe
        for a in (-1, 1):
            for b in (-1, 1): s.quad(u + a * t, u + a * (t + w), v + b * t, v + b * r, .006, WHITE); s.quad(u + a * t, u + a * r, v + b * t, v + b * (t + w), .006, WHITE)
        R(-r, r, -t, t, .005, BLACK); R(-t, t, -r, r, .005, BLACK); return s
    def werkzeug(s, art, u, v, L=1.1):
        """Spaten, Axt, Stange, Winde längs u"""
        k = s.k
        if art == 'spaten': k.rod(s.at(u, v, .03), s.at(u + L * .72, v, .03), .015, WOOD, 7); s.box(u + L * .72, u + L, v - .085, v + .085, .018, .034, STEEL); s.box(u - .02, u + .02, v - .06, v + .06, .02, .04, WOOD)
        elif art == 'axt': k.rod(s.at(u, v, .03), s.at(u + L, v, .03), .015, WOOD, 7); s.box(u + L - .07, u + L - .01, v - .11, v + .04, .02, .045, STEEL)
        elif art == 'stange': k.rod(s.at(u, v, .025), s.at(u + L, v, .025), .014, STEEL, 7)
        elif art == 'winde': s.box(u, u + .34, v - .07, v + .07, .0, .13, None, .01); k.rod(s.at(u + .17, v, .13), s.at(u + .17, v, .19), .03, STEEL, 9)
        for f in (.2, .6): s.box(u + L * f - .015, u + L * f + .015, v - .03, v + .03, 0, .05)
        return s

# --- Räder
def rad_reifen(r, w, paint, loch=8, felge=0.60):
    """Luftreifen mit Profilstollen auf Stahlfelge"""
    k = Kit(paint); h = w / 2; ri = r * felge; y = V(0, 1, 0); k.lathe((0, 0, 0), y, [(ri, -h * .78), (r * .80, -h), (r * .93, -h * .92), (r * .985, -h * .62), (r * .985, h * .62), (r * .93, h * .92), (r * .80, h), (ri, h * .78)], 30, RUBBER)
    for i in range(30):
        a = 2 * math.pi * i / 30
        for e in (-1, 1): b = a + e * .05; c, sn = math.cos(b), math.sin(b); u = V(-sn, 0, c); o = V(c, 0, sn); m = o * r * .985; k.hull([m + u * q * .020 + V(0, e * z, 0) * h + o * t for q in (-1, 1) for z in (.08, .82) for t in (-.004, .015)], RUBBER)
    k.lathe((0, 0, 0), y, [(ri, -h * .8), (ri * .93, -h * .82), (ri * .86, -h * .35), (ri * .42, -h * .15), (ri * .36, -h * .45), (0, -h * .5)], 26); k.lathe((0, 0, 0), y, [(ri, h * .8), (ri * .93, h * .82), (ri * .86, h * .35), (ri * .42, h * .15), (ri * .36, h * .45), (0, h * .5)], 26)
    for i in range(loch):
        a = 2 * math.pi * i / loch; c, sn = math.cos(a), math.sin(a)
        for e in (-1, 1): k.lathe((c * ri * .66, e * h * .27, sn * ri * .66), (0, e, 0), [(ri * .11, 0), (ri * .10, .004), (0, .004)], 10, DARK)
        if i < 6:
            a = 2 * math.pi * i / 6 + .3
            for e in (-1, 1): k.bolt((math.cos(a) * ri * .28, e * h * .47, math.sin(a) * ri * .28), (0, e, 0), .012, STEEL)
    return k

def laufrolle(r, w, paint, doppel=True, gummi=.84, art='scheibe', n=8, spalt=.05, dicke=None):
    """Laufrolle: Gummireifen, gewölbte Scheibe mit Löchern/Rippen/Speichen, Nabe mit Schrauben"""
    k = Kit(paint); hw = w / 2; y = V(0, 1, 0); d = dicke or (hw - spalt / 2 if doppel else w); rg = r * gummi
    for c in ((-hw + d / 2, hw - d / 2) if doppel else (0,)):
        h = d / 2; k.lathe((0, c, 0), y, [(rg, -h * .9), (r * .985, -h), (r, -h * .8), (r, h * .8), (r * .985, h), (rg, h * .9)], 22, RUBBER if gummi < .99 else paint)
        for e in ((-1, 1) if not doppel else ((1,) if c > 0 else (-1,))):
            if art == 'speichen':
                k.lathe((0, c, 0), y, [(rg, e * h * .85), (rg * .84, e * h * .85), (rg * .84, 0)], 22); k.lathe((0, c, 0), y, [(r * .27, 0), (r * .27, e * h * 1.05), (0, e * h * 1.1)], 16)
            else: k.lathe((0, c, 0), y, [(rg, e * h * .9), (rg * .90, e * h * .85), (rg * .80, e * h * .30), (r * .36, e * h * .12), (r * .30, e * h * .95), (r * .16, e * h * 1.1), (0, e * h * 1.12)], 22)
            for i in range(n):
                a = 2 * math.pi * i / n; ca, sa = math.cos(a), math.sin(a)
                if art == 'loch': k.lathe((ca * rg * .62, c + e * h * .24, sa * rg * .62), (0, e, 0), [(r * .095, 0), (r * .085, .006), (0, .006)], 10, DARK)
                elif art == 'rippen': o = V(ca, 0, sa); u = V(-sa, 0, ca); k.hull([V(0, c, 0) + o * q + u * t * .012 + V(0, e * z, 0) for q, zz in ((r * .30, h * .8), (rg * .86, h * .72)) for t in (-1, 1) for z in (h * .1, zz)])
            for i in range(6 if e * (c or e) > 0 else 0): a = 2 * math.pi * i / 6; k.bolt((math.cos(a) * r * .23, c + e * h * 1.02, math.sin(a) * r * .23), (0, e, 0), max(.007, r * .035), STEEL)
        if art == 'speichen':
            for i in range(n): a = 2 * math.pi * i / n; o = V(math.cos(a), 0, math.sin(a)); u = V(-o[2], 0, o[0]); k.hull([V(0, c, 0) + o * q + u * t * b + V(0, z, 0) for q, b, zz in ((r * .2, r * .085, h * .75), (rg * .88, r * .055, h * .45)) for t in (-1, 1) for z in (-zz, zz)], None, .004)
    if doppel: k.lathe((0, 0, 0), y, [(r * .2, -hw), (r * .2, hw)], 14)
    return k

def triebrad(r, w, paint, zaehne=20, art='speichen', n=8, reihen=(-.30, .30)):
    k = Kit(paint); y = V(0, 1, 0)
    for f in reihen:
        c = f * w; k.lathe((0, c, 0), y, [(r * .70, -.014), (r * .95, -.014), (r * .95, .014), (r * .70, .014), (r * .70, -.014)], 28)
        for i in range(zaehne): a = 2 * math.pi * i / zaehne; o = V(math.cos(a), 0, math.sin(a)); u = V(-o[2], 0, o[0]); k.hull([V(0, c + z, 0) + o * q + u * t * b for q, b in ((r * .93, r * .10), (r * 1.09, r * .035)) for t in (-1, 1) for z in (-.013, .013)], STEEL)
        e = 1 if f > 0 else -1
        if art == 'speichen':
            for i in range(n): a = 2 * math.pi * i / n; o = V(math.cos(a), 0, math.sin(a)); u = V(-o[2], 0, o[0]); k.hull([V(0, c + z, 0) + o * q + u * t * b for q, b in ((r * .18, r * .13), (r * .74, r * .07)) for t in (-1, 1) for z in (-.016, .016)], None, .003)
        elif art == 'scheibe':
            k.lathe((0, c, 0), y, [(r * .72, e * .014), (r * .64, e * .035), (r * .30, e * .015), (r * .24, e * .06), (0, e * .07)], 22); k.lathe((0, c, 0), y, [(r * .72, -e * .012), (0, -e * .012)], 22)
            for i in range(12): a = 2 * math.pi * i / 12; k.bolt((math.cos(a) * r * .68, c + e * .026, math.sin(a) * r * .68), (0, e, 0), r * .032, STEEL)
        elif art == 'loch':
            k.lathe((0, c, 0), y, [(r * .72, e * .014), (r * .30, e * .03), (r * .24, e * .07), (0, e * .08)], 22); k.lathe((0, c, 0), y, [(r * .72, -e * .012), (0, -e * .012)], 22)
            for i in range(n): a = 2 * math.pi * (i + .5) / n; k.lathe((math.cos(a) * r * .50, c + e * .024, math.sin(a) * r * .50), (0, e, 0), [(r * .125, 0), (r * .115, .008), (0, .008)], 12, DARK)
    k.lathe((0, 0, 0), y, [(0, -w * .36), (r * .22, -w * .34), (r * .22, w * .34), (0, w * .36)], 18); return k

def leitrad(r, w, paint, art='speichen', n=8):
    k = Kit(paint); y = V(0, 1, 0)
    for f in (-.24, .24):
        c = f * w; k.lathe((0, c, 0), y, [(r * .84, -.03), (r * .97, -.035), (r, -.015), (r, .015), (r * .97, .035), (r * .84, .03), (r * .84, -.03)], 26)
        if art == 'speichen':
            for i in range(n): a = 2 * math.pi * i / n; k.rod((0, c, 0), (math.cos(a) * r * .86, c, math.sin(a) * r * .86), r * .085, None, 7, r * .06, False)
        else: k.lathe((0, c, 0), y, [(r * .86, .01), (r * .3, .006), (0, .02)], 22); k.lathe((0, c, 0), y, [(r * .86, -.01), (r * .3, -.006), (0, -.02)], 22)
    k.lathe((0, 0, 0), y, [(0, -w * .38), (r * .2, -w * .36), (r * .2, w * .36), (0, w * .38)], 16); return k

def glied(step, w, art='zahn', dick=.03, stollen=.028):
    """ein Kettenglied, Lauffläche nach unten (−z = aussen), x = Laufrichtung"""
    k = Kit(TRACK); h = w / 2; s = step
    if art == 'zahn':
        k.box(-s * .47, s * .47, -h, h, -.010, .012, TRACK, 0); k.box(-s * .13, s * .13, -h, h, -.010 - stollen, -.008, TRACK, 0); k.box(-s * .30, s * .30, -h * .62, -h * .50, -.022, -.008, TRACK, 0); k.box(-s * .30, s * .30, h * .50, h * .62, -.022, -.008, TRACK, 0)
        k.hull([(x * s * q, y, z) for x in (-1, 1) for q, z in ((.30, .010), (.12, .075)) for y in (-.014, .014)], TRACK); k.box(s * .44, s * .56, -h - .008, h + .008, -.012, .010, STEEL, 0)
    elif art == 'offen':  # Rippenglied mit Durchbrüchen (Pz III/IV, breite Kette)
        for y0, y1 in ((-h, -h * .70), (-h * .22, h * .22), (h * .70, h)): k.box(-s * .47, s * .47, y0, y1, -.012, .014, TRACK, 0)
        k.box(-s * .16, s * .16, -h, h, -.012 - stollen, .012, TRACK, 0); k.box(-s * .47, -s * .33, -h, h, -.010, .012, TRACK, 0); k.hull([(x * s * q, y, z) for x in (-1, 1) for q, z in ((.30, .012), (.12, .085)) for y in (-.016, .016)], TRACK); k.box(s * .44, s * .56, -h - .008, h + .008, -.012, .010, STEEL, 0)
    elif art == 'polster':  # Zugkraftwagen: Gummipolster aussen
        k.box(-s * .46, s * .46, -h, h, -.010, .014, TRACK, 0); k.box(-s * .32, s * .32, -h * .82, h * .82, -.042, -.008, RUBBER, 0); k.hull([(x * s * q, y, z) for x in (-1, 1) for q, z in ((.28, .012), (.10, .080)) for y in (-.016, .016)], TRACK); k.box(s * .44, s * .56, -h - .008, h + .008, -.012, .010, STEEL, 0)
    elif art == 'platte':  # glatte Platte mit Querrippe (FT, Churchill)
        k.box(-s * .49, s * .49, -h, h, -.014, .008, TRACK, 0); k.box(-s * .47, -s * .30, -h, h, -.014 - stollen, -.012, TRACK, 0); k.box(-s * .40, s * .40, -.10, -.075, .006, .040, TRACK, 0); k.box(-s * .40, s * .40, .075, .10, .006, .040, TRACK, 0)
    elif art == 'band':  # schmale Kette der Tanketten
        k.box(-s * .46, s * .46, -h, h, -.008, .008, TRACK, 0); k.box(-s * .14, s * .14, -h, h, -.026, -.006, TRACK, 0)
        for e in (-1, 1): k.hull([(x * s * q, e * h * .35 + y, z) for x in (-1, 1) for q, z in ((.26, .008), (.10, .048)) for y in (-.010, .010)], TRACK)
        k.box(s * .45, s * .55, -h - .006, h + .006, -.009, .009, STEEL, 0)
    return k

def umlauf(kreise, durchhang=.02, oben=None):
    """Kettenweg: Hülle um Kreise [(x, z, r)…], oben zwischen Stützrollen durchhängend; feine Punktfolge gegen den Uhrzeigersinn"""
    from scipy.spatial import ConvexHull
    P = np.array([(x + math.cos(a) * r, z + math.sin(a) * r) for x, z, r in kreise for a in np.linspace(0, 2 * math.pi, 73)[:-1]]); h = P[ConvexHull(P).vertices]; return fein(h, durchhang, oben)
def fein(h, durchhang=0, oben=None, d=.02):
    out = []; ups = sorted(oben or [])
    for i in range(len(h)):
        a, b = h[i], h[(i + 1) % len(h)]; m = max(1, int(np.linalg.norm(b - a) / d))
        for j in range(m):
            q = a + (b - a) * j / m
            if ups and q[1] > ups[0][1]:
                for (x0, _), (x1, _) in zip(ups, ups[1:]):
                    if x0 < q[0] < x1: q = V(q[0], q[1] - durchhang * math.sin(math.pi * (q[0] - x0) / (x1 - x0)))
            out.append(q)
    return np.array(out)

class Fahrzeug:
    """sammelt Teile; Ausgabe als .mdl für das Spiel"""
    def __init__(s, id, paint): s.id = id; s.paint = paint; s.parts = []; s.meta = {'id': id}; s.fest = Kit(paint); s.rumpf = Kit(paint); s.turm = Kit(paint); s.rohr = Kit(paint); s.turm2 = Kit(paint); s.rohr2 = Kit(paint); s.link = None; s.loop = None; s.tc = 0; s.nlink = 0
    def rad(s, kit, pos, r, side=0, steer=False, fern=False): s.parts.append([4, kit, tuple(pos), r, side, steer])
    def raeder(s, kit, xs, z, tc, r, y=0):
        for x in xs:
            for sd in (-1, 1): s.rad(kit if sd > 0 else _mir(kit), (x, sd * (tc + y), z), r, sd)
    def kette(s, loop, tc, w, teilung, art='zahn', stollen=.028):
        L = sum(np.linalg.norm(loop[i] - loop[(i + 1) % len(loop)]) for i in range(len(loop))); s.nlink = int(round(L / teilung)); s.loop = loop; s.link = glied(L / s.nlink, w, art, stollen=stollen); s.tc = tc; s.meta['w'] = w
    def alle(s):
        """alle Teile: (Elternteil, Netz, Lage, Radius, Seite, lenkt)"""
        o = [[0, s.fest, (0, 0, 0), 0, 0, False], [1, s.rumpf, (0, 0, 0), 0, 0, False], [2, s.turm, (0, 0, 0), 0, 0, False], [3, s.rohr, (0, 0, 0), 0, 0, False], [5, s.turm2, (0, 0, 0), 0, 0, False], [6, s.rohr2, (0, 0, 0), 0, 0, False]]
        return [p for p in o if len(p[1])] + s.parts + [[par, q, pos, 0, 0, False, gier] for par, q, pos, L, gier in s.mgs()]
    def mgs(s): return [(par, q, pos, L, gier) for par, k in ((1, s.rumpf), (2, s.turm), (3, s.rohr), (5, s.turm2), (6, s.rohr2)) for q, pos, L, gier in getattr(k, 'mgs', [])]
    def ort(s, eltern): m = s.meta; t = V(*m.get('turret', (0, 0, 0))); t2 = V(*m.get('turret2', (0, 0, 0))); return {0: V(0, 0, 0), 1: V(0, 0, 0), 2: t, 3: t + V(*m.get('gun', (0, 0, 0))), 4: V(0, 0, 0), 5: t2, 6: t2 + V(*m.get('gun2', (0, 0, 0)))}[eltern]
    def szene(s, mit_kette=True, dreh=0):
        P, N, C = [], [], []
        for par, k, pos, *_ in s.alle(): p, n, c = k.get(); P.append(p + s.ort(par) + V(*pos)); N.append(n); C.append(c)
        if s.link is not None and mit_kette:
            p, n, c = s.link.get(); L = s.loop; seg = np.linalg.norm(np.roll(L, -1, 0) - L, axis=1); cum = np.concatenate([[0], np.cumsum(seg)]); tot = cum[-1]
            for i in range(s.nlink):
                d = i * tot / s.nlink; j = min(len(L) - 1, np.searchsorted(cum, d, 'right') - 1); q = L[j] + (L[(j + 1) % len(L)] - L[j]) * (d - cum[j]) / max(1e-9, seg[j]); t = norm(L[(j + 4) % len(L)] - L[j - 3])
                R = np.array([[t[0], 0, -t[1]], [0, 1, 0], [t[1], 0, t[0]]])
                for sd in (-1, 1): P.append(p @ R.T + V(q[0], sd * s.tc, q[1])); N.append(n @ R.T); C.append(c)
        return np.concatenate(P), np.concatenate(N), np.concatenate(C)
    def verschatten(s, rays=40):
        """Umgebungslicht einbrennen (gelieferte Modelle haben es schon)"""
        occ, _, _ = s.szene(); occ = np.ascontiguousarray(occ.astype(np.float32)); done = {}
        for par, k, pos, *_ in s.alle():
            if id(k) in done or getattr(k, 'fertig', False): continue
            done[id(k)] = 1; p, n, c = k.get(); pn = np.ascontiguousarray(np.concatenate([p + s.ort(par) + V(*pos), n], 1).astype(np.float32)); key = np.round(pn, 3); u, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.reshape(-1); q = np.ascontiguousarray(pn[first]); out = np.zeros(len(q), np.float32); _lib.ao(occ, len(occ) // 3, q, len(q), rays, 0.0, out); a = np.clip(out[inv] * 1.18, 0, 1); a = .34 + .66 * a; k.c = [np.concatenate([c[:, :3] * a[:, None], c[:, 3:]], 1)]; k.p = [p]; k.n = [n]; k.fertig = True
    def bild(s, pfad, yaw=-0.65, pitch=0.35, W=900, H=560, dist=9.5, ziel=(0, 0, .95), fov=32):
        P, N, C = s.szene(); g = 9; gp = np.array([(-g, -g, 0), (g, -g, 0), (g, g, 0), (-g, -g, 0), (g, g, 0), (-g, g, 0)], float); P = np.concatenate([P, gp]); N = np.concatenate([N, [(0, 0, 1)] * 6]); C = np.concatenate([C, [(.10, .10, .06, 1)] * 6])
        cp, sp, cy, sy = math.cos(pitch), math.sin(pitch), math.cos(yaw), math.sin(yaw); f = V(-cp * cy, -cp * sy, -sp); r = norm(np.cross(f, V(0, 0, 1))); u = np.cross(r, f); e = V(*ziel) - f * dist; m = np.concatenate([[*r, -r @ e], [*u, -u @ e], [*f, -f @ e]]).astype(np.float32); z = np.zeros(W * H, np.float32); rgb = np.full(W * H * 3, .45, np.float32)
        fl = lambda a: np.ascontiguousarray(a.astype(np.float32)); _lib.bild(fl(P), fl(N), fl(C[:, :3]), len(P) // 3, m, H / 2 / math.tan(math.radians(fov / 2)), W, H, z, rgb); im = (np.clip(rgb.reshape(H, W, 3) * 1.9, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)
        import cv2; im = im[:, :, ::-1].copy()
        if pfad: cv2.imwrite(pfad, im)
        return im
    def schreiben(s, ordner):
        nets = []; idx = {}; parts = []; blob = bytearray()
        def net(k):
            if id(k) in idx: return idx[id(k)]
            P, N, C = k.get(); lo = P.min(0); sc = max(1e-6, (P.max(0) - lo).max()) / 65535; q = np.round((P - lo) / sc).astype(np.uint16); nn = np.round(N * 127).astype(np.int8); cc = np.concatenate([np.sqrt(np.clip(C[:, :3], 0, 1)) * 255, C[:, 3:] * 255], 1).round().astype(np.uint8)
            row = np.concatenate([q.view(np.uint8).reshape(-1, 6), nn.view(np.uint8), cc], 1); u, inv = np.unique(row, axis=0, return_inverse=True); inv = inv.reshape(-1).astype(np.uint32); T = inv.reshape(-1, 3); T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])]
            nets.append({'v': len(u), 'i': int(T.size), 'lo': [round(float(x), 5) for x in lo], 's': float(sc)}); blob.extend(np.ascontiguousarray(u[:, :6]).tobytes()); blob.extend(np.ascontiguousarray(u[:, 6:9]).tobytes()); blob.extend(np.ascontiguousarray(u[:, 9:]).tobytes()); blob.extend(np.ascontiguousarray(T).astype(np.uint32).tobytes()); idx[id(k)] = len(nets) - 1; return idx[id(k)]
        for par, k, pos, r, sd, st, *mg_ in s.alle():
            if mg_: continue
            parts.append({'p': par, 'n': net(k), 'o': [round(float(x), 4) for x in pos], 'r': round(float(r), 4), 's': sd, 'l': bool(st)})
        m = dict(s.meta); m['parts'] = parts; m['mgs'] = [{'p': par, 'o': [round(float(e), 4) for e in pos], 'L': L, 'y': 0.0 if gier == 9 else gier, **({'d': 1} if gier == 9 else {}), 'n': net(q)} for par, q, pos, L, gier in s.mgs()]
        lm = getattr(s.turm, 'lukenmass', None) or getattr(s.rumpf, 'lukenmass', None)
        if 'luke' in m: pass
        elif lm: m['luke'] = list(lm)
        elif 'hatch' in m and not m.get('open') and not m.get('ring'): m['luke'] = [*m['hatch'][:3], m.get('luke_r', .23), m.get('luke_art', 'eine')]
        if s.link is not None: m['link'] = net(s.link); m['links'] = s.nlink; m['tc'] = s.tc; m['loop'] = [[round(float(a), 3), round(float(b), 3)] for a, b in s.loop[::2]]
        P, _, _ = s.szene(); body = P[P[:, 2] < 1.2] if len(P[P[:, 2] < 1.2]) else P; m.setdefault('half', round(float(max(body[:, 0].max(), -body[:, 0].min())), 3)); m.setdefault('wide', round(float(np.abs(body[:, 1]).max()), 3)); m.setdefault('rear', round(float(body[:, 0].min()), 3)); m['nets'] = nets; h = json.dumps(m, separators=(',', ':')).encode(); raw = struct.pack('<I', len(h)) + h + bytes(blob)
        with open(os.path.join(ordner, s.id + '.mdl'), 'wb') as f: f.write(gzip.compress(raw, 9, mtime=0))
        return len(P) // 3

_mirs = {}
def _mir(k):
    if id(k) not in _mirs: m = Kit(k.paint); m.merge(k, np.diag([1, -1, 1])); _mirs[id(k)] = (k, m)
    return _mirs[id(k)][1]
