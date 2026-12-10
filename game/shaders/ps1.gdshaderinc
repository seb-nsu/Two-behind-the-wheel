// PS1-Look (Aufgabe 3.1, GDD 15.1): Vertex-Snapping auf ein grobes Raster, affine Texturen, Dither-Transparenz.
// ps1_jitter (global, 0/1) schaltet das Wackeln ab (F6 im Prototyp, später Option in den Einstellungen).

global uniform float ps1_jitter;

uniform vec4 albedo : source_color = vec4(1.0);
uniform bool use_vertex_color = false;
uniform sampler2D albedo_texture : source_color, filter_nearest, repeat_enable, hint_default_white;
uniform vec2 uv_scale = vec2(1.0);
/// Rastergröße fürs Einrasten (halbe interne Auflösung 960 × 540 wackelt sichtbar, aber nicht unruhig).
uniform vec2 snap_grid = vec2(480.0, 270.0);
/// Wiegen im Wind (0 = still): Palmen, Tannen, Schirme, Fahnen. Ausschlag wächst mit der Höhe im Modell, die Phase
/// hängt vom Ort ab, damit nicht alles im Gleichtakt schwingt. Bewusst eine Material-Uniform und keine
/// instance uniform: Die Arenen haben Tausende Meshes, der Puffer für Instanz-Werte (4096) wäre sofort voll.
uniform float ps1_sway = 0.0;

/// Bis zu dieser Höhe (m) rasten Ecken nicht ein: Bodenschichten bleiben tiefengleich, siehe vertex().
const float GROUND_NO_SNAP = 0.3;

varying vec3 affine_uv;
varying vec4 vcol;

const float BAYER[16] = float[16](
	0.0 / 16.0, 8.0 / 16.0, 2.0 / 16.0, 10.0 / 16.0,
	12.0 / 16.0, 4.0 / 16.0, 14.0 / 16.0, 6.0 / 16.0,
	3.0 / 16.0, 11.0 / 16.0, 1.0 / 16.0, 9.0 / 16.0,
	15.0 / 16.0, 7.0 / 16.0, 13.0 / 16.0, 5.0 / 16.0);

void vertex() {
	if (ps1_sway > 0.0) {
		float ph = TIME * 1.6 + dot(NODE_POSITION_WORLD.xz, vec2(0.37, 0.21));
		float h = max(VERTEX.y, 0.0);
		VERTEX.xz += vec2(sin(ph), sin(ph * 0.77 + 1.3) * 0.6) * ps1_sway * h * h * 0.012;
	}
	vec4 clip = PROJECTION_MATRIX * (MODELVIEW_MATRIX * vec4(VERTEX, 1.0));
	// Bodennahe Ecken (unter GROUND_NO_SNAP über dem Boden) rasten nicht ein (10.12.2026): Wege, Beete und Flecken liegen
	// nur Millimeter übereinander. Rastet jede Schicht ihre Ecken anders ein, kippt die Tiefe um einen halben Bildpunkt,
	// das sind am Boden mehrere Zentimeter, und die Schichten flackern gegeneinander (Z-Fighting, auch im Stand).
	float world_y = (MODEL_MATRIX * vec4(VERTEX, 1.0)).y;
	if (ps1_jitter > 0.5 && clip.w > 0.0 && world_y > GROUND_NO_SNAP) {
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
