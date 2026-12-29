"""Écureuil roux : adulte d'été, adulte d'hiver, petit de sept semaines. Le corps vient du rat de Poly Haven (Sean Buckley, CC0), remodelé.
Chargé par betes.py. Les cotes sont données en millimètres du rat : u vers l'avant, z vers le haut ; S les met à la taille d'un écureuil."""
import bpy, bmesh, math, numpy as np
from mathutils import Vector
from betes import R, NOM, lisse, melange, fbm, srgb, tableau, vider, articulations, famille
from especes import morceaux
S = .00300; U0 = -36.0; LQ = 56.0; OEIL = (28.3, 19.9)   # échelle, départ et longueur de la queue
def axe_queue(u): return np.interp(u, [-108, -90, -76, -64, -56, -48, -44, -40, -36, -32], [.35, 1.15, 2.1, 3.5, 5.0, 6.3, 7.2, 9.0, 11.6, 15.0])   # milieu de la queue du rat
def forme(P):
    """Du rat à l'écureuil, en millimètres : x, u, z."""
    P = np.array(P, float); x, u, z = P[..., 0].copy(), P[..., 1].copy(), P[..., 2].copy(); s = np.where(x < 0, -1, 1); a = np.abs(x); oreille = lisse(5.0, 6.2, a) * lisse(23.2, 25.0, z) * lisse(14, 16, u) * lisse(24.5, 23, u)
    d0 = np.sqrt((u - 29.7) ** 2 + (z - 17.9) ** 2); oeil = np.exp(-(d0 / 2.75) ** 4) * (a > 2) * (u > 24); eu, ez = u - 29.7, z - 17.9
    # museau court et haut, front bombé, joues pleines
    t = np.clip(u - 21, 0, 30); u = np.where(u > 21, 21 + t * (1 - .0158 * t), u); m = lisse(24, 34, u); z = z + 2.9 * np.exp(-((u - 28.0) / 4.4) ** 2) * lisse(13.5, 20, z) * (1 - oreille) + 1.6 * m * lisse(9, 13, z); z = np.where(u > 20, z + .9 * lisse(20, 27, u) * lisse(13, 8, z), z); a = a * (1 - .10 * m) * (1 + .10 * np.exp(-((u - 26.0) / 3.5) ** 2) * lisse(19, 12, z))
    e = lisse(27.5, 36.5, u) * (1 - oreille); ax = np.interp(u, [27, 31, 37], [14.5, 13.0, 12.2]); z = ax + (z - ax) * (1 - .40 * e); a = a * (1 - .24 * e)   # museau qui s'effile
    u = u + oeil * (OEIL[0] + eu * 1.12 - u); z = z + oeil * (OEIL[1] + ez * 1.06 - z)   # œil rond et plus grand
    # oreilles dressées, plus rapprochées, en pointe
    h = np.clip(z - 23.5, 0, 9); a = a - oreille * (1.2 + .16 * h); z = z + oreille * h * .42; w = oreille * lisse(2.0, 7.0, h); u = u + w * (19.3 - u) * .34; a = a + w * (6.0 - a) * .28
    # corps moins ventru
    c = lisse(17, 9, u) * lisse(-36, -26, u); a = a * (1 - .16 * c); z = z + c * 2.4 * lisse(11, 4, z) * lisse(9.5, 7.5, a)
    # queue : le fil du rat devient l'axe charnu du panache, droit derrière la croupe ; les longs poils sont posés par le jeu (BeastSkin.Plume)
    q = lisse(-33.5, -39.5, u); v = np.clip((U0 - u) / 71.5, 0, 1); zc = axe_queue(u); th = np.arctan2(z - zc, a); long = np.interp(v, [0, .10, .30, .55, .80, .92, 1], [2.9, 2.9, 2.8, 2.6, 2.2, 1.6, .2]); haut = np.interp(v, [0, .10, .30, .55, .80, .92, 1], [2.8, 2.6, 2.4, 2.2, 1.9, 1.4, .2]); u2 = U0 - v * LQ; base = 15.6 + 1.2 * v; a = a + q * (np.cos(th) * long - a); z = z + q * (base + np.sin(th) * haut - z); u = np.where(u < U0, u2, u)
    return np.stack([a * s, u, z], -1)
