using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using Cat = God.Sim.Unified.Catalogue;
using TargetKind = God.Sim.Unified.TargetKind;
using UBuilding = God.Sim.Unified.Building;
using BuildingDef = God.Sim.Unified.BuildingDef;
using Capabilities = God.Sim.Unified.Capabilities;

namespace God.Runner.Tests
{
    /// <summary>
    /// P2-3 (owner: wheat grows over days; design docs/unification/catalogue/P2_TIERS_DESIGN.md 5.1, 5.3, 5.4): crops at a Field
    /// building and recipes by level, on test books (the generated catalogue plus a test field and a test station), so the mechanics
    /// hold whatever the catalogue contains. Plant spends the seed and fills a plot; the crop ripens by elapsed time with nobody near;
    /// harvest before ripeness is refused; the yield follows the tends (the seed comes back in full); a ripe crop left too long rots; a
    /// field's plots bound its crops; a recipe of level 2 runs only at level 2. Scripted fixture mechanics; no brain is involved.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class P23CropTests
    {
        const ushort TestField = 2991, TestStation = 2992, CropRecipe = 29001, PlainRecipe = 29002, UpgradeRecipe = 29003; // below 32768: a RecipeWork A names a recipe id
        const byte PlantSlot = 1, TendSlot = 2, HarvestSlot = 3, InputSlot = 1, WorkSlot = 3;
        const int Grow = 3600, PlantLabour = 60, Plots = 4;
        const short TendsForFull = 2;

        /// <summary>The generated catalogue plus a test field (4 plots; 1 seed -> 3 wheat + 1 seed over 3 days, tends for a full yield 2)
        /// and a test station whose second recipe needs level 2 (P2-3c).</summary>
        static InteractionBook Book()
        {
            var field = new BuildingDef(TestField,
                new[] { new BuildingLevelDef(60, new WareQty[0], 0, 0, 0, Ware.None, 0, Plots) },
                PlacementRule.Land, 0, Capabilities.Field,
                new[]
                {
                    new InteractionDef(TargetKind.Building, TestField, InputSlot, SourceReq.Any, 0, 1, 10, new EffectDef(EffectKind.WorkInput, 0)),
                    new InteractionDef(TargetKind.Building, TestField, PlantSlot, SourceReq.EmptyHand, 0, 1, 0, new EffectDef(EffectKind.Plant, 0)),
                    new InteractionDef(TargetKind.Building, TestField, TendSlot, SourceReq.EmptyHand, 0, 1, 60, new EffectDef(EffectKind.Tend, TendsForFull)),
                    new InteractionDef(TargetKind.Building, TestField, HarvestSlot, SourceReq.EmptyHand, 0, 1, 120, new EffectDef(EffectKind.Harvest, TendsForFull)),
                },
                new[] { new RecipeDef(CropRecipe, TestField, new[] { new WareQty(Ware.WheatSeed, 1) }, new[] { new WareQty(Ware.Wheat, 3), new WareQty(Ware.WheatSeed, 1) }, PlantLabour, 0, Grow) });
            var station = new BuildingDef(TestStation,
                new[] { new BuildingLevelDef(60, new WareQty[0], 0, 0, 0, Ware.None, 0), new BuildingLevelDef(60, new WareQty[0], 0, 0, 0, Ware.None, 0) },
                PlacementRule.Land, 0, Capabilities.Workstation,
                new[]
                {
                    new InteractionDef(TargetKind.Building, TestStation, InputSlot, SourceReq.Any, 0, 1, 10, new EffectDef(EffectKind.WorkInput, 0)),
                    new InteractionDef(TargetKind.Building, TestStation, WorkSlot, SourceReq.EmptyHand, 0, 1, 0, new EffectDef(EffectKind.RecipeWork, 0)),
                },
                new[]
                {
                    new RecipeDef(PlainRecipe, TestStation, new[] { new WareQty(Ware.Log, 1) }, new[] { new WareQty(Ware.Plank, 1) }, 60, 0),
                    new RecipeDef(UpgradeRecipe, TestStation, new[] { new WareQty(Ware.Stone, 1) }, new[] { new WareQty(Ware.Clay, 1) }, 60, 0, 0, 2),
                });
            return new InteractionBook(Cat.Objects, Cat.Buildings.Concat(new[] { field, station }));
        }

        static PrimitiveFixture World(ulong seed = 61)
        {
            var f = PrimitiveFixture.Create(seed, 2, t =>
            {
                t.Unification.Needs.ActiveMask = 0xFFF;
                t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40;
                t.Unification.UN5.PracticeGain = 0; // durations are compared exactly
            });
            Rest(f);
            f.UseTables(Book(), EffectRegistry.Table);
            return f;
        }

        static int Interior0(PrimitiveFixture f, int skip = 0)
        {
            for (int x = 0; x < f.Grid.Count; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x) && skip-- <= 0) return x;
            Assert.Fail("interior node"); return -1;
        }

