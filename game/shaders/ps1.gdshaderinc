// PS1-Look (Aufgabe 3.1, GDD 15.1): Vertex-Snapping auf ein grobes Raster, affine Texturen, Dither-Transparenz.
// ps1_jitter (global, 0/1) schaltet das Wackeln ab (F6 im Prototyp, später Option in den Einstellungen).

global uniform float ps1_jitter;

uniform vec4 albedo : source_color = vec4(1.0);
uniform bool use_vertex_color = false;
uniform sampler2D albedo_texture : source_color, filter_nearest, repeat_enable, hint_default_white;
uniform vec2 uv_scale = vec2(1.0);
/// Rastergröße fürs Einrasten (halbe interne Auflösung 960 × 540 wackelt sichtbar, aber nicht unruhig).
uniform vec2 snap_grid = vec2(480.0, 270.0);

varying vec3 affine_uv;
varying vec4 vcol;

const float BAYER[16] = float[16](
	0.0 / 16.0, 8.0 / 16.0, 2.0 / 16.0, 10.0 / 16.0,
	12.0 / 16.0, 4.0 / 16.0, 14.0 / 16.0, 6.0 / 16.0,
	3.0 / 16.0, 11.0 / 16.0, 1.0 / 16.0, 9.0 / 16.0,
	15.0 / 16.0, 7.0 / 16.0, 13.0 / 16.0, 5.0 / 16.0);

void vertex() {
	vec4 clip = PROJECTION_MATRIX * (MODELVIEW_MATRIX * vec4(VERTEX, 1.0));
	if (ps1_jitter > 0.5 && clip.w > 0.0) {
		vec2 ndc = clip.xy / clip.w;
		ndc = round(ndc * snap_grid) / snap_grid;
		clip.xy = ndc * clip.w;
	}
	POSITION = clip;
	// Affine Texturen: UV mit w multiplizieren und im Fragment wieder teilen hebt die Perspektivkorrektur auf.
	affine_uv = vec3(UV * uv_scale * clip.w, clip.w);
	vcol = COLOR;
}

vec4 ps1_color(vec2 uv_fallback, vec2 fragcoord) {
	vec2 uv = ps1_jitter > 0.5 ? affine_uv.xy / affine_uv.z : uv_fallback * uv_scale;
	vec4 c = albedo * texture(albedo_texture, uv);
	if (use_vertex_color) c *= vcol;
	// Dither-Transparenz statt Blending (keine Sortierprobleme, typischer PS1-Look).
	if (c.a < 0.999) {
		ivec2 p = ivec2(fragcoord) % 4;
		if (c.a <= BAYER[p.y * 4 + p.x]) discard;
	}
	return c;
}
