"""Prepare les textures du jeu a partir de donnees/ : sols et ecorces emballes, taches de soleil, bruit.
_c : couleur, creux deja assombris + hauteur (alpha ; occlusion pour les objets massifs) ; _n : normale xy seule, compressee en BC5 (voir imports.py).
Les plantes gardent quatre canaux dans _n : normale xy, rugosite (b), occlusion (alpha).
Usage : py -I tools/textures.py [nom...]"""
import pathlib, sys
sys.path.insert(0, r"D:/claude/outils/pylib")
import numpy as np
from PIL import Image
from scipy import ndimage as nd
R = pathlib.Path(__file__).resolve().parents[1]; PH = R / "donnees/polyhaven/textures"; AC = R / "donnees/ambientcg"; OUT = R / "game/assets"
def carte(nom, k, mode="RGB"):
    d = PH / nom; t = dict(c="diff", n="nor", r="rough", a="ao", h="disp")
    if d.exists(): f = d / f"{t[k]}.jpg"
    else:
        u = dict(c="Color", n="NormalGL", r="Roughness", a="AmbientOcclusion", h="Displacement"); f = next(iter((AC / nom).glob(f"*_{u[k]}.jpg")), None)
    if f is None or not f.exists(): return None
    im = Image.open(f)
    if im.mode.startswith("I"): a = np.asarray(im).astype("f4"); a = (a - a.min()) / max(1, a.max() - a.min()) * 255; im = Image.fromarray(a.astype("u1"))
    return im.convert(mode)
def etire(h):
    a = np.asarray(h).astype("f4"); lo, hi = np.percentile(a, (1, 99)); return np.clip((a - lo) / max(hi - lo, 1), 0, 1) * 255
def deux(N, sortie):
    """Relief seul, sans canal alpha : imports.py le reconnait et choisit BC5."""
    Image.fromarray(np.dstack([N[..., 0], N[..., 1], np.zeros(N.shape[:2], "u1")]).astype("u1"), "RGB").save(sortie, lossless=True, exact=True, quality=20, method=1)
def paquet(dossier, sortie, nom, taille=2048, sat=1, gain=1, teinte=(1, 1, 1), lisse=0, creux=1., norme=False):
    (OUT / dossier).mkdir(parents=True, exist_ok=True); s = (taille, taille); c = carte(nom, "c").resize(s, Image.LANCZOS); n = carte(nom, "n").resize(s, Image.LANCZOS)
    h = carte(nom, "h", "L"); r = carte(nom, "r", "L"); a = carte(nom, "a", "L"); f = lambda x, d: np.full(s, d, "f4") if x is None else np.asarray(x.resize(s, Image.LANCZOS)).astype("f4")
    C = np.asarray(c).astype("f4"); g = C @ np.array([.3, .59, .11], "f4"); C = np.clip((g[..., None] + (C - g[..., None]) * sat) * gain * np.array(teinte, 'f4'), 0, 255); H = f(h, 128) if h is None else etire(h.resize(s, Image.LANCZOS)); H = etire(nd.gaussian_filter(H, lisse, mode="wrap")) if lisse else H  # relief trop bruite : ombres en damier sous un soleil rasant
    A = f(a, 255) if a is not None else np.clip(200 + (H - nd.gaussian_filter(H, 12, mode="wrap")) * 1.6, 60, 255); N = np.asarray(n); k = 1 - creux * (1 - A / 255); C = C * ((k / (k.mean() if norme else 1)) ** (1 / 2.2))[..., None];  # l'ombre d'un creux se multiplie en lumiere lineaire
    C = np.clip(C, 0, 255)
    Image.fromarray(np.dstack([C, H]).astype("u1"), "RGBA").save(OUT / dossier / f"{sortie}_c.webp", quality=93, exact=True, method=2)
    deux(N, OUT / dossier / f"{sortie}_n.webp"); print(f"{sortie} couleur {C.mean((0, 1)).round()} rugosite {f(r, 215).mean() / 255:.2f} occlusion {A.mean() / 255:.2f}", flush=True)
