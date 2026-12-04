# Replay viewer (dev tool)

Watch the headless unified simulation of "God of the Island". It only reads sim state; the Unity game is untouched.

Generate a trace (from the repo root; `--js` also writes a `.js` copy so a local page can load it):

    dotnet run -c Release --project DotNet/God.Train -- trace --seed 900002 --persons 12 --days 10 --brain v3 --every 20 --js --out tools/replay-viewer/samples/trace_v3_900002.json

Options: `--seed` (>= 900000 is a held-out seed, opened with the committed thresholds file's own hash), `--persons` (12), `--days`,
`--every N` ticks per frame, `--brain untrained | fallback | v2 | v3 | v<N> | kind:<N> | <any BrainKind name>` (a heuristic kind
registered in `BrainKind` works as soon as it is merged; an unknown name lists the choices), `--designs 0|1` (default: on except v2),
`--mask 0x033`. A 10-day, 12-person run is about 0.6 MB.

Open `tools/replay-viewer/index.html` in a browser (double-click, no server, no build). It loads the sample scripts in `samples/`
automatically; use the file picker for any trace `.json`. Drag pans, wheel zooms, click a person to inspect, Space plays/pauses.
Dots are persons (colour = tribe, tick = facing, emoji = current action), dashed boxes are sites with progress, brown boxes are buildings.

Developed-world data (WP6): `static.buildings` has a faction column (scenario buildings present at tick 0 are included), `static.designNames` and
`static.wareNames` come from the catalogue and the Ware enum, `static.hqs` = [id, faction, x, z, city, area radius, done tick, city tick, city radius],
`static.roads` = [id, faction, x1, z1, x2, z2, tick], `meta.tribe_territory` = per day [day, [HQs, roads, cities] per faction], `meta.tribe_conflict`
(threats and takes per tribe), `meta.personality` ({id: [aggression, riskAversion, reciprocity, forgiveness, trust, archetype]}; archetype only with `--archetypes 1`).
Check a trace with `node tools/replay-viewer/check-trace.js <file.json>` (exit 1 on any failure).

## Long research runs (D28): History tab, era replays, person lineage

The page lists the recordings and run histories named in `LocalData/demo_2026-12-04/manifest.js` (local only, not committed) and loads each on demand. Serve the repo root over http (`python -m http.server 8766 --directory <repo>`), then open `/tools/replay-viewer/index.html`. Run everything with the frozen build that wrote the run, because a checkpoint refuses another code hash.

- **Run history** (History tab): `god-train research-export --run out/d28/wp5-b3000/runs/C2-s900002 --name c2_900002_3000d --label "3,000 days ..." --build "B2 ..." --js 1 --out LocalData/demo_2026-12-04/history/c2_900002_3000d.json`, then add `{key, file, label, build}` to `histories` in manifest.js. "Compare with" overlays a second run (dashed) on the population, made-food share and crafted-goods panels; an entry with `before: KEY` preselects that run as its like-for-like comparison. Runs from different builds keep their build in every legend.
- **Era replay** from a checkpoint: `god-train research-replay --from <run>/checkpoints/ckpt-tNNN.json.gz --days 5 --every 30 --compact 1 --max-mb 40 --out LocalData/demo_2026-12-04/eN.json`, then:
  - write the `.json.js` copy (`(window.REPLAY_TRACES=window.REPLAY_TRACES||[]).push(<json>);`);
  - run check-trace.js;
  - add `{file, lineage, label, run, from, to, build, note}` to `recordings`.
- **Era replay from day 1:** a research run has no day-0 checkpoint, so record days 1-N with `god-train trace` and the run's spec (`--seed S --brain heuristic --mask FFF --archetypes 1 --scenario developed3,stock:2 --js`). Check its final hash against a research run's `hashes.csv`.
- **Person lineage** for a recording: `god-train research-export --run <run dir> --recording eN.json --js 1 --out LocalData/demo_2026-12-04/eN.lineage.json`. The person panel then shows parents, generation, founder line, children, end and cause, the assigned archetype and the observed class.
