using God.Sim.Population;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN4 (slice 2; §D9.1 b 4, §D9.4 c, D9.6, contracts 23.7/23.8): construction as physical work reached only by <c>USE</c>.
    /// A body that <b>knows</b> a design (<c>Knowledge.KnowsDesign</c>, checked by the resolver) and <c>USE</c>s it on a legal
    /// placement within reach places an unfinished <see cref="ConstructionSite"/> (no goods appear); <c>USE</c> of a carried
    /// material on the site moves it into the site bin (only wares the level still needs, never above the requirement);
    /// <c>USE</c> with an empty hand (or a tool) on the site adds one nominal labour unit (the row's ticks) at completion. When the
    /// labour and every material are present the materials are consumed <c>Built</c> and <see cref="Buildings.Create"/> makes the
    /// building at once. Anyone may work any site; the founder and contributors are provenance, never title. There is no build
    /// order, no shelter goal and no "best site": what, where and when is the brain's choice.
    /// <para>S2: upgrade sites (L2/L3) on a standing building. Not yet (UN4-b): damage and destruction, stale-site decay.</para>
    /// </summary>
    public static class Sites
    {
        public static ConstructionSite ById(UnifiedState u, int id)
        {
            var l = u.Sites; int lo = 0, hi = l.Count - 1;
            while (lo <= hi) { int mid = (lo + hi) >> 1; int v = l[mid].Id; if (v == id) return l[mid]; if (v < id) lo = mid + 1; else hi = mid - 1; }
            return null;
        }

        /// <summary>The level row of a site (null when the design or level is unknown).</summary>
        public static BuildingLevelDef LevelOf(GodState s, ConstructionSite x)
        {
            var d = s.Unification.Book.Building(x.Design);
            return d != null && x.Level >= 1 && x.Level <= d.Levels.Count ? d.Levels[x.Level - 1] : null;
        }

        /// <summary>
        /// The physical placement rule of a new (level-1) site of <paramref name="design"/> at <paramref name="node"/> for
        /// <paramref name="actor"/> (the pure query behind the resolver's validation and UN2's <c>LegalPlacement</c> seam): a
        /// building design whose rule is staged (<c>Settlement</c>, <c>Road</c>) is <c>Disabled</c>; the node must be land and
        /// walkable (<c>BadSite</c>) and satisfy the row's rule (coast node, terrain of the hex; settlement-only rows need UN5's
        /// development area) (<c>BadSite</c>); it must hold no building or site on it or on a neighbour, and no water point (waived for raw collectors and Coast designs, R122/R162), forage
        /// place or raw node on it (<c>Occupied</c>), and lie within touch of the actor (<c>OutOfReach</c>). Knowledge is the
        /// resolver's check (<c>NotKnown</c>), not this rule's.
        /// </summary>
        public static MotorStatus Legal(GodState s, int actor, ushort design, int node)
        {
            var who = s.Population.Find(actor);
            var st = SiteStatus(s, design, node, who != null ? (int)who.Faction : -1); // D20: the placer's faction (HqMode 1 areas)
            if (st != MotorStatus.Accepted) return st;
            var npc = who;
            if (npc == null || !npc.Alive) return MotorStatus.Dead;
            if (s.Territory.Grid.Distance(npc.Node, node) > Reach.Touch) return MotorStatus.OutOfReach;
            return MotorStatus.Accepted;
        }

        /// <summary>The actor-free part of <see cref="Legal"/>: the node, rule and occupancy checks only (P1's world-generation audit and test).
        /// D20 (HqMode 1): a <c>Settlement</c> design needs a free legal vertex under the distance rule (<see cref="HqRules"/>); every other
        /// design needs the node inside a completed HQ area of <paramref name="faction"/> (the <c>InSettlement</c> rule is that area). A
        /// negative faction skips the area check (actor-free audits only).</summary>
        public static MotorStatus SiteStatus(GodState s, ushort design, int node, int faction = -1)
        {
            var u = s.Unification;
            var def = u.Book.Building(design);
            if (def == null || def.Levels.Count == 0) return MotorStatus.NoInteraction;
            bool hq = HqRules.On(s);
            if (def.Placement == PlacementRule.Road) return hq ? RoadRules.RoadStatus(s, faction, node) : MotorStatus.Disabled; // D23.4: a road on a hex edge
            if (def.Placement == PlacementRule.Settlement && !hq) return MotorStatus.Disabled;
            var g = s.Territory.Grid;
            if (!g.IsValid(node) || !g.IsLand(node) || !u.Index.Walkable(s, node)) return MotorStatus.BadSite;
            if (hq && RoadRules.OnRoad(s, node)) return MotorStatus.Occupied; // D23: nothing is built on a road or a road site
            switch (def.Placement)
            {
                case PlacementRule.Coast: if (!UnifiedBoard.IsCoast(g, node)) return MotorStatus.BadSite; break;
                case PlacementRule.Terrain:
                {
                    int hex = g.HexOf(node);
                    if (hex < 0 || (int)s.Board.TerrainAt(hex) != def.PlacementArg) return MotorStatus.BadSite;
                    break;
                }
                case PlacementRule.InSettlement: if (!hq && !UnifiedHooks.DevelopmentArea(s, node)) return MotorStatus.BadSite; break;
                case PlacementRule.Settlement:
                {
                    var vs = HqRules.VertexStatus(s, node); if (vs != MotorStatus.Accepted) return vs;
                    if (faction >= 0 && !RoadRules.Connected(s, faction, HqRules.VertexAt(s, node))) return MotorStatus.BadSite; // D23.4: a completed own road reaches it
                    break;
                }
            }
            if (hq && def.Placement != PlacementRule.Settlement && faction >= 0 && !HqRules.InArea(s, faction, node)) return MotorStatus.BadSite; // D20.3
            var ix = u.Index;
            // R122: a raw collector (an open yard on its terrain or coast) may stand on a natural water point; the point stays usable.
            // R162: so may every design placed by the Coast rule (a berth belongs at the water; most shore nodes hold a water point)
            var blocking = SpatialKind.Building | SpatialKind.Site | SpatialKind.ForagePlace | SpatialKind.RawNode;
            if (!WaivesWaterPoint(def)) blocking |= SpatialKind.WaterPoint;
            if (ix.Any(s, node, blocking)) return MotorStatus.Occupied;
            for (int d = 0; d < 6; d++)
            {
                int n = g.Neighbour(node, d);
                if (n >= 0 && ix.Any(s, n, SpatialKind.Building | SpatialKind.Site)) return MotorStatus.Occupied;
            }
            return MotorStatus.Accepted;
        }

        /// <summary>R122 / R162: a design that may stand on a natural water point (the point stays usable): a raw collector, or any
        /// design placed by the <c>Coast</c> rule. Every other design is refused on a water point.</summary>
        public static bool WaivesWaterPoint(BuildingDef def) => IsRawCollector(def) || def != null && def.Placement == PlacementRule.Coast;

        /// <summary>R122: a raw collector is a design whose level 1 collects a ware and is placed by terrain or coast (as
        /// <see cref="World.CollectorOf"/>). It is an open yard: it may stand on a natural water point, which stays usable.</summary>
        public static bool IsRawCollector(BuildingDef def) =>
            def != null && def.Levels.Count > 0 && def.Levels[0].CollectWare != Ware.None && (def.Placement == PlacementRule.Coast || def.Placement == PlacementRule.Terrain);

        /// <summary>A new level-1 site (after <see cref="Legal"/>): an empty site bin, labour need from the row, the placer as provenance.</summary>
        public static ConstructionSite Place(GodState s, EventBuffer ev, int actor, ushort design, int node, byte facing, ControlOrigin origin)
        {
            var u = s.Unification;
            var lv = u.Book.Building(design).Levels[0];
            if (u.Book.Building(design).Placement == PlacementRule.Road) { int mid = RoadRules.Midpoint(s, RoadRules.EdgeAt(s, node)); if (mid >= 0) node = mid; } // D23: a road site stands on its edge's midpoint
            var x = new ConstructionSite
            {
                Id = u.NextSiteId++, Design = design, Level = 1, Node = node, Facing = facing,
                Bin = Goods.NewBin(s, BinKind.Site, Owner.None, node, 0), LabourNeed = lv.Labour, Founder = actor, Placed = s.Tick, LastWork = s.Tick,
            };
            if (HqRules.On(s))
            {
                // D20: affiliation of the placer (not ownership); an HQ site is an unfinished HQ record on its vertex (no area yet)
                var who = s.Population.Find(actor);
                x.Faction = who != null ? (int)who.Faction : 0;
                if (u.Book.Building(design).Placement == PlacementRule.Settlement)
                {
                    int corner = HqRules.VertexAt(s, node);
                    if (corner >= 0) { x.Hq = TerritoryRules.AddHqNoFlag(s, (Faction)x.Faction, corner, ev, true).Id; u.HqSitesPlaced++; }
                }
            }
            u.Sites.Add(x); // ids ascend: the list stays sorted
            u.Index.Reset();
            ev?.Add(new SitePlaced { Site = x.Id, Design = design, Level = 1, Node = node, Facing = facing, Founder = actor, Origin = origin });
            return x;
        }

        /// <summary>
        /// S2 (UN4-b upgrades, L1 to L2 and on): <c>USE</c> of a design's level-k PlaceSite row on a finished building of that design at
        /// level k-1 opens an upgrade site on the building's node (<see cref="ConstructionSite.UpgradeOf"/>); the building keeps
        /// operating. Refusals are physical: no such building or another design (<c>Invalid</c>/<c>NoInteraction</c>), ruined
        /// (<c>Blocked</c>), not at the level below (<c>BadSite</c>), an upgrade already begun there (<c>Occupied</c>), out of reach.
        /// </summary>
        public static MotorStatus UpgradeStatus(GodState s, int actor, ushort design, int level, int building)
        {
            var st = UpgradeLegal(s, design, level, building);
            if (st != MotorStatus.Accepted) return st;
            var b = Buildings.ById(s.Unification, building);
            var npc = s.Population.Find(actor);
            if (npc == null || !npc.Alive) return MotorStatus.Dead;
            if (s.Territory.Grid.Distance(npc.Node, b.Node) > Reach.Touch) return MotorStatus.OutOfReach;
            return MotorStatus.Accepted;
        }

        /// <summary>The actor-free part of <see cref="UpgradeStatus"/>: the building, its design and level, operational, no upgrade begun;
        /// D25.7: the hall's level 2 (the city) only for a hall bound to an HQ, only with HqMode 1 (<c>Disabled</c> otherwise).</summary>
        public static MotorStatus UpgradeLegal(GodState s, ushort design, int level, int building)
        {
            var u = s.Unification;
            var b = Buildings.ById(u, building);
            if (b == null) return MotorStatus.Invalid;
            if (b.Cat != design) return MotorStatus.NoInteraction;
            var def = u.Book.Building(design);
            if (def == null || level > def.Levels.Count) return MotorStatus.NoInteraction;
            if (!Buildings.Operational(s, b)) return MotorStatus.Blocked;
            if (b.Level != level - 1) return MotorStatus.BadSite;
            if (design == HqRules.HallDesign && (!HqRules.On(s) || b.Hq == 0)) return MotorStatus.Disabled; // D25.7: only a bound HQ hall becomes a city, only with HqMode 1
            foreach (var x in u.Sites) if (x.UpgradeOf == b.Id) return MotorStatus.Occupied;
            return MotorStatus.Accepted;
        }

        /// <summary>An upgrade site on <paramref name="b"/>'s node for <paramref name="level"/> (after <see cref="UpgradeStatus"/>).</summary>
        public static ConstructionSite PlaceUpgrade(GodState s, EventBuffer ev, int actor, Building b, byte level, ControlOrigin origin)
        {
            var u = s.Unification;
            var lv = u.Book.Building(b.Cat).Levels[level - 1];
            var x = new ConstructionSite
            {
                Id = u.NextSiteId++, Design = b.Cat, Level = level, Node = b.Node, Facing = b.Facing, UpgradeOf = b.Id,
                Bin = Goods.NewBin(s, BinKind.Site, Owner.None, b.Node, 0), LabourNeed = lv.Labour, Founder = actor, Placed = s.Tick, LastWork = s.Tick,
            };
            u.Sites.Add(x);
            u.Index.Reset();
            ev?.Add(new SitePlaced { Site = x.Id, Design = b.Cat, Level = level, Node = b.Node, Facing = b.Facing, Founder = actor, Origin = origin });
            return x;
        }

        /// <summary>Units of <paramref name="w"/> the site still needs (requirement minus what its bin holds).</summary>
        public static int Needed(GodState s, ConstructionSite x, Ware w)
        {
            var lv = LevelOf(s, x);
            if (lv == null) return 0;
            int need = 0;
            foreach (var m in lv.Materials) if (m.Ware == w) need += m.Count;
            return System.Math.Max(0, need - Held(s, x.Bin, w));
        }

        public static int Held(GodState s, int bin, Ware w)
        {
            var b = Goods.BinById(s.Population, bin);
            if (b == null) return 0;
            int n = 0;
            foreach (var l in b.Lots) if (!l.Empty && l.Ware == w) n += l.Count;
            return n;
        }

        /// <summary>Records a share of work (merged by person; the oldest evicted beyond 16): provenance only.</summary>
        public static void Credit(ConstructionSite x, int npc, int labour, Ware ware, int units, long tick)
        {
            var l = x.Contributors;
            for (int i = 0; i < l.Count; i++)
                if (l[i].Npc == npc)
                {
                    var c = l[i];
                    c.Labour += labour;
                    if (units > 0) { c.Ware = (short)ware; c.Units = (short)System.Math.Min(short.MaxValue, c.Units + units); }
                    c.Last = tick; l[i] = c;
                    return;
                }
            if (l.Count >= ConstructionSite.MaxContributors)
            {
                int old = 0; for (int i = 1; i < l.Count; i++) if (l[i].Last < l[old].Last) old = i;
                l.RemoveAt(old);
            }
            l.Add(new Contribution { Npc = npc, Labour = labour, Ware = (short)(units > 0 ? ware : Ware.None), Units = (short)units, Last = tick });
        }

        /// <summary>Completes the site when its labour and every material are present (materials consumed <c>Built</c> only now); true when it completed.</summary>
        public static bool TryComplete(GodState s, EventBuffer ev, ConstructionSite x, int actor, ControlOrigin origin)
        {
            var lv = LevelOf(s, x);
            if (lv == null || x.LabourDone < x.LabourNeed) return false;
            foreach (var m in lv.Materials) if (Held(s, x.Bin, m.Ware) < m.Count) return false;
            var bin = Goods.BinById(s.Population, x.Bin);
            foreach (var m in lv.Materials)
            {
                int left = m.Count;
                for (int i = 0; bin != null && i < bin.Lots.Count && left > 0; i++)
                {
                    var l = bin.Lots[i];
                    if (l.Empty || l.Ware != m.Ware) continue;
                    int k = System.Math.Min(left, l.Count);
                    if (Goods.Consume(s, ev, Holder.Bin(x.Bin), l.Id, k, ConsumeReason.Built, actor, x.Id)) { left -= k; i = -1; }
                }
            }
            var u = s.Unification;
            if (Buildings.Units(s, x.Bin) == 0) Goods.RemoveBin(s, x.Bin);
            u.Sites.Remove(x);
            if (x.UpgradeOf == 0 && RoadRules.IsRoad(s, x.Design))
            {
                // D23.4: a road is a territory road record on its edge, not a unified building (nothing blocks walking)
                RoadRules.Complete(s, ev, x);
                u.Index.Reset();
                ev?.Add(new SiteCompleted { Building = 0, Site = x.Id, Design = x.Design, Level = x.Level, Node = x.Node, Founder = x.Founder, Contributors = x.Contributors.Count, Origin = origin });
                return true;
            }
            Building b;
            if (x.UpgradeOf != 0 && (b = Buildings.ById(u, x.UpgradeOf)) != null)
            {
                // S2: an upgrade raises the standing building's level (its stores, places and fixture slots grow at once)
                Buildings.SetLevel(s, b, x.Level);
                HqRules.SyncCity(s, b); // D25.7: a bound hall at level 2 is a city (Hq.Citadel)
                for (int i = 0; i < x.Contributors.Count && b.Contributors.Count < ConstructionSite.MaxContributors; i++) b.Contributors.Add(x.Contributors[i]);
            }
            else
            {
                b = Buildings.Create(s, ev, x.Design, x.Level, x.Node, x.Facing, x.Founder, x.Contributors, s.Tick);
                if (x.Faction >= 0) b.Faction = x.Faction; // D20 affiliation
                if (x.Hq != 0) { TerritoryRules.CompleteHq(s, x.Hq, ev); b.Hq = x.Hq; u.HqsCompleted++; } // D20: the HQ is complete: its area opens
            }
            u.Index.Reset();
            ev?.Add(new SiteCompleted { Building = b.Id, Site = x.Id, Design = x.Design, Level = x.Level, Node = x.Node, Founder = x.Founder, Contributors = x.Contributors.Count, Origin = origin });
            return true;
        }
    }

    /// <summary>PlaceSite (12): A design, B level. Level 1 on a <c>Placement</c> target places a new site; upgrades (B &gt;= 2) are UN4-b (<c>Disabled</c>).</summary>
    public sealed class PlaceSiteHandler : IEffectHandler
    {
        private static MotorStatus Check(GodState s, in EffectCall c)
        {
            var npc = s.Population.Find(c.Actor);
            if (npc == null || !npc.Alive) return MotorStatus.Dead;
            ushort design = (ushort)c.Effect.A;
            if (c.Effect.B >= 2 && c.Target.Kind == TargetKind.Building) return Sites.UpgradeStatus(s, c.Actor, design, c.Effect.B, c.Target.Id);
            if (c.Effect.B != 1 || c.Target.Kind != TargetKind.Placement) return MotorStatus.Disabled;
            if (c.Control.Design != 0 && c.Control.Design != design) return MotorStatus.NoInteraction;
            return Sites.Legal(s, c.Actor, design, c.Target.Id);
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c);
            if (st != MotorStatus.Accepted)
            {
                ev?.Add(new SitePlaceFailed { Actor = c.Actor, Design = (ushort)c.Effect.A, Node = c.Target.Id, Reason = st, Origin = c.Origin });
                return st;
            }
            if (c.Effect.B >= 2) { Sites.PlaceUpgrade(s, ev, c.Actor, Buildings.ById(s.Unification, c.Target.Id), (byte)c.Effect.B, c.Origin); return MotorStatus.Accepted; }
            var u = s.Unification.PersonOf(c.Actor);
            byte facing = u != null ? u.Facing : (byte)0;
            Sites.Place(s, ev, c.Actor, (ushort)c.Effect.A, c.Target.Id, facing, c.Origin);
            return MotorStatus.Accepted;
        }
    }

    /// <summary>Labour (14): one nominal unit (the row's ticks; a tool only shortens the duration) on a site; <c>Full</c> when its labour is complete.</summary>
    public sealed class LabourHandler : IEffectHandler
    {
        private static MotorStatus Check(GodState s, in EffectCall c, out ConstructionSite x)
        {
            x = null;
            var npc = s.Population.Find(c.Actor);
            if (npc == null || !npc.Alive) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.Site) return MotorStatus.Invalid;
            x = Sites.ById(s.Unification, c.Target.Id);
            if (x == null) return MotorStatus.Invalid;
            if (x.LabourDone >= x.LabourNeed) return MotorStatus.Full;
            return MotorStatus.Accepted;
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c, out var x);
            if (st != MotorStatus.Accepted) return st;
            int unit = c.Row != null && c.Row.Ticks > 0 ? c.Row.Ticks : s.Tuning.Unification.UN4.LabourUnitTicks;
            int add = System.Math.Min(unit, x.LabourNeed - x.LabourDone);
            x.LabourDone += add; x.LastWork = s.Tick;
            Sites.Credit(x, c.Actor, add, Ware.None, 0, s.Tick);
            ev?.Add(new LabourContributed { Site = x.Id, Actor = c.Actor, Ticks = add, LabourDone = x.LabourDone, LabourNeed = x.LabourNeed, Origin = c.Origin });
            Sites.TryComplete(s, ev, x, c.Actor, c.Origin);
            return MotorStatus.Accepted;
        }
    }

    /// <summary>Contribute (13): A ware. A carried lot of a ware the site still needs moves (<c>Contribute</c>) into the site bin, at most the remaining requirement (<c>Full</c> when none is needed).</summary>
    public sealed class ContributeHandler : IEffectHandler
    {
        private static MotorStatus Check(GodState s, in EffectCall c, out ConstructionSite x, out ItemLot l, out int units)
        {
            x = null; l = default; units = 0;
            var npc = s.Population.Find(c.Actor);
            if (npc == null || !npc.Alive) return MotorStatus.Dead;
            if (c.Target.Kind != TargetKind.Site) return MotorStatus.Invalid;
            x = Sites.ById(s.Unification, c.Target.Id);
            if (x == null) return MotorStatus.Invalid;
            bool found = false;
            if (npc.Carry != null) foreach (var y in npc.Carry) if (!y.Empty && y.Id == c.SourceLot) { l = y; found = true; break; }
            if (!found) return MotorStatus.Invalid;
            if (c.Effect.A != 0 && (short)l.Ware != c.Effect.A) return MotorStatus.NoInteraction;
            int need = Sites.Needed(s, x, l.Ware);
            if (need <= 0) return MotorStatus.Full;
            units = System.Math.Min(need, l.Count);
            return MotorStatus.Accepted;
        }

        public MotorStatus Validate(GodState s, in EffectCall c) => Check(s, in c, out _, out _, out _);

        public MotorStatus Apply(GodState s, EventBuffer ev, in EffectCall c)
        {
            var st = Check(s, in c, out var x, out var l, out int units);
            if (st != MotorStatus.Accepted) return st;
            var r = Goods.Move(s, ev, Holder.Carry(c.Actor), l.Id, units, Holder.Bin(x.Bin), MoveReason.Contribute, c.Actor);
            if (!r.Ok) return PhysFx.Of(r.Status);
            var u = s.Unification.PersonOf(c.Actor);
            var npc = s.Population.Find(c.Actor);
            WornGear.Released(u, npc, l.Id); // P2-4: either worn slot
            x.LastWork = s.Tick;
            Sites.Credit(x, c.Actor, 0, l.Ware, units, s.Tick);
            ev?.Add(new MaterialContributed { Site = x.Id, Actor = c.Actor, Lot = r.IntoLot, Ware = l.Ware, Units = units, Remaining = Sites.Needed(s, x, l.Ware), Origin = c.Origin });
            Sites.TryComplete(s, ev, x, c.Actor, c.Origin);
            return MotorStatus.Accepted;
        }
    }
}
