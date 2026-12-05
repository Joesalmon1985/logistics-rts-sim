using System;
using System.Collections.Generic;
using System.Linq;

namespace God.Catalogue
{
    public enum ArgType { Unused, Int, Ware, WareOrZero, Cat, Channel, Permille, Flag, WaterMode }

    /// <summary>The schema facts the tool checks against (UN0 enums, contracts 23.7): kinds 1-30 (P2-2: Fill; P2-3: Plant, Tend, Harvest; D27 batch C: Train; D30: Shoot, Inscribe, ReadRecord, Sound), target kinds, source requirements, argument types.</summary>
    public static class Spec
    {
        public static readonly string[] EffectKinds =
        {
            null, "Forage", "DrinkWash", "Eat", "NeedRelief", "CollectRaw", "Deposit", "Install", "Occupy", "WorkInput", "RecipeWork", "Fuel", "PlaceSite",
            "Contribute", "Labour", "HoldOut", "Strike", "Equip", "Treat", "Relieve", "Play", "Herd", "Fill", "Plant", "Tend", "Harvest", "Train", "Shoot", "Inscribe", "ReadRecord", "Sound",
            null, null, null, null, null, null, null, null, null, // 31-39 reserved
            "Transport", // 40 D30 catalogue B
            "Capture",   // 41 D30 catalogue B
        };

        public static readonly string[] TargetKinds = { "None", "Self", "Npc", "Lot", "Node", "Facing", "Building", "Site", "Fixture", "ForagePlace", "RawNode", "WaterPoint", "Placement" };
        public static readonly string[] SourceReqs = { "EmptyHand", "Ware", "Class", "Tool", "Any" };
        public static readonly string[] PlacementRules = { "Any", "Land", "Coast", "Terrain", "InSettlement", "Settlement", "Road" };
        public static readonly string[] Capabilities = { "Storage", "Sleep", "Fixtures", "Workstation", "Collect", "Hearth", "Water", "Sanitation", "Shelter", "Field" };

        static readonly Dictionary<string, ArgType[]> Args = new Dictionary<string, ArgType[]>
        {
            ["Forage"] = new[] { ArgType.Ware, ArgType.Int, ArgType.Unused },
            ["DrinkWash"] = new[] { ArgType.WaterMode, ArgType.Permille, ArgType.Unused }, // D27: 0 drink, 1 wash, 2 used up by a fixture
            ["Eat"] = new[] { ArgType.Channel, ArgType.Unused, ArgType.Unused },
            ["NeedRelief"] = new[] { ArgType.Channel, ArgType.Permille, ArgType.Unused },
            ["CollectRaw"] = new[] { ArgType.Ware, ArgType.Int, ArgType.Cat },
            ["Deposit"] = new[] { ArgType.WareOrZero, ArgType.Int, ArgType.Unused },
            ["Install"] = new[] { ArgType.Flag, ArgType.Unused, ArgType.Unused },
            ["Occupy"] = new[] { ArgType.Int, ArgType.Int, ArgType.Unused }, // D30 WP2: B the extra sight an occupant of a fixture place gains (0 none)
            ["WorkInput"] = new[] { ArgType.WareOrZero, ArgType.Unused, ArgType.Unused },
            ["RecipeWork"] = new[] { ArgType.Int, ArgType.Unused, ArgType.Unused },
            ["Fuel"] = new[] { ArgType.Int, ArgType.Int, ArgType.Permille },
            ["PlaceSite"] = new[] { ArgType.Cat, ArgType.Int, ArgType.Unused },
            ["Contribute"] = new[] { ArgType.Ware, ArgType.Int, ArgType.Unused },
            ["Labour"] = new[] { ArgType.Int, ArgType.Unused, ArgType.Unused },
            ["HoldOut"] = new[] { ArgType.Unused, ArgType.Unused, ArgType.Unused },
            ["Strike"] = new[] { ArgType.Int, ArgType.Permille, ArgType.Unused },
            ["Equip"] = new[] { ArgType.Int, ArgType.Int, ArgType.Unused },
            ["Treat"] = new[] { ArgType.Channel, ArgType.Permille, ArgType.Int },
            ["Relieve"] = new[] { ArgType.Channel, ArgType.Permille, ArgType.Int },
            ["Play"] = new[] { ArgType.Permille, ArgType.Permille, ArgType.Unused },
            ["Herd"] = new[] { ArgType.Ware, ArgType.Int, ArgType.Cat },
            ["Fill"] = new[] { ArgType.Ware, ArgType.Int, ArgType.Unused }, // P2-2: A Water, B units one vessel holds
            ["Plant"] = new[] { ArgType.Int, ArgType.Unused, ArgType.Unused },   // P2-3: A the crop recipe id (0 = by design or the bench)
            ["Tend"] = new[] { ArgType.Int, ArgType.Unused, ArgType.Unused },    // P2-3: A the tends a full yield takes
            ["Harvest"] = new[] { ArgType.Int, ArgType.Unused, ArgType.Unused }, // P2-3: A the tends a full yield takes (0 = always full)
            ["Train"] = new[] { ArgType.Int, ArgType.Int, ArgType.Int }, // D27 batch C: A 0 strike / 1 evasion, B practice points, C Energy pressure
            ["Shoot"] = new[] { ArgType.Ware, ArgType.Int, ArgType.Unused }, // D30 WP1: A the ammunition ware, B units one shot spends (0 = 1)
            ["Inscribe"] = new[] { ArgType.Int, ArgType.Unused, ArgType.Unused }, // D30 WP2: A 0 mark the place at a node, 1 count a lot, 2 name a dead person on an installed fixture
            ["ReadRecord"] = new[] { ArgType.Unused, ArgType.Unused, ArgType.Unused }, // D30 WP2: the reader's place memory takes the record
            ["Sound"] = new[] { ArgType.Int, ArgType.Int, ArgType.Unused }, // D30 WP2: A range in nodes, B Safety pressure
            ["Transport"] = new[] { ArgType.Flag, ArgType.Int, ArgType.Cat }, // D30: A medium (1 water), B ticks per water node, C the vessel object
            ["Capture"] = new[] { ArgType.Ware, ArgType.Int, ArgType.Cat }, // D30: A the living ware; on a RawNode it is captured alive (B units, C the collector building); on a Fixture it must be kept there in water (B, C 0)
        };

