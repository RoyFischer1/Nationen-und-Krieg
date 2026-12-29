shader_type spatial;
global uniform float wueste;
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
void vertex() { lp = VERTEX; ln = NORMAL; }
void fragment() {
	float near = 1.0 - smoothstep(14.0, 45.0, length(VERTEX));
	float big = vn(lp * 2.3), mid = vn(lp * 9.0), fine = vn(lp * 46.0), n = big * 0.45 + mid * 0.33 + fine * 0.22;
	vec3 base = COLOR.rgb * (0.80 + 0.40 * n);
	// senkrechte Laufspuren, ausgeblichene Oberseiten
	float streak = vn(vec3(lp.x * 26.0, lp.y * 1.6, lp.z * 26.0)); base *= 1.0 - 0.18 * smoothstep(0.55, 0.85, streak) * (1.0 - abs(ln.y)); base = mix(base, base * 1.18 + 0.008, smoothstep(0.5, 1.0, ln.y) * 0.6);
	float d = clamp(1.0 - lp.y / dust_height, 0.0, 1.0) * dust * low; d = clamp(d * (0.35 + 1.3 * n), 0.0, 0.85);
	float splash = smoothstep(0.60, 0.74, vn(lp * 15.0) * 0.55 + mid * 0.45) * smoothstep(dust_height * 1.15, dust_height * 0.35, lp.y) * dust * low; d = max(d, splash * 0.8);
	vec3 up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz; d = max(d, smoothstep(0.7, 1.0, up.y) * 0.26 * smoothstep(0.35, 0.7, n) * dust);
	ALBEDO = mix(base, mix(vec3(0.165, 0.125, 0.082), vec3(0.385, 0.290, 0.180), wueste) * (0.8 + 0.4 * fine), d);
	METALLIC = COLOR.a < 0.99 ? 0.55 * (1.0 - d) : 0.0;
	ROUGHNESS = mix(COLOR.a < 0.99 ? 0.38 : 0.50 + 0.22 * n, 0.95, d);
	if (near > 0.02) { float h = (big * 0.006 + fine * 0.0010 + splash * 0.004); vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1); vec3 gr = sign(det) * (dFdx(h) * r1 + dFdy(h) * r2); NORMAL = normalize(abs(det) * NORMAL - gr * near); }
}
