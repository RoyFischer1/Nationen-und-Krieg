shader_type spatial;
render_mode cull_disabled;
void vertex() { float k = VERTEX.x; VERTEX.z += sin(k * 2.6 - TIME * 4.2) * 0.13 * k; VERTEX.y += sin(k * 1.7 - TIME * 3.1) * 0.05 * k - k * k * 0.03; NORMAL = normalize(vec3(-cos(k * 2.6 - TIME * 4.2) * 0.34 * k, 0.15, 1.0)); }
void fragment() { ALBEDO = COLOR.rgb; ROUGHNESS = 0.85; NORMAL = FRONT_FACING ? NORMAL : -NORMAL; BACKLIGHT = COLOR.rgb * 0.4; }
