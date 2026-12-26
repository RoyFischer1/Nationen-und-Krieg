shader_type spatial;
render_mode depth_draw_never, shadows_disabled;
varying float age;
void vertex() { age = INSTANCE_CUSTOM.x; }
void fragment() {
	float edge = smoothstep(0.0, 0.18, UV.x) * smoothstep(1.0, 0.82, UV.x);
	float rib = 0.65 + 0.35 * step(0.45, fract(UV.y * 3.0));
	ALBEDO = vec3(0.085, 0.060, 0.036); ROUGHNESS = 1.0;
	ALPHA = edge * rib * 0.62 * age;
}
