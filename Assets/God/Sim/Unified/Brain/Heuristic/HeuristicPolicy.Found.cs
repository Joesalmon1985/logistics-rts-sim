using God.Sim.Learning;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// S6 (H15, P6): new settlements as an outcome of crowding, never a goal in themselves. A person notes, from its own percept, how
    /// many others stand near it where it drinks, eats and sleeps, and when a roof turned it away as full; that is its crowding belief
    /// (0-1000, slow to rise and fall). A crowded person weighs moving: among the water points it remembers (its own sight, or a place
    /// it was told of) it looks for one beyond the reach of every building it knows, with a source of a ware whose collection shelter
    /// it knows how to build (a roof that needs labour and no carried material) and food near. It walks there and builds that shelter
    /// (the House frame anchored at the new place), and a second one, and then sleeps there. Nobody is sent: its company follows it by
    /// the S3/S5 rule of sleeping beside the one it keeps company with. The gain is the person's own relief (room at the water and the
    /// roof); the costs are the walk, the labour and leaving a known place, weighed by curiosity, risk aversion and sociability.
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>Lead defaults (S6): crowding per other person seen within 2 at water, food or a roof at night (permille, capped 1000);
        /// the smoothing divisor; the push of a full roof; the crowding from which moving is weighed; buildings counted near a site
        /// for it to be settled (the settlement rule's minimum); how far a site may be; how long a chosen site is kept unbuilt.</summary>
        public int CrowdPerPerson = 120, CrowdSmoothing = 24, CrowdFullRoof = 150, CrowdFound = 450, FoundMaxWalk = 45, FoundKeepDays = 4;
        /// <summary>S6 switch (runner variant --found 0 turns founding off).</summary>
        public bool FoundOn = true;
        public long FoundChosen, FoundSteps, FoundBuilt, FoundSettled, FoundAbandoned;

        /// <summary>Each decision: where it drinks or eats, or lies under a roof at night, it counts the others near (within 2).</summary>
        private void PerceiveCrowding(long tick)
        {
            var m = _m;
            bool night = PopulationSystem.TimeOf(SimCalendar.Of(State), tick) != TimeOfDay.Day;
            bool atMeans = m.Goal == HGoal.Relieve && (m.GoalArg == (int)NeedChannel.Thirst || m.GoalArg == (int)NeedChannel.Hunger) && m.Step.Kind == HStep.UseEntity && m.Step.Node >= 0 && _g.Distance(_p.Node, m.Step.Node) <= 1;
            bool roofed = _obs[OOcc] != 0 && night;
            if (roofed) { m.SleptNode = _p.Node; if (HomeNights > 0) CountNight(tick); }
            if (!atMeans && !roofed) return;
            int k = 0;
            for (int e = 0; e < _p.EntityCount; e++)
                if (Percept.TargetKindOf(_p.EntityKind[e]) == TargetKind.Npc && _p.EntityId[e] != _p.Actor && _g.Distance(_p.Node, _p.EntityNode[e]) <= 2) k++;
            int target = k * CrowdPerPerson; if (target > 1000) target = 1000;
            m.Crowd += (target - m.Crowd) / CrowdSmoothing;
        }

        /// <summary>E1b: nights under a roof at one place after which a person lives there (its home, as a founder's new place is); 0 = off.</summary>
        public int HomeNights = 3;

        /// <summary>E1b: once per night under a roof: the run of nights at the same place (within the settlement radius); after
        /// <see cref="HomeNights"/> it lives there (the home a roof nearer counts for, <see cref="HomeBias"/>). Those who followed a founder
        /// thus stay where they now sleep; a founder keeps its chosen place while it builds there.</summary>
        private void CountNight(long tick)
        {
            var m = _m;
            long day = (tick + DayTicks / 2) / DayTicks; // one count per night (the night spans midnight)
            if (day == m.NightDay) return;
            m.NightDay = day;
            if (m.NightPlace >= 0 && _g.Distance(m.NightPlace, _p.Node) <= SettleRadius) m.NightCount++;
            else { m.NightPlace = _p.Node; m.NightCount = 1; }
            if (m.NightCount >= HomeNights && m.Frontier < 0 && (m.Home < 0 || _g.Distance(m.Home, _p.Node) > SettleRadius)) m.Home = m.NightPlace;
        }

        /// <summary>Candidate: move and found (or keep building at) a new place, when crowded.</summary>
        private void AddFound(int opportunity, long tick)
        {
            var m = _m; var P = m.P;
            if (m.Frontier >= 0 && tick - m.FrontierSince > FoundKeepDays * DayTicks && !SettledAt(m.Frontier, 1)) { FoundAbandoned++; m.FrontierAvoid = m.Frontier; m.Frontier = -1; }
            if (m.Frontier >= 0 && HqOn && OwnHallAt(m.Frontier))
            {
                // D20: its HQ stands complete: it lives there now; the area's buildings follow by the ordinary planners
                if (m.Home != m.Frontier) { m.Home = m.Frontier; FoundSettled++; }
                m.Frontier = -1; m.Crowd /= 2;
                return;
            }
            if (m.Frontier >= 0 && !HqOn && (SettledAt(m.Frontier, SettleMinFound) || tick - m.FrontierSince > 2 * FoundKeepDays * DayTicks && SettledAt(m.Frontier, 1)))
            {
                // its new place stands: it lives there now (it sleeps and drinks nearest), and the crowding it fled is behind it
                if (m.Home != m.Frontier) { m.Home = m.Frontier; FoundSettled++; }
                m.Frontier = -1; m.Crowd /= 2;
                return;
            }
            if (m.Frontier < 0)
            {
                if (m.Crowd < CrowdFound || HasWardHere()) return;
                if (HqOn) { if ((tick + _p.Actor) % 30 != 0 || !ChooseHqVertex(tick)) return; FoundHqChosen++; } // D20: a new HQ on a vertex
                else if (!ChooseFrontier(tick)) return;
                FoundChosen++;
            }
            var d = Means.Design((ushort)m.FoundDesign);
            if (d == null || d.Levels.Count == 0) { m.Frontier = -1; return; }
            var lv = d.Levels[0];
            int units = 0; foreach (var q in lv.Materials) units += q.Count;
            int push = m.Crowd * (300 + P.Curiosity / 4 + (1000 - P.RiskAversion) / 4 + (1000 - P.Sociability) / 8) / 1000;
            int cost = HqOn ? lv.Labour / FoundHqLabourDiv + units * FoundHqUnitCost : lv.Labour / 6 + units * 10; // D20: a whole new area, not one shelter
            int v = push + PlacesValue(lv.SleepSpots, _housing > m.Crowd / 2 ? _housing : m.Crowd / 2) - cost - _g.Distance(_p.Node, m.Frontier) * 3;
            if (m.Bond != 0 && tick - m.BondSeen <= 600 && m.BondNode >= 0 && _g.Distance(_p.Node, m.BondNode) <= 3) v += 60 + P.Sociability / 10; // its company is with it
            if (v <= 0) return;
            _cands.Add(new Cand { Goal = HGoal.Found, Arg = m.FoundDesign, Score = v * (500 + P.Patience) / 1000 - opportunity / 2 });
        }

        private const int SettleMinFound = 2;

        /// <summary>A known infant it cares for is not carried along (infants stay where they lie): a carer with a ward near stays.</summary>
        private bool HasWardHere() => _m.Ward != 0 && _m.WardMine && _p.Tick - _m.WardSeen <= 600;

        /// <summary>Buildings (or begun sites, when <paramref name="min"/> is 1) it knows within the settlement radius of a node.</summary>
        private bool SettledAt(int node, int min)
        {
            int k = 0, r = SettleRadius;
            foreach (var x in _m.Memory)
                if ((x.Kind == TargetKind.Building || min <= 1 && x.Kind == TargetKind.Site) && _g.Distance(x.Node, node) <= r) { if (++k >= min) return true; }
            return false;
        }

        /// <summary>The best remembered or told water point beyond every building it knows (no building within the settlement radius
        /// plus 2), within reach, with a source of a ware whose sleeping collection shelter it knows how to build, and food near.</summary>
        private bool ChooseFrontier(long tick)
        {
            var m = _m; int r = SettleRadius;
            int home = m.SleptNode >= 0 ? m.SleptNode : _p.Node;
            int best = -1, bs = int.MinValue, bdes = 0;
            for (int i = 0; i < m.Memory.Count + m.Told.Count; i++)
            {
                int w;
                if (i < m.Memory.Count) { var x = m.Memory[i]; if (x.Kind != TargetKind.WaterPoint || x.AvoidUntil > tick) continue; w = x.Node; }
                else { var t = m.Told[i - m.Memory.Count]; if (t.Class != Percept.ClassFreshWater) continue; w = t.Node; }
                if (w < 0 || w == m.FrontierAvoid) continue;
                int dp = _g.Distance(_p.Node, w);
                if (dp > FoundMaxWalk || _g.Distance(home, w) <= 2 * r + 1) continue;
                bool clear = true; int forage = 0, raws = 0, des = 0, rawd = int.MaxValue;
                foreach (var x in m.Memory)
                {
                    int dx = _g.Distance(x.Node, w);
                    if ((x.Kind == TargetKind.Building || x.Kind == TargetKind.Site) && dx <= r + 2) { clear = false; break; }
                    if (dx > r) continue;
                    if (x.Kind == TargetKind.ForagePlace) forage++;
                    else if (x.Kind == TargetKind.RawNode)
                    {
                        raws++;
                        int dsg = SleepCollectorOf(x.Class);
                        if (dsg != 0 && dx < rawd) { rawd = dx; des = dsg; }
                    }
                }
                if (!clear || des == 0) continue;
                int score = 1000 - dp * 10 + (forage > 3 ? 3 : forage) * 80 + (raws > 4 ? 4 : raws) * 30 - rawd * 20;
                if (score > bs || score == bs && w < best) { bs = score; best = w; bdes = des; }
            }
            if (best < 0) return false;
            m.Frontier = best; m.FrontierSince = tick; m.FoundDesign = bdes;
            return true;
        }

        /// <summary>The cheapest known design that collects the raw class's ware and gives sleep with no carried material (0 none).</summary>
        private int SleepCollectorOf(int rawClass)
        {
            int best = 0, bl = int.MaxValue;
            foreach (var d in Means.Designs)
            {
                if (d.Collects == God.Sim.Ware.None || d.PlaceRow == null || d.Levels.Count == 0 || !SleepDesign(d) || !Knowledge.KnowsDesign(_b, d.Design)) continue;
                if (CatalogueMeans.ClassOfWare(d.Collects) != rawClass || d.Levels[0].Materials.Count > 0) continue;
                if (d.Levels[0].Labour < bl) { bl = d.Levels[0].Labour; best = d.Design; }
            }
            return best;
        }

        /// <summary>Plan: walk to the chosen place; there, build its shelter (the House frame, anchored at the new place).</summary>
        private bool PlanFound(int arg, out HPlanStep step)
        {
            step = default;
            var m = _m;
            if (m.Frontier < 0) return false;
            if (_g.Distance(_p.Node, m.Frontier) > SettleRadius && !SettledAt(m.Frontier, 1))
            {
                FoundSteps++;
                step = new HPlanStep { Kind = HStep.Explore, Node = m.Frontier, Cost = _g.Distance(_p.Node, m.Frontier) * 7, Why = "move to a new place" };
                return true;
            }
            return PlanStack(HGoal.Found, arg, out step);
        }

        /// <summary>The House frame of a founding: the source of the design's ware nearest the chosen place is the anchor (-1 none).</summary>
        private int FoundAnchor(DesignMeans d)
        {
            var m = _m;
            if (d.Rule == PlacementRule.Settlement) return m.StackGoal == HGoal.Found && m.Frontier >= 0 ? m.Frontier : -1; // D20: the chosen vertex
            if (m.StackGoal != HGoal.Found || m.Frontier < 0 || d.Collects == God.Sim.Ware.None) return -1;
            int cls = CatalogueMeans.ClassOfWare(d.Collects), best = -1, bd = int.MaxValue;
            foreach (var x in m.Memory) if (x.Kind == TargetKind.RawNode && x.Class == cls) { int dd = _g.Distance(x.Node, m.Frontier); if (dd < bd && dd <= SettleRadius) { bd = dd; best = x.Node; } }
            return best;
        }

        // ================================================================ D20: HQ beliefs and founding

        /// <summary>D20 lead defaults: the cost a founder weighs for a new HQ (labour / this, plus per material unit), lower than for a
        /// shelter because the HQ opens a whole development area.</summary>
        public int FoundHqLabourDiv = 12, FoundHqUnitCost = 5;
        public long FoundHqChosen, FoundHqJoined;

        private bool HqOn => State.Tuning.Unification.D20.HqMode != 0;
        private int HqR => State.Tuning.Unification.D20.HqDevRadius;
        /// <summary>D25.7: the radius the person believes a remembered hall has: the city radius at a believed level 2, else the settlement's.</summary>
        private int HallR(int hallId) => LevelOf(hallId) >= 2 ? State.Tuning.Unification.D20.CityDevRadius : HqR;
        private int OwnFac { get { var me = State.Population.Find(_p.Actor); return me != null ? (int)me.Faction + 1 : 0; } }

        /// <summary>A remembered completed hall of its own faction (its affiliation seen) on or next to the node.</summary>
        private bool OwnHallAt(int node)
        {
            int f = OwnFac;
            foreach (var x in _m.Memory) if (x.Kind == TargetKind.Building && x.Class == HqRules.HallDesign && x.Fac == f && _g.Distance(x.Node, node) <= 1) return true;
            return false;
        }

        /// <summary>D20.3 as the person can judge it: the node lies in the development area of a completed HQ of its own faction that it
        /// remembers (its own sight of the hall and its affiliation sign; never the world's list).</summary>
        private bool InDevBelief(int n)
        {
            int f = OwnFac;
            foreach (var x in _m.Memory) if (x.Kind == TargetKind.Building && x.Class == HqRules.HallDesign && x.Fac == f && _g.InCircle(x.Node, n, HallR(x.Id))) return true;
            return false;
        }

        /// <summary>A remembered own HQ area reaches within <paramref name="extra"/> steps of the node (a source an extractor inside could serve).</summary>
        private bool NearOwnArea(int n, int extra)
        {
            int f = OwnFac;
            foreach (var x in _m.Memory) if (x.Kind == TargetKind.Building && x.Class == HqRules.HallDesign && x.Fac == f && _g.InCircle(x.Node, n, HallR(x.Id) + extra)) return true;
            return false;
        }

        /// <summary>The remembered completed own HQ it lives at (or else the nearest), its hall node; -1 none.</summary>
        private int OwnHqNear()
        {
            int f = OwnFac, best = -1, bd = int.MaxValue;
            if (_m.Home >= 0) foreach (var x in _m.Memory) if (x.Kind == TargetKind.Building && x.Class == HqRules.HallDesign && x.Fac == f && _g.Distance(x.Node, _m.Home) <= HqR) return x.Node;
            foreach (var x in _m.Memory)
                if (x.Kind == TargetKind.Building && x.Class == HqRules.HallDesign && x.Fac == f) { int d = _g.Distance(_p.Node, x.Node); if (d < bd) { bd = d; best = x.Node; } }
            return best;
        }

        /// <summary>The vertex rule as the person can judge it: the node is a legal vertex of the island's geometry (the map, like terrain),
        /// seen as land, and no hall or hall site it remembers stands within one hex edge (the distance rule).</summary>
        private bool HqVertexBelief(int n)
        {
            if (n < 0 || _m.Terrain[n] <= 0 || HqRules.VertexAt(State, n) < 0) return false;
            foreach (var x in _m.Memory)
                if ((x.Kind == TargetKind.Building || x.Kind == TargetKind.Site) && x.Class == HqRules.HallDesign && _g.Distance(x.Node, n) <= HallSpacing) return false;
            return true;
        }

        /// <summary>Lattice steps within which a remembered hall rules a vertex out (one hex edge is 12).</summary>
        private const int HallSpacing = 13;

        /// <summary>
        /// D20: a crowded person chooses a new HQ vertex from what it has seen: a legal vertex seen as land within reach, clear of every hall
        /// or hall site it remembers (distance rule), scored by the distinct raw wares it has seen within the area plus 2 (more for wares no
        /// own area it knows covers), forage and fresh water in the area, less the walk and other factions' halls near. It needs the hall design.
        /// </summary>
        private bool ChooseHqVertex(long tick)
        {
            var m = _m; int r = HqR;
            if (!Knowledge.KnowsDesign(_b, HqRules.HallDesign)) return false;
            int f = OwnFac;
            int best = -1, bs = int.MinValue;
            // an HQ site of its own faction it has seen is joined first (one new place built together rather than many begun)
            for (int i = 0; i < m.Memory.Count; i++)
            {
                var x = m.Memory[i];
                if (x.Kind != TargetKind.Site || x.Class != HqRules.HallDesign || x.Fac != f || x.AvoidUntil > tick || x.Node == m.FrontierAvoid) continue;
                int dx = _g.Distance(_p.Node, x.Node);
                if (dx > FoundMaxWalk) continue;
                int sc = 10000 - dx;
                if (sc > bs || sc == bs && x.Node < best) { bs = sc; best = x.Node; }
            }
            if (best >= 0) { m.Frontier = best; m.FrontierSince = tick; m.FoundDesign = HqRules.HallDesign; FoundHqJoined++; return true; }
            var topo = State.Board.Topology;
            for (int c = 0; c < topo.CornerCount; c++)
            {
                int v = _g.CornerNode(c);
                if (v < 0 || v == m.FrontierAvoid || _m.Terrain[v] <= 0 || _m.BadPlacement.Contains(v)) continue;
                int dp = _g.Distance(_p.Node, v);
                if (dp > FoundMaxWalk) continue;
                if (!HqVertexBelief(v)) continue;
                int raws = 0, fresh = 0, forage = 0, water = 0, others = 0; long seen = 0;
                foreach (var x in m.Memory)
                {
                    if (x.Kind == TargetKind.Building && x.Class == HqRules.HallDesign && x.Fac != f && _g.Distance(x.Node, v) <= 2 * r + 4) others++;
                    if (x.Kind == TargetKind.RawNode && _g.InCircle(v, x.Node, r + 2))
                    {
                        long b = 1L << (x.Class & 63);
                        if ((seen & b) != 0) continue;
                        seen |= b; raws++;
                        if (!NearOwnArea(x.Node, 2)) fresh++;
                    }
                    else if (x.Kind == TargetKind.ForagePlace && _g.InCircle(v, x.Node, r)) forage++;
                    else if (x.Kind == TargetKind.WaterPoint && x.Class == Percept.ClassFreshWater && _g.InCircle(v, x.Node, r)) water++;
                }
                if (raws + forage == 0) continue;
                int score = 1000 - dp * 8 + raws * 60 + fresh * 120 + (forage > 3 ? 3 : forage) * 60 + (water > 0 ? 100 : 0) - others * 150;
                if (score > bs || score == bs && v < best) { bs = score; best = v; }
            }
            if (best < 0) return false;
            m.Frontier = best; m.FrontierSince = tick; m.FoundDesign = HqRules.HallDesign;
            return true;
        }

        /// <summary>At night, a roof near where it lives (its founded place) counts as this much nearer.</summary>
        public int HomePull = 6;
        private int HomeBias(int node) => _m.Home >= 0 && _g.Distance(node, _m.Home) <= SettleRadius ? HomePull : 0;
    }
}
