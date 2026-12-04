shader_type canvas_item;

// PS1-Farbtiefe (Aufgabe 3.1): 15 Bit (5 Bit je Kanal) mit geordnetem Dithering über dem 3D-Bild.
// Liegt unter dem HUD, damit Texte klar bleiben.

uniform sampler2D screen : hint_screen_texture, filter_nearest;
uniform float levels = 31.0;
uniform float dither_strength = 1.0;

const float BAYER[16] = float[16](
	0.0 / 16.0, 8.0 / 16.0, 2.0 / 16.0, 10.0 / 16.0,
	12.0 / 16.0, 4.0 / 16.0, 14.0 / 16.0, 6.0 / 16.0,
	3.0 / 16.0, 11.0 / 16.0, 1.0 / 16.0, 9.0 / 16.0,
	15.0 / 16.0, 7.0 / 16.0, 13.0 / 16.0, 5.0 / 16.0);

void fragment() {
	vec3 c = texture(screen, SCREEN_UV).rgb;
	ivec2 p = ivec2(FRAGCOORD.xy) % 4;
	float d = (BAYER[p.y * 4 + p.x] - 0.5) * dither_strength / levels;
	COLOR = vec4(floor((c + d) * levels + 0.5) / levels, 1.0);
}
