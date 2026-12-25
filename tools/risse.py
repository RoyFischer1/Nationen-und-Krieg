"""Massstäbliche Risse (oben und Seite) aus src/data/vehiclegeo.json.

Aufruf: python3 tools/risse.py <ausgabeordner>
Schreibt pro Fahrzeug eine SVG-Datei und eine Übersicht risse.html.
"""
import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
GEO = json.loads((ROOT / "src/data/vehiclegeo.json").read_text())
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



COLS = {"body": "#b5b2a8", "dark": "#77746c", "metal": "#8d8a82", "rust": "#9a7f6a", "rubber": "#4a4844", "wood": "#a8916e", "canvas": "#c4bf9c", "glass": "#7f8c96", "lamp": "#9b9b94"}


def part_side(p, X, Ys):
    c = COLS.get(p.get("c", "body"), "#b5b2a8")
    if p["t"] == "box":
        return f'<rect x="{X(p["x"][0])}" y="{Ys(p["h"][1])}" width="{(p["x"][1] - p["x"][0]) * S}" height="{(p["h"][1] - p["h"][0]) * S}" fill="{c}" stroke="#222" stroke-width="0.8"/>'
    if p["t"] == "prof":
        return svg_poly(p["prof"], X, Ys, c, "#222", 0.8)
    if p["t"] == "cyly":
        return f'<circle cx="{X(p["x"])}" cy="{Ys(p["h"])}" r="{p["r"] * S}" fill="{c}" stroke="#222" stroke-width="0.8"/>'
    return ""


def part_top(p, X, Yt):
    c = COLS.get(p.get("c", "body"), "#b5b2a8")
    if p["t"] in ("box", "hatch", "grill"):
        dash = ' stroke-dasharray="3 2"' if p["t"] != "box" else ""
        fill = c if p["t"] == "box" else "none"
        return f'<rect x="{X(p["x"][0])}" y="{Yt(p["y"][0])}" width="{(p["x"][1] - p["x"][0]) * S}" height="{(p["y"][1] - p["y"][0]) * S}" fill="{fill}" stroke="#222" stroke-width="0.8"{dash}/>'
    if p["t"] == "prof":
        xs = [q[0] for q in p["prof"]]
        return f'<rect x="{X(min(xs))}" y="{Yt(p["y"][0])}" width="{(max(xs) - min(xs)) * S}" height="{(p["y"][1] - p["y"][0]) * S}" fill="{c}" stroke="#222" stroke-width="0.8"/>'
    if p["t"] == "cyly":
        return f'<rect x="{X(p["x"] - p["r"])}" y="{Yt(p["y"][0])}" width="{2 * p["r"] * S}" height="{(p["y"][1] - p["y"][0]) * S}" fill="{c}" stroke="#222" stroke-width="0.8"/>'
    return ""


def draw_turret(t, o, X, Ys, Yt):
    xs = [t["x"] + p[0] for p in t["plan"]]
    tx0, tx1 = min(xs), max(xs)
    cxm = (tx0 + tx1) / 2
    k = t["top"]
    prof = [(tx0, t["z"]), (tx1, t["z"]), (cxm + (tx1 - cxm) * k, t["z"] + t["h"]), (cxm + (tx0 - cxm) * k, t["z"] + t["h"])]
    o.append(svg_poly(prof, X, Ys, "#bdbab0"))
    gun = t["gun"]
    gz = t["z"] + gun["z"]
    o.append(f'<line x1="{X(tx1)}" y1="{Ys(gz)}" x2="{X(tx1 + gun["len"])}" y2="{Ys(gz)}" stroke="#333" stroke-width="{max(2, gun["bore"] * S)}"/>')
    if gun.get("sleeve"):
        o.append(f'<rect x="{X(tx1 + 0.08)}" y="{Ys(gz + gun["sleeve"][1])}" width="{gun["sleeve"][0] * S}" height="{2 * gun["sleeve"][1] * S}" fill="#9d9a92" stroke="#222"/>')
    if "cupola" in t:
        c = t["cupola"]
        cx = t["x"] + c["x"]
        o.append(f'<rect x="{X(cx - c["r"])}" y="{Ys(t["z"] + t["h"] + c["h"])}" width="{2 * c["r"] * S}" height="{c["h"] * S}" fill="#bdbab0" stroke="#222"/>')
    if t.get("screen"):
        top = t["z"] + t["h"]
        o.append(svg_poly([(tx0 * 0.85 + cxm * 0.15, top), (tx1 * 0.85 + cxm * 0.15, top), (tx1 * 0.7, top + t["screen"]), (tx0 * 0.7, top + t["screen"])], X, Ys, "none", "#333", 1, 'stroke-dasharray="2 2"'))
    if t.get("dome"):
        o.append(f'<rect x="{X(cxm - (tx1 - cxm) * k * 0.6)}" y="{Ys(t["z"] + t["h"] + t["dome"])}" width="{(tx1 - cxm) * k * 1.2 * S}" height="{t["dome"] * S}" fill="#bdbab0" stroke="#222"/>')
    tw = turret_plan_world(t)
    o.append(svg_poly(tw, X, Yt, "#1c1b18" if t.get("open") else "#bdbab0", "#111", 1.4))
    cx, cy = t["x"], t["y"]
    o.append(svg_poly([(cx + (x - cx) * k, cy + (y - cy) * k) for x, y in tw], X, Yt, "none", "#999" if t.get("open") else "#555", 0.8, 'stroke-dasharray="3 2"'))
    front = max(p[0] for p in t["plan"])
    o.append(f'<line x1="{X(cx + front)}" y1="{Yt(cy)}" x2="{X(cx + front + gun["len"])}" y2="{Yt(cy)}" stroke="#222" stroke-width="{max(2, gun["bore"] * S)}"/>')
    if "cupola" in t:
        c = t["cupola"]
        o.append(f'<circle cx="{X(cx + c["x"])}" cy="{Yt(cy + c["y"])}" r="{c["r"] * S}" fill="#a9a69c" stroke="#111"/>')
    o.append(f'<circle cx="{X(cx)}" cy="{Yt(cy)}" r="3" fill="#a33"/>')
    return t["z"] + t["h"] + max(t.get("cupola", {}).get("h", 0), t.get("screen", 0) or 0, t.get("dome", 0) or 0)


