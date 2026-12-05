using System;
using System.Collections.Generic;
using System.Linq;
using God.Sim;
using God.Sim.Population;
using God.Sim.Learning;
using God.Sim.Unified;
using TargetKind = God.Sim.Unified.TargetKind;

namespace God.Train.Competence
{
    /// <summary>
    /// D30 WP3: the MECHANICAL row of a chain. In the chain's own world (<see cref="CompetenceWorld"/>), with the brain switched off
    /// (<c>UN6.Decide = 0</c>), a script drives the person through the twelve primitive controls (turns and steps along a shortest
    /// path, TAKE, DROP, USE with the catalogue's slots and recipe ids), link by link, as the chain's catalogue rows say. Fixture setup
    /// on the body keeps it awake, fed and watered (and presses the need a final use relieves); nothing else is given. It proves the
    /// physics allows the chain in that world; it is never autonomous behaviour. The same <see cref="CompetenceObserver"/> counts it.
    /// </summary>
    public static class ChainScript
    {
        sealed class Stop : Exception { public Stop(string m) : base(m) { } }

        sealed class Drv
        {
            public GodSim Sim; public GodState S; public Npc A; public CompetenceWorld W; public CompetenceObserver Obs;
            public long End; public List<string> Log = new List<string>(), Failed = new List<string>();
            readonly EventBuffer _ev = new EventBuffer(); readonly List<SimEvent> _events = new List<SimEvent>();
            UnifiedState U => S.Unification;
            NodeGrid G => S.Territory.Grid;

            void Feed(EventBuffer b) { _events.Clear(); b.DrainInto(_events); foreach (var e in _events) Obs.OnEvent(e, S.Tick); }

            /// <summary>Fixture setup on the body (not a control): awake, fed, rested, watered.</summary>
            public void Sustain()
            {
                if (A.Action.Asleep) Motor.Interrupt(S, _ev, A.Id, InterruptReason.Divine);
                A.Drives[Drive.Fatigue] = 100000; A.Drives[Drive.Hunger] = 100000;
                if (S.Tick % 60 == 0) foreach (var ch in new[] { NeedChannel.Thirst, NeedChannel.Bladder, NeedChannel.Hygiene }) Needs.Apply(S, A, ch, -1000);
                Feed(_ev);
            }

            public void Step()
            {
                if (S.Tick >= End) throw new Stop("out of time");
                if (!A.Alive) throw new Stop("the person died");
                Sustain();
                Sim.Step(1);
                _events.Clear(); Sim.DrainInto(_events);
                foreach (var e in _events) Obs.OnEvent(e, S.Tick);
            }

            public void Wait(long ticks) { long t = S.Tick + ticks; while (S.Tick < t) Step(); }

            public MotorStatus Act(PrimitiveControl c, string what)
            {
                Sustain();
                c.Actor = A.Id;
                _ev.CurrentTick = S.Tick;
                var st = Motor.Submit(S, _ev, in c, ControlOrigin.Fixture);
                Feed(_ev);
                if (st != MotorStatus.Accepted) { Log.Add(what + ": " + st); return st; }
                int k = 0;
                while (Motor.Busy(S, A.Id) && k++ < 5000) Step();
                var r = U.PersonOf(A.Id).LastResult;
                if (r != MotorStatus.Accepted) Log.Add(what + ": " + r);
                return r;
            }

            public MotorStatus Must(PrimitiveControl c, string what)
            {
                var st = Act(c, what);
                if (st != MotorStatus.Accepted) throw new Stop(what + ": " + st);
                return st;
            }

            public static PrimitiveControl Use(TargetKind k, int id, int src = 0, byte slot = 0, ushort design = 0) =>
                new PrimitiveControl { Control = Prim.Use, Target = new TargetRef(k, id), SourceLot = src, Slot = slot, Design = design };

