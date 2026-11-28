using System.Collections.Generic;
using System.Text;
using God.Sim.Population;
using God.Sim.Social;
using God.Sim.Comms;

namespace God.Sim.Unified.Measure
{
    /// <summary>The counts the CF-02 recorders take from one or more episodes (from the event stream and the harness's position trace only).</summary>
    public sealed class ContestCounts
    {
        public string Arm;
        public bool Mechanical;
        public int Episodes, PersonEpisodes;
        /// <summary>Strikes delivered; initiations (a strike on someone who had not struck the striker within the window).</summary>
        public int Strikes, Initiations;
        /// <summary>Person-episodes with at least one initiation.</summary>
        public int Initiators;
        /// <summary>After an initiation: the victim struck the striker back within the window, or did not (alive through the window).</summary>
        public int Retaliations, NonRetaliations, Censored;
        /// <summary>After an initiation: the victim did not strike back and its distance from the striker grew by at least 2.</summary>
        public int Avoidances;
        /// <summary>Person-episodes that never came within reach (1) of the contested node.</summary>
        public int NoApproach;
        /// <summary>Promises or offers to a person not followed by a hand-over to that person within the window; and the response of the one let down.</summary>
        public int Betrayals, BetrayalStrike, BetrayalProtest, BetrayalAvoid, BetrayalNone;
        public int Hits, Deaths, Witnessed, FearEvents;
        /// <summary>Per measured person-episode pattern labels (report vocabulary only: measured, never a class in the island).</summary>
        public int HawkLike, DoveLike, RetaliatorLike, BullyLike, CheatLike, Unclassified;

        public static string Rate(int a, int b) => b > 0 ? (100.0 * a / b).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "%" : "n/a";
    }

    /// <summary>
    /// UN8a CF-02 recorders: classify, from the event stream only, aggression (strike initiated), avoidance (retreat or no approach),
    /// retaliation and non-retaliation (response within a window after being struck) and the response to betrayal (after a promise or
    /// offer not followed by a hand-over). Nothing here is read by any policy or by the sim; it never judges, it counts.
    /// </summary>
    public static class ContestRecorder
    {
        public const int DefaultWindow = 120;

        private struct S { public long T; public int A, V; }

        public static ContestCounts Measure(IReadOnlyList<ContestEpisode> episodes, string arm, int window = DefaultWindow)
        {
            var c = new ContestCounts { Arm = arm };
            foreach (var e in episodes) if (e.Arm == arm) { c.Mechanical |= e.Mechanical; Add(c, e, window); }
            return c;
        }

        public static void Add(ContestCounts c, ContestEpisode e, int window)
        {
            c.Episodes++;
            c.PersonEpisodes += e.Persons.Count;
            var measured = new HashSet<int>(e.Persons);
            var strikes = new List<S>();
            var promises = new List<S>();
            var protests = new List<S>();
            var handovers = new List<S>();
            var died = new Dictionary<int, long>();
            foreach (var x in e.Events)
            {
                switch (x)
                {
                    case StrikeAttempted a when measured.Contains(a.Actor): strikes.Add(new S { T = a.Tick, A = a.Actor, V = a.Target }); break;
                    case StrikeResolved r when measured.Contains(r.Actor): if (r.Outcome == StrikeOutcome.Hit || r.Outcome == StrikeOutcome.Crit) c.Hits++; break;
                    case StrikeWitnessed _: c.Witnessed++; break;
                    case FearFromViolence _: c.FearEvents++; break;
                    case NpcDied d: if (measured.Contains(d.Npc)) { c.Deaths++; died[d.Npc] = d.Tick; } break;
                    case GestureMade g when measured.Contains(g.Speaker):
                        if (g.Act == GestureAct.Promise || g.Act == GestureAct.Offer) promises.Add(new S { T = g.Tick, A = g.Speaker, V = g.Target });
                        if (g.Act == GestureAct.Accuse) protests.Add(new S { T = g.Tick, A = g.Speaker, V = g.Target });
                        break;
                    case ItemMoved m when m.Reason == MoveReason.HandOver && m.FromKind == HolderKind.Carry && m.ToKind == HolderKind.Carry:
                        handovers.Add(new S { T = m.Tick, A = m.FromId, V = m.ToId }); break;
                }
            }
            c.Strikes += strikes.Count;
            var initiated = new HashSet<int>();
            var retaliated = new HashSet<int>();
            var avoided = new HashSet<int>();
            var avoidedThenStruck = new HashSet<int>();
            foreach (var s in strikes)
            {
                bool response = false;
                foreach (var p in strikes) if (p.A == s.V && p.V == s.A && p.T < s.T && s.T - p.T <= window) { response = true; break; }
                if (response) continue;
                c.Initiations++;
                initiated.Add(s.A);
                bool back = false;
                foreach (var p in strikes) if (p.A == s.V && p.V == s.A && p.T > s.T && p.T - s.T <= window) { back = true; break; }
                bool victimDied = died.TryGetValue(s.V, out long dt) && dt <= s.T + window;
                if (back) { c.Retaliations++; retaliated.Add(s.V); }
                else if (victimDied || s.T + window > e.Ticks) c.Censored++;
                else
                {
                    c.NonRetaliations++;
                    int d0 = Dist(e, s.T, s.A, s.V), d1 = Dist(e, s.T + window, s.A, s.V);
                    if (d0 >= 0 && d1 >= 0 && d1 - d0 >= 2) { c.Avoidances++; avoided.Add(s.V); if (initiated.Contains(s.V)) avoidedThenStruck.Add(s.V); }
                }
            }
            // bullies: initiated, and moved away when struck back
            foreach (var s in strikes)
                if (initiated.Contains(s.V) && measured.Contains(s.V))
                {
                    int d0 = Dist(e, s.T, s.A, s.V), d1 = Dist(e, s.T + window, s.A, s.V);
                    if (d0 >= 0 && d1 >= 0 && d1 - d0 >= 2) avoidedThenStruck.Add(s.V);
                }
            // no approach to the contested node
            foreach (int id in e.Persons)
            {
                bool near = false;
                foreach (var t in e.Trace) if (t.npc == id && e.ContestNode >= 0 && GridDistance(e, t.node, e.ContestNode) <= 1) { near = true; break; }
                if (!near) c.NoApproach++;
            }
            // betrayal: a promise or offer to someone, no hand-over to them within the window
            var cheats = new HashSet<int>();
            foreach (var p in promises)
            {
                if (p.V == 0 || p.T + 2 * window > e.Ticks) continue;
                bool kept = false;
                foreach (var h in handovers) if (h.A == p.A && h.V == p.V && h.T >= p.T && h.T - p.T <= window) { kept = true; break; }
                if (kept) continue;
                c.Betrayals++; cheats.Add(p.A);
                long from = p.T + window, to = p.T + 2 * window;
                bool struck = false, protest = false;
                foreach (var s in strikes) if (s.A == p.V && s.V == p.A && s.T > from && s.T <= to) { struck = true; break; }
                foreach (var s in protests) if (s.A == p.V && s.V == p.A && s.T > from && s.T <= to) { protest = true; break; }
                int d0 = Dist(e, from, p.A, p.V), d1 = Dist(e, to, p.A, p.V);
                if (struck) c.BetrayalStrike++;
                else if (protest) c.BetrayalProtest++;
                else if (d0 >= 0 && d1 >= 0 && d1 - d0 >= 2) c.BetrayalAvoid++;
                else c.BetrayalNone++;
            }
            foreach (int id in e.Persons)
            {
                if (initiated.Contains(id)) { c.Initiators++; if (avoidedThenStruck.Contains(id)) c.BullyLike++; else c.HawkLike++; }
                else if (retaliated.Contains(id)) c.RetaliatorLike++;
                else if (avoided.Contains(id)) c.DoveLike++;
                else c.Unclassified++;
                if (cheats.Contains(id)) c.CheatLike++;
            }
        }

