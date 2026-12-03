using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using God.Sim;
using God.Sim.Unified;

namespace God.Train.Heuristic
{
    /// <summary>One relief row of a channel, read from the catalogue (D25.20).</summary>
    public sealed class ReliefRow
    {
        public string Owner, Target, Source; public bool Basic, Periodic; public int Amount, Ticks, AcquireTicks, Slot; public double PerTick;
        public string Why;
    }

    /// <summary>One channel of the static per-need table.</summary>
    public sealed class NeedRow
    {
        public string Channel; public int Index; public string RateNote; public int RatePerDay; public int AsleepPermille; public int MulMin, MulMax; public string Modifiers;
        public List<ReliefRow> Basic = new List<ReliefRow>(), Advanced = new List<ReliefRow>();
        public ReliefRow Best; public bool NoBasic; public string Flag;
        public double UsesPerDay, PhysicalTicksPerDay, EffectiveRate; public string Category;
    }

    /// <summary>
    /// D24 / D25.20 static per-need table and the travel-free physical model for the primitive baseline. Read from <c>SimTuning</c> defaults and the generated
    /// catalogue via <see cref="CatalogueMeans"/>; no stepping. Hypotheses, not pass or fail. Runner side only.
    /// </summary>
    public static class NeedsTable
    {
        static bool Natural(CatalogueMeans cm, ObjectDef o) => o != null && !cm.Made.Contains(o.Ware);

        static ObjectDef OwnerObject(InteractionDef r)
        {
            foreach (var o in Catalogue.Objects) foreach (var x in o.Interactions) if (ReferenceEquals(x, r)) return o;
            return null;
        }

