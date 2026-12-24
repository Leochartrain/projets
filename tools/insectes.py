"""Planches d'ailes de papillons, tirées de photos de spécimens de musées (Wikimedia Commons) : téléchargement, détourage, atlas.
Usage : py -I tools/insectes.py [chercher|atlas]"""
import json, pathlib, re, sys, time, urllib.error, urllib.parse, urllib.request
sys.path.insert(0, r"D:/claude/outils/pylib"); sys.stdout.reconfigure(encoding="utf8", errors="replace")
R = pathlib.Path(__file__).resolve().parents[1]; D = R / "donnees/insectes"; AGENT = {"User-Agent": "sous-bois-asset-fetch/1.0"}
PH = {"tircis_dos": "Pararge aegeria MHNT dos.jpg", "tircis_ventre": "MZLU-00150042 ventral (51111644552).jpg",
      "aurore_dos": "(MHNT) Anthocharis cardamines - Foret de Bouconne, France - male dorsal.jpg", "aurore_ventre": "(MHNT) Anthocharis cardamines - Foret de Bouconne, France - male ventral.jpg",
      "tabac_dos": "Argynnis paphia MHNT CUT 2013 3 24 PONT GERENDOINE Male Dorsal.jpg", "tabac_ventre": "Argynnis paphia MHNT CUT 2013 3 24 PONT GERENDOINE Male Ventral.jpg"}

def lire(u, essais=5):
    for i in range(essais):
        try: return urllib.request.urlopen(urllib.request.Request(u, headers=AGENT), timeout=60).read()
        except urllib.error.HTTPError as e:
            if e.code != 429 or i == essais - 1: raise
            s = int(e.headers.get("Retry-After") or 60) + 5; print("attente", s, "s", flush=True); time.sleep(s)

def chercher():
    D.mkdir(parents=True, exist_ok=True); q = urllib.parse.urlencode(dict(format="json", action="query", titles="|".join("File:" + v for v in PH.values()), prop="imageinfo", iiprop="url|size|extmetadata", iiurlwidth=1600))
    d = json.loads(lire("https://commons.wikimedia.org/w/api.php?" + q)); par = {p["title"][5:]: p for p in d["query"]["pages"].values()}; fiche = {}
    for k, t in PH.items():
        p = par.get(t); i = (p or {}).get("imageinfo")
        if not i: print("absent :", t); continue
        i = i[0]; m = i["extmetadata"]; g = lambda c: re.sub("<[^>]+>", "", m.get(c, {}).get("value", "")).strip(); fiche[k] = dict(titre=t, page=i["descriptionurl"], auteur=g("Artist"), licence=g("LicenseShortName"), texte=g("ImageDescription")[:300]); f = D / (k + ".jpg")
        if not f.exists(): time.sleep(6); f.write_bytes(lire(i["thumburl"]))
        print(k, f.stat().st_size // 1024, "Ko |", fiche[k]["licence"], "|", fiche[k]["auteur"], "|", fiche[k]["texte"][:120], flush=True)
    (D / "licences.json").write_text(json.dumps(fiche, ensure_ascii=False, indent=1), encoding="utf8")

# axe du corps (x, y du thorax), demi-corps à retirer, demi-envergure réelle en mètres
CORPS = {"tircis_dos": (900, 653, 44, .0215), "tircis_ventre": (999, 475, 26, .0215), "aurore_dos": (970, 471, 40, .0205), "aurore_ventre": (964, 494, 40, .0205), "tabac_dos": (962, 549, 42, .034), "tabac_ventre": (956, 565, 42, .034)}
AILE_TIRCIS = [(165,110),(200,105),(300,75),(450,65),(600,60),(760,55),(880,57),(980,75),(1080,110),(1170,150),(1250,195),(1300,240),(1330,285),(1330,330),(1310,385),(1265,440),(1200,490),(1140,525),(1070,580),(1000,625),(900,685),(838,712),(838,780),(828,850),(785,905),(775,950),(730,985),(670,1010),(640,1060),(610,1100),(560,1100),(500,1130),(455,1160),(400,1140),(340,1130),(280,1135),(240,1100),(210,1065),(150,1045),(130,980),(108,900),(100,500),(120,200)]

def atlas(T=512):
    """Demi-ailes droites, corps retiré : à gauche la face, à droite le revers ; une ligne par espèce."""
    import numpy as np
    from PIL import Image, ImageDraw
    from scipy import ndimage as nd
    out = R / "game/assets/insectes"; out.mkdir(parents=True, exist_ok=True); A = Image.new("RGBA", (2 * T, 3 * T)); meta = {}
    for i, (k, (x0, y0, dc, demi)) in enumerate(CORPS.items()):
        im = Image.open(D / (k + ".jpg")).convert("RGB"); a = np.asarray(im).astype("f4") / 255; v = a.max(2); s = (v - a.min(2)) / np.maximum(v, .01); yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]]
        if k == "tircis_dos": M = Image.new("L", im.size); ImageDraw.Draw(M).polygon([(840 + x / 1.5, 520 + y / 1.5) for x, y in AILE_TIRCIS], fill=255); m = np.asarray(M) > 0
        elif k == "tircis_ventre": m = ((s > .24) | (v < .52)) & (yy < 1000)
        elif k.startswith("aurore"): m = v > .20
        else: m = v > .33
        m = nd.binary_opening(nd.binary_fill_holes(m), iterations=7) if k != "tircis_dos" else m; lab, n = nd.label(m); m = lab == 1 + np.argmax(nd.sum(m, lab, range(1, n + 1))); m = nd.binary_fill_holes(m); m &= xx > x0 + dc * .75
        if "tircis" in k:   # sous-espèce du nord et de l'ouest : taches crème
            q = np.clip((s - .46) / .16, 0, 1) * np.clip((v - .50) / .2, 0, 1); q = q[..., None] * .8; a = a * (1 - q) + np.array([.90, .82, .62], "f4") * (v[..., None] * .98) * q
        if k == "tabac_ventre" or k == "tabac_dos": a = a * np.array([1.0, .80, .78], "f4") if k == "tabac_dos" else a * np.array([1.0, .93, .95], "f4")
        ys, xs = np.nonzero(m); larg = xs.max() - x0; cote = larg * 1.03; haut = max(0, int(y0 - ys.min())); z0 = y0 - cote * .5 if (ys.max() - ys.min()) <= cote else ys.min() - 4; z0 = min(z0, ys.min() - 4); cote = max(cote, ys.max() - z0 + 6)
        _, idx = nd.distance_transform_edt(~m, return_indices=True); c = a[idx[0], idx[1]]; al = np.clip(nd.gaussian_filter(m.astype("f4"), 1.2) * 1.15, 0, 1); q = Image.fromarray((np.dstack([np.clip(c, 0, 1), al]) * 255).astype("u1"), "RGBA").crop((int(x0), int(z0), int(x0 + cote), int(z0 + cote))).resize((T, T), Image.LANCZOS)
        A.paste(q, (i % 2 * T, i // 2 * T)); e = demi / larg; meta[k] = dict(cote=round(cote * e, 5), avant=round((y0 - z0) * e, 5)); print(k, meta[k], "surface", round(float(m.mean()), 3))
    # bords : on prolonge la couleur sous l'alpha pour éviter les liserés
    A.save(out / "ailes.png"); (out / "ailes.json").write_text(json.dumps(meta), encoding="utf8")

if __name__ == "__main__":
    {"chercher": chercher, "atlas": atlas}[sys.argv[1] if len(sys.argv) > 1 else "chercher"]()
