using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim.Divinity;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using UBuilding = God.Sim.Unified.Building;

namespace God.Sim.Tests
{
    /// <summary>
    /// UN0 (contracts 23, UN0 spec 13): the unification foundation. The switch and its JSON, the state slot and hash part, the
    /// install gates and the person-tick site, physical goods without title, origins, the invariants U-C1..U-C6 with mutations, the
    /// id surfaces and hash layouts, the schemas, the effect registry, the telemetry ranges, save null-acceptance and round trip,
    /// and the Primitive control seam. OWNER: UN0.
    /// </summary>
    public class UN0FoundationTests
    {
        internal static GodSim Game(ulong seed, bool unified, int divinity = 0, Action<SimTuning> tune = null, int npcs = 3)
        {
            var t = new SimTuning();
            t.Divinity.Enabled = divinity;
            if (unified) t.Unification.Enabled = 1;
            tune?.Invoke(t);
            var setup = new GameSetup(seed, GameSetup.NoHuman, 2) { Population = true, StartNpcsPerFaction = npcs, Victory = VictorySpec.SandboxOnly() };
            return GodSim.Create(setup, t);
        }

        private static List<Npc> People(GodState s) => s.Population.Npcs.Where(Bodies.IsLivingPerson).ToList();

        /// <summary>Drops everything a person carries (the founder pack) so a fixture has room (carry weight 6).</summary>
        private static void Free(GodState s, Npc n)
        {
            for (int i = 0; i < n.Carry.Length; i++)
                if (!n.Carry[i].Empty) Assert.IsTrue(Goods.Move(s, null, Holder.Carry(n.Id), n.Carry[i].Id, n.Carry[i].Count, Holder.Ground(n.Node), MoveReason.Drop, n.Id).Ok);
        }

        // ---------------------------------------------------------------- the switch (23.1)

        [Test]
        public void Switch_OmittedWhenDefault_PathsSettable()
        {
            var t = new SimTuning();
            string json = t.ToJson();
            Assert.IsFalse(json.Contains("Unification"), "a default unified block is not written");
            Assert.IsTrue(t.TrySet("Unification.Enabled", 0, out var err), err);
            Assert.AreEqual(json, t.ToJson(), "Enabled = 0 is the default: the tuning JSON (and the core part) is unchanged");
            foreach (var p in new[] { "Unification.World", "Unification.Interactions", "Unification.Construction", "Unification.Exchange", "Unification.Conflict",
                "Unification.Needs.ActiveMask", "Unification.Brain.Kind", "Unification.Brain.Artifact", "Unification.Brain.Planning", "Unification.Settlements",
                "Unification.Roads", "Unification.Groups", "Unification.Board.Radius", "Unification.Board.SeaRing", "Unification.Start.Tribes",
                "Unification.Start.Adults", "Unification.Start.Children", "Unification.Start.SettlementsPerTribe" })
                Assert.IsTrue(t.TryGet(p, out _), p);
            Assert.IsTrue(t.TryGet("Unification.Needs.ActiveMask", out long mask)); Assert.AreEqual(0xFFF, mask);
            Assert.IsTrue(t.TryGet("Unification.Board.Radius", out long r)); Assert.AreEqual(4, r);
            Assert.IsTrue(t.TryGet("Unification.Start.Adults", out long a)); Assert.AreEqual(7, a);
            Assert.IsTrue(t.TryGet("Unification.Start.Children", out long c)); Assert.AreEqual(5, c);
            Assert.IsTrue(t.TrySet("Unification.Enabled", 1, out err), err);
            Assert.IsTrue(t.ToJson().Contains("\"Unification\":{\"Enabled\":1"), "written once changed");
            Assert.AreEqual(1, t.Clone().Unification.Enabled, "survives the save format");
        }

        [Test]
        public void Off_NoState_NoPart()
        {
            var sim = Game(1, false);
            var s = sim.State;
            Assert.IsNull(s.Unification);
            Assert.IsFalse(Unified.Unified.On(s));
            Assert.IsFalse(GodSim.PartNamesOf(s).Contains("unification"));
            Assert.AreEqual(GodSim.PartNamesOf(s).Length, sim.StateHashParts().Length);
            Assert.IsFalse(SaveFile.From(sim).ToJson().Contains("\"Unification\""), "a legacy save has no unified slot");
        }

        [Test]
        public void On_StatePartAndRecords()
        {
            var sim = Game(2, true, tune: t => { t.Civ.Enabled = 1; t.Orgs.Enabled = 1; });
            var s = sim.State;
            Assert.IsNotNull(s.Unification);
            Assert.IsTrue(Unified.Unified.On(s));
            var names = GodSim.PartNamesOf(s);
            Assert.AreEqual("unification", names[names.Length - 1], "after divine (and every other part)");
            Assert.AreEqual(names.Length, sim.StateHashParts().Length);
            Assert.IsNull(s.Civ, "no Civ state in a unified game"); Assert.IsNull(s.Organisations, "no Orgs state in a unified game");
            foreach (var n in People(s)) Assert.IsNotNull(s.Unification.PersonOf(n.Id), "a unified record for person " + n.Id);
            Assert.Throws<ArgumentOutOfRangeException>(() => GodSim.Create(new GameSetup(3), new SimTuning { Unification = { Enabled = 1 } }), "a unified game needs a population");
        }

        // ---------------------------------------------------------------- install gates and the person tick (23.3)

        private static string[] SystemNames(GodSim sim) => sim.Systems.Select(x => x.GetType().Name).ToArray();

        [Test]
        public void Unified_InstallGate()
        {
            string[] legacyOnly = { "DiceSystem", "EconomySystem", "MilitarySystem", "TradeSystem", "FactionSystem", "EstateSystem", "CivSystem", "OrganisationSystem" };
            var off = SystemNames(Game(4, false, divinity: 1, tune: t => { t.Civ.Enabled = 1; t.Orgs.Enabled = 1; }));
            foreach (var n in legacyOnly) CollectionAssert.Contains(off, n, "legacy installs " + n);
            CollectionAssert.DoesNotContain(off, "UnifiedSystem");
            var on = SystemNames(Game(4, true, divinity: 1, tune: t => { t.Civ.Enabled = 1; t.Orgs.Enabled = 1; }));
            foreach (var n in legacyOnly) CollectionAssert.DoesNotContain(on, n, "unified skips " + n);
            foreach (var n in new[] { "PopulationSystem", "LifeCycleSystem", "SocialSystem", "DivinitySystem", "MiraclesSystem", "UnifiedSystem" }) CollectionAssert.Contains(on, n, "unified keeps " + n);
            // a loaded unified game installs the same
            var sim = Game(4, true, divinity: 1);
            var loaded = SaveFile.FromJson(SaveFile.From(sim).ToJson()).ToSim();
            CollectionAssert.AreEqual(SystemNames(sim), SystemNames(loaded));
        }

        [Test]
        public void Unified_PersonTickSite_ReplacesThinkAndAct()
        {
            var off = Game(5, false); off.Step(300);
            Assert.Greater(off.State.Population.Stats.Decisions, 0, "the legacy path decides");
            var on = Game(5, true, 0, t => t.Unification.UN6.Decide = 0); on.Step(300); // the legacy path only: no brain decides (a brain's SLEEP sets Verb.Sleep, UN2)
            Assert.AreEqual(0, on.State.Population.Stats.Decisions, "Thinker.Think never runs in a unified game");
            foreach (var n in People(on.State)) { Assert.AreEqual(0, n.Action.Verb, "no legacy verb starts"); Assert.AreEqual(0, n.Mind.DayDecisions); }
            Assert.Less(on.State.Population.Npcs.First(Bodies.IsPerson).Drives[God.Sim.Learning.Drive.Hunger], 1000001, "Body() still runs");
            Assert.Greater(on.State.Population.Npcs.First(Bodies.IsPerson).Drives[God.Sim.Learning.Drive.Hunger], 0, "Body() still runs: hunger rises");
        }

