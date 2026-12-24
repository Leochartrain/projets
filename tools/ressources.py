"""Télécharge les ressources CC0 (Poly Haven, ambientCG) dans donnees/, avec contrôle des sommes MD5.
Usage : py -I tools/ressources.py [textures|modeles|ambientcg|tout]"""
import concurrent.futures as cf, hashlib, json, pathlib, sys, urllib.request, zipfile
RACINE = pathlib.Path(__file__).resolve().parents[1] / "donnees"
AGENT = {"User-Agent": "sous-bois-asset-fetch/1.0"}
TEXTURES = """dry_decay_leaves forest_leaves_02 forest_leaves_04 leaves_forest_ground winter_leaves brown_mud_leaves_01
mud_forest forrest_ground_01 stony_dirt_path forest_ground_04 brown_mud_03 park_dirt snow_02 river_small_rocks moss_wood
mossy_rock pine_bark jolcham_oak_bark_01 chinese_hackberry_bark tree_bark_03 japanese_zelkova_bark sakura_bark bark_willow_02
roots leafy_grass""".split()
MODELES = """celandine_01 moss_01 nettle_plant periwinkle_plant dry_branches_medium_01 dead_tree_trunk dead_tree_trunk_02
tree_stump_01 tree_stump_02 root_cluster_01 root_cluster_02 pine_roots single_root rock_moss_set_01 rock_moss_set_02 stone_01
rock_07 rock_09 boulder_01 bark_debris_01 grass_medium_01 grass_medium_02 shrub_sorrel_01 weed_plant_02 street_rat dandelion_01
pine_sapling_small fern_02""".split()
AMBIENT = """LeafSet014 LeafSet016 LeafSet012 LeafSet011 LeafSet017 LeafSet029 LeafSet024 LeafSet009 LeafSet019 LeafSet022
LeafSet018 LeafSet015 LeafSet030 LeafSet005 LeafSet023 LeafSet026 LeafSet006 LeafSet007 Bark001 Bark005 Bark007 Bark008 Bark009
Bark012 Bark013 Moss001 Moss002 Moss004 ScatteredLeaves001 ScatteredLeaves007""".split()

def lire(url, essais=3):
    for i in range(essais):
        try:
            return urllib.request.urlopen(urllib.request.Request(url, headers=AGENT), timeout=90).read()
        except Exception as e:
            if i == essais - 1: raise

def fichier(url, chemin, md5=None):
    if chemin.exists() and (not md5 or hashlib.md5(chemin.read_bytes()).hexdigest() == md5): return 0
    d = lire(url)
    if md5 and hashlib.md5(d).hexdigest() != md5: raise IOError("somme MD5 fausse : " + url)
    chemin.parent.mkdir(parents=True, exist_ok=True); chemin.write_bytes(d); return len(d)

def texture(nom, taille="2k"):
    f = json.loads(lire("https://api.polyhaven.com/files/" + nom)); n = 0
    for cle, court in (("Diffuse", "diff"), ("nor_gl", "nor"), ("Rough", "rough"), ("AO", "ao"), ("Displacement", "disp")):
        if cle in f:
            e = f[cle][taille]; e = e.get("jpg") or e.get("png")
            n += fichier(e["url"], RACINE / "polyhaven/textures" / nom / f"{court}.{e['url'].rsplit('.',1)[1]}", e.get("md5"))
    return nom, n

def modele(nom, taille="2k"):
    f = json.loads(lire("https://api.polyhaven.com/files/" + nom))["gltf"]; e = (f.get(taille) or f[sorted(f)[0]])["gltf"]
    d = RACINE / "polyhaven/modeles" / nom; n = fichier(e["url"], d / (nom + ".gltf"), e.get("md5"))
    for rel, i in e["include"].items(): n += fichier(i["url"], d / rel, i.get("md5"))
    return nom, n

def ambientcg(nom, taille="2K-JPG"):
    d = RACINE / "ambientcg" / nom
    if d.exists() and any(d.iterdir()): return nom, 0
    z = d.with_suffix(".zip"); n = fichier(f"https://ambientcg.com/get?file={nom}_{taille}.zip", z)
    d.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(z) as a:
        for m in a.namelist():
            if m.lower().endswith((".jpg", ".png")) and "/" not in m: (d / m).write_bytes(a.read(m))
    z.unlink(); return nom, n

if __name__ == "__main__":
    quoi = sys.argv[1] if len(sys.argv) > 1 else "tout"; taches = []
    if quoi in ("textures", "tout"): taches += [(texture, t) for t in TEXTURES]
    if quoi in ("ambientcg", "tout"): taches += [(ambientcg, t) for t in AMBIENT]
    if quoi in ("modeles", "tout"): taches += [(modele, t) for t in MODELES]
    total = 0
    with cf.ThreadPoolExecutor(5) as p:
        for f in [p.submit(a, b) for a, b in taches]:
            try: nom, n = f.result(); total += n; print(f"{nom:28s} {n/1e6:7.1f} Mo", flush=True)
            except Exception as e: print("ECHEC", e, flush=True)
    print(f"total {total/1e6:.0f} Mo")
