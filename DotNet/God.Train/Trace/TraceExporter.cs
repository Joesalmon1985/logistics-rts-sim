using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using God.Sim;
using God.Sim.Population;
using God.Sim.Population.Households;
using God.Sim.Unified;
using God.Train.Env;
using God.Train.Heuristic;
using System.Linq;
using God.Train.Honesty;

namespace God.Train.Trace
{
    /// <summary>What to trace: one seed of the real unified headless world, one brain, a sampling interval.</summary>
    public sealed class TraceOptions
    {
        public long Seed = 1;
        public int Persons = 12, Days = 10, Every = 20, Tribes = 1;
        public int BrainKind = God.Sim.Unified.BrainKind.Untrained, Artifact = 0;
        public string BrainLabel = "untrained";
        public bool Designs = false;
        public int NeedMask = 0x033;
        /// <summary>S7 size caps (0 = off, default output unchanged): Compact 1 drops the high-volume drink, forage and collect events into per-day counts (meta.dropped) and writes dead persons as short rows; MaxMb thins position frames (meta.every grows) until the trace is under the cap.</summary>
        public int Compact = 0, MaxMb = 0;
        /// <summary>Evaluation right for held-out seeds (seed >= 900000); null for trainer-visible seeds.</summary>
        public EvalAccess Access;
        /// <summary>D19 WP1: the shared run spec (same parser as <c>god-train heuristic</c>); null = the plain trace world. Recorded in meta.spec.</summary>
        public HRunSpec Spec;
        /// <summary>D28 WP3 W3-7: called after every step (read-only observers, for example day-end state hashes); null = nothing.</summary>
        public Action<UnifiedWorld> AfterStep;
    }

