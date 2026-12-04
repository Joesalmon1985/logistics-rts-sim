# The living island in Unity (live view)

Written 4 Dec 2026 (D28 E5, stages 1-4).

## Not yet seen on a screen

No one has run the windowed player yet. Every check so far ran headless (`-batchmode -nographics`) or in editor play mode, where the screenshots were taken. In your first minute, please check:

- **It starts.** From the menu, "Run the living island live" starts within a few seconds, and the island and people appear.
- **It plays.** Space plays. At 8x the people move smoothly and the HUD's `ticks / s` and the day/tick advance.
- **Births and deaths are announced.** A birth or death shows a "day N: ..." line.
- **Settlements read at island zoom.** At whole-island zoom (H) the settlements are readable.
- **The inspector opens.** Clicking a person or building opens it.
- **Speed and pause behave.** `+` up to max keeps the picture smooth. Pause stops the day counter.
- **Recordings load in the background.** "Recordings..." loads a file with a progress line, without freezing.

## What it is

A 3D window onto the unified simulation that god-train runs. There are two modes:

- **Replay** plays a recording, a `TraceFrames` JSON written by `god-train ... --trace`. Two small samples ship with the game.
- **Live** runs the real simulation inside the game: the same world setup and the same `Sim.Step` as `god-train heuristic`, with the hand-written heuristic brain. On one thread it reaches the same state hash as god-train, tick for tick.

The view never changes the simulation. In live mode the simulation runs on its own worker thread. Every 20th tick the worker hands the view a finished snapshot, and the screen only draws snapshots. This is why the picture stays smooth whatever the speed.

## Three ways to start it

1. **Menu.** On the start menu, "Watch the living island" opens the replay with a list of recordings. "Run the living island live" starts the developed world: 3 factions, 225 people. The small buttons next to it start the `wilderness` world (450 people) or the `small` world (2 tribes of 12).
2. **Replay from the command line:** `GodOfTheIsland.exe -replay [path]`. With no path it plays the shipped developed sample. Add `-replaydir DIR` to list the recordings in another folder.
3. **Live from the command line:** `GodOfTheIsland.exe -live [developed3|wilderness|small] [-seed N]`. The default is developed3 with seed 900001.

## Controls

| What | How |
|---|---|
| Select | Click a person or a building. The inspector opens on the right. |
| Camera | Wheel zooms. Right-drag pans. Middle-drag or Q/E turns. R/F tilts. WASD moves. H goes home (whole island). G follows the selected person. |
| Time | Space plays or pauses. +/- changes speed (1x to 128x, then max). `,` and `.` step one frame. The slider scrubs. |

In live mode, scrubbing pauses the run. The view can go back over the last 3,000 snapshots (about 50 days); the simulation itself only goes forward. Play then continues from where the simulation is.

## HUD numbers

- **Top line:** the world, the seed, the brain, and the number of people at the start.
- **Live simulation:** the sim day and tick, and `ticks / s`. `ticks / s` is what the simulation thread really manages; the target in brackets is what the chosen speed asks for. 1x = 60 ticks/s, and a day is 1,200 ticks (20 s at 1x). `living` is the number alive now.
- **Counts:** people alive, births and deaths so far, finished buildings, and building sites.
- **Alive per tribe**, **Markers** (the colour above a person shows what they are doing), and **Recent events**: the latest takes, stores, builds, births and deaths.
- **Bottom bar:** the day, clock time, tick, and the frame within the recording. In live mode, "(behind: sim at tick N)" appears when the view is showing an earlier moment than the simulation has reached.
- **Pop-up lines** ("day 3: #412 was born to #57", "day 4: #19 died") show births and deaths for 8 s. The same lines go to the log as `LIVEVIEW LIVE ...`.
- `view x ms, frame y ms` is the cost of drawing.

## What is shown and what is not

**Shown:**
- Terrain, forage bushes, and water points (close up only).
- People, with their action marker and what they carry.
- Buildings, under their catalogue names, and building sites with their progress.
- HQ and city areas, and roads.
- Per-person needs, personality, recent actions and events.
- Buildings and people grow with camera distance, so settlements stay readable when the whole island is in view.

**Not shown:**
- Prices, markets, stock levels inside buildings, and relationships or bonds.
- Animation beyond simple figures.
- The age or life stage of people who were present at the start.
- Sound.
- The simulation cannot be rewound: scrubbing back only replays the view's own memory.

## Measured speeds

