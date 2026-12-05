using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using God.Sim;
using God.Sim.Unified;
using God.Train.Scenario;

namespace God.Train.Bound
{
    /// <summary>
    /// D28 batch 2 / owner addendum A3: the physical upper bound of food chains executed perfectly, computed from the frozen catalogue
    /// and the sim tuning (never hand numbers). Every labour tick is counted: work rows and recipe labour (with each tool's multiplier
    /// when tools are used), laying inputs out, taking outputs, walking and carrying between the chain's places at stated distances
    /// (by default the developed3 placement: nearest-neighbour distances measured on scenario seeds), water drawn into a vessel and
    /// carried, and eating each portion. Runner-side analysis only (doubles allowed); it reads the catalogue and never changes it.
    /// <para>Marginal: buildings and tools already standing. Amortised: the buildings' and tools' construction (level labour plus every
    /// material made or collected, recursively, at a stated haul distance) spread over a stated horizon of one worker's food work, and
    /// tool wear (catalogue uses).</para>
    /// </summary>
    public sealed class BoundParams
    {
        public int StepTicks = new SimTuning().Unification.UN2.StepTicks, Carry = new SimTuning().Unification.UN5.CarryStrength;
        public int TakeTicks = new SimTuning().Unification.UN2.TakeTicks, TicksPerDay = SimCalendar.DefaultTicksPerDay;
        public int Portions = 6;
        /// <summary>D30 explicit food accounting (runner default): a made-food output gives its catalogue servings (no portions multiplier,
        /// no compounding through successive recipes); false = the historical count x portions on every made-food step.</summary>
        public bool Explicit;
        public bool Tools, Practised;
        /// <summary>Cross-check only: logs and water handed to the worker (no collect, no draw) and eating not counted.</summary>
        public bool HandedRaw, NoEat;
        public int Tends = -1; // -1: the full-yield tends of the field's Tend row
        // distances in lattice nodes (developed3 geometry by default)
        public double HomeField = 3, FieldMill = 6, MillBakery = 21, FieldBakery = 20, BakeryWater = 5, BakeryWood = 9, BakeryHearth = 2,
            FieldBrewery = 21, BakeryTavern = 20, HutWood = 9, HerdHut = 15, HutHearth = 2, ForageWalk = 2, MaterialHaul = 10;
        /// <summary>Horizon over which construction is amortised, and the food-work ticks one worker gives the chain per day.</summary>
        public int HorizonDays = 30, WorkTicksPerDay = 600;
        public int NeedPerDay = new SimTuning().Population.HungerPerDay;
        /// <summary>Sensitivity multipliers by key (1 = catalogue).</summary>
        public Dictionary<string, double> Scale = new Dictionary<string, double>();
        public double S(string k) => Scale.TryGetValue(k, out var v) ? v : 1.0;
        public BoundParams Copy() { var p = (BoundParams)MemberwiseClone(); p.Scale = new Dictionary<string, double>(Scale); return p; }
    }

    public sealed class ChainResult
    {
        public string Name;
        public double Nutrition, Ticks, AmortTicks;
        public readonly List<(string part, double ticks)> Parts = new List<(string, double)>();
        public readonly List<(ushort design, double share)> Buildings = new List<(ushort, double)>();
        public readonly List<(Ware tool, double usesPerBatch)> ToolsUsed = new List<(Ware, double)>();
        public double LandPlotsPerPerson = -1, CropDaysPerBatch;
        public double Marginal => Nutrition / Ticks;
        public double Amortised => Nutrition / (Ticks + AmortTicks);
        public void Add(string part, double t) { Parts.Add((part, t)); Ticks += t; }
    }

    public static class ChainBound
    {
        public static ushort B(int n) => CatId.Building(n);
        static RecipeDef Recipe(int id) { foreach (var b in Catalogue.Buildings) foreach (var r in b.Recipes) if (r.Id == id) return r; throw new InvalidOperationException("recipe " + id); }
        public static RecipeDef RecipeOf(int id) => Recipe(id);
        static ObjectDef Obj(Ware w) => Catalogue.OfWare(w) ?? throw new InvalidOperationException("object " + w);

        /// <summary>The empty-hand row of a building with this first effect.</summary>
        public static InteractionDef Row(ushort bld, EffectKind k)
        {
            foreach (var r in Catalogue.Building(bld).Interactions)
                if (r.Effects.Count > 0 && r.Effects[0].Kind == k && (r.Source == SourceReq.EmptyHand || r.Source == SourceReq.Any)) return r;
            throw new InvalidOperationException("row " + k + " at " + bld);
        }

        /// <summary>The best catalogue tool (least multiplier) for this effect at this target class or recipe, with the sim's matching
        /// rule (<see cref="Resolver.ToolPermille"/>: target 0 = any, else the target's class or the recipe); 1000 and None when tools are off.</summary>
        public static double ToolPm(BoundParams p, EffectKind k, ushort target, int recipe, out Ware tool)
        {
            tool = Ware.None;
            if (!p.Tools) return 1000;
            double best = 1000;
            foreach (var o in Catalogue.Objects)
                foreach (var m in o.ToolMultiplier)
                    if (m.Effect == k && (m.Target == 0 || m.Target == target || recipe != 0 && m.Target == recipe) && m.Permille < best) { best = m.Permille; tool = o.Ware; }
            // the tool's saving scaled for the sensitivity table ("tool": 2 = twice the saving)
            return Math.Max(100, 1000 - (1000 - best) * p.S("tool"));
        }

