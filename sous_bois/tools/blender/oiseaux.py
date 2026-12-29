"""Oiseaux : un corps de rouge-gorge modélisé, re-proportionné et repeint pour chaque espèce.
blender -b --factory-startup -P tools/blender/oiseaux.py -- rougegorge merle ... (ou « tous »)
Repère de travail : l'oiseau regarde +Y, pattes sur z = 0, en « unités rouge-gorge » (1 u = 2,37 cm).
Le détail des plumes vient de la texture d'origine (rapport à la moyenne locale) ; la couleur vient de plumages.py."""
import bpy, sys, math, json, struct, time, pathlib, numpy as np
R = pathlib.Path(__file__).resolve().parents[2]; SRC = R / "donnees/animaux"; OUT = R / "game/assets/oiseaux"; OUT.mkdir(parents=True, exist_ok=True); U0 = .0237; T = 1024
def lisse(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def lin(c): c = np.asarray(c, float); return np.where(c < .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def srgb(c): c = np.clip(np.asarray(c, float), 0, 1); return np.where(c < .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
def hx(h): return lin([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
def normales(V, F):
    N = np.zeros_like(V); a, b, c = V[F[:, 0]], V[F[:, 1]], V[F[:, 2]]; n = np.cross(b - a, c - a); [np.add.at(N, F[:, i], n) for i in range(3)]; return N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-12)
def flou(I, M, s):
    """Moyenne locale à l'intérieur du masque (trois passes de moyenne mobile)."""
    def boite(A, r):
        for ax in (0, 1): c = np.cumsum(np.concatenate([np.zeros_like(np.take(A, [0], ax)), A], ax), ax); n = A.shape[ax]; i = np.arange(n); a = np.clip(i - r, 0, n); b = np.clip(i + r + 1, 0, n); A = (np.take(c, b, ax) - np.take(c, a, ax)) / np.expand_dims((b - a), tuple(k for k in range(A.ndim) if k != ax))
        return A
    A = I * M; W = M.astype(np.float64)
    for _ in range(3): A = boite(A, s); W = boite(W, s)
    return A / np.maximum(W, 1e-4)

# ---- le modèle de départ, une fois pour toutes
NECK = np.array([0, .30, 2.55]); TETE = np.array([0, .72, 2.90]); BEC = np.array([0, 1.26, 2.86]); GAPE = np.array([0, 1.18, 2.80]); QUEUE = np.array([0, -1.93, 1.30]); HANCHE = np.array([0, -.64, .82]); EPAULE = np.array([.58, .42, 2.22]); CORPS = np.array([0, -.30, 1.90]); AXE = np.array([0, .855, .519]); DOS = np.array([0, -.519, .855])
class Base: pass
def charger():
    b = Base(); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=str(SRC / "rougegorge.glb")); o = bpy.data.objects["Object_4"]; me = o.data; n = len(me.vertices); P = np.array([o.matrix_world @ v.co for v in me.vertices]); P = np.stack([-(P[:, 0] + .158), -P[:, 1], P[:, 2]], 1)
    F = np.array([list(p.vertices) for p in me.polygons]); uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2); UV = np.zeros((n, 2)); UV[F.ravel()] = uv
    def composantes(G, m):
        par = np.arange(m)
        def f(a):
            while par[a] != a: par[a] = par[par[a]]; a = par[a]
            return a
        for x, y, z in G: r = f(x); par[f(y)] = r; par[f(z)] = r
        return np.array([f(i) for i in range(m)])
    _, inv = np.unique(np.round(P, 4), axis=0, return_inverse=True); inv = inv.ravel(); piece = composantes(inv[F], inv.max() + 1)[inv]; ile = composantes(F, n)
    # famille de chaque pièce : corps, aile, couvertures, queue, griffes ; puis bec, oeil, patte par îlot de dépliage
    REG = np.zeros(n, int); IDX = np.zeros(n)   # 0 corps, 1 rémiges, 2 couvertures, 3 petites couvertures, 4 queue, 5 bec, 6 oeil, 7 patte
    for p in np.unique(piece):
        m = piece == p; q = P[m]; k = m.sum(); lo, hi = q.min(0), q.max(0)
        if hi[1] < 0 and lo[1] < -3.2: REG[m] = 4; IDX[m] = q[q[:, 1] < -3][:, 0].mean()
        elif lo[2] > .7 and lo[1] < -1.8 and k < 4000: REG[m] = 1
        elif lo[2] > 1.4 and hi[2] < 2.2 and k < 4000: REG[m] = 2
        elif lo[2] > 1.6 and k < 4000: REG[m] = 3
        elif hi[2] < .2: REG[m] = 7
    corps = REG == 0
    for i in np.unique(ile[corps]):
        m = (ile == i) & corps; q = P[m]; lo, hi = q.min(0), q.max(0)
        if hi[2] < 1.0: REG[m] = 7
        elif lo[1] > 1.05: REG[m] = 5
        elif np.linalg.norm(q.mean(0) * [0, 1, 1] - [0, .83, 2.934]) < .15 and (hi - lo).max() < .35: REG[m] = 6
    x = sorted(set(IDX[REG == 4])); IDX = np.where(REG == 4, np.interp(IDX, [min(x), max(x)], [-1, 1]), 0)
    for r in range(8): print("  région", r, (REG == r).sum())
    b.P, b.F, b.UV, b.REG, b.IDX, b.inv, b.ile = P, F, UV, REG, IDX, inv, ile; im = bpy.data.images["Image_0"]; a = np.array(im.pixels[:], np.float32).reshape(im.size[1], im.size[0], 4); b.img = lin(a[..., :3]); return b

def etaler(UV, F, C, n):
    """Peint des valeurs de sommets dans l'espace de dépliage."""
    I = np.zeros((n, n, C.shape[1])); M = np.zeros((n, n), bool); U = UV * n - .5
    for t in F:
        a, b, c = U[t]; x0, y0 = np.floor(np.minimum(np.minimum(a, b), c)).astype(int); x1, y1 = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int); x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, n - 1), min(y1, n - 1); d = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(d) < 1e-9 or x1 < x0 or y1 < y0: continue
        X, Y = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1)); w1 = ((X - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (Y - a[1])) / d; w2 = ((b[0] - a[0]) * (Y - a[1]) - (X - a[0]) * (b[1] - a[1])) / d; w0 = 1 - w1 - w2; k = (w0 > -.02) & (w1 > -.02) & (w2 > -.02)
        if k.any(): I[Y[k], X[k]] = w0[k, None] * C[t[0]] + w1[k, None] * C[t[1]] + w2[k, None] * C[t[2]]; M[Y[k], X[k]] = True
    return I, M
def deborder(I, M, n=8):
    for _ in range(n):
        S = np.zeros_like(I); W = np.zeros(M.shape)
        for dy, dx in ((0, 1), (1, 0), (0, -1), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)): Ms = np.roll(M, (dy, dx), (0, 1)); S += np.roll(I, (dy, dx), (0, 1)) * Ms[..., None]; W += Ms
        k = ~M & (W > 0); I[k] = S[k] / W[k, None]; M = M | k
    return I
