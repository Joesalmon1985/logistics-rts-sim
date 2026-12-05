using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Comms;
using God.Sim.Population;
using God.Sim.Social;
using God.Sim.Unified;
using God.Train.Heuristic;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>D18.4 / D18.6: runner experiment options (defaults byte-identical) and the acquisition observer. Runner-side only.</summary>
    [Parallelizable(ParallelScope.None)]
    public class D18Tests
    {
        /// <summary>The default run (6 tribes of 12, mask 0xFFF, 2 days, seed 900001). Re-pinned once by WP4 (R106(d), R109): old
        /// <c>6e77f230fca02912</c> (the run before D18, 5b4659e, kept by <see cref="PinnedOldDefault2dValue"/>) -> <c>ff9992cef4c0a7ba</c>
        /// (P, the WP3 econ mechanisms, paternity by encounter and nursing on by default). Re-pinned once by D20 (R110): -> <c>808eaec4b3a34c40</c>
        /// (Catan HQ mechanics on by default, <c>--hq 1</c>); the WP4 value is kept by <see cref="PinnedPreHq2dValue"/> (<c>--hq 0</c>).</summary>
        const ulong PinnedDefault2d = PinnedDefault2dValue;
        /// <summary>D23: the tool-yield, provision and food-portion mechanism tests run at the pre-D23 radius 10: at the D23.2 radius 6 the
        /// wilderness start tribes build no woodcutter or station in 3-8 days, so the options have nothing to act on (D20_HQ.md, D23 Slice 1).</summary>
        const int R10 = 10;
        public const ulong PinnedDefault2dValue = 0x1acf42fb04342d6dUL; // catalogue A job 3: market BLD-036 building and rows, memorial stone rows: f22dc021b8011923 -> 1acf42fb04342d6d; D30 WP4 blow by body (age stage and health) is the runner default; --blow-by-body 0 reproduces the previous value (R151 C1/C6 on a9068d7c): 57693053d312d215 -> f22dc021b8011923; D30 BRAIN checkpoint 3 on b3b80c04 (reference policy: CropPays, made food first, SpoilSaving, deposit food at the seed plot, crop cover; --policy legacy and OldDefault unchanged): e5a3a1cc319d92d7 -> 57693053d312d215; D30 catalogue B merged on a56d117b (ferry, ship, port, ferry yard, shipyard, fish basin, living fish rows and recipes 1073/1074/1086; the cattle draught row at the farm; passengers; shearing keeps the sheep): da55ee86c5fdf7ef -> e5a3a1cc319d92d7; D30 catalogue A merged on 54e1e72e (batches 2-4: stall hand-over, alarm, records, fire watch; hunting spear forage tool row): 0842c397573cd894 -> da55ee86c5fdf7ef; D30 WP1 explicit food accounting (runner default: catalogue servings, no portions multiplier, made food spoils) and the R161 ration batch (11030, 21030: 2 inputs): 9a99607603016970 -> 0842c397573cd894; D30 WP2 reference policy default (R160; --policy legacy reproduces the previous value; on f88ffc8 the same step was 1e297072d98f6f75 -> 666945dc50f0d290): e939234d138f3563 -> 9a99607603016970; D30 catalogue A batch 1 (ranged: bow and sling Shoot rows, the supplement arrow OBJ-139 and its carpenter recipe 1139; on top of the TAKE mask): 1e297072d98f6f75 -> e939234d138f3563; D30 WP1 carry-sized TAKE mask (runner default --take-mask carry; tuning record only on this 2-day run): 453a14c7106517c2 -> 1e297072d98f6f75; D27 WP2 batch C (R131; barrier, sentry, tower, fortress with the citadel as level 2, training camp, battle arena, training stone): 505a73a21a0aa289 -> 453a14c7106517c2; D27 WP2 batch B (R130; cattle herd deposit, cattle farm breeding, slaughter, warehouse, barracks, water feature, bathing pool, potted plant; heuristic skips a recipe route with an unknown input): 9d1038716c95464f -> 505a73a21a0aa289; D27 WP2 batch A (R129; copper and tin mines and ores, copper, tin, bronze, six axes at the metal workshop levels 2-3, deep mine levels with 2-3 units per collect): 50cdd5eea6c9146c -> 9d1038716c95464f; P2-3 batch (R128; farm fields and crops, wild seed plot deposit, scythe and shovel, brewery and tavern levels): be0470e948a6f1a0 -> 50cdd5eea6c9146c; P2-2 batch (pottery, vessels, wash basin, building block and brick, water restored to 7 recipes and the lime kiln coal recipe, OQ-2 shelter L3; R127): 2d33677a81bbca29 -> be0470e948a6f1a0; QW-B/C batch B (ores and mines, iron, gold, steel, forge, smelting works, metal workshop, helm smithy, iron tools, weapons, armour; R125): cb0c75c4e4187c65 -> 2d33677a81bbca29; P2-4 batch A (wood tongs, bread paddle, grinding stone, bow and sling arm rows; R125): ba83b9239c8589e9 -> cb0c75c4e4187c65; P2-1 batch (reed yard wetland deposit, granite and coal mines, coal hearth fuel, R116 recipes restored; R124): eb7880a9753d1fc1 -> ba83b9239c8589e9; D26 batch (R122 raw collector on a water point, R123 primitive relief on by default, R120 commit C long TakeMiss/StoreFull keys): 03e10ab1b1dc0a22 -> eb7880a9753d1fc1; D25 WP2b (B1 no belief from a vanished road site, B2 ground lots and site materials, HqMode 1): 272d1d30834287dd -> 03e10ab1b1dc0a22; D25 WP2.1 (heuristic road step, HqMode 1): 15c5b0de01a588ac -> 272d1d30834287dd; D25 WP1 (D25.7 city row, D25.8 roll accounting, brain city radius): 51f60036e34f8ab5 -> 15c5b0de01a588ac; D25.16 WP1a (recipes restored, recipe-id selection): 506b6c17a7314ac2 -> 51f60036e34f8ab5; D23 Slice 1 (roads, HQ cost, radius 6): 687351e582757ea0 -> 506b6c17a7314ac2; Phase 2 T5: cb9df73620de86f4 -> 687351e582757ea0; Phase 2 T4: a2f55762abe187a3 -> cb9df73620de86f4; Phase 2 T1/T2 (D21.2, catalogue content): a8309581db5dce65 -> a2f55762abe187a3 (T3: 808eaec4b3a34c40 -> a8309581db5dce65)
        /// <summary>WP4 (R109): the default before the re-pin, still reproduced by <c>HRunSpec.OldDefault()</c> (--econ 0 --provision 0
        /// --food-portions 1 --lean-reserve 0 --paternity 0 --nurse 0).</summary>
        public const ulong PinnedOldDefault2dValue = 0x407f3b562133d6c4UL; // catalogue A job 3: market BLD-036 building and rows, memorial stone rows: 7b1a76aef9be2349 -> 407f3b562133d6c4; D30 catalogue B (d30-catb): pinned b28906f0fcd91834 (54e1e72e) -> measured on a56d117b 81c380823beb71d9 (catalogue A checkpoint 2 rows, not pinned at the time) -> 7b1a76aef9be2349 (catalogue B rows and the cattle draught row; rows inserted mid-catalogue renumber the fixed indexes); D30 WP1: unchanged (OldDefault() keeps the historical food accounting; the R161 ration batch does not move this 2-day run); D30 catalogue A batch 1: d89ada54bc1c947f -> b28906f0fcd91834; D30 WP1 carry-sized TAKE mask (tuning record only): 188b2c4c66ba0317 -> d89ada54bc1c947f; D27 WP2 batch C (R131): f6e1c216ac259474 -> 188b2c4c66ba0317; D27 WP2 batch B (R130): d750e0f486d4126b -> f6e1c216ac259474; D27 WP2 batch A (R129): e82c2ec3170a5ea5 -> d750e0f486d4126b; P2-3 batch (R128): b0fe1335a96bfa67 -> e82c2ec3170a5ea5; P2-2 batch (R127): 122e9674a326c2f0 -> b0fe1335a96bfa67; QW-B/C batch B (R125): 269bcec315d7f07d -> 122e9674a326c2f0; P2-4 batch A (R125): 9f690f382923aaa7 -> 269bcec315d7f07d; P2-1 batch (R124): a1569caa00ea706e -> 9f690f382923aaa7; D26 batch (R122, R123, R120 C): 003fa1414182708a -> a1569caa00ea706e; D25.16 WP1a: df82536c7e2c0a2a -> 003fa1414182708a; Phase 2 T5: 7b15d2bd9280c6dc -> df82536c7e2c0a2a; Phase 2 T4: 87251ac12d858c98 -> 7b15d2bd9280c6dc; Phase 2 T1/T2 (catalogue content, same flags): a60bcf3f13def283 -> 87251ac12d858c98 (T3: 6e77f230fca02912 -> a60bcf3f13def283)
        /// <summary>D20: the WP4 default before the D20 re-pin (HQ mechanics off), still reproduced by <c>--hq 0</c>.</summary>
        public const ulong PinnedPreHq2dValue = 0xa7f783398798413fUL; // catalogue A job 3: market BLD-036 building and rows, memorial stone rows: 838cf1571a9e0413 -> a7f783398798413f; D30 WP4 blow by body (age stage and health) is the runner default; --blow-by-body 0 reproduces the previous value (R151 C1/C6 on a9068d7c): fd41d727e003f021 -> 838cf1571a9e0413; D30 BRAIN checkpoint 3 on b3b80c04 (reference policy: CropPays, made food first, SpoilSaving, deposit food at the seed plot, crop cover; --policy legacy and OldDefault unchanged): 139d54a471d778ec -> fd41d727e003f021; D30 catalogue B (d30-catb): pinned 01effb08e8aeeb70 (54e1e72e) -> measured on a56d117b 3fc72f4b8bbfccff (catalogue A checkpoint 2 rows, not pinned at the time) -> 139d54a471d778ec (catalogue B rows and the cattle draught row; rows inserted mid-catalogue renumber the fixed indexes); D30 WP1 explicit food accounting and the R161 ration batch: 4f3ef0cb5bd67fd6 -> 01effb08e8aeeb70; D30 WP2 reference policy default (R160; on f88ffc8: f45b0998050998d0 -> 0d1e89c94e645a87): 933742264b9d91c5 -> 4f3ef0cb5bd67fd6; D30 catalogue A batch 1: f45b0998050998d0 -> 933742264b9d91c5; D30 WP1 carry-sized TAKE mask (tuning record only): c352e90da4dfe433 -> f45b0998050998d0; D29 set C (R139; catalogue commit e4a291c; the default and OldDefault pins did not move): 06e584cac7e20814 -> c352e90da4dfe433; D27 WP2 batch C (R131): f26463332e743538 -> 06e584cac7e20814; D27 WP2 batch B (R130): 53371f4c1154d61f -> f26463332e743538; D27 WP2 batch A (R129): b08c3d127cab7f41 -> 53371f4c1154d61f; P2-3 batch (R128): 2b6a16cc88c2f768 -> b08c3d127cab7f41; P2-2 batch (R127): 4840e8159213520f -> 2b6a16cc88c2f768; QW-B/C batch B (R125): c72e5198c5735c99 -> 4840e8159213520f; P2-4 batch A (R125): b013ed4e3dc02326 -> c72e5198c5735c99; P2-1 batch (R124): ef3490091a1bcbda -> b013ed4e3dc02326; D26 batch (R122, R123, R120 C): ef04e6d722428bc3 -> ef3490091a1bcbda; D25.16 WP1a: 79dd4f3ee5d9462d -> ef04e6d722428bc3; Phase 2 T5: 247aa739960a49de -> 79dd4f3ee5d9462d; Phase 2 T4: 92453e6c83fbb6c6 -> 247aa739960a49de; Phase 2 T1/T2 (catalogue content, same flags): ec262d3142a7bb3e -> 92453e6c83fbb6c6 (T3: ff9992cef4c0a7ba -> ec262d3142a7bb3e)

        [Test]
        public void D18_DefaultSpec_ReproducesThePinnedHash()
        {
            var a = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 2 });
            Assert.That(a.Hash, Is.EqualTo(PinnedDefault2d), "the default run, with the D18 counters observing it, is the run before D18");
            var o = HeuristicRun.D18Options(new Dictionary<string, string>());
            Assert.IsTrue(o.D18Default, "no option given: every D18 option at its default");
            var b = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 2, ForagePlaces = o.ForagePlaces, GearEvery = o.GearEvery, GearWares = o.GearWares, KnowEvery = o.KnowEvery, KnowWhat = o.KnowWhat, Personality = o.Personality }.WorldFrom(o));
            Assert.That(b.Hash, Is.EqualTo(PinnedDefault2d), "the parsed default options");
            Assert.IsNotNull(a.Acquisition);
        }

        [Test]
        public void D18_Options_ChangeTheRunAndTreatTheNamedFounders()
        {
            var gear = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 1, GearEvery = 6 });
            Assert.That(gear.Hash, Is.Not.EqualTo(HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 1 }).Hash));
            Assert.IsTrue(gear.Founders.All(f => (bool)f["gear"] == ((int)f["id"] % 6 == 0)));
            Assert.Greater(gear.Founders.Count(f => (bool)f["gear"]), 0);
            var know = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 1, KnowEvery = 3 });
            var adults = know.Founders.Where(f => (bool)f["adult"]).ToList();
            Assert.IsTrue(adults.All(f => (bool)f["knows_recipes"] == ((int)f["id"] % 3 == 0)));
            Assert.IsTrue(adults.All(f => (bool)f["knows_designs"]), "know-what recipes: designs stay known");
            var p = new PersonalityOptions(); Assert.IsTrue(p.SetOffset("aggression", 300)); Assert.IsFalse(p.SetOffset("greed", 1));
            var hp = new HeuristicPersonality { Aggression = 900, RiskAversion = 200 }; p.Apply(ref hp);
            Assert.AreEqual(1000, hp.Aggression); Assert.AreEqual(200, hp.RiskAversion);
            Assert.Throws<System.ArgumentException>(() => HeuristicRun.Run(new HRunSpec { Seed = 900001, Days = 1, ForageRegenPerDay = 2 }), "regrowth without finite places is refused");
        }

        [Test]
        public void D18_FiniteForage_BindsAndIsMeasured()
        {
            var o = HeuristicRun.D18Options(new Dictionary<string, string> { ["forage-stock"] = "2", ["forage-regen"] = "1", ["lean-days"] = "3", ["lean-regen"] = "0" });
            Assert.IsFalse(o.D18Default);
            Assert.AreEqual(3, o.LeanDays); Assert.AreEqual(0, o.LeanPermille); Assert.AreEqual(1200, o.BareRest);
            var r = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 2 }.WorldFrom(o));
            Assert.That(r.Hash, Is.Not.EqualTo(PinnedDefault2d), "finite forage changes the run");
            var c = (SortedDictionary<string, long>)r.Food["counts"];
            Assert.Greater(c.TryGetValue("forage_refused_bare", out long bare) ? bare : 0, 0, "people meet bare places");
            var daily = (List<Dictionary<string, long>>)r.Food["daily"];
            Assert.AreEqual(2, daily.Count);
            Assert.Less(daily[1]["forage_stock"], daily[1]["forage_cap"], "the stock is drawn down");
            Assert.Greater(daily[1]["bare_places"], 0);
        }

        [Test]
        public void D18_ToolYield_ACollectionWithAToolYieldsMore()
        {
            // D15.4: with --tool-yield 1000 a collection made with the axe in hand yields two logs; without it units equal collections
            var o = HeuristicRun.D18Options(new Dictionary<string, string> { ["tool-yield"] = "1000", ["made-food"] = "2000" });
            Assert.IsFalse(o.D18Default); Assert.AreEqual(1000, o.ToolYield); Assert.AreEqual(2000, o.MadeFood);
            var on = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 3, GearEvery = 2, GearWares = "Axe", HqRadius = R10 }.WorldFrom(o));
            var off = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 3, GearEvery = 2, GearWares = "Axe", HqRadius = R10 });
            long U(HRunResult r) => r.Collected.Values.Sum();
            long N(HRunResult r) => r.Interactions.TryGetValue("CollectRaw", out long v) ? v : 0;
            Assert.AreEqual(N(off), U(off), "today: one unit per collection");
            Assert.Greater(N(on), 0);
            Assert.Greater(U(on), N(on), "collections with the axe yield more");
        }

        [Test]
        public void D18_Provision_IsAnOption_AndMeasured()
        {
            // WP4 (R109): provision is on by default; --provision 0 turns it off
            var o = HeuristicRun.D18Options(new Dictionary<string, string> { ["provision"] = "0" });
            Assert.IsFalse(o.D18Default); Assert.AreEqual(0, o.Provision);
            Assert.AreEqual(1, HeuristicRun.D18Options(new Dictionary<string, string>()).Provision, "on by default");
            var r = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 8, HqRadius = R10 });
            Assert.That(r.Hash, Is.Not.EqualTo(HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 8, HqRadius = R10 }.WorldFrom(o)).Hash), "keeping and taking stored food changes the run");
            var geo = (List<Dictionary<string, object>>)r.Food["geography_r6"];
            Assert.AreEqual(6, geo.Count, "one row per start hall");
        }

        [Test]
        public void D18_MateHome_IsAnOptionAndTheKinObserverReports()
        {
            // D18 prosperity to children: --mate-home N (0 = off, today) is parsed, leaves the default flag off, and changes the run;
            // the kin observer (runner side) writes the per-founder mate nights and the pooled children counts
            var o = HeuristicRun.D18Options(new Dictionary<string, string> { ["mate-home"] = "30" });
            Assert.IsFalse(o.D18Default); Assert.AreEqual(30, o.MateHome);
            Assert.AreEqual(0, HeuristicRun.D18Options(new Dictionary<string, string>()).MateHome);
            var a = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 3 });
            var b = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 3 }.WorldFrom(o));
            Assert.That(b.Hash, Is.Not.EqualTo(a.Hash), "the option changes behaviour");
            Assert.IsNotNull(a.Kin);
            Assert.IsTrue(a.Founders.All(f => f.ContainsKey("mate_nights") && f.ContainsKey("children_outcome") && f.ContainsKey("fed_own_children")));
            Assert.Greater(a.Founders.Where(f => (bool)f["adult"]).Sum(f => ((SortedDictionary<string, int>)f["mate_nights"]).Values.Sum()), 0, "nights are recorded");
            // --kin-food 0|1 and --survival-first permille: parsed, default off, and each changes the run
            var k = HeuristicRun.D18Options(new Dictionary<string, string> { ["kin-food"] = "1", ["survival-first"] = "750" });
            Assert.IsFalse(k.D18Default); Assert.AreEqual(1, k.KinFood); Assert.AreEqual(750, k.SurvivalFirst);
            var sf = HeuristicRun.D18Options(new Dictionary<string, string> { ["survival-first"] = "400" });
            Assert.That(HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 3 }.WorldFrom(sf)).Hash, Is.Not.EqualTo(a.Hash), "survival first changes behaviour");
        }

        [Test]
        public void D18_FoodPortions_ARecipeBatchYieldsSeveralPortions()
        {
            // D15.4: --food-portions 4: every processed-food batch yields 4 portions (units made are multiples of 4); other recipes are unchanged
            // D30 WP1: portions act only under the historical food accounting (explicit servings ignore them; D30FoodAccountingTests)
            var o = HeuristicRun.D18Options(new Dictionary<string, string> { ["forage-stock"] = "10", ["forage-regen"] = "6", ["provision"] = "1", ["food-portions"] = "4", ["lean-reserve"] = "2", ["food-accounting"] = "legacy" });
            Assert.IsFalse(o.D18Default); Assert.AreEqual(4, o.FoodPortions); Assert.AreEqual(2, o.LeanReserve);
            var r = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 8, HqRadius = R10 }.WorldFrom(o));
            long M(string w) => r.Made.TryGetValue(w, out long v) ? v : 0;
            Assert.Greater(M("CookedFish") + M("Meat"), 0, "processed food is made");
            Assert.AreEqual(0, M("CookedFish") % 4); Assert.AreEqual(0, M("Meat") % 4);
            Assert.IsTrue(Workstations.IsMadeFood(Ware.CookedFish) && Workstations.IsMadeFood(Ware.Meat));
            Assert.IsFalse(Workstations.IsMadeFood(Ware.Roots) || Workstations.IsMadeFood(Ware.Plank) || Workstations.IsMadeFood(Ware.RawMeat));
        }

        [Test]
        public void D18_TradeOptions_AuditCountsAndSurplusOffersChangeTheRun()
        {
            var o = HeuristicRun.D18Options(new Dictionary<string, string> { ["surplus-offers"] = "1", ["trade-reach"] = "6" });
            Assert.IsFalse(o.D18Default); Assert.AreEqual(1, o.SurplusOffers); Assert.AreEqual(6, o.TradeReach);
            var off = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 4 });
            Assert.Greater(off.Social["audit_offer_no_want"], 0, "the audit counts decisions without a want");
            var on = HeuristicRun.Run(new HRunSpec { Seed = 900001, Tribes = 6, Days = 4 }.WorldFrom(o));
            Assert.That(on.Hash, Is.Not.EqualTo(off.Hash), "a wider trade reach changes the run");
        }

        static AcquisitionObserver Obs(HashSet<int> awake = null, int deadPerson = 7)
        {
            var bins = new Dictionary<int, int> { [100] = 10, [110] = 11 };
            return new AcquisitionObserver(new AcquisitionObserver.Facts
            {
                BuildingOfBin = b => bins.TryGetValue(b, out int x) ? x : 0,
                NightBuilding = _ => 0,
                Alive = id => id != deadPerson,
                AwakeNear = (id, b) => awake != null && awake.Contains(id),
            }, 100);
        }

        static ItemMoved Move(int lot, int into, Ware w, int n, HolderKind fk, int fid, HolderKind tk, int tid, MoveReason why, int parent = 0) =>
            new ItemMoved { Lot = lot, IntoLot = into, ParentLot = parent, Ware = w, Count = n, FromKind = fk, FromId = fid, ToKind = tk, ToId = tid, Reason = why, Actor = tk == HolderKind.Carry ? tid : fid };

        static long U(AcquisitionObserver o, string k) => o.UnitsByFate.TryGetValue(k, out long v) ? v : 0;

        [Test]
        public void D18_Acquisition_KindsAndFates()
        {
            var awake = new HashSet<int>();
            var o = Obs(awake);
            long t = 1000;
            // person 1 stocks building 10; its own withdrawal is ordinary; 1 unit eaten, 1 still held at the end
            o.OnEvent(new Deposited { Actor = 1, Building = 10, Ware = Ware.Bread, Units = 3 }, t);
            o.OnEvent(Move(5, 5, Ware.Bread, 2, HolderKind.Bin, 100, HolderKind.Carry, 1, MoveReason.Withdraw), t);
            o.OnEvent(new Consumed { Npc = 1, Lot = 5, Ware = Ware.Bread, Count = 1, Reason = ConsumeReason.Eaten }, t + 1);
            // person 2 takes from 1's store while 1 is awake beside it (coercive), then hands it to 3 (voluntary for 3)
            awake.Add(1);
            o.OnEvent(Move(6, 6, Ware.Bread, 1, HolderKind.Bin, 100, HolderKind.Carry, 2, MoveReason.Withdraw), t + 2);
            o.OnEvent(Move(6, 9, Ware.Bread, 1, HolderKind.Carry, 2, HolderKind.Carry, 3, MoveReason.HandOver), t + 3);
            awake.Clear();
            // person 8 takes from building 11 (stocked by 1, nobody near): an unfamiliar store; it deposits it
            o.OnEvent(new Deposited { Actor = 1, Building = 11, Ware = Ware.Log, Units = 1 }, t);
            o.OnEvent(Move(20, 20, Ware.Log, 1, HolderKind.Bin, 110, HolderKind.Carry, 8, MoveReason.Withdraw), t + 4);
            o.OnEvent(Move(20, 21, Ware.Log, 1, HolderKind.Carry, 8, HolderKind.Bin, 110, MoveReason.Deposit), t + 5);
            // 4 threatens 5; 5's held-out lot taken by 4 is yielded under threat; it becomes a recipe input
            o.OnEvent(new GestureMade { Speaker = 4, Target = 5, Act = GestureAct.Threaten }, t + 6);
            o.OnEvent(Move(30, 30, Ware.Plank, 2, HolderKind.Carry, 5, HolderKind.Carry, 4, MoveReason.HandOver), t + 7);
            o.OnEvent(Move(31, 32, Ware.Plank, 2, HolderKind.Carry, 4, HolderKind.Bin, 999, MoveReason.WorkInput, parent: 30), t + 8);
            // a grab from a sleeper (6, alive) is equipped; a grab from the dead (7) is dropped
            o.OnEvent(Move(40, 40, Ware.Spear, 1, HolderKind.Carry, 6, HolderKind.Carry, 4, MoveReason.Grab), t + 9);
            o.OnEvent(new Equipped { Actor = 4, Lot = 40, Ware = (short)Ware.Spear }, t + 10);
            o.OnEvent(Move(50, 50, Ware.Spear, 1, HolderKind.Carry, 7, HolderKind.Carry, 4, MoveReason.Grab), t + 11);
            o.OnEvent(Move(50, 50, Ware.Spear, 1, HolderKind.Carry, 4, HolderKind.Ground, 77, MoveReason.Drop), t + 12);
            // a hand-over long after a threat is voluntary; a ground pick-up is ordinary
            o.OnEvent(Move(60, 60, Ware.Log, 1, HolderKind.Carry, 5, HolderKind.Carry, 4, MoveReason.HandOver), t + 500);
            o.OnEvent(Move(70, 70, Ware.Log, 1, HolderKind.Ground, 3, HolderKind.Carry, 9, MoveReason.PickUp), t + 501);
            o.Finish();

            Assert.AreEqual(1, U(o, "store_familiar consumed")); Assert.AreEqual(1, U(o, "store_familiar held_at_end"));
            Assert.AreEqual(1, U(o, "store_others_present handed_on"));
            Assert.AreEqual(2, U(o, "handed_voluntarily held_at_end"), "3 still holds the bread it was handed (lot 9), 4 the log");
            Assert.AreEqual(1, U(o, "store_others_absent deposited"));
            Assert.AreEqual(2, U(o, "yielded_under_threat recipe_input"));
            Assert.AreEqual(1, U(o, "grab_from_sleeper equipped"));
            Assert.AreEqual(1, U(o, "grab_from_dead dropped"));
            Assert.AreEqual(1, o.Lots["ground_pickup"]);
            Assert.AreEqual(2, o.Lots["handed_voluntarily"]);
            Assert.AreEqual("coercive", AcquisitionObserver.GroupOf("yielded_under_threat"));
            Assert.AreEqual("ordinary", AcquisitionObserver.GroupOf("store_familiar"));
            Assert.AreEqual(500, o.ValueOf(Ware.Plank), "1 log -> 2 planks"); Assert.AreEqual(2000, o.ValueOf(Ware.CookedFish), "fish + log"); Assert.AreEqual(1000, o.ValueOf(Ware.Log));
            Assert.AreEqual(o.UnitsByFate.Values.Sum(), o.Units.Values.Sum(), "every acquired unit meets exactly one fate");
            var rep = o.Report(); Assert.IsTrue(rep.ContainsKey("groups"));
        }
    }
}
