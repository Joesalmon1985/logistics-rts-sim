using System.Collections.Generic;
using God.Sim.Cognition;
using God.Sim.Learning;

namespace God.Sim.Population
{
    /// <summary>Why an NPC died: exactly one cause (POPULATION_DESIGN "Death").</summary>
    public enum DeathCause : byte { None = 0, Starvation = 1, Wound = 2, Disease = 3, OldAge = 4, Childbirth = 5, Exposure = 6, Violence = 7, Accident = 8 }

    /// <summary>
    /// A homogeneous quantity of one ware (ECONOMY_DESIGN 3.1, the M3 subset) with its owner (F0, SHARED_CONTRACTS 2.1).
    /// Only <see cref="Goods"/> creates, moves, splits, merges, re-owns or ends a lot.
    /// </summary>
    public struct ItemLot
    {
        /// <summary>ItemLotId, never reused. 0 = empty slot.</summary>
        public int Id;
        public Ware Ware;
        public int Count;
        /// <summary>The SimCalendar day it rots; -1 = never.</summary>
        public int SpoilDay;
        /// <summary>Uses left (tools), 0 for other wares.</summary>
        public int Uses;
        /// <summary>Who is entitled to it (F0): a carried lot is its carrier's in M3; a ground lot is always ownerless.</summary>
        public Owner Owner;

        public bool Empty => Id == 0 || Count <= 0;
    }

    /// <summary>What kind of wild resource a source is.</summary>
    public enum SourceKind : byte { Berries = 1, Roots = 2, Fish = 3, Nightshade = 4, Wood = 5 }

    /// <summary>A wild food source or another renewable stock on a node (ECONOMY_DESIGN 3.4), with logistic regrowth.</summary>
    public sealed class ResourceSource
    {
        public int Id;
        public SourceKind Kind;
        public int Hex, Node;
        public int Stock, Capacity;
        public int RegrowPermille;
        /// <summary>Days an empty source has waited for recovery from a neighbour.</summary>
        public int EmptyDays;
        /// <summary>0 = open access, unmanaged (commons records come at M8).</summary>
        public int CommonsId;
    }

    /// <summary>
    /// A simple hut built by NPCs from logs (HOUSEHOLDS_AND_KINSHIP "Founded"; ECONOMY "Built"): a site until its logs and
    /// work are in, then a shelter with beds. Whoever contributed labour or materials gets a sleeping right while a bed is free.
    /// </summary>
    public sealed class Hut
    {
        public int Id;
        public Faction Faction;
        public int Node, Hex;
        public bool Built;
        public int LogsIn, LogsNeeded;
        public int Work, WorkNeeded;
        public int Beds;
        /// <summary>Sleeping rights: NPC ids, 0 = free bed.</summary>
        public int[] Rights;
        /// <summary>Contributors not yet holding a right (labour or a log), in order of first contribution, at most 8.</summary>
        public List<int> Contributors = new List<int>();
        public int FoundedBy;
        public long FoundedTick, BuiltTick;
        /// <summary>M4 (SHARED_CONTRACTS 5): where each right came from (<see cref="Households.HutRights"/> Built 1, Household 2, Invited 3), parallel to <see cref="Rights"/>; null in M3.</summary>
        [Newtonsoft.Json.JsonProperty(NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)] public byte[] RightSource;
        /// <summary>M4: children sleeping by their household's right (a child counts as half a bed: two per free bed); null in M3.</summary>
        [Newtonsoft.Json.JsonProperty(NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)] public List<int> Lodgers;

        public bool HasRight(int npc)
        {
            foreach (int r in Rights) if (r == npc) return true;
            if (Lodgers != null) foreach (int r in Lodgers) if (r == npc) return true;
            return false;
        }
        public int FreeBeds { get { int n = 0; foreach (int r in Rights) if (r == 0) n++; return n; } }
    }

    /// <summary>A lot lying on a node (dropped, set down to sleep, left by the dead): anyone who reaches it may pick it up.</summary>
    public sealed class GroundLot
    {
        public int Node;
        public ItemLot Lot;
    }

