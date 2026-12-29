shader_type spatial;
// Wüstenboden. splat_a: R Piste, G Garten, B Dünen, A Dorf. splat_b: R Palmenhain, G Kamelgras, B Wadi, A aufgewühlt/verbrannt
uniform sampler2D splat_a : filter_linear_mipmap, repeat_disable;
uniform sampler2D splat_b : filter_linear, repeat_disable;
uniform vec2 size = vec2(1200.0);
varying vec3 wp; varying vec3 wn;
float h21(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
vec2 h22(vec2 p) { return vec2(h21(p), h21(p + 57.3)); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h21(i), h21(i + vec2(1,0)), f.x), mix(h21(i + vec2(0,1)), h21(i + vec2(1,1)), f.x), f.y); }
float fbm(vec2 p) { return vn(p) * 0.5 + vn(p * 2.13 + 7.0) * 0.27 + vn(p * 4.7 + 3.0) * 0.15 + vn(p * 11.0) * 0.08; }
// Zellen: x = Abstand zur Mitte, y = Abstand zur Kante, z = Zufall
vec3 zelle(vec2 p) { vec2 i = floor(p), f = fract(p); float d1 = 9.0, d2 = 9.0, id = 0.0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 g = vec2(float(x), float(y)); vec2 o = h22(i + g) * 0.8 + 0.1; float d = length(g + o - f); if (d < d1) { d2 = d1; d1 = d; id = h21(i + g + 3.1); } else if (d < d2) d2 = d; } return vec3(d1, d2 - d1, id); }
void vertex() { wp = VERTEX; wn = NORMAL; }
void fragment() {
	vec2 p = wp.xz + 2000.0; float dist = length(VERTEX), near = 1.0 - smoothstep(22.0, 95.0, dist), mid = 1.0 - smoothstep(60.0, 220.0, dist);
	float g1 = mix(0.5, vn(p * 38.0) * 0.55 + vn(p * 83.0) * 0.45, near), n = fbm(p * 0.03), m = fbm(p * 0.35), f = mix(fbm(p * 4.0), 0.5, smoothstep(60.0, 200.0, dist));
	vec2 uv = (wp.xz + (vec2(vn(p * 0.45), vn(p * 0.45 + 40.0)) - 0.5) * 1.8 + (vec2(vn(p * 2.6), vn(p * 2.6 + 40.0)) - 0.5) * 0.4) / size;
	vec4 a = texture(splat_a, uv), b = texture(splat_b, uv);
	float out_ = max(max(-uv.x, uv.x - 1.0) * size.x, max(-uv.y, uv.y - 1.0) * size.y);
	if (out_ > 0.0) { float k = smoothstep(0.0, 14.0, out_); a = mix(a, vec4(0.0, 0.0, smoothstep(0.62, 0.72, fbm(p * 0.004 + 9.0)), 0.0), k); b = mix(b, vec4(0.0, smoothstep(0.5, 0.7, fbm(p * 0.02 + 5.0)) * 0.6, 0.0, 0.0), k); }
	float steil = smoothstep(0.030, 0.085, 1.0 - normalize(wn).y + (m - 0.5) * 0.045);
	// Sand und Kies wechseln in grossen Flecken
	float kies = smoothstep(0.44, 0.60, n + (m - 0.5) * 0.35) * (1.0 - a.b);
	vec3 sand = mix(vec3(0.430, 0.322, 0.190), vec3(0.500, 0.392, 0.248), m) * (0.74 + 0.30 * f) * (0.86 + 0.28 * g1);
	vec3 z = zelle(p * 5.2), z2 = zelle(p * 13.0 + 7.0); float st1 = (1.0 - smoothstep(0.16, 0.30, z.x)) * step(mix(0.80, 0.42, vn(p * 0.6)), z.z) * near, st2 = (1.0 - smoothstep(0.20, 0.34, z2.x)) * step(0.35, z2.z) * near;
	vec3 steinc = mix(vec3(0.225, 0.178, 0.130), vec3(0.440, 0.372, 0.278), fract(z.z * 7.0)), steinc2 = mix(vec3(0.200, 0.160, 0.120), vec3(0.400, 0.330, 0.240), fract(z2.z * 9.0));
	vec3 serir = mix(vec3(0.300, 0.232, 0.150), vec3(0.375, 0.300, 0.202), f) * (0.80 + 0.34 * g1); serir = mix(serir, steinc2, st2 * 0.9); serir = mix(serir, steinc, st1);
	vec3 c = mix(sand, serir, kies); c = mix(c, steinc, st1 * (1.0 - kies) * step(0.86, z.z) * (1.0 - a.b));
	// grosse Flecken: dunkler Wüstenlack, rötliche Erde, helle Salzkruste in den Senken
	float la = fbm(p * 0.0085 + 31.0), lb = fbm(p * 0.013 + 77.0); c = mix(c, c * vec3(0.62, 0.58, 0.55), smoothstep(0.56, 0.66, la + (m - 0.5) * 0.16) * (0.35 + 0.65 * kies) * (1.0 - a.b)); c = mix(c, c * vec3(1.06, 0.90, 0.76), smoothstep(0.55, 0.68, lb) * 0.8); float salz = smoothstep(0.66, 0.74, fbm(p * 0.011 + 140.0) + (m - 0.5) * 0.12) * (1.0 - kies) * (1.0 - a.b) * (1.0 - steil); vec3 sr = zelle(p * 0.9 + (vn(p * 2.0) - 0.5) * 0.3); c = mix(c, vec3(0.60, 0.54, 0.44) * (0.86 + 0.22 * f) * (1.0 + 0.10 * (1.0 - smoothstep(0.02, 0.09, sr.y)) * near), salz * 0.75);
	// Rippeln vom Wind, auf den Dünen stark
	float rw = p.x * 0.80 + p.y * 0.60 + (vn(p * 0.16) - 0.5) * 5.0 + (vn(p * 0.7) - 0.5) * 0.55, rip = sin(rw * 8.5) * (0.55 + 0.45 * vn(p * 0.5 + 11.0)), duene = smoothstep(0.15, 0.75, a.b + (m - 0.5) * 0.3), rk = mix(0.28 * (1.0 - kies), 1.0, duene) * mid * (1.0 - steil);
	c = mix(c, mix(vec3(0.505, 0.385, 0.225), vec3(0.575, 0.455, 0.285), f) * (0.88 + 0.20 * g1), duene); c *= 1.0 + 0.085 * rip * rk * mix(0.35, 1.0, near);
	// Hänge: Fels in Schichten
	float sch = wp.y * 1.25 + (fbm(p * 0.22) - 0.5) * 2.4, lage = fract(sch), sid = h21(vec2(floor(sch), 5.0)); vec3 fels = mix(vec3(0.270, 0.200, 0.132), vec3(0.430, 0.342, 0.230), sid) * (0.62 + 0.46 * f) * (0.76 + 0.44 * g1) * mix(0.62, 1.0, smoothstep(0.0, 0.16, lage)); c = mix(c, fels, steil * (1.0 - duene) * 0.92);
	// Wadi: heller Lehm mit Trockenrissen, Geröll in der Mitte
	float wadi = smoothstep(0.22, 0.95, b.b + (m - 0.5) * 0.7); vec3 r1 = zelle(p * 1.7 + (vn(p * 3.0) - 0.5) * 0.35); float riss = (1.0 - smoothstep(0.02, 0.07, r1.y)) * near; vec3 lehm = mix(vec3(0.375, 0.290, 0.188), vec3(0.455, 0.362, 0.248), r1.z) * (0.80 + 0.28 * f) * (0.90 + 0.20 * g1) * (1.0 - 0.55 * riss); lehm = mix(lehm, steinc, st1 * step(0.55, m)); c = mix(c, lehm, wadi * (1.0 - steil * 0.6));
	// Kamelgras färbt den Boden, darunter dunklere Büschel
	c = mix(c, vec3(0.265, 0.232, 0.118) * (0.62 + 0.62 * f) * (0.72 + 0.56 * g1), smoothstep(0.25, 0.95, b.g + (m - 0.5) * 0.6) * 0.42);
	// Hain: Laub und Schatten, stellenweise grün
	vec3 hain = mix(vec3(0.262, 0.195, 0.112), vec3(0.165, 0.172, 0.064), smoothstep(0.46, 0.62, fbm(p * 0.8 + 3.0))) * (0.60 + 0.52 * f) * (0.70 + 0.60 * g1); c = mix(c, hain, smoothstep(0.25, 0.75, b.r + (m - 0.5) * 0.5) * 0.85);
	// Dorfboden: festgetretener Lehm mit Spreu
	vec3 dorf = mix(vec3(0.395, 0.305, 0.198), vec3(0.470, 0.375, 0.255), m) * (0.74 + 0.34 * f) * (0.84 + 0.32 * g1); c = mix(c, dorf, smoothstep(0.18, 0.62, a.a + (m - 0.5) * 0.5));
	// bewässertes Beet: dunkle Erde, grüne Reihen
	float row = dot(p, vec2(0.35, 0.94)), gr = smoothstep(0.10, 0.75, sin(row * 6.6 + m * 0.6) + (vn(p * 5.0) - 0.5) * 0.9); vec3 beet = mix(vec3(0.150, 0.102, 0.062), vec3(0.105, 0.172, 0.046), gr * 0.85) * (0.60 + 0.60 * f) * (0.70 + 0.60 * g1); c = mix(c, beet, smoothstep(0.35, 0.65, a.g + (m - 0.5) * 0.25));
	// Piste: hell gefahren, zwei dunklere Spuren, Steine am Rand
	float ps = smoothstep(0.28, 0.72, a.r + (m - 0.5) * 0.45); vec3 piste = mix(vec3(0.440, 0.348, 0.232), vec3(0.525, 0.428, 0.300), f) * (0.86 + 0.28 * g1); piste *= 1.0 - 0.16 * smoothstep(0.55, 0.72, a.r) * (1.0 - smoothstep(0.80, 0.94, a.r)); piste = mix(piste, steinc2, st2 * 0.5 * (1.0 - smoothstep(0.5, 0.9, a.r))); c = mix(c, piste, ps);
	// ausgefahrene Nebenspuren begleiten die Piste
	float nb = smoothstep(0.045, 0.0, abs(a.r - 0.13 - 0.05 * (n - 0.5))) + smoothstep(0.05, 0.0, abs(a.r - 0.24 + 0.05 * (vn(p * 0.05) - 0.5))); c = mix(c, c * 0.80, clamp(nb, 0.0, 1.0) * (1.0 - ps) * smoothstep(0.30, 0.55, vn(p * 0.035 + 3.0)) * 0.7);
	c = mix(c, vec3(0.085, 0.066, 0.048) * (0.55 + f), smoothstep(0.15, 0.75, b.a + (m - 0.5) * 0.5) * 0.72);
	float fresh = 1.0 - COLOR.r; if (fresh > 0.01) { float cl = vn(p * 13.0) * 0.6 + vn(p * 29.0) * 0.4; vec3 raw = mix(vec3(0.290, 0.205, 0.122), vec3(0.420, 0.312, 0.196), cl) * (0.74 + 0.5 * g1); c = mix(c, raw, smoothstep(0.15, 0.7, fresh + (m - 0.5) * 0.5)); }
	c *= mix(1.0, COLOR.g, 0.45 + 0.55 * smoothstep(0.0, 0.3, fresh)); ALBEDO = c * 0.86; AO = COLOR.g; AO_LIGHT_AFFECT = 0.35;
	vec3 nn = vec3((vn(p * 4.0 + vec2(0.2, 0.0)) - vn(p * 4.0 - vec2(0.2, 0.0))) * 0.30, 0.0, (vn(p * 4.0 + vec2(0.0, 0.2)) - vn(p * 4.0 - vec2(0.0, 0.2))) * 0.30) * mid;
	nn += vec3(0.80, 0.0, 0.60) * cos(rw * 8.5) * 0.42 * rk * (1.0 - ps) * (1.0 - wadi); nn += vec3(0.35, 0.0, 0.94) * cos(row * 6.6) * 0.35 * smoothstep(0.4, 0.6, a.g) * mid;
	vec2 zs = vec2(dFdx(z.x), dFdy(z.x)); nn += vec3(fract(z.z * 13.0) - 0.5, 0.0, fract(z.z * 17.0) - 0.5) * st1 * 0.9 * max(kies, wadi * 0.7);
	nn += vec3(vn(p * 11.0 + vec2(0.1, 0.0)) - vn(p * 11.0 - vec2(0.1, 0.0)), 0.0, vn(p * 11.0 + vec2(0.0, 0.1)) - vn(p * 11.0 - vec2(0.0, 0.1))) * (1.1 * (1.0 - COLOR.r) + 0.9 * steil) * near;
	NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(nn, 0.0)).xyz); ROUGHNESS = 0.97; SPECULAR = 0.12;
}
