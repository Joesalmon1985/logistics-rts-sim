using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Unified;

namespace God.Train.Heuristic
{
    /// <summary>
    /// D24 / D25.18 time-budget observer (runner side only; reads state after each step, never writes; no sim change).
    /// Each living person-tick goes into exactly one category, by priority: asleep -> sleep; a Use in progress -> by the first effect of its
    /// catalogue row (target a person -> childcare and social); Take, Drop and Deposit -> by the person's current goal; a step or turn ->
    /// travel (goal Explore -> failed and searching); a gesture -> exchange; no action -> waiting and discretionary.
    /// Not done: the retroactive re-attribution of failed episodes (ticks of an action that later ended refused stay in their own category).
    /// </summary>
    public sealed class TimeBudgetObserver
    {
        public const int Sleep = 0, FoodWater = 1, OtherNeeds = 2, ChildSocial = 3, Extraction = 4, Manufacturing = 5, Construction = 6, Exchange = 7, Travel = 8, Failed = 9, Waiting = 10, Count = 11;
        public static readonly string[] Names = { "sleep", "food_and_water", "other_needs", "childcare_and_social", "extraction", "manufacturing", "construction", "exchange", "travel", "failed_and_searching", "waiting_and_discretionary" };

        private readonly GodState _s;
        private readonly int _tpd;
        public readonly long[] Ticks = new long[Count];
        public long LivingTicks;
        /// <summary>Travel ticks by the person's goal (heuristic runs).</summary>
        public readonly SortedDictionary<string, long> TravelByGoal = new SortedDictionary<string, long>(System.StringComparer.Ordinal);
        /// <summary>Per person and day: categories summed and the living ticks counted separately (the invariant).</summary>
        private readonly Dictionary<int, long[]> _dayCat = new Dictionary<int, long[]>();
        private readonly Dictionary<int, long> _dayLive = new Dictionary<int, long>();
        public long PersonDays, Violations;
        /// <summary>D27 WP5: per person, living ticks by category over the whole run (for the by-archetype summary).</summary>
        public readonly Dictionary<int, long[]> ByPerson = new Dictionary<int, long[]>();
        /// <summary>D26: per need channel, the sum over living person-ticks of its pressure (0-1000; drives /1000), and the person-ticks of a
        /// bare-hands row in progress (play, rest).</summary>
        public readonly long[] NeedSum = new long[NeedChannels.Count];
        public long BarePlayTicks, BareRestTicks;

        public TimeBudgetObserver(GodState s) { _s = s; _tpd = s.Setup.TicksPerDay; }

        private static int ByGoal(HGoal g)
        {
            switch (g)
            {
                case HGoal.Collect: case HGoal.Crop: return Extraction; // D28 slice 0: crop work is extraction (was travel)
                case HGoal.Make: return Manufacturing;
                case HGoal.Build: case HGoal.Found: case HGoal.Upgrade: case HGoal.House: return Construction;
                case HGoal.StockFood: return FoodWater;
                case HGoal.Relieve: case HGoal.Rest: return OtherNeeds;
                case HGoal.Trade: case HGoal.Fulfil: return Exchange;
                case HGoal.Care: case HGoal.Share: case HGoal.Tell: case HGoal.Accompany: case HGoal.Visit: return ChildSocial;
                default: return Travel;
            }
        }

        public int Classify(Npc n, UnifiedNpc u, HGoal goal)
        {
            if (n.Action.Asleep || u.ActionKind == Prim.Sleep) return Sleep;
            switch (u.ActionKind)
            {
                case Prim.None: case Prim.Wait: return Waiting;
                case Prim.TurnLeft: case Prim.TurnRight: case Prim.StepForward: case Prim.StepBack: case Prim.StepLeft: case Prim.StepRight:
                    return goal == HGoal.Explore ? Failed : Travel;
                case Prim.Gesture: return Exchange;
                case Prim.Take: case Prim.Drop: return ByGoal(goal);
                case Prim.Use:
                {
                    var book = _s.Unification.Book;
                    if (u.ActionRow < 0 || u.ActionRow >= book.RowCount) return Waiting;
                    var def = book.Row(u.ActionRow);
                    var k = def.Effects.Count > 0 ? def.Effects[0].Kind : EffectKind.None;
                    bool person = u.ActionTarget.Kind == God.Sim.Unified.TargetKind.Npc;
                    switch (k)
                    {
                        case EffectKind.Eat: return person ? ChildSocial : FoodWater;
                        case EffectKind.Forage: case EffectKind.Fill: return FoodWater; // P2-2: drawing water into a vessel
                        case EffectKind.DrinkWash: return u.ActionSlot == 0 ? FoodWater : OtherNeeds;
                        case EffectKind.NeedRelief: case EffectKind.Relieve: case EffectKind.Occupy: case EffectKind.Equip: return OtherNeeds;
                        case EffectKind.Play: return person ? ChildSocial : OtherNeeds;
                        case EffectKind.Treat: return ChildSocial;
                        case EffectKind.CollectRaw: case EffectKind.Herd: case EffectKind.Plant: case EffectKind.Tend: case EffectKind.Harvest: return Extraction; // D28 slice 0: crops (were waiting)
                        case EffectKind.RecipeWork: case EffectKind.WorkInput: case EffectKind.Fuel: case EffectKind.Install: return Manufacturing;
                        case EffectKind.PlaceSite: case EffectKind.Contribute: case EffectKind.Labour: return Construction;
                        case EffectKind.HoldOut: return Exchange;
                        case EffectKind.Deposit: return ByGoal(goal);
                        case EffectKind.Strike: return Waiting; // violence is not a D25.18 category: counted with the residual
                        default: return person ? ChildSocial : Waiting;
                    }
                }
                default: return Waiting;
            }
        }

