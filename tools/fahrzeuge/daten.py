"""Trägt die Fahrzeuge aus dem Archiv als Einheiten ein (units1939.json): Werte, Zeitraum, Funktionen; Trefferkästen kommen aus den Modellen"""
import json, gzip, struct, os, math
import numpy as np
H = os.path.dirname(os.path.abspath(__file__)); G = os.path.join(H, '..', '..', 'godot', 'data'); F = os.path.join(G, 'units1939.json')
def mdl(id):
    b = gzip.open(os.path.join(G, 'modelle', id + '.mdl')).read(); n = struct.unpack('<I', b[:4])[0]; j = json.loads(b[4:4 + n]); o = 4 + n; nets = []
    for q in j['nets']: P = np.frombuffer(b, np.uint16, q['v'] * 3, o).reshape(-1, 3) * q['s'] + np.array(q['lo']); nets.append(P); o += q['v'] * 13 + q['i'] * 4
    return j, nets
def kasten(id):
    """Wanne und Turm als Kästen für die Treffer"""
    j, nets = mdl(id); t = np.array(j.get('turret', [0, 0, 0])); g = lambda p: np.concatenate([nets[q['n']] + q['o'] for q in j['parts'] if q['p'] == p] or [np.zeros((0, 3))]); hull = g(1); tur = g(2); rad = g(4); alles = np.concatenate([hull, rad]); lo, hi = np.percentile(alles[:, 0], [.4, 99.6]); w = 2 * np.percentile(abs(alles[:, 1]), 99); z = t[2] if len(tur) else np.percentile(hull[hull[:, 2] < 2.6][:, 2], 98.5); r = {'len': round(hi - lo, 2), 'wid': round(w, 2)}; b = {'h1': round(float(z), 2)}
    if len(tur) and not j.get('ring'):
        a = np.concatenate([tur + t] + ([g(5) + j['turret2']] if 'turret2' in j else [])); q = a[a[:, 2] < t[2] + .8]; x0, x1 = np.percentile(q[:, 0], [2, 98]); b.update(h2=round(float(np.percentile(q[:, 2], 99)), 2), tl=round(x1 - x0, 2), tw=round(2 * float(np.percentile(abs(q[:, 1] - (0 if 'turret2' in j else t[1])), 98)), 2), tx=round((x0 + x1) / 2, 2))
    else: b['h2'] = b['h1']
    if (len(tur) and b.get('tl', 0) < .5): b = {'h1': max(b['h1'], round(float(np.percentile(np.concatenate([hull] + ([tur + t] if len(tur) else []))[:, 2], 97)), 2))}; b['h2'] = b['h1']  # Geschützlager in der Wanne (Semovente, L3) ist kein Turm: der Aufbau zählt als Ganzes
    return r, b
