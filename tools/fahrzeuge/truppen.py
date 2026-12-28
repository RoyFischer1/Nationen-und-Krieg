"""Infanterie, Unterstützungswaffen und Geschütze je Zeitraum (nach daten.py ausführen): ergänzt units1939.json und vehiclegeo.json.
Preise der 3D-Fassung stehen in «preis»; «cost» bleibt für den 2D-Vergleich unverändert."""
import json, os
from daten import F, G
GEO = os.path.join(G, 'vehiclegeo.json')
def W(name, rng, rof, acc, he, ap=0, dmg=0, supp=4, **k): return dict(name=name, range=rng, rof=rof, acc=acc, he=he, ap=ap, dmg=dmg, supp=supp, **k)
def gew(n, rof=14, rng=270, **k): return W(n, rng, rof, .35, .3, squad=True, **k)
def lmg(n, bild, rof=22, supp=6, **k): return W(n, 360, rof, .3, .22, 8, 1, supp, bild=bild, art='Mg', **k)
def mp(n, bild, zahl=0, rof=14): return W(n, 120, 80 if not zahl else rof, .4, .3, supp=5, bild=bild, art='Smg', **({'zahl': zahl} if zahl else {'squad': True}))
def smg(n, rof=30): return W(n, 540, rof, .33, .28, 8, 1, 9, art='HeavyMg')
def zf(n, bild): return W(n, 450, 6, .8, .9, supp=14, bild=bild, art='Rifle', mrad=1.15)
def pzb(n, bild, ap, rng=240): return W(n, rng, 8, .5, .1, ap, 2, 3, bild=bild, art='AtRifle')
def pak(n, ap, rng=540, rof=13, he=.35, dmg=5, aoe=4, acc=.55, supp=9): return W(n, rng, rof, acc, he, ap, dmg, supp, aoe=aoe, art='Gun')
def auto(n, ap, rng=480, he=.5, rof=24): return W(n, rng, rof, .4, he, ap, 2.5, 9, aoe=4, art='Auto')
def steil(n, rng, mn, rof, he, aoe, supp, ammo, ap=12, dmg=2, art='Mortar'): return W(n, rng, rof, 1, he, ap, dmg, supp, aoe=aoe, minRange=mn, indirect=True, ammo=ammo, art=art)
FMW = W('Flammenwerfer 35', 27, 10, .8, 2.2, 6, 2, 35)
# id, Name, kurz, Gattung, von, bis, Preis, Mann, look, Waffen, Zusätze, Text
T = [
 ('de_sturm', 'Stosstrupp', 'Stosstrupp', 'inf', 39, 41, 34, 8, 'inf', [mp('MP 40', 'MP40'), lmg('MG 34', 'MG34', 30, 7)], dict(uniform='de_sturm', gren=5, ladungen=3, stealth=.5, haeufig=.7), 'Ausgesuchte Männer mit Maschinenpistolen, vielen Handgranaten und geballten Ladungen. Auf kurze Entfernung überlegen, über 120 m fast wirkungslos.'),
 ('de_geb', 'Gebirgsjägergruppe', 'Gebirgsjäger', 'inf', 39, 41, 27, 10, 'inf', [gew('Kar98k', 16), lmg('MG 34', 'MG34', 30, 7)], dict(uniform='de_geb', gren=3, ladungen=2, stealth=.5, speed=2.2, haeufig=.5), 'Leicht ausgerüstet und geländegängig, mit Bergmütze und Rucksack. 1939 kämpfte die 1. Gebirgsdivision vor Lemberg.'),
 ('de_fallsch', 'Fallschirmjägergruppe', 'Fallschirmjäger', 'inf', 40, 41, 40, 10, 'inf', [gew('Kar98k', 18), lmg('MG 34', 'MG34', 30, 7, zahl=2), mp('MP 40', 'MP40', 2)], dict(uniform='de_fs', gren=4, ladungen=3, stealth=.5, max=4, haeufig=.4), 'Freiwillige der Luftwaffe mit zwei MG und Maschinenpistolen je Gruppe. Teuer und selten.'),
 ('de_lmg', 'Leichter MG-Trupp', 'MG-Trupp', 'inf', 39, 41, 13, 4, 'inf', [gew('Kar98k', 5), lmg('MG 34', 'MG34', 30, 7)], dict(gren=2, ladungen=1, stealth=.45, haeufig=.6), 'Vier Mann mit einem MG 34 auf dem Zweibein. Billig, beweglich, schnell in Stellung.'),
 ('de_scharf', 'Scharfschützentrupp', 'Scharfschütze', 'recon', 39, 41, 20, 2, 'inf', [zf('Kar98k mit Zielfernrohr', 'Kar98kZF'), gew('Kar98k', 2)], dict(uniform='de_scharf', gren=1, vision=520, stealth=.28, max=2, haeufig=.4), 'Schütze und Beobachter mit Tarnumhang. Trifft Einzelne auf grosse Entfernung und sieht weit, kämpft aber nicht lange.'),
 ('de_zug', 'Zugtrupp', 'Zugtrupp', 'fuehr', 39, 41, 20, 5, 'inf', [gew('Kar98k', 6), mp('MP 40', 'MP40', 2)], dict(uniform='de_zug', gren=2, command=1, radio=1, max=3, vision=430, haeufig=.7), 'Zugführer mit Meldern und Tornisterfunk. Truppen im Umkreis von 220 m fangen sich unter Beschuss schneller.'),
 ('de_flamm', 'Flammenwerfertrupp', 'Flammenw.', 'sup', 39, 41, 26, 4, 'inf', [gew('Kar98k', 5), FMW], dict(uniform='de_pion', gren=3, ladungen=1, stealth=.5, max=3, haeufig=.4), 'Flammenwerfer 35 mit zwei Mann Bedeckung. Räumt Gräben und Häuser bis 25 m, ist schwer und auffällig.'),
 ('de_legrw36', '5 cm leichter Granatwerfer 36', 'leGrW 36', 'sup', 39, 41, 22, 3, 'mortar', [steil('5 cm leGrW 36', 520, 45, 18, .8, 8, 16, 60, 5, 1)], dict(wie='de_grw34', stealth=.4, setup=3, speed=1.9, haeufig=.6), 'Kleiner Werfer des Schützenzuges, von zwei Mann getragen. Kurze Reichweite, geringe Wirkung, sofort feuerbereit.'),
 ('de_pzb39', 'Panzerbüchse 39', 'PzB 39', 'at', 40, 41, 17, 3, 'atrifle', [pzb('Panzerbüchse 39', 'PzB', 30)], dict(wie='pl_ur', haeufig=.5), 'Einschüssige 7,92-mm-Büchse mit Wolframkern. Reicht 1940 noch gegen die Seiten leichter Panzer.'),
 ('de_pak_t', '4,7 cm Pak(t)', 'Pak(t)', 'at', 39, 41, 62, 6, 'atgun', [pak('4,7 cm Pak(t)', 62, 560)], dict(wie='de_pak36', tons=.6, setup=10, stealth=.5, max=3, haeufig=.5), 'Tschechische Pak von Skoda, deutlich stärker als die 3,7 cm. Wenige Stücke, meist auf Selbstfahrlafette.'),
 ('de_pak38', '5 cm PaK 38', 'PaK 38', 'at', 41, 41, 74, 6, 'atgun', [pak('5 cm PaK 38', 72, 600, 12, .8, 6, 6, .58, 13)], dict(wie='de_pak36', tons=1.0, setup=12, stealth=.48, drive=dict(shift=.2, push=.8, towSpeed=6.5, v0=835), haeufig=1.4), 'Nachfolgerin der 3,7 cm mit Mündungsbremse und niedrigem Doppelschild, 1941 noch knapp.'),
 ('de_flak88', '8,8 cm Flak 18/36', '8,8 Flak', 'at', 39, 41, 150, 9, 'atgun', [pak('8,8 cm Flak 18', 110, 760, 14, 3, 9, 14, .62, 34)], dict(wie='de_pak36', tons=7.2, setup=32, stealth=1.05, max=1, vision=430, drive=dict(arc=3.2, turret=.2, shift=.1, push=.02, towSpeed=5.5, limber=36, v0=820, recoil=.8), haeufig=.25), 'Schwere Flak auf Kreuzlafette, im Erdkampf gegen jeden Panzer der Zeit tödlich. Riesig, langsam in Stellung, nur mit Zugkraftwagen zu bewegen.'),
 ('de_flak30', '2 cm Flak 30', 'Flak 30', 'sup', 39, 41, 48, 6, 'atgun', [auto('2 cm Flak 30', 22, 500, .5, 30)], dict(wie='de_pak36', tons=.77, setup=9, stealth=.6, max=3, drive=dict(arc=3.2, turret=.9, push=.8, v0=850, recoil=.05), haeufig=.6), 'Leichte Flak mit Rundumfeuer. Gegen Infanterie und leichte Fahrzeuge eine der wirksamsten Waffen des Bataillons.'),
 ('de_leig18', '7,5 cm leichtes Infanteriegeschütz 18', 'leIG 18', 'sup', 39, 41, 52, 6, 'fieldgun', [steil('7,5 cm leIG 18', 1200, 50, 12, 2, 16, 30, 48, 18, 3, 'Howitzer')], dict(wie='pl_75', tons=.4, setup=8, stealth=.55, drive=dict(push=1.1, team='horse2', limber=12, arc=.2, shift=.3, v0=210, towSpeed=2.8, recoil=.35), haeufig=.8), 'Kleines Geschütz des Infanterieregiments, von der Bedienung leicht zu schieben. Begleitet die Schützen bis nahe an den Feind.'),
 ('de_sig33', '15 cm schweres Infanteriegeschütz 33', 'sIG 33', 'art', 39, 41, 105, 7, 'howitzer', [steil('15 cm sIG 33', 1500, 120, 3, 5.2, 30, 65, 20, 30, 8, 'Howitzer')], dict(wie='de_lefh18', tons=1.75, setup=22, max=2, drive=dict(push=.35, v0=240), haeufig=.5), 'Schwerstes Infanteriegeschütz der Welt. Eine Granate legt ein Haus in Trümmer, aber nur zwei bis drei Schuss je Minute.'),
 ('de_sfh18', '15 cm schwere Feldhaubitze 18', 'sFH 18', 'art', 39, 41, 125, 7, 'howitzer', [steil('15 cm sFH 18', 2600, 300, 4, 5.4, 34, 70, 24, 32, 8, 'Howitzer')], dict(wie='de_lefh18', tons=5.5, setup=32, max=2, drive=dict(push=.05, team='truck', towSpeed=5.5, limber=34, shift=.03, v0=520), haeufig=.4), 'Schwere Haubitze der Divisionsartillerie. Grosse Reichweite und Wirkung, wenig Munition, bleibt weit hinten.'),
 # ---- Polen 1939
 ('pl_podh', 'Strzelcy podhalańscy', 'Podhale', 'inf', 39, 39, 27, 14, 'inf', [gew('Kb wz. 98a', 20), lmg('rkm wz. 28', 'rkm')], dict(uniform='pl_podh', gren=3, ladungen=2, stealth=.5, speed=2.2, haeufig=.6), 'Gebirgsschützen aus der Tatra mit Hut und Pelerine. Standfest, gut im bewachsenen Gelände.'),
 ('pl_kop', 'Drużyna KOP', 'KOP', 'inf', 39, 39, 31, 14, 'inf', [gew('Kb wz. 98a', 24), lmg('rkm wz. 28', 'rkm', zahl=2)], dict(uniform='pl_saper', gren=4, ladungen=3, stealth=.5, max=4, haeufig=.5), 'Grenzschutzkorps, die am besten ausgebildete polnische Infanterie. Zwei rkm und mehr Handgranaten je Gruppe.'),
 ('pl_rkm', 'Sekcja rkm', 'rkm-Trupp', 'inf', 39, 39, 12, 4, 'inf', [gew('Kb wz. 98a', 5), lmg('rkm wz. 28', 'rkm')], dict(gren=2, ladungen=1, stealth=.45, haeufig=.6), 'Vier Mann mit einem leichten MG wz. 28. Billig und schnell in Stellung.'),
 ('pl_strzelec', 'Strzelec wyborowy', 'Scharfschütze', 'recon', 39, 39, 19, 2, 'inf', [zf('Kb wz. 98a mit Zielfernrohr', 'KbZF'), gew('Kb wz. 98a', 2)], dict(uniform='pl_scharf', gren=1, vision=520, stealth=.28, max=2, haeufig=.4), 'Schütze und Beobachter mit Tarnumhang. Zielfernrohre waren in der polnischen Armee selten.'),
 ('pl_zug', 'Poczet dowódcy plutonu', 'Zugtrupp', 'fuehr', 39, 41, 19, 5, 'inf', [gew('Kbk wz. 29', 8)], dict(uniform='pl_zug', gren=2, command=1, radio=1, max=3, vision=430, haeufig=.7), 'Zugführer mit Meldern. Truppen im Umkreis von 220 m fangen sich unter Beschuss schneller.'),
 ('pl_granatnik', '46 mm granatnik wz. 36', 'Granatnik', 'sup', 39, 39, 21, 3, 'mortar', [steil('46 mm granatnik wz. 36', 560, 50, 16, .8, 8, 16, 60, 5, 1)], dict(wie='pl_mozdz', stealth=.4, setup=3, speed=1.9, haeufig=.8), 'Kleiner Werfer des Schützenzuges mit festem Winkel; die Weite wird über den Gasdruck geregelt.'),
 ('pl_65', '65 mm armata piechoty wz. 1906', '65 mm', 'sup', 39, 39, 44, 6, 'fieldgun', [steil('65 mm armata wz. 1906', 1150, 60, 12, 1.5, 13, 26, 48, 15, 2, 'Howitzer')], dict(wie='pl_75', tons=.4, setup=8, stealth=.55, drive=dict(push=1.0, team='horse2', limber=12, arc=.1, shift=.3, v0=330, recoil=.5), haeufig=.5), 'Altes französisches Gebirgsgeschütz, in der Infanterie als Begleitgeschütz verwendet.'),
 ('pl_bofors40', '40 mm armata plot. Bofors', '40 mm Bofors', 'sup', 39, 41, 78, 6, 'atgun', [dict(auto('40 mm Bofors', 42, 560, .9, 20), dmg=3.5, supp=14, aoe=5)], dict(wie='pl_bofors', tons=2.2, setup=16, stealth=.85, max=2, drive=dict(arc=3.2, turret=.7, push=.25, towSpeed=6, limber=16, team='truck', v0=880, recoil=.12), haeufig=.5), 'Schwedische Flak aus polnischer Lizenzfertigung, eine der besten der Welt. Im Erdkampf auch gegen alle Panzer von 1939 gefährlich.'),
 ('pl_105', '105 mm armata wz. 29', '105 mm', 'art', 39, 39, 108, 7, 'howitzer', [steil('105 mm armata wz. 29', 2600, 300, 6, 3.4, 27, 50, 28, 26, 5, 'Howitzer')], dict(wie='pl_100', tons=2.9, setup=28, max=2, drive=dict(push=.12, v0=550), haeufig=.4), 'Schwere Kanone der Divisionsartillerie mit grosser Schussweite.'),
 ('pl_155', '155 mm haubica wz. 1917', '155 mm', 'art', 39, 39, 118, 7, 'howitzer', [steil('155 mm haubica wz. 1917', 2300, 280, 3, 5.4, 33, 70, 22, 32, 8, 'Howitzer')], dict(wie='pl_100', tons=3.3, setup=32, max=2, drive=dict(push=.1, v0=450), haeufig=.4), 'Schneider-Haubitze der schweren Artillerie. Langsam, aber mit verheerender Wirkung.'),
 # ---- Polen 1940 in Frankreich
 ('pl_fr_druzyna', 'Drużyna strzelecka (Frankreich)', 'Strzelcy', 'inf', 40, 40, 22, 12, 'inf', [gew('Berthier M16', 16), lmg('FM 24/29', 'FM24', 24)], dict(gren=3, ladungen=2, haeufig=1.2), 'Exilsoldaten der 1. Grenadierdivision mit französischer Ausrüstung: Berthier-Gewehre und das gute leichte MG FM 24/29.'),
 ('pl_fr_podh', 'Strzelcy podhalańscy (Narvik)', 'Podhale', 'inf', 40, 40, 29, 12, 'inf', [gew('Berthier M16', 20), lmg('FM 24/29', 'FM24', 24)], dict(uniform='pl_frpodh', gren=4, ladungen=2, stealth=.5, speed=2.2, haeufig=.6), 'Selbständige Podhale-Brigade, 1940 bei Narvik erfolgreich und danach in der Bretagne eingesetzt.'),
 ('pl_fr_sap', 'Drużyna saperów (Frankreich)', 'Saperzy', 'inf', 40, 40, 33, 10, 'inf', [gew('Berthier M16', 14), W('Gestreckte Ladung', 18, 3, .6, 1, 55, 6, 20)], dict(fn='UCE---', gren=3, ladungen=3), 'Pioniere der polnischen Verbände in Frankreich. Bauen Stützpunkte und Grabensysteme.'),
 ('pl_fr_hotch', 'Ckm Hotchkiss wz. 14', 'Hotchkiss', 'sup', 40, 40, 23, 5, 'mg', [smg('ckm Hotchkiss wz. 14', 24)], dict(wie='pl_ckm'), 'Luftgekühltes schweres MG aus dem Ersten Weltkrieg, zuverlässig, mit Ladestreifen zu 24 Schuss.'),
 ('pl_fr_60', '60 mm moździerz Brandt', '60 mm', 'sup', 40, 40, 25, 4, 'mortar', [steil('60 mm Brandt', 690, 60, 16, 1.0, 10, 19, 60, 6, 1)], dict(wie='pl_mozdz', stealth=.42, setup=4, speed=1.8), 'Leichter Kompaniewerfer, gegenüber den 5-cm-Werfern deutlich wirksamer.'),
 ('pl_fr_25', '25 mm armata Hotchkiss SA 34', '25 mm', 'at', 40, 40, 36, 5, 'atgun', [pak('25 mm Hotchkiss SA 34', 40, 500, 15, .1, 3, 2, .58, 5)], dict(wie='pl_bofors', tons=.48, setup=7, stealth=.4, drive=dict(v0=918), haeufig=1.2), 'Kleine, kaum sichtbare Panzerabwehrkanone. Gegen die deutschen Panzer von 1940 ausreichend, Wirkung im Ziel gering.'),
 ('pl_fr_47', '47 mm armata SA 37', '47 mm', 'at', 40, 40, 66, 6, 'atgun', [pak('47 mm SA 37', 80, 600, 13, .6, 6, 5, .58, 10)], dict(wie='pl_bofors', tons=1.05, setup=12, stealth=.5, drive=dict(v0=855, push=.7, shift=.2)), 'Beste Panzerabwehrkanone des Jahres 1940, durchschlägt jeden deutschen Panzer auf jede Entfernung.'),
 # ---- Polen 1941 in Grossbritannien
 ('pl_uk_druzyna', 'Sekcja strzelecka (UK)', 'Strzelcy', 'inf', 41, 41, 22, 10, 'inf', [gew('Lee-Enfield', 20), lmg('Bren', 'Bren', 22)], dict(gren=3, ladungen=2, haeufig=1.2), 'Polnische Schützen des I. Korps in Schottland mit Lee-Enfield und Bren. Der Einsatz im Spiel ist erfunden.'),
 ('pl_uk_szturm', 'Sekcja szturmowa (UK)', 'Sturmtrupp', 'inf', 41, 41, 34, 8, 'inf', [mp('Thompson', 'Thompson'), lmg('Bren', 'Bren', 22)], dict(uniform='pl_uksturm', gren=5, ladungen=3, stealth=.5, haeufig=.7), 'Stosstrupp mit Thompson-Maschinenpistolen, wie ihn britische und polnische Kommandos 1941 führten.'),
 ('pl_uk_sap', 'Sekcja saperów (UK)', 'Saperzy', 'inf', 41, 41, 33, 9, 'inf', [gew('Lee-Enfield', 14), W('Sprengladung', 18, 3, .6, 1, 55, 6, 20, art='Charge')], dict(fn='UCE---', gren=3, ladungen=3), 'Pioniere der Exilarmee. Bauen Stützpunkte und Grabensysteme.'),
 ('pl_uk_bren', 'Sekcja Bren (UK)', 'Bren-Trupp', 'inf', 41, 41, 13, 4, 'inf', [gew('Lee-Enfield', 5), lmg('Bren', 'Bren', 24)], dict(gren=2, ladungen=1, stealth=.45, haeufig=.6), 'Vier Mann mit einem Bren. Sehr genau, aber mit kleinem Magazin.'),
 ('pl_uk_scharf', 'Strzelec wyborowy (UK)', 'Scharfschütze', 'recon', 41, 41, 19, 2, 'inf', [zf('Lee-Enfield mit Zielfernrohr', 'KbZF'), gew('Lee-Enfield', 2)], dict(uniform='pl_scharf', gren=1, vision=520, stealth=.28, max=2, haeufig=.4), 'Schütze und Beobachter mit Tarnumhang.'),
 ('pl_uk_vickers', 'Ckm Vickers .303', 'Vickers-MG', 'sup', 41, 41, 24, 5, 'mg', [smg('ckm Vickers .303', 30)], dict(wie='pl_ckm'), 'Wassergekühltes schweres MG, kann stundenlang schiessen.'),
 ('pl_uk_2zoll', '2-Zoll-Granatwerfer', '2-Zoll', 'sup', 41, 41, 20, 3, 'mortar', [steil('2-Zoll-Granatwerfer', 480, 45, 20, .85, 8, 17, 60, 5, 1)], dict(wie='pl_mozdz', stealth=.38, setup=2, speed=1.9), 'Einfaches Rohr mit Bodenplatte für den Zug.'),
 ('pl_uk_3zoll', '3-Zoll-Granatwerfer', '3-Zoll', 'sup', 41, 41, 35, 5, 'mortar', [steil('3-Zoll-Granatwerfer', 1300, 90, 12, 1.4, 14, 26, 60)], dict(wie='pl_mozdz'), 'Britischer Bataillonswerfer, etwa gleichwertig mit dem 8 cm GrW 34.'),
 ('pl_uk_boys', 'Boys Panzerbüchse', 'Boys', 'at', 41, 41, 16, 2, 'atrifle', [pzb('Boys Panzerbüchse', 'Boys', 24)], dict(wie='pl_ur', haeufig=.5), 'Schwere 13,9-mm-Büchse mit gewaltigem Rückstoss. 1941 nur noch gegen leichte Fahrzeuge brauchbar.'),
 ('pl_uk_2pfd', '40 mm Zweipfünder', 'Zweipfünder', 'at', 41, 41, 60, 6, 'atgun', [pak('40 mm Zweipfünder', 48, 550, 14, .15, 4, 3, .6, 7)], dict(wie='pl_bofors', tons=.8, setup=12, stealth=.48, drive=dict(arc=3.2, turret=.5, v0=790, push=.6), haeufig=1.4), 'Britische Pak auf Dreibeinlafette mit Rundumfeuer. Durchschlägt gut, verschiesst aber keine Sprenggranaten.'),
 ('pl_uk_25pfd', '25-Pfünder', '25-Pfünder', 'art', 41, 41, 88, 6, 'howitzer', [steil('25-Pfünder', 2400, 200, 8, 2.9, 24, 44, 40, 22, 4, 'Howitzer')], dict(wie='pl_100', tons=1.8, setup=16, drive=dict(push=.45, team='truck', towSpeed=6, limber=18, arc=.07, shift=.2, v0=520)), 'Kanone und Haubitze zugleich, schnell in Stellung und schnellfeuernd.'),
]
PREIS = {'de_schuetzen': 20, 'de_pioniere': 35, 'de_krad': 30, 'de_smg': 25, 'de_grw34': 36, 'de_pak36': 38, 'pl_druzyna': 22, 'pl_saperzy': 33, 'pl_ulani': 29, 'pl_ckm': 23, 'pl_ur': 17, 'pl_mozdz': 33, 'pl_bofors': 36, 'pl_sokol': 25}
ZEIT = {'pl_druzyna': (39, 39), 'pl_saperzy': (39, 39), 'pl_ckm': (39, 39), 'pl_bofors': (39, 39), 'pl_75': (39, 40), 'pl_100': (39, 39), 'pl_mozdz': (39, 40)}
UNI = {'de_pioniere': 'de_pion', 'de_krad': 'de_krad', 'pl_saperzy': 'pl_saper', 'pl_ulani': 'pl_ulan', 'de_pak36': 'de_art', 'de_lefh18': 'de_art', 'pl_bofors': 'pl_art', 'pl_100': 'pl_art'}
GR = {'de_schuetzen': (3, 2), 'de_pioniere': (3, 4), 'de_krad': (2, 1), 'pl_druzyna': (3, 3), 'pl_saperzy': (3, 4), 'pl_ulani': (2, 2), 'pl_sokol': (2, 1)}
FAM = {'Panzer I': ['de_pz1a', 'de_pz1'], 'Panzer II': ['de_pz2', 'de_pz2f'], 'Panzer III': ['de_pz3e', 'de_pz3f', 'de_pz3gh', 'de_pz3j'], 'Panzer IV': ['de_pz4', 'de_pz4f'], 'Tschechische Panzer': ['de_pz35t', 'de_pz38t'], 'Sd.Kfz. 221–223': ['de_sdkfz221', 'de_sdkfz222', 'de_sdkfz223'], 'Sd.Kfz. 231/232': ['de_sdkfz231', 'de_sdkfz232'], 'Zugkraftwagen': ['de_sdkfz2', 'de_sdkfz10', 'de_sdkfz11', 'de_sdkfz7', 'de_sdkfz8'], 'Schützenpanzer': ['de_sdkfz251b', 'de_sdkfz250'],
 'TK und TKS': ['pl_tk3', 'pl_tks', 'pl_tks20'], '7TP': ['pl_7tpdw', 'pl_7tp'], 'Vickers E': ['pl_vicka', 'pl_vickb'], 'Französische Panzer': ['pl_ft', 'pl_r35', 'pl_hotchkiss', 'pl_fr_r35', 'pl_fr_r40'], 'Britische Panzer': ['pl_uk_val', 'pl_uk_churchill'], 'Zugmaschinen': ['pl_c2p', 'pl_c4p', 'pl_c7p'],
 'Schützen': ['de_schuetzen', 'de_geb', 'de_fallsch', 'de_lmg', 'pl_druzyna', 'pl_podh', 'pl_kop', 'pl_rkm', 'pl_fr_druzyna', 'pl_fr_podh', 'pl_uk_druzyna', 'pl_uk_bren'], 'Sturmtrupps, Pioniere': ['de_sturm', 'de_pioniere', 'pl_saperzy', 'pl_fr_sap', 'pl_uk_szturm', 'pl_uk_sap'],
 'Granatwerfer': ['de_legrw36', 'de_grw34', 'pl_granatnik', 'pl_mozdz', 'pl_fr_60', 'pl_uk_2zoll', 'pl_uk_3zoll'], 'Infanteriegeschütze': ['de_leig18', 'pl_65'], 'MG und Flammenwerfer': ['de_smg', 'de_flamm', 'pl_ckm', 'pl_fr_hotch', 'pl_uk_vickers'], 'Flak': ['de_flak30', 'pl_bofors40'],
 'Panzerabwehrkanonen': ['de_pak36', 'de_pak_t', 'de_pak38', 'de_flak88', 'pl_bofors', 'pl_fr_25', 'pl_fr_47', 'pl_uk_2pfd'], 'Panzerbüchsen': ['de_pzb39', 'pl_ur', 'pl_uk_boys'], 'Selbstfahrlafetten': ['de_pzj1', 'de_sdkfz25110'], 'Leichte Geschütze': ['de_lefh18', 'pl_75', 'pl_100', 'pl_uk_25pfd'], 'Schwere Geschütze': ['de_sig33', 'de_sfh18', 'pl_105', 'pl_155']}