def base():
    """Maillage remodelé sans les yeux du rat (la chaîne pose les siens), articulations et bouts."""
    vider(); bpy.ops.import_scene.gltf(filepath=str(R / "donnees/polyhaven/modeles/street_rat/street_rat.gltf")); o = morceaux([x for x in bpy.context.scene.objects if x.type == "MESH"], 1000); f = lambda p: forme(np.stack([-np.asarray(p, float)[..., 0], -np.asarray(p, float)[..., 1], np.asarray(p, float)[..., 2]], -1) * 1000); V = f(tableau(o))
    g = lambda p: forme(np.array(p, float)) * S; J = articulations(dict(bassin=(0, -20, 21), rein=(0, -6, 24), poitrail=(0, 6, 21), cou1=(0, 13, 19.5), cou2=(0, 16.8, 19.5), tete=(0, 20, 19), machoire=(0, 25, 13.5), oreilleG=(6.2, 19.5, 23.6), A_epaule=(4.5, 5, 21), A_bras=(7, 9, 14), A_avant=(9.2, 2.2, 8.2), A_canon=(9.0, 11.5, 2.6), A_pied=(9.2, 15.2, 1.5), P_hanche=(4, -22, 21), P_cuisse=(7, -21, 17), P_jambe=(11.5, -12.5, 11.5), P_canon=(10.8, -24, 3.4), P_pied=(11.6, -16, 1.5)), g)
    B = articulations(dict(tete=(0, 41, 12), machoire=(0, 35, 9), oreilleG=(8.0, 18.5, 30.3), A_pied=(9.4, 21.5, .3), P_pied=(12, -11.2, .3)), g)
    for i, v in enumerate((0, .30, .64)): J[f"queue{i + 1}"] = np.array((0, U0 + 2 * (i == 0) - v * LQ, 15.6 + 1.2 * v)) * S
    B["queue3"] = np.array((0, U0 - LQ, 16.8)) * S; return o, V * S, J, B

# ------------------------------------------------------------------ pelage
ETE = dict(dos=(.200, .072, .032), flanc=(.310, .112, .046), cuisse=(.330, .118, .046), patte=(.36, .145, .060), tete=(.265, .122, .064), queue=(.235, .072, .026), axe=(.15, .052, .024), ventre=(.74, .67, .56), oreille=(.27, .085, .032))
HIVER = dict(dos=(.150, .088, .058), flanc=(.215, .128, .080), cuisse=(.270, .125, .062), patte=(.33, .115, .042), tete=(.215, .110, .062), queue=(.185, .055, .020), axe=(.085, .038, .022), ventre=(.78, .73, .65), oreille=(.125, .042, .018))
PETIT = dict(dos=(.170, .066, .032), flanc=(.260, .100, .044), cuisse=(.275, .104, .044), patte=(.33, .132, .056), tete=(.230, .108, .058), queue=(.27, .080, .026), axe=(.13, .050, .026), ventre=(.76, .70, .60), oreille=(.21, .090, .045))
def peindre(P, N, W, pal):
    x, u, z = np.abs(P[:, 0]) / S, P[:, 1] / S, P[:, 2] / S; tete, jambe, oreille, cou, mach = W.T; n = fbm(P * 45, 4, 3); q = fbm(P * 170, 3, 7); c = {k: np.array(v) for k, v in pal.items()}; Q = lisse(-34.5, -38.5, u); T = lisse(.4, .75, tete + mach); O = lisse(.35, .7, oreille); h = z + (n - .5) * 5
    C = np.tile(c["flanc"], (len(P), 1)); C = melange(C, c["dos"], lisse(24, 33, h) * lisse(.1, .85, N[:, 2])); C = melange(C, c["cuisse"], lisse(-6, -16, u) * lisse(25, 17, h) * .8); C = melange(C, c["patte"], np.maximum(jambe, lisse(6.5, 4.5, z)) * .9)
    # ventre blanc, bord net : gorge, poitrine, dessous et face interne des pattes
    bord = np.interp(u, [-34, -28, -10, 6, 14, 22, 30, 36], [6.0, 7.0, 7.4, 8.6, 11.2, 10.8, 9.0, 8.4]); dessous = lisse(1.1, -.7, z + (q - .5) * 1.6 - bord) * lisse(.35, -.05, N[:, 2]) * lisse(-33, -29, u); dedans = jambe * lisse(-.15, -.7, N[:, 0] * np.sign(P[:, 0])) * lisse(3.2, 5.0, z); C = melange(C, c["ventre"], np.maximum(dessous * (1 - .9 * jambe), dedans * .75))
    # tête : gris-roux, tour de l'œil clair, nez rosé sombre
    d = np.sqrt((u - OEIL[0]) ** 2 + (z - OEIL[1]) ** 2); C = melange(C, c["tete"], T * (1 - O) * lisse(9.5, 12.5, z)); C = melange(C, c["dos"] * .85, T * (1 - O) * lisse(22, 25, z) * .55); C = melange(C, c["patte"] * 1.05, T * (1 - O) * lisse(26.5, 24, u) * lisse(21, 15, z) * .55); C = melange(C, (.50, .36, .23), T * lisse(3.0, 2.3, d) * .62); C = melange(C, (.030, .020, .016), T * lisse(2.2, 1.9, d)); nez = lisse(34.7, 35.3, u) * lisse(13.6, 12.8, z) * lisse(10.6, 11.4, z) * lisse(1.9, 1.3, x); C = melange(C, (.085, .042, .036), nez * T)
    C = melange(C, c["oreille"], O); C = melange(C, (.40, .25, .17), O * lisse(.1, .6, N[:, 1]) * .55)
    # queue : axe sombre au-dessus, pointes plus vives sur les bords
    C = melange(C, c["queue"], Q); C = melange(C, c["axe"], Q * lisse(4.4, 1.2, x) * (.45 + .4 * q)); C = melange(C, c["queue"] * 1.35, Q * lisse(4.5, 8, x) * .6)
    m = np.clip((fbm(P * np.array([950, 130, 620]), 3, 1) - .5) * 2 + .5, 0, 1); fin = fbm(P * 2400, 2, 11); C = C * (.60 + .62 * m + .18 * fin)[:, None] * (.84 + .32 * n)[:, None]; griffe = lisse(1.4, .5, z) * jambe * lisse(.3, .7, np.abs(N[:, 1])); C = melange(C, (.045, .032, .026), griffe * .7); ras = np.maximum(nez * T, T * lisse(2.2, 1.9, d)); return np.concatenate([srgb(C), np.where(ras > .5, 0, m * .8 + fin * .2)[:, None]], 1)
