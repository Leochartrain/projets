shader_type spatial;
render_mode cull_disabled, depth_draw_opaque;
#include "foret.gdshaderinc"
uniform sampler2D tex_c : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D tex_n : filter_linear_mipmap_anisotropic, repeat_disable;
uniform vec3 spring = vec3(1.0); uniform vec3 summer = vec3(0.6, 0.72, 0.5); uniform vec3 fall_a = vec3(1.2, 0.8, 0.2); uniform vec3 fall_b = vec3(0.9, 0.4, 0.12); uniform vec3 trans = vec3(1.0, 1.25, 0.45);
uniform vec4 lod = vec4(18.0, 40.0, 80.0, 160.0); uniform float evergreen = 0.0; uniform float gloss = 0.55; uniform bool leaves3d = false; uniform float near_cut = 0.0; uniform float keep_dead = 0.0;
varying float v_sun; varying float v_ao; varying vec3 v_t; varying vec3 v_w; varying vec2 v_cov; varying flat vec4 v_i; varying float v_shade; varying float v_id; varying flat float v_amount;
float left_at(float d) { return d < lod.x ? 1.0 : d < lod.y ? mix(1.0, 0.5, (d - lod.x) / (lod.y - lod.x)) : d < lod.z ? mix(0.5, 0.25, (d - lod.y) / (lod.z - lod.y)) : mix(0.25, 0.12, min(1.0, (d - lod.z) / (lod.w - lod.z))); }
void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz; float d = distance(root, g_cam); v_i = INSTANCE_CUSTOM; vec3 p = VERTEX; float s = 1.0;
	if (!leaves3d) { float f = left_at(d); s = pow(f, -0.44) * smoothstep(0.0, 0.10, f * 1.10 - UV2.y); if (near_cut > 0.0) s *= smoothstep(near_cut - 0.5, near_cut + 0.4, d); p += CUSTOM0.xyz * (s - 1.0); }
	else { s = smoothstep(near_cut + 0.4, near_cut - 0.5, d); }
	vec3 w = (MODEL_MATRIX * vec4(p, 1.0)).xyz; w += wind(w, root, COLOR.r, UV2.y, 0.4 + UV2.x); v_w = w; v_shade = COLOR.a; v_id = COLOR.g; if (s < 0.004) w = vec3(1e6);
	v_cov = cover(w, smoothstep(30.0, 40.0, distance(w, g_cam))); VERTEX = (inverse(MODEL_MATRIX) * vec4(w, 1.0)).xyz;
	v_amount = mix(clamp(g_season.x * 1.25 - 0.25 * v_i.x, 0.0, 1.0), 1.0, evergreen);
}
void fragment() {
	vec4 c = texture(tex_c, UV), n = texture(tex_n, UV); float id = leaves3d ? v_id : n.b, dist = distance(v_w, g_cam); float lv = textureQueryLod(tex_c, UV).x;
	float wood = leaves3d ? 0.0 : smoothstep(0.965, 0.985, id); float a = c.a * (1.0 + max(0.0, lv) * 0.28);
	// chute des feuilles une à une ; de loin, la carte s'éclaircit d'autant
	float gone = step(v_amount, id) * (1.0 - wood); float farther = smoothstep(1.2, 2.6, lv); a *= mix(1.0 - gone, mix(0.62, 1.0, v_amount) * step(0.02, v_amount), leaves3d ? 0.0 : farther);
	ALPHA = a; ALPHA_SCISSOR_THRESHOLD = 0.5;
	float r = hash1(id * 7.0 + v_i.x), t = v_i.x; vec3 leaf = c.rgb;
	vec3 grn = mix(spring, summer, smoothstep(0.55, 1.0, g_season.x)) * mix(vec3(0.90, 0.94, 0.85), vec3(1.10, 1.05, 1.02), t);
	float lum = dot(leaf, vec3(0.3, 0.59, 0.11)); float fall = clamp(g_season.y * 1.7 - 0.7 * fract(t * 3.7 + r * 0.35 + v_shade * 0.2), 0.0, 1.0) * (1.0 - evergreen);
	vec3 col = mix(leaf * grn, lum * 1.9 * mix(fall_a, fall_b, clamp(r * 0.7 + t * 0.6 - 0.1, 0.0, 1.0)), fall); col = mix(col, c.rgb, wood);
	vec3 nm = leaves3d ? vec3(n.rg * 2.0 - 1.0, 1.0) : vec3(n.rg * 2.0 - 1.0, 1.0); NORMAL_MAP = vec3(nm.xy * 0.5 + 0.5, 1.0); NORMAL_MAP_DEPTH = 0.9;
	float sno = g_season.z * smoothstep(0.45, 0.8, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y * 0.5 + 0.5 + (r - 0.5) * 0.5); col = mix(col, vec3(0.8, 0.83, 0.88), sno * 0.9);
	ALBEDO = col * (0.88 + 0.24 * r); ROUGHNESS = mix(gloss, 0.8, wood); SPECULAR = 0.42; float ao = (leaves3d ? 1.0 : mix(n.a, 1.0, 0.15)) * mix(0.55, 1.0, v_shade);
	vec3 wn = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz; wn = normalize(wn + vec3(0.0, 0.35, 0.0)); vec3 amb = ambient(wn, v_cov.g) + ambient(-wn, v_cov.g) * trans * 0.45 * (1.0 - wood); IRRADIANCE = vec4(amb * ao, 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * ao * 0.8, 1.0);
	v_sun = v_cov.r; v_ao = mix(1.0, ao, 0.4); v_t = trans * (1.0 - wood) * (1.0 - sno); FOG = mist(v_w, v_cov.g);
}

void light() {
	float s = ATTENUATION * v_sun * v_ao, k = dot(NORMAL, LIGHT);
	if (s > 0.0) {
		float front = clamp(k * 0.85 + 0.15, 0.0, 1.0), back = clamp(-k * 0.75 + 0.25, 0.0, 1.0); float through = 0.55 + 0.9 * pow(max(dot(-LIGHT, VIEW), 0.0), 3.0);
		DIFFUSE_LIGHT += LIGHT_COLOR / PI * s * (vec3(front * 0.85) + v_t * (back * through * 1.15));
		vec3 h = normalize(LIGHT + VIEW); float ndh = abs(dot(NORMAL, h)), r = ROUGHNESS, a2 = r * r * r * r, d = ndh * ndh * (a2 - 1.0) + 1.0; SPECULAR_LIGHT += LIGHT_COLOR * (0.045 * a2 / (d * d) * max(k, 0.0) * s / PI);
	}
}
