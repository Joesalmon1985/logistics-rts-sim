using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN1 (spec 5.6, design 4): the unified dice clock and the gradual materialisation. <c>DiceSystem</c> is not installed in a unified
    /// game, so the clock is here: every <c>TerritoryTuning.DiceIntervalTicks</c> it rolls 2d6 from the same keyed stream
    /// <c>Rng.Fork("dice", RollCount)</c> as Stage 3 (so the totals equal Stage 3's for the same seed). A matching hex gets its allowance
    /// (<c>Pending</c>, capped, the rest wasted); every <c>MaterialiseIntervalTicks</c> each hex moves <c>MaterialiseUnits</c> to its
    /// emptiest raw node. Raw nodes are not lots; only <see cref="World.TakeRaw"/> lowers a stock. D25.8 (HqMode 1): the grant, the Pending
    /// cap and the materialisation units scale with the hex factor of <see cref="AllowanceRules"/>.
    /// </summary>
    public static partial class UnifiedHooks
    {
        static partial void TickWorld(GodState s, EventBuffer ev)
        {
            if (!Unified.WorldOn(s)) return;
            var u = s.Unification; var t = s.Tuning.Unification.UN1;
            if (s.Tick % TerritoryTuning.DiceIntervalTicks == 0) Roll(s, ev, u, t);
            if (t.MaterialiseIntervalTicks > 0 && s.Tick % t.MaterialiseIntervalTicks == 0) Materialise(s, ev, u, t);
            var cal = SimCalendar.Of(s);
            if (cal.IsDayEnd(s.Tick)) { DayRow(s, ev, u, cal); LiveAnimals.DayEnd(s, ev); } // D30: living display fish out of water die
            var d18 = s.Tuning.Unification.D18;
            if (d18.ForageStock > 0 && d18.ForageRegenIntervalTicks > 0 && s.Tick % d18.ForageRegenIntervalTicks == 0) RegrowForage(s, u, d18, cal);
            if (d18.ForageRegenIntervalTicks > 0 && s.Tick % d18.ForageRegenIntervalTicks == 0) RegrowDeposits(s, u, d18, cal);
        }

        /// <summary>P2-1 (D25.14): regenerating deposits regrow their catalogue <c>RegenPerDay</c> a day up to Cap, with the arithmetic of
        /// <see cref="RegrowForage"/> (milli-units carried per node, the lean-season factor); finite deposits never regrow. Ascending id.
        /// The regrowth is booked in <see cref="RawNode.SuppliedEver"/> (Geo-6).</summary>
        static void RegrowDeposits(GodState s, UnifiedState u, D18Tuning d, SimCalendar cal)
        {
            int permille = d.LeanDays > 0 && IsLean(cal, d, s.Tick) ? d.LeanRegenPermille : 1000;
            foreach (var p in u.RawNodes)
            {
                if (p.Kind != (byte)DepositKind.Regenerating) continue;
                var dep = World.DepositOf(s, p);
                if (dep == null || dep.RegenPerDay <= 0) continue;
                if (p.Stock >= p.Cap) { p.Regrow = 0; continue; }
                long add = (long)dep.RegenPerDay * d.ForageRegenIntervalTicks * permille / cal.TicksPerDay; // milli-units per interval
                long r = p.Regrow + add;
                while (r >= 1000 && p.Stock < p.Cap) { p.Stock++; p.SuppliedEver++; r -= 1000; }
                p.Regrow = p.Stock >= p.Cap ? 0 : (int)r;
            }
        }

        /// <summary>D18.2: finite forage places regrow <c>ForageRegenPerDay</c> units a day (milli-units carried per place), at
        /// <c>LeanRegenPermille</c> of that in the lean season (the last <c>LeanDays</c> days of each sim year). Ascending place order.</summary>
        static void RegrowForage(GodState s, UnifiedState u, D18Tuning d, SimCalendar cal)
        {
            int permille = d.LeanDays > 0 && IsLean(cal, d, s.Tick) ? d.LeanRegenPermille : 1000;
            long add = (long)d.ForageRegenPerDay * d.ForageRegenIntervalTicks * permille / cal.TicksPerDay; // milli-units per interval
            foreach (var p in u.ForagePlaces)
            {
                if (p.Cap <= 0) continue;
                if (p.Stock >= p.Cap) { p.Regrow = 0; continue; }
                long r = p.Regrow + add;
                while (r >= 1000 && p.Stock < p.Cap) { p.Stock++; r -= 1000; }
                p.Regrow = p.Stock >= p.Cap ? 0 : (int)r;
            }
        }

        /// <summary>D18.2: whether <paramref name="tick"/> falls in the lean season (the last <c>LeanDays</c> days of its sim year).</summary>
        public static bool IsLean(SimCalendar cal, D18Tuning d, long tick) => d.LeanDays > 0 && cal.DayOfYear(tick) >= cal.DaysPerYear - d.LeanDays;

        static void Roll(GodState s, EventBuffer ev, UnifiedState u, UN1Tuning t)
        {
            // the same stream as the legacy DiceSystem: keyed by the roll number, never by how many draws came before
            var r = s.Rng.Fork("dice", u.RollCount);
            int d1 = r.NextRange(1, 7), d2 = r.NextRange(1, 7), total = d1 + d2;
            u.LastRollTick = s.Tick; u.LastDie1 = d1; u.LastDie2 = d2; u.LastTotal = total;
            int roll = u.RollCount++;
            if (total == 7) return;
            var b = s.Board;
            var w = AllowanceRules.FactorsOrNull(s); // D25.8: null with HqMode 0 (every factor 1)
            foreach (var sup in u.Supply)
            {
                if (b.HexNumber[sup.Hex] != total) continue;
                int k = AllowanceRules.FactorOf(w, sup.Hex);
                int amount = (sup.Type == (byte)HexType.Pastures ? t.SheepAllowancePerRoll : t.AllowancePerRoll) * k;
                int room = t.AllowanceCap * k - sup.Pending; if (room < 0) room = 0;
                int grant = amount < room ? amount : room, waste = amount - grant;
                sup.IssuedEver += amount;
                if (grant > 0) { sup.Pending += grant; ev?.Add(new AllowanceGranted { Hex = sup.Hex, Roll = roll, Amount = grant, Pending = sup.Pending }); }
                if (waste > 0) { sup.Wasted += waste; ev?.Add(new AllowanceWasted { Hex = sup.Hex, Roll = roll, Amount = waste }); }
            }
        }

        static void Materialise(GodState s, EventBuffer ev, UnifiedState u, UN1Tuning t)
        {
            int[] w = null; bool wDone = false;
            foreach (var sup in u.Supply)
            {
                if (sup.Pending <= 0) continue;
                RawNode best = null;
                for (int i = 0; i < sup.NodeCount; i++)
                {
                    var n = World.RawNodeById(u, sup.NodeFirst + i);
                    if (n == null || n.Stock >= n.Cap) continue;
                    if (best == null || n.Stock < best.Stock) best = n; // ties: the lowest id (ascending scan, strict less)
                }
                if (best == null) continue; // every node is full: the unit waits
                if (!wDone) { w = AllowanceRules.FactorsOrNull(s); wDone = true; } // D25.8: the rate scales with the hex factor
                int per = t.MaterialiseUnits * AllowanceRules.FactorOf(w, sup.Hex);
                int units = per < sup.Pending ? per : sup.Pending;
                int space = best.Cap - best.Stock; if (units > space) units = space;
                if (units <= 0) continue;
                best.Stock += units; sup.Pending -= units; sup.MaterialisedEver += units;
                ev?.Add(new RawMaterialised { Hex = sup.Hex, Node = best.Node, Ware = (Ware)best.Ware, Units = units, Stock = best.Stock });
            }
        }

        static void DayRow(GodState s, EventBuffer ev, UnifiedState u, SimCalendar cal)
        {
            int alive = 0; foreach (var n in s.Population.Living) if (Bodies.IsLivingPerson(n)) alive++; // D28 W3-1
            int pending = 0, stock = 0;
            foreach (var x in u.Supply) pending += x.Pending;
            foreach (var x in u.RawNodes) if (x.Kind == 0) stock += x.Stock; // P2-1: the dice books' stock (deposits are outside them)
            var f = new int[u.ForagedEver.Length];
            for (int i = 0; i < f.Length; i++) f[i] = (int)u.ForagedEver[i];
            ev?.Add(new UnifiedDay { Day = (int)cal.Day(s.Tick), Alive = alive, Pending = pending, Stock = stock, Foraged = f });
        }
    }
}
