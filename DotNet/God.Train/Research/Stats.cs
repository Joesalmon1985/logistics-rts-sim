using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;

namespace God.Train.Research
{
    /// <summary>
    /// D28 WP3 W3-4: the aggregate statistics row (every <c>--stats-every</c> days), read from the state at the row's day end and from
    /// the runner's event window. Fixed columns go to stats.csv; families whose size depends on the world (generations, factions,
    /// recipes and designs known, founder lines) go to stats_long.csv as day,key,value (zero values left out). Observer only.
    /// </summary>
    public static class Stats
    {
        private static readonly string[] Pheno5 = { "fertility", "health", "lifespan", "curiosity", "learn_rate" };

        public static readonly string Columns = string.Join(",", ColumnList());

        private static IEnumerable<string> ColumnList()
        {
            foreach (var c in new[] { "day", "from_day", "alive", "adults", "children", "infants", "elders", "ever", "alive_min", "alive_max", "births", "conceptions", "matured", "deaths" }) yield return c;
            foreach (var c in ResearchRunner.Causes.Skip(1)) yield return "d_" + c;
            foreach (var c in new[] { "gen_mean", "gen_max", "founders_alive", "lines_alive", "lines_total" }) yield return c;
            foreach (var who in new[] { "living", "newborn" })
            {
                yield return who + "_n";
                // pers_: the mind's personality (genetic + keyed draw, or the archetype's assigned weights: run.json personality_source);
                // pheno_: the inherited phenotype; arch_: the assigned archetype (archetype arm only)
                foreach (var p in ResearchRunner.PersonalityNames) { yield return who + "_pers_" + p + "_mean"; yield return who + "_pers_" + p + "_sd"; }
                foreach (var p in Pheno5) { yield return who + "_pheno_" + p + "_mean"; yield return who + "_pheno_" + p + "_sd"; }
                foreach (var a in new[] { "hawk", "dove", "retaliator" }) yield return who + "_arch_" + a;
            }
            foreach (var c in new[] { "adult_recipes_mean", "adult_designs_mean", "adults_knowing_any_design" }) yield return c;
            foreach (var c in ResearchRunner.Sources) yield return "learned_" + c;
            foreach (var c in new[] { "buildings", "sites", "hqs", "hq_sites", "cities", "roads", "ground_lots", "ground_units", "bins", "bin_units", "carried_units", "unified_hq_sites_placed", "unified_hqs_completed" }) yield return c;
        }

