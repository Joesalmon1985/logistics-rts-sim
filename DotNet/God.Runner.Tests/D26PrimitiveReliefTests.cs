using System;
using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>
    /// D26 primitive relief (owner D26.5, R123; audit D24_PRIMITIVE_RELIEF_AUDIT.md): one mechanical test per mechanism, no brain
    /// (<c>UN6.Decide = 0</c>). Each checks the relief, its amount from the tuning arithmetic, and that the off switch (the field 0) gives
    /// the world before D26.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class D26PrimitiveReliefTests
    {
        const int Seed = 7;

        static PrimitiveFixture World(Action<D26Tuning> d26 = null)
        {
            var f = PrimitiveFixture.Create(Seed, 2, t => d26?.Invoke(t.Unification.D26));
            Rest(f);
            return f;
        }

        static int NeedOf(PrimitiveFixture f, Npc n, NeedChannel ch) => f.Rec(n).Needs[(int)ch - NeedChannels.FirstExtension];
        static void SetNeed(PrimitiveFixture f, Npc n, NeedChannel ch, int v) => f.Rec(n).Needs[(int)ch - NeedChannels.FirstExtension] = (short)v;

        static Terrain TerrainOf(PrimitiveFixture f, int node) { int h = f.Grid.HexOf(node); return h < 0 ? Terrain.Meadow : f.S.Board.TerrainAt(h); }

        /// <summary>An interior land node (all six neighbours land, on the same terrain) of the given terrain, lowest id.</summary>
        static int NodeOn(PrimitiveFixture f, Func<Terrain, bool> ok)
        {
            var g = f.Grid;
            for (int v = 0; v < g.Count; v++)
            {
                if (!g.IsLand(v) || !ok(TerrainOf(f, v))) continue;
                bool all = true;
                for (int d = 0; d < 6 && all; d++) { int n = g.Neighbour(v, d); all = n >= 0 && g.IsLand(n) && ok(TerrainOf(f, n)); }
                if (all) return v;
            }
            Assert.Fail("no interior node on the terrain");
            return -1;
        }

        /// <summary>Puts <paramref name="near"/> people on the neighbours of <paramref name="node"/>, <paramref name="who"/> on it and everyone else at least 8 steps away.</summary>
        static void Arrange(PrimitiveFixture f, Npc who, int node, int near)
        {
            var g = f.Grid;
            f.Place(who, node);
            var others = f.People().Where(p => p.Id != who.Id).ToList();
            int k = 0;
            for (int d = 0; d < 6 && k < near; d++) f.Place(others[k++], g.Neighbour(node, d));
            var used = new HashSet<int>();
            for (int v = 0; v < g.Count && k < others.Count; v++)
                if (g.IsLand(v) && g.Distance(v, node) >= 8 && used.All(u => g.Distance(u, v) >= 4)) { used.Add(v); f.Place(others[k++], v); }
            Assert.AreEqual(others.Count, k, "room for everyone");
        }

        static void HoldAwake(PrimitiveFixture f) { foreach (var n in f.People()) { n.Drives[Drive.Fatigue] = 100000; n.Drives[Drive.Hunger] = 100000; } }

        // ---------------- bare-hands rows ----------------

        [Test]
        public void BarePlay_SelfEmptyHandSlot1_RelievesFun300_OffIsDisabled()
        {
            foreach (bool on in new[] { true, false })
            {
                var f = World(d => { if (!on) d.BareRows = 0; });
                var a = f.Person(0);
                Arrange(f, a, NodeOn(f, t => t != Terrain.Desert), 0);
                SetNeed(f, a, NeedChannel.Fun, 800);
                var st = Use(f, a, T(TargetKind.Self, 0), 0, PrimitiveRows.PlaySlot);
                if (on) { Assert.AreEqual(MotorStatus.Accepted, st); Assert.That(NeedOf(f, a, NeedChannel.Fun), Is.InRange(500, 520), "300 relieved (plus the rise over 60 ticks, at most 15)"); }
                else { Assert.AreEqual(MotorStatus.Disabled, st); Assert.GreaterOrEqual(NeedOf(f, a, NeedChannel.Fun), 800); }
                // slot 0 with an empty hand on self is still the catalogue's relieve-outdoors row (these rows sort after it)
                SetNeed(f, a, NeedChannel.Bladder, 900);
                Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0)));
                Assert.Less(NeedOf(f, a, NeedChannel.Bladder), 100);
            }
        }

        [Test]
        public void SharedBarePlay_BothPlayersGetSocial_OffOnlyTheLaterOne()
        {
            foreach (int mutual in new[] { 150, 0 })
            {
                var f = World(d => d.PlayMutualSocial = mutual);
                var a = f.Person(0); var b = f.Person(1);
                Arrange(f, a, NodeOn(f, t => t != Terrain.Desert), 0);
                f.Place(b, f.Grid.Neighbour(a.Node, 0));
                SetNeed(f, a, NeedChannel.Social, 600); SetNeed(f, b, NeedChannel.Social, 600);
                Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), 0, PrimitiveRows.PlaySlot));
                int a0 = NeedOf(f, a, NeedChannel.Social), b0 = NeedOf(f, b, NeedChannel.Social);
                Assert.AreEqual(MotorStatus.Accepted, Use(f, b, T(TargetKind.Self, 0), 0, PrimitiveRows.PlaySlot));
                int company = f.S.Tuning.Unification.D26.CompanyPerDay * 60 / 1200; // company relief over the 60 ticks of b's play (a is awake beside b)
                Assert.AreEqual(b0 - f.S.Tuning.Unification.UN3.PlaySocialRelief - company, NeedOf(f, b, NeedChannel.Social), 15, "the later player (rise over 60 ticks at most 15)");
                Assert.AreEqual(a0 - mutual - company, NeedOf(f, a, NeedChannel.Social), 15, mutual > 0 ? "the earlier player shares it" : "off: the earlier player gets nothing");
            }
        }

        [Test]
        public void BareRest_RelievesComfort150_OnSoftGroundOnly_OffIsDisabled()
        {
            var f = World();
            var a = f.Person(0);
            Arrange(f, a, NodeOn(f, t => t == Terrain.Fields || t == Terrain.Meadow || t == Terrain.Forest || t == Terrain.Pasture || t == Terrain.Hills), 0);
            SetNeed(f, a, NeedChannel.Comfort, 700);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Self, 0), 0, PrimitiveRows.RestSlot));
            Assert.That(NeedOf(f, a, NeedChannel.Comfort), Is.InRange(550, 560), "150 relieved (plus the rise over 60 ticks)");
            Arrange(f, a, NodeOn(f, t => t == Terrain.Mountain), 0);
            Assert.AreEqual(MotorStatus.BadSite, Use(f, a, T(TargetKind.Self, 0), 0, PrimitiveRows.RestSlot), "no soft ground on a mountain");
            var g = World(d => d.BareRows = 0);
            var b = g.Person(0);
            Arrange(g, b, NodeOn(g, t => t == Terrain.Fields || t == Terrain.Meadow || t == Terrain.Forest), 0);
            Assert.AreEqual(MotorStatus.Disabled, Use(g, b, T(TargetKind.Self, 0), 0, PrimitiveRows.RestSlot));
        }

        [Test]
        public void BareRows_AreLateFrozenRows_AndHeuristicMeansOfFunAndComfort()
        {
            var book = InteractionBook.Default;
            var frozen = Enumerable.Range(0, book.RowCount).Where(i => PrimitiveRows.Is(book.Row(i))).Select(book.FrozenIndex).OrderBy(x => x).ToList();
            CollectionAssert.AreEqual(new[] { book.RowCount - 2, book.RowCount - 1 }, frozen, "numbered after every other row (no existing frozen number moves)");
            var m = new CatalogueMeans();
            Assert.IsTrue(m.ByNeed[(int)NeedChannel.Fun].Any(x => ReferenceEquals(x.Row, PrimitiveRows.BarePlay) && x.Kind == TargetKind.Self && x.Source == Ware.None));
            Assert.IsTrue(m.ByNeed[(int)NeedChannel.Comfort].Any(x => ReferenceEquals(x.Row, PrimitiveRows.BareRest) && x.Amount == 150));
        }

        // ---------------- passive reliefs ----------------

        /// <summary>The change of one need over <paramref name="ticks"/> with the mechanism on minus with it off (the same world otherwise).</summary>
        static int Relief(Action<D26Tuning> off, Action<PrimitiveFixture, Npc> setup, NeedChannel ch, int ticks, int start)
        {
            int[] delta = new int[2];
            for (int k = 0; k < 2; k++)
            {
                var f = World(k == 0 ? null : off);
                var a = f.Person(0);
                setup(f, a);
                SetNeed(f, a, ch, start);
                for (int t = 0; t < ticks; t++) { f.Step(1); if (!a.Action.Asleep) HoldAwake(f); }
                delta[k] = NeedOf(f, a, ch) - start;
            }
            return delta[0] - delta[1];
        }

        [Test]
        public void Company_RelievesSocial_PerDayRate_AloneNothing()
        {
            // 240 ticks = 12 scans of 20 ticks at 300/day = 5 points each
            int with = Relief(d => d.CompanyPerDay = 0, (f, a) => Arrange(f, a, NodeOn(f, t => t != Terrain.Desert), 1), NeedChannel.Social, 240, 600);
            Assert.AreEqual(-60, with);
            int alone = Relief(d => d.CompanyPerDay = 0, (f, a) => Arrange(f, a, NodeOn(f, t => t != Terrain.Desert), 0), NeedChannel.Social, 240, 600);
            Assert.AreEqual(0, alone);
        }

        [Test]
        public void SleepOnSoftGround_RelievesComfort_NotOnAMountain()
        {
            void Sleep(PrimitiveFixture f, Npc a, Func<Terrain, bool> ok)
            {
                Arrange(f, a, NodeOn(f, ok), 0);
                a.Drives[Drive.Fatigue] = 700000;
                Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Sleep, a)));
                Assert.IsTrue(a.Action.Asleep);
            }
            // 240 ticks = 12 scans at 360/day = 6 points each
            Assert.AreEqual(-72, Relief(d => d.SleepComfortPerDay = 0, (f, a) => Sleep(f, a, t => t == Terrain.Fields || t == Terrain.Meadow || t == Terrain.Forest), NeedChannel.Comfort, 240, 600));
            Assert.AreEqual(0, Relief(d => d.SleepComfortPerDay = 0, (f, a) => Sleep(f, a, t => t == Terrain.Mountain), NeedChannel.Comfort, 240, 600));
        }

        [Test]
        public void Room_RisesInACrowd_FallsInOpenSpace()
        {
            Action<D26Tuning> off = d => { d.CrowdRoomPerDay = 0; d.OpenRoomFallPerDay = 0; };
            // three others within 1 node: +10 per scan (600/day); alone: -5 per scan (300/day)
            Assert.AreEqual(120, Relief(off, (f, a) => Arrange(f, a, NodeOn(f, t => t != Terrain.Desert), 3), NeedChannel.Room, 240, 400));
            Assert.AreEqual(-60, Relief(off, (f, a) => Arrange(f, a, NodeOn(f, t => t != Terrain.Desert), 2), NeedChannel.Room, 240, 400));
        }

        [Test]
        public void NightCold_ForestCoverAndHuddling_SlowTheRise_AndStopExposure()
        {
            // (cold rise over the night window, health change) for a body on a terrain with n others beside it
            (int rise, int health) Night(Action<D26Tuning> d26, Func<Terrain, bool> ok, int near)
            {
                var f = World(d26);
                var a = f.Person(0);
                var cal = SimCalendar.Of(f.S);
                while (PopulationSystem.TimeOf(cal, f.S.Tick) != TimeOfDay.Night) f.Step(1);
                Arrange(f, a, NodeOn(f, ok), near);
                HoldAwake(f);
                a.Drives[Drive.Cold] = 810000; // in the pain band: exposure applies in the open (30 ticks in the open stay below the cap)
                int c0 = a.Drives[Drive.Cold], h0 = a.Health;
                for (int t = 0; t < 30; t++) { f.Step(1); HoldAwake(f); }
                Assert.AreEqual(TimeOfDay.Night, PopulationSystem.TimeOf(cal, f.S.Tick));
                return (a.Drives[Drive.Cold] - c0, a.Health - h0);
            }
            Func<Terrain, bool> meadow = t => t == Terrain.Fields || t == Terrain.Meadow || t == Terrain.Pasture || t == Terrain.Hills;
            Func<Terrain, bool> forest = t => t == Terrain.Forest;
            Action<D26Tuning> off = d => { d.NaturalShelterPermille = 0; d.HuddlePermille = 0; };
            var open = Night(null, meadow, 0);
            var openOff = Night(off, meadow, 0);
            Assert.AreEqual(openOff.rise, open.rise, "alone in the open: no cover");
            Assert.Less(open.health, 0, "exposure in the open");
            var wood = Night(null, forest, 0);
            Assert.AreEqual(open.rise / 2, wood.rise, 60, "forest canopy halves the rise (500 permille)");
            Assert.GreaterOrEqual(wood.health, 0, "cover 500: no exposure");
            var woodOff = Night(off, forest, 0);
            Assert.AreEqual(open.rise, woodOff.rise, "off: the forest covers nothing");
            Assert.Less(woodOff.health, 0);
            var huddle = Night(null, meadow, 3);
            Assert.AreEqual(open.rise * 4 / 10, huddle.rise, 60, "three beside it: 600 permille");
            Assert.GreaterOrEqual(huddle.health, 0);
        }
    }
}