def poil(long, queue, touffe):
    """Longueur du poil : ras sur la tête et les pieds, plume de la queue plus fournie sur les côtés, pinceau au bout des oreilles."""
    def f(V, w):
        u, z, x = V[:, 1] / S, V[:, 2] / S, np.abs(V[:, 0]) / S; Q = lisse(-35, -39, u); T = lisse(.4, .75, w[:, NOM["tete"]] + w[:, NOM["machoire"]]); O = w[:, NOM["oreilleG"]] + w[:, NOM["oreilleD"]]; pied = lisse(6.5, 3.0, z) * (1 - Q); return np.where(O > .5, .0035 + touffe * lisse(27.5, 32, z), long * (1 - .55 * T) * (1 - .85 * pied) * (1 - Q) + Q * queue * (.55 + .45 * lisse(2, 7, x)))
    return f
def touffes(long):
    """Étire la pointe des oreilles en pinceau."""
    def f(V2, w, H2):
        for n in ("oreilleG", "oreilleD"):
            i = NOM[n]; m = w[:, i] > .5
            if m.any(): z = V2[m, 2]; t = lisse(z.max() - .0085, z.max(), z); c = V2[m][t > .6].mean(0); V2[m] += np.stack([(c[0] - V2[m, 0]) * t * .55, (c[1] - V2[m, 1]) * t * .55 - t * t * long * .25, t * t * long], 1)
        return V2
    return f
def ecureuil():
    o, V, J, B = base(); pattes = lambda **k: {p + n: v for p in ("AG", "AD", "PG", "PD") for n, v in k.items()}
    corps = dict(tete=(.90, .86), machoire=(.90, .86), oreille=(1.12, .95), cou1=(1.05, .70), cou2=(1.05, .74), poitrail=(1.0, .72), rein=(1.02, .74), bassin=(1.0, .80), queue=(1, 1), AG_epaule=(1.1, .8), AD_epaule=(1.1, .8), **pattes(_bras=(1.30, .82), _avant=(1.18, .80), _cuisse=(1.26, 1.06), _jambe=(1.18, .84)), AG_canon=(1.0, .88), AD_canon=(1.0, .88), PG_canon=(1.34, .86), PD_canon=(1.34, .86), AG_pied=(1.05, .92), AD_pied=(1.05, .92), PG_pied=(1.25, .92), PD_pied=(1.25, .92))
    petit = dict(corps, tete=(.96, 1.04), machoire=(.92, 1.0), oreille=(1.0, 1.0), cou1=(.9, .80), cou2=(.9, .84), poitrail=(.90, .78), rein=(.90, .78), bassin=(.92, .82), queue=(.86, .66)); oe = dict(c=(.0165, OEIL[0] * S, OEIL[1] * S), dehors=(.90, .38, .16), r=.0044, enfonce=.62, iris=(.016, .009, .006), fente=(.80, .80)); ras = lambda V, w: V[:, 2] < .0016
    famille("ecureuil", o, V, J, B, [
        dict(nom="ecureuil", spec=dict(corps, queue=(1, .86)), peindre=lambda P, N, W: peindre(P, N, W, ETE), poil=poil(.0085, .016, .004), ras=ras, oeil=oe, gonfle=.55, retouche=touffes(.004)),
        dict(nom="ecureuil_hiver", spec=dict(corps, rein=(1.02, .80), bassin=(1.0, .85), poitrail=(1.0, .78)), peindre=lambda P, N, W: peindre(P, N, W, HIVER), poil=poil(.0115, .018, .006), ras=ras, oeil=oe, gonfle=.55, retouche=touffes(.005)),
        dict(nom="ecureuillon", spec=petit, echelle=.66, peindre=lambda P, N, W: peindre(P, N, W, PETIT), poil=poil(.0070, .010, .002), ras=ras, oeil=dict(oe, r=.0040), gonfle=.55, retouche=touffes(.0025))], None, niveaux=(14000, 3200, 800), taille_tex=1024, flux_tete=(0, -1, .1))
