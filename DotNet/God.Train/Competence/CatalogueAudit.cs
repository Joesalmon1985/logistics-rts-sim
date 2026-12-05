using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Train.Heuristic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TargetKind = God.Sim.Unified.TargetKind;
using BuildingDef = God.Sim.Unified.BuildingDef;

namespace God.Train.Competence
{
    /// <summary>
    /// D30 WP6: the six-column catalogue audit (<c>god-train row-status</c>; the E1 table is <c>--e1 1</c>). Every object, building and
    /// recipe row gets six cells, each yes / partial / no with its own evidence, never inferred from another column:
    /// <list type="number">
    /// <item><b>Defined</b>: a catalogue.json row and generated code (<see cref="Catalogue"/>).</item>
    /// <item><b>Mechanically functional</b>: a mechanical fixture run (the competence chains and station families, scripted through the
    /// controls, brain off) actually produced, placed or used it, read from <c>out/competence/competence*.json</c>; the fixture is named.</item>
    /// <item><b>Physically reachable</b>: a fixpoint over a shipped scenario as it is built (the settlement tier's worlds, nobody added,
    /// nothing injected): the buildings standing at tick 0, forage places, raw nodes and fresh water present, the designs and recipes some
    /// person knows, a legal node for each design (Sites.SiteStatus), level materials and recipe inputs reachable in turn. Reached only
    /// through the scenario's starting stock = partial.</item>
    /// <item><b>Supported by the planner</b>: the default heuristic (no options) can form the intention: CatalogueMeans lists the means
    /// (a producer row, a recipe, a design's place and labour rows) and the planner values it; the means is named.</item>
    /// <item><b>Autonomously demonstrated</b>: the individual tier's autonomous runs (one heuristic person, unaided) made or used it, per
    /// seed, K/N.</item>
    /// <item><b>Integrated into a functioning economy</b>: made or used in the main arm of a community or settlement run, K/N worlds.</item>
    /// </list>
    /// Usage: <c>god-train row-status [--in out/competence] [--out docs/unification/catalogue] [--worlds one,two,three] [--seed 900001]</c>.
    /// </summary>
    public static class CatalogueAudit
    {
        public const string Yes = "yes", Partial = "partial", No = "no", NotMeasured = "not measured";

        public sealed class Inputs
        {
            public List<string> Files = new List<string>();
            public List<(string fixture, Evidence ev)> Mech = new List<(string, Evidence)>();
            public SortedDictionary<long, List<(string chain, Evidence ev)>> Auto = new SortedDictionary<long, List<(string, Evidence)>>();
            public List<(string world, Evidence ev)> Integ = new List<(string, Evidence)>();
            /// <summary>Catalogue A and B functions with their named NUnit fixtures (the command adds <see cref="BatchFunctions"/>).</summary>
            public List<BatchFunction> Named = new List<BatchFunction>();
        }

        /// <summary>D30 catalogue A and B: one function made mechanically functional by a catalogue batch, with the scripted NUnit fixtures
        /// that prove it (twelve primitive controls, brain off) and what the planner would need (copied from D30_CATALOGUE_A.md /
        /// D30_CATALOGUE_B.md). <see cref="RowOnlyThis"/>: the row's only function is this one, so its planner cell reads no with the
        /// need until a run shows otherwise; otherwise the row keeps its own planner cell and the function is noted on it.</summary>
        public sealed class BatchFunction
        {
            public string Batch, Function, TestClass, PlannerNeed;
            public string[] Rows, Tests;
            public bool RowOnlyThis;
            public BatchFunction(string batch, string function, string[] rows, string testClass, string[] tests, string need, bool rowOnlyThis)
            { Batch = batch; Function = function; Rows = rows; TestClass = testClass; Tests = tests; PlannerNeed = need; RowOnlyThis = rowOnlyThis; }
        }

        const string CatA = "D30CatalogueATests", CatB = "D30CatalogueBTests";

        /// <summary>The functions catalogue A (d30-cata) and B (d30-catb) made mechanically functional (merged on unity/poc b3b80c04; market and memorial stone on 9ab399c8).
        /// Rows are "OBJ-nnn", "BLD-nnn" or "R:recipe". Mechanical and reachable only: the planner, autonomous and integrated cells of the
        /// function read no until a run shows otherwise.</summary>
        public static readonly BatchFunction[] BatchFunctions =
        {
            new BatchFunction("A", "Shoot: bow (range 3) with arrows; a spent arrow lies on the target's node", new[] { "OBJ-078", "OBJ-139", "R:1139" }, CatA,
                new[] { "Fixture_Bow_ArrowsCrafted_ShotInRange_RefusedOutOfRange_ArrowPickedUp", "Fixture_Shot_AtATargetBehindCover_TakesTheCoverOff", "Fixture_Shot_SaveLoadSameHash" },
                "a Shoot branch next to StrikeRow(): a carried launcher, its ammunition in the carry, the target within the row's reach; make arrows when a bow is carried and none are", true),
            new BatchFunction("A", "Shoot: sling (range 2) with stones", new[] { "OBJ-079" }, CatA,
                new[] { "Fixture_Sling_NeedsAStone_RangeTwo_WrongAmmunitionRefused" }, "as the bow (a Shoot branch; stones as ammunition)", true),
            new BatchFunction("A", "Message token: Inscribe (mark a place) and ReadRecord (into place memory)", new[] { "OBJ-130" }, CatA,
                new[] { "Fixture_MessageToken_Marked_HandedOver_Read", "Fixture_Record_HashedAndSaved" },
                "carry a marked token to a person who lacks the place; read a token one carries", true),
            new BatchFunction("A", "Tally token: Inscribe (count a lot) and ReadRecord", new[] { "OBJ-094" }, CatA,
                new[] { "Fixture_TallyToken_CountsALot_RecordEndsWithTheToken" }, "count a store before leaving it; read a token one carries", true),
            new BatchFunction("A", "Rattle alarm: Sound wakes and alarms everyone within 6", new[] { "OBJ-096", "R:1096" }, CatA,
                new[] { "Fixture_RattleAlarm_WakesAndAlarmsWithinRange_NotBeyond" }, "shake it when an attacker is seen near the settlement", true),
            new BatchFunction("A", "Watch post (fire warning station): Occupy adds vantage 4 to the watcher's sight", new[] { "OBJ-128", "R:1128" }, CatA,
                new[] { "Fixture_FireWatch_TheWatcherSeesFurther" }, "stand watch; the warning itself is the existing GESTURE or the rattle alarm", true),
            new BatchFunction("A", "Stall exchange: Offer at the stall, Accept, both TAKEs are hand-overs", new[] { "OBJ-111" }, CatA,
                new[] { "Fixture_Stall_OfferDisplayed_AcceptHeldOut_BothTakesAreHandOvers", "Fixture_Stall_OfferNeedsTheSellerAtTheStall_OtherTakesAreWithdrawals" },
                "the exchange entry points (GESTURE Offer at the stall with a correlation id, Accept holding out the payment, TAKE what is held out)", false),
            new BatchFunction("A", "Shared play: a second player's own game relieves Social for both", new[] { "OBJ-098" }, CatA,
                new[] { "Fixture_StrategyBoard_SharedPlayNeedsASecondPlayer" }, "play next to someone who plays", false),
            new BatchFunction("A", "Hunting spear on rabbit: Forage tool multiplier x0.7 (provisional); the spear is kept", new[] { "OBJ-020" }, CatA,
                new[] { "Fixture_HuntingSpear_CatchesRabbitsFaster" }, "USE the spear on a rabbit forage place; the hunter's hut makes raw meat of the rabbit", false),
            new BatchFunction("A", "Market: a settlement building whose function is 6 fixture slots; an offer at a stall in it is seen by everyone present", new[] { "BLD-036" }, CatA,
                new[] { "Catalogue_Market_AFixtureVenue_WorkbookCost", "Fixture_Market_StrangersExchange_OfferSeenByEveryonePresent" },
                "go to a known market to offer or look for offers; it needs Mortar and Blackwood, behind the brain's depth-2 material gate", true),
            new BatchFunction("A", "Memorial stone: name-the-dead (Inscribe) records a dead person the writer knows; a reader remembers the place and the person", new[] { "OBJ-115" }, CatA,
                new[] { "Fixture_MemorialStone_NamesTheDead_ReaderRemembers" }, "name a dead relative; remember at a stone", false),
            new BatchFunction("B", "Ferry: made at the ferry yard, installed at a berth, loaded, sailed over water, unloaded (24-unit hold)", new[] { "OBJ-073", "R:1073" }, CatB,
                new[] { "Fixture_Ferry_MadeInstalledLoadedSailedUnloaded_ThroughPrimitiveControls", "Fixture_Ferry_Refusals_FullBerth_InlandBerth_Dry" },
                "a movement edge between known berths with a vessel moored at the departure berth (row ticks + water steps x B) and a free slot at the destination; cargo plans: deposit into the hold, sail, TAKE out", true),
            new BatchFunction("B", "Ship: sails faster with a 60-unit hold; the voyage is saved", new[] { "OBJ-074", "R:1074" }, CatB,
                new[] { "Fixture_Ship_SailsFasterWithALargerHold_AndTheVoyageIsSaved" }, "as the ferry", true),
            new BatchFunction("B", "Ferry yard: the ferry's workstation and berth", new[] { "BLD-015" }, CatB,
                new[] { "Fixture_Ferry_MadeInstalledLoadedSailedUnloaded_ThroughPrimitiveControls" }, "build the vessel (recipe 1073), TAKE it (dragged), install it at a berth (slot 2)", true),
            new BatchFunction("B", "Shipyard: the ship's workstation and berth", new[] { "BLD-020" }, CatB,
                new[] { "Fixture_Ship_SailsFasterWithALargerHold_AndTheVoyageIsSaved" }, "build the vessel (recipe 1074), TAKE it (dragged), install it at a berth (slot 2)", true),
            new BatchFunction("B", "Port: 4 berths and storage 30", new[] { "BLD-050" }, CatB,
                new[] { "Fixture_Ferry_MadeInstalledLoadedSailedUnloaded_ThroughPrimitiveControls", "Fixture_Ferry_Refusals_FullBerth_InlandBerth_Dry" },
                "a berth with 4 slots and storage 30: a destination worth reaching for its store", true),
            new BatchFunction("B", "Passengers: board a moored vessel (ferry 4, ship 10 places) and cross with it", new[] { "OBJ-073", "OBJ-074" }, CatB,
                new[] { "Fixture_Ferry_CarriesAPassengerAboard_TheOperatorWorksTheCrossing" }, "board (Fixture slot 3), wait, step off; who owns the voyage is a social question", true),
            new BatchFunction("B", "Fish basin: made at the pottery, installed, filled with water, stocked with a living fish, watched for Fun", new[] { "OBJ-086", "R:1086" }, CatB,
                new[] { "Fixture_LiveFish_CapturedInWater_StockedInABasin_WatchedForFun_DiesWhenTheBasinRunsDry" },
                "make it at the pottery, install it, fill it with water and stock a living fish; keep its water topped up", true),
            new BatchFunction("B", "Living display fish: captured alive in water near a fisher's shelter; dies out of water at the day end", new[] { "OBJ-087" }, CatB,
                new[] { "Fixture_LiveFish_CapturedInWater_StockedInABasin_WatchedForFun_DiesWhenTheBasinRunsDry", "Fixture_LiveFish_CarriedWithoutWater_DiesAtTheDayEnd_WithWaterLives" },
                "carry water in a vessel, then capture at the fish node near a fisher's shelter; keep it in water before the day end", true),
            new BatchFunction("B", "Cattle draught: a led animal is a plough (Plant x0.4 at the farm)", new[] { "OBJ-072" }, CatB,
                new[] { "Fixture_Draught_LedCattle_PloughsAFarmPlot_SowingTakesFewerTicks" }, "lead a cattle (Herd) and use it as the source of the farm's sow row; its value is the time saved per sowing", false),
            new BatchFunction("B", "Shearing keeps the sheep: the same lot comes back with 2 wool", new[] { "OBJ-042", "R:1056" }, CatB,
                new[] { "Fixture_Shearing_KeepsTheSameSheep_TwoWool_NoSheepConsumedOrMade" }, "shear without losing the sheep: wool as a renewable yield of one kept animal", false),
        };

