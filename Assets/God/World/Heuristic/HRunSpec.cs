// Moved from DotNet/God.Train/Heuristic/HeuristicRun.cs (D28 E5 stage 3): one source of truth shared by god-train and the Unity live view.
using System;
using System.Collections.Generic;
using System.Linq;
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
        public string GearWares = "IronSpear,StoneHammer"; // D30 (catalogue A): the catalogue spear (OBJ-077); the legacy Spear (19) has no unified row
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
        /// <summary>D30 (R160): --policy legacy: the heuristic planner as before D30 (reference rules off, <c>--p3 0xf</c>); default the
        /// reference policy.</summary>
        public bool LegacyPolicy;
        /// <summary>D30 WP4: --social 0|1, the heuristic brain's social opportunism (<c>HeuristicPolicy.SocialWP4</c>; 0 = today).</summary>
        public int Social;
        /// <summary>D28 WP4: attach the Phase3Observer (observer only; not part of the run).</summary>
        public bool Phase3Obs;
        /// <summary>D30 WP5 (<c>--community-obs 1</c>): attach the competence tiers' community observer (observer only; not part of the run;
        /// the state hashes are the same with and without it).</summary>
        public bool CommunityObs;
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
        /// <summary>D30 WP1: <c>--take-mask carry|whole</c>: 0 (carry, the default since D30) = the legality mask allows a TAKE the motor
        /// would execute for at least one unit; 1 (whole) = the historical whole-lot probe (<c>UN2.TakeMaskCarry</c> left at its tuning default 0, so the run and its
        /// hashes are those of the build before D30).</summary>
        public int TakeMask;
        /// <summary>D30 WP4 (lead ruling): <c>--blow-by-body 1|0</c>: 0 (by body, the runner default since D30 WP4) = a blow's damage scaled by the
        /// striker's life stage and health (<c>UN8.BlowByBody</c> = 1); 1 = the historical flat blow (the tuning default 0).</summary>
        public int BlowFlat;
        /// <summary>D30 WP1: <c>--food-accounting explicit|legacy</c>: 0 (explicit, the default since D30) = recipe food outputs yield the
        /// servings their catalogue rows state and made food keeps its catalogue days (<c>D18.FoodAccounting</c> 1; <c>--food-portions</c>
        /// then has no effect); 1 (legacy) = the historical accounting (portions x count, made food keeps), byte-identical to before D30.</summary>
        public int FoodAccounting;
        /// <summary>Whether founder <paramref name="id"/> is treated by the gear or knowledge option.</summary>
        public bool GearOf(int id) => GearEvery > 0 && id % GearEvery == 0;
        public bool KnowsAtStart(int id) => KnowEvery <= 1 || id % KnowEvery == 0;
        public bool KnowRecipes(int id) => KnowWhat == "designs" || KnowsAtStart(id);
        public bool KnowDesigns(int id) => KnowWhat == "recipes" || KnowsAtStart(id);
        /// <summary>True when every D18.6 option is at its default (the run is today's run).</summary>
        /// <summary>Copies the world-economy options (D18.2 onwards) from <paramref name="o"/> (the command line's parsed options).</summary>
        public HRunSpec WorldFrom(HRunSpec o) { ForageStock = o.ForageStock; ForageRegenPerDay = o.ForageRegenPerDay; LeanDays = o.LeanDays; LeanPermille = o.LeanPermille; BareRest = o.BareRest; ToolYield = o.ToolYield; MadeFood = o.MadeFood; Provision = o.Provision; FoodPortions = o.FoodPortions; LeanReserve = o.LeanReserve; MateHome = o.MateHome; KinFood = o.KinFood; SurvivalFirst = o.SurvivalFirst; SurplusOffers = o.SurplusOffers; TradeReach = o.TradeReach; TradeValue = o.TradeValue; Econ = o.Econ; Preserve = o.Preserve; Paternity = o.Paternity; Nurse = o.Nurse; Hq = o.Hq; EndowMissing = o.EndowMissing; D26 = o.D26; SiteNeeds = o.SiteNeeds; P3 = o.P3; FoodMode = o.FoodMode; Social = o.Social; LegacyPolicy = o.LegacyPolicy; BondThreshold = o.BondThreshold; EncounterNightOnly = o.EncounterNightOnly; BondSleep = o.BondSleep; TakeMask = o.TakeMask; FoodAccounting = o.FoodAccounting; BlowFlat = o.BlowFlat; return this; }
        public bool D18Default => ForagePlaces == 0 && ForageStock == 0 && ForageRegenPerDay == 0 && LeanDays == 0 && ToolYield == 0 && MadeFood == 1000 && Provision == 1 && FoodPortions == 6 && LeanReserve == 2 && MateHome == 0 && KinFood == 0 && SurvivalFirst == 0 && SurplusOffers == 0 && TradeReach == 4 && TradeValue == 0 && GearEvery == 0 && KnowEvery <= 1 && Personality.IsDefault && Econ == 1 && Preserve == 0 && Paternity == 1 && Nurse == 1 && Hq == 1 && EndowMissing == 0 && D26 == 1 && SiteNeeds == 0 && P3 < 0 && FoodMode == 0 && Social == 0 && BondThreshold == 0 && EncounterNightOnly < 0 && BondSleep == 0 && TakeMask == 0 && FoodAccounting == 0 && BlowFlat == 0;
        /// <summary>WP4 (R109): the unified heuristic default before the re-pin (pinned 6e77f230fca02912): P, econ, paternity and nursing off.</summary>
        public HRunSpec OldDefault() { Provision = 0; FoodPortions = 1; LeanReserve = 0; Econ = 0; Paternity = 0; Nurse = 0; Hq = 0; LegacyPolicy = true; FoodAccounting = 1; BlowFlat = 1; return this; } // D30: and the legacy planner, and the historical food accounting (1 portion), and the historical flat blow (D30 WP4)
    }
}
