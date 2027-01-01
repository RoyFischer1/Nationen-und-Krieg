shader_type spatial;
render_mode cull_disabled;
// Dachdeckung. COLOR.a: 0,1 Stroh, 0,3 Ziegel, 0,5 Schindeln, 0,7 Beton oder Dachpappe. UV.x längs des Firsts, UV.y die Schräge hinauf, beides in m
global uniform float winter; const vec3 SCHNEE = vec3(0.770, 0.805, 0.860);
varying float tn; varying vec3 wn;
float h21(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h21(i), h21(i + vec2(1,0)), f.x), mix(h21(i + vec2(0,1)), h21(i + vec2(1,1)), f.x), f.y); }
float fb(vec2 p) { return vn(p) * 0.52 + vn(p * 2.1 + 3.7) * 0.27 + vn(p * 4.3 + 8.1) * 0.14 + vn(p * 8.7 + 1.3) * 0.07; }
vec3 beule(vec3 n, vec3 vp, float h, float k) { vec3 a = dFdx(vp), b = dFdy(vp); vec3 r1 = cross(b, n), r2 = cross(n, a); float d = dot(a, r1); vec3 g = sign(d) * (dFdx(h) * r1 + dFdy(h) * r2); return normalize(abs(d) * n - g * k); }
void vertex() { vec3 o = MODEL_MATRIX[3].xyz; tn = fract(sin(dot(o.xz, vec2(12.98, 78.23))) * 43758.5); wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); }
void fragment() {
	vec2 u = UV + tn * vec2(13.0, 5.0); vec3 c = COLOR.rgb; float h, k, ao = 1.0, rau = 0.95, d = length(VERTEX), nah = 1.0 - smoothstep(25.0, 90.0, d), fa = COLOR.a, fleck = fb(u * vec2(0.55, 0.40));
	if (fa < 0.2) { // Stroh: Halme die Schräge hinab, unregelmässige Lagen, nach Norden Moos
		float w = vn(u * vec2(2.0, 1.1)) * 0.25, a = vn(vec2((u.x + w * 0.12) * 46.0, u.y * 2.6)), b = vn(vec2((u.x + w * 0.12) * 150.0, u.y * 7.0)), l = fract(u.y * 1.55 + vn(vec2(u.x * 9.0, floor(u.y * 1.55))) * 0.12); float kante = smoothstep(0.0, 0.10, l) * smoothstep(1.0, 0.86, l);
		h = a * 0.45 + b * 0.35 + l * -0.35; c *= mix(0.55, 1.42, a * 0.55 + b * 0.45) * mix(0.80, 1.0, kante) * (0.74 + 0.52 * fleck); c = mix(c, vec3(dot(c, vec3(0.34))) * vec3(1.0, 0.97, 0.90), 0.35 + 0.35 * vn(u * vec2(0.8, 0.5) + 7.0)); c = mix(c, vec3(0.105, 0.120, 0.045) * (0.7 + 0.6 * b), smoothstep(0.56, 0.72, fb(u * 0.8 + 21.0)) * 0.60); k = 0.022; ao = mix(0.6, 1.0, kante * (0.4 + 0.6 * a)); }
	else if (fa < 0.4) { // Pfannen: Reihen mit Wölbung, einzelne heller, Flechten
		vec2 z = vec2(u.x * 5.0, u.y * 3.6); vec2 i = floor(z), f = fract(z); float s = 0.5 + 0.5 * sin(f.x * 6.2832); h = s * 0.55 + (1.0 - f.y) * 0.75; float e = h21(i), fuge = smoothstep(0.0, 0.10, f.y) * smoothstep(1.0, 0.93, f.y); c *= (0.80 + 0.42 * e * e) * mix(0.55, 1.0, fuge) * (0.78 + 0.30 * s) * (0.82 + 0.36 * fleck); c = mix(c, vec3(0.27, 0.27, 0.20), smoothstep(0.62, 0.72, fb(u * 3.1 + 5.0)) * 0.45); c = mix(c, vec3(0.08, 0.10, 0.04), smoothstep(0.60, 0.75, fb(u * 1.1 + 31.0)) * 0.5); k = 0.040; ao = mix(0.55, 1.0, fuge); rau = 0.82; }
	else if (fa < 0.6) { // Schindeln: versetzte graue Brettchen
		float r = floor(u.y * 4.2); vec2 z = vec2(u.x * 7.5 + h21(vec2(r, 3.0)) * 5.0, u.y * 4.2); vec2 i = vec2(floor(z.x), r), f = fract(z); float e = h21(i), fu = smoothstep(0.0, 0.05, f.x) * smoothstep(1.0, 0.95, f.x), un = smoothstep(0.0, 0.14, f.y + (e - 0.5) * 0.12), fs = vn(vec2(u.x * 70.0, u.y * 3.0 + e * 9.0)); h = (1.0 - f.y) * 0.7 + fs * 0.2 + fu * 0.2 + e * 0.25; c *= (0.62 + 0.80 * e) * mix(0.35, 1.0, fu) * mix(0.45, 1.0, un) * (0.72 + 0.56 * fs) * (0.8 + 0.4 * fleck); c = mix(c, vec3(0.095, 0.115, 0.045), smoothstep(0.58, 0.74, fb(u * 1.3 + 9.0)) * 0.55); k = 0.022; ao = mix(0.5, 1.0, fu * un); }
	else { float a = fb(u * 3.0), b = vn(u * 60.0), n = smoothstep(0.03, 0.0, abs(fract(u.x * 1.0) - 0.5)); h = a * 0.4 + b * 0.1 - n * 0.3; c *= (0.72 + 0.55 * a) * (0.92 + 0.16 * b) * (1.0 - 0.35 * n); c = mix(c, c * 0.55, smoothstep(0.55, 0.75, fb(u * vec2(1.6, 0.4) + 3.0)) * 0.6); k = 0.010; }
	if (fa > 0.8) { ALBEDO = SCHNEE * (0.95 + 0.06 * vn(u * 1.3)); NORMAL = beule(NORMAL, VERTEX, fb(u * vec2(1.1, 0.6)), 0.05 * mix(0.35, 1.0, nah)); ROUGHNESS = 0.9; SPECULAR = 0.16; }
	else {
	// Schneedecke: dick, an der Traufe und um den First abgerutscht oder verweht
	if (winter > 0.5) { float f1 = fb(u * vec2(0.45, 0.30) + 3.0), f2 = vn(u * vec2(7.0, 2.2)), s = smoothstep(0.17, 0.25, f1 + 0.03 * f2) * smoothstep(0.02, 0.16, UV.y + 0.08 * f2 - 0.04) * smoothstep(-0.05, 0.12, abs(wn.y)); c = mix(c, SCHNEE * (0.95 + 0.06 * vn(u * 1.3)), s); h = mix(h, 0.6 + 0.5 * fb(u * vec2(1.1, 0.6)), s); k = mix(k, 0.05, s); ao = mix(ao, 1.0, s); rau = mix(rau, 0.85, s); }
	ALBEDO = c; NORMAL = beule(NORMAL, VERTEX, h, k * mix(0.35, 1.0, nah)); ROUGHNESS = rau; SPECULAR = 0.15; AO = ao; AO_LIGHT_AFFECT = 0.4;
	}
}
