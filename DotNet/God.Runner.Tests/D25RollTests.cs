using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Unified;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>D25.8 production accounting (<see cref="AllowanceRules"/>): hex weight = Σ completed HQs on its corners (settlement 1,
    /// city 2, site 0), factor max(1, weight) (neutral unclaimed baseline), grant, Pending cap and materialisation rate scaled by the same
    /// factor, extractors and stock not involved, HqMode 0 unchanged.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D25RollTests
    {
        static PrimitiveFixture Fx(int hqMode = 1, ulong seed = 31) =>
            PrimitiveFixture.Create(seed, 2, t => { t.Unification.D20.HqMode = hqMode; });

        /// <summary>A supplied land hex numbered 6 or 8 with no completed HQ on any corner, and a corner of it whose three hexes all have
        /// weight 0 (so an HQ put there touches nothing else that is claimed).</summary>
        static (HexSupply sup, int corner) FreeHex(PrimitiveFixture f)
        {
            var s = f.S; var topo = s.Board.Topology; var w = AllowanceRules.Weights(s);
            foreach (var sup in f.U.Supply.OrderBy(x => x.Hex))
            {
                int n = s.Board.HexNumber[sup.Hex];
                if (n != 6 && n != 8 || w[sup.Hex] != 0 || sup.NodeCount == 0) continue;
                foreach (int c in topo.HexCorners(sup.Hex))
                    if (topo.VertexHexes(c).All(h => w[h] == 0) && !s.Territory.HqNearCorner(c)) return (sup, c);
            }
            Assert.Fail("no free 6/8 hex");
            return (null, -1);
        }

        static Hq AddHq(PrimitiveFixture f, int faction, int corner, bool city = false, bool site = false)
        {
            var h = TerritoryRules.AddHqNoFlag(f.S, (Faction)faction, corner, null, site);
            h.Citadel = city;
            return h;
        }

        // 1, 3, 4, 9
        [Test]
        public void D25_Weights_UnclaimedNeutral_SettlementOne_CityTwo_SitesZero_OrderFree()
        {
            var f = Fx();
            var (sup, c) = FreeHex(f);
            int hex = sup.Hex; var topo = f.S.Board.Topology; var t = f.S.Tuning.Unification.UN1;
            Assert.AreEqual(0, AllowanceRules.Weight(f.S, hex));
            Assert.AreEqual(1, AllowanceRules.Factor(0), "unclaimed: neutral baseline");
            Assert.AreEqual(6, t.AllowancePerRoll * AllowanceRules.Factor(0)); Assert.AreEqual(2, t.SheepAllowancePerRoll * AllowanceRules.Factor(0));
            var site = AddHq(f, 0, c, site: true);
            Assert.AreEqual(0, AllowanceRules.Weight(f.S, hex), "an HQ site counts 0");
            site.Site = false;
            Assert.AreEqual(1, AllowanceRules.Weight(f.S, hex), "a settlement weighs 1");
            Assert.AreEqual(1, AllowanceRules.FactorOf(AllowanceRules.FactorsOrNull(f.S), hex), "founding never lowers production (6 as unclaimed)");
            // a second settlement on another corner of the same hex
            int c2 = topo.HexCorners(hex).First(x => x != c && !topo.CornerNeighbours(c).Contains(x));
            var h2 = AddHq(f, 1, c2);
            Assert.AreEqual(2, AllowanceRules.Weight(f.S, hex), "two settlements add");
            Assert.AreEqual(12, t.AllowancePerRoll * AllowanceRules.Factor(2)); Assert.AreEqual(4, t.SheepAllowancePerRoll * AllowanceRules.Factor(2));
            h2.Citadel = true;
            Assert.AreEqual(3, AllowanceRules.Weight(f.S, hex), "city 2 + settlement 1");
            Assert.AreEqual(18, t.AllowancePerRoll * AllowanceRules.Factor(3)); Assert.AreEqual(6, t.SheepAllowancePerRoll * AllowanceRules.Factor(3));
            site.Site = true;
            Assert.AreEqual(2, AllowanceRules.Weight(f.S, hex), "a city alone weighs 2");
            site.Site = false;
            // list order makes no difference
            var before = AllowanceRules.Weights(f.S);
            f.S.Territory.Hqs.Reverse();
            CollectionAssert.AreEqual(before, AllowanceRules.Weights(f.S));
            f.S.Territory.Hqs.Reverse();
            // HqMode 0: no factor table (every factor 1)
            var f0 = Fx(0);
            Assert.IsNull(AllowanceRules.FactorsOrNull(f0.S));
            Assert.AreEqual(1, AllowanceRules.FactorOf(null, hex));
        }

        static void Run(PrimitiveFixture f, int days, HexSupply drain)
        {
            int ticks = days * SimCalendar.Of(f.S).TicksPerDay;
            for (int i = 0; i < ticks; i++)
            {
                f.Step();
                if (drain != null) for (int k = 0; k < drain.NodeCount; k++) { var n = World.RawNodeById(f.U, drain.NodeFirst + k); if (n != null && n.Stock > 0) World.TakeRaw(f.S, n.Id, n.Stock); }
            }
        }

        // 2, 6
        [Test]
        public void D25_Settlement_KeepsTheGrant_City_DoublesIssuedAndMaterialised_Exactly()
        {
            const int days = 6;
            var fNone = Fx(); var fSet = Fx(); var fCity = Fx();
            var (s0, c) = FreeHex(fNone); int hex = s0.Hex;
            AddHq(fSet, 0, c); AddHq(fCity, 0, c, city: true);
            HexSupply Sup(PrimitiveFixture f) => f.U.Supply.Single(x => x.Hex == hex);
            // the same start: nothing pending, the books at zero (the start state is the same in all three fixtures)
            foreach (var x in new[] { Sup(fNone), Sup(fSet), Sup(fCity) }) { x.Pending = 0; x.Wasted = 0; x.IssuedEver = 0; x.MaterialisedEver = 0; x.CollectedEver = 0; }
            Run(fNone, days, Sup(fNone)); Run(fSet, days, Sup(fSet)); Run(fCity, days, Sup(fCity));
            var a = Sup(fNone); var b = Sup(fSet); var k2 = Sup(fCity);
            Assert.Greater(a.IssuedEver, 0, "the hex's number came up");
            Assert.AreEqual(a.IssuedEver, b.IssuedEver, "a settlement leaves the grant as unclaimed");
            Assert.AreEqual(a.MaterialisedEver, b.MaterialisedEver);
            Assert.AreEqual(2 * b.IssuedEver, k2.IssuedEver, "a city doubles the grant");
            Assert.AreEqual(2 * b.MaterialisedEver, k2.MaterialisedEver, "and, with the cap and rate scaled, the materialised units exactly");
            Assert.AreEqual(2 * b.Pending, k2.Pending);
            Assert.AreEqual(2 * b.Wasted, k2.Wasted);
            Assert.AreEqual(b.MaterialisedEver, b.CollectedEver, "drained: every materialised unit was taken from stock");
            TestContext.WriteLine($"hex {hex}: issued {a.IssuedEver}/{b.IssuedEver}/{k2.IssuedEver}, materialised {a.MaterialisedEver}/{b.MaterialisedEver}/{k2.MaterialisedEver} in {days} days");
        }

        // 5
        [Test]
        public void D25_Cap_ScalesWithTheFactor_K1AsToday()
        {
            foreach (bool city in new[] { false, true })
            {
                var f = Fx();
                var (sup, c) = FreeHex(f);
                AddHq(f, 0, c, city: city);
                int k = city ? 2 : 1;
                // fill every raw node so nothing materialises; then pending 25 meets the next matching roll
                for (int i = 0; i < sup.NodeCount; i++) { var n = World.RawNodeById(f.U, sup.NodeFirst + i); n.Stock = n.Cap; }
                sup.Pending = 25;
                long issued = sup.IssuedEver;
                int guard = 0;
                while (sup.IssuedEver == issued) { f.Step(); Assert.Less(++guard, 200000, "the number comes up"); }
                Assert.AreEqual(6 * k, sup.IssuedEver - issued);
                if (city) { Assert.AreEqual(25 + 12, sup.Pending, "k 2: cap 60, a 12 grant without waste"); Assert.AreEqual(0, sup.Wasted); }
                else { Assert.AreEqual(30, sup.Pending, "k 1: cap 30 as today"); Assert.AreEqual(1, sup.Wasted); }
            }
        }

        // 7, 8
        [Test]
        public void D25_ExtractorsChangeNoProduction_NoOutputFromEmptyStock()
        {
            var f = Fx();
            var (sup, c) = FreeHex(f);
            var before = AllowanceRules.Weights(f.S);
            var node = World.RawNodeById(f.U, sup.NodeFirst);
            // an extractor (any non-hall building) beside the raw node: weights are HQs only
            var g = f.Grid; int at = g.CircleNodes(node.Node, 2).First(n => n != node.Node && g.IsLand(n));
            Buildings.Create(f.S, null, CatId.Building(2), 1, at, 0, 0, null, f.S.Tick);
            CollectionAssert.AreEqual(before, AllowanceRules.Weights(f.S), "an extractor adds no weight");
            // empty stock gives nothing; a take is capped by stock
            node.Stock = 0;
            long collected = sup.CollectedEver;
            Assert.AreEqual(0, World.TakeRaw(f.S, node.Id, 3), "no output from an empty stock");
            node.Stock = 2;
            Assert.AreEqual(2, World.TakeRaw(f.S, node.Id, 5), "capped by stock");
            Assert.AreEqual(0, node.Stock);
            Assert.AreEqual(collected + 2, sup.CollectedEver);
        }
    }
}
