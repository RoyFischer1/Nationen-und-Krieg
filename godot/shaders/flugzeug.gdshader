shader_type spatial;
global uniform float winter; global uniform float wueste;
// Flugzeuglack: Tarnung, Unterseite, Hoheitszeichen und Blechstösse aus der Lage am Flugzeug. UV.x = 1 Lack, UV.y = 0 Rumpf, 1 Flügel, 2 Seitenleitwerk, 3 ohne Zeichen
varying vec3 lp; varying vec3 ln;
uniform int muster = 1; uniform int zeichen = 1;
// Flügelzeichen: x, Abstand quer, Halbmesser; Rumpf: x, Höhe, Halbmesser; Leitwerk: x, Höhe, Halbmesser
uniform vec4 flz; uniform vec4 rumpf; uniform vec4 leit; uniform float russ = 0.0; uniform float saat = 0.0;
float h31(vec3 p) { p = fract(p * vec3(127.1, 311.7, 74.7)); p += dot(p, p.yzx + 19.19); return fract((p.x + p.y) * p.z); }
float vn(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(h31(i), h31(i + vec3(1,0,0)), f.x), mix(h31(i + vec3(0,1,0)), h31(i + vec3(1,1,0)), f.x), f.y), mix(mix(h31(i + vec3(0,0,1)), h31(i + vec3(1,0,1)), f.x), mix(h31(i + vec3(0,1,1)), h31(i + vec3(1,1,1)), f.x), f.y), f.z); }
float k(float v, float w) { float q = max(w, fwidth(v) * 0.75); return smoothstep(-q, q, v); }
float fleck(vec3 p) { return vn(p) * 0.68 + vn(p * 2.1 + 7.0) * 0.32 - 0.5; }
// Splittertarnung: gerade Felder, in der Aufsicht
float splitter(vec2 p) { p += vec2(saat, 0.0); float a = dot(p, normalize(vec2(1.0, 0.62))), b = dot(p, normalize(vec2(0.35, -1.0))), c = dot(p, normalize(vec2(1.0, -0.28))); float s = (fract(a * 0.21 + 0.13) - 0.5) * (fract(b * 0.17 + 0.4) - 0.5) + 0.06 * (fract(c * 0.26) - 0.5); return s; }
vec3 oben(int m, vec3 q) {
	vec3 w = vec3(q.x, q.y * 0.7, q.z) + saat;
	if (m == 1) return mix(vec3(0.036, 0.050, 0.034), vec3(0.066, 0.078, 0.044), step(0.0, splitter(q.xz)));
	if (m == 2) return mix(vec3(0.165, 0.175, 0.185), vec3(0.085, 0.100, 0.095), k(splitter(q.xz), 0.012));
	if (m == 3) return mix(vec3(0.400, 0.285, 0.155), vec3(0.085, 0.100, 0.050), k(fleck(w * 1.5) - 0.155, 0.03));
	if (m == 4) return vec3(0.098, 0.096, 0.046);
	if (m == 5) { vec3 c = vec3(0.155, 0.175, 0.190); c = mix(c, vec3(0.062, 0.082, 0.052), k(fleck(w * 0.55) - 0.03, 0.006)); return mix(c, vec3(0.115, 0.072, 0.045), k(fleck(w * 0.55 + 31.0) - 0.07, 0.006)); }
	if (m == 6) return mix(vec3(0.122, 0.080, 0.045), vec3(0.046, 0.060, 0.034), k(sin(q.x * 0.95 + q.z * 0.75 + 2.6 * vn(w * 0.42)) - 0.05, 0.02));
	if (m == 7) return mix(vec3(0.122, 0.080, 0.045), vec3(0.370, 0.255, 0.115), k(sin(q.x * 0.95 + q.z * 0.75 + 2.6 * vn(w * 0.42)) - 0.05, 0.02));
	if (m == 8) return mix(vec3(0.340, 0.250, 0.125), vec3(0.070, 0.085, 0.040), k(fleck(w * 2.3) - 0.085, 0.025));
	if (m == 9) return mix(vec3(0.075, 0.098, 0.042), vec3(0.022, 0.024, 0.022), k(sin(q.x * 0.8 - q.z * 0.7 + 3.0 * vn(w * 0.36)) - 0.25, 0.03));
	if (m == 11) return mix(vec3(0.098, 0.090, 0.044), vec3(0.060, 0.066, 0.036), k(fleck(w * 0.9) - 0.16, 0.05) * 0.6);
	return vec3(0.345, 0.235, 0.150);
}
vec3 unten(int m) { return m <= 2 ? vec3(0.330, 0.460, 0.520) : m == 3 ? vec3(0.255, 0.420, 0.560) : m == 4 ? vec3(0.370, 0.440, 0.480) : m == 5 ? vec3(0.400, 0.460, 0.490) : m == 6 ? vec3(0.420, 0.500, 0.440) : m == 7 ? vec3(0.190, 0.380, 0.600) : m == 8 ? vec3(0.370, 0.385, 0.380) : m == 9 ? vec3(0.270, 0.440, 0.580) : vec3(0.250, 0.260, 0.265); }
float stern(vec2 p, float r) { float a = atan(p.x, p.y), s = 6.2831853 / 5.0; a = abs(mod(a + s * 0.5, s) - s * 0.5); vec2 q = length(p) * vec2(sin(a), cos(a)); vec2 A = vec2(0.0, r), B = 0.382 * r * vec2(sin(s * 0.5), cos(s * 0.5)); vec2 e = B - A; vec2 n = normalize(vec2(-e.y, e.x)); return dot(q - A, n) * (n.y > 0.0 ? -1.0 : 1.0); }
float scheibe(vec2 p, float r) { return r - length(p); }
// Hoheitszeichen im Einheitskreis: Farbe und Deckung; lage 0 Flügel oben, 1 Flügel unten, 2 Rumpf, 3 Leitwerk
vec4 zeich(int z, vec2 p, int lage) {
	float w = max(fwidth(p.x), fwidth(p.y)) * 0.8; vec4 o = vec4(0.0); if (max(abs(p.x), abs(p.y)) > 1.25) return o;
	vec3 weiss = vec3(0.60), rot = vec3(0.42, 0.028, 0.030), blau = vec3(0.022, 0.045, 0.170), gelb = vec3(0.62, 0.40, 0.03), schw = vec3(0.016);
	if (z == 1) { if (lage == 3) return o; vec2 a = abs(p); float m = min(a.x, a.y), L = max(a.x, a.y); float in1 = step(L, 1.0); float d = smoothstep(0.36 + w, 0.36 - w, m) * in1; o = vec4(schw, d); float we = smoothstep(0.33 + w, 0.33 - w, m) * in1; o.rgb = mix(o.rgb, weiss, we); float bl = smoothstep(0.17 + w, 0.17 - w, m) * in1; o.rgb = mix(o.rgb, schw, bl); return o; }
	if (z == 3) { float r = length(p); if (lage == 3) { float in1 = step(abs(p.x), 0.9) * step(abs(p.y), 1.0); return vec4(p.x > 0.3 ? rot : p.x > -0.3 ? weiss : blau, in1); } float aus = smoothstep(1.0 + w, 1.0 - w, r); if (lage == 0) return vec4(mix(rot, blau, smoothstep(0.40 - w, 0.40 + w, r)), aus); vec3 c = mix(rot, weiss, smoothstep(0.36 - w, 0.36 + w, r)); c = mix(c, blau, smoothstep(0.62 - w, 0.62 + w, r)); if (lage == 2) c = mix(c, gelb, smoothstep(0.85 - w, 0.85 + w, r)); return vec4(c, aus); }
	if (z == 4) { vec2 a = abs(p); float L = max(a.x, a.y), in1 = step(L, 0.95); float q = sign(p.x) * sign(p.y); vec3 c = q > 0.0 ? rot : weiss; c = mix(c, q > 0.0 ? weiss : rot, step(0.76, L)); return vec4(c, in1); }
	if (z == 5) { if (lage == 3) { float in1 = step(abs(p.y), 1.25) * step(abs(p.x), 1.0); return vec4(p.x > 0.33 ? blau * 1.4 : p.x > -0.33 ? weiss : rot, in1); } float r = length(p); vec3 c = mix(blau * 1.6, weiss, smoothstep(0.34 - w, 0.34 + w, r)); c = mix(c, rot, smoothstep(0.67 - w, 0.67 + w, r)); return vec4(c, smoothstep(1.0 + w, 1.0 - w, r)); }
	if (z == 6) { if (lage == 3) { vec2 a = abs(p); return vec4(weiss, step(min(a.x, a.y), 0.20) * step(max(a.x, a.y), 1.1)); } float r = length(p); float b = smoothstep(0.085 + w, 0.085 - w, abs(abs(p.x) - 0.42) * step(0.21, abs(p.x)) + abs(p.x) * step(abs(p.x), 0.21)) * step(abs(p.y), 0.62); vec3 c = mix(lage == 1 ? weiss : weiss * 0.9, schw, max(b, smoothstep(0.90 - w, 0.90 + w, r))); return vec4(c, smoothstep(1.0 + w, 1.0 - w, r)); }
	if (z == 7) { float s = stern(p, 1.05), t = stern(p, 0.92); return vec4(mix(lage == 2 || lage == 3 ? weiss : schw, rot * 1.15, smoothstep(-w, w, t)), smoothstep(-w, w, s)); }
	if (z == 8) { if (lage == 3) return o; float r = length(p); float s = stern(p, 0.98); vec3 c = mix(blau, weiss, smoothstep(-w, w, s)); return vec4(c, smoothstep(1.0 + w, 1.0 - w, r)); }
	return o;
}
void vertex() { lp = VERTEX; ln = NORMAL; }
void fragment() {
	float n = vn(lp * 1.9) * 0.5 + vn(lp * 8.0) * 0.3 + vn(lp * 40.0) * 0.2, nah = 1.0 - smoothstep(25.0, 110.0, length(VERTEX)); vec3 c = COLOR.rgb; float glanz = COLOR.a;
	if (UV.x > 0.5) {
		int teil = int(UV.y + 0.5); float rand = ln.y + 0.10 + 0.16 * (vn(lp * 1.3) - 0.5); float u = teil == 2 ? 1.0 : k(rand, 0.02); vec3 ob = oben(muster, lp), un = unten(muster);
		if (muster == 2 && teil != 1) { float s = smoothstep(0.75, 0.2, ln.y); ob = mix(ob, mix(un, vec3(0.12, 0.135, 0.13), smoothstep(0.02, 0.20, fleck(lp * 2.6))), s * 0.85); }
		if (winter > 0.5 && (muster <= 2 || muster == 9)) ob = mix(ob, vec3(0.580, 0.600, 0.610), smoothstep(-0.16, 0.02, fleck(lp * 1.1 + 5.0)) * 0.93);
		c = mix(un, ob, u) * COLOR.r; // Vertexfarbe trägt nur die Helligkeit
		// gelbe Kennung der Wehrmacht an der Ostfront, weisse in Afrika und bei den Italienern: Band am Rumpf
		if (teil == 0 && (muster == 2 || muster == 1) && winter > 0.5) c = mix(c, vec3(0.62, 0.40, 0.03), step(abs(lp.x - rumpf.x + rumpf.z * 2.1), 0.22)); if (teil == 0 && (muster == 3 || muster == 8)) c = mix(c, vec3(0.56), step(abs(lp.x - rumpf.x + rumpf.z * 2.1), 0.24));
		vec4 z = vec4(0.0); if (teil == 1 && abs(ln.y) > 0.4) { vec2 p = vec2((abs(lp.z) - flz.y) * sign(lp.z), lp.x - flz.x) / flz.z; z = zeich(zeichen, p, ln.y > 0.0 ? 0 : 1); } else if (teil == 0 && abs(ln.z) > 0.35) { vec2 p = vec2((lp.x - rumpf.x) * -sign(lp.z), lp.y - rumpf.y) / rumpf.z; z = zeich(zeichen, p, 2); if (zeichen == 4) z.a = 0.0; } else if (teil == 2) { vec2 p = vec2(lp.x - leit.x, lp.y - leit.y) / leit.z; z = zeich(zeichen, p, 3); }
		c = mix(c, z.rgb, z.a * 0.94);
		// Blechstösse und Nieten, Öl und Abrieb
		float f = teil == 1 ? min(abs(fract(lp.z * 1.15) - 0.5), abs(fract(lp.x * 1.6 + 0.2) - 0.5)) / 1.15 : abs(fract(lp.x * 1.25) - 0.5) / 1.25; c *= 1.0 - 0.30 * smoothstep(0.016, 0.004, f) * nah; c *= 0.86 + 0.28 * n; if (teil == 0) c *= 1.0 - 0.35 * smoothstep(0.45, 0.8, vn(vec3(lp.x * 0.7, lp.y * 7.0, lp.z * 3.0))) * smoothstep(0.1, -0.5, lp.y);
	} else c *= 0.85 + 0.3 * n;
	bool glas = UV.x < 0.5 && glanz < 0.35; ALBEDO = mix(c, vec3(0.012, 0.011, 0.010) * (0.5 + n), russ * (0.55 + 0.45 * smoothstep(0.25, 0.6, n)));
	METALLIC = glas ? 0.0 : glanz < 0.9 && UV.x < 0.5 ? 0.5 * (1.0 - russ) : 0.0; SPECULAR = glas ? 0.9 : 0.4; ROUGHNESS = glas ? 0.08 + 0.8 * russ : mix(glanz < 0.9 && UV.x < 0.5 ? 0.35 : 0.56, 0.95, russ);
}
