shader_type spatial;
global uniform float wueste;
// Feldgegenstände: Werkstoff steckt in COLOR.a (0,9 Holz, 0,8 Rinde, 0,7 Stein, 0,6 Erde, 0,5 Stroh, 0,4 Sackleinen, 0,3 Eisen, 0,2 Ziegel, 0,1 Wasser). UV = Maserung in m, lp = Lage im Gegenstand
varying vec3 lp; varying vec3 wn; varying float tn;
float h31(vec3 p) { p = fract(p * 0.1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
float v3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(h31(i), h31(i + vec3(1,0,0)), f.x), mix(h31(i + vec3(0,1,0)), h31(i + vec3(1,1,0)), f.x), f.y), mix(mix(h31(i + vec3(0,0,1)), h31(i + vec3(1,0,1)), f.x), mix(h31(i + vec3(0,1,1)), h31(i + vec3(1,1,1)), f.x), f.y), f.z); }
float f3(vec3 p) { return v3(p) * 0.52 + v3(p * 2.1 + 3.7) * 0.27 + v3(p * 4.3 + 8.1) * 0.14 + v3(p * 8.7 + 1.3) * 0.07; }
float n2(vec2 p) { return v3(vec3(p, 0.5)); }
vec3 beule(vec3 n, vec3 vp, float h, float k) { vec3 a = dFdx(vp), b = dFdy(vp); vec3 r1 = cross(b, n), r2 = cross(n, a); float d = dot(a, r1); vec3 g = sign(d) * (dFdx(h) * r1 + dFdy(h) * r2); return normalize(abs(d) * n - g * k); }
void vertex() { vec3 o = MODEL_MATRIX[3].xyz; tn = fract(sin(dot(o.xz, vec2(12.98, 78.23))) * 43758.5); lp = VERTEX; wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); }
void fragment() {
	int s = int(floor(COLOR.a * 10.0 + 0.5)); vec3 c = COLOR.rgb, q = lp + tn * 7.0, n = NORMAL; float h = 0.5, rau = 0.92, sp = 0.18, me = 0.0, ao = 1.0, k = 0.0, fern = 1.0 - smoothstep(18.0, 60.0, length(VERTEX)); float oben = clamp(wn.y, 0.0, 1.0);
	if (s == 9) { // Holz: verwittertes Brett, Fasern längs, Risse, Äste
		vec2 u = UV; float welle = n2(vec2(u.x * 1.3, u.y * 3.0)) * 0.05, a = n2(vec2(u.x * 2.2, (u.y + welle) * 62.0)), b = n2(vec2(u.x * 6.0, (u.y + welle) * 190.0)); float ri = smoothstep(0.10, 0.0, abs(n2(vec2(u.x * 1.1 + 9.0, (u.y + welle) * 24.0)) - 0.5)) * smoothstep(0.45, 0.75, n2(vec2(u.x * 1.7, u.y * 9.0) + 4.0)); vec2 kn = vec2(u.x * 2.4, u.y * 7.0); vec2 ki = floor(kn), kf = fract(kn) - 0.5; float ast = h31(vec3(ki, 3.0)) > 0.86 ? smoothstep(0.24, 0.05, length(kf * vec2(1.0, 0.6))) : 0.0;
		h = a * 0.6 + b * 0.4 - ri * 0.9 - ast * 0.25; c *= mix(0.62, 1.30, a * 0.65 + b * 0.35) * (1.0 - 0.62 * ri) * (1.0 - 0.45 * ast) * (0.82 + 0.36 * h31(vec3(floor(u * 0.6), 2.0))); c = mix(c, vec3(dot(c, vec3(0.33))) * vec3(1.05, 1.02, 0.96), 0.38 * (0.4 + 0.6 * oben)); k = 0.0035; ao = 1.0 - 0.5 * ri; }
	else if (s == 8) { vec2 u = UV; float a = pow(abs(n2(vec2(u.x * 5.0, u.y * 34.0 + n2(u * vec2(4.0, 9.0)) * 3.0)) * 2.0 - 1.0), 0.6), b = v3(q * 60.0); h = a * 0.75 + b * 0.25; c *= mix(0.42, 1.42, h); c = mix(c, vec3(0.085, 0.110, 0.040) * (0.7 + 0.6 * b), smoothstep(0.35, 0.8, oben) * smoothstep(0.42, 0.62, f3(q * 2.6)) * 0.85 * (1.0 - wueste)); k = 0.010; ao = mix(0.5, 1.0, h); }
	else if (s == 7) { // Stein: Korn, Brüche, Flechten, Moos in Mulden und am Fuss
		float a = f3(q * 3.2), b = f3(q * 13.0), g = v3(q * 95.0), br = smoothstep(0.022, 0.0, abs(f3(q * 2.1 + 5.0) - 0.5)) * smoothstep(0.45, 0.65, v3(q * 1.7)); h = a * 0.55 + b * 0.35 + g * 0.06 - br * 0.22; c *= mix(0.80, 1.55, a * 0.5 + b * 0.5) * (0.90 + 0.20 * g) * (1.0 - 0.30 * br);
		float fl = smoothstep(0.60, 0.68, f3(q * 5.5 + 11.0)) * smoothstep(0.1, 0.6, oben + 0.25); c = mix(c, vec3(0.36, 0.37, 0.29) * (0.8 + 0.4 * b), fl * 0.50 * (1.0 - wueste)); float fo = smoothstep(0.70, 0.75, f3(q * 7.0 + 23.0)); c = mix(c, vec3(0.36, 0.215, 0.050), fo * 0.40); c = mix(c, vec3(0.085, 0.110, 0.038) * (0.6 + 0.8 * v3(q * 40.0)), max(smoothstep(0.55, 0.75, oben * 0.6 + a * 0.6), smoothstep(0.22, 0.0, lp.y)) * smoothstep(0.40, 0.62, b + 0.12) * 0.75 * (1.0 - wueste)); k = 0.018; rau = 0.86; ao = mix(0.75, 1.0, smoothstep(0.25, 0.6, h)); }
	else if (s == 6) { float a = f3(q * 7.0), b = f3(q * 24.0), g = v3(q * 70.0); h = a * 0.5 + b * 0.38 + g * 0.12; c *= mix(0.48, 1.46, h); c = mix(c, vec3(0.33, 0.29, 0.24) * (0.7 + 0.6 * g), smoothstep(0.76, 0.80, v3(q * 17.0)) * 0.6); k = 0.055; ao = mix(0.45, 1.0, smoothstep(0.25, 0.65, h)); rau = 0.97; }
	else if (s == 5) { float a = v3(q * vec3(22.0, 150.0, 22.0)), b = v3(q * vec3(140.0, 30.0, 60.0) + 5.0); h = a * 0.5 + b * 0.5; c *= mix(0.55, 1.45, h); k = 0.006; sp = 0.25; }
	else if (s == 4) { // Sackleinen: Gewebe, Falten, Schmutz unten
		vec3 w = abs(wn); vec2 u = w.y > max(w.x, w.z) ? lp.xz : w.x > w.z ? lp.zy : lp.xy; float ge = (sin(u.x * 420.0) * sin(u.y * 420.0)) * 0.5 + 0.5, fa = f3(q * vec3(9.0, 16.0, 9.0)), dr = f3(q * 4.0); h = fa * 0.86 + ge * 0.05 * fern; c *= mix(1.05, 1.65, fa) * mix(1.0, 0.86 + 0.28 * ge, fern) * (0.75 + 0.5 * dr); c = mix(c, vec3(0.14, 0.10, 0.065), smoothstep(0.55, 0.72, dr) * 0.55); k = 0.016; ao = mix(0.8, 1.0, fa); }
	else if (s == 3) { float a = f3(q * 16.0), b = v3(q * 110.0), ro = smoothstep(0.42, 0.64, a); h = a * 0.5 + b * 0.3; c = mix(c * (0.8 + 0.4 * b), vec3(0.235, 0.105, 0.042) * (0.55 + 0.9 * b), ro); rau = mix(0.55, 0.95, ro); me = mix(0.55, 0.0, ro); sp = 0.4; k = 0.004; }
	else if (s == 2) { float a = f3(q * 9.0), b = v3(q * 60.0); h = a * 0.7 + b * 0.3; c *= mix(0.6, 1.35, a) * (0.85 + 0.3 * b); k = 0.010; }
	else if (s == 1) { rau = 0.08; sp = 0.6; h = v3(vec3(lp.xz * 6.0, TIME * 0.35)); k = 0.006; }
	else { c *= 0.85 + 0.3 * f3(q * 12.0); }
	if (k > 0.0) n = beule(NORMAL, VERTEX, h, k * mix(0.25, 1.0, fern) * 1.6);
	c = mix(c, mix(vec3(0.150, 0.112, 0.072), vec3(0.420, 0.320, 0.200), wueste), s == 6 || s == 1 ? 0.0 : smoothstep(0.30, 0.0, lp.y) * 0.45 * smoothstep(0.25, 0.7, f3(q * 5.0) + 0.25));
	ALBEDO = c * (0.90 + 0.20 * tn); NORMAL = n; ROUGHNESS = rau; SPECULAR = sp; METALLIC = me; AO = ao; AO_LIGHT_AFFECT = 0.35;
}
