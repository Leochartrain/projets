shader_type spatial;
render_mode world_vertex_coords, cull_disabled, depth_draw_never, blend_mul, unshaded, shadows_disabled;
// Empreintes : un creux dans la neige ou dans la boue. Le résultat multiplie la couleur du sol déjà dessinée :
// la trace garde donc toujours la teinte de ce qui l'entoure.
#include "foret.gdshaderinc"
uniform sampler2D shape : filter_linear_mipmap_anisotropic, repeat_disable;   // r : creux, g : bourrelet
varying vec3 v_w; varying vec2 v_cov; varying vec3 v_x; varying vec3 v_z; varying vec3 v_n; varying flat vec4 v_i; varying float v_far;
void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz; float d = distance(o, g_cam), reach = INSTANCE_CUSTOM.y; v_far = smoothstep(reach, reach * 0.7, d); vec3 w = VERTEX; w.y = ground(w.xz) + 0.007 + d * 0.0012; if (d > reach) w = vec3(1e6);
	v_w = w; v_i = INSTANCE_CUSTOM; v_x = normalize(MODEL_MATRIX[0].xyz); v_z = normalize(MODEL_MATRIX[2].xyz); v_n = ground_normal(w.xz, 0.25); v_cov = cover(w, smoothstep(30.0, 40.0, d)); VERTEX = w; NORMAL = v_n;
}
float deep(vec2 uv) { vec2 h = texture(shape, uv).rg; return h.g * 0.30 - h.r; }
void fragment() {
	vec2 q = clamp(UV, 0.01, 0.99); vec4 cell = v_i.x < 0.5 ? vec4(0.0, 0.0, 0.25, 1.0) : vec4(0.25 * (1.0 + mod(v_i.x - 1.0, 3.0)), v_i.x > 3.5 ? 0.5 : 0.0, 0.25, 0.5);
	vec2 uv = cell.xy + q * cell.zw, e = 2.0 / vec2(512.0, 256.0); vec2 h = texture(shape, uv).rg; float dx = deep(uv + vec2(e.x, 0.0)) - deep(uv - vec2(e.x, 0.0)), dz = deep(uv + vec2(0.0, e.y)) - deep(uv - vec2(0.0, e.y));
	float snow = g_season.z, dist = distance(v_w, g_cam), wall = clamp(length(vec2(dx, dz)) * 1.6, 0.0, 1.0); vec3 n = normalize(v_n - (v_x * dx + v_z * dz) * mix(1.5, 2.4, snow));
	float s = sunlight(v_w, v_cov.r, dist) * 0.75, ao = 1.0 - h.r * mix(0.34, 0.30, snow) - wall * h.r * 0.30; vec3 sun = g_sun * s;
	vec3 flat_l = ambient(v_n, v_cov.g) + sun * max(dot(v_n, g_to_sun), 0.0), l = ambient(n, v_cov.g) * ao + sun * max(dot(n, g_to_sun), 0.0) * (1.0 - 0.45 * h.r); vec3 k = clamp(l / max(flat_l, vec3(1e-4)), 0.0, 1.6);
	k *= mix(mix(vec3(1.0), vec3(0.62, 0.58, 0.54), h.r), mix(vec3(1.0), vec3(0.86, 0.91, 1.0), h.r), snow); float mi = 1.0 - mist(v_w, v_cov.g).a;
	ALBEDO = mix(vec3(1.0), k, clamp(max(h.r * 1.8, h.g), 0.0, 1.0) * v_far * v_i.z * mi);
}
