namespace God.Sim.Unified
{
    /// <summary>
    /// <c>Unification.D20</c> (owner D20, 1 Dec 2026; R110): Catan HQ settlement mechanics in the unified sim. Every default is the world
    /// before D20 (HqMode 0), so the block is omitted from the JSON and every existing run keeps its hash; the heuristic runner turns
    /// <see cref="HqMode"/> on as its default (<c>--hq 0</c> reproduces the previous default).
    /// </summary>
    public sealed class D20Tuning : IOmitWhenDefault
    {
        /// <summary>1 = D20 HQ mechanics: the communal hall (BLD-001) is the HQ, placed on a legal vertex (3 hexes, 1-3 land) under the
        /// distance rule of every HQ and HQ site; a completed HQ opens its faction's development area of <see cref="HqDevRadius"/>; every
        /// other level-1 site must lie inside a completed own-faction area (upgrades anywhere); world generation keeps every legal vertex
        /// and its neighbours free of features; each start HQ gets a hall. 0 = the S2 settlement rule (today).</summary>
        public int HqMode;
        /// <summary>R110: the development radius of a completed HQ (lattice steps, Euclidean circle as the build circle). D23.2 (owner,
        /// provisional): 6 for an ordinary HQ (was 10).</summary>
        public int HqDevRadius = 6;
        /// <summary>D25.7 (owner, provisional): the development radius of a city (an HQ whose bound hall is BLD-001 level 2,
        /// <c>Hq.Citadel</c>).</summary>
        public int CityDevRadius = 10;
        /// <summary>D23.4 (provisional): a completed own road extends the development area to every node within this many lattice steps
        /// of one of its nodes (the corridor; 2 gives five lanes along the edge). Unfinished roads extend nothing.</summary>
        public int RoadCorridor = 2;
        /// <summary>D20 owner default (lead): an unfinished HQ site with no labour or material for this many days is removed (its
        /// bin spills on the ground), so a stale site cannot block a vertex forever. 0 = never.</summary>
        public int HqSiteExpireDays = 4;
        /// <summary>D25.9 / WP2.2 (experiment arm): 1 = at game start each start hall's storage bin gets, for each of Log, Clay, Sheep and Hay
        /// that no hex of its own vertex produces, 2 x the road's and 1 x the HQ's level-1 count of it (from the Book). 0 = none (today).
        /// D26.2: 2 = a diagnostic benchmark arm: the same counts of all four wares whatever the vertex hexes (a physical stock for two roads
        /// and one more HQ; the D26.2 (b) configuration), not the default.</summary>
        public int StartEndowMissing;
        /// <summary>D25.10 / WP1.6 (provisional): an unfinished road or HQ site expires when it has been idle for
        /// <c>HqSiteExpireDays x (1 + ExpireProgressScale x progress / 1000)</c> days (<see cref="HqRules.Progress"/>, permille), so an empty
        /// site goes after 4 days, a half-done one after 10 and a nearly done one after 16. 0 = the flat rule (4 idle days whatever the
        /// progress). Written to the JSON only when it is not the default.</summary>
        public int ExpireProgressScale = 3;
        public bool ShouldSerializeExpireProgressScale() => ExpireProgressScale != 3;
    }
}
