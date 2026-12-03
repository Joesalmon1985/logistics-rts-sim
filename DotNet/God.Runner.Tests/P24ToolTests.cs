using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using Cat = God.Sim.Unified.Catalogue;
using TargetKind = God.Sim.Unified.TargetKind;
using UBuilding = God.Sim.Unified.Building;
using BuildingDef = God.Sim.Unified.BuildingDef;

namespace God.Runner.Tests
{
    /// <summary>
    /// P2-4 (owner D25.15, D25.19; design docs/unification/catalogue/P2_TIERS_DESIGN.md 3.1-3.4): the generic tool and worn-slot
    /// mechanics, on test books (the generated catalogue plus a test tool object and rows), so they hold whatever the catalogue
    /// contains. A tool shortens a row after the recipe's labour (base -> recipe -> tool -> injury -> practice), on any effect of the
    /// row, only where its target filter admits the target or the selected recipe; a made tool wears one use per sped-up use. Two worn
    /// slots: one defensive (Equipped) and one offensive (Armed). Scripted fixture mechanics; no brain is involved.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class P24ToolTests
    {
        const ushort Carpenter = 2055, Hearth = 2054, Hammer = 1068, AxeRecipe = 1069, TestTool = 1990;
        const Ware ToolWare = Ware.Kindling; // unused by any game since stage 3: a free ware for the test tool

        static PrimitiveFixture World()
        {
            var f = PrimitiveFixture.Create(61, 2, t =>
            {
                t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40;
                t.Unification.UN5.PracticeGain = 0; // durations are compared exactly: no practice speed-up between uses
            });
            Rest(f);
            return f;
        }

        /// <summary>The generated catalogue plus a test tool with the given multipliers and uses, and its carpenter work row (slot 3, Source Tool).</summary>
        static InteractionBook BookWith(short uses, params ToolMul[] muls)
        {
            var tool = new ObjectDef(TestTool, ToolWare, false, 1, 0, 0, 0, muls, new InteractionDef[0], uses);
            var work = new InteractionDef(TargetKind.Building, Carpenter, 3, SourceReq.Tool, TestTool, 1, 0, new EffectDef(EffectKind.RecipeWork, 0, 0, 0));
            return new InteractionBook(Cat.Objects.Concat(new[] { tool }), Cat.Buildings, work);
        }

        static int Interior0(PrimitiveFixture f) { for (int x = 0; x < f.Grid.Count; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) return x; Assert.Fail("interior node"); return -1; }

        /// <summary>The ticks a work USE at the carpenter starts with (recipe by id), the person holding <paramref name="lot"/> (0: empty hand).</summary>
        static int WorkTicks(PrimitiveFixture f, Npc a, UBuilding b, int lot, ushort recipe, out MotorStatus done)
        {
            var r = Cat.Building(Carpenter).Recipes.First(x => x.Id == recipe);
            foreach (var q in r.Inputs) GiveBin(f, Workstations.InputBin(b), q.Ware, q.Count);
            var c = f.C(Prim.Use, a, T(TargetKind.Building, b.Id), lot, 3); c.Design = recipe;
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(c), "work " + recipe);
            int ticks = f.Rec(a).ActionTicksLeft;
            Run(f, a, false);
            done = f.Rec(a).LastResult;
            return ticks;
        }

        static (PrimitiveFixture f, Npc a, UBuilding b) Bench(InteractionBook book)
        {
            var f = World();
            f.UseTables(book, EffectRegistry.Table);
            int v = Interior0(f);
            var b = Build(f, Carpenter, v);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            f.U.Index.MarkDirty();
            return (f, a, b);
        }

        static int Uses(Npc a, int lot) { foreach (var l in a.Carry) if (!l.Empty && l.Id == lot) return l.Uses; return -1; }

        static int ToolLot(PrimitiveFixture f, Npc a, int uses) =>
            Goods.Produce(f.S, null, Holder.Carry(a.Id), ToolWare, 1, -1, uses, Owner.None, ProduceReason.Placed, 0, 0);

        // ---------------------------------------------------------------- tool bonus

