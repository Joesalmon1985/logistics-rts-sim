using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Population.Households;
using God.Sim.Unified;
using God.Train.Heuristic;

namespace God.Train.Competence
{
    /// <summary>
    /// D30 WP3: the community and settlement tiers' measures, from events and state reads only. It never writes state; the test
    /// <c>CommunityTests.Observer_DoesNotChangeTheStateHash</c> proves the hash is unchanged.
    /// <list type="bullet">
    /// <item>Need satisfaction: 1000 minus the pressure of every active need channel except pain, sampled every 60 ticks for each living
    /// person; also the share of samples in which some channel is at 800 or more.</item>
    /// <item>Productive labour: the ticks of a person's completed interactions by activity class (forage, collect, farm, craft, water,
    /// build, store). Eating, drinking, sleeping, washing, play, training and equipping are not labour.</item>
    /// <item>Transport: unit-steps (each step a person takes while carrying goods, times the units carried) and the units deposited.</item>
    /// <item>Sharing: <see cref="SocialLedger"/>.</item>
    /// <item>Construction, farming, manufacturing, waste, births and deaths: from the events.</item>
    /// <item>Child care: the samples in which a child is carried, the children fed. At adulthood each initial child's known recipes and
    /// designs are counted against its parents' counts.</item>
    /// <item>Flows between settlements: units a person took from a store at one settlement's buildings and deposited at another's (the
    /// nearest hall decides a node's settlement).</item>
    /// </list>
    /// </summary>
    public sealed class CommunityObserver
    {
        public static readonly string[] Classes = { "forage", "collect", "farm", "craft", "water", "build", "store" };

        private readonly GodState _s;
        private readonly List<(int hall, int faction, int index)> _settle;
        private readonly List<(int mother, int father, List<int> children)> _families;
        private readonly HashSet<int> _founders;
        /// <summary>D30 WP5: the maker of a crafted food lot (followed through moves, splits and merges), for "eaten made food made by
        /// another household".</summary>
        private readonly Dictionary<int, int> _maker = new Dictionary<int, int>();
        /// <summary>D30 WP5: forced takes of a person's goods (taker, victim, tick), for "followed by the victim's response".</summary>
        private readonly List<(int taker, int victim, long tick)> _grabs = new List<(int, int, long)>();
        private readonly HashSet<int> _grabAnswered = new HashSet<int>();
        /// <summary>D30 WP5: recipe kinds completed, by group (founders / born) and day; per recipe: (day, labour ticks, output units, tool used).</summary>
        public readonly SortedDictionary<string, SortedDictionary<int, SortedSet<int>>> RecipeKindsByDay = new SortedDictionary<string, SortedDictionary<int, SortedSet<int>>>(StringComparer.Ordinal);
        public readonly SortedDictionary<int, List<(int day, int labour, int units, bool tool)>> RecipeRuns = new SortedDictionary<int, List<(int, int, int, bool)>>();
        private readonly Dictionary<int, Ware> _toolAt = new Dictionary<int, Ware>();
        /// <summary>D30 WP5: the settlements' halls as the state shows them (completed halls, by id): for runs without a scenario report.</summary>
        public static List<(int hall, int faction, int index)> HallsOf(GodState s)
        {
            var l = new List<(int, int, int)>(); var k = new Dictionary<int, int>();
            foreach (var b in s.Unification.Buildings.Where(b => b.Cat == God.Train.Scenario.ScenarioBuilder.Hall).OrderBy(b => b.Id))
            {
                k[b.Faction] = k.TryGetValue(b.Faction, out int v) ? v + 1 : 0;
                l.Add((b.Node, b.Faction, k[b.Faction]));
            }
            return l;
        }
        /// <summary>The group of a person for the founder split ("founders" or "born"), or null without the split.</summary>
        public string Group(int id) => _founders == null ? null : _founders.Contains(id) ? "founders" : "born";
        public bool Split => _founders != null;
        public readonly SocialLedger Social;
        public readonly Phase3Observer P3;
        private readonly Dictionary<int, int> _startTicks = new Dictionary<int, int>(), _lastNode = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _lotFrom = new Dictionary<int, int>();
        private readonly List<int> _halls;
        private readonly HashSet<Ware> _tools = new HashSet<Ware>(), _foods;
        /// <summary>D30 WP6 (maintenance, mechanics audit): tools worn out (Consumed Wear) not yet replaced, by ware.</summary>
        private readonly Dictionary<Ware, long> _wornOpen = new Dictionary<Ware, long>();
        public readonly SortedDictionary<int, long[]> Labour = new SortedDictionary<int, long[]>();
        public readonly SortedDictionary<string, long> C = new SortedDictionary<string, long>(StringComparer.Ordinal);
        public readonly SortedDictionary<string, long> Flows = new SortedDictionary<string, long>(StringComparer.Ordinal);
        public readonly List<string> Grown = new List<string>();
        public long NeedSamples, NeedSum, NeedChannelSamples, UnmetSamples;
        public readonly long[] ChannelSum = new long[NeedChannels.Count], ChannelN = new long[NeedChannels.Count];
        public long FoodStockStart, GroundUnitsStart;
        /// <summary>D30 WP6: where the food-work ticks go (C3/S3 explained), and the rows the run used (the row audit's integration evidence).</summary>
        public readonly FoodWorkBreakdown Food;
        public readonly Evidence Ev = new Evidence();
        public (double crops, double stock) InvestedStart;

