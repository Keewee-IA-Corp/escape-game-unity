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
| 14 | 2026-12-01 | Repère du monde : +X = est, +Z = nord, eau à y = 0 ; île = ellipse bruitée 60 × 40 m centrée en (0,0) | Simple à raisonner ; le relief est une fonction `H(x,z)` réutilisée pour poser tous les objets. |
| 15 | 2026-12-01 | Caméra de référence en (−13, 15, −50) visant (1,5 ; 3,2 ; 5), FOV 55 ; montagne en (290, 0, 640), falaises au nord-nord-ouest, collines au nord-est | Positions calculées d'après la composition de `References/JapanIles.png` (angles relevés sur l'image). |
| 16 | 2026-12-01 | Le torii est orienté vers la montagne ; le point de visée est à 4 m devant lui | Énigme de la Terre : la silhouette se lit à travers le torii (vérifié par capture). |
| 17 | 2026-12-01 | Scène `Island` en tête du build jusqu'à la phase 8 (menu) | La page publiée montre la progression. |
| 18 | 2026-12-01 | Maillages générés (terrain, toits, montagne) enregistrés comme assets dans `Art/Models/Blockout/` | Un maillage créé par code doit être un asset pour être référencé par la scène. |
| 19 | 2026-12-01 | Actions d'entrée créées **par code** dans `GameInput` (pas de fichier .inputactions généré) | Simple, lisible, aucune étape de génération. Les liaisons clavier Input System sont des positions physiques : ZQSD et WASD partagent les mêmes liaisons. |
| 20 | 2026-12-01 | Interaction : **E / (A) / bouton tactile** ; le clic gauche sert à capturer la souris | Évite qu'un clic de reprise déclenche une interaction. |
| 21 | 2026-12-01 | HUD et commandes tactiles **construits par code** au démarrage | Pas de prefab d'UI à maintenir avant la phase 8 (menus). |
| 22 | 2026-12-01 | Limite de l'île = profondeur d'eau max. 0,45 m (rayon vers le bas) + **murets invisibles** le long des pontons | La limite seule coinçait le joueur au bord d'un ponton ; les murets laissent le CharacterController glisser. |
| 23 | 2026-12-01 | Le joueur est sur le calque « Ignore Raycast » | Les rayons (sol, interaction) ne le touchent pas, sans calque personnalisé. |
| 24 | 2026-12-01 | Pas de collision sur les feuillages ni sur le buisson rose | Ils bloquaient le rayon d'interaction (rouleau, carillons). Les troncs gardent la leur. |
| 25 | 2026-12-01 | Sources d'assets : **Poly Haven** et **ambientCG** (CC0), téléchargées par `AgentScripts/tools/ph_download.py` | CC0 sans attribution obligatoire ; on crédite quand même chaque auteur. |
| 26 | 2026-12-01 | **Terrain Unity** (couches PBR) au lieu d'un maillage + shader maison | Mélange de textures, LOD et collision fournis ; shaders URP éprouvés en WebGL. |
| 27 | 2026-12-01 | **Arbres procéduraux** (branches + cartes de feuillage) plutôt que les arbres CC0 disponibles | Les arbres Poly Haven pèsent 1,7 à 17 M de polygones ; les nôtres ~2 000 triangles. |
| 28 | 2026-12-01 | Shader d'eau écrit à la main (HLSL URP), reflets par **sonde de réflexion précalculée** | Pas de seconde caméra (réflexion planaire) : trop coûteux en WebGL. |
| 29 | 2026-12-01 | Soleil au sud-ouest, 14° de hauteur (devant-gauche de la vue de référence) ; HDRI tourné de 160° | Reproduit l'éclairage de la référence (faces éclairées visibles, ombres vers la droite). |
| 30 | 2026-12-01 | LOD extraits à la génération (LOD2 rochers, LOD3 rochers immergés, LOD2 buissons) + fusion par matériau | Budget WebGL : ~1 M triangles, ~330 appels de rendu. |
| 31 | 2026-12-01 | Ordre de génération : `BuildIsland` → `DressIsland` → `DressTrees` → `DressBackdrop` → `DressProps` → `BuildPlayer` (`AgentScripts/Rebuild.sh`) | Le blockout reste la source de vérité des positions et des collisions ; l'habillage ne fait que remplacer les visuels. |
| 32 | 2026-12-01 | Brouillard = mur elliptique (marge au-delà du rivage) + brouillard URP linéaire + activation du décor par palier | Le ciel n'est pas affecté par le brouillard URP : sans mur, la montagne serait visible. Le décor est réellement désactivé tant qu'il n'est pas révélé. |
| 33 | 2026-12-01 | Ordre de révélation fixe (falaises → forêt → montagne) selon le **nombre** de runes, pas leur élément | Les runes peuvent être résolues dans n'importe quel ordre. |
| 34 | 2026-12-01 | Avancée 1,2 m/min, de 22 m à 3,5 m de marge (≈ 15 min) ; +22 m par rune | Pression d'ambiance : le brouillard finit par toucher le bout des pontons, jamais le cœur de l'île. |
| 35 | 2026-12-01 | Police japonaise : asset TextMeshPro **statique** (56 caractères) de Noto Serif JP, en secours de LiberationSans | Le .otf de 6 Mo n'entre pas dans le build. Ajouter des caractères dans `AgentScripts/ImportFont.cs` puis relancer. |
| 36 | 2026-12-01 | Les énigmes appelleront `GameManager.SolveRune(élément)` ; tout le reste réagit aux événements | Aucune référence croisée entre énigmes, runes, porte, brouillard, dialogues et sauvegarde. |
| 37 | 2026-12-01 | Menu F1 aussi actif dans le build publié avec `?debug` dans l'adresse | Permet de tester la boucle de jeu en ligne avant les énigmes. À retirer (ou garder caché) en phase 10. |
| 38 | 2026-12-01 | Eau : la plaque est lue **depuis le ponton** (face au nord) ou en vue rapprochée et montre le motif inversé ; le « reflet » est une rangée lumineuse sur l'eau, visible seulement près du bout du ponton (face au sud) | Le vrai reflet d'une plaque horizontale ne s'inverse pas gauche-droite : on assume un reflet « magique », lisible et cohérent. |
| 39 | 2026-12-01 | Vent : son de clochette **synthétisé par code** (partiels inharmoniques), en attendant la phase audio | L'énigme a besoin de son dès maintenant ; le visuel (balancement, lueur, pétales) suffit à la résoudre sans. |
| 40 | 2026-12-01 | Terre : la bonne position des blocs est toujours « droit » ; seules les rotations de départ sont tirées au hasard | La silhouette de la montagne est fixe (c'est le paysage). |
| 41 | 2026-12-01 | Les codes de la partie sont stockés dans `GameState.codes` | Une partie sauvegardée garde ses codes (aléatoires ou non). |
| 42 | 2026-12-01 | Cinématique de fin en **caméra scriptée** (joueur assis dans la barque), sans Cinemachine | Une seule séquence, simple : moins de dépendances et de réglages qu'un rig Cinemachine. Le package reste installé. |
| 43 | 2026-12-01 | Roues du coffret lues de gauche à droite ; le code suit l'ordre du paravent lu de droite à gauche | Deux indices concordants (paravent + calligraphie) ; aucune devinette. |
| 44 | 2026-12-01 | Écran de fin minimal dans la scène Ending (temps, indices, crédits, Rejouer) | La version définitive (menu, localisation) arrive en phase 8. |
| 45 | 2026-12-01 | Gong et clochettes synthétisés par code (`SynthAudio`) | Pas de fichier audio à télécharger pour ces sons ; la phase 9 ajoutera les ambiances. |
| 46 | 2026-12-02 | Menu principal **dans la scène Island** (caméra en orbite), pas de scène séparée | L'île sert de décor au menu ; chaque choix recharge la scène dans le bon mode (`GameSession`), ce qui permet de charger une sauvegarde avant les `Start()`. |
| 47 | 2026-12-02 | Localisation maison : table texte tabulée + `Loc.T(clé)`, plutôt que le package Unity Localization | 2 langues, ~150 chaînes : un fichier éditable dans un tableur suffit, sans dépendance ni chargement asynchrone. |
| 48 | 2026-12-02 | Option « Taille des sous-titres » au lieu de « Sous-titres oui / non » | Sora n'a pas de voix : masquer ses sous-titres ferait perdre l'histoire. |
| 49 | 2026-12-02 | Le mode Défi n'est pas sauvegardé et ne touche pas à la partie en cours | Le défi se joue d'une traite ; il ne doit pas écraser une partie normale. |
| 50 | 2026-12-02 | Indice automatique limité au niveau 1, non compté dans l'écran de fin | L'aide spontanée oriente sans donner la solution ; seuls les indices demandés sont comptés. |
| 51 | 2026-12-02 | Voiles sombres de l'interface plus opaques (0,9 à 0,95) | Projet en espace colorimétrique linéaire : un voile sombre paraît beaucoup plus léger que son alpha. |
| 52 | 2026-12-02 | Musique et ambiances **synthétisées à l'exécution**, Kenney CC0 seulement pour les pas, le carnet, le tissu, le bois et la pierre | Poids quasi nul dans le build, ambiance qui suit le brouillard et les runes ; les enregistrements réels là où la synthèse sonne faux. |
| 53 | 2026-12-02 | Gamme « in » (miyako-bushi) puis « yo » une fois l'île libérée | Couleur japonaise immédiate ; le passage du mystérieux au lumineux raconte la libération de l'île. |
| 54 | 2026-12-02 | Pas d'AudioMixer ni de filtres audio Unity : volumes par catégorie gérés dans `AudioManager` | Mixer et filtres (passe-bas…) non pris en charge en WebGL. |
| 55 | 2026-12-02 | Un seul niveau de qualité en WebGL, ajusté à l'exécution par `PerformanceTuner` (copie de l'asset URP) | Unity ne distingue pas ordinateur et téléphone en WebGL ; une copie évite de modifier les fichiers du projet, et la baisse par paliers protège les machines modestes. |
| 56 | 2026-12-02 | Suppression de l'écran « Cliquez pour jouer » | Le menu principal du jeu demande déjà un clic, qui débloque aussi le son du navigateur. |
| 57 | 2026-12-02 | Menu de débogage retiré du build publié | Il permettait de sauter les énigmes ; il reste disponible dans l'éditeur et les builds de développement. |
