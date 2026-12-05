using System.Collections.Generic;
using System.Linq;
using God.Runner.Tests.Support;
using God.Sim;
using God.Sim.Population;
using God.Sim.Learning;
using God.Sim.Unified;
using NUnit.Framework;
using static God.Runner.Tests.Support.UN3bWorld;
using Cat = God.Sim.Unified.Catalogue;
using TargetKind = God.Sim.Unified.TargetKind;
using BuildingDef = God.Sim.Unified.BuildingDef;
using Capabilities = God.Sim.Unified.Capabilities;

namespace God.Runner.Tests
{
    /// <summary>
    /// Phase 2 (D21.2): the data-driven mechanical test of the whole active catalogue. One case per generated row, so every row
    /// activated later is covered without new test code: every active recipe (inputs laid out, RecipeWork with design = the recipe
    /// id, outputs out and inputs spent), every self-use row (eat, treat, relief, play, wear, relieve outdoors, strike), every
    /// fixture row (installed in a communal hall, then used) and every tool multiplier (the row's duration with and without the
    /// tool). Scripted fixture mechanics with all twelve needs active (mask FFF); no brain is involved.
    /// </summary>
    [Parallelizable(ParallelScope.None)]
    public class CatalogueMechanicsTests
    {
        const ushort Hall = 2001;

        /// <summary>First effect kinds whose mechanics are proved by their own suites (collection, herding, forage, drinking at a point), not here.</summary>
        static readonly EffectKind[] CoveredElsewhere = { EffectKind.CollectRaw, EffectKind.Herd, EffectKind.Forage, EffectKind.DrinkWash };

        /// <summary>A row proved by its own suite: a CoveredElsewhere first effect, except P2-2's drink and wash from carried water or an installed container (checked here).</summary>
        static bool Elsewhere(InteractionDef r) =>
            r.Effects.Count > 0 && CoveredElsewhere.Contains(r.Effects[0].Kind) && !(r.Effects[0].Kind == EffectKind.DrinkWash && r.TargetKind != TargetKind.WaterPoint);

        /// <summary>P2-2: gives the person the first catalogue vessel (an object with its own Fill row), so it may hold water; returns the vessel lot.</summary>
        static int GiveVessel(PrimitiveFixture f, Npc a)
        {
            var v = Cat.Objects.FirstOrDefault(o => Vessels.CapOf(f.U.Book, o.Ware) > 0);
            Assert.IsNotNull(v, "a vessel in the catalogue (water is held only in vessels)");
            return Give(f, a, v.Ware, 1);
        }

        static PrimitiveFixture World()
        {
            var f = PrimitiveFixture.Create(61, 2, t =>
            {
                t.Unification.Needs.ActiveMask = 0xFFF;
                t.Population.CarryWeight = 40; t.Unification.UN5.CarryStrength = 40;
            });
            Rest(f);
            return f;
        }

        static int Interior0(PrimitiveFixture f) { for (int x = 0; x < f.Grid.Count; x++) if (Interior(f, x, 3) && Motor.Passable(f.S, x)) return x; Assert.Fail("interior node"); return -1; }

        static int Level(PrimitiveFixture f, Npc n, NeedChannel ch)
        {
            switch (ch)
            {
                case NeedChannel.Hunger: return n.Drives[Drive.Hunger] / 1000;
                case NeedChannel.Energy: return n.Drives[Drive.Fatigue] / 1000;
                case NeedChannel.Warmth: return n.Drives[Drive.Cold] / 1000;
                case NeedChannel.Safety: return n.Drives[Drive.Fear] / 1000;
                case NeedChannel.Pain: return n.Drives[Drive.Pain] / 1000;
                default: return f.Rec(n).NeedOf(ch);
            }
        }

        static void Press(PrimitiveFixture f, Npc n, NeedChannel ch)
        {
            if (ch == NeedChannel.Pain) { n.Injury = 300000; n.Drives[Drive.Pain] = 300000; return; }
            Needs.Apply(f.S, n, ch, 800);
        }

        static int Relieved(PrimitiveFixture f, Npc n, NeedChannel ch, int from) => f.Events.Skip(from).OfType<NeedRelieved>().Where(e => e.Actor == n.Id && e.Channel == ch).Sum(e => e.Amount);

        static byte SlotOf(BuildingDef b, EffectKind k) => b.Interactions.First(r => r.Effects.Count > 0 && r.Effects[0].Kind == k && (k != EffectKind.Install || r.Effects[0].A == 0)).Slot;

        // ---------------------------------------------------------------- case sources

