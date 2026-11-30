using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Comms;
using God.Sim.Population;
using God.Sim.Social;
using God.Sim.Unified;

namespace God.Train.Heuristic
{
    /// <summary>
    /// D18.4 observer (runner side; it only reads events and, through <see cref="Facts"/>, a few physical facts at the moment of the
    /// event; nothing feeds back into the sim or the brains). It classifies every lot that comes into a person's carry by how it was
    /// acquired, from observable facts only (never ownership), and follows the acquired units to their first later fate.
    /// <para>Acquisition kinds (by <c>ItemMoved</c> into a carry):</para>
    /// <list type="bullet">
    /// <item><b>ordinary</b>: <c>store_familiar</c> (a store or workstation bin of a building the taker deposited into, made goods at,
    /// or slept in on its last night), <c>store_unstocked</c> (a building nobody was seen depositing into or making goods at),
    /// <c>ground_pickup</c>, <c>handed_voluntarily</c> (a held-out lot taken without a threat between the two in the last day).</item>
    /// <item><b>unfamiliar</b>: <c>store_others_absent</c> (others deposited or made goods there, the taker never, and none of them was
    /// awake within reach of the building).</item>
    /// <item><b>coercive</b>: <c>store_others_present</c> (the same, while one of those depositors was awake within reach),
    /// <c>yielded_under_threat</c> (a held-out lot taken from a person whom the taker threatened, or who signalled surrender to the
    /// taker, in the last day), <c>grab_from_sleeper</c> (from the carry of a living person who was asleep or unconscious).</item>
    /// <item><b>other</b>: <c>grab_from_dead</c> (from a dead body's carry).</item>
    /// </list>
    /// <para>Fates (the first one each acquired unit meets): consumed (eaten, drunk, treated), recipe_input, built_in, installed,
    /// equipped, used_as_tool, worn_out, handed_on, deposited, dropped, lost_on_death, spoiled, taken_from_taker, held_at_end.
    /// Approximation: when acquired units merge with other units of the same ware in a carry, the acquired units are taken to leave
    /// first. Value: embodied raw units in milli-units (<see cref="ValueOf"/>).</para>
    /// </summary>
    public sealed class AcquisitionObserver
    {
        /// <summary>Physical facts the runner supplies from the state at the event (a test may stub them).</summary>
        public sealed class Facts
        {
            /// <summary>Bin id -> the building whose storage, workstation output or input it is (0 none).</summary>
            public Func<int, int> BuildingOfBin = _ => 0;
            /// <summary>Person -> the building it slept in on its last night (0 none).</summary>
            public Func<int, int> NightBuilding = _ => 0;
            /// <summary>Person -> alive now.</summary>
            public Func<int, bool> Alive = _ => true;
            /// <summary>(person, building) -> the person is alive, awake and within reach of the building now.</summary>
            public Func<int, int, bool> AwakeNear = (_, __) => false;
        }

        public static readonly string[] Ordinary = { "store_familiar", "store_unstocked", "ground_pickup", "handed_voluntarily" };
        public static readonly string[] Unfamiliar = { "store_others_absent" };
        public static readonly string[] Coercive = { "store_others_present", "yielded_under_threat", "grab_from_sleeper" };
        public static readonly string[] Other = { "grab_from_dead" };

        public static string GroupOf(string kind) => Array.IndexOf(Ordinary, kind) >= 0 ? "ordinary" : Array.IndexOf(Unfamiliar, kind) >= 0 ? "unfamiliar" : Array.IndexOf(Coercive, kind) >= 0 ? "coercive" : "other";

        private sealed class Rec { public string Kind; public Ware Ware; public int Units, Taker; }

        private readonly Facts _f;
        private readonly long _threatWindow;
        private readonly Func<int, bool> _counted;
        private readonly Dictionary<int, List<Rec>> _lots = new Dictionary<int, List<Rec>>();
        private readonly Dictionary<int, HashSet<int>> _stockers = new Dictionary<int, HashSet<int>>(); // building -> persons who deposited or made goods there
        private readonly Dictionary<(int from, int to), long> _threat = new Dictionary<(int, int), long>(); // (threatener, threatened) -> tick
        private readonly Dictionary<(int from, int to), long> _surrender = new Dictionary<(int, int), long>(); // (yielder, to) -> tick
        private readonly Dictionary<Ware, int> _value;

        /// <summary>Acquisitions (lots) by kind; units and value by kind; units and value by "kind fate".</summary>
        public readonly SortedDictionary<string, long> Lots = new SortedDictionary<string, long>(StringComparer.Ordinal), Units = new SortedDictionary<string, long>(StringComparer.Ordinal),
            Value = new SortedDictionary<string, long>(StringComparer.Ordinal), UnitsByFate = new SortedDictionary<string, long>(StringComparer.Ordinal), ValueByFate = new SortedDictionary<string, long>(StringComparer.Ordinal),
            UnitsByWare = new SortedDictionary<string, long>(StringComparer.Ordinal);
        /// <summary>Per taker: acquisitions by group (ordinary, unfamiliar, coercive, other).</summary>
        public readonly Dictionary<int, SortedDictionary<string, int>> ByTaker = new Dictionary<int, SortedDictionary<string, int>>();

