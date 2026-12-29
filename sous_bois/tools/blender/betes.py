"""Mammifères : modèle de départ -> proportions de l'espèce -> squelette commun -> pelage peint -> fichiers du jeu.
blender -b --factory-startup -P tools/blender/betes.py -- chevreuil [renard sanglier ...]
Repère : la bête regarde +Y, pattes sur z = 0, en mètres. Le petit est la même bête, os par os, aux proportions du jeune."""
import bpy, bmesh, sys, math, json, struct, time, pathlib, numpy as np
from mathutils import Vector, Matrix
from mathutils.kdtree import KDTree
from mathutils.bvhtree import BVHTree
R = pathlib.Path(__file__).resolve().parents[2]; SRC = R / "donnees/animaux"; OUT = R / "game/assets/betes"; OUT.mkdir(parents=True, exist_ok=True)
# Squelette commun : (nom, parent). Les pattes : omoplate/hanche, bras/cuisse, avant-bras/jambe, canon, pied.
OS = [("bassin", -1), ("rein", 0), ("poitrail", 1), ("cou1", 2), ("cou2", 3), ("tete", 4), ("machoire", 5), ("oreilleG", 5), ("oreilleD", 5), ("queue1", 0), ("queue2", 9), ("queue3", 10)]
for p in ("AG", "AD"): b = len(OS); OS += [(p + "_epaule", 2), (p + "_bras", b), (p + "_avant", b + 1), (p + "_canon", b + 2), (p + "_pied", b + 3)]
for p in ("PG", "PD"): b = len(OS); OS += [(p + "_hanche", 0), (p + "_cuisse", b), (p + "_jambe", b + 1), (p + "_canon", b + 2), (p + "_pied", b + 3)]
NOM = {n: i for i, (n, _) in enumerate(OS)}; NB = len(OS)
def lisse(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def vider(): bpy.ops.wm.read_factory_settings(use_empty=True)
def importer(nom): vider(); bpy.ops.import_scene.gltf(filepath=str(SRC / f"{nom}.glb")); return [o for o in bpy.context.scene.objects if o.type == "MESH" and not o.name.startswith("Icosphere")]
def objet(nom, V, F):
    me = bpy.data.meshes.new(nom); me.from_pydata([tuple(v) for v in V], [], [tuple(f) for f in F]); me.update(); o = bpy.data.objects.new(nom, me); bpy.context.collection.objects.link(o); return o
def tableau(o): V = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get("co", V); return V.reshape(-1, 3).astype(np.float64)
def poser(o, V): o.data.vertices.foreach_set("co", V.astype(np.float32).ravel()); o.data.update()
def actif(o):
    for x in bpy.context.selected_objects: x.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active = o
def appliquer(o, type, **k):
    actif(o); m = o.modifiers.new("m", type)
    for a, v in k.items(): setattr(m, a, v)
    bpy.ops.object.modifier_apply(modifier="m")
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)

# ------------------------------------------------------------------ modèles de départ : maillage symétrique et articulations
def cerf():
    """Sculpture grise de cerf (Huargenn, CC BY), sans ses bois."""
    L = [o for o in importer("cerf") if o.name in ("Object_2", "Object_3")]; bm = bmesh.new()
    for o in L: me = o.data.copy(); me.transform(o.matrix_world); bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-3); bm.verts.ensure_lookup_table(); s = min(bm.verts, key=lambda v: abs(v.co.x) + abs(v.co.z - 72)); vus = {s}; st = [s]
    while st:
        q = st.pop()
        for e in q.link_edges:
            w = e.other_vert(q)
            if w not in vus: vus.add(w); st.append(w)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in vus], context="VERTS")
    for v in bm.verts:   # la tête est un peu tournée : on la redresse avant de recopier le côté gauche
        t = min(1, max(0, (-40 - v.co.x) / 18)); v.co.y -= -1.1 - 1.45 * t * t * (3 - 2 * t)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 0), plane_no=(0, -1, 0), clear_outer=True, dist=1e-4); me = bpy.data.meshes.new("b"); bm.to_mesh(me); bm.free()
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    o = bpy.data.objects.new("b", me); bpy.context.collection.objects.link(o); appliquer(o, "MIRROR", use_axis=(False, True, False), use_clip=True, merge_threshold=.05)
    J = dict(bassin=(25, 0, 66), rein=(6, 0, 69), poitrail=(-16, 0, 66), cou1=(-37, 0, 66), cou2=(-45, 0, 82), tete=(-48, 0, 98), machoire=(-53, 0, 95.5), oreilleG=(-46.5, 5, 104), queue1=(35, 0, 70), queue2=(38.5, 0, 66), queue3=(39.5, 0, 62), A_epaule=(-26, 5, 72), A_bras=(-34, 8.5, 56), A_avant=(-25, 9.6, 46), A_canon=(-25.6, 9.3, 23.5), A_pied=(-24.8, 9.8, 4.5), P_hanche=(26, 4, 68), P_cuisse=(22, 7, 60), P_jambe=(12.5, 9.8, 48), P_canon=(30.3, 9.5, 28.5), P_pied=(26.6, 10.4, 5.5))
    B = dict(tete=(-71, 0, 96), machoire=(-69, 0, 93.5), oreilleG=(-45.5, 12.5, 112), queue3=(39, 0, 58.5), A_pied=(-30.5, 9.8, -1.5), P_pied=(19.5, 10.4, -1.5)); s = .0092
    def f(p): p = np.asarray(p, float); return np.stack([p[..., 1] * s, -p[..., 0] * s, (p[..., 2] + 1.9) * s], -1)
    return o, f(tableau(o)), articulations(J, f), articulations(B, f)
