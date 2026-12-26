"""Die neun gelieferten Modelle für das Spiel umrechnen"""
import sys
from glb import *
ORT = os.path.join(HIER, '..', '..', 'godot', 'data', 'modelle')
SPEC = {'de_pz1': (.0, 0), 'de_pz2': 0, 'de_pz38t': 0, 'de_pz4': 0, 'pl_7tp': 0, 'pl_tks': 0, 'pl_tks20': 0, 'de_sdkfz222': 0, 'pl_wz34': 0}
def spur(id): g = json.load(open(os.path.join(HIER, '..', '..', 'godot', 'data', 'vehiclegeo.json')))['pl_tks' if id == 'pl_tks20' else id]; return (g['run']['tc'] / 2, g['run']['w'], True) if 'run' in g else (g['wheels']['gauge'] / 2, g['wheels']['w'], False)
def modell(id, info=False):
    tc, w, kette = spur(id); M, fest, rad, links = teilen(id, tc, w, kette); f = Fahrzeug(id, M['paint']); P = M['pos']; z0 = P['Hull'][2]
    unten = [e for e in fest if kette and abs(e.c[1]) > tc - w * .9 and e.hi()[2] < 1.0 and e.lack < .5 and e.d[0] < 2.2 and abs(e.c[1]) - e.d[1] / 2 > tc - w * 1.6 and e.hi()[2] < max(a[1] + a[2] for a, _ in rad) - .06]; ids = {x for x in map(id_, unten)}
    f.fest = kit(unten, M['paint'], (0, 0, z0)); f.rumpf = kit([e for e in fest if id_(e) not in ids], M['paint'], (0, 0, z0)); f.fest.fertig = True
    for a, (re, li) in rad:
        for sd, L in ((1, re), (-1, li)):
            if not L: continue
            y = np.mean([e.c[1] for e in L]); k = kit(L, M['paint'], (-a[0], -y, -a[1])); f.rad(k, (a[0], y, a[1] + z0), a[2], sd, not kette and a[0] > 0)
    if kette:
        re = [e for e in links if e.c[1] > 0]; pl = [e for e in re if e.d[1] > w * .85]; c = np.array([[e.c[0], e.c[2]] for e in pl]); from scipy.spatial import ConvexHull
        kr = np.array([(a[0] + math.cos(t) * a[2], a[1] + math.sin(t) * a[2]) for a, _ in rad for t in np.linspace(0, 6.283, 60)]); hu = kr[ConvexHull(kr).vertices]; L = np.linalg.norm(np.roll(hu, -1, 0) - hu, axis=1); cum = np.concatenate([[0], np.cumsum(L)])
        def lauf(p): q = [(np.linalg.norm(p - (x + (y - x) * (t := min(1, max(0, (p - x) @ (y - x) / max(1e-12, (y - x) @ (y - x))))))), cum[i] + t * L[i]) for i, (x, y) in enumerate(zip(hu, np.roll(hu, -1, 0)))]; return min(q)[1]
        big = float(np.median([x for x in (np.hypot(e.d[0], e.d[2]) for e in pl) if x > .05])); par = sorted((lauf(c[i]), i) for i in range(len(pl)) if np.hypot(pl[i].d[0], pl[i].d[2]) > big * .72); o = [par[0][1]]
        for _, i in par[1:]:
            if np.linalg.norm(c[i] - c[o[-1]]) > big * .6 and np.linalg.norm(c[i] - c[o[0]]) > big * .6: o.append(i)
        loop = c[o]; n = len(o); e0 = min((pl[i] for i in o), key=lambda e: e.c[2] * 5 + abs(e.c[0])); step = sum(np.linalg.norm(loop[q] - loop[(q + 1) % n]) for q in range(n)) / n
        g = [e for e in re if abs(e.c[0] - e0.c[0]) < step * .55 and e.c[2] < e0.c[2] + .12]; seen = set(); gg = []
        for e in g:
            key = (e.n, tuple(np.round(e.d, 2)), round(e.c[1], 2), round(e.c[2], 2))
            if key not in seen: seen.add(key); gg.append(e)
        
        for e in gg: e.C = np.where(e.lack > .5, e.C, e.C * [.72, .78, .85, 1])
        f.link = kit(gg, M['paint'], (-e0.c[0], -tc, -e0.c[2])); f.link.fertig = True; f.loop = fein(loop + V(0, z0)); f.nlink = n; f.tc = tc; f.meta['w'] = w
        if info: print('  Glieder', len(pl), n, 'offen', round(float(np.linalg.norm(loop[0] - loop[-1])), 3), 'Teilung', round(step, 3), 'Teile je Glied', len(gg), len(links))
    if 'Turret' in M: f.turm = kit(M['Turret'], M['paint']); f.meta['turret'] = P['Turret'].tolist()
    else: f.turm = Kit(M['paint'])
    # Maschinengewehre (Turm und Bug) als eigene Teile ausbauen
    lauf = [e for e in M['Gun'] if e.n in (28, 36) and .30 < e.d[0] < .50 and .035 < e.d[1] < .05 and abs(e.c[1]) > .05] if id not in ('de_pz1',) else []; bug = [e for e in fest if id == 'de_pz38t' and e.n == 44 and .3 < e.d[0] < .45 and abs(e.c[1] + .38) < .03 and e.c[0] > 1.8]
    f.rohr = kit([e for e in M['Gun'] if id_(e) not in {id_(q) for q in lauf}], M['paint']); f.rohr.mgs = []; f.rohr.fertig = True
    for e in lauf: a = (e.lo()[0], e.c[1], e.c[2]); q = kit([e], M['paint'], (-a[0], -a[1], -a[2])); q.fertig = True; f.rohr.mgs.append((q, a, float(e.d[0]), 0.0))
    if bug:
        e = bug[0]; ids |= {id_(e)}; f.rumpf = kit([e_ for e_ in fest if id_(e_) not in ids], M['paint'], (0, 0, z0)); a = (e.lo()[0], e.c[1], e.c[2]); q = kit([e], M['paint'], (-a[0], -a[1], -a[2])); q.fertig = True; f.rumpf.mgs = [(q, (a[0], a[1], a[2] + z0), float(e.d[0]), 0.0)]
    f.meta['gun'] = P['Gun'].tolist(); f.meta['muzzle'] = P['Muzzle'].tolist()
    if 'Muzzle2' in P: f.meta['muzzle2'] = P['Muzzle2'].tolist()
    if 'Antenna' in M: f.rumpf.merge(kit(M['Antenna'], M['paint']), None, P['Antenna']); f.rumpf.fertig = True
    f.meta['tracked'] = kette; return f
