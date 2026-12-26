"""Liest die gelieferten GLB-Modelle (Fahrzeugarchiv, Modelle V3), zerlegt sie in Einzelteile und trennt Räder und Kettenglieder ab"""
import json, struct, os, math, io
import numpy as np
from collections import defaultdict
from netz import *
HIER = os.path.dirname(os.path.abspath(__file__))
CT = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}; NC = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}
MAP = np.array([[0, 0, 1], [-1, 0, 0], [0, 1, 0]], float)

class Teil:
    __slots__ = ('P', 'N', 'C', 'c', 'd', 'n', 'lack')
    def __init__(s, P, N, C, lack): s.P = P; s.N = N; s.C = C; lo = P.min(0); hi = P.max(0); s.c = (lo + hi) / 2; s.d = hi - lo; s.n = len(P) // 3; s.lack = lack
    def lo(s): return s.c - s.d / 2
    def hi(s): return s.c + s.d / 2

def lin(a): a = np.asarray(a, float); return np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4)
_c = {}
def laden(id):
    if id in _c: return _c[id]
    from PIL import Image; from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    b = open(os.path.join(HIER, 'glb', id + '.glb'), 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); bin = b[28 + n:]
    def acc(i):
        a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; t = CT[a['componentType']]; r = np.frombuffer(bin, t, count=a['count'] * NC[a['type']], offset=v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, NC[a['type']]); return r / np.iinfo(t).max if a.get('normalized') else r
    im = j['images'][0]; v = j['bufferViews'][im['bufferView']]; tx = lin(np.array(Image.open(io.BytesIO(bin[v.get('byteOffset', 0):v.get('byteOffset', 0) + v['byteLength']])).convert('RGB')) / 255.0)[40:].reshape(-1, 3)
    de = id.startswith('de_'); base = np.median(tx[tx[:, 2] > tx[:, 0] * 1.02] if de else tx[(tx[:, 1] > tx[:, 0] * 1.1) & (tx[:, 1] > tx[:, 2] * 1.3)], 0); paint = np.array((DE if de else PL)[:3]); sk = paint.mean() / base.mean(); out = {'pos': {}, 'paint': DE if de else PL}
    for nd in j['nodes']:
        nm = nd.get('name')
        if 'mesh' not in nd:
            t = np.array(nd.get('translation', [0, 0, 0]), float); out['pos'][nm] = MAP @ t; continue
        p = j['meshes'][nd['mesh']]['primitives'][0]; at = {k: acc(q).astype(float) for k, q in p['attributes'].items()}; T = acc(p['indices']).reshape(-1, 3).astype(int); P = at['POSITION'] @ MAP.T; N = at['NORMAL'] @ MAP.T; C = at['COLOR_0'][:, :3]; w = (at['TEXCOORD_0'] < .035).all(1)
        # ohne Tarnmuster: Lackflächen in der Grundfarbe des Spiels, Schattierung der Ecken bleibt
        wie = w & (C[:, 1] >= C[:, 0] * (1.0 if de else .93)) & (C.max(1) > .03) & (C.max(1) < .5) & (de | (C[:, 2] < C[:, 0] * .8)); hell = w & (C.max(1) > .35) & (C[:, 0] > C[:, 2] * 1.15); trim = C.mean(1)[:, None] / .186 * paint * 1.15; col = np.where(w[:, None], np.where(wie[:, None], trim, np.where(hell[:, None], C * .35, C * sk * 1.25)), C * paint); al = np.where(w & ~wie & (C.max(1) < .30) & (np.ptp(C, axis=1) < .035) & (C.mean(1) > .035), .5, 1.0); col = np.concatenate([col, al[:, None]], 1)
        if nm == 'AntennaMesh': pass
        q = np.round(P / 1e-4).astype(np.int64); _, inv = np.unique(q, axis=0, return_inverse=True); t = inv.reshape(-1)[T]; r = np.concatenate([t[:, 0], t[:, 1]]); c = np.concatenate([t[:, 1], t[:, 2]]); m = inv.max() + 1; _, lab = connected_components(coo_matrix((np.ones(len(r)), (r, c)), shape=(m, m)), directed=False); lab = lab[t[:, 0]]; od = np.argsort(lab, kind='stable'); cut = np.flatnonzero(np.diff(lab[od])) + 1; L = []
        for g in np.split(od, cut):
            tt = T[g][:, ::-1].reshape(-1); L.append(Teil(P[tt], N[tt], col[tt], 1 - w[tt].mean()))
        out[nm.replace('Mesh', '')] = L
    _c[id] = out; return out

