using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Learning;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using TargetKind = God.Sim.Unified.TargetKind;
using UBuilding = God.Sim.Unified.Building;

namespace God.Runner.Tests
{
    /// <summary>E1 (D17.1): full-catalogue slice. Scripted fixture mechanics (never autonomous evidence).</summary>
    [Parallelizable(ParallelScope.None)]
    public class E1Tests
    {
        const ushort Shelter = 2005;

        static int Interior0(PrimitiveFixture f) { for (int x = 0; x < f.Grid.Count; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) return x; Assert.Fail("interior node"); return -1; }

        [Test]
        public void TakeEvent_NamesTheWareTaken()
        {
            var f = Make(61, 2);
            int v = Interior0(f);
            var sh = Build(f, Shelter, v);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            GiveBin(f, sh.Storage, Ware.Log, 2);
            int before = f.Events.Count;
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Building, sh.Id)));
            var applied = f.Events.Skip(before).OfType<ControlApplied>().Where(e => e.Control == Prim.Take && e.Actor == a.Id).ToList();
            Assert.AreEqual(1, applied.Count, "one applied take");
            Assert.AreEqual((short)Ware.Log, applied[0].Ware, "E1: the take event records the ware moved into the hands");
        }

        [Test]
        public void Treat_HerbsHealInjuryAndPain_SelfAndOther()
        {
            var f = Make(61, 2);
            var a = f.Person(0); var b = f.Person(1);
            f.Place(b, f.Grid.Neighbour(a.Node, 0));
            a.Injury = 300000; a.Drives[Drive.Pain] = 300000;
            int lot = Give(f, a, Ware.Herbs, 3);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), lot, 3), "treat-self (slot 3)");
            Assert.That(a.Injury, Is.InRange(190000, 200000), "one step heals 100,000 micro of injury (plus the body's own healing over the 60 ticks)");
            Assert.AreEqual(a.Injury, a.Drives[Drive.Pain], "pain stays max(injury, extra)");
            Assert.AreEqual(2, CarryCount(a, Ware.Herbs), "one unit consumed");
            b.Injury = 50000; b.PainExtra = 0; b.Drives[Drive.Pain] = 50000;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Npc, b.Id), CarryLot(a, Ware.Herbs), 3), "treat another");
            Assert.AreEqual(0, b.Injury, "healed to zero, not below");
            Assert.AreEqual(MotorStatus.NoInteraction, Use(f, a, T(TargetKind.Npc, b.Id), CarryLot(a, Ware.Herbs), 3), "nothing left to treat: refused, herbs kept");
            Assert.AreEqual(1, CarryCount(a, Ware.Herbs));
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Equip_GarmentWorn_SlowsNightColdAndBlunts()
        {
            var f = Make(61, 2);
            var a = f.Person(0); var b = f.Person(1);
            int lot = Give(f, a, Ware.LightArmour, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), lot, 1), "wear");
            Assert.AreEqual(lot, f.S.Unification.PersonOf(a.Id).Equipped, "equipped");
            Assert.AreEqual(1, f.Of<Equipped>().Count(e => e.Actor == a.Id && e.Ware == (short)Ware.LightArmour));
            Assert.AreEqual(800, EquipHandler.WornPermille(f.S, a, NeedChannel.Warmth), "the Equip row's B (Phase 2: 500 -> 800)");
            Assert.AreEqual(0, EquipHandler.WornPermille(f.S, b, NeedChannel.Warmth), "nothing worn");
            Assert.AreEqual(1, EquipHandler.WornDefence(f.S, a));
            // a blow of attack 2 lands as 1 on the wearer
            int h0 = a.Health; StrikeHandler.Hit(f.S, null, b, a, 2, 0, ControlOrigin.Fixture);
            Assert.AreEqual(f.S.Tuning.Unification.UN8.DamagePerAttack, h0 - a.Health, "defence 1 takes one point off the attack");
            Assert.AreEqual(MotorStatus.NoInteraction, Use(f, a, T(TargetKind.Self, 0), lot, 1), "already worn");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void Means_SelfUseAndWornRows_AreReadFromTheCatalogue()
        {
            var m = new CatalogueMeans();
            Assert.IsTrue(m.SelfUse.ContainsKey((int)Ware.Herbs), "herbs treat-self is a means of Pain");
            Assert.IsTrue(m.ByNeed[(int)NeedChannel.Pain].Any(n => n.Source == Ware.Herbs), "Pain has a means");
            Assert.IsTrue(m.Worn.ContainsKey((int)Ware.LightArmour), "the garment is a worn good");
            Assert.AreEqual(NeedChannel.Warmth, m.Worn[(int)Ware.LightArmour].Channel);
            Assert.IsTrue(m.Made.Contains(Ware.Meat) && m.Made.Contains(Ware.Leather) && m.Made.Contains(Ware.Cloth) && m.Made.Contains(Ware.StonePick), "E1 tier-1 recipes");
            Assert.IsTrue(m.ToolRows.Any(t => t.Tool == Ware.StonePick && t.Effect == EffectKind.CollectRaw), "the pick shortens stone collection");
        }
        // ---------------------------------------------------------------- E1 slice 2 (E1b) physics: scripted fixture mechanics

        // Safety is the Fear drive (micro, 0-1,000,000); the extension channels are the person's need levels (0-1,000)
        static int NeedOf(PrimitiveFixture f, Npc n, NeedChannel ch) => ch == NeedChannel.Safety ? n.Drives[Drive.Fear] / 1000 : f.Rec(n).NeedOf(ch);
        static void SetNeed(PrimitiveFixture f, Npc n, NeedChannel ch, int v) { if (ch == NeedChannel.Safety) n.Drives[Drive.Fear] = v * 1000; else f.Rec(n).Needs[(int)ch - NeedChannels.FirstExtension] = (short)v; }
        static byte SlotOf(ushort design, EffectKind k) => God.Sim.Unified.Catalogue.Buildings.First(b => b.CatId == design).Interactions.First(r => r.Effects.Count > 0 && r.Effects[0].Kind == k).Slot;

        [Test]
        public void E1b_OutdoorRelief_SelfEmptyHandRow_WasteDecomposes()
        {
            var f = Make(61, 2);
            var a = f.Person(0);
            SetNeed(f, a, NeedChannel.Bladder, 800);
            var before = f.S.Population.Lots.Where(x => x.Lot.Ware == Ware.Waste).Select(x => x.Lot.Id).ToList();
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), 0, 3), "relieve outdoors: the waste object's Self empty-hand row (slot 3)");
            Assert.AreEqual(0, NeedOf(f, a, NeedChannel.Bladder), "Bladder relieved by 1,000");
            var mine = f.S.Population.Lots.Where(x => x.Lot.Ware == Ware.Waste && !before.Contains(x.Lot.Id)).ToList();
            Assert.AreEqual(1, mine.Count, "one waste lot on the ground where the body stood");
            Assert.AreEqual(a.Node, mine[0].Node);
            var cal = SimCalendar.Of(f.S);
            int days = f.S.Tuning.Unification.UN3.OutdoorWasteDays;
            Assert.AreEqual((int)cal.Day(f.S.Tick) + days, mine[0].Lot.SpoilDay, "it decomposes after OutdoorWasteDays");
            int id = mine[0].Lot.Id;
            for (int d = 0; d <= days; d++) { Rest(f); f.Step(cal.TicksPerDay); }
            Assert.IsFalse(f.S.Population.Lots.Any(x => x.Lot.Id == id), "gone at the day start after its day");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void E1b_Shelter_RelievesSafetyAlone_SocialOnlyInCompany()
        {
            var f = Make(61, 2);
            int v = Interior0(f);
            var sh = Build(f, Shelter, v);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, v, a, b);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.Place(b, f.Grid.Neighbour(v, 1));
            byte slot = SlotOf(Shelter, EffectKind.Occupy);
            SetNeed(f, a, NeedChannel.Safety, 800); SetNeed(f, a, NeedChannel.Social, 800);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Use, a, T(TargetKind.Building, sh.Id), 0, slot)), "occupy the shelter");
            Run(f, a, false);
            Assert.IsNotNull(Occupancy.Of(f.U, a.Id), "occupying");
            int period = Occupancy.Of(f.U, a.Id).Period;
            f.Step(period * 2 + 1);
            Assert.Greater(f.Of<NeedRelieved>().Count(e => e.Actor == a.Id && e.Channel == NeedChannel.Safety), 0, "shelter relieves Safety alone");
            Assert.AreEqual(0, f.Of<NeedRelieved>().Count(e => e.Actor == a.Id && e.Channel == NeedChannel.Social), "no company: no Social relief");
            SetNeed(f, a, NeedChannel.Social, 800); SetNeed(f, b, NeedChannel.Social, 800);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Use, b, T(TargetKind.Building, sh.Id), 0, slot)), "a second body occupies it");
            Run(f, b, false);
            f.Step(period * 2 + 1);
            Assert.Greater(f.Of<NeedRelieved>().Count(e => e.Actor == a.Id && e.Channel == NeedChannel.Social), 0, "company: Social relieved");
            Assert.Greater(f.Of<NeedRelieved>().Count(e => e.Actor == b.Id && e.Channel == NeedChannel.Social), 0, "for both");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void E1b_Blow_AddsFear_OnlyWhileSafetyIsActive()
        {
            var f = Make(61, 2);
            var a = f.Person(0); var b = f.Person(1);
            SetNeed(f, a, NeedChannel.Safety, 100);
            StrikeHandler.Hit(f.S, null, b, a, 1, 0, ControlOrigin.Fixture);
            Assert.AreEqual(100 + f.S.Tuning.Unification.UN8.FearPerBlow, NeedOf(f, a, NeedChannel.Safety), "a blow adds FearPerBlow");
            var g = PrimitiveFixture.Create(61, 2, t => t.Unification.Needs.ActiveMask = 0xFFF & ~(1 << (int)NeedChannel.Safety));
            Rest(g);
            var c = g.Person(0);
            int s0 = NeedOf(g, c, NeedChannel.Safety);
            StrikeHandler.Hit(g.S, null, g.Person(1), c, 1, 0, ControlOrigin.Fixture);
            Assert.AreEqual(s0, NeedOf(g, c, NeedChannel.Safety), "Safety masked: no change");
        }

        [Test]
        public void E1b_Slaughter_AtTheHuntersHut_ShearingAloneAtThePen()
        {
            const ushort Hut = 2004, Pen = 2058;
            var hut = God.Sim.Unified.Catalogue.Buildings.First(x => x.CatId == Hut);
            Assert.IsTrue(hut.Recipes.Any(r => r.Inputs.Count == 1 && r.Inputs[0].Ware == Ware.Sheep && r.Outputs.Any(o => o.Ware == Ware.RawMeat)), "slaughter is a hunter's-hut recipe");
            var pen = God.Sim.Unified.Catalogue.Buildings.First(x => x.CatId == Pen);
            Assert.AreEqual(1, pen.Recipes.Count, "the pen keeps shearing only (both take one sheep)");
            var f = Make(61, 2);
            int v = Interior0(f);
            var h = Build(f, Hut, v);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            GiveBin(f, Workstations.InputBin(h), Ware.Sheep, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, h.Id), 0, SlotOf(Hut, EffectKind.RecipeWork)), "work the hut with a sheep on the bench");
            Assert.AreEqual(2, BinCount(f, Workstations.OutputBin(h), Ware.RawMeat), "two raw meat");
            Assert.AreEqual(1, BinCount(f, Workstations.OutputBin(h), Ware.Hide), "and a hide");
            Assert.AreEqual(0, BinCount(f, Workstations.InputBin(h), Ware.Sheep), "the sheep is used up");
            Assert.IsEmpty(Bad(f));
        }

        [Test]
        public void E1b_NetValuation_TheRecipeThatUsesUpLessIsCheaper()
        {
            var p = new HeuristicPolicy();
            var hut = God.Sim.Unified.Catalogue.Buildings.First(x => x.CatId == 2004);
            var rabbit = hut.Recipes.First(r => r.Inputs[0].Ware == Ware.Rabbit);
            var sheep = hut.Recipes.First(r => r.Inputs[0].Ware == Ware.Sheep);
            int cr = p.RecipeCost(rabbit, Ware.RawMeat, 1), cs = p.RecipeCost(sheep, Ware.RawMeat, 1);
            TestContext.WriteLine("raw meat per unit: from a rabbit " + cr + ", from a sheep " + cs);
            Assert.Less(cs, cr, "a sheep gives two raw meat (and a hide) for one input: less used up per unit");
            Assert.AreEqual(int.MaxValue, p.RecipeCost(rabbit, Ware.Hide, 1), "a recipe that does not make the ware is no route");
        }
        [Test]
        public void E1b_Brain_ClearsAForeignLeftoverOffTheBench_ThenCooks()
        {
            // autonomous (heuristic brain) in a fixture world: one hungry person beside a primitive hearth whose input bin holds a
            // stone (no hearth recipe takes it), carrying a fish and a log
            Assert.AreEqual((0, 1), CookBesideALeftover(true), "the stone is taken off the bench, then the fish is cooked");
            var off = CookBesideALeftover(false);
            Assert.AreEqual(0, off.made, "without clearing (slice 1): the bench never cooks");
        }

        static (int stone, int made) CookBesideALeftover(bool clear)
        {
            const ushort Hearth = 2054;
            var f = PrimitiveFixture.Create(61, 2, t => t.Unification.Brain.Kind = BrainKind.Heuristic);
            Rest(f);
            int v = Interior0(f);
            var h = Build(f, Hearth, v);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            UnifiedLife.KnowAllRecipes(f.Rec(a).Brain);
            int bin = Workstations.InputBin(h);
            GiveBin(f, bin, Ware.Stone, 1);
            Give(f, a, Ware.Fish, 1); Give(f, a, Ware.Log, 1);
            f.U.ForagePlaces.Clear(); f.U.Index.Reset(); // no wild food: the carried fish, cooked, is its means of hunger
            f.S.Tuning.Unification.UN6.Decide = 1;
            if (!clear) ((HeuristicPolicy)f.S.Unification.BrainRuntime.Policy).ClearLeftoverSteps = -1;
            int made = 0;
            for (int k = 0; k < 3000 && made == 0; k++)
            {
                a.Drives[Drive.Hunger] = 600000; a.Drives[Drive.Fatigue] = 100000; a.Drives[Drive.Cold] = 0;
                for (int c = 0; c < NeedChannels.Extensions; c++) f.Rec(a).Needs[c] = 0; // only hunger presses (fixture setup on the body)
                f.Step();
                made = f.Of<Produced>().Count(e => e.Ware == Ware.CookedFish && e.Reason == ProduceReason.Crafted);
            }
            Assert.IsEmpty(Bad(f));
            return (BinCount(f, bin, Ware.Stone), made);
        }
        [Test]
        public void E1b_Brain_FunPressing_MakesAToyAtTheCarpenter_ThenPlays()
        {
            // autonomous (heuristic brain) in a fixture world: one person whose Fun presses, beside a carpenter's workshop, carrying a
            // log (the toy's workbook input, restored in P2-1; shared with planks, so the brain names recipe 1132); the toy is a means of
            // Fun only through its recipe (the goal stack)
            const ushort Carpenter = 2055;
            var f = PrimitiveFixture.Create(61, 2, t => { t.Unification.Brain.Kind = BrainKind.Heuristic; t.Unification.D26.BareRows = 0; }); // the toy route alone: with D26 bare-hands play on, a log (a valued building material since P2-1 restored the toy to it) is kept and Fun is played bare-handed (D26PrimitiveReliefTests)
            Rest(f);
            int v = Interior0(f);
            Build(f, Carpenter, v);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            UnifiedLife.KnowAllRecipes(f.Rec(a).Brain);
            Give(f, a, Ware.Log, 1);
            f.S.Tuning.Unification.UN6.Decide = 1;
            int played = 0;
            for (int k = 0; k < 3000 && played == 0; k++)
            {
                a.Drives[Drive.Hunger] = 100000; a.Drives[Drive.Fatigue] = 100000; a.Drives[Drive.Cold] = 0;
                for (int c = 0; c < NeedChannels.Extensions; c++) f.Rec(a).Needs[c] = 0;
                SetNeed(f, a, NeedChannel.Fun, 800); // only Fun presses (fixture setup on the body)
                f.Step();
                played = f.Of<NeedRelieved>().Count(e => e.Actor == a.Id && e.Channel == NeedChannel.Fun && e.Source == 1132);
            }
            Assert.AreEqual(1, f.Of<Produced>().Count(e => e.Ware == Ware.Toy && e.Reason == ProduceReason.Crafted), "a toy was made");
            Assert.Greater(played, 0, "and played with (Fun relieved by the toy)");
            Assert.AreEqual(1, CarryCount(a, Ware.Toy), "it keeps the toy");
            Assert.IsEmpty(Bad(f));
        }
        [Test]
        public void E1b_Dispute_WeighsTheGoodNetOfItsOwnMeans()
        {
            // autonomous (heuristic brain) in a fixture world: an aggressive, fearless, fed person whose Fun presses beside a tannery, carrying a
            // hide and a water jug holding one water (leather's inputs) and hay, and beside it another person (another faction) carrying leather
            // (the hide ball's input with hay). P2-1 (D25.16): the toy is back on one log (no intermediate good), so the premise moved from the
            // carpenter's plank -> toy chain to the tannery's leather -> hide ball chain (the same two-step structure). P2-2 (D25.13) restored
            // leather to hide + 1 water (carried in a vessel), so the log became the jug and its water; those take two of the four carry places,
            // so the person is fed (no food reserve to forage for) and makes leather from what it carries when its hands are full (R128)
            var off = LeatherBesideTheTannery(false);
            Assert.Greater(off.threats, 0, "S5 rule (the leather's whole value to its plan): it threatens for the leather");
            var on = LeatherBesideTheTannery(true);
            Assert.AreEqual(0, on.threats, "leather it can make from its own hide and water costs little: no quarrel");
            Assert.AreEqual(1, on.toys, "it makes its own leather and hide ball instead");
        }

        static (long threats, int toys) LeatherBesideTheTannery(bool net)
        {
            const ushort Tannery = 2059;
            var f = PrimitiveFixture.Create(61, 2, t => { t.Unification.Brain.Kind = BrainKind.Heuristic; t.Unification.D26.BareRows = 0; }); // D26: the toy is its only means of Fun (no bare-hands play), the premise of the dispute
            Rest(f);
            int v = Interior0(f);
            Build(f, Tannery, v);
            var a = f.Person(0); var b = f.Person(2);
            SendAway(f, v, a, b);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.Place(b, f.Grid.Neighbour(v, 1));
            UnifiedLife.KnowAllRecipes(f.Rec(a).Brain);
            Give(f, a, Ware.Hide, 1); Give(f, a, Ware.WaterJug, 1); Give(f, a, Ware.Water, 1); Give(f, a, Ware.Hay, 1); Give(f, b, Ware.Leather, 1);
            f.S.Tuning.Unification.UN6.Decide = 1;
            var pol = (HeuristicPolicy)f.S.Unification.BrainRuntime.Policy;
            pol.DisputeNetOfOwnCost = net;
            int toys = 0;
            for (int k = 0; k < 3000 && pol.Threats == 0 && toys == 0; k++)
            {
                foreach (var n in new[] { a, b }) { n.Drives[Drive.Hunger] = 100000; n.Drives[Drive.Fatigue] = 100000; n.Drives[Drive.Cold] = 0; for (int c = 0; c < NeedChannels.Extensions; c++) f.Rec(n).Needs[c] = 0; }
                a.Drives[Drive.Hunger] = 0; // a is fed: no food reserve to forage for (its four carry places hold the hide, the jug, its water and the hay)
                SetNeed(f, a, NeedChannel.Fun, 800); // only a's Fun presses (fixture setup on the bodies)
                var m = pol.MindOf(a.Id);
                if (m != null) { m.P.Aggression = 1000; m.P.RiskAversion = 0; m.P.Reciprocity = 0; m.P.Forgiveness = 0; } // fixture personality
                if (f.Grid.Distance(a.Node, b.Node) > 2) f.Place(b, f.Grid.Neighbour(v, 1)); // b stays near (fixture)
                f.Step();
                toys = f.Of<Produced>().Count(e => e.Ware == Ware.HideBall && e.Reason == ProduceReason.Crafted);
            }
            Assert.IsEmpty(Bad(f));
            return (pol.Threats, toys);
        }

        [Test]
        public void E1b_SurvivalGate_HungerBeforeFun()
        {
            // autonomous (heuristic brain) in a fixture world: a curious person, hungry just past its trigger and very bored, carrying a
            // fish and a toy (wild food near); Fun's urgency alone is above hunger's
            Assert.AreEqual("eat", FirstRelief(true), "survival gate: the amenity ranks below a pressing survival need");
            Assert.AreEqual("play", FirstRelief(false), "without the gate Fun outbids hunger");
        }

        static string FirstRelief(bool gate)
        {
            var f = PrimitiveFixture.Create(61, 2, t => t.Unification.Brain.Kind = BrainKind.Heuristic);
            Rest(f);
            int v = Interior0(f);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, v);
            Give(f, a, Ware.Fish, 1); Give(f, a, Ware.Toy, 1);
            f.S.Tuning.Unification.UN6.Decide = 1;
            var pol = (HeuristicPolicy)f.S.Unification.BrainRuntime.Policy;
            pol.AmenityGate = gate;
            for (int k = 0; k < 600; k++)
            {
                a.Drives[Drive.Fatigue] = 100000; a.Drives[Drive.Cold] = 0;
                for (int c = 0; c < NeedChannels.Extensions; c++) f.Rec(a).Needs[c] = 0;
                a.Drives[Drive.Hunger] = 420000;
                SetNeed(f, a, NeedChannel.Fun, 950); // (fixture setup on the body)
                var m = pol.MindOf(a.Id);
                if (m != null) { m.P.Curiosity = 1000; m.P.RiskAversion = 0; }
                f.Step();
                bool ate = f.Of<NeedRelieved>().Any(e => e.Actor == a.Id && e.Channel == NeedChannel.Hunger);
                bool played = f.Of<NeedRelieved>().Any(e => e.Actor == a.Id && e.Channel == NeedChannel.Fun);
                if (ate || played) { Assert.IsEmpty(Bad(f)); return ate && !played ? "eat" : played && !ate ? "play" : "both"; }
            }
            return "none";
        }

        [Test]
        public void E1b_Home_AfterNightsUnderOneRoof()
        {
            // heuristic brain in a fixture world: one person lies in a collection shelter each night (the occupy is scripted when it is
            // outside); the brain counts the nights from its own percept and after HomeNights it lives there (its home)
            Assert.IsTrue(HomeAfterNights(3), "three nights under one roof: home there");
            Assert.IsFalse(HomeAfterNights(0), "off: no home (slice 1)");
        }

        static bool HomeAfterNights(int nights)
        {
            var f = PrimitiveFixture.Create(61, 2, t => t.Unification.Brain.Kind = BrainKind.Heuristic);
            Rest(f);
            int v = Interior0(f);
            var sh = Build(f, Shelter, v);
            byte slot = SlotOf(Shelter, EffectKind.Occupy);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            f.S.Tuning.Unification.UN6.Decide = 1;
            var pol = (HeuristicPolicy)f.S.Unification.BrainRuntime.Policy;
            pol.HomeNights = nights;
            long end = f.S.Tick + 5L * f.S.Setup.TicksPerDay;
            while (f.S.Tick < end)
            {
                a.Drives[Drive.Hunger] = 100000; a.Drives[Drive.Cold] = 0; // fed and warm (fixture setup on the body); it tires and sleeps
                for (int c = 0; c < NeedChannels.Extensions; c++) f.Rec(a).Needs[c] = 0;
                // each night it lies in the shelter (a scripted occupy when it is outside: the count is the brain's own, from its percept)
                if (God.Sim.Population.PopulationSystem.TimeOf(SimCalendar.Of(f.S), f.S.Tick) == God.Sim.Learning.TimeOfDay.Night && Occupancy.Of(f.U, a.Id) == null)
                {
                    if (f.Grid.Distance(a.Node, v) > 1) f.Place(a, f.Grid.Neighbour(v, 0));
                    if (a.Action.Asleep) Motor.Interrupt(f.S, null, a.Id, InterruptReason.Divine);
                    f.Submit(f.C(Prim.Use, a, T(TargetKind.Building, sh.Id), 0, slot));
                }
                f.Step();
            }
            var m = pol.MindOf(a.Id);
            Assert.IsEmpty(Bad(f));
            return m != null && m.Home >= 0 && f.Grid.Distance(m.Home, v) <= f.S.Tuning.Unification.UN5.SettlementRadius;
        }

        [Test]
        public void E1b_BlowSeen_FrightensTheAwakeWithinSight()
        {
            var f = Make(61, 2);
            int v = Interior0(f);
            var a = f.Person(0); var b = f.Person(1); var c = f.Person(2); var d = f.Person(3);
            f.Place(a, v); f.Place(b, f.Grid.Neighbour(v, 0)); f.Place(c, f.Grid.Neighbour(v, 3)); f.Place(d, FarFrom(f, v));
            f.U.Index.MarkDirty();
            foreach (var n in new[] { a, b, c, d }) SetNeed(f, n, NeedChannel.Safety, 0);
            StrikeHandler.Hit(f.S, null, b, a, 1, 0, ControlOrigin.Fixture);
            var t8 = f.S.Tuning.Unification.UN8;
            Assert.AreEqual(t8.FearPerBlow, NeedOf(f, a, NeedChannel.Safety), "struck: FearPerBlow");
            Assert.AreEqual(t8.FearPerSeenBlow, NeedOf(f, c, NeedChannel.Safety), "a witness within sight: FearPerSeenBlow");
            Assert.AreEqual(0, NeedOf(f, b, NeedChannel.Safety), "the striker is not frightened by its own blow");
            Assert.AreEqual(0, NeedOf(f, d, NeedChannel.Safety), "out of sight: nothing");
            // asleep: nothing seen
            SetNeed(f, c, NeedChannel.Safety, 0);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(new PrimitiveControl { Control = Prim.Sleep, Actor = c.Id }));
            f.Step();
            StrikeHandler.Hit(f.S, null, b, a, 1, 0, ControlOrigin.Fixture);
            Assert.AreEqual(0, NeedOf(f, c, NeedChannel.Safety), "asleep: the blow is not seen");
        }
    }
}