            /// <summary>Turns and steps along a shortest passable path until within <paramref name="within"/> of <paramref name="goal"/>.</summary>
            public void Walk(int goal, int within = 1)
            {
                if (G.Distance(A.Node, goal) <= within) return;
                var prev = new Dictionary<int, int> { [A.Node] = -1 };
                var q = new Queue<int>(); q.Enqueue(A.Node);
                int end = -1;
                while (q.Count > 0 && end < 0)
                {
                    int v = q.Dequeue();
                    for (int dir = 0; dir < 6; dir++)
                    {
                        int n = G.Neighbour(v, dir);
                        if (n < 0 || prev.ContainsKey(n) || !Motor.Passable(S, n)) continue;
                        prev[n] = v;
                        if (G.Distance(n, goal) <= within) { end = n; break; }
                        q.Enqueue(n);
                    }
                }
                if (end < 0) throw new Stop("no passable path to node " + goal);
                var path = new List<int>();
                for (int v = end; v != A.Node; v = prev[v]) path.Add(v);
                path.Reverse();
                foreach (int next in path)
                {
                    int dir = -1;
                    for (int d = 0; d < 6; d++) if (G.Neighbour(A.Node, d) == next) dir = d;
                    int turns = 0;
                    while (U.PersonOf(A.Id).Facing != dir) { Must(new PrimitiveControl { Control = Prim.TurnRight }, "turn"); if (++turns > 6) throw new Stop("cannot face " + dir); }
                    Must(new PrimitiveControl { Control = Prim.StepForward }, "step");
                }
            }

            public int Carried(Ware w) { int n = 0; foreach (var l in A.Carry) if (!l.Empty && l.Ware == w) n += l.Count; return n; }
            public int LotOf(Ware w) { foreach (var l in A.Carry) if (!l.Empty && l.Ware == w) return l.Id; return 0; }
            public God.Sim.Unified.Building B(int id) => Buildings.ById(U, id);
            public God.Sim.Unified.Building Hall => B(W.HallId);

            public int StationOf(ushort design)
            {
                foreach (var x in W.Stations) if (x.design == design) return x.id;
                throw new Stop("no " + CatId.Code(design) + " in the world");
            }

            public static byte Slot(ushort design, EffectKind k, TargetKind t = TargetKind.Building)
            {
                var d = Catalogue.Building(design);
                foreach (var r in d.Interactions) if (r.TargetKind == t && r.Effects.Count > 0 && r.Effects[0].Kind == k && (k != EffectKind.PlaceSite || r.Effects[0].B >= 2)) return r.Slot;
                throw new Stop(CatId.Code(design) + " has no " + k + " row");
            }

            public static InteractionDef Row(Ware w, EffectKind k, TargetKind t, SourceReq src)
            {
                var o = Catalogue.OfWare(w);
                if (o != null) foreach (var r in o.Interactions) if (r.TargetKind == t && r.Source == src && r.Effects.Count > 0 && r.Effects[0].Kind == k) return r;
                return null;
            }

            /// <summary>Takes up to <paramref name="n"/> units of a ware from a bin of a building (a lot TAKE with a quantity, as many trips as the carry allows per call).</summary>
            public int TakeFrom(God.Sim.Unified.Building b, Ware w, int n)
            {
                Walk(b.Node);
                int got = 0;
                foreach (int bin in new[] { b.WorkOut, b.Storage, b.WorkIn })
                {
                    if (bin == 0 || got >= n) continue;
                    var bb = Goods.BinById(S.Population, bin);
                    if (bb == null) continue;
                    foreach (var l in bb.Lots.ToList())
                    {
                        if (l.Empty || l.Ware != w || got >= n) continue;
                        int room = PopulationModule.Room(S, A, w);
                        if (room <= 0) return got;
                        int want = Math.Min(Math.Min(n - got, l.Count), room);
                        int before = Carried(w);
                        var c = new PrimitiveControl { Control = Prim.Take, Target = new TargetRef(TargetKind.Lot, l.Id), Quantity = (short)want };
                        if (Act(c, "take " + w) != MotorStatus.Accepted) return got;
                        got += Carried(w) - before;
                    }
                }
                return got;
            }

            /// <summary>Takes up to <paramref name="n"/> units of a ware lying on the ground at <paramref name="node"/> (the fixture's stock overflow).</summary>
            public int TakeGround(int node, Ware w, int n)
            {
                int got = 0;
                foreach (var g in S.Population.Lots.Where(x => x.Node == node && !x.Lot.Empty && x.Lot.Ware == w).ToList())
                {
                    if (got >= n) break;
                    int room = PopulationModule.Room(S, A, w);
                    if (room <= 0) break;
                    Walk(node);
                    int before = Carried(w);
                    var c = new PrimitiveControl { Control = Prim.Take, Target = new TargetRef(TargetKind.Lot, g.Lot.Id), Quantity = (short)Math.Min(Math.Min(n - got, g.Lot.Count), room) };
                    if (Act(c, "take " + w + " from the ground") != MotorStatus.Accepted) break;
                    got += Carried(w) - before;
                }
                return got;
            }

