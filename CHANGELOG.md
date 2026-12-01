# Changelog

Format inspiré de [Keep a Changelog](https://keepachangelog.com/fr/1.1.0/).

## [Non publié]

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
