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

        public static HeuristicPersonality Seed(short[] obs, Rng draw, List<God.Sim.Ware> rawWares)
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

    /// <summary>A place the person itself saw: what (kind, catalogue class), where, when; refusals it met there.</summary>
    public struct HMemory
    {
        public TargetKind Kind;
        public int Id, Node, Class;
        public long Seen;
        /// <summary>Until this tick the person avoids it (a refusal it met: full, blocked, gone, out of stock ...).</summary>
        public long AvoidUntil;
        public byte LastRefusal;
    }

    /// <summary>The intention kinds a person can hold (chosen by utility; never a role).</summary>
    public enum HGoal : byte { None = 0, Relieve = 1, StockFood = 2, Build = 3, Collect = 4, Explore = 5, Rest = 6, Strike = 7, TakeStore = 8, TakeCarry = 9, Retreat = 10 }

    /// <summary>The step kinds the backward planner ends in (each executed through the 12 primitive controls only).</summary>
    public enum HStep : byte { None = 0, UseEntity = 1, UseSelf = 2, Place = 3, Sleep = 4, Explore = 5, Wait = 6, Drop = 7, Take = 8, Retreat = 9 }

    /// <summary>One concrete next step: what to do, on which remembered entity or node, with which hand and row.</summary>
    public struct HPlanStep
    {
        public HStep Kind;
        /// <summary>Memory index of the entity (UseEntity), the node (Place, Explore).</summary>
        public int Mem, Node;
        public TargetKind TargetKind;
        public int TargetId;
        public InteractionDef Row;
        /// <summary>The carried ware used as the source (None = empty hand).</summary>
        public God.Sim.Ware Source;
        public ushort Design;
        public EffectKind Effect;
        /// <summary>Estimated ticks (travel + work) and the chain depth that produced it.</summary>
        public int Cost, Depth;
        public string Why;
    }

    /// <summary>
    /// D14.3: the heuristic brain's own mind for one person: personality, its own memory of places and terrain (from what it
    /// perceived), its learned need rates, its current intention and plan, and its refusal memory. Nothing in it was copied from
    /// another person or read from the world: it is built only from the person's percepts and its own results.
    /// <para>Not saved or hashed (held by the policy instance of one game, like the runtime scratch): a loaded game starts these
    /// minds empty (a known gap of H0; the world state and the BrainState stay exact).</para>
    /// </summary>
    public sealed class HeuristicMind
    {
        public const int MemoryCap = 128;
        public int Id;
        public HeuristicPersonality P;
        public readonly List<HMemory> Memory = new List<HMemory>();
        /// <summary>Terrain + 1 of each lattice node as seen in the six-cell ring (0 = seen, no land; -1 unknown); passable as seen.</summary>
        public sbyte[] Terrain;
        public byte[] Passable; // 0 unknown, 1 passable, 2 impassable
        public long[] Visited;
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
        public readonly int[] GoalDecisions = new int[12];
        /// <summary>P5: grudges (person id -> weight 0..1000) from blows this body felt, fading with forgiveness; hostility to outsiders (non-kin) in general.</summary>
        public readonly Dictionary<int, int> Grudge = new Dictionary<int, int>();
        public int OutsiderHostility;
        /// <summary>P5: buildings this person deposited into (its own stores, as it knows them).</summary>
        public readonly HashSet<int> MyStores = new HashSet<int>();
        public int Refusals;
        /// <summary>Per design: decisions spent searching for a site without finding one, and until when it gave the design up (not worthwhile now).</summary>
        public readonly Dictionary<int, int> SiteSearch = new Dictionary<int, int>();
        public readonly Dictionary<int, long> GaveUpUntil = new Dictionary<int, long>();

        public int FindMem(TargetKind kind, int id)
        {
            for (int i = 0; i < Memory.Count; i++) if (Memory[i].Kind == kind && Memory[i].Id == id) return i;
            return -1;
        }
    }
}