            public bool Holds(God.Sim.Unified.Building b, Ware w)
            {
                foreach (int bin in new[] { b.WorkOut, b.Storage })
                {
                    var bb = bin != 0 ? Goods.BinById(S.Population, bin) : null;
                    if (bb != null && bb.Lots.Any(l => !l.Empty && l.Ware == w)) return true;
                }
                return false;
            }

            /// <summary>Everything carried that the chain does not need now, set down (DROP).</summary>
            public void DropAllBut(params Ware[] keep)
            {
                foreach (var l in A.Carry.ToList())
                    if (!l.Empty && !keep.Contains(l.Ware)) Must(new PrimitiveControl { Control = Prim.Drop, SourceLot = l.Id }, "drop " + l.Ware);
            }

            /// <summary>Deposits every carried lot but <paramref name="keep"/> in the hall store.</summary>
            public void StoreAllBut(Ware keep)
            {
                byte slot = Slot(Hall.Cat, EffectKind.Deposit);
                foreach (var l in A.Carry.ToList())
                {
                    if (l.Empty || l.Ware == keep) continue;
                    Walk(Hall.Node);
                    Must(Use(TargetKind.Building, Hall.Id, l.Id, slot), "store " + l.Ware);
                }
            }

            public Ware Vessel => A.Carry.Where(l => !l.Empty).Select(l => l.Ware).FirstOrDefault(w => Row(w, EffectKind.Fill, TargetKind.WaterPoint, SourceReq.Tool) != null);

            /// <summary>Walks to the chain's well and fills the carried vessel.</summary>
            public void Fill()
            {
                var v = Vessel;
                if (v == Ware.None) throw new Stop("no vessel carried");
                var well = B(StationOf(CompetenceChains.Well));
                var pt = U.WaterPoints.FirstOrDefault(p => p.Node == well.Node) ?? throw new Stop("the well has no water point");
                var row = Row(v, EffectKind.Fill, TargetKind.WaterPoint, SourceReq.Tool);
                if (PopulationModule.Room(S, A, Ware.Water) < row.Effects[0].B) StoreAllBut(v); // room for the water: the rest goes into the hall store
                Walk(pt.Node, row.Reach);
                Must(Use(TargetKind.WaterPoint, pt.Id, LotOf(v), row.Slot), "fill " + v);
            }

            /// <summary>Lays <paramref name="n"/> units of a ware on a station's bench (from the carry, then the hall store; water from the well).</summary>
            public void Bring(God.Sim.Unified.Building st, Ware w, int n)
            {
                if (st.WorkIn == 0 && st.Storage != 0) // a station without a work-input bin reads its recipe inputs from its store (Workstations.InputBin)
                {
                    var sb = Goods.BinById(S.Population, st.Storage);
                    int there = sb == null ? 0 : sb.Lots.Where(l => !l.Empty && l.Ware == w).Sum(l => l.Count);
                    if (there >= n) return;
                }
                byte slot = st.WorkIn == 0 ? Slot(st.Cat, EffectKind.Deposit) : Slot(st.Cat, EffectKind.WorkInput);
                int placed = 0, trips = 0;
                while (placed < n)
                {
                    if (++trips > 40) throw new Stop("cannot bring " + w);
                    if (Carried(w) == 0)
                    {
                        if (w == Ware.Water) Fill();
                        else if (TakeFrom(Hall, w, n - placed) == 0 && !W.Stations.Any(x => x.id != st.Id && Holds(B(x.id), w) && TakeFrom(B(x.id), w, n - placed) > 0)
                            && !W.Plan.Buildings.Any(x => x.id != st.Id && x.id != Hall.Id && Holds(B(x.id), w) && TakeFrom(B(x.id), w, n - placed) > 0)
                            && TakeGround(Hall.Node, w, n - placed) == 0) throw new Stop("no " + w + " to take"); // the settlement's other stores, then the ground at the hall (stock overflow)
                    }
                    int have = Carried(w);
                    Walk(st.Node);
                    Must(Use(TargetKind.Building, st.Id, LotOf(w), slot), "lay out " + w);
                    placed += have - Carried(w);
                }
            }