        public CommunityObserver(GodState s, CommunityWorld w)
            : this(s, w.Report.Settlements.Where(x => x.HallId != 0).Select(x => (x.Hall, x.Faction, x.Index)).ToList(), w.Families, null) { }

        /// <summary>D30 WP5: the observer of any run (<c>god-train heuristic</c>, <c>research</c>, the WP5 scenarios): the settlements
        /// (hall node, faction, index; flows between them), the families whose children's knowledge is counted at adulthood, and the
        /// founders (non-null: every production count is also split founders / later-born).</summary>
        public CommunityObserver(GodState s, List<(int hall, int faction, int index)> settlements, List<(int mother, int father, List<int> children)> families, ICollection<int> founders)
        {
            _s = s;
            _settle = settlements ?? new List<(int, int, int)>();
            _families = families ?? new List<(int, int, List<int>)>();
            _founders = founders == null ? null : new HashSet<int>(founders);
            Social = new SocialLedger(s);
            P3 = new Phase3Observer(s);
            _halls = _settle.Select(x => x.hall).ToList();
            _tools.UnionWith(ToolWares());
            _foods = new HashSet<Ware>(new CatalogueMeans().Foods);
            FoodStockStart = FoodStock();
            GroundUnitsStart = GroundUnits();
            Food = new FoodWorkBreakdown(s);
            InvestedStart = Food.Invested();
        }

        /// <summary>The tool wares: the ware of the object a building's interaction row takes as its Tool source, or a ware with a tool
        /// multiplier (P2-4: FellingAxe, HuntingSpear, Pick, ...). D30 WP5 fix: before, the row's object id was cast to a ware, so the set
        /// held no real ware and "invest tools made" was always 0.</summary>
        public static HashSet<Ware> ToolWares(bool rowsOnly = false)
        {
            var t = new HashSet<Ware>();
            // a Tool row's SourceArg is the tool's object catalogue id, not a ware (the old cast "(Ware)SourceArg" named no real ware, so
            // "invest tools made" counted nothing); rowsOnly: the old, buggy set, kept for the before/after note
            foreach (var d in Catalogue.Buildings) foreach (var r in d.Interactions) if (r.Source == SourceReq.Tool && r.SourceArg > 0)
                {
                    if (rowsOnly) { t.Add((Ware)r.SourceArg); continue; }
                    foreach (var o in Catalogue.Objects) if (o.CatId == r.SourceArg) t.Add(o.Ware);
                }
            if (!rowsOnly) foreach (Ware w in Enum.GetValues(typeof(Ware))) if (Catalogue.OfWare(w)?.ToolMultiplier.Count > 0) t.Add(w);
            return t;
        }

        private void Inc(string k, long by = 1) => C[k] = (C.TryGetValue(k, out long v) ? v : 0) + by;

