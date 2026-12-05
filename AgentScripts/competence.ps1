# Competence benchmarks (owner D30 WP3), one screen. Builds god-train (Release) and runs `god-train competence`:
# per production chain one world with one adult (stations, raw inputs, vessel, knowledge), run twice and kept apart:
# MECHANICAL (scripted fixture through the twelve controls, brain off) and AUTONOMOUS (the heuristic person alone).
# Usage (from the repo root):
#   powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/competence.ps1 [-Chain all|agriculture,pottery,...]
#       [-Seed 900001] [-Seeds 900001,900002,900003] [-Days 0] [-Mode both|auto|mech] [-Out out/competence] [-NoBuild] [-Extra '--p3','0x80000f']
#   ... -Tier community [-Sizes 3,6,9,15] [-Grow]   (each world paired with its forage-only control, arm F)
#   ... -Tier settlement [-Worlds one,two,three]
#   ... -Chain stations   (WP6: one family per station, every recipe a link; written to competence_stations.*)
#   ... -Tier wp5 -Scenario list|developed|wilderness|agri|metal|construction|exchange|investment|acquisition|consequences|generations
#       [-Days N] [-Seeds 900001,900002,900003] [-Policy both|reference|legacy]
#       (WP5 integrated scenarios: smoke days by default (2-4), -Days to extend; prints each scenario's fixed "demonstrated" criterion
#       and PASS/FAIL per seed for each policy; autonomous evidence only, never pooled with the mechanical fixtures; written to
#       <Out>/wp5_<scenario>.txt and .json. World keys agri = one plus farms:2, metal = world one's build (with the charcoal kiln); metal seeds by forward search.
#       The investment arm without recipes is --know-every 1000000000: --know-every 0 gives everybody every recipe.)
#   god-train heuristic ... --community-obs 1 and god-train research ... --community-obs 1 [--era-days 100] attach the same observer
#       (read-only; the same state hashes), founders split from the later-born; research writes community_eras.jsonl.
# Community and settlement: 12 days by default (two crop-to-food cycles); the same runs at day 4 are printed as the investment phase.
# The WP6 row audit reads every <Out>/competence*.json: god-train row-status (regenerates docs/unification/catalogue/ROW_STATUS.*).
# -Days 0 = each chain's own default. -Extra passes any heuristic run option through (--p3, --food-mode, ...).
# Exit code 0 only when every selected autonomous chain passes (with -Mode mech: every mechanical chain); community and settlement:
# when every world passes its criteria.
# The table is also written to <Out>/competence.txt and <Out>/competence.json (the audit's input); the other tiers to
# <Out>/competence_<tier>.txt and .json.
param(
    [ValidateSet('individual', 'community', 'settlement', 'wp5')][string]$Tier = 'individual',
    [string]$Scenario = 'list',
    [ValidateSet('both', 'reference', 'legacy')][string]$Policy = 'both',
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
    if ($Tier -eq 'wp5') {
        $cmd = @('competence', '--tier', 'wp5', '--scenario', $Scenario, '--days', $Days, '--policy', $Policy, '--out', $Out, '--build', $build)
        if ($Seeds -ne '') { $cmd += @('--seeds', $Seeds) }
    } else {
        $cmd = @('competence', '--tier', $Tier, '--chain', $Chain, '--seed', $Seed, '--days', $Days, '--mode', $Mode, '--out', $Out, '--build', $build)
        if ($Seeds -ne '') { $cmd += @('--seeds', $Seeds) }
    }
    if ($Sizes -ne '') { $cmd += @('--sizes', $Sizes) }
    if ($Worlds -ne '') { $cmd += @('--worlds', $Worlds) }
    if ($Grow) { $cmd += @('--grow', '1') }
    $cmd += $flat
    & $exe @cmd
    $code = $LASTEXITCODE
} finally { Pop-Location }
exit $code