def alleger(b, cible, garde=.5):
    """Simplifie en gardant dépliage et régions ; la tête et les pattes sont protégées."""
    m = bpy.data.meshes.new("a"); ordre = np.arange(len(b.P)); V = np.zeros((b.inv.max() + 1, 3)); V[b.inv] = b.P; G = b.inv[b.F]; ok = (G[:, 0] != G[:, 1]) & (G[:, 1] != G[:, 2]) & (G[:, 0] != G[:, 2]); G = G[ok]; F = b.F[ok]; m.from_pydata(V.tolist(), [], G.tolist()); m.update(); u = m.uv_layers.new(name="u"); u.data.foreach_set("uv", b.UV[F.ravel()].astype(np.float32).ravel()); at = m.attributes.new("reg", "INT", "FACE"); at.data.foreach_set("value", b.REG[F[:, 0]]); at = m.attributes.new("idx", "FLOAT", "FACE"); at.data.foreach_set("value", b.IDX[F[:, 0]].astype(np.float32)); o = bpy.data.objects.new("a", m); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.objects.active = o
    if len(m.polygons) != len(G): print("  faces perdues", len(G) - len(m.polygons))
    if garde: g = o.vertex_groups.new(name="g"); reg = np.zeros(len(V), int); reg[b.inv] = b.REG; w = np.where(np.isin(reg, (5, 6)), 1, np.where((V[:, 1] > .3) & (reg == 0), .6, np.where(reg == 7, 0, .15))); [g.add([i], float(w[i]), "REPLACE") for i in range(len(V))]
    d = o.modifiers.new("d", "DECIMATE"); d.ratio = cible / len(m.polygons); d.use_collapse_triangulate = True
    if garde: d.vertex_group = "g"; d.invert_vertex_group = True; d.vertex_group_factor = garde
    dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg).to_mesh(); e.calc_loop_triangles(); nl = len(e.loops); uv = np.empty(nl * 2, np.float32); e.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2); vi = np.empty(nl, np.int32); e.loops.foreach_get("vertex_index", vi); co = np.empty(len(e.vertices) * 3, np.float32); e.vertices.foreach_get("co", co); co = co.reshape(-1, 3).astype(float); tl = np.array([t.loops for t in e.loop_triangles]); tp = np.array([t.polygon_index for t in e.loop_triangles]); rg = np.empty(len(e.polygons), np.int32); e.attributes["reg"].data.foreach_get("value", rg); ix = np.empty(len(e.polygons), np.float32); e.attributes["idx"].data.foreach_get("value", ix)
    Lr = np.zeros(nl, int); Lr[tl.ravel()] = np.repeat(rg[tp], 3); Li = np.zeros(nl); Li[tl.ravel()] = np.repeat(ix[tp], 3); cle = np.concatenate([vi[:, None], np.round(uv * 8192).astype(int), Lr[:, None]], 1); _, prem, inv = np.unique(cle, axis=0, return_index=True, return_inverse=True); r = Base(); r.P = co[vi[prem]]; r.UV = uv[prem].astype(float); r.REG = Lr[prem]; r.IDX = Li[prem]; r.F = inv.ravel()[tl]; r.som = vi[prem]; r.FS = vi[tl]; r.S = co; bpy.data.objects.remove(o); return r

