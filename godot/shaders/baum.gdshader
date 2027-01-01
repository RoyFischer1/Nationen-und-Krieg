shader_type spatial;
render_mode cull_disabled;
// Bäume und Büsche. COLOR.a >= 0.5: Zweigbild aus dem Atlas, (a - 0.5) * 2 = Beweglichkeit; darunter Rinde: 0.10 Eiche/Linde, 0.20 Kiefer, 0.30 Birke, 0.40 glatt. UV bei Rinde: Umfang und Höhe in m
global uniform float wueste; global uniform float winter; const vec3 SCHNEE = vec3(0.770, 0.805, 0.860);
uniform sampler2D zweige : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform float wind = 0.14; uniform float fade_from = 100000.0; uniform float fade_to = 110000.0;
varying float tn; varying vec3 nv; varying vec3 lp; varying float blatt; varying vec3 wn;
float h21(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h21(i), h21(i + vec2(1,0)), f.x), mix(h21(i + vec2(0,1)), h21(i + vec2(1,1)), f.x), f.y); }
void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz; tn = fract(sin(dot(o.xz, vec2(12.98, 78.23))) * 43758.5); blatt = step(0.5, COLOR.a); float b = max(0.0, COLOR.a - 0.5) * 2.0; lp = VERTEX;
	float w = sin(TIME * 1.3 + o.x * 0.25 + o.z * 0.18 + tn * 2.0) * 0.7 + 0.35 * sin(TIME * 3.7 + tn * 6.3 + VERTEX.x * 1.7 + VERTEX.z * 1.3), h = clamp(VERTEX.y * 0.02, 0.0, 0.35);
	VERTEX.x += w * wind * (b + h * h); VERTEX.z += 0.4 * sin(TIME * 2.1 + VERTEX.x * 2.0 + tn * 4.0) * wind * b;
	wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); nv = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); float d = distance(CAMERA_POSITION_WORLD, o); VERTEX *= 1.0 - smoothstep(fade_from, fade_to, d);
}
void fragment() {
	if (blatt > 0.5) {
		vec4 t = texture(zweige, UV); float lod = max(0.0, log2(max(length(dFdx(UV) * vec2(1536.0, 1536.0)), length(dFdy(UV) * vec2(1536.0, 1536.0))) + 0.001)); float grenze = 0.42, al = t.a * (1.0 + lod * 0.20);
		// kahle Zweige: die Verkleinerungen sind eigens gezeichnet und brauchen keinen Ausgleich
		if (winter > 0.5 && (UV.y < 0.3333 ? UV.x < 0.6666 : UV.x > 0.3333)) { al = t.a; grenze = 0.40; }
		if (al < grenze) discard;
		ALBEDO = COLOR.rgb * t.rgb * 2.0 * (0.80 + 0.40 * tn); NORMAL = normalize(nv); ROUGHNESS = 0.80; SPECULAR = 0.14; BACKLIGHT = COLOR.rgb * t.rgb * 0.9;
		// Winter: reines Blau im Zweigbild ist Schnee, unten am Baum und auf der Unterseite weniger
		if (winter > 0.5) { float s = clamp(t.b - t.g, 0.0, 1.0), g = (t.r + t.g) * 0.5 / max(1.0 - s, 0.08); vec3 nadel = COLOR.rgb * min(g, 1.2) * 2.0 * (0.80 + 0.40 * tn); s = smoothstep(0.10, 0.55, s) * mix(0.45, 1.0, smoothstep(-0.35, 0.35, wn.y)); ALBEDO = mix(nadel, SCHNEE * 0.96, s); BACKLIGHT = mix(nadel * 0.5, SCHNEE * 0.25, s); ROUGHNESS = 0.9; }
	} else {
		vec2 u = UV; vec3 c = COLOR.rgb; float hgt, k = COLOR.a; vec3 n = normalize(nv); vec2 e = vec2(0.012, 0.0);
#define EICHE(p) (pow(abs(vn(vec2(p.x * 17.0 + vn(p * vec2(6.0, 2.2)) * 2.4, p.y * 2.6)) * 2.0 - 1.0), 0.65) * 0.75 + vn(p * vec2(52.0, 20.0)) * 0.25)
#define KIEFER(p) (smoothstep(0.0, 0.55, abs(vn(p * vec2(13.0, 4.6) + vn(p * 9.0) * 0.9) - 0.5) * 2.0) * 0.55 + vn(p * vec2(34.0, 22.0)) * 0.27 + vn(p * vec2(70.0, 60.0)) * 0.18)
		float h0, hx, hy;
		if (k < 0.15) { h0 = EICHE(u); hx = EICHE((u + e.xy)); hy = EICHE((u + e.yx)); c *= mix(0.42, 1.40, h0); c = mix(c, vec3(0.075, 0.095, 0.035), smoothstep(0.55, 0.85, vn(u * vec2(2.2, 1.3) + 3.0)) * smoothstep(2.4, 0.2, u.y) * 0.75 * (1.0 - wueste)); }
		else if (k < 0.25) { h0 = KIEFER(u); hx = KIEFER((u + e.xy)); hy = KIEFER((u + e.yx)); c *= mix(0.46, 1.32, h0); c *= 0.85 + 0.3 * vn(u * vec2(3.0, 0.9)); }
		else if (k < 0.35) { float s = smoothstep(0.62, 0.74, vn(vec2(u.x * 3.2 + 5.0, u.y * 26.0))) * smoothstep(0.35, 0.6, vn(u * vec2(2.4, 2.1))); float r = smoothstep(0.58, 0.72, vn(u * vec2(5.0, 1.6) + 9.0)) * smoothstep(1.6, 0.1, u.y); h0 = 1.0 - max(s, r); hx = h0; hy = h0; c = mix(c * (0.82 + 0.25 * vn(u * vec2(6.0, 11.0))), vec3(0.045, 0.040, 0.036), max(s, r)); }
		else { h0 = vn(u * vec2(20.0, 5.0)); hx = vn((u + e.xy) * vec2(20.0, 5.0)); hy = vn((u + e.yx) * vec2(20.0, 5.0)); c *= 0.75 + 0.5 * h0; }
		vec3 T = normalize(dFdx(VERTEX) * dFdy(UV).y - dFdy(VERTEX) * dFdx(UV).y + vec3(1e-6)), B = normalize(cross(n, T)); n = normalize(n - (T * (hx - h0) + B * (hy - h0)) * 0.85);
		c *= 0.88 + 0.24 * tn; if (winter > 0.5) { float s = max(smoothstep(0.35, 0.75, wn.y + 0.35 * h0), smoothstep(0.62, 0.95, -wn.x * 0.85 - wn.z * 0.3 + 0.30 * vn(u * vec2(6.0, 2.0))) * 0.75); s = max(s, smoothstep(0.30, 0.05, lp.y + 0.25 * vn(u * 5.0)) * 0.9); c = mix(c, SCHNEE * 0.95, s); }
		ALBEDO = c; NORMAL = n; ROUGHNESS = 0.94; SPECULAR = 0.12; AO = mix(0.45, 1.0, smoothstep(0.0, 0.9, h0)); AO_LIGHT_AFFECT = 0.4;
	}
}
