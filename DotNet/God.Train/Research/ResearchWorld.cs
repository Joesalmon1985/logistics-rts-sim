using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using God.Sim;
using God.Sim.Unified;
using God.Train.Heuristic;
using Newtonsoft.Json;

namespace God.Train.Research
{
    /// <summary>
    /// D28 WP3: the research runner's world and its identity. <see cref="Build"/> is the heuristic run's world before tick 1 (the
    /// same calls in the same order as <see cref="HeuristicRun.Run"/>, heuristic arm; tested hash-equal). <see cref="Resume"/>
    /// rebuilds the sim from a checkpoint's save: the state is the whole sim, the brain's runner options are configuration and are
    /// applied again (as S7 does), and the counters the save leaves out are put back from the "counters" extra.
    /// </summary>
    public static class ResearchWorld
    {
        public static GodSim Build(HRunSpec spec)
        {
            if (spec.Arm != "heuristic") throw new ArgumentException("research: only the heuristic arm (got " + spec.Arm + ")");
            return God.Train.Bench.BenchCommand.Build(spec);
        }

        /// <summary>The sim of a loaded save, as <see cref="Build"/> would have it: no host directors (GodSim.Create attaches none),
        /// the brain options of <paramref name="spec"/>, the counters of the "counters" extra.</summary>
        public static GodSim Resume(SaveFile save, HRunSpec spec)
        {
            var sim = SimBuilder.FromSave(save, attachAi: false).Sim;
            HeuristicRun.ApplyBrain(spec, sim.State.Unification?.BrainRuntime?.Policy as HeuristicPolicy);
            HeuristicRun.ApplyRunConfig(spec, sim.State); // D28 W3-5: run configuration, applied again
            if (save.Extras.TryGetValue(Counters.Key, out var c)) Counters.Load(sim, c);
            return sim;
        }

        /// <summary>SHA-256 (hex, first 16 bytes) of a string.</summary>
        public static string Sha(string text)
        {
            using (var h = SHA256.Create()) return Hex(h.ComputeHash(Encoding.UTF8.GetBytes(text)));
        }

        private static string Hex(byte[] b) { var sb = new StringBuilder(); for (int i = 0; i < 16; i++) sb.Append(b[i].ToString("x2")); return sb.ToString(); }

        private static string _code;
        /// <summary>The code identity: SHA-256 over the bytes of the sim and trainer assemblies (no git needed; any rebuild with a
        /// change gives a new value).</summary>
        public static string CodeHash()
        {
            if (_code != null) return _code;
            using (var h = SHA256.Create())
            {
                var all = new List<byte>();
                foreach (var asm in new[] { typeof(GodSim).Assembly, typeof(ResearchWorld).Assembly })
                {
                    var p = asm.Location;
                    if (!string.IsNullOrEmpty(p) && File.Exists(p)) all.AddRange(File.ReadAllBytes(p)); else all.AddRange(Encoding.UTF8.GetBytes(asm.FullName));
                }
                return _code = Hex(h.ComputeHash(all.ToArray()));
            }
        }

        /// <summary>The tuning a spec gives (heuristic arm), hashed as the save writes it: equal to the hash of a state's own tuning
        /// when the spec reproduces it.</summary>
        public static string TuningHash(SimTuning t) => Sha(JsonConvert.SerializeObject(t, SaveFile.Settings));

        public static string SpecTuningHash(HRunSpec spec)
        {
            var t = new SimTuning(); HeuristicRun.ApplyTuning(spec, t); t.Unification.Brain.Kind = BrainKind.Heuristic;
            return TuningHash(t);
        }

        /// <summary>Best effort: the git commit of the working directory (for the record only, never compared).</summary>
        public static string GitCommit()
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo("git", "rev-parse HEAD") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
                using (var p = System.Diagnostics.Process.Start(psi)) { string s = p.StandardOutput.ReadToEnd().Trim(); p.WaitForExit(5000); return p.ExitCode == 0 ? s : "unknown"; }
            }
            catch { return "unknown"; }
        }
    }

    /// <summary>
    /// The diagnostic counters a save leaves out (they are [JsonIgnore] or live in the host-side policy and brain runtime). None is
    /// read by a rule; they are carried so that statistics built from them continue across a resume. Collected by reflection:
    /// UnifiedState's [JsonIgnore] long and long[] fields; HeuristicPolicy's public long fields, its read-only long[]/int[] arrays and
    /// its read-only SortedDictionary&lt;string,int&gt; tallies; BrainRuntime's public long fields.
    /// </summary>
    public static class Counters
    {
        public const string Key = "research.counters";

        private static IEnumerable<(string name, object holder, FieldInfo f)> Fields(GodSim sim)
        {
            var u = sim.State.Unification;
            if (u == null) yield break;
            foreach (var f in typeof(UnifiedState).GetFields(BindingFlags.Public | BindingFlags.Instance).OrderBy(x => x.Name, StringComparer.Ordinal))
                if (f.GetCustomAttribute<JsonIgnoreAttribute>() != null && (f.FieldType == typeof(long) || f.FieldType == typeof(long[]))) yield return ("u." + f.Name, u, f);
            var rt = u.BrainRuntime;
            if (rt == null) yield break;
            foreach (var f in typeof(BrainRuntime).GetFields(BindingFlags.Public | BindingFlags.Instance).OrderBy(x => x.Name, StringComparer.Ordinal))
                if (f.FieldType == typeof(long) && !f.IsInitOnly) yield return ("rt." + f.Name, rt, f);
            if (rt.Policy is HeuristicPolicy hp)
                foreach (var f in typeof(HeuristicPolicy).GetFields(BindingFlags.Public | BindingFlags.Instance).OrderBy(x => x.Name, StringComparer.Ordinal))
                {
                    bool counter = f.FieldType == typeof(long) && !f.IsInitOnly
                        || f.IsInitOnly && (f.FieldType == typeof(long[]) || f.FieldType == typeof(int[]) || f.FieldType == typeof(SortedDictionary<string, int>));
                    if (counter) yield return ("hp." + f.Name, hp, f);
                }
        }

        public static string Save(GodSim sim)
        {
            var d = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var (name, holder, f) in Fields(sim)) d[name] = f.GetValue(holder);
            return JsonConvert.SerializeObject(d);
        }

        public static void Load(GodSim sim, string json)
        {
            var d = JsonConvert.DeserializeObject<Dictionary<string, Newtonsoft.Json.Linq.JToken>>(json);
            foreach (var (name, holder, f) in Fields(sim))
            {
                if (!d.TryGetValue(name, out var tok)) continue;
                if (f.FieldType == typeof(long)) f.SetValue(holder, tok.ToObject<long>());
                else if (f.FieldType == typeof(long[])) { var src = tok.ToObject<long[]>(); var dst = (long[])f.GetValue(holder); if (dst == null || f.IsInitOnly == false && dst.Length != src.Length) f.SetValue(holder, src); else Array.Copy(src, dst, Math.Min(src.Length, dst.Length)); }
                else if (f.FieldType == typeof(int[])) { var src = tok.ToObject<int[]>(); var dst = (int[])f.GetValue(holder); Array.Copy(src, dst, Math.Min(src.Length, dst.Length)); }
                else if (f.FieldType == typeof(SortedDictionary<string, int>)) { var dst = (SortedDictionary<string, int>)f.GetValue(holder); dst.Clear(); foreach (var kv in tok.ToObject<Dictionary<string, int>>()) dst[kv.Key] = kv.Value; }
            }
        }
    }
}