        /// <summary>
        /// Time passes with nobody working: in steps of 100 ticks every body is rested and relieved of every need (test setup on the
        /// bodies, so a fixture of several days never weakens a person), then the world steps.
        /// </summary>
        public static void Pass(PrimitiveFixture f, int ticks)
        {
            while (ticks > 0)
            {
                int k = ticks < 100 ? ticks : 100;
                Rest(f);
                foreach (var n in f.People())
                    for (int c = 0; c < NeedChannels.Count; c++) if (c != (int)NeedChannel.Pain) Needs.Apply(f.S, n, (NeedChannel)c, -1000);
                f.Step(k);
                ticks -= k;
            }
            Rest(f);
        }

        /// <summary>A field at an interior node, the person beside it and everyone else far away.</summary>
        static UBuilding Field(PrimitiveFixture f, Npc a, int skip = 0)
        {
            int v = Interior0(f, skip);
            var b = Build(f, TestField, v);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            f.U.Index.MarkDirty();
            return b;
        }

        static MotorStatus Plant(PrimitiveFixture f, Npc a, UBuilding b) => Use(f, a, T(TargetKind.Building, b.Id), 0, PlantSlot);
        static MotorStatus Tend(PrimitiveFixture f, Npc a, UBuilding b) => Use(f, a, T(TargetKind.Building, b.Id), 0, TendSlot);
        static MotorStatus Harvest(PrimitiveFixture f, Npc a, UBuilding b) => Use(f, a, T(TargetKind.Building, b.Id), 0, HarvestSlot);
        static int Out(PrimitiveFixture f, UBuilding b, Ware w) => BinCount(f, Workstations.OutputBin(b), w);
        static int In(PrimitiveFixture f, UBuilding b, Ware w) => BinCount(f, Workstations.InputBin(b), w);

        // ---------------------------------------------------------------- planting

