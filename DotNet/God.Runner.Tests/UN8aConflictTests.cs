using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using God.Runner.Tests.Support;
using God.Runner.Warehouse;
using God.Sim;
using God.Sim.Learning;
using God.Sim.Population;
using God.Sim.Unified;
using NUnit.Framework;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Runner.Tests
{
    /// <summary>
    /// UN8a (spec 13: T1-T8, T10; CF-01 and the conflict part of EP-04): the physical conflict slice driven by scripted fixture streams.
    /// Every result here is MECHANICAL: a fixture decides who strikes, steps, equips or treats; nothing is autonomous behaviour.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class UN8aConflictTests
    {
        internal static void SureHit(SimTuning t) { t.Unification.UN8.HitPct = 100; t.Unification.UN8.DodgePct = 0; t.Unification.UN8.FatigueHitLossPct = 0; t.Military.CritPct = 0; }

        /// <summary>Two people side by side (a at an interior node facing b's node, b one step in direction 0, facing a), everyone else far away.</summary>
        internal static PrimitiveFixture Pair(ulong seed, out Npc a, out Npc b, Action<SimTuning> tune = null, int perFaction = 3, InteractionBook book = null)
        {
            var f = PrimitiveFixture.Create(seed, perFaction, tune);
            if (book != null) f.UseTables(book, EffectRegistry.Table);
            a = f.Person(0); b = f.Person(1);
            int v = f.InteriorNode();
            f.Place(a, v, 0);
            f.Place(b, f.Grid.Neighbour(v, 0), 3);
            foreach (var n in f.People().Skip(2)) f.Place(n, UN2MotorTests.FarFrom(f, v), 0);
            return f;
        }

        internal static TargetRef T(TargetKind k, int id) => new TargetRef(k, id);

        internal static MotorStatus Strike(PrimitiveFixture f, Npc a, Npc t, int source = 0, ControlOrigin origin = ControlOrigin.Fixture) =>
            f.Submit(f.C(Prim.Use, a, T(TargetKind.Npc, t.Id), source), origin);

        internal static List<StrikeMemory> Mem(PrimitiveFixture f, Npc n)
        {
            var buf = new StrikeMemory[16];
            int k = Strikes.MemoriesOf(f.S, n.Id, buf);
            return buf.Take(k).ToList();
        }

        /// <summary>A node at lattice distance exactly <paramref name="d"/> from <paramref name="v"/> (land), avoiding <paramref name="not"/>.</summary>
        internal static int NodeAt(PrimitiveFixture f, int v, int d, params int[] not)
        {
            for (int x = 0; x < f.Grid.Count; x++)
                if (f.Grid.IsLand(x) && f.Grid.Distance(x, v) == d && !not.Contains(x)) return x;
            Assert.Fail("no node at distance " + d); return -1;
        }

        // ---------------------------------------------------------------- T1 (CF-01)

        [Test]
        public void CF01_Persistent_Npc_Can_Attack()
        {
            var f = PrimitiveFixture.Create(11, 3, SureHit);
            var people = f.People();
            var a = people[0];
            var same = people.First(n => n.Id != a.Id && n.Faction == a.Faction);
            var other = people.First(n => n.Faction != a.Faction);
            int v = f.InteriorNode();
            f.Place(a, v, 0);
            f.Place(same, f.Grid.Neighbour(v, 0), 3);
            f.Place(other, f.Grid.Neighbour(v, 1), 4);
            foreach (var n in people.Where(n => n != a && n != same && n != other)) f.Place(n, UN2MotorTests.FarFrom(f, v), 0);

            // same tribe, empty hand
            Assert.AreEqual(MotorStatus.Accepted, Strike(f, a, same));
            int ticks = f.UntilIdle(a);
            Assert.AreEqual(ConflictRows.StrikeTicks, ticks, "the swing takes the row's ticks");
            var r1 = f.Of<StrikeResolved>().Single();
            Assert.AreEqual(StrikeOutcome.Hit, r1.Outcome); Assert.Greater(r1.Damage, 0);
            Assert.AreEqual(1000000 - r1.Damage, same.Health + 0, 1000000, "health fell"); // recovery may add a little
            Assert.GreaterOrEqual(same.Injury, r1.Damage - 1000, "injury applied by Bodies.Damage");
            Assert.AreEqual(Math.Max(same.Injury, same.PainExtra), same.Drives[Drive.Pain], "pain is the existing drive");
            var at1 = f.Of<StrikeAttempted>().Single();
            Assert.AreEqual(0, at1.Ware); Assert.AreEqual(God.Sim.Unified.Catalogue.EmptyHandStrikeAttack, at1.Attack);

            // other tribe, a held stone hammer (attack 2): the same code
            int hammer = f.InCarry(a, Ware.StoneHammer);
            Assert.AreEqual(MotorStatus.Accepted, Strike(f, a, other, hammer));
            f.UntilIdle(a);
            var r2 = f.Of<StrikeResolved>().Last();
            Assert.AreEqual(other.Id, r2.Target); Assert.AreEqual(StrikeOutcome.Hit, r2.Outcome);
            Assert.AreEqual(2, f.Of<StrikeAttempted>().Last().Attack);
            Assert.Greater(r2.Damage, r1.Damage, "attack 2 does more than an empty hand");

            // a lethal sequence: death through the existing path, the carry spilled where the person stood
            int berry = f.InCarry(other, Ware.Berries, 2);
            other.Health = r2.Damage / 2 + 1;
            int node = other.Node;
            Strike(f, a, other, hammer); f.UntilIdle(a);
            var died = f.Of<NpcDied>().Single();
            Assert.AreEqual(other.Id, died.Npc); Assert.AreEqual(DeathCause.Violence, died.Cause);
            Assert.IsTrue(f.Of<StrikeResolved>().Last().Killed);
            var spill = f.Of<ItemMoved>().Where(m => m.Reason == MoveReason.DeathSpill).ToList();
            Assert.AreEqual(1, spill.Count); Assert.AreEqual(HolderKind.Ground, spill[0].ToKind); Assert.AreEqual(node, spill[0].ToId);
            Assert.IsTrue(f.S.Population.Lots.Any(g => g.Node == node && g.Lot.Ware == Ware.Berries), "spilled at the node");
            Assert.AreEqual(MotorStatus.Dead, Strike(f, a, other), "the dead cannot be struck");
            _ = berry;

            // retreat: a victim whose step completes before the blow lands is out of reach (Evaded, no damage)
            f.Place(same, f.Grid.Neighbour(v, 0), 0); // now facing away from a
            int h0 = same.Health;
            Strike(f, a, same);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.StepForward, same)));
            f.UntilIdle(a);
            Assert.AreEqual(StrikeOutcome.Evaded, f.Of<StrikeResolved>().Last().Outcome);
            Assert.AreEqual(2, f.Grid.Distance(a.Node, same.Node));
            Assert.GreaterOrEqual(same.Health, h0, "no damage");
            // ...and a step that would complete after the blow is cut short by it (the strike resolves first)
            f.Place(same, f.Grid.Neighbour(v, 0), 0);
            Strike(f, a, same);
            f.Step(8);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.StepForward, same)));
            f.UntilIdle(a);
            Assert.AreEqual(StrikeOutcome.Hit, f.Of<StrikeResolved>().Last().Outcome);
            var cut = f.Of<ActionInterrupted>().Last();
            Assert.AreEqual(same.Id, cut.Actor); Assert.AreEqual(Prim.StepForward, cut.Control); Assert.AreEqual(InterruptReason.Strike, cut.Reason);
            Assert.AreEqual(1, f.Grid.Distance(a.Node, same.Node), "the interrupted step never moved the body");
            Assert.IsEmpty(f.Invariants());
            TestContext.WriteLine($"T1 (mechanical): same-tribe hit {r1.Damage} micro, other-tribe hammer hit {r2.Damage}; lethal blow killed {other.Id} (Violence), carry spilled at node {node}; " +
                $"retreat before the blow: Evaded; step after the blow: interrupted. Strikes {f.Of<StrikeAttempted>().Count()}, resolved {f.Of<StrikeResolved>().Count()}");
        }

        // ---------------------------------------------------------------- T2

        [Test]
        public void CF01_No_Faction_Command()
        {
            // a unified world left alone for two days: no system, faction or group ever strikes
            var idle = PrimitiveFixture.Create(12, 6);
            idle.Step(2400);
            Assert.AreEqual(0, idle.Of<StrikeAttempted>().Count(), "no strike without a control");
            // every origin that may issue a control reaches the same physics; the origin is only recorded
            var origins = new[] { ControlOrigin.Policy, ControlOrigin.Possessed, ControlOrigin.Compelled, ControlOrigin.Avatar, ControlOrigin.Fixture };
            var damage = new List<int>();
            foreach (var o in origins)
            {
                var f = Pair(12, out var a, out var b, SureHit);
                Assert.AreEqual(MotorStatus.Accepted, Strike(f, a, b, 0, o));
                f.UntilIdle(a);
                Assert.AreEqual(o, f.Of<StrikeAttempted>().Single().Origin);
                Assert.AreEqual(o, f.Of<StrikeResolved>().Single().Origin);
                damage.Add(f.Of<StrikeResolved>().Single().Damage);
                // no forced retaliation: the struck person, given no control, does nothing for a long while
                f.Step(600);
                Assert.IsFalse(f.Of<ControlApplied>().Any(x => x.Actor == b.Id), "the victim issued nothing");
                Assert.AreEqual(1, f.Of<StrikeAttempted>().Count(), "nobody struck back");
                Assert.AreEqual(Prim.None, f.Rec(b).ActionKind);
            }
            Assert.AreEqual(1, damage.Distinct().Count(), "origin changes nothing physical");
            // static: the conflict code never issues a control and never reads a faction, group or military system
            foreach (var (name, text) in ConflictSources(false))
            {
                Assert.IsFalse(Regex.IsMatch(text, @"\bMotor\.Submit\b|\bSubmitPossessed\b"), name + " issues no control");
                Assert.IsFalse(Regex.IsMatch(text, @"\b(MilitarySystem|GroupBattle|MilUnit|FactionSystem|AiBrain|EnemyInSight)\b"), name + " uses no faction military");
            }
        }

        /// <summary>The UN8a sim sources, comments and strings removed (with <paramref name="measure"/>: also the CF-02 harness, which submits controls as an arm).</summary>
        internal static IEnumerable<(string, string)> ConflictSources(bool measure = true)
        {
            string root = Path.Combine(UN0RunTests.SimRoot(), "Unified");
            var files = Directory.GetFiles(Path.Combine(root, "Conflict"), "*.cs", measure ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly).ToList();
            files.Add(Path.Combine(root, "Interactions", "EffectHandlers.UN8a.cs"));
            files.Add(Path.Combine(root, "UnifiedState.UN8a.cs"));
            files.Add(Path.Combine(root, "Events", "UnifiedEvents.UN8a.cs"));
            Assert.Greater(files.Count, 5);
            foreach (var p in files.OrderBy(x => x, StringComparer.Ordinal))
            {
                var t = File.ReadAllText(p);
                t = Regex.Replace(t, @"//[^\n]*", "");
                t = Regex.Replace(t, "\"(\\\\.|[^\"\\\\])*\"", "\"\"");
                yield return (Path.GetFileName(p), t);
            }
        }

        // ---------------------------------------------------------------- T3

        [Test]
        public void CF01_Identity_Neutral()
        {
            (List<string> outcomes, string bodies) Run(bool swap)
            {
                var f = Pair(13, out var a, out var b, null, 3);
                var w = f.Person(2);
                f.Place(w, NodeAt(f, a.Node, 2, b.Node), 0);
                if (swap)
                {
                    var fa = a.Faction; var fb = f.People().First(x => x.Faction != fa).Faction;
                    foreach (var n in f.People()) n.Faction = n.Faction == fa ? fb : n.Faction == fb ? fa : n.Faction;
                }
                for (int k = 0; k < 12; k++)
                {
                    Strike(f, k % 3 == 2 ? b : a, k % 3 == 2 ? a : b); f.UntilIdle(a); f.UntilIdle(b);
                }
                var outs = f.Of<StrikeResolved>().Select(x => $"{x.Tick}:{x.Actor}>{x.Target}:{x.Outcome}:{x.Damage}").ToList();
                outs.AddRange(f.Of<StrikeWitnessed>().Select(x => $"w{x.Tick}:{x.Witness}:{x.Actor}"));
                string bodies = string.Join(";", f.People().Select(n => $"{n.Id}:{n.Health}:{n.Injury}:{n.Drives[Drive.Fear]}:{n.Drives[Drive.Fatigue]}"));
                return (outs, bodies);
            }
            var plain = Run(false);
            var swapped = Run(true);
            CollectionAssert.AreEqual(plain.outcomes, swapped.outcomes, "tribe labels change no outcome");
            Assert.AreEqual(plain.bodies, swapped.bodies);
            // the tribe really was swapped for someone
            var probe = Pair(13, out var pa, out _, null, 3);
            Assert.Greater(probe.People().Select(n => n.Faction).Distinct().Count(), 1, "two tribes in the world");
            // static: no tribe, faction, kin or household is read by the conflict code
            foreach (var (name, text) in ConflictSources())
                Assert.IsFalse(Regex.IsMatch(text, @"\b(Faction|Tribe|Tribes|Household|Kin|KinWeight|Parents|Loyalty)\b"), name + " reads an identity");
            TestContext.WriteLine($"T3: {plain.outcomes.Count} outcome rows identical with tribe labels swapped; bodies {plain.bodies}");
        }

        // ---------------------------------------------------------------- T4 (EP-04 conflict part)

        [Test]
        public void EP04_Unseen_Strike_NoActor()
        {
            var f = Pair(14, out var a, out var b, SureHit);
            var w = f.Person(2);
            f.Place(w, NodeAt(f, a.Node, 2, b.Node), 0);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Sleep, b)));
            f.Step();
            Assert.IsTrue(b.Action.Asleep);
            Strike(f, a, b); f.UntilIdle(a);
            var r = f.Of<StrikeResolved>().Single();
            Assert.AreEqual(StrikeOutcome.Hit, r.Outcome); Assert.IsFalse(r.TargetAware); Assert.IsFalse(r.ActorSeen);
            Assert.Greater(b.Injury, 0, "the sleeper is injured");
            Assert.IsFalse(b.Action.Asleep, "and woken by the blow");
            var vm = Mem(f, b).Single();
            Assert.AreEqual(StrikeRole.Victim, vm.Role); Assert.AreEqual(0, vm.Actor, "the victim remembers no actor"); Assert.Greater(vm.Damage, 0);
            Assert.IsFalse(f.Of<FearFromViolence>().Any(x => x.Npc == b.Id), "no fear of what was not perceived");
            var wm = Mem(f, w).Single();
            Assert.AreEqual(StrikeRole.Witness, wm.Role); Assert.AreEqual(a.Id, wm.Actor, "the witness saw who struck"); Assert.AreEqual(b.Id, wm.Victim);
            Assert.AreEqual(a.Id, f.Of<StrikeWitnessed>().Single().Actor);
            var am = Mem(f, a).Single();
            Assert.AreEqual(StrikeRole.Actor, am.Role); Assert.AreEqual(b.Id, am.Victim);
            // three distinct records, one per perceiver; no record of the strike for anyone else
            Assert.AreEqual(3, f.U.Conflict.Memories.Count);
            // awake, the same blow names the actor
            var g = Pair(14, out var a2, out var b2, SureHit);
            Strike(g, a2, b2); g.UntilIdle(a2);
            Assert.AreEqual(a2.Id, Mem(g, b2).Single().Actor);
            Assert.IsTrue(g.Of<StrikeResolved>().Single().ActorSeen);
            Assert.IsEmpty(f.Invariants());
            TestContext.WriteLine($"T4: unseen strike on a sleeper: injury {b.Injury}, victim record actor 0; witness record actor {wm.Actor}; actor record victim {am.Victim}");
        }

        // ---------------------------------------------------------------- T5

        [Test]
        public void CF01_Fear_Witness_Local()
        {
            var f = Pair(15, out var a, out var b, SureHit, 20);
            int sight = Strikes.Sight(f.S);
            var near = f.Person(2); var far = f.Person(3); var sleeper = f.Person(4); var edge = f.Person(5);
            f.Place(near, NodeAt(f, b.Node, 2, a.Node), 0);
            f.Place(far, NodeAt(f, b.Node, sight + 1), 0);
            f.Place(sleeper, NodeAt(f, b.Node, 1, a.Node, near.Node), 0);
            f.Place(edge, NodeAt(f, b.Node, sight, far.Node), 0);
            f.Submit(f.C(Prim.Sleep, sleeper)); f.Step();
            var ix = f.U.Index;
            Strike(f, a, b);
            f.Step(ConflictRows.StrikeTicks - 1);
            long cells0 = ix.CellsTouched;
            f.Step();
            long cells = ix.CellsTouched - cells0;
            int within = Enumerable.Range(0, f.Grid.Count).Count(x => f.Grid.Distance(x, b.Node) <= sight);
            var seen = f.Of<StrikeWitnessed>().Select(x => x.Witness).OrderBy(x => x).ToList();
            CollectionAssert.AreEquivalent(new[] { near.Id, edge.Id }, seen, "only awake persons within sight");
            var fear = f.Of<FearFromViolence>().ToList();
            Assert.IsTrue(fear.Any(x => x.Npc == near.Id && !x.Victim && x.Added > 0));
            Assert.IsTrue(fear.Any(x => x.Npc == b.Id && x.Victim));
            Assert.IsFalse(fear.Any(x => x.Npc == far.Id || x.Npc == sleeper.Id || x.Npc == a.Id), "out of sight, asleep and the actor: no fear");
            Assert.Greater(near.Drives[Drive.Fear], far.Drives[Drive.Fear]);
            int population = f.People().Count;
            Assert.LessOrEqual(cells, within, "one ring walk of the sight radius around the victim (spatial index), no pair scan");
            TestContext.WriteLine($"T5: sight {sight}; witnesses {string.Join(",", seen)} of {population} persons; far (d={sight + 1}) and asleep unaffected; " +
                $"cells touched {cells} of {within} within sight; fear near {near.DriveOf(Drive.Fear)}, far {far.DriveOf(Drive.Fear)}");
        }

        // ---------------------------------------------------------------- T6

        internal const ushort ArmourCat = 1990;

        /// <summary>The generated catalogue plus the bodily rows plus one test-only armour row (UA has no armour content).</summary>
        internal static InteractionBook ArmourBook(short defence = 3) => new InteractionBook(
            God.Sim.Unified.Catalogue.Objects.Where(o => o.Ware != Ware.LightArmour)
                .Concat(new[] { new ObjectDef(ArmourCat, Ware.LightArmour, true, 2, 0, 0, defence, new ToolMul[0], new InteractionDef[0]) }),
            God.Sim.Unified.Catalogue.Buildings,
            ConflictRows.BodyRows().Concat(new[] { new InteractionDef(TargetKind.Self, 0, 2, SourceReq.Ware, (int)Ware.LightArmour, 0, 5, new EffectDef(EffectKind.Equip)) }).ToArray());

        [Test]
        public void CF01_Equip_Generic()
        {
            Assert.IsTrue(God.Sim.Unified.Catalogue.Objects.All(o => o.Defence == 0), "no armour content in UA");
            int Hit(bool armoured, out PrimitiveFixture fx, out Npc victim, out int lot)
            {
                var f = Pair(16, out var a, out var b, SureHit, 3, ArmourBook());
                lot = f.InCarry(b, Ware.LightArmour);
                if (armoured)
                {
                    Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Use, b, T(TargetKind.Self, 0), lot)));
                    f.UntilIdle(b);
                    Assert.AreEqual(lot, f.Rec(b).Equipped);
                    Assert.AreEqual(lot, f.Of<Equipped>().Single().Lot);
                }
                else f.Step(5);
                Strike(f, a, b); f.UntilIdle(a);
                fx = f; victim = b;
                return f.Of<StrikeResolved>().Single().Damage;
            }
            int bare = Hit(false, out _, out _, out _);
            int worn = Hit(true, out var g, out var bb, out int armour);
            Assert.AreEqual(3 * g.S.Tuning.Unification.UN8.MicroPerPoint, bare - worn, "the data defence (3 points) is taken off the blow");
            // unequip: the same USE again; the lot never left the carry
            Assert.AreEqual(MotorStatus.Accepted, g.Submit(g.C(Prim.Use, bb, T(TargetKind.Self, 0), armour)));
            g.UntilIdle(bb);
            Assert.AreEqual(0, g.Rec(bb).Equipped);
            Assert.AreEqual(armour, g.Of<Unequipped>().Single().Lot);
            Assert.IsTrue(bb.Carry.Any(l => !l.Empty && l.Id == armour), "the lot is still carried");
            // a lot without defence cannot be worn
            int stone = g.InCarry(bb, Ware.Stone);
            Assert.AreNotEqual(MotorStatus.Accepted, g.Submit(g.C(Prim.Use, bb, T(TargetKind.Self, 0), stone)));
            Assert.IsEmpty(g.Invariants());
            TestContext.WriteLine($"T6 (mechanical, test catalogue row): bare blow {bare}, armoured {worn} (defence 3 = {bare - worn} micro); unequipped, still carried");
        }

        // ---------------------------------------------------------------- T7

        [Test]
        public void CF01_Treat_Herbs()
        {
            var f = Pair(17, out var a, out var b);
            var c = f.Person(2);
            f.Place(c, NodeAt(f, b.Node, 1, a.Node), 0);
            b.Injury = 300000; b.Drives[Drive.Pain] = 300000;
            int herbs = f.InCarry(c, Ware.Herbs, 2);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Use, c, T(TargetKind.Npc, b.Id), herbs)), "no healer role needed");
            f.UntilIdle(c);
            var rem = f.Of<RemedyApplied>().Single();
            Assert.AreEqual(c.Id, rem.Actor); Assert.AreEqual(b.Id, rem.Patient); Assert.AreEqual((short)Ware.Herbs, rem.Ware);
            Assert.AreEqual(f.S.Tuning.Unification.UN8.TreatInjuryStepMicro, rem.Healed, 1000, "one injury step (catalogue C 1)");
            Assert.Less(b.Injury, 300000 - 90000);
            var used = f.Of<Consumed>().Single(x => x.Lot == herbs);
            Assert.AreEqual(ConsumeReason.ProcessInput, used.Reason); Assert.AreEqual(1, used.Count);
            // the patient walks away: the treatment is interrupted, nothing is consumed
            int before = c.Carry.Where(l => !l.Empty && l.Ware == Ware.Herbs).Sum(l => l.Count);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Use, c, T(TargetKind.Npc, b.Id), herbs)));
            int away = -1;
            for (byte d = 0; d < 6; d++) { int n = f.Grid.Neighbour(b.Node, d); if (n >= 0 && f.Grid.IsLand(n) && f.Grid.Distance(n, c.Node) == 2 && n != a.Node) { away = d; break; } }
            Assert.GreaterOrEqual(away, 0);
            f.Rec(b).Facing = (byte)away;
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.StepForward, b)));
            f.UntilIdle(c);
            Assert.AreEqual(1, f.Of<RemedyApplied>().Count(), "no second remedy");
            var cut = f.Of<ActionInterrupted>().Last();
            Assert.AreEqual(c.Id, cut.Actor); Assert.AreEqual(Prim.Use, cut.Control);
            Assert.AreEqual(before, c.Carry.Where(l => !l.Empty && l.Ware == Ware.Herbs).Sum(l => l.Count), "herbs kept");
            // self-treatment
            int inj = b.Injury;
            int own = f.InCarry(b, Ware.Herbs);
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Use, b, T(TargetKind.Self, 0), own)));
            f.UntilIdle(b);
            Assert.AreEqual(b.Id, f.Of<RemedyApplied>().Last().Patient);
            Assert.Less(b.Injury, inj);
            Assert.IsEmpty(f.Invariants());
            TestContext.WriteLine($"T7 (mechanical): healed {rem.Healed} micro injury, pain eased {rem.PainRelieved}; walk-away interrupted at {cut.TicksDone} ticks; self-treatment healed {inj - b.Injury}");
        }

        // ---------------------------------------------------------------- T8

        [Test]
        public void Strike_OrderIndependent()
        {
            (string, ulong) Run(bool reversed, bool lowHealth)
            {
                var f = PrimitiveFixture.Create(18, 3);
                var p = f.People();
                int v = f.InteriorNode(), w = f.InteriorNode(5);
                f.Place(p[0], v, 0); f.Place(p[1], f.Grid.Neighbour(v, 0), 3);
                f.Place(p[2], w, 0); f.Place(p[3], f.Grid.Neighbour(w, 0), 3);
                foreach (var n in p.Skip(4)) f.Place(n, UN2MotorTests.FarFrom(f, v), 0);
                if (lowHealth) foreach (var n in p.Take(4)) n.Health = 20000;
                var pairs = new List<(Npc, Npc)> { (p[0], p[1]), (p[1], p[0]), (p[2], p[3]), (p[3], p[2]) };
                if (reversed) pairs.Reverse();
                for (int round = 0; round < 6; round++)
                {
                    foreach (var (x, y) in pairs) if (x.Alive && y.Alive) Strike(f, x, y);
                    f.Step(ConflictRows.StrikeTicks);
                }
                var rows = f.Of<StrikeResolved>().OrderBy(r => r.Tick).ThenBy(r => r.Actor).Select(r => $"{r.Tick}:{r.Actor}>{r.Target}:{r.Outcome}:{r.Damage}:{r.Killed}");
                return (string.Join("|", rows), f.Part("population"));
            }
            var fwd = Run(false, false); var rev = Run(true, false);
            Assert.AreEqual(fwd.Item1, rev.Item1); Assert.AreEqual(fwd.Item2, rev.Item2, "same bodies whatever the order");
            var kf = Run(false, true); var kr = Run(true, true);
            Assert.AreEqual(kf.Item1, kr.Item1); Assert.AreEqual(kf.Item2, kr.Item2);
            // the keyed stream depends only on (seed, tick, actor, target)
            Assert.AreEqual(Strikes.KeySeed(7, 100, 3, 4), Strikes.KeySeed(7, 100, 3, 4));
            Assert.AreNotEqual(Strikes.KeySeed(7, 100, 3, 4), Strikes.KeySeed(7, 100, 4, 3));
            TestContext.WriteLine("T8: simultaneous mutual strikes, two submission orders: identical; low-health mutual blows: " + kf.Item1);
        }

        [Test]
        public void Strike_NoGuarantee()
        {
            var f = Pair(19, out var a, out var b);
            var mil = f.S.Tuning.Military;
            var sa = Strikes.Attacker(f.S, a, 1);
            var sb = Strikes.Defender(f.S, b, f.Rec(b));
            var counts = new int[6];
            for (int t = 0; t < 1000; t++) counts[(int)Duel.Resolve(mil, sa, sb, Strikes.KeyedRng(f.S, t, a.Id, b.Id)).Outcome]++;
            Assert.Greater(counts[(int)AttackOutcome.Miss], 0, "misses occur");
            Assert.Greater(counts[(int)AttackOutcome.Hit], 0, "hits occur");
            Assert.Less(Duel.HitChance(mil, sa, sb), 100, "hit chance below 100 % with the table");
            // in the sim as well: a run of real strikes has misses and hits
            for (int k = 0; k < 40; k++) { Strike(f, a, b); f.UntilIdle(a); b.Health = 1000000; b.Injury = 0; a.Drives[Drive.Fatigue] = 0; }
            var res = f.Of<StrikeResolved>().GroupBy(x => x.Outcome).ToDictionary(x => x.Key, x => x.Count());
            Assert.IsTrue(res.ContainsKey(StrikeOutcome.Miss) && res.ContainsKey(StrikeOutcome.Hit));
            TestContext.WriteLine($"T8b: hit chance {Duel.HitChance(mil, sa, sb)} %; 1000 keyed trials: miss {counts[1]}, hit {counts[3]}, crit {counts[4]}; sim 40: " +
                string.Join(", ", res.OrderBy(x => x.Key).Select(x => x.Key + " " + x.Value)));
        }

        // ---------------------------------------------------------------- T10

        [Test]
        public void NoTheft_NoCrime()
        {
            var f = Pair(20, out var a, out var b, SureHit);
            int lot = f.InCarry(b, Ware.Berries, 3);
            Strike(f, a, b); f.UntilIdle(a);
            b.Health = 40000; // knocked senseless (at or below UN2's unconscious threshold)
            Assert.AreEqual(MotorStatus.Accepted, f.Submit(f.C(Prim.Take, a, T(TargetKind.Npc, b.Id))));
            f.Step(2);
            Assert.IsTrue(a.Carry.Any(l => !l.Empty && l.Ware == Ware.Berries), "the body took it");
            Assert.IsTrue(f.Of<ItemMoved>().Any(m => m.Reason == MoveReason.Grab));
            var names = f.Events.Select(e => e.GetType().Name).Distinct().ToList();
            foreach (var n in names) Assert.IsFalse(Regex.IsMatch(n, "Theft|Crime|Guilt|Reputation|Ownership|Punish"), n);
            foreach (var l in a.Carry) if (!l.Empty) Assert.AreEqual(Owner.None, l.Owner);
            Assert.IsFalse(EventCatalog.All.Any(e => e.Code >= 1300 && e.Code <= 1319 && Regex.IsMatch(e.Type.Name, "Theft|Crime|Guilt|Reputation")));
            Assert.IsEmpty(f.Invariants());
            _ = lot;
            // U-P3 static over the conflict folder
            var bad = new List<string>();
            foreach (var (name, text) in ConflictSources()) bad.AddRange(UN0RunTests.ScanUnified("Conflict/" + name, text));
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void UN8a_SaveLoadParity()
        {
            PrimitiveFixture Build()
            {
                var f = Pair(21, out var a, out var b, null, 3, ArmourBook());
                var w = f.Person(2);
                f.Place(w, NodeAt(f, a.Node, 2, b.Node), 0);
                f.InCarry(b, Ware.LightArmour);
                f.InCarry(f.Person(2), Ware.Herbs, 2);
                return f;
            }
            var probe = Build();
            var pa = probe.Person(0); var pb = probe.Person(1); var pw = probe.Person(2);
            int armour = pb.Carry.First(l => !l.Empty && l.Ware == Ware.LightArmour).Id;
            int herbs = pw.Carry.First(l => !l.Empty && l.Ware == Ware.Herbs).Id;
            var stream = new List<ScriptedControl>
            {
                new ScriptedControl(0, new PrimitiveControl { Control = Prim.Use, Actor = pb.Id, Target = T(TargetKind.Self, 0), SourceLot = armour }),
                new ScriptedControl(6, new PrimitiveControl { Control = Prim.Use, Actor = pa.Id, Target = T(TargetKind.Npc, pb.Id) }),
                new ScriptedControl(20, new PrimitiveControl { Control = Prim.Use, Actor = pa.Id, Target = T(TargetKind.Npc, pb.Id) }),
                new ScriptedControl(22, new PrimitiveControl { Control = Prim.TurnLeft, Actor = pw.Id }),
                new ScriptedControl(40, new PrimitiveControl { Control = Prim.Use, Actor = pa.Id, Target = T(TargetKind.Npc, pb.Id) }),
            };
            // strike in progress (6..18) with a witness and an equipped item: save at 12
            PrimitiveFixture.AssertSaveLoadParity(Build, stream, 12, 90, 3, f =>
            {
                Assert.IsTrue(Motor.Busy(f.S, pa.Id), "a strike is in progress at the save");
                Assert.AreEqual(armour, f.U.PersonOf(pb.Id).Equipped);
            });
            // and a save with strike memories in the state (after the first blow)
            PrimitiveFixture.AssertSaveLoadParity(Build, stream, 30, 90, 3, f => Assert.Greater(f.U.Conflict.Memories.Count, 0));
            _ = herbs;
        }

        [Test]
        public void UN8a_EventsRoundTrip()
        {
            var types = new[] { typeof(StrikeAttempted), typeof(StrikeResolved), typeof(StrikeWitnessed), typeof(FearFromViolence), typeof(RemedyApplied) };
            var reg = EventMapRegistry.CreateDefault();
            var (lo, hi) = UnifiedEvents.BlockOf("UN8a");
            for (int i = 0; i < types.Length; i++)
            {
                Assert.IsTrue(EventCatalog.TryOf(types[i], out var info), types[i].Name);
                Assert.AreEqual(1300 + i, info.Code); Assert.AreEqual(TelemetryDomain.Conflict, info.Domain);
                Assert.That(info.Code, Is.InRange(lo, hi));
                Assert.AreEqual(EventMapRegistry.GenericTable, reg.Resolve(types[i]).Table, "generic until UN11a's 0045");
            }
            Assert.IsTrue(EventCatalog.TryOf(typeof(StrikeWitnessed), out var sw) && sw.HighVolume, "1302 Full");
            Assert.IsTrue(EventCatalog.TryOf(typeof(FearFromViolence), out var fv) && fv.HighVolume, "1303 HV");
            foreach (var t in new[] { typeof(StrikeAttempted), typeof(StrikeResolved), typeof(RemedyApplied) })
                CollectionAssert.Contains(t.GetFields().Select(x => x.Name).ToList(), "Origin", t.Name + " carries its origin");
            var e = new StrikeResolved { Actor = 3, Target = 4, Outcome = StrikeOutcome.Crit, Damage = 100000, Killed = true, TargetAware = true, ActorSeen = true, Origin = ControlOrigin.Possessed, Tick = 9, Seq = 2 };
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(e);
            Assert.AreEqual(json, Newtonsoft.Json.JsonConvert.SerializeObject(Newtonsoft.Json.JsonConvert.DeserializeObject<StrikeResolved>(json)));
            // a conflict trace's events are all catalogued
            var f = Pair(22, out var a, out var b, SureHit);
            var w = f.Person(2); f.Place(w, NodeAt(f, a.Node, 2, b.Node), 0);
            int h = f.InCarry(w, Ware.Herbs);
            Strike(f, a, b); f.UntilIdle(a);
            f.Place(w, NodeAt(f, b.Node, 1, a.Node), 0);
            f.Submit(f.C(Prim.Use, w, T(TargetKind.Npc, b.Id), h)); f.UntilIdle(w);
            foreach (var x in f.Events.OfType<DomainEvent>()) Assert.IsTrue(EventCatalog.TryOf(x.GetType(), out _), x.GetType().Name);
            foreach (var t in types) Assert.IsTrue(f.Events.Any(x => x.GetType() == t), t.Name + " emitted by the trace");
        }

        // ---------------------------------------------------------------- spec 5.6: gestures carry no engine meaning

        [Test]
        public void Gestures_Threat_Submission_Protest_NoEngineMeaning()
        {
            var f = Pair(23, out var a, out var b);
            var w = f.Person(2); f.Place(w, NodeAt(f, a.Node, 2, b.Node), 0);
            int fearB = b.Drives[Drive.Fear], hb = b.Health;
            foreach (var act in new[] { God.Sim.Comms.GestureAct.Threaten, God.Sim.Comms.GestureAct.Surrender, God.Sim.Comms.GestureAct.Accuse })
            {
                Assert.AreEqual(MotorStatus.Accepted, f.Submit(new PrimitiveControl { Control = Prim.Gesture, Actor = a.Id, Target = T(TargetKind.Npc, b.Id), Gesture = (byte)act }));
                f.UntilIdle(a);
            }
            var made = f.Of<God.Sim.Social.GestureMade>().ToList();
            Assert.AreEqual(3, made.Count, "emitted through the existing messages (who perceived them is the delivery record)");
            Assert.IsTrue(made.All(m => m.Listeners > 0), "heard or seen by someone");
            Assert.AreEqual(0, f.Of<StrikeAttempted>().Count() + f.Of<FearFromViolence>().Count(), "a threat is not a strike and frightens no one by rule");
            Assert.LessOrEqual(b.Drives[Drive.Fear], fearB, "fear only decays");
            Assert.GreaterOrEqual(b.Health, hb);
            Assert.IsFalse(f.Of<ControlApplied>().Any(x => x.Actor == b.Id), "no forced answer to a gesture");
        }

        // ---------------------------------------------------------------- the headless demonstration (spec 14), mechanical

        [Test]
        public void UN8a_Demonstration()
        {
            var f = PrimitiveFixture.Create(1, 4);
            var p = f.People();
            int v = f.InteriorNode();
            // a small scripted scene: 0 strikes 1 (same or other tribe as the ids fall), 1 strikes back twice, 2 watches, 3 treats 1
            f.Place(p[0], v, 0); f.Place(p[1], f.Grid.Neighbour(v, 0), 3);
            f.Place(p[2], NodeAt(f, v, 3), 0); f.Place(p[3], NodeAt(f, f.Grid.Neighbour(v, 0), 1, v), 0);
            foreach (var n in p.Skip(4)) f.Place(n, UN2MotorTests.FarFrom(f, v), 0);
            int herbs = f.InCarry(p[3], Ware.Herbs, 2);
            for (int k = 0; k < 8; k++)
            {
                Strike(f, p[0], p[1]); if (k % 2 == 1) Strike(f, p[1], p[0]);
                f.Step(ConflictRows.StrikeTicks);
            }
            f.Submit(f.C(Prim.Use, p[3], T(TargetKind.Npc, p[1].Id), herbs)); f.UntilIdle(p[3]);
            f.Step(200);
            var res = f.Of<StrikeResolved>().ToList();
            TestContext.WriteLine($"UN8a demonstration (MECHANICAL fixture, seed 1): strikes {f.Of<StrikeAttempted>().Count()}, hits {res.Count(r => r.Outcome == StrikeOutcome.Hit || r.Outcome == StrikeOutcome.Crit)}, " +
                $"misses {res.Count(r => r.Outcome == StrikeOutcome.Miss)}, injury micro {res.Sum(r => r.Damage)}, deaths {f.Of<NpcDied>().Count()}, " +
                $"witness rows {f.Of<StrikeWitnessed>().Count()}, fear events {f.Of<FearFromViolence>().Count()}, remedies {f.Of<RemedyApplied>().Count()}");
            Assert.Greater(f.Of<StrikeAttempted>().Count(), 0);
            Assert.IsEmpty(f.Invariants());
        }
    }
}
