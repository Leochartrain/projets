"""Aperçu d'une bête préparée (.bete) : blender -b --factory-startup -P tools/blender/voir_bete.py -- nom sortie [niveau] [taille]"""
import bpy, sys, struct, math, pathlib, numpy as np
from mathutils import Vector
a = sys.argv[sys.argv.index("--") + 1:]; D = pathlib.Path(__file__).resolve().parents[2] / "game/assets/betes"; niv = int(a[2]) if len(a) > 2 else 0; T = int(a[3]) if len(a) > 3 else 700; bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
b = (D / f"{a[0]}.bete").read_bytes(); n, nb = struct.unpack_from("<ii", b, 4); o = 12 + nb * 28
for k in range(n):
    nv, ni = struct.unpack_from("<ii", b, o); o += 8
    def lire(c, t="<f4"):
        global o
        r = np.frombuffer(b, t, nv * c if t == "<f4" or c == 4 else c, o).copy(); o += r.nbytes; return r
    V = lire(3).reshape(-1, 3); N = lire(3); U = lire(2).reshape(-1, 2); X = lire(4); G = lire(1); B = lire(4, "<i4"); W = lire(4); I = np.frombuffer(b, "<i4", ni, o); o += ni * 4
    if k == niv: break
me = bpy.data.meshes.new("m"); F = I.reshape(-1, 3)[:, [0, 2, 1]]; me.from_pydata([(v[0], -v[2], v[1]) for v in V], [], F.tolist()); u = me.uv_layers.new(name="u"); u.data.foreach_set("uv", np.stack([U[:, 0], 1 - U[:, 1]], 1)[F.ravel()].astype(np.float32).ravel()); [setattr(p, "use_smooth", True) for p in me.polygons]
ob = bpy.data.objects.new("m", me); sc.collection.objects.link(ob); m = bpy.data.materials.new("m"); m.use_nodes = True; nt = m.node_tree; t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(str(D / f"{a[0]}_{niv}.png")); t.image.alpha_mode = "CHANNEL_PACKED"; bs = [x for x in nt.nodes if x.type == "BSDF_PRINCIPLED"][0]; bs.inputs["Roughness"].default_value = .8; nt.links.new(t.outputs["Color"], bs.inputs["Base Color"]); me.materials.append(m)
sc.render.engine = "BLENDER_EEVEE"; w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.55, .62, .60, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .9; sc.view_settings.view_transform = "AgX"; sc.view_settings.exposure = .8
l = bpy.data.lights.new("s", "SUN"); l.energy = 2.5; l.angle = .1; lo = bpy.data.objects.new("s", l); lo.rotation_euler = (.7, .3, .6); sc.collection.objects.link(lo); c = bpy.data.cameras.new("c"); co = bpy.data.objects.new("c", c); sc.collection.objects.link(co); sc.camera = co; c.lens = 70; sc.render.resolution_x = sc.render.resolution_y = T
P = np.array([v.co for v in me.vertices]); lo_, hi = P.min(0), P.max(0); ce = Vector((lo_ + hi) / 2); d = float(np.linalg.norm(hi - lo_)); te = Vector((0, hi[1] - d * .10, hi[2] - d * .10)) if "tete" not in a else None
for k, (dirn, but, dist) in enumerate((((1, .15, .12), ce, 2.25), ((.55, .9, .15), ce, 2.2), ((.8, .75, .1), te, .85), ((-.5, -.95, .3), ce, 2.2))):
    v = Vector(dirn).normalized(); co.location = but + v * d * dist; co.rotation_euler = (-v).to_track_quat("-Z", "Y").to_euler(); c.clip_start = .01; sc.render.filepath = f"{a[1]}_{k}.png"; bpy.ops.render.render(write_still=True)
print("VU", a[0], len(V), len(F), "taille", (hi - lo_).round(3))
