# Kaufpreise der 3D-Fassung («preis»), letzter Schritt der Datenkette, beliebig wiederholbar. «cost» gilt nur für den 2D-Prototyp.
# Grundsätze: gleicher Panzer = gleicher Preis in jedem Land; bessere Ausführung = teurer; Mass sind Panzerung, Durchschlag, Turm, Beweglichkeit.
import json, re, os
PREIS = {
    # DE art
    'de_lefh18': 76, 'de_sig33': 89, 'de_sfh18': 106,
    # DE at
    'de_pzb39': 14, 'de_pak36': 30, 'de_pak_t': 48, 'de_sdkfz25110': 58, 'de_pak38': 60, 'de_pzj1': 64, 'de_pak40': 86, 'de_marder3': 104, 'de_flak88': 160,
    # DE fuehr
    'de_zug': 18, 'de_bef1': 46, 'de_sdkfz253': 48,
    # DE inf
    'de_lmg': 12, 'de_schuetzen': 18, 'de_geb': 25, 'de_sturm': 31, 'de_pioniere': 32, 'de_pgren': 33, 'de_fallsch': 37,
    # DE recon
    'de_scharf': 18, 'de_sdkfz221': 26, 'de_krad': 28, 'de_sdkfz223': 32, 'de_sdkfz222': 36, 'de_sdkfz231': 52, 'de_sdkfz232': 56,
    # DE sup
    'de_legrw36': 19, 'de_smg': 22, 'de_flamm': 23, 'de_grw34': 31, 'de_flak30': 42, 'de_leig18': 45,
    # DE tank
    'de_pz1a': 28, 'de_pz1': 32, 'de_pz2': 48, 'de_pz2f': 56, 'de_pz35t': 66, 'de_pz38t': 72, 'de_pz3e': 86, 'de_pz3f': 88, 'de_pz4': 88, 'de_stug3b': 98, 'de_pz3j': 112, 'de_pz3gh': 114, 'de_pz4f': 114, 'de_pz3l': 126, 'de_stug3f': 140, 'de_pz4f2': 152, 'de_tiger': 310,
    # DE trans
    'de_kubel': 13, 'de_sdkfz2': 17, 'de_mlkw': 20, 'de_sdkfz10': 24, 'de_sdkfz11': 29, 'de_sdkfz7': 36, 'de_sdkfz250': 39, 'de_sdkfz8': 41, 'de_sdkfz251b': 49,
    # FR art
    'fr_75': 60, 'fr_105': 92, 'fr_155': 100,
    # FR at
    'fr_25': 28, 'fr_47': 56, 'fr_6pfd': 72,
    # FR fuehr
    'fr_zug': 17,
    # FR inf
    'fr_res': 16, 'fr_inf': 21, 'fr_alp': 28, 'fr_corps': 31, 'fr_eng': 31,
    # FR recon
    'fr_moto': 25, 'fr_amd': 50,
    # FR sup
    'fr_mg': 21, 'fr_60': 22, 'fr_81': 31, 'fr_65': 38,
    # FR tank
    'fr_ft': 22, 'fr_h35': 66, 'fr_r35': 68, 'fr_r40': 88, 'fr_crusader': 104, 'fr_s35': 118, 'fr_b1': 186,
    # FR trans
    'fr_ue': 19, 'fr_mlkw': 20, 'fr_carrier': 29, 'fr_w15': 31,
    # IT art
    'it_75': 58, 'it_100': 73, 'it_149': 97,
    # IT at
    'it_solo': 17, 'it_47': 34, 'it_ac65': 46, 'it_semo47': 50, 'it_90': 154, 'it_ac90': 158, 'it_semo90': 174,
    # IT fuehr
    'it_zug': 17,
    # IT inf
    'it_inf': 18, 'it_bers': 25, 'it_alp': 26, 'it_eng': 33, 'it_folg': 35,
    # IT recon
    'it_moto': 24, 'it_ab40': 32, 'it_ab41': 46,
    # IT sup
    'it_brixia': 17, 'it_mg': 21, 'it_81': 31, 'it_65': 38, 'it_20': 41, 'it_ac20': 48,
    # IT tank
    'it_l3': 18, 'it_f3000': 28, 'it_l3s': 28, 'it_l3f': 32, 'it_m11': 52, 'it_l6': 56, 'it_m13': 84, 'it_m14': 92, 'it_semo': 113,
    # IT trans
    'it_508': 13, 'it_mlkw': 20, 'it_tl37': 27, 'it_breda': 39,
    # PL art
    'pl_75': 60, 'pl_100': 72, 'pl_uk_25pfd': 75, 'pl_105': 92, 'pl_155': 100,
    # PL at
    'pl_uk_boys': 13, 'pl_ur': 14, 'pl_fr_25': 28, 'pl_bofors': 30, 'pl_uk_2pfd': 44, 'pl_fr_47': 56, 'pl_uk_6pfd': 72,
    # PL fuehr
    'pl_zug': 17,
    # PL inf
    'pl_rkm': 11, 'pl_uk_bren': 12, 'pl_druzyna': 20, 'pl_fr_druzyna': 20, 'pl_uk_druzyna': 20, 'pl_podh': 25, 'pl_fr_podh': 27, 'pl_kop': 29, 'pl_fr_sap': 30, 'pl_saperzy': 30, 'pl_uk_sap': 30, 'pl_uk_szturm': 31,
    # PL recon
    'pl_strzelec': 17, 'pl_uk_scharf': 17, 'pl_sokol': 23, 'pl_wz34': 24, 'pl_ulani': 27, 'pl_wz29': 34,
    # PL sup
    'pl_uk_2zoll': 17, 'pl_granatnik': 18, 'pl_ckm': 20, 'pl_fr_hotch': 20, 'pl_uk_vickers': 21, 'pl_fr_60': 22, 'pl_mozdz': 29, 'pl_uk_3zoll': 30, 'pl_65': 38, 'pl_bofors40': 68,
    # PL tank
    'pl_tk3': 18, 'pl_tks': 20, 'pl_ft': 22, 'pl_tks20': 38, 'pl_vicka': 38, 'pl_7tpdw': 42, 'pl_vickb': 58, 'pl_hotchkiss': 66, 'pl_7tp': 68, 'pl_fr_r35': 68, 'pl_r35': 68, 'pl_fr_r40': 88, 'pl_uk_crusader': 126, 'pl_uk_val': 136, 'pl_uk_churchill': 190,
    # PL trans
    'pl_lazik': 13, 'pl_c2p': 20, 'pl_mlkw': 22, 'pl_c4p': 27, 'pl_c7p': 36,
    # SU art
    'su_76': 65, 'su_120': 70, 'su_122a': 78, 'su_122': 90, 'su_152': 109, 'su_bm13': 164,
    # SU at
    'su_ptrd': 14, 'su_45': 34, 'su_zis3': 70, 'su_57': 84, 'su_zis30': 98, 'su_85': 156,
    # SU fuehr
    'su_zug': 17,
    # SU inf
    'su_volk': 10, 'su_inf': 17, 'su_mot': 24, 'su_grenz': 28, 'su_marine': 29, 'su_smg': 29, 'su_sap': 33,
    # SU recon
    'su_scharf': 17, 'su_t38': 20, 'su_ba20': 22, 'su_moto': 25, 'su_kos': 27, 'su_t40': 34, 'su_ba10': 46,
    # SU sup
    'su_50': 18, 'su_mg': 21, 'su_82': 31, 'su_dschk': 37, 'su_76r': 44, 'su_37': 64,
    # SU tank
    'su_t60': 48, 'su_ot133': 52, 'su_t26': 54, 'su_bt5': 58, 'su_t26s': 60, 'su_bt7': 68, 'su_t70': 70, 'su_stuart': 88, 'su_t28': 108, 'su_val': 136, 'su_lee': 146, 'su_t34a': 150, 'su_t34': 158, 'su_t34m42': 168, 'su_kw1': 200, 'su_kw1s': 206, 'su_kw2': 250,
    # SU trans
    'su_gaz64': 13, 'su_gaz': 17, 'su_mlkw': 20, 'su_t20': 26, 'su_stz5': 31,
    # UK art
    'uk_25pfd': 75, 'uk_6zoll': 99, 'uk_priest': 124,
    # UK at
    'uk_boys': 13, 'uk_2pfd': 44, 'uk_6pfd': 72,
    # UK fuehr
    'uk_zug': 18,
    # UK inf
    'uk_bren': 12, 'uk_inf': 20, 'uk_guards': 28, 'uk_eng': 31, 'uk_com': 33,
    # UK recon
    'uk_scharf': 17, 'uk_moto': 25, 'uk_dingo': 26,
    # UK sup
    'uk_2zoll': 17, 'uk_mg': 22, 'uk_3zoll': 30, 'uk_bofors': 68,
    # UK tank
    'uk_light': 32, 'uk_a9': 72, 'uk_stuart': 88, 'uk_crusader': 104, 'uk_crusader3': 126, 'uk_val': 136, 'uk_grant': 146, 'uk_matilda': 158, 'uk_sherman': 168, 'uk_churchill': 190, 'uk_churchill3': 208,
    # UK trans
    'uk_mlkw': 20, 'uk_quad': 29, 'uk_carrier': 32,
    # US art
    'us_75': 61, 'us_105': 83, 'us_155': 102, 'us_priest': 124,
    # US at
    'us_37a': 20, 'us_bazooka': 22, 'us_37': 38, 'us_m3gmc': 104, 'us_90': 160,
    # US fuehr
    'us_zug': 18,
    # US inf
    'us_bar': 13, 'us_garde': 17, 'us_inf': 25, 'us_marine': 28, 'us_pion': 31, 'us_fs': 34,
    # US recon
    'us_scharf': 18, 'us_moto': 26, 'us_kav': 29, 'us_scout': 32,
    # US sup
    'us_lmg': 18, 'us_60': 23, 'us_mg': 23, 'us_81': 31, 'us_50': 38, 'us_75p': 42, 'us_40': 68,
    # US tank
    'us_m2a2': 40, 'us_m1cc': 42, 'us_m2a4': 78, 'us_stuart': 88, 'us_m2med': 96, 'us_lee': 146, 'us_sherman': 168,
    # US trans
    'us_jeep': 13, 'us_dodge': 17, 'us_mlkw': 21, 'us_m2ht': 48, 'us_m3ht': 49,
}
# Haubitzen in der 3D-Fassung: unbegrenzte Munition, dafür langsame Feuerrate (Schuss je Minute). «rof» und «ammo» gelten weiter für die 2D-Fassung
TAKT = {
    'pl_uk_25pfd': 4, 'uk_25pfd': 4, 'de_lefh18': 3.2, 'us_105': 3.4, 'us_priest': 3.4, 'uk_priest': 3.4, 'pl_100': 3, 'it_100': 3, 'pl_105': 3, 'fr_105': 3, 'su_122a': 2.5, 'su_122': 2.7,
    'de_sfh18': 1.8, 'su_152': 1.7, 'de_sig33': 1.6, 'pl_155': 1.5, 'fr_155': 1.5, 'uk_6zoll': 1.5, 'it_149': 1.5, 'us_155': 1.5,
}
F = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../godot/data/units1939.json')
def main():
    z = open(F).read().split('\n'); n = 0
    for k, l in enumerate(z):
        m = re.match(r'\s*\{"id": "(\w+)"', l)
        if not m or m[1] not in PREIS: continue
        p = PREIS[m[1]]; l2 = re.sub(r'"preis": [\d.]+', '"preis": %d' % p, l) if '"preis": ' in l else re.sub(r'("cost": [\d.]+)', r'\1, "preis": %d' % p, l, count=1); l2 = re.sub(r' "takt": [\d.]+,', '', l2); l2 = re.sub(r'("rof": [\d.]+,)', r'\1 "takt": %s,' % TAKT[m[1]], l2, count=1) if m[1] in TAKT else l2; z[k] = l2; n += 1
    t = '\n'.join(z); json.loads(t); open(F, 'w').write(t); fehlt = [u['id'] for u in json.loads(t)['units'] if u['category'] != 'log' and u['id'] not in PREIS]; print(n, 'Preise gesetzt, ohne Eintrag:', fehlt)
if __name__ == '__main__': main()
