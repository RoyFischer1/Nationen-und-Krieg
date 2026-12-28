"""Liest die Netze, die die Galerie mit DUMP=… aus Fleet41.cs (Vorlagen von ChatGPT) schreibt"""
import json, struct, sys, os
import numpy as np
ORT = os.environ.get('GPT', '/home/claude/gpt')
def lies(id):
    b = open(os.path.join(ORT, id + '.bin'), 'rb').read(); n = struct.unpack('<i', b[:4])[0]; j = json.loads(b[4:4 + n]); o = 4 + n; nets = []
    for v in j['nets']:
        P = np.frombuffer(b, '<f4', v * 3, o).reshape(-1, 3); o += v * 12; N = np.frombuffer(b, '<f4', v * 3, o).reshape(-1, 3); o += v * 12; C = np.frombuffer(b, '<f4', v * 4, o).reshape(-1, 4); o += v * 16; nets.append([P.astype(float), N.astype(float), C.astype(float)])
    return j, nets
def stuecke(P):
    """zusammenhängende Teile eines Dreieckshaufens: Nummer je Dreieck"""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    _, inv = np.unique(np.round(P, 4), axis=0, return_inverse=True); inv = inv.reshape(-1); T = inv.reshape(-1, 3); m = inv.max() + 1; r = np.concatenate([T[:, 0], T[:, 1]]); c = np.concatenate([T[:, 1], T[:, 2]]); _, l = connected_components(coo_matrix((np.ones(len(r)), (r, c)), (m, m)), False); return l[T[:, 0]]
if __name__ == '__main__':
    for id in sys.argv[1:]:
        j, nets = lies(id); print('==', id)
        for p in j['parts']:
            if p['p'] == 4: continue
            P, N, C = nets[p['n']]; l = stuecke(P)
            for q in np.unique(l):
                t = np.repeat(l == q, 3); a, b = P[t].min(0), P[t].max(0); d = b - a; c = C[t].mean(0)
                if d[0] > .15 and max(d[1], d[2]) < .14 and c[:3].max() < .13 and c[0] < .13: print(p['p'], 'x %.2f..%.2f' % (a[0], b[0]), 'y %.2f z %.2f' % ((a[1] + b[1]) / 2, (a[2] + b[2]) / 2), 'd %.3f %.3f' % (d[1], d[2]), 'farbe', np.round(c, 3))
