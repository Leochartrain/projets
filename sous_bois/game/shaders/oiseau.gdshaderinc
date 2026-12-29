// Corps d'un oiseau : tête, mandibule, queue en éventail, ailes repliées, pattes ; tout est articulé ici, sans squelette.
#include "foret.gdshaderinc"
#include "ombre_douce.gdshaderinc"
uniform sampler2D tex_c : source_color, filter_linear_mipmap_anisotropic, repeat_disable; uniform vec3 neck; uniform vec3 gape; uniform vec3 tail; uniform vec3 hip; uniform vec3 shoulder; uniform vec3 skull; uniform vec3 lid = vec3(0.10, 0.08, 0.06); uniform float gloss = 0.28; uniform float owl = 0.0; uniform float tone = 1.0; uniform float iris = 0.35;
instance uniform vec4 rig_a; // tête : lacet, tangage, roulis ; bec ouvert
instance uniform vec4 rig_b; // queue : tangage, lacet, éventail ; ailes basses
instance uniform vec4 rig_c; // corps : tangage, flexion des pattes, plumes gonflées ; ailes repliées visibles
instance uniform vec4 rig_d; // foulée, pattes rentrées, paupière, plumage mouillé
varying vec3 v_w; varying vec2 v_cov; varying float v_kind; varying float v_sun_f; varying float v_reg; varying float v_lid;
#ifdef PLUMULE
uniform sampler2D tex_barb : filter_linear_mipmap, repeat_enable; varying float v_side;
#endif
mat3 rx(float a) { float c = cos(a), s = sin(a); return mat3(vec3(1.0, 0.0, 0.0), vec3(0.0, c, s), vec3(0.0, -s, c)); }
mat3 ry(float a) { float c = cos(a), s = sin(a); return mat3(vec3(c, 0.0, -s), vec3(0.0, 1.0, 0.0), vec3(s, 0.0, c)); }
mat3 rz(float a) { float c = cos(a), s = sin(a); return mat3(vec3(c, s, 0.0), vec3(-s, c, 0.0), vec3(0.0, 0.0, 1.0)); }
void vertex() {
	vec4 a = CUSTOM0, b = CUSTOM1; vec3 p = VERTEX, n = NORMAL; v_kind = COLOR.r; v_reg = COLOR.g; v_lid = COLOR.b; float air = rig_d.y;
	p += n * (b.z * rig_c.z * 0.085 * hip.y); // plumes gonflées
	if (a.y > 0.0) { mat3 m = rx(-rig_a.w * a.y); p = gape + m * (p - gape); n = m * n; }
	if (a.x > 0.001) { float h = a.x; if (rig_a.w > 0.0) { p = mix(p, gape + rx(rig_a.w * 0.16) * (p - gape), step(0.45, v_kind) * step(v_kind, 0.55) * (1.0 - a.y)); } mat3 r = rz(rig_a.z * h) ; mat3 m = ry(rig_a.x * h) * rx(rig_a.y * h); p = skull + r * (p - skull); p = neck + m * (p - neck); n = m * (r * n); }
	if (a.z > 0.001) { mat3 f = ry(-a.w * rig_b.z * 0.62 * a.z); mat3 m = ry(rig_b.y * a.z) * rx(-rig_b.x * a.z) * f; p = tail + m * (p - tail); n = m * n; }
	if (b.x > 0.001) { mat3 m = rz(-b.w * rig_b.w * 0.35 * b.x) * rx(rig_b.w * 0.9 * b.x); vec3 s = vec3(b.w * abs(shoulder.x), shoulder.yz); p = s + m * (p - s) * mix(1.0, rig_c.w, b.x); n = m * n; }
	float leg = b.y; if (leg > 0.0) { vec3 q = vec3(b.w * abs(hip.x), hip.yz); if (air > 0.001) { mat3 m = rx(-1.45 * air * leg); p = q + m * (p - q) * (1.0 - 0.45 * air * leg); n = m * n; } if (abs(rig_d.x) > 0.001) { mat3 m = rx(rig_d.x * b.w * 0.55 * leg); p = q + m * (p - q); n = m * n; } }
	float fix = leg * (1.0 - air); { mat3 m = rx(rig_c.x * (1.0 - fix)); p = hip + m * (p - hip); n = m * n; } p.y -= rig_c.y * mix(1.0, clamp(p.y / hip.y, 0.0, 1.0), fix);
#ifdef PLUMULE
	v_side = COLOR.a;
#endif
	VERTEX = p; NORMAL = n; v_w = (MODEL_MATRIX * vec4(p, 1.0)).xyz; v_cov = cover(v_w + vec3(0.0, 0.03, 0.0), loin(distance(v_w, g_cam)));
}
void fragment() {
#ifdef PLUMULE
	if (!FRONT_FACING) NORMAL = -NORMAL; vec2 barb = texture(tex_barb, UV2).rg; float along = UV2.y, across = abs(v_side * 2.0 - 1.0), lod = textureQueryLod(tex_barb, UV2).x;
	ALPHA = clamp((barb.r * (1.0 + 0.25 * lod) - 0.34) * 2.2 + 0.5 + 0.9 * (1.0 - smoothstep(0.45, 0.92, along)), 0.0, 1.0) * smoothstep(0.02, -0.06, along - (1.0 - 0.34 * across * across - 0.10 * barb.g)); ALPHA_SCISSOR_THRESHOLD = 0.30;
#endif
	vec4 c = texture(tex_c, UV); float dist = distance(v_w, g_cam); float eye = step(0.9, v_kind), bill = step(0.45, v_kind) * (1.0 - eye), foot = step(0.35, v_kind) * (1.0 - eye) * (1.0 - bill), plume = 1.0 - eye - bill - foot;
	vec3 gx = dFdx(VERTEX), gy = dFdy(VERTEX); float h = c.a * 0.0016 * plume, hx = dFdx(h), hy = dFdy(h); vec3 r1 = cross(gy, NORMAL), r2 = cross(NORMAL, gx); float det = dot(gx, r1); 
#ifndef PLUMULE
	if (plume > 0.5 && dist < 9.0) NORMAL = normalize(abs(det) * NORMAL - sign(det) * (hx * r1 + hy * r2) * smoothstep(9.0, 2.0, dist));
#endif
	
	vec3 wn = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); vec3 alb = mix(vec3(dot(c.rgb, vec3(0.30, 0.59, 0.11))), c.rgb, 0.74) * mix(vec3(1.0), vec3(1.12, 0.97, 1.05) * tone, plume); /* la voûte verdit la lumière et le contraste durcit les teintes */ float shut = owl > 0.5 ? smoothstep(-0.05, 0.05, v_lid - (1.03 - rig_d.z * 1.06)) : rig_d.z; float rough = 0.78, spec = gloss; if (eye > 0.5) { alb = mix(alb * iris, lid * (owl > 0.5 ? mix(0.10, 1.0, smoothstep(0.02, 0.09, abs(v_lid - 0.34))) : 1.0), shut); NORMAL = normalize(mix(NORMAL, VIEW, 0.45 * shut * owl)); rough = mix(0.05, 0.7, shut); spec = mix(1.0, 0.06, shut); } else if (bill > 0.5) { rough = 0.38; spec = 0.5; } else if (foot > 0.5) { rough = 0.55; spec = 0.4; } else alb *= mix(1.0, 0.72, rig_d.w);
