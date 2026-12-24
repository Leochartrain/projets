"""Telecharge les modeles d'animaux retenus (Sketchfab, licences Creative Commons, via le jeu de donnees Objaverse).
Source, auteur et licence : THIRD_PARTY.md. Usage : py -I tools/animaux.py [nom...]"""
import gzip, json, pathlib, sys, urllib.request, concurrent.futures as cf
R = pathlib.Path(__file__).resolve().parents[1]; OUT = R / "donnees/animaux"; OUT.mkdir(parents=True, exist_ok=True); BASE = "https://huggingface.co/datasets/allenai/objaverse/resolve/main/"
L = dict(renard_repos="4e37c3", sanglier="fdd9a3", porcelet="8343f1", cerf="5d6c6d", tete_cerf="745e4e", lapin="2e27ec", lievre="48caf8", furet="a5c717", ecureuil="871a80", rougegorge="49bf02", grive="efd1e0", pic="7fa251", roitelet="ab9151", etourneau="2aefae", cincle="6b36ba", bouvreuil="b27e90", effraie="0e65de", hulotte="9ce8ef", colombe="cc36e7", becasse="7b6f7b", troglodyte="03a71a", tangara="1b8507", geai="6408ce", flicker="c1ce69", buse="e440e7", epervier="8c68c3")
def prendre(nom, uid, chemins):
    f = OUT / f"{nom}.glb"
    if f.exists(): return f"{nom} deja la"
    u = [k for k in chemins if k.startswith(uid)][0]; d = urllib.request.urlopen(urllib.request.Request(BASE + chemins[u], headers={"User-Agent": "curl"}), timeout=170).read(); t = f.with_suffix(".tmp"); t.write_bytes(d); t.replace(f); return f"{nom} {len(d) / 1e6:.1f} Mo {u}"
if __name__ == "__main__":
    idx = OUT / "object-paths.json.gz"
    if not idx.exists(): idx.write_bytes(urllib.request.urlopen(urllib.request.Request(BASE + "object-paths.json.gz", headers={"User-Agent": "curl"}), timeout=120).read())
    ch = json.loads(gzip.open(idx).read()); choix = {k: v for k, v in L.items() if len(sys.argv) < 2 or k in sys.argv}
    with cf.ThreadPoolExecutor(3) as ex:
        for q in cf.as_completed({ex.submit(prendre, k, v, ch): k for k, v in choix.items()}):
            try: print(q.result(), flush=True)
            except Exception as e: print("ECHEC", e, flush=True)
