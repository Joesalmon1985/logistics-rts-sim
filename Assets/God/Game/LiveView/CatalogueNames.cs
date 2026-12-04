using System.IO;
using System.Text;
using God.Recording;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace God.Game
{
    /// <summary>
    /// D28 E5 stage 4: building names for the live view, from the game's own catalogue (docs/unification/catalogue/catalogue.json,
    /// the generator's source). The player build carries a copy (StreamingAssets/LivingIsland/catalogue_names.json, written by
    /// <c>BuildWindows</c> just before the build and removed after); the editor reads the catalogue itself. Ware names are the
    /// enum names split into words, as the trace exporter writes them.
    /// </summary>
    public static class CatalogueNames
    {
        public const string FileName = "catalogue_names.json";

        public static string CatalogueFile => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "unification", "catalogue", "catalogue.json"));
        public static string ShippedFile => Path.Combine(LivingIslandLaunch.SamplesFolder, FileName);

        /// <summary>The names, or null when neither the shipped copy nor the catalogue is found.</summary>
        public static TraceStatic Load()
        {
            var st = new TraceStatic();
            try
            {
                if (File.Exists(ShippedFile)) { foreach (var kv in JObject.Parse(File.ReadAllText(ShippedFile))) if (int.TryParse(kv.Key, out int id)) st.DesignNames[id] = (string)kv.Value; }
                else if (File.Exists(CatalogueFile)) Fill(JObject.Parse(File.ReadAllText(CatalogueFile)), st);
                else return null;
            }
            catch (System.Exception e) { Debug.LogWarning("LIVEVIEW catalogue names not read: " + e.Message); return null; }
            foreach (God.Sim.Ware w in System.Enum.GetValues(typeof(God.Sim.Ware))) st.WareNames[(int)w] = Pretty(w.ToString());
            return st;
        }

        private static void Fill(JObject catalogue, TraceStatic st)
        {
            if (catalogue["buildings"] is JArray arr)
                foreach (var row in arr) { int id = (int?)row["catId"] ?? 0; string nm = (string)row["name"]; if (id != 0 && !string.IsNullOrEmpty(nm)) st.DesignNames[id] = nm; }
        }

        /// <summary>Writes the shipped copy (catId -> name) from the catalogue; false when the catalogue is missing. Editor build step.</summary>
        public static bool WriteShipped()
        {
            if (!File.Exists(CatalogueFile)) return false;
            var st = new TraceStatic();
            Fill(JObject.Parse(File.ReadAllText(CatalogueFile)), st);
            var o = new JObject();
            foreach (var kv in st.DesignNames) o[kv.Key.ToString()] = kv.Value;
            Directory.CreateDirectory(LivingIslandLaunch.SamplesFolder);
            File.WriteAllText(ShippedFile, o.ToString(Newtonsoft.Json.Formatting.None));
            return true;
        }

        /// <summary>CamelCase split into words ("CookedFish" -> "Cooked fish").</summary>
        public static string Pretty(string n)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < n.Length; i++)
            {
                char c = n[i];
                if (i > 0 && char.IsUpper(c)) { sb.Append(' '); sb.Append(char.ToLowerInvariant(c)); } else sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
