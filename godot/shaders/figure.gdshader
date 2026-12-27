shader_type spatial;
// Figur mit weichen Gelenken. UV.x = Glied, UV.y = zweites Glied + Gewicht (0..0,5); Netz liegt in der Grundstellung.
// Textur "poses": je Zeile ein Bild, je Glied drei Texel (3×4-Matrix gegen die Grundstellung). INSTANCE_CUSTOM: x Bild A, y Bild B, z Übergang, w Eigenart
uniform sampler2D poses : filter_nearest, repeat_disable;
varying float tint; varying vec3 lp; varying float hide;
mat4 pose(int b, int f) { vec4 r0 = texelFetch(poses, ivec2(b * 3, f), 0), r1 = texelFetch(poses, ivec2(b * 3 + 1, f), 0), r2 = texelFetch(poses, ivec2(b * 3 + 2, f), 0); return transpose(mat4(r0, r1, r2, vec4(0.0, 0.0, 0.0, 1.0))); }
float h31(vec3 p) { p = fract(p * vec3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yzx + 33.33); return fract((p.x + p.y) * p.z); }
float vn(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(h31(i), h31(i + vec3(1,0,0)), f.x), mix(h31(i + vec3(0,1,0)), h31(i + vec3(1,1,0)), f.x), f.y), mix(mix(h31(i + vec3(0,0,1)), h31(i + vec3(1,0,1)), f.x), mix(h31(i + vec3(0,1,1)), h31(i + vec3(1,1,1)), f.x), f.y), f.z); }
void vertex() {
	int b = int(UV.x + 0.01), b2 = int(floor(UV.y + 0.001)); float w = UV.y - float(b2), k = INSTANCE_CUSTOM.z; if (w < 0.01) w = 0.0;
	int fa = int(INSTANCE_CUSTOM.x + 0.5), fb = int(INSTANCE_CUSTOM.y + 0.5);
	mat4 m = pose(b, fa) * (1.0 - k) + pose(b, fb) * k;
	if (w > 0.0) m = m * (1.0 - w) + (pose(b2, fa) * (1.0 - k) + pose(b2, fb) * k) * w;
	lp = VERTEX; VERTEX = (m * vec4(VERTEX, 1.0)).xyz; NORMAL = normalize(mat3(m) * NORMAL); tint = INSTANCE_CUSTOM.w; hide = COLOR.a < 0.45 ? 1.0 : 0.0;
}
void fragment() {
	float dist = length(VERTEX), near = 1.0 - smoothstep(10.0, 34.0, dist); vec3 c = COLOR.rgb; float ro = 0.88;
	if (hide > 0.5) {
		// Fell: Braune, Dunkelbraune, Füchse, Rappen, wenige Schimmel; Beine und Mähne dunkler ausser beim Fuchs
		float t = fract(tint * 7.13); vec3 base = t < 0.42 ? vec3(0.125, 0.062, 0.030) : t < 0.66 ? vec3(0.062, 0.034, 0.020) : t < 0.84 ? vec3(0.185, 0.082, 0.034) : t < 0.95 ? vec3(0.020, 0.017, 0.016) : vec3(0.36, 0.35, 0.33);
		float g = COLOR.r; if (t > 0.66 && t < 0.84) g = mix(g, 0.75, 0.55); if (t >= 0.95) g = mix(g, 0.6, 0.3); c = base * g; float patchy = vn(lp * 5.0); c *= 0.80 + 0.42 * patchy; c = mix(c, c * 0.62, smoothstep(0.95, 0.80, lp.y) * 0.5 * step(0.5, g)); c *= 1.0 + 0.16 * (vn(lp * vec3(40.0, 160.0, 160.0)) - 0.5) * near; ro = 0.52 + 0.2 * patchy;
	} else {
		bool skin = COLOR.a > 0.93 && COLOR.a < 0.99; if (skin) { float t2 = fract(tint * 5.37); c *= mix(vec3(0.86, 0.80, 0.76), vec3(1.16, 1.12, 1.10), t2); c = mix(c, c * vec3(1.12, 0.84, 0.80), smoothstep(0.45, 0.75, vn(lp * 26.0)) * 0.5); c *= 0.90 + 0.18 * vn(lp * 90.0); float dirt = smoothstep(0.50, 0.78, vn(lp * 17.0 + tint * 9.0)); c = mix(c, vec3(0.105, 0.080, 0.055), dirt * 0.42); ro = 0.62; } else c *= 0.84 + 0.30 * tint; float weave = vn(lp * 420.0), fold = vn(lp * vec3(16.0, 34.0, 16.0)) * 0.6 + vn(lp * vec3(34.0, 60.0, 34.0)) * 0.4; bool hard = (COLOR.a < 0.99 && COLOR.a > 0.45) , metal = hard && COLOR.a < 0.65; if (skin) {} else if (hard && !metal) { c *= 0.9 + 0.2 * vn(lp * 30.0); ro = 0.55; } else if (!metal) { c *= 1.0 + (0.16 * (weave - 0.5) + 0.16 * (fold - 0.5)) * near; float mud = smoothstep(0.62, 0.05, lp.y) * (0.35 + 0.65 * vn(lp * 9.0)); c = mix(c, vec3(0.135, 0.100, 0.062), mud * 0.55); } else { METALLIC = 0.6; ro = 0.45; }
		// Falten als Höhenfeld
		if (near > 0.02 && !hard) { float h = fold * 0.0045 + weave * 0.00035; vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1); vec3 gr = sign(det) * (dFdx(h) * r1 + dFdy(h) * r2); NORMAL = normalize(abs(det) * NORMAL - gr * near); }
	}
	ALBEDO = c; ROUGHNESS = ro; SPECULAR = 0.3; RIM = hide > 0.5 ? 0.12 : 0.18; RIM_TINT = 0.6;
}
