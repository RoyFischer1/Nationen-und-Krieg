shader_type spatial;
render_mode cull_disabled;
// Gras und Bäume: Wind, Farbe je Exemplar. UV.y = Beweglichkeit
uniform float wind = 0.12;
uniform float bunt = 1.0; // Helligkeitsunterschied zwischen den Exemplaren
uniform float fade_from = 60.0;
uniform float fade_to = 110.0;
uniform bool nur_hoehe = false; // Kulturen: Halme sinken in den Boden, die Kachel bleibt geschlossen
varying float tn;
varying vec3 nv;
void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz;
	tn = fract(sin(dot(o.xz, vec2(12.98, 78.23))) * 43758.5);
	float w = sin(TIME * 1.6 + o.x * 0.25 + o.z * 0.18 + tn * 2.0) + 0.4 * sin(TIME * 4.1 + tn * 6.3);
	VERTEX.x += w * wind * UV.y;
	nv = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
	float d = distance(CAMERA_POSITION_WORLD, o);
	float f = 1.0 - smoothstep(fade_from, fade_to, d);
	if (nur_hoehe) VERTEX.y = VERTEX.y * f - (1.0 - f) * 0.35; else VERTEX *= f;
}
void fragment() {
	ALBEDO = COLOR.rgb * (1.0 + 0.5 * (tn - 0.5) * bunt);
	NORMAL = normalize(nv);
	ROUGHNESS = 0.95; SPECULAR = 0.15;
	BACKLIGHT = COLOR.rgb * 0.35;
}