def draw_wheeled(key, g):
    q = g["quellen"]
    est = g.get("est", {})
    L, W, H = q.get("L", est.get("L")), q.get("W", est.get("W")), q.get("H", est.get("H"))
    wh = g["wheels"]
    mx, my = 70, 50
    hmax_all = max([p[1] for b in g["blocks"] for p in b["prof"]] + [H])
    t = g.get("turret")
    if t:
        hmax_all = max(hmax_all, t["z"] + t["h"] + (t.get("screen") or 0) + (t.get("dome") or 0))
    w_px = (L + 2.3) * S + 2 * mx
    side_h = (hmax_all + 0.6) * S
    top_h = (W + 0.6) * S
    end_h = (H + 1.2) * S
    h_px = side_h + top_h + end_h + 4 * my + 90
    X = lambda x: mx + (x + L / 2 + 0.2) * S
    Ys = lambda h: my + side_h - h * S
    y0top = my * 2 + side_h + 20
    Yt = lambda y: y0top + (W / 2 + 0.3 + y) * S
    o = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{w_px:.0f}" height="{h_px:.0f}" font-family="Inter,Arial,sans-serif">',
         '<defs><marker id="a" viewBox="0 0 10 10" refX="5" refY="5" markerWidth="6" markerHeight="6" orient="auto-start-reverse"><path d="M0,2 L10,5 L0,8 z" fill="#a33"/></marker></defs>',
         '<rect width="100%" height="100%" fill="#f6f3ea"/>',
         f'<text x="{mx}" y="28" font-size="20" font-weight="700" fill="#222">{g["name"]}</text>',
         f'<text x="{mx + 330}" y="28" font-size="12" fill="#555">Massstab {S} px = 1 m · Seitenansicht von rechts · Draufsicht (Bug rechts)</text>']
    o.append(f'<line x1="{X(-L / 2 - 0.3)}" y1="{Ys(0)}" x2="{X(L / 2 + 1.4)}" y2="{Ys(0)}" stroke="#777" stroke-width="1" stroke-dasharray="4 3"/>')
    for b in g["blocks"]:
        o.append(svg_poly(b["prof"], X, Ys, COLS.get(b.get("c", "body"))))
    for x in wh["axles"] + [p[0] for p in wh.get("list", [])]:
        o.append(f'<circle cx="{X(x)}" cy="{Ys(wh["r"])}" r="{wh["r"] * S}" fill="#4a4844" stroke="#222"/>')
        o.append(f'<circle cx="{X(x)}" cy="{Ys(wh["r"])}" r="{wh["r"] * S * 0.6}" fill="#a29f97" stroke="#222" stroke-width="0.6"/>')
    for p in g.get("parts", []):
        if p["t"] != "box" or p["y"][1] > 0:
            o.append(part_side(p, X, Ys))
    top_t = draw_turret(t, o, X, Ys, Yt) if t else 0
    # Draufsicht
    for i, x in enumerate(wh["axles"]):
        for s in (-1, 1):
            for k in ([0, 1] if wh["dual"][i] else [0]):
                yc = s * (wh["gauge"] / 2 - k * wh["w"] * 1.05)
                o.append(f'<rect x="{X(x - wh["r"])}" y="{Yt(yc - wh["w"] / 2)}" width="{2 * wh["r"] * S}" height="{wh["w"] * S}" fill="#4a4844" stroke="#222"/>')
    for x, yc in wh.get("list", []):
        o.append(f'<rect x="{X(x - wh["r"])}" y="{Yt(yc - wh["w"] / 2)}" width="{2 * wh["r"] * S}" height="{wh["w"] * S}" fill="#4a4844" stroke="#222"/>')
    for b in g["blocks"]:
        bx = [p[0] for p in b["prof"]]
        hw = max(b["hw"], b.get("top", 0))
        y0b, y1b = b.get("y", [-hw, hw])
        o.append(f'<rect x="{X(min(bx))}" y="{Yt(y0b)}" width="{(max(bx) - min(bx)) * S}" height="{(y1b - y0b) * S}" fill="{COLS.get(b.get("c", "body"))}" fill-opacity="0.85" stroke="#222"/>')
        if "top" in b:
            tw_ = b["top"] if b["top"] < b["hw"] else b["hw"]
            o.append(f'<rect x="{X(min(bx))}" y="{Yt(-tw_)}" width="{(max(bx) - min(bx)) * S}" height="{2 * tw_ * S}" fill="none" stroke="#555" stroke-dasharray="3 2"/>')
    for p in g.get("parts", []):
        o.append(part_top(p, X, Yt))
    if t:
        tw = turret_plan_world(t)
        o.append(svg_poly(tw, X, Yt, "#1c1b18" if t.get("open") else "#bdbab0", "#111", 1.4))
    o.append(dim(X(-L / 2), Ys(-0.25), X(L / 2), Ys(-0.25), f"Länge {L:.2f} m", off=40))
    o.append(dim(X(L / 2 + 1.3), Ys(0), X(L / 2 + 1.3), Ys(H), f"Höhe {H:.2f} m", vertical=True))
    o.append(dim(X(L / 2 + 0.35), Yt(-W / 2), X(L / 2 + 0.35), Yt(W / 2), f"Breite {W:.2f} m", vertical=True))
    if len(wh["axles"]) == 2:
        rs = wh["axles"][0] - wh["axles"][1]
        o.append(dim(X(wh["axles"][1]), Ys(-0.08), X(wh["axles"][0]), Ys(-0.08), f"Radstand {rs:.2f} m" + (" (Quelle)" if "radstand" in q else " (geschätzt)"), off=26))
    hm = max([p[1] for b in g["blocks"] for p in b["prof"]] + [top_t])
    info = [f"Höhe im Modell: {hm:.2f} m (" + (f"Quelle {q['H']:.2f} m" if "H" in q else "geschätzt") + ")"]
    for k2, v in q.items():
        if k2.startswith("_"):
            info.append("Hinweis: " + str(v))
    Hm_end = max(H, hmax if "hmax" in dir() else H) + 0.5
    ey = y0top + top_h + my + 10
    o += end_view(g, False, mx, ey, W, H + 0.5)
    o += end_view(g, True, mx + (W + 1.4) * S, ey, W, H + 0.5)
    for i, line in enumerate(info):
        o.append(f'<text x="{mx}" y="{h_px - 52 + i * 15}" font-size="12" fill="#333">{line}</text>')
    o.append("</svg>")
    (OUT / f"{key}.svg").write_text("\n".join(o))
    return {"key": key, "loop": 0, "contact": 0, "h": hm, "w": w_px, "hpx": h_px}



