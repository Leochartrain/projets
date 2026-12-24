"""Prépare le vallon des sources de l'Hermitière (forêt de Bercé) à partir du LiDAR HD de l'IGN.
Entrées (donnees/ign) : MNT.bil et MNH.bil (512 m x 512 m au pas de 50 cm), dalles LAZ 0509_6748 et 0509_6747.
Sorties (game/site)   : relief.bin, canopee.bin, houx.bin, arbres.bin
Usage : py -I tools/ign/site.py [telecharger]"""
import pathlib, subprocess, sys
sys.path.insert(0, r"D:/claude/outils/pylib")
import numpy as np
from scipy import ndimage as nd
R = pathlib.Path(__file__).resolve().parents[2]; D = R / "donnees/ign"; S = R / "game/site"
X0, Y1, N = 509343.75, 6747315.75, 1024          # coin nord-ouest en Lambert 93, points par cote
CX, CY = 215.0, 235.0                             # centre du monde, en metres depuis ce coin
DALLES = ["0509_6748", "0509_6747"]

def telecharger():
    D.mkdir(parents=True, exist_ok=True)
    wms = ("https://data.geopf.fr/wms-r/wms?SERVICE=WMS&VERSION=1.3.0&REQUEST=GetMap&CRS=EPSG:2154&STYLES=normal"
           "&FORMAT=image/x-bil;bits=32&WIDTH=1024&HEIGHT=1024"
           f"&BBOX={X0},{Y1-512},{X0+512},{Y1}&LAYERS=IGNF_LIDAR-HD_%s_ELEVATION.ELEVATIONGRIDCOVERAGE.LAMB93")
    for k in ("MNT", "MNH"): subprocess.run(["curl", "-s", wms % k, "-o", str(D / f"{k}.bil")], check=True)
    for t in DALLES:   # une dalle a la fois : le serveur refuse les rafales de requetes
        subprocess.run(["curl", "-sL", "https://data.geopf.fr/telechargement/download/LiDARHD-NUALID/"
            f"NUALHD_1-0__LAZ_LAMB93_HG_2024-12-20/LHD_FXX_{t}_PTS_LAMB93_IGN69.copc.laz", "-o", str(D / f"LHD_FXX_{t}.copc.laz")], check=True)

def vegetation(T):
    import laspy
    out = []
    for t in DALLES:
        f = D / f"LHD_FXX_{t}.copc.laz"
        if not f.exists(): print("dalle absente :", t); continue
        with laspy.open(str(f)) as r:
            for c in r.chunk_iterator(4_000_000):
                x = np.asarray(c.x) - X0; y = Y1 - np.asarray(c.y); m = (x > .5) & (x < 511.5) & (y > .5) & (y < 511.5)
                if not m.any(): continue
                x, y, z = x[m], y[m], np.asarray(c.z)[m]; h = z - T[(y * 2).astype(int), (x * 2).astype(int)]
                g = (h > .3) & (h < 60); out.append(np.stack([x[g], y[g], h[g]], 1).astype("f4"))
    return np.concatenate(out)

def main():
    T = np.fromfile(D / "MNT.bil", "<f4").reshape(N, N); H = np.clip(np.fromfile(D / "MNH.bil", "<f4").reshape(N, N), 0, 60)
    # la maison et l'etang au nord-est, hors de la promenade : relief lisse, foret prolongee
    P = vegetation(T); h = P[:, 2]; C = .25; M = N * 2
    i = (P[:, 1] / C).astype(int); j = (P[:, 0] / C).astype(int)
    occ = np.zeros((M, M), "f4")
    for a in range(1, 13):
        o = np.zeros((M, M), "u1"); m = (h >= a) & (h < a + 1); o[i[m], j[m]] = 1; occ += nd.maximum_filter(o, 3)
    bas = np.zeros((M, M), "f4"); m = (h >= .5) & (h < 5); np.add.at(bas, (i[m], j[m]), 1)
    buisson = nd.uniform_filter((nd.uniform_filter(bas, 5) > .5).astype("f4"), 9)
    hb = np.zeros((M, M), "f4"); m = (h >= .5) & (h < 7); np.maximum.at(hb, (i[m], j[m]), h[m]); hb = nd.percentile_filter(hb, 80, 5) * (buisson > .25)
    couv = nd.maximum_filter(H, 5).repeat(2, 0).repeat(2, 1)
    persist = buisson * (couv > 9)                                    # sous les arbres nus de janvier : le houx
    red = lambda a: a.reshape(N, 2, N, 2).mean((1, 3))
    np.stack([np.clip(red(persist) * 255, 0, 255), np.clip(red(hb) * 25, 0, 255)], -1).astype("u1").tofile(S / "houx.bin")
    (np.clip((T - 100) * 1000, 0, 65535)).astype("<u2").tofile(S / "relief.bin")
    (np.clip(H * 4, 0, 255)).astype("u1").tofile(S / "canopee.bin")
    # un arbre par sommet de houppier, recale sur la colonne de points la plus proche
    G = nd.gaussian_filter(H, 2.2); arbres = []; pris = np.zeros((N, N), bool)
    cand = np.argwhere((G == nd.maximum_filter(G, 5)) & (G > 5)); ordre = np.argsort(-G[cand[:, 0], cand[:, 1]])
    colonnes = nd.gaussian_filter(occ, .8)
    for k in ordre:
        y, x = cand[k]; ht = float(H[max(0, y-2):y+3, max(0, x-2):x+3].max()); r = min(max(.065 * ht + .9, 1.4), 3.9)
        q = int(r * 2)
        if pris[max(0, y-q):y+q+1, max(0, x-q):x+q+1].any(): continue
        pris[y, x] = True
        yy, xx = y * 2, x * 2; w = 10; b = colonnes[max(0, yy-w):yy+w+1, max(0, xx-w):xx+w+1]
        if b.size and b.max() >= 5:
            u, v = np.unravel_index(np.argmax(b), b.shape); yy = max(0, yy-w) + u; xx = max(0, xx-w) + v
        arbres.append((xx * C - CX, yy * C - CY, ht, r))
    A = np.array(arbres, "<f4"); A.tofile(S / "arbres.bin")
    ha = ((A[:, 0]**2 + A[:, 1]**2) < 80**2).sum() / (np.pi * .8**2)
    print(f"{len(P)} points de vegetation, {len(A)} arbres, {ha:.0f} arbres/ha au centre, hauteur mediane {np.median(A[:,2]):.0f} m, houx {100*(red(persist)>.4).mean():.1f} % du sol")

if __name__ == "__main__":
    if "telecharger" in sys.argv: telecharger()
    main()
