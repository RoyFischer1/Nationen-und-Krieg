shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, cull_disabled, blend_premul_alpha, fog_disabled;
// Rauch, Staub, Feuer. COLOR = Farbe und Deckkraft, INSTANCE_CUSTOM: x Alter 0..1, y Zufall, z Glut, w Drehung
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
varying vec4 col; varying vec4 cus;
float h21(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h21(i), h21(i + vec2(1,0)), f.x), mix(h21(i + vec2(0,1)), h21(i + vec2(1,1)), f.x), f.y); }
void vertex() {
	col = COLOR; cus = INSTANCE_CUSTOM; float s = length(MODEL_MATRIX[0].xyz), a = cus.w; vec2 q = VERTEX.xy; q = vec2(q.x * cos(a) - q.y * sin(a), q.x * sin(a) + q.y * cos(a));
	vec4 c = VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.0); c.xy += q * s; POSITION = PROJECTION_MATRIX * c; VERTEX = c.xyz;
}
void fragment() {
	vec2 p = UV * 2.0 - 1.0; float r = length(p); float n = vn(UV * 3.0 + cus.y * 37.0) * 0.55 + vn(UV * 7.0 + cus.y * 91.0) * 0.3 + vn(UV * 15.0 - cus.y * 13.0) * 0.15;
	float body = smoothstep(1.0, 0.15, r + (n - 0.5) * 0.9) * smoothstep(1.0, 0.65, r); if (cus.z > 0.05) body *= mix(1.0, smoothstep(0.38, 0.62, n + 0.32 * (1.0 - r)), min(1.0, cus.z)); if (cus.y > 1.0) body = smoothstep(0.30, 0.62, n * 1.05 + 0.42 * (1.0 - r) - 0.12 - cus.x * 0.10) * smoothstep(1.0, 0.7, r); float d = texture(depth_tex, SCREEN_UV).r; vec4 w = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, d, 1.0); float soft = clamp((VERTEX.z - w.z / w.w) / 0.9, 0.0, 1.0);
	float al = body * soft * col.a; float light = 0.50 + 0.5 * (n + p.x * 0.18 - p.y * 0.30 - 0.3);
	vec3 smoke = col.rgb * light; vec3 fire = mix(vec3(1.5, 0.26, 0.03), vec3(3.4, 1.9, 0.55), smoothstep(0.45, 1.0, body * (0.55 + n) * (1.15 - cus.x))) * cus.z;
	ALBEDO = smoke * al + fire * al; ALPHA = al * (1.0 - 0.75 * min(1.0, cus.z));
}