        /// <summary>Practice (S4): practised kinds (collect, forage, recipe work, labour, laying out) at full practice take
        /// PracticeSpeedup permille fewer ticks; plant, tend, harvest, walking and eating are not practised.</summary>
        static double Pr(BoundParams p) => p.Practised ? 1 - new SimTuning().Unification.UN5.PracticeSpeedup / 1000.0 : 1;

        /// <summary>An object's own row with this first effect (collect, forage, herd, eat, fill).</summary>
        public static InteractionDef OwnRow(Ware w, EffectKind k)
        {
            foreach (var r in Obj(w).Interactions) if (r.Effects.Count > 0 && r.Effects[0].Kind == k) return r;
            return null;
        }

        static double Rt(BoundParams p, double d) => 2 * d * p.StepTicks * p.S("walk");
        static int PerTrip(BoundParams p, Ware w) { int wt = Math.Max(1, (int)Obj(w).Weight); return Math.Max(1, (int)(p.Carry * p.S("carry")) / wt); }
        /// <summary>Hauling ticks per unit carried d nodes (a full load each way; the walk back empty).</summary>
        static double Haul(BoundParams p, Ware w, double d) => d <= 0 ? 0 : Rt(p, d) / PerTrip(p, w);
        static int Nut(Ware w) => Obj(w).Nutrition;
        static double Eat(BoundParams p, Ware food) { var r = OwnRow(food, EffectKind.Eat); return (r != null ? r.Ticks : 20) * p.S("eat"); }
        static double OutUnits(BoundParams p, RecipeDef r, Ware w)
        {
            double n = 0;
            if (p.Explicit) { foreach (var q in r.Outputs) if (q.Ware == w) n += Workstations.ExplicitOut(q); return Workstations.IsMadeFood(w) ? n * p.S("portions") : n; }
            foreach (var q in r.Outputs) if (q.Ware == w) n += q.Count;
            return Workstations.IsMadeFood(w) ? n * p.Portions * p.S("portions") : n;
        }
        static double Labour(BoundParams p, RecipeDef r, string key) => r.LabourTicks * p.S("labour") * p.S(key) * Pr(p);

        // ---------------------------------------------------------------- generic cost of a material (amortisation)

        /// <summary>Ticks to make or collect one unit of a ware by its cheapest catalogue means (recipe labour plus inputs, or a collect
        /// row plus a haul of <see cref="BoundParams.MaterialHaul"/> nodes); used for construction and tool costs.</summary>
        public static double MaterialTicks(BoundParams p, Ware w, int depth = 0)
        {
            if (depth > 6) return 1e6;
            double best = double.MaxValue;
            foreach (var r in Obj(w).Interactions)
                if (r.Effects.Count > 0 && (r.Effects[0].Kind == EffectKind.CollectRaw || r.Effects[0].Kind == EffectKind.Herd) && r.Source == SourceReq.EmptyHand)
                    best = Math.Min(best, r.Ticks / Math.Max(1.0, r.Effects[0].B) + Haul(p, w, p.MaterialHaul));
            foreach (var b in Catalogue.Buildings)
                foreach (var r in b.Recipes)
                {
                    if (r.Crop || r.MinLevel > 1) continue;
                    double outN = 0; foreach (var q in r.Outputs) if (q.Ware == w) outN += q.Count;
                    if (outN <= 0) continue;
                    double c = r.LabourTicks;
                    foreach (var q in r.Inputs) c += q.Count * MaterialTicks(p, q.Ware, depth + 1);
                    best = Math.Min(best, c / outN);
                }
            return best == double.MaxValue ? 1e6 : best;
        }

        public static double BuildingTicks(BoundParams p, ushort bld)
        {
            var l = Catalogue.Building(bld).Levels[0];
            double c = l.Labour;
            foreach (var q in l.Materials) c += q.Count * MaterialTicks(p, q.Ware);
            return c;
        }

        static void Amortise(BoundParams p, ChainResult c)
        {
            double batches = p.HorizonDays * (double)p.WorkTicksPerDay / c.Ticks;
            double a = 0;
            foreach (var (bld, share) in Distinct(c)) a += BuildingTicks(p, bld) * share / batches;
            foreach (var g in c.ToolsUsed.GroupBy(t => t.tool)) { int life = Obj(g.Key).Uses; double uses = g.Sum(t => t.usesPerBatch); a += MaterialTicks(p, g.Key) * (life > 0 ? uses / life : 1.0 / batches); }
            c.AmortTicks = a;
        }

        /// <summary>The chain's buildings, one of each (a station used several times a batch is still one building).</summary>
        public static IEnumerable<(ushort design, double share)> Distinct(ChainResult c) => c.Buildings.GroupBy(b => b.design).Select(g => (g.Key, g.Max(x => x.share)));

        /// <summary>Construction ticks of everything the chain stands on: its buildings (one each) and one of each tool or vessel.</summary>
        public static double Construction(BoundParams p, ChainResult c) => Distinct(c).Sum(b => BuildingTicks(p, b.design) * b.share) + c.ToolsUsed.Select(t => t.tool).Distinct().Sum(t => MaterialTicks(p, t));

        // ---------------------------------------------------------------- chain parts

