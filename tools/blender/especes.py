"""Renard et sanglier (adultes et petits). Chargé par betes.py."""
import bpy, bmesh, math, numpy as np
from betes import NOM, lisse, melange, fbm, pelage, srgb, tableau, poser, appliquer, importer, articulations, famille

def morceaux(L, mini):
    """Réunit les objets et ne garde que les morceaux d'au moins `mini` sommets."""
    bm = bmesh.new()
    for o in L: me = o.data.copy(); me.transform(o.matrix_world); bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); vus = set(); garde = set(); tailles = []
    for v in bm.verts:
        if v in vus: continue
        st = [v]; vus.add(v); c = []
        while st:
            q = st.pop(); c.append(q)
            for e in q.link_edges:
                w = e.other_vert(q)
                if w not in vus: vus.add(w); st.append(w)
        tailles.append(len(c))
        if len(c) >= mini: garde.update(c)
    print("  morceaux", sorted(tailles, reverse=True)[:12]); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in garde], context="VERTS"); bm.normal_update(); me = bpy.data.meshes.new("b"); bm.to_mesh(me); bm.free()
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    o = bpy.data.objects.new("b", me); bpy.context.collection.objects.link(o); return o

# ------------------------------------------------------------------ renard : renarde et renardeaux (modèle de cjaspencer, CC BY)
def peindre_renard(P, N, W, jeune=False):
    x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; tete, oreille, cou = W[:, 0], W[:, 2], W[:, 3]; n = fbm(P * 13, 4, 3); q = fbm(P * 50, 3, 7); queue = lisse(-.262, -.30, y); jambe = lisse(.215, .15, z) * (1 - queue); h = z + (n - .5) * .03
    roux = np.array((.40, .150, .042)); C = np.tile(roux, (len(P), 1)); C = melange(C, (.27, .100, .035), lisse(.35, .41, h) * lisse(.0, .8, N[:, 2]) * .8); C = melange(C, (.47, .22, .085), lisse(.33, .27, h) * .7); clair = np.array((.60, .52, .43))
    C = melange(C, clair, lisse(-.25, -.75, N[:, 2] + (q - .5) * .4) * lisse(.33, .26, z) * (1 - jambe) * (1 - queue) * (1 - lisse(.4, .8, tete))); gorge = lisse(.075, .02, x + (q - .5) * .03) * lisse(.12, .20, y) * lisse(.42, .33, z) * lisse(.20, .24, z) * lisse(-.1, .5, N[:, 1] - N[:, 2] * .8); C = melange(C, clair, gorge)
    bas = lisse(.155, .10, z + (q - .5) * .05) * (1 - queue); av = y > -.02; C = melange(C, (.035, .026, .022), bas * np.where(av, .95, .62) * np.where(N[:, 1] < -.3, .8, 1)); C = melange(C, (.17, .075, .035), lisse(.20, .14, z) * (1 - bas) * (1 - queue) * .5)
    # queue : dessus sombre, bout blanc
    C = melange(C, (.23, .115, .060), queue * lisse(.3, .7, q) * .75); C = melange(C, (.075, .045, .030), queue * lisse(-.45, -.50, y) * lisse(-.56, -.52, y) * .6); C = melange(C, (.66, .60, .52), lisse(-.525, -.55, y + (q - .5) * .03))
    # tête : joues et lèvres blanches, larmier sombre, truffe noire, dos des oreilles noir
    T = lisse(.4, .75, tete + W[:, 4]); C = melange(C, (.43, .175, .055), T); C = melange(C, (.68, .61, .52), T * lisse(.0, -.018, z - .418 + (y - .30) * .22 + (q - .5) * .012) * lisse(-.55, .25, -N[:, 2] + .25)); C = melange(C, (.055, .035, .025), T * np.exp(-((x - .018 - (.345 - y) * .10) / .006) ** 2) * lisse(.352, .340, y) * lisse(.300, .315, y) * lisse(.395, .41, z) * .75)
    truffe = lisse(.372, .377, y) * lisse(.380, .386, z); C = melange(C, (.012, .010, .010), truffe * T); levre = T * np.exp(-((z - .379 + (y - .33) * .12) / .0022) ** 2) * lisse(.27, .29, y) * lisse(.3, .6, np.abs(N[:, 0])); C = melange(C, (.03, .02, .02), levre * .7)
    dedans = oreille * lisse(.0, .5, N[:, 1]); C = melange(C, (.03, .022, .02), oreille * lisse(.492, .515, z + (q - .5) * .01)); C = melange(C, (.55, .45, .34), dedans * .85)
    if jeune:   # six semaines : laine brune, face déjà rousse
        laine = np.array((.150, .098, .062)); C = melange(C, laine, (1 - T * .55) * (1 - oreille) * (1 - lisse(-.525, -.55, y)) * (1 - gorge * .5) * .82); C = melange(C, (.29, .150, .070), T * .35)
    a = pelage(P, N, np.stack([tete * 0, jambe, oreille, cou, tete * 0], 1), 330); fin = fbm(P * 900, 2, 11); C = C * (.62 + .60 * a + .16 * fin)[:, None] * (.82 + .36 * n)[:, None]; ras = truffe * T; return np.concatenate([srgb(C), np.where(ras > .5, 0, a * .8 + fin * .2)[:, None]], 1)
