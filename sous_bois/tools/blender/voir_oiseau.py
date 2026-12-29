"""Aperçu des oiseaux fabriqués : profil, face, dos (et aile ouverte). blender -b --factory-startup -P tools/blender/voir_oiseau.py -- sortie.png rougegorge merle ..."""
import bpy, sys, math, struct, pathlib, numpy as np
R = pathlib.Path(__file__).resolve().parents[2] / "game/assets/oiseaux"; a = sys.argv[sys.argv.index("--") + 1:]; bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
def lire(n):
    b = (R / f"{n}.oiseau").read_bytes(); o = 8; k = struct.unpack_from("<i", b, 4)[0]; piv = np.frombuffer(b, "<f4", 21, o).reshape(7, 3); o += 84; L = []
    def bloc(nv, tailles):
        nonlocal o; r = []
        for t in tailles: r.append(np.frombuffer(b, "<f4", nv * t, o).reshape(nv, t)); o += nv * t * 4
        return r
    for _ in range(k): nv, ni = struct.unpack_from("<ii", b, o); o += 8; r = bloc(nv, (3, 3, 2, 4, 8)); I = np.frombuffer(b, "<i4", ni, o).reshape(-1, 3); o += ni * 4; L.append((*r, I))
    nv, ni = struct.unpack_from("<ii", b, o); o += 8; r = bloc(nv, (3, 3, 4, 4, 4)); I = np.frombuffer(b, "<i4", ni, o).reshape(-1, 3); return piv, L, (*r, I)
def bl(P): return np.stack([P[:, 0], -P[:, 2], P[:, 1]], 1)
def poser(n, L, x, y, rz, s):
    P, N, U, C, W, I = L; m = bpy.data.meshes.new(n); c, k = math.cos(rz), math.sin(rz); Q = bl(P) * s; Q = np.stack([Q[:, 0] * c - Q[:, 1] * k + x, Q[:, 0] * k + Q[:, 1] * c, Q[:, 2] + y], 1); m.from_pydata(Q.tolist(), [], I.tolist()); u = m.uv_layers.new(); u.data.foreach_set("uv", np.stack([U[:, 0], 1 - U[:, 1]], 1)[I.ravel()].astype(np.float32).ravel()); m.polygons.foreach_set("use_smooth", [True] * len(m.polygons)); o = bpy.data.objects.new(n, m); sc.collection.objects.link(o); mt = bpy.data.materials.new(n); mt.use_nodes = True; t = mt.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(str(R / f"{n}.png")); mt.node_tree.nodes.active = t; m.materials.append(mt); return o
n = a[1:]; H = 1.0
for i, e in enumerate(n):
    piv, L, W = lire(e); h = L[0][0]; s = .84 / max(np.ptp(h[:, 2]), np.ptp(h[:, 1]) * 1.0); y = -(i // 2) * H; x0 = (i % 2) * 2.55
    for k, rz in enumerate((-math.pi / 2, math.pi - .55, .35)): poser(e, L[0], x0 + k * .85, y, rz, s)
rg = (len(n) + 1) // 2; co = min(len(n), 2); c = bpy.data.cameras.new("c"); c.type = "ORTHO"; w = co * 2.55; hh = rg * H; c.ortho_scale = max(w, hh); c.clip_end = 100; ob = bpy.data.objects.new("c", c); sc.collection.objects.link(ob); ob.location = (w / 2 - .425, -20, -hh / 2 + .92); ob.rotation_euler = (math.pi / 2, 0, 0); sc.camera = ob
sc.render.engine = "BLENDER_WORKBENCH"; d = sc.display.shading; d.light = "STUDIO"; d.color_type = "TEXTURE"; sc.view_settings.view_transform = "Standard"; sc.world = bpy.data.worlds.new("w"); sc.world.color = (.42, .46, .42); d.background_type = "WORLD"; sc.render.resolution_x = 1900 if co > 1 else 1300; sc.render.resolution_y = int(sc.render.resolution_x * hh / w); sc.render.filepath = a[0]; bpy.ops.render.render(write_still=True)
