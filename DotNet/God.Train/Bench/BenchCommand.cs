using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Heuristic;

namespace God.Train.Bench
{
    /// <summary>
    /// D28 WP1: <c>god-train bench</c>, the performance baseline harness. One run (one population, one mode, one seed) per process, so
    /// memory, GC and CPU numbers belong to that run alone; <c>AgentScripts/d28-bench.ps1</c> runs the matrix one process at a time.
    /// The world is the heuristic run of <see cref="HeuristicRun.FromArgs"/> (every option of <c>god-train heuristic</c>, scenario included).
    /// Modes, same seed and spec:
    /// <list type="bullet">
    /// <item><c>minimal</c>: the sim built exactly as <see cref="HeuristicRun.Run"/> builds it, then step and drain events; no observer.</item>
    /// <item><c>probe</c>: minimal plus the phase probe (<see cref="ISimProbe"/>): exclusive time per phase.</item>
    /// <item><c>observers</c>: <see cref="HeuristicRun.Run"/> itself with every observer on (time budget, lives).</item>
    /// <item><c>full</c>: observers plus a state hash every sim day and a save + load (hash compared) at the end.</item>
    /// <item><c>record</c>: the replay recording (<see cref="Trace.TraceExporter"/>, every 20 ticks) of the same spec.</item>
    /// </list>
    /// Every mode ends (outside its timed loop) with the cost of one state hash and one save/load. The probe never changes the state:
    /// the final hashes of minimal and probe are equal (checked by the script and reported).
    /// </summary>
    public static class BenchCommand
    {
        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            string mode = a.TryGetValue("mode", out var mv) ? mv : "minimal";
            long seed = a.TryGetValue("seed", out var sv) ? long.Parse(sv, ci) : 900001;
            int liveEvery = a.TryGetValue("live-every", out var lv) ? int.Parse(lv, ci) : 0;
            string label = a.TryGetValue("label", out var lb) ? lb : "";
            var spec = HeuristicRun.FromArgs(a, seed, "heuristic", 2);
            var res = new Dictionary<string, object>
            {
                ["label"] = label, ["mode"] = mode, ["seed"] = seed, ["days"] = spec.Days, ["scenario"] = spec.Scenario?.ToString() ?? "wilderness",
                ["tribes"] = spec.Tribes, ["per_tribe"] = spec.PerTribe, ["args"] = string.Join(" ", a.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => "--" + kv.Key + " " + kv.Value)),
                ["machine"] = Machine(),
            };
            var total = Stopwatch.StartNew();
            switch (mode)
            {
                case "minimal": case "probe": Minimal(spec, mode == "probe", liveEvery, res, a.TryGetValue("pad-tombs", out var pt) ? int.Parse(pt, ci) : 0); break;
                case "observers": case "full": Observed(spec, mode == "full", liveEvery, res); break;
                case "record": Record(spec, res, false); break;
                case "record-bare": Record(spec, res, true); break;
                default: e.WriteLine("bench: --mode minimal|probe|observers|full|record|record-bare"); return Cli.Usage;
            }
            res["process_seconds"] = Math.Round(total.Elapsed.TotalSeconds, 2);
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(res, Newtonsoft.Json.Formatting.Indented);
            if (a.TryGetValue("json", out var jf)) { var d = Path.GetDirectoryName(Path.GetFullPath(jf)); if (!string.IsNullOrEmpty(d)) Directory.CreateDirectory(d); File.WriteAllText(jf, json); }
            var sm = (Dictionary<string, object>)res["summary"];
            o.WriteLine($"bench {label} {mode}: seed {seed}, {sm["ticks"]} ticks, alive {sm["alive_start"]} -> {sm["alive_end"]} (mean {sm["alive_mean"]}), {sm["ticks_per_s"]} ticks/s, {sm["person_ticks_per_s"]} person-ticks/s, {sm["s_per_day"]} s/day, alloc {sm["alloc_mb_per_day"]} MB/day, hash {res["final_hash"]}");
            return Cli.Ok;
        }

        // ---------------- the sim exactly as HeuristicRun.Run builds it (setup part only) ----------------

        /// <summary>The run's sim before tick 1: the same calls in the same order as <see cref="HeuristicRun.Run"/> (heuristic arm).</summary>
        public static GodSim Build(HRunSpec spec)
        {
            var tuning = new SimTuning();
            HeuristicRun.ApplyTuning(spec, tuning);
            tuning.Unification.Brain.Kind = BrainKind.Heuristic;
            int factions = Math.Max(2, spec.Tribes);
            var setup = new GameSetup((ulong)spec.Seed, GameSetup.NoHuman, factions) { Population = true, StartNpcsPerFaction = spec.PerTribe, Victory = VictorySpec.SandboxOnly() };
            if (spec.LifeScale > 0) setup.LifeScale = spec.LifeScale;
            God.Train.Scenario.ScenarioBuilder.Configure(spec.Scenario, setup, spec.PerTribe);
            var sim = GodSim.Create(setup, tuning);
            var s = sim.State;
            God.Train.Scenario.ScenarioBuilder.Apply(spec.Scenario, s);
            var ids = new List<int>();
            foreach (var n in s.Population.Npcs.ToArray())
            {
                if (!Bodies.IsLivingPerson(n) || s.Unification.PersonOf(n.Id) == null) continue;
                if ((int)n.Faction < spec.Tribes || spec.Tribes >= factions) ids.Add(n.Id);
                else PopulationModule.Kill(s, new EventBuffer(), n, DeathCause.None);
            }
            ids.Sort();
            HeuristicRun.ApplyBrain(spec, s.Unification.BrainRuntime.Policy as HeuristicPolicy);
            HeuristicRun.ApplyRunConfig(spec, s); // D28 W3-5 (0: off)
            foreach (int id in ids) HeuristicRun.GrantStart(spec, s, id);
            return sim;
        }

        private static void Minimal(HRunSpec spec, bool probe, int liveEvery, Dictionary<string, object> res, int padTombs = 0)
        {
            var sim = Build(spec);
            if (padTombs > 0) res["pad_tombs"] = PadTombs(sim, padTombs);
            var timer = probe ? new PhaseTimer() : null;
            if (probe) sim.State.Probe = timer;
            var smp = new Sampler(sim, liveEvery);
            long end = (long)spec.Days * sim.State.Setup.TicksPerDay;
            var events = new List<SimEvent>(1024);
            smp.Start();
            for (long t = 0; t < end; t++)
            {
                sim.Step(1);
                events.Clear(); sim.DrainInto(events);
                smp.Tick(t);
            }
            smp.Stop();
            sim.State.Probe = null;
            Finish(sim, smp, res);
            if (timer != null) res["phases"] = timer.Report(sim, smp.LoopSeconds);
        }

        /// <summary>
        /// D28 W3-5 (item 2, history independence): adds <paramref name="k"/> tombstones before tick 1, as a run with release on would
        /// hold after many deaths: each a copy of a living founder's Npc (with its Life) and UnifiedNpc row, dead at tick 0 and
        /// released (working arrays and brain state dropped, carry emptied, no household or home), with a mind tombstone and a
        /// pedigree record. Ids lie above every id the run will use, so the living draw and decide as before. A diagnostic world
        /// (its state hash is not the plain bench's); it measures what the long dead still cost per tick, per hash, per save and in heap.
        /// </summary>
        private static Dictionary<string, object> PadTombs(GodSim sim, int k)
        {
            var s = sim.State; var p = s.Population; var u = s.Unification;
            var tmpl = p.Npcs.First(n => Bodies.IsLivingPerson(n) && n.Life != null && u.PersonOf(n.Id) != null);
            string nj = Newtonsoft.Json.JsonConvert.SerializeObject(tmpl, SaveFile.Settings), uj = Newtonsoft.Json.JsonConvert.SerializeObject(u.PersonOf(tmpl.Id), SaveFile.Settings);
            int baseId = Math.Max(p.NextNpcId, 1) + 10_000_000;
            if (u.MindTombs == null) u.MindTombs = new List<MindTomb>();
            for (int i = 0; i < k; i++)
            {
                var n = Newtonsoft.Json.JsonConvert.DeserializeObject<Npc>(nj, SaveFile.Settings);
                n.Id = baseId + i; n.Alive = false; n.DiedTick = 0; n.DeathCause = DeathCause.Starvation; n.Health = 0; n.Founder = false;
                n.Path = null; n.Drives = null; n.RewardSnap = null; n.EatenToday = null; n.DayTicks = null; n.DayDriveSum = null;
                n.RngPolicy = null; n.RngWork = null; n.RngLearn = null; n.Mind = null; n.Released = true;
                n.Carry = new ItemLot[tmpl.Carry.Length]; n.HomeHut = 0; n.SiteHut = 0; n.Household = 0; n.Action = default;
                p.Npcs.Add(n);
                var un = Newtonsoft.Json.JsonConvert.DeserializeObject<UnifiedNpc>(uj, SaveFile.Settings);
                un.Npc = n.Id; un.Brain = null; un.CarriedBy = 0; un.Equipped = 0; un.Occupying = 0; un.OccupyingSpot = 0;
                u.People.Add(un);
                u.MindTombs.Add(new MindTomb { Id = n.Id, P = new HeuristicPersonality { Aggression = 500, Preference = new int[12] } });
                p.Pedigree?.Add(new God.Sim.Population.Genetics.PedigreeRecord { Id = n.Id, BornTick = n.BornTick });
            }
            return new Dictionary<string, object> { ["count"] = k, ["template"] = tmpl.Id, ["first_id"] = baseId };
        }

        private static void Observed(HRunSpec spec, bool full, int liveEvery, Dictionary<string, object> res)
        {
            spec.TimeBudget = true; spec.Lives = true; // every observer HeuristicRun has
            Sampler smp = null; GodSim simRef = null;
            double hashSec = 0; int hashes = 0; var hashSw = new Stopwatch();
            Dictionary<string, object> save = null;
            long end = 0;
            spec.OnStart = sim => { simRef = sim; end = (long)spec.Days * sim.State.Setup.TicksPerDay; smp = new Sampler(sim, liveEvery); smp.Start(); };
            spec.AfterTick = (sim, t) =>
            {
                if (full && (t + 1) % sim.State.Setup.TicksPerDay == 0)
                {
                    hashSw.Restart(); sim.StateHash(); hashSec += hashSw.Elapsed.TotalSeconds; hashes++;
                    if (t == end - 1) save = SaveLoad(sim);
                }
                smp.Tick(t);
                if (t == end - 1) smp.Stop();
            };
            var sw = Stopwatch.StartNew();
            var r = HeuristicRun.Run(spec);
            double runSec = sw.Elapsed.TotalSeconds;
            Finish(simRef, smp, res);
            res["observer_report_seconds"] = Math.Round(runSec - smp.LoopSeconds, 3); // the run's setup and end-of-run report (outside the loop)
            if (full)
            {
                res["in_loop_hashes"] = hashes; res["in_loop_hash_seconds"] = Math.Round(hashSec, 3);
                res["in_loop_save"] = save;
            }
            res["heuristic_run_hash"] = r.Hash.ToString("x16");
            res["observer_alive_end"] = r.AliveEnd;
        }

        /// <summary>The recording (<paramref name="bare"/> false) or the recording's own world stepped with no exporter (true): the
        /// trace world is <see cref="Trace.TraceExporter.NewWorld"/> (UnifiedWorld, the game's brain kind, the held-out layout for a seed of
        /// 900000+), not the HeuristicRun world, so the recording overhead is record minus record-bare (equal final hashes).</summary>
        private static void Record(HRunSpec spec, Dictionary<string, object> res, bool bare)
        {
            var opt = new Trace.TraceOptions { Seed = spec.Seed, Persons = spec.PerTribe, Days = spec.Days, Every = 20, Tribes = spec.Tribes, NeedMask = spec.NeedMask, Spec = spec };
            Trace.TraceExporter.ParseBrain("heuristic", opt, out _);
            opt.Designs = spec.Designs;
            if (God.Train.Honesty.SeedPolicy.IsHeldOut(opt.Seed)) { var th = God.Train.Honesty.Thresholds.Load(null); opt.Access = God.Train.Eval.Evaluator.Authorise(th, th.Hash); } // as `trace` does: viewing a held-out seed is evaluation-side use
            var proc = Process.GetCurrentProcess();
            long alloc0 = GC.GetTotalAllocatedBytes(false); var cpu0 = proc.TotalProcessorTime; int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
            var pause0 = GC.GetTotalPauseDuration();
            var sw = Stopwatch.StartNew();
            string json = ""; ulong hash;
            if (!bare) json = Trace.TraceExporter.Run(opt, out hash);
            else
            {
                var w = Trace.TraceExporter.NewWorld(opt);
                var actor = new God.Train.Env.GameBrainActor(); actor.Begin(w, opt.Seed); w.Bind(actor, null, false);
                long n = (long)opt.Days * w.TicksPerDay;
                for (long t = 0; t < n; t++) w.Step();
                hash = w.StateHash();
            }
            double sec = sw.Elapsed.TotalSeconds;
            proc.Refresh();
            long ticks = (long)spec.Days * SimCalendar.DefaultTicksPerDay;
            res["final_hash"] = hash.ToString("x16");
            res["trace_bytes"] = (long)json.Length;
            res["summary"] = new Dictionary<string, object>
            {
                ["ticks"] = ticks, ["loop_seconds"] = Math.Round(sec, 3), ["ticks_per_s"] = Math.Round(ticks / sec, 1), ["s_per_day"] = Math.Round(sec / spec.Days, 3),
                ["alive_start"] = -1, ["alive_end"] = -1, ["alive_mean"] = -1, ["person_ticks_per_s"] = -1,
                ["alloc_mb_per_day"] = Math.Round((GC.GetTotalAllocatedBytes(false) - alloc0) / 1048576.0 / spec.Days, 1),
                ["cpu_seconds"] = Math.Round((proc.TotalProcessorTime - cpu0).TotalSeconds, 2), ["gc0"] = GC.CollectionCount(0) - g0, ["gc1"] = GC.CollectionCount(1) - g1, ["gc2"] = GC.CollectionCount(2) - g2,
                ["gc_pause_ms"] = Math.Round((GC.GetTotalPauseDuration() - pause0).TotalMilliseconds, 1), ["working_set_mb"] = Math.Round(proc.WorkingSet64 / 1048576.0, 1),
                ["note"] = "the recording's own loop (UnifiedWorld + GameBrainActor); its time includes building the trace JSON",
            };
        }

        // ---------------- end-of-run costs (outside the timed loop) ----------------

        private static void Finish(GodSim sim, Sampler smp, Dictionary<string, object> res)
        {
            res["summary"] = smp.Summary();
            res["daily"] = smp.Days;
            var sw = Stopwatch.StartNew();
            ulong h = 0; for (int i = 0; i < 3; i++) h = sim.StateHash();
            res["final_hash"] = h.ToString("x16");
            res["hash_ms"] = Math.Round(sw.Elapsed.TotalMilliseconds / 3, 2);
            res["save_load"] = SaveLoad(sim);
            res["counters"] = Counters(sim);
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            res["live_heap_end_mb"] = Math.Round(GC.GetTotalMemory(true) / 1048576.0, 1);
        }

        private static Dictionary<string, object> SaveLoad(GodSim sim)
        {
            var sw = Stopwatch.StartNew();
            string text = SaveFile.From(sim).ToJson();
            double saveMs = sw.Elapsed.TotalMilliseconds;
            sw.Restart();
            var loaded = SimBuilder.FromSave(SaveFile.FromJson(text)).Sim;
            double loadMs = sw.Elapsed.TotalMilliseconds;
            sw.Restart();
            bool same = loaded.StateHash() == sim.StateHash();
            return new Dictionary<string, object> { ["save_ms"] = Math.Round(saveMs, 1), ["load_ms"] = Math.Round(loadMs, 1), ["save_chars"] = (long)text.Length, ["loaded_hash_equal"] = same };
        }

        private static Dictionary<string, object> Counters(GodSim sim)
        {
            var s = sim.State; var rt = s.Unification.BrainRuntime;
            var d = new Dictionary<string, object>
            {
                ["grid_nodes"] = s.Territory.Grid.Count, ["npcs_total"] = s.Population.Npcs.Count, ["alive"] = s.Population.AliveCount, ["ground_lots"] = s.Population.Lots.Count, ["bins"] = s.Population.Bins.Count,
                ["buildings"] = s.Unification.Buildings.Count, ["sites"] = s.Unification.Sites.Count, ["unified_people"] = s.Unification.People.Count, ["overlays"] = s.Unification.Overlays.Count,
                ["decisions"] = rt.Decisions, ["submitted"] = rt.Submitted, ["accepted"] = rt.Accepted, ["skipped"] = rt.Skipped,
            };
            if (s.Unification.Index is SimpleSpatialIndex ix) { d["spatial_rebuilds"] = ix.Rebuilds; d["spatial_cells_touched"] = ix.CellsTouched; d["spatial_entity_tests"] = ix.EntityTests; }
            d["heuristic_minds"] = s.Unification.HMinds?.Count ?? 0;
            if (rt.Policy is HeuristicPolicy hp) { d["memo_hits"] = hp.MemoHits; d["memo_misses"] = hp.MemoMisses; d["memo_checks"] = hp.MemoChecks; d["memo_cross_check"] = hp.MemoCrossCheck; } // D28 WP2
            return d;
        }

        private static Dictionary<string, object> Machine()
        {
            var gi = GC.GetGCMemoryInfo();
            return new Dictionary<string, object>
            {
                ["logical_cores"] = Environment.ProcessorCount, ["os"] = Environment.OSVersion.ToString(), ["runtime"] = Environment.Version.ToString(), ["x64"] = Environment.Is64BitProcess,
                ["server_gc"] = GCSettings.IsServerGC, ["gc_latency"] = GCSettings.LatencyMode.ToString(), ["total_available_memory_mb"] = gi.TotalAvailableMemoryBytes / 1048576,
#if DEBUG
                ["build"] = "Debug",
#else
                ["build"] = "Release",
#endif
            };
        }

        // ---------------- per-day sampling ----------------

        /// <summary>Throughput, living person-ticks (alive counted every 20 ticks), allocations, GC and memory, per sim day.</summary>
        private sealed class Sampler
        {
            private readonly GodSim _sim; private readonly int _liveEvery, _tpd;
            private readonly Process _proc = Process.GetCurrentProcess();
            private readonly Stopwatch _wall = new Stopwatch(), _day = new Stopwatch();
            private long _alloc0, _dayAlloc0, _personTicks, _dayPersonTicks; private int _alive, _aliveStart, _aliveMax;
            private TimeSpan _cpu0, _pause0, _dayPause0; private int[] _gc0 = new int[3], _dayGc0 = new int[3];
            private double _excluded; private int _forced; private long _ticks;
            public double LoopSeconds;
            private double _cpuSeconds;
            public readonly List<Dictionary<string, object>> Days = new List<Dictionary<string, object>>();
            private double _liveStartMb;

            public Sampler(GodSim sim, int liveEvery) { _sim = sim; _liveEvery = liveEvery; _tpd = sim.State.Setup.TicksPerDay; }

            public void Start()
            {
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                _liveStartMb = GC.GetTotalMemory(true) / 1048576.0;
                _alive = _aliveStart = _aliveMax = _sim.State.Population.AliveCount;
                _proc.Refresh(); _cpu0 = _proc.TotalProcessorTime;
                _alloc0 = _dayAlloc0 = GC.GetTotalAllocatedBytes(false);
                for (int g = 0; g < 3; g++) _gc0[g] = _dayGc0[g] = GC.CollectionCount(g);
                _pause0 = _dayPause0 = GC.GetTotalPauseDuration();
                _wall.Start(); _day.Start();
            }

            public void Tick(long t)
            {
                _ticks++;
                if (t % 20 == 0) { _alive = _sim.State.Population.AliveCount; if (_alive > _aliveMax) _aliveMax = _alive; }
                _personTicks += _alive; _dayPersonTicks += _alive;
                if ((t + 1) % _tpd != 0) return;
                double daySec = _day.Elapsed.TotalSeconds;
                long alloc = GC.GetTotalAllocatedBytes(false);
                var pause = GC.GetTotalPauseDuration();
                var p = _sim.State.Population;
                var row = new Dictionary<string, object>
                {
                    ["day"] = (t + 1) / _tpd, ["alive"] = p.AliveCount, ["npcs"] = p.Npcs.Count, ["lots"] = p.Lots.Count, ["bins"] = p.Bins.Count, ["buildings"] = _sim.State.Unification.Buildings.Count,
                    ["seconds"] = Math.Round(daySec, 3), ["ticks_per_s"] = Math.Round(_tpd / Math.Max(daySec, 1e-9), 1), ["person_ticks_per_s"] = Math.Round(_dayPersonTicks / Math.Max(daySec, 1e-9), 0),
                    ["alloc_mb"] = Math.Round((alloc - _dayAlloc0) / 1048576.0, 2),
                    ["gc0"] = GC.CollectionCount(0) - _dayGc0[0], ["gc1"] = GC.CollectionCount(1) - _dayGc0[1], ["gc2"] = GC.CollectionCount(2) - _dayGc0[2],
                    ["gc_pause_ms"] = Math.Round((pause - _dayPause0).TotalMilliseconds, 2),
                    ["heap_mb"] = Math.Round(GC.GetTotalMemory(false) / 1048576.0, 1),
                };
                _proc.Refresh(); row["working_set_mb"] = Math.Round(_proc.WorkingSet64 / 1048576.0, 1);
                int day = (int)((t + 1) / _tpd);
                if (_liveEvery > 0 && day % _liveEvery == 0)
                {
                    // live heap after a full blocking collection: outside the timed loop (excluded from time, CPU and GC counts)
                    var x = Stopwatch.StartNew();
                    long live = GC.GetTotalMemory(true);
                    _excluded += x.Elapsed.TotalSeconds; _forced++;
                    row["live_heap_mb"] = Math.Round(live / 1048576.0, 1);
                }
                Days.Add(row);
                _dayAlloc0 = GC.GetTotalAllocatedBytes(false);
                for (int g = 0; g < 3; g++) _dayGc0[g] = GC.CollectionCount(g);
                _dayPause0 = GC.GetTotalPauseDuration();
                _dayPersonTicks = 0;
                _day.Restart();
            }

            public void Stop()
            {
                _wall.Stop();
                LoopSeconds = _wall.Elapsed.TotalSeconds - _excluded;
                _proc.Refresh(); _cpuSeconds = (_proc.TotalProcessorTime - _cpu0).TotalSeconds - _excluded;
            }

            public Dictionary<string, object> Summary()
            {
                double sec = LoopSeconds; double days = (double)_ticks / _tpd;
                long alloc = GC.GetTotalAllocatedBytes(false) - _alloc0;
                var steady = Days.Skip(1).ToList(); // day 1 holds the JIT tiers and first-day setup costs
                double sSec = steady.Sum(r => (double)r["seconds"]);
                _proc.Refresh();
                return new Dictionary<string, object>
                {
                    ["ticks"] = _ticks, ["loop_seconds"] = Math.Round(sec, 3), ["ticks_per_s"] = Math.Round(_ticks / sec, 1),
                    ["person_ticks"] = _personTicks, ["person_ticks_per_s"] = Math.Round(_personTicks / sec, 0), ["s_per_day"] = Math.Round(sec / Math.Max(days, 1e-9), 3),
                    ["steady_s_per_day"] = steady.Count > 0 ? Math.Round(sSec / steady.Count, 3) : -1,
                    ["steady_ticks_per_s"] = steady.Count > 0 ? Math.Round(steady.Count * _tpd / sSec, 1) : -1,
                    ["alive_start"] = _aliveStart, ["alive_end"] = _sim.State.Population.AliveCount, ["alive_max"] = _aliveMax, ["alive_mean"] = Math.Round((double)_personTicks / Math.Max(1, _ticks), 1),
                    ["us_per_person_tick"] = Math.Round(sec * 1e6 / Math.Max(1, _personTicks), 3),
                    ["cpu_seconds"] = Math.Round(_cpuSeconds, 2), ["cpu_cores_used"] = Math.Round(_cpuSeconds / Math.Max(sec, 1e-9), 2),
                    ["alloc_mb"] = Math.Round(alloc / 1048576.0, 1), ["alloc_mb_per_day"] = Math.Round(alloc / 1048576.0 / Math.Max(days, 1e-9), 1), ["alloc_bytes_per_person_tick"] = Math.Round((double)alloc / Math.Max(1, _personTicks), 1),
                    ["gc0"] = GC.CollectionCount(0) - _gc0[0] - _forced, ["gc1"] = GC.CollectionCount(1) - _gc0[1] - _forced, ["gc2"] = GC.CollectionCount(2) - _gc0[2] - _forced,
                    ["gc_pause_ms"] = Math.Round((GC.GetTotalPauseDuration() - _pause0).TotalMilliseconds, 1), ["forced_collections_excluded"] = _forced,
                    ["live_heap_start_mb"] = Math.Round(_liveStartMb, 1), ["working_set_end_mb"] = Math.Round(_proc.WorkingSet64 / 1048576.0, 1), ["peak_working_set_mb"] = Math.Round(_proc.PeakWorkingSet64 / 1048576.0, 1),
                    ["heap_end_mb"] = Math.Round(GC.GetTotalMemory(false) / 1048576.0, 1),
                };
            }
        }

        // ---------------- the phase probe (host side: the clock lives here, never in the sim) ----------------

        /// <summary>Exclusive time per phase: a stack of open phases; time between calls is charged to the innermost open phase.</summary>
        private sealed class PhaseTimer : ISimProbe
        {
            private readonly long[] _self = new long[SimPhase.SystemBase + 64];
            private readonly long[] _calls = new long[SimPhase.SystemBase + 64];
            private readonly long[] _alloc = new long[SimPhase.SystemBase + 64];
            private readonly int[] _stack = new int[64];
            private int _depth; private long _last, _outside, _lastAlloc, _outsideAlloc; private bool _started;

            public void Enter(int phase)
            {
                long now = Stopwatch.GetTimestamp(), al = GC.GetAllocatedBytesForCurrentThread();
                if (_depth > 0) { int top = _stack[_depth - 1]; _self[top] += now - _last; _alloc[top] += al - _lastAlloc; }
                else if (_started) { _outside += now - _last; _outsideAlloc += al - _lastAlloc; }
                _started = true;
                _stack[_depth++] = phase; _calls[phase]++; _last = now; _lastAlloc = al;
            }

            public void Exit(int phase)
            {
                long now = Stopwatch.GetTimestamp(), al = GC.GetAllocatedBytesForCurrentThread();
                int top = _stack[--_depth];
                if (top != phase) throw new InvalidOperationException("phase probe: exit " + phase + " inside " + top);
                _self[top] += now - _last; _alloc[top] += al - _lastAlloc; _last = now; _lastAlloc = al;
            }

            public Dictionary<string, object> Report(GodSim sim, double loopSeconds)
            {
                var systems = sim.Systems;
                double f = 1.0 / Stopwatch.Frequency;
                long sum = _outside; foreach (var x in _self) sum += x;
                var rows = new List<Dictionary<string, object>>();
                for (int k = 0; k < _self.Length; k++)
                {
                    if (_calls[k] == 0) continue;
                    string name = k < SimPhase.Count ? SimPhase.Names[k] : k >= SimPhase.SystemBase && k - SimPhase.SystemBase < systems.Count ? "system " + systems[k - SimPhase.SystemBase].GetType().Name + " (own)" : "phase " + k;
                    rows.Add(new Dictionary<string, object> { ["phase"] = k, ["name"] = name, ["seconds"] = Math.Round(_self[k] * f, 3), ["share"] = Math.Round((double)_self[k] / sum, 4), ["calls"] = _calls[k], ["us_per_call"] = Math.Round(_self[k] * f * 1e6 / _calls[k], 3), ["alloc_mb"] = Math.Round(_alloc[k] / 1048576.0, 2), ["alloc_b_per_call"] = Math.Round((double)_alloc[k] / _calls[k], 1) });
                }
                rows.Add(new Dictionary<string, object> { ["phase"] = -1, ["name"] = "outside systems (runner loop, event drain, step overhead)", ["seconds"] = Math.Round(_outside * f, 3), ["share"] = Math.Round((double)_outside / sum, 4), ["calls"] = 0, ["us_per_call"] = 0, ["alloc_mb"] = Math.Round(_outsideAlloc / 1048576.0, 2), ["alloc_b_per_call"] = 0 });
                rows.Sort((x, y) => ((double)y["seconds"]).CompareTo((double)x["seconds"]));
                return new Dictionary<string, object> { ["timed_seconds"] = Math.Round(sum * f, 3), ["loop_seconds"] = Math.Round(loopSeconds, 3), ["rows"] = rows };
            }
        }
    }
}