def renard():
    o = morceaux(importer("renard"), 4000); s = .0895; f = lambda p: np.stack([-np.asarray(p, float)[..., 0] * s, -np.asarray(p, float)[..., 1] * s, np.asarray(p, float)[..., 2] * s], -1); V = f(tableau(o)); g = lambda p: f(p) * (-1, 1, 1)
    J = articulations(dict(bassin=(0, 2.25, 3.85), rein=(0, .7, 4.0), poitrail=(0, -.95, 3.7), cou1=(0, -1.7, 3.95), cou2=(0, -2.1, 4.5), tete=(0, -2.5, 4.95), machoire=(0, -2.95, 4.5), oreilleG=(.45, -2.45, 5.35), queue1=(0, 2.85, 3.75), queue2=(0, 3.95, 2.65), queue3=(0, 4.95, 1.45), A_epaule=(.42, -1.1, 4.1), A_bras=(.58, -1.72, 3.15), A_avant=(.66, -1.12, 2.45), A_canon=(.66, -1.27, .78), A_pied=(.66, -1.36, .20), P_hanche=(.3, 2.4, 3.9), P_cuisse=(.5, 2.12, 3.45), P_jambe=(.66, 1.6, 2.25), P_canon=(.66, 2.13, .98), P_pied=(.67, 1.72, .20)), g)
    B = articulations(dict(tete=(0, -4.25, 4.3), machoire=(0, -4.0, 4.12), oreilleG=(.86, -2.6, 6.0), queue3=(0, 6.45, .75), A_pied=(.7, -1.85, .04), P_pied=(.7, 1.22, .04)), g)
    def poil(V, w): q = w[:, NOM["queue1"]] + w[:, NOM["queue2"]] + w[:, NOM["queue3"]]; t = w[:, NOM["tete"]] + w[:, NOM["machoire"]]; return .026 * (1 + .9 * q) * (1 - .60 * t) * (1 - .55 * lisse(.20, .12, V[:, 2]) * (1 - q))
    ras = lambda V, w: (V[:, 2] < .008) | (V[:, 1] > .372); oe = dict(c=(.030, .305, .435), dehors=(.72, .66, .18), r=.0082, iris=(.42, .22, .045), fente=(.20, .62), enfonce=.45); jeune = dict(tete=(.98, 1.44), machoire=(.92, 1.3), oreille=(.90, 1.12), cou1=(.72, 1.02), cou2=(.62, 1.08), rein=(.80, 1.10), bassin=(.82, 1.06), poitrail=(.80, 1.04), queue1=(.72, .62), queue2=(.66, .56), queue3=(.60, .55)); jeune.update({p + k: v for p in ("AG", "AD", "PG", "PD") for k, v in (("_epaule", (.82, .95)), ("_hanche", (.82, .95)), ("_bras", (.74, 1.0)), ("_cuisse", (.74, 1.0)), ("_avant", (.68, 1.08)), ("_jambe", (.70, 1.08)), ("_canon", (.74, 1.15)), ("_pied", (1.0, 1.2)))})
    famille("renard", o, V, J, B, [
        dict(nom="renarde", spec=dict(rein=(1, .92)), peindre=lambda P, N, W: peindre_renard(P, N, W), poil=poil, ras=ras, oeil=oe),
        dict(nom="renardeau", spec=jeune, echelle=.60, peindre=lambda P, N, W: peindre_renard(P, N, W, True), poil=lambda V, w: poil(V, w) * .75, ras=ras, oeil=dict(oe, r=.0078, iris=(.20, .17, .12), fente=(.42, .60)))], None, flux_tete=(0, -1, .1))

# ------------------------------------------------------------------ sanglier : laie et marcassins (modèle de Polynudj, CC BY)
def disque(y, z):
    """Distance au plan du groin, positive devant : le disque est penché, le bord du haut avance."""
    return (y - 1.21) * .775 - (z - .408) * .63
