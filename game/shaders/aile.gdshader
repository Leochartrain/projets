shader_type spatial;
render_mode cull_disabled;
// Aile ouverte. UV : le long et en travers de la plume ; UV2 : part de la main, rang ; COLOR et CUSTOM0 : dessus et dessous (racines).
#include "foret.gdshaderinc"
uniform vec2 wing = vec2(0.1, 0.04); instance uniform vec4 pose; // battement, main, repli, vrille
varying vec3 v_w; varying vec2 v_cov; varying vec3 v_top; varying vec3 v_under; varying float v_sun_f; varying vec3 v_n;
void vertex() {
	vec3 p = VERTEX, n = NORMAL, wrist = vec3(0.40 * wing.x, 0.0, -0.30 * wing.y); float hand = UV2.x, f = pose.z; v_top = COLOR.rgb * COLOR.rgb; v_under = CUSTOM0.rgb * CUSTOM0.rgb * mix(0.78, 0.60, CUSTOM0.a); if (UV2.y > 3.5) { v_top = mix(v_under, v_top, smoothstep(-0.2, 0.3, NORMAL.y)); v_under = v_top; }
	{ float a = f * 1.75 * hand, c = cos(a), s = sin(a); vec3 q = p - wrist; q = vec3(c * q.x - s * q.z, q.y, s * q.x + c * q.z); p = mix(p, wrist + q, hand); }
	{ float a = f * 0.55, c = cos(a), s = sin(a); p = vec3(c * p.x - s * p.z * 0.4, p.y, s * p.x + c * p.z); p.x *= 1.0 - 0.35 * f; wrist = vec3(c * wrist.x - s * wrist.z * 0.4, 0.0, s * wrist.x + c * wrist.z); wrist.x *= 1.0 - 0.35 * f; }
	{ float a = pose.w, c = cos(a), s = sin(a); p.yz = vec2(c * p.y - s * p.z, s * p.y + c * p.z); n.yz = vec2(c * n.y - s * n.z, s * n.y + c * n.z); }
	float t = smoothstep(0.55, 1.15, p.x / max(wrist.x, 0.001)), a2 = pose.y * t; { float c = cos(a2), s = sin(a2); vec2 q = vec2(max(p.x - wrist.x, 0.0), p.y); vec2 r = vec2(c * q.x - s * q.y, s * q.x + c * q.y); p.xy = mix(p.xy, vec2(wrist.x + r.x, r.y), step(wrist.x, p.x)); n.xy = vec2(c * n.x - s * n.y, s * n.x + c * n.y); }
	p.y += UV.x * UV.x * pose.y * -0.10 * wing.y; { float c = cos(pose.x), s = sin(pose.x); p.xy = vec2(c * p.x - s * p.y, s * p.x + c * p.y); n.xy = vec2(c * n.x - s * n.y, s * n.x + c * n.y); }
	VERTEX = p; NORMAL = n; v_w = (MODEL_MATRIX * vec4(p, 1.0)).xyz; v_n = MODEL_NORMAL_MATRIX * n; v_cov = cover(v_w, smoothstep(30.0, 40.0, distance(v_w, g_cam)));
}
void fragment() {
	float dist = distance(v_w, g_cam); vec3 wn = normalize(v_n), v = normalize(g_cam - v_w); float up = dot(wn, v); vec3 alb = up > 0.0 ? v_top : v_under; if (up < 0.0) wn = -wn; NORMAL = normalize((VIEW_MATRIX * vec4(wn, 0.0)).xyz);
	float q = UV.y, near = smoothstep(6.0, 1.5, dist); alb *= 1.0 + near * (0.16 * sin((UV.x * 90.0 + abs(q) * 26.0)) * 0.5 - 0.35 * smoothstep(0.10, 0.02, abs(q)) * (1.0 - UV.x)); alb *= mix(1.0, 0.72, smoothstep(0.75, 1.0, abs(q)) * near);
	ALBEDO = alb; ROUGHNESS = 0.62; SPECULAR = 0.30; BACKLIGHT = mix(v_top, v_under, 0.5) * 0.9 + 0.02; v_sun_f = sunlight(v_w, v_cov.r, dist); IRRADIANCE = vec4(ambient(wn, v_cov.g) * 0.95, 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g), 1.0); MIST(v_w, v_cov.g);
}
void light() {
	float s = ATTENUATION * v_sun_f, nl = dot(NORMAL, LIGHT); if (s > 0.0) { DIFFUSE_LIGHT += LIGHT_COLOR * (max(nl, 0.0) * s / PI); DIFFUSE_LIGHT += LIGHT_COLOR * BACKLIGHT / max(ALBEDO, vec3(0.02)) * (max(-nl, 0.0) * 0.55 * s / PI); }
}