def gun(r, w, y, sp, kind, tl, spread, tw, tt, prof, sx, lean, h, x0, L, od, bore, cr, x0t=-.2, **k): return dict(type='gun', wheels=dict(r=r, w=w, y=y, spokes=sp), trail=dict(kind=kind, x0=x0t, len=tl, spread=spread, w=tw, t=tt), shield=dict(x=sx, lean=lean, prof=prof), barrel=dict(h=h, x0=x0, len=L, od=od, bore=bore, cradle=cr), axle=dict(h=r, w=.07), **k)
def mor(L, od, bw, bl, sp, bx, at): return dict(type='mortar', base=dict(w=bw, l=bl, t=.05), tube=dict(len=L, od=od, angle=60), bipod=dict(at=at, spread=sp, x=bx))
def sch(w, z0, z1, z2=None, gap=.12): z2 = z2 or z1; return [[-w, z0], [w, z0], [w, z1 * .86], [w * .72, z2], [gap, z2], [gap, z1 * .78], [-gap, z1 * .78], [-gap, z2], [-w * .72, z2], [-w, z1 * .86]]
GG = {
 'de_pak_t': gun(.46, .14, .86, 0, 'split', 2.5, 1.1, .11, .13, sch(.80, .42, 1.12), .36, .16, .86, -.55, 2.04, .11, .047, [-.55, .8, .075], brake=.05),
 'de_pak38': gun(.44, .17, .84, 0, 'split', 2.75, 1.2, .12, .14, sch(.84, .28, 1.06, None, .13), .42, .20, .80, -.62, 3.18, .125, .050, [-.62, 1.1, .085], brake=.085, doppel=True),
 'de_flak88': gun(.52, .20, .95, 0, 'cross', 2.9, 2.6, .22, .22, [], 0, 0, 1.62, -1.35, 4.93, .23, .088, [-1.35, 2.1, .13], hoch=True, sockel=.34),
 'de_flak30': gun(.36, .12, .62, 0, 'cross', 1.05, .95, .10, .08, sch(.55, .55, 1.35), .28, .10, .86, -.60, 2.05, .060, .020, [-.60, .35, .055], feuer=.034, sockel=.20, sitz=True),
 'de_leig18': gun(.50, .10, .74, 12, 'box', 1.75, 0, .22, .16, sch(.72, .30, 1.18), .30, .10, .74, -.42, .885, .17, .075, [-.42, .5, .11]),
 'de_sig33': gun(.62, .20, .98, 0, 'box', 2.85, 0, .30, .26, sch(1.0, .55, 1.62), .42, .10, 1.18, -.70, 1.70, .31, .150, [-.70, .85, .20]),
 'de_sfh18': gun(.64, .22, 1.06, 0, 'split', 4.5, 1.5, .20, .28, [], 0, 0, 1.42, -1.30, 4.44, .29, .150, [-1.30, 1.25, .19], x0t=-.4),
 'pl_65': gun(.50, .07, .56, 12, 'pole', 1.75, 0, .14, .16, sch(.60, .42, 1.22), .24, .06, .82, -.42, 1.33, .13, .065, [-.42, .7, .085]),
 'pl_bofors40': gun(.42, .16, .92, 0, 'cross', 2.4, 2.1, .16, .16, [], 0, 0, 1.18, -.95, 3.05, .105, .040, [-.95, .75, .09], feuer=.062, sockel=.30, sitz=True, hoch=True),
 'pl_105': gun(.72, .13, 1.0, 14, 'split', 4.0, 1.4, .18, .26, sch(.92, .70, 1.68), .45, .10, 1.28, -1.05, 3.24, .23, .105, [-1.05, 1.5, .16], x0t=-.35),
 'pl_155': gun(.70, .16, .98, 14, 'box', 3.4, 0, .34, .30, sch(.92, .66, 1.66), .46, .10, 1.26, -.90, 2.33, .31, .155, [-.90, 1.4, .20]),
 'pl_fr_25': gun(.36, .10, .60, 0, 'split', 2.15, .9, .085, .10, sch(.62, .28, .96), .32, .16, .70, -.50, 1.80, .062, .025, [-.50, .5, .055], feuer=.032),
 'pl_fr_47': gun(.46, .15, .82, 0, 'split', 2.75, 1.15, .11, .13, sch(.80, .36, 1.06), .38, .16, .82, -.58, 2.49, .115, .047, [-.58, .9, .078]),
 'pl_uk_2pfd': gun(.42, .14, .80, 0, 'cross', 1.55, 1.35, .13, .12, sch(.66, .30, 1.10), .32, .08, .84, -.55, 2.08, .10, .040, [-.55, .7, .075], sockel=.26),
 'pl_uk_25pfd': gun(.66, .22, .88, 0, 'box', 2.5, 0, .30, .24, sch(.84, .62, 1.62), .42, .08, 1.18, -.75, 2.35, .20, .0876, [-.75, 1.3, .15], scheibe=True),
 'de_legrw36': mor(.465, .062, .30, .26, .16, .22, .5), 'pl_granatnik': mor(.40, .058, .20, .20, .15, .20, .5), 'pl_fr_60': mor(.726, .070, .40, .32, .26, .42, .6), 'pl_uk_2zoll': mor(.50, .060, .16, .20, .01, .05, .2), 'pl_uk_3zoll': mor(1.19, .092, .50, .40, .34, .62, .62)}