def articulations(J, f):
    """Côté gauche donné, côté droit en miroir. G : x positif."""
    d = {}
    for k, p in J.items():
        q = f(np.array(p, float))
        if k[:2] in ("A_", "P_"): d[k[0] + "G" + k[1:]] = q; d[k[0] + "D" + k[1:]] = q * (-1, 1, 1)
        elif k == "oreilleG": d[k] = q; d["oreilleD"] = q * (-1, 1, 1)
        else: d[k] = q
    return d
def bouts(J, B):
    """Extrémité de chaque os : l'articulation suivante, ou le bout donné."""
    suite = dict(bassin="rein", rein="poitrail", poitrail="cou1", cou1="cou2", cou2="tete", queue1="queue2", queue2="queue3")
    for p in ("AG", "AD"): suite.update({p + "_epaule": p + "_bras", p + "_bras": p + "_avant", p + "_avant": p + "_canon", p + "_canon": p + "_pied"})
    for p in ("PG", "PD"): suite.update({p + "_hanche": p + "_cuisse", p + "_cuisse": p + "_jambe", p + "_jambe": p + "_canon", p + "_canon": p + "_pied"})
    return np.array([B[n] if n in B else J[suite[n]] for n, _ in OS])

# ------------------------------------------------------------------ poids et métamorphose
def poids(o, J, E):
    """Poids par diffusion (Blender), limités à quatre os par sommet. Tout est agrandi : la diffusion échoue sur les petites tailles."""
    G = 40.0; V0 = tableau(o); poser(o, V0 * G); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    ad = bpy.data.armatures.new("a"); ao = bpy.data.objects.new("a", ad); bpy.context.collection.objects.link(ao); actif(ao); bpy.ops.object.mode_set(mode="EDIT")
    for i, (n, p) in enumerate(OS):
        b = ad.edit_bones.new(n); b.head = J[n] * G; b.tail = E[i] * G; b.use_deform = True
        if p >= 0: b.parent = ad.edit_bones[OS[p][0]]
    bpy.ops.object.mode_set(mode="OBJECT"); actif(ao); o.select_set(True); bpy.context.view_layer.objects.active = ao; bpy.ops.object.parent_set(type="ARMATURE_AUTO"); W = np.zeros((len(o.data.vertices), NB)); g = {x.index: NOM.get(x.name, -1) for x in o.vertex_groups}
    for v in o.data.vertices:
        for x in v.groups:
            if g.get(x.group, -1) >= 0: W[v.index, g[x.group]] = x.weight
    poser(o, V0); vide = W.sum(1) < 1e-4; print("  sommets sans poids", int(vide.sum()), "/", len(W)); V = tableau(o); H = np.array([J[n] for n, _ in OS])
    if vide.any():
        P = V[vide]; D = np.stack([distance(P, H[i], E[i])[0] for i in range(NB)], 1); W[vide] = 0; W[np.where(vide)[0], D.argmin(1)] = 1
    o.parent = None; o.matrix_world = Matrix(); o.modifiers.clear(); bpy.data.objects.remove(ao); return quatre(W)
def quatre(W):
    k = np.argsort(-W, 1)[:, 4:]; W = W.copy(); np.put_along_axis(W, k, 0, 1); return W / np.maximum(W.sum(1, keepdims=True), 1e-9)
def distance(P, a, b):
    d = b - a; t = np.clip(((P - a) @ d) / max(d @ d, 1e-9), 0, 1); q = a + t[:, None] * d; return np.linalg.norm(P - q, axis=1), t
def metamorphose(V, W, H, E, spec, echelle=1.0, tourne=None, point=None):
    """spec : os -> (longueur, épaisseur). tourne : os -> angle en degrés autour de l'axe des épaules (redresser une patte, fermer la bouche).
    Les articulations se replacent en chaîne, puis chaque sommet suit ses os."""
    tourne = tourne or {}; T = []
    def g(n): return next((v for k, v in spec.items() if k == n or n.endswith(k) or n.startswith(k)), (1, 1))
    H2 = np.zeros_like(H); E2 = np.zeros_like(E); M = []
    for i, (n, p) in enumerate(OS):
        l, e = g(n); d = E[i] - H[i]; L = np.linalg.norm(d); d = d / max(L, 1e-9); A = np.eye(3) * e + np.outer(d, d) * (l - e); a = math.radians(tourne.get(n, 0)); Rx = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]]); T.append((T[p] if p >= 0 else np.eye(3)) @ Rx); A = T[-1] @ A; M.append(A)
        if p < 0: H2[i] = H[i]
        else: H2[i] = H2[p] + M[p] @ (H[i] - H[p])
        E2[i] = H2[i] + A @ (E[i] - H[i])
    V2 = np.zeros_like(V)
    for i in range(NB): w = W[:, i:i + 1]; m = w[:, 0] > 0; V2[m] += w[m] * (H2[i] + (V[m] - H[i]) @ M[i].T)
    z = V2[:, 2].min(); o = np.array([0, 0, z])
    if point: return (H2[NOM[point[0]]] + M[NOM[point[0]]] @ (np.array(point[1]) - H[NOM[point[0]]]) - o) * echelle
    return (V2 - o) * echelle, (H2 - o) * echelle, (E2 - o) * echelle

