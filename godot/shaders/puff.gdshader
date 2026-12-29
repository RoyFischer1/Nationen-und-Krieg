shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, cull_disabled, blend_premul_alpha, fog_disabled;
// Rauch, Staub, Feuer aus gebackenen Ballen mit Licht aus sechs Richtungen. COLOR = Farbe und Deckkraft; INSTANCE_CUSTOM: x Alter 0..1, y Zufall (über 1: Erdbatzen, rasch zerfasernd), z Glut, w Drehung
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
uniform sampler2D ta : filter_linear_mipmap, repeat_disable; uniform sampler2D tb : filter_linear_mipmap, repeat_disable;
uniform vec3 sonne = vec3(0.5, 0.6, 0.5); uniform vec3 licht = vec3(1.0, 0.94, 0.84); uniform vec3 himmel = vec3(0.88, 0.94, 1.0);
varying vec4 col; varying vec4 cus; varying flat vec3 sl; varying flat vec2 kachel; varying flat float flip; varying flat float gr;
varying float tief; // Tiefe im Blickraum; VERTEX selbst würde nach vertex() noch einmal transformiert
void vertex() {
	col = COLOR; cus = INSTANCE_CUSTOM; float s = length(MODEL_MATRIX[0].xyz), a = cus.w; gr = s; float ca = cos(a), sa = sin(a); vec2 q = vec2(VERTEX.x * ca - VERTEX.y * sa, VERTEX.x * sa + VERTEX.y * ca);
	vec4 c = VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.0); c.xy += q * s; POSITION = PROJECTION_MATRIX * c; tief = c.z;
	// Sonne in die gedrehte Kachel
	vec3 v = normalize((VIEW_MATRIX * vec4(sonne, 0.0)).xyz); sl = vec3(v.x * ca + v.y * sa, -v.x * sa + v.y * ca, v.z);
	float n = floor(fract(cus.y) * 32.0); flip = mod(n, 2.0) < 1.0 ? 1.0 : -1.0; n = floor(n * 0.5); kachel = vec2(mod(n, 4.0), floor(n / 4.0));
}
void fragment() {
	vec2 uv = UV; if (flip < 0.0) uv.x = 1.0 - uv.x; vec2 t = (kachel + clamp(uv, 0.004, 0.996)) * 0.25; vec4 A = texture(ta, t), B = texture(tb, t);
	float alter = cus.x, rag = step(1.0, cus.y);
	// mit dem Alter frisst sich der Ballen von den dünnen Stellen her auf
	float e = mix(alter * 0.42, 0.16 + alter * 0.62, rag); float body = smoothstep(e, e + mix(0.95, 0.45, rag), A.a * mix(1.0, 0.62 + 0.45 * B.a + 0.25 * A.a, 0.7));
	float rad = length(uv * 2.0 - 1.0); body *= 1.0 - smoothstep(mix(0.62, 0.15, smoothstep(0.8, 3.0, gr) * (1.0 - rag)), 0.98, rad) * 0.92;
	float d = texture(depth_tex, SCREEN_UV).r; vec4 w = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, d, 1.0); float soft = smoothstep(0.0, clamp(gr * 0.8, 0.25, 2.2), tief - w.z / w.w); body *= soft;
	float lx = sl.x * flip; vec3 p = max(vec3(lx, sl.y, sl.z), 0.0), m = max(-vec3(lx, sl.y, sl.z), 0.0); float L = dot(A.rgb, p * p) + dot(B.rgb, m * m);
	float oben = mix(B.g, A.g, 0.5 + 0.5 * cos(cus.w)); vec3 li = licht * (0.08 + 1.05 * L) + himmel * (0.10 + 0.24 * oben);
	float al = body * col.a; vec3 rauch = col.rgb * li;
	// Glut sitzt im dichten Kern und kühlt aus: weissgelb, orange, dunkelrot, Russ
	float h = B.a * (1.55 - 1.25 * alter) * min(cus.z, 1.6) + (A.a - 0.6) * 0.15; vec3 glut = mix(vec3(0.55, 0.035, 0.004), vec3(2.6, 0.62, 0.05), smoothstep(0.22, 0.55, h)); glut = mix(glut, vec3(5.0, 2.9, 0.95), smoothstep(0.55, 1.05, h)); float brennt = smoothstep(0.12, 0.42, h) * step(0.02, cus.z);
	ALBEDO = mix(rauch * al * mix(1.0, 0.35, min(1.0, cus.z)), glut * body * max(col.a, 0.8), brennt); ALPHA = al * (1.0 - 0.25 * brennt);
}
