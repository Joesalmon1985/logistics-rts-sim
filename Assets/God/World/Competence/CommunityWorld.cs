// D30 WP3 (competence benchmarks): the community-tier world (3-15 people) and the settlement-tier world (one or more developed factions).
// Deterministic; everything is a physical object or a fact: completed buildings placed through the sim's site rule, raw goods in the
// hall store (ProduceReason.Founder, no owner), people (the scenario's founders; children made through the sim's own birth path and
// given an age), a partnership and a household (the founder-family path). No scripted action, no reward. The forage-only control is
// the same world and seed with the heuristic's arm F (HeuristicPolicy.ForageOnlyFood): no Make intention for a recipe-made food and
// no crop intention; everything else (valuations, building, other making, eating made food that exists) is unchanged.
using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Population.Households;
using God.Sim.Unified;
using God.Train.Heuristic;
using God.Train.Scenario;

namespace God.Train.Competence
{
    public sealed class CommunityWorld
    {
        public GodSim Sim;
        public HRunSpec Spec;
        public string Tier, Label, Scenario;
        public long Seed;
        public bool ForageOnly;
        public ScenarioReport Report;
        /// <summary>Community tier: the one settlement kept (null in the settlement tier).</summary>
        public SettlementPlan Plan;
        public List<int> People = new List<int>(), Adults = new List<int>(), Children = new List<int>();
        public List<(int mother, int father, List<int> children)> Families = new List<(int, int, List<int>)>();
        public List<(ushort design, int node, int dist, int id, bool added)> Stations = new List<(ushort, int, int, int, bool)>();
        public List<(Ware ware, int count)> Stocked = new List<(Ware, int)>();
        public List<string> Missing = new List<string>();
        public int Removed;

        /// <summary>The community tier's chains: their stations are added to the kept settlement (where missing), their raw inputs stocked.</summary>
        public static readonly string[] CommunityChains = { "agriculture", "cook-fish", "cook-meat", "ration", "beer", "pottery", "textiles", "tools" };
        /// <summary>The ages (milli-years) of a family's children: the first comes of age on day 2, the second on day 6 (10 days a year).</summary>
        public static readonly int[] ChildAges = { 800, 400 };

        /// <summary>The families and children per family of a community of <paramref name="people"/>: 3 = a couple and one child; 6 and 9 = a
        /// couple and two children; 12 and more = two couples with two children each.</summary>
        public static (int families, int kids) FamilyShape(int people) => people >= 12 ? (2, 2) : people >= 6 ? (1, 2) : people >= 3 ? (1, 1) : (0, 0);

        static HRunSpec SpecOf(string scenario, long seed, int days, bool forageOnly, Dictionary<string, string> args)
        {
            var a = new Dictionary<string, string>(args ?? new Dictionary<string, string>(), StringComparer.Ordinal);
            a.Remove("scenario"); a.Remove("tribes"); a.Remove("persons"); a.Remove("days"); a.Remove("food-mode");
            if (forageOnly) a["food-mode"] = "forage";
            var spec = RunSetup.FromArgs(a, seed, "heuristic", days);
            spec.Scenario = ScenarioSpec.Parse(scenario); spec.Tribes = spec.Scenario.Total; spec.Days = days;
            return spec;
        }

