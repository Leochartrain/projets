shader_type spatial;
render_mode cull_disabled, depth_draw_never, blend_mix;
// Ailes de bourdon : membranes nervurées au repos, simple flou en vol.
#include "foret.gdshaderinc"
#include "feuille.gdshaderinc"
varying vec3 v_w; varying vec2 v_cov; varying float v_fly;
void vertex() {
	v_fly = INSTANCE_CUSTOM.x; float side = COLOR.g * 2.0 - 1.0, k = INSTANCE_CUSTOM.y; vec3 p = VERTEX; float back = mix(0.42, 1.35 + 0.25 * sin(k * 6.28), v_fly), lift = mix(0.10, 0.25 + 1.0 * sin(k * 6.28), v_fly);
	float r = p.x, w = p.z * mix(1.0, 1.9, v_fly); vec3 along = normalize(vec3(side * sin(back) * cos(lift), sin(lift), -cos(back))), acr = normalize(vec3(side * cos(back), 0.12, sin(back))); VERTEX = vec3(side * 0.0022, 0.0040, 0.0025) + along * r + acr * w; NORMAL = normalize(cross(along, acr)); if (NORMAL.y < 0.0) NORMAL = -NORMAL;
	v_w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; v_cov = cover(v_w, 1.0);
}
void fragment() {
	vec2 q = vec2(UV.x, UV.y * 2.0 - 1.0); float shape = 1.0 - smoothstep(0.86, 1.0, length(vec2((q.x - 0.52) * 1.95, q.y * (1.25 - 0.45 * q.x)))); float vein = smoothstep(0.10, 0.0, abs(fract(q.y * 1.7 + q.x * 0.5) - 0.5)) + smoothstep(0.05, 0.0, abs(fract(q.x * 3.0 + q.y * 0.3) - 0.5));
	ALPHA = shape * mix(0.30 + 0.45 * min(1.0, vein), 0.20, v_fly); ALBEDO = mix(vec3(0.34, 0.30, 0.24), vec3(0.45, 0.42, 0.36), v_fly) * (1.0 - 0.6 * vein * (1.0 - v_fly)); ROUGHNESS = 0.25; SPECULAR = 0.6;
	vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); IRRADIANCE = vec4(ambient(wn, v_cov.g), 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g), 1.0); v_sun = sunlight(v_w, v_cov.r, distance(v_w, g_cam)); v_ao = 1.0; v_t = vec3(0.5); MIST(v_w, v_cov.g);
}