        [Test]
        public void RecipeWork_ToolAfterRecipeLabour_TargetBuilding()
        {
            var (f, a, b) = Bench(BookWith(0, new ToolMul(EffectKind.RecipeWork, 500, Carpenter)));
            int labour = Cat.Building(Carpenter).Recipes.First(x => x.Id == AxeRecipe).LabourTicks;
            Assert.AreEqual(labour, WorkTicks(f, a, b, 0, AxeRecipe, out var st0), "empty hand: the recipe's labour ticks");
            Assert.AreEqual(MotorStatus.Accepted, st0);
            int lot = ToolLot(f, a, 0);
            Assert.AreEqual(labour * 500 / 1000, WorkTicks(f, a, b, lot, AxeRecipe, out var st1), "the tool shortens the recipe's labour (applied after it)");
            Assert.AreEqual(MotorStatus.Accepted, st1, "the work ran with the tool in hand");
            Assert.AreEqual(1, CarryCount(a, ToolWare), "a tool is never consumed by its use (no wear: 0 uses)");
            Assert.AreEqual(2, f.Of<RecipeCompleted>().Count(e => e.Recipe == AxeRecipe), "both runs made an axe");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void TargetFilter_RecipeAndBuilding()
        {
            // a multiplier on the axe recipe only: the stone hammer (same inputs, selected by id) is not shortened
            var (f, a, b) = Bench(BookWith(0, new ToolMul(EffectKind.RecipeWork, 600, AxeRecipe)));
            int lot = ToolLot(f, a, 0);
            int labour = Cat.Building(Carpenter).Recipes.First(x => x.Id == Hammer).LabourTicks;
            Assert.AreEqual(labour, WorkTicks(f, a, b, lot, Hammer, out _), "another recipe of the station: full labour");
            Assert.AreEqual(labour * 600 / 1000, WorkTicks(f, a, b, lot, AxeRecipe, out _), "the target recipe: shortened");
            // a multiplier on another building (a hearth) does not shorten carpentry
            var (g, c, d) = Bench(BookWith(0, new ToolMul(EffectKind.RecipeWork, 500, Hearth)));
            int lot2 = ToolLot(g, c, 0);
            Assert.AreEqual(labour, WorkTicks(g, c, d, lot2, AxeRecipe, out var st), "a tool aimed at the hearth: full labour at the carpenter");
            Assert.AreEqual(MotorStatus.Accepted, st, "the tool never gates: the work still runs");
            // the pure read agrees, and target 0 means any
            var book = BookWith(0, new ToolMul(EffectKind.RecipeWork, 700));
            var row = book.Row(book.RowsOf(TargetKind.Building, Carpenter, out int n) + n - 1);
            Assert.AreEqual(SourceReq.Tool, row.Source);
            Assert.AreEqual(700, Resolver.ToolPermille(book, row, ToolWare, 1, Carpenter, Hammer));
            Assert.AreEqual(1000, Resolver.ToolPermille(book, row, ToolWare, 0, Carpenter, Hammer), "an empty hand has no tool");
        }

        [Test]
        public void MultiEffectRow_BestMatchingMultiplier_EveryEffectKind()
        {
            var tool = new ObjectDef(TestTool, ToolWare, false, 1, 0, 0, 0,
                new[] { new ToolMul(EffectKind.Play, 800), new ToolMul(EffectKind.NeedRelief, 600), new ToolMul(EffectKind.CollectRaw, 300, 2999) }, new InteractionDef[0]);
            var book = new InteractionBook(new[] { tool }, new BuildingDef[0]);
            var two = new InteractionDef(TargetKind.Self, 0, 1, SourceReq.Tool, TestTool, 0, 100, new EffectDef(EffectKind.Play), new EffectDef(EffectKind.NeedRelief, 9, 100));
            Assert.AreEqual(600, Resolver.ToolPermille(book, two, ToolWare, 1, 0, 0), "the smallest multiplier among the row's effects (not only the first)");
            Assert.AreEqual(60, Resolver.ToolTicks(book, two, ToolWare, 1, 0, 0, 100));
            var collect = new InteractionDef(TargetKind.RawNode, 1024, 1, SourceReq.Tool, TestTool, 1, 60, new EffectDef(EffectKind.CollectRaw));
            Assert.AreEqual(1000, Resolver.ToolPermille(book, collect, ToolWare, 1, 1024, 0), "a targeted multiplier does not apply to another target");
            Assert.AreEqual(300, Resolver.ToolPermille(book, collect, ToolWare, 1, 2999, 0), "it applies to its target");
            Assert.AreEqual(1, Resolver.ToolTicks(book, collect, ToolWare, 1, 2999, 0, 2), "at least one tick: a tool never gates");
            // every effect kind can carry a tool multiplier: the permille applies to whatever row holds that effect
            for (int k = 1; k <= (int)EffectKind.Herd; k++)
            {
                var kt = new ObjectDef(TestTool, ToolWare, false, 1, 0, 0, 0, new[] { new ToolMul((EffectKind)k, 500) }, new InteractionDef[0]);
                var kb = new InteractionBook(new[] { kt }, new BuildingDef[0]);
                var kr = new InteractionDef(TargetKind.Self, 0, 1, SourceReq.Tool, TestTool, 0, 40, new EffectDef((EffectKind)k));
                Assert.AreEqual(20, Resolver.ToolTicks(kb, kr, ToolWare, 1, 0, 0, 40), (EffectKind)k + ": halved");
                Assert.AreEqual(40, Resolver.Duration(kb, kr, ToolWare, 0), (EffectKind)k + ": empty hand unchanged");
            }
        }

        [Test]
        public void Wear_OneUsePerSpedUpUse_WornOutIsConsumed()
        {
            var (f, a, b) = Bench(BookWith(3, new ToolMul(EffectKind.RecipeWork, 500, AxeRecipe)));
            int lot = ToolLot(f, a, 2);
            WorkTicks(f, a, b, lot, Hammer, out _);
            Assert.AreEqual(2, Uses(a, lot), "no wear where the multiplier did not apply");
            WorkTicks(f, a, b, lot, AxeRecipe, out _);
            Assert.AreEqual(1, Uses(a, lot), "one use worn");
            long before = f.S.Population.Ledger.ConsumedBy(ConsumeReason.Wear, ToolWare);
            WorkTicks(f, a, b, lot, AxeRecipe, out var st);
            Assert.AreEqual(MotorStatus.Accepted, st, "the last use still completes");
            Assert.AreEqual(0, CarryCount(a, ToolWare), "worn out: gone");
            Assert.AreEqual(before + 1, f.S.Population.Ledger.ConsumedBy(ConsumeReason.Wear, ToolWare), "booked as Wear");
            // a lot without uses (placed, endowed) never wears
            int kept = ToolLot(f, a, 0);
            WorkTicks(f, a, b, kept, AxeRecipe, out _);
            Assert.AreEqual(1, CarryCount(a, ToolWare));
            Assert.AreEqual(0, Uses(a, kept));
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void MadeTool_GetsItsObjectUses()
        {
            // the generated catalogue plus a carpenter recipe that makes the test tool
            var tool = new ObjectDef(TestTool, ToolWare, false, 1, 0, 0, 0, new[] { new ToolMul(EffectKind.RecipeWork, 500) }, new InteractionDef[0], 7);
            var carp = Cat.Building(Carpenter);
            var make = new RecipeDef(1990, Carpenter, new[] { new WareQty(Ware.Hay, 1) }, new[] { new WareQty(ToolWare, 1) }, 30, 0);
            var carp2 = new BuildingDef(Carpenter, carp.Levels.ToArray(), carp.Placement, carp.PlacementArg, carp.Capabilities, carp.Interactions.ToArray(), carp.Recipes.Concat(new[] { make }).ToArray());
            var book = new InteractionBook(Cat.Objects.Concat(new[] { tool }), Cat.Buildings.Where(x => x.CatId != Carpenter).Concat(new[] { carp2 }));
            var (f, a, b) = Bench(book);
            GiveBin(f, Workstations.InputBin(b), Ware.Hay, 1);
            var c = f.C(Prim.Use, a, T(TargetKind.Building, b.Id), 0, 3); c.Design = 1990;
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(c));
            Run(f, a, false);
            var bin = Goods.BinById(f.S.Population, Workstations.OutputBin(b));
            var made = bin.Lots.First(l => !l.Empty && l.Ware == ToolWare);
            Assert.AreEqual(7, made.Uses, "a made tool lasts its object's uses");
        }

        // ---------------------------------------------------------------- worn slots

        static InteractionBook ArmBook() =>
            new InteractionBook(Cat.Objects, Cat.Buildings, ConflictRows.EmptyHandStrike,
                new InteractionDef(TargetKind.Self, 0, 1, SourceReq.Ware, (int)Ware.Bow, 0, 20, new EffectDef(EffectKind.Equip, 0, 0, 0)));

        [Test]
        public void WornSlots_OneOffensiveOneDefensive_StrikeAndDefence()
        {
            var f = World();
            f.UseTables(ArmBook(), EffectRegistry.Table);
            int v = Interior0(f);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, v, a, b);
            f.Place(a, v); f.Place(b, f.Grid.Neighbour(v, 0));
            f.U.Index.MarkDirty();
            var ua = f.Rec(a);
            var bookW = f.U.Book;
            Assert.AreEqual(WornSlot.Offensive, EquipHandler.SlotOf(bookW, Ware.Bow), "a weapon: offensive");
            Assert.AreEqual(WornSlot.Defensive, EquipHandler.SlotOf(bookW, Ware.SmallShield), "a shield: defensive");
            Assert.AreEqual(WornSlot.Defensive, EquipHandler.SlotOf(bookW, Ware.LightArmour), "armour: defensive");

            int axeA = Give(f, a, Ware.Axe);
            Assert.AreEqual(MotorStatus.NoInteraction, Use(f, a, T(TargetKind.Self, 0), axeA, 1), "a productive tool has no Equip row: it stays a tool (D25.15)");
            Assert.AreEqual(MotorStatus.Accepted, Drop(f, a, axeA));
            int bow = Give(f, a, Ware.Bow), shield = Give(f, a, Ware.SmallShield);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), shield, 1));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), bow, 1));
            Assert.AreEqual(shield, ua.Equipped, "the shield in the defensive slot");
            Assert.AreEqual(bow, ua.Armed, "the bow in the offensive slot: both worn");
            Assert.AreEqual(MotorStatus.NoInteraction, Use(f, a, T(TargetKind.Self, 0), bow, 1), "already armed");

            // an empty-hand blow strikes with the armed weapon's attack (3), not the bare hand's (1)
            int from = f.Events.Count;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Npc, b.Id), 0, 3), "empty-hand strike");
            var blow = f.Events.Skip(from).OfType<Struck>().Single();
            Assert.AreEqual(Cat.Object(1078).StrikeAttack, blow.Attack, "the armed bow's attack");
            Assert.AreEqual(Cat.Object(1078).StrikeAttack * f.S.Tuning.Unification.UN8.DamagePerAttack, blow.Damage);

            // a blow against the wearer loses the shield's defence (2): an empty hand (1) still lands 1, an axe (2) lands 1
            int axe = Give(f, b, Ware.Axe);
            b.Injury = 0; b.Drives[Drive.Pain] = 0;
            from = f.Events.Count;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Npc, a.Id), axe, 3), "axe blow on the shield bearer");
            Assert.AreEqual(1, f.Events.Skip(from).OfType<Struck>().Single().Attack, "attack 2 minus defence 2: at least 1 lands");

            // a second defensive item replaces the first; dropping the bow clears the offensive slot only
            int armour = Give(f, a, Ware.LightArmour);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), armour, 1));
            Assert.AreEqual(armour, ua.Equipped, "armour replaces the shield (one defensive item)");
            Assert.AreEqual(bow, ua.Armed, "the weapon stays");
            Assert.AreEqual(MotorStatus.Accepted, Drop(f, a, bow));
            Assert.AreEqual(0, ua.Armed, "dropped: unarmed");
            Assert.AreEqual(armour, ua.Equipped);
            from = f.Events.Count;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Npc, b.Id), 0, 3));
            Assert.AreEqual(Cat.EmptyHandStrikeAttack, f.Events.Skip(from).OfType<Struck>().Single().Attack, "bare hand again");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Armed_HashedOnlyWhenSet()
        {
            var f = World();
            var a = f.Person(0);
            var u = f.Rec(a);
            ulong h0 = f.Hash();
            u.Armed = 12345;
            Assert.AreNotEqual(h0, f.Hash(), "an armed lot is state");
            u.Armed = 0;
            Assert.AreEqual(h0, f.Hash(), "nobody armed: the hash of a world before P2-4");
        }
    }
}
