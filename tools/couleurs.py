"""Compare les couleurs et la lumière des captures à celles des photos de hêtraies.
Usage : py -I tools/couleurs.py captures/gd1-*.png   (les photos sont dans donnees/photos, non versionnées)"""
import glob, os, sys
sys.path.insert(0, r"D:/claude/outils/pylib")
import numpy as np
from PIL import Image

RACINE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CLAIRES, BRUME = ["p00", "p01", "p02", "p03", "p04", "p05", "p07", "p08"], ["p09", "p10", "p11", "p12", "p13", "p14"]


def mesure(fichier):
    """Vert du feuillage (moitié haute), sol brun (moitié basse), jacinthes, puis répartition de la lumière."""
    a = np.asarray(Image.open(fichier).convert("RGB").resize((720, 405)), float) / 255
    haut, bas = a[:223].reshape(-1, 3), a[203:].reshape(-1, 3)

    def tri(p):
        mx, mn = p.max(1), p.min(1); d = np.maximum(mx - mn, 1e-6); r, v, b = p.T
        t = np.where(mx == r, ((v - b) / d) % 6, np.where(mx == v, (b - r) / d + 2, (r - v) / d + 4)) * 60
        return t, d / np.maximum(mx, 1e-6), p @ np.array([.2126, .7152, .0722])
    t, s, l = tri(haut); feuille = (t > 62) & (t < 150) & (s > .14) & (l > .10) & (l < .85)
    t2, s2, l2 = tri(bas); sol = (t2 > 8) & (t2 < 52) & (s2 > .14) & (l2 > .06) & (l2 < .75); fleur = (t2 > 215) & (t2 < 290) & (s2 > .12) & (l2 > .06)
    lum = a.reshape(-1, 3) @ np.array([.2126, .7152, .0722])
    def moy(p, m, q): return (p[m].mean(0) * 255 if m.sum() > 400 else np.full(3, np.nan)), (np.median(q[m]) if m.sum() > 400 else np.nan)
    v, sv = moy(haut, feuille, s); g, sg = moy(bas, sol, s2); f, sf = moy(bas, fleur, s2)
    return np.array([*v, sv, feuille.mean(), *g, sg, *f, sf, fleur.mean(), *(np.percentile(lum, [2, 25, 50, 75, 98]) * 255)])


def ligne(nom, fichiers):
    m = np.nanmean([mesure(f) for f in fichiers], 0)
    print(f"{nom:22}feuillage {m[0]:4.0f}{m[1]:4.0f}{m[2]:4.0f}  sat {m[3]:.2f}  part {m[4]:.2f} | sol {m[5]:4.0f}{m[6]:4.0f}{m[7]:4.0f}  sat {m[8]:.2f} | jacinthes {m[9]:4.0f}{m[10]:4.0f}{m[11]:4.0f}  sat {m[12]:.2f}  part {m[13]:.2f} | lumière " + " ".join(f"{x:.0f}" for x in m[14:]))


if __name__ == "__main__":
    import warnings; warnings.simplefilter("ignore"); sys.stdout.reconfigure(encoding="utf8")
    p = lambda noms: [f"{RACINE}/donnees/photos/{n}.jpg" for n in noms]
    ligne("photos sans brume", p(CLAIRES)); ligne("photos avec brume", p(BRUME))
    for motif in sys.argv[1:]:
        for g in (glob.glob(motif) or []): pass
    groupes = {}
    for motif in sys.argv[1:]:
        for f in glob.glob(motif): groupes.setdefault(os.path.basename(f).split("-")[0], []).append(f)
    for nom, l in groupes.items(): ligne(f"{nom} ({len(l)} vues)", l)
