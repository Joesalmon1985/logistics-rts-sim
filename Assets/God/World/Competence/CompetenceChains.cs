// D30 WP3 (competence benchmarks, individual tier): the production chains, each defined by catalogue rows (recipe ids, crop rows,
// collection, water filling, construction) and by what counts as the product's use. Data only: no actions are scripted here.
using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Unified;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Train.Competence
{
    /// <summary>A link of a chain: what has to happen, read from the catalogue (a recipe row, a crop row, a collection, a fill).</summary>
    public enum LinkKind : byte
    {
        /// <summary>A workstation recipe completed (any of <see cref="ChainLink.Recipes"/>).</summary>
        Recipe,
        /// <summary>A crop recipe planted, tended, harvested at its Field building.</summary>
        Plant, Tend, Harvest,
        /// <summary>A raw ware collected at its collection building (raw node or deposit).</summary>
        Collect,
        /// <summary>Water drawn into a carried vessel at a water point.</summary>
        Fill,
        /// <summary>Construction: a site placed by the person, materials delivered, labour, completed; an upgrade placed and completed.</summary>
        SitePlaced, Contribute, Labour, SiteCompleted, UpgradePlaced, UpgradeCompleted,
    }

    /// <summary>What counts as the final product being used (by the person's own decisions).</summary>
    public enum UseKind : byte
    {
        /// <summary>Consumed with reason Eaten (eating, or drinking a food that feeds).</summary>
        Eaten,
        /// <summary>Water consumed from a carried or binned lot: drunk, or a recipe input.</summary>
        WaterUsed,
        /// <summary>The product was the source of an accepted USE (a wipe, a fill with the vessel, ...).</summary>
        Used,
        /// <summary>Equipped (worn or armed).</summary>
        Equipped,
        /// <summary>Every product ware deposited into a building's store.</summary>
        Stored,
        /// <summary>Deposited into a store or consumed as a recipe input.</summary>
        StoredOrInput,
        /// <summary>A completed interaction used the product as its tool.</summary>
        ToolUsed,
        /// <summary>Construction: the person's site completed and an upgrade completed.</summary>
        Built,
        /// <summary>D30 WP6 station families: every link reached (each recipe made at least once); no use required.</summary>
        Made,
    }

    public sealed class ChainLink
    {
        public string Name;
        public LinkKind Kind;
        /// <summary>Recipe ids (Recipe: any of them; Plant/Tend/Harvest: the crop recipe).</summary>
        public ushort[] Recipes = new ushort[0];
        /// <summary>Collect: the ware collected.</summary>
        public Ware Ware;
        /// <summary>D30 WP6 (lead ruling 3): the declared alternatives of a make link: other recipes at the same station whose product serves
        /// the chain's purpose the same way (catalogue data, <see cref="CompetenceChains.Purpose"/>). The link is reached by any of them in
        /// the family count; the strict count reads <see cref="Recipes"/> only.</summary>
        public ushort[] Alternatives = new ushort[0];
        public ChainLink(string name, LinkKind kind) { Name = name; Kind = kind; }
    }

    public sealed class ChainDef
    {
        public string Key, Title;
        public List<ChainLink> Links = new List<ChainLink>();
        public Ware[] Products = new Ware[0];
        public UseKind Use;
        /// <summary>Extra designs the chain needs besides the stations of its links (none so far beyond the derived ones).</summary>
        public List<ushort> ExtraDesigns = new List<ushort>();
        /// <summary>Extra stock in the hall store beyond the derived raw inputs (construction materials).</summary>
        public List<(Ware ware, int count)> ExtraStock = new List<(Ware, int)>();
        /// <summary>Goods carried at the start (a vessel for a chain that fills one).</summary>
        public List<(Ware ware, int count)> Carry = new List<(Ware, int)>();
        /// <summary>Simulated days the autonomous run is given by default.</summary>
        public int Days = 6;
        /// <summary>Batches of raw inputs stocked (each recipe link's inputs times this).</summary>
        public int Batches = 3;
        /// <summary>Why a second person would be physically required (null: one person suffices).</summary>
        public string SecondPerson;
        /// <summary>For a tool chain: the collection effect the tool speeds (its effect is measured on collections of this ware).</summary>
        public Ware ToolTargetWare;
        /// <summary>Construction: the design whose new site the chain builds (the world needs a legal node for it near the hall).</summary>
        public ushort SiteDesign;
        public string Note;
        /// <summary>D30 WP6 station families: the links are independent (every recipe's inputs stocked; a failing link does not stop the
        /// fixture); <see cref="StationLevel"/> is the level the station is set to (the highest MinLevel of its recipes).</summary>
        public bool Independent;
        public byte StationLevel;
        /// <summary>D30 WP6 (lead ruling 3): the alternative products of the declared alternatives (the family count accepts their use;
        /// the strict count reads <see cref="Products"/> only).</summary>
        public Ware[] AltProducts = new Ware[0];
        /// <summary>D30 WP6 (lead ruling 1): designs placed (known and reachable like the stations) so that the chain's END use is
        /// physically possible in the world (an iron bar can become a tool, ...). Not chain stations: no link, no labour counted there.</summary>
        public List<ushort> PurposeDesigns = new List<ushort>();
        /// <summary>Why each purpose design is there (catalogue rows).</summary>
        public string PurposeNote;
        /// <summary>D30 WP6 (lead ruling 2): extra run options of this chain's world (<c>social=1</c>).</summary>
        public Dictionary<string, string> Args = new Dictionary<string, string>();
        /// <summary>D30 WP6 (lead ruling 2): a second adult is kept beside the person and strikes it once at tick 0 (a fixture control
        /// through the motor): the person remembers a real threat. Both then act on their own.</summary>
        public bool Threat;
        /// <summary>D30 WP6 (lead ruling 2): a world with no purpose for the product (a lone person, nobody to fight, no hunting row):
        /// "no purpose: not made" is a correct outcome, printed on its own line, never a PASS.</summary>
        public bool NoPurpose;
        public bool Food => Use == UseKind.Eaten;
        public override string ToString() => Key;
    }

    /// <summary>The individual-tier chains (owner D30 WP3): agriculture, pottery, water, textiles, food processing, mining, metallurgy,
    /// advanced tools, equipment, construction. Every link names catalogue rows; the world builder derives stations and stock from them.</summary>
    public static class CompetenceChains
    {
        public static readonly ushort Well = CatId.Building(10), ScoutsHut = CatId.Building(8);

        static ChainLink R(string name, params ushort[] ids) => new ChainLink(name, LinkKind.Recipe) { Recipes = ids };
        static ChainLink Crop(LinkKind k, ushort id) => new ChainLink(k.ToString().ToLowerInvariant(), k) { Recipes = new[] { id } };
        static ChainLink Collect(Ware w) => new ChainLink("collect " + w, LinkKind.Collect) { Ware = w };
        static ChainLink Fill() => new ChainLink("fill vessel", LinkKind.Fill) { Ware = Ware.Water };

        public static List<ChainDef> All()
        {
            var l = new List<ChainDef>();
            l.Add(new ChainDef
            {
                Key = "agriculture", Title = "wheat planted, tended, harvested, milled, baked, eaten", Products = new[] { Ware.Bread }, Use = UseKind.Eaten, Days = 12,
                Links = { Crop(LinkKind.Plant, 1040), Crop(LinkKind.Tend, 1040), Crop(LinkKind.Harvest, 1040), R("flour 1110", 1110), R("charcoal 1051", 1051), Fill(), R("bread 11029", 11029) },
                Carry = { (Ware.WaterJug, 1) },
            });
            l.Add(new ChainDef
            {
                Key = "pottery", Title = "clay and charcoal to a water jug, the jug filled", Products = new[] { Ware.WaterJug }, Use = UseKind.Used,
                Links = { R("charcoal 1051", 1051), R("water jug 1137", 1137), Fill() },
                Note = "no vessel at the start: any jug use is the made one",
            });
            l.Add(new ChainDef
            {
                Key = "water", Title = "a carried jug filled at a well, the water drunk or used", Products = new[] { Ware.Water }, Use = UseKind.WaterUsed, Days = 4,
                Links = { Fill() }, Carry = { (Ware.WaterJug, 1) },
            });
            l.Add(new ChainDef
            {
                Key = "textiles", Title = "sheep to wool to cloth to a cleaning cloth, wiped", Products = new[] { Ware.CleaningCloth }, Use = UseKind.Used,
                Links = { R("wool 1056", 1056), R("cloth 1008", 1008), R("cleaning cloth 1138", 1138) },
            });
            l.Add(new ChainDef
            {
                Key = "cook-fish", Title = "fish cooked at a hearth, eaten", Products = new[] { Ware.CookedFish }, Use = UseKind.Eaten,
                Links = { R("cooked fish 1054", 1054, 11054) },
            });
            l.Add(new ChainDef
            {
                Key = "cook-meat", Title = "rabbit butchered, meat cooked, eaten", Products = new[] { Ware.Meat }, Use = UseKind.Eaten,
                Links = { R("raw meat 11053", 11053), R("meat 1027", 1027) },
            });
            l.Add(new ChainDef
            {
                Key = "beer", Title = "wheat and carried water brewed, beer drunk", Products = new[] { Ware.Beer }, Use = UseKind.Eaten,
                Links = { Fill(), R("beer 1003", 1003) }, Carry = { (Ware.WaterJug, 1) },
            });
            l.Add(new ChainDef
            {
                Key = "ration", Title = "fish cooked, a ration made at a tavern, eaten", Products = new[] { Ware.Ration }, Use = UseKind.Eaten,
                Links = { R("cooked fish 1054", 1054, 11054), R("ration 11030", 11030) },
            });
            l.Add(new ChainDef
            {
                Key = "mining", Title = "iron ore, coal and stone collected and stored", Products = new[] { Ware.IronOre, Ware.Coal, Ware.Stone }, Use = UseKind.Stored,
                Links = { Collect(Ware.IronOre), Collect(Ware.Coal), Collect(Ware.Stone) },
                ExtraStock = { (Ware.Bread, 6) },
                Note = "a mine needs food in its store per units extracted (catalogue deposit rule): bread in the hall store",
                PurposeDesigns = { Forge, Smithy, LogCollector, Hearth, StoneWorkshop, LimeKiln, Well },
                PurposeNote = "iron ore: forge BLD-061 (1021 ore+charcoal -> iron bar; charcoal 1051 at the hearth BLD-054 from logs of BLD-005), smithy BLD-017 (1010 bar+log -> felling axe, a tool at BLD-005); stone: stone workshop BLD-055 (1069 log+stone -> stone axe); coal: lime kiln BLD-016 (21017 stone+water+coal -> mortar, a building material; water at the well BLD-010)",
            });
            l.Add(new ChainDef
            {
                Key = "metallurgy", Title = "charcoal burnt, iron ore smelted to a bar, the bar stored or used", Products = new[] { Ware.IronBar }, Use = UseKind.StoredOrInput,
                Links = { R("charcoal 1051", 1051, 11051), R("iron bar 1021", 1021, 11021) },
                PurposeDesigns = { Smithy, LogCollector },
                PurposeNote = "iron bar: smithy BLD-017 (1010 bar+log -> felling axe), log collector BLD-005 (the logs, and where the axe is used)",
            });
            l.Add(new ChainDef
            {
                Key = "tools", Title = "an iron bar made into a felling axe, the axe used to collect logs", Products = new[] { Ware.FellingAxe }, Use = UseKind.ToolUsed,
                Links = { R("felling axe 1010", 1010), Collect(Ware.Log) }, ToolTargetWare = Ware.Log,
            });
            l.Add(new ChainDef
            {
                Key = "armour", Title = "hide made into light armour, worn", Products = new[] { Ware.LightArmour }, Use = UseKind.Equipped,
                Links = { R("light armour 11083", 11083, 1083) },
            });
            l.Add(new ChainDef
            {
                Key = "weapon", Title = "an iron bar made into a spear, armed (lone: no purpose)", Products = new[] { Ware.IronSpear }, Use = UseKind.Equipped,
                Links = { R("iron spear 1077", 1077) }, NoPurpose = true,
                Note = "lone world: nobody to fight and no hunting row: declining to make a weapon is correct (\"no purpose: not made\"), never a PASS",
            });
            l.Add(new ChainDef
            {
                Key = "weapon-threat", Title = "a spear made and armed after a second person struck the person", Products = new[] { Ware.IronSpear }, Use = UseKind.Equipped,
                Links = { R("iron spear 1077", 1077) }, Threat = true, Args = { ["social"] = "1" },
                SecondPerson = "the purpose: a second adult who struck the person at tick 0 (a remembered threat), run with --social 1",
            });
            l.Add(new ChainDef
            {
                Key = "construction", Title = "a scout's hut placed, supplied, built; then a building upgraded", Products = new Ware[0], Use = UseKind.Built, Days = 8,
                Links = { new ChainLink("site placed", LinkKind.SitePlaced), new ChainLink("materials delivered", LinkKind.Contribute), new ChainLink("labour", LinkKind.Labour), new ChainLink("site completed", LinkKind.SiteCompleted), new ChainLink("upgrade placed", LinkKind.UpgradePlaced), new ChainLink("upgrade completed", LinkKind.UpgradeCompleted) },
                ExtraStock = { (Ware.Log, 12), (Ware.Stone, 4), (Ware.Plank, 6) }, SiteDesign = ScoutsHut,
                Note = "materials of a scout's hut (BLD-008) and of a collector shelter's level 2 (Log 4, Plank 6) in the hall store",
            });
            foreach (var c in l) DeclareAlternatives(c);
            return l;
        }

        public static readonly ushort Forge = CatId.Building(61), Smithy = CatId.Building(17), LogCollector = CatId.Building(5), Hearth = CatId.Building(54),
            StoneWorkshop = CatId.Building(55), LimeKiln = CatId.Building(16);

        /// <summary>
        /// D30 WP6 (lead ruling 3): what a product is FOR, from its catalogue interaction rows, for the chain's use: eaten (the Self rows
        /// with an Eat effect: the channels relieved), used (its rows on things other than people: target kind and effect), armed (an
        /// Equip row; weapon or armour by strike or defence), a tool (its multipliers: effect and target). Null: no alternatives are
        /// declared for that use (water, stored, built, made).
        /// </summary>
        public static string Purpose(Ware w, UseKind use)
        {
            var o = Catalogue.OfWare(w);
            if (o == null) return null;
            var parts = new SortedSet<string>(StringComparer.Ordinal);
            switch (use)
            {
                case UseKind.Eaten:
                    foreach (var r in o.Interactions)
                        if (r.TargetKind == TargetKind.Self && r.Effects.Any(e => e.Kind == EffectKind.Eat))
                            foreach (var e in r.Effects) if (e.Kind == EffectKind.Eat || e.Kind == EffectKind.NeedRelief) parts.Add(e.Kind + " " + e.A);
                    break;
                case UseKind.Used:
                    foreach (var r in o.Interactions)
                        if (r.TargetKind != TargetKind.Npc) foreach (var e in r.Effects) parts.Add(r.TargetKind + ":" + e.Kind + (e.Kind == EffectKind.NeedRelief || e.Kind == EffectKind.Fill ? " " + e.A : ""));
                    break;
                case UseKind.Equipped:
                    if (o.Interactions.Any(r => r.Effects.Any(e => e.Kind == EffectKind.Equip))) parts.Add(o.StrikeAttack > 0 ? "armed: weapon" : o.Defence > 0 ? "armed: armour" : "armed");
                    break;
                case UseKind.ToolUsed:
                    foreach (var t in o.ToolMultiplier) parts.Add(t.Effect + "@" + t.Target);
                    break;
                default: return null;
            }
            return parts.Count == 0 ? null : string.Join("; ", parts);
        }

        /// <summary>D30 WP6 (lead ruling 3): each make link whose recipe makes a chain product accepts the other recipes at the same station
        /// whose product has the same <see cref="Purpose"/> (catalogue data; any level of the station).</summary>
        static void DeclareAlternatives(ChainDef c)
        {
            var alt = new List<Ware>();
            foreach (var k in c.Links)
            {
                if (k.Kind != LinkKind.Recipe) continue;
                var r0 = Recipe(k.Recipes[0]);
                var made = r0.Outputs.Select(q => q.Ware).Where(w => c.Products.Contains(w)).ToList();
                if (made.Count == 0) continue;
                var purposes = new HashSet<string>(made.Select(w => Purpose(w, c.Use)).Where(p => p != null));
                if (purposes.Count == 0) continue;
                var ids = new List<ushort>();
                foreach (var r in Catalogue.Recipes.Where(r => r.Station == r0.Station && !k.Recipes.Contains(r.Id)).OrderBy(r => r.Id))
                    foreach (var q in r.Outputs)
                        if (!c.Products.Contains(q.Ware) && purposes.Contains(Purpose(q.Ware, c.Use)))
                        {
                            if (!ids.Contains(r.Id)) ids.Add(r.Id);
                            if (!alt.Contains(q.Ware)) alt.Add(q.Ware);
                        }
                k.Alternatives = ids.ToArray();
            }
            c.AltProducts = alt.ToArray();
        }

        public static ChainDef Get(string key) => All().Concat(Families()).FirstOrDefault(c => c.Key == key) ?? throw new ArgumentException("unknown chain " + key + "; chains: " + string.Join(", ", All().Select(c => c.Key)) + ", stations (the station families)");

        /// <summary>
        /// D30 WP6: one chain per station family, read from the catalogue: every building with recipes gives a chain
        /// <c>station:BLD-xxx</c> whose links are its recipes, one link each (crop recipes: plant, tend, harvest), independent (every
        /// recipe's inputs are stocked, once), the station set to the highest MinLevel of its recipes, a water jug carried when a recipe
        /// needs water. PASS = every link reached (made); the product's use is not required. More rows get real evidence; nothing is
        /// inferred.
        /// </summary>
        public static List<ChainDef> Families()
        {
            var l = new List<ChainDef>();
            foreach (var b in Catalogue.Buildings)
            {
                var rs = Catalogue.Recipes.Where(r => r.Station == b.CatId).OrderBy(r => r.Id).ToList();
                if (rs.Count == 0) continue;
                var c = new ChainDef
                {
                    Key = "station:" + CatId.Code(b.CatId), Title = "every recipe of " + CatId.Code(b.CatId) + " made once", Use = UseKind.Made, Days = 4, Batches = 1, Independent = true,
                    Products = rs.SelectMany(r => r.Outputs).Select(q => q.Ware).Distinct().ToArray(),
                    StationLevel = (byte)Math.Max(1, rs.Max(r => (int)r.MinLevel)),
                };
                if (rs.Any(r => r.Inputs.Any(q => q.Ware == Ware.Water))) { c.Links.Add(Fill()); c.Carry.Add((Ware.WaterJug, 1)); }
                foreach (var r in rs)
                {
                    if (r.Crop) { c.Links.Add(new ChainLink("plant " + r.Id, LinkKind.Plant) { Recipes = new[] { r.Id } }); c.Links.Add(new ChainLink("harvest " + r.Id, LinkKind.Harvest) { Recipes = new[] { r.Id } }); }
                    else c.Links.Add(R(string.Join("+", r.Outputs.Select(q => q.Ware.ToString())) + " " + r.Id, r.Id));
                }
                if (rs.Any(r => r.Crop)) c.Days = 6;
                l.Add(c);
            }
            return l;
        }

        public static RecipeDef Recipe(ushort id)
        {
            foreach (var r in Catalogue.Recipes) if (r.Id == id) return r;
            return null;
        }

        /// <summary>The stations (designs) a chain needs, from its links' catalogue rows (first recipe of a link), in link order, distinct.</summary>
        public static List<ushort> Stations(ChainDef c)
        {
            var l = new List<ushort>();
            void Add(ushort d) { if (d != 0 && !l.Contains(d)) l.Add(d); }
            foreach (var k in c.Links)
                switch (k.Kind)
                {
                    case LinkKind.Recipe: case LinkKind.Plant: case LinkKind.Tend: case LinkKind.Harvest:
                        var r = Recipe(k.Recipes[0]); if (r == null) throw new InvalidOperationException("chain " + c.Key + ": no recipe " + k.Recipes[0]); Add(r.Station); break;
                    case LinkKind.Collect: Add(CollectorDesign(k.Ware)); break;
                    case LinkKind.Fill: Add(Well); break;
                }
            foreach (var d in c.ExtraDesigns) Add(d);
            return l;
        }

        /// <summary>The collection building of a raw ware: a primary collector (shelter) or the design whose deposit is that ware.</summary>
        public static ushort CollectorDesign(Ware w)
        {
            var d = World.CollectorOf(w);
            if (d != null) return d.CatId;
            foreach (var b in Catalogue.Buildings) if (b.Deposit != null && b.Deposit.Ware == w) return b.CatId;
            return 0;
        }

        /// <summary>The wares a chain produces itself (outputs of its recipe links, crop outputs, collected wares, water from a fill).</summary>
        public static HashSet<Ware> Produced(ChainDef c)
        {
            var h = new HashSet<Ware>();
            foreach (var k in c.Links)
            {
                if (k.Kind == LinkKind.Recipe || k.Kind == LinkKind.Harvest) foreach (var id in k.Recipes) { var r = Recipe(id); if (r != null) foreach (var q in r.Outputs) h.Add(q.Ware); }
                if (k.Kind == LinkKind.Collect) h.Add(k.Ware);
                if (k.Kind == LinkKind.Fill) h.Add(Ware.Water);
            }
            return h;
        }

        /// <summary>The raw inputs stocked in the hall store: each recipe link's (first recipe's) inputs not produced by the chain itself,
        /// times <see cref="ChainDef.Batches"/>, plus <see cref="ChainDef.ExtraStock"/>. Water is never stocked (it travels only in a vessel).</summary>
        public static List<(Ware ware, int count)> Stock(ChainDef c)
        {
            var earlier = new HashSet<Ware>(); // made by an earlier link: not stocked (a recipe that returns its own input, sheep to wool, is stocked)
            var need = new SortedDictionary<Ware, int>();
            foreach (var k in c.Links)
            {
                if (k.Kind == LinkKind.Recipe || k.Kind == LinkKind.Plant)
                {
                    var r = Recipe(k.Recipes[0]);
                    foreach (var q in r.Inputs)
                    {
                        if (q.Ware == Ware.Water || !c.Independent && earlier.Contains(q.Ware)) continue;
                        need[q.Ware] = (need.TryGetValue(q.Ware, out int n) ? n : 0) + q.Count * c.Batches;
                    }
                }
                var one = new ChainDef { Links = { k } };
                earlier.UnionWith(Produced(one));
            }
            foreach (var (w, n) in c.ExtraStock) need[w] = (need.TryGetValue(w, out int m) ? m : 0) + n;
            return need.Select(kv => (kv.Key, kv.Value)).ToList();
        }
    }
}
