shader_type spatial;
render_mode cull_back, depth_draw_opaque;

// Boden-Muster im Voxel-Paletten-Look (Grafikplan Schritt 2, 09.12.2026).
// Zweck: große flache Flächen (Sand, Gras, Asphalt, Planken, Wasser, Lava …) bekommen ein Pixelmuster in
// Weltkoordinaten, ohne Texturdateien. Standard 8 Pixel je Meter: bei Spielkamera 2 bis 3 Bildpunkte je Pixel
// (Art-Bible Kapitel 4). Hell- und Dunkelstufen werden aus albedo abgeleitet und danach auf die nächste Farbe der
// 32er-Palette gezogen (docs/art/two-palette-32.hex), wenn palette_snap an ist (Standard aus: die Palette hat für Sand, Beton und nassen Sand keine Mitteltöne, der Boden sprang auf Zitrone und Lachs).
// Ziel-Renderer: Forward+ (Spiel), läuft auch in Compatibility.
// Aufwand: je Fragment höchstens 9 Hash-Aufrufe (Zellrisse), 32 Abstände für die Palette (nur mit palette_snap), keine Texturzugriffe.
// Die Verzweigung über pattern hängt nur an einer Uniform; alle Fragmente eines Materials gehen denselben Zweig.
// Muster: 0 Rauschen, 1 Sand, 2 Gras, 3 Asphalt, 4 Pflaster, 5 Planken, 6 Basalt, 7 Wasser, 8 Lava, 9 Kies,
// 10 Waldboden, 11 nasser Sand.

global uniform float ps1_jitter;

group_uniforms boden;
uniform vec4 albedo : source_color = vec4(1.0);
uniform int pattern : hint_range(0, 11) = 0;
uniform float texels_per_meter : hint_range(2.0, 32.0) = 8.0;
/// Planken: 0 = Fugen laufen entlang Z, 1 = entlang X.
uniform int plank_axis : hint_range(0, 1) = 0;
uniform bool unshaded = false;
/// Jede Farbe auf die nächste Palettenfarbe ziehen (Art-Bible: nur 32 Farben).
uniform bool palette_snap = false;
/// Helligkeit je Ecke (Grau in den Eckfarben), z. B. dunkler im Tunnel (Rennstrecken).
uniform bool vertex_shade = false;
/// UV = Meter quer und längs der Fahrbahn: Randlinien und Mittelstriche auf Asphalt, Spurrillen auf losem Boden,
/// Bretter quer zur Fahrt.
uniform bool track_uv = false;
uniform float lane_half_width = 8.0;
group_uniforms ps1;
/// Rastergröße fürs Einrasten wie in ps1.gdshaderinc.
uniform vec2 snap_grid = vec2(480.0, 270.0);
group_uniforms;

varying vec3 world_pos;

const vec3 PALETTE[32] = vec3[32](
	vec3(0.1020, 0.0784, 0.1373),
	vec3(0.2314, 0.2000, 0.2745),
	vec3(0.4196, 0.3922, 0.4706),
	vec3(0.6588, 0.6353, 0.7020),
	vec3(0.8902, 0.8745, 0.9098),
	vec3(1.0000, 0.9804, 0.9412),
	vec3(0.3529, 0.2275, 0.1647),
	vec3(0.5490, 0.3529, 0.2353),
	vec3(0.7686, 0.5373, 0.3529),
	vec3(0.9098, 0.7686, 0.5412),
	vec3(0.9608, 0.8706, 0.6902),
	vec3(0.9490, 0.7137, 0.6275),
	vec3(0.5569, 0.1216, 0.2275),
	vec3(0.8784, 0.2627, 0.4196),
	vec3(1.0000, 0.6235, 0.7216),
	vec3(0.1843, 0.3647, 0.1804),
	vec3(0.4353, 0.6824, 0.2275),
	vec3(0.7216, 0.8784, 0.4784),
	vec3(0.1373, 0.1882, 0.4314),
	vec3(0.2471, 0.4353, 0.8784),
	vec3(0.6235, 0.7608, 1.0000),
	vec3(0.0784, 0.3529, 0.3882),
	vec3(0.1843, 0.6392, 0.6392),
	vec3(0.5608, 0.8784, 0.8392),
	vec3(0.4235, 0.7686, 0.9412),
	vec3(0.7843, 0.9255, 1.0000),
	vec3(0.7098, 0.4627, 0.1647),
	vec3(0.9647, 0.7569, 0.2275),
	vec3(1.0000, 0.9412, 0.5412),
	vec3(1.0000, 0.4784, 0.1804),
	vec3(0.3569, 0.1647, 0.5255),
	vec3(0.6392, 0.3725, 0.8784));