MG = lambda n='MG 34': {'name': n, 'range': 360, 'rof': 30, 'acc': .3, 'he': .22, 'ap': 8, 'dmg': 1, 'supp': 7}
MG13 = {'name': '2 × MG 13', 'range': 330, 'rof': 32, 'acc': .3, 'he': .22, 'ap': 8, 'dmg': 1, 'supp': 7}
CKM = lambda n='ckm wz. 25': {'name': n, 'range': 360, 'rof': 26, 'acc': .3, 'he': .22, 'ap': 8, 'dmg': 1, 'supp': 7}
K2 = {'name': '2 cm KwK 30', 'range': 450, 'rof': 24, 'acc': .38, 'he': .45, 'ap': 20, 'dmg': 2, 'supp': 8, 'aoe': 4}
def K(n, ap, rof=12, he=.5, dmg=4, aoe=5, rng=510, acc=.48, supp=10): return {'name': n, 'range': rng, 'rof': rof, 'acc': acc, 'he': he, 'ap': ap, 'dmg': dmg, 'supp': supp, 'aoe': aoe}
K37 = K('3,7 cm KwK 36', 38, 13); K5 = K('5 cm KwK 38 L/42', 58, 11, .95, 5, 7, 540, .5, 14); K75 = {'name': '7,5 cm KwK 37 L/24', 'range': 540, 'rof': 9, 'acc': .42, 'he': 2, 'ap': 35, 'dmg': 6, 'supp': 28, 'aoe': 10}; ST = dict(K75, name='7,5 cm StuK 37 L/24', rof=10, acc=.46); SA18 = K('37 mm SA 18', 22, 11, .45, 3, 5, 400, .4, 9)
def BUG(n='MG 34 (Bug)', rof=22): return {'name': n, 'range': 330, 'rof': rof, 'acc': .26, 'he': .22, 'ap': 8, 'dmg': 1, 'supp': 6, 'sitz': 'bug', 'neu': True}
def mit(w, **k): return dict(w, **k)
KEIN = {'name': 'keine', 'range': 1, 'rof': .01, 'acc': 0, 'he': 0, 'ap': 0, 'dmg': 0, 'supp': 0}
# id: Name, Kurzname, Gattung, von, bis, Preis, Zustand, Mann, vorn, Seite, oben, Tempo m/s, Tonnen, Waffen, Drehturm rad/s, Zusätze, Text
T = [
 ('de_pz1a', 'Panzer I Ausf. A', 'Pz I A', 'tank', 39, 40, 35, 7, 2, 13, 13, 6, 5.2, 5.4, [MG13], .42, {'haeufig': .5}, 'Die erste Serie mit vier Laufrollen und schwachem Krupp-Motor. 1939 noch in grosser Zahl bei der Truppe, nur zwei MG.'),
 ('de_bef1', 'Kleiner Panzerbefehlswagen I', 'Bef.Wg. I', 'fuehr', 39, 41, 50, 8, 3, 13, 13, 8, 5.4, 5.9, [MG()], 0, {'command': 1, 'radio': 1, 'max': 2}, 'Führungsfahrzeug mit zwei Funkgeräten und festem Aufbau. Truppen in der Nähe fangen sich unter Beschuss schneller, Artillerie schiesst auf gemeldete Ziele genauer.'),
 ('de_pz2f', 'Panzer II Ausf. F', 'Pz II F', 'tank', 41, 41, 68, 10, 3, 35, 20, 10, 5.9, 9.5, [K2, MG()], .36, {}, 'Letzte Serie des Panzer II mit 35 mm Bugpanzerung und gerader Front. 1941 nur noch Aufklärer.'),
 ('de_pz35t', 'Panzer 35(t)', 'Pz 35(t)', 'tank', 39, 41, 82, 10, 4, 25, 16, 8, 5.2, 10.5, [K('3,7 cm KwK 34(t)', 35, 11), MG('MG 37(t)'), BUG('MG 37(t) (Bug)')], .28, {}, 'Tschechische Skoda-Konstruktion, 1939 bei der 1. leichten Division. Gute Kanone, genietete Panzerung.'),
 ('de_pz3e', 'Panzer III Ausf. E', 'Pz III E', 'tank', 39, 41, 108, 12, 5, 30, 30, 16, 5.9, 19.5, [K37, MG('2 × MG 34'), BUG()], .27, {'haeufig': .7}, 'Der eigentliche Kampfpanzer mit Drehstabfederung und fünf Mann Besatzung. 1939 gab es erst wenige Dutzend.'),
 ('de_pz3f', 'Panzer III Ausf. F', 'Pz III F', 'tank', 40, 41, 108, 12, 5, 30, 30, 16, 5.9, 19.8, [K37, MG('2 × MG 34'), BUG()], .27, {}, 'Weitgehend wie die Ausf. E, erkennbar an den Bremslüftern am Bug. Im Frankreichfeldzug mit der 3,7-cm-Kanone, später teils auf 5 cm umgerüstet.'),
 ('de_pz3gh', 'Panzer III Ausf. H', 'Pz III H', 'tank', 41, 41, 138, 13, 5, 60, 30, 16, 5.7, 21.8, [K5, MG(), BUG()], .27, {}, 'Mit 5 cm L/42, breiteren Ketten und 30-mm-Zusatzplatten an Bug und Front.'),
 ('de_pz3j', 'Panzer III Ausf. J', 'Pz III J', 'tank', 41, 41, 138, 13, 5, 50, 30, 16, 5.8, 21.5, [K5, MG(), BUG()], .27, {}, '1941 mit durchgehend 50 mm starker Front und kurzer 5-cm-Kanone. Die lange L/60 folgte erst ab Dezember 1941.'),
 ('de_pz4f', 'Panzer IV Ausf. F', 'Pz IV F', 'tank', 41, 41, 145, 14, 5, 50, 30, 11, 5.4, 22.3, [K75, MG(), BUG()], .245, {}, 'Letzte Ausführung mit dem kurzen Rohr, 50 mm Frontpanzerung und breiteren Ketten.'),
 ('de_stug3b', 'StuG III Ausf. B', 'StuG III', 'tank', 40, 41, 118, 12, 4, 50, 30, 11, 5.3, 20.2, [ST], 0, {'stealth': .72, 'acc': .55}, 'Sturmgeschütz ohne Drehturm zur Unterstützung der Infanterie. Niedrig und vorn stark gepanzert, richtet durch Drehen des ganzen Fahrzeugs.'),
 ('de_pzj1', 'Panzerjäger I', 'Pz.Jäg. I', 'at', 40, 41, 78, 8, 3, 14, 13, 1, 5.3, 6.4, [K('4,7 cm Pak(t)', 48, 12, .6, 5, 5, 560, .54, 9)], 0, {'stealth': .85, 'open': 1}, 'Tschechische 4,7-cm-Pak auf dem Fahrgestell des Panzer I. Durchschlägt 48 mm, genug für die meisten Panzer von 1940; der Schild ist oben und hinten offen.'),
 ('de_sdkfz221', 'Sd.Kfz. 221', 'Sd.Kfz. 221', 'recon', 39, 41, 34, 5, 2, 8, 5, 1, 8.7, 4.0, [MG()], .6, {}, 'Kleinster Panzerspähwagen mit offenem MG-Turm und zwei Mann Besatzung.'),
 ('de_sdkfz223', 'Sd.Kfz. 223 (Funk)', 'Sd.Kfz. 223', 'recon', 39, 41, 44, 5, 3, 8, 5, 1, 8.5, 4.4, [MG()], .6, {'radio': 1, 'haeufig': .5}, 'Funkwagen mit umlegbarer Rahmenantenne. Meldet Ziele an die Artillerie, die dadurch genauer schiesst.'),
 ('de_sdkfz231', 'Sd.Kfz. 231 (8-Rad)', 'Sd.Kfz. 231', 'recon', 39, 41, 68, 8, 4, 15, 8, 6, 8.6, 8.3, [K2, MG()], .5, {'radius': 5.5}, 'Schwerer Spähwagen mit Antrieb und Lenkung auf allen acht Rädern. Geländegängig und in beide Richtungen gleich schnell.'),
 ('de_sdkfz232', 'Sd.Kfz. 232 (8-Rad, Funk)', 'Sd.Kfz. 232', 'recon', 39, 41, 78, 8, 4, 15, 8, 6, 8.4, 8.8, [K2, MG()], .5, {'radio': 1, 'radius': 5.5, 'haeufig': .5}, 'Der Achtradwagen mit Weitverkehrsfunk und grosser Rahmenantenne. Meldet Ziele an die Artillerie.'),
 ('de_sdkfz251b', 'Sd.Kfz. 251/1 Ausf. B', 'SPW 251', 'trans', 40, 41, 58, 7, 2, 14, 8, 1, 6.6, 7.8, [MG()], .8, {'seats': 10, 'open': 1, 'haeufig': 2}, 'Mittlerer Schützenpanzerwagen für eine ganze Gruppe. Bringt zehn Mann geschützt bis an den Feind.'),
 ('de_sdkfz25110', 'Sd.Kfz. 251/10', 'SPW 251/10', 'at', 41, 41, 76, 7, 5, 14, 8, 1, 6.5, 8.0, [K('3,7 cm PaK 36', 38, 14, .35, 4, 4, 510, .52, 8)], .35, {'seats': 0, 'open': 1, 'max': 3}, 'Wagen des Zugführers mit aufgesetzter 3,7-cm-Pak hinter flachem Schild.'),
 ('de_sdkfz250', 'Sd.Kfz. 250/1', 'SPW 250', 'trans', 41, 41, 46, 6, 2, 14, 8, 1, 7.2, 5.8, [MG()], .8, {'seats': 6, 'open': 1}, 'Leichter Schützenpanzerwagen für eine Halbgruppe oder einen MG- oder Mörsertrupp.'),
 ('de_sdkfz253', 'Sd.Kfz. 253', 'Sd.Kfz. 253', 'fuehr', 40, 41, 52, 6, 4, 14, 8, 6, 7.1, 5.7, [mit(MG(), sitz='dach')], 0, {'observer': 1, 'radio': 1, 'max': 2}, 'Geschlossener Beobachtungswagen der Sturmartillerie. Was er sieht, trifft die eigene Artillerie deutlich genauer.'),
 ('de_sdkfz2', 'Sd.Kfz. 2 Kettenkrad', 'Kettenkrad', 'trans', 41, 41, 20, 3, 1, 1, 1, 1, 7.4, 1.3, [KEIN], 0, {'seats': 2, 'hitch': .5, 'max': 2, 'radius': 0}, 'Kleine Zugmaschine mit Vorderrad und zwei Ketten, 1941 erst in kleiner Zahl. Zieht die 3,7-cm-Pak.'),
 ('de_sdkfz10', 'Sd.Kfz. 10 (1 t)', 'Sd.Kfz. 10', 'trans', 39, 41, 28, 4, 1, 1, 1, 1, 7.4, 4.9, [KEIN], 0, {'seats': 7, 'hitch': 1.0, 'haeufig': 1.5}, 'Leichter Zugkraftwagen, vor allem für die Pak. Offen, die Mannschaft sitzt ungeschützt.'),
 ('de_sdkfz11', 'Sd.Kfz. 11 (3 t)', 'Sd.Kfz. 11', 'trans', 39, 41, 34, 5, 1, 1, 1, 1, 6.9, 7.1, [KEIN], 0, {'seats': 8, 'hitch': 3.0}, 'Zugkraftwagen für die leichte Feldhaubitze motorisierter Verbände.'),
 ('de_sdkfz7', 'Sd.Kfz. 7 (8 t)', 'Sd.Kfz. 7', 'trans', 39, 41, 42, 6, 1, 1, 1, 1, 6.6, 9.7, [KEIN], 0, {'seats': 11, 'hitch': 8.0}, 'Mittlerer Zugkraftwagen, bekannt als Zugmittel der 8,8-cm-Flak. Zieht jedes Geschütz und nimmt zwölf Mann mit.'),
 ('de_sdkfz8', 'Sd.Kfz. 8 (12 t)', 'Sd.Kfz. 8', 'trans', 39, 41, 48, 7, 1, 1, 1, 1, 6.3, 12.2, [KEIN], 0, {'seats': 11, 'hitch': 12.0, 'haeufig': .4, 'max': 2}, 'Schwerer Zugkraftwagen für Haubitzen und Kanonen der Korpsartillerie.'),
 ('de_kubel', 'VW Typ 82 Kübelwagen', 'Kübel', 'trans', 40, 41, 15, 3, 1, 1, 1, 1, 8.8, .73, [KEIN], 0, {'seats': 3, 'hitch': 0, 'radius': 5}, 'Leichter Geländewagen, bei der Truppe ab 1940. Schnell, leise und völlig ungeschützt.'),
 ('pl_tk3', 'TK-3', 'TK-3', 'tank', 39, 39, 22, 6, 2, 8, 8, 4, 6.2, 2.4, [CKM()], 0, {'stealth': .6, 'haeufig': 1.3}, 'Vorläufer der TKS mit einfachem, kantigem Aufbau. Rund 280 Stück standen 1939 bereit.'),
 ('pl_7tpdw', '7TP dwuwieżowy', '7TP dw', 'tank', 39, 39, 55, 9, 3, 17, 13, 10, 5.1, 9.4, [mit(CKM('ckm wz. 30 (linker Turm)'), rof=15), mit(CKM('ckm wz. 30 (rechter Turm)'), rof=15, sitz='turm2')], .5, {'max': 2, 'haeufig': .3}, 'Frühe Serie des 7TP mit zwei MG-Türmen. 1939 nur noch in der Reserve, einige kämpften um Warschau.'),
 ('pl_vicka', 'Vickers E Typ A', 'Vickers A', 'tank', 39, 39, 48, 9, 3, 13, 13, 5, 4.7, 7.0, [mit(CKM('ckm wz. 25 (linker Turm)'), rof=15), mit(CKM('ckm wz. 25 (rechter Turm)'), rof=15, sitz='turm2')], .5, {'haeufig': .5}, 'Britischer Sechstonner mit zwei nebeneinanderliegenden MG-Türmen. Beide Vickers-Kompanien hatten zusammen 32 Wagen.'),
 ('pl_vickb', 'Vickers E Typ B', 'Vickers B', 'tank', 39, 39, 74, 9, 3, 13, 13, 5, 4.6, 8.0, [K('47 mm Vickers', 28, 11, .6, 4, 6, 430, .44, 11), CKM()], .32, {'haeufig': .6}, 'Vickers mit Einzelturm und kurzer 47-mm-Kanone, in der Kompanie die stärkeren Wagen.'),
 ('pl_ft', 'Renault FT', 'FT-17', 'tank', 39, 39, 32, 8, 2, 16, 16, 6, 2.0, 6.7, [SA18], .35, {'haeufig': .5}, 'Veteran von 1918, mit rund 8 km/h kaum schneller als ein Mann. Diente 1939 noch zur Sicherung und in Panzerzügen.'),
 ('pl_r35', 'Renault R35', 'R35', 'tank', 39, 39, 84, 11, 2, 43, 40, 14, 3.1, 10.6, [SA18, MG('Reibel-MG 7,5 mm')], .26, {'haeufig': .7}, 'Stark gepanzerter französischer Infanteriepanzer. Das 21. Bataillon erhielt 45 Stück, viele gelangten nach Rumänien.'),
 ('pl_hotchkiss', 'Hotchkiss H35', 'H35', 'tank', 39, 39, 84, 11, 2, 40, 34, 14, 4.0, 11.4, [SA18, MG('Reibel-MG 7,5 mm')], .26, {'max': 1, 'haeufig': .1}, 'Nur drei Wagen kamen zur Erprobung nach Polen. Etwas schneller als der R35.'),
 ('pl_wz29', 'Samochód pancerny wz. 29 Ursus', 'wz. 29', 'recon', 39, 39, 44, 7, 4, 9, 6, 4, 5.4, 4.8, [SA18, mit(CKM('ckm wz. 25 (Turmheck)'), sitz='heck', rof=20), mit(CKM('ckm wz. 25 (Wannenheck)'), sitz='wheck', rof=20)], .35, {'max': 3, 'haeufig': .5}, 'Schwerer Panzerwagen auf Ursus-Fahrgestell mit 37-mm-Kanone. Gut ein Dutzend Wagen kämpfte 1939 bei der Masowischen Kavalleriebrigade.'),
 ('pl_sokol', 'Patrol motocyklowy (Sokół 1000)', 'Sokół', 'recon', 39, 41, 32, 6, 0, 0, 0, 0, 7.4, .4, None, 0, {}, 'Motorradaufklärer auf Sokół 1000 mit Beiwagen, sitzen zum Gefecht ab.'),
 ('pl_c2p', 'C2P', 'C2P', 'trans', 39, 39, 24, 4, 1, 1, 1, 1, 6.4, 2.75, [KEIN], 0, {'seats': 3, 'hitch': 2.4}, 'Offene Kettenzugmaschine auf Basis der TKS, meist vor der 40-mm-Bofors.'),
 ('pl_c4p', 'C4P (wz. 34)', 'C4P', 'trans', 39, 39, 32, 5, 1, 1, 1, 1, 5.2, 3.9, [KEIN], 0, {'seats': 10, 'hitch': 2.0, 'haeufig': 1.5}, 'Halbkettenlastwagen auf Basis des Polski Fiat 621 für Artillerie und Mannschaften.'),
 ('pl_c7p', 'C7P', 'C7P', 'trans', 39, 39, 42, 7, 1, 1, 1, 1, 4.6, 8.5, [KEIN], 0, {'seats': 9, 'hitch': 8.0}, 'Schwere Kettenzugmaschine auf dem Fahrwerk des 7TP, für schwere Mörser und als Bergefahrzeug.'),
 ('pl_lazik', 'Polski Fiat 508 III/W Łazik', 'Łazik', 'trans', 39, 41, 15, 3, 1, 1, 1, 1, 8.0, .94, [KEIN], 0, {'seats': 3, 'hitch': 0, 'radius': 5}, 'Offener Geländewagen der polnischen Armee für Offiziere, Melder und Trupps.'),
 ('pl_fr_r35', 'Renault R35 (Frankreich)', 'R35', 'tank', 40, 40, 114, 11, 2, 43, 40, 14, 3.1, 10.6, [SA18, MG('Reibel-MG 7,5 mm')], .26, {'haeufig': 1.5}, 'Panzer der polnischen 10. Panzerkavalleriebrigade in Frankreich, Juni 1940.'),
 ('pl_fr_r40', 'Renault R40 (Frankreich)', 'R40', 'tank', 40, 40, 134, 11, 2, 43, 40, 14, 3.2, 12.5, [K('37 mm SA 38', 36, 12, .5), MG('Reibel-MG 7,5 mm')], .26, {}, 'Verbesserter R35 mit langer 37-mm-Kanone und geändertem Laufwerk hinter Schürzen.'),
 ('pl_uk_val', 'Valentine Mk II', 'Valentine', 'tank', 41, 41, 188, 13, 3, 60, 50, 15, 3.6, 16.0, [K('40 mm Zweipfünder', 46, 12, .2, 3.5, 3, 520, .52, 6), CKM('Besa-MG')], .35, {'haeufig': 2}, 'Infanteriepanzer des polnischen I. Korps in Schottland. Nur Ausbildung und Übungen, der Einsatz im Spiel ist erfunden.'),
 ('pl_uk_churchill', 'Churchill Mk II', 'Churchill', 'tank', 41, 41, 260, 18, 5, 100, 74, 17, 3.2, 38.5, [K('40 mm Zweipfünder', 46, 12, .2, 3.5, 3, 520, .52, 6), CKM('Besa-MG'), BUG('Besa-MG (Bug)')], .22, {'max': 2, 'haeufig': .4}, 'Schwerer Infanteriepanzer der polnischen 16. Panzerbrigade, Ende 1941 in Grossbritannien. Nur Ausbildung, der Einsatz im Spiel ist erfunden.'),
]
ZEIT = {'pl_wz34': (39, 39), 'pl_tks': (39, 39), 'pl_tks20': (39, 39), 'pl_7tp': (39, 39), 'pl_ulani': (39, 39), 'pl_ur': (39, 39)}
TONNEN = {'de_pz1': 5.8, 'de_pz2': 8.9, 'de_pz38t': 9.7, 'de_pz4': 18.5, 'pl_tks': 2.7, 'pl_tks20': 2.8, 'pl_7tp': 9.9, 'de_sdkfz222': 4.8, 'pl_wz34': 2.4, 'de_pak36': .45, 'pl_bofors': .43, 'pl_75': 1.14, 'pl_100': 1.42, 'de_lefh18': 1.99, 'de_lkw': 3.6, 'pl_lkw': 3.6}
HAEUFIG = {'de_pz1': 1.0, 'de_pz2': 1.5, 'de_pz4': 1.0, 'pl_tks': 2, 'pl_tks20': .4, 'pl_7tp': 1.6, 'pl_wz34': 1.2, 'pl_ur': .5}
MAX = {'pl_tks20': 3}
def rohre(u):
    """Sitz und Mündung jeder Waffe: Drehpunkt (cx, cy) in der Wanne, Mündung (mx, my, mz) davor"""
    if not os.path.exists(os.path.join(G, 'modelle', u['id'] + '.mdl')) or u['look']['kind'] == 'moto': return
    j, _ = mdl(u['id']); t = j.get('turret', [0, 0, 0]); g = j.get('gun', [0, 0, 0]); m = j.get('muzzle', [0, 0, 0]); hat = any(p['p'] == 2 for p in j['parts']) and 'turret' in j; mg = j.get('mgs', [])
    def spitze(q): return [q['o'][0] + math.cos(q['y']) * q['L'], q['o'][1] + math.sin(q['y']) * q['L'], q['o'][2]]
    for i, w in enumerate(u['weapons']):
        for k in ('cx', 'cy', 'mx', 'my', 'mz'): w.pop(k, None)
        if w['name'] == 'keine': continue
        n = w['name']; ismg = any(s in n for s in ('MG', 'ckm')); sitz = w.get('sitz') or ('koax' if i and ismg else 'haupt'); w['sitz'] = sitz; c = [t[0], t[1]] if hat else [0, 0]; off = [g[0], g[1], t[2] + g[2]] if hat else g
        if sitz in ('bug', 'wheck'):
            q = [q for q in mg if q['p'] == 1 and not q.get('d') and (abs(q['y']) > 1) == (sitz == 'wheck')]; assert q, (u['id'], n); p = spitze(q[0]); c = q[0]['o'][:2]; p = [q[0]['L'], 0, q[0]['o'][2]]
        elif sitz in ('dach', 'turmdach'):  # Luken-MG: Drehpunkt in der Wanne, Mündung davor
            q = [q for q in mg if q.get('d') and q['p'] == (1 if sitz == 'dach' else 2)]; assert q, (u['id'], n); o = q[0]['o']; h = t if sitz == 'turmdach' else [0, 0, 0]; c = [h[0] + o[0], h[1] + o[1]]; p = [q[0]['L'], 0, h[2] + o[2]]
        elif sitz == 'heck': q = [q for q in mg if q['p'] == 2 and abs(q['y']) > 1]; assert q, (u['id'], n); p = spitze(q[0]); p[2] += t[2]
        elif sitz in ('turm2', 'erker'):
            t2, g2 = j['turret2'], j['gun2']; c = t2[:2]; q6 = [q for q in mg if q['p'] == 6]; m2 = spitze(q6[0]) if ismg and q6 else j.get('muzzle2', m); p = [g2[0] + m2[0], g2[1] + m2[1], t2[2] + g2[2] + m2[2]]
        else:
            q = [q for q in mg if q['p'] == 3] if ismg else []
            if sitz == 'koax' and not q and (z := [q for q in mg if q['p'] == 2 and not q.get('d') and abs(q['y']) < 1]): r = spitze(z[0]); w.update(cx=c[0], cy=c[1], mx=round(r[0], 3), my=round(r[1], 3), mz=round(t[2] + r[2], 3)); continue
            r = spitze(q[0]) if q else m; p = [off[0] + r[0], off[1] + r[1], off[2] + r[2]]
            if ismg and not q and sitz == 'koax': print('  kein eigenes Rohr:', u['id'], n)
        w.update(cx=round(c[0], 3), cy=round(c[1], 3), mx=round(p[0], 3), my=round(p[1], 3), mz=round(p[2], 3))
