shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, shadows_disabled, cull_disabled, fog_disabled;
// Leuchtspur und Funken: heller Kern, weicher Hof, nach hinten auslaufend
varying vec4 col;
void vertex() { col = COLOR; }
void fragment() { float q = abs(UV.y * 2.0 - 1.0), l = clamp(UV.x, 0.0, 1.0); q = min(q, 1.0); float kern = exp(-q * q * 22.0), hof = exp(-q * q * 4.0) * (1.0 - q); float lang = pow(l, 1.4) * smoothstep(1.0, 0.965, l); ALBEDO = (mix(col.rgb, vec3(max(col.r, max(col.g, col.b))) * vec3(1.0, 0.93, 0.78), 0.45 * l) * kern + col.rgb * hof * 0.20) * col.a * lang; /* deckt den Grund im Kern ab: über hellem Sand wäre eine nur addierte Spur unsichtbar */ ALPHA = clamp(kern * lang * col.a * 0.9 * smoothstep(1.8, 4.0, max(col.r, col.g)), 0.0, 1.0); }
