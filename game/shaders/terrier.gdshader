shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Gueule du terrier : terre fraîche, puis le noir.
#include "foret.gdshaderinc"
#include "lumiere.gdshaderinc"
uniform sampler2DArray sol_c : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2DArray sol_n : filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 v_w; varying vec2 v_cov; varying float v_d;
void vertex() { v_w = VERTEX; v_d = COLOR.r; v_cov = cover(v_w + vec3(0.0, 0.7, 0.0), smoothstep(30.0, 40.0, distance(v_w, g_cam))); }
void fragment() {
	vec4 c = texture(sol_c, vec3(UV, 2.0)), n = texture(sol_n, vec3(UV, 2.0)); NORMAL_MAP = vec3(n.rg, 1.0); vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float dist = distance(v_w, g_cam);
	ALBEDO = c.rgb * vec3(1.10, 0.98, 0.84) * v_d; ROUGHNESS = 0.95; SPECULAR = 0.15 * v_d; v_sun_f = sunlight(v_w, v_cov.r, dist) * v_d; IRRADIANCE = vec4(ambient(wn, v_cov.g) * v_d * v_d * (0.5 + 0.5 * n.a), 1.0); RADIANCE = vec4(0.0, 0.0, 0.0, 1.0); MIST(v_w, v_cov.g);
}
