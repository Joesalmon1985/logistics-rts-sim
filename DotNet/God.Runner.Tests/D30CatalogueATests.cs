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
    }
}