        /// <summary>Ticks per unit of a field crop output (wheat): lay the seed out, plant, tend, harvest, take the outputs, the visits'
        /// walks from home shared by the field's plots; yield by the sim's own <see cref="Crops.Yield"/>.</summary>
        public static double CropUnit(BoundParams p, ushort field, Ware w, ChainResult c, double units, out double cropDays)
        {
            var bd = Catalogue.Building(field);
            RecipeDef r = null; foreach (var x in bd.Recipes) if (x.Crop) { r = x; break; }
            var tend = Row(field, EffectKind.Tend); var harvest = Row(field, EffectKind.Harvest); var input = Row(field, EffectKind.WorkInput); var plant = Row(field, EffectKind.Plant);
            int need = tend.Effects[0].A, tends = p.Tends >= 0 ? p.Tends : need;
            if (p.S("tendsneeded") != 1) need = (int)Math.Round(need * p.S("tendsneeded"));
            if (need < tends) tends = need;
            WareQty q = default; foreach (var o in r.Outputs) if (o.Ware == w) q = o;
            double y = YieldOf(r, q, tends, need) * p.S("yield");
            int plots = Math.Max(1, (int)bd.Levels[0].Plots);
            double plantT = (plant.Ticks + r.LabourTicks) * ToolPm(p, EffectKind.Plant, field, r.Id, out var shovel) / 1000 * p.S("croplabour");
            double harvT = harvest.Ticks * ToolPm(p, EffectKind.Harvest, field, r.Id, out var scythe) / 1000 * p.S("croplabour");
            double lay = input.Ticks * Pr(p);
            double per = lay + plantT + tends * tend.Ticks * p.S("croplabour") + harvT + p.TakeTicks + (2 + tends) * Rt(p, p.HomeField) / plots;
            double perUnit = per / y;
            cropDays = r.GrowTicks * p.S("growdays") / (double)p.TicksPerDay;
            c.Add($"{w}: crop work ({units:0.##} x {perUnit:0.#}: lay out {lay:0}, plant {plantT:0}, {tends} tends x {tend.Ticks}, harvest {harvT:0}, take, {2 + tends} visits of {Rt(p, p.HomeField):0} shared by {plots} plots; yield {y:0.##}/plot)", units * perUnit);
            if (shovel != Ware.None) c.ToolsUsed.Add((shovel, units / y));
            if (scythe != Ware.None) c.ToolsUsed.Add((scythe, units / y));
            c.Buildings.Add((field, 1));
            c.CropDaysPerBatch = cropDays;
            return y;
        }

        /// <summary>Ticks per charcoal at the bakery: two logs collected (felling axe with tools) and carried from the wood, laid out,
        /// burnt at the hearth, carried on.</summary>
        static double Charcoal(BoundParams p, ChainResult c, double units, double woodDist, double hearthDist)
        {
            var r = Recipe(1051); var hearth = B(54);
            var col = OwnRow(Ware.Log, EffectKind.CollectRaw);
            double axePm = ToolPm(p, EffectKind.CollectRaw, Obj(Ware.Log).CatId, 0, out var axe);
            if (p.HandedRaw) axe = Ware.None;
            double log = p.HandedRaw ? 0 : col.Ticks * Pr(p) * axePm / 1000 + Haul(p, Ware.Log, woodDist);
            double per = 2 * log + Row(hearth, EffectKind.WorkInput).Ticks * Pr(p) + Labour(p, r, "charcoal") * ToolPm(p, EffectKind.RecipeWork, hearth, r.Id, out var tongs) / 1000 + p.TakeTicks + Haul(p, Ware.Charcoal, hearthDist);
            c.Add($"Charcoal ({units:0.##} x {per:0.#}: 2 logs collected and carried {woodDist} nodes, burnt {r.LabourTicks})", units * per);
            if (axe != Ware.None) c.ToolsUsed.Add((axe, units * 2));
            if (tongs != Ware.None) c.ToolsUsed.Add((tongs, units));
            c.Buildings.Add((hearth, 0.25));
            return per;
        }

        /// <summary>Ticks per water unit at the station: a vessel filled at a fresh point (its Fill row: ticks, units) and carried.</summary>
        static double Water(BoundParams p, ChainResult c, double units, double d)
        {
            var fill = OwnRow(Ware.WaterJug, EffectKind.Fill);
            double perFill = Math.Max(1, (int)fill.Effects[0].B) * p.S("vessel");
            double per = p.HandedRaw ? 0 : (fill.Ticks + Rt(p, d)) / perFill;
            units *= p.S("water");
            c.Add($"Water ({units:0.##} x {per:0.#}: jug fill {fill.Ticks} for {perFill:0} units, {d} nodes)", units * per);
            c.ToolsUsed.Add((Ware.WaterJug, 0)); // a jug never wears (uses 0): its making is spread over the horizon
            return per;
        }

        static void Station(BoundParams p, ChainResult c, ushort bld, RecipeDef r, string key, int inputKinds)
        {
            double lay = inputKinds * Row(bld, EffectKind.WorkInput).Ticks * Pr(p);
            double work = Labour(p, r, key) * ToolPm(p, EffectKind.RecipeWork, bld, r.Id, out var tool) / 1000;
            c.Add($"{bld} recipe {r.Id}: lay out {inputKinds} kinds {lay:0}, labour {work:0}{(tool != Ware.None ? " with " + tool : "")}, take", lay + work + p.TakeTicks);
            if (tool != Ware.None) c.ToolsUsed.Add((tool, 1));
            c.Buildings.Add((bld, 1));
        }

