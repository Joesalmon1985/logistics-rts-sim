using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;

namespace God.Train.Heuristic
{
    /// <summary>
    /// D27 WP5 report helpers (observer and report code only; nothing here writes sim state).
    /// <para><b>Observed-strategy classifier.</b> The thresholds below are ARBITRARY, fixed for comparability between runs, not derived from
    /// the sim and not tuned. A founder is assigned the first rule that holds:
    /// aggressive when hostile >= 3 and hostile >= cooperative; cooperative when cooperative >= 3; productive when goods_made >= 3 or
    /// labour >= 20; otherwise subsistence. hostile = threats made + strikes given + coercive acquisitions; cooperative = hand-overs given +
    /// exchanges + teaches + promises kept. Takes from persons and strikes received are reported but not part of the score.</para>
    /// </summary>
    public static class FounderReport
    {
        public const int HostileMin = 3, CooperativeMin = 3, GoodsMadeMin = 3, LabourMin = 20;
        public static readonly string[] Strategies = { "aggressive", "cooperative", "productive", "subsistence" };

        public static Dictionary<string, object> ThresholdsDoc() => new Dictionary<string, object>
        {
            ["note"] = "ARBITRARY thresholds, fixed for comparability, not tuned and not derived from the sim; first rule that holds wins",
            ["aggressive"] = "hostile >= " + HostileMin + " and hostile >= cooperative",
            ["cooperative"] = "cooperative >= " + CooperativeMin,
            ["productive"] = "goods_made >= " + GoodsMadeMin + " or labour >= " + LabourMin,
            ["subsistence"] = "none of the above",
            ["hostile"] = "threats_made + strikes_given + acq_coercive",
            ["cooperative_score"] = "hand_overs_given + exchanges + teaches + promises_kept",
        };

        public static long Hostile(Dictionary<string, object> f) => L(f, "threats_made") + L(f, "strikes_given") + L(f, "acq_coercive");
        public static long Coop(Dictionary<string, object> f) => L(f, "hand_overs_given") + L(f, "exchanges") + L(f, "teaches") + L(f, "promises_kept");

        public static string Classify(Dictionary<string, object> f)
        {
            long h = Hostile(f), c = Coop(f);
            if (h >= HostileMin && h >= c) return "aggressive";
            if (c >= CooperativeMin) return "cooperative";
            if (L(f, "goods_made") >= GoodsMadeMin || L(f, "labour") >= LabourMin) return "productive";
            return "subsistence";
        }

        private static long L(Dictionary<string, object> f, string k) => f.TryGetValue(k, out var v) && v != null ? Convert.ToInt64(v) : 0;

        /// <summary>Adds the D27 columns to a founder row (the row already has goods_made, exchanges, archetype).</summary>
        public static void AddD27(Dictionary<string, object> row, Npc n, long takesPersons, long teaches, long labour, int strikesGiven, int strikesTaken, int handedGiven, int handedGot,
            SortedDictionary<string, int> acquired, HeuristicMind m)
        {
            int Acq(string k) => acquired != null && acquired.TryGetValue(k, out int q) ? q : 0;
            row["faction"] = n != null ? (int)n.Faction : -1;
            row["threats_made"] = m != null ? m.ThreatsMade : 0;
            row["strikes_given"] = strikesGiven; row["strikes_received"] = strikesTaken;
            row["takes_from_persons"] = takesPersons;
            row["acq_ordinary"] = Acq("ordinary"); row["acq_unfamiliar"] = Acq("unfamiliar"); row["acq_coercive"] = Acq("coercive");
            row["hand_overs_given"] = handedGiven; row["hand_overs_received"] = handedGot;
            row["teaches"] = teaches;
            row["promises_kept"] = m != null ? m.Kept : 0; row["promises_broken"] = m != null ? m.BrokeOwn : 0;
            row["labour"] = labour;
            row["mind_mean_trust"] = m != null && m.Trust.Count > 0 ? Math.Round(m.Trust.Values.Average(), 1) : 0.0; // -1000..1000 over the people it has dealt with
            row["mind_trust_known"] = m != null ? m.Trust.Count : 0;
            row["mind_grudges"] = m != null ? m.Grudge.Count(g => g.Value > 0) : 0;
            row["mind_broken_promise_memory"] = m != null ? m.Broken.Values.Sum() : 0; // promises others broke to it
            row["mind_broken_promisers"] = m != null ? m.Broken.Count(g => g.Value > 0) : 0;
            row["observed_strategy"] = Classify(row);
        }

        /// <summary>Per-group means. Keys the group table reports.</summary>
        private static readonly string[] MeanKeys = { "children", "descendants", "goods_made", "strikes_given", "threats_made", "hand_overs_given", "exchanges", "labour" };

        private static Dictionary<string, object> G(List<Dictionary<string, object>> l)
        {
            int n = l.Count;
            var d = new Dictionary<string, object> { ["founders"] = n, ["survival_share"] = n > 0 ? Math.Round(l.Count(f => (bool)f["alive_end"]) / (double)n, 3) : 0 };
            foreach (var k in MeanKeys) d[k + "_mean"] = n > 0 ? Math.Round(l.Average(f => (double)L(f, k)), 2) : 0;
            return d;
        }

