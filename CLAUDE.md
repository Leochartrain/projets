# Sous-bois

Promenade photoréaliste dans un hectare de la forêt de Bercé (Godot 4.8 .NET, C#). État et suite : `docs/PLAN.md`. Choix techniques et budgets : `docs/SPEC.md`. Image : `docs/ART_BIBLE.md`. Animaux : `docs/ethogrammes/`.

## Commandes (Git Bash, à la racine)
- `. tools/env.sh` puis `build`, `vues <préfixe> [--views=1,8] [--season=Autumn] [--chez="nid:.4,180,.2,36"]`, `parcours 60`
- `vues` accepte aussi `--at="repère,cap,tangage,œil,champ;…"`, `--quand="geste"`, `--graine=`, `--sans=arbres,herbes,…`, `--ombre=portée,coupure,flou`, `--expo=`, `--ciel=`, `--contraste=`. Noms pour `--chez` : espèces, `loge`, `terrier`, `toile0`, `fourmiliere`, `colonne0`, `fourmi0`, `eau0`, `herbe.Fern2`, `arbuste.3`, `arbre.Oak0`
- `vus Spring 1` : ce qu'un promeneur voit vraiment. `--essai=<dossier/>` : les quatre saisons à la suite
- `lance sousbois` (ou `Sous-bois.cmd`) : jouer
- `tools/check.ps1` : compilation, tests, essai des saisons ; à passer avant chaque commit important
- Éthologie sans image : `dotnet tools/ethology/bin/Release/net10.0/Ethology.dll --matins=6 [--saison=Autumn] [--promeneur=balade --vus] [--suivre=renarde]`
- Tests en quatre parties parallèles (environ 100 s) : `--filter` sur `LifeTests`, `SquirrelTests|WoodpeckerTests`, `FlockTests|GroundTests`, puis le reste

## Pièges
- .NET, Godot, Blender et les bibliothèques Python sont portables dans `D:\claude\outils`.
- `vues` lance l'ancienne version si la compilation échoue : lire la sortie de `build` d'abord.
- `SousBois.Sim` ne référence jamais Godot. Les comportements y vivent, `game/` ne fait qu'afficher.
- Godot affiche les triangles dans le sens horaire. Un modèle retourné paraît « vide » de face ; si son matériau se voit des deux côtés, il est éclairé par l'intérieur (voile gris à l'ombre). `Gfx.Mesh` les redresse ; contrôle : `vues x --faces`.
- `PROJECTION_MATRIX[1][1]` est négatif sous Vulkan : toujours `abs(...)`. Pas de `dFdx` dans `foret.gdshaderinc` (sert aussi au brouillard). Jamais de `//` au milieu d'une ligne de shader : `/* */`.
- Avant une mesure de fluidité, une exécution à blanc après tout changement de shader. La taille de la carte d'ombre se règle dans `project.godot` ; changée en marche, Godot l'arrondit à une puissance de deux.
- Plantes : `UV.x` dit la matière (-1 tige, 0 à 1 limbe, 2 à 2,5 pétale, -2 à -5 champignon et baie) et les dizaines de `UV.y` la saison (1 fleur, 2 fruit). Six plantes ont un niveau -1 « à portée de main ».
- Maillages et textures : toujours `Gfx.Surface` et `Gfx.Texture`, qui protègent les données du ramasse-miettes.
- Écorces : `tools/ecorces.py` coud le chêne et le hêtre à partir de vrais morceaux ; `UV.y` monte le long du tronc, donc les photos se lisent avec `-UV.y`.
- Reliefs `_n.webp` sans alpha = BC5 (sols, écorces, objets) ; avec alpha = plantes. `tools/imports.py` règle les deux.
- Pelages et plumages : de petites cartes de mèches ou de plumes (`BeastSkin.Tufts`, `BirdSkin.Plumules`), colorées par la peinture au point où elles s'attachent. Un défaut de couleur se corrige dans `tools/blender/`, puis `importer`. `oiseau.gdshaderinc` sert au corps et aux plumules.
- Ne pas changer la qualité des ombres en marche : à-coup de 70 ms. `parcours 30 --regard` mesure la fluidité avec le zoom.
- Pas de `return` dans une fonction `light()`. Les matériaux forestiers incluent `foret.gdshaderinc` et finissent par `MIST`.
- 8 Go de RAM : une seule tâche lourde à la fois (Blender, import Godot ou simulation).
- Voix : enregistrements de terrain seulement, jamais de synthèse. Après ajout : `tools/voix.py <espèce>`, lire la planche dans `captures/voix/`, puis `tools/credits.py`.
- BigSoundBank interdit le téléchargement automatique : donner les liens à Léo.
- Ne jamais pousser ni publier sans l'accord de Léo.
