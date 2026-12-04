using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using God.Sim;
using God.Sim.Unified;
using Newtonsoft.Json;

namespace God.Train.Research
{
    /// <summary>
    /// D28 WP3 W3-3: the checkpoint envelope (line 1 of a checkpoint file): what wrote the save and where the run stood. A resume
    /// refuses a mismatch of the format, the save version, the unified layout, the catalogue or the tuning the run spec gives, and
    /// (unless allowed) of the code; it recomputes the state hash after load and refuses a difference.
    /// </summary>
    public sealed class CheckpointEnvelope
    {
        public const string CurrentFormat = "god-research-checkpoint/1";
        public string Format = CurrentFormat;
        public string CodeHash, GitCommit, Catalogue;
        public int CatalogueObjects, CatalogueBuildings, SaveVersion, Layout;
        public string TuningHash;
        /// <summary>The run spec options (sorted, runner-only options left out) and the seed: <c>HeuristicRun.FromArgs</c> of these
        /// rebuilds the spec.</summary>
        public SortedDictionary<string, string> SpecArgs;
        public long Seed;
        /// <summary>The runner options in force (stats cadence, ring, samples, checkpoints...): a resume keeps them unless given again.</summary>
        public SortedDictionary<string, string> RunnerArgs;
        public long Tick; public int Day;
        public string StateHash;
        /// <summary>The caller's clock (for people only; never compared).</summary>
        public string WrittenAt;
    }

    /// <summary>
    /// A checkpoint file: gzip (or plain text when the name does not end in .gz) holding line 1, the <see cref="CheckpointEnvelope"/>
    /// JSON, then the <see cref="SaveFile"/> JSON streamed (the same JSON as <see cref="SaveFile.ToJson"/>). Written to a temporary
    /// file, flushed to disk, then renamed, so a crash never leaves a half checkpoint under the final name.
    /// </summary>
    public static class ResearchCheckpoint
    {
        public static void Write(string path, CheckpointEnvelope env, SaveFile save)
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(path));
            Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
            {
                Stream body = path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) ? new GZipStream(fs, CompressionLevel.Fastest, true) : (Stream)fs;
                using (var w = new StreamWriter(body, new UTF8Encoding(false), 1 << 20, true) { NewLine = "\n" })
                {
                    w.WriteLine(JsonConvert.SerializeObject(env, Formatting.None));
                    save.WriteTo(w);
                    w.Flush();
                }
                if (body != fs) body.Dispose();
                fs.Flush(true);
            }
            File.Move(tmp, path, true);
        }

        public static CheckpointEnvelope ReadEnvelope(string path)
        {
            using (var r = Open(path)) return ParseEnvelope(r.ReadLine(), path);
        }

        public static (CheckpointEnvelope env, SaveFile save) Read(string path)
        {
            using (var r = Open(path))
            {
                var env = ParseEnvelope(r.ReadLine(), path);
                var save = SaveFile.ReadFrom(r);
                return (env, save);
            }
        }

        private static StreamReader Open(string path)
        {
            var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20);
            Stream body = path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) ? new GZipStream(fs, CompressionMode.Decompress) : (Stream)fs;
            return new StreamReader(body, new UTF8Encoding(false), false, 1 << 20);
        }

        private static CheckpointEnvelope ParseEnvelope(string line, string path)
        {
            CheckpointEnvelope env = null;
            try { if (!string.IsNullOrEmpty(line)) env = JsonConvert.DeserializeObject<CheckpointEnvelope>(line); } catch { }
            if (env == null || env.Format != CheckpointEnvelope.CurrentFormat) throw new SaveException("Not a research checkpoint (" + path + ").");
            return env;
        }

        /// <summary>The envelope of the running sim (the state hash is computed here: one full hash per checkpoint).</summary>
        public static CheckpointEnvelope Envelope(GodSim sim, SortedDictionary<string, string> specArgs, SortedDictionary<string, string> runnerArgs, long seed, string writtenAt)
        {
            var s = sim.State;
            return new CheckpointEnvelope
            {
                CodeHash = ResearchWorld.CodeHash(), GitCommit = ResearchWorld.GitCommit(), Catalogue = ArtifactLoader.CurrentCatalogueHash(),
                CatalogueObjects = God.Sim.Unified.Catalogue.Objects.Count, CatalogueBuildings = God.Sim.Unified.Catalogue.Buildings.Count,
                SaveVersion = SaveFile.CurrentVersion, Layout = s.Unification?.Layout ?? 0, TuningHash = ResearchWorld.TuningHash(s.Tuning),
                SpecArgs = specArgs, RunnerArgs = runnerArgs, Seed = seed, Tick = s.Tick, Day = (int)(s.Tick / s.Setup.TicksPerDay), StateHash = sim.StateHash().ToString("x16"), WrittenAt = writtenAt,
            };
        }

        /// <summary>Null when the checkpoint can be resumed by this build; else why not.</summary>
        public static string Mismatch(CheckpointEnvelope env, bool allowCodeChange)
        {
            if (env.SaveVersion != SaveFile.CurrentVersion) return "save version " + env.SaveVersion + " (this build: " + SaveFile.CurrentVersion + ")";
            if (env.Catalogue != ArtifactLoader.CurrentCatalogueHash() || env.CatalogueObjects != God.Sim.Unified.Catalogue.Objects.Count || env.CatalogueBuildings != God.Sim.Unified.Catalogue.Buildings.Count)
                return "catalogue " + env.Catalogue + " (" + env.CatalogueObjects + "/" + env.CatalogueBuildings + " rows) differs from this build's " + ArtifactLoader.CurrentCatalogueHash();
            if (!allowCodeChange && env.CodeHash != ResearchWorld.CodeHash()) return "code " + env.CodeHash + " differs from this build's " + ResearchWorld.CodeHash() + " (--allow-code-change to resume anyway; the continuation is then not the same run)";
            return null;
        }

        /// <summary>Keeps the newest <paramref name="keep"/> checkpoints (by name: the names sort by tick) in <paramref name="dir"/>.</summary>
        public static void Rotate(string dir, int keep)
        {
            if (keep <= 0 || !Directory.Exists(dir)) return;
            var files = Directory.GetFiles(dir, "ckpt-*").Where(f => !f.EndsWith(".tmp")).OrderBy(f => Path.GetFileName(f), StringComparer.Ordinal).ToList();
            for (int i = 0; i < files.Count - keep; i++) File.Delete(files[i]);
        }

        public static string NameFor(long tick, bool compress) => "ckpt-t" + tick.ToString("D10") + (compress ? ".json.gz" : ".json");
    }
}