def kit(teile, paint, t=(0, 0, 0)):
    k = Kit(paint)
    for e in teile: k.add(e.P + np.asarray(t), e.N, e.C)
    k.fertig = True; return k

def achsen(T, ymin, maxr=.6, minr=.05):
    """Drehachsen quer zum Fahrzeug: runde, scheibenförmige Teile auf der rechten Seite"""
    A = []
    for e in sorted(T, key=lambda e: -e.d[0]):
        if e.n < 28 or e.c[1] < ymin or abs(e.d[0] - e.d[2]) > .012 or not 2 * minr < e.d[0] < 2 * maxr or e.d[1] > e.d[0] * 1.3: continue
        # rund? alle Ecken nahe am Kreis oder innen, nicht nur ein Quader
        r = np.hypot(e.P[:, 0] - e.c[0], e.P[:, 2] - e.c[2]).max()
        if r > e.d[0] / 2 * 1.06: continue
        for a in A:
            if math.hypot(a[0] - e.c[0], a[1] - e.c[2]) < max(.03, a[2] * .6): break
        else: A.append([e.c[0], e.c[2], e.d[0] / 2, e.c[1]])
    return A

def teilen(id, tc, w, kette=True, ymin=None, ohne=lambda e: False):
    """-> (fest, räder{(x,z,r): [Teile rechts, links]}, glieder)"""
    M = laden(id); H = M['Hull']; ymin = ymin or tc - w * .75; A = [a for a in achsen(H, ymin) if a[1] - a[2] > -.03 and a[1] < 1.25 and (kette or a[1] < a[2] + .12)]; fest = []; R = {i: ([], []) for i in range(len(A))}; links = []
    band = w * .75 + .06
    if kette:
        from scipy.spatial import ConvexHull
        pts = np.array([(a[0] + math.cos(t) * a[2], a[1] + math.sin(t) * a[2]) for a in A for t in np.linspace(0, 6.283, 40)]); hu = pts[ConvexHull(pts).vertices]
        def rand(x, z): return min(np.linalg.norm(V(x, z) - (p + (q - p) * min(1, max(0, (V(x, z) - p) @ (q - p) / max(1e-9, (q - p) @ (q - p)))))) for p, q in zip(hu, np.roll(hu, -1, 0)))
    cand = defaultdict(list)
    for e in H:
        s = abs(e.c[1]); sd = 0 if e.c[1] > 0 else 1
        if abs(s - tc) > band or ohne(e): fest.append(e); continue
        if kette and max(e.d[0], e.d[2]) < .19 and rand(e.c[0], e.c[2]) < .11 and (e.d[1] > w * .85 or e.n <= 12 and e.d[1] < w and rand(e.c[0], e.c[2]) < .11 and e.d[0] > .02) and not any(math.hypot(a[0] - e.c[0], a[1] - e.c[2]) < a[2] * .93 for a in A): links.append(e); continue
        for i, a in enumerate(A):
            q = math.hypot(a[0] - e.c[0], a[1] - e.c[2])
            if q < .012 and max(e.d[0], e.d[2]) < a[2] * 2.25: R[i][sd].append(e); break
            if q < a[2] * 1.12 and max(e.d[0], e.d[2]) < a[2] * 1.15: cand[(i, sd, round(q, 2), e.n)].append(e); break
        else: fest.append(e)
    for (i, sd, q, n), L in cand.items():
        # gleiche Teile rundum verteilt? dann gehören sie zum Rad
        w_ = sorted(math.atan2(e.c[2] - A[i][1], e.c[0] - A[i][0]) for e in L); gap = max((b - a for a, b in zip(w_, w_[1:] + [w_[0] + 2 * math.pi])), default=7)
        if len(L) >= 3 and gap < 2.6: R[i][sd].extend(L)
        else: fest += L
    return M, fest, [(A[i], R[i]) for i in R], links