# ---- proportions
def tourner(P, c, a):
    """Rotation autour de l'axe X passant par c (angle positif : l'avant monte)."""
    y, z = P[..., 1] - c[1], P[..., 2] - c[2]; k, s = np.cos(a), np.sin(a); return np.stack([P[..., 0], c[1] + y * k - z * s, c[2] + y * s + z * k], -1)
def former(P, REG, IDX, f):
    """Applique les proportions d'une espèce. REG peut être un entier (pour un point du squelette)."""
    P = np.array(P, float); REG = np.broadcast_to(REG, P.shape[:-1]); g = lambda k, d: f.get(k, d); patte = REG == 7; p0 = P.copy()
    # tronc : largeur, épaisseur, longueur le long de l'axe du corps
    sx, sh, sl = g("corps", (1, 1, 1)); d = P - CORPS; a = d @ AXE; h = d @ DOS; q = np.stack([P[..., 0] * sx, CORPS[1] + a * sl * AXE[1] + h * sh * DOS[1], CORPS[2] + a * sl * AXE[2] + h * sh * DOS[2]], -1); ventre = g("ventre", 0) * np.exp(-((a + .1) / .9) ** 2) * lisse(.1, -.8, h); q[..., 1] -= ventre * DOS[1]; q[..., 2] -= ventre * DOS[2]
    t = former_tete = lisse(1.15, .60, np.linalg.norm(p0 - TETE, axis=-1)) if P.ndim > 1 else 1.0
    P = np.where(patte[..., None] & (P[..., 2:3] < .7), P * [1, 1, 1], q)
    # tête : taille autour du cou, puis front et joues
    m = g("tete", 1.0); c = TETE.copy(); da = (c - CORPS) @ AXE; dh = (c - CORPS) @ DOS; c2 = CORPS + AXE * da * sl + DOS * dh * sh; w = np.where(np.isin(REG, (5, 6)), 1.0, np.where(REG == 0, former_tete, 0.0)); hx_ = np.stack([p0[..., 0] * m * g("joues", 1), c2[1] + (p0[..., 1] - c[1]) * m, c2[2] + (p0[..., 2] - c[2]) * m * g("front", 1)], -1); P = P + (hx_ - P) * w[..., None]
    # bec : longueur, hauteur, largeur, courbure, croc
    L, H, W, K = g("bec", (1, 1, 1, 0)); b2 = np.array([0, c2[1] + (BEC[1] - c[1]) * m, c2[2] + (BEC[2] - c[2]) * m * g("front", 1)]); r = P - b2; e = np.maximum(r[..., 1], -.1); fin = np.stack([r[..., 0] * (W + (1 - W) * lisse(.0, -.15, r[..., 1])), r[..., 1] * L, r[..., 2] * (H + (1 - H) * lisse(0, -.15, r[..., 1])) - K * np.maximum(e * L, 0) ** 2 + g("bec_z", 0)], -1) + b2; P = np.where((REG == 5)[..., None], fin, P)
    # oeil
    if g("oeil", 1) != 1: ce = np.stack([np.sign(p0[..., 0]) * (.355 * m * g("joues", 1)), np.full(P.shape[:-1], c2[1] + (.83 - c[1]) * m), np.full(P.shape[:-1], c2[2] + (2.934 - c[2]) * m * g("front", 1))], -1); de = np.linalg.norm(np.stack([np.abs(p0[..., 0]) - .355, p0[..., 1] - .83, p0[..., 2] - 2.934], -1), axis=-1); wo = np.where(REG == 6, 1.0, np.where(REG == 0, lisse(.34, .13, de), 0.0)); P = P + (ce - P) * ((1 - g("oeil", 1)) * wo)[..., None]
    # queue : longueur, largeur, relevée
    L, W, A = g("queue", (1, 1, 0)); d = QUEUE - CORPS; q2 = CORPS + AXE * (d @ AXE) * sl + DOS * (d @ DOS) * sh; ax = np.array([0, -.915, -.403]); r = p0 - QUEUE; a = r @ ax; n = r - a[..., None] * ax; long = np.where(a > 0, a * L * (1 + g("fourche", 0) * (np.abs(IDX) - .5) * lisse(0, 1.4, a)), a * .12); v = q2 + ax * long[..., None] + n * [W, 1, 1] * np.where(a > 0, 1, .5)[..., None]; P = np.where((REG == 4)[..., None], tourner(v, q2, -A), P)
    # aile pliée : longueur depuis l'épaule
    L = g("aile", 1); e0 = EPAULE * [0, 1, 1]; d = e0 - CORPS; e2 = CORPS + AXE * (d @ AXE) * sl + DOS * (d @ DOS) * sh; ax = np.array([0, -.855, -.519]); r = P - e2; a = r @ ax; P = np.where(np.isin(REG, (1, 2, 3))[..., None], P + ax * (np.maximum(a, 0) * (L - 1))[..., None], P)
    # pattes : longueur et épaisseur, le corps suit
    L, E = g("patte", (1, 1)); z = P[..., 2]; bas = np.minimum(z, .72); up = .72 * (L - 1); P = np.stack([P[..., 0], P[..., 1], np.where(patte, bas * L + np.maximum(z - .72, 0), z + up)], -1)
    if E != 1: s = np.sign(p0[..., 0]); cx = s * np.interp(p0[..., 2], [0, .15, .72], [.60, .60, .60]); cy = np.interp(p0[..., 2], [.15, .72], [-.24, -.62]); k = patte & (p0[..., 2] > .16); P[..., 0] = np.where(k, cx + (P[..., 0] - cx) * E, P[..., 0]); P[..., 1] = np.where(k, cy + (P[..., 1] - cy) * E, P[..., 1])
    return P