        // ---------------------------------------------------------------- physical goods without title (23.4)

        [Test]
        public void Unified_GoodsNoTitle()
        {
            var sim = Game(6, true);
            var s = sim.State; var ev = new EventBuffer();
            var ppl = People(s); var a = ppl[0]; var b = ppl[1];
            b.Node = a.Node; Free(s, a); Free(s, b);
            long reward0 = a.Mind.Store.RewardSumDay + a.Mind.Store.PunishSumDay;
            int lot = Goods.Produce(s, ev, Holder.Carry(a.Id), Ware.Log, 1, -1, 0, Owner.Npc(a.Id), ProduceReason.HandGathered, a.Id, 0);
            Assert.Greater(lot, 0);
            Assert.IsTrue(Find(s, lot, out var l)); Assert.IsTrue(l.Owner.IsNone, "the owner argument is ignored");
            Assert.AreEqual(reward0, a.Mind.Store.RewardSumDay + a.Mind.Store.PunishSumDay, "PayProduce pays nothing");
            foreach (OwnerRule rule in Enum.GetValues(typeof(OwnerRule)))
            {
                var r1 = Goods.Move(s, ev, Holder.Carry(a.Id), lot, 1, Holder.Ground(a.Node), MoveReason.Drop, a.Id, rule, Owner.Npc(a.Id));
                Assert.IsTrue(r1.Ok, rule + " " + r1.Status);
                var r2 = Goods.Move(s, ev, Holder.Ground(a.Node), r1.IntoLot, 1, Holder.Carry(b.Id), MoveReason.PickUp, b.Id, rule, Owner.Npc(b.Id));
                Assert.IsTrue(r2.Ok, rule + " " + r2.Status);
                Assert.IsTrue(r2.After.IsNone && r2.Before.IsNone, rule + ": no owner before or after");
                var r3 = Goods.Move(s, ev, Holder.Carry(b.Id), r2.IntoLot, 1, Holder.Carry(a.Id), MoveReason.HandOver, b.Id, rule, Owner.Npc(a.Id));
                Assert.IsTrue(r3.Ok, rule + " " + r3.Status);
                lot = r3.IntoLot;
            }
            Assert.IsFalse(Goods.SetOwner(s, ev, Holder.Carry(a.Id), lot, Owner.Npc(b.Id), OwnershipBasis.Gift, 0), "SetOwner refuses");
            int bin = Goods.NewBin(s, BinKind.Storage, Owner.Household(1), a.Node, 0);
            Assert.IsTrue(Goods.BinById(s.Population, bin).Owner.IsNone, "a unified bin has no owner");
            Assert.AreEqual(reward0, a.Mind.Store.RewardSumDay + a.Mind.Store.PunishSumDay, "no reward from any move");
            Assert.AreEqual(0, b.Mind.Store.RewardSumDay + b.Mind.Store.PunishSumDay, "no reward to the receiver");
            // death spill: goods stay where the body lies; no estate, no title
            PopulationModule.Kill(s, ev, a, DeathCause.Violence);
            Assert.IsTrue(a.Carry.All(x => x.Empty));
            Assert.IsTrue(s.Population.Lots.Any(g => g.Node == a.Node && g.Lot.Ware == Ware.Log && g.Lot.Owner.IsNone));
            Assert.IsTrue(s.Households == null || s.Households.Estates.Count == 0, "no estate opened");
            AssertNoTitleEvents(ev.Items);
            Assert.IsEmpty(SimInvariants.Check(s), "invariants after the moves and the death");
        }

        internal static void AssertNoTitleEvents(IEnumerable<SimEvent> events)
        {
            foreach (var e in events)
            {
                Assert.IsFalse(e is OwnershipChanged, "OwnershipChanged emitted");
                Assert.IsFalse(e is God.Sim.Civ.TheftCommitted, "TheftCommitted emitted");
                Assert.IsFalse(e is God.Sim.Civ.UseRightGranted, "UseRightGranted emitted");
                Assert.IsFalse(e is God.Sim.Population.Households.EstateTransfer, "EstateTransfer emitted");
                Assert.IsFalse(e is God.Sim.Population.Households.EstateOpened, "EstateOpened emitted");
                if (e is ItemMoved m) Assert.IsTrue(m.OwnerBeforeKind == OwnerKind.None && m.OwnerAfterKind == OwnerKind.None, "ItemMoved with an owner");
                if (e is Produced p) Assert.AreEqual(OwnerKind.None, p.OwnerKind, "Produced with an owner");
            }
        }

        private static bool Find(GodState s, int lot, out ItemLot l)
        {
            foreach (var n in s.Population.Npcs) foreach (var x in n.Carry) if (!x.Empty && x.Id == lot) { l = x; return true; }
            foreach (var g in s.Population.Lots) if (g.Lot.Id == lot) { l = g.Lot; return true; }
            foreach (var b in s.Population.Bins) foreach (var x in b.Lots) if (x.Id == lot) { l = x; return true; }
            l = default; return false;
        }

        [Test]
        public void Legacy_GoodsKeepTitle()
        {
            // the same calls in a legacy game still re-own (the unified branch is not taken)
            var sim = Game(6, false);
            var s = sim.State; var ev = new EventBuffer();
            var a = People(s)[0]; Free(s, a);
            int lot = Goods.Produce(s, ev, Holder.Carry(a.Id), Ware.Log, 1, -1, 0, Owner.Npc(a.Id), ProduceReason.HandGathered, a.Id, 0);
            Assert.IsTrue(Find(s, lot, out var l)); Assert.AreEqual(Owner.Npc(a.Id), l.Owner);
            Assert.IsTrue(Goods.SetOwner(s, ev, Holder.Carry(a.Id), lot, Owner.None, OwnershipBasis.Abandoned, 0));
            Assert.IsTrue(ev.Items.Any(e => e is OwnershipChanged));
        }

        [Test]
        public void Unified_MergePolicy()
        {
            var sim = Game(7, true);
            var s = sim.State; var ev = new EventBuffer();
            var ppl = People(s); var a = ppl[0]; var b = ppl[1]; Free(s, a);
            int node = a.Node;
            int l1 = Goods.Produce(s, ev, Holder.Ground(node), Ware.Stone, 1, -1, 0, Owner.None, ProduceReason.Placed, a.Id, 0);
            s.Tick += 5;
            int l2 = Goods.Produce(s, ev, Holder.Ground(node), Ware.Stone, 2, -1, 0, Owner.None, ProduceReason.Placed, b.Id, 0);
            Assert.AreEqual(l1, l2, "equal ware, spoil day and uses merge whatever the provenance");
            Assert.IsTrue(UnifiedGoods.OriginOf(s, l1, out var o)); Assert.IsTrue(o.Mixed); Assert.AreEqual(s.Tick - 5, o.Tick, "the earliest tick");
            int s1 = Goods.Produce(s, ev, Holder.Ground(node), Ware.Stool, 1, -1, 0, Owner.None, ProduceReason.Placed, a.Id, 0);
            int s2 = Goods.Produce(s, ev, Holder.Ground(node), Ware.Stool, 1, -1, 0, Owner.None, ProduceReason.Placed, a.Id, 0);
            Assert.AreNotEqual(s1, s2, "a unique ware never merges");
            int f1 = Goods.Produce(s, ev, Holder.Carry(a.Id), Ware.Berries, 1, 10, 0, Owner.None, ProduceReason.Foraged, a.Id, 0);
            int f2 = Goods.Produce(s, ev, Holder.Carry(a.Id), Ware.Berries, 1, 11, 0, Owner.None, ProduceReason.Foraged, a.Id, 0);
            Assert.AreNotEqual(f1, f2, "different spoil days do not merge in unified mode");
            int f3 = Goods.Produce(s, ev, Holder.Carry(a.Id), Ware.Berries, 1, 10, 0, Owner.Npc(b.Id), ProduceReason.Foraged, b.Id, 0);
            Assert.AreEqual(f1, f3, "same spoil day merges (owner and producer ignored)");
            Assert.IsEmpty(SimInvariants.Check(s));
        }

