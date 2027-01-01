shader_type spatial;
global uniform float wueste; global uniform float winter; const vec3 SCHNEE = vec3(0.770, 0.805, 0.860);
// Lack, Staub, Schlammspritzer, Abrieb und feine Blechunruhe aus der Lage am Fahrzeug; Vertexfarbe = Grundton, Alpha = Metallglanz
varying vec3 lp;
varying vec3 ln;
float h31(vec3 p) { p = fract(p * vec3(127.1, 311.7, 74.7)); p += dot(p, p.yzx + 19.19); return fract((p.x + p.y) * p.z); }
float vn(vec3 p) {
	vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(h31(i), h31(i + vec3(1,0,0)), f.x), mix(h31(i + vec3(0,1,0)), h31(i + vec3(1,1,0)), f.x), f.y),
		mix(mix(h31(i + vec3(0,0,1)), h31(i + vec3(1,0,1)), f.x), mix(h31(i + vec3(0,1,1)), h31(i + vec3(1,1,1)), f.x), f.y), f.z);
}
uniform float dust_height = 1.0;
uniform float dust = 0.6;
uniform float low = 1.0;
// Höhe des Teil-Ursprungs über dem Boden, damit Rohre und Oberteile nicht wie Bodenteile verstauben
uniform float dust_base = 0.0;
// Anstrich (siehe Tarnung.cs) und Ruhelage des Teils am Fahrzeug, w = Massstab des Musters
instance uniform int tarn = 0;
instance uniform vec4 lage = vec4(0.0, 0.0, 0.0, 1.0);
vec3 g33(vec3 p) { p = fract(p * vec3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return fract((p.xxy + p.yxx) * p.zyx) * 2.0 - 1.0; }
// glattes Richtungsrauschen: runde, geschlossene Flecken statt kantiger Felder
float gn(vec3 p) { vec3 i = floor(p), f = fract(p), u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0); float r[8]; for (int k = 0; k < 8; k++) { vec3 o = vec3(float(k & 1), float((k >> 1) & 1), float((k >> 2) & 1)); r[k] = dot(g33(i + o), f - o); } return mix(mix(mix(r[0], r[1], u.x), mix(r[2], r[3], u.x), u.y), mix(mix(r[4], r[5], u.x), mix(r[6], r[7], u.x), u.y), u.z); }
float fleck(vec3 p) { return gn(p) + 0.30 * gn(p * 2.3 + 7.0); }
float kante(float v, float weich) { float w = max(weich, fwidth(v) * 0.75); return smoothstep(-w, w, v); }
// Trennlinie gleicher Breite b (m) um v = 0
float linie(float v, float b, float px) { float m = abs(v) / max(fwidth(v), 1e-5) * px, w = px * 0.8; return 1.0 - smoothstep(b - w, b + w, m); }
vec3 anstrich(int t, vec3 c0, vec3 q, float px) {
	bool nur = t >= 100; if (nur) t -= 100;
	if (t == 1) return mix(c0, vec3(0.078, 0.053, 0.037), nur ? 0.0 : kante(fleck(q * vec3(0.62, 0.95, 0.75) + 3.0) - 0.045, 0.035));
	if (t == 3) return mix(vec3(0.300, 0.190, 0.082), vec3(0.135, 0.125, 0.074), nur ? 0.0 : kante(fleck(q * vec3(0.60, 0.95, 0.75) + 11.0) - 0.070, 0.030));
	if (t == 4) { vec3 g = vec3(0.095, 0.098, 0.044); if (nur) return g; float a = fleck(q * vec3(0.55, 1.35, 0.60) + 5.0), b = fleck(q * vec3(0.55, 1.35, 0.60) + 23.0); return mix(mix(g, vec3(0.330, 0.262, 0.148), kante(a - 0.055, 0.022)), vec3(0.108, 0.060, 0.032), kante(b - 0.120, 0.022)); }
	if (t == 5 || t == 7) { vec3 g = vec3(0.082, 0.098, 0.044); if (nur) return g; float a = fleck(q * vec3(0.72, 0.85, 0.72) + 2.0), b = fleck(q * vec3(0.72, 0.85, 0.72) + 31.0); vec3 c = mix(mix(g, vec3(0.300, 0.205, 0.088), kante(a - 0.050, 0.004)), vec3(0.118, 0.062, 0.031), kante(b - 0.105, 0.004)); if (t == 5) { float l = max(linie(a - 0.050, 0.017, px) * (1.0 - kante(b - 0.105, 0.004)), linie(b - 0.105, 0.017, px)); c = mix(c, vec3(0.012, 0.012, 0.010), l); } return c; }
	if (t == 6) return mix(vec3(0.085, 0.100, 0.046), vec3(0.115, 0.064, 0.034), nur ? 0.0 : kante(fleck(q * 0.62 + 9.0) - 0.075, 0.006));
	if (t == 8) { vec3 g = vec3(0.122, 0.112, 0.054); if (nur) return g; float s = sin(q.x * 2.15 + q.y * 1.7 - q.z * 0.55 + 1.7 * gn(q * 0.75 + 4.0) + 0.6) + 0.55 * gn(q * 1.1 + 15.0); return mix(g, vec3(0.040, 0.053, 0.031), kante(s - 0.22, 0.010)); }
	if (t == 9) { // Caunter: gerade, schräg gegeneinander laufende Bänder, scharf abgesetzt
		vec3 st = vec3(0.475, 0.390, 0.232), si = vec3(0.262, 0.300, 0.225), sf = vec3(0.092, 0.116, 0.088); if (nur) return st; float x = q.x + 0.10 * abs(q.z), y = q.y; float grau = kante(x + 0.35 * y + 2.10, 0.003) * kante(-(x - 0.15 * y + 1.15), 0.003), schief = kante(x - 0.55 * y + 1.05, 0.003) * kante(-(x - 0.25 * y - 0.08), 0.003), vorn = kante(x + 0.50 * y - 1.72, 0.003), bug = kante(x - 0.40 * y - 1.58, 0.003); return mix(mix(mix(mix(st, si, grau), sf, schief), si, vorn), sf, bug); }
	if (t == 10) return mix(vec3(0.440, 0.300, 0.140), vec3(0.058, 0.060, 0.057), nur ? 0.0 : kante(fleck(q * vec3(0.78, 0.95, 0.85) + 17.0) - 0.085, 0.010));
	if (t == 11) return vec3(0.405, 0.292, 0.142);
	if (t == 12) return mix(vec3(0.405, 0.292, 0.142), vec3(0.098, 0.110, 0.055), nur ? 0.0 : kante(gn(q * vec3(2.3, 3.0, 2.3) + 6.0) + 0.25 * gn(q * 6.0) - 0.10, 0.030));
	if (t == 13) { vec3 g = vec3(0.330, 0.240, 0.120); if (nur) return g; float a = fleck(q * vec3(1.7, 2.1, 1.7) + 3.0), b = fleck(q * vec3(1.9, 2.3, 1.9) + 27.0); return mix(mix(g, vec3(0.078, 0.095, 0.042), kante(a - 0.010, 0.020)), vec3(0.135, 0.058, 0.030), kante(b - 0.135, 0.020)); }
	if (t == 14) return vec3(0.128, 0.134, 0.098);
	if (t == 15) return vec3(0.440, 0.350, 0.200);
	if (t == 16) return vec3(0.290, 0.190, 0.086);
	if (t == 17) return vec3(0.122, 0.112, 0.054);
	// Sowjetunion: 4BO mit grossen Flecken 7K (Gelbbraun) und 6K (Dunkelbraun), dazu die zweifarbige Fassung von 1941 und Bänder in 7K
	if (t == 21) { if (nur) return c0; float a = fleck(q * vec3(0.55, 0.95, 0.65) + 13.0), b = fleck(q * vec3(0.55, 0.95, 0.65) + 41.0); return mix(mix(c0, vec3(0.262, 0.196, 0.088), kante(a - 0.070, 0.022)), vec3(0.060, 0.042, 0.027), kante(b - 0.125, 0.022)); }
	if (t == 22) { if (nur) return c0; float s = sin(q.x * 1.55 + q.y * 0.9 + q.z * 0.45 + 2.1 * gn(q * 0.62 + 8.0) + 1.1) + 0.50 * gn(q * 1.2 + 21.0); return mix(c0, vec3(0.066, 0.045, 0.028), kante(s - 0.66, 0.028)); }
	if (t == 24) { if (nur) return c0; float s = sin(q.x * 2.3 - q.y * 1.1 + q.z * 0.8 + 2.4 * gn(q * 0.70 + 30.0)) + 0.45 * gn(q * 1.5 + 3.0); return mix(c0, vec3(0.255, 0.190, 0.086), kante(s - 0.48, 0.030)); }
	// USA: Olive Drab mit schwarzen Bändern, in der Wüste mit Erdrot
	if (t == 25) { if (nur) return c0; float s = sin(q.x * 1.75 + q.y * 1.25 - q.z * 0.60 + 2.2 * gn(q * 0.66 + 12.0) + 2.4) + 0.50 * gn(q * 1.3 + 9.0); return mix(c0, vec3(0.017, 0.018, 0.016), kante(s - 0.50, 0.018)); }
	if (t == 26) return mix(c0 * 1.15, vec3(0.205, 0.116, 0.066), nur ? 0.0 : kante(fleck(q * vec3(0.66, 0.95, 0.78) + 27.0) - 0.035, 0.030));
	if (t == 23) return mix(c0, vec3(0.300, 0.225, 0.120), nur ? 0.0 : kante(fleck(q * vec3(0.70, 1.00, 0.80) + 19.0) - 0.020, 0.060));
	// Winter: abwaschbare Kalkfarbe, mit dem Besen aufgetragen und rasch abgenutzt; 30 deckend, 31 nur in Streifen und Flecken über dem Grundton
	if (t == 30 || t == 31) { if (nur) return c0; float st = vn(vec3(q.x * 2.2 + q.y * 1.5, q.y * 9.0 - q.x * 3.0, q.z * 2.2)), ab = gn(q * vec3(1.25, 1.7, 1.25) + 3.0) + 0.45 * gn(q * 3.6 + 11.0) + 0.22 * gn(q * 9.0); float d = t == 30 ? smoothstep(-0.30, 0.02, ab + 0.28 * (st - 0.5)) : smoothstep(-0.02, 0.16, ab + 0.42 * (st - 0.5)); return mix(c0, vec3(0.545, 0.560, 0.555) * (0.88 + 0.20 * st), d * (0.80 + 0.16 * st)); }
	if (t == 18) return vec3(0.085, 0.100, 0.046);
	return c0;
}
void vertex() { lp = VERTEX; ln = NORMAL; }
void fragment() {
	float near = 1.0 - smoothstep(14.0, 45.0, length(VERTEX));
	float big = vn(lp * 2.3), mid = vn(lp * 9.0), fine = vn(lp * 46.0), n = big * 0.45 + mid * 0.33 + fine * 0.22;
	vec3 grund = COLOR.rgb; if (tarn > 0 && UV.x > 0.5) { vec3 fw = fwidth(lp); vec3 c0 = COLOR.rgb / max(UV.y, 0.05); grund = mix(COLOR.rgb, anstrich(tarn, c0, (lp + lage.xyz) * lage.w, (fw.x + fw.y + fw.z) * 0.6 * lage.w) * UV.y, smoothstep(0.5, 0.9, UV.x)); }
	vec3 base = grund * (0.84 + 0.32 * n);
	// senkrechte Laufspuren, ausgeblichene Oberseiten
	float streak = vn(vec3(lp.x * 26.0, lp.y * 1.6, lp.z * 26.0)); base *= 1.0 - 0.18 * smoothstep(0.55, 0.85, streak) * (1.0 - abs(ln.y)); base = mix(base, base * 1.18 + 0.008, smoothstep(0.5, 1.0, ln.y) * 0.6);
	float d = clamp(1.0 - (lp.y + dust_base) / dust_height, 0.0, 1.0) * dust * low; d = clamp(d * (0.35 + 1.3 * n), 0.0, 0.85);
	float splash = smoothstep(0.60, 0.74, vn(lp * 15.0) * 0.55 + mid * 0.45) * smoothstep(dust_height * 1.15, dust_height * 0.35, lp.y + dust_base) * dust * low; d = max(d, splash * 0.8);
	vec3 up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz; d = max(d, smoothstep(0.7, 1.0, up.y) * 0.26 * smoothstep(0.35, 0.7, n) * dust);
	ALBEDO = mix(base, mix(vec3(0.165, 0.125, 0.082), vec3(0.385, 0.290, 0.180), wueste) * (0.8 + 0.4 * fine), d);
	// Schnee bleibt auf den Oberseiten liegen und hängt als Klumpen am Laufwerk
	if (winter > 0.5) { float s = smoothstep(0.80, 0.97, up.y) * smoothstep(0.40, 0.62, n) * 0.85; s = max(s, d * 0.75 * smoothstep(0.35, 0.60, vn(lp * 7.0) * 0.6 + fine * 0.4) * (1.0 - smoothstep(0.7, 1.0, up.y))); ALBEDO = mix(ALBEDO, SCHNEE * 0.90, s); d = max(d, s); }
	METALLIC = COLOR.a < 0.99 ? 0.55 * (1.0 - d) : 0.0;
	ROUGHNESS = mix(COLOR.a < 0.99 ? 0.38 : 0.50 + 0.22 * n, 0.95, d);
	// Glas: dunkel und glatt, spiegelt den Himmel, ohne Blechunruhe; Schmutz nur am Rand der Wischer
	bool glas = COLOR.a < 0.99 && COLOR.b > COLOR.r * 1.2; if (glas) { ALBEDO = mix(vec3(0.045, 0.056, 0.060), ALBEDO, clamp(0.10 + 0.55 * d, 0.0, 0.7)); METALLIC = 0.0; SPECULAR = 0.85; ROUGHNESS = mix(0.10, 0.55, clamp(d * 1.3 + 0.15 * mid, 0.0, 1.0)); }
	if (near > 0.02 && !glas) { float h = (big * 0.006 + fine * 0.0010 + splash * 0.004); vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1); vec3 gr = sign(det) * (dFdx(h) * r1 + dFdy(h) * r2); NORMAL = normalize(abs(det) * NORMAL - gr * near); }
}
