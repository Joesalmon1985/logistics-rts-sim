# Competence benchmarks (owner D30 WP3), one screen. Builds god-train (Release) and runs `god-train competence`:
# per production chain one world with one adult (stations, raw inputs, vessel, knowledge), run twice and kept apart:
# MECHANICAL (scripted fixture through the twelve controls, brain off) and AUTONOMOUS (the heuristic person alone).
# Usage (from the repo root):
#   powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/competence.ps1 [-Chain all|agriculture,pottery,...]
#       [-Seed 900001] [-Seeds 900001,900002,900003] [-Days 0] [-Mode both|auto|mech] [-Out out/competence] [-NoBuild] [-Extra '--p3','0x80000f']
#   ... -Tier community [-Sizes 3,6,9,15] [-Grow]   (each world paired with its forage-only control, arm F)
#   ... -Tier settlement [-Worlds one,two,three]
#   ... -Chain stations   (WP6: one family per station, every recipe a link; written to competence_stations.*)
# Community and settlement: 12 days by default (two crop-to-food cycles); the same runs at day 4 are printed as the investment phase.
# The WP6 row audit reads every <Out>/competence*.json: god-train row-status (regenerates docs/unification/catalogue/ROW_STATUS.*).
# -Days 0 = each chain's own default. -Extra passes any heuristic run option through (--p3, --food-mode, ...).
# Exit code 0 only when every selected autonomous chain passes (with -Mode mech: every mechanical chain); community and settlement:
# when every world passes its criteria.
# The table is also written to <Out>/competence.txt and <Out>/competence.json (the audit's input); the other tiers to
# <Out>/competence_<tier>.txt and .json.
param(
    [ValidateSet('individual', 'community', 'settlement')][string]$Tier = 'individual',
    [string]$Chain = 'all',
    [string]$Seeds = '',
    [string]$Sizes = '',
    [string]$Worlds = '',
    [switch]$Grow,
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
    $cmd = @('competence', '--tier', $Tier, '--chain', $Chain, '--seed', $Seed, '--days', $Days, '--mode', $Mode, '--out', $Out, '--build', $build)
    if ($Seeds -ne '') { $cmd += @('--seeds', $Seeds) }
    if ($Sizes -ne '') { $cmd += @('--sizes', $Sizes) }
    if ($Worlds -ne '') { $cmd += @('--worlds', $Worlds) }
    if ($Grow) { $cmd += @('--grow', '1') }
    $cmd += $flat
    & $exe @cmd
    $code = $LASTEXITCODE
} finally { Pop-Location }
exit $code
