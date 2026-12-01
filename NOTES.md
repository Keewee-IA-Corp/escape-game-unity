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
