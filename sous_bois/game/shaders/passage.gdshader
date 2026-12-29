shader_type canvas_item;
render_mode unshaded;
// L'ancienne saison s'efface par plaques, du sol vers les cimes.
uniform sampler2D old : filter_linear;
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform float t = 0.0;
void fragment() {
	vec2 p = vec2(UV.x * 1.78, UV.y);
	float n = texture(noise, p * .55).r * .5 + texture(noise, p * 2.3 + .37).r * .32 + texture(noise, p * 9.0).r * .18;
	float k = (n - .5) * .9 + .5 + (1.0 - UV.y) * .55;
	float e = t * 1.95 - .32;
	COLOR = vec4(textureLod(old, UV, 0.0).rgb, smoothstep(e - .30, e + .02, k));
}
