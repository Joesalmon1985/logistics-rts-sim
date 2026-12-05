using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using God.Sim;
using God.Sim.Population;
using God.Sim.Population.Households;
using God.Sim.Unified;
using God.Train.Heuristic;
using Newtonsoft.Json;

namespace God.Train.Research
{
    /// <summary>
    /// D28 WP3 W3-4: <c>god-train research</c>, the long-run research runner. The world is the heuristic run's (same spec options,
    /// same state hashes as <see cref="HeuristicRun.Run"/>); the output is minimal and bounded:
    /// <list type="bullet">
    /// <item><c>run.json</c>: the run's identity and options (rewritten on resume, with the resume history).</item>
    /// <item><c>lineage.jsonl</c>: one line per birth (B, founders at tick 0 too), maturity (M), death (D) and, at the end of a finished
    /// run, per living person (A). Written when it happens; nothing kept per dead person.</item>
    /// <item><c>stats.csv</c> (fixed columns) and <c>stats_long.csv</c> (day,key,value: generations, factions, recipe and design
    /// spread, founder lines): one row every <c>--stats-every</c> days.</item>
    /// <item><c>events_daily.csv</c> (day,kind,count); <c>events_tail.jsonl</c> at the end (the last <c>--ring</c> events and the first
    /// <c>--samples</c> of each kind).</item>
    /// <item><c>hashes.csv</c> (every <c>--hash-every</c> days), <c>memory.csv</c> (every day; wall clock and memory, not deterministic).</item>
    /// <item><c>checkpoints/ckpt-t*.json.gz</c> every <c>--checkpoint-every</c> days (the newest <c>--keep</c> kept).</item>
    /// </list>
    /// Every file but memory.csv is a function of the run spec alone: a run resumed from any checkpoint writes the same bytes.
    /// </summary>
    public sealed class ResearchRunner
    {
        public static readonly string[] RunnerKeys = { "out", "resume", "checkpoint-every", "checkpoint-ticks", "keep", "stats-every", "hash-every", "ring", "samples", "mem-warn-mb", "compress", "stop-at-tick", "live-every", "live-hash-every", "days", "allow-code-change", "quiet", "seed", "preset", "stop-extinct", "community-obs", "era-days" };
        /// <summary>Runner options carried in the checkpoint envelope (a resume keeps them unless given again).</summary>
        public static readonly string[] PersistentKeys = { "days", "checkpoint-every", "keep", "stats-every", "hash-every", "ring", "samples", "mem-warn-mb", "compress", "live-every", "live-hash-every", "quiet", "preset", "stop-extinct", "community-obs", "era-days" };
        public static readonly string[] Causes = { "none", "starvation", "wound", "disease", "old_age", "childbirth", "exposure", "violence", "accident" };
        public static readonly string[] Sources = { "own", "observed", "taught", "start", "told", "taught_kin", "told_kin" };
        public const string LiveHashFile = "live_hashes.csv";
        public static readonly string[] DeterministicFiles = { "lineage.jsonl", "stats.csv", "stats_long.csv", "events_daily.csv", "hashes.csv", "population_daily.csv" };
        /// <summary>Per-person observed behaviour tallied from events (the inputs of the D27 observed-strategy classifier the state does not keep).</summary>
        public static readonly string[] BehNames = { "goods_made", "labour", "hand_overs_given", "teaches", "takes_from_persons" };

        // ---------------- options ----------------
        public string Out;
        public int Days, CheckpointEvery, Keep = 3, StatsEvery = 10, HashEvery, RingSize = 256, SampleSize = 4, LiveEvery;
        /// <summary>D28 W3-5: <c>--live-hash-every N</c> writes <c>live_hashes.csv</c> (day, tick, <c>GodSim.LiveHash</c> without the long dead and without overlay stores, state hash, and the wall-clock ms of each) every N days
        /// (0 = no file): the evidence that a run with <c>--release-dead</c> keeps the live state of the run without it.</summary>
        public int LiveHashEvery;
        public long MemWarnMb = 16000;
        public bool Compress = true, AllowCodeChange, Quiet, StopExtinct = true;
        public string Preset;
        /// <summary>D30 WP5 (<c>--community-obs 1</c>, <c>--era-days N</c>, default 100): the competence tiers' community observer, one per era of
        /// N days (a fresh observer at each era start; a resume starts a new era at the resume day), founders split from the later-born,
        /// one JSON line per era in <see cref="CommunityFile"/>. A runner option, not part of the run spec: observer only, the state hashes
        /// are the same with and without it.</summary>
        public bool CommunityObs; public int EraDays = 100;
        public const string CommunityFile = "community_eras.jsonl";
        private God.Train.Competence.CommunityObserver _cobs; private int _eraFrom; private bool _eraResumed;
        public long StopAtTick = -1;
        public HashSet<long> CheckpointTicks = new HashSet<long>();
        public HRunSpec Spec;
        public SortedDictionary<string, string> SpecArgs, RunnerArgs;
        public long Seed;
        public string ResumeFrom;
        public TextWriter Log = TextWriter.Null;
        /// <summary>Observer hooks for <c>god-train health</c> (read-only; null = none): every event after the runner's own handling, and
        /// every day end after its rows are written.</summary>
        public Action<SimEvent> EventHook;
        public Action<GodState, int> DayEndHook;