def end_view(g, rear, ox, oy, W, Hm):
    """Ansicht von vorn (rear=False) oder hinten. Vorn erscheint die rechte Fahrzeugseite links im Bild."""
    Yv = (lambda y: ox + (W / 2 + 0.3 + y) * S) if rear else (lambda y: ox + (W / 2 + 0.3 - y) * S)
    Hv = lambda h: oy + (Hm + 0.3 - h) * S
    el = []  # (x-Lage für die Reihenfolge, svg)

    def rect(y0, y1, h0, h1, fill, sw=1.0, extra=""):
        a, b = sorted((Yv(y0), Yv(y1)))
        return f'<rect x="{a:.1f}" y="{Hv(h1):.1f}" width="{b - a:.1f}" height="{(h1 - h0) * S:.1f}" fill="{fill}" stroke="#222" stroke-width="{sw}" {extra}/>'

    def trap(y0b, y1b, y0t, y1t, h0, h1, fill):
        pts = [(Yv(y0b), Hv(h0)), (Yv(y1b), Hv(h0)), (Yv(y1t), Hv(h1)), (Yv(y0t), Hv(h1))]
        return '<polygon points="' + " ".join(f"{x:.1f},{y:.1f}" for x, y in pts) + f'" fill="{fill}" stroke="#222" stroke-width="1"/>'

    sgn = -1 if rear else 1
    if g.get("type") == "wheeled":
        wh = g["wheels"]
        for i, x in enumerate(wh["axles"]):
            for sd in (-1, 1):
                for k in ([0, 1] if wh["dual"][i] else [0]):
                    yc = sd * (wh["gauge"] / 2 - k * wh["w"] * 1.05)
                    el.append((x * sgn - 5, rect(yc - wh["w"] / 2, yc + wh["w"] / 2, 0, 2 * wh["r"], "#4a4844")))
        blocks = g["blocks"]
    else:
        r = g["run"]
        top = max(r["sprocket"][1] + r["sprocket"][2], r["idler"][1] + r["idler"][2], r["rollerH"] + r["rollerR"]) + TH
        for sd in (-1, 1):
            yc = sd * r["tc"] / 2
            el.append((-5, rect(yc - r["w"] / 2, yc + r["w"] / 2, 0, top, "#6d6a64")))
        blocks = [g["lower"]] + g["upper"]
        f = g["fender"]
        fo = max(r["tc"] / 2 + r["w"] / 2 + 0.02, W / 2)
        for sd in (-1, 1):
            el.append((-1, rect(sd * g["lower"]["hw"], sd * fo, f["h"] - 0.03, f["h"] + 0.01, "#9d9a92", 0.8)))
    for b in blocks:
        hs = [p[1] for p in b["prof"]]
        xs = [p[0] for p in b["prof"]]
        xk = (max(xs) if not rear else -min(xs)) - 3
        hw0, hw1 = b["hw"], b.get("top", b["hw"])
        el.append((xk, trap(-hw0, hw0, -hw1, hw1, min(hs), max(hs), COLS.get(b.get("c", "body"), "#b5b2a8"))))
    for p in g.get("parts", []):
        c = COLS.get(p.get("c", "body"), "#b5b2a8")
        if p["t"] == "box":
            xk = (p["x"][1] if not rear else -p["x"][0])
            el.append((xk, rect(p["y"][0], p["y"][1], p["h"][0], p["h"][1], c, 0.7)))
        elif p["t"] == "cyly":
            xk = (p["x"] if not rear else -p["x"])
            el.append((xk, rect(p["y"][0], p["y"][1], p["h"] - p["r"], p["h"] + p["r"], c, 0.7)))
        elif p["t"] == "prof":
            hs = [q[1] for q in p["prof"]]
            xs = [q[0] for q in p["prof"]]
            xk = (max(xs) if not rear else -min(xs))
            el.append((xk, rect(p["y"][0], p["y"][1], min(hs), max(hs), c, 0.7)))
    for hd in g.get("hoods", []):
        x, y, rad, hh = hd
        topb = max(q[1] for q in g["upper"][0]["prof"])
        el.append((x * sgn, rect(y - rad, y + rad, topb, topb + hh, "#bdbab0")))
    t = g.get("turret")
    if t:
        ys = [q[1] for q in t["plan"]]
        k = t["top"]
        cy = t["y"]
        y0, y1 = cy + min(ys), cy + max(ys)
        m = (y0 + y1) / 2
        tx = t["x"] + max(q[0] for q in t["plan"])
        el.append((tx * sgn + 2, trap(y0, y1, m + (y0 - m) * k, m + (y1 - m) * k, t["z"], t["z"] + t["h"], "#1c1b18" if t.get("open") else "#bdbab0")))
        if "cupola" in t:
            c = t["cupola"]
            el.append((tx * sgn + 2.1, rect(cy + c["y"] - c["r"], cy + c["y"] + c["r"], t["z"] + t["h"], t["z"] + t["h"] + c["h"], "#bdbab0")))
        if t.get("screen"):
            ztop = t["z"] + t["h"]
            pts = [(Yv(m + (y0 - m) * k), Hv(ztop)), (Yv(m), Hv(ztop + t["screen"])), (Yv(m + (y1 - m) * k), Hv(ztop))]
            el.append((tx * sgn + 2.2, '<polyline points="' + " ".join(f"{a:.1f},{b:.1f}" for a, b in pts) + '" fill="none" stroke="#333" stroke-dasharray="2 2"/>'))
        if not rear:
            gun = t["gun"]
            gz = t["z"] + gun["z"]
            if gun.get("sleeve"):
                el.append((9, f'<circle cx="{Yv(cy):.1f}" cy="{Hv(gz):.1f}" r="{gun["sleeve"][1] * S:.1f}" fill="#9d9a92" stroke="#222"/>'))
            el.append((10, f'<circle cx="{Yv(cy):.1f}" cy="{Hv(gz):.1f}" r="{max(2, gun["bore"] / 2 * S):.1f}" fill="#222"/>'))
    el.sort(key=lambda e: e[0])
    out = [e[1] for e in el]
    out.append(f'<line x1="{Yv(-W / 2 - 0.25):.1f}" y1="{Hv(0):.1f}" x2="{Yv(W / 2 + 0.25):.1f}" y2="{Hv(0):.1f}" stroke="#777" stroke-dasharray="4 3"/>')
    out.append(f'<text x="{ox}" y="{oy - 6}" font-size="13" fill="#333">{"Heck" if rear else "Front"}</text>')
    return out


