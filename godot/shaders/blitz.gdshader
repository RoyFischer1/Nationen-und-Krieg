shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, cull_disabled, fog_disabled;
// Mündungsblitz: x Kraft, y Zufall, z 0 Zunge längs der Achse / 1 Stern zur Kamera, w Drehung
uniform sampler2D tz : filter_linear_mipmap, repeat_disable; varying vec4 cus; varying flat float hell; varying vec4 col;
void vertex() {
	cus = INSTANCE_CUSTOM; col = COLOR; vec3 o = MODEL_MATRIX[3].xyz, ax = MODEL_MATRIX[0].xyz, look = normalize(CAMERA_POSITION_WORLD - o); float w = length(MODEL_MATRIX[1].xyz), q = abs(dot(look, normalize(ax))); vec4 c;
	if (cus.z < 0.5) { hell = 1.0 - 0.75 * smoothstep(0.80, 0.99, q); c = VIEW_MATRIX * vec4(o + ax * (VERTEX.x + 0.5) + normalize(cross(ax, look)) * w * VERTEX.y * 2.0, 1.0); }
	else { hell = 0.35 + 0.65 * smoothstep(0.1, 0.8, q); c = VIEW_MATRIX * vec4(o, 1.0); float a = cus.w; vec2 v = VERTEX.xy * 2.0; c.xy += vec2(v.x * cos(a) - v.y * sin(a), v.x * sin(a) + v.y * cos(a)) * w; }
	POSITION = PROJECTION_MATRIX * c; VERTEX = c.xyz;
}
void fragment() {
	float n = floor(fract(cus.y) * 4.0); vec4 t = texture(tz, (vec2(n, step(0.5, cus.z)) + clamp(UV, 0.004, 0.996)) / vec2(4.0, 2.0)); float h = t.r * min(1.3, 0.55 + 0.55 * cus.x);
	vec3 c = vec3(3.2, 0.75, 0.10) * smoothstep(0.02, 0.35, h) + vec3(3.4, 3.0, 1.5) * smoothstep(0.30, 0.85, h) + vec3(0.42, 0.13, 0.025) * t.g; ALBEDO = c * cus.x * hell * col.rgb; ALPHA = 1.0;
}
