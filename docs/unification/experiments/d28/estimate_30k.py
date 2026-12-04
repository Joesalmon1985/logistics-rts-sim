"""D28 batch 3: 30,000-day estimates from a `d28-bench.ps1 -Set final` summary.csv.

Usage: python -I estimate_30k.py SUMMARY_CSV OUT_MD [--lifespan-days 60] [--gz-ratio 0.045]

Method (research configuration: --release-dead 1 --overlay 0):
- Living cost: the steady s/day, live heap at the end, state-hash ms and save size of the pXXXrel runs (L living people).
- History cost: the h72pad{0,100000,300000} runs hold the same living world plus K tombstones (released dead). A least-squares
  line over K gives the cost of one tombstone: s/day, heap MB, hash ms and save characters.
- Ever-lived after D days at a steady L: E = L * D / lifespan (each living person is replaced once per lifespan).
- Wall time over D days: sum over days of (s/day(L) + slope_s * E(d)) = D * s/day(L) + slope_s * E(D) / 2 * D.
- Heap, hash time and checkpoint size at day D: living value + slope * E(D). Checkpoints are gzip JSON: size = characters * gz ratio
  (default 0.045, measured on the 300-day evidence checkpoints with release; --gz-ratio overrides).
One process, one core; the numbers are only as good as the bench (an idle machine).
"""
import csv
import sys


def main():
    args = sys.argv[1:]
    if len(args) < 2:
        print(__doc__)
        return 2
    src, out = args[0], args[1]
    life = 60.0
    gz = 0.045  # measured: the 300-day evidence checkpoints with release (developed3 0.045, wilderness 0.045, C3 0.055)
    if "--lifespan-days" in args:
        life = float(args[args.index("--lifespan-days") + 1])
    if "--gz-ratio" in args:
        gz = float(args[args.index("--gz-ratio") + 1])
    rows = {}
    with open(src, encoding="utf-8-sig") as f:
        for r in csv.DictReader(f):
            if r["mode"] == "minimal":
                rows[r["label"]] = r

    def num(r, k):
        try:
            return float(r[k])
        except (KeyError, ValueError, TypeError):
            return float("nan")

    pads = []
    for k in (0, 100000, 300000):
        r = rows.get("h72pad%d" % k)
        if r:
            pads.append((k, num(r, "steady_s_per_day"), num(r, "live_heap_end_mb"), num(r, "hash_ms"), num(r, "save_mchars") * 1e6))
    if len(pads) < 2:
        print("estimate_30k: no h72pad runs in", src)
        return 1

    def slope(i):
        n = len(pads)
        mx = sum(p[0] for p in pads) / n
        my = sum(p[i] for p in pads) / n
        sxx = sum((p[0] - mx) ** 2 for p in pads)
        return sum((p[0] - mx) * (p[i] - my) for p in pads) / sxx

    s_t, heap_t, hash_t, chars_t = slope(1), slope(2), slope(3), slope(4)
    D = 30000
    lines = ["# 30,000-day estimates (research configuration: --release-dead 1 --overlay 0)", "",
             "Per tombstone (released dead person), from the h72pad runs: %.3g s/day, %.3g MB heap, %.3g ms state hash, %.0f save characters." % (s_t, heap_t, hash_t, chars_t),
             "Assumptions: a steady living population L, lifespan %.0f days (E = L x days / %.0f ever lived), checkpoint gz ratio %.3f, one core, an idle machine." % (life, life, gz), "",
             "| living L | s/day (living) | ever lived E at day 30,000 | wall time (hours) | heap at day 30,000 (GB) | state hash at day 30,000 (s) | checkpoint at day 30,000 (MB gz) |",
             "|---|---|---|---|---|---|---|"]
    for sz in ("72", "450", "600", "1200"):
        r = rows.get("p%srel" % sz)
        if not r:
            continue
        L = num(r, "alive_mean")
        sday = num(r, "steady_s_per_day")
        E = L * D / life
        hours = (D * sday + s_t * E / 2 * D) / 3600
        heap = (num(r, "live_heap_end_mb") + heap_t * E) / 1024
        hsec = (num(r, "hash_ms") + hash_t * E) / 1000
        ck = (num(r, "save_mchars") * 1e6 + chars_t * E) * gz / 1048576
        lines.append("| %s (bench mean %.0f) | %.2f | %.0f | %.0f | %.1f | %.1f | %.0f |" % (sz, L, sday, E, hours, heap, hsec, ck))
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")
    print("\n".join(lines))
    return 0


if __name__ == "__main__":
    sys.exit(main())