        public static IEnumerable<TestCaseData> RecipeCases() =>
            Cat.Buildings.SelectMany(b => b.Recipes.Where(r => !r.Crop).Select(r => new TestCaseData(b.CatId, r.Id).SetName("Recipe_" + CatId.Code(b.CatId) + "_" + r.Id)));

        /// <summary>P2-3: one case per crop recipe (GrowTicks &gt; 0 at a Field building): planted, grown, harvested.</summary>
        public static IEnumerable<TestCaseData> CropCases() =>
            Cat.Buildings.SelectMany(b => b.Recipes.Where(r => r.Crop).Select(r => new TestCaseData(b.CatId, r.Id).SetName("Crop_" + CatId.Code(b.CatId) + "_" + r.Id)));

        public static IEnumerable<TestCaseData> RowCases()
        {
            foreach (var o in Cat.Objects)
                for (int i = 0; i < o.Interactions.Count; i++)
                {
                    var row = o.Interactions[i];
                    if (row.Effects.Count == 0 || Elsewhere(row)) continue;
                    yield return new TestCaseData(o.CatId, i).SetName("Row_" + CatId.Code(o.CatId) + "_" + i + "_" + row.Effects[0].Kind + "_" + row.TargetKind);
                }
        }

        /// <summary>P2-4: one case per tool multiplier entry (an entry per catalogue target).</summary>
        public static IEnumerable<TestCaseData> ToolCases() =>
            Cat.Objects.SelectMany(o => o.ToolMultiplier.Select((m, i) => new TestCaseData(o.CatId, i)
                .SetName("Tool_" + CatId.Code(o.CatId) + "_" + m.Effect + (m.Target != 0 ? "_" + m.Target : ""))));

        // ---------------------------------------------------------------- recipes

