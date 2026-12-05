namespace God.Sim
{
    /// <summary>
    /// Every ware. The first four share their numbers with <see cref="RawKind"/> (what a pile holds). Rock is a raw
    /// pile kind that is never hauled: the quarry turns it into stone and the mine into ore on the spot.
    /// Stage 3: the five hauled raws are log, clay, grain, stone and ore. Each pair of raws makes one processed ware
    /// (ten in all, see <see cref="Wares.Processed"/>), and processed wares make the ten pieces of gear (five attack,
    /// five defence, see <see cref="Gear"/>). <see cref="Kindling"/> is from stage 2: no building makes or takes it any more
    /// (the value stays so ware numbers and arrays keep their size).
    /// </summary>
    public enum Ware
    {
        None = 0,
        // ---- raw ----
        Log = 1,
        Clay = 2,
        Grain = 3,
        Rock = 4,
        Stone = 5,
        Ore = 6,
        // ---- processed (one per pair of raws) ----
        /// <summary>Log + stone (sawmill).</summary>
        Plank = 7,
        /// <summary>Stage 2 only: unused since stage 3 (nothing makes or takes it). Kept so the numbers of the other wares stay.</summary>
        Kindling = 8,
        /// <summary>Log + clay (brick kiln).</summary>
        Brick = 9,
        /// <summary>Log + ore (smelter).</summary>
        Iron = 10,
        /// <summary>Log + grain (bakery).</summary>
        Bread = 11,
        /// <summary>Clay + stone (mortar mill).</summary>
        Mortar = 12,
        /// <summary>Clay + ore (bronze foundry).</summary>
        Bronze = 13,
        /// <summary>Clay + grain (pottery).</summary>
        Pottery = 14,
        /// <summary>Stone + ore (steel forge).</summary>
        Steel = 15,
        /// <summary>Grain + stone (tannery).</summary>
        Leather = 16,
        /// <summary>Grain + ore (weaver).</summary>
        Cloth = 17,
        // ---- attack gear ----
        Sword = 18,
        Spear = 19,
        Axe = 20,
        Bow = 21,
        Sling = 22,
        // ---- defence gear ----
        BigShield = 23,
        Helmet = 24,
        SmallShield = 25,
        Breastplate = 26,
        LightArmour = 27,
        // ---- stage 4 M3: foraged food (ECONOMY_DESIGN 3.2). Personal goods of NPCs only: beyond Wares.Count, so the stage 3
        //      economy's per-ware arrays (and every stage 3 hash) are unchanged. ----
        Berries = 28,
        Roots = 29,
        Fish = 30,
        /// <summary>A bitter, mildly toxic berry: food that hurts (NPC_LEARNING L4). Only test scenarios place it by default.</summary>
        Nightshade = 31,
        // ---- F1.17 (contracts 7.1): the one new personal ware of this run (sources and remedy use: C7). 33-39 free for later
        //      appends without another ledger layout change. ----
        Herbs = 32,
        // ---- 40-71 reserved for industry (contracts 22.3). ----
        // ---- UN0 (contracts 23.4): the unification block 72-159. UA wares fixed now (catalogue OBJ-nnn in the comments; "u" =
        //      unique, never merges); 94-159 are appended by UN3a/UB in manifest order. They exist only in unified games.
        //      P2-0: the block is 72-991 in era blocks (prehistoric 72-255, historical 256-511, modern 512-767, futuristic
        //      768-991; 992-1023 reserved). Values are decimal (the catalogue tool parses them). ----
        Mushroom = 72,        // OBJ-044
        WildEgg = 73,         // OBJ-046
        Rabbit = 74,          // OBJ-047
        WildVeg = 75,         // OBJ-048
        CactusFruit = 76,     // OBJ-049
        Seaweed = 77,         // OBJ-050
        Hay = 78,             // OBJ-043
        Sheep = 79,           // OBJ-042 (u)
        Water = 80,           // OBJ-039 (container-only, UB)
        CookedFish = 81,      // OBJ-054
        Bedding = 82,         // OBJ-084
        Bed = 83,             // OBJ-092 (u)
        Stool = 84,           // OBJ-097 (u)
        Bench = 85,           // OBJ-127 (u)
        Toy = 86,             // OBJ-132 (u)
        CarvedOrnament = 87,  // OBJ-108 (u)
        StorageChest = 88,    // OBJ-107 (u)
        Cradle = 89,          // OBJ-103 (u)
        Latrine = 90,         // OBJ-136 (u)
        Waste = 91,           // OBJ-114
        StoneHammer = 92,     // OBJ-068 (u)
        SleepingMat = 93,     // OBJ-093 (u; founder endowment in UA)
        // ---- E1 (D17.1): UB rows activated, at the ids R88 assigned (manifest order) ----
        Meat = 94,            // OBJ-027
        RawMeat = 98,         // OBJ-053
        Hide = 99,            // OBJ-055
        Wool = 100,           // OBJ-056
        Reed = 95,            // OBJ-031 (Phase 2 T1)
        Charcoal = 96,        // OBJ-051 (Phase 2 T1)
        StonePick = 102,      // OBJ-070 (u)
        // ---- Phase 2 (D21.2): staged rows activated, at the R88 ids ----
        PaintingEasel = 104,  // OBJ-085 (u)
        HideBall = 106,       // OBJ-090 (u)
        Drum = 128,           // OBJ-124 (u)
        CleaningCloth = 137,  // OBJ-138 (u)
        // ---- Phase 2 T1/T2 ----
        MemorialStone = 121,  // OBJ-115 (u)
        Pigment = 126,        // OBJ-122
        WallArt = 127,        // OBJ-123 (u)
        TargetGame = 129,     // OBJ-125 (u)
        StoryCircle = 132,    // OBJ-131 (u)
        WastePit = 134,       // OBJ-134 (u)
        Blackwood = 138,      // OBJ-004 (no R88 id: the first free)
        // ---- Phase 2 T4 ----
        DrinkCounter = 105,   // OBJ-088 (u)
        Hoop = 107,           // OBJ-091 (u)
        TallyToken = 108,     // OBJ-094 (u)
        RecordRack = 109,     // OBJ-095 (u)
        StrategyBoard = 111,  // OBJ-098 (u)
        WorkSurface = 114,    // OBJ-102 (u)
        JumpPlatform = 116,   // OBJ-105 (u)
        ModelHut = 117,       // OBJ-106 (u)
        WasteBasket = 120,    // OBJ-113 (u)
        ClimbingFrame = 122,  // OBJ-117 (u)
        MedicineBox = 123,    // OBJ-118 (u)
        ToyCart = 124,        // OBJ-119 (u)
        NoticeBoard = 125,    // OBJ-121 (u)
        CoolChest = 130,      // OBJ-126 (u)
        MessageToken = 131,   // OBJ-130 (u)
        ToyBox = 133,         // OBJ-133 (u)
        FoodStall = 139,      // OBJ-111 (u)
        // ---- Phase 2 T5 ----
        WheatSeed = 97,       // OBJ-052
        HerbalInfusion = 113, // OBJ-101
        Flour = 119,          // OBJ-110
        Wheat = 140,          // OBJ-040 (no R88 id: free block)
        Beer = 141,           // OBJ-003 (no R88 id: free block)
        Ration = 142,         // OBJ-030 (no R88 id: free block)
        // ---- P2-1 / QW-A (R120 era allocator: God.Catalogue next-ware Prehistoric) ----
        Coal = 143,           // OBJ-009 (prehistoric)
        // ---- P2-4 / QW-B/C (R120 era allocator: God.Catalogue next-ware; R88 ids where reserved) ----
        WoodTongs = 103,      // OBJ-071 (u; R88 id)
        BreadPaddle = 144,    // OBJ-005 (prehistoric) (u)
        GrindingStone = 118,  // OBJ-109 (u; R88 id)
        FellingAxe = 256,     // OBJ-010 (historical) (u)
        FireTongs = 257,      // OBJ-011 (historical) (u)
        FishingRod = 258,     // OBJ-013 (historical) (u)
        Gold = 145,           // OBJ-014 (prehistoric)
        GoldOre = 146,        // OBJ-015 (prehistoric)
        Hammer = 259,         // OBJ-018 (historical) (u)
        IronHelmet = 260,     // OBJ-019 (historical)
        HuntingSpear = 261,   // OBJ-020 (historical) (u)
        IronBar = 262,        // OBJ-021 (historical)
        IronOre = 147,        // OBJ-022 (prehistoric)
        KitchenTools = 263,   // OBJ-023 (historical) (u)
        HelmetMask = 264,     // OBJ-025 (historical)
        Pick = 265,           // OBJ-028 (historical) (u)
        Warhelm = 266,        // OBJ-037 (historical)
        SteelBar = 267,       // OBJ-062 (historical)
        IronSword = 268,      // OBJ-076 (historical)
        IronSpear = 269,      // OBJ-077 (historical)
        IronShield = 270,     // OBJ-080 (historical)
        IronBreastplate = 271, // OBJ-082 (historical)
        CookingGrate = 272,   // OBJ-089 (historical) (u)
        // ---- P2-2 (R120 era allocator: God.Catalogue next-ware Prehistoric; R88 ids where reserved) ----
        FiredPottery = 148,   // OBJ-064 (prehistoric) (u)
        FiredBrick = 149,     // OBJ-065 (prehistoric)
        BuildingBlock = 101,  // OBJ-066 (R88 id)
        InfusionPot = 112,    // OBJ-100 (u; R88 id)
        WashBasin = 115,      // OBJ-104 (u; R88 id)
        WaterJug = 136,       // OBJ-137 (u; R88 id)
        // ---- P2-3 (R120 era allocator: God.Catalogue next-ware; OQ-4 iron goods historical) ----
        Scythe = 273,         // OBJ-032 (historical) (u)
        Shovel = 274,         // OBJ-034 (historical) (u)
        StrongBeer = 150,     // OBJ-036 (prehistoric)
        Snack = 151,          // OBJ-035 (prehistoric)
        Meal = 152,           // OBJ-026 (prehistoric)
        // ---- D27 WP2 batch A (R120 era allocator: God.Catalogue next-ware) ----
        BronzeAxe = 153,      // OBJ-007 (prehistoric)
        CopperOre = 154,      // OBJ-057 (prehistoric)
        Copper = 155,         // OBJ-058 (prehistoric)
        TinOre = 156,         // OBJ-059 (prehistoric)
        Tin = 157,            // OBJ-060 (prehistoric)
        BronzeBar = 158,      // OBJ-061 (prehistoric)
        BattleAxe = 275,      // OBJ-001 (historical)
        HeavyBattleAxe = 276, // OBJ-002 (historical)
        BroadAxe = 277,       // OBJ-006 (historical)
        SharpAxe = 278,       // OBJ-033 (historical)
        WarriorsAxe = 279,    // OBJ-038 (historical)
        // ---- D27 WP2 batch B (R120 era allocator: God.Catalogue next-ware) ----
        Cattle = 159,         // OBJ-072 (prehistoric) (u)
        WaterFeature = 160,   // OBJ-112 (prehistoric) (u)
        PottedPlant = 161,    // OBJ-116 (prehistoric) (u)
        BathingPool = 162,    // OBJ-129 (prehistoric) (u)
        // ---- D27 WP2 batch C ----
        TrainingStone = 135,  // OBJ-135 (u; R88 id)
        // ---- D30 WP1 supplement rows (not workbook rows; God.Catalogue next-ware Prehistoric) ----
        Arrow = 163,          // OBJ-139 (prehistoric): bow ammunition
        RattleAlarm = 110,    // OBJ-096 (u; R88 id): D30 WP2
        FireWatch = 164,      // OBJ-128 (prehistoric) (u): D30 WP2, the fire warning station
        // ---- D30 catalogue B (water transport, live fish): ids 200-203, not next-ware's lowest free, so a parallel batch's ids cannot collide ----
        Ferry = 200,          // OBJ-073 (prehistoric) (u)
        Ship = 201,           // OBJ-074 (prehistoric) (u)
        FishBasin = 202,      // OBJ-086 (prehistoric) (u)
        LiveFish = 203,       // OBJ-087 (prehistoric) (u)
    }

    /// <summary>How urgently a consumer wants one input ware. Stop means it asks for none.</summary>
    public enum Priority
    {
        Stop = 0,
        Low = 1,
        Normal = 2,
        High = 3,
    }

    public static class Wares
    {
        /// <summary>The stage 3 wares (the economy's per-ware arrays). The personal food wares of M3 lie beyond it.</summary>
        public const int Count = 28;

        /// <summary>
        /// Every ware including the personal goods of the population (M3): the population ledger's array length. 40 since F1.17
        /// (32 before): the population hash keeps the old 32-ware order and adds wares 32-39 only when any of them is non-zero.
        /// <para>UN0 (contracts 23.4): 160, so the unification block 72-159 fits (40-71 stay reserved for industry). The population
        /// part hashes wares 40+ (and ledger reasons 8-15) only when any of them is non-zero, so every older game hashes as before.</para>
        /// <para>P2-0 (P20_WIDEN_DESIGN_V2): 1024 (ids 0-1023), in era blocks (<see cref="PrehistoricFirst"/> ...). The hash keys
        /// of the wide slots do not depend on this width (<c>PopulationModule.LedgerKey</c>), so widening moves no hash; packs and
        /// keys are written for <see cref="IdBits"/> bits, so a later step to 4096 is a constant change.</para>
        /// </summary>
        public const int PersonalCount = 1024;

        /// <summary>P2-0: the ledger width of UN0 (160): the hash key layout of wares 0-159 and the width of UN0-era saves.</summary>
        public const int UN0PersonalCount = 160;

        /// <summary>
        /// P2-0: the bits every ware pack and composite key reserves for a ware (12: ids 0-4095), above <see cref="PersonalCount"/>
        /// so a later widening changes no pack. <see cref="IdLimit"/> = 1 &lt;&lt; IdBits.
        /// </summary>
        public const int IdBits = 12, IdLimit = 1 << IdBits;

        /// <summary>
        /// P2-0: the era blocks new ware ids are allocated from (the catalogue tool, lowest free id in manifest order). An id never
        /// moves or is reused; a good of several eras keeps its first id. 992-1023 are reserved (test sentinels), never allocated.
        /// </summary>
        public const int PrehistoricFirst = 72, PrehistoricLast = 255, HistoricalFirst = 256, HistoricalLast = 511,
            ModernFirst = 512, ModernLast = 767, FuturisticFirst = 768, FuturisticLast = 991, ReservedFirst = 992, ReservedLast = 1023;

        /// <summary>The ledger width the population hash was laid out for before F1.17 (wares 0-31).</summary>
        public const int LegacyPersonalCount = 32;

        /// <summary>
        /// UN0: the personal-ware width of F1 (wares 0-39): the hash layout of the HERB block and the bound the legacy divine
        /// targets keep (a Give naming ware 40+ is refused exactly as before).
        /// </summary>
        public const int F1PersonalCount = 40;

        /// <summary>UN0 (contracts 23.4): the first and last ware of the unification block. P2-0: every era block (72-991).</summary>
        public const int UnifiedFirst = 72, UnifiedLast = 991;

        /// <summary>
        /// UN0 (contracts 23.4): a durable object that never merges (count 1 per lot): the axe and every "u" ware of the
        /// unification block. The legacy merge rule keeps its own test (axe only), so this changes nothing in a legacy game.
        /// </summary>
        public static bool IsUnique(Ware w)
        {
            switch (w)
            {
                case Ware.Axe: case Ware.Sheep: case Ware.Bed: case Ware.Stool: case Ware.Bench: case Ware.Toy: case Ware.CarvedOrnament:
                case Ware.StorageChest: case Ware.Cradle: case Ware.Latrine: case Ware.StoneHammer: case Ware.SleepingMat: case Ware.StonePick:
                case Ware.PaintingEasel: case Ware.HideBall: case Ware.Drum: case Ware.CleaningCloth:
                case Ware.MemorialStone: case Ware.WallArt: case Ware.TargetGame: case Ware.StoryCircle: case Ware.WastePit:
                case Ware.DrinkCounter: case Ware.Hoop: case Ware.TallyToken: case Ware.RecordRack: case Ware.StrategyBoard: case Ware.WorkSurface: case Ware.JumpPlatform: case Ware.ModelHut: case Ware.WasteBasket: case Ware.ClimbingFrame: case Ware.MedicineBox: case Ware.ToyCart: case Ware.NoticeBoard: case Ware.CoolChest: case Ware.MessageToken: case Ware.ToyBox: case Ware.FoodStall:
                case Ware.WoodTongs: case Ware.BreadPaddle: case Ware.GrindingStone:
                case Ware.FellingAxe: case Ware.FireTongs: case Ware.FishingRod: case Ware.Hammer: case Ware.HuntingSpear: case Ware.KitchenTools: case Ware.Pick: case Ware.CookingGrate:
                case Ware.FiredPottery: case Ware.InfusionPot: case Ware.WashBasin: case Ware.WaterJug:
                case Ware.Scythe: case Ware.Shovel:
                case Ware.Cattle: case Ware.WaterFeature: case Ware.PottedPlant: case Ware.BathingPool:
                case Ware.TrainingStone:
                case Ware.RattleAlarm: case Ware.FireWatch: // D30 WP2
                case Ware.Ferry: case Ware.Ship: case Ware.FishBasin: case Ware.LiveFish:
                    return true;
                default: return false;
            }
        }

        public static bool IsFood(Ware w) => w == Ware.Berries || w == Ware.Roots || w == Ware.Fish || w == Ware.Nightshade;

        /// <summary>The five raws that carriers haul (rock is never hauled).</summary>
        public static readonly ReadOnlyArray<Ware> Raws = new ReadOnlyArray<Ware>(Ware.Log, Ware.Clay, Ware.Grain, Ware.Stone, Ware.Ore);

        /// <summary>The ten processed wares of stage 3, one per pair of raws.</summary>
        public static readonly ReadOnlyArray<Ware> Processed = new ReadOnlyArray<Ware>(Ware.Plank, Ware.Brick, Ware.Iron, Ware.Bread, Ware.Mortar, Ware.Bronze, Ware.Pottery, Ware.Steel, Ware.Leather, Ware.Cloth);

        public static Ware OfRaw(RawKind k) => (Ware)(int)k;

        public static bool IsRaw(Ware w) => w == Ware.Log || w == Ware.Clay || w == Ware.Grain || w == Ware.Stone || w == Ware.Ore;
        public static bool IsProcessed(Ware w) => Processed.IndexOf(w) >= 0;
        public static bool IsGear(Ware w) => w >= Ware.Sword && w <= Ware.LightArmour;

        public static string Name(Ware w)
        {
            switch (w)
            {
                case Ware.Log: return "log";
                case Ware.Clay: return "clay";
                case Ware.Grain: return "grain";
                case Ware.Rock: return "rock";
                case Ware.Stone: return "stone";
                case Ware.Ore: return "ore";
                case Ware.Plank: return "plank";
                case Ware.Kindling: return "kindling";
                case Ware.Brick: return "brick";
                case Ware.Iron: return "iron";
                case Ware.Bread: return "bread";
                case Ware.Mortar: return "mortar";
                case Ware.Bronze: return "bronze";
                case Ware.Pottery: return "pottery";
                case Ware.Steel: return "steel";
                case Ware.Leather: return "leather";
                case Ware.Cloth: return "cloth";
                case Ware.Sword: return "sword";
                case Ware.Spear: return "spear";
                case Ware.Axe: return "axe";
                case Ware.Bow: return "bow";
                case Ware.Sling: return "sling";
                case Ware.BigShield: return "big shield";
                case Ware.Helmet: return "helmet";
                case Ware.SmallShield: return "small shield";
                case Ware.Breastplate: return "breastplate";
                case Ware.LightArmour: return "light armour";
                case Ware.Berries: return "berries";
                case Ware.Roots: return "roots";
                case Ware.Fish: return "fish";
                case Ware.Nightshade: return "nightshade";
                case Ware.Herbs: return "herbs";
                // UN0: the unification block (names for reports; display names come from the catalogue)
                case Ware.Mushroom: return "mushroom";
                case Ware.WildEgg: return "wild egg";
                case Ware.Rabbit: return "rabbit";
                case Ware.WildVeg: return "wild vegetables";
                case Ware.CactusFruit: return "cactus fruit";
                case Ware.Seaweed: return "seaweed";
                case Ware.Hay: return "hay";
                case Ware.Sheep: return "sheep";
                case Ware.Water: return "water";
                case Ware.CookedFish: return "cooked fish";
                case Ware.Bedding: return "bedding";
                case Ware.Bed: return "bed";
                case Ware.Stool: return "stool";
                case Ware.Bench: return "bench";
                case Ware.Toy: return "toy";
                case Ware.CarvedOrnament: return "carved ornament";
                case Ware.StorageChest: return "storage chest";
                case Ware.Cradle: return "cradle";
                case Ware.Latrine: return "latrine";
                case Ware.Waste: return "waste";
                case Ware.StoneHammer: return "stone hammer";
                case Ware.SleepingMat: return "sleeping mat";
                case Ware.Meat: return "meat";
                case Ware.RawMeat: return "raw meat";
                case Ware.Hide: return "hide";
                case Ware.Wool: return "wool";
                case Ware.StonePick: return "stone pick";
                case Ware.PaintingEasel: return "painting board";
                case Ware.HideBall: return "hide ball";
                case Ware.Drum: return "drum";
                case Ware.CleaningCloth: return "cleaning cloth";
                case Ware.Reed: return "reed";
                case Ware.Charcoal: return "charcoal";
                case Ware.Blackwood: return "blackwood";
                case Ware.Pigment: return "pigment";
                case Ware.WallArt: return "wall art";
                case Ware.TargetGame: return "target game";
                case Ware.StoryCircle: return "story circle";
                case Ware.WastePit: return "waste pit";
                case Ware.MemorialStone: return "memorial stone";
                case Ware.DrinkCounter: return "drink counter";
                case Ware.Hoop: return "hoop";
                case Ware.TallyToken: return "tally token";
                case Ware.RecordRack: return "record rack";
                case Ware.StrategyBoard: return "strategy board";
                case Ware.WorkSurface: return "work surface";
                case Ware.JumpPlatform: return "low jump platform";
                case Ware.ModelHut: return "model hut";
                case Ware.WasteBasket: return "waste basket";
                case Ware.ClimbingFrame: return "climbing frame";
                case Ware.MedicineBox: return "medicine box";
                case Ware.ToyCart: return "toy cart";
                case Ware.NoticeBoard: return "notice board";
                case Ware.CoolChest: return "cool storage chest";
                case Ware.MessageToken: return "message token";
                case Ware.ToyBox: return "toy box";
                case Ware.FoodStall: return "food stall";
                case Ware.WheatSeed: return "wheat seed";
                case Ware.HerbalInfusion: return "herbal infusion";
                case Ware.Flour: return "flour";
                case Ware.Wheat: return "wheat";
                case Ware.Beer: return "beer";
                case Ware.Ration: return "ration";
                case Ware.Coal: return "coal";
                case Ware.WoodTongs: return "wood tongs";
                case Ware.BreadPaddle: return "bread paddle";
                case Ware.GrindingStone: return "grinding stone";
                case Ware.FellingAxe: return "felling axe";
                case Ware.FireTongs: return "fire tongs";
                case Ware.FishingRod: return "fishing rod";
                case Ware.Gold: return "gold";
                case Ware.GoldOre: return "gold ore";
                case Ware.Hammer: return "hammer";
                case Ware.IronHelmet: return "iron helmet";
                case Ware.HuntingSpear: return "hunting spear";
                case Ware.IronBar: return "iron bar";
                case Ware.IronOre: return "iron ore";
                case Ware.KitchenTools: return "kitchen tools";
                case Ware.HelmetMask: return "helmet mask";
                case Ware.Pick: return "pick";
                case Ware.Warhelm: return "warhelm";
                case Ware.SteelBar: return "steel bar";
                case Ware.IronSword: return "iron sword";
                case Ware.IronSpear: return "iron spear";
                case Ware.IronShield: return "iron big shield";
                case Ware.IronBreastplate: return "iron breastplate";
                case Ware.CookingGrate: return "cooking grate";
                case Ware.FiredPottery: return "fired pottery";
                case Ware.FiredBrick: return "fired brick";
                case Ware.BuildingBlock: return "building block";
                case Ware.InfusionPot: return "infusion pot";
                case Ware.WashBasin: return "wash basin";
                case Ware.WaterJug: return "water jug";
                case Ware.Scythe: return "scythe";
                case Ware.Shovel: return "shovel";
                case Ware.StrongBeer: return "strong beer";
                case Ware.Snack: return "snack";
                case Ware.Meal: return "meal";
                case Ware.BronzeAxe: return "bronze axe";
                case Ware.CopperOre: return "copper ore";
                case Ware.Copper: return "copper";
                case Ware.TinOre: return "tin ore";
                case Ware.Tin: return "tin";
                case Ware.BronzeBar: return "bronze";
                case Ware.BattleAxe: return "battle axe";
                case Ware.HeavyBattleAxe: return "heavy battle axe";
                case Ware.BroadAxe: return "broad axe";
                case Ware.SharpAxe: return "sharp axe";
                case Ware.WarriorsAxe: return "warriors axe";
                case Ware.Cattle: return "cattle";
                case Ware.WaterFeature: return "water feature";
                case Ware.PottedPlant: return "potted plant";
                case Ware.BathingPool: return "bathing pool";
                case Ware.TrainingStone: return "training stone";
                case Ware.Arrow: return "arrow";
                case Ware.RattleAlarm: return "rattle alarm";
                case Ware.FireWatch: return "fire warning station";
                case Ware.Ferry: return "ferry";
                case Ware.Ship: return "ship";
                case Ware.FishBasin: return "fish basin";
                case Ware.LiveFish: return "living display fish";
                default: return "none";
            }
        }
    }

    /// <summary>Where a piece of gear is worn. A soldier carries one weapon and at most one item per other slot.</summary>
    public enum GearSlot { None = 0, Weapon = 1, Shield = 2, Head = 3, Body = 4 }

    /// <summary>Gear rules shared by the economy (barracks) and the military (combat). Stats live in the military tuning.</summary>
    public static class Gear
    {
        public static readonly ReadOnlyArray<Ware> Attack = new ReadOnlyArray<Ware>(Ware.Sword, Ware.Spear, Ware.Axe, Ware.Bow, Ware.Sling);
        public static readonly ReadOnlyArray<Ware> Defence = new ReadOnlyArray<Ware>(Ware.BigShield, Ware.Helmet, Ware.SmallShield, Ware.Breastplate, Ware.LightArmour);

        public static GearSlot SlotOf(Ware w)
        {
            switch (w)
            {
                case Ware.Sword: case Ware.Spear: case Ware.Axe: case Ware.Bow: case Ware.Sling: return GearSlot.Weapon;
                case Ware.BigShield: case Ware.SmallShield: return GearSlot.Shield;
                case Ware.Helmet: return GearSlot.Head;
                case Ware.Breastplate: case Ware.LightArmour: return GearSlot.Body;
                default: return GearSlot.None;
            }
        }

        /// <summary>A bow needs both hands: no shield with it. Every other weapon takes a shield.</summary>
        public static bool AllowsShield(Ware weapon) => weapon != Ware.Bow;

        public static bool IsRanged(Ware weapon) => weapon == Ware.Bow || weapon == Ware.Sling;
    }

    /// <summary>
    /// What one soldier carries. Weapon is always set (a soldier needs one). Shield, Head and Body are
    /// <see cref="Ware.None"/> when the barracks had none of that slot in stock.
    /// </summary>
    public struct Kit
    {
        public Ware Weapon;
        public Ware Shield;
        public Ware Head;
        public Ware Body;

        public Kit(Ware weapon, Ware shield = Ware.None, Ware head = Ware.None, Ware body = Ware.None)
        { Weapon = weapon; Shield = shield; Head = head; Body = body; }

        public bool IsArmed => Gear.SlotOf(Weapon) == GearSlot.Weapon;

        public override string ToString()
        {
            var s = Wares.Name(Weapon);
            if (Shield != Ware.None) s += " + " + Wares.Name(Shield);
            if (Head != Ware.None) s += " + " + Wares.Name(Head);
            if (Body != Ware.None) s += " + " + Wares.Name(Body);
            return s;
        }
    }
}
