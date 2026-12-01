using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Learning;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using Cat = God.Sim.Unified.Catalogue;
using TargetKind = God.Sim.Unified.TargetKind;
using BuildingDef = God.Sim.Unified.BuildingDef;
using Capabilities = God.Sim.Unified.Capabilities;

namespace God.Runner.Tests
{
    /// <summary>
    /// Phase 2 (D21.2): the data-driven mechanical test of the whole active catalogue. One case per generated row, so every row
    /// activated later is covered without new test code: every active recipe (inputs laid out, RecipeWork with design = the recipe
    /// id, outputs out and inputs spent), every self-use row (eat, treat, relief, play, wear, relieve outdoors, strike), every
    /// fixture row (installed in a communal hall, then used) and every tool multiplier (the row's duration with and without the
    /// tool). Scripted fixture mechanics with all twelve needs active (mask FFF); no brain is involved.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class CatalogueMechanicsTests
    {
        const ushort Hall = 2001;

        /// <summary>First effect kinds whose mechanics are proved by their own suites (collection, herding, forage, drinking), not here.</summary>
        static readonly EffectKind[] CoveredElsewhere = { EffectKind.CollectRaw, EffectKind.Herd, EffectKind.Forage, EffectKind.DrinkWash };

        static PrimitiveFixture World()
        {
            var f = PrimitiveFixture.Create(61, 2, t =>
            {
                t.Unification.Needs.ActiveMask = 0xFFF;
                t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40;
            });
            Rest(f);
            return f;
        }

        static int Interior0(PrimitiveFixture f) { for (int x = 0; x < f.Grid.Count; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) return x; Assert.Fail("interior node"); return -1; }

        static int Level(PrimitiveFixture f, Npc n, NeedChannel ch)
        {
            switch (ch)
            {
                case NeedChannel.Hunger: return n.Drives[Drive.Hunger] / 1000;
                case NeedChannel.Energy: return n.Drives[Drive.Fatigue] / 1000;
                case NeedChannel.Warmth: return n.Drives[Drive.Cold] / 1000;
                case NeedChannel.Safety: return n.Drives[Drive.Fear] / 1000;
                case NeedChannel.Pain: return n.Drives[Drive.Pain] / 1000;
                default: return f.Rec(n).NeedOf(ch);
            }
        }

        static void Press(PrimitiveFixture f, Npc n, NeedChannel ch)
        {
            if (ch == NeedChannel.Pain) { n.Injury = 300000; n.Drives[Drive.Pain] = 300000; return; }
            Needs.Apply(f.S, n, ch, 800);
        }

        static int Relieved(PrimitiveFixture f, Npc n, NeedChannel ch, int from) => f.Events.Skip(from).OfType<NeedRelieved>().Where(e => e.Actor == n.Id && e.Channel == ch).Sum(e => e.Amount);

        static byte SlotOf(BuildingDef b, EffectKind k) => b.Interactions.First(r => r.Effects.Count > 0 && r.Effects[0].Kind == k && (k != EffectKind.Install || r.Effects[0].A == 0)).Slot;

        // ---------------------------------------------------------------- case sources

        public static IEnumerable<TestCaseData> RecipeCases() =>
            Cat.Buildings.SelectMany(b => b.Recipes.Select(r => new TestCaseData(b.CatId, r.Id).SetName("Recipe_" + CatId.Code(b.CatId) + "_" + r.Id)));

        public static IEnumerable<TestCaseData> RowCases()
        {
            foreach (var o in Cat.Objects)
                for (int i = 0; i < o.Interactions.Count; i++)
                {
                    var row = o.Interactions[i];
                    if (row.Effects.Count == 0 || CoveredElsewhere.Contains(row.Effects[0].Kind)) continue;
                    yield return new TestCaseData(o.CatId, i).SetName("Row_" + CatId.Code(o.CatId) + "_" + i + "_" + row.Effects[0].Kind + "_" + row.TargetKind);
                }
        }

        public static IEnumerable<TestCaseData> ToolCases() =>
            Cat.Objects.SelectMany(o => o.ToolMultiplier.Select(m => new TestCaseData(o.CatId, m.Effect).SetName("Tool_" + CatId.Code(o.CatId) + "_" + m.Effect)));

        // ---------------------------------------------------------------- recipes

        [TestCaseSource(nameof(RecipeCases))]
        public void Recipe_InputsIn_OutputsOut(ushort station, ushort recipe)
        {
            var def = Cat.Building(station);
            var r = def.Recipes.First(x => x.Id == recipe);
            var f = World();
            int v = Interior0(f);
            var b = Build(f, station, v);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            int inBin = Workstations.InputBin(b), outBin = Workstations.OutputBin(b);
            foreach (var q in r.Inputs) GiveBin(f, inBin, q.Ware, q.Count);
            var wares = r.Inputs.Select(q => q.Ware).Concat(r.Outputs.Select(q => q.Ware)).Distinct().ToList();
            int Total(Ware w) => BinCount(f, inBin, w) + (outBin != inBin ? BinCount(f, outBin, w) : 0);
            var before = wares.ToDictionary(w => w, Total);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, b.Id), 0, SlotOf(def, EffectKind.RecipeWork), recipe), "work " + recipe + " at " + CatId.Code(station));
            Assert.AreEqual(1, f.Of<RecipeCompleted>().Count(e => e.Recipe == recipe && e.Building == b.Id), "the named recipe ran");
            foreach (var w in wares)
            {
                int spent = r.Inputs.Where(q => q.Ware == w).Sum(q => q.Count);
                int made = r.Outputs.Where(q => q.Ware == w).Sum(q => Workstations.OutCount(f.S, q));
                Assert.AreEqual(before[w] - spent + made, Total(w), w + ": inputs spent, outputs made");
            }
            foreach (var q in r.Outputs) Assert.GreaterOrEqual(BinCount(f, outBin, q.Ware), Workstations.OutCount(f.S, q), q.Ware + " lies in the output bin");
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- object rows

        [TestCaseSource(nameof(RowCases))]
        public void Row_UseHasItsEffect(ushort cat, int index)
        {
            var o = Cat.Object(cat);
            var row = o.Interactions[index];
            var k = row.Effects[0].Kind;
            var f = World();
            int v = Interior0(f);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, v, a, b);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.Place(b, f.Grid.Neighbour(v, 1));
            f.U.Index.MarkDirty();
            if (row.TargetKind == TargetKind.Fixture) { Fixture(f, v, a, o, row); Assert.IsEmpty(Bad(f)); return; }

            int lot = row.Source == SourceReq.Ware ? Give(f, a, (Ware)row.SourceArg, 2) : 0;
            Ware w = lot != 0 ? (Ware)row.SourceArg : Ware.None;
            var who = row.TargetKind == TargetKind.Npc ? b : a;
            var target = row.TargetKind == TargetKind.Npc ? T(TargetKind.Npc, b.Id) : T(TargetKind.Self, 0);
            int from = f.Events.Count;
            switch (k)
            {
                case EffectKind.Eat: case EffectKind.Treat: case EffectKind.NeedRelief: case EffectKind.Relieve: case EffectKind.Play:
                {
                    var chs = row.Effects.Where(e => e.Kind != EffectKind.Play).Select(e => (NeedChannel)e.A).ToList();
                    if (k == EffectKind.Play) chs.Add(NeedChannel.Fun);
                    foreach (var ch in chs) Press(f, who, ch);
                    var lv = chs.ToDictionary(ch => ch, ch => Level(f, who, ch));
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, target, lot, row.Slot), "use " + CatId.Code(cat) + " row " + index);
                    foreach (var ch in chs)
                    {
                        Assert.Greater(Relieved(f, who, ch, from), 0, ch + " relieved");
                        Assert.Less(Level(f, who, ch), lv[ch], ch + " fell");
                    }
                    bool consumed = k == EffectKind.Eat || k == EffectKind.Treat;
                    if (lot != 0) Assert.AreEqual(consumed ? 1 : 2, CarryCount(a, w), consumed ? "one unit used up" : "a durable good is kept");
                    break;
                }
                case EffectKind.Equip:
                {
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, target, lot, row.Slot), "wear");
                    var e = row.Effects[0];
                    Assert.AreEqual(System.Math.Min(1000, (int)e.B), EquipHandler.WornPermille(f.S, a, (NeedChannel)e.A), "the row's B slows its channel");
                    Assert.AreEqual(o.Defence, EquipHandler.WornDefence(f.S, a), "the object's defence");
                    break;
                }
                case EffectKind.Strike:
                {
                    int h0 = b.Health, i0 = b.Injury;
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, target, lot, row.Slot), "strike");
                    Assert.IsTrue(b.Health < h0 || b.Injury > i0, "the blow lands");
                    break;
                }
                default:
                    Assert.Fail("Phase 2: no mechanical check for first effect " + k + " of " + CatId.Code(cat) + " row " + index + ": add one");
                    break;
            }
            Assert.IsEmpty(Bad(f));
        }

        /// <summary>A fixture row: the furnishing (the row's target object) installed in a communal hall, then used.</summary>
        static void Fixture(PrimitiveFixture f, int v, Npc a, ObjectDef o, InteractionDef row)
        {
            var hall = Build(f, Hall, v);
            var hdef = Cat.Building(Hall);
            var furn = Cat.Object(row.TargetCat);
            int fl = Give(f, a, furn.Ware, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, hall.Id), fl, SlotOf(hdef, EffectKind.Install)), "install " + CatId.Code(furn.CatId) + " in the hall");
            Assert.AreEqual(0, CarryCount(a, furn.Ware), "installed");
            var fx = T(TargetKind.Fixture, fl);
            var k = row.Effects[0].Kind;
            var chs = row.Effects.Where(e => e.Kind == EffectKind.NeedRelief || e.Kind == EffectKind.Relieve).Select(e => (NeedChannel)e.A).ToList();
            foreach (var ch in chs) Press(f, a, ch);
            var lv = chs.ToDictionary(ch => ch, ch => Level(f, a, ch));
            int from = f.Events.Count;
            switch (k)
            {
                case EffectKind.Install: // uninstall (A 1)
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, row.Slot), "uninstall");
                    Assert.AreEqual(1, CarryCount(a, furn.Ware), "back in the carry");
                    return;
                case EffectKind.Occupy:
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, row.Slot), "occupy");
                    Assert.IsNotNull(Occupancy.Of(f.U, a.Id), "lying or sitting on it");
                    f.Step(row.Ticks * 2 + 1);
                    break;
                case EffectKind.NeedRelief: case EffectKind.Relieve:
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, row.Slot), "use the installed " + CatId.Code(furn.CatId));
                    break;
                case EffectKind.Deposit:
                {
                    Ware w = row.Source == SourceReq.Ware ? (Ware)row.SourceArg : Ware.Log;
                    int lot = Give(f, a, w, 1);
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, lot, row.Slot), "deposit " + w + " into the installed " + CatId.Code(furn.CatId));
                    Assert.AreEqual(0, CarryCount(a, w), "deposited");
                    break;
                }
                default:
                    Assert.Fail("Phase 2: no mechanical check for fixture effect " + k + " of " + CatId.Code(o.CatId) + ": add one");
                    break;
            }
            foreach (var ch in chs)
            {
                Assert.Greater(Relieved(f, a, ch, from), 0, ch + " relieved by the installed " + CatId.Code(furn.CatId));
                Assert.Less(Level(f, a, ch), lv[ch], ch + " fell");
            }
        }

        // ---------------------------------------------------------------- tools

        [TestCaseSource(nameof(ToolCases))]
        public void Tool_ShortensItsRows(ushort cat, EffectKind effect)
        {
            var o = Cat.Object(cat);
            var m = o.ToolMultiplier.First(x => x.Effect == effect);
            var rows = Cat.Objects.SelectMany(x => x.Interactions).Concat(Cat.Buildings.SelectMany(x => x.Interactions))
                .Where(r => r.Source == SourceReq.Tool && r.SourceArg == cat && r.Effects.Count > 0 && r.Effects[0].Kind == effect).ToList();
            Assert.IsNotEmpty(rows, CatId.Code(cat) + ": a tool row uses its " + effect + " multiplier");
            var book = InteractionBook.Default;
            foreach (var r in rows)
            {
                Assert.Greater(r.Ticks, 1, "a timed row");
                int bare = Resolver.Duration(book, r, Ware.None, 0), with = Resolver.Duration(book, r, o.Ware, 1);
                Assert.AreEqual(r.Ticks, bare);
                Assert.AreEqual(System.Math.Max(1, r.Ticks * m.Permille / 1000), with, "ticks x permille");
                Assert.Less(with, bare, "the tool shortens the work");
            }
        }

        // ---------------------------------------------------------------- coverage

        [Test]
        public void Coverage_EveryActiveRowHasAMechanicalCase()
        {
            int recipes = RecipeCases().Count(), rows = RowCases().Count(), tools = ToolCases().Count();
            TestContext.WriteLine("mechanical cases: " + recipes + " recipes, " + rows + " object rows, " + tools + " tool multipliers");
            Assert.AreEqual(Cat.Recipes.Count, recipes, "every recipe");
            int elsewhere = Cat.Objects.Sum(o => o.Interactions.Count(r => r.Effects.Count > 0 && CoveredElsewhere.Contains(r.Effects[0].Kind)));
            Assert.AreEqual(Cat.Objects.Sum(o => o.Interactions.Count), rows + elsewhere, "every object row is a case or a collection/forage/drink row");
            // every workstation offers a work row and at least one recipe
            foreach (var b in Cat.Buildings.Where(x => (x.Capabilities & Capabilities.Workstation) != 0))
            {
                Assert.IsNotEmpty(b.Recipes, CatId.Code(b.CatId) + " recipes");
                Assert.IsTrue(b.Interactions.Any(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.RecipeWork), CatId.Code(b.CatId) + " work row");
            }
            // every level material has a contribute row
            foreach (var b in Cat.Buildings)
                foreach (var l in b.Levels)
                    foreach (var q in l.Materials)
                        Assert.IsTrue(b.Interactions.Any(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Contribute && r.Effects[0].A == (short)q.Ware), CatId.Code(b.CatId) + " contribute " + q.Ware);
        }
    }
}