def poids(P, REG, IDX):
    n = len(P); t = lisse(1.12, .52, np.linalg.norm(P - TETE, axis=1)); W = np.zeros((n, 8)); W[:, 0] = np.where(np.isin(REG, (5, 6)), 1, np.where(REG == 0, t, 0)); W[:, 1] = np.where(REG == 5, lisse(.02, -.03, (P[:, 2] - 2.80) + (P[:, 1] - 1.2) * .03), 0) + np.where(REG == 0, lisse(.10, 0, np.linalg.norm((P - [0, 1.16, 2.72]) * [.6, 1, 1], axis=1) - .10) * lisse(2.80, 2.74, P[:, 2]) * .8, 0)
    W[:, 2] = np.where(REG == 4, lisse(-1.75, -2.2, P[:, 1]), np.where(REG == 0, lisse(-1.55, -2.25, P[:, 1]) * .8, 0)); W[:, 3] = IDX; W[:, 4] = np.where(REG == 1, 1, np.where(REG == 2, .8, np.where(REG == 3, .35, 0))); W[:, 5] = np.where(REG == 7, lisse(.95, .68, P[:, 2]), 0); W[:, 6] = np.where(REG == 0, 1, .2); W[:, 7] = np.sign(P[:, 0]); return W

def aile(f, couleur):
    """Aile ouverte : dix primaires, neuf secondaires, trois tertiaires et deux rangs de couvertures ; plan XY, épaule à l'origine, bout vers +X."""
    env, corde, rond = f.get("env", 3.1), f.get("corde", 1.35), f.get("rond", .55); bras, V, N, C, D, F, I = .40 * env, [], [], [], [], [], []
    def plume(r, ang, L, w, rang, i, t0, t1, z, n=6):
        d = np.array([np.sin(ang), -np.cos(ang)]); s = np.array([d[1], -d[0]]) * -1; b = len(V)
        for k in range(n + 1):
            u = k / n; larg = w * (.55 + .45 * min(1, u * 5)) * math.sqrt(max(0, 1 - max(0, (u - .72) / .28) ** 2.2)); m = r + d * L * u
            for q in (-1, 0, 1): p = m + s * larg * q * (.62 if q > 0 else .38); V.append((p[0], p[1], z - .035 * abs(q) - .05 * u * u)); t = t0 + (t1 - t0) * u; ha, ba = couleur(rang, i, u, q); C.append(ha); D.append(ba); I.append((max(0, min(1, p[0] / env)), u, i, rang))
        for k in range(n):
            for q in range(2): a = b + k * 3 + q; F.extend([(a, a + 1, a + 3), (a + 1, a + 4, a + 3)])
    P0 = np.array([0., 0.]); poignet = np.array([bras, .30 * corde]); bout = np.array([bras + .24 * env, .12 * corde])
    for i in range(9): u = i / 8; r = np.array([.04 * env, -.05]) * (1 - u) + (poignet - [0, .10]) * u; plume(r, .10 + .10 * u, corde * (.92 + .06 * u), .16 * env / 3.1 * 1.25, 1, i / 8, 0, .45, .02 + .004 * i)
    lp = f.get("primaires") or [1 - rond * abs((j / 9) - (.62 if rond > .4 else .80)) ** 1.6 * (1.5 if j / 9 > .62 else .8) for j in range(10)]
    for j in range(10): u = j / 9; r = (poignet - [0, .06]) * (1 - u) + bout * u; ang = .22 + 1.20 * u ** .9; L = (corde * 1.0 * (1 - u) + env * .52 * u) * (.85 + .15 * lp[j]) * (lp[j] ** .5 if u > .85 else 1); plume(r, ang, L, .135 * env / 3.1 * 1.2, 0, u, .45, 1, .03 + .005 * j, 7)
    for rang, n, L, z in ((2, 14, .46, .10), (3, 12, .27, .15)):
        for i in range(n): u = i / (n - 1); r = (poignet * (u / .72) if u < .72 else poignet + (bout - poignet) * ((u - .72) / .28)) + [0, .02]; plume(r, .08 + .9 * max(0, u - .6), corde * L * (1 - .35 * max(0, u - .7) / .3), .17 * env / 3.1, rang, u, 0, 1, z, 4)
    # bord d'attaque : peau et petites plumes, arrondi
    b = len(V); m = 10
    for k in range(m + 1):
        u = k / m; r = poignet * (u / .72) if u < .72 else poignet + (bout - poignet) * ((u - .72) / .28); e = .10 * corde * (1 - .6 * u)
        for q, (dy, dz) in enumerate(((-.9, .17), (.1, .19), (.75, .08), (.35, -.05), (-.6, -.02))): V.append((r[0], r[1] + dy * e, dz * (1 - .4 * u))); ha, ba = couleur(4, u, 0, 0); C.append(ha); D.append(ba); I.append((r[0] / env, 0, u, 4))
    for k in range(m):
        for q in range(4): a = b + k * 5 + q; F.extend([(a, a + 5, a + 1), (a + 1, a + 5, a + 6)])
    return np.array(V, float), np.array(F, int), np.array(C, float), np.array(D, float), np.array(I, float)

