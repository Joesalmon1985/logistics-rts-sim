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
            Assert.AreEqual(500, EquipHandler.WornPermille(f.S, a, NeedChannel.Warmth), "the Equip row's B");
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
    }
}