# ------------------------------------------------------------------ peinture
def bruit(P, g=0):
    """Bruit de valeur en trois dimensions, entre 0 et 1."""
    P = np.asarray(P, np.float32); i = np.floor(P).astype(np.int64); f = P - i; f = f * f * (3 - 2 * f); r = 0
    for k in range(8):
        d = np.array([k & 1, k >> 1 & 1, k >> 2 & 1]); q = i + d; h = (q[:, 0] * 73856093 ^ q[:, 1] * 19349663 ^ q[:, 2] * 83492791 ^ g * 2654435) & 0x7fffffff; h = (h * 1103515245 + 12345) & 0x7fffffff; h ^= h >> 13; h = (h * 1597334677) & 0x7fffffff; r = r + (h % 65536) / 65535.0 * np.prod(np.where(d, f, 1 - f), 1)
    return r.astype(np.float32)
def fbm(P, n=4, g=0):
    r = 0; a = .5; t = 0
    for k in range(n): r = r + a * bruit(P * 2 ** k + 17.3 * k, g + k); t += a; a *= .5
    return r / t
def deplier(o):
    actif(o)
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name="u"); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(72), island_margin=.006, area_weight=.3); bpy.ops.object.mode_set(mode="OBJECT"); n = len(o.data.loops); u = np.empty(n * 2, np.float32); o.data.uv_layers[0].data.foreach_get("uv", u); u = u.reshape(-1, 2) * (.97, .955) + (.015, .01); o.data.uv_layers[0].data.foreach_set("uv", u.astype(np.float32).ravel())
def etaler(o, N, canaux):
    """Remplit une image N x N avec des grandeurs interpolées sur la surface : canaux (sommets x k). Renvoie valeurs et masque."""
    me = o.data; me.calc_loop_triangles(); T = np.array([t.loops for t in me.loop_triangles]); TV = np.array([t.vertices for t in me.loop_triangles]); u = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", u); u = u.reshape(-1, 2) * N; K = canaux.shape[1]; I = np.zeros((N, N, K), np.float32); M = np.zeros((N, N), bool)
    for t, v in zip(T, TV):
        a, b, c = u[t]; x0, x1 = int(max(min(a[0], b[0], c[0]) - 1, 0)), int(min(max(a[0], b[0], c[0]) + 2, N)); y0, y1 = int(max(min(a[1], b[1], c[1]) - 1, 0)), int(min(max(a[1], b[1], c[1]) + 2, N)); d = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(d) < 1e-9 or x1 <= x0 or y1 <= y0: continue
        X, Y = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5); w1 = ((X - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (Y - a[1])) / d; w2 = ((b[0] - a[0]) * (Y - a[1]) - (X - a[0]) * (b[1] - a[1])) / d; w0 = 1 - w1 - w2; m = (w0 > -.02) & (w1 > -.02) & (w2 > -.02)
        if not m.any(): continue
        I[y0:y1, x0:x1][m] = w0[m][:, None] * canaux[v[0]] + w1[m][:, None] * canaux[v[1]] + w2[m][:, None] * canaux[v[2]]; M[y0:y1, x0:x1][m] = True
    return I, M
def deborder(I, M, n=8):
    """Étire la peinture au-delà des coutures."""
    I = I.copy(); M = M.copy()
    for _ in range(n):
        for d in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            S = np.roll(I, d, (0, 1)); T = np.roll(M, d, (0, 1)); k = T & ~M; I[k] = S[k]; M |= T
    return I
def enregistrer(nom, I):
    h, w = I.shape[:2]; im = bpy.data.images.new(nom, w, h, alpha=True); im.alpha_mode = "CHANNEL_PACKED"; im.colorspace_settings.name = "Non-Color"; im.pixels.foreach_set(np.clip(I, 0, 1).astype(np.float32).ravel()); im.filepath_raw = str(OUT / nom); im.file_format = "PNG"; im.save()
def srgb(c): c = np.clip(np.asarray(c, float), 0, 1); return np.where(c < .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)

# ------------------------------------------------------------------ export
def oeil(c, dehors, r, uv):
    """Demi-boule brillante tournée vers l'extérieur. uv : centre et rayon du dessin de l'iris."""
    d = Vector(dehors).normalized(); q = d.to_track_quat("Z", "Y"); V = []; N = []; U = []; F = []; m, n = 5, 12
    for i in range(m + 1):
        t = i / m * math.pi * .55
        for k in range(n): a = k / n * 2 * math.pi; e = Vector((math.sin(t) * math.cos(a), math.sin(t) * math.sin(a), math.cos(t))); p = q @ e; V.append(np.array(c) + np.array(p) * r); N.append(np.array(p)); U.append((uv[0] + math.sin(t) * math.cos(a) * uv[2], uv[1] + math.sin(t) * math.sin(a) * uv[2]))
    for i in range(m):
        for k in range(n): a, b = i * n + k, i * n + (k + 1) % n; F += [(a, a + n, b), (b, a + n, b + n)]
    return V, N, U, F
def ecrire(nom, lods, H, E):
    """lods : liste de dictionnaires V N U flux brillant W F. Sortie en repère Godot (x, z, -y)."""
    with open(OUT / f"{nom}.bete", "wb") as f:
        f.write(b"BET3" + struct.pack("<ii", len(lods), NB)); g = lambda A: np.stack([A[:, 0], A[:, 2], -A[:, 1]], 1).astype("<f4"); f.write(g(H).tobytes()); f.write(g(E).tobytes()); f.write(np.array([p for _, p in OS], "<i4").tobytes())
        for l in lods:
            W = l["W"]; k = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, k, 1); w /= w.sum(1, keepdims=True); f.write(struct.pack("<ii", len(l["V"]), len(l["F"]) * 3))
            for A in (g(l["V"]), g(l["N"]), np.stack([l["U"][:, 0], 1 - l["U"][:, 1]], 1).astype("<f4"), np.concatenate([g(l["flux"]), l["poil"][:, None].astype("<f4")], 1), l["brillant"].astype("<f4"), k.astype("<i4"), w.astype("<f4"), np.asarray(l["F"])[:, [0, 2, 1]].astype("<i4")): f.write(A.tobytes())
    print("ECRIT", nom, [(len(l["V"]), len(l["F"])) for l in lods], f"{(OUT / f'{nom}.bete').stat().st_size / 1e6:.1f} Mo", flush=True)
