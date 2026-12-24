shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Nid : brins d'herbe tressés, mousse, feuilles mortes, terre ; couleur portée par les sommets, ombre propre dans l'alpha. UV.x : bosse du sol sous l'objet, relevée près de l'œil comme dans sol.gdshader.
#include "foret.gdshaderinc"
#include "lumiere.gdshaderinc"
varying vec3 v_w; varying vec2 v_cov; varying vec4 v_c;
void vertex() { VERTEX.y += UV.x * smoothstep(8.0, 5.0, distance(VERTEX, g_cam)); v_w = VERTEX; v_c = COLOR; v_cov = cover(v_w + vec3(0.0, 0.1, 0.0), smoothstep(30.0, 40.0, distance(v_w, g_cam))); }
void fragment() {
	vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float dist = distance(v_w, g_cam), q = texture(g_noise, v_w.xz * 9.0 + v_w.y * 6.0).g; vec3 alb = v_c.rgb * v_c.rgb * (0.65 + 0.7 * q); float ao = v_c.a;
	float sno = g_season.z * smoothstep(0.25, 0.7, wn.y + (q - 0.5) * 0.6) * smoothstep(0.35, 0.8, ao + 0.35); alb = mix(alb * mix(1.0, 0.7, g_season.w), vec3(0.80, 0.83, 0.88), sno); ao = mix(ao, 1.0, sno * 0.6);
	ALBEDO = alb; ROUGHNESS = 0.85; SPECULAR = 0.25; v_sun_f = sunlight(v_w, v_cov.r, dist); IRRADIANCE = vec4(ambient(wn, v_cov.g) * ao, 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * ao, 1.0); MIST(v_w, v_cov.g);
}