        /// <summary>The owner decisions that block rows (D30_CATALOGUE_A.md, D30_CATALOGUE_B.md, D30_COMPETENCE.md M1); rows "OBJ-nnn" /
        /// "BLD-nnn", or none where no catalogue row exists yet.</summary>
        public static readonly (string decision, string[] rows, string blocker)[] OwnerDecisions =
        {
            ("land vehicles / carts", new[] { "OBJ-072" }, "no workbook land-vehicle row (cart, sledge or pack animal); draught means ploughing only until one is added (D30_CATALOGUE_B outstanding 1)"),
            ("Gamekeeper's Hut", new[] { "BLD-003" }, "the workbook gives it no physical effect (correction E): raise rabbit regrowth, collect a game deposit, or reject"),
            ("Ranger's Hut", new[] { "BLD-007" }, "the workbook gives it no physical effect (correction E): replant or slow the depletion of wood nodes, or reject"),
            ("sun marker", new[] { "OBJ-099" }, "no person perceives the time of day and the brain reads the exact tick: a new percept, or a decoration"),
            ("seasons / weather", new string[0], "no workbook row: whether crops get a growing season or weather, and the numbers"),
            ("animal life cycle", new[] { "OBJ-042", "OBJ-072" }, "kept animals have no feeding, water, ageing, death or (sheep) breeding; the workbook defines no numbers"),
            ("building wear and repair (M1)", new string[0], "buildings have no wear rule (Building.Condition never changes in a run), so maintenance cannot be measured"),
            ("weapons for hunting", new[] { "OBJ-077", "OBJ-078", "OBJ-079" }, "the workbook says protection or combat for spear, bow and sling, not hunting; they have no game row"),
            ("story circle", new[] { "OBJ-131" }, "a relief fixture that works; no stories or music (a content or skill mechanic)"),
            ("climbing frame", new[] { "OBJ-117" }, "a relief fixture that works; no energy cost (relief cannot raise a need)"),
            ("low jump platform", new[] { "OBJ-105" }, "a relief fixture that works; its water-play placement needs a placement-on-water rule"),
        };


        /// <summary>The source of an NUnit test class under DotNet/God.Runner.Tests (null when missing).</summary>
        static string TestSource(string cls)
        {
            string f = Path.Combine(RowStatus.FindRoot(), "DotNet/God.Runner.Tests", cls + ".cs");
            return File.Exists(f) ? File.ReadAllText(f) : null;
        }

        /// <summary>The named fixtures of <see cref="BatchFunctions"/> that do not exist as test methods (empty when all exist).</summary>
        public static List<string> MissingFixtures(IEnumerable<BatchFunction> fs = null)
        {
            var miss = new List<string>(); var src = new Dictionary<string, string>();
            foreach (var f in fs ?? BatchFunctions)
            {
                if (!src.TryGetValue(f.TestClass, out var s)) src[f.TestClass] = s = TestSource(f.TestClass);
                foreach (var t in f.Tests) if (s == null || !Regex.IsMatch(s, @"public void " + Regex.Escape(t) + @"\s*\(")) miss.Add(f.TestClass + "." + t);
            }
            return miss;
        }

