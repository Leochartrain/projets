shader_type spatial;
render_mode cull_disabled, depth_draw_never, blend_mul, unshaded, shadows_disabled;
// Ombre sous une fourmi : trop petite pour la carte d'ombre, elle assombrit le sol déjà dessiné, décalée à l'opposé du soleil.
#include "foret.gdshaderinc"
varying flat float v_k; varying vec2 v_u;
void vertex() {
	vec3 w = MODEL_MATRIX[3].xyz; float d = distance(w, g_cam); vec2 cov = cover(w, 0.0); float sun = sunlight(w, cov.r, d); mat3 b = mat3(MODEL_MATRIX); vec3 s = normalize(vec3(dot(b[0], g_to_sun), dot(b[1], g_to_sun), dot(b[2], g_to_sun))); vec3 p = VERTEX; p.xz -= s.xz / max(s.y, 0.45) * 0.17 * sun; v_u = UV; v_k = (0.42 + 0.26 * sun) * (1.0 - mist(w, cov.g).a) * smoothstep(2.6, 1.6, d * abs(1.8 / PROJECTION_MATRIX[1][1]));
	POSITION = PROJECTION_MATRIX * (MODELVIEW_MATRIX * vec4(p, 1.0) + vec4(0.0, 0.0, 0.0012, 0.0));
}
void fragment() { float a = smoothstep(1.0, 0.05, length(v_u)); ALBEDO = vec3(1.0 - v_k * a); }
