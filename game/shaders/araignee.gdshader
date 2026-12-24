shader_type spatial;
render_mode cull_disabled;
// Araignée : les pattes avancent avec le chemin parcouru, elles ne glissent pas. INSTANCE_CUSTOM : pas, marche. UV2 : place sur l'abdomen (x de -1 à 1, z vers l'avant), ou sur la tête (x + 4).
#include "foret.gdshaderinc"
#include "feuille.gdshaderinc"
uniform int kind = 0; // 0 Metellina, 1 épeire diadème, 2 linyphie, 3 proie
varying vec3 v_w; varying vec2 v_cov; varying vec4 v_c; varying vec2 v_m; varying float v_up;
void vertex() {
	float a = (INSTANCE_CUSTOM.x + UV.x) * 6.2832; VERTEX.z += sin(a) * 0.20 * UV.y * INSTANCE_CUSTOM.y; VERTEX.y += max(0.0, cos(a)) * 0.10 * UV.y * (1.0 - UV.y) * 4.0 * INSTANCE_CUSTOM.y;
	v_c = COLOR; v_m = UV2; v_up = NORMAL.y; v_w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; v_cov = cover(v_w, smoothstep(30.0, 40.0, distance(v_w, g_cam)));
}
float blob(vec2 p, vec2 c, vec2 r) { vec2 q = (p - c) / r; return smoothstep(1.25, 0.7, length(q)); }
void fragment() {
	vec3 c = v_c.rgb; float grain = textureLod(g_noise, v_m * vec2(0.31, 0.27) + 0.37, 0.0).r, fine = textureLod(g_noise, v_m * vec2(1.9, 1.5), 0.0).r, x = abs(v_m.x), z = v_m.y, back = smoothstep(0.05, 0.40, v_up);
	if (kind == 1 && x < 2.0) { // épeire diadème : croix de points blancs, feuille sombre au bord ondulé
		float leaf = (0.62 + 0.10 * sin(z * 15.0)) * (0.55 + 0.45 * smoothstep(-1.0, 0.25, z)); c = mix(vec3(0.33, 0.165, 0.062), vec3(0.15, 0.068, 0.028), smoothstep(leaf - 0.06, leaf - 0.16, x) * smoothstep(0.55, 0.20, z)); c = mix(c, vec3(0.48, 0.33, 0.17), smoothstep(0.07, 0.02, abs(x - leaf)) * smoothstep(0.5, 0.2, z) * 0.7);
		float cross = max(max(blob(vec2(x, z), vec2(0.0, 0.62), vec2(0.045, 0.11)), blob(vec2(x, z), vec2(0.0, 0.36), vec2(0.060, 0.12))), max(blob(vec2(x, z), vec2(0.0, 0.09), vec2(0.045, 0.11)), blob(vec2(x, z), vec2(0.0, -0.14), vec2(0.032, 0.09)))); cross = max(cross, max(blob(vec2(x, z), vec2(0.17, 0.37), vec2(0.085, 0.055)), blob(vec2(x, z), vec2(0.33, 0.33), vec2(0.060, 0.050))));
		cross = max(cross, 0.75 * max(blob(vec2(x, z), vec2(0.20, -0.18), vec2(0.040, 0.050)), max(blob(vec2(x, z), vec2(0.17, -0.42), vec2(0.035, 0.045)), blob(vec2(x, z), vec2(0.12, -0.64), vec2(0.030, 0.040))))); c = mix(c * (0.75 + 0.5 * grain), vec3(0.78, 0.74, 0.62), cross); c = mix(vec3(0.085, 0.052, 0.030) + vec3(0.42, 0.34, 0.20) * blob(vec2(x, z), vec2(0.42, 0.0), vec2(0.10, 0.45)), c, back); c *= 0.80 + 0.4 * fine;
	} else if (kind == 2 && x < 2.0) { // linyphie : bande brune à dents sur le dos, flancs blancs réticulés, ventre sombre
		float tooth = abs(fract(z * 2.6) - 0.5) * 2.0, band = 0.20 + 0.20 * tooth; c = mix(vec3(0.62, 0.58, 0.48) * (0.70 + 0.6 * smoothstep(0.40, 0.60, fine)), vec3(0.105, 0.058, 0.034), smoothstep(band + 0.05, band - 0.03, x)); c = mix(vec3(0.075, 0.045, 0.028), c, smoothstep(-0.55, -0.15, v_up));
	} else if (kind == 0 && x < 2.0) { // Metellina : folium brun bordé de clair, très variable
		float leaf = 0.46 - 0.10 * z + 0.09 * sin(z * 13.0 + 0.6); c = vec3(0.47, 0.38, 0.22) * (0.70 + 0.6 * grain); float dark = smoothstep(leaf, leaf - 0.14, x) * smoothstep(0.95, 0.6, z) * (0.45 + 0.55 * smoothstep(0.05, 0.22, abs(x - 0.10))); c = mix(c, vec3(0.135, 0.085, 0.045), dark * 0.85); c = mix(vec3(0.085, 0.058, 0.036), c, max(smoothstep(-0.65, -0.35, v_up), smoothstep(0.25, 0.45, x))); c *= 0.8 + 0.4 * fine;
	} else if (kind < 3 && x > 2.0 && x < 6.0) { // tête : bande médiane sombre, bords ombrés
		x = abs(v_m.x - 4.0); c = mix(c, c * 0.34, smoothstep(0.20, 0.10, x - 0.10 * smoothstep(0.0, 0.8, z)) * smoothstep(0.2, 0.5, v_up)); c = mix(c, c * 0.5, smoothstep(0.65, 0.92, x)); }
	ALBEDO = c; ROUGHNESS = 0.55; SPECULAR = 0.40; vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); IRRADIANCE = vec4(ambient(wn, v_cov.g), 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * 0.4, 1.0);
	v_sun = sunlight(v_w, v_cov.r, distance(v_w, g_cam)); v_ao = 1.0; v_t = c * v_c.a * 1.4; MIST(v_w, v_cov.g); // pattes et abdomen laissent passer un peu de lumière
}
