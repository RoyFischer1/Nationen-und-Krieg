shader_type spatial;
render_mode unshaded, shadows_disabled, depth_draw_never, cull_disabled, fog_disabled;
// Flocke: Grundlage ist ein Zufallspunkt im Einheitswürfel, der Kasten wandert mit der Kamera
varying float sicht;
void vertex() {
	vec3 s = MODEL_MATRIX[3].xyz, box = vec3(46.0, 24.0, 46.0), w = vec3(1.5, -1.15, 0.45) * TIME * (0.8 + 0.5 * s.x); vec3 q = s * box + w + vec3(sin(TIME * 0.9 + s.y * 40.0), 0.0, cos(TIME * 0.7 + s.z * 40.0)) * 0.35; vec3 o = CAMERA_POSITION_WORLD - CAMERA_DIRECTION_WORLD * -14.0; q = mod(q - o + box * 0.5, box) - box * 0.5 + o;
	vec3 v = (VIEW_MATRIX * vec4(q, 1.0)).xyz; float d = -v.z, gr = mix(0.014, 0.030, fract(s.x * 17.0)) * (1.0 + max(d, 0.0) * 0.035); v.xy += VERTEX.xy * gr; sicht = smoothstep(0.6, 2.5, d) * smoothstep(36.0, 20.0, d); POSITION = PROJECTION_MATRIX * vec4(v, 1.0);
}
void fragment() { float r = length(UV - 0.5) * 2.0; ALBEDO = vec3(0.90, 0.92, 0.96); ALPHA = smoothstep(1.0, 0.25, r) * 0.62 * sicht; }