        /// <summary>
        /// The community world: one developed faction (<c>dev:1</c>: five settlements of 15 adult founders); the settlement where the community
        /// chains' stations are nearest the hall is kept, with <paramref name="people"/> people: adults from its founders (a woman and a man
        /// first for each family) and the families' children (born through <c>Reproduction.Birth</c> to the couple, then given their ages);
        /// every other founder is removed before the first tick. The chains' missing stations and one farm per 6 people are added; the chains'
        /// raw inputs (three batches each, times people/3) and one water jug per 3 people are put in the hall store, then the
        /// settlement's other stores nearest the hall.
        /// </summary>
        public static CommunityWorld Build(int people, long seed, int days, bool forageOnly, Dictionary<string, string> args = null)
        {
            if (people < 1 || people > 15) throw new ArgumentException("community: 1 to 15 people");
            const string scen = "dev:1";
            var spec = SpecOf(scen, seed, days, forageOnly, args);
            var sim = RunSetup.Build(spec, out var rep);
            var s = sim.State; var g = s.Territory.Grid;
            var w = new CommunityWorld { Sim = sim, Spec = spec, Tier = "community", Label = people + " people", Scenario = scen, Seed = seed, ForageOnly = forageOnly, Report = rep };
            var chains = CommunityChains.Select(CompetenceChains.Get).ToList();
            var stations = chains.SelectMany(CompetenceChains.Stations).Distinct().ToList();
            int farms = Math.Max(1, (people + 5) / 6);

            SettlementPlan best = null; int bestScore = int.MaxValue;
            foreach (var x in rep.Settlements.Where(q => q.HallId != 0).OrderBy(q => q.Index))
            {
                int score = 0;
                foreach (var d in stations)
                {
                    var have = CompetenceWorld.Existing(s, x, d);
                    int node = have != null ? have.Node : CompetenceWorld.Candidate(s, rep, x, d);
                    score += node < 0 ? 1000 : g.Distance(node, x.Hall);
                }
                if (score < bestScore) { bestScore = score; best = x; }
            }
            if (best == null) throw new InvalidOperationException("community world: no settlement");
            w.Plan = best;
            foreach (var d in stations)
            {
                int want = d == ScenarioIds.Farm ? farms : 1;
                var mine = best.Buildings.Where(b => b.cat == d).ToList();
                foreach (var b in mine.Take(want)) w.Stations.Add((d, b.node, g.Distance(b.node, best.Hall), b.id, false));
                for (int k = mine.Count; k < want; k++)
                {
                    int node = CompetenceWorld.Candidate(s, rep, best, d);
                    if (node < 0 || !ScenarioBuilder.Place(s, rep, best, d, node)) { w.Missing.Add(CatId.Code(d) + ": no legal node in the settlement"); break; }
                    var nb = best.Buildings[best.Buildings.Count - 1];
                    w.Stations.Add((d, node, g.Distance(node, best.Hall), nb.id, true));
                }
            }

            // the people: adults from the kept settlement's founders, the families' couples first
            var (families, kids) = FamilyShape(people);
            int adults = people - families * kids;
            var pool = best.Founders.Select(id => s.Population.Find(id)).Where(n => n != null && Bodies.IsLivingPerson(n) && n.Stage == LifeStage.Adult && n.Life != null).OrderBy(n => n.Id).ToList();
            var women = pool.Where(n => n.Life.Sex == 0).ToList(); var men = pool.Where(n => n.Life.Sex != 0).ToList();
            var couples = new List<(Npc w, Npc m)>();
            for (int f = 0; f < families && f < women.Count && f < men.Count && couples.Count * 2 + 2 <= adults; f++) couples.Add((women[f], men[f]));
            if (couples.Count < families) w.Missing.Add("families: " + couples.Count + " of " + families + " (the settlement's founders' sexes)");
            var chosen = couples.SelectMany(c => new[] { c.w, c.m }).ToList();
            foreach (var n in pool) { if (chosen.Count >= adults) break; if (!chosen.Contains(n)) chosen.Add(n); }
            if (chosen.Count < adults) w.Missing.Add("adults: " + chosen.Count + " of " + adults);
            var keep = new HashSet<int>(chosen.Select(n => n.Id));
            var ev = new EventBuffer();
            foreach (var n in s.Population.Npcs.ToArray())
                if (Bodies.IsLivingPerson(n) && !keep.Contains(n.Id)) { PopulationModule.Kill(s, ev, n, DeathCause.None); w.Removed++; }
            w.Adults.AddRange(chosen.Select(n => n.Id).OrderBy(i => i));

            // the families: a partnership and one household (the founder-family path), then the children through the sim's birth
            foreach (var (mo, fa) in couples)
            {
                var h = mo.Household != 0 ? s.Households.Find(mo.Household) : null;
                if (h == null) h = HouseholdModule.Form(s, ev, mo, JoinReason.Founded);
                if (fa.Household != h.Id)
                {
                    if (fa.Household != 0) HouseholdModule.Move(s, ev, fa, h, LeaveReason.Partnered, JoinReason.Partnered);
                    else HouseholdModule.Join(s, ev, h, fa, JoinReason.Partnered, 0);
                }
                if (Partnerships.Between(s, mo.Id, fa.Id) == null) Partnerships.Form(s, ev, mo.Id, fa.Id, Math.Min(mo.Id, fa.Id), h.Id);
                KinCues.Believe(s, ev, mo, fa.Id, KinRole.Partner, 900, KinSource.Partnered);
                KinCues.Believe(s, ev, fa, mo.Id, KinRole.Partner, 900, KinSource.Partnered);
                var born = new List<int>();
                for (int k = 0; k < kids; k++)
                {
                    mo.Life.PregFather = fa.Id;
                    var child = Reproduction.Birth(s, ev, mo, (int)SimCalendar.Of(s).Day(s.Tick));
                    Founders.SetAge(s, child, ChildAges[Math.Min(k, ChildAges.Length - 1)]);
                    var u = s.Unification.PersonOf(child.Id);
                    if (u != null && !UnifiedLife.Helpless(s, child)) u.CarriedBy = 0; // past infancy: it walks
                    born.Add(child.Id); w.Children.Add(child.Id);
                }
                w.Families.Add((mo.Id, fa.Id, born));
            }
            w.People.AddRange(w.Adults); w.People.AddRange(w.Children);

            // goods: the chains' raw inputs (three batches each), times people/3, and one water jug per 3 people, in the hall store
            int scale = Math.Max(1, (people + 2) / 3);
            var stock = new SortedDictionary<Ware, int>();
            foreach (var c in chains) foreach (var (ware, count) in CompetenceChains.Stock(c)) stock[ware] = (stock.TryGetValue(ware, out int v) ? v : 0) + count * scale;
            stock[Ware.WaterJug] = Math.Max(1, people / 3);
            // the hall store first, then the settlement's other stores nearest the hall; the vessels, seeds and grain first
            var stores = best.Buildings.OrderBy(b => b.id == best.HallId ? 0 : 1).ThenBy(b => b.hallDist).ThenBy(b => b.id)
                .Select(b => Buildings.ById(s.Unification, b.id)).Where(b => b != null && b.Storage != 0).ToList();
            var order = stock.Keys.OrderBy(k => k == Ware.WaterJug ? 0 : k == Ware.WheatSeed ? 1 : k == Ware.Wheat ? 2 : 3).ThenBy(k => k).ToList();
            foreach (var ware in order)
            {
                int left = stock[ware], put = 0;
                foreach (var b in stores)
                {
                    if (left <= 0) break;
                    int n = Math.Min(left, Buildings.Room(s, b));
                    if (n <= 0) continue;
                    Goods.Produce(s, null, Holder.Bin(b.Storage), ware, n, -1, 0, Owner.None, ProduceReason.Founder, 0, 0);
                    left -= n; put += n;
                }
                if (put > 0) w.Stocked.Add((ware, put));
                if (left > 0) w.Missing.Add("stock " + ware + ": " + put + " of " + stock[ware] + " (store room)");
            }
            s.Population.IndexDirty = true;
            s.Unification.Index.MarkDirty(); s.Unification.Index.Reset();
            return w;
        }