        [Test]
        public void Unified_Goods_PhysicalOnly()
        {
            var sim = Game(8, true);
            var s = sim.State; var ev = new EventBuffer();
            var a = People(s)[0]; Free(s, a);
            int bin = Goods.NewBin(s, BinKind.Storage, Owner.None, a.Node, 4);
            var b = Goods.BinById(s.Population, bin);
            int lot = Goods.Produce(s, ev, Holder.Bin(bin), Ware.Log, 1, -1, 0, Owner.None, ProduceReason.Placed, 0, 0);
            foreach (var legacy in new[] { Owner.Household(1), new Owner(OwnerKind.Org, 2), Owner.Estate(a.Id) })
            {
                b.Owner = legacy; // a fixture writes the legacy fields directly
                for (int i = 0; i < b.Lots.Count; i++) { var x = b.Lots[i]; x.Owner = legacy; b.Lots[i] = x; }
                Assert.AreEqual(MoveStatus.NotEnough, Goods.Move(s, ev, Holder.Bin(bin), lot, 5, Holder.Carry(a.Id), MoveReason.Withdraw, a.Id).Status);
                var r = Goods.Move(s, ev, Holder.Bin(bin), lot, 1, Holder.Carry(a.Id), MoveReason.Withdraw, a.Id);
                Assert.IsTrue(r.Ok, legacy + ": anyone in reach may take, whatever the legacy owner: " + r.Status);
                Assert.IsTrue(r.After.IsNone);
                var back = Goods.Move(s, ev, Holder.Carry(a.Id), r.IntoLot, 1, Holder.Bin(bin), MoveReason.Deposit, a.Id);
                Assert.IsTrue(back.Ok, back.Status.ToString());
                lot = back.IntoLot;
            }
            b.Owner = Owner.None; for (int i = 0; i < b.Lots.Count; i++) { var x = b.Lots[i]; x.Owner = Owner.None; b.Lots[i] = x; }
            // physical refusals stay: full bin, out of reach
            Goods.Produce(s, ev, Holder.Carry(a.Id), Ware.Log, 1, -1, 0, Owner.None, ProduceReason.Placed, a.Id, 0);
            var carried = a.Carry.First(x => !x.Empty && x.Ware == Ware.Log);
            Assert.AreEqual(MoveStatus.NoRoom, Goods.Move(s, ev, Holder.Carry(a.Id), carried.Id, 1, Holder.Bin(bin), MoveReason.Deposit, a.Id).Status, "a full bin refuses (cap 4, one log of weight 4 in it)");
            b.Node = FarNode(s, a.Node);
            Assert.AreEqual(MoveStatus.OutOfReach, Goods.Move(s, ev, Holder.Bin(bin), lot, 1, Holder.Carry(a.Id), MoveReason.Withdraw, a.Id).Status);
        }

        private static int FarNode(GodState s, int from)
        {
            var g = s.Territory.Grid;
            for (int v = 0; v < g.Count; v++) if (g.Distance(from, v) > 4) return v;
            throw new InvalidOperationException("no far node");
        }

        [Test]
        public void Unified_Origins()
        {
            var sim = Game(9, true);
            var s = sim.State; var ev = new EventBuffer();
            var a = People(s)[0]; Free(s, a);
            int n0 = s.Unification.Origins.Count;
            int lot = Goods.Produce(s, ev, Holder.Carry(a.Id), Ware.Herbs, 3, -1, 0, Owner.None, ProduceReason.Collected, a.Id, 77);
            Assert.AreEqual(n0 + 1, s.Unification.Origins.Count);
            Assert.IsTrue(UnifiedGoods.OriginOf(s, lot, out var o));
            Assert.AreEqual(a.Id, o.Producer); Assert.AreEqual((byte)ProduceReason.Collected, o.Reason); Assert.AreEqual(77, o.SourceId); Assert.IsFalse(o.Mixed);
            UnifiedGoods.SetSource(s, lot, OriginSource.RawNode, 5);
            Assert.IsTrue(UnifiedGoods.OriginOf(s, lot, out o)); Assert.AreEqual(OriginSource.RawNode, o.SourceKind); Assert.AreEqual(5, o.SourceId);
            ulong h0 = sim.StateHash();
            var r = Goods.Move(s, ev, Holder.Carry(a.Id), lot, 1, Holder.Ground(a.Node), MoveReason.Drop, a.Id);
            Assert.AreNotEqual(lot, r.Lot, "a split");
            Assert.IsTrue(UnifiedGoods.OriginOf(s, r.IntoLot, out var o2)); Assert.AreEqual(a.Id, o2.Producer, "the split part keeps the origin");
            Assert.AreNotEqual(h0, sim.StateHash(), "origins are hashed");
            Assert.IsTrue(Goods.Consume(s, ev, Holder.Carry(a.Id), lot, 2, ConsumeReason.ProcessInput, a.Id));
            Assert.IsFalse(UnifiedGoods.OriginOf(s, lot, out _), "removed when the lot ends");
            var ids = s.Unification.Origins.Select(x => x.Lot).ToList();
            CollectionAssert.AreEqual(ids.OrderBy(x => x).ToList(), ids, "sorted by lot id");
            Assert.IsEmpty(SimInvariants.Check(s));
        }

        // ---------------------------------------------------------------- invariants (23.11)