def gosier(l, w, f, libres):
    """Bouche d'un oisillon : palais et plancher orange vif, commissures jaunes gonflées, et quelques brins de duvet. Points en unités du modèle, avant proportions."""
    rng = np.random.default_rng(3); P, REG, W, UV, F = [], [], [], [], []; larg = lambda y: np.interp(y, [1.20, 1.28, 1.35, 1.42, 1.49, 1.56, 1.63, 1.67], [.172, .165, .150, .129, .101, .076, .050, .0]); nt, ns = 19, 6; grad, bord, plume = libres
    def ajoute(p, reg, mach, uv, tete=1.0): P.append(p); REG.append(reg); UV.append(uv); v = np.zeros(8); v[0] = tete; v[1] = mach; v[7] = np.sign(p[0]); W.append(v); return len(P) - 1
    def tour(t, z): a = abs(t); y = 1.205 + .465 * (1 - a ** 1.35); return np.array([math.copysign(larg(y), t), y, z])
    for haut in (1, 0):
        b = len(P); m = 0.0 if haut else 1.0
        for i in range(nt):
            t = -1 + 2 * i / (nt - 1); r = tour(t, 2.806 if haut else 2.792)
            for j in range(ns): s = j / (ns - 1); g = np.array([r[0] * .10, 1.13, 2.80]); p = r + (g - r) * s; p[2] += (.055 if haut else -.022) * math.sin(math.pi * min(1, s * 1.05)) + (0 if haut else .030 * math.exp(-(r[0] / .05) ** 2) * math.sin(math.pi * s)); ajoute(p, 5, m + (.5 - m) * s ** 2, grad(s))
        for i in range(nt - 1):
            for j in range(ns - 1): a, c = b + i * ns + j, b + (i + 1) * ns + j; q = [(a, c, a + 1), (c, c + 1, a + 1)]; F += q if haut else [(x, z, y) for x, y, z in q]
        b = len(P); k = 7
        for i in range(nt):
            t = -1 + 2 * i / (nt - 1); r = tour(t, 2.812 if haut else 2.786); a = abs(t); e = .010 + .034 * lisse(.35, .95, a); d = tour(min(1, t + .02), r[2]) - tour(max(-1, t - .02), r[2]); d /= max(np.linalg.norm(d), 1e-6); n = np.array([d[1], -d[0], 0]) * (-1 if n_sens(d, r) else 1)
            for q in range(k): g = q * 2 * math.pi / k; ajoute(r + n * (math.cos(g) * e + e * .3) + np.array([0, 0, math.sin(g) * e * .8]), 5, m, bord)
        for i in range(nt - 1):
            for q in range(k): a, c, a2, c2 = b + i * k + q, b + (i + 1) * k + q, b + i * k + (q + 1) % k, b + (i + 1) * k + (q + 1) % k; F += [(a, a2, c), (a2, c2, c), (a, c, a2), (a2, c, c2)]
    n = normales(l.P, l.F); cand = np.where((l.REG == 0) & (((l.P[:, 2] > 3.02) & (l.P[:, 1] > .2)) | ((n[:, 2] > .55) & (l.P[:, 1] < .3))))[0]
    for i in rng.choice(cand, f.get("brins", 190)):
        p, d = l.P[i], n[i] + rng.normal(0, .45, 3); d /= np.linalg.norm(d); s = np.cross(d, rng.normal(0, 1, 3)); s /= np.linalg.norm(s); L, e = rng.uniform(.22, .62), .010; c = rng.normal(0, .22, 3); b = len(P)
        for u in (0, .5, 1):
            for q in (-1, 1): P.append(p + d * L * u + c * L * u * u + s * e * q * (1 - .85 * u)); REG.append(0); UV.append(plume); W.append(w[i].copy())
        for u in (0, 1): a = b + u * 2; F += [(a, a + 1, a + 2), (a + 1, a + 3, a + 2), (a, a + 2, a + 1), (a + 1, a + 2, a + 3)]
    return np.array(P), np.array(REG), np.array(W), np.array(UV), np.array(F)
