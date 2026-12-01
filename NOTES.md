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