// Palette und feste Farben stehen in sRGB; gerechnet wird linear (albedo mit source_color ist schon linear).
vec3 lin(vec3 c) { return pow(c, vec3(2.2)); }

vec3 to_palette(vec3 c) {
	c = pow(max(c, vec3(0.0)), vec3(1.0 / 2.2));
	vec3 best = PALETTE[0];
	float bd = 9.0;
	for (int i = 0; i < 32; i++) {
		vec3 d = c - PALETTE[i];
		// Helligkeit zählt doppelt, damit Hell/Dunkel-Stufen nicht auf eine fremde Farbgruppe springen.
		float dist = dot(d, d) + 2.0 * pow(dot(d, vec3(0.299, 0.587, 0.114)), 2.0);
		if (dist < bd) { bd = dist; best = PALETTE[i]; }
	}
	return lin(best);
}

const float BAYER[16] = float[16](
	0.0 / 16.0, 8.0 / 16.0, 2.0 / 16.0, 10.0 / 16.0,
	12.0 / 16.0, 4.0 / 16.0, 14.0 / 16.0, 6.0 / 16.0,
	3.0 / 16.0, 11.0 / 16.0, 1.0 / 16.0, 9.0 / 16.0,
	15.0 / 16.0, 7.0 / 16.0, 13.0 / 16.0, 5.0 / 16.0);

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec4 clip = PROJECTION_MATRIX * (MODELVIEW_MATRIX * vec4(VERTEX, 1.0));
	// Bodennahe Ecken rasten nicht ein (10.12.2026, wie in ps1.gdshaderinc): übereinanderliegende Bodenschichten
	// (Wege, Beete, Rasenflecken) flackerten sonst gegeneinander, weil jede ihre Ecken anders einrastete.
	if (ps1_jitter > 0.5 && clip.w > 0.0 && world_pos.y > 0.3) {
		vec2 ndc = clip.xy / clip.w;
		ndc = round(ndc * snap_grid) / snap_grid;
		clip.xy = ndc * clip.w;
	}
	POSITION = clip;
}

// Ganzzahliges Rauschen (stabil auf allen Grafikkarten, anders als fract(sin)).
float hash(ivec2 p, int salt) {
	uint h = uint(p.x) * 374761393u + uint(p.y) * 668265263u + uint(salt) * 2246822519u;
	h = (h ^ (h >> 13u)) * 1274126177u;
	h = h ^ (h >> 16u);
	return float(h & 0xFFFFu) / 65535.0;
}

// Weiches Rauschen auf groben Zellen (Flecken, Wellen), Ergebnis 0..1.
float blob(vec2 p, int salt) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	ivec2 c = ivec2(i);
	float a = hash(c, salt), b = hash(c + ivec2(1, 0), salt);
	float d = hash(c + ivec2(0, 1), salt), e = hash(c + ivec2(1, 1), salt);
	return mix(mix(a, b, f.x), mix(d, e, f.x), f.y);
}

// Abstand zur nächsten Zellgrenze (Risse, Lava-Schollen), p in Zellen.
float cell_edge(vec2 p, int salt) {
	vec2 i = floor(p);
	float d1 = 9.0, d2 = 9.0;
	for (int y = -1; y <= 1; y++)
	for (int x = -1; x <= 1; x++) {
		ivec2 c = ivec2(i) + ivec2(x, y);
		vec2 o = vec2(hash(c, salt), hash(c, salt + 7)) * 0.8 + 0.1;
		float d = length(vec2(c) + o - p);
		if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) { d2 = d; }
	}
	return d2 - d1;
}

vec3 shade(vec3 base, float k) { return clamp(base * k, 0.0, 1.0); }

