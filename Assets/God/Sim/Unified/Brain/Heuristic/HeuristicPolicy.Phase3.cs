using System.Collections.Generic;

namespace God.Sim.Unified
{
    /// <summary>
    /// D28 WP4 (Phase 3 productive intelligence, design <c>docs/unification/experiments/D28_PHASE3_DESIGN.md</c>): the Phase 3 switches as one
    /// bit mask (the runner's <c>--p3 hex</c>) and the foraging-only food arm (<c>--food-mode forage</c>, lead ruling D: food from foraging
    /// only, everything else unchanged). Each planning ability added in D28 sits behind its own switch so pins and A/B arms stay possible.
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>D28 batch 3 item 1: the switches kept after the per-switch paired runs (each alone on top of the default 0xf, 5 seeds x
        /// 15 days, developed3,stock:2, infinite and C3 finite forage; D28_PHASE3_RESULTS.md batch 3 section 1). Retired for good (left in
        /// code, default off) because alone they cost births or survival: CropDemand, GrowFrame, WaterCarry, StoreVisible, PartialTake,
        /// DepositFood (rule: mean births or alive more than 2% below B in a regime on 3 or more of 5 seeds). The kept mask is the P' arm;
        /// none is default-on (only the original 0xf).</summary>
        public const int P3Kept = 0x3bfccf;

        /// <summary>D28 bits of the <c>--p3</c> mask, in this order (bit 0 first).</summary>
        public static readonly ReadOnlyArray<string> P3Names = new ReadOnlyArray<string>("CropRoute", "SeedFetch", "NestedMakes", "BetterTools", "CropDemand", "GrowFrame", "CropChains", "FoodAhead",
            "WaterCarry", "StoreVisible", "ToolSelect", "RipeCleared", "PlotOccupied", "TendWorth", "FieldReach", "ChainOdds", "FieldBinTake", "ToldStations", "PartialTake", "ToolLife", "LevelPlans", "DepositTold", "DepositFood");

        /// <summary>The switches as a mask (bit i = <see cref="P3Names"/>[i]).</summary>
        public int P3Mask
        {
            get
            {
                bool[] v = { CropRoute, SeedFetch, NestedMakes, BetterTools, CropDemand, GrowFrame, CropChains, FoodAhead, WaterCarry, StoreVisible, ToolSelect, RipeCleared, PlotOccupied, TendWorth, FieldReach, ChainOdds, FieldBinTake, ToldStations, PartialTake, ToolLife, LevelPlans, DepositTold, DepositFood };
                int m = 0;
                for (int i = 0; i < v.Length; i++) if (v[i]) m |= 1 << i;
                return m;
            }
            set
            {
                CropRoute = (value & 1) != 0; SeedFetch = (value & 2) != 0; NestedMakes = (value & 4) != 0; BetterTools = (value & 8) != 0;
                CropDemand = (value & 16) != 0; GrowFrame = (value & 32) != 0; CropChains = (value & 64) != 0; FoodAhead = (value & 128) != 0;
                WaterCarry = (value & 256) != 0; StoreVisible = (value & 512) != 0; ToolSelect = (value & 1024) != 0; RipeCleared = (value & 2048) != 0;
                PlotOccupied = (value & 4096) != 0; TendWorth = (value & 8192) != 0; FieldReach = (value & 16384) != 0; ChainOdds = (value & 32768) != 0; FieldBinTake = (value & 65536) != 0; ToldStations = (value & 131072) != 0; PartialTake = (value & 262144) != 0; ToolLife = (value & 524288) != 0; LevelPlans = (value & 1048576) != 0; DepositTold = (value & 2097152) != 0; DepositFood = (value & 4194304) != 0;
            }
        }

        /// <summary>D28 slice 1: plant when a valued recipe the person knows needs the crop's output (not only when hungry).</summary>
        public bool CropDemand; // D30: not in the reference policy (see D30_REFERENCE_POLICY.md)
        /// <summary>D28 slice 1: planting is a goal-stack frame that lays out each crop input (one at a time, fetched as any input), then plants.</summary>
        public bool GrowFrame; // D30: not in the reference policy (see D30_REFERENCE_POLICY.md)
        /// <summary>D28 slice 2: a crop's output is a ware the person can come by (a field it knows and the seed), harvested when obtained.</summary>
        public bool CropChains = true; // D30: folded into the reference policy
        /// <summary>D28 slice 3: food that keeps is worth making up to the person's own one-day consumption.</summary>
        public bool FoodAhead = true; // D30: folded into the reference policy
        /// <summary>D28 batch 2, slice 6: a water vessel is a durable means of water (filled, not used up), planned at the water's own depth.</summary>
        public bool WaterCarry = true; // D30: folded into the reference policy
        /// <summary>D28 batch 2, slice 4: deposit where the ware stays in sight (the store's last sighting shows it or room among its 3 shown
        /// wares); and its own harvest's outputs are remembered lying in the field's output bin.</summary>
        public bool StoreVisible; // D30: not in the reference policy (see D30_REFERENCE_POLICY.md)
        /// <summary>D28 batch 2, slice 5: the carried tool that shortens a row most, at every row (collection, site labour, recipe work, plant, harvest).</summary>
        public bool ToolSelect = true; // D30: folded into the reference policy
        /// <summary>D28 batch 2 (R132 fix): its own harvest taken ends its ripe belief there (no retry of a stale "ripe").</summary>
        public bool RipeCleared = true; // D30: folded into the reference policy
        /// <summary>D28 batch 2 (R133 fix): a plant refused Full remembers the field occupied for a growing time (until its own harvest there).</summary>
        public bool PlotOccupied = true; // D30: folded into the reference policy
        /// <summary>D28 batch 2: walk back to tend its own growing crop when a tend is due and the yield it adds is worth the walk.</summary>
        public bool TendWorth = true; // D30: folded into the reference policy
        /// <summary>D28 batch 2: a remembered field grows its output for chain planning up to <see cref="FieldReachRange"/> nodes away (not only <c>CropRange</c>).</summary>
        public bool FieldReach = true; // D30: folded into the reference policy
        public int FieldReachRange = 36;
        /// <summary>D28 batch 3: a food chain is valued by its own odds of completion: each Make intention for a made food (and each Grow
        /// intention) it starts and each it completes are counted in its own experience, and the food's worth is scaled by
        /// (completed + 1) / (started + 1), the one in progress not counted against itself.</summary>
        public bool ChainOdds;
        /// <summary>D28 batch 3: a harvest refused Full (the field's output bin holds untaken outputs) is learned from: its next harvest
        /// there first takes the crop's outputs out of the bin (into the hand, then stored as any carried ware), then harvests.</summary>
        public bool FieldBinTake = true; // D30: folded into the reference policy
        /// <summary>D28 batch 3: a station it was told of (a building place heard from another person) counts as reachable for a recipe;
        /// the plan walks to the told place to see it (seeing confirms it into memory, or refutes it) instead of building one.</summary>
        public bool ToldStations = true; // D30: folded into the reference policy
        /// <summary>D28 batch 3: a TAKE from a building with a count is submitted when in reach even if the legality mask (which probes a
        /// whole-lot take) does not allow TAKE: same-ware lots merge in a bin and soon weigh more than a carry, while a part of the lot is a
        /// take the motor accepts. The motor still decides; a refusal is learned from as any.</summary>
        public bool PartialTake; // D30: not in the reference policy: redundant under the motor's carry-sized TAKE mask (meaningful only with --take-mask whole)
        /// <summary>D28 batch 3, slice 7: a tool is worth the work it saves over its life at the person's own rate of use: per use the row's
        /// ticks (a recipe row: the station's least recipe labour) times the saving over the best tool carried, times the uses it expects
        /// (its own count of uses the tool would have shortened so far, at most the tool's catalogue uses), as value
        /// (<see cref="LabourPerValue"/>).</summary>
        public bool ToolLife = true; // D30: folded into the reference policy
        /// <summary>D28 batch 3, slice 8: a recipe that runs only at a higher level is plannable at a remembered station believed to be
        /// at that level or whose level it has not yet learned; the level is learned from the station's answer (worked: at least that
        /// level; refused NoInteraction: below it); a building's next level is also worth the best value of what it unlocks.</summary>
        public bool LevelPlans = true; // D30: folded into the reference policy
        public long LevelMakes, LevelRefusals;
        /// <summary>D28 batch 3, slice 9: a raw ware collected only near a building (iron ore by a mine) whose deposit the person does not
        /// remember next to such a building is sought at a told place of that building kind (it then sees the deposit and the building
        /// and remembers them); the told place is the person's own knowledge, shared by Tell, as for <see cref="ToldStations"/>.</summary>
        public bool DepositTold = true; // D30: folded into the reference policy
        public long DepositWalks;
        /// <summary>D28 batch 3, slice 9: a deposit whose catalogue row says it needs food to be worked (iron ore: one food lot in the mine's
        /// store feeds 3 units) and that refused the person's collection NotEnough is fed first: a carried food lot is put in the store of
        /// the collection building beside it, then the ore is collected (the deposit is not avoided for that refusal).</summary>
        public bool DepositFood = true; // D30: in the reference (a seed plot's deposit is fed: wild seed is otherwise never collected)
        public long DepositFeeds;

        /// <summary>D28 batch 3 (<see cref="DepositFood"/>): the catalogue's food per units for the deposit a collection building works (0 none).</summary>
        private static int DepositFoodPer(ushort design) { var bd = Catalogue.Building(design); return bd != null && bd.Deposit != null ? bd.Deposit.FoodPerUnits : 0; }

        /// <summary>D30: food is seen in the store of a collecting building beside the raw node of the ware (so a refusal there means the
        /// node is picked bare, not unfed).</summary>
        private bool FedSeenNear(Ware w, int node, long tick)
        {
            foreach (var pr in Means.Producers(w))
            {
                if (pr.Effect != EffectKind.CollectRaw) continue;
                int bi = BuildingNear(pr.NeedsBuilding, node, pr.Radius);
                if (bi < 0) continue;
                var bx = _m.Memory[bi];
                foreach (var fw in Means.Foods) if (SeenSlot(in bx, fw, tick) > 0) return true;
            }
            return false;
        }

        /// <summary>D30: the ticks a regenerating deposit worked by the design takes to regrow one unit (0: none known or not regrowing).</summary>
        private int RegrowTicks(ushort design)
        {
            var bd = Catalogue.Building(design);
            if (bd == null || bd.Deposit == null || bd.Deposit.Kind != DepositKind.Regenerating || bd.Deposit.RegenPerDay <= 0) return 0;
            return (int)(DayTicks / bd.Deposit.RegenPerDay);
        }

        /// <summary>D28 batch 3 (<see cref="DepositFood"/>): the step feeds a deposit (a food put in a collection building's store while a deposit waits).</summary>
        private bool FeedStep(in HPlanStep s) => DepositFood && _m.DepositHungry.Count > 0 && s.Source != Ware.None && Means.Foods.Contains(s.Source);

        /// <summary>D28 batch 3 (<see cref="DepositFood"/>): a carried food (the least nutritious) to feed a deposit with (None: none carried).</summary>
        private Ware FoodToFeed()
        {
            Ware best = Ware.None; int bn = int.MaxValue;
            foreach (var w in Means.Foods) { if (Carried(w) <= 0) continue; var o = InteractionBook.Default.OfWare(w); int n = o != null ? o.Nutrition : 0; if (n < bn) { bn = n; best = w; } }
            return best;
        }

        /// <summary>D30: the nearest remembered forage place of a food (the least walk and work), to feed a deposit with; false none.</summary>
        private bool FoodToGather(int depth, out HPlanStep step)
        {
            step = default; int best = int.MaxValue; bool found = false;
            foreach (var w in Means.Foods)
            {
                if (Room(w) <= 0) continue;
                foreach (var pr in Means.Producers(w))
                {
                    if (pr.Effect != EffectKind.Forage) continue;
                    int k = Known(pr.Kind, pr.Cat);
                    if (k < 0) continue;
                    int c = _g.Distance(_p.Node, _m.Memory[k].Node) * 7 + pr.Row.Ticks;
                    if (c < best) { best = c; step = UseOf(k, pr.Row, Ware.None, c, depth, "forage " + w); found = true; }
                }
            }
            return found;
        }

        /// <summary>D28 batch 3 (<see cref="LevelPlans"/>): the nearest remembered building of the design not believed below the level (-1 none).</summary>
        private int LevelStation(ushort design, int level)
        {
            int best = -1, bd = int.MaxValue;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building || x.Class != design || x.AvoidUntil > _p.Tick) continue;
                if (_m.LevelBelief.TryGetValue(x.Id, out int lv) && lv < level) continue;
                int d = _g.Distance(_p.Node, x.Node);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        /// <summary>D28 batch 3 (<see cref="LevelPlans"/>): the best net value (value less what making it uses up) of a known recipe the design's level unlocks (0 none).</summary>
        private int UnlockValue(ushort design, int level)
        {
            var bd = Catalogue.Building(design);
            if (bd == null) return 0;
            int v = 0;
            foreach (var r in bd.Recipes)
            {
                if (r.Crop || r.MinLevel != level || !KnowsRecipe(r)) continue;
                foreach (var q in r.Outputs) { int c = RecipeCost(r, q.Ware, 0); int g = c == int.MaxValue ? 0 : GoodValue(q.Ware) - c; if (g > v) v = g; } // net of what making it uses up
            }
            return v;
        }

        /// <summary>D28 batch 3 (<see cref="ToolLife"/>): the value of the work a tool saves over its expected life (see there).</summary>
        private int ToolLifeValue(Ware w, ToolRow tr, int overPermille, int uses)
        {
            int baseTicks = tr.Row != null && tr.Row.Ticks > 0 ? tr.Row.Ticks : 0;
            if (baseTicks == 0 && tr.Effect == EffectKind.RecipeWork)
            {
                var bd = Catalogue.Building(tr.Cat);
                if (bd != null) foreach (var r in bd.Recipes) if (!r.Crop && r.LabourTicks > 0 && (baseTicks == 0 || r.LabourTicks < baseTicks)) baseTicks = r.LabourTicks;
            }
            if (baseTicks <= 0) return 0;
            var o = InteractionBook.Default.OfWare(w);
            int life = o != null && o.Uses > 0 ? o.Uses : 300, expect = uses < life ? uses : life;
            int lpv = LabourPerValue > 0 ? LabourPerValue : 1;
            long saved = (long)baseTicks * (overPermille - tr.Permille) / 1000 * expect;
            long v = saved / lpv;
            return v > 100000 ? 100000 : (int)v;
        }

        /// <summary>D28 batch 3 (<see cref="ToldStations"/>): the nearest told place of this building design, or -1.</summary>
        private int ToldOf(ushort design)
        {
            int best = -1, bd = int.MaxValue;
            for (int i = 0; i < _m.Told.Count; i++)
                if (_m.Told[i].Class == design) { int d = _g.Distance(_p.Node, _m.Told[i].Node); if (d < bd) { bd = d; best = i; } }
            return best;
        }

        /// <summary>D28 batch 3 (<see cref="ChainOdds"/>): the key of an intention in <see cref="HeuristicMind.ChainTried"/>: a made food's ware, or -1 for growing.</summary>
        private int ChainKey(HGoal goal, int arg) => !ChainOdds ? 0 : goal == HGoal.Make && MadeFood((Ware)arg) ? arg : goal == HGoal.Crop ? -1 : 0;

        /// <summary>D28 batch 3: the worth <paramref name="v"/> scaled by its own completion odds for <paramref name="key"/> (the intention in progress excluded).</summary>
        private int ChainScaled(int v, int key, bool inProgress)
        {
            if (key == 0) return v;
            _m.ChainTried.TryGetValue(key, out int tried); _m.ChainDone.TryGetValue(key, out int done);
            if (inProgress && tried > 0) tried--;
            if (done > tried) done = tried;
            return (int)((long)v * (done + 1) / (tried + 1));
        }

        /// <summary>D28 arm F (lead ruling D): no Make intention for a food that some recipe makes and no crop intention; foraging, drinking,
        /// building, collecting and making anything else are unchanged. Off (false) in every default run.</summary>
        public bool ForageOnlyFood;

        /// <summary>A food a recipe makes (not a forage food): the food the foraging arm never makes.</summary>
        private bool MadeFood(Ware w) => Means.Foods.Contains(w) && !Means.ForageFoods.Contains(w);

        /// <summary>D28 diagnostics (not state, not hashed): refusals of the person's own crop uses, by "effect:status".</summary>
        public readonly SortedDictionary<string, long> CropRefused = new SortedDictionary<string, long>(System.StringComparer.Ordinal);

        private void NoteCropRefused(EffectKind eff, MotorStatus st)
        {
            string k = eff + ":" + st;
            CropRefused[k] = CropRefused.TryGetValue(k, out long n) ? n + 1 : 1;
        }

        /// <summary>D28 batch 2 diagnostics (not state, not hashed; <see cref="Ware.None"/> = off): the ware whose Make candidacy
        /// <see cref="MakeProbe"/> explains, by the first gate that drops it (and, when infeasible, each producer's missing part).</summary>
        public Ware ProbeWare;
        public readonly SortedDictionary<string, long> MakeProbe = new SortedDictionary<string, long>(System.StringComparer.Ordinal);

        private void NoteProbe(string k, long by = 1) => MakeProbe[k] = MakeProbe.TryGetValue(k, out long n) ? n + by : by;

        /// <summary>Why no producer of <paramref name="w"/> is feasible: per producer, the first missing part (recipe, station, input).</summary>
        private void ProbeInfeasible(Ware w)
        {
            foreach (var pr in Means.Producers(w))
            {
                if (pr.Effect != EffectKind.RecipeWork) continue;
                string id = "r" + pr.Recipe.Id + " ";
                if (!KnowsRecipe(pr.Recipe)) { NoteProbe(id + "unknown recipe"); continue; }
                if (!StationReachable(pr.Cat)) { NoteProbe(id + "station " + pr.Cat + " not reachable"); continue; }
                int miss = 0;
                foreach (var q in pr.Recipe.Inputs)
                {
                    if (WareKnown(q.Ware, 0)) continue;
                    miss++;
                    NoteProbe(id + "input " + q.Ware + " unknown");
                    foreach (var fp in Means.Producers(q.Ware))
                        if (fp.Effect == EffectKind.Fill)
                        {
                            NoteProbe(id + "  " + q.Ware + (Known(fp.Kind, fp.Cat) < 0 ? ": no point remembered" : ": point remembered, no vessel known"));
                            NoteProbe(id + "    vessel " + fp.Vessel + " known at depth 0/1: " + WareKnown(fp.Vessel, 0) + "/" + WareKnown(fp.Vessel, 1));
                            foreach (var vp in Means.Producers(fp.Vessel))
                                if (vp.Effect == EffectKind.RecipeWork)
                                {
                                    string vs = KnowsRecipe(vp.Recipe) ? StationReachable(vp.Cat) ? "station ok" : "station " + vp.Cat + " not reachable" : "recipe unknown";
                                    foreach (var vq in vp.Recipe.Inputs) vs += " " + vq.Ware + (WareKnown(vq.Ware, 1) ? "+" : WareKnown(vq.Ware, 0) ? "~" : "-");
                                    NoteProbe(id + "    vessel r" + vp.Recipe.Id + " " + vs);
                                }
                        }
                    if (CropFieldFor(q.Ware, (i, d) => true, out _, 200) >= 0)
                        NoteProbe(id + "  " + q.Ware + (CropFieldFor(q.Ware, (i, d) => true, out _) >= 0 ? ": field in range, seed unknown" : ": a field remembered beyond CropRange"));
                }
                NoteProbe(id + "missing inputs " + miss);
            }
        }
    }
}
