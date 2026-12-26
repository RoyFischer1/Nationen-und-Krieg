shader_type spatial;
// Figur aus starren Gliedern. UV.x = Glied; Textur "poses": je Zeile ein Bild, je Glied drei Texel (3×4-Matrix).
// INSTANCE_CUSTOM: x Bild A, y Bild B, z Übergang, w Farbton
uniform sampler2D poses : filter_nearest, repeat_disable;
varying float tint;
mat4 pose(int b, int f) { vec4 r0 = texelFetch(poses, ivec2(b * 3, f), 0), r1 = texelFetch(poses, ivec2(b * 3 + 1, f), 0), r2 = texelFetch(poses, ivec2(b * 3 + 2, f), 0); return transpose(mat4(r0, r1, r2, vec4(0.0, 0.0, 0.0, 1.0))); }
void vertex() {
	int b = int(UV.x + 0.5); float k = INSTANCE_CUSTOM.z;
	mat4 a = pose(b, int(INSTANCE_CUSTOM.x + 0.5)), c = pose(b, int(INSTANCE_CUSTOM.y + 0.5));
	mat4 m = a * (1.0 - k) + c * k;
	VERTEX = (m * vec4(VERTEX, 1.0)).xyz; NORMAL = normalize(mat3(m) * NORMAL); tint = INSTANCE_CUSTOM.w;
}
void fragment() { ALBEDO = COLOR.rgb * (0.80 + 0.36 * tint); ROUGHNESS = 0.88; SPECULAR = 0.25; }