def head(o, mx, title, w_px, h_px, note):
    o += [f'<svg xmlns="http://www.w3.org/2000/svg" width="{w_px:.0f}" height="{h_px:.0f}" font-family="Inter,Arial,sans-serif">',
          '<defs><marker id="a" viewBox="0 0 10 10" refX="5" refY="5" markerWidth="6" markerHeight="6" orient="auto-start-reverse"><path d="M0,2 L10,5 L0,8 z" fill="#a33"/></marker></defs>',
          '<rect width="100%" height="100%" fill="#f6f3ea"/>',
          f'<text x="{mx}" y="28" font-size="20" font-weight="700" fill="#222">{title}</text>',
          f'<text x="{mx}" y="46" font-size="12" fill="#555">{note}</text>']


def info_lines(o, g, h_px, mx, extra=()):
    lines = list(extra)
    for k2, v in g.get("quellen", {}).items():
        if k2.startswith("_"):
            lines.append("Hinweis: " + str(v))
        else:
            lines.append(f"Quelle {k2}: {v}")
    for k2, v in g.get("est", {}).items():
        lines.append(f"geschätzt {k2}: {v}")
    for i, line in enumerate(lines):
        o.append(f'<text x="{mx}" y="{h_px - 16 - (len(lines) - 1 - i) * 15}" font-size="12" fill="#333">{line}</text>')


