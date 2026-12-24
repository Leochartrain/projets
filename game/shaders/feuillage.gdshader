shader_type spatial;
render_mode cull_disabled, depth_draw_opaque, world_vertex_coords, alpha_to_coverage;
#define FILTRE filter_linear_mipmap_anisotropic
#include "feuillage.gdshaderinc"
