#include "foret.gdshaderinc"
#define LUSTRE
#include "feuille.gdshaderinc"
uniform sampler2D tex_c : source_color, filter_linear_mipmap_anisotropic, repeat_disable; uniform sampler2D tex_n : filter_linear_mipmap_anisotropic, repeat_disable;
uniform bool clump = false; // la touffe entière change de niveau d'un coup : le processeur n'envoie que le bon
uniform bool lying = false;   // posé à plat : suit la pente
uniform vec2 span = vec2(0.0, 10.0); uniform float last = 40.0; uniform float gloss = 0.62; uniform float supple = 1.0;
uniform float presence = 1.0; uniform vec3 tint = vec3(1.0); uniform float dry = 0.0; uniform float shine = 0.35; uniform float fill = 0.25; /* épaissit le contour au loin ; inutile quand chaque niveau est dessiné exprès */
uniform vec3 strap = vec3(13.0, 24.0, 0.0); /* lanière : nervures, allongement, rosée visible */
varying vec3 v_w; varying vec2 v_cov; varying vec4 v_c; varying float v_low; varying flat float v_r; varying float v_stem; /* tige : sans texture, coordonnée négative */
uniform vec4 bloom = vec4(1.0, 0.0, 0.0, 0.0); /* fleurs présentes, puis fruits : teinte, noir = aucun */
uniform bool pack = false; // carte lointaine : la touffe est choisie plante par plante
void vertex() {
	float own = UV2.y; if (pack) { own = fract(INSTANCE_CUSTOM.x * 17.31); UV += 0.5 * vec2(step(0.5, fract(INSTANCE_CUSTOM.x * 7.9)), step(0.5, fract(INSTANCE_CUSTOM.x * 3.7))); }
	vec3 o = mat3(MODEL_MATRIX) * CUSTOM0.xyz, rw = VERTEX - o; float d = distance(clump ? MODEL_MATRIX[3].xz : rw.xz, g_cam.xz), up_ = max(0.0, g_cam.y - MODEL_MATRIX[3].y - 0.2), e = sqrt(d * d + up_ * up_) / g_zoom /* distance vraie de l'œil, qui est à 1,65 m quand on est debout */, j = 0.82 + 0.36 * (clump ? INSTANCE_CUSTOM.x : own), gap = clump ? 0.01 : 0.0; float s = step(span.x * j - gap, e) * step(e, span.y * j + gap) * smoothstep(last, last * 0.75, d * (0.9 + 0.2 * fract(own * 7.0))); s *= smoothstep(0.0, 0.12, presence - fract(own * 13.7) * 0.92);
	float part = floor((UV.y + 2.0) * 0.1); UV.y -= part * 10.0; if (part > 1.5 ? dot(bloom.gba, vec3(1.0)) < 0.001 : part > 0.5 && bloom.r < 0.5) s = 0.0;
	float gy = ground(rw.xz); vec3 off = o * s; vec3 gn = vec3(0.0, 1.0, 0.0); if (s > 0.01) gn = ground_normal(rw.xz, 0.25); if (lying) off.y -= dot(off.xz, gn.xz) / gn.y; else off += vec3(gn.x, 0.0, gn.z) * o.y * 0.25; vec3 w = vec3(rw.x, gy, rw.z) + off;
	float f = g_wind.z * (0.35 + 1.4 * smoothstep(0.42, 0.75, gust(rw.xz))), t = g_wind.w, h = UV2.x * supple; w.xz += g_wind.xy * h * h * f * (0.9 + 0.9 * sin(t * 2.6 + rw.x * 1.3 + own * 6.0)) * 0.55 + vec2(sin(t * 4.3 + own * 40.0), cos(t * 3.7 + own * 31.0)) * h * f * 0.035;
	if (s < 0.01) w = vec3(1e6); v_w = w; v_c = COLOR; if (part > 1.5) v_c.rgb *= bloom.gba * (0.75 + 0.5 * fract(own * 5.0)); v_low = UV2.x; v_r = own; v_stem = step(UV.x, -0.5); v_cov = cover(w + vec3(0.0, 0.25, 0.0), loin(d)); VERTEX = w;
	if (lying) NORMAL = normalize(NORMAL + (gn - vec3(0.0, 1.0, 0.0)) * sign(NORMAL.y));
}
void fragment() {
	vec3 alb = v_c.rgb; vec3 nm = vec3(0.0, 0.0, 1.0); float dist = distance(v_w, g_cam);
#ifdef DECOUPE
	v_sp = v_stem > 0.5 ? 0.35 : 1.0; vec4 c = texture(tex_c, UV); if (v_stem > 0.5) c = vec4(1.0); float lv = textureQueryLod(tex_c, UV).x; ALPHA = c.a * (1.0 + max(0.0, lv) * fill); ALPHA_SCISSOR_THRESHOLD = 0.45; ALPHA_ANTIALIASING_EDGE = 0.3; ALPHA_TEXTURE_COORDINATE = UV * vec2(textureSize(tex_c, 0)); alb *= c.rgb * mix(0.62 + 0.55 * fract(v_r * 5.3 + v_w.x * 0.37), 1.0, smoothstep(14.0, 6.0, dist) * float(!lying)); NORMAL_MAP = vec3(v_stem > 0.5 ? vec2(0.5) : texture(tex_n, UV).rg, 1.0); NORMAL_MAP_DEPTH = 1.0;
#else
	if (UV.x < -1.5) { /* champignons : lames rayonnantes ou fibres ; le fruit reste lisse */
		float kind = floor(-UV.x), n = fract(-UV.x) * 1000.0, p = UV.y * n, on = smoothstep(0.75, 0.2, fwidth(p)); if (kind > 4.5) { /* dessus du chapeau : teinte marbrée, bord strié par transparence */ alb *= 0.74 + 0.52 * mix(texture(g_noise, v_w.xz * 9.0 + v_r).g, texture(g_noise, v_w.zx * 31.0).r, 0.35); if (n > 1.0) alb *= 1.0 - on * 0.26 * smoothstep(0.45, 0.9, abs(fract(p) - 0.5) * 2.0) * smoothstep(0.95, 0.55, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y); } else if (kind < 2.5) alb *= 0.80 + 0.40 * texture(g_noise, vec2(UV.y * n * 0.11 + v_r, v_low * 3.0 + v_r)).g; else if (kind < 3.5) alb *= 1.0 - on * 0.55 * smoothstep(0.35, 0.75, abs(fract(p) - 0.5) * 2.0);
	}
	float dew_ = 0.0; v_sp = UV.x < -4.5 ? 0.6 : UV.x < -3.5 ? 1.0 : UV.x > 1.5 ? 0.22 : UV.x > -0.01 ? 0.75 : 0.20; if (UV.x > 1.5) { /* pétale : nervure foncée, intérieur dans l'ombre de la corolle */
		float rib = smoothstep(0.26, 0.50, UV.x - 2.0); alb *= mix(vec3(1.0), alb.b > alb.g * 1.3 ? vec3(0.48, 0.95, 1.05) : vec3(0.86, 0.87, 0.90), rib * 0.75); if (!FRONT_FACING) alb *= 0.72;
	} else if (UV.x > -0.01 && dist < 7.0) { /* lanière : nervures parallèles, bout parfois roussi ; au-delà de 7 m, moins d'un pixel */
		float p = UV.x * strap.x + 0.30 * sin(UV.x * 17.0 + v_r * 40.0), on = smoothstep(0.85, 0.25, fwidth(p)) * smoothstep(7.0, 5.0, dist), an = p * 6.2832, vein = 0.5 + 0.5 * cos(an); alb *= 1.0 - on * 0.15 * vein * vein * vein; NORMAL = normalize(NORMAL + TANGENT * (sin(an) * on * 0.085));
		if (strap.z > 0.5 && dist < 2.6 && g_season.z < 0.01) { /* rosée : gouttes posées, claires en haut par le ciel, claires en bas par la lumière qu'elles rassemblent */
			float n = max(1.0, floor(3.6 * pow(strap.x / 13.0, 2.2))); vec2 q = vec2(UV.x * n, UV.y * n * strap.y), id = floor(q); float h = fract(sin(dot(id + floor(v_r * 97.0), vec2(12.9898, 78.233))) * 43758.5453), r = (0.12 + 0.30 * h * h) * (n < 1.5 ? 0.55 : 1.0); vec2 at = (vec2(fract(h * 13.7), fract(h * 31.3)) - 0.5) * (1.0 - 2.0 * r), e = (q - id - 0.5 - at) / r; float l = dot(e, e);
			if (l < 1.0 && fract(h * 57.1) < 0.30) { vec3 along = normalize(cross(NORMAL, TANGENT)); dew_ = 1.0; NORMAL = normalize(NORMAL * sqrt(1.0 - l * 0.92) + (TANGENT * e.x + along * e.y) * 0.95); }
		}
		 alb *= mix(1.0, 0.90 + 0.22 * texture(g_noise, vec2(UV.x * 0.13 + v_r * 7.0, UV.y * 0.9 + v_r)).g, smoothstep(7.0, 5.0, dist)); alb = mix(alb, vec3(0.30, 0.21, 0.075), smoothstep(0.90, 0.995, UV.y + (v_r - 0.5) * 0.05) * step(0.45, fract(v_r * 23.0)) * 0.8);
	}
#endif
	vec4 m = texture(g_map_a, site_uv(v_w.xz)); alb *= tint; float lum = dot(alb, vec3(0.3, 0.59, 0.11)); if (dry > 0.0 && (UV.x > -3.5 || UV.x < -4.5)) { /* la feuille jaunit par plages, puis brunit */ float d_ = clamp(dry * 1.6 - 0.6 * v_r + (texture(g_noise, v_w.xz * 7.0 + v_w.y * 5.0 + v_r).g - 0.5) * 1.1, 0.0, 1.0); alb = mix(alb, lum * mix(vec3(1.90, 1.38, 0.36), vec3(1.75, 1.0, 0.42), smoothstep(0.45, 0.95, d_)), smoothstep(0.0, 0.5, d_)); }
	vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float sno = 0.0; if (g_season.z > 0.01 && !lying) { float fl = texture(g_noise, v_w.xz * 5.3 + v_r).r * 0.55 + texture(g_noise, v_w.zx * 19.0 + v_w.y * 7.0).g * 0.45; sno = g_season.z *
#ifdef DECOUPE
			mix(smoothstep(0.46, 0.60, wn.y * 0.50 + (fl - 0.5) * 1.5 + (v_r - 0.5) * 0.30), smoothstep(0.80, 0.94, wn.y + (fl - 0.5) * 0.30), v_stem)
#else /* une tige ou un brin ne garde la neige que là où il est couché, en un filet continu */
			smoothstep(0.80, 0.94, wn.y + (fl - 0.5) * 0.30)
#endif
			 * smoothstep(0.02, 0.10, v_cov.g + (v_r - 0.5) * 0.08); alb = mix(alb, vec3(0.80, 0.83, 0.88) * (0.78 + 0.40 * fl), sno * 0.94); }
	alb *= mix(1.0, 0.80, g_season.w); ALBEDO = alb; ROUGHNESS = mix(gloss, gloss * 0.7, g_season.w); SPECULAR = shine;
	float ao = mix(0.42, 1.0, smoothstep(0.0, lying ? 0.03 : 0.16, v_low)) * mix(1.0, m.a, 0.7); vec3 up = normalize(wn + vec3(0.0, 0.5, 0.0)); vec3 through = mix(vec3(0.9, 1.15, 0.4), vec3(1.02, 0.86, 1.25), smoothstep(1.05, 1.5, alb.b / max(alb.g, 0.001))); /* la lumière qui traverse une feuille verdit, celle qui traverse un pétale violet reste violette */
#ifndef DECOUPE
	through = mix(through, vec3(1.33, 1.47, 0.84), step(alb.b, alb.g));
#endif
	IRRADIANCE = vec4((ambient(up, v_cov.g) + ambient(-up, v_cov.g) * through * v_c.a * 0.5) * ao, 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * ao * 0.45, 1.0);
	v_sun = sunlight(v_w, v_cov.r, dist); v_ao = mix(1.0, ao, 0.6) * (lying ? 1.0 : 0.70); /* sinon fougères et jacinthes blanchissent dans les taches de soleil */ v_t = vec3(1.05, 1.25, 0.45) * v_c.a * (1.0 - sno) * (lying ? 0.7 : 1.0); 
#ifndef DECOUPE
	if (dew_ > 0.5) { vec3 rw = normalize((INV_VIEW_MATRIX * vec4(reflect(-VIEW, NORMAL), 0.0)).xyz); ROUGHNESS = 0.07; SPECULAR = 0.5; v_sp = 1.0; RADIANCE.rgb *= mix(1.2, 14.0, smoothstep(0.62, 0.92, rw.y)); ALBEDO *= mix(1.7, 0.62, smoothstep(-0.2, 0.75, wn.y)); }
	v_t = mix(v_t, vec3(v_c.a), step(alb.g * 1.15, alb.b)); if (UV.x < -1.5) { v_t = alb * v_c.a; ROUGHNESS = UV.x < -4.5 ? 0.45 : UV.x < -3.5 ? 0.30 : 0.55; if (UV.x < -3.5 && UV.x > -4.5) RADIANCE.rgb *= 2.0; }
#endif
	 MIST(v_w, v_cov.g);
}
