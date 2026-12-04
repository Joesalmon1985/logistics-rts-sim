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
    /// <summary>D28 WP4 batch 2 (slices 4-6 and the R132/R133 fixes, design docs/unification/experiments/D28_PHASE3_DESIGN.md sections 3-5):
    /// heuristic-brain fixtures, each run with its switch on and off.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D28Batch2Tests
    {
        const ushort Farm = 2033, Bakery = 2011, Hearth = 2054, Pottery = 2056, Warehouse = 2024;

        static int Interior0(PrimitiveFixture f) { for (int x = 0; x < f.Grid.Count; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) return x; Assert.Fail("interior node"); return -1; }

        static void Calm(PrimitiveFixture f, Npc a, int hunger = 100)
        {
            a.Drives[Drive.Hunger] = hunger * 1000; a.Drives[Drive.Fatigue] = 100000; a.Drives[Drive.Cold] = 0;
            for (int c = 0; c < NeedChannels.Extensions; c++) f.Rec(a).Needs[c] = 0; // fixture setup on the body: no other need presses
        }

        static (PrimitiveFixture f, Npc a, HeuristicPolicy pol, int v) World(int at = -1)
        {
            var f = PrimitiveFixture.Create(61, 2, t => t.Unification.Brain.Kind = BrainKind.Heuristic);
            Rest(f);
            int v = at >= 0 ? at : Interior0(f);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            UnifiedLife.KnowAllRecipes(f.Rec(a).Brain);
            f.S.Tuning.Unification.UN6.Decide = 1;
            var pol = (HeuristicPolicy)f.S.Unification.BrainRuntime.Policy;
            var tr = System.Environment.GetEnvironmentVariable("D28TRACE");
            if (tr == "1" || tr == "2") { int n = 0; pol.Trace = (id, line) => { if (id == a.Id && (tr == "2" || line.Contains("CHOOSE") && !line.Contains("CHOOSE Explore") || line.Contains("JUDGE")) && n++ < 3000) TestContext.WriteLine(line.Length > 330 ? line.Substring(0, 330) : line); }; }
            return (f, a, pol, v);
        }

        static void EmptyHands(PrimitiveFixture f, Npc a)
        {
            foreach (var l in a.Carry.Where(l => !l.Empty).ToList()) Goods.Consume(f.S, null, Holder.Carry(a.Id), l.Id, l.Count, ConsumeReason.Eaten, a.Id);
            f.U.Index.MarkDirty();
        }

        static int Tools(PrimitiveFixture f, Npc a, Ware tool) => f.Of<InteractionCompleted>().Count(e => e.Actor == a.Id && e.Tool == tool);

        // ---------------------------------------------------------------- slice 6: WaterCarry

        [Test]
        public void D28_WaterCarry_BreadWithAJugMadeForIt()
        {
            // a fresh water point with a bakery, a pottery and a hearth beside it, logs and clay lying in a warehouse it saw, wheat in hand and
            // no food (bread is worth making): with WaterCarry the jug (filled, not used up) is planned at the water's own depth, so the bread
            // is a candidate and the whole chain runs (charcoal, a jug, water drawn, bread); without, the jug lies a level too deep and bread
            // is never a candidate
            var on = WaterRun(true);
            Assert.Greater(on.cand, 0, "bread a candidate");
            Assert.GreaterOrEqual(on.drawn, 1, "water drawn into a vessel");
            Assert.GreaterOrEqual(on.bread, 1, "bread baked with water it carried");
            var off = WaterRun(false);
            Assert.AreEqual(0, off.cand, "off: the vessel is planned one level deeper, past the charcoal it needs");
            Assert.AreEqual(0, off.bread);
        }

        static (long cand, int bread, int drawn) WaterRun(bool on, System.Action<HeuristicPolicy, HeuristicMind> setup = null, int after = 0)
        {
            var f0 = PrimitiveFixture.Create(61, 2, t => t.Unification.Brain.Kind = BrainKind.Heuristic);
            int s0 = -1;
            foreach (var w in f0.U.WaterPoints.Where(x => x.Fresh))
                for (int n = 0; n < f0.Grid.Count && s0 < 0; n++)
                    if (f0.Grid.IsLand(n) && f0.Grid.Distance(n, w.Node) == 1 && Interior(f0, n, 3) && Motor.Passable(f0.S, n)) s0 = n;
            Assert.GreaterOrEqual(s0, 0, "an inland stand beside a fresh water point");
            var (f, a, pol, v) = World(s0);
            int s = s0;
            var bk = Build(f, Bakery, At(f, s, 2));
            var pt = Build(f, Pottery, At(f, s, 2, bk.Node));
            var hh = Build(f, Hearth, At(f, s, 2, bk.Node, pt.Node));
            var wh = Build(f, Warehouse, At(f, s, 1, bk.Node, pt.Node, hh.Node));
            GiveBin(f, wh.Storage, Ware.Log, 6); GiveBin(f, wh.Storage, Ware.Clay, 2);
            pol.WaterCarry = on; pol.ProbeWare = Ware.Bread;
            f.Place(a, s);
            for (int k = 0; k < 300; k++) { Calm(f, a); f.Step(); }
            f.Place(a, s);
            setup?.Invoke(pol, pol.MindOf(a.Id)); // after the warm-up: the mind exists
            EmptyHands(f, a);
            Give(f, a, Ware.Wheat, 2);
            pol.MakeProbe.Clear();
            int bread = 0;
            for (int k = 0; k < 9000 && bread == 0; k++)
            {
                Calm(f, a, 0);
                f.Step();
                bread = f.Of<Produced>().Count(e => e.Ware == Ware.Bread && e.Reason == ProduceReason.Crafted);
            }
            for (int k = 0; k < after; k++) { Calm(f, a, 0); f.Step(); } // time to finish the intention (take the bread)
            Assert.IsEmpty(Bad(f));
            int drawn = f.Of<Produced>().Where(e => e.Ware == Ware.Water).Sum(e => e.Count);
            long cand = pol.MakeProbe.TryGetValue("candidate", out long c) ? c : 0;
            TestContext.WriteLine((on ? "on" : "off") + ": candidate " + cand + " bread " + bread + " water drawn " + drawn + " at t" + f.S.Tick + " | " + string.Join(", ", pol.MakeProbe.Where(kv => !kv.Key.Contains("vessel r")).Select(kv => kv.Key + " " + kv.Value)));
            return (cand, bread, drawn);
        }

        // ---------------------------------------------------------------- batch 3: ChainOdds

        [Test]
        public void D28_ChainOdds_AChainItNeverFinishes_IsNotStarted()
        {
            // the bread world of the WaterCarry fixture: with ChainOdds a person counts the bread intentions it starts and completes; one
            // whose own experience is 40 bread intentions started and none completed values bread at 1/41 and does not start it, while
            // the same history with ChainOdds off changes nothing
            HeuristicMind fresh = null;
            var clean = WaterRun(true, (p, m) => { p.ChainOdds = true; fresh = m; }, 600);
            Assert.GreaterOrEqual(clean.bread, 1, "no history: bread made");
            Assert.GreaterOrEqual(fresh.ChainTried.TryGetValue((int)Ware.Bread, out int t) ? t : 0, 1, "the intention counted as started");
            Assert.GreaterOrEqual(fresh.ChainDone.TryGetValue((int)Ware.Bread, out int d) ? d : 0, 1, "and as completed");
            var on = WaterRun(true, (p, m) => { p.ChainOdds = true; m.ChainTried[(int)Ware.Bread] = 40; });
            Assert.AreEqual(0, on.bread, "on: a chain it never completed is not started");
            var off = WaterRun(true, (p, m) => { p.ChainOdds = false; m.ChainTried[(int)Ware.Bread] = 40; });
            Assert.GreaterOrEqual(off.bread, 1, "off: the history is ignored");
        }

        [Test]
        public void D28_ToldStations_GoesToSeeAToldHearth()
        {
            // raw meat and a log in hand, meat worth making, no hearth seen; another person told it of a hearth 24 nodes away: with
            // ToldStations it walks there to make the meat (and the hearth becomes a memory); without, the told hearth is not a station
            var on = ToldRun(true); var off = ToldRun(false);
            Assert.GreaterOrEqual(on.walks, 1, "on: walks to the told hearth");
            Assert.IsTrue(on.seen, "on: the hearth seen and remembered");
            Assert.AreEqual(0, off.walks, "off: no walk to a told station");
            Assert.IsFalse(off.seen, "off: the far hearth is not found in the same time");
        }

        static (long walks, bool seen) ToldRun(bool on)
        {
            var (f, a, pol, v) = World();
            int far = At(f, v, 24);
            var hh = Build(f, Hearth, far);
            pol.ToldStations = on;
            for (int k = 0; k < 120; k++) { Calm(f, a); f.Step(); }
            f.Place(a, v);
            var m = pol.MindOf(a.Id);
            for (int i = m.Memory.Count - 1; i >= 0; i--) if (m.Memory[i].Kind == God.Sim.Unified.TargetKind.Building && m.Memory[i].Id == hh.Id) m.Memory.RemoveAt(i); // setup: never seen
            m.Told.Add(new HTold { Node = hh.Node, Class = Hearth, From = f.Person(1).Id, Tick = f.S.Tick });
            EmptyHands(f, a);
            Give(f, a, Ware.RawMeat, 1); Give(f, a, Ware.Log, 1);
            bool seen = false;
            for (int k = 0; k < 1500 && !seen; k++)
            {
                Calm(f, a, 0);
                f.Step();
                seen = m.FindMem(God.Sim.Unified.TargetKind.Building, hh.Id) >= 0;
            }
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine((on ? "on" : "off") + ": told-station walks " + pol.ToldStationWalks + ", hearth seen " + seen + " at t" + f.S.Tick);
            return (pol.ToldStationWalks, seen);
        }

        // ---------------------------------------------------------------- slice 4: StoreVisible

        [Test]
        public void D28_StoreVisible_DepositWhereItStaysInSight()
        {
            // two warehouses: the nearer shows 3 other wares (a fourth would lie unseen), the other a few nodes on; the person carries logs
            // (a raw ware it takes to a store): with StoreVisible it stores them where they stay in sight
            var on = StoreRun(true, out int near, out int far);
            Assert.AreEqual(far, on, "on: the store where the logs stay in sight");
            var off = StoreRun(false, out near, out far);
            Assert.AreEqual(near, off, "off: the nearest store");
        }

        static int StoreRun(bool on, out int nearId, out int farId)
        {
            var (f, a, pol, v) = World();
            var near = Build(f, Warehouse, At(f, v, 1));
            var far = Build(f, Warehouse, At(f, v, 3, near.Node));
            GiveBin(f, near.Storage, Ware.Stone, 2); GiveBin(f, near.Storage, Ware.Clay, 2); GiveBin(f, near.Storage, Ware.Reed, 2);
            nearId = near.Id; farId = far.Id;
            pol.StoreVisible = on;
            f.Place(a, v);
            for (int k = 0; k < 120; k++) { Calm(f, a); f.Step(); }
            f.Place(a, v);
            EmptyHands(f, a);
            Give(f, a, Ware.Log, 2);
            int to = 0;
            for (int k = 0; k < 2400 && to == 0; k++)
            {
                Calm(f, a, 0);
                f.Step();
                var d = f.Of<Deposited>().FirstOrDefault(e => e.Actor == a.Id && e.Ware == Ware.Log);
                if (d != null) to = d.Building;
            }
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine((on ? "on" : "off") + ": logs stored at " + to + " (near " + near.Id + ", far " + far.Id + ")");
            return to;
        }

        // ---------------------------------------------------------------- slice 5: ToolSelect

        [Test]
        public void D28_ToolSelect_BestTongsAtTheHearth()
        {
            // a fish and a log, fire tongs (600 permille) and wood tongs (800) in hand at a hearth, no food: with ToolSelect the recipe work
            // uses the fire tongs; without, the work is done empty-handed (before batch 2 only collection and site labour took a tool)
            var on = TongsRun(true); var off = TongsRun(false);
            Assert.AreEqual(1, on.fire, "on: the fire tongs at the recipe work"); Assert.AreEqual(0, on.wood);
            Assert.AreEqual(0, off.fire + off.wood, "off: no tool at recipe work");
        }

        static (int fire, int wood) TongsRun(bool on)
        {
            var (f, a, pol, v) = World();
            Build(f, Hearth, v);
            pol.ToolSelect = on;
            for (int k = 0; k < 120; k++) { Calm(f, a); f.Step(); }
            f.Place(a, f.Grid.Neighbour(v, 0));
            EmptyHands(f, a);
            Give(f, a, Ware.Fish, 1); Give(f, a, Ware.Log, 1); Give(f, a, Ware.FireTongs, 1); Give(f, a, Ware.WoodTongs, 1);
            int cooked = 0;
            for (int k = 0; k < 2400 && cooked == 0; k++)
            {
                Calm(f, a, 0);
                f.Step();
                cooked = f.Of<Produced>().Count(e => e.Ware == Ware.CookedFish && e.Reason == ProduceReason.Crafted);
            }
            Assert.IsEmpty(Bad(f));
            Assert.GreaterOrEqual(cooked, 1, "fish cooked");
            TestContext.WriteLine((on ? "on" : "off") + ": fire tongs " + Tools(f, a, Ware.FireTongs) + " wood tongs " + Tools(f, a, Ware.WoodTongs));
            return (Tools(f, a, Ware.FireTongs), Tools(f, a, Ware.WoodTongs));
        }

        [Test]
        public void D28_ToolSelect_BestCarriedAxe()
        {
            // a stone axe and a felling axe in hand by a wood node: the catalogue lists the axe row first; with ToolSelect the felling axe
            // (400 permille) is used, without it the first row's tool
            var on = AxeRun(true); var off = AxeRun(false);
            Assert.Greater(on.felling, 0, "on: the felling axe"); Assert.AreEqual(0, on.axe);
            Assert.Greater(off.axe, 0, "off: the first row's axe"); Assert.AreEqual(0, off.felling);
        }

        static (int axe, int felling) AxeRun(bool on)
        {
            var (f, a, pol, v) = World();
            var r = Raw(f, Ware.Log);
            Materialise(f, r, 6);
            pol.ToolSelect = on;
            f.Place(a, r.Node);
            Build(f, 2005, At(f, r.Node, 1)); // a woodcutter's shelter beside the wood (where logs are collected and stored)
            for (int k = 0; k < 60; k++) { Calm(f, a); f.Step(); }
            EmptyHands(f, a);
            Give(f, a, Ware.Axe, 1); Give(f, a, Ware.FellingAxe, 1);
            int axe = 0, fell = 0;
            for (int k = 0; k < 2400 && axe + fell == 0; k++)
            {
                Calm(f, a);
                f.Step();
                axe = Tools(f, a, Ware.Axe); fell = Tools(f, a, Ware.FellingAxe);
            }
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine((on ? "on" : "off") + ": axe " + axe + " felling axe " + fell);
            return (axe, fell);
        }

        // ---------------------------------------------------------------- R132 / R133 fixes

        [Test]
        public void D28_RipeCleared_NoStaleHarvestRetry()
        {
            // a person plants by its farm (R132: Hunger stands, a seed in hand) and harvests it ripe: with RipeCleared the ripe belief ends
            // with the harvest (no Harvest refused NotEnough after it); without, it walks back to harvest the plot it already took
            var on = RipeRun(true); var off = RipeRun(false);
            Assert.GreaterOrEqual(on.harvested, 1); Assert.GreaterOrEqual(off.harvested, 1);
            Assert.AreEqual(0, on.stale, "on: no stale ripe retry");
            Assert.Greater(off.stale, 0, "off: the stale belief is retried (R132)");
        }

        static (int harvested, long stale) RipeRun(bool on)
        {
            var (f, a, pol, v) = World();
            var b = Build(f, Farm, v);
            pol.RipeCleared = on;
            for (int k = 0; k < 120; k++) { Calm(f, a); f.Step(); }
            f.Place(a, f.Grid.Neighbour(v, 0));
            EmptyHands(f, a);
            Give(f, a, Ware.WheatSeed, 1);
            int harvested = 0; long end = -1;
            for (int k = 0; k < 12000; k++)
            {
                Calm(f, a, 0); // no food in hand: Hunger is a standing concern (R132) without foraging pressing
                f.Step();
                if (harvested == 0) { harvested = f.Of<CropHarvested>().Count(e => e.Building == b.Id && e.Actor == a.Id); if (harvested > 0) end = f.S.Tick + 4800; }
                if (end > 0 && f.S.Tick >= end) break;
            }
            Assert.IsEmpty(Bad(f));
            long stale = pol.CropRefused.Where(kv => kv.Key.StartsWith("Harvest:")).Sum(kv => kv.Value); // a harvest refused after its own harvest
            TestContext.WriteLine((on ? "on" : "off") + ": harvested " + harvested + " stale retries " + stale + " | " + string.Join(", ", pol.CropRefused.Select(kv => kv.Key + " " + kv.Value)) + " harvests " + f.Of<CropHarvested>().Count(e => e.Actor == a.Id));
            return (harvested, stale);
        }

        [Test]
        public void D28_FieldBinTake_FullBinEmptiedThenHarvested()
        {
            // a person plants by its farm (R132: Hunger stands, a seed in hand); while the crop grows the field's output bin is filled with
            // others' wheat: its ripe harvest is refused Full. With FieldBinTake it takes the wheat out of the bin, then harvests its crop;
            // without, it gives the crop up as gone
            var on = BinRun(true); var off = BinRun(false);
            Assert.GreaterOrEqual(on.full, 1, "on: the harvest was refused Full first"); Assert.GreaterOrEqual(off.full, 1);
            Assert.GreaterOrEqual(on.harvested, 1, "on: the bin emptied, the crop harvested");
            Assert.AreEqual(0, off.harvested, "off: the crop is given up");
        }

        [Test]
        public void D28_PartialTake_PartOfAHeavyLotTaken()
        {
            // the same full field bin (its wheat merged into one lot heavier than a carry): with FieldBinTake but not PartialTake the
            // whole-lot legality probe forbids the take, so the crop is not harvested; with both it is
            var with = BinRun(true); var without = BinRun(true, false);
            Assert.GreaterOrEqual(with.harvested, 1, "partial take: the bin emptied enough to harvest");
            Assert.AreEqual(0, without.harvested, "whole-lot only: the take never starts");
        }

        static (int harvested, long full) BinRun(bool on, bool partial = true)
        {
            var (f, a, pol, v) = World();
            var b = Build(f, Farm, v);
            pol.FieldBinTake = on; pol.PartialTake = partial; // the bin's merged wheat lot weighs more than a carry: a part of it is taken
            for (int k = 0; k < 120; k++) { Calm(f, a); f.Step(); }
            f.Place(a, f.Grid.Neighbour(v, 0));
            EmptyHands(f, a);
            Give(f, a, Ware.WheatSeed, 1);
            bool filled = false; int harvested = 0;
            for (int k = 0; k < 12000 && harvested == 0; k++)
            {
                Calm(f, a, 0);
                f.Step();
                if (!filled && f.Of<CropPlanted>().Any(e => e.Building == b.Id))
                {
                    filled = true; // setup: others' wheat fills the field's output bin (as many as it takes)
                    int cap = f.S.Tuning.Unification.UN3.WorkOutCap - Buildings.Units(f.S, b.WorkOut);
                    while (cap > 0) { int n = cap < 3 ? cap : 3; GiveBin(f, Workstations.OutputBin(b), Ware.Wheat, n); cap -= n; } // in harvest-sized lots
                    f.U.Index.MarkDirty();
                }
                harvested = f.Of<CropHarvested>().Count(e => e.Building == b.Id && e.Actor == a.Id);
            }
            Assert.IsTrue(filled, "planted");
            Assert.IsEmpty(Bad(f));
            long full = pol.CropRefused.TryGetValue("Harvest:Full", out long x) ? x : 0;
            TestContext.WriteLine((on ? "on" : "off") + ": harvested " + harvested + ", Harvest refused Full " + full + ", bin takes " + pol.FieldBinTakes + " at t" + f.S.Tick);
            return (harvested, full);
        }

        [Test]
        public void D28_PlotOccupied_FullFieldRemembered()
        {
            // every plot of the farm holds another's crop; the person (Hunger standing, a seed in hand) lays it out and is refused Full: with
            // PlotOccupied it remembers the field occupied for a growing time (still believed full when the others' crops are near ripe);
            // without, the belief lapses after half a day and the field is tried again (R132)
            var on = FullRun(true); var off = FullRun(false);
            Assert.AreEqual(1, on.full); Assert.AreEqual(1, off.full);
            Assert.Greater(on.until, on.now, "on: still believed occupied");
            Assert.Less(off.until, off.now, "off: the half-day belief lapsed");
        }

        static (long full, long until, long now) FullRun(bool on)
        {
            var (f, a, pol, v) = World();
            var b = Build(f, Farm, v);
            for (int p = 0; p < 4; p++) Crops.Add(f.U, new CropRec { Building = b.Id, Plot = (byte)p, Recipe = 1040, Planted = f.S.Tick, Ripe = f.S.Tick + 3600, LastTend = f.S.Tick });
            pol.PlotOccupied = on;
            for (int k = 0; k < 120; k++) { Calm(f, a); f.Step(); }
            f.Place(a, f.Grid.Neighbour(v, 0));
            EmptyHands(f, a);
            Give(f, a, Ware.WheatSeed, 1);
            for (int k = 0; k < 3000; k++) { Calm(f, a, 0); f.Step(); } // within the crops' growing time
            Assert.IsEmpty(Bad(f));
            long full = pol.CropRefused.TryGetValue("Plant:Full", out long n) ? n : 0;
            long until = pol.MindOf(a.Id).Crop.TryGetValue(b.Id * 4 + 3, out long u) ? u : -1;
            TestContext.WriteLine((on ? "on" : "off") + ": Plant refused Full " + full + ", field believed full until t" + until + " (now t" + f.S.Tick + ")");
            return (full, until, f.S.Tick);
        }

        [Test]
        public void D28_TendWorth_WalksBackToTend()
        {
            // the person planted at its farm and went 6 nodes off; a tend is due: with TendWorth the yield a tend adds (a wheat for bread it
            // knows how to make) is worth the walk; without, it tends only when it stands at the field
            Assert.Greater(TendRun(true), 0, "on: tended from afar");
            Assert.AreEqual(0, TendRun(false), "off: not tended");
        }

        static long TendRun(bool on)
        {
            var (f, a, pol, v) = World();
            var b = Build(f, Farm, v);
            Build(f, Bakery, At(f, v, 2));
            pol.TendWorth = on;
            for (int k = 0; k < 120; k++) { Calm(f, a); f.Step(); }
            f.Place(a, f.Grid.Neighbour(v, 0));
            EmptyHands(f, a);
            Give(f, a, Ware.WheatSeed, 1);
            int planted = 0;
            for (int k = 0; k < 3000 && planted == 0; k++) { Calm(f, a, 0); f.Step(); planted = f.Of<CropPlanted>().Count(e => e.Building == b.Id && e.Actor == a.Id); }
            Assert.AreEqual(1, planted, "planted");
            long due;
            while (!pol.MindOf(a.Id).Crop.TryGetValue(b.Id * 4 + 1, out due)) { Calm(f, a, 0); f.Step(); } // its plant judged: a tend due a day on
            while (f.S.Tick < due) { Calm(f, a, 0); f.Step(); }
            f.Place(a, At(f, v, 6)); f.U.Index.MarkDirty(); // 6 nodes off when the tend falls due
            long t0 = pol.CropsTended;
            for (int k = 0; k < 600; k++) { Calm(f, a, 0); f.Step(); }
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine((on ? "on" : "off") + ": tends " + (pol.CropsTended - t0) + " | beliefs " + string.Join(", ", pol.MindOf(a.Id).Crop.Select(kv => kv.Key + "=" + kv.Value)) + " farm " + b.Id + " mem " + pol.MindOf(a.Id).FindMem(God.Sim.Unified.TargetKind.Building, b.Id));
            return pol.CropsTended - t0;
        }

        // ---------------------------------------------------------------- memo rule

        [Test]
        public void D28_MemoCrossCheck_Batch2SwitchesOn_EqualsUnchecked()
        {
            // D28 WP2 rule for Phase 3 code: with every D28 switch on (--p3 0xffffff, batch 3 and BreadPlan included) the planner memos stay exact and the checked run has
            // the unchecked run's hash
            (HRunResult r, HeuristicPolicy pol) Run(bool check)
            {
                var a = new Dictionary<string, string> { ["scenario"] = "developed3,stock:2", ["days"] = "2", ["p3"] = "0xffffff" };
                if (check) a["memo-check"] = "1";
                var spec = HeuristicRun.FromArgs(a, 900001, "heuristic");
                GodSim sim = null;
                spec.OnStart = x => sim = x;
                var res = HeuristicRun.Run(spec);
                return (res, sim.State.Unification.BrainRuntime.Policy as HeuristicPolicy);
            }
            var on = Run(true); var off = Run(false);
            TestContext.WriteLine("checks " + on.pol.MemoChecks + " hash " + on.r.Hash);
            Assert.Greater(on.pol.MemoChecks, 100000, "the cross-check ran");
            Assert.AreEqual(off.r.Hash, on.r.Hash, "the check does not change the run");
        }

        [Test]
        public void D28_ToolLife_ToolValuedByWorkSavedOverItsLife()
        {
            // D28 batch 3 slice 7: a tool used often enough is worth the labour it saves over its expected life at the person's own rate;
            // off: the fixed R132 saving value. Every catalogue tool, at 5 and 60 counted uses, nothing carried.
            var (f, a, pol, v) = World();
            for (int k = 0; k < 300; k++) { Calm(f, a); f.Step(); }
            var m = pol.MindOf(a.Id);
            Assert.IsNotNull(m);
            EmptyHands(f, a);
            var fm = typeof(HeuristicPolicy).GetField("_m", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var gv = typeof(HeuristicPolicy).GetMethod("GoodValueCore", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            fm.SetValue(pol, m);
            int Val(Ware w, int uses, bool on) { pol.ToolLife = on; m.ToolableUses[(int)w] = uses; return (int)gv.Invoke(pol, new object[] { w }); }
            int higher = 0, lower = 0;
            foreach (var w in pol.Means.ToolRows.Select(t => t.Tool).Distinct().OrderBy(w => (int)w))
            {
                int off5 = Val(w, 5, false), on5 = Val(w, 5, true), off60 = Val(w, 60, false), on60 = Val(w, 60, true);
                TestContext.WriteLine($"{w}: 5 uses {off5} -> {on5}; 60 uses {off60} -> {on60}");
                Assert.GreaterOrEqual(on5, off5); Assert.GreaterOrEqual(on60, off60);
                Assert.GreaterOrEqual(on60, on5, w + ": more own use, more worth");
                if (on60 > off60) higher++;
                m.ToolableUses.Remove((int)w);
            }
            pol.ToolLife = false; fm.SetValue(pol, null);
            Assert.Greater(higher, 0, "some tool is worth more over its life than its fixed saving");
        }


        [Test]
        public void D28_BreadPlan_IntermediateWorthFromItsUse()
        {
            // D28 BreadPlan (off by default): a made ware with no worth of its own is worth, per unit, the own worth of a ware it is an
            // input of (known recipe, reachable station) over the units that recipe takes; a ware with its own worth keeps it exactly.
            // A bakery and a hearth beside it, seen; hungry, nothing carried (bread is worth making); every made ware, switch off then on.
            var (f, a, pol, v) = World();
            Build(f, Bakery, At(f, v, 1)); Build(f, Hearth, At(f, v, 1));
            f.Place(a, v);
            for (int k = 0; k < 120; k++) { Calm(f, a); f.Step(); }
            f.Place(a, v);
            EmptyHands(f, a);
            for (int k = 0; k < 2; k++) { Calm(f, a, 900); f.Step(); }
            EmptyHands(f, a);
            var m = pol.MindOf(a.Id);
            Assert.IsNotNull(m);
            var fm = typeof(HeuristicPolicy).GetField("_m", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var gv = typeof(HeuristicPolicy).GetMethod("GoodValueCore", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            fm.SetValue(pol, m);
            int Val(Ware w, bool on) { pol.BreadPlan = on; return (int)gv.Invoke(pol, new object[] { w }); }
            int derived = 0;
            foreach (var w in pol.Means.Made.Distinct().OrderBy(w => (int)w))
            {
                int off = Val(w, false), on = Val(w, true);
                if (off > 0) Assert.AreEqual(off, on, w + ": own worth kept");
                else if (on > 0) { derived++; TestContext.WriteLine($"{w}: 0 -> {on}"); }
            }
            pol.BreadPlan = false; fm.SetValue(pol, null);
            TestContext.WriteLine("derived " + derived);
            Assert.Greater(derived, 0, "some intermediate is worth something through its use");
        }

        [Test]
        public void D28_LevelPlans_StrongBeerBrewedAtALevelTwoBrewery()
        {
            // D28 batch 3 slice 8: beside a fresh water point a brewery at level 2, a pottery and a hearth, logs and clay in a warehouse it saw,
            // 3 wheat in hand and no food: with LevelPlans (and WaterCarry for the jug) the level-2 strong beer is planned and brewed there,
            // the level learned from the work being accepted; off, a level recipe is no means and none is brewed. (The level-2 snack and
            // level-3 meal use up more nutrition than they give at 6 portions and are rightly not made; the axes have no value here.)
            var on = LevelRun(true);
            Assert.GreaterOrEqual(on.brewed, 1, "strong beer brewed at the level-2 brewery");
            Assert.GreaterOrEqual(on.made, 1, "the level learned from the accepted work");
            Assert.AreEqual(0, LevelRun(false).brewed, "off: level-2 recipes are not planned");
        }

        static (int brewed, long made) LevelRun(bool on)
        {
            var f0 = PrimitiveFixture.Create(61, 2, t => t.Unification.Brain.Kind = BrainKind.Heuristic);
            int s0 = -1;
            foreach (var w in f0.U.WaterPoints.Where(x => x.Fresh))
                for (int n = 0; n < f0.Grid.Count && s0 < 0; n++)
                    if (f0.Grid.IsLand(n) && f0.Grid.Distance(n, w.Node) == 1 && Interior(f0, n, 3) && Motor.Passable(f0.S, n)) s0 = n;
            Assert.GreaterOrEqual(s0, 0, "an inland stand beside a fresh water point");
            var (f, a, pol, v) = World(s0);
            int s = s0;
            var br = Build(f, 2018, At(f, s, 2), 2);
            var pt = Build(f, Pottery, At(f, s, 2, br.Node));
            var hh = Build(f, Hearth, At(f, s, 2, br.Node, pt.Node));
            var wh = Build(f, Warehouse, At(f, s, 1, br.Node, pt.Node, hh.Node));
            GiveBin(f, wh.Storage, Ware.Log, 6); GiveBin(f, wh.Storage, Ware.Clay, 2);
            pol.WaterCarry = true; pol.LevelPlans = on;
            f.Place(a, s);
            for (int k = 0; k < 300; k++) { Calm(f, a); f.Step(); }
            f.Place(a, s);
            EmptyHands(f, a);
            Give(f, a, Ware.Wheat, 3);
            var m = pol.MindOf(a.Id);
            foreach (var w in pol.Means.Made) if (w != Ware.StrongBeer && w != Ware.WaterJug) m.MakeGaveUp[(int)w] = long.MaxValue; // fixture memory: only the beer (and its jug) is wanted
            int brewed = 0;
            for (int k = 0; k < 9000 && brewed == 0; k++)
            {
                Calm(f, a, 0);
                f.Step();
                brewed = f.Of<Produced>().Count(e => e.Ware == Ware.StrongBeer && e.Reason == ProduceReason.Crafted);
            }
            for (int k = 0; k < 60; k++) { Calm(f, a, 0); f.Step(); } // the work judged at the next decision
            TestContext.WriteLine($"on {on}: strong beer {brewed}, level makes {pol.LevelMakes}, refusals {pol.LevelRefusals}");
            Assert.IsEmpty(Bad(f));
            return (brewed, pol.LevelMakes);
        }

        [Test]
        public void D28_DepositTold_GoesToSeeAToldMineForOre()
        {
            // D28 batch 3 slice 9: beside a smelting works and a metal workshop, carrying charcoal and a log, a person who has felled by hand
            // often (a felling axe pays back) needs iron ore it has no remembered deposit of; a mine it was told of stands 24 nodes away:
            // with DepositTold it goes straight to see the told mine (where the deposit is worked); off it only looks around (and finds it later)
            var on = DepositRun(true);
            Assert.Greater(on.walks, 0, "on: walks to the told mine for ore");
            Assert.IsTrue(on.seen, "on: the mine seen (now a memory)");
            var off = DepositRun(false);
            Assert.AreEqual(0, off.walks);
            Assert.Less(on.at, off.at, "on: the mine found sooner than by looking around");
        }

        static (long walks, bool seen, long at) DepositRun(bool on)
        {
            var (f, a, pol, v) = World();
            Build(f, 2021, At(f, v, 2)); Build(f, 2017, At(f, v, 2));
            var mine = Build(f, 2043, At(f, v, 24));
            pol.DepositTold = on;
            for (int k = 0; k < 120; k++) { Calm(f, a); f.Step(); }
            f.Place(a, v);
            var m = pol.MindOf(a.Id);
            for (int i = m.Memory.Count - 1; i >= 0; i--) if (m.Memory[i].Kind == God.Sim.Unified.TargetKind.Building && m.Memory[i].Id == mine.Id) m.Memory.RemoveAt(i); // setup: never seen
            m.Told.Add(new HTold { Node = mine.Node, Class = 2043, From = f.Person(1).Id, Tick = f.S.Tick });
            m.ToolableUses[(int)Ware.FellingAxe] = 20; // its past felling by hand (fixture memory)
            EmptyHands(f, a);
            Give(f, a, Ware.Charcoal, 1); Give(f, a, Ware.Log, 1);
            bool seen = false;
            for (int k = 0; k < 2000 && !seen; k++)
            {
                Calm(f, a);
                m.ToolableUses[(int)Ware.FellingAxe] = 20;
                f.Step();
                seen = m.FindMem(God.Sim.Unified.TargetKind.Building, mine.Id) >= 0;
            }
            Assert.IsEmpty(Bad(f));
            TestContext.WriteLine((on ? "on" : "off") + ": deposit walks " + pol.DepositWalks + ", mine seen " + seen + " at t" + f.S.Tick);
            return (pol.DepositWalks, seen, f.S.Tick);
        }

        [Test]
        public void D28_DepositFood_IronMineFedThenOreCollected()
        {
            // D28 batch 3 slice 9: a person beside an iron deposit worked by an iron mine whose store holds no food (the catalogue deposit
            // needs one food lot per 3 units), carrying 2 mushrooms, charcoal and a log, a smelting works and a metal workshop near, and a
            // felling axe that pays back: with DepositFood the refused collection teaches it to put a mushroom in the mine's store, and the
            // ore is collected; off, it is refused NotEnough and the deposit avoided
            var on = DepositFoodRun(true);
            Assert.Greater(on.feeds, 0, "on: the mine fed");
            Assert.Greater(on.ore, 0, "on: iron ore collected");
            Assert.AreEqual(0, DepositFoodRun(false).ore, "off: no ore collected");
        }

        static (long feeds, int ore) DepositFoodRun(bool on)
        {
            for (ulong seed = 61; seed < 90; seed++)
            {
                var f = PrimitiveFixture.Create(seed, 2, t => { t.Unification.Brain.Kind = BrainKind.Heuristic; t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; });
                var def = God.Sim.Unified.Catalogue.Building(2043);
                RawNode raw = null; int site = -1, stand = -1;
                foreach (var r in f.U.RawNodes.Where(r => r.Kind != 0 && r.Design == 2043).OrderBy(r => r.Id))
                {
                    for (int n = 0; n < f.Grid.Count && site < 0; n++)
                    {
                        if (f.Grid.Distance(n, r.Node) > def.Levels[0].CollectRadius || n == r.Node) continue;
                        if (!God.Sim.Unified.World.RuleFits(f.S, def, n) || Sites.SiteStatus(f.S, 2043, n) != MotorStatus.Accepted) continue;
                        for (int d = 0; d < 6 && stand < 0; d++) { int w = f.Grid.Neighbour(r.Node, d); if (w >= 0 && w != n && f.Grid.IsLand(w) && Motor.Passable(f.S, w)) stand = w; }
                        if (stand >= 0) site = n;
                    }
                    if (site >= 0) { raw = r; break; }
                }
                if (raw == null) continue;
                Rest(f);
                var a = f.Person(0);
                SendAway(f, stand, a);
                f.Place(a, stand);
                UnifiedLife.KnowAllRecipes(f.Rec(a).Brain);
                f.S.Tuning.Unification.UN6.Decide = 1;
                var pol = (HeuristicPolicy)f.S.Unification.BrainRuntime.Policy;
                pol.DepositFood = on;
                var tr = System.Environment.GetEnvironmentVariable("D28TRACE");
                if (tr == "2") { int n = 0; pol.Trace = (id, line) => { if (id == a.Id && n++ < 3000 && !line.Contains("CHOOSE Explore")) TestContext.WriteLine(line.Length > 300 ? line.Substring(0, 300) : line); }; }
                Build(f, 2043, site);
                Build(f, 2021, At(f, stand, 2, site)); Build(f, 2017, At(f, stand, 3, site));
                for (int k = 0; k < 60; k++) { Calm(f, a); f.Step(); }
                f.Place(a, stand);
                EmptyHands(f, a);
                Give(f, a, Ware.Mushroom, 2); Give(f, a, Ware.Charcoal, 1); Give(f, a, Ware.Log, 1);
                var m = pol.MindOf(a.Id);
                int ore = 0;
                for (int k = 0; k < 3000 && ore == 0; k++)
                {
                    Calm(f, a);
                    m.ToolableUses[(int)Ware.FellingAxe] = 20; // its past felling by hand (fixture memory)
                    f.Step();
                    ore = f.Of<Produced>().Count(e => e.Ware == Ware.IronOre && e.Reason == ProduceReason.Collected);
                }
                Assert.IsEmpty(Bad(f));
                TestContext.WriteLine($"seed {seed} {(on ? "on" : "off")}: feeds {pol.DepositFeeds}, ore {ore} at t{f.S.Tick}");
                return (pol.DepositFeeds, ore);
            }
            Assert.Fail("no seed with an iron deposit and a mine site");
            return (0, 0);
        }
    }
}
