"""Voix des animaux : découpe chaque enregistrement de terrain en phrases, enlève le souffle de fond, note l'enveloppe (ouverture du bec).
Aucune synthèse : seulement des découpes, un filtre et une réduction de bruit. Un oiseau enregistré = la voix d'un seul individu.
Usage : py -I tools/voix.py [espece...]   ->  game/assets/voix/<espece>_<id>.ogg, voix.json, captures/voix/<espece>.png (planche de contrôle)"""
import sys, pathlib, json, re; sys.path.insert(0, r"D:/claude/outils/pylib")
import numpy as np, soundfile as sf
from scipy import signal, ndimage
R = pathlib.Path(__file__).resolve().parents[1]; IN = R / "donnees/sons"; OUT = R / "game/assets/voix"; PL = R / "captures/voix"; SR = 32000; N, H = 1024, 256
# espèce : { type : (fréquence basse, haute, silence qui sépare deux phrases, durée mini, maxi, nombre voulu) }
G = {
 "rougegorge": {"chant": (1800, 9000, .55, 1.0, 5.0, 15), "alarme": (3000, 11000, .5, .04, 1.6, 12)},
 "merle": {"chant": (1300, 9500, .8, 1.0, 5.5, 15), "alarme": (1200, 9500, .30, .12, 3.5, 12), "jeune": (2500, 10000, .22, .10, 1.2, 12)},
 "grive": {"chant": (1600, 9000, .38, .35, 4.5, 20)},
 "troglodyte": {"chant": (2800, 10000, .40, 2.0, 8.5, 12), "cri": (2500, 10000, .30, .05, 2.0, 12), "alarme": (2500, 10000, .30, .05, 2.5, 12)},
 "pinson": {"chant": (1700, 9000, .35, 1.2, 5.0, 15), "alarme": (1800, 9500, .20, .05, 1.0, 12), "cri": (1800, 9500, .20, .05, 1.0, 12), "jeune": (2000, 10000, .20, .06, 1.2, 12)},
 "fauvette": {"chant": (1400, 8500, .45, 1.5, 9.0, 15), "alarme": (1800, 9500, .45, .04, 3.0, 12), "cri": (1800, 9500, .30, .04, 1.5, 12)},
 "pouillot": {"chant": (2900, 9000, .60, 1.5, 9.0, 15), "cri": (2500, 7500, .25, .08, .8, 12)},
 "charbonniere": {"chant": (2300, 9000, .35, .6, 4.5, 15), "alarme": (1800, 11000, .30, .10, 2.5, 12), "cri": (2000, 10000, .25, .05, 1.2, 12)},
 "bleue": {"chant": (3000, 10500, .30, .4, 3.5, 15), "alarme": (2500, 11000, .30, .10, 2.5, 12), "cri": (3000, 10500, .25, .06, 1.5, 12)},
 "sittelle": {"chant": (1100, 6500, .40, .4, 4.5, 15), "cri": (1300, 6500, .30, .08, 2.0, 12)},
 "epeiche": {"tambour": (250, 6000, .22, .30, 1.1, 12), "cri": (1600, 8500, .15, .03, .5, 12), "jeune": (2200, 9000, .25, .3, 3.0, 8)},
 "picnoir": {"cri": (900, 6000, .45, .3, 4.0, 10), "chant": (1000, 5000, .45, .8, 6.0, 6), "tambour": (200, 4500, .25, .6, 3.5, 6)},
 "picvert": {"chant": (900, 5000, .45, .8, 4.5, 10)},
 "coucou": {"chant": (380, 1100, 1.1, 2.2, 26.0, 8)},
 "ramier": {"chant": (280, 1100, .75, 2.0, 18.0, 8)},
 "geai": {"cri": (900, 9000, .25, .15, 1.6, 12), "alarme": (900, 9000, .25, .15, 2.2, 12)},
 "hulotte": {"chant": (450, 2200, 4.0, 1.0, 12.0, 8), "cri": (700, 5000, .5, .2, 2.5, 10), "jeune": (1800, 8000, .4, .15, 2.0, 12)},
 "buse": {"cri": (1300, 6000, .4, .4, 2.5, 8)}, "epervier": {"cri": (1800, 8500, .4, .3, 3.5, 8)}, "cerf": {"cri": (90, 3500, .8, 1.0, 9.0, 6)}, "renard": {"alarme": (350, 5000, .5, .15, 2.5, 8)},
 "grimpereau": {"chant": (3000, 9500, .35, .6, 2.6, 12)}, "longuequeue": {"cri": (2500, 10500, .25, .06, 1.8, 14)}, "corneille": {"cri": (400, 6000, .35, .15, 2.5, 10)}, "roitelet": {"chant": (5000, 10500, .35, .6, 4.0, 10)}, "nonnette": {"chant": (2500, 10500, .35, .4, 3.5, 10)},
}
# fichier : type (et saison). Tout vient de la fiche de l'enregistrement.
Q = {
 "rougegorge": {"XC124862": "chant", "W1CDR0001425": "chant", "XC481465": "chant", "XC482938": "chant", "XC249306": "chant", "120401_132827": "chant", "XC507922": "chant automne", "XC509839": "chant automne", "XC178578": "alarme"},
 "merle": {"W1CDR0001425_BD22": "chant", "XC125792": "chant", "XC483999": "chant", "XC561032": "chant", "XC541201": "alarme", "XC550669": "alarme", "XC479733": "jeune"},
 "grive": {"XC527483": "chant", "XC541198": "chant", "Song_Trush_6964": "chant", "XC107864": "chant"},
 "troglodyte": {"W1CDR0001461": "chant", "XC474428": "chant", "XC543697": "chant", "XC125791": "chant", "W1CDR0001470": "cri", "XC483802": "alarme", "XC554784": "alarme"},
 "pinson": {"W1CDR": "chant", "XC482887": "chant", "XC538284": "chant", "XC528744": "chant", "XC477972": "alarme", "XC539300": "cri", "XC477974": "jeune"},
 "fauvette": {"BD11": "chant", "XC478471": "chant", "XC543219": "chant", "XC546697": "alarme"},
 "pouillot": {"W1CDR": "chant", "XC482888": "chant", "XC481470": "chant", "XC538928": "cri"},
 "charbonniere": {"W1CDR": "chant", "XC527981": "chant", "XC538934": "chant", "XC129643": "chant", "XC531168": "alarme", "XC541197": "alarme", "XC516949": "cri"},
 "bleue": {"XC541811": "chant", "XC539315": "chant", "W1CDR": "cri", "XC538743": "alarme"},
 "sittelle": {"W1CDR0001520": "chant", "XC433160": "chant", "XC466459": "chant", "W1CDR0001532": "cri", "XC528003": "cri", "XC528002": "cri"},
 "epeiche": {"Dendrocopos_major_ogg": "tambour", "XC47350_mp3": "cri", "XC309807": "cri", "XC460852": "jeune", "bettelnd": "jeune"},
 "picnoir": {"spring_call_kuikui": "chant", "XC407246": "cri", "XC311605": "tambour"}, "picvert": {"XC468402": "chant", "W1CDR": "chant"},
 "coucou": {"W1CDR": "chant", "XC541195": "chant", "XC546155": "chant", "XC539049": "chant", "Cuculus_canorus_song": "chant"}, "ramier": {"XC561877": "chant", "XC108354": "chant"},
 "geai": {"XC493584": "cri", "XC538282": "alarme", "XC538961": "alarme", "XC541675": "alarme", "XC206059": "alarme"},
 "hulotte": {"XC583836": "chant", "W1CDR0001519": "chant", "W1CDR0001427": "cri", "XC583835": "cri", "XC457399": "jeune"},
 "buse": {"XC538277": "cri"}, "epervier": {"Accipiter_nisus_ogg": "cri"}, "cerf": {"W1CDR": "cri automne"}, "renard": {"W1CDR": "alarme"},
 "grimpereau": {"XC543231": "chant", "XC475244": "chant"}, "longuequeue": {"XC114614_mp3": "cri", "XC561015": "cri"}, "corneille": {"XC24828": "cri", "XC483801": "cri"}, "roitelet": {"XC538253": "chant", "XC545837": "chant"}, "nonnette": {"Poecile_palustris": "chant"},
}
SANS = {"XC554784": (1, 8), "XC550669": (1, 2, 3), "charbonniere W1CDR": (4, 5, 7), "XC527981": (2, 3), "XC309807": (1, 2, 3, 5, 6, 8, 10, 11), "XC466459": (1, 2, 5), "XC457399": (4,), "XC538282": (4,), "XC561877": (0, 1), "cerf W1CDR": (1, 2, 4), "XC475244": (8, 10), "XC114614_mp3": (4, 5)}   # phrases où un autre oiseau passe devant, écartées après lecture des planches
BANDE = {"XC541201": (900, 3000)}   # fichier : bande propre, quand un voisin chante plus haut
# fichiers où plusieurs cris, ou d'autres oiseaux, se mêlent : découpe à la main lue sur le spectrogramme (cri, début, fin, bande). XC108340 (pic noir) est écarté : l'oiseau du premier plan y est un pinson.
MAIN = {"spring_call_kuikui": [("chant", .93, 4.80, 1150, 3700)]}
def lire(f):
    x, sr = sf.read(str(f), dtype="float32", always_2d=True); e = (x ** 2).mean(0); x = x[:, int(np.argmax(e))] if x.shape[1] > 1 else x[:, 0]
    if sr != SR: g = np.gcd(sr, SR); x = signal.resample_poly(x, SR // g, sr // g)
    return x.astype(np.float32)
def phrases(x, p):
    """Repère les phrases du premier plan : énergie dans la bande de l'espèce, au-dessus du fond propre à chaque fréquence."""
    lo, hi, gap, mini, maxi, voulu = p; f, t, Z = signal.stft(x, SR, nperseg=N, noverlap=N - H, boundary="zeros"); S = np.abs(Z).astype(np.float32); b = (f >= lo) & (f <= min(hi, SR / 2 - 200)); fond = np.percentile(S, 22, axis=1, keepdims=True) * 1.35 + 1e-7; D = np.maximum(S - 2.2 * fond, 0)[b]; e = np.sqrt((D ** 2).sum(0)); e = ndimage.gaussian_filter1d(e, 1.0); haut = np.percentile(e, 98.5); seuil = haut * .055; on = e > seuil; dt = H / SR
    L = []; i = 0
    while i < len(on):
        if not on[i]: i += 1; continue
        j = i
        while j < len(on) and on[j]: j += 1
        if L and (i - L[-1][1]) * dt < gap: L[-1][1] = j
        else: L.append([i, j])
        i = j
    out = []
    for a, z in L:
        # trop long : on coupe au plus grand creux
        pile = [(a, z)]
        while pile:
            a, z = pile.pop()
            if (z - a) * dt <= maxi: out.append((a, z)); continue
            m = int(mini / dt); w = e[a + m:z - m]
            if len(w) < 4: continue
            c = a + m + int(np.argmin(ndimage.uniform_filter1d(w, 7))); pile += [(a, c), (c, z)]
    bon = []
    for a, z in out:
        d = (z - a) * dt
        if d < mini: continue
        dans = np.sqrt((e[a:z] ** 2).mean()); av, ap = e[max(0, a - 24):max(1, a - 3)], e[z + 3:z + 24]; autour = max(av.mean() if len(av) else 0, ap.mean() if len(ap) else 0); pur = D[:, a:z]; conc = np.sort(pur.sum(1))[::-1]; conc = conc[:max(3, len(conc) // 6)].sum() / max(conc.sum(), 1e-9)
        if a < 3 or z > len(e) - 3: continue
        bon.append((dans / (autour + .02 * haut) * (.4 + conc) * min(1, dans / (haut * .25)), a, z))
    fort = np.median(sorted([np.sqrt((e[a:z] ** 2).mean()) for _, a, z in bon], reverse=True)[:6]) if bon else 0; bon = [q for q in bon if np.sqrt((e[q[1]:q[2]] ** 2).mean()) > .34 * fort]; bon.sort(reverse=True); garde = sorted(bon[:voulu], key=lambda q: q[1]); return garde, S, fond, f, e, Z
def nettoyer(Z, S, fond, f, lo, hi):
    """Réduction de bruit douce : on baisse ce qui ne dépasse pas le fond, sans jamais descendre à zéro."""
    m = np.clip((S - 1.5 * fond) / (S + 1e-9), 0, 1) ** .8; m = ndimage.uniform_filter(m, (3, 3)); m = .025 + .975 * m; g = np.clip((f - lo * .55) / (lo * .3), 0, 1) * np.clip((min(hi * 1.35, SR / 2) - f) / (hi * .12), 0, 1); _, y = signal.istft(Z * m * g[:, None], SR, nperseg=N, noverlap=N - H, boundary=True); return y.astype(np.float32)
def planche(nom, vues):
    from PIL import Image, ImageDraw
    W, h = 1500, 130; im = Image.new("RGB", (W, (h + 4) * len(vues)), "white"); d = ImageDraw.Draw(im)
    for k, (titre, S, f, garde, y, lo, hi) in enumerate(vues):
        n = S.shape[1]; b = (f >= lo * .5) & (f <= min(hi * 1.25, SR / 2)); M = 20 * np.log10(S[b] + 1e-6); M = np.clip((M - np.percentile(M, 40)) / (M.max() - np.percentile(M, 40)), 0, 1); a = Image.fromarray((255 - 255 * M[::-1] ** .8).astype(np.uint8)).resize((W, h), Image.BILINEAR).convert("RGB"); im.paste(a, (0, k * (h + 4)))
        for s, i, j in garde: d.rectangle([i / n * W, k * (h + 4) + 2, j / n * W, k * (h + 4) + h - 2], outline=(230, 60, 20))
        d.text((4, k * (h + 4) + 2), f"{titre}  {len(garde)} phrases, {n * H / SR:.0f} s", fill=(0, 60, 200))
    PL.mkdir(parents=True, exist_ok=True); im.save(PL / f"{nom}.png")
def main(noms):
    OUT.mkdir(parents=True, exist_ok=True); [f.unlink() for n in noms or Q for f in OUT.glob(f"{n}_*.og?")]; J = OUT / "voix.json"; tout = json.loads(J.read_text(encoding="utf8")) if J.exists() else {}
    for nom in noms or Q:
        vues, voix = [], []
        for cle, typ in Q[nom].items():
            t = typ.split(); c = list((IN / nom).glob(cle + ".*")); saison = t[1] if len(t) > 1 else ""
            if not c: print(f"  {nom} {cle} : pas encore reçu"); continue
            x = lire(c[0]); p = (*BANDE[cle], *G[nom][t[0]][2:]) if cle in BANDE else G[nom][t[0]]; garde, S, fond, f, e, Z = phrases(x, p); y = nettoyer(Z, S, fond, f, p[0], p[1]); types = [t[0]] * len(garde)
            if cle in MAIN:
                garde, types, y = [], [], np.zeros_like(y)
                for cri, d0, d1, lo, hi in MAIN[cle]: i, j = int(d0 * SR), int(d1 * SR); y[i:j] = nettoyer(Z, S, fond, f, lo, hi)[i:j]; garde.append((1.0, int(d0 * SR / H), int(d1 * SR / H))); types.append(cri)
            vues.append((f"{cle} [{typ}]", S, f, garde, y, p[0], p[1])); types = [q for i, q in enumerate(types) if i not in SANS.get(cle, SANS.get(f"{nom} {cle}", ()))]
            garde = [q for i, q in enumerate(garde) if i not in SANS.get(cle, SANS.get(f"{nom} {cle}", ()))]
            if not garde: print(f"  {nom} {cle} : rien trouvé"); continue
            morceaux, fiches, pos = [], [], 0.0; pics = [np.abs(y[int(a * H):int(z * H)]).max() for _, a, z in garde]; ref = np.percentile(pics, 75) + 1e-9
            for (s, a, z), pic, cri in zip(garde, pics, types):
                i, j = max(0, int(a * H - .03 * SR)), min(len(y), int(z * H + (.16 if p[4] > 1 else .08) * SR)); w = y[i:j].copy(); fi, fo = int(.02 * SR), int((.14 if p[4] > 1 else .06) * SR); fo = min(fo, len(w) // 2); w[:fi] *= np.linspace(0, 1, fi) ** 2; w[-fo:] *= np.linspace(1, 0, fo) ** 2; w *= .7 / max(pic, ref * .35)
                r = np.sqrt(np.maximum(0, ndimage.uniform_filter1d(w ** 2, int(.012 * SR)))); pas = int(.01 * SR); env = r[pas // 2::pas]; env = np.clip(env / (np.percentile(env, 97) + 1e-9), 0, 1); fiches.append(dict(cri=cri, debut=round(pos, 4), duree=round(len(w) / SR, 4), gain=round(float(min(1, pic / ref)), 3), env=[int(v * 255) for v in env])); morceaux += [w, np.zeros(int(.1 * SR), np.float32)]; pos += len(w) / SR + int(.1 * SR) / SR
            A = np.clip(np.concatenate(morceaux), -1, 1); f_ = f"{nom}_{cle}.oga"
            with sf.SoundFile(str(OUT / f_), "w", SR, 1, format="OGG", subtype="VORBIS") as h:
                for i in range(0, len(A), 8192): h.write(A[i:i + 8192])
            voix.append(dict(id=f"{nom}_{cle}", fichier=f_, saison=saison, phrases=fiches)); print(f"  {nom:13} {cle:22} {typ:14} {len(fiches):2} phrases, {len(A) / SR:5.1f} s, {(OUT / f_).stat().st_size // 1024} Ko", flush=True)
        if voix: tout[nom] = voix; J.write_text(json.dumps(tout, separators=(",", ":")), encoding="utf8")
        if vues: planche(nom, vues)
if __name__ == "__main__": sys.stdout.reconfigure(encoding="utf8", errors="replace"); main(sys.argv[1:])