def n_sens(d, r): return (d[1] * r[0] - d[0] * (r[1] - 1.2)) < 0
def godot(P): return np.stack([P[..., 0], P[..., 2], -P[..., 1]], -1)
def ecrire(nom, niveaux, piv, ail):
    with open(OUT / f"{nom}.oiseau", "wb") as h:
        h.write(b"OIS1" + struct.pack("<i", len(niveaux))); h.write(godot(np.array(piv)).astype("<f4").tobytes())
        for l in niveaux: h.write(struct.pack("<ii", len(l["P"]), len(l["F"]) * 3)); [h.write(np.asarray(a, "<f4").tobytes()) for a in (godot(l["P"]), godot(l["N"]), np.stack([l["U"][:, 0], 1 - l["U"][:, 1]], 1), l["C"], l["W"])]; h.write(np.asarray(l["F"][:, [0, 1, 2]], "<i4").tobytes())
        V, F, C, D, I = ail; N = normales(V, F); h.write(struct.pack("<ii", len(V), len(F) * 3)); [h.write(np.asarray(a, "<f4").tobytes()) for a in (godot(V), godot(N), I, np.concatenate([C, np.ones((len(C), 1))], 1), np.concatenate([D, np.ones((len(D), 1))], 1))]; h.write(np.asarray(F, "<i4").tobytes())
