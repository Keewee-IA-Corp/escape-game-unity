# Décisions

| # | Date | Décision | Raison |
|---|---|---|---|
| 1 | 2026-12-01 | **Unity 6000.6.11f1** (non LTS) | Seule version installée avec le module Web ; éprouvée sur le pilote `ile-unity`. Validé par l'utilisateur. |
| 2 | 2026-12-01 | Publication sur la branche **`gh-pages`** (build dans `Builds/WebGL/`, non versionné sur `main`) | `main` ne grossit pas à chaque build. Validé par l'utilisateur (prime sur la règle `docs/` du CLAUDE.md commun). |
| 3 | 2026-12-01 | **Assets libres de droits autorisés** (CC0 de préférence), listés dans `CREDITS.md` | Nécessaires pour le rendu semi-réaliste et l'audio. Validé par l'utilisateur (prime sur le CLAUDE.md commun). |
| 4 | 2026-12-01 | Style **semi-réaliste, ambiance mystique japonaise** (pas de low-poly) | Choix de l'utilisateur, fidèle à la référence. Textures PBR CC0 + géométrie procédurale/assets CC0. |
| 5 | 2026-12-01 | **Commandes tactiles** (joystick, glisser pour regarder, boutons) en plus du clavier/souris/manette | Exigence du CLAUDE.md commun (jeu jouable sur mobile). |
| 6 | 2026-12-01 | Maillages construits **par code** ou assets CC0 ; **pas de ProBuilder** ; Cinemachine seulement pour la cinématique | Générateurs reproductibles (`AgentScripts/`). |
| 7 | 2026-12-01 | **Profondeur de champ** seulement en menu et cinématique, pas en jeu | Coût GPU en WebGL/mobile. |
| 8 | 2026-12-01 | Pilotage de l'éditeur par **Unity CLI + package Pipeline** (pas de serveur MCP Unity) | Aucun serveur MCP Unity connecté ; le CLI couvre les mêmes besoins. |
| 9 | 2026-12-01 | Projet créé dans un dossier temporaire puis déplacé | `unity projects create` refuse un dossier existant (il contenait `References/`). |
| 10 | 2026-12-01 | `tools/deploy-webgl.ps1` délègue à `deploy-webgl.sh` via le Bash de Git for Windows | Une seule logique de déploiement à maintenir. |
| 11 | 2026-12-01 | Build lancé **dans l'éditeur ouvert** quand il y en a un (`script run --detach`) | Unity refuse d'ouvrir le même projet deux fois en batchmode. |
| 12 | 2026-12-01 | Image du README dans `docs/media/` (LFS) | `Screenshots/` sert aux captures de travail et n'est pas versionné. |
| 13 | 2026-12-01 | `BuildScript.BuildWebGL()` bascule la plateforme active sur WebGL **avant** le build | URP ne recalcule le shader prefiltering que pour la plateforme active ; sinon `Mobile_RPAsset` reste périmé et toutes les variantes ForwardLit sont retirées (objets invisibles). Un profil « WebGL » dédié sera créé en phase 4. |