        [Test]
        public void Unified_Invariants_UC1_UC6()
        {
            var sim = Game(10, true);
            var s = sim.State;
            for (int i = 0; i < 4; i++) { sim.Step(600); Assert.IsEmpty(SimInvariants.Check(s), "stub run, tick " + s.Tick); }
            var a = People(s)[0];
            var ev = new EventBuffer(); Free(s, a);
            int lot = Goods.Produce(s, ev, Holder.Carry(a.Id), Ware.Stone, 1, -1, 0, Owner.None, ProduceReason.Collected, a.Id, 0);
            Assert.IsEmpty(SimInvariants.Check(s));
            int slot = Array.FindIndex(a.Carry, x => x.Id == lot);
            // (a) a lot deleted without an event
            var keep = a.Carry[slot]; a.Carry[slot] = default;
            Assert.IsTrue(SimInvariants.Check(s).Any(x => x.StartsWith("U-C4")), "a vanished lot");
            a.Carry[slot] = keep;
            // (b) an owner
            var owned = keep; owned.Owner = Owner.Npc(a.Id); a.Carry[slot] = owned;
            Assert.IsTrue(SimInvariants.Check(s).Any(x => x.StartsWith("U-C5")), "an owner");
            a.Carry[slot] = keep;
            Assert.IsEmpty(SimInvariants.Check(s));
            // (c) an over-full bin
            int bin = Goods.NewBin(s, BinKind.Storage, Owner.None, a.Node, 4);
            Goods.Produce(s, ev, Holder.Bin(bin), Ware.Stone, 1, -1, 0, Owner.None, ProduceReason.Placed, 0, 0);
            var bb = Goods.BinById(s.Population, bin); bb.WeightCap = 2;
            Assert.IsTrue(SimInvariants.Check(s).Any(x => x.StartsWith("C5")), "an over-full bin");
            bb.WeightCap = 4;
            // (d) a dead holder still holding
            a.Alive = false; a.DiedTick = s.Tick; a.DeathCause = DeathCause.Violence; s.Population.Stats.Deaths++; s.Population.Stats.DeathsByCause[(int)DeathCause.Violence]++;
            Assert.IsTrue(SimInvariants.Check(s).Any(x => x.Contains("still carries")), "a dead holder");
            a.Alive = true; a.DeathCause = DeathCause.None; s.Population.Stats.Deaths--; s.Population.Stats.DeathsByCause[(int)DeathCause.Violence]--;
            Assert.IsEmpty(SimInvariants.Check(s));
            // (e) an over-full site bin
            int siteBin = Goods.NewBin(s, BinKind.Site, Owner.None, a.Node, 4);
            s.Unification.Sites.Add(new ConstructionSite { Id = s.Unification.NextSiteId++, Node = a.Node, Bin = siteBin });
            Assert.IsEmpty(SimInvariants.Check(s));
            Goods.Produce(s, ev, Holder.Bin(siteBin), Ware.Stone, 1, -1, 0, Owner.None, ProduceReason.Placed, 0, 0);
            Goods.BinById(s.Population, siteBin).WeightCap = 2;
            Assert.IsTrue(SimInvariants.Check(s).Any(x => x.StartsWith("U-C6")), "an over-full site");
            Goods.BinById(s.Population, siteBin).WeightCap = 4;
            // (f) an expired reservation left open
            // UN3b hunk (flagged): the reservation is opened through UN3b's API at a storing building (its invariants check room and the id list)
            var rb = Buildings.Create(s, null, 2005, 1, a.Node, 0, 0, null, s.Tick);
            Reservations.Open(s, null, rb.Id, a.Id, 1);
            Assert.IsEmpty(SimInvariants.Check(s));
            var rv = s.Unification.Reservations[0]; rv.Expires = s.Tick - 1; s.Unification.Reservations[0] = rv;
            Assert.IsTrue(SimInvariants.Check(s).Any(x => x.StartsWith("U-C6")), "an expired reservation");
            rv.Expires = long.MaxValue; s.Unification.Reservations[0] = rv;
            // (g) a site's contents against its own level's row (levels count from 1, as Sites.LevelOf reads them): an upgrade
            // site to level 2 of BLD-005 may hold exactly row 1's materials; one unit more, or a ware the row does not ask for, breaks U-C6
            var lv2 = Catalogue.Building(2005).Levels[1];
            int upBin = Goods.NewBin(s, BinKind.Site, Owner.None, a.Node, 4);
            Goods.BinById(s.Population, upBin).WeightCap = 0;
            s.Unification.Sites.Add(new ConstructionSite { Id = s.Unification.NextSiteId++, Node = a.Node, Bin = upBin, Design = 2005, Level = 2 });
            foreach (var m in lv2.Materials) Goods.Produce(s, ev, Holder.Bin(upBin), m.Ware, m.Count, -1, 0, Owner.None, ProduceReason.Placed, 0, 0);
            Assert.Greater(lv2.Materials.Count, 0);
            Assert.IsFalse(SimInvariants.Check(s).Any(x => x.StartsWith("U-C6")), "a level-2 site holding exactly its row: " + string.Join(" | ", SimInvariants.Check(s)));
            Goods.Produce(s, ev, Holder.Bin(upBin), lv2.Materials[0].Ware, 1, -1, 0, Owner.None, ProduceReason.Placed, 0, 0);
            Assert.IsTrue(SimInvariants.Check(s).Any(x => x.StartsWith("U-C6") && x.Contains("holds")), "one unit over its row");
        }

        // ---------------------------------------------------------------- ids and hash layouts (23.4, 23.14)

        [Test]
        public void Wares_LayoutNeutral()
        {
            Assert.AreEqual(1024, Wares.PersonalCount); Assert.AreEqual(160, Wares.UN0PersonalCount); Assert.AreEqual(32, Wares.LegacyPersonalCount); Assert.AreEqual(40, Wares.F1PersonalCount); Assert.AreEqual(28, Wares.Count);
            Assert.AreEqual(1, (int)Ware.Log); Assert.AreEqual(20, (int)Ware.Axe); Assert.AreEqual(27, (int)Ware.LightArmour); Assert.AreEqual(31, (int)Ware.Nightshade); Assert.AreEqual(32, (int)Ware.Herbs);
            Assert.AreEqual(72, (int)Ware.Mushroom); Assert.AreEqual(79, (int)Ware.Sheep); Assert.AreEqual(93, (int)Ware.SleepingMat);
            Assert.IsFalse(Enum.GetValues(typeof(Ware)).Cast<int>().Any(w => w >= 33 && w <= 71), "33-71 stay free (industry 40-71)");
            var unique = new[] { Ware.Axe, Ware.Sheep, Ware.Bed, Ware.Stool, Ware.Bench, Ware.Toy, Ware.CarvedOrnament, Ware.StorageChest, Ware.Cradle, Ware.Latrine, Ware.StoneHammer, Ware.SleepingMat, Ware.StonePick, Ware.PaintingEasel, Ware.HideBall, Ware.Drum, Ware.CleaningCloth, Ware.MemorialStone, Ware.WallArt, Ware.TargetGame, Ware.StoryCircle, Ware.WastePit, Ware.DrinkCounter, Ware.Hoop, Ware.TallyToken, Ware.RecordRack, Ware.StrategyBoard, Ware.WorkSurface, Ware.JumpPlatform, Ware.ModelHut, Ware.WasteBasket, Ware.ClimbingFrame, Ware.MedicineBox, Ware.ToyCart, Ware.NoticeBoard, Ware.CoolChest, Ware.MessageToken, Ware.ToyBox, Ware.FoodStall, Ware.WoodTongs, Ware.BreadPaddle, Ware.GrindingStone, Ware.FellingAxe, Ware.FireTongs, Ware.FishingRod, Ware.Hammer, Ware.HuntingSpear, Ware.KitchenTools, Ware.Pick, Ware.CookingGrate, Ware.FiredPottery, Ware.InfusionPot, Ware.WashBasin, Ware.WaterJug, Ware.Scythe, Ware.Shovel, Ware.Cattle, Ware.WaterFeature, Ware.PottedPlant, Ware.BathingPool, Ware.TrainingStone, Ware.RattleAlarm, Ware.FireWatch, Ware.Ferry, Ware.Ship, Ware.FishBasin, Ware.LiveFish }; // D30 catalogue B: + the two vessels, the fish basin and the living display fish; D30 WP2: + the rattle alarm and the fire warning station; D27 batch C (R131): + the training stone; D27 batch B (R130): + cattle and the three water fixtures; P2-3: + scythe and shovel; P2-2: + the vessels, the basin and the pottery store; P2-4/QW-C (R125): + the made tools; Phase 2 T4: + 17 furniture, toys and tokens; Phase 2 T2: + memorial stone, wall art, target game, story circle, waste pit; E1: + the stone pick; Phase 2 T3: + painting board, hide ball, drum, cleaning cloth
            foreach (Ware w in Enum.GetValues(typeof(Ware)))
            {
                Assert.AreEqual(unique.Contains(w), Wares.IsUnique(w), w.ToString());
                if ((int)w >= 72) { Assert.AreNotEqual("none", Wares.Name(w), w.ToString()); Assert.Less((int)w, Wares.PersonalCount); }
            }
            Assert.AreEqual(10, (int)ProduceReason.Collected); Assert.AreEqual(11, (int)ProduceReason.Drawn); Assert.AreEqual(12, (int)ProduceReason.Excreted);
            Assert.AreEqual(8, (int)ConsumeReason.ProcessInput); Assert.AreEqual(14, (int)ConsumeReason.Drunk); Assert.AreEqual(15, (int)ConsumeReason.Washed);
            Assert.AreEqual(16, GoodsLedger.ProduceReasons); Assert.AreEqual(16, GoodsLedger.ConsumeReasons);
            Assert.AreEqual(7, (int)BinKind.Storage); Assert.AreEqual(12, (int)BinKind.Container);
            Assert.AreEqual(14, (int)MoveReason.Contribute); Assert.AreEqual(18, (int)MoveReason.Grab); Assert.AreEqual(19, (int)MoveReason.Shot); // D30 WP1
            Assert.AreEqual(130, God.Sim.Learning.ObjClass.RawNode); Assert.AreEqual(137, God.Sim.Learning.ObjClass.Road);
            Assert.AreEqual(28, (int)God.Sim.Comms.GestureAct.Claim);
            Assert.AreEqual(5, (int)ControlInputKind.Primitive);
            Assert.AreEqual(1044, CatId.Object(44)); Assert.AreEqual(2012, CatId.Building(12)); Assert.AreEqual("OBJ-044", CatId.Code(1044)); Assert.AreEqual("BLD-012", CatId.Code(2012));
        }

