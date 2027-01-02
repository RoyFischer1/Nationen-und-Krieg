shader_type sky;
render_mode use_debanding;
// Himmel mit Quellwolken: Verlauf wie im eingebauten Himmel, darüber ein einmal gerechnetes Wolkenbild (obere Halbkugel)
uniform vec3 oben : source_color; uniform vec3 horizont : source_color; uniform vec3 boden_h : source_color; uniform vec3 boden : source_color;
uniform sampler2D wolken : filter_linear, repeat_enable, hint_default_transparent;
uniform float kurve = 0.12; uniform float deckung = 1.0; uniform vec3 dunst : source_color;
void sky() {
	float w = acos(clamp(EYEDIR.y, -1.0, 1.0)); vec3 c;
	if (EYEDIR.y >= 0.0) { float q = 1.0 - w / (PI * 0.5); c = mix(horizont, oben, clamp(1.0 - pow(1.0 - q, 1.0 / kurve), 0.0, 1.0));
		vec4 k = texture(wolken, vec2(SKY_COORDS.x, clamp(SKY_COORDS.y * 2.0, 0.002, 0.998))); float nah = smoothstep(0.015, 0.16, EYEDIR.y); c = mix(c, mix(dunst, k.rgb, 0.25 + 0.75 * nah), k.a * deckung * smoothstep(0.004, 0.05, EYEDIR.y));
		if (LIGHT0_ENABLED && !AT_CUBEMAP_PASS) { float s = dot(EYEDIR, LIGHT0_DIRECTION); c += LIGHT0_COLOR * (0.10 * pow(max(s, 0.0), 24.0) + 0.35 * pow(max(s, 0.0), 420.0)) * (1.0 - 0.7 * k.a); } }
	else { float q = (w - PI * 0.5) / (PI * 0.5); c = AT_CUBEMAP_PASS ? mix(boden_h, boden, clamp(1.0 - pow(1.0 - q, 1.0 / 0.02), 0.0, 1.0)) : mix(mix(horizont, boden_h, smoothstep(0.0, 0.02, q)), boden, smoothstep(0.03, 0.25, q)); }
	COLOR = c;
}