            /// <summary>Takes everything in the station's output bin (as many walks to the hall to set down surplus as needed).</summary>
            public void Collect(God.Sim.Unified.Building st)
            {
                int bin = Workstations.OutputBin(st);
                var bb = Goods.BinById(S.Population, bin);
                int k = 0;
                while (bb != null && bb.Lots.Any(l => !l.Empty) && k++ < 20)
                {
                    var l = bb.Lots.First(x => !x.Empty);
                    if (PopulationModule.Room(S, A, l.Ware) <= 0) { if (!A.Carry.Any(x => !x.Empty && x.Ware != Vessel)) break; StoreAllBut(Vessel); continue; }
                    Walk(st.Node);
                    if (Act(new PrimitiveControl { Control = Prim.Take, Target = new TargetRef(TargetKind.Lot, l.Id), Quantity = (short)Math.Min(l.Count, PopulationModule.Room(S, A, l.Ware)) }, "take " + l.Ware) != MotorStatus.Accepted) break;
                }
            }
        }

        public static CompetenceCommand.RunResult Run(ChainDef c, long seed, Dictionary<string, string> pass)
        {
            int days = c.Days + 6;
            var w = CompetenceWorld.Build(c, seed, days, pass);
            var s = w.Sim.State;
            s.Tuning.Unification.UN6.Decide = 0; // the brain off: only the script decides (a fixture)
            var obs = new CompetenceObserver(s, c, w.Person, w.Stations.Select(x => x.id));
            var d = new Drv { Sim = w.Sim, S = s, A = s.Population.Find(w.Person), W = w, Obs = obs, End = (long)days * s.Setup.TicksPerDay };
            string stop = null;
            try { Script(d, c); }
            catch (Stop x) { stop = x.Message; }
            var r = CompetenceCommand.Result("mechanical", c, w, obs, s.Tick, s.Setup.TicksPerDay);
            r.Script = c.Independent ? d.Failed.ToList() : d.Log.Skip(Math.Max(0, d.Log.Count - 6)).ToList();
            if (stop != null) r.Script.Add("stopped: " + stop);
            r.StateHash = w.Sim.StateHash();
            return r;
        }