        public static void Row(ResearchRunner r, GodState s, int day, StreamWriter wide, StreamWriter longf)
        {
            var ci = CultureInfo.InvariantCulture;
            var W = r.St.Window;
            var row = new List<string>();
            void V(long v) => row.Add(v.ToString(ci));
            void D(double v) => row.Add(double.IsNaN(v) ? "" : Math.Round(v, 1).ToString("0.0", ci));
            var longRows = new SortedDictionary<string, long>(StringComparer.Ordinal);
            void L(string k, long v) { if (v != 0) longRows[k] = (longRows.TryGetValue(k, out var q) ? q : 0) + v; }

            var living = new List<Npc>();
            foreach (var n in s.Population.Npcs) if (Bodies.IsLivingPerson(n)) living.Add(n);
            int adults = 0, children = 0, infants = 0, elders = 0; long genSum = 0; int genMax = 0;
            foreach (var n in living)
            {
                if (n.Stage == LifeStage.Child) { if (UnifiedLife.Helpless(s, n)) infants++; else children++; } else { adults++; if (n.Stage == LifeStage.Elder) elders++; }
                int g = n.Life?.Generation ?? 0; genSum += g; if (g > genMax) genMax = g;
                L("gen." + g.ToString("D3", ci), 1); L("faction." + (int)n.Faction + ".alive", 1);
            }
            V(day); V(W.FromDay); V(living.Count); V(adults); V(children); V(infants); V(elders); V(s.Population.Npcs.Count);
            V(W.AliveMin == int.MaxValue ? living.Count : W.AliveMin); V(W.AliveMax); V(W.Births); V(W.Conceptions); V(W.Matured); V(W.Deaths);
            for (int c = 1; c < 9; c++) V(W.DeathsByCause[c]);
            D(living.Count == 0 ? double.NaN : genSum / (double)living.Count); V(genMax);
            // founder lines: living descendants per founder, through both parents (pedigree in id order: parents before children)
            var founders = r.St.Founders; var fIndex = new Dictionary<int, int>(); for (int i = 0; i < founders.Count; i++) fIndex[founders[i]] = i;
            int words = (founders.Count + 63) / 64; var bits = new Dictionary<int, ulong[]>();
            var aliveSet = new HashSet<int>(living.Select(n => n.Id));
            IEnumerable<(int id, int mother, int father)> Ped()
            {
                if (s.Population.Pedigree != null) foreach (var p in s.Population.Pedigree) yield return (p.Id, p.Mother, p.Father);
                else foreach (var n in s.Population.Npcs) yield return (n.Id, n.Life?.Mother ?? 0, n.Life?.BioFather ?? 0);
            }
            var lineLiving = new int[founders.Count];
            foreach (var (id, mo, fa) in Ped().OrderBy(x => x.id))
            {
                ulong[] b = null;
                if (fIndex.TryGetValue(id, out int fi)) { b = new ulong[words]; b[fi >> 6] |= 1UL << (fi & 63); }
                foreach (int par in new[] { mo, fa })
                    if (par != 0 && bits.TryGetValue(par, out var pb)) { if (b == null) b = new ulong[words]; for (int k = 0; k < words; k++) b[k] |= pb[k]; }
                if (b == null) continue;
                bits[id] = b;
                if (aliveSet.Contains(id)) for (int k = 0; k < founders.Count; k++) if ((b[k >> 6] & (1UL << (k & 63))) != 0) lineLiving[k]++;
            }
            int linesAlive = 0, foundersAlive = 0;
            for (int k = 0; k < founders.Count; k++) { if (lineLiving[k] > 0) linesAlive++; L("line." + founders[k].ToString("D6", ci), lineLiving[k]); if (aliveSet.Contains(founders[k])) foundersAlive++; }
            V(foundersAlive); V(linesAlive); V(founders.Count);
            // personality, phenotype and archetype: living, and the window's newborns (alive or dead) that have a mind / a life
            var newborn = W.Newborn.Select(id => s.Population.Find(id)).Where(n => n != null).ToList();
            foreach (var group in new[] { living, newborn })
            {
                // D28 W3-5: the personality of a mind, or of a released mind (a newborn of the window who died a day or more ago)
                var minds = new List<HeuristicPersonality>();
                foreach (var n in group) if (s.Unification.PersonalityOf(n.Id, out var mp)) minds.Add(mp);
                V(group.Count);
                var pers = minds.Select(m => ResearchRunner.Personality(m)).ToList();
                for (int k = 0; k < 9; k++) { MeanSd(pers.Select(p => (double)p[k]), out double mu, out double sd); D(mu); D(sd); }
                var ph = group.Where(n => n.Life != null).Select(n => new double[] { n.Life.Pheno.Fertility, n.Life.Pheno.Health, n.Life.Pheno.Lifespan, n.Life.Pheno.Curiosity, n.Life.Pheno.LearnRate }).ToList();
                for (int k = 0; k < 5; k++) { MeanSd(ph.Select(p => p[k]), out double mu, out double sd); D(mu); D(sd); }
                foreach (var a in new[] { "hawk", "dove", "retaliator" }) V(minds.Count(m => r.Archetype(m) == a));
            }
            // knowledge among living adults: means here, each recipe and design's count in the long file
            long rec = 0, des = 0; int anyDesign = 0;
            foreach (var n in living)
            {
                if (n.Stage == LifeStage.Child) continue;
                var u = s.Unification.PersonOf(n.Id); if (u == null) continue;
                int pr = ResearchRunner.Pop(u.Brain.Recipes), pd = ResearchRunner.Pop(u.Brain.Designs);
                rec += pr; des += pd; if (pd > 0) anyDesign++;
                for (int i = 0; i < u.Brain.Recipes.Length * 64; i++) if ((u.Brain.Recipes[i >> 6] & (1UL << (i & 63))) != 0) L("recipe." + i.ToString("D3", ci), 1);
                for (int i = 0; i < u.Brain.Designs.Length * 64; i++) if ((u.Brain.Designs[i >> 6] & (1UL << (i & 63))) != 0) L("design." + i.ToString("D3", ci), 1);
            }
            D(adults == 0 ? double.NaN : rec / (double)adults); D(adults == 0 ? double.NaN : des / (double)adults); V(anyDesign);
            var src = new long[ResearchRunner.Sources.Length];
            foreach (var kv in W.KnowBySource) { var parts = kv.Key.Split('.'); int ix = Array.IndexOf(ResearchRunner.Sources, parts[1]); if (ix >= 0) src[ix] += kv.Value; if (parts.Length > 2 && parts[1] == "taught") src[5] += kv.Value; if (parts.Length > 2 && parts[1] == "told") src[6] += kv.Value; L("learned." + kv.Key, kv.Value); }
            foreach (var x in src) V(x);
            foreach (var kv in W.Made) L("made." + kv.Key, kv.Value); // units crafted in the window, by ware
            if (r.Obs != null) foreach (var kv in r.Obs.Values()) L("obs." + kv.Key, kv.Value); // observer counters, cumulative from day 0
            // production and territory
            var t = s.Territory; var u0 = s.Unification;
            V(u0.Buildings.Count); V(u0.Sites.Count); V(t.Hqs.Count(h => !h.Site)); V(t.Hqs.Count(h => h.Site)); V(t.Hqs.Count(h => !h.Site && h.Citadel)); V(t.Roads.Count);
            long gu = 0; foreach (var g in s.Population.Lots) if (!g.Lot.Empty) gu += g.Lot.Count;
            long bu = 0; foreach (var b in s.Population.Bins) foreach (var l in b.Lots) if (!l.Empty) bu += l.Count;
            long cu = 0; foreach (var n in living) if (n.Carry != null) foreach (var l in n.Carry) if (!l.Empty) cu += l.Count;
            V(s.Population.Lots.Count); V(gu); V(s.Population.Bins.Count); V(bu); V(cu); V(u0.HqSitesPlaced); V(u0.HqsCompleted);
            // resources: forage places (finite ones have a cap) and raw nodes; ground lots, bins and carried units are in the wide row
            { long fp = 0, ffin = 0, fs = 0, fc = 0; foreach (var x in u0.ForagePlaces) { fp++; if (x.Cap != 0) { ffin++; fs += x.Stock; fc += x.Cap; } } L("res.forage.places", fp); L("res.forage.finite_places", ffin); L("res.forage.finite_stock", fs); L("res.forage.finite_cap", fc); }
            { long rn = 0, rs = 0, rc = 0, rt = 0, rsup = 0; foreach (var x in u0.RawNodes) { rn++; rs += x.Stock; rc += x.Cap; rt += x.TakenEver; rsup += x.SuppliedEver; } L("res.raw.nodes", rn); L("res.raw.stock", rs); L("res.raw.cap", rc); L("res.raw.taken_ever", rt); L("res.raw.supplied_ever", rsup); }
            for (int f = 0; f < s.FactionCount; f++) { L("faction." + f + ".hqs", t.Hqs.Count(h => !h.Site && (int)h.Faction == f)); L("faction." + f + ".roads", t.Roads.Count(rd => (int)rd.Faction == f)); }
            wide.Write(string.Join(",", row) + "\n");
            string ds = day.ToString(ci);
            foreach (var kv in longRows) longf.Write(ds + "," + kv.Key + "," + kv.Value.ToString(ci) + "\n");
        }

        private static void MeanSd(IEnumerable<double> xs, out double mean, out double sd)
        {
            long n = 0; double s = 0, s2 = 0;
            foreach (var x in xs) { n++; s += x; s2 += x * x; }
            if (n == 0) { mean = sd = double.NaN; return; }
            mean = s / n; sd = n > 1 ? Math.Sqrt(Math.Max(0, (s2 - s * s / n) / (n - 1))) : 0;
        }
    }
}
