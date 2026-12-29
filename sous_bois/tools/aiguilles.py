"""Matiere du dome des fourmis rousses : aiguilles de pin, brindilles, ecailles de bourgeons et miettes, empilees une a une a leur vraie taille.
Aucune photo : tout est calcule. Meme rangement que textures.py (_c couleur aux creux assombris + hauteur, _n normale xy), raccordable.
Usage : py -I tools/aiguilles.py [apercu.png]"""
import pathlib, sys, time
sys.path.insert(0, r"D:/claude/outils/pylib")
import numpy as np
from PIL import Image
from scipy import ndimage as nd
OUT = pathlib.Path(__file__).resolve().parents[1] / "game/assets/sols"
COTE, PX = 500., 2048          # millimetres par carreau, pixels
W = PX * 2; K = W / COTE       # calcul en double definition : 8,2 pixels par millimetre
rng = np.random.default_rng(1874)
Z = np.zeros(W * W, "f4"); C = np.zeros((W * W, 3), "f4"); C[:] = (46, 35, 26); R = np.full(W * W, .92, "f4")
def u(a, b): return a + (b - a) * rng.random()
def g(): return rng.normal()

def pose(L, r, z, cap, pente, courbe, profil, teinte, rugo, rond=1., grain=.0, strie=.0):
    """Un debris allonge. L, r : longueur et demi-largeur (mm) ; profil(s) : largeur relative ; teinte(s) : couleur le long de l'axe."""
    ns, nt = max(4, int(L * K * 1.45)), max(3, int(2 * r * K * 1.45) + 2); s = np.linspace(-.5, .5, ns, dtype="f4")[:, None]; t = np.linspace(-1, 1, nt, dtype="f4")[None, :]; w = r * profil(s); lat = w * t + courbe * L * (s * s - .08)
    x, y = rng.random() * COTE, rng.random() * COTE; c, d = np.cos(cap), np.sin(cap); a = s * L; X = ((x + a * c - lat * d) * K).astype("i4") % W; Y = ((y + a * d + lat * c) * K).astype("i4") % W; i = (Y * W + X).ravel()
    h = z + pente * a + rond * w * np.sqrt(np.maximum(0, 1 - t * t)); k = teinte(s) * np.ones((ns, nt, 1), "f4")
    if grain: b = rng.normal(size=(ns // 5 + 2, nt // 2 + 2)).astype("f4"); b = nd.zoom(b, (ns / b.shape[0], nt / b.shape[1]), order=1)[:ns, :nt]; b = np.pad(b, ((0, ns - b.shape[0]), (0, nt - b.shape[1])), mode="edge"); h = h + grain * r * b; k = k * (1 + .16 * b[..., None])
    if strie: k = k * (1 + strie * np.cos(t * 5.)[..., None])
    h = np.broadcast_to(h, (ns, nt)).ravel(); ok = h > Z[i]; i = i[ok]; Z[i] = h[ok]; C[i] = k.reshape(-1, 3)[ok]; R[i] = rugo

def aiguille(z):
    p = rng.random(); base = np.array((128, 84, 50) if p < .40 else (150, 116, 80) if p < .68 else (92, 62, 42) if p < .88 else (112, 98, 80), "f4") * u(.72, 1.18); L = np.clip(rng.gamma(5, 5.6), 9, 58); r = u(.42, .66); cap = u(0, 6.283); pente = g() * .045; courbe = g() * .10
    f = lambda s: np.where(s > .44, np.maximum(.12, (.5 - s) / .06), 1.); q = u(-.18, .18); teinte = lambda s: base * (1 + q * s[..., None] * 2 - .30 * np.exp(-((s[..., None] + .5) / .05) ** 2))
    pose(L, r, z, cap, pente, courbe, f, teinte, u(.48, .70), .9, 0, .10)
def brindille(z):
    base = np.array((84, 64, 48) if rng.random() < .6 else (118, 102, 84), "f4") * u(.7, 1.15); L = np.clip(rng.gamma(4, 4.6), 6, 40); r = u(.7, 1.75) * (.75 + L / 90); n = u(-.3, .3); pose(L, r, z - r * .5, u(0, 6.283), g() * .05, g() * .05, lambda s: 1 + .22 * np.exp(-((s - n) / .035) ** 2) + .10 * s, lambda s: base * (1 + .25 * np.exp(-((np.abs(s[..., None]) - .5) / .02) ** 2)), .90, 1., .22)
def ecaille(z):
    base = np.array((156, 104, 62) if rng.random() < .7 else (118, 74, 46), "f4") * u(.70, 1.15); L = u(4, 13); r = L * u(.11, .17); pose(L, r, z, u(0, 6.283), g() * .10, g() * .22, lambda s: np.maximum(.05, np.cos(np.clip(s + .06, -.5, .5) * 3.0)) ** .8, lambda s: base * (1.05 - .5 * np.maximum(0, -s[..., None])), .46, .42, 0, .12)
def paille(z):
    base = np.array((172, 146, 104), "f4") * u(.70, 1.08); pose(u(14, 42), u(.45, .85), z, u(0, 6.283), g() * .045, g() * .06, lambda s: np.ones_like(s), lambda s: base * np.ones((1, 1, 3), "f4"), .62, .8, 0, .16)
def miette(z):
    p = rng.random(); base = np.array((74, 56, 41) if p < .72 else (186, 150, 92) if p < .82 else (104, 88, 70), "f4") * u(.7, 1.2); r = u(.5, 1.6); pose(r * u(2, 2.9), r, z - r * .3, u(0, 6.283), 0, 0, lambda s: np.sqrt(np.maximum(.0025, 1 - 4 * s * s)), lambda s: base * np.ones((1, 1, 3), "f4"), .95, .9, .10)

if __name__ == "__main__":
    t0 = time.time(); N = 62000; sorte = rng.choice(5, N, p=(.70, .055, .135, .05, .06)); relief = nd.gaussian_filter(rng.normal(size=(64, 64)), 3, mode="wrap"); faire = (aiguille, brindille, ecaille, paille, miette)
    for n in range(N): faire[sorte[n]](7.0 * n / N + rng.normal() * .35)
    print(f"{N} debris en {time.time() - t0:.0f} s", flush=True); z = Z.reshape(W, W); c = C.reshape(W, W, 3); r = R.reshape(W, W)
    def flou(a, mm): return nd.gaussian_filter(a, mm * K, mode="wrap", truncate=3)
    def moitie(a): return (a[0::2, 0::2] + a[1::2, 0::2] + a[0::2, 1::2] + a[1::2, 1::2]) / 4
    # creux : ce que les voisins depassent, a trois echelles
    ao = np.exp(-sum(k * np.maximum(0, flou(z, mm) - z) / mm for k, mm in ((.55, .7), (1.15, 2.0), (1.9, 5.5)))); zx = (np.roll(z, -1, 1) - np.roll(z, 1, 1)) * K / 2; zy = (np.roll(z, -1, 0) - np.roll(z, 1, 0)) * K / 2; zx, zy = (np.clip(v, -2.2, 2.2) for v in (zx, zy)); n = 1 / np.sqrt(1 + zx * zx + zy * zy)
    nx, ny = moitie(-zx * n), moitie(zy * n); H = moitie(z); lo, hi = np.percentile(H, (1.5, 99.5)); H = np.clip((H - lo) / (hi - lo), 0, 1); col = np.dstack([moitie(c[..., k] * (.42 + .58 * ao) * ao ** .45) for k in range(3)]); col = np.clip(col, 0, 255)
    Image.fromarray(np.dstack([col, H * 255]).astype("u1"), "RGBA").save(OUT / "aiguilles_c.webp", quality=93, exact=True, method=2); Image.fromarray(np.dstack([nx * 127.5 + 127.5, ny * 127.5 + 127.5, nx * 0]).clip(0, 255).astype("u1"), "RGB").save(OUT / "aiguilles_n.webp", lossless=True, exact=True, quality=20, method=1)
    print(f"moyenne {col.mean((0, 1)).round()}, epaisseur {hi - lo:.1f} mm, creux {moitie(ao).mean():.2f}, {time.time() - t0:.0f} s")
    if len(sys.argv) > 1: e = moitie(ao)[..., None]; j = np.clip((nx * .55 + ny * .35 + .75), 0, 1.4)[..., None]; Image.fromarray(np.clip(col * j * 1.15, 0, 255).astype("u1")).save(sys.argv[1])
