"""Chouette hulotte et ses jeunes, à partir du scan du musée Darwin (Strix aluco) : branche et étiquette retirées, oiseau redressé, yeux et paupières refaits, plumage ré-éclairci.
blender -b --factory-startup -P tools/blender/chouette.py
Repère de travail : l'oiseau regarde +Y, le dessus de la branche est en z = 0, unités du scan (1 u = 1,12 mm)."""
import bpy, sys, math, json, pathlib, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import oiseaux as O; from oiseaux import lisse, hx, srgb, lin, normales; sys.modules.setdefault("oiseaux", O); from plumages import bruit, M
R = pathlib.Path(__file__).resolve().parents[2]; U = .00112; T = 1024
def tourne(P, c, a): return O.tourner(P, np.asarray(c, float), a)
def charger():
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=str(R / "donnees/animaux/hulotte.glb")); bpy.context.view_layer.update(); o = max((o for o in bpy.context.scene.objects if o.type == "MESH"), key=lambda o: len(o.data.vertices)); me = o.data; P = np.array([o.matrix_world @ v.co for v in me.vertices]); F = np.array([list(p.vertices) for p in me.polygons]); uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2); UV = np.zeros((len(P), 2)); UV[F.ravel()] = uv
    img = [n.image for m in me.materials for n in m.node_tree.nodes if n.type == "TEX_IMAGE" and n.image and any(l.to_socket.name == "Base Color" for l in n.outputs[0].links)][0]; a = np.array(img.pixels[:], np.float32).reshape(img.size[1], img.size[0], 4); return P, F, UV, lin(a[..., :3])
def garder(P, F):
    """Coupe les pattes et garde le morceau qui porte la tête."""
    _, inv = np.unique(np.round(P, 3), axis=0, return_inverse=True); inv = inv.ravel(); bas = (P[:, 2] < 141) & (P[:, 1] < 40) | (P[:, 2] < 118) & (P[:, 0] < 52); ok = ~bas[F].any(1); G = inv[F[ok]]; par = np.arange(inv.max() + 1)
    def f(a):
        while par[a] != a: par[a] = par[par[a]]; a = par[a]
        return a
    for x, y, z in G: r = f(x); par[f(y)] = r; par[f(z)] = r
    c = np.array([f(i) for i in range(len(par))]); tete = np.argmin(np.linalg.norm(P - [-30, -165, 262], axis=1)); return F[ok][c[G[:, 0]] == c[inv[tete]]], inv
def boucher(P, F, UV, inv):
    """Referme le trou des pattes par une calotte bombée."""
    G = inv[F]; from collections import Counter, defaultdict; ar = Counter(); sens = {}
    for t, g in zip(F, G):
        for i in range(3): a, b = g[i], g[(i + 1) % 3]; ar[(min(a, b), max(a, b))] += 1; sens[(a, b)] = (t[i], t[(i + 1) % 3])
    bord = {a: (b, sens[(a, b)][0]) for (a, b) in sens if ar[(min(a, b), max(a, b))] == 1}; vus = set(); P, UV = list(P), list(UV); N = []
    for d in list(bord):
        if d in vus: continue
        l, k = [], d
        while k in bord and k not in vus: vus.add(k); l.append(bord[k][1]); k = bord[k][0]
        if len(l) < 3: continue
        q = np.array([P[i] for i in l]); c = q.mean(0); e = np.linalg.norm(q - c, axis=1).mean(); u = UV[l[0]]; anneau = []
        for t, dz in ((1, 0), (.72, -.22), (.36, -.34)): anneau.append(list(range(len(P), len(P) + len(l)))); P.extend(list(c + (q - c) * t + np.array([0, 0, dz * e]))); UV.extend([u] * len(l))
        m = len(P); P.append(c + np.array([0, 0, -.38 * e])); UV.append(u); n = len(l)
        for a, b in zip(anneau, anneau[1:]):
            for i in range(n): j = (i + 1) % n; N += [(a[j], a[i], b[i]), (a[j], b[i], b[j])]
        N += [(anneau[-1][(i + 1) % n], anneau[-1][i], m) for i in range(n)]; print("  trou bouché :", n, "sommets, rayon", round(e, 1))
    return np.array(P), np.concatenate([F, np.array(N, int).reshape(-1, 3)]), np.array(UV)

