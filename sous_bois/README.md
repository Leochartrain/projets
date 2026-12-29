# Sous-bois

**Une simulation de balade dans la forêt de Bercé, en Sarthe.**

![Le sentier au printemps, bordé de jacinthes](docs/images/printemps.jpg)

C'est le matin, la brume se lève, et vous êtes seul sur un sentier. Il n'y a rien à gagner, rien à ramasser, aucun texte à l'écran. On marche, on s'arrête, on écoute. Et si on sait se faire discret, la forêt finit par se montrer : un rouge-gorge sur une branche basse, une chevrette et son faon dans les jacinthes, une chouette endormie contre un tronc.

## Le principe

- **Se promener.** Un sentier de 515 mètres traverse un hectare de forêt : un vallon, un ruisseau, de grands chênes et des hêtres. On peut le suivre ou le quitter.
- **Observer.** Les animaux ne sont pas là pour le joueur. Ils mangent, chantent, dorment, élèvent leurs petits, et s'enfuient si on s'approche trop. Une rencontre n'est jamais garantie.
- **Être discret.** En marchant, on croise trois fois plus d'oiseaux de près qu'en courant.
- **Revenir.** Chaque saison a sa lumière, ses plantes et ses scènes, et le soleil avance en temps réel.

| | |
|---|---|
| ![Une chevrette et son faon tacheté dans les jacinthes](docs/images/faon.jpg) | ![Un rouge-gorge sur une branche basse](docs/images/rougegorge.jpg) |

## Quatre saisons au même endroit

On passe de l'une à l'autre sur place, depuis le menu.

| Printemps | Été |
|---|---|
| ![Le vallon au printemps](docs/images/vallon-printemps.jpg) | ![Le vallon en été](docs/images/vallon-ete.jpg) |
| Jacinthes, faons, marcassins, renardeaux, nid de merle, toiles perlées de rosée | Faon qui suit sa mère, biche et son petit, papillons |

| Automne | Hiver |
|---|---|
| ![Le vallon en automne](docs/images/vallon-automne.jpg) | ![Le vallon sous la neige](docs/images/vallon-hiver.jpg) |
| Brame du cerf, champignons, feuilles mortes | Empreintes dans la neige, harde de biches, écureuils en poursuite |

## Une vraie forêt

Le lieu existe : ce sont les sources de l'Hermitière, dans la forêt de Bercé. Le relief, la position et la hauteur des grands arbres et le tracé du ruisseau viennent des relevés laser de l'IGN (LiDAR HD). Le sentier et les petites plantes sont inventés, avec des espèces choisies pour ce milieu.

Les voix des animaux sont **99 enregistrements de terrain de 25 espèces**, jamais des sons de synthèse. Le vent, l'eau et les pas sont encore des bruits calculés, en attendant mieux.

## Commandes

| Action | Touche |
|---|---|
| Marcher | `Z` `Q` `S` `D` ou flèches |
| Courir | `Maj` |
| S'accroupir | `Ctrl` |
| Regarder de près | Clic droit |
| Menu : saison, heure, son, image | `Échap` |

Au casque, c'est mieux : les chants situent les oiseaux avant qu'on les voie.

## Lancer la balade

Il n'y a pas encore de version prête à jouer, il faut ouvrir le projet depuis son code. Sous Windows, avec [Godot 4.8 **.NET**](https://godotengine.org/download), le [SDK .NET 10](https://dotnet.microsoft.com/download) et [Git LFS](https://git-lfs.com) :

```
git lfs install
git clone https://github.com/Leochartrain/projets.git
cd projets/sous_bois
dotnet build game/SousBois.csproj
godot --path game --import
godot --path game
```

`godot` désigne l'exécutable de Godot 4.8 .NET. L'import ne se fait qu'une fois. `Sous-bois.cmd` est un raccourci pour mon PC : ses chemins sont à adapter dans `tools/env.ps1`.

## Sous le capot

- **Godot 4.8 et C#.** Toute la vie de la forêt (terrain, plantes, comportement des animaux, mélange des sons) est écrite en C# pur dans `src/SousBois.Sim`, sans dépendre du moteur. `game/` affiche ce que la simulation décide.
- **Des comportements vérifiés.** Des matinées entières sont simulées sans image, puis comparées aux [fiches des espèces](docs/ethogrammes).
- **Une machine modeste.** Environ 60 images/s en moyenne en 1080p (rendu interne à 80 %) sur une GTX 980 et un i5-6400, au printemps, la saison la plus lourde.

Pour aller plus loin : [choix techniques](docs/SPEC.md), [direction artistique](docs/ART_BIBLE.md), [avancement et points provisoires](docs/PLAN.md).

## Comment il est fait

Projet personnel, en cours de développement avec un agent de développement IA ([Claude Code](https://claude.com/claude-code)) : je décide de ce que doit devenir la balade, je la teste et je corrige le cap ; l'agent écrit le code.

## Crédits et licences

Les modèles, textures, photos et voix viennent d'auteurs cités un par un dans [`THIRD_PARTY.md`](THIRD_PARTY.md), et chaque ressource garde sa licence. Certaines (CC BY-NC) interdisent tout usage commercial ; les voix sont sous CC BY-SA. Relief : source IGN, LiDAR HD, Licence Ouverte Etalab 2.0.
