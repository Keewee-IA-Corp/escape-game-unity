#!/usr/bin/env bash
# Lance toutes les sondes Play mode, chacune dans une session neuve, puis une partie complète.
# Prérequis : éditeur Unity ouvert sur le projet, paquet Pipeline installé.
# Usage : bash AgentScripts/RunAllTests.sh ["Earth,Wind,Water,Fire;random"]
C="--caller plugin --skill unity-pipeline --project-path C:/Claude/Unity/escape-game-unity"
cd "$(dirname "$0")/.." || exit 1
unity command editor set_auto_tick --enabled true $C >/dev/null 2>&1
cur=$(unity command console status $C 2>&1 | grep -oE "cursor: [0-9]+" | grep -oE "[0-9]+")

run() {  # $1 = sonde, $2 = délai max (s)
  echo "=== $1"
  unity command editor.playmode start $C >/dev/null 2>&1
  unity command job wait --condition '{"member":"UnityEngine.Time.frameCount","op":"changed"}' --timeout 30 $C >/dev/null 2>&1
  unity command script eval --file "AgentScripts/$1.cs" $C -- --timeout "$2" 2>&1 | grep -v "warning CS" | grep -vE "^\s*$" | cut -c1-240
  unity command editor.playmode stop $C >/dev/null 2>&1
}

for t in TestPlayer TestRamp TestPath TestHill TestDocks TestLoop TestPuzzles TestGust TestTouch TestBear TestFox TestSpiritFox TestWater TestPerfTuner TestEnding TestAudio; do run "$t" 300; done

# Partie complète (ordre des runes et codes aléatoires en paramètre)
saved=$(cat AgentScripts/fullrun.order 2>/dev/null)
[ -n "$1" ] && echo "$1" > AgentScripts/fullrun.order
run TestFullRun 600
[ -n "$1" ] && echo "$saved" > AgentScripts/fullrun.order

echo "=== Console (avertissements et erreurs depuis le début)"
unity command console get --since "$cur" --level warning $C 2>&1 | grep -oE '"message":"[^"]{0,200}' | grep -v urtshader | sort | uniq -c
unity command editor set_auto_tick --enabled false $C >/dev/null 2>&1
