// Rameaux et feuilles. FILTRE est défini par le fichier qui inclut celui-ci.
#include "foret.gdshaderinc"
#include "feuille.gdshaderinc"
uniform sampler2D tex_c : source_color, FILTRE, repeat_disable;
uniform sampler2D tex_n : FILTRE, repeat_disable; uniform sampler2D tex_i : filter_nearest, repeat_disable; // numéro de chaque feuille, sans compression
uniform vec3 spring = vec3(1.0); uniform vec3 summer = vec3(0.6, 0.72, 0.5); uniform vec3 fall_a = vec3(1.2, 0.8, 0.2); uniform vec3 fall_b = vec3(0.9, 0.4, 0.12); uniform vec3 trans = vec3(1.0, 1.25, 0.45);
uniform vec4 lod = vec4(18.0, 40.0, 80.0, 160.0); uniform float evergreen = 0.0; uniform float gloss = 0.55; uniform bool leaves3d = false; uniform float near_cut = 0.0; uniform float keep_dead = 0.0; uniform float waxy = 0.0; uniform float thin = 0.02; // de combien l'opacité doit monter à chaque niveau de texture pour garder la même surface de feuilles (mesuré par espèce)
varying vec3 v_w; varying vec2 v_cov; varying flat vec4 v_i; varying float v_shade; varying float v_id; varying vec2 v_mass; varying float v_card; varying flat float v_amount; varying flat float v_dry;
float left_at(float d) { return d < lod.x ? 1.0 : d < lod.y ? mix(1.0, 0.5, (d - lod.x) / (lod.y - lod.x)) : d < lod.z ? mix(0.5, 0.25, (d - lod.y) / (lod.z - lod.y)) : mix(0.25, 0.12, min(1.0, (d - lod.z) / (lod.w - lod.z))); }
void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz; float d = distance(root, g_cam); v_i = INSTANCE_CUSTOM; vec3 w = VERTEX; float s = 1.0;
	if (!leaves3d) { float f = left_at(d); s = pow(f, -0.44) * smoothstep(0.0, 0.10, f * 1.10 - UV2.y); if (near_cut > 0.0) s *= smoothstep(near_cut - 0.5, near_cut + 0.4, d); w += mat3(MODEL_MATRIX) * CUSTOM0.xyz * (s - 1.0); }
	else { s = smoothstep(near_cut + 0.4, near_cut - 0.5, d); }
	w += wind(w, root, COLOR.r, UV2.y, 0.4 + UV2.x); v_w = w; v_shade = COLOR.a; v_id = COLOR.g; v_card = UV2.y; if (s < 0.004) w = vec3(1e6);
	v_cov = cover(w, smoothstep(30.0, 40.0, distance(w, g_cam))); VERTEX = w;
	{ vec2 q = w.xz + w.y * vec2(0.62, -0.47); v_mass = vec2(textureLod(g_noise, q * 0.17, 0.0).g, textureLod(g_noise, q * 0.043 + v_i.xy, 0.0).r); }
	// en hiver, beaucoup de jeunes hêtres et de charmes gardent une partie de leurs feuilles sèches
	v_dry = keep_dead * smoothstep(0.35, 0.05, g_season.x) * smoothstep(0.40, 0.95, v_i.y); v_amount = max(mix(clamp(g_season.x * 1.25 - 0.25 * v_i.x, 0.0, 1.0), 1.0, evergreen), v_dry);
}
void fragment() {
	vec4 c = texture(tex_c, UV), n = texture(tex_n, UV); float id = leaves3d ? v_id : n.b, dist = distance(v_w, g_cam); float lv = textureQueryLod(tex_c, UV).x;
	float wood = leaves3d ? 0.0 : smoothstep(0.965, 0.985, id); float a = c.a * mix(1.0, 0.92 + thin * lv, clamp(lv, 0.0, 1.0)), gone = step(v_amount, id) * (1.0 - wood);
	float r = 0.5 + 0.5 * sin(id * 71.0 + v_i.x * 6.28), tilt = 0.5 + 0.5 * sin(id * 43.0 + v_i.y * 6.28); // un sinus et non un hachage : lu de loin, le numéro varie un peu d'un pixel à l'autre
	if (!leaves3d && lv < 1.2) { // de près : on mélange le résultat des quatre numéros voisins, jamais les numéros eux-mêmes
		vec2 sz = vec2(textureSize(tex_i, 0)), q = UV * sz - 0.5; ivec2 p = ivec2(floor(q)), m = ivec2(sz) - 1; vec2 f = q - vec2(p);
		vec4 k = vec4(texelFetch(tex_i, clamp(p, ivec2(0), m), 0).r, texelFetch(tex_i, clamp(p + ivec2(1, 0), ivec2(0), m), 0).r, texelFetch(tex_i, clamp(p + ivec2(0, 1), ivec2(0), m), 0).r, texelFetch(tex_i, clamp(p + ivec2(1, 1), ivec2(0), m), 0).r);
		vec4 w = vec4((1.0 - f.x) * (1.0 - f.y), f.x * (1.0 - f.y), (1.0 - f.x) * f.y, f.x * f.y), wo = step(vec4(0.98), k);
		wood = dot(w, wo); gone = dot(w, step(vec4(v_amount), k) * (1.0 - wo)); r = dot(w, 0.5 + 0.5 * sin(k * 71.0 + v_i.x * 6.28)); tilt = dot(w, 0.5 + 0.5 * sin(k * 43.0 + v_i.y * 6.28));
	}
	// de près, chaque feuille a son ton ; de loin elle ne fait plus que deux pixels, et le rameau entier prend une part de la variation : des étages plutôt qu'un grain
	if (!leaves3d) { float up = 0.62 * smoothstep(1.3, 3.0, lv); r = mix(r, mix(0.5, fract(v_card * 7.3 + v_i.x), 0.38), up); tilt = mix(tilt, mix(0.5, fract(v_card * 13.7 + v_i.y), 0.32), up); }
	// chute des feuilles une à une ; de loin, la carte s'éclaircit d'autant
	float farther = smoothstep(1.2, 2.6, lv); a *= mix(1.0 - gone, mix(0.66, 1.0, v_amount) * step(0.02, v_amount), leaves3d ? 0.0 : farther);
	ALPHA = a; ALPHA_SCISSOR_THRESHOLD = 0.5; ALPHA_ANTIALIASING_EDGE = 0.32; ALPHA_TEXTURE_COORDINATE = UV * vec2(textureSize(tex_c, 0));
	if (a < 0.5) discard; // la suite ne sert qu'aux pixels qui se verront
	float t = v_i.x;
	vec3 leaf = c.rgb; if (waxy > 0.0) leaf = mix(leaf, vec3(dot(leaf, vec3(0.3, 0.59, 0.11))) * vec3(0.92, 1.30, 0.50), 0.55) * 1.15; // houx : vert olive sombre, pas émeraude
	vec3 grn = mix(spring, summer, smoothstep(0.55, 1.0, g_season.x)) * mix(vec3(0.90, 0.94, 0.85), vec3(1.10, 1.05, 1.02), t);
	float lum = dot(leaf, vec3(0.3, 0.59, 0.11)); float fall = clamp(g_season.y * 1.7 - 0.7 * fract(t * 3.7 + r * 0.35 + v_shade * 0.2), 0.0, 1.0) * (1.0 - evergreen);
	vec3 col = mix(leaf * grn, lum * 1.9 * mix(fall_a, fall_b, clamp(r * 0.7 + t * 0.6 - 0.1, 0.0, 1.0)), fall); vec3 tr = trans; if (v_dry > 0.0) { col = lum * mix(vec3(1.95, 1.20, 0.74), vec3(1.10, 0.60, 0.35), r); tr = vec3(0.46, 0.28, 0.15); } col = mix(col, c.rgb, wood);
	// masses d'ombre et de lumière dans le houppier, et deux verts qui se mêlent : une cime n'est jamais d'un seul ton
	// tilt : chaque feuille a sa pente : l'une prend le ciel, sa voisine reste sombre
	float clump = v_mass.x, tone = v_mass.y; col *= mix(vec3(1.0), mix(vec3(0.86, 0.95, 0.94), vec3(1.14, 1.04, 0.84), smoothstep(0.32, 0.68, tone)), (1.0 - wood) * (1.0 - 0.6 * evergreen));
	vec3 nm = leaves3d ? vec3(n.rg * 2.0 - 1.0, 1.0) : vec3(n.rg * 2.0 - 1.0, 1.0); NORMAL_MAP = vec3(nm.xy * 0.5 + 0.5, 1.0); NORMAL_MAP_DEPTH = 0.9;
	float sno = 0.0; if (g_season.z > 0.01) { float fl = mix(texture(g_noise, v_w.xz * 4.1 + v_w.y * 1.3).r * 0.55 + texture(g_noise, v_w.zx * 17.0 + v_w.y * 5.0).g * 0.45, 0.5, smoothstep(6.0, 22.0, distance(v_w, g_cam))); sno = g_season.z * (v_dry > 0.0 ? 0.34 : 1.0) * smoothstep(v_dry > 0.0 ? 0.58 : 0.50, v_dry > 0.0 ? 0.78 : 0.68, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y * 0.30 + 0.40 + (fl - 0.5) * 1.3 + (r - 0.5) * 0.35); col = mix(col, vec3(0.80, 0.83, 0.88) * (0.78 + 0.40 * fl), sno * 0.93); }
	col = max(vec3(0.0), mix(vec3(dot(col, vec3(0.3, 0.59, 0.11))), col, 1.0 + 0.16 * (1.0 - wood) * (1.0 - sno))); ALBEDO = col * (0.80 + 0.40 * r); ROUGHNESS = mix(gloss, 0.8, wood); SPECULAR = mix(0.42, 0.58, waxy); float ao = (leaves3d ? 1.0 : mix(n.a, 1.0, 0.15)) * mix(0.42, 1.10, v_shade * v_shade) * mix(0.50, 1.18, smoothstep(0.34, 0.64, clump)) * mix(1.0, mix(0.40, 1.22, tilt), (1.0 - wood) * (1.0 - 0.5 * evergreen));
	vec3 pn = normalize(TANGENT * nm.x * 1.3 + BINORMAL * nm.y * 1.3 + NORMAL * nm.z); vec3 wn = normalize((INV_VIEW_MATRIX * vec4(pn, 0.0)).xyz + vec3(0.0, 0.15, 0.0)); vec3 amb = ambient(wn, v_cov.g) + ambient(-wn, v_cov.g) * tr * mix(0.95, 0.55, smoothstep(0.7, 1.0, g_season.x)) * (1.0 - wood) * (1.0 - sno); IRRADIANCE = vec4(amb * ao, 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * ao * 0.20, 1.0);
	if (waxy > 0.0) { // feuille vernie : elle reflète les trouées du houppier, chacune selon sa pente
		vec3 rw = normalize((INV_VIEW_MATRIX * vec4(reflect(-VIEW, pn), 0.0)).xyz); float gap = smoothstep(0.44, 0.66, textureLod(g_noise, rw.xz / (abs(rw.y) + 0.45) * 0.11 + v_w.xz * 0.02 + v_i.xy, 4.0).g) * smoothstep(-0.15, 0.45, rw.y);
		RADIANCE = vec4(ambient(rw, v_cov.g) * mix(ao, 1.0, 0.4) * mix(0.7 + 3.0 * gap, 0.20 + 0.25 * gap, smoothstep(4.0, 12.0, dist)) * (1.0 - 0.9 * sno) * (1.0 - wood), 1.0);
	}
	v_sun = sunlight(v_w, v_cov.r, dist); v_ao = mix(1.0, ao, 0.4); v_t = tr * (1.0 - wood) * (1.0 - sno); MIST(v_w, v_cov.g);
}

