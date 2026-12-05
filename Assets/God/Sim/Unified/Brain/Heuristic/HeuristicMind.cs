using System.Collections.Generic;

namespace God.Sim.Unified
{
    /// <summary>
    /// D14.3: one person's personality parameters (permille, 0-1000), seeded deterministically per person from its inherited
    /// temperament (the 12 traits in its own Obs v1 body group) mixed with a keyed draw. They only weight utilities; there is no
    /// strategy label, profession or role anywhere.
    /// </summary>
    public struct HeuristicPersonality
    {
        public int Aggression, RiskAversion, Reciprocity, Forgiveness, Sociability, Curiosity, Nurturing, Patience, Trust;
        /// <summary>Resource preference: a liking (permille) for each raw ware, in the catalogue's raw-ware order.</summary>
        public int[] Preference;

        public static HeuristicPersonality Seed(short[] obs, Rng draw, List<God.Sim.Ware> rawWares) => Seed(obs, draw, rawWares, default);

        /// <summary>D18.6: the seeded personality under experiment options (<see cref="PersonalityOptions"/>; the default changes nothing
        /// and draws nothing extra).</summary>
        public static HeuristicPersonality Seed(short[] obs, Rng draw, List<God.Sim.Ware> rawWares, in PersonalityOptions opt)
        {
            int ot = ObsSchema.OffsetOf("traits");
            int T(int k) { int v = obs[ot + k]; return v < 0 ? 0 : v > 1000 ? 1000 : v; }
            int Mix(int trait) { int v = (trait * 600 + draw.NextInt(1001) * 400) / 1000; return v < 0 ? 0 : v > 1000 ? 1000 : v; }
            var p = new HeuristicPersonality
            {
                Aggression = Mix(T(God.Sim.Population.Trait.Aggression)),
                RiskAversion = Mix(1000 - T(God.Sim.Population.Trait.Boldness)),
                Reciprocity = Mix((T(God.Sim.Population.Trait.Generosity) + T(God.Sim.Population.Trait.Honesty)) / 2),
                Forgiveness = Mix(T(God.Sim.Population.Trait.Forgiveness)),
                Sociability = Mix((T(God.Sim.Population.Trait.Loyalty) + T(God.Sim.Population.Trait.Conformity)) / 2),
                Curiosity = Mix(1000 - T(God.Sim.Population.Trait.Conformity)),
                Nurturing = Mix(T(God.Sim.Population.Trait.KinWeight)),
                Patience = Mix(T(God.Sim.Population.Trait.Patience)),
                Trust = Mix(T(God.Sim.Population.Trait.Trustfulness)),
            };
            if (opt.Archetypes == 1)
            {
                // EXPERIMENT-ONLY (D18.6/D18.7, the 29 Nov sensitivity arm): hawk / dove / retaliator archetypes by one keyed draw;
                // risk aversion 100 / 900 / 500 tags them. Never a default and never a role: it only sets the utility weights.
                int k = draw.NextInt(3);
                if (k == 0) { p.Aggression = 900; p.RiskAversion = 100; p.Forgiveness = 500; p.Reciprocity = 300; }
                else if (k == 1) { p.Aggression = 100; p.RiskAversion = 900; p.Forgiveness = 900; p.Reciprocity = 700; }
                else { p.Aggression = 300; p.RiskAversion = 500; p.Forgiveness = 100; p.Reciprocity = 900; }
            }
            if (!opt.IsDefault) opt.Apply(ref p);
            int n = rawWares.Count;
            p.Preference = new int[n];
            int industry = T(God.Sim.Population.Trait.Industry);
            for (int i = 0; i < n; i++) p.Preference[i] = draw.NextInt(1001) * (500 + industry) / 1500;
            return p;
        }

        public int PreferenceOf(God.Sim.Ware w, List<God.Sim.Ware> rawWares)
        {
            int i = rawWares.IndexOf(w);
            return i < 0 || Preference == null ? 0 : Preference[i];
        }
    }

    /// <summary>
    /// D18.6 experiment options for the seeded personality, set by the experiment runner as plain parameters (never read from the
    /// environment). The default (all zero) leaves <see cref="HeuristicPersonality.Seed(short[], Rng, List{God.Sim.Ware}, in PersonalityOptions)"/>
    /// byte-identical. <see cref="Archetypes"/> 1 is the experiment-only hawk/dove/retaliator mix (D18.7: never a default). Offsets
    /// (permille points) are added to every person's value; <see cref="SpreadPermille"/> (0 = unchanged) scales each value's distance
    /// from 500 first. Results are clamped to 0-1000.
    /// </summary>
    public struct PersonalityOptions
    {
        public int Archetypes, SpreadPermille;
        public int Aggression, RiskAversion, Reciprocity, Forgiveness, Sociability, Curiosity, Nurturing, Patience, Trust;

        public bool IsDefault => Archetypes == 0 && (SpreadPermille == 0 || SpreadPermille == 1000) && Aggression == 0 && RiskAversion == 0 && Reciprocity == 0
            && Forgiveness == 0 && Sociability == 0 && Curiosity == 0 && Nurturing == 0 && Patience == 0 && Trust == 0;

        public void Apply(ref HeuristicPersonality p)
        {
            int sp = SpreadPermille;
            int F(int v, int off) { if (sp > 0) v = 500 + (v - 500) * sp / 1000; v += off; return v < 0 ? 0 : v > 1000 ? 1000 : v; }
            p.Aggression = F(p.Aggression, Aggression); p.RiskAversion = F(p.RiskAversion, RiskAversion); p.Reciprocity = F(p.Reciprocity, Reciprocity);
            p.Forgiveness = F(p.Forgiveness, Forgiveness); p.Sociability = F(p.Sociability, Sociability); p.Curiosity = F(p.Curiosity, Curiosity);
            p.Nurturing = F(p.Nurturing, Nurturing); p.Patience = F(p.Patience, Patience); p.Trust = F(p.Trust, Trust);
        }