def main():
    P, F, UV, img = charger(); F, inv = garder(P, F); P, F, UV = boucher(P, F, UV, inv); util, F = np.unique(F, return_inverse=True); F = F.reshape(-1, 3); P, UV = P[util], UV[util]; print("oiseau seul", len(P), len(F), P.min(0).round(), P.max(0).round())
    # yeux : rayons tirés de face aux endroits relevés sur l'image
    bv = BVHTree.FromPolygons([Vector(p) for p in P], [tuple(t) for t in F.tolist()]); oe = [np.array(bv.ray_cast(Vector((x, -900, z)), Vector((0, 1, 0)))[0]) for x, z in ((-44.2, 263.8), (-5.4, 260.2))]; bec = np.array(bv.ray_cast(Vector((-30.8, -900, 243)), Vector((0, 1, 0)))[0]); e = oe[1] - oe[0]; lacet = math.atan2(e[1], e[0]); print("yeux", [o.round(1) for o in oe], "bec", bec.round(1), "lacet", round(math.degrees(lacet), 1))
    def tz(A, a): c, s = math.cos(a), math.sin(a); return np.stack([A[..., 0] * c - A[..., 1] * s, A[..., 0] * s + A[..., 1] * c, A[..., 2]], -1)
    a = -lacet + math.pi; P, oe, bec = tz(P, a), tz(np.array(oe), a), tz(bec, a); c = (oe[0] + oe[1]) / 2; d = np.array([c[0], 0, 0]); P, oe, bec = P - d, oe - d, bec - d; print("yeux", oe.round(1).tolist(), "bec", bec.round(1), "boite", P.min(0).round(), P.max(0).round()); return P, F, UV, img, oe, bec

# ---------------------------------------------------------------- tenue, proportions, couleurs
COU = np.array([0, 138, 222.]); HANCHE = np.array([0, 62, 143.]); AXE = np.array([0, .80, .60]); DOS = np.array([0, -.60, .80]); TRONC = np.array([0, 70, 196.]); REDRESSE = math.radians(33)
def masque_tete(P): return lisse(82, 46, np.linalg.norm((P - [0, 172, 266]) * [.95, 1, 1], axis=-1))
def aligner(P, oe, bec):
    """Le corps est ramené dans l'axe du regard : la tête du scan était tournée d'une quinzaine de degrés."""
    m = masque_tete(P) < .05; q = P[m][:, :2]; b = q[q[:, 1] > -20]; c = np.array([b[:, 0].mean(), 0]); lo, hi = q[q[:, 1] < -30].mean(0), q[q[:, 1] > 90].mean(0); a = math.atan2(hi[0] - lo[0], hi[1] - lo[1]); print("corps dévié de", round(math.degrees(a), 1), "centre", c.round(1)); w = 1 - masque_tete(P); an = a * w; pv = COU[:2]; d = P[:, :2] - pv; r = np.stack([d[:, 0] * np.cos(an) - d[:, 1] * np.sin(an), d[:, 0] * np.sin(an) + d[:, 1] * np.cos(an)], 1) + pv; Q = P.copy(); Q[:, :2] = r; k = (masque_tete(Q) < .05) & (np.abs(Q[:, 1] - 60) < 40); dx = (Q[k][:, 0].min() + Q[k][:, 0].max()) / 2; Q[:, 0] -= dx * (1 - masque_tete(Q)); print("décalage", round(dx, 1)); return Q
