// Ce qui flotte : poussières et pollens, neige, moucherons. Aucun objet n'est simulé un par un, le shader les déplace autour du promeneur.
render_mode cull_disabled, depth_draw_never, world_vertex_coords, blend_mix;
#include "foret.gdshaderinc"
uniform float box = 9.0; uniform float size = 0.0016; uniform vec3 fall = vec3(0.0, -0.02, 0.0); uniform float carry = 0.25; uniform float body = 0.5; uniform vec3 center = vec3(0.0); uniform vec3 tone = vec3(1.0);
varying float v_a; varying vec2 v_q; varying float v_s; varying vec3 v_l;
vec3 rnd(float i) { return fract(sin(vec3(i * 12.9898, i * 78.233, i * 37.719)) * 43758.5453); }
void vertex() {
	float id = float(INSTANCE_ID) + 1.0, t = g_wind.w; vec3 r = rnd(id), r2 = rnd(id + 517.3), p; vec2 q = VERTEX.xy * 2.0; v_q = q;
#ifdef MOUCHERON
	// Danse d'un essaim : montées lentes, chutes brusques, chacun à son rythme.
	float s0 = 1.1 + 1.6 * r.x, y = fract(t * 0.21 * s0 + r.y); y = y < 0.7 ? y / 0.7 : (1.0 - y) / 0.3;
	p = center + vec3((r.x - 0.5) * 0.9, (r.y - 0.5) * 0.5 + (y - 0.5) * 0.45, (r.z - 0.5) * 0.9) + 0.10 * vec3(sin(t * (2.1 + 3.0 * r2.x) + r.z * 40.0), 0.6 * sin(t * (3.7 + 2.0 * r2.y) + r.x * 31.0), cos(t * (1.9 + 3.0 * r2.z) + r.y * 53.0)) + 0.02 * vec3(sin(t * 13.0 + r.x * 90.0), sin(t * 15.0 + r.y * 70.0), sin(t * 12.0 + r.z * 80.0));
	p.xz += g_wind.xy * g_wind.z * 0.35 * sin(t * 0.8 + center.x); 
#else
	vec3 drift = vec3(g_wind.x, 0.0, g_wind.y) * g_wind.z * carry * t + fall * t * (0.55 + 0.9 * r2.x);
	p = r * box * 7.0 + drift + 0.16 * vec3(sin(t * 0.31 + r.y * 40.0), sin(t * 0.23 + r.z * 50.0), cos(t * 0.27 + r.x * 60.0)); p = mod(p - g_cam, box) - box * 0.5 + g_cam;
#endif
	float d = distance(p, g_cam); vec3 f = (p - g_cam) / max(d, 0.01), rt = normalize(cross(f, vec3(0.0, 1.0, 0.0))), up = cross(rt, f); float px = 2.0 * d / abs(PROJECTION_MATRIX[1][1] * VIEWPORT_SIZE.y);
	float own = size * (0.5 + 1.3 * r2.y * r2.y), blur = max(0.0, 0.9 - d) * 0.0045, s = max(own + blur, px * 1.25); v_a = min(1.0, own * own / (s * s) * 2.2) * smoothstep(0.18, 0.40, d);
#ifndef MOUCHERON
	v_a *= smoothstep(box * 0.5, box * 0.36, d);
#endif
	vec2 c = cover(p, 1.0); v_s = flecks(p, c.r, 0.0); v_l = ambient(vec3(0.0, 1.0, 0.0), c.g) * body * tone; float m = max(dot(f, g_to_sun), 0.0); 
#ifdef NEIGE
	v_s *= 0.60 + 1.6 * pow(m, 4.0) + 4.0 * pow(m, 40.0); // un flocon renvoie la lumière de tous les côtés
#else
	v_s *= 0.10 + 1.6 * pow(m, 4.0) + 5.0 * pow(m, 40.0);
#endif
	bool gone = v_a < 0.004 || p.y < ground(p.xz) + 0.01;
#ifndef NEIGE
	gone = gone || v_s < 0.02 && body < 0.05;
#endif
	VERTEX = gone ? vec3(1e6) : p + (rt * q.x + up * q.y) * s; NORMAL = -f;
}
void fragment() { float k = dot(v_q, v_q); if (k > 1.0) discard; ALBEDO = tone; ALPHA = v_a * (1.0 - k * k); SPECULAR = 0.0; ROUGHNESS = 1.0; IRRADIANCE = vec4(0.0, 0.0, 0.0, 1.0); RADIANCE = vec4(0.0, 0.0, 0.0, 1.0); EMISSION = v_l; }
void light() { DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * v_s; }
