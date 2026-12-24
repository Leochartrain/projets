"""Inspecte un modele : objets, dimensions, armature, animations, et rend trois vues orthographiques quadrillees.
blender -b --factory-startup -P tools/blender/voir.py -- fichier.glb sortie.png [taille]"""
import bpy, sys, math, mathutils
a = sys.argv[sys.argv.index("--") + 1:]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=a[0]); sc = bpy.context.scene
for o in sc.objects:
    if o.type == 'ARMATURE': o.data.pose_position = 'REST'
bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
for o in list(sc.objects):
    if o.name.startswith('Icosphere') and len(o.data.polygons) < 200: bpy.data.objects.remove(o)
L = [o for o in sc.objects if o.type == "MESH"]; P = [o.matrix_world @ v.co for o in L for v in o.evaluated_get(dg).data.vertices]
mi = mathutils.Vector([min(p[i] for p in P) for i in range(3)]); ma = mathutils.Vector([max(p[i] for p in P) for i in range(3)]); d = ma - mi; print("BOITE", [round(x, 3) for x in mi], [round(x, 3) for x in ma])
for o in L: print("MAILLE", o.name, len(o.data.polygons), [m.name if m else None for m in o.data.materials], "uv", len(o.data.uv_layers), "groupes", len(o.vertex_groups))
for i in bpy.data.images: print("IMAGE", i.name, tuple(i.size))
for o in sc.objects:
    if o.type == "ARMATURE": print("ARMATURE", o.name, len(o.data.bones), [b.name for b in o.data.bones][:70])
if "os" in a:
    for o in sc.objects:
        if o.type == "ARMATURE":
            for b in o.data.bones: print("OS", b.name, "<", b.parent.name if b.parent else "-", [round(x, 1) for x in (o.matrix_world @ b.head_local)])
for x in bpy.data.actions: print("ACTION", x.name, tuple(round(v) for v in x.frame_range))
S = int(a[2]) if len(a) > 2 else 560; sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "TEXTURE"; sc.render.resolution_x = sc.render.resolution_y = S; sc.render.film_transparent = False; sc.view_settings.view_transform = "Standard"; c = bpy.data.cameras.new("c"); c.type = "ORTHO"; c.ortho_scale = max(d) * 1.08; co = bpy.data.objects.new("c", c); sc.collection.objects.link(co); sc.camera = co; m = (mi + ma) / 2; r = max(d) * 3; c.clip_end = r * 4
for k, (v, rot) in enumerate(((( 0, -r, 0), (math.pi / 2, 0, 0)), ((r, 0, 0), (math.pi / 2, 0, math.pi / 2)), ((0, 0, r), (0, 0, 0)))):
    co.location = m + mathutils.Vector(v); co.rotation_euler = rot; sc.render.filepath = a[1].replace(".png", f"_{k}.png"); bpy.ops.render.render(write_still=True)