        [Test]
        public void Unification_FoundationOnly_Neutral_LedgerLayout()
        {
            var sim = Game(11, false);
            var s = sim.State; var l = s.Population.Ledger;
            Assert.AreEqual(16 * Wares.PersonalCount, l.Produced.Length);
            ulong h0 = PopulationModule.HashPopulation(s);
            foreach (var (reason, ware) in new[] { (0, 40), (3, 72), (7, 159), (8, 1), (10, 72), (15, 0), (0, 160), (7, 1023), (15, 500) })
            {
                l.Produced[reason * Wares.PersonalCount + ware] = 3;
                Assert.AreNotEqual(h0, PopulationModule.HashPopulation(s), "a non-zero slot (" + reason + ", " + ware + ") enters the part");
                l.Produced[reason * Wares.PersonalCount + ware] = 0;
                Assert.AreEqual(h0, PopulationModule.HashPopulation(s), "all zero again: the old layout exactly");
                l.Consumed[reason * Wares.PersonalCount + ware] = 2;
                Assert.AreNotEqual(h0, PopulationModule.HashPopulation(s));
                l.Consumed[reason * Wares.PersonalCount + ware] = 0;
                Assert.AreEqual(h0, PopulationModule.HashPopulation(s));
            }
            // the miracle ledger keeps its F1 layout too
            var m = new God.Sim.Divinity.MiracleLedger(s.FactionCount);
            var hm = new StateHasher(); m.AddTo(ref hm);
            var legacy = new StateHasher(); legacy.Add((s.FactionCount + 1) * 40); for (int i = 0; i < (s.FactionCount + 1) * 40; i++) { legacy.Add(0); legacy.Add(0); }
            Assert.AreEqual(legacy.Value, hm.Value, "an empty miracle ledger hashes exactly as at 40 wares");
            m.Created[1 * Wares.PersonalCount + 72] = 1;
            var hm2 = new StateHasher(); m.AddTo(ref hm2);
            Assert.AreNotEqual(hm.Value, hm2.Value);
        }

        [Test]
        public void Ledger_WideningNeutral_UnifiedReasons()
        {
            var sim = Game(12, true);
            var s = sim.State; var ev = new EventBuffer();
            var a = People(s)[0]; Free(s, a);
            int lot = Goods.Produce(s, ev, Holder.Carry(a.Id), Ware.Berries, 4, -1, 0, Owner.None, ProduceReason.Collected, a.Id, 0);
            Assert.IsTrue(Goods.Consume(s, ev, Holder.Carry(a.Id), lot, 1, ConsumeReason.ProcessInput, a.Id));
            Assert.IsTrue(Goods.Consume(s, ev, Holder.Carry(a.Id), lot, 1, ConsumeReason.Drunk, a.Id));
            Assert.IsTrue(Goods.Consume(s, ev, Holder.Carry(a.Id), lot, 1, ConsumeReason.Washed, a.Id));
            int w = Goods.Produce(s, ev, Holder.Carry(a.Id), Ware.Waste, 1, -1, 0, Owner.None, ProduceReason.Excreted, a.Id, 0);
            Assert.Greater(w, 0);
            Assert.AreEqual(4, s.Population.Ledger.ProducedBy(ProduceReason.Collected, Ware.Berries));
            Assert.AreEqual(1, s.Population.Ledger.ConsumedBy(ConsumeReason.Washed, Ware.Berries));
            Assert.IsEmpty(SimInvariants.Check(s), "U-C1 over 16 reasons and all wares");
        }

        [Test]
        public void Loaded_WidensF1Ledgers()
        {
            var sim = Game(13, false);
            var s = sim.State;
            var l = s.Population.Ledger;
            l.Produced[2 * Wares.PersonalCount + 1] = 7; l.Consumed[5 * Wares.PersonalCount + 32] = 4;
            ulong h = PopulationModule.HashPopulation(s);
            var p = l.Produced; var c = l.Consumed;
            long[] Narrow(long[] a) { var b = new long[8 * 40]; for (int r = 0; r < 8; r++) for (int w = 0; w < 40; w++) b[r * 40 + w] = a[r * Wares.PersonalCount + w]; return b; }
            l.Produced = Narrow(p); l.Consumed = Narrow(c);
            UnifiedModule.Loaded(s);
            CollectionAssert.AreEqual(p, l.Produced); CollectionAssert.AreEqual(c, l.Consumed);
            Assert.AreEqual(h, PopulationModule.HashPopulation(s));
        }

        // ---------------------------------------------------------------- P2-0 widening to 1024 (P20_WIDEN_DESIGN_V2)

        /// <summary>The pre-P2-0 population ledger hash, exactly as at width 160 (the raw 160-wide index in the UNIF tail).</summary>
        private static ulong LedgerHashAt160(long[] p, long[] c)
        {
            const int Old = 32, F1 = 40, W = 160, R = 8;
            bool Wide160(int i) => i / W >= R || i % W >= F1;
            var h = new StateHasher(); bool extra = false, wide = false;
            for (int r = 0; r < R; r++) for (int w = 0; w < F1; w++) { long v = p[r * W + w]; if (w < Old) h.Add(v); else if (v != 0) extra = true; }
            for (int r = 0; r < R; r++) for (int w = 0; w < F1; w++) { long v = c[r * W + w]; if (w < Old) h.Add(v); else if (v != 0) extra = true; }
            if (extra)
            {
                h.Add(0x48455242);
                for (int r = 0; r < R; r++) for (int w = Old; w < F1; w++) h.Add(p[r * W + w]);
                for (int r = 0; r < R; r++) for (int w = Old; w < F1; w++) h.Add(c[r * W + w]);
            }
            for (int i = 0; i < p.Length && !wide; i++) if (p[i] != 0 && Wide160(i)) wide = true;
            for (int i = 0; i < c.Length && !wide; i++) if (c[i] != 0 && Wide160(i)) wide = true;
            if (wide)
            {
                h.Add(0x554E4946);
                for (int i = 0; i < p.Length; i++) if (p[i] != 0 && Wide160(i)) { h.Add(i); h.Add(p[i]); }
                h.Add(-1);
                for (int i = 0; i < c.Length; i++) if (c[i] != 0 && Wide160(i)) { h.Add(i); h.Add(c[i]); }
            }
            return h.Value;
        }

        /// <summary>The pre-P2-0 miracle ledger hash at width 160.</summary>
        private static ulong MiracleHashAt160(long[] cr, long[] de)
        {
            const int W = 160, F1 = 40;
            int rows = cr.Length / W;
            var h = new StateHasher();
            h.Add(rows * F1);
            for (int g = 0; g < rows; g++) for (int w = 0; w < F1; w++) { h.Add(cr[g * W + w]); h.Add(de[g * W + w]); }
            bool wide = false;
            for (int i = 0; i < cr.Length && !wide; i++) if (i % W >= F1 && (cr[i] != 0 || de[i] != 0)) wide = true;
            if (wide) { h.Add(0x554E4946); for (int i = 0; i < cr.Length; i++) if (i % W >= F1 && (cr[i] != 0 || de[i] != 0)) { h.Add(i); h.Add(cr[i]); h.Add(de[i]); } }
            return h.Value;
        }

