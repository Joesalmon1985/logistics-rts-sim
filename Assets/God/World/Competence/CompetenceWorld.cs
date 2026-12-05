// D30 WP3 (competence benchmarks): the individual-tier world of one chain. Deterministic; everything is a physical object or a fact the
// person knows: completed buildings placed through the sim's site rule, goods in a hall store (ProduceReason.Founder, no owner), goods
// carried, recipes and designs known (the ordinary founder grant). No scripted action, no reward.
using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Heuristic;
using God.Train.Scenario;

namespace God.Train.Competence
{
    public sealed class CompetenceWorld
    {
        public GodSim Sim;
        public HRunSpec Spec;
        public ChainDef Chain;
        public int Person, Settlement, Hall, HallId;
        /// <summary>The chain's stations: design, node, distance from the hall, building id, whether it was added for the chain.</summary>
        public List<(ushort design, int node, int dist, int id, bool added)> Stations = new List<(ushort, int, int, int, bool)>();
        /// <summary>D30 WP6 (lead ruling 1): the buildings of the chain's END use (<see cref="ChainDef.PurposeDesigns"/>), placed the same way.</summary>
        public List<(ushort design, int node, int dist, int id, bool added)> Purposes = new List<(ushort, int, int, int, bool)>();
        /// <summary>D30 WP6 (lead ruling 2): the second adult of a threat world (0: none) and the setup strike's motor status.</summary>
        public int Second; public string Strike;
        /// <summary>D30 WP6 (lead ruling 1): END-use buildings that found no legal node (reported beside the chain's own gaps, not in
        /// <see cref="Missing"/>, which lists what the chain itself lacks).</summary>
        public List<string> PurposeGaps = new List<string>();
        public List<(Ware ware, int count)> Stocked = new List<(Ware, int)>(), Carried = new List<(Ware, int)>();
        /// <summary>What could not be provided (a design with no legal node, stock beyond the store's room): the world's own limits.</summary>
        public List<string> Missing = new List<string>();
        public int Removed;
        /// <summary>D30 WP6: stations set to a higher level for a station family (completed upgrades, like the scenario's placed buildings).</summary>
        public List<string> Raised = new List<string>();
        /// <summary>D30 WP6: stock that found no store room and was laid on the ground at the hall (ware and units).</summary>
        public List<string> Grounded = new List<string>();
        /// <summary>The world's seed: the run's seed, or the first one after it (up to <see cref="SeedTries"/>) whose geography holds every
        /// station of the chain in the developed faction's area (mines need a mountain deposit there). Recorded and reported.</summary>
        public long WorldSeed;
        public ScenarioReport Report;
        public SettlementPlan Plan;
        public const int SeedTries = 12;

        /// <summary>The base scenario: one developed faction, one founder per settlement (five settlements: halls, extractors, a hearth and
        /// the processors, dwellings), no generic stock. The chain's own stations are added in one settlement; one founder is kept.</summary>
        public const string BaseScenario = "dev:1,founders:1";

        /// <summary>Builds the world of <paramref name="chain"/>. <paramref name="args"/> are the ordinary heuristic run options
        /// (<c>RunSetup.FromArgs</c>: --p3, --food-mode, --forage-stock, ...); the scenario and tribes are the competence world's.</summary>
        public static CompetenceWorld Build(ChainDef chain, long seed, int days, Dictionary<string, string> args = null)
        {
            CompetenceWorld first = null, chainOnly = null;
            for (int k = 0; k < SeedTries; k++)
            {
                var w = BuildOnce(chain, seed + k, days, args);
                bool chainHeld = w.Missing.Count == 0 || w.Missing.All(m => m.StartsWith("stock", StringComparison.Ordinal));
                if (chainHeld && w.PurposeGaps.Count == 0) return w;
                if (first == null) first = w;
                // D30 WP6: a world that holds every station of the chain but not every END-use building is the fallback before the first
                if (chainOnly == null && chainHeld) chainOnly = w;
            }
            return chainOnly ?? first; // no seed in reach holds the chain: the first world, its gaps reported
        }

