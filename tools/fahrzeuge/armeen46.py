"""Kriegsjahr 1942: wer ausscheidet, wer bleibt, was neu dazukommt. Letzter Schritt nach armeen44.py; beliebig oft wiederholbar"""
import json
import armeen as A
from truppen import W, gew, lmg, mp, pak, steil, gun, sch, pzb
from daten import MG, K, BUG, KEIN, mit
from armeen44 import K76, K37, K45, DT, BR, M50, DM, HECK
F = A.F
# 1942 nicht mehr so im Einsatz: ausgemustert, nur noch bei Ausbildung und Sicherung oder durch Nachfolger ersetzt
RAUS = {'de_pz1', 'de_bef1', 'de_pz2', 'de_pz35t', 'de_pz38t', 'de_pz3e', 'de_pz3f', 'de_pz3gh', 'de_pz4', 'de_stug3b', 'de_pzj1', 'de_sdkfz221', 'de_pak_t',
        'fr_b1', 'fr_r40', 'fr_h35', 'uk_light', 'uk_a9', 'uk_churchill', 'pl_uk_churchill', 'it_l3', 'it_l3s', 'it_l3f', 'it_f3000', 'it_m11', 'it_ab40',
        'su_t26', 'su_t26s', 'su_ot133', 'su_bt5', 'su_bt7', 'su_t28', 'su_t34a', 'su_kw2', 'su_t38', 'su_ba20', 'su_57', 'su_zis30', 'su_volk',
        'us_garde', 'us_kav', 'us_m1cc', 'us_m2a2', 'us_m2a4', 'us_m2med'}
K5L = K('5 cm KwK 39 L/60', 71, 11, .95, 5, 7, 570, .52, 14); K75L = K('7,5 cm KwK 40 L/43', 98, 9.5, 2, 7, 10, 660, .52, 28); STL = dict(K75L, name='7,5 cm StuK 40 L/43', acc=.55); P36 = dict(K('7,62 cm Pak 36(r)', 98, 10.5, 2, 7, 10, 660, .54, 27), art='Gun'); KW36 = K('8,8 cm KwK 36 L/56', 112, 8, 3, 9, 14, 760, .60, 34)
P6 = lambda n='57 mm Sechspfünder': K(n, 80, 12, .35, 5, 4, 580, .54, 9); M75 = lambda n='75 mm M3': K(n, 70, 9, 2.1, 7, 10, 580, .48, 28); M75E = dict(K('75 mm M2 (Erker)', 60, 8, 2.1, 7, 10, 560, .46, 28), sitz='erker', neu=True)
BE = lambda n='Besa-MG': MG(n)
# Preise ab 0.48: die Neuzugänge von 1942 rund 13 Prozent billiger, Semoventen und Autocannoni deutlich; ältere Gegenstücke ziehen etwas nach
PREIS = dict(de_pgren=34, de_pak40=102, de_marder3=120, de_pz3l=142, de_pz4f2=182, de_stug3f=154, de_tiger=376, su_zis3=80, su_t34m42=196, su_kw1s=242, su_t70=80, su_val=148, su_stuart=104, su_lee=172, us_bazooka=22, us_sherman=198, us_priest=148, uk_6pfd=76, pl_uk_6pfd=76, fr_6pfd=78, uk_grant=176, uk_crusader3=142, pl_uk_crusader=142, uk_churchill3=242, uk_sherman=202, uk_stuart=108, uk_priest=150, fr_crusader=118, fr_carrier=34,
             it_semo=116, it_semo47=58, it_semo90=190, it_ac65=56, it_ac90=172, it_90=164, su_t34=212, su_kw1=280, us_lee=186)
