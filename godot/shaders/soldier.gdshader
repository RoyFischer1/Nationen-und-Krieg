shader_type spatial;
// UV.x = Körperteil: 0 Rumpf, 1/2 Oberschenkel, 3/4 Unterschenkel, 5 linker Arm. INSTANCE_CUSTOM: x Schrittphase, y Stärke, z Farbton
varying float tint;
vec3 rotz(vec3 p, vec3 c, float a) { p -= c; float s = sin(a), k = cos(a); return vec3(p.x * k - p.y * s, p.x * s + p.y * k, p.z) + c; }
void vertex() {
	int part = int(UV.x + 0.5);
	float ph = INSTANCE_CUSTOM.x, am = INSTANCE_CUSTOM.y;
	tint = INSTANCE_CUSTOM.z;
	float side = (part == 2 || part == 4) ? 3.14159 : 0.0;
	float hip = sin(ph + side) * 0.48 * am;
	float knee = -max(0.0, sin(ph + side - 1.9)) * 0.95 * am;
	vec3 H = vec3(0.0, 0.93, 0.0), K = vec3(0.0, 0.50, 0.0);
	if (part == 3 || part == 4) { VERTEX = rotz(VERTEX, K, knee); NORMAL = rotz(NORMAL, vec3(0.0), knee); }
	if (part >= 1 && part <= 4) { VERTEX = rotz(VERTEX, H, hip); NORMAL = rotz(NORMAL, vec3(0.0), hip); }
	if (part == 5) { float a = -sin(ph) * 0.42 * am; VERTEX = rotz(VERTEX, vec3(0.0, 1.43, 0.0), a); NORMAL = rotz(NORMAL, vec3(0.0), a); }
	VERTEX.y += (abs(cos(ph)) - 0.7) * 0.035 * am;
}
void fragment() { ALBEDO = COLOR.rgb * (0.82 + 0.36 * tint); ROUGHNESS = 0.9; }
