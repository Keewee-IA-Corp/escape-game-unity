#!/usr/bin/env bash
# Régénère toute la scène Island : blockout → habillage → joueur, puis capture de la vue de référence.
# Usage : bash AgentScripts/Rebuild.sh <nom_capture>
C="--caller plugin --skill unity-pipeline --project-path C:/Claude/Unity/escape-game-unity"
unity command script run --file AgentScripts/BuildIsland.cs --entry BuildIsland.All --timeout 300 $C 2>&1 | grep -E "^result|error:|line [0-9]" | cut -c1-200
unity command script run --file AgentScripts/DressIsland.cs --entry DressIsland.All --timeout 900 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/DressTrees.cs --entry DressTrees.All --timeout 600 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/DressBackdrop.cs --entry DressBackdrop.All --timeout 600 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/DressProps.cs --entry DressProps.All --timeout 600 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/CompressMeshes.cs --entry CompressMeshes.All --timeout 300 $C 2>&1 | grep -E "^result|error:" | cut -c1-200
unity command script run --file AgentScripts/BuildPlayer.cs --entry BuildPlayer.All $C 2>&1 | grep -E "^result|error:" | cut -c1-200
unity command script run --file AgentScripts/BuildGameplay.cs --entry BuildGameplay.All --timeout 300 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/BuildPuzzles.cs --entry BuildPuzzles.All --timeout 300 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/BuildHouse.cs --entry BuildHouse.All --timeout 300 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/BuildNarrative.cs --entry BuildNarrative.All --timeout 120 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/BuildBear.cs --entry BuildBear.All --timeout 120 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/BuildFox.cs --entry BuildFox.All --timeout 120 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/BuildLanterns.cs --entry BuildLanterns.All --timeout 300 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/DressCave.cs --entry DressCave.All --timeout 300 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/DressExtras.cs --entry DressExtras.All --timeout 300 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/BuildUnderwater.cs --entry BuildUnderwater.All --timeout 600 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/BuildAudio.cs --entry BuildAudio.All --timeout 300 $C 2>&1 | grep -E "^result|error:|Exception|line [0-9]" | cut -c1-300
unity command script run --file AgentScripts/BakeLighting.cs --entry BakeLighting.All --timeout 600 $C 2>&1 | grep -E "^result|error:" | cut -c1-200
if [ -n "$1" ]; then
  unity command script run --file AgentScripts/RefCapture.cs --entry RefCapture.Create $C >/dev/null 2>&1
  unity command script eval --file AgentScripts/WaitShaders.cs $C -- --timeout 180 >/dev/null 2>&1
  unity command capture game_view --source camera --camera Probe_Ref --output-path "Screenshots/$1.png" $C 2>&1 | tail -1
  unity command script run --file AgentScripts/RefCapture.cs --entry RefCapture.Clear $C >/dev/null 2>&1
  unity command script eval --file AgentScripts/SaveScenesOnly.cs $C >/dev/null 2>&1
fi
