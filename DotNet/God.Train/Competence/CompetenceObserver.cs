using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;

namespace God.Train.Competence
{
    /// <summary>
    /// D30 WP3: the links of one chain, counted from the person's own events (read-only: it never writes state; proved by
    /// <c>CompetenceTests.Observer_DoesNotChangeTheStateHash</c>). A link is reached when its event occurs at least once; the final use
    /// by <see cref="UseKind"/>. Labour: the ticks of the person's interactions started on the chain's stations, water points, raw
    /// nodes and sites.
    /// </summary>
    public sealed class CompetenceObserver
    {
        public sealed class LinkCount
        {
            public string Name; public long Count, Units, FirstTick = -1;
            /// <summary>D30 WP6 (lead ruling 3): the times the link was reached by its named rows only (Count: any declared alternative).</summary>
            public long Strict;
        }

        private readonly GodState _s;
        private readonly ChainDef _c;
        private readonly int _person;
        private readonly HashSet<int> _stations;
        private readonly HashSet<Ware> _products, _named;
        private readonly HashSet<int> _sites = new HashSet<int>(), _upgrades = new HashSet<int>();
        private readonly HashSet<Ware> _stored = new HashSet<Ware>();
        public readonly List<LinkCount> Links;
        /// <summary>D30 WP6 (lead ruling 3): the use of the named product only (<see cref="UseCount"/>: any declared alternative product).</summary>
        public long StrictUses, StrictUseFirstTick = -1;
        /// <summary>D30 WP6: units made of each product (named and alternative).</summary>
        public readonly SortedDictionary<string, long> MadeByWare = new SortedDictionary<string, long>(StringComparer.Ordinal);
        public long UseCount, UseFirstTick = -1, MadeUnits, NutritionMade, LabourTicks, LabourAtUse = -1, NutritionEaten;
        // tool effect: collect ticks with and without the product as tool, for collections of the target ware
        public long ToolUses, ToolTicks, BareUses, BareTicks;
        private int _lastStartTicks;
        public readonly SortedDictionary<string, long> Goals = new SortedDictionary<string, long>(StringComparer.Ordinal);
        public long DiedTick = -1;
        /// <summary>D30 WP6: the person's own use of catalogue rows (the row audit's evidence).</summary>
        public readonly Evidence Ev = new Evidence();

        public CompetenceObserver(GodState s, ChainDef c, int person, IEnumerable<int> stationIds)
        {
            _s = s; _c = c; _person = person;
            _stations = new HashSet<int>(stationIds);
            _named = new HashSet<Ware>(c.Products);
            _products = new HashSet<Ware>(c.Products.Concat(c.AltProducts));
            Links = c.Links.Select(k => new LinkCount { Name = k.Name }).ToList();
            Ev.Who = id => id == person;
        }

        private void Hit(LinkKind kind, long tick, Func<ChainLink, bool> match, long units = 0, Func<ChainLink, bool> strict = null)
        {
            for (int i = 0; i < _c.Links.Count; i++)
            {
                var k = _c.Links[i];
                if (k.Kind != kind || !match(k)) continue;
                var l = Links[i]; l.Count++; l.Units += units; if (l.FirstTick < 0) l.FirstTick = tick;
                if (strict == null || strict(k)) l.Strict++;
            }
        }

        private void Use(long tick, long units = 1, Ware w = Ware.None)
        {
            UseCount += units;
            if (UseFirstTick < 0) { UseFirstTick = tick; LabourAtUse = LabourTicks; }
            if (w == Ware.None || _named.Contains(w)) { StrictUses += units; if (StrictUseFirstTick < 0) StrictUseFirstTick = tick; }
        }