def main():
    d = json.load(open(F)); neu = {t[0] for t in T}; U = [u for u in d['units'] if u['id'] not in neu and 'land' not in u]  # die Länder kommen am Schluss mit armeen.py wieder dazu
    for u in [u for u in U if 'land' not in u]:
        for k in ('von', 'bis', 'tons', 'box', 'haeufig', 'max'): u.pop(k, None)
        if u['id'] in ZEIT: u['von'], u['bis'] = (1900 + z for z in ZEIT[u['id']])
        for q, k in ((TONNEN, 'tons'), (HAEUFIG, 'haeufig'), (MAX, 'max')):
            if u['id'] in q: u[k] = q[u['id']]
        if os.path.exists(os.path.join(G, 'modelle', u['id'] + '.mdl')) and u['look']['kind'] in ('tank', 'tankette', 'car'): u['box'] = kasten(u['id'])[1]
    sok = [u for u in U if u['id'] == 'de_krad'][0]
    for id, name, kurz, cat, von, bis, preis, zust, mann, av, ase, ao, v, t, w, tr, x, text in T:
        x = dict(x); rad = id in ('de_sdkfz221', 'de_sdkfz223', 'de_sdkfz231', 'de_sdkfz232', 'pl_wz29', 'de_kubel', 'pl_lazik', 'pl_sokol'); n = {'id': id, 'nation': 'DE' if id[:2] == 'de' else 'PL', 'epoch': 'WW2', 'name': name, 'short': kurz, 'category': cat, 'fn': {'tank': 'UCA---', 'at': 'UCAA--', 'recon': 'UCR---', 'fuehr': 'UCA---', 'trans': 'UUS---'}[cat], 'echelon': '-A', 'cost': preis, 'strength': zust, 'armor': {'front': av, 'side': ase, 'top': ao}, 'mobility': 'wheel' if rad else 'track', 'speed': v, 'vision': {'recon': 540, 'fuehr': 480, 'trans': 320}.get(cat, 372), 'stealth': x.pop('stealth', {'recon': .75, 'trans': .8}.get(cat, .85)), 'setup': 0, 'weapons': w, 'look': {}, 'note': text, 'crew': mann, 'neu': True, 'von': 1900 + von, 'bis': 1900 + bis, 'tons': t}
        if id == 'pl_sokol':
            n.update({k: json.loads(json.dumps(sok[k])) for k in ('look', 'echelon')}); n['weapons'] = [{'name': 'Kbk wz. 29', 'range': 240, 'rof': 14, 'acc': .33, 'he': .3, 'ap': 0, 'dmg': 0, 'supp': 4, 'squad': True}, {'name': 'rkm wz. 28', 'range': 360, 'rof': 22, 'acc': .3, 'he': .22, 'ap': 8, 'dmg': 1, 'supp': 6}]; n['stealth'] = .65; n['vision'] = 480; n.pop('crew'); d['drive'][id] = dict(d['drive']['de_krad'])
        else:
            l, b = kasten(id); n['look'] = dict(kind='tank' if cat in ('tank', 'fuehr') or cat == 'at' else 'car' if cat == 'recon' else 'spw' if id.startswith('de_sdkfz25') else 'zug', **l); n['box'] = b
            sp = t < 1.5; d['drive'][id] = {'acc': x.pop('acc', round(max(.42, .85 - t * .015), 2) if not rad else (1.0 if sp else .85)), 'brake': 2.2 if rad else 1.6, 'pivot': 0 if rad else round(max(.22, .62 - t * .013), 2), 'radius': x.pop('radius', 7) if rad else (x.pop('radius', 0) and 0), 'turret': tr, 'sway': round(max(.6, 1.3 - t * .03), 2)}
        x.pop('radius', None); n.update(x); U.append(n)
    p38 = [u for u in U if u['id'] == 'de_pz38t'][0]; p38['weapons'] = [w for w in p38['weapons'] if not w.get('neu')] + [BUG('MG 37(t) (Bug)')]
    for u in U:
        u['weapons'] = [dict(w) for w in u['weapons']]
        if 'land' not in u: rohre(u)
    d['units'] = U
    kopf = '{"units":[\n' + ',\n'.join(json.dumps(u, ensure_ascii=False) for u in U) + '\n],\n"drive":{\n' + ',\n'.join(json.dumps(k) + ':' + json.dumps(v) for k, v in d['drive'].items()) + '\n}}\n'
    open(F, 'w').write(kopf); print(len(U), 'Einheiten')
    for u in U:
        if 'box' in u: print(u['id'], u['look'].get('len'), u['look'].get('wid'), u['box'])
if __name__ == '__main__': main()