        /// <summary>The settlement index (into the report's settlements with a hall) nearest a node.</summary>
        public int SettlementOf(int node)
        {
            if (node < 0) return -1;
            var g = _s.Territory.Grid; int best = -1, bd = int.MaxValue;
            for (int i = 0; i < _halls.Count; i++) { int d = g.Distance(node, _halls[i]); if (d < bd) { bd = d; best = i; } }
            return best;
        }

        /// <summary>The nutrition (catalogue units) of the food in every store, on the ground and carried.</summary>
        public long FoodStock()
        {
            long n = 0;
            long N(ItemLot l) => l.Count > 0 && _foods.Contains(l.Ware) ? (long)(Catalogue.OfWare(l.Ware)?.Nutrition ?? 0) * l.Count : 0;
            foreach (var b in _s.Population.Bins) foreach (var l in b.Lots) n += N(l);
            foreach (var g in _s.Population.Lots) n += N(g.Lot);
            foreach (var p in _s.Population.Npcs) if (p.Alive && p.Carry != null) foreach (var l in p.Carry) n += N(l);
            return n;
        }

        /// <summary>Units of goods lying on the ground anywhere.</summary>
        public long GroundUnits() { long n = 0; foreach (var g in _s.Population.Lots) n += g.Lot.Count; return n; }

        static int Class(EffectKind e, God.Sim.Unified.TargetKind t)
        {
            switch (e)
            {
                case EffectKind.Forage: return 0;
                case EffectKind.CollectRaw: case EffectKind.Herd: return 1;
                case EffectKind.Plant: case EffectKind.Tend: case EffectKind.Harvest: return 2;
                case EffectKind.RecipeWork: case EffectKind.WorkInput: case EffectKind.Fuel: return 3;
                case EffectKind.Fill: return 4;
                case EffectKind.PlaceSite: case EffectKind.Contribute: case EffectKind.Labour: return 5;
                case EffectKind.Deposit: return 6;
                default: return -1;
            }
        }

        /// <summary>After each <c>Step(1)</c>, before the events of the tick.</summary>
        public void Tick(HeuristicPolicy heur)
        {
            P3.Tick(heur);
            Food.Tick(heur);
            bool sample = _s.Tick % 60 == 0;
            foreach (var n in _s.Population.Npcs)
            {
                if (!Bodies.IsLivingPerson(n)) continue;
                int carried = 0;
                if (n.Carry != null) foreach (var l in n.Carry) if (l.Count > 0) carried += l.Count;
                if (_lastNode.TryGetValue(n.Id, out int last) && last != n.Node && carried > 0) { Inc("transport unit-steps", carried); Inc("transport loaded steps"); }
                _lastNode[n.Id] = n.Node;
                if (!sample) continue;
                int worst = 0; long sum = 0; int k = 0;
                for (int c = 0; c < NeedChannels.Count; c++)
                {
                    var ch = (NeedChannel)c;
                    if (ch == NeedChannel.Pain || !God.Sim.Unified.Unified.NeedActive(_s, ch)) continue;
                    int p = Pressure(n, ch);
                    sum += 1000 - p; k++; ChannelSum[c] += 1000 - p; ChannelN[c]++;
                    if (p > worst) worst = p;
                }
                if (k > 0) { NeedSum += sum; NeedChannelSamples += k; NeedSamples++; if (worst >= 800) UnmetSamples++; }
                if (n.Stage == LifeStage.Child) { Inc("child samples"); var u = _s.Unification.PersonOf(n.Id); if (u != null && u.CarriedBy != 0) Inc("child carried samples"); }
            }
        }

        private int Pressure(Npc n, NeedChannel ch)
        {
            switch (ch)
            {
                case NeedChannel.Hunger: return n.Drives[God.Sim.Learning.Drive.Hunger] / 1000;
                case NeedChannel.Energy: return n.Drives[God.Sim.Learning.Drive.Fatigue] / 1000;
                case NeedChannel.Warmth: return n.Drives[God.Sim.Learning.Drive.Cold] / 1000;
                case NeedChannel.Safety: return n.Drives[God.Sim.Learning.Drive.Fear] / 1000;
                default: return Needs.Pressure(_s, n.Id, ch);
            }
        }