def draw_gun(key, g):
    """Geschütz: Seitenansicht, Draufsicht in Feuerstellung, Frontansicht."""
    Wd, B, TR, SH = g["wheels"], g["barrel"], g["trail"], g["shield"]
    xmin = TR["x0"] - TR["len"] - 0.2
    xmax = B["x0"] + B["len"] + 0.2
    L = xmax - xmin
    Hs = max(p[1] for p in SH["prof"])
    Wt = max(Wd["y"] + Wd["w"] / 2, TR.get("spread", 0.3) + 0.2) * 2
    mx, my = 70, 70
    side_h, top_h, end_h = (Hs + 0.5) * S, (Wt + 0.5) * S, (Hs + 0.5) * S
    w_px = max((L + 1.6) * S + 2 * mx, 900)
    h_px = side_h + top_h + end_h + 3 * my + 120
    X = lambda x: mx + (x - xmin) * S
    Ys = lambda h: my + side_h - h * S
    y0t = my * 2 + side_h
    Yt = lambda y: y0t + (Wt / 2 + 0.25 + y) * S
    o = []
    head(o, mx, g["name"], w_px, h_px, f"Massstab {S} px = 1 m · oben Seitenansicht von rechts, Mitte Draufsicht in Feuerstellung, unten Front · Mündung rechts")
    o.append(f'<line x1="{X(xmin)}" y1="{Ys(0)}" x2="{X(xmax)}" y2="{Ys(0)}" stroke="#777" stroke-dasharray="4 3"/>')
    # Seite: Holm, Schild (Kante), Rohr, Rad
    h0 = g["axle"]["h"] * 0.9
    L2 = TR["len"]
    o.append(svg_poly([(TR["x0"], h0 + TR["t"] / 2), (TR["x0"] - L2, TR["t"]), (TR["x0"] - L2, 0), (TR["x0"], h0 - TR["t"] / 2)], X, Ys, COLS["dark"]))
    if TR.get("spade"):
        o.append(svg_poly([(TR["x0"] - L2 - 0.05, 0), (TR["x0"] - L2 + 0.08, 0), (TR["x0"] - L2 + 0.08, 0.3), (TR["x0"] - L2 - 0.05, 0.3)], X, Ys, COLS["metal"]))
    c0, c1, cr = B["cradle"]
    o.append(svg_poly([(c0, B["h"] - B["od"] * 0.6 - cr * 0.8), (c1, B["h"] - B["od"] * 0.6 - cr * 0.8), (c1, B["h"] - B["od"] * 0.6 + cr * 0.8), (c0, B["h"] - B["od"] * 0.6 + cr * 0.8)], X, Ys, COLS["dark"]))
    o.append(svg_poly([(B["x0"], B["h"] - B["od"] / 2), (B["x0"] + B["len"], B["h"] - B["od"] / 2), (B["x0"] + B["len"], B["h"] + B["od"] / 2), (B["x0"], B["h"] + B["od"] / 2)], X, Ys, COLS["metal"]))
    hmin = min(p[1] for p in SH["prof"])
    o.append(f'<line x1="{X(SH["x"])}" y1="{Ys(hmin)}" x2="{X(SH["x"] - SH["lean"] * (Hs - hmin))}" y2="{Ys(Hs)}" stroke="#222" stroke-width="5"/>')
    o.append(f'<circle cx="{X(0)}" cy="{Ys(Wd["r"])}" r="{Wd["r"] * S}" fill="{COLS["wood"] if Wd["spokes"] else COLS["rubber"]}" stroke="#222"/>')
    for k in range(Wd["spokes"]):
        a = k / Wd["spokes"] * 2 * math.pi
        o.append(f'<line x1="{X(0)}" y1="{Ys(Wd["r"])}" x2="{X(math.cos(a) * Wd["r"] * 0.88)}" y2="{Ys(Wd["r"] + math.sin(a) * Wd["r"] * 0.88)}" stroke="#5a4a32" stroke-width="2"/>')
    o.append(dim(X(B["x0"]), Ys(B["h"]) - 18, X(B["x0"] + B["len"]), Ys(B["h"]) - 18, f"Rohr {B['len']:.3f} m (L/{B['len'] / B['bore']:.0f})"))
    o.append(dim(X(xmax) + 10, Ys(0), X(xmax) + 10, Ys(Hs), f"Höhe {Hs:.2f} m", vertical=True))
    o.append(dim(X(TR["x0"] - L2), Ys(-0.2), X(B["x0"] + B["len"]), Ys(-0.2), f"Länge {B['x0'] + B['len'] - TR['x0'] + L2:.2f} m", off=34))
    # Draufsicht
    for s_ in (-1, 1):
        ey = s_ * TR.get("spread", 0)
        if TR["kind"] == "split":
            dx, dy = -L2, ey - s_ * 0.12
            ln = math.hypot(dx, dy)
            nx, ny = -dy / ln * TR["w"] / 2, dx / ln * TR["w"] / 2
            o.append(svg_poly([(TR["x0"] - nx, s_ * 0.12 - ny), (TR["x0"] - L2 - nx, ey - ny), (TR["x0"] - L2 + nx, ey + ny), (TR["x0"] + nx, s_ * 0.12 + ny)], X, Yt, COLS["dark"]))
        o.append(f'<rect x="{X(-Wd["r"])}" y="{Yt(s_ * Wd["y"] - Wd["w"] / 2)}" width="{2 * Wd["r"] * S}" height="{Wd["w"] * S}" fill="#4a4844" stroke="#222"/>')
    if TR["kind"] != "split":
        o.append(svg_poly([(TR["x0"], -TR["w"] / 2), (TR["x0"] - L2, -TR["w"] / 2), (TR["x0"] - L2, TR["w"] / 2), (TR["x0"], TR["w"] / 2)], X, Yt, COLS["dark"]))
    o.append(f'<rect x="{X(-0.05)}" y="{Yt(-Wd["y"])}" width="{0.1 * S}" height="{2 * Wd["y"] * S}" fill="{COLS["metal"]}" stroke="#222"/>')
    ys = [p[0] for p in SH["prof"]]
    o.append(f'<rect x="{X(SH["x"] - SH["lean"] * (Hs - hmin))}" y="{Yt(min(ys))}" width="{max(3, SH["lean"] * (Hs - hmin) * S)}" height="{(max(ys) - min(ys)) * S}" fill="#444" stroke="#222"/>')
    o.append(f'<rect x="{X(B["x0"])}" y="{Yt(-B["od"] / 2)}" width="{B["len"] * S}" height="{B["od"] * S}" fill="{COLS["metal"]}" stroke="#222"/>')
    o.append(dim(X(xmax) + 10, Yt(-Wt / 2), X(xmax) + 10, Yt(Wt / 2), f"Spreizung {Wt:.2f} m", vertical=True))
    # Front
    ox = mx + 1.2 * S
    ey0 = y0t + top_h + my
    F = lambda y: ox + (y + Wt / 2) * S
    Ye = lambda h: ey0 + (Hs + 0.2) * S - h * S
    for s_ in (-1, 1):
        o.append(f'<rect x="{F(s_ * Wd["y"] - Wd["w"] / 2)}" y="{Ye(2 * Wd["r"])}" width="{Wd["w"] * S}" height="{2 * Wd["r"] * S}" fill="#4a4844" stroke="#222"/>')
    o.append(svg_poly(SH["prof"], F, Ye, COLS["body"]))
    o.append(f'<circle cx="{F(0)}" cy="{Ye(B["h"])}" r="{max(2, B["od"] / 2 * S)}" fill="#333" stroke="#111"/>')
    o.append(dim(F(min(ys)), Ye(-0.15), F(max(ys)), Ye(-0.15), f"Schild {max(ys) - min(ys):.2f} m", off=30))
    info_lines(o, g, h_px, ox + (Wt + 0.6) * S)
    o.append("</svg>")
    (OUT / f"{key}.svg").write_text("\n".join(o))
    return {"key": key, "loop": 0, "contact": 0, "h": Hs, "w": w_px, "hpx": h_px}


