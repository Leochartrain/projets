// Commun à tous les matériaux : lumière filtrée par le couvert, vent, brume, saison.
global uniform highp sampler3D g_light : filter_linear, repeat_disable;   // racine de la part de soleil (r) et de ciel (g)
global uniform sampler2D g_flecks : filter_linear_mipmap, repeat_enable;  // taches de soleil, valeurs uniformes
global uniform sampler2D g_noise : filter_linear_mipmap, repeat_enable;
global uniform highp sampler2D g_height : filter_linear, repeat_disable;  // relief au pas de 25 cm
global uniform sampler2D g_map_a : filter_linear_mipmap, repeat_disable;  // sentier, boue, mousse, ombre des souches
global uniform sampler2D g_map_b : filter_linear_mipmap, repeat_disable;  // chêne, eau, terre nue, lit du ruisseau
global uniform sampler2D g_map_c : filter_linear_mipmap, repeat_disable;  // jacinthes, verdure basse, ronces et fougères
global uniform vec3 g_to_sun; global uniform vec3 g_sun_x; global uniform vec3 g_sun_y;
global uniform vec3 g_sun; global uniform vec3 g_sky; global uniform vec3 g_canopy; global uniform vec3 g_floor;
global uniform vec3 g_cam; global uniform float g_zoom; /* racine du grossissement : les niveaux de détail se rapprochent d'autant */
global uniform vec4 g_wind;    // direction xz, force, temps
global uniform vec4 g_season;  // feuillage déployé, automne, neige, humidité
global uniform vec4 g_fog;     // teinte à l'ombre, densité

const vec3 GRID_O = vec3(-215.0, -8.0, -235.0); const vec3 GRID_S = vec3(512.0, 80.0, 512.0);
const float SHADOW_REACH = 44.0;
float loin(float d) { return smoothstep(27.0, 36.0, d); } // passage des ombres dynamiques à la grille de lumière

vec2 site_uv(vec2 xz) { return (xz + vec2(215.0, 235.0)) / 512.0; }
float ground(vec2 xz) { return textureLod(g_height, (xz + vec2(215.0, 235.0)) / 512.0 + 0.5 / 2048.0, 0.0).r; }
vec3 ground_normal(vec2 xz, float e) { return normalize(vec3(ground(xz - vec2(e, 0.0)) - ground(xz + vec2(e, 0.0)), 2.0 * e, ground(xz - vec2(0.0, e)) - ground(xz + vec2(0.0, e)))); }

// Part de soleil et de ciel au point w. far : 0 dans la zone des ombres dynamiques, 1 au-delà.
vec2 cover(vec3 w, float far) {
	vec2 a = textureLod(g_light, (w - GRID_O) / GRID_S, 0.0).rg; a *= a;
	vec3 p = w + g_to_sun * SHADOW_REACH; float t = 1.0;
	if (p.y < 71.0) { t = textureLod(g_light, (p - GRID_O) / GRID_S, 0.0).r; t *= t; }
	return vec2(mix(t, a.r, far), a.g);
}
// Taches de soleil : la part t de la surface est éclairée, le motif dérive avec le vent dans les cimes.
float flecks(vec3 w, float t, float lod) {
	t = clamp(t, 0.0, 1.0);
	vec2 uv = vec2(dot(w, g_sun_x), dot(w, g_sun_y)); float k = g_wind.w;
	uv += vec2(sin(k * 0.9 + uv.y * 0.35), cos(k * 0.7 + uv.x * 0.3)) * 0.10 * g_wind.z;
	// Le soleil n'est pas un point : une trouée à 40 m de haut donne un bord flou sur un demi-mètre, et une petite trouée n'éclaire jamais à plein.
	float n = textureLod(g_flecks, uv / 10.0, lod).r; const float S = 0.27; float f = smoothstep(1.0 - t - S, 1.0 - t + S, n) * smoothstep(0.0, 0.10, t);
	return mix(f, 1.0, smoothstep(0.90, 1.0, t));
}
float sunlight(vec3 w, float t, float dist) { return mix(flecks(w, t, 0.0), t, smoothstep(45.0, 110.0, dist)); }

// Lumière d'ambiance : ciel par les trouées, vert transmis par les cimes, rebond du sol.
vec3 ambient(vec3 n, float sky) {
	sky = clamp(sky, 0.0, 1.0);
	float up = n.y * 0.5 + 0.5;
	return g_sky * sky * (0.34 + 0.98 * up * up) + g_canopy * (0.20 + 0.80 * sqrt(sky)) * (0.35 + 0.65 * up) + g_floor * (1.0 - up) * (0.12 + sky) * 0.9;
}
// Brume : plus claire vers le soleil et dans les trouées.
vec4 mist(vec3 w, float sky) {
	sky = clamp(sky, 0.0, 1.0);
	vec3 d = w - g_cam; float l = length(d); d /= l; float m = max(dot(d, g_to_sun), 0.0);
	float low = exp(-max(0.0, w.y - 1.5) * 0.16); float a = 1.0 - exp(-l * g_fog.a * (0.55 + 1.7 * low));
	return vec4(g_fog.rgb * (0.55 + 0.9 * sqrt(sky)) + g_sun * (0.012 + 0.10 * pow(m, 5.0)) * (0.35 + sky), a);
}

// Vent. sway : hauteur relative au carré, phase propre à la branche, flutter : bout de feuille.
float gust(vec2 xz) { return textureLod(g_noise, (xz - g_wind.xy * g_wind.w * 6.5) / 110.0, 0.0).r; }
vec3 wind(vec3 w, vec3 root, float sway, float phase, float flutter) {
	float g = gust(root.xz), f = g_wind.z * (0.25 + 1.5 * smoothstep(0.42, 0.75, g)), t = g_wind.w, h = root.x * 0.13 + root.z * 0.17; vec3 dir = vec3(g_wind.x, 0.0, g_wind.y);
	float slow = 0.55 + 0.45 * sin(t * 1.25 + h) + 0.2 * sin(t * 2.3 + h * 1.7 + phase * 2.0);
	vec3 o = dir * (sway * 0.62 * f * slow) + vec3(-dir.z, 0.0, dir.x) * (sway * 0.16 * f * sin(t * 1.7 + h * 2.0));
	float b = f * flutter; o += vec3(sin(t * 3.1 + phase * 40.0 + w.y), sin(t * 3.7 + phase * 53.0 + w.x * 1.3) * 0.8, cos(t * 2.9 + phase * 31.0 + w.z)) * (0.035 * b);
	o += vec3(sin(t * 9.0 + w.x * 9.0 + phase * 91.0), cos(t * 11.0 + w.z * 8.0 + phase * 71.0), sin(t * 8.0 + w.y * 9.0)) * (0.009 * b * smoothstep(0.3, 1.0, f));
	return o;
}
#define MIST(w, sky) vec4 mi = mist(w, sky); ALBEDO *= 1.0 - mi.a; SPECULAR *= 1.0 - mi.a; RADIANCE.rgb *= 1.0 - mi.a; EMISSION = mi.rgb * mi.a
float hash1(float n) { return fract(sin(n * 91.345) * 47453.5453); }
