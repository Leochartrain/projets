// Peau, pelage et yeux des mammifères. BASE : corps ; POIL : une couche de poil (coquilles).
#include "foret.gdshaderinc"
#include "ombre_douce.gdshaderinc"
uniform sampler2D tex_c : source_color, filter_linear_mipmap_anisotropic, repeat_disable; uniform vec4 coat = vec4(1.0, 1.0, 1.0, 0.0); uniform float fur_max = 0.06; uniform sampler2D tex_hair : filter_linear_mipmap, repeat_enable; uniform float hair_scale = 9.0; uniform float bristle = 0.35;   // soies : brins de teintes inégales, qui accrochent la lumière chacun à leur façon
instance uniform float blink = 0.0; instance uniform float wet = 0.0; instance uniform float fluff = 1.0;
uniform vec3 root_c = vec3(0.12, 0.04, 0.02); uniform vec3 tip_c = vec3(0.35, 0.11, 0.04);   // panache : teinte à la racine et à la pointe des longs poils
varying vec3 v_w; varying vec2 v_cov; varying float v_shell; varying float v_gloss; varying float v_sun_f;
void vertex() {
	v_gloss = COLOR.r; v_shell = COLOR.g; float len = COLOR.b * fur_max * fluff; vec3 n = NORMAL, t = TANGENT;
#ifdef POIL
	float h = v_shell; VERTEX += normalize(n * (1.0 - 0.45 * h) + t * (0.35 + 0.75 * h)) * len * h; 
#endif
	v_w = VERTEX; v_cov = cover(v_w + vec3(0.0, 0.25, 0.0), loin(distance(v_w, g_cam)));
}
void fragment() {
#ifdef PANACHE
	if (!FRONT_FACING) NORMAL = -NORMAL; vec2 mec = texture(tex_hair, UV).rg; float lod = textureQueryLod(tex_hair, UV).x; vec4 c = vec4(mix(root_c, tip_c, smoothstep(0.05, 0.75, v_shell)) * mix(0.62, 1.42, mec.g), 1.0);
#else
	vec4 c = texture(tex_c, UV);
#endif
	vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float dist = distance(v_w, g_cam);
#ifdef PANACHE
	ALPHA = clamp((mec.r * (1.0 + 0.22 * lod) - 0.42) * 2.2 + 0.5, 0.0, 1.0) * smoothstep(1.02, 0.80, v_shell + 0.12 * mec.g); ALPHA_SCISSOR_THRESHOLD = 0.30; float root = mix(0.70, 1.0, v_shell);
#elif defined(POIL)
	vec2 brins = texture(tex_hair, UV * hair_scale).rg; float brin = brins.r; float hair = brin * 0.75 + c.a * 0.25; ALPHA = clamp((hair - v_shell * 0.92) * 5.0 + 0.5, 0.0, 1.0); ALPHA_SCISSOR_THRESHOLD = 0.35; float root = mix(0.55, 1.12, v_shell) * mix(1.0, mix(0.42, 1.9, brins.g * brins.g), bristle * v_shell); NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(brins.g - 0.5, fract(brins.g * 7.3) - 0.5, fract(brins.g * 13.1) - 0.5, 0.0)).xyz * bristle * 1.1);
#else
	float root = mix(1.0, 0.78, clamp(c.a * 1.5, 0.0, 1.0) * step(0.01, fluff));
#endif
	float q = texture(g_noise, UV * 3.0).r; vec3 alb = c.rgb * coat.rgb; float lum = dot(alb, vec3(0.3, 0.6, 0.1)); alb = mix(alb, vec3(lum) * vec3(1.02, 0.98, 0.90), coat.a) * root; alb *= mix(1.0, 0.62, wet * (0.6 + 0.4 * q)); float rough = mix(0.86, 0.60, wet), spec = mix(0.15, 0.34, wet);   // un pelage sec renvoie très peu : sinon un voile pâle couvre les robes sombres
	float eye = step(0.6, v_gloss), horn = step(0.1, v_gloss) * (1.0 - eye); alb = mix(alb, c.rgb, max(eye, horn)); if (eye > 0.5) { alb = mix(alb, vec3(0.10, 0.065, 0.04), blink); rough = mix(0.07, 0.8, blink); spec = mix(0.9, 0.3, blink); } if (horn > 0.5) { rough = 0.5; spec = 0.45; }
	float g = v_w.y - ground(v_w.xz); float ao = mix(0.55, 1.0, smoothstep(-0.02, 0.30, g)) * mix(0.62, 1.0, smoothstep(-0.9, 0.35, wn.y));
	ALBEDO = alb; ROUGHNESS = rough; SPECULAR = spec; v_sun_f = sunlight(v_w, v_cov.r, dist); vec3 am = ambient(wn, v_cov.g); IRRADIANCE = vec4(am * ao, 1.0);
	vec3 rd = reflect(normalize(v_w - g_cam), wn); vec3 mir = mix(ambient(rd, v_cov.g) * 0.35, (g_sky * (0.25 + 0.8 * v_cov.g) + g_canopy) * 1.3, smoothstep(0.78, 0.96, rd.y)); RADIANCE = vec4(mix(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * ao, mir, eye * (1.0 - blink)), 1.0); 
#ifndef POIL
	BACKLIGHT = vec3(0.0);
#endif
	MIST(v_w, v_cov.g);
}
float ggx(float ndh, float r) { float a = r * r; a *= a; float d = ndh * ndh * (a - 1.0) + 1.0; return a / (d * d); }
void light() {
	float s = calm(ATTENUATION, FRAGCOORD.xy) * v_sun_f * (v_gloss > 0.1 ? 1.0 : 0.70), w = v_gloss > 0.1 ? 0.0 : 0.22, nl = dot(NORMAL, LIGHT), ndl = max((nl + w) / (1.0 + w), 0.0); ndl *= mix(1.0, ndl, w);
	if (s > 0.0) {
		float nv = abs(dot(NORMAL, VIEW)), rim = pow(1.0 - nv, 2.5) * pow(max(dot(-LIGHT, VIEW), 0.0), 3.0) * step(v_gloss, 0.1); DIFFUSE_LIGHT += LIGHT_COLOR * ((ndl + 1.6 * rim) * s / PI);
#ifdef PANACHE
		DIFFUSE_LIGHT += LIGHT_COLOR * ((0.18 + 1.15 * pow(max(dot(-LIGHT, VIEW), 0.0), 4.0)) * v_shell * s / PI);   // les poils fins laissent passer la lumière : la queue s'allume à contre-jour
#endif
		if (nl > 0.0) { vec3 h = normalize(LIGHT + VIEW); float ldh = max(dot(LIGHT, h), 0.1), ndh = max(dot(NORMAL, h), 0.0), r = max(ROUGHNESS, 0.05); SPECULAR_LIGHT += LIGHT_COLOR * ((v_gloss > 0.1 ? 0.08 : 0.018) * SPECULAR_AMOUNT * ggx(ndh, r) * nl * s / (PI * ldh * ldh * (r * 4.0 + 2.0))); }
	}
}