def image(nom, I):
    n = I.shape[0]; im = bpy.data.images.new("t", n, n, alpha=True); im.pixels.foreach_set(np.clip(I, 0, 1).astype(np.float32).ravel()); im.filepath_raw = str(OUT / nom); im.file_format = "PNG"; im.save(); bpy.data.images.remove(im)

def main(noms):
    import plumages; t0 = time.time(); b = charger(); niv = [alleger(b, 11000, .55), alleger(b, 2600, .6), alleger(b, 620, .3)]; print("  niveaux", [len(l.F) for l in niv], f"{time.time() - t0:.0f} s", flush=True)
    # cartes de l'espace de dépliage, communes à toutes les espèces
    N = normales(np.array(b.P), b.F); gauche = (b.P[:, 0][b.F].mean(1) > 0) | ~np.isin(b.REG[b.F[:, 0]], (1, 2, 3)); C = np.concatenate([b.P, N, b.REG[:, None], b.IDX[:, None]], 1); I, M = etaler(b.UV, b.F[gauche], C, T); lum = b.img @ [.3, .6, .1]; ile, _ = etaler(b.UV, b.F[gauche], b.ile[:, None].astype(float), T); fond = np.zeros((T, T)); reg = np.round(I[..., 6]).astype(int)
    for r in ((0,), (1,), (2,), (3,), (4,), (5,), (6,), (7,)): m = M & np.isin(reg, r); fond = np.where(m, flou(lum, m, 14 if r[0] in (0, 4) else 20), fond)
    det = np.where(M, lum / np.maximum(fond, .004), 1); K = dict(P=I[M][:, :3], N=I[M][:, 3:6], reg=reg[M], idx=I[M][:, 7], det=np.clip(det[M], .35, 2.2), orig=b.img[M]); K = plumages.champs(K); print(f"  cartes {time.time() - t0:.0f} s", flush=True)
    for nom in (plumages.ESPECES if noms == ["tous"] else noms):
        e = plumages.ESPECES[nom]; f = e["forme"]; u = U0 * f.get("taille", 1); L = []; zs = .72 * (f.get("patte", (1, 1))[0] - 1)
        for l in niv:
            P = former(l.P, l.REG, l.IDX, f); S = former(l.S, 0, 0, f); PS = np.zeros_like(l.S); PS[l.som] = P; n = normales(PS, l.FS)[l.som]; w = poids(l.P, l.REG, l.IDX); c = np.zeros((len(P), 4)); c[:, 0] = np.where(l.REG == 6, 1, np.where(l.REG == 5, .5, np.where(l.REG == 7, .4, 0))); c[:, 1] = l.REG / 8; c[:, 3] = 1; U_, F_ = l.UV, l.F
            if f.get("gosier"):
                libres = []; pris = M.copy()
                for lx in (56, 18, 18): qs = next((y, x) for y in range(8, T - 24, 8) for x in range(8, T - lx - 8, 8) if not pris[y - 4:y + 20, x - 4:x + lx + 4].any()); pris[qs[0] - 4:qs[0] + 20, qs[1] - 4:qs[1] + lx + 4] = True; libres.append(qs)
                (y0, x0), (y1, x1), (y2, x2) = libres; b_p, b_r, b_w, b_u, b_f = gosier(l, w, f, (lambda s: ((x0 + 6 + 44 * s) / T, (y0 + 8) / T), ((x1 + 9) / T, (y1 + 8) / T), ((x2 + 9) / T, (y2 + 8) / T))); q = former(b_p, b_r, 0, f); nn = normales(q, b_f); b_c = np.zeros((len(q), 4)); b_c[:, 0] = np.where(b_r == 5, .5, 0); b_c[:, 1] = b_r / 8; b_c[:, 3] = 1; F_ = np.concatenate([F_, b_f + len(P)]); P = np.concatenate([P, q]); n = np.concatenate([n, nn]); U_ = np.concatenate([U_, b_u]); c = np.concatenate([c, b_c]); w = np.concatenate([w, b_w])
            L.append(dict(P=P * u, N=n, U=U_, C=c, W=w, F=F_))
        piv = [former(p, r, 0, f) * u for p, r in ((NECK, 0), (GAPE, 5), (QUEUE, 0), (HANCHE + [0, 0, 0], 0), (EPAULE, 0), (TETE, 0), (np.array([0, 1.69, 2.79]), 5))]; V, F, A, B_, I2 = aile(f, e["aile"]); ecrire(nom, L, piv, (V * u, F, A, B_, I2))
        col = np.clip(e["peindre"](K), 0, 1); im = np.zeros((T, T, 4)); im[M, :3] = srgb(col); im[M, 3] = np.clip(K["det"] * .5, 0, 1); im = deborder(im, M.copy(), 8); im[..., 3] = np.where(M, im[..., 3], .5)
        if f.get("gosier"):
            (y0, x0), (y1, x1), (y2, x2) = libres; s = np.clip((np.arange(56) - 6) / 44, 0, 1)[None, :, None]; im[y0 - 2:y0 + 18, x0:x0 + 56, :3] = srgb(hx("ffa63a") * (1 - s) ** 1.2 + hx("d8571c") * (1 - (1 - s) ** 1.2)); im[y1 - 2:y1 + 18, x1:x1 + 18, :3] = srgb(hx("f6e08a")); im[y2 - 2:y2 + 18, x2:x2 + 18, :3] = srgb(hx("b3a58e"))
        n = f.get("texture", 1024); image(f"{nom}.png", im if n == T else im.reshape(n, T // n, n, T // n, 4).mean((1, 3))); json.dump(dict(long=round(float(np.linalg.norm(piv[6] - former(np.array([0, -3.4, .64]), 4, 0, f) * u)), 3), haut=round(float(L[0]["P"][:, 2].max()), 3)), open(OUT / f"{nom}.json", "w")); print("FAIT", nom, open(OUT / f"{nom}.json").read(), f"{time.time() - t0:.0f} s", flush=True)
if __name__ == "__main__": sys.path.insert(0, str(pathlib.Path(__file__).parent)); sys.modules["oiseaux"] = sys.modules["__main__"]; main(sys.argv[sys.argv.index("--") + 1:])
