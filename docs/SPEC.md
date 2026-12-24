# Sous-bois : choix techniques

Un hectare de forêt réelle, au printemps, une heure après le lever du soleil. On marche, on regarde, on écoute. Aucun texte, aucun objectif, un seul menu (Échap).

## Machine et budgets

GTX 980 (4 Go), i5-6400 (4 fils), 8 Go de RAM, écran 1920 × 1080. Mesures du 24 décembre 2026, `parcours 60` (une minute de marche sur le sentier, faune et son actifs).

| | Limite fixée | Mesuré |
|---|---|---|
| Images par seconde, moyenne | 60 | **61** |
| 1 % des images les plus lentes | 40 au moins | **51** |
| Pire image | | 22,4 ms |
| Résolution interne | 80 % au moins | 84 %, puis FSR 1 |
| Mémoire vidéo | 3 Go | 0,82 Go |
| Mémoire vive (Godot + .NET) | 2,5 Go | 0,46 Go |
| Faune, processeur par image | 3 ms | 0,3 ms |
| Son | | 9 % d'un cœur, sur son propre fil |

## Le lieu

Trois lieux de Bercé comparés avec les vraies données LiDAR HD de l'IGN (vol de janvier 2024, Licence Ouverte Etalab 2.0). Coordonnées Lambert 93.

| Lieu | Pente moyenne | Surface sous arbres de plus de 28 m | Soleil à 8 h 20 | Avis |
|---|---|---|---|---|
| **Sources de l'Hermitière** (509600, 6747060) | 10° | 68 % | 56 % | **Retenu** : vallon, ruisseau, grands arbres, lumière du matin |
| Fontaine de la Coudre (503188, 6746936) | 11° | 57 % | 38 % | Très proche, plus sombre le matin |
| Futaie des Clos (512345, 6745986) | 1,3° | 62 % | 1 % | Les arbres les plus célèbres, mais plat et à l'ombre |

Pris du réel : le relief au pas de 50 cm (affiché à 25 cm), la position et la hauteur des grands arbres, le tracé du ruisseau. Inventé : le sentier, le sous-étage, les espèces arbre par arbre (déduites du terrain et des essences connues de Bercé), le microrelief.

## Architecture

- `src/SousBois.Sim` : C# pur, sans Godot. Relief, placement des plantes, arbres et herbes générés, lumière filtrée, vent, animaux, mélangeur de son. Testable et simulable sans image.
- `game/` : Godot 4.8 (Forward+). Affiche ce que la simulation décide.
- `tools/` : chaîne d'assets relançable (Python, Blender), captures, mesures, éthologie.

Repère : x vers l'est, z vers le sud, en mètres ; altitude 0 = 106 m.

## Végétation

- Arbres et herbes sortent d'un générateur maison (l'extension Modular Tree est sous GPL et ne donne ni nos espèces ni nos niveaux de détail). Au moins six individus par espèce dominante.
- Feuilles découpées au plus près de leur contour, test alpha avec lissage MSAA, jamais de mélange de transparence.
- Arbres : quatre niveaux de détail pour le bois (15, 48 et 115 m), quatre pour le feuillage (34, 66 et 130 m) ; de près, les jeunes arbres ont de vraies feuilles en relief. Les cartes s'agrandissent quand leur nombre baisse : le couvert garde la même densité.
- Herbes : cases de 4 m remplies à l'approche, deux ou trois niveaux par plante.
- Tri du plus proche au plus lointain, pour ne pas dessiner ce qui sera caché.

## Lumière

- Soleil : ombres dynamiques jusqu'à 40 m, multipliées par des taches de soleil calculées à partir de la trouée réelle des cimes (grille 3D). Au-delà, la grille seule.
- Ambiance : ciel par les trouées, vert transmis par les cimes, rebond du sol. Ni lancer de rayons, ni éclairage global dynamique.
- Brume basse dans les creux, rayons seulement quand la géométrie les permet.
- Le soleil avance en temps réel ; la grille est recalculée toutes les minutes sur un fil séparé.

## Faune

Chaque animal a des sens (vue coupée par les troncs et le relief, ouïe selon l'allure et le sol, odorat porté par le vent), des besoins, une mémoire et des réactions par degrés. Un cri est un événement que tous peuvent entendre : l'alarme du merle fait lever la tête du chevreuil. Rien n'est déclenché par le passage du promeneur. Rien n'apparaît ni ne disparaît à l'écran.

Les pattes sont posées par cinématique inverse : un pied au sol ne glisse pas. Le bec suit l'enveloppe du son.

## Son

Mélangeur maison à 32 kHz : retard entre les deux oreilles, ombre de la tête, étouffement par la distance et le feuillage, réverbération de forêt. Chaque voix sort d'un animal présent, à sa place. Une voix enregistrée = un seul individu.

## Saisons

Printemps (5 mai), été (4 juillet), automne (25 octobre), hiver (15 janvier, neige). Changer de saison reconstruit la forêt pendant un fondu : feuillage, herbes, sol, lumière, brume, espèces présentes, chants.

## Solutions étudiées et écartées

| Projet | Licence | Décision |
|---|---|---|
| Terrain3D 1.1.0 | MIT | Conçu pour de grands mondes ; un relief d'un seul bloc de 512 m suffit et coûte moins |
| 2Retr0/GodotGrass | MIT | Une seule herbe sur terrain plat ; l'idée des niveaux de détail est reprise, pas le code |
| Modular Tree | GPL-3 | Voir plus haut |
| Octahedral Impostors | MIT | Godot 3, abandonné. Les arbres lointains restent en géométrie allégée |
| Steam Audio pour Godot | archivé | Mélangeur maison, plus léger |
