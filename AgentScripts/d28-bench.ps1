# D28 WP1: the performance baseline matrix of `god-train bench`, one process at a time (never parallel).
# Usage (from the repo root):
#   powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/d28-bench.ps1 -Set baseline [-Out out/d28/baseline] [-NoBuild]
# Sets: smoke (seconds), baseline (sizes x modes), variance (seeds 900002/900003 + repeats), memory (30/120-day growth), summary (CSV only),
#   final (D28 batch 3, the lead's formal rerun on an idle machine: minimal at all six sizes; the research configuration
#   --release-dead 1 --overlay 0 at 72/450/600/1200; the history probe: p72 research configuration with 0/100k/300k padded
#   tombstones; then docs/unification/experiments/d28/estimate_30k.py writes estimate_30k.md from summary.csv).
# Each run writes one JSON (see DotNet/God.Train/Bench/BenchCommand.cs); the set ends with summary.csv and phases.csv in -Out.
# Run nothing else CPU-heavy meanwhile: the numbers are wall-clock throughput.
param(
    [ValidateSet('smoke', 'baseline', 'variance', 'memory', 'summary', 'final')][string]$Set = 'smoke',
    [string]$Out = '',
    [switch]$NoBuild
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($Out -eq '') { $Out = Join-Path $root ("out/d28/" + $Set) }
New-Item -ItemType Directory -Force $Out | Out-Null
$exe = Join-Path $root 'DotNet/God.Train/bin/Release/net10.0/god-train.exe'
if (-not $NoBuild -and $Set -ne 'summary') {
    & dotnet build (Join-Path $root 'DotNet/God.Train/God.Train.csproj') -c Release -v q -nologo | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'Release build failed' }
}

# population handles (nominal size -> god-train options); actual living counts are in each JSON
$sizes = [ordered]@{
    '12'   = @('--tribes', '1')
    '72'   = @('--tribes', '6')
    '225'  = @('--scenario', 'developed3,stock:2')
    '450'  = @('--scenario', 'developed,stock:2')
    '600'  = @('--scenario', 'developed,stock:2,founders:20')
    '1200' = @('--scenario', 'developed,stock:2,founders:40')
}
$days = @{ '12' = 10; '72' = 10; '225' = 5; '450' = 4; '600' = 3; '1200' = 2 }

function Invoke-Bench([string]$label, [string]$mode, [string]$size, [int]$d, [long]$seed, [string[]]$extra) {
    $json = Join-Path $Out ("{0}_{1}_s{2}.json" -f $label, $mode, $seed)
    $args2 = @('bench', '--mode', $mode, '--seed', "$seed", '--days', "$d", '--label', $label, '--json', $json) + $sizes[$size] + $extra
    Write-Host ("[{0}] god-train {1}" -f (Get-Date -Format 'HH:mm:ss'), ($args2 -join ' '))
    & $exe @args2 | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "bench failed: $label $mode" }
}

switch ($Set) {
    'smoke' {
        Invoke-Bench 'p12' 'minimal' '12' 1 900001 @()
        Invoke-Bench 'p12' 'probe' '12' 1 900001 @()
    }
    'baseline' {
        foreach ($sz in $sizes.Keys) {
            foreach ($mode in @('minimal', 'probe', 'observers', 'full')) { Invoke-Bench ("p" + $sz) $mode $sz $days[$sz] 900001 @() }
            if ([int]$sz -le 450) { foreach ($mode in @('record-bare', 'record')) { Invoke-Bench ("p" + $sz) $mode $sz $days[$sz] 900001 @() } }
        }
    }
    'variance' {
        foreach ($sz in @('12', '72', '225')) { foreach ($sd in @(900002, 900003)) { Invoke-Bench ("p" + $sz) 'minimal' $sz $days[$sz] $sd @() } }
        foreach ($sz in @('72', '450')) { Invoke-Bench ("p" + $sz + "r2") 'minimal' $sz $days[$sz] 900001 @() } # run-to-run repeat of the same seed
    }
    'final' {
        foreach ($sz in $sizes.Keys) { Invoke-Bench ("p" + $sz) 'minimal' $sz $days[$sz] 900001 @() }
        foreach ($sz in @('72', '450', '600', '1200')) { Invoke-Bench ("p" + $sz + "rel") 'minimal' $sz $days[$sz] 900001 @('--release-dead', '1', '--overlay', '0') }
        foreach ($k in @(0, 100000, 300000)) { Invoke-Bench ("h72pad" + $k) 'minimal' '72' 3 900001 @('--release-dead', '1', '--overlay', '0', '--pad-tombs', "$k") }
    }
    'memory' {
        Invoke-Bench 'm72' 'minimal' '72' 120 900001 @('--live-every', '10')
        Invoke-Bench 'm450' 'minimal' '450' 30 900001 @('--live-every', '5')
    }
}

