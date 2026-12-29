"""Coud de grandes écorces sans répétition visible, à partir de petits morceaux de vraies écorces.
chene : Bark001 d'ambientCG (CC0). hetre : quatre photos d'AnRo0002 sur Wikimedia Commons (CC0), troncs déroulés à plat.
Chaque morceau est choisi pour sa ressemblance avec ce qui est déjà posé, puis raccordé par la ligne qui se voit le moins (coupe minimale).
Sortie : _c = couleur + hauteur (alpha), _n = relief xy (BC5, voir imports.py). Usage : py -I -W ignore tools/ecorces.py [chene] [hetre] [--apercu]"""
import pathlib, sys, time
R = pathlib.Path(__file__).resolve().parents[1]; sys.path.insert(0, r"D:/claude/outils/pylib"); sys.path.insert(0, str(R / "tools"))
import numpy as np
from PIL import Image
from scipy import ndimage as nd, sparse, fft
from scipy.sparse import csgraph
from textures import deux
AC, PH = R / "donnees/ambientcg", R / "donnees/hetre"; OUT = R / "game/assets/ecorces"; Q = 4  # recherche et coupe au quart de la définition
flou = lambda a, s, m="wrap": nd.gaussian_filter(a, (s, s) + (0,) * (a.ndim - 2), mode=m)
lin = lambda c: np.where(c <= .04045, c / 12.92, ((np.maximum(c, 0) + .055) / 1.055) ** 2.4)
srgb = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-6) ** (1 / 2.4) - .055)
gris = lambda c: c[..., :3] @ np.array([.3, .59, .11], "f4")

def petit(a): h, w = a.shape[0] // Q * Q, a.shape[1] // Q * Q; a = a[:h, :w]; return a.reshape(h // Q, Q, w // Q, Q, -1).mean((1, 3)).astype("f4")
def coupe(T, P, M, bord):
    """Étiquette au quart de définition : vrai là où le nouveau morceau remplace l'ancien. Coupe minimale entre les deux."""
    h, w = M.shape; n = h * w; d = np.sqrt(((T - P) ** 2).sum(-1)) * 1000 + 1; k = np.arange(n).reshape(h, w); I, J, C = [], [], []
    for a, b, c in ((k[:, :-1], k[:, 1:], d[:, :-1] + d[:, 1:]), (k[:-1], k[1:], d[:-1] + d[1:])): I += [a.ravel(), b.ravel()]; J += [b.ravel(), a.ravel()]; C += [c.ravel(), c.ravel()]
    vieux, neuf = k[M & bord], k[~M]; big = 10 ** 8; I += [np.full(len(vieux), n), neuf]; J += [vieux, np.full(len(neuf), n + 1)]; C += [np.full(len(vieux), big), np.full(len(neuf), big)]
    if not len(vieux) or not len(neuf): return ~M
    g = sparse.csr_matrix((np.concatenate(C).astype("i4"), (np.concatenate(I), np.concatenate(J))), shape=(n + 2, n + 2)); f = csgraph.maximum_flow(g, n, n + 1); reste = g - getattr(f, "flow", getattr(f, "residual", None)); reste.data = np.maximum(reste.data, 0); reste.eliminate_zeros()
    vus = csgraph.breadth_first_order(reste, n, return_predecessors=False); e = np.ones(n + 2, bool); e[vus] = False; return e[:n].reshape(h, w)

