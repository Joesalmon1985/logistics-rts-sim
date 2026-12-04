using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Sim.Learning;

namespace God.Train.Heuristic
{
    /// <summary>One headless community run (D14 H1-H3 evidence): what was asked and what happened.</summary>
    public sealed class HRunSpec
    {
        public long Seed;
        /// <summary>"heuristic", "v2", "v3" (the game's own brain), "mixed" (heuristic + V3, alternate ids).</summary>
        public string Arm = "heuristic";
        public int Tribes = 1, PerTribe = 12, Days = 30, NeedMask = 0xFFF; // E1b (R102, D16.4): all twelve needs are motivations
        /// <summary>Adults know the level-1 collection designs at tick 0 (slice 2's start rule: UN5's founder knowledge).</summary>
        public bool Designs = true;
        /// <summary>0 = the default carry strength; otherwise a supplementary variant (an owner decision, never the default result).</summary>
        public int CarryWeight;
        /// <summary>S2: adults also know every other design with a level-1 placement row (workshops: hearth, carpenter, well).</summary>
        public bool AllDesigns = true;
        /// <summary>S4 gate: the mean known designs per living person at day 100 must reach this (2 x the S3 baseline measured at HEAD before S4).</summary>
        public double DesignsBar = 0.14;
        /// <summary>S5: the S5 gate's share of wound deaths in all deaths must stay below this; strikes after this day must occur.</summary>
        public double WoundShareBar = 0.15;
        public int LateStrikeDay = 10;
        /// <summary>S5 variants (supplementary, never the default result): 0 turns the unified conflict physics off (no strikes); housing 0 turns S5 housing pressure off.</summary>
        public int Conflict = 1, Housing = 1, Found = 1, TakeCost = 1, NetValue = 1, DisputeNet = 1, AmenityGate = 1, HomeNights = -1;
        /// <summary>0 = the default calendar life scale (100); a lower value slows ageing (a supplementary variant).</summary>
        public int LifeScale;
        /// <summary>S7: write every person's observed life (life histories); save at the end of this day, load as a second sim and compare hashes (0 = off).</summary>
        public bool Lives; public int SaveDay;
        // ---- D18.6 experiment options (runner arms; every default keeps today's run byte-identical) ----
        /// <summary>Forage places per hex type (0 = the tuning default, 4).</summary>
        public int ForagePlaces;
        /// <summary>Finite forage (D18.2): units a place holds and units it regrows per day (0 stock = today's infinite places); the lean
        /// season's last days of each sim year and its regrowth (permille of normal); how long a person avoids a place it saw bare (ticks).</summary>
        public int ForageStock, ForageRegenPerDay, LeanDays, LeanPermille = 1000, BareRest = 1200;
        /// <summary>Tools and processed food (D18 / D15.4): extra yield of a collection made with a tool (permille, 0 = today) and the
        /// nutrition of processed foods (permille of catalogue, 1000 = today).</summary>
        public int ToolYield, MadeFood = 1000;
        /// <summary>D18 / D15.4: portions per processed-food recipe output (1 = today) and the lean-season foresight reserve of the brain (0 = off).</summary>
        public int FoodPortions = 6, LeanReserve = 2; // R108 / D19.12: P is the unified default (--food-portions 1 --lean-reserve 0: the old default)
        /// <summary>D18 prosperity to children: --mate-home N (edges walked at night back to where one's company sleeps; 0 = off, today).</summary>
        public int MateHome;
        /// <summary>D18 prosperity to children: --kin-food 0|1 (a parent fetches stored or made food for its infant and keeps a portion for it; 0 = off, today).</summary>
        public int KinFood;
        /// <summary>D18 prosperity to children: --survival-first permille (making goods ranks below thirst or hunger projected at or above it; 0 = off, today).</summary>
        public int SurvivalFirst;
        /// <summary>D18.3: surplus offers of the brain (0 = off) and its trade reach in edges (4 = today).</summary>
        public int SurplusOffers, TradeReach = 4, TradeValue;
        /// <summary>D18 storage (heuristic brain option, 0 = today): 1 keeps processed food beyond the hand reserve in a store and takes
        /// food seen in a store to eat (<c>HeuristicPolicy.Provision</c>).</summary>
        public int Provision = 1; // R108 / D19.12: P is the unified default (--provision 0: the old default)
        /// <summary>Founder gear: 1 in N founders (founder id % N == 0) starts carrying one of each <see cref="GearWares"/> (0 = none).</summary>
        public int GearEvery;
        public string GearWares = "Spear,StoneHammer";
        /// <summary>Initial knowledge: 1 in N adult founders (id % N == 0) starts knowing <see cref="KnowWhat"/> ("recipes", "designs",
        /// "both"); the others start without it (1 = every adult founder knows, today's start rule).</summary>
        public int KnowEvery = 1;
        public string KnowWhat = "recipes";
        /// <summary>Personality: experiment-only archetype mix (1 = hawk/dove/retaliator), spread and population-wide offsets (default none).</summary>
        public PersonalityOptions Personality;
        /// <summary>D19 WP3: --econ 0|1 turns on the stock-aware economy of the heuristic brain (stock- and room-aware collection, output-bin
        /// flow, the siting memo); --preserve 0|1 its preserving value. WP4 (R109): econ defaults to 1 (--econ 0: the old default); preserve stays 0.</summary>
        public int Econ = 1, Preserve;
        /// <summary>D19.4 / D19.5 (WP4, R109): --paternity 0|1 (1: the father is the mother's encounter partner, a bonded man asleep in the same
        /// building at night; 0: yesterday's closest man, the old default) and --nurse 0|1 (1: an infant drinks through its carer, charged to
        /// the carer's thirst and a mother's hunger; 0: the old default).</summary>
        public int Paternity = 1, Nurse = 1;
        /// <summary>D20: 1 (runner default) = Catan HQ mechanics (D20.HqMode 1); 0 = the D19 default before D20.</summary>
        public int Hq = 1;
        /// <summary>D25.9 / WP2.2: --endow-missing 0|1|2 (1: each start hall gets, in its bin, the road and HQ materials among Log, Clay, Sheep
        /// and Hay that its own hexes do not produce; 2 (D26.2 diagnostic benchmark): the materials of two roads and one HQ of all four
        /// wares, whatever its hexes; 0: today).</summary>
        public int EndowMissing;
        /// <summary>D26 (R123): 1 (default) = primitive relief on (the sim default); 0 = every D26 mechanism off (the world before D26).</summary>
        public int D26 = 1;
        /// <summary>D26.3: --site-needs 0|1 (1: the heuristic reads the outstanding needs of sites in sight from its percept, remembers
        /// them and stops bringing a ware a site holds in full; 0: today).</summary>
        public int SiteNeeds;
        /// <summary>D28 WP4: --p3 hex, the Phase 3 switches of the heuristic brain as a mask (bits: <c>HeuristicPolicy.P3Names</c>); -1 = the
        /// policy's defaults. --food-mode forage|produce: 1 = arm F (food from foraging only), 0 = today.</summary>
        public int P3 = -1, FoodMode;
        /// <summary>D28 WP4: attach the Phase3Observer (observer only; not part of the run).</summary>
        public bool Phase3Obs;
        /// <summary>D24: attach the TimeBudgetObserver (observer only; not part of the run, not in SpecMeta).</summary>
        public bool TimeBudget;
        /// <summary>D23: the HQ development radius for this run (0: the sim default, 6 since D23.2); tests of other mechanisms that need the
        /// pre-D23 start areas set 10. Not a world option of the parsed command line.</summary>
        public int HqRadius;
        /// <summary>D19.4 experiment knobs: --bond-threshold ticks (0 = UN5 default) and --encounter-night 0|1 (-1 = UN5 default).</summary>
        public int BondThreshold, EncounterNightOnly = -1, BondSleep;
        /// <summary>D19 WP2: the starting scenario (<c>--scenario dev:N[,prim:M]</c>); null = today's wilderness start (byte-identical).</summary>
        public God.Train.Scenario.ScenarioSpec Scenario;
        /// <summary>D28 WP1 (bench only, null otherwise): called once with the sim after the start (before tick 1), and after every tick's
        /// observers. Read-only hosts (timers, samplers, hashing, a save); never part of the run, never in SpecMeta.</summary>
        public Action<GodSim> OnStart; public Action<GodSim, long> AfterTick;
        /// <summary>D28 WP2: <c>--memo-check 1</c> recomputes every planner memo and index answer uncached and throws on a difference
        /// (<c>HeuristicPolicy.MemoCrossCheck</c>). Diagnostics only: the run and its hash are unchanged; not in SpecMeta.</summary>
        public bool MemoCheck;
        /// <summary>D28 WP2 batch 3 (W3-5): <c>--release-dead N</c> releases a dead person's working state N days after its death (0 =
        /// off, the default; N &gt;= 1). An option of the run spec (recorded in run.json and checkpoints), applied to the world by
        /// <see cref="HeuristicRun.ApplyRelease"/>. It changes the state hash (tombstones) but not the live hash (<c>GodSim.LiveHash</c>).</summary>
        public int ReleaseDead;
        /// <summary>D28 A2: <c>--overlay 0</c> makes no UN6 overlay store (heuristic-only brain only; refused for the trained and mixed
        /// brains). 1 (the default outside research) keeps today's behaviour. Run configuration, applied by <see cref="HeuristicRun.ApplyRunConfig"/>.</summary>
        public int Overlay = 1;
        /// <summary>Whether founder <paramref name="id"/> is treated by the gear or knowledge option.</summary>
        public bool GearOf(int id) => GearEvery > 0 && id % GearEvery == 0;
        public bool KnowsAtStart(int id) => KnowEvery <= 1 || id % KnowEvery == 0;
        public bool KnowRecipes(int id) => KnowWhat == "designs" || KnowsAtStart(id);
        public bool KnowDesigns(int id) => KnowWhat == "recipes" || KnowsAtStart(id);
        /// <summary>True when every D18.6 option is at its default (the run is today's run).</summary>
        /// <summary>Copies the world-economy options (D18.2 onwards) from <paramref name="o"/> (the command line's parsed options).</summary>
        public HRunSpec WorldFrom(HRunSpec o) { ForageStock = o.ForageStock; ForageRegenPerDay = o.ForageRegenPerDay; LeanDays = o.LeanDays; LeanPermille = o.LeanPermille; BareRest = o.BareRest; ToolYield = o.ToolYield; MadeFood = o.MadeFood; Provision = o.Provision; FoodPortions = o.FoodPortions; LeanReserve = o.LeanReserve; MateHome = o.MateHome; KinFood = o.KinFood; SurvivalFirst = o.SurvivalFirst; SurplusOffers = o.SurplusOffers; TradeReach = o.TradeReach; TradeValue = o.TradeValue; Econ = o.Econ; Preserve = o.Preserve; Paternity = o.Paternity; Nurse = o.Nurse; Hq = o.Hq; EndowMissing = o.EndowMissing; D26 = o.D26; SiteNeeds = o.SiteNeeds; P3 = o.P3; FoodMode = o.FoodMode; BondThreshold = o.BondThreshold; EncounterNightOnly = o.EncounterNightOnly; BondSleep = o.BondSleep; return this; }
        public bool D18Default => ForagePlaces == 0 && ForageStock == 0 && ForageRegenPerDay == 0 && LeanDays == 0 && ToolYield == 0 && MadeFood == 1000 && Provision == 1 && FoodPortions == 6 && LeanReserve == 2 && MateHome == 0 && KinFood == 0 && SurvivalFirst == 0 && SurplusOffers == 0 && TradeReach == 4 && TradeValue == 0 && GearEvery == 0 && KnowEvery <= 1 && Personality.IsDefault && Econ == 1 && Preserve == 0 && Paternity == 1 && Nurse == 1 && Hq == 1 && EndowMissing == 0 && D26 == 1 && SiteNeeds == 0 && P3 < 0 && FoodMode == 0 && BondThreshold == 0 && EncounterNightOnly < 0 && BondSleep == 0;
        /// <summary>WP4 (R109): the unified heuristic default before the re-pin (pinned 6e77f230fca02912): P, econ, paternity and nursing off.</summary>
        public HRunSpec OldDefault() { Provision = 0; FoodPortions = 1; LeanReserve = 0; Econ = 0; Paternity = 0; Nurse = 0; Hq = 0; return this; }
    }

    public sealed class HRunResult
    {
        public long Seed; public string Arm = ""; public int Persons, Adults, AliveDay10, AliveEnd, AdultsAliveEnd;
        public Dictionary<string, int> Deaths = new Dictionary<string, int>();
        public double[] MeanNeed = new double[NeedChannels.Count];
        public int[] PeakNeed = new int[NeedChannels.Count];
        public long Samples, SitesPlaced, SitesCompleted, OccupancyEntered, OccupancySamples, LabourUnits, Materials;
        public Dictionary<string, int> CompletedByDesign = new Dictionary<string, int>();
        public Dictionary<string, long> Collected = new Dictionary<string, long>(), Materialised = new Dictionary<string, long>(), Deposited = new Dictionary<string, long>(), Carried = new Dictionary<string, long>();
        public long CarriedDistance, Drinks, Forages, Sleeps, SleepsInShelter;
        public Dictionary<string, long> Refused = new Dictionary<string, long>();
        public Dictionary<string, long> Interactions = new Dictionary<string, long>();
        public long Decisions;
        public Dictionary<string, int> Findings = new Dictionary<string, int>();
        public List<Dictionary<string, object>> People = new List<Dictionary<string, object>>();
        public long DecisionsHeuristic, DecisionsOther;
        public ulong Hash;
        public double Seconds;
        /// <summary>S1 stall diagnostics: one row per day (collected, deposited, stores, stored/capacity, raw stock, refusals, goal decisions).</summary>
        public List<Dictionary<string, object>> Daily = new List<Dictionary<string, object>>();
        /// <summary>S2: goods manufactured (Crafted) and used (eaten, built in, used as a tool, installed, occupied as a fixture) by ware;
        /// workshops completed by design, upgrades completed by design and level.</summary>
        public Dictionary<string, long> Made = new Dictionary<string, long>(), Used = new Dictionary<string, long>();
        public Dictionary<string, long> UsedHow = new Dictionary<string, long>();
        /// <summary>E1: foraged lots by ware, consumed units by ware and reason (every ware), applied takes by target kind and ware.</summary>
        public Dictionary<string, long> Foraged = new Dictionary<string, long>(), ConsumedBy = new Dictionary<string, long>(), Takes = new Dictionary<string, long>(), Relieved = new Dictionary<string, long>(), Applied = new Dictionary<string, long>(), MakeIntent = new Dictionary<string, long>();
        public Dictionary<string, int> Workshops = new Dictionary<string, int>(), Upgrades = new Dictionary<string, int>();
        /// <summary>E1b: reliefs (NeedRelieved, drink and wash) of a channel while it pressed (the person's last sampled level at least <see cref="PressedAt"/>), by channel; mean level by 10-day window.</summary>
        public Dictionary<string, long> ReliefPressed = new Dictionary<string, long>();
        public Dictionary<string, long> EndStock = new Dictionary<string, long>();
        public List<Dictionary<string, double>> NeedByWindow = new List<Dictionary<string, double>>();
        public const int PressedAt = 100;
        public Dictionary<string, long> Stack = new Dictionary<string, long>();
        /// <summary>S3 demography: births, conceptions, deaths of infants (helpless) and of children born in the run, children born in the run who reached adulthood, alive by day (every 10 days), adults born in the run alive at the end, the gate.</summary>
        public int Births, Conceptions, InfantDeaths, ChildDeaths, ReachedAdult, BornAdultsEnd, BornAliveEnd, FoundersAliveEnd, MaxGeneration;
        public SortedDictionary<int, int> AliveByDay = new SortedDictionary<int, int>();
        public Dictionary<string, int> DeathsBorn = new Dictionary<string, int>();
        public Dictionary<string, long> Family = new Dictionary<string, long>();
        public bool S3Met;
        /// <summary>S4: communication, exchange, promises, sharing (policy counters and observed hand-overs), told knowledge, specialisation
        /// per 40-day window, communities at day 60 and the end, and the S4 gate.</summary>
        public Dictionary<string, long> Social = new Dictionary<string, long>();
        public double DesignsDay100 = -1;
        public List<Dictionary<string, object>> Specialisation = new List<Dictionary<string, object>>();
        public Dictionary<string, object> CommunitiesDay60, CommunitiesEnd;
        public double PracticeMaxMean;
        public bool S4Met;
        public Dictionary<string, object> S4 = new Dictionary<string, object>();
        /// <summary>S5: conflict counters (policy and observed), landed strikes per 10-day window, the S5 gate.</summary>
        public Dictionary<string, long> Conflict = new Dictionary<string, long>();
        public SortedDictionary<int, int> StrikesByWindow = new SortedDictionary<int, int>();
        public bool S5Met;
        public Dictionary<string, object> S5 = new Dictionary<string, object>();
        /// <summary>S6: new settlements (observer), housing ratio at night (sleeping places per living person; share asleep under a roof), the S6 gate.</summary>
        public Dictionary<string, object> Settlements;
        public SortedDictionary<int, int> SettlementsByDay = new SortedDictionary<int, int>();
        public SortedDictionary<int, double> PlacesPerPersonByDay = new SortedDictionary<int, double>(), RoofedShareByDay = new SortedDictionary<int, double>();
        public int NewSettlements, NewSettlementsAlive;
        public bool S6Met;
        public Dictionary<string, object> S6 = new Dictionary<string, object>();
        /// <summary>S7: P7 scorecard per founder line (maternal) and per birth tribe; observed lives (with --lives); the save/load continuation check.</summary>
        public Dictionary<string, object> ScoreLine, ScoreTribe, SaveLoad;
        public List<Dictionary<string, object>> Lives;
        /// <summary>D18: one row per founder: treatment (gear, initial knowledge, archetype) and outcome (alive, children, descendants, goods made and used).</summary>
        public List<Dictionary<string, object>> Founders = new List<Dictionary<string, object>>();
        /// <summary>D18.4: acquisitions by kind (ordinary store withdrawals, unfamiliar stores, coercive) and the fates of the acquired units (<see cref="AcquisitionObserver"/>).</summary>
        public Dictionary<string, object> Acquisition;
        /// <summary>D18.2: the food observer's counts (forage distance from home, eaten fresh or stored by season, bare refusals) and daily stock rows.</summary>
        public Dictionary<string, object> Food;
        /// <summary>D18 prosperity to children: children's meals by feeder, food provenance and parents' producer status; children's outcomes (<see cref="KinObserver"/>).</summary>
        public Dictionary<string, object> Kin;
        /// <summary>D19 WP1: goods moved between settlements and tribes, building utilisation, tool productivity, prosperity per household, settlement and lineage (<see cref="EvidenceObserver"/>).</summary>
        public Dictionary<string, object> Evidence;
        /// <summary>D19 WP2: what the scenario built (corners, buildings, founders) and each developed settlement's occupancy on the last night.</summary>
        public Dictionary<string, object> Scenario;
        /// <summary>D27 WP5 (--time-budget 1): the time-budget observer's summary, whole run and by founder archetype.</summary>
        public Dictionary<string, object> TimeBudget;
        /// <summary>D27 WP5: the population ledger at the end, produced and consumed by reason per ware, and the allowance-waste and crop-rot counts.</summary>
        public Dictionary<string, object> Ledger;
        /// <summary>D27 WP5: every 10 days, per faction: completed HQs, cities (citadels) and roads.</summary>
        public List<Dictionary<string, object>> Territory = new List<Dictionary<string, object>>();
        /// <summary>D28 WP4 slice 0 (--phase3-obs 1, or with --time-budget 1): the Phase 3 measurement fields (<see cref="Phase3Observer"/>).</summary>
        public Dictionary<string, object> Phase3;
    }