    /// <summary>Why goods entered the population's world (the ledger's reason codes, ECONOMY A1). 8 slots (F0); F1: 4 Miracle (D3), 5 Crafted; 6-7 reserved.</summary>
    /// <para>UN0 (contracts 23.4): the ledger has 16 slots; 6-9 keep contracts 22.3's industry meanings (unused here); 10 Collected
    /// (raw via a collection building), 11 Drawn (water into a container, UB), 12 Excreted (latrine waste); D30: 13 Carcass (a living animal that died, as its dead ware); 14-15 reserved.</para>
    public enum ProduceReason : byte { Founder = 0, Foraged = 1, HandGathered = 2, Placed = 3, Miracle = 4, Crafted = 5, Collected = 10, Drawn = 11, Excreted = 12, Carcass = 13 }
    /// <summary>Why goods left it. 8 slots (F0): <see cref="Buried"/> for M4 estates; F1: 5 Miracle (D3), 6 Treatment (C7), 7 Offering (D6). The ledger arrays stay 8 slots.</summary>
    /// <para>UN0 (contracts 23.4): 16 slots; 8 ProcessInput (22.3's meaning: a recipe input), 14 Drunk (UB), 15 Washed (UB); D30: 10 Died (a living animal lost; its carcass is produced as Carcass); 11-13 reserved.
    /// P2-2: 9 Poured (water that would leave a vessel onto the ground or past the vessels' capacity runs away).</para>
    public enum ConsumeReason : byte { Eaten = 0, Spoiled = 1, Built = 2, Wear = 3, Buried = 4, Miracle = 5, Treatment = 6, Offering = 7, ProcessInput = 8, Poured = 9, Died = 10, Drunk = 14, Washed = 15 }

    /// <summary>
    /// The one conservation ledger of personal goods (ECONOMY_DESIGN A1): for every ware,
    /// <c>Σ Produced − Σ Consumed = Σ (carry + ground + bins)</c> exactly, every reason counted (invariant C1). Stage 3 HQ stocks and walkers keep
    /// their own books until NPC labour replaces them (M6).
    /// </summary>
    public sealed class GoodsLedger
    {
        /// <summary>UN0 (contracts 23.4): 16 reasons each (8 before); the population hash adds reasons 8-15 only when non-zero.</summary>
        public const int ProduceReasons = 16, ConsumeReasons = 16;

        /// <summary>The reason slots of the F1 layout (0-7): the hash keeps them in their old order.</summary>
        public const int LegacyReasons = 8;
        public long[] Produced = new long[ProduceReasons * Wares.PersonalCount];
        public long[] Consumed = new long[ConsumeReasons * Wares.PersonalCount];

        public void Produce(ProduceReason r, Ware w, int n) { Produced[(int)r * Wares.PersonalCount + (int)w] += n; }
        public void Consume(ConsumeReason r, Ware w, int n) { Consumed[(int)r * Wares.PersonalCount + (int)w] += n; }

        public long ProducedOf(Ware w) { long s = 0; for (int r = 0; r < ProduceReasons; r++) s += Produced[r * Wares.PersonalCount + (int)w]; return s; }
        public long ConsumedOf(Ware w) { long s = 0; for (int r = 0; r < ConsumeReasons; r++) s += Consumed[r * Wares.PersonalCount + (int)w]; return s; }
        public long ProducedBy(ProduceReason r, Ware w) => Produced[(int)r * Wares.PersonalCount + (int)w];
        public long ConsumedBy(ConsumeReason r, Ware w) => Consumed[(int)r * Wares.PersonalCount + (int)w];
    }

    /// <summary>Counters of the population (tests and reports): decisions, refused intents, perception checks, deaths by cause.</summary>
    public sealed class PopulationStats
    {
        public long Decisions, IntentsRefused, NotPerceived, PerceptionChecks;
        public long Meals, Sleeps, HutsBuilt, LogsGathered, Foraged;
        public int[] DeathsByCause = new int[9];
        public int Founders, Deaths;
    }

    /// <summary>What an NPC is doing now: the running intent (verb and target), its progress and whether it is busy.</summary>
    public struct NpcAction
    {
        /// <summary>Learning verb (<see cref="Learning.Verb"/>), 0 = idle.</summary>
        public byte Verb;
        public Policy.IntentTarget TargetKind;
        public int TargetId;
        public int TargetNode;
        /// <summary>The NPC is busy (eating) until this tick and does not think.</summary>
        public long BusyUntil;
        /// <summary>Work progress in permille of one unit (foraging, gathering, eating).</summary>
        public int Progress;
        public bool Asleep;
        /// <summary>Asleep in a hut (the hut id), 0 = in the open.</summary>
        public int SleepHut;
        public long Since;
    }