def coudre(srcs, H, W, bh, bw, rng, poids, graines=(), tol=.12, pas=None, marques=None, calme=0, miroir=False):
    """srcs : images (h, l, canaux) au même millimètre par pixel. graines : (source, y, x, h, l, y posé, x posé) à placer entières. Le résultat se raccorde à lui-même.
    pas : période de la source, pour ne jamais recopier deux voisins tels quels. marques : cartes des détails voyants, évités hors des graines selon calme."""
    C = srcs[0].shape[2]; out = np.zeros((H, W, C), "f4"); plein = np.zeros((H, W), bool); P4 = [petit(s) * poids for s in srcs]; pris = []; Z = [[fft.next_fast_len(p.shape[0] + 1), fft.next_fast_len(p.shape[1] + 1)] for p in P4]; FP = [[(fft.rfft2(p[..., c], z), fft.rfft2(p[..., c] ** 2, z)) for c in range(C)] for p, z in zip(P4, Z)]
    def pose(s, oy, ox, y, x, h, l):
        ys, xs = (np.arange(h) + y) % H, (np.arange(l) + x) % W; ix = np.ix_(ys, xs); T, M, P = out[ix], plein[ix], srcs[s][oy:oy + h, ox:ox + l].copy()
        if M.any(): e = (T[M].mean(0) + .02) / (P[M].mean(0) + .02); P[..., :3] *= np.clip(e[:3], .86, 1.16)
        m4 = petit(M[..., None].astype("f4"))[..., 0] > .99; b4 = np.zeros_like(m4); b4[0] = b4[-1] = True; b4[:, 0] = b4[:, -1] = True
        e = coupe(petit(T) * poids, petit(P) * poids, m4, b4).astype("f4"); a = np.kron(e, np.ones((Q, Q), "f4")); a = np.clip((nd.gaussian_filter(np.pad(a, 8, mode="edge"), 2.2)[8:-8, 8:-8] - .5) * 2.2 + .5, 0, 1); a[~M] = 1
        out[ix] = T * (1 - a[..., None]) + P * a[..., None]; plein[ix] = True; pris.append((s, oy, ox, y, x))
    for s, oy, ox, h, l, y, x in graines: pose(s, oy, ox, y, x, h // Q * Q, l // Q * Q)
    py, px = int(bh * .58) // Q * Q, int(bw * .58) // Q * Q; ny, nx = -(-H // py), -(-W // px); saut = rng.uniform(-.2, .2, nx) * py  # colonnes décalées : pas de coutures alignées
    for j in range(ny):
        for i in range(nx):
            y, x = int(j * H / ny + (i % 2) * py / 2 + saut[i]) // Q * Q, i * W // nx // Q * Q; ys, xs = (np.arange(bh) + y) % H, (np.arange(bw) + x) % W; ix = np.ix_(ys, xs); M = plein[ix]
            if M.all(): continue
            t, m = petit(out[ix]) * poids, petit(M[..., None].astype("f4"))[..., 0]; bon = []
            for s, p in enumerate(P4):
                h, l = p.shape[0] - t.shape[0], p.shape[1] - t.shape[1]
                if h < 0 or l < 0: continue
                if m.max() == 0: e = np.zeros((h + 1, l + 1))
                else:
                    z = Z[s]; fm = np.conj(fft.rfft2(m, z)); e = 0
                    for c in range(C): e = e + FP[s][c][1] * fm - 2 * FP[s][c][0] * np.conj(fft.rfft2(m * t[..., c], z))
                    e = fft.irfft2(e, z)[:h + 1, :l + 1] + ((t ** 2).sum(-1) * m).sum(); e = np.maximum(e, 0) / m.sum()
                yy, xx = np.ogrid[:h + 1, :l + 1]; e = e + 0.
                if marques is not None: e = e + calme * nd.uniform_filter(marques[s], t.shape[:2], mode="nearest")[t.shape[0] // 2:, t.shape[1] // 2:][:h + 1, :l + 1]
                for a, oy, ox, Y, X in pris + ([((a + len(srcs) // 2) % len(srcs), oy, srcs[a].shape[1] - bw - ox, Y, X) for a, oy, ox, Y, X in pris] if miroir else []):
                    if a == s: e = e + .02 * np.exp(-(((yy - oy / Q) / 26) ** 2 + ((xx - ox / Q) / 26) ** 2))  # ne pas reprendre deux fois le même morceau
                    if a == s and pas: u, v = (yy * Q - (y - Y + oy)) % pas[0], (xx * Q - (x - X + ox)) % pas[1]; e = e + 9. * ((np.minimum(u, pas[0] - u) < 56) & (np.minimum(v, pas[1] - v) < 40))
                bon.append((e.min(), s, e))
            lo = min(b[0] for b in bon); choix = [(s, *yx) for _, s, e in bon for yx in np.argwhere(e <= lo * (1 + tol) + 1e-5)[:4000]]; s, oy, ox = choix[rng.integers(len(choix))]; pose(s, oy * Q, ox * Q, y, x, bh, bw)
    return out

def relief(H_mm, mm):
    """Normale OpenGL (y vers le haut de l'image) d'une hauteur en millimètres."""
    dx = (np.roll(H_mm, -1, 1) - np.roll(H_mm, 1, 1)) / (2 * mm); dy = (np.roll(H_mm, 1, 0) - np.roll(H_mm, -1, 0)) / (2 * mm); n = np.dstack([-dx, -dy, np.ones_like(dx)]); n /= np.linalg.norm(n, axis=2, keepdims=True); return np.clip(n * 127.5 + 127.5, 0, 255).astype("u1")
def sortir(nom, C, H, N): Image.fromarray((np.clip(np.dstack([srgb(C), H]), 0, 1) * 255 + .5).astype("u1"), "RGBA").save(OUT / f"{nom}_c.webp", quality=93, exact=True, method=2); deux(N, OUT / f"{nom}_n.webp"); m = C.mean((0, 1)); print(f"{nom} : couleur moyenne {(srgb(m) * 255).round()}, hauteur {H.mean():.2f}", flush=True)

def chene(rng):
    d = AC / "Bark001/Bark001_2K-JPG_"; mm = .5; t = (870, 1740); c = np.asarray(Image.open(str(d) + "Color.jpg").convert("RGB").resize(t, Image.LANCZOS)).astype("f4") / 255; h = np.asarray(Image.open(str(d) + "Displacement.jpg").convert("L").resize(t, Image.LANCZOS)).astype("f4") / 255
    c = lin(c); g = gris(c); c = c * (g.mean() / (flou(g, 170) + .01))[..., None] ** .8; s = np.dstack([c, h]); s = np.tile(s, (2, 2, 1))[:1740 + 700, :870 + 420]
    o = coudre([s.astype("f4"), s[:, ::-1].astype("f4").copy()], 4096, 2048, 608, 384, rng, np.array([1.2, 1.2, 1.2, .55], "f4"), pas=(1740, 870))
    c, h = o[..., :3], o[..., 3]; fente = h < .46; fente = nd.binary_opening(fente, iterations=1); k, nk = nd.label(fente); fente = (np.bincount(k.ravel()) > 420)[k] & fente  # une vraie crevasse, pas un point sombre
    loin = nd.distance_transform_edt(~np.pad(fente, 64, mode="wrap"))[64:-64, 64:-64] * mm  # millimètres jusqu'à la crevasse
    bosse = 1 - np.exp(-loin / 4.2); creux = nd.gaussian_filter((~fente).astype("f4"), 1.6, mode="wrap"); grain = flou(h, 1) - flou(h, 14); fin = h - flou(h, 3)
    mmH = 9 * bosse * creux + 3.2 * creux + 5.5 * grain + 1.3 * fin; N = relief(nd.gaussian_filter(mmH, .7, mode="wrap"), mm); H = np.clip((mmH - np.percentile(mmH, 1)) / (np.percentile(mmH, 99.5) - np.percentile(mmH, 1)), 0, 1)
    c = c * (.42 + .58 * nd.gaussian_filter(np.clip(bosse * creux * 1.25, 0, 1), 1.2, mode="wrap"))[..., None]; g = gris(c)[..., None]; c = g + (c - g) * .92; return c * (.150 / gris(c).mean()), H, N

def tronc(f, cx, r, k, y0, y1, mm, but, bande=.86):
    """Déroule un tronc photographié : cx(y), r(y) = axe et rayon en largeurs d'image, k = courbure des cercles (appareil levé), mm = millimètres par pixel de l'original."""
    im = np.asarray(Image.open(PH / f).convert("RGB")).astype("f4") / 255; H, W = im.shape[:2]; R0 = max(r(y0), r(y1)) * W; q = but / mm; a = np.arange(-int(np.arcsin(bande) * R0 / q), int(np.arcsin(bande) * R0 / q)) * q / R0; y = np.arange(y0 * H, y1 * H, q); yy = np.repeat(y[:, None], len(a), 1)
    s = np.sin(a)[None]; rr = np.vectorize(r)(y / H)[:, None] * W; xx = np.vectorize(cx)(y / H)[:, None] * W + rr * s; yy = yy + k * rr * (1 - np.cos(a)[None]); ok = yy.max() < H - 1
    im = np.dstack([nd.gaussian_filter(im[..., c], max(0, q * .42)) for c in range(3)]); im = lin(im); p = np.dstack([nd.map_coordinates(im[..., c], [np.clip(yy, 0, H - 1), xx], order=1, mode="nearest") for c in range(3)]).astype("f4")
    n = int((yy > H - 1).any(1).argmax()) if not ok else len(y); return p[:n if n else len(y)]

def hetre(rng):
    mm = .6; droite = lambda a, b, u, v: (lambda y: a + (b - a) * (y - u) / (v - u))
    S = [tronc("20140212Fagus sylvatica6.jpg", droite(.475, .46, .58, .99), droite(.345, .46, .58, .99), .34, .585, .97, .40, mm, .72),
         tronc("20140212Fagus sylvatica7.jpg", droite(.445, .455, .05, .75), droite(.140, .168, .05, .75), .35, .13, .97, .46, mm, .80),
         tronc("20140212Fagus sylvatica8.jpg", droite(.47, .46, .55, .97), droite(.33, .43, .55, .97), .50, .56, .96, .42, mm, .55),
         tronc("20140212Fagus sylvatica5.jpg", droite(.56, .52, .55, .97), droite(.20, .30, .55, .97), .45, .72, .985, .40, mm, .80)[:, 300:]]
    ref = None
    for i, s in enumerate(S):  # même lumière et même teinte partout : on retire les grands dégradés, pas les taches
        g = gris(s); b = flou(g, 95, "nearest"); s = s / (b[..., None] + 1e-3); t = flou(s, 70, "nearest"); t = t / gris(t)[..., None]; s = s * (1 + .85 * (np.median(t, (0, 1)) / t - 1)); m = np.median(s, (0, 1)); ref = m if ref is None else ref; S[i] = (s * (ref / m) * .22).astype("f4"); print("morceau", i, S[i].shape, flush=True)
    if "--apercu" in sys.argv:
        w = max(s.shape[1] for s in S); o = np.zeros((max(s.shape[0] for s in S), sum(s.shape[1] + 8 for s in S), 3), "f4"); x = 0
        for s in S: o[:s.shape[0], x:x + s.shape[1]] = s; x += s.shape[1] + 8
        Image.fromarray((np.clip(srgb(o), 0, 1) * 255).astype("u1")).save(R / "captures/hetre_morceaux.jpg", quality=92)
    S += [s[:, ::-1].copy() for s in S]
    # deux yeux d'anciennes branches et une moustache (deux moitiés en miroir) posés entiers ; le reste, plus calme, se coud autour
    def marque(s): g = np.log(gris(s) + .004); d = g - flou(g, 40, "nearest"); return petit(flou(np.clip(np.abs(d) - .30, 0, 1), 4, "nearest")[..., None])[..., 0]
    c = coudre(S, 4096, 2048, 400, 432, rng, np.array([2.2, 2.2, 2.2], "f4"), [(1, 1330, 40, 430, 640, 560, 260), (5, 530, 0, 360, 680, 2620, 1180), (2, 480, 0, 540, 900, 3420, 900), (6, 430, 52, 540, 900, 3330, 40)], marques=[marque(s) for s in S], calme=.9, miroir=True)
    m = np.median(c, (0, 1)); c = c * (np.array([.262, .250, .212]) / m); g = np.log(gris(c) + .004); d = g - flou(g, 40); vert = np.clip((c[..., 1] / (c[..., 0] + 1e-3) - 1.10) * 6, 0, 1) * np.clip(-d * 2 + .2, 0, 1); vert = flou(vert, 1.5)
    ride = flou(d, .8) - flou(d, 5); bosse = flou(d, 3) - flou(d, 18); fente = np.clip(-flou(d, 1.2) - .42, 0, 1.1) * (1 - vert); mmH = .75 * ride + 1.1 * bosse - 3.4 * fente + vert * (2.5 + 2.2 * ride); N = relief(mmH, mm)
    H = np.clip(.74 + .30 * ride + .22 * bosse - .85 * fente + .1 * vert, 0, 1); return c, H, N

if __name__ == "__main__":
    for n in [a for a in sys.argv[1:] if not a.startswith("--")] or ["chene", "hetre"]:
        t = time.time(); r = dict(chene=chene, hetre=hetre)[n](np.random.default_rng(11))
        if isinstance(r, tuple): sortir(n, *r)
        print(f"{n} en {time.time() - t:.0f} s", flush=True)