        /// <summary>After each <c>Step(1)</c>: classify every living person once.</summary>
        public void Tick(HeuristicPolicy heur)
        {
            var u = _s.Unification;
            foreach (var n in _s.Population.Npcs)
            {
                if (!Bodies.IsLivingPerson(n)) continue;
                var r = u.PersonOf(n.Id); if (r == null) continue;
                var m = heur?.MindOf(n.Id);
                var goal = m != null ? m.Goal : HGoal.None;
                int c = Classify(n, r, goal);
                Ticks[c]++; LivingTicks++;
                if (!ByPerson.TryGetValue(n.Id, out var bp)) ByPerson[n.Id] = bp = new long[Count];
                bp[c]++;
                for (int ch = 0; ch < NeedChannels.Count; ch++) NeedSum[ch] += Pressure(n, r, (NeedChannel)ch);
                if (r.ActionKind == Prim.Use && r.ActionRow >= 0 && r.ActionRow < u.Book.RowCount)
                {
                    var row = u.Book.Row(r.ActionRow);
                    if (ReferenceEquals(row, PrimitiveRows.BarePlay)) BarePlayTicks++; else if (ReferenceEquals(row, PrimitiveRows.BareRest)) BareRestTicks++;
                }
                if (c == Travel) { string g = goal.ToString(); TravelByGoal[g] = (TravelByGoal.TryGetValue(g, out long q) ? q : 0) + 1; }
                if (!_dayCat.TryGetValue(n.Id, out var dc)) _dayCat[n.Id] = dc = new long[Count];
                dc[c]++; _dayLive[n.Id] = (_dayLive.TryGetValue(n.Id, out long l) ? l : 0) + 1;
            }
            if (_s.Tick % _tpd == 0) CloseDay();
        }

        private static int Pressure(Npc n, UnifiedNpc r, NeedChannel ch)
        {
            switch (ch)
            {
                case NeedChannel.Hunger: return n.DriveOf(God.Sim.Learning.Drive.Hunger);
                case NeedChannel.Energy: return n.DriveOf(God.Sim.Learning.Drive.Fatigue);
                case NeedChannel.Warmth: return n.DriveOf(God.Sim.Learning.Drive.Cold);
                case NeedChannel.Safety: return n.DriveOf(God.Sim.Learning.Drive.Fear);
                case NeedChannel.Pain: return n.DriveOf(God.Sim.Learning.Drive.Pain);
                default: return r.NeedOf(ch);
            }
        }

        private void CloseDay()
        {
            foreach (var kv in _dayLive) { PersonDays++; if (_dayCat[kv.Key].Sum() != kv.Value || kv.Value > _tpd) Violations++; }
            _dayCat.Clear(); _dayLive.Clear();
        }

        public void Into(Dictionary<string, long> family)
        {
            for (int i = 0; i < Count; i++) family["d24_" + Names[i] + "_ticks"] = Ticks[i];
            family["d24_living_ticks"] = LivingTicks; family["d24_person_days"] = PersonDays; family["d24_day_sum_violations"] = Violations;
            foreach (var kv in TravelByGoal) family["d24_travel_goal_" + kv.Key] = kv.Value;
            for (int ch = 0; ch < NeedChannels.Count; ch++) family["d26_need_sum_" + (NeedChannel)ch] = NeedSum[ch];
            family["d26_bare_play_ticks"] = BarePlayTicks; family["d26_bare_rest_ticks"] = BareRestTicks;
        }
    }
}
