"""Massstäbliche Risse (oben und Seite) aus src/data/tankgeo.json.

Aufruf: python3 tools/risse.py <ausgabeordner>
Schreibt pro Fahrzeug eine SVG-Datei und eine Übersicht risse.html.
"""
import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
GEO = json.loads((ROOT / "src/data/tankgeo.json").read_text())
OUT = Path(sys.argv[1] if len(sys.argv) > 1 else "/tmp/risse")

S = 110  # Pixel pro Meter
TH = 0.07  # Kettendicke


def hull2(pts):
    p = sorted(pts)

    def cr(o, a, b):
        return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])

    lo, up = [], []
    for q in p:
        while len(lo) >= 2 and cr(lo[-2], lo[-1], q) <= 0:
            lo.pop()
        lo.append(q)
    for q in reversed(p):
        while len(up) >= 2 and cr(up[-2], up[-1], q) <= 0:
            up.pop()
        up.append(q)
    return lo[:-1] + up[:-1]


def track_loop(r):
    pts = []

    def circ(x, h, rad):
        for k in range(36):
            a = k / 36 * 2 * math.pi
            pts.append((x + math.cos(a) * rad, h + math.sin(a) * rad))

    circ(*r["sprocket"][:2], r["sprocket"][2] + TH)
    circ(*r["idler"][:2], r["idler"][2] + TH)
    for x in r["wheels"]:
        circ(x, r["wheelR"] + TH, r["wheelR"] + TH)
    for x in r["rollers"]:
        circ(x, r["rollerH"], r["rollerR"] + TH)
    return hull2(pts)


def perim(poly):
    return sum(math.dist(poly[i], poly[(i + 1) % len(poly)]) for i in range(len(poly)))


def ground_contact(r):
    """Bodenauflage wie in den US-Heften: von der ersten bis zur letzten Laufrollenachse."""
    return r["wheels"][0] - r["wheels"][-1]


def svg_poly(pts, tx, ty, fill, stroke="#222", sw=1.2, extra=""):
    d = " ".join(f"{tx(x):.1f},{ty(y):.1f}" for x, y in pts)
    return f'<polygon points="{d}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" {extra}/>'


def dim(x0, y0, x1, y1, label, off=0, vertical=False):
    """Masslinie mit Pfeilen und Beschriftung (Bildkoordinaten)."""
    s = []
    if vertical:
        s.append(f'<line x1="{x0}" y1="{y0}" x2="{x1}" y2="{y1}" stroke="#a33" stroke-width="1" marker-start="url(#a)" marker-end="url(#a)"/>')
        s.append(f'<text x="{x0 + 6}" y="{(y0 + y1) / 2 + 4}" fill="#a33" font-size="12">{label}</text>')
    else:
        s.append(f'<line x1="{x0}" y1="{y0}" x2="{x1}" y2="{y1}" stroke="#a33" stroke-width="1" marker-start="url(#a)" marker-end="url(#a)"/>')
        s.append(f'<text x="{(x0 + x1) / 2}" y="{y0 - 4 + off}" fill="#a33" font-size="12" text-anchor="middle">{label}</text>')
    return "\n".join(s)


def turret_plan_world(t):
    return [(t["x"] + x, t["y"] + y) for x, y in t["plan"]]


