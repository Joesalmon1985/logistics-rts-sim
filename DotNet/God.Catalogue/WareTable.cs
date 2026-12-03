using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace God.Catalogue
{
    /// <summary>The ware enum of Economy/Wares.cs (and the Terrain enum of Board/HexCoord.cs) read as text, so the generator names only existing ids.</summary>
    public sealed class WareTable
    {
        public readonly Dictionary<string, int> Ids = new Dictionary<string, int>();
        public readonly HashSet<string> Unique = new HashSet<string>();
        public readonly Dictionary<string, int> Terrains = new Dictionary<string, int>();
        /// <summary>P2-0: the integer constants of <c>Wares</c> (PersonalCount, IdBits, UnifiedFirst/Last and the era blocks
        /// <c>PrehistoricFirst</c> ... <c>ReservedLast</c>), read from the same file so the tool never hard-codes a block.</summary>
        public readonly Dictionary<string, int> Constants = new Dictionary<string, int>();

        /// <summary>P2-0: the era blocks new ware ids come from, in id order (name, first, last).</summary>
        public static readonly string[] Eras = { "Prehistoric", "Historical", "Modern", "Futuristic" };

        public static WareTable Load(string waresCsPath, string hexCoordCsPath = null)
        {
            var t = new WareTable();
            string text = File.ReadAllText(waresCsPath);
            int s = text.IndexOf("public enum Ware"); int e = text.IndexOf("}", s);
            foreach (Match m in Regex.Matches(text.Substring(s, e - s), @"^\s*([A-Za-z0-9_]+)\s*=\s*(\d+)\s*,", RegexOptions.Multiline))
                t.Ids[m.Groups[1].Value] = int.Parse(m.Groups[2].Value);
            int u = text.IndexOf("public static bool IsUnique"); int ue = text.IndexOf("default:", u);
            foreach (Match m in Regex.Matches(text.Substring(u, ue - u), @"case Ware\.([A-Za-z0-9_]+):")) t.Unique.Add(m.Groups[1].Value);
            int c = text.IndexOf("public static class Wares");
            if (c >= 0)
                foreach (Match m in Regex.Matches(text.Substring(c), @"\b(PersonalCount|IdBits|[A-Z][A-Za-z0-9]*(?:First|Last))\s*=\s*(\d+)"))
                    if (!t.Constants.ContainsKey(m.Groups[1].Value)) t.Constants[m.Groups[1].Value] = int.Parse(m.Groups[2].Value);
            if (hexCoordCsPath != null)
            {
                string h = File.ReadAllText(hexCoordCsPath);
                int ts = h.IndexOf("public enum Terrain"); int te = h.IndexOf("}", ts);
                foreach (Match m in Regex.Matches(h.Substring(ts, te - ts), @"^\s*([A-Za-z0-9_]+)\s*=\s*(\d+)\s*,", RegexOptions.Multiline))
                    t.Terrains[m.Groups[1].Value] = int.Parse(m.Groups[2].Value);
            }
            return t;
        }

        public bool Has(string name) => Ids.ContainsKey(name);
        public int Id(string name) => Ids[name];

        /// <summary>A <c>Wares</c> constant (P2-0); throws when Wares.cs does not declare it.</summary>
        public int Const(string name) => Constants.TryGetValue(name, out int v) ? v : throw new InvalidOperationException("Wares." + name + " not found in Wares.cs");

        public int UnifiedFirst => Const("UnifiedFirst");
        public int UnifiedLast => Const("UnifiedLast");
        public int PersonalCount => Const("PersonalCount");

        /// <summary>P2-0: the id block of an era ("Prehistoric", "Historical", "Modern", "Futuristic"; case ignored).</summary>
        public (int First, int Last) EraBlock(string era)
        {
            string e = Eras.FirstOrDefault(x => string.Equals(x, era, StringComparison.OrdinalIgnoreCase));
            if (e == null) throw new InvalidOperationException("unknown era '" + era + "' (one of " + string.Join(", ", Eras) + ")");
            return (Const(e + "First"), Const(e + "Last"));
        }

        /// <summary>The era whose block holds <paramref name="id"/>, or null (legacy ids below the first block, the reserved block).</summary>
        public string EraOf(int id) => Eras.FirstOrDefault(e => id >= Const(e + "First") && id <= Const(e + "Last"));

        /// <summary>
        /// P2-0: the lowest id of the era block that no ware of Wares.cs and no id in <paramref name="taken"/> holds; throws when the
        /// block is full. Deterministic: callers allocate in manifest order. Ids are never moved or reused.
        /// </summary>
        public int NextFree(string era, ISet<int> taken = null)
        {
            var (first, last) = EraBlock(era);
            var used = new HashSet<int>(Ids.Values);
            for (int id = first; id <= last; id++) if (!used.Contains(id) && (taken == null || !taken.Contains(id))) return id;
            throw new InvalidOperationException("ware block " + era + " " + first + "-" + last + " exhausted");
        }
    }
}
