shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, unshaded, shadows_disabled;
// Rauchspur einer Rakete als Band zur Kamera. UV.x Weg in m, UV.y quer -1..1; UV2.x Alter in s, UV2.y Eigenart; NORMAL Querrichtung
global uniform vec3 sonne; uniform vec3 hell : source_color = vec3(0.86, 0.85, 0.83); uniform vec3 dunkel : source_color = vec3(0.50, 0.50, 0.51);
varying vec3 quer; varying vec3 ort;
float h21(vec2 p) { p = fract(p * vec2(0.1031, 0.1130)); p += dot(p, p.yx + 33.33); return fract((p.x + p.y) * p.x); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h21(i), h21(i + vec2(1, 0)), f.x), mix(h21(i + vec2(0, 1)), h21(i + vec2(1, 1)), f.x), f.y); }
void vertex() { quer = NORMAL; ort = VERTEX; }
void fragment() {
	float v = UV.y, alt = UV2.x, s = UV.x + UV2.y * 91.0; vec2 q = vec2(s * 0.80, v * 1.5 + UV2.y * 37.0 + alt * 0.12);
	float n = vn(q) * 0.55 + vn(q * 2.3 + 11.0) * 0.30 + vn(q * 5.1 + 5.0) * 0.15, wolke = vn(vec2(s * 0.16, UV2.y * 7.0));
	float dichte = smoothstep(1.02, 0.25, abs(v) + (n - 0.42) * (0.75 + 0.10 * alt)); dichte *= 0.62 + 0.55 * n; dichte *= mix(1.0, 0.45 + 0.9 * wolke, clamp(alt * 0.3, 0.0, 1.0));
	vec3 zur = normalize(CAMERA_POSITION_WORLD - ort), nr = normalize(quer * (v + (n - 0.5) * 0.7) + zur * sqrt(max(0.05, 1.0 - v * v))); float l = clamp(dot(nr, sonne) * 0.5 + 0.55, 0.0, 1.0);
	ALBEDO = mix(dunkel, hell, l * (0.75 + 0.35 * n)); ALPHA = clamp(dichte * COLOR.a, 0.0, 1.0);
}