        static void Script(Drv d, ChainDef c)
        {
            var s = d.S;
            var keep = c.Carry.Select(x => x.ware).ToArray();
            d.DropAllBut(keep);
            if (c.Use == UseKind.ToolUsed && c.ToolTargetWare != Ware.None) // the baseline: one collection bare-handed before the tool exists
                CollectAt(d, d.B(d.StationOf(CompetenceChains.CollectorDesign(c.ToolTargetWare))), c.ToolTargetWare, Ware.None);
            // how often each recipe link runs: the last once; an earlier one as often as the later links' inputs of its output need
            var runs = new int[c.Links.Count];
            for (int i = c.Links.Count - 1; i >= 0; i--)
            {
                var k = c.Links[i];
                if (k.Kind != LinkKind.Recipe) continue;
                var r = CompetenceChains.Recipe(k.Recipes[0]);
                int need = 0;
                for (int j = i + 1; j < c.Links.Count; j++)
                {
                    if (c.Links[j].Kind != LinkKind.Recipe) continue;
                    var rj = CompetenceChains.Recipe(c.Links[j].Recipes[0]);
                    foreach (var q in rj.Inputs) foreach (var o in r.Outputs) if (o.Ware == q.Ware) need += runs[j] * q.Count;
                }
                int per = r.Outputs.Where(o => need > 0 && rjNeeds(c, i, o.Ware)).Select(o => (int)o.Count).DefaultIfEmpty(1).Max();
                runs[i] = need == 0 || c.Independent ? 1 : (need + per - 1) / per;
            }
            for (int i = 0; i < c.Links.Count; i++)
            {
                var k = c.Links[i];
                try { // a station family's links are independent: a failing link is logged and the next one runs
                switch (k.Kind)
                {
                    case LinkKind.Recipe:
                    {
                        var r = CompetenceChains.Recipe(k.Recipes[0]);
                        var st = d.B(d.StationOf(r.Station));
                        for (int n = 0; n < runs[i]; n++)
                        {
                            foreach (var q in r.Inputs) d.Bring(st, q.Ware, q.Count);
                            d.Walk(st.Node);
                            d.Must(Drv.Use(TargetKind.Building, st.Id, 0, Drv.Slot(st.Cat, EffectKind.RecipeWork), r.Id), "work " + r.Id);
                            d.Collect(st);
                        }
                        break;
                    }
                    case LinkKind.Plant:
                    {
                        var r = CompetenceChains.Recipe(k.Recipes[0]);
                        var st = d.B(d.StationOf(r.Station));
                        foreach (var q in r.Inputs) d.Bring(st, q.Ware, q.Count);
                        d.Walk(st.Node);
                        d.Must(Drv.Use(TargetKind.Building, st.Id, 0, Drv.Slot(st.Cat, EffectKind.Plant), r.Id), "plant " + r.Id);
                        break;
                    }
                    case LinkKind.Tend:
                    {
                        var r = CompetenceChains.Recipe(k.Recipes[0]);
                        var st = d.B(d.StationOf(r.Station));
                        int tpd = s.Setup.TicksPerDay;
                        for (int t = 0; t < 2; t++)
                        {
                            // a crop is tended at most once a day: a full day after it was planted or last tended
                            var crop = s.Unification.Crops.Where(x => x.Building == st.Id && s.Tick < x.Ripe).OrderBy(x => x.Tends).ThenBy(x => x.Plot).FirstOrDefault();
                            if (crop == null) break;
                            if (crop.LastTend + tpd >= crop.Ripe) break;
                            if (s.Tick < crop.LastTend + tpd) d.Wait(crop.LastTend + tpd - s.Tick);
                            d.Walk(st.Node);
                            d.Must(Drv.Use(TargetKind.Building, st.Id, 0, Drv.Slot(st.Cat, EffectKind.Tend)), "tend");
                        }
                        break;
                    }
                    case LinkKind.Harvest:
                    {
                        var r = CompetenceChains.Recipe(k.Recipes[0]);
                        var st = d.B(d.StationOf(r.Station));
                        var crops = s.Unification.Crops.Where(x => x.Building == st.Id).ToList();
                        if (crops.Count == 0) throw new Stop("nothing planted");
                        long ripe = crops.Max(x => x.Ripe);
                        if (s.Tick < ripe) d.Wait(ripe - s.Tick);
                        d.Walk(st.Node);
                        d.Must(Drv.Use(TargetKind.Building, st.Id, 0, Drv.Slot(st.Cat, EffectKind.Harvest)), "harvest");
                        d.DropAllBut(keep);
                        d.Collect(st);
                        break;
                    }
                    case LinkKind.Fill:
                        if (c.Use == UseKind.Used && c.Products.Contains(d.Vessel)) break; // the made vessel is filled as its use (below)
                        if (d.Carried(Ware.Water) == 0) d.Fill();
                        break;
                    case LinkKind.Collect:
                    {
                        var st = d.B(d.StationOf(CompetenceChains.CollectorDesign(k.Ware)));
                        CollectAt(d, st, k.Ware, c.Use == UseKind.ToolUsed ? c.Products[0] : Ware.None);
                        break;
                    }
                    case LinkKind.SitePlaced: Construct(d); break;
                    default: break; // the later construction links are driven by Construct
                }
                if (c.Independent) d.DropAllBut(keep); // a station family: the carry emptied (set down) before the next recipe
                }
                catch (Stop x) when (c.Independent && d.S.Tick < d.End && d.A.Alive) { d.Log.Add("link " + k.Name + " stopped: " + x.Message); d.Failed.Add(k.Name + ": " + x.Message); }
            }
            FinalUse(d, c, keep);
        }

        static bool rjNeeds(ChainDef c, int i, Ware w)
        {
            for (int j = i + 1; j < c.Links.Count; j++)
                if (c.Links[j].Kind == LinkKind.Recipe && CompetenceChains.Recipe(c.Links[j].Recipes[0]).Inputs.Any(q => q.Ware == w)) return true;
            return false;
        }

