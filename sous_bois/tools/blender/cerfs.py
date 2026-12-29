"""Cerf élaphe : le dix-cors en pelage d'automne et la biche. Chargé par betes.py.
Même sculpture de base que le chevreuil (Huargenn, CC BY), autres proportions : encolure de rut et crinière, coffre profond, chanfrein long.
Bois construits d'après l'anatomie de l'espèce : meule perlée, merrain, andouiller d'œil, surandouiller, chevillure, empaumure."""
import math, numpy as np
from mathutils import Vector
from betes import NOM, lisse, melange, fbm, pelage, srgb, tableau, cerf, forme, famille, MUSEAU

CERF = dict(dos=(.092, .056, .034), flanc=(.170, .108, .064), ventre=(.070, .046, .032), cou=(.074, .044, .027), crin=(.150, .088, .048), patte=(.105, .068, .045), cimier=(.52, .345, .165), face=(.128, .084, .055), front=(.066, .043, .030), gorge=(.105, .068, .045))
BICHE = dict(dos=(.128, .080, .049), flanc=(.222, .142, .086), ventre=(.36, .285, .20), cou=(.178, .116, .075), crin=(.178, .116, .075), patte=(.150, .098, .062), cimier=(.56, .39, .20), face=(.178, .122, .083), front=(.112, .073, .050), gorge=(.30, .235, .165))

