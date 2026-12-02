# PLAN — Kiri no Shima (霧の島)

Escape game 3D à la première personne, Unity 6 + URP, cible principale WebGL (GitHub Pages).
Jeu en ligne (cible) : https://keewee-ia-corp.github.io/escape-game-unity/

---

## Étape 0 — État des lieux (fait le 2026-12-01)

### Outils
| Élément | Constat |
|---|---|
| Skills chargés | `unity:using-unity` (index de 33 skills Unity), `unity-pipeline`. À charger selon la phase : `new-unity-project`, `unity-cli`, `unity-package-management`, `urp-postprocessing`, `create-ui`, `localize-unity-project`, `craft-game-floors`, `optimize-web`, `optimize-audio`. |
| « Serveur MCP Unity » | **Absent.** Le pilotage de l'éditeur passe par le **Unity CLI 1.1.0 + package `com.unity.pipeline`** (déjà validé sur le pilote `ile-unity`) : `script run` (générateurs C# hors `Assets/`), `capture game_view`, `editor.playmode start/stop`, `console status`, `job wait`, `test run`. Même rôle qu'un MCP, sans édition manuelle des `.unity`/`.prefab`. |
| Unity | Seul éditeur complet installé : **6000.6.11f1** avec le module **Web Build Support** (celui du pilote). Les autres versions listées (6000.0, 6000.3 LTS…) n'ont pas de module Web. |
| Projet | Le dossier ne contient que `References/JapanIles.png` : **pas encore de projet Unity** (création en phase 1). |
| Git | `git` 2.56 + `git-lfs` 3.8 installés. Le dossier n'est pas encore un dépôt. |
| GitHub | `Keewee-IA-Corp/escape-game-unity` existe, **public**, **vide** (rien à récupérer avant le premier push). Un identifiant GitHub est stocké dans Git Credential Manager (le pilote a poussé avec). Pas de clé SSH. |
| `gh` CLI | **Non installé.** Nécessaire pour activer Pages par API et créer la release v1.0.0. `winget` est disponible. |

### Analyse de la référence `References/JapanIles.png`
- **Point de vue** : depuis le lac, au sud-ouest, caméra à ~15–20 m de haut, plongée douce (~20°), regard vers le nord-est. L'île occupe le tiers central-bas ; l'eau le tiers inférieur ; décor lointain le tiers supérieur.
- **Île** : plateau surélevé de 2–4 m au-dessus de l'eau, bordé d'un cordon continu de gros rochers gris arrondis et moussus, herbe dense, nombreux buissons ronds.
- **Maison** : au centre-haut, légèrement en retrait (nord). Bois brun-roux sombre, pilotis bas, véranda (engawa) avec garde-corps, toit à deux niveaux en tuiles gris-noir, rives relevées. Petite dépendance/auvent sur sa droite (est).
- **Chemin** : dalles plates grises (tobi-ishi) qui partent de la rive sud/sud-est, montent en S vers l'est de la maison.
- **Arbres** : 2 grands feuillus vert vif (un à gauche de la maison, un derrière au centre) ; cerisiers rose saumon : un grand à l'ouest, un derrière-gauche de la maison, un derrière-droite ; un buisson rose sur la rive est.
- **Lanternes tōrō** : une sur les rochers côté ouest, une à mi-chemin côté est, une près du torii, d'autres le long du chemin.
- **Torii** : rouge, petit, au nord-est derrière la végétation, à droite de la maison.
- **Pontons** : ouest = ponton sur pilotis avec petit abri à toit (lieu du réveil) ; sud = plate-forme carrée en planches (bas-gauche) ; sud-est = passerelle longue et étroite en planches (bas-droite, évasion finale).
- **Eau** : bleu sombre, quasi miroir, reflets de l'île et du ciel, nénuphars en tapis au sud-ouest et à l'est, quelques lotus blancs/roses.
- **Arrière-plan** : à gauche, falaises verticales coiffées de forêt ; au centre-droit, grand cône enneigé (type Fuji) avec brume à sa base ; à droite, collines/pitons boisés ; rive boisée lointaine sur toute la largeur.
- **Lumière** : soleil bas, venant de l'arrière-gauche (ouest), lumière dorée rasante, contre-jour sur les feuillages, ombres longues ; ciel bleu clair, cumulus blancs rosés.
- **Rendu** : diorama, faible profondeur de champ (premier plan et fond légèrement flous), couleurs saturées et chaudes.

Conséquences pour le blockout : orientation monde **+Z = nord**, île ~60 × 40 m centrée en (0,0), caméra de référence en (−45, 18, −45) regardant (5, 4, 10).

---