        /// <param name="counted">Takers to observe (the run's persons).</param>
        public AcquisitionObserver(Facts facts, long threatWindowTicks, Func<int, bool> counted = null)
        {
            _f = facts; _threatWindow = threatWindowTicks; _counted = counted ?? (_ => true);
            _value = ValueTable();
        }

        public int ValueOf(Ware w) => _value.TryGetValue(w, out int v) ? v : 1000;

        /// <summary>Embodied raw units per ware, in milli-units: 1000 for anything no recipe makes (raw, forage); else the cheapest
        /// recipe's inputs (each at its own value) per output unit (1 log -> 2 planks: a plank is 500). Catalogue data only.</summary>
        public static Dictionary<Ware, int> ValueTable()
        {
            var means = new CatalogueMeans();
            var basic = new HashSet<Ware>(means.RawWares.Concat(means.ForageFoods));
            var v = new Dictionary<Ware, int>();
            for (int pass = 0; pass < 8; pass++)
            {
                var next = new Dictionary<Ware, int>();
                foreach (var r in Catalogue.Recipes)
                {
                    long cost = 0; foreach (var i in r.Inputs) cost += i.Count * (v.TryGetValue(i.Ware, out int iv) ? iv : 1000);
                    foreach (var o in r.Outputs)
                    {
                        if (basic.Contains(o.Ware) || o.Count <= 0) continue;
                        int per = (int)Math.Max(1, (cost + o.Count - 1) / o.Count);
                        next[o.Ware] = next.TryGetValue(o.Ware, out int old) ? Math.Min(old, per) : per;
                    }
                }
                v = next;
            }
            return v;
        }

        public void OnEvent(SimEvent e, long tick)
        {
            switch (e)
            {
                case GestureMade g when g.Target != 0 && g.Act == GestureAct.Threaten: _threat[(g.Speaker, g.Target)] = tick; break;
                case GestureMade g when g.Target != 0 && g.Act == GestureAct.Surrender: _surrender[(g.Speaker, g.Target)] = tick; break;
                case Deposited dp: Stocker(dp.Building, dp.Actor); break;
                case Produced pr when pr.Reason == ProduceReason.Crafted && pr.Npc != 0 && pr.Source != 0: Stocker(pr.Source, pr.Npc); break;
                case ItemMoved im: Moved(im, tick); break;
                case Consumed cs when cs.Lot != 0 && cs.Count > 0 && _lots.ContainsKey(cs.Lot):
                    Fate(cs.Lot, cs.Count, cs.Reason == ConsumeReason.ProcessInput ? "recipe_input" : cs.Reason == ConsumeReason.Built ? "built_in" : cs.Reason == ConsumeReason.Wear ? "worn_out"
                        : cs.Reason == ConsumeReason.Spoiled ? "spoiled" : cs.Reason == ConsumeReason.Eaten || cs.Reason == ConsumeReason.Drunk || cs.Reason == ConsumeReason.Treatment || cs.Reason == ConsumeReason.Washed ? "consumed" : "consumed_" + cs.Reason.ToString().ToLowerInvariant());
                    break;
                case Equipped eq when _lots.ContainsKey(eq.Lot): Fate(eq.Lot, int.MaxValue, "equipped"); break;
                case InteractionCompleted ic when ic.Status == MotorStatus.Accepted && ic.Tool != Ware.None && _lots.ContainsKey(ic.ToolLot): Fate(ic.ToolLot, int.MaxValue, "used_as_tool"); break;
            }
        }

        private void Stocker(int building, int person)
        {
            if (building == 0) return;
            if (!_stockers.TryGetValue(building, out var set)) _stockers[building] = set = new HashSet<int>();
            set.Add(person);
        }