void fragment() {
	vec2 w = world_pos.xz;
	vec2 tp = floor(w * texels_per_meter);   // Pixel in Welt
	ivec2 t = ivec2(tp);
	vec2 pc = (tp + 0.5) / texels_per_meter; // Mitte des Pixels in Metern
	float n = hash(t, 1);
	float patch = blob(pc / 4.0, 2);          // Flecken mit rund 4 m
	vec3 base = albedo.rgb;
	if (vertex_shade) base *= COLOR.r * COLOR.r; // Eckfarbe ungefähr in sRGB gemeint
	vec2 road = (floor(UV * texels_per_meter) + 0.5) / texels_per_meter;
	vec3 c = base;
	float a = albedo.a;
	float tm = TIME;

	if (pattern == 0) {
		c = n < 0.12 ? shade(base, 1.08) : n > 0.88 ? shade(base, 0.92) : base;
		c = shade(c, 0.96 + patch * 0.08);
	} else if (pattern == 1 || pattern == 11) {
		// Sand: schräge Windrippel aus Bändern, die mit Flecken leicht verbogen werden, dazu Muschel- und Kieselpixel.
		float r = sin((pc.x * 0.8 + pc.y * 0.55) * 4.2 + blob(pc / 3.0, 3) * 6.0);
		c = r > 0.82 ? shade(base, 1.07) : r < -0.9 ? shade(base, 0.94) : base;
		c = shade(c, 0.95 + patch * 0.1);
		if (pattern == 11) c = shade(c, 0.97 + 0.03 * sin(pc.x * 3.0 + tm * 0.8));
		if (n > 0.993) c = lin(vec3(1.0, 0.98, 0.94));          // Muschel (Sahne)
		else if (n < 0.006) c = shade(base, 0.7);          // Kiesel
	} else if (pattern == 2) {
		// Gras: Büschel als 1×2-Pixel, dunkler Grund in Flecken, selten Blüten in Palettenfarben.
		c = shade(base, 0.95 + patch * 0.1);
		float tuft = hash(t / ivec2(1, 2), 4);
		if (tuft > 0.9) c = shade(base, 1.12);
		else if (tuft < 0.08) c = shade(base, 0.9);
		float fl = hash(t, 5);
		if (fl > 0.9985) c = lin(vec3(1.0, 0.92, 0.35));        // Zitrone
		else if (fl < 0.0012) c = lin(vec3(1.0, 0.98, 0.94));   // Sahne
		else if (fl > 0.9975 && fl <= 0.9985) c = lin(vec3(1.0, 0.62, 0.72)); // Erdbeere hell
	} else if (pattern == 3) {
		// Asphalt: feiner Splitt, Flickstellen, selten Risse.
		c = n < 0.18 ? shade(base, 1.1) : n > 0.86 ? shade(base, 0.9) : base;
		if (blob(pc / 6.0, 6) > 0.78) c = shade(c, 0.88);
		// Aus der Verfolgerkamera der Rennen wären dieselben Risse ein Spinnennetz: dort dünner und blasser.
		if (cell_edge(pc / 5.0, 8) < (track_uv ? 0.012 : 0.03)) c = shade(base, track_uv ? 0.88 : 0.75);
	} else if (pattern == 4) {
		// Pflaster: Platten 2 m, dunkle Fugen, jede Platte eigener Ton (1-m-Platten wirkten aus der Ferne kariert).
		vec2 g = pc / 2.0;
		ivec2 tile = ivec2(floor(g));
		vec2 f = fract(g);
		float edge = 0.5 / texels_per_meter;
		c = shade(base, 0.96 + hash(tile, 9) * 0.07);
		if (n > 0.9) c = shade(c, 1.04);
		if (f.x < edge || f.y < edge) c = shade(base, 0.88);
	} else if (pattern == 5) {
		// Planken: Bretter 0,25 m breit, versetzte Stöße, Maserung, Nägel.
		vec2 g = track_uv ? road : plank_axis == 0 ? pc.yx : pc;
		float row = floor(g.y * 4.0);
		float along = g.x + hash(ivec2(int(row), 0), 10) * 3.0;
		float seg = floor(along / 3.0);
		c = shade(base, 0.9 + hash(ivec2(int(row), int(seg)), 11) * 0.16);
		float fy = fract(g.y * 4.0), fx = fract(along / 3.0);
		if (fy < 0.13) c = shade(base, 0.68);                       // Fuge
		else if (fx < 0.03) c = shade(base, 0.72);                  // Stoß
		else if (hash(ivec2(int(row), int(floor(along * 1.5))), 12) > 0.75 && fract(g.y * 16.0) < 0.25) c = shade(c, 0.92); // Maserung
		if (fx > 0.05 && fx < 0.09 && fy > 0.4 && fy < 0.62) c = lin(vec3(0.35, 0.33, 0.36)); // Nagel
	} else if (pattern == 6) {
		// Basalt: Schollen mit Rissen, Ascheflecken.
		float e = cell_edge(pc / 2.5, 13);
		c = shade(base, 0.92 + patch * 0.15);
		if (e < 0.05) c = shade(base, 0.62);
		if (n > 0.97) c = shade(base, 1.35);
		if (blob(pc / 7.0, 14) > 0.72) c = mix(c, lin(vec3(0.45, 0.42, 0.41)), 0.5);
	} else if (pattern == 7) {
		// Wasser: zwei langsame Wellenbänder in Pixeln, dazu Glitzern, das wandert.
		float wv = sin(pc.x * 1.3 + pc.y * 0.4 + tm * 1.2 + blob(pc / 5.0, 15) * 4.0);
		float wv2 = sin(pc.y * 1.7 - pc.x * 0.3 - tm * 0.9);
		c = wv + wv2 > 1.4 ? shade(base, 1.18) : wv + wv2 < -1.5 ? shade(base, 0.86) : base;
		ivec2 drift = ivec2(floor(vec2(tm * 1.5, tm * 0.6)));
		float gl = hash(t + drift, 16);
		if (gl > 0.996) c = lin(vec3(0.92, 0.97, 1.0));
	} else if (pattern == 8) {
		// Lava: helle Adern zwischen dunkler Kruste, die Kruste treibt langsam, die Adern pulsieren.
		vec2 flow = pc + vec2(tm * 0.25, tm * 0.12);
		float e = cell_edge(flow / 2.2, 17);
		float pulse = 0.5 + 0.5 * sin(tm * 2.0 + blob(pc / 3.0, 18) * 6.28);
		vec3 crust = lin(vec3(0.35, 0.12, 0.06));
		vec3 hot = lin(vec3(1.0, 0.8, 0.2));
		c = e < 0.12 ? mix(base, hot, pulse * 0.7) : e < 0.3 ? base : mix(crust, base, 0.35);
		if (n > 0.995) c = hot;
	} else if (pattern == 9) {
		// Kies: dichte Körner in drei Tönen.
		c = n < 0.3 ? shade(base, 1.1) : n > 0.7 ? shade(base, 0.86) : base;
		if (hash(t, 19) > 0.97) c = shade(base, 1.25);
	} else if (pattern == 10) {
		// Waldboden: Nadeln und Laub, dunkle Flecken.
		c = shade(base, 0.85 + patch * 0.25);
		float leaf = hash(t / ivec2(2, 1), 20);
		if (leaf > 0.93) c = lin(vec3(0.45, 0.3, 0.18));
		else if (leaf < 0.05) c = shade(base, 1.3);
	}

	// Fahrbahn: Linien und Spuren folgen der Strecke, nicht der Welt.
	vec3 mark = c;
	bool marked = false;
	if (track_uv) {
		float side = abs(road.x);
		if (pattern == 3) {
			bool edge = abs(side - (lane_half_width - 0.75)) < 0.16;
			bool dash = side < 0.15 && mod(road.y, 9.0) < 3.5;
			if ((edge || dash) && hash(t, 21) > 0.12) { mark = lin(vec3(0.9, 0.88, 0.82)) * (vertex_shade ? COLOR.r : 1.0); marked = true; }
			// Reifenabrieb auf der Ideallinie
			else if (abs(side - lane_half_width * 0.42) < 0.5) c = shade(c, 0.9);
		} else if (pattern == 1 || pattern == 9 || pattern == 2) {
			float rut = abs(side - lane_half_width * 0.42);
			if (rut < 0.55) c = shade(c, rut < 0.3 ? 0.84 : 0.91);
			else if (rut < 0.75) c = shade(c, 1.06);
		}
	}

	// Ferne: Wird ein Musterpixel kleiner als ein Bildpunkt, flimmert es als Salz und Pfeffer. Dann zur Grundfarbe
	// ausblenden (Fläche bleibt gleich hell, nur das Muster verschwindet). fwidth misst Meter je Bildpunkt.
	float texel_on_screen = 1.0 / max(length(fwidth(w)) * texels_per_meter, 1e-4);
	float keep = smoothstep(0.7, 1.6, texel_on_screen);
	if (pattern != 7 && pattern != 8) c = mix(base * (0.96 + patch * 0.08), c, keep);
	if (marked) c = mix(base, mark, max(keep, 0.55));

	// Dither-Transparenz wie in ps1.gdshaderinc (Wasser bleibt halb durchsichtig ohne Sortierfehler).
	if (a < 0.999) {
		ivec2 p = ivec2(FRAGCOORD.xy) % 4;
		if (a <= BAYER[p.y * 4 + p.x]) discard;
	}
	if (palette_snap) c = to_palette(c);
	if (unshaded) {
		ALBEDO = vec3(0.0);
		EMISSION = c;
	} else {
		ALBEDO = c;
	}
	ROUGHNESS = 0.9;
	SPECULAR = 0.2;
}
