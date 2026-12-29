shader_type spatial;
// Bodenarten. splat_a: R Weg, G Acker, B Stoppeln, A blanke Erde (Hof). splat_b: R Wald, G Trockenheit, B Ufer, A aufgewühlt/verbrannt
uniform sampler2D splat_a : filter_linear_mipmap, repeat_disable;
uniform sampler2D splat_b : filter_linear, repeat_disable;
uniform sampler2D splat_c : filter_linear_mipmap, repeat_disable, hint_default_black; // Ukraine: R Sonnenblumen, G Weizen
uniform float steppe = 0.0;
uniform vec2 size = vec2(1200.0);
varying vec3 wp;
float h21(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(h21(i), h21(i + vec2(1,0)), f.x), mix(h21(i + vec2(0,1)), h21(i + vec2(1,1)), f.x), f.y); }
float fbm(vec2 p) { return vn(p) * 0.5 + vn(p * 2.13 + 7.0) * 0.27 + vn(p * 4.7 + 3.0) * 0.15 + vn(p * 11.0) * 0.08; }
void vertex() { wp = VERTEX; }
void fragment() {
	vec2 p = wp.xz + 2000.0;
	float dist = length(VERTEX);
	float near = 1.0 - smoothstep(12.0, 55.0, dist);
	float g1 = mix(0.5, vn(p * 34.0) * 0.6 + vn(p * 71.0) * 0.4, near);
	float n = fbm(p * 0.09), m = fbm(p * 0.9), f = mix(fbm(p * 7.0), 0.5, smoothstep(40.0, 140.0, dist));
	vec2 uv = (wp.xz + (vec2(vn(p * 0.45), vn(p * 0.45 + 40.0)) - 0.5) * 1.6 + (vec2(vn(p * 2.6), vn(p * 2.6 + 40.0)) - 0.5) * 0.35) / size;
	vec4 a = texture(splat_a, uv), b = texture(splat_b, uv);
	vec4 kc = steppe > 0.5 ? texture(splat_c, uv) : vec4(0.0);
	// ausserhalb der Karte: Felder und Wald aus Rauschen
	float out_ = max(max(-uv.x, uv.x - 1.0) * size.x, max(-uv.y, uv.y - 1.0) * size.y);
	if (out_ > 0.0 && steppe > 0.5) { float k = smoothstep(0.0, 14.0, out_); vec2 fl = vec2(p.x * 0.94 - p.y * 0.35, p.x * 0.35 + p.y * 0.94) / vec2(176.0, 124.0), c = floor(fl), ff = abs(fract(fl) - 0.5); float t = h21(c), rain = step(ff.x, 0.490) * step(ff.y, 0.486); a = mix(a, vec4(0.0, step(0.60, t) * step(t, 0.77) * rain, step(0.46, t) * step(t, 0.60) * rain, 0.0), k); b = mix(b, vec4(0.0, n, 0.0, 0.0), k); kc = mix(kc, vec4(step(0.30, t) * step(t, 0.46) * rain, step(t, 0.30) * rain, 0.0, 0.0), k); }
	else if (out_ > 0.0) { float k = smoothstep(0.0, 14.0, out_); vec2 c = floor(vec2(p.x * 0.94 - p.y * 0.35, p.x * 0.35 + p.y * 0.94) / vec2(150.0, 34.0)); float t = h21(c); a = mix(a, vec4(0.0, step(t, 0.25), step(0.25, t) * step(t, 0.5), 0.0), k); b = mix(b, vec4(0.0, n, 0.0, 0.0), k); }
	vec3 grass = mix(vec3(0.105, 0.135, 0.040), vec3(0.200, 0.195, 0.070), clamp(n * 1.5 - 0.35 + b.g * 0.6, 0.0, 1.0));
	grass *= (0.50 + 0.36 * m + 0.40 * f) * (0.62 + 0.76 * g1);
	vec3 soil = vec3(0.155, 0.105, 0.062) * (0.45 + 0.35 * m + 0.45 * f) * (0.6 + 0.8 * g1);
	float fade = 1.0 - smoothstep(70.0, 240.0, dist);
	float row = dot(p, vec2(0.35, 0.94));
	float fur = sin(row * 6.0 + m * 0.8);
	soil *= 1.0 + 0.22 * fur * fade;
	if (steppe > 0.5) { grass = mix(vec3(0.120, 0.132, 0.042), vec3(0.245, 0.215, 0.088), clamp(n * 1.5 - 0.25 + b.g * 0.7, 0.0, 1.0)) * (0.50 + 0.36 * m + 0.40 * f) * (0.62 + 0.76 * g1); soil *= vec3(0.42, 0.45, 0.52); }
	vec3 stub = mix(vec3(0.30, 0.235, 0.11), vec3(0.20, 0.155, 0.08), 0.5 + 0.5 * sin(row * 21.0 + m) * near) * (0.5 + 0.3 * m + 0.45 * f) * (0.65 + 0.7 * g1);
	vec3 road = vec3(0.30, 0.235, 0.155) * (0.45 + 0.28 * m + 0.42 * f) * (0.72 + 0.56 * g1);
	road = mix(road, vec3(0.36, 0.33, 0.28) * (0.5 + 0.5 * g1), smoothstep(0.80, 0.88, vn(p * 9.0)) * near * 0.7);
	if (steppe > 0.5) { road *= vec3(0.84, 0.80, 0.60); stub *= vec3(1.02, 1.02, 0.86); }
	vec3 litter = mix(vec3(0.115, 0.080, 0.045), vec3(0.075, 0.085, 0.030), smoothstep(0.4, 0.6, m)) * (0.55 + 0.45 * f) * (0.6 + 0.8 * g1);
	vec3 c = mix(grass, soil, smoothstep(0.35, 0.65, a.g + (m - 0.5) * 0.25));
	c = mix(c, stub, smoothstep(0.35, 0.65, a.b + (m - 0.5) * 0.2));
	if (steppe > 0.5) {
		// Kulturen: nah steht die Pflanze selbst darauf, von weitem trägt der Boden ihre Farbe
		float weit = smoothstep(90.0, 175.0, dist), ws = smoothstep(0.35, 0.65, kc.r + (m - 0.5) * 0.15), ww = smoothstep(0.35, 0.65, kc.g + (m - 0.5) * 0.15), wind = vn(p * vec2(0.055, 0.11) + 5.0);
		vec3 wz = mix(vec3(0.150, 0.108, 0.055), vec3(0.360, 0.262, 0.112) * (0.84 + 0.30 * wind + 0.10 * sin(row * 5.0) * fade), max(weit, 0.35)) * (0.62 + 0.22 * m + 0.30 * f);
		vec2 kz = vec2(p.x * 0.94 - p.y * 0.35, row) / vec2(0.62, 0.833); float kopf = 1.0 - smoothstep(0.20, 0.42, length(fract(kz + (vec2(h21(floor(kz)), h21(floor(kz) + 9.0)) - 0.5) * 0.3) - 0.5)); kopf = mix(kopf, 0.34, smoothstep(120.0, 260.0, dist));
		vec3 sb = mix(soil * 1.1, mix(vec3(0.085, 0.118, 0.036), vec3(0.44, 0.290, 0.028), kopf) * (0.75 + 0.35 * m), weit);
		c = mix(c, wz, ww); c = mix(c, sb, ws);
	}
	c = mix(c, litter, smoothstep(0.25, 0.75, b.r + (m - 0.5) * 0.5) * 0.9);
	c = mix(c, road * 0.8, smoothstep(0.25, 0.7, a.a + (m - 0.5) * 0.7));
	c = mix(c, road, smoothstep(0.3, 0.7, a.r + (m - 0.5) * 0.45));
	c = mix(c, vec3(0.15, 0.12, 0.075) * (0.5 + 0.6 * f) * (0.7 + 0.6 * g1), smoothstep(0.4, 0.8, b.b + (m - 0.5) * 0.4) * 0.8);
	c = mix(c, vec3(0.045, 0.036, 0.027) * (0.5 + f), smoothstep(0.15, 0.7, b.a + (m - 0.5) * 0.5) * 0.85);
	float fresh = 1.0 - COLOR.r; if (fresh > 0.01) { float cl = vn(p * 13.0) * 0.6 + vn(p * 29.0) * 0.4; vec3 raw = mix(vec3(0.085, 0.058, 0.036), vec3(0.165, 0.115, 0.070), cl) * (0.7 + 0.5 * g1); c = mix(c, raw, smoothstep(0.15, 0.7, fresh + (m - 0.5) * 0.5)); }
	c *= COLOR.g;
	ALBEDO = c; AO = COLOR.g; AO_LIGHT_AFFECT = 0.35;
	float acker = smoothstep(0.4, 0.6, a.g) * (1.0 - a.r);
	vec3 nn = vec3((vn(p * 5.0 + vec2(0.2, 0.0)) - vn(p * 5.0 - vec2(0.2, 0.0))) * 0.35, 0.0, (vn(p * 5.0 + vec2(0.0, 0.2)) - vn(p * 5.0 - vec2(0.0, 0.2))) * 0.35) * fade;
	nn += vec3(0.35, 0.0, 0.94) * cos(row * 6.0 + m * 0.8) * 0.35 * acker * fade;
	nn += vec3(vn(p * 11.0 + vec2(0.1, 0.0)) - vn(p * 11.0 - vec2(0.1, 0.0)), 0.0, vn(p * 11.0 + vec2(0.0, 0.1)) - vn(p * 11.0 - vec2(0.0, 0.1))) * 1.1 * (1.0 - COLOR.r) * near;
	NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(nn, 0.0)).xyz);
	ROUGHNESS = mix(0.96, 0.6, b.b * 0.6); SPECULAR = 0.2;
}