        static void Eating(BoundParams p, ChainResult c, Ware food, double portions) { if (!p.NoEat) c.Add($"eat {portions:0.#} {food} x {Eat(p, food):0}", portions * Eat(p, food)); }

        // ---------------------------------------------------------------- chains

        public static ChainResult BreadDirect(BoundParams p)
        {
            var c = new ChainResult { Name = "wheat -> bread (1029)" };
            var r = Recipe(1029); double bread = OutUnits(p, r, Ware.Bread);
            double y = CropUnit(p, B(33), Ware.Wheat, c, 2, out _);
            c.Add($"Wheat hauled farm -> bakery ({p.FieldBakery} nodes)", 2 * Haul(p, Ware.Wheat, p.FieldBakery));
            Water(p, c, 1, p.BakeryWater);
            Charcoal(p, c, 1, p.BakeryWood, p.BakeryHearth);
            Station(p, c, B(11), r, "bake", 3);
            Eating(p, c, Ware.Bread, bread);
            c.Nutrition = bread * Nut(Ware.Bread) * p.S("nutrition");
            Land(p, c, y, 2, bread * Nut(Ware.Bread) * p.S("nutrition"));
            Amortise(p, c); return c;
        }

        public static ChainResult BreadFlour(BoundParams p)
        {
            var c = new ChainResult { Name = "wheat -> flour -> bread (1110, 11029)" };
            var r = Recipe(11029); var mill = Recipe(1110); double bread = OutUnits(p, r, Ware.Bread);
            double y = CropUnit(p, B(33), Ware.Wheat, c, 2, out _);
            c.Add($"Wheat hauled farm -> mill ({p.FieldMill} nodes)", 2 * Haul(p, Ware.Wheat, p.FieldMill));
            for (int i = 0; i < 2; i++) Station(p, c, B(57), mill, "mill", 1);
            c.Add($"Flour hauled mill -> bakery ({p.MillBakery} nodes)", 2 * Haul(p, Ware.Flour, p.MillBakery));
            Water(p, c, 1, p.BakeryWater);
            Charcoal(p, c, 1, p.BakeryWood, p.BakeryHearth);
            Station(p, c, B(11), r, "bake", 3);
            Eating(p, c, Ware.Bread, bread);
            c.Nutrition = bread * Nut(Ware.Bread) * p.S("nutrition");
            Land(p, c, y, 2, c.Nutrition);
            Amortise(p, c); return c;
        }

        public static ChainResult Beer(BoundParams p)
        {
            var c = new ChainResult { Name = "wheat -> beer (1003), hunger only" };
            var r = Recipe(1003); double beer = OutUnits(p, r, Ware.Beer);
            double y = CropUnit(p, B(33), Ware.Wheat, c, 2, out _);
            c.Add($"Wheat hauled farm -> brewery ({p.FieldBrewery} nodes)", 2 * Haul(p, Ware.Wheat, p.FieldBrewery));
            Water(p, c, 2, p.BakeryWater);
            Station(p, c, B(18), r, "brew", 2);
            Eating(p, c, Ware.Beer, beer);
            c.Nutrition = beer * Nut(Ware.Beer);
            Land(p, c, y, 2, c.Nutrition);
            Amortise(p, c); return c;
        }

        /// <summary>Bread then rations (1030: 1 bread -> 1 ration; historical: portions on each step; explicit: the catalogue servings).</summary>
        public static ChainResult Ration(BoundParams p)
        {
            var c = BreadDirect(p);
            var r = Recipe(1030); double bread = OutUnits(p, Recipe(1029), Ware.Bread);
            c.Parts.RemoveAll(x => x.part.StartsWith("eat")); c.Ticks = c.Parts.Sum(x => x.ticks);
            c.Name = "wheat -> bread -> ration (1030)";
            c.Add($"Bread hauled bakery -> tavern ({p.BakeryTavern} nodes)", bread * Haul(p, Ware.Bread, p.BakeryTavern));
            for (int i = 0; i < (int)bread; i++) Station(p, c, B(22), r, "ration", 1);
            double rations = bread * OutUnits(p, r, Ware.Ration);
            Eating(p, c, Ware.Ration, rations);
            c.Nutrition = rations * Nut(Ware.Ration);
            Amortise(p, c); return c;
        }

        /// <summary>Wild cattle herded to the hunter's hut, slaughtered (21053), the raw meat cooked at a hearth with a log (1027).</summary>
        public static ChainResult CattleWild(BoundParams p)
        {
            var c = new ChainResult { Name = "wild cattle -> raw meat (21053) -> meat (1027)" };
            var herd = OwnRow(Ware.Cattle, EffectKind.Herd); var sl = Recipe(21053); var cook = Recipe(1027);
            c.Add($"Cattle herded ({herd.Ticks}) and led {p.HerdHut} nodes", herd.Ticks + Rt(p, p.HerdHut));
            Station(p, c, B(4), sl, "slaughter", 1);
            double raw = OutUnits(p, sl, Ware.RawMeat);
            c.Add($"Raw meat carried hut -> hearth ({p.HutHearth} nodes)", raw * Haul(p, Ware.RawMeat, p.HutHearth));
            var col = OwnRow(Ware.Log, EffectKind.CollectRaw);
            c.Add($"Logs for cooking ({raw} x collect {col.Ticks}, carried {p.HutWood} nodes)", raw * (col.Ticks * Pr(p) * ToolPm(p, EffectKind.CollectRaw, Obj(Ware.Log).CatId, 0, out _) / 1000 + Haul(p, Ware.Log, p.HutWood)));
            for (int i = 0; i < (int)raw; i++) Station(p, c, B(54), cook, "cook", 2);
            double meat = raw * OutUnits(p, cook, Ware.Meat);
            Eating(p, c, Ware.Meat, meat);
            c.Nutrition = meat * Nut(Ware.Meat) * p.S("nutrition");
            Amortise(p, c); return c;
        }