    /// <summary>
    /// Replay trace exporter (a dev tool): runs the real unified world exactly as the slice evaluations build it (<see cref="UnifiedWorld"/>,
    /// the game's own brain) and writes a compact JSON trace for tools/replay-viewer. It only READS state (public fields) and events; it
    /// never submits a control or touches an Rng, so the world hash equals an untraced run's.
    /// </summary>
    public static class TraceExporter
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Resolves "untrained", "fallback", "v2", "v3", "kind:N", or any <c>BrainKind</c> constant name (a heuristic kind appears automatically once merged).</summary>
        public static bool ParseBrain(string name, TraceOptions o, out string error)
        {
            error = null;
            string n = (name ?? "untrained").Trim().ToLowerInvariant();
            o.BrainLabel = n;
            if (n.Length >= 2 && n[0] == 'v' && int.TryParse(n.Substring(1), out int ver)) { o.BrainKind = God.Sim.Unified.BrainKind.Trained; o.Artifact = ver; o.Designs = ver >= 3; return true; }
            if (n.StartsWith("kind:") && int.TryParse(n.Substring(5), out int k)) { o.BrainKind = k; o.Designs = true; return true; }
            foreach (var f in typeof(God.Sim.Unified.BrainKind).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (f.IsLiteral && f.FieldType == typeof(int) && string.Equals(f.Name, n, StringComparison.OrdinalIgnoreCase))
                {
                    o.BrainKind = (int)f.GetRawConstantValue(); o.Designs = o.BrainKind != God.Sim.Unified.BrainKind.Untrained && o.BrainKind != God.Sim.Unified.BrainKind.Fallback;
                    return true;
                }
            error = "unknown brain '" + name + "'. Available: " + string.Join(", ", AvailableBrains());
            return false;
        }

        public static List<string> AvailableBrains()
        {
            var l = new List<string>();
            foreach (var f in typeof(God.Sim.Unified.BrainKind).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (f.IsLiteral && f.FieldType == typeof(int)) l.Add(f.Name.ToLowerInvariant());
            l.Add("v<N> (FounderPolicyV<N> artifact, e.g. v2, v3)"); l.Add("kind:<N>");
            return l;
        }

        public static UnifiedWorld NewWorld(TraceOptions o)
        {
            var layout = o.Access != null ? Layouts.ForEvalSeed(o.Seed) : Layout.Train;
            return new UnifiedWorld(new UnifiedConfig { Persons = o.Persons, NeedMask = o.NeedMask, PainBand = 800, BrainKind = o.BrainKind, Artifact = o.Artifact, Designs = o.Designs, Tribes = o.Tribes, Spec = o.Spec }, o.Seed, layout, o.Access);
        }

        // S6: meta.settlements = [{id, day (founded, 1-based), home (tribe or -1), tribe (majority at founding / home), last (last occupied day, 1-based, -1 never), merged (id or -1), nodes [[x,z]...]}]
        private static string SettlementsMeta(SettlementObserver obs, Dictionary<int, SortedSet<int>> nodes, NodeGrid g, Func<SettlementObserver.Settle, int> tribeOf, Func<int, int> root)
        {
            var sb = new StringBuilder(",\"settlements\":[");
            // buildings are keyed by the id current when seen; fold merged ids into their root
            var folded = new SortedDictionary<int, SortedSet<int>>();
            foreach (var kv in nodes) { int r = root(kv.Key); if (!folded.TryGetValue(r, out var ss)) folded[r] = ss = new SortedSet<int>(); foreach (int nd in kv.Value) ss.Add(nd); }
            bool first = true;
            foreach (var x in obs.All)
            {
                if (!first) sb.Append(','); first = false;
                int r = root(x.Id);
                sb.Append("{\"id\":").Append(x.Id).Append(",\"day\":").Append(x.FoundedDay < 0 ? -1 : x.FoundedDay + (x.Home >= 0 ? 0 : 1)).Append(",\"home\":").Append(x.Home).Append(",\"kind\":").Append(x.Kind).Append(",\"tribe\":").Append(tribeOf(x))
                  .Append(",\"last\":").Append(obs.All[r].LastOccupiedDay < 0 ? -1 : obs.All[r].LastOccupiedDay + 1).Append(",\"merged\":").Append(x.MergedInto).Append(",\"nodes\":[");
                bool f2 = true;
                if (x.MergedInto < 0 && folded.TryGetValue(x.Id, out var ns))
                    foreach (int nd in ns) { if (!f2) sb.Append(','); f2 = false; sb.Append('[').Append(F(g.X(nd))).Append(',').Append(F(g.Z(nd))).Append(']'); }
                sb.Append("]}");
            }
            return sb.Append(']').ToString();
        }

        /// <summary>Runs the episode and returns the trace JSON; <paramref name="finalHash"/> is the world's state hash at the end.</summary>
        public static string Run(TraceOptions o, out ulong finalHash) => Run(o, out finalHash, null);

        /// <summary>D28 WP3 W3-7: the same trace of a world that already exists (<paramref name="world"/>, for example a research checkpoint
        /// wrapped by <see cref="UnifiedWorld(GodSim, UnifiedConfig, long)"/>); null builds the world from <paramref name="o"/> as before.
        /// A world that does not start at tick 0 adds meta.start_tick; frame and event ticks stay absolute.</summary>
        public static string Run(TraceOptions o, out ulong finalHash, UnifiedWorld world)
        {
            var w = world ?? NewWorld(o);
            long startTick = w.Tick;
            var s = w.State;
            var g = s.Territory.Grid;
            int every = Math.Max(1, o.Every);
            long ticks = (long)o.Days * w.TicksPerDay;
            var actor = new GameBrainActor();
            actor.Begin(w, o.Seed);
            w.Bind(actor, null, false);

            var ev = new StringBuilder(); int evCount = 0;
            long curTick = 0;
            // S7 compact: counts per sim day of the dropped high-volume kinds
            var droppedKinds = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
            bool Drop(string kind)
            {
                if (o.Compact <= 0 || !(kind == "drink" || kind == "forage" || kind == "collect")) return false;
                if (!droppedKinds.TryGetValue(kind, out var arr)) droppedKinds[kind] = arr = new int[o.Days + 2];
                int dd = (int)Math.Min(arr.Length - 1, curTick / w.TicksPerDay); arr[dd]++;
                return true;
            }
            void Ev(string kind, int actorId, int a = 0, int b = 0, int c = 0)
            {
                if (Drop(kind)) return;
                if (evCount++ > 0) ev.Append(',');
                ev.Append('[').Append(curTick).Append(",\"").Append(kind).Append("\",").Append(actorId).Append(',').Append(a).Append(',').Append(b).Append(',').Append(c).Append(']');
            }
            // S4 social events (strings are lowercase enum names): a gesture [t,"gesture",speaker,"act",target,node] for acts teach, report, offer, accept, promise, refuse, accuse, needfood;
            // a hand-over of goods between two carries [t,"handover",from,to,"ware",count]; knowledge told by a Teach gesture [t,"learned",npc,"what",index,from]
            void EvS(string kind, int actorId, string name, int a, int b)
            {
                if (evCount++ > 0) ev.Append(',');
                ev.Append('[').Append(curTick).Append(",\"").Append(kind).Append("\",").Append(actorId).Append(",\"").Append(Esc(name)).Append("\",").Append(a).Append(',').Append(b).Append(']');
            }
            // recipe work and goods used: [t,"made",npc,ware,count,lot], [t,"used",npc,ware,count,mode(,"effect")] mode 0 eaten 1 built 2 tool (made here) 3 tool (endowment) 4 installed, [t,"upg",actor,building,design,level]
            var madeWares = new HashSet<int>();
            foreach (var mw in new CatalogueMeans().Made) madeWares.Add((int)mw);
            var craftedLots = new HashSet<int>();
            void EvTail(string tail) { ev.Length -= 1; ev.Append(",\"").Append(Esc(tail)).Append("\"]"); }
            // structures: sites placed and buildings completed (positions static, progress per frame)
            var late = new List<string>(); // late persons (born during the run): [id,tribe,bornTick,mother,generation]
            var structs = new SortedDictionary<int, StructRec>();
            var buildings = new SortedDictionary<int, StructRec>();
            // WP6: per-tribe conflict counters (threat gestures by speaker tribe; takes by the taker's tribe, split by what was taken from)
            var threatsT = new int[Math.Max(1, o.Tribes)]; var takesB = new int[Math.Max(1, o.Tribes)]; var takesP = new int[Math.Max(1, o.Tribes)];
            void CountTribe(int[] arr, int actor) { var an = s.Population.Find(actor); int f = an == null ? 0 : (int)an.Faction; if (f >= 0 && f < arr.Length) arr[f]++; }
            w.EventSink = list =>
            {
                curTick = w.Tick;
                foreach (var e in list)
                {
                    curTick = e.Tick;
                    switch (e)
                    {
                        case SitePlaced sp:
                            structs[sp.Site] = new StructRec { Id = sp.Site, Design = sp.Design, Level = sp.Level, X = g.X(sp.Node), Z = g.Z(sp.Node), Placed = e.Tick, Founder = sp.Founder };
                            Ev("place", sp.Founder, sp.Site, sp.Design, sp.Level); break;
                        case SiteCompleted sc:
                            if (structs.TryGetValue(sc.Site, out var sr)) { sr.Building = sc.Building; sr.Done = e.Tick; }
                            if (sc.Building != 0) buildings[sc.Building] = new StructRec { Id = sc.Building, Design = sc.Design, Level = sc.Level, X = g.X(sc.Node), Z = g.Z(sc.Node), Placed = structs.TryGetValue(sc.Site, out var sr2) ? sr2.Placed : e.Tick, Done = e.Tick, Founder = sc.Founder, Site = sc.Site };
                            Ev("done", sc.Founder, sc.Building, sc.Design, sc.Level);
                            if (sc.Level > 1) Ev("upg", sc.Founder, sc.Building, sc.Design, sc.Level);
                            break;
                        case Produced pr when pr.Reason == ProduceReason.Crafted:
                            craftedLots.Add(pr.Lot); craftedLots.Add(pr.IntoLot);
                            Ev("made", pr.Npc, (int)pr.Ware, pr.Count, pr.Lot); break;
                        case Consumed cn when (cn.Reason == ConsumeReason.Eaten || cn.Reason == ConsumeReason.Built) && madeWares.Contains((int)cn.Ware):
                            Ev("used", cn.Npc, (int)cn.Ware, cn.Count, cn.Reason == ConsumeReason.Eaten ? 0 : 1); break;
                        case InteractionCompleted ic when ic.Status == MotorStatus.Accepted && ic.Tool != Ware.None:
                            Ev("used", ic.Actor, (int)ic.Tool, 1, craftedLots.Contains(ic.ToolLot) ? 2 : 3); EvTail(ic.Effect.ToString()); break;
                        case FixtureInstalled fi: Ev("used", fi.Actor, (int)fi.Ware, 1, 4); break;
                        case RawCollected rc: Ev("collect", rc.Actor, (int)rc.Ware, rc.Units, rc.Node); break;
                        case Deposited dp: Ev("deposit", dp.Actor, dp.Building, (int)dp.Ware, dp.Units); break;
                        case Ate at: Ev("eat", at.Npc, (int)at.Ware, at.Relief); break;
                        case WaterUsed wu: if (wu.Slot == 0) Ev("drink", wu.Actor, wu.Point, wu.Fresh ? 1 : 0); break;
                        case ForageCollected fc: Ev("forage", fc.Actor, (int)fc.Ware, fc.Place); break;
                        // P5: a landed blow [tick,"strike",actor,target,damage permille,killed]; a TAKE from a building or a person [tick,"take",actor,kind,target,ware]
                        // S3: a birth [tick,"born",child,mother,tribe,node]; the child joins w.People and appears in frames from the next sample
                        case NpcBorn nb:
                            Ev("born", nb.Npc, nb.Mother, (int)nb.Faction, nb.Node);
                            late.Add("[" + nb.Npc + "," + (int)nb.Faction + "," + e.Tick + "," + nb.Mother + "," + nb.Generation + "]"); break;
                        case God.Sim.Social.GestureMade gm when gm.Speaker > 0 && (gm.Act == God.Sim.Comms.GestureAct.Teach || gm.Act == God.Sim.Comms.GestureAct.Report || gm.Act == God.Sim.Comms.GestureAct.Offer
                            || gm.Act == God.Sim.Comms.GestureAct.Accept || gm.Act == God.Sim.Comms.GestureAct.Promise || gm.Act == God.Sim.Comms.GestureAct.Refuse
                            || gm.Act == God.Sim.Comms.GestureAct.Accuse || gm.Act == God.Sim.Comms.GestureAct.NeedFood
                            || gm.Act == God.Sim.Comms.GestureAct.Threaten || gm.Act == God.Sim.Comms.GestureAct.Surrender):
                            if (gm.Act == God.Sim.Comms.GestureAct.Threaten) CountTribe(threatsT, gm.Speaker);
                            EvS("gesture", gm.Speaker, gm.Act.ToString().ToLowerInvariant(), gm.Target, gm.Node); break;
                        case ItemMoved im when im.Reason == MoveReason.HandOver && im.FromKind == HolderKind.Carry && im.ToKind == HolderKind.Carry:
                            if (evCount++ > 0) ev.Append(',');
                            ev.Append('[').Append(curTick).Append(",\"handover\",").Append(im.FromId).Append(',').Append(im.ToId).Append(",\"").Append(Esc(im.Ware.ToString().ToLowerInvariant())).Append("\",").Append(im.Count).Append(']'); break;
                        case KnowledgeAcquired ka when ka.Source == KnowledgeSource.Told:
                            if (evCount++ > 0) ev.Append(',');
                            ev.Append('[').Append(curTick).Append(",\"learned\",").Append(ka.Npc).Append(",\"").Append(Esc(ka.What.ToString().ToLowerInvariant())).Append("\",").Append(ka.Index).Append(',').Append(ka.From).Append(']'); break;
                        case Struck st:
                            // S5: a 7th element, the striker's reason ("" when unknown); the first six are unchanged
                            Ev("strike", st.Actor, st.Target, st.Damage / 1000, st.Killed ? 1 : 0);
                            string why = "";
                            if (s.Unification?.BrainRuntime?.Policy is HeuristicPolicy hp)
                            {
                                var mind = hp.MindOf(st.Actor);
                                if (mind != null && mind.StrikeWhyTarget == st.Target) why = StrikeWhyName(mind.StrikeWhyCode);
                            }
                            EvTail(why); break;
                        case ControlApplied ca:
                            if (ca.Control == Prim.Take && (ca.TargetKind == God.Sim.Unified.TargetKind.Building || ca.TargetKind == God.Sim.Unified.TargetKind.Npc))
                                CountTribe(ca.TargetKind == God.Sim.Unified.TargetKind.Building ? takesB : takesP, ca.Actor);
                            if (ca.Control == Prim.Take && (ca.TargetKind == God.Sim.Unified.TargetKind.Building || ca.TargetKind == God.Sim.Unified.TargetKind.Npc))
                                Ev("take", ca.Actor, ca.TargetKind == God.Sim.Unified.TargetKind.Building ? 1 : 2, ca.TargetId, ca.Ware);
                            break;
                    }
                }
            };

            var ids = w.People;
            var wasAlive = new List<bool>();
            for (int i = 0; i < ids.Count; i++) wasAlive.Add(true);
            // S5: living people per tribe, sampled once per sim day: [day, tribe0, tribe1, ...]
            var tribeAlive = new StringBuilder(); int tribeAliveN = 0;
            void SampleTribes(long day)
            {
                var cnt = new int[Math.Max(1, o.Tribes)];
                for (int i = 0; i < ids.Count; i++)
                {
                    if (!w.Alive(ids[i])) continue;
                    var nn = s.Population.Find(ids[i]);
                    int f = nn == null ? 0 : (int)nn.Faction;
                    if (f >= 0 && f < cnt.Length) cnt[f]++;
                }
                if (tribeAliveN++ > 0) tribeAlive.Append(',');
                tribeAlive.Append('[').Append(day);
                foreach (int c in cnt) tribeAlive.Append(',').Append(c);
                tribeAlive.Append(']');
            }
            SampleTribes(0);
            // S6: new settlements seen by the read-only observer once a night (same cadence as HeuristicRun); per-day counts of occupied settlements per tribe
            var settleObs = new SettlementObserver(); settleObs.Init(s, w.Scenario?.Halls);
            long nightAt = w.TicksPerDay * 9L / 10; int knownSettle = settleObs.All.Count;
            var bNode = new Dictionary<int, int>(); // building id -> node, last seen
            var settleNodes = new Dictionary<int, SortedSet<int>>(); // settlement id (as assigned) -> building nodes
            var tribeSettle = new StringBuilder(); int tribeSettleN = 0;
            int SettleRoot(int id) { while (settleObs.All[id].MergedInto >= 0) id = settleObs.All[id].MergedInto; return id; }
            int SettleTribe(SettlementObserver.Settle x)
            {
                if (x.Home >= 0) return x.Home;
                int best = -1, bv = -1;
                foreach (var kv in x.TribesAtFounding) if (kv.Value > bv) { bv = kv.Value; best = kv.Key; }
                return best;
            }
            void SampleSettle(long day)
            {
                var cnt = new int[Math.Max(1, o.Tribes)];
                foreach (var x in settleObs.All)
                {
                    if (x.MergedInto >= 0 || x.LastOccupants < 3) continue;
                    int f = SettleTribe(x); if (f >= 0 && f < cnt.Length) cnt[f]++;
                }
                if (tribeSettleN++ > 0) tribeSettle.Append(',');
                tribeSettle.Append('[').Append(day);
                foreach (int c in cnt) tribeSettle.Append(',').Append(c);
                tribeSettle.Append(']');
            }
            SampleSettle(0);
            void SettleNight(long day)
            {
                settleObs.Night(s, (int)day);
                foreach (var b in s.Unification.Buildings) bNode[b.Id] = b.Node;
                if (settleObs.BuildingSettlement is IReadOnlyDictionary<int, int> of)
                    foreach (var kv in of)
                        if (bNode.TryGetValue(kv.Key, out int nd0))
                        {
                            if (!settleNodes.TryGetValue(kv.Value, out var ns)) settleNodes[kv.Value] = ns = new SortedSet<int>();
                            ns.Add(nd0);
                        }
                for (int k = knownSettle; k < settleObs.All.Count; k++)
                {
                    var x = settleObs.All[k];
                    double cx = 0, cz = 0; int cn = 0;
                    if (settleNodes.TryGetValue(k, out var ns2)) foreach (int nd in ns2) { cx += g.X(nd); cz += g.Z(nd); cn++; }
                    curTick = w.Tick;
                    if (evCount++ > 0) ev.Append(',');
                    ev.Append('[').Append(curTick).Append(",\"settlement_founded\",").Append(k).Append(',').Append(SettleTribe(x)).Append(',')
                      .Append(cn > 0 ? F(cx / cn) : "0").Append(',').Append(cn > 0 ? F(cz / cn) : "0").Append(',').Append(day + 1).Append(',').Append(cn).Append(']');
                }
                knownSettle = settleObs.All.Count;
                SampleSettle(day + 1);
            }
            int i0g = g.IMin + 5, j0g = g.JMin + 5;
            var body = new BodyReading();
            var frames = new List<string>(); var frameSb = new StringBuilder();
            long frameBytes = 0, mul = 1;
            // --max-mb: when the frames outgrow the cap, drop every other frame (keeping the last) and double the sampling stride
            void Thin()
            {
                long cap = (long)o.MaxMb * 1024 * 1024 - ev.Length - 400000;
                while (frameBytes > cap && frames.Count > 2)
                {
                    var kept = new List<string>(); frameBytes = 0;
                    for (int i = 0; i < frames.Count; i++) if (i % 2 == 0 || i == frames.Count - 1) { kept.Add(frames[i]); frameBytes += frames[i].Length + 1; }
                    frames = kept; mul *= 2;
                }
            }

            // WP6: buildings that were never completed by an event (scenario buildings at tick 0) get a static row from state; faction = the building's affiliation
            void SyncBuildings()
            {
                foreach (var b in s.Unification.Buildings)
                {
                    if (!buildings.TryGetValue(b.Id, out var rec))
                    {
                        if (RoadRules.IsRoad(s, b.Cat)) continue;
                        buildings[b.Id] = rec = new StructRec { Id = b.Id, Design = b.Cat, Level = b.Level, X = g.X(b.Node), Z = g.Z(b.Node), Placed = w.Tick, Done = w.Tick, Founder = b.Founder };
                    }
                    if (rec.Faction < 0)
                    {
                        int fa = b.Faction;
                        if (fa < 0 && b.Founder > 0) { var fn = s.Population.Find(b.Founder); if (fn != null) fa = (int)fn.Faction; }
                        rec.Faction = fa;
                    }
                }
            }
            // WP6: personality (heuristic brain) as first seen: [aggression, riskAversion, reciprocity, forgiveness, trust, archetype]
            var personality = new SortedDictionary<int, string>();
            int archOn = o.Spec != null ? o.Spec.Personality.Archetypes : 0;
            void SyncPersonality()
            {
                if (!(s.Unification?.BrainRuntime?.Policy is HeuristicPolicy hp0)) return;
                for (int i = 0; i < ids.Count; i++)
                {
                    int id = ids[i]; if (personality.ContainsKey(id)) continue;
                    var m = hp0.MindOf(id); if (m == null) continue;
                    var q = m.P;
                    string arch = archOn == 1 ? (q.RiskAversion == 100 ? "hawk" : q.RiskAversion == 900 ? "dove" : q.RiskAversion == 500 ? "retaliator" : "other") : "";
                    personality[id] = "[" + q.Aggression + "," + q.RiskAversion + "," + q.Reciprocity + "," + q.Forgiveness + "," + q.Trust + ",\"" + arch + "\"]";
                }
            }
            // WP6: HQs and roads, as first seen (checked every step; both lists are small): hq id -> [faction, x, z, doneTick, cityTick]; road id -> row
            var hqRec = new SortedDictionary<int, long[]>(); var hqXZ = new Dictionary<int, double[]>();
            var roadRec = new SortedDictionary<int, string>();
            double stepLen = 1; { var dv = Lattice.X(i0g + NodeGrid.DI[0], j0g + NodeGrid.DJ[0]) - Lattice.X(i0g, j0g); var dz = Lattice.Z(i0g + NodeGrid.DI[0], j0g + NodeGrid.DJ[0]) - Lattice.Z(i0g, j0g); stepLen = Math.Sqrt(dv * dv + dz * dz); }
            void SyncTerritory()
            {
                var tt = s.Territory;
                foreach (var h in tt.Hqs)
                {
                    if (!hqRec.TryGetValue(h.Id, out var r)) { hqRec[h.Id] = r = new long[] { (int)h.Faction, 0, 0, -1, -1 }; hqXZ[h.Id] = new[] { g.X(h.Node), g.Z(h.Node) }; Ev("hq_site", 0, h.Id, (int)h.Faction, 0); }
                    if (!h.Site && r[3] < 0) { r[3] = w.Tick; Ev("hq", 0, h.Id, (int)h.Faction, 0); }
                    if (!h.Site && h.Citadel && r[4] < 0) { r[4] = w.Tick; Ev("city", 0, h.Id, (int)h.Faction, 0); }
                }
                foreach (var rd in tt.Roads)
                {
                    if (roadRec.ContainsKey(rd.Id) || rd.Nodes == null || rd.Nodes.Length < 2) continue;
                    int n0 = rd.Nodes[0], n1 = rd.Nodes[rd.Nodes.Length - 1];
                    roadRec[rd.Id] = "[" + rd.Id + "," + (int)rd.Faction + "," + F(g.X(n0)) + "," + F(g.Z(n0)) + "," + F(g.X(n1)) + "," + F(g.Z(n1)) + "," + w.Tick + "]";
                    Ev("road", 0, rd.Id, (int)rd.Faction, rd.Nodes.Length - 1);
                }
            }
            // per sim day: [day, [hqs, roads, cities] per faction]
            var tribeTerr = new StringBuilder(); int tribeTerrN = 0;
            void SampleTerritory(long day)
            {
                int nf = Math.Max(1, o.Tribes);
                var hq = new int[nf]; var rdc = new int[nf]; var cy = new int[nf];
                foreach (var h in s.Territory.Hqs) { int f = (int)h.Faction; if (h.Site || f < 0 || f >= nf) continue; hq[f]++; if (h.Citadel) cy[f]++; }
                foreach (var rd in s.Territory.Roads) { int f = (int)rd.Faction; if (f >= 0 && f < nf) rdc[f]++; }
                if (tribeTerrN++ > 0) tribeTerr.Append(',');
                tribeTerr.Append('[').Append(day);
                for (int f = 0; f < nf; f++) tribeTerr.Append(",[").Append(hq[f]).Append(',').Append(rdc[f]).Append(',').Append(cy[f]).Append(']');
                tribeTerr.Append(']');
            }

            void Frame()
            {
                SyncBuildings(); SyncPersonality();
                var fr = frameSb; fr.Clear();
                fr.Append("{\"t\":").Append(w.Tick).Append(",\"p\":[");
                for (int i = 0; i < ids.Count; i++)
                {
                    if (i > 0) fr.Append(',');
                    int id = ids[i];
                    var n = s.Population.Find(id); var u = s.Unification.PersonOf(id);
                    if (o.Compact > 0 && !n.Alive) { fr.Append('[').Append(id).Append(',').Append(((int)n.Faction).ToString(Inv)).Append(',').Append(F(g.X(n.Node))).Append(',').Append(F(g.Z(n.Node))).Append(',').Append(u.Facing).Append(",0]"); continue; }
                    UnifiedWorld.ReadBody(s, id, body);
                    int held = 0;
                    var carry = new StringBuilder("[");
                    if (n.Carry != null)
                    {
                        bool first = true;
                        foreach (var lot in n.Carry)
                        {
                            if (lot.Id == 0 || lot.Count <= 0) continue;
                            if (!first) carry.Append(','); first = false;
                            carry.Append((int)lot.Ware).Append(',').Append(lot.Count);
                            if (held == 0 || lot.Id == u.Equipped) held = (int)lot.Ware;
                        }
                    }
                    carry.Append(']');
                    var nd = body.Needs;
                    fr.Append('[').Append(id).Append(',').Append(((int)n.Faction).ToString(Inv)).Append(',').Append(F(g.X(n.Node))).Append(',').Append(F(g.Z(n.Node))).Append(',')
                      .Append(u.Facing).Append(',').Append(n.Alive ? 1 : 0).Append(',').Append(held).Append(',')
                      .Append((int)u.ActionKind).Append(',').Append((int)u.ActionTarget.Kind).Append(',').Append(u.ActionTarget.Id).Append(',')
                      .Append(nd[(int)NeedChannel.Hunger]).Append(',').Append(nd[(int)NeedChannel.Thirst]).Append(',').Append(nd[(int)NeedChannel.Energy]).Append(',')
                      .Append(nd[(int)NeedChannel.Warmth]).Append(',').Append(nd[(int)NeedChannel.Comfort]).Append(',').Append(nd[(int)NeedChannel.Pain]).Append(',')
                      .Append(body.Health).Append(',').Append(carry).Append(']');
                }
                fr.Append("],\"s\":[");
                bool f1 = true;
                foreach (var x in s.Unification.Sites) { if (!f1) fr.Append(','); f1 = false; fr.Append('[').Append(x.Id).Append(',').Append(x.LabourDone).Append(',').Append(x.LabourNeed).Append(']'); }
                fr.Append("],\"b\":[");
                f1 = true;
                foreach (var b in s.Unification.Buildings)
                {
                    if (!f1) fr.Append(','); f1 = false;
                    fr.Append('[').Append(b.Id).Append(',').Append(b.Condition);
                    foreach (int oc in b.Occupants) fr.Append(',').Append(oc);
                    fr.Append(']');
                }
                fr.Append("]}");
                frames.Add(fr.ToString());
                frameBytes += fr.Length + 1;
                if (o.MaxMb > 0) Thin();
            }

            SyncTerritory(); SampleTerritory(0);
            Frame();
            for (long t = 0; t < ticks; t++)
            {
                w.Step();
                o.AfterStep?.Invoke(w);
                curTick = w.Tick;
                SyncTerritory();
                while (wasAlive.Count < ids.Count) wasAlive.Add(true); // people born this step were appended to w.People
                for (int i = 0; i < ids.Count; i++)
                    if (wasAlive[i] && !w.Alive(ids[i])) { wasAlive[i] = false; Ev("death", ids[i], 0, 0, 0); DeathCause(ev, w.CauseOf(ids[i])); }
                if (t % w.TicksPerDay == nightAt) SettleNight(t / w.TicksPerDay);
                if ((t + 1) % w.TicksPerDay == 0) { SampleTribes((t + 1) / w.TicksPerDay); SampleTerritory((t + 1) / w.TicksPerDay); }
                if ((t + 1) % (every * mul) == 0 || t == ticks - 1) Frame();
            }
            SyncBuildings();
            finalHash = w.StateHash();
            if (mul > 1) every = (int)(every * mul);
            var frJ = new StringBuilder();
            for (int i = 0; i < frames.Count; i++) { if (i > 0) frJ.Append(','); frJ.Append(frames[i]); }

            var sb = new StringBuilder(frJ.Length + ev.Length + 8192);
            sb.Append("{\"v\":1,\"meta\":{\"seed\":").Append(o.Seed).Append(",\"persons\":").Append(w.Scenario != null ? w.People.Count : o.Persons * o.Tribes).Append(",\"tribes\":").Append(o.Tribes).Append(",\"days\":").Append(o.Days)
              .Append(",\"every\":").Append(every).Append(",\"tpd\":").Append(w.TicksPerDay).Append(",\"ticks\":").Append(ticks).Append(startTick != 0 ? ",\"start_tick\":" + startTick.ToString(Inv) : "")
              .Append(",\"brain\":\"").Append(Esc(o.BrainLabel)).Append("\",\"brainKind\":").Append(o.BrainKind).Append(",\"artifact\":").Append(o.Artifact)
              .Append(",\"combat\":").Append(CombatMeta(s)).Append(",\"tribe_alive\":[").Append(tribeAlive).Append(']').Append(SettlementsMeta(settleObs, settleNodes, g, SettleTribe, SettleRoot)).Append(",\"tribe_settlements\":[").Append(tribeSettle).Append(']')
              .Append(o.Spec != null ? ",\"spec\":" + SpecMeta(o.Spec) : "").Append(w.Scenario != null ? ",\"scenario\":" + Newtonsoft.Json.JsonConvert.SerializeObject(w.Scenario.ToJson(s), Newtonsoft.Json.Formatting.None) : "").Append(",\"designs\":").Append(o.Designs ? 1 : 0).Append(",\"layout\":\"").Append(Layouts.Name(w.Layout)).Append("\",\"hash\":\"").Append(finalHash.ToString("x16"))
              .Append("\",\"pf\":[\"id\",\"tribe\",\"x\",\"z\",\"face\",\"alive\",\"held\",\"act\",\"tkind\",\"tid\",\"hunger\",\"thirst\",\"energy\",\"warmth\",\"comfort\",\"pain\",\"health\",\"carry\"]");
            if (o.Compact > 0 || o.MaxMb > 0)
            {
                sb.Append(",\"compact\":").Append(o.Compact).Append(",\"baseEvery\":").Append(o.Every).Append(",\"dropped\":{");
                bool fd = true;
                foreach (var kv in droppedKinds) { if (!fd) sb.Append(','); fd = false; sb.Append('"').Append(kv.Key).Append("\":[").Append(string.Join(",", kv.Value)).Append(']'); }
                sb.Append('}');
            }
            // WP6: archetypes flag, per-day territory counts, per-tribe conflict counters, personality as first seen
            sb.Append(",\"archetypes\":").Append(archOn).Append(",\"tribe_territory\":[").Append(tribeTerr).Append(']')
              .Append(",\"tribe_conflict\":{\"threats\":[").Append(string.Join(",", threatsT)).Append("],\"takes_building\":[").Append(string.Join(",", takesB)).Append("],\"takes_person\":[").Append(string.Join(",", takesP)).Append("]}");
            sb.Append(",\"personality_fields\":[\"aggression\",\"riskAversion\",\"reciprocity\",\"forgiveness\",\"trust\",\"archetype\"],\"personality\":{");
            { bool fp = true; foreach (var kv in personality) { if (!fp) sb.Append(','); fp = false; sb.Append('"').Append(kv.Key).Append("\":").Append(kv.Value); } }
            sb.Append('}');
            sb.Append('}');
            // static
            var topo = g.Topology;
            sb.Append(",\"static\":{\"hexEdge\":").Append(F(BoardTopology.HexEdgeLength)).Append(",\"hexTypes\":[\"\",\"forest\",\"mountain\",\"wetland\",\"pastures\",\"fields\",\"desert\",\"sea\"],\"hexes\":[");
            var kinds = s.Unification.HexKinds;
            for (int h = 0; h < topo.HexCount; h++)
            {
                if (h > 0) sb.Append(',');
                sb.Append('[').Append(F(topo.HexX(h))).Append(',').Append(F(topo.HexZ(h))).Append(',').Append(h < kinds.Length ? (int)kinds[h] : 7).Append(']');
            }
            // facing vectors: the unit step of each direction at node 0's lattice cell
            sb.Append("],\"dirs\":[");
            int i0 = g.IMin + 5, j0 = g.JMin + 5;
            for (int d = 0; d < 6; d++)
            {
                if (d > 0) sb.Append(',');
                sb.Append('[').Append(F(Lattice.X(i0 + NodeGrid.DI[d], j0 + NodeGrid.DJ[d]) - Lattice.X(i0, j0))).Append(',').Append(F(Lattice.Z(i0 + NodeGrid.DI[d], j0 + NodeGrid.DJ[d]) - Lattice.Z(i0, j0))).Append(']');
            }
            sb.Append("],\"water\":[");
            bool first2 = true;
            foreach (var wp in s.Unification.WaterPoints) { if (!first2) sb.Append(','); first2 = false; sb.Append('[').Append(wp.Id).Append(',').Append(F(g.X(wp.Node))).Append(',').Append(F(g.Z(wp.Node))).Append(',').Append(wp.Fresh ? 1 : 0).Append(']'); }
            sb.Append("],\"forage\":[");
            first2 = true;
            foreach (var fp in s.Unification.ForagePlaces) { if (!first2) sb.Append(','); first2 = false; sb.Append('[').Append(fp.Id).Append(',').Append(F(g.X(fp.Node))).Append(',').Append(F(g.Z(fp.Node))).Append(',').Append(fp.Ware).Append(']'); }
            sb.Append("],\"raw\":[");
            first2 = true;
            foreach (var rn in s.Unification.RawNodes) { if (!first2) sb.Append(','); first2 = false; sb.Append('[').Append(rn.Id).Append(',').Append(F(g.X(rn.Node))).Append(',').Append(F(g.Z(rn.Node))).Append(',').Append(rn.Ware).Append(',').Append(rn.Cap).Append(']'); }
            sb.Append("],\"wares\":{");
            first2 = true;
            foreach (Ware wr in Enum.GetValues(typeof(Ware))) { if (!first2) sb.Append(','); first2 = false; sb.Append('"').Append((int)wr).Append("\":\"").Append(wr).Append('"'); }
            sb.Append("},\"designs\":{");
            first2 = true;
            foreach (var d in Catalogue.Buildings)
            {
                if (!first2) sb.Append(','); first2 = false;
                sb.Append('"').Append(d.CatId).Append("\":{\"collect\":").Append(d.Levels.Count > 0 ? (int)d.Levels[0].CollectWare : 0).Append('}');
            }
            sb.Append("},\"sites\":[");
            first2 = true;
            foreach (var x in structs.Values) { if (!first2) sb.Append(','); first2 = false; sb.Append("[").Append(x.Id).Append(',').Append(x.Design).Append(',').Append(x.Level).Append(',').Append(F(x.X)).Append(',').Append(F(x.Z)).Append(',').Append(x.Placed).Append(',').Append(x.Done).Append(',').Append(x.Building).Append(',').Append(x.Founder).Append(']'); }
            sb.Append("],\"buildings\":[");
            first2 = true;
            foreach (var x in buildings.Values) { if (!first2) sb.Append(','); first2 = false; sb.Append("[").Append(x.Id).Append(',').Append(x.Design).Append(',').Append(x.Level).Append(',').Append(F(x.X)).Append(',').Append(F(x.Z)).Append(',').Append(x.Placed).Append(',').Append(x.Done).Append(',').Append(x.Site).Append(',').Append(x.Founder).Append(',').Append(x.Faction).Append(']'); }
            // WP6: HQs [id, faction, x, z, city (1/0 at the end), area radius (world units, current), done tick (-1 unfinished), city tick (-1), city radius], roads [id, faction, x1, z1, x2, z2, tick]
            sb.Append("],\"buildingFields\":[\"id\",\"design\",\"level\",\"x\",\"z\",\"placed\",\"done\",\"site\",\"founder\",\"faction\"],\"hqs\":[");
            first2 = true;
            foreach (var kv in hqRec)
            {
                var h = s.Territory.HqOf(kv.Key); var xz = hqXZ[kv.Key]; if (h == null) continue;
                if (!first2) sb.Append(','); first2 = false;
                sb.Append('[').Append(kv.Key).Append(',').Append(kv.Value[0]).Append(',').Append(F(xz[0])).Append(',').Append(F(xz[1])).Append(',').Append(h.Citadel ? 1 : 0).Append(',')
                  .Append(F(s.Tuning.Unification.D20.HqDevRadius * stepLen)).Append(',').Append(kv.Value[3]).Append(',').Append(kv.Value[4]).Append(',').Append(F(s.Tuning.Unification.D20.CityDevRadius * stepLen)).Append(']');
            }
            sb.Append("],\"roads\":[").Append(string.Join(",", roadRec.Values)).Append("],\"designNames\":{");
            first2 = true;
            foreach (var kv in CatalogueNames("buildings")) { if (!first2) sb.Append(','); first2 = false; sb.Append('"').Append(kv.Key).Append("\":\"").Append(Esc(kv.Value)).Append('"'); }
            sb.Append("},\"wareNames\":{");
            first2 = true;
            foreach (Ware wr in Enum.GetValues(typeof(Ware))) { if (!first2) sb.Append(','); first2 = false; sb.Append('"').Append((int)wr).Append("\":\"").Append(Esc(Pretty(wr.ToString()))).Append('"'); }
            sb.Append("}}");
            sb.Append(",\"late\":[").Append(string.Join(",", late)).Append(']');
            sb.Append(",\"frames\":[").Append(frJ).Append("],\"events\":[").Append(ev).Append("]}");
            return sb.ToString();
        }

        /// <summary>D19 WP1: the run spec as JSON (the D18 options as <c>god-train heuristic</c> records them, plus the variants and sizes).</summary>
        public static string SpecMeta(HRunSpec sp)
        {
            var d = HeuristicRun.D18Describe(sp);
            d["tribes"] = sp.Tribes; d["per_tribe"] = sp.PerTribe; d["days"] = sp.Days; d["need_mask"] = "0x" + sp.NeedMask.ToString("x3");
            d["carry_weight"] = sp.CarryWeight; d["life_scale"] = sp.LifeScale; d["conflict"] = sp.Conflict; d["housing"] = sp.Housing; d["found"] = sp.Found; d["takecost"] = sp.TakeCost;
            d["netvalue"] = sp.NetValue; d["disputenet"] = sp.DisputeNet; d["amenitygate"] = sp.AmenityGate; d["homenights"] = sp.HomeNights;
            if (sp.Scenario != null) d["scenario"] = sp.Scenario.ToString(); // D19 WP2
            if (sp.EndowMissing != 0) d["endow_missing"] = sp.EndowMissing; // D25 WP2.2 (omitted at 0: today's meta)
            return Newtonsoft.Json.JsonConvert.SerializeObject(d, Newtonsoft.Json.Formatting.None);
        }

        /// <summary>P5: the heuristic brain's combat counters (decisions, not physics), or 0 for another brain.</summary>
        private static string CombatMeta(GodState s)
        {
            if (!(s.Unification?.BrainRuntime?.Policy is HeuristicPolicy h)) return "0";
            return "{\"strikesTried\":" + h.StrikesTried + ",\"takesTried\":" + h.TakesTried + ",\"retreats\":" + h.RetreatsChosen
                + ",\"strikeCands\":" + h.StrikeCandidates + ",\"takeCands\":" + h.TakeCandidates + ",\"outsidersSeen\":" + h.OutsidersSeen
                + ",\"threats\":" + h.Threats + ",\"threatsHeard\":" + h.ThreatsHeard + ",\"yields\":" + h.Yields + ",\"refusals\":" + h.Refusals5
                + ",\"backOffs\":" + h.BackOffs + ",\"escalations\":" + h.Escalations + ",\"yieldTakes\":" + h.YieldTakes
                + ",\"defendsChosen\":" + h.DefendsChosen + ",\"kinDefendsChosen\":" + h.KinDefendsChosen + ",\"retaliationsChosen\":" + h.RetaliationsChosen
                + ",\"retreatEpisodes\":" + h.RetreatEpisodes + "}";
        }

        private static string StrikeWhyName(int code)
        {
            switch (code)
            {
                case 1: return "retaliation";
                case 2: return "retaliation_theft";
                case 3: return "retaliation_kin";
                case 4: return "kin_defence";
                case 5: return "defence";
                case 6: return "dispute";
                default: return "";
            }
        }

        // death events carry the cause as a trailing string: [tick,"death",id,0,0,0,"cause"]
        private static void DeathCause(StringBuilder ev, string cause)
        {
            // ev ends with ...,0]; replace the last ']' with ,"cause"]
            ev.Length -= 1;
            ev.Append(",\"").Append(Esc(cause)).Append("\"]");
        }

        /// <summary>WP6: catalogue names by catId from docs/unification/catalogue/catalogue.json (found by walking up from the working directory, as RowStatus does); empty when the file is not found.</summary>
        private static SortedDictionary<int, string> CatalogueNames(string section)
        {
            var d = new SortedDictionary<int, string>();
            try
            {
                string dir = System.IO.Directory.GetCurrentDirectory(), file = null;
                while (dir != null) { string f = System.IO.Path.Combine(dir, "docs/unification/catalogue/catalogue.json"); if (System.IO.File.Exists(f)) { file = f; break; } dir = System.IO.Path.GetDirectoryName(dir); }
                if (file == null) return d;
                var arr = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(file))[section] as Newtonsoft.Json.Linq.JArray;
                if (arr == null) return d;
                foreach (var row in arr) { int id = (int?)row["catId"] ?? 0; string nm = (string)row["name"]; if (id != 0 && !string.IsNullOrEmpty(nm)) d[id] = nm; }
            }
            catch (Exception) { }
            return d;
        }

        /// <summary>WP6: an enum name as a display name (CamelCase split into words).</summary>
        private static string Pretty(string n)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < n.Length; i++) { if (i > 0 && char.IsUpper(n[i]) && !char.IsUpper(n[i - 1])) sb.Append(' '); sb.Append(n[i]); }
            return sb.ToString();
        }

        private sealed class StructRec { public int Id, Design, Level, Building, Founder, Site, Faction = -1; public double X, Z; public long Placed, Done = -1; }

        private static string F(double v) => Math.Round(v, 1).ToString("0.#", Inv);
        private static string Esc(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
