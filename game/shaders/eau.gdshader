shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled;
// Ruisseau peu profond : fond visible, reflets des cimes et du ciel, rides qui suivent le courant.
#include "foret.gdshaderinc"
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable; uniform sampler2D depth_t : hint_depth_texture, filter_nearest;
varying vec3 v_w; varying vec2 v_cov; varying float v_sun; varying float v_fast;
void vertex() { v_w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; v_cov = cover(v_w + vec3(0.0, 0.6, 0.0), smoothstep(30.0, 40.0, distance(v_w, g_cam))); v_fast = COLOR.r; }
void fragment() {
	float t = g_wind.w, dist = distance(v_w, g_cam); vec2 u = vec2(UV.x * 1.4, UV.y); float sp = 0.22 + 0.5 * v_fast;
	vec2 a = texture(g_noise, u * vec2(0.42, 0.20) - vec2(0.0, t * sp * 0.20)).gb, b = texture(g_noise, u.yx * vec2(0.33, 0.60) - vec2(t * sp * 0.31, 0.13)).gb, c = texture(g_noise, u * vec2(1.7, 0.9) - vec2(0.02, t * sp * 0.9)).bg; vec2 r = ((a - 0.5) * 0.55 + (b - 0.5) * 0.45 + (c - 0.5) * 0.35) * (0.10 + 0.55 * v_fast) * mix(1.0, 0.35, smoothstep(4.0, 25.0, dist));
	vec3 n = normalize(vec3(r.x, 1.0, r.y)), view = normalize(g_cam - v_w); NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	float z = textureLod(depth_t, SCREEN_UV, 0.0).r; vec4 q = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); float deep = clamp(-q.z / -q.w * -1.0 - (-VERTEX.z), 0.0, 3.0); deep = max(0.0, (q.xyz / q.w).z * -1.0 + VERTEX.z);
	vec2 su = SCREEN_UV + r * 0.05 * min(1.0, deep * 6.0) / max(1.0, dist * 0.35); vec3 bed = textureLod(screen, su, 0.0).rgb * exp(-deep * vec3(2.2, 2.9, 4.6));
	float fr = 0.02 + 0.98 * pow(1.0 - max(dot(n, view), 0.0), 5.0); vec3 rd = reflect(-view, n); rd.y = max(rd.y, 0.08); vec2 hit = v_w.xz + rd.xz * (22.0 / rd.y); float hole = smoothstep(0.62, 0.86, textureLod(g_flecks, hit / 26.0, 1.0).r); float gg = v_cov.g; vec3 refl = g_canopy * mix(0.62, 1.15, smoothstep(0.25, 0.9, rd.y)) * (0.6 + 0.8 * textureLod(g_noise, hit / 19.0, 1.0).r) + g_sky * (0.03 + 1.35 * hole) * mix(0.25, 1.0, smoothstep(0.0, 0.3, gg)); float m = max(dot(rd, g_to_sun), 0.0); float s = sunlight(v_w, v_cov.r, dist);
	refl += g_sun * s * (pow(m, 900.0) * 60.0 + pow(m, 90.0) * 1.0); float edge = smoothstep(0.0, 0.025, deep); vec3 scat = vec3(0.10, 0.085, 0.045) * (ambient(vec3(0.0, 1.0, 0.0), gg) + g_sun * s * 0.18) * (1.0 - exp(-deep * 2.5)); vec4 mi = mist(v_w, gg);
	float ice = g_season.z * smoothstep(0.52, 0.60, texture(g_noise, v_w.xz * 0.21).r + (1.0 - v_fast) * 0.12); vec3 col = mix(bed + scat, refl, fr * edge); col = mix(col, vec3(0.62, 0.68, 0.74) * (ambient(vec3(0.0, 1.0, 0.0), gg) + g_sun * s * 0.3), ice * 0.8 * edge); EMISSION = mix(col, mi.rgb, mi.a * edge); ALBEDO = vec3(0.0); SPECULAR = 0.0; ROUGHNESS = 1.0; IRRADIANCE = vec4(0.0, 0.0, 0.0, 1.0); RADIANCE = vec4(0.0, 0.0, 0.0, 1.0); ALPHA = 1.0;
}
void light() { }