def draw_mortar(key, g):
    Bp, T_, Bi = g["base"], g["tube"], g["bipod"]
    a = math.radians(T_["angle"])
    top = (math.cos(a) * T_["len"], Bp["t"] + math.sin(a) * T_["len"])
    at = (top[0] * Bi["at"], Bp["t"] + (top[1] - Bp["t"]) * Bi["at"])
    mx, my = 70, 70
    w_px, h_px = 900, (top[1] + 0.4) * S + (2 * Bi["spread"] + 0.5) * S + 3 * my + 80
    X = lambda x: mx + 200 + (x + 0.5) * S
    Ys = lambda h: my + (top[1] + 0.3) * S - h * S
    y0t = my * 2 + (top[1] + 0.3) * S
    Yt = lambda y: y0t + (Bi["spread"] + 0.25 + y) * S
    o = []
    head(o, mx, g["name"], w_px, h_px, f"Massstab {S} px = 1 m · Seitenansicht, darunter Draufsicht · Rohr unter {T_['angle']}°")
    o.append(f'<line x1="{X(-0.5)}" y1="{Ys(0)}" x2="{X(1.4)}" y2="{Ys(0)}" stroke="#777" stroke-dasharray="4 3"/>')
    o.append(svg_poly([(-Bp["l"] / 2, 0), (Bp["l"] / 2, 0), (Bp["l"] / 2, Bp["t"]), (-Bp["l"] / 2, Bp["t"])], X, Ys, COLS["dark"]))
    o.append(f'<line x1="{X(0)}" y1="{Ys(Bp["t"])}" x2="{X(top[0])}" y2="{Ys(top[1])}" stroke="#555" stroke-width="{T_["od"] * S}"/>')
    o.append(f'<line x1="{X(at[0])}" y1="{Ys(at[1])}" x2="{X(Bi["x"])}" y2="{Ys(0)}" stroke="#333" stroke-width="3"/>')
    o.append(dim(X(top[0]) + 30, Ys(Bp["t"]), X(top[0]) + 30, Ys(top[1]), f"Rohr {T_['len']:.3f} m", vertical=True))
    o.append(f'<rect x="{X(-Bp["l"] / 2)}" y="{Yt(-Bp["w"] / 2)}" width="{Bp["l"] * S}" height="{Bp["w"] * S}" fill="{COLS["dark"]}" stroke="#222"/>')
    for s_ in (-1, 1):
        o.append(f'<line x1="{X(at[0])}" y1="{Yt(0)}" x2="{X(Bi["x"])}" y2="{Yt(s_ * Bi["spread"])}" stroke="#333" stroke-width="3"/>')
    o.append(f'<line x1="{X(0)}" y1="{Yt(0)}" x2="{X(top[0])}" y2="{Yt(0)}" stroke="#555" stroke-width="{T_["od"] * S}"/>')
    info_lines(o, g, h_px, mx)
    o.append("</svg>")
    (OUT / f"{key}.svg").write_text("\n".join(o))
    return {"key": key, "loop": 0, "contact": 0, "h": top[1], "w": w_px, "hpx": h_px}


