// Soleil direct pour les surfaces opaques : ombre dynamique x taches de soleil.
varying float v_sun_f;
float ggx(float ndh, float r) { float a = r * r; a *= a; float d = ndh * ndh * (a - 1.0) + 1.0; return a / (d * d); }
void light() {
	float s = ATTENUATION * v_sun_f, ndl = max(dot(NORMAL, LIGHT), 0.0);
	if (s * ndl > 0.0) {
		DIFFUSE_LIGHT += LIGHT_COLOR * (ndl * s / PI);
		vec3 h = normalize(LIGHT + VIEW); float ldh = max(dot(LIGHT, h), 0.1), ndh = max(dot(NORMAL, h), 0.0), r = max(ROUGHNESS, 0.08);
		SPECULAR_LIGHT += LIGHT_COLOR * (0.04 * SPECULAR_AMOUNT * 2.0 * ggx(ndh, r) * ndl * s / (4.0 * PI * ldh * ldh * (r * 4.0 + 2.0)) * 4.0);
	}
}