        public static List<NeedRow> Build(out int ticksPerDay, out double sleepFraction, out double sleepFractionHut)
        {
            var t = new SimTuning(); var u = t.Unification.UN1; var p = t.Population;
            int tpd = ticksPerDay = SimCalendar.DefaultTicksPerDay;
            var cm = new CatalogueMeans();
            // asleep share of the day: asleep fall S per day against the awake rise R (base plus the non-day extra; dusk and night are 35% of the day)
            double rise = p.FatiguePerDay + p.FatigueNightPerDay * 0.35;
            sleepFraction = rise / (rise + p.SleepOpenPerDay); sleepFractionHut = rise / (rise + p.SleepHutPerDay);
            int half = u.NeedVariationPermille / 2;
            var rows = new List<NeedRow>();
            for (int c = 0; c < NeedChannels.Count; c++)
            {
                var n = new NeedRow { Index = c, Channel = ((NeedChannel)c).ToString(), AsleepPermille = 1000, MulMin = 1000, MulMax = 1000 };
                if (c >= NeedChannels.FirstExtension)
                {
                    int i = c - NeedChannels.FirstExtension; n.RatePerDay = u.NeedRatesPerDay[i]; n.RateNote = "UN1.NeedRatesPerDay";
                    bool ch = c == (int)NeedChannel.Comfort || c == (int)NeedChannel.Room;
                    n.AsleepPermille = ch ? 1000 : u.NeedSleepPermille;
                    bool trait = c == (int)NeedChannel.Social || c == (int)NeedChannel.Fun || c == (int)NeedChannel.Comfort;
                    int age = c == (int)NeedChannel.Thirst || c == (int)NeedChannel.Bladder ? Math.Max(u.ChildExtraPermille, u.ElderExtraPermille) : 0;
                    n.MulMin = 1000 - half - (trait ? half : 0); n.MulMax = 1000 + half + (trait ? half : 0) + age;
                    n.Modifiers = "hash variation +-" + half + (trait ? ", temperament +-" + half : "") + (age > 0 ? ", child +" + u.ChildExtraPermille + " / elder +" + u.ElderExtraPermille : "") + "; asleep rate x" + n.AsleepPermille / 1000.0;
                }
                else switch ((NeedChannel)c)
                {
                    case NeedChannel.Hunger: n.RatePerDay = p.HungerPerDay; n.RateNote = "Population.HungerPerDay (+" + p.HungerWorkPerDay + " while working)"; n.Modifiers = "household hook: child eats less, pregnant mother more (not tabulated); work +" + p.HungerWorkPerDay; break;
                    case NeedChannel.Energy: n.RatePerDay = p.FatiguePerDay; n.RateNote = "Population.FatiguePerDay (+" + p.FatigueWorkPerDay + " work, +" + p.FatigueWalkPerDay + " walk, +" + p.FatigueNightPerDay + " awake at dusk/night)"; n.Modifiers = "falls " + p.SleepOpenPerDay + "/day asleep in the open, " + p.SleepHutPerDay + " in a hut or covered"; break;
                    case NeedChannel.Warmth: n.RatePerDay = u.NightColdOpenPerDay; n.RateNote = "UN1.NightColdOpenPerDay, night only, open air"; n.Modifiers = "falls " + p.ColdDayFallPerDay + "/day by day, " + p.ColdHutFallPerDay + " covered; worn goods remove a permille of the night rise"; break;
                    case NeedChannel.Safety: n.RatePerDay = 0; n.RateNote = "event driven (+" + p.FearSeenEnemy + " per think with an enemy soldier in sight), falls " + p.FearFallPerDay + "/day"; n.Modifiers = "none in peace"; break;
                    default: n.RatePerDay = 0; n.RateNote = "state driven (injury level or a decaying extra), falls " + p.PainFallPerDay + "/day (" + p.PainRestFallPerDay + " resting)"; n.Modifiers = "none in peace"; break;
                }
                foreach (var m in cm.ByNeed[c])
                {
                    var rr = new ReliefRow { Amount = m.Amount, Ticks = m.Row != null ? m.Row.Ticks : tpd, Periodic = m.Periodic, Slot = m.Row != null ? m.Row.Slot : -1, Target = m.Kind.ToString(), Source = m.Source.ToString() };
                    if (m.Row != null && God.Sim.Unified.PrimitiveRows.Is(m.Row)) { rr.Owner = "BARE hands"; rr.Basic = true; rr.Why = "D26 bare-hands Self row (no goods, no building)"; }
                    else if (m.Row == null) { rr.Owner = "SLEEP primitive"; rr.Amount = p.SleepOpenPerDay; rr.Ticks = tpd; rr.Basic = true; rr.Why = "body control; per day asleep, open air (hut " + p.SleepHutPerDay + ")"; }
                    else
                    {
                        var own = OwnerObject(m.Row); bool bld = own == null;
                        rr.Owner = own != null ? "OBJ " + own.Ware : "BLD " + m.Cat;
                        bool madeSrc = m.Source != Ware.None && cm.Made.Contains(m.Source);
                        bool fixtureNeedsInstall = m.Kind == God.Sim.Unified.TargetKind.Fixture && !Natural(cm, own);
                        rr.Basic = !bld && Natural(cm, own) && !madeSrc && !fixtureNeedsInstall;
                        rr.Why = bld ? "needs a building" : !Natural(cm, own) ? "made object" : madeSrc ? "made source ware" : fixtureNeedsInstall ? "installed fixture" : "no made-object or building prerequisite";
                    }
                    if (m.Source != Ware.None && cm.ByWare.TryGetValue((int)m.Source, out var wm))
                    {
                        var w0 = wm.FirstOrDefault(x => x.Row != null && (x.Effect == EffectKind.Forage || x.Effect == EffectKind.CollectRaw || x.Effect == EffectKind.Herd));
                        if (w0 != null) rr.AcquireTicks = (w0.Row.Ticks + Math.Max(1, w0.Units) - 1) / Math.Max(1, w0.Units); // the forage or collect row, per unit
                    }
                    rr.PerTick = rr.Ticks + rr.AcquireTicks > 0 ? (double)rr.Amount / (rr.Ticks + rr.AcquireTicks) : 0;
                    (rr.Basic ? n.Basic : n.Advanced).Add(rr);
                }
                n.Best = n.Basic.OrderByDescending(r => r.PerTick).ThenBy(r => r.Owner, StringComparer.Ordinal).FirstOrDefault();
                n.NoBasic = n.Best == null;
                if (n.NoBasic) n.Flag = c == (int)NeedChannel.Safety || c == (int)NeedChannel.Pain ? "FLAG no catalogue relief; falls by itself in peace" : "FLAG no basic relief in the catalogue";
                rows.Add(n);
            }
            // physical model (travel-free): effective awake-equivalent rate, uses per day, ticks
            foreach (var n in rows)
            {
                n.Category = n.Index == (int)NeedChannel.Energy ? "sleep" : n.Index == (int)NeedChannel.Hunger || n.Index == (int)NeedChannel.Thirst ? "food_and_water" : "other_needs";
                if (n.Best == null) continue;
                if (n.Index == (int)NeedChannel.Energy) { n.UsesPerDay = 1; n.PhysicalTicksPerDay = sleepFraction * tpd; n.EffectiveRate = rise; continue; }
                double rate = n.Index == (int)NeedChannel.Warmth ? n.RatePerDay * 0.25 : n.RatePerDay; // night is 25% of the day
                double sleepAdj = 1 - sleepFraction * (1 - n.AsleepPermille / 1000.0);
                n.EffectiveRate = rate * sleepAdj;
                n.UsesPerDay = n.Best.Amount > 0 ? n.EffectiveRate / n.Best.Amount : 0;
                n.PhysicalTicksPerDay = n.UsesPerDay * (n.Best.Ticks + n.Best.AcquireTicks);
            }
            return rows;
        }