        public void OnEvent(SimEvent e)
        {
            P3.OnEvent(e);
            Food.OnEvent(e);
            Ev.OnEvent(_s, e);
            Social.OnEvent(e);
            Wp5(e);
            switch (e)
            {
                case InteractionStarted st: _startTicks[st.Actor] = st.Ticks; break;
                case InteractionCompleted ic when ic.Status == MotorStatus.Accepted:
                    {
                        if (ic.Effect == EffectKind.RecipeWork) _toolAt[ic.Actor] = ic.Tool;
                        int cls = Class(ic.Effect, ic.TargetKind);
                        if (cls < 0 || !_startTicks.TryGetValue(ic.Actor, out int t)) break;
                        if (!Labour.TryGetValue(ic.Actor, out var a)) Labour[ic.Actor] = a = new long[Classes.Length];
                        a[cls] += t;
                        if (ic.Tool != Ware.None) Inc("tool uses");
                        break;
                    }
                case NpcDied d: if (d.Cause != DeathCause.None) Inc("deaths " + d.Cause); break;
                case NpcBorn b: Inc("births"); break;
                case NpcMatured m when m.From == LifeStage.Child && m.To == LifeStage.Adult: Matured(m.Npc); break;
                case CropPlanted _: Inc("farm planted"); break;
                case CropHarvested ch: Inc("farm harvests"); Inc("farm harvest units", ch.Outputs); break;
                case CropRotted cr: Inc("waste crop rotted units", cr.Units); break;
                case RecipeCompleted rc:
                    Inc("craft recipes"); Inc("craft output units", rc.Outputs);
                    // maintenance: a recipe that makes a ware of which a unit wore out and was not yet replaced is a replacement; its labour
                    // is the recipe interaction's ticks
                    foreach (var r in Catalogue.Recipes)
                        if (r.Id == rc.Recipe)
                        {
                            foreach (var q in r.Outputs)
                                if (_wornOpen.TryGetValue(q.Ware, out long open) && open > 0)
                                {
                                    long n = Math.Min(open, (long)Math.Max(1, (int)q.Count));
                                    _wornOpen[q.Ware] = open - n;
                                    Inc("maint replaced", n);
                                    if (_startTicks.TryGetValue(rc.Actor, out int lt)) Inc("maint replacement labour ticks", lt);
                                }
                            break;
                        }
                    break;
                case Consumed cw when cw.Reason == ConsumeReason.Wear && cw.Count > 0:
                    Inc("maint worn out", cw.Count);
                    _wornOpen[cw.Ware] = (_wornOpen.TryGetValue(cw.Ware, out long wo) ? wo : 0) + cw.Count;
                    break;
                case Produced p when p.Reason == ProduceReason.Crafted && p.Count > 0:
                    Inc("made " + p.Ware, p.Count);
                    if (_tools.Contains(p.Ware)) Inc("invest tools made", p.Count);
                    break;
                case Consumed c when c.Reason == ConsumeReason.Spoiled && c.Count > 0: Inc("waste spoiled units", c.Count); break;
                case Deposited dp: Inc("transport deposited units", dp.Units); Flow(dp.Lot, dp.Building, dp.Units); break;
                case ItemMoved m when m.ToKind == HolderKind.Carry && m.FromKind == HolderKind.Bin && m.Count > 0:
                    {
                        var bin = Goods.BinById(_s.Population, m.FromId);
                        if (bin != null) _lotFrom[m.IntoLot] = SettlementOf(bin.Node);
                        break;
                    }
                case SitePlaced sp: Inc(sp.Level <= 1 ? "build sites placed" : "build upgrades placed"); break;
                case MaterialContributed mc: Inc("invest material units", mc.Units); break;
                case LabourContributed lc: Inc("invest labour ticks", lc.Ticks); break;
                case SiteCompleted sc: Inc("build sites completed"); break;
            }
        }