        /// <summary>Sets one named offset (aggression, riskaversion, reciprocity, forgiveness, sociability, curiosity, nurturing, patience, trust); false when unknown.</summary>
        public bool SetOffset(string name, int v)
        {
            switch (name)
            {
                case "aggression": Aggression = v; return true;
                case "riskaversion": case "risk": RiskAversion = v; return true;
                case "reciprocity": Reciprocity = v; return true;
                case "forgiveness": Forgiveness = v; return true;
                case "sociability": Sociability = v; return true;
                case "curiosity": Curiosity = v; return true;
                case "nurturing": Nurturing = v; return true;
                case "patience": Patience = v; return true;
                case "trust": Trust = v; return true;
                default: return false;
            }
        }
    }

    /// <summary>A place the person itself saw: what (kind, catalogue class), where, when; refusals it met there.</summary>
    public struct HMemory
    {
        public TargetKind Kind;
        public int Id, Node, Class;
        public long Seen;
        /// <summary>S2: a store last seen from within reach held goods (the percept's StoreHolds bit; true until seen empty).</summary>
        public bool Empty;
        /// <summary>S2b / R95 (d): the wares it last saw in this store from within reach (its own sight only; nothing is shared) and when.
        /// The belief decays: it is trusted for <c>HeuristicPolicy.StoreBeliefTicks</c> after <see cref="ShowSeen"/>.</summary>
        public God.Sim.Ware Show0, Show1, Show2;
        public long ShowSeen;
        /// <summary>Until this tick the person avoids it (a refusal it met: full, blocked, gone, out of stock ...).</summary>
        public long AvoidUntil;
        public byte LastRefusal;
        /// <summary>S4: the person who told it of this place before it saw it (0 = found by itself).</summary>
        public int Told;
        /// <summary>D20: the visible affiliation of a building or site seen (faction + 1; 0 none). Seen, never looked up.</summary>
        public int Fac;
    }

    /// <summary>D26.3: one construction site as last seen: id, node, when, labour left, and up to 4 required wares with the units still
    /// outstanding then.</summary>
    public struct HSiteSeen
    {
        public int Site, Node, LabourLeft;
        public long Tick;
        public God.Sim.Ware W0, W1, W2, W3;
        public short O0, O1, O2, O3;

        /// <summary>Units of <paramref name="w"/> it saw outstanding; -1 when the site did not require it.</summary>
        public int Outstanding(God.Sim.Ware w)
        {
            if (w == God.Sim.Ware.None) return -1;
            int n = -1;
            if (W0 == w) n = (n < 0 ? 0 : n) + O0;
            if (W1 == w) n = (n < 0 ? 0 : n) + O1;
            if (W2 == w) n = (n < 0 ? 0 : n) + O2;
            if (W3 == w) n = (n < 0 ? 0 : n) + O3;
            return n;
        }

        public void AddTo(ref StateHasher h)
        {
            h.Add(Site); h.Add(Node); h.Add(LabourLeft); h.Add(Tick);
            h.Add((int)W0 | ((int)W1 << 16)); h.Add((int)W2 | ((int)W3 << 16)); h.Add(O0 | (O1 << 16)); h.Add(O2 | (O3 << 16));
        }
    }

    /// <summary>S4: a place it was told of (a belief with a source; it may be stale or wrong, and it decays): what kind of thing (catalogue
    /// class as the percept shows it, and the ware it holds or yields), where, who told it, when.</summary>
    public struct HTold
    {
        public int Node, Class, From;
        public God.Sim.Ware Ware;
        public long Tick;
    }

    /// <summary>S4: one exchange it is part of (D9.5: an offer, an answer, separate hand-overs; nothing enforced). Role 1: it offered
    /// (it gives <see cref="Give"/> and hopes for <see cref="Get"/>); role 2: it was offered (it may receive Give and owes Get if it
    /// accepted or promised). Stage: 0 offered / heard, 1 accepted (held out at once), 2 promised (to bring later), 3 refused or void.</summary>
    public struct HDeal
    {
        public uint Corr;
        public int Partner, PartnerNode;
        public byte Role, Stage;
        public God.Sim.Ware Give, Get;
        public int GiveHad;
        public bool Received, Delivered, Accused, WasPromised;
        public long Since, Deadline;
    }

    /// <summary>The intention kinds a person can hold (chosen by utility; never a role).</summary>
    public enum HGoal : byte { None = 0, Relieve = 1, StockFood = 2, Build = 3, Collect = 4, Explore = 5, Rest = 6, Strike = 7, TakeStore = 8, TakeCarry = 9, Retreat = 10, Make = 11, Upgrade = 12, Accompany = 13, Care = 14,
        /// <summary>S4: tell or teach a person near; go and see a told place; offer, answer or complete an exchange; keep a promise; share food.</summary>
        Tell = 15, Visit = 16, Trade = 17, Fulfil = 18, Share = 19,
        /// <summary>S5: build a new place to sleep (housing pressure); defend a person attacked near; settle a dispute over a contested good.</summary>
        House = 20, Defend = 21, Dispute = 22,
        /// <summary>S6: move away from crowding and build a roof at a new place.</summary>
        Found = 23,
        /// <summary>R132 (D27.5): plant (lay out a seed, then plant), tend or harvest at a known field (arg: 0 plant, 1 lay out, 2 harvest, 3 tend).</summary>
        Crop = 24 }

    /// <summary>The step kinds the backward planner ends in (each executed through the 12 primitive controls only).</summary>
    public enum HStep : byte { None = 0, UseEntity = 1, UseSelf = 2, Place = 3, Sleep = 4, Explore = 5, Wait = 6, Drop = 7, Take = 8, Retreat = 9, Follow = 10, Gesture = 11 }