def posten(u, g):
    """Plätze der Bedienung: vorn (m), rechts (m), Aufgabe, Blickwinkel gegen das Rohr (Grad), dreht mit dem Rohr mit (1) oder bleibt an der Lafette (0), Sitzhöhe"""
    k, n = u['look']['kind'], u['strength']; o = []
    if k == 'mg': o = [(-.78, 0, 'mg', 0, 1), (-.42, .72, 'gurt', -14, 1), (-1.9, -1.1, 'liegt', 0, 1), (-2.4, 1.5, 'liegt', 0, 1), (-3.9, -2.2, 'liegt', 8, 1), (-4.4, 2.4, 'liegt', -8, 1)]
    elif k == 'mortar':
        if g['tube']['len'] < .8: o = [(-.50, -.30, 'richt', 22, 1), (-.12, .62, 'lade', -78, 1), (-1.6, .9, 'reicht', -20, 1), (-2.2, -1.0, 'kniet', 0, 1)]
        else: o = [(-.10, -.78, 'richt', 48, 1), (-.18, .74, 'lade', -72, 1), (-1.25, 1.15, 'reicht', -35, 1), (-2.2, -1.0, 'kniet', 0, 1), (-3.2, 1.7, 'kniet', 0, 1)]
    else:
        b, t = g['barrel'], g['trail']; h, x0, od, wy = b['h'], b['x0'], b['od'], g['wheels']['y']; y = .24 + od * .6; hoch = h > 1.05; R, Lx = ('richtS', 'ladeS') if hoch else ('richt', 'lade'); rs = 'reichtS' if hoch else 'reicht'; st = 'steht' if hoch else 'kniet'; br = x0 - .30
        if t['kind'] == 'cross':
            if g.get('sitz'): o = [(-.50, -.46, 'sitzt', 0, 1, round(h * .52 + .04, 3)), (-.50, .46, 'sitzt', 0, 1, round(h * .52 + .04, 3)), (br - .30, .62, 'ladeS', -32, 1), (br - 1.0, 1.35, 'reichtS', -25, 1), (br - 1.1, -1.25, 'steht', 0, 1), (br - 2.2, 1.9, 'kniet', 0, 0)]
            elif h > 1.4: o = [(-.42, y + .42, 'richtS', 0, 1), (.10, y + .62, 'richtS', -55, 1), (br - .55, -.42, 'ladeS', 16, 1), (br - 1.25, -.85, 'reichtS', 10, 1), (br - 1.1, 1.5, 'steht', 0, 1), (br - 2.4, -1.5, 'reichtS', 12, 1), (br - 3.2, 1.9, 'kniet', 0, 0), (br - 3.8, -2.2, 'kniet', 0, 0), (br - 4.6, .4, 'kniet', 0, 0)]
            else: o = [(-.62, -(y + .16), 'richt', 0, 1), (-.46, y + .24, 'richt', 0, 1), (br - .42, .42, 'lade', -18, 1), (br - 1.15, .95, 'reicht', -20, 1), (br - 1.2, -1.15, 'kniet', 0, 1), (br - 2.4, 1.6, 'kniet', 0, 0)]
        else:
            eng = min(wy - .30, y + .24); hand = -.30 - .46; tl = t['len']
            o = [(hand, -eng, R, 0, 1), (br - .30, .50 if not hoch else .56, Lx, -32, 1), (br - 1.20, .98 if t['kind'] != 'split' else 1.15, rs, -22, 1), (br - .85, -1.25, st, 0, 0), (br - 2.5, 1.75, rs, -18, 0), (-tl - 1.0, -1.3, st, 0, 0), (-tl - 1.6, 1.1, 'kniet', 0, 0)]
            if t['kind'] == 'pole' or t['kind'] == 'box': o[1] = (br - .34, .46, Lx, -26, 1)
    while len(o) < n: q = o[-1]; o.append((q[0] - 1.1, -q[1], 'kniet', 0, 0))
    return [[round(v, 2) if isinstance(v, float) else v for v in q] for q in o[:n]]