        /// <summary>A collection at the collector's raw node (bare-handed, or with the tool), then a deposit in the collector's store.</summary>
        static void CollectAt(Drv d, God.Sim.Unified.Building st, Ware w, Ware tool)
        {
            var s = d.S; var g = s.Territory.Grid;
            var def = Catalogue.Building(st.Cat);
            int radius = def.Levels[Math.Max(0, st.Level - 1)].CollectRadius;
            for (int tries = 0; tries < 6; tries++)
            {
                var rn = s.Unification.RawNodes.Where(r => r.Ware == (short)w && r.Stock > 0 && g.Distance(r.Node, st.Node) <= radius).OrderBy(r => g.Distance(r.Node, st.Node)).ThenBy(r => r.Id).FirstOrDefault();
                if (rn == null) { d.Wait(s.Setup.TicksPerDay / 2); continue; } // the dice allowance materialises stock over time
                var row = tool != Ware.None ? Drv.Row(w, EffectKind.CollectRaw, TargetKind.RawNode, SourceReq.Tool) : Drv.Row(w, EffectKind.CollectRaw, TargetKind.RawNode, SourceReq.EmptyHand);
                if (row == null) throw new Stop("no collect row for " + w + (tool != Ware.None ? " with a tool" : ""));
                if (def.Deposit != null && def.Deposit.FoodPerUnits > 0 && CollectRawHandler.FoodLot(s, st) == 0)
                {
                    // the deposit rule: food in the collector's store pays for the units extracted (bread from the hall store)
                    d.DropAllBut(tool);
                    if (d.TakeFrom(d.Hall, Ware.Bread, 2) == 0) throw new Stop("no food for the mine's store");
                    d.Walk(st.Node);
                    d.Must(Drv.Use(TargetKind.Building, st.Id, d.LotOf(Ware.Bread), Drv.Slot(st.Cat, EffectKind.Deposit)), "deposit food in the mine's store");
                }
                if (tool == Ware.None) d.DropAllBut(); else d.DropAllBut(tool);
                d.Walk(rn.Node, row.Reach);
                d.Must(Drv.Use(TargetKind.RawNode, rn.Id, tool != Ware.None ? d.LotOf(tool) : 0, row.Slot), "collect " + w);
                d.Walk(st.Node);
                d.Must(Drv.Use(TargetKind.Building, st.Id, d.LotOf(w), Drv.Slot(st.Cat, EffectKind.Deposit)), "deposit " + w);
                return;
            }
            throw new Stop("no stock of " + w + " near " + CatId.Code(st.Cat));
        }

        /// <summary>Construction: a scout's hut placed on a legal node next to the person, its materials and labour; then a collector
        /// shelter (or any building with a level-2 upgrade row) upgraded with the hall store's materials.</summary>
        static void Construct(Drv d)
        {
            var s = d.S; var g = s.Territory.Grid; var u = s.Unification;
            ushort hut = CompetenceChains.ScoutsHut;
            int node = CompetenceWorld.Candidate(s, d.W.Report, d.W.Plan, hut);
            if (node < 0) throw new Stop("no legal node for " + CatId.Code(hut));
            d.Walk(node);
            d.Must(Drv.Use(TargetKind.Placement, node, 0, 0, hut), "place " + CatId.Code(hut));
            var site = u.Sites.First(x => x.Node == node && x.Design == hut);
            Supply(d, site);
            // the upgrade: the nearest building with a level-2 PlaceSite row on itself whose materials the hall store holds
            var cand = u.Buildings.Where(b => b.Level == 1 && b.Id != d.W.HallId && Catalogue.Building(b.Cat).Levels.Count > 1 && Catalogue.Building(b.Cat).Interactions.Any(r => r.TargetKind == TargetKind.Building && r.Effects.Count > 0 && r.Effects[0].Kind == EffectKind.PlaceSite && r.Effects[0].B == 2))
                .OrderBy(b => g.Distance(b.Node, d.W.Hall)).ThenBy(b => b.Id).FirstOrDefault();
            if (cand == null) throw new Stop("no building with a level-2 row");
            d.Walk(cand.Node);
            d.Must(Drv.Use(TargetKind.Building, cand.Id, 0, Drv.Slot(cand.Cat, EffectKind.PlaceSite)), "place the upgrade of " + CatId.Code(cand.Cat));
            var up = u.Sites.First(x => x.UpgradeOf == cand.Id);
            Supply(d, up);
        }

