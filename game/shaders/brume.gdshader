shader_type fog;
// Humidité en suspension : plus dense dans les creux et sur l'eau. Les rayons viennent des trouées et des ombres proches.
#include "foret.gdshaderinc"
uniform float amount = 1.0;
void fog() {
	vec3 w = WORLD_POSITION; vec2 c = cover(w, 0.0); float h = max(0.0, w.y - ground(w.xz)), t = g_wind.w; float n = textureLod(g_noise, w.xz * 0.021 + vec2(t * 0.0035, t * 0.002) + w.y * 0.02, 0.0).r, n2 = textureLod(g_noise, w.xz * 0.06 - vec2(t * 0.006, 0.0) + w.y * 0.05, 0.0).g; float wet = textureLod(g_map_b, site_uv(w.xz), 2.0).g;
	float low = exp(-max(0.0, w.y - 0.8) * 0.42) * smoothstep(0.30, 0.75, n * 0.65 + n2 * 0.35 + wet * 0.25); DENSITY = (0.0045 + 0.019 * low * exp(-h * 0.35)) * amount; float sun = flecks(w, c.r, 1.0); ALBEDO = vec3(0.92, 0.95, 1.0) * sun; EMISSION = ambient(vec3(0.0, 1.0, 0.0), c.g) * DENSITY * 0.22;
}