def eclater(o, champs):
    """Un sommet par couple (sommet, uv), normales lissées. champs : tableaux par sommet."""
    me = o.data; me.calc_loop_triangles(); u = me.uv_layers[0].data; vus = {}; ordre = []; U = []; F = []
    for t in me.loop_triangles:
        f = []
        for li in t.loops:
            v = me.loops[li].vertex_index; q = u[li].uv; k = (v, round(q[0], 5), round(q[1], 5)); i = vus.get(k)
            if i is None: i = vus[k] = len(ordre); ordre.append(v); U.append((q[0], q[1]))
            f.append(i)
        F.append(f)
    ordre = np.array(ordre); return ordre, np.array(U), np.array(F), {k: a[ordre] for k, a in champs.items()}
def normales(V, F):
    n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); N = np.zeros_like(V)
    for k in range(3): np.add.at(N, F[:, k], n)
    return N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-12)
def simplifier(o, W, H, E, cible, visage=1.0):
    """Copie allégée ; la tête et les pieds gardent plus de détail."""
    a = o.copy(); a.data = o.data.copy(); bpy.context.collection.objects.link(a); a.vertex_groups.clear(); g = a.vertex_groups.new(name="d"); t = W[:, NOM["tete"]] + W[:, NOM["machoire"]] + W[:, NOM["oreilleG"]] + W[:, NOM["oreilleD"]]; t = 1 - np.clip(t, 0, 1) * visage
    for i, x in enumerate(t): g.add([i], float(x), "REPLACE")
    n = tris(a); actif(a); m = a.modifiers.new("m", "DECIMATE"); m.ratio = min(1, cible / n)
    if visage > 0: m.vertex_group = "d"; m.vertex_group_factor = .8
    m.use_symmetry = False; m.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier="m"); return a
def transferer(V, W, P):
    kd = KDTree(len(V)); [kd.insert(v, i) for i, v in enumerate(V)]; kd.balance(); r = np.zeros((len(P), NB))
    for i, p in enumerate(P):
        for _, j, d in kd.find_n(p, 4): r[i] += W[j] / (d + 1e-4)
    return quatre(r / r.sum(1, keepdims=True))
def voisins(V, P, n=4):
    kd = KDTree(len(V)); [kd.insert(v, i) for i, v in enumerate(V)]; kd.balance(); I = np.zeros((len(P), n), int); D = np.zeros((len(P), n))
    for i, p in enumerate(P):
        for k, (_, j, d) in enumerate(kd.find_n(p, n)): I[i, k] = j; D[i, k] = 1 / (d + 1e-4)
    return I, D / D.sum(1, keepdims=True)
def triangles(o): o.data.calc_loop_triangles(); return np.array([t.vertices for t in o.data.loop_triangles])

# ------------------------------------------------------------------ chevreuil : chevrette, brocard, faon ; biche et cerf
def pelage(P, N, W, base):
    """Mèches de poil : bruit étiré dans le sens du poil. Renvoie la hauteur du poil (0-1) et la clarté des mèches."""
    jambe = lisse(.35, .8, W[:, 1]); tete = lisse(.4, .8, W[:, 0]); s = base
    a = fbm(P * np.array([s, s * .13, s * .62]), 3, 1); b = fbm(P * np.array([s, s, s * .14]), 3, 5); c = fbm(P * np.array([s * 1.6, s * .30, s * 1.6]), 3, 9); h = a * (1 - jambe) * (1 - tete) + b * jambe * (1 - tete) + c * tete
    return np.clip((h - .5) * 2.0 + .5, 0, 1)
