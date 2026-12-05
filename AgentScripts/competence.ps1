# Competence benchmarks (owner D30 WP3), one screen. Builds god-train (Release) and runs `god-train competence`:
# per production chain one world with one adult (stations, raw inputs, vessel, knowledge), run twice and kept apart:
# MECHANICAL (scripted fixture through the twelve controls, brain off) and AUTONOMOUS (the heuristic person alone).
# Usage (from the repo root):
#   powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/competence.ps1 [-Chain all|agriculture,pottery,...]
#       [-Seed 900001] [-Days 0] [-Mode both|auto|mech] [-Out out/competence] [-NoBuild] [-Extra '--p3','0x80000f']
# -Days 0 = each chain's own default. -Extra passes any heuristic run option through (--p3, --food-mode, ...).
# Exit code 0 only when every selected autonomous chain passes (with -Mode mech: every mechanical chain).
# The table is also written to <Out>/competence.txt and <Out>/competence.json (the audit's input).
param(
    [string]$Chain = 'all',
    [long]$Seed = 900001,
    [int]$Days = 0,
    [ValidateSet('both', 'auto', 'mech')][string]$Mode = 'both',
    [string]$Out = 'out/competence',
    [switch]$NoBuild,
    [string[]]$Extra = @()
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $NoBuild) {
    & dotnet build (Join-Path $root 'DotNet/God.Train/God.Train.csproj') -c Release -v q -nologo | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Host 'FAIL  Release build of god-train failed'; exit 1 }
}
$exe = Join-Path $root 'DotNet/God.Train/bin/Release/net10.0/god-train.exe'
Push-Location $root
try {
    $build = (& git rev-parse --short HEAD).Trim()
    if ((& git status --porcelain --untracked-files=no) -ne $null) { $build = "$build+dirty" }
    $flat = @($Extra | ForEach-Object { $_ -split ',' } | Where-Object { $_ -ne '' }) # powershell -File passes '-Extra a,b' as one string
    $cmd = @('competence', '--chain', $Chain, '--seed', $Seed, '--days', $Days, '--mode', $Mode, '--out', $Out, '--build', $build) + $flat
    & $exe @cmd
    $code = $LASTEXITCODE
} finally { Pop-Location }
exit $code
