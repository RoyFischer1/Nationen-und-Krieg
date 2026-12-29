shader_type spatial;
render_mode cull_disabled, shadows_disabled;
// Vogel: x Versatz des Flügelschlags, y Schlagfreude (Greife segeln, Krähen schlagen)
varying vec3 c;
void vertex() { c = COLOR.rgb; float f = TIME * mix(4.0, 13.0, INSTANCE_CUSTOM.y) + INSTANCE_CUSTOM.x, takt = smoothstep(0.55 - INSTANCE_CUSTOM.y * 0.9, 1.0, sin(TIME * 0.7 + INSTANCE_CUSTOM.x * 2.3)); float s = abs(VERTEX.z); VERTEX.y += s * (0.16 + 0.75 * sin(f - s * 1.6) * takt) ; }
void fragment() { ALBEDO = c; ROUGHNESS = 0.9; }
