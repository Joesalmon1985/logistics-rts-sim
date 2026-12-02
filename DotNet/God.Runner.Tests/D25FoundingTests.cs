using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Heuristic;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>D25 WP2.1 (D23 Slice 3): the minimal heuristic road step. A fixture proves the founding chain is reachable by the heuristic
    /// brain under HqMode 1 (road site, road, second road, HQ site, HQ) when the founding intention is set and the materials lie in the
    /// hall bin. It proves mechanics, not motivation: the crowding that would choose the vertex is forced (fixture setup on the minds).</summary>
    [Parallelizable(ParallelScope.None)]
    public class D25FoundingTests
    {
        public const int FixtureDays = 30;

        /// <summary>A heuristic world as the runner builds it (one tribe of <paramref name="persons"/>, HqMode 1).</summary>
        public static (GodSim sim, HeuristicPolicy heur, List<int> ids) World(long seed, int persons, Action<HRunSpec> edit = null)
        {
            var spec = new HRunSpec { Seed = seed, Tribes = 1, PerTribe = persons, Days = FixtureDays };
            edit?.Invoke(spec);
            var tuning = new SimTuning();
            HeuristicRun.ApplyTuning(spec, tuning);
            tuning.Unification.Brain.Kind = BrainKind.Heuristic;
            var setup = new GameSetup((ulong)seed, GameSetup.NoHuman, 2) { Population = true, StartNpcsPerFaction = persons, Victory = VictorySpec.SandboxOnly() };
            var sim = GodSim.Create(setup, tuning);
            var s = sim.State;
            var ids = new List<int>();
            foreach (var n in s.Population.Npcs.ToArray())
            {
                if (!Bodies.IsLivingPerson(n) || s.Unification.PersonOf(n.Id) == null) continue;
                if ((int)n.Faction < 1) ids.Add(n.Id); else PopulationModule.Kill(s, new EventBuffer(), n, DeathCause.None);
            }
            ids.Sort();
            var heur = s.Unification.BrainRuntime.Policy as HeuristicPolicy;
            HeuristicRun.ApplyBrain(spec, heur);
            foreach (int id in ids) HeuristicRun.GrantStart(spec, s, id);
            return (sim, heur, ids);
        }

        /// <summary>A free legal vertex at corner distance 2 from the corner, reached over a middle corner by two land edges (lowest id).</summary>
        public static int Distance2Vertex(GodState s, int hc)
        {
            var topo = s.Board.Topology;
            for (int c = 0; c < topo.CornerCount; c++)
            {
                if (topo.CornerDistance(hc, c) != 2 || !HqRules.LegalVertex(s, c)) continue;
                int node = s.Territory.Grid.CornerNode(c);
                if (HqRules.VertexStatus(s, node) != MotorStatus.Accepted) continue;
                foreach (int a in topo.CornerHexEdges(hc))
                {
                    int mid = topo.HexEdgeCornerA(a) == hc ? topo.HexEdgeCornerB(a) : topo.HexEdgeCornerA(a);
                    int b = topo.HexEdgeBetween(mid, c);
                    if (b >= 0 && RoadRules.LandEdge(s, a) && RoadRules.LandEdge(s, b)) return c;
                }
            }
            return -1;
        }

        /// <summary>The days of the founding chain (-1 not reached) and a diagnostic line.</summary>
        public static int[] Chain(out string report)
        {
            var (sim, heur, ids) = World(900001, 12);
            var s = sim.State; var t = s.Territory;
            Assert.AreEqual(12, ids.Count(id => s.Population.Find(id).Stage == LifeStage.Adult), "12 adults");
            var hq = t.Hqs.First(h => (int)h.Faction == 0 && !h.Site);
            var hall = HqRules.HallOf(s, hq.Id);
            Assert.IsNotNull(hall);
            int vc = Distance2Vertex(s, hq.Corner);
            Assert.GreaterOrEqual(vc, 0, "a distance-2 vertex");
            int vNode = t.Grid.CornerNode(vc);
            // the materials of two roads and an HQ in the hall bin (fixture setup; logs to its storage 40, as logs also go elsewhere)
            foreach (var (w, n) in new[] { (Ware.Log, 20), (Ware.Clay, 11), (Ware.Sheep, 5), (Ware.Hay, 4) })
                Assert.Greater(Goods.Produce(s, null, Holder.Bin(hall.Storage), w, n, -1, 0, Owner.None, ProduceReason.Placed, 0, 0), 0, "room for " + w);
            int tpd = s.Setup.TicksPerDay;
            int roadSiteDay = -1, road1Day = -1, road2SiteDay = -1, road2Day = -1, hqSiteDay = -1, hqDay = -1, road1Edge = -1;
            long end = (long)FixtureDays * tpd;
            for (long k = 0; k < end && hqDay < 0; k++)
            {
                // the founding intention, set on the minds (fixture: motive is not under test)
                foreach (int id in ids)
                {
                    var m = heur.MindOf(id);
                    if (m == null) continue;
                    m.Crowd = 1000;
                    if (m.Frontier < 0 && hqDay < 0) { m.Frontier = vNode; m.FrontierSince = s.Tick; m.FoundDesign = HqRules.HallDesign; }
                }
                sim.Step(1);
                int day = (int)(s.Tick / tpd);
                var roads = t.Roads.Where(r => (int)r.Faction == 0 && r.FlagA == 0 && r.FlagB == 0 && r.Nodes.Length == RoadGeometry.Steps + 1).ToList();
                if (roadSiteDay < 0 && s.Unification.Sites.Any(x => RoadRules.IsRoad(s, x.Design))) roadSiteDay = day;
                if (road1Day < 0 && roads.Count >= 1) { road1Day = day; road1Edge = RoadRules.EdgeAt(s, roads[0].Nodes[1]); }
                if (road1Day >= 0 && road2SiteDay < 0 && s.Unification.Sites.Any(x => RoadRules.IsRoad(s, x.Design) && RoadRules.EdgeAt(s, x.Node) != road1Edge)) road2SiteDay = day;
                if (road2Day < 0 && roads.Count >= 2) road2Day = day;
                if (s.Tick % tpd == 0) foreach (var x in s.Unification.Sites) if (RoadRules.IsRoad(s, x.Design) || x.Design == HqRules.HallDesign) TestContext.WriteLine("d" + day + " site " + x.Id + " " + CatId.Code(x.Design) + " edge " + RoadRules.EdgeAt(s, x.Node) + " labour " + x.LabourDone + "/" + x.LabourNeed + " log " + Sites.Held(s, x.Bin, Ware.Log) + " clay " + Sites.Held(s, x.Bin, Ware.Clay) + " sheep " + Sites.Held(s, x.Bin, Ware.Sheep) + " hay " + Sites.Held(s, x.Bin, Ware.Hay) + "; hall shows " + string.Join("/", Enumerable.Range(0, 4).Select(q => God.Sim.Unified.Motor.NthStoreWare(s, hall, q))));
                var nh = t.Hqs.FirstOrDefault(h => h.Corner == vc);
                if (hqSiteDay < 0 && nh != null) hqSiteDay = day;
                if (hqDay < 0 && nh != null && !nh.Site) hqDay = day;
            }
            report = "road site d" + roadSiteDay + ", road d" + road1Day + ", 2nd road site d" + road2SiteDay + ", 2nd road d" + road2Day + ", HQ site d" + hqSiteDay + ", HQ d" + hqDay
                + " (road steps " + heur.RoadSteps + ", beliefs +" + heur.RoadBeliefAdded + " -" + heur.RoadBeliefDropped + ", findings " + string.Join("; ", heur.Findings.Where(kv => kv.Key.Contains("BLD-063") || kv.Key.Contains("BLD-001") || kv.Key.Contains("D20")).Select(kv => kv.Key + " x" + kv.Value)) + ")";
            foreach (var x in s.Unification.Sites) TestContext.WriteLine("site " + x.Id + " " + CatId.Code(x.Design) + " node " + x.Node + " edge " + RoadRules.EdgeAt(s, x.Node) + " labour " + x.LabourDone + "/" + x.LabourNeed + " log " + Sites.Held(s, x.Bin, Ware.Log) + " clay " + Sites.Held(s, x.Bin, Ware.Clay) + " progress " + HqRules.Progress(s, x));
            foreach (var w in new[] { Ware.Log, Ware.Clay }) TestContext.WriteLine(w + " consumed by reason: " + string.Join(", ", Enumerable.Range(0, GoodsLedger.ConsumeReasons).Where(r => s.Population.Ledger.Consumed[r * Wares.PersonalCount + (int)w] != 0).Select(r => (ConsumeReason)r + " " + s.Population.Ledger.Consumed[r * Wares.PersonalCount + (int)w])) + "; produced " + s.Population.Ledger.ProducedOf(w));
            foreach (int id in ids) { var m = heur.MindOf(id); var n = s.Population.Find(id); if (m == null) continue; TestContext.WriteLine("p" + id + " alive " + n.Alive + " log " + God.Runner.Tests.Support.UN3bWorld.CarryCount(n, Ware.Log) + " goal " + m.Goal + " step " + m.Step.Kind + " " + m.Step.Why + " frontier " + m.Frontier + " beliefs " + string.Join("/", m.RoadBelief) + " sites " + string.Join("/", m.Memory.Where(q => q.Kind == God.Sim.Unified.TargetKind.Site).Select(q => q.Id + "@" + RoadRules.EdgeAt(s, q.Node) + (q.LastRefusal != 0 ? "r" + q.LastRefusal : ""))) + " full " + string.Join("/", m.StoreFull.Keys.Where(k => k < 0))); }
            TestContext.WriteLine("carried log " + ids.Sum(id => God.Runner.Tests.Support.UN3bWorld.CarryCount(s.Population.Find(id), Ware.Log)) + " clay " + ids.Sum(id => God.Runner.Tests.Support.UN3bWorld.CarryCount(s.Population.Find(id), Ware.Clay)));
            TestContext.WriteLine("hall bin log " + Sites.Held(s, hall.Storage, Ware.Log) + " clay " + Sites.Held(s, hall.Storage, Ware.Clay) + " sheep " + Sites.Held(s, hall.Storage, Ware.Sheep) + " hay " + Sites.Held(s, hall.Storage, Ware.Hay) + "; refused " + string.Join(", ", heur.Refused.Where(kv => kv.Key.StartsWith("Use")).Select(kv => kv.Key + " x" + kv.Value)));
            foreach (var kv in heur.Findings.OrderByDescending(kv => kv.Value).Take(15)) TestContext.WriteLine("finding " + kv.Key + " x" + kv.Value);
            return new[] { roadSiteDay, road1Day, road2SiteDay, road2Day, hqSiteDay, hqDay };
        }

        /// <summary>Reachable today: a road site, labour and materials from the hall bin, the first road completed.</summary>
        [Test]
        public void D25_FoundingFixture_FirstRoad()
        {
            var d = Chain(out string report);
            TestContext.WriteLine(report);
            Assert.GreaterOrEqual(d[0], 0, "a road site: " + report);
            Assert.GreaterOrEqual(d[1], 0, "a road completed: " + report);
        }

        /// <summary>The whole chain (WP2.1 spec): road site, road, second road, HQ site and the HQ completed within the fixture's 30 days.
        /// Reached since D25 A0 (D20_HQ.md "D25 A0"): the sheep are fetched first, a led sheep is set down rather than led back to the hall
        /// when a need breaks the walk, and the HQ site is worked from however far the founder is.</summary>
        [Test]
        public void D25_FoundingFixture()
        {
            var d = Chain(out string report);
            TestContext.WriteLine(report);
            Assert.GreaterOrEqual(d[0], 0, "a road site: " + report);
            Assert.GreaterOrEqual(d[1], 0, "a road completed: " + report);
            Assert.GreaterOrEqual(d[2], 0, "a second road site: " + report);
            Assert.GreaterOrEqual(d[3], 0, "a second road completed: " + report);
            Assert.GreaterOrEqual(d[4], 0, "an HQ site: " + report);
            Assert.GreaterOrEqual(d[5], 0, "the HQ completed: " + report);
        }

        /// <summary>D25 WP2b (B1): an own road site that expires (idle, its materials spilled) vanishes like a completed one; a person who
        /// remembered it and sees it gone must not believe a road on its edge (no road stands there). The site is made to expire on the
        /// next day boundary by back-dating its last work (fixture setup); beliefs come only from the motor's answers (c', c).</summary>
        [Test]
        public void D25_B1_ExpiredRoadSite_GivesNoRoadBelief()
        {
            var (sim, heur, ids) = World(900001, 12);
            var s = sim.State; var t = s.Territory;
            var hq = t.Hqs.First(h => (int)h.Faction == 0 && !h.Site);
            int vNode = t.Grid.CornerNode(Distance2Vertex(s, hq.Corner)); // no materials added: the site is not completed before it expires
            int tpd = s.Setup.TicksPerDay;
            God.Sim.Unified.ConstructionSite target = null; int edge = -1, sawGone = 0, wrong = 0;
            var remembered = new HashSet<int>();
            for (long k = 0; k < 6L * tpd; k++)
            {
                foreach (int id in ids) { var m = heur.MindOf(id); if (m == null) continue; m.Crowd = 1000; if (m.Frontier < 0) { m.Frontier = vNode; m.FrontierSince = s.Tick; m.FoundDesign = HqRules.HallDesign; } }
                if (target == null) { target = s.Unification.Sites.FirstOrDefault(x => RoadRules.IsRoad(s, x.Design)); if (target != null) edge = RoadRules.EdgeAt(s, target.Node); }
                bool alive = target != null && s.Unification.Sites.Contains(target);
                if (alive && remembered.Count > 0) target.LastWork = s.Tick - 100L * tpd; // expires at the next day boundary
                sim.Step(1);
                if (target == null) continue;
                foreach (int id in ids)
                {
                    var m = heur.MindOf(id); if (m == null) continue;
                    bool has = m.Memory.Any(q => q.Kind == God.Sim.Unified.TargetKind.Site && q.Id == target.Id);
                    if (has) { remembered.Add(id); continue; }
                    if (!remembered.Remove(id) || s.Unification.Sites.Contains(target)) continue;
                    sawGone++;
                    if (m.RoadBelief.Contains(edge) && RoadRules.RoadOn(s, edge) == null) wrong++;
                }
                if (sawGone > 0 && !s.Unification.Sites.Contains(target) && remembered.Count == 0) break;
            }
            TestContext.WriteLine("site " + (target?.Id ?? -1) + " edge " + edge + ": persons who saw it gone " + sawGone + ", of them believing a road " + wrong + "; road on edge " + (edge >= 0 && RoadRules.RoadOn(s, edge) != null));
            Assert.IsNotNull(target, "a road site was placed");
            Assert.IsNull(RoadRules.RoadOn(s, edge), "the site expired, no road was built on its edge");
            Assert.Greater(sawGone, 0, "someone who remembered the site saw it gone");
            Assert.AreEqual(0, wrong, "no false road belief from an expired site");
        }

        // ---------------- WP2.2: --endow-missing ----------------

        static int BinCount(GodState s, int bin, Ware w) => Sites.Held(s, bin, w);

        static HashSet<Ware> OwnRaws(GodState s, Hq hq)
        {
            var own = new HashSet<Ware>();
            foreach (int h in s.Board.Topology.VertexHexes(hq.Corner)) own.Add(HexTypes.RawOf(s.Unification.HexKinds[h]));
            return own;
        }

        [Test]
        public void D25_EndowMissing_HallBinGetsTheMissingRoadAndHqWares()
        {
            var (a, _, _) = World(900001, 12);
            var (b, _, _) = World(900001, 12, sp => sp.EndowMissing = 1);
            int expected = 0, missingTypes = 0;
            var road = b.State.Unification.Book.Building(RoadRules.RoadDesign); var hall = b.State.Unification.Book.Building(HqRules.HallDesign);
            foreach (var hq in b.State.Territory.Hqs.Where(h => !h.Site))
            {
                var hb = HqRules.HallOf(b.State, hq.Id); var ha = HqRules.HallOf(a.State, hq.Id);
                var own = OwnRaws(b.State, hq);
                foreach (var w in HqRules.EndowWares)
                {
                    int need = 2 * road.Levels[0].Materials.Where(m => m.Ware == w).Sum(m => (int)m.Count) + hall.Levels[0].Materials.Where(m => m.Ware == w).Sum(m => (int)m.Count);
                    int got = BinCount(b.State, hb.Storage, w) - BinCount(a.State, ha.Storage, w);
                    Assert.AreEqual(own.Contains(w) ? 0 : need, got, "hall " + hb.Id + " " + w + (own.Contains(w) ? " (own hex: none)" : " (missing: 2 roads + 1 HQ)"));
                    if (!own.Contains(w)) { expected += need; missingTypes++; }
                }
            }
            Assert.Greater(missingTypes, 0, "some start hall lacks a type");
            Assert.AreEqual(expected, (int)(b.State.Population.Ledger.Produced.Sum() - a.State.Population.Ledger.Produced.Sum()), "the endowment is all that differs at tick 0");
            Assert.AreEqual(11, 2 * 3 + 5, "Log: 2 x 3 + 5 (D25.6 costs)");
        }

        [Test]
        public void D25_EndowMissing_SheepInTheHallBin_NoDeathNoSpoilage()
        {
            var (sim, heur, ids) = World(900001, 12, sp => sp.EndowMissing = 1);
            var s = sim.State;
            var hq = s.Territory.Hqs.FirstOrDefault(h => !h.Site && !OwnRaws(s, h).Contains(Ware.Sheep));
            Assert.IsNotNull(hq, "a start hall without pasture");
            var hall = HqRules.HallOf(s, hq.Id);
            Assert.AreEqual(5, BinCount(s, hall.Storage, Ware.Sheep), "5 sheep endowed");
            long sheep0 = s.Population.Ledger.ProducedOf(Ware.Sheep) - s.Population.Ledger.ConsumedOf(Ware.Sheep);
            var evs = new List<SimEvent>(); int withdrawn = 0;
            long end = 3L * s.Setup.TicksPerDay;
            for (long k = 0; k < end; k++)
            {
                sim.Step(1); evs.Clear(); sim.DrainInto(evs);
                foreach (var e in evs) if (e is ItemMoved gm && gm.Ware == Ware.Sheep && gm.FromKind == HolderKind.Bin && gm.FromId == hall.Storage && gm.ToKind == HolderKind.Carry) withdrawn++;
            }
            var L = s.Population.Ledger;
            Assert.AreEqual(0, L.Consumed[(int)ConsumeReason.Spoiled * Wares.PersonalCount + (int)Ware.Sheep], "no sheep spoiled");
            Assert.AreEqual(0, L.Consumed[(int)ConsumeReason.Eaten * Wares.PersonalCount + (int)Ware.Sheep], "none eaten as a lot");
            long sheepNow = L.ProducedOf(Ware.Sheep) - L.ConsumedOf(Ware.Sheep);
            Assert.GreaterOrEqual(sheepNow, sheep0 - L.Consumed[(int)ConsumeReason.Built * Wares.PersonalCount + (int)Ware.Sheep], "no sheep vanished except into a build");
            TestContext.WriteLine("sheep withdrawn from the hall bin (led): " + withdrawn + "; in the bin now " + BinCount(s, hall.Storage, Ware.Sheep));
        }

        [Test]
        public void D25_EndowMissing_SheepInTheHallBin_TakenAndLed()
        {
            var f = God.Runner.Tests.Support.PrimitiveFixture.Create(31, 3, t => { t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40; t.Unification.D20.HqMode = 1; t.Unification.D20.StartEndowMissing = 1; });
            God.Runner.Tests.Support.UN3bWorld.Rest(f);
            var s = f.S;
            var hq = s.Territory.Hqs.FirstOrDefault(h => !h.Site && !OwnRaws(s, h).Contains(Ware.Sheep));
            Assert.IsNotNull(hq, "a start hall without pasture");
            var hall = HqRules.HallOf(s, hq.Id);
            Assert.AreEqual(5, BinCount(s, hall.Storage, Ware.Sheep), "5 sheep endowed in the bin");
            // a day in the bin: no death, no spoilage
            for (int k = 0; k < s.Setup.TicksPerDay; k++) f.Step();
            Assert.AreEqual(5, BinCount(s, hall.Storage, Ware.Sheep), "still 5 after a day");
            Assert.AreEqual(0, s.Population.Ledger.Consumed[(int)ConsumeReason.Spoiled * Wares.PersonalCount + (int)Ware.Sheep], "none spoiled");
            // taken out with empty hands (a sheep is led), then walked away with
            var a = f.People().First();
            foreach (var l in a.Carry.ToList()) if (!l.Empty) God.Runner.Tests.Support.UN3bWorld.Drop(f, a, l.Id);
            God.Runner.Tests.Support.UN3bWorld.Rest(f);
            var g = f.Grid; int stand = -1;
            for (int d = 0; d < 6 && stand < 0; d++) { int w = g.Neighbour(hall.Node, d); if (w >= 0 && g.IsLand(w) && Motor.Passable(s, w)) stand = w; }
            Assert.GreaterOrEqual(stand, 0);
            f.Place(a, stand);
            int sheepLot = s.Population.Bins.Single(b => b.Id == hall.Storage).Lots.First(l => !l.Empty && l.Ware == Ware.Sheep).Id;
            var c = f.C(Prim.Take, a, God.Runner.Tests.Support.PrimitiveFixture.T(God.Sim.Unified.TargetKind.Building, hall.Id), sheepLot); c.Quantity = 1; // one sheep: each is led on its own
            var st = f.Submit(c);
            if (st == MotorStatus.Accepted) God.Runner.Tests.Support.UN3bWorld.Run(f, a, false);
            TestContext.WriteLine("take: " + st + " / " + f.Rec(a).LastResult);
            Assert.AreEqual(1, God.Runner.Tests.Support.UN3bWorld.CarryCount(a, Ware.Sheep), "one sheep led out of the hall bin");
            Assert.AreEqual(4, BinCount(s, hall.Storage, Ware.Sheep));
            Assert.IsEmpty(God.Runner.Tests.Support.UN3bWorld.Bad(f));
        }

        [Test]
        public void D25_EndowMissing0_IsTodaysRun()
        {
            var parsed = HeuristicRun.D18Options(new Dictionary<string, string> { ["endow-missing"] = "0" });
            Assert.IsTrue(parsed.D18Default, "--endow-missing 0 is the default spec");
            Assert.IsFalse(HeuristicRun.D18Options(new Dictionary<string, string> { ["endow-missing"] = "1" }).D18Default);
            var t = new SimTuning(); HeuristicRun.ApplyTuning(new HRunSpec().WorldFrom(parsed), t);
            Assert.AreEqual(0, t.Unification.D20.StartEndowMissing);
            var a = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 1 });
            var b = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 1 }.WorldFrom(parsed));
            Assert.AreEqual(a.Hash, b.Hash, "byte-identical to today");
            var c = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 1, EndowMissing = 1 });
            Assert.AreNotEqual(a.Hash, c.Hash, "1 changes the world");
        }
    }
}
