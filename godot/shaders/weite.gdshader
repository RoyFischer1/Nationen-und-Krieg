shader_type spatial;
render_mode diffuse_lambert, specular_disabled, cull_disabled;
// Land jenseits der Karte: Flickenteppich aus Feldern und Waldstücken, nur aus der Luft zu sehen
global uniform float winter; global uniform float wueste;
varying vec3 wp;
float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h(i), h(i + vec2(1, 0)), f.x), mix(h(i + vec2(0, 1)), h(i + vec2(1, 1)), f.x), f.y); }
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	vec2 p = wp.xz; vec2 q = p / 420.0; float a = floor(h(floor(q)) * 4.0) * 0.4; vec2 r = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * p; vec2 z = floor(vec2(r.x / 46.0, r.y / 190.0)) + floor(q) * 17.0; float k = h(z), wald = smoothstep(0.60, 0.66, n(p / 260.0) * 0.7 + n(p / 60.0) * 0.3), fein = n(p / 9.0);
	vec3 feld = k < 0.34 ? vec3(0.115, 0.135, 0.050) : k < 0.62 ? vec3(0.190, 0.165, 0.075) : k < 0.82 ? vec3(0.120, 0.085, 0.050) : vec3(0.085, 0.115, 0.038);
	vec3 duene = mix(vec3(0.33, 0.215, 0.095), vec3(0.42, 0.285, 0.135), n(p / 130.0)); feld = mix(feld, duene, wueste); feld = mix(feld, vec3(0.62, 0.655, 0.71) * (0.94 + 0.08 * k), winter);
	vec3 w = mix(mix(vec3(0.028, 0.045, 0.016), vec3(0.20, 0.16, 0.08), wueste), vec3(0.11, 0.14, 0.13), winter);
	ALBEDO = mix(feld, w, wald * (1.0 - 0.75 * wueste)) * (0.86 + 0.28 * fein); ROUGHNESS = 1.0;
}