#ifdef PLUMULE
	alb *= mix(0.90, 1.05, smoothstep(0.1, 0.8, along)) * mix(0.94, 1.06, v_reg) * mix(0.90, 1.10, barb.g); spec *= 0.8;
#endif
	float g = v_w.y - ground(v_w.xz); float ao = mix(0.55, 1.0, smoothstep(-0.01, 0.10, g)) * mix(0.60, 1.0, smoothstep(-0.95, 0.30, wn.y)) * mix(0.75, 1.0, smoothstep(0.25, 0.6, c.a));
	ALBEDO = alb; ROUGHNESS = rough; SPECULAR = spec; v_sun_f = sunlight(v_w, v_cov.r, dist); vec3 am = ambient(wn, v_cov.g); IRRADIANCE = vec4(am * ao, 1.0);
	vec3 rd = reflect(normalize(v_w - g_cam), wn); vec3 mir = mix(ambient(rd, v_cov.g) * 0.10, (g_sky * (0.25 + 0.8 * v_cov.g) + g_canopy) * 1.6, smoothstep(0.90, 0.965, rd.y)); RADIANCE = vec4(mix(ambient(vec3(0.0, 1.0, 0.0), v_cov.g) * ao, mir, eye * (1.0 - shut)), 1.0);
	MIST(v_w, v_cov.g);
}
float ggx(float ndh, float r) { float a = r * r; a *= a; float d = ndh * ndh * (a - 1.0) + 1.0; return a / (d * d); }
void light() {
	float soft = step(v_kind, 0.3), s = calm(ATTENUATION, FRAGCOORD.xy) * v_sun_f * mix(1.0, 0.85, soft), w = 0.18 * soft, nl = dot(NORMAL, LIGHT), ndl = max((nl + w) / (1.0 + w), 0.0);
	if (s > 0.0) {
		float nv = abs(dot(NORMAL, VIEW)), rim = pow(1.0 - nv, 3.0) * pow(max(dot(-LIGHT, VIEW), 0.0), 3.0) * soft; DIFFUSE_LIGHT += LIGHT_COLOR * ((ndl + 1.1 * rim) * s / PI);
		if (nl > 0.0) { vec3 h = normalize(LIGHT + VIEW); float ldh = max(dot(LIGHT, h), 0.1), ndh = max(dot(NORMAL, h), 0.0), r = max(ROUGHNESS, 0.05); SPECULAR_LIGHT += LIGHT_COLOR * (0.08 * SPECULAR_AMOUNT * ggx(ndh, r) * nl * s / (PI * ldh * ldh * (r * 4.0 + 2.0))); }
	}
}