def melange(c, d, m): return c + (np.asarray(d) - c) * m[:, None]
CHEVREUIL = dict(dos=(.235, .118, .050), flanc=(.330, .175, .078), ventre=(.52, .40, .27), cou=(.27, .175, .105), patte=(.36, .215, .110), miroir=(.70, .62, .50), gorge=(.46, .37, .28), face=(.235, .150, .092), front=(.150, .092, .055))
def peindre_chevreuil(P, N, W, pal, faon=False):
    """P, N : position et normale au repos, chez l'adulte. W : tête, jambe, oreilles, cou, mâchoire."""
    x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; y = np.where((y > .515) & (z > .72), .515 + (y - .515) / MUSEAU, y); tete, jambe, oreille, cou = W[:, 0], W[:, 1], W[:, 2], W[:, 3]; n = fbm(P * 9, 4, 3); q = fbm(P * 34, 3, 7); C = np.tile(np.array(pal["flanc"]), (len(P), 1))
    h = z + (n - .5) * .05; C = melange(C, pal["dos"], lisse(.58, .74, h) * lisse(-.3, .55, N[:, 2])); C = melange(C, pal["ventre"], lisse(.50, .385, h) * lisse(.15, -.6, N[:, 2]) * (1 - jambe)); C = melange(C, pal["cou"], cou * .85); C = melange(C, pal["patte"], lisse(.45, .25, z) * .9)
    # face interne des pattes plus claire, dos des canons sombre, sabots noirs
    C = melange(C, np.array(pal["patte"]) * 1.45, jambe * lisse(.0, -.7, N[:, 0] * np.sign(P[:, 0])) * lisse(.12, .3, z) * .6); C = melange(C, np.array(pal["dos"]) * .55, lisse(.12, .05, z + (q - .5) * .03) * .55); sabot = lisse(.036, .028, z + (q - .5) * .006); C = melange(C, (.018, .015, .013), sabot)
    # miroir clair autour de la queue (crème au printemps), sans queue visible
    r = np.sqrt(((x) / .085) ** 2 + ((z - .60) / .105) ** 2) + (q - .5) * .55; mir = lisse(1.12, .62, r) * lisse(-.24, -.30, y); C = melange(C, pal["miroir"], mir * (.45 if faon else .80))
    # gorge et tête : museau noir, lèvres et menton blancs, tour de l'œil, front sombre
    C = melange(C, pal["gorge"], lisse(.10, .0, np.sqrt((x / .8) ** 2 + ((y - .475) * 1.4) ** 2 + ((z - .80) * 1.0) ** 2)) * lisse(.1, .8, N[:, 1]) * cou * .8); T = lisse(.45, .8, tete + W[:, 4] * .9)
    C = melange(C, pal["face"], T); haut = z - (.905 + (y - .52) * -.12); C = melange(C, pal["front"], T * lisse(.03, .07, haut) * lisse(.60, .47, y) * .8); C = melange(C, np.array(pal["front"]) * .8, T * lisse(.012, .04, haut) * lisse(.030, .010, x) * lisse(.50, .60, y) * .7)
    joue = T * lisse(.0, -.035, haut + .008) * lisse(.62, .44, y); C = melange(C, np.array(pal["ventre"]) * .8, joue * .55); nez = np.maximum(lisse(.604, .611, y + (q - .5) * .004) * lisse(-.014, -.008, haut) * lisse(.0205, .0155, x), lisse(.600, .610, y) * lisse(.0035, .0015, np.abs(haut + .021)) * .8); blanc = T * lisse(.578, .600, y) * lisse(-.006, -.022, haut); C = melange(C, (.62, .57, .50), blanc * .85); C = melange(C, np.array(pal['front']) * .55, T * lisse(.560, .600, y) * lisse(-.012, .0, haut) * .75); d = np.sqrt(((y - .521) / 1.25) ** 2 + (z - .948) ** 2); C = melange(C, (.040, .028, .020), T * lisse(.0215, .0165, d)); C = melange(C, np.array(pal['ventre']) * .85, T * lisse(.034, .026, d) * lisse(.020, .025, d) * .45)
    C = melange(C, (.016, .014, .013), nez * T); C = melange(C, (.003, .002, .002), T * lisse(1.2, .7, np.hypot((x - .0105 - .25 * np.maximum(haut, 0)) / .0036, (haut - .001) / .0052)) * lisse(.603, .609, y))
    # oreilles : dos brun-gris bordé de noir, intérieur blanc
    dedans = oreille * lisse(-.05, .45, N[:, 1]); C = melange(C, (.175, .125, .085), oreille); C = melange(C, (.60, .53, .44), dedans * (.55 + .45 * q))
    if faon:
        C = C * (.86, .74, .62); taches = np.zeros(len(P))   # rangées de taches blanches le long du dos et des flancs
        rng = np.random.RandomState(7); L = []
        for rang, (h0, ec, r0) in enumerate(((.700, .046, .0125), (.655, .052, .0135), (.605, .056, .014), (.555, .062, .013), (.51, .07, .011))):
            yy = -.27 + rng.uniform(0, .03)
            while yy < .33: L.append((yy, h0 + .016 * math.sin(yy * 14 + rang) + rng.normal(0, .010), r0 * .80 * rng.uniform(.55, 1.25))); yy += ec * rng.uniform(.65, 1.45)
        for (a, b, r) in L: d = np.sqrt(((y - a) / 1.25) ** 2 + (z - b) ** 2) + (q - .5) * .012; taches = np.maximum(taches, lisse(r * 1.35, r * .55, d))
        C = melange(C, (.66, .58, .47), taches * (1 - jambe) * (1 - T) * .92)
    m = pelage(P, N, W, 430); fin = fbm(P * 800, 2, 11); C = C * (.70 + .46 * m + .16 * fin)[:, None] * (.80 + .40 * n)[:, None]
    ras = np.maximum(sabot, nez * T); return np.concatenate([srgb(C), np.where(ras > .5, 0, m * .8 + fin * .2)[:, None]], 1)
def yeux(H, taille, c, dehors, uv=(.985, .985, .012)):
    V, N, U, F = [], [], [], []
    for s in (1, -1):
        v, n, u, f = oeil(np.array(c) * (s, 1, 1), np.array(dehors) * (s, 1, 1), taille, uv); k = len(V); V += v; N += n; U += u; F += [(a + k, b + k, d + k) for a, b, d in f]
    return np.array(V), np.array(N), np.array(U), np.array(F)
