#!/usr/bin/env bash
# Lance quelques sondes Play mode, chacune dans une session neuve. Usage : bash AgentScripts/RunSome.sh TestLoop TestSpiritFox
C="--caller plugin --skill unity-pipeline --project-path C:/Claude/Unity/escape-game-unity"
cd "$(dirname "$0")/.." || exit 1
unity command editor set_auto_tick --enabled true $C >/dev/null 2>&1
for t in "$@"; do
  echo "=== $t"
  unity command editor.playmode start $C >/dev/null 2>&1
  unity command job wait --condition '{"member":"UnityEngine.Time.frameCount","op":"changed"}' --timeout 30 $C >/dev/null 2>&1
  unity command script eval --file "AgentScripts/$t.cs" $C -- --timeout 400 2>&1 | grep -v "warning CS" | grep -vE "^\s*$" | cut -c1-240
  unity command editor.playmode stop $C >/dev/null 2>&1
done
