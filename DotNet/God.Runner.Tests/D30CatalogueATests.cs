using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Comms;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using Cat = God.Sim.Unified.Catalogue;
using TargetKind = God.Sim.Unified.TargetKind;
using UBuilding = God.Sim.Unified.Building;

namespace God.Runner.Tests
{
    /// <summary>
    /// D30 catalogue mechanics, agent A (owner D30). Scripted fixtures through the twelve primitive controls only (USE, TAKE, DROP,
    /// turns and steps); labelled fixture mechanics, nothing here is autonomous behaviour.
    /// WP1 ranged combat: the bow (OBJ-078) and the sling (OBJ-079) shoot (<see cref="EffectKind.Shoot"/>) with physical ammunition,
    /// the arrow (OBJ-139, a supplement row) and the stone (OBJ-016): one unit leaves the shooter's carry and lands on the target's
    /// node, the blow is the launcher's attack less armour, cover and evasion (as a melee blow); out of range refuses.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class D30CatalogueATests
    {
        const ushort Carpenter = 2055, Barrier = 2013, BowCat = 1078, SlingCat = 1079, ArrowCat = 1139;

        static PrimitiveFixture Fx() => PrimitiveFixture.Create(61, 2, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; });

        static int Site(PrimitiveFixture f) { int v = -1; for (int x = 0; x < f.Grid.Count && v < 0; x++) if (Interior(f, x, 4) && Motor.Passable(f.S, x)) v = x; return v; }

        static byte ShootSlot(ushort cat) => Cat.Object(cat).Interactions.First(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Shoot).Slot;

        static int GroundCount(PrimitiveFixture f, int node, Ware w) => f.S.Population.Lots.Where(g => g.Node == node && !g.Lot.Empty && g.Lot.Ware == w).Sum(g => g.Lot.Count);

        static void Fresh(Npc n) { n.Health = 1000000; n.Injury = 0; n.Drives[Drive.Pain] = 0; }

        [Test]
        public void Catalogue_BowAndSling_ShootRows_ArrowSupplementRow()
        {
            var bow = Cat.Object(BowCat).Interactions.Single(r => r.Effects[0].Kind == EffectKind.Shoot);
            Assert.AreEqual((int)Ware.Arrow, bow.Effects[0].A, "the bow shoots arrows"); Assert.AreEqual(1, bow.Effects[0].B); Assert.AreEqual(3, bow.Reach, "range 3 (provisional)");
            var sling = Cat.Object(SlingCat).Interactions.Single(r => r.Effects[0].Kind == EffectKind.Shoot);
            Assert.AreEqual((int)Ware.Stone, sling.Effects[0].A, "the sling throws stones"); Assert.AreEqual(2, sling.Reach, "range 2 (provisional)");
            Assert.IsTrue(Cat.Object(BowCat).Interactions.Any(r => r.Effects[0].Kind == EffectKind.Equip), "the bow can still be worn (arm row)");
            var arrow = Cat.Object(ArrowCat);
            Assert.AreEqual(Ware.Arrow, arrow.Ware);
            var recipe = Cat.Building(Carpenter).Recipes.Single(r => r.Id == ArrowCat);
            CollectionAssert.AreEquivalent(new[] { Ware.Log, Ware.Stone }, recipe.Inputs.Select(q => q.Ware).ToArray());
            Assert.AreEqual(Ware.Arrow, recipe.Outputs.Single().Ware); Assert.AreEqual(4, recipe.Outputs.Single().Count);
            Assert.AreEqual("UN8a", EffectRegistry.OwnerOf(EffectKind.Shoot));
            Assert.IsTrue(EffectRegistry.Table.IsRegistered(EffectKind.Shoot), "a registered handler");
        }

