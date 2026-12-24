# Fourmi rousse des bois (*Formica rufa*)

Fiche écrite **avant** le code (24 décembre 2026).

## Ce que disent les sources
- **Taille et couleur** : ouvrières de 4,5 à 9 mm, de tailles très inégales dans un même nid. Tête et thorax roux, dessus de la tête et abdomen brun noir ([Wikipédia](https://en.wikipedia.org/wiki/Formica_rufa), [Larousse](https://www.larousse.fr/encyclopedie/vie-sauvage/fourmi_rousse/184566)).
- **Nid** : dôme d'aiguilles, de brindilles, d'écailles de bourgeons et de grains de résine, en lisière ou près d'un chemin, au soleil, souvent sur une vieille souche ([waldwissen](https://www.waldwissen.net/fr/habitat-forestier/faune-forestiere/insectes-invertebres/fourmis-des-bois-en-suisse), Larousse). De 100 000 à 400 000 ouvrières.
- **Chaleur** : 25 à 30 °C à l'intérieur de mars à octobre. Aux premiers rayons, des ouvrières se chauffent en paquets sur le dôme, puis rentrent la chaleur (waldwissen).
- **Pistes** : 5 à 8 par nid, de 50 à 100 m, vers les arbres à pucerons. Retour avec 3 à 8 mg de miellat dans l'abdomen, gonflé. Activité surtout de 7 h à 19 h (Larousse). Une piste peut porter des centaines de fourmis à la fois ([étude de 2024](https://pmc.ncbi.nlm.nih.gov/articles/PMC10924020)).
- **Défense** : jet d'acide formique jusqu'à 1 m (Larousse).
- **Marche, mesurée** ([Bouisset, Fourcassié, Merienne, données CC BY 4.0](https://zenodo.org/record/13844044)) : 7,0 cm/s à vide, 4,9 cm/s l'abdomen plein, 4,0 cm/s avec une proie ; pas de 10,2, 8,6 et 7,9 mm. J'en tire la loi « pas (mm) = 4,40 + 0,846 × vitesse (cm/s) ». Trois pattes au sol à la fois, chaque pied posé 55 % du temps.

**Présence à Bercé : non sourcée.** Je n'ai trouvé aucune mention pour la forêt ni pour la Sarthe, seulement pour la Loire-Atlantique et la Bretagne ([Gouraud 2021](https://insectes-sociaux.univ-tours.fr/dictionnaire-amoureux-des-fourmis/Noms%20propres/G/Gouraud%20Clement/Gouraud-2021-PAB.pdf), lu dans un extrait de recherche).

## Ce qui est simulé
- **Un seul nid**, le même toute l'année, à 2,8 m à gauche du sentier et 5 m après le départ : soleil du matin sur la face tournée vers le promeneur, pin à 8 m, pente douce, contre une vieille souche. Lieu choisi parmi 2 071 points du bord du sentier ; le départ de la promenade a été avancé pour qu'on y arrive tout de suite.
- **Trois pistes** jusqu'à de vrais arbres, puis sur leur tronc. L'une d'elles traverse le sentier. Elles sont balayées jusqu'à la terre entre les feuilles mortes.
- **Chaque fourmi a une vie continue** : elle sort par une entrée, court sur le dôme, prend une piste, monte dans l'arbre, redescend chargée, rentre par une entrée. Elle ne disparaît que dans un trou ou haut sur un tronc.
- **Pas mesurés** : la longueur du pas suit la loi ci-dessus, les pieds ne glissent pas. Une fourmi chargée ralentit dans le rapport mesuré.
- **Rencontres** : deux fourmis qui se croisent nez à nez s'arrêtent parfois et se touchent des antennes.
- **Saisons** : paquets au soleil et trafic lent au printemps ; plein trafic en été ; quelques ouvrières lentes en automne ; personne en hiver, sous la neige.
- **Alerte** : un pas à moins de 60 cm les met en alerte. Elles courent plus vite, certaines se dressent, l'abdomen vers l'avant. Le calme revient en une minute si le promeneur s'écarte ou ne bouge plus.

## Mes estimations, sans source
Vitesses sur le terrain (la moitié environ de celles du laboratoire par un matin frais de mai), nombre de fourmis visibles, longueur des pistes (4 à 9 m, plus courtes qu'en vrai, pour rester dans le bois modélisé), durée des rencontres et des alertes, part des fourmis chargées. La loi du pas a été mesurée sur de grandes ouvrières : pour les petites, je la réduis selon leur taille (puissance 0,8), sans source. Les proies sont stylisées : petite chenille verte ou moucheron sombre.

## Contrôle (24 décembre 2026, matinée n° 5)
| | Printemps | Été | Automne | Hiver |
|---|---|---|---|---|
| Fourmis dehors | 1 384 | 1 229 | 96 | 0 |
| dont au soleil, en paquets | 786 | 0 | 0 | 0 |
| Vitesse à vide | 3,2 cm/s | 4,5 cm/s | 2,0 cm/s | |
| Vitesse chargée de miellat | 2,4 cm/s | 3,3 cm/s | 1,6 cm/s | |
| Vitesse avec une proie | 2,0 cm/s | 2,7 cm/s | | |

- Une image coûte de 0,01 à 0,17 ms de processeur.
- Huit tests (`AntTests.cs`) : nid au soleil et loin des troncs, trois pistes sans obstacle jusqu'à l'écorce, aucun saut ni disparition à découvert en 100 s de vie continue, pas égal à la distance parcourue, ralentissement par la charge, paquets du côté du soleil, alerte puis retour au calme.
- Défauts trouvés par ces tests et corrigés : un saut de 1 à 5 cm au pied des arbres, là où le sol penche, et des ouvrières qui entraient dans le bois de la souche.
- La matière du dôme est entièrement calculée (`tools/aiguilles.py` : 62 000 aiguilles, brindilles et écailles à leur vraie taille), sans photographie.
