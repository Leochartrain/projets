# Sous-bois

Promenade photoréaliste dans un hectare de la forêt de Bercé (Godot 4.8 .NET, C#). État et suite : `docs/PLAN.md`. Choix techniques et budgets : `docs/SPEC.md`. Image : `docs/ART_BIBLE.md`. Animaux : `docs/ethogrammes/`.

## Commandes (Git Bash, à la racine)
- `. tools/env.sh` puis `build`, `vues <préfixe> [--views=1,8] [--season=Autumn] [--chez="nid:.4,180,.2,36"]`, `parcours 60`
- `lance sousbois` (ou `Sous-bois.cmd`) : jouer
- `tools/check.ps1` : compilation, tests, essai des saisons ; à passer avant chaque commit important
- Éthologie sans image : `dotnet tools/ethology/bin/Release/net10.0/Ethology.dll --matins=6`

## Pièges
- .NET, Godot, Blender et les bibliothèques Python sont portables dans `D:\claude\outils`.
- `vues` lance l'ancienne version si la compilation échoue : lire la sortie de `build` d'abord.
- `SousBois.Sim` ne référence jamais Godot. Les comportements y vivent, `game/` ne fait qu'afficher.
- Godot affiche les triangles dans le sens horaire. Un modèle retourné paraît « vide » de face.
- Pas de `return` dans une fonction `light()`. Les matériaux forestiers incluent `foret.gdshaderinc` et finissent par `MIST`.
- 8 Go de RAM : une seule tâche lourde à la fois (Blender, import Godot ou simulation).
- Voix : enregistrements de terrain seulement, jamais de synthèse. Après ajout : `tools/voix.py <espèce>`, lire la planche dans `captures/voix/`, puis `tools/credits.py`.
- BigSoundBank interdit le téléchargement automatique : donner les liens à Léo.
- Ne jamais pousser ni publier sans l'accord de Léo.