def iris(I, couleur, fente, pupille=(.012, .010, .012)):
    """Dessine l'iris dans le coin réservé de la texture."""
    N = len(I); Y, X = np.mgrid[0:N, 0:N]; u = ((X + .5) / N - .985) / .012; v = ((Y + .5) / N - .985) / .012; r = np.hypot(u, v); m = (np.abs(u) < 1.25) & (np.abs(v) < 1.25); p = np.hypot(u / fente[0], v / fente[1]); c = np.where((p < 1)[..., None], srgb(pupille), np.where((r < .82)[..., None], srgb(couleur) * (1.1 - .5 * r)[..., None], srgb((.02, .015, .013)))); I[m, :3] = c[m]; I[m, 3] = 0
def bois_chevreuil(H, J):
    """Bois courts à trois pointes, perlés à la base."""
    V, F = [], []; base = np.array(J["tete"]) + (0, .045, .095)
    def tige(pts, rs, n=9):
        for i, (p, r) in enumerate(zip(pts, rs)):
            d = Vector(np.array(pts[min(i + 1, len(pts) - 1)]) - np.array(pts[max(i - 1, 0)])).normalized(); q = d.to_track_quat("Z", "Y")
            for k in range(n): a = k / n * 2 * math.pi; e = q @ Vector((math.cos(a), math.sin(a), 0)); V.append(np.array(p) + np.array(e) * r * (1 + .16 * math.sin(k * 5.3 + i * 2.1)))
        b = len(V) - n * len(pts)
        for i in range(len(pts) - 1):
            for k in range(n): a, c = b + i * n + k, b + i * n + (k + 1) % n; F.extend([(a, c, a + n), (c, c + n, a + n)])
    for s in (1, -1):
        g = lambda x, y, z: base + np.array([s * x, y, z]); t = [g(.022, 0, -.02), g(.024, 0, 0), g(.026, -.002, .012), g(.034, -.006, .055), g(.042, -.006, .10), g(.046, -.016, .145), g(.044, -.03, .19), g(.043, -.036, .212)]; tige(t, [.0105, .0180, .0130, .0098, .0086, .0068, .0040, .0008]); tige([g(.041, -.004, .095), g(.044, .018, .116), g(.046, .034, .142), g(.046, .040, .156)], [.007, .0058, .0036, .0008]); tige([g(.045, -.014, .142), g(.049, -.036, .158), g(.052, -.052, .180)], [.0062, .0045, .0008])
    return np.array(V), np.array(F)
def rainures(h, w):
    """Bois : gouttières dans le sens de la longueur, perlures serrées à la base."""
    g = np.random.RandomState(3); Y, X = np.mgrid[0:h, 0:w]; P = np.stack([X.ravel() * .02, Y.ravel() * .42, 0 * X.ravel()], 1); a = fbm(P, 3, 5).reshape(h, w); Q = np.stack([X.ravel() * .42, Y.ravel() * .55, 0 * X.ravel()], 1); b = fbm(Q, 2, 9).reshape(h, w); base = lisse(.22, .05, X / w); return ((.45 + 1.1 * a) * (1 - base) + base * (.25 + 1.6 * lisse(.35, .7, b)))[..., None]