        [Test]
        public void Plant_SpendsTheSeed_FillsThePlots_ThenFull()
        {
            var f = World();
            var a = f.Person(0);
            var b = Field(f, a);
            Assert.AreEqual(MotorStatus.NotEnough, Plant(f, a, b), "no seed on the field's bench");
            GiveBin(f, Workstations.InputBin(b), Ware.WheatSeed, Plots + 1);
            var c = f.C(Prim.Use, a, T(TargetKind.Building, b.Id), 0, PlantSlot);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(c));
            Assert.AreEqual(PlantLabour, f.Rec(a).ActionTicksLeft, "planting takes the crop recipe's labour (the row's Ticks are 0)");
            Run(f, a, false);
            Assert.AreEqual(MotorStatus.Accepted, f.Rec(a).LastResult);
            for (int i = 1; i < Plots; i++) Assert.AreEqual(MotorStatus.Accepted, Plant(f, a, b), "plot " + i);
            Assert.AreEqual(Plots, Crops.CountAt(f.U, b.Id), "one crop per plot");
            Assert.AreEqual(Enumerable.Range(0, Plots).ToArray(), f.U.Crops.Where(x => x.Building == b.Id).Select(x => (int)x.Plot).ToArray(), "plots 0.. in order");
            Assert.AreEqual(MotorStatus.Full, Plant(f, a, b), "every plot carries a crop");
            Assert.AreEqual(1, In(f, b, Ware.WheatSeed), "one seed per crop spent");
            Assert.AreEqual(Plots, f.S.Population.Ledger.ConsumedBy(ConsumeReason.ProcessInput, Ware.WheatSeed), "booked as a recipe input");
            Assert.AreEqual(Plots, f.Of<CropPlanted>().Count(e => e.Building == b.Id && e.Recipe == CropRecipe));
            var first = f.U.Crops.First(x => x.Building == b.Id);
            Assert.AreEqual(first.Planted + Grow, first.Ripe, "ripe GrowTicks after planting");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Harvest_BeforeRipe_Refused_RipensWithNobodyNear()
        {
            var f = World();
            var a = f.Person(0);
            var b = Field(f, a);
            Assert.AreEqual(MotorStatus.NoInteraction, Harvest(f, a, b), "no crop on the field");
            GiveBin(f, Workstations.InputBin(b), Ware.WheatSeed, 1);
            Assert.AreEqual(MotorStatus.Accepted, Plant(f, a, b));
            Assert.AreEqual(MotorStatus.NotEnough, Harvest(f, a, b), "harvest before the crop is ripe");
            var crop = f.U.Crops.Single();
            int stand = a.Node;
            f.Place(a, FarFrom(f, b.Node)); f.U.Index.MarkDirty(); // nobody near the field while it grows
            Pass(f, (int)(crop.Ripe - 1 - f.S.Tick));
            f.Place(a, stand); f.U.Index.MarkDirty();
            Assert.AreEqual(crop.Ripe - 1, f.S.Tick);
            Assert.AreEqual(MotorStatus.NotEnough, Harvest(f, a, b), "one tick before ripeness");
            Pass(f, 1);
            Assert.AreEqual(MotorStatus.Accepted, Harvest(f, a, b), "ripe: harvested");
            Assert.AreEqual(1, Out(f, b, Ware.Wheat), "untended: a third of the wheat");
            Assert.AreEqual(1, Out(f, b, Ware.WheatSeed), "the seed comes back in full");
            Assert.AreEqual(0, f.U.Crops.Count);
            Assert.AreEqual(1, f.Of<CropHarvested>().Count(e => e.Building == b.Id && e.Tends == 0 && e.Outputs == 2));
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- tending and yield

        [Test]
        public void Yield_FollowsTheTends_OncePerDay_SeedNeverScaled()
        {
            var f = World();
            var a = f.Person(0);
            var x = Field(f, a);
            int day = SimCalendar.Of(f.S).TicksPerDay;
            GiveBin(f, Workstations.InputBin(x), Ware.WheatSeed, 1);
            Assert.AreEqual(MotorStatus.Accepted, Plant(f, a, x));
            Assert.AreEqual(MotorStatus.NoInteraction, Tend(f, a, x), "planted today: nothing to tend yet");
            Pass(f, day);
            Assert.AreEqual(MotorStatus.Accepted, Tend(f, a, x), "day 1");
            Assert.AreEqual(MotorStatus.NoInteraction, Tend(f, a, x), "once a day");
            Pass(f, day);
            Assert.AreEqual(MotorStatus.Accepted, Tend(f, a, x), "day 2");
            Assert.AreEqual(2, f.U.Crops.Single().Tends);
            Pass(f, (int)(f.U.Crops.Single().Ripe - f.S.Tick));
            Assert.AreEqual(MotorStatus.NoInteraction, Tend(f, a, x), "a ripe crop is not tended");
            Assert.AreEqual(MotorStatus.Accepted, Harvest(f, a, x));
            Assert.AreEqual(3, Out(f, x, Ware.Wheat), "two tends: the full 3 wheat");
            Assert.AreEqual(1, Out(f, x, Ware.WheatSeed), "and the seed");
            // the yield table: 0, 1, 2 (and more) tends; the seed in full every time
            var r = f.U.Book.Building(TestField).Recipes[0];
            var wheat = r.Outputs.First(q => q.Ware == Ware.Wheat); var seed = r.Outputs.First(q => q.Ware == Ware.WheatSeed);
            Assert.AreEqual(new[] { 1, 2, 3, 3 }, new[] { 0, 1, 2, 5 }.Select(t => Crops.Yield(f.S, r, wheat, t, TendsForFull)).ToArray());
            Assert.AreEqual(new[] { 1, 1, 1, 1 }, new[] { 0, 1, 2, 5 }.Select(t => Crops.Yield(f.S, r, seed, t, TendsForFull)).ToArray());
            Assert.AreEqual(3, Crops.Yield(f.S, r, wheat, 0, 0), "no tending asked: the full yield");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void ThreeGenerations_FromOneSeed()
        {
            var f = World();
            var a = f.Person(0);
            var b = Field(f, a);
            int day = SimCalendar.Of(f.S).TicksPerDay;
            GiveBin(f, Workstations.InputBin(b), Ware.WheatSeed, 1);
            for (int g = 0; g < 3; g++)
            {
                Assert.AreEqual(1, In(f, b, Ware.WheatSeed) + Out(f, b, Ware.WheatSeed), "generation " + g + ": one seed");
                if (Out(f, b, Ware.WheatSeed) > 0)
                {
                    // the harvest is taken out (TAKE from the output bin, a lot at a time) and the seed goes back on the bench
                    for (int k = 0; k < 4 && Out(f, b, Ware.Wheat) + Out(f, b, Ware.WheatSeed) > 0; k++)
                        Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Building, b.Id)), "take the harvest");
                    int lot = CarryLot(a, Ware.WheatSeed);
                    Assert.Greater(lot, 0, "the seed in hand");
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, b.Id), lot, InputSlot), "seed on the bench");
                }
                Assert.AreEqual(MotorStatus.Accepted, Plant(f, a, b), "plant generation " + g);
                Pass(f, day); Assert.AreEqual(MotorStatus.Accepted, Tend(f, a, b));
                Pass(f, day); Assert.AreEqual(MotorStatus.Accepted, Tend(f, a, b));
                Pass(f, (int)(f.U.Crops.Single().Ripe - f.S.Tick));
                Assert.AreEqual(MotorStatus.Accepted, Harvest(f, a, b), "harvest generation " + g);
                Assert.GreaterOrEqual(Out(f, b, Ware.WheatSeed), 1, "generation " + g + " gives its seed back");
            }
            Assert.AreEqual(3 * 3, CarryCount(a, Ware.Wheat) + Out(f, b, Ware.Wheat), "three tended harvests of 3 wheat");
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- loss

        [Test]
        public void RipeCrop_LeftTooLong_Rots()
        {
            var f = World();
            var a = f.Person(0);
            var b = Field(f, a);
            GiveBin(f, Workstations.InputBin(b), Ware.WheatSeed, 1);
            Assert.AreEqual(MotorStatus.Accepted, Plant(f, a, b));
            var crop = f.U.Crops.Single();
            int rot = f.S.Tuning.Unification.P23.CropRotTicks;
            Assert.Greater(rot, 0);
            Pass(f, (int)(crop.Ripe + rot - 1 - f.S.Tick));
            Assert.AreEqual(1, f.U.Crops.Count, "still harvestable at the end of the window");
            Pass(f, 3);
            Assert.AreEqual(0, f.U.Crops.Count, "rotted");
            var e = f.Of<CropRotted>().Single();
            Assert.AreEqual(b.Id, e.Building); Assert.AreEqual(CropRecipe, e.Recipe); Assert.AreEqual(4, e.Units, "the full yield lost (3 wheat + 1 seed)");
            Assert.AreEqual(MotorStatus.NoInteraction, Harvest(f, a, b), "nothing left to harvest");
            Assert.AreEqual(0, Out(f, b, Ware.Wheat) + Out(f, b, Ware.WheatSeed));
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void RemovedField_LosesItsCrops()
        {
            var f = World();
            var a = f.Person(0);
            var b = Field(f, a);
            GiveBin(f, Workstations.InputBin(b), Ware.WheatSeed, 2);
            Assert.AreEqual(MotorStatus.Accepted, Plant(f, a, b));
            Assert.AreEqual(MotorStatus.Accepted, Plant(f, a, b));
            Assert.IsTrue(Buildings.Remove(f.S, null, b), "an empty field is removed");
            Assert.AreEqual(0, f.U.Crops.Count, "its crops are lost with it");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void CropInvariant_FlagsACropOffItsPlots()
        {
            var f = World();
            var a = f.Person(0);
            var b = Field(f, a);
            Assert.IsEmpty(Bad(f));
            Crops.Add(f.U, new CropRec { Building = b.Id, Plot = Plots, Recipe = CropRecipe, Planted = f.S.Tick, Ripe = f.S.Tick + Grow, LastTend = f.S.Tick });
            Assert.IsTrue(Bad(f).Any(x => x.StartsWith("Crop-1")), "a crop on a plot the level does not offer");
            f.U.Crops.Clear();
            Crops.Add(f.U, new CropRec { Building = b.Id + 1000, Plot = 0, Recipe = CropRecipe, Planted = f.S.Tick, Ripe = f.S.Tick + Grow, LastTend = f.S.Tick });
            Assert.IsTrue(Bad(f).Any(x => x.StartsWith("Crop-1")), "a crop at no building");
        }

        // ---------------------------------------------------------------- determinism and saves

        static ulong Script(ulong seed)
        {
            var f = World(seed);
            var a = f.Person(0);
            var b = Field(f, a);
            int day = SimCalendar.Of(f.S).TicksPerDay;
            GiveBin(f, Workstations.InputBin(b), Ware.WheatSeed, 2);
            Assert.AreEqual(MotorStatus.Accepted, Plant(f, a, b));
            Assert.AreEqual(MotorStatus.Accepted, Plant(f, a, b));
            Pass(f, day);
            Assert.AreEqual(MotorStatus.Accepted, Tend(f, a, b));
            return f.Sim.StateHash();
        }

        [Test]
        public void Crops_Determinism_And_SaveRoundTrip()
        {
            Assert.AreEqual(Script(61), Script(61), "the same script twice: the same hash");
            var f = World();
            var a = f.Person(0);
            var b = Field(f, a);
            GiveBin(f, Workstations.InputBin(b), Ware.WheatSeed, 1);
            ulong before = f.Sim.StateHash();
            Assert.AreEqual(MotorStatus.Accepted, Plant(f, a, b));
            Assert.AreNotEqual(before, f.Sim.StateHash(), "a crop is state");
            var loaded = SaveFile.FromJson(SaveFile.From(f.Sim, "x").ToJson()).ToSim();
            var c0 = f.U.Crops.Single(); var c1 = loaded.State.Unification.Crops.Single();
            Assert.AreEqual(new object[] { c0.Building, c0.Plot, c0.Recipe, c0.Planted, c0.Ripe, c0.LastTend, c0.Tends }, new object[] { c1.Building, c1.Plot, c1.Recipe, c1.Planted, c1.Ripe, c1.LastTend, c1.Tends }, "the crop is saved");
            Assert.AreEqual(f.Sim.StateHash(), loaded.StateHash(), "and hashes the same after loading");
        }

        // ---------------------------------------------------------------- P2-3c: recipes by level

        [Test]
        public void RecipeOfLevel2_RunsOnlyAtLevel2()
        {
            var f = World();
            var a = f.Person(0);
            int v = Interior0(f);
            var b = Build(f, TestStation, v);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            GiveBin(f, Workstations.InputBin(b), Ware.Stone, 1);
            Assert.AreEqual(MotorStatus.NoInteraction, Use(f, a, T(TargetKind.Building, b.Id), 0, WorkSlot, UpgradeRecipe), "named: not offered at level 1");
            Assert.AreEqual(MotorStatus.NoInteraction, Use(f, a, T(TargetKind.Building, b.Id), 0, WorkSlot), "by the bench: no recipe of level 1 takes a stone");
            Assert.AreEqual(1, In(f, b, Ware.Stone), "nothing spent");
            Buildings.SetLevel(f.S, b, 2);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, b.Id), 0, WorkSlot), "level 2: the bench makes it");
            Assert.AreEqual(1, Out(f, b, Ware.Clay));
            GiveBin(f, Workstations.InputBin(b), Ware.Log, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, b.Id), 0, WorkSlot, PlainRecipe), "a level-1 recipe still runs at level 2");
            Assert.AreEqual(1, Out(f, b, Ware.Plank));
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void RecipeWork_RefusesACrop()
        {
            var f = World();
            var a = f.Person(0);
            var b = Field(f, a);
            GiveBin(f, Workstations.InputBin(b), Ware.WheatSeed, 1);
            var fieldDef = f.U.Book.Building(TestField);
            Assert.IsTrue(fieldDef.Recipes[0].Crop);
            var call = new EffectCall { Actor = a.Id, Effect = new EffectDef(EffectKind.RecipeWork, (short)CropRecipe), Target = T(TargetKind.Building, b.Id) };
            Assert.AreEqual(MotorStatus.NoInteraction, EffectRegistry.Validate(f.S, in call), "a crop is planted, never worked at a bench");
            Assert.AreEqual(1, In(f, b, Ware.WheatSeed));
        }
    }
}
