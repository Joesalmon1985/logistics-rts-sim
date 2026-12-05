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
        private readonly CommunityWorld _w;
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
        {
            _s = s; _w = w;
            Social = new SocialLedger(s);
            P3 = new Phase3Observer(s);
            _halls = w.Report.Settlements.Where(x => x.HallId != 0).Select(x => x.Hall).ToList();
            foreach (var d in Catalogue.Buildings) foreach (var r in d.Interactions) if (r.Source == SourceReq.Tool && r.SourceArg > 0) _tools.Add((Ware)r.SourceArg);
            _foods = new HashSet<Ware>(new CatalogueMeans().Foods);
            FoodStockStart = FoodStock();
            GroundUnitsStart = GroundUnits();
            Food = new FoodWorkBreakdown(s);
            InvestedStart = Food.Invested();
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
            switch (e)
            {
                case InteractionStarted st: _startTicks[st.Actor] = st.Ticks; break;
                case InteractionCompleted ic when ic.Status == MotorStatus.Accepted:
                    {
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

        private void Flow(int lot, int building, int units)
        {
            if (!_lotFrom.TryGetValue(lot, out int from) || from < 0) return;
            var b = Buildings.ById(_s.Unification, building);
            int to = b == null ? -1 : SettlementOf(b.Node);
            if (to < 0 || to == from) return;
            var f = _w.Report.Settlements.Where(x => x.HallId != 0).ToList();
            string k = f[from].Faction + "/" + f[from].Index + " -> " + f[to].Faction + "/" + f[to].Index;
            Flows[k] = (Flows.TryGetValue(k, out long v) ? v : 0) + units;
            Inc(f[from].Faction == f[to].Faction ? "flow units between settlements" : "flow units between factions", units);
        }

        private void Matured(int id)
        {
            var fam = _w.Families.FirstOrDefault(f => f.children.Contains(id));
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