        // ---------------- run ----------------
        public GodSim Sim;
        /// <summary>The heuristic observers (--phase3-obs 1, --time-budget 1), or null.</summary>
        public ResearchObservers Obs;
        public RunnerState St = new RunnerState();
        private readonly Dictionary<string, StreamWriter> _files = new Dictionary<string, StreamWriter>(StringComparer.Ordinal);
        private object[] _ring; private int _ringHead, _ringCount;
        private readonly Dictionary<Type, string> _kind = new Dictionary<Type, string>();
        private int _tpd;
        private Stopwatch _wall, _day;
        private long _alloc0;
        private bool _warned;
        public int Checkpoints;
        public double CheckpointSeconds, HashSeconds, StatsSeconds;
        public long LastCheckpointBytes;
        public string LastCheckpoint;

        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            ResearchRunner r;
            try { r = FromArgs(a); }
            catch (Exception x) when (x is ArgumentException || x is SaveException || x is IOException) { e.WriteLine("research: " + x.Message); return Cli.Usage; }
            r.Log = o;
            try { r.Run(); }
            catch (SaveException x) { e.WriteLine("research: " + x.Message); return Cli.Refused; }
            return Cli.Ok;
        }

        public static ResearchRunner FromArgs(Dictionary<string, string> a)
        {
            var ci = CultureInfo.InvariantCulture;
            var r = new ResearchRunner();
            a = Presets.Apply(a); // --preset a+b: its options, explicit options winning; the expansion is part of the run spec
            int I(string k, int def) => a.TryGetValue(k, out var v) ? int.Parse(v, ci) : def;
            var spec = new Dictionary<string, string>(a, StringComparer.Ordinal);
            foreach (var k in RunnerKeys) spec.Remove(k);
            if (a.TryGetValue("resume", out var rf))
            {
                r.ResumeFrom = rf;
                var env = ResearchCheckpoint.ReadEnvelope(rf);
                foreach (var kv in spec)
                    if (!env.SpecArgs.TryGetValue(kv.Key, out var ev) || ev != kv.Value) throw new ArgumentException("--" + kv.Key + " " + kv.Value + " differs from the checkpoint's run spec (a resume continues the same run; give runner options only)");
                r.SpecArgs = env.SpecArgs; r.Seed = env.Seed;
                r.Out = a.TryGetValue("out", out var od) ? od : Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(rf)));
            }
            else
            {
                // D28 A1/A2 (owner direction 4 Dec): long-duration research releases the long dead and runs without the UN6 overlay
                // (heuristic-only brain) unless told otherwise; the defaults go into the run spec, so run.json and every checkpoint
                // record them. --release-dead 0 --overlay 1 gives the old runs. A resume keeps its checkpoint's spec as it was.
                if (!spec.ContainsKey("release-dead")) spec["release-dead"] = "1";
                if (!spec.ContainsKey("overlay")) spec["overlay"] = "0";
                r.SpecArgs = new SortedDictionary<string, string>(spec, StringComparer.Ordinal);
                r.Seed = a.TryGetValue("seed", out var sv) ? long.Parse(sv, ci) : 900001;
                r.Out = a.TryGetValue("out", out var od) ? od : "out/research";
            }
            if (r.ResumeFrom != null)
            {
                // the runner options of the checkpoint stay in force unless given again (changing the statistics cadence, ring or samples
                // on a resume is allowed but the output is then no longer byte-equal to an uninterrupted run)
                var env = ResearchCheckpoint.ReadEnvelope(r.ResumeFrom);
                var merged = new Dictionary<string, string>(a, StringComparer.Ordinal);
                if (env.RunnerArgs != null) foreach (var kv in env.RunnerArgs) if (!merged.ContainsKey(kv.Key)) merged[kv.Key] = kv.Value;
                a = merged;
            }
            r.Spec = HeuristicRun.FromArgs(new Dictionary<string, string>(r.SpecArgs), r.Seed, "heuristic", 100);
            r.Days = I("days", r.ResumeFrom != null ? -1 : 100);
            r.CheckpointEvery = I("checkpoint-every", 0); r.Keep = I("keep", 3); r.StatsEvery = Math.Max(1, I("stats-every", 10)); r.HashEvery = I("hash-every", 0); r.LiveHashEvery = I("live-hash-every", 0);
            r.RingSize = Math.Max(1, I("ring", 256)); r.SampleSize = Math.Max(0, I("samples", 4)); r.LiveEvery = I("live-every", 0);
            r.MemWarnMb = a.TryGetValue("mem-warn-mb", out var mw) ? long.Parse(mw, ci) : 16000;
            r.Compress = I("compress", 1) != 0; r.AllowCodeChange = a.ContainsKey("allow-code-change"); r.Quiet = a.ContainsKey("quiet");
            r.StopExtinct = I("stop-extinct", 1) != 0; r.Preset = a.TryGetValue("preset", out var pz) ? pz : null;
            r.StopAtTick = a.TryGetValue("stop-at-tick", out var st) ? long.Parse(st, ci) : -1;
            r.CommunityObs = I("community-obs", 0) != 0; r.EraDays = Math.Max(1, I("era-days", 100));
            r.RunnerArgs = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var k in PersistentKeys) if (a.TryGetValue(k, out var pv)) r.RunnerArgs[k] = pv;
            if (a.TryGetValue("checkpoint-ticks", out var ct)) foreach (var x in ct.Split(',', StringSplitOptions.RemoveEmptyEntries)) r.CheckpointTicks.Add(long.Parse(x, ci));
            return r;
        }

        public void Run()
        {
            _wall = Stopwatch.StartNew();
            Directory.CreateDirectory(Out);
            var resumes = new List<Dictionary<string, object>>();
            if (ResumeFrom == null)
            {
                Sim = ResearchWorld.Build(Spec);
                foreach (var f in DeterministicFiles.Concat(new[] { "memory.csv", LiveHashFile, CommunityFile })) { var p = Path.Combine(Out, f); if (File.Exists(p)) File.Delete(p); }
                var ck = Path.Combine(Out, "checkpoints"); if (Directory.Exists(ck)) foreach (var f in Directory.GetFiles(ck, "ckpt-*")) File.Delete(f);
            }
            else
            {
                var (env, save) = ResearchCheckpoint.Read(ResumeFrom);
                string why = ResearchCheckpoint.Mismatch(env, AllowCodeChange);
                if (why != null) throw new SaveException("cannot resume " + ResumeFrom + ": " + why);
                if (ResearchWorld.SpecTuningHash(Spec) != env.TuningHash || ResearchWorld.TuningHash(save.State.Tuning) != env.TuningHash) throw new SaveException("cannot resume " + ResumeFrom + ": the run spec does not give the saved tuning");
                Sim = ResearchWorld.Resume(save, Spec);
                string h = Sim.StateHash().ToString("x16");
                if (h != env.StateHash) throw new SaveException("cannot resume " + ResumeFrom + ": state hash after load " + h + " differs from the saved " + env.StateHash);
                if (!save.Extras.TryGetValue(RunnerState.Key, out var rs)) throw new SaveException("cannot resume " + ResumeFrom + ": no runner state");
                St = RunnerState.FromJson(rs);
                if (Days < 0) Days = Spec.Days;
                foreach (var kv in St.Offsets) if (kv.Key != "memory.csv") Truncate(Path.Combine(Out, kv.Key), kv.Value);
                foreach (var f in DeterministicFiles) if (!St.Offsets.ContainsKey(f)) Truncate(Path.Combine(Out, f), 0);
                KeepMemoryRows(Path.Combine(Out, "memory.csv"), env.Day); // its text is timing, not state: cut by day, not by offset
                var old = Path.Combine(Out, "run.json");
                if (File.Exists(old)) { try { var prev = JsonConvert.DeserializeObject<Dictionary<string, object>>(File.ReadAllText(old)); if (prev.TryGetValue("resumes", out var pr) && pr is Newtonsoft.Json.Linq.JArray ja) resumes.AddRange(ja.ToObject<List<Dictionary<string, object>>>()); } catch { } }
                resumes.Add(new Dictionary<string, object> { ["from"] = Path.GetFullPath(ResumeFrom), ["tick"] = env.Tick, ["day"] = env.Day, ["hash"] = env.StateHash, ["at"] = DateTime.UtcNow.ToString("o"), ["load_seconds"] = Math.Round(_wall.Elapsed.TotalSeconds, 1) });
                Log.WriteLine($"research: resumed {ResumeFrom} at day {env.Day} (tick {env.Tick}), hash {env.StateHash} verified, {_wall.Elapsed.TotalSeconds:0.0} s");
            }
            Spec.Days = Days;
            var s = Sim.State; _tpd = s.Setup.TicksPerDay;
            Obs = new ResearchObservers(Sim, Spec); if (!Obs.Any) Obs = null; else Obs.Load(St.Obs);
            _ring = new object[RingSize];
            foreach (var t in St.Events.Ring) Push(t);
            foreach (var f in DeterministicFiles.Concat(new[] { "memory.csv" })) Open(f);
            if (LiveHashEvery > 0) { Open(LiveHashFile); Header(LiveHashFile, "day,tick,live_hash,state_hash,live_ms,state_ms"); } // D28 W3-5 (diagnostic; live_ms is wall clock)
            WriteRunJson(resumes);
            if (ResumeFrom == null)
            {
                foreach (var n in s.Population.Npcs) if (Bodies.IsLivingPerson(n) && s.Unification.PersonOf(n.Id) != null) { St.Founders.Add(n.Id); St.Know[n.Id] = new int[Sources.Length]; St.Beh[n.Id] = new long[BehNames.Length]; Lineage(Birth(s, n, null, true)); }
                St.Window.FromDay = 0;
                Header("stats.csv", Stats.Columns); Header("events_daily.csv", "day,kind,count"); Header("hashes.csv", "day,tick,hash"); Header("stats_long.csv", "day,key,value");
                Header("population_daily.csv", "day,alive,adults,children,infants,births,deaths");
                Header("memory.csv", "day,alive,npcs,minds,wall_s,day_s,heap_mb,working_set_mb,live_heap_mb,alloc_mb,gc0,gc1,gc2,checkpoint_s");
            }
            if (CommunityObs) { Open(CommunityFile); StartEra((int)(s.Tick / _tpd), ResumeFrom != null); }
            var cheur = s.Unification.BrainRuntime.Policy as HeuristicPolicy;
            long end = (long)Days * _tpd;
            var events = new List<SimEvent>(1024);
            _day = Stopwatch.StartNew(); _alloc0 = GC.GetTotalAllocatedBytes(false);
            double ckDay = 0;
            for (long t = s.Tick; t < end; t++)
            {
                Sim.Step(1);
                Obs?.Tick(); _cobs?.Tick(cheur);
                events.Clear(); Sim.DrainInto(events);
                foreach (var ev in events) { OnEvent(s, ev); Obs?.OnEvent(ev); _cobs?.OnEvent(ev); EventHook?.Invoke(ev); }
                long tick = s.Tick;
                if (tick % _tpd == 0)
                {
                    int day = (int)(tick / _tpd);
                    DayEnd(s, day);
                    Memory(s, day, ckDay); ckDay = 0; // the checkpoint's own time goes on the next day's row
                    DayEndHook?.Invoke(s, day);
                    if (_cobs != null && day - _eraFrom >= EraDays) { EndEra(s, day); StartEra(day, false); }
                    if (St.ExtinctDay >= 0 && StopExtinct) { Log.WriteLine($"research: no living person at day {day}; the run ends (--stop-extinct 0 runs on)"); break; }
                    if (CheckpointEvery > 0 && day % CheckpointEvery == 0 || CheckpointTicks.Contains(tick)) ckDay += WriteCheckpoint();
                }
                else if (CheckpointTicks.Contains(tick)) ckDay += WriteCheckpoint();
                if (tick == StopAtTick) { Log.WriteLine($"research: stopped at tick {tick} (--stop-at-tick)"); CloseAll(); return; }
            }
            if ((s.Tick >= end || St.ExtinctDay >= 0 && StopExtinct) && !St.Finished)
            {
                foreach (var n in s.Population.Npcs) if (Bodies.IsLivingPerson(n) && St.Know.ContainsKey(n.Id)) Lineage(Death(s, n, "A"));
                St.Finished = true;
            }
            if (_cobs != null && (int)(s.Tick / _tpd) > _eraFrom) EndEra(s, (int)(s.Tick / _tpd));
            WriteTail();
            WriteRunJson(resumes, done: true);
            CloseAll();
            Log.WriteLine($"research: {Days} days done, {_wall.Elapsed.TotalSeconds:0.0} s, alive {s.Population.AliveCount}, ever {s.Population.Npcs.Count}, {Checkpoints} checkpoints ({CheckpointSeconds:0.0} s), last {LastCheckpoint}");
        }

        // ---------------- D30 WP5: community observer by era ----------------

        private void StartEra(int day, bool resumed)
        {
            var s = Sim.State;
            _cobs = new God.Train.Competence.CommunityObserver(s, God.Train.Competence.CommunityObserver.HallsOf(s), null, St.Founders);
            _eraFrom = day; _eraResumed = resumed;
        }

        private void EndEra(GodState s, int day)
        {
            var fset = new HashSet<int>(St.Founders);
            var born = s.Population.Npcs.Where(n => n.Life != null && n.Life.Generation > 0 && !fset.Contains(n.Id) && s.Unification.PersonOf(n.Id) != null).Select(n => n.Id).OrderBy(i => i).ToList();
            var arm = God.Train.Competence.CommunityCommand.MakeArm(Sim, St.Founders, new List<int>(), Spec.FoodMode == 1, _cobs, day - _eraFrom, born);
            var rec = new Dictionary<string, object> { ["from_day"] = _eraFrom, ["to_day"] = day, ["resumed_era"] = _eraResumed, ["founders_alive"] = arm.AliveEnd, ["arm"] = arm };
            _files[CommunityFile].Write(JsonConvert.SerializeObject(rec, Formatting.None) + "\n");
            Log.WriteLine($"research: community era days {_eraFrom}-{day}: founders alive {arm.AliveEnd}/{arm.PeopleStart}, born alive {arm.Groups["born alive"]}, made share {arm.MadeShare}%, recipes by founders {(arm.Counts.TryGetValue("founders recipes completed", out long fr) ? fr : 0)}, by born {(arm.Counts.TryGetValue("born recipes completed", out long br) ? br : 0)}");
        }

        // ---------------- events ----------------

        private void OnEvent(GodState s, SimEvent ev)
        {
            var t = ev.GetType();
            if (!_kind.TryGetValue(t, out var kind)) _kind[t] = kind = t.Name;
            var E = St.Events;
            E.Today[kind] = (E.Today.TryGetValue(kind, out var c) ? c : 0) + 1;
            if (SampleSize > 0)
            {
                if (!E.Samples.TryGetValue(kind, out var l)) E.Samples[kind] = l = new List<string>();
                if (l.Count < SampleSize) l.Add(EventText(ev));
            }
            Push(ev);
            switch (ev)
            {
                case NpcBorn b:
                    {
                        var n = s.Population.Find(b.Npc);
                        St.Window.Births++; St.Window.Newborn.Add(b.Npc);
                        St.Know[b.Npc] = new int[Sources.Length]; St.Beh[b.Npc] = new long[BehNames.Length]; St.DayBirths++;
                        if (n != null) Lineage(Birth(s, n, b, false));
                        break;
                    }
                case NpcDied d:
                    {
                        var n = s.Population.Find(d.Npc);
                        if (n == null || !St.Know.ContainsKey(d.Npc)) break; // not a person of this run
                        St.Window.Deaths++; St.Window.DeathsByCause[Math.Min((int)d.Cause, 8)]++;
                        Lineage(Death(s, n, "D", d));
                        St.Know.Remove(d.Npc); St.Beh.Remove(d.Npc); St.DayDeaths++;
                        break;
                    }
                case NpcMatured m when m.To == LifeStage.Adult:
                    St.Window.Matured++;
                    Lineage(new Dictionary<string, object> { ["k"] = "M", ["id"] = m.Npc, ["t"] = ev.Tick });
                    break;
                case PregnancyStarted _:
                    St.Window.Conceptions++;
                    break;
                case KnowledgeAcquired k:
                    if (St.Know.TryGetValue(k.Npc, out var kn))
                    {
                        int src = (int)k.Source; if (src >= 0 && src < 5) kn[src]++;
                        bool kin = k.From != 0 && Kin(s, k.Npc, k.From);
                        if (kin && k.Source == KnowledgeSource.Taught) kn[5]++;
                        if (kin && k.Source == KnowledgeSource.Told) kn[6]++;
                        string key = k.What + "." + (src >= 0 && src < 5 ? Sources[src] : src.ToString(CultureInfo.InvariantCulture)) + (kin ? ".kin" : "");
                        St.Window.KnowBySource[key] = (St.Window.KnowBySource.TryGetValue(key, out var q) ? q : 0) + 1;
                    }
                    break;
                case Produced pr when pr.Reason == ProduceReason.Crafted:
                    { string wk = pr.Ware.ToString(); St.Window.Made[wk] = (St.Window.Made.TryGetValue(wk, out var mq) ? mq : 0) + pr.Count; Beh(pr.Npc, 0, pr.Count); }
                    break;
                case LabourContributed lc: Beh(lc.Actor, 1, 1); break;
                case ItemMoved im when im.Reason == MoveReason.HandOver && im.FromKind == HolderKind.Carry && im.ToKind == HolderKind.Carry: Beh(im.FromId, 2, 1); break;
                case TeachingGesture tg: Beh(tg.Actor, 3, 1); break;
                case ControlApplied ca when ca.Control == Prim.Take && ca.TargetKind == God.Sim.Unified.TargetKind.Npc: Beh(ca.Actor, 4, 1); break;
            }
        }

        private void Beh(int npc, int k, long v) { if (St.Beh.TryGetValue(npc, out var b)) b[k] += v; }

        private static string EventText(SimEvent ev) => "{\"k\":\"" + ev.GetType().Name + "\",\"e\":" + JsonConvert.SerializeObject(ev, SaveFile.Settings) + "}";

        private void Push(object ev) { _ring[(_ringHead + _ringCount) % _ring.Length] = ev; if (_ringCount < _ring.Length) _ringCount++; else _ringHead = (_ringHead + 1) % _ring.Length; }

        private List<string> RingText()
        {
            var l = new List<string>(_ringCount);
            for (int i = 0; i < _ringCount; i++) { var x = _ring[(_ringHead + i) % _ring.Length]; l.Add(x as string ?? EventText((SimEvent)x)); }
            return l;
        }

        /// <summary>Parent, child or sibling (shared mother or biological father).</summary>
        private static bool Kin(GodState s, int a, int b)
        {
            var la = s.Population.Find(a)?.Life; var lb = s.Population.Find(b)?.Life;
            if (la == null || lb == null) return false;
            if (la.Mother == b || la.BioFather == b || lb.Mother == a || lb.BioFather == a) return true;
            return la.Mother != 0 && la.Mother == lb.Mother || la.BioFather != 0 && la.BioFather == lb.BioFather;
        }

        // ---------------- lineage records ----------------

        private Dictionary<string, object> Birth(GodState s, Npc n, NpcBorn b, bool founder)
        {
            var life = n.Life;
            var d = new Dictionary<string, object>
            {
                ["k"] = "B", ["id"] = n.Id, ["t"] = founder ? s.Tick : b.Tick, ["born"] = n.BornTick, ["founder"] = founder ? 1 : 0, ["tribe"] = (int)n.Faction,
                ["gen"] = life?.Generation ?? 0, ["mother"] = life?.Mother ?? 0, ["bio_father"] = life?.BioFather ?? 0, ["believed_father"] = b?.BelievedFather ?? 0,
                ["sex"] = life?.Sex ?? 0, ["stage"] = (int)n.Stage, ["genome_hash"] = life?.Genome != null ? God.Sim.Population.Genetics.GenomeOps.Hash(life.Genome).ToString("x16") : "",
            };
            if (life?.Genome != null)
            {
                var map = God.Sim.Population.Genetics.GeneMap.Default; // what LifeCycleSystem.MapOf(s) returns
                var g = new int[God.Sim.Population.Genetics.GeneTrait.Count];
                for (int i = 0; i < g.Length; i++) g[i] = God.Sim.Population.Genetics.GenomeOps.Genotypic(life.Genome, i, map);
                d["geno"] = g;
            }
            d["traits"] = n.Traits; d["learn"] = new[] { n.LearnRate, n.ForgetRate, n.Curiosity };
            if (life != null) d["max_age_milli"] = life.MaxAgeMilli;
            return d;
        }

        private Dictionary<string, object> Death(GodState s, Npc n, string kind, NpcDied ev = null)
        {
            var life = n.Life;
            var d = new Dictionary<string, object> { ["k"] = kind, ["id"] = n.Id, ["t"] = ev?.Tick ?? s.Tick };
            if (ev != null) { d["cause"] = Causes[Math.Min((int)ev.Cause, 8)]; d["age_ticks"] = ev.AgeTicks; }
            d["stage"] = (int)n.Stage;
            if (life != null)
            {
                var p = life.Pheno;
                d["pheno"] = new[] { p.Strength, p.Endurance, p.Size, p.Health, p.Fertility, p.Lifespan, p.Perception, p.Features, p.Complexion, p.Build, p.HungerGain, p.FearGain, p.SocialGain, p.NurtureGain, p.LearnRate, p.ForgetRate, p.Curiosity };
            }
            var m = s.Unification.MindOf(n.Id);
            if (m != null)
            {
                d["pers"] = Personality(m.P);
                string arch = Archetype(m.P); if (arch != null) d["arch"] = arch;
                d["beh"] = new Dictionary<string, object> { ["threats"] = m.ThreatsMade, ["exchanges"] = m.Exchanges, ["kept"] = m.Kept, ["broke_own"] = m.BrokeOwn, ["shared"] = m.Shared, ["told_uses"] = m.ToldUses, ["home"] = m.Home, ["goals"] = m.GoalDecisions };
            }
            var u = s.Unification.PersonOf(n.Id);
            if (u != null)
            {
                d["strikes"] = new[] { u.StrikesDealt, u.StrikesTaken };
                d["known"] = new[] { Pop(u.Brain.Designs), Pop(u.Brain.Recipes), Pop(u.Brain.Interactions) };
            }
            if (St.Know.TryGetValue(n.Id, out var kn)) d["learned"] = kn;
            if (St.Beh.TryGetValue(n.Id, out var bh))
            {
                // OBSERVED behaviour over the person's life (events and the mind's own counters), and the D27 observed-strategy class
                // (FounderReport.Classify, arbitrary thresholds). Not the assigned archetype ("arch") and not the drawn personality ("pers").
                var f = new Dictionary<string, object>();
                for (int i = 0; i < BehNames.Length; i++) f[BehNames[i]] = bh[i];
                f["threats_made"] = m?.ThreatsMade ?? 0; f["exchanges"] = m?.Exchanges ?? 0; f["promises_kept"] = m?.Kept ?? 0; f["strikes_given"] = u?.StrikesDealt ?? 0;
                f["acq_coercive"] = bh[4]; // research approximation: takes from persons (D27 used its acquisition observer)
                d["obs"] = f; d["observed_strategy"] = FounderReport.Classify(f);
            }
            return d;
        }

        public static int[] Personality(HeuristicPersonality p) => new[] { p.Aggression, p.RiskAversion, p.Reciprocity, p.Forgiveness, p.Sociability, p.Curiosity, p.Nurturing, p.Patience, p.Trust };
        public static readonly string[] PersonalityNames = { "aggression", "risk_aversion", "reciprocity", "forgiveness", "sociability", "curiosity", "nurturing", "patience", "trust" };

        /// <summary>The D18.6 archetype tag (risk aversion 100 hawk, 900 dove, 500 retaliator) when the archetype arm is on, else null.</summary>
        public string Archetype(HeuristicPersonality p) => Spec.Personality.Archetypes != 1 ? null : p.RiskAversion == 100 ? "hawk" : p.RiskAversion == 900 ? "dove" : p.RiskAversion == 500 ? "retaliator" : "other";

        public static int Pop(ulong[] a) { int c = 0; if (a != null) foreach (var x in a) c += System.Numerics.BitOperations.PopCount(x); return c; }

        private void Lineage(Dictionary<string, object> rec) => _files["lineage.jsonl"].Write(JsonConvert.SerializeObject(rec, Formatting.None) + "\n");

        // ---------------- day end ----------------

        private void DayEnd(GodState s, int day)
        {
            var E = St.Events;
            var w = _files["events_daily.csv"];
            foreach (var kv in E.Today) { w.Write(day.ToString(CultureInfo.InvariantCulture) + "," + kv.Key + "," + kv.Value.ToString(CultureInfo.InvariantCulture) + "\n"); E.Total[kv.Key] = (E.Total.TryGetValue(kv.Key, out var c) ? c : 0) + kv.Value; }
            E.Today.Clear();
            {
                int pa = 0, pad = 0, pc = 0, pi = 0;
                foreach (var n in s.Population.Npcs) if (Bodies.IsLivingPerson(n)) { pa++; if (n.Stage != LifeStage.Child) pad++; else if (UnifiedLife.Helpless(s, n)) pi++; else pc++; }
                var ci = CultureInfo.InvariantCulture;
                _files["population_daily.csv"].Write(string.Join(",", day.ToString(ci), pa.ToString(ci), pad.ToString(ci), pc.ToString(ci), pi.ToString(ci), St.DayBirths.ToString(ci), St.DayDeaths.ToString(ci)) + "\n");
                St.DayBirths = St.DayDeaths = 0;
                if (pa == 0 && St.ExtinctDay < 0) St.ExtinctDay = day;
            }
            int alive = s.Population.AliveCount;
            if (alive < St.Window.AliveMin) St.Window.AliveMin = alive;
            if (alive > St.Window.AliveMax) St.Window.AliveMax = alive;
            if (HashEvery > 0 && day % HashEvery == 0)
            {
                var sw = Stopwatch.StartNew();
                _files["hashes.csv"].Write(day.ToString(CultureInfo.InvariantCulture) + "," + s.Tick.ToString(CultureInfo.InvariantCulture) + "," + Sim.StateHash().ToString("x16") + "\n");
                HashSeconds += sw.Elapsed.TotalSeconds;
            }
            if (LiveHashEvery > 0 && day % LiveHashEvery == 0)
            {
                var sw = Stopwatch.StartNew(); string lh = Sim.LiveHash(-1, true).ToString("x16"); double ms = sw.Elapsed.TotalMilliseconds; // the long dead and the overlay stores left out (A1, A2)
                var ci = CultureInfo.InvariantCulture;
                sw.Restart(); string sh = Sim.StateHash().ToString("x16"); double sms = sw.Elapsed.TotalMilliseconds;
                _files[LiveHashFile].Write(day.ToString(ci) + "," + s.Tick.ToString(ci) + "," + lh + "," + sh + "," + ms.ToString("0.0", ci) + "," + sms.ToString("0.0", ci) + "\n");
            }
            if (day % StatsEvery == 0)
            {
                var sw = Stopwatch.StartNew();
                Stats.Row(this, s, day, _files["stats.csv"], _files["stats_long.csv"]);
                St.Window = new StatsWindow { FromDay = day };
                StatsSeconds += sw.Elapsed.TotalSeconds;
            }
        }

        private void Memory(GodState s, int day, double ckSec)
        {
            var proc = Process.GetCurrentProcess(); proc.Refresh();
            string live = "";
            if (LiveEvery > 0 && day % LiveEvery == 0) live = (GC.GetTotalMemory(true) / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture);
            double ws = proc.WorkingSet64 / 1048576.0, heap = GC.GetTotalMemory(false) / 1048576.0;
            long alloc = GC.GetTotalAllocatedBytes(false);
            var ci = CultureInfo.InvariantCulture;
            int alive = s.Population.AliveCount;
            _files["memory.csv"].Write(string.Join(",", day.ToString(ci), alive.ToString(ci), s.Population.Npcs.Count.ToString(ci), (s.Unification.HMinds?.Count ?? 0).ToString(ci),
                _wall.Elapsed.TotalSeconds.ToString("0.0", ci), _day.Elapsed.TotalSeconds.ToString("0.00", ci), heap.ToString("0.0", ci), ws.ToString("0.0", ci), live,
                ((alloc - _alloc0) / 1048576.0).ToString("0.0", ci), GC.CollectionCount(0).ToString(ci), GC.CollectionCount(1).ToString(ci), GC.CollectionCount(2).ToString(ci), ckSec.ToString("0.00", ci)) + "\n");
            _files["memory.csv"].Flush();
            if (!Quiet) Log.WriteLine($"day {day}: alive {alive}, ever {s.Population.Npcs.Count}, {_day.Elapsed.TotalSeconds:0.0} s, heap {heap:0} MB, ws {ws:0} MB");
            if (ws > MemWarnMb && !_warned) { _warned = true; Log.WriteLine($"research: WARNING working set {ws:0} MB above --mem-warn-mb {MemWarnMb} at day {day}"); Console.Error.WriteLine($"research: WARNING working set {ws:0} MB above {MemWarnMb} MB at day {day}"); }
            _alloc0 = alloc; _day.Restart();
        }

        // ---------------- checkpoints ----------------

        /// <summary>Writes a checkpoint of the state after the current tick (and its events) and returns the seconds it took.</summary>
        public double WriteCheckpoint()
        {
            var sw = Stopwatch.StartNew();
            foreach (var kv in _files) kv.Value.Flush();
            St.Offsets.Clear();
            foreach (var kv in _files) St.Offsets[kv.Key] = kv.Value.BaseStream.Length;
            St.Events.Ring = RingText();
            var save = SaveFile.From(Sim);
            save.Extras[Counters.Key] = Counters.Save(Sim);
            St.Obs = Obs?.Save();
            save.Extras[RunnerState.Key] = St.ToJson();
            St.Events.Ring = new List<string>();
            var env = ResearchCheckpoint.Envelope(Sim, SpecArgs, RunnerArgs, Seed, DateTime.UtcNow.ToString("o"));
            string dir = Path.Combine(Out, "checkpoints");
            string path = Path.Combine(dir, ResearchCheckpoint.NameFor(Sim.State.Tick, Compress));
            ResearchCheckpoint.Write(path, env, save);
            ResearchCheckpoint.Rotate(dir, Keep);
            Checkpoints++; LastCheckpoint = path; LastCheckpointBytes = new FileInfo(path).Length;
            double sec = sw.Elapsed.TotalSeconds; CheckpointSeconds += sec;
            if (!Quiet) Log.WriteLine($"checkpoint {path}: day {env.Day}, tick {env.Tick}, hash {env.StateHash}, {LastCheckpointBytes / 1048576.0:0.0} MB, {sec:0.0} s");
            return sec;
        }

        // ---------------- files ----------------

        private void Open(string name)
        {
            var fs = new FileStream(Path.Combine(Out, name), FileMode.Append, FileAccess.Write, FileShare.Read, 1 << 16);
            _files[name] = new StreamWriter(fs, new UTF8Encoding(false), 1 << 16) { NewLine = "\n" };
        }

        private void Header(string name, string header) { var w = _files[name]; if (w.BaseStream.Length == 0) w.Write(header + "\n"); }

        private static void Truncate(string path, long length)
        {
            if (!File.Exists(path)) { if (length > 0) throw new SaveException("cannot resume: " + path + " is missing"); return; }
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Write))
            {
                if (fs.Length < length) throw new SaveException("cannot resume: " + path + " is shorter than the checkpoint's record of it");
                fs.SetLength(length);
            }
        }

        private static void KeepMemoryRows(string path, int lastDay)
        {
            if (!File.Exists(path)) return;
            var keep = new List<string>();
            foreach (var line in File.ReadAllLines(path))
            {
                int comma = line.IndexOf(',');
                if (keep.Count == 0 || comma > 0 && int.TryParse(line.Substring(0, comma), NumberStyles.Integer, CultureInfo.InvariantCulture, out int d) && d <= lastDay) keep.Add(line);
            }
            File.WriteAllText(path, string.Join("", keep.Select(l => l + "\n")));
        }

        private void CloseAll() { foreach (var kv in _files) kv.Value.Dispose(); _files.Clear(); }

        private void WriteTail()
        {
            using (var w = new StreamWriter(Path.Combine(Out, "events_tail.jsonl"), false, new UTF8Encoding(false)) { NewLine = "\n" })
            {
                foreach (var kv in St.Events.Samples) foreach (var x in kv.Value) w.Write("{\"part\":\"sample\",\"ev\":" + x + "}\n");
                foreach (var x in RingText()) w.Write("{\"part\":\"ring\",\"ev\":" + x + "}\n");
                foreach (var kv in St.Events.Total) w.Write("{\"part\":\"total\",\"kind\":\"" + kv.Key + "\",\"count\":" + kv.Value.ToString(CultureInfo.InvariantCulture) + "}\n");
            }
        }

        private void WriteRunJson(List<Dictionary<string, object>> resumes, bool done = false)
        {
            var doc = new Dictionary<string, object>
            {
                ["format"] = "god-research-run/1", ["seed"] = Seed, ["spec_args"] = SpecArgs, ["days"] = Days, ["scenario"] = Spec.Scenario?.ToString() ?? "wilderness",
                ["personality_source"] = Spec.Personality.IsDefault ? "genetic+draw (0.6 x clamped trait + 0.4 x keyed draw)" : Spec.Personality.Archetypes == 1 ? "archetype (keyed draw per mind; offsets/spread after)" : "genetic+draw with offsets/spread",
                ["checkpoint_every"] = CheckpointEvery, ["keep"] = Keep, ["stats_every"] = StatsEvery, ["hash_every"] = HashEvery, ["ring"] = RingSize, ["samples"] = SampleSize,
                ["code_hash"] = ResearchWorld.CodeHash(), ["git_commit"] = ResearchWorld.GitCommit(), ["catalogue"] = ArtifactLoader.CurrentCatalogueHash(), ["save_version"] = SaveFile.CurrentVersion,
                ["grid_nodes"] = Sim.State.Territory.Grid.Count, ["preset"] = Preset, ["preset_args"] = Preset != null ? Presets.Expand(Preset) : null, ["stop_extinct"] = StopExtinct,
                ["beh"] = BehNames, ["observed_strategy_rule"] = FounderReport.ThresholdsDoc(), ["resumes"] = resumes, ["finished"] = done,
                ["sources"] = Sources, ["causes"] = Causes, ["personality"] = PersonalityNames,
                ["pheno"] = new[] { "strength", "endurance", "size", "health", "fertility", "lifespan", "perception", "features", "complexion", "build", "hunger_gain", "fear_gain", "social_gain", "nurture_gain", "learn_rate", "forget_rate", "curiosity" },
            };
            doc["days_completed"] = (int)(Sim.State.Tick / Sim.State.Setup.TicksPerDay); doc["extinct_day"] = St.ExtinctDay;
            if (done) { doc["wall_seconds"] = Math.Round(_wall.Elapsed.TotalSeconds, 1); doc["checkpoints_written"] = Checkpoints; doc["checkpoint_seconds"] = Math.Round(CheckpointSeconds, 1); doc["hash_seconds"] = Math.Round(HashSeconds, 1); doc["stats_seconds"] = Math.Round(StatsSeconds, 1); doc["last_checkpoint"] = LastCheckpoint; doc["final_hash"] = Sim.StateHash().ToString("x16"); doc["peak_working_set_mb"] = Math.Round(Process.GetCurrentProcess().PeakWorkingSet64 / 1048576.0, 0); }
            File.WriteAllText(Path.Combine(Out, "run.json"), JsonConvert.SerializeObject(doc, Formatting.Indented));
        }
    }
}
