using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using God.Sim;
using God.Sim.Unified;
using God.Train.Env;
using God.Train.Heuristic;
using God.Train.Trace;

namespace God.Train.Research
{
    /// <summary>
    /// D28 WP3 W3-7: <c>god-train research-replay --from CHECKPOINT --days N --out RECORDING.json [--every 20] [--compact 1]
    /// [--max-mb M] [--allow-code-change]</c>: a detailed replay recording (the <c>god-train trace</c> format, read by
    /// tools/replay-viewer and check-trace.js) of N days that start at a research checkpoint. The checkpoint is loaded and checked as a
    /// resume is (identity, tuning, state hash after load); the recorder only reads state, so the sim continues exactly as the research
    /// run did. The state hash at every day end is written next to the recording (<c>RECORDING.hashes.csv</c>) and compared with the
    /// run's own hashes.csv when the checkpoint sits in a run directory that has one.
    /// A code change refuses the checkpoint by design; <c>--allow-code-change</c> replays anyway, and the recording is then not the run.
    /// </summary>
    public static class ResearchReplay
    {
        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            if (!a.TryGetValue("from", out var from) || !a.TryGetValue("out", out var outFile)) { e.WriteLine("research-replay --from CHECKPOINT --days N --out RECORDING.json [--every 20] [--compact 1] [--max-mb M] [--allow-code-change]"); return Cli.Usage; }
            var ci = CultureInfo.InvariantCulture;
            int days = a.TryGetValue("days", out var dv) ? int.Parse(dv, ci) : 1;
            try
            {
                var r = Replay(from, days, outFile, a.TryGetValue("every", out var ev) ? int.Parse(ev, ci) : 20, a.TryGetValue("compact", out var cv) ? int.Parse(cv, ci) : 0,
                    a.TryGetValue("max-mb", out var mv) ? int.Parse(mv, ci) : 0, a.ContainsKey("allow-code-change"));
                o.WriteLine(r.Message);
                return r.Mismatches > 0 ? Cli.Refused : Cli.Ok;
            }
            catch (SaveException x) { e.WriteLine("research-replay: " + x.Message); return Cli.Refused; }
        }

        public sealed class Result { public string Message; public int Compared, Mismatches; public List<(int day, string hash)> Hashes = new List<(int, string)>(); public string FinalHash; }

        public static Result Replay(string from, int days, string outFile, int every, int compact, int maxMb, bool allowCodeChange)
        {
            var (env, save) = ResearchCheckpoint.Read(from);
            string why = ResearchCheckpoint.Mismatch(env, allowCodeChange);
            if (why != null) throw new SaveException("cannot replay " + from + ": " + why);
            var spec = HeuristicRun.FromArgs(new Dictionary<string, string>(env.SpecArgs), env.Seed, "heuristic", days);
            if (ResearchWorld.SpecTuningHash(spec) != env.TuningHash) throw new SaveException("cannot replay " + from + ": the run spec does not give the saved tuning");
            var sim = ResearchWorld.Resume(save, spec);
            string h0 = sim.StateHash().ToString("x16");
            if (h0 != env.StateHash) throw new SaveException("cannot replay " + from + ": state hash after load " + h0 + " differs from the saved " + env.StateHash);
            var s = sim.State;
            int tpd = s.Setup.TicksPerDay;
            var res = new Result();
            var opt = new TraceOptions
            {
                Seed = env.Seed, Persons = 0, Days = days, Every = every, Tribes = Math.Max(1, spec.Tribes), NeedMask = spec.NeedMask, Spec = spec,
                BrainKind = BrainKind.Heuristic, BrainLabel = "heuristic", Designs = spec.Designs, Compact = compact, MaxMb = maxMb,
                AfterStep = w => { if (w.Tick % tpd == 0) res.Hashes.Add(((int)(w.Tick / tpd), w.StateHash().ToString("x16"))); },
            };
            var world = new UnifiedWorld(sim, new UnifiedConfig { Persons = 0, NeedMask = spec.NeedMask, BrainKind = BrainKind.Heuristic, Designs = spec.Designs, Tribes = opt.Tribes, Spec = spec }, env.Seed);
            opt.Persons = Math.Max(1, world.People.Count / opt.Tribes);
            if (env.Tick % tpd != 0) throw new SaveException("research-replay starts at a day boundary (checkpoint tick " + env.Tick + " is mid-day)");
            string json = TraceExporter.Run(opt, out ulong fin, world);
            var dir = Path.GetDirectoryName(Path.GetFullPath(outFile)); if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(outFile, json);
            res.FinalHash = fin.ToString("x16");
            File.WriteAllText(outFile + ".hashes.csv", "day,hash\n" + string.Concat(res.Hashes.Select(x => x.day.ToString(CultureInfo.InvariantCulture) + "," + x.hash + "\n")));
            // compare with the run's own day-end hashes when the checkpoint is in a run directory
            string runDir = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(from)));
            string hf = runDir == null ? null : Path.Combine(runDir, "hashes.csv");
            if (hf != null && File.Exists(hf))
            {
                var orig = new Dictionary<int, string>();
                foreach (var line in File.ReadLines(hf).Skip(1)) { var p = line.Split(','); if (p.Length == 3) orig[int.Parse(p[0], CultureInfo.InvariantCulture)] = p[2]; }
                foreach (var (day, hash) in res.Hashes) if (orig.TryGetValue(day, out var oh)) { res.Compared++; if (oh != hash) res.Mismatches++; }
            }
            res.Message = $"research-replay: {days} days from day {env.Day} (tick {env.Tick}), {world.People.Count} persons, {json.Length / 1048576.0:0.0} MB -> {outFile}; final hash {res.FinalHash}; "
                + (res.Compared > 0 ? $"{res.Compared} day-end hashes compared with the run's hashes.csv, {res.Mismatches} differ" : "no run hashes.csv to compare with");
            return res;
        }
    }
}