    /// <summary>One concrete next step: what to do, on which remembered entity or node, with which hand and row.</summary>
    public struct HPlanStep
    {
        public HStep Kind;
        /// <summary>Memory index of the entity (UseEntity), the node (Place, Explore).</summary>
        public int Mem, Node;
        public TargetKind TargetKind;
        public int TargetId;
        [Newtonsoft.Json.JsonConverter(typeof(CatalogueRefConverter))] public InteractionDef Row;
        /// <summary>The carried ware used as the source (None = empty hand).</summary>
        public God.Sim.Ware Source;
        /// <summary>S2: units for a TAKE or DROP (0 = the whole lot).</summary>
        public int Count;
        public ushort Design;
        public EffectKind Effect;
        /// <summary>Estimated ticks (travel + work) and the chain depth that produced it.</summary>
        public int Cost, Depth;
        public string Why;
        /// <summary>S4: a gesture step: the act, both referents (named directly: a remote place, a design, a carried lot), quantity and correlation id.</summary>
        public byte Act;
        public Referent R1, R2;
        public short Quantity;
        public uint Corr;
    }

    /// <summary>S2: the subgoal kinds of the goal stack.</summary>
    public enum HFrameKind : byte { None = 0, Make = 1, Obtain = 2, Build = 3, Upgrade = 4, Install = 5,
        /// <summary>D28 slice 1 (GrowFrame): lay out each input of a crop at a field (fetched as any input), then plant.</summary>
        Grow = 6 }

    /// <summary>
    /// S2 (D16.5): one persistent subgoal: make a ware by a recipe at a station, obtain a ware, build a design, upgrade a building to
    /// a level, install a furnishing. The frame keeps what the person did for it (inputs laid out, labour found complete, materials
    /// found not needed), so the intention survives interruptions and is re-planned from its own memory, never from the world.
    /// </summary>
    public struct HFrame
    {
        public HFrameKind Kind;
        public God.Sim.Ware Ware;
        public int Count;
        public ushort Design;
        [Newtonsoft.Json.JsonConverter(typeof(CatalogueRefConverter))] public RecipeDef Recipe;
        /// <summary>The station or the building to upgrade (entity id), 0 none yet; the level an upgrade makes.</summary>
        public int Building, Level;
        /// <summary>Make: units laid out per recipe input (index 0-3); Build/Upgrade: material indexes found not needed (bits).</summary>
        public int Fed0, Fed1, Fed2, Fed3, Unneeded;
        /// <summary>Make: the recipe ran (its output waits); Build/Upgrade: labour found complete; the site was placed; clear the station first.</summary>
        public bool Worked, LabourDone, Placed, Clear;
        /// <summary>S2b: a TAKE for this frame was refused NoRoom: free the hands before the next take.</summary>
        public bool HandsFull;
        /// <summary>E1b: Make: a leftover taken off the bench, to be put away next.</summary>
        public God.Sim.Ware Cleared;
        /// <summary>D19 WP3 (c): Make: a joint output or a cleared output taken along, to be stored or set down next; the recipe was
        /// refused Full (clear the output bin before working again); the joint outputs were taken once.</summary>
        public God.Sim.Ware Haul;
        public bool ClearOut, Hauled;
        public long Since;
        public int Steps;

        public int Fed(int i) => i == 0 ? Fed0 : i == 1 ? Fed1 : i == 2 ? Fed2 : Fed3;
        public void AddFed(int i, int n) { if (i == 0) Fed0 += n; else if (i == 1) Fed1 += n; else if (i == 2) Fed2 += n; else Fed3 += n; }
        public void ResetFed() { Fed0 = Fed1 = Fed2 = Fed3 = 0; }
    }

    /// <summary>
    /// D14.3: the heuristic brain's own mind for one person: personality, its own memory of places and terrain (from what it
    /// perceived), its learned need rates, its current intention and plan, and its refusal memory. Nothing in it was copied from
    /// another person or read from the world: it is built only from the person's percepts and its own results.
    /// <para>S3 / D16.8: game state (<see cref="UnifiedState.HMinds"/>): saved, loaded and hashed with the world (<see cref="AddTo"/>).</para>
    /// </summary>
    public sealed class HeuristicMind
    {
        public const int MemoryCap = 192; // S2: 128 -> 192 (a growing economic web: stores, stations, sites)
        public int Id;
        public HeuristicPersonality P;
        public readonly List<HMemory> Memory = new List<HMemory>();
        /// <summary>Terrain + 1 of each lattice node as seen in the six-cell ring (0 = seen, no land; -1 unknown); passable as seen.</summary>
        // D28 WP2 batch 2 (W3-2): sparse per-node maps (NodeMap; defaults -1, 0, 0). They read and write like the arrays they
        // replaced, are saved in the same JSON shape and hashed node by node as before.
        [Newtonsoft.Json.JsonConverter(typeof(NodeMapConverter))] public NodeMap<sbyte> Terrain;
        [Newtonsoft.Json.JsonConverter(typeof(NodeMapConverter))] public NodeMap<byte> Passable; // 0 unknown, 1 passable, 2 impassable
        [Newtonsoft.Json.JsonConverter(typeof(NodeMapConverter))] public NodeMap<long> Visited;
        /// <summary>D28 WP2 cross-check (not state: a property, so never saved or hashed): <see cref="AddTo"/> also walks the maps
        /// node by node as before and throws <see cref="MemoMismatchException"/> when the fast hash differs.</summary>
        public bool HashCheck { get; set; }