        /// <summary>PASS, family count: every link by any declared alternative, the use of any declared product.</summary>
        public bool Passed => _c.Use == UseKind.Made ? Links.All(l => l.Count > 0) : UseFirstTick >= 0 && (_c.Use != UseKind.Stored || _stored.Count == _named.Count);
        /// <summary>D30 WP6 (lead ruling 3): PASS, strict count: the named rows and the named product only (never pooled with <see cref="Passed"/>).</summary>
        public bool PassedStrict => _c.Use == UseKind.Made ? Links.All(l => l.Strict > 0) : StrictUseFirstTick >= 0 && (_c.Use != UseKind.Stored || _stored.Count == _named.Count);

        /// <summary>The person's goal this tick (diagnostics: what the person did instead).</summary>
        public void Sample(HeuristicPolicy heur, Npc n)
        {
            if (heur == null || n == null || !n.Alive) return;
            if (n.Action.Asleep) { Inc("asleep"); return; }
            var m = heur.MindOf(n.Id); if (m == null) return;
            string arg = m.Goal == HGoal.Make || m.Goal == HGoal.Collect || m.Goal == HGoal.TakeStore || m.Goal == HGoal.TakeCarry ? " " + (Ware)m.GoalArg
                : m.Goal == HGoal.Relieve ? " " + (NeedChannel)m.GoalArg
                : m.Goal == HGoal.Build || m.Goal == HGoal.House || m.Goal == HGoal.Found ? " " + CatId.Code((ushort)m.GoalArg) : "";
            Inc(m.Goal + arg);
        }
        private void Inc(string k) => Goals[k] = (Goals.TryGetValue(k, out long v) ? v : 0) + 1;