        /// <summary>Bred cattle (1072 at a cattle farm: 2 cattle + 2 hay -> 3 cattle; the net calf) then as <see cref="CattleWild"/>.</summary>
        public static ChainResult CattleBred(BoundParams p)
        {
            var c = CattleWild(p);
            c.Name = "bred cattle (1072) -> raw meat -> meat";
            c.Parts.RemoveAt(0);
            var br = Recipe(1072); var farm = B(32);
            var hay = OwnRow(Ware.Hay, EffectKind.CollectRaw);
            double per = 2 * (hay.Ticks + Haul(p, Ware.Hay, p.MaterialHaul)) + 2 * Row(farm, EffectKind.WorkInput).Ticks + br.LabourTicks + Row(farm, EffectKind.Harvest).Ticks + Rt(p, p.HerdHut);
            c.Ticks = c.Parts.Sum(x => x.ticks);
            c.Add($"Calf bred (2 hay collected, laid out, labour {br.LabourTicks}, calves taken, led {p.HerdHut} nodes; net 1 per cycle)", per);
            c.Buildings.Add((farm, 1));
            c.CropDaysPerBatch = br.GrowTicks / (double)p.TicksPerDay;
            Amortise(p, c); return c;
        }

        /// <summary>A forage food: its row (1 unit), the walk to the place shared by a load, eating.</summary>
        public static ChainResult Forage(BoundParams p, Ware w)
        {
            var c = new ChainResult { Name = "forage " + w };
            double ft = new SimTuning().Unification.UN1.ForageTicks[HexTypes.ForageIndex(w)] * Pr(p);
            c.Add($"forage row {ft:0}", ft / p.S("forage"));
            c.Add($"walk {p.ForageWalk} nodes per load", Haul(p, w, p.ForageWalk));
            Eating(p, c, w, 1);
            c.Nutrition = Nut(w);
            return c;
        }

        /// <summary><see cref="Crops.Yield"/> before the D18 portions (a crop output is never a made food): the seed handed back in full,
        /// else count x (1 + min(tends, need)) / (1 + need), at least 1 (integers, as the sim).</summary>
        public static int YieldOf(RecipeDef r, WareQty q, int tends, int need)
        {
            foreach (var i in r.Inputs) if (i.Ware == q.Ware) return q.Count;
            if (need <= 0) return q.Count;
            int n = q.Count * (1 + Math.Min(tends, need)) / (1 + need);
            return n < 1 ? 1 : n;
        }

        static void Land(BoundParams p, ChainResult c, double yieldPerPlot, double cropUnitsPerBatch, double nutritionPerBatch)
        {
            // plots a person needs: its daily need over what one plot gives per day through this chain
            double perPlotDay = yieldPerPlot / cropUnitsPerBatch * nutritionPerBatch / Math.Max(0.01, c.CropDaysPerBatch);
            c.LandPlotsPerPerson = p.NeedPerDay / perPlotDay;
        }

        // ---------------------------------------------------------------- geometry

        public sealed class Geometry { public readonly Dictionary<string, List<int>> D = new Dictionary<string, List<int>>(); public void Add(string k, int v) { if (v < 0) return; if (!D.TryGetValue(k, out var l)) D[k] = l = new List<int>(); l.Add(v); } }

