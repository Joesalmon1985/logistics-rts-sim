using God.Sim.Learning;
using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// S5 Part A (R98, D15.3): housing pressure as a generic utility. A person remembers, from its own body and results only, when it
    /// last slept in the open (no place under a roof), when a roof it tried was full, and whether the person it keeps company with
    /// slept beside it. That pressure makes sleeping places worth building: any known design whose occupancy relieves Energy is
    /// valued by the places it offers (even where a building of the design already stands), and a building's next level by the
    /// places it adds. Nothing chooses a dwelling by name or assigns anyone a home: the catalogue rows (sleep spots, occupy reliefs)
    /// are all the planner reads, and the pressure fades once the person sleeps under a roof beside its company.
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>Lead defaults (S5-A): pressure from a night in the open, a full roof, sleeping apart from its company (permille), how
        /// long each is remembered (days), and the value of one sleeping place at full pressure.</summary>
        public int HousingOut = 1000, HousingCrowded = 700, HousingApart = 500, HousingMemoryDays = 2, HousingPlaceValue = 220;
        public long HousingBuildCands, HousingUpgradeCands, SleptOutside, RoofFull;

        private long DayTicks => State.Setup.TicksPerDay;

        /// <summary>Each decision: while occupying a roof at night, it notes whether its company is beside it (seen within 1, asleep).</summary>
        private void PerceiveHousing(long tick)
        {
            var m = _m;
            if (_obs[OOcc] == 0 || PopulationSystem.TimeOf(SimCalendar.Of(State), tick) == TimeOfDay.Day) return;
            m.HousedAt = tick;
            if (m.Bond == 0) return;
            bool beside = false;
            for (int e = 0; e < _p.EntityCount; e++)
                if (_p.EntityId[e] == m.Bond && Percept.TargetKindOf(_p.EntityKind[e]) == TargetKind.Npc && _g.Distance(_p.Node, _p.EntityNode[e]) <= 1) { beside = true; break; }
            if (beside) m.SharedAt = tick; else m.ApartAt = tick;
        }

        /// <summary>Judge: an occupy refused for want of a place is a full roof.</summary>
        private void JudgeHousing(MotorStatus st, long tick)
        {
            var m = _m;
            if (m.LastControl == Prim.Use && m.LastEffect == EffectKind.Occupy && (st == MotorStatus.Full || st == MotorStatus.Occupied || st == MotorStatus.NoRoom)) { m.CrowdedAt = tick; RoofFull++; if (FoundOn) { m.Crowd += CrowdFullRoof; if (m.Crowd > 1000) m.Crowd = 1000; } }
        }

        /// <summary>Execute: going to sleep without a place under a roof is a night in the open.</summary>
        private void NoteSleep(long tick)
        {
            if (_obs[OOcc] != 0) return;
            if (_m.SleptOutAt / DayTicks != tick / DayTicks) SleptOutside++;
            _m.SleptOutAt = tick;
        }

        /// <summary>Housing pressure (0-1000) from its own recent nights: in the open, turned away from a full roof, or apart from its company.</summary>
        private int HousingPressure(long tick)
        {
            var m = _m; long mem = HousingMemoryDays * DayTicks;
            int p = 0;
            if (m.SleptOutAt > 0 && tick - m.SleptOutAt <= mem && m.SleptOutAt >= m.HousedAt) p = HousingOut;
            if (m.CrowdedAt > 0 && tick - m.CrowdedAt <= mem && HousingCrowded > p) p = HousingCrowded;
            if (m.Bond != 0 && m.ApartAt > m.SharedAt && tick - m.ApartAt <= mem)
            {
                int a = HousingApart * (500 + m.P.Sociability / 2 + m.P.Nurturing / 2) / 1000;
                if (a > p) p = a;
            }
            return p;
        }

        /// <summary>Value of the sleeping places a building level offers, at the person's housing pressure (0 when it is housed).</summary>
        private int PlacesValue(int places, int pressure)
        {
            if (places <= 0 || pressure <= 0) return 0;
            int k = places > 4 ? 4 : places; // a pair and its infants: more places than that add little to one person
            return k * HousingPlaceValue * pressure / 1000 * (600 + _m.P.Nurturing / 4 + _m.P.Sociability / 4) / 1000;
        }

        private int _housing;

        /// <summary>A known design whose occupancy gives sleep: building a new one (even where one stands) is worth the places it offers
        /// at the person's housing pressure, less its labour and materials; the best one becomes a House intention, planned on the goal
        /// stack (a Build frame that wants a new building: obtain materials, place, contribute, labour).</summary>
        private void AddHousing(int opportunity, long tick)
        {
            if (_housing <= 0) return;
            var m = _m; var P = m.P;
            int best = 0, bv = 0;
            foreach (var d in Means.Designs)
            {
                if (d.PlaceRow == null || d.Levels.Count == 0 || !SleepDesign(d) || !Knowledge.KnowsDesign(_b, d.Design)) continue;
                if (d.Rule == PlacementRule.Settlement || d.Rule == PlacementRule.Road) continue;
                if (m.MakeGaveUp.TryGetValue(HouseKey(d.Design), out long gu) && gu > tick) continue;
                var lv = d.Levels[0];
                bool can = true; int units = 0;
                foreach (var q in lv.Materials) { units += q.Count; if (!WareKnown(q.Ware, 1)) { can = false; break; } }
                if (!can) continue;
                // where it would stand: a settlement it knows, or beside a source of the ware it collects (the walk from where the person lives)
                int at = d.Rule == PlacementRule.InSettlement ? SettlementAnchor() : NearestRaw(d.Collects);
                if (at < 0) continue;
                int v = PlacesValue(lv.SleepSpots, _housing) - lv.Labour / 6 - units * 10 - _g.Distance(_p.Node, at) * 8;
                // a begun site of it (anyone's) is worth joining: its labour and materials are partly there
                foreach (var x in m.Memory) if (x.Kind == TargetKind.Site && x.Class == d.Design && x.AvoidUntil <= tick && _g.Distance(_p.Node, x.Node) <= 12) { v += 150; break; }
                if (v > bv) { bv = v; best = d.Design; }
            }
            if (best == 0) return;
            HousingBuildCands++;
            _cands.Add(new Cand { Goal = HGoal.House, Arg = best, Score = bv * (500 + P.Patience) / 1000 - opportunity / 2 });
        }

        private int NearestRaw(Ware w)
        {
            if (w == Ware.None) return _p.Node;
            int cls = CatalogueMeans.ClassOfWare(w), best = -1, bd = int.MaxValue;
            foreach (var x in _m.Memory) if (x.Kind == TargetKind.RawNode && x.Class == cls) { int d = _g.Distance(_p.Node, x.Node); if (d < bd) { bd = d; best = x.Node; } }
            return best;
        }

        private static int HouseKey(int design) => -(1 << 20) - design;

        private static bool SleepDesign(DesignMeans d)
        {
            foreach (var o in d.Occupy) if (o.Channel == NeedChannel.Energy) return true;
            return false;
        }
    }
}
