#!/usr/bin/env bash
# Captures de contrôle de la maison : bash AgentScripts/HouseView.sh <suffixe> [vues…]
C="--caller plugin --skill unity-pipeline --project-path C:/Claude/Unity/escape-game-unity"
S=${1:-v1}; shift
VIEWS=${*:-"HV_Front HV_Gate HV_Room HV_Chest HV_Crates HV_Shelves HV_Fountain"}
unity command script run --file AgentScripts/HouseView.cs --entry HouseView.Create $C 2>&1 | grep -E "^result|error"
for v in $VIEWS; do
  unity command capture game_view --source camera --camera $v --output-path "Screenshots/house_${v#HV_}_$S.png" $C 2>&1 | tail -1
done
unity command script run --file AgentScripts/HouseView.cs --entry HouseView.Clear $C 2>&1 | grep -E "^result|error"
