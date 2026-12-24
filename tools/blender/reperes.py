"""Planche cotée d'un modèle (profil, face, dessus) pour placer les articulations à l'œil.
blender -b --factory-startup -P tools/blender/reperes.py -- modele.glb sortie [repos] [axe=X|Y]"""
import bpy, sys, math, json
a = sys.argv[sys.argv.index("--") + 1:]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=a[0]); sc = bpy.context.scene
for o in list(sc.objects):
    if o.type == "ARMATURE": o.data.pose_position = "REST"
    if o.name.startswith("Icosphere"): bpy.data.objects.remove(o)
bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); L = [o for o in sc.objects if o.type == "MESH"]; P = [o.matrix_world @ v.co for o in L for v in o.evaluated_get(dg).data.vertices]
lo = [min(p[i] for p in P) for i in range(3)]; hi = [max(p[i] for p in P) for i in range(3)]; m = [(lo[i] + hi[i]) / 2 for i in range(3)]; d = max(hi[i] - lo[i] for i in range(3)); sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.light = "MATCAP"; sc.display.shading.color_type = "TEXTURE" if "tex" in a else "OBJECT"; sc.view_settings.view_transform = "Standard"
c = bpy.data.cameras.new("c"); c.type = "ORTHO"; c.ortho_scale = d * 1.06; c.clip_end = d * 20; co = bpy.data.objects.new("c", c); sc.collection.objects.link(co); sc.camera = co; N = 900; sc.render.resolution_x = sc.render.resolution_y = N
for k, (loc, rot) in enumerate((((0, -5, 0), (math.pi / 2, 0, 0)), ((-5, 0, 0), (math.pi / 2, 0, -math.pi / 2)), ((0, 0, 5), (0, 0, 0)))):
    co.location = [m[i] + loc[i] * d for i in range(3)]; co.rotation_euler = rot; sc.render.filepath = f"{a[1]}_{k}.png"; bpy.ops.render.render(write_still=True)
json.dump(dict(m=m, d=d * 1.06, n=N, lo=lo, hi=hi), open(a[1] + ".json", "w")); print("BOITE", [round(x, 3) for x in lo], [round(x, 3) for x in hi])
