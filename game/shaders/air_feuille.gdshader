shader_type spatial;
render_mode cull_disabled, depth_draw_opaque, world_vertex_coords, alpha_to_coverage;
// Feuilles qui tombent : chacune quitte la cime, vrille, se pose, reste un moment, puis une autre part ailleurs.
#include "foret.gdshaderinc"
#include "feuille.gdshaderinc"
uniform sampler2D tex_c : source_color, filter_linear_mipmap_anisotropic, repeat_disable; uniform float box = 26.0; uniform float size = 0.06; uniform vec3 tone_a = vec3(1.0); uniform vec3 tone_b = vec3(1.0); uniform float heavy = 1.0;
varying vec3 v_w; varying vec2 v_cov; varying vec3 v_c;
vec3 rnd(float i) { return fract(sin(vec3(i * 12.9898, i * 78.233, i * 37.719)) * 43758.5453); }
mat3 turn(vec3 a, float k) { float s = sin(k), c = cos(k), o = 1.0 - c; return mat3(vec3(o * a.x * a.x + c, o * a.x * a.y + a.z * s, o * a.x * a.z - a.y * s), vec3(o * a.x * a.y - a.z * s, o * a.y * a.y + c, o * a.y * a.z + a.x * s), vec3(o * a.x * a.z + a.y * s, o * a.y * a.z - a.x * s, o * a.z * a.z + c)); }
void vertex() {
	float id = float(INSTANCE_ID) + 1.0, t = g_wind.w; vec3 r = rnd(id); float life = 26.0 + 22.0 * r.x, k = t / life + r.y, cyc = floor(k), ph = k - cyc; vec3 q = rnd(id * 1.37 + mod(cyc, 97.0) * 7.7), q2 = rnd(id * 2.11 + mod(cyc, 89.0) * 3.3);
	vec2 at = mod(q.xy * box * 5.0 - g_cam.xz, box) - box * 0.5 + g_cam.xz; float high = 8.0 + 9.0 * q.z, v = (0.75 + 0.55 * q2.x) * heavy, s = ph * life, y = high - v * s, lay = smoothstep(0.25, -0.02, y), sw = 0.9 + 0.8 * q2.y;
	float amp = 0.32 * (1.0 - lay) * (0.5 + q2.z); vec2 side = vec2(cos(q2.y * 6.28), sin(q2.y * 6.28)); at += side * amp * sin(s * sw * 2.2) + g_wind.xy * g_wind.z * 0.9 * min(s, high / v) * (0.6 + 0.8 * gust(at));
	float g = ground(at); vec3 n = ground_normal(at, 0.3), p = vec3(at.x, g + max(y, 0.0) + 0.012, at.y); vec3 axis = normalize(vec3(side.x, 0.25 * (q.x - 0.5), side.y)); float spin = min(s, high / v) * (2.2 + 4.5 * q2.x) * (q.y > 0.5 ? 1.0 : -1.0) + 0.9 * sin(s * sw * 2.2);
	mat3 m = turn(axis, mix(spin, round(spin / PI) * PI, lay)) * turn(vec3(0.0, 1.0, 0.0), q.x * 6.28 + s * 0.3 * (1.0 - lay)); vec3 o = VERTEX, nn = m * vec3(0.0, 1.0, 0.0); nn = normalize(mix(nn, n * sign(nn.y + 0.001), lay * 0.8));
	float d = distance(p, g_cam), show = smoothstep(box * 0.5, box * 0.44, max(abs(at.x - g_cam.x), abs(at.y - g_cam.z))) * smoothstep(0.0, 0.02, ph) * smoothstep(1.0, 0.985, ph); o = m * (o * size * (0.7 + 0.6 * r.z) * show); o.y = mix(o.y, -dot(o.xz, n.xz) / n.y, lay * 0.9); vec3 w = p + o; if (show < 0.01) w = vec3(1e6);
	v_w = w; v_cov = cover(w, smoothstep(30.0, 40.0, d)); v_c = mix(tone_a, tone_b, r.z) * (0.75 + 0.5 * q2.z); VERTEX = w; NORMAL = nn; UV = (UV + vec2(mod(id, 2.0), mod(floor(id * 0.5), 2.0))) * 0.5;
}
void fragment() {
	vec4 c = texture(tex_c, UV); ALPHA = c.a; ALPHA_SCISSOR_THRESHOLD = 0.45; ALPHA_ANTIALIASING_EDGE = 0.3; ALPHA_TEXTURE_COORDINATE = UV * vec2(textureSize(tex_c, 0)); ALBEDO = c.rgb * v_c; ROUGHNESS = 0.6; SPECULAR = 0.3;
	vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); IRRADIANCE = vec4(ambient(wn, v_cov.g) + ambient(-wn, v_cov.g) * vec3(0.5, 0.35, 0.12), 1.0); RADIANCE = vec4(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * 0.3, 1.0);
	v_sun = sunlight(v_w, v_cov.r, distance(v_w, g_cam)); v_ao = 1.0; v_t = vec3(1.0, 0.62, 0.22) * 0.55; MIST(v_w, v_cov.g);
}