# ---- summary CSVs over every JSON in -Out ----
$rows = @(); $phases = @()
foreach ($f in Get-ChildItem $Out -Filter '*.json' | Sort-Object Name) {
    $j = Get-Content $f.FullName -Raw | ConvertFrom-Json
    $s = $j.summary
    $rows += [pscustomobject]@{
        label = $j.label; mode = $j.mode; seed = $j.seed; days = $j.days; scenario = $j.scenario
        alive_start = $s.alive_start; alive_end = $s.alive_end; alive_mean = $s.alive_mean
        ticks_per_s = $s.ticks_per_s; steady_ticks_per_s = $s.steady_ticks_per_s; person_ticks_per_s = $s.person_ticks_per_s
        s_per_day = $s.s_per_day; steady_s_per_day = $s.steady_s_per_day; us_per_person_tick = $s.us_per_person_tick
        cpu_cores_used = $s.cpu_cores_used; alloc_mb_per_day = $s.alloc_mb_per_day; alloc_b_per_person_tick = $s.alloc_bytes_per_person_tick
        gc0 = $s.gc0; gc1 = $s.gc1; gc2 = $s.gc2; gc_pause_ms = $s.gc_pause_ms
        live_heap_start_mb = $s.live_heap_start_mb; live_heap_end_mb = $j.live_heap_end_mb; peak_ws_mb = $s.peak_working_set_mb
        hash_ms = $j.hash_ms; save_ms = $j.save_load.save_ms; load_ms = $j.save_load.load_ms; save_mchars = if ($j.save_load) { [math]::Round($j.save_load.save_chars / 1e6, 2) } else { '' }
        loaded_equal = $j.save_load.loaded_hash_equal; in_loop_hash_s = $j.in_loop_hash_seconds; observer_report_s = $j.observer_report_seconds
        trace_mb = if ($j.trace_bytes) { [math]::Round($j.trace_bytes / 1e6, 1) } else { '' }
        final_hash = $j.final_hash; heuristic_run_hash = $j.heuristic_run_hash
    }
    if ($j.phases) {
        foreach ($p in $j.phases.rows) { $phases += [pscustomobject]@{ label = $j.label; seed = $j.seed; alive_mean = $s.alive_mean; phase = $p.phase; name = $p.name; seconds = $p.seconds; share = $p.share; calls = $p.calls; us_per_call = $p.us_per_call; alloc_mb = $p.alloc_mb; alloc_b_per_call = $p.alloc_b_per_call } }
    }
}
$rows | Export-Csv -NoTypeInformation -Encoding UTF8 (Join-Path $Out 'summary.csv')
if ($phases.Count -gt 0) { $phases | Export-Csv -NoTypeInformation -Encoding UTF8 (Join-Path $Out 'phases.csv') }
Write-Host ("summary: {0} runs -> {1}" -f $rows.Count, (Join-Path $Out 'summary.csv'))
if ($Set -eq 'final') {
    & python -I (Join-Path $root 'docs/unification/experiments/d28/estimate_30k.py') (Join-Path $Out 'summary.csv') (Join-Path $Out 'estimate_30k.md') | Out-Host
}