    /// <summary>
    /// What an NPC spends a tick on (time allocation, for the person-day row): its current intent's purpose, Sleep while
    /// asleep, Idle with no intent. Walking to a target counts under the target's purpose (and in <see cref="Npc.DayWalkTicks"/>).
    /// </summary>
    public static class Activity
    {
        public const int Idle = 0, Eat = 1, Forage = 2, Sleep = 3, Rest = 4, Explore = 5, Gather = 6, Build = 7, Flee = 8, Carry = 9, Other = 10;
        /// <summary>F0 (NpcDay v2): caring for others (M4) and social acts (M5).</summary>
        public const int Care = 11, Social = 12;
        public const int Count = 13;
        public static readonly ReadOnlyArray<string> Names = new ReadOnlyArray<string>(
            "idle", "eat", "forage", "sleep", "rest", "explore", "gather", "build", "flee", "carry", "other", "care", "social");

        public static int Of(in NpcAction a)
        {
            if (a.Asleep) return Sleep;
            switch (a.Verb)
            {
                case 0: return Idle;
                case Learning.Verb.Eat: return Eat;
                case Learning.Verb.ForageAt: return Forage;
                case Learning.Verb.Sleep: return Sleep;
                case Learning.Verb.Rest: return Rest;
                case Learning.Verb.Explore: return Explore;
                case Learning.Verb.Gather: return Gather;
                case Learning.Verb.Build: return Build;
                case Learning.Verb.Flee: return Flee;
                case Learning.Verb.PickUp: case Learning.Verb.Drop: case Learning.Verb.Equip: case Learning.Verb.Haul: return Carry;
                default: return PopulationExtensions.ActivityOf(a.Verb);
            }
        }
    }

    /// <summary>The 12 personality traits (POPULATION_DESIGN "Personality"), -100..100, fixed at birth (random per founder until M4's genome).</summary>
    public static class Trait
    {
        public const int Aggression = 0, Boldness = 1, Patience = 2, Generosity = 3, Trustfulness = 4, Vengefulness = 5,
            Forgiveness = 6, Honesty = 7, Loyalty = 8, Conformity = 9, Industry = 10, KinWeight = 11;
        public const int Count = 12;
        public static readonly ReadOnlyArray<string> Names = new ReadOnlyArray<string>(
            "aggression", "boldness", "patience", "generosity", "trustfulness", "vengefulness", "forgiveness", "honesty", "loyalty", "conformity", "industry", "kin weight");
    }