        /// <summary>Nearest-neighbour distances between the chain's places in developed3 (stock:2) on the given seeds.</summary>
        public static Geometry Measure(IEnumerable<long> seeds, string scenario = "dev:3,full:1,stock:2")
        {
            var geo = new Geometry();
            foreach (long seed in seeds)
            {
                ScenarioCheck.Build(seed, ScenarioSpec.Parse(scenario), 12, out var s);
                var g = s.Territory.Grid; var u = s.Unification;
                int Near(int node, params int[] bl) { var bs = u.Buildings.Where(b => bl.Contains(b.Cat)).ToList(); return bs.Count == 0 ? -1 : bs.Min(b => g.Distance(node, b.Node)); }
                int Water(int node) { var ws = u.WaterPoints.Where(w => w.Fresh).ToList(); return ws.Count == 0 ? -1 : ws.Min(w => g.Distance(node, w.Node)); }
                int Raw(int node, Ware w) { var rs = u.RawNodes.Where(r => r.Kind == 0 && r.Ware == (short)w).ToList(); return rs.Count == 0 ? -1 : rs.Min(r => g.Distance(node, r.Node)); }
                int Forage(int node) => u.ForagePlaces.Count == 0 ? -1 : u.ForagePlaces.Min(x => g.Distance(node, x.Node));
                geo.Add("ForagePlaces", u.ForagePlaces.Count);
                geo.Add("ForageHexes", u.ForagePlaces.Select(x => g.HexOf(x.Node)).Distinct().Count());
                geo.Add("ForageNutritionMean", u.ForagePlaces.Count == 0 ? 0 : (int)u.ForagePlaces.Average(x => Nut((Ware)x.Ware)));
                geo.Add("ForageTicksMean", u.ForagePlaces.Count == 0 ? 0 : (int)u.ForagePlaces.Average(x => x.Ticks));
                foreach (var b in u.Buildings)
                {
                    if (b.Cat == B(33)) { geo.Add("Fields", 1); geo.Add("HomeField", Near(b.Node, B(1))); geo.Add("FieldMill", Near(b.Node, B(57))); geo.Add("FieldBakery", Near(b.Node, B(11))); geo.Add("FieldBrewery", Near(b.Node, B(18))); }
                    if (b.Cat == B(57)) geo.Add("MillBakery", Near(b.Node, B(11)));
                    if (b.Cat == B(11)) { geo.Add("BakeryWater", Water(b.Node)); geo.Add("BakeryWood", Raw(b.Node, Ware.Log)); geo.Add("BakeryHearth", Near(b.Node, B(54), B(14))); geo.Add("BakeryTavern", Near(b.Node, B(22))); }
                    if (b.Cat == B(4)) { geo.Add("HutWood", Raw(b.Node, Ware.Log)); geo.Add("HerdHut", Raw(b.Node, Ware.Cattle)); geo.Add("HutHearth", Near(b.Node, B(54), B(14))); }
                    if (b.Cat == B(1)) geo.Add("ForageWalk", Forage(b.Node));
                    if (b.Cat == B(32)) geo.Add("CattleFarms", 1);
                }
            }
            return geo;
        }

        public static BoundParams FromGeometry(Geometry geo, bool best)
        {
            var p = new BoundParams();
            foreach (var kv in geo.D)
            {
                var f = typeof(BoundParams).GetField(kv.Key);
                if (f == null || kv.Value.Count == 0) continue;
                var l = kv.Value.OrderBy(x => x).ToList();
                f.SetValue(p, (double)(best ? l[0] : l[l.Count / 2]));
            }
            return p;
        }

        // ---------------------------------------------------------------- the command

        public static readonly string[] SensitivityKeys = { "yield", "tendsneeded", "croplabour", "labour", "bake", "mill", "nutrition", "portions", "water", "vessel", "tool", "walk", "carry", "eat", "charcoal" };

        public static IEnumerable<ChainResult> Chains(BoundParams p)
        {
            yield return BreadDirect(p); yield return BreadFlour(p); yield return Beer(p); yield return Ration(p); yield return CattleWild(p); yield return CattleBred(p);
        }