def poser(P, f):
    """Redresse le corps autour des hanches, garde la tête droite, puis applique les proportions de l'âge."""
    t = masque_tete(P); q = tourne(P, COU, -REDRESSE * t * f.get("regard", .92)); d = q - TRONC; a, h = d @ AXE, d @ DOS; k = 1 - t; bas = lisse(-60, -150, a) * k; a2 = np.where(a < -60, -60 + (a + 60) * f.get("queue", 1), a); serre = 1 - f.get("rond", 0) * lisse(-50, -98, a2) * k; x = q[:, 0] * (1 + (f.get("large", 1) - 1) * k) * serre; h2 = h * (1 + (f.get("epais", 1) - 1) * k) * serre; q = np.stack([x, TRONC[1] + a2 * AXE[1] + h2 * DOS[1], TRONC[2] + a2 * AXE[2] + h2 * DOS[2]], 1); g = f.get("tete", 1); q = q + ((q - COU) * (g - 1)) * t[:, None]; q = tourne(q, HANCHE, REDRESSE); return q - HANCHE * [0, 1, 1]
def couleurs(K, img, jeune):
    x, y, z, lum = np.abs(K["P"][:, 0]), K["P"][:, 1], K["P"][:, 2], img @ [.3, .6, .1]; d = K["P"] - TRONC; s, h = d @ AXE, d @ DOS; v = np.arctan2(x, h + 4) / np.pi; det = np.clip(K["det"], .3, 2.6); g = K["g"]; t = K["tete"]; n = len(x); r = np.hypot(x / 1.02, (z - 258) / 1.06); face = t * lisse(145, 158, y); disque = face * lisse(43, 38, r + g * 5); bord = face * lisse(6, 2.5, np.abs(r - 43 + g * 3)); ventre = (1 - t) * lisse(.50, .60, v + g * .10) * lisse(-95, -70, s); teinte = np.clip(img / np.maximum(lum, 1e-5)[:, None], .5, 1.8)
    if not jeune:
        c = np.tile(hx("80694c"), (n, 1)) * (.55 + .45 * teinte) * det[:, None] ** 1.15; c = M(c, hx("4a3726"), lisse(.92, .60, det) * .6 * (1 - face)); c = M(c, hx("cbb794"), lisse(1.18, 1.65, det) * .55 * (1 - face))
        # dessous clair, chaque plume porte une hampe sombre et de fines barres
        ang = v * 2 * np.pi * 3.4 + g * .5; i = np.floor(ang / 1.0); u = ang - i - .5; ph = np.modf(np.sin(i * 12.9898 + np.sign(K["P"][:, 0]) * 7.1) * 43758.5)[0]; w = (s / 31 + ph * 1.0) % 1.0; hampe = lisse(.22, .09, np.abs(u + g * .35) / (.40 + .75 * np.sin(np.pi * w) ** 1.5)) * lisse(0, .12, w) * lisse(1, .82, w); barre = lisse(.45, .8, np.sin(s * 1.05 + ph * 6 + np.abs(u) * 2.2)) * lisse(.5, .3, np.abs(u)); clair = np.tile(hx("d9cbb0"), (n, 1)) * np.clip(det, .7, 1.4)[:, None] ** .8; clair = M(clair, hx("a5824f"), np.clip(.35 + g, 0, 1) * .45); clair = M(clair, hx("8a6a45"), barre * .5); clair = M(clair, hx("3b2a1b"), hampe * .92); c = M(c, clair, ventre * .92)
        # taches blanches des scapulaires, barres des rémiges et de la queue
        for k in range(6): cs = 60 - k * 21 + 7 * math.sin(k * 2.7); e = np.hypot((s - cs) / (8.5 + 2 * math.sin(k * 5.1)), (v - (.31 + .014 * k + .012 * math.sin(k * 3.3)) - (s - cs) * .0012) / .019); c = M(c, hx("e9dfc9"), (1 - t) * lisse(1.2, .5, e + g * 1.1) * .85)
        aile = (1 - t) * lisse(-25, -60, s) * lisse(.62, .50, v); c = M(c, hx("bda57f"), aile * lisse(.35, .75, np.sin(s * .36 + g * 1.5)) * .55); c = M(c, hx("443325"), aile * lisse(.45, .85, np.sin(s * .36 + 3.14 + g * 1.5)) * .55)
        f = np.tile(hx("a3937c"), (n, 1)) * np.clip(det, .6, 1.5)[:, None]; f = M(f, hx("6f5c47"), lisse(16, 4, np.hypot(x - 19.6, z - 262)) * .75); c = M(c, f, disque); c = M(c, hx("3a2919"), bord * .85); c = M(c, hx("d8ccb4"), face * lisse(4, 1.5, np.abs(r - 48 + g * 3)) * .5)
        sour = face * lisse(4.2, 1.6, np.abs(x - 3.5 - np.abs(z - 262) * .42)) * lisse(300, 288, z) * lisse(238, 250, z); c = M(c, hx("dcd1ba"), sour * .8); c = M(c, hx("4f3d2b"), t * (1 - face) * lisse(.3, .8, np.sin(x * .55 + g * 4)) * .45); c = M(c, hx("d3c48f"), face * lisse(5.5, 3.6, x) * lisse(253, 250, z) * lisse(233, 237, z) * lisse(196, 201, y))
    else:
        c = np.tile(hx("c4bbab"), (n, 1)) * np.clip(det, .72, 1.35)[:, None] ** .7; barres = lisse(.15, .85, np.sin((s + 6 * g * 2) * .58 + 1.2 * np.sin(x * .12))); c = M(c, hx("8d7a63"), barres * (1 - face) * .62); aile = (1 - t) * lisse(20, -20, s) * lisse(.55, .42, v); c = M(c, hx("7a6146"), aile * .7); c = M(c, hx("d8c9ab"), aile * lisse(.4, .8, np.sin(s * .42)) * .75)
        f = np.tile(hx("a89b88"), (n, 1)) * np.clip(det, .7, 1.4)[:, None]; f = M(f, hx("70604f"), lisse(19, 5, np.hypot(x - 19.6, z - 262)) * .85); c = M(c, f, face * lisse(40, 32, r + g * 6)); c = M(c, hx("d9b79a"), face * lisse(6.0, 4.0, x) * lisse(254, 250, z) * lisse(232, 236, z) * lisse(196, 201, y))
    return np.clip(c * (1 + .22 * g)[:, None], 0, 1)
