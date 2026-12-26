shader_type spatial;
// Lack, Staub und Abrieb aus der Lage am Fahrzeug; Vertexfarbe = Grundton, Alpha = Metallglanz
varying vec3 lp;
float h31(vec3 p) { p = fract(p * vec3(127.1, 311.7, 74.7)); p += dot(p, p.yzx + 19.19); return fract((p.x + p.y) * p.z); }
float vn(vec3 p) {
	vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(h31(i), h31(i + vec3(1,0,0)), f.x), mix(h31(i + vec3(0,1,0)), h31(i + vec3(1,1,0)), f.x), f.y),
		mix(mix(h31(i + vec3(0,0,1)), h31(i + vec3(1,0,1)), f.x), mix(h31(i + vec3(0,1,1)), h31(i + vec3(1,1,1)), f.x), f.y), f.z);
}
uniform float dust_height = 1.0;
uniform float dust = 0.6;
uniform float low = 1.0;
void vertex() { lp = VERTEX; }
void fragment() {
	float n = vn(lp * 3.0) * 0.5 + vn(lp * 11.0) * 0.3 + vn(lp * 40.0) * 0.2;
	vec3 base = COLOR.rgb * (0.86 + 0.28 * n);
	float d = clamp(1.0 - lp.y / dust_height, 0.0, 1.0) * dust * low;
	d = clamp(d * (0.5 + 1.1 * n), 0.0, 0.85);
	vec3 up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	d = max(d, smoothstep(0.7, 1.0, up.y) * 0.22 * smoothstep(0.35, 0.7, n) * dust);
	ALBEDO = mix(base, vec3(0.165, 0.125, 0.082), d);
	METALLIC = COLOR.a < 0.99 ? 0.55 * (1.0 - d) : 0.0;
	ROUGHNESS = mix(COLOR.a < 0.99 ? 0.42 : 0.62 + 0.15 * n, 0.95, d);
}
