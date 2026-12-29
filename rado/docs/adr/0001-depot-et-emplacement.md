# 0001 : dépôt et emplacement

- **État** : remplacé le 2026-12-29. À la demande de Léo, Rado est désormais le dossier `rado` du dépôt `projets`, avec son historique et Git LFS.
- **Contexte** : le dépôt `Projets` est public sur GitHub, et chaque push y redéploie des sites. Rado aura des binaires lourds (Git LFS) et une branche par phase.
- **Décision** : `D:\claude\Projets\rado` est un **dépôt git local à part**, ignoré par `Projets` (comme `offres_emploi`), avec LFS pour `*.glb *.png *.jpg *.exr *.hdr *.wav *.ogg *.blend`. Aucun dépôt distant tant que Léo ne le demande pas. Outils portables dans `D:\claude\outils` (hors dépôt).
- **Conséquences** : pas de sauvegarde distante. Le disque D: est un disque dur, donc imports plus lents (accepté, C: n'a que 19 Go libres).