def draw(key, g):
    q = g["quellen"]
    L, W, H = q["L"], q["W"], q["H"]
    r = g["run"]
    loop = track_loop(r)
    lp = perim(loop)
    gc = ground_contact(r)
    mx, my = 70, 50
    w_px = (L + 2.3) * S + 2 * mx
    # Seitenansicht oben, Draufsicht darunter (gleiche x-Achse)
    side_h = (H + 0.6) * S
    top_h = (W + 0.6) * S
    h_px = side_h + top_h + 3 * my + 70
    X = lambda x: mx + (x + L / 2 + 0.2) * S
    Ys = lambda h: my + side_h - h * S  # Seite: h nach oben
    y0top = my * 2 + side_h + 20
    Yt = lambda y: y0top + (W / 2 + 0.3 + y) * S  # Draufsicht: y nach unten = rechts
    o = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{w_px:.0f}" height="{h_px:.0f}" font-family="Inter,Arial,sans-serif">',
         '<defs><marker id="a" viewBox="0 0 10 10" refX="5" refY="5" markerWidth="6" markerHeight="6" orient="auto-start-reverse"><path d="M0,2 L10,5 L0,8 z" fill="#a33"/></marker></defs>',
         f'<rect width="100%" height="100%" fill="#f6f3ea"/>',
         f'<text x="{mx}" y="28" font-size="20" font-weight="700" fill="#222">{g["name"]}</text>',
         f'<text x="{mx + 330}" y="28" font-size="12" fill="#555">Massstab {S} px = 1 m · Seitenansicht von rechts · Draufsicht (Bug rechts)</text>']
    # Bodenlinie
    o.append(f'<line x1="{X(-L / 2 - 0.3)}" y1="{Ys(0)}" x2="{X(L / 2 + 1.4)}" y2="{Ys(0)}" stroke="#777" stroke-width="1" stroke-dasharray="4 3"/>')
    hull_col, sup_col, trk_col = "#c9c6bd", "#b5b2a8", "#6d6a64"
    # --- Seitenansicht
    o.append(svg_poly(loop, X, Ys, "#8a867e", "#333", 1))
    o.append(svg_poly(g["lower"]["prof"], X, Ys, hull_col))
    f = g["fender"]
    o.append(f'<rect x="{X(f["x0"])}" y="{Ys(f["h"] + 0.02)}" width="{(f["x1"] - f["x0"]) * S}" height="{0.04 * S}" fill="#9d9a92" stroke="#333" stroke-width="0.8"/>')
    for b in g["upper"]:
        o.append(svg_poly(b["prof"], X, Ys, sup_col))
    for x in r["wheels"]:
        o.append(f'<circle cx="{X(x)}" cy="{Ys(r["wheelR"] + TH)}" r="{r["wheelR"] * S}" fill="#4a4844" stroke="#222"/>')
        o.append(f'<circle cx="{X(x)}" cy="{Ys(r["wheelR"] + TH)}" r="{r["wheelR"] * S * 0.75}" fill="#a29f97" stroke="#222" stroke-width="0.6"/>')
    for x in r["rollers"]:
        o.append(f'<circle cx="{X(x)}" cy="{Ys(r["rollerH"])}" r="{r["rollerR"] * S}" fill="#4a4844" stroke="#222"/>')
    for nm in ("sprocket", "idler"):
        x, h, rad = r[nm]
        o.append(f'<circle cx="{X(x)}" cy="{Ys(h)}" r="{rad * S}" fill="#a29f97" stroke="#222" stroke-width="1.2"/>')
        o.append(f'<circle cx="{X(x)}" cy="{Ys(h)}" r="{rad * S * 0.3}" fill="#6d6a64"/>')
    if "girder" in r:
        x0, x1, h = r["girder"]
        o.append(f'<rect x="{X(x0)}" y="{Ys(h + 0.06)}" width="{(x1 - x0) * S}" height="{0.12 * S}" fill="#8d8a82" stroke="#222"/>')
    t = g.get("turret")
    if t:
        xs = [t["x"] + p[0] for p in t["plan"]]
        tx0, tx1 = min(xs), max(xs)
        cxm = (tx0 + tx1) / 2
        k = t["top"]
        prof = [(tx0, t["z"]), (tx1, t["z"]), (cxm + (tx1 - cxm) * k, t["z"] + t["h"]), (cxm + (tx0 - cxm) * k, t["z"] + t["h"])]
        o.append(svg_poly(prof, X, Ys, "#bdbab0"))
        gun = t["gun"]
        gz = t["z"] + gun["z"]
        o.append(f'<line x1="{X(tx1)}" y1="{Ys(gz)}" x2="{X(tx1 + gun["len"])}" y2="{Ys(gz)}" stroke="#333" stroke-width="{max(2, gun["bore"] * S)}"/>')
        if "cupola" in t:
            c = t["cupola"]
            cx = t["x"] + c["x"]
            o.append(f'<rect x="{X(cx - c["r"])}" y="{Ys(t["z"] + t["h"] + c["h"])}" width="{2 * c["r"] * S}" height="{c["h"] * S}" fill="#bdbab0" stroke="#222"/>')
    for hd in g.get("hoods", []):
        x, y, rad, hh = hd
        top = max(p[1] for p in g["upper"][0]["prof"])
        o.append(f'<rect x="{X(x - rad)}" y="{Ys(top + hh)}" width="{2 * rad * S}" height="{hh * S}" rx="6" fill="#bdbab0" stroke="#222"/>')
    if "bowGun" in g:
        bg = g["bowGun"]
        hh = (g["front"]["h0"] + g["front"]["h1"]) / 2
        o.append(f'<line x1="{X(g["front"]["x"])}" y1="{Ys(hh)}" x2="{X(g["front"]["x"] + bg["len"])}" y2="{Ys(hh)}" stroke="#333" stroke-width="3"/>')
    # Masse Seite
    o.append(dim(X(-L / 2), Ys(-0.25), X(L / 2), Ys(-0.25), f"Länge {L:.2f} m", off=40))
    o.append(dim(X(L / 2 + 1.3), Ys(0), X(L / 2 + 1.3), Ys(H), f"Höhe {H:.2f} m", vertical=True))
    gcx0, gcx1 = r["wheels"][-1], r["wheels"][0]
    if "bodenauflage" in q:
        o.append(dim(X(gcx1 - q["bodenauflage"]), Ys(-0.08), X(gcx1), Ys(-0.08), f"Bodenauflage {q['bodenauflage']:.2f} m (Quelle)", off=26))
    # --- Draufsicht
    tcy = r["tc"] / 2
    lx0, lx1 = min(p[0] for p in loop), max(p[0] for p in loop)
    for s in (-1, 1):
        y_in, y_out = s * (tcy - r["w"] / 2), s * (tcy + r["w"] / 2)
        o.append(f'<rect x="{X(lx0)}" y="{Yt(min(y_in, y_out))}" width="{(lx1 - lx0) * S}" height="{r["w"] * S}" fill="{trk_col}" stroke="#222"/>')
        # Kotflügel
        fo = s * max(tcy + r["w"] / 2 + 0.02, W / 2)
        o.append(f'<rect x="{X(f["x0"])}" y="{Yt(min(y_in, fo))}" width="{(f["x1"] - f["x0"]) * S}" height="{abs(fo - y_in) * S}" fill="#9d9a92" fill-opacity="0.55" stroke="#333" stroke-width="0.7"/>')
    lo = g["lower"]
    lxs = [p[0] for p in lo["prof"]]
    o.append(f'<rect x="{X(min(lxs))}" y="{Yt(-lo["hw"])}" width="{(max(lxs) - min(lxs)) * S}" height="{2 * lo["hw"] * S}" fill="{hull_col}" stroke="#222"/>')
    for b in g["upper"]:
        bx = [p[0] for p in b["prof"]]
        o.append(f'<rect x="{X(min(bx))}" y="{Yt(-b["hw"])}" width="{(max(bx) - min(bx)) * S}" height="{2 * b["hw"] * S}" fill="{sup_col}" stroke="#222"/>')
        o.append(f'<text x="{X((min(bx) + max(bx)) / 2)}" y="{Yt(b["hw"]) - 4}" font-size="10" fill="#444" text-anchor="middle">{b["name"]}</text>')
    if t:
        tw = turret_plan_world(t)
        o.append(svg_poly(tw, X, Yt, "#bdbab0", "#111", 1.4))
        k = t["top"]
        cx, cy = t["x"], t["y"]
        o.append(svg_poly([(cx + (x - cx) * k, cy + (y - cy) * k) for x, y in tw], X, Yt, "none", "#555", 0.8, 'stroke-dasharray="3 2"'))
        front = max(p[0] for p in t["plan"])
        gun = t["gun"]
        o.append(f'<line x1="{X(cx + front)}" y1="{Yt(cy)}" x2="{X(cx + front + gun["len"])}" y2="{Yt(cy)}" stroke="#222" stroke-width="{max(2, gun["bore"] * S)}"/>')
        if "cupola" in t:
            c = t["cupola"]
            o.append(f'<circle cx="{X(cx + c["x"])}" cy="{Yt(cy + c["y"])}" r="{c["r"] * S}" fill="#a9a69c" stroke="#111"/>')
        o.append(f'<circle cx="{X(cx)}" cy="{Yt(cy)}" r="3" fill="#a33"/>')
    for hd in g.get("hoods", []):
        x, y, rad, hh = hd
        o.append(f'<circle cx="{X(x)}" cy="{Yt(y)}" r="{rad * S}" fill="#bdbab0" stroke="#111"/>')
    # Masse Draufsicht
    o.append(dim(X(L / 2 + 0.35), Yt(-W / 2), X(L / 2 + 0.35), Yt(W / 2), f"Breite {W:.2f} m", vertical=True))
    o.append(dim(X(L / 2 + 1.25), Yt(-tcy), X(L / 2 + 1.25), Yt(tcy), f"Spur {r['tc']:.2f} m", vertical=True))
    # Prüfwerte
    info = [f"Kettenumlauf im Modell: {lp:.2f} m"]
    if "glieder" in q and "teilung" in q:
        soll = q["glieder"] * q["teilung"]
        info.append(f"Soll aus Quelle ({q['glieder']} × {q['teilung'] * 1000:.0f} mm): {soll:.2f} m → Abweichung {100 * (lp - soll) / soll:+.1f} %")
    info.append(f"Bodenauflage im Modell: {gc:.2f} m" + (f" (Quelle {q['bodenauflage']:.2f} m)" if "bodenauflage" in q else ""))
    hmax = max([p[1] for b in g["upper"] for p in b["prof"]] + ([t["z"] + t["h"] + t.get("cupola", {}).get("h", 0)] if t else []) + [max(p[1] for p in g["upper"][0]["prof"]) + max([hd[3] for hd in g.get("hoods", [])] or [0])])
    info.append(f"Höhe im Modell: {hmax:.2f} m (Quelle {H:.2f} m)")
    for i, line in enumerate(info):
        o.append(f'<text x="{mx}" y="{h_px - 52 + i * 15}" font-size="12" fill="#333">{line}</text>')
    o.append("</svg>")
    (OUT / f"{key}.svg").write_text("\n".join(o))
    return {"key": key, "loop": lp, "contact": gc, "h": hmax, "w": w_px, "hpx": h_px}


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    res = [draw(k, v) for k, v in GEO.items() if not k.startswith("_")]
    html = ["<!doctype html><meta charset=utf-8><body style='margin:0;background:#ddd'>"]
    for r in res:
        html.append(f"<div style='margin:8px;display:inline-block'><img src='{r['key']}.svg'></div>")
    (OUT / "risse.html").write_text("\n".join(html))
    for r in res:
        print(f"{r['key']:10s} Umlauf {r['loop']:.2f} m  Bodenauflage {r['contact']:.2f} m  Höhe {r['h']:.2f} m")


if __name__ == "__main__":
    main()