def draw_weapons():
    """Handwaffen massstäblich nebeneinander, dazu das Pferd im Seitenriss."""
    Wp = GEO["_waffen"]
    names = [k for k in Wp if not k.startswith("_")]
    mx, my, Sw = 70, 70, 300
    rows = len(names)
    hp = GEO["_pferd"]
    h_px = my + rows * 60 + 80 + 2.3 * S + 60
    w_px = mx + 1.9 * Sw + 260
    o = []
    head(o, mx, "Handwaffen und Pferd 1939", w_px, h_px, f"Waffen {Sw} px = 1 m (Kolben links, Mündung rechts) · Pferd {S} px = 1 m")
    mats = {"wood": "#8a6a44", "metal": "#3a3a36", "jacket": "#55554e", "bakelite": "#4a3a30"}
    for i, n in enumerate(names):
        w = Wp[n]
        y = my + 40 + i * 60
        o.append(f'<text x="{mx}" y="{y + 4}" font-size="13" fill="#222">{n}</text>')
        x0 = mx + 220
        for f0, f1, th, m in w["seg"]:
            o.append(f'<rect x="{x0 + f0 * w["len"] * Sw:.1f}" y="{y - th * Sw / 2:.1f}" width="{(f1 - f0) * w["len"] * Sw:.1f}" height="{max(2, th * Sw):.1f}" fill="{mats.get(m, "#333")}" stroke="#111" stroke-width="0.5"/>')
        if "bipod" in w:
            bx = x0 + w["bipod"] * w["len"] * Sw
            o.append(f'<line x1="{bx}" y1="{y}" x2="{bx - 10}" y2="{y + 24}" stroke="#222" stroke-width="2"/><line x1="{bx}" y1="{y}" x2="{bx + 10}" y2="{y + 24}" stroke="#222" stroke-width="2"/>')
        o.append(f'<text x="{x0 + w["len"] * Sw + 12}" y="{y + 4}" font-size="12" fill="#a33">{w["len"]:.3f} m</text>')
        if "quelle" in w:
            o.append(f'<text x="{x0 + w["len"] * Sw + 80}" y="{y + 4}" font-size="11" fill="#555">{w["quelle"]}</text>')
    yb = my + rows * 60 + 60
    X = lambda x: mx + 220 + (x + 1.1) * S
    Ys = lambda h: yb + 2.1 * S - h * S
    o.append(svg_poly(hp["body"], X, Ys, "#9a7a5a"))
    o.append(svg_poly(hp["neck"], X, Ys, "#9a7a5a"))
    for lx in hp["legs"]:
        o.append(f'<line x1="{X(lx)}" y1="{Ys(1.0)}" x2="{X(lx)}" y2="{Ys(0)}" stroke="#6a5038" stroke-width="{0.12 * S}"/>')
    sd = hp["saddle"]
    o.append(svg_poly([(sd[0], sd[2]), (sd[1], sd[2]), (sd[1], sd[3]), (sd[0], sd[3])], X, Ys, "#5a4632"))
    o.append(f'<line x1="{X(-1.1)}" y1="{Ys(0)}" x2="{X(1.8)}" y2="{Ys(0)}" stroke="#777" stroke-dasharray="4 3"/>')
    wh = max(p[1] for p in hp["body"])
    o.append(dim(X(1.9), Ys(0), X(1.9), Ys(wh), f"Widerrist {wh:.2f} m", vertical=True))
    o.append(f'<text x="{mx}" y="{yb + 20}" font-size="13" fill="#222">Pferd</text>')
    o.append("</svg>")
    (OUT / "_waffen.svg").write_text("\n".join(o))
    return {"key": "_waffen", "loop": 0, "contact": 0, "h": wh, "w": w_px, "hpx": h_px}


