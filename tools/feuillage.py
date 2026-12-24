"""Feuilles numérisées (ambientCG, CC0) -> planches de feuilles isolées et de rameaux.
Chaque rameau garde, dans le canal bleu de sa carte normale, un numéro propre à chaque feuille :
le même rameau sert donc aux quatre saisons (couleur et chute feuille par feuille, bois nu en hiver).
Usage : py -I tools/feuillage.py [espece...]"""
import json, math, pathlib, sys
sys.path.insert(0, r"D:/claude/outils/pylib")
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd
R = pathlib.Path(__file__).resolve().parents[1]; SRC = R / "donnees/ambientcg"; OUT = R / "game/assets/feuilles"
T = 512   # cote d'une feuille isolee

def lire(nom, carte):
    f = next((SRC / nom).glob(f"*_{carte}.jpg")); return Image.open(f)

def extraire(nom, tour=0, mini=9000, garde=None):
    """Feuilles d'une planche, petiole en bas : liste de (RGBA, normale) sur un carre T."""
    c = np.asarray(lire(nom, "Color").convert("RGB")).astype("f4"); n = np.asarray(lire(nom, "NormalGL").convert("RGB")).astype("f4")
    o = np.asarray(lire(nom, "Opacity").convert("L").resize((c.shape[1], c.shape[0]))).astype("f4")
    lab, k = nd.label(nd.binary_dilation(o > 110, iterations=2)); res = []
    for i, s in enumerate(nd.find_objects(lab)):
        m = lab[s] == i + 1
        if (m & (o[s] > 110)).sum() < mini: continue
        a = o[s] * m; rgb = c[s]; nn = n[s]
        im = Image.fromarray(np.dstack([rgb, a]).astype("u1"), "RGBA"); ni = Image.fromarray(np.dstack([nn, a]).astype("u1"), "RGBA")
        if tour: im = im.rotate(tour, expand=True, resample=Image.BICUBIC); ni = ni.rotate(tour, expand=True, resample=Image.BICUBIC)
        res.append((s[0].start * 10000 + s[1].start, im, ni))
    res = [(a, b) for _, a, b in sorted(res, key=lambda t: t[0])]
    return [res[g] for g in garde] if garde else res

def tourner_normale(ni, deg):
    a = np.asarray(ni).astype("f4"); v = a[..., :2] / 127.5 - 1; t = math.radians(deg); x = v[..., 0] * math.cos(t) - v[..., 1] * math.sin(t); y = v[..., 0] * math.sin(t) + v[..., 1] * math.cos(t)
    a[..., 0] = (x + 1) * 127.5; a[..., 1] = (y + 1) * 127.5; return Image.fromarray(np.clip(a, 0, 255).astype("u1"), "RGBA")

def boucher(c, a, n=24):
    """Prolonge la couleur hors du contour, pour des bords propres a distance."""
    c = c.astype("f4"); m = (a > 100).astype("f4")
    for s in (1.5, 4, 12, 40):
        w = nd.gaussian_filter(m, s); f = np.dstack([nd.gaussian_filter(c[..., i] * m, s) / np.maximum(w, 1e-4) for i in range(3)])
        k = (m < .5) & (w > 1e-3); c[k] = f[k]; m = np.maximum(m, (w > 1e-3).astype("f4"))
    return c

def bouleau(fs):
    """Feuille de bouleau : le charme, raccourci et elargi vers la base."""
    r = []
    for im, ni in fs:
        w, h = im.size; q = (0, 0, 0, h, w, h, w, 0)
        def f(x):
            a = np.asarray(x); H, W = a.shape[:2]; yy, xx = np.mgrid[0:H, 0:W].astype("f4"); t = yy / H
            larg = .55 + 1.0 * np.clip((t - .05) / .6, 0, 1) - .35 * np.clip((t - .72) / .2, 0, 1); sx = (xx - W / 2) / np.maximum(larg, .05) + W / 2
            return Image.fromarray(np.dstack([nd.map_coordinates(a[..., i], [yy, sx], order=1, mode="constant") for i in range(4)]).astype("u1"), "RGBA").resize((W, int(H * .8)))
        r.append((f(im), f(ni)))
    return r