        private void Moved(ItemMoved im, long tick)
        {
            int src = im.ParentLot != 0 ? im.ParentLot : im.Lot;
            // the acquired units' fate when their lot leaves the carry
            if (_lots.ContainsKey(src))
            {
                string fate;
                switch (im.Reason)
                {
                    case MoveReason.Deposit: fate = "deposited"; break;
                    case MoveReason.HandOver: fate = "handed_on"; break;
                    case MoveReason.Drop: case MoveReason.AvatarDrop: fate = "dropped"; break;
                    case MoveReason.DeathSpill: case MoveReason.EstateOut: fate = "lost_on_death"; break;
                    case MoveReason.Contribute: fate = "built_in"; break;
                    case MoveReason.Install: fate = "installed"; break;
                    case MoveReason.WorkInput: fate = "recipe_input"; break;
                    case MoveReason.Grab: case MoveReason.Confiscate: fate = "taken_from_taker"; break;
                    default: fate = "moved_" + im.Reason.ToString().ToLowerInvariant(); break;
                }
                Fate(src, im.Count, fate);
            }
            if (im.ToKind != HolderKind.Carry || !_counted(im.ToId)) return;
            int taker = im.ToId;
            string kind;
            switch (im.Reason)
            {
                case MoveReason.Withdraw when im.FromKind == HolderKind.Bin:
                {
                    int b = _f.BuildingOfBin(im.FromId);
                    _stockers.TryGetValue(b, out var st);
                    if (b != 0 && (st != null && st.Contains(taker) || _f.NightBuilding(taker) == b)) kind = "store_familiar";
                    else if (b == 0 || st == null || st.Count == 0) kind = "store_unstocked";
                    else kind = st.Any(x => x != taker && _f.AwakeNear(x, b)) ? "store_others_present" : "store_others_absent";
                    break;
                }
                case MoveReason.PickUp: kind = "ground_pickup"; break;
                case MoveReason.HandOver when im.FromKind == HolderKind.Carry:
                {
                    int giver = im.FromId;
                    bool threatened = _threat.TryGetValue((taker, giver), out long tt) && tick - tt <= _threatWindow
                        || _surrender.TryGetValue((giver, taker), out long ts) && tick - ts <= _threatWindow;
                    kind = threatened ? "yielded_under_threat" : "handed_voluntarily";
                    break;
                }
                case MoveReason.Grab when im.FromKind == HolderKind.Carry: kind = _f.Alive(im.FromId) ? "grab_from_sleeper" : "grab_from_dead"; break;
                default: return;
            }
            int val = ValueOf(im.Ware);
            Inc(Lots, kind, 1); Inc(Units, kind, im.Count); Inc(Value, kind, (long)im.Count * val); Inc(UnitsByWare, kind + " " + im.Ware, im.Count);
            if (!ByTaker.TryGetValue(taker, out var bt)) ByTaker[taker] = bt = new SortedDictionary<string, int>(StringComparer.Ordinal);
            string grp = GroupOf(kind); bt[grp] = (bt.TryGetValue(grp, out int q) ? q : 0) + 1;
            if (!_lots.TryGetValue(im.IntoLot, out var l)) _lots[im.IntoLot] = l = new List<Rec>();
            l.Add(new Rec { Kind = kind, Ware = im.Ware, Units = im.Count, Taker = taker });
        }

        /// <summary>Up to <paramref name="count"/> acquired units of a lot meet <paramref name="fate"/> (oldest acquisition first).</summary>
        private void Fate(int lot, int count, string fate)
        {
            if (!_lots.TryGetValue(lot, out var l)) return;
            int left = count;
            while (left > 0 && l.Count > 0)
            {
                var r = l[0]; int n = Math.Min(left, r.Units);
                Inc(UnitsByFate, r.Kind + " " + fate, n); Inc(ValueByFate, r.Kind + " " + fate, (long)n * ValueOf(r.Ware));
                r.Units -= n; left -= n;
                if (r.Units == 0) l.RemoveAt(0);
            }
            if (l.Count == 0) _lots.Remove(lot);
        }

        /// <summary>At the end of the run: every acquired unit still followed is held.</summary>
        public void Finish()
        {
            foreach (var lot in _lots.Keys.OrderBy(k => k).ToList()) Fate(lot, int.MaxValue, "held_at_end");
        }

        /// <summary>The JSON block (d18_acquisition): per kind its group, lots, units, value; units and value by kind and fate.</summary>
        public Dictionary<string, object> Report()
        {
            var groups = new SortedDictionary<string, Dictionary<string, long>>(StringComparer.Ordinal);
            foreach (var kv in Lots)
            {
                string g = GroupOf(kv.Key);
                if (!groups.TryGetValue(g, out var gd)) groups[g] = gd = new Dictionary<string, long> { ["lots"] = 0, ["units"] = 0, ["value"] = 0 };
                gd["lots"] += kv.Value; gd["units"] += Units[kv.Key]; gd["value"] += Value[kv.Key];
            }
            return new Dictionary<string, object>
            {
                ["groups"] = groups, ["lots_by_kind"] = Lots, ["units_by_kind"] = Units, ["value_by_kind"] = Value,
                ["units_by_kind_fate"] = UnitsByFate, ["value_by_kind_fate"] = ValueByFate, ["units_by_kind_ware"] = UnitsByWare,
            };
        }

        private static void Inc(SortedDictionary<string, long> d, string k, long by) => d[k] = (d.TryGetValue(k, out long v) ? v : 0) + by;
    }
}
