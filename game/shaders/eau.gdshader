shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled;
// Ruisseau peu profond et clair : fond visible, berges reflétées, rides accrochées aux pierres, caustiques au soleil.
#include "foret.gdshaderinc"
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable; uniform sampler2D depth_t : hint_depth_texture, filter_nearest;
varying vec3 v_w; varying vec2 v_cov; varying float v_fast; varying vec2 v_dir;
void vertex() { v_w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; v_cov = cover(v_w + vec3(0.0, 0.6, 0.0), smoothstep(30.0, 40.0, distance(v_w, g_cam))); v_fast = COLOR.r; v_dir = COLOR.gb * 2.0 - 1.0; }
// Hauteur de l'eau en mètres. u : en travers, le long du courant.
float swell(vec2 u, float t, float fast) {
	float a = textureLod(g_noise, u * vec2(0.23, 0.10) + vec2(0.010 * sin(t * 1.7 + u.y * 2.0), 0.012 * sin(t * 2.3 + u.x * 4.0)), 2.0).g;   // ondes presque immobiles, formées par le fond
	float b = textureLod(g_noise, u * vec2(0.62, 0.30) + vec2(0.31, -t * 0.055 * (0.5 + fast)), 2.0).g;   // rides emportées
	float c = textureLod(g_noise, u * vec2(1.15, 0.80) + vec2(0.11, -t * 0.16), 1.5).b;   // clapot des passages rapides
	return a * 0.030 + b * 0.012 * (0.35 + fast) + c * 0.016 * fast * fast;
}
// Ce que reflète l'eau : on suit le rayon dans l'image déjà dessinée.
vec4 bank(vec3 p, vec3 r, mat4 pr, mat4 inv) {
	float st = 0.16; vec3 last = p;
	for (int i = 0; i < 13; i++) {
		p += r * st; vec4 c = pr * vec4(p, 1.0); vec2 uv = c.xy / c.w * 0.5 + 0.5; if (c.w <= 0.0 || uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) break;
		vec4 q = inv * vec4(uv * 2.0 - 1.0, textureLod(depth_t, uv, 0.0).r, 1.0); float gap = q.z / q.w - p.z;
		if (gap > 0.0 && gap < st * 1.6 + 0.12) {
			vec3 lo = last, hi = p; for (int k = 0; k < 4; k++) { vec3 m = (lo + hi) * 0.5; c = pr * vec4(m, 1.0); uv = c.xy / c.w * 0.5 + 0.5; q = inv * vec4(uv * 2.0 - 1.0, textureLod(depth_t, uv, 0.0).r, 1.0); if (q.z / q.w - m.z > 0.0) hi = m; else lo = m; }
			vec2 e = smoothstep(vec2(0.0), vec2(0.10), uv) * smoothstep(vec2(0.0), vec2(0.10), 1.0 - uv); return vec4(textureLod(screen, uv, 1.0).rgb, e.x * e.y);
		}
		last = p; st *= 1.34;
	}
	return vec4(0.0);
}
void fragment() {
	float t = g_wind.w, dist = distance(v_w, g_cam), far = smoothstep(6.0, 40.0, dist), e = 0.012 + 0.02 * far, h = swell(UV, t, v_fast), hx = swell(UV + vec2(e, 0.0), t, v_fast), hy = swell(UV + vec2(0.0, e), t, v_fast);
	vec2 g = vec2(hx - h, hy - h) / e * mix(1.0, 0.45, far); vec2 d = normalize(v_dir + vec2(1e-4, 0.0)); vec2 r = -(vec2(-d.y, d.x) * g.x + d * g.y);
	vec3 n = normalize(vec3(r.x, 1.0, r.y)), view = normalize(g_cam - v_w); NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	vec4 q = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, textureLod(depth_t, SCREEN_UV, 0.0).r, 1.0); float deep = max(0.0, VERTEX.z - q.z / q.w) * max(view.y, 0.12);
	vec2 su = SCREEN_UV + vec2(r.x, -r.y) * 0.16 * min(1.0, deep * 7.0) / max(1.0, dist * 0.6); vec4 q2 = INV_PROJECTION_MATRIX * vec4(su * 2.0 - 1.0, textureLod(depth_t, su, 0.0).r, 1.0); if (q2.z / q2.w > VERTEX.z) su = SCREEN_UV;
	float gg = v_cov.g, s = sunlight(v_w, v_cov.r, dist); vec3 sky = ambient(vec3(0.0, 1.0, 0.0), gg);
	float net = textureLod(g_noise, v_w.xz * 0.55 + r * 0.35 + vec2(t * 0.012, -t * 0.009), 0.0).a, net2 = textureLod(g_noise, v_w.zx * 0.41 - r * 0.30 - vec2(t * 0.010, t * 0.013), 0.0).a; float caustic = pow(min(net, net2) * 1.55, 5.0);
	vec3 bed = textureLod(screen, su, 0.0).rgb * exp(-deep * vec3(1.9, 2.6, 4.4)) * (1.0 + s * (caustic * 1.3 - 0.18) * smoothstep(0.01, 0.06, deep));
	float fr = 0.02 + 0.98 * pow(1.0 - max(dot(n, view), 0.0), 5.0); vec3 rd = reflect(-view, n); rd.y = max(rd.y, 0.06); rd = normalize(rd);
	vec2 hit = v_w.xz + rd.xz * (20.0 / max(rd.y, 0.16)); float hole = smoothstep(0.50, 0.92, textureLod(g_flecks, hit / 30.0, 2.0).r); vec3 refl = g_canopy * mix(0.55, 1.25, smoothstep(0.15, 0.8, rd.y)) * (0.45 + 1.1 * textureLod(g_noise, hit / 23.0, 2.0).g) + g_sky * hole * mix(0.18, 0.95, smoothstep(0.0, 0.3, gg));
	vec4 b = bank(VERTEX, normalize((VIEW_MATRIX * vec4(rd, 0.0)).xyz), PROJECTION_MATRIX, INV_PROJECTION_MATRIX); refl = mix(refl, b.rgb, b.a);
	float m = max(dot(rd, g_to_sun), 0.0); refl += g_sun * s * (pow(m, 700.0) * 45.0 + pow(m, 60.0) * 0.5);
	float edge = smoothstep(0.0, 0.03, deep); vec3 scat = vec3(0.050, 0.044, 0.024) * (sky + g_sun * s * 0.16) * (1.0 - exp(-deep * 2.5)); vec4 mi = mist(v_w, gg);
	float ice = g_season.z * smoothstep(0.52, 0.60, texture(g_noise, v_w.xz * 0.21).r + (1.0 - v_fast) * 0.12); vec3 col = mix(bed + scat, refl, fr * edge); col = mix(col, vec3(0.62, 0.68, 0.74) * (sky + g_sun * s * 0.3), ice * 0.8 * edge);
	EMISSION = mix(col, mi.rgb, mi.a * edge); ALBEDO = vec3(0.0); SPECULAR = 0.0; ROUGHNESS = 1.0; IRRADIANCE = vec4(0.0, 0.0, 0.0, 1.0); RADIANCE = vec4(0.0, 0.0, 0.0, 1.0); ALPHA = 1.0;
}
void light() { }