        static void Supply(Drv d, ConstructionSite site)
        {
            var u = d.S.Unification;
            var def = Catalogue.Building(site.Design);
            var lv = def.Levels[site.Level - 1];
            foreach (var q in lv.Materials)
            {
                int k = 0;
                while (u.Sites.Contains(site) && StillNeeds(d, site, q) > 0 && k++ < 40)
                {
                    if (d.Carried(q.Ware) == 0 && d.TakeFrom(d.Hall, q.Ware, StillNeeds(d, site, q)) == 0) throw new Stop("no " + q.Ware + " for the site");
                    d.Walk(site.Node);
                    d.Must(Drv.Use(TargetKind.Site, site.Id, d.LotOf(q.Ware)), "contribute " + q.Ware);
                }
            }
            int j = 0;
            while (u.Sites.Contains(site) && j++ < 200) { d.Walk(site.Node); d.Must(Drv.Use(TargetKind.Site, site.Id), "labour"); }
            if (u.Sites.Contains(site)) throw new Stop("the site did not complete");
        }

        static int StillNeeds(Drv d, ConstructionSite site, WareQty q)
        {
            var bin = Goods.BinById(d.S.Population, site.Bin);
            int have = 0;
            if (bin != null) foreach (var l in bin.Lots) if (!l.Empty && l.Ware == q.Ware) have += l.Count;
            return Math.Max(0, q.Count - have);
        }

        static void FinalUse(Drv d, ChainDef c, Ware[] keep)
        {
            var s = d.S;
            var p = c.Products.Length > 0 ? c.Products[0] : Ware.None;
            switch (c.Use)
            {
                case UseKind.Made: break; // a station family: making is the evidence
                case UseKind.Eaten:
                {
                    var row = Drv.Row(p, EffectKind.Eat, TargetKind.Self, SourceReq.Ware) ?? throw new Stop("no eat row for " + p);
                    Needs.Apply(s, d.A, NeedChannel.Hunger, 800); d.A.Drives[Drive.Hunger] = 800000; // fixture: hungry
                    if (d.Carried(p) == 0) throw new Stop("no " + p + " carried");
                    d.Act(Drv.Use(TargetKind.Self, 0, d.LotOf(p), row.Slot), "eat " + p);
                    break;
                }
                case UseKind.WaterUsed:
                {
                    var row = Drv.Row(Ware.Water, EffectKind.DrinkWash, TargetKind.Self, SourceReq.Ware) ?? throw new Stop("no drink row");
                    if (d.Carried(Ware.Water) == 0) d.Fill();
                    Needs.Apply(s, d.A, NeedChannel.Thirst, 800); // fixture: thirsty
                    d.Act(Drv.Use(TargetKind.Self, 0, d.LotOf(Ware.Water), row.Slot), "drink carried water");
                    break;
                }
                case UseKind.Used:
                    if (d.Carried(p) == 0) throw new Stop("no " + p + " carried");
                    if (Drv.Row(p, EffectKind.Fill, TargetKind.WaterPoint, SourceReq.Tool) != null) { d.Fill(); break; }
                    {
                        var o = Catalogue.OfWare(p);
                        var row = o.Interactions.FirstOrDefault(r => r.TargetKind == TargetKind.Self && r.Source == SourceReq.Ware) ?? throw new Stop("no self use row for " + p);
                        foreach (var e in row.Effects) if (e.Kind == EffectKind.NeedRelief) Needs.Apply(s, d.A, (NeedChannel)e.A, 800); // fixture: the need pressed
                        d.Act(Drv.Use(TargetKind.Self, 0, d.LotOf(p), row.Slot), "use " + p);
                    }
                    break;
                case UseKind.Equipped:
                {
                    var row = Drv.Row(p, EffectKind.Equip, TargetKind.Self, SourceReq.Ware) ?? throw new Stop("no equip row for " + p);
                    if (d.Carried(p) == 0) throw new Stop("no " + p + " carried");
                    d.Act(Drv.Use(TargetKind.Self, 0, d.LotOf(p), row.Slot), "equip " + p);
                    break;
                }
                case UseKind.Stored: case UseKind.StoredOrInput:
                    foreach (var w in c.Products)
                    {
                        if (d.Carried(w) == 0) continue;
                        d.Walk(d.Hall.Node);
                        d.Act(Drv.Use(TargetKind.Building, d.W.HallId, d.LotOf(w), Drv.Slot(d.Hall.Cat, EffectKind.Deposit)), "store " + w);
                    }
                    break;
                case UseKind.ToolUsed:
                    break; // the Collect link with the tool is the use
                case UseKind.Built:
                    break;
            }
        }
    }
}
