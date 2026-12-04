"""D28 A1/A2 evidence: compares a research run with the research defaults (release of the dead, no overlay) against the same run
with --release-dead 0 --overlay 1, day by day.

Usage: python -I compare_release.py ON_DIR OFF_DIR [LABEL]
- live_hashes.csv: the live hash (GodSim.LiveHash: the state without the long dead and without the overlay stores) of every day end.
- The recorded outputs must be byte-identical: events_daily.csv, stats.csv, stats_long.csv, lineage.jsonl, population_daily.csv.
- Reproduction across released ancestors: births (lineage B records) whose mother, father or a grandparent had been released (died
  at least a day earlier) at the birth.
- Cost at days 100/200/300 for both: heap (memory.csv heap_mb, live_heap_mb), checkpoint size (gz and JSON characters), state-hash
  ms, s/day (the mean day_s of the ten days to that day).
"""
import csv, gzip, hashlib, json, os, sys

FILES = ["events_daily.csv", "stats.csv", "stats_long.csv", "lineage.jsonl", "population_daily.csv"]


def rows(p):
    with open(p, encoding="utf-8") as f:
        return list(csv.DictReader(f))


def sha(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()[:16]


def reproduction(d):
    born, died, parents = {}, {}, {}
    with open(os.path.join(d, "lineage.jsonl"), encoding="utf-8") as f:
        for line in f:
            r = json.loads(line)
            if r["k"] == "B":
                born[r["id"]] = r["t"]
                parents[r["id"]] = [x for x in (r.get("mother", 0), r.get("bio_father", 0)) if x]
            elif r["k"] == "D":
                died[r["id"]] = r["t"]
    def released(x, t):
        return x in died and died[x] + 1200 <= t
    par = grand = 0
    for c, t in born.items():
        if t <= 0:
            continue
        ps = parents.get(c, [])
        if any(released(p, t) for p in ps):
            par += 1
        elif any(released(g, t) for p in ps for g in parents.get(p, [])):
            grand += 1
    return len([1 for t in born.values() if t > 0]), par, grand, len(died)


def cost(d):
    mem = {int(r["day"]): r for r in rows(os.path.join(d, "memory.csv"))}
    live = {int(r["day"]): r for r in rows(os.path.join(d, "live_hashes.csv"))}
    out = {}
    for day in (100, 200, 300):
        if day not in mem:
            continue
        ds = [float(mem[x]["day_s"]) for x in range(day - 9, day + 1) if x in mem]
        ck = os.path.join(d, "checkpoints", "ckpt-t%010d.json.gz" % (day * 1200))
        gz = os.path.getsize(ck) if os.path.exists(ck) else None
        chars = None
        if gz:
            with gzip.open(ck, "rb") as f:
                chars = len(f.read())
        out[day] = dict(alive=mem[day]["alive"], npcs=mem[day]["npcs"], minds=mem[day]["minds"], heap=mem[day]["heap_mb"],
                        live_heap=mem[day].get("live_heap_mb", ""), s_day=sum(ds) / len(ds), state_ms=live[day]["state_ms"] if day in live else "",
                        gz=gz, chars=chars)
    return out


def main():
    on, off = sys.argv[1], sys.argv[2]
    label = sys.argv[3] if len(sys.argv) > 3 else os.path.basename(on.rstrip("/\\"))
    a, b = rows(os.path.join(on, "live_hashes.csv")), rows(os.path.join(off, "live_hashes.csv"))
    n = min(len(a), len(b))
    eq = sum(1 for i in range(n) if a[i]["day"] == b[i]["day"] and a[i]["live_hash"] == b[i]["live_hash"])
    first = next((a[i]["day"] for i in range(n) if a[i]["live_hash"] != b[i]["live_hash"]), None)
    sd = sum(1 for i in range(n) if a[i]["state_hash"] != b[i]["state_hash"])
    print("## %s" % label)
    print("- live hash: %d of %d day ends equal (on %d days, off %d days)%s; full state hashes differ on %d days" %
          (eq, n, len(a), len(b), "" if first is None else ", FIRST DIFFERENCE day " + first, sd))
    for f in FILES:
        pa, pb = os.path.join(on, f), os.path.join(off, f)
        if os.path.exists(pa) and os.path.exists(pb):
            x, y = sha(pa), sha(pb)
            print("- %s: %s (%s, %d bytes)" % (f, "byte-identical" if x == y else "DIFFERENT %s vs %s" % (x, y), x, os.path.getsize(pa)))
        else:
            print("- %s: missing" % f)
    births, par, grand, deaths = reproduction(on)
    print("- reproduction: %d births in the run, %d with a parent released before the birth, %d more with a released grandparent; %d deaths (D records)" % (births, par, grand, deaths))
    ca, cb = cost(on), cost(off)
    print("\n| day | run | alive | Npc rows | minds | heap MB | live heap MB | checkpoint gz MB | checkpoint JSON M chars | state hash ms | s/day (10-day mean) |")
    print("|---|---|---|---|---|---|---|---|---|---|---|")
    for day in (100, 200, 300):
        for name, c in (("release+no overlay", ca), ("old (--release-dead 0 --overlay 1)", cb)):
            if day in c:
                r = c[day]
                print("| %d | %s | %s | %s | %s | %s | %s | %s | %s | %s | %.2f |" % (day, name, r["alive"], r["npcs"], r["minds"], r["heap"], r["live_heap"],
                      "%.2f" % (r["gz"] / 1048576) if r["gz"] else "", "%.1f" % (r["chars"] / 1e6) if r["chars"] else "", r["state_ms"], r["s_day"]))
    print()


if __name__ == "__main__":
    main()
