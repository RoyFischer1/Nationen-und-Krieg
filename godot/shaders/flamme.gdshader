shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, cull_disabled, blend_premul_alpha, fog_disabled;
// Züngelnde Flamme auf einer stehenden Fläche. INSTANCE_CUSTOM: x Alter 0..1, y Zufall, z Kraft, w > 0 = Strahlstück (Fläche liegt längs der Fluglinie)
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
varying vec4 cus; varying vec3 wp;
float h21(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h21(i), h21(i + vec2(1,0)), f.x), mix(h21(i + vec2(0,1)), h21(i + vec2(1,1)), f.x), f.y); }
float fbm(vec2 p) { return vn(p) * 0.52 + vn(p * 2.1 + 7.3) * 0.28 + vn(p * 4.3 + 1.7) * 0.14 + vn(p * 8.9 + 3.1) * 0.06; }
varying float tief; // Tiefe im Blickraum; VERTEX selbst würde nach vertex() noch einmal transformiert
void vertex() {
	cus = INSTANCE_CUSTOM; vec3 o = MODEL_MATRIX[3].xyz, up = MODEL_MATRIX[1].xyz; float w = length(MODEL_MATRIX[0].xyz);
	vec3 look = CAMERA_POSITION_WORLD - o; vec3 side = normalize(cross(up, look)) * w; vec3 p = o + side * VERTEX.x + up * VERTEX.y;
	wp = p; vec4 c = VIEW_MATRIX * vec4(p, 1.0); POSITION = PROJECTION_MATRIX * c; tief = c.z;
}
vec3 glut(float t) { return mix(mix(vec3(0.30, 0.018, 0.002), vec3(1.55, 0.24, 0.015), smoothstep(0.05, 0.40, t)), mix(vec3(2.6, 0.85, 0.07), vec3(3.4, 1.9, 0.42), smoothstep(0.72, 1.0, t)), smoothstep(0.40, 0.80, t)); }
void fragment() {
	float x = UV.x * 2.0 - 1.0, y = 1.0 - UV.y, s = cus.y * 57.0, T = TIME, heat;
	if (cus.w < 0.5) {
		// steht am Boden: unten breit, nach oben in Zungen zerrissen; das Rauschen steigt mit
		float sp = 1.35 + 0.5 * cus.y, sway = (vn(vec2(y * 1.4 - T * sp * 0.9, s)) - 0.5) * 0.75 * y; float q = x + sway;
		float n = fbm(vec2(q * 2.1 + s, y * 1.9 - T * sp * 1.7)), m = fbm(vec2(q * 4.6 - s, y * 3.4 - T * sp * 2.9));
		float breit = mix(0.92, 0.20, pow(y, 0.75)) * (0.72 + 0.55 * n); float rand = 1.0 - abs(q) / max(breit, 0.02);
		heat = rand * 0.95 + (n - 0.5) * 1.15 + (m - 0.5) * 0.55 - y * 0.62; heat *= smoothstep(0.0, 0.10, y) * smoothstep(1.0, 0.72, y + (m - 0.5) * 0.35);
	} else {
		// Strahlstück: Kern vorn, ausgefranste Ränder, Wirbel wandern nach hinten
		float n = fbm(vec2(y * 2.6 + T * 5.0 + s, x * 2.0 + s)), m = fbm(vec2(y * 6.0 + T * 8.5 - s, x * 4.5));
		float ro = length(vec2(x * 1.05, (y - 0.5) * 2.0)); heat = (1.0 - ro) * 1.15 + (n - 0.5) * 1.5 + (m - 0.5) * 0.7;
	}
	heat *= cus.z; float a = smoothstep(0.10, 0.34, heat);
	float d = texture(depth_tex, SCREEN_UV).r; vec4 w = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, d, 1.0); a *= clamp((tief - w.z / w.w) / 0.25, 0.0, 1.0);
	a *= smoothstep(0.0, 0.10, cus.x) * smoothstep(1.0, 0.70, cus.x);
	vec3 c = glut(clamp(heat * 0.95, 0.0, 1.0)); ALBEDO = c * a; ALPHA = a * mix(0.55, 0.90, smoothstep(0.2, 0.7, heat));
}