def taches(n=1024, metres=10.):
    """Taches de soleil : trous entre des bouquets de feuilles, flous comme le disque solaire, puis egalises (valeur uniforme de 0 a 1)."""
    rng = np.random.default_rng(3); ech = n / metres; a = np.zeros((n, n), "f4")
    for nb, (r0, r1) in ((260, (.35, .8)), (1500, (.14, .34)), (5200, (.05, .13))):
        for _ in range(nb):
            x, y, r = rng.uniform(0, n), rng.uniform(0, n), rng.uniform(r0, r1) * ech; e = rng.uniform(.35, .9); t = rng.uniform(0, 3.14); k = int(r) + 2; yy, xx = np.mgrid[-k:k+1, -k:k+1].astype("f4")
            u = xx * np.cos(t) + yy * np.sin(t); v = (-xx * np.sin(t) + yy * np.cos(t)) / e; d = (np.hypot(u, v) < r) * rng.uniform(.5, 1); ix = np.ix_((np.arange(-k, k+1) + int(y)) % n, (np.arange(-k, k+1) + int(x)) % n); a[ix] += d
    jour = np.exp(-a * .55); R = .17 * ech; k = int(R) + 2; yy, xx = np.mgrid[-k:k+1, -k:k+1]; disque = np.clip(R + .5 - np.hypot(xx, yy), 0, 1); disque /= disque.sum()
    from scipy.signal import fftconvolve
    g = fftconvolve(np.pad(jour, k, mode="wrap"), disque, mode="valid")[:n, :n]; g = np.log(np.maximum(g, 1e-6)); b = nd.gaussian_filter(rng.standard_normal((n, n)), 45, mode="wrap"); g += b / b.std() * .35; g = nd.gaussian_filter(g, 1.5, mode="wrap")
    o = np.empty(n * n, "f4"); o[np.argsort(g.ravel(), kind="stable")] = np.linspace(0, 1, n * n); Image.fromarray((o.reshape(n, n) * 255).astype("u1")).save(OUT / "taches.png")
def bruit(n=512):
    """Quatre bruits raccordables independants (r grand, g moyen, b fin, a cellules)."""
    rng = np.random.default_rng(9); L = []
    for s in ((60, 26, 12), (24, 10, 5), (7, 3, 1.4)):
        t = sum(w * (lambda q: q / q.std())(nd.gaussian_filter(rng.standard_normal((n, n)), k, mode="wrap")) for k, w in zip(s, (1, .5, .25))); L.append(np.clip(.5 + t / t.std() * .19, 0, 1))
    p = rng.uniform(0, n, (220, 2)); yy, xx = np.mgrid[0:n, 0:n]; d = np.full((n, n), 1e9)
    for x, y in p: dx = np.abs(xx - x); dy = np.abs(yy - y); d = np.minimum(d, np.minimum(dx, n - dx) ** 2 + np.minimum(dy, n - dy) ** 2)
    L.append(np.clip(np.sqrt(d) / 40, 0, 1)); Image.fromarray((np.dstack(L) * 255).astype("u1"), "RGBA").save(OUT / "bruit.png")