        public static void AddTables(Dictionary<string, object> d, List<Dictionary<string, object>> all)
        {
            d["strategy_thresholds"] = ThresholdsDoc();
            var ax = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var g in all.GroupBy(f => ((string)f["archetype"] == "" ? "none" : (string)f["archetype"]) + "|" + (string)f["observed_strategy"]).OrderBy(g => g.Key, StringComparer.Ordinal)) ax[g.Key] = G(g.ToList());
            d["archetype_x_strategy"] = ax;
            var st = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var g in all.GroupBy(f => (string)f["observed_strategy"]).OrderBy(g => g.Key, StringComparer.Ordinal)) st[g.Key] = G(g.ToList());
            d["observed_strategy"] = st;
            var fa = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var g in all.GroupBy(f => L(f, "faction")).OrderBy(g => g.Key)) fa["faction_" + g.Key] = G(g.ToList());
            d["by_faction"] = fa;
        }

        /// <summary>The population ledger by reason per ware (non-zero cells), plus the allowance-waste counts and the P2-3 crop-rot counts
        /// (<see cref="CropRotted"/> events and the units those crops would have yielded at most).</summary>
        public static Dictionary<string, object> LedgerOf(GodState s, long allowWasted, long allowWastedUnits, long cropRotted, long cropRottedUnits)
        {
            var led = s.Population.Ledger;
            var prod = new SortedDictionary<string, SortedDictionary<string, long>>(StringComparer.Ordinal);
            var cons = new SortedDictionary<string, SortedDictionary<string, long>>(StringComparer.Ordinal);
            for (int w = 0; w < Wares.PersonalCount; w++)
            {
                string wn = ((Ware)w).ToString();
                for (int r = 0; r < GoodsLedger.ProduceReasons; r++) { long v = led.ProducedBy((ProduceReason)r, (Ware)w); if (v != 0) { if (!prod.TryGetValue(wn, out var m)) prod[wn] = m = new SortedDictionary<string, long>(StringComparer.Ordinal); m[((ProduceReason)r).ToString()] = v; } }
                for (int r = 0; r < GoodsLedger.ConsumeReasons; r++) { long v = led.ConsumedBy((ConsumeReason)r, (Ware)w); if (v != 0) { if (!cons.TryGetValue(wn, out var m)) cons[wn] = m = new SortedDictionary<string, long>(StringComparer.Ordinal); m[((ConsumeReason)r).ToString()] = v; } }
            }
            return new Dictionary<string, object> { ["produced"] = prod, ["consumed"] = cons, ["allowance_wasted_events"] = allowWasted, ["allowance_wasted_units"] = allowWastedUnits, ["crop_rot_events"] = cropRotted,
                ["crop_rot_units"] = cropRottedUnits, ["crop_rot_note"] = "P2-3 CropRotted: ripe crop left past CropRotTicks, or its field removed; units = the most it would have yielded" };
        }

        /// <summary>The time-budget observer's summary: shares of living ticks, whole run and per founder archetype (other persons: "born").</summary>
        public static Dictionary<string, object> TimeBudgetOf(TimeBudgetObserver tb, List<int> founders, List<Dictionary<string, object>> rows)
        {
            var N = TimeBudgetObserver.Names;
            Dictionary<string, object> Shares(long[] t) { long sum = t.Sum(); var d = new Dictionary<string, object> { ["living_ticks"] = sum }; for (int i = 0; i < N.Length; i++) d[N[i]] = sum > 0 ? Math.Round((double)t[i] / sum, 4) : 0; return d; }
            var arch = new Dictionary<int, string>();
            foreach (var r in rows) arch[Convert.ToInt32(r["id"])] = (string)r["archetype"] == "" ? "founders" : (string)r["archetype"];
            var by = new SortedDictionary<string, long[]>(StringComparer.Ordinal); var cnt = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var kv in tb.ByPerson.OrderBy(k => k.Key))
            {
                string g = arch.TryGetValue(kv.Key, out var a) ? a : "born";
                if (!by.TryGetValue(g, out var t)) { by[g] = t = new long[TimeBudgetObserver.Count]; cnt[g] = 0; }
                cnt[g]++; for (int i = 0; i < t.Length; i++) t[i] += kv.Value[i];
            }
            var ba = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var kv in by) { var d = Shares(kv.Value); d["persons"] = cnt[kv.Key]; ba[kv.Key] = d; }
            return new Dictionary<string, object> { ["label"] = "D24 time budget: share of living person-ticks per category (observer)", ["all"] = Shares(tb.Ticks), ["by_archetype"] = ba,
                ["person_days"] = tb.PersonDays, ["day_sum_violations"] = tb.Violations, ["travel_by_goal"] = tb.TravelByGoal };
        }
    }
}
