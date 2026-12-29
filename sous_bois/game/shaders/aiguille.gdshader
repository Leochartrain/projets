shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Aiguilles et débris du dôme. UV.x : bosse du sol dessous ; UV.y : demi-largeur signée. Plus fine qu'un pixel, une aiguille se verrait en pointillés :
// elle s'élargit donc à un pixel, et l'on en dessine moins dans la même proportion. COLOR.a : son rang.
#include "foret.gdshaderinc"
#include "lumiere.gdshaderinc"
varying vec3 v_w; varying vec2 v_cov; varying vec3 v_c;
void vertex() {
	vec3 c = VERTEX - TANGENT * UV.y; float d = distance(c, g_cam), px = 2.0 * d / abs(PROJECTION_MATRIX[1][1] * VIEWPORT_SIZE.y), half = abs(UV.y), wide = max(half, 0.50 * px), keep = min(1.0, half / wide * 1.25);
	VERTEX = COLOR.a > keep ? c : c + TANGENT * (sign(UV.y) * wide); VERTEX.y += UV.x * smoothstep(8.0, 5.0, d); v_w = VERTEX; v_c = COLOR.rgb; v_cov = cover(v_w + vec3(0.0, 0.3, 0.0), loin(d));
}
void fragment() {
	vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float dist = distance(v_w, g_cam), q = texture(g_noise, v_w.xz * 9.0 + v_w.y * 6.0).g; vec3 alb = v_c * (0.65 + 0.7 * q) * mix(1.0, 0.66, g_season.w * 0.7); float sno = g_season.z * smoothstep(0.1, 0.6, wn.y + (q - 0.5) * 0.6); alb = mix(alb, vec3(0.80, 0.83, 0.88), sno);
	ALBEDO = alb; ROUGHNESS = 0.55; SPECULAR = 0.30; v_sun_f = sunlight(v_w, v_cov.r, dist); IRRADIANCE = vec4(ambient(wn, v_cov.g) * 0.85, 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * 0.6, 1.0); MIST(v_w, v_cov.g);
}