def main():
    d = json.load(open(F)); neu = {t[0] for t in T}; U = [u for u in d['units'] if u['id'] not in neu]; by = {u['id']: u for u in U}
    for u in U:
        for k in ('preis', 'uniform', 'gren', 'ladungen', 'familie'): u.pop(k, None)
        if u['id'] in PREIS: u['preis'] = PREIS[u['id']]
        if u['id'] in UNI: u['uniform'] = UNI[u['id']]
        if u['id'] in GR: u['gren'], u['ladungen'] = GR[u['id']]
        if u['id'] in ZEIT: u['von'], u['bis'] = (1900 + z for z in ZEIT[u['id']])
        if u['category'] == 'log' or not (u['category'] in ('inf', 'recon')): u.setdefault('gren', 0)
    for id, name, kurz, cat, von, bis, preis, mann, look, waf, x, text in T:
        x = json.loads(json.dumps(x)); wie = x.pop('wie', 'de_schuetzen' if id[:2] == 'de' else 'pl_druzyna'); a = json.loads(json.dumps(by[wie])); dr = dict(d['drive'].get(wie, {})); dr.update(x.pop('drive', {}))
        for k in ('preis', 'uniform', 'gren', 'ladungen', 'von', 'bis', 'haeufig', 'max', 'tons'): a.pop(k, None)
        a.update(id=id, nation='DE' if id[:2] == 'de' else 'PL', name=name, short=kurz, category=cat, cost=preis, preis=preis, strength=mann, weapons=waf, von=1900 + von, bis=1900 + bis, neu=True, note=text); a['look'] = dict(a['look'], kind=look); a.update(x)
        if cat == 'fuehr': a['fn'] = 'UCA---'
        if look != 'inf' and look != 'atrifle' and 'gren' not in a: a['gren'] = 0
        if a['mobility'] == 'towed': a.setdefault('uniform', 'de_art' if id[:2] == 'de' else 'pl_art' if bis == 39 else '')
        U.append(a); d['drive'][id] = dr
        if not dr: d['drive'].pop(id)
    fam = {i: f for f, l in FAM.items() for i in l}
    for u in U:
        if u['id'] in fam: u['familie'] = fam[u['id']]
    g = json.load(open(GEO)); g.update(GG)
    for u in U:
        k = u.get('look', {}).get('kind')
        if k not in ('atgun', 'fieldgun', 'howitzer', 'mortar', 'mg'): continue
        q = g.get(u['id']); u['posten'] = posten(u, q)
        if q and k not in ('mg', 'mortar'): u['rohr'] = [q['barrel']['h'], round(q['barrel']['x0'] + q['barrel']['len'], 2)]; u['holm'] = round(q['trail']['len'] - q['trail']['x0'], 2)
    d['units'] = U; open(F, 'w').write('{"units":[\n' + ',\n'.join(json.dumps(u, ensure_ascii=False) for u in U) + '\n],\n"drive":{\n' + ',\n'.join(json.dumps(k) + ':' + json.dumps(v) for k, v in d['drive'].items()) + '\n}}\n'); g = json.load(open(GEO)); g.update(GG); json.dump(g, open(GEO, 'w'), ensure_ascii=False, indent=1); print(len(U), 'Einheiten;', {y: [sum(1 for u in U if u['nation'] == n and u.get('von', 1939) <= y <= u.get('bis', 1941) and u['category'] != 'log') for n in ('DE', 'PL')] for y in (1939, 1940, 1941)})
if __name__ == '__main__': main()