        /// <summary>Fresh maps for a lattice of <paramref name="count"/> nodes: terrain unknown (-1), passable unknown (0), never visited (0).</summary>
        public void NewMaps(int count)
        {
            Terrain = new NodeMap<sbyte>(count, -1); Passable = new NodeMap<byte>(count, 0); Visited = new NodeMap<long>(count, 0);
        }
        // ---- need rates learned from its own body (pressure points per 1000 ticks, rising only) ----
        public readonly int[] Rate = new int[NeedChannels.Count];
        public readonly short[] LastNeeds = new short[NeedChannels.Count];
        public long LastTick = -1;
        // ---- intention ----
        public HGoal Goal;
        public int GoalArg;     // channel, ware or design
        public int GoalAnchor;  // memory index / node anchor (-1)
        public long GoalSince;
        public int GoalScore;
        public HPlanStep Step;
        // ---- navigation ----
        public readonly List<int> Path = new List<int>();
        public int PathGoal = -1;
        public int ExploreNode = -1;
        public long ExploreSince;
        // ---- the previous submission (judged at the next decision) ----
        public Prim LastControl;
        public TargetKind LastTargetKind;
        public int LastTargetId, LastMem = -1, LastNodeTried = -1;
        public ushort LastDesign;
        public EffectKind LastEffect;
        public int LastStepNode = -1;
        // ---- what it learned about the world's physics from its own attempts ----
        public readonly HashSet<int> BadPlacement = new HashSet<int>();
        /// <summary>The raw wares this person ever collected (novelty for curiosity) and counts by intention (activity variation).</summary>
        public readonly int[] CollectedOf = new int[64];
        public readonly int[] GoalDecisions = new int[25];
        // ---- S2 (D16.5): persistent subgoals: a goal stack that survives decisions and interruptions ----
        public readonly List<HFrame> Stack = new List<HFrame>();
        /// <summary>The goal (kind, arg) the stack serves; it is kept while other intentions interrupt it.</summary>
        public HGoal StackGoal; public int StackArg;
        /// <summary>The stack frame whose step was submitted last (-1 none), the ware used as its source, and that ware's count then.</summary>
        public int LastFrame = -1; public God.Sim.Ware LastSource; public int LastSourceCount;
        [Newtonsoft.Json.JsonConverter(typeof(CatalogueRefConverter))] public InteractionDef LastRow;
        /// <summary>Accepted uses of rows a tool would shorten, by the tool's ware (the value of making that tool).</summary>
        public readonly Dictionary<int, int> ToolableUses = new Dictionary<int, int>();
        /// <summary>D30 (reference policy): the tick of its first use counted in <see cref="ToolableUses"/> (-1: none; its rate of use).</summary>
        public long ToolSince = -1;
        /// <summary>What it believes of buildings: their level (from upgrades it saw placed), and until when one has no fixture room.</summary>
        public readonly Dictionary<int, int> LevelBelief = new Dictionary<int, int>();
        public readonly Dictionary<int, long> NoFixtureRoom = new Dictionary<int, long>();
        /// <summary>Per ware: until when making it is given up (a plan failed); per <see cref="StoreKey"/> (store id, ware): until when a take there did not give the ware.</summary>
        public readonly Dictionary<int, long> MakeGaveUp = new Dictionary<int, long>();
        /// <summary>D28 batch 3 (<c>ChainOdds</c>): food intentions it started and completed, by key (a made food's ware, -1 growing); hashed only when non-empty.</summary>
        public readonly Dictionary<int, int> ChainTried = new Dictionary<int, int>(), ChainDone = new Dictionary<int, int>();
        /// <summary>D28 batch 3 (<c>FieldBinTake</c>): fields whose harvest it saw refused Full (the output bin holds untaken outputs), and when; hashed only when non-empty.</summary>
        public readonly Dictionary<int, long> FieldFull = new Dictionary<int, long>();
        /// <summary>D28 batch 3 (DepositFood): raw nodes whose collection was refused for want of food, by id (tick refused).</summary>
        public readonly Dictionary<int, long> DepositHungry = new Dictionary<int, long>();
        /// <summary>R132 (D27.5): its own crop beliefs per field building id * 4 + k: 0 seed laid out (tick), 1 next tend try, 2 believed ripe at, 3 next plant try.</summary>
        public readonly Dictionary<int, long> Crop = new Dictionary<int, long>();
        public readonly Dictionary<long, long> TakeMiss = new Dictionary<long, long>();
        /// <summary>S2b: per station id, when it last found someone else's inputs on the bench and went elsewhere.</summary>
        public readonly Dictionary<int, long> BenchAvoided = new Dictionary<int, long>();
        /// <summary>P5: grudges (person id -> weight 0..1000) from blows this body felt, fading with forgiveness; hostility to outsiders (non-kin) in general.</summary>
        public readonly Dictionary<int, int> Grudge = new Dictionary<int, int>();
        public int OutsiderHostility;
        /// <summary>P5: buildings this person deposited into (its own stores, as it knows them).</summary>
        public readonly HashSet<int> MyStores = new HashSet<int>();
        public int Refusals;
        /// <summary>Per design: decisions spent searching for a site without finding one, and until when it gave the design up (not worthwhile now).</summary>
        public readonly Dictionary<int, int> SiteSearch = new Dictionary<int, int>();
        public readonly Dictionary<int, long> GaveUpUntil = new Dictionary<int, long>();

        // ---- S3: people it knows by sight (familiarity points from time spent near them) and the one it keeps company with ----
        public readonly Dictionary<int, int> Familiar = new Dictionary<int, int>();
        /// <summary>The person it keeps company with (0 none), where and when it last saw that person.</summary>
        public int Bond, BondNode = -1;
        public long BondSeen;
        /// <summary>An infant it saw (id, node, when) that it may care for: crying, its own or kin; 0 none.</summary>
        public int Ward, WardNode = -1;
        public long WardSeen;
        public bool WardCrying, WardMine;

