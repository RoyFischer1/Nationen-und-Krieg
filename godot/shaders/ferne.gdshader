shader_type spatial;
render_mode specular_disabled, shadows_disabled, fog_disabled;
// Tafelberge am Horizont Nordafrikas: Gesteinsbänke an der Wand, Schutthang darunter, Sand auf dem Plateau; Dunst nimmt nach unten und in die Tiefe zu
uniform sampler2D rausch : filter_linear_mipmap, repeat_enable; uniform vec3 dunst : source_color = vec3(0.80, 0.735, 0.62);
varying vec3 wp; varying vec3 wn;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = NORMAL; }
void fragment() {
	float g1 = texture(rausch, wp.xz / 310.0).r, g2 = texture(rausch, vec2(wp.x + wp.z, wp.y * 2.2) / 95.0).r, g3 = texture(rausch, (wp.xz + wp.y) / 37.0).r;
	float steil = 1.0 - smoothstep(0.42, 0.74, wn.y), y = wp.y + (g1 - 0.5) * 9.0 + (g2 - 0.5) * 3.0;
	float bank = 0.5 + 0.5 * sin(y * 0.52 + sin(y * 0.19) * 2.4), fein = 0.5 + 0.5 * sin(y * 1.9 + g2 * 3.0);
	vec3 fels = mix(vec3(0.225, 0.140, 0.085), vec3(0.420, 0.300, 0.185), bank) * (0.82 + 0.26 * fein) * (0.70 + 0.55 * g2);
	vec3 schutt = mix(vec3(0.340, 0.240, 0.150), vec3(0.440, 0.330, 0.215), g1) * (0.78 + 0.42 * g3), sand = vec3(0.470, 0.365, 0.240) * (0.85 + 0.3 * g1);
	vec3 c = mix(mix(schutt, sand, smoothstep(0.90, 0.985, wn.y)), fels, steil);
	float d = distance(CAMERA_POSITION_WORLD, wp), h = 1.0 - exp(-d * 0.00062); h = clamp(h + 0.30 * exp(-max(wp.y, 0.0) / 16.0), 0.0, 0.94);
	ALBEDO = c * (1.0 - h); EMISSION = dunst * dunst * 0.80 * h; ROUGHNESS = 1.0;
}
