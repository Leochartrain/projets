# Projets — Léo Chartrain

Développeur web et applicatif. Je conçois et je livre des applications complètes (web, mobile, bureau) en travaillant avec un agent de développement IA ([Claude Code](https://claude.com/claude-code)) : je cadre le besoin, je fais les choix techniques, je relis, je teste et je mets en ligne.

Ce dépôt rassemble mes projets personnels et mes réalisations pour des associations et des commerces. Deux projets professionnels ont un code privé, car ils contiennent des données réelles : ils sont décrits ici sans ces données.

## À la une : l'outil du Repair Café

**[repaircafe-lares.pages.dev](https://repaircafe-lares.pages.dev)** · code privé (données réelles de l'association)

Un Repair Café associatif de la Sarthe gérait tout dans un classeur Excel avec des macros VBA. J'en ai fait une application web, en phase d'essai avec son responsable :

- **Site public** : prochaine séance, prise de rendez-vous en ligne, tarifs, appel aux bénévoles.
- **Gestion** sur le modèle du classeur, pour que l'équipe s'y retrouve : adhésions (tarifs par commune), dépôt et suivi des réparations, facturation des pièces, caisse, statistiques de la saison, documents à imprimer, exports Excel.
- **Reprise des données** : un script importe le classeur, et le résultat est vérifié contre les totaux de l'Excel.
- **Sécurité et RGPD** : comptes de l'équipe, journal des modifications, anonymisation automatique des visiteurs au bout de 3 ans, hébergement en Europe.

React, TypeScript, Hono, Cloudflare Pages + D1, tests d'API.

## Projets en ligne

| Projet | Ce que c'est | Technique | Voir |
|---|---|---|---|
| **[FPS1](FPS1/)** | Jeu de tir à la première personne dans le navigateur : bots, manches avec bombe, grenades, et un 1 contre 1 en ligne en pair-à-pair. | Three.js, TypeScript, WebRTC (PeerJS), déploiement continu par GitHub Actions | [Jouer](https://leochartrain.github.io/projets/) |
| **[Site de boulangerie](boulangerie_demo/)** | Site de démonstration présenté aux commerçants : « ouvert / fermé » en temps réel, spécialités, commande de gâteaux, plan d'accès. Le nom et la ville se personnalisent dans l'adresse. | Astro, Cloudflare Pages | [boulangerie-demo.pages.dev](https://boulangerie-demo.pages.dev) |
| **[Site de salon de coiffure](coiffure_demo/)** | Même principe, avec les tarifs et une prise de rendez-vous en ligne (prestation, coiffeur, créneaux libres). | Astro, Cloudflare Pages | [coiffure-demo.pages.dev](https://coiffure-demo.pages.dev) |
| **[Les recettes de Léo](les_recettes_de_leo/)** | Site de mes recettes de pâtisserie : quantités recalculées selon le nombre de parts et la taille du moule, fiches « Recipe » pour Google, recettes d'autres pâtissiers créditées. | Astro, schema.org, Cloudflare Pages | [les-recettes-de-leo.pages.dev](https://les-recettes-de-leo.pages.dev) |

## Applications

| Projet | Ce que c'est | Technique |
|---|---|---|
| **[Sillon](sillon/)** | Lecteur de musique pour une bibliothèque FLAC, sans compte ni abonnement. Moteur audio écrit en Rust (FLAC, ALAC, MP3, AAC dont HE-AAC…), installateur Windows. Version téléphone : la même interface en application web installable. | Tauri 2, Rust (Symphonia, cpal), SQLite, React, PWA |
| **[Fonte](fonte/)** | Carnet de musculation pour Android : modèles de séance, séries, minuteur de repos, records, statistiques. Tout reste sur le téléphone, avec sauvegarde en fichier. | React, Capacitor, IndexedDB, tests unitaires et parcours de bout en bout |
| **[Carnet de famille](recettes/)** | Application pour sauver les recettes de famille et les partager dans des groupes privés, avec invitations, photos, notes et mode cuisine. Les règles d'accès sont appliquées par la base de données elle-même et couvertes par des tests. Un mode visite (`npm run demo`) la montre sans compte. *En cours.* | React, TypeScript, Supabase (Postgres, Row Level Security), tests avec PGlite |
| **Prospection** | Outil de suivi commercial (CRM) pour démarcher les entreprises locales : fiches, statuts, journal des échanges, relances automatiques, lien vers le site de démonstration adapté au secteur, export Excel. Il tourne en local. | React, Hono, SQLite, tests d'API — code privé |

## Vidéo et images générées par le code

| Projet | Ce que c'est | Technique |
|---|---|---|
| **[Crétacé](dino_film/)** | Film de 15 secondes où tout est produit par le code : terrain, végétation, dinosaures animés, lumière, caméra et bande-son. Rendu image par image, reproductible. | Three.js, shaders, Web Audio, Playwright, ffmpeg |
| **[24 Heures de la Bille](bille_24h/)** | Teaser en motion design pour un événement local, avec des plans en 3D. | Remotion (React), Three.js |
| **[Short pâtisserie](short_patisserie/)** | Modèle de vidéo verticale pour une recette : 14 plans, textes et durées réglés dans un seul fichier, il ne reste qu'à déposer les rushes. | Remotion (React) |

## Jeux

| Projet | Ce que c'est | Technique |
|---|---|---|
| **[Sous-bois](https://github.com/Leochartrain/sous-bois)** | Promenade photoréaliste dans un hectare de la forêt de Bercé, à partir des relevés LiDAR de l'IGN : quatre saisons, animaux au comportement simulé, vraies voix d'oiseaux. *En cours, dépôt à part.* | Godot 4.8, C#, shaders, Blender, Python |
| **[Rado](https://github.com/Leochartrain/rado)** | Jeu de survie sur un radeau : construction, navigation, îles à explorer, chasse et élevage. *En cours, dépôt à part.* | Godot 4.8, C#, tests des règles |
| **[Le Refuge](refuge/)** | Jeu de gestion en vue isométrique : bâtiments, animaux, reproduction avec une génétique (gènes dominants, récessifs, mutations). Graphismes dessinés par le code. | Phaser 4, TypeScript, tests des règles |
| **[Échecs du Bois](échecs/)** | Échecs contre 6 bots de 200 à 1000 Elo, toutes les règles, classement Elo, export PGN. | JavaScript sans dépendance, moteur 0x88, recherche alpha-bêta |
| **[Route 201](pokemon/)** | Projet de fan non commercial : exploration, combats et captures selon les règles de Pokémon Diamant et Perle. | TypeScript, Canvas 2D, tests des formules de combat |
| **[Mystic Woods](mystic_woods/)** | Petit action-RPG en vue de dessus : vagues de monstres, combat à l'épée. | JavaScript sans dépendance |

Route 201 et Mystic Woods utilisent des graphismes sous licence, qui ne sont pas dans ce dépôt : leur README explique comment les récupérer.

## Aussi dans ce dépôt

- **[Les Ouessants de Croset](ouessants_de_croset/)** : site vitrine d'une association d'éco-pâturage (Astro). Il attend les textes et les coordonnées de l'association avant d'être publié officiellement.

## Ma façon de travailler

- **Cadrer avant de coder** : un brief et des maquettes validés avant la première ligne (exemple : [`recettes/docs/`](recettes/docs/)). Pour le Repair Café, un inventaire de l'ancien classeur, feuille par feuille, pour ne rien perdre.
- **Tester ce qui compte** : règles d'accès d'une base de données, règles d'un jeu, calculs métier. Les parcours sont vérifiés dans un vrai navigateur, au format ordinateur et téléphone.
- **Faire valider par les utilisateurs** : un outil fait pour d'autres est essayé par les personnes qui vont s'en servir avant chaque mise en ligne.
- **Protéger les données** : aucune donnée personnelle ni aucun secret dans le code, hébergement en Europe, licences des ressources respectées et auteurs crédités.
- **Livrer** : sites sur Cloudflare Pages, jeu publié par GitHub Actions, installateur Windows.

Chaque projet a son README avec les commandes pour le lancer.