    /// <summary>
    /// The headless community runner for the heuristic brain (and the neural arms beside it). A real <c>GodSim</c> with the unified
    /// world on, <see cref="HRunSpec.Tribes"/> tribes of <see cref="HRunSpec.PerTribe"/> (one tribe: the second faction GodSim needs is
    /// removed at tick 0, as in <c>UnifiedWorld</c>), the game's own decision site and brain kind; the runner only reads events and
    /// bodies to measure. Reference/mechanical evidence: the heuristic brain is scripted reasoning, not learning.
    /// </summary>
    public static class HeuristicRun
    {
        /// <summary>D18.4: a depositor awake within this many lattice edges of a store counts as present at a withdrawal.</summary>
        public const int AcqPresentEdges = 2;

        /// <summary>Shared by the heuristic runner and the trace exporter: the world-side tuning of a run spec (everything except the brain kind).</summary>
        public static void ApplyTuning(HRunSpec spec, SimTuning tuning)
        {
            tuning.Unification.Enabled = 1;
            tuning.Unification.Needs.ActiveMask = spec.NeedMask;
            if (spec.CarryWeight > 0) { tuning.Population.CarryWeight = spec.CarryWeight; tuning.Unification.UN5.CarryStrength = spec.CarryWeight; }
            if (spec.Conflict == 0) tuning.Unification.Conflict = 0; // S5 variant: no conflict physics
            if (spec.ForagePlaces > 0) tuning.Unification.UN1.ForagePlacesPerHex = spec.ForagePlaces; // D18.6 arm
            if (spec.ForageStock < 0 || spec.ForageRegenPerDay < 0 || spec.LeanDays < 0 || spec.LeanPermille < 0) throw new ArgumentException("D18.2: forage options must not be negative");
            if (spec.ForageStock == 0 && (spec.ForageRegenPerDay != 0 || spec.LeanDays != 0)) throw new ArgumentException("D18.2: --forage-regen and --lean-days need --forage-stock (finite places)");
            if (spec.ToolYield < 0 || spec.MadeFood <= 0) throw new ArgumentException("D18: --tool-yield >= 0, --made-food > 0");
            tuning.Unification.D18.ToolYieldPermille = spec.ToolYield; tuning.Unification.D18.MadeFoodNutritionPermille = spec.MadeFood; // D18 / D15.4 arms (defaults: today)
            if (spec.FoodPortions < 1 || spec.LeanReserve < 0) throw new ArgumentException("D18: --food-portions >= 1, --lean-reserve >= 0");
            tuning.Unification.D18.MadeFoodPortions = spec.FoodPortions; // D18 / D15.4 arm (1: today)
            if (spec.ForageStock > 0) { var d18t = tuning.Unification.D18; d18t.ForageStock = spec.ForageStock; d18t.ForageRegenPerDay = spec.ForageRegenPerDay; d18t.LeanDays = spec.LeanDays; d18t.LeanRegenPermille = spec.LeanPermille; } // D18.2 arm
            if (spec.KnowWhat != "recipes" && spec.KnowWhat != "designs" && spec.KnowWhat != "both") throw new ArgumentException("--know-what: recipes, designs or both");
            if (spec.Paternity != 0) tuning.Unification.UN5.Paternity = 1; // D19.4 (R109 default; 0: yesterday's closest man)
            if (spec.BondThreshold > 0) tuning.Unification.UN5.EncounterBondTicks = spec.BondThreshold; // D19.4 experiment knobs (0 / -1: tuning default)
            if (spec.EncounterNightOnly >= 0) tuning.Unification.UN5.EncounterNightOnly = spec.EncounterNightOnly;
            if (spec.BondSleep > 0) tuning.Unification.UN5.BondSleepPermille = spec.BondSleep;
            if (spec.Nurse != 0) tuning.Unification.UN5.NurseEvery = NurseEveryTicks; // D19.5 (R109 default; 0: off)
            if (spec.Hq != 0) tuning.Unification.D20.HqMode = 1; // D20 (R110 runner default; 0: the D19 default)
            if (spec.HqRadius > 0) tuning.Unification.D20.HqDevRadius = spec.HqRadius; // D23: an explicit radius (tests)
            if (spec.EndowMissing < 0 || spec.EndowMissing > 2) throw new ArgumentException("--endow-missing 0|1|2");
            if (spec.D26 == 0) tuning.Unification.D26 = God.Sim.Unified.D26Tuning.Off(); // D26 (R123): primitive relief off
            if (spec.EndowMissing != 0) tuning.Unification.D20.StartEndowMissing = spec.EndowMissing; // D25.9 / WP2.2 arm 1; D26.2 diagnostic arm 2 (all four wares); 0: today
        }

        /// <summary>D19.5: how often a carer nurses a thirsty infant when <c>--nurse 1</c> (ticks).</summary>
        public const int NurseEveryTicks = 30;

        /// <summary>Shared: the options of the heuristic brain (no-op for another brain).</summary>
        public static void ApplyBrain(HRunSpec spec, HeuristicPolicy heur)
        {
            if (heur != null && spec.Housing == 0) heur.HousingPlaceValue = 0; // S5 variant: no housing pressure
            if (heur != null && spec.Found == 0) heur.FoundOn = false; // S6 variant: no founding
            if (heur != null && spec.TakeCost == 0) heur.TakeCostOn = false; // S6 variant: takes without their social cost
            if (heur != null && spec.NetValue == 0) heur.NetValuation = false; // E1b variant: a made good valued by its own use only (slice 1)
            if (heur != null && spec.DisputeNet == 0) heur.DisputeNetOfOwnCost = false; // E1b variant: a dispute weighs the good's whole value (S5 rule)
            if (heur != null && spec.AmenityGate == 0) heur.AmenityGate = false; // E1b variant: no survival gate on the amenity needs
            if (heur != null && spec.HomeNights >= 0) heur.HomeNights = spec.HomeNights; // E1b variant: nights at a place before it is home (0 = off)
            if (heur != null && spec.Provision != 0) heur.Provision = true; // D18 storage arm
            if (heur != null) heur.Means.ScaleMadeFood(spec.MadeFood); // D18: the belief follows the physics (1000: no change)
            if (heur != null) heur.Means.SetMadeFoodPortions(spec.FoodPortions); // D18: the belief of a recipe's yield follows the physics (1: no change)
            if (heur != null) heur.LeanReserve = spec.LeanReserve; // D18 lean foresight arm (0: off)
            if (spec.MateHome < 0) throw new ArgumentException("D18: --mate-home >= 0");
            if (heur != null) heur.MateHome = spec.MateHome; // D18 prosperity to children arm (0: off)
            if (heur != null) heur.KinFood = spec.KinFood != 0; // D18 prosperity to children arm (0: off)
            if (heur != null) heur.SurvivalFirst = spec.SurvivalFirst; // D18 prosperity to children arm (0: off)
            if (heur != null) { heur.SurplusOffers = spec.SurplusOffers != 0; heur.TradeReach = spec.TradeReach; heur.TradeValueByNeeds = spec.TradeValue != 0; } // D18.3 arms (off / 4: today)
            if (heur != null && spec.ForageStock > 0) heur.BareRestTicks = spec.BareRest; // D18.2: only a finite world shows a bare place
            if (heur != null) { heur.StockAware = heur.BinFlow = heur.SiteMemo = spec.Econ != 0; heur.PreserveSpoiling = spec.Preserve != 0; } // D19 WP3 arms (0: today)
            if (spec.SiteNeeds < 0 || spec.SiteNeeds > 1) throw new ArgumentException("--site-needs 0|1");
            if (heur != null) heur.SiteNeeds = spec.SiteNeeds != 0; // D26.3 (0: today)
            if (heur != null && spec.P3 >= 0) heur.P3Mask = spec.P3; // D28 WP4 (-1: the policy defaults)
            if (heur != null) heur.ForageOnlyFood = spec.FoodMode == 1; // D28 WP4 arm F (0: today)
            if (heur != null) heur.Personality = spec.Personality; // D18.6: default none (minds are seeded at their first decision, after this)
            if (heur != null) heur.MemoCrossCheck = spec.MemoCheck; // D28 WP2 cross-check (diagnostics; off by default)
        }

        /// <summary>D28 W3-5 / A2: the run's configuration that is not tuning: release of the dead (<see cref="HRunSpec.ReleaseDead"/> days
        /// after death; 0 off) and the overlay (<see cref="HRunSpec.Overlay"/>). Like <see cref="ApplyBrain"/>: applied at the start and
        /// again after a load.</summary>
        public static void ApplyRunConfig(HRunSpec spec, GodState s)
        {
            if (s?.Population == null) return;
            s.Population.ReleaseDeadAfterTicks = spec.ReleaseDead > 0 ? (long)spec.ReleaseDead * s.Setup.TicksPerDay : 0;
            if (spec.Overlay == 0) UnifiedState.DropOverlays(s.Unification); // D28 A2 (refuses any brain but the heuristic one)
        }

        /// <summary>Shared: founder knowledge and gear of one founder (designs, recipes, gear), as at tick 0.</summary>
        public static void GrantStart(HRunSpec spec, GodState s, int id)
        {
            var n = s.Population.Find(id);
            if (spec.Designs && n.Stage == LifeStage.Adult && spec.KnowDesigns(id))
                foreach (var d in Catalogue.Buildings)
                    if (d.Levels.Count > 0 && (d.Levels[0].CollectWare != Ware.None || spec.AllDesigns && HasPlaceRow(d)) && (d.Placement != PlacementRule.Settlement && d.Placement != PlacementRule.Road || s.Tuning.Unification.D20.HqMode != 0)) Knowledge.Learn(s.Unification.PersonOf(id).Brain, KnowledgeKind.Design, CatId.Row(d.CatId));
            if (spec.Designs && n.Stage == LifeStage.Adult && spec.KnowRecipes(id)) UnifiedLife.KnowAllRecipes(s.Unification.PersonOf(id).Brain); // S3: recipes are knowledge (children learn them by watching)
            if (spec.GearOf(id)) // D18.6 arm: founder gear, made like a crafted lot (no owner, no use limit), carried from tick 0
                foreach (var gw in GearList(spec.GearWares)) Goods.Produce(s, null, Holder.Carry(id), gw, 1, -1, 0, Owner.None, ProduceReason.Founder, id, 0);
        }