        static CompetenceWorld BuildOnce(ChainDef chain, long seed, int days, Dictionary<string, string> args)
        {
            var a = new Dictionary<string, string>(args ?? new Dictionary<string, string>(), StringComparer.Ordinal);
            foreach (var kv in chain.Args) a[kv.Key] = kv.Value; // D30 WP6: the chain's own world options (--social 1 for the threat world)
            a.Remove("scenario"); a.Remove("tribes"); a.Remove("persons"); a.Remove("days");
            var spec = RunSetup.FromArgs(a, seed, "heuristic", days);
            spec.Scenario = ScenarioSpec.Parse(BaseScenario); spec.Tribes = spec.Scenario.Total; spec.PerTribe = 1; spec.Days = days;
            var sim = RunSetup.Build(spec, out var rep);
            var s = sim.State; var g = s.Territory.Grid;
            var w = new CompetenceWorld { Sim = sim, Spec = spec, Chain = chain, WorldSeed = seed, Report = rep };
            var stations = CompetenceChains.Stations(chain);

            // the settlement: the one where the chain's stations (existing, or legally placeable) are nearest its hall in sum (a station
            // with no legal node counts 1000; ties: the lower index)
            SettlementPlan best = null; int bestScore = int.MaxValue;
            foreach (var x in rep.Settlements.Where(q => q.HallId != 0).OrderBy(q => q.Index))
            {
                int score = 0;
                foreach (var d in stations)
                {
                    var have = Existing(s, x, d);
                    int node = have != null ? have.Node : Candidate(s, rep, x, d);
                    score += node < 0 ? 1000 : g.Distance(node, x.Hall);
                }
                if (chain.SiteDesign != 0) { int sn = Candidate(s, rep, x, chain.SiteDesign); score += sn < 0 ? 1000 : g.Distance(sn, x.Hall); }
                if (score < bestScore) { bestScore = score; best = x; }
            }
            if (best == null) throw new InvalidOperationException("competence world: no settlement");
            w.Plan = best; w.Settlement = best.Index; w.Hall = best.Hall; w.HallId = best.HallId;
            foreach (var d in stations)
            {
                var have = Existing(s, best, d);
                if (have != null) { w.Stations.Add((d, have.Node, g.Distance(have.Node, best.Hall), have.Id, false)); continue; }
                int node = Candidate(s, rep, best, d);
                if (node < 0 || !ScenarioBuilder.Place(s, rep, best, d, node)) { w.Missing.Add(CatId.Code(d) + ": no legal node in the faction's area"); continue; }
                var b = best.Buildings[best.Buildings.Count - 1];
                w.Stations.Add((d, node, g.Distance(node, best.Hall), b.id, true));
            }
            // D30 WP6 (lead ruling 1): the END use's buildings, existing or placed like the stations (not in the settlement choice: the
            // chain's world is unchanged where they already stand)
            foreach (var d in chain.PurposeDesigns)
            {
                if (stations.Contains(d)) continue;
                var have = Existing(s, best, d);
                if (have != null) { w.Purposes.Add((d, have.Node, g.Distance(have.Node, best.Hall), have.Id, false)); continue; }
                int node = Candidate(s, rep, best, d);
                if (node < 0 || !ScenarioBuilder.Place(s, rep, best, d, node)) { w.PurposeGaps.Add(CatId.Code(d) + " (end use): no legal node in the faction's area"); continue; }
                var b = best.Buildings[best.Buildings.Count - 1];
                w.Purposes.Add((d, node, g.Distance(node, best.Hall), b.id, true));
            }

            // a station family's station at the level its recipes need (a completed upgrade, through the sim's own level setter)
            if (chain.StationLevel > 1)
                foreach (var st in w.Stations)
                {
                    if (!Catalogue.Recipes.Any(r => r.Station == st.design && r.MinLevel > 1)) continue;
                    var b = Buildings.ById(s.Unification, st.id);
                    var def = Catalogue.Building(st.design);
                    byte lv = (byte)Math.Min(chain.StationLevel, def?.Levels.Count ?? 1);
                    if (b != null && b.Level < lv) { Buildings.SetLevel(s, b, lv); w.Raised.Add(CatId.Code(st.design) + " L" + lv); }
                }

            // one person: the kept settlement's founder; the other founders are removed before the first tick (as the harness removes unused factions)
            if (chain.SiteDesign != 0 && Candidate(s, rep, best, chain.SiteDesign) < 0) w.Missing.Add(CatId.Code(chain.SiteDesign) + ": no legal site node in the settlement");
            w.Person = best.Founders.Count > 0 ? best.Founders[0] : 0;
            if (w.Person == 0) throw new InvalidOperationException("competence world: the settlement has no founder");
            // D30 WP6 (lead ruling 2): a threat world keeps a second adult (the founder of the nearest other settlement), set beside the person
            if (chain.Threat)
            {
                var other = rep.Settlements.Where(q => q.Index != best.Index && q.Founders.Count > 0).OrderBy(q => g.Distance(q.Hall, best.Hall)).ThenBy(q => q.Index).FirstOrDefault();
                var sn = other == null ? null : s.Population.Find(other.Founders[0]);
                var pn = s.Population.Find(w.Person);
                if (sn == null || !Bodies.IsLivingPerson(sn) || pn == null) w.Missing.Add("threat: no second adult");
                else { sn.Node = pn.Node; w.Second = sn.Id; }
            }
            var ev = new EventBuffer();
            foreach (var n in s.Population.Npcs.ToArray())
                if (Bodies.IsLivingPerson(n) && n.Id != w.Person && n.Id != w.Second) { PopulationModule.Kill(s, ev, n, DeathCause.None); w.Removed++; }

            // goods: the derived raw inputs in the hall store, the carried vessel
            var hall = Buildings.ById(s.Unification, best.HallId);
            // the hall store first; what does not fit goes to the settlement's other stores nearest the hall (D30 WP6: station families)
            var stores = new List<God.Sim.Unified.Building> { hall };
            stores.AddRange(best.Buildings.Where(b => b.id != best.HallId).OrderBy(b => b.hallDist).ThenBy(b => b.id).Select(b => Buildings.ById(s.Unification, b.id)).Where(b => b != null && b.Storage != 0));
            foreach (var (ware, count) in CompetenceChains.Stock(chain))
            {
                int left = count, put = 0;
                foreach (var b in stores)
                {
                    if (left <= 0) break;
                    int n = Math.Min(left, Buildings.Room(s, b));
                    if (n <= 0) continue;
                    Goods.Produce(s, null, Holder.Bin(b.Storage), ware, n, -1, 0, Owner.None, ProduceReason.Founder, 0, 0);
                    left -= n; put += n;
                }
                if (left > 0 && hall != null) // no store room left: the rest lies on the ground at the hall (a fixture's setup; noted)
                {
                    Goods.Produce(s, null, Holder.Ground(hall.Node), ware, left, -1, 0, Owner.None, ProduceReason.Founder, 0, 0);
                    w.Grounded.Add(ware + " " + left);
                    put += left; left = 0;
                }
                if (put > 0) w.Stocked.Add((ware, put));
                if (left > 0) w.Missing.Add("stock " + ware + ": " + put + " of " + count + " (store room)");
            }
            foreach (var (ware, count) in chain.Carry)
            {
                int lot = Goods.Produce(s, null, Holder.Carry(w.Person), ware, count, -1, 0, Owner.None, ProduceReason.Founder, w.Person, 0);
                if (lot > 0) w.Carried.Add((ware, count)); else w.Missing.Add("carry " + ware + ": no room");
            }
            s.Population.IndexDirty = true;
            s.Unification.Index.MarkDirty(); s.Unification.Index.Reset();
            // D30 WP6 (lead ruling 2): the second adult strikes the person once with the empty hand (a fixture control through the motor, the
            // world's history; the strike's ordinary effects follow: pain, the struck-by memory the person perceives). Nothing else is set.
            if (w.Second != 0)
            {
                var c = new PrimitiveControl { Actor = w.Second, Control = Prim.Use, Target = new TargetRef(God.Sim.Unified.TargetKind.Npc, w.Person), Slot = 3 };
                ev.CurrentTick = s.Tick;
                var st = Motor.Submit(s, ev, in c, ControlOrigin.Fixture);
                w.Strike = st.ToString();
                if (st != MotorStatus.Accepted) w.Missing.Add("threat: the setup strike was " + st);
            }
            return w;
        }

