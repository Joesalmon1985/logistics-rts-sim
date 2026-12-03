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
