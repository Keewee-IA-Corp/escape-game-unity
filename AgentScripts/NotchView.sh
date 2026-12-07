#!/usr/bin/env bash
# Captures de l'affaissement du talus face au ponton de fin : Screenshots/notch_{dock,side,top}.png
C="--caller plugin --skill unity-pipeline --project-path C:/Claude/Unity/escape-game-unity"
cd "$(dirname "$0")/.." || exit 1
unity command script run --file AgentScripts/NotchView.cs --entry NotchView.Create $C >/dev/null 2>&1
for v in Dock Side Top Stone; do unity command capture game_view --source camera --camera NotchCam_$v --output-path "Screenshots/notch_${v,,}$1.png" $C 2>&1 | grep -c savedPath; done
unity command script run --file AgentScripts/NotchView.cs --entry NotchView.Clear $C >/dev/null 2>&1
