# Sous-bois

Une promenade dans un hectare de la forêt de Bercé (Sarthe), à la première personne. On marche, on regarde, on écoute : aucun objectif, aucun texte à l'écran. Projet personnel et non commercial, en cours de développement, fait avec **Godot 4.8** et **C#**.

![Le sentier au printemps](docs/images/printemps.jpg)

## La forêt

- **Un vrai lieu** : le relief, la position et la hauteur des grands arbres et le tracé du ruisseau viennent des relevés LiDAR HD de l'IGN, aux sources de l'Hermitière. Le sentier et le sous-étage sont inventés.
- **Quatre saisons** qui changent sur place, avec leurs fleurs, leurs champignons, leur neige et leurs animaux.
- **Des animaux qui vivent leur vie** : oiseaux, chevreuils, sangliers, renards, cerfs, écureuils, papillons, araignées, une fourmilière. Au printemps, on peut voir leurs petits. Si on court, la forêt se vide.
- **De vraies voix** : 99 enregistrements de terrain de 25 espèces, aucun cri de synthèse.

| | |
|---|---|
| ![Jacinthes et stellaires au bord du sentier](docs/images/jacinthes.jpg) | ![L'automne, avec le menu ouvert](docs/images/automne.jpg) |
| ![L'hiver, avec le menu ouvert](docs/images/hiver.jpg) | |

## Sous le capot

- **Règles et affichage séparés.** `src/SousBois.Sim` contient le terrain, les plantes, le comportement des animaux et le mélange des sons en C# pur, sans aucune référence à Godot. `game/` affiche ce que la simulation décide.
- **Des comportements vérifiés** : des centaines de matinées sont simulées sans image, puis comparées aux fiches des espèces ([`docs/ethogrammes`](docs/ethogrammes)).
- **Mesuré sur une machine modeste** : environ 60 images/s en moyenne en 1080p (rendu interne à 80 %) sur une GTX 980 et un i5-6400, au printemps, la saison la plus lourde.

Les choix techniques sont dans [`docs/SPEC.md`](docs/SPEC.md), l'avancement et ce qui reste provisoire dans [`docs/PLAN.md`](docs/PLAN.md). Le vent, l'eau et les pas sont encore des bruits calculés.

## Lancer la promenade

Il faut Windows, [Godot 4.8 **.NET**](https://godotengine.org/download), le [SDK .NET 10](https://dotnet.microsoft.com/download) et [Git LFS](https://git-lfs.com).

```
git lfs install
git clone https://github.com/Leochartrain/sous-bois.git
cd sous-bois
dotnet build game/SousBois.csproj
godot --path game --import
godot --path game
```

`godot` désigne l'exécutable de Godot 4.8 .NET. L'import ne se fait qu'une fois. `Sous-bois.cmd` est un raccourci pour mon PC : ses chemins sont à adapter dans `tools/env.ps1`.

Marcher : ZQSD ou flèches · courir : Maj · s'accroupir : Ctrl · regarder de près : clic droit · menu : Échap.

## Comment il est fait

Sous-bois est développé avec un agent de développement IA ([Claude Code](https://claude.com/claude-code)) : je décide de ce que doit devenir la promenade, je la teste et je corrige le cap ; l'agent écrit le code.

## Crédits et licences

Les modèles, textures, photos et voix viennent d'auteurs cités un par un dans [`THIRD_PARTY.md`](THIRD_PARTY.md), et chaque ressource garde sa licence. Certaines (CC BY-NC) interdisent tout usage commercial ; les voix sont sous CC BY-SA. Relief : source IGN, LiDAR HD, Licence Ouverte Etalab 2.0.
