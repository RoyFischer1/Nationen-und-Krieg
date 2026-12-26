shader_type spatial;
// Bodenarten aus der Karte "splat": R Weg, G Acker, B Trockenheit
uniform sampler2D splat : filter_linear_mipmap, repeat_disable;
uniform float size = 400.0;
varying vec3 wp;
float h21(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(h21(i), h21(i + vec2(1,0)), f.x), mix(h21(i + vec2(0,1)), h21(i + vec2(1,1)), f.x), f.y); }
float fbm(vec2 p) { return vn(p) * 0.5 + vn(p * 2.13 + 7.0) * 0.27 + vn(p * 4.7 + 3.0) * 0.15 + vn(p * 11.0) * 0.08; }
void vertex() { wp = VERTEX; }
void fragment() {
	vec2 p = wp.xz;
	float dist = length(VERTEX);
	float near = 1.0 - smoothstep(12.0, 55.0, dist);
	float g1 = mix(0.5, vn(p * 34.0) * 0.6 + vn(p * 71.0) * 0.4, near);
	float n = fbm(p * 0.09), m = fbm(p * 0.9), f = mix(fbm(p * 7.0), 0.5, smoothstep(40.0, 140.0, dist));
	vec4 s = texture(splat, p / size + 0.5 + (vec2(vn(p * 1.3), vn(p * 1.3 + 40.0)) - 0.5) * 0.0025);
	vec3 grass = mix(vec3(0.105, 0.135, 0.040), vec3(0.200, 0.195, 0.070), clamp(n * 1.5 - 0.35 + s.b * 0.6, 0.0, 1.0));
	grass *= (0.50 + 0.36 * m + 0.40 * f) * (0.62 + 0.76 * g1);
	vec3 soil = vec3(0.155, 0.105, 0.062) * (0.45 + 0.35 * m + 0.45 * f) * (0.6 + 0.8 * g1);
	float fade = 1.0 - smoothstep(70.0, 220.0, dist);
	float fur = sin((p.x * 0.35 + p.y * 0.94) * 6.0 + m * 0.8);
	soil *= 1.0 + 0.22 * fur * fade;
	vec3 road = vec3(0.30, 0.235, 0.155) * (0.45 + 0.28 * m + 0.42 * f) * (0.72 + 0.56 * g1);
	road = mix(road, vec3(0.36, 0.33, 0.28) * (0.5 + 0.5 * g1), smoothstep(0.80, 0.88, vn(p * 9.0)) * near * 0.7);
	vec3 c = mix(grass, soil, smoothstep(0.35, 0.65, s.g + (m - 0.5) * 0.25));
	c = mix(c, road, smoothstep(0.3, 0.7, s.r + (m - 0.5) * 0.45));
	ALBEDO = c;
	float acker = smoothstep(0.4, 0.6, s.g) * (1.0 - s.r);
	vec3 nn = vec3((vn(p * 5.0 + vec2(0.2, 0.0)) - vn(p * 5.0 - vec2(0.2, 0.0))) * 0.35, 0.0, (vn(p * 5.0 + vec2(0.0, 0.2)) - vn(p * 5.0 - vec2(0.0, 0.2))) * 0.35) * fade;
	nn += vec3(0.35, 0.0, 0.94) * cos((p.x * 0.35 + p.y * 0.94) * 6.0 + m * 0.8) * 0.35 * acker * fade;
	NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(nn, 0.0)).xyz);
	ROUGHNESS = 0.96; SPECULAR = 0.2;
}
