using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using TargetKind = God.Sim.Unified.TargetKind;
using UBuilding = God.Sim.Unified.Building;

namespace God.Runner.Tests
{
    /// <summary>S2 physics (commit 21f9bd9): settlement area, input-selected recipes, TAKE from buildings, upgrade sites, InteractionCompleted detail. Scripted fixture mechanics.</summary>
    [Parallelizable(ParallelScope.None)]
    public class S2PhysicsTests
    {
        const ushort Carpenter = 2055, Hearth = 2054, Shelter = 2005;
        static TargetRef B(UBuilding b) => T(TargetKind.Building, b.Id);

        static int Interior0(PrimitiveFixture f) { for (int x = 0; x < f.Grid.Count; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) return x; Assert.Fail("interior node"); return -1; }

        // ------------------------------------------------------------ 1. Settlement.Inside

        [Test]
        public void Settlement_NoBuildings_False()
        {
            var f = Make(61, 2);
            Assert.IsFalse(Settlement.Inside(f.S, Interior0(f)));
        }

        [Test]
        public void Settlement_OneBuilding_False()
        {
            var f = Make(61, 2);
            int v = Interior0(f);
            Build(f, Carpenter, v);
            Assert.IsFalse(Settlement.Inside(f.S, v));
            Assert.IsFalse(Settlement.Inside(f.S, At(f, v, 2)));
        }

        [Test]
        public void Settlement_TwoBuildingsWithinRadius_True()
        {
            var f = Make(61, 2);
            int v = Interior0(f);
            int r = f.S.Tuning.Unification.UN5.SettlementRadius;
            Assert.AreEqual(6, r, "S2 lead default (O4)");
            Build(f, Carpenter, v);
            Build(f, Hearth, At(f, v, r - 1));
            Assert.IsTrue(Settlement.Inside(f.S, v));
            Assert.IsTrue(Settlement.Inside(f.S, At(f, v, 2)));
        }

        [Test]
        public void Settlement_TwoBuildingsFarther_False()
        {
            var f = Make(61, 2);
            int v = Interior0(f);
            Build(f, Carpenter, v);
            int r = f.S.Tuning.Unification.UN5.SettlementRadius;
            Build(f, Hearth, At(f, v, r + 1));
            Assert.IsFalse(Settlement.Inside(f.S, v), "the second building is beyond the settlement radius");
        }