T = [
 ('de_pgren', 'Panzergrenadiergruppe', 'Panzergren.', 'inf', 42, 42, 36, 10, 'de_schuetzen', 'inf', [gew('Kar98k', 15), dict(lmg('MG 42', 'MG42', 34, 9), mag=50), mp('MP 40', 'MP40', 2)], '', dict(gren=4, ladungen=3, haeufig=.9), 'Ab Juli 1942 heissen die motorisierten Schützen der Panzerdivisionen so. Mit dem neuen MG 42, das doppelt so schnell schiesst wie das MG 34.'),
 ('de_pak40', '7,5 cm PaK 40', 'PaK 40', 'at', 42, 42, 118, 6, 'de_pak36', 'atgun', [pak('7,5 cm PaK 40', 108, 720, 12, 2.0, 7, 10, .6, 26)], 'de_art', dict(modell='de_pak40', tons=1.43, setup=15, stealth=.52, drive=dict(shift=.16, push=.5, towSpeed=6, limber=18, v0=792), haeufig=1.1), 'Antwort auf T-34 und KW: durchschlägt beide auf übliche Entfernung. Schwer, im Schlamm kaum von Hand zu bewegen.'),
 ('su_zis3', '76-mm-Divisionskanone SiS-3', '76 mm SiS-3', 'at', 42, 42, 92, 6, 'pl_bofors', 'atgun', [pak('76 mm SiS-3', 70, 640, 14, 2.1, 7, 10, .57, 27)], 'su_art', dict(modell='su_zis3', tons=1.12, setup=11, stealth=.5, drive=dict(v0=680, push=.75, shift=.22, towSpeed=6), haeufig=1.3), 'Rohr der F-22 USW auf der Lafette der 57-mm-Pak. Feldkanone und Panzerabwehr in einem; hier im direkten Schuss.'),
 ('us_bazooka', 'Rocket Launcher M1 «Bazooka»', 'Bazooka', 'at', 42, 42, 24, 2, 'pl_ur', 'atrifle', [dict(pzb('Bazooka M1', 'Bazooka', 78, 115), hohl=True, dmg=5, he=1.1, rof=5, acc=.42, supp=12, aoe=5)], 'us', dict(haeufig=.8), 'Erste Raketenbüchse der Welt, ab November 1942 in Tunesien. Durchschlägt mit Hohlladung fast alles, aber nur bis rund 100 Meter und sehr ungenau.'),
 ('uk_6pfd', 'Ordnance QF 6-pounder', '6-Pfünder', 'at', 42, 42, 86, 6, 'pl_bofors', 'atgun', [pak('57 mm Sechspfünder', 84, 620, 13, .35, 5, 4, .58, 9)], 'pl_uk', dict(modell='uk_6pfd', tons=1.14, setup=11, stealth=.46, drive=dict(v0=853, push=.75, shift=.22, towSpeed=6), haeufig=1.4), 'Ab Mai 1942 bei Gazala, im Herbst bei El Alamein die wichtigste britische Pak. Bis 1943 gab es nur Vollgeschosse, darum schwach gegen Infanterie.'),
 ('pl_uk_6pfd', '57 mm armata 6-pdr', '6-Pfünder', 'at', 42, 42, 86, 6, 'pl_bofors', 'atgun', [pak('57 mm Sechspfünder', 84, 620, 13, .35, 5, 4, .58, 9)], '', dict(modell='uk_6pfd', tons=1.14, setup=11, stealth=.46, drive=dict(v0=853, push=.75, shift=.22, towSpeed=6), haeufig=1.1), 'Britische Pak bei den polnischen Verbänden. Nur Ausbildung, der Einsatz im Spiel ist erfunden.'),
 ('fr_6pfd', 'Canon de 57 mm (6-pdr)', '6-Pfünder', 'at', 42, 42, 88, 6, 'pl_bofors', 'atgun', [pak('57 mm Sechspfünder', 84, 620, 13, .35, 5, 4, .58, 9)], 'pl_fr', dict(modell='uk_6pfd', tons=1.14, setup=11, stealth=.46, drive=dict(v0=853, push=.75, shift=.22, towSpeed=6), haeufig=.7), 'Britische Lieferung an die Freien Franzosen gegen Ende 1942.'),
]
V = [
 ('de_pz3l', 'Panzer III Ausf. L', 'Pz III L', 'tank', 42, 42, 158, 13, 5, 70, 30, 16, 5.8, 22.7, [K5L, MG(), BUG()], .27, dict(haeufig=1.4), 'Mit der langen 5-cm-Kanone L/60 und 20 mm Vorpanzer an Blende und Fahrerfront. 1942 das häufigste Kampfpanzermodell der Wehrmacht, gegen T-34 von vorn aber nur nah wirksam.'),
 ('de_pz4f2', 'Panzer IV Ausf. F2', 'Pz IV F2', 'tank', 42, 42, 208, 14, 5, 50, 30, 11, 5.2, 23.6, [K75L, MG(), BUG()], .245, dict(haeufig=1.1), 'Die lange 7,5-cm-Kanone machte den Panzer IV ab Frühjahr 1942 dem T-34 und dem Grant überlegen. Die Panzerung blieb bei 50 mm.'),
 ('de_stug3f', 'StuG III Ausf. F', 'StuG III F', 'tank', 42, 42, 178, 12, 4, 78, 30, 11, 5.2, 21.8, [STL], 0, dict(stealth=.72, acc=.55, haeufig=1.1), 'Sturmgeschütz mit langem Rohr, vom Begleiter der Infanterie zum Panzerjäger geworden. Niedrig, vorn auf 80 mm verstärkt, ohne Drehturm und ohne MG.'),
 ('de_marder3', 'Marder III (Sd.Kfz. 139)', 'Marder III', 'at', 42, 42, 138, 8, 4, 30, 15, 1, 6.4, 10.7, [P36, mit(BUG('MG 37(t) (Bug)'), rof=18)], 0, dict(stealth=.95, open=1, haeufig=1.0), 'Erbeutete sowjetische 7,62-cm-Feldkanone, umgebaut zur Pak, auf dem Fahrgestell des 38(t). Durchschlägt jeden Gegner von 1942, ist aber hoch, offen und dünn gepanzert.'),
 ('de_tiger', 'Tiger Ausf. E', 'Tiger', 'tank', 42, 42, 430, 24, 5, 104, 80, 26, 4.6, 57.0, [KW36, MG(), BUG()], .105, dict(haeufig=.22), 'Ab Ende August 1942 bei Leningrad, im Dezember in Tunesien. 57 Tonnen, 100 mm Stirnpanzer und die 8,8: im direkten Duell kaum zu schlagen, dafür selten, teuer und langsam im Schwenken.'),
 ('su_t34m42', 'T-34 (1942)', 'T-34/42', 'tank', 42, 42, 224, 15, 4, 76, 54, 20, 6.7, 28.5, [K76('76 mm F-34', 70, 7.5, .46), DT(), BUG('DT-MG (Bug)')], .32, dict(haeufig=1.7), 'Sechseckiger Gussturm mit zwei Luken, einfacher und billiger zu fertigen. 1942 bauten die Werke über zwölftausend T-34.'),
 ('su_kw1s', 'KW-1S', 'KW-1S', 'tank', 42, 42, 276, 18, 5, 84, 64, 30, 4.6, 42.5, [K76('76 mm SiS-5', 70, 7.5, .46), DT(), BUG('DT-MG (Bug)'), HECK('DT-MG (Turmheck)')], .26, dict(haeufig=.6), 'Um fünf Tonnen erleichterter KW mit kleinem Turm und Kommandantenkuppel, ab August 1942. Schneller und zuverlässiger, dafür dünner gepanzert.'),
 ('su_t70', 'T-70', 'T-70', 'tank', 42, 42, 92, 9, 2, 50, 17, 10, 6.0, 9.2, [dict(K45, name='45 mm 20-K'), DT()], .42, dict(stealth=.7, haeufig=1.4), 'Leichter Panzer mit zwei Lastwagenmotoren und zwei Mann. Der Kommandant lädt, richtet und führt allein. Nach dem T-34 der meistgebaute sowjetische Panzer.'),
 ('su_val', 'Valentine (Leih-Pacht)', 'Valentine', 'tank', 42, 42, 168, 13, 3, 60, 50, 15, 3.6, 16.0, [dict(K('40 mm Zweipfünder', 46, 12, .2, 3.5, 3, 520, .52, 6)), BE()], .35, dict(haeufig=.5), 'Über Murmansk und Persien geliefert. Wegen des zuverlässigen Dieselmotors geschätzt, wegen der schwachen Kanone weniger.'),
 ('su_stuart', 'M3L Stuart (Leih-Pacht)', 'M3L', 'tank', 42, 42, 118, 11, 4, 42, 25, 13, 6.8, 12.7, [K37, BR(), BUG('Browning-MG (Bug)', 28)], .40, dict(haeufig=.45), 'Amerikanischer leichter Panzer, 1942 vor allem im Kaukasus und am Don.'),
 ('su_lee', 'M3S Lee (Leih-Pacht)', 'M3S', 'tank', 42, 42, 196, 16, 7, 60, 38, 13, 5.2, 27.9, [K37, M75E, BR(), BUG('Browning-MG (Bugzwilling)', 26)], .32, dict(haeufig=.4), 'Rund 1400 Stück kamen über See. Die Besatzungen nannten ihn wegen Höhe und sieben Mann «Grab für sieben Brüder».'),
 ('us_sherman', 'Medium Tank M4A1 Sherman', 'M4A1 Sherman', 'tank', 42, 42, 228, 15, 5, 73, 40, 16, 5.8, 30.3, [M75(), BR(), BUG('Browning-MG (Bug)', 28), mit(M50('Browning-MG .50 (Turmdach)'), sitz='turmdach', neu=True, rof=18)], .42, dict(haeufig=1.7), 'Gegossene Wanne, Drehturm mit elektrisch-hydraulischem Antrieb, zuverlässige Technik. Ab Oktober 1942 im Kampf, der Standardpanzer der Westalliierten.'),
 ('us_priest', 'M7 105 mm HMC «Priest»', 'M7 Priest', 'art', 42, 42, 168, 9, 7, 25, 13, 1, 5.6, 23.0, [steil('105 mm M2A1 (M7)', 2350, 180, 8, 3.3, 27, 50, 40, 25, 5, 'Howitzer'), mit(M50('Browning-MG .50 (Kanzel)'), sitz='dach', neu=True, rof=18)], .10, dict(open=1, setup=6, stealth=.95, haeufig=.7), 'Haubitze auf dem Fahrgestell des M3, die runde MG-Kanzel erinnerte die Briten an eine Predigerkanzel. Ab Oktober 1942 bei El Alamein.'),
 ('uk_grant', 'Grant Mk I', 'Grant', 'tank', 42, 42, 202, 16, 6, 60, 38, 13, 5.2, 28.1, [K37, M75E, BR()], .32, dict(haeufig=1.2), 'Der M3 mit britischem Turm. Bei Gazala im Mai 1942 erstmals ein Panzer der 8. Armee, der auf Entfernung Sprenggranaten schiessen konnte.'),
 ('uk_crusader3', 'Crusader Mk III', 'Crusader III', 'tank', 42, 42, 162, 12, 3, 50, 28, 7, 6.6, 20.1, [P6(), BE()], .42, dict(haeufig=1.1), 'Mit dem Sechspfünder endlich genug Durchschlag. Der Turm bot nur noch zwei Mann Platz, das Bugtürmchen entfiel.'),
 ('uk_churchill3', 'Churchill Mk III', 'Churchill III', 'tank', 42, 42, 276, 18, 5, 102, 76, 19, 3.2, 39.6, [P6(), BE(), BUG('Besa-MG (Bug)')], .22, dict(haeufig=.4), 'Schwerer Infanteriepanzer mit geschweisstem Turm und Sechspfünder. 1942 bei Dieppe und mit sechs Stück bei El Alamein.'),
 ('uk_sherman', 'Sherman Mk II', 'Sherman II', 'tank', 42, 42, 234, 15, 5, 73, 40, 16, 5.8, 30.3, [M75(), BR(), BUG('Browning-MG (Bug)', 28)], .42, dict(haeufig=1.0), 'Rund 270 Stück standen bei El Alamein bereit. Die Briten nannten den M4A1 «Sherman II».'),
 ('uk_stuart', 'Stuart Mk I «Honey»', 'Honey', 'tank', 42, 42, 124, 11, 4, 42, 25, 13, 6.8, 12.7, [K37, BR(), BUG('Browning-MG (Bug)', 28)], .40, dict(haeufig=.9), 'Amerikanischer M3 bei der 8. Armee, wegen seiner Zuverlässigkeit «Honey» genannt. 1942 zunehmend als Aufklärer verwendet.'),
 ('uk_priest', '105 mm SP «Priest»', 'Priest', 'art', 42, 42, 172, 9, 7, 25, 13, 1, 5.6, 23.0, [steil('105 mm M2A1 (M7)', 2350, 180, 8, 3.3, 27, 50, 40, 25, 5, 'Howitzer'), mit(M50('Browning-MG .50 (Kanzel)'), sitz='dach', neu=True, rof=18)], .10, dict(open=1, setup=6, stealth=.95, haeufig=.35), 'Neunzig Stück kamen rechtzeitig zur Schlacht von El Alamein.'),
 ('pl_uk_crusader', 'Crusader Mk III', 'Crusader III', 'tank', 42, 42, 162, 12, 3, 50, 28, 7, 6.6, 20.1, [P6(), BE()], .42, dict(modell='uk_crusader3', haeufig=1.2), 'Kreuzerpanzer der polnischen 1. Panzerdivision in Schottland, aufgestellt 1942. Nur Ausbildung, der Einsatz im Spiel ist erfunden.'),
 ('fr_crusader', 'Crusader (Freie Franzosen)', 'Crusader', 'tank', 42, 42, 136, 12, 5, 40, 28, 7, 6.6, 19.0, [dict(K('40 mm Zweipfünder', 46, 12, .2, 3.5, 3, 520, .52, 6)), BE(), BUG('Besa-MG (Bugturm)')], .42, dict(modell='uk_crusader', haeufig=1.3), 'Die 1re compagnie de chars der Freien Franzosen fuhr 1942 in der Wüste britische Crusader.'),
 ('fr_carrier', 'Bren Carrier (Freie Franzosen)', 'Bren Carrier', 'trans', 42, 42, 38, 5, 2, 10, 7, 1, 6.6, 3.8, [MG('Bren')], .8, dict(modell='uk_carrier', seats=5, hitch=1.3, open=1, haeufig=1.3), 'Bei Bir Hakeim brachten Carrier Munition und Wasser in die Stellungen und fuhren Vorstösse.'),
 ('it_semo47', 'Semovente da 47/32', '47/32', 'at', 42, 42, 78, 8, 3, 30, 15, 1, 5.6, 6.5, [dict(K('47/32 Mod. 35', 43, 13, .75, 4, 6, 540, .52, 11), art='Gun')], 0, dict(stealth=.68, open=1, haeufig=1.3), 'Kleine Selbstfahrlafette auf dem Fahrgestell des L6, oben offen. Ab 1942 am Don und in Tunesien; gegen T-34 und Sherman nur aus der Flanke brauchbar.'),
 ('it_semo90', 'Semovente da 90/53', '90/53 Sem.', 'at', 42, 42, 262, 9, 4, 30, 25, 1, 5.0, 17.0, [dict(K('90/53 Mod. 39', 112, 10, 3.1, 9, 14, 750, .57, 34), art='Gun')], .16, dict(stealth=1.0, open=1, setup=6, haeufig=.3), 'Die schwere Flak am Heck eines verlängerten M41. Nur dreissig Stück, gedacht für die Ostfront, 1943 auf Sizilien verbraucht. Der Schild deckt die Bedienung nur vorn.'),
]
FAM = {'Panzerabwehrkanonen': ['de_pak40', 'uk_6pfd', 'pl_uk_6pfd', 'fr_6pfd'], 'Divisionskanonen': ['su_zis3'], 'Panzerbüchsen': ['us_bazooka'], 'Schützen': ['de_pgren'], 'Panzer III': ['de_pz3l'], 'Selbstfahrlafetten': ['de_marder3', 'it_semo47', 'it_semo90'], 'T-34': ['su_t34m42'], 'KW und T-28': ['su_kw1s'], 'Leichte Panzer': ['su_t70', 'uk_stuart'], 'Leih-Pacht': ['su_val', 'su_stuart', 'su_lee'],
 'Mittlere und schwere Panzer': ['us_sherman', 'uk_grant', 'uk_sherman'], 'Kreuzerpanzer': ['uk_crusader3', 'pl_uk_crusader', 'fr_crusader'], 'Infanteriepanzer': ['uk_churchill3'], 'Schützenpanzer': ['fr_carrier'], 'Selbstfahrartillerie': ['us_priest', 'uk_priest']}