        public const int FamiliarCap = 12;

        // ---- S4: communication, exchange, promises, sharing ----
        /// <summary>Places it was told of (beliefs with a source, decaying), and the newest heard message it has read.</summary>
        public readonly List<HTold> Told = new List<HTold>();
        public int LastHeard;
        /// <summary>When it last told each person something, and its rotation over what it can tell.</summary>
        public readonly Dictionary<int, long> ToldTo = new Dictionary<int, long>();
        public int TellNext;
        /// <summary>Its own trust in people from its dealings with them (-1000..1000) and the promises they broke to it.</summary>
        public readonly Dictionary<int, int> Trust = new Dictionary<int, int>();
        public readonly Dictionary<int, int> Broken = new Dictionary<int, int>();
        /// <summary>The exchanges it is part of, a sequence for its correlation ids, and when it last offered to each person.</summary>
        public readonly List<HDeal> Deals = new List<HDeal>();
        public int DealSeq;
        public readonly Dictionary<int, long> OfferedTo = new Dictionary<int, long>();
        /// <summary>A person it heard ask for food (id, node, when), and when it last asked itself.</summary>
        public int ShareTo, ShareNode = -1;
        public long ShareSeen, AskedFood;
        /// <summary>Its own counts: told places it used, exchanges completed, promises it kept and broke, food it shared.</summary>
        public int ToldUses, Exchanges, Kept, BrokeOwn, Shared;
        public const int ToldCap = 16, DealCap = 4;

        // ---- S5 Part A: housing (its own nights: under a roof, in the open, turned away from a full roof, beside or apart from its company) ----
        public long HousedAt, SleptOutAt, CrowdedAt, SharedAt, ApartAt;
        /// <summary>The building its company was last seen lying in (0 none) and when.</summary>
        public int BondIn;
        public long BondInSeen;

        // ---- S5 Part B: conflict ----
        /// <summary>Why it holds each grudge (HeuristicPolicy.StrikeWhy: a blow felt, a take from its carry, a blow on kin, a dispute).</summary>
        public readonly Dictionary<int, int> GrudgeWhy = new Dictionary<int, int>();
        /// <summary>A person it saw strike someone near (to step in against), the one struck, when, and whether that was kin.</summary>
        public int DefendAgainst, DefendVictim;
        public long DefendSeen;
        public bool DefendKin;
        /// <summary>A threat addressed to it: by whom, from where, over which ware, when, the correlation id, answered yet.</summary>
        public int ThreatBy, ThreatNode;
        public God.Sim.Ware ThreatWare;
        public long ThreatAt;
        public uint ThreatCorr;
        public bool ThreatAnswered;
        /// <summary>Its own dispute: with whom, over which ware, stage (1 threatened, 2 yielded, 3 refused), since, correlation id, carried count before the take.</summary>
        public int DispWith, DispStage, DispHad;
        public God.Sim.Ware DispWare;
        public long DispSince;
        public uint DispCorr;
        /// <summary>When it last threatened each person (a cooldown); the reason and target of its last chosen strike; a retreat it keeps.</summary>
        public readonly Dictionary<int, long> ThreatenedAt = new Dictionary<int, long>();
        /// <summary>D27 WP5 (report counter only; not hashed, never read by the policy): threats this person made.</summary>
        public int ThreatsMade;
        public int StrikeWhyTarget, StrikeWhyCode, RetreatFrom;
        public long RetreatUntil;

        // ---- D30 WP4 (HeuristicPolicy.SocialWP4; empty / zero while it is off, hashed only when not) ----
        /// <summary>Its own record of people (at most <see cref="SocialCap"/> each; the weakest entry is forgotten first): how a person
        /// answered its demands (+1 per yield, -1 per refusal), how often it saw or felt a person coerce (threats, escalations), and hand-overs it
        /// received from a person in exchanges (reciprocity). Values clamped to -20..20.</summary>
        public readonly Dictionary<int, int> Yielded = new Dictionary<int, int>(), Coercer = new Dictionary<int, int>(), Helped = new Dictionary<int, int>();
        /// <summary>A person it saw threaten someone it is tied to (kin, company, a familiar), the one threatened, when (to stand by them).</summary>
        public int StandAgainst, StandVictim, StandNode; // StandNode: where the threat was heard, node + 1 (0: none)
        public long StandSeen;
        /// <summary>Its own experience of conflict (threats made or met, blows dealt or felt): what makes a weapon worth having to it.</summary>
        public int ArmsUse;
        public const int SocialCap = 16;
        /// <summary>D30 WP4 batch 2: blows it dealt to a person since it last forgave them (a quarrel answered is worth less answering again), and
        /// what it put in a building (building id -> units it believes are still there: its own memory of deposits, not ownership).</summary>
        public readonly Dictionary<int, int> Blows = new Dictionary<int, int>(), Deposited = new Dictionary<int, int>();
        /// <summary>D30 WP4 batch 4 (deterrence): harm it remembers from a person (blows felt, blows seen on those it values by how much they
        /// matter to it, goods taken from it; in the units of its needs, a blow to itself = 1000), fading each day; when each was last counted;
        /// how that person answered resistance (+1 it kept away for a day after being struck, -1 it harmed again); resistance seen, not yet judged.
        /// At most <see cref="SocialCap"/> people each.</summary>
        public readonly Dictionary<int, int> Harm = new Dictionary<int, int>(), Checked = new Dictionary<int, int>();
        public readonly Dictionary<int, long> HarmAt = new Dictionary<int, long>(), ResistedAt = new Dictionary<int, long>();
        public long HarmDay;