        /// <summary><c>god-train chain-bound [--seeds 900001-900003] [--forage-measured 2.24] [--forage-finite x] [--horizon 30] [--work 600] [--parts 1]</c></summary>
        public static int Command(Dictionary<string, string> a, TextWriter o, TextWriter e)
        {
            var seeds = God.Train.Honesty.SeedPolicy.ParseSeeds(a.TryGetValue("seeds", out var sv) ? sv : "900001-900003");
            double fm = a.TryGetValue("forage-measured", out var fv) ? double.Parse(fv, System.Globalization.CultureInfo.InvariantCulture) : 2.24;
            double ff = a.TryGetValue("forage-finite", out var fq) ? double.Parse(fq, System.Globalization.CultureInfo.InvariantCulture) : double.NaN;
            int horizon = a.TryGetValue("horizon", out var hv) ? int.Parse(hv) : 30, work = a.TryGetValue("work", out var wv) ? int.Parse(wv) : 600;
            string scen = a.TryGetValue("scenario", out var scv) ? scv : "dev:3,full:1,stock:2";
            var geo = Measure(seeds, scen);
            o.WriteLine("## Geometry (" + scen + "; nearest-neighbour lattice nodes; seeds " + string.Join(",", seeds) + ")");
            o.WriteLine("| distance | n | min | median | max |"); o.WriteLine("|---|---|---|---|---|");
            foreach (var kv in geo.D.OrderBy(k => k.Key)) { var l = kv.Value.OrderBy(x => x).ToList(); o.WriteLine($"| {kv.Key} | {l.Count} | {l[0]} | {l[l.Count / 2]} | {l[l.Count - 1]} |"); }
            o.WriteLine();
            var cases = new List<(string label, BoundParams p)>();
            foreach (int portions in new[] { 0, 6, 1 }) // 0 = explicit servings (D30 runner default); 6 and 1 = historical portions
                foreach (var (tools, best, practised) in new[] { (false, false, false), (true, false, false), (true, true, false), (true, false, true), (true, true, true) })
                {
                    var p = FromGeometry(geo, best); p.Tools = tools; p.Practised = practised; p.Portions = portions; p.Explicit = portions == 0; p.HorizonDays = horizon; p.WorkTicksPerDay = work;
                    cases.Add(($"{(portions == 0 ? "E" : "P" + portions)} {(tools ? "tools" : "no tools")}, {(best ? "nearest" : "median")}{(practised ? ", practised" : "")}", p));
                }
            o.WriteLine($"## Chains (nutrition per labour tick; measured forage {fm:0.00}{(double.IsNaN(ff) ? "" : $", finite {ff:0.00}")}; horizon {horizon} d x {work} food-work ticks; need {new BoundParams().NeedPerDay}/person-day)");
            o.WriteLine("| case | chain | nutrition | ticks | marginal | amortised | x measured forage (marg / amort) | people fed per worker-day (marg) | plots per person | break-even days |");
            o.WriteLine("|---|---|---|---|---|---|---|---|---|---|");
            foreach (var (label, p) in cases)
                foreach (var c in Chains(p))
                {
                    double build = Construction(p, c);
                    double save = p.WorkTicksPerDay * (c.Marginal / fm - 1);
                    string be = save > 0 ? (build / save).ToString("0.0") : "never";
                    o.WriteLine($"| {label} | {c.Name} | {c.Nutrition:0} | {c.Ticks:0} | {c.Marginal:0.00} | {c.Amortised:0.00} | {c.Marginal / fm:0.00} / {c.Amortised / fm:0.00} | {c.Marginal * p.WorkTicksPerDay / p.NeedPerDay:0.0} | {(c.LandPlotsPerPerson > 0 ? c.LandPlotsPerPerson.ToString("0.00") : "-")} | {be} |");
                }
            o.WriteLine();
            var fp = FromGeometry(geo, false);
            o.WriteLine("## Forage, theoretical (row + walk to a place at the median hall-forage distance, shared by a load + eat)");
            o.WriteLine("| ware | nutrition | ticks | per tick | practised per tick |"); o.WriteLine("|---|---|---|---|---|");
            var fpp = fp.Copy(); fpp.Practised = true;
            foreach (var w in new[] { Ware.WildVeg, Ware.Roots, Ware.WildEgg, Ware.Rabbit, Ware.Mushroom, Ware.CactusFruit, Ware.Seaweed }) { var c = Forage(fp, w); o.WriteLine($"| {w} | {c.Nutrition} | {c.Ticks:0.#} | {c.Marginal:0.00} | {Forage(fpp, w).Marginal:0.00} |"); }
            o.WriteLine();
            // the finite-forage ceiling (D27 C3 flags by default: stock 10, regen 6/day, lean 3 of 10 days at 250 permille)
            {
                int regen = a.TryGetValue("forage-regen", out var rg) ? int.Parse(rg) : 6, leanDays = a.TryGetValue("lean-days", out var ld) ? int.Parse(ld) : 3, leanPm = a.TryGetValue("lean-regen", out var lp) ? int.Parse(lp) : 250;
                const int year = 10; // DaysPerYear
                double perPlaceDay = regen * ((year - leanDays) + leanDays * leanPm / 1000.0) / year;
                double places = geo.D["ForagePlaces"].Average(), hexes = geo.D["ForageHexes"].Average(), nut = geo.D["ForageNutritionMean"].Average(), fticks = geo.D["ForageTicksMean"].Average();
                double need = new BoundParams().NeedPerDay + new SimTuning().Population.HungerWorkPerDay;
                double islandNut = places * perPlaceDay * nut;
                o.WriteLine($"## Finite forage ceiling (regen {regen}/day, lean {leanDays} of {year} days at {leanPm} permille: {perPlaceDay:0.##} units per place-day)");
                o.WriteLine("| quantity | value |"); o.WriteLine("|---|---|");
                o.WriteLine($"| forage places on the island (mean over seeds) | {places:0} |");
                o.WriteLine($"| hexes holding forage | {hexes:0} ({places / hexes:0.#} places per hex) |");
                o.WriteLine($"| mean nutrition per unit, mean row ticks | {nut:0}, {fticks:0} |");
                o.WriteLine($"| sustained forage nutrition per day, island | {islandNut:0} |");
                o.WriteLine($"| people fed from forage alone at {need:0}/day (working), island | {islandNut / need:0} |");
                o.WriteLine($"| people per forage hex where foraging saturates | {islandNut / need / hexes:0.##} |");
                o.WriteLine($"| theoretical per tick below saturation (no search) | {nut / (fticks + 20 + Haul(fp, Ware.WildVeg, fp.ForageWalk)):0.00} |");
                o.WriteLine($"| above saturation: nutrition per person-day falls as {islandNut:0} / population; the search walk to stocked places grows | measured below |");
                o.WriteLine();
            }
            if (a.TryGetValue("parts", out var pv) && pv == "1")
            {
                foreach (var (label, p) in cases.Where(x => x.label == "E tools, median" || x.label == "P6 tools, median"))
                    foreach (var c in Chains(p))
                    {
                        o.WriteLine($"### {c.Name} ({label})");
                        foreach (var x in c.Parts) o.WriteLine($"- {x.part}: {x.ticks:0.#}");
                        o.WriteLine($"- amortised construction and tool wear per batch: {c.AmortTicks:0.#} (" + string.Join(", ", Distinct(c).Select(b => CatId.Code(b.design) + " " + BuildingTicks(p, b.design).ToString("0") + (b.share != 1 ? " x" + b.share : ""))) + "; tools " + string.Join(", ", c.ToolsUsed.GroupBy(t => t.tool).Select(g => g.Key + " " + MaterialTicks(p, g.Key).ToString("0") + " ticks, " + g.Sum(t => t.usesPerBatch).ToString("0.##") + " uses/batch of " + Obj(g.Key).Uses)) + ")");
                    }
                o.WriteLine();
            }
            // candidate adjustment sets (proposals only: nothing here changes the catalogue or the tuning)
            {
                double fin = double.IsNaN(ff) ? 0.96 : ff;
                o.WriteLine($"## Candidate adjustment sets (tools, median distances; x = over measured forage {fm:0.00} infinite / {fin:0.00} finite C3)");
                o.WriteLine("| set | portions | bread via flour marg / amort | x infinite (marg / amort) | x finite (marg / amort) | direct bread marg | wild-cattle meat marg |");
                o.WriteLine("|---|---|---|---|---|---|---|");
                foreach (var (name, sc) in AdjustmentSets())
                    foreach (int portions in new[] { 0, 6, 1 })
                    {
                        var p = FromGeometry(geo, false); p.Tools = true; p.Portions = portions; p.Explicit = portions == 0; p.HorizonDays = horizon; p.WorkTicksPerDay = work;
                        foreach (var kv in sc) p.Scale[kv.Key] = kv.Value;
                        var bf = BreadFlour(p); var bd = BreadDirect(p); var cw = CattleWild(p);
                        o.WriteLine($"| {name} | {(portions == 0 ? "explicit" : portions.ToString())} | {bf.Marginal:0.00} / {bf.Amortised:0.00} | {bf.Marginal / fm:0.00} / {bf.Amortised / fm:0.00} | {bf.Marginal / fin:0.0} / {bf.Amortised / fin:0.0} | {bd.Marginal:0.00} | {cw.Marginal:0.00} |");
                    }
                o.WriteLine();
            }
            // sensitivity: bread by flour, tools, median distances, portions 1 and 6; each key doubled (halved for costs)
            foreach (int portions in new[] { 0, 1, 6 })
            {
                var bp = FromGeometry(geo, false); bp.Tools = true; bp.Portions = portions; bp.Explicit = portions == 0;
                double b0 = BreadFlour(bp).Marginal, d0 = BreadDirect(bp).Marginal;
                o.WriteLine($"## Sensitivity ({(portions == 0 ? "explicit servings" : "portions " + portions)}, tools, median distances): bread via flour {b0:0.00} ({b0 / fm:0.00}x forage), direct {d0:0.00} ({d0 / fm:0.00}x)");
                o.WriteLine("| change | via flour | x forage | direct | x forage | gain (via flour) |"); o.WriteLine("|---|---|---|---|---|---|");
                var rows = new List<(string, double, double)>();
                foreach (var k in SensitivityKeys)
                {
                    bool benefitUp = k == "yield" || k == "nutrition" || k == "portions" || k == "vessel" || k == "tool" || k == "carry";
                    var q = bp.Copy(); q.Scale[k] = k == "tendsneeded" ? 0 : k == "water" ? 0 : benefitUp ? 2 : 0.5;
                    rows.Add((k + (k == "tendsneeded" || k == "water" ? " = 0" : benefitUp ? " x2" : " x0.5"), BreadFlour(q).Marginal, BreadDirect(q).Marginal));
                }
                foreach (var (k, f2, d2) in rows.OrderByDescending(x => x.Item2)) o.WriteLine($"| {k} | {f2:0.00} | {f2 / fm:0.00} | {d2:0.00} | {d2 / fm:0.00} | {f2 / b0:0.00}x |");
                o.WriteLine();
            }
            return 0;
        }

