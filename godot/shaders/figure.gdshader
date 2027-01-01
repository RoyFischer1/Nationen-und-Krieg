shader_type spatial;
// Figur mit weichen Gelenken. UV.x = Glied, UV.y = zweites Glied + Gewicht (0..0,5); Netz liegt in der Grundstellung.
// Textur "poses": je Zeile ein Bild, je Glied drei Texel (3×4-Matrix gegen die Grundstellung). INSTANCE_CUSTOM: x Bild A, y Bild B, z Übergang, w Eigenart
uniform sampler2D poses : filter_nearest, repeat_disable; global uniform float wueste; global uniform float winter; const vec3 SCHNEE = vec3(0.770, 0.805, 0.860);
varying float tint; varying vec3 lp; varying float hide; varying float oben;
mat4 pose(int b, int f) { vec4 r0 = texelFetch(poses, ivec2(b * 3, f), 0), r1 = texelFetch(poses, ivec2(b * 3 + 1, f), 0), r2 = texelFetch(poses, ivec2(b * 3 + 2, f), 0); return transpose(mat4(r0, r1, r2, vec4(0.0, 0.0, 0.0, 1.0))); }
mat4 mix4(int b, int fa, int fb, float k) { return pose(b, fa) * (1.0 - k) + pose(b, fb) * k; }
// Die Nachkommastelle der Bildnummern trägt Drehung von Oberkörper (x) und Kopf (y); ganze Zahl = keine
float winkel(float v) { float f = fract(v); return f < 0.06 || f > 0.96 ? 0.0 : (f - 0.5) * 3.0; }
mat4 um(vec3 p, float a) { float c = cos(a), n = sin(a); return mat4(vec4(c, 0.0, n, 0.0), vec4(0.0, 1.0, 0.0, 0.0), vec4(-n, 0.0, c, 0.0), vec4(p.x - c * p.x + n * p.z, 0.0, p.z - n * p.x - c * p.z, 1.0)); }
// Oberkörper dreht über dem Becken, Kopf zusätzlich am Hals; Beine bleiben, wo sie stehen
mat4 glied(int b, int fa, int fb, float k, float dreh, float kopf, vec3 pb, vec3 pk) { mat4 m = mix4(b, fa, fb, k); if (b == 2 && kopf != 0.0) m = um(pk, kopf) * m; if (dreh != 0.0 && (b >= 1 && b <= 6 || b == 11)) m = um(pb, dreh) * m; return m; }
float h31(vec3 p) { p = fract(p * vec3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yzx + 33.33); return fract((p.x + p.y) * p.z); }
float vn(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(h31(i), h31(i + vec3(1,0,0)), f.x), mix(h31(i + vec3(0,1,0)), h31(i + vec3(1,1,0)), f.x), f.y), mix(mix(h31(i + vec3(0,0,1)), h31(i + vec3(1,0,1)), f.x), mix(h31(i + vec3(0,1,1)), h31(i + vec3(1,1,1)), f.x), f.y), f.z); }
void vertex() {
	int b = int(UV.x + 0.01), b2 = int(floor(UV.y + 0.001)); float w = UV.y - float(b2), k = INSTANCE_CUSTOM.z; if (w < 0.01) w = 0.0;
	int fa = int(floor(INSTANCE_CUSTOM.x + 0.02)), fb = int(floor(INSTANCE_CUSTOM.y + 0.02)); float dreh = winkel(INSTANCE_CUSTOM.x), kopf = winkel(INSTANCE_CUSTOM.y);
	vec3 pb = vec3(0.0), pk = vec3(0.0); if (dreh != 0.0 || kopf != 0.0) { pb = (mix4(1, fa, fb, k) * vec4(0.0, 1.0, 0.0, 1.0)).xyz; pk = (mix4(2, fa, fb, k) * vec4(0.012, 1.445, 0.0, 1.0)).xyz; }
	mat4 m = glied(b, fa, fb, k, dreh, kopf, pb, pk);
	if (w > 0.0) m = m * (1.0 - w) + glied(b2, fa, fb, k, dreh, kopf, pb, pk) * w;
	lp = VERTEX; float ei = INSTANCE_CUSTOM.w; vec4 g4 = fract(ei * vec4(23.17, 37.71, 51.93, 67.39));
	if (COLOR.a > 0.45) {
		// Eigenart: Kiefer, Kinn, Nase, Stirn, Wangen; dazu etwas Bauch oder schmale Brust
		if (VERTEX.y > 1.475 && COLOR.a > 0.905 && COLOR.a < 0.99) { float u = VERTEX.y + 0.025, vorn = smoothstep(0.02, 0.09, VERTEX.x), mitte = smoothstep(0.022, 0.010, abs(VERTEX.z)); VERTEX.z *= 1.0 + (g4.x - 0.5) * 0.20 * smoothstep(1.615, 1.555, u); VERTEX.y -= (g4.y - 0.45) * 0.014 * smoothstep(1.575, 1.540, u) * vorn; float na = mitte * smoothstep(0.088, 0.104, VERTEX.x) * smoothstep(1.578, 1.590, u) * smoothstep(1.645, 1.620, u); VERTEX.x += (g4.z - 0.35) * 0.018 * na; VERTEX.y -= (g4.w - 0.5) * 0.007 * na; VERTEX.z *= 1.0 + (g4.w - 0.4) * 0.5 * na; VERTEX.x += (g4.w - 0.5) * 0.007 * vorn * smoothstep(1.632, 1.645, u) * smoothstep(1.665, 1.650, u); VERTEX.z *= 1.0 + (g4.y - 0.5) * 0.10 * smoothstep(1.565, 1.595, u) * smoothstep(1.635, 1.605, u); }
		else if (VERTEX.y > 0.90 && VERTEX.y < 1.36 && abs(VERTEX.z) < 0.24) { float bauch = smoothstep(0.93, 1.05, VERTEX.y) * smoothstep(1.34, 1.14, VERTEX.y); VERTEX.x *= 1.0 + (g4.x * g4.x * 0.22 - 0.05) * bauch; VERTEX.z *= 1.0 + (g4.x * 0.10 - 0.04) * bauch; }
	}
	VERTEX = (m * vec4(VERTEX, 1.0)).xyz; NORMAL = normalize(mat3(m) * NORMAL); tint = INSTANCE_CUSTOM.w; hide = COLOR.a < 0.45 ? 1.0 : 0.0; oben = (MODEL_NORMAL_MATRIX * NORMAL).y;
}
void fragment() {
	float dist = length(VERTEX), near = 1.0 - smoothstep(10.0, 34.0, dist); vec3 c = COLOR.rgb; float ro = 0.88, spec = 0.3;
	if (hide > 0.5) {
		// Fell: Braune, Dunkelbraune, Füchse, Rappen, wenige Schimmel; Beine und Mähne dunkler ausser beim Fuchs
		float t = fract(tint * 7.13); vec3 base = t < 0.42 ? vec3(0.125, 0.062, 0.030) : t < 0.66 ? vec3(0.062, 0.034, 0.020) : t < 0.84 ? vec3(0.185, 0.082, 0.034) : t < 0.95 ? vec3(0.020, 0.017, 0.016) : vec3(0.36, 0.35, 0.33);
		float g = COLOR.r; if (t > 0.66 && t < 0.84) g = mix(g, 0.75, 0.55); if (t >= 0.95) g = mix(g, 0.6, 0.3); c = base * g; float patchy = vn(lp * 5.0); c *= 0.80 + 0.42 * patchy; c = mix(c, c * 0.62, smoothstep(0.95, 0.80, lp.y) * 0.5 * step(0.5, g)); c *= 1.0 + 0.16 * (vn(lp * vec3(40.0, 160.0, 160.0)) - 0.5) * near; ro = 0.52 + 0.2 * patchy;
	} else {
		bool skin = COLOR.a > 0.93 && COLOR.a < 0.99, haar = COLOR.a > 0.90 && COLOR.a < 0.93, hard = COLOR.a < 0.90, metal = COLOR.a < 0.65; vec3 lk = lp + vec3(0.0, 0.025, 0.0);
		float fern = 1.0 - smoothstep(26.0, 85.0, dist), dreck = fract(tint * 13.7); vec3 staub = mix(vec3(0.165, 0.135, 0.090), vec3(0.360, 0.285, 0.185), wueste), erde = mix(vec3(0.085, 0.062, 0.040), vec3(0.270, 0.205, 0.130), wueste);
		float hw = fract(tint * 29.3); vec3 hf = hw < 0.30 ? vec3(0.075, 0.045, 0.026) : hw < 0.55 ? vec3(0.030, 0.020, 0.014) : hw < 0.72 ? vec3(0.150, 0.095, 0.045) : hw < 0.84 ? vec3(0.235, 0.165, 0.080) : hw < 0.92 ? vec3(0.110, 0.050, 0.024) : hw < 0.97 ? vec3(0.012, 0.010, 0.010) : vec3(0.200, 0.190, 0.175);
		float weave = vn(lp * 420.0), fold = vn(lp * vec3(16.0, 34.0, 16.0)) * 0.6 + vn(lp * vec3(34.0, 60.0, 34.0)) * 0.4, zug = 0.0; spec = 0.10;
		if (haar) { c = hf * (0.55 + 0.6 * vn(lp * vec3(60.0, 200.0, 200.0))); ro = 0.75; }
		else if (skin) {
			float t2 = fract(tint * 5.37); c *= mix(vec3(0.80, 0.76, 0.74), vec3(1.14, 1.12, 1.12), t2); c = mix(c, c * vec3(1.10, 0.86, 0.82), smoothstep(0.45, 0.75, vn(lp * 26.0)) * 0.4); c *= 0.86 + 0.24 * vn(lp * 90.0);
			// Schmutz und Schweiss in den Furchen, unter den Augen, am Hals; Hände am stärksten
			float dirt = smoothstep(0.42, 0.78, vn(lp * 17.0 + tint * 9.0)), hand = step(lp.y, 1.30); c = mix(c, erde * 1.15, dirt * (0.22 + 0.40 * dreck) + 0.22 * hand); c *= 1.0 - 0.22 * smoothstep(1.530, 1.500, lk.y) * step(1.40, lp.y);
			float st = fract(tint * 43.9), bz = smoothstep(1.592, 1.572, lk.y) * smoothstep(1.515, 1.530, lk.y) * smoothstep(-0.01, 0.03, lk.x); bz = max(bz, smoothstep(0.050, 0.060, abs(lk.z)) * smoothstep(1.625, 1.600, lk.y) * smoothstep(1.52, 1.54, lk.y) * step(-0.005, lk.x)); float lippe = smoothstep(0.022, 0.016, abs(lk.z)) * smoothstep(1.558, 1.562, lk.y) * smoothstep(1.577, 1.573, lk.y); bz *= 1.0 - lippe; float korn = 0.55 + 0.45 * vn(lp * 700.0); c = mix(c, mix(hf, vec3(0.10, 0.09, 0.085), 0.5), bz * korn * clamp(st * 1.1 - 0.1, 0.0, 0.62));
			float sb = step(fract(tint * 71.3), 0.07) * smoothstep(0.026, 0.020, abs(lk.z)) * smoothstep(1.5755, 1.5785, lk.y - abs(lk.z) * -0.12) * smoothstep(1.5885, 1.5860, lk.y) * step(0.085, lk.x); c = mix(c, hf * (0.8 + 0.4 * korn), sb * 0.8); ro = 0.66; spec = 0.28;
		} else if (hard) {
			// Lack, Leder, Holz: stumpf, abgegriffen, mit Kratzern und Staub in den Vertiefungen
			float gross = vn(lp * 14.0 + tint * 40.0), fein = vn(lp * 70.0); c *= 0.80 + 0.34 * gross; if (!metal) { c = mix(c, c * 1.5 + 0.012, smoothstep(0.70, 0.86, fein) * smoothstep(0.45, 0.70, gross) * 0.55 * near); c = mix(c, staub, (0.10 + 0.20 * dreck) * smoothstep(0.25, 0.85, gross) * (0.35 + 0.65 * clamp(oben, 0.0, 1.0))); ro = 0.74 + 0.16 * fein; spec = 0.22; } else { METALLIC = 0.55; ro = 0.50 + 0.18 * fein; spec = 0.4; }
		} else {
			// Tuch: jeder Mann eine andere Lieferung, ausgebleicht an Schulter und Rücken, dunkel in den Falten, verschwitzt, staubig, unten schlammig
			c *= 1.02 + 0.40 * fract(tint * 3.1); c *= mix(vec3(1.07, 0.98, 0.87), vec3(0.94, 1.01, 1.05), fract(tint * 9.7));
			vec3 w = lp * vec3(11.0, 27.0, 11.0) + vec3(tint * 3.0, vn(lp * 9.0 + tint * 5.0) * 3.2, 0.0); float a = vn(w), b = vn(w * 2.3 + 7.0); zug = 1.0 - abs(2.0 * a - 1.0); zug = zug * zug * 0.65 + (1.0 - abs(2.0 * b - 1.0)) * 0.35;
			c *= 1.0 + (0.30 * (zug - 0.40)) * fern + (0.16 * (weave - 0.5) + 0.12 * (fold - 0.5)) * near;
			c = mix(c, c * 1.35 + 0.012, smoothstep(1.26, 1.40, lp.y) * 0.22); float knie = smoothstep(0.11, 0.02, abs(lp.y - 0.52)) * smoothstep(-0.02, 0.05, lp.x) + smoothstep(0.08, 0.02, distance(vec2(lp.y, abs(lp.z)), vec2(1.16, 0.33))); c = mix(c, erde * 1.25, clamp(knie, 0.0, 1.0) * (0.25 + 0.45 * vn(lp * 21.0)) * fract(tint * 15.3 + 0.3));
			c *= 1.0 - 0.32 * smoothstep(0.52, 0.80, vn(lp * 6.0 + tint * 30.0)); c = mix(c, staub, (0.10 + 0.26 * dreck) * (0.30 + 0.70 * clamp(oben, 0.0, 1.0)) * (0.35 + 0.9 * vn(lp * 12.0 + tint * 17.0)));
			if (winter > 0.5) c = mix(c, SCHNEE * 0.85, smoothstep(0.25, 0.75, oben) * smoothstep(0.48, 0.72, vn(lp * 15.0 + tint * 11.0)) * 0.6 + smoothstep(0.42, 0.02, lp.y) * (0.35 + 0.5 * vn(lp * 13.0)) * 0.7);
			float mud = (1.0 - winter) * smoothstep(0.66, 0.05, lp.y) * (0.30 + 0.70 * vn(lp * 9.0 + tint * 7.0)); c = mix(c, erde * 1.2, mud * (0.40 + 0.35 * dreck)); ro = 1.0; spec = 0.04;
		}
		// Falten als Höhenfeld; die groben tragen weiter als das Gewebe
		if (fern > 0.02 && !hard && !haar) { float h = skin ? (fold * 0.0012 + vn(lp * 260.0) * 0.00025) * near : zug * 0.0062 * fern + (fold * 0.0020 + weave * 0.00040) * near; vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1); vec3 gr = sign(det) * (dFdx(h) * r1 + dFdy(h) * r2); NORMAL = normalize(abs(det) * NORMAL - gr); }
	}
	ALBEDO = c; ROUGHNESS = ro; SPECULAR = spec; if (hide > 0.5) { RIM = 0.12; RIM_TINT = 0.6; }
}