LUKE_R = {'de_pz1': .22, 'de_pz2': .24, 'de_pz38t': .26, 'de_pz4': .25, 'pl_7tp': .25, 'pl_wz34': .20, 'pl_tks': .20, 'pl_tks20': .20}
id_ = __builtins__.id if not isinstance(__builtins__, dict) else __builtins__['id']
LUKE = {'de_pz1': (-.18, .12, .52), 'de_pz2': (-.28, 0, .53), 'de_pz38t': (-.22, -.30, .70), 'de_pz4': (-.80, 0, 1.0), 'pl_7tp': (-.35, .0, .82), 'de_sdkfz222': (-.25, .1, .30), 'pl_wz34': (-.05, 0, .47), 'pl_tks': (.38, -.30, 1.35), 'pl_tks20': (.38, -.30, 1.35)}
if __name__ == '__main__':
    os.makedirs(ORT, exist_ok=True); ims = []
    for id in SPEC:
        f = modell(id, True); f.meta['hatch'] = LUKE[id]; f.meta['luke_r'] = LUKE_R.get(id, .22); f.meta['open'] = id == 'de_sdkfz222'; n = f.schreiben(ORT); print(id, 'Dreiecke', n, 'Räder', len(f.parts), [(round(p[2][0], 2), round(p[2][2], 2), round(p[3], 2), len(p[1]) // 3) for p in f.parts if p[4] > 0], os.path.getsize(os.path.join(ORT, id + '.mdl')) // 1000, 'kB'); ims.append(f.bild(None, dist=8.5 if 'pz4' in id else 7.5))
    import cv2; cv2.imwrite('/tmp/neun.jpg', np.concatenate([np.concatenate(ims[i:i + 3], 1) for i in (0, 3, 6)], 0))
