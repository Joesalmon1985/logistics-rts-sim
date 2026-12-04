using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace God.Game
{
    /// <summary>
    /// D28 E5: how the "Watch the living island" replay starts. It lives in the Main scene: when a recording is asked for (the start
    /// card's button, the replay's own file list, or <c>-replay [path]</c> on the command line) the bootstrap hands the scene over
    /// (<see cref="TryTakeOver"/>) before it deals any game, so the other game modes are untouched. <c>-replay</c> with no path plays
    /// the shipped sample; <c>-replaydir DIR</c> adds a folder to the in-game file list; <c>-replaysmoke [frames]</c> (batch mode)
    /// plays the whole recording in that many frames, logs timings and quits (exit 0 = no errors).
    /// </summary>
    public static class LivingIslandLaunch
    {
        public const string SamplesFolderName = "LivingIsland";
        public const string DefaultSampleName = "sample_village_dev3_1d.json";

        /// <summary>The recording the next scene load plays (null: the normal game).</summary>
        public static string PendingPath;
        private static bool _argsRead;

        public static string SamplesFolder => Path.Combine(Application.streamingAssetsPath, SamplesFolderName);
        public static string DefaultSample => Path.Combine(SamplesFolder, DefaultSampleName);

        public static string Arg(string name)
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, name);
            if (i < 0) return null;
            return i + 1 < a.Length && !a[i + 1].StartsWith("-") ? a[i + 1] : "";
        }

        /// <summary>Called first thing by <see cref="GodBootstrap"/>'s Awake: true when this scene load is a replay (the bootstrap then stops).</summary>
        public static bool TryTakeOver(GodBootstrap boot)
        {
            string path = PendingPath;
            PendingPath = null;
            if (path == null && !_argsRead)
            {
                _argsRead = true;
                string a = Arg("-replay");
                if (a != null) path = a.Length > 0 ? a : DefaultSample;
            }
            if (path == null) return false;
            boot.enabled = false;
            LivingIslandReplay.Create(path, boot.transform.parent);
            return true;
        }

        /// <summary>Reloads the Main scene into a replay of a recording (null: the shipped sample).</summary>
        public static void Launch(string path)
        {
            PendingPath = string.IsNullOrEmpty(path) ? DefaultSample : path;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
        }

        /// <summary>Leaves the replay for the normal start card.</summary>
        public static void BackToGame()
        {
            PendingPath = null; _argsRead = true;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
        }

        /// <summary>Folders the in-game list shows: the samples, the current recording's folder, <c>-replaydir</c>, and in the editor LocalData.</summary>
        public static List<string> Folders(string current)
        {
            var l = new List<string>();
            void Add(string d) { if (string.IsNullOrEmpty(d)) return; try { d = Path.GetFullPath(d); } catch { return; } if (Directory.Exists(d) && !l.Contains(d)) l.Add(d); }
            Add(SamplesFolder);
            if (!string.IsNullOrEmpty(current)) Add(Path.GetDirectoryName(current));
            Add(Arg("-replaydir"));
#if UNITY_EDITOR
            Add(Path.Combine(Application.dataPath, "..", "LocalData"));
#endif
            return l;
        }

        /// <summary>Recording files (*.json) in a folder, largest last is not assumed: sorted by name.</summary>
        public static List<FileInfo> Files(string folder)
        {
            var l = new List<FileInfo>();
            try { foreach (var f in new DirectoryInfo(folder).GetFiles("*.json")) l.Add(f); } catch (System.Exception) { }
            l.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            return l;
        }
    }
}
