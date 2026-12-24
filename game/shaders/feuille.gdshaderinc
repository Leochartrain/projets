// Lumière d'une feuille mince : face éclairée, et face arrière traversée par le soleil.
#include "ombre_douce.gdshaderinc"
varying float v_sun; varying float v_ao; varying vec3 v_t;
void light() {
	float s = calm(ATTENUATION, FRAGCOORD.xy) * v_sun * v_ao, k = dot(NORMAL, LIGHT);
	if (s > 0.0) {
		float front = clamp(k * 0.88 + 0.12, 0.0, 1.0), back = clamp(-k * 0.78 + 0.22, 0.0, 1.0); float through = 0.60 + 0.9 * pow(max(dot(-LIGHT, VIEW), 0.0), 3.0);
		DIFFUSE_LIGHT += LIGHT_COLOR / PI * s * (vec3(front * 0.80) + v_t * (back * through * 1.25));
		vec3 h = normalize(LIGHT + VIEW); float ndh = abs(dot(NORMAL, h)), r = ROUGHNESS, a2 = r * r * r * r, d = ndh * ndh * (a2 - 1.0) + 1.0; SPECULAR_LIGHT += LIGHT_COLOR * (0.045 * min(a2 / (d * d), mix(45.0, 4.5, smoothstep(0.30, 0.55, r))) * max(k, 0.0) * s / PI);
	}
}
