"""Hebt deckungsgleiche Flächen auseinander: liegen zwei Farben in derselben Ebene übereinander, flackern sie im Spiel.
Das kleinere Stück rückt 2,5 mm nach aussen. Aufruf nach jedem Bau: python3 entflechten.py [id …]"""
import gzip, json, os, struct, sys, glob
import numpy as np
ORT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'godot', 'data', 'modelle')
HUB, TOL = .0025, .0016
def lesen(f):
    b = gzip.open(f).read(); n = struct.unpack('<I', b[:4])[0]; j = json.loads(b[4:4 + n]); o = 4 + n; L = []
    for q in j['nets']:
        v, i = q['v'], q['i']; P = np.frombuffer(b, np.uint16, v * 3, o).reshape(-1, 3) * q['s'] + np.array(q['lo']); N = np.frombuffer(b, np.uint8, v * 3, o + v * 6).reshape(-1, 3); C = np.frombuffer(b, np.uint8, v * 4, o + v * 9).reshape(-1, 4); T = np.frombuffer(b, np.uint32, i, o + v * 13).reshape(-1, 3); L.append((P, N, C, T)); o += v * 13 + i * 4
    return j, L
def schreiben(f, j, L):
    blob = bytearray()
    for q, (P, N, C, T) in zip(j['nets'], L):
        lo = P.min(0); lo = np.array([round(float(x), 5) - 1e-5 for x in lo]); lo = np.round(lo, 5); sc = max(1e-6, (P.max(0) - lo).max()) / 65535; u = np.clip(np.round((P - lo) / sc), 0, 65535).astype(np.uint16); q['v'] = len(P); q['i'] = int(T.size); q['lo'] = [float(x) for x in lo]; q['s'] = float(sc); blob += np.ascontiguousarray(u).tobytes() + np.ascontiguousarray(N).tobytes() + np.ascontiguousarray(C).tobytes() + np.ascontiguousarray(T).astype(np.uint32).tobytes()
    h = json.dumps(j, separators=(',', ':')).encode()
    with open(f, 'wb') as g: g.write(gzip.compress(struct.pack('<I', len(h)) + h + bytes(blob), 9, mtime=0))
def flaeche(s, t):
    p = list(s); o = np.sign((t[1][0] - t[0][0]) * (t[2][1] - t[0][1]) - (t[1][1] - t[0][1]) * (t[2][0] - t[0][0]))
    for e in range(3):
        if len(p) < 3: return 0
        a = t[e]; d = t[(e + 1) % 3] - a; n = []; w = [(d[0] * (x[1] - a[1]) - d[1] * (x[0] - a[0])) * o for x in p]
        for i in range(len(p)):
            k = (i + 1) % len(p)
            if w[i] >= 0: n.append(p[i])
            if (w[i] >= 0) != (w[k] >= 0): n.append(p[i] + (p[k] - p[i]) * w[i] / (w[i] - w[k]))
        p = n
    return abs(sum((p[i][0] - p[0][0]) * (p[i + 1][1] - p[0][1]) - (p[i][1] - p[0][1]) * (p[i + 1][0] - p[0][0]) for i in range(1, len(p) - 1))) / 2 if len(p) > 2 else 0
def netz(P, N, C, T):
    A, B, D = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]; X = np.cross(B - A, D - A); l = np.linalg.norm(X, axis=1); ok = l > 6e-5; X = X / np.maximum(l, 1e-12)[:, None]; d = (X * A).sum(1); F = C[T].astype(float).mean(1); G = {}
    for i in np.nonzero(ok)[0]: G.setdefault(tuple(np.round(X[i] * 40).astype(int)), []).append(i)
    hub = np.zeros(len(T)); summe = 0
    for key, ii in G.items():
        ii = np.array(ii); 
        if len(ii) < 2: continue
        n = X[ii[0]]; u = np.cross(n, [0, 0, 1.] if abs(n[2]) < .9 else [1., 0, 0]); u /= np.linalg.norm(u); w = np.cross(n, u); Q = np.stack([P[T[ii]] @ u, P[T[ii]] @ w], -1); dd = d[ii]; order = np.argsort(dd); lo, hi = Q.min(1), Q.max(1)
        # zusammenhängende Flächen gleicher Farbe
        par = list(range(len(ii)))
        def wurzel(a):
            while par[a] != a: par[a] = par[par[a]]; a = par[a]
            return a
        ecke = {}
        for a, i in enumerate(ii):
            for v in T[i]: 
                k = (*np.round(P[v] * 2000).astype(int), *(np.round(F[i][:3] / 24).astype(int)), int(round(F[i][3] / 12)))
                if k in ecke: par[wurzel(a)] = wurzel(ecke[k])
                else: ecke[k] = a
        W = np.array([wurzel(a) for a in range(len(ii))]); gross = {r: l[ii[W == r]].sum() for r in set(W)}; ueber = set(); einzel = set(); st = 0
        for pa in range(len(order)):
            a = order[pa]
            while dd[a] - dd[order[st]] > TOL: st += 1
            for b in order[st:pa]:
                if (lo[a] > hi[b] - 1e-4).any() or (lo[b] > hi[a] - 1e-4).any() or (W[a], W[b]) in ueber or X[ii[a]] @ X[ii[b]] < .9995: continue
                if np.abs(F[ii[a]][:3] - F[ii[b]][:3]).sum() < 14 and abs(F[ii[a]][3] - F[ii[b]][3]) < 12: continue
                f = flaeche(Q[a], Q[b])
                # innerhalb derselben Fläche: das hellere Dreieck ist das äussere
                if W[a] == W[b]:
                    if f > 3e-4: einzel.add(a if F[ii[a]][:3].sum() > F[ii[b]][:3].sum() else b); summe += f
                    continue
                if f > 3e-5: ueber |= {(W[a], W[b]), (W[b], W[a])}; summe += f
        if not ueber and not einzel: continue
        stufe = {}
        for r in sorted({x for p in ueber for x in p}, key=lambda r: -gross[r]): stufe[r] = max([stufe[q] + 1 for q in stufe if (r, q) in ueber], default=0)
        for a, i in enumerate(ii):
            if stufe.get(W[a], 0): hub[i] = min(4, stufe[W[a]]) * HUB
            if a in einzel: hub[i] += HUB
    if not (hub > 0).any(): return P, N, C, T, summe
    P2, N2, C2, T2 = [P], [N], [C], T.copy(); base = len(P)
    for h in np.nonzero(hub)[0]:
        P2.append(P[T[h]] + X[h] * hub[h]); N2.append(N[T[h]]); C2.append(C[T[h]]); T2[h] = [base, base + 1, base + 2]; base += 3
    return np.concatenate(P2), np.concatenate(N2), np.concatenate(C2), T2, summe
if __name__ == '__main__':
    for f in [os.path.join(ORT, a + '.mdl') for a in sys.argv[1:]] or sorted(glob.glob(os.path.join(ORT, '*.mdl'))):
        j, L = lesen(f); aus = [netz(*x) for x in L]; s = sum(a[4] for a in aus)
        if s > 1e-4: schreiben(f, j, [a[:4] for a in aus]); print(os.path.basename(f), round(s * 1e4), 'cm²', flush=True)