        /// <summary>A building of the design already in the settlement (from the base scenario), nearest the hall.</summary>
        internal static God.Sim.Unified.Building Existing(GodState s, SettlementPlan x, ushort d)
        {
            God.Sim.Unified.Building best = null; int bd = int.MaxValue;
            foreach (var b in x.Buildings)
            {
                if (b.cat != d) continue;
                var bb = Buildings.ById(s.Unification, b.id);
                if (bb != null && b.hallDist < bd) { bd = b.hallDist; best = bb; }
            }
            return best;
        }

        /// <summary>The legal node for a new completed building of the design in the settlement, nearest its hall: a collection building
        /// within its level-1 collection radius of a raw node (or deposit) of its ware; any other design where the site rule accepts it.</summary>
        public static int Candidate(GodState s, ScenarioReport rep, SettlementPlan x, ushort d)
        {
            var def = Catalogue.Building(d);
            if (def == null || def.Levels.Count == 0) return -1;
            var g = s.Territory.Grid; var u = s.Unification;
            bool hqm = HqRules.On(s);
            var lv = def.Levels[0];
            List<int> raws = null;
            if (lv.CollectWare != Ware.None)
                raws = u.RawNodes.Where(r => r.Ware == (short)lv.CollectWare && (def.Deposit == null ? r.Kind == 0 : r.Kind != 0 && r.Design == d)).Select(r => r.Node).ToList();
            int best = -1, bd = int.MaxValue;
            // inside the settlement (nearest its hall); a collection building may also stand elsewhere in the faction's area (its roads'
            // corridors included) next to its raw node or deposit, where the walk is longer
            foreach (int n in CornerSearch.Within(g, x.Hall, 14))
            {
                int dist = g.Distance(n, x.Hall);
                if (dist >= bd || dist <= 1) continue;
                if (hqm && (!HqRules.InArea(s, x.Faction, n) || ScenarioBuilder.Nearest(s, rep, x.Faction, n) != x)) continue;
                if (raws != null && !raws.Any(r => g.Distance(r, n) <= lv.CollectRadius)) continue;
                if (Sites.SiteStatus(s, d, n, hqm ? x.Faction : -1) != MotorStatus.Accepted) continue;
                best = n; bd = dist;
            }
            if (best >= 0 || raws == null) return best;
            var seen = new HashSet<int>();
            foreach (int rn in raws)
                foreach (int n in CornerSearch.Within(g, rn, lv.CollectRadius))
                {
                    if (!seen.Add(n)) continue;
                    int dist = g.Distance(n, x.Hall);
                    if (dist >= bd || dist <= 1) continue;
                    if (hqm && !HqRules.InArea(s, x.Faction, n)) continue;
                    if (Sites.SiteStatus(s, d, n, hqm ? x.Faction : -1) != MotorStatus.Accepted) continue;
                    best = n; bd = dist;
                }
            return best;
        }
    }
}