    /// <summary>
    /// One person for life (POPULATION_DESIGN section 3, the M3 part): identity, body, drives (micro-permille, x1000),
    /// position and path on the node grid, personal carry, home hut, traits and learning parameters, the running action,
    /// its own random streams, and its mind. All public fields: saved and hashed.
    /// </summary>
    public sealed class Npc
    {
        public int Id;
        public Faction Faction;
        public bool Alive = true;
        /// <summary>F1.8 (contracts 4.1): a person (0) or a god's avatar body. Written to JSON and hashed only when not a person.</summary>
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Ignore)] public BodyKind Kind;
        /// <summary>F1.8: the GodId of an avatar body (0 for a person). Written and hashed only when non-zero.</summary>
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Ignore)] public int God;
        /// <summary>F1.8 (contracts 4.4, 20.3): ticks subtracted from calendar age for biological age (<see cref="Bodies.AgeTicks"/>; D7). Written and hashed only when non-zero.</summary>
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Ignore)] public long BioAgeOffset;
        public long BornTick, DiedTick;
        public DeathCause DeathCause;
        /// <summary>True for a founder of the scenario (no NpcBorn: M4 brings births).</summary>
        public bool Founder;
        /// <summary>Life stage (F0.4; written only by M4). <see cref="LifeStage.Adult"/> in M3.</summary>
        public LifeStage Stage;
        /// <summary>The household it belongs to (F0.4; written only by M4), 0 for none.</summary>
        public int Household;
        /// <summary>M4's part (sex, parents, genome, phenotype, growth, pregnancy, illness, displays); null for an NPC M4 did not make.</summary>
        [Newtonsoft.Json.JsonProperty(NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)] public Households.NpcLife Life;

        // ---- position ----
        public int Node;
        public int[] Path;
        public int PathIdx;
        public int PathGoal = -1;
        public int StepTicks;

        // ---- body and drives (micro: 0..1,000,000) ----
        public int Health = 1000000, Nutrition = 800000, Injury;
        public int[] Drives = new int[Drive.Count];
        /// <summary>The drives when reward was last settled (micro): drive relief and rise are paid on the change since then.</summary>
        public int[] RewardSnap = new int[Drive.Count];
        /// <summary>Pain added by events (a toxic meal), decaying; pain = max(injury, this).</summary>
        public int PainExtra;

        // ---- goods ----
        public ItemLot[] Carry;
        public int HomeHut;
        /// <summary>The hut site it is building, 0 for none.</summary>
        public int SiteHut;
        /// <summary>Units of each food eaten today (the variety rule): berries, roots, fish, nightshade.</summary>
        public int[] EatenToday = new int[4];
        public int EatenDay = -1;

        // ---- nature ----
        public int[] Traits = new int[Trait.Count];
        public int LearnRate = 1000, ForgetRate = 1000, Curiosity = 1000;
        public InstinctSet Instincts = InstinctSet.Default;
        /// <summary>The <c>INpcPolicy</c> registry name driving it.</summary>
        public string Policy = Policies.Associative;

        // ---- now ----
        public NpcAction Action;
        public long LastThinkTick = -1;

        // ---- today (the person-day row, reset at day start) ----
        /// <summary>Ticks spent per <see cref="Activity"/> today.</summary>
        public int[] DayTicks = new int[Activity.Count];
        /// <summary>Ticks spent walking today (any purpose), food units eaten, and the summed drive levels (permille x ticks) for the day's means.</summary>
        public int DayWalkTicks, DayMeals;
        public int[] DayDriveSum = new int[Drive.Count];

        // ---- streams (keyed: npc id, then purpose) ----
        public Rng RngPolicy, RngWork, RngLearn;

        public NpcMind Mind;

        /// <summary>D28 WP2 batch 3 (W3-5, opt-in): true once the dead body's working state was released (a tombstone: see
        /// <c>PopulationModule.ReleaseDead</c>). Written to JSON and hashed only when true, so a run without release is unchanged.</summary>
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Ignore)] public bool Released;

        public int DriveOf(int d) => Drives[d] / 1000;
        public int HealthPermille => Health / 1000;
        public int NutritionPermille => Nutrition / 1000;

        public LearnTraits LearnTraits => new LearnTraits
        {
            LearnRate = LearnRate, ForgetRate = ForgetRate, Curiosity = Curiosity, Patience = Traits[Trait.Patience], AlphaShift = 2,
        };
    }

    /// <summary>The policy names of the civilian level.</summary>
    public static class Policies
    {
        public const string Associative = "AssociativeNpcPolicy";
    }

    /// <summary>
    /// The population module's state (conventions §5): every NPC ever made (sorted by id; the dead keep their record
    /// without a mind), the wild sources, huts, lots on the ground, the hand-gathering state of dice piles, the goods
    /// ledger and counters. Ids of every kind are monotonic and never reused.
    /// </summary>
    public sealed class PopulationState
    {
        public List<Npc> Npcs = new List<Npc>();
        public int NextNpcId = 1, NextLotId = 1, NextHutId = 1, NextSourceId = 1;
        public List<ResourceSource> Sources = new List<ResourceSource>();
        public List<Hut> Huts = new List<Hut>();
        public List<GroundLot> Lots = new List<GroundLot>();
        /// <summary>Bins of lots (household stores, estates; F0), sorted by id. Created and removed only by <see cref="Goods"/>.</summary>
        public List<LotBin> Bins = new List<LotBin>();
        public int NextBinId = 1;
        /// <summary>M4: the true pedigree of everyone ever born or arrived (sorted by id; telemetry and tests only, G4.2); null in M3.</summary>
        [Newtonsoft.Json.JsonProperty(NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)] public List<Genetics.PedigreeRecord> Pedigree;
        /// <summary>Per hex: logs left in the pile an NPC opened by hand (a dice pile holds 4 units, ECONOMY 4.2).</summary>
        public int[] OpenPileUnits;
        public GoodsLedger Ledger = new GoodsLedger();
        public PopulationStats Stats = new PopulationStats();
        /// <summary>The last day whose day-start work (spoiling, regrowth) ran.</summary>
        public long DayDone = -1;
        /// <summary>True once the founders' NpcSpawned events went out (on the first population tick).</summary>
        public bool FoundersAnnounced;
        /// <summary>Set when sources, huts or lots change, so the system's spatial index is rebuilt (a cache flag, not state).</summary>
        [Newtonsoft.Json.JsonIgnore] public bool IndexDirty = true;
        /// <summary>The learning sink <see cref="Goods"/> books spoilage through (a cache, not state).</summary>
        [Newtonsoft.Json.JsonIgnore] public EventLearningSink GoodsSink = new EventLearningSink();

        // ---------------- D28 WP2 batch 2 (W3-1): the living roster (a cache: private, so never saved or hashed) ----------------
        private List<Npc> _living, _livingOf;
        /// <summary>A reusable scratch list (Messages' hearers near a speaker); internal, so never saved or hashed.</summary>
        internal List<Npc> NearScratch;
        private int _livingSeen;
        private bool _livingDead;

        /// <summary>
        /// D28 WP2 (W3-1): the bodies alive at the last compaction plus every one made since, in ascending id order. This is a
        /// subsequence of <see cref="Npcs"/> that holds every living body. Deaths only flag it (<see cref="LivingDied"/>), and the
        /// dead are dropped by <see cref="CompactLiving"/> at the start of the population tick, never during a loop. A loop over
        /// it visits the living in the same order as a loop over <see cref="Npcs"/>, as long as the loop keeps its own alive
        /// check, which every converted loop had already. Births are inserted where <see cref="Npcs"/> inserts them
        /// (<see cref="LivingAdded"/>), so a loop that reads the count live sees them exactly as before. Rebuilt from
        /// <see cref="Npcs"/> after a load or any change made outside <c>PopulationModule.Spawn</c>.
        /// </summary>
        public List<Npc> Living
        {
            get
            {
                if (_living == null || !ReferenceEquals(_livingOf, Npcs) || _livingSeen != Npcs.Count) RebuildLiving();
                if (LivingCheck) CheckLiving();
                return _living;
            }
        }

        /// <summary>D28 WP2 cross-check (a property: not state): every <see cref="Living"/> read verifies the roster against
        /// <see cref="Npcs"/> and throws on a difference.</summary>
        public bool LivingCheck { get; set; }

        private void RebuildLiving()
        {
            var l = new List<Npc>(Npcs.Count);
            foreach (var n in Npcs) if (n.Alive) l.Add(n);
            _living = l; _livingOf = Npcs; _livingSeen = Npcs.Count; _livingDead = false;
        }

        /// <summary>Called by <c>PopulationModule.Spawn</c> right after it inserted <paramref name="npc"/> into <see cref="Npcs"/>.</summary>
        internal void LivingAdded(Npc npc)
        {
            if (_living == null || !ReferenceEquals(_livingOf, Npcs) || _livingSeen != Npcs.Count - 1) return; // rebuilt at the next read
            int at = _living.Count;
            while (at > 0 && _living[at - 1].Id > npc.Id) at--;
            _living.Insert(at, npc);
            _livingSeen = Npcs.Count;
        }

        /// <summary>Called by <c>PopulationModule.Kill</c>: the roster holds a dead body until the next compaction.</summary>
        internal void LivingDied() { _livingDead = true; }

        /// <summary>D28 batch 3: bumped by every write of a body's node (a cache key of <see cref="Buckets"/>; internal: never saved or hashed).</summary>
        internal int BodyMoves;

        /// <summary>Every write of a body's <see cref="Npc.Node"/> calls this (after the write).</summary>
        public void BodyMoved() { unchecked { BodyMoves++; } }

        private BodyBuckets _buckets;
        /// <summary>D28 batch 3: the living persons by node (a cache).</summary>
        public BodyBuckets Buckets => _buckets ?? (_buckets = new BodyBuckets());

        /// <summary>D28 batch 3: the ids of the people who died since the motor's last tick (a cache: private; null until the motor's
        /// first tick after a create or load, which then scans every record).</summary>
        private List<int> _motorDeaths;

        /// <summary>Called by <c>PopulationModule.Kill</c>.</summary>
        internal void MotorDeathNoted(int id) { _motorDeaths?.Add(id); }

        /// <summary>The deaths since the last call (ids in death order), or null when they are not known (the first call after a
        /// create or load: the caller then scans every record). Deaths from now on are collected for the next call.</summary>
        public List<int> TakeMotorDeaths(List<int> recycle)
        {
            var d = _motorDeaths;
            if (recycle != null) recycle.Clear();
            _motorDeaths = recycle ?? new List<int>();
            return d;
        }

        // ---------------- D28 WP2 batch 3 (W3-5): release of the dead (opt-in; run configuration, never saved or hashed) ----------------

        /// <summary>
        /// D28 W3-5: ticks after its death at which a dead person's working state is released (0 = never, the default). A run option
        /// (<c>--release-dead</c>), not tuning and not state: a property, so never saved or hashed; the runner sets it again on resume.
        /// At least one day (<see cref="PopulationModule.ReleaseDead"/> refuses less), so the lineage record written when the death
        /// event is drained still reads the whole person.
        /// </summary>
        public long ReleaseDeadAfterTicks { get; set; }

        /// <summary>The dead not yet released, in death order (a cache: private; rebuilt from <see cref="Npcs"/> after a load).</summary>
        private List<Npc> _toRelease;
        private int _toReleaseHead;
        private List<Npc> _toReleaseOf;

        /// <summary>Called by <c>PopulationModule.Kill</c> (only while release is on).</summary>
        internal void ReleaseQueued(Npc npc)
        {
            if (_toRelease == null || !ReferenceEquals(_toReleaseOf, Npcs)) return; // rebuilt at the next use
            _toRelease.Add(npc);
        }

        /// <summary>The queue of the dead awaiting release, rebuilt (death tick, then id order) when missing.</summary>
        internal List<Npc> ReleaseQueue(out int head)
        {
            if (_toRelease == null || !ReferenceEquals(_toReleaseOf, Npcs))
            {
                var l = new List<Npc>();
                foreach (var n in Npcs) if (!n.Alive && !n.Released) l.Add(n);
                // insertion sort by death tick (stable: id order among equal ticks); deaths arrive in tick order, so this is near-linear
                for (int i = 1; i < l.Count; i++) { var x = l[i]; int j = i; while (j > 0 && l[j - 1].DiedTick > x.DiedTick) { l[j] = l[j - 1]; j--; } l[j] = x; }
                _toRelease = l; _toReleaseHead = 0; _toReleaseOf = Npcs;
            }
            head = _toReleaseHead;
            return _toRelease;
        }

        internal void ReleaseAdvance(int head)
        {
            _toReleaseHead = head;
            if (_toReleaseHead > 1024 && _toReleaseHead * 2 > _toRelease.Count) { _toRelease.RemoveRange(0, _toReleaseHead); _toReleaseHead = 0; }
        }

        /// <summary>
        /// D28 W3-5: the ids whose per-person records the live hash leaves out (sorted ascending; null = none). Set only for the
        /// duration of <c>GodSim.LiveHash</c>; a property, so never saved or hashed.
        /// </summary>
        public int[] HashOmit { get; set; }

        /// <summary>Whether the hash in progress leaves out person <paramref name="id"/> (<see cref="HashOmit"/>).</summary>
        public bool Omitted(int id) => HashOmit != null && System.Array.BinarySearch(HashOmit, id) >= 0;

        /// <summary>Drops the dead from the roster. Only called where no loop over it is running (the start of the population tick).</summary>
        public void CompactLiving()
        {
            if (_living == null || !_livingDead || !ReferenceEquals(_livingOf, Npcs) || _livingSeen != Npcs.Count) return;
            int k = 0;
            for (int i = 0; i < _living.Count; i++) if (_living[i].Alive) _living[k++] = _living[i];
            _living.RemoveRange(k, _living.Count - k);
            _livingDead = false;
        }

        private void CheckLiving()
        {
            int j = 0;
            Npc prev = null;
            foreach (var n in Npcs)
            {
                if (j < _living.Count && ReferenceEquals(_living[j], n)) { prev = n; j++; continue; }
                if (n.Alive) throw new System.InvalidOperationException("D28 living roster: npc " + n.Id + " is alive but not in the roster (after " + (prev?.Id ?? 0) + ")");
            }
            if (j != _living.Count) throw new System.InvalidOperationException("D28 living roster: entry " + j + " (npc " + _living[j].Id + ") is not in Npcs order");
        }

        public Npc Find(int id)
        {
            int lo = 0, hi = Npcs.Count - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1;
                int v = Npcs[mid].Id;
                if (v == id) return Npcs[mid];
                if (v < id) lo = mid + 1; else hi = mid - 1;
            }
            return null;
        }

        public Hut HutById(int id) { foreach (var h in Huts) if (h.Id == id) return h; return null; }
        public ResourceSource SourceById(int id) { foreach (var s in Sources) if (s.Id == id) return s; return null; }

        /// <summary>The living persons. D28 batch 3: counted over the living roster, which holds every living body (the same count).</summary>
        public int AliveCount { get { int n = 0; foreach (var p in Living) if (Bodies.IsLivingPerson(p)) n++; return n; } }

        public int AliveOf(Faction f) { int n = 0; foreach (var p in Npcs) if (Bodies.IsLivingPerson(p) && p.Faction == f) n++; return n; }
    }
}