        /// <summary>Copies the first 160 columns of a row-major ledger at the current width into a 160-wide one.</summary>
        private static long[] To160(long[] a, int rows)
        {
            var b = new long[rows * 160];
            for (int r = 0; r < rows; r++) for (int w = 0; w < 160; w++) b[r * 160 + w] = a[r * Wares.PersonalCount + w];
            return b;
        }

        [Test]
        public void Ledger_UnifKeyStable()
        {
            const int W = Wares.PersonalCount;
            var l = new GoodsLedger();
            ulong Now() { var h = new StateHasher(); PopulationModule.HashLedger(ref h, l); return h.Value; }
            Assert.AreEqual(LedgerHashAt160(To160(l.Produced, 16), To160(l.Consumed, 16)), Now(), "empty");
            for (int r = 0; r < 16; r++) for (int w = 0; w < 160; w++)
            {
                if ((r * 7 + w) % 13 == 0) l.Produced[r * W + w] = r * 1000 + w + 1;
                if ((r * 5 + w) % 11 == 0) l.Consumed[r * W + w] = r * 300 + w + 2;
            }
            ulong old = LedgerHashAt160(To160(l.Produced, 16), To160(l.Consumed, 16));
            Assert.AreEqual(old, Now(), "every slot below ware 160 (legacy window, HERB block and UNIF tail) hashes as at width 160");
            foreach (var (r, w) in new[] { (0, 160), (3, 255), (7, 1023), (15, 500) })
            {
                l.Produced[r * W + w] = 1;
                Assert.AreNotEqual(old, Now(), "a slot at ware " + w + " enters the hash");
                l.Produced[r * W + w] = 0;
                Assert.AreEqual(old, Now());
            }
            var keys = new HashSet<int>();
            for (int r = 0; r < 16; r++) for (int w = 0; w < Wares.IdLimit; w++)
            {
                int k = PopulationModule.LedgerKey(r, w);
                Assert.IsTrue(keys.Add(k), "LedgerKey is injective: " + r + "," + w);
                if (w < 160) Assert.AreEqual(r * 160 + w, k, "the 160-wide index below ware 160");
            }
        }

        [Test]
        public void Miracle_UnifKeyStable()
        {
            const int W = Wares.PersonalCount;
            var m = new MiracleLedger(2);
            int rows = m.Created.Length / W;
            ulong Now() { var h = new StateHasher(); m.AddTo(ref h); return h.Value; }
            for (int g = 0; g < rows; g++) for (int w = 0; w < 160; w++)
            {
                if ((g * 3 + w) % 7 == 0) m.Created[g * W + w] = g * 100 + w + 1;
                if ((g + w) % 9 == 0) m.Destroyed[g * W + w] = w + 3;
            }
            ulong old = MiracleHashAt160(To160(m.Created, rows), To160(m.Destroyed, rows));
            Assert.AreEqual(old, Now(), "every slot below ware 160 hashes as at width 160");
            m.Created[1 * W + 1023] = 1;
            Assert.AreNotEqual(old, Now());
        }

        [Test]
        public void Loaded_Widens160Ledgers()
        {
            var sim = Game(14, false, divinity: 1);
            var s = sim.State;
            var l = s.Population.Ledger;
            const int W = Wares.PersonalCount;
            l.Produced[2 * W + 1] = 7; l.Produced[9 * W + 72] = 5; l.Produced[15 * W + 142] = 2;
            l.Consumed[5 * W + 32] = 4; l.Consumed[12 * W + 159] = 3; l.Consumed[3 * W + 100] = 1;
            ulong h = PopulationModule.HashPopulation(s);
            var p = (long[])l.Produced.Clone(); var c = (long[])l.Consumed.Clone();
            l.Produced = To160(p, 16); l.Consumed = To160(c, 16);
            Assert.IsNotNull(s.Divinity, "divinity on");
            if (s.Divinity.Miracles == null) s.Divinity.Miracles = new MiracleState(); // created on the first booking (DivineLedger)
            if (s.Divinity.Miracles.Ledger == null) s.Divinity.Miracles.Ledger = new MiracleLedger(s.FactionCount);
            var m = s.Divinity.Miracles.Ledger;
            int rows = m.Created.Length / W;
            Assert.AreEqual(s.FactionCount + 1, rows);
            m.Created[1 * W + 72] = 3; m.Destroyed[0 * W + 5] = 1; m.Created[rows * W - W + 120] = 2;
            var hm = new StateHasher(); m.AddTo(ref hm);
            var mc = (long[])m.Created.Clone(); var md = (long[])m.Destroyed.Clone();
            m.Created = To160(mc, rows); m.Destroyed = To160(md, rows);
            UnifiedModule.Loaded(s);
            CollectionAssert.AreEqual(p, l.Produced); CollectionAssert.AreEqual(c, l.Consumed);
            Assert.AreEqual(h, PopulationModule.HashPopulation(s), "a 16 x 160 save loads to the same hash");
            CollectionAssert.AreEqual(mc, m.Created); CollectionAssert.AreEqual(md, m.Destroyed);
            var hm2 = new StateHasher(); m.AddTo(ref hm2);
            Assert.AreEqual(hm.Value, hm2.Value, "a gods x 160 miracle ledger loads to the same hash");
        }

        [Test]
        public void Loaded_Widen_PicksWidthAndRejectsOthers()
        {
            var f1 = new long[8 * 40]; f1[3 * 40 + 39] = 9;
            var a = UnifiedModule.Widen(f1, 16, Wares.PersonalCount);
            Assert.AreEqual(9, a[3 * Wares.PersonalCount + 39], "8 x 40 (also 2 x 160) is the F1 layout");
            var un0 = new long[16 * 160]; un0[15 * 160 + 159] = 8;
            var b = UnifiedModule.Widen(un0, 16, Wares.PersonalCount);
            Assert.AreEqual(8, b[15 * Wares.PersonalCount + 159]);
            Assert.Throws<InvalidOperationException>(() => UnifiedModule.Widen(new long[4100], 16, Wares.PersonalCount));
        }

        [Test]
        public void Ware_MaxIdRoundTrips()
        {
            foreach (int id in new[] { Wares.PersonalCount - 1, Wares.IdLimit - 1, 255, 256 })
            {
                var w = (Ware)id;
                Assert.AreEqual(w, Miracles.CreateWare(Miracles.PackCreate(w, 9)), "miracle pack " + id);
                Assert.AreEqual(9, Miracles.CreateCount(Miracles.PackCreate(w, 9)));
                Assert.AreEqual(w, CatalogueMeans.WareOfClass(Percept.ClassWareBase + id), "class " + id);
                Assert.AreEqual(id, God.Sim.Comms.Messages.OfWare(w).Id);
                var r1 = new Referent { Kind = ReferentKind.Ware, Ware = (short)id }; var r0 = new Referent { Kind = ReferentKind.Ware, Ware = 0 };
                var h1 = new StateHasher(); r1.AddTo(ref h1); var h0 = new StateHasher(); r0.AddTo(ref h0);
                Assert.AreNotEqual(h0.Value, h1.Value);
            }
            Assert.AreEqual(((int)Ware.Fish << 8) | 5, Miracles.PackCreate(Ware.Fish, 5), "the magnitude of a ware below 256 is unchanged");
            var max = (Ware)(Wares.PersonalCount - 1);
            var l = new GoodsLedger();
            l.Produce(ProduceReason.Collected, max, 3); l.Consume(ConsumeReason.Drunk, max, 2);
            Assert.AreEqual(3, l.ProducedBy(ProduceReason.Collected, max)); Assert.AreEqual(2, l.ConsumedBy(ConsumeReason.Drunk, max));
            var m = new MiracleLedger(2);
            m.Created[2 * Wares.PersonalCount + (int)max] = 4;
            Assert.AreEqual(4, m.CreatedBy(2, max)); Assert.AreEqual(4, m.CreatedOf(max));
            Assert.IsFalse(UnifiedGoods.Led(max));
            Assert.AreEqual(Wares.PersonalCount, new HeuristicPolicy().DisputeStartsByWare.Length);
        }

