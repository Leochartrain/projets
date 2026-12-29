# Plan et avancement

Demande de Léo dans la nuit du 23 au 24 décembre 2026 : développer sans attendre de validation, pousser le réalisme, ajouter des petits et des saisons. Le 24, après un premier essai : continuer selon ce plan. **Les arrêts de fin de phase prévus par le brief sont donc suspendus.** Tout choix fait seul est listé plus bas et peut être défait.

## Où j'en suis

Le jeu se lance avec `lance sousbois`. Le code est public depuis le 29 décembre 2026 : https://github.com/Leochartrain/sous-bois (branche `phase-0`).

| Phase | État |
|---|---|
| 0. Reconnaissance | Faite. Lieu choisi par moi : à valider |
| 1. Fondations | Faites : relief IGN, arbres, mesures, essai de charge |
| 2. Placette parfaite | En cours : très proche d'une photo à plus de 5 m, et les fleurs du sol se regardent à portée de main. Pelages et plumages refaits le 25 décembre d'après photos ; Léo ne les a pas encore vus |
| 3. L'hectare complet | Fait, sentier de 515 m. Au printemps, la saison la plus lourde : 58 à 59 images/s de moyenne, 44 à 45 pour les 1 % les plus lentes, carte graphique à 77 °C (objectif : 60 et 40) |
| 4. Atmosphère et son | 99 voix réelles de 25 espèces présentes dans la forêt. Vent, eau et pas provisoires (calculés) |
| 5. Faune visible | **Toutes les espèces du brief y sont**, plus quelques autres (liste ci-dessous) |
| 6. Finition | Menu, réglages, quatre saisons qui changent sur place, sans écran noir. Reste l'exécutable Windows |

## Qui vit dans la forêt

- **Toute l'année** : 22 espèces d'oiseaux et la chouette hulotte, chevrette et brocard, laie, renarde.
- **Printemps** : faon tapi, marcassins, renardeaux, nid de merle et ses quatre oisillons, jeunes hulottes, pics noirs à leur loge, sept jeunes orites en rang, écureuil et ses trois petits, papillons, bourdons, trente toiles perlées de rosée, une fourmilière (près de 1 400 ouvrières dehors).
- **Été** : faon qui suit sa mère, biche et son petit tacheté, marcassins plus grands.
- **Automne** : cerf au brame et ses biches, épeires et nappes de linyphies, six champignons (cèpe, amanite tue-mouches près des bouleaux et des pins, hypholomes au pied des arbres, clitocybes, trompettes-de-la-mort dans les creux frais, mycènes).
- **Hiver** : harde de biches, écureuils en poursuite, empreintes dans la neige, aboiements du renard.

### Ce qu'un promeneur aperçoit
36 promenades simulées de 13 minutes par saison ; part de celles où l'animal est visible au moins 1,5 s.

| | Printemps | Été | Automne | Hiver |
|---|---|---|---|---|
| Chevrette | 36 % | 19 % | 19 % | 53 % |
| Brocard | 33 % | 19 % | 28 % | 64 % |
| Faon | 56 % | 11 % | | |
| Biche | | 17 % | 61 % | 86 % |
| Cerf | | | 14 % | |
| Laie | 8 % | 3 % | 19 % | 36 % |
| Renarde | 8 % | sous 3 % | sous 3 % | 11 % |
| Écureuil (petits au printemps) | 22 % | 33 % | 78 % | 92 % |

Le calcul suppose un promeneur attentif, qui regarde dans la bonne direction. Chevreuils vus à 26 m environ.

**Si je cours, la forêt se vide.** Même tronçon de sentier, huit matinées de printemps : 3,4 oiseaux à moins de 14 m en marchant, 1,1 en courant ; trois fois moins de chants. Avant le 24 décembre au soir, courir ne changeait rien au nombre d'oiseaux proches : c'était un défaut.

## À juger par Léo

1. **Les voix, au casque.** Je les ai choisies en lisant leurs spectrogrammes, je ne les ai jamais entendues. Aucune n'est validée. Planche d'écoute : `captures/ecoute.html`.
2. **Le lieu** : les sources de l'Hermitière.
3. **La démarche et la fuite** du chevreuil et du renard, et le nouveau pelage vu avec le zoom (clic droit).
4. **La comparaison à une photo** : quel est le premier détail qui trahit l'image ?

## Quatre questions

1. Le lieu te convient-il, ou préfères-tu la fontaine de la Coudre ?
2. Peux-tu aller à Bercé prendre quelques photos et sons (liste dans `references/LISEZMOI.md`) ?
3. Acceptes-tu des modèles d'animaux sous licence CC BY et CC BY-NC, avec crédit ? C'est le cas aujourd'hui, et cela interdit de vendre le jeu.
4. Le soleil avance en temps réel : le gardes-tu, ou veux-tu une matinée figée ?

## Choix faits seul

- Lieu, tracé du sentier, départ au repère 413 (cinq mètres avant la fourmilière).
- Clic droit pour regarder de près : ajout de ma part, à retirer si tu le trouves de trop.
- Espèces hors du brief : pics noir et vert, orite, grimpereau, roitelet, corneille, cerf et biches, sangliers, tabac d'Espagne.

## Provisoire ou moyen

- Vent, ruisseau, gouttes, ailes et pas : bruits calculés, en attendant les fichiers à télécharger à la main.
- **Une voix enregistrée = un seul oiseau.** Beaucoup d'individus restent donc muets, et certains cris manquent (liste dans `docs/ethogrammes/README.md`). La clé xeno-canto règlerait l'essentiel.
- Chevreuil, sanglier, écureuil, bourdons : muets, aucun enregistrement libre trouvé.
- Présence à Bercé : sourcée pour le cerf et le pic noir. Les autres sont communes en forêt de plaine, sans vérification une par une ; aucune source trouvée pour le pic vert ni pour les fourmis rousses.
- Champignons : espèces choisies d'après leur milieu, aucun inventaire de Bercé trouvé.
- Distances de fuite : les études donnent des moyennes toutes espèces confondues, pas une valeur par espèce. Les miennes sont des estimations.
- Un faon né avant le 5 mai, de jeunes hulottes et de jeunes orites déjà branchées à cette date sont précoces, mais possibles.
- Le cerf ouvre à peine la bouche quand il brame : son modèle n'a pas d'intérieur de gueule. Le groin du sanglier reste simplifié à moins de 3 m.
- Le modèle du rouge-gorge, base de tous les petits oiseaux : origine à vérifier.
- Les fiches des premières espèces ont été écrites après le code, contrairement au brief ; celles des araignées et des fourmis, avant.

## Ensuite

1. Écarts à la photo (voir `ART_BIBLE.md`) : feuillage entre les troncs. Animaux : ailes ouvertes des oiseaux et paupière de la hulotte.
2. Éthologie : 200 matinées de 20 min comparées aux fiches le 25 décembre (50 par saison, sans promeneur). Corrigés : jeunes hulottes jamais endormies, épervier bavard, tambourinage trop fréquent en janvier. À vérifier : les aboiements du renard en plein jour l'hiver (19 par heure). À refaire avec un promeneur.
3. Vrais bruits de vent, d'eau et de pas dès que les fichiers sont là.
4. Exécutable Windows (demande les modèles d'export de Godot, environ 1 Go : à confirmer).
5. Plus tard : lapins et lapereaux, neige qui tombe des branches, buse, pic cendré.
