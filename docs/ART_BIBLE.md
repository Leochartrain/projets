# Direction artistique

Un seul but : hésiter entre photo et image calculée. En cas de doute, on enlève.

## Lumière
- Soleil bas, tiède, jamais orange. Ombres vertes et froides, jamais noires.
- L'œil s'adapte : on entre dans un creux, il s'éclaircit lentement.
- Contraste fort dans le feuillage : une feuille au soleil touche une feuille à l'ombre.
- Pas de rayon sans trouée au-dessus.

## Couleurs, mesurées sur 16 photos de hêtraies au printemps

| | Photos sans brume | Photos avec brume | Sous-bois aujourd'hui |
|---|---|---|---|
| Vert du feuillage (R, V, B) | 86, 107, 39 | 112, 125, 84 | 98, 115, 62 |
| Saturation du vert | 0,63 | 0,31 | 0,44 |
| Sol de feuilles (R, V, B) | 73, 61, 44 | 72, 60, 44 | 80, 70, 47 |
| Jacinthes (R, V, B) | 74, 72, 103 | aucune | 84, 85, 121 |
| Lumière de l'image (2, 25, 50, 75, 98 %) | 19, 48, 74, 109, 194 | 40, 70, 104, 135, 206 | 32, 60, 89, 129, 208 |

Mesure à refaire après chaque changement de lumière : `py -I tools/couleurs.py "captures/<préfixe>-*.png"`.
L'exposition et le contraste se règlent saison par saison dans `game/scripts/Seasons.cs`. L'hiver ne s'éclaircit pas : le relief de la neige disparaît.

On reste entre les deux : matin humide, brume légère, pas de carte postale.

## Matières
- Tronc de hêtre : gris, lisse, yeux et moustaches des anciennes branches, coulures de pluie, voile d'algues vertes. Chêne : crevasses profondes. Pin : orangé en haut.
- Clarté d'un tronc à l'ombre : à peu près celle du sol à côté (rapport 0,3 à 2,2 sur huit photos, médiane 1,1), et plutôt chaude que verte.
- Pied des arbres : jamais une coupe nette. Racines, mousse, feuilles amassées, terre humide.
- Sol : feuilles de l'an passé ternes et brunes, jamais orange vif au printemps.
- Fleurs du sol : mesurées sur des photos de près. Clochette de jacinthe : bleu sur vert entre 1,5 et 2,1 ; en tapis, 1,3 à 1,6. Le rendu pâlit les violets : la teinte de base est donc plus saturée.
- Chaque chose en son temps : fleurs au printemps, baies de muguet vertes en juillet et rouges en octobre, champignons en automne, brins secs l'hiver avec un filet de neige là où ils sont couchés.
- Mousse : vert sourd, seulement où il fait humide et à l'ombre.

## Animaux
- La silhouette d'abord : on doit reconnaître l'espèce à contre-jour.
- Pelage et plumage mats. Œil toujours vivant : reflet, paupière.
- Les petits : tête plus grosse, pattes trop longues, gestes maladroits. Pas de regard humain, pas de peluche.
- On entend beaucoup, on aperçoit parfois.

## Méthode
Douze points de vue fixes, comparés à des photos. On note les trois écarts les plus visibles, on corrige le premier, on recommence.

Écarts connus au 25 décembre :
1. Entre les troncs, moins de feuillage que sur les photos.
2. Pente de jacinthes au-delà de 78 m : encore lisse au zoom (plus près, touffes dessinées).
3. Aile repliée des petits oiseaux et paupière close de la hulotte, encore simples de très près.

Corrigés depuis la première version : fleurs du sol vues à portée de main (nervures, rosée, corolles à six pièces), tiges éclairées par l'intérieur, gros troncs (vraies écorces cousues par `tools/ecorces.py`), jeunes hêtres et noisetiers en parapluie, fougères, ombre trop sombre, jacinthes trop pâles, nappes de jacinthes, ruisseau, soleil trop dur, houx mats, carrés sur les feuilles mortes au soleil rasant, bord des ombres, pelages (mèches couchées), plumages (plumules barbues, teintes calées sur photos), trame des ombres au zoom.
