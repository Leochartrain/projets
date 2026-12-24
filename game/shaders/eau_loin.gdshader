shader_type spatial;
render_mode cull_disabled, shadows_disabled;
// Ruisseau à plus de 34 m : vu en rasant, ce n'est plus qu'un reflet. Relire l'écran pour ce filet d'eau coûterait une demi-milliseconde.
#include "foret.gdshaderinc"
varying vec3 v_w; varying vec2 v_cov; varying float v_fast;
void vertex() { v_w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; v_cov = cover(v_w + vec3(0.0, 0.6, 0.0), smoothstep(30.0, 40.0, distance(v_w, g_cam))); v_fast = COLOR.r; }
void fragment() {
	float gg = v_cov.g, s = sunlight(v_w, v_cov.r, distance(v_w, g_cam)); vec2 r = (vec2(texture(g_noise, UV * vec2(0.62, 0.30)).g, texture(g_noise, UV * vec2(0.30, 0.62) + 0.37).g) - 0.5) * (0.10 + 0.16 * v_fast); vec3 n = normalize(vec3(r.x, 1.0, r.y)), view = normalize(g_cam - v_w), sky = ambient(vec3(0.0, 1.0, 0.0), gg);
	float fr = 0.02 + 0.98 * pow(1.0 - max(dot(n, view), 0.0), 5.0); vec3 rd = reflect(-view, n); rd.y = max(rd.y, 0.06); rd = normalize(rd); vec2 hit = v_w.xz + rd.xz * (20.0 / max(rd.y, 0.16)); float hole = smoothstep(0.50, 0.92, textureLod(g_flecks, hit / 30.0, 2.0).r);
	vec3 refl = g_canopy * mix(0.40, 1.10, smoothstep(0.10, 0.8, rd.y)) * (0.45 + 1.1 * textureLod(g_noise, hit / 23.0, 2.0).g) + g_sky * hole * mix(0.12, 0.80, smoothstep(0.0, 0.3, gg)); float m = max(dot(rd, g_to_sun), 0.0); refl += g_sun * s * (pow(m, 700.0) * 45.0 + pow(m, 60.0) * 0.5);
	float ice = g_season.z * smoothstep(0.52, 0.60, texture(g_noise, v_w.xz * 0.21).r + (1.0 - v_fast) * 0.12); vec3 col = mix(vec3(0.030, 0.024, 0.013) * (sky + g_sun * s * 0.3), refl, fr); col = mix(col, vec3(0.62, 0.68, 0.74) * (sky + g_sun * s * 0.3), ice * 0.8);
	vec4 mi = mist(v_w, gg); EMISSION = mix(col, mi.rgb, mi.a); ALBEDO = vec3(0.0); SPECULAR = 0.0; ROUGHNESS = 1.0; IRRADIANCE = vec4(0.0, 0.0, 0.0, 1.0); RADIANCE = vec4(0.0, 0.0, 0.0, 1.0);
}
void light() { }
