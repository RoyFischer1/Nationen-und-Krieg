"""Von ChatGPT gezeichnete Fahrzeuge (Paket V6) überarbeitet: ein Anstrich ohne Tarnung, eingebrannte Schatten, richtige Rohrlängen, eigene MG-Teile, Luken und Sitze.
Vorlage neu auslesen: Galerie mit DUMP=fr_ft,… und --galerie=/home/claude/gpt starten, danach hier `python3 gpt.py [id …]`"""
import sys
from teile import *
from gptlesen import lies, stuecke
import cv2
FR = (0.100, 0.112, 0.056, 1); FT = (0.122, 0.118, 0.060, 1); UK = (0.112, 0.106, 0.057, 1); IT = (0.158, 0.137, 0.082, 1); PL_ = (0.125, 0.120, 0.062, 1); PLW = (0.100, 0.100, 0.055, 1)
# Vorlage -> Einstellungen; rohr = Faktor der Rohrlänge, mg = (Träger, x, y, z, Länge), weg = (y, r) Stummel im Rohrträger, luke
S = {
    'fr_ft': dict(farbe=FT, luke=None), 'fr_r35': dict(farbe=FR, mg=[(3, .16, -.17, 0, .36)]), 'fr_r40': dict(farbe=FR, rohr=.80, mg=[(3, .16, -.17, 0, .36)]), 'fr_h35': dict(farbe=FR, mg=[(3, .16, -.17, 0, .36)]),
    'fr_s35': dict(farbe=FR, rohr=.80, mg=[(3, .16, -.17, 0, .36)]), 'fr_amd': dict(farbe=FR, mg=[(3, .16, -.17, 0, .36)]), 'fr_ue': dict(farbe=FR, offen=True, sitze='ue'),
    'uk_light': dict(farbe=UK, mg=[(3, .30, .161, 0, .30)]), 'uk_a9': dict(farbe=UK, mg=[(1, 1.90, -.57, 1.565, .38), (1, 1.90, .57, 1.565, .38), (3, .30, .161, 0, .26)]), 'uk_val': dict(farbe=UK, mg=[(3, .30, .161, 0, .26)]),
    'uk_crusader': dict(farbe=UK, spiegel=True, mg=[(1, 1.98, -.57, 1.365, .38), (3, .30, .161, 0, .26)]), 'uk_carrier': dict(farbe=UK, offen=True, sitze='carrier'),
    'it_l3': dict(farbe=IT), 'it_m13': dict(farbe=IT, rohr=.78, mg=[(1, 1.40, .30, 1.37, .34), (1, 1.40, .43, 1.37, .34), (3, .16, -.17, 0, .36)]), 'it_m14': dict(farbe=IT, rohr=.78, mg=[(1, 1.40, .30, 1.37, .34), (1, 1.40, .43, 1.37, .34), (3, .16, -.17, 0, .36)]),
    'fr_truck': dict(farbe=FR), 'uk_truck': dict(farbe=UK), 'it_truck': dict(farbe=IT), 'uk_moto': dict(farbe=UK, offen=True), 'it_moto': dict(farbe=IT, offen=True), 'it_tl37': dict(farbe=IT, offen=True), 'fr_w15': dict(farbe=FR, offen=True), 'uk_dingo': dict(farbe=UK, offen=True),
}
ALS = {'pl_ft': ('fr_ft', PL_), 'it_f3000': ('fr_ft', IT), 'pl_r35': ('fr_r35', PL_), 'pl_hotchkiss': ('fr_h35', PL_), 'pl_fr_r35': ('fr_r35', FR), 'pl_fr_r40': ('fr_r40', FR), 'pl_uk_val': ('uk_val', UK), 'fr_lkw': ('fr_truck', FR), 'uk_lkw': ('uk_truck', UK), 'it_lkw': ('it_truck', IT), 'fr_lkw_offen': ('fr_truck', FR), 'uk_lkw_offen': ('uk_truck', UK), 'it_lkw_offen': ('it_truck', IT)}
PRITSCHE = {'fr_truck': (-3.45, .85, 1.20), 'uk_truck': (-3.0, .95, 1.19), 'it_truck': (-3.0, 1.2, 1.18)}
def baue(id, neu=None, farbe=None):
    o = S[id]; j, nets = lies(id); farbe = farbe or o['farbe']; f = Fahrzeug(neu or id, farbe); f.meta['paint'] = [round(c, 4) for c in farbe[:3]]
    alle = np.concatenate([n[2] for n in nets]); u, c = np.unique(np.round(alle, 3), axis=0, return_counts=True); u = u[np.argsort(-c)]; bunt = [q for q in u if q[3] > .9 and q[0] > .035]; lack = bunt[0] if id != 'it_l3' else np.array([.09, .114, .039, 1])
    # Grundton ist der häufigste Lack; der abgesetzte Ton ist 0,66 davon
    trim = lack.copy(); trim[:3] = lack[:3] * .66
    if id == 'it_l3': trim = np.array([.039, .055, .024, 1])
    def malen(C, tl=''):
        C = C.copy(); a = np.abs(C[:, :3] - lack[:3]).max(1) < .012; b = np.abs(C[:, :3] - trim[:3]).max(1) < .012; C[a, :3] = farbe[:3]; C[b, :3] = np.array(farbe[:3]) * .80; rolle = (np.abs(C[:, :3] - [.184, .125, .051]).max(1) < .012) | (np.abs(C[:, :3] - [.184, .129, .078]).max(1) < .012) | (np.abs(C[:, :3] - [.129, .141, .075]).max(1) < .012) | (np.abs(C[:, :3] - [.322, .227, .106]).max(1) < .012); C[rolle, :3] = [.120, .108, .070]; hell = (C[:, 0] > .6) & (C[:, 3] > .9); C[hell] = [.34, .34, .30, .5] if 'turm' not in tl else [.45, .45, .41, 1]; gruen = (np.abs(C[:, :3] - [.318, .325, .2]).max(1) < .02) if id == 'it_l3' else hell & False; C[gruen, :3] = np.array(farbe[:3]) * 1.15; C[(C[:, 3] < .9) & (C[:, 0] < .11), :3] *= .55 if id.endswith('truck') else 1; gg = (C[:, 1] > C[:, 0] * 1.1) & (C[:, 1] > C[:, 2] * 1.4) & (C[:, 3] > .9) & (np.abs(C[:, :3] - farbe[:3]).max(1) > .02) & (np.abs(C[:, :3] - np.array(farbe[:3]) * .8).max(1) > .02); C[gg, :3] = np.array(farbe[:3]) * (1.1 if id == 'it_l3' else 1); rot = (C[:, 0] > .25) & (C[:, 1] < .06); C[rot, :3] = [.20, .028, .016] if farbe is UK else np.array(farbe[:3]) * .8; return C
    kits = {}
    def kit(i, weg=None, fn=None, tl=''):
        P, N, C = nets[i]; P = P.copy(); N = N.copy(); C = malen(C, tl); T = P.reshape(-1, 3, 3); e1 = T[:, 1] - T[:, 0]; e2 = T[:, 2] - T[:, 0]; g = np.cross(e1, e2); sg = (g * N.reshape(-1, 3, 3).mean(1)).sum(1) < 0; ix = np.arange(len(P)).reshape(-1, 3); ix[sg] = ix[sg][:, ::-1]; ix = ix[np.linalg.norm(g, axis=1) > 1e-10]
        if weg is not None: ix = ix[~weg(P[ix].mean(1))]
        if fn: P = fn(P)
        ix = ix.reshape(-1); return Kit(farbe).add(P[ix], N[ix], C[ix])
    mgs = o.get('mg', [])
    for p in j['parts']:
        i = p['n']
        if p['p'] == 4: kits.setdefault(i, kit(i)); f.rad(kits[i], p['o'], p['r'], p['s'], bool(p['l'])); continue
        here = [m for m in mgs if m[0] == p['p']]; spg = o.get('spiegel') and p['p'] == 1
        def weg(m, here=here, par=p['p'], spg=spg):
            r = np.zeros(len(m), bool)
            for _, x, y, z, L in here: r |= (np.hypot(m[:, 1] * (-1 if spg else 1) - y, m[:, 2] - z) < .032) & (m[:, 0] > x - (.02 if par == 3 else 0))
            return r
        fk = o.get('rohr', 1); fn = (lambda P: np.stack([np.where((P[:, 0] > .27) & (np.hypot(P[:, 1], P[:, 2]) < .07), .27 + (P[:, 0] - .27) * fk, P[:, 0]), P[:, 1], P[:, 2]], 1)) if p['p'] == 3 and fk != 1 else None
        k = kit(i, weg if here else None, fn, 'turm' if p['p'] == 2 else ''); ziel = {0: f.fest, 1: f.rumpf, 2: f.turm, 3: f.rohr}[p['p']]; ziel.merge(k, np.diag([1, -1, 1]) if spg else None, p['o'])
    if j['turm']: f.meta['turret'] = j['turret']
    if j['gun'][2]: f.meta['gun'] = j['gun']
    if j['muzzle'][0]: m = list(j['muzzle']); m[0] = .27 + (m[0] - .27) * o.get('rohr', 1); f.meta['muzzle'] = m
    for par, x, y, z, L in mgs: mg({1: f.rumpf, 2: f.turm, 3: f.rohr}[par], (x, y, z), L)
    if j['hook']: f.meta['hook'] = [j['hook'][0] - .02, j['hook'][2]]
    if j['link'] >= 0: f.link = kit(j['link']); f.loop = np.array(j['loop']); f.nlink = j['links']; f.tc = j['tc']; f.meta['tracked'] = True; f.meta['w'] = float(np.ptp(f.link.get()[0][:, 1]))
    else: f.meta['tracked'] = False
    # Farbe der Kette wie bei den übrigen Fahrzeugen
    if f.link is not None: P, N, C = f.link.get(); C = C.copy(); C[C[:, 3] < .9] = TRACK; f.link.c = [C]
    return f, j, o