def peindre(P, N, W, pal, male, petit=False):
    """P, N : position et normale au repos, chez l'adulte de base. W : tête, jambe, oreilles, cou, mâchoire."""
    x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; y = np.where((y > .515) & (z > .72), .515 + (y - .515) / MUSEAU, y); tete, jambe, oreille, cou = W[:, 0], W[:, 1], W[:, 2], W[:, 3]; n = fbm(P * 7, 4, 3); q = fbm(P * 30, 3, 7); C = np.tile(np.array(pal["flanc"]), (len(P), 1))
    h = z + (n - .5) * .07; C = melange(C, pal["dos"], lisse(.57, .73, h) * lisse(-.35, .55, N[:, 2])); C = melange(C, np.array(pal["flanc"]) * 1.22, lisse(.60, .50, h) * lisse(.40, .47, h) * (1 - jambe) * .5)
    C = melange(C, pal["ventre"], lisse(.50, .40, h) * lisse(.25, -.55, N[:, 2]) * (1 - jambe)); C = melange(C, pal["cou"], cou * .92)
    if male:   # crinière de rut : mèches rousses et sombres, jusqu'au poitrail ; bas du corps noirci par la souille
        meche = .5 * fbm(P * np.array([150, 150, 16]), 3, 13) + .5 * fbm(P * np.array([60, 60, 22]), 2, 17); avant = np.maximum(cou, lisse(.20, .34, y) * lisse(.42, .52, z) * (1 - tete)); C = melange(C, pal["cou"], avant * .75); C = melange(C, pal["crin"], avant * lisse(.48, .66, meche) * .55); C = melange(C, (.038, .026, .019), avant * lisse(.52, .36, meche) * .45); C = melange(C, (.045, .030, .021), avant * lisse(.10, -.45, N[:, 2]) * .45); C = melange(C, (.040, .028, .021), lisse(.52, .40, h) * (1 - jambe) * .65)
    else: C = melange(C, np.array(pal["dos"]) * .8, cou * lisse(.02, -.03, N[:, 1] + .35) * lisse(.035, .012, x) * .7)   # raie sombre sur la nuque
    C = melange(C, pal["patte"], lisse(.47, .27, z) * .95); C = melange(C, np.array(pal["patte"]) * 1.35, jambe * lisse(.0, -.7, N[:, 0] * np.sign(P[:, 0])) * lisse(.12, .3, z) * .6); C = melange(C, np.array(pal["patte"]) * .55, lisse(.14, .05, z + (q - .5) * .04) * .65); sabot = lisse(.036, .028, z + (q - .5) * .006); C = melange(C, (.016, .013, .011), sabot)
    # cimier : large tache ocre clair qui remonte sur la croupe, bordée de sombre ; queue de même couleur, dessus brun
    r = np.sqrt((x / .098) ** 2 + ((z - .610) / .150) ** 2) + (q - .5) * .34; arr = lisse(-.215, -.275, y); C = melange(C, np.array(pal["dos"]) * .55, lisse(1.45, 1.12, r) * lisse(.80, 1.0, r) * arr * lisse(.50, .60, z) * .8); mir = lisse(1.08, .74, r) * arr; C = melange(C, pal["cimier"], mir * .92)
    # tête : chanfrein brun gris, front sombre, tour de l'œil et lèvres plus clairs, truffe noire
    T = lisse(.45, .8, tete + W[:, 4] * .9); C = melange(C, pal["face"], T); haut = z - (.905 + (y - .52) * -.12); C = melange(C, pal["front"], T * lisse(.03, .07, haut) * lisse(.60, .47, y) * .85); C = melange(C, np.array(pal["front"]) * .85, T * lisse(.012, .04, haut) * lisse(.030, .010, x) * lisse(.50, .60, y) * .6)
    C = melange(C, np.array(pal["gorge"]) * 1.2, T * lisse(.0, -.035, haut + .008) * lisse(.62, .44, y) * .5); tour = np.sqrt(((y - .521) / .030) ** 2 + ((z - .948) / .021) ** 2); C = melange(C, np.array(pal["face"]) * 1.9, T * lisse(1.5, 1.0, tour) * .55); larmier = np.exp(-((z - .930 + (y - .535) * .55) / .0045) ** 2) * lisse(.528, .540, y) * lisse(.572, .556, y); C = melange(C, (.018, .013, .011), T * larmier * .45)
    nez = np.maximum(lisse(.604, .611, y + (q - .5) * .004) * lisse(-.014, -.008, haut) * lisse(.0225, .017, x), lisse(.600, .610, y) * lisse(.0035, .0015, np.abs(haut + .021)) * .8); C = melange(C, (.36, .30, .24), T * lisse(.578, .604, y) * lisse(-.008, -.024, haut) * .75); C = melange(C, np.array(pal["front"]) * .6, T * lisse(.560, .600, y) * lisse(-.012, .0, haut) * .7); C = melange(C, (.016, .014, .013), nez * T); C = melange(C, (.003, .002, .002), T * lisse(1.2, .7, np.hypot((x - .0105 - .25 * np.maximum(haut, 0)) / .0036, (haut - .001) / .0052)) * lisse(.603, .609, y))
    C = melange(C, pal["gorge"], lisse(.11, .0, np.sqrt((x / .8) ** 2 + ((y - .475) * 1.3) ** 2 + (z - .80) ** 2)) * lisse(.1, .8, N[:, 1]) * cou * .7)
    dedans = oreille * lisse(-.05, .45, N[:, 1]); C = melange(C, np.array(pal["dos"]) * 1.15, oreille); C = melange(C, (.40, .33, .25), dedans * (.45 + .45 * q))
    if petit:   # six semaines : robe rousse, rangées de taches crème, bourre claire dessous
        C = C * (1.55, 1.02, .72); rng = np.random.RandomState(11); taches = np.zeros(len(P))
        for rang, (h0, ec, r0) in enumerate(((.705, .043, .0115), (.660, .050, .0125), (.612, .054, .0130), (.560, .060, .0125), (.515, .068, .0100))):
            yy = -.30 + rng.uniform(0, .03)
            while yy < .34: r1 = r0 * rng.uniform(.5, 1.2); d = np.sqrt(((y - yy) / 1.2) ** 2 + (z - h0 - .014 * math.sin(yy * 13 + rang) - rng.normal(0, .009)) ** 2) + (q - .5) * .012; taches = np.maximum(taches, lisse(r1 * 1.35, r1 * .55, d)); yy += ec * rng.uniform(.65, 1.45)
        C = melange(C, (.62, .52, .38), taches * (1 - jambe) * (1 - T) * .88)
    m = pelage(P, N, W, 330); fin = fbm(P * 700, 2, 11); C = C * (.66 + .54 * m + .16 * fin)[:, None] * (.74 + .52 * n)[:, None]; ras = np.maximum(sabot, nez * T); return np.concatenate([srgb(C), np.where(ras > .5, 0, m * .8 + fin * .2)[:, None]], 1)

