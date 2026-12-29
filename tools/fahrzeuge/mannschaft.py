"""Mannschaftslastwagen je Armee: tragen eine ganze Gruppe, dazu leichte Geschütze. Letzter Schritt nach armeen.py"""
import json, os
import numpy as np
import entflechten as ent
F = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'godot', 'data', 'units1939.json')
# id, Land, Seite, Name, kurz, Sitze, Preis, Tempo, Text
L = [('de_mlkw', 'DE', 'DE', 'Opel Blitz (Mannschaft)', 'Opel Blitz', 12, 24, 7.2, 'Dreitonner mit Sitzbänken: bringt eine ganze Gruppe schnell nach vorn. Ungepanzert, darum vor dem Feind absitzen lassen.'),
     ('pl_mlkw', 'PL', 'PL', 'Polski Fiat 621 L (Mannschaft)', 'Fiat 621', 18, 26, 6.8, 'Lastwagen der motorisierten Kavallerie, fasst eine ganze Drużyna. Ungepanzert.'),
     ('fr_mlkw', 'FR', 'PL', 'Renault AGK (Mannschaft)', 'Renault AGK', 12, 24, 6.8, 'Lastwagen der «Dragons portés» und motorisierten Divisionen. Ungepanzert.'),
     ('uk_mlkw', 'UK', 'PL', 'Bedford OY (Mannschaft)', 'Bedford OY', 12, 24, 7.0, 'Dreitonner, der die Infanterie in Frankreich und in der Wüste trug. Ungepanzert.'),
     ('it_mlkw', 'IT', 'DE', 'Fiat 626 (Mannschaft)', 'Fiat 626', 12, 24, 6.9, 'Lastwagen der Bersaglieri und motorisierten Divisionen in Libyen. Ungepanzert.')]
def pritsche(id):
    """Offene Ladefläche der gelieferten Lastwagen: die Bordwände waren massive Platten über die ganze Breite; aushöhlen, Innenwände einziehen, Bänke mit Blick nach innen"""
    f = os.path.join(ent.ORT, id + '.mdl'); j, L = ent.lesen(f)
    if j.get("hohl"): return
    P, N, C, T = L[0]; Q = P[T]; X = np.cross(Q[:, 1] - Q[:, 0], Q[:, 2] - Q[:, 0]); n = X / np.maximum(np.linalg.norm(X, axis=1), 1e-9)[:, None]; m = Q.mean(1); quer = Q[:, :, 1].max(1) - Q[:, :, 1].min(1)
    platte = (abs(n[:, 2]) > .9) & (m[:, 2] > 1.215) & (m[:, 2] < 1.615) & (quer > 1.6) & (Q[:, :, 0].max(1) < j['seats'][0][0] + .52); assert platte.sum() > 6; S = Q[platte]; x0, x1, w = S[:, :, 0].min(), S[:, :, 0].max(), S[:, :, 1].max(); oben, unten, d = float(m[platte, 2].max()), 1.17, .045; T = T[~platte]
    bord = (m[~platte][:, 2] > unten) & (abs(m[~platte][:, 1]) > w - .02) & (m[~platte][:, 0] < x1); farbe = np.median(C[T[bord].reshape(-1)], axis=0).astype(np.uint8) if bord.any() else np.array([120, 110, 80, 255], np.uint8); V, NN, CC, TT = [P], [N], [C], [T]; o = len(P)
    def quad(a, b, c, e, nn, dunkel=1.):
        nonlocal o; V.append(np.array([a, b, c, e], float)); NN.append(np.tile(np.round(np.array(nn) * 127).astype(np.int8).view(np.uint8), (4, 1))); fa = farbe.copy(); fa[:3] = (fa[:3] * dunkel).astype(np.uint8); CC.append(np.tile(fa, (4, 1))); q = np.array([[o, o + 1, o + 2], [o, o + 2, o + 3]], np.uint32); p = V[-1]; TT.append(q if np.dot(np.cross(p[1] - p[0], p[2] - p[0]), nn) > 0 else q[:, ::-1]); o += 4
    xa, xb, y = x0 + d, x1 - d, w - d
    for s in (-1, 1): quad((xa, s * y, unten), (xb, s * y, unten), (xb, s * y, oben), (xa, s * y, oben), (0, -s, 0), .82); quad((x0, s * y, oben), (x1, s * y, oben), (x1, s * w, oben), (x0, s * w, oben), (0, 0, 1))
    for x, r, e in ((xa, 1, x0), (xb, -1, x1)): quad((x, -y, unten), (x, y, unten), (x, y, oben), (x, -y, oben), (r, 0, 0), .78); quad((x, -y, oben), (x, y, oben), (e, y, oben), (e, -y, oben), (0, 0, 1))
    L[0] = (np.concatenate(V), np.concatenate(NN), np.concatenate(CC), np.concatenate(TT)); z = j['seats'][0][2]; j['seats'] = [[round(float(xb - .30 - (xb - xa - .62) * i / 5), 3), s * .74, z - .04, 1.571 * s] for i in range(6) for s in (-1, 1)]; j['hohl'] = True; ent.schreiben(f, j, L); print(id, 'Pritsche', round(x0, 2), round(x1, 2), 'Bord', round(oben, 2))
def main():
    for l in ('fr', 'uk', 'it'): pritsche(l + '_lkw_offen')
    d = json.load(open(F)); U = [u for u in d['units'] if u['id'] not in {q[0] for q in L}]; by = {u['id']: u for u in U}
    for id, land, seite, name, kurz, sitze, preis, v, text in L:
        a = json.loads(json.dumps(by['pl_c4p'])); a.update(id=id, land=land, nation=seite, name=name, short=kurz, cost=preis, preis=preis, strength=4, mobility='wheel', speed=v, note=text, tons=3.6, seats=sitze, hitch=1.6, haeufig=1.6, familie='Mannschaftswagen', modell=id[:2] + '_lkw_offen', von=1939, bis=1941, neu=True, box={'h1': 2.1, 'h2': 2.1}); a['look'] = {'kind': 'zug', 'len': 6 if land == 'DE' else 5.8, 'wid': 2.25}; a.pop('uniform', None)
        if land in ('FR', 'UK', 'IT'): a['uniform'] = {'FR': 'pl_fr', 'UK': 'pl_uk', 'IT': 'it'}[land]
        U.append(a); d['drive'][id] = {'acc': .95, 'brake': 2.4, 'pivot': 0, 'radius': 7, 'turret': 0, 'sway': 1.1}
    d['units'] = U; open(F, 'w').write('{"units":[\n' + ',\n'.join(json.dumps(u, ensure_ascii=False) for u in U) + '\n],\n"drive":{\n' + ',\n'.join(json.dumps(k) + ':' + json.dumps(w) for k, w in d['drive'].items()) + '\n}}\n'); print(len(U), 'Einheiten')
if __name__ == '__main__': main()
