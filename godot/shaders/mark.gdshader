shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, cull_disabled, fog_disabled;
// Bodenmarken: INSTANCE_CUSTOM.x 0 Ring, 1 Scheibe mit Pfeil, 2 Punkt, 3 dunkler Fleck, 4 Quadrat
varying vec4 col; varying float kind; varying float th;
void vertex() { col = COLOR; kind = INSTANCE_CUSTOM.x; th = clamp(0.11 / length(MODEL_MATRIX[0].xyz), 0.02, 0.22); VERTEX.y += 0.05; }
void fragment() {
	vec2 p = UV * 2.0 - 1.0; float r = length(p), a = 0.0;
	if (kind < 0.5) { float w = max(th, fwidth(r) * 1.2); a = smoothstep(1.0 - w * 2.0, 1.0 - w * 1.4, r) * smoothstep(1.0, 1.0 - w * 0.6, r) + 0.07 * step(r, 1.0 - w); }
	else if (kind < 1.5) { a = smoothstep(1.0, 0.9, r) * 0.35 + step(abs(p.y), (0.75 - p.x) * 0.7) * step(-0.35, p.x) * step(p.x, 0.75) * 0.6; }
	else if (kind < 2.5) a = smoothstep(1.0, 0.7, r);
	else if (kind < 3.5) a = smoothstep(1.0, 0.2, r);
	else a = step(max(abs(p.x), abs(p.y)), 1.0) * (0.12 + 0.88 * step(0.93, max(abs(p.x), abs(p.y))));
	ALBEDO = col.rgb; ALPHA = a * col.a;
}
