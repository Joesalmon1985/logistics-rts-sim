using God.Sim.Population;

namespace God.Sim.Unified
{
    public partial struct Percept
    {
        /// <summary>D26.3: the material rows of one perceived site (a level row has at most 4 in the catalogue; more are not shown).</summary>
        public const int SiteMats = 4;

        /// <summary>
        /// D26.3 (owner, 3 Dec; R118.3): what a person sees of a construction site among its perceived entities (within its sight, the
        /// same range and the same 16 nearest as every entity; nothing beyond): the level being built, each required material row (ware,
        /// required count, units already contributed: the site bin lies open), and the labour done and needed. Outstanding quantities
        /// follow (<see cref="SiteOutstanding"/>). Struct only, as <see cref="EntityShows"/> and <see cref="Heard"/>: Obs v1 (the
        /// vector, <see cref="ObsSchema"/>) is unchanged, so a neural brain does not see it yet (Phase 4 encoding change).
        /// Per entity slot e: <c>SiteSeen[e]</c>, then rows <c>e * SiteMats + k</c>.
        /// </summary>
        public bool[] SiteSeen;
        public byte[] SiteLevel;
        public Ware[] SiteWare;
        public short[] SiteRequired, SiteHeld;
        public int[] SiteLabourDone, SiteLabourNeed;

        private void EnsureSiteBuffers()
        {
            if (SiteSeen != null) return;
            SiteSeen = new bool[ObsSchema.Entities]; SiteLevel = new byte[ObsSchema.Entities];
            SiteLabourDone = new int[ObsSchema.Entities]; SiteLabourNeed = new int[ObsSchema.Entities];
            SiteWare = new Ware[ObsSchema.Entities * SiteMats];
            SiteRequired = new short[ObsSchema.Entities * SiteMats]; SiteHeld = new short[ObsSchema.Entities * SiteMats];
        }

        /// <summary>Fills entity slot <paramref name="e"/> from a site in sight (called by <see cref="Encode"/> only).</summary>
        private void SeeSite(GodState s, int e, ConstructionSite x)
        {
            SiteSeen[e] = true;
            SiteLevel[e] = x.Level;
            SiteLabourDone[e] = x.LabourDone; SiteLabourNeed[e] = x.LabourNeed;
            var lv = Sites.LevelOf(s, x);
            for (int k = 0; k < SiteMats; k++)
            {
                int i = e * SiteMats + k;
                SiteWare[i] = Ware.None; SiteRequired[i] = 0; SiteHeld[i] = 0;
                if (lv == null || k >= lv.Materials.Count) continue;
                var m = lv.Materials[k];
                int held = Sites.Held(s, x.Bin, m.Ware);
                SiteWare[i] = m.Ware; SiteRequired[i] = (short)m.Count; SiteHeld[i] = (short)(held > short.MaxValue ? short.MaxValue : held);
            }
        }

        /// <summary>D26.3: units of row <paramref name="k"/> the perceived site in slot <paramref name="e"/> still needs (0 when not a site).</summary>
        public int SiteOutstanding(int e, int k)
        {
            if (SiteSeen == null || e < 0 || e >= EntityCount || !SiteSeen[e] || k < 0 || k >= SiteMats) return 0;
            int i = e * SiteMats + k;
            int left = SiteRequired[i] - SiteHeld[i];
            return left > 0 ? left : 0;
        }

        /// <summary>D26.3: units of <paramref name="w"/> the perceived site in slot <paramref name="e"/> still needs; -1 when the slot is not
        /// a seen site or the site does not require the ware.</summary>
        public int SiteOutstandingOf(int e, Ware w)
        {
            if (SiteSeen == null || e < 0 || e >= EntityCount || !SiteSeen[e]) return -1;
            int n = -1;
            for (int k = 0; k < SiteMats; k++) if (SiteWare[e * SiteMats + k] == w && w != Ware.None) n = (n < 0 ? 0 : n) + SiteOutstanding(e, k);
            return n;
        }

        /// <summary>D26.3: the labour the perceived site in slot <paramref name="e"/> still needs (ticks; 0 when not a site).</summary>
        public int SiteLabourLeft(int e)
        {
            if (SiteSeen == null || e < 0 || e >= EntityCount || !SiteSeen[e]) return 0;
            int left = SiteLabourNeed[e] - SiteLabourDone[e];
            return left > 0 ? left : 0;
        }

        /// <summary>D26.3: the entity slot of site <paramref name="siteId"/> in this percept, else -1.</summary>
        public int SlotOfSite(int siteId)
        {
            for (int e = 0; e < EntityCount; e++) if (EntityKind[e] == SpatialKind.Site && EntityId[e] == siteId) return e;
            return -1;
        }
    }
}
