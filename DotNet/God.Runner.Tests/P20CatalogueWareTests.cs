using System;
using System.Collections.Generic;
using System.Linq;
using God.Catalogue;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// P2-0 (P20_WIDEN_DESIGN_V2 section 6): the catalogue tool reads the ware width and the era blocks from Wares.cs, allocates new ids
    /// as the lowest free id of an era block, and audits the ware ids of the active objects.
    /// </summary>
    [TestFixture]
    public class P20CatalogueWareTests
    {
        static Paths P => Paths.Find(TestContext.CurrentContext.TestDirectory);

        [Test]
        public void WareTable_ReadsWidthAndEraBlocks()
        {
            var w = P.Wares();
            Assert.AreEqual(God.Sim.Wares.PersonalCount, w.PersonalCount);
            Assert.AreEqual(God.Sim.Wares.UnifiedFirst, w.UnifiedFirst); Assert.AreEqual(God.Sim.Wares.UnifiedLast, w.UnifiedLast);
            Assert.AreEqual(God.Sim.Wares.IdBits, w.Const("IdBits"));
            Assert.AreEqual((God.Sim.Wares.PrehistoricFirst, God.Sim.Wares.PrehistoricLast), w.EraBlock("Prehistoric"));
            Assert.AreEqual((God.Sim.Wares.HistoricalFirst, God.Sim.Wares.HistoricalLast), w.EraBlock("historical"));
            Assert.AreEqual((God.Sim.Wares.ModernFirst, God.Sim.Wares.ModernLast), w.EraBlock("Modern"));
            Assert.AreEqual((God.Sim.Wares.FuturisticFirst, God.Sim.Wares.FuturisticLast), w.EraBlock("Futuristic"));
            Assert.Throws<InvalidOperationException>(() => w.EraBlock("Reserved"), "the reserved block is never an era");
            Assert.AreEqual("Prehistoric", w.EraOf(142)); Assert.AreEqual("Historical", w.EraOf(256)); Assert.IsNull(w.EraOf(32)); Assert.IsNull(w.EraOf(1000));
            // the enum as the tool reads it equals the compiled enum
            var compiled = Enum.GetValues(typeof(God.Sim.Ware)).Cast<God.Sim.Ware>().ToDictionary(x => x.ToString(), x => (int)x);
            CollectionAssert.AreEquivalent(compiled, w.Ids);
        }

        [Test]
        public void WareAllocator_LowestFreeInEraBlock()
        {
            var w = P.Wares(); var doc = P.Load();
            var requested = new HashSet<int>(doc.WareRequests.Select(r => r.ProposedId));
            Assert.AreEqual(143, w.Ids["Coal"], "P2-1 / QW-A: coal took the first free prehistoric id (R120)");
            Assert.AreEqual(144, w.Ids["BreadPaddle"], "P2-4: the bread paddle took the next free prehistoric id (R120)");
            Assert.AreEqual(147, w.Ids["IronOre"], "QW-B: gold 145, gold ore 146, iron ore 147");
            Assert.AreEqual(163, w.Ids["Arrow"], "D30 WP1: the supplement arrow (OBJ-139) took the next free prehistoric id");
            Assert.AreEqual(165, w.NextFree("Prehistoric", requested), "the R88 ids of staged rows stay taken; 143 coal, 144 the bread paddle, 145-147 gold, gold ore, iron ore, 148-149 fired pottery and brick (P2-2), 150-152 strong beer, snack, meal (P2-3), 153-158 bronze axe, copper ore, copper, tin ore, tin, bronze (D27 batch A), 159-162 cattle, water feature, potted plant, bathing pool (D27 batch B), 163 the arrow (D30 WP1), 164 the fire warning station (D30 WP2), so 165 is the first free");
            Assert.AreEqual(God.Sim.Wares.HistoricalFirst, w.Ids["FellingAxe"], "QW-C: the first historical good (R125: new goods get new ids)");
            Assert.AreEqual(God.Sim.Wares.HistoricalFirst + 24, w.NextFree("Historical"), "17 QW-B/C goods took 256-272, the scythe and shovel 273-274 (P2-3), five iron and steel axes 275-279 (D27 batch A)");
            Assert.AreEqual(God.Sim.Wares.ModernFirst, w.NextFree("Modern"));
            Assert.AreEqual(God.Sim.Wares.FuturisticFirst, w.NextFree("Futuristic"));
            var taken = new HashSet<int>(Enumerable.Range(God.Sim.Wares.FuturisticFirst, God.Sim.Wares.FuturisticLast - God.Sim.Wares.FuturisticFirst + 1));
            Assert.Throws<InvalidOperationException>(() => w.NextFree("Futuristic", taken), "a full block throws");
        }

        [Test]
        public void WareIds_CommittedCataloguePasses_SeededViolationsFail()
        {
            var w = P.Wares();
            Assert.IsEmpty(Audits.WareIds(P.Load(), w), "the committed catalogue");
            var doc = P.Load();
            var act = Rows.ActiveObjects(doc).ToList();
            Assert.Greater(act.Count, 2);
            act[1].Def.Ware = act[0].Def.Ware;
            Assert.IsTrue(Audits.WareIds(doc, w).Any(x => x.Contains("is also the ware of")), "two active objects with one ware");
            doc = P.Load();
            w.Ids["SeededReserved"] = God.Sim.Wares.ReservedFirst;
            Rows.ActiveObjects(doc).First().Def.Ware = "SeededReserved";
            Assert.IsTrue(Audits.WareIds(doc, w).Any(x => x.Contains("reserved block")), "a ware in the reserved block");
            w = P.Wares(); doc = P.Load();
            w.Ids["SeededIndustry"] = 50;
            Rows.ActiveObjects(doc).First().Def.Ware = "SeededIndustry";
            Assert.IsTrue(Audits.WareIds(doc, w).Any(x => x.Contains("window")), "a ware in 33-71");
        }
    }
}