def gueule(o, V):
    """Le modèle a la gueule ouverte et des défenses : on les efface, et la mâchoire se resserre pour rentrer sous le museau une fois fermée."""
    x, y, z = V.T.copy(); bas = (y > .955) & (y < 1.08) & (z < .395 - .64 * (y - .985)); dent = bas & (y > 1.008) & (z > .330 - 1.4 * (y - 1.01)) & (np.abs(x) > .035); vois = [[] for _ in V]
    for e in o.data.edges: a, b = e.vertices; vois[a].append(b); vois[b].append(a)
    print("  defenses", int(dent.sum()), "machoire", int(bas.sum())); V = V.copy()
    for _ in range(200):
        for i in np.where(dent)[0]: V[i] = V[vois[i]].mean(0)
    V[bas, 0] *= 1 - .52 * lisse(.955, 1.02, V[bas, 1]); return V
def peindre_sanglier(P, N, W, petit=False):
    x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; tete, jambe, oreille = W[:, 0], W[:, 1], W[:, 2]; n = fbm(P * 8, 4, 3); q = fbm(P * 40, 3, 7); h = z + (n - .5) * .06; T = lisse(.45, .8, tete + W[:, 4]); bas = lisse(.26, .14, z)
    if not petit:
        C = np.tile(np.array((.052, .040, .031)), (len(P), 1)); C = melange(C, (.092, .070, .050), lisse(.60, .42, h) * .55 * (.5 + n)); C = melange(C, (.026, .021, .018), lisse(.62, .74, h) * .85); C = melange(C, (.115, .092, .070), T * lisse(.60, .42, z) * .55); C = melange(C, (.030, .024, .021), bas * .85); C = melange(C, (.026, .020, .018), oreille * .75)
        grizzle = lisse(.58, .80, fbm(P * np.array([420, 60, 300]), 2, 21)); C = melange(C, (.24, .195, .145), grizzle * .30 * (1 - bas) * (1 - oreille))
    else:   # livrée : bandes crème le long du corps, rompues à l'épaule et à la cuisse
        C = np.tile(np.array((.175, .112, .066)), (len(P), 1)); ang = np.degrees(np.arctan2(z - .47, x)) + (fbm(P * 6, 3, 31) - .5) * 14; larg = np.zeros(len(P))
        for a, e in ((76, 6.0), (50, 6.5), (24, 6.8), (-3, 6.2), (-28, 5.0)): larg = np.maximum(larg, lisse(e, e * .45, np.abs(ang - a) + (q - .5) * 5))
        corps = (1 - jambe * lisse(.40, .30, z)) * (1 - T) * lisse(-.12, -.02, y + .11) * lisse(.90, .78, y) * lisse(.27, .33, z); coupe = lisse(.30, .46, fbm(P * np.array([4, 11, 4]), 3, 41) + .16 * np.cos((y - .33) * 6)); C = melange(C, (.43, .335, .225), larg * corps * coupe); sombre = np.maximum(lisse(5, 2, np.abs(ang - 63)), lisse(5, 2, np.abs(ang - 37))) * corps; C = melange(C, (.070, .044, .029), np.maximum(sombre * .60, lisse(84, 88, ang) * (1 - T))); C = melange(C, (.30, .185, .10), bas * .6); C = melange(C, (.225, .155, .095), T * .65); C = melange(C, (.34, .27, .185), T * lisse(.50, .40, z) * lisse(1.12, 1.0, y) * .55); C = melange(C, (.10, .066, .042), T * lisse(.052, .030, np.hypot(y - .945, z - .575)) * .6); C = melange(C, (.12, .07, .04), oreille * .6)
    levre = lisse(.955, .985, y) * lisse(1.09, 1.075, y) * lisse(.0, -.02, z - (.40 - .64 * (y - .985))); C = melange(C, (.034, .026, .021) if not petit else (.135, .088, .052), levre * .9)
    d = disque(y, z); groin = lisse(-.020, -.008, d + (q - .5) * .006) * (z < .45) * (y > 1.08); C = melange(C, (.060, .042, .038) if not petit else (.13, .075, .064), groin); narine = lisse(1.25, .70, np.hypot((x - .036) / .0125, (z - .366) / .0165)) * lisse(-.03, -.018, d) * (y > 1.1); C = melange(C, (.006, .004, .004), narine)
    dedans = (y > .985) * (y < 1.13) * lisse(.0, -.012, z - (.408 - .64 * (y - .985))) * lisse(.012, .024, z - (.316 - 1.4 * (y - 1.01))); C = melange(C, (.018, .011, .010), dedans * .9); sabot = lisse(.055, .045, z); C = melange(C, (.020, .016, .014), sabot); m = pelage(P, N, W, 210 if not petit else 300); fin = fbm(P * 600, 2, 11); C = C * (.55 + .72 * m + .20 * fin)[:, None] * (.80 + .4 * n)[:, None]; ras = np.maximum(groin, sabot)
    return np.concatenate([srgb(C), np.where(ras > .5, 0, m * .8 + fin * .2)[:, None]], 1)