def fertig(id, neu=None, farbe=None):
    f, j, o = baue(id, neu, farbe); t = id[3:]; h = j['hatch']
    if id in ('fr_r35', 'fr_r40', 'fr_h35', 'fr_s35'):
        P = f.turm.get()[0]; hinten = P[(abs(P[:, 1]) < .2) & (P[:, 2] > .15) & (P[:, 2] < .45)][:, 0].min(); f.meta['luke'] = [round(float(hinten) + .01, 3), 0, .16, .25, 'heck']; f.meta['hatch'] = [round(float(hinten) + .14, 3), 0, .42]
    elif id in ('uk_light', 'uk_a9', 'uk_val', 'uk_crusader', 'it_m13', 'it_m14', 'fr_amd', 'fr_ft'): f.meta['hatch'] = h; f.meta['luke'] = [h[0], h[1], h[2] + .006, {'fr_ft': .20, 'uk_light': .22, 'fr_amd': .20}.get(id, .235), 'eine']
    elif id == 'it_l3': f.meta['hatch'] = [-.10, .26, 1.24]
    if o.get('offen'): f.meta['open'] = True
    if o.get('sitze') == 'ue': f.meta['seats'] = []
    if o.get('sitze') == 'carrier': f.meta['seats'] = [[.42, .36, .72], [-.45, -.48, .74, -1.57], [-.45, .48, .74, 1.57], [-1.05, -.48, .74, -1.57], [-1.05, .48, .74, 1.57]]
    if 'moto' in id: f.meta['seats'] = [[-.20, 0, .866]]
    if t == 'truck': f.meta['kabine'] = True
    if neu and neu.endswith('_offen'):
        P, N, C = f.rumpf.get(); T = P.reshape(-1, 3, 3).mean(1); lo = P[:, 0].min(); weg = (T[:, 2] > 1.62) & (T[:, 0] < PRITSCHE[id][1] + .06); ix = np.arange(len(P)).reshape(-1, 3)[~weg].reshape(-1); f.rumpf = Kit(f.paint).add(P[ix], N[ix], C[ix]); x0, x1, z = PRITSCHE[id][0], PRITSCHE[id][1], PRITSCHE[id][2]
        for y in np.linspace(-.93, .93, 9)[:-1]: f.rumpf.box(x0 + .08, x1 - .05, y + .008, y + .224, z - .03, z, WOOD, .004)
        for s in (-1, 1): f.rumpf.box(x0 + .25, x1 - .15, min(s * .58, s * .92), max(s * .58, s * .92), z + .42, z + .46, WOOD, .006); [f.rumpf.box(x - .03, x + .03, min(s * .62, s * .68), max(s * .62, s * .68), z, z + .42, WOOD, 0) for x in np.linspace(x0 + .4, x1 - .3, 3)]
        f.rumpf.box(x1 + .06, x1 + .10, -.90, .90, 1.2, 1.95, None, .01)
        f.meta['seats'] = [[x1 - .42 - .55 * i, s * .72, z + .46, 1.571 * -s] for i in range(5) for s in (-1, 1) if x1 - .42 - .55 * i > x0 + .3]; f.meta['open'] = True
    return f
if __name__ == '__main__':
    a = sys.argv[1:]; L = [q for q in S if q not in ('it_l3', 'fr_s35', 'it_tl37', 'fr_w15', 'uk_dingo') and not q.endswith('truck')] + list(ALS); L = a or L; ims = []
    for q in L:
        v = ALS.get(q); f = fertig(v[0], q, v[1]) if v else fertig(q); f.verschatten(); n = f.schreiben(neun.ORT); print(q, 'Dreiecke', n, 'kB', os.path.getsize(os.path.join(neun.ORT, q + '.mdl')) // 1000, 'luke', f.meta.get('luke'), 'mündung', f.meta.get('muzzle'), flush=True)
        if not v or 'lkw' in q: ims += [f.bild(None, yaw=y, dist=max(6.0, 1.6 * max(abs(e) for e in f.szene()[0][:, 0]) * 2 * .95), W=760, H=470) for y in (-.65, 2.6)]
    while len(ims) % 4: ims.append(np.full_like(ims[0], 230))
    for s in range(0, len(ims), 16): cv2.imwrite('/tmp/gpt%d.jpg' % (s // 16), np.concatenate([np.concatenate(ims[i:i + 4], 1) for i in range(s, min(len(ims), s + 16), 4)], 0))
