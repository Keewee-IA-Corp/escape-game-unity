# Notes de travail — Kiri no Shima

## Environnement
- Unity 6000.6.11f1 (module Web), URP 17.6, Unity CLI 1.1.0, `com.unity.pipeline` 1.0.1.
- Pilotage : `unity command … --caller plugin --skill unity-pipeline --project-path C:/Claude/Unity/escape-game-unity`.
- Git 2.56 + Git LFS 3.8 ; authentification GitHub par Git Credential Manager.

## Commandes utiles
```bash
unity status                                   # éditeur prêt ?
unity command console status                   # curseur + compteurs (ne jamais vider la console)
unity command console get --since <curseur> --level error
unity command script recompile ; unity command script recompile_status
unity command script run --file AgentScripts/Setup.cs --entry Setup.All
unity command editor.playmode start|stop
unity command job wait --condition '{"member":"UnityEngine.Time.frameCount","op":"changed"}' --timeout 15
unity command capture game_view --output-path Screenshots/<nom>.png
tools/deploy-webgl.sh [--skip-build] [--no-push]
```

## Phase 1 — Setup
- `unity projects create` refuse un dossier existant : projet créé dans le dossier temporaire, puis `Assets/`, `Packages/`, `ProjectSettings/`, `Library/`… déplacés ici ; registre Hub corrigé (`projects remove` / `projects add`).
- Le modèle URP ajoute `com.unity.collab-proxy` (Unity Version Control) : retiré. `com.unity.pipeline` et Cinemachine sont déjà inclus.
- `AgentScripts/Setup.cs` : arborescence, Force Text / Visible Meta Files, suppression du contenu d'exemple, réglages WebGL, 3 scènes + Build Settings.
- **Erreur connue (non bloquante)** : « Host type is not matching any asset type at Path Packages/com.unity.render-pipelines.core/…/TraceVirtualOffset.urtshader » à chaque rafraîchissement d'assets. Elle vient d'un fichier interne du package URP (shader de ray tracing unifié), pas de notre code ; un reimport forcé ne la supprime pas. Elle n'empêche ni la compilation ni le build. À surveiller ; ne pas modifier le package.
- 1re capture : brouillard exponentiel trop dense (0,012) → 0,0035 ; ciel trop jaune → teinte neutre.
- Polices : la police intégrée `LegacyRuntime.ttf` n'a pas les kanji. Il faudra une police CJK libre (Noto Serif JP, licence OFL) pour l'interface.
- **Premier build WebGL : île et maison invisibles dans le navigateur** (seuls le ciel et l'interface s'affichaient). Le log (`Logs/Editor.log`) montrait pour `Universal Render Pipeline/Lit`, passe `ForwardLit`, cible gles3 : « After scriptable stripping: 0 ». Cause réelle : `Mobile_RPAsset` (niveau « Mobile », seul utilisé par WebGL : « PC » exclut déjà WebGL dans le modèle) portait des données de **shader prefiltering périmées** venues du modèle (mode Forward+, etc.). URP ne les recalcule que pour la plateforme active : au 1er build, la plateforme active était encore Windows, donc seul `PC_RPAsset` a été rafraîchi. Au 2e build (WebGL déjà actif), `Mobile_RPAsset` a été recalculé : 16 variantes ForwardLit, rendu OK. (Une 1re hypothèse, exclure WebGL du niveau « PC », était fausse : c.était déjà le cas.) Correctif durable : `BuildScript.BuildWebGL()` bascule sur WebGL avant de construire.
  → Leçon : après chaque build WebGL, vérifier dans le log que `ForwardLit` garde des variantes, et toujours regarder le jeu dans le navigateur (le pilote `ile-unity` ne l'avait pas fait).
- Build WebGL : ~5 min la première fois (bascule de plateforme), **14 Mo** (wasm 10,2 Mo, data 3,6 Mo), 0 fichier > 95 Mo.
- `unity command script run --detach` est un **drapeau sans valeur** ; le délai de la commande se passe après `--` (`-- --timeout 3000`).
- GitHub Pages s'est activé **automatiquement** au premier push de la branche `gh-pages` (source = `gh-pages`, `/`). `gh` reste utile pour la release (phase 11).
- Police intégrée `LegacyRuntime.ttf` : « — » et « Î » s'affichent mal en WebGL → passer à TextMeshPro + police libre (Noto Serif JP / Noto Sans, OFL) en phase 8.
- Le build modifie lui-même `PC_RPAsset`, `UniversalRenderPipelineGlobalSettings`, `GraphicsSettings` (shader prefiltering) : normal, à commiter.

## Phase 2 — Blockout
- Générateur : `unity command script run --file AgentScripts/BuildIsland.cs --entry BuildIsland.All --timeout 300` (≈ 3 s, sans rechargement de domaine). Il ouvre `Island.unity`, supprime puis recrée `Island_Blockout`, `Backdrop`, `Markers`, et sauvegarde.
- **Capture toute cyan** juste après la génération : ce sont les shaders en compilation asynchrone. `AgentScripts/WaitShaders.cs` attend `ShaderUtil.anythingCompiling == false` avant de capturer.
- Vues à la 1re personne sans contrôleur : `AgentScripts/ProbeCams.cs` crée des caméras temporaires aux marqueurs (`capture game_view --source camera --camera <nom>`), puis `ProbeCams.Clear`.
- 3 itérations de composition : v1 (caméra au sud-ouest, île trop petite, falaises trop hautes) → v2 (caméra au sud-sud-ouest, arbres agrandis, relief plus haut) → v3 (passerelle sud-est tournée vers le spectateur, chemin qui monte vers la maison). Captures dans `docs/media/phases/`.
- Ajout des marches devant la porte après la vue à la 1re personne (engawa à 0,75 m du sol).

## Phase 3 — Joueur et interaction
- Génération : `BuildIsland.All` puis `BuildPlayer.All` (le second ajoute Systems, Player, Interactables). `BuildPlayer` réutilise la caméra principale : il doit **retirer les composants d'une exécution précédente**, sinon la caméra cumule plusieurs `PlayerInteractor` / `InspectionController` (bug vu : examen « orphelin » impossible à terminer).
- Tests d'entrées en Play mode : `InputSystem.settings.editorInputBehaviorInPlayMode = AllDeviceInputAlwaysGoesToGameView` (puis remis), `InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W))`, `QueueDeltaStateEvent(mouse.delta, …)`, et pour le tactile `InputSystem.AddDevice<Touchscreen>()` + `TouchState`.
- `Wait.Until` n'existe que dans `script eval` ; dans `script run`, utiliser `await Task.Delay(ms)`.
- Résultats des sondes : marche 3,9 m en 1,2 s ; course 5,6 m/s ; regard 0,08°/px ; limite de l'eau à −0,45 m ; porte « [E] Ouvrir » + message ; examen de la plaque à 0,60 m puis remise exacte ; pause timeScale 0 ; tactile : 4,5 m et +18° ; sortie du ponton ouest réussie sous 5 angles (70° à 110°) ; passerelle sud-est et plate-forme sud accessibles.
- Problèmes corrigés grâce aux sondes : appui sur E ignoré pendant l'arrivée de l'objet examiné ; rouleau trop haut (2,4 m → 1,85 m) ; joueur posé sur la couronne d'un cerisier (collisions de feuillage) ; joueur coincé au bord du ponton par un poteau puis par un rocher (murets invisibles, écart des rochers porté à 8°).
- Glyphe « ❚❚ » absent de LiberationSans : remplacé par du texte.
- `ProjectSettings.asset` change à chaque build (`preloadedAssets` : l'Input System y ajoute ses réglages pendant le build) : normal, on commite l'état d'après build.

## Phase 4 — Environnement et rendu
- Tout régénérer : `bash AgentScripts/Rebuild.sh <nom_capture>` (≈ 2 min, éclairage d'ambiance compris) ; la capture de référence est écrite dans `Screenshots/`.
- Soleil de l'HDRI : valeurs plafonnées à 3,0 (pas de disque solaire) ; zone lumineuse trouvée empiriquement : lacet ≈ 40° − rotation du ciel.
- **Erreur d'orientation des faces** : dans un maillage de révolution dont les anneaux montent, la face avant est `(a, c, b)`. J'avais « corrigé » à tort en `(a, b, c)` en copiant le cône du blockout, dont les anneaux descendent : le décor s'affichait de l'intérieur, avec un éclairage trompeur. Vérifier par le calcul plutôt que par l'image.
- `Shader.Find` renvoie null tant qu'un shader écrit sur le disque n'est pas importé : `AssetDatabase.Refresh()` en début de générateur.
- Piège Unity : `GetComponent<T>() ?? AddComponent<T>()` ne marche pas (objet « faux null »).
- Herbe `leafy_grass` (Poly Haven) couverte de feuilles mortes → jaune sous le soleil doré ; remplacée par `Grass004` (ambientCG).
- **Fichiers binaires** malgré Force Text : `LightingData.asset` et `*TerrainData.asset` → `binary` dans `.gitattributes` (vérifié : blobs identiques au fichier).
- Performances (éditeur, vue du joueur) : 3,8 M triangles / 1 928 appels → 1,1 M / 324 après LOD extraits et fusion. Les rochers (11 000 tris chacun) représentaient 80 % des triangles.
- Mesh LOD (Unity 6.2+) : `ModelImporter.generateMeshLods = true`, niveaux lus via `Mesh.GetLod(sous-maillage, niveau)` et `Mesh.AcquireReadOnlyMeshData`.
- **Terrain en WebGL** : avec 4 couches × (couleur + normale + masque), le shader `Terrain/Lit` dépasse les 16 unités de texture de WebGL (« GLSL link error … exceeds MAX_TEXTURE_IMAGE_UNITS(16) », visible seulement dans la console du navigateur). Correctif : couches sans masque (8 textures).
- **Mesure des FPS dans le navigateur impossible via l'extension Chrome** : l'onglet d'automatisation est limité à 1 image/s par Chrome (vérifié : `requestAnimationFrame` à 1,0/s même sur example.com). Mesurer à la main avec `?fps` dans l'adresse ou la touche F3.
- Taille du build WebGL : 74 Mo → 32 Mo (Crunch, normales/masques en 512, maillages compressés, sans écran de démarrage). Données 22 Mo, wasm 10,5 Mo.

## Phase 5 — Brouillard et boucle de jeu
- Chaîne complète : `bash AgentScripts/Rebuild.sh <capture>` = BuildIsland → DressIsland → DressTrees → DressBackdrop → DressProps → CompressMeshes → BuildPlayer → **BuildGameplay** → **BakeLighting**. La cuisson est en dernier pour que la sonde de réflexion voie la scène finale (sans le décor lointain, calque 8 « Backdrop »).
- Le brouillard n'existe qu'à l'exécution (le `FogController` place et met à l'échelle l'anneau) : vérifier en Play mode (`AgentScripts/LoopStates.cs` pour placer le joueur et éveiller les runes entre deux captures).
- Générateurs rejouables : `BuildGameplay` doit retirer ses propres ajouts sous les runes (« Kanji », « Glow », « Beam ») — sinon un ancien kanji 水 se superposait au nouveau (vu sur la rune du Feu).
- Le faisceau de 0,1 m était invisible en plein jour : 0,22 m et matériau additif en intensité HDR (3×) pour que le bloom le fasse rayonner.
- Dans `script eval`, ne pas nommer une fonction locale `Wait` (conflit avec l'outil `Wait.Until`).
- Résultats de `TestLoop` : palier 0 (marge 22 m, décor caché, 4 sceaux) → après 水 : palier 1, marge 44 m, falaises visibles, sceau de l'Eau brisé → après les 4 : palier 4, tout le décor visible, porte descellée puis ouverte → réinitialisation → brouillard forcé au minimum, joueur au bout du ponton : ramené au point sûr (1 événement).

## Phase 6 — Énigmes
- Générateur : `BuildPuzzles` (après `BuildGameplay`, avant `BakeLighting`) ; il crée `Assets/_Project/Data/PuzzleConfig.asset` une seule fois (les réglages faits à la main sont conservés).
- Tests : `TestPuzzles.cs` (en Play mode) — codes par défaut et codes aléatoires (`PlayerPrefs settings.randomCodes = 1`) ; les indices du monde suivent les codes (plaque, poème). `TestGust.cs` : la rafale joue bien la mélodie (0,2,1,2,0) ~5 s après l'arrivée.
- Bugs trouvés par les captures et les sondes :
  - les **murets invisibles** des pontons bloquaient le rayon d'interaction vers les lotus → calque « Ignore Raycast » (ils bloquent toujours le joueur) ;
  - la **plaque** montrait le motif à reproduire au lieu de son inverse : la vue rapprochée inverse déjà gauche et droite ;
  - l'**estampe** était à l'envers (orientation des UV de la face supérieure) ;
  - la **peinture du terrain** disparaissait au rechargement (avertissement « TerrainData was loaded without … alpha map textures ») : créer l'asset TerrainData avant `SetAlphamaps`, puis rattacher les textures de mélange comme sous-assets ;
  - la sonde se posait sur le toit de l'abri du ponton (rayon vers le bas lancé de trop haut).
- Fiabilité des sondes : un appui simulé de 2 images était parfois perdu (≈ 1 action sur 20) → 3 images. Toujours vérifier l'état après chaque action plutôt que conclure sur le résultat final.
- `WindChime.Rang` (événement statique) : utile pour les tests, et plus tard pour les sous-titres sonores et l'audio.

## Phase 7 — Maison, énigme finale, fin
- Générateur : `BuildHouse` (après `BuildPuzzles`) : collisions de la maison creuse, intérieur, paravent, tokonoma, autel, barque, et contenu de la scène `Ending`.
- Orientation vérifiée par le calcul avant la première capture : couvercle (+105° sur x pour s'ouvrir vers le haut), panneaux du paravent (x local positif = sud après une rotation de 90°). Le paravent est quand même apparu de dos à la 1re capture : la peinture était derrière le dos laqué (décalage z de mauvais signe).
- Bug réel trouvé par la sonde : `AltarWheel` changeait de chiffre à chaque image après la mi-course (condition basée sur le texte affiché) → drapeau « un seul cran par tour ».
- `Wait.Until` (outil des sondes) s'arrête à 10 s par défaut : écrire une attente bornée quand on attend la barque (≈ 17 s) ou la fin de la cinématique (≈ 30 s).
- Tests longs : le brouillard avance pendant une session de plusieurs minutes et finit par atteindre le bout de la passerelle sud-est (le joueur est alors ramené au point sûr, comportement voulu). `TestDocks` repousse donc le brouillard avant de tester l'accès. Les sondes vérifient l'état final (blocs droits, roues au bon chiffre) plutôt que de compter les appuis.

## Phase 8 — Narration et interface
- Générateur : `BuildNarrative` (après `BuildHouse` dans `Rebuild.sh`) : asset `DialogueData`, indices de `PuzzleConfig` en clés, objets `Systems/Narrative` et `Systems/Menus`, textes de la scène convertis en clés.
- Textes : `python -I AgentScripts/tools/make_localization.py` régénère `Data/Resources/Localization.txt`. **Unity ne reconnaît pas `.tsv` comme TextAsset** (Resources.Load renvoie null) : d'où l'extension `.txt`. Après renommage, supprimer le `.meta` (il gardait l'importeur par défaut).
- `Loc.T(x)` renvoie `x` tel quel si ce n'est pas une clé : on peut passer une clé ou un texte déjà composé (`Loc.F(clé, args)`). Les descriptions calculées (poème, plaque) passent par `SetDescription(Func<string>)` pour suivre la langue.
- Police japonaise statique : tout nouveau kanji (ici 帳) doit être ajouté à `ImportFont.Chars` puis `ImportFont.All`. ✎ et ✕ sont absents des polices → 帳 et ×.
- **Espace colorimétrique linéaire** : un voile sombre à 0,72 ne paraît opaque qu'à ~30 %. Le dégradé du menu semblait « ne pas s'afficher » (une RawImage teintée en rouge a même été testée) ; solution : alpha 0,95 dans la texture. Des bandes empilées marchaient mais coûtaient trop de remplissage sur mobile.
- Champs `[SerializeField]` : changer une valeur par défaut dans le code ne modifie pas la scène ; relancer le générateur (qui recrée les composants).
- Sondes : toutes appellent `MainMenu.DismissForTests()` en premier (sinon le joueur est bloqué par le menu). `AgentScripts/Phase8States.cs` : clic sur un bouton par son libellé, carnet, pause, langue, indice, temps de jeu, écran de fin (`script run --file AgentScripts/Phase8States.cs --entry Phase8States.Click --args '["Options"]'`).
- Sauvegarde : `GameManager.Awake` relit l'état en mode Continuer, avant tous les `Start()` ; `FogController` ne doit pas écraser le point sûr chargé ; `SaveManager.Start` replace le joueur.
- Les heredocs Bash contenant à la fois des apostrophes et des `\n` sont mal transmis par l'outil : écrire les scripts Python dans un fichier.

## Phase 9 — Audio
- Générateur : `BuildAudio` (après `BuildNarrative` dans `Rebuild.sh`) : import des sons Kenney (mono, Vorbis, décompressés au chargement), `Data/AudioLibrary.asset`, `Systems/Audio` dans Island, musique de fin dans Ending, `Footsteps` sur le joueur.
- Kenney : la page ne donne pas le lien du zip ; il vient de `https://kenney.nl/download-link/<hex("assets/<pack>")>` (lien signé, même chose que « Continue without donating »).
- WebGL : `AudioClip.Create` + `SetData` fonctionnent ; **pas** d'`OnAudioFilterRead`, pas d'AudioMixer, pas de filtres (passe-bas). D'où la synthèse en clips précalculés et des volumes gérés dans le code.
- Coût : une nappe calculée avec `Mathf.Sin` par échantillon prenait 250 ms ; oscillateurs par récurrence (rotation complexe) + 11 kHz → 31 ms. Les `Start` audio sont des coroutines (un clip par image).
- Contrôle sans écouter : `script run --file AgentScripts/AudioReport.cs --entry AudioReport.Synth` (durée, crête, RMS, raccord, WAV dans `Builds/AudioPreview/`). La pierre saturait (crête 1,87) → limitation automatique dans `SynthAudio.Store`.
- Pas : le sol de la maison est le même collider que l'engawa (`Floor_Engawa`) → zone « tatami » (Bounds) dans `Footsteps`.
- Sondes : `TestTouch` attend 2 s avant de toucher (des événements tactiles se perdaient dans les longues premières images du Play mode).

## Phase 10 — Finitions et tests
- `bash AgentScripts/RunAllTests.sh "Fire,Water,Earth,Wind;random"` : ~15 min. `TestFullRun` lit l'ordre dans `AgentScripts/fullrun.order` et doit être lancé juste après `editor.playmode start` (il part du menu principal).
- **WebGL n'a qu'un niveau de qualité, « Mobile »** (le niveau « PC » exclut WebGL) : `Application.isMobilePlatform` décide des réglages, appliqués à une copie de l'asset URP (`QualitySettings.renderPipeline = Instantiate(...)`), donc rien n'est modifié dans le projet, même dans l'éditeur.
- Statistiques (éditeur, `AgentScripts/PerfStats.cs`) : 1,0 à 1,1 M triangles, 300 à 600 appels de dessin (≈ 60 SetPass), 2,6 ms par image sur le PC de développement. Les FPS réels du navigateur ne se mesurent pas par l'automatisation Chrome (onglet bridé à 1 image/s).
- Les heredocs Bash transforment `\\n` en vrai retour à la ligne quand le texte contient aussi des apostrophes : deux fichiers C# cassés ainsi (TestFullRun, HUD). Écrire les scripts dans des fichiers, ou vérifier la compilation juste après.
- `PerformanceTuner` : dans le navigateur, un onglet caché ou un changement de fenêtre produit une image de plusieurs secondes qui faisait baisser la qualité sans raison. La mesure est désormais invalidée (focus perdu, pause, image > 0,25 s) et deux fenêtres lentes consécutives sont nécessaires. Sonde : `TestPerfTuner.cs` (cible forcée à 1000 FPS, 7 s) → palier 6/7, échelle 0,60, ombres 20 m.

## Phase 11 — Publication
- Version : `PlayerSettings.bundleVersion = "1.0.0"` (par `script eval`, l'éditeur étant ouvert). Le script de déploiement lit cette version pour le message du commit `gh-pages`.
- **Build Windows : écran noir** au premier essai. Log du joueur (`-logFile`) : « Couldn't find the required resources for the ScreenSpaceAmbientOcclusion render feature », puis des milliers d'exceptions « Blitter is already initialized ». Même cause que l'écran vide du WebGL en phase 1 : le *shader prefiltering* de `PC_RPAsset` (seul niveau de qualité utilisé par Windows, avec SSAO) n'est recalculé que pour la plateforme active. Correctif : `BuildWindows()` bascule sur Windows avant le build, puis revient sur WebGL.
- Build Windows dans l'éditeur ouvert : `unity command script run --detach --file AgentScripts/RunWindowsBuild.cs --entry RunWindowsBuild.Go -- --timeout 3000`, puis `unity job wait <id> --timeout 0`. Attendre la fin de la compilation avant (sinon « Error building Player because scripts are compiling »).
- Contrôle visuel d'un exécutable : lancer en fenêtre (`-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile …`), capture de l'écran par `System.Drawing` après 30 s, puis lecture du log.
- Zip de release : contenu de `Builds/Windows` sans le dossier `*_BackUpThisFolder_ButDontShipItWithYourGame` → `Builds/KiriNoShima-v1.0.0-Windows.zip` (62 Mo).
- Les builds modifient `preloadedAssets` (ProjectSettings) et l'atlas de `LiberationSans SDF - Fallback` : remettre ces deux fichiers avec `git checkout`.
- `gh` installé par `winget install GitHub.cli` (`C:\Program Files\GitHub CLI\gh.exe`) ; connexion faite par l'utilisateur (`gh auth login`) ; release créée par `gh release create v1.0.0 <zip> --notes-file … --verify-tag`.
- Test de l'URL publique : extension Chrome non connectée ce jour-là ; vérification par `curl` (index et 4 fichiers du build en 200, tailles identiques au build local, `productVersion: "1.0.0"`).
- Le tag `v1.0.0` pointe sur le commit du code (6a637fd) ; la documentation de la phase 11 est dans le commit suivant.

## Phase 12 — Végétation Holotna (Asset Store)
- Asset : **Mountain - Stylized Fantasy Environment** (Holotna, licence standard de l'Asset Store), importé par l'utilisateur. Règle du `CLAUDE.md` commun modifiée : assets téléchargés autorisés s'ils sont libres de droits, **avec accord de l'utilisateur avant chaque téléchargement**.
- Nettoyage : `AgentScripts/ImportHolotna.cs` supprime la scène de démo (151 Mo de lightmaps), HDRP, les terrains d'exemple, le ciel et les textures « Colored » (489 Mo → 28 Mo), règle les textures (1024 px, normales/spéculaires 512, Crunch) et les FBX (compression, Mesh LOD). `com.unity.postprocessing` (ajouté par l'import, pipeline intégré) retiré du manifest ; `com.unity.shadergraph` gardé.
- **Piège : le package est livré pour le pipeline intégré** ; les versions URP sont dans `_URP/URP.unitypackage` (supprimé trop tôt → végétation magenta). Récupéré dans le cache local (`%APPDATA%/Unity/Asset Store-5.x/Holotna/…`, extraction avec `tar --force-local`). Les GUID du sous-package URP diffèrent : on a copié le contenu des 4 `.shadergraph` et des 15 `.mat` URP en gardant les `.meta` du projet (GUID des shaders remplacés dans les matériaux). À refaire si le package est réimporté.
- Outils partagés : `Assets/_Project/Editor/HolotnaVegetation.cs` (copies des matériaux dans `Art/Generated/Holotna`, instanciation des prefabs sans collisions, sondes de lumière, LOD raccourcis, réglages de couleur).
- `DressTrees` : `Tree01` (conifère) aux emplacements du blockout, tous verts. Repères roses conservés (choix de l'utilisateur) car le jeu y renvoie : **Sakura_West** (vers « sous la pluie de fleurs roses » → lanterne), **Sakura_Scroll** (makimono, branche ajoutée pour le porter) et le buisson des carillons. Un `Tree01` rose ressemblait à un « pin rose » : le cerisier est fait du tronc seul de `Tree01` (sous-maillage 1, `Sakura_Trunk.asset`) et d'une couronne de 6 `Bush01` roses. Buissons de bordure en massifs de 2 à 4 (sans ombre portée).
- `DressIsland.Vegetation` : 18 petits buissons, 170 touffes d'herbe, 26 taches de fleurs (sans ombre). `M_Leaves` (cartes du décor lointain) toujours produit par `DressTrees`.
- **Piège : ne jamais fusionner la végétation Holotna.** Le vent du shader dépend de la position dans l'espace de l'objet ; `DressProps.Combine` fusionnait `Dressing/Vegetation` (et les buissons) → tous les niveaux de LOD empilés et flexion proportionnelle à l'altitude (herbe étirée sur plusieurs mètres). Les deux fusions sont retirées ; les valeurs de vent du package sont gardées.
- Performances (éditeur, `PerfStats`) : ≈ 0,9 à 1,0 M triangles (avant : 1,0 à 1,1 M), mais **700 à 850 appels de dessin** (avant : 300 à 600) car ≈ 400 objets de végétation non fusionnés ; 2,8 ms par image. À surveiller sur mobile (le `PerformanceTuner` réduit déjà ombres et résolution).
- Tests : `RunAllTests.sh` complet OK (énigmes, parcours, fin), console sans avertissement. Crédits (`CREDITS.md`, écran de fin) mis à jour ; les Poly Haven `shrub_02`, `fern_02`, `sakura_bark`, `japanese_zelkova_bark` ne sont plus utilisés (fichiers conservés).

### Phase 12 b — Chemin, rochers et prairie Holotna
- **Pierres du chemin infranchissables** : cylindres primitifs aplatis (0,05) dont la `CapsuleCollider` devient une sphère de ~0,4 m de rayon (une capsule ne peut pas être plus basse que son diamètre). Remplacée par une `BoxCollider` plate (8 cm au-dessus du sol), gardée pour le bruit de pas « pierre » (`Footsteps` lit le nom). Nouvelle sonde `AgentScripts/TestPath.cs` (dans `RunAllTests.sh`) : le joueur suit les 22 pierres, pire segment ≈ 1 s, aucun blocage.
- Rochers : l'anneau du rivage utilise `Rock01`/`Rock02` (matériaux `Rock01A/B/C` copiés) à 0,95 × la sphère du blockout (les modèles Holotna sont plus pleins que les Poly Haven) ; 24 rochers semés (1 à 2,3 m, collision convexe au-delà de ~1,5 m) et 30 taches de `Pebbles01` (la moitié le long du chemin).
- **Couloirs sans rocher** autour des pontons et sur la montée ponton ouest → île : deux rochers semés y bloquaient `TestRamp` (arrêt à x = −23 au lieu de −18).
- Terrain : couches `Ground01` (herbe, couleur poussée ×1,45), `Ground03` (sous-bois), `Ground02` (roche) du package ; sable Poly Haven inchangé (fond du lac).
- **Piège : créer les `TerrainLayer` AVANT le `TerrainData`.** Un `AssetDatabase.CreateAsset` fait après la création du `TerrainData` le rechargeait depuis le disque (état vide : 256 × 1 × 256, terrain plat sous l'eau, 0 végétation placée).
- Herbe et lupins (référence `References/herbes.png`) : **détails de terrain instanciés** (`GrassDetails` dans `DressIsland`) — prefabs `Art/Generated/Holotna/Details/D_*.prefab` (maillage LOD0 + matériau Holotna, sans ombre), mode « nombre d'instances », résolution 128 (case ≈ 0,8 × 0,6 m) : 1 à 3 touffes par case selon la couche d'herbe et un bruit, lupins bleus/violets en grandes taches (bruit lent) + quelques isolés. ≈ 6 500 instances, distance 60 m. Le vent du shader fonctionne par instance (espace objet de chaque instance).
- `PerformanceTuner` : sur mobile, herbe à 60 % de densité et 40 m ; dernier palier de dégradation = densité −0,2 (min 0,35).
- Performances (éditeur) : 0,4 à 0,65 M triangles (les rochers Holotna sont bien plus légers que les Poly Haven), 720 à 870 appels de dessin, ≈ 90 SetPass.
- Supprimés du projet (plus utilisés) : Poly Haven `rock_moss_set_01/02`, `forest_ground_04`, ambientCG `Grass004` (dossier ambientCG retiré), couches `TL_Grass004`, `TL_forest_ground_04`, `TL_mossy_rock`. Puis `shrub_02`, `fern_02`, `sakura_bark`, `japanese_zelkova_bark` (entrée `M_Bark` retirée de `DressIsland.Materials`, liste `Foliage` vidée dans `ImportAssets`).

### Publication v1.1.0 (végétation Holotna)
- `PlayerSettings.bundleVersion = "1.1.0"`, build par `tools/deploy-webgl.sh --no-push` (contrôle du log avant publication), puis `--skip-build` pour pousser `gh-pages`, et push de `main`.
- Build : 30 Mo (data 19,7 Mo, wasm 10,9 Mo), contre 32 Mo en v1.0.0. Log : variantes WebGL conservées pour Lit (256), Terrain/Lit (128), Shader Graphs Vegetation (96 / 64) et DetailWorldSpace (64, rochers Holotna).
- Vérification par `curl` : `productVersion: "1.1.0"`, 4 fichiers du build en 200 avec les tailles du build local. Pas de test manuel dans un navigateur mobile (FPS à vérifier à la main avec `?fps` ou F3).
- `References/` (images de référence fournies par l'utilisateur) : non versionné, à la demande de l'utilisateur.

## Phase 13 — Brouillard massif (banc de nuages) et recul animé
- **Banc de nuages** (`FogWall.shader` réécrit) : formes nuageuses par seuil doux (`_Density`, `_Softness`) sur 3 octaves du bruit tuilable, sommet bosselé, relief simulé (bosses claires `_TopColor`, creux gris `_Color`). 3 échantillons de texture, toujours compatible WebGL 2.
- **Épaisseur** : 3 anneaux concentriques `Fog/FogWall_0..2` (recul 0 / 9 / 20 m, hauteur 32 / 48 / 75 m, densité 0,42 / 0,6 / 0,9 : avant effiloché, arrière plein) + `Fog/FogSkirt`, nappe posée sur l'eau (anneau plat 0,64 → 1,5 × l'ellipse) qui masque la ligne d'horizon au pied du banc.
- **Plus de décor visible au-delà** : opacité 1 pour les paliers 0 à 3 (`wallOpacityByStage`), le paysage lointain est activé derrière le banc et n'apparaît qu'à la dissipation finale. Hauteur des anneaux proportionnelle à leur distance : en reculant, le banc garde sa hauteur apparente (vérifié au palier 3, marge 88 m : montagne invisible).
- **Recul animé à l'éveil d'une rune** : `FogController` sépare `Margin` (logique) et `VisualMargin` (affichée) ; le mur rejoint la nouvelle marge en 5 s (smoothstep) en se brassant 6 × plus vite au milieu de l'animation. Le brassage est une **phase accumulée** (`_Phase`) et non un multiplicateur de `_Time` (qui ferait sauter le bruit). `NormalizedDistance` suit la marge affichée.
- **Piège — ordre de dessin** : en transparent, Unity trie par `sortingOrder` **avant** la file de rendu. Des `sortingOrder` négatifs faisaient dessiner les anneaux arrière avant l'eau (file 2990), qui les recouvrait (bande d'eau à l'horizon). Solution : `sortingOrder` 0 partout, files de rendu par instance de matériau : eau 2990 → arrière 2991 → milieu 2992 → nappe 2993 → avant 2994 → lueurs et textes 3000.
- Captures Play mode : script de vue (`Teleport` + `capture game_view --output-path`) : `Screenshots/fogD_*.png` (palier 0), `fogE_r1/r2.png` (recul), `fogF_*.png` (palier 3).
- Tests : toutes les sondes passent. `TestFullRun` a échoué une fois (calligraphie non examinée → coffret non ouvert, éditeur lent : 140 s), puis a réussi seul (97 s) : sonde sensible au temps réel, comme `TestPlayer`.
- Coût : 4 couches transparentes larges (3 anneaux + nappe), 3 lectures de texture + profondeur chacune. À surveiller sur mobile (surdessin) ; levier si besoin : supprimer l'anneau du milieu sur mobile.

## Phase 14 — Coin de la montagne (tunnel) et rotation tactile
- **Rotation au doigt (mobile) cassée** : la sonde `TestTouch` affichait déjà `yaw 90,0->90,0` sans le signaler. `touch.delta` restait nul (positions bien suivies, delta toujours 0) : le regard est maintenant calculé à partir des positions successives du doigt (`lookLast`), et `TouchControls` s'exécute avant le joueur (`[DefaultExecutionOrder(-95)]`, après `GameInput` -100). `TestTouch` signale désormais « ÉCHEC » si la caméra ne tourne pas (+18° attendus).
- **Coin de la montagne** (`DressIsland.Corner`, avant `Vegetation`) : l'épreuve de la Terre (torii, estampe, rune, blocs, inchangés au nord-est) est fermée par une crête de rochers Holotna `Rock01` : crête nord de (12,2 ; 12,4) jusque dans l'eau en (10,4 ; 24,5), crête sud-est de (12,4 ; 4,6) jusque dans l'eau en (34,5 ; 2,4), au large des blocs (z ≥ 4,7) et du buisson des carillons (z ≈ -3,6).
- **Tunnel** (`Dressing/Corner/Tunnel_Center`, (12,3 ; 8,5), axe ouest → est, côté maison) : 5 m de long, 3 m de large, 3,6 m de haut. Parois : 2 × 2 `Rock01` ; toit : dalle `Rock02` + 2 rochers de couronnement ; 6 buissons `Bush01` roses (« cerisiers » de la référence `References/tunnelView.png`) et des galets aux deux entrées.
- **Collisions** : boîtes invisibles `RockWall` / `TunnelRoof` (9 m de haut, posées 2 m sous le sol) le long des segments, plutôt que les maillages des rochers : passage net, aucun interstice. Les extrémités de la crête vont jusqu'à d ≈ 1,13 (eau profonde : la limite d'eau du joueur, -0,45 m, empêche le contournement).
- Blocages de végétation : `cornerBlockers` (rochers + sol du tunnel) ajoutés aux zones libres de `Vegetation` (herbe, rochers semés) ; `DressTrees.BorderBushes` évite aussi l'axe du tunnel.
- **Sonde `TestTunnel`** (ajoutée à `RunAllTests.sh`) : traversée aller-retour, crête infranchissable (sud, ouest au nord et au sud du tunnel), pas de contournement par l'eau (est, nord), trajets à pied du tunnel au point de visée du torii et jusqu'à la rune de la Terre. Piège : un point de départ placé dans une boîte de collision éjecte le joueur à travers (faux échec).
- Textes : `hint.Earth.1` mentionne le tunnel ; `hint.Earth.2` ne parle plus de la montagne « vue à travers le torii » (cachée par le banc de nuages depuis la phase 13).
- Captures : `Screenshots/corner_v1.png` (vue d'ensemble), `tun1_1.png` (dans le tunnel, torii au bout), `tun1_2.png` (sortie vers la maison), `tun1_3.png` (intérieur du coin).
- Tests (phase 14) : `TestTunnel`, `TestTouch` (+18°) et les autres sondes passent. `TestEnding` et `TestFullRun` ont échoué dans la suite complète sur des appuis de touche perdus (porte, fin), à des endroits différents d'une fois à l'autre, puis ont réussi relancés seuls (FullRun : 1 échec de plus, puis réussite complète en 97 s). Sondes sensibles au temps réel quand l'éditeur est chargé : à fiabiliser (attendre l'état plutôt qu'un délai fixe).

### Correctif v1.2.1 — matériaux émissifs
- **Bug trouvé en contrôlant le build v1.2.0** : `M_LanternLit` avait perdu `_EMISSION` pendant la session et les variantes « émission » de Lit avaient disparu du build (192 au lieu de 256) : les lanternes allumées ne brillaient plus. En vérifiant, les autres matériaux émissifs (fūrin, andon, dorure, barque, segments de la Terre, shōji) n'avaient déjà plus le mot-clé dans le dépôt.
- **Cause** : la revalidation URP des matériaux (à l'import) recalcule `_EMISSION` à partir de `globalIlluminationFlags` et de la couleur d'émission. Avec `MaterialGlobalIlluminationFlags.None` ou une émission noire, le mot-clé est retiré (vérifié : réimport + `LitGUI.SetMaterialKeywords`).
- **Solution** (`BuildPuzzles`, `BuildHouse`, `DressProps`) : `RealtimeEmissive` (sans effet : pas de GI temps réel) et une émission minimale (0,002) pour les lueurs pilotées par script (`MaterialPropertyBlock`). Les 14 matériaux gardent `_EMISSION` après réimport.

## Phase 15 — Kuma, l'ours qui dort devant la maison
- Asset : **FREE Stylized Bear - RPG Forest Animal** (Blink, licence standard de l'Asset Store), importé par l'utilisateur. Import brut commité comme point de restauration (`a09c9c9`).
- Nettoyage (`AgentScripts/ImportBear.cs`) : démo, icônes et animations inutiles supprimées (35 Mo → 17 Mo) ; textures 1024/512 + Crunch ; FBX compressés. Fichiers d'origine intacts : matériau URP copié (`Art/Generated/Bear/M_Bear.mat`) et contrôleur d'animation propre `AC_Bear.controller` (Sleep, Sit, Idle, Walk, Buff, pilotés par CrossFade).
- Scène : `AgentScripts/BuildBear.cs` (dans `Rebuild.sh`, après BuildNarrative) place l'ours (échelle 0,9) sur la pelouse ouest devant la maison (-3,6 ; -2,2), capsule de collision, ronflement 3D, 4 points de promenade autour de la lanterne moussue. `DressIsland` garde ce circuit libre de rochers/buissons et l'herbe rase à l'endroit où il dort.
- Règles (`World/BearController.cs`) :
  - l'ours compte le **temps de jeu actif** (pas en pause, menu, inspection, prologue, ni joueur bloqué) ; réveil toutes les 120 s ;
  - 1er réveil : avertissement (3 répliques de « Kuma, l'ours ») puis il se rendort ;
  - ensuite : il grogne (animation Buff) et **éteint la dernière rune activée** ; une rune allumée depuis moins de 60 s est épargnée (il attend) ;
  - sans rune active : petit tour autour de la lanterne puis retour à sa place ; il s'arrête si le joueur lui barre la route ;
  - une fois la porte de la maison ouverte, il dort pour de bon.
- État séparé : `GameState.solved` = rune **active**, `codeFound` = énigme résolue (chiffre gardé dans le carnet), `awakeOrder`/`awakeTime`, `bearTimer`, `bearWarned` (sauvegardés ; les anciennes sauvegardes sont migrées dans `GameManager.Awake`).
- `GameManager.ExtinguishLastRune()` (événement `RuneResetEvent` avec `ByBear`) et `RekindleRune(e)` (`RuneSolvedEvent` avec `Rekindled`). Une rune éteinte : sceaux et porte refermés, brouillard qui **avance** (animation inverse du recul, −½ poussée), message + indice « rallume la pierre » ; à la pierre, **[E] Rallumer la rune** (pas besoin de refaire l'énigme ; demi-poussée du brouillard, pas de redite de Sora avant la 4e rune).
- Sons procéduraux : `SynthAudio.Snore()` (boucle 4 s) et `Growl()`.
- Débogage (F1) : état de l'ours, minuterie et bouton « Réveiller l'ours ».
- Sonde `AgentScripts/TestBear.cs` (dans `RunAllTests.sh`) : réveil naturel + avertissement, extinction de la dernière rune (code et énigme gardés, brouillard), rallumage avec E, délai de grâce, petit tour et retour, sauvegarde, sommeil définitif après la porte.
- Les autres sondes **figent l'ours** (`MainMenu.DismissForTests` → `BearController.FrozenForTests`) pour qu'il n'éteigne pas leurs runes ; TestBear le réactive.

## Phase 16 — Correctifs graphiques, lumières du Vent, orbes de la porte, musique du menu
- **Tunnel** : le toit était une dalle Rock02, dont la base est ouverte (64 bords ouverts) : en passant dessous on voyait l'intérieur du rocher. Remplacé par deux Rock01 (maillage fermé) aplatis et imbriqués, dont le point le plus bas est calé sur la hauteur du tunnel (`DressIsland.Corner`).
- **Énigme du Vent** : les carillons fūrin et leur perche de bambou sont remplacés par trois **lumières flottantes** colorées (référence `References/colorsOrbs.png`) : cœur émissif, halo additif tourné vers la caméra, traînée d'étincelles qui monte, gerbe quand la lumière chante. Mécanique inchangée (classe `WindChime` gardée : mélodie jouée par la rafale, à reproduire avec E). Textes mis à jour (« Toucher la lumière », indices, carnet). Anciens matériaux `M_Furin_*` et `M_Bamboo` supprimés.
- **Barque de fin** : la « lumière trop forte » était une boule de bloom causée par des normales **nulles/NaN** sur la coque : les faces avant et arrière partageaient les mêmes sommets, leurs normales s'annulaient. Coque reconstruite avec des sommets distincts par face (+ garde-fou) ; lampe un peu adoucie (1,6, portée 7 m), lanterne toujours allumée.
- **Orbes de la porte** : tablette au-dessus de la porte avec quatre orbes (Terre, Eau, Vent, Feu, même ordre que les sceaux et que le code final) ; un orbe brille de la couleur de sa rune quand elle est active, s'éteint si l'ours l'éteint (`World/RuneOrb.cs`, construit par `BuildGameplay.Orbs`).
- **Musique du menu** : thème **composé par code** (`Audio/MenuTheme.cs`, partition fixe A–A'–B–A'' en gamme « in » sur ré : nappe, koto, basse, clochettes), joué en boucle par `MainMenu` (catégorie Musique, fondu à la sortie) ; la musique générative du jeu se tait tant que le menu est affiché. `MainMenu.menuMusic` peut recevoir un morceau fourni : il remplace alors le thème. Sur le web, le navigateur n'autorise le son qu'après le premier clic ou la première touche.
  - Morceau envisagé puis retiré : « Journey » de Tenno (Spotify/YouTube), protégé par le droit d'auteur, aucune licence libre trouvée. L'utilisateur a demandé l'autorisation à l'artiste ; en cas d'accord écrit, l'ajouter dans `Audio/Music`, l'assigner à `menuMusic` (BuildNarrative) et noter l'autorisation et la mention demandée dans CREDITS.md. Le fichier n'a jamais été poussé.
- **Sommet du brouillard** : vu d'en dessous, le haut de l'anneau le plus haut dessinait un arc net (« mur arrondi blanc ») : avec la densité élevée des anneaux arrière, le seuil des nuages laissait un voile même à densité nulle, et la géométrie s'arrêtait net. `FogWall.shader` : au-dessus d'une limite irrégulière (bruit des masses, volutes et détail), les nuages se dissolvent en lambeaux translucides, opacité nulle avant le bord. Décor lointain toujours caché (vérifié aux paliers 0, 2 et 3).


## Phase 17 — Musique du menu (Freescape), étang du Vent, tunnel allongé et coin isolé
- **Musique du menu** : « Enchantment of Strings » du pack *Freescape // Free Music Pack* (Daniel Carl, Unity Asset Store, licence standard de l'Asset Store ; [page du pack](https://assetstore.unity.com/packages/audio/music/freescape-free-music-pack-288097)). Le pack ne contient pas de fichier de licence : c'est la licence standard de l'Asset Store qui s'applique (usage dans un jeu autorisé, pas de redistribution du fichier seul). Les trois autres morceaux ont été supprimés ; import réglé pour le WebGL (`AgentScripts/ImportMenuMusic.cs` : Vorbis qualité 0,45, 32 kHz, compressé en mémoire). Assigné à `MainMenu.menuMusic` par BuildNarrative ; si le fichier manque, le thème composé `MenuTheme` reprend.
- **Étang du Vent** sous les lumières flottantes : cuvette creusée dans le relief (`BuildIsland.H`, constantes `PondC`, `PondRx/Rz`, `PondDepth`, repère `Island_Blockout/GardenPond`), eau (copie `M_PondWater` du matériau du lac), bordure de petites pierres Holotna, tas de rochers au nord d'où sort une **petite cascade** (shader `KiriNoShima/Waterfall` : filets qui défilent, écume ; particules d'éclaboussures ; bruit d'eau `SynthAudio.StreamLoop` joué par `World/Waterfall.cs`), nénuphars et deux boutons de lotus. Fond de l'étang peint en sable ; ni herbe ni buisson dans l'eau.
- Les lumières se touchent depuis la berge ouest (portée 3,5 m) : les sondes TestPuzzles/TestFullRun se placent à 2,8 m de la lumière, côté opposé au buisson.
- **Tunnel** allongé de 5 à 8 m (centre déplacé en x = 14,8), quatre rochers par paroi, trois rochers de toit imbriqués, rochers d'angle aux deux bouches, **touffes d'herbe en guise de mousse** sur le dessus des rochers du tunnel (`DressIsland.MossTufts` : rayons sur le maillage de chaque rocher, touffes de 2 à 4 brins, matériaux `M_H_MossA/B/C` plus sombres).
- **Épreuve de la Terre décalée de 4 m vers l'est** (`BuildIsland.EarthShift` : torii, estampe, rune, blocs, point de visée).
- **Coin isolé** : crête sud-est plus haute et plus serrée (rochers 0,66–0,84, un tous les 2,4 m) entre l'étang du Vent et l'épreuve de la Terre ; on ne la voit qu'en passant par le tunnel. TestTunnel adapté (traversée de 13 m, points de départ hors des nouvelles parois).

## Phase 18 — Kitsune, le renard qui se promène
- Asset : **Toon Fox** (Pxltiger, Unity Asset Store, licence standard de l'Asset Store ; [page du pack](https://assetstore.unity.com/packages/3d/characters/animals/toon-fox-183005)), importé par l'utilisateur dans `Assets/Fox`. Le pack ne contient pas de fichier de licence : source et auteur confirmés par l'utilisateur. Import brut commité comme point de restauration (`a474ccd`).
- Nettoyage (`AgentScripts/ImportFox.cs`) : scène de démo, prefab et contrôleur d'origine, 26 animations inutiles supprimés (29 Mo → 13 Mo) ; textures 2048 → 1024 (couleur) / 512 (normale, AO) + Crunch ; FBX compressés. Fichiers d'origine intacts : matériau URP copié (`Art/Generated/Fox/M_Fox.mat`, l'original est en Standard) et contrôleur `AC_Fox.controller` (Idle, Walk, Run, Sit, SitIdle, SitBreak, StandUp ; clips « InPlace », c'est le script qui déplace le renard).
- Scène : `AgentScripts/BuildFox.cs` (dans `Rebuild.sh`, après BuildBear) : modèle à l'échelle 0,47 (1,4 m du museau au bout de la queue, 0,84 m aux oreilles), vitesses accordées aux clips (marche 0,52 m/s, course 1,67 m/s : `averageSpeed` des clips avec déplacement × échelle), départ sur la prairie ouest (-12 ; -1), choisi hors des lupins. **Aucune collision** : il ne gêne ni le joueur, ni l'interacteur, ni les sondes.
- Comportement (`World/FoxController.cs`), sans rôle dans l'intrigue :
  - boucle au hasard : promenade de 4 à 12 m (55 %, dont 15 % au trot), arrêt debout en regardant autour (25 %), pause assise de 5 à 12 s avec des « grattages » (20 %) ;
  - curieux : il suit des yeux le joueur à moins de 9 m ; farouche : à moins de 3,2 m il s'enfuit en courant (×1,5) à 6–11 m, se retourne pour regarder, puis reprend sa vie ;
  - chaque trajet est vérifié avant le départ, tous les 0,25 m : dans l'ellipse de l'île (26,5 × 17 m), sol à plus de 0,25 m (au sec), pente ≤ 32°, hors maison et étang (zones interdites), **hors des lupins** et aucun objet solide (`CapsuleCast` à hauteur du corps). Il avance sur cette ligne droite, suit la hauteur et la pente du terrain, et renonce si quelque chose la barre (ours, joueur) ou s'il ne progresse plus pendant 2 s.
- **Piège : les lupins (détails du terrain, ~1 m) cachaient entièrement le renard** (capture `Screenshots/fox_close1.png`). Le renard lit les couches de détails dont le prefab contient « Lupin » au démarrage et les évite ; s'il s'y retrouve (téléportation), il en sort d'abord. Modèle aussi agrandi de 1,15 à 1,4 m.
- **Bug trouvé par la sonde** : le contrôle « quelque chose barre la route » était lancé selon le cap actuel du renard ; pendant son demi-tour initial, il visait le rocher voisin et abandonnait aussitôt (renard bloqué près de (10 ; 2)). Corrigé : contrôle et déplacement le long de la ligne vérifiée. Choix du point : après 15 essais, toutes directions et pas de plus en plus courts (coins étroits).
- Sonde `AgentScripts/TestFox.cs` (dans `RunAllTests.sh`) : promenade accélérée ×4 (~180 s de jeu) — il bouge, varie ses activités, jamais hors zone, dans un objet, dans les lupins ou décollé du sol ; fuite quand le joueur est à 2 m ; départs depuis 6 endroits avec promenade forcée (`DebugTeleport(p, strollNow: true)`).
- Outils de vue : `AgentScripts/FoxView.cs` (eval en Play mode : joueur à ~5 m du renard) et `AgentScripts/FoxCam.cs` (caméra temporaire `Probe_Fox`, `Create [dist, hauteur, angle]` puis `Clear`). Captures : `Screenshots/fox_v2.png`, `fox_close2.png`.
- Crédits de fin (`Localization.txt`, clé `end.credits`) : « Renard : Pxltiger (Asset Store) ».

## Phase 19 — Renard-esprit de l'Eau (premier des quatre kitsune des runes)
- Idée de l'utilisateur : un renard par rune, inspiré du kyūbi (kitsune à neuf queues) ; trois queues, pelage, yeux et lueur de la couleur de l'élément. Premier essai : l'Eau. Le renard ordinaire « Fox » est gardé.
- Générateur : `BuildFox.All` crée maintenant le renard ordinaire **et** `Fox_Water` (départ près de la rune de l'Eau, (-19 ; 6) hors lupins). Code commun `CreateFox` ; `CreateSpiritFox(Element, …)` est prêt pour les trois autres éléments.
- **Trois queues** (`Art/Generated/Fox/Fox_3Tails.asset`) : les triangles de la queue (poids moyen sur `Fox_Tail1..6` ≥ 0,3) sont copiés deux fois et attachés à deux nouvelles chaînes d'os (`Fox_TailN_B`, `Fox_TailN_C`, mêmes bindposes que l'original) ; les poids sur le bassin sont gardés (base soudée au corps). Les animations ne pilotent que la queue d'origine : `World/SpiritFox.cs` recopie à chaque image (LateUpdate) la pose de la queue d'origine sur les copies, avec un balancement propre à chacune.
- **Piège : l'axe de l'éventail.** Tourner les copies autour de la verticale ne les écartait pas quand le renard est debout (la queue pend : la rotation la fait tourner sur elle-même, deux queues visibles sur trois). L'axe est recalculé à chaque image : perpendiculaire à la direction de la queue et au côté du renard (±42°, relevées de 14°).
- **Textures** générées depuis `T_Fox_BC.png` (original intact), 1024 px : `Spirit/T_FoxSpirit_Water_BC.png` (tons roux/bruns, iris compris → teinte de l'élément ; blanc → reflet de la couleur ; roses de la bouche gardés) et `_Emi.png` (pelage ×0,22, iris lumineux autour d'une pupille plus petite, bouts de queue en dégradé `Tail4` → `Tail6`, triangles dessinés dans l'espace UV). Matériau `Spirit/M_FoxSpirit_Water.mat` (URP Lit, émission, `RealtimeEmissive`).
- **Piège : `Mathf.SmoothStep(a, b, t)` n'est pas le smoothstep de GLSL** (c'est une interpolation de a vers b) : utilisé comme seuil, le masque de l'iris valait ~0 (yeux non lumineux). Fonction `Smooth(e0, e1, x)` dans BuildFox. Iris mesuré dans la texture : centre UV (0,704 ; 0,231), rayon 0,042.
- **Lueur liée à la rune** (`SpiritFox`, comme `RuneOrb`) : `RuneSolvedEvent` → 1, `RuneResetEvent` (dont l'ours) → 0, fondu 1,5 s ; émission par `MaterialPropertyBlock` (`_EmissionColor` × 3), lumière ponctuelle (1 m au-dessus, portée 3,5 m, sans ombre ; plus bas elle brûlait le dos), traînées (`TrailRenderer` : corps 2,2 s, bouts des trois queues 1,4 s, matériau `M_SpiritTrail` en fondu normal — l'additif virait au vert sur l'herbe) et étincelles (`M_SoftDot`, 16 par mètre + 3/s).
- Les traînées ne naissent que si le renard se déplace (vitesse lissée > 0,15 m/s) : en pivotant sur place, elles laissaient un bloc cyan. `FoxController.DebugTeleport` efface traînées et particules (sinon une longue bande « téléportée »).
- Captures : l'animateur du renard est en `CullUpdateTransforms` ; joueur loin, la pose n'était plus mise à jour (paires allumée/éteinte différentes). `SpiritView` passe l'animateur en `AlwaysAnimate` pendant les captures. Outils : `AgentScripts/SpiritView.cs` (`Hold`, `Still`, `Walk`, `Freeze`, `Glow`, `Grass` = herbe masquée pour une vue « studio »), `FoxCam.Create [nom, distance, hauteur, angle]`, `FoxController.DebugHold(yaw)`.
- Captures retenues : `Screenshots/foxwater_final_front_on/off.png`, `foxwater_final_back_on/off.png`, `foxwater_final_back_studio.png` (sans herbe), `foxwater_final_walk.png` (traînée).
- Sonde `AgentScripts/TestSpiritFox.cs` (dans `RunAllTests.sh`) : lueur éteinte au départ, rune éveillée → lueur/lumière/émission, aucune traînée à l'arrêt, traînées + étincelles en marche, l'ours éteint l'Eau → lueur éteinte, rallumage, réinitialisation, trois queues écartées. `TestFox` cible désormais `Fox` par son nom.
- Coût : +1 lumière ponctuelle temps réel (sans ombre), 4 traînées, ~50 particules, 1 matériau et 2 textures 1024 (Crunch). À surveiller sur mobile avec quatre renards-esprits.
- Point ouvert : dans la prairie, l'herbe (~0,5 m) cache une bonne partie du renard et de ses queues ; il est bien visible sur l'herbe rase (pelouse devant la maison, chemin).