        public void OnEvent(SimEvent e, long tick)
        {
            Ev.OnEvent(_s, e);
            switch (e)
            {
                case NpcDied d when d.Npc == _person: DiedTick = tick; break;
                case InteractionStarted st when st.Actor == _person:
                    _lastStartTicks = st.Ticks;
                    if (st.TargetKind == God.Sim.Unified.TargetKind.Building && _stations.Contains(st.Target) || st.TargetKind == God.Sim.Unified.TargetKind.WaterPoint
                        || st.TargetKind == God.Sim.Unified.TargetKind.RawNode || st.TargetKind == God.Sim.Unified.TargetKind.Site || st.TargetKind == God.Sim.Unified.TargetKind.Placement)
                        LabourTicks += st.Ticks;
                    break;
                case InteractionCompleted ic when ic.Actor == _person && ic.Status == MotorStatus.Accepted:
                    if (ic.Effect == EffectKind.Tend) Hit(LinkKind.Tend, tick, k => true);
                    if (_c.Use == UseKind.ToolUsed && _products.Contains(ic.Tool)) Use(tick, 1, ic.Tool);
                    if (_c.ToolTargetWare != Ware.None && ic.Effect == EffectKind.CollectRaw && ic.TargetKind == God.Sim.Unified.TargetKind.RawNode && RawWare(ic.Target) == _c.ToolTargetWare)
                    {
                        if (_products.Contains(ic.Tool)) { ToolUses++; ToolTicks += _lastStartTicks; } else if (ic.Tool == Ware.None) { BareUses++; BareTicks += _lastStartTicks; }
                    }
                    break;
                case RecipeCompleted rc when rc.Actor == _person:
                    Hit(LinkKind.Recipe, tick, k => k.Recipes.Contains(rc.Recipe) || k.Alternatives.Contains(rc.Recipe), rc.Outputs, k => k.Recipes.Contains(rc.Recipe));
                    break;
                case CropPlanted cp when cp.Actor == _person: Hit(LinkKind.Plant, tick, k => k.Recipes.Contains(cp.Recipe)); break;
                case CropHarvested ch when ch.Actor == _person: Hit(LinkKind.Harvest, tick, k => k.Recipes.Contains(ch.Recipe), ch.Outputs); break;
                case RawCollected rw when rw.Actor == _person:
                    Hit(LinkKind.Collect, tick, k => k.Ware == rw.Ware, rw.Units);
                    if (_products.Contains(rw.Ware)) MadeUnits += rw.Units;
                    break;
                case Produced p when p.Npc == _person && p.Ware == Ware.Water && p.Reason == ProduceReason.Drawn: Hit(LinkKind.Fill, tick, k => true, p.Count); break;
                case Produced pc when pc.Npc == _person && pc.Reason == ProduceReason.Crafted && _products.Contains(pc.Ware):
                    MadeUnits += pc.Count; MadeByWare[pc.Ware.ToString()] = (MadeByWare.TryGetValue(pc.Ware.ToString(), out long mb) ? mb : 0) + pc.Count; NutritionMade += (long)(Catalogue.OfWare(pc.Ware)?.Nutrition ?? 0) * pc.Count; break;
                case Consumed c when c.Npc == _person && c.Count > 0:
                    if (_c.Use == UseKind.Eaten && _products.Contains(c.Ware) && c.Reason == ConsumeReason.Eaten) { Use(tick, c.Count, c.Ware); NutritionEaten += (long)(Catalogue.OfWare(c.Ware)?.Nutrition ?? 0) * c.Count; }
                    if (_c.Use == UseKind.WaterUsed && c.Ware == Ware.Water && (c.Reason == ConsumeReason.Drunk || c.Reason == ConsumeReason.ProcessInput)) Use(tick, c.Count);
                    if (_c.Use == UseKind.StoredOrInput && _products.Contains(c.Ware) && c.Reason == ConsumeReason.ProcessInput) Use(tick, c.Count, c.Ware);
                    break;
                case ControlApplied ca when ca.Actor == _person && ca.Control == Prim.Use && ca.Status == MotorStatus.Accepted && _c.Use == UseKind.Used && _products.Contains((Ware)ca.Ware): Use(tick, 1, (Ware)ca.Ware); break;
                case Equipped eq when eq.Actor == _person && _c.Use == UseKind.Equipped && _products.Contains((Ware)eq.Ware): Use(tick, 1, (Ware)eq.Ware); break;
                case Deposited dp when dp.Actor == _person && _products.Contains(dp.Ware) && (_c.Use == UseKind.Stored || _c.Use == UseKind.StoredOrInput):
                    if (_named.Contains(dp.Ware)) _stored.Add(dp.Ware);
                    if (_c.Use == UseKind.StoredOrInput) Use(tick, dp.Units, dp.Ware);
                    else if (_stored.Count == _named.Count) Use(tick, dp.Units);
                    break;
                case SitePlaced sp when sp.Founder == _person:
                    if (sp.Level <= 1) { _sites.Add(sp.Site); Hit(LinkKind.SitePlaced, tick, k => true); }
                    else { _upgrades.Add(sp.Site); Hit(LinkKind.UpgradePlaced, tick, k => true); }
                    break;
                case MaterialContributed mc when mc.Actor == _person: Hit(LinkKind.Contribute, tick, k => true, mc.Units); break;
                case LabourContributed lc when lc.Actor == _person: Hit(LinkKind.Labour, tick, k => true, lc.Ticks); break;
                case SiteCompleted sc:
                    if (_sites.Contains(sc.Site)) Hit(LinkKind.SiteCompleted, tick, k => true);
                    if (_upgrades.Contains(sc.Site)) Hit(LinkKind.UpgradeCompleted, tick, k => true);
                    if (_c.Use == UseKind.Built && Links.Any(l => l.Name == "site completed" && l.Count > 0) && Links.Any(l => l.Name == "upgrade completed" && l.Count > 0) && UseFirstTick < 0) Use(tick);
                    break;
            }
        }

        private Ware RawWare(int id)
        {
            foreach (var r in _s.Unification.RawNodes) if (r.Id == id) return (Ware)r.Ware;
            return Ware.None;
        }

        /// <summary>The first link in chain order that was never reached (null: all reached).</summary>
        public string FirstMissing()
        {
            for (int i = 0; i < Links.Count; i++) if (Links[i].Count == 0) return Links[i].Name;
            return _c.Use == UseKind.Made ? null : UseFirstTick < 0 ? "use (" + _c.Use + ")" : null;
        }
    }
}