        [TestCaseSource(nameof(RecipeCases))]
        public void Recipe_InputsIn_OutputsOut(ushort station, ushort recipe)
        {
            var def = Cat.Building(station);
            var r = def.Recipes.First(x => x.Id == recipe);
            var f = World();
            int v = Interior0(f);
            var b = Build(f, station, v, (byte)System.Math.Max(1, (int)r.MinLevel)); // P2-3c: an upgrade's recipe runs at its level
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            int inBin = Workstations.InputBin(b), outBin = Workstations.OutputBin(b);
            foreach (var q in r.Inputs) GiveBin(f, inBin, q.Ware, q.Count);
            if (r.MinLevel > 1)
            {
                // P2-3c: one level lower the station does not offer it (the inputs stay where they are)
                b.Level = (byte)(r.MinLevel - 1);
                Assert.AreEqual(MotorStatus.NoInteraction, Use(f, a, T(TargetKind.Building, b.Id), 0, SlotOf(def, EffectKind.RecipeWork), recipe), "recipe " + recipe + " below level " + r.MinLevel);
                b.Level = r.MinLevel;
            }
            var wares = r.Inputs.Select(q => q.Ware).Concat(r.Outputs.Select(q => q.Ware)).Distinct().ToList();
            int Total(Ware w) => BinCount(f, inBin, w) + (outBin != inBin ? BinCount(f, outBin, w) : 0);
            var before = wares.ToDictionary(w => w, Total);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, b.Id), 0, SlotOf(def, EffectKind.RecipeWork), recipe), "work " + recipe + " at " + CatId.Code(station));
            Assert.AreEqual(1, f.Of<RecipeCompleted>().Count(e => e.Recipe == recipe && e.Building == b.Id), "the named recipe ran");
            foreach (var w in wares)
            {
                int spent = r.Inputs.Where(q => q.Ware == w).Sum(q => q.Count);
                int made = r.Outputs.Where(q => q.Ware == w).Sum(q => Workstations.OutCount(f.S, q));
                Assert.AreEqual(before[w] - spent + made, Total(w), w + ": inputs spent, outputs made");
            }
            foreach (var q in r.Outputs) Assert.GreaterOrEqual(BinCount(f, outBin, q.Ware), Workstations.OutCount(f.S, q), q.Ware + " lies in the output bin");
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- crops (P2-3)

        /// <summary>
        /// P2-3: a crop recipe: its inputs on the field's bench, Plant (design = the recipe id) spends them and puts the crop on a plot;
        /// harvesting before it is ripe is <c>NotEnough</c>; after GrowTicks of elapsed time (nobody working) the harvest yields the
        /// untended amounts (<see cref="Crops.Yield"/> with 0 tends: the seed handed back in full) into the output bin and frees the plot.
        /// </summary>
        [TestCaseSource(nameof(CropCases))]
        public void Crop_Planted_Grows_Harvested(ushort station, ushort recipe)
        {
            var def = Cat.Building(station);
            var r = def.Recipes.First(x => x.Id == recipe);
            Assert.IsTrue((def.Capabilities & Capabilities.Field) != 0, CatId.Code(station) + " is a field");
            var harvest = def.Interactions.First(x => x.Source == SourceReq.EmptyHand && x.Effects.Count > 0 && x.Effects[0].Kind == EffectKind.Harvest);
            var f = World();
            int v = Interior0(f);
            var b = Build(f, station, v, (byte)System.Math.Max(1, (int)r.MinLevel));
            var a = f.Person(0);
            SendAway(f, v, a);
            f.Place(a, f.Grid.Neighbour(v, 0));
            int inBin = Workstations.InputBin(b), outBin = Workstations.OutputBin(b);
            foreach (var q in r.Inputs) GiveBin(f, inBin, q.Ware, q.Count);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, b.Id), 0, SlotOf(def, EffectKind.Plant), recipe), "plant " + recipe + " at " + CatId.Code(station));
            foreach (var q in r.Inputs) Assert.AreEqual(0, BinCount(f, inBin, q.Ware), q.Ware + " planted");
            Assert.AreEqual(1, Crops.CountAt(f.U, b.Id), "one crop on the field");
            Assert.AreEqual(1, f.Of<CropPlanted>().Count(e => e.Recipe == recipe && e.Building == b.Id));
            Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, T(TargetKind.Building, b.Id), 0, harvest.Slot), "not ripe yet");
            P23CropTests.Pass(f, r.GrowTicks);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, b.Id), 0, harvest.Slot), "harvest " + recipe);
            foreach (var q in r.Outputs)
                Assert.AreEqual(Crops.Yield(f.S, r, q, 0, harvest.Effects[0].A), BinCount(f, outBin, q.Ware), q.Ware + ": the untended yield");
            Assert.AreEqual(0, Crops.CountAt(f.U, b.Id), "the plot is free again");
            Assert.IsEmpty(Bad(f));
        }

        // ---------------------------------------------------------------- object rows

        [TestCaseSource(nameof(RowCases))]
        public void Row_UseHasItsEffect(ushort cat, int index)
        {
            var o = Cat.Object(cat);
            var row = o.Interactions[index];
            var k = row.Effects[0].Kind;
            var f = World();
            int v = Interior0(f);
            var a = f.Person(0); var b = f.Person(1);
            SendAway(f, v, a, b);
            f.Place(a, f.Grid.Neighbour(v, 0)); f.Place(b, f.Grid.Neighbour(v, 1));
            f.U.Index.MarkDirty();
            if (row.TargetKind == TargetKind.Fixture) { Fixture(f, v, a, o, row); Assert.IsEmpty(Bad(f)); return; }
            if (k == EffectKind.Fill) { Fill(f, a, o, row); Assert.IsEmpty(Bad(f)); return; }
            if (k == EffectKind.Transport) { D30CatalogueBTests.VoyageRow(cat, row); return; } // D30: berths on the coast, not the interior
            if (k == EffectKind.Capture) { D30CatalogueBTests.CaptureRow(cat, row); return; } // D30: at a fisher's shelter on the coast

            if (row.Source == SourceReq.Ware && row.SourceArg == (int)Ware.Water) GiveVessel(f, a); // P2-2: water only in a vessel
            int lot = row.Source == SourceReq.Ware ? Give(f, a, (Ware)row.SourceArg, 2) : 0;
            Ware w = lot != 0 ? (Ware)row.SourceArg : Ware.None;
            var who = row.TargetKind == TargetKind.Npc ? b : a;
            var target = row.TargetKind == TargetKind.Npc ? T(TargetKind.Npc, b.Id) : T(TargetKind.Self, 0);
            int from = f.Events.Count;
            switch (k)
            {
                case EffectKind.Eat: case EffectKind.Treat: case EffectKind.NeedRelief: case EffectKind.Relieve: case EffectKind.Play:
                {
                    var chs = row.Effects.Where(e => e.Kind != EffectKind.Play).Select(e => (NeedChannel)e.A).ToList();
                    if (k == EffectKind.Play) chs.Add(NeedChannel.Fun);
                    foreach (var ch in chs) Press(f, who, ch);
                    var lv = chs.ToDictionary(ch => ch, ch => Level(f, who, ch));
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, target, lot, row.Slot), "use " + CatId.Code(cat) + " row " + index);
                    foreach (var ch in chs)
                    {
                        Assert.Greater(Relieved(f, who, ch, from), 0, ch + " relieved");
                        Assert.Less(Level(f, who, ch), lv[ch], ch + " fell");
                    }
                    bool consumed = k == EffectKind.Eat || k == EffectKind.Treat;
                    if (lot != 0) Assert.AreEqual(consumed ? 1 : 2, CarryCount(a, w), consumed ? "one unit used up" : "a durable good is kept");
                    break;
                }
                case EffectKind.Equip:
                {
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, target, lot, row.Slot), "wear");
                    var e = row.Effects[0];
                    bool armed = EquipHandler.SlotOf(f.U.Book, o.Ware) == WornSlot.Offensive; // P2-4 (D25.15): one offensive, one defensive slot
                    Assert.AreEqual(lot, armed ? f.Rec(a).Armed : f.Rec(a).Equipped, armed ? "worn in the offensive slot" : "worn in the defensive slot");
                    Assert.AreEqual(0, armed ? f.Rec(a).Equipped : f.Rec(a).Armed, "the other slot stays free");
                    Assert.AreEqual(System.Math.Min(1000, (int)e.B), EquipHandler.WornPermille(f.S, a, (NeedChannel)e.A), "the row's B slows its channel");
                    Assert.AreEqual(armed ? 0 : o.Defence, EquipHandler.WornDefence(f.S, a), "the object's defence");
                    if (armed)
                    {
                        // an armed weapon strikes with its attack from the empty hand
                        int h0 = b.Health, from2 = f.Events.Count;
                        Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Npc, b.Id), 0, 3), "empty-hand strike while armed");
                        Assert.AreEqual(o.StrikeAttack, f.Events.Skip(from2).OfType<Struck>().Single().Attack, "the armed weapon's attack");
                        Assert.Less(b.Health, h0);
                    }
                    break;
                }
                case EffectKind.DrinkWash:
                {
                    // P2-2: carried water drunk or washed with: one unit used up, the channel falls as at a point
                    var ch = row.Effects[0].A == 0 ? NeedChannel.Thirst : NeedChannel.Hygiene;
                    Press(f, a, ch);
                    int lv = Level(f, a, ch);
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, target, lot, row.Slot), "use carried water " + CatId.Code(cat) + " row " + index);
                    Assert.Less(Level(f, a, ch), lv, ch + " fell");
                    Assert.AreEqual(1, CarryCount(a, w), "one unit of water used up");
                    Assert.AreEqual(1, f.S.Population.Ledger.ConsumedBy(row.Effects[0].A == 0 ? ConsumeReason.Drunk : ConsumeReason.Washed, Ware.Water), "booked as drunk or washed");
                    break;
                }
                case EffectKind.Strike:
                {
                    int h0 = b.Health, i0 = b.Injury;
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, target, lot, row.Slot), "strike");
                    Assert.IsTrue(b.Health < h0 || b.Injury > i0, "the blow lands");
                    break;
                }
                case EffectKind.Shoot:
                {
                    // D30 WP1: no ammunition, no shot; with it, one unit lands on the target's node and the blow lands
                    var ammo = (Ware)row.Effects[0].A;
                    Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, target, lot, row.Slot), "no ammunition carried");
                    Give(f, a, ammo, 2);
                    int h0 = b.Health, i0 = b.Injury;
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, target, lot, row.Slot), "shoot");
                    Assert.IsTrue(b.Health < h0 || b.Injury > i0, "the shot lands");
                    Assert.AreEqual(1, CarryCount(a, ammo), "one unit of ammunition left the carry");
                    Assert.AreEqual(2, CarryCount(a, w), "the launcher is kept");
                    break;
                }
                case EffectKind.Inscribe:
                {
                    // D30 WP2: a count (A 1) on a lot in reach, or a mark (A 0) on a node with a building, is written on the token
                    TargetRef on;
                    if (row.Effects[0].A == Inscription.Count) on = T(TargetKind.Lot, Goods.Produce(f.S, null, Holder.Ground(a.Node), Ware.Log, 3, -1, 0, Owner.None, ProduceReason.Placed, 0, 0));
                    else { var hall = Build(f, Hall, v); on = T(TargetKind.Node, hall.Node); }
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, on, lot, row.Slot), "inscribe " + CatId.Code(cat));
                    Assert.IsTrue(Inscriptions.Of(f.S, lot, out var x), "the token carries a record");
                    Assert.AreEqual(row.Effects[0].A, x.Kind);
                    break;
                }
                case EffectKind.ReadRecord:
                {
                    // D30 WP2: a blank token reads nothing; a written one puts its place into the reader's memory
                    Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, target, lot, row.Slot), "a blank token");
                    var hall = Build(f, Hall, v);
                    Inscriptions.Put(f.S, new Inscription { Lot = lot, Node = hall.Node, Class = hall.Cat });
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, target, lot, row.Slot), "read " + CatId.Code(cat));
                    Assert.IsTrue(f.U.PersonOf(a.Id).Brain.Places.Any(p => p.Node == hall.Node && p.Class == hall.Cat), "the place is remembered");
                    break;
                }
                default:
                    Assert.Fail("Phase 2: no mechanical check for first effect " + k + " of " + CatId.Code(cat) + " row " + index + ": add one");
                    break;
            }
            Assert.IsEmpty(Bad(f));
        }

        /// <summary>
        /// P2-2: a vessel's Fill row: at a fresh water point the carried vessel is filled to what it holds (or the carry's weight allows),
        /// booked as drawn; at a salt point nothing is drawn.
        /// </summary>
        static void Fill(PrimitiveFixture f, Npc a, ObjectDef o, InteractionDef row)
        {
            Assert.AreEqual(SourceReq.Tool, row.Source, "a Fill row is used with the vessel in hand");
            int cap = Vessels.CapOf(f.U.Book, o.Ware);
            Assert.AreEqual(row.Effects[0].B, cap, CatId.Code(o.CatId) + ": the vessel holds its Fill row's B");
            var pt = f.U.WaterPoints.FirstOrDefault(x => x.Fresh && StandNear(f, x.Node, row.Reach) >= 0);
            Assert.IsNotNull(pt, "a fresh water point with a standing place in reach");
            f.Place(a, StandNear(f, pt.Node, row.Reach)); f.U.Index.MarkDirty();
            int lot = Give(f, a, o.Ware, 1);
            Assert.AreEqual(cap, Vessels.Room(f.S, a), "an empty vessel");
            int expect = PopulationModule.Room(f.S, a, Ware.Water); // the vessel's capacity, or less when the carry's weight binds
            Assert.Greater(expect, 0); Assert.LessOrEqual(expect, cap);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.WaterPoint, pt.Id), lot, row.Slot), "fill " + CatId.Code(o.CatId));
            Assert.AreEqual(expect, CarryCount(a, Ware.Water), "filled to what the vessel holds");
            Assert.AreEqual(expect, f.S.Population.Ledger.ProducedBy(ProduceReason.Drawn, Ware.Water), "booked as drawn");
            Assert.AreEqual(MotorStatus.NoRoom, Use(f, a, T(TargetKind.WaterPoint, pt.Id), lot, row.Slot), "a full vessel draws no more");
            var salt = f.U.WaterPoints.FirstOrDefault(x => !x.Fresh && StandNear(f, x.Node, row.Reach) >= 0);
            if (salt != null)
            {
                f.Place(a, StandNear(f, salt.Node, row.Reach)); f.U.Index.MarkDirty();
                Assert.AreNotEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.WaterPoint, salt.Id), lot, row.Slot), "salt water is not drawn");
            }
        }

        /// <summary>A passable land node within <paramref name="reach"/> of <paramref name="node"/> (-1 none).</summary>
        static int StandNear(PrimitiveFixture f, int node, int reach)
        {
            var g = f.Grid;
            for (int n = 0; n < g.Count; n++) if (g.IsLand(n) && g.Distance(n, node) <= reach && Motor.Passable(f.S, n)) return n;
            return -1;
        }

        /// <summary>A fixture row: the furnishing (the row's target object) installed in a communal hall, then used.</summary>
        static void Fixture(PrimitiveFixture f, int v, Npc a, ObjectDef o, InteractionDef row)
        {
            var hall = Build(f, Hall, v);
            var hdef = Cat.Building(Hall);
            var furn = Cat.Object(row.TargetCat);
            int fl = Give(f, a, furn.Ware, 1);
            Assert.AreEqual(MotorStatus.Accepted, Use(f, a, T(TargetKind.Building, hall.Id), fl, SlotOf(hdef, EffectKind.Install)), "install " + CatId.Code(furn.CatId) + " in the hall");
            Assert.AreEqual(0, CarryCount(a, furn.Ware), "installed");
            var fx = T(TargetKind.Fixture, fl);
            var k = row.Effects[0].Kind;
            var chs = row.Effects.Where(e => e.Kind == EffectKind.NeedRelief || e.Kind == EffectKind.Relieve).Select(e => (NeedChannel)e.A).ToList();
            foreach (var ch in chs) Press(f, a, ch);
            var lv = chs.ToDictionary(ch => ch, ch => Level(f, a, ch));
            int from = f.Events.Count;
            switch (k)
            {
                case EffectKind.Install: // uninstall (A 1)
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, row.Slot), "uninstall");
                    Assert.AreEqual(1, CarryCount(a, furn.Ware), "back in the carry");
                    return;
                case EffectKind.Occupy:
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, row.Slot), "occupy");
                    Assert.IsNotNull(Occupancy.Of(f.U, a.Id), "lying or sitting on it");
                    f.Step(row.Ticks * 2 + 1);
                    break;
                case EffectKind.NeedRelief: case EffectKind.Relieve:
                {
                    // D27 batch B: a row that also spends the fixture's water (DrinkWash) needs it filled first; dry it refuses
                    bool usesWater = row.Effects.Any(e => e.Kind == EffectKind.DrinkWash);
                    ContainerRec box = null;
                    if (usesWater)
                    {
                        Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, fx, 0, row.Slot), "dry: " + CatId.Code(furn.CatId) + " needs its water");
                        var dep = Cat.Objects.SelectMany(x => x.Interactions).First(r => r.TargetKind == TargetKind.Fixture && r.TargetCat == furn.CatId && r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Deposit);
                        GiveVessel(f, a);
                        int wl = Give(f, a, Ware.Water, 2);
                        Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, wl, dep.Slot), "pour water into the installed " + CatId.Code(furn.CatId));
                        box = Fixtures.ContainerOf(f.U, fl);
                        foreach (var ch in chs) Press(f, a, ch);
                        foreach (var ch in chs) lv[ch] = Level(f, a, ch);
                    }
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, row.Slot), "use the installed " + CatId.Code(furn.CatId));
                    if (usesWater) Assert.AreEqual(1, Vessels.InBin(f.S, box.Bin), "one unit of its water used up");
                    break;
                }
                case EffectKind.DrinkWash:
                {
                    // P2-2: an installed water container: empty it refuses; filled, one use takes one unit of its water
                    Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, fx, 0, row.Slot), "an empty container");
                    var dep = Cat.Objects.SelectMany(x => x.Interactions).First(r => r.TargetKind == TargetKind.Fixture && r.TargetCat == furn.CatId && r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Deposit);
                    GiveVessel(f, a);
                    int wl = Give(f, a, Ware.Water, 2);
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, wl, dep.Slot), "pour water into the installed " + CatId.Code(furn.CatId));
                    var box = Fixtures.ContainerOf(f.U, fl);
                    Assert.AreEqual(2, Vessels.InBin(f.S, box.Bin), "the container holds the water");
                    var ch = row.Effects[0].A == 0 ? NeedChannel.Thirst : NeedChannel.Hygiene;
                    Press(f, a, ch);
                    int lv0 = Level(f, a, ch);
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, row.Slot), "use the installed " + CatId.Code(furn.CatId));
                    Assert.Less(Level(f, a, ch), lv0, ch + " fell");
                    Assert.AreEqual(1, Vessels.InBin(f.S, box.Bin), "one unit used up");
                    break;
                }
                case EffectKind.Deposit:
                {
                    Ware w = row.Source == SourceReq.Ware ? (Ware)row.SourceArg : Ware.Log;
                    if (w == Ware.Water) GiveVessel(f, a); // P2-2: water only in a vessel
                    int lot = Give(f, a, w, 1);
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, lot, row.Slot), "deposit " + w + " into the installed " + CatId.Code(furn.CatId));
                    Assert.AreEqual(0, CarryCount(a, w), "deposited");
                    break;
                }
                case EffectKind.Capture: // D30: the row needs its living animal kept in the fixture's water
                {
                    var live = (Ware)row.Effects[0].A;
                    Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, fx, 0, row.Slot), "nothing kept in " + CatId.Code(furn.CatId));
                    var deps = Cat.Objects.SelectMany(x => x.Interactions).Where(r => r.TargetKind == TargetKind.Fixture && r.TargetCat == furn.CatId && r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Deposit).ToList();
                    GiveVessel(f, a);
                    int wl = Give(f, a, Ware.Water, 2);
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, wl, deps.First(r => r.Effects[0].A == (short)Ware.Water).Slot), "pour water in");
                    Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, fx, 0, row.Slot), "water but no " + live);
                    int ll = Give(f, a, live, 1);
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, ll, deps.First(r => r.Effects[0].A == (short)live).Slot), "keep the " + live + " there");
                    foreach (var ch in chs) Press(f, a, ch);
                    foreach (var ch in chs) lv[ch] = Level(f, a, ch);
                    from = f.Events.Count;
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, row.Slot), "use the installed " + CatId.Code(furn.CatId));
                    break;
                }
                case EffectKind.Train: // D27 batch C: practice for Energy
                {
                    var ua = f.U.PersonOf(a.Id); var tr = row.Effects[0];
                    int before = tr.A == TrainHandler.Strike ? ua.StrikePractice : ua.EvadePractice, fat = a.Drives[Drive.Fatigue];
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, row.Slot), "train at the installed " + CatId.Code(furn.CatId));
                    Assert.AreEqual(before + tr.B, tr.A == TrainHandler.Strike ? ua.StrikePractice : ua.EvadePractice, "practice gained");
                    Assert.GreaterOrEqual(a.Drives[Drive.Fatigue] - fat, tr.C * 1000, "the session tires");
                    break;
                }
                case EffectKind.Sound: // D30 WP2: the alarm reaches another person within its range
                {
                    var other = f.People().First(n => n.Id != a.Id);
                    f.Place(other, a.Node); f.U.Index.MarkDirty();
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, row.Slot), "sound the installed " + CatId.Code(furn.CatId));
                    Assert.IsTrue(f.U.PersonOf(other.Id).Brain.Places.Any(p => p.Class == furn.CatId), "the hearer remembers the alarm");
                    break;
                }
                case EffectKind.Inscribe: // D30 Job 3: a name on an installed fixture needs a dead person the writer knows
                {
                    Assert.AreEqual(Inscription.Identity, row.Effects[0].A);
                    Assert.AreEqual(MotorStatus.NotEnough, Use(f, a, fx, 0, row.Slot), "no dead person known: nothing to name");
                    var dead = f.People().First(n => n.Id != a.Id);
                    God.Sim.Social.SocialMemory.Touch(a.Mind.Social, dead.Id, (int)f.S.Tick, 1200, 0, 300, out _, out _);
                    PopulationModule.Kill(f.S, new EventBuffer { CurrentTick = f.S.Tick }, dead, DeathCause.Accident);
                    Assert.AreEqual(MotorStatus.Accepted, Use(f, a, fx, 0, row.Slot), "name the dead on the installed " + CatId.Code(furn.CatId));
                    Assert.IsTrue(Inscriptions.Of(f.S, fx.Id, out var rec) && rec.Person == dead.Id, "the record names them");
                    break;
                }
                default:
                    Assert.Fail("Phase 2: no mechanical check for fixture effect " + k + " of " + CatId.Code(o.CatId) + ": add one");
                    break;
            }
            foreach (var ch in chs)
            {
                Assert.Greater(Relieved(f, a, ch, from), 0, ch + " relieved by the installed " + CatId.Code(furn.CatId));
                Assert.Less(Level(f, a, ch), lv[ch], ch + " fell");
            }
        }

        // ---------------------------------------------------------------- tools

        /// <summary>
        /// P2-4: every tool multiplier entry shortens the rows it targets: the tool rows (Source Tool = this object) whose effects include
        /// the entry's effect and whose target the entry admits (target 0: any; a building or object id: that target; a recipe id: its
        /// station, with that recipe selected). The base is the row's ticks, or for a RecipeWork row with Ticks 0 the recipe's labour
        /// (the tool applies after it); the duration is base x the best admitted permille, at least 1, and shorter than the base. A
        /// recipe-targeted entry leaves the station's other recipes at full labour unless another entry admits them.
        /// </summary>
        [TestCaseSource(nameof(ToolCases))]
        public void Tool_ShortensItsRows(ushort cat, int index)
        {
            var o = Cat.Object(cat);
            var m = o.ToolMultiplier[index];
            var book = InteractionBook.Default;
            bool IsRecipe(ushort id) => Cat.Recipes.Any(x => x.Id == id);
            bool Admits(InteractionDef r) => m.Target == 0 || r.TargetCat == m.Target || IsRecipe(m.Target) && Cat.Building(r.TargetCat)?.Recipes.Any(x => x.Id == m.Target) == true;
            var rows = Cat.Objects.SelectMany(x => x.Interactions).Concat(Cat.Buildings.SelectMany(x => x.Interactions))
                .Where(r => r.Source == SourceReq.Tool && r.SourceArg == cat && r.Effects.Any(e => e.Kind == m.Effect) && Admits(r)).ToList();
            Assert.IsNotEmpty(rows, CatId.Code(cat) + ": a tool row uses its " + m.Effect + " multiplier (target " + m.Target + ")");
            foreach (var r in rows)
            {
                bool plant = r.Effects[0].Kind == EffectKind.Plant; // P2-3: a Plant row with Ticks 0 runs its crop's labour like a RecipeWork row
                bool recipeRow = r.Ticks == 0 && (r.Effects[0].Kind == EffectKind.RecipeWork || plant);
                var recipes = recipeRow ? Cat.Building(r.TargetCat).Recipes.Where(x => x.Crop == plant && (m.Target == 0 || m.Target == r.TargetCat || x.Id == m.Target)).ToList() : new List<RecipeDef> { null };
                Assert.IsNotEmpty(recipes, "a recipe the entry applies to");
                foreach (var rec in recipes)
                {
                    int b = rec != null ? rec.LabourTicks : r.Ticks;
                    ushort rid = rec != null ? rec.Id : (ushort)0;
                    if (!recipeRow) Assert.Greater(r.Ticks, 1, "a timed row");
                    int pm = o.ToolMultiplier.Where(x => r.Effects.Any(e => e.Kind == x.Effect) && (x.Target == 0 || x.Target == r.TargetCat || rid != 0 && x.Target == rid)).Min(x => (int)x.Permille);
                    Assert.LessOrEqual(pm, m.Permille);
                    int bare = Resolver.ToolTicks(book, r, Ware.None, 0, r.TargetCat, rid, b), with = Resolver.ToolTicks(book, r, o.Ware, 1, r.TargetCat, rid, b);
                    Assert.AreEqual(System.Math.Max(1, b), bare, "an empty hand: the base");
                    Assert.AreEqual(System.Math.Max(1, b * pm / 1000), with, "base x permille");
                    Assert.Less(with, bare, "the tool shortens the work");
                }
                if (recipeRow && IsRecipe(m.Target))
                    foreach (var other in Cat.Building(r.TargetCat).Recipes.Where(x => x.Id != m.Target && !o.ToolMultiplier.Any(y => y.Target == 0 || y.Target == r.TargetCat || y.Target == x.Id)))
                        Assert.AreEqual(other.LabourTicks, Resolver.ToolTicks(book, r, o.Ware, 1, r.TargetCat, other.Id, other.LabourTicks), "another recipe of the station: full labour (" + other.Id + ")");
            }
        }

        // ---------------------------------------------------------------- coverage

        [Test]
        public void Coverage_EveryActiveRowHasAMechanicalCase()
        {
            int recipes = RecipeCases().Count(), crops = CropCases().Count(), rows = RowCases().Count(), tools = ToolCases().Count();
            TestContext.WriteLine("mechanical cases: " + recipes + " recipes, " + crops + " crops, " + rows + " object rows, " + tools + " tool multipliers");
            Assert.AreEqual(Cat.Recipes.Count, recipes + crops, "every recipe (P2-3: a crop is a crop case)");
            // P2-3: every field offers plots, a plant and a harvest row, and grows only crops
            foreach (var b in Cat.Buildings.Where(x => (x.Capabilities & Capabilities.Field) != 0))
            {
                Assert.Greater(b.Levels[0].Plots, 0, CatId.Code(b.CatId) + " plots");
                Assert.IsTrue(b.Recipes.Count > 0 && b.Recipes.All(x => x.Crop), CatId.Code(b.CatId) + " grows crops only");
                Assert.IsTrue(b.Interactions.Any(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Plant), CatId.Code(b.CatId) + " plant row");
                Assert.IsTrue(b.Interactions.Any(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Harvest), CatId.Code(b.CatId) + " harvest row");
            }
            int elsewhere = Cat.Objects.Sum(o => o.Interactions.Count(Elsewhere));
            Assert.AreEqual(Cat.Objects.Sum(o => o.Interactions.Count), rows + elsewhere, "every object row is a case or a collection/forage/drink row");
            // every workstation offers a work row and at least one recipe
            foreach (var b in Cat.Buildings.Where(x => (x.Capabilities & Capabilities.Workstation) != 0))
            {
                Assert.IsNotEmpty(b.Recipes, CatId.Code(b.CatId) + " recipes");
                Assert.IsTrue(b.Interactions.Any(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.RecipeWork), CatId.Code(b.CatId) + " work row");
            }
            // every level material has a contribute row
            foreach (var b in Cat.Buildings)
                foreach (var l in b.Levels)
                    foreach (var q in l.Materials)
                        Assert.IsTrue(b.Interactions.Any(r => r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Contribute && r.Effects[0].A == (short)q.Ware), CatId.Code(b.CatId) + " contribute " + q.Ware);
        }
    }
}
