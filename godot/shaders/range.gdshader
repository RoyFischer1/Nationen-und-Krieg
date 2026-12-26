shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, cull_disabled, fog_disabled;
varying vec4 col;
void vertex() { col = COLOR; }
void fragment() { ALBEDO = col.rgb; ALPHA = col.a; }