def ramure(H, J):
    """Douze cors. Repère local : x vers l'extérieur, y vers l'avant, z vers le haut, en mètres depuis le pivot. Renvoie sommets, faces, clarté (0 brun, 1 ivoire)."""
    V, F, L = [], [], []; base = np.array(J["tete"]) + (0, .068, .158); rng = np.random.RandomState(12)
    def courbe(P, pas):
        """Points espacés d'environ `pas` le long d'une courbe lisse : x y z rayon."""
        P = np.array(P, float); o = []
        for i in range(len(P) - 1):
            a, b, c, d = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, len(P) - 1)]; n = max(1, int(np.linalg.norm(c[:3] - b[:3]) / pas))
            for k in range(n): t = k / n; o.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
        o.append(P[-1]); return np.array(o)
    def tige(P, cote, n, pas, pointe, meule=False):
        Q = courbe(P, pas); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(Q[:, :3], axis=0), axis=1))]); b = len(V); ph = rng.uniform(0, 6.28); axe = Vector((0, 1, 0))
        for i, p in enumerate(Q):
            d = Vector(Q[min(i + 1, len(Q) - 1), :3] - Q[max(i - 1, 0), :3]).normalized(); u = (axe - d * axe.dot(d)).normalized(); w = d.cross(u)
            for k in range(n):
                a = k / n * 2 * math.pi; r = max(p[3], .0006); rel = 1 + (.075 * math.sin(a * 5 + ph + s[i] * 7) + .05 * math.sin(a * 9 + s[i] * 31)) * min(1, r / .012)   # gouttières et perlures
                if meule: rel += .30 * math.exp(-((s[i] - .034) / .010) ** 2) * (1 + .35 * math.sin(a * 7 + ph))
                e = (u * math.cos(a) + w * math.sin(a)) * r * rel; V.append(base + np.array([cote * (p[0] + e.x), p[1] + e.y, p[2] + e.z])); L.append(min(1, max(0, (s[i] - s[-1] + .15) / .13)) ** .85 * pointe)
        for i in range(len(Q) - 1):
            for k in range(n): a, c = b + i * n + k, b + i * n + (k + 1) % n; f = [(a, c, a + n), (c, c + n, a + n)]; F.extend(f if cote > 0 else [(p, r, q) for p, q, r in f])
    for s in (1, -1):
        g = lambda v: v * rng.uniform(.96, 1.04)   # les deux côtés ne sont jamais jumeaux
        tige([(.034, 0, -.03, .021), (.040, -.002, .010, .022), (.046, -.008, .040, .029), (.062, -.022, .075, .0262), (.110, -.062, .165, .0245), (.188, -.118, .280, .0228), (.264, -.158, .405, .0215), (.312, -.170, .530, .0208), (.324, -.155, .640, .0205), (.312, -.130, .735, .0195), (.288, -.104, .820, .0150), (.264, -.078, .905, .0090), (.250, -.060, g(.955), .0008)], s, 12, .020, .95, True)
        tige([(.052, -.006, .046, .017), (.062, .052, .052, .0165), (.078, .125, .070, .0145), (.092, .200, .112, .0105), (.098, .248, .172, .0055), (.097, .262, g(.208), .0008)], s, 9, .020, 1)   # andouiller d'œil
        tige([(.070, -.030, .092, .013), (.084, .030, .118, .0125), (.106, .100, .152, .0100), (.121, .152, .205, .0058), (.125, .170, g(.250), .0008)], s, 8, .022, 1)   # surandouiller
        tige([(.240, -.146, .365, .015), (.258, -.092, .392, .0140), (.274, -.018, .442, .0105), (.282, .036, .510, .0058), (.283, .052, g(.560), .0008)], s, 8, .022, 1)   # chevillure
        tige([(.314, -.140, .715, .0140), (.334, -.160, .785, .0118), (.350, -.170, .870, .0068), (.354, -.163, g(.935), .0008)], s, 8, .022, 1); tige([(.314, -.134, .725, .0135), (.334, -.086, .778, .0112), (.351, -.036, .838, .0064), (.357, -.010, g(.892), .0008)], s, 8, .022, 1)   # empaumure
    return np.array(V), np.array(F), np.array(L)