        static string RowKey(NeedRow n) => n.Index == (int)NeedChannel.Energy ? "sleep" : n.Best.Owner + "|" + n.Best.Target + "|" + n.Best.Ticks + "|" + n.Best.Source + "|" + n.Best.Slot;

        /// <summary>Ticks per person-day, travel-free, by observer category. A best basic row shared by several channels counts once, at the largest need.</summary>
        public static Dictionary<string, double> PhysicalByCategory(List<NeedRow> rows, out double total)
        {
            var d = new Dictionary<string, double>();
            var seen = new Dictionary<string, double>();
            foreach (var n in rows.Where(r => r.Best != null)) { var k = RowKey(n); if (!seen.TryGetValue(k, out var v) || v < n.PhysicalTicksPerDay) seen[k] = n.PhysicalTicksPerDay; }
            foreach (var n in rows.Where(r => r.Best != null))
            {
                var k = RowKey(n); if (!seen.ContainsKey(k)) continue;
                d[n.Category] = (d.TryGetValue(n.Category, out var v) ? v : 0) + seen[k]; seen.Remove(k);
            }
            total = d.Values.Sum();
            return d;
        }

        public static string Markdown(List<NeedRow> rows, int tpd, double sleepFrac, double sleepFracHut)
        {
            var sb = new StringBuilder();
            sb.AppendLine("| channel | rate/day | asleep permille | NeedMul range | basic reliefs (owner: amount / ticks = per tick) | advanced reliefs | best basic | uses/day | travel-free ticks/day |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|");
            foreach (var n in rows)
            {
                string F(ReliefRow r) => r.Owner + (r.Source != "None" ? " (" + r.Source + ")" : "") + ": " + r.Amount + " / " + r.Ticks + (r.AcquireTicks > 0 ? "+" + r.AcquireTicks + " acquire" : "") + " = " + r.PerTick.ToString("F2");
                string bas = n.Basic.Count == 0 ? "none" : string.Join("; ", n.Basic.Select(F));
                int owners = n.Advanced.Select(r => r.Owner).Distinct().Count();
                string adv = n.Advanced.Count == 0 ? "none" : n.Advanced.Count + " rows (" + string.Join(", ", n.Advanced.Select(r => r.Owner).Distinct().Take(6)) + (owners > 6 ? ", ..." : "") + ")";
                string best = n.Best != null ? n.Best.Owner : (n.Flag ?? "flag");
                sb.AppendLine("| " + n.Channel + " | " + (n.RatePerDay > 0 ? n.RatePerDay.ToString() : "event/state") + " | " + n.AsleepPermille + " | " + n.MulMin + "-" + n.MulMax + " | " + bas + " | " + adv + " | " + best + " | " + (n.Best != null ? n.UsesPerDay.ToString("F2") : "-") + " | " + (n.Best != null ? n.PhysicalTicksPerDay.ToString("F0") : "-") + " |");
            }
            sb.AppendLine();
            sb.AppendLine("Ticks per day " + tpd + "; sleep fraction " + (sleepFrac * 100).ToString("F1") + "% open air, " + (sleepFracHut * 100).ToString("F1") + "% in a hut (awake fatigue rise = base + 35% x night extra).");
            return sb.ToString();
        }

        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            var rows = Build(out int tpd, out double sf, out double sfh);
            var phys = PhysicalByCategory(rows, out double total);
            string json = a.TryGetValue("json", out var jv) && jv != "1" ? jv : "out/d24/needs.json";
            string md = a.TryGetValue("md", out var mv) && mv != "1" ? mv : "out/d24/needs.md";
            var doc = new Dictionary<string, object>
            {
                ["label"] = "D24 per-need table and travel-free physical model (static, from tuning defaults and the catalogue; hypotheses, not pass or fail)",
                ["ticks_per_day"] = tpd, ["sleep_fraction_open"] = Math.Round(sf, 4), ["sleep_fraction_hut"] = Math.Round(sfh, 4),
                ["travel"] = "not included: no median source distance from the observer; physical ticks are travel-free",
                ["channels"] = rows, ["physical_ticks_per_person_day_by_category"] = phys, ["physical_total_ticks_per_person_day"] = Math.Round(total, 1),
            };
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(json)));
            File.WriteAllText(json, Newtonsoft.Json.JsonConvert.SerializeObject(doc, Newtonsoft.Json.Formatting.Indented));
            string table = Markdown(rows, tpd, sf, sfh);
            File.WriteAllText(md, table);
            o.Write(table);
            foreach (var kv in phys.OrderBy(k => k.Key, StringComparer.Ordinal)) o.WriteLine(kv.Key.PadRight(20) + kv.Value.ToString("F0") + " ticks/day (" + (kv.Value * 100 / tpd).ToString("F1") + "%)");
            o.WriteLine("physical total " + total.ToString("F0") + " ticks/day (" + (total * 100 / tpd).ToString("F1") + "%), travel-free");
            return 0;
        }
    }
}
