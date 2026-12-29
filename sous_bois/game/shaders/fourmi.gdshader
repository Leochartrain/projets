shader_type spatial;
render_mode cull_disabled;
// Fourmi rousse. Longueur du corps = 1, tête vers +z, dos vers +y. Les six pattes sont calculées ici : pied posé pendant 55 % du pas, trois à la fois, genou au-dessus du corps.
// INSTANCE_CUSTOM : x pas en cours (0 à 1), y longueur de l'appui, z charge (0 rien, 1 aiguille, 2 proie, 3 miellat) + dressée, w identité (centièmes) + jabot. UV.x : partie (0 tête et thorax, 1 abdomen, 2 et 3 antennes, 4 aiguille, 5 proie, 10 à 15 pattes) ; UV.y : place le long du membre.
#include "foret.gdshaderinc"
#include "lumiere.gdshaderinc"
varying vec3 v_w; varying vec2 v_cov; varying vec3 v_c; varying vec2 v_m; varying flat float v_yolk;
vec3 turn(vec3 p, vec3 o, float a) { p -= o; float c = cos(a), s = sin(a); return vec3(p.x, p.y * c - p.z * s, p.y * s + p.z * c) + o; }
void vertex() {
	int part = int(UV.x + 0.5); float ph = INSTANCE_CUSTOM.x, app = min(INSTANCE_CUSTOM.y, 0.62), load = floor(INSTANCE_CUSTOM.z), rear = fract(INSTANCE_CUSTOM.z) / 0.9, id = floor(INSTANCE_CUSTOM.w) / 100.0, yolk = fract(INSTANCE_CUSTOM.w) / 0.9, t = g_wind.w; vec3 p = VERTEX, n = NORMAL; vec3 pivot = vec3(0.0, 0.17, -0.02); float up = -rear * 0.62, bob = sin(ph * 12.566) * 0.006 * min(1.0, app * 4.0); v_m = UV2; v_yolk = yolk;
	if (part >= 10) {
		int i = part - 10, k = i % 3; float s = i < 3 ? -1.0 : 1.0; vec3 h = k == 0 ? vec3(0.045, 0.205, 0.225) : k == 1 ? vec3(0.048, 0.200, 0.130) : vec3(0.040, 0.205, 0.030), f = k == 0 ? vec3(0.326, 0.0, 0.537) : k == 1 ? vec3(0.600, 0.0, 0.130) : vec3(0.437, 0.0, -0.425); vec2 bone = k == 0 ? vec2(0.31, 0.38) : k == 1 ? vec2(0.35, 0.43) : vec2(0.42, 0.53);
		float g = fract(ph + (i == 0 || i == 2 || i == 4 ? 0.0 : 0.5)), z = 0.0, lift = 0.0; if (g < 0.55) z = mix(0.5, -0.5, g / 0.55); else { float q = (g - 0.55) / 0.45; z = mix(-0.5, 0.5, q * q * (3.0 - 2.0 * q)); lift = sin(q * 3.1416); } f.z += z * app + (fract(id * 37.0 + float(i) * 0.618) - 0.5) * 0.07; f.x -= lift * 0.05; f.y = lift * 0.085 * min(1.0, app * 4.0); if (k == 0) f = mix(f, vec3(0.20, 0.52 + 0.05 * sin(t * 7.0 + id * 40.0 + s), 0.52), rear);
		h.x *= s; f.x *= s; h = turn(h, pivot, up); h.y += bob; vec3 d = f - h; float l = length(d), m = min(l, (bone.x + bone.y) * 0.995); d /= l; float x = (bone.x * bone.x - bone.y * bone.y + m * m) / (2.0 * m), y = sqrt(max(bone.x * bone.x - x * x, 0.0)); vec3 pole = vec3(s * 0.40, 1.0, 0.0); pole = normalize(pole - d * dot(pole, d)); vec3 knee = h + d * x + pole * y, toe = h + d * m;
		float u = UV.y; vec3 a = knee - h, b = toe - knee, dir = normalize(u < 0.49 ? a : u > 0.51 ? b : normalize(a) + normalize(b)), side = normalize(cross(dir, vec3(0.0, 1.0, 0.03))), top = cross(side, dir), c = u < 0.5 ? h + a * (u * 2.0) : knee + b * (u * 2.0 - 1.0); c.y += 0.035 * smoothstep(0.80, 0.90, u) * (1.0 - smoothstep(0.90, 1.0, u)) * 0.5;
		float r = u < 0.5 ? mix(0.019, 0.013, u * 2.0) : mix(0.0145, 0.0055, u * 2.0 - 1.0), size = length(MODEL_MATRIX[0].xyz), px = 2.0 * length((MODELVIEW_MATRIX * vec4(c, 1.0)).xyz) / abs(PROJECTION_MATRIX[1][1] * VIEWPORT_SIZE.y) / size; r = max(r, 0.26 * px); p = c + (side * VERTEX.x + top * VERTEX.y) * r; n = side * NORMAL.x + top * NORMAL.y;
	} else {
		if (part == 1) { vec3 o = vec3(0.0, 0.250, -0.085); p -= o; p.xy *= 1.0 + 0.36 * yolk; p.z *= 1.0 + 0.24 * yolk; p += o; float a = -rear * 2.0 + 0.05 * sin(t * 1.7 + id * 30.0); p = turn(p, o, a); n = turn(n, vec3(0.0), a); }
		else if (part == 2 || part == 3) { float s = part == 2 ? -1.0 : 1.0, w = t * (5.5 + id * 2.0) + id * 60.0 + s * 0.8; p += vec3(sin(w) * 0.055, sin(w * 1.31) * 0.050, cos(w * 0.83) * 0.035) * UV.y * UV.y; }
		else if ((part == 4 && load != 1.0) || (part == 5 && load != 2.0)) p = vec3(0.0, 0.24, 0.30);
		if (part == 4) { float a = (id - 0.5) * 1.6; p.xz = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * (p.xz - vec2(0.0, 0.5)) + vec2(0.0, 0.5); }
		p = turn(p, pivot, up); n = turn(n, vec3(0.0), up); p.y += bob; p.x += sin(ph * 6.283) * 0.008 * p.z * min(1.0, app * 4.0);
	}
	VERTEX = p; NORMAL = normalize(n); v_c = COLOR.rgb; if (part == 5) v_c *= fract(id * 13.0) < 0.45 ? vec3(0.95, 0.90, 0.60) : vec3(0.30, 0.17, 0.26); else if (part != 4) v_c *= 0.72 + 0.56 * fract(id * 7.7); /* proie : petite chenille verte, ou moucheron sombre */ v_w = (MODEL_MATRIX * vec4(p, 1.0)).xyz; v_cov = cover(v_w + vec3(0.0, 0.25, 0.0), loin(distance(v_w, g_cam)));
}
void fragment() {
	vec3 c = v_c, wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float dist = distance(v_w, g_cam);
	if (v_m.x < 2.0 && v_m.x > -2.0) { float z = v_m.y, ring = smoothstep(0.10, 0.02, abs(fract(z * 2.0 + 0.25) - 0.5)); c = mix(c, vec3(0.34, 0.22, 0.10), ring * smoothstep(0.25, 0.8, v_yolk) * 0.9); c = mix(c, c * 1.7 + 0.012, smoothstep(0.30, 0.46, abs(fract(z * 2.0 + 0.25) - 0.5)) * 0.5); } // anneaux de l'abdomen : membranes claires quand le jabot est plein, reflet soyeux sinon
	ALBEDO = c; ROUGHNESS = 0.36; SPECULAR = 0.55; vec3 v = normalize(v_w - g_cam); IRRADIANCE = vec4(ambient(wn, v_cov.g) * 0.9, 1.0); RADIANCE = vec4(ambient(reflect(v, wn), v_cov.g) * 0.9, 1.0); v_sun_f = sunlight(v_w, v_cov.r, dist); MIST(v_w, v_cov.g);
}
