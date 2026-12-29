// Lichtnetz am Grund von Wasser (Kaustik), 29.12.2026. Neu geschrieben nach der Idee von „causticLace“ aus
// https://github.com/gokayfem/glsl-studies (MIT, Commit fbd8580): helle Linien dort, wo verbogene Wellen durch null gehen.
shader_type spatial;
render_mode cull_back, depth_draw_opaque;

// Für Böden unter Wasser oder Wände daneben. Muster in Weltkoordinaten (x/z), ohne Texturen.
// Aufwand: 12 Sinus je Bildpunkt. Die Linien leuchten nur, wo Licht hinfällt (sie hellen albedo auf).

group_uniforms kaustik;
uniform vec4 albedo : source_color = vec4(0.45, 0.40, 0.30, 1.0);
uniform vec3 lichtfarbe : source_color = vec3(0.85, 1.0, 0.95);
/// 0 = aus.
uniform float staerke : hint_range(0.0, 4.0) = 1.5;
/// Maschen je Meter, ungefähr.
uniform float dichte : hint_range(0.1, 8.0) = 1.0;
uniform float tempo : hint_range(0.0, 3.0) = 0.6;
/// Linienbreite.
uniform float breite : hint_range(0.02, 0.6) = 0.18;
/// Pixel je Meter für den Pixel-Look, 0 = glatt.
uniform float pixel_je_meter : hint_range(0.0, 64.0) = 0.0;
group_uniforms;

varying vec3 welt;

void vertex() { welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

// Ein Netz aus Linien, 0..1. weich = Größe eines Bildpunkts im Muster, damit es in der Ferne nicht flimmert.
float netz(vec2 p, float t, float weich) {
	p += 0.35 * vec2(sin(p.y * 1.3 + t), sin(p.x * 1.1 - t * 0.8));
	p += 0.18 * vec2(sin(p.y * 2.7 - t * 1.3), sin(p.x * 2.3 + t * 1.1));
	float f = sin(p.x * 2.1 + p.y * 0.7) + sin(p.y * 2.4 - p.x * 0.9);
	float linie = 1.0 - smoothstep(0.0, breite + weich * 3.0, abs(f));
	return linie * linie;
}

void fragment() {
	vec2 p = welt.xz;
	if (pixel_je_meter > 0.0) p = (floor(p * pixel_je_meter) + 0.5) / pixel_je_meter;
	p *= dichte;
	float weich = length(fwidth(welt.xz)) * dichte;
	float t = TIME * tempo;
	// Zwei Netze gegeneinander: Wo sie sich treffen, entstehen die hellen Knoten.
	float a = netz(p, t, weich);
	float b = netz(p * 1.37 + vec2(3.1, 1.7), -t * 0.83, weich);
	float hell = 0.45 * (a + b) + 1.6 * a * b;
	hell = mix(hell, 0.25, smoothstep(0.25, 0.9, weich)); // Ferne: mittlere Helligkeit statt Flimmern
	ALBEDO = albedo.rgb * (1.0 + staerke * hell * lichtfarbe);
	ROUGHNESS = 0.9;
	SPECULAR = 0.2;
}