def fabriquer(nom, P, F, UV, img, oe, bec, f):
    N = normales(P, F); b = O.Base(); b.P, b.F, b.UV, b.REG, b.IDX = P, F, UV, np.zeros(len(P), int), np.zeros(len(P)); _, inv = np.unique(np.round(P, 3), axis=0, return_inverse=True); b.inv = inv.ravel(); niv = [O.alleger(b, k, 0) for k in (15000, 3600, 800)]
    I, m = O.etaler(UV, F, P, T); lum = img @ [.3, .6, .1]; fond = O.flou(lum, m, 13); K = dict(P=I[m], det=(lum / np.maximum(fond, 1e-4))[m]); Q = np.stack([np.abs(K["P"][:, 0]), K["P"][:, 1], K["P"][:, 2]], 1); K["g"] = (bruit(Q, .055) - .5) * .5 + (bruit(Q, .16, 1) - .5) * .4 + (bruit(Q, .45, 2) - .5) * .35; K["tete"] = masque_tete(K["P"]); im = np.zeros((T, T, 4)); im[m, :3] = srgb(couleurs(K, img[m], f.get("jeune", False))); im[m, 3] = np.clip(K["det"] * .5, 0, 1); im = O.deborder(im, m.copy(), 8); im[..., 3] = np.where(m, im[..., 3], .5)
    # un coin libre du dépliage pour le noir des yeux
    libre = np.argwhere(~m[4:-12:4, 4:-12:4]); ok = [q * 4 + 4 for q in libre if not m[q[0] * 4:q[0] * 4 + 14, q[1] * 4:q[1] * 4 + 14].any()][0]; im[ok[0]:ok[0] + 8, ok[1]:ok[1] + 8, :3] = srgb(np.array([.010, .008, .007])); im[ok[0]:ok[0] + 8, ok[1]:ok[1] + 8, 3] = .5; noir = np.array([(ok[1] + 4) / T, (ok[0] + 4) / T]); u = U * f.get("taille", 1); L = []
    for k, l in enumerate(niv):
        S = l.S; Pp = poser(l.P, f); Sp = poser(S, f); n = normales(Sp, l.FS)[l.som]
        if f.get("duvet"): q = l.P; r = (bruit(q, .30, 5) - .5) * .6 + (bruit(q, .75, 6) - .5) * .7; Pp = Pp + n * (r * f["duvet"] * (1 - .55 * lisse(150, 165, q[:, 1])) )[:, None]
        W = np.zeros((len(Pp), 8)); W[:, 0] = masque_tete(l.P); W[:, 2] = lisse(-75, -110, (l.P - TRONC) @ AXE) * (1 - W[:, 0]); W[:, 6] = 1 - W[:, 0] * .7; W[:, 7] = np.sign(l.P[:, 0]); C = np.zeros((len(Pp), 4)); C[:, 3] = 1; uv, FF = l.UV, l.F
        # globes : sphères noires un peu enfoncées, la paupière descend dans le shader
        ns, nr = (14, 9) if k == 0 else (8, 5)
        for e in oe:
            c = e - [0, 6.6, 0]; c = c + np.array([np.sign(e[0]) * -.6, 0, 0]); ph = np.linspace(0, math.pi, nr); th = np.linspace(0, 2 * math.pi, ns, endpoint=False); V = np.array([[math.sin(p) * math.cos(t), math.sin(p) * math.sin(t), math.cos(p)] for p in ph for t in th]); G = c + V * 9.6; Gp = poser(np.repeat(e[None], len(G), 0), f) + tourne(G - e, (0, 0, 0), REDRESSE * (1 - f.get("regard", .92))) * f.get("oeil", 1); g = [(i * ns + j, (i + 1) * ns + j, (i + 1) * ns + (j + 1) % ns) for i in range(nr - 1) for j in range(ns)] + [(i * ns + j, (i + 1) * ns + (j + 1) % ns, i * ns + (j + 1) % ns) for i in range(nr - 1) for j in range(ns)]; o = len(Pp); Pp = np.concatenate([Pp, Gp]); n = np.concatenate([n, V]); uv = np.concatenate([uv, np.repeat(noir[None], len(G), 0)]); w = np.zeros((len(G), 8)); w[:, 0] = 1; w[:, 7] = np.sign(e[0]); W = np.concatenate([W, w]); cc = np.ones((len(G), 4)); cc[:, 1] = 6 / 8; cc[:, 2] = V[:, 2] * .5 + .5; C = np.concatenate([C, cc]); FF = np.concatenate([FF, np.array(g) + o])
        L.append(dict(P=Pp * u, N=n, U=uv, C=C, W=W, F=FF))
    pt = lambda p: poser(np.array([p], float), f)[0] * u; piv = [pt(COU), pt(bec), pt([0, -20, 128]), np.array([0, 0, 0.02]), pt([45, 105, 215]), pt([0, 168, 262]), pt(bec)]; piv[0][0] = piv[5][0] = 0; from plumages import plumes; V, FA, A, B_, I2 = O.aile(dict(env=3.1), plumes("6f5a41", "a08a68", "c9bb9f")); O.ecrire(nom, L, piv, (V * .02, FA, A, B_, I2)); O.image(f"{nom}.png", im); q = L[0]["P"]; print("FAIT", nom, [len(l["F"]) for l in L], "boite", q.min(0).round(3), q.max(0).round(3), flush=True)
if __name__ == "__main__":
    P, F, UV, img, oe, bec = main(); P = aligner(P, oe, bec); fabriquer("hulotte", P, F, UV, img, oe, bec, {}); fabriquer("hulotte_jeune", P, F, UV, img, oe, bec, dict(jeune=True, taille=.86, queue=.22, large=1.10, epais=1.05, tete=1.04, duvet=7.5, oeil=1.05, rond=.55))