def houx(n=4):
    """Feuille de houx : contour ondule a epines, vert sombre et vernis, nervures claires."""
    r = []; rng = np.random.default_rng(5); W, H = 300, 512
    for k in range(n):
        yy, xx = np.mgrid[0:H, 0:W].astype("f4"); t = 1 - (yy - 14) / (H - 70); ep = 5 if k < 3 else 3
        ph = np.clip(t, 0, 1) * ep * math.pi; prof = np.sin(np.clip(t, 0, 1) ** .85 * math.pi) ** .55 * 82
        pic = np.abs(np.cos(ph + .35 * k)) ** 7 * 44 * (np.clip(t, 0, 1) > .04) * np.clip((1 - t) * 6, 0, 1)
        u = np.abs(xx - W / 2 + 6 * np.sin(yy / 90 + k)); lar = np.where((t > 0) & (t < 1), prof + pic - 8 * np.abs(np.sin(ph + .35 * k)), 0)
        tige = (t <= .02) & (t > -.1) & (u < 6); a = np.where((u < lar) | tige, 255, 0).astype("f4"); a = nd.gaussian_filter(a, 1.1)
        base = np.array([30, 62, 24], "f4") * (1 + .12 * rng.standard_normal()); br = nd.gaussian_filter(rng.standard_normal((H, W)), 7); br /= br.std()
        ner = np.exp(-(u / 3.2) ** 2) + .35 * np.exp(-((np.abs(((yy + u * .55) / 44 + .2 * k) % 1 - .5)) / .035) ** 2) * (u < lar - 8)
        c = base * (1 + .10 * br[..., None]) + ner[..., None] * np.array([48, 62, 26], "f4"); bord = np.clip(1 - (lar - u) / 6, 0, 1) * (u < lar); c += bord[..., None] * np.array([40, 44, 18], "f4")
        h = nd.gaussian_filter(-ner * 2.2 + br * .8 + 5 * np.cos(ph * 2) * np.clip(u / 90, 0, 1), 2); gy, gx = np.gradient(h); nz = np.dstack([-gx * 2.2, gy * 2.2, np.ones_like(h)]); nz /= np.linalg.norm(nz, axis=2, keepdims=True)
        r.append((Image.fromarray(np.dstack([np.clip(c, 0, 255), a]).astype("u1"), "RGBA"), Image.fromarray(np.dstack([(nz + 1) * 127.5, a]).astype("u1"), "RGBA")))
    return r

def aiguilles(n=4):
    """Paire d'aiguilles de pin sylvestre, vert bleute, legerement arquees."""
    r = []; rng = np.random.default_rng(8); W, H = 120, 420
    for k in range(n):
        yy, xx = np.mgrid[0:H, 0:W].astype("f4"); t = 1 - yy / H; a = np.zeros((H, W), "f4"); c = np.zeros((H, W, 3), "f4")
        for s in (-1, 1):
            x = W / 2 + s * (4 + 26 * t ** 1.3 + 8 * np.sin(k + t * 2)); d = np.abs(xx - x); w = 5.2 * np.clip((1 - t) * 14, 0, 1) + .4; m = d < w; a[m] = 255; e = (62 + 22 * (1 - d / w))[m]
            c[m] = np.dstack([e * .72, e * 1.08, e * .62])[0] if m.any() else 0
        c += rng.normal(0, 4, (H, W, 1)); r.append((Image.fromarray(np.dstack([np.clip(c, 0, 255), a]).astype("u1"), "RGBA"), Image.fromarray(np.dstack([np.full((H, W), 128), np.full((H, W), 128), np.full((H, W), 255), a]).astype("u1"), "RGBA")))
    return r