GG = {
 'de_pak40': gun(.48, .16, .92, 0, 'split', 3.1, 1.25, .13, .15, sch(.98, .30, 1.14, None, .14), .46, .24, .94, -.75, 3.55, .15, .075, [-.75, 1.25, .10], brake=.095, doppel=True),
 'su_zis3': gun(.46, .17, .86, 0, 'split', 3.0, 1.15, .12, .15, sch(.86, .30, 1.14, None, .13), .42, .20, .88, -.80, 3.40, .14, .076, [-.80, 1.25, .095], brake=.095),
 'uk_6pfd': gun(.43, .16, .80, 0, 'split', 2.8, 1.15, .11, .13, sch(.90, .28, .98), .40, .20, .76, -.65, 2.75, .125, .057, [-.65, 1.15, .085])}
def main():
    d = json.load(open(F)); neu = {t[0] for t in T} | {t[0] for t in V}
    for u in d['units']:
        i = u['id']
        if i in neu: continue
        if i in RAUS: u['bis'] = 1941; u.setdefault('von', 1939)
        elif u.get('bis') == 1941: u['bis'] = 1942
    open(F, 'w').write(json.dumps(d, ensure_ascii=False)); fam = {i: f for f, l in FAM.items() for i in l}
    A.SEITE.update(SU='PL', US='PL', DE='DE', PL='PL'); A.T, A.V, A.FAM, A.RAD, A.GG = T, V, {}, set(), GG; A.main()
    d = json.load(open(F)); V0 = {'de_pz3l': 823, 'de_pz4f2': 740, 'de_stug3f': 740, 'de_marder3': 740, 'de_tiger': 773, 'su_t34m42': 655, 'su_kw1s': 655, 'su_t70': 760, 'us_sherman': 619, 'uk_sherman': 619, 'uk_crusader3': 846, 'pl_uk_crusader': 846, 'uk_churchill3': 846, 'us_priest': 472, 'uk_priest': 472, 'it_semo47': 630, 'it_semo90': 850}
    for i, v in V0.items(): d['drive'][i]['v0'] = v
    for u in d['units']:
        if u['id'] in fam: u['familie'] = fam[u['id']]
        if u['id'] == 'fr_carrier': u['look']['kind'] = 'spw'
        if u['id'].endswith('_priest'): u.update(deck=0, uniform=u['id'][:2]); d['drive'][u['id']]['turret'] = 0
    for u in d['units']: u['cost'] = PREIS.get(u['id'], u['cost'])
    open(F, 'w').write('{"units":[\n' + ',\n'.join(json.dumps(u, ensure_ascii=False) for u in d['units']) + '\n],\n"drive":{\n' + ',\n'.join(json.dumps(k) + ':' + json.dumps(w) for k, w in d['drive'].items()) + '\n}}\n')
    for l in ('DE', 'PL', 'FR', 'UK', 'IT', 'SU', 'US'): print(l, [sum(1 for u in d['units'] if u.get('land', u['nation']) == l and u.get('von', 1939) <= y <= u.get('bis', 1942) and u['category'] != 'log') for y in range(1939, 1943)])
if __name__ == '__main__': main()
