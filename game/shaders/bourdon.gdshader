shader_type spatial;
render_mode cull_disabled;
// Bourdon terrestre : corps rond couvert de poils, bandes jaunes, bout blanc.
#include "foret.gdshaderinc"
#include "feuille.gdshaderinc"
varying vec3 v_w; varying vec2 v_cov; varying vec4 v_c;
void vertex() { v_c = COLOR; v_w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; v_cov = cover(v_w, smoothstep(30.0, 40.0, distance(v_w, g_cam))); }
void fragment() {
	ALBEDO = v_c.rgb; ROUGHNESS = mix(0.35, 0.8, v_c.a); SPECULAR = 0.4; vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); IRRADIANCE = vec4(ambient(wn, v_cov.g) * mix(0.8, 1.15, v_c.a), 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * 0.5, 1.0);
	v_sun = sunlight(v_w, v_cov.r, distance(v_w, g_cam)); v_ao = 1.0; v_t = vec3(0.35 * v_c.a); MIST(v_w, v_cov.g);
}
