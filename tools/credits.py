"""Écrit THIRD_PARTY.md à partir des relevés faits au téléchargement : rien n'est recopié à la main.
Usage : py -I tools/credits.py"""
import json, pathlib, re, sys
sys.stdout.reconfigure(encoding="utf8", errors="replace"); R = pathlib.Path(__file__).resolve().parents[1]
code = "\n".join(f.read_text(encoding="utf8") for f in [*(R / "tools").glob("*.py"), *(R / "tools/blender").glob("*.py"), *(R / "src").rglob("*.cs"), *(R / "game/scripts").glob("*.cs")] if f.name not in ("ressources.py", "credits.py"))
res = (R / "tools/ressources.py").read_text(encoding="utf8"); utile = lambda k: [x for x in re.search(k + r' = """(.*?)"""', res, re.S)[1].split() if re.search(r"\b" + re.escape(x) + r"\b", code)]
L = ["# Ressources tierces", "", "Fichier produit par `tools/credits.py`. Tout le reste (relief traité, arbres, herbes, nid, feuilles posées, animations, textures de plumage et de pelage, bruits de vent, d'eau et de pas) est calculé par le code du projet.", "",
     "Projet personnel, non commercial : les licences NC sont acceptées, les licences ND refusées. **À revoir si le projet devait un jour être vendu.**", "",
     "## Terrain", "", "- Relief et hauteur de la végétation : **LiDAR HD, IGN** (forêt de Bercé, vol de janvier 2024), Licence Ouverte Etalab 2.0. Mention : « Source : IGN, LiDAR HD ». Tuiles et traitement : `tools/ign/`.", "",
     "## Textures et objets", "", "Domaine public (CC0 1.0), aucune mention obligatoire.", "",
     "- **Poly Haven**, textures : " + ", ".join(f"[{x}](https://polyhaven.com/a/{x})" for x in utile("TEXTURES")) + ".",
     "- **Poly Haven**, objets : " + ", ".join(f"[{x}](https://polyhaven.com/a/{x})" for x in utile("MODELES")) + ".",
     "- **ambientCG** : " + ", ".join(f"[{x}](https://ambientcg.com/view?id={x})" for x in utile("AMBIENT")) + ".",
     "- **Wikimedia Commons**, écorce du hêtre : quatre photos d'AnRo0002, CC0 1.0, " + ", ".join(f"[Fagus sylvatica {k}](https://commons.wikimedia.org/wiki/File:20140212Fagus_sylvatica{k}.jpg)" for k in (5, 6, 7, 8)) + ".", "",
     "## Modèles d'animaux", "", "Trouvés dans l'index Objaverse, licence relevée sur la page Sketchfab de chaque auteur. Seule la forme de départ est reprise : proportions, squelette, pelage ou plumage et animations sont refaits par `tools/blender/`.", "",
     "| Dans la forêt | Modèle d'origine | Auteur | Licence |", "|---|---|---|---|"]
A = json.loads((R / "donnees/animaux/licences.json").read_text(encoding="utf8")); NOM = {"CC Attribution": "CC BY 4.0", "CC0 Public Domain": "CC0 1.0", "CC Attribution-NonCommercial": "CC BY-NC 4.0"}
for k, quoi in (("cerf", "Chevrette, brocard, faon"), ("sanglier", "Laie, marcassins"), ("renard", "Renarde, renardeaux"), ("rougegorge", "Tous les petits oiseaux, les pics, le geai, le ramier, le coucou, l'épervier et les oisillons"), ("hulotte", "Chouette hulotte et ses jeunes"), *[(k, q) for k, q in (("ecureuil_roux", "Écureuil roux"), ("lapin", "Lapin")) if f'importer("{k}")' in code]):
    a = A[k]; L.append(f"| {quoi} | [{a['nom'].replace('|', '·')}]({a['page']}) | {a['auteur']} | {NOM.get(a['licence'], a['licence'])} |")