The machine has 16 logical processors. A full test suite was running elsewhere at the same time, so treat these numbers as ±10%. Unless marked as editor play mode, they come from the built player run headless (`-batchmode -nographics`), developed3 (225 people), ticks 0-1200.

| Build | Ticks/s, developed3 | Notes |
|---|---|---|
| Stage 3: sim inside the frame budget, main thread | 89 | Before this stage. |
| Stage 4: sim on its own thread (shipped) | 140-142 | Hash 97ff838c2d0a3db6. |
| Same, after set C food physics (fe37b5e), machine at 94% CPU from other god-train runs | 74-78 | Load-bound. small 893, wilderness 84. Not comparable with the rows above. |
| Same, incremental GC off | 158-160 | About +13%. Not adopted, because a non-incremental GC can show up as frame hitches. |
| Same, API level .NET Framework instead of .NET Standard 2.1 | 136-141 | No gain. |
| IL2CPP | not measured | The IL2CPP module is not installed. |
| god-train under .NET 10, for comparison | about 240 | |

- small (24 people): 1,207 ticks/s. wilderness (450 people): 100 ticks/s.
- Editor play mode, 1920x1080: the frame rate went from 38 fps to 275-286 fps. Sim speed went from 53-63 to 78-129 ticks/s.
- Where the simulation's time goes (`-liveprobe`, developed3):

| Phase | Share |
|---|---|
| Heuristic decide | 69% |
| Perception | 14% |
| Pathfinding | 4.5% |
| Spatial index | 2.5% |
| Everything else | under 2% each |

The view's snapshots cost about 2% of the sim thread.

## Known rough edges

- At max speed the simulation runs flat out. The view follows it and may jump ahead by up to 600 ticks to keep up.
- Under Mono the developed world manages about 140 ticks/s, roughly 2.3x 1x. Higher speeds will show a target above `ticks / s`.
- Inspector data for a person shows the latest snapshot, which is up to 20 ticks old.

## Rebuild and smoke commands

Run these from the project folder. No Unity editor may be open on this folder.

```
powershell -NoProfile -ExecutionPolicy Bypass -File AgentScripts/check-game-compile.ps1
"C:\Users\joesa\UnityEditors\6000.3.28f1\Editor\Unity.exe" -batchmode -quit -projectPath . -buildTarget StandaloneWindows64 -executeMethod God.Editor.BuildWindows.RunBatch -logFile LocalData/build.log
```

The player is written to `Builds/Windows/GodOfTheIsland.exe`. (The standard build command above writes `Builds/Windows/`; the player built on 4 Dec is at `wt-lrs-d28-unity\Builds\d28-liveview\GodOfTheIsland.exe` and takes the same flags.) The smokes are headless, and each exits with 0 on OK:

```
Builds\Windows\GodOfTheIsland.exe -batchmode -nographics -live developed3 -livesmoke 1200 -logFile LocalData/smoke_dev3.log
Builds\Windows\GodOfTheIsland.exe -batchmode -nographics -live small -livesmoke 1200 -logFile LocalData/smoke_small.log
Builds\Windows\GodOfTheIsland.exe -batchmode -nographics -live wilderness -livesmoke 1200 -logFile LocalData/smoke_wild.log
Builds\Windows\GodOfTheIsland.exe -batchmode -nographics -replay -replaysmoke 600 -logFile LocalData/smoke_replay.log
```

Add `-liveprobe` to a live smoke to get the phase split. Search the logs for `LIVEVIEW LIVESMOKE OK`. The expected state hashes at tick 1200, seed 900001, after the set C food physics (unity/poc fe37b5e) are:

| World | Hash | Notes |
|---|---|---|
| developed3 | `a2ab29e805ab39b4` | Was `97ff838c2d0a3db6` before set C. |
| small | `958247753e2e9863` | |
| wilderness | `3c9307725c1628b8` | Equals god-train. |

These hashes move whenever the catalogue or the sim changes. To get the reference value, run god-train for the same world, seed 900001 and 1 day:
- `DotNet/God.Train/bin/Release/net10.0/god-train.exe heuristic --seeds 900001 --days 1` plus the world's arguments:
  - developed3: `--scenario developed3,stock:2`
  - small: `--needmask FFF --tribes 2 --persons 12`
  - wilderness: `--needmask FFF --tribes 6 --persons 75`
- Read the `900001:` entry of `determinism_hashes` in the output.
- Or run `LiveRunEquivalenceTests`, which prints both values side by side.

The .NET proof that live equals god-train:

```
dotnet test DotNet/God.Runner.Tests -c Release --filter FullyQualifiedName~LiveRunEquivalence
```
