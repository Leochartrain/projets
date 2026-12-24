shader_type spatial;
render_mode cull_disabled, depth_draw_opaque, alpha_to_coverage;
// Papillon : quatre ailes en deux feuilles souples, face et revers photographiés, corps velu.
#include "foret.gdshaderinc"
#include "feuille.gdshaderinc"
uniform sampler2D wings : source_color, filter_linear_mipmap_anisotropic, repeat_disable; uniform float thin = 0.35;
varying vec3 v_w; varying vec2 v_cov; varying vec4 v_c; varying vec2 v_u2;
void vertex() {
	v_c = COLOR; v_u2 = UV2; if (COLOR.a < 0.5) {
		float u = COLOR.r, side = COLOR.g * 2.0 - 1.0, a = INSTANCE_CUSTOM.x - INSTANCE_CUSTOM.y * u * u, x = abs(VERTEX.x); VERTEX = vec3(side * cos(a) * x, VERTEX.y + sin(a) * x, VERTEX.z); NORMAL = normalize(vec3(-side * sin(a), cos(a), 0.0));
	}
	v_w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; v_cov = cover(v_w, smoothstep(30.0, 40.0, distance(v_w, g_cam)));
}
void fragment() {
	vec3 alb = v_c.rgb; float t = 0.0; ROUGHNESS = 0.85; if (v_c.a < 0.5) { vec2 uv = FRONT_FACING ? UV : v_u2; vec4 c = texture(wings, uv); ALPHA = c.a; ALPHA_SCISSOR_THRESHOLD = 0.45; ALPHA_ANTIALIASING_EDGE = 0.3; ALPHA_TEXTURE_COORDINATE = uv * vec2(textureSize(wings, 0)); alb = c.rgb * 0.92; t = thin; ROUGHNESS = 0.7; }
	else { ALPHA = 1.0; ALPHA_SCISSOR_THRESHOLD = 0.45; ALPHA_ANTIALIASING_EDGE = 0.3; ALPHA_TEXTURE_COORDINATE = UV; }
	ALBEDO = alb; SPECULAR = 0.25; vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); IRRADIANCE = vec4(ambient(wn, v_cov.g) + ambient(-wn, v_cov.g) * t * 0.7, 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * 0.3, 1.0);
	v_sun = sunlight(v_w, v_cov.r, distance(v_w, g_cam)); v_ao = 1.0; v_t = vec3(t); MIST(v_w, v_cov.g);
}
