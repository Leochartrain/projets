shader_type spatial;
// Doublure légère d'un arbre, dessinée seulement dans la carte d'ombre.
render_mode cull_disabled, shadows_disabled, unshaded, world_vertex_coords;
#include "foret.gdshaderinc"
uniform sampler2D tex_c : source_color, filter_linear_mipmap, repeat_disable; uniform sampler2D tex_n : filter_linear_mipmap, repeat_disable; uniform bool leafy = false; uniform float evergreen = 0.0; uniform float grow = 1.9;
varying flat float v_amount;
void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz; vec3 w = VERTEX; if (leafy) w += mat3(MODEL_MATRIX) * CUSTOM0.xyz * (grow - 1.0); w += wind(w, root, COLOR.r, leafy ? UV2.y : COLOR.g, leafy ? 0.4 + UV2.x : COLOR.r);
	// Reculée le long du rayon : son ombre portée ne bouge pas, mais elle ne tombe plus en petits points sur le tronc lui-même.
	VERTEX = w - g_to_sun * (leafy ? 0.10 : 0.24);
	v_amount = mix(clamp(g_season.x * 1.25 - 0.25 * INSTANCE_CUSTOM.x, 0.0, 1.0), 1.0, evergreen);
}
void fragment() { if (leafy) { float id = textureLod(tex_n, UV, 1.0).b; ALPHA = texture(tex_c, UV).a * (id > v_amount && id < 0.97 ? 0.0 : 1.0); ALPHA_SCISSOR_THRESHOLD = 0.45; } }