        public static HRunResult Run(HRunSpec spec)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var tuning = new SimTuning();
            ApplyTuning(spec, tuning);
            switch (spec.Arm)
            {
                case "v2": tuning.Unification.Brain.Kind = BrainKind.Trained; tuning.Unification.Brain.Artifact = 2; break;
                case "v3": tuning.Unification.Brain.Kind = BrainKind.Trained; tuning.Unification.Brain.Artifact = 3; break;
                case "mixed": tuning.Unification.Brain.Kind = BrainKind.Trained; tuning.Unification.Brain.Artifact = 3; break;
                default: tuning.Unification.Brain.Kind = BrainKind.Heuristic; break;
            }
            int factions = Math.Max(2, spec.Tribes);
            var setup = new GameSetup((ulong)spec.Seed, GameSetup.NoHuman, factions) { Population = true, StartNpcsPerFaction = spec.PerTribe, Victory = VictorySpec.SandboxOnly() };
            if (spec.LifeScale > 0) setup.LifeScale = spec.LifeScale;
            God.Train.Scenario.ScenarioBuilder.Configure(spec.Scenario, setup, spec.PerTribe); // D19 WP2 (null: no change)
            var sim = GodSim.Create(setup, tuning);
            var s = sim.State;
            var scen = God.Train.Scenario.ScenarioBuilder.Apply(spec.Scenario, s); // D19 WP2: developed starts, before tick 0 (null: no change)
            var ids = new List<int>();
            foreach (var n in s.Population.Npcs.ToArray())
            {
                if (!Bodies.IsLivingPerson(n) || s.Unification.PersonOf(n.Id) == null) continue;
                if ((int)n.Faction < spec.Tribes || spec.Tribes >= factions) ids.Add(n.Id);
                else PopulationModule.Kill(s, new EventBuffer(), n, DeathCause.None);
            }
            ids.Sort();
            HeuristicPolicy heur = null; MixedPolicy mixed = null;
            var rt = s.Unification.BrainRuntime;
            if (spec.Arm == "mixed")
            {
                heur = new HeuristicPolicy();
                var v3 = (BrainPolicy)rt.Own;
                mixed = new MixedPolicy(id => id % 2 == 0 ? 0 : 1, heur, v3);
                rt.Inject(mixed, ControlOrigin.Policy);
            }
            else heur = rt.Policy as HeuristicPolicy;
            ApplyBrain(spec, heur);
            ApplyRunConfig(spec, s); // D28 W3-5 (0: off)
            var res = new HRunResult { Seed = spec.Seed, Arm = spec.Arm, Persons = ids.Count };
            var dbg = Environment.GetEnvironmentVariable("S2DEBUG");
            if (heur != null && !string.IsNullOrEmpty(dbg)) { int who = int.Parse(dbg); heur.Trace = (id, line) => { if (who < 0 || id == who) Console.Error.WriteLine(id + " " + line); }; }
            var adult = new Dictionary<int, bool>();
            foreach (int id in ids)
            {
                var n = s.Population.Find(id);
                adult[id] = n.Stage == LifeStage.Adult;
                if (adult[id]) res.Adults++;
                GrantStart(spec, s, id);
            }
            if (scen != null && (spec.Scenario.Full != 0 || spec.Scenario.Stock != 0)) God.Train.Scenario.ScenarioBuilder.KnowledgeCheck(s, scen, spec, false); // D27 WP3: read-only
            var founders = new List<int>(ids);
            var founderDays = new Dictionary<int, SortedDictionary<string, int>>(); foreach (int fid in founders) founderDays[fid] = new SortedDictionary<string, int>(StringComparer.Ordinal); // D18: conception conditions per founder
            var per = ids.ToDictionary(i => i, i => new PersonStats());
            var last = new Dictionary<int, (int thirst, int nutrition)>();
            var cause = new Dictionary<int, string>();
            var collectedAt = new Dictionary<(int, int), int>(); // (actor, ware) -> node of the last collection
            var buildingNode = new Dictionary<int, int>();
            var events = new List<SimEvent>();
            int tpd = s.Setup.TicksPerDay;
            long end = (long)spec.Days * tpd;
            long samples = 0; var needSum = new double[NeedChannels.Count];
            var lastLvl = new Dictionary<int, int[]>(); var winSum = new double[NeedChannels.Count]; long winSamples = 0; long needWin = 10L * s.Setup.TicksPerDay;
            void Pressed(int actor, NeedChannel ch) { if (lastLvl.TryGetValue(actor, out var lv) && lv[(int)ch] >= HRunResult.PressedAt) Inc(res.ReliefPressed, ch.ToString()); }
            long decisions0 = rt.Decisions;
            var idset = new HashSet<int>(ids);
            long dayCollected = 0, dayDeposited = 0, dayPlaced = 0, dayCompleted = 0; var dayRefused = new SortedDictionary<string, long>(StringComparer.Ordinal);
            var goalPrev = new long[24];
            var madeSet = new HashSet<Ware>(new CatalogueMeans().Made);
            // E1b: a made good that relieves a need by its use and stays (a toy played with, an ornament looked at, a furnishing used)
            // is used when the relief names it as the source (NeedRelieved.Source is the source object's catalogue id)
            var madeCat = new Dictionary<int, Ware>();
            foreach (var w in madeSet) { var od = InteractionBook.Default.OfWare(w); if (od != null) madeCat[od.CatId] = w; }
            long dayMade = 0, dayUsed = 0; var craftedLots = new HashSet<int>();
            int birthsPrev = 0, concPrev = 0; var born = new HashSet<int>(); var newborn = new List<int>(); var bornTick = new Dictionary<int, long>(); var gen = new Dictionary<int, int>();
            int infantMilli = s.Tuning.Unification.UN5.InfantMilli;
            var lastFed = new Dictionary<int, long>(); var lastDrink = new Dictionary<int, long>(); // S7: infant thirst diagnosis
            // ---- S7: observed lives (P7 scorecard, life histories) and the save/load continuation ----
            var lives = new Dictionary<int, LifeRec>();
            foreach (int id in ids) { var n0 = s.Population.Find(id); lives[id] = new LifeRec { Id = id, Tribe = (int)n0.Faction, Line = id }; }
            LifeRec L(int id) => lives.TryGetValue(id, out var lr) ? lr : null;
            GodSim saved = null; var savedAt = new List<(long tick, ulong hash)>(); long saveTick = spec.SaveDay > 0 ? (long)spec.SaveDay * tpd - 1 : -1;
            var foods = new HashSet<Ware>(new CatalogueMeans().Foods); bool madeOrFood(Ware w) => foods.Contains(w);
            // ---- S4 observers ----
            var toldKnow = new HashSet<(int, int, int)>(); // (person, what, index) learned by being told
            var handOvers = new List<(int from, int to, long tick)>(); var hoUsed = new HashSet<int>();
            var stockedBy = new Dictionary<int, HashSet<int>>(); // building -> persons who deposited there
            long winTicks = 40L * tpd; var act = new Dictionary<(int person, int win), Dictionary<string, int>>();
            // ---- S5 observers: landed strikes by the striker's own reason, attackers struck back by several (collective defence) ----
            var settleObs = new SettlementObserver(); settleObs.Init(s, scen?.Halls); long nightAt = tpd * 9L / 10; int lastNight = -1; List<Dictionary<string, object>> scenNight = null;
            var attacks = new List<(int attacker, int victim, long tick)>(); var defenders = new Dictionary<int, HashSet<int>>(); var collective = new HashSet<int>();
            // ---- D18.4: acquisitions (ordinary store withdrawals vs coercive) and the fates of acquired units (observer only) ----
            var acq = new AcquisitionObserver(new AcquisitionObserver.Facts
            {
                BuildingOfBin = bin => { foreach (var bb in s.Unification.Buildings) if (bb.Storage == bin || bb.WorkOut == bin || bb.WorkIn == bin) return bb.Id; return 0; },
                NightBuilding = id => s.Unification.PersonOf(id)?.NightBuilding ?? 0,
                Alive = id => s.Population.Find(id)?.Alive == true,
                AwakeNear = (id, b) => { var n = s.Population.Find(id); var bb = s.Unification.BuildingById(b); return n != null && n.Alive && !n.Action.Asleep && bb != null && s.Territory.Grid.Distance(n.Node, bb.Node) <= AcqPresentEdges; },
            }, tpd, id => idset.Contains(id));
            var food = new FoodObserver(s, id => idset.Contains(id)); // D18.2
            var evid = new EvidenceObserver(s, id => idset.Contains(id), settleObs, heur, spec.Days); // D19 WP1 (observer only)
            var kin = new KinObserver(s); var diedAs = new Dictionary<int, string>(); var deathNote = new Dictionary<int, string>(); // D18 prosperity to children (observer only)
            (int, int) ParentsOf(int id) => lives.TryGetValue(id, out var pl) ? (pl.Mother, pl.Father) : (0, 0);
            int OtherParentOfLast(int f) { var lf = L(f); if (lf == null || lf.Children.Count == 0) return 0; var lc = L(lf.Children[lf.Children.Count - 1]); return lc == null ? 0 : lc.Mother == f ? lc.Father : lc.Mother; }
            var geo6 = FoodObserver.Geography(s, 6); var geo10 = FoodObserver.Geography(s, 10); // D18: raws near each start hall (settlement radius 6, and 10)
            void Act(int person, long tick, string what) { var key = (person, (int)(tick / winTicks)); if (!act.TryGetValue(key, out var dd)) act[key] = dd = new Dictionary<string, int>(); dd[what] = (dd.TryGetValue(what, out int q) ? q : 0) + 1; }
            var found25 = s.Tuning.Unification.D20.HqMode != 0 ? new FoundingObserver(s, spec.Seed) : null; // D25 WP2.2 (observer only)
            var tb24 = spec.TimeBudget ? new TimeBudgetObserver(s) : null; // D24 (observer only)
            var p3o = spec.Phase3Obs ? new Phase3Observer(s) : null; // D28 WP4 (observer only)
            long allowWasted = 0, allowWastedUnits = 0, cropRotted = 0, cropRottedUnits = 0; // D27 WP5 (observer only)
            void SampleTerritory(int day)
            {
                if (res.Territory.Count > 0 && (int)res.Territory[res.Territory.Count - 1]["day"] == day) return;
                var fr = new List<Dictionary<string, object>>();
                for (int fq = 0; fq < s.FactionCount; fq++) fr.Add(new Dictionary<string, object> { ["faction"] = fq, ["hqs"] = s.Territory.Hqs.Count(h => !h.Site && (int)h.Faction == fq), ["hq_sites"] = s.Territory.Hqs.Count(h => h.Site && (int)h.Faction == fq), ["cities"] = s.Territory.Hqs.Count(h => !h.Site && h.Citadel && (int)h.Faction == fq), ["roads"] = s.Territory.Roads.Count(rd => (int)rd.Faction == fq) });
                res.Territory.Add(new Dictionary<string, object> { ["day"] = day, ["factions"] = fr });
            }
            spec.OnStart?.Invoke(sim);
            for (long t = 0; t < end; t++)
            {
                sim.Step(1);
                tb24?.Tick(heur); p3o?.Tick(heur);
                if (s.Tick % (10L * tpd) == 0) SampleTerritory((int)(s.Tick / tpd));
                events.Clear(); sim.DrainInto(events);
                found25?.Tick(s, heur, ids);
                foreach (var e in events)
                {
                    found25?.OnEvent(e, s); p3o?.OnEvent(e);
                    acq.OnEvent(e, s.Tick); evid.OnEvent(e, s.Tick); food.OnEvent(e, s.Tick); kin.OnEvent(e, ParentsOf);
                    // ---- E1: per-ware books of every ware (row status): foraged, consumed by reason, takes by ware and source, equipped ----
                    if (e is AllowanceWasted aw0) { allowWasted++; allowWastedUnits += aw0.Amount; }
                    if (e is CropRotted cr0) { cropRotted++; cropRottedUnits += cr0.Units; } // P2-3 crop rot (observer only)
                    if (e is TeachingGesture tg0 && idset.Contains(tg0.Actor)) per[tg0.Actor].Teaches++;
                    if (e is ForageCollected fc0 && idset.Contains(fc0.Actor)) Inc(res.Foraged, fc0.Ware.ToString());
                    else if (e is Consumed cs0 && cs0.Count > 0) Inc(res.ConsumedBy, cs0.Ware + " " + cs0.Reason, cs0.Count);
                    else if (e is ControlApplied ta0 && ta0.Control == Prim.Take && idset.Contains(ta0.Actor)) { Inc(res.Takes, ta0.TargetKind + " " + (Ware)ta0.Ware); var tp0 = per[ta0.Actor]; tp0.Takes++; if (ta0.TargetKind == God.Sim.Unified.TargetKind.Npc) tp0.TakesPersons++; var tm0 = heur?.MindOf(ta0.Actor); if (tm0 != null) Inc(res.Takes, "by goal " + tm0.Goal + (tm0.Goal == HGoal.Make || tm0.Goal == HGoal.Upgrade || tm0.Goal == HGoal.House ? ":" + (tm0.Stack.Count > 0 ? tm0.Stack[tm0.Stack.Count - 1].Kind.ToString() : "none") : "") + " " + (Ware)ta0.Ware); }
                    else if (e is ControlFailed tf0 && tf0.Control == Prim.Take && idset.Contains(tf0.Actor)) per[tf0.Actor].TakesRefused++;
                    else if (e is NeedRelieved nr0 && idset.Contains(nr0.Actor))
                    {
                        Inc(res.Relieved, nr0.Channel.ToString()); Pressed(nr0.Actor, nr0.Channel);
                        if (madeCat.TryGetValue(nr0.Source, out var rw0)) { Inc(res.Used, rw0.ToString()); Inc(res.UsedHow, rw0 + " relieves " + nr0.Channel); var lr0 = L(nr0.Actor); if (lr0 != null) lr0.UsedMade++; }
                    }
                    if (e is WaterUsed wu0 && idset.Contains(wu0.Actor)) Pressed(wu0.Actor, wu0.Slot == 0 ? NeedChannel.Thirst : NeedChannel.Hygiene);
                    if (e is ControlApplied pa0 && idset.Contains(pa0.Actor)) Inc(res.Applied, pa0.Control.ToString());
                    // E1: a furnishing occupied (the S2 case below never ran for persons of the run: an earlier case took the event)
                    if (e is OccupancyChanged of0 && of0.Entered && of0.Fixture != 0 && idset.Contains(of0.Actor) && Resolver.LocateLot(s, of0.Fixture, out _, out var fw0)) Inc(res.UsedHow, fw0 + " occupied");
                    if (e is Equipped eq0 && idset.Contains(eq0.Actor) && madeSet.Contains((Ware)eq0.Ware)) { Inc(res.Used, ((Ware)eq0.Ware).ToString()); Inc(res.UsedHow, (Ware)eq0.Ware + " worn"); var le = L(eq0.Actor); if (le != null) le.UsedMade++; }
                    switch (e)
                    {
                        // ---- S3: demography ----
                        case God.Sim.Population.Households.NpcBorn nb when idset.Contains(nb.Mother): newborn.Add(nb.Npc); res.Births++; bornTick[nb.Npc] = s.Tick; gen[nb.Npc] = nb.Generation; if (nb.Generation > res.MaxGeneration) res.MaxGeneration = nb.Generation;
                            { var ml = L(nb.Mother); lives[nb.Npc] = new LifeRec { Id = nb.Npc, Tribe = (int)nb.Faction, Mother = nb.Mother, Father = nb.BioFather, Line = ml != null ? ml.Line : nb.Mother, Generation = nb.Generation, BornDay = (int)(s.Tick / tpd) };
                              ml?.Children.Add(nb.Npc); L(nb.BioFather)?.Children.Add(nb.Npc); }
                            break;
                        case God.Sim.Population.Households.PregnancyStarted ps when idset.Contains(ps.Mother): res.Conceptions++; break;
                        case God.Sim.Population.Households.NpcMatured nm when born.Contains(nm.Npc) && nm.From == LifeStage.Child: res.ReachedAdult++; break;
                        case ControlApplied ca when ca.Control == Prim.Use && ca.TargetKind == God.Sim.Unified.TargetKind.Npc && idset.Contains(ca.Actor) && madeOrFood((Ware)ca.Ware):
                            Inc(res.Family, "feed_uses");
                            if (ca.Status == MotorStatus.Accepted) lastFed[ca.TargetId] = s.Tick;
                            { var tn = s.Population.Find(ca.TargetId); if (tn != null && !UnifiedLife.Helpless(s, tn) && ca.Status == MotorStatus.Accepted) Inc(res.Social, "food_shared_with_non_infant"); }
                            break;
                        // ---- S4: knowledge told, hand-overs, practice of activities ----
                        case KnowledgeAcquired ka when ka.Source == KnowledgeSource.Told:
                            toldKnow.Add((ka.Npc, (int)ka.What, ka.Index)); Inc(res.Social, "told_" + ka.What.ToString().ToLowerInvariant() + "_learned"); break;
                        case ItemMoved iw when iw.Reason == MoveReason.Withdraw && iw.FromKind == HolderKind.Bin && iw.ToKind == HolderKind.Carry && idset.Contains(iw.ToId):
                        {
                            int bld = 0; foreach (var bb in s.Unification.Buildings) if (bb.Storage == iw.FromId || bb.WorkOut == iw.FromId) { bld = bb.Id; break; }
                            if (bld == 0) break;
                            bool own = stockedBy.TryGetValue(bld, out var sb2) && sb2.Contains(iw.ToId);
                            bool others = sb2 != null && sb2.Any(x => x != iw.ToId);
                            Inc(res.Social, own ? "store_takes_from_own_stock" : others ? "store_takes_from_others_stock" : "store_takes_unstocked");
                            break;
                        }
                        case ItemMoved im when im.Reason == MoveReason.HandOver && im.FromKind == HolderKind.Carry && im.ToKind == HolderKind.Carry:
                        {
                            Inc(res.Social, "hand_overs");
                            int back = -1;
                            for (int hi = handOvers.Count - 1; hi >= 0; hi--) { var hv = handOvers[hi]; if (s.Tick - hv.tick > 2L * tpd) break; if (!hoUsed.Contains(hi) && hv.from == im.ToId && hv.to == im.FromId) { back = hi; break; } }
                            if (back >= 0) { hoUsed.Add(back); hoUsed.Add(handOvers.Count); Inc(res.Social, "exchanges_observed"); { var la = L(im.FromId); var lb = L(im.ToId); if (la != null) { la.Exchanges++; la.TradedWith.Add(im.ToId); } if (lb != null) { lb.Exchanges++; lb.TradedWith.Add(im.FromId); } } }
                            { var la = L(im.FromId); if (la != null) la.GivenTo++; var lb = L(im.ToId); if (lb != null) lb.GotFrom++; }
                            handOvers.Add((im.FromId, im.ToId, s.Tick));
                            break;
                        }
                        case Struck sk when idset.Contains(sk.Actor):
                        {
                            Inc(res.Conflict, "strikes_landed"); if (sk.Killed) Inc(res.Conflict, "killing_blows"); if (sk.Ware != 0) Inc(res.Conflict, "strikes_with_held_" + ((Ware)sk.Ware).ToString().ToLowerInvariant());
                            int win = (int)(s.Tick / tpd) / 10 * 10; res.StrikesByWindow[win] = (res.StrikesByWindow.TryGetValue(win, out int swn) ? swn : 0) + 1;
                            var mk = heur?.MindOf(sk.Actor); int why = mk != null && mk.StrikeWhyTarget == sk.Target ? mk.StrikeWhyCode : 0;
                            string[] whyName = { "unknown", "retaliation_blow", "retaliation_theft", "retaliation_kin_blow", "kin_defence", "defence_of_another", "escalated_dispute", "gain" };
                            Inc(res.Conflict, "landed_" + whyName[why < whyName.Length ? why : 0]);
                            var an = s.Population.Find(sk.Actor); var tn = s.Population.Find(sk.Target);
                            if (an != null && tn != null) Inc(res.Conflict, an.Faction == tn.Faction ? "strikes_within_tribe" : "strikes_between_tribes");
                            // collective defence (observer): an attacker who struck a third person is struck by 2+ different others within 300 ticks
                            for (int ai = attacks.Count - 1; ai >= 0; ai--)
                            {
                                var at = attacks[ai]; if (s.Tick - at.tick > 300) break;
                                if (at.attacker != sk.Target || sk.Actor == at.victim) continue;
                                if (!defenders.TryGetValue(ai, out var dset)) defenders[ai] = dset = new HashSet<int>();
                                dset.Add(sk.Actor);
                                if (dset.Count >= 2 && collective.Add(ai)) Inc(res.Conflict, "collective_defence_events");
                                break;
                            }
                            attacks.Add((sk.Actor, sk.Target, s.Tick));
                            { var la = L(sk.Actor); if (la != null) { la.StrikesGiven++; la.StruckWho.Add(sk.Target); } var lb = L(sk.Target); if (lb != null) { lb.StrikesTaken++; lb.StruckBy.Add(sk.Actor); } }
                            break;
                        }
                        case ControlFailed f when idset.Contains(f.Actor):
                            Inc(res.Refused, f.Control + ":" + f.Status); per[f.Actor].Refused++;
                            { string rk = f.Control + ":" + f.Status; dayRefused[rk] = (dayRefused.TryGetValue(rk, out long rv) ? rv : 0) + 1; }
                            // P1: refusals while leading a sheep (herding diagnostics)
                            { var fn = s.Population.Find(f.Actor); if (fn != null && fn.Carry.Any(l => !l.Empty && l.Ware == Ware.Sheep)) Inc(res.Refused, "leading sheep " + f.Control + ":" + f.Status); }
                            break;
                        case WaterUsed w when idset.Contains(w.Actor): res.Drinks++; Inc(res.Interactions, "DrinkWash"); lastDrink[w.Actor] = s.Tick; break;
                        case ForageCollected fc when idset.Contains(fc.Actor): Act(fc.Actor, s.Tick, "forage"); res.Forages++; Inc(res.Interactions, "Forage"); break;
                        case Slept sl when idset.Contains(sl.Npc) && !sl.Woke:
                            res.Sleeps++;
                            if (s.Unification.PersonOf(sl.Npc)?.Occupying != 0) res.SleepsInShelter++;
                            break;
                        case SitePlaced sp0 when idset.Contains(sp0.Founder) && toldKnow.Contains((sp0.Founder, (int)KnowledgeKind.Design, CatId.Row(sp0.Design))): Inc(res.Social, "told_design_placed"); res.SitesPlaced++; dayPlaced++; Inc(res.Interactions, "PlaceSite"); per[sp0.Founder].Placed++; break;
                        case SitePlaced sp when idset.Contains(sp.Founder): res.SitesPlaced++; dayPlaced++; Inc(res.Interactions, "PlaceSite"); per[sp.Founder].Placed++; break;
                        case LabourContributed lc when idset.Contains(lc.Actor): Act(lc.Actor, s.Tick, "labour"); res.LabourUnits++; Inc(res.Interactions, "Labour"); per[lc.Actor].Labour++; break;
                        case MaterialContributed mc when idset.Contains(mc.Actor): res.Materials += mc.Units; Inc(res.Interactions, "Contribute"); break;
                        case SiteCompleted sc:
                            res.SitesCompleted++; dayCompleted++; Inc(res.CompletedByDesign, CatId.Code(sc.Design) + (sc.Level > 1 ? " L" + sc.Level : "")); buildingNode[sc.Building] = sc.Node;
                            { var lf = L(sc.Founder); if (lf != null) { lf.Buildings++; string bk = CatId.Code(sc.Design) + (sc.Level > 1 ? " L" + sc.Level : ""); lf.BuildingsBy[bk] = (lf.BuildingsBy.TryGetValue(bk, out int bq) ? bq : 0) + 1; } }
                            if (sc.Level > 1) Inc(res.Upgrades, CatId.Code(sc.Design) + " L" + sc.Level);
                            else if ((Catalogue.Building(sc.Design)?.Capabilities & Capabilities.Workstation) != 0) Inc(res.Workshops, CatId.Code(sc.Design));
                            break;
                        case OccupancyChanged oc when idset.Contains(oc.Actor) && oc.Entered: res.OccupancyEntered++; Inc(res.Interactions, "Occupy"); per[oc.Actor].Occupied++; break;
                        case RawCollected rc when idset.Contains(rc.Actor):
                            Inc(res.Collected, rc.Ware.ToString(), rc.Units); Inc(res.Interactions, "CollectRaw"); dayCollected += rc.Units; Act(rc.Actor, s.Tick, "collect " + rc.Ware);
                            per[rc.Actor].Collected += rc.Units; per[rc.Actor].Wares.Add((int)rc.Ware);
                            collectedAt[(rc.Actor, (int)rc.Ware)] = World.RawNodeById(s.Unification, rc.Node)?.Node ?? -1;
                            break;
                        case Deposited dp when idset.Contains(dp.Actor):
                            { if (!stockedBy.TryGetValue(dp.Building, out var sb)) stockedBy[dp.Building] = sb = new HashSet<int>(); sb.Add(dp.Actor); }
                            Inc(res.Deposited, dp.Ware.ToString(), dp.Units); Inc(res.Interactions, "Deposit"); per[dp.Actor].Deposited += dp.Units; dayDeposited += dp.Units;
                            if (collectedAt.TryGetValue((dp.Actor, (int)dp.Ware), out int from) && from >= 0)
                            {
                                var b = s.Unification.BuildingById(dp.Building);
                                int dist = b != null ? s.Territory.Grid.Distance(from, b.Node) : 0;
                                res.CarriedDistance += dist * dp.Units; Inc(res.Carried, dp.Ware.ToString(), dp.Units);
                                collectedAt.Remove((dp.Actor, (int)dp.Ware));
                            }
                            break;
                        case RawMaterialised rm: Inc(res.Materialised, rm.Ware.ToString(), rm.Units); break;
                        case InteractionCompleted ic when idset.Contains(ic.Actor) && ic.Status == MotorStatus.Accepted:
                            per[ic.Actor].Uses++;
                            if (ic.Effect == EffectKind.RecipeWork) Act(ic.Actor, s.Tick, "craft");
                            // a tool counts as used (manufactured goods) only when the lot itself was crafted in this run; endowment tools are listed apart
                            if (ic.Tool != Ware.None && craftedLots.Contains(ic.ToolLot) && L(ic.Actor) != null) L(ic.Actor).UsedMade++;
                            if (ic.Tool != Ware.None && craftedLots.Contains(ic.ToolLot)) { Inc(res.Used, ic.Tool.ToString()); Inc(res.UsedHow, ic.Tool + " as tool for " + ic.Effect); dayUsed++; }
                            else if (ic.Tool != Ware.None) Inc(res.UsedHow, "endowment " + ic.Tool + " as tool for " + ic.Effect);
                            break;
                        // ---- S2: manufacture and use ----
                        case Produced pr when pr.Reason == ProduceReason.Crafted:
                            { var lp = L(pr.Npc); if (lp != null) { string mk2 = pr.Ware.ToString(); lp.Made[mk2] = (lp.Made.TryGetValue(mk2, out int mq) ? mq : 0) + pr.Count; } }
                            Inc(res.Made, pr.Ware.ToString(), pr.Count); dayMade += pr.Count; craftedLots.Add(pr.Lot); craftedLots.Add(pr.IntoLot); break;
                        case Consumed cs when madeSet.Contains(cs.Ware) && (cs.Reason == ConsumeReason.Eaten || cs.Reason == ConsumeReason.Built || cs.Reason == ConsumeReason.ProcessInput):
                            { var lc2 = L(cs.Npc); if (lc2 != null) lc2.UsedMade += cs.Count; }
                            Inc(res.Used, cs.Ware.ToString(), cs.Count); Inc(res.UsedHow, cs.Ware + " " + cs.Reason, cs.Count); dayUsed += cs.Count; break;
                        case FixtureInstalled fi when madeSet.Contains(fi.Ware): Inc(res.Used, fi.Ware.ToString()); Inc(res.UsedHow, fi.Ware + " installed"); dayUsed++; break;
                        case OccupancyChanged oc2 when oc2.Entered && oc2.Fixture != 0 && Resolver.LocateLot(s, oc2.Fixture, out _, out var fw):
                            Inc(res.UsedHow, fw + " occupied"); break;
                    }
                }
                foreach (int nbId in newborn) { if (idset.Add(nbId)) { ids.Add(nbId); born.Add(nbId); per[nbId] = new PersonStats(); adult[nbId] = false; } }
                newborn.Clear();
                if ((t + 1) % needWin == 0 && winSamples > 0)
                {
                    var wd = new Dictionary<string, double> { ["day"] = (t + 1) / s.Setup.TicksPerDay };
                    for (int c = 0; c < NeedChannels.Count; c++) { wd[((NeedChannel)c).ToString()] = Math.Round(winSum[c] / winSamples, 1); winSum[c] = 0; }
                    res.NeedByWindow.Add(wd); winSamples = 0;
                }
                if (t % 100 == 99)
                {
                    foreach (int id in ids)
                    {
                        var n = s.Population.Find(id);
                        if (n == null || !n.Alive) continue;
                        samples++; res.Samples++;
                        { var gm = heur?.MindOf(id); if (gm != null && gm.Goal == HGoal.Make) Inc(res.MakeIntent, ((Ware)gm.GoalArg).ToString()); var eq = s.Unification.PersonOf(id); if (eq != null && eq.Equipped != 0) { var wl = n.Carry.FirstOrDefault(l => !l.Empty && l.Id == eq.Equipped); if (!wl.Empty) Inc(res.MakeIntent, "wearing " + wl.Ware); } } // E1: what persons intend to make, and wear (samples)
                        for (int c = 0; c < NeedChannels.Count; c++)
                        {
                            int v = Reading(s, n, id, (NeedChannel)c);
                            needSum[c] += v; if (v > res.PeakNeed[c]) res.PeakNeed[c] = v;
                            winSum[c] += v; if (!lastLvl.TryGetValue(id, out var lv0)) lastLvl[id] = lv0 = new int[NeedChannels.Count]; lv0[c] = v;
                        }
                        winSamples++;
                        if (s.Unification.PersonOf(id)?.Occupying != 0) res.OccupancySamples++;
                    }
                }
                foreach (int id in ids)
                {
                    var n = s.Population.Find(id);
                    if (n == null) continue;
                    if (n.Alive) last[id] = (Unified.NeedActive(s, NeedChannel.Thirst) ? Needs.Pressure(s, id, NeedChannel.Thirst) : 0, n.Nutrition);
                    else if (!cause.ContainsKey(id))
                    {
                        var u1 = s.Tuning.Unification.UN1;
                        string c = n.DeathCause.ToString().ToLowerInvariant();
                        if (last.TryGetValue(id, out var l))
                        {
                            bool th = l.thirst >= u1.ThirstDamageAt, st = l.nutrition < s.Tuning.Population.NutritionLowFrom * 1000;
                            c = th && st ? "thirst+starvation" : th ? "thirst" : st ? "starvation" : c;
                        }
                        cause[id] = c; per[id].DiedDay = (int)(s.Tick / tpd);
                        diedAs[id] = n.Stage != LifeStage.Child ? "adult" : UnifiedLife.Helpless(s, n) ? "infant" : "child"; // D18 (observer only)
                        { var dm = heur?.MindOf(id); deathNote[id] = (dm == null ? "" : dm.Goal + (dm.StackGoal != HGoal.None && dm.StackGoal != dm.Goal ? "/" + dm.StackGoal : "")) + " drank " + (lastDrink.TryGetValue(id, out long ldk) ? ((s.Tick - ldk) * 10 / tpd).ToString() : "never") + " tenths of a day before"; }
                        if (born.Contains(id))
                        {
                            Inc(res.DeathsBorn, c);
                            long ageTicks = s.Tick - bornTick[id];
                            if (ageTicks < s.Setup.Calendar.TicksForAgeMilli(infantMilli)) res.InfantDeaths++;
                            else if (n.Stage == LifeStage.Child) res.ChildDeaths++;
                            if (c == "thirst" || c == "thirst+starvation") ThirstOfBorn(s, res, n, ageTicks, infantMilli, lastFed, lastDrink, tpd);
                        }
                    }
                }
                if (t % tpd == tpd - 1)
                {
                    food.DayEnd((int)((t + 1) / tpd));
                    // S1: daily stall diagnostics (runner side; truth reads only for measurement)
                    int stores = 0; long stored = 0, cap = 0; var storedBy = new SortedDictionary<string, long>(StringComparer.Ordinal); int fullStores = 0;
                    foreach (var b in s.Unification.Buildings)
                    {
                        if (b.Storage == 0 || !Buildings.Operational(s, b)) continue;
                        int c = Buildings.Capacity(s, b); if (c <= 0) continue;
                        int st = Buildings.Stored(s, b);
                        stores++; stored += st; cap += c; if (st >= c) fullStores++;
                        string k = CatId.Code(b.Cat); storedBy[k] = (storedBy.TryGetValue(k, out long sv) ? sv : 0) + st;
                    }
                    var goals = new long[24];
                    if (heur != null) foreach (int id in ids) { var mind = heur.MindOf(id); if (mind == null) continue; for (int g = 0; g < goals.Length && g < mind.GoalDecisions.Length; g++) goals[g] += mind.GoalDecisions[g]; }
                    var gd = new SortedDictionary<string, long>(StringComparer.Ordinal);
                    for (int g = 1; g < goals.Length; g++) { long dlt = goals[g] - goalPrev[g]; if (dlt > 0) gd[((HGoal)g).ToString()] = dlt; goalPrev[g] = goals[g]; }
                    res.Daily.Add(new Dictionary<string, object>
                    {
                        ["day"] = (int)(t / tpd), ["alive"] = ids.Count(i => s.Population.Find(i)?.Alive == true), ["collected"] = dayCollected, ["deposited"] = dayDeposited,
                        ["placed"] = dayPlaced, ["completed"] = dayCompleted, ["stores"] = stores, ["full_stores"] = fullStores, ["stored"] = stored, ["capacity"] = cap,
                        ["know_raw"] = KnowRaw(s, heur, ids), ["memory_mean"] = heur == null ? 0 : Math.Round(ids.Select(i => heur.MindOf(i)).Where(mm => mm != null).DefaultIfEmpty().Average(mm => mm == null ? 0 : mm.Memory.Count), 1),
                        ["made"] = dayMade, ["used"] = dayUsed, ["births"] = res.Births - birthsPrev, ["conceptions"] = res.Conceptions - concPrev, ["adults_alive"] = ids.Count(i => { var an = s.Population.Find(i); return an != null && an.Alive && an.Stage != LifeStage.Child; }), ["women_fertile_unpregnant"] = FertileWomen(s, ids), ["conception_blockers"] = Blockers(s, ids, founderDays), ["know_designs_mean"] = KnowDesigns(s, ids), ["settlement_nodes"] = SettlementNodes(s), ["stored_by_design"] = storedBy, ["raw_stock"] = s.Unification.RawNodes.Sum(r => (long)r.Stock), ["refused"] = new SortedDictionary<string, long>(dayRefused, StringComparer.Ordinal), ["goals"] = gd,
                    });
                    dayCollected = dayDeposited = dayPlaced = dayCompleted = 0; dayMade = dayUsed = 0; dayRefused.Clear(); birthsPrev = res.Births; concPrev = res.Conceptions;
                }
                if (t % tpd == nightAt)
                {
                    int day6 = (int)(t / tpd); settleObs.Night(s, day6); lastNight = day6; evid.Night(day6, s.Tick, ids); if (scen != null) scenNight = scen.Occupancy(s); // D19 WP2 (observer only)
                    kin.Night(founders, fid => adult[fid], OtherParentOfLast, heur, ids); // D18 (observer only)
                    foreach (int id in ids)
                    {
                        var n7 = s.Population.Find(id); var l7 = L(id); if (n7 == null || !n7.Alive || l7 == null) continue;
                        int occ = s.Unification.PersonOf(id)?.Occupying ?? 0;
                        if (occ != 0 && settleObs.BuildingSettlement.TryGetValue(occ, out int st7))
                        {
                            l7.NightsIn[st7] = (l7.NightsIn.TryGetValue(st7, out int nq) ? nq : 0) + 1; l7.LastSettle = st7; l7.LastSettleDay = day6; if (l7.FirstSettle < 0) l7.FirstSettle = st7;
                        }
                        else l7.NightsOut++;
                    }
                    if (day6 % 10 == 9)
                    {
                        int alive6 = 0, roofed = 0; long places = 0;
                        foreach (int id in ids) { var n6 = s.Population.Find(id); if (n6 == null || !n6.Alive) continue; alive6++; if (s.Unification.PersonOf(id)?.Occupying != 0) roofed++; }
                        foreach (var b6 in s.Unification.Buildings) if (Buildings.Operational(s, b6)) { var lv6 = Buildings.LevelOf(s, b6); if (lv6 != null) places += lv6.SleepSpots; }
                        res.SettlementsByDay[day6 + 1] = settleObs.All.Count(x => x.Kind == 1 && x.MergedInto < 0 && x.LastOccupants >= 3);
                        res.PlacesPerPersonByDay[day6 + 1] = alive6 > 0 ? Math.Round((double)places / alive6, 2) : 0;
                        res.RoofedShareByDay[day6 + 1] = alive6 > 0 ? Math.Round((double)roofed / alive6, 3) : 0;
                    }
                }
                if (t % (10L * tpd) == 10L * tpd - 1) res.AliveByDay[(int)((t + 1) / tpd)] = ids.Count(i => s.Population.Find(i)?.Alive == true);
                if (t == saveTick)
                {
                    saved = SimBuilder.FromSave(SaveFile.FromJson(SaveFile.From(sim).ToJson())).Sim; // S7: the save (minds included), loaded as a second sim
                    if (saved.State.Unification?.BrainRuntime?.Policy is HeuristicPolicy hpl) ApplyBrain(spec, hpl); // D19 WP3: the brain's runner options are configuration, not state
                    ApplyRunConfig(spec, saved.State); // D28 W3-5: configuration too
                }
                if (saved != null && t > saveTick && ((t + 1) % (30L * tpd) == 0 || t == end - 1)) savedAt.Add((s.Tick, sim.StateHash()));
                if (t == 60L * tpd - 1 && heur != null) res.CommunitiesDay60 = Communities(s, heur, ids);
                if (t == 100L * tpd - 1) res.DesignsDay100 = KnowDesigns(s, ids);
                if (t == 10L * tpd - 1) res.AliveDay10 = ids.Count(i => s.Population.Find(i)?.Alive == true);
                spec.AfterTick?.Invoke(sim, t);
            }
            if (spec.Days < 10) res.AliveDay10 = -1;
            res.AliveEnd = ids.Count(i => s.Population.Find(i)?.Alive == true);
            // E1b: where every ware lies at the end (ground, bins, carried): leftovers of made goods
            foreach (var g0 in s.Population.Lots) if (!g0.Lot.Empty) Inc(res.EndStock, g0.Lot.Ware + " ground", g0.Lot.Count);
            var binRole = new Dictionary<int, string>();
            foreach (var bb in s.Unification.Buildings) { string c0 = CatId.Code(bb.Cat); if (bb.WorkOut != 0) binRole[bb.WorkOut] = c0 + " out"; if (bb.WorkIn != 0) binRole[bb.WorkIn] = c0 + " in"; if (bb.Storage != 0) binRole[bb.Storage] = c0 + " store"; }
            foreach (var b0 in s.Population.Bins) foreach (var l0 in b0.Lots) if (!l0.Empty) Inc(res.EndStock, l0.Ware + " bin " + (binRole.TryGetValue(b0.Id, out var br) ? br : "other"), l0.Count);
            foreach (var n0 in s.Population.Npcs) if (n0.Alive && n0.Carry != null) foreach (var l0 in n0.Carry) if (!l0.Empty) Inc(res.EndStock, l0.Ware + " carried", l0.Count);
            res.AdultsAliveEnd = ids.Count(i => adult[i] && s.Population.Find(i)?.Alive == true);
            res.BornAliveEnd = born.Count(i => s.Population.Find(i)?.Alive == true);
            res.BornAdultsEnd = born.Count(i => { var bn = s.Population.Find(i); return bn != null && bn.Alive && bn.Stage != LifeStage.Child; });
            res.FoundersAliveEnd = res.AliveEnd - res.BornAliveEnd;
            res.S3Met = res.AliveEnd > 0 && res.BornAdultsEnd > 0;
            // ---- S4 ----
            if (heur != null)
            {
                res.CommunitiesEnd = Communities(s, heur, ids);
                var c4 = new (string, long)[] { ("tells_teach", heur.TellsTeach), ("tells_place", heur.TellsPlace), ("heard_places", heur.HeardPlaces), ("told_confirmed", heur.ToldConfirmed), ("told_wrong", heur.ToldWrong),
                    ("told_place_used", heur.ToldUsed), ("visits_chosen", heur.VisitsChosen), ("offers_made", heur.OffersMade), ("offers_accepted", heur.OffersAccepted), ("offers_promised", heur.OffersPromised),
                    ("offers_refused", heur.OffersRefused), ("refused_for_broken_promise", heur.RefusedForBroken), ("exchanges_completed", heur.ExchangesDone), ("promises_kept", heur.PromisesKept),
                    ("promises_broken", heur.PromisesBroken), ("promises_dropped_by_promiser", heur.PromisesDropped), ("accusations", heur.Accusations), ("food_asked", heur.FoodAsked), ("hand_overs_taken", heur.HandOversTaken) };
                foreach (var (k, v) in c4) res.Social[k] = v;
                for (int ai = 0; ai < HeuristicPolicy.TradeAuditNames.Length; ai++) res.Social["audit_" + HeuristicPolicy.TradeAuditNames[ai]] = heur.TradeAudit[ai]; // D18.3 audit (counters only)
                var c5 = new (string, long)[] { ("threats", heur.Threats), ("threats_heard", heur.ThreatsHeard), ("yields", heur.Yields), ("refusals", heur.Refusals5), ("back_offs", heur.BackOffs),
                    ("escalations", heur.Escalations), ("yield_takes", heur.YieldTakes), ("defends_chosen", heur.DefendsChosen), ("kin_defends_chosen", heur.KinDefendsChosen),
                    ("retaliations_chosen", heur.RetaliationsChosen), ("retreat_episodes", heur.RetreatEpisodes), ("retreat_steps", heur.RetreatsChosen), ("strikes_submitted", heur.StrikesTried), ("takes_submitted", heur.TakesTried), ("takes_declined_by_cost", heur.TakesDeclinedByCost) };
                foreach (var (k, v) in c5) res.Conflict[k] = v;
                // E1b diagnostics: disputes started / escalated by ware, and started by the disputer's reason (its stack goal)
                for (int wi5 = 0; wi5 < heur.DisputeStartsByWare.Length; wi5++)
                {
                    if (heur.DisputeStartsByWare[wi5] > 0) res.Conflict["dispute_start_ware " + (Ware)wi5] = heur.DisputeStartsByWare[wi5];
                    if (heur.EscalationsByWare[wi5] > 0) res.Conflict["escalation_ware " + (Ware)wi5] = heur.EscalationsByWare[wi5];
                }
                for (int gi5 = 0; gi5 < heur.DisputeStartsByGoal.Length; gi5++)
                {
                    if (heur.DisputeStartsByGoal[gi5] <= 0) continue;
                    var g5 = (HGoal)(gi5 / 16);
                    res.Conflict["dispute_start_goal " + (gi5 == 0 ? "food while hungry" : g5 + (g5 == HGoal.Relieve ? " " + (NeedChannel)(gi5 % 16) : ""))] = heur.DisputeStartsByGoal[gi5];
                }
            }
            // specialisation: per person and 40-day window with at least 10 work acts, the share of its top activity
            int wins = (int)((end + winTicks - 1) / winTicks);
            for (int wi = 0; wi < wins; wi++)
            {
                var shares = new List<double>(); var tops = new SortedDictionary<string, int>(StringComparer.Ordinal);
                var pshares = new List<double>(); var ptops = new SortedDictionary<string, int>(StringComparer.Ordinal);
                foreach (var kv in act.Where(k => k.Key.win == wi).OrderBy(k => k.Key.person))
                {
                    int tot = kv.Value.Values.Sum();
                    if (tot >= 10)
                    {
                        var top = kv.Value.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.Ordinal).First();
                        shares.Add((double)top.Value / tot); tops[top.Key] = (tops.TryGetValue(top.Key, out int tq) ? tq : 0) + 1;
                    }
                    // productive work only (collection of each ware, recipe work, labour; foraging for one's own food left out)
                    var prod = kv.Value.Where(x => x.Key != "forage").ToList();
                    int pt = prod.Sum(x => x.Value);
                    if (pt >= 10)
                    {
                        var top = prod.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.Ordinal).First();
                        pshares.Add((double)top.Value / pt); ptops[top.Key] = (ptops.TryGetValue(top.Key, out int pq) ? pq : 0) + 1;
                    }
                }
                res.Specialisation.Add(new Dictionary<string, object> { ["window_days"] = (wi * 40) + "-" + (wi * 40 + 40), ["persons"] = shares.Count, ["mean_top_share"] = shares.Count > 0 ? Math.Round(shares.Average(), 3) : 0, ["persons_top_share_over_0_6"] = shares.Count(x => x > 0.6), ["top_activity_counts"] = tops,
                    ["productive_persons"] = pshares.Count, ["productive_mean_top_share"] = pshares.Count > 0 ? Math.Round(pshares.Average(), 3) : 0, ["productive_top_share_over_0_6"] = pshares.Count(x => x > 0.6), ["productive_top_activity_counts"] = ptops });
            }
            { var pm = new List<int>(); foreach (int id in ids) { var n = s.Population.Find(id); var u = s.Unification.PersonOf(id); if (n == null || !n.Alive || u?.PracticeLevel == null) continue; pm.Add(u.PracticeLevel.Max()); } res.PracticeMaxMean = pm.Count > 0 ? Math.Round(pm.Average(), 1) : 0; }
            long told = (res.Social.TryGetValue("told_place_used", out long tu) ? tu : 0) + (res.Social.TryGetValue("told_design_placed", out long tdp) ? tdp : 0);
            long exch = res.Social.TryGetValue("exchanges_observed", out long eo) ? eo : 0;
            bool g1 = res.S3Met, g2 = exch > 0, g3 = told > 0, g4 = res.DesignsDay100 >= spec.DesignsBar;
            res.S4Met = g1 && g2 && g3 && g4;
            // ---- S5 gate ----
            long C(string k) => res.Conflict.TryGetValue(k, out long cv5) ? cv5 : 0;
            long woundDeaths = cause.Values.Count(c => c == "wound"), allDeaths = cause.Count;
            long disputesWithout = C("yield_takes") + C("back_offs");
            long retaliations = C("landed_retaliation_blow") + C("landed_retaliation_theft") + C("landed_retaliation_kin_blow");
            long late = res.StrikesByWindow.Where(kv => kv.Key >= spec.LateStrikeDay).Sum(kv => (long)kv.Value);
            double woundShare = allDeaths > 0 ? (double)woundDeaths / allDeaths : 0;
            bool h1 = res.S3Met, h2 = disputesWithout > 0, h3 = retaliations > 0, h4 = C("landed_kin_defence") > 0, h5 = late > 0, h6 = woundShare < spec.WoundShareBar;
            res.S5Met = h1 && h2 && h3 && h4 && h5 && h6;
            res.S5 = new Dictionary<string, object> { ["seed"] = res.Seed, ["s3_alive_born_adults"] = h1, ["disputes_resolved_without_strike"] = disputesWithout, ["retaliations_landed"] = retaliations,
                ["kin_defences_landed"] = C("landed_kin_defence"), ["collective_defence_events"] = C("collective_defence_events"), ["strikes_after_day_" + spec.LateStrikeDay] = late, ["strikes_landed"] = C("strikes_landed"),
                ["wound_deaths"] = woundDeaths, ["deaths"] = allDeaths, ["wound_share"] = Math.Round(woundShare, 3), ["alive_day60"] = res.AliveByDay.TryGetValue(60, out int a60) ? a60 : -1, ["alive_day120"] = res.AliveByDay.TryGetValue(120, out int a120) ? a120 : -1, ["met"] = res.S5Met };
            // ---- S6 gate: a new settlement founded and still occupied (3+ asleep) on the last night; S3, S4 and S5 kept ----
            res.Settlements = settleObs.Report(lastNight); res.NewSettlements = settleObs.FoundedCount; res.NewSettlementsAlive = settleObs.Surviving(lastNight);
            res.S6Met = res.NewSettlementsAlive > 0 && res.S3Met && res.S4Met && res.S5Met;
            res.S6 = new Dictionary<string, object> { ["seed"] = res.Seed, ["new_settlements_founded"] = res.NewSettlements, ["new_settlements_occupied_last_night"] = res.NewSettlementsAlive,
                ["s3"] = res.S3Met, ["s4"] = res.S4Met, ["s5"] = res.S5Met, ["alive_day60"] = a60, ["alive_day120"] = a120, ["kept_85"] = a60 > 0 && a120 * 100 >= a60 * 85,
                ["thirst_deaths"] = cause.Values.Count(c => c == "thirst" || c == "thirst+starvation"), ["places_per_person_end"] = res.PlacesPerPersonByDay.Count > 0 ? res.PlacesPerPersonByDay.Last().Value : 0, ["met"] = res.S6Met };
            res.S4 = new Dictionary<string, object> { ["seed"] = res.Seed, ["s3_alive_born_adults"] = g1, ["exchanges_observed"] = exch, ["told_knowledge_used"] = told, ["designs_day100"] = res.DesignsDay100, ["designs_bar"] = spec.DesignsBar, ["met"] = res.S4Met };
            foreach (var c in cause.Values) Inc(res.Deaths, c);
            for (int c = 0; c < NeedChannels.Count; c++) res.MeanNeed[c] = samples > 0 ? Math.Round(needSum[c] / samples, 1) : 0;
            res.Decisions = rt.Decisions - decisions0;
            if (mixed != null) { res.DecisionsHeuristic = mixed.DecisionsBy[0]; res.DecisionsOther = mixed.DecisionsBy[1]; }
            if (heur != null)
            {
                foreach (var kv in heur.Findings) res.Findings[kv.Key] = kv.Value;
                for (int k = 0; k < heur.UsesByEffect.Length; k++) if (heur.UsesByEffect[k] > 0) res.Interactions["submitted:" + (EffectKind)k] = heur.UsesByEffect[k];
                res.Stack["make_candidates"] = heur.MakeCandidates; res.Stack["upgrade_candidates"] = heur.UpgradeCandidates; res.Stack["stack_steps"] = heur.StackSteps;
                { var us = sim.State.Unification; res.Family["encounters"] = us.Encounters; res.Family["encounter_conceptions"] = us.EncounterConceptions; res.Family["nurse_events"] = us.NurseEvents; res.Family["nurse_thirst_given"] = us.NurseGiven; res.Family["nurse_thirst_charged"] = us.NurseChargedThirst; res.Family["nurse_hunger_charged"] = us.NurseChargedHunger; } // D19.4 / D19.5
                res.Family["care_feeds_planned"] = heur.CareFeeds; res.Family["company_steps"] = heur.CompanyChosen;
                res.Family["housing_build_candidates"] = heur.HousingBuildCands; res.Family["nights_slept_outside"] = heur.SleptOutside; res.Family["roof_full_refusals"] = heur.RoofFull; // S5 Part A
                res.Family["found_chosen"] = heur.FoundChosen; res.Family["found_walk_steps"] = heur.FoundSteps; res.Family["found_place_steps"] = heur.FoundBuilt; res.Family["found_settled"] = heur.FoundSettled; res.Family["found_abandoned"] = heur.FoundAbandoned; // S6
                if (sim.State.Tuning.Unification.D20.HqMode != 0) { var uh = sim.State.Unification; res.Family["found_hq_chosen"] = heur.FoundHqChosen; res.Family["found_hq_joined"] = heur.FoundHqJoined; res.Family["found_hq_placed"] = uh.HqSitesPlaced; res.Family["found_hq_completed"] = uh.HqsCompleted; res.Family["hq_sites_expired"] = uh.HqSitesExpired; res.Family["hqs_completed_end"] = sim.State.Territory.Hqs.Count(h => !h.Site); res.Family["hq_sites_end"] = sim.State.Territory.Hqs.Count(h => h.Site);
                    // buildings standing in the areas of HQs built during the run (halls with a founder), the hall itself excepted
                    var gq = sim.State.Territory.Grid; var stq = sim.State; // D25.7: per-HQ radius (city 10)
                    var newHalls = uh.Buildings.Where(b => b.Hq != 0 && b.Founder != 0).ToList();
                    res.Family["buildings_in_new_hq_areas"] = uh.Buildings.Count(b => b.Hq == 0 && newHalls.Any(h => gq.InCircle(h.Node, b.Node, HqRules.RadiusOf(stq, stq.Territory.HqOf(h.Hq)))));
                    res.Family["sites_in_new_hq_areas"] = uh.Sites.Count(x => x.Hq == 0 && newHalls.Any(h => gq.InCircle(h.Node, x.Node, HqRules.RadiusOf(stq, stq.Territory.HqOf(h.Hq)))));
                    res.Family["cities_end"] = sim.State.Territory.Hqs.Count(h => !h.Site && h.Citadel); // D25.7
                    found25?.Into(sim.State, res.Family); // D25 WP2.2
                tb24?.Into(res.Family);
                    res.Family["road_sites_expired"] = uh.RoadSitesExpired; res.Family["city_sites_expired"] = uh.CitySitesExpired; /* D26.1 */ for (int pb = 0; pb < 5; pb++) res.Family["sites_expired_progress_" + (pb * 20) + "pct"] = uh.ExpiredByProgress[pb]; // D25 WP1: expired HQ and road sites by progress (counter for the expiry decision)
                    // the HQ materials' sources: factions with a completed log / stone collection shelter of their own (affiliation) by the end
                    res.Family["factions_with_log_shelter"] = uh.Buildings.Where(b => b.Cat == CatId.Building(5) && b.Faction >= 0).Select(b => b.Faction).Distinct().Count();
                    res.Family["factions_with_stone_shelter"] = uh.Buildings.Where(b => b.Cat == CatId.Building(6) && b.Faction >= 0).Select(b => b.Faction).Distinct().Count();
                    for (int fq = 0; fq < sim.State.FactionCount; fq++) res.Family["hqs_faction_" + fq] = sim.State.Territory.Hqs.Count(h => !h.Site && (int)h.Faction == fq); } // D20
                res.Stack["frames_pushed"] = heur.FramesPushed; res.Stack["frames_done"] = heur.FramesDone; res.Stack["frames_failed"] = heur.FramesFailed; res.Stack["benches_left_full"] = heur.BenchesLeftFull; res.Stack["leftovers_cleared"] = heur.LeftoversCleared;
                // D19 WP3: its counters and the Use:Full refusals by effect and design
                res.Stack["wp3_stock_skips"] = heur.StockSkips; res.Stack["wp3_room_skips"] = heur.RoomSkips; res.Stack["wp3_joint_taken"] = heur.JointTaken; res.Stack["wp3_out_bins_cleared"] = heur.OutBinsCleared; res.Stack["wp3_site_memo_hits"] = heur.SiteMemoHits; res.Stack["wp3_preserve_chosen"] = heur.PreserveChosen;
                foreach (var kv in heur.RefusedFull) res.Stack[kv.Key] = kv.Value;
            }
            foreach (int id in ids)
            {
                var p = per[id]; var mind = heur?.MindOf(id);
                var d = new Dictionary<string, object>
                {
                    ["id"] = id, ["adult"] = adult[id], ["alive"] = s.Population.Find(id)?.Alive == true, ["died_day"] = p.DiedDay,
                    ["collected"] = p.Collected, ["deposited"] = p.Deposited, ["raw_types"] = p.Wares.Count, ["labour"] = p.Labour, ["placed"] = p.Placed,
                    ["occupied"] = p.Occupied, ["uses"] = p.Uses, ["refused"] = p.Refused, ["takes"] = p.Takes, ["takes_refused"] = p.TakesRefused,
                };
                if (mind != null)
                {
                    d["goals"] = string.Join(",", Enumerable.Range(1, 22).Select(g => ((HGoal)g) + "=" + mind.GoalDecisions[g]));
                    d["curiosity"] = mind.P.Curiosity; d["patience"] = mind.P.Patience; d["risk_aversion"] = mind.P.RiskAversion;
                }
                res.People.Add(d);
            }
            res.Hash = sim.StateHash();
            // ---- S7: P7 scorecard, lives, save/load continuation ----
            res.ScoreLine = Scorecard(s, lives, r => r.Line, settleObs.BuildingSettlement, lastNight);
            res.ScoreTribe = Scorecard(s, lives, r => r.Tribe, settleObs.BuildingSettlement, lastNight);
            acq.Finish(); res.Acquisition = acq.Report();
            res.Evidence = evid.Report(s.Tick, id => L(id)?.Mother ?? 0, id => L(id)?.Line ?? id);
            if (scen != null) { res.Scenario = scen.ToJson(s); res.Scenario["last_night"] = lastNight; res.Scenario["occupancy_last_night"] = scenNight; res.Scenario["settlements_occupied_last_night"] = scenNight == null ? 0 : scenNight.Count(r => (int)r["asleep"] >= 3); } // D19 WP2
            res.Food = new Dictionary<string, object> { ["counts"] = food.C, ["daily"] = food.Daily, ["geography_r6"] = geo6, ["geography_r10"] = geo10 };
            // ---- D18: per founder, its treatment by the experiment options and its observed outcome (descendants through either parent) ----
            foreach (int f in founders)
            {
                var lf = L(f); if (lf == null) continue;
                var seen = new HashSet<int>(); var stack = new Stack<int>(lf.Children);
                while (stack.Count > 0) { int c = stack.Pop(); if (!seen.Add(c)) continue; var lc = L(c); if (lc != null) foreach (int g in lc.Children) stack.Push(g); }
                var mf = heur?.MindOf(f);
                var frow = new Dictionary<string, object> { ["id"] = f, ["adult"] = adult[f], ["gear"] = spec.GearOf(f), ["knows_recipes"] = adult[f] && spec.Designs && spec.KnowRecipes(f), ["knows_designs"] = adult[f] && spec.Designs && spec.KnowDesigns(f),
                    ["archetype"] = spec.Personality.Archetypes == 1 && mf != null ? Archetype(mf.P) : "", ["alive_end"] = s.Population.Find(f)?.Alive == true, ["children"] = lf.Children.Count, ["descendants"] = seen.Count,
                    ["female"] = s.Population.Find(f)?.Life?.Sex == 0, ["conception_days"] = founderDays.TryGetValue(f, out var fdays) ? fdays : new SortedDictionary<string, int>(), // D18: per founder woman, each fertile day's first unmet conception condition
                    ["goods_made"] = lf.Made.Values.Sum(), ["made_goods_used"] = lf.UsedMade, ["exchanges"] = lf.Exchanges,
                    ["acquired"] = acq.ByTaker.TryGetValue(f, out var ab) ? ab : new SortedDictionary<string, int>(),
                    ["mate_nights"] = kin.MateNights.TryGetValue(f, out var kmn) ? kmn : new SortedDictionary<string, int>(), ["fed_own_children"] = kin.FedOwn.TryGetValue(f, out var kfo) ? kfo : new SortedDictionary<string, int>(),
                    ["children_outcome"] = ChildOutcomes(lf.Children, ChildOutcome), ["died_day"] = per[f].DiedDay, ["cause"] = cause.TryGetValue(f, out var fcz) ? fcz : "", ["death_note"] = deathNote.TryGetValue(f, out var fdn) ? fdn : "" };
                FounderReport.AddD27(frow, s.Population.Find(f), per[f].TakesPersons, per[f].Teaches, per[f].Labour, lf.StrikesGiven, lf.StrikesTaken, lf.GivenTo, lf.GotFrom, acq.ByTaker.TryGetValue(f, out var abk) ? abk : null, mf);
                res.Founders.Add(frow);
            }
            res.Ledger = FounderReport.LedgerOf(s, allowWasted, allowWastedUnits, cropRotted, cropRottedUnits);
            if (tb24 != null) res.TimeBudget = FounderReport.TimeBudgetOf(tb24, founders, res.Founders);
            if (p3o != null) res.Phase3 = p3o.Summary(heur);
            SampleTerritory((int)(s.Tick / tpd));
            for (int fq = 0; fq < s.FactionCount; fq++) res.Family["roads_faction_" + fq] = s.Territory.Roads.Count(rd => (int)rd.Faction == fq);
            // D18 prosperity to children, pooled over every child born in the run: by whether a parent made goods (lifetime, at the end)
            {
                var kd = new SortedDictionary<string, long>(StringComparer.Ordinal);
                void KInc(string k, long v = 1) => kd[k] = (kd.TryGetValue(k, out long q) ? q : 0) + v;
                foreach (int c in born)
                {
                    var lc = L(c); if (lc == null) continue;
                    bool prod = (L(lc.Mother)?.Made.Count ?? 0) > 0 || (L(lc.Father)?.Made.Count ?? 0) > 0;
                    string g = prod ? "producer_parent" : "non_producer_parents";
                    KInc(g + " children"); KInc(g + " outcome " + ChildOutcome(c));
                    if (kin.ChildEats.TryGetValue(c, out var ce)) foreach (var kv in ce) KInc(g + " meals " + kv.Key, kv.Value);
                }
                foreach (var kv in kin.FedOwn) { bool prod = (L(kv.Key)?.Made.Count ?? 0) > 0; foreach (var x in kv.Value) KInc((prod ? "producer" : "non_producer") + " fed_own_children " + x.Key, x.Value); }
                res.Kin = new Dictionary<string, object> { ["counts"] = kd };
            }
            string ChildOutcome(int c)
            {
                var cn = s.Population.Find(c);
                if (diedAs.TryGetValue(c, out var da)) return "died_" + da + ":" + (cause.TryGetValue(c, out var cz0) ? cz0 : "");
                if (cn == null) return "missing";
                return cn.Stage != LifeStage.Child ? "adult" : UnifiedLife.Helpless(s, cn) ? "alive_infant" : "alive_child";
            }
            if (spec.Lives)
            {
                res.Lives = new List<Dictionary<string, object>>();
                foreach (var r in lives.Values.OrderBy(x => x.Id))
                    res.Lives.Add(new Dictionary<string, object> { ["id"] = r.Id, ["tribe"] = r.Tribe, ["mother"] = r.Mother, ["father"] = r.Father, ["line"] = r.Line, ["generation"] = r.Generation, ["born_day"] = r.BornDay,
                        ["female"] = s.Population.Find(r.Id) is Npc rn && God.Sim.Population.Households.Reproduction.CanCarry(rn), ["died_day"] = per.TryGetValue(r.Id, out var pr7) ? pr7.DiedDay : -1, ["cause"] = cause.TryGetValue(r.Id, out var cz) ? cz : "",
                        ["children"] = r.Children, ["made"] = r.Made, ["used_made"] = r.UsedMade, ["buildings"] = r.BuildingsBy, ["handed_to_others"] = r.GivenTo, ["received"] = r.GotFrom, ["exchanges"] = r.Exchanges, ["traded_with"] = r.TradedWith,
                        ["strikes_given"] = r.StrikesGiven, ["struck"] = r.StruckWho, ["strikes_taken"] = r.StrikesTaken, ["struck_by"] = r.StruckBy, ["nights_in_settlement"] = r.NightsIn, ["nights_out"] = r.NightsOut, ["first_settlement"] = r.FirstSettle, ["last_settlement"] = r.LastSettle,
                        ["collected"] = per.TryGetValue(r.Id, out var pq7) ? pq7.Collected : 0, ["labour"] = pq7 != null ? pq7.Labour : 0 });
            }
            if (saved != null)
            {
                var drop = new List<SimEvent>(); var rows = new List<Dictionary<string, object>>(); bool same = true;
                foreach (var (tk, h) in savedAt)
                {
                    while (saved.State.Tick < tk) { saved.Step(1); drop.Clear(); saved.DrainInto(drop); }
                    ulong hb = saved.StateHash(); same &= hb == h;
                    rows.Add(new Dictionary<string, object> { ["day"] = tk / tpd, ["uninterrupted"] = h.ToString("x16"), ["loaded"] = hb.ToString("x16"), ["equal"] = hb == h });
                }
                res.SaveLoad = new Dictionary<string, object> { ["saved_end_of_day"] = spec.SaveDay, ["checkpoints"] = rows, ["all_equal"] = same && rows.Count > 0 };
            }
            res.Seconds = Math.Round(sw.Elapsed.TotalSeconds, 1);
            return res;
        }

        /// <summary>S1 diagnostics: per raw ware, the living persons who remember at least one node of it, and the world's node count ("known/nodes").</summary>
        private static SortedDictionary<string, string> KnowRaw(GodState s, HeuristicPolicy heur, List<int> ids)
        {
            var d = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var grp in s.Unification.RawNodes.GroupBy(r => (Ware)r.Ware))
            {
                int cls = CatalogueMeans.ClassOfWare(grp.Key), k = 0;
                if (heur != null)
                    foreach (int id in ids)
                    {
                        var mm = heur.MindOf(id); var n = s.Population.Find(id);
                        if (mm == null || n == null || !n.Alive) continue;
                        if (mm.Memory.Any(x => x.Kind == God.Sim.Unified.TargetKind.RawNode && x.Class == cls)) k++;
                    }
                d[grp.Key.ToString()] = k + "/" + grp.Count();
            }
            return d;
        }

        /// <summary>S2 diagnostics (truth, runner side): nodes where a carpenter (an InSettlement design) could be placed now.</summary>
        private static int SettlementNodes(GodState s)
        {
            int n = 0; var g = s.Territory.Grid;
            for (int i = 0; i < g.Count; i++) if (Sites.SiteStatus(s, 2055, i) == MotorStatus.Accepted) n++;
            return n;
        }

        /// <summary>S4 observer metric (H14; never a rule): persons alive, linked when both are familiar with each other (each at least
        /// <paramref name="fam"/> in its own mind) or slept last in the same building; groups are the connected parts of that graph.</summary>
        public static Dictionary<string, object> Communities(GodState s, HeuristicPolicy heur, List<int> ids, int fam = 150)
        {
            var alive = ids.Where(i => s.Population.Find(i)?.Alive == true && heur.MindOf(i) != null).OrderBy(i => i).ToList();
            var ix = new Dictionary<int, int>(); for (int i = 0; i < alive.Count; i++) ix[alive[i]] = i;
            var parent = Enumerable.Range(0, alive.Count).ToArray();
            int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
            void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[Math.Max(a, b)] = Math.Min(a, b); }
            int links = 0;
            foreach (int a in alive)
            {
                var ma = heur.MindOf(a);
                foreach (var kv in ma.Familiar.OrderBy(k => k.Key))
                {
                    if (kv.Key <= a || kv.Value < fam || !ix.ContainsKey(kv.Key)) continue;
                    var mb = heur.MindOf(kv.Key);
                    if (mb != null && mb.Familiar.TryGetValue(a, out int back) && back >= fam) { Union(ix[a], ix[kv.Key]); links++; }
                }
            }
            var byBuilding = new Dictionary<int, int>();
            foreach (int a in alive) { var u = s.Unification.PersonOf(a); if (u == null || u.NightBuilding == 0) continue; if (byBuilding.TryGetValue(u.NightBuilding, out int first)) Union(ix[a], ix[first]); else byBuilding[u.NightBuilding] = a; }
            var groups = alive.GroupBy(a => Find(ix[a])).Select(g => g.ToList()).Where(g => g.Count >= 3).OrderByDescending(g => g.Count).ToList();
            int multiTribe = groups.Count(g => g.Select(a => (int)s.Population.Find(a).Faction).Distinct().Count() > 1);
            return new Dictionary<string, object> { ["alive"] = alive.Count, ["mutual_familiar_links"] = links, ["groups_3plus"] = groups.Count, ["sizes"] = groups.Select(g => g.Count).ToList(), ["in_groups_share"] = alive.Count > 0 ? Math.Round((double)groups.Sum(g => g.Count) / alive.Count, 3) : 0, ["groups_spanning_tribes"] = multiTribe };
        }

        /// <summary>S5 Part A diagnostics (truth, runner side): for each fertile, unpregnant woman at the day's end, the first unmet condition of
        /// the unified conception rule (UnifiedLife.Conceive): nursing, no mate close long enough, she or he slept outside a building, they slept
        /// in different buildings, not fed/healthy/rested; "ready" when all hold (the daily chance decides).</summary>
        private static SortedDictionary<string, int> Blockers(GodState s, List<int> ids, Dictionary<int, SortedDictionary<string, int>> per = null)
        {
            var d = new SortedDictionary<string, int>(StringComparer.Ordinal); var t = s.Tuning.Unification.UN5; int tpd = s.Setup.TicksPerDay;
            int cur = 0;
            void Add(string k) { d[k] = (d.TryGetValue(k, out int v) ? v : 0) + 1; if (per != null && per.TryGetValue(cur, out var pd)) pd[k] = (pd.TryGetValue(k, out int pv) ? pv : 0) + 1; } // D18: per founder woman too
            bool Fed(Npc n) => n.NutritionPermille >= t.ConceiveNutritionPermille && n.HealthPermille >= t.ConceiveHealthPermille && n.DriveOf(Drive.Fatigue) < t.ConceiveFatigueBelow;
            foreach (int i in ids)
            {
                var n = s.Population.Find(i);
                if (n?.Life == null || !n.Alive || n.Life.Sex != 0 || n.Stage == LifeStage.Child || n.Life.PregFather != 0) continue;
                long age = Bodies.AgeMilli(SimCalendar.Of(s), n, s.Tick);
                if (age > UnifiedLife.FertileEnd(s, s.Tuning.Households.Life, n.Life.Pheno.Fertility) || age < s.Tuning.Households.Life.FertileFromMilli) continue;
                var u = s.Unification.PersonOf(i); if (u == null) continue;
                cur = i;
                if (UnifiedLife.Nursing(s, n)) { Add("nursing"); continue; }
                if (u.PrevMate == 0 || u.PrevMateTicks < t.PairCloseTicks) { Add("no_mate_close"); continue; }
                var f = s.Population.Find(u.PrevMate); var fu = s.Unification.PersonOf(u.PrevMate);
                if (f == null || !f.Alive || fu == null) { Add("mate_gone"); continue; }
                bool her = u.NightBuilding != 0 && s.Tick - u.NightTick <= tpd, his = fu.NightBuilding != 0 && s.Tick - fu.NightTick <= tpd;
                if (!her && !his) { Add("both_slept_outside"); continue; }
                if (!her) { Add("she_slept_outside"); continue; }
                if (!his) { Add("he_slept_outside"); continue; }
                if (fu.NightBuilding != u.NightBuilding) { Add("different_buildings"); continue; }
                if (!Fed(n) || !Fed(f)) { Add("not_fed_rested"); continue; }
                Add("ready");
            }
            return d;
        }

        private static int FertileWomen(GodState s, List<int> ids) { int k = 0; foreach (int i in ids) { var n = s.Population.Find(i); if (n?.Life == null || !n.Alive || n.Life.Sex != 0 || n.Stage == LifeStage.Child || n.Life.PregFather != 0) continue; long age = Bodies.AgeMilli(SimCalendar.Of(s), n, s.Tick); if (age <= UnifiedLife.FertileEnd(s, s.Tuning.Households.Life, n.Life.Pheno.Fertility)) k++; } return k; }
        private static double KnowDesigns(GodState s, List<int> ids) { int k = 0, p = 0; foreach (int i in ids) { var n = s.Population.Find(i); var u = s.Unification.PersonOf(i); if (n == null || !n.Alive || u == null) continue; p++; for (int r = 0; r < BrainState.DesignBits; r++) if (Knowledge.Knows(u.Brain, KnowledgeKind.Design, r)) k++; } return p == 0 ? 0 : Math.Round((double)k / p, 2); }

        /// <summary>D18 report: the experiment-only archetype a personality was seeded with (risk aversion 100/900/500 tags it; offsets blur the tag).</summary>
        private static string Archetype(HeuristicPersonality p) => p.RiskAversion == 100 ? "hawk" : p.RiskAversion == 900 ? "dove" : p.RiskAversion == 500 ? "retaliator" : "other";

        /// <summary>D18 summary: founders grouped by treatment (gear yes/no, initial knowledge yes/no, archetype), with means per founder.</summary>
        public static Dictionary<string, object> FounderGroups(List<HRunResult> rs)
        {
            var all = rs.SelectMany(r => r.Founders).Where(f => (bool)f["adult"]).ToList();
            Dictionary<string, object> G(IEnumerable<Dictionary<string, object>> fs)
            {
                var l = fs.ToList(); int n = l.Count;
                double M(string k) => n > 0 ? Math.Round(l.Average(f => Convert.ToDouble(f[k])), 2) : 0;
                return new Dictionary<string, object> { ["founders"] = n, ["alive_end_share"] = n > 0 ? Math.Round(l.Count(f => (bool)f["alive_end"]) / (double)n, 3) : 0, ["children_mean"] = M("children"), ["descendants_mean"] = M("descendants"),
                    ["goods_made_mean"] = M("goods_made"), ["made_goods_used_mean"] = M("made_goods_used"), ["exchanges_mean"] = M("exchanges") };
            }
            var d = new Dictionary<string, object> { ["adult_founders"] = G(all) };
            if (all.Any(f => (bool)f["gear"])) { d["gear"] = G(all.Where(f => (bool)f["gear"])); d["no_gear"] = G(all.Where(f => !(bool)f["gear"])); }
            if (all.Any(f => !(bool)f["knows_recipes"] || !(bool)f["knows_designs"])) { d["knows"] = G(all.Where(f => (bool)f["knows_recipes"] && (bool)f["knows_designs"])); d["not_knows"] = G(all.Where(f => !(bool)f["knows_recipes"] || !(bool)f["knows_designs"])); }
            foreach (var a in all.Select(f => (string)f["archetype"]).Where(x => x != "").Distinct().OrderBy(x => x, StringComparer.Ordinal)) d["archetype_" + a] = G(all.Where(f => (string)f["archetype"] == a));
            FounderReport.AddTables(d, all);
            return d;
        }

        /// <summary>D18.4 summary: the runs' acquisition blocks summed (every counter), plus per seed the group totals.</summary>
        public static Dictionary<string, object> AcquisitionSummary(List<HRunResult> rs)
        {
            var d = new Dictionary<string, object>();
            foreach (var key in new[] { "lots_by_kind", "units_by_kind", "value_by_kind", "units_by_kind_fate", "value_by_kind_fate", "units_by_kind_ware" })
                d[key] = Merge(rs.Where(r => r.Acquisition != null).Select(r => ((SortedDictionary<string, long>)r.Acquisition[key]).ToDictionary(k => k.Key, k => k.Value)));
            var g = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var kv in (SortedDictionary<string, long>)d["lots_by_kind"]) { string gr = AcquisitionObserver.GroupOf(kv.Key); g[gr + " lots"] = (g.TryGetValue(gr + " lots", out long a) ? a : 0) + kv.Value; }
            foreach (var kv in (SortedDictionary<string, long>)d["value_by_kind"]) { string gr = AcquisitionObserver.GroupOf(kv.Key); g[gr + " value"] = (g.TryGetValue(gr + " value", out long a) ? a : 0) + kv.Value; }
            d["groups"] = g;
            d["per_seed_groups"] = rs.Where(r => r.Acquisition != null).Select(r => new Dictionary<string, object> { ["seed"] = r.Seed, ["groups"] = r.Acquisition["groups"] }).ToList();
            return d;
        }

        /// <summary>D18.6: the gear list ("Spear,StoneHammer") as wares; an unknown name is refused.</summary>
        public static List<Ware> GearList(string names)
        {
            var l = new List<Ware>();
            foreach (var x in (names ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                l.Add(Enum.TryParse<Ware>(x.Trim(), true, out var w) && w != Ware.None ? w : throw new ArgumentException("--gear-wares: unknown ware " + x));
            return l;
        }

        private static bool HasPlaceRow(God.Sim.Unified.BuildingDef d)
        {
            foreach (var r in d.Interactions) if (r.TargetKind == God.Sim.Unified.TargetKind.Placement && r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.PlaceSite && r.Effects[0].B == 1) return true;
            return false;
        }

        private sealed class PersonStats { public long Collected, Deposited, Labour, Placed, Occupied, Uses, Refused, Takes, TakesRefused, TakesPersons, Teaches; public int DiedDay = -1; public SortedSet<int> Wares = new SortedSet<int>(); }

        /// <summary>S7 (P7, life histories): one person's life as the runner observed it (events and night samples; observer only).</summary>
        private static SortedDictionary<string, int> ChildOutcomes(List<int> children, Func<int, string> outcome)
        {
            var d = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (int c in children) { string k = outcome(c); d[k] = (d.TryGetValue(k, out int v) ? v : 0) + 1; }
            return d;
        }

        private sealed class LifeRec
        {
            public int Id, Tribe, Mother, Father, Line, Generation, BornDay = -1, Buildings, GivenTo, GotFrom, Exchanges, StrikesGiven, StrikesTaken, UsedMade;
            public SortedDictionary<string, int> Made = new SortedDictionary<string, int>(StringComparer.Ordinal), BuildingsBy = new SortedDictionary<string, int>(StringComparer.Ordinal);
            public SortedSet<int> TradedWith = new SortedSet<int>(), StruckWho = new SortedSet<int>(), StruckBy = new SortedSet<int>();
            public List<int> Children = new List<int>();
            public SortedDictionary<int, int> NightsIn = new SortedDictionary<int, int>(); // settlement id -> nights asleep in it
            public int NightsOut, FirstSettle = -1, LastSettle = -1, LastSettleDay = -1;
        }

        /// <summary>P7 prosperity scorecard (observer only): per group key, living members, births into the group, made goods used, buildings
        /// completed, settlements lived in on the last night, and the mean condition (health permille) of the living.</summary>
        private static Dictionary<string, object> Scorecard(GodState s, Dictionary<int, LifeRec> lives, Func<LifeRec, int> key, IReadOnlyDictionary<int, int> bSettle, int lastNight)
        {
            var o = new SortedDictionary<int, Dictionary<string, object>>();
            foreach (var g in lives.Values.GroupBy(key).OrderBy(g => g.Key))
            {
                var living = g.Where(r => s.Population.Find(r.Id)?.Alive == true).ToList();
                var settles = new SortedSet<int>();
                foreach (var r in living) if (r.LastSettleDay == lastNight && r.LastSettle >= 0) settles.Add(r.LastSettle);
                o[g.Key] = new Dictionary<string, object>
                {
                    ["members_ever"] = g.Count(), ["living"] = living.Count, ["births"] = g.Count(r => r.BornDay >= 0), ["made_goods_used"] = g.Sum(r => r.UsedMade),
                    ["goods_made"] = g.Sum(r => r.Made.Values.Sum()), ["buildings_completed"] = g.Sum(r => r.Buildings), ["settlements_slept_in_now"] = settles.Count,
                    ["exchanges"] = g.Sum(r => r.Exchanges), ["strikes_given"] = g.Sum(r => r.StrikesGiven),
                    ["mean_condition_health_permille"] = living.Count > 0 ? Math.Round(living.Average(r => (double)s.Population.Find(r.Id).HealthPermille), 1) : 0,
                    ["max_generation"] = g.Max(r => r.Generation),
                };
            }
            return o.ToDictionary(k => k.Key.ToString(), k => (object)k.Value);
        }

        private static readonly int[] Drives = { Drive.Hunger, Drive.Fatigue, Drive.Cold, Drive.Fear, Drive.Pain };

        /// <summary>A need reading of the body (UN1): the five drives, then the extension pressures (0 when inactive, except Warmth: the legacy cold drive always runs).</summary>
        private static int Reading(GodState s, Npc n, int id, NeedChannel c)
        {
            if ((int)c < NeedChannels.FirstExtension) return Math.Min(1000, n.DriveOf(Drives[(int)c]));
            return Unified.NeedActive(s, c) ? Needs.Pressure(s, id, c) : 0;
        }

        private static void Inc(Dictionary<string, long> d, string k, long by = 1) => d[k] = (d.TryGetValue(k, out long v) ? v : 0) + by;
        private static void Inc(Dictionary<string, int> d, string k) => d[k] = (d.TryGetValue(k, out int v) ? v : 0) + 1;

        /// <summary>S7 (R100) diagnosis of a thirst death of a person born in the run: age band, and for an infant who held it and when it
        /// was last fed, for a walker when it last drank and how far the nearest water point was (observer side, truth reads).</summary>
        private static void ThirstOfBorn(GodState s, HRunResult res, Npc n, long ageTicks, int infantMilli, Dictionary<int, long> lastFed, Dictionary<int, long> lastDrink, int tpd)
        {
            long year = s.Setup.Calendar.TicksForAgeMilli(1000); long milli = year > 0 ? ageTicks * 1000 / year : 0;
            string band = milli < infantMilli ? "infant" : milli < 600 ? "0.3-0.6y" : milli < 1000 ? "0.6-1y" : milli < 2000 ? "1-2y" : n.Stage == LifeStage.Child ? "2y+child" : "adult";
            Inc(res.Family, "thirst_born_" + band);
            var u = s.Unification.PersonOf(n.Id);
            if (milli < infantMilli)
            {
                var h = u != null && u.CarriedBy != 0 ? s.Population.Find(u.CarriedBy) : null;
                Inc(res.Family, "thirst_infant_" + (h == null ? "no_holder" : !h.Alive ? "holder_dead" : "held"));
                long since = lastFed.TryGetValue(n.Id, out long lf) ? (s.Tick - lf) / (tpd / 4) : -1;
                Inc(res.Family, "thirst_infant_fed_" + (since < 0 ? "never" : since < 1 ? "lt_quarterday" : since < 4 ? "lt_day" : "over_day"));
            }
            else
            {
                long since = lastDrink.TryGetValue(n.Id, out long ld) ? (s.Tick - ld) / tpd : -1;
                Inc(res.Family, "thirst_walker_drank_" + (since < 0 ? "never" : since < 1 ? "lt_day" : since < 3 ? "1-3d" : "over_3d"));
                long fed = lastFed.TryGetValue(n.Id, out long lf) ? (s.Tick - lf) / tpd : -1;
                Inc(res.Family, "thirst_walker_fed_by_other_" + (fed < 0 ? "never" : fed < 2 ? "lt_2d" : "over_2d"));
            }
        }

        /// <summary>World-balance probe (truth, runner side only): per raw ware, its nodes' terrain codes as the percept shows them and how many land nodes within each collector's radius satisfy its placement rule.</summary>
        public static void Probe(long seed, System.IO.TextWriter o)
        {
            var tuning = new SimTuning(); tuning.Unification.Enabled = 1;
            var sim = GodSim.Create(new GameSetup((ulong)seed, GameSetup.NoHuman, 2) { Population = true, StartNpcsPerFaction = 12, Victory = VictorySpec.SandboxOnly() }, tuning);
            var s = sim.State; var g = s.Territory.Grid;
            int Code(int n) { int h = g.HexOf(n); return h >= 0 ? (int)s.Board.TerrainAt(h) + 1 : 0; }
            o.WriteLine($"seed {seed}: grid {g.Count} nodes, land {Enumerable.Range(0, g.Count).Count(n => g.IsLand(n))}, walkable {Enumerable.Range(0, g.Count).Count(n => s.Unification.Index.Walkable(s, n))}, water points {s.Unification.WaterPoints.Count} (fresh {s.Unification.WaterPoints.Count(w => w.Fresh)})");
            foreach (var grp in s.Unification.RawNodes.GroupBy(r => (Ware)r.Ware))
            {
                var d = new CatalogueMeans().Designs.FirstOrDefault(x => x.Collects == grp.Key);
                int ok = 0; var why = new SortedDictionary<string, int>();
                foreach (var r in grp) for (int n = 0; n < g.Count; n++) if (d != null && g.Distance(n, r.Node) <= d.Radius) { var k = Sites.Legal(s, -1, d.Design, n).ToString(); why[k] = (why.TryGetValue(k, out int q) ? q : 0) + 1; }
                foreach (var r in grp)
                    for (int n = 0; n < g.Count; n++)
                        if (g.Distance(n, r.Node) <= (d?.Radius ?? 2) && d != null && Sites.Legal(s, -1, d.Design, n) is var st && (st == MotorStatus.Accepted || st == MotorStatus.Dead || st == MotorStatus.OutOfReach)) { ok++; break; }
                var wider = new int[5];
                foreach (var r in grp)
                    for (int rad = 2; rad <= 4; rad++)
                    {
                        bool any = false;
                        for (int n = 0; n < g.Count && !any; n++) if (d != null && g.Distance(n, r.Node) <= rad) { var st2 = Sites.Legal(s, -1, d.Design, n); any = st2 == MotorStatus.Dead; }
                        if (any) wider[rad]++;
                    }
                o.WriteLine($"  {grp.Key}: nodes with a legal site within radius 2/3/4: {wider[2]}/{wider[3]}/{wider[4]}");
                o.WriteLine($"  {grp.Key}: {grp.Count()} nodes, node terrain codes [{string.Join(",", grp.Select(r => Code(r.Node)).Distinct())}], walkable {grp.Count(r => s.Unification.Index.Walkable(s, r.Node))}, nodes with a legal {CatId.Code(d?.Design ?? 0)} placement in radius: {ok}, stock {grp.Sum(r => r.Stock)}; statuses in radius {string.Join(" ", why.Select(kv => kv.Key + "=" + kv.Value))}");
            }
        }

        // ---------------- the command ----------------

        public static int Command(Dictionary<string, string> a, System.IO.TextWriter o, System.IO.TextWriter e)
        {
            if (a.ContainsKey("probe")) { foreach (var sd in God.Train.Honesty.SeedPolicy.ParseSeeds(a["seeds"])) Probe(sd, o); return 0; }
            var seeds = God.Train.Honesty.SeedPolicy.ParseSeeds(a.TryGetValue("seeds", out var sv) ? sv : "900001-900020");
            var arms = (a.TryGetValue("arms", out var av) ? av : "heuristic").Split(',');
            int tribes = a.TryGetValue("tribes", out var tv) ? int.Parse(tv) : 1, days = a.TryGetValue("days", out var dv) ? int.Parse(dv) : 30;
            int mask = a.TryGetValue("needmask", out var mv) ? Convert.ToInt32(mv, 16) : 0xFFF;
            int carry = a.TryGetValue("carry", out var cv) ? int.Parse(cv) : 0;
            int life = a.TryGetValue("lifescale", out var lv) ? int.Parse(lv) : 0;
            int workers = a.TryGetValue("workers", out var wv) ? int.Parse(wv) : 8;
            double bar = a.TryGetValue("designs-bar", out var bv) ? double.Parse(bv, System.Globalization.CultureInfo.InvariantCulture) : 0.14;
            string outFile = a.TryGetValue("json", out var jv) ? jv : "heuristic.json";
            var jobs = new List<HRunSpec>();
            var d18 = D18Options(a);
            int conflict = a.TryGetValue("conflict", out var cfv) ? int.Parse(cfv) : 1, housing = a.TryGetValue("housing", out var hov) ? int.Parse(hov) : 1, found = a.TryGetValue("found", out var fov) ? int.Parse(fov) : 1, takeCost = a.TryGetValue("takecost", out var tcv) ? int.Parse(tcv) : 1;
            int perTribe = a.TryGetValue("persons", out var pv) ? int.Parse(pv) : 12;
            foreach (var arm in arms) foreach (var sd in seeds) jobs.Add(FromArgs(a, sd, arm));
            var results = new HRunResult[jobs.Count];
            Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = workers }, j => results[j] = Run(jobs[j]));
            var doc = new Dictionary<string, object>
            {
                ["label"] = "D14 heuristic reference brain: mechanical/reference evidence (scripted reasoning over the catalogue), never learned or emergent",
                ["tribes"] = tribes, ["per_tribe"] = perTribe, ["conflict"] = conflict, ["housing"] = housing, ["found"] = found, ["takecost"] = takeCost, ["days"] = days, ["need_mask"] = "0x" + mask.ToString("x3"), ["carry_weight"] = carry > 0 ? carry : new SimTuning().Unification.UN5.CarryStrength, ["life_scale"] = life > 0 ? life : 100,
                ["designs_known_at_start"] = "adults: the six L1 collection designs (slice-2 start rule)",
                ["d18_options"] = D18Describe(d18),
                ["scenario"] = jobs.Count > 0 && jobs[0].Scenario != null ? jobs[0].Scenario.ToString() : "wilderness",
                ["summary"] = arms.ToDictionary(x => x, x => Summary(results.Where(r => r.Arm == x).ToList())),
                ["runs"] = results,
            };
            System.IO.File.WriteAllText(outFile, Newtonsoft.Json.JsonConvert.SerializeObject(doc, Newtonsoft.Json.Formatting.Indented));
            foreach (var x in arms) o.WriteLine(x + ": " + Newtonsoft.Json.JsonConvert.SerializeObject(Summary(results.Where(r => r.Arm == x).ToList())));
            return 0;
        }

        /// <summary>D19 WP1: the one run-spec parser of <c>god-train heuristic</c> and <c>god-train trace</c> (a later --scenario option plugs in here):
        /// the world and brain options (D18 and the S5/S6/E1b variants) plus tribes, persons, days and the need mask (--needmask or --mask, hex).</summary>
        public static HRunSpec FromArgs(Dictionary<string, string> a, long seed, string arm, int defDays = 30, int defTribes = 1, int defMask = 0xFFF)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            int I(string k, int def) => a.TryGetValue(k, out var v) ? int.Parse(v, ci) : def;
            var o = D18Options(a);
            o.Lives = a.ContainsKey("lives") && a["lives"] != "0"; o.TimeBudget = a.ContainsKey("time-budget") && a["time-budget"] != "0"; o.SaveDay = I("saveday", 0);
            o.Seed = seed; o.Arm = arm; o.Tribes = I("tribes", defTribes); o.PerTribe = I("persons", 12); o.Days = I("days", defDays);
            o.NeedMask = a.TryGetValue("needmask", out var mv) ? Convert.ToInt32(mv, 16) : a.TryGetValue("mask", out var mv2) ? Convert.ToInt32(mv2, 16) : defMask;
            o.CarryWeight = I("carry", 0); o.LifeScale = I("lifescale", 0);
            o.MemoCheck = I("memo-check", 0) != 0; // D28 WP2: cross-check every planner memo (diagnostics; the run is unchanged)
            o.ReleaseDead = I("release-dead", 0); // D28 W3-5: days after death (0 off)
            o.Overlay = I("overlay", 1); // D28 A2: 0 = no overlay stores (heuristic-only brain)
            if (o.Overlay != 0 && o.Overlay != 1) throw new ArgumentException("--overlay 0|1");
            if (o.ReleaseDead < 0) throw new ArgumentException("--release-dead N: days after death, 0 (off) or more");
            o.DesignsBar = a.TryGetValue("designs-bar", out var bv) ? double.Parse(bv, ci) : 0.14;
            o.WoundShareBar = a.TryGetValue("wound-bar", out var wbv) ? double.Parse(wbv, ci) : 0.15;
            o.Conflict = I("conflict", 1); o.Housing = I("housing", 1); o.Found = I("found", 1); o.TakeCost = I("takecost", 1);
            if (a.TryGetValue("scenario", out var scv)) { o.Scenario = God.Train.Scenario.ScenarioSpec.Parse(scv); if (o.Scenario != null) o.Tribes = o.Scenario.Total; } // D19 WP2
            o.NetValue = I("netvalue", 1); o.DisputeNet = I("disputenet", 1); o.AmenityGate = I("amenitygate", 1); o.HomeNights = I("homenights", -1);
            return o;
        }

        /// <summary>D18.6: the experiment options of <c>god-train heuristic</c> (each absent option keeps today's behaviour):
        /// --forage-places N, --forage-stock N, --forage-regen N, --lean-days N, --lean-regen permille, --bare-rest ticks (D18.2), --tool-yield permille, --made-food permille (D15.4), --provision 0|1 (storage), --food-portions N, --lean-reserve N (D18 food chain), --mate-home N, --kin-food 0|1, --survival-first permille (D18 prosperity to children), --surplus-offers 0|1, --trade-reach N, --trade-value 0|1 (D18.3), --gear-every N, --gear-wares A,B,
        /// --know-every N, --know-what recipes|designs|both, --archetypes 0|1, --pers-spread permille, --pers-offset name=v,name=v.</summary>
        public static HRunSpec D18Options(Dictionary<string, string> a)
        {
            int I(string k, int def) => a.TryGetValue(k, out var v) ? int.Parse(v, System.Globalization.CultureInfo.InvariantCulture) : def;
            var o = new HRunSpec { ForagePlaces = I("forage-places", 0), ForageStock = I("forage-stock", 0), ForageRegenPerDay = I("forage-regen", 0), LeanDays = I("lean-days", 0), LeanPermille = I("lean-regen", 1000), BareRest = I("bare-rest", 1200), ToolYield = I("tool-yield", 0), MadeFood = I("made-food", 1000), Provision = I("provision", 1), FoodPortions = I("food-portions", 6), LeanReserve = I("lean-reserve", 2), MateHome = I("mate-home", 0), KinFood = I("kin-food", 0), SurvivalFirst = I("survival-first", 0), SurplusOffers = I("surplus-offers", 0), TradeReach = I("trade-reach", 4), TradeValue = I("trade-value", 0), GearEvery = I("gear-every", 0), KnowEvery = I("know-every", 1), Econ = I("econ", 1), Preserve = I("preserve", 0), Paternity = I("paternity", 1), Nurse = I("nurse", 1), Hq = I("hq", 1), EndowMissing = I("endow-missing", 0), D26 = I("d26", 1), SiteNeeds = I("site-needs", 0), BondThreshold = I("bond-threshold", 0), EncounterNightOnly = I("encounter-night", -1), BondSleep = I("bond-sleep", 0) };
            if (a.TryGetValue("gear-wares", out var gw)) o.GearWares = gw;
            if (a.TryGetValue("p3", out var p3v)) o.P3 = Convert.ToInt32(p3v.StartsWith("0x") ? p3v.Substring(2) : p3v, 16); // D28 WP4
            if (a.TryGetValue("food-mode", out var fmv)) { if (fmv == "forage") o.FoodMode = 1; else if (fmv == "produce") o.FoodMode = 0; else throw new ArgumentException("--food-mode forage|produce"); }
            o.Phase3Obs = a.ContainsKey("phase3-obs") ? a["phase3-obs"] != "0" : a.ContainsKey("time-budget") && a["time-budget"] != "0";
            GearList(o.GearWares);
            if (a.TryGetValue("know-what", out var kw)) o.KnowWhat = kw;
            var p = new PersonalityOptions { Archetypes = I("archetypes", 0), SpreadPermille = I("pers-spread", 0) };
            if (a.TryGetValue("pers-offset", out var po))
                foreach (var kv in po.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = kv.Split('=');
                    if (parts.Length != 2 || !p.SetOffset(parts[0].Trim().ToLowerInvariant(), int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture))) throw new ArgumentException("--pers-offset: name=value list, names aggression, riskaversion, reciprocity, forgiveness, sociability, curiosity, nurturing, patience, trust");
                }
            o.Personality = p;
            return o;
        }

        public static Dictionary<string, object> D18Describe(HRunSpec o) => new Dictionary<string, object>
        {
            ["default"] = o.D18Default, ["forage_places_per_hex"] = o.ForagePlaces > 0 ? o.ForagePlaces : new SimTuning().Unification.UN1.ForagePlacesPerHex, ["forage_stock"] = o.ForageStock, ["forage_regen_per_day"] = o.ForageRegenPerDay, ["lean_days"] = o.LeanDays, ["lean_regen_permille"] = o.LeanPermille, ["bare_rest_ticks"] = o.BareRest, ["tool_yield_permille"] = o.ToolYield, ["made_food_nutrition_permille"] = o.MadeFood, ["provision"] = o.Provision, ["food_portions"] = o.FoodPortions, ["lean_reserve"] = o.LeanReserve, ["mate_home"] = o.MateHome, ["kin_food"] = o.KinFood, ["survival_first"] = o.SurvivalFirst, ["surplus_offers"] = o.SurplusOffers, ["trade_reach"] = o.TradeReach, ["trade_value_by_needs"] = o.TradeValue, ["econ"] = o.Econ, ["preserve"] = o.Preserve, ["paternity"] = o.Paternity, ["nurse"] = o.Nurse, ["hq"] = o.Hq, ["bond_threshold"] = o.BondThreshold, ["encounter_night"] = o.EncounterNightOnly, ["bond_sleep_permille"] = o.BondSleep, ["p3"] = o.P3 < 0 ? "default" : "0x" + o.P3.ToString("x"), ["food_mode"] = o.FoodMode == 1 ? "forage" : "produce",
            ["gear_every"] = o.GearEvery, ["gear_wares"] = o.GearWares, ["know_every"] = o.KnowEvery, ["know_what"] = o.KnowWhat,
            ["archetypes"] = o.Personality.Archetypes, ["pers_spread_permille"] = o.Personality.SpreadPermille,
            ["pers_offsets"] = new Dictionary<string, int> { ["aggression"] = o.Personality.Aggression, ["riskaversion"] = o.Personality.RiskAversion, ["reciprocity"] = o.Personality.Reciprocity, ["forgiveness"] = o.Personality.Forgiveness, ["sociability"] = o.Personality.Sociability, ["curiosity"] = o.Personality.Curiosity, ["nurturing"] = o.Personality.Nurturing, ["patience"] = o.Personality.Patience, ["trust"] = o.Personality.Trust },
        };

        /// <summary>E1: per made ware, the seeds on which it was both made and used (autonomous demonstration, runner counters only).</summary>
        /// <summary>E1: raw wares (collected or led); a recipe that hands one back (shearing returns the sheep) does not make it a made good.</summary>
        private static readonly HashSet<string> RawNames = new HashSet<string>(new CatalogueMeans().RawWares.Select(w => w.ToString()));

        public static SortedDictionary<string, int> MadeUsedSeeds(List<HRunResult> rs)
        {
            var d = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var r in rs) foreach (var k in r.Made.Keys) if (!RawNames.Contains(k) && r.Made[k] > 0 && r.Used.TryGetValue(k, out long u) && u > 0) d[k] = (d.TryGetValue(k, out int q) ? q : 0) + 1;
            return d;
        }

        /// <summary>D19 WP1: the evidence counters of several runs, summed (maxima for <c>_max</c> keys), with the derived ratios.</summary>
        public static Dictionary<string, object> SummaryEvidence(List<HRunResult> rs)
        {
            var t = EvidenceObserver.MergeTrees(rs.Select(r => r.Evidence));
            EvidenceObserver.Derive(t);
            return t;
        }

        public static Dictionary<string, object> Summary(List<HRunResult> rs)
        {
            var d = new Dictionary<string, object>();
            int persons = rs.Sum(r => r.Persons);
            d["runs"] = rs.Count; d["persons"] = persons;
            d["alive_day10_share"] = rs.All(r => r.AliveDay10 >= 0) ? Math.Round((double)rs.Sum(r => r.AliveDay10) / Math.Max(1, persons), 3) : -1;
            d["alive_end_share"] = Math.Round((double)rs.Sum(r => r.AliveEnd) / Math.Max(1, persons), 3);
            d["adults_alive_end_share"] = Math.Round((double)rs.Sum(r => r.AdultsAliveEnd) / Math.Max(1, rs.Sum(r => r.Adults)), 3);
            d["deaths"] = Merge(rs.Select(r => r.Deaths.ToDictionary(k => k.Key, k => (long)k.Value)));
            d["mean_need"] = Enumerable.Range(0, NeedChannels.Count).ToDictionary(c => ((NeedChannel)c).ToString(), c => Math.Round(rs.Average(r => r.MeanNeed[c]), 1));
            d["peak_need_max"] = Enumerable.Range(0, NeedChannels.Count).ToDictionary(c => ((NeedChannel)c).ToString(), c => rs.Max(r => r.PeakNeed[c]));
            d["sites_placed"] = rs.Sum(r => r.SitesPlaced); d["sites_completed"] = rs.Sum(r => r.SitesCompleted);
            d["runs_with_completed_shelter"] = rs.Count(r => r.SitesCompleted > 0);
            d["completed_by_design"] = Merge(rs.Select(r => r.CompletedByDesign.ToDictionary(k => k.Key, k => (long)k.Value)));
            d["occupancy_entered"] = rs.Sum(r => r.OccupancyEntered);
            d["occupancy_share_of_samples"] = Math.Round((double)rs.Sum(r => r.OccupancySamples) / Math.Max(1, rs.Sum(r => r.Samples)), 3);
            d["sleeps"] = rs.Sum(r => r.Sleeps); d["sleeps_in_shelter"] = rs.Sum(r => r.SleepsInShelter);
            d["labour_units"] = rs.Sum(r => r.LabourUnits);
            d["raw_materialised_world_supply"] = Merge(rs.Select(r => r.Materialised)); d["collected"] = Merge(rs.Select(r => r.Collected)); d["deposited"] = Merge(rs.Select(r => r.Deposited)); d["carried_collect_to_store"] = Merge(rs.Select(r => r.Carried));
            d["carried_distance_unit_edges"] = rs.Sum(r => r.CarriedDistance);
            d["runs_by_raw_types_collected"] = Enumerable.Range(0, 7).ToDictionary(k => k.ToString(), k => rs.Count(r => r.Collected.Count == k));
            d["drinks"] = rs.Sum(r => r.Drinks); d["forages"] = rs.Sum(r => r.Forages);
            d["interactions"] = Merge(rs.Select(r => r.Interactions));
            d["refused"] = Merge(rs.Select(r => r.Refused));
            d["decisions"] = rs.Sum(r => r.Decisions);
            d["findings"] = Merge(rs.Select(r => r.Findings.ToDictionary(k => k.Key, k => (long)k.Value)));
            // per-individual activity variation (collection units and distinct raw types per person)
            var people = rs.SelectMany(r => r.People).ToList();
            var col = people.Select(p => Convert.ToDouble(p["collected"])).ToList();
            double mean = col.Count > 0 ? col.Average() : 0, sd = col.Count > 1 ? Math.Sqrt(col.Sum(x => (x - mean) * (x - mean)) / (col.Count - 1)) : 0;
            d["per_person_collected_mean"] = Math.Round(mean, 2); d["per_person_collected_cv"] = mean > 0 ? Math.Round(sd / mean, 2) : 0;
            d["persons_by_raw_types"] = Enumerable.Range(0, 7).ToDictionary(k => k.ToString(), k => people.Count(p => Convert.ToInt32(p["raw_types"]) == k));
            d["persons_who_laboured"] = people.Count(p => Convert.ToInt64(p["labour"]) > 0);
            d["persons_who_occupied"] = people.Count(p => Convert.ToInt64(p["occupied"]) > 0);
            d["made"] = Merge(rs.Select(r => r.Made)); d["used"] = Merge(rs.Select(r => r.Used)); d["used_how"] = Merge(rs.Select(r => r.UsedHow));
            d["foraged"] = Merge(rs.Select(r => r.Foraged)); d["consumed_by"] = Merge(rs.Select(r => r.ConsumedBy)); d["takes_by_target_ware"] = Merge(rs.Select(r => r.Takes)); d["relieved_by_channel"] = Merge(rs.Select(r => r.Relieved)); d["make_intent_samples"] = Merge(rs.Select(r => r.MakeIntent)); d["controls_applied"] = Merge(rs.Select(r => r.Applied));
            d["e1b_relief_pressed"] = Merge(rs.Select(r => r.ReliefPressed));
            d["e1b_end_stock"] = Merge(rs.Select(r => r.EndStock));
            d["e1b_seeds_relieved_by_channel"] = Enumerable.Range(0, NeedChannels.Count).ToDictionary(c => ((NeedChannel)c).ToString(), c => rs.Count(r => r.ReliefPressed.TryGetValue(((NeedChannel)c).ToString(), out long v) && v > 0));
            d["e1b_mean_need_by_window"] = rs.SelectMany(r => r.NeedByWindow).GroupBy(w => (int)w["day"]).OrderBy(g => g.Key).Select(g => g.First().Keys.ToDictionary(k => k, k => Math.Round(g.Average(w => w[k]), 1))).ToList();
            d["d19_evidence"] = SummaryEvidence(rs);
            d["e1_made_and_used_seeds"] = MadeUsedSeeds(rs); d["e1_distinct_made_used_per_seed"] = rs.Select(r => (long)r.Made.Keys.Count(k => !RawNames.Contains(k) && r.Made[k] > 0 && r.Used.TryGetValue(k, out long u) && u > 0)).ToList();
            d["workshops"] = Merge(rs.Select(r => r.Workshops.ToDictionary(k => k.Key, k => (long)k.Value))); d["upgrades"] = Merge(rs.Select(r => r.Upgrades.ToDictionary(k => k.Key, k => (long)k.Value)));
            d["stack"] = Merge(rs.Select(r => r.Stack));
            d["s2_gate"] = rs.Select(r => S2Gate(r)).ToList();
            // ---- S3 demography and gate (population above zero at the end and adults born in the run among them) ----
            d["births"] = rs.Sum(r => r.Births); d["conceptions"] = rs.Sum(r => r.Conceptions); d["infant_deaths"] = rs.Sum(r => r.InfantDeaths); d["child_deaths"] = rs.Sum(r => r.ChildDeaths);
            d["reached_adult"] = rs.Sum(r => r.ReachedAdult); d["born_adults_end"] = rs.Sum(r => r.BornAdultsEnd); d["deaths_of_born"] = Merge(rs.Select(r => r.DeathsBorn.ToDictionary(k => k.Key, k => (long)k.Value)));
            d["family"] = Merge(rs.Select(r => r.Family));
            d["s3_gate"] = rs.Select(r => new Dictionary<string, object> { ["seed"] = r.Seed, ["births"] = r.Births, ["infant_deaths"] = r.InfantDeaths, ["child_deaths"] = r.ChildDeaths, ["reached_adult"] = r.ReachedAdult, ["alive_by_day"] = r.AliveByDay, ["alive_end"] = r.AliveEnd, ["founders_alive_end"] = r.FoundersAliveEnd, ["born_alive_end"] = r.BornAliveEnd, ["born_adults_end"] = r.BornAdultsEnd, ["max_generation"] = r.MaxGeneration, ["deaths"] = r.Deaths, ["met"] = r.S3Met }).ToList();
            d["s3_gate_seeds_met"] = rs.Count(r => r.S3Met);
            d["s2_gate_seeds_met"] = rs.Count(r => (bool)S2Gate(r)["met"]);
            // ---- S4 ----
            d["social"] = Merge(rs.Select(r => r.Social));
            d["s4_gate"] = rs.Select(r => r.S4).ToList();
            d["s4_gate_seeds_met"] = rs.Count(r => r.S4Met);
            d["conflict"] = Merge(rs.Select(r => r.Conflict));
            d["strikes_by_10day_window"] = rs.SelectMany(r => r.StrikesByWindow).GroupBy(kv => kv.Key).OrderBy(g => g.Key).ToDictionary(g => g.Key.ToString(), g => g.Sum(kv => kv.Value));
            d["s5_gate"] = rs.Select(r => r.S5).ToList();
            d["s5_gate_seeds_met"] = rs.Count(r => r.S5Met);
            d["s6_gate"] = rs.Select(r => r.S6).ToList();
            // ---- S7: P7 scorecard per founder line and birth tribe, save/load continuation, lives (with --lives) ----
            d["p7_scorecard"] = rs.Select(r => new Dictionary<string, object> { ["seed"] = r.Seed, ["max_generation"] = r.MaxGeneration, ["by_birth_tribe"] = r.ScoreTribe, ["by_founder_line"] = r.ScoreLine }).ToList();
            if (rs.Any(r => r.SaveLoad != null)) d["save_load"] = rs.Where(r => r.SaveLoad != null).Select(r => new Dictionary<string, object> { ["seed"] = r.Seed, ["result"] = r.SaveLoad }).ToList();
            if (rs.Any(r => r.Lives != null)) d["lives"] = rs.Where(r => r.Lives != null).Select(r => new Dictionary<string, object> { ["seed"] = r.Seed, ["people"] = r.Lives }).ToList();
            d["s6_gate_seeds_met"] = rs.Count(r => r.S6Met);
            d["s6_criteria_seeds"] = new Dictionary<string, int> { ["new_settlement_occupied_end"] = rs.Count(r => r.NewSettlementsAlive > 0), ["new_settlement_founded"] = rs.Count(r => r.NewSettlements > 0), ["s3"] = rs.Count(r => r.S3Met), ["s4"] = rs.Count(r => r.S4Met), ["s5"] = rs.Count(r => r.S5Met) };
            d["new_settlements_founded"] = rs.Sum(r => r.NewSettlements); d["new_settlements_occupied_end"] = rs.Sum(r => r.NewSettlementsAlive);
            d["settlements"] = rs.Select(r => new Dictionary<string, object> { ["seed"] = r.Seed, ["report"] = r.Settlements, ["new_occupied_by_day"] = r.SettlementsByDay, ["places_per_person_by_day"] = r.PlacesPerPersonByDay, ["roofed_share_by_day"] = r.RoofedShareByDay }).ToList();
            d["mean_places_per_person_by_day"] = rs.SelectMany(r => r.PlacesPerPersonByDay).GroupBy(kv => kv.Key).OrderBy(g => g.Key).ToDictionary(g => g.Key.ToString(), g => Math.Round(g.Average(kv => kv.Value), 2));
            d["mean_roofed_share_by_day"] = rs.SelectMany(r => r.RoofedShareByDay).GroupBy(kv => kv.Key).OrderBy(g => g.Key).ToDictionary(g => g.Key.ToString(), g => Math.Round(g.Average(kv => kv.Value), 3));
            d["mean_alive_by_day"] = rs.SelectMany(r => r.AliveByDay).GroupBy(kv => kv.Key).OrderBy(g => g.Key).ToDictionary(g => g.Key.ToString(), g => Math.Round(g.Average(kv => kv.Value), 1));
            d["population_kept_seeds"] = rs.Count(r => r.AliveByDay.TryGetValue(60, out int p60) && r.AliveByDay.TryGetValue(120, out int p120) && p120 * 100 >= p60 * 85); // Part A: day 120 >= 85% of day 60
            d["s4_criteria_seeds"] = new Dictionary<string, int> { ["s3_alive_born_adults"] = rs.Count(r => r.S3Met), ["exchange"] = rs.Count(r => r.Social.TryGetValue("exchanges_observed", out long v) && v > 0), ["told_used"] = rs.Count(r => (r.Social.TryGetValue("told_place_used", out long a) ? a : 0) + (r.Social.TryGetValue("told_design_placed", out long b) ? b : 0) > 0), ["designs_day100"] = rs.Count(r => r.S4.TryGetValue("designs_bar", out var bar) && r.DesignsDay100 >= Convert.ToDouble(bar)) };
            d["designs_day100_mean"] = rs.Count > 0 ? Math.Round(rs.Average(r => r.DesignsDay100), 3) : 0;
            d["specialisation_by_window"] = Enumerable.Range(0, rs.Count > 0 ? rs.Max(r => r.Specialisation.Count) : 0).Select(w => new Dictionary<string, object> { ["window"] = rs.First(r => r.Specialisation.Count > w).Specialisation[w]["window_days"], ["mean_top_share"] = Math.Round(rs.Where(r => r.Specialisation.Count > w && Convert.ToInt32(r.Specialisation[w]["persons"]) > 0).Select(r => Convert.ToDouble(r.Specialisation[w]["mean_top_share"])).DefaultIfEmpty(0).Average(), 3), ["persons"] = rs.Sum(r => r.Specialisation.Count > w ? Convert.ToInt32(r.Specialisation[w]["persons"]) : 0),
                ["productive_mean_top_share"] = Math.Round(rs.Where(r => r.Specialisation.Count > w && Convert.ToInt32(r.Specialisation[w]["productive_persons"]) > 0).Select(r => Convert.ToDouble(r.Specialisation[w]["productive_mean_top_share"])).DefaultIfEmpty(0).Average(), 3),
                ["productive_persons"] = rs.Sum(r => r.Specialisation.Count > w ? Convert.ToInt32(r.Specialisation[w]["productive_persons"]) : 0) }).ToList();
            d["practice_max_mean"] = rs.Count > 0 ? Math.Round(rs.Average(r => r.PracticeMaxMean), 1) : 0;
            d["communities_day60"] = rs.Select(r => r.CommunitiesDay60).ToList(); d["communities_end"] = rs.Select(r => r.CommunitiesEnd).ToList();
            d["determinism_hashes"] = rs.Select(r => r.Seed + ":" + r.Hash.ToString("x16")).ToList();
            d["d18_founders"] = FounderGroups(rs);
            d["d18_acquisition"] = AcquisitionSummary(rs);
            d["d18_food"] = FoodSummary(rs);
            d["seconds_total"] = Math.Round(rs.Sum(r => r.Seconds), 0);
            return d;
        }

        /// <summary>D18.2: the food observer's counts summed over runs, with the mean forage distance from home and the mean food in stores per day.</summary>
        public static Dictionary<string, object> FoodSummary(List<HRunResult> rs)
        {
            var c = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var r in rs) if (r.Food != null) foreach (var kv in (SortedDictionary<string, long>)r.Food["counts"]) c[kv.Key] = (c.TryGetValue(kv.Key, out long v) ? v : 0) + kv.Value;
            long G(string k) => c.TryGetValue(k, out long v) ? v : 0;
            int days = rs.Sum(r => r.Food == null ? 0 : ((List<Dictionary<string, long>>)r.Food["daily"]).Count);
            return new Dictionary<string, object>
            {
                ["counts"] = c,
                ["forage_home_distance_mean"] = G("forage_home_distance_n") > 0 ? Math.Round((double)G("forage_home_distance_sum") / G("forage_home_distance_n"), 2) : 0,
                ["food_in_stores_mean_per_seed_day"] = days > 0 ? Math.Round((double)G("store_food_daysum") / days, 1) : 0,
                ["stored_share_of_eaten_lean"] = Share(G("eaten_stored_lean"), G("eaten_fresh_lean")), ["stored_share_of_eaten_ordinary"] = Share(G("eaten_stored_ordinary"), G("eaten_fresh_ordinary")),
            };
        }
        static double Share(long a, long b) => a + b > 0 ? Math.Round((double)a / (a + b), 3) : 0;

        /// <summary>S2 gate per seed: at least 3 different manufactured goods made and then used, and collection not stalled before day 30
        /// (stall: the first day from which three consecutive days each collect fewer than 5 units).</summary>
        public static Dictionary<string, object> S2Gate(HRunResult r)
        {
            var both = r.Made.Keys.Where(k => r.Made[k] > 0 && r.Used.TryGetValue(k, out long u) && u > 0).OrderBy(k => k, StringComparer.Ordinal).ToList();
            int stall = -1;
            var col = r.Daily.Select(x => Convert.ToInt64(x["collected"])).ToList();
            for (int dd = 1; dd + 2 < col.Count; dd++) if (col[dd] < 5 && col[dd + 1] < 5 && col[dd + 2] < 5) { stall = dd; break; }
            bool met = both.Count >= 3 && (stall < 0 || stall >= 30);
            return new Dictionary<string, object> { ["seed"] = r.Seed, ["made_and_used"] = both, ["stall_day"] = stall, ["met"] = met };
        }

        private static SortedDictionary<string, long> Merge(IEnumerable<Dictionary<string, long>> ds)
        {
            var m = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var d in ds) foreach (var kv in d) m[kv.Key] = (m.TryGetValue(kv.Key, out long v) ? v : 0) + kv.Value;
            return m;
        }
    }
}
