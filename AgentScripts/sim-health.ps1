# Simulation health: one command, one screen. Builds god-train (Release) and runs `god-train health`:
# determinism, save/load continuation, exactness cross-checks, release of the dead vs retained, invariants at every day end,
# and the vital signs of a 10-day developed3 run. Every check compares runs of this build against each other (no pinned hash).
# Usage (from the repo root):
#   powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/sim-health.ps1 [-Out out/health] [-Size normal|tiny] [-NoBuild]
# Exit code 0 only if every check passes; the table is also written to <Out>/health.md and <Out>/health.json.
param(
    [string]$Out = 'out/health',
    [ValidateSet('normal', 'tiny')][string]$Size = 'normal',
    [switch]$NoBuild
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
    & $exe health --out $Out --size $Size | Where-Object { $_ -notmatch '^health: ' }
    $code = $LASTEXITCODE
} finally { Pop-Location }
exit $code
