shader_type spatial; render_mode blend_mix, unshaded, cull_disabled, depth_draw_never, shadows_disabled;
// laufende Luftschraube: durchscheinende Scheibe mit verwischten Blättern
uniform float blatt = 3.0; uniform vec3 licht = vec3(0.30, 0.31, 0.33);
void fragment() { vec2 p = UV * 2.0 - 1.0; float r = length(p), a = atan(p.y, p.x); float s = 0.5 + 0.5 * cos(a * blatt - TIME * 9.0); ALBEDO = mix(vec3(0.03), licht, 0.35 + 0.3 * s); if (r > 0.95) ALBEDO = mix(ALBEDO, vec3(0.45, 0.36, 0.10), 0.5); ALPHA = (0.07 + 0.17 * pow(s, 3.0)) * smoothstep(1.0, 0.985, r) * smoothstep(0.10, 0.18, r); }
