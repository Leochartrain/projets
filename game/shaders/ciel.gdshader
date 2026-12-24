shader_type sky;
uniform vec3 zenith = vec3(0.22, 0.40, 0.78); uniform vec3 horizon = vec3(0.80, 0.86, 0.92); uniform vec3 sun_c = vec3(1.0, 0.85, 0.6); uniform float cloud = 0.35; uniform float level = 1.0; uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform vec3 to_sun = vec3(0.0, 1.0, 0.0);
void sky() {
	float y = max(EYEDIR.y, 0.0); vec3 c = mix(horizon, zenith, 1.0 - exp(-y * 2.6)); float m = max(dot(EYEDIR, to_sun), 0.0);
	vec2 u = EYEDIR.xz / (y + 0.18); float n = texture(noise, u * 0.11).r * 0.6 + texture(noise, u * 0.29 + 0.4).g * 0.4; float k = smoothstep(0.62 - cloud * 0.42, 0.95 - cloud * 0.35, n);
	c = mix(c, vec3(0.95, 0.95, 0.96) * mix(0.85, 1.25, pow(m, 3.0)), k * smoothstep(0.02, 0.25, y)); c += sun_c * (0.35 * pow(m, 8.0) + 1.6 * pow(m, 80.0)); if (m > 0.99996 && !AT_CUBEMAP_PASS) c += sun_c * 60.0 * (1.0 - k * 0.8);
	COLOR = c * level;
}
