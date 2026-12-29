shader_type spatial;
render_mode cull_back, world_vertex_coords;
#define LITIERE
#include "foret.gdshaderinc"
#include "lumiere.gdshaderinc"
// Couches : 0 litière, 1 mousse et brindilles, 2 humus, 3 mousse, 4 sentier, 5 boue, 6 gravier, 7 neige, 8 vieille litière
uniform sampler2DArray sol_c : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray sol_n : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float skirt = 0.15; uniform bool fine = false; uniform sampler2D ants_map : filter_linear, repeat_disable; uniform vec4 ants_box = vec4(0.0);
const float SCALE[9] = float[9](0.88, 0.50, 0.55, 0.55, 0.55, 0.36, 0.6, 0.4, 0.45);
// Par couche : rugosité moyenne, et part du soleil (les creux sont déjà assombris dans la couleur).
const float ROUGH[9] = float[9](0.80, 0.93, 0.92, 0.93, 0.76, 0.52, 0.83, 0.80, 0.58); const float LIT[9] = float[9](0.80, 0.85, 0.80, 0.85, 0.85, 0.82, 0.85, 0.98, 0.82);
varying vec3 v_w; varying vec2 v_cov;
void vertex() {
	vec3 w = VERTEX; w.y = ground(w.xz) - COLOR.r * skirt;
	if (fine) { float d = distance(w, g_cam); vec4 a = textureLod(g_map_a, site_uv(w.xz) + 0.5 / 1024.0, 0.0); float h = mix(textureLod(sol_c, vec3(w.xz * SCALE[0], 0.0), 2.5).a, textureLod(sol_c, vec3(w.xz * SCALE[4], 4.0), 3.0).a * 0.5, a.r); w.y += (h - 0.55) * 0.035 * smoothstep(8.0, 5.0, d); }
	v_w = w; v_cov = cover(w + vec3(0.0, 0.7, 0.0), loin(distance(w, g_cam))); VERTEX = w; NORMAL = vec3(0.0, 1.0, 0.0);
}
// Ombre des feuilles mortes les unes sur les autres : le soleil est bas, on regarde si la voisine dépasse.
float cast(float h, vec2 u, vec2 to, float layer, vec2 dx, vec2 dy) { float e = g_to_sun.y / 0.055; dx *= 2.0; dy *= 2.0; return smoothstep(0.0, 0.16, max(textureGrad(sol_c, vec3(u + to * 0.014, layer), dx, dy).a - h - 0.014 * e, textureGrad(sol_c, vec3(u + to * 0.038, layer), dx, dy).a - h - 0.038 * e)); }
void pick(vec2 xz, float layer, float mixer, float lit, out vec4 c, out vec4 n, out float shade) {
	// deux orientations mêlées pour casser la répétition
	vec2 dx = dFdx(xz), dy = dFdy(xz); float s = SCALE[int(layer)]; vec2 to = normalize(g_to_sun.xz); shade = 0.0; c = vec4(0.0); n = vec4(0.5); // une seule orientation visible : une seule lecture
	if (mixer < 0.98) { vec2 u = xz * s; c = textureGrad(sol_c, vec3(u, layer), dx * s, dy * s); n = textureGrad(sol_n, vec3(u, layer), dx * s, dy * s); if (lit > 0.0) shade = cast(c.a, u, to * s, layer, dx * s, dy * s); }
	if (mixer > 0.02) { mat2 r = mat2(vec2(0.76, 0.65), vec2(-0.65, 0.76)); float s2 = s * 0.83; vec2 v = r * xz * s2 + 0.37; vec4 c2 = textureGrad(sol_c, vec3(v, layer), r * dx * s2, r * dy * s2), n2 = textureGrad(sol_n, vec3(v, layer), r * dx * s2, r * dy * s2); vec2 nn = (n2.rg * 2.0 - 1.0); nn.y = -nn.y; nn = transpose(r) * nn; nn.y = -nn.y; n2.rg = nn * 0.5 + 0.5; float k = mixer < 0.98 ? smoothstep(0.4, 0.6, mixer + (c2.a - c.a) * 0.5) : 1.0; if (lit > 0.0) shade = mix(shade, cast(c2.a, v, r * to * s2, layer, r * dx * s2, r * dy * s2), k); c = mix(c, c2, k); n = mix(n, n2, k); }
}
void fragment() {
	vec2 xz = v_w.xz; float dist = distance(v_w, g_cam); vec2 su = site_uv(xz) + 0.5 / 1024.0; vec4 a = texture(g_map_a, su), b = texture(g_map_b, su); vec4 q = texture(g_noise, xz / 9.0), q2 = texture(g_noise, xz / 37.0 + 0.31);
	float w[9]; w[4] = a.r * (0.92 - a.g * 0.7); w[5] = a.g * 1.0; w[6] = b.a * 1.4; w[3] = a.b * 1.0; w[2] = max(b.b * 0.85, a.r * (1.0 - a.r) * 2.6); w[1] = smoothstep(0.52, 0.72, q2.r + (q.g - 0.5) * 0.5) * 0.66; w[0] = 0.40 + 0.34 * smoothstep(0.35, 0.65, q.r); w[8] = 0.74 - 0.34 * smoothstep(0.35, 0.65, q.r); w[7] = 0.0;
	w[7] = g_season.z * 1.6 * smoothstep(0.02, 0.10, v_cov.g + (q.r - 0.5) * 0.14) * (1.0 - b.a);
	// pistes des fourmis : une bande étroite balayée jusqu'à la terre ; les feuilles les plus épaisses en recouvrent le bord
	vec2 au = (xz - ants_box.xy) * ants_box.z; if (dist < 26.0 && ants_box.z > 0.0 && min(au.x, au.y) > 0.0 && max(au.x, au.y) < 1.0) { float ad = textureLod(ants_map, au, 0.0).r * 0.25; if (ad < 0.12) { vec4 n3 = textureLod(g_noise, xz * 0.7, 1.0); float aw = mix(0.018, 0.046, smoothstep(0.30, 0.66, n3.r)); w[4] = max(w[4], 1.35 * smoothstep(aw + 0.022, aw - 0.014, ad + (n3.b - 0.5) * 0.030) * (1.0 - g_season.z) * smoothstep(26.0, 18.0, dist)); } }
	for (int i = 0; i < 9; i++) w[i] += (q.g - 0.5) * (i < 3 ? 0.25 : 0.12) * float(1 - 2 * (i & 1));
	int i1 = 0, i2 = 1; float m1 = -1.0, m2 = -1.0; for (int i = 0; i < 9; i++) { if (w[i] > m1) { m2 = m1; i2 = i1; m1 = w[i]; i1 = i; } else if (w[i] > m2) { m2 = w[i]; i2 = i; } }
	float mixer = smoothstep(0.42, 0.58, texture(g_noise, xz / 23.0 + 0.7).g); float sun = sunlight(v_w, v_cov.r, dist), near = step(0.01, sun) * smoothstep(16.0, 9.0, dist), dark; vec4 c1, n1; pick(xz, float(i1), mixer, near, c1, n1, dark); vec4 c = c1, n = n1; float k = m1 - m2; int top = i1; float kk = 1.0;
	if (k < 0.3) { vec4 c2, n2; float dark2; pick(xz, float(i2), 0.0, near, c2, n2, dark2); float e = clamp(0.5 + (k * 1.7 + (c1.a - c2.a) * 0.75) * 1.6, 0.0, 1.0); kk = e; dark = mix(dark2, dark, e); c = mix(c2, c1, e); n = mix(n2, n1, e); }
	vec3 alb = c.rgb; float lit = (i1 == 0 || i1 == 8 ? kk : 0.0) + (i2 == 0 || i2 == 8 ? 1.0 - kk : 0.0); alb *= mix(vec3(1.0), mix(vec3(1.05, 0.97, 0.90), vec3(0.98, 1.0, 0.97), b.r) * mix(1.05, 0.82, smoothstep(0.35, 0.7, q2.g)), lit); alb = mix(alb, alb * mix(vec3(1.34, 1.02, 0.60), vec3(1.40, 1.22, 0.66), smoothstep(0.38, 0.62, q2.r * 0.6 + q.g * 0.4)), lit * g_season.y * (1.0 - g_season.z) * 0.9); alb = mix(alb, vec3(dot(alb, vec3(0.3, 0.59, 0.11))) * vec3(1.04, 1.0, 0.95), 0.26 * (1.0 - 0.6 * g_season.y));
	// plantes basses : ombre à leur pied, et leur couleur quand elles sont trop loin pour être dessinées
	vec4 g = texture(g_map_c, site_uv(xz)); float leafy = clamp(g.r * 1.1 + g.g * 0.8 + g.b, 0.0, 1.0) * (1.0 - g_season.z); float live = smoothstep(0.3, 0.6, g_season.x) * (1.0 - g_season.y);
	float grain = texture(g_noise, xz * 0.9).b, grain2 = texture(g_noise, xz * 0.21).g; float carpet = smoothstep(12.0, 42.0, dist) * live; float bl = smoothstep(0.75, 0.25, grain + 0.35 - g.r * 0.95) * g.r * (g_season.x < 0.9 ? 1.0 : 0.0), gr = smoothstep(0.7, 0.3, grain2 + 0.45 - g.g - g.b) * max(max(g.g, g.b), g.r * 0.8);
	alb = mix(alb, vec3(0.055, 0.105, 0.028) * (0.6 + 0.9 * grain), gr * carpet * 0.85); /* touffes : creux verts et sombres entre les hampes, sinon la nappe paraît peinte */ float tuft = smoothstep(0.36, 0.64, texture(g_noise, xz * 1.7, -0.8).b * 0.5 + texture(g_noise, xz * 0.55 + 0.3, -0.8).g * 0.5), patch_ = texture(g_noise, xz * 0.11 + 0.6).g;
	alb = mix(alb, mix(vec3(0.022, 0.044, 0.014), mix(vec3(0.095, 0.070, 0.190), vec3(0.135, 0.085, 0.255), grain), tuft * (0.55 + 0.45 * smoothstep(0.3, 0.6, patch_))), bl * carpet * 0.85);
	alb *= 0.80 + 0.4 * q.r; float wet = clamp(g_season.w * 0.7 + b.g * 0.5 + a.g * 0.6, 0.0, 1.0); if (top == 7) wet = 0.0; alb *= mix(1.0, 0.58, wet); float rough = mix(0.62, 1.0, mix(ROUGH[i2], ROUGH[i1], kk)) * mix(1.0, 0.70, wet); float pool = smoothstep(0.62, 0.95, a.g * wet * 1.5 + (0.42 - c.a) * 0.9) * a.g; rough = mix(rough, 0.16, pool); alb *= 1.0 - 0.45 * pool; float mudk = (i1 == 5 ? kk : 0.0) + (i2 == 5 ? 1.0 - kk : 0.0); alb = mix(alb, alb * vec3(0.95, 0.78, 0.60), mudk);
	vec3 gn = ground_normal(xz, 0.25), t = normalize(vec3(gn.y, -gn.x, 0.0)), bt = cross(gn, t) ; vec2 nn = (n.rg * 2.0 - 1.0) * mix(1.05, 0.9, smoothstep(5.0, 30.0, dist)) * (1.0 - 0.62 * mudk) * (1.0 - pool); vec3 wn = normalize(gn + t * nn.x + bt * nn.y * 1.0);
	NORMAL = normalize((VIEW_MATRIX * vec4(wn, 0.0)).xyz); ALBEDO = alb; ROUGHNESS = clamp(rough, 0.2, 1.0); SPECULAR = 0.38;
	float ao = a.a * mix(1.0, 0.45 + 0.75 * c.a, 0.8) * (1.0 - 0.42 * leafy * live * (1.0 - carpet)); v_sun_f = sun * mix(1.0, 0.55 + 0.6 * c.a, 0.7) * (1.0 - 0.88 * dark * near) * mix(LIT[i2], LIT[i1], kk); v_fill = sun * vec2(0.055, 0.30 * lit * smoothstep(0.35, 0.85, c.a)) * (1.0 - g_season.z); IRRADIANCE = vec4(ambient(wn, v_cov.g) * ao, 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g * mix(1.0, 0.30, max(pool, a.g))) * ao * mix(1.0, 0.45, max(pool, a.g)), 1.0); MIST(v_w, v_cov.g);
}
