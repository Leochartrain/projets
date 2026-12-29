shader_type sky;
uniform vec3 zenith = vec3(0.22, 0.40, 0.78); uniform vec3 horizon = vec3(0.80, 0.86, 0.92); uniform vec3 sun_c = vec3(1.0, 0.85, 0.6); uniform float cloud = 0.35; uniform float level = 1.0; uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform vec3 to_sun = vec3(0.0, 1.0, 0.0); uniform vec3 far_a = vec3(0.10, 0.14, 0.09); uniform vec3 far_b = vec3(0.20, 0.27, 0.13); uniform vec3 meadow = vec3(0.24, 0.34, 0.12);
void sky() {
	float y = max(EYEDIR.y, 0.0); vec3 c = mix(horizon, zenith, 1.0 - exp(-y * 2.6)); float m = max(dot(EYEDIR, to_sun), 0.0);
	vec2 u = EYEDIR.xz / (y + 0.18); float n = texture(noise, u * 0.11).r * 0.6 + texture(noise, u * 0.29 + 0.4).g * 0.4; float k = smoothstep(0.62 - cloud * 0.42, 0.95 - cloud * 0.35, n);
	c = mix(c, vec3(0.95, 0.95, 0.96) * mix(0.85, 1.25, pow(m, 3.0)), k * smoothstep(0.02, 0.25, y)); c += sun_c * (0.35 * pow(m, 8.0) + 1.6 * pow(m, 80.0)); if (m > 0.99996 && !AT_CUBEMAP_PASS) c += sun_c * 60.0 * (1.0 - k * 0.8);
	float az = atan(EYEDIR.x, -EYEDIR.z), east = smoothstep(0.55, 0.05, abs(az - 1.35)); float crown = texture(noise, vec2(az * 1.9, 0.3)).r * 0.5 + texture(noise, vec2(az * 6.0, 0.7)).g * 0.3 + texture(noise, vec2(az * 23.0, 0.2)).b * 0.2; float top = mix(0.115 + 0.13 * crown, 0.012 + 0.03 * crown, east);
	float w = smoothstep(top, top - 0.03, EYEDIR.y + (texture(noise, vec2(az * 40.0, EYEDIR.y * 26.0)).b - 0.5) * 0.05); float leaf = texture(noise, vec2(az * 17.0, EYEDIR.y * 12.0)).g; vec3 wood = mix(far_a, far_b, leaf); wood = mix(wood, meadow, east * smoothstep(0.01, -0.005, EYEDIR.y)); c = mix(c, wood, w * 0.94);
	COLOR = c * level;
}
