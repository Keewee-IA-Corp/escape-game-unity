#!/usr/bin/env bash
# Captures de l'esprit de Sora : bash AgentScripts/SoraView.sh <suffixe> [Create|Fade50]
C="--caller plugin --skill unity-pipeline --project-path C:/Claude/Unity/escape-game-unity"
S=${1:-v1}; E=${2:-Create}
unity command script run --file AgentScripts/SoraView.cs --entry SoraView.$E $C 2>&1 | grep -E "^result|error"
for v in SV_Player SV_Close; do
  unity command capture game_view --source camera --camera $v --output-path "Screenshots/sora_${v#SV_}_$S.png" $C 2>&1 | tail -1
done
unity command script run --file AgentScripts/SoraView.cs --entry SoraView.Clear $C 2>&1 | grep -E "^result|error"
