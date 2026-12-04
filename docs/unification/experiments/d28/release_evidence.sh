#!/bin/bash
# D28 A1/A2 evidence on the final binary: research defaults (release + no overlay) vs --release-dead 0 --overlay 1,
# 300 days x developed3/wilderness/C3, seed 900001; at most 3 research processes of this worktree at once (counting any still running).
cd "$(dirname "$0")/../../../.."  # the repo root
X=out/d28/rel2/bin/god-train.exe  # a frozen copy of DotNet/God.Train/bin/Release/net10.0
COMMON="--seed 900001 --days 300 --checkpoint-every 100 --keep 3 --stats-every 10 --live-hash-every 1 --live-every 100 --quiet 1"
mine() { ps -ef | grep "wt-lrs-d28-perf" | grep "god-train.exe research " | grep -v grep | wc -l; }
for job in developed3:def developed3:old wilderness:def wilderness:old C3:def C3:old; do
  sc=${job%%:*}; mode=${job##*:}
  extra=""; [ $mode = old ] && extra="--release-dead 0 --overlay 1"
  while [ "$(mine)" -ge 3 ]; do sleep 15; done
  echo "$(date +%T) start $sc-$mode"
  $X research --preset $sc $COMMON $extra --out out/d28/rel2/$sc-$mode > out/d28/rel2/$sc-$mode.log 2>&1 &
  sleep 5
done
wait
while [ "$(mine)" -gt 0 ]; do sleep 15; done
echo "$(date +%T) done"
