# Changelog

Format inspiré de [Keep a Changelog](https://keepachangelog.com/fr/1.1.0/).

## [Non publié]

### Phase 1 — Setup (2026-12-01)
- Projet Unity 6000.6.11f1, modèle Universal 3D (URP 17.6), sans Unity Cloud ni Unity Version Control.
- Packages : Input System, Shader Graph, Cinemachine, uGUI/TextMeshPro, Unity Pipeline (pilotage par agent).
- Arborescence `Assets/_Project/` ; scènes `MainMenu` (validation), `Island`, `Ending` dans les Build Settings.
- Réglages : Force Text, Visible Meta Files ; WebGL Gzip + Decompression Fallback, Data Caching.
- Template WebGL `KiriNoShima` (chargement, plein écran, contrôles, « Cliquez pour jouer »).
- `BuildScript` : menu *Build > WebGL (GitHub Pages)* et `BuildScript.BuildWebGL()`.
- Git : `.gitignore`, `.gitattributes` (UnityYAMLMerge, Git LFS), scripts `tools/deploy-webgl.sh|.ps1`, workflow GameCI optionnel.
- Correctif WebGL : le niveau de qualité « PC » (Forward+) est exclu de WebGL ; sans cela URP retirait toutes les variantes ForwardLit et les objets étaient invisibles.
- Premier déploiement sur GitHub Pages (build de validation, 14 Mo).
