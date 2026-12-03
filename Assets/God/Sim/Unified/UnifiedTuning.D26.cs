namespace God.Sim.Unified
{
    /// <summary>
    /// <c>Unification.D26</c> (owner D26.5, lead R123; audit <c>D24_PRIMITIVE_RELIEF_AUDIT.md</c>): primitive relief, so a body with no
    /// goods and no buildings can keep its twelve needs down by physical means. ON by default in unified worlds (the owner wants primitive
    /// life sustainable); every field 0 gives the world before D26 (the off switch). The block is written to the JSON only when changed.
    /// Legacy worlds never read it. Per-day amounts are applied in whole points every <see cref="ScanTicks"/>, staggered by person id.
    /// </summary>
    public sealed class D26Tuning : IOmitWhenDefault
    {
        /// <summary>1 = the bare-hands rows of <see cref="PrimitiveRows"/> (Self, empty hand: play slot 1, rest slot 2) are usable; 0 they
        /// refuse with <c>Disabled</c> and the heuristic ignores them.</summary>
        public int BareRows = 1;
        /// <summary>Social relieved to the EARLIER player when a later person plays within <c>UN3.PlayNodes</c> of its play in the window
        /// (the later player already gets <c>UN3.PlaySocialRelief</c>); 0 = only the later player (before D26).</summary>
        public int PlayMutualSocial = 150;
        /// <summary>Company: Social relieved per day while another living person is within <see cref="CompanyNodes"/> (awake bodies only).</summary>
        public int CompanyPerDay = 300;
        public int CompanyNodes = 2;
        /// <summary>Comfort relieved per day while asleep on soft ground (any terrain but Mountain and Desert).</summary>
        public int SleepComfortPerDay = 360;
        /// <summary>Room: with at least <see cref="CrowdAt"/> other persons within <see cref="CrowdNodes"/> the pressure rises
        /// <see cref="CrowdRoomPerDay"/>; with fewer it falls <see cref="OpenRoomFallPerDay"/> (open space). Both 0 = off.</summary>
        public int CrowdAt = 3, CrowdNodes = 1, CrowdRoomPerDay = 600, OpenRoomFallPerDay = 300;
        /// <summary>Warmth: cover permille in the open at night. A Forest or Mountain node (canopy, overhang) gives
        /// <see cref="NaturalShelterPermille"/>; each other person within 1 node adds <see cref="HuddlePermille"/> (at most
        /// <see cref="HuddleMax"/> persons); capped at <see cref="CoverCap"/>. The night cold rise is scaled by (1000 - cover); cover at or
        /// above <see cref="NoExposureAt"/> takes no exposure damage. 0 shelter and 0 huddle = off.</summary>
        public int NaturalShelterPermille = 500, HuddlePermille = 200, HuddleMax = 3, CoverCap = 900, NoExposureAt = 500;
        /// <summary>The scan period of the passive reliefs above (ticks; staggered by person id).</summary>
        public int ScanTicks = 20;

        /// <summary>Every D26 mechanism off (the world before D26), for runner arms and tests.</summary>
        public static D26Tuning Off() => new D26Tuning
        {
            BareRows = 0, PlayMutualSocial = 0, CompanyPerDay = 0, SleepComfortPerDay = 0, CrowdRoomPerDay = 0, OpenRoomFallPerDay = 0,
            NaturalShelterPermille = 0, HuddlePermille = 0,
        };
    }
}
