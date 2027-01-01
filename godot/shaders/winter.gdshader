shader_type spatial;
// Verschneiter Boden. splat_a: R Strasse, G Acker, B Stoppeln, A Hof. splat_b: R Wald, G Unruhe, B Ufer, A aufgewühlt. splat_c: R Eis, G festgetreten, B Raureif am Ufer
uniform sampler2D splat_a : filter_linear_mipmap, repeat_disable; uniform sampler2D splat_b : filter_linear, repeat_disable; uniform sampler2D splat_c : filter_linear_mipmap, repeat_disable, hint_default_black;
uniform vec2 size = vec2(1200.0);
varying vec3 wp; varying vec3 wn;
float h21(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h21(i), h21(i + vec2(1,0)), f.x), mix(h21(i + vec2(0,1)), h21(i + vec2(1,1)), f.x), f.y); }
float fbm(vec2 p) { return vn(p) * 0.5 + vn(p * 2.13 + 7.0) * 0.27 + vn(p * 4.7 + 3.0) * 0.15 + vn(p * 11.0) * 0.08; }
// Windgangeln: lange Kämme in Windrichtung (Westwind), vorn steil
float gangel(vec2 p) { vec2 q = vec2(p.x * 0.30 + p.y * 0.05, p.y * 1.15) + (vec2(vn(p * 0.35), vn(p * 0.35 + 31.0)) - 0.5) * 1.6; float a = vn(q), b = vn(q * 2.3 + 9.0); return a * 0.65 + b * 0.35; }
void vertex() { wp = VERTEX; wn = NORMAL; }
void fragment() {
	vec2 p = wp.xz + 2000.0; float dist = length(VERTEX), near = 1.0 - smoothstep(10.0, 48.0, dist), fade = 1.0 - smoothstep(60.0, 230.0, dist);
	float n = fbm(p * 0.07), m = fbm(p * 0.9), f = mix(fbm(p * 7.0), 0.5, smoothstep(35.0, 120.0, dist)), g1 = mix(0.5, vn(p * 34.0) * 0.6 + vn(p * 71.0) * 0.4, near);
	vec2 uv = (wp.xz + (vec2(vn(p * 0.45), vn(p * 0.45 + 40.0)) - 0.5) * 1.3 + (vec2(vn(p * 2.6), vn(p * 2.6 + 40.0)) - 0.5) * 0.35) / size;
	vec4 a = texture(splat_a, uv), b = texture(splat_b, uv), e = texture(splat_c, uv); float aus = max(max(-uv.x, uv.x - 1.0) * size.x, max(-uv.y, uv.y - 1.0) * size.y);
	// Strasse ohne die grobe Verzerrung, sonst werden die Spuren zu Perlschnüren
	a.r = texture(splat_a, (wp.xz + (vec2(vn(p * 0.35), vn(p * 0.35 + 40.0)) - 0.5) * 0.7) / size).r;
	if (aus > 0.0) { float k = smoothstep(0.0, 14.0, aus); vec2 c = floor(vec2(p.x * 0.94 - p.y * 0.35, p.x * 0.35 + p.y * 0.94) / vec2(168.0, 58.0)); float t = h21(c); a = mix(a, vec4(0.0, step(t, 0.20), step(0.20, t) * step(t, 0.56), 0.0), k); b = mix(b, vec4(0.0, n, 0.0, 0.0), k); e *= 1.0 - k; }
	float row = dot(p, vec2(0.35, 0.94)), ga = gangel(p), acker = smoothstep(0.35, 0.65, a.g + (m - 0.5) * 0.25), stoppel = smoothstep(0.35, 0.65, a.b + (m - 0.5) * 0.2);
	// Schnee: leicht bläulich in den Mulden, körnig, auf den Kämmen hell
	vec3 schnee = mix(vec3(0.700, 0.745, 0.815), vec3(0.800, 0.825, 0.865), clamp(0.35 + 0.5 * n + 0.45 * (ga - 0.5) * fade + 0.25 * (f - 0.5), 0.0, 1.0)) * (0.965 + 0.07 * g1);
	float hoehe = (ga * 0.55 + m * 0.22) * mix(0.35, 1.0, fade);
	vec3 erde = vec3(0.105, 0.078, 0.055) * (0.5 + 0.5 * m + 0.4 * f) * (0.7 + 0.6 * g1);
	// Acker: gefrorene Schollen schauen auf den Furchenkämmen heraus, vom Wind stellenweise freigeblasen
	float fur = 0.5 + 0.5 * sin(row * 6.0 + m * 0.8), frei = smoothstep(0.72, 1.00, fur * 0.62 + 0.42 * f + 0.95 * (n - 0.50) + 0.35 * (m - 0.5)) * acker; frei = mix(frei, acker * 0.16 * smoothstep(0.35, 0.65, n), smoothstep(70.0, 190.0, dist));
	vec3 c = mix(schnee, erde, frei * 0.74); hoehe += fur * 0.35 * acker * fade;
	// Stoppeln: gelbe Halmspitzen in Reihen
	float halm = smoothstep(0.70, 0.88, vn(vec2(p.x * 0.94 - p.y * 0.35, row) * vec2(9.0, 0.0) + vec2(0.0, floor(row / 0.30) * 7.3)) * 0.7 + 0.45 * vn(p * 19.0)) * smoothstep(0.30, 0.48, abs(fract(row / 0.30) - 0.5)) * smoothstep(0.30, 0.55, n + 0.25 * m); halm = mix(halm, 0.10, smoothstep(26.0, 70.0, dist)); c = mix(c, vec3(0.330, 0.265, 0.150) * (0.7 + 0.5 * g1), halm * stoppel * 0.75);
	// Waldboden: dünnere Decke, Nadeln und Ästchen
	float wald = smoothstep(0.25, 0.75, b.r + (m - 0.5) * 0.5); c = mix(c, c * vec3(0.90, 0.91, 0.93), wald); c = mix(c, vec3(0.110, 0.085, 0.055) * (0.7 + 0.6 * g1), wald * smoothstep(0.60, 0.78, f * 0.55 + m * 0.5) * 0.50);
	// festgetreten und befahren: grau, schmutzig, in den Spuren braun
	float tritt = smoothstep(0.20, 0.75, max(e.g, a.a * 0.8) + (m - 0.5) * 0.6); c = mix(c, vec3(0.560, 0.565, 0.580) * (0.78 + 0.30 * f) * (0.9 + 0.2 * g1), tritt * 0.62); c = mix(c, erde * 1.7, tritt * smoothstep(0.60, 0.80, f * 0.6 + m * 0.5) * 0.55); hoehe = mix(hoehe, f * 0.5, tritt);
	float weg = smoothstep(0.25, 0.60, a.r + (m - 0.5) * 0.22), spur = smoothstep(0.72, 0.95, a.r + (f - 0.5) * 0.10); vec3 ws = vec3(0.600, 0.595, 0.590) * (0.74 + 0.34 * f) * (0.88 + 0.24 * g1); ws = mix(ws, vec3(0.240, 0.195, 0.150) * (0.55 + 0.75 * f) * (0.8 + 0.4 * g1), spur * (0.70 + 0.30 * smoothstep(0.35, 0.60, m))); c = mix(c, ws, weg); hoehe = mix(hoehe, 0.25 * f - 0.55 * spur, weg);
	// Eis: dunkel und glatt, Sprünge, darauf Schneeflecken
	float eis = smoothstep(0.35, 0.60, e.r + (m - 0.5) * 0.12), rau = 0.90, glanz = 0.16; if (eis > 0.0) { float fl = smoothstep(0.46, 0.60, fbm(p * vec2(0.16, 0.30) + 50.0) * 0.8 + ga * 0.25), sp = smoothstep(0.020, 0.0, abs(vn(p * 0.55 + vn(p * 1.7) * 0.8) - 0.5)) + 0.6 * smoothstep(0.016, 0.0, abs(vn(p * 1.3 + 20.0) - 0.5)); vec3 ec = mix(vec3(0.150, 0.190, 0.215), vec3(0.270, 0.330, 0.365), m) * (0.9 + 0.2 * f); ec = mix(ec, vec3(0.58, 0.64, 0.68), clamp(sp, 0.0, 1.0) * 0.55 * fade); ec = mix(ec, schnee, fl); c = mix(c, ec, eis); rau = mix(rau, mix(0.18, 0.90, fl), eis); glanz = mix(glanz, mix(0.55, 0.16, fl), eis); hoehe = mix(hoehe, fl * 0.5, eis); }
	c = mix(c, c * 0.82, smoothstep(0.4, 0.8, b.b) * 0.6);
	// Einschläge: Russ und hochgeworfene Erde auf dem Weiss, frische Erde in Trichtern und Gräben
	float br = smoothstep(0.10, 0.65, b.a + (m - 0.5) * 0.55 + (f - 0.5) * 0.25); c = mix(c, mix(vec3(0.120, 0.095, 0.072), vec3(0.040, 0.034, 0.030), smoothstep(0.35, 0.9, b.a)) * (0.5 + f), br * 0.88);
	float fresh = 1.0 - COLOR.r; if (fresh > 0.01) { float cl = vn(p * 13.0) * 0.6 + vn(p * 29.0) * 0.4; vec3 roh = mix(vec3(0.070, 0.050, 0.034), vec3(0.150, 0.110, 0.074), cl) * (0.7 + 0.5 * g1); c = mix(c, roh, smoothstep(0.15, 0.7, fresh + (m - 0.5) * 0.5) * 0.94); hoehe = mix(hoehe, cl, fresh); }
	c *= mix(1.0, COLOR.g, 0.85);
	// Glitzern einzelner Körner
	float gl = near * step(0.9965, h21(floor(p * 95.0) + floor(VIEW.xy * 9.0))) * (1.0 - frei) * (1.0 - weg); c += gl * 0.35;
	ALBEDO = c; AO = COLOR.g; AO_LIGHT_AFFECT = 0.35;
	// Relief aus dem Höhenfeld der Gangeln und Spuren
	vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1); vec3 gr = sign(det) * (dFdx(hoehe) * r1 + dFdy(hoehe) * r2); NORMAL = normalize(abs(det) * NORMAL - gr * 0.16 * mix(0.25, 1.0, fade));
	ROUGHNESS = rau; SPECULAR = glanz;
}