L.append("| Écureuil roux et ses petits | [Street Rat](https://polyhaven.com/a/street_rat), un rat entièrement remodelé | Sean Buckley, Poly Haven | CC0 1.0 |")
I = json.loads((R / "donnees/insectes/licences.json").read_text(encoding="utf8")); L += ["", "Ailes des papillons : photos de spécimens (Wikimedia Commons), détourées ; les taches du tircis sont recolorées en crème, comme dans la sous-espèce de l'ouest de la France.", "", "| Papillon | Photo | Auteur | Licence |", "|---|---|---|---|"]
for k, x in I.items(): L.append(f"| {dict(tircis='Tircis', aurore='Aurore', tabac='Tabac d’Espagne')[k.split('_')[0]]}, {dict(dos='face', ventre='revers')[k.split('_')[1]]} | [{x['titre'].rsplit('.', 1)[0]}]({x['page'].replace('(', '%28').replace(')', '%29')}) | {x['auteur']} | {x['licence']} |")
L += ["", "À vérifier : le modèle « High-Per Realistic Europen Robin » est publié sous CC BY par son auteur ; je n'ai pas de preuve indépendante de son origine.", "", "## Voix des animaux", "",
      "Uniquement des enregistrements de terrain, pris sur Wikimedia Commons (beaucoup viennent de xeno-canto, le numéro XC est conservé). Ils sont découpés en phrases, filtrés dans la bande de l'espèce et le bruit de fond est réduit : les fichiers du jeu sont donc des versions modifiées. Aucune synthèse. Licence CC BY-SA : les fichiers de `game/assets/voix/` restent sous la même licence que leur original.", "",
      "| Espèce | Enregistrement | Auteur | Licence | Cris gardés |", "|---|---|---|---|---|"]
C = json.loads((R / "donnees/sons/commons.json").read_text(encoding="utf8")); V = json.loads((R / "game/assets/voix/voix.json").read_text(encoding="utf8")); sys.path.insert(0, str(R / "tools"))
CH = eval(re.search(r"CHOIX = (\{.*?\n\})", (R / "tools/sons.py").read_text(encoding="utf8"), re.S)[1]); FR = dict(rougegorge="Rouge-gorge", merle="Merle noir", grive="Grive musicienne", troglodyte="Troglodyte", pinson="Pinson des arbres", fauvette="Fauvette à tête noire", pouillot="Pouillot véloce", charbonniere="Mésange charbonnière", bleue="Mésange bleue", nonnette="Mésange nonnette", sittelle="Sittelle torchepot", epeiche="Pic épeiche", picnoir="Pic noir", picvert="Pic vert", coucou="Coucou gris", ramier="Pigeon ramier", geai="Geai des chênes", hulotte="Chouette hulotte", buse="Buse variable", epervier="Épervier d'Europe", cerf="Cerf élaphe", renard="Renard roux", grimpereau="Grimpereau des jardins", longuequeue="Orite à longue queue", corneille="Corneille noire", roitelet="Roitelet à triple bandeau")
manque = 0
for esp, voix in V.items():
    for v in voix:
        cle = next((c for c in CH[esp] if re.sub(r"[^A-Za-z0-9]+", "_", c) == v["id"][len(esp) + 1:]), None); x = next((x for x in C[esp] if cle and cle in x["titre"]), None)
        if not x: manque += 1; print("sans fiche :", v["id"]); continue
        cris = {}
        for p in v["phrases"]: cris[p["cri"]] = cris.get(p["cri"], 0) + 1
        aut = x["auteur"] or "voir la page"; L.append(f"| {FR.get(esp, esp)} | [{x['titre'][5:].rsplit('.', 1)[0]}]({x['page']}) | {aut} | {x['licence']} | {', '.join(f'{n} {c}' for c, n in cris.items())} |")
L += ["", "## Mesures scientifiques", "", "- Démarche des fourmis : lois et positions des pieds tirées de [Walking kinematics of ants carrying food in the mandibles vs. gaster](https://zenodo.org/record/13844044) (Bouisset, Fourcassié, Merienne), CC BY 4.0. Les valeurs sont recalculées, aucun fichier n'est repris dans le jeu.", "- Les autres sources naturalistes sont citées dans les fiches de `docs/ethogrammes/`."]
L += ["", "## Logiciels", "", "- Godot 4.8 .NET (MIT), .NET 10 (MIT), Blender 5.2 LTS (GPL, outil seulement).", "- Outils Python : numpy, scipy, Pillow, soundfile, laspy, requests (BSD, MIT, HPND, Apache 2.0), hors du jeu.", "- Étudiés, non utilisés : Terrain3D (MIT), 2Retr0/GodotGrass (MIT), Modular Tree (GPL-3), Octahedral Impostors (MIT). Aucun code repris.", ""]
(R / "THIRD_PARTY.md").write_text("\n".join(L), encoding="utf8"); print(len(L), "lignes,", sum(len(v) for v in V.values()), "voix,", manque, "sans fiche")
