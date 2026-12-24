#include "foret.gdshaderinc"
#include "feuille.gdshaderinc"
uniform sampler2D tex_c : source_color, filter_linear_mipmap_anisotropic, repeat_disable; uniform sampler2D tex_n : filter_linear_mipmap_anisotropic, repeat_disable;
uniform bool lying = false;   // posé à plat : suit la pente
uniform vec2 span = vec2(0.0, 10.0); uniform float last = 40.0; uniform float gloss = 0.62; uniform float supple = 1.0;
uniform float presence = 1.0; uniform vec3 tint = vec3(1.0); uniform float dry = 0.0; uniform float shine = 0.35; uniform float fill = 0.25; /* épaissit le contour au loin ; inutile quand chaque niveau est dessiné exprès */
varying vec3 v_w; varying vec2 v_cov; varying vec4 v_c; varying float v_low; varying flat float v_r; varying float v_stem; /* tige : sans texture, coordonnée négative */
uniform bool pack = false; // carte lointaine : la touffe est choisie plante par plante
void vertex() {
	float own = UV2.y; if (pack) { own = fract(INSTANCE_CUSTOM.x * 17.31); UV += 0.5 * vec2(step(0.5, fract(INSTANCE_CUSTOM.x * 7.9)), step(0.5, fract(INSTANCE_CUSTOM.x * 3.7))); }
	vec3 o = mat3(MODEL_MATRIX) * CUSTOM0.xyz, rw = VERTEX - o; float d = distance(rw.xz, g_cam.xz), j = 0.82 + 0.36 * own; float s = step(span.x * j, d) * step(d, span.y * j) * smoothstep(last, last * 0.75, d * (0.9 + 0.2 * fract(own * 7.0))); s *= smoothstep(0.0, 0.12, presence - fract(own * 13.7) * 0.92);
	float gy = ground(rw.xz); vec3 off = o * s; vec3 gn = vec3(0.0, 1.0, 0.0); if (s > 0.01) gn = ground_normal(rw.xz, 0.25); if (lying) off.y -= dot(off.xz, gn.xz) / gn.y; else off += vec3(gn.x, 0.0, gn.z) * o.y * 0.25; vec3 w = vec3(rw.x, gy, rw.z) + off;
	float f = g_wind.z * (0.35 + 1.4 * smoothstep(0.42, 0.75, gust(rw.xz))), t = g_wind.w, h = UV2.x * supple; w.xz += g_wind.xy * h * h * f * (0.9 + 0.9 * sin(t * 2.6 + rw.x * 1.3 + own * 6.0)) * 0.55 + vec2(sin(t * 4.3 + own * 40.0), cos(t * 3.7 + own * 31.0)) * h * f * 0.035;
	if (s < 0.01) w = vec3(1e6); v_w = w; v_c = COLOR; v_low = UV2.x; v_r = own; v_stem = step(UV.x, -0.5); v_cov = cover(w + vec3(0.0, 0.25, 0.0), smoothstep(30.0, 40.0, d)); VERTEX = w;
	if (lying) NORMAL = normalize(NORMAL + (gn - vec3(0.0, 1.0, 0.0)) * sign(NORMAL.y));
}
void fragment() {
	vec3 alb = v_c.rgb; vec3 nm = vec3(0.0, 0.0, 1.0); float dist = distance(v_w, g_cam);
#ifdef DECOUPE
	vec4 c = texture(tex_c, UV); if (v_stem > 0.5) c = vec4(1.0); float lv = textureQueryLod(tex_c, UV).x; ALPHA = c.a * (1.0 + max(0.0, lv) * fill); ALPHA_SCISSOR_THRESHOLD = 0.45; ALPHA_ANTIALIASING_EDGE = 0.3; ALPHA_TEXTURE_COORDINATE = UV * vec2(textureSize(tex_c, 0)); alb *= c.rgb * mix(0.62 + 0.55 * fract(v_r * 5.3 + v_w.x * 0.37), 1.0, smoothstep(14.0, 6.0, dist) * float(!lying)); NORMAL_MAP = vec3(v_stem > 0.5 ? vec2(0.5) : texture(tex_n, UV).rg, 1.0); NORMAL_MAP_DEPTH = 1.0;
#endif
	vec4 m = texture(g_map_a, site_uv(v_w.xz)); alb *= tint; float lum = dot(alb, vec3(0.3, 0.59, 0.11)); alb = mix(alb, lum * vec3(1.75, 1.0, 0.42), clamp(dry * 1.6 - 0.6 * v_r, 0.0, 1.0));
	vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float sno = 0.0; if (g_season.z > 0.01 && !lying) { float fl = texture(g_noise, v_w.xz * 5.3 + v_r).r * 0.55 + texture(g_noise, v_w.zx * 19.0 + v_w.y * 7.0).g * 0.45; sno = g_season.z * smoothstep(0.46, 0.60, wn.y * 0.50 + (fl - 0.5) * 1.5 + (v_r - 0.5) * 0.30) * smoothstep(0.02, 0.10, v_cov.g + (v_r - 0.5) * 0.08); alb = mix(alb, vec3(0.80, 0.83, 0.88) * (0.78 + 0.40 * fl), sno * 0.94); }
	alb *= mix(1.0, 0.80, g_season.w); ALBEDO = alb; ROUGHNESS = mix(gloss, gloss * 0.7, g_season.w); SPECULAR = shine;
	float ao = mix(0.42, 1.0, smoothstep(0.0, lying ? 0.03 : 0.16, v_low)) * mix(1.0, m.a, 0.7); vec3 up = normalize(wn + vec3(0.0, 0.5, 0.0)); IRRADIANCE = vec4((ambient(up, v_cov.g) + ambient(-up, v_cov.g) * vec3(0.9, 1.15, 0.4) * v_c.a * 0.5) * ao, 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * ao * 0.45, 1.0);
	v_sun = sunlight(v_w, v_cov.r, dist); v_ao = mix(1.0, ao, 0.6) * (lying ? 1.0 : 0.70); /* sinon fougères et jacinthes blanchissent dans les taches de soleil */ v_t = vec3(1.05, 1.25, 0.45) * v_c.a * (1.0 - sno) * (lying ? 0.7 : 1.0); 
#ifndef DECOUPE
	v_t = mix(v_t, vec3(v_c.a), step(alb.g * 1.15, alb.b));
#endif
	 MIST(v_w, v_cov.g);
}