        // ---- S6: crowding and new places (its own percept: others near where it drinks, eats and sleeps) ----
        /// <summary>Crowding belief 0-1000; where it last lay under a roof at night; a chosen new place (water point node, -1 none), since
        /// when, the design it would build there, one it gave up; where it lives after founding (-1: where it was born or started).</summary>
        public int Crowd, SleptNode = -1, Frontier = -1, FoundDesign, FrontierAvoid = -1, Home = -1;
        public long FrontierSince;
        /// <summary>E1b: where it has lain under a roof on consecutive nights (a place within the settlement radius), how many, and the last
        /// night counted (its day index).</summary>
        public int NightPlace = -1, NightCount;
        public long NightDay = -1;

        // ---- D19 WP3: stock-aware economy (empty / zero unless its policy options are on; hashed only when not) ----
        /// <summary>(a) Per <see cref="StoreKey"/> (store id, ware): until when a deposit of that ware there is believed refused (it was refused Full).</summary>
        public readonly Dictionary<long, long> StoreFull = new Dictionary<long, long>();
        /// <summary>(d) Per design * 2^20 + anchor node: (tick &lt;&lt; 20) | <see cref="TerrainKnown"/> (low 20 bits) of a failed site search.</summary>
        public readonly Dictionary<long, long> SiteMiss = new Dictionary<long, long>();
        /// <summary>(d) Lattice nodes whose terrain it has come to know (counted while the siting memo is on).</summary>
        public int TerrainKnown;
        /// <summary>(d) Per site id: when it found the site's labour complete (a USE refused Full), so it brings materials instead.</summary>
        public readonly Dictionary<int, long> LabourFull = new Dictionary<int, long>();
        /// <summary>D25 WP2.1 (D25.22): hex edges it believes carry a completed road of its own faction (ascending ids): an own road site it
        /// remembered and now sees gone from where it stood. Dropped when the motor refuses a placement the belief made it try. Not a
        /// percept of the road itself (completed roads are not perceivable; a Phase 3 percept item).</summary>
        public readonly List<int> RoadBelief = new List<int>();
        /// <summary>D26.3: construction sites it saw (its own percept, within sight): the outstanding units of each required ware and the
        /// labour left, when seen. Filled only with <c>HeuristicPolicy.SiteNeeds</c> (empty otherwise; hashed only when not). A belief:
        /// it decays (<c>HeuristicPolicy.StoreBeliefTicks</c>) and may be stale; nothing is looked up from the world.</summary>
        public readonly List<HSiteSeen> SitesSeen = new List<HSiteSeen>();
        public const int SitesSeenCap = 16;