        /// <summary>
        /// Fixture: arrows made at the carpenter (USE recipe 1139 on bench inputs, TAKE from the output bin), the bow taken in hand,
        /// a shot at range 3 (accepted: one arrow lands on the target's node, the blow is the bow's attack 3), a shot at range 4
        /// (OutOfReach: the arrow stays in the carry), the arrow picked up again by TAKE. Goods are conserved (moved, never destroyed).
        /// </summary>
        [Test]
        public void Fixture_Bow_ArrowsCrafted_ShotInRange_RefusedOutOfRange_ArrowPickedUp()
        {
            var f = Fx(); Rest(f);
            int v = Site(f);
            var carp = Build(f, Carpenter, v);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, v, a, b);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            // craft: inputs on the bench, USE the carpenter with recipe 1139, TAKE the arrows from the output bin
            int inBin = Workstations.InputBin(carp), outBin = Workstations.OutputBin(carp);
            GiveBin(f, inBin, Ware.Log, 1); GiveBin(f, inBin, Ware.Stone, 1);
            byte work = Cat.Building(Carpenter).Interactions.First(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.RecipeWork).Slot;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, carp.Id), 0, work, ArrowCat, check: true), "make arrows");
            Assert.AreEqual(4, BinCount(f, outBin, Ware.Arrow), "four arrows made");
            int arrows = Goods.BinById(f.S.Population, outBin).Lots.First(l => !l.Empty && l.Ware == Ware.Arrow).Id;
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Lot, arrows)), "take the arrows");
            Assert.AreEqual(4, CarryCount(a, Ware.Arrow));
            int bow = Give(f, a, Ware.Bow);

            // in range (3): one arrow lands at the target, the blow is the bow's attack
            int near = At(f, a.Node, 3, v); f.Place(b, near); f.U.Index.MarkDirty(); Fresh(b);
            int h0 = b.Health, from = f.Events.Count;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Npc, b.Id), bow, ShootSlot(BowCat), check: true), "shoot at range 3");
            var hit = f.Events.Skip(from).OfType<Struck>().Single();
            Assert.AreEqual(Cat.Object(BowCat).StrikeAttack, hit.Attack, "the bow's attack");
            Assert.AreEqual((short)Ware.Bow, hit.Ware);
            Assert.Less(b.Health, h0, "the shot lands");
            Assert.AreEqual(3, CarryCount(a, Ware.Arrow), "one arrow left the carry");
            Assert.AreEqual(1, GroundCount(f, b.Node, Ware.Arrow), "it lies on the target's node");
            Assert.AreEqual(1, CarryCount(a, Ware.Bow), "the bow is kept");

            // out of range (4): refused, nothing moves
            int far = At(f, a.Node, 4, v); f.Place(b, far); f.U.Index.MarkDirty(); Fresh(b);
            from = f.Events.Count;
            Assert.AreEqual(MotorStatus.OutOfReach, Use(f, a, T(TargetKind.Npc, b.Id), bow, ShootSlot(BowCat)), "range 4 is beyond the bow's 3");
            Assert.AreEqual(0, f.Events.Skip(from).OfType<Struck>().Count(), "no blow");
            Assert.AreEqual(3, CarryCount(a, Ware.Arrow), "no arrow spent");

            // the spent arrow is a physical good: TAKE it back
            f.Place(b, near); f.U.Index.MarkDirty();
            int lying = f.S.Population.Lots.First(g => g.Node == near && g.Lot.Ware == Ware.Arrow).Lot.Id;
            Assert.AreEqual(MotorStatus.Accepted, Take(f, b, T(TargetKind.Lot, lying)), "the target picks the arrow up");
            Assert.AreEqual(1, CarryCount(b, Ware.Arrow));
            Assert.AreEqual(0, GroundCount(f, near, Ware.Arrow));
            Assert.IsEmpty(Bad(f));
        }

        /// <summary>Fixture: no ammunition (or the wrong one), no shot: NotEnough before anything starts; the sling throws a carried stone at range 2, not 3.</summary>
        [Test]
        public void Fixture_Sling_NeedsAStone_RangeTwo_WrongAmmunitionRefused()
        {
            var f = Fx(); Rest(f);
            int v = Site(f);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, v, a, b);
            f.Place(a, v); f.U.Index.MarkDirty();
            int sling = Give(f, a, Ware.Sling);
            int two = At(f, v, 2); f.Place(b, two); f.U.Index.MarkDirty(); Fresh(b);
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, T(TargetKind.Npc, b.Id), sling, ShootSlot(SlingCat)), "no stone carried");
            Give(f, a, Ware.Arrow, 2);
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, T(TargetKind.Npc, b.Id), sling, ShootSlot(SlingCat)), "arrows are not sling ammunition");
            Give(f, a, Ware.Stone, 2);
            Fresh(b);
            int from = f.Events.Count;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Npc, b.Id), sling, ShootSlot(SlingCat)), "sling at range 2");
            Assert.AreEqual(Cat.Object(SlingCat).StrikeAttack, f.Events.Skip(from).OfType<Struck>().Single().Attack);
            Assert.AreEqual(1, CarryCount(a, Ware.Stone), "one stone thrown");
            Assert.AreEqual(1, GroundCount(f, two, Ware.Stone), "it lies on the target's node");
            int three = At(f, v, 3); f.Place(b, three); f.U.Index.MarkDirty(); Fresh(b);
            Assert.AreEqual(MotorStatus.OutOfReach, Use(f, a, T(TargetKind.Npc, b.Id), sling, ShootSlot(SlingCat)), "range 3 is beyond the sling's 2");
            Assert.AreEqual(1, CarryCount(a, Ware.Stone), "no stone spent");
            Assert.IsEmpty(Bad(f));
        }

        /// <summary>Fixture: cover is the same rule as for a melee blow: a target behind a barrier (USE: occupy) takes its Defence 2 off the shot (at least 1 lands).</summary>
        [Test]
        public void Fixture_Shot_AtATargetBehindCover_TakesTheCoverOff()
        {
            var f = Fx(); Rest(f);
            int v = Site(f);
            var bar = Build(f, Barrier, v);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, v, a, b);
            f.Place(b, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            int shooterNode = At(f, b.Node, 3, v); f.Place(a, shooterNode); f.U.Index.MarkDirty();
            int bow = Give(f, a, Ware.Bow); Give(f, a, Ware.Arrow, 2);
            int from = f.Events.Count;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Npc, b.Id), bow, ShootSlot(BowCat)), "shot in the open");
            int open = f.Events.Skip(from).OfType<Struck>().Single().Attack;
            Fresh(b);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Building, bar.Id), 0, 1), "take cover behind the barrier");
            Assert.IsNotNull(Occupancy.Of(f.U, b.Id));
            Assert.LessOrEqual(f.Grid.Distance(a.Node, b.Node), 3, "still in range");
            from = f.Events.Count;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Npc, b.Id), bow, ShootSlot(BowCat)), "shot at cover");
            Assert.AreEqual(System.Math.Max(1, open - Cat.Building(Barrier).Levels[0].Defence), f.Events.Skip(from).OfType<Struck>().Single().Attack, "cover 2 off the shot");
            Assert.IsEmpty(Bad(f));
        }

        /// <summary>
        /// D30 (lead note): every weapon and armour is functional. An object with an attack has a Strike or Shoot row on a person; a
        /// weapon or armour has an Equip row; an object with a defence is worn (Equip) in the defensive slot. The legacy stage-3 wares
        /// with no catalogue object (Spear 19, Sword 18, BigShield 23, Helmet 24, Breastplate 26) have no unified row, so founder gear
        /// refuses them; the default gear is the catalogue spear (IronSpear, OBJ-077), whose strike lands.
        /// </summary>
        [Test]
        public void Weapons_AndArmour_HaveTheirRows_FounderGearIsFunctional()
        {
            foreach (var o in Cat.Objects)
            {
                bool strikes = o.Interactions.Any(r => r.TargetKind == TargetKind.Npc && r.Effects.Count > 0 && (r.Effects[0].Kind == EffectKind.Strike || r.Effects[0].Kind == EffectKind.Shoot));
                bool worn = o.Interactions.Any(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Equip);
                if (o.StrikeAttack > 0) Assert.IsTrue(strikes, CatId.Code(o.CatId) + " " + o.Ware + ": an attack and no strike or shoot row");
                if (o.Defence > 0) Assert.IsTrue(worn, CatId.Code(o.CatId) + " " + o.Ware + ": a defence and no equip row");
            }
            foreach (var legacy in new[] { Ware.Spear, Ware.Sword, Ware.BigShield, Ware.Helmet, Ware.Breastplate })
            {
                Assert.IsNull(InteractionBook.Default.OfWare(legacy), legacy + " is a legacy ware without a catalogue object");
                Assert.Throws<System.ArgumentException>(() => God.Train.Heuristic.RunSetup.GearList(legacy.ToString()), legacy + " refused as founder gear");
            }
            var gear = God.Train.Heuristic.RunSetup.GearList(new God.Train.Heuristic.HRunSpec().GearWares);
            CollectionAssert.AreEqual(new[] { Ware.IronSpear, Ware.StoneHammer }, gear.ToArray());
            // the default gear spear strikes with its attack and arms (USE on self) for the empty-hand blow
            var f = Fx(); Rest(f);
            int v = Site(f);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, v, a, b); f.Place(a, v); f.Place(b, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty(); Fresh(b);
            int spear = Give(f, a, Ware.IronSpear);
            byte strike = Cat.Object(1077).Interactions.First(r => r.Effects[0].Kind == EffectKind.Strike).Slot;
            int from = f.Events.Count;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Npc, b.Id), spear, strike), "spear strike");
            Assert.AreEqual(Cat.Object(1077).StrikeAttack, f.Events.Skip(from).OfType<Struck>().Single().Attack);
            Assert.IsEmpty(Bad(f));
        }

        /// <summary>Determinism: a shot world saved and loaded has the same state hash, and the shot replays identically.</summary>
        [Test]
        public void Fixture_Shot_SaveLoadSameHash()
        {
            ulong Run(out string save)
            {
                var f = Fx(); Rest(f);
                int v = Site(f);
                var a = f.Person(0); var b = f.Person(1);
                SendAway(f, v, a, b);
                f.Place(a, v); f.Place(b, At(f, v, 2)); f.U.Index.MarkDirty();
                int bow = Give(f, a, Ware.Bow); Give(f, a, Ware.Arrow, 3);
                Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Npc, b.Id), bow, ShootSlot(BowCat)));
                save = f.Save();
                return f.Hash();
            }
            ulong h1 = Run(out var s1), h2 = Run(out var s2);
            Assert.AreEqual(h1, h2, "deterministic");
            Assert.AreEqual(s1, s2);
            Assert.AreEqual(h1, SaveFile.FromJson(s1).ToSim().StateHash(), "save and load keep the hash");
        }

        // ---------------------------------------------------------------- WP2 information, communication and alarm objects

        const ushort Hall = 2001, TallyCat = 1094, MessageCat = 1130, AlarmCat = 1096, WatchCat = 1128;

        /// <summary>Every need channel active (the alarm's Safety pressure needs it), a carry for furnishings.</summary>
        static PrimitiveFixture Fx2() => PrimitiveFixture.Create(61, 2, t => { t.Unification.Needs.ActiveMask = 0xFFF; t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; });

        static byte RowSlot(ushort cat, EffectKind k) => Cat.Object(cat).Interactions.First(r => r.Effects.Count > 0 && r.Effects[0].Kind == k).Slot;

        static byte InstallSlot => Cat.Building(Hall).Interactions.First(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Install && r.Effects[0].A == 0).Slot;

        /// <summary>Makes one unit at the carpenter through USE (the recipe's inputs laid in its input bin) and TAKEs it: the carried lot.</summary>
        static int Craft(PrimitiveFixture f, Npc a, UBuilding carp, ushort recipe)
        {
            var r = Cat.Building(Carpenter).Recipes.Single(x => x.Id == recipe);
            int inBin = Workstations.InputBin(carp), outBin = Workstations.OutputBin(carp);
            foreach (var q in r.Inputs) GiveBin(f, inBin, q.Ware, q.Count);
            byte work = Cat.Building(Carpenter).Interactions.First(x => x.Effects.Count > 0 && x.Effects[0].Kind == EffectKind.RecipeWork).Slot;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, carp.Id), 0, work, recipe, check: true), "make " + recipe);
            var w = r.Outputs.Single().Ware;
            int made = Goods.BinById(f.S.Population, outBin).Lots.First(l => !l.Empty && l.Ware == w).Id;
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Lot, made)), "take the " + w);
            return CarryLot(a, w);
        }

        static bool Knows(PrimitiveFixture f, Npc n, int node, int cls) => f.U.PersonOf(n.Id).Brain.Places.Any(p => p.Node == node && p.Class == cls);

        [Test]
        public void Catalogue_InformationRows_HandlersAndRecipes()
        {
            Assert.AreEqual(Inscription.Count, Cat.Object(TallyCat).Interactions.Single(r => r.Effects[0].Kind == EffectKind.Inscribe).Effects[0].A, "a tally counts a lot");
            Assert.AreEqual(TargetKind.Lot, Cat.Object(TallyCat).Interactions.Single(r => r.Effects[0].Kind == EffectKind.Inscribe).TargetKind);
            var mark = Cat.Object(MessageCat).Interactions.Single(r => r.Effects[0].Kind == EffectKind.Inscribe);
            Assert.AreEqual(Inscription.Place, mark.Effects[0].A, "a message token marks a place"); Assert.AreEqual(TargetKind.Node, mark.TargetKind); Assert.AreEqual(6, mark.Reach, "reach 6 (provisional)");
            foreach (var c in new[] { TallyCat, MessageCat }) Assert.AreEqual(TargetKind.Self, Cat.Object(c).Interactions.Single(r => r.Effects[0].Kind == EffectKind.ReadRecord).TargetKind);
            var shake = Cat.Object(AlarmCat).Interactions.Single(r => r.Effects[0].Kind == EffectKind.Sound);
            Assert.AreEqual(6, shake.Effects[0].A, "range 6 (provisional)"); Assert.AreEqual(200, shake.Effects[0].B, "Safety 200 (provisional)");
            var watch = Cat.Object(WatchCat).Interactions.Single(r => r.Effects[0].Kind == EffectKind.Occupy);
            Assert.AreEqual(1, watch.Effects[0].A, "one watcher"); Assert.AreEqual(4, watch.Effects[0].B, "vantage 4 (provisional)");
            Assert.AreEqual(Ware.RattleAlarm, Cat.Object(AlarmCat).Ware); Assert.AreEqual(Ware.FireWatch, Cat.Object(WatchCat).Ware);
            CollectionAssert.AreEquivalent(new[] { Ware.Log, Ware.Reed, Ware.FiredPottery }, Cat.Building(Carpenter).Recipes.Single(r => r.Id == AlarmCat).Inputs.Select(q => q.Ware).ToArray());
            CollectionAssert.AreEquivalent(new[] { Ware.Log, Ware.Reed }, Cat.Building(Carpenter).Recipes.Single(r => r.Id == WatchCat).Inputs.Select(q => q.Ware).ToArray());
            foreach (var k in new[] { EffectKind.Inscribe, EffectKind.ReadRecord, EffectKind.Sound })
            {
                Assert.AreEqual("UN3b", EffectRegistry.OwnerOf(k));
                Assert.IsTrue(EffectRegistry.Table.IsRegistered(k), k + " has a registered handler");
            }
            // no other Occupy row offers sight (the hook adds nothing elsewhere)
            foreach (var o in Cat.Objects) foreach (var r in o.Interactions) foreach (var e in r.Effects)
                if (e.Kind == EffectKind.Occupy && o.CatId != WatchCat) Assert.AreEqual(0, e.B, CatId.Code(o.CatId) + " offers no vantage");
        }

        /// <summary>
        /// Fixture: a message token made at the carpenter, a place marked on it (USE on the hall's node within reach 6; a bare node
        /// refuses), handed over physically (DROP, the other TAKEs it), read (USE on self): only then does the reader remember the hall.
        /// </summary>
        [Test]
        public void Fixture_MessageToken_Marked_HandedOver_Read()
        {
            var f = Fx2(); Rest(f);
            int v = Site(f);
            var carp = Build(f, Carpenter, v);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, v, a, b);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            int token = Craft(f, a, carp, MessageCat);
            Assert.Greater(token, 0, "a message token in the carry");
            var hall = Build(f, Hall, At(f, a.Node, 4, v));
            int bare = -1;
            for (int x = 0; x < f.Grid.Count && bare < 0; x++) if (f.Grid.IsLand(x) && f.Grid.Distance(x, a.Node) == 2 && Inscriptions.ClassAt(f.S, x) == 0) bare = x;
            Assert.GreaterOrEqual(bare, 0, "a bare node in reach");
            byte markSlot = RowSlot(MessageCat, EffectKind.Inscribe), readSlot = RowSlot(MessageCat, EffectKind.ReadRecord);
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, T(TargetKind.Self, 0), token, readSlot), "a blank token reads nothing");
            Assert.AreEqual(MotorStatus.NoInteraction, Use(f, a, T(TargetKind.Node, bare), token, markSlot), "nothing to mark on a bare node");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Node, hall.Node), token, markSlot, check: true), "mark the hall");
            Assert.IsTrue(Inscriptions.Of(f.S, token, out var rec));
            Assert.AreEqual(hall.Node, rec.Node); Assert.AreEqual(Hall, rec.Class); Assert.AreEqual(a.Id, rec.Writer);

            // the message travels only as the token does
            f.Place(b, a.Node); f.U.Index.MarkDirty();
            Assert.IsFalse(Knows(f, b, hall.Node, Hall), "b does not know the hall yet");
            Assert.AreEqual(MotorStatus.Accepted, Drop(f, a, token), "a lays the token down");
            int lying = f.S.Population.Lots.First(g => !g.Lot.Empty && g.Lot.Ware == Ware.MessageToken).Lot.Id;
            Assert.AreEqual(MotorStatus.Accepted, Take(f, b, T(TargetKind.Lot, lying)), "b picks it up");
            int held = CarryLot(b, Ware.MessageToken);
            Assert.IsTrue(Inscriptions.Of(f.S, held, out var moved), "the record follows the token");
            Assert.AreEqual(hall.Node, moved.Node);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Self, 0), held, readSlot, check: true), "b reads it");
            Assert.IsTrue(Knows(f, b, hall.Node, Hall), "b remembers the hall's place");
            Assert.IsEmpty(Bad(f));
        }

        /// <summary>Fixture: a tally token counts a lot on the ground (node, ware, count), the reader remembers where; the record ends with the token.</summary>
        [Test]
        public void Fixture_TallyToken_CountsALot_RecordEndsWithTheToken()
        {
            var f = Fx2(); Rest(f);
            int v = Site(f);
            var carp = Build(f, Carpenter, v);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            int token = Craft(f, a, carp, TallyCat);
            int pile = Goods.Produce(f.S, null, Holder.Ground(a.Node), Ware.Stone, 5, -1, 0, Owner.None, ProduceReason.Placed, 0, 0);
            Assert.AreEqual(MotorStatus.Invalid, Use(f, a, T(TargetKind.Lot, token), token, RowSlot(TallyCat, EffectKind.Inscribe)), "a token does not count itself");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Lot, pile), token, RowSlot(TallyCat, EffectKind.Inscribe), check: true), "count the stones");
            Assert.IsTrue(Inscriptions.Of(f.S, token, out var rec));
            Assert.AreEqual(Inscription.Count, rec.Kind); Assert.AreEqual((short)Ware.Stone, rec.Ware); Assert.AreEqual(5, rec.Amount); Assert.AreEqual(a.Node, rec.Node);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), token, RowSlot(TallyCat, EffectKind.ReadRecord)), "read the tally");
            Assert.IsTrue(Knows(f, a, a.Node, Percept.ClassOfWare(f.U.Book, Ware.Stone)), "the pile's place is remembered");
            // the token worn out (the ledger's Wear): its record goes with it
            Assert.IsTrue(Goods.Consume(f.S, null, Holder.Carry(a.Id), token, 1, ConsumeReason.Wear, a.Id));
            Assert.IsFalse(Inscriptions.Of(f.S, token, out _), "no record outlives its token");
            Assert.AreEqual(0, f.U.Inscriptions.Count);
            Assert.IsEmpty(Bad(f));
        }

        /// <summary>
        /// Fixture: a rattle alarm made (with fired pottery), installed in a hall and shaken: the sleeper within 6 wakes, gains Safety
        /// and remembers the alarm's place; a person 7 away hears nothing. The shaker is not alarmed by its own alarm.
        /// </summary>
        [Test]
        public void Fixture_RattleAlarm_WakesAndAlarmsWithinRange_NotBeyond()
        {
            var f = Fx2(); Rest(f);
            int v = Site(f);
            var carp = Build(f, Carpenter, v);
            var a = f.Person(0); var b = f.Person(1); var c = f.Person(2);
            SendAway(f, v, a, b, c);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            int alarm = Craft(f, a, carp, AlarmCat);
            var hall = Build(f, Hall, At(f, a.Node, 1, v));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, hall.Id), alarm, InstallSlot), "install the alarm");
            Assert.AreEqual(0, CarryCount(a, Ware.RattleAlarm));
            int near = At(f, hall.Node, 5, v, a.Node), far = At(f, hall.Node, 7, v, a.Node);
            f.Place(b, near); f.Place(c, far); f.U.Index.MarkDirty();
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Sleep, b))); Assert.IsTrue(b.Action.Asleep);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Sleep, c))); Assert.IsTrue(c.Action.Asleep);
            int fearB = b.Drives[Drive.Fear], fearC = c.Drives[Drive.Fear], fearA = a.Drives[Drive.Fear];
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Fixture, alarm), 0, RowSlot(AlarmCat, EffectKind.Sound), check: true), "shake the alarm");
            Assert.IsFalse(b.Action.Asleep, "the sleeper within 6 wakes");
            Assert.Greater(b.Drives[Drive.Fear], fearB, "and is alarmed (Safety)");
            Assert.IsTrue(Knows(f, b, hall.Node, AlarmCat), "and remembers where the alarm sounded");
            Assert.IsTrue(c.Action.Asleep, "7 away: not heard");
            Assert.AreEqual(fearC, c.Drives[Drive.Fear]);
            Assert.IsFalse(Knows(f, c, hall.Node, AlarmCat));
            Assert.LessOrEqual(a.Drives[Drive.Fear], fearA, "the shaker is not alarmed by its own alarm");
            Assert.IsEmpty(Bad(f));
        }

        /// <summary>Fixture: a fire warning station installed in a hall; the person who stands at it (USE: watch) sees 4 nodes further, and not after leaving.</summary>
        [Test]
        public void Fixture_FireWatch_TheWatcherSeesFurther()
        {
            var f = Fx2(); Rest(f);
            int v = Site(f);
            var carp = Build(f, Carpenter, v);
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            int watch = Craft(f, a, carp, WatchCat);
            var hall = Build(f, Hall, At(f, a.Node, 1, v));
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, hall.Id), watch, InstallSlot), "install the station");
            var p0 = new Percept(); Percept.Encode(f.S, a.Id, ref p0);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Fixture, watch), 0, RowSlot(WatchCat, EffectKind.Occupy), check: true), "stand watch");
            var o = Occupancy.Of(f.U, a.Id);
            Assert.IsNotNull(o); Assert.AreEqual(watch, o.Fixture);
            Assert.AreEqual(4, Occupancy.Vantage(f.S, a));
            var p1 = new Percept(); Percept.Encode(f.S, a.Id, ref p1);
            Assert.AreEqual(p0.Sight + 4, p1.Sight, "4 nodes further (provisional)");
            Assert.AreEqual(MotorStatus.Occupied, Use(f, a, T(TargetKind.Fixture, watch), 0, RowSlot(WatchCat, EffectKind.Install)), "not taken down while someone stands at it");
            Assert.IsTrue(new[] { Prim.StepBack, Prim.StepLeft, Prim.StepRight, Prim.StepForward }.Any(k => f.Submit(f.C(k, a)) == MotorStatus.Accepted), "a steps away");
            Run(f, a, true); f.Step();
            Assert.IsNull(Occupancy.Of(f.U, a.Id), "off the station, no watch");
            var p2 = new Percept(); Percept.Encode(f.S, a.Id, ref p2);
            Assert.AreEqual(p0.Sight, p2.Sight);
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- WP3 markets and physical exchange

        const ushort StallCat = 1111;

        static PrimitiveControl Gesture(Npc a, Npc to, GestureAct act, int lot, Ware w, Ware ask, short askCount, uint corr) =>
            new PrimitiveControl
            {
                Control = Prim.Gesture, Actor = a.Id, Target = to != null ? new TargetRef(TargetKind.Npc, to.Id) : default, Gesture = (byte)act,
                R1 = new Referent { Kind = ReferentKind.Lot, Id = lot, Ware = (short)w }, R2 = new Referent { Kind = ReferentKind.Ware, Ware = (short)ask }, Quantity = askCount, Corr = corr,
            };

        static void Do(PrimitiveFixture f, Npc a, PrimitiveControl c) { Assert.AreEqual(MotorStatus.Accepted, f.Submit(c)); Run(f, a, true); }

        /// <summary>A food stall installed in a hall and stocked (USE: stock) with <paramref name="count"/> cloth by <paramref name="a"/>: the displayed lot.</summary>
        static int Stock(PrimitiveFixture f, Npc a, UBuilding hall, int count, out int stall)
        {
            stall = Give(f, a, Ware.FoodStall);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, hall.Id), stall, InstallSlot), "install the stall");
            var box = Fixtures.ContainerOf(f.U, stall);
            Assert.IsNotNull(box, "the stall holds goods");
            int cloth = Give(f, a, Ware.Cloth, count);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Fixture, stall), cloth, RowSlot(StallCat, EffectKind.Deposit)), "stock the stall");
            return Goods.BinById(f.S.Population, box.Bin).Lots.First(l => !l.Empty && l.Ware == Ware.Cloth).Id;
        }

        static bool SeesHeldOut(PrimitiveFixture f, Npc viewer, Npc holder)
        {
            var p = new Percept(); Percept.Encode(f.S, viewer.Id, ref p);
            int e = Enumerable.Range(0, p.EntityCount).Single(k => p.EntityKind[k] == SpatialKind.Npc && p.EntityId[k] == holder.Id);
            return (p.V[ObsSchema.OffsetOf("entities") + e * ObsSchema.EntityFields + 3] & Percept.Bits.HeldOutToMe) != 0;
        }

        /// <summary>
        /// Fixture, the whole exchange through primitives: the seller stocks a stall and, standing at it, OFFERs a displayed lot (asking
        /// one log, correlation 31); the buyer sees it held out, ACCEPTs by holding out its log under the same correlation; the buyer
        /// TAKEs the cloth from the stall (a hand-over, observed), the seller TAKEs the log from the buyer (a hand-over). Two goods
        /// moved, none made or destroyed; the code priced and enforced nothing.
        /// </summary>
        [Test]
        public void Fixture_Stall_OfferDisplayed_AcceptHeldOut_BothTakesAreHandOvers()
        {
            var f = Fx2(); Rest(f);
            int v = Site(f);
            var hall = Build(f, Hall, v);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, v, a, b);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.Place(b, f.Grid.Neighbour(v, 1)); f.U.Index.MarkDirty();
            int shown = Stock(f, a, hall, 2, out _);
            int log = Give(f, b, Ware.Log, 1);
            int clothA = CarryCount(a, Ware.Cloth), clothB = CarryCount(b, Ware.Cloth), logA = CarryCount(a, Ware.Log), logB = CarryCount(b, Ware.Log);
            Assert.IsFalse(SeesHeldOut(f, b, a));
            Do(f, a, Gesture(a, b, GestureAct.Offer, shown, Ware.Cloth, Ware.Log, 1, 31));
            Assert.AreEqual(1, f.U.HoldOuts.Count, "the displayed lot is held out");
            Assert.AreEqual(shown, f.U.HoldOuts[0].Lot); Assert.AreEqual(b.Id, f.U.HoldOuts[0].To);
            Assert.IsTrue(SeesHeldOut(f, b, a), "the buyer sees the stall lot held out to it");
            var heard = f.Of<God.Sim.Social.GestureMade>().Last();
            Assert.AreEqual(GestureAct.Offer, heard.Act);
            Do(f, b, Gesture(b, a, GestureAct.Accept, log, Ware.Log, Ware.Cloth, 2, 31));
            Assert.AreEqual(2, f.U.HoldOuts.Count, "the payment is held out under the same correlation");
            Assert.IsTrue(SeesHeldOut(f, a, b));

            Assert.AreEqual(MotorStatus.Accepted, Take(f, b, T(TargetKind.Lot, shown)), "the buyer takes the cloth from the stall");
            var m1 = f.Of<ItemMoved>().Last();
            Assert.AreEqual(MoveReason.HandOver, m1.Reason, "a hand-over from the stall"); Assert.AreEqual(HolderKind.Bin, m1.FromKind); Assert.AreEqual(2, m1.Count);
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Npc, b.Id)), "the seller takes the log");
            var m2 = f.Of<ItemMoved>().Last();
            Assert.AreEqual(MoveReason.HandOver, m2.Reason); Assert.AreEqual(Ware.Log, m2.Ware);
            Assert.AreEqual(clothB + 2, CarryCount(b, Ware.Cloth)); Assert.AreEqual(clothA, CarryCount(a, Ware.Cloth));
            Assert.AreEqual(logA + 1, CarryCount(a, Ware.Log)); Assert.AreEqual(logB - 1, CarryCount(b, Ware.Log));
            Assert.IsEmpty(Bad(f), "conserved");
        }

        /// <summary>
        /// Fixture: the stall is a place, not a lock or a coordinator. Away from the stall the seller cannot hold its lots out; a lot
        /// held out to someone else is, for the buyer, a plain withdrawal (no title: nothing refuses it), not a hand-over.
        /// </summary>
        [Test]
        public void Fixture_Stall_OfferNeedsTheSellerAtTheStall_OtherTakesAreWithdrawals()
        {
            var f = Fx2(); Rest(f);
            int v = Site(f);
            var hall = Build(f, Hall, v);
            var a = f.Person(0); var b = f.Person(1); var c = f.Person(2);
            SendAway(f, v, a, b, c);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.Place(b, f.Grid.Neighbour(v, 1)); f.Place(c, f.Grid.Neighbour(v, 2)); f.U.Index.MarkDirty();
            int shown = Stock(f, a, hall, 2, out _);
            f.Place(a, At(f, v, 3)); f.U.Index.MarkDirty();
            Do(f, a, Gesture(a, b, GestureAct.Offer, shown, Ware.Cloth, Ware.Log, 1, 7));
            Assert.AreEqual(0, f.U.HoldOuts.Count, "away from the stall nothing is held out");
            f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            Do(f, a, Gesture(a, c, GestureAct.Offer, shown, Ware.Cloth, Ware.Log, 1, 8));
            Assert.AreEqual(1, f.U.HoldOuts.Count); Assert.AreEqual(c.Id, f.U.HoldOuts[0].To);
            Assert.IsFalse(SeesHeldOut(f, b, a), "held out to c, not to b");
            Assert.AreEqual(MotorStatus.Accepted, Take(f, b, T(TargetKind.Lot, shown), quantity: 1), "b takes a cloth anyway");
            Assert.AreEqual(MoveReason.Withdraw, f.Of<ItemMoved>().Last().Reason, "a withdrawal, not a hand-over");
            Assert.AreEqual(MotorStatus.Accepted, Take(f, c, T(TargetKind.Lot, shown)), "c takes the rest");
            Assert.AreEqual(MoveReason.HandOver, f.Of<ItemMoved>().Last().Reason, "to c it is the hand-over offered");
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- Job 3: the market (BLD-036) and the memorial stone (OBJ-115)

        const ushort Market = 2036, MemorialCat = 1115;

        [Test]
        public void Catalogue_Market_AFixtureVenue_WorkbookCost()
        {
            var d = Cat.Building(Market);
            Assert.IsNotNull(d, "BLD-036 is active");
            Assert.AreEqual(PlacementRule.InSettlement, d.Placement);
            Assert.AreEqual(6, d.Levels[0].FixtureSlots, "6 stall places (provisional)");
            Assert.AreEqual(0, d.Levels[0].Storage, "no store: not automatic trade");
            CollectionAssert.AreEquivalent(new[] { (Ware.Blackwood, 3), (Ware.Stone, 5), (Ware.Mortar, 3), (Ware.Log, 3), (Ware.Reed, 4) },
                d.Levels[0].Materials.Select(m => (m.Ware, (int)m.Count)).ToArray(), "the workbook's cost");
            Assert.AreEqual(0, d.Recipes.Count);
            Assert.IsTrue(d.Interactions.Any(r => r.TargetKind == TargetKind.Placement && r.Effects[0].Kind == EffectKind.PlaceSite), "placed as a normal site");
            Assert.IsTrue(d.Interactions.Any(r => r.TargetKind == TargetKind.Building && r.Effects[0].Kind == EffectKind.Install && r.Effects[0].A == 0), "furnishings installed");
        }

        /// <summary>Places a site of <paramref name="design"/> near <paramref name="near"/>, contributes its materials and labours it through USE until complete.</summary>
        static UBuilding BuildBySite(PrimitiveFixture f, Npc a, ushort design, int near)
        {
            var def = Cat.Building(design);
            Knowledge.Learn(f.Rec(a).Brain, KnowledgeKind.Design, CatId.Row(design));
            var g = f.Grid;
            int site = Enumerable.Range(0, g.Count).Where(n => g.IsLand(n) && Sites.SiteStatus(f.S, design, n) == MotorStatus.Accepted && Enumerable.Range(0, g.Count).Any(m => m != n && g.Distance(m, n) == 1 && g.IsLand(m) && Motor.Passable(f.S, m)))
                .OrderBy(n => g.Distance(n, near)).ThenBy(n => n).First();
            int stand = Enumerable.Range(0, g.Count).First(m => m != site && g.Distance(m, site) == 1 && g.IsLand(m) && Motor.Passable(f.S, m));
            f.Place(a, stand); f.U.Index.MarkDirty();
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Placement, site), design: design), "place the site");
            var x = f.U.Sites.Single(q => q.Design == design && q.Node == site);
            foreach (var m in def.Levels[0].Materials)
                for (int k = 0; k < m.Count; k++) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id), src: Give(f, a, m.Ware, 1)), "contribute " + m.Ware); }
            int uses = 0;
            while (f.U.Sites.Any(q => q.Id == x.Id)) { Rest(f); Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Site, x.Id)), "labour"); Assert.Less(++uses, 400); }
            return f.U.Buildings.Single(b => b.Cat == design && b.Node == site);
        }

        static bool SeesOffer(PrimitiveFixture f, Npc viewer, Npc holder)
        {
            var p = new Percept(); Percept.Encode(f.S, viewer.Id, ref p);
            for (int e = 0; e < p.EntityCount; e++)
                if (p.EntityKind[e] == SpatialKind.Npc && p.EntityId[e] == holder.Id)
                    return (p.V[ObsSchema.OffsetOf("entities") + e * ObsSchema.EntityFields + 3] & Percept.Bits.HeldOutToMe) != 0;
            return false; // not in sight
        }

        /// <summary>
        /// Fixture, the market as a venue: built as a normal site (place, contribute the workbook's cost, labour), two food stalls
        /// installed in it. A seller and a buyer of two factions who have never met: the seller, at its stall, OFFERs a stocked lot to
        /// anyone present (correlation 41); the buyer and a third person present both see it held out to them; a person far away does
        /// not. The buyer ACCEPTs holding out a log; both TAKEs are hand-overs. No store, no price, nothing automatic.
        /// </summary>
        [Test]
        public void Fixture_Market_StrangersExchange_OfferSeenByEveryonePresent()
        {
            var f = Fx2(); Rest(f);
            int v = Site(f);
            Build(f, Hall, v); // the settlement the market belongs to
            var ppl = f.People();
            var a = ppl.First(n => (int)n.Faction == 0); var b = ppl.First(n => (int)n.Faction == 1);
            var c = ppl.First(n => n != a && n != b); var d = ppl.Last(n => n != a && n != b && n != c);
            SendAway(f, v, a, b, c, d);
            Assert.AreNotEqual(a.Faction, b.Faction);
            Assert.AreEqual(0, God.Sim.Social.SocialView.Familiarity(a.Mind, b.Id), "the seller has never met the buyer");
            Assert.AreEqual(0, God.Sim.Social.SocialView.Familiarity(b.Mind, a.Id), "nor the buyer the seller");
            var market = BuildBySite(f, a, Market, v);
            Assert.AreEqual(6, Fixtures.Slots(f.S, market));
            byte install = Cat.Building(Market).Interactions.First(r => r.Effects[0].Kind == EffectKind.Install && r.Effects[0].A == 0).Slot;
            f.Place(a, f.Grid.Neighbour(market.Node, 0) >= 0 && f.Grid.IsLand(f.Grid.Neighbour(market.Node, 0)) ? f.Grid.Neighbour(market.Node, 0) : At(f, market.Node, 1)); f.U.Index.MarkDirty();
            int stall = Give(f, a, Ware.FoodStall), other = Give(f, a, Ware.FoodStall);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, market.Id), stall, install), "a stall in the market");
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, market.Id), other, install), "a second stall place");
            Assert.AreEqual(2, Fixtures.Count(f.S, market));
            var box = Fixtures.ContainerOf(f.U, stall);
            int cloth = Give(f, a, Ware.Cloth, 2);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Fixture, stall), cloth, RowSlot(StallCat, EffectKind.Deposit)), "stock the stall");
            int shown = Goods.BinById(f.S.Population, box.Bin).Lots.First(l => !l.Empty && l.Ware == Ware.Cloth).Id;
            int nb = Between(f, market.Node, a.Node), nc = At(f, market.Node, 1, a.Node, nb);
            f.Place(b, nb); f.Place(c, nc); f.Place(d, FarFrom(f, market.Node)); f.U.Index.MarkDirty();
            int log = Give(f, b, Ware.Log, 1);
            Assert.IsFalse(SeesOffer(f, b, a)); Assert.IsFalse(SeesOffer(f, c, a));

            Do(f, a, Gesture(a, null, GestureAct.Offer, shown, Ware.Cloth, Ware.Log, 1, 41));
            Assert.AreEqual(1, f.U.HoldOuts.Count, "the stall lot is held out to anyone present");
            Assert.AreEqual(0, f.U.HoldOuts[0].To);
            Assert.IsTrue(SeesOffer(f, b, a), "the buyer sees the offer");
            Assert.IsTrue(SeesOffer(f, c, a), "a third person present sees it too");
            Assert.IsFalse(SeesOffer(f, d, a), "someone far from the market does not");

            Do(f, b, Gesture(b, a, GestureAct.Accept, log, Ware.Log, Ware.Cloth, 2, 41));
            Assert.AreEqual(MotorStatus.Accepted, Take(f, b, T(TargetKind.Lot, shown)), "the buyer takes the cloth from the stall");
            Assert.AreEqual(MoveReason.HandOver, f.Of<ItemMoved>().Last().Reason);
            Assert.AreEqual(MotorStatus.Accepted, Take(f, a, T(TargetKind.Npc, b.Id)), "the seller takes the log");
            Assert.AreEqual(MoveReason.HandOver, f.Of<ItemMoved>().Last().Reason);
            Assert.AreEqual(2, CarryCount(b, Ware.Cloth)); Assert.AreEqual(1, CarryCount(a, Ware.Log)); Assert.AreEqual(0, CarryCount(b, Ware.Log));
            Assert.IsEmpty(Bad(f), "conserved");
        }

        /// <summary>
        /// Fixture: a memorial stone installed in a hall. The writer believes a dead person (c) its mother and knew another dead
        /// person (d) well; it names on the stone (USE slot 3) the one believed kin. A person who knows no dead refuses (NotEnough). A
        /// reader of another faction remembers at the stone (slot 1, the relief row): it keeps the stone's place and the named person
        /// in its social memory; a blank stone read before gave nothing. The record is hashed and lives on the stone's lot.
        /// </summary>
        [Test]
        public void Fixture_MemorialStone_NamesTheDead_ReaderRemembers()
        {
            var f = Fx2(); Rest(f);
            int v = Site(f);
            var hall = Build(f, Hall, v);
            var ppl = f.People();
            var a = ppl.First(n => (int)n.Faction == 0); var b = ppl.First(n => (int)n.Faction == 1);
            var c = ppl.First(n => n != a && n != b); var d = ppl.Last(n => n != a && n != b && n != c);
            SendAway(f, v, a, b);
            Assert.IsNotNull(a.Mind?.Social, "social memory on"); Assert.IsNotNull(b.Mind?.Social);
            // the writer's own memory (fixture setup): c believed its mother, d a well-known acquaintance
            if (a.Mind.Kin == null) a.Mind.Kin = new KinMind();
            a.Mind.Kin.Beliefs.Add(new KinBelief { Other = c.Id, Role = KinRole.Mother, Confidence = 1000, Source = KinSource.Born });
            a.Mind.Kin.Beliefs.Sort((x, y) => x.Other.CompareTo(y.Other));
            int ri = God.Sim.Social.SocialMemory.Touch(a.Mind.Social, d.Id, (int)f.S.Tick, 1200, 0, 600, out _, out _);
            Assert.GreaterOrEqual(ri, 0);
            PopulationModule.Kill(f.S, new EventBuffer { CurrentTick = f.S.Tick }, c, DeathCause.Accident);
            PopulationModule.Kill(f.S, new EventBuffer { CurrentTick = f.S.Tick }, d, DeathCause.Accident);
            f.Place(a, At(f, hall.Node, 1)); f.Place(b, At(f, hall.Node, 1, a.Node)); f.U.Index.MarkDirty();
            int stone = Give(f, a, Ware.MemorialStone);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, hall.Id), stone, InstallSlot), "install the stone");
            byte remember = RowSlot(MemorialCat, EffectKind.NeedRelief), name = RowSlot(MemorialCat, EffectKind.Inscribe);
            Assert.AreEqual(3, name);

            int famBefore = God.Sim.Social.SocialView.Familiarity(b.Mind, c.Id);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Fixture, stone), 0, remember), "a blank stone: the remembering still relieves");
            Assert.AreEqual(famBefore, God.Sim.Social.SocialView.Familiarity(b.Mind, c.Id), "and names no one");
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, b, T(TargetKind.Fixture, stone), 0, name), "b knows no dead person to name");

            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Fixture, stone), 0, name, check: true), "a names its dead");
            Assert.IsTrue(Inscriptions.Of(f.S, stone, out var rec));
            Assert.AreEqual(Inscription.Identity, rec.Kind);
            Assert.AreEqual(c.Id, rec.Person, "the one believed kin, before the better-known non-kin");
            Assert.AreEqual((byte)KinRole.Mother, rec.Role, "the writer's believed role kept on the stone");
            Assert.AreEqual(hall.Node, rec.Node);

            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Fixture, stone), 0, remember, check: true), "b remembers at the stone");
            Assert.IsTrue(Knows(f, b, hall.Node, MemorialCat), "b knows where the stone stands");
            Assert.AreEqual(famBefore + ReadRecordHandler.NameFamiliarity, God.Sim.Social.SocialView.Familiarity(b.Mind, c.Id), "and keeps the named person in memory");
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- hunting (coordinator addition)

        /// <summary>
        /// Fixture: the workbook's game is the rabbit (OBJ-047, pasture forage) and its hunting tool the hunting spear (OBJ-020, "hunting
        /// / handling game"). Catching a rabbit by hand takes the forage row's time; with the spear in hand (the generated tool row)
        /// x0.7 (provisional). The rabbit then goes the existing way: the hunter's hut makes raw meat of it. Weapons (spear, bow,
        /// sling) have no game row in the workbook: that stays an owner question.
        /// </summary>
        [Test]
        public void Fixture_HuntingSpear_CatchesRabbitsFaster()
        {
            var f = Fx2(); Rest(f);
            var place = f.U.ForagePlaces.FirstOrDefault(x => x.Ware == (short)Ware.Rabbit && Enumerable.Range(0, f.Grid.Count).Any(n => f.Grid.IsLand(n) && f.Grid.Distance(n, x.Node) <= 1 && Motor.Passable(f.S, n)));
            Assert.IsNotNull(place, "a rabbit forage place");
            int stand = Enumerable.Range(0, f.Grid.Count).First(n => f.Grid.IsLand(n) && f.Grid.Distance(n, place.Node) <= 1 && Motor.Passable(f.S, n));
            var a = f.Person(0);
            SendAway(f, stand, a); f.Place(a, stand); f.U.Index.MarkDirty();
            foreach (var l in a.Carry.Where(l => !l.Empty).Select(l => l.Id).ToList()) Drop(f, a, l);
            var row = Cat.Object(1047).Interactions.First(r => r.Effects[0].Kind == EffectKind.Forage && r.Source == SourceReq.EmptyHand);
            var tool = Cat.Object(1047).Interactions.Concat(Cat.Objects.SelectMany(o => o.Interactions))
                .First(r => r.Effects[0].Kind == EffectKind.Forage && r.Source == SourceReq.Tool && r.SourceArg == 1020 && r.TargetCat == 1047);
            long t0 = f.S.Tick;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.ForagePlace, place.Id), 0, row.Slot), "catch a rabbit by hand");
            long hand = f.S.Tick - t0;
            Assert.AreEqual(1, CarryCount(a, Ware.Rabbit));
            int spear = Give(f, a, Ware.HuntingSpear);
            t0 = f.S.Tick;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.ForagePlace, place.Id), spear, tool.Slot), "catch one with the spear");
            long armed = f.S.Tick - t0;
            Assert.AreEqual(2, CarryCount(a, Ware.Rabbit), "a second rabbit");
            Assert.Less(armed, hand, "the spear is faster");
            Assert.AreEqual(1, CarryCount(a, Ware.HuntingSpear), "the spear is kept");
            TestContext.WriteLine("rabbit by hand " + hand + " ticks, with the hunting spear " + armed);
            Assert.IsTrue(Cat.Building(2004).Recipes.Any(r => r.Inputs.Any(q => q.Ware == Ware.Rabbit) && r.Outputs.Any(q => q.Ware == Ware.RawMeat)), "the hunter's hut makes raw meat of a rabbit");
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- WP4 recreation

        /// <summary>
        /// Fixture: a strategy board game (OBJ-098, USE on self) alone relieves Fun only; a second person's own game beside it within the
        /// play window makes it shared play: Social relieved for the later player (and, D26, the earlier one). No consent flag.
        /// </summary>
        [Test]
        public void Fixture_StrategyBoard_SharedPlayNeedsASecondPlayer()
        {
            var f = Fx2(); Rest(f);
            int v = Site(f);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, v, a, b);
            f.Place(a, v); f.Place(b, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
            int ba = Give(f, a, Ware.StrategyBoard), bb = Give(f, b, Ware.StrategyBoard);
            foreach (var n in new[] { a, b }) Needs.Apply(f.S, n, NeedChannel.Social, 800);
            byte play = RowSlot(1098, EffectKind.Play);
            int from = f.Events.Count;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), ba, play), "a plays alone");
            Assert.IsTrue(f.Events.Skip(from).OfType<NeedRelieved>().Any(e => e.Actor == a.Id && e.Channel == NeedChannel.Fun));
            Assert.IsFalse(f.Events.Skip(from).OfType<NeedRelieved>().Any(e => e.Channel == NeedChannel.Social), "alone: no company");
            from = f.Events.Count;
            Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Self, 0), bb, play), "b plays beside a");
            Assert.IsTrue(f.Events.Skip(from).OfType<NeedRelieved>().Any(e => e.Actor == b.Id && e.Channel == NeedChannel.Social), "shared play relieves Social");
            if (f.S.Tuning.Unification.D26.PlayMutualSocial > 0)
                Assert.IsTrue(f.Events.Skip(from).OfType<NeedRelieved>().Any(e => e.Actor == a.Id && e.Channel == NeedChannel.Social), "and the earlier player's");
            Assert.AreEqual(1, CarryCount(a, Ware.StrategyBoard), "the board is kept");
            Assert.IsEmpty(Bad(f));
        }

        /// <summary>Determinism: a record is state: hashed (a marked token changes the hash), saved and loaded with the same hash.</summary>
        [Test]
        public void Fixture_Record_HashedAndSaved()
        {
            ulong Run(bool mark, out string save)
            {
                var f = Fx2(); Rest(f);
                int v = Site(f);
                var a = f.Person(0);
                SendAway(f, v, a);
                f.Place(a, f.Grid.Neighbour(v, 0)); f.U.Index.MarkDirty();
                var hall = Build(f, Hall, v);
                int token = Give(f, a, Ware.MessageToken);
                if (mark) Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Node, hall.Node), token, RowSlot(MessageCat, EffectKind.Inscribe)));
                else Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Wait, a)));
                f.Step(30);
                save = f.Save();
                return f.Hash();
            }
            ulong h1 = Run(true, out var s1), h2 = Run(true, out var s2);
            Assert.AreEqual(h1, h2, "deterministic"); Assert.AreEqual(s1, s2);
            Assert.AreEqual(h1, SaveFile.FromJson(s1).ToSim().StateHash(), "save and load keep the record and the hash");
            Assert.AreEqual(1, SaveFile.FromJson(s1).ToSim().State.Unification.Inscriptions.Count, "the record is saved");
        }
    }
}
