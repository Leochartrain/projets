shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Loge du pic noir : bourrelet de bois cicatrisé, puis un tunnel ovale ; l'intérieur est calculé le long du regard, l'écorce de l'arbre n'est pas percée.
#include "foret.gdshaderinc"
#include "lumiere.gdshaderinc"
uniform vec3 out_n; uniform vec2 oval; uniform float fresh = 1.0; uniform sampler2D bark_c : source_color, filter_linear_mipmap_anisotropic, repeat_enable; uniform vec3 tint = vec3(1.22, 1.40, 1.78);
varying vec3 v_w; varying vec2 v_cov; varying vec4 v_c;
void vertex() { v_w = VERTEX; v_c = COLOR; v_cov = cover(v_w + out_n * 0.25, smoothstep(30.0, 40.0, distance(v_w, g_cam))); }
void fragment() {
	vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float dist = distance(v_w, g_cam), q = texture(g_noise, vec2(UV.x * 9.0, UV.y * 1.3)).g, g = texture(g_noise, UV * 3.7 + 0.31).g; float ao = v_c.a, lit = 1.0;
	vec4 bc = texture(bark_c, UV / 1.1 + vec2(0.37, 0.21)); vec3 bark = bc.rgb * tint * (0.95 + 0.35 * g) * vec3(0.92, 1.0, 0.86); float far = length(UV / oval); // l'écorce reprend le dessus à une largeur de doigt du trou
	vec3 alb = mix(v_c.rgb * v_c.rgb * (0.50 + 0.40 * q + 0.30 * g), bark, smoothstep(1.10, 1.34, far + (g - 0.5) * 0.35)); ao *= mix(1.0, 0.45 + 0.55 * smoothstep(0.0, 0.7, bc.a), smoothstep(1.1, 1.4, far)) * 0.92;
	vec2 e = UV / (oval * (0.97 + 0.06 * g)); float r = dot(e, e);
	if (r < 1.0) {
		vec3 d = normalize(v_w - g_cam), side = vec3(-out_n.z, 0.0, out_n.x); vec3 l = vec3(dot(d, side), d.y, max(-dot(d, out_n), 0.05)); vec2 k = l.xy / oval; float a = max(dot(k, k), 1e-5), b = dot(e, k), t = (-b + sqrt(max(b * b - a * (r - 1.0), 0.0))) / a, deep = t * l.z;
		float wall = smoothstep(0.090, 0.055, deep); vec2 at = e + k * t; wn = normalize(-(side * at.x / oval.x + vec3(0.0, at.y / oval.y, 0.0)) * 0.05 + out_n * 0.35); NORMAL = normalize((VIEW_MATRIX * vec4(wn, 0.0)).xyz);
		alb = mix(vec3(0.020, 0.014, 0.010), mix(vec3(0.20, 0.145, 0.098), vec3(0.50, 0.335, 0.190), fresh) * (0.55 + 0.45 * q + 0.35 * g), wall); lit = exp(-deep * 34.0); ao = mix(0.035, 0.75 * exp(-deep * 19.0), wall);
	}
	ALBEDO = alb * mix(1.0, 0.72, g_season.w); ROUGHNESS = 0.9; SPECULAR = 0.2; v_sun_f = sunlight(v_w, v_cov.r, dist) * lit; IRRADIANCE = vec4(ambient(wn, v_cov.g) * ao, 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * ao, 1.0); MIST(v_w, v_cov.g);
}
