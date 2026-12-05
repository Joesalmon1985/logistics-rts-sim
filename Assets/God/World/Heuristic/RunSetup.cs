// Moved from DotNet/God.Train/Heuristic/HeuristicRun.cs and Bench/BenchCommand.cs (D28 E5 stage 3).
using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;
using God.Sim.Learning;

namespace God.Train.Heuristic
{
    /// <summary>
    /// D28 E5 stage 3: the world setup of a heuristic run, shared by god-train (HeuristicRun, BenchCommand, ResearchWorld, the trace
    /// world) and the Unity live view. Moved here unchanged from HeuristicRun and BenchCommand (which forward to it), so there is one
    /// source of truth: <see cref="Build"/> is the sim god-train's heuristic and research runs start from.
    /// </summary>
    public static class RunSetup
    {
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
            if (spec.TakeMask < 0 || spec.TakeMask > 1) throw new ArgumentException("--take-mask carry|whole");
            if (spec.BlowFlat < 0 || spec.BlowFlat > 1) throw new ArgumentException("--blow-by-body 0|1");
            if (spec.BlowFlat == 0) tuning.Unification.UN8.BlowByBody = 1; // D30 WP4: blows by the striker's body (runner default); --blow-by-body 0 keeps the tuning default (historical)
            if (spec.TakeMask == 0) tuning.Unification.UN2.TakeMaskCarry = 1; // D30 WP1: the carry-sized TAKE mask (runner default); --take-mask whole keeps the tuning default (historical)
            if (spec.FoodAccounting < 0 || spec.FoodAccounting > 1) throw new ArgumentException("--food-accounting explicit|legacy");
            if (spec.FoodAccounting == 0) tuning.Unification.D18.FoodAccounting = 1; // D30 WP1: explicit food accounting (runner default); legacy keeps the tuning default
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
            if (heur != null && spec.FoodAccounting == 0) heur.Means.SetExplicitFood(); // D30 WP1: the belief follows the explicit servings (legacy: unchanged)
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
            if (heur != null && spec.LegacyPolicy) heur.UseLegacy(); // D30 (R160): --policy legacy, the planner before D30
            if (heur != null && spec.P3 >= 0) heur.P3Mask = spec.P3; // D28 WP4 (-1: the policy defaults)
            if (heur != null) heur.ForageOnlyFood = spec.FoodMode == 1; // D28 WP4 arm F (0: today)
            if (heur != null && spec.Social != 0) heur.SocialWP4 = true; // D30 WP4 (0: today)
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

        /// <summary>D18.6: the gear list ("IronSpear,StoneHammer") as wares; an unknown name is refused. D30 (catalogue A): so is a ware
        /// with no catalogue object (a legacy stage-3 ware such as Spear 19 has no unified row: carried, it strikes, arms and protects
        /// with nothing).</summary>
        public static List<Ware> GearList(string names)
        {
            var l = new List<Ware>();
            foreach (var x in (names ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var w = Enum.TryParse<Ware>(x.Trim(), true, out var p) && p != Ware.None ? p : throw new ArgumentException("--gear-wares: unknown ware " + x);
                if (InteractionBook.Default.OfWare(w) == null) throw new ArgumentException("--gear-wares: " + x + " has no catalogue object (no unified row; the catalogue spear is IronSpear)");
                l.Add(w);
            }
            return l;
        }

        private static bool HasPlaceRow(God.Sim.Unified.BuildingDef d)
        {
            foreach (var r in d.Interactions) if (r.TargetKind == God.Sim.Unified.TargetKind.Placement && r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.PlaceSite && r.Effects[0].B == 1) return true;
            return false;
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
            if (a.TryGetValue("policy", out var pol)) { if (pol == "legacy") o.LegacyPolicy = true; else if (pol == "reference") o.LegacyPolicy = false; else throw new ArgumentException("--policy reference|legacy"); } // D30
            if (a.TryGetValue("p3", out var p3v)) o.P3 = Convert.ToInt32(p3v.StartsWith("0x") ? p3v.Substring(2) : p3v, 16); // D28 WP4
            if (a.TryGetValue("take-mask", out var tmv)) { if (tmv == "whole") o.TakeMask = 1; else if (tmv == "carry") o.TakeMask = 0; else throw new ArgumentException("--take-mask carry|whole"); } // D30 WP1
            if (a.TryGetValue("food-accounting", out var fav)) { if (fav == "legacy") o.FoodAccounting = 1; else if (fav == "explicit") o.FoodAccounting = 0; else throw new ArgumentException("--food-accounting explicit|legacy"); } // D30 WP1
            if (a.TryGetValue("food-mode", out var fmv)) { if (fmv == "forage") o.FoodMode = 1; else if (fmv == "produce") o.FoodMode = 0; else throw new ArgumentException("--food-mode forage|produce"); }
            o.Social = I("social", 0); // D30 WP4
            if (a.TryGetValue("blow-by-body", out var bbv)) { if (bbv == "0") o.BlowFlat = 1; else if (bbv == "1") o.BlowFlat = 0; else throw new ArgumentException("--blow-by-body 0|1"); } // D30 WP4
            if (o.Social != 0 && o.Social != 1) throw new ArgumentException("--social 0|1");
            o.CommunityObs = I("community-obs", 0) != 0; // D30 WP5: observer only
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

        /// <summary>The run's sim before tick 1: the same calls in the same order as <see cref="Run"/> (heuristic arm).</summary>
        public static GodSim Build(HRunSpec spec) => Build(spec, out _);

        /// <summary><see cref="Build(HRunSpec)"/> that also returns the scenario report (null without a scenario). D30: the competence
        /// worlds read the settlements from it; the calls and their order are unchanged.</summary>
        public static GodSim Build(HRunSpec spec, out God.Train.Scenario.ScenarioReport report)
        {
            var tuning = new SimTuning();
            ApplyTuning(spec, tuning);
            tuning.Unification.Brain.Kind = BrainKind.Heuristic;
            int factions = Math.Max(2, spec.Tribes);
            var setup = new GameSetup((ulong)spec.Seed, GameSetup.NoHuman, factions) { Population = true, StartNpcsPerFaction = spec.PerTribe, Victory = VictorySpec.SandboxOnly() };
            if (spec.LifeScale > 0) setup.LifeScale = spec.LifeScale;
            God.Train.Scenario.ScenarioBuilder.Configure(spec.Scenario, setup, spec.PerTribe);
            var sim = GodSim.Create(setup, tuning);
            var s = sim.State;
            report = God.Train.Scenario.ScenarioBuilder.Apply(spec.Scenario, s);
            var ids = new List<int>();
            foreach (var n in s.Population.Npcs.ToArray())
            {
                if (!Bodies.IsLivingPerson(n) || s.Unification.PersonOf(n.Id) == null) continue;
                if ((int)n.Faction < spec.Tribes || spec.Tribes >= factions) ids.Add(n.Id);
                else PopulationModule.Kill(s, new EventBuffer(), n, DeathCause.None);
            }
            ids.Sort();
            ApplyBrain(spec, s.Unification.BrainRuntime.Policy as HeuristicPolicy);
            ApplyRunConfig(spec, s); // D28 W3-5 (0: off)
            foreach (int id in ids) GrantStart(spec, s, id);
            return sim;
        }
    }
}
