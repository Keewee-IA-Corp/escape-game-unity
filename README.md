# Kiri no Shima — 霧の島 (L'Île du Brouillard)

![Capture du jeu](docs/media/screenshot.png)

## [▶ Jouer dans le navigateur](https://keewee-ia-corp.github.io/escape-game-unity/)

Escape game 3D à la première personne, dans un Japon traditionnel onirique. Vous vous réveillez sur une petite île cernée par un brouillard surnaturel : réveillez les quatre pierres runiques des éléments, ouvrez la maison de Sora, l'esprit gardien, et invoquez la barque qui vous ramènera.

> État : **v1.0.0 publiée** — jouable dans le navigateur ; version Windows dans les [releases](https://github.com/Keewee-IA-Corp/escape-game-unity/releases).

## Contrôles

| Action | Clavier / souris | Manette | Mobile |
|---|---|---|---|
| Se déplacer | ZQSD, WASD ou flèches | stick gauche | joystick à gauche |
| Regarder | souris | stick droit | glisser à droite |
| Interagir | E / clic | A | bouton à l'écran |
| Carnet | Tab ou J | Select | bouton 帳 |
| Indice (Sora) | H | Y | bouton ? |
| Pause | Échap | Start | bouton à l'écran |

## Ouvrir le projet

- **Unity 6000.6.11f1** avec le module *Web Build Support* (URP 17.6).
- Cloner avec Git LFS : `git lfs install` puis `git clone https://github.com/Keewee-IA-Corp/escape-game-unity.git`.
- Ouvrir le dossier avec Unity Hub (ou `unity open .`). Scène principale : `Assets/_Project/Scenes/Island.unity` (le menu principal s'affiche par-dessus l'île).

## Traduire

Tous les textes du jeu sont dans `Assets/_Project/Data/Resources/Localization.txt` (colonnes séparées par des tabulations : clé, français, anglais ; s'ouvre dans un tableur). Le fichier est généré par `AgentScripts/tools/make_localization.py`.

## Tester

Éditeur ouvert : `bash AgentScripts/RunAllTests.sh "Earth,Wind,Water,Fire;random"` lance toutes les sondes Play mode puis une partie complète (menu → 4 runes dans l'ordre donné → sauvegarde et « Continuer » → maison → barque → écran de fin). Compteur d'images : touche F3 ou `?fps` dans l'adresse.

## Construire

- Dans l'éditeur : menu **Build > WebGL (GitHub Pages)** → `Builds/WebGL/`.
- En ligne de commande (éditeur fermé) :
  ```bash
  Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod BuildScript.BuildWebGL -logFile Builds/build.log
  ```
- Réglages WebGL : compression **Gzip + Decompression Fallback** (indispensable sur GitHub Pages), Data Caching, template `Assets/WebGLTemplates/KiriNoShima/`.

## Déployer sur GitHub Pages

```bash
tools/deploy-webgl.sh            # build + publication sur la branche gh-pages
tools/deploy-webgl.sh --skip-build
```
Sous Windows : `powershell -ExecutionPolicy Bypass -File tools\deploy-webgl.ps1`.
Le script construit le jeu (via l'éditeur ouvert s'il y en a un, sinon en batchmode), copie `Builds/WebGL/` dans un worktree de la branche `gh-pages`, ajoute `.nojekyll`, commite et pousse uniquement `gh-pages`.
GitHub : *Settings > Pages > Deploy from a branch*, branche `gh-pages`, dossier `/ (root)`.

Un workflow GitHub Actions (GameCI) optionnel est prêt dans `.github/workflows/deploy-webgl.yml`, désactivé par défaut.

## Documents

[PLAN.md](PLAN.md) · [CHANGELOG.md](CHANGELOG.md) · [DECISIONS.md](DECISIONS.md) · [CREDITS.md](CREDITS.md) · [NOTES.md](NOTES.md)
