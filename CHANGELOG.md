# Changelog

Format inspiré de [Keep a Changelog](https://keepachangelog.com/fr/1.1.0/).

## [Non publié]

## [1.0.0] — 2026-12-02

### Phase 11 — Publication
- Version 1.0.0 : build WebGL publié sur GitHub Pages, tag `v1.0.0`, build Windows 64 bits (`KiriNoShima-v1.0.0-Windows.zip`).
- Build Windows : `BuildScript.BuildWindows()` bascule sur Windows avant de construire puis revient sur WebGL (sans cela, écran noir : ressources SSAO retirées du build). Outil `AgentScripts/RunWindowsBuild.cs`.
- Qualité adaptative insensible aux onglets cachés et aux à-coups.

### Phase 10 — Finitions et tests (2026-12-02)
- **Partie complète automatisée** (`AgentScripts/TestFullRun.cs`) : menu → nouvelle partie → réveil → 4 runes dans un ordre au choix (codes fixes ou aléatoires) → retour au menu et « Continuer » → porte, paravent, calligraphie, coffret, clochette, barque → écran de fin. Réussie dans 4 ordres différents, dont 3 avec codes aléatoires.
- `AgentScripts/RunAllTests.sh` : toutes les sondes, chacune dans une session neuve, puis la partie complète et le bilan de la console.
- **Qualité adaptative** (`PerformanceTuner`) : pleine résolution et LOD détaillés sur ordinateur (le WebGL tournait à 80 % de résolution), ombres allégées sur mobile ; si le jeu reste sous 28 FPS, la résolution baisse par paliers jusqu'à 60 %, puis les ombres. État affiché avec le compteur (F3 / `?fps`).
- Page web : l'écran « Cliquez pour jouer » est retiré (le menu du jeu le remplace) ; écran de chargement en français ou en anglais selon le navigateur, fondu vers le menu.
- Menu de débogage (F1) : plus accessible en ligne par `?debug` (éditeur et builds de développement seulement).
- Un indice demandé passe devant les autres répliques de Sora.
- Sonde tactile plus robuste (attente du chargement).
- `PerformanceTuner` plus prudent : mesure ignorée en pause, quand la fenêtre n'a pas le focus ou après une image de plus de 0,25 s (onglet caché, chargement) ; il faut deux mesures lentes d'affilée pour baisser la qualité.

### Phase 9 — Audio (2026-12-02)
- **Musique générative** (`MusicDirector`) : nappe tenue et phrases de koto improvisées sur la gamme « in » (ré, mi♭, sol, la, si♭) ; plus dense à chaque rune ; passage à la gamme « yo », lumineuse, quand l'île est libérée et dans la scène de fin ; arpège à l'éveil d'une rune, deux notes frottées en cas d'erreur ; silence dans le Kiri.
- **Ambiances** (`AmbienceController`) : vent (plus fort en hauteur et dans la brume), clapotis selon la distance au rivage, bourdon grave dans le Kiri, oiseaux (pépiements et uguisu) de plus en plus nombreux à chaque rune ; atténuées dans la maison.
- **Bruitages** : pas sur bois, herbe, pierre et tatami (`Footsteps`), lotus, lanterne, pierre qui pivote, sceau déchiré, porte coulissante, éveil d'une rune, fragment, carnet (ouverture, pages), examen d'un objet, clic des boutons.
- **Tout est synthétisé par code** (`SynthAudio` : Karplus-Strong, oscillateurs, bruit filtré, boucles raccordées), sauf 42 sons Kenney CC0 (pas, carnet, tissu, bois, pierre ; 0,5 Mo).
- `AudioManager` : catégories Musique / Effets réglables dans les Options (nouveaux curseurs), réserve de sources 3D, sons d'interface audibles en pause. Pas d'AudioMixer (mal pris en charge en WebGL).
- Calcul des sons étalé sur plusieurs images (≈ 0,3 s au total, 80 ms au plus par image) ; crêtes limitées à 0,9.
- Sonde `AgentScripts/TestAudio.cs` et rapport `AgentScripts/AudioReport.cs` (durée de calcul, crête, RMS, raccord de boucle, export WAV dans `Builds/AudioPreview/`).

### Phase 8 — Narration et interface (2026-12-02)
- **Menu principal** par-dessus l'île : caméra qui tourne lentement dans la brume, profondeur de champ douce, voile en dégradé ; Continuer (si une partie est sauvegardée), Nouvelle partie, Mode Défi, Options, Quitter (hors navigateur).
- **Prologue** : écran noir, le joueur ouvre les yeux allongé sous l'abri du ponton (deux clignements), se redresse ; Sora parle. Réveil passable (E / clic).
- **Dialogues de Sora** en sous-titres (`DialogueManager`, asset `DialogueData`) : prologue, une réplique par rune éveillée (son histoire se dévoile dans l'ordre), porte, coffret, barque, retour du brouillard, adieux.
- **Indices** (`HintSystem`) : touche H / Y / bouton ?, 3 niveaux pour l'énigme non résolue la plus proche, puis l'autel et la barque ; un indice de niveau 1 automatique après 4 min sans progrès. Seuls les indices demandés comptent pour l'écran de fin.
- **Carnet** (Tab / J / Select / bouton 帳) : fragments du code, indices découverts (examen des objets, reflet du ponton, rafale, roues de l'autel), croquis de l'île à l'encre avec les runes éveillées et la position du joueur ; notification « Carnet mis à jour ».
- **Menu pause** (Reprendre, Carnet, Options, Recommencer, Menu principal) et **Options** (volume, sensibilité, axe Y, taille des sous-titres, langue, codes aléatoires).
- **Sauvegarde automatique** (JSON dans PlayerPrefs / IndexedDB) après chaque rune, à la porte, au coffret, à la pause et toutes les 60 s ; « Continuer » restaure runes, sceaux, porte, coffret, brouillard, indices et position. Effacée une fois la partie terminée.
- **Mode Défi** : 30 minutes affichées en haut de l'écran ; à zéro, « Le Kiri t'a englouti… » (Réessayer / Menu principal). Ne touche pas à la partie sauvegardée.
- **Français / anglais** : table `Localization.txt` (147 entrées), langue du système par défaut, changement à chaud ; la scène stocke des clés, plus de texte en dur.
- Écran de fin traduit (Rejouer / Menu principal, « Mode Défi réussi ! »).
- Retrait de la scène provisoire `MainMenu.unity` de la phase 1.

### Phase 7 — Maison, énigme finale et fin (2026-12-01)
- Maison creuse : murs avec collisions et embrasure de porte, plafond à solives, tatamis avec liserés, lampes andon, coussin ; poteau d'engawa devant la porte retiré.
- Paravent (byōbu) à 4 feuilles peintes par code (lanternes la nuit, pétales au vent, lac sous la lune, montagne enneigée) : lu de droite à gauche, il donne Terre → Eau → Vent → Feu.
- Tokonoma : kakejiku calligraphié « 物語は右から左へ » (« L'histoire se lit de droite à gauche »), examinable.
- Autel : table laquée, kamidana, coffret à 4 roues chiffrées et emplacements vides ; bon code (chiffres de Terre, Eau, Vent, Feu ; 9-3-1-7 par défaut) → le couvercle s'ouvre, une clochette (suzu) s'élève dans la lumière.
- Clochette → gong (synthétisé) → la barque lumineuse sort du brouillard et vient au ponton sud-est ; « Monter à bord » → cinématique : la barque s'éloigne, le brouillard se dissipe, la montagne apparaît, adieux de Sora ; fondu au blanc → scène Ending (temps de jeu, indices, crédits, « Rejouer »).
- `SynthAudio` (clochettes, gong) partagé avec les carillons ; `GameResult` transmis à l'écran de fin ; menu F1 : ouvrir le coffret, appeler la barque.
- Corrections : une roue pouvait sauter plusieurs crans en un tour ; paravent vu de dos ; couvercle qui s'ouvrait vers l'intérieur (calcul) ; lanterne de la barque éblouissante.
- Sonde `AgentScripts/TestEnding.cs` : porte → entrée à pied → roues (visée + E) → clochette → barque → cinématique → scène Ending.

### Phase 6 — Énigmes des runes (2026-12-01)
- `PuzzleConfig` (ScriptableObject, `Assets/_Project/Data/PuzzleConfig.asset`) : motif des lotus, ordre des lanternes, mélodie, rotations de départ, chiffres des fragments, 3 niveaux d'indices par énigme. Option « codes aléatoires » (ou `PlayerPrefs settings.randomCodes`) : tirage cohérent à chaque partie, indices du monde mis à jour.
- `PuzzleBase` (élément, `OnSolved` / `OnFailed`, `ResetPuzzle`, synchronisation avec la rune) et événements `PuzzleFailed`, `PuzzleProgress`, `FragmentObtained`.
- **Eau 水** : plaque à 7 cupules (motif inversé), reflet lumineux sur l'eau visible depuis le bout du ponton, 7 lotus qui s'ouvrent ; erreur → tous se referment.
- **Feu 火** : poème du makimono généré d'après l'ordre en vigueur ; 5 lanternes Kasuga qui s'allument (foyer émissif, flamme vacillante) ; erreur → un souffle les éteint (fumée).
- **Vent 風** : 3 fūrin (verre rouge, bleu, or) sur une perche de bambou ; rafale toutes les 20 s qui joue la mélodie de 5 notes ; chaque carillon sonne (son synthétisé), se balance, s'illumine et lâche des pétales → faisable sans le son.
- **Terre 土** : 4 blocs alignés devant le point de visée du torii, segments gravés de la silhouette de la montagne ; estampe montrant la silhouette complète.
- Corrections : murets des pontons sur « Ignore Raycast » (ils bloquaient la visée des lotus), portée d'interaction 3,5 m, peinture du terrain perdue au rechargement (textures de mélange désormais sous-assets du TerrainData).
- Sonde `AgentScripts/TestPuzzles.cs` : chaque énigme jouée comme un joueur (visée + E), avec une erreur volontaire ; `TestGust.cs` vérifie la mélodie jouée par la rafale.

### Phase 5 — Brouillard et boucle de jeu (2026-12-01)
- `GameManager` / `GameState` (sérialisable) ; événements `RuneSolved`, `SealBroken`, `AllSealsBroken`, `DoorOpened`, `FogStageChanged`, `PlayerRescued`, `ScreenFade`.
- `RuneStone` : kanji gravé (police Noto Serif JP) qui s'illumine à la couleur de l'élément, lumière, faisceau en arc jusqu'au sceau de la porte.
- `DoorSeal` ×4 (ofuda) : éclat, étincelles, le papier se consume. `MainDoor` : deux panneaux de shōji coulissants, ouverture après les 4 sceaux.
- `FogController` + shader `KiriNoShima/FogWall` : mur de brume elliptique à ~22 m du rivage qui avance lentement (1,2 m/min), repoussé de 22 m par rune ; paliers : falaises → collines et forêt → montagne → dissipation.
- Dans le brouillard : vision blanchie et floue (volume de post-traitement), puis fondu et retour au dernier point sûr, avec une phrase de Sora. Pas de game over.
- Menu de débogage F1 (éditeur et builds de développement) : résoudre / réinitialiser chaque rune, ouvrir la porte, faire avancer ou reculer le brouillard.
- Décor lointain sur un calque « Backdrop » exclu de la sonde de réflexion (le lac ne reflète plus la montagne cachée).
- Sondes : `AgentScripts/TestLoop.cs` (runes → sceaux → porte, paliers, secours), `LoopStates.cs` (captures).

### Phase 4 — Environnement et rendu (2026-12-01)
- Assets CC0 : 13 textures, 3 modèles et un ciel HDRI de Poly Haven, herbe ambientCG (liste dans `CREDITS.md`). Import et matériaux URP par `AgentScripts/ImportAssets.cs` (masques ARM → URP, alpha du feuillage).
- `DressIsland` : Terrain Unity (herbe, sous-bois, roche moussue, vase) peint par pente et altitude ; rochers moussus ; UV à l'échelle réelle ; ciel HDRI orienté sur le soleil ; soleil doré au sud-ouest ; brouillard de perspective atmosphérique ; post-traitement (ACES, bloom, couleurs, vignette) ; éclairage d'ambiance précalculé.
- Shader d'eau `KiriNoShima/Water` : couleur selon la profondeur, transparence près des rives, Fresnel, reflet du soleil et de l'île (sonde de réflexion), ombres, écume.
- `DressTrees` : arbres procéduraux (troncs et branches courbes, feuillage en cartes), cerisiers en fleurs, buissons ; textures de feuilles et de fleurs dessinées par code.
- `DressBackdrop` : montagne enneigée (ravines, limite des neiges irrégulière), falaises karstiques boisées, collines, rive lointaine.
- `DressProps` : maison détaillée (poteaux, poutres, panneaux, shōji, toits courbes), torii (kasagi courbe), lanternes Kasuga, runes, nénuphars, boutons de lotus, pierres du chemin, escalier du ponton.
- Performances : LOD de maillage générés à l'import et extraits (LOD2/LOD3), fusion des objets statiques par matériau : 3,8 M → 1,1 M triangles, 1 928 → 324 appels de rendu ; build WebGL 74 → 32 Mo (Crunch, cartes de données en 512, maillages compressés).
- Correctif WebGL : couches de terrain sans masque (limite de 16 unités de texture).
- Compteur d'images (F3 ou `?fps` dans l'adresse).

### Phase 3 — Joueur et interaction (2026-12-01)
- `FirstPersonController` : marche / course (Maj), gravité, regard souris / manette / tactile, balancement de tête, limite de l'eau (0,45 m de profondeur max.), blocage pendant l'examen.
- `GameInput` (New Input System) : ZQSD **et** WASD avec les mêmes liaisons (positions physiques), flèches, manette, entrées tactiles virtuelles.
- `PlayerInteractor` : visée au centre de l'écran (3 m), invite contextuelle adaptée au périphérique (« [E] Examiner », « (A) Ouvrir »…).
- `IInteractable`, `Interactable` (verbe + message + UnityEvent), `InspectableObject` + `InspectionController` (vue rapprochée, rotation, retour exact à la place d'origine).
- `HUD` construit par code (TextMeshPro) : réticule point → anneau doré, invite, messages, panneau d'examen, écran de pause minimal.
- `TouchControls` : joystick virtuel à gauche, glisser à droite pour regarder, boutons « Agir » et pause.
- `CursorManager` : capture de la souris au clic (Pointer Lock en WebGL), Échap → pause, détection de la perte de capture dans le navigateur.
- `EventBus`, `GamePause`, `GameSettings` (sensibilité, inversion Y dans PlayerPrefs).
- Monde : murets invisibles le long des pontons, rochers écartés des pontons, plus de collision sur les feuillages, rouleau abaissé à hauteur des yeux.
- Sondes Play mode versionnées : `AgentScripts/TestPlayer.cs`, `TestRamp.cs`, `TestDocks.cs`, `TestTouch.cs`.

### Phase 2 — Blockout de l'île (2026-12-01)
- Générateur `AgentScripts/BuildIsland.cs` (régénérable) : relief de l'île (~60 × 40 m, terre-plein de la maison), cordon de rochers, eau.
- Maison sur pilotis (engawa, toit à deux niveaux, porte coulissante au sud, marches), dépendance à l'est.
- Pontons : ouest avec abri (réveil), plate-forme sud, passerelle sud-est (évasion) ; chemin de pierres plates de la passerelle à la maison.
- Torii orienté vers la montagne (cadre de visée de l'énigme de la Terre) ; 5 lanternes reconnaissables (mousse, eau, cerisier, penchée, grand arbre) ; 4 pierres runiques ; 3 carillons ; 4 blocs pivotants ; 7 lotus.
- Arbres : 2 grands feuillus, 4 cerisiers, buisson rose de la rive est. Nénuphars.
- Décor lointain : montagne enneigée, falaises boisées, collines, rive boisée.
- Marqueurs de gameplay (`Markers/…`) : départ du joueur, runes, lotus, lanternes, carillons, blocs, porte, autel, arrivée de la barque, point de visée du torii…
- Caméra de référence au sud-sud-ouest ; scène `Island` en tête du build tant que le menu n'existe pas.

### Phase 1 — Setup (2026-12-01)
- Projet Unity 6000.6.11f1, modèle Universal 3D (URP 17.6), sans Unity Cloud ni Unity Version Control.
- Packages : Input System, Shader Graph, Cinemachine, uGUI/TextMeshPro, Unity Pipeline (pilotage par agent).
- Arborescence `Assets/_Project/` ; scènes `MainMenu` (validation), `Island`, `Ending` dans les Build Settings.
- Réglages : Force Text, Visible Meta Files ; WebGL Gzip + Decompression Fallback, Data Caching.
- Template WebGL `KiriNoShima` (chargement, plein écran, contrôles, « Cliquez pour jouer »).
- `BuildScript` : menu *Build > WebGL (GitHub Pages)* et `BuildScript.BuildWebGL()`.
- Git : `.gitignore`, `.gitattributes` (UnityYAMLMerge, Git LFS), scripts `tools/deploy-webgl.sh|.ps1`, workflow GameCI optionnel.
- Correctif WebGL : `BuildWebGL()` bascule sur WebGL avant de construire ; sinon le shader prefiltering de `Mobile_RPAsset` restait périmé et toutes les variantes ForwardLit étaient retirées (objets invisibles).
- Premier déploiement sur GitHub Pages (build de validation, 14 Mo).
