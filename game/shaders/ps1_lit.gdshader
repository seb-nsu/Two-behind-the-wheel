shader_type spatial;
render_mode cull_back, depth_draw_opaque;

#include "res://shaders/ps1.gdshaderinc"

void fragment() {
	vec4 c = ps1_color(UV, FRAGCOORD.xy);
	ALBEDO = c.rgb;
	ROUGHNESS = 0.9;
}