        /// <summary>D16.8: the mind's hash (personality, memory, intention, plan, goal stack and the learned tables, sorted keys).</summary>
        public void AddTo(ref StateHasher h)
        {
            h.Add(Id);
            h.Add(P.Aggression); h.Add(P.RiskAversion); h.Add(P.Reciprocity); h.Add(P.Forgiveness); h.Add(P.Sociability); h.Add(P.Curiosity); h.Add(P.Nurturing); h.Add(P.Patience); h.Add(P.Trust);
            if (P.Preference != null) foreach (int v in P.Preference) h.Add(v);
            h.Add(Memory.Count);
            foreach (var x in Memory)
            {
                h.Add((int)x.Kind); h.Add(x.Id); h.Add(x.Node); h.Add(x.Class); h.Add(x.Seen); h.Add(x.Empty ? 1 : 0);
                h.Add((int)x.Show0 | ((int)x.Show1 << 10) | ((int)x.Show2 << 20)); h.Add(x.ShowSeen); h.Add(x.AvoidUntil); h.Add(x.LastRefusal); h.Add(x.Told);
                if (x.Fac != 0) h.Add(x.Fac); // D20 (HqMode 1 only)
            }
            if (HashCheck)
            {
                var slow = h; AddMapsNodeByNode(ref slow); AddMaps(ref h);
                if (slow.Value != h.Value) throw new MemoMismatchException("HeuristicMind.AddTo maps of " + Id);
            }
            else AddMaps(ref h);
            foreach (int r in Rate) h.Add(r);
            foreach (short r in LastNeeds) h.Add(r);
            h.Add(LastTick);
            h.Add((int)Goal); h.Add(GoalArg); h.Add(GoalAnchor); h.Add(GoalSince); h.Add(GoalScore);
            AddStep(ref h, in Step);
            h.Add(Path.Count); foreach (int n in Path) h.Add(n);
            h.Add(PathGoal); h.Add(ExploreNode); h.Add(ExploreSince);
            h.Add((int)LastControl); h.Add((int)LastTargetKind); h.Add(LastTargetId); h.Add(LastMem); h.Add(LastNodeTried); h.Add(LastDesign); h.Add((int)LastEffect); h.Add(LastStepNode);
            AddSet(ref h, BadPlacement);
            foreach (int v in CollectedOf) h.Add(v);
            for (int g = 0; g < 24; g++) h.Add(GoalDecisions[g]); if (GoalDecisions[24] != 0) h.Add(GoalDecisions[24]); // R132: Crop hashed only once used
            h.Add(Stack.Count);
            foreach (var f in Stack)
            {
                h.Add((int)f.Kind); h.Add((int)f.Ware); h.Add(f.Count); h.Add(f.Design); h.Add(CatalogueRefConverter.IndexOf(f.Recipe)); h.Add(f.Building); h.Add(f.Level);
                h.Add(f.Fed0); h.Add(f.Fed1); h.Add(f.Fed2); h.Add(f.Fed3); h.Add(f.Unneeded);
                h.Add((f.Worked ? 1 : 0) | (f.LabourDone ? 2 : 0) | (f.Placed ? 4 : 0) | (f.Clear ? 8 : 0) | (f.HandsFull ? 16 : 0) | (f.ClearOut ? 32 : 0) | (f.Hauled ? 64 : 0) | ((int)f.Cleared << 8) | ((int)f.Haul << 16)); h.Add(f.Since); h.Add(f.Steps); // WP3 bits: 0 when off
            }
            h.Add((int)StackGoal); h.Add(StackArg); h.Add(LastFrame); h.Add((int)LastSource); h.Add(LastSourceCount); h.Add(CatalogueRefConverter.IndexOf(LastRow));
            AddMap(ref h, ToolableUses); if (ToolSince >= 0) h.Add(ToolSince); AddMap(ref h, LevelBelief); AddMap(ref h, NoFixtureRoom); AddMap(ref h, MakeGaveUp); AddMap(ref h, TakeMiss);
            if (ChainTried.Count > 0) { AddMap(ref h, ChainTried); AddMap(ref h, ChainDone); } // D28 batch 3: only when used
            if (FieldFull.Count > 0) AddMap(ref h, FieldFull);
            if (DepositHungry.Count > 0) AddMap(ref h, DepositHungry);
            if (Crop.Count > 0) AddMap(ref h, Crop); // R132: hashed only when it holds a belief (no field, no change)
            AddMap(ref h, BenchAvoided); AddMap(ref h, Grudge); h.Add(OutsiderHostility); AddSet(ref h, MyStores); h.Add(Refusals);
            AddMap(ref h, SiteSearch); AddMap(ref h, GaveUpUntil);
            AddMap(ref h, Familiar); h.Add(Bond); h.Add(BondNode); h.Add(BondSeen);
            h.Add(Ward); h.Add(WardNode); h.Add(WardSeen); h.Add((WardCrying ? 1 : 0) | (WardMine ? 2 : 0));
            // S4
            h.Add(Told.Count); foreach (var t in Told) { h.Add(t.Node); h.Add(t.Class); h.Add(t.From); h.Add((int)t.Ware); h.Add(t.Tick); }
            h.Add(LastHeard); AddMap(ref h, ToldTo); h.Add(TellNext); AddMap(ref h, Trust); AddMap(ref h, Broken);
            h.Add(Deals.Count);
            foreach (var d in Deals)
            {
                h.Add((int)d.Corr); h.Add(d.Partner); h.Add(d.PartnerNode); h.Add(d.Role | (d.Stage << 8) | ((int)d.Give << 16)); h.Add((int)d.Get); h.Add(d.GiveHad);
                h.Add((d.Received ? 1 : 0) | (d.Delivered ? 2 : 0) | (d.Accused ? 4 : 0) | (d.WasPromised ? 8 : 0)); h.Add(d.Since); h.Add(d.Deadline);
            }
            h.Add(DealSeq); AddMap(ref h, OfferedTo); h.Add(ShareTo); h.Add(ShareNode); h.Add(ShareSeen); h.Add(AskedFood);
            h.Add(ToldUses); h.Add(Exchanges); h.Add(Kept); h.Add(BrokeOwn); h.Add(Shared);
            // S5
            h.Add(HousedAt); h.Add(SleptOutAt); h.Add(CrowdedAt); h.Add(SharedAt); h.Add(ApartAt); h.Add(BondIn); h.Add(BondInSeen);
            AddMap(ref h, GrudgeWhy); h.Add(DefendAgainst); h.Add(DefendVictim); h.Add(DefendSeen); h.Add(DefendKin ? 1 : 0);
            h.Add(ThreatBy); h.Add(ThreatNode); h.Add((int)ThreatWare); h.Add(ThreatAt); h.Add((int)ThreatCorr); h.Add(ThreatAnswered ? 1 : 0);
            h.Add(DispWith); h.Add(DispStage); h.Add(DispHad); h.Add((int)DispWare); h.Add(DispSince); h.Add((int)DispCorr);
            AddMap(ref h, ThreatenedAt); h.Add(StrikeWhyTarget); h.Add(StrikeWhyCode); h.Add(RetreatFrom); h.Add(RetreatUntil);
            // S6
            h.Add(Crowd); h.Add(SleptNode); h.Add(Frontier); h.Add(FoundDesign); h.Add(FrontierAvoid); h.Add(Home); h.Add(FrontierSince); h.Add(NightPlace); h.Add(NightCount); h.Add(NightDay);
            // D19 WP3: only when used (the default run's hash is unchanged)
            if (StoreFull.Count > 0) { h.Add(0x57A3); AddMap(ref h, StoreFull); }
            if (LabourFull.Count > 0) { h.Add(0x57A5); AddMap(ref h, LabourFull); }
            if (RoadBelief.Count > 0) { h.Add(0x25B1); h.Add(RoadBelief.Count); foreach (int e in RoadBelief) h.Add(e); } // D25 WP2.1 (HqMode 1 only)
            if (Yielded.Count > 0 || Coercer.Count > 0 || Helped.Count > 0 || StandAgainst != 0 || StandSeen != 0 || ArmsUse != 0) // D30 WP4 (SocialWP4 only)
            {
                h.Add(0x5D30); AddMap(ref h, Yielded); AddMap(ref h, Coercer); AddMap(ref h, Helped);
                h.Add(StandAgainst); h.Add(StandVictim); h.Add(StandSeen); h.Add(ArmsUse); if (StandNode != 0) h.Add(StandNode);
            }
            if (Blows.Count > 0 || Deposited.Count > 0) { h.Add(0x5D31); AddMap(ref h, Blows); AddMap(ref h, Deposited); } // D30 WP4 batch 2 (SocialWP4 only)
            if (Harm.Count > 0 || Checked.Count > 0 || HarmAt.Count > 0 || ResistedAt.Count > 0 || HarmDay != 0) // D30 WP4 batch 4 (SocialWP4 only)
            { h.Add(0x5D32); AddMap(ref h, Harm); AddMap(ref h, Checked); AddMap(ref h, HarmAt); AddMap(ref h, ResistedAt); h.Add(HarmDay); }
            if (SitesSeen.Count > 0) { h.Add(0x5D26); h.Add(SitesSeen.Count); foreach (var x in SitesSeen) x.AddTo(ref h); } // D26.3 (SiteNeeds only)
            if (SiteMiss.Count > 0 || TerrainKnown != 0)
            {
                h.Add(0x57A4); h.Add(TerrainKnown);
                var keys = new List<long>(SiteMiss.Keys); keys.Sort(); h.Add(keys.Count); foreach (long k in keys) { h.Add(k); h.Add(SiteMiss[k]); }
            }
        }

