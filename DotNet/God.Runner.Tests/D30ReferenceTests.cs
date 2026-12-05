using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Learning;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using UBuilding = God.Sim.Unified.Building;

namespace God.Runner.Tests
{
    /// <summary>D30 WP2 (reference heuristic policy): individual-tier competence fixtures. One person with the physical infrastructure,
    /// the resources and the knowledge (every recipe) for a chain, hungry and empty-handed, left to act on its own (no placing, no
    /// scripted steps): per-link evidence of the chain, under the reference policy and under the legacy default.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D30ReferenceTests
    {
        const ushort Farm = 2033, Bakery = 2011, Hearth = 2054, Pottery = 2056, Warehouse = 2024;

        static void Calm(PrimitiveFixture f, Npc a, int hunger = 100)
        {
            a.Drives[Drive.Hunger] = hunger * 1000; a.Drives[Drive.Fatigue] = 100000; a.Drives[Drive.Cold] = 0;
            for (int c = 0; c < NeedChannels.Extensions; c++) f.Rec(a).Needs[c] = 0; // fixture setup on the body: no other need presses
        }

        static void Rested(PrimitiveFixture f, Npc a)
        {
            a.Drives[Drive.Fatigue] = 100000; a.Drives[Drive.Cold] = 0;
            for (int c = 0; c < NeedChannels.Extensions; c++) f.Rec(a).Needs[c] = 0;
        }

        static void EmptyHands(PrimitiveFixture f, Npc a)
        {
            foreach (var l in a.Carry.Where(l => !l.Empty).ToList()) Goods.Consume(f.S, null, Holder.Carry(a.Id), l.Id, l.Count, ConsumeReason.Eaten, a.Id);
            f.U.Index.MarkDirty();
        }

        /// <summary>A stand beside a fresh water point; one person who knows every recipe; the other people sent away.</summary>
        static (PrimitiveFixture f, Npc a, HeuristicPolicy pol, int s) Stand(int p3, bool legacy)
        {
            var f = PrimitiveFixture.Create(61, 2, t => t.Unification.Brain.Kind = BrainKind.Heuristic);
            Rest(f);
            int s = -1;
            foreach (var w in f.U.WaterPoints.Where(x => x.Fresh))
                for (int n = 0; n < f.Grid.Count && s < 0; n++)
                    if (f.Grid.IsLand(n) && f.Grid.Distance(n, w.Node) == 1 && Interior(f, n, 3) && Motor.Passable(f.S, n)) s = n;
            Assert.GreaterOrEqual(s, 0, "an inland stand beside a fresh water point");
            var a = f.Person(0);
            SendAway(f, s, a);
            f.Place(a, s);
            UnifiedLife.KnowAllRecipes(f.Rec(a).Brain);
            f.S.Tuning.Unification.UN6.Decide = 1;
            var pol = (HeuristicPolicy)f.S.Unification.BrainRuntime.Policy;
            if (legacy) pol.UseLegacy();
            if (p3 >= 0) pol.P3Mask = p3;
            pol.ProbeWare = Ware.Bread;
            var tr = System.Environment.GetEnvironmentVariable("D30TRACE");
            if (tr == "1") { int n = 0; pol.Trace = (id, line) => { if (id == a.Id && (line.Contains("CHOOSE") || line.Contains("JUDGE") || line.Contains("NOPLAN") || line.Contains("COVER")) && n++ < 40000) TestContext.WriteLine(line.Length > 300 ? line.Substring(0, 300) : line); }; }
            return (f, a, pol, s);
        }

        /// <summary>Per-link counts of the wheat-to-bread chain for one person.</summary>
        public sealed class Links
        {
            public bool Alive; public int Planted, Harvested, WheatTaken, Charcoal, Vessel, Drawn, Flour, Bread, BreadEaten; public long Tick;
            public override string ToString() => $"planted {Planted}, harvested {Harvested}, wheat taken {WheatTaken}, charcoal {Charcoal}, vessel {Vessel}, water drawn {Drawn}, flour {Flour}, bread {Bread}, bread eaten {BreadEaten}, alive {Alive} (t{Tick})";
        }

        /// <summary>Bread from a field: a farm, a bakery, a pottery and a hearth near a fresh water point, a warehouse holding logs, clay
        /// and wheat seed; the person is hungry, carries nothing and has seen the place once. It must plant, harvest, take the wheat,
        /// make the fuel and the vessel, draw water, bake and eat.</summary>
        static int Hunger => int.TryParse(System.Environment.GetEnvironmentVariable("D30HUNGER"), out int h) ? h : 400;

        public static Links BreadFromField(int p3, bool legacy, int ticks = 30000)
        {
            var (f, a, pol, s) = Stand(p3, legacy);
            var farm = Build(f, Farm, At(f, s, 2));
            var bk = Build(f, Bakery, At(f, s, 2, farm.Node));
            var pt = Build(f, Pottery, At(f, s, 2, farm.Node, bk.Node));
            var hh = Build(f, Hearth, At(f, s, 2, farm.Node, bk.Node, pt.Node));
            var wh = Build(f, Warehouse, At(f, s, 1, farm.Node, bk.Node, pt.Node, hh.Node));
            GiveBin(f, wh.Storage, Ware.Log, 8); GiveBin(f, wh.Storage, Ware.Clay, 3); GiveBin(f, wh.Storage, Ware.WheatSeed, 2);
            f.U.ForagePlaces.Clear(); f.U.Index.Reset(); // no wild food: what it eats it makes
            for (int k = 0; k < 300; k++) { Calm(f, a); f.Step(); } // it looks around (sees the place once)
            EmptyHands(f, a);
            var L = new Links();
            a.Drives[Drive.Hunger] = Hunger * 1000;
            for (int k = 0; k < ticks && L.BreadEaten == 0 && a.Alive; k++)
            {
                Rested(f, a); // hunger takes its own course (it rises, eating lowers it); nothing else presses; it is never moved
                f.Step();
                if (k % 50 == 49 || k == ticks - 1) Count(f, a, farm, L);
            }
            Count(f, a, farm, L); L.Tick = f.S.Tick; L.Alive = a.Alive;
            TestContext.WriteLine("probe " + string.Join(", ", pol.MakeProbe.OrderBy(kv => kv.Key).Select(kv => kv.Key + " " + kv.Value)) + "; routes set aside " + pol.RoutesSetAside + ", need makes " + pol.NeedMakes);
            Assert.IsEmpty(Bad(f));
            return L;
        }

        static void Count(PrimitiveFixture f, Npc a, UBuilding farm, Links L)
        {
            L.Planted = f.Of<CropPlanted>().Count(e => e.Building == farm.Id && e.Actor == a.Id);
            L.Harvested = f.Of<CropHarvested>().Count(e => e.Building == farm.Id);
            L.Charcoal = f.Of<Produced>().Count(e => e.Ware == Ware.Charcoal && e.Reason == ProduceReason.Crafted);
            L.Vessel = f.Of<Produced>().Count(e => (e.Ware == Ware.WaterJug || e.Ware == Ware.InfusionPot) && e.Reason == ProduceReason.Crafted);
            L.Drawn = f.Of<Produced>().Count(e => e.Ware == Ware.Water && e.Reason == ProduceReason.Drawn);
            L.Flour = f.Of<Produced>().Count(e => e.Ware == Ware.Flour && e.Reason == ProduceReason.Crafted);
            L.Bread = f.Of<Produced>().Count(e => e.Ware == Ware.Bread && e.Reason == ProduceReason.Crafted);
            L.BreadEaten = f.Of<Consumed>().Count(e => e.Ware == Ware.Bread && e.Reason == ConsumeReason.Eaten);
            L.WheatTaken = a.Carry.Where(l => !l.Empty && l.Ware == Ware.Wheat).Sum(l => l.Count) > 0 ? System.Math.Max(L.WheatTaken, 1) : L.WheatTaken;
        }

        [Test]
        public void D30_Individual_BreadFromField_ReferenceBakesAndEats_LegacyStarves()
        {
            // one person, no wild food, a farm, a bakery, a pottery, a hearth, a fresh water point and a store of logs, clay and seed: the
            // reference policy plants, harvests, takes the wheat, makes charcoal and a vessel, draws water, bakes and eats, and lives; the
            // legacy planner (before D30) harvests but never bakes and starves
            var r = BreadFromField(-1, false);
            TestContext.WriteLine("reference: " + r);
            Assert.GreaterOrEqual(r.Harvested, 1, "harvested"); Assert.GreaterOrEqual(r.Charcoal, 1, "fuel made"); Assert.GreaterOrEqual(r.Vessel, 1, "vessel made");
            Assert.GreaterOrEqual(r.Drawn, 1, "water drawn"); Assert.GreaterOrEqual(r.Bread, 1, "bread baked"); Assert.GreaterOrEqual(r.BreadEaten, 1, "bread eaten");
            Assert.IsTrue(r.Alive, "alive");
            var l = BreadFromField(-1, true);
            TestContext.WriteLine("legacy: " + l);
            Assert.AreEqual(0, l.Bread, "legacy: no bread");
        }

        /// <summary>Diagnostics: one competence chain (env D30CHAIN, D30DAYS, D30REF=0 for legacy, D30GREP filter) with the planner trace.</summary>
        [Test, Explicit("diagnostics")]
        public void D30_Diagnostics_CompetenceChain()
        {
            var c = God.Train.Competence.CompetenceChains.Get(System.Environment.GetEnvironmentVariable("D30CHAIN") ?? "agriculture");
            int days = int.TryParse(System.Environment.GetEnvironmentVariable("D30DAYS"), out int d) ? d : 4;
            var args = new Dictionary<string, string>();
            if (System.Environment.GetEnvironmentVariable("D30REF") == "0") args["policy"] = "legacy"; var p3e = System.Environment.GetEnvironmentVariable("D30P3"); if (p3e != null) args["p3"] = p3e;
            long seed = long.TryParse(System.Environment.GetEnvironmentVariable("D30SEED"), out long sd) ? sd : 900001;
            var w = God.Train.Competence.CompetenceWorld.Build(c, seed, days, args);
            var s = w.Sim.State;
            var pol = (HeuristicPolicy)s.Unification.BrainRuntime.Policy;
            var grep = (System.Environment.GetEnvironmentVariable("D30GREP") ?? "CHOOSE|NOPLAN|FAIL").Split('|');
            int n = 0;
            pol.Trace = (id, line) => { if (id == w.Person && grep.Any(line.Contains) && n++ < 3000) TestContext.WriteLine(line.Length > 260 ? line.Substring(0, 260) : line); };
            if (c.Products.Length > 0) pol.ProbeWare = c.Products[0];
            if (System.Enum.TryParse<Ware>(System.Environment.GetEnvironmentVariable("D30PROBE") ?? "", out var pw)) pol.ProbeWare = pw;
            long end = days * s.Setup.TicksPerDay;
            for (long t = 0; t < end; t++) w.Sim.Step(1);
            TestContext.WriteLine("probe " + string.Join(", ", pol.MakeProbe.OrderBy(kv => kv.Key).Select(kv => kv.Key + " " + kv.Value)) + "; routes set aside " + pol.RoutesSetAside + ", need makes " + pol.NeedMakes);
        }

        /// <summary>Regression (social agent's report): under the reference policy a store sighting stands until contradicted
        /// (<c>SeenSlot</c>), but the memoised one-pass sightings still aged it out after StoreBeliefTicks, so KnownStock differed
        /// (C1, actor 40, tick 3616: Fish 2 != 4). The cross-check must run clean past day 4 and change nothing.</summary>
        [Test]
        public void D30_MemoCrossCheck_C1_6Days_EqualsUnchecked()
        {
            ulong Hash(bool check)
            {
                var a = new Dictionary<string, string> { ["preset"] = "C1", ["seed"] = "900001", ["days"] = "6", ["quiet"] = "1", ["out"] = TestUtil.TempDir("d30-memo") };
                if (check) a["memo-check"] = "1";
                var r = God.Train.Research.ResearchRunner.FromArgs(a);
                r.Run();
                if (check) Assert.Greater(((HeuristicPolicy)r.Sim.State.Unification.BrainRuntime.Policy).MemoChecks, 10000, "the cross-check ran");
                return r.Sim.StateHash();
            }
            Assert.AreEqual(Hash(false), Hash(true), "the cross-check changes nothing");
        }

        /// <summary>Diagnostics (explicit): the health world's crop decisions (scenario developed3,stock:2, 2 days): every traced line
        /// matching D30GREP (default "Crop") of any person.</summary>
        [Test, Explicit]
        public void D30_Diagnostics_HealthCrops()
        {
            var spec = God.Train.Heuristic.HeuristicRun.FromArgs(new Dictionary<string, string> { ["scenario"] = "developed3,stock:2", ["days"] = "2" }, 900001, "heuristic");
            var grep = (System.Environment.GetEnvironmentVariable("D30GREP") ?? "Crop").Split('|');
            int n = 0, who = int.TryParse(System.Environment.GetEnvironmentVariable("D30ACTOR"), out int wa) ? wa : -1;
            spec.OnStart = sim => { var pol = (HeuristicPolicy)sim.State.Unification.BrainRuntime.Policy; pol.Trace = (id, line) => { if ((who < 0 || id == who) && grep.Any(line.Contains) && n++ < 4000) TestContext.WriteLine(id + " " + (line.Length > 240 ? line.Substring(0, 240) : line)); }; };
            God.Train.Heuristic.HeuristicRun.Run(spec);
        }

        /// <summary>Diagnostics (explicit): a community world (D30PEOPLE, default 6; seed 900001; D30DAYS, default 4): counts of the
        /// JUDGE outcomes (frame kind, step, motor status) and of the chosen chain steps (Make, Crop goals: step and reason).</summary>
        [Test, Explicit]
        public void D30_Diagnostics_CommunityChains()
        {
            int people = int.TryParse(System.Environment.GetEnvironmentVariable("D30PEOPLE"), out int pp) ? pp : 6;
            int days = int.TryParse(System.Environment.GetEnvironmentVariable("D30DAYS"), out int dd) ? dd : 4;
            long seed = long.TryParse(System.Environment.GetEnvironmentVariable("D30SEED"), out long sd) ? sd : 900001;
            var w = God.Train.Competence.CommunityWorld.Build(people, seed, days, false);
            var s = w.Sim.State;
            var pol = (HeuristicPolicy)s.Unification.BrainRuntime.Policy;
            var judge = new Dictionary<string, int>(); var chosen = new Dictionary<string, int>();
            var rx = new System.Text.RegularExpressions.Regex(@"^t\d+ CHOOSE ((Make|Crop):\d+) score -?\d+ step (\S+) \S+ '([^']*)'");
            var jx = new System.Text.RegularExpressions.Regex(@"^t\d+ JUDGE frame \d+ (\S+ \S+ \S+ \S+)");
            var digits = new System.Text.RegularExpressions.Regex(@"\d+");
            var grep = System.Environment.GetEnvironmentVariable("D30GREP")?.Split('|'); // optional: also print matching lines (D30ACTOR: one person)
            int who = int.TryParse(System.Environment.GetEnvironmentVariable("D30ACTOR"), out int wa) ? wa : -1, printed = 0;
            pol.Trace = (id, line) =>
            {
                if (grep != null && (who < 0 || id == who) && grep.Any(line.Contains) && printed++ < 3000) TestContext.WriteLine(id + " " + (line.Length > 400 ? line.Substring(0, 400) : line));
                var m = rx.Match(line);
                if (m.Success) { string k = m.Groups[2].Value + " " + m.Groups[3].Value + " '" + digits.Replace(m.Groups[4].Value, "#") + "'"; chosen[k] = chosen.TryGetValue(k, out int c) ? c + 1 : 1; return; }
                var j = jx.Match(line);
                if (j.Success) { string k = j.Groups[1].Value; judge[k] = judge.TryGetValue(k, out int c) ? c + 1 : 1; }
            };
            long end = (long)days * s.Setup.TicksPerDay;
            for (long t = 0; t < end; t++) w.Sim.Step(1);
            TestContext.WriteLine("== chosen chain steps");
            foreach (var kv in chosen.OrderByDescending(kv => kv.Value).Take(40)) TestContext.WriteLine(kv.Value + " " + kv.Key);
            TestContext.WriteLine("== judged frames (kind, step, effect, status)");
            foreach (var kv in judge.OrderByDescending(kv => kv.Value).Take(40)) TestContext.WriteLine(kv.Value + " " + kv.Key);
        }

        /// <summary>Diagnostics (explicit): where the grain goes in a settlement world (D30WORLD, default "one"; D30SEED; D30DAYS, default 12;
        /// D30REF=0 legacy). Every unit of Wheat, Flour and Bread: produced by reason, consumed by reason and by the holder it left from
        /// (carried, ground, a store, a bench's input, a bench's output, ...), the moves between holder kinds, what is left where at the
        /// end; and per person, for the first ten who harvest: harvests, wheat taken, laid out, flour and bread made, eaten.</summary>
        [Test, Explicit]
        public void D30_Diagnostics_SettlementGrain()
        {
            string key = System.Environment.GetEnvironmentVariable("D30WORLD") ?? "one";
            int days = int.TryParse(System.Environment.GetEnvironmentVariable("D30DAYS"), out int dd) ? dd : 12;
            long seed = long.TryParse(System.Environment.GetEnvironmentVariable("D30SEED"), out long sd) ? sd : 900001;
            var args = new Dictionary<string, string>();
            if (System.Environment.GetEnvironmentVariable("D30REF") == "0") args["policy"] = "legacy";
            var w = int.TryParse(System.Environment.GetEnvironmentVariable("D30PEOPLE"), out int people) // D30PEOPLE: a community world instead
                ? God.Train.Competence.CommunityWorld.Build(people, seed, days, false, args)
                : God.Train.Competence.CommunityWorld.BuildSettlement(key, seed, days, false, args);
            if (people > 0) key = people + " people";
            var s = w.Sim.State; var p = s.Population;
            var grep = System.Environment.GetEnvironmentVariable("D30GREP")?.Split('|'); // optional: matching trace lines (D30ACTOR: one person)
            int who = int.TryParse(System.Environment.GetEnvironmentVariable("D30ACTOR"), out int wa) ? wa : -1, printed = 0;
            if (grep != null) ((HeuristicPolicy)s.Unification.BrainRuntime.Policy).Trace = (id, line) => { if ((who < 0 || id == who) && grep.Any(line.Contains) && printed++ < 3000) TestContext.WriteLine(id + " " + (line.Length > 300 ? line.Substring(0, 300) : line)); };
            var track = new HashSet<Ware> { Ware.Wheat, Ware.Flour, Ware.Bread };
            var holder = new Dictionary<int, string>(); // lot -> holder kind, as of the start of the tick
            var tally = new SortedDictionary<string, long>();
            void Add(string k, long n) { tally.TryGetValue(k, out long v); tally[k] = v + n; }
            string BinCat(int bin) { var b = Goods.BinById(p, bin); return b == null ? "bin?" : b.Kind.ToString(); }
            void Snapshot()
            {
                holder.Clear();
                foreach (var g in p.Lots) if (!g.Lot.Empty && track.Contains(g.Lot.Ware)) holder[g.Lot.Id] = "ground";
                foreach (var b in p.Bins) foreach (var l in b.Lots) if (!l.Empty && track.Contains(l.Ware)) holder[l.Id] = b.Kind.ToString();
                foreach (var n in p.Living) if (n.Carry != null) foreach (var l in n.Carry) if (!l.Empty && track.Contains(l.Ware)) holder[l.Id] = "carried";
            }
            var person = new SortedDictionary<int, long[]>(); // harvests, wheat taken, wheat laid out, flour made, bread made, wheat/flour/bread eaten
            var order = new List<int>();
            long[] Of(int id) { if (!person.TryGetValue(id, out var a)) person[id] = a = new long[6]; return a; }
            var ev = new List<SimEvent>();
            long end = (long)days * s.Setup.TicksPerDay;
            long[] carryH = new long[4], carryO = new long[4]; // units, samples, wheat units, lots
            for (long t = 0; t < end; t++)
            {
                Snapshot();
                if (t % 100 == 0)
                    foreach (var n in p.Living)
                    {
                        var a = order.Contains(n.Id) ? carryH : carryO;
                        if (n.Carry != null) foreach (var l in n.Carry) if (!l.Empty) { a[0] += l.Count; a[3]++; if (l.Ware == Ware.Wheat) a[2] += l.Count; }
                        a[1]++;
                    }
                w.Sim.Step(1);
                ev.Clear(); w.Sim.DrainInto(ev);
                foreach (var e in ev)
                {
                    switch (e)
                    {
                        case CropHarvested h: Add("harvests", 1); if (!order.Contains(h.Actor)) order.Add(h.Actor); Of(h.Actor)[0]++; break;
                        case Produced pr when track.Contains(pr.Ware):
                            Add(pr.Ware + " produced " + pr.Reason, pr.Count);
                            if (pr.Reason == ProduceReason.Crafted && pr.Ware == Ware.Flour) Of(pr.Npc)[3] += pr.Count;
                            if (pr.Reason == ProduceReason.Crafted && pr.Ware == Ware.Bread) Of(pr.Npc)[4] += pr.Count;
                            break;
                        case Consumed c when track.Contains(c.Ware):
                            Add(c.Ware + " consumed " + c.Reason + " from " + (holder.TryGetValue(c.Lot, out var hk) ? hk : "?"), c.Count);
                            if (c.Reason == ConsumeReason.Eaten) Of(c.Npc)[5] += c.Count;
                            break;
                        case ItemMoved m when track.Contains(m.Ware):
                            Add(m.Ware + " moved " + (m.FromKind == HolderKind.Bin ? BinCat(m.FromId) : m.FromKind.ToString()) + " -> " + (m.ToKind == HolderKind.Bin ? BinCat(m.ToId) : m.ToKind.ToString()), m.Count);
                            if (m.FromKind == HolderKind.Carry && m.ToKind == HolderKind.Carry) Add(m.Ware + " handed over " + m.FromId + " -> " + m.ToId, m.Count);
                            if (m.Ware == Ware.Wheat) Add("Wheat moved by " + m.Actor + (order.Contains(m.Actor) ? " (harvester)" : "") + ": " + (m.FromKind == HolderKind.Bin ? BinCat(m.FromId) : m.FromKind.ToString()) + " -> " + (m.ToKind == HolderKind.Bin ? BinCat(m.ToId) : m.ToKind.ToString()), m.Count);
                            if (m.Ware == Ware.Wheat && m.FromKind == HolderKind.Bin && BinCat(m.FromId) == "Storage" && m.ToKind != HolderKind.Bin) Of(m.Actor)[1] += m.Count;
                            if (m.Ware == Ware.Wheat && m.ToKind == HolderKind.Bin && BinCat(m.ToId) == "WorkInput") Of(m.Actor)[2] += m.Count;
                            break;
                    }
                }
            }
            foreach (var g in p.Lots) if (!g.Lot.Empty && track.Contains(g.Lot.Ware)) Add(g.Lot.Ware + " left on the ground", g.Lot.Count);
            foreach (var b in p.Bins) foreach (var l in b.Lots) if (!l.Empty && track.Contains(l.Ware)) Add(l.Ware + " left in " + b.Kind, l.Count);
            foreach (var n in p.Living) if (n.Carry != null) foreach (var l in n.Carry) if (!l.Empty && track.Contains(l.Ware)) Add(l.Ware + " left carried", l.Count);
            TestContext.WriteLine("== grain ledger, world " + key + " seed " + seed + " " + days + " days" + (args.ContainsKey("policy") ? " legacy" : " reference"));
            foreach (var kv in tally) TestContext.WriteLine(kv.Value + "\t" + kv.Key);
            TestContext.WriteLine("== the first ten who harvest: harvests, wheat taken from a store, wheat laid out, flour made, bread made, grain eaten");
            foreach (int id in order.Take(10)) TestContext.WriteLine(id + "\t" + string.Join("\t", Of(id)));
            long rest = 0; foreach (var kv in person) if (!order.Take(10).Contains(kv.Key)) for (int k = 0; k < 6; k++) rest += kv.Value[k];
            TestContext.WriteLine("others (sum of all columns) " + rest);
            // fact 1: the stations of the grain's recipes, per harvester (known, remembered, told, existing, distance)
            var pol2 = (HeuristicPolicy)s.Unification.BrainRuntime.Policy;
            var grid = s.Territory.Grid;
            var grainRecipes = God.Sim.Unified.Catalogue.Recipes.Where(r => r.Inputs.Any(q => q.Ware == Ware.Wheat || q.Ware == Ware.Flour)).ToList();
            TestContext.WriteLine("== stations of the grain recipes (world): " + string.Join("; ", grainRecipes.Select(r => r.Id + " " + string.Join("+", r.Inputs.Select(q => q.Ware)) + " -> " + string.Join("+", r.Outputs.Select(q => q.Ware)) + " at " + CatId.Code(r.Station) + " minLv" + r.MinLevel
                + ": " + s.Unification.Buildings.Count(b => b.Cat == r.Station) + " built" + (s.Unification.Buildings.Any(b => b.Cat == r.Station) ? " (levels " + string.Join(",", s.Unification.Buildings.Where(b => b.Cat == r.Station).Select(b => b.Level)) + ")" : ""))));
            TestContext.WriteLine("Wheat is a raw ware (carried raw wares go to a store): " + new CatalogueMeans().RawWares.Contains(Ware.Wheat));
            foreach (int id in order.Take(10))
            {
                var n = p.Npcs.FirstOrDefault(x => x.Id == id); if (n == null || !n.Alive) { TestContext.WriteLine(id + " dead"); continue; }
                var brain = w.Sim.State.Unification.PersonOf(id)?.Brain; var mind = pol2.MindOf(id);
                var sb = new System.Text.StringBuilder(id + " at " + n.Node + ":");
                foreach (var r in grainRecipes)
                {
                    int ri = UnifiedLife.RecipeIndex(r);
                    bool knows = brain != null && ri >= 0 && Knowledge.Knows(brain, KnowledgeKind.Recipe, ri);
                    var built = s.Unification.Buildings.Where(b => b.Cat == r.Station).ToList();
                    int nearest = built.Count == 0 ? -1 : built.Min(b => grid.Distance(n.Node, b.Node));
                    int remembered = mind == null ? 0 : mind.Memory.Count(x => x.Kind == God.Sim.Unified.TargetKind.Building && x.Class == r.Station);
                    int told = mind == null ? 0 : mind.Told.Count(x => x.Class == r.Station);
                    bool design = brain != null && Knowledge.KnowsDesign(brain, r.Station);
                    sb.Append(" r" + r.Id + (knows ? " known" : " unknown") + " design" + (design ? "+" : "-") + " built " + built.Count + " nearest " + nearest + " remembered " + remembered + " told " + told + ";");
                }
                int units = n.Carry?.Where(l => !l.Empty).Sum(l => l.Count) ?? 0, wheat = n.Carry?.Where(l => !l.Empty && l.Ware == Ware.Wheat).Sum(l => l.Count) ?? 0;
                sb.Append(" carries " + units + " units (" + wheat + " wheat) in " + (n.Carry?.Count(l => !l.Empty) ?? 0) + " lots");
                TestContext.WriteLine(sb.ToString());
            }
            // fact 2: stores: room and whether any holds wheat
            var stores = s.Unification.Buildings.Where(b => b.Storage != 0).Select(b => (b, bin: Goods.BinById(p, b.Storage))).Where(x => x.bin != null).ToList();
            TestContext.WriteLine("== stores " + stores.Count + ": full (weight at cap) " + stores.Count(x => x.bin.WeightCap > 0 && x.bin.Weight >= x.bin.WeightCap) + ", mean fill " + (stores.Count == 0 ? 0 : stores.Sum(x => x.bin.WeightCap > 0 ? x.bin.Weight * 100 / x.bin.WeightCap : 0) / stores.Count) + "%");
            TestContext.WriteLine("carry occupancy, mean units carried per person-sample (harvesters | others): " + (carryH[1] == 0 ? 0 : carryH[0] * 100 / carryH[1]) / 100.0 + " | " + (carryO[1] == 0 ? 0 : carryO[0] * 100 / carryO[1]) / 100.0
                + "; of it wheat (harvesters): " + (carryH[1] == 0 ? 0 : carryH[2] * 100 / carryH[1]) / 100.0 + "; mean lots (h | o): " + (carryH[1] == 0 ? 0 : carryH[3] * 100 / carryH[1]) / 100.0 + " | " + (carryO[1] == 0 ? 0 : carryO[3] * 100 / carryO[1]) / 100.0);
        }

        [Test]
        public void D30_Diagnostics_BreadFromField()
        {
            string m = System.Environment.GetEnvironmentVariable("D30P3");
            int p3 = m == null ? -1 : System.Convert.ToInt32(m.StartsWith("0x") ? m.Substring(2) : m, 16);
            bool legacy = System.Environment.GetEnvironmentVariable("D30REF") == "0";
            TestContext.WriteLine("p3 " + (m ?? "default") + (legacy ? " legacy" : " reference") + ": " + BreadFromField(p3, legacy));
        }
    }
}
