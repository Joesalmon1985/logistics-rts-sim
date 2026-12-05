using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// S2 (D16.2 stage 2, D16.5, D16.6): manufacturing and upgrades as persistent multi-step intentions. Two more intentions are
    /// scored by the same generic utility as the others: <see cref="HGoal.Make"/> (a ware some catalogue recipe produces, valued by
    /// what it does: a food by its nutrition, a tool by the labour it saves on rows the person itself works, a furnishing by the
    /// reliefs of its fixture row) and <see cref="HGoal.Upgrade"/> (a building's next level, valued by the storage and fixture slots
    /// it adds). Their plans live on a goal stack in the person's mind (<see cref="HFrame"/>: make, obtain, build, upgrade, install):
    /// each decision expands the top frame by at most a few steps, a frame keeps what was already done for it, and interruptions
    /// leave the stack in place, so "get a log, go to the bench, lay it out, work it, take the stool, install it" survives many
    /// decisions and is re-planned from the person's own memory when something fails. The frames read only catalogue rows
    /// (RecipeDef inputs and outputs, the WorkInput, RecipeWork, Install, PlaceSite, Contribute and Labour rows): a new recipe row is
    /// reasoned about by being in the catalogue, with no decision function of its own. Integers only (Brain_Budget).
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>S2 counters: make/upgrade candidates scored, stack steps executed, frames pushed, completed and failed.</summary>
        public long ToldStationWalks, FieldBinTakes;
        public long MakeCandidates, UpgradeCandidates, StackSteps, FramesPushed, FramesDone, FramesFailed;
        /// <summary>E1: benches left for another station after refusing an input as full (others' goods lie there).</summary>
        public long BenchesLeftFull;
        /// <summary>Bounded planning of the stack: at most this many frames and this many expansions per decision.</summary>
        public int MaxStack = 8, MaxStackExpansions = 12; // E1: deeper chains (garment <- cloth <- wool <- sheep, with stations to build)
        /// <summary>Ticks a failed make or upgrade intention is given up for.</summary>
        public int MakeGiveUpTicks = 1500;
        /// <summary>Added to a food's value (half its nutrition plus a quarter of hunger).</summary>
        public int FoodBase = 40;
        /// <summary>Weight (permille) of making and upgrading against the other investments (building, collecting).</summary>
        public int MakePermille = 2000;
        /// <summary>Commitment to a begun multi-step intention: a bonus while its stack holds progress (plus patience / 4).</summary>
        public int CommitBonus = 100;
        /// <summary>Decisions an obtain subgoal may spend looking for a source before it fails.</summary>
        public int ObtainSearchSteps = 150;

        private int _stepFrame = -1;
        /// <summary>Diagnostics only (runner side): called with one line per stack expansion when set.</summary>
        public System.Action<int, string> Trace;
        private HFrame _push;

        /// <summary>D20: a design placed only by founding (the HQ's Settlement rule), never as a station or an investment.</summary>
        private bool FoundedOnly(ushort design) { var dm = Means.Design(design); return dm != null && dm.Rule == PlacementRule.Settlement; }

        private int SettleRadius => HqOn ? State.Tuning.Unification.D20.HqDevRadius : State.Tuning.Unification.UN5.SettlementRadius;
        private int SettleMin => State.Tuning.Unification.UN5.SettlementMinBuildings;

        private static int Max(int a, int b) => a > b ? a : b;

        // ================================================================ beliefs

        /// <summary>The settlement rule as the person can judge it: enough remembered buildings near the node (its own memory, not the world).</summary>
        private bool InSettlementBelief(int n)
        {
            if (HqOn) return InDevBelief(n); // D20: the settlement area is an own completed HQ's development area
            int k = 0, r = SettleRadius;
            if (r <= 0) return false;
            foreach (var x in _m.Memory)
                if (x.Kind == TargetKind.Building && _g.Distance(x.Node, n) <= r && ++k >= SettleMin) return true;
            return false;
        }

        /// <summary>The remembered building with the most remembered buildings around it (a settlement it knows), else -1.</summary>
        private int SettlementAnchor()
        {
            if (HqOn) return OwnHqNear(); // D20: the nearest own completed HQ it remembers
            int best = -1, bk = 0, bd = int.MaxValue, r = SettleRadius;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                if (mem[i].Kind != TargetKind.Building) continue;
                int k = 0;
                for (int j = 0; j < mem.Count; j++) if (mem[j].Kind == TargetKind.Building && _g.Distance(mem[i].Node, mem[j].Node) <= r) k++;
                int d = _g.Distance(_p.Node, mem[i].Node);
                if (k > bk || k == bk && d < bd) { bk = k; bd = d; best = mem[i].Node; }
            }
            return bk >= SettleMin ? best : -1;
        }

        /// <summary>An unvisited land node within the settlement radius of the anchor (or of any remembered building that has another
        /// within twice the radius), nearest to the person: standing there shows the ground a settlement site needs. -1 none.</summary>
        private int SettlementGround(int anchor)
        {
            int r = SettleRadius, best = -1, bd = int.MaxValue;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var a = mem[i];
                if (a.Kind != TargetKind.Building) continue;
                if (anchor >= 0 ? _g.Distance(a.Node, anchor) > r : !HasNeighbourBuilding(i, 2 * r)) continue;
                Ring(a.Node, r);
                foreach (int n in _ring)
                {
                    if (_m.Visited[n] > 0 || _m.Terrain[n] == 0 || _m.Passable[n] == 2) continue;
                    int dd = _g.Distance(_p.Node, n);
                    if (dd < bd || dd == bd && n < best) { bd = dd; best = n; }
                }
            }
            return best;
        }

        private bool HasNeighbourBuilding(int i, int within)
        {
            var mem = _m.Memory;
            for (int j = 0; j < mem.Count; j++) if (j != i && mem[j].Kind == TargetKind.Building && _g.Distance(mem[i].Node, mem[j].Node) <= within) return true;
            return false;
        }

        /// <summary>A station of the design is remembered, or the person knows the design and (for a settlement design) a settlement to put it in.</summary>
        private bool StationReachableCore(ushort design)
        {
            if (Known(TargetKind.Building, design) >= 0) return true;
            if (ToldStations && ToldOf(design) >= 0) return true; // D28 batch 3: a station it was told of
            if (!Knowledge.KnowsDesign(_b, design)) return false;
            var d = Means.Design(design);
            if (d == null) return false;
            if (d.Levels.Count > 0) foreach (var q in d.Levels[0].Materials) if (!WareKnown(q.Ware, 2)) return false;
            if (d.Rule != PlacementRule.InSettlement) return true;
            for (int i = 0; i < _m.Memory.Count; i++) if (_m.Memory[i].Kind == TargetKind.Building && HasNeighbourBuilding(i, 2 * SettleRadius)) return true;
            return false;
        }

        /// <summary>Every input of the recipe has a means the person knows of: carried, a store of it, a raw or forage source seen, or a recipe (bounded depth).</summary>
        private bool InputsKnown(RecipeDef r, int depth)
        {
            foreach (var q in r.Inputs) if (!WareKnown(q.Ware, depth)) return false;
            return true;
        }

        private bool WareKnownCore(Ware w, int depth)
        {
            if (Carried(w) > 0) return true;
            int cls = CatalogueMeans.ClassOfWare(w);
            foreach (var x in _m.Memory)
            {
                if ((x.Kind == TargetKind.RawNode || x.Kind == TargetKind.ForagePlace) && x.Class == cls) return true;
                if (x.Kind == TargetKind.Building && !x.Empty) { var d = Means.Design((ushort)x.Class); if (d != null && d.Collects == w || SeenSlot(in x, w, _p.Tick) > 0) return true; }
            }
            if (FillRoute(w, depth, out _)) return true; // P2-2: water from a known fresh point into a vessel it has or can come by
            if (depth >= 2) return false;
            if (CropChains && CropKnown(w, depth)) return true; // D28 slice 2: a field it knows grows it
            foreach (var pr in Means.Producers(w))
                if (pr.Effect == EffectKind.RecipeWork && KnowsRecipe(pr.Recipe) && StationReachable(pr.Cat) && InputsKnown(pr.Recipe, depth + 1)) return true;
            return false;
        }

        /// <summary>S3 (R83, D9.11): a recipe is planned only when the person knows it (founders at the start; others by watching or doing).</summary>
        private bool KnowsRecipe(RecipeDef r) { int i = UnifiedLife.RecipeIndex(r); return i >= 0 && Knowledge.Knows(_b, KnowledgeKind.Recipe, i); }

        private int LevelOf(int building) => _m.LevelBelief.TryGetValue(building, out int l) ? l : 1;

        private int FixturesAt(int node) { int n = 0; foreach (var x in _m.Memory) if (x.Kind == TargetKind.Fixture && x.Node == node) n++; return n; }

        /// <summary>The nearest remembered building that takes a furnishing and is believed to have a free fixture slot (-1 none).</summary>
        private int InstallTargetCore()
        {
            int best = -1, bd = int.MaxValue; long tick = _p.Tick;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building) continue;
                var d = Means.Design((ushort)x.Class);
                if (d == null || !d.Fixtures || d.InstallRow == null || d.Levels.Count == 0) continue;
                if (_m.NoFixtureRoom.TryGetValue(x.Id, out long until) && until > tick) continue;
                int lv = LevelOf(x.Id); if (lv > d.Levels.Count) lv = d.Levels.Count;
                if (d.Levels[lv - 1].FixtureSlots <= FixturesAt(x.Node)) continue;
                int dd = _g.Distance(_p.Node, x.Node);
                if (dd < bd) { bd = dd; best = i; }
            }
            return best;
        }

        /// <summary>D30: the ware is a vessel a ware the stack still needs is drawn into (the jug for the bread's water).</summary>
        private bool HoldsNeeded(Ware vessel)
        {
            foreach (var f in _m.Stack)
            {
                if (f.Kind != HFrameKind.Make || f.Recipe == null) continue;
                for (int i = 0; i < f.Recipe.Inputs.Count && i < 4; i++)
                {
                    var q = f.Recipe.Inputs[i];
                    if (f.Fed(i) >= q.Count) continue;
                    foreach (var pr in Means.Producers(q.Ware)) if (pr.Effect == EffectKind.Fill && pr.Vessel == vessel) return true;
                }
            }
            return false;
        }

        /// <summary>True when a frame of the stack needs the ware (its output, an input, a material, an item to install).</summary>
        private bool StackNeeds(Ware w)
        {
            foreach (var f in _m.Stack)
            {
                if (f.Ware == w) return true;
                if (f.Kind == HFrameKind.Make && f.Recipe != null)
                    for (int i = 0; i < f.Recipe.Inputs.Count && i < 4; i++) if (f.Recipe.Inputs[i].Ware == w && f.Fed(i) < f.Recipe.Inputs[i].Count) return true;
                if (f.Kind == HFrameKind.Build || f.Kind == HFrameKind.Upgrade)
                {
                    var lv = LevelRowOf(f);
                    if (lv != null) for (int i = 0; i < lv.Materials.Count && i < 30; i++) if (lv.Materials[i].Ware == w && (f.Unneeded & (1 << i)) == 0) return true;
                }
            }
            return false;
        }

        /// <summary>E1b: how many more units of the ware its stack needs than it carries (an input not yet laid out, the ware a frame
        /// obtains or makes, a building material still wanted: one each; frames for the same need are not summed).</summary>
        private int StackShortfall(Ware w)
        {
            int want = 0;
            foreach (var f in _m.Stack)
            {
                if (f.Ware == w && want < 1) want = 1;
                if (f.Kind == HFrameKind.Make && f.Recipe != null)
                {
                    int n = 0;
                    for (int i = 0; i < f.Recipe.Inputs.Count && i < 4; i++) if (f.Recipe.Inputs[i].Ware == w && f.Fed(i) < f.Recipe.Inputs[i].Count) n += f.Recipe.Inputs[i].Count - f.Fed(i);
                    if (n > want) want = n;
                }
                if ((f.Kind == HFrameKind.Build || f.Kind == HFrameKind.Upgrade) && want < 1)
                {
                    var lv = LevelRowOf(f);
                    if (lv != null) for (int i = 0; i < lv.Materials.Count && i < 30; i++) if (lv.Materials[i].Ware == w && (f.Unneeded & (1 << i)) == 0) { want = 1; break; }
                }
            }
            return want - Carried(w);
        }

        private HPlanStep LabourStep(int site, DesignMeans d, int dist, int depth)
        {
            if (ToolSelect) // D28 slice 5: the carried labour tool that shortens the labour row most
            {
                var bt = BestCarriedTool(TargetKind.Site, d.Design, EffectKind.Labour, 0, out _);
                if (bt != null) return UseOf(site, bt.Row, bt.Tool, dist * 7 + bt.Row.Ticks + d.Labour, depth, "labour " + CatId.Code(d.Design) + " with " + bt.Tool);
            }
            if (d.ToolLabourRow != null && d.LabourTool != Ware.None && Carried(d.LabourTool) > 0)
                return UseOf(site, d.ToolLabourRow, d.LabourTool, dist * 7 + d.ToolLabourRow.Ticks + d.Labour, depth, "labour " + CatId.Code(d.Design) + " with " + d.LabourTool);
            return UseOf(site, d.LabourRow, Ware.None, dist * 7 + d.LabourRow.Ticks + d.Labour, depth, "labour " + CatId.Code(d.Design));
        }

        // ================================================================ utility: what is worth making or upgrading

        /// <summary>Generic value of holding one more unit of a made ware (0: none now). Read from the catalogue rows only.</summary>
        private int GoodValueCore(Ware w)
        {
            // S2b: a carried furnishing keeps its value while a slot to install it is believed free (its use is installing it)
            bool install = Means.Furnishing.ContainsKey((int)w) && InstallTarget() >= 0;
            // E1: a carried worn good keeps its value until it is worn (its use is putting it on)
            bool wear = Means.Worn.ContainsKey((int)w) && !Wearing(w);
            int lean = LeanValue(w); // D18 (off by default): food that keeps, for the bare days it remembers
            if (Carried(w) > 0 && !install && !wear) return lean;
            var m = _m; var P = m.P;
            int v = 0;
            // E1: a good used on oneself (a remedy, a toy) or worn is worth as much as the needs it relieves press now and soon
            // (generic over the catalogue rows, like a furnishing); a need at rest gives it no value
            if (Means.SelfUse.TryGetValue((int)w, out var self)) v = Max(v, PressValue(self, 0));
            if (Means.Worn.TryGetValue((int)w, out var worn) && !Wearing(w)) v = Max(v, PressValue(null, worn.Amount, worn.Channel));
            var o = InteractionBook.Default.OfWare(w);
            if (o != null && o.Nutrition > 0 && Means.Foods.Contains(w))
            {
                int food = 0;
                foreach (var f in Means.Foods) food += Carried(f);
                int want = 1 + P.RiskAversion / 400, hunger = Need(NeedChannel.Hunger);
                if (food < want || hunger > 250 || FoodAhead && FoodShortAhead(w)) v = Max(v, o.Nutrition / 2 + hunger / 4 + FoodBase); // D28 slice 3: or kept food below a day's own use
            }
            v = Max(v, lean);
            foreach (var tr in Means.ToolRowsOf(w)) // D28 WP2: the rows of this tool, indexed once (ToolRows order)
            {
                if (tr.Tool != w) continue;
                int uses = m.ToolableUses.TryGetValue((int)w, out int u) ? u : 0;
                if (Reference && tr.Kind != TargetKind.Site) uses = ExpectedUses(w, uses); // D30: recurring work: the uses it expects ahead at its own rate (a site's labour ends with the site: its past count)
                // R132: what it saves over the best tool already carried for the row (a stone axe in hand halves an iron axe's gain)
                int over = BetterTools ? CarriedToolPermille(tr) : 1000;
                if (uses >= 3 && over > tr.Permille) v = Max(v, (over - tr.Permille) * (uses >= 20 ? 2 : 1) / 2);
                if (ToolLife && uses >= 3 && over > tr.Permille) v = Max(v, ToolLifeValue(w, tr, over, uses)); // D28 batch 3 (slice 7)
            }
            if (install && Means.Furnishing.TryGetValue((int)w, out var reliefs))
            {
                // S2b: each relief is worth as much as its need presses now (as a food's value follows hunger): a furnishing no
                // longer outbids eating once fixture slots exist at L1 (R95 c)
                int f = 0;
                foreach (var nm in reliefs)
                {
                    int lv = Need(nm.Channel), proj = lv + m.Rate[(int)nm.Channel] * 300 / 1000;
                    if (proj > 1000) proj = 1000;
                    f += nm.Amount * proj / 1000 * (nm.Periodic ? 1000 : FixtureOneShotPermille) / 1000; // E1b: a one-use relief (a latrine) is worth its share over the body's own means
                }
                f = f / 2 + FoodBase;
                v = Max(v, f);
            }
            if (SocialWP4) v = Max(v, ArmsValue(w)); // D30 WP4 (social agent): a weapon is worth its owner's experience of conflict
            if (PreserveSpoiling) { int pv = PreserveValue(w); if (pv > v) { v = pv; if (_purposeOff == 0) PreserveChosen++; } } // D19 WP3 (b) (counted for its own value only)
            if (Reference) v = Max(v, PurposeValue(w, 0)); // D30: the value of a feasible purpose (a vessel of something valued)
            if (Reference) v = Max(v, SpoilSaving(w)); // D30: a keeping food is worth the food it saves from spoiling
            return v;
        }

        /// <summary>E1: what a list of reliefs (or a worn protection of one channel, by its permille) is worth at the person's present
        /// and projected need levels: 0 when no need presses, else half the pressed relief plus <see cref="FoodBase"/>.</summary>
        private int PressValue(System.Collections.Generic.List<NeedMeans> reliefs, int wornPermille, NeedChannel wornCh = NeedChannel.Hunger)
        {
            var m = _m; int f = 0;
            if (reliefs != null)
                foreach (var nm in reliefs)
                {
                    int lv = Need(nm.Channel), proj = lv + m.Rate[(int)nm.Channel] * 300 / 1000;
                    if (proj > 1000) proj = 1000;
                    f += nm.Amount * proj / 1000;
                }
            else
            {
                // a protection is worth the share of the channel's projected rise it removes (its level and rise over about 600 ticks)
                int rate = m.Rate[(int)wornCh], lv = Need(wornCh), proj = lv + (rate > 0 ? rate : 0) * 600 / 1000;
                if (proj > 1000) proj = 1000;
                f = wornPermille * proj / 1000;
            }
            return f <= 0 ? 0 : f / 2 + FoodBase;
        }

        /// <summary>E1: the person's own sense of what it wears (the percept's equipped field).</summary>
        private bool Wearing(Ware w) => _obs[OEquipped] != 0 && _obs[OEquipped] == CatalogueMeans.ClassOfWare(w);

        /// <summary>R132 (D27.5): a Make goal stays feasible while any make of its chain is partly laid out (false: only the goal's own frame).</summary>
        public bool NestedMakes = true;

        /// <summary>S2b: its own stack holds this ware made and waiting at the station, or it saw one lying in a store lately.</summary>
        private bool WaitingOrSeen(Ware w, long tick)
        {
            var m = _m;
            // (E1b: or with its inputs partly laid out there: the rest of the work is feasible though the inputs are no longer seen)
            // (R132: or an intermediate of its chain partly laid out: the iron bar under the axe, once the ore is in the smelter's bin)
            if (m.StackGoal == HGoal.Make && m.StackArg == (int)w) foreach (var f in m.Stack) if (f.Kind == HFrameKind.Make && (f.Ware == w || NestedMakes) && (f.Worked || f.Fed0 + f.Fed1 + f.Fed2 + f.Fed3 > 0)) return true;
            return SeenInStore(w, tick);
        }

        /// <summary>S2b: it saw the ware lying in a store lately (a fresh sighting, no take missed there lately).</summary>
        private bool SeenInStoreScan(Ware w, long tick)
        {
            var m = _m;
            foreach (var x in m.Memory)
                if (x.Kind == TargetKind.Building && SeenSlot(in x, w, tick) > 0 && !(m.TakeMiss.TryGetValue(HeuristicMind.StoreKey(x.Id, w), out long mi) && mi > tick)) return true;
            return false;
        }

        // ================================================================ E1b: net-of-inputs valuation

        /// <summary>E1b: a made good is worth what it gives less what making it uses up (its inputs' own uses and the labour).</summary>
        public bool NetValuation = true;
        /// <summary>E1b: recipe labour ticks per value point, and the value of a collected or foraged unit that is not food (its fetching).</summary>
        public int LabourPerValue = 6, RawInputCost = 5;
        /// <summary>E1b: value points of a route's inputs that weigh as one node of distance when choosing a station.</summary>
        public int RouteCostPerNode = 5;
        /// <summary>E1b: the share (permille) of a one-use fixture relief (a latrine, an ornament) a furnishing is worth: the body has its own means (outdoors, a carried ornament).</summary>
        public int FixtureOneShotPermille = 250;
        // D28 WP2: the depth-0 memo is valid for one (actor, tick); a generation number per (actor, tick) replaces clearing the
        // stamps whenever the actor changes (the same validity, without an 8 KB clear per decision)
        private readonly int[] _costMemo = new int[Wares.PersonalCount]; private readonly long[] _costAt = new long[Wares.PersonalCount]; private int _costActor = -1; private long _costTick = -1, _costGen;

        /// <summary>E1b: the least that making one unit of the ware uses up over the recipes the person knows and can reach (0 when none):
        /// an edible input forgoes half its nutrition (the same scale as <see cref="GoodValue"/>), a made input its own cost, a collected
        /// one its fetching; an input the recipe hands back (shearing) is not used up; recipe labour counts by <see cref="LabourPerValue"/>.</summary>
        private int InputCostCore(Ware w, int depth)
        {
            int k = (int)w;
            if (depth == 0 && _costActor == _p.Actor && _costTick == _p.Tick && _costAt[k] == _costGen) return _costMemo[k];
            int best = int.MaxValue, any = int.MaxValue;
            foreach (var pr in Means.Producers(w))
            {
                if (pr.Effect != EffectKind.RecipeWork || !KnowsRecipe(pr.Recipe)) continue;
                int c = RecipeCost(pr.Recipe, w, depth);
                if (c < any) any = c;
                if (c < best && StationReachable(pr.Cat)) best = c;
            }
            int r = best != int.MaxValue ? best : any != int.MaxValue ? any : 0;
            if (depth == 0) { if (_costActor != _p.Actor || _costTick != _p.Tick) { _costActor = _p.Actor; _costTick = _p.Tick; _costGen++; } _costMemo[k] = r; _costAt[k] = _costGen; }
            return r;
        }

        /// <summary>E1b: what making one unit of the ware by the recipe uses up (int.MaxValue when it does not make it); public for the fixture tests.</summary>
        public int RecipeCost(RecipeDef r, Ware w, int depth)
        {
            int outN = 0;
            foreach (var q in r.Outputs) if (q.Ware == w) outN += Means.OutCount(q); // D18: portions of a processed food
            foreach (var q in r.Inputs) if (q.Ware == w) outN -= q.Count;
            if (outN <= 0) return int.MaxValue;
            long c = r.LabourTicks / (LabourPerValue > 0 ? LabourPerValue : 1);
            foreach (var q in r.Inputs)
            {
                int used = q.Count;
                foreach (var o in r.Outputs) if (o.Ware == q.Ware) used -= o.Count;
                if (used > 0) c += (long)used * ForgoneValue(q.Ware, depth + 1);
            }
            return (int)(c / outN);
        }

        private int ForgoneValue(Ware x, int depth)
        {
            var o = InteractionBook.Default.OfWare(x);
            // D19 WP3 (b): a held surplus that will spoil before it is used is forgone at no cost by preserving it
            if (PreserveSpoiling && depth == 1 && KeepDaysOf(x) >= 0 && Carried(x) > ExpectedUseBesides(x, Max(KeepDaysOf(x) * DayTicksI, DayTicksI / 2), Ware.None)) return 0;
            if (Reference && depth == 1 && AtRisk(x, Ware.None) > 0) return 0; // D30: a unit it would lose to spoiling anyway costs nothing to use
            if (o != null && o.Nutrition > 0) return o.Nutrition / 2;
            foreach (var pr in Means.Producers(x)) if (pr.Effect != EffectKind.RecipeWork) return RawInputCost;
            if (CropChains) { int cc = CropCost(x); if (cc > 0) return cc; } // D28 slice 2: a crop output costs its growing
            if (depth >= 3) return RawInputCost;
            return InputCost(x, depth);
        }

        private readonly System.Collections.Generic.HashSet<int> _levelSeen = new System.Collections.Generic.HashSet<int>(); // D28 batch 3 (LevelPlans): wares already candidates this decision

        private void AddMake(int opportunity, long tick)
        {
            var m = _m; var P = m.P;
            // D28 batch 3 (ChainOdds): a made food in hand beyond what the intention began with completes it (credited once; the stack ends)
            if (ChainOdds && m.StackGoal == HGoal.Make && m.Stack.Count > 0 && m.Stack[0].Kind == HFrameKind.Make && MadeFood(m.Stack[0].Ware) && Carried(m.Stack[0].Ware) > m.Stack[0].Count)
            {
                int ck = (int)m.Stack[0].Ware; m.ChainDone.TryGetValue(ck, out int n); m.ChainDone[ck] = n + 1;
                m.Stack.Clear();
            }
            if (LevelPlans) _levelSeen.Clear();
            foreach (var w in Means.Made)
            {
                bool probe = ProbeWare != Ware.None && w == ProbeWare; // D28 batch 2 diagnostics (counts only)
                if (m.MakeGaveUp.TryGetValue((int)w, out long gu) && gu > tick) { if (probe) NoteProbe("gave up"); continue; }
                if (ForageOnlyFood && MadeFood(w)) continue; // D28 arm F: food from foraging only
                int v = GoodValue(w);
                if (v <= 0) { if (probe) NoteProbe("no value"); continue; }
                // D19 WP3 (c): an output already in stock beyond a day's known demand is worth less
                if (BinFlow && KnownStock(w) > ExpectedUse(w, DayTicksI)) { v = v * StockDiscountPermille / 1000; if (v <= 0) { if (probe) NoteProbe("stock discount"); continue; } }
                // E1b: net of what making it uses up (one in hand or waiting is already made)
                if (NetValuation && Carried(w) == 0 && !MadeWaiting(w)) { int ic = InputCost(w, 0); if (probe) { NoteProbe("evaluated cost"); NoteProbe("sum value", v); NoteProbe("sum input cost", ic); if (v <= ic) NoteProbe("input cost exceeds value"); } v -= ic; if (v <= 0) continue; }
                // S2b: one in hand needs no recipe (it is installed); one made and waiting at its station, or seen lying in a store,
                // is fetched even when the inputs are no longer known
                bool feasible = Carried(w) > 0 || WaitingOrSeen(w, tick);
                if (!feasible && Means.Worn.ContainsKey((int)w) && Wearing(w)) continue;
                if (!feasible) foreach (var pr in Means.Producers(w))
                    if (pr.Effect == EffectKind.RecipeWork && KnowsRecipe(pr.Recipe) && !RouteBlocked(pr.Recipe) && StationReachable(pr.Cat) && InputsKnown(pr.Recipe, 0)) { feasible = true; break; }
                if (!feasible) { if (probe) { NoteProbe("infeasible"); ProbeInfeasible(w); } continue; }
                if (probe) NoteProbe("candidate");
                MakeCandidates++;
                if (ChainOdds) v = ChainScaled(v, ChainKey(HGoal.Make, (int)w), m.StackGoal == HGoal.Make && m.StackArg == (int)w && m.Stack.Count > 0); // D28 batch 3
                _cands.Add(new Cand { Goal = HGoal.Make, Arg = (int)w, Score = v * MakePermille / 1000 * (500 + P.Patience) / 1000 - opportunity });
                if (LevelPlans) _levelSeen.Add((int)w);
            }
            if (LevelPlans) // D28 batch 3 (slice 8): wares made only at a higher level
                foreach (var w in Means.LevelMade)
                {
                    if (_levelSeen.Contains((int)w)) continue; // already a candidate by a level-1 recipe (the loop above)
                    if (m.MakeGaveUp.TryGetValue((int)w, out long gu) && gu > tick) continue;
                    if (ForageOnlyFood && MadeFood(w)) continue;
                    int v = GoodValue(w);
                    if (v <= 0) continue;
                    if (NetValuation && Carried(w) == 0) { int ic = 0; foreach (var pr in Means.LevelProducers(w)) if (KnowsRecipe(pr.Recipe)) { int c = RecipeCost(pr.Recipe, w, 0); if (c != int.MaxValue && (ic == 0 || c < ic)) ic = c; } v -= ic; if (v <= 0) continue; }
                    bool feasible = Carried(w) > 0 || m.StackGoal == HGoal.Make && m.StackArg == (int)w && m.Stack.Count > 0; // or under way (its inputs on the bench)
                    if (!feasible) foreach (var pr in Means.LevelProducers(w))
                        if (KnowsRecipe(pr.Recipe) && LevelStation(pr.Cat, pr.Recipe.MinLevel) >= 0 && InputsKnown(pr.Recipe, 0)) { feasible = true; break; }
                    if (!feasible) continue;
                    MakeCandidates++;
                    if (ChainOdds) v = ChainScaled(v, ChainKey(HGoal.Make, (int)w), m.StackGoal == HGoal.Make && m.StackArg == (int)w && m.Stack.Count > 0);
                    _cands.Add(new Cand { Goal = HGoal.Make, Arg = (int)w, Score = v * MakePermille / 1000 * (500 + P.Patience) / 1000 - opportunity });
                }
            // ---- the next level of one remembered building (the nearest worth it) ----
            int best = -1, bv = 0;
            var mem = m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building || _g.Distance(_p.Node, x.Node) > 12) continue;
                if (m.MakeGaveUp.TryGetValue(-x.Id, out long g2) && g2 > tick) continue;
                var d = Means.Design((ushort)x.Class);
                if (d == null) continue;
                if (!HqOn && x.Class == HqRules.HallDesign) continue; // D25.7: the hall becomes a city only with HqMode 1
                int lv = LevelOf(x.Id);
                if (lv >= d.Levels.Count || lv + 1 >= d.UpgradeRow.Length || d.UpgradeRow[lv + 1] == null) continue;
                var now = d.Levels[lv - 1]; var next = d.Levels[lv];
                bool can = true;
                foreach (var q in next.Materials) if (!WareKnown(q.Ware, 0)) { can = false; break; }
                if (!can) continue;
                bool full = x.LastRefusal == (byte)MotorStatus.Full || m.MyStores.Contains(x.Id);
                int v = (next.Storage - now.Storage) * (full ? 8 : 3) + (next.FixtureSlots - now.FixtureSlots) * 40 - next.Materials.Count * 30 - _g.Distance(_p.Node, x.Node) * 5
                    + (SleepDesign(d) ? PlacesValue(next.SleepSpots - now.SleepSpots, _housing) : 0) // S5: the places it adds, at its housing pressure
                    + (LevelPlans ? UnlockValue((ushort)x.Class, lv + 1) : 0); // D28 batch 3 (slice 8): what the level unlocks
                if (Trace != null && (_p.Tick % 600 == 0 || v > 200)) Trace(_p.Actor, "t" + _p.Tick + " UPGRADE " + CatId.Code((ushort)x.Class) + " L" + (lv + 1) + " value " + v + " storage " + (next.Storage - now.Storage) + " fixtures " + (next.FixtureSlots - now.FixtureSlots) + " materials " + next.Materials.Count + " unlock " + (LevelPlans ? UnlockValue((ushort)x.Class, lv + 1) : 0)); // diagnostics only
                if (v > bv) { bv = v; best = i; }
            }
            if (best >= 0)
            {
                UpgradeCandidates++;
                _cands.Add(new Cand { Goal = HGoal.Upgrade, Arg = mem[best].Id, Score = bv * MakePermille / 1000 * (500 + P.Patience) / 1000 - opportunity });
            }
        }

        // ================================================================ the goal stack

        private enum Ex : byte { Step, Pushed, Done, Failed }

        private bool PlanStack(HGoal goal, int arg, out HPlanStep step)
        {
            step = default;
            var m = _m; long tick = _p.Tick;
            if (m.StackGoal != goal || m.StackArg != arg || m.Stack.Count == 0)
            {
                m.Stack.Clear(); m.StackGoal = goal; m.StackArg = arg;
                if (goal == HGoal.Make && Carried((Ware)arg) > 0 && Means.Furnishing.ContainsKey(arg)) m.Stack.Add(new HFrame { Kind = HFrameKind.Install, Ware = (Ware)arg, Since = tick }); // S2b: one in hand: install it
                else if (goal == HGoal.Make) m.Stack.Add(new HFrame { Kind = HFrameKind.Make, Ware = (Ware)arg, Count = Carried((Ware)arg), Since = tick });
                else if (goal == HGoal.Build) m.Stack.Add(new HFrame { Kind = HFrameKind.Build, Design = (ushort)arg, Count = 0, Since = tick }); // E1: a design with a made material
                else if (goal == HGoal.House || goal == HGoal.Found) m.Stack.Add(new HFrame { Kind = HFrameKind.Build, Design = (ushort)arg, Count = 1, Since = tick }); // S5: a new one, even where one stands
                else if (goal == HGoal.Crop) { if (!GrowRoot(out var gf)) return false; m.Stack.Add(gf); } // D28 slice 1: grow at a field
                else
                {
                    int k = m.FindMem(TargetKind.Building, arg);
                    if (k < 0) return false;
                    m.Stack.Add(new HFrame { Kind = HFrameKind.Upgrade, Building = arg, Design = (ushort)m.Memory[k].Class, Level = LevelOf(arg) + 1, Since = tick });
                }
                FramesPushed++;
                if (ChainOdds) { int ck = ChainKey(goal, arg); if (ck != 0) { m.ChainTried.TryGetValue(ck, out int n); m.ChainTried[ck] = n + 1; } } // D28 batch 3: started
            }
            for (int it = 0; it < MaxStackExpansions; it++)
            {
                int top = m.Stack.Count - 1;
                var f = m.Stack[top];
                var r = Expand(ref f, top, out step);
                m.Stack[top] = f;
                Trace?.Invoke(_p.Actor, "t" + tick + " " + goal + ":" + arg + " depth " + top + " " + f.Kind + " " + f.Ware + " " + CatId.Code(f.Design) + " b" + f.Building + " fed" + f.Fed0 + "/" + f.Fed1 + (f.Worked ? " worked" : "") + (f.Clear ? " clear" : "") + " -> " + r + (r == Ex.Step ? " " + step.Kind + " " + step.Why : ""));
                switch (r)
                {
                    case Ex.Step: _stepFrame = top; StackSteps++; return true;
                    case Ex.Pushed:
                        if (m.Stack.Count >= MaxStack) { Fail(goal, arg, "goal stack too deep"); return false; }
                        _push.Since = tick; m.Stack.Add(_push); FramesPushed++;
                        continue;
                    case Ex.Done:
                        m.Stack.RemoveAt(top); FramesDone++;
                        if (m.Stack.Count == 0)
                        {
                            if (ChainOdds) { int ck = ChainKey(goal, arg); if (ck != 0) { m.ChainDone.TryGetValue(ck, out int n); m.ChainDone[ck] = n + 1; } } // D28 batch 3: completed
                            return false; // the intention is fulfilled
                        }
                        continue;
                    default:
                        if (SetRouteAside(top)) continue; // D30: another recipe route for the make frame below
                        Fail(goal, arg, "frame " + f.Kind + " " + (f.Ware != Ware.None ? f.Ware.ToString() : CatId.Code(f.Design)) + " failed");
                        return false;
                }
            }
            return false;
        }

        private void Fail(HGoal goal, int arg, string why)
        {
            var m = _m;
            FramesFailed++;
            Finding("S2 " + goal + ": " + why);
            if (goal == HGoal.Crop) { GrowFailed(); m.Stack.Clear(); return; } // D28 slice 1: the field is left for a while
            if (goal == HGoal.Build) m.GaveUpUntil[(ushort)arg] = _p.Tick + MakeGiveUpTicks + m.P.Patience; // E1
            else m.MakeGaveUp[goal == HGoal.Make ? arg : goal == HGoal.House || goal == HGoal.Found ? HouseKey(arg) : -arg] = goal == HGoal.Make ? GiveUpUntil((Ware)arg) : _p.Tick + MakeGiveUpTicks + m.P.Patience;
            m.Stack.Clear();
        }

        private Ex Expand(ref HFrame f, int index, out HPlanStep step)
        {
            step = default;
            f.Steps++;
            switch (f.Kind)
            {
                case HFrameKind.Make: return ExpandMake(ref f, index, out step);
                case HFrameKind.Obtain: return ExpandObtain(ref f, out step);
                case HFrameKind.Build: return ExpandBuild(ref f, out step);
                case HFrameKind.Upgrade: return ExpandUpgrade(ref f, out step);
                case HFrameKind.Install: return ExpandInstall(ref f, out step);
                case HFrameKind.Grow: return ExpandGrow(ref f, index, out step); // D28 slice 1
            }
            return Ex.Failed;
        }

        private Ex Push(HFrame child) { _push = child; return Ex.Pushed; }

        // ---- make: recipe -> station (or build it) -> lay out each input (or obtain it) -> work -> take the output ----
        private Ex ExpandMake(ref HFrame f, int index, out HPlanStep step)
        {
            step = default;
            var w = f.Ware;
            // E1: a worn good in hand at the root is put on (its use)
            if (index == 0 && Carried(w) > 0 && Means.Worn.TryGetValue((int)w, out var wn) && !Wearing(w))
            {
                step = new HPlanStep { Kind = HStep.UseSelf, Row = wn.Row, Source = w, Effect = EffectKind.Equip, Cost = wn.Row.Ticks, Depth = 0, Why = "put on " + w };
                return Ex.Step;
            }
            if (BinFlow && f.Haul != Ware.None)
            {
                // D19 WP3 (c): a joint or cleared output taken along: into a store with room for it, else set down
                var hx = f.Haul;
                if (hx != w && Carried(hx) > 0 && !StackNeeds(hx)) { StoreOrDrop(hx, out step); return Ex.Step; } // kept until it is no longer carried
                f.Haul = Ware.None;
            }
            if (Carried(w) > f.Count)
            {
                // D19 WP3 (c): the recipe's joint outputs lying at the station are taken along once (a by-product never stays to block the bin)
                if (BinFlow && !f.Hauled && f.Building != 0)
                {
                    f.Hauled = true;
                    var jx = JointOutputShown(in f);
                    if (jx != Ware.None && Room(jx) > 0)
                    {
                        int jm = _m.FindMem(TargetKind.Building, f.Building);
                        if (jm >= 0)
                        {
                            f.Haul = jx; JointTaken++;
                            step = new HPlanStep { Kind = HStep.Take, TargetKind = TargetKind.Building, TargetId = f.Building, Node = _m.Memory[jm].Node, Mem = jm, Source = jx, Count = Room(jx), Cost = 10, Why = "take the joint output " + jx };
                            return Ex.Step;
                        }
                    }
                }
                // made: a furnishing at the root goes on to be installed (its use); anything else is used by the other intentions
                if (index == 0 && Means.Furnishing.ContainsKey((int)w)) { f = new HFrame { Kind = HFrameKind.Install, Ware = w, Since = f.Since }; return ExpandInstall(ref f, out step); }
                return Ex.Done;
            }
            // S2b / R95 (d): one already made lies in a store it saw lately: fetch that before making another
            if (index == 0 && f.Recipe == null && f.Steps <= 1)
            {
                long tk = _p.Tick;
                foreach (var x in _m.Memory)
                    if (x.Kind == TargetKind.Building && SeenSlot(in x, w, tk) > 0 && !(_m.TakeMiss.TryGetValue(HeuristicMind.StoreKey(x.Id, w), out long mi) && mi > tk))
                        return Push(new HFrame { Kind = HFrameKind.Obtain, Ware = w, Count = f.Count + 1 });
            }
            if (f.Recipe == null)
            {
                int bestCost = int.MaxValue;
                foreach (var pr in Means.Producers(w))
                {
                    if (pr.Effect != EffectKind.RecipeWork || !KnowsRecipe(pr.Recipe) || RouteBlocked(pr.Recipe)) continue; // D30: a route set aside
                    int k = Known(TargetKind.Building, pr.Cat);
                    int tk = k < 0 && ToldStations ? ToldOf(pr.Cat) : -1; // D28 batch 3: a told station
                    int c = k >= 0 ? _g.Distance(_p.Node, _m.Memory[k].Node) : tk >= 0 ? _g.Distance(_p.Node, _m.Told[tk].Node) : Knowledge.KnowsDesign(_b, pr.Cat) && !FoundedOnly(pr.Cat) ? 1000 : int.MaxValue;
                    if (NetValuation && c != int.MaxValue) { int rc = RecipeCost(pr.Recipe, w, 1); c += rc == int.MaxValue ? 1000 : rc / RouteCostPerNode; } // E1b: the route that uses up least
                    if (c != int.MaxValue && !InputsKnown(pr.Recipe, 1)) c += 1000; // D27 batch B: a route with an input it knows no means of (cattle before any herd is seen) ranks after one it can feed
                    if (c < bestCost) { bestCost = c; f.Recipe = pr.Recipe; f.Design = pr.Cat; }
                }
                if (LevelPlans) // D28 batch 3 (slice 8): a recipe of a higher level, at a station not believed below it
                    foreach (var pr in Means.LevelProducers(w))
                    {
                        if (!KnowsRecipe(pr.Recipe) || RouteBlocked(pr.Recipe)) continue;
                        int k = LevelStation(pr.Cat, pr.Recipe.MinLevel);
                        if (k < 0) continue;
                        int c = _g.Distance(_p.Node, _m.Memory[k].Node);
                        if (NetValuation) { int rc = RecipeCost(pr.Recipe, w, 1); c += rc == int.MaxValue ? 1000 : rc / RouteCostPerNode; }
                        if (!InputsKnown(pr.Recipe, 1)) c += 1000;
                        if (c < bestCost) { bestCost = c; f.Recipe = pr.Recipe; f.Design = pr.Cat; f.Building = _m.Memory[k].Id; }
                    }
                if (f.Recipe == null) return Ex.Failed;
            }
            if (f.Recipe.MinLevel > 1 && f.Building == 0) // D28 batch 3 (LevelPlans): the station must be at the level
            {
                int k = LevelStation(f.Design, f.Recipe.MinLevel);
                if (k < 0) return Ex.Failed;
                f.Building = _m.Memory[k].Id;
            }
            // the station: the one it used, else the nearest remembered one, else build one
            int sm = f.Building != 0 ? _m.FindMem(TargetKind.Building, f.Building) : -1;
            if (sm < 0)
            {
                f.ResetFed(); f.Worked = false;
                int k = Known(TargetKind.Building, f.Design);
                if (k < 0 && ToldStations)
                {
                    int t = ToldOf(f.Design); // D28 batch 3: go and see the station it was told of (seeing it makes it a memory)
                    if (t >= 0)
                    {
                        var tp = _m.Told[t];
                        step = new HPlanStep { Kind = HStep.Explore, Node = tp.Node, Cost = _g.Distance(_p.Node, tp.Node) * 7 + 60, Depth = index, Why = "go to a told " + CatId.Code(f.Design) + " to make " + w };
                        ToldStationWalks++;
                        return Ex.Step;
                    }
                }
                if (k < 0)
                {
                    if (!Knowledge.KnowsDesign(_b, f.Design) || FoundedOnly(f.Design)) return Ex.Failed; // D20: an HQ is founded, not built as a station
                    return Push(new HFrame { Kind = HFrameKind.Build, Design = f.Design });
                }
                f.Building = _m.Memory[k].Id; sm = k;
            }
            var dm = Means.Design(f.Design);
            if (dm == null || dm.WorkInputRow == null || dm.RecipeRow == null) return Ex.Failed;
            int dist = _g.Distance(_p.Node, _m.Memory[sm].Node);
            if (f.ClearOut)
            {
                // D19 WP3 (c): the recipe was refused Full: take what the station made out of its output bin (to a store or the ground)
                // and work again; with nothing to see there, today's behaviour (take its own back and work elsewhere for a while)
                f.ClearOut = false;
                var ox = OutputShown(in f);
                if (ox != Ware.None)
                {
                    int room = Room(ox);
                    if (room <= 0) { f.ClearOut = true; if (FreeFor(ox, out step)) return Ex.Step; f.ClearOut = false; }
                    else
                    {
                        if (ox != w) f.Haul = ox;
                        OutBinsCleared++;
                        step = new HPlanStep { Kind = HStep.Take, TargetKind = TargetKind.Building, TargetId = f.Building, Node = _m.Memory[sm].Node, Mem = sm, Source = ox,
                            Count = room, Cost = dist * 7 + 10, Why = "clear the output " + ox };
                        return Ex.Step;
                    }
                }
                f.Clear = true; f.ResetFed(); _m.BenchAvoided[f.Building] = _p.Tick;
            }
            if (f.Clear || f.Worked)
            {
                // take back what lies on the bench, or the output that waits
                int room = Room(f.Worked ? w : f.Recipe != null && f.Recipe.Inputs.Count > 0 ? f.Recipe.Inputs[0].Ware : w);
                if (f.HandsFull) { f.HandsFull = false; if (FreeFor(w, out step)) return Ex.Step; } // S2b: what lies there did not fit: free the hands first
                if (room <= 0 && !FreeFor(w, out step)) return Ex.Failed;
                if (room <= 0) return Ex.Step;
                step = new HPlanStep { Kind = HStep.Take, TargetKind = TargetKind.Building, TargetId = f.Building, Node = _m.Memory[sm].Node, Mem = sm, Source = w,
                    Count = f.Worked && f.Steps <= 40 ? room : 1, Cost = dist * 7 + 10, Why = f.Worked ? "take " + w : "clear the bench" };
                return Ex.Step;
            }
            var r = f.Recipe;
            if (ClearLeftovers(ref f, dm, sm, dist, out step)) return Ex.Step;
            for (int i = 0; i < r.Inputs.Count && i < 4; i++)
            {
                var q = r.Inputs[i];
                int need = q.Count - f.Fed(i);
                if (need <= 0) continue;
                int have = Carried(q.Ware);
                if (have > need)
                {
                    // exactly what the recipe takes is laid out (the inputs decide the product): set the surplus down first
                    step = new HPlanStep { Kind = HStep.Drop, Source = q.Ware, Count = have - need, Cost = 2, Why = "set down surplus " + q.Ware };
                    return Ex.Step;
                }
                if (have > 0)
                {
                    step = UseOf(sm, dm.WorkInputRow, q.Ware, dist * 7 + dm.WorkInputRow.Ticks, index, "lay out " + q.Ware + " for " + w);
                    return Ex.Step;
                }
                return Push(new HFrame { Kind = HFrameKind.Obtain, Ware = q.Ware, Count = need });
            }
            step = ToolUse(sm, dm.RecipeRow, dm.Design, r.Id, dist * 7, r.LabourTicks, index, "make " + w); // D28 slice 5: the best carried tool (off: empty hand)
            if (SharesInputs(r)) step.Design = r.Id; // D25.16: the work USE names the planned recipe where the bench alone cannot tell it
            return Ex.Step;
        }

        /// <summary>
        /// D25.16: true when another recipe of the same station takes exactly the same inputs (wares and counts), so what lies on the
        /// bench cannot select it; the work USE then names the recipe id as its design. Otherwise it names none and the bench decides
        /// (S2 ByInputs), as before.
        /// </summary>
        private static bool SharesInputs(RecipeDef r)
        {
            var st = Catalogue.Building(r.Station);
            if (st == null) return false;
            foreach (var o in st.Recipes)
            {
                if (o.Id == r.Id || o.Inputs.Count != r.Inputs.Count) continue;
                bool same = true;
                foreach (var q in r.Inputs)
                {
                    int n = 0;
                    foreach (var x in o.Inputs) if (x.Ware == q.Ware) n += x.Count;
                    int m = 0;
                    foreach (var x in r.Inputs) if (x.Ware == q.Ware) m += x.Count;
                    if (n != m) { same = false; break; }
                }
                if (same) return true;
            }
            return false;
        }

        /// <summary>E1b: decisions of a make frame within which leftovers are cleared from its bench (a bound on take-and-set-down).</summary>
        public int ClearLeftoverSteps = 60;
        /// <summary>E1b: leftovers cleared from benches (counter).</summary>
        public long LeftoversCleared;

        /// <summary>
        /// E1b: what lies on a bench decides the product (S2), so others' leftovers there (seen lying at the station now, made by none
        /// of the station's recipes, so lying among the laid-out inputs) make the bench useless to everyone. Before laying out its
        /// first input the person takes every such ware off (one ware per step; a surplus of its own inputs blocks as much as a foreign
        /// ware, and the percept shows wares, not counts); after that, wares its recipe does not take. What it took and does not need
        /// is put away (a raw ware into a store, anything else set down); what its recipe takes it lays out again. Only at a station
        /// without its own storage (whose input bin is not a store) and only while no other person stands at the bench (their work
        /// may lie there). Its own percept only.
        /// </summary>
        private bool ClearLeftovers(ref HFrame f, DesignMeans dm, int sm, int dist, out HPlanStep step)
        {
            step = default;
            var cw = f.Cleared;
            if (cw != Ware.None)
            {
                // the leftover taken off: put it away (it is not used by this intention)
                f.Cleared = Ware.None;
                if (Carried(cw) > 0 && !StackNeeds(cw))
                {
                    if (Means.RawWares.Contains(cw) && PlanDeposit(cw, out step)) { step.Why = "store the leftover " + cw; return true; }
                    step = new HPlanStep { Kind = HStep.Drop, Source = cw, Count = Carried(cw), Cost = 2, Why = "set down the leftover " + cw };
                    return true;
                }
            }
            if (dm.Storage > 0 || dist > Reach.Store || f.Steps > ClearLeftoverSteps || _p.EntityShows == null) return false;
            int e = EntityOf(TargetKind.Building, f.Building);
            if (e < 0) return false;
            int node = _m.Memory[sm].Node;
            for (int o = 0; o < _p.EntityCount; o++)
                if (o != e && Percept.TargetKindOf(_p.EntityKind[o]) == TargetKind.Npc && _g.Distance(_p.EntityNode[o], node) <= Reach.Store) return false;
            // before it lays anything out, the bench must hold nothing of others' (the percept shows wares, not counts: a surplus of
            // its own inputs blocks the product as much as a foreign ware); once it has laid out an input, only foreign wares
            bool own = f.Fed0 + f.Fed1 + f.Fed2 + f.Fed3 == 0;
            for (int k = 0; k < Percept.StoreShows; k++)
            {
                var x = _p.EntityShows[e * Percept.StoreShows + k];
                if (x == Ware.None || !own && Takes(f.Recipe, x) || StationMakes(f.Design, x)) continue;
                int room = Room(x);
                if (room <= 0) return FreeFor(x, out step);
                f.Cleared = x; LeftoversCleared++;
                step = new HPlanStep { Kind = HStep.Take, TargetKind = TargetKind.Building, TargetId = f.Building, Node = node, Mem = sm, Source = x, Count = room, Cost = dist * 7 + 10, Why = "clear the leftover " + x };
                return true;
            }
            return false;
        }

        private bool InputsCarried(RecipeDef r) { foreach (var q in r.Inputs) if (Carried(q.Ware) < q.Count) return false; return true; }

        private static bool Takes(RecipeDef r, Ware x) { foreach (var q in r.Inputs) if (q.Ware == x) return true; return false; }

        private bool StationMakes(ushort design, Ware x)
        {
            foreach (var pr in Means.Producers(x)) if (pr.Effect == EffectKind.RecipeWork && pr.Cat == design) return true;
            return false;
        }

        // ---- obtain: carried -> a store of it -> forage or collect -> make it ----
        private Ex ExpandObtain(ref HFrame f, out HPlanStep step)
        {
            step = default;
            var w = f.Ware;
            int have = Carried(w), room = Room(w);
            if (have >= f.Count || have > 0 && room <= 0) return Ex.Done;
            if (room <= 0)
            {
                if (CropChains && have == 0 && CropObtain(ref f, out step, out var cx0)) return cx0; // D28 slice 2: growing or harvesting needs no room in the hands
                // R128 (P2-2 follow-up): a full carry that holds every input of a known recipe for it (a vessel and its water take two
                // places): make it at a station it knows (the inputs leave the hands at the bench, the output then has room) rather than
                // setting an input down to make room
                foreach (var pr in Means.Producers(w))
                    if (pr.Effect == EffectKind.RecipeWork && KnowsRecipe(pr.Recipe) && Known(TargetKind.Building, pr.Cat) >= 0 && InputsCarried(pr.Recipe))
                        return Push(new HFrame { Kind = HFrameKind.Make, Ware = w, Count = have });
                if (FreeFor(w, out step)) return Ex.Step;
                if (Trace != null) { var sb = new System.Text.StringBuilder(); for (int k = 0; k < ObsSchema.CarrySlots; k++) if (_carryCount[k] > 0) sb.Append(_carryWare[k]).Append('x').Append(_carryCount[k]).Append(' '); Trace(_p.Actor, "ROOM FAIL " + w + " carry " + sb + " load " + _load + " used " + _used); }
                return Ex.Failed;
            }
            long tick = _p.Tick;
            int bestCost = int.MaxValue; bool found = false;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Building || x.Empty) continue; // a store refused as full is exactly one to take from
                // S2b / R95 (d): a store where it saw the ware lying (its own fresh sighting), or one that collects it
                int seen = SeenSlot(in x, w, tick);
                var d = Means.Design((ushort)x.Class);
                if (seen == 0 && (d == null || d.Collects != w || d.Storage <= 0)) continue;
                if (seen == 0 && x.ShowSeen > 0 && tick - x.ShowSeen <= StoreBeliefTicks) continue; // seen lately without it
                if (_m.TakeMiss.TryGetValue(HeuristicMind.StoreKey(x.Id, w), out long miss) && miss > tick) continue;
                int c = _g.Distance(_p.Node, x.Node) * 7 + 10 - (seen > 0 ? 5 : 0);
                if (c < bestCost)
                {
                    bestCost = c; found = true;
                    step = new HPlanStep { Kind = HStep.Take, TargetKind = TargetKind.Building, TargetId = x.Id, Node = x.Node, Mem = i, Source = w,
                        Count = Min(f.Count - have, room), Cost = c, Why = "take " + w + " from a store" };
                }
            }
            // forage or collect it, or build the collection shelter its source needs (never a step that sets goods down: the stack may need them)
            if (PlanWare(w, 1, out var s) && s.Kind != HStep.Drop && (s.Effect != EffectKind.Deposit || FeedStep(in s)) && s.Cost < bestCost) { step = s; bestCost = s.Cost; found = true; }
            if (Reference) ExchangeRoute(w, Min(f.Count - have, room), ref step, ref bestCost, ref found); // D30: exchange from a known holder or stall (filled in by the social code)
            if (found) return Ex.Step;
            if (CropChains && CropObtain(ref f, out step, out var cx)) return cx; // D28 slice 2: harvest its own crop, wait for it, or grow it
            // P2-2 (D25.1 minimal step): water needs a vessel in the hand: come by one first (a store of it, or make it)
            if (FillRoute(w, 0, out var vessel) && vessel != Ware.None) return Push(new HFrame { Kind = HFrameKind.Obtain, Ware = vessel, Count = 1 });
            foreach (var pr in Means.Producers(w))
                if (pr.Effect == EffectKind.RecipeWork && (Known(TargetKind.Building, pr.Cat) >= 0 || Knowledge.KnowsDesign(_b, pr.Cat)))
                    return Push(new HFrame { Kind = HFrameKind.Make, Ware = w, Count = have });
            // no known store or collectable source: go where its raw source was seen (its store stands near it), else look around, for a while
            if (f.Steps < ObtainSearchSteps && (!Reference || Searchable(w))) // D30: an intermediate only recipes make is not searched for
            {
                int cls = CatalogueMeans.ClassOfWare(w), src = -1, sd = int.MaxValue;
                foreach (var x in mem) if (x.Kind == TargetKind.RawNode && x.Class == cls) { int dd = _g.Distance(_p.Node, x.Node); if (dd < sd) { sd = dd; src = x.Node; } }
                if (src >= 0 && sd > 2) { step = new HPlanStep { Kind = HStep.Explore, Node = src, Design = 1, Cost = sd * 7, Why = "go to where " + w + " is found" }; return Ex.Step; }
                step = new HPlanStep { Kind = HStep.Explore, Node = src, Cost = 400, Why = "look for " + w };
                return Ex.Step;
            }
            {
                int stores = 0, empty = 0, missed = 0;
                foreach (var x in mem)
                {
                    if (x.Kind != TargetKind.Building) continue;
                    var d = Means.Design((ushort)x.Class);
                    if (d == null || d.Collects != w) continue;
                    stores++; if (x.Empty) empty++;
                    if (_m.TakeMiss.TryGetValue(HeuristicMind.StoreKey(x.Id, w), out long mm) && mm > tick) missed++;
                }
                if (Trace != null) { var sb = new System.Text.StringBuilder(); foreach (var x in mem) if (x.Kind == TargetKind.Building || x.Kind == TargetKind.RawNode) sb.Append(x.Kind == TargetKind.Building ? "B" : "R").Append(x.Class).Append('@').Append(_g.Distance(_p.Node, x.Node)).Append(' '); Trace(_p.Actor, "OBTAIN FAIL " + w + " mem " + mem.Count + ": " + sb); }
                Finding("S2 obtain " + w + " failed: stores known " + (stores > 3 ? "4+" : stores.ToString()) + ", seen empty " + (empty > 3 ? "4+" : empty.ToString()) + ", take missed " + (missed > 3 ? "4+" : missed.ToString()));
            }
            return Ex.Failed;
        }

        /// <summary>Room for <paramref name="w"/> without giving up anything the stack needs: a carried raw ware goes to a store, anything else is set down.</summary>
        private bool FreeFor(Ware w, out HPlanStep step)
        {
            step = default;
            for (int k = 0; k < ObsSchema.CarrySlots; k++)
            {
                var c = _carryWare[k];
                if (c == Ware.None || c == w || _carryCount[k] <= 0 || StackNeeds(c) || Wearing(c)) continue;
                bool tool = false; foreach (var tr in Means.ToolRows) if (tr.Tool == c) { tool = true; break; }
                if (tool || KeptForUse(c)) continue; // E1b: a good its use leaves in the hand (a toy) is kept like a tool
                if (Reference && HoldsNeeded(c)) continue; // D30: the vessel the stack's water is drawn into is kept like a tool
                if (Means.RawWares.Contains(c) && PlanDeposit(c, out step)) return true;
                step = new HPlanStep { Kind = HStep.Drop, Source = c, Cost = 2, Why = "set down " + c + " to carry " + w };
                return true;
            }
            // only a tool or a ware needed later is left in the hands: it goes into a store (it stays there for anyone, and can be
            // taken again), else it is set down
            for (int k = 0; k < ObsSchema.CarrySlots; k++)
            {
                var c = _carryWare[k];
                if (c == Ware.None || c == w || _carryCount[k] <= 0) continue;
                if (PlanDeposit(c, out step)) { step.Why = "store the " + c + " to carry " + w; return true; }
                step = new HPlanStep { Kind = HStep.Drop, Source = c, Cost = 2, Why = "set down " + c + " to carry " + w };
                return true;
            }
            return false;
        }

        /// <summary>E1b: a carried good the person uses on itself without using it up (a toy, a carried ornament).</summary>
        private bool KeptForUse(Ware c)
        {
            if (!Means.SelfUse.TryGetValue((int)c, out var su)) return false;
            foreach (var nm in su) if (nm.Row != null && nm.Row.Effects.Count > 0 && Reusable(nm.Row.Effects[0].Kind)) return true;
            return false;
        }

        // ---- build a design (a station): a begun site (contribute, labour, obtain a material) -> else place one in a settlement it knows ----
        private Ex ExpandBuild(ref HFrame f, out HPlanStep step)
        {
            step = default;
            var d = Means.Design(f.Design);
            if (d == null || d.Levels.Count == 0) return Ex.Failed;
            int b = Known(TargetKind.Building, f.Design);
            if (f.Count == 0 && b >= 0 && _g.Distance(_p.Node, _m.Memory[b].Node) <= 20) return Ex.Done; // S5: a House frame (Count 1) wants a new one
            int site = -1, sd = int.MaxValue;
            int fa = FoundAnchor(d); // S6
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++)
            {
                var x = mem[i];
                if (x.Kind != TargetKind.Site || x.Class != f.Design) continue;
                int dd = _g.Distance(_p.Node, x.Node);
                if (fa >= 0 && _g.Distance(x.Node, _m.Frontier) > SettleRadius) continue; // S6: a founding works a site at the new place only
                // D25 A0: the HQ site at its chosen vertex is worked from however far it is (a founder away for water or food searched
                // for a new site instead, as the site was beyond the 20 steps of an ordinary build)
                if (dd < sd && (dd <= 20 || HqOn && fa >= 0 && d.Rule == PlacementRule.Settlement)) { sd = dd; site = i; }
            }
            if (site >= 0) { f.Placed = true; return WorkSite(ref f, d, d.Levels[0], site, sd, out step); }
            if (f.Count != 0 && f.Placed) return Ex.Done; // S5: the site it worked is gone: the new building stands (or the site was lost)
            int anchor = d.Rule == PlacementRule.InSettlement ? SettlementAnchor() : fa;
            bool planned = PlanBuild(f.Design, anchor, 1, out step);
            if (planned && fa >= 0 && step.Kind == HStep.Place) FoundBuilt++;
            if (planned && step.Kind == HStep.Explore && d.Rule == PlacementRule.InSettlement)
            {
                // S2: a settlement site is searched for among the buildings it knows: walk the unvisited ground around them
                int look = SettlementGround(anchor);
                if (look >= 0) step = new HPlanStep { Kind = HStep.Explore, Node = look, Design = f.Design, Cost = 400, Why = "look for a site in the settlement" };
            }
            if (planned) { if (Trace != null) { int nb = 0, md = 99; foreach (var a in _m.Memory) if (a.Kind == TargetKind.Building) { nb++; foreach (var b2 in _m.Memory) if (b2.Kind == TargetKind.Building && b2.Id != a.Id) { int dd = _g.Distance(a.Node, b2.Node); if (dd < md) md = dd; } } step.Why += " anchor " + anchor + " mem " + _m.Memory.Count + " bld " + nb + " mind " + md; } return Ex.Step; }
            return Ex.Failed;
        }

        /// <summary>One step on a site (new or upgrade): contribute a carried material still believed needed, labour, or obtain a material.</summary>
        private Ex WorkSite(ref HFrame f, DesignMeans d, BuildingLevelDef lv, int site, int dist, out HPlanStep step)
        {
            step = default;
            if (SiteNeeds) for (int i = 0; i < lv.Materials.Count && i < 30; i++) if (SeenSatisfied(_m.Memory[site].Id, lv.Materials[i].Ware)) f.Unneeded |= 1 << i; // D26.3: seen held in full
            for (int i = 0; i < lv.Materials.Count && i < 30; i++)
            {
                var q = lv.Materials[i];
                if ((f.Unneeded & (1 << i)) != 0 || Carried(q.Ware) <= 0) continue;
                foreach (var r in d.ContributeRows)
                    if (r.Source == SourceReq.Ware && r.SourceArg == (int)q.Ware) { step = UseOf(site, r, q.Ware, dist * 7 + r.Ticks, 1, "contribute " + q.Ware); return Ex.Step; }
                f.Unneeded |= 1 << i; // no row takes it here
            }
            if (!f.LabourDone && LabourKnownDone(_m.Memory[site].Id)) f.LabourDone = true; // D19 WP3 (d): it found the labour complete before
            if (!f.LabourDone && d.LabourRow != null) { step = LabourStep(site, d, dist, 1); return Ex.Step; }
            if (HqOn && (d.Rule == PlacementRule.Road || d.Rule == PlacementRule.Settlement))
            {
                // D25 WP2b (B2): a material it knows lying in a store or on the ground is fetched before one it would have to make or collect
                // (the materials in list order stalled an HQ site on a scarce first ware while the others lay in the hall bin)
                int sid = -1 - _m.Memory[site].Id;
                // D25 A0: a led material (the HQ's sheep: five slow trips, one at a time) is fetched before the carried ones, so the longest
                // chain starts first (in list order the sheep began only after the last log and clay, a week after the labour was done)
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < lv.Materials.Count && i < 30; i++)
                    {
                        var q = lv.Materials[i];
                        if ((pass == 0) != Means.LedWares.Contains(q.Ware)) continue;
                        if ((f.Unneeded & (1 << i)) != 0 || KnownFull(sid, q.Ware)) continue;
                        if (TakeForSite(q.Ware, q.Count, 1, out var ts)) { step = ts; return Ex.Step; }
                    }
            }
            for (int i = 0; i < lv.Materials.Count && i < 30; i++)
            {
                var q = lv.Materials[i];
                if ((f.Unneeded & (1 << i)) != 0) continue;
                return Push(new HFrame { Kind = HFrameKind.Obtain, Ware = q.Ware, Count = q.Count });
            }
            // everything it believed missing is there, yet the site stands: someone else's progress is unknown, so look again
            f.Unneeded = 0; f.LabourDone = false;
            step = new HPlanStep { Kind = HStep.Wait, Why = "wait for the site" };
            return Ex.Step;
        }

        // ---- upgrade a building to a level: place the upgrade site on it, then work it like any site ----
        private Ex ExpandUpgrade(ref HFrame f, out HPlanStep step)
        {
            step = default;
            var d = Means.Design(f.Design);
            if (d == null || f.Level < 2 || f.Level > d.Levels.Count || d.UpgradeRow[f.Level] == null) return Ex.Failed;
            int bm = _m.FindMem(TargetKind.Building, f.Building);
            if (bm < 0) return Ex.Failed;
            int node = _m.Memory[bm].Node;
            int site = -1;
            var mem = _m.Memory;
            for (int i = 0; i < mem.Count; i++) if (mem[i].Kind == TargetKind.Site && mem[i].Class == f.Design && mem[i].Node == node) { site = i; break; }
            int dist = _g.Distance(_p.Node, node);
            if (site < 0)
            {
                if (f.Placed && dist <= 2)
                {
                    // the site it placed is gone while the building stands: the level is reached
                    _m.LevelBelief[f.Building] = f.Level;
                    return Ex.Done;
                }
                if (f.Placed) { step = new HPlanStep { Kind = HStep.Explore, Node = node, Design = f.Design, Cost = dist * 7, Why = "go to see the upgrade" }; return Ex.Step; }
                step = UseOf(bm, d.UpgradeRow[f.Level], Ware.None, dist * 7 + d.UpgradeRow[f.Level].Ticks, 1, "begin L" + f.Level + " of " + CatId.Code(f.Design));
                return Ex.Step;
            }
            f.Placed = true;
            return WorkSite(ref f, d, d.Levels[f.Level - 1], site, dist, out step);
        }

        // ---- install a carried furnishing where a fixture slot is believed free ----
        private Ex ExpandInstall(ref HFrame f, out HPlanStep step)
        {
            step = default;
            if (Carried(f.Ware) <= 0) return Ex.Done;
            int k = InstallTarget();
            if (k < 0) return Ex.Failed;
            var d = Means.Design((ushort)_m.Memory[k].Class);
            step = UseOf(k, d.InstallRow, f.Ware, _g.Distance(_p.Node, _m.Memory[k].Node) * 7 + d.InstallRow.Ticks, 1, "install " + f.Ware);
            return Ex.Step;
        }

        // ================================================================ judging the stack's last step (its own proprioception)

        /// <summary>R132 (D27.5): tools are valued against the best one carried for the row, and a use counts for every better tool.</summary>
        public bool BetterTools = true;

        private void CreditTools(HeuristicMind m, TargetKind kind, ushort cat, EffectKind effect, int usedPermille, Ware counted)
        {
            foreach (var t in Means.ToolRows)
                if (t.Kind == kind && t.Cat == cat && t.Effect == effect && t.Tool != counted && t.Permille < usedPermille && StationKnownFor(t.Tool))
                    m.ToolableUses[(int)t.Tool] = (m.ToolableUses.TryGetValue((int)t.Tool, out int u) ? u : 0) + 1; NoteToolUse(m);
        }

        /// <summary>R132: a station that makes the tool is remembered (no use is counted for a tool nobody around can make).</summary>
        private bool StationKnownFor(Ware tool)
        {
            foreach (var pr in Means.Producers(tool)) if (pr.Effect == EffectKind.RecipeWork && Known(TargetKind.Building, pr.Cat) >= 0) return true;
            return false;
        }

        /// <summary>R132: the least permille of a carried tool that shortens the same row as <paramref name="tr"/> (1000: none carried).</summary>
        private int CarriedToolPermille(ToolRow tr)
        {
            int best = 1000;
            foreach (var t in Means.ToolPeers(tr)) // D28 WP2: the rows of the same target and effect with another tool, indexed once
                if (t.Permille < best && Carried(t.Tool) > 0) best = t.Permille;
            if (MemoCrossCheck)
            {
                MemoChecks++; int u = 1000;
                foreach (var t in Means.ToolRows)
                    if (t.Kind == tr.Kind && t.Cat == tr.Cat && t.Effect == tr.Effect && t.Tool != tr.Tool && t.Permille < u && Carried(t.Tool) > 0) u = t.Permille;
                if (u != best) MemoMismatch("CarriedToolPermille " + tr.Tool + " " + best + " != " + u);
            }
            return best;
        }

        private void JudgeFrames(MotorStatus st, long tick)
        {
            var m = _m;
            // the value of tools: an accepted empty-hand use of a row some tool would shorten
            if (st == MotorStatus.Accepted && m.LastControl == Prim.Use && m.LastRow != null && m.LastRow.Effects.Count > 0 && m.LastRow.Source != SourceReq.Tool)
            {
                var tr = Means.ToolFor(m.LastRow.TargetKind, m.LastRow.TargetCat, m.LastRow.Effects[0].Kind);
                if (tr != null) { m.ToolableUses[(int)tr.Tool] = (m.ToolableUses.TryGetValue((int)tr.Tool, out int u) ? u : 0) + 1; NoteToolUse(m); }
                // R132 (D27.5): every other tool that shortens the row counts the use too (the felling axe after the stone axe)
                if (tr != null && BetterTools) CreditTools(m, m.LastRow.TargetKind, m.LastRow.TargetCat, m.LastRow.Effects[0].Kind, 1000, tr.Tool);
            }
            // R132 (D27.5): an accepted use with a tool counts for each tool that shortens the same row more (an iron tool over a stone one)
            else if (BetterTools && st == MotorStatus.Accepted && m.LastControl == Prim.Use && m.LastRow != null && m.LastRow.Effects.Count > 0 && m.LastRow.Source == SourceReq.Tool)
            {
                foreach (var t in Means.ToolRows)
                    if (t.Row == m.LastRow) { CreditTools(m, t.Kind, t.Cat, t.Effect, t.Permille, t.Tool); break; }
            }
            int fi = m.LastFrame;
            m.LastFrame = -1;
            if (fi < 0 || fi >= m.Stack.Count) return;
            var f = m.Stack[fi];
            var eff = m.LastRow != null && m.LastRow.Effects.Count > 0 ? m.LastRow.Effects[0].Kind : EffectKind.None;
            Trace?.Invoke(_p.Actor, "t" + tick + " JUDGE frame " + fi + " " + f.Kind + " " + m.LastControl + " " + eff + " " + st + " src " + m.LastSource + "x" + m.LastSourceCount + " now " + (m.LastSource != Ware.None ? Carried(m.LastSource) : 0));
            if (m.LastControl == Prim.Use)
            {
                switch (eff)
                {
                    case EffectKind.WorkInput:
                        if (st == MotorStatus.Accepted && f.Recipe != null)
                        { for (int i = 0; i < f.Recipe.Inputs.Count && i < 4; i++) if (f.Recipe.Inputs[i].Ware == m.LastSource) { f.AddFed(i, m.LastSourceCount); break; } }
                        else if ((st == MotorStatus.Full || st == MotorStatus.NoInteraction) && f.Fed0 + f.Fed1 + f.Fed2 + f.Fed3 == 0 && !f.Clear
                            && !(m.BenchAvoided.TryGetValue(f.Building, out long ba) && tick - ba < 3000))
                        {
                            m.BenchAvoided[f.Building] = tick; // the next time within 3000 ticks it is cleared (the work there was left)
                            // S2b: a bench it laid nothing on is full: someone else's work lies there; it goes to another station for a while
                            // instead of clearing theirs (else they undo each other's work at one bench)
                            int k = m.FindMem(TargetKind.Building, f.Building);
                            if (k >= 0) { var x = m.Memory[k]; x.AvoidUntil = tick + 300 + m.P.Patience / 2; m.Memory[k] = x; }
                            f.Building = 0; f.ResetFed(); f.Steps += 10;
                        }
                        else if (st == MotorStatus.Full || st == MotorStatus.NoInteraction)
                        {
                            f.Clear = true;
                            // E1: a bench that took part of its inputs and then refused as full holds others' goods: after taking its own
                            // back it works elsewhere for a while (S5-S7's repeated TAKE: lay out, refused, take back, lay out again)
                            if (st == MotorStatus.Full) m.BenchAvoided[f.Building] = tick;
                        }
                        else if (st == MotorStatus.Invalid) { f.Building = 0; f.ResetFed(); }
                        break;
                    case EffectKind.RecipeWork:
                        if (LevelPlans && f.Recipe != null && f.Recipe.MinLevel > 1 && f.Building != 0) // D28 batch 3 (slice 8): the level learned from the answer
                        {
                            if (st == MotorStatus.Accepted) { if (LevelOf(f.Building) < f.Recipe.MinLevel) m.LevelBelief[f.Building] = f.Recipe.MinLevel; LevelMakes++; }
                            else if (st == MotorStatus.NoInteraction) { m.LevelBelief[f.Building] = f.Recipe.MinLevel - 1; LevelRefusals++; }
                        }
                        if (st == MotorStatus.Accepted) { f.Worked = true; f.Hauled = false; }
                        else if (st == MotorStatus.Full && BinFlow && f.Steps <= ClearOutSteps) f.ClearOut = true; // D19 WP3 (c): clear the output bin, then work again
                        else if (st == MotorStatus.NotEnough || st == MotorStatus.NoInteraction || st == MotorStatus.Full)
                        {
                            f.Clear = true; f.ResetFed();
                            // E1: what lies on the bench does not make the product (others' goods lie there too): take its own back, then
                            // work at another station for a while
                            if (st != MotorStatus.NotEnough) m.BenchAvoided[f.Building] = tick;
                        }
                        else if (st == MotorStatus.Busy) { int k = m.FindMem(TargetKind.Building, f.Building); if (k >= 0) { var x = m.Memory[k]; x.AvoidUntil = tick + 120; m.Memory[k] = x; } f.Building = 0; f.ResetFed(); }
                        break;
                    case EffectKind.Contribute:
                        if (st == MotorStatus.Full || st == MotorStatus.NoInteraction)
                        {
                            var lv = LevelRowOf(f);
                            if (lv != null) for (int i = 0; i < lv.Materials.Count && i < 30; i++) if (lv.Materials[i].Ware == m.LastSource) f.Unneeded |= 1 << i;
                        }
                        break;
                    case EffectKind.Labour:
                        if (st == MotorStatus.Full) f.LabourDone = true;
                        break;
                    case EffectKind.PlaceSite:
                        if (f.Kind == HFrameKind.Upgrade)
                        {
                            if (st == MotorStatus.Accepted || st == MotorStatus.Occupied) f.Placed = true;
                            else if (st == MotorStatus.BadSite) { if (LevelOf(f.Building) < f.Level) m.LevelBelief[f.Building] = f.Level; f.Level = 0; } // already at that level: re-planned next time
                        }
                        break;
                    case EffectKind.Plant: // D28 slice 1: a Grow frame is done once its crop is planted
                        if (f.Kind == HFrameKind.Grow) { if (st == MotorStatus.Accepted) f.Worked = true; else if (st != MotorStatus.Busy) f.Clear = true; }
                        break;
                    case EffectKind.Install:
                        if (st == MotorStatus.Full || st == MotorStatus.NoInteraction || st == MotorStatus.Blocked) m.NoFixtureRoom[m.LastTargetId] = tick + 4000;
                        break;
                }
            }
            else if (m.LastControl == Prim.Take)
            {
                if (f.Kind == HFrameKind.Make && f.Haul != Ware.None && m.LastSource == f.Haul)
                {
                    // D19 WP3 (c): a joint or cleared output: what it laid out stays counted; a refused take is not retried
                    if (st != MotorStatus.Accepted && st != MotorStatus.NotEnough) f.Haul = Ware.None;
                }
                else if (f.Kind == HFrameKind.Make && f.Cleared != Ware.None)
                {
                    // E1b: a leftover taken off the bench: what it laid out itself stays counted
                    if (st != MotorStatus.Accepted && st != MotorStatus.NotEnough) { f.Cleared = Ware.None; f.Steps += 20; }
                }
                else if (f.Kind == HFrameKind.Make)
                {
                    bool fullBench = f.Clear && !f.Worked && m.BenchAvoided.TryGetValue(f.Building, out long fb) && tick - fb < 600;
                    if (st == MotorStatus.Accepted || st == MotorStatus.NotEnough) { f.Clear = false; f.Worked = false; f.ResetFed(); }
                    if (fullBench && (st == MotorStatus.Accepted || st == MotorStatus.NotEnough))
                    {
                        int k = m.FindMem(TargetKind.Building, f.Building);
                        if (k >= 0) { var x = m.Memory[k]; x.AvoidUntil = tick + 600 + m.P.Patience; m.Memory[k] = x; }
                        f.Building = 0; f.Steps += 10; BenchesLeftFull++;
                    }
                    else if (st == MotorStatus.NoRoom) { f.Steps += 20; f.HandsFull = true; }
                }
                else if (f.Kind == HFrameKind.Obtain && (st != MotorStatus.Accepted || Carried(f.Ware) <= m.LastSourceCount))
                    m.TakeMiss[HeuristicMind.StoreKey(m.LastTargetId, f.Ware)] = tick + 1500;
            }
            m.Stack[fi] = f;
        }

        private BuildingLevelDef LevelRowOf(in HFrame f)
        {
            var d = Means.Design(f.Design);
            int lv = f.Kind == HFrameKind.Build ? 1 : f.Kind == HFrameKind.Upgrade ? f.Level : 0;
            return d != null && lv >= 1 && lv <= d.Levels.Count ? d.Levels[lv - 1] : null;
        }
    }
}