def famille(nom_base, o, V, J, B, variantes, peindre, niveaux=(14000, 3200, 900), taille_tex=1024, flux_tete=(0, -1, .15), yeux_de=None):
    """Poids, dépliage, peinture et écriture de chaque variante (adulte ou petit)."""
    t0 = time.time(); poser(o, V); H = np.array([J[n] for n, _ in OS]); E = bouts(J, B); n0 = tris(o)
    if n0 > 60000: appliquer(o, "DECIMATE", ratio=60000 / n0, use_collapse_triangulate=True)
    W = poids(o, J, E); V = tableau(o); print(f"  poids {time.time() - t0:.0f} s, {n0} -> {tris(o)} triangles", flush=True); L = []
    for cible in niveaux:
        a = simplifier(o, W, H, E, cible, .42 if not L else 0.0); Va = tableau(a); L.append((a, Va, transferer(V, W, Va), voisins(V, Va)))
    Fh = triangles(o)
    # la peinture est calculée sur le niveau le plus fin, au repos chez l'adulte, puis partagée par tous
    for a, *_ in L: deplier(a)
    print(f"  niveaux {[tris(a) for a, *_ in L]} {time.time() - t0:.0f} s", flush=True)
    for v in variantes:
        lods = []; textures = []
        Vh, _, _ = metamorphose(V, W, H, E, v['spec'], v.get('echelle', 1), v.get('tourne')); Nh = normales(Vh, Fh)
        for k, (a, Va, Wa, (Iv, Dv)) in enumerate(L):
            ordre, U, F, c = eclater(a, dict(V=Va, W=Wa)); N = normales(c["V"], F)
            # normales continues aux coutures
            cle = {}; S = np.zeros((len(Va), 3)); np.add.at(S, ordre, N); S /= np.maximum(np.linalg.norm(S, axis=1, keepdims=True), 1e-9); N = S[ordre]; w = c["W"]; g = lambda *n: sum(w[:, NOM[x]] for x in n)
            zones = np.stack([g("tete"), sum(w[:, NOM[p + q]] for p in ("AG", "AD", "PG", "PD") for q in ("_avant", "_canon", "_pied", "_jambe") if p + q in NOM), g("oreilleG", "oreilleD"), g("cou1", "cou2"), g("machoire")], 1)
            V2, H2, E2 = metamorphose(c["V"], w, H, E, v["spec"], v.get("echelle", 1), v.get("tourne")); S = (Nh[Iv] * Dv[..., None]).sum(1); S /= np.maximum(np.linalg.norm(S, axis=1, keepdims=True), 1e-9); N2 = S[ordre]; T = taille_tex >> k
            if v.get("retouche"): V2 = v["retouche"](V2, w, H2)
            C = np.concatenate([c["V"], N, zones], 1)[None]; me = a.data; P0 = np.concatenate([Va, S * 0, np.zeros((len(Va), 5))], 1); P0 = np.zeros((len(Va), 11)); P0[ordre] = C[0]; I, M = etaler(a, T, P0); K = I[M]; Q = K[:, 3:6] / np.maximum(np.linalg.norm(K[:, 3:6], axis=1, keepdims=True), 1e-6); im = np.zeros((T, T, 4), np.float32); im[M] = v["peindre"](K[:, :3], Q, K[:, 6:]); im = deborder(im, M, 10 if k == 0 else 5); textures.append((k, T, im))
            # sens du poil : vers l'arrière et le bas, vers le bas sur les pattes, vers l'arrière sur la tête
            j = lisse(.35, .8, zones[:, 1])[:, None]; t = lisse(.3, .7, zones[:, 0] + zones[:, 4])[:, None]; f = np.array([0, -1, -.42]) * (1 - j) * (1 - t) + np.array([0, -.12, -1]) * j * (1 - t) + np.array(flux_tete) * t; f = f - N2 * (f * N2).sum(1, keepdims=True); f /= np.maximum(np.linalg.norm(f, axis=1, keepdims=True), 1e-6)
            pl = v["poil"]; poil = (pl(c["V"], w) if callable(pl) else pl) * (1 - .55 * j[:, 0]) * (1 - .55 * t[:, 0]) * (1 - .4 * lisse(.3, .7, zones[:, 2])); ras = v.get("ras"); poil = np.where(ras(c["V"], w) if ras else False, 0, poil); V2 = V2 + N2 * (poil * v.get("gonfle", 0) * (k > 0))[:, None]; l = dict(V=V2, N=N2, U=U, flux=f, poil=poil, brillant=np.zeros(len(V2)), W=w, F=F)
            if k < 2 and v.get("oeil"):
                y = v["oeil"]; i = NOM["tete"]; A = np.array(y["c"]); r = y["r"]; centre = metamorphose(c["V"], w, H, E, v["spec"], v.get("echelle", 1), v.get("tourne"), ("tete", y["c"])); t = BVHTree.FromPolygons([tuple(p) for p in V2], [tuple(x) for x in F]).ray_cast(Vector((1, centre[1], centre[2])), Vector((-1, 0, 0))); centre = np.array([t[0].x - y.get('enfonce', .55) * r, centre[1], centre[2]]) if t[0] else centre; ev, en, eu, ef = yeux(H2, r, centre, y["dehors"]); m = len(l["V"]); we = np.zeros((len(ev), NB)); we[:, i] = 1; l = dict(V=np.concatenate([l["V"], ev]), N=np.concatenate([l["N"], en]), U=np.concatenate([l["U"], eu]), flux=np.concatenate([l["flux"], en]), poil=np.concatenate([l["poil"], np.zeros(len(ev))]), brillant=np.concatenate([l["brillant"], np.ones(len(ev))]), W=np.concatenate([l["W"], we]), F=np.concatenate([l["F"], ef + m]))
            if v.get("bois") and k < 2:
                bv, bf, *clair = v["bois"](H2, {n: H2[i] for i, (n, _) in enumerate(OS)}); m = len(l["V"]); we = np.zeros((len(bv), NB)); we[:, NOM["tete"]] = 1; z0, z1 = bv[:, 2].min(), bv[:, 2].max(); bn = normales(bv, bf); bu = np.stack([0 * bv[:, 2], .963 + .027 * np.abs(np.arctan2(bn[:, 0], bn[:, 1])) / np.pi], 1); bu[:, 0] = .02 + .4 * (clair[0] if clair else (bv[:, 2] - z0) / (z1 - z0)); l = dict(V=np.concatenate([l["V"], bv]), N=np.concatenate([l["N"], bn]), U=np.concatenate([l["U"], bu]), flux=np.concatenate([l["flux"], bv * 0]), poil=np.concatenate([l["poil"], np.zeros(len(bv))]), brillant=np.concatenate([l["brillant"], np.full(len(bv), .25)]), W=np.concatenate([l["W"], we]), F=np.concatenate([l["F"], bf + m]))
            lods.append(l)
        # une texture par niveau, rangées dans le même fichier : 0 à gauche, 1 et 2 à droite
        for k, T, im in textures:
            if k < 2 and v.get("oeil"): iris(im, v["oeil"]["iris"], v["oeil"]["fente"])
            b = slice(int(.960 * T), int(.993 * T)); X = np.arange(T) / T; c = np.array([.075, .048, .030]) * (1 - lisse(.25, .42, X)[:, None]) + np.array([.42, .36, .27]) * lisse(.25, .42, X)[:, None]; im[b, :, :3] = np.where((X < .45)[None, :, None], srgb(c[None] * rainures(b.stop - b.start, T)), im[b, :, :3]); im[b, :int(.45 * T), 3] = 0; enregistrer(f"{v['nom']}_{k}.png", im)
        ecrire(v["nom"], lods, H2, E2); json.dump({n: [round(float(x), 4) for x in (H2[i][0], H2[i][2], -H2[i][1])] + [round(float(x), 4) for x in (E2[i][0], E2[i][2], -E2[i][1])] for i, (n, _) in enumerate(OS)}, open(OUT / f"{v['nom']}.json", "w"))
    print(f"FAIT {nom_base} {time.time() - t0:.0f} s", flush=True)