## Décisions validées le 2026-12-01 (détail dans `DECISIONS.md`)
1. Unity **6000.6.11f1** ✔ · 2. Publication sur **`gh-pages`** ✔ · 3. **Assets libres de droits autorisés** (CC0 de préférence, listés dans `CREDITS.md`) · 4. Style **semi-réaliste, ambiance mystique japonaise** (pas de low-poly) · 5. Commandes mobiles ✔ · 6. Maillages par code / assets CC0, pas de ProBuilder, Cinemachine pour la cinématique ✔ · 7. DoF en menu/cinématique seulement ✔ · 8. `gh` installé par l'utilisateur à la demande.

## (Historique) Points à trancher avant la phase 1

1. **Version Unity** : 6000.6.11f1 (installée avec module Web, éprouvée sur le pilote) plutôt qu'une LTS sans module Web. → proposé : **6000.6.11f1**.
2. **Publication** : le prompt demande `Builds/WebGL/` + branche `gh-pages` ; CLAUDE.md demande un build dans `docs/` sur `main`. → proposé : **branche `gh-pages`** (le dépôt `main` ne grossit pas à chaque build ; c'est le prompt du projet, plus précis).
3. **Assets externes / audio** : CLAUDE.md interdit tout asset téléchargé ; le prompt autorise le CC0. → proposé : **tout généré par code**, y compris l'audio (synthèse procédurale : vent, clapotis, carillons, notes de koto/shakuhachi approchées, gong). `CREDITS.md` restera presque vide.
4. **Style visuel** : « semi-réaliste diorama » (prompt) vs « low-poly coloré » (CLAUDE.md, sans asset externe). → proposé : **low-poly stylisé haut de gamme** (géométrie procédurale, couleurs et lumière fidèles à la référence, post-process léger). Pas de photoréalisme possible sans textures externes.
5. **Mobile** : CLAUDE.md exige un jeu jouable sur mobile (commandes tactiles) ; le prompt parle clavier/souris/manette. → proposé : **ajouter un joystick tactile + glisser pour la caméra + bouton d'interaction** (phase 3), profil qualité WebGL léger.
6. **Packages** : ProBuilder et Cinemachine demandés ; CLAUDE.md privilégie les maillages par code. → proposé : maillages **par code** (générateurs reproductibles), Cinemachine seulement pour la cinématique de fin, ProBuilder non installé sauf besoin.
7. **Profondeur de champ** : coûteuse en WebGL/mobile. → proposé : DoF **Gaussian** activé uniquement sur la caméra de capture/menu et la cinématique, désactivé en jeu.
8. **`gh` CLI** : à installer pour Pages + release (`winget install GitHub.cli`, puis `! gh auth login` par vous). Sinon : activation de Pages à la main (Settings > Pages > branche `gh-pages`, dossier `/`) et release créée à la main.

---

## Phases

### Phase 1 — Setup ✅ (2026-12-01)
- [x] Projet Unity 6000.6.11f1, modèle Universal 3D (URP), sans Unity Cloud ni Version Control ; ouverture dans l'éditeur.
- [x] `unity pipeline install`, `unity status` = ready, auto-tick.
- [x] Packages : Input System (seul backend), TextMeshPro (via uGUI), Shader Graph, Cinemachine. Visible Meta Files + Force Text.
- [x] Arborescence `Assets/_Project/…` (section 6 du prompt), scènes vides `MainMenu`, `Island`, `Ending` dans les Build Settings.
- [x] `BuildScript.cs` (menu `Build > WebGL (GitHub Pages)`, `BuildScript.BuildWebGL()` → `Builds/WebGL/`), Gzip + Decompression Fallback, Data Caching.
- [x] Template WebGL `Assets/WebGLTemplates/KiriNoShima/` (fond sombre, barre de chargement, plein écran, contrôles, « Cliquez pour jouer »).
- [x] Git : `git init -b main`, `.gitignore`, `.gitattributes` (unityyamlmerge, LFS), `git lfs install`, `README.md`, `CHANGELOG.md`, `DECISIONS.md`, `CREDITS.md`, `NOTES.md`.
- [x] `tools/deploy-webgl.sh` + `tools/deploy-webgl.ps1` (build batch ou via l'éditeur ouvert, worktree `gh-pages` orphelin, `.nojekyll`, `.gitattributes` sans LFS, push de `gh-pages` seul).
- [x] `.github/workflows/deploy-webgl.yml` GameCI, `workflow_dispatch` seulement, non activé.
- [x] Premier commit + push `main` ; build « hello world » déployé ; Pages activé ; URL testée dans le navigateur.

### Phase 2 — Blockout de l'île ✅ (2026-12-01)
- [x] Générateur `AgentScripts/BuildIsland.cs` : terrain-maillage de l'île surélevée, cordon de rochers, eau plane.
- [x] Positions : maison, 3 pontons, torii, lanternes, 4 runes, 7 lotus, carillons, blocs de pierre.
- [x] Décor lointain en formes simples (falaises, montagne, collines).
- [x] Caméra de référence + capture comparée à `References/JapanIles.png`.

### Phase 3 — Joueur et interaction ✅ (2026-12-01)
- [x] `FirstPersonController` (Input System : ZQSD/WASD/flèches, souris, manette, tactile), collisions, limites eau.
- [x] `PlayerInteractor` (raycast centre écran, réticule, prompt contextuel), `IInteractable`, `Interactable`, `InspectableObject` (vue rapprochée rotative).
- [x] Pointer Lock au clic, Échap = pause.

### Phase 4 — Environnement et rendu ✅ (2026-12-01)
- [x] Eau (Shader Graph léger : couleur profondeur, ondulation, reflets via probe), nénuphars, lotus.
- [x] Végétation procédurale : feuillus, cerisiers, buissons, herbe en touffes.
- [x] Maison détaillée (pilotis, engawa, toit à deux niveaux, shōji, intérieur), lanternes, torii, pontons.
- [x] Arrière-plan : falaises boisées, montagne enneigée, collines. Ciel procédural, soleil doré bas à l'ouest.
- [x] Volume URP : Bloom, Color Adjustments, Vignette légère (DoF selon décision 7). Profil qualité « WebGL ».
- [x] 2–3 boucles capture → correction vs référence.

### Phase 5 — Brouillard et boucle de jeu ✅ (2026-12-01)
- [x] `FogController` (fog URP + anneau de plans à shader de brouillard animé), avance lente, recul par rune, révélation falaises → forêt → montagne.
- [x] Retour doux au dernier point sûr si le joueur entre dans le brouillard.
- [x] `GameManager`, `GameState`, `EventBus`, `RuneStone`, `DoorSeal`, `MainDoor`. Debug F1.

### Phase 6 — Énigmes des runes (testées une par une en Play mode) ✅ (2026-12-01)
- [x] `PuzzleConfig` (ScriptableObject) + option codes aléatoires cohérents ; `PuzzleBase`.
- [x] 4.1 Eau 水 (plaque + reflet, 7 lotus) → 3
- [x] 4.2 Feu 火 (5 lanternes, haïku sur makimono) → 7
- [x] 4.3 Vent 風 (3 fūrin, mélodie de 5 notes, pétales visibles) → 1
- [x] 4.4 Terre 土 (4 blocs pivotants, visée par le torii, estampe) → 9

### Phase 7 — Maison, énigme finale et fin ✅ (2026-12-01)
- [x] Intérieur (tatamis, byōbu lu de droite à gauche Terre → Eau → Vent → Feu, kamidana, tokonoma « L'histoire se lit de droite à gauche »).
- [x] `FinalAltarPuzzle` (4 roues, 9-3-1-7 ou codes aléatoires), clochette, gong.
- [x] `BoatSummoner`, barque lumineuse au ponton sud-est, cinématique Cinemachine, dissipation totale du brouillard.

### Phase 8 — Narration et UI ✅ (2026-12-02)
- [x] `DialogueManager` (sous-titres), dialogues de Sora en ScriptableObjects, `HintSystem` (3 niveaux, touche H, 4 min sans progrès).
- [x] HUD, carnet (Tab/J : fragments, indices, croquis), menus principal/pause/options, écran de fin + crédits, mode Défi (30 min).
- [x] Sauvegarde JSON dans `PlayerPrefs` à chaque rune ; localisation FR/EN simple.

### Phase 9 — Audio ✅ (2026-12-02)
- [x] `AudioManager`, ambiances (vent, clapotis, oiseaux), SFX d'interaction, musique — selon décision 3.

### Phase 10 — Polish et tests ✅ (2026-12-02)
- [x] Parcours complet de bout en bout (tests Play mode versionnés), aucune énigme bloquante, ordre libre des runes.
- [x] Performances : taille 33 Mo, plus gros fichier 9 Mo, qualité adaptative. *Reste : mesure des FPS sur un PC et un téléphone réels (à faire par l'utilisateur avec `?fps`).*

### Phase 11 — Publication ✅ (2026-12-02)
- [x] Build WebGL 1.0.0 déployé sur `gh-pages`, URL publique vérifiée (fichiers servis, version 1.0.0), tag `v1.0.0`, build Windows zippé (62 Mo) testé. Release GitHub publiée : https://github.com/Keewee-IA-Corp/escape-game-unity/releases/tag/v1.0.0

**Chaque phase** : Play mode, 0 erreur console, capture comparée à la référence, mise à jour de `PLAN.md` / `CHANGELOG.md` / `NOTES.md`, commit, et (après la phase 1) déploiement WebGL. Push uniquement après votre « OK ».
