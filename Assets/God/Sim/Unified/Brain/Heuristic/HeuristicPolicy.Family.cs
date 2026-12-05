using God.Sim.Learning;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// S3 (D15.3, D14.3 nurturing and sociability): company and care as two more intentions scored by the same utility. Nothing here
    /// pairs anyone or assigns a child to anyone: a person grows familiar with whoever it spends time near (its own sight), keeps
    /// company with the most familiar adult of the other sex (sociability weights how much that is worth, more so at dusk, when
    /// people go to sleep), and cares for an infant it sees crying (nurturing weights it, its own child or kin more): it fetches food
    /// and uses it on the infant (the catalogue's feed row). Whether a child is conceived is the body's rule (<c>UnifiedLife</c>).
    /// An infant's own brain (the shared heuristic, R83: innate competence) can only wait, sleep or cry.
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>Utility weights (lead defaults): company base, dusk bonus; care base; kin factors (permille).</summary>
        public int CompanyBase = 120, CompanyDusk = 220, CareBase = 350, CareMine = 1600, CareKin = 1100, CareOther = 500;
        public long CareFeeds, CompanyChosen;
        /// <summary>S3: at dusk and night (or with its own infant) a person walks this far to a remembered roof to sleep (6 by day).</summary>
        public int ShelterWalkNight = 12;

        private bool _female;

        /// <summary>An infant's body allows nothing but WAIT, SLEEP and GESTURE: it sleeps when tired or at night, else waits.</summary>
        private static bool InfantBody(in ActMask m) => !ActMask.Allows(m.Control, (int)Prim.TurnLeft) && !ActMask.Allows(m.Control, (int)Prim.TurnRight) && ActMask.Allows(m.Control, (int)Prim.Wait);

        private BrainChoice InfantChoice(in ActMask m, long tick)
        {
            bool night = PopulationSystem.TimeOf(SimCalendar.Of(State), tick) == TimeOfDay.Night;
            if ((Need(NeedChannel.Energy) >= 400 || night) && ActMask.Allows(m.Control, (int)Prim.Sleep)) return Remember(BrainChoice.Of(Prim.Sleep));
            return Remember(BrainChoice.Of(Prim.Wait));
        }

        /// <summary>People in its own percept: familiarity by time spent near, the company it keeps, an infant to care for.</summary>
        private void PerceivePeople(long tick)
        {
            var m = _m; var p = _p;
            var self = State.Population.Find(p.Actor);
            _female = God.Sim.Population.Households.Reproduction.CanCarry(self);
            bool adult = self != null && self.Stage != LifeStage.Child;
            int bondFam = m.Bond != 0 && m.Familiar.TryGetValue(m.Bond, out int bf) ? bf : 0;
            bool wardSeen = false; int wardRank = -1;
            for (int e = 0; e < p.EntityCount; e++)
            {
                if (Percept.TargetKindOf(p.EntityKind[e]) != TargetKind.Npc) continue;
                int id = p.EntityId[e], d = _obs[OEnt + e * ObsSchema.EntityFields + 2], look = p.EntityLook != null ? p.EntityLook[e] : 0;
                if (d <= 2) Familiarise(id);
                if (id == m.Bond) { m.BondNode = p.EntityNode[e]; m.BondSeen = tick; if (p.EntityIn != null && p.EntityIn[e] != 0) { m.BondIn = p.EntityIn[e]; m.BondInSeen = tick; } } // S5: where it lies
                // company: the most familiar adult of the other sex (as it looks), switching only past a margin
                int stage = look & Percept.Look.StageMask;
                bool other = (look & Percept.Look.Female) != 0 != _female;
                if (adult && stage != 2 && other && id != m.Bond && m.Familiar.TryGetValue(id, out int f) && f > bondFam + 20)
                {
                    m.Bond = id; m.BondNode = p.EntityNode[e]; m.BondSeen = tick; bondFam = f;
                }
                // care: an infant seen; its own child first, then one crying, nearest
                if (adult && (look & Percept.Look.Infant) != 0)
                {
                    bool mine = (look & (Percept.Look.MyChild | Percept.Look.Kin)) != 0, crying = (look & Percept.Look.Crying) != 0;
                    int rank = (mine ? 4 : 0) + (crying ? 2 : 0);
                    if (m.Ward == id || m.Ward == 0 || !wardSeen && tick - m.WardSeen > 0 || rank > wardRank)
                    {
                        m.Ward = id; m.WardNode = p.EntityNode[e]; m.WardSeen = tick; m.WardCrying = crying; m.WardMine = mine;
                        wardSeen = true; wardRank = rank;
                    }
                }
                else if (id == m.Ward) { m.Ward = 0; m.WardCrying = false; m.WardMine = false; } // it grew: no longer an infant
            }
            if (!wardSeen && m.Ward != 0 && tick - m.WardSeen > 600) { m.Ward = 0; m.WardCrying = false; m.WardMine = false; }
            if (m.Bond != 0 && tick - m.BondSeen > 6000) { m.Bond = 0; m.BondNode = -1; }
        }

        private void Familiarise(int id)
        {
            var f = _m.Familiar;
            if (f.TryGetValue(id, out int v)) { if (v < 100000) f[id] = v + 1; return; }
            if (f.Count >= HeuristicMind.FamiliarCap)
            {
                int low = 0, lv = int.MaxValue;
                foreach (var kv in f) if (kv.Value < lv || kv.Value == lv && kv.Key > low) { lv = kv.Value; low = kv.Key; } // min value, then highest id (order-free)
                if (low == _m.Bond) return;
                f.Remove(low);
            }
            f[id] = 1;
        }

        private void AddFamily(int opportunity, long tick)
        {
            var m = _m; var P = m.P;
            var cal = SimCalendar.Of(State);
            int tod = PopulationSystem.TimeOf(cal, tick);
            if (m.Bond != 0 && m.BondNode >= 0 && tick - m.BondSeen <= 1200 && _g.Distance(_p.Node, m.BondNode) > 1)
            {
                int v = CompanyBase + P.Sociability / 4 + (tod != TimeOfDay.Day ? CompanyDusk : 0);
                _cands.Add(new Cand { Goal = HGoal.Accompany, Arg = m.Bond, Score = v - opportunity });
            }
            else if (MateHome > 0 && tod != TimeOfDay.Day && _obs[OOcc] == 0 && ShelterByMate(tick) >= 0)
            {
                // D18 option: at dusk, out of sight of its company, it goes back to where that person sleeps (company, as above)
                int v = CompanyBase + P.Sociability / 4 + CompanyDusk;
                _cands.Add(new Cand { Goal = HGoal.Accompany, Arg = m.Bond, Score = v - opportunity });
            }
            if (m.Ward != 0 && m.WardCrying)
            {
                int kin = m.WardMine ? CareMine : CareOther;
                int v = (CareBase + P.Nurturing / 2) * kin / 1000;
                _cands.Add(new Cand { Goal = HGoal.Care, Arg = m.Ward, Score = v - opportunity / 2 });
            }
        }

        private bool PlanFamily(HGoal goal, int arg, out HPlanStep step)
        {
            step = default;
            var m = _m;
            if (goal == HGoal.Accompany)
            {
                if (MateHome > 0 && (m.BondNode < 0 || _p.Tick - m.BondSeen > 1200))
                {
                    int k = ShelterByMate(_p.Tick); // D18 option: where its company sleeps
                    if (k < 0 || _g.Distance(_p.Node, m.Memory[k].Node) <= 1) return false;
                    CompanyChosen++;
                    step = new HPlanStep { Kind = HStep.Follow, Node = m.Memory[k].Node, Mem = -1, Cost = _g.Distance(_p.Node, m.Memory[k].Node) * 7, Why = "go back to where its company sleeps" };
                    return true;
                }
                if (m.BondNode < 0) return false;
                CompanyChosen++;
                step = new HPlanStep { Kind = HStep.Follow, Node = m.BondNode, Mem = -1, Cost = _g.Distance(_p.Node, m.BondNode) * 7, Why = "keep company" };
                return true;
            }
            // care: a carried food used on the infant (within reach), else get food first
            foreach (var w in Means.Foods)
            {
                if (Carried(w) <= 0 || !Means.FeedRows.TryGetValue((int)w, out var row)) continue;
                CareFeeds++;
                step = new HPlanStep { Kind = HStep.UseEntity, Mem = -1, Node = m.WardNode, TargetKind = TargetKind.Npc, TargetId = m.Ward, Row = row, Source = w, Effect = EffectKind.Eat,
                    Cost = _g.Distance(_p.Node, m.WardNode) * 7 + row.Ticks, Why = "feed an infant" };
                return true;
            }
            return FetchFood(out step);
        }

        /// <summary>Food to bring someone (an infant in its care; D30 WP4: a relative or helper who asked): the cheapest forage plan, and with
        /// <see cref="KinFood"/> a store where it saw food or a made food. One mechanism for every kind of provisioning.</summary>
        private bool FetchFood(out HPlanStep step)
        {
            bool ok = false; var best = default(HPlanStep);
            foreach (var w in Means.ForageFoods)
                if (PlanWare(w, 1, out var s) && (!ok || s.Cost < best.Cost)) { ok = true; best = s; }
            if (KinFood)
                foreach (var w in Means.Foods)
                {
                    // D18 option: any food that feeds it (the feed row), from a store where it saw some, or made, not only foraged
                    if (!Means.FeedRows.ContainsKey((int)w)) continue;
                    if (StoredFood(w, out var sf) && (!ok || sf.Cost < best.Cost)) { ok = true; best = sf; }
                    if (HexTypes.ForageIndex(w) < 0 && PlanWare(w, 1, out var s2) && (!ok || s2.Cost < best.Cost)) { ok = true; best = s2; }
                }
            step = best; return ok;
        }

        /// <summary>D18 (0 = off, today): at night a person with company walks up to this many edges to sleep in the building where it
        /// last saw that person lying (within <see cref="MateHomeDays"/> days), when no roof beside where it last saw them is near.
        /// Work far from where its company sleeps then no longer keeps it apart at night. Its own memory only; nobody is assigned.</summary>
        public int MateHome = 0, MateHomeDays = 3;

        /// <summary>D18 (off by default, today): a parent's food is kept and fetched for its infant too. Caring for an infant, it may fetch
        /// food it saw in a store or make food (not only forage); with its own infant in its care it keeps one more portion in hand.</summary>
        public bool KinFood;

        private int ShelterByMate(long tick)
        {
            var m = _m;
            if (MateHome <= 0 || m.Bond == 0 || m.BondIn == 0 || tick - m.BondInSeen > MateHomeDays * DayTicks) return -1;
            int k = m.FindMem(TargetKind.Building, m.BondIn);
            if (k < 0 || m.Memory[k].AvoidUntil > tick || _g.Distance(_p.Node, m.Memory[k].Node) > MateHome) return -1;
            var row = OccupyRow((ushort)m.Memory[k].Class);
            return row != null && Relieves(row, NeedChannel.Energy) ? k : -1;
        }

        /// <summary>Sleep beside its company: the shelter nearest to where it last saw that person (within 3 of them, 10 of itself), else -1.</summary>
        private int ShelterByBond(long tick)
        {
            var m = _m;
            if (m.Bond == 0 || m.BondNode < 0 || tick - m.BondSeen > 2400) return -1;
            // S5: the building its company was seen lying in tonight comes first (sleeping beside it)
            if (m.BondIn != 0 && tick - m.BondInSeen <= 600)
            {
                int k = m.FindMem(TargetKind.Building, m.BondIn);
                if (k >= 0 && m.Memory[k].AvoidUntil <= tick && _g.Distance(_p.Node, m.Memory[k].Node) <= ShelterWalkNight) { var row = OccupyRow((ushort)m.Memory[k].Class); if (row != null && Relieves(row, NeedChannel.Energy)) return k; }
            }
            int best = -1, bd = 4;
            for (int i = 0; i < m.Memory.Count; i++)
            {
                var x = m.Memory[i];
                if (x.Kind != TargetKind.Building || x.AvoidUntil > tick) continue;
                var row = OccupyRow((ushort)x.Class);
                if (row == null || !Relieves(row, NeedChannel.Energy)) continue;
                int d = _g.Distance(m.BondNode, x.Node);
                if (d < bd && _g.Distance(_p.Node, x.Node) <= 10) { bd = d; best = i; }
            }
            return best;
        }
    }
}
