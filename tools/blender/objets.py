"""Modeles numerises (Poly Haven, CC0) -> maillages legers du jeu, a deux niveaux de detail.
Lancer : blender -b --factory-startup -P tools/blender/objets.py -- [nom...]
Format .bin : "SBM1", nombre d'objets, puis par objet : nom, sommets (position, normale, tangente, uv), indices."""
import bpy, struct, sys, pathlib, math, time
from array import array
R = pathlib.Path(__file__).resolve().parents[2]; SRC = R / "donnees/polyhaven/modeles"; OUT = R / "game/assets/objets"; OUT.mkdir(parents=True, exist_ok=True)
# nom : triangles de pres, triangles de loin, garder les objets separes
MODELES = dict(dead_tree_trunk=(7000, 900, 0), dead_tree_trunk_02=(7000, 900, 0), tree_stump_01=(6000, 800, 0), tree_stump_02=(6000, 800, 0), dry_branches_medium_01=(5000, 700, 1), root_cluster_01=(6000, 700, 0), root_cluster_02=(6000, 700, 0), pine_roots=(6000, 700, 0), single_root=(3500, 400, 0), rock_moss_set_01=(3200, 320, 1), rock_moss_set_02=(3200, 320, 1), stone_01=(2200, 240, 1), rock_07=(3000, 300, 1), rock_09=(3000, 300, 1), boulder_01=(5000, 600, 0), bark_debris_01=(1800, 260, 1), moss_01=(4500, 700, 1), celandine_01=(3500, 500, 1), nettle_plant=(4500, 700, 1), periwinkle_plant=(4500, 600, 1), dandelion_01=(2500, 400, 1), shrub_sorrel_01=(3500, 500, 1), weed_plant_02=(3500, 500, 1), grass_medium_01=(3500, 500, 1), grass_medium_02=(3500, 500, 1))

def vider():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def reduire(o, cible):
    n = tris(o)
    if n <= cible: return
    m = o.modifiers.new("d", "DECIMATE"); m.ratio = cible / n; m.use_collapse_triangulate = True; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="d")
def ecrire(chemin, objets):
    with open(chemin, "wb") as f:
        f.write(b"SBM1" + struct.pack("<i", len(objets)))
        for nom, o in objets:
            me = o.data; me.calc_loop_triangles()
            if me.uv_layers.active: me.calc_tangents()
            uv = me.uv_layers.active.data if me.uv_layers.active else None; vus = {}; V = array("f"); I = array("i"); M = o.matrix_world; N = M.to_3x3().inverted().transposed(); T = M.to_3x3(); vx = me.vertices; lp = me.loops
            for t in me.loop_triangles:
                for li in (t.loops[0], t.loops[2], t.loops[1]):   # sens des faces de Godot
                    l = lp[li]; u = uv[li].uv if uv else (0, 0); n = l.normal; k = (l.vertex_index, round(u[0], 5), round(u[1], 5), round(n[0], 2), round(n[1], 2), round(n[2], 2)); i = vus.get(k)
                    if i is None:
                        i = vus[k] = len(vus); p = M @ vx[l.vertex_index].co; q = (N @ n).normalized(); g = (T @ l.tangent).normalized() if uv else q; V.extend((p[0], p[2], -p[1], q[0], q[2], -q[1], g[0], g[2], -g[1], l.bitangent_sign if uv else 1, u[0], 1 - u[1]))
                    I.append(i)
            b = nom.encode(); f.write(struct.pack("<i", len(b)) + b + struct.pack("<ii", len(vus), len(I))); V.tofile(f); I.tofile(f)
def traiter(nom):
    t0 = time.time(); pres, loin, separes = MODELES[nom]; vider(); bpy.ops.import_scene.gltf(filepath=str(SRC / nom / f"{nom}.gltf")); L = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    for o in L: o.data = o.data.copy(); o.select_set(True)
    bpy.context.view_layer.objects.active = L[0]; bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM"); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if not separes and len(L) > 1: bpy.ops.object.join(); L = [bpy.context.view_layer.objects.active]
    res = []
    for k, o in enumerate(sorted(L, key=lambda o: o.name)[:6]):
        # pose sur le sol, centre
        P = [v.co for v in o.data.vertices]; cx = (min(p.x for p in P) + max(p.x for p in P)) / 2; cy = (min(p.y for p in P) + max(p.y for p in P)) / 2; z = min(p.z for p in P); dim = max(max(p.x for p in P) - min(p.x for p in P), max(p.y for p in P) - min(p.y for p in P)); o.data.transform(__import__("mathutils").Matrix.Translation((-cx, -cy, -z))); n0 = tris(o)
        reduire(o, pres); a = o.copy(); a.data = o.data.copy(); bpy.context.collection.objects.link(a); reduire(a, loin); res += [(f"{k}_0", o), (f"{k}_1", a)]; print(f"OBJ {nom} {k} {o.name}: {n0} -> {tris(o)} / {tris(a)}, {dim:.2f} m", flush=True)
    ecrire(OUT / f"{nom}.bin", res); print(f"FAIT {nom} {time.time() - t0:.0f} s", flush=True)
if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for n in a or MODELES:
        if not a and (OUT / f"{n}.bin").exists(): continue
        try: traiter(n)
        except Exception as e: print("ECHEC", n, e, flush=True)
