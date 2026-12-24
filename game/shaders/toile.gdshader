shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled, world_vertex_coords;
// Fils de soie chargés de rosée. De près, chaque goutte est une petite lentille qui montre le paysage à l'envers ; de loin, le fil n'a plus que leur éclat moyen.
#include "foret.gdshaderinc"
uniform vec4 tie_a; uniform vec4 tie_b; uniform vec4 tie_c; uniform vec3 phases; uniform vec3 root; uniform vec3 face; uniform float size = 0.1; uniform float fade = 1.0; // attaches : place et balancement de la branche
varying vec3 v_w; varying vec2 v_cov; varying vec3 v_t; varying vec3 v_s; varying vec2 v_q; varying float v_half; varying float v_px; varying flat vec3 v_k; varying float v_sun; varying float v_lobe; varying flat float v_show;
void vertex() {
	vec3 w = VERTEX; float f = g_wind.z * (0.25 + 1.5 * smoothstep(0.42, 0.75, gust(root.xz))), t = g_wind.w;
	w += wind(tie_a.xyz, root, tie_a.w, phases.x, tie_a.w * 1.2) * COLOR.r + wind(tie_b.xyz, root, tie_b.w, phases.y, tie_b.w * 1.2) * COLOR.g + wind(tie_c.xyz, root, tie_c.w, phases.z, tie_c.w * 1.2) * COLOR.b;
	w += face * (COLOR.a * size * f * (0.10 + 0.13 * sin(t * 2.3 + root.x * 3.0) + 0.05 * sin(t * 6.1 + root.z * 5.0))); // la toile se gonfle comme une voile
	float d = distance(w, g_cam); vec3 to = (g_cam - w) / d; v_t = normalize(NORMAL); v_s = normalize(cross(v_t, to)); v_px = 2.0 * d / abs(PROJECTION_MATRIX[1][1] * VIEWPORT_SIZE.y);
	// spires trop serrées pour l'écran : une sur deux, puis une sur quatre, un peu plus marquées ; on distingue toujours des cercles
	float turn = CUSTOM0.z / v_px, k1 = smoothstep(2.0, 3.4, turn), k2 = smoothstep(1.0, 1.7, turn); v_show = CUSTOM0.z == 0.0 ? 1.0 : (CUSTOM0.y > 0.75 ? k1 : CUSTOM0.y > 0.25 ? k2 : 1.0) * mix(1.0, 4.0 / (1.0 + k2 + 2.0 * k1), 0.45);
	v_k = vec3(UV2 * 0.001, CUSTOM0.x); v_half = v_show > 0.002 ? max(v_k.x * 1.4, v_px * 0.75) : 0.0; v_q = vec2(UV.y, UV.x * v_half); w += v_s * v_q.y; v_w = w; v_cov = cover(w, smoothstep(30.0, 40.0, d)); VERTEX = w; NORMAL = to;
}
void fragment() {
	float r0 = v_k.x, sp = v_k.y, dist = distance(v_w, g_cam); vec3 to = (g_cam - v_w) / dist;
	float q = v_q.x / sp, cell = floor(q), h = hash1(cell * 0.73 + v_k.z * 317.0), h2 = fract(h * 61.7), r = r0 * (0.50 + 0.85 * h);
	vec2 o = vec2((q - cell - 0.5 - (h2 - 0.5) * 0.4) * sp, v_q.y) / r; float l = length(o), near = smoothstep(0.55, 1.4, r0 / v_px), disc = clamp((1.0 - l) * r / v_px + 0.5, 0.0, 1.0), mean = min(1.0, 2.9 * r0 * r0 / (sp * 2.0 * v_half));
	ALPHA = clamp((mix(mean, disc, near) + 0.000003 / v_half) * v_show, 0.0, 1.0) * fade;
	vec3 nn = (v_t * o.x + v_s * o.y) * min(1.0, 1.0 / max(l, 0.001)), dir = normalize(-to - nn * 1.25 * near); // paysage renversé
	vec4 veil = mist(g_cam + dir * 45.0, v_cov.g); // la brume lumineuse du fond se voit aussi dans la goutte
	vec3 env = mix(ambient(dir, v_cov.g) * 0.70 + g_sky * smoothstep(0.15, 0.8, dir.y) * v_cov.g * 1.8, veil.rgb, veil.a) * mix(1.0, 1.15 - 0.70 * pow(min(l, 1.0), 4.0), near); // bord sombre : il réfracte le sol et les troncs
	ALBEDO = vec3(1.0); ROUGHNESS = 1.0; SPECULAR = 0.0; IRRADIANCE = vec4(env, 1.0); RADIANCE = vec4(0.0, 0.0, 0.0, 1.0);
	// une bille d'eau renvoie presque toute la lumière vers l'avant : quatre fois l'éclat d'une feuille blanche face au soleil, presque rien au-delà de 80 degrés
	float dev = acos(clamp(dot(-to, g_to_sun), -1.0, 1.0)) * 57.3, lobe = 4.0 * exp(-pow(dev / 27.0, 1.3)) + 0.04, wink = mix(0.80, 0.35 + 3.2 * pow(fract(h * 91.7 + dot(to, vec3(37.0, 23.0, 41.0)) * 1.6), 6.0), smoothstep(0.8, 2.2, sp / v_px));
	// de loin, seules quelques grosses gouttes étincellent, et ce ne sont pas les mêmes à chaque pas
	float gem = v_q.x / 0.011, gh = hash1(floor(gem) * 1.37 + v_k.z * 211.0); wink += 9.0 * step(0.90, fract(gh * 13.1 + dot(to, vec3(9.0, 7.0, 11.0)))) * (1.0 - near) * smoothstep(0.6, 0.35, abs(fract(gem) - 0.5) * 0.011 / v_px);
	vec3 v = (-to - g_to_sun) / 1.25; vec2 g0 = vec2(dot(v, v_t), dot(v, v_s)); float glint = 7.0 * exp(-dot(o - g0, o - g0) * 14.0);
	v_lobe = lobe * mix(wink, 0.05 + 1.9 * glint, near); v_sun = sunlight(v_w, v_cov.r, dist); MIST(v_w, v_cov.g);
}
void light() { SPECULAR_LIGHT += LIGHT_COLOR / PI * (ATTENUATION * v_sun * v_lobe); }