        [Test]
        public void Settlement_GatesInSettlementDesigns()
        {
            var f = Make(61, 2);
            int v = Interior0(f);
            int node = At(f, v, 2);
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Carpenter, node), "no settlement yet");
            Build(f, Carpenter, v);
            Assert.AreEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Carpenter, node), "one building is no settlement");
            int other = -1;
            for (int x = 0; x < f.Grid.Count && other < 0; x++)
                if (f.Grid.IsLand(x) && f.Grid.Distance(x, v) == 3 && f.Grid.Distance(x, node) >= 2 && Motor.Passable(f.S, x)) other = x;
            Assert.GreaterOrEqual(other, 0);
            Build(f, Hearth, other);
            Assert.IsTrue(Settlement.Inside(f.S, node));
            Assert.AreNotEqual(MotorStatus.BadSite, Sites.SiteStatus(f.S, Carpenter, node), "inside the settlement");
        }

        // ------------------------------------------------------------ 2. input-selected recipes

        static PrimitiveFixture CarpenterWorld(out UBuilding carp, out Npc a, out Npc b)
        {
            var f = Make(61, 2, 30);
            int v = Interior0(f);
            carp = Build(f, Carpenter, v);
            a = f.Person(0); b = f.Person(1);
            SendAway(f, v, a, b);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.Place(b, f.Grid.Neighbour(v, 3));
            return f;
        }

        static void Lay(PrimitiveFixture f, Npc a, UBuilding carp, Ware w, int n)
            => Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(carp), Give(f, a, w, n), 1), "lay " + w);

        [Test]
        public void ByInputs_TwoLogs_Stool()
        {
            var f = CarpenterWorld(out var carp, out var a, out _);
            Lay(f, a, carp, Ware.Log, 2);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(carp), 0, 3, 0, check: true));
            Assert.AreEqual(1, BinCount(f, carp.WorkOut, Ware.Stool));
            Assert.AreEqual(0, BinCount(f, carp.WorkIn));
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void ByInputs_LogAndStone_StoneHammer()
        {
            var f = CarpenterWorld(out var carp, out var a, out _);
            Lay(f, a, carp, Ware.Log, 1); Lay(f, a, carp, Ware.Stone, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(carp), 0, 3, 0));
            Assert.AreEqual(1, BinCount(f, carp.WorkOut, Ware.StoneHammer));
            Assert.AreEqual(0, BinCount(f, carp.WorkIn));
        }

        /// <summary>P2-1 (D25.16, R116): the stone axe and the stone pick are back on the workbook's 1 log + 1 stone, the stone hammer's
        /// inputs: with no design the bench still makes the hammer (first in catalogue order, the test above); the design id selects the
        /// axe (1069) or the pick (1070). Replaces ByInputs_LogAndTwoStone_Axe (the axe's extra stone had no recorded reason).</summary>
        [Test]
        public void ByInputs_LogAndStone_Hammer_ByIdAxe()
        {
            foreach (var (design, ware) in new[] { ((ushort)1069, Ware.Axe), ((ushort)1070, Ware.StonePick) })
            {
                var f = CarpenterWorld(out var carp, out var a, out _);
                Lay(f, a, carp, Ware.Log, 1); Lay(f, a, carp, Ware.Stone, 1);
                Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(carp), 0, 3, design), "design " + design);
                Assert.AreEqual(1, BinCount(f, carp.WorkOut, ware), ware + " by its recipe id");
                Assert.AreEqual(0, BinCount(f, carp.WorkOut, Ware.StoneHammer), "not the hammer");
                Assert.AreEqual(0, BinCount(f, carp.WorkIn));
            }
        }

        [Test]
        public void ByInputs_Mismatch_Refused()
        {
            var f = CarpenterWorld(out var carp, out var a, out _);
            Lay(f, a, carp, Ware.Log, 1); Lay(f, a, carp, Ware.Hay, 1);
            Assert.AreEqual(MotorStatus.NoInteraction, f.Submit(f.C(Prim.Use, a, B(carp), 0, 3)));
            Assert.AreEqual(0, BinCount(f, carp.WorkOut));
            Assert.AreEqual(2, BinCount(f, carp.WorkIn));
        }

        // ------------------------------------------------------------ 3. TAKE from a building

        [Test]
        public void Take_WorkInOnly_MovesToCarry()
        {
            var f = CarpenterWorld(out var carp, out var a, out _);
            GiveBin(f, carp.WorkIn, Ware.Log, 2);
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, B(carp)));
            Assert.AreEqual(2, CarryCount(a, Ware.Log));
            Assert.AreEqual(0, BinCount(f, carp.WorkIn));
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Take_WorkOutBeforeWorkIn()
        {
            var f = CarpenterWorld(out var carp, out var a, out _);
            GiveBin(f, carp.WorkIn, Ware.Log, 2);
            GiveBin(f, carp.WorkOut, Ware.Stool, 1);
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, B(carp)));
            Assert.AreEqual(1, CarryCount(a, Ware.Stool)); Assert.AreEqual(0, CarryCount(a, Ware.Log));
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, B(carp)));
            Assert.AreEqual(2, CarryCount(a, Ware.Log));
        }

        [Test]
        public void Take_StoreQuantityAboveLot_TakesWholeLot_BelowTakesPart()
        {
            var f = Make(61, 2, 30);
            int v = Interior0(f);
            var sh = Build(f, Shelter, v);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            Assert.Greater(sh.Storage, 0);
            GiveBin(f, sh.Storage, Ware.Log, 3);
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, B(sh), quantity: 2));
            Assert.AreEqual(2, CarryCount(a, Ware.Log)); Assert.AreEqual(1, BinCount(f, sh.Storage, Ware.Log));
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, B(sh), quantity: 10));
            Assert.AreEqual(3, CarryCount(a, Ware.Log)); Assert.AreEqual(0, BinCount(f, sh.Storage, Ware.Log));
        }

        // ------------------------------------------------------------ 4. upgrade

        static PrimitiveFixture ShelterWorld(out UBuilding sh, out Npc a)
        {
            var f = Make(61, 2, 30);
            int v = Interior0(f);
            sh = Build(f, Shelter, v);
            a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            Knowledge.Learn(f.Rec(a).Brain, KnowledgeKind.Design, CatId.Row(Shelter));
            return f;
        }

        [Test]
        public void Upgrade_OpensSite_SecondIsOccupied()
        {
            var f = ShelterWorld(out var sh, out var a);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(sh), 0, 2));
            var x = f.U.Sites.Single();
            Assert.AreEqual(sh.Id, x.UpgradeOf); Assert.AreEqual(2, x.Level); Assert.AreEqual(sh.Node, x.Node);
            Assert.AreEqual(MotorStatus.Occupied, f.Submit(f.C(Prim.Use, a, B(sh), 0, 2)));
            Assert.AreEqual(1, f.U.Sites.Count);
        }

        [Test]
        public void Upgrade_Completes_RaisesLevel_NoNewBuilding()
        {
            var f = ShelterWorld(out var sh, out var a);
            Assert.AreEqual(1, sh.Level);
            Assert.AreEqual(10, Buildings.Capacity(f.S, sh));
            Assert.AreEqual(1, Fixtures.Slots(f.S, sh)); // S2b / R95 (c): L1 shelters have 1 fixture slot
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(sh), 0, 2));
            var site = T(TargetKind.Site, f.U.Sites.Single().Id);
            for (int i = 0; i < 4; i++) Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, Give(f, a, Ware.Log, 1)), "log " + i);
            for (int i = 0; i < 6; i++) Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, Give(f, a, Ware.Plank, 1)), "plank " + i);
            int units = 0;
            while (f.U.Sites.Count > 0 && units < 20) { Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site)); units++; }
            Assert.AreEqual(10, units);
            Assert.AreEqual(1, f.U.Buildings.Count, "the same building");
            Assert.AreEqual(2, sh.Level);
            Assert.AreEqual(30, Buildings.Capacity(f.S, sh));
            Assert.AreEqual(2, Fixtures.Slots(f.S, sh));
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Upgrade_AtLevel2_UseLevel2_BadSite()
        {
            var f = ShelterWorld(out var sh, out var a);
            Buildings.SetLevel(f.S, sh, 2);
            Assert.AreEqual(MotorStatus.BadSite, f.Submit(f.C(Prim.Use, a, B(sh), 0, 2)));
            Assert.AreEqual(0, f.U.Sites.Count);
        }

        // ------------------------------------------------------------ 5. InteractionCompleted

        [Test]
        public void InteractionCompleted_CarriesEffectAndTool()
        {
            var f = ShelterWorld(out var sh, out var a);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, B(sh), 0, 2));
            var site = T(TargetKind.Site, f.U.Sites.Single().Id);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site));
            var e = f.Of<InteractionCompleted>().Last();
            Assert.AreEqual(EffectKind.Labour, e.Effect); Assert.AreEqual(Ware.None, e.Tool);
            int hammer = Give(f, a, Ware.StoneHammer, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, site, hammer, 1));
            e = f.Of<InteractionCompleted>().Last();
            Assert.AreEqual(EffectKind.Labour, e.Effect); Assert.AreEqual(Ware.StoneHammer, e.Tool);
        }
    }
}
