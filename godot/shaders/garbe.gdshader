shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, cull_disabled, blend_premul_alpha, fog_disabled;
// Erdgarbe: acht gebackene Zeitpunkte auf einer stehenden Fläche längs MODEL_MATRIX[1]. INSTANCE_CUSTOM: x Alter 0..1, y Zufall, z Deckkraft
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest; uniform sampler2D tg : filter_linear_mipmap, repeat_disable; uniform vec3 licht = vec3(1.0, 0.94, 0.84);
varying vec4 col; varying vec4 cus; varying float flach; // Sinus zwischen Garbe und Blick: klein = sie zeigt auf die Kamera und wirkt gestaucht
varying float tief; // Tiefe im Blickraum; VERTEX selbst würde nach vertex() noch einmal transformiert
void vertex() {
	col = COLOR; cus = INSTANCE_CUSTOM; vec3 o = MODEL_MATRIX[3].xyz, up = MODEL_MATRIX[1].xyz; float w = length(MODEL_MATRIX[0].xyz); flach = length(cross(normalize(up), normalize(CAMERA_POSITION_WORLD - o))); vec3 side = normalize(cross(up, CAMERA_POSITION_WORLD - o)) * w; vec3 p = o + side * VERTEX.x + up * VERTEX.y;
	vec4 c = VIEW_MATRIX * vec4(p, 1.0); POSITION = PROJECTION_MATRIX * c; tief = c.z;
}
void fragment() {
	float n = floor(fract(cus.y) * 8.0), f = clamp(pow(clamp(cus.x, 0.0, 1.0), 0.62) * 8.4 - 0.2, 0.0, 6.999), k = floor(f); vec2 uv = clamp(UV, 0.004, 0.996); if (mod(n, 2.0) > 0.5) uv.x = 1.0 - uv.x; float z = floor(n * 0.5);
	vec4 a = texture(tg, (vec2(k, z) + uv) / vec2(8.0, 4.0)), b = texture(tg, (vec2(k + 1.0, z) + uv) / vec2(8.0, 4.0)); vec4 t = mix(a, b, f - k);
	float d = texture(depth_tex, SCREEN_UV).r; vec4 w = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, d, 1.0); float al = smoothstep(0.0, 0.75, t.a) * clamp((tief - w.z / w.w) / 0.5, 0.0, 1.0) * cus.z * (1.0 - smoothstep(max(0.25, 1.0 - 0.07 / max(flach, 0.09)), 1.0, uv.y)) * smoothstep(0.06, 0.30, flach) * (1.0 - smoothstep(0.50, 1.0, cus.x));
	ALBEDO = col.rgb * licht * mix(0.16 + 1.25 * t.r * t.r, 0.12 + 0.75 * t.r, t.g) * al; ALPHA = al;
}
