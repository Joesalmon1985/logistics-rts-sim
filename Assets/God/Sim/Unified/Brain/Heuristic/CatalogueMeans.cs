using System.Collections.Generic;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>One way to lower a need channel, read from a catalogue interaction row (or the SLEEP primitive).</summary>
    public sealed class NeedMeans
    {
        public NeedChannel Channel;
        /// <summary>Relief in pressure points per use (per row period for an Occupy row).</summary>
        public int Amount;
        /// <summary>True when the relief repeats while the body stays (an Occupy row).</summary>
        public bool Periodic;
        /// <summary>The row's target kind and catalogue id (Self for eating), or None for the SLEEP primitive.</summary>
        public TargetKind Kind;
        public ushort Cat;
        public InteractionDef Row;
        /// <summary>The ware the row consumes from the hand (eating), else None.</summary>
        public Ware Source;
    }

    /// <summary>One way to come to hold a ware: a forage or raw-collection row (the producing interaction), or a recipe at a station.</summary>
    public sealed class WareMeans
    {
        public Ware Ware;
        public int Units;
        public EffectKind Effect;
        /// <summary>P1 / R90.1: a Herd row (planned as a raw collection; the animal is led with empty hands, its weight is not carried).</summary>
        public bool Led;
        public TargetKind Kind;
        public ushort Cat;
        public InteractionDef Row;
        /// <summary>A completed building of this design must lie within <see cref="Radius"/> of the source (CollectRaw's C), 0 none.</summary>
        public ushort NeedsBuilding;
        public int Radius;
        /// <summary>A recipe producing the ware (station, inputs), else null.</summary>
        public RecipeDef Recipe;
        /// <summary>P2-2: a Fill row (water drawn at a point): the vessel ware that must be carried (Source Tool); <see cref="Units"/> is what one holds.</summary>
        public Ware Vessel;
    }

    /// <summary>What a design asks and offers (level 1): placement rule, labour, materials, the rows that place, labour and contribute, what it collects and stores.</summary>
    public sealed class DesignMeans
    {
        public ushort Design;
        public PlacementRule Rule;
        public byte RuleArg;
        public int Labour;
        public ReadOnlyArray<WareQty> Materials;
        public InteractionDef PlaceRow, LabourRow;
        public readonly List<InteractionDef> ContributeRows = new List<InteractionDef>();
        public Ware Collects;
        public int Radius;
        public int Storage;
        public InteractionDef DepositRow;
        /// <summary>The need reliefs of occupying the finished building.</summary>
        public readonly List<NeedMeans> Occupy = new List<NeedMeans>();
        /// <summary>S2: the rows that lay out a recipe input, work a recipe, install a furnishing; the upgrade row per level (index = level).</summary>
        public InteractionDef WorkInputRow, RecipeRow, InstallRow;
        public readonly InteractionDef[] UpgradeRow = new InteractionDef[8];
        public ReadOnlyArray<BuildingLevelDef> Levels;
        public InteractionDef ToolLabourRow; public Ware LabourTool;
        public bool Fixtures;
        /// <summary>R132 (D27.5): a Field design's empty-hand Plant, Tend and Harvest rows and its first crop recipe (null when none).</summary>
        public InteractionDef PlantRow, TendRow, HarvestRow;
        public RecipeDef Crop;
    }

    /// <summary>S2: a row a carried tool makes faster (same target and effect as the empty-hand row).</summary>
    public sealed class ToolRow
    {
        public TargetKind Kind;
        public ushort Cat;
        public EffectKind Effect;
        public Ware Tool;
        public int Permille;
        public InteractionDef Row;
    }

    /// <summary>
    /// D14 heuristic brain: the means-ends tables the backward-chaining planner reads, built <b>once from the generated catalogue
    /// only</b> (objects, buildings, interaction rows, recipes). Nothing here names a particular object or building: a new row with
    /// a known effect kind becomes reasoned about by being in the catalogue (the person still has to know a design or recipe to use it).
    /// The SLEEP primitive is the one non-catalogue means (Energy), because sleeping is a body control, not an interaction row.
    /// An instance per policy (no mutable static state).
    /// </summary>
    public sealed partial class CatalogueMeans
    {
        public readonly List<NeedMeans>[] ByNeed = new List<NeedMeans>[NeedChannels.Count];
        public readonly Dictionary<int, List<WareMeans>> ByWare = new Dictionary<int, List<WareMeans>>();
        public readonly List<DesignMeans> Designs = new List<DesignMeans>();
        /// <summary>Every ware a CollectRaw row produces (the raw wares), in catalogue order.</summary>
        public readonly List<Ware> RawWares = new List<Ware>();
        /// <summary>P1 / R90.1: raw wares that are led (Herd rows), not carried.</summary>
        public readonly List<Ware> LedWares = new List<Ware>();
        /// <summary>Every ware with nutrition that a Forage row produces (forage foods), in catalogue order.</summary>
        public readonly List<Ware> ForageFoods = new List<Ware>();
        /// <summary>The fresh-water catalogue object (the row set USE on any water point resolves to).</summary>
        public readonly ushort WaterCat;
        /// <summary>S2: every ware eaten for nutrition (forage and manufactured food), in catalogue order.</summary>
        public readonly List<Ware> Foods = new List<Ware>();
        /// <summary>S2: furnishings (a Fixture Occupy row with need reliefs): ware -> its reliefs.</summary>
        public readonly Dictionary<int, List<NeedMeans>> Furnishing = new Dictionary<int, List<NeedMeans>>();
        /// <summary>S2: rows a carried tool shortens, and per tool ware its multiplier rows.</summary>
        public readonly List<ToolRow> ToolRows = new List<ToolRow>();
        /// <summary>S2: wares some recipe produces (catalogue order).</summary>
        public readonly List<Ware> Made = new List<Ware>();
        /// <summary>D28 batch 3 (LevelPlans): the recipes that run only at a building's higher level (MinLevel &gt; 1, not crops), by output
        /// ware, and the wares they make; kept apart from <see cref="Producers"/> so that nothing reads them unless the switch is on.</summary>
        public readonly Dictionary<int, List<WareMeans>> LevelByWare = new Dictionary<int, List<WareMeans>>();
        public readonly List<Ware> LevelMade = new List<Ware>();
        public List<WareMeans> LevelProducers(Ware w) => LevelByWare.TryGetValue((int)w, out var l) ? l : Empty;
        /// <summary>S3: per food ware, its row for USE on another person (feeding), by ware.</summary>
        public readonly Dictionary<int, InteractionDef> FeedRows = new Dictionary<int, InteractionDef>();
        /// <summary>E1: goods used on oneself for a need (a Self row with the ware as its source: NeedRelief, Play, Treat), ware -> reliefs.</summary>
        public readonly Dictionary<int, List<NeedMeans>> SelfUse = new Dictionary<int, List<NeedMeans>>();
        /// <summary>E1: goods worn (a Self Equip row: A the need channel, B permille of its rise removed while worn), ware -> the means.</summary>
        public readonly Dictionary<int, NeedMeans> Worn = new Dictionary<int, NeedMeans>();

        public CatalogueMeans()
        {
            for (int c = 0; c < ByNeed.Length; c++) ByNeed[c] = new List<NeedMeans>();
            ByNeed[(int)NeedChannel.Energy].Add(new NeedMeans { Channel = NeedChannel.Energy, Amount = 1000, Kind = TargetKind.None });
            foreach (var o in Catalogue.Objects)
            {
                if (o.Ware == Ware.Water) WaterCat = o.CatId;
                foreach (var r in o.Interactions) AddRow(r, o.CatId, o);
                foreach (var r in o.Interactions)
                {
                    if (r.Source == SourceReq.Tool) AddToolRow(r, o.CatId);
                    if (r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Eat && o.Nutrition > 0 && !Foods.Contains(o.Ware)) Foods.Add(o.Ware);
                    // E1b: a fixture whose own row relieves a need without occupying it (a latrine, an ornament) is a furnishing too
                    if (r.TargetKind == TargetKind.Fixture && r.Source == SourceReq.EmptyHand && r.Effects.Count > 0 && (r.Effects[0].Kind == EffectKind.Relieve || r.Effects[0].Kind == EffectKind.NeedRelief)
                        && r.Effects[0].A >= 0 && r.Effects[0].A < NeedChannels.Count && r.Effects[0].B > 0 && !Furnishing.ContainsKey((int)o.Ware))
                        Furnishing[(int)o.Ware] = new List<NeedMeans> { new NeedMeans { Channel = (NeedChannel)r.Effects[0].A, Amount = r.Effects[0].B, Kind = TargetKind.Fixture, Cat = o.CatId, Row = r } };
                    if (r.TargetKind == TargetKind.Fixture && r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.Occupy)
                    {
                        var l = new List<NeedMeans>();
                        foreach (var e in r.Effects)
                            if (e.Kind == EffectKind.NeedRelief && e.A >= 0 && e.A < NeedChannels.Count) l.Add(new NeedMeans { Channel = (NeedChannel)e.A, Amount = e.B, Periodic = true, Kind = TargetKind.Fixture, Cat = o.CatId, Row = r });
                        if (l.Count > 0) Furnishing[(int)o.Ware] = l;
                    }
                }
            }
            // D26 (R123): the bare-hands Self rows (play, rest) are means of their need with nothing in hand (after every catalogue row)
            foreach (var r in PrimitiveRows.All)
            {
                if (r.Effects.Count == 0) continue;
                var e0 = r.Effects[0];
                int ch = e0.Kind == EffectKind.Play ? (int)NeedChannel.Fun : e0.Kind == EffectKind.NeedRelief ? e0.A : -1;
                int amount = e0.Kind == EffectKind.Play ? e0.A : e0.B;
                if (ch >= 0 && ch < NeedChannels.Count && amount > 0)
                    ByNeed[ch].Add(new NeedMeans { Channel = (NeedChannel)ch, Amount = amount, Kind = TargetKind.Self, Cat = 0, Row = r, Source = Ware.None });
            }
            foreach (var b in Catalogue.Buildings)
            {
                var d = new DesignMeans { Design = b.CatId, Rule = b.Placement, RuleArg = b.PlacementArg };
                if (b.Levels.Count > 0)
                {
                    var l = b.Levels[0];
                    d.Labour = l.Labour; d.Materials = l.Materials; d.Collects = l.CollectWare; d.Radius = l.CollectRadius; d.Storage = l.Storage;
                }
                foreach (var r in b.Interactions)
                {
                    if (r.Effects.Count == 0) continue;
                    var k = r.Effects[0].Kind;
                    if (r.TargetKind == TargetKind.Placement && k == EffectKind.PlaceSite && r.Effects[0].B == 1) d.PlaceRow = r;
                    else if (r.TargetKind == TargetKind.Site && k == EffectKind.Labour && r.Source == SourceReq.EmptyHand) d.LabourRow = r;
                    else if (r.TargetKind == TargetKind.Site && k == EffectKind.Contribute) d.ContributeRows.Add(r);
                    else if (r.TargetKind == TargetKind.Building && k == EffectKind.Deposit && d.DepositRow == null) d.DepositRow = r;
                    AddRow(r, b.CatId, null);
                    if (r.TargetKind == TargetKind.Building && k == EffectKind.Occupy)
                        foreach (var e in r.Effects)
                            if (e.Kind == EffectKind.NeedRelief && e.A >= 0 && e.A < NeedChannels.Count)
                                d.Occupy.Add(new NeedMeans { Channel = (NeedChannel)e.A, Amount = e.B, Periodic = true, Kind = TargetKind.Building, Cat = b.CatId, Row = r });
                }
                foreach (var rc in b.Recipes)
                {
                    // P2-3: a crop is planted, tended and harvested over days, not worked at a bench; P2-3c: an upgrade's recipe needs a
                    // level the planner does not build for. Neither is a one-visit RecipeWork means (no minimal step yet: recorded gap)
                    if (!rc.Crop && rc.MinLevel > 1)
                        foreach (var w in rc.Outputs)
                        {
                            if (!LevelByWare.TryGetValue((int)w.Ware, out var ll)) { ll = new List<WareMeans>(); LevelByWare[(int)w.Ware] = ll; }
                            ll.Add(new WareMeans { Ware = w.Ware, Units = w.Count, Effect = EffectKind.RecipeWork, Kind = TargetKind.Building, Cat = b.CatId, Recipe = rc });
                            if (!LevelMade.Contains(w.Ware)) LevelMade.Add(w.Ware);
                        }
                    if (rc.Crop || rc.MinLevel > 1) continue;
                    foreach (var w in rc.Outputs)
                    {
                        Add(new WareMeans { Ware = w.Ware, Units = w.Count, Effect = EffectKind.RecipeWork, Kind = TargetKind.Building, Cat = b.CatId, Recipe = rc });
                        if (!Made.Contains(w.Ware)) Made.Add(w.Ware);
                    }
                }
                foreach (var rc in b.Recipes) if (rc.Crop && rc.MinLevel <= 1 && d.Crop == null) d.Crop = rc;
                d.Levels = b.Levels;
                d.Fixtures = (b.Capabilities & Capabilities.Fixtures) != 0;
                foreach (var r in b.Interactions)
                {
                    if (r.Effects.Count == 0) continue;
                    var e0 = r.Effects[0];
                    if (r.TargetKind == TargetKind.Building && e0.Kind == EffectKind.WorkInput && d.WorkInputRow == null) d.WorkInputRow = r;
                    else if (r.TargetKind == TargetKind.Building && e0.Kind == EffectKind.RecipeWork && r.Source == SourceReq.EmptyHand && d.RecipeRow == null) d.RecipeRow = r;
                    else if (r.TargetKind == TargetKind.Building && e0.Kind == EffectKind.Install && e0.A == 0 && d.InstallRow == null) d.InstallRow = r;
                    else if (r.TargetKind == TargetKind.Building && e0.Kind == EffectKind.PlaceSite && e0.B >= 2 && e0.B < d.UpgradeRow.Length) d.UpgradeRow[e0.B] = r;
                    if (r.Source == SourceReq.Tool) AddToolRow(r, b.CatId);
                    if (r.TargetKind == TargetKind.Building && r.Source == SourceReq.EmptyHand)
                    {
                        if (e0.Kind == EffectKind.Plant && d.PlantRow == null) d.PlantRow = r;
                        else if (e0.Kind == EffectKind.Tend && d.TendRow == null) d.TendRow = r;
                        else if (e0.Kind == EffectKind.Harvest && d.HarvestRow == null) d.HarvestRow = r;
                    }
                    if (r.Source == SourceReq.Tool && r.TargetKind == TargetKind.Site && e0.Kind == EffectKind.Labour && d.ToolLabourRow == null)
                    { d.ToolLabourRow = r; var to = Catalogue.Object((ushort)r.SourceArg); d.LabourTool = to != null ? to.Ware : Ware.None; }
                }
                Designs.Add(d);
            }
        }

        private void AddRow(InteractionDef r, ushort owner, ObjectDef o)
        {
            if (r.Effects.Count == 0) return;
            var e0 = r.Effects[0];
            switch (e0.Kind)
            {
                case EffectKind.DrinkWash:
                    // A: 0 drink (Thirst), 1 wash (Hygiene); B the relief. P2-2: a Self row uses carried water (its source ware, planned
                    // like a food: carried, else obtained by filling a vessel); a fixture row uses an installed container's water
                    if (e0.A > 1) break; // D27: A 2, the fixture's own use of its water, relieves nobody's Thirst or Hygiene
                    ByNeed[e0.A == 0 ? (int)NeedChannel.Thirst : (int)NeedChannel.Hygiene].Add(new NeedMeans { Channel = e0.A == 0 ? NeedChannel.Thirst : NeedChannel.Hygiene, Amount = e0.B, Kind = r.TargetKind,
                        Cat = r.TargetKind == TargetKind.Self ? (ushort)0 : owner, Row = r, Source = r.TargetKind == TargetKind.Self && r.Source == SourceReq.Ware ? (Ware)r.SourceArg : Ware.None });
                    break;
                case EffectKind.Fill:
                    // P2-2: water drawn into a carried vessel (the row's source tool) at a fresh point; B units one vessel holds
                    if (o == null || r.Source != SourceReq.Tool || r.SourceArg != o.CatId || e0.B <= 0) break;
                    Add(new WareMeans { Ware = (Ware)e0.A, Units = e0.B, Effect = EffectKind.Fill, Kind = r.TargetKind, Cat = r.TargetCat, Row = r, Vessel = o.Ware });
                    break;
                case EffectKind.Eat:
                    // S3: a food used on another person (the feed row) is a means of caring for that person, not of its own hunger
                    if (o != null && o.Nutrition > 0 && r.Source == SourceReq.Ware && r.TargetKind == TargetKind.Npc) { FeedRows[(int)o.Ware] = r; break; }
                    if (o != null && o.Nutrition > 0 && r.Source == SourceReq.Ware)
                        ByNeed[(int)NeedChannel.Hunger].Add(new NeedMeans { Channel = NeedChannel.Hunger, Amount = o.Nutrition, Kind = TargetKind.Self, Cat = owner, Row = r, Source = (Ware)r.SourceArg });
                    break;
                case EffectKind.Relieve:
                    // E1b: relieving oneself (A the channel, B the relief): at a fixture (a latrine) or where one stands (an empty-hand Self row)
                    if (e0.A < 0 || e0.A >= NeedChannels.Count || e0.B <= 0 || r.Source != SourceReq.EmptyHand) break;
                    if (r.TargetKind == TargetKind.Fixture || r.TargetKind == TargetKind.Self)
                        ByNeed[e0.A].Add(new NeedMeans { Channel = (NeedChannel)e0.A, Amount = e0.B, Kind = r.TargetKind, Cat = r.TargetKind == TargetKind.Self ? (ushort)0 : owner, Row = r });
                    break;
                case EffectKind.NeedRelief when r.TargetKind == TargetKind.Fixture && r.Source == SourceReq.EmptyHand:
                    // E1b: a fixture looked at or used in place (an installed ornament)
                    if (e0.A >= 0 && e0.A < NeedChannels.Count && e0.B > 0) ByNeed[e0.A].Add(new NeedMeans { Channel = (NeedChannel)e0.A, Amount = e0.B, Kind = TargetKind.Fixture, Cat = owner, Row = r });
                    break;
                case EffectKind.NeedRelief:
                case EffectKind.Play:
                case EffectKind.Treat:
                {
                    // E1: a good used on oneself for a need (its own ware as the source): a means of that need, and a good worth having
                    if (o == null || r.TargetKind != TargetKind.Self || r.Source != SourceReq.Ware || r.SourceArg != (int)o.Ware) break;
                    int ch = e0.Kind == EffectKind.Play ? (int)NeedChannel.Fun : e0.A;
                    int amount = e0.Kind == EffectKind.Play ? e0.A : e0.B;
                    if (ch < 0 || ch >= NeedChannels.Count || amount <= 0) break;
                    var nm = new NeedMeans { Channel = (NeedChannel)ch, Amount = amount, Kind = TargetKind.Self, Cat = owner, Row = r, Source = o.Ware };
                    ByNeed[ch].Add(nm);
                    if (!SelfUse.TryGetValue((int)o.Ware, out var su)) SelfUse[(int)o.Ware] = su = new List<NeedMeans>();
                    su.Add(nm);
                    break;
                }
                case EffectKind.Equip:
                    // E1: a worn good (A the channel it protects, B the permille of its rise removed)
                    if (o != null && r.TargetKind == TargetKind.Self && e0.A >= 0 && e0.A < NeedChannels.Count && e0.B > 0)
                        Worn[(int)o.Ware] = new NeedMeans { Channel = (NeedChannel)e0.A, Amount = e0.B, Kind = TargetKind.Self, Cat = owner, Row = r, Source = o.Ware };
                    break;
                case EffectKind.Occupy:
                    foreach (var e in r.Effects)
                        if (e.Kind == EffectKind.NeedRelief && e.A >= 0 && e.A < NeedChannels.Count)
                            ByNeed[e.A].Add(new NeedMeans { Channel = (NeedChannel)e.A, Amount = e.B, Periodic = true, Kind = r.TargetKind, Cat = owner, Row = r });
                    break;
                case EffectKind.Forage:
                    Add(new WareMeans { Ware = (Ware)e0.A, Units = e0.B > 0 ? e0.B : 1, Effect = EffectKind.Forage, Kind = r.TargetKind, Cat = owner, Row = r });
                    if (o != null && o.Nutrition > 0 && !ForageFoods.Contains((Ware)e0.A)) ForageFoods.Add((Ware)e0.A);
                    break;
                case EffectKind.CollectRaw:
                case EffectKind.Herd:
                    if (r.Source != SourceReq.EmptyHand) break; // tool rows only shorten the same collection
                    var bd = Catalogue.Building((ushort)e0.C);
                    int radius = bd != null && bd.Levels.Count > 0 ? bd.Levels[0].CollectRadius : 0;
                    bool led = e0.Kind == EffectKind.Herd;
                    Add(new WareMeans { Ware = (Ware)e0.A, Units = e0.B > 0 ? e0.B : 1, Effect = EffectKind.CollectRaw, Led = led, Kind = r.TargetKind, Cat = owner, Row = r, NeedsBuilding = (ushort)e0.C, Radius = radius });
                    if (led && !LedWares.Contains((Ware)e0.A)) LedWares.Add((Ware)e0.A);
                    if (!RawWares.Contains((Ware)e0.A)) RawWares.Add((Ware)e0.A);
                    break;
            }
        }

        /// <summary>P2-4: true when <paramref name="recipe"/> is a recipe of the building design <paramref name="station"/>.</summary>
        private static bool RecipeAt(ushort station, ushort recipe)
        {
            var b = Catalogue.Building(station);
            if (b == null) return false;
            foreach (var x in b.Recipes) if (x.Id == recipe) return true;
            return false;
        }

        private void AddToolRow(InteractionDef r, ushort owner)
        {
            if (r.Effects.Count == 0) return;
            var tool = Catalogue.Object((ushort)r.SourceArg);
            if (tool == null) return;
            // P2-4: the effect of the row the tool speeds most (any effect of the row, target 0 or this row's target), not only the first
            ushort cat = r.TargetCat != 0 ? r.TargetCat : owner;
            var k = r.Effects[0].Kind;
            int pm = 1000;
            foreach (var m in tool.ToolMultiplier)
            {
                if (m.Target != 0 && m.Target != cat && !RecipeAt(cat, m.Target)) continue;
                bool has = false;
                foreach (var e in r.Effects) if (e.Kind == m.Effect) { has = true; break; }
                if (has && m.Permille < pm) { pm = m.Permille; k = m.Effect; }
            }
            if (pm >= 1000) return; // a strike or other use, not a speed-up
            ToolRows.Add(new ToolRow { Kind = r.TargetKind, Cat = r.TargetCat != 0 ? r.TargetCat : owner, Effect = k, Tool = tool.Ware, Permille = pm, Row = r });
        }

        /// <summary>S2: the tool row for an empty-hand row's target and effect (null when no tool shortens it).</summary>
        public ToolRow ToolFor(TargetKind kind, ushort cat, EffectKind effect)
        {
            foreach (var t in ToolRows) if (t.Kind == kind && t.Cat == cat && t.Effect == effect) return t;
            return null;
        }

        private void Add(WareMeans m)
        {
            if (!ByWare.TryGetValue((int)m.Ware, out var l)) { l = new List<WareMeans>(); ByWare[(int)m.Ware] = l; }
            l.Add(m);
        }

        /// <summary>D18 / D15.4: the world's processed foods feed <paramref name="permille"/> of their catalogue nutrition (the physics
        /// of <c>D18Tuning.MadeFoodNutritionPermille</c>); the person's belief of what a food relieves follows it (1000 = today, no change).</summary>
        public void ScaleMadeFood(int permille)
        {
            if (permille == 1000) return;
            foreach (var nm in ByNeed[(int)NeedChannel.Hunger])
                if (nm.Source != Ware.None && HexTypes.ForageIndex(nm.Source) < 0) { long a = (long)nm.Amount * permille / 1000; nm.Amount = a > 1000 ? 1000 : (int)a; }
        }

        /// <summary>D18 / D15.4: portions a recipe yields per unit of a processed food (the physics of <c>D18Tuning.MadeFoodPortions</c>;
        /// 1 = today). The person's belief of a recipe's yield follows it.</summary>
        public int MadeFoodPortions { get; private set; } = 1;

        public void SetMadeFoodPortions(int k)
        {
            if (k <= 1 || MadeFoodPortions == k) return;
            MadeFoodPortions = k;
            foreach (var w in Made)
                if (Workstations.IsMadeFood(w))
                    foreach (var pr in Producers(w))
                        if (pr.Effect == EffectKind.RecipeWork) pr.Units *= k;
        }

        /// <summary>D30 WP1 (mechanics agent, minimal): the explicit food accounting (<c>D18Tuning.FoodAccounting</c> 1): a recipe's
        /// food output yields the servings its catalogue row states (<see cref="Workstations.ExplicitOut"/>), no portions multiplier.
        /// The person's belief of a recipe's yield follows the physics.</summary>
        public bool ExplicitFood { get; private set; }

        public void SetExplicitFood()
        {
            if (ExplicitFood) return;
            ExplicitFood = true;
            foreach (var w in Made)
            {
                if (!Workstations.IsMadeFood(w)) continue;
                foreach (var pr in Producers(w)) if (pr.Effect == EffectKind.RecipeWork && pr.Recipe != null) pr.Units = ExplicitUnits(pr.Recipe, w);
                if (LevelByWare.TryGetValue((int)w, out var ll)) foreach (var pr in ll) if (pr.Effect == EffectKind.RecipeWork && pr.Recipe != null) pr.Units = ExplicitUnits(pr.Recipe, w);
            }
        }

        private static int ExplicitUnits(RecipeDef r, Ware w) { int n = 0; foreach (var q in r.Outputs) if (q.Ware == w) n += Workstations.ExplicitOut(q); return n; }

        /// <summary>D18: units a recipe output yields as the person believes it (portions of a processed food; D30: the row's servings
        /// under the explicit food accounting).</summary>
        public int OutCount(WareQty q) => ExplicitFood ? Workstations.ExplicitOut(q) : MadeFoodPortions > 1 && Workstations.IsMadeFood(q.Ware) ? q.Count * MadeFoodPortions : q.Count;

        public List<WareMeans> Producers(Ware w) => ByWare.TryGetValue((int)w, out var l) ? l : Empty;
        private readonly List<WareMeans> Empty = new List<WareMeans>();

        /// <summary>The original linear lookup behind <see cref="Design"/> (D28 WP2: the index is checked against it).</summary>
        public DesignMeans DesignLinear(ushort design) { foreach (var d in Designs) if (d.Design == design) return d; return null; }

        /// <summary>The ware of a perceived class (a catalogue object's ware; 3000 + ware for wares without a row; P2-0: the ware
        /// classes are 3000 to 3000 + <see cref="Wares.IdLimit"/> - 1).</summary>
        public static Ware WareOfClass(int cls)
        {
            if (cls >= Percept.ClassWareBase && cls < Percept.ClassWareBase + Wares.IdLimit) return (Ware)(cls - Percept.ClassWareBase);
            if (cls <= 0 || cls > ushort.MaxValue) return Ware.None;
            var o = Catalogue.Object((ushort)cls);
            return o != null ? o.Ware : Ware.None;
        }

        /// <summary>The perceived class of a ware (its catalogue id, else 3000 + ware).</summary>
        /// <remarks>D28 WP2: the original linear scan behind <see cref="ClassOfWare"/> (the static table is checked against it).</remarks>
        public static int ClassOfWareLinear(Ware w)
        {
            if (w == Ware.None) return 0;
            foreach (var o in Catalogue.Objects) if (o.Ware == w) return o.CatId;
            return Percept.ClassWareBase + (int)w;
        }

        /// <summary>The weight the body feels lifting one unit (the physics the motor applies; learned by lifting, not a world query).</summary>
        public static int Weight(Ware w) => PopulationModule.Weight(w);
    }
}