def cerf_elaphe():
    o, V, J, B = cerf(); V = forme(V); J = {k: forme(p) for k, p in J.items()}; B = {k: forme(p) for k, p in B.items()}; pattes = ("AG", "AD", "PG", "PD"); ras = lambda V, w: V[:, 2] < .032; oe = dict(c=(.0372, .521, .948), dehors=(.93, .36, .12), r=.0215, enfonce=.72, iris=(.040, .022, .012), fente=(.75, .42))
    queue = dict(queue1=(.55, 1.5), queue2=(.5, 1.6), queue3=(.45, 1.5))
    male = dict(queue, tete=(1.17, 1.00), machoire=(1.17, .98), oreille=(1.10, 1.08), cou1=(.98, 1.66), cou2=(.96, 1.46), poitrail=(1.05, 1.24), rein=(1.05, 1.09), bassin=(1.02, .97)); male.update({p + k: v for p in pattes for k, v in (("_epaule", (1, 1.08)), ("_bras", (1, 1.08)), ("_hanche", (1, 1.0)), ("_cuisse", (1, 1.0)), ("_avant", (1.02, 1.02)), ("_jambe", (1.02, 1.0)), ("_canon", (1.02, .98)), ("_pied", (1.0, 1.05)))})
    femelle = dict(queue, tete=(1.18, .97), machoire=(1.18, .95), oreille=(1.24, 1.18), cou1=(1.06, .92), cou2=(1.08, .92), poitrail=(1.03, 1.02), rein=(1.04, 1.0), bassin=(1.02, .97)); femelle.update({p + k: v for p in pattes for k, v in (("_avant", (1.03, .96)), ("_jambe", (1.03, .96)), ("_canon", (1.04, .94)))})
    jeune = dict(oreille=(1.24, 1.26), tete=(1.14, 1.26), machoire=(1.04, 1.18), cou1=(.80, .68), cou2=(.84, .74), rein=(.84, .72), bassin=(.86, .74), poitrail=(.82, .72), queue1=(.5, 1.0), queue2=(.4, 1.0), queue3=(.3, .9)); jeune.update({p + s: v for p in pattes for s, v in (("_epaule", (.88, .80)), ("_hanche", (.88, .80)), ("_bras", (.95, .82)), ("_cuisse", (.95, .82)), ("_avant", (1.08, .86)), ("_jambe", (1.06, .84)), ("_canon", (1.14, .92)), ("_pied", (.95, .95)))})
    def poil(V, w):   # crinière longue sous l'encolure et au poitrail
        c = w[:, NOM["cou1"]] + w[:, NOM["cou2"]]; a = np.maximum(c * lisse(-.35, .5, V[:, 1] - .40 + .25), lisse(.20, .34, V[:, 1]) * lisse(.42, .52, V[:, 2]) * (1 - w[:, NOM["tete"]])); return .020 + .055 * np.clip(a, 0, 1)
    famille("cerf", o, V, J, B, [
        dict(nom="cerf", spec=male, echelle=1.86, peindre=lambda P, N, W: peindre(P, N, W, CERF, True), poil=poil, ras=ras, oeil=oe, bois=ramure),
        dict(nom="biche", spec=femelle, echelle=1.58, peindre=lambda P, N, W: peindre(P, N, W, BICHE, False), poil=.017, ras=ras, oeil=dict(oe, r=.0205)),
        dict(nom="faon_biche", spec=jeune, echelle=1.02, peindre=lambda P, N, W: peindre(P, N, W, BICHE, False, True), poil=.014, ras=ras, oeil=dict(oe, r=.0175, enfonce=.66))], None)