        /// <summary>The owner's candidate physical adjustments (scale keys over today's catalogue), from none to the largest. Since D29 the
        /// catalogue itself is set C (bread 800, wheat 6 a tended plot, recipes 1029, 11029, 1110 and 1051 at half labour), so each set is
        /// a further factor over set C; the 4 Dec table over the pre-D29 catalogue is in D28_PHASE3_RESULTS.md (batch 2, 1d).</summary>
        public static IEnumerable<(string name, Dictionary<string, double> scale)> AdjustmentSets()
        {
            yield return ("0 today", new Dictionary<string, double>());
            yield return ("A bread nutrition x1.5 (over the catalogue in force)", new Dictionary<string, double> { ["nutrition"] = 1.5 });
            yield return ("B A + tools twice the saving (scythe/shovel/paddle/stone)", new Dictionary<string, double> { ["nutrition"] = 1.5, ["tool"] = 2 });
            yield return ("C bread x2, tended wheat x2, recipe labour x0.5 (applied once by D29: today's catalogue is set C)", new Dictionary<string, double> { ["nutrition"] = 2, ["yield"] = 2, ["labour"] = 0.5 });
            yield return ("D C + carry x2 (a cart or basket) + tools twice the saving", new Dictionary<string, double> { ["nutrition"] = 2, ["yield"] = 2, ["labour"] = 0.5, ["carry"] = 2, ["tool"] = 2 });
        }

        /// <summary>Evaluates a named adjustment set (scale keys) on bread via flour and direct, tools, median distances.</summary>
        public static (double flour, double direct, double cattle) Evaluate(Geometry geo, int portions, bool tools, Dictionary<string, double> scale, bool explicitServings = false)
        {
            var p = FromGeometry(geo, false); p.Tools = tools; p.Portions = portions; p.Explicit = explicitServings;
            foreach (var kv in scale) p.Scale[kv.Key] = kv.Value;
            return (BreadFlour(p).Marginal, BreadDirect(p).Marginal, CattleWild(p).Marginal);
        }
    }
}
