shader_type spatial;
render_mode cull_back, world_vertex_coords;
#include "foret.gdshaderinc"
#include "lumiere.gdshaderinc"
uniform sampler2D tex_c : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_n : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D moss_c : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D moss_n : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 tint = vec3(1.0); uniform vec3 high = vec3(1.0); uniform float high_from = 99.0; uniform float relief = 1.0; uniform float mossy = 1.0; uniform float gloss = 1.0; uniform vec3 deep = vec3(0.0, 1.0, 2.0); /* profondeur des crevasses, largeur et hauteur du motif, en mètres */ uniform float smooth_bark = 0.0;
varying vec3 v_w; varying vec3 v_l; varying flat vec4 v_i; varying vec2 v_cov; varying vec3 v_on; varying float v_thin; varying float v_fine; varying vec2 v_dead;
void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz, w = VERTEX; v_i = INSTANCE_CUSTOM; v_l = (w - root) / max(v_i.z, 0.01);
	v_dead = COLOR.ba; v_thin = clamp(COLOR.r * 3.0, 0.0, 1.0); if (g_season.z > 0.01) { float lump = textureLod(g_noise, v_l.xz * 1.7 + v_l.y * 0.9, 0.0).g; w.y += g_season.z * v_thin * max(0.0, NORMAL.y) * mix(0.0015, 0.016, clamp((COLOR.a - 0.5) * 11.0, 0.0, 1.0)) * smoothstep(0.30, 0.62, lump); } w += wind(w, root, COLOR.r, COLOR.g, COLOR.r * 1.2); v_w = w; v_on = normalize(NORMAL);
	float d = distance(w, g_cam), rad = (COLOR.a - 0.5) * 0.1333;
	float px = 2.0 * d / abs(PROJECTION_MATRIX[1][1] * VIEWPORT_SIZE.y); if (rad > 0.0 && rad < 0.0385) { float wide = max(rad, min(px * 0.58, rad * 1.9 + 0.001)); w += NORMAL * (wide - rad); rad = wide; } // moins d'un pixel de large, une branche se casserait en pointillés
	v_fine = COLOR.a > 0.9 ? 0.0 : 1.0 - smoothstep(1.4, 3.4, 2.0 * rad / px);
	v_cov = cover(w + v_on * 0.8, loin(d)); VERTEX = w;
}
void fragment() {
	float dist = distance(v_w, g_cam); vec2 uv = vec2(UV.x, -UV.y) + vec2(v_i.x * 7.3, v_i.y * 3.1), ux = dFdx(uv), uy = dFdy(uv); // la photo a sa tête en haut
	if (deep.x > 0.0 && dist < 5.5 && v_dead.x < 0.01) { // de près, le regard descend dans les crevasses
		vec3 vt = vec3(dot(VIEW, TANGENT), dot(VIEW, BINORMAL), max(dot(VIEW, NORMAL), 0.34)); vec2 st = vec2(-vt.x, vt.y) / vt.z * deep.x * smoothstep(5.5, 3.2, dist) / deep.yz / 8.0; float z = 0.0, h = 1.0 - textureGrad(tex_c, uv, ux, uy).a, zp = 0.0, hp = h;
		for (int i = 0; i < 8; i++) { if (z >= h) break; zp = z; hp = h; z += 0.125; uv += st; h = 1.0 - textureGrad(tex_c, uv, ux, uy).a; }
		float a = hp - zp, b = z - h; if (z > 0.0) uv -= st * clamp(b / max(a + b, 1e-3), 0.0, 1.0);
	}
	vec4 c = textureGrad(tex_c, uv, ux, uy), n = textureGrad(tex_n, uv, ux, uy);
	float mossy_ = mossy; vec3 nm = vec3(n.rg * 2.0 - 1.0, 1.0); nm.xy *= relief; float big = texture(g_noise, v_l.xy * vec2(0.11, 0.045) + v_l.zy * 0.05 + v_i.xy).r, mid = texture(g_noise, vec2(v_l.x + v_l.z, v_l.y * 0.7) * 0.45 + v_i.yx).g;
	vec2 run = vec2(UV.x, UV.y * 0.09) + v_i.yx; vec4 coul = texture(g_noise, run); float stem = texture(g_noise, vec2(UV.x * 3.0, UV.y * 0.31) + v_i.xy).g; // coulées de pluie : longues, verticales, et raccordées tout autour du tronc
	vec3 alb = c.rgb * tint * (0.74 + 0.52 * big) * (0.86 + 0.28 * v_i.x); alb *= mix(1.0, 0.50 + 0.22 * stem, smoothstep(0.60, 0.80, coul.r + (stem - 0.5) * 0.22 + (0.5 - c.a) * 0.12) * (0.45 + 0.55 * smooth_bark));
	float up = smoothstep(high_from, high_from + 5.0, v_l.y + big * 5.0); alb = mix(alb, high * (0.5 + 0.8 * c.a) * (0.8 + 0.4 * mid), up);
	float rough = 0.96 * gloss;
	if (v_dead.x > 0.01) { // branche morte : l'écorce tombe par plaques, le bois nu devient gris argenté et se fend dans le sens du fil ; cassé, il reste clair
		float fil = texture(g_noise, vec2(UV.x * 2.6, UV.y * 0.16) + v_i.xy).r * 0.55 + texture(g_noise, vec2(UV.x * 9.0, UV.y * 0.55) + v_i.yx).g * 0.45, slit = smoothstep(0.40, 0.33, fil); float peel = smoothstep(0.44, 0.52, v_dead.x * 0.75 + (texture(g_noise, UV * vec2(0.55, 0.28) + v_i.yx).r - 0.5) * 1.5 + 0.02);
		vec3 grey = mix(vec3(0.165, 0.146, 0.122), vec3(0.305, 0.282, 0.248), fil) * (0.75 + 0.5 * mid) * mix(1.0, 0.30, slit); grey = mix(grey, vec3(0.42, 0.30, 0.175) * (0.45 + 0.9 * fil), step(v_dead.y, 0.4)); alb = mix(alb, grey, peel); nm = mix(nm, vec3((fil - 0.5) * 2.2, 0.0, 1.0), peel); rough = mix(rough, 0.86, peel); mossy_ = mix(mossy_, mossy_ * 0.72, peel);
	}
	// mousse : au pied, face nord et sur le dessus des branches et des racines
	vec3 wn = normalize(v_on); float foot = exp(-max(0.0, v_l.y) * (1.1 + 1.6 * (1.0 - v_i.y))), side = 0.5 - 0.5 * wn.z * -1.0; side = 0.5 + 0.5 * dot(wn, normalize(vec3(-0.35, 0.55, -0.75)));
	float lush = foot * 1.15 + (side - 0.5) * 0.62 + (coul.g - 0.5) * 1.15 + (stem - 0.5) * 0.45 + v_i.y * 0.25 - 0.40 + 0.35 * exp(-max(0.0, v_l.y) * 0.22) * side, fine_ = texture(g_noise, vec2(UV.x * 11.0, UV.y * 5.3) + v_i.xy).b;
	float film = smoothstep(-0.18, 0.40, lush * mossy_ + (fine_ - 0.5) * 0.30) * step(v_dead.x, 0.01); alb = mix(alb, alb * vec3(0.84, 0.95, 0.60), film * 0.62); // voile d'algues vertes, puis mousse vraie
	float m = lush * mossy_ + (fine_ - 0.5) * 0.24 + (mid - 0.5) * 0.35 + (0.72 - c.a) * 0.28;
	if (m > 0.0) { vec2 mu = vec2(UV.x, UV.y * deep.z / deep.y) * 3.0; vec4 mc = texture(moss_c, mu), mn = texture(moss_n, mu); m = smoothstep(0.28, 0.47, m + (mc.a - 0.5) * 0.62); alb = mix(alb, mix(mc.rgb, vec3(dot(mc.rgb, vec3(0.3, 0.6, 0.1))), 0.38) * vec3(0.92, 0.88, 0.60) * (0.55 + 0.7 * mid), m); nm = mix(nm, vec3(mn.rg * 2.0 - 1.0, 1.0) * vec3(1.2, 1.2, 1.0), m); rough = mix(rough, 0.95, m); }
	// terre et humidité au ras du sol
	float dirt = smoothstep(0.22, -0.05, v_l.y + (mid - 0.5) * 0.35); alb = mix(alb, vec3(0.105, 0.078, 0.048) * (0.6 + 0.8 * c.a), dirt * 0.55);
	float sno = 0.0, rise = 0.0; if (g_season.z > 0.01) {   // sur le dessus des branches, plaquée du côté du vent, amassée au pied
		float fine = mix(texture(g_noise, v_w.xz * 1.9 + v_w.y * 0.7).r * 0.6 + texture(g_noise, v_w.zy * 7.3 + v_w.x * 3.0).g * 0.4, 0.5, smoothstep(12.0, 35.0, dist)), h = v_w.y - ground(v_w.xz);
		float lump = texture(g_noise, v_l.xz * 1.7 + v_l.y * 0.9).g; // la neige tient par paquets sur le dessus des branches ; dessous, le bois reste nu
		sno = smoothstep(0.62 - 0.52 * v_thin, 0.84 - 0.46 * v_thin, wn.y + (fine - 0.5) * 0.9 + (0.5 - c.a) * 0.35 + (smoothstep(0.30, 0.62, lump) - 0.75) * 0.9 * v_thin);
		float bank = 0.055 + 0.13 * texture(g_noise, v_w.xz * 0.55).g + 0.10 * max(0.0, wn.y), drift = smoothstep(bank, bank - 0.055, h + (fine - 0.5) * 0.09) * step(h, 0.6); sno = mix(sno, 0.46 * v_thin, v_fine); sno = max(sno, drift); rise = drift * g_season.z;
		sno = max(sno, smoothstep(0.80, 0.98, mid * 0.45 + 0.42 * dot(wn, vec3(-g_wind.x, 0.1, -g_wind.y)) + 0.45 * (1.0 - c.a) * texture(g_noise, vec2(v_l.x + v_l.z, v_l.y * 0.4) * 2.3).b) * 0.85) * g_season.z; alb = mix(alb, vec3(0.80, 0.83, 0.88) * (0.84 + 0.28 * fine), sno); rough = mix(rough, 0.7, sno); if (rise > 0.0) alb = mix(alb, vec3(0.742, 0.739, 0.758) * (0.80 + 0.4 * texture(g_noise, v_w.xz / 9.0).r) * (0.86 + 0.28 * texture(g_noise, vec2(v_w.x + v_w.z, v_w.y * 1.6) * 1.7).b), rise); }
	alb *= mix(1.0, 0.72, g_season.w * (1.0 - sno)); rough = mix(rough, rough * 0.72, g_season.w * (1.0 - sno));
	if (rise > 0.0) { wn = normalize(mix(wn, vec3(0.0, 1.0, 0.0), 0.85 * rise)); nm = mix(nm, vec3(0.0, 0.0, 1.0), rise); NORMAL = normalize(mix(NORMAL, (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz, 0.8 * rise)); } // au pied, la congère prend la lumière du sol
	ALBEDO = alb; ROUGHNESS = clamp(rough, 0.3, 1.0); NORMAL_MAP = vec3(nm.xy * 0.5 + 0.5, 1.0); NORMAL_MAP_DEPTH = 1.0; SPECULAR = 0.35;
	float ao = mix((0.62 + 0.38 * smoothstep(-0.1, 0.6, v_l.y)) * (0.58 + 0.42 * smoothstep(0.0, 0.7, c.a)), mix(0.82, 0.68 * texture(g_map_a, site_uv(v_w.xz)).a, rise), max(rise, sno * 0.5)); // même blanc que la neige du sol, ombre du tronc comprise
	v_sun_f = sunlight(v_w, v_cov.r, dist) * (0.68 + 0.42 * c.a); IRRADIANCE = vec4(ambient(wn, v_cov.g) * ao * 1.18, 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g * 0.6) * ao, 1.0); MIST(v_w, v_cov.g);
}
