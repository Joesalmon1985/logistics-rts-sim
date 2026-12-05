using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Learning;
using God.Sim.Unified;
using NUnit.Framework;
using God.Train.Heuristic;
using static God.Runner.Tests.Support.UN3bWorld;

namespace God.Runner.Tests
{
    /// <summary>D28 WP4 batch 1 (slices 1-3, design docs/unification/experiments/D28_PHASE3_DESIGN.md): heuristic-brain fixtures, each run
    /// with its switch on and off.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D28PlanningTests
    {
        const ushort Farm = 2033, SeedPlot = 2064, Bakery = 2011, Hearth = 2054;

        static int Interior0(PrimitiveFixture f) { for (int x = 0; x < f.Grid.Count; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) return x; Assert.Fail("interior node"); return -1; }

        static void Calm(PrimitiveFixture f, Npc a, int hunger = 100)
        {
            a.Drives[Drive.Hunger] = hunger * 1000; a.Drives[Drive.Fatigue] = 100000; a.Drives[Drive.Cold] = 0;
            for (int c = 0; c < NeedChannels.Extensions; c++) f.Rec(a).Needs[c] = 0; // fixture setup on the body: no other need presses
        }

        static (PrimitiveFixture f, Npc a, HeuristicPolicy pol, int v) World()
        {
            var f = PrimitiveFixture.Create(61, 2, t => t.Unification.Brain.Kind = BrainKind.Heuristic);
            Rest(f);
            int v = Interior0(f);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            UnifiedLife.KnowAllRecipes(f.Rec(a).Brain);
            f.S.Tuning.Unification.UN6.Decide = 1;
            var pol = (HeuristicPolicy)f.S.Unification.BrainRuntime.Policy;
            pol.UseLegacy(); // D30: each D28 switch is tested on the legacy planner (one switch on, the rest as before D30)
            if (System.Environment.GetEnvironmentVariable("D28TRACE") == "1") { int n = 0; pol.Trace = (id, line) => { if (id == a.Id && (line.Contains("CHOOSE") && !line.Contains("CHOOSE Explore") || line.Contains("JUDGE")) && n++ < 3000) TestContext.WriteLine(line.Length > 330 ? line.Substring(0, 330) : line); }; }
            return (f, a, pol, v);
        }

        static void EmptyHands(PrimitiveFixture f, Npc a)
        {
            foreach (var l in a.Carry.Where(l => !l.Empty).ToList()) Goods.Consume(f.S, null, Holder.Carry(a.Id), l.Id, l.Count, ConsumeReason.Eaten, a.Id);
            f.U.Index.MarkDirty();
        }

        [Test]
        public void D28_CropDemand_PlantsForAKnownRecipe_WithoutHunger()
        {
            // a calm person with food in hand (Hunger not a standing concern) beside a farm and a bakery, carrying a wheat seed: with
            // CropDemand it plants because bread (a food it knows how to make there) needs wheat it does not have; without, it does not
            Assert.AreEqual(1, DemandRun(true), "planted for the bakery's recipe");
            Assert.AreEqual(0, DemandRun(false), "R132/R133 plant only while Hunger stands");
        }

        static int DemandRun(bool on)
        {
            var (f, a, pol, v) = World();
            var b = Build(f, Farm, v);
            Build(f, Bakery, f.Grid.Neighbour(v, 1));
            pol.CropDemand = on; pol.GrowFrame = on;
            for (int k = 0; k < 600; k++) { Calm(f, a); f.Step(); }
            f.Place(a, f.Grid.Neighbour(v, 0));
            EmptyHands(f, a);
            Give(f, a, Ware.WildVeg, 3); Give(f, a, Ware.WheatSeed, 1);
            int planted = 0;
            for (int k = 0; k < 3000 && planted == 0; k++)
            {
                Calm(f, a);
                f.Step();
                planted = f.Of<CropPlanted>().Count(e => e.Building == b.Id && e.Actor == a.Id);
            }
            Assert.IsEmpty(Bad(f));
            return planted;
        }

        [Test]
        public void D28_GrowFrame_ObtainsTheSeedAsAnyInput_ThenPlants()
        {
            // Hunger stands and no seed is in hand; the seed lies in an unaffiliated seed plot's store. With R133's seed fetch off, the Grow
            // frame obtains the seed through an ordinary Obtain frame, lays it out and plants; with the frame off too, nobody plants
            var (planted, frames) = GrowRun(true);
            Assert.AreEqual(1, planted, "planted through the Grow frame");
            Assert.GreaterOrEqual(frames, 1, "a Grow frame was begun");
            Assert.AreEqual(0, GrowRun(false).planted, "without the frame (and without R133's fetch) the R132 route needs a seed in hand");
        }

        static (int planted, long frames) GrowRun(bool on)
        {
            var (f, a, pol, v) = World();
            var b = Build(f, Farm, v);
            var sp = Build(f, SeedPlot, f.Grid.Neighbour(v, 1));
            GiveBin(f, sp.Storage, Ware.WheatSeed, 2);
            pol.SeedFetch = false; pol.GrowFrame = on;
            for (int k = 0; k < 600; k++) { Calm(f, a); f.Step(); }
            f.Place(a, f.Grid.Neighbour(v, 0));
            EmptyHands(f, a);
            int planted = 0;
            for (int k = 0; k < 3000 && planted == 0; k++)
            {
                Calm(f, a);
                f.Step();
                planted = f.Of<CropPlanted>().Count(e => e.Building == b.Id && e.Actor == a.Id);
            }
            Assert.IsEmpty(Bad(f));
            return (planted, pol.GrowFrames);
        }

        [Test]
        public void D28_CropChains_WheatToBread()
        {
            // no food in hand (bread is worth making), a farm and a bakery side by side, a wheat seed, a jug of water and a charcoal in hand, the
            // R132 crop route off: with CropChains (and the Grow frame) the bread goal plants the seed, gives the goal up while the crop grows,
            // harvests it, takes the wheat and bakes; without, wheat is a ware it cannot come by and no bread is made
            var (bread, planted) = ChainRun(true);
            Assert.GreaterOrEqual(planted, 1, "the seed planted by the bread chain");
            Assert.GreaterOrEqual(bread, 1, "bread baked from its own wheat");
            Assert.AreEqual(0, ChainRun(false).bread, "without CropChains no bread");
        }

        static (int bread, int planted) ChainRun(bool on)
        {
            var (f, a, pol, v) = World();
            var b = Build(f, Farm, v);
            Build(f, Bakery, f.Grid.Neighbour(v, 1));
            pol.CropRoute = false; pol.CropChains = on; pol.GrowFrame = on;
            for (int k = 0; k < 600; k++) { Calm(f, a); f.Step(); }
            f.Place(a, f.Grid.Neighbour(v, 0));
            EmptyHands(f, a);
            Give(f, a, Ware.WheatSeed, 1); Give(f, a, Ware.WaterJug, 1); Give(f, a, Ware.Water, 1); Give(f, a, Ware.Charcoal, 1);
            int bread = 0; long passed = -1;
            for (int k = 0; k < 24000 && bread == 0; k++)
            {
                Calm(f, a, 0); // no need presses (no food stocking), and no food in hand: bread is worth making
                var crop = f.U.Crops.FirstOrDefault(x => x.Building == b.Id);
                if (crop != null && passed != crop.Planted && f.S.Tick >= crop.Ripe) { f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty(); passed = crop.Planted; } // it passes by its field once each crop is ripe
                f.Step();
                bread = f.Of<Produced>().Count(e => e.Ware == Ware.Bread && e.Reason == ProduceReason.Crafted);
            }
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine((on ? "on" : "off") + ": bread " + bread + " at t" + f.S.Tick + ", harvest obtains " + pol.CropObtainHarvest + ", tends " + pol.CropObtainTend + ", waits " + pol.CropObtainWait + ", grows " + pol.CropObtainGrow);
            return (bread, f.Of<CropPlanted>().Count(e => e.Building == b.Id && e.Actor == a.Id));
        }

        [Test]
        public void D28_FoodAhead_CooksFishBeforeHunger()
        {
            // a calm person with forage food in hand (no food is worth making today) beside a hearth, carrying a fish and a log: with FoodAhead
            // food that keeps is worth making while the kept food it knows of is below a day of its own eating, so it cooks the fish
            Assert.GreaterOrEqual(AheadRun(true), 1, "cooked fish made ahead of hunger");
            Assert.AreEqual(0, AheadRun(false), "without FoodAhead food is made only when hungry or short in hand");
        }

        static int AheadRun(bool on)
        {
            var (f, a, pol, v) = World();
            Build(f, Hearth, v);
            pol.FoodAhead = on;
            for (int k = 0; k < 600; k++) { Calm(f, a); f.Step(); }
            f.Place(a, f.Grid.Neighbour(v, 0));
            EmptyHands(f, a);
            Give(f, a, Ware.WildVeg, 3); Give(f, a, Ware.Fish, 1); Give(f, a, Ware.Log, 1);
            int cooked = 0;
            for (int k = 0; k < 1500 && cooked == 0; k++)
            {
                Calm(f, a);
                var m = pol.MindOf(a.Id);
                if (m != null) m.Rate[(int)NeedChannel.Hunger] = 40; // its learned hunger rate (fixture memory: the calm body never shows one)
                f.Step();
                cooked = f.Of<Produced>().Count(e => e.Ware == Ware.CookedFish && e.Reason == ProduceReason.Crafted);
            }
            Assert.IsEmpty(Bad(f));
            return cooked;
        }

        [Test]
        public void D28_MemoCrossCheck_AllPhase3SwitchesOn_EqualsUnchecked()
        {
            // D28 WP2 rule for Phase 3 code: with every D28 switch on (--p3 0xff) the planner memos stay exact (a mismatch throws) and
            // the cross-checked run has the unchecked run's hash
            (HRunResult r, HeuristicPolicy pol) Run(bool check)
            {
                var a = new Dictionary<string, string> { ["scenario"] = "developed3,stock:2", ["days"] = "2", ["p3"] = "0xff" };
                if (check) a["memo-check"] = "1";
                var spec = HeuristicRun.FromArgs(a, 900001, "heuristic");
                GodSim sim = null;
                spec.OnStart = x => sim = x;
                var res = HeuristicRun.Run(spec);
                return (res, sim.State.Unification.BrainRuntime.Policy as HeuristicPolicy);
            }
            var on = Run(true); var off = Run(false);
            TestContext.WriteLine("checks " + on.pol.MemoChecks + " hash " + on.r.Hash + " grow frames " + on.pol.GrowFrames);
            Assert.Greater(on.pol.MemoChecks, 100000, "the cross-check ran");
            Assert.AreEqual(off.r.Hash, on.r.Hash, "the check does not change the run");
        }

        [Test]
        public void D28_Diagnostics_ToolRowOrder()
        {
            // D28 slice 0 diagnostics (design section 12): the order of the tool rows the planner reads (ToolFor returns the first match)
            var m = new CatalogueMeans();
            var lines = m.ToolRows.Select((t, i) => i + " " + t.Kind + " " + t.Cat + " " + t.Effect + " " + t.Tool + " " + t.Permille).ToList();
            foreach (var l in lines) TestContext.WriteLine(l);
            Assert.Greater(lines.Count, 0);
        }

        [Test]
        public void D28_Diagnostics_BreadCandidacy()
        {
            // D28 batch 2 step 2: why Make:Bread is (not) a candidate in developed3 (the first gate that drops it, per Choose); env D28P3 = mask
            string mask = System.Environment.GetEnvironmentVariable("D28P3") ?? "0xff";
            string days = System.Environment.GetEnvironmentVariable("D28DAYS") ?? "1";
            // D28 set C diagnosis: env D28SCEN (scenario) and D28SEED (seed) choose the world; defaults as before
            string scen = System.Environment.GetEnvironmentVariable("D28SCEN") ?? "developed3,stock:2";
            long seed = long.TryParse(System.Environment.GetEnvironmentVariable("D28SEED"), out long sd) ? sd : 900001;
            var a = new Dictionary<string, string> { ["scenario"] = scen, ["days"] = days, ["p3"] = mask };
            var spec = HeuristicRun.FromArgs(a, seed, "heuristic");
            HeuristicPolicy pol = null;
            var lines = new List<string>();
            spec.OnStart = x =>
            {
                pol = x.State.Unification.BrainRuntime.Policy as HeuristicPolicy; pol.ProbeWare = (Ware)System.Enum.Parse(typeof(Ware), System.Environment.GetEnvironmentVariable("D28WARE") ?? "Bread");
                string key = "Make:" + (int)pol.ProbeWare + " ";
                if (System.Environment.GetEnvironmentVariable("D28TRACE") == "1") pol.Trace = (id, line) => { if (line.Contains(key) && (line.Contains("CHOOSE " + key) || line.Contains("depth")) && lines.Count < 4000) lines.Add(id + " " + (line.Length > 300 ? line.Substring(0, 300) : line)); };
            };
            HeuristicRun.Run(spec);
            foreach (var kv in pol.MakeProbe) TestContext.WriteLine(kv.Key + " " + kv.Value);
            foreach (var l in lines) TestContext.WriteLine("T " + l);
            Assert.Greater(pol.MakeProbe.Count, 0);
        }

        [Test]
        public void D28_Diagnostics_WheatTrace()
        {
            // D28 set C diagnosis (counts only; the trace reads state, so the run equals an untraced one): wheat in the field output
            // bins at each day end (units, lots, largest lot by weight against the carry strength), and, from the planner trace, how
            // Make:Bread and Make:Flour fare: chosen, a top-6 candidate that lost (to what, by how much), unplannable, and the frames
            // of the bread chain with their results. Env D28P3, D28DAYS, D28SCEN, D28SEED as in BreadCandidacy (the diagnosis ran 15 days;
            // the default of 2 days keeps the suite fast).
            string mask = System.Environment.GetEnvironmentVariable("D28P3") ?? "0xf";
            string days = System.Environment.GetEnvironmentVariable("D28DAYS") ?? "2";
            string scen = System.Environment.GetEnvironmentVariable("D28SCEN") ?? "developed3,stock:2,farms:4";
            long seed = long.TryParse(System.Environment.GetEnvironmentVariable("D28SEED"), out long sd) ? sd : 900001;
            var spec = HeuristicRun.FromArgs(new Dictionary<string, string> { ["scenario"] = scen, ["days"] = days, ["p3"] = mask }, seed, "heuristic");
            var count = new SortedDictionary<string, long>(System.StringComparer.Ordinal);
            void N(string k, long by = 1) => count[k] = count.TryGetValue(k, out long n) ? n + by : by;
            var daily = new List<string>();
            var pendingTake = new HashSet<int>(); var whys = new List<string>();
            string kb = "Make:" + (int)Ware.Bread, kf = "Make:" + (int)Ware.Flour;
            spec.OnStart = x =>
            {
                var pol = x.State.Unification.BrainRuntime.Policy as HeuristicPolicy;
                pol.Trace = (id, line) =>
                {
                    foreach (var (key, name) in new[] { (kb, "bread"), (kf, "flour") })
                    {
                        if (line.Contains(" CHOOSE " + key + " ")) { N(name + " chosen"); continue; }
                        if (line.Contains(" NOPLAN " + key + " ")) { N(name + " noplan"); continue; }
                        if (line.Contains(" CHOOSE ") && line.Contains(" " + key + "="))
                        {
                            int i = line.IndexOf(" CHOOSE ") + 8; string win = line.Substring(i, line.IndexOf(' ', i) - i);
                            int si = line.IndexOf(" score ") + 7; long ws = long.Parse(line.Substring(si, line.IndexOf(' ', si) - si));
                            int ci = line.IndexOf(" " + key + "=") + key.Length + 2; int ce = ci; while (ce < line.Length && (char.IsDigit(line[ce]) || line[ce] == '-')) ce++;
                            long cs = long.Parse(line.Substring(ci, ce - ci));
                            string g = win.Split(':')[0]; N(name + " lost to " + g); N(name + " lost gap sum", ws - cs); N(name + " lost n");
                        }
                        if (line.Contains(" " + key + " depth "))
                        {
                            // "t.. Make:11 depth k Kind Ware design bN fedA/B [worked] [clear] -> R [stepkind why...]"
                            int d = line.IndexOf(" depth "); var parts = line.Substring(d + 7).Split(' ');
                            int ar = System.Array.IndexOf(parts, "->");
                            string res = ar >= 0 && ar + 1 < parts.Length ? parts[ar + 1] : "?";
                            string stepk = ar >= 0 && ar + 2 < parts.Length ? parts[ar + 2] : "";
                            N(name + " frame " + parts[1] + " " + parts[2] + " -> " + res + (stepk != "" ? " " + stepk : ""));
                            if (parts[1] == "Make" && parts[2] == "Bread") { var fed = System.Array.Find(parts, q => q.StartsWith("fed")); N(name + " make-bread frame " + (fed ?? "fed?") + " -> " + res + (stepk != "" ? " " + stepk : "")); }
                        }
                    }
                    // what happens to a planned TAKE of wheat for the bread chain: the next judged outcome of the same person
                    if (line.Contains(" " + kb + " depth ") && line.Contains(" Obtain " + Ware.Wheat + " ") && line.Contains("-> Step Take"))
                    {
                        if (pendingTake.Contains(id)) N("wheat take: planned again before any judged outcome");
                        pendingTake.Add(id);
                        if (whys.Count < 6) whys.Add(line.Substring(line.IndexOf("-> Step Take")));
                    }
                    else if (line.Contains(" " + kb + " depth ") && line.Contains(" Obtain " + Ware.Wheat + " ") && line.Contains("-> Step Explore") && whys.Count < 12) whys.Add(line.Substring(line.IndexOf("-> Step Explore")));
                    else if (line.Contains(" JUDGE ") && line.Contains(" Take ") && pendingTake.Remove(id))
                    {
                        var jp = line.Substring(line.IndexOf(" JUDGE ") + 7).Split(' ');
                        N("wheat take judged: " + jp[3] + " " + jp[5]); // control, motor status
                    }
                    if (line.StartsWith("OBTAIN FAIL Wheat")) N("obtain fail wheat");
                    if (line.StartsWith("ROOM FAIL Wheat")) N("room fail wheat");
                };
            };
            spec.AfterTick = (sim, t) =>
            {
                // a person with a planned wheat TAKE who stands in store reach of a field bin holding wheat: does some wheat lot fit
                // the carry room whole (what the legality mask probes), or is every lot too heavy whole (the mask forbids TAKE)?
                foreach (int id in pendingTake)
                {
                    var p = sim.State.Population.Find(id); if (p == null || !p.Alive) continue;
                    int free = God.Sim.Unified.Unified.CarryStrength(sim.State) - God.Sim.Population.PopulationModule.CarryWeight(p);
                    int wt = God.Sim.Population.PopulationModule.Weight(Ware.Wheat);
                    foreach (var b in sim.State.Unification.Buildings)
                    {
                        if (b.Cat != 2033 || sim.State.Territory.Grid.Distance(p.Node, b.Node) > God.Sim.Population.Reach.Store) continue;
                        var bin = God.Sim.Population.Goods.BinById(sim.State.Population, God.Sim.Unified.Workstations.OutputBin(b));
                        if (bin == null) continue;
                        bool any = false, fits = false;
                        foreach (var l in bin.Lots) if (l.Ware == Ware.Wheat && l.Count > 0) { any = true; if (l.Count * wt <= free) fits = true; }
                        if (any) N(fits ? "wheat take: person-ticks at a field bin where a wheat lot fits whole" : "wheat take: person-ticks at a field bin where every wheat lot is too heavy whole");
                    }
                }
                if ((t + 1) % sim.State.Setup.TicksPerDay != 0) return;
                var st = sim.State; int units = 0, lots = 0, maxLot = 0, bins = 0;
                foreach (var b in st.Unification.Buildings)
                {
                    if (b.Cat != 2033) continue;
                    var bin = God.Sim.Population.Goods.BinById(st.Population, God.Sim.Unified.Workstations.OutputBin(b));
                    if (bin == null) continue; bins++;
                    foreach (var l in bin.Lots) if (l.Ware == Ware.Wheat && l.Count > 0) { units += l.Count; lots++; if (l.Count > maxLot) maxLot = l.Count; }
                }
                daily.Add($"day {(t + 1) / st.Setup.TicksPerDay}: farms {bins}, wheat in field bins {units} in {lots} lots, largest {maxLot} units = weight {maxLot * God.Sim.Population.PopulationModule.Weight(Ware.Wheat)} against carry strength {God.Sim.Unified.Unified.CarryStrength(st)}");
            };
            var r = HeuristicRun.Run(spec);
            foreach (var l in daily) TestContext.WriteLine(l);
            foreach (var kv in count) TestContext.WriteLine("C " + kv.Key + " " + kv.Value);
            foreach (var w in whys) TestContext.WriteLine("W " + w);
            Assert.Greater(daily.Count, 0);
        }

        [Test]
        public void D28_Diagnostics_ChainDistances()
        {
            // D28 batch 2 step 1: lattice steps between the wheat -> bread chain's places in developed3 (seed 900001), for the upper bound
            var rep = God.Train.Scenario.ScenarioCheck.Build(900001, God.Train.Scenario.ScenarioSpec.Parse("dev:3,full:1,stock:2"), 12, out var s, out var hs);
            var g = s.Territory.Grid; var u = s.Unification;
            int Near(int node, params ushort[] cats) { var bs = u.Buildings.Where(b => cats.Contains(b.Cat)).ToList(); return bs.Count == 0 ? -1 : bs.Min(b => g.Distance(node, b.Node)); }
            int Water(int node) { var ws = u.WaterPoints.Where(w => w.Fresh).ToList(); return ws.Count == 0 ? -1 : ws.Min(w => g.Distance(node, w.Node)); }
            int Log(int node) { var rs = u.RawNodes.Where(r => r.Kind == 0 && r.Ware == (short)Ware.Log).ToList(); return rs.Count == 0 ? -1 : rs.Min(r => g.Distance(node, r.Node)); }
            int n = 0;
            foreach (var f in u.Buildings.Where(b => b.Cat == Farm || b.Cat == 2032).OrderBy(b => b.Id))
            {
                TestContext.WriteLine($"{f.Cat} {f.Id} fac {f.Faction}: mill {Near(f.Node, 2057)} bakery {Near(f.Node, Bakery)} hearth/kiln {Near(f.Node, Hearth, 2014)} brewery {Near(f.Node, 2018)} tavern {Near(f.Node, 2022)} hunter {Near(f.Node, 2004)} hall {Near(f.Node, 2001)} water {Water(f.Node)} log {Log(f.Node)}");
                n++;
            }
            foreach (var b in u.Buildings.Where(b => b.Cat == Bakery).OrderBy(b => b.Id))
                TestContext.WriteLine($"bakery {b.Id}: mill {Near(b.Node, 2057)} hearth/kiln {Near(b.Node, Hearth, 2014)} water {Water(b.Node)} log {Log(b.Node)}");
            Assert.Greater(n, 0);
        }
    }
}
