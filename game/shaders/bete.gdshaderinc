// Peau, pelage et yeux des mammifères. Base : corps ; TOISON : mèches couchées, de près ; PANACHE : queue de l'écureuil.
#include "foret.gdshaderinc"
#include "ombre_douce.gdshaderinc"
uniform sampler2D tex_c : source_color, filter_linear_mipmap_anisotropic, repeat_disable; uniform vec4 coat = vec4(1.0, 1.0, 1.0, 0.0); uniform sampler2D tex_hair : filter_linear_mipmap, repeat_enable; uniform float bristle = 0.35;   // soies : brins de teintes inégales, qui accrochent la lumière chacun à leur façon
instance uniform float blink = 0.0; instance uniform float wet = 0.0;
uniform vec3 root_c = vec3(0.12, 0.04, 0.02); uniform vec3 tip_c = vec3(0.35, 0.11, 0.04);   // panache : teinte à la racine et à la pointe des longs poils
uniform vec4 lids = vec4(0.88, 0.62, 0.50, 0.15); uniform vec3 iris_c = vec3(0.035, 0.018, 0.010); uniform vec2 slit = vec2(0.75, 0.42); uniform vec3 lid_c = vec3(0.09, 0.06, 0.045);   // paupières : demi-largeur, hauteur du haut et du bas, pente vers le museau ; teinte de leur peau
varying vec3 v_w; varying vec2 v_cov; varying float v_shell; varying float v_gloss; varying float v_sun_f; varying vec3 v_t; varying float v_tone; uniform float sheen = 0.8;
void vertex() {
	v_gloss = COLOR.r; v_shell = COLOR.g;
	v_t = TANGENT; v_tone = COLOR.b; v_w = VERTEX; v_cov = cover(v_w + vec3(0.0, 0.25, 0.0), loin(distance(v_w, g_cam)));
}
void fragment() {
#ifdef PANACHE
	if (!FRONT_FACING) NORMAL = -NORMAL; vec2 mec = texture(tex_hair, UV).rg; float lod = textureQueryLod(tex_hair, UV).x; vec4 c = vec4(mix(root_c, tip_c, smoothstep(0.05, 0.75, v_shell)) * mix(0.62, 1.42, mec.g), 1.0);
#elif defined(TOISON)
	if (!FRONT_FACING) NORMAL = -NORMAL; vec2 mec = texture(tex_hair, UV).rg; float lod = textureQueryLod(tex_hair, UV).x; vec4 c = texture(tex_c, UV2);
#else
	vec4 c = texture(tex_c, UV);
#endif
	vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float dist = distance(v_w, g_cam);
#ifdef PANACHE
	ALPHA = clamp((mec.r * (1.0 + 0.22 * lod) - 0.42) * 2.2 + 0.5, 0.0, 1.0) * smoothstep(1.02, 0.80, v_shell + 0.12 * mec.g); ALPHA_SCISSOR_THRESHOLD = 0.30; float root = mix(0.70, 1.0, v_shell);
#elif defined(TOISON)
	ALPHA = clamp((mec.r * (1.0 + 0.25 * lod) - 0.42) * 2.2 + 0.5, 0.0, 1.0) * smoothstep(1.02, 0.45, v_shell + 0.10 * mec.g); ALPHA_SCISSOR_THRESHOLD = 0.30; float root = mix(0.84, 1.06, smoothstep(0.0, 0.7, v_shell)) * mix(1.0 - 0.55 * bristle, 1.0 + 0.75 * bristle, mec.g) * mix(1.0 - 0.16 * bristle, 1.0 + 0.16 * bristle, v_tone);
	vec3 hs = cross(NORMAL, normalize((VIEW_MATRIX * vec4(v_t, 0.0)).xyz)); NORMAL = normalize(NORMAL + hs * (fract(mec.g * 7.3) - 0.5) * 0.7);
#else
	float root = mix(1.0, 0.78, clamp(c.a * 1.5, 0.0, 1.0));
#endif
	float q = texture(g_noise, UV * 3.0).r; vec3 alb = c.rgb * coat.rgb; float lum = dot(alb, vec3(0.3, 0.6, 0.1)); alb = mix(alb, vec3(lum) * vec3(1.02, 0.98, 0.90), coat.a) * root; alb *= mix(1.0, 0.62, wet * (0.6 + 0.4 * q)); float rough = mix(0.86, 0.60, wet), spec = mix(0.15, 0.34, wet);   // un pelage sec renvoie très peu : sinon un voile pâle couvre les robes sombres
	float eye = step(0.6, v_gloss), horn = step(0.1, v_gloss) * (1.0 - eye); alb = mix(alb, c.rgb, max(eye, horn)); float seen = eye; float bare = step(c.a, 0.02) * step(v_gloss, 0.05); rough = mix(rough, 0.42, bare); spec = mix(spec, 0.16, bare);   /* truffe humide, sabots */
	if (eye > 0.5) {
		vec2 e = (UV - vec2(0.985, 0.015)) / 0.012 * vec2(v_shell > 0.5 ? 1.0 : -1.0, -1.0); vec2 at = e; float ray = length(at), pup = length(at / slit), fib = texture(g_noise, vec2(atan(at.y, at.x) * 0.9, ray * 0.12)).r; alb = mix(vec3(0.004, 0.003, 0.004), iris_c * mix(0.55, 1.45, fib) * mix(1.25, 0.45, smoothstep(0.3, 0.85, ray)), smoothstep(0.92, 1.10, pup)); alb = mix(alb, vec3(0.012, 0.009, 0.008), smoothstep(0.76, 0.90, ray)); float cs = cos(lids.w), sn = sin(lids.w); e = vec2(cs * e.x - sn * e.y, sn * e.x + cs * e.y);   /* x vers le museau, y vers le haut */
		float x = e.x / lids.x, arc = 1.0 - x * x * mix(1.0, 0.86, step(0.0, x)), low = -lids.z * arc, top = mix(lids.y * arc, low, blink), d = min(top - e.y, e.y - low), soft = max(fwidth(e.y), 0.02);
		seen = smoothstep(-soft, soft, d); float rim = smoothstep(-0.20, -0.10, d); vec3 skin = mix(lid_c * (0.8 + 0.4 * q), vec3(0.012, 0.010, 0.009), rim);
		alb = mix(skin, alb * smoothstep(-0.05, 0.40, top - e.y), seen); rough = mix(0.75, 0.06, seen); spec = mix(0.25, 0.9, seen);
	} if (horn > 0.5) { rough = 0.5; spec = 0.45; }
	float g = v_w.y - ground(v_w.xz); float ao = mix(0.55, 1.0, smoothstep(-0.02, 0.30, g)) * mix(0.62, 1.0, smoothstep(-0.9, 0.35, wn.y));
	ALBEDO = alb; ROUGHNESS = rough; SPECULAR = spec; v_sun_f = sunlight(v_w, v_cov.r, dist); vec3 am = ambient(wn, v_cov.g); IRRADIANCE = vec4(am * ao, 1.0);
	vec3 rd = reflect(normalize(v_w - g_cam), wn); vec3 mir = mix(ambient(rd, v_cov.g) * 0.10, (g_sky * (0.25 + 0.8 * v_cov.g) + g_canopy) * 1.3, smoothstep(0.86, 0.97, rd.y)); RADIANCE = vec4(mix(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * ao, mir, seen), 1.0); 
	BACKLIGHT = vec3(0.0);
	MIST(v_w, v_cov.g);
}
float ggx(float ndh, float r) { float a = r * r; a *= a; float d = ndh * ndh * (a - 1.0) + 1.0; return a / (d * d); }
void light() {
	float s = calm(ATTENUATION, FRAGCOORD.xy) * v_sun_f * (v_gloss > 0.1 ? 1.0 : 0.58), w = v_gloss > 0.1 ? 0.0 : 0.22, nl = dot(NORMAL, LIGHT), ndl = max((nl + w) / (1.0 + w), 0.0); ndl *= mix(1.0, ndl, w);
	if (s > 0.0) {
		float nv = abs(dot(NORMAL, VIEW)), rim = pow(1.0 - nv, 2.5) * pow(max(dot(-LIGHT, VIEW), 0.0), 3.0) * step(v_gloss, 0.1); DIFFUSE_LIGHT += LIGHT_COLOR * ((ndl + 1.6 * rim) * s / PI);
#ifdef PANACHE
		DIFFUSE_LIGHT += LIGHT_COLOR * ((0.18 + 1.15 * pow(max(dot(-LIGHT, VIEW), 0.0), 4.0)) * v_shell * s / PI);   // les poils fins laissent passer la lumière : la queue s'allume à contre-jour
#endif
#ifdef TOISON
		{ vec3 h = normalize(LIGHT + VIEW), t = normalize((VIEW_MATRIX * vec4(v_t, 0.0)).xyz); float th = dot(t, h), sh = sqrt(max(1.0 - th * th, 0.0)), th2 = dot(normalize(t + NORMAL * 0.18), h); SPECULAR_LIGHT += LIGHT_COLOR * (sheen * s * smoothstep(-0.05, 0.35, nl) * (0.020 * pow(sh, 60.0) + 0.016 * pow(sqrt(max(1.0 - th2 * th2, 0.0)), 14.0)) / PI); }   /* lustre du poil : deux reflets allongés, en travers des mèches */
#endif
		if (nl > 0.0) { vec3 h = normalize(LIGHT + VIEW); float ldh = max(dot(LIGHT, h), 0.1), ndh = max(dot(NORMAL, h), 0.0), r = max(ROUGHNESS, 0.05); SPECULAR_LIGHT += LIGHT_COLOR * ((v_gloss > 0.1 ? 0.08 : 0.018) * SPECULAR_AMOUNT * ggx(ndh, r) * nl * s / (PI * ldh * ldh * (r * 4.0 + 2.0))); }
	}
}