        [Test]
        public void Wares_FitWidth()
        {
            Assert.AreEqual(1024, Wares.PersonalCount); Assert.AreEqual(12, Wares.IdBits); Assert.AreEqual(4096, Wares.IdLimit);
            Assert.GreaterOrEqual(Wares.IdLimit, Wares.PersonalCount);
            Assert.LessOrEqual(Percept.ClassWareBase + Wares.IdLimit - 1, short.MaxValue, "ware classes fit the Obs short");
            Assert.Greater(Percept.ClassWareBase, CatId.BuildingMax, "ware classes lie above the catalogue ids");
            var blocks = new[] { (Wares.PrehistoricFirst, Wares.PrehistoricLast), (Wares.HistoricalFirst, Wares.HistoricalLast), (Wares.ModernFirst, Wares.ModernLast),
                (Wares.FuturisticFirst, Wares.FuturisticLast), (Wares.ReservedFirst, Wares.ReservedLast) };
            for (int i = 0; i < blocks.Length; i++)
            {
                Assert.LessOrEqual(blocks[i].Item1, blocks[i].Item2);
                if (i > 0) Assert.AreEqual(blocks[i - 1].Item2 + 1, blocks[i].Item1, "era blocks are contiguous");
            }
            Assert.AreEqual(Wares.UnifiedFirst, Wares.PrehistoricFirst); Assert.AreEqual(Wares.UnifiedLast, Wares.FuturisticLast);
            Assert.AreEqual(Wares.PersonalCount - 1, Wares.ReservedLast);
            foreach (int w in Enum.GetValues(typeof(Ware)).Cast<int>())
            {
                Assert.Less(w, Wares.PersonalCount);
                Assert.IsFalse(w >= Wares.ReservedFirst, "no ware in the reserved block: " + w);
                Assert.IsFalse(w >= 33 && w <= 71, "33-71 stay free: " + w);
            }
        }

        // ---------------------------------------------------------------- schemas (23.6)

        internal const string ObsHash = "81bef353bb749321af0048d97c60a3041f1d3e285e1098b2b423a421c37b95c4";
        internal const string ActHash = "797154328f0bcb15d9b43cb8ff4bacf7d3eef71b9ef2a0971b71a1c418e23c81";

        [Test]
        public void Schema_HashStable()
        {
            TestContext.WriteLine("Obs v1 " + ObsSchema.Length + " " + ObsSchema.SchemaHash + "\nAct v1 " + ActSchema.Length + " " + ActSchema.SchemaHash);
            Assert.AreEqual(284, ObsSchema.Length);
            Assert.AreEqual(1, ObsSchema.Version); Assert.AreEqual(1, ActSchema.Version); Assert.AreEqual(1000, ObsSchema.Scale);
            Assert.AreEqual(ObsHash, ObsSchema.SchemaHash, "Obs v1 layout changed: a change needs a new version and invalidates artifacts");
            Assert.AreEqual(ActHash, ActSchema.SchemaHash, "Act v1 layout changed: a change needs a new version and invalidates artifacts");
            Assert.AreEqual(ObsSchema.SchemaHash, SchemaText.Sha256(SchemaText.Canonical("Obs", 1, 1000, ObsSchema.Fields)), "deterministic");
            var moved = ObsSchema.Fields.ToList(); var x = moved[0]; moved[0] = moved[1]; moved[1] = x;
            Assert.AreNotEqual(ObsSchema.SchemaHash, SchemaText.Sha256(SchemaText.Canonical("Obs", 1, 1000, new ReadOnlyArray<SchemaField>(moved.ToArray()))), "an order change changes the hash");
            Assert.AreEqual(0, ObsSchema.OffsetOf("facing")); Assert.AreEqual(6, ObsSchema.OffsetOf("control")); Assert.AreEqual(12, ObsSchema.OffsetOf("needs"));
            Assert.AreEqual(13, ActSchema.Heads[0].Length); Assert.AreEqual(166, ActSchema.Length);
        }

        // ---------------------------------------------------------------- effect registry (23.7)

        private sealed class Counting : IEffectHandler
        {
            public readonly int[] Calls = new int[2];
            public MotorStatus Validate(GodState s, in EffectCall c) { Calls[0]++; return MotorStatus.Accepted; }
            public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c) { Calls[1]++; return MotorStatus.Accepted; }
        }

        [Test]
        public void Effect_RegistryDispatch()
        {
            var sim = Game(14, true);
            var s = sim.State;
            var r = new EffectRegistrar();
            var h = new Counting();
            r.Register(EffectKind.Eat, h);
            Assert.Throws<InvalidOperationException>(() => r.Register(EffectKind.Eat, new Counting()), "a kind registers once");
            var t = r.Freeze();
            var call = new EffectCall { Actor = People(s)[0].Id, Effect = new EffectDef(EffectKind.Eat) };
            Assert.AreEqual(MotorStatus.Accepted, t.Validate(s, in call)); Assert.AreEqual(MotorStatus.Accepted, t.Apply(s, null, in call));
            CollectionAssert.AreEqual(new[] { 1, 1 }, h.Calls, "Validate at start, Apply at completion");
            var other = new EffectCall { Effect = new EffectDef(EffectKind.Forage) };
            Assert.AreEqual(MotorStatus.Disabled, t.Validate(s, in other), "an unregistered kind");
            s.Tuning.Unification.Interactions = 0;
            Assert.AreEqual(MotorStatus.Disabled, t.Validate(s, in call)); Assert.AreEqual(MotorStatus.Disabled, t.Apply(s, null, in call));
            CollectionAssert.AreEqual(new[] { 1, 1 }, h.Calls, "a sub-switch at 0 refuses before the handler runs");
            s.Tuning.Unification.Interactions = 1;
            Assert.AreEqual(MotorStatus.Disabled, t.Validate(Game(14, false).State, in call), "nothing applies outside a unified game");
            for (int k = 1; k <= 20; k++) Assert.IsNotNull(EffectRegistry.OwnerOf((EffectKind)k), "owner of kind " + k);
            Assert.AreEqual("UN8a", EffectRegistry.OwnerOf(EffectKind.Train)); Assert.AreEqual("UN8a", EffectRegistry.OwnerOf(EffectKind.Shoot)); Assert.IsNull(EffectRegistry.OwnerOf((EffectKind)63)); // 21 is Herd (P1 / R90.1), 22 Fill (P2-2), 23-25 Plant, Tend, Harvest (P2-3), 26 Train (D27 batch C), 27 Shoot (D30 WP1); the reserved probe is the last reserved kind 63
            // UN3b hunk (flagged): the game's table now holds UN1's and UN3b's handlers; a reserved kind still answers Disabled
            Assert.IsTrue(EffectRegistry.Table.IsRegistered(EffectKind.Eat), "UN3b registered Eat");
            Assert.AreEqual(MotorStatus.Disabled, EffectRegistry.Validate(s, new EffectCall { Actor = call.Actor, Effect = new EffectDef((EffectKind)63) }), "an unregistered (reserved) kind in the game's table");
            // slice 1: the game's table registers UN1's Forage/DrinkWash and UN3b's Eat (subset); an Eat call with no carried source lot is refused physically
            Assert.AreEqual(MotorStatus.Invalid, EffectRegistry.Validate(s, in call), "Eat is registered; nothing carried to eat");
            Assert.AreEqual(Catalogue.Objects.Count == 0 && Catalogue.Buildings.Count == 0, Catalogue.IsEmpty, "IsEmpty agrees with the tables (UN3a fills them)");
        }

