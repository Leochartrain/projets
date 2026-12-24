shader_type spatial;
render_mode cull_disabled, depth_draw_opaque;
// Plantes numérisées : même lumière que les feuilles.
#include "foret.gdshaderinc"
#include "feuille.gdshaderinc"
uniform sampler2D tex_c : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D tex_n : filter_linear_mipmap_anisotropic, repeat_enable; uniform vec3 tint = vec3(1.0); uniform float thin = 0.8; uniform float last = 30.0; uniform float dry = 0.0; uniform float presence = 1.0;
varying vec3 v_w; varying vec2 v_cov; varying flat vec4 v_i; varying float v_h;
void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz; v_i = INSTANCE_CUSTOM; float d = distance(root, g_cam), s = smoothstep(last, last * 0.8, d) * smoothstep(0.0, 0.1, presence - v_i.y * 0.95); vec3 w = (MODEL_MATRIX * vec4(VERTEX * s, 1.0)).xyz; v_h = max(0.0, w.y - root.y); float f = g_wind.z * (0.35 + 1.4 * smoothstep(0.42, 0.75, gust(root.xz))), t = g_wind.w;
	w.xz += g_wind.xy * v_h * v_h * f * (0.9 + 0.9 * sin(t * 2.4 + root.x * 1.3)) * 0.6 + vec2(sin(t * 4.1 + w.x * 9.0), cos(t * 3.7 + w.z * 9.0)) * v_h * f * 0.03; v_w = w; v_cov = cover(w + vec3(0.0, 0.25, 0.0), smoothstep(30.0, 40.0, d)); VERTEX = s < 0.01 ? vec3(1e6) : (inverse(MODEL_MATRIX) * vec4(w, 1.0)).xyz;
}
void fragment() {
	vec4 c = texture(tex_c, UV), n = texture(tex_n, UV); ALPHA = c.a; ALPHA_SCISSOR_THRESHOLD = 0.5; float dist = distance(v_w, g_cam); vec3 alb = c.rgb * tint * (0.8 + 0.4 * v_i.x); float lum = dot(alb, vec3(0.3, 0.59, 0.11)); alb = mix(alb, lum * vec3(1.7, 1.0, 0.45), dry); NORMAL_MAP = vec3(n.rg, 1.0); vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	float sno = g_season.z * smoothstep(0.3, 0.8, wn.y) * 0.8; alb = mix(alb, vec3(0.8, 0.83, 0.88), sno); ALBEDO = alb; ROUGHNESS = clamp(n.b, 0.3, 1.0); SPECULAR = 0.3; float ao = mix(1.0, n.a, 0.7) * mix(0.4, 1.0, smoothstep(0.0, 0.14, v_h)); vec3 up = normalize(wn + vec3(0.0, 0.5, 0.0));
	IRRADIANCE = vec4((ambient(up, v_cov.g) + ambient(-up, v_cov.g) * vec3(0.9, 1.15, 0.4) * thin * 0.5) * ao, 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * ao * 0.35, 1.0); v_sun = sunlight(v_w, v_cov.r, dist); v_ao = mix(1.0, ao, 0.6); v_t = vec3(1.05, 1.25, 0.45) * thin; MIST(v_w, v_cov.g);
}