MUSEAU = 1.20   # longueur du museau, repliée avant de peindre
def forme(P):
    """Affine la sculpture de base : canons plus minces, articulations marquées, museau de cervidé."""
    P = np.array(P, float); x, y, z = P[..., 0].copy(), P[..., 1].copy(), P[..., 2].copy(); s = np.sign(x)
    av = lisse(.24, .16, y) * 0; k = lisse(.40, .20, z) * lisse(.035, .05, np.abs(x)); a = y > .05   # pattes : canons plus fins, articulations marquées
    axe_y = np.where(a, np.interp(z, [.0, .06, .235, .44], [.262, .230, .236, .235]), np.interp(z, [0, .06, .28, .46], [-.205, -.243, -.279, -.18])); axe_x = s * np.where(a, np.interp(z, [0, .06, .235, .44], [.090, .090, .0865, .088]), np.interp(z, [0, .06, .28, .46], [.0955, .0955, .0875, .09])); g = 1 - .30 * k * (1 - .45 * np.exp(-((z - np.where(a, .235, .285)) / .035) ** 2) - .35 * np.exp(-((z - .05) / .03) ** 2)); y = axe_y + (y - axe_y) * np.where(k > 0, g, 1); x = np.where(k > 0, axe_x + (x - axe_x) * g, x)
    m = lisse(.50, .58, y) * (z > .72); y = np.where(z > .72, np.where(y > .515, .515 + (y - .515) * .76, y), y); z = np.where(m > 0, .905 + (z - .905) * (1 + .10 * m), z); z = z + .013 * np.exp(-((y - .552) / .022) ** 2) * lisse(.915, .940, z) * (y > .5); x = x * (1 + .22 * lisse(.60, .635, y) * (z > .72))   # museau plus court, nez large
    z = z * (1 + .035 * lisse(0, -.24, y) * (z < .80)); m = (y > .515) & (z > .72); f = lisse(.555, .62, y) * m; x = x * (1 - .20 * f); z = np.where(m, .902 + (z - .902) * (1 - .14 * f), z); y = np.where(m, .515 + (y - .515) * MUSEAU, y); return np.stack([x, y, z], -1)
def chevreuil():
    o, V, J, B = cerf()
    V = forme(V); J = {k: forme(p) for k, p in J.items()}; B = {k: forme(p) for k, p in B.items()}
    ras = lambda V, w: V[:, 2] < .032; o_ = dict(c=(.0372, .521, .948), dehors=(.93, .36, .12), r=.0165, enfonce=.70, iris=(.035, .018, .010), fente=(.75, .42)); oreille = dict(oreille=(1.28, 1.30), queue1=(.5, .8), queue2=(.4, .8), queue3=(.3, .8))
    P = CHEVREUIL; faon = dict(oreille=(1.22, 1.28), tete=(1.16, 1.36), machoire=(1.0, 1.25), cou1=(.72, .66), cou2=(.78, .74), rein=(.84, .72), bassin=(.86, .74), poitrail=(.80, .70), queue1=(.5, .8), queue2=(.4, .8), queue3=(.3, .8)); faon.update({p + s: v for p in ("AG", "AD", "PG", "PD") for s, v in (("_epaule", (.88, .78)), ("_hanche", (.88, .78)), ("_bras", (.95, .80)), ("_cuisse", (.95, .80)), ("_avant", (1.06, .84)), ("_jambe", (1.04, .82)), ("_canon", (1.10, .92)), ("_pied", (.95, .92)))})
    famille("chevreuil", o, V, J, B, [
        dict(nom="chevrette", spec=dict(oreille, cou1=(1, .90), cou2=(1, .92)), peindre=lambda P_, N, W: peindre_chevreuil(P_, N, W, P), poil=.012, ras=ras, oeil=o_),
        dict(nom="brocard", spec=dict(oreille, cou1=(1, 1.08), cou2=(1, 1.04), tete=(1.02, 1.03)), peindre=lambda P_, N, W: peindre_chevreuil(P_, N, W, dict(P, flanc=(.36, .165, .062), dos=(.27, .115, .042), front=(.11, .07, .045))), poil=.012, ras=ras, oeil=o_, bois=bois_chevreuil),
        dict(nom="faon", spec=faon, echelle=.60, peindre=lambda P_, N, W: peindre_chevreuil(P_, N, W, P, True), poil=.011, ras=ras, oeil=dict(o_, r=.0136, enfonce=.66))], None)
if __name__ == "__main__":
    sys.modules["betes"] = sys.modules["__main__"]; sys.path.insert(0, str(pathlib.Path(__file__).parent)); import especes, cerfs, ecureuil; ESPECES = dict(ecureuil=ecureuil.ecureuil, chevreuil=chevreuil, cerf=cerfs.cerf_elaphe, renard=especes.renard, sanglier=especes.sanglier)
    for n in sys.argv[sys.argv.index("--") + 1:]: ESPECES[n]()
