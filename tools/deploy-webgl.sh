#!/usr/bin/env bash
# Build WebGL puis publication sur la branche gh-pages (GitHub Pages).
#
# Usage : tools/deploy-webgl.sh [--skip-build] [--no-push]
#   --skip-build : publie le contenu actuel de Builds/WebGL sans relancer Unity
#   --no-push    : prépare le commit gh-pages sans le pousser
#
# - Si un éditeur Unity a déjà le projet ouvert, le build passe par lui (CLI `unity` + package Pipeline).
# - Sinon, Unity est lancé en batchmode (variable UNITY_EXE, ou `unity editors path 6000.6.11f1`).
# - Ne pousse QUE la branche gh-pages, jamais en --force.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

SKIP_BUILD=0; PUSH=1
for a in "$@"; do
  case "$a" in
    --skip-build) SKIP_BUILD=1 ;;
    --no-push) PUSH=0 ;;
    *) echo "Option inconnue : $a" >&2; exit 2 ;;
  esac
done

UNITY_VERSION="6000.6.11f1"
BUILD_DIR="Builds/WebGL"
DEPLOY_DIR=".deploy/gh-pages"
LOG="Builds/build.log"
CLI_FLAGS=(--caller plugin --skill unity-pipeline --project-path "$ROOT")

# ---------- 1. Build ----------
if [ "$SKIP_BUILD" -eq 0 ]; then
  mkdir -p Builds
  if command -v unity >/dev/null && unity status 2>/dev/null | grep -qi "ready.*$(basename "$ROOT")"; then
    echo "==> Éditeur ouvert détecté : build via l'éditeur (peut prendre plusieurs minutes)"
    # --detach : le build bloque le thread principal de l'éditeur ; on attend ensuite le job.
    # Le « -- --timeout » est le délai de la commande elle-même (et non celui du CLI).
    JOB=$(unity command script run --detach --file AgentScripts/RunWebGLBuild.cs \
          --entry RunWebGLBuild.Go "${CLI_FLAGS[@]}" --format json -- --timeout 3000 \
          | sed -n 's/.*"jobId" *: *"\([^"]*\)".*/\1/p' | head -1)
    [ -n "$JOB" ] || { echo "Impossible de lancer le build dans l'éditeur." >&2; exit 1; }
    RESULT=$(unity job wait "$JOB" --timeout 0 --project-path "$ROOT" --format json 2>&1 || true)
    echo "$RESULT" | tail -5
    echo "$RESULT" | grep -q "BUILD_OK" || { echo "Build échoué (voir la console Unity)." >&2; exit 1; }
  else
    UNITY_EXE="${UNITY_EXE:-$(unity editors path "$UNITY_VERSION" 2>/dev/null || true)}"
    [ -x "$UNITY_EXE" ] || { echo "Unity $UNITY_VERSION introuvable (définir UNITY_EXE)." >&2; exit 1; }
    echo "==> Build batchmode : $UNITY_EXE"
    "$UNITY_EXE" -batchmode -quit -projectPath "$ROOT" -buildTarget WebGL \
      -executeMethod BuildScript.BuildWebGL -logFile "$LOG"
  fi
fi

[ -f "$BUILD_DIR/index.html" ] || { echo "Pas de build dans $BUILD_DIR." >&2; exit 1; }

# Garde-fous de taille (limites GitHub)
BIG=$(find "$BUILD_DIR" -type f -size +95M || true)
[ -z "$BIG" ] || { echo "Fichier(s) > 95 Mo, refusé par GitHub :" >&2; echo "$BIG" >&2; exit 1; }
echo "==> Taille du build : $(du -sh "$BUILD_DIR" | cut -f1)"

# ---------- 2. Worktree gh-pages ----------
git fetch origin gh-pages 2>/dev/null || true
if [ ! -d "$DEPLOY_DIR/.git" ] && [ ! -f "$DEPLOY_DIR/.git" ]; then
  rm -rf "$DEPLOY_DIR"
  if git show-ref --verify --quiet refs/remotes/origin/gh-pages; then
    git worktree add -B gh-pages "$DEPLOY_DIR" origin/gh-pages
  elif git show-ref --verify --quiet refs/heads/gh-pages; then
    git worktree add "$DEPLOY_DIR" gh-pages
  else
    echo "==> Création de la branche orpheline gh-pages"
    git worktree add --detach "$DEPLOY_DIR"
    (cd "$DEPLOY_DIR" && git checkout --orphan gh-pages && git rm -rfq . >/dev/null 2>&1 || true)
  fi
fi

# ---------- 3. Copie du build ----------
( cd "$DEPLOY_DIR" && find . -mindepth 1 -maxdepth 1 ! -name .git -exec rm -rf {} + )
cp -R "$BUILD_DIR"/. "$DEPLOY_DIR"/
touch "$DEPLOY_DIR/.nojekyll"
# GitHub Pages ne sert pas les fichiers LFS : on désactive LFS sur cette branche.
printf '* -filter text=auto\n*.unityweb -text binary\n*.wasm -text binary\n*.data -text binary\n*.gz -text binary\n' > "$DEPLOY_DIR/.gitattributes"

VERSION=$(sed -n 's/^ *bundleVersion: *//p' ProjectSettings/ProjectSettings.asset | head -1)
SRC=$(git rev-parse --short HEAD)

cd "$DEPLOY_DIR"
git add -A
if git diff --cached --quiet; then
  echo "==> Rien de nouveau à publier."
else
  git commit -q -m "deploy: WebGL v${VERSION} (source ${SRC})"
  echo "==> Commit gh-pages : $(git rev-parse --short HEAD)"
fi

if [ "$PUSH" -eq 1 ]; then
  git push origin gh-pages
  echo "==> Publié : https://keewee-ia-corp.github.io/escape-game-unity/"
fi
