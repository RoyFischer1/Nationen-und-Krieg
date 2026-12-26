shader_type spatial;
render_mode depth_draw_always, shadows_disabled, cull_disabled;
// Fluss: Tiefe aus der Entfernung zum Ufer (UV.x), kleine Wellen mit der Strömung
varying vec3 wp;
float h21(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h21(i), h21(i + vec2(1,0)), f.x), mix(h21(i + vec2(0,1)), h21(i + vec2(1,1)), f.x), f.y); }
float wave(vec2 p) { return vn(p * vec2(1.0, 0.7) - vec2(0.0, TIME * 0.8)) + 0.5 * vn(p * 2.6 - vec2(TIME * 0.3, TIME * 1.4)) + 0.25 * vn(p * 6.0 + vec2(TIME * 0.6, -TIME * 1.9)); }
void vertex() { wp = VERTEX; }
void fragment() {
	vec2 p = wp.xz; float e = 0.12; float k = 0.09 * (1.0 - smoothstep(60.0, 260.0, length(VERTEX)));
	vec3 n = normalize(vec3((wave(p - vec2(e, 0.0)) - wave(p + vec2(e, 0.0))) * k / e, 1.0, (wave(p - vec2(0.0, e)) - wave(p + vec2(0.0, e))) * k / e));
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	float edge = smoothstep(29.0, 18.0, abs(UV.x));
	ALBEDO = mix(vec3(0.10, 0.095, 0.06), vec3(0.028, 0.042, 0.036), edge);
	ALPHA = mix(0.45, 0.93, edge); ROUGHNESS = 0.07; SPECULAR = 0.6; METALLIC = 0.0;
}
