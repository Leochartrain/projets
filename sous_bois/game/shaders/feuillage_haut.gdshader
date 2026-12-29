shader_type spatial;
render_mode cull_disabled, depth_draw_opaque, world_vertex_coords, alpha_to_coverage;
// Houppiers des grands arbres : vus d'en bas et de loin, ils n'ont pas besoin du filtrage anisotrope, qui coûtait une demi-milliseconde.
#define FILTRE filter_linear_mipmap
#include "feuillage.gdshaderinc"
