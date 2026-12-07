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


## Phase 20 — Quatre renards-esprits, brume au sol, comète des runes, cerisier
- **Renards-esprits** (`BuildFox.Palette`) : Eau bleu, Vent vert émeraude, Feu rouge vif, Terre sable doré (moins saturé). Pelage recoloré par élément (teinte, saturation et luminosité propres) ; `SpiritFox.color` règle lumière et traînées (la couleur des runes `ElementInfo.Color` reste celle des kanji et de la comète).
  - **Invisibles au départ** : enfants désactivés de `SpiritFoxes` (`World/SpiritFoxSpawner.cs`). Une rune éveillée → 1,6 s plus tard (le kanji s'allume d'abord), son renard apparaît à son point, près de la pierre (2 à 5 m, cherché par `BuildFox.SpawnNear` : dans la zone de promenade, au sec, hors lupins, maison, étang et obstacles, côté intérieur de l'île) : il grandit en 1,4 s dans une gerbe d'étincelles, lueur pleine (`SpiritFox.Appear`).
  - L'ours éteint la rune → le renard **reste**, lueur éteinte (choix de l'utilisateur) ; rallumée → lueur. Rune remise à zéro (débogage) → il disparaît, et réapparaît à son point au prochain éveil. Partie chargée : les renards des runes dont le code est trouvé sont là.
  - `FoxController` : `Started`, relance sa promenade quand il est réactivé (les coroutines s'arrêtent avec l'objet).
  - Coût sur mobile, 4 runes éveillées : 4 lumières ponctuelles sans ombre, 16 traînées, ~200 particules.
- **Herbe plus basse** (touffes 0,7–1,2 au lieu de 0,9–1,6) et **40 % de lupins en moins** (`DressIsland.GrassDetails` : tirage fixe par case `Hash01`, le reste du hasard inchangé).
- **Cerisier devant la maison** (`Sakura_House`, (-8 ; 0,5), à gauche du perron vu de face, hors du chemin de l'ours), ajouté en fin de `DressTrees.All` (le tirage des autres arbres ne change pas), tronc avec collision.
- **Pure Volumetric Fog (package BK) écarté** : il calcule ses cartes avec des compute shaders et vise le Shader Model 4.5 (non disponibles en WebGL 2, déconseillés sur mobile). Choix de l'utilisateur : brouillard maison compatible WebGL ; le package a été retiré du projet (il n'était pas commité).
- **Brume au sol** (`Art/Shaders/GroundFog.shader`, objet `Gameplay/Fog/GroundFog`) : boîte englobant l'île dessinée en faces arrière sans test de profondeur ; par pixel, marche de 8 pas de la caméra au décor (texture de profondeur URP), densité exponentielle en hauteur (nappe à 3,5 m, épaisseur 2,5 m, intégrée par Simpson : dégradé sans tramage), effacée au-delà du rivage (ellipse), volutes par deux octaves du bruit `T_FogNoise` qui dérivent. File de rendu 2995 (après l'eau et le banc de nuages, avant lueurs et textes : les lumières des renards, orbes et comètes percent la brume).
  - **Piège : l'eau n'écrit pas la profondeur** : le rayon descendait jusqu'au fond, la brume « coulait » sous la mer et les bords de la boîte se voyaient. La marche s'arrête à la surface de l'eau (`_Floor`) et commence au sommet de la nappe pour une caméra haute.
- **Paliers du brouillard** (`FogController`) : départ brume au sol dense (densité 0,09/m) ; 1 rune → moitié ; 2 runes → plus de brume sur l'île, seul le mur proche reste ; 3 runes → le mur recule de deux niveaux (+44 m) ; 4 runes → dissipé (comme avant). Chaque éveil ramène le mur au moins à la distance de son palier (`marginBonusByStage`, plancher et non poussée : rallumer une rune ne repousse pas sans fin) ; l'avancée lente et le recul de l'ours (−11 m) restent. Transitions de 5 s.
- **Comète des runes** (remplace le faisceau) : `RuneStone` fait voler une comète (`Comet` : traînée effilée `M_CometTrail`, flammes semées par mètre parcouru qui montent et se dissipent `M_CometFlame`, cœur scintillant, lumière mobile) de la pierre au sceau de la porte en 2,4 s, en arc avec une légère spirale ; le sceau se brise à son arrivée, puis la lumière baisse et le sillage se dissipe. Couleurs saturées et intensité HDR modérée (sinon le bloom la blanchit).
- Sondes : `TestLoop` (vérifications : comète en vol puis arrivée, paliers de brume et de mur), `TestSpiritFox` (les quatre renards : absents au départ, apparition près de la pierre, couleurs, lueur, traînées, ours, rallumage, réinitialisation). Outils : `AgentScripts/ViewCam.cs` (caméra de contrôle `Probe_View`), `Showcase.cs` (mises en scène), `RunSome.sh` (quelques sondes).
- Captures : `Screenshots/fog_ground_front.png` (départ), `spiritfoxes_four.png`, `comet_fire_mid.png` (brume à moitié, comète, renard du Feu qui apparaît).

## Phase 21 — Musique du menu : « Journey » de Tenno
- L'artiste (Tenno, Tenno Music) a donné son **accord écrit** par mail le 2 décembre 2026 pour utiliser « Journey » dans ce jeu non commercial publié sur GitHub (capture du mail : `References/DroitMusic.png`, gardée en local et **non commitée** car elle contient une adresse e-mail personnelle). Ce n'est pas une licence libre : le morceau ne doit pas être réutilisé dans un autre projet sans nouvel accord. Crédit dans `CREDITS.md`.
- Fichier : `Assets/_Project/Audio/Music/Tenno_Journey.mp3` (copie de `References/MystIsles.mp3`), 166,7 s, stéréo. `AgentScripts/ImportMenuMusic.cs` : import WebGL (Vorbis qualité 0,45, 32 kHz, compressé en mémoire), assignation à `MainMenu.menuMusic` dans Island, suppression du pack Freescape devenu inutile. `BuildNarrative` pointe aussi sur ce fichier ; s'il manque, le thème composé `MenuTheme` reprend.
- Boucle : `AudioSource.loop` ; le morceau a 0,3 s de silence au début et 2,6 s à la fin (sa fin naturelle), soit ~3 s de respiration entre deux passages. Mesure : `AgentScripts/MusicEdges.cs` (passe le clip en DecompressOnLoad le temps de lire les échantillons : `GetData` échoue sur un clip compressé, et `loadInBackground` doit être coupé sinon les données ne sont pas encore chargées).
- Vérifié en Play mode : source `Menus` en lecture, `loop=True`, volume 0,42 (0,6 × catégorie Musique), pas de thème de secours.