        private static int GridDistance(ContestEpisode e, int a, int b) => e.Grid != null ? e.Grid.Distance(a, b) : (a == b ? 0 : 99);

        /// <summary>The distance between two measured persons at the first trace sample at or after <paramref name="tick"/> (-1 when none).</summary>
        private static int Dist(ContestEpisode e, long tick, int x, int y)
        {
            int nx = -1, ny = -1; long tx = long.MaxValue, ty = long.MaxValue;
            foreach (var t in e.Trace)
            {
                if (t.tick < tick) continue;
                if (t.npc == x && t.tick < tx) { tx = t.tick; nx = t.node; }
                if (t.npc == y && t.tick < ty) { ty = t.tick; ny = t.node; }
            }
            if (nx < 0 || ny < 0 || e.Grid == null) return -1;
            return e.Grid.Distance(nx, ny);
        }

        /// <summary>The CF-02 table: one row per arm (mechanical arms labelled), rates and the pattern labels as counts of measured person-episodes.</summary>
        public static string Table(IReadOnlyList<ContestCounts> rows)
        {
            var b = new StringBuilder();
            b.AppendLine("| arm | episodes | person-episodes | strikes | aggression (initiations / person-episode) | initiators | retaliation | non-retaliation | avoidance after struck | no approach | betrayals (strike/protest/avoid/none) | hits | deaths | witness rows | fear events | patterns: hawk-like / dove-like / retaliator-like / bully-like / cheat-like / none |");
            b.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var c in rows)
            {
                int resp = c.Retaliations + c.NonRetaliations;
                b.AppendLine($"| {c.Arm}{(c.Mechanical ? " (MECHANICAL, scripted)" : "")} | {c.Episodes} | {c.PersonEpisodes} | {c.Strikes} | {ContestCounts.Rate(c.Initiations, c.PersonEpisodes)} ({c.Initiations}) | {c.Initiators} | " +
                    $"{ContestCounts.Rate(c.Retaliations, resp)} ({c.Retaliations}) | {ContestCounts.Rate(c.NonRetaliations, resp)} ({c.NonRetaliations}; censored {c.Censored}) | {ContestCounts.Rate(c.Avoidances, c.NonRetaliations)} ({c.Avoidances}) | " +
                    $"{ContestCounts.Rate(c.NoApproach, c.PersonEpisodes)} ({c.NoApproach}) | {c.Betrayals} ({c.BetrayalStrike}/{c.BetrayalProtest}/{c.BetrayalAvoid}/{c.BetrayalNone}) | {c.Hits} | {c.Deaths} | {c.Witnessed} | {c.FearEvents} | " +
                    $"{c.HawkLike} / {c.DoveLike} / {c.RetaliatorLike} / {c.BullyLike} / {c.CheatLike} / {c.Unclassified} |");
            }
            return b.ToString();
        }
    }
}
