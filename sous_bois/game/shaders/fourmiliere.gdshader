shader_type spatial;
render_mode cull_back, world_vertex_coords;
// Dôme d'aiguilles : la texture est projetée selon trois axes pour ne pas s'étirer sur les pentes. COLOR.r : distance au centre divisée par deux (0,5 au bord), COLOR.a : creux ; UV2.x : bosses du sol sous le pied du tas.
#include "foret.gdshaderinc"
#include "lumiere.gdshaderinc"
uniform sampler2D tex_c : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D tex_n : filter_linear_mipmap_anisotropic, repeat_enable; uniform vec4 holes[24]; uniform int hole_n = 0;
varying vec3 v_w; varying vec3 v_n; varying vec2 v_cov; varying vec4 v_c; const float S = 2.0;
void vertex() { float d = distance(VERTEX, g_cam); VERTEX.y += UV2.x * smoothstep(8.0, 5.0, d) + (0.0012 + 0.0008 * d) * smoothstep(0.50, 0.58, COLOR.r); v_w = VERTEX; v_n = NORMAL; v_c = COLOR; v_cov = cover(v_w + vec3(0.0, 0.3, 0.0), loin(d)); }
void fragment() {
	vec3 n0 = normalize(v_n), k = pow(abs(n0), vec3(4.0)); float dist = distance(v_w, g_cam), u = v_c.r * 2.0; vec2 ux = v_w.zy * S + 0.21, uy = vec2(v_w.x * 0.8 - v_w.z * 0.6, v_w.x * 0.6 + v_w.z * 0.8) * S, uz = v_w.xy * S + 0.57;
	vec4 cx = texture(tex_c, ux), cy = texture(tex_c, uy), cz = texture(tex_c, uz), nx = texture(tex_n, ux), ny = texture(tex_n, uy), nz = texture(tex_n, uz); k *= vec3(0.25) + vec3(cx.a, cy.a, cz.a); k /= k.x + k.y + k.z; vec4 c = cx * k.x + cy * k.y + cz * k.z;
	float q = texture(g_noise, v_w.xz * 0.9 + v_w.y * 0.5).g, q2 = texture(g_noise, v_w.xz * 3.1 + v_w.y * 1.7).b, high = 0.5 + (c.a - 0.52) * (1.0 + 0.55 * textureQueryLod(tex_c, uy).x);
	// au-delà du pied, le tas s'éclaircit : seules les aiguilles du dessus restent, éparses sur les feuilles mortes
	if (high < smoothstep(1.00, 1.52, u + (q - 0.5) * 0.45 + (q2 - 0.5) * 0.25) + smoothstep(6.0, 12.0, dist) * smoothstep(1.0, 1.2, u)) discard;
	vec2 tx = nx.rg * 2.0 - 1.0, ty = ny.rg * 2.0 - 1.0, tz = nz.rg * 2.0 - 1.0; vec3 wn = normalize(vec3(n0.x, n0.y - tx.y, n0.z + tx.x) * k.x + vec3(n0.x + ty.x * 0.8 - ty.y * 0.6, n0.y, n0.z - ty.x * 0.6 - ty.y * 0.8) * k.y + vec3(n0.x + tz.x, n0.y - tz.y, n0.z) * k.z); float rough = 0.62, ao = mix(0.55, 1.12, c.a);
	vec3 alb = c.rgb; alb = mix(alb, vec3(dot(alb, vec3(0.3, 0.59, 0.11))) * vec3(1.06, 1.0, 0.92), 0.30 + 0.30 * smoothstep(0.40, 0.70, q)) * mix(0.72, 1.10, q2) * mix(1.0, 0.74, smoothstep(0.70, 1.05, u));
	float dark = 1.0, lip = 0.0; for (int i = 0; i < hole_n; i++) { vec3 o = v_w - holes[i].xyz; float d = length(o) / holes[i].w; dark = min(dark, smoothstep(0.60, 1.15, d + (q2 - 0.5) * 0.5 + (c.a - 0.5) * 0.9)); lip = max(lip, smoothstep(3.2, 1.2, d)); } alb *= mix(1.0, 0.72, lip * dark); alb *= mix(0.05, 1.0, dark); ao *= mix(0.10, 1.0, dark) * mix(1.0, 0.75, lip);
	float wet = g_season.w * 0.7; alb *= mix(1.0, 0.64, wet); rough = mix(0.45, 1.0, rough) * mix(1.0, 0.85, wet); float sno = g_season.z * smoothstep(0.25, 0.60, wn.y + (q - 0.5) * 0.35 + (c.a - 0.5) * 0.25); alb = mix(alb, vec3(0.80, 0.83, 0.88), sno); ao = mix(ao, 1.0, sno * 0.6);
	NORMAL = normalize((VIEW_MATRIX * vec4(wn, 0.0)).xyz); ALBEDO = alb; ROUGHNESS = rough; SPECULAR = 0.30; ao *= v_c.a; v_sun_f = sunlight(v_w, v_cov.r, dist) * mix(0.55, 1.10, c.a) * v_c.a * mix(0.15, 1.0, dark); IRRADIANCE = vec4(ambient(wn, v_cov.g) * ao, 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * ao, 1.0); MIST(v_w, v_cov.g);
}