        /// <summary>D30 WP5 measures (read-only, from events): tool uses by ware, raw collected by ware, new sites / upgrades / roads
        /// completed, goods by acquisition route, forced takes answered by the victim's strike, eaten nutrition (all, crop food, made food
        /// by the maker's household), and per group (founders / born, with the split) recipes, recipe kinds by day and made units.</summary>
        private void Wp5(SimEvent e)
        {
            int day = (int)(_s.Tick / Math.Max(1, _s.Setup.TicksPerDay));
            switch (e)
            {
                case InteractionCompleted ic when ic.Status == MotorStatus.Accepted && ic.Tool != Ware.None: Inc("tool uses " + ic.Tool); break;
                case RawCollected rc when rc.Units > 0: Inc("collected " + rc.Ware, rc.Units); break;
                case SiteCompleted sc:
                    {
                        var def = Catalogue.Building(sc.Design);
                        Inc(sc.Level > 1 ? "build upgrades completed" : def != null && def.Placement == PlacementRule.Road ? "build roads completed" : "build new sites completed");
                        if (def != null && sc.Level <= 1 && (def.Capabilities & (Capabilities.Shelter | Capabilities.Sleep)) != 0) { Inc("build shelters completed"); FirstAt("shelter completed"); }
                        if (def != null && sc.Level <= 1 && ((def.Capabilities & Capabilities.Workstation) != 0 || def.Recipes.Count > 0)) { Inc("build stations completed"); FirstAt("station completed"); }
                        break;
                    }
                case RoadBuilt _ when _s.Tick > 0: Inc("build roads built (territory)"); break;
                case RecipeCompleted rc:
                    {
                        _startTicks.TryGetValue(rc.Actor, out int lt);
                        bool tool = _toolAt.TryGetValue(rc.Actor, out var tw) && tw != Ware.None;
                        if (!RecipeRuns.TryGetValue(rc.Recipe, out var runs)) RecipeRuns[rc.Recipe] = runs = new List<(int, int, int, bool)>();
                        runs.Add((day, lt, rc.Outputs, tool));
                        FirstAt("recipe completed");
                        string g = Group(rc.Actor);
                        if (g != null)
                        {
                            Inc(g + " recipes completed");
                            if (!RecipeKindsByDay.TryGetValue(g, out var byDay)) RecipeKindsByDay[g] = byDay = new SortedDictionary<int, SortedSet<int>>();
                            if (!byDay.TryGetValue(day, out var set)) byDay[day] = set = new SortedSet<int>();
                            set.Add(rc.Recipe);
                        }
                        break;
                    }
                case Produced p when p.Reason == ProduceReason.Crafted && p.Count > 0:
                    {
                        string g = Group(p.Npc); if (g != null) Inc(g + " made units", p.Count);
                        if (p.Npc != 0 && p.IntoLot != 0 && _foods.Contains(p.Ware)) _maker[p.IntoLot] = p.Npc;
                        Inc("acq made units", p.Count);
                        break;
                    }
                case Produced p when p.Count > 0 && (p.Reason == ProduceReason.Collected || p.Reason == ProduceReason.Foraged || p.Reason == ProduceReason.HandGathered):
                    Inc(p.Reason == ProduceReason.Collected ? "acq collected units" : "acq foraged units", p.Count); break;
                case ItemMoved m when m.Count > 0:
                    {
                        int src = _maker.TryGetValue(m.Lot, out int a) ? a : m.ParentLot != 0 && _maker.TryGetValue(m.ParentLot, out int b) ? b : 0;
                        if (src != 0 && m.IntoLot != 0) _maker[m.IntoLot] = src;
                        if (m.EndedLot != 0 && m.EndedLot != m.IntoLot) _maker.Remove(m.EndedLot);
                        if (m.FromKind == HolderKind.Carry && m.ToKind == HolderKind.Carry)
                        {
                            if (m.Reason == MoveReason.HandOver) Inc("acq handed over units", m.Count);
                            else if (m.Reason == MoveReason.Grab) { Inc("acq taken by force units", m.Count); Inc("acq forced takes"); _grabs.Add((m.ToId, m.FromId, _s.Tick)); }
                        }
                        else if (m.ToKind == HolderKind.Carry && m.FromKind == HolderKind.Bin && m.Reason == MoveReason.Withdraw) Inc("acq withdrawn from store units", m.Count);
                        break;
                    }
                case Struck sk:
                    for (int i = _grabs.Count - 1; i >= 0; i--)
                    {
                        var gr = _grabs[i];
                        if (_s.Tick - gr.tick > _s.Setup.TicksPerDay) break;
                        if (gr.victim == sk.Actor && gr.taker == sk.Target && _grabAnswered.Add(i)) { Inc("acq forced takes answered by the victim's strike"); break; }
                    }
                    break;
                case Consumed sp when sp.Reason == ConsumeReason.Spoiled && sp.Count > 0 && _foods.Contains(sp.Ware): Inc("waste spoiled food units", sp.Count); break;
                case Consumed c when c.Reason == ConsumeReason.Eaten && c.Count > 0 && _foods.Contains(c.Ware):
                    {
                        long nut = P3.Nutrition(c.Ware, c.Count);
                        Inc("eat nutrition all", nut);
                        if (Food.IsCropFood(c.Ware)) Inc("eat nutrition crop food", nut);
                        if (c.Lot != 0 && _maker.TryGetValue(c.Lot, out int mk))
                        {
                            Inc("eat made units maker known", c.Count);
                            FirstAt("recipe-made food eaten");
                            int he = _s.Population.Find(c.Npc)?.Household ?? 0, hm = _s.Population.Find(mk)?.Household ?? 0;
                            if (mk != c.Npc && (he == 0 || hm == 0 || he != hm)) Inc("eat made units made by another household", c.Count);
                        }
                        break;
                    }
            }
        }