def sanglier():
    o = morceaux(importer("sanglier"), 900); s = .295; f = lambda p: np.stack([-np.asarray(p, float)[..., 0] * s, -np.asarray(p, float)[..., 1] * s, (np.asarray(p, float)[..., 2] + 1.35) * s], -1); poser(o, gueule(o, f(tableau(o)))); appliquer(o, "SUBSURF", levels=1); V = tableau(o); g = lambda p: f(p) * (-1, 1, 1)
    J = articulations(dict(bassin=(0, -.15, .55), rein=(0, -.9, .6), poitrail=(0, -1.75, .5), cou1=(0, -2.25, .55), cou2=(0, -2.55, .6), tete=(0, -2.85, .65), machoire=(0, -3.05, .15), oreilleG=(.30, -2.68, .92), queue1=(0, .3, .38), queue2=(0, .45, .12), queue3=(0, .47, -.2), A_epaule=(.34, -1.7, .85), A_bras=(.5, -2.12, .12), A_avant=(.58, -1.76, -.2), A_canon=(.6, -1.93, -.68), A_pied=(.6, -2.2, -1.06), P_hanche=(.3, -.05, .5), P_cuisse=(.48, -.1, .22), P_jambe=(.58, -.55, -.12), P_canon=(.6, .08, -.52), P_pied=(.6, -.36, -1.03)), g)
    B = articulations(dict(tete=(0, -4.1, -.03), machoire=(0, -3.55, -.42), oreilleG=(.5, -2.65, 1.33), queue3=(0, .47, -.52), A_pied=(.6, -2.56, -1.33), P_pied=(.6, -.8, -1.33)), g)
    def poil(V, w): t = w[:, NOM["tete"]] + w[:, NOM["machoire"]]; return .030 * (1 + .8 * lisse(.62, .74, V[:, 2]) * (1 - t)) * (1 - .55 * t) * (1 - .6 * lisse(.34, .16, V[:, 2]))
    ras = lambda V, w: (V[:, 2] < .05) | ((disque(V[:, 1], V[:, 2]) > -.014) & (V[:, 1] > 1.08) & (V[:, 2] < .45)); oe = dict(c=(.105, .945, .575), dehors=(.85, .48, .15), r=.0135, iris=(.05, .028, .015), fente=(.7, .7), enfonce=.62)
    debout = dict(machoire=27, AG_canon=-30, AD_canon=-30, AG_pied=16, AD_pied=16, PG_canon=-24, PD_canon=-24, PG_pied=12, PD_pied=12); jeune = dict(tete=(.86, 1.12), machoire=(.86, 1.05), oreille=(.95, 1.0), cou1=(.8, .74), cou2=(.8, .82), poitrail=(.86, .76), rein=(.84, .78), bassin=(.84, .84), queue1=(.9, .7), queue2=(.9, .6), queue3=(.8, .6)); jeune.update({p + k: v for p in ("AG", "AD", "PG", "PD") for k, v in (("_epaule", (.9, .8)), ("_hanche", (.9, .85)), ("_bras", (.95, .8)), ("_cuisse", (.95, .8)), ("_avant", (1.05, .78)), ("_jambe", (1.05, .78)), ("_canon", (1.0, .80)), ("_pied", (.7, .85)))}); laie = {p + "_pied": (.66, .92) for p in ("AG", "AD", "PG", "PD")}; laie.update({p + k: (1.06, .82) for p in ("AG", "AD", "PG", "PD") for k in ("_canon", "_avant", "_jambe")}); laie["queue"] = (.85, .7)
    famille("sanglier", o, V, J, B, [
        dict(nom="laie", spec=laie, tourne=debout, peindre=lambda P, N, W: peindre_sanglier(P, N, W), poil=poil, ras=ras, oeil=oe),
        dict(nom="marcassin", spec=jeune, tourne=debout, echelle=.36, peindre=lambda P, N, W: peindre_sanglier(P, N, W, True), poil=lambda V, w: poil(V, w) * .55, ras=ras, oeil=dict(oe, r=.0064))], None, niveaux=(13000, 2800, 800), flux_tete=(0, -1, .1))
