shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Bois mort, souches, pierres numérisés.
#include "foret.gdshaderinc"
#include "lumiere.gdshaderinc"
uniform sampler2D tex_c : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D tex_n : filter_linear_mipmap_anisotropic, repeat_enable; uniform vec3 tint = vec3(1.0); uniform float mossy = 0.5; uniform float base_rough = 0.82; uniform float hollows = 0.9; uniform sampler2D moss_c : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 v_w; varying vec2 v_cov; varying flat vec4 v_i;
void vertex() { v_w = VERTEX; v_i = INSTANCE_CUSTOM; v_cov = cover(v_w + vec3(0.0, 0.5, 0.0), loin(distance(v_w, g_cam))); }
void fragment() {
	vec4 c = texture(tex_c, UV), n = texture(tex_n, UV); float dist = distance(v_w, g_cam), q = texture(g_noise, v_w.xz * 0.6 + v_w.y * 0.3).g; NORMAL_MAP = vec3(n.rg, 1.0); vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); vec3 alb = c.rgb * tint * (0.8 + 0.4 * v_i.x); float rough = base_rough; // tex_c.a : creux de l'objet
	float m = smoothstep(0.45, 0.8, wn.y * 0.7 + q * 0.9 - 0.45 + mossy * 0.5) * mossy; if (m > 0.01) { vec3 mc = texture(moss_c, v_w.xz * 2.2 + v_w.y).rgb; mc = mix(mc, vec3(dot(mc, vec3(0.3, 0.6, 0.1))), 0.38) * vec3(0.92, 0.88, 0.60) * (0.6 + 0.7 * q); alb = mix(alb, mc, m); rough = mix(rough, 0.95, m); }
	float g = v_w.y - ground(v_w.xz); alb = mix(alb, vec3(0.085, 0.064, 0.042), smoothstep(0.07, -0.01, g + (q - 0.5) * 0.08) * 0.65); float wet = clamp(g_season.w + texture(g_map_b, site_uv(v_w.xz)).a * smoothstep(0.35, 0.05, g), 0.0, 1.0); alb *= mix(1.0, 0.62, wet); rough *= mix(1.0, 0.6, wet);
	float sno = g_season.z * smoothstep(0.35, 0.7, wn.y + (q - 0.5) * 0.4) * smoothstep(0.02, 0.10, v_cov.g + (q - 0.5) * 0.1); alb = mix(alb, vec3(0.80, 0.83, 0.88), sno); rough = mix(rough, 0.7, sno);
	ALBEDO = alb; ROUGHNESS = clamp(rough, 0.2, 1.0); SPECULAR = 0.35; float ao = mix(1.0, c.a, hollows) * mix(0.5, 1.0, smoothstep(-0.03, 0.22, g)); v_sun_f = sunlight(v_w, v_cov.r, dist); IRRADIANCE = vec4(ambient(wn, v_cov.g) * ao, 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * ao, 1.0); MIST(v_w, v_cov.g);
}
