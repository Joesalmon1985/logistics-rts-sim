namespace God.Sim.Unified
{
    /// <summary>
    /// D26 (owner D26.5, R123): the bare-hands rows a body uses on itself with nothing in hand, beside the catalogue's own (like
    /// <see cref="ConflictRows.EmptyHandStrike"/>). Play (slot 1): Fun relief, shared play relieves Social through <see cref="PlayHandler"/>.
    /// Rest (slot 2): Comfort relief on soft ground (<see cref="NeedReliefHandler"/>). Slot 3 stays the catalogue's relieve-outdoors row and
    /// slot 0 still matches it first (these rows sort after it). They are late rows of the frozen index (numbered after every other row).
    /// <c>Unification.D26.BareRows</c> 0 refuses them (<c>Disabled</c>).
    /// </summary>
    public static class PrimitiveRows
    {
        public const byte PlaySlot = 1, RestSlot = 2;

        public static readonly InteractionDef BarePlay = new InteractionDef(TargetKind.Self, 0, PlaySlot, SourceReq.EmptyHand, 0, 0, 60,
            new EffectDef(EffectKind.Play, 300));

        public static readonly InteractionDef BareRest = new InteractionDef(TargetKind.Self, 0, RestSlot, SourceReq.EmptyHand, 0, 0, 60,
            new EffectDef(EffectKind.NeedRelief, (short)NeedChannel.Comfort, 150));

        public static readonly ReadOnlyArray<InteractionDef> All = new ReadOnlyArray<InteractionDef>(new[] { BarePlay, BareRest });

        public static bool Is(InteractionDef r) => ReferenceEquals(r, BarePlay) || ReferenceEquals(r, BareRest);

        /// <summary>True when the row is one of these and they are switched off.</summary>
        public static bool Off(GodState s, InteractionDef r) => Is(r) && (s?.Tuning?.Unification == null || s.Tuning.Unification.D26.BareRows == 0);

        /// <summary>Soft ground to rest on: a land node whose hex is neither Mountain nor Desert.</summary>
        public static bool SoftGround(GodState s, int node)
        {
            var g = s.Territory.Grid;
            if (!g.IsValid(node) || !g.IsLand(node)) return false;
            int hex = g.HexOf(node);
            if (hex < 0) return true;
            var t = s.Board.TerrainAt(hex);
            return t != Terrain.Mountain && t != Terrain.Desert;
        }

        /// <summary>Natural shelter: a land node on a Forest or Mountain hex (canopy, overhang).</summary>
        public static bool Sheltered(GodState s, int node)
        {
            var g = s.Territory.Grid;
            if (!g.IsValid(node) || !g.IsLand(node)) return false;
            int hex = g.HexOf(node);
            if (hex < 0) return false;
            var t = s.Board.TerrainAt(hex);
            return t == Terrain.Forest || t == Terrain.Mountain;
        }
    }
}

namespace God.Sim.Unified
{
    /// <summary>D26 (R123): the cover permille of a body in the open at night (natural shelter plus huddling), 0 when off.</summary>
    public static class PrimitiveCover
    {
        public static int Permille(GodState s, Population.Npc npc)
        {
            var d = s.Tuning.Unification.D26;
            if (d.NaturalShelterPermille <= 0 && d.HuddlePermille <= 0) return 0;
            int cover = d.NaturalShelterPermille > 0 && PrimitiveRows.Sheltered(s, npc.Node) ? d.NaturalShelterPermille : 0;
            if (d.HuddlePermille > 0 && d.HuddleMax > 0) cover += d.HuddlePermille * Needs.Others(s, s.Unification, npc, 1, d.HuddleMax);
            return cover > d.CoverCap ? d.CoverCap : cover;
        }
    }
}
