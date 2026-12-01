# Build WebGL puis publication sur la branche gh-pages (GitHub Pages) — version Windows.
#
# Usage : powershell -ExecutionPolicy Bypass -File tools\deploy-webgl.ps1 [-SkipBuild] [-NoPush]
#
# Pour garder une seule logique de déploiement, ce script délègue à tools/deploy-webgl.sh
# via le Bash livré avec Git for Windows (toujours présent puisque Git est requis).
param(
    [switch]$SkipBuild,
    [switch]$NoPush
)
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$gitExe = (Get-Command git -ErrorAction Stop).Source
# git.exe est dans <Git>\cmd ou <Git>\mingw64\bin ; bash.exe est dans <Git>\bin
$gitRoot = Split-Path -Parent (Split-Path -Parent $gitExe)
$bash = Join-Path $gitRoot 'bin\bash.exe'
if (-not (Test-Path $bash)) { $bash = Join-Path (Split-Path -Parent $gitRoot) 'bin\bash.exe' }
if (-not (Test-Path $bash)) { throw "bash.exe de Git for Windows introuvable." }

$args2 = @()
if ($SkipBuild) { $args2 += '--skip-build' }
if ($NoPush) { $args2 += '--no-push' }

Push-Location $root
try {
    & $bash 'tools/deploy-webgl.sh' @args2
    if ($LASTEXITCODE -ne 0) { throw "Déploiement échoué (code $LASTEXITCODE)." }
}
finally {
    Pop-Location
}