def fougere():
    """Penne de fougere male, puis fronde entiere pour les vues lointaines."""
    rng = np.random.default_rng(11)
    def penne(H=1000, W=300, n=19):
        c = np.zeros((H, W, 3), "f4"); a = np.zeros((H, W), "f4"); h = np.zeros((H, W), "f4"); yy, xx = np.mgrid[0:H, 0:W].astype("f4"); cx = W / 2
        for i in range(n):
            t = (i + .6) / n; y0 = H - 12 - t * (H - 40); L = 128 * (1 - t) ** .62 * min(1, .55 + t * 5) + 6; w = (H / n) * .47
            for s in (-1, 1):
                an = math.radians(24 + 16 * t); dx, dy = math.cos(an) * s, -math.sin(an); u = (xx - cx) * dx + (yy - (y0 + s * 6)) * dy; v = -(xx - cx) * dy * s + (yy - (y0 + s * 6)) * dx * s; q = np.clip(u / L, 0, 1.2)
                lar = w * np.sqrt(np.clip(1 - (np.clip(q - .15, 0, 2) / .86) ** 2.6, 0, 1)) * (1 + .13 * np.sin(u * .42)); m = (u > -4) & (np.abs(v) < lar) & (q < 1.02); g = rng.uniform(.9, 1.1); ner = np.exp(-(v / 2.4) ** 2) + .45 * np.exp(-(((np.abs(v) * .8 - u) / 11 % 1 - .5) / .16) ** 2)
                base = np.dstack([86 + 26 * ner, 126 + 30 * ner, 44 + 14 * ner]) * g * (1 - .16 * (np.abs(v) / np.maximum(lar, 1)))[..., None]; c[m] = base[m]; a[m] = 255; h[m] = (-(np.abs(v) / np.maximum(lar, 1)) ** 2 * 5 - ner * 2)[m]
        tige = np.abs(xx - cx) < 4.5 * (1 - (H - yy) / H * .8); m = tige & (yy > 26); c[m] = (128, 132, 66); a[m] = 255; h[m] = 4; a = nd.gaussian_filter(a, .8); h = nd.gaussian_filter(h, 1.2); gy, gx = np.gradient(h); nz = np.dstack([-gx * 1.1, gy * 1.1, np.ones_like(h)]); nz /= np.linalg.norm(nz, axis=2, keepdims=True)
        return Image.fromarray(np.dstack([np.clip(c, 0, 255), a]).astype("u1"), "RGBA"), Image.fromarray(np.dstack([(nz + 1) * 127.5, a]).astype("u1"), "RGBA")
    p = penne(); H, W = 1400, 840; F = Image.new("RGBA", (W, H)); N = Image.new("RGBA", (W, H), (128, 128, 255, 0)); n = 19
    for i in range(2, n):
        t = i / n; y = H - 10 - t * (H - 30); l = int(405 * math.sin(((t - .10) / .90) ** .62 * math.pi) ** .8)
        if l < 8: continue
        for s in (-1, 1):
            w = max(6, int(l * .235)); an = 74 * -s; cad = Image.new("RGBA", (2 * l + 4, 2 * l + 4)); cad2 = cad.copy(); cad.paste(p[0].resize((w, l), Image.LANCZOS), (l + 2 - w // 2, 2)); cad2.paste(p[1].resize((w, l), Image.LANCZOS), (l + 2 - w // 2, 2)); F.alpha_composite(cad.rotate(an, resample=Image.BICUBIC), (max(0, W // 2 - l - 2), max(0, int(y) - l - 2))); N.alpha_composite(tourner_normale(cad2.rotate(an, resample=Image.BICUBIC), an), (max(0, W // 2 - l - 2), max(0, int(y) - l - 2)))
    ImageDraw.Draw(F).line([(W // 2, H - 4), (W // 2, 30)], fill=(120, 112, 58, 255), width=9); return [p, (F, N), penne(n=16), penne(n=22)]

# espece : feuilles, longueur reelle (m), et architecture du rameau
ESP = {
 "hetre":     dict(f=lambda: extraire("LeafSet024", garde=[0,1,2,3,4,5,6,8]), l=.072, axe=1.0, pas=.058, ang=52, cadet=.50, pasf=.024, af=58, plat=.22, bois=(92,80,70), ep=.0034),
 "charme":    dict(f=lambda: extraire("LeafSet014"), l=.078, axe=1.0, pas=.060, ang=54, cadet=.48, pasf=.027, af=55, plat=.26, bois=(84,74,62), ep=.0030),
 "chene":     dict(f=lambda: extraire("LeafSet016"), l=.080, axe=.95, pas=.070, ang=50, cadet=.46, pasf=.032, af=50, plat=.62, bois=(98,90,78), ep=.0042, bouquet=4),
 "noisetier": dict(f=lambda: extraire("LeafSet009"), l=.090, axe=.95, pas=.085, ang=55, cadet=.48, pasf=.044, af=62, plat=.35, bois=(110,92,72), ep=.0038),
 "bouleau":   dict(f=lambda: bouleau(extraire("LeafSet014")), l=.046, axe=1.0, pas=.050, ang=44, cadet=.50, pasf=.026, af=55, plat=.55, bois=(74,52,46), ep=.0022),
 "houx":      dict(f=houx, l=.068, axe=.80, pas=.062, ang=54, cadet=.42, pasf=.021, af=58, plat=.65, bois=(70,84,48), ep=.0050),
 "pin":       dict(f=aiguilles, l=.062, axe=.72, pas=.050, ang=46, cadet=.42, pasf=.0055, af=34, plat=.9, bois=(112,78,52), ep=.0055),
 "lierre":    dict(f=lambda: extraire("LeafSet017"), l=.060, axe=.80, pas=.070, ang=60, cadet=.42, pasf=.036, af=70, plat=.45, bois=(88,76,60), ep=.0030),
}

def planche_feuilles(nom, fs):
    """Quatre feuilles sur 1024 x 1024 : couleur + contour, normale + rugosite."""
    C = np.zeros((2*T, 2*T, 4), "u1"); N = np.zeros((2*T, 2*T, 4), "u1"); meta = []
    for k in range(4):
        im, ni = fs[k % len(fs)]; w, h = im.size; e = (T - 20) / max(w, h); s = (max(1, int(w * e)), max(1, int(h * e)))
        a = np.asarray(im.resize(s, Image.LANCZOS)); b = np.asarray(ni.resize(s, Image.LANCZOS)); x0 = (k % 2) * T + (T - s[0]) // 2; y0 = (k // 2) * T + (T - s[1]) // 2
        C[y0:y0+s[1], x0:x0+s[0]] = a; N[y0:y0+s[1], x0:x0+s[0]] = b
        # contour : demi-largeurs gauche et droite a 5 hauteurs, pour decouper la feuille au plus pres
        al = a[..., 3] > 100; prof = []
        for t in (.02, .22, .42, .62, .82, .985):
            r = al[max(0, int((1 - t) * s[1]) - 9):int((1 - t) * s[1]) + 9]; q = np.nonzero(r.any(0))[0]; prof.append([round(float(q[0]) / s[0], 3), round(float(q[-1]) / s[0], 3)] if len(q) else [.5, .5])
        meta.append(dict(x=x0 / (2*T), y=y0 / (2*T), w=s[0] / (2*T), h=s[1] / (2*T), profil=prof))
    c = boucher(C[..., :3], C[..., 3]); Image.fromarray(np.dstack([np.clip(c, 0, 255), C[..., 3]]).astype("u1"), "RGBA").save(OUT / f"{nom}_feuille_c.png")
    n = N.copy(); n[C[..., 3] < 90] = (128, 128, 255, 0); Image.fromarray(np.dstack([n[..., 0], n[..., 1], n[..., 2]]).astype("u1"), "RGB").save(OUT / f"{nom}_feuille_n.png"); return meta

def rameau(nom, p, fs, graine, taille=1024):
    """Un rameau vu de dessus, base en bas. Rend couleur, normale, numero de feuille, ombre."""
    rng = np.random.default_rng(graine); K = 2; S = taille * K; cote = p["axe"] * 1.16; ech = S / cote
    L = []; B = []   # feuilles et bois (en metres, y vers le haut)
    def axe(x, y, a, lon, ep, niv):
        n = max(2, int(lon / .03)); pts = [(x, y)]; aa = a
        for i in range(n): aa += rng.normal(0, 2.6 if niv else 1.8) + (3.2 if i % 2 else -3.2); x += math.sin(math.radians(aa)) * lon / n; y += math.cos(math.radians(aa)) * lon / n; pts.append((x, y))
        B.append((pts, ep, niv)); return pts, aa
    pts, fin = axe(0, .012, rng.normal(0, 3), p["axe"] * .84, p["ep"] * 1.5, 0); long = p["axe"] * .84; cote_ = 1; d = long * .10
    def feuilles(pts, lon, a0, deb, fin):
        q = deb; s = 1 if rng.random() < .5 else -1
        while q < lon:
            i = min(len(pts) - 2, int(q / lon * (len(pts) - 1))); f = q / lon * (len(pts) - 1) - i; x = pts[i][0] * (1 - f) + pts[i+1][0] * f; y = pts[i][1] * (1 - f) + pts[i+1][1] * f
            a = math.degrees(math.atan2(pts[i+1][0] - pts[i][0], pts[i+1][1] - pts[i][1])); g = p["l"] * rng.uniform(.68, 1.12) * (1 - .28 * (q / lon) ** 3)
            L.append((x, y, a + s * (p["af"] + rng.normal(0, 14)), g, rng.random())); s = -s; q += p["pasf"] * rng.uniform(.75, 1.3)
        a = fin; n = p.get("bouquet", 1)
        for k in range(n): L.append((pts[-1][0], pts[-1][1], a + ((k - (n - 1) / 2) * 40 + rng.normal(0, 17) if n > 1 else rng.normal(0, 8)), p["l"] * (rng.uniform(.5, 1.12) if n > 1 else rng.uniform(.8, 1.15)), rng.random()))
    while d < long * .97:
        i = min(len(pts) - 2, int(d / long * (len(pts) - 1))); a = math.degrees(math.atan2(pts[i+1][0] - pts[i][0], pts[i+1][1] - pts[i][1])); u = d / long
        l2 = p["axe"] * p["cadet"] * (1 - .80 * u) * rng.uniform(.72, 1.12) * min(1, .55 + u * 3)
        q, f2 = axe(pts[i][0], pts[i][1], a + cote_ * (p["ang"] + rng.normal(0, 6)) , l2, p["ep"] * .75, 1); feuilles(q, l2, a, p["pasf"] * .9, f2); cote_ = -cote_; d += p["pas"] * rng.uniform(.75, 1.25)
    feuilles(pts, long, fin, long * .35, fin)
    C = np.zeros((S, S, 3), "f4"); A = np.zeros((S, S), "f4"); N = np.zeros((S, S, 3), "f4"); N[..., 2] = 1; I = np.ones((S, S), "f4"); O = np.ones((S, S), "f4")
    P = lambda x, y: (S / 2 + x * ech, S - (y + .01) * ech)
    def poser(im, no, cx, cy, ident):
        x0, y0 = int(cx), int(cy); h, w = im.shape[:2]; X0, Y0 = max(0, x0), max(0, y0); X1, Y1_ = min(S, x0 + w), min(S, y0 + h)
        if X1 <= X0 or Y1_ <= Y0: return
        s = (slice(Y0 - y0, Y1_ - y0), slice(X0 - x0, X1 - x0)); z = (slice(Y0, Y1_), slice(X0, X1)); a = im[..., 3][s] / 255.; m = a > .45
        # ombre portee par cette feuille sur ce qui est dessous
        om = nd.gaussian_filter(np.where(m, 1., 0.), 5); O[z] = np.minimum(O[z], np.maximum(1 - .55 * om, .45)); 
        C[z] = np.where(m[..., None], im[..., :3][s], C[z]); N[z] = np.where(m[..., None], no[s], N[z]); I[z] = np.where(m, ident, I[z]); A[z] = np.maximum(A[z], a); O[z] = np.where(m, 1, O[z])
    ordre = rng.permutation(len(L)); tiers = len(ordre) // 3
    def bois():
        im = Image.new("L", (S, S)); d_ = ImageDraw.Draw(im)
        for pts_, ep, niv in B:
            q = [P(*a) for a in pts_]
            for i in range(len(q) - 1): d_.line([q[i], q[i+1]], fill=255, width=max(3, int(ep * ech * (1 - .7 * i / len(q)))), joint="curve")
        m = np.asarray(im) > 127; b = np.asarray(im.filter(ImageFilter.GaussianBlur(3))).astype("f4") / 255; gy, gx = np.gradient(b)
        br = 1 + .15 * nd.gaussian_filter(rng.standard_normal((S // 4, S // 4)), 1).repeat(4, 0).repeat(4, 1) * 3
        C[m] = (np.array(p["bois"], "f4") * br[..., None])[m]; N[m] = np.dstack([-gx * 6, gy * 6, np.full_like(b, .6)])[m]; I[m] = 1; A[m] = 1; O[m] = 1
    for rang, k in enumerate(ordre):
        if rang == tiers: bois()
        x, y, a, g, ident = L[k]; im, ni = fs[int(ident * 997) % len(fs)]; tilt = rng.normal(0, p["plat"] * 38); roul = rng.normal(0, p["plat"] * 45)
        h = g * ech; e = h / im.size[1]; w = max(4, int(im.size[0] * e * max(.28, math.cos(math.radians(roul))))); h = max(6, int(h * max(.35, math.cos(math.radians(tilt)))))
        i2 = im.resize((w, h), Image.LANCZOS); n2 = ni.resize((w, h), Image.LANCZOS); cad = Image.new("RGBA", (2 * h + w, 2 * h + w)); cad2 = cad.copy(); cad.paste(i2, (cad.size[0] // 2 - w // 2, cad.size[1] // 2 - h)); cad2.paste(n2, (cad.size[0] // 2 - w // 2, cad.size[1] // 2 - h))
        cad = cad.rotate(-a, resample=Image.BICUBIC); cad2 = tourner_normale(cad2.rotate(-a, resample=Image.BICUBIC), -a); v = np.asarray(cad2).astype("f4")[..., :3] / 127.5 - 1
        t = math.radians(-a); lx, ly = math.sin(math.radians(roul)), math.sin(math.radians(tilt)); v = v * np.array([1, 1, 1], "f4"); v[..., 0] += lx * math.cos(t) - ly * math.sin(t); v[..., 1] += lx * math.sin(t) + ly * math.cos(t)
        arr = np.asarray(cad).astype("f4").copy(); arr[..., :3] *= rng.uniform(.86, 1.1); arr[..., 0] *= rng.uniform(.93, 1.08); px, py = P(x, y)
        poser(arr, v, px - cad.size[0] / 2, py - cad.size[1] / 2, ident * .96)
    red = lambda z: z.reshape(taille, K, taille, K, -1).mean((1, 3)).squeeze()
    m = red((A > .45).astype("f4")); C = boucher(C, (A > .45) * 255.); C = red(C); N /= np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-3); N = red(N); I = I.reshape(taille, K, taille, K)[:, 0, :, 0]; O = red(O)
    ys, xs = np.nonzero(m > .4); return C, m, N, I, O, cote, len(L)

def enveloppe(m, k=8):
    """Contour convexe reduit a k sommets : la carte est decoupee au plus pres."""
    from scipy.spatial import ConvexHull
    p = np.argwhere(m > .3)[:, ::-1].astype("f4"); h = [p[i] for i in ConvexHull(p).vertices]
    while len(h) > k:   # retire le sommet dont la suppression ajoute le moins de surface, en prolongeant ses voisins
        best = None
        for i in range(len(h)):
            a, b, c, d = h[i-1], h[i], h[(i+1) % len(h)], h[(i+2) % len(h)]; u, v = b - a, c - d; det = u[0] * -v[1] + u[1] * v[0]
            if abs(det) < 1e-6: continue
            w = d - a; s = (w[0] * -v[1] + w[1] * v[0]) / det
            q = a + u * s; ar = abs((q[0]-b[0]) * (c[1]-b[1]) - (q[1]-b[1]) * (c[0]-b[0]))
            if s > 1 and (best is None or ar < best[0]): best = (ar, i, q)
        if best is None: break
        _, i, q = best; j = (i + 1) % len(h); h[i] = q; h.pop(j)
    return [[round(float(x) / m.shape[1], 4), round(float(y) / m.shape[0], 4)] for x, y in h]

if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    choix = [a for a in sys.argv[1:] if a in ESP] or ([] if len(sys.argv) > 1 else list(ESP))
    for nom, f in dict(morte=lambda: [extraire("LeafSet011")[0], extraire("LeafSet012", tour=-90)[0], extraire("LeafSet011")[2], extraire("LeafSet012", tour=-90)[2]], fougere=fougere).items():
        if len(sys.argv) == 1 or nom in sys.argv: (OUT / f"{nom}.json").write_text(json.dumps(dict(feuille=.07, feuilles=planche_feuilles(nom, f()), rameaux=[]))); print(nom)
    for nom in choix:
        p = ESP[nom]; fs = p["f"](); meta = dict(feuille=p["l"], feuilles=planche_feuilles(nom, fs), rameaux=[]); G = 1024
        PC = np.zeros((2*G, 2*G, 4), "u1"); PN = np.zeros((2*G, 2*G, 4), "u1")
        for k in range(4):
            C, m, N, I, O, cote, nb = rameau(nom, p, fs, 100 + k * 7 + len(nom)); z = (slice((k // 2) * G, (k // 2 + 1) * G), slice((k % 2) * G, (k % 2 + 1) * G))
            PC[z] = np.dstack([np.clip(C, 0, 255), np.clip(m * 255, 0, 255)]).astype("u1"); PN[z] = np.dstack([np.clip((N[..., 0] + 1) * 127.5, 0, 255), np.clip((N[..., 1] + 1) * 127.5, 0, 255), I * 255, O * 255]).astype("u1")
            meta["rameaux"].append(dict(cote=round(cote, 3), feuilles=nb, contour=enveloppe(m)))
        Image.fromarray(PC, "RGBA").save(OUT / f"{nom}_rameau_c.png"); Image.fromarray(PN, "RGBA").save(OUT / f"{nom}_rameau_n.png")
        (OUT / f"{nom}.json").write_text(json.dumps(meta)); print(nom, len(fs), "feuilles,", [r["feuilles"] for r in meta["rameaux"]], "feuilles par rameau", flush=True)