        /// <summary>D30 WP5: the tick each "first" happened (shelter, station, recipe, recipe-made food eaten).</summary>
        public readonly SortedDictionary<string, long> First = new SortedDictionary<string, long>(StringComparer.Ordinal);
        private void FirstAt(string k) { if (!First.ContainsKey(k)) First[k] = _s.Tick; }

        private void Flow(int lot, int building, int units)
        {
            if (!_lotFrom.TryGetValue(lot, out int from) || from < 0) return;
            var b = Buildings.ById(_s.Unification, building);
            int to = b == null ? -1 : SettlementOf(b.Node);
            if (to < 0 || to == from) return;
            var f = _settle;
            string k = f[from].faction + "/" + f[from].index + " -> " + f[to].faction + "/" + f[to].index;
            Flows[k] = (Flows.TryGetValue(k, out long v) ? v : 0) + units;
            Inc(f[from].faction == f[to].faction ? "flow units between settlements" : "flow units between factions", units);
            if (f[from].faction != f[to].faction) Inc("flow units faction " + f[from].faction + " -> " + f[to].faction, units);
        }

        private void Matured(int id)
        {
            var fam = _families.FirstOrDefault(f => f.children.Contains(id));
            if (fam.children == null) return;
            string K(int who)
            {
                var b = _s.Unification.PersonOf(who)?.Brain;
                if (b == null) return "-";
                int r = 0, d = 0;
                for (int i = 0; i < Catalogue.Recipes.Count; i++) if (Knowledge.Knows(b, KnowledgeKind.Recipe, i)) r++;
                foreach (var x in Catalogue.Buildings) if (Knowledge.KnowsDesign(b, x.CatId)) d++;
                return r + " recipes, " + d + " designs";
            }
            Grown.Add("child " + id + " adult on day " + (_s.Tick / _s.Setup.TicksPerDay) + ": " + K(id) + " (mother " + K(fam.mother) + ", father " + K(fam.father) + ")");
        }

        /// <summary>Per person: the share of each class in its productive labour, its concentration (Herfindahl, 0-1) and main class.</summary>
        public List<(int person, long ticks, string main, double mainShare, double hhi)> Specialisation()
        {
            var l = new List<(int, long, string, double, double)>();
            foreach (var kv in Labour)
            {
                long tot = kv.Value.Sum();
                if (tot <= 0) continue;
                double h = kv.Value.Sum(x => (double)x / tot * x / tot);
                int m = Array.IndexOf(kv.Value, kv.Value.Max());
                l.Add((kv.Key, tot, Classes[m], (double)kv.Value[m] / tot, h));
            }
            return l;
        }
    }
}