        /// <summary>The settlement tier's worlds (labelled options over the developed presets; <c>founders:N</c> sets the founders per settlement).</summary>
        public static readonly (string key, string scenario, string title)[] SettlementWorlds =
        {
            ("one", "dev:1,full:1,stock:6,founders:10", "one developed faction: 5 linked settlements, 50 founders, every design, stock 6"),
            ("two", "developed2,stock:6,founders:8", "developed2: two factions, 10 settlements, 80 founders, stock 6"),
            ("three", "developed3,stock:6,founders:6", "developed3: three factions, 15 settlements, 90 founders, stock 6"),
            // D30 WP5 scenario keys (labelled options over the existing scenario options; nothing new in the builder)
            ("agri", "dev:1,full:1,stock:6,founders:10,farms:2", "WP5 agricultural economy: world one plus two more farms (farms:2)"),
            // the smelting fuel is charcoal, made only at the charcoal kiln (BLD-014), which only full:1 places: so metal is world one's
            // build (full:1 also places the deposits and metal designs), under its own key for the WP5 seed search
            ("metal", "dev:1,full:1,deposits:1,metal:1,stock:6,founders:10", "WP5 mining to metal tool: world one (full:1 places the charcoal kiln, deposits:1 and metal:1 said explicitly)"),
        };

        /// <summary>D30 WP5: the stations a WP5 world key claims, beyond the developed preset: <c>agri</c> the farms of <c>farms:2</c>
        /// (<see cref="ScenarioReport.FarmBuildings"/>), <c>metal</c> every metal-working design (<see cref="ScenarioBuilder.MetalDesigns"/>)
        /// and one deposit building per deposit design the faction's area holds (<see cref="ScenarioReport.DepositBuildings"/>; the
        /// designs its geography lacks are in <see cref="ScenarioReport.DepositMissing"/>).</summary>
        public static readonly string[] Wp5Keys = { "agri", "metal" };

        /// <summary>The settlement world <paramref name="key"/> (<see cref="SettlementWorlds"/>), as the scenario builds it: nobody removed.</summary>
        public static CommunityWorld BuildSettlement(string key, long seed, int days, bool forageOnly, Dictionary<string, string> args = null)
        {
            var def = SettlementWorlds.FirstOrDefault(x => x.key == key);
            if (def.key == null) throw new ArgumentException("settlement world: " + string.Join(", ", SettlementWorlds.Select(x => x.key)));
            var spec = SpecOf(def.scenario, seed, days, forageOnly, args);
            var sim = RunSetup.Build(spec, out var rep);
            var s = sim.State;
            var w = new CommunityWorld { Sim = sim, Spec = spec, Tier = "settlement", Label = def.key, Scenario = def.scenario, Seed = seed, ForageOnly = forageOnly, Report = rep };
            foreach (var n in s.Population.Npcs.Where(Bodies.IsLivingPerson).OrderBy(n => n.Id))
            {
                w.People.Add(n.Id);
                if (n.Stage == LifeStage.Child) w.Children.Add(n.Id); else w.Adults.Add(n.Id);
            }
            foreach (var x in rep.Settlements) foreach (var b in x.Buildings) w.Stations.Add((b.cat, b.node, b.hallDist, b.id, false));
            w.Missing.AddRange(rep.Problems);
            return w;
        }

        static class ScenarioIds { public static readonly ushort Farm = CatId.Building(33); }
    }
}
