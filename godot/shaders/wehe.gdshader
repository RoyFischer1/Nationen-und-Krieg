shader_type spatial;
// Schneewehe: gleiche Farben wie der Schneeboden, feine Windriefen quer zum Kamm
varying vec3 wp; float h21(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h21(i), h21(i + vec2(1,0)), f.x), mix(h21(i + vec2(0,1)), h21(i + vec2(1,1)), f.x), f.y); }
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() { vec2 p = wp.xz + 2000.0; float near = 1.0 - smoothstep(14.0, 60.0, length(VERTEX)), a = vn(p * 0.9), g = mix(0.5, vn(p * 34.0) * 0.6 + vn(p * 71.0) * 0.4, near), h = vn(vec2(p.x * 1.1, p.y * 6.0) + vn(p * 1.7)) * 0.5 + a * 0.5;
	ALBEDO = mix(vec3(0.730, 0.770, 0.835), vec3(0.805, 0.830, 0.868), 0.35 + 0.5 * a) * (0.965 + 0.07 * g); ROUGHNESS = 0.9; SPECULAR = 0.16; vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1); vec3 gr = sign(det) * (dFdx(h) * r1 + dFdy(h) * r2); NORMAL = normalize(abs(det) * NORMAL - gr * 0.035 * near); }