## Phase 22 — Lanternes de pierre construites par code (rune de l'Eau, épreuve du Feu)
- Générateur `AgentScripts/BuildLanterns.cs` (dans `Rebuild.sh`, après BuildFox : il a besoin de `RuneStone` et `Lantern`). Maillages à facettes (low-poly) construits par code dans `Art/Generated/Lantern_Meshes.asset` : profils carrés extrudés avec biseaux (`MB.Loft`), toit carré concave aux coins relevés (`MB.Roof`), solides de révolution (`MB.Lathe`), disques. Aucun asset externe.
- **Lanterne runique** (référence `References/lantern.jpg`, non commitée) — première version sur **Rune_Water** (`RuneLanterns` dans le script) : socle biseauté, fût effilé portant le kanji gravé (noir au repos, couleur de l'élément éveillé), plateau, foyer à 4 montants et fenêtres ouvertes, toit aux coins relevés, deux blocs et un bouton (≈ 2,55 m). Pierre `M_RuneLantern_<Élément>` : texture d'enduit au grain discret, teintée vers la couleur de l'élément (la texture rock_surface, brune et marbrée, ne prenait pas le bleu). Le monolithe et la plaque sont masqués, la collision du blockout est réduite à la lanterne.
  - Éveil (`RuneStone`, champs facultatifs `cometOrigin`, `fireGlass`, `flameCore`, `flame`) : vitres additives `M_RuneLanternGlass` (la flamme reste visible derrière), cœur de flamme en goutte émissif `M_RuneFlameCore` et particules `M_CometFlame`, tous à la couleur de l'élément ; vacillement dans `Update` ; la lumière `Glow` est au centre du foyer. **La comète part de la flamme.** L'ours éteint la lanterne comme la pierre (fondu).
  - `glowIntensity` réglé à 1,4 pour la lanterne : à 4 (pierres), le bloom blanchissait le kanji.
  - Piège : le `RectTransform` du kanji (TextMeshPro) gardait son ancienne hauteur quand on ne réglait que `localPosition` ; régler aussi `anchoredPosition3D`.
- **Lanternes de l'épreuve du Feu** (référence `References/epreuveDuFeu.jpg`, non commitée) : socle à deux marches, fût en sablier, plateau, foyer cubique percé de 4 ouvertures rondes (un seul rendu `FireWindows`, recâblé dans `Lantern.windows` : sombre ↔ `M_LanternLit`), toit carré, hōju en bulbe. Remplace le modèle Kasuga hexagonal de `DressProps.Lanterns` (toujours généré par DressProps puis remplacé). Pierre grise lisse `M_ToroStone` ; `Lantern_Moss` garde `M_LanternMossy` (indice du poème).
- Contrôle visuel : `AgentScripts/LanternView.cs` (caméra `Probe_View` devant un objet) + `Showcase.Comet("Water", s)`. Captures `Screenshots/lantern_water_v5.png`, `lantern_water_v3_comet.png`, `lantern_fire_v3*.png`, `lantern_fire_v2_lit.png`.
- Tests : TestPuzzles, TestLoop, TestSpiritFox OK ; TestFullRun a échoué une fois dans la série (coffret, sonde sensible au temps réel, déjà noté), puis a réussi seul (99 s).
- **v2 (retours de l'utilisateur)** :
  - toutes les lanternes **20 % plus fines** (`Slim = 0,8`, appliqué aux sommets x/z dans `MB.Build`, normales corrigées) ;
  - lanternes runiques **30 % plus petites** (`RuneScale = 0,7` sur `LanternModel` ; kanji, lumière `Glow` et collision du blockout recalés ; particules de flamme en `scalingMode = Hierarchy`) ;
  - **les quatre runes** sont des lanternes, chacune teintée de sa couleur (pierre, vitres, flamme, kanji) ;
  - **pierre luminescente** à l'éveil : `RuneStone.glowStone` (émission = couleur × `stoneGlow` 0,6 × éveil, texture de base comme masque d'émission pour garder le grain) ; s'éteint avec l'ours ;
  - **herbe au pied** de chaque lanterne (`BaseGrass` : 22 touffes Holotna `Grass01A/B/C`, matériaux de l'herbe du terrain, en couronne autour du socle carré, posées sur le terrain) pour cacher le raccord avec le relief.
  - Piège : en copiant `M_Plaster`, la pierre héritait de sa **carte de métal** (`_METALLICSPECGLOSSMAP`) : l'ambiance était presque nulle et les lanternes du Feu paraissaient noires à contre-jour. `Matte()` retire la carte (métal 0) ; `M_ToroStone` éclaircie (0,86). Pas de lightmaps dans ce projet (`BakeLighting` = ambiance + sonde de réflexion) : les pièces sont en sondes de lumière.
  - Captures : `Screenshots/runelantern2_Water.png`, `runelantern2_Fire.png`, `rl3_Wind.png`, `lantern_fire_open3.png` / `open4.png`, `lantern_fire_v5.png`.
  - Tests : TestPuzzles, TestLoop, TestSpiritFox OK.


## Phase 23 — Colline du Vent, plage nord-est et grotte de la Terre

Restructuration de l'est de l'île (demande : l'ancien étang du Vent et le coin de la montagne ne convenaient plus).

- **Colline** (`BuildIsland.HRaw`) à la place de l'étang du Vent : centre (23, −4,5), plateau de 4 m de rayon à 9,4 m, flancs en S trop raides pour être gravis (> 50°), bord légèrement irrégulier. Le maillage du blockout passe à un pas de 0,375 m (marches, entrée de la grotte). La hauteur du terrain (14 m) suffit toujours.
- **Chemin d'escaliers** en spirale, du pied ouest (θ = 185°) au bord sud-est du plateau (θ = 320°) : banc plat taillé dans le flanc (on marche sur la rampe du terrain), avec un **palier** à mi-hauteur qui porte la **lanterne runique du Vent**. Marches de pierre visuelles (`Dressing/Hill/Stairs`, 32 dalles de 0,2 m, sans collision : pas de saccades). Repères : `Island_Blockout/Hill/Path/P_i` et `Markers/HillPath_i`.
- **Épreuve du Vent** au sommet : buisson rose et trois lumières sur le plateau (le vent est plus présent en hauteur).
- **Cascade** : depuis le bord nord-est du plateau (`Hill/FallTop`), un ruban d'eau suit la pente jusqu'à un petit bassin sur la plage (`GardenPond`, réutilise le shader et le son de l'ancienne cascade), bordé de rochers.
- **Plage nord-est** (`BaseH` : le plateau descend au niveau du sable ; peinture sable dans `DressIsland`) et **chemin de pierres** qui part derrière la maison (`BackPath`) et descend jusqu'à la plage. Plus de rochers du rivage sur la plage ni sur la colline.
- **Grotte de la Terre** creusée dans la face nord, sol au niveau de la plage : couloir (3,2 × 4,4 m, 3,4 m de haut) puis salle (6,4 × 4,8 m, 3,9 m). Le relief n'est **pas** creusé : le terrain est **percé** (trous de terrain, `TerrainData.SetHoles`) là où sa surface traverse la partie à ciel ouvert de l'entrée, et une **coque de roche** fermée générée par code (sol, parois, plafond, linteau, marche du plafond ; facettes low-poly déplacées par un bruit continu) forme l'intérieur, avec collision (`CaveRock_Shell`, matériau `M_CaveRock`, pas « pierre »). Rochers Holotna moussus autour de l'entrée et un gros rocher sur le linteau.
  - Piège : le linteau doit monter jusqu'au terrain **plein** côté colline, sinon on voit le ciel à travers le trou.
  - **Pas de brume au sol dans la grotte** : nouvelle propriété `_ClearBox` du shader `GroundFog` (fondu sur 2 m), réglée par `BuildGameplay` d'après les repères de la grotte.
- **Sanctuaire** au fond de la salle : petit torii (échelle 0,6), estampe à son pied, quatre blocs devant, point de visée à l'entrée de la salle. Lanterne runique de la Terre sur la plage, à l'entrée de la grotte. Éclairage : 4 lumières ponctuelles ambrées sans ombres + amas de **cristaux citrine** (pack « Crystals set » de Blue Olive Studio, importé par l'utilisateur ; `AgentScripts/ImportCrystals.cs` supprime les scènes de démo, les variantes 2K et pipeline intégré, copie le matériau dans `M_Crystal_Citrine` avec une lueur plus forte, textures limitées à 512 px).
- **Supprimés** : le coin de la montagne (crêtes, tunnel, murs invisibles), l'étang du Vent, `EarthShift`. Les scripts d'AgentScripts sont compilés un par un : l'habillage lit la colline par les **repères** du blockout (`Island_Blockout/Hill/{Plateau, FallTop, Landing, Corridor, Chamber, Path}`), pas par appel à `BuildIsland`.
- Textes : indices du Vent et de la Terre, estampe, carnet (mélodie, estampe) réécrits. Renards : la colline est une zone interdite (le renard du Vent apparaît au pied, à 12 m de sa lanterne).
- **Sonde `TestHill`** (remplace `TestTunnel` dans `RunAllTests.sh`) : montée des escaliers jusqu'au plateau, palier devant la lanterne du Vent, descente, trois flancs infranchissables, chemin de derrière la maison jusqu'à la plage, plage → lanterne de la Terre → point de visée du torii → retour, paroi de la salle. Pièges rencontrés : des rochers de l'anneau du rivage tombaient au sommet de la colline (bloquaient le joueur) ; le départ du chemin était collé à l'arrière de la maison.
- Captures : `Screenshots/hill_overview.png`, `hill_beach2.png`, `stairs_low.png`, `landing.png`, `plateau.png`, `cave_mouth3.png`, `cave_inside2.png`.
- Point de restauration : tag `avant-colline`.

## Phase 24 — Pontons et pont du Bridges Pack, grotte agrandie, sable clair

- **Bridges Pack (MaxiBrut)** : `AssetDatabase.ImportPackage` lancé par script ne fait rien → le `.unitypackage` (tar.gz : un dossier par GUID avec `asset`, `asset.meta`, `pathname`) est extrait avec `python -I` et seuls les deux modèles gardés sont copiés avec leurs `.meta` ; puis `ImportBridges.Clean` (copies des matériaux dans `_Project/Art/Generated`, textures 1024 px).
- **Pontons** (`DressProps.Pontoons`) : le modèle BridgePontoon est posé en segments le long de chaque planche du blockout (ouest, plate-forme sud sur deux rangées, passerelle SE) ; les planches du blockout restent pour la collision, sans rendu. Abri (poteaux + toit) du ponton de départ supprimé.
- **Pont cassé** (BridgeRockBroken, échelle 0,55) au pied ouest du chemin de la colline, tourné de 50° (dans l'axe du chemin, il traversait le cerisier du rouleau).
- **Chemin de la colline** : bande de terre peinte dans le terrain + rangées de 2–3 pavés gris irréguliers par marche (parfois un manquant), pavés épars sur le palier (référence BaseCheminColline.png).
- **Lanterne moussue (Feu n° 1)** : même pierre que les autres (M_ToroStone) + manteau de mousse (coques fines sur le toit, le plateau et le socle, M_LanternMoss2) — l'indice « manteau de mousse » reste lisible.
- **Colline et grotte agrandies** : HillFootR 10, PlateauR 4,8, couloir 4 m × 5,6 m, salle 8 m × 5,6 m, hauteurs 4 / 4,8 m. Voûte : le plafond redescend de 1,4 m près des parois ; bruit à deux octaves (bosses larges + facettes) ; ~110 petites pierres au pied des parois et le long des bords de la faille.
- **Plage** : couche de sable très clair générée par code (`T_LightSand.png`, 512 px, grain + ondulations) ; sous l'eau, fond vaseux (couche terre) au lieu du sable.
- Zone interdite du renard élargie à la nouvelle grotte (BuildFox).
- Tests OK : TestHill, TestDocks, TestPath, TestPlayer, TestFox, TestGust, TestSpiritFox, TestPuzzles, TestFullRun, TestRamp.

## Phase 25 — Épreuve de l'Eau : les trois vasques (Stylized Water Effect Pack)

- **Énigme** (choix de l'utilisateur) : trois vasques de pierre dans l'eau au sud du ponton de départ, de 8, 5 et 3 mesures (cupules gravées sur le flanc tourné vers le ponton ; l'invite affiche aussi « n/capacité »). La grande est pleine. Viser une vasque + E : la choisir (bulles) ; viser une autre + E : l'eau bondit en arc jusqu'à vider la source ou remplir la cible. But (plaque du ponton) : 4 et 4. Solution la plus courte en 7 versements : 8→5, 5→3, 3→8, 5→3, 8→5, 5→3, 3→8. Le bambou de la source (à l'ouest de la grande vasque) remet tout au départ (compté comme un échec pour le système d'indices).
- Les 7 lotus, le reflet et le code `waterLotus` sont supprimés (`PuzzleCodes.IsValid` ne le demande plus ; les anciennes sauvegardes restent valides). Indice du carnet `clue.reflection` → `clue.basins` ; textes de la plaque et des 3 niveaux d'aide réécrits.
- Code : `WaterPuzzle` (réécrit), `WaterBasin`, `WaterSpring` ; construction dans `BuildPuzzles.Water` (vasques en révolution low-poly, pierre M_StairStone, eau M_BasinWater, bambou M_Bamboo), repères `Water_Basin_0..2` et `Water_Spring` posés par `BuildIsland.Docks` (les nénuphars proches sont écartés en consommant les mêmes tirages : le reste de l'île ne bouge pas).
- **Effets du pack Namu** : `Bubbles_Vertical_Loop` (vasque choisie), `Water_Splash_B` (départ du jet), `Water_Splash_A` (arrivée), `Bubble_Explosion` (vasques vidées par la source), `Water_Beam` (colonnes d'eau sur les deux vasques à 4) et `Water_Ball_Explosion` (gerbe finale). Instanciés avec `scalingMode = Hierarchy` et une échelle de 0,3.
- **Difficulté** : les shaders du pack (Shader Graph pour particules) n'affichent rien sur un maillage ordinaire, même avec des couleurs de sommets. Le jet en arc (tube de Bézier reconstruit à chaque image) utilise donc un matériau maison `M_WaterStream` (Lit transparent, légèrement émissif). Les niveaux d'eau suivent la durée du jet.
- Rendu contrôlé aussi en qualité « Mobile » (seule qualité du WebGL, sans texture opaque) : les particules à distorsion s'affichent correctement.
- Pack nettoyé (`ImportWaterFX.Clean`) : on ne garde que les 6 prefabs et leurs dépendances (démo, scripts et effets inutiles supprimés) ; textures 512 px, planche de particules 1024 px.
- Test dédié `AgentScripts/TestWater.cs` (visée + E) : invites, vasque vide, vasque pleine, annuler, bambou, 7 versements, rune éveillée, effets de réussite, indice noté → tout est bon. Les sections Eau de TestPuzzles et TestFullRun ont été adaptées (non relancées cette fois, à la demande de l'utilisateur).

## Phase 26 — Corrections de la nuit (pierres, grotte, pont, pavés, escaliers en planches, voilier, feu d'artifice des runes)

- **Pierres** : la droite de `TexturePierre.png` paraissait lisse car, à l'ombre, la carte de normales ne se voit plus. `HolotnaVegetation.Mat` donne maintenant aux trois matériaux de rochers (M_H_Rock01A/B/C) une **copie** de la couleur avec le relief « cuit » (`T_Rock01_Relief.png`, générée depuis Rock01_ALB + Rock01_NRM, le fichier du pack n'est pas modifié).
- **Grotte** : plus de faille à ciel ouvert. Toute la grotte a un plafond ; là où la colline est trop basse au-dessus (entrée), un **toit d'arche** (épaisseur 1,1 m, plus que le bruit des parois) avec ses parois extérieures, et le terrain n'est troué que là. Le bandeau au-dessus de l'entrée est toujours fermé (on voyait le ciel sous le terrain, invisible par en dessous). Sonde de rayons depuis l'intérieur pour trouver les fuites (rayons qui ne touchent rien).
- **Pont cassé** : dans l'axe du chemin, sa base (bout +z du modèle, tablier à y≈0) au pied du chemin et son sommet cassé vers le haut ; incliné de 3,4° (son tablier monte de 0,27 m/m, le chemin de 0,33) ; échelle 0,65. Les pavés du chemin s'arrêtent sous le pont.
- **Pavés du chemin** : maillage de pavé arrondi (super-ellipse, chanfrein doux, dessus bombé, 3 variantes) texturé avec l'atlas du pont cassé (zone grise du tablier), matériau `M_PathPaver` (copie de M_BridgeRockBroken, un peu plus clair).
- **Galets flottants** (près du ponton de fin) : les plaques de galets étaient posées à plat sur le talus. Elles suivent maintenant la pente, sont un peu enfoncées, et sont écartées si le terrain descend de plus de 0,55 m sous elles.
- **Escaliers en planches** (ponton de départ et maison) : `DressProps.PlankStairs` — planches biseautées en travers (deux par marche), contremarches et limons, UV dans les planches de l'atlas du BridgePontoon (`M_BridgePontoon`). Les blocs de pierre de la maison et la rampe gardent la collision, sans rendu.
- **Voilier** (Stylized Sailing Boat Set, CrowAssets, importé par l'utilisateur) : remplace la barque. `ImportSailboat.Clean` garde le prefab URP du voilier et ses dépendances (Built-In, HDRP, scène de démo, accessoires supprimés : 79 Mo → 23 Mo), textures 1024 px (rugosité 256). Matériaux copiés en URP/Lit (`M_SB_*`), voile en double face. Le modèle est tourné de 180° (sa proue est vers −z) et mis à l'échelle 1,2.
- **Adieux de l'île** (`RuneFireworks`, lancé par `EndingCinematic`) : toutes les 2 s, la comète de chaque lanterne runique (`RuneStone.Firework`) part à la couleur de sa rune ; les quatre se rejoignent 9 m au-dessus du toit de la maison en 1,6 s, puis petite explosion de lumière : gerbe d'étincelles des 4 couleurs (70 par couleur), halo, éclair (une seule lumière ponctuelle, sans ombre).
- Les scripts d'AgentScripts sont compilés **un par un** : un `Build*.cs` ne peut pas appeler un autre fichier d'AgentScripts (les matériaux du voilier sont donc copiés dans `BuildHouse`).
- **Tests (RunAllTests.sh, TestWater et TestPerfTuner ajoutés à la liste)** : tout est bon (TestPlayer, TestRamp, TestPath 20/21 normal, TestHill, TestDocks, TestLoop, TestPuzzles, TestGust, TestTouch, TestBear, TestSpiritFox, TestWater, TestPerfTuner, TestEnding — voilier présent, 3 explosions de lumière en 7,5 s —, TestAudio, TestFullRun). TestFox : son point de départ d'essai (−20, −3) tombait dans un buisson (la végétation a bougé avec le nouveau tirage des galets) → remplacé par (−16, −4) ; tout est bon.
- Crédits de fin : « Voilier : CrowAssets » ajouté (FR/EN).

## Phase 27 — Les six recommandations graphiques (`Recommandations/Recommendations.txt`, sections 1 à 6)

- **Point de restauration** : commit « import du Top-Down Cartoon Cave Kit » avant les modifications.
- **Top-Down Cartoon Cave Kit** (importé par l'utilisateur) : pack Unity 5.4. Ses scripts `Editor/ImageEffects` et `Standard Assets` (effets d'image obsolètes) **cassaient la compilation** (CS0619 `TextureImporterFormat.AutomaticTruecolor`) : supprimés avec la scène de démo et `_TerrainAutoUpgrade` (calques de terrain créés par la démo). Matériaux d'origine en shaders « Legacy » (roses en URP) → copies URP/Lit dans `Assets/_Project/Art/Generated/CaveKit` (`AgentScripts/ImportCaveKit.cs` : `Run` pour les matériaux et réglages de textures, `Clean` pour supprimer ce qui ne sert pas).
  - Piège : les prefabs du pack portent une **rotation de 270° à la racine** (axe z vers le haut, export 3ds Max). Écraser la rotation couchait les bougies et dressait les décalques à la verticale → chaque prefab est instancié **dans un pivot** qui garde sa rotation d'origine.
  - Piège : décalques transparents en URP/Lit = **carrés blancs** : avec « préserver le spéculaire » (`_BlendModePreserveSpecular`, actif par défaut), URP passe en alpha prémultiplié et les reflets couvrent tout le quad. Désactivé (+ reflets coupés).
- **1. Grotte** (`AgentScripts/DressCave.cs`, groupe `Dressing/CaveKit`, après DressProps dans `Rebuild.sh`) : rochers hauts du kit le long des parois (avec collision), petits éboulis, 11 stalactites, 29 cristaux bleus du kit + 2 lumières cyan, 16 décalques (mousses, fissures, flaque sous le goutte-à-goutte), racines pendantes (tubes générés + plantes du kit) près de l'entrée, gouttes d'eau (particules avec collision et éclaboussures), 5 bougies au pied du torii, poussière lumineuse. Coque de la grotte : normal map `T_CaveRock_N` (tirée de la texture Ground02 de Holotna) et sol en 2e sous-maillage avec le sol du kit. **Pulsation** lente (5 s) des émissions des cristaux et des lumières : `Scripts/World/EmissionPulse.cs` (copie des matériaux à l'exécution).
- **2. Chemin et pont** (`DressIsland.cs`) : ravine sous le pont cassé (`BridgeRavine`) : bandes de 1,5 m le long des rambardes creusées à 0,3 m sous le tablier. **Piège** : ne pas creuser *sous* le tablier, le pont est cassé et le joueur franchit la brèche sur le terrain (TestHill bloqué contre `bridge_rock_broken`). Pavés moussus (2 variantes : chanfrein en sous-maillage de mousse), 23 touffes d'herbe Holotna entre les pavés.
- **3. Maison** (`DressProps.cs`) : 2 andon (lanternes de papier, lumière chaude) de part et d'autre de l'escalier, salissure dégradée sur les 30 cm bas des murs (`T_WallGrime`, quads transparents), poutres plus épaisses et lattes verticales, tuiles faîtières + onigawara aux bouts des faîtages.
- **4. Fin** (`BuildHouse.cs`, `EndingCinematic`, `RuneFireworks`) : sillage (TrailRenderer couché, `T_Wake`), écume de proue (particules), voile qui se gonfle (échelle x ×1,9), carillon doux (cloche synthétisée, 4 notes) et 28 pétales de cerisier lumineux à chaque explosion. Vérifié par `TestEnding` (nouvelles lignes « sillage / écume / voile / pétales » et captures `Screenshots/ending_*.png`).
- **5. Eau** : ligne d'écume animée dans `Water.shader` (contact par la profondeur de scène, 2 bandes qui avancent vers le rivage, découpées par la normal map ; pas d'opaque texture). Algues (manchon à la ligne d'eau + filaments) au pied de 38 poteaux de pontons et coquillages sur le fond (`AgentScripts/DressExtras.cs`).
- **6. Lumière** : brouillard −17 % (`FogController` : 1er palier 95 → 115 m, densité au sol 0,09 → 0,075) ; 7 faux rayons de soleil (shader additif `KiriNoShima/GodRay`, plans en croix alignés sur le soleil, effacés par la tranche, de près et vers le ciel) ; lucioles autour du cerisier au rouleau (`FireflyGlow` : plus vives quand la brume est au sol).
- Sonde `TestEnding` parfois en échec au premier lancement après une recompilation (appui sur E perdu à la clochette) : relancer.

## Phase 28 — Falaise de la colline refermée, lanterne de la Terre sur la plage (retours `References/CheminFalaise.png`, `EntreeCaverneEtLanterneMontagne.png`)

- **Cause** : la salle de la grotte déborde du flanc ouest de la colline (et le couloir autour de l'entrée) : là où le terrain était plus bas que son toit, la coque sortait en plaques sombres et le terrain était troué → on voyait à travers la colline depuis l'escalier et depuis la plage.
- **`EnvelopCave`** (`DressIsland.cs`, avant le calcul des cases « exposées » de la grotte) : le terrain est remonté au-dessus du toit de la grotte (+ marge) et retombe en falaise raide (pente 2,3) jusqu'à 4,5 m autour, avec une arête irrégulière (bruit), puis lissé (sinon dents de scie) et repeint en roche selon la pente. Jamais devant l'entrée (l'arche reste en roche), ni à moins de 1,5–2,8 m du chemin d'escaliers, ni sous le pont. **Piège** : la boîte englobante du pont (en biais) couvrait tout le flanc ouest → on protège avec la distance aux sommets réels du pont. Résultat : trous du terrain 107 → 52 (seulement dans l'arche).
- **`CliffRocks`** : 32 rochers Holotna enfoncés aux deux tiers dans la falaise autour de la grotte (inclinés selon la pente), coiffés de 2 à 4 touffes d'herbe ; tirage séparé (graine 71).
- **Lanterne runique de la Terre** (`BuildIsland.Runes`) : elle était prise dans le gros rocher d'angle de l'entrée ; déplacée sur la plage devant la grotte, au bout du chemin qui descend de la maison (≈ (18, 0.6, 9.6)). Le renard de la Terre suit (BuildFox).
- Vérifié : TestHill (tout bon, y compris l'accès à la lanterne et la grotte), TestPath, TestPuzzles, TestSpiritFox, TestPlayer.
- Kanji des lanternes runiques écrit dès la génération (`BuildGameplay`) : dans l'éditeur, les quatre affichaient 水 (texte par défaut) ; en jeu, `RuneStone.Awake` le corrigeait déjà. WebGL reconstruit et publié (gh-pages).

## Phase 29 — Rejouabilité : ordre des lanternes tiré à chaque partie, sudoku gravé pour la Terre (référence `References/sudokuCave.png` et le jeu HTML `References/sudoku/`)

- **Feu** : `GameManager.EnsureCodes` tire un nouvel ordre des 5 lanternes à **chaque nouvelle partie**, quel que soit le réglage « codes aléatoires », et jamais le même que la partie précédente (`PlayerPrefs` « fire.lastOrder »). Le poème du rouleau est construit à partir de l'ordre en vigueur (inchangé). « Continuer » garde l'ordre de la sauvegarde.
- **Terre — sudoku** (remplace les 4 blocs pivotants, l'estampe et le petit torii de la grotte) :
  - `Puzzles/SudokuGenerator.cs` : portage C# de `generateur.js` (grille complète au hasard par retour arrière, case la plus contrainte d'abord ; retraits un à un tant que la solution reste unique ; 6 essais). Conflits (ligne, colonne, bloc) signalés seulement sur les cases du joueur, comme dans le jeu de référence.
  - Nouvelle grille à chaque partie (`PuzzleCodes.sudoku` / `sudokuSolution`, `PuzzleConfig.sudokuClues` = 50 chiffres de départ sur 81, soit 31 cases à graver) ; saisies du joueur dans `GameState.sudokuEntries` (sauvegardées). Une sauvegarde d'avant le sudoku reçoit une grille sans perdre ses autres codes.
  - `Puzzles/EarthPuzzle.cs` : la stèle est interactive (« Déchiffrer la grille gravée ») ; la caméra glisse face à la grille (vue un peu basse : le bas de l'écran reste aux sous-titres), souris libérée (`UIState.PushModal`). Case : clic / toucher, flèches, ZQSD/WASD, croix de manette. Chiffre : 1–9 (rangée du haut ou pavé numérique, positions physiques → AZERTY sans Maj), pavé à l'écran (souris et tactile), (A) fait défiler. Effacer : Retour, Suppr, 0, (X), bouton. Quitter : Échap, clic droit, E, (B), bouton. Grille pleine fausse : message « la roche reste muette » ; juste : les traits gravés s'illuminent, la rune s'éveille, la vue est rendue.
  - Rendu (`BuildPuzzles.Earth`) : dalle de grès contre la paroi du fond (position trouvée par rayons sur la coque), panneau gravé généré par code (relief → albédo, normal map, masque d'émission des sillons, 1024 px), 81 textes TMP NotoSerifJP : chiffres de départ « creusés » (sombres + liseré clair décalé en underlay), chiffres du joueur lumineux ambrés (underlay en halo), conflits rouges ; cadre de sélection additif ; rebord de roche irrégulier (super-ellipse, matériau de la coque) pour enchâsser la stèle ; shimenawa (corde torsadée + shide) au-dessus ; lumière chaude sans ombres. Les bougies et cristaux de `DressCave` encadrent la stèle.
  - Textes : `prompt.stele`, `msg.earth.wrong/fixed`, `ui.sudoku.*`, `clue.sudoku`, indices de la Terre réécrits ; estampe supprimée (`insp.print.*`, `clue.print`).
  - **Pièges** : les rochers « flèches » du Cave Kit ne font pas un bon cadre (écartés, silhouettes pointues) → rebord généré. Les bandes de papier pendaient devant la 1re ligne en vue rapprochée → corde remontée sur le rebord, shide plus courts.
- Sondes : `TestPuzzles` (visée + E, clic souris sur une case, flèche, chiffres, erreur volontaire → message, effacement, solution, vue rendue ; captures `Screenshots/sudoku_wall.png`, `sudoku_focus.png`), `TestFullRun` (sudoku résolu aux flèches + chiffres), `TestHill` (marche jusqu'au pied de la stèle). Tout bon, ainsi que TestPlayer, TestPath, TestSpiritFox, TestEnding. TestHill lancé à la suite d'autres sondes a échoué une fois (entrées perdues) : bon en relance seule.

## Phase 30 — Porte de pierre de la grotte de la Terre (les quatre blocs reviennent)

- **Porte** (`BuildPuzzles.CaveDoorBuild`, `Puzzles/CaveDoor.cs`) : dalle de granit de 5,1 × 4,5 m enchâssée dans le couloir de la grotte, 1,25 m derrière l'entrée (les amas de citrine l'encadrent). Taille trouvée par rayons sur la coque (parois et voûte au droit de la porte), 0,3 m sous le sol. Texture générée (granit, liseré gravé, cercle autour d'un grand 土 creusé en TMP, bandeau, pied verdi, quelques fissures) + normal map ; lumière douce devant (sans ombres).
- **Énigme** : les 4 blocs pivotants de l'ancienne épreuve (`EarthBlock`, récupéré de git) sont enchâssés dans la porte ; l'estampe (silhouette de la montagne) est revenue, sur un socle de granit devant l'entrée à gauche (`Earth_Print`, `insp.print.*`, `clue.print`). Quarts de tour de départ tirés à chaque partie (`PuzzleCodes.earthStart`, jamais les quatre identiques).
- **Ouverture** : lignes qui s'illuminent, message `msg.earth.door`, grondement sourd synthétisé (`SynthAudio.DoorRumble` : grave filtré + frottement + choc final), poussière devant et derrière, la porte et ses blocs s'enfoncent en 4,5 s (démarrage lourd, petites saccades), tremblement de la caméra (`FirstPersonController.CameraOffset`, jusqu'à ≈ 4,5 cm, atténué avec la distance) ; la porte est désactivée une fois sous le sol. La porte n'éveille pas la rune : c'est le sudoku.
- État : `GameState.caveDoorOpen` (sauvegardé à l'ouverture, événement `CaveDoorOpenedEvent`) ; porte ouverte d'office si la rune de la Terre est déjà acquise. Indices : `hint.EarthDoor.1–3` tant que la porte est fermée, puis ceux du sudoku (le niveau d'indice de la Terre repart de zéro).
- **Bug trouvé** : en vue rapprochée du sudoku, le contrôleur du joueur replace la caméra à hauteur de tête pendant son `Update` (balancement) ; selon l'ordre des scripts (changé par l'ajout de la porte), le clic était projeté depuis la tête → une case trop bas. `EarthPuzzle.Update` réapplique la pose de la vue avant de traiter les entrées.
- **Piège des sondes** : si la vraie souris bouge pendant une sonde, sa position écrase la position simulée et la vue (souris capturée) tourne → visées manquées, épreuves non résolues. Ne pas toucher la souris ni le clavier pendant les sondes. (Une souris virtuelle `AddDevice<Mouse>` n'a pas reçu le clic : abandonné.)
- Sondes : `TestPuzzles` (blocs → porte ouverte, enfoncée, tremblement mesuré, caméra revenue, rune pas encore éveillée ; capture `Screenshots/door_open.png`), `TestHill` (porte fermée infranchissable, puis ouverte), `TestFullRun` (blocs puis sudoku). Captures de la porte : `Screenshots/door_1.png`, `door_2.png`, `door_4.png`.

## Phase 31 — Épreuve de l'Eau immergée : tornade, plongée sous le ponton, corail aux perles

- **Déroulé** : les vasques à 4 et 4 n'éveillent plus la rune. Message `msg.water.basins`, célébration, puis une **tornade d'eau** (`World/UnderwaterDive.cs`, classe `Tornado`) se lève 3,6 m derrière les vasques, grossit, avance sur le joueur, l'emporte en spirale quelques mètres en arrière et le laisse tomber dans l'eau (gerbe, voile blanc). Sous le ponton, le joueur **flotte** (`FirstPersonController.SetFloating` / `Place` : regard libre, pas de marche ni de gravité) face à une grande **plaque de corail** enchâssée entre deux pieux. Une fois le corail résolu : bulles, remontée, retour **debout au point de départ du ponton, face à la lanterne runique de l'Eau**, et c'est seulement là que la rune s'éveille.
- **Tornade** : deux entonnoirs torsadés générés par code (matériau alpha strié `M_UW_Funnel`, UV qui défilent) + effets du Stylized Water Effect Pack agrandis (`Water_Beam`, `Water_Splash`, `Water_Ball_Explosion`) en mode « propre » : les rendus « Distortion » du pack sont coupés (éclats noirs et grosses taches blanches en grand ou sous l'eau). Pas de colonnes d'eau quand la caméra est à moins de 2,5 m.
- **Sous l'eau** (`AgentScripts/BuildUnderwater.cs`, `Gameplay/Underwater/Content`, inactif hors plongée) : fond de sable généré + reflets (caustiques additives), rochers, surface vue d'en dessous (alpha, défilement), rayons de lumière (shader GodRay, jamais près de l'œil), 88 coraux colorés combinés par couleur, 10 anémones, 32 algues, 43 poissons aux couleurs chaudes en 5 bancs (`FishSchool`, queue qui bat), filets de bulles (particules maison), amarre pour remonter (`SurfaceRope`, « Remonter à la surface »), manchons de bois sous les pieux (`M_UW_PostWood`) et bernacles. `UnderwaterDive.SetUnderwater` : brouillard linéaire bleu-vert (0,5 → 19 m), fond et plan lointain de la caméra, soleil teinté, son du monde atténué (`AudioManager.WorldDuck`/`MusicDuck`, pas `AudioListener.volume` qui sert au volume général), boucle sous-marine synthétisée ; tout est rétabli à la remontée. Le mur de brume et la brume au sol sont masqués pendant la plongée (vus d'en dessous : taches blanches) ; pas de point sûr ni de « sauvetage » du brouillard pendant la plongée ; l'ours ne se réveille pas.
- **Corail aux perles** (`Puzzles/CoralGenerator.cs`, `CoralPuzzle.cs`, `CoralPlate.cs`) : démineur hexagonal dans l'esprit des jeux de logique à alvéoles, mécanique originale. Plateau hexagonal de rayon 3 (37 alvéoles, 4 retirées au bord), ≈ 1/3 de perles ; chaque alvéole vide dévoilée affiche le nombre de perles voisines. Grille tirée **à chaque nouvelle partie** (`PuzzleCodes.coralCells/coralShown`), difficulté simple : le générateur dévoile des alvéoles jusqu'à ce qu'un solveur à déductions simples (règle du compte, sous-ensembles entre deux contraintes, nombre total de perles) résolve tout, et garde l'essai avec le moins d'alvéoles dévoilées. Palette aquatique : alvéoles cachées rose pâle, vides sable avec chiffres bleu nuit, perles blanches sur bleu, plaque bleu profond.
  - Vue rapprochée comme le sudoku (caméra face à la plaque, pose réappliquée dans `Update`, souris libre, `UIState.PushModal`). Clic gauche = perle, clic droit = vide ; flèches / ZQSD / WASD + Espace (perle) ou X / Retour / Suppr (vide) ; manette (A) perle, (X) vide ; tactile : toucher l'alvéole puis boutons « Perle » / « Vide » du panneau ; Échap ou E pour quitter. Une erreur : flash rouge, son sourd, message, compteur d'erreurs (`GameState.coralMistakes`), l'alvéole reste cachée. Marques sauvegardées (`GameState.coralMarks`).
- **Sauvegarde** : `GameState.waterBasinsDone` (événement `WaterBasinsDoneEvent`). Après « Continuer », les vasques restent pleines (4, 4, 0) et proposent « Plonger vers le corail » ; la même grille est gardée. Indices `hint.WaterCoral.1–3` une fois les vasques réussies ; indice de carnet `clue.coral`.
- **Pièges** :
  - **Taches blanches géantes + éclats noirs** = pixels NaN étalés par le bloom. Cause : maillages recto-verso (algues, queues de poissons) dont les faces partagent les sommets → normales nulles → NaN dans l'éclairage. `BuildUnderwater.FixNormals` répare les normales nulles. Diagnostic : le rendu hors écran (`Camera.Render` dans une RenderTexture LDR) était propre ; seule la vraie image (HDR + bloom) montrait les taches ; on a trouvé en masquant les groupes un à un avec de vraies captures.
  - `_EMISSION` retiré par la revalidation URP quand `globalIlluminationFlags = None` (déjà vu en v1.2.1) → tous les matériaux `M_UW_*` passent en `RealtimeEmissive` (sinon les pieux sous le ponton, éclairés par des sondes sombres, étaient noirs, et la lueur des alvéoles ne marchait pas).
  - Le point sûr du brouillard était enregistré sous l'eau (`isGrounded` reste vrai quand le contrôleur est désactivé) → après « Continuer », le joueur se retrouvait sur le fond. Corrigé dans `FogController.UpdatePlayer`.
- Sondes : `TestWater` (vasques, tornade, sous l'eau, plaque visée + E, erreur volontaire, solution, retour à 0 m du départ et 0° de la lanterne, rune, carnet), `TestWaterResume` (reprise entre les vasques et le corail), `TestPuzzles`, `TestFullRun` (tout bon). Captures : `AgentScripts/UWView.cs` → `Screenshots/uw_tornado1-3.png`, `uw_view1-5.png`, `uw_coral1-3.png`, `uw_return1-3.png`. `BuildUnderwater` ajouté à `Rebuild.sh` (après `DressExtras`).
- Reste connu : dans `TestPuzzles`, le clic souris simulé sur le sudoku est sensible à la vraie souris (case choisie variable d'une relance à l'autre) ; le reste du sudoku (clavier, solution) passe.

### Correctif 31.1 — clic droit dans le corail
- Le clic droit quittait la vue du corail : l'action `Cancel` de `GameInput` est liée au clic droit (et à (B) de la manette). La vue du corail ne s'appuie plus sur `CancelPressed` : on la quitte avec Échap, E ou (B) ; le clic droit sert uniquement à marquer « vide ».
- TestWater simule un vrai clic droit (`MouseState.buttons = 2`) sur une alvéole vide et vérifie que la vue reste ouverte et que l'alvéole est dévoilée.

## Phase 32 — Porte de la grotte corrigée et en relief, poissons et plantes du fond marin
- **Énigme de la porte cassée** : vu depuis la plage, le joueur regarde vers -z, donc +x est à **gauche**. Les blocs étaient placés en `(i - 1,5) × 0,82` : le bloc 0 (début de la silhouette) se retrouvait à droite et les deux blocs centraux dessinaient un « V » au lieu du sommet. Placement corrigé en `(1,5 - i) × 0,82` dans `BuildPuzzles.CaveDoorBuild` : la position résolue (quarts 0) redonne la montagne de l'estampe.
- **Porte en pierre taillée, avec du relief** : la dalle n'est plus un cube texturé mais un maillage généré (`DoorMesh`, grille de 2,8 cm) en appareil polygonal :
  - diagramme de puissance (centres à poids variés) pour des pierres inégales ;
  - pierres bombées avec biseaux et joints creusés ;
  - médaillon taillé autour du 土, avec un anneau gravé ;
  - niche plane pour les blocs.
  - Texture assortie (`DoorMaterial`) : nuance propre à chaque pierre, joints assombris, traces d'outil, piqûres, lichen, pied moussu. La carte de normales ne porte que le détail fin, le relief vient du maillage.
  - Les blocs sont des cubes aux arêtes arrondies (`RoundedBox`) en granit texturé (`BlockMaterial`), légèrement de biais. Le socle de l'estampe passe en `M_SteleStone`.
  - `BuildPuzzles.DoorOnly` reconstruit seulement la porte, sans toucher au reste.
  - Piège : en sens antihoraire vu de face, la dalle était invisible. Les triangles doivent tourner dans le sens horaire vu de +z.
- **Poissons Fish Alive** (poisson-clown, guppy) : 4 bancs sur 6 (les bancs corail et rouge restent construits par code). `FishMotion` est retiré des instances ; `FishSchool` pilote l'orbite et lance l'animation `Swim` (`swimSpeed`, `turn` = 0,5). La queue procédurale n'est plus cherchée que sous un enfant « Tail ».
- **Plantes Splash of Color** : 117 pieds de 11 espèces colorées (massifs et premier plan de part et d'autre de la plaque), qui ondulent avec `UnderwaterLife`.
  - Matériaux du pack (Standard, spéculaire) → copies URP/Lit (spéculaire, alpha découpé, recto-verso, couleur ×1,35) dans `Assets/_Project/Art/Plants`.
  - Pack réduit de 331 Mo à 28 Mo par `ImportPlants.All` : textures 1024 px (512 pour normales et spéculaires) en crunch, maillages compressés.
  - `ImportPlants.Preview` rend une planche des espèces (`Screenshots/plants_species.png`).
- `TestWaterResume` réparé (une ligne `yAfter` avait été insérée dans `AimAt`). Tests : TestWater, TestPuzzles (sauf le clic souris du sudoku, instable, voir Phase 30), TestFullRun et TestWaterResume passent.
- `Assets/Hocker/` (caisse en bois importée par l'utilisateur) n'est toujours pas utilisé ni commité.

## Phase 33 — Maison haute à porte de lune, coffre à serrure soleils/lunes, orbes et fontaine, maison à l'abandon
- **Maison plus haute** : murs de 2,7 m → 3,8 m (`BuildIsland.House`, `DressProps.WallH`, `BuildHouse.WallH`). Toits, étage et poteaux suivent. À l'intérieur : deux poutres d'entrait et une lanterne de papier suspendue (référence `References/HouseInterior.png`).
- **Porte de lune** (`DressProps.MoonWallMesh`) : mur d'enduit percé d'un cercle de 1,55 m de rayon (centre à 1,45 m, seuil plat au sol), tranche et anneau en bois, entre deux poteaux à ±1,9 m et deux travées étroites à claire-voie. Le seuil et le nageshi de façade s'interrompent au cercle.
  - Les shōji à sceaux (3,4 × 3,1 m) coulissent derrière le mur. La tablette des orbes témoins est au-dessus du cercle.
  - Collisions (`BuildHouse.Colliders`) : 14 bandes horizontales qui épousent le cercle, plus un linteau au-dessus. On entre à pied sans se cogner (passage d'environ 1,2 × 2,8 m).
- **Énigme finale refaite** (remplace le coffret à roues, `AltarWheel` supprimé) :
  - **Coffre** du pack « Animated PBR Chest ». Il a fallu désactiver `optimizeGameObjects` à l'import, sinon les os n'existent pas et `AnimationClip.SampleAnimation` ne fait rien : la taille du maillage cuit sort à 0. Animation d'ouverture « Opening_UnCommon » échantillonnée par `TangoChest`.
  - **Serrure** (`TangoChest`, vue rapprochée comme le corail) : grille soleils/lunes 6 × 6. Générateur et solveur portés de `References/tango` (`TangoGenerator` : solution unique, résoluble sans deviner, nouvelle grille à chaque partie dans `GameManager.EnsureCodes`). Conflits en rouge, signes « = » / « × » dessinés en géométrie (pas de glyphe de police).
    - Souris : clic gauche soleil → lune → vide, clic droit sens inverse. Toucher : case suivante. Clavier / manette : déplacement, Espace / (A), X / (X) pour effacer. Boutons Soleil, Lune, Effacer, Quitter.
  - **Neuf orbes** numérotées (`CodeOrb`), aux teintes vives de `References/colorsOrbs.png`, qui s'élèvent du coffre en grille 3 × 3. On en porte une à la fois (en bas à droite de la vue) ; viser une autre orbe échange les deux.
  - **Fontaine** au centre (`FinalAltarPuzzle`) : socle en granit, vasque et eau, jet, clapotis. Quatre coupelles `OrbCup` numérotées 一 二 三 四 de gauche à droite. Le code est celui du paravent, lu de droite à gauche (Terre, Eau, Vent, Feu).
    - Code juste : l'eau s'illumine, la clochette sort de la vasque, puis la fin habituelle.
    - Code faux : les orbes se ternissent.
  - Sauvegarde : `tangoEntries`, `chestOpened`, `orbSlots`, `altarOpened`. Une orbe portée revient au-dessus du coffre au chargement.
  - Textes FR / EN (invites, règles, aide, carnet : `clue.tango`, `clue.orbs`, `clue.altar`), indices `hint.Final.1-3` réécrits.
- **Mobilier et abandon** (`BuildHouse.Furnish`) :
  - 10 caisses (pack Hocker « Worn wooden crate »), en piles dans les coins sud-est et nord-est.
  - Étagères, livres, horloge et plante « Dirty » (3Digitalis), un livre tombé au sol ; matériaux copiés dans `Assets/_Project/Art/Interior`.
  - Feuilles mortes près de la porte et le long des murs, toiles d'araignée, taches de poussière, grains de poussière dans l'air.
  - Une lampe andon renversée et éteinte, des coussins délavés.
- **Packs allégés** par `AgentScripts/ImportChest.cs` : démo, caméra, FX, timeline supprimés ; textures 1024 px en crunch.
- **Sondes** :
  - `TestEnding` et `TestFullRun` : la serrure (trois cases au vrai clic souris), les orbes et les coupelles en visée + E.
  - `TestHouseResume` (nouvelle) : reprise avec la grille commencée, puis avec le coffre ouvert et deux orbes posées ; un mauvais code, puis le bon.
  - `HouseShots` : captures en jeu (`Screenshots/house_play_*.png`). `HouseView.sh` : captures fixes (`Screenshots/house_*_vN.png`).
  - TestEnding, TestFullRun, TestPuzzles et TestHouseResume passent.
- Piège : un saut de ligne réel (LF seul) dans `Localization.txt` coupe l'entrée. Le chargeur découpe sur « \n » : écrire « \n » littéral dans les cellules.

## Phase 34 — Ronflement de l'ours enregistré
- Son fourni par l'utilisateur (`References/BearSound.mp3`, généré avec ElevenLabs) copié dans `Assets/_Project/Audio/SFX/BearSnore.mp3`. L'original dans `References/` n'est pas commité.
- Import (`AgentScripts/ImportBearSnore.cs`) : mono, Vorbis qualité 0,6, 22 050 Hz, compressé en mémoire, chargement en arrière-plan. Le clip dure 25 s, avec du silence au début et à la fin : la boucle ne claque pas.
- `BearController.snoreClip` : clip enregistré si présent, sinon `SynthAudio.Snore()` en secours. `BuildBear` le branche aussi.
- Sonde `TestBearSnore` : le clip joue en boucle et avance.
- Piège : `AudioClip.GetData` renvoie des zéros si le clip est en « load in background » et n'a pas été chargé (`LoadAudioData`).

## Phase 35 — SDK ElevenLabs (outillage hors jeu)
- Connexion faite avec `npx -y @elevenlabs/cli@latest onboard init`. La clé `ELEVENLABS_API_KEY` est dans `.env` à la racine (ignoré par Git, ne jamais l'afficher). Vérifier la clé : `npx -y @elevenlabs/cli@latest onboard check --env-path .env`.
- SDK `@elevenlabs/elevenlabs-js` installé dans `AgentScripts/elevenlabs/` (hors `Assets/`, donc ignoré par Unity ; `node_modules/` ignoré par Git). Réinstaller : `cd AgentScripts/elevenlabs && npm install`.
- `AgentScripts/elevenlabs/client.mjs` charge `.env` puis exporte `elevenlabs` (`import { elevenlabs } from "./client.mjs"`). Il sert à générer des sons ou des voix enregistrés comme fichiers dans `Assets/` ; jamais d'appel depuis le jeu WebGL, où la clé serait publique.

## Phase 36 — Sora, l'esprit de l'île (premier jet : réveil du joueur)
- **Personnage** : Misaki, tenue 02, du pack « Haon SD series Free Bundle » (importé par l'utilisateur). Le pack a installé `com.unity.toonshader` et `com.unity.springbone` (dossier local `Packages/com.unity.springbone`, MIT) : les ressorts animent cheveux et robe.
  - `AgentScripts/BuildSora.cs` construit `Systems/Sora_Spirit` : préfab dépaqueté, étiquettes retirées, hauteur 0,3 m (taille d'un oiseau), animation d'attente `StandA_idleA` (`Assets/_Project/Art/Sora/Sora.controller`), paillettes (aura et dispersion), lumière violette.
  - Matériaux `Assets/_Project/Art/Sora/Materials/M_Sora_*` reconstruits à partir des textures d'origine, avec le shader `KiriNoShima/SoraSpirit`.
- **Shader `KiriNoShima/SoraSpirit`** :
  - texture désaturée et teintée de violet, translucide, contour lumineux (Fresnel) ;
  - passe de profondeur `SRPDefaultUnlit` avant la passe couleur, pour ne pas voir l'intérieur du corps à travers lui ;
  - dissolution par bruit, des pieds vers la tête, avec un liseré clair ;
  - réglages globaux pilotés par `SoraSpirit` : `_SoraFade`, `_SoraPulse` (lueur pendant qu'elle parle), `_SoraRoot`, `_SoraScale`.
- **`SoraSpirit.Accompany(séquence)`** lance les répliques, puis :
  - fait apparaître l'esprit : il se matérialise dans des paillettes, flotte à environ 1 m devant la caméra et un peu à droite, se balance et se tourne vers le joueur ;
  - attend la fin des répliques, puis le fait disparaître : il s'élève, se dissout et ses paillettes s'envolent en spirale.
  - `Prologue` l'utilise pour la séquence « intro ». Les autres répliques de Sora restent sans esprit ni voix pour l'instant.
- **Voix** : `DialogueManager` joue `Resources/Voice/<fr|en>/<clé>` s'il existe. La réplique reste affichée au moins la durée du clip, et la source suit le volume des effets.
  - Génération : `cd AgentScripts/elevenlabs && node speak-lines.mjs dlg.intro.` (`--force` pour régénérer, `--voice <id>`). Réglages dans `sora-voice.json` : voix « Jessica », modèle `eleven_v4`, écho « hall » léger. Les 8 répliques du réveil font 620 caractères ; le forfait gratuit en offre 10 000 par mois.
  - Le forfait gratuit refuse la création de voix par l'API (403 `feature_not_available`) et les voix de la bibliothèque : seules les voix prêtes à l'emploi sont utilisables (`node list-voices.mjs`). Avec un forfait payant, concevoir une voix de petite fille esprit et relancer `speak-lines.mjs --force`.
- **Pack élagué** (`AgentScripts/ImportSora.cs`) : scène de démo, installeur (boîte de dialogue à chaque ouverture de l'éditeur), réglages URP du pack, armes et accessoires et leurs animations, contrôleurs de démo. Textures limitées à 1024 px, compressées en crunch. 68 Mo → 25 Mo.
  - L'import du pack avait aussi réimporté TextMesh Pro (fichiers .meta modifiés) : changements annulés.
- **Crédits** : `CREDITS.md` et l'écran de fin. Personnage sous Unity-Chan License (UCL 3.0) : mention « © Unity Technologies Japan/UCL » ; logo de licence disponible dans `Assets/Haons SD series Pack/_License`.
- **Sondes et captures** :
  - `TestSora` : apparition 3,4 s après le début, les 4 répliques doublées, fin des sous-titres vers 45 s, disparition vers 47 s, environ 1 m devant, 0,31 m de haut. Captures dans `Screenshots/sora_play_*.png`.
  - `SoraView.sh` : captures fixes en mode édition (pose en T, car l'animation ne tourne pas hors jeu).
  - `TestFullRun` passe. Sa vérification de l'écran de fin cherche maintenant le texte « Indices utilisés » lui-même.
- Piège : sur un système de particules, les courbes de vitesse orbitale X, Y et Z doivent être dans le même mode (constante ou intervalle), sinon une erreur s'affiche à chaque image.
- **Build WebGL cassé par SpringBone** : l'assembly Editor du paquet local `com.unity.springbone` n'est pas limitée à l'éditeur, donc compilée dans le build (erreurs CS0246 `SerializedProperty`, `CustomEditor`…). Correction sans toucher au paquet : le paquet est retiré du manifeste, et son dossier `Runtime` (MIT) copié avec ses .meta dans `Assets/_Project/ThirdParty/SpringBone`. Les composants de Sora restent reliés (mêmes GUID). Sauvegarde du paquet complet : dossier temporaire de session.

## Phase 36 bis — Plantage au démarrage en ligne, coffre figé dans le build
- **Symptôme** : « RangeError: Maximum call stack size exceeded » au chargement de la page publiée.
  - Les mêmes fichiers servis en local démarrent normalement, et la page en ligne aussi après rechargement.
  - Cause probable : juste après une publication, le cache (CDN de GitHub Pages, cache Unity du navigateur) mélangeait anciens et nouveaux fichiers, qui portaient les mêmes noms (`WebGL.wasm.unityweb`…).
  - Correction : `PlayerSettings.WebGL.nameFilesAsHashes = true` (`BuildScript.ApplyWebGLSettings`), donc des noms uniques à chaque build. Le modèle `index.html` utilise déjà les marqueurs `{{{ … }}}`, et `deploy-webgl.sh` vide `gh-pages` avant de copier.
- **Diagnostic** : `AgentScripts/RunWebGLDebugBuild.cs` fait un build de développement (`Builds/WebGLDebug`, symboles dans le wasm, sans compression) ; le servir avec `python -m http.server --directory Builds/WebGLDebug` et lire la console de Chrome. Arrêter le serveur avant de reconstruire, sinon le dossier est verrouillé.
- **Coffre** : en build, `AnimationClip.SampleAnimation` refuse un clip non « legacy » sans composant Animator (« Non-Legacy animations cannot be sampled outside the Editor without an Animator »). Le coffre restait donc fermé, quelle que soit la grille.
  - Correction : Animator sans contrôleur, avec l'avatar du FBX, sur le modèle du coffre (`BuildHouse`, et `AgentScripts/FixChestAnimator.cs` pour la scène existante).
  - Vérifié : `TestEnding` passe dans l'éditeur, et la console du build de développement ne montre plus l'erreur au démarrage.

## Phase 37 — Sora : pose fixe, bouche et gestes quand elle parle
- L'animation d'attente `StandA_idleA` (main en visière, regard au loin) est remplacée par la pose fixe `StandA@loop` (`BuildSora.IdleFbx`).
- Le visage n'a pas de formes de bouche dédiées à la parole : seulement 6 expressions (`Expression.Fhide`, `Fsml`, `Fang`, `Fsad`, `Fsup`, `Fdam`). Dans l'animation d'origine, la bouche s'ouvre avec `Fsup` (100) et l'os `Jaw` ne bouge pas.
- `SoraSpirit.Animate()`, dans `LateUpdate`, après l'Animator :
  - pendant que la voix joue, `talk` monte de 0 à 1 ;
  - bouche : `Fsup` jusqu'à `mouthMax` (75), en syllabes (bruit de Perlin plus une sinusoïde rapide). `AudioSource.GetOutputData` n'existe pas en WebGL, donc ce n'est pas calé sur l'amplitude réelle de la voix ;
  - clignements avec `Fhide` toutes les 2,2 à 5 s ;
  - bras : gestes doux et décalés (`armSwing` 12°), avant-bras un peu pliés, petits hochements de tête et balancement du buste.
  - `ForceTalk` force la parole pour les tests.
- Sonde `TestSoraTalk` : captures `Screenshots/sora_talk_*.png`, au repos, puis en parlant (corps et visage). Ouverture de la bouche relevée : de 0 à 68 sur 75, en moyenne 33.
- Piège : en mode édition, `AnimationMode.SampleAnimationClip` fige les os et les formes de visage. Les réglages faits à la main n'apparaissent alors pas sur les captures : vérifier en Play mode.

## Phase 38 — Sora apparaît à chacune de ses répliques ; adieux sur le ponton
- **Voix** : `node AgentScripts/elevenlabs/speak-lines.mjs <préfixe> --lang fr,en` pour `dlg.rune.`, `dlg.door`, `dlg.final`, `dlg.boat`, `dlg.farewell.` et `dlg.rescue`, toujours avec Jessica. 1 427 caractères consommés, soit 28 clips au total avec l'intro. Import réglé par `ImportSora.Voices()`.
- **Déclenchement automatique** :
  - `DialogueManager` expose `CurrentKey`, `CurrentSpeaker`, `SoraLineShown` (réplique `dlg.*` de `speaker.sora` affichée) et `SoraLinePending` (en cours, en attente dans la file ou pendant son délai).
  - `SoraSpirit.Update` lance l'apparition dès qu'une réplique de Sora s'affiche (après son délai) et la disparition 0,3 s après la dernière.
  - Elle reste présente entre deux répliques de Sora qui se suivent.
  - Une réplique qui arrive pendant la disparition la fait réapparaître à partir du fondu en cours.
  - Les répliques de l'ours (`speaker.kuma`) et les indices ne la font pas apparaître.
  - `Accompany` ne fait plus que lancer la séquence.
- **Suivi** : elle suit le joueur qui marche ou tourne la tête (amortissement de 0,45 s). La sonde mesure 0,85 m de la caméra après 6 m de marche.
- **Scène finale** (`EndingCinematic`) :
  - `SoraSpirit.Anchor(point, 3.5)` la pose au bout du ponton `Dock_SouthEast`, sur l'axe des planches et à 0,6 m du bord (`DockEdge` : collider sous la barque à quai, puis on marche sur son axe local).
  - Échelle ×3,5 (environ 1 m) pour rester lisible depuis la barque. Particules en `ScalingMode.Hierarchy`, portée de la lumière et `_SoraScale` adaptés.
  - La caméra la regarde tant qu'elle est visible, puis se tourne vers la montagne.
  - La voix reste en 2D (`spatialBlend` 0) : aucune atténuation avec la distance, vérifié de 7 à 49 m.
  - Réglages `soraScale` et `soraSide` dans la scène (`AgentScripts/SetSoraEnding.cs`).
- **Sondes** :
  - `TestSoraLines` : ours, porte, marche, enchaînement de runes, fin ; captures `sora_end_*`.
  - `TestSoraDock` : vues du ponton, `sora_dock_*`.
- **Piège** : un nouveau champ `[SerializeField]` garde sur l'objet de scène la valeur lue au chargement, et non la nouvelle valeur par défaut du code. Le régler par `SerializedObject`, puis enregistrer la scène.

## Phase 39 — Le talus s'affaisse face au ponton de fin (profil « \_/ »)
- Référence : `References/CheminPontonFinal.png`. Le talus entre la plage et le plateau (environ 2,3 m) faisait un mur face au ponton.
- `AgentScripts/CarveDockNotch.cs` (à lancer une seule fois sur la scène actuelle) :
  - `Run` creuse le terrain en U le long du chemin (bout du ponton, puis pierres `Island_Blockout/Path/Stone_0…6`) : fond plat de 1,3 m de demi-largeur, bords en pente douce jusqu'à 4,2 m (largeur un peu irrégulière, bruit de Perlin), rampe de 8 m de la plage (0,46 m) au plateau (2,71 m), soit 17° environ. On ne fait que creuser (minimum avec le relief d'origine), puis un lissage léger ;
  - il redescend les objets posés au sol dans la zone : pierres du chemin, galets, buissons, lanterne penchée. Il exclut les pontons, les algues, les rayons de lumière et les particules ;
  - `Paint` repeint la zone comme `DressIsland` : roche selon la pente, terre au fond du passage et le long du chemin, herbe ailleurs ;
  - `SeatStones` incline les pierres du chemin selon la pente et les enfonce un peu.
- **Piège : maillages fusionnés.** Les pierres visibles du chemin et les rochers sont fusionnés par matériau (`Path/Combined_M_PathStone`, `Rocks/Combined_M_H_Rock01A/B`, dans `Props_Meshes.asset`). Déplacer les objets d'origine ne les bouge pas : ils flottaient au-dessus du passage. `AgentScripts/NotchMeshes.cs` descend leurs sommets de la différence de hauteur du terrain, en lisant l'ancien relief dans une copie temporaire du TerrainData tirée de git.
- **Attention :** relancer `DressIsland` ou `BuildIsland` regénère le terrain et efface cet affaissement. Il faudrait alors relancer `CarveDockNotch` (`Run`, puis `Paint` et `SeatStones`) et `NotchMeshes`.
- Vérifications :
  - `TestDockNotch` : du ponton au plateau à pied (0,60 → 2,80 m) et retour ;
  - `TestPath` : inchangé (20/21) ;
  - captures `Screenshots/notch_*` (`bash AgentScripts/NotchView.sh`).
