using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// P2-0 (P20_WIDEN_DESIGN_V2 section 5): a source scan of <c>Assets/God/Sim</c> that fails when code assumes a ware fits 8 bits
    /// (or the old 160 width), packs a ware into a composite key with too few bits, or adds a dense ware-indexed array outside the
    /// per-world allowlist (per-person, per-building and per-store ware tables must be sparse). Each allowed hit names its reason.
    /// </summary>
    [TestFixture]
    public class WareWidthScanTests
    {
        static string SimRoot()
        {
            var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "God", "Sim"))) d = d.Parent;
            Assert.IsNotNull(d, "repo root not found");
            return Path.Combine(d.FullName, "Assets", "God", "Sim");
        }

        static readonly (string Name, Regex Re)[] Rules =
        {
            ("ware masked to 8 bits", new Regex(@"\(int\)\s*[\w.]*\s*&\s*(255|0xFF|0xff)\b")),
            ("ware shifted by 8 into a packed word", new Regex(@"\(int\)\s*[\w.]*[Ww]are\w*\s*<<\s*8\b|<<\s*8\)?\s*\|\s*\(int\)\s*[\w.]*[Ww]are")),
            ("ware cast to byte", new Regex(@"\(byte\)\s*\(?\s*(\(int\)\s*)?[\w.]*[Ww]are\b")),
            ("table of the old literal width", new Regex(@"new\s+\w+\[\s*(256|160)\s*\]")),
            ("ware in a key with 6 bits (id * 64 + ware)", new Regex(@"\*\s*64\s*\+\s*\(int\)")),
            ("dense ware-indexed array", new Regex(@"new\s+\w+\[[^\]]*Wares\.PersonalCount")),
        };

        /// <summary>Allowed hits: (file name, rule name, reason). Dense W tables are allowed per world only.</summary>
        static readonly (string File, string Rule, string Why)[] Allowed =
        {
            ("PopulationState.cs", "dense ware-indexed array", "the goods ledger: one per world"),
            ("DivinityState.D3.cs", "dense ware-indexed array", "the miracle ledger: one per world"),
            ("InstitutionDirector.cs", "dense ware-indexed array", "a reused buffer: one per world"),
            ("PopulationInvariants.cs", "dense ware-indexed array", "transient, per invariant check"),
            ("HeuristicPolicy.Conflict.cs", "dense ware-indexed array", "diagnostic counters of the one heuristic policy per world"),
            ("HeuristicPolicy.Make.cs", "dense ware-indexed array", "the cost memo of the one heuristic policy per world"),
            ("UnifiedGoods.cs", "dense ware-indexed array", "a static table of the frozen catalogue"),
            ("GodState.Social.cs", "ware shifted by 8 into a packed word", "legacy deal hash word; an extra word is added when a ware is 256+ (neutral)"),
            ("SocialMind.cs", "ware shifted by 8 into a packed word", "legacy deal hash word; an extra word is added when a ware is 256+ (neutral)"),
            // P2-0 commit C (recorded, not in scope): TakeMiss / StoreFull keys id * 64 + ware collide for wares >= 64 already at width 160;
            // the fix (Dictionary<long,long>, key (id << Wares.IdBits) | ware) moves the D18 pins, so it is its own commit.
            ("HeuristicPolicy.cs", "ware in a key with 6 bits (id * 64 + ware)", "TakeMiss key: P2-0 commit C"),
            ("HeuristicPolicy.Make.cs", "ware in a key with 6 bits (id * 64 + ware)", "TakeMiss key: P2-0 commit C"),
            ("HeuristicPolicy.Conflict.cs", "ware in a key with 6 bits (id * 64 + ware)", "TakeMiss key: P2-0 commit C"),
            ("HeuristicPolicy.Stock.cs", "ware in a key with 6 bits (id * 64 + ware)", "TakeMiss and StoreFull keys: P2-0 commit C"),
        };

        [Test]
        public void WareWidthScan_NoEightBitWareAssumptions()
        {
            var bad = new List<string>();
            foreach (var f in Directory.GetFiles(SimRoot(), "*.cs", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
            {
                if (f.Replace('\\', '/').Contains("/Generated/")) continue;
                string name = Path.GetFileName(f);
                var lines = File.ReadAllLines(f);
                for (int i = 0; i < lines.Length; i++)
                {
                    string code = lines[i];
                    int c = code.IndexOf("//", StringComparison.Ordinal);
                    if (c >= 0) code = code.Substring(0, c);
                    if (code.TrimStart().StartsWith("*") || code.TrimStart().StartsWith("///")) continue;
                    foreach (var (rule, re) in Rules)
                        if (re.IsMatch(code) && !Allowed.Any(a => a.File == name && a.Rule == rule))
                            bad.Add(name + ":" + (i + 1) + " " + rule + ": " + lines[i].Trim());
                }
            }
            Assert.IsEmpty(bad, "P2-0: ware ids reach " + (God.Sim.Wares.PersonalCount - 1) + " (packs reserve " + God.Sim.Wares.IdBits + " bits): \n" + string.Join("\n", bad));
        }
    }
}