SOLS = dict(litiere=("dry_decay_leaves", dict(sat=.58, gain=1.02)), feuilles=("forest_leaves_02", dict(sat=.62, gain=.80)), humus=("mud_forest", dict(sat=.85, gain=1.35)), mousse=("forrest_ground_01", dict(sat=.80, gain=.80)), sentier=("park_dirt", dict(sat=.55, gain=.80, teinte=(1.04, 1, .93))), boue=("brown_mud_03", dict(gain=.95, teinte=(1.12, 1, .82))), gravier=("river_small_rocks", dict(gain=.85)), neige=("snow_02", dict(gain=1.35, creux=.55)), vieille=("winter_leaves", dict(sat=1.1, gain=1.12, teinte=(1.06, 1, .80), lisse=3)))
ECORCES = dict(chene=("jolcham_oak_bark_01", {}), hetre=("chinese_hackberry_bark", {}), charme=("Bark005", {}), bouleau=("Bark009", {}), pin=("pine_bark", {}), noisetier=("tree_bark_03", {}), mousse=("Moss002", dict(creux=.45, norme=True)))
MASSIFS = "dead_tree_trunk dead_tree_trunk_02 tree_stump_01 tree_stump_02 dry_branches_medium_01 root_cluster_01 root_cluster_02 single_root rock_moss_set_01 rock_moss_set_02 stone_01 bark_debris_01 boulder_01 rock_07 rock_09 pine_roots".split()
def objet(nom, taille=1024):
    """Textures d'un modele Poly Haven : couleur, puis normale xy + rugosite + occlusion."""
    d = R / "donnees/polyhaven/modeles" / nom / "textures"; (OUT / "objets").mkdir(exist_ok=True); res = []
    noms = sorted({p.name.rsplit("_diff_", 1)[0] for p in d.glob("*_diff_*")})
    for m in noms:
        c = Image.open(next(d.glob(f"{m}_diff_*"))); al = next(iter(d.glob(f"{m}_alpha_*")), None); n = Image.open(next(d.glob(f"{m}_nor_gl_*"))).convert("RGB").resize((taille,) * 2, Image.LANCZOS); x = next(iter(d.glob(f"{m}_arm_*")), None) or next(iter(d.glob(f"{m}_rough_*")))
        x = np.asarray(Image.open(x).convert("RGB").resize((taille,) * 2, Image.LANCZOS)); N = np.asarray(n); arm = "_arm_" in str(next(iter(d.glob(f"{m}_arm_*")), "")); C = np.asarray(c.convert("RGB").resize((taille,) * 2, Image.LANCZOS)); A = np.full(C.shape[:2], 255) if al is None else np.asarray(Image.open(al).convert("L").resize((taille,) * 2, Image.LANCZOS))
        if c.mode == "RGBA" and al is None: A = np.asarray(c.getchannel("A").resize((taille,) * 2, Image.LANCZOS))
        s = nom if len(noms) == 1 else f"{nom}__{m}"; ao = x[..., 0] if arm else np.full(A.shape, 255)
        if nom in MASSIFS: Image.fromarray(np.dstack([C, ao]).astype("u1"), "RGBA").save(OUT / "objets" / f"{s}_c.webp", quality=92, exact=True); deux(N, OUT / "objets" / f"{s}_n.webp"); res.append(s); continue
        Image.fromarray(np.dstack([C, A]).astype("u1"), "RGBA").save(OUT / "objets" / f"{s}_c.webp", quality=92, exact=True); Image.fromarray(np.dstack([N[..., 0], N[..., 1], x[..., 1] if arm else x[..., 0], x[..., 0] if arm else np.full(A.shape, 255)]).astype("u1"), "RGBA").save(OUT / "objets" / f"{s}_n.webp", lossless=True, exact=True, quality=20, method=1); res.append(s)
    print(nom, res, flush=True)
if __name__ == "__main__":
    ch = sys.argv[1:]; OUT.mkdir(exist_ok=True)
    if not ch or "taches" in ch: taches()
    if not ch or "bruit" in ch: bruit()
    for k, (n, o) in SOLS.items():
        if not ch or k in ch or "sols" in ch: paquet("sols", k, n, **o)
    for k, (n, o) in ECORCES.items():
        if not ch or "e:" + k in ch or "ecorces" in ch: paquet("ecorces", k, n, 1024 if k in ("noisetier", "mousse") else 2048, **{**dict(creux=.8), **o})
    for d in sorted((R / "donnees/polyhaven/modeles").iterdir()):
        if "objets" in ch or d.name in ch or "massifs" in ch and d.name in MASSIFS: objet(d.name)