        /// <summary>docs/unification/catalogue/catalogue.json, found by walking up from the working directory.</summary>
        public static JObject CatalogueJson() => JObject.Parse(File.ReadAllText(Path.Combine(RowStatus.FindRoot(), "docs/unification/catalogue/catalogue.json")));

        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            string root = RowStatus.FindRoot();
            string cat = Path.Combine(root, "docs/unification/catalogue/catalogue.json");
            string outDir = a.TryGetValue("out", out var od) ? od : Path.Combine(root, "docs/unification/catalogue");
            string inDir = a.TryGetValue("in", out var id) ? id : Path.Combine(root, "out/competence");
            var worlds = (a.TryGetValue("worlds", out var wv) ? wv : "one,two,three").Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
            long seed = a.TryGetValue("seed", out var sv) ? long.Parse(sv, CultureInfo.InvariantCulture) : 900001;
            var inp = Load(inDir); inp.Named.AddRange(BatchFunctions);
            var doc = Build(JObject.Parse(File.ReadAllText(cat)), inp, worlds, seed);
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "ROW_STATUS.json"), doc.ToString(Formatting.Indented) + "\n");
            File.WriteAllText(Path.Combine(outDir, "ROW_STATUS.md"), Markdown(doc));
            o.WriteLine("row-status (D30 six-column audit): " + doc["counts"].ToString(Formatting.None));
            return 0;
        }

        // ------------------------------------------------------------------ evidence files

        /// <summary>Reads every <c>competence*.json</c> in <paramref name="dir"/> (sorted by name): individual-tier reports (one or a list of
        /// seeds; chains and station families) and community / settlement reports. Missing directory: nothing measured.</summary>
        public static Inputs Load(string dir)
        {
            var r = new Inputs();
            if (dir == null || !Directory.Exists(dir)) return r;
            foreach (var f in Directory.GetFiles(dir, "competence*.json").OrderBy(x => Path.GetFileName(x), StringComparer.Ordinal))
            {
                var tok = JToken.Parse(File.ReadAllText(f));
                string name = Path.GetFileName(f);
                bool used = false;
                foreach (var rep in tok is JArray arr ? arr.OfType<JObject>() : new[] { (JObject)tok })
                {
                    if (rep["Chains"] is JArray chains)
                    {
                        long sd = rep["Seed"]?.Value<long>() ?? 0;
                        foreach (JObject c in chains)
                        {
                            string ch = c["Chain"]?.ToString();
                            var m = Ev(c["Mechanical"]); if (m != null) { r.Mech.Add((ch + " seed " + sd, m)); used = true; }
                            var au = Ev(c["Autonomous"]);
                            if (au != null)
                            {
                                if (!r.Auto.TryGetValue(sd, out var l)) r.Auto[sd] = l = new List<(string, Evidence)>();
                                l.Add((ch, au)); used = true;
                            }
                        }
                    }
                    else if (rep["Worlds"] is JArray ws)
                    {
                        string tier = rep["Tier"]?.ToString();
                        foreach (JObject w in ws)
                        {
                            var m = Ev(w["Main"]); if (m == null) continue;
                            r.Integ.Add((tier + " " + w["Label"] + " seed " + w["Seed"] + " (" + w["Main"]["Days"] + " d)", m)); used = true;
                        }
                    }
                }
                if (used) r.Files.Add(name);
            }
            return r;
        }

        static Evidence Ev(JToken run)
        {
            if (!(run is JObject o) || o["Ran"]?.Value<bool>() != true || !(o["Evidence"] is JObject ev)) return null;
            return ev.ToObject<Evidence>();
        }

        // ------------------------------------------------------------------ the shipped worlds

        /// <summary>What a shipped scenario lets exist, from its tick-0 state without anything added: the reached wares (and how), building
        /// levels and recipes; <see cref="Stock"/> = the same fixpoint also seeded with the scenario's starting stock.</summary>
        public sealed class Reach
        {
            public string World;
            public readonly Dictionary<Ware, string> Ware = new Dictionary<Ware, string>();
            public readonly Dictionary<ushort, int> Level = new Dictionary<ushort, int>();
            public readonly Dictionary<ushort, string> BuildingHow = new Dictionary<ushort, string>();
            public readonly Dictionary<int, string> Recipe = new Dictionary<int, string>();
            public readonly Dictionary<ushort, string> BuildingBlock = new Dictionary<ushort, string>();
            public Reach Stock;
        }

        public sealed class World
        {
            public string Key, Scenario;
            public HashSet<Ware> Forage = new HashSet<Ware>(), Raw = new HashSet<Ware>(), StockWares = new HashSet<Ware>();
            public bool FreshWater;
            public Dictionary<ushort, int> Standing = new Dictionary<ushort, int>();
            public HashSet<ushort> KnownDesigns = new HashSet<ushort>();
            public HashSet<int> KnownRecipes = new HashSet<int>();
            public HashSet<ushort> LegalNode = new HashSet<ushort>();
            public int P3Mask; public bool LevelPlans, Reference;
        }

        public static World Survey(string key, long seed)
        {
            var w = CommunityWorld.BuildSettlement(key, seed, 1, false);
            var s = w.Sim.State; var u = s.Unification;
            var x = new World { Key = key, Scenario = w.Scenario };
            foreach (var f in u.ForagePlaces) x.Forage.Add((Ware)f.Ware);
            foreach (var n in u.RawNodes) x.Raw.Add((Ware)n.Ware);
            x.FreshWater = u.WaterPoints.Any(p => p.Fresh);
            foreach (var b in u.Buildings) x.Standing[b.Cat] = Math.Max(x.Standing.TryGetValue(b.Cat, out int l) ? l : 0, b.Level);
            foreach (var b in s.Population.Bins) foreach (var l in b.Lots) if (l.Count > 0) x.StockWares.Add(l.Ware);
            var factions = new SortedSet<int>();
            foreach (int id in w.People)
            {
                var p = s.Population.Find(id); if (p == null) continue;
                factions.Add((int)p.Faction);
                var br = u.PersonOf(id)?.Brain; if (br == null) continue;
                foreach (var d in Catalogue.Buildings) if (Knowledge.KnowsDesign(br, d.CatId)) x.KnownDesigns.Add(d.CatId);
                foreach (var r in Catalogue.Recipes) { int i = UnifiedLife.RecipeIndex(r); if (i >= 0 && Knowledge.Knows(br, KnowledgeKind.Recipe, i)) x.KnownRecipes.Add(r.Id); }
            }
            int nodes = s.Territory.Grid.Count;
            foreach (var d in Catalogue.Buildings)
            {
                if (x.Standing.ContainsKey(d.CatId)) { x.LegalNode.Add(d.CatId); continue; }
                bool ok = false;
                foreach (int f in factions) { for (int n = 0; n < nodes && !ok; n++) ok = Sites.SiteStatus(s, d.CatId, n, f) == MotorStatus.Accepted; if (ok) break; }
                if (ok) x.LegalNode.Add(d.CatId);
            }
            var heur = u.BrainRuntime.Policy as HeuristicPolicy;
            if (heur != null) { x.P3Mask = heur.P3Mask; x.LevelPlans = heur.LevelPlans; x.Reference = heur.Reference; }
            return x;
        }

        public static Reach Reachability(World x, CatalogueMeans means, bool withStock)
        {
            var r = new Reach { World = x.Key };
            foreach (var kv in x.Standing) { r.Level[kv.Key] = kv.Value; r.BuildingHow[kv.Key] = "stands at L" + kv.Value + " in world " + x.Key; }
            if (x.FreshWater) r.Ware[Ware.Water] = "fresh water point";
            if (withStock) foreach (var w in x.StockWares) if (!r.Ware.ContainsKey(w)) r.Ware[w] = "the scenario's starting stock";
            Ware OfCat(int cat) => Catalogue.Object((ushort)cat)?.Ware ?? Ware.None;
            bool Has(Ware w) => w == Ware.None || r.Ware.ContainsKey(w);
            bool Bld(int cat, int level = 1) => cat == 0 || r.Level.TryGetValue((ushort)cat, out int l) && l >= level;
            for (int round = 0; round < 40; round++)
            {
                bool any = false;
                foreach (var rc in Catalogue.Recipes)
                {
                    if (r.Recipe.ContainsKey(rc.Id)) continue;
                    if (!x.KnownRecipes.Contains(rc.Id) || !Bld(rc.Station, Math.Max(1, (int)rc.MinLevel)) || !rc.Inputs.All(q => Has(q.Ware))) continue;
                    r.Recipe[rc.Id] = CatId.Code(rc.Station) + (rc.MinLevel > 1 ? " L" + rc.MinLevel : "") + ", inputs reachable, known";
                    foreach (var q in rc.Outputs) if (!r.Ware.ContainsKey(q.Ware)) r.Ware[q.Ware] = (rc.Crop ? "crop " : "recipe ") + rc.Id + " at " + CatId.Code(rc.Station);
                    any = true;
                }
                foreach (var o in Catalogue.Objects)
                {
                    if (r.Ware.ContainsKey(o.Ware)) continue;
                    foreach (var p in means.Producers(o.Ware))
                    {
                        if (p.Recipe != null) continue; // recipes above
                        string how = null;
                        bool src = p.Row == null || p.Row.Source != SourceReq.Tool && p.Row.Source != SourceReq.Ware || p.Row.Source == SourceReq.Tool && Has(OfCat(p.Row.SourceArg)) || p.Row.Source == SourceReq.Ware && Has((Ware)p.Row.SourceArg);
                        if (!src || !Bld(p.NeedsBuilding) || p.Vessel != Ware.None && !Has(p.Vessel)) continue;
                        switch (p.Kind)
                        {
                            case TargetKind.ForagePlace: if (x.Forage.Contains(o.Ware)) how = "forage place"; break;
                            case TargetKind.RawNode: if (x.Raw.Contains(o.Ware) || x.Raw.Contains(OfCat(p.Cat))) how = "raw node" + (p.NeedsBuilding != 0 ? " by " + CatId.Code(p.NeedsBuilding) : ""); break;
                            case TargetKind.WaterPoint: if (x.FreshWater) how = "water point"; break;
                            case TargetKind.Building: case TargetKind.Site: if (Bld(p.Cat)) how = p.Effect + " at " + CatId.Code(p.Cat); break;
                            case TargetKind.Self: case TargetKind.None: case TargetKind.Node: case TargetKind.Facing: how = p.Effect + " (no target)"; break;
                            default: { var cw = OfCat(p.Cat); if (cw == Ware.None || Has(cw)) how = p.Effect + " on " + (cw == Ware.None ? p.Kind.ToString() : cw.ToString()); break; }
                        }
                        if (how != null) { r.Ware[o.Ware] = how; any = true; break; }
                    }
                }
                // D30 catalogue B: a Capture row on a raw node (CaptureHandler) yields its living ware: the raw node present, the collector
                // building reached, and water in a reachable vessel (a ware some fill row fills). CatalogueMeans lists no producer for it.
                foreach (var o in Catalogue.Objects)
                    foreach (var row in o.Interactions)
                        foreach (var f in row.Effects)
                        {
                            if (f.Kind != EffectKind.Capture || row.TargetKind != TargetKind.RawNode) continue;
                            var live = (Ware)f.A; var rawW = OfCat(row.TargetCat);
                            if (live == Ware.None || r.Ware.ContainsKey(live) || !x.Raw.Contains(rawW) || !Bld(f.C) || !Has(Ware.Water)) continue;
                            var vessel = Catalogue.Objects.Where(v => means.FillsOf(v.Ware).Count > 0 && Has(v.Ware)).Select(v => v.Ware).OrderBy(v => (int)v).FirstOrDefault();
                            if (vessel == Ware.None) continue;
                            r.Ware[live] = "captured alive at a " + rawW + " raw node by " + CatId.Code((ushort)f.C) + ", water in a " + vessel;
                            any = true;
                        }
                foreach (var d in Catalogue.Buildings)
                {
                    if (d.Levels.Count == 0) continue;
                    var dm = means.Design(d.CatId);
                    if (!r.Level.ContainsKey(d.CatId))
                    {
                        if (x.KnownDesigns.Contains(d.CatId) && dm?.PlaceRow != null && x.LegalNode.Contains(d.CatId) && d.Levels[0].Materials.All(q => Has(q.Ware)))
                        { r.Level[d.CatId] = 1; r.BuildingHow[d.CatId] = "known design, legal node, materials reachable (world " + x.Key + ")"; any = true; }
                    }
                    else
                    {
                        int top = r.Level[d.CatId];
                        if (top < d.Levels.Count && dm != null && top + 1 < dm.UpgradeRow.Length && dm.UpgradeRow[top + 1] != null && d.Levels[top].Materials.All(q => Has(q.Ware)))
                        { r.Level[d.CatId] = top + 1; any = true; }
                    }
                }
                if (!any) break;
            }
            foreach (var d in Catalogue.Buildings)
            {
                if (r.Level.ContainsKey(d.CatId)) continue;
                var why = new List<string>();
                if (d.Levels.Count == 0) why.Add("no levels");
                if (!x.KnownDesigns.Contains(d.CatId)) why.Add("no person knows the design");
                if (means.Design(d.CatId)?.PlaceRow == null) why.Add("no place row");
                if (!x.LegalNode.Contains(d.CatId)) why.Add("no legal node (" + d.Placement + ")");
                if (d.Levels.Count > 0) { var m = d.Levels[0].Materials.Where(q => !Has(q.Ware)).Select(q => q.Ware.ToString()).ToList(); if (m.Count > 0) why.Add("materials unreachable: " + string.Join(", ", m)); }
                r.BuildingBlock[d.CatId] = string.Join("; ", why);
            }
            return r;
        }

        // ------------------------------------------------------------------ the table

        sealed class Cell { public string V, E; public Cell(string v, string e) { V = v; E = e; } public JObject J() => new JObject { ["value"] = V, ["evidence"] = E }; }

        public static JObject Build(JObject cat, Inputs inp, List<string> worldKeys, long seed)
        {
            var means = new CatalogueMeans();
            var valued = RowStatus.Valued(means);
            var worlds = worldKeys.Select(k => Survey(k, seed)).ToList();
            var reach = worlds.Select(w => { var r = Reachability(w, means, false); r.Stock = Reachability(w, means, true); return r; }).ToList();
            var policy = worlds.Count > 0 ? worlds[0] : null;
            int nAuto = inp.Auto.Count, nInteg = inp.Integ.Count;
            var counts = new JObject();
            void Count(string kind, string col, string v) { var k = kind + "." + col + "." + v; counts[k] = (counts[k]?.Value<int>() ?? 0) + 1; }
            string[] Cols = { "defined", "mechanical", "reachable", "planner", "autonomous", "integrated" };

            // evidence helpers: a key is "W:<ware>", "B:<BLD-xxx>" (worked at or completed), "L:<BLD-xxx L2>" (upgrade completed), "R:<id>"
            bool Hit(Evidence e, string key, out string how)
            {
                how = null;
                string k = key.Substring(2);
                switch (key[0])
                {
                    case 'W':
                        bool m = e.Made.Contains(k), u = e.Used.Contains(k);
                        if (m || u) { how = m && u ? "made and used" : m ? "made" : "used"; return true; }
                        if (e.Stored.Contains(k)) { how = "stored only"; return false; }
                        return false;
                    case 'B':
                        bool wk = e.Buildings.Contains(k), cp = e.Completed.Contains(k);
                        if (wk || cp) { how = wk && cp ? "built and worked at" : cp ? "built" : "worked at"; return true; }
                        if (e.Placed.Contains(k)) { how = "placed, not completed"; return false; }
                        return false;
                    case 'L':
                        if (e.Completed.Contains(k)) { how = "upgrade completed"; return true; }
                        if (e.Placed.Contains(k)) { how = "upgrade placed, not completed"; return false; }
                        return false;
                    case 'R':
                        int id = int.Parse(k, CultureInfo.InvariantCulture);
                        if (e.Recipes.Contains(id)) { how = "completed"; return true; }
                        if (e.Planted.Contains(id)) { how = "planted, not harvested"; return false; }
                        return false;
                }
                return false;
            }
            Cell Mech(string key)
            {
                if (inp.Mech.Count == 0) return new Cell(NotMeasured, "no mechanical fixture results in out/competence");
                var hits = new List<string>(); string near = null;
                foreach (var (fx, ev) in inp.Mech) { if (Hit(ev, key, out var how)) hits.Add(fx + " (" + how + ")"); else if (how != null && near == null) near = fx + " (" + how + ")"; }
                if (hits.Count > 0) return new Cell(Yes, "fixture " + string.Join("; ", hits.Take(2)) + (hits.Count > 2 ? "; +" + (hits.Count - 2) + " more" : ""));
                if (near != null) return new Cell(Partial, "fixture " + near);
                return new Cell(No, "no fixture produced, placed or used it");
            }
            // D30 catalogue A and B: the named NUnit fixtures prove a function mechanically; the planner cell of a row whose only
            // function is a batch function reads no with the planner need until a run shows otherwise
            var missingFx = new HashSet<string>(MissingFixtures(inp.Named));
            var fnByRow = new Dictionary<string, List<BatchFunction>>();
            foreach (var f in inp.Named) foreach (var rw in f.Rows) { if (!fnByRow.TryGetValue(rw, out var l)) fnByRow[rw] = l = new List<BatchFunction>(); l.Add(f); }
            string Batches(List<BatchFunction> fs) => "catalogue " + string.Join("+", fs.Select(f => f.Batch).Distinct());
            Cell WithFixtures(string rowId, Cell mech)
            {
                if (!fnByRow.TryGetValue(rowId, out var fs)) return mech;
                var names = fs.SelectMany(f => f.Tests.Where(t => !missingFx.Contains(f.TestClass + "." + t)).Select(t => f.TestClass + "." + t)).Distinct().ToList();
                if (names.Count == 0) return mech;
                string fx = "NUnit fixture " + string.Join(", ", names) + " (" + Batches(fs) + ": " + string.Join("; ", fs.Select(f => f.Function)) + ")";
                if (mech.V == Yes) return new Cell(Yes, mech.E + "; " + fx);
                return new Cell(Yes, fx + (mech.V == NotMeasured ? "" : "; competence fixtures: " + mech.V + ": " + mech.E));
            }
            Cell WithPlanner(string rowId, Cell plan)
            {
                if (!fnByRow.TryGetValue(rowId, out var fs)) return plan;
                string needs = string.Join("; ", fs.Select(f => f.PlannerNeed).Distinct());
                if (fs.Any(f => f.RowOnlyThis)) return new Cell(No, "planner need (" + Batches(fs) + "): " + needs + "; no run has shown it planned (structural check alone: " + plan.V + ": " + plan.E + ")");
                return new Cell(plan.V, plan.E + "; the " + Batches(fs) + " function (" + string.Join("; ", fs.Select(f => f.Function)) + ") is not planned: needs " + needs);
            }
            Cell Auto(string key)
            {
                if (nAuto == 0) return new Cell(NotMeasured, "no autonomous individual-tier results in out/competence");
                int k = 0; string first = null, near = null;
                foreach (var kv in inp.Auto)
                {
                    bool hit = false;
                    foreach (var (ch, ev) in kv.Value) { if (Hit(ev, key, out var how)) { hit = true; if (first == null) first = "chain " + ch + " seed " + kv.Key + " (" + how + ")"; break; } if (how != null && near == null) near = "chain " + ch + " seed " + kv.Key + " (" + how + ")"; }
                    if (hit) k++;
                }
                string kn = k + "/" + nAuto + " seeds";
                return k == nAuto ? new Cell(Yes, kn + "; e.g. " + first) : k > 0 ? new Cell(Partial, kn + "; e.g. " + first) : new Cell(No, kn + (near != null ? "; nearest: " + near : ""));
            }
            Cell Integ(string key)
            {
                if (nInteg == 0) return new Cell(NotMeasured, "no community or settlement results in out/competence");
                var hits = new List<string>(); string near = null;
                foreach (var (w, ev) in inp.Integ) { if (Hit(ev, key, out var how)) hits.Add(w + " (" + how + ")"); else if (how != null && near == null) near = w + " (" + how + ")"; }
                string kn = hits.Count + "/" + nInteg + " worlds";
                return hits.Count == nInteg ? new Cell(Yes, kn + "; e.g. " + hits[0]) : hits.Count > 0 ? new Cell(Partial, kn + "; e.g. " + hits[0]) : new Cell(No, kn + (near != null ? "; nearest: " + near : ""));
            }
            Cell ReachWare(Ware w)
            {
                if (reach.Count == 0) return new Cell(NotMeasured, "no shipped world surveyed");
                foreach (var r in reach) if (r.Ware.TryGetValue(w, out var how)) return new Cell(Yes, "world " + r.World + ": " + how);
                foreach (var r in reach) if (r.Stock.Ware.TryGetValue(w, out var how)) return new Cell(Partial, "world " + r.World + ": only from the scenario's starting stock (" + how + ")");
                var ps = means.Producers(w);
                return new Cell(No, ps.Count == 0 ? "no producer row" : "no producer satisfiable in " + string.Join(", ", reach.Select(r => r.World)) + " (" + string.Join("; ", ps.Take(3).Select(p => p.Recipe != null ? "recipe " + p.Recipe.Id + " at " + CatId.Code(p.Recipe.Station) : p.Effect + " " + p.Kind)) + ")");
            }
            Cell ReachBuilding(ushort id, int level)
            {
                if (reach.Count == 0) return new Cell(NotMeasured, "no shipped world surveyed");
                foreach (var r in reach) if (r.Level.TryGetValue(id, out int l) && l >= level) return new Cell(Yes, "world " + r.World + ": " + r.BuildingHow[id] + (level > 1 ? "; L" + level + " reachable" : "") + (l > 1 && level == 1 ? "; up to L" + l : ""));
                foreach (var r in reach) if (r.Stock.Level.TryGetValue(id, out int l) && l >= level) return new Cell(Partial, "world " + r.World + ": only from the scenario's starting stock");
                foreach (var r in reach) if (r.Level.TryGetValue(id, out int l)) return new Cell(No, "L" + l + " at most (world " + r.World + "): level " + level + " materials or upgrade row");
                return new Cell(No, string.Join(" | ", reach.Select(r => r.World + ": " + (r.BuildingBlock.TryGetValue(id, out var b) ? b : "?"))));
            }
            Cell ReachRecipe(RecipeDef rc)
            {
                if (reach.Count == 0) return new Cell(NotMeasured, "no shipped world surveyed");
                foreach (var r in reach) if (r.Recipe.TryGetValue(rc.Id, out var how)) return new Cell(Yes, "world " + r.World + ": " + how);
                foreach (var r in reach) if (r.Stock.Recipe.ContainsKey(rc.Id)) return new Cell(Partial, "world " + r.World + ": only from the scenario's starting stock");
                var r0 = reach[0]; var why = new List<string>();
                if (!worlds.Any(w => w.KnownRecipes.Contains(rc.Id))) why.Add("no person knows it");
                if (!reach.Any(r => r.Level.TryGetValue(rc.Station, out int l) && l >= Math.Max(1, (int)rc.MinLevel))) why.Add("station " + CatId.Code(rc.Station) + (rc.MinLevel > 1 ? " L" + rc.MinLevel : "") + " unreachable");
                var miss = rc.Inputs.Where(q => !reach.Any(r => r.Ware.ContainsKey(q.Ware))).Select(q => q.Ware.ToString()).ToList();
                if (miss.Count > 0) why.Add("inputs unreachable: " + string.Join(", ", miss));
                return new Cell(No, string.Join("; ", why));
            }
            Cell PlanWare(ObjectDef o)
            {
                bool obt = RowStatus.IsObtainable(means, o.Ware);
                bool val = valued.TryGetValue((int)o.Ware, out var vw);
                // D30 WP2 reference policy: a vessel is worth what it holds when filled at a known point (PurposeValue)
                if (!val && policy != null && policy.Reference && means.FillsOf(o.Ware).Count > 0) { val = true; vw = "vessel: worth what it holds when filled (reference policy, PurposeValue)"; }
                var ps = means.Producers(o.Ware);
                string by = ps.Count == 0 ? "" : "; obtained by " + string.Join(", ", ps.Select(p => p.Recipe != null ? (p.Recipe.Crop ? "Crop " : "Make ") + p.Recipe.Id : p.Effect.ToString()).Distinct().Take(4));
                // a crop's output: the design's plant and harvest rows (the Crop intention), not a producer row
                var crops = Catalogue.Buildings.Select(b => means.Design(b.CatId)).Where(dm => dm != null && dm.PlantRow != null && dm.HarvestRow != null && dm.Crop != null && dm.Crop.Outputs.Any(q => q.Ware == o.Ware)).ToList();
                if (!obt && crops.Count > 0) { obt = true; by += "; obtained by the Crop intention at " + string.Join(", ", crops.Select(dm => CatId.Code(dm.Design) + " (crop " + dm.Crop.Id + ")")); }
                var lv = means.LevelProducers(o.Ware);
                string arms = o.StrikeAttack > Catalogue.EmptyHandStrikeAttack ? " (a weapon is valued only by the social WP4 option, ArmsValue, off by default)" : o.Defence > 0 && !means.Worn.ContainsKey((int)o.Ware) ? " (its defence is not a value the planner reads)" : "";
                if (val && obt) return new Cell(Yes, vw + by);
                if (val && lv.Count > 0) return new Cell(policy != null && policy.LevelPlans ? Yes : Partial, vw + "; made only at a higher station level (recipe " + string.Join(", ", lv.Select(p => p.Recipe?.Id ?? 0)) + "): planned only with LevelPlans, " + (policy != null && policy.LevelPlans ? "on" : "off") + " by default");
                if (val) return new Cell(Partial, vw + "; no producer row the planner reads (held or endowed only)");
                if (obt) return new Cell(Partial, "obtainable" + by + ", but nothing in the planner values it" + arms);
                if (lv.Count > 0) return new Cell(No, "made only at a higher station level (recipe " + string.Join(", ", lv.Select(p => p.Recipe?.Id ?? 0)) + "; LevelPlans " + (policy != null && policy.LevelPlans ? "on" : "off") + " by default) and nothing in the planner values it" + arms);
                return new Cell(No, "no producer row the planner reads and no value" + arms);
            }
            Cell PlanBuilding(BuildingDef b)
            {
                var dm = means.Design(b.CatId);
                if (dm == null) return new Cell(No, "no design means in CatalogueMeans");
                var roles = new List<string>();
                if (dm.Collects != Ware.None) roles.Add("collection investment (" + dm.Collects + ")");
                if (dm.PlantRow != null) roles.Add("Crop intention (plant " + (dm.Crop?.Id.ToString() ?? "?") + ", tend, harvest)");
                if (b.Recipes.Count > 0) roles.Add("Make frame at its recipes (builds the station)");
                if (dm.Occupy.Count > 0) roles.Add("occupancy (" + string.Join(", ", dm.Occupy.Select(n => n.Channel).Distinct()) + ")");
                if (dm.Storage > 0) roles.Add("storage " + dm.Storage);
                if (dm.UpgradeRow.Any(x => x != null)) roles.Add("Upgrade frame");
                if (dm.PlaceRow != null && dm.LabourRow != null) return new Cell(Yes, "Build (place and labour rows)" + (roles.Count > 0 ? "; " + string.Join("; ", roles) : ""));
                if (roles.Count > 0) return new Cell(Partial, "used where it stands, never built by the planner (no place or labour row); " + string.Join("; ", roles));
                return new Cell(No, "no place or labour row and no use the planner reads");
            }
            Cell PlanLevel(BuildingDef b, int level)
            {
                var dm = means.Design(b.CatId);
                if (dm != null && level < dm.UpgradeRow.Length && dm.UpgradeRow[level] != null) return new Cell(Yes, "Upgrade frame: " + CatId.Code(b.CatId) + " upgrade row to L" + level);
                return new Cell(No, "no upgrade row to L" + level + " the planner reads");
            }
            Cell PlanRecipe(RecipeDef rc)
            {
                var dm = means.Design(rc.Station);
                if (rc.Crop)
                    return dm?.PlantRow != null && dm.HarvestRow != null ? new Cell(Yes, "Crop intention: " + CatId.Code(rc.Station) + " plant and harvest rows" + (dm.Crop != null && dm.Crop.Id != rc.Id ? " (the design's planned crop is " + dm.Crop.Id + ")" : ""))
                        : new Cell(No, "no plant or harvest row the planner reads at " + CatId.Code(rc.Station));
                var outs = rc.Outputs.Select(q => q.Ware).ToList();
                bool listed = outs.Any(w => means.Producers(w).Any(p => p.Recipe != null && p.Recipe.Id == rc.Id));
                bool level = outs.Any(w => means.LevelProducers(w).Any(p => p.Recipe != null && p.Recipe.Id == rc.Id));
                var v = outs.Where(w => valued.ContainsKey((int)w)).Select(w => w + ": " + valued[(int)w])
                    .Concat(outs.Where(w => !valued.ContainsKey((int)w) && policy != null && policy.Reference && means.FillsOf(w).Count > 0).Select(w => w + ": vessel, worth what it holds when filled (reference policy, PurposeValue)")).ToList();
                if (listed && v.Count > 0) return new Cell(Yes, "Make frame: recipe " + rc.Id + " listed as a producer; " + string.Join("; ", v));
                if (level && v.Count > 0) return policy != null && policy.LevelPlans ? new Cell(Yes, "Make frame (LevelPlans): " + string.Join("; ", v))
                    : new Cell(Partial, "a level " + rc.MinLevel + " recipe: planned only with LevelPlans (off by default); " + string.Join("; ", v));
                if (listed || level) return new Cell(Partial, "listed as a producer, but no output is valued by the planner");
                return new Cell(No, "not listed as a producer in CatalogueMeans");
            }

            // labels: aliases, retired rows, alternatives
            string RetiredLabel(JObject row, out string parent, out int level)
            {
                parent = null; level = 0;
                string reason = row["reason"]?.ToString() ?? "";
                string aliasOf = row["aliasOf"]?.ToString();
                if (!string.IsNullOrEmpty(aliasOf))
                {
                    // D30 catalogue A: the catalogue names the surviving row (aliasOf); an alias is never a separate completed row
                    parent = aliasOf;
                    var lm = Regex.Match(reason, @"level (\d+) of " + Regex.Escape(aliasOf));
                    if (lm.Success) { level = int.Parse(lm.Groups[1].Value, CultureInfo.InvariantCulture); return "alias row: level " + level + " of " + aliasOf + " (retired as a separate design; counted with its parent, not as a row)"; }
                    return "alias row of " + aliasOf + " (retired; counted with its parent, not as a row)";
                }
                var m = Regex.Match(reason, @"level (\d+) of (BLD-\d+)");
                if (row["status"]?.ToString() == "rejected" && m.Success) { level = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture); parent = m.Groups[2].Value; return "alias row: level " + level + " of " + parent + " (retired as a separate design)"; }
                m = Regex.Match(reason, @"alias of ((?:OBJ|BLD)-\d+)");
                if (row["status"]?.ToString() == "rejected" && m.Success) { parent = m.Groups[1].Value; return "alias row of " + parent + " (retired)"; }
                m = Regex.Match(reason, @"duplicate of ((?:OBJ|BLD)-\d+)");
                if (row["status"]?.ToString() == "rejected" && m.Success) { parent = m.Groups[1].Value; return "genuine duplicate of " + parent + " (retired)"; }
                return null;
            }

            var objects = new JArray(); var buildings = new JArray(); var recipes = new JArray();
            var outstanding = Cols.ToDictionary(c => c, c => new List<string>());
            var ownerByRow = new Dictionary<string, List<string>>();
            foreach (var (dec, rows, _) in OwnerDecisions) foreach (var rw in rows) { if (!ownerByRow.TryGetValue(rw, out var l)) ownerByRow[rw] = l = new List<string>(); l.Add(dec); }
            JObject Row(string kind, string id, string name, string label, string status, Cell[] cells, string aliasOf = null)
            {
                var j = new JObject { ["id"] = id, ["name"] = name, ["label"] = label, ["catalogue_status"] = status };
                if (aliasOf != null) j["alias_of"] = aliasOf;
                string own = ownerByRow.TryGetValue(id, out var ds) ? " [owner decision: " + string.Join("; ", ds) + "]" : "";
                for (int i = 0; i < Cols.Length; i++)
                {
                    j[Cols[i]] = cells[i].J();
                    Count(aliasOf != null ? "aliases" : kind, Cols[i], cells[i].V); // an alias row is never counted as a separate row
                    if (cells[i].V != Yes && (cells[i].V != "n/a" || i == 0)) outstanding[Cols[i]].Add((aliasOf != null ? "[alias of " + aliasOf + "] " : "") + id + " " + name + ": " + cells[i].V + ": " + cells[i].E + own);
                }
                return j;
            }
            Cell[] NA(string why) => Cols.Skip(1).Select(_ => new Cell("n/a", why)).ToArray();

            foreach (JObject row in cat["objects"])
            {
                string id = row["id"].ToString(), name = row["name"].ToString(), status = row["status"]?.ToString();
                var o = Catalogue.Object((ushort)row["catId"].Value<int>());
                string label = RetiredLabel(row, out var parent, out _);
                if (row["aliases"] is JArray al && al.Count > 0) label = (label != null ? label + "; " : "") + "alternative names of one row: " + string.Join(", ", al.Select(x => x.ToString()));
                Cell def = o != null ? new Cell(Yes, "catalogue row (" + status + ") and generated object " + o.Ware) : new Cell(No, status + ": " + row["reason"]);
                Cell[] rest;
                if (o == null) rest = NA(parent != null ? "retired: see " + parent : "not defined");
                else { string k = "W:" + o.Ware; rest = new[] { WithFixtures(id, Mech(k)), ReachWare(o.Ware), WithPlanner(id, PlanWare(o)), Auto(k), Integ(k) }; }
                if (o == null && parent != null) def = new Cell("n/a", "retired: " + label);
                objects.Add(Row("objects", id, name, label, status, new[] { def }.Concat(rest).ToArray(), row["aliasOf"]?.ToString()));
            }
            var byCode = new Dictionary<string, BuildingDef>();
            foreach (var b in Catalogue.Buildings) byCode[CatId.Code(b.CatId)] = b;
            foreach (JObject row in cat["buildings"])
            {
                string id = row["id"].ToString(), name = row["name"].ToString(), status = row["status"]?.ToString();
                var b = Catalogue.Building((ushort)row["catId"].Value<int>());
                string label = RetiredLabel(row, out var parent, out int level);
                Cell def; Cell[] rest;
                if (b != null)
                {
                    def = new Cell(Yes, "catalogue row (" + status + ") and generated design, " + b.Levels.Count + " levels, " + b.Recipes.Count + " recipes");
                    string k = "B:" + id;
                    rest = new[] { WithFixtures(id, Mech(k)), ReachBuilding(b.CatId, 1), WithPlanner(id, PlanBuilding(b)), Auto(k), Integ(k) };
                }
                else if (parent != null && level > 1 && byCode.TryGetValue(parent, out var pb) && pb.Levels.Count >= level)
                {
                    def = new Cell(Yes, "as level " + level + " of " + parent + " (generated)");
                    string k = "L:" + parent + " L" + level;
                    rest = new[] { Mech(k), ReachBuilding(pb.CatId, level), PlanLevel(pb, level), Auto(k), Integ(k) };
                }
                else if (parent != null) { def = new Cell("n/a", "retired: " + label); rest = NA("retired: see " + parent); }
                else { def = new Cell(No, status + ": " + row["reason"]); rest = NA("not defined"); }
                buildings.Add(Row("buildings", id, name, label, status, new[] { def }.Concat(rest).ToArray(), row["aliasOf"]?.ToString()));
            }
            // recipes: the catalogue rows (inside each building's def) and any generated recipe without one
            var catRecipes = new List<(string station, JObject r)>();
            foreach (JObject b in cat["buildings"]) if (b["def"] is JObject d && d["recipes"] is JArray rs) foreach (JObject r in rs) catRecipes.Add((b["id"].ToString(), r));
            var seen = new HashSet<int>();
            var gen = Catalogue.Recipes.ToDictionary(r => (int)r.Id, r => r);
            string Outs(RecipeDef r) => string.Join("+", r.Outputs.Select(q => q.Count + " " + q.Ware));
            foreach (var (station, r) in catRecipes.Concat(Catalogue.Recipes.Where(x => !catRecipes.Any(c => c.r["id"].Value<int>() == x.Id)).Select(x => (CatId.Code(x.Station), (JObject)null))))
            {
                int rid = r != null ? r["id"].Value<int>() : 0;
                RecipeDef rc = null;
                if (r == null) { rc = Catalogue.Recipes.First(x => CatId.Code(x.Station) == station && !seen.Contains(x.Id) && !catRecipes.Any(c => c.r["id"].Value<int>() == x.Id)); rid = rc.Id; }
                else gen.TryGetValue(rid, out rc);
                if (!seen.Add(rid)) continue;
                string name = r?["name"]?.ToString() ?? (rc != null ? Outs(rc) : "?");
                string label = null;
                if (rc != null)
                {
                    string OutSet(RecipeDef x) => string.Join("+", x.Outputs.Select(q => q.Ware.ToString()).OrderBy(n => n, StringComparer.Ordinal));
                    var alt = Catalogue.Recipes.Where(x => x.Id != rc.Id && x.Station == rc.Station && OutSet(x) == OutSet(rc)).Select(x => x.Id).ToList();
                    if (alt.Count > 0) label = "alternative recipe for the same output at the same station as " + string.Join(", ", alt) + " (inputs " + string.Join("+", rc.Inputs.Select(q => q.Count + " " + q.Ware)) + ")";
                    var elsewhere = Catalogue.Recipes.Where(x => x.Station != rc.Station && x.Outputs.Select(q => q.Ware).Intersect(rc.Outputs.Select(q => q.Ware)).Any()).Select(x => x.Id + " at " + CatId.Code(x.Station)).ToList();
                    if (elsewhere.Count > 0) label = (label != null ? label + "; " : "") + "same output at another station: " + string.Join(", ", elsewhere.Take(4));
                }
                Cell def = rc != null ? new Cell(Yes, (r != null ? "catalogue row" : "generated only (no catalogue.json recipe row)") + " at " + station + (rc.MinLevel > 1 ? " L" + rc.MinLevel : "") + (rc.Crop ? ", crop" : "") + ": " + string.Join("+", rc.Inputs.Select(q => q.Count + " " + q.Ware)) + " -> " + Outs(rc))
                    : new Cell(No, "catalogue row at " + station + " without generated code (station not defined)");
                if (r == null && rc != null) def = new Cell(Partial, def.E);
                Cell[] rest = rc == null ? NA("not defined") : new[] { WithFixtures("R:" + rid, Mech("R:" + rid)), ReachRecipe(rc), WithPlanner("R:" + rid, PlanRecipe(rc)), Auto("R:" + rid), Integ("R:" + rid) };
                recipes.Add(Row("recipes", rid.ToString(CultureInfo.InvariantCulture), name, label, r != null ? "catalogue" : "generated", new[] { def }.Concat(rest).ToArray()));
            }

            // the catalogue A and B functions: mechanical (named fixtures) and reachable (the rows' own cells); planner, autonomous and
            // integrated read no for the function until a run shows it (no run measures these functions yet)
            JObject Find(string rw) => (rw.StartsWith("R:", StringComparison.Ordinal) ? recipes : rw.StartsWith("BLD-", StringComparison.Ordinal) ? buildings : objects)
                .OfType<JObject>().FirstOrDefault(j => j["id"]?.ToString() == (rw.StartsWith("R:", StringComparison.Ordinal) ? rw.Substring(2) : rw));
            string RowCells(BatchFunction f, string col) => string.Join(" | ", f.Rows.Select(rw => { var j = Find(rw); return rw.Replace("R:", "recipe ") + " " + (j == null ? "missing" : j[col]["value"] + ": " + j[col]["evidence"]); }));
            var fnJ = new JArray();
            foreach (var f in inp.Named)
            {
                var miss = f.Tests.Where(t => missingFx.Contains(f.TestClass + "." + t)).ToList();
                var reachV = f.Rows.Select(rw => Find(rw)?["reachable"]?["value"]?.ToString() ?? No).ToList();
                var fj = new JObject
                {
                    ["batch"] = f.Batch, ["function"] = f.Function, ["rows"] = new JArray(f.Rows),
                    ["mechanical"] = new Cell(miss.Count == 0 ? Yes : No, miss.Count == 0 ? "NUnit fixture " + string.Join(", ", f.Tests.Select(t => f.TestClass + "." + t)) + " (scripted primitive controls, brain off)" : "named fixture missing: " + string.Join(", ", miss)).J(),
                    ["reachable"] = new Cell(reachV.All(v => v == Yes) ? Yes : reachV.Any(v => v == Yes || v == Partial) ? Partial : No, RowCells(f, "reachable")).J(),
                    ["planner"] = new Cell(No, "planner need: " + f.PlannerNeed).J(),
                    ["autonomous"] = new Cell(No, "no run has shown this function (row cells: " + RowCells(f, "autonomous") + ")").J(),
                    ["integrated"] = new Cell(No, "no run has shown this function (row cells: " + RowCells(f, "integrated") + ")").J(),
                };
                fnJ.Add(fj);
                foreach (var c in Cols.Skip(1)) if (fj[c]["value"].ToString() != Yes) outstanding[c].Add("[catalogue " + f.Batch + " function] " + f.Function + " (" + string.Join(", ", f.Rows) + "): " + fj[c]["value"] + ": " + fj[c]["evidence"]);
            }
            var ownJ = new JArray();
            foreach (var (dec, rows, blocker) in OwnerDecisions)
                ownJ.Add(new JObject { ["decision"] = dec, ["rows"] = new JArray(rows), ["blocker"] = blocker,
                    ["row_cells"] = new JArray(rows.Select(rw => { var j = Find(rw); return rw + " " + (j == null ? "missing" : j["name"] + ": " + string.Join(", ", Cols.Select(c => c + " " + j[c]["value"]))); })) });
            int ixRows = Catalogue.Objects.Sum(o => o.Interactions.Count) + Catalogue.Buildings.Sum(b => b.Interactions.Count);

            var outJ = new JObject();
            foreach (var c in Cols) outJ[c] = new JArray(outstanding[c]);
            return new JObject
            {
                ["label"] = "D30 WP6 six-column catalogue audit. Generated by `god-train row-status`; do not edit by hand. Each column has its own evidence source; no column is inferred from another.",
                ["catalogue_hash"] = Catalogue.CatalogueHash,
                ["catalogue_size"] = Catalogue.Objects.Count + " objects, " + Catalogue.Buildings.Count + " buildings, " + Catalogue.Recipes.Count + " recipes, " + ixRows + " interaction rows (generated); "
                    + objects.Concat(buildings).Count(j => j["alias_of"] != null) + " alias rows labelled, counted with their parents and not as rows",
                ["batch_functions"] = fnJ,
                ["owner_decisions"] = ownJ,
                ["evidence_files"] = new JArray(inp.Files),
                ["mechanical_fixtures"] = inp.Mech.Count,
                ["autonomous_seeds"] = new JArray(inp.Auto.Keys),
                ["integration_worlds"] = new JArray(inp.Integ.Select(x => x.world)),
                ["shipped_worlds"] = new JArray(worlds.Select(w => w.Key + " (" + w.Scenario + ", seed " + seed + "): " + w.Standing.Count + " designs standing, " + w.KnownDesigns.Count + " designs known, " + w.KnownRecipes.Count + " recipes known, "
                    + w.Forage.Count + " forage wares, " + w.Raw.Count + " raw-node wares, fresh water " + (w.FreshWater ? "yes" : "no") + ", " + w.LegalNode.Count + " designs with a legal node")),
                ["default_policy"] = policy == null ? null : "P3 mask 0x" + policy.P3Mask.ToString("x", CultureInfo.InvariantCulture) + ", LevelPlans " + (policy.LevelPlans ? "on" : "off") + ", reference " + (policy.Reference ? "on" : "off"),
                ["counts"] = counts,
                ["objects"] = objects, ["buildings"] = buildings, ["recipes"] = recipes,
                ["outstanding"] = outJ,
            };
        }

        // ------------------------------------------------------------------ Markdown

        static string C(JToken t) => (t == null || t.Type == JTokenType.Null ? "" : t.ToString()).Replace("|", "/").Replace("\n", " ");
        static string Cv(JToken cell) => cell is JObject o ? (o["value"] + ": " + C(o["evidence"])) : C(cell);

        public static string Markdown(JObject d)
        {
            var sb = new StringBuilder();
            string[] cols = { "defined", "mechanical", "reachable", "planner", "autonomous", "integrated" };
            sb.Append("# Catalogue row status: the six-column audit (D30 WP6)\n\n");
            sb.Append("Generated by `god-train row-status` from `catalogue.json`, the generated catalogue, the shipped scenarios and `out/competence/competence*.json`. Do not edit by hand. The E1 table (D17.1) is `god-train row-status --e1 1` (written to ROW_STATUS_E1.*).\n\n");
            sb.Append("- Catalogue hash `" + d["catalogue_hash"] + "`: " + C(d["catalogue_size"]) + ".\n");
            sb.Append("- Evidence files: " + string.Join(", ", ((JArray)d["evidence_files"]).Select(x => "`" + x + "`")) + (((JArray)d["evidence_files"]).Count == 0 ? "none (the run columns read \"not measured\")" : "") + ".\n");
            sb.Append("- Mechanical fixture runs: " + d["mechanical_fixtures"] + "; autonomous seeds: " + string.Join(", ", (JArray)d["autonomous_seeds"]) + "; integration worlds (main arms): " + ((JArray)d["integration_worlds"]).Count + ".\n");
            foreach (var w in (JArray)d["shipped_worlds"]) sb.Append("- Shipped world " + w + ".\n");
            sb.Append("- Default heuristic policy: " + C(d["default_policy"]) + ".\n\n");
            sb.Append("Each cell is yes / partial / no (or not measured, n/a) with its own evidence; no column is inferred from another.\n\n");
            sb.Append("- **Defined**: a catalogue.json row and generated code. A retired alias or duplicate row is n/a (its parent carries it); a retired level row is checked as that level of its parent.\n");
            sb.Append("- **Mechanical**: a mechanical fixture run (the competence chains and the station families: a scripted person through the twelve controls, brain off, stations and inputs set up) produced, placed or used it; the fixture is named. Partial: only stored, placed or planted.\n");
            sb.Append("- **Reachable**: a fixpoint over a shipped scenario as built (the settlement tier's worlds; nothing injected): the buildings standing at tick 0, its forage places, raw nodes and fresh water, the designs and recipes its people know, a legal node per design, level materials and recipe inputs reachable in turn. Partial: only through the scenario's starting stock.\n");
            sb.Append("- **Planner**: the default heuristic policy (no options) can form the intention: CatalogueMeans lists the means and the planner values it; the means is named. Structural, from the policy's own tables; whether it does is the next two columns.\n");
            sb.Append("- **Autonomous**: made or used (objects), worked at or completed (buildings), completed (recipes) by the one heuristic person of an individual-tier autonomous run (stations and the chain's raw inputs placed by the fixture; the person acts alone). K/N seeds; yes = every seed.\n");
            sb.Append("- **Integrated**: the same, by anyone, in the main arm of a community or settlement run (the heuristic as configured, nothing scripted). K/N worlds; yes = every world.\n\n");
            sb.Append("Labels: alternative names of one row, alias rows (the catalogue's `aliasOf`: a retired row that survives as another row or as a level of it), and alternative recipes (the same output at the same station). Alias rows are labelled and counted apart (the `aliases` line), never as separate completed rows; a level alias is checked as that level of its parent.\n\n");
            sb.Append("Catalogue A and B (merged on unity/poc b3b80c04 and 9ab399c8): a row whose function a batch made work names the batch's scripted NUnit fixture in its mechanical cell (`D30CatalogueATests` / `D30CatalogueBTests`; the test passing is checked by the verification set, the audit checks that the test exists). Where that function is the row's only one, its planner cell reads no with the planner need (from D30_CATALOGUE_A.md / D30_CATALOGUE_B.md) until a run shows otherwise; otherwise the row keeps its own planner cell and the function is noted. The functions themselves are listed below with their own six cells.\n\n");
            sb.Append("## Counts\n\n| Kind | " + string.Join(" | ", cols) + " |\n|---|" + string.Concat(cols.Select(_ => "---|")) + "\n");
            var counts = (JObject)d["counts"];
            foreach (var kind in new[] { "objects", "buildings", "recipes", "aliases" })
            {
                sb.Append("| " + kind + " | ");
                sb.Append(string.Join(" | ", cols.Select(c => string.Join(", ", new[] { Yes, Partial, No, NotMeasured, "n/a" }.Where(v => counts[kind + "." + c + "." + v] != null).Select(v => v + " " + counts[kind + "." + c + "." + v])))));
                sb.Append(" |\n");
            }
            void Table(string title, JArray rows)
            {
                sb.Append("\n## " + title + "\n\n| id | name | label | " + string.Join(" | ", cols) + " |\n|---|---|---|" + string.Concat(cols.Select(_ => "---|")) + "\n");
                foreach (JObject r in rows) sb.Append("| " + C(r["id"]) + " | " + C(r["name"]) + " | " + C(r["label"]) + " | " + string.Join(" | ", cols.Select(c => Cv(r[c]))) + " |\n");
            }
            sb.Append("\n## Catalogue A and B functions (fixture evidence)\n\nMechanically functional through scripted fixtures; physically reachable as the rows' own reachable cells say. Planner, autonomous and integrated read no for each function until a run shows otherwise.\n\n| batch | function | rows | " + string.Join(" | ", cols.Skip(1)) + " |\n|---|---|---|" + string.Concat(cols.Skip(1).Select(_ => "---|")) + "\n");
            foreach (JObject f in (JArray)d["batch_functions"]) sb.Append("| " + C(f["batch"]) + " | " + C(f["function"]) + " | " + string.Join(", ", (JArray)f["rows"]) + " | " + string.Join(" | ", cols.Skip(1).Select(c => Cv(f[c]))) + " |\n");
            sb.Append("\n## Owner decisions that block rows\n\n| decision | rows | blocker | the rows' cells |\n|---|---|---|---|\n");
            foreach (JObject o in (JArray)d["owner_decisions"]) sb.Append("| " + C(o["decision"]) + " | " + (((JArray)o["rows"]).Count == 0 ? "no catalogue row" : string.Join(", ", (JArray)o["rows"])) + " | " + C(o["blocker"]) + " | " + string.Join("; ", ((JArray)o["row_cells"]).Select(C)) + " |\n");
            Table("Objects", (JArray)d["objects"]);
            Table("Buildings", (JArray)d["buildings"]);
            Table("Recipes", (JArray)d["recipes"]);
            sb.Append("\n## Outstanding rows per column\n\nEvery row whose cell is not yes, with its precise blocker (the cell's evidence). Rows not defined (n/a in the later columns) are listed under defined only. A row an owner decision blocks says so in brackets; alias rows are marked [alias of ...]; catalogue A and B functions are listed as [catalogue A/B function].\n");
            foreach (var c in cols)
            {
                var l = (JArray)d["outstanding"][c];
                sb.Append("\n### " + c + " (" + l.Count + ")\n\n");
                foreach (var x in l) sb.Append("- " + C(x) + "\n");
            }
            return sb.ToString();
        }
    }
}