        public static ArgType[] ArgTypes(string kind) => Args.TryGetValue(kind, out var a) ? a : null;

        public static int KindId(string kind) => Array.IndexOf(EffectKinds, kind);

        public static int ChannelIndex(string name) => Array.IndexOf(UaContent.Channels, name);

        /// <summary>The numeric value of an argument, or an error text. Names are resolved against wares, catalogue codes and need channels.</summary>
        public static bool Resolve(object arg, ArgType type, CatalogueDoc doc, WareTable wares, out int value, out string error)
        {
            value = 0; error = null;
            string s = null; long n = 0; bool isNum = false;
            if (arg == null) { if (type == ArgType.Unused) return true; error = "missing argument"; return false; }
            if (arg is System.Text.Json.JsonElement je)
            {
                if (je.ValueKind == System.Text.Json.JsonValueKind.Number) { n = je.GetInt64(); isNum = true; }
                else if (je.ValueKind == System.Text.Json.JsonValueKind.String) s = je.GetString();
                else { error = "bad json " + je.ValueKind; return false; }
            }
            else if (arg is string str) s = str;
            else if (arg is int i) { n = i; isNum = true; }
            else if (arg is long l) { n = l; isNum = true; }
            else { error = "bad type " + arg.GetType().Name; return false; }

            switch (type)
            {
                case ArgType.Unused: error = "argument must be unused"; return false;
                case ArgType.Int: if (!isNum || n < 0 || n > short.MaxValue) { error = "int 0-32767 expected"; return false; } value = (int)n; return true;
                case ArgType.Flag: if (!isNum || n < 0 || n > 1) { error = "flag 0/1 expected"; return false; } value = (int)n; return true;
                case ArgType.WaterMode: if (!isNum || n < 0 || n > 2) { error = "0 drink, 1 wash or 2 fixture use expected"; return false; } value = (int)n; return true;
                case ArgType.Permille: if (!isNum || n < 0 || n > 1000) { error = "permille 0-1000 expected"; return false; } value = (int)n; return true;
                case ArgType.Channel:
                    if (isNum) { if (n < 0 || n > 11) { error = "channel 0-11 expected"; return false; } value = (int)n; return true; }
                    value = ChannelIndex(s); if (value < 0) { error = "unknown channel " + s; return false; } return true;
                case ArgType.Ware:
                case ArgType.WareOrZero:
                    if (isNum) { if (n == 0 && type == ArgType.WareOrZero) { value = 0; return true; } error = "ware name expected"; return false; }
                    if (!wares.Has(s)) { error = "unknown ware " + s; return false; }
                    value = wares.Id(s); return true;
                case ArgType.Cat:
                    if (isNum) { value = (int)n; return true; }
                    value = CatOf(doc, s); if (value == 0) { error = "unknown catalogue code " + s; return false; } return true;
            }
            return false;
        }

        public static int CatOf(CatalogueDoc doc, string code)
        {
            if (code == null) return 0;
            foreach (var o in doc.Objects) if (o.Id == code) return o.CatId;
            foreach (var b in doc.Buildings) if (b.Id == code) return b.CatId;
            return 0;
        }

        /// <summary>The need channels a row relieves: effect arguments of the relief kinds (the Eat effect names Hunger, Fuel relieves Warmth).</summary>
        public static IEnumerable<int> ReliefChannels(EffectData e, CatalogueDoc doc, WareTable wares)
        {
            int v;
            switch (e.Kind)
            {
                case "DrinkWash":
                    if (Resolve(e.A, ArgType.WaterMode, doc, wares, out v, out _) && v < 2) yield return v == 0 ? 5 : 6; // D27: 2 relieves nobody
                    break;
                case "NeedRelief": case "Treat": case "Relieve": case "Eat":
                    if (Resolve(e.A, ArgType.Channel, doc, wares, out v, out _)) yield return v;
                    break;
                case "Fuel": yield return 2; break;
                case "Play": yield return 9; break;
            }
        }
    }

    /// <summary>The active rows (generated content): UA-initial implemented rows and the one endowment-only definition.</summary>
    public static class Rows
    {
        public static bool IsActive(RowBase r, object def) => def != null && (r.Status == "implemented" || (r.Status == "staged" && IsEndowment(def)));

        static bool IsEndowment(object def) => def is ObjectDefData o && o.EndowmentOnly;

        public static IEnumerable<ObjectRow> ActiveObjects(CatalogueDoc d) => d.Objects.Where(o => IsActive(o, o.Def)).OrderBy(o => o.CatId);
        public static IEnumerable<BuildingRow> ActiveBuildings(CatalogueDoc d) => d.Buildings.Where(b => IsActive(b, b.Def)).OrderBy(b => b.CatId);
    }
}