def draw(key, g):
    if g.get("type") == "wheeled":
        return draw_wheeled(key, g)
    if g.get("type") == "gun":
        return draw_gun(key, g)
    if g.get("type") == "mortar":
        return draw_mortar(key, g)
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
    end_h = (H + 1.2) * S
    h_px = side_h + top_h + end_h + 4 * my + 90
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
    dd = f.get("drop", [0.12, -0.1])
    o.append(svg_poly([(f["x0"], f["h"] - 0.03), (f["x1"], f["h"] - 0.03), (f["x1"] + dd[0], f["h"] - dd[1] - 0.03), (f["x1"] + dd[0], f["h"] - dd[1] + 0.01), (f["x1"], f["h"] + 0.01), (f["x0"], f["h"] + 0.01)], X, Ys, "#9d9a92", "#333", 0.8))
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
    for p in g.get("parts", []):
        o.append(part_side(p, X, Ys))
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
        if gun.get("sleeve"):
            o.append(f'<rect x="{X(tx1 + 0.08)}" y="{Ys(gz + gun["sleeve"][1])}" width="{gun["sleeve"][0] * S}" height="{2 * gun["sleeve"][1] * S}" fill="#9d9a92" stroke="#222"/>')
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
    for p in g.get("parts", []):
        o.append(part_top(p, X, Yt))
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
    Hm_end = max(H, hmax if "hmax" in dir() else H) + 0.5
    ey = y0top + top_h + my + 10
    o += end_view(g, False, mx, ey, W, H + 0.5)
    o += end_view(g, True, mx + (W + 1.4) * S, ey, W, H + 0.5)
    for i, line in enumerate(info):
        o.append(f'<text x="{mx}" y="{h_px - 52 + i * 15}" font-size="12" fill="#333">{line}</text>')
    o.append("</svg>")
    (OUT / f"{key}.svg").write_text("\n".join(o))
    return {"key": key, "loop": lp, "contact": gc, "h": hmax, "w": w_px, "hpx": h_px}


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    res = [draw(k, v) for k, v in GEO.items() if not k.startswith("_")] + [draw_weapons()]
    html = ["<!doctype html><meta charset=utf-8><body style='margin:0;background:#ddd'>"]
    for r in res:
        html.append(f"<div style='margin:8px;display:inline-block'><img src='{r['key']}.svg'></div>")
    (OUT / "risse.html").write_text("\n".join(html))
    for r in res:
        print(f"{r['key']:10s} Umlauf {r['loop']:.2f} m  Bodenauflage {r['contact']:.2f} m  Höhe {r['h']:.2f} m")


if __name__ == "__main__":
    main()
