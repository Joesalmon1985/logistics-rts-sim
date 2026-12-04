using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Heuristic;

namespace God.Train.Research
{
    /// <summary>
    /// D28 WP3 W3-0: <c>god-train longrun-probe</c>, the measurement probe of the long-run audit (T1-T5, T9, T12). It changes nothing in
    /// the sim: the world is <see cref="ResearchWorld.Build"/> (the heuristic run's world), stepped and drained; at each day end it logs
    /// the id allocators (NextLotId, NextMessageId, ...), the size of every list in the state, the mind map sizes and memory. On the
    /// days of <c>--save-days</c> it streams a save into a character counter (no string) and samples per-record save sizes.
    /// Output: <c>--out DIR</c> gets <c>daily.csv</c> and <c>probe.json</c> (fit of ids per person-day and the overflow day).
    /// </summary>
    public static class LongrunProbe
    {
        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            if (a.TryGetValue("checkpoint", out var cf))
            {
                // one day-end row and save sample of a research checkpoint (for example T12 at day 60 of a research run)
                var (env, save) = ResearchCheckpoint.Read(cf);
                var cs = save.ToSim();
                var row = Row(cs.State, env.Day); row["save"] = SaveSample(cs, env.Day);
                string text = Newtonsoft.Json.JsonConvert.SerializeObject(row, Newtonsoft.Json.Formatting.Indented);
                if (a.TryGetValue("out", out var of)) { Directory.CreateDirectory(of); File.WriteAllText(Path.Combine(of, "checkpoint_row_d" + env.Day + ".json"), text); }
                o.WriteLine(text);
                return Cli.Ok;
            }
            long seed = a.TryGetValue("seed", out var sv) ? long.Parse(sv, ci) : 900001;
            var spec = HeuristicRun.FromArgs(a, seed, "heuristic", 30);
            string dir = a.TryGetValue("out", out var ov) ? ov : "out/d28/probe";
            Directory.CreateDirectory(dir);
            var saveDays = new HashSet<int>((a.TryGetValue("save-days", out var sd) ? sd : "10,20,30").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => int.Parse(x, ci)));
            var sim = ResearchWorld.Build(spec);
            if (a.TryGetValue("pad-minds", out var pm)) return PadMinds(sim, spec, int.Parse(pm, ci), dir, o);
            var s = sim.State; int tpd = s.Setup.TicksPerDay;
            var rows = new List<Dictionary<string, object>>();
            var saves = new List<Dictionary<string, object>>();
            var events = new List<SimEvent>(1024);
            var proc = Process.GetCurrentProcess();
            var wall = Stopwatch.StartNew(); var day = Stopwatch.StartNew();
            long personDays = 0; int alive0 = s.Population.AliveCount;
            int lot0 = s.Population.NextLotId, msg0 = s.Social.NextMessageId, npc0 = s.Population.NextNpcId, bin0 = s.Population.NextBinId, deal0 = s.Social.NextDealId;
            long end = (long)spec.Days * tpd;
            var t8 = new SortedDictionary<string, long>(StringComparer.Ordinal);
            for (long t = 0; t < end; t++)
            {
                sim.Step(1);
                events.Clear(); sim.DrainInto(events);
                // T8: controls applied to a person target, and those whose target is dead; refusals by control and status (no target in the event)
                foreach (var ev in events)
                {
                    if (ev is God.Sim.Unified.ControlApplied ca && ca.TargetKind == God.Sim.Unified.TargetKind.Npc)
                    {
                        var tn = s.Population.Find(ca.TargetId);
                        string k = tn == null ? "T8_applied_npc_missing." + ca.Control : !tn.Alive ? "T8_applied_dead_target." + ca.Control : "T8_applied_living_target." + ca.Control;
                        t8[k] = (t8.TryGetValue(k, out var q) ? q : 0) + 1;
                    }
                    else if (ev is God.Sim.Unified.ControlFailed cfl)
                    {
                        string k = "T8_failed." + cfl.Control + ":" + cfl.Status;
                        t8[k] = (t8.TryGetValue(k, out var q) ? q : 0) + 1;
                    }
                }
                if (t % 20 == 0) personDays += s.Population.AliveCount * 20L; // living person-ticks (sampled every 20 ticks), / tpd later
                if ((t + 1) % tpd != 0) continue;
                int d = (int)((t + 1) / tpd);
                double sec = day.Elapsed.TotalSeconds;
                var r = Row(s, d);
                r["seconds"] = Math.Round(sec, 2);
                r["person_days"] = Math.Round(personDays / (double)tpd, 1);
                proc.Refresh();
                r["heap_mb"] = Math.Round(GC.GetTotalMemory(false) / 1048576.0, 1); r["working_set_mb"] = Math.Round(proc.WorkingSet64 / 1048576.0, 1);
                r["gc2"] = GC.CollectionCount(2);
                if (saveDays.Contains(d)) saves.Add(SaveSample(sim, d));
                rows.Add(r);
                o.WriteLine($"day {d}: alive {r["alive"]} npcs {r["npcs"]} lots {r["next_lot_id"]} msgs {r["next_message_id"]} heap {r["heap_mb"]} MB, {sec:0.0} s");
                day.Restart();
            }
            // fits: ids per living person-day (whole run, and the last third, which is nearer the steady rate)
            double pd = personDays / (double)tpd;
            var last = rows[rows.Count - 1]; var third = rows[Math.Max(0, rows.Count * 2 / 3 - 1)];
            double pdLate = pd - (double)third["person_days"];
            Dictionary<string, object> Fit(string key, int start)
            {
                long endV = Convert.ToInt64(last[key]); long midV = Convert.ToInt64(third[key]);
                double rate = (endV - start) / Math.Max(pd, 1e-9), late = (endV - midV) / Math.Max(pdLate, 1e-9);
                int aliveEnd = Convert.ToInt32(last["alive"]);
                double perDayEnd = late * aliveEnd;
                double left = int.MaxValue - (double)endV;
                return new Dictionary<string, object>
                {
                    ["start"] = start, ["end"] = endV, ["per_person_day"] = Math.Round(rate, 3), ["per_person_day_late"] = Math.Round(late, 3), ["per_day_at_end"] = Math.Round(perDayEnd, 0),
                    ["overflow_day_at_end_rate"] = perDayEnd > 0 ? Math.Round(spec.Days + left / perDayEnd, 0) : -1,
                    ["overflow_day_at_350_alive"] = late > 0 ? Math.Round(spec.Days + left / (late * 350), 0) : -1,
                };
            }
            var doc = new Dictionary<string, object>
            {
                ["args"] = string.Join(" ", a.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => "--" + kv.Key + " " + kv.Value)),
                ["seed"] = seed, ["days"] = spec.Days, ["scenario"] = spec.Scenario?.ToString() ?? "wilderness", ["grid_nodes"] = s.Territory.Grid.Count,
                ["alive_start"] = alive0, ["alive_end"] = last["alive"], ["person_days"] = Math.Round(pd, 1), ["wall_seconds"] = Math.Round(wall.Elapsed.TotalSeconds, 1),
                ["state_hash"] = sim.StateHash().ToString("x16"),
                ["T1_lot_ids"] = Fit("next_lot_id", lot0), ["T2_message_ids"] = Fit("next_message_id", msg0), ["npc_ids"] = Fit("next_npc_id", npc0), ["bin_ids"] = Fit("next_bin_id", bin0), ["deal_ids"] = Fit("next_deal_id", deal0),
                ["saves"] = saves, ["daily"] = rows, ["T8"] = t8,
            };
            File.WriteAllText(Path.Combine(dir, "probe.json"), Newtonsoft.Json.JsonConvert.SerializeObject(doc, Newtonsoft.Json.Formatting.Indented));
            var keys = new List<string>(); foreach (var r in rows) foreach (var k in r.Keys) if (!keys.Contains(k)) keys.Add(k);
            using (var w = new StreamWriter(Path.Combine(dir, "daily.csv")))
            {
                w.WriteLine(string.Join(",", keys));
                foreach (var r in rows) w.WriteLine(string.Join(",", keys.Select(k => r.TryGetValue(k, out var v) ? Convert.ToString(v, ci) : "")));
            }
            o.WriteLine($"probe: {spec.Days} days, hash {doc["state_hash"]}, lots/person-day {((Dictionary<string, object>)doc["T1_lot_ids"])["per_person_day"]}, msgs/person-day {((Dictionary<string, object>)doc["T2_message_ids"])["per_person_day"]}");
            return Cli.Ok;
        }

        /// <summary>
        /// T3 failure point: steps the world <c>--days</c>, then pads the state with <paramref name="n"/> copies of a living mind (fresh
        /// ids above every person's; never stepped again) and tries the old whole-string save (<see cref="SaveFile.ToJson"/>), then the
        /// streaming save to a gzip checkpoint and back; the reloaded state's hash must equal the padded state's.
        /// </summary>
        private static int PadMinds(GodSim sim, HRunSpec spec, int n, string dir, TextWriter o)
        {
            var s = sim.State; var ev = new List<SimEvent>();
            for (long t = 0, end = (long)spec.Days * s.Setup.TicksPerDay; t < end; t++) { sim.Step(1); ev.Clear(); sim.DrainInto(ev); }
            var src = s.Unification.HMinds[0];
            string one = Newtonsoft.Json.JsonConvert.SerializeObject(src, SaveFile.Settings);
            int id = s.Population.NextNpcId + 1000;
            for (int i = 0; i < n; i++) { var m = Newtonsoft.Json.JsonConvert.DeserializeObject<HeuristicMind>(one, SaveFile.Settings); m.Id = id++; s.Unification.HMinds.Add(m); }
            var res = new Dictionary<string, object> { ["minds"] = s.Unification.HMinds.Count, ["chars_per_mind"] = one.Length };
            ulong h = sim.StateHash();
            var sw = Stopwatch.StartNew();
            try { string j = SaveFile.From(sim).ToJson(); res["tojson"] = "ok, " + j.Length + " chars"; }
            catch (Exception x) { res["tojson"] = x.GetType().Name + ": " + x.Message; }
            res["tojson_seconds"] = Math.Round(sw.Elapsed.TotalSeconds, 1);
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            sw.Restart();
            var cw = new CountingWriter(); SaveFile.From(sim).WriteTo(cw);
            res["stream_chars"] = cw.Count; res["stream_count_seconds"] = Math.Round(sw.Elapsed.TotalSeconds, 1);
            string path = Path.Combine(dir, "padded.json.gz");
            sw.Restart();
            var env = ResearchCheckpoint.Envelope(sim, new SortedDictionary<string, string>(), new SortedDictionary<string, string>(), spec.Seed, null);
            ResearchCheckpoint.Write(path, env, SaveFile.From(sim));
            res["checkpoint_write_seconds"] = Math.Round(sw.Elapsed.TotalSeconds, 1); res["checkpoint_bytes"] = new FileInfo(path).Length;
            sw.Restart();
            var (_, save) = ResearchCheckpoint.Read(path);
            var back = save.ToSim();
            res["checkpoint_read_seconds"] = Math.Round(sw.Elapsed.TotalSeconds, 1);
            res["hash_equal"] = back.StateHash() == h;
            res["peak_working_set_mb"] = Math.Round(Process.GetCurrentProcess().PeakWorkingSet64 / 1048576.0, 0);
            File.Delete(path);
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(res, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(Path.Combine(dir, "pad.json"), json);
            o.WriteLine(json);
            return Cli.Ok;
        }

        /// <summary>One day-end row: allocators, every collection in the main state parts, mind map sizes (living minds).</summary>
        public static Dictionary<string, object> Row(GodState s, int day)
        {
            var p = s.Population;
            var living = new HashSet<int>(); foreach (var n in p.Npcs) if (Bodies.IsLivingPerson(n)) living.Add(n.Id);
            var r = new Dictionary<string, object>
            {
                ["day"] = day, ["alive"] = living.Count, ["npcs"] = p.Npcs.Count, ["dead"] = p.Npcs.Count(n => !n.Alive),
                ["next_lot_id"] = p.NextLotId, ["next_message_id"] = s.Social.NextMessageId, ["next_npc_id"] = p.NextNpcId, ["next_bin_id"] = p.NextBinId,
                ["next_deal_id"] = s.Social.NextDealId, ["next_contest_id"] = s.Social.NextContestId,
            };
            Collections(r, "pop.", p); Collections(r, "uni.", s.Unification); Collections(r, "hh.", s.Households); Collections(r, "soc.", s.Social); Collections(r, "ter.", s.Territory);
            // T7: a dead person's carry is empty (non-empty lots and units held by the dead)
            long deadLots = 0, deadUnits = 0; int deadPersons = 0;
            foreach (var n in p.Npcs) if (!n.Alive && Bodies.IsPerson(n)) { deadPersons++; if (n.Carry != null) foreach (var l in n.Carry) if (!l.Empty) { deadLots++; deadUnits += l.Count; } }
            r["T7_dead_persons"] = deadPersons; r["T7_dead_carry_lots"] = deadLots; r["T7_dead_carry_units"] = deadUnits;
            // T11: legacy learner state (a heuristic run should never open a trace: entries, trace ring and open episodes all 0)
            foreach (var part in new[] { "mind", "overlay" })
            {
                long le = 0, lr = 0, lo = 0; int stores = 0; var h = new StateHasher(); // content hash of the founders' stores (born before tick 0)
                void Store(God.Sim.Learning.AssociationStore st, bool founder) { if (st == null) return; stores++; le += st.Count; lr += st.RingCount; lo += st.OpenCount; if (founder) st.AddTo(ref h); }
                if (part == "mind") foreach (var n in p.Npcs) Store(n.Mind?.Store, n.BornTick < 0);
                else foreach (var ov in s.Unification.Overlays) Store(ov.Store, p.Find(ov.Npc)?.BornTick < 0);
                r["T11_" + part + "_stores"] = stores; r["T11_" + part + "_entries"] = le; r["T11_" + part + "_traces"] = lr; r["T11_" + part + "_open"] = lo; r["T11_" + part + "_founders_hash"] = h.Value.ToString("x16");
            }
            // T12: mind maps of living minds (sum and max), and of all minds
            var sum = new SortedDictionary<string, long>(StringComparer.Ordinal); var max = new SortedDictionary<string, int>(StringComparer.Ordinal); long all = 0;
            foreach (var m in s.Unification.HMinds)
            {
                bool alive = living.Contains(m.Id);
                foreach (var f in MindMaps)
                {
                    int c = (f.GetValue(m) as ICollection)?.Count ?? 0;
                    all += c;
                    if (!alive) continue;
                    sum[f.Name] = (sum.TryGetValue(f.Name, out var q) ? q : 0) + c;
                    if (!max.TryGetValue(f.Name, out var mx) || c > mx) max[f.Name] = c;
                }
            }
            foreach (var kv in sum) { r["mind." + kv.Key + ".sum"] = kv.Value; r["mind." + kv.Key + ".max"] = max[kv.Key]; }
            r["mind.all_minds_entries"] = all;
            return r;
        }

        private static readonly FieldInfo[] MindMaps = typeof(HeuristicMind).GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Where(f => typeof(ICollection).IsAssignableFrom(f.FieldType) && !f.FieldType.IsArray).OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();

        private static void Collections(Dictionary<string, object> r, string prefix, object holder)
        {
            if (holder == null) return;
            foreach (var f in holder.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance).OrderBy(f => f.Name, StringComparer.Ordinal))
            {
                if (f.FieldType.IsArray || !typeof(ICollection).IsAssignableFrom(f.FieldType)) continue;
                if (f.GetValue(holder) is ICollection c) r[prefix + f.Name] = c.Count;
            }
        }

        /// <summary>T3: the whole save streamed into a counter, and per-record sizes (mean of up to 20 records of each kind).</summary>
        public static Dictionary<string, object> SaveSample(GodSim sim, int day)
        {
            var s = sim.State;
            var sw = Stopwatch.StartNew();
            var cw = new CountingWriter();
            SaveFile.From(sim).WriteTo(cw);
            double ms = sw.Elapsed.TotalMilliseconds;
            var living = new HashSet<int>(); foreach (var n in s.Population.Npcs) if (Bodies.IsLivingPerson(n)) living.Add(n.Id);
            double Mean<T>(IEnumerable<T> xs) { var l = xs.Take(20).ToList(); return l.Count == 0 ? 0 : Math.Round(l.Average(x => (double)Chars(x)), 0); }
            return new Dictionary<string, object>
            {
                ["day"] = day, ["save_chars"] = cw.Count, ["save_ms"] = Math.Round(ms, 0), ["npcs"] = s.Population.Npcs.Count, ["alive"] = living.Count,
                ["chars_per_npc_ever"] = Math.Round(cw.Count / (double)Math.Max(1, s.Population.Npcs.Count), 0),
                ["mind_living"] = Mean(s.Unification.HMinds.Where(m => living.Contains(m.Id))), ["mind_dead"] = Mean(s.Unification.HMinds.Where(m => !living.Contains(m.Id))),
                ["npc_living"] = Mean(s.Population.Npcs.Where(n => living.Contains(n.Id))), ["npc_dead"] = Mean(s.Population.Npcs.Where(n => !living.Contains(n.Id))),
                ["unified_dead"] = Mean(s.Unification.People.Where(u => !living.Contains(u.Npc))), ["overlay_dead"] = Mean(s.Unification.Overlays.Where(u => !living.Contains(u.Npc))),
                ["ground_lot"] = Mean(s.Population.Lots),
            };
        }

        private static long Chars(object x) { var cw = new CountingWriter(); Newtonsoft.Json.JsonSerializer.Create(SaveFile.Settings).Serialize(cw, x); return cw.Count; }
    }

    /// <summary>A TextWriter that only counts characters.</summary>
    public sealed class CountingWriter : TextWriter
    {
        public long Count;
        public override System.Text.Encoding Encoding => System.Text.Encoding.UTF8;
        public override void Write(char value) => Count++;
        public override void Write(char[] buffer, int index, int count) => Count += count;
        public override void Write(string value) => Count += value?.Length ?? 0;
    }
}