        // ---------------------------------------------------------------- telemetry (23.12)

        [Test]
        public void Telemetry_UnifiedRangesNoCollision()
        {
            foreach (var d in new[] { TelemetryDomain.UnifiedWorld, TelemetryDomain.Motor, TelemetryDomain.Construction, TelemetryDomain.Interaction, TelemetryDomain.Exchange,
                TelemetryDomain.Conflict, TelemetryDomain.Brain, TelemetryDomain.Settlement, TelemetryDomain.Groups })
                Assert.AreEqual((1200, 1399), EventCatalog.RangeOf(d, false), d.ToString());
            Assert.AreEqual(80, (int)TelemetryDomain.UnifiedWorld); Assert.AreEqual(88, (int)TelemetryDomain.Groups);
            Assert.AreEqual((800, 899), EventCatalog.RangeOf(TelemetryDomain.Divine, false)); Assert.AreEqual((900, 999), EventCatalog.RangeOf(TelemetryDomain.Lab, false));
            Assert.AreEqual((100, 199), EventCatalog.RangeOf(TelemetryDomain.Population, false)); Assert.AreEqual((1, 99), EventCatalog.RangeOf(TelemetryDomain.Population, true));
            Assert.IsTrue(UnifiedEvents.Catalog.All(e => e.Code >= 1200 && e.Code <= 1399), "every owner row lies in the unified block (UN1 landed its six rows 1200-1205; later owners add theirs)");
            foreach (var e in EventCatalog.All) Assert.IsTrue(e.Code < 1200 || e.Code > 1399 || UnifiedEvents.Catalog.Contains(e), "only owners' rows in the unified block: " + e.Name);
            Assert.AreEqual(EventCatalog.All.Count, EventCatalog.All.Select(e => e.Code).Distinct().Count(), "codes unique");
            foreach (var pkg in new[] { "UN1", "UN5", "UN2", "UN4", "UN3b", "UN7", "UN8a", "UN6", "UN6t", "UB1", "UN8b" })
            {
                var (lo, hi) = UnifiedEvents.BlockOf(pkg);
                Assert.IsTrue(lo >= 1200 && hi <= 1379 && lo <= hi, pkg);
            }
        }

        // ---------------------------------------------------------------- save (23.14)

        [Test]
        public void Unified_SaveLoadNullAccept_StateRoundTrip()
        {
            var off = Game(15, false); off.Step(50);
            var offJson = SaveFile.From(off).ToJson();
            var offLoaded = SaveFile.FromJson(offJson).ToSim();
            Assert.IsNull(offLoaded.State.Unification);
            Assert.AreEqual(off.StateHash(), offLoaded.StateHash());
            Assert.AreEqual(6, SaveFile.CurrentVersion, "the save version is the lead's");
            var on = Game(15, true); on.Step(50);
            var s = on.State;
            var a = People(s)[0];
            Goods.Produce(s, new EventBuffer(), Holder.Carry(a.Id), Ware.Stone, 2, -1, 0, Owner.None, ProduceReason.Collected, a.Id, 0);
            s.Unification.Sites.Add(new ConstructionSite { Id = s.Unification.NextSiteId++, Design = CatId.Building(1), Node = a.Node, Founder = a.Id, Placed = s.Tick,
                Contributors = { new Contribution { Npc = a.Id, Labour = 30, Last = s.Tick } } });
            var rec = s.Unification.PersonOf(a.Id); rec.Facing = 3; rec.Needs[0] = 250; Knowledge.Learn(rec.Brain, KnowledgeKind.Design, 7);
            var loaded = SaveFile.FromJson(SaveFile.From(on).ToJson()).ToSim();
            Assert.AreEqual(on.StateHash(), loaded.StateHash(), "a populated unified state round-trips");
            Assert.IsTrue(Knowledge.Knows(loaded.State.Unification.PersonOf(a.Id).Brain, KnowledgeKind.Design, 7));
            on.Step(200); loaded.Step(200);
            Assert.AreEqual(on.StateHash(), loaded.StateHash(), "and continues equal");
        }

        // ---------------------------------------------------------------- the Primitive control seam (R84)

        [Test]
        public void Primitive_ControlInputKind_Routing()
        {
            var handler = (ICommandHandler)new DivineControlInputHandler();
            foreach (bool unified in new[] { false, true })
            {
                var sim = Game(16, unified, divinity: 1);
                var s = sim.State; var ev = new EventBuffer();
                var body = People(s)[0];
                Assert.IsTrue(Control.TryAcquire(s, ev, new ControlEntry { Kind = ControlKind.Possessed, God = 1, Body = body.Id, Intervention = 1 }, out var why), why);
                var prim = new DivineControlInput { God = 1, Body = body.Id, Kind = ControlInputKind.Primitive, Primitive = new PrimitiveControl { Control = Prim.TurnLeft, Actor = body.Id } };
                var heading = new DivineControlInput { God = 1, Body = body.Id, Kind = ControlInputKind.Stop };
                var rp = handler.Validate(s, prim); var rh = handler.Validate(s, heading);
                // UN2 (flagged hunk in UN0's test): the motor answers the seam in a unified game; a legacy game still refuses it
                if (unified) Assert.IsTrue(rp.Ok, "UN2's motor accepts the primitive: " + rp.Reason);
                else { Assert.IsFalse(rp.Ok, "no unified game (legacy): " + rp.Reason); Assert.AreEqual(Reasons.Disabled, rp.Reason); }
                if (unified) { Assert.IsFalse(rh.Ok, "legacy kinds are off in a unified game"); Assert.AreEqual(Reasons.Disabled, rh.Reason); }
                else Assert.IsTrue(rh.Ok, "legacy kinds unchanged in a legacy game");
                Assert.AreEqual(unified ? MotorStatus.Accepted : MotorStatus.Disabled, UnifiedHooks.CheckPossessed(s, body.Id, prim.Primitive.Value));
                Assert.AreEqual(unified ? MotorStatus.Accepted : MotorStatus.Disabled, UnifiedHooks.SubmitPossessed(s, ev, body.Id, ControlKind.Possessed, prim.Primitive.Value), "the seam answers Disabled outside a unified game");
            }
            // a command without the primitive writes no Primitive field (pending hash of older commands unchanged)
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(new DivineControlInput { God = 1, Kind = ControlInputKind.Stop }, SaveFile.Settings);
            Assert.IsFalse(json.Contains("Primitive"), json);
        }

        // ---------------------------------------------------------------- stub run (UN0-T17, engine side)

        [Test]
        public void Unified_StubRun_Deterministic_NoTitleEvents()
        {
            ulong[] Run(out List<SimEvent> events)
            {
                var sim = Game(17, true, divinity: 1, npcs: 6);
                events = new List<SimEvent>();
                var hashes = new List<ulong>();
                for (int i = 0; i < 8; i++)
                {
                    sim.Step(300);
                    sim.DrainInto(events);
                    hashes.Add(sim.StateHash());
                    Assert.IsEmpty(SimInvariants.Check(sim.State), "invariants at " + sim.State.Tick);
                }
                return hashes.ToArray();
            }
            var h1 = Run(out var ev1); var h2 = Run(out _);
            CollectionAssert.AreEqual(h1, h2, "deterministic");
            AssertNoTitleEvents(ev1);
        }
    }
}
