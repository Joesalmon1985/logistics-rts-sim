namespace God.Sim.Unified
{
    /// <summary>
    /// UN0 (contracts 23.4, 23.7): a catalogue definition id: objects <c>1000 + nnn</c> (OBJ-nnn), buildings <c>2000 + nnn</c>
    /// (BLD-nnn). Immutable once assigned; aliases map names to ids; a definition id, never an instance id.
    /// </summary>
    public static class CatId
    {
        public const ushort None = 0, ObjectBase = 1000, BuildingBase = 2000, ObjectMax = 1999, BuildingMax = 2999;

        public static ushort Object(int nnn) => (ushort)(ObjectBase + nnn);
        public static ushort Building(int nnn) => (ushort)(BuildingBase + nnn);
        public static bool IsObject(ushort id) => id > ObjectBase && id <= ObjectMax;
        public static bool IsBuilding(ushort id) => id > BuildingBase && id <= BuildingMax;
        /// <summary>The workbook row number (OBJ-nnn or BLD-nnn), 0 for none.</summary>
        public static int Row(ushort id) => IsObject(id) ? id - ObjectBase : IsBuilding(id) ? id - BuildingBase : 0;
        /// <summary>"OBJ-044", "BLD-012" (the manifest's form).</summary>
        public static string Code(ushort id) => IsObject(id) ? "OBJ-" + Row(id).ToString("D3") : IsBuilding(id) ? "BLD-" + Row(id).ToString("D3") : "none";
    }

    /// <summary>
    /// UN0 (contracts 23.7): the physics effect kinds a catalogue interaction row may name. Append-only; 31-39 and 42-63 reserved (D30: 27 Shoot, 28 Inscribe, 29 ReadRecord, 30 Sound, 40 Transport, 41 Capture).
    /// Owners: UN1 (1, 2), UN3b (3-11, 19, 20), UN4 (12-14), UN7 (15), UN8a (16-18). Dispatch: <see cref="EffectRegistry"/>.
    /// </summary>
    public enum EffectKind : byte
    {
        None = 0, Forage = 1, DrinkWash = 2, Eat = 3, NeedRelief = 4, CollectRaw = 5, Deposit = 6, Install = 7, Occupy = 8,
        WorkInput = 9, RecipeWork = 10, Fuel = 11, PlaceSite = 12, Contribute = 13, Labour = 14, HoldOut = 15, Strike = 16,
        Equip = 17, Treat = 18, Relieve = 19, Play = 20,
        /// <summary>P1 / R90.1: a live raw animal follows the person on a lead (A ware, B units, C collection building).</summary>
        Herd = 21,
        /// <summary>P2-2: draw water into a carried vessel at a fresh water point (A the Water ware, B units one vessel holds; Source Tool = the vessel).</summary>
        Fill = 22,
        /// <summary>P2-3: plant a crop recipe at a Field building (A the recipe id, 0 = by the control's design; inputs from the WorkInput bin; the row's Ticks 0 = the recipe's labour).</summary>
        Plant = 23,
        /// <summary>P2-3: tend one growing crop at a Field building, at most once a day (A the tends that give the full yield).</summary>
        Tend = 24,
        /// <summary>P2-3: harvest the ripe crop of a Field building into its output bin (A the tends that give the full yield, 0 = always full).</summary>
        Harvest = 25,
        /// <summary>D27 batch C: practise fighting (A 0 strike, 1 evasion; B practice points gained, up to <see cref="TrainHandler.Cap"/>;
        /// C Energy pressure the session costs). A blow reads the practice (<see cref="TrainHandler.PerPoint"/> points per attack point).</summary>
        Train = 26,
        /// <summary>D30 WP1: a ranged shot (A the ammunition ware, B the units one shot spends, 1 if 0). <c>USE</c> of the launcher (the
        /// row's Source) on a person within the row's Reach (the range): one unit of the ammunition leaves the carry and lands on the
        /// target's node (moved, never destroyed: it can be picked up again), and the target takes a blow of the launcher's
        /// <c>StrikeAttack</c> (plus strike practice), less its worn armour, cover and evasion, as a melee blow does.</summary>
        Shoot = 27,
        /// <summary>D30 WP2 (UN3b): mark a record on a carried token: A 0 the place at a node (its node and the class of what stands there), 1 a lot (its node, ware, count).</summary>
        Inscribe = 28,
        /// <summary>D30 WP2 (UN3b): read a carried token: the reader's place memory takes its record.</summary>
        ReadRecord = 29,
        /// <summary>D30 WP2 (UN3b): a physical alarm: everyone within A nodes is woken, gains B Safety pressure and remembers the alarm's place.</summary>
        Sound = 30,
        /// <summary>D30 catalogue B: a vessel carries its operator, their carry and its hold to another berth over water (A medium: 1 water;
        /// B ticks per water node; C the vessel's object CatId; target: the destination berth's node). Numbered 40 (not 27) so a
        /// parallel catalogue batch's new kinds cannot collide; <see cref="TransportHandler"/>.</summary>
        Transport = 40,
        /// <summary>D30 catalogue B: a living animal (A its ware). On a RawNode target it is captured alive (B units of the node's stock,
        /// C the collector building as CollectRaw) with water in a carried vessel; on a Fixture target the row needs that animal kept in
        /// the fixture's container with water (B 0, C 0); <see cref="CaptureHandler"/>, <see cref="LiveAnimals"/>.</summary>
        Capture = 41,
    }

    /// <summary>UN0 (contracts 23.7): what the actor must hold to use an interaction row.</summary>
    public enum SourceReq : byte { EmptyHand = 0, Ware = 1, Class = 2, Tool = 3, Any = 4 }

    /// <summary>UN0 (contracts 23.7): one effect of an interaction row: kind and three data arguments (meaning per kind, owner's doc).</summary>
    public readonly struct EffectDef
    {
        public readonly EffectKind Kind;
        public readonly short A, B, C;

        public EffectDef(EffectKind kind, short a = 0, short b = 0, short c = 0) { Kind = kind; A = a; B = b; C = c; }
    }

    /// <summary>
    /// UN0 (contracts 23.7): one interaction row: <c>USE(source, target, slot)</c> matches it when the target's kind and catalogue
    /// id equal <see cref="TargetKind"/>/<see cref="TargetCat"/> (<see cref="CatId.None"/> = any of that kind), the slot matches (0
    /// = first matching row) and the source meets <see cref="Source"/> (<see cref="SourceArg"/>: the ware, class or tool CatId).
    /// <see cref="Reach"/> in lattice nodes, <see cref="Ticks"/> the duration.
    /// </summary>
    public sealed class InteractionDef
    {
        public readonly TargetKind TargetKind;
        public readonly ushort TargetCat;
        public readonly byte Slot;
        public readonly SourceReq Source;
        public readonly int SourceArg;
        public readonly byte Reach;
        public readonly int Ticks;
        public readonly ReadOnlyArray<EffectDef> Effects;

        public InteractionDef(TargetKind targetKind, ushort targetCat, byte slot, SourceReq source, int sourceArg, byte reach, int ticks, params EffectDef[] effects)
        {
            TargetKind = targetKind; TargetCat = targetCat; Slot = slot; Source = source; SourceArg = sourceArg; Reach = reach; Ticks = ticks;
            Effects = new ReadOnlyArray<EffectDef>(effects ?? new EffectDef[0]);
        }
    }

    /// <summary>A ware and a count (a material, a recipe input or output).</summary>
    public readonly struct WareQty
    {
        public readonly Ware Ware;
        public readonly short Count;
        /// <summary>D30 WP1 (food accounting): on a recipe output of a food, the servings (units) one batch yields under the explicit
        /// food accounting (<c>D18.FoodAccounting</c> 1); 0 elsewhere. The historical accounting ignores it (count x the runner's portions).</summary>
        public readonly short Servings;

        public WareQty(Ware ware, short count) { Ware = ware; Count = count; Servings = 0; }
        public WareQty(Ware ware, short count, short servings) { Ware = ware; Count = count; Servings = servings; }
    }

    /// <summary>
    /// A tool's speed multiplier (permille) for one effect kind. P2-4 (P2_TIERS_DESIGN 3.1): <see cref="Target"/> 0 applies to every row
    /// with that effect; otherwise only where the resolved target's catalogue id (a building, a raw object) or the selected recipe id
    /// equals it (the generator emits one entry per catalogue target). The multiplier applies after the recipe's labour ticks.
    /// </summary>
    public readonly struct ToolMul
    {
        public readonly EffectKind Effect;
        public readonly short Permille;
        public readonly ushort Target;

        public ToolMul(EffectKind effect, short permille, ushort target = 0) { Effect = effect; Permille = permille; Target = target; }
    }

    /// <summary>UN0 (contracts 23.7): an object type (OBJ-nnn): its ware, physical numbers and the interactions it offers.</summary>
    public sealed class ObjectDef
    {
        public readonly ushort CatId;
        public readonly Ware Ware;
        public readonly bool Unique;
        public readonly short Weight;
        public readonly short Nutrition;
        public readonly short StrikeAttack;
        public readonly short Defence;
        public readonly ReadOnlyArray<ToolMul> ToolMultiplier;
        public readonly ReadOnlyArray<InteractionDef> Interactions;
        /// <summary>P2-4b (D25.19): the uses a made unit of this tool lasts (0: it never wears). A use whose tool multiplier applied costs one.</summary>
        public readonly short Uses;
        /// <summary>D30 WP1 (food accounting): the days a made unit of this food keeps once produced, under the explicit food accounting
        /// (<c>D18.FoodAccounting</c> 1; 0: the historical rule of <c>PhysFx.KeepDays</c>). Provisional values in the catalogue.</summary>
        public readonly short KeepDays;

        public ObjectDef(ushort catId, Ware ware, bool unique, short weight, short nutrition, short strikeAttack, short defence,
            ToolMul[] toolMultiplier, InteractionDef[] interactions, short uses = 0, short keepDays = 0)
        {
            CatId = catId; Ware = ware; Unique = unique; Weight = weight; Nutrition = nutrition; StrikeAttack = strikeAttack; Defence = defence;
            ToolMultiplier = new ReadOnlyArray<ToolMul>(toolMultiplier ?? new ToolMul[0]);
            Interactions = new ReadOnlyArray<InteractionDef>(interactions ?? new InteractionDef[0]);
            Uses = uses; KeepDays = keepDays;
        }
    }

    /// <summary>UN0 (contracts 23.7): one level of a building: labour, materials and what the finished level offers.</summary>
    public sealed class BuildingLevelDef
    {
        public readonly int Labour;
        public readonly ReadOnlyArray<WareQty> Materials;
        public readonly int Storage;
        public readonly byte SleepSpots;
        public readonly byte FixtureSlots;
        public readonly Ware CollectWare;
        public readonly byte CollectRadius;
        /// <summary>P2-3: the crops a <see cref="Capabilities.Field"/> building of this level grows at once (0: none).</summary>
        public readonly byte Plots;
        /// <summary>D27 WP2 (batch A): the units one collection at a collector of this level yields (0: the collect row's B, as before).
        /// A deep mine is a level of its mine with a larger yield per collect (same labour, same deposit).</summary>
        public readonly byte CollectUnits;
        /// <summary>D27 WP2 (batch C): cover. A person occupying this level (any of its places) takes this much off every blow's attack,
        /// after worn armour (at least 1 lands). 0: none.</summary>
        public readonly byte Defence;
        /// <summary>D27 WP2 (batch C): vantage. A person occupying this level perceives this many nodes further. 0: none.</summary>
        public readonly byte Vantage;

        public BuildingLevelDef(int labour, WareQty[] materials, int storage, byte sleepSpots, byte fixtureSlots, Ware collectWare, byte collectRadius, byte plots = 0, byte collectUnits = 0, byte defence = 0, byte vantage = 0)
        {
            Labour = labour; Materials = new ReadOnlyArray<WareQty>(materials ?? new WareQty[0]); Storage = storage; SleepSpots = sleepSpots;
            FixtureSlots = fixtureSlots; CollectWare = collectWare; CollectRadius = collectRadius; Plots = plots; CollectUnits = collectUnits; Defence = defence; Vantage = vantage;
        }
    }

    /// <summary>UN0 (contracts 23.7): where a design may be placed (the row rule; UN4 evaluates it).</summary>
    public enum PlacementRule : byte { Any = 0, Land = 1, Coast = 2, Terrain = 3, InSettlement = 4, Settlement = 5, Road = 6 }

    /// <summary>UN0 (contracts 23.7): what a finished building physically offers (flags).</summary>
    [System.Flags]
    public enum Capabilities : ushort
    {
        None = 0, Storage = 1, Sleep = 2, Fixtures = 4, Workstation = 8, Collect = 16, Hearth = 32, Water = 64, Sanitation = 128, Shelter = 256,
        /// <summary>P2-3: crops grow here over days (plots per level, a WorkInput bin for the seed and a WorkOutput bin for the harvest).</summary>
        Field = 512,
    }

    /// <summary>UN0 (contracts 23.7): a recipe at a station: inputs, outputs, labour ticks. <see cref="ToolBonus"/> is unused (always 0):
    /// since P2-4 a tool's effect on a recipe is its <see cref="ToolMul"/> with the recipe (or station) as target.
    /// <para>P2-3: <see cref="GrowTicks"/> &gt; 0 makes it a crop of a Field building: planted (inputs spent, <see cref="LabourTicks"/> of
    /// work), it ripens after GrowTicks of elapsed time with no work, and is harvested. P2-3c: <see cref="MinLevel"/> &gt; 1 runs only at a
    /// building of that level or above (an upgrade's recipes).</para></summary>
    public sealed class RecipeDef
    {
        public readonly ushort Id;
        public readonly ushort Station;
        public readonly ReadOnlyArray<WareQty> Inputs;
        public readonly ReadOnlyArray<WareQty> Outputs;
        public readonly int LabourTicks;
        public readonly short ToolBonus;
        /// <summary>P2-3: ticks from planting to ripeness (0: not a crop, a workstation recipe).</summary>
        public readonly int GrowTicks;
        /// <summary>P2-3c: the lowest building level that runs it (0 or 1: every level).</summary>
        public readonly byte MinLevel;

        public RecipeDef(ushort id, ushort station, WareQty[] inputs, WareQty[] outputs, int labourTicks, short toolBonus, int growTicks = 0, byte minLevel = 0)
        {
            Id = id; Station = station; Inputs = new ReadOnlyArray<WareQty>(inputs ?? new WareQty[0]); Outputs = new ReadOnlyArray<WareQty>(outputs ?? new WareQty[0]);
            LabourTicks = labourTicks; ToolBonus = toolBonus; GrowTicks = growTicks; MinLevel = minLevel;
        }

        /// <summary>P2-3: a crop (grown at a Field building), not a workstation recipe.</summary>
        public bool Crop => GrowTicks > 0;
    }

    /// <summary>P2-1 (D25.14): how a secondary deposit's stock behaves. Primary raw nodes (0) are the Catan dice books.</summary>
    public enum DepositKind : byte { Primary = 0, Regenerating = 1, Finite = 2 }

    /// <summary>
    /// P2-1 (D25.14, P2_TIERS_DESIGN 2.1): a secondary deposit a collection building extracts (reed on wetland, coal and granite on
    /// mountain). World generation places <see cref="NodesPerHex"/> deposit nodes of <see cref="Ware"/> on every hex of terrain
    /// <see cref="Terrain"/> (a hex carries the deposit with <see cref="HexPermille"/>); they are raw nodes outside the dice books.
    /// <see cref="DepositKind.Regenerating"/>: start <see cref="Start"/>, regrows <see cref="RegenPerDay"/> units a day up to
    /// <see cref="Cap"/>; <see cref="DepositKind.Finite"/>: starts at <see cref="Cap"/> and never regrows. <see cref="FoodPerUnits"/>
    /// n &gt; 0: every n units extracted need one food unit from the collector building's store, eaten by the collecting person.
    /// </summary>
    public sealed class DepositDef
    {
        public readonly Ware Ware;
        public readonly DepositKind Kind;
        public readonly byte Terrain;
        public readonly byte NodesPerHex;
        public readonly short HexPermille;
        public readonly short Cap;
        public readonly short Start;
        public readonly short RegenPerDay;
        public readonly short FoodPerUnits;

        public DepositDef(Ware ware, DepositKind kind, byte terrain, byte nodesPerHex, short hexPermille, short cap, short start, short regenPerDay, short foodPerUnits)
        {
            Ware = ware; Kind = kind; Terrain = terrain; NodesPerHex = nodesPerHex; HexPermille = hexPermille; Cap = cap; Start = start;
            RegenPerDay = regenPerDay; FoodPerUnits = foodPerUnits;
        }
    }

    /// <summary>UN0 (contracts 23.7): a building type (BLD-nnn): levels, placement, capabilities, interactions and recipes.</summary>
    public sealed class BuildingDef
    {
        public readonly ushort CatId;
        public readonly ReadOnlyArray<BuildingLevelDef> Levels;
        public readonly PlacementRule Placement;
        /// <summary>The argument of the placement rule (a terrain kind for <see cref="PlacementRule.Terrain"/>).</summary>
        public readonly byte PlacementArg;
        public readonly Capabilities Capabilities;
        public readonly ReadOnlyArray<InteractionDef> Interactions;
        public readonly ReadOnlyArray<RecipeDef> Recipes;
        /// <summary>P2-1: the secondary deposit this collection building extracts (null: it collects primary raw nodes only).</summary>
        public readonly DepositDef Deposit;

        public BuildingDef(ushort catId, BuildingLevelDef[] levels, PlacementRule placement, byte placementArg, Capabilities capabilities,
            InteractionDef[] interactions, RecipeDef[] recipes, DepositDef deposit = null)
        {
            CatId = catId; Levels = new ReadOnlyArray<BuildingLevelDef>(levels ?? new BuildingLevelDef[0]); Placement = placement; PlacementArg = placementArg;
            Capabilities = capabilities; Interactions = new ReadOnlyArray<InteractionDef>(interactions ?? new InteractionDef[0]);
            Recipes = new ReadOnlyArray<RecipeDef>(recipes ?? new RecipeDef[0]);
            Deposit = deposit;
        }
    }
}