        /// <summary>The three node maps as the dense arrays were hashed: every node in order, one <c>Add</c> per value (the
        /// definition; used by the cross-check and the tests).</summary>
        public void AddMapsNodeByNode(ref StateHasher h)
        {
            if (Terrain != null) for (int i = 0; i < Terrain.Count; i++) h.Add(Terrain[i]);
            if (Passable != null) for (int i = 0; i < Passable.Count; i++) h.Add(Passable[i]);
            if (Visited != null) for (int i = 0; i < Visited.Count; i++) h.Add(Visited[i]);
        }

        /// <summary>D28 WP2 batch 2: the same hash as <see cref="AddMapsNodeByNode"/>. Each run of default values (absent pages and
        /// defaults inside pages) is folded at once with <see cref="StateHasher.AddRepeat"/>.</summary>
        public void AddMaps(ref StateHasher h)
        {
            if (Terrain != null)
            {
                long run = 0; sbyte dv = Terrain.Default;
                for (int p = 0; p < Terrain.PageCount; p++)
                {
                    int len = Terrain.Count - (p << NodeMap<sbyte>.PageShift); if (len > NodeMap<sbyte>.PageSize) len = NodeMap<sbyte>.PageSize; // the smaller of the two (integers only: no Math under Unified/Brain)
                    var pg = Terrain.Page(p);
                    if (pg == null) { run += len; continue; }
                    for (int i = 0; i < len; i++) { sbyte v = pg[i]; if (v == dv) run++; else { h.AddRepeat(dv, run); run = 0; h.Add(v); } }
                }
                h.AddRepeat(dv, run);
            }
            if (Passable != null)
            {
                long run = 0; byte dv = Passable.Default;
                for (int p = 0; p < Passable.PageCount; p++)
                {
                    int len = Passable.Count - (p << NodeMap<byte>.PageShift); if (len > NodeMap<byte>.PageSize) len = NodeMap<byte>.PageSize; // the smaller of the two (integers only: no Math under Unified/Brain)
                    var pg = Passable.Page(p);
                    if (pg == null) { run += len; continue; }
                    for (int i = 0; i < len; i++) { byte v = pg[i]; if (v == dv) run++; else { h.AddRepeat(dv, run); run = 0; h.Add(v); } }
                }
                h.AddRepeat(dv, run);
            }
            if (Visited != null)
            {
                long run = 0; long dv = Visited.Default;
                for (int p = 0; p < Visited.PageCount; p++)
                {
                    int len = Visited.Count - (p << NodeMap<long>.PageShift); if (len > NodeMap<long>.PageSize) len = NodeMap<long>.PageSize; // the smaller of the two (integers only: no Math under Unified/Brain)
                    var pg = Visited.Page(p);
                    if (pg == null) { run += len; continue; }
                    for (int i = 0; i < len; i++) { long v = pg[i]; if (v == dv) run++; else { h.AddRepeat(dv, run); run = 0; h.Add(v); } }
                }
                h.AddRepeat(dv, run);
            }
        }

        private static void AddStep(ref StateHasher h, in HPlanStep s)
        {
            h.Add((int)s.Kind); h.Add(s.Mem); h.Add(s.Node); h.Add((int)s.TargetKind); h.Add(s.TargetId); h.Add(CatalogueRefConverter.IndexOf(s.Row));
            h.Add((int)s.Source); h.Add(s.Count); h.Add(s.Design); h.Add((int)s.Effect); h.Add(s.Cost); h.Add(s.Depth);
            h.Add(s.Act); s.R1.AddTo(ref h); s.R2.AddTo(ref h); h.Add(s.Quantity); h.Add((int)s.Corr);
        }

        private static void AddSet(ref StateHasher h, HashSet<int> set) { var _keys = new List<int>(set); _keys.Sort(); h.Add(_keys.Count); foreach (int k in _keys) h.Add(k); }
        private static void AddMap(ref StateHasher h, Dictionary<int, int> d) { var _keys = new List<int>(d.Keys); _keys.Sort(); h.Add(_keys.Count); foreach (int k in _keys) { h.Add(k); h.Add(d[k]); } }
        private static void AddMap(ref StateHasher h, Dictionary<long, long> d) { var _keys = new List<long>(d.Keys); _keys.Sort(); h.Add(_keys.Count); foreach (long k in _keys) { h.Add(k); h.Add(d[k]); } }
        /// <summary>R120 commit C: the key of a (store or site id, ware) pair in <see cref="TakeMiss"/> and <see cref="StoreFull"/>:
        /// <c>(id &lt;&lt; Wares.IdBits) | ware</c> (12 bits for the ware; a negative id, a site, stays distinct).</summary>
        public static long StoreKey(int id, Ware w) => ((long)id << Wares.IdBits) | (long)(int)w;
        private static void AddMap(ref StateHasher h, Dictionary<int, long> d) { var _keys = new List<int>(d.Keys); _keys.Sort(); h.Add(_keys.Count); foreach (int k in _keys) { h.Add(k); h.Add(d[k]); } }

        public int FindMem(TargetKind kind, int id)
        {
            for (int i = 0; i < Memory.Count; i++) if (Memory[i].Kind == kind && Memory[i].Id == id) return i;
            return -1;
        }
    }
}
