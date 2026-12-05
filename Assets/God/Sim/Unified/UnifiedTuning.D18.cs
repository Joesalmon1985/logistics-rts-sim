namespace God.Sim.Unified
{
    /// <summary>
    /// <c>Unification.D18</c> (D15.2, D18.2): the world-economy physics behind runner options. Every default is today's world, so the
    /// block is omitted from the JSON and every existing run keeps its hash. Unified mode only; legacy never reads it.
    /// </summary>
    public sealed class D18Tuning : IOmitWhenDefault
    {
        // ---- finite regenerating forage (D15.2, P2) ----
        /// <summary>Units a forage place holds when full (0 = today's infinite places). Foraging takes one unit; an empty place refuses
        /// (<c>NotEnough</c>) and is seen as bare by anyone in sight.</summary>
        public int ForageStock;
        /// <summary>Units a place regrows per day (below its stock), counted in milli-units every <see cref="ForageRegenIntervalTicks"/>.</summary>
        public int ForageRegenPerDay;
        /// <summary>The lean season: the last <see cref="LeanDays"/> days of each sim year (<c>DaysPerYear</c>, 10) regrow at
        /// <see cref="LeanRegenPermille"/> of the normal rate (0 days = no lean season).</summary>
        public int LeanDays, LeanRegenPermille = 1000;
        public int ForageRegenIntervalTicks = 60;

        // ---- tools and processed food (D15.4) ----
        /// <summary>A raw collection made with a tool (its Tool row, the tool lot in hand) yields this many permille of the row's units more,
        /// as far as the node's stock and the carry allow (0 = today: a tool only shortens the time).</summary>
        public int ToolYieldPermille;
        /// <summary>Hunger relieved by eating a processed food (a food with no forage place: cooked fish, meat), permille of its catalogue
        /// nutrition, at most 1000 (1000 = today).</summary>
        public int MadeFoodNutritionPermille = 1000;
        /// <summary>D18 / D15.4: portions a recipe yields per catalogue output unit of a processed food (a food with no forage place:
        /// cooked fish, meat): one batch of inputs and labour gives this many portions (1 = today).</summary>
        public int MadeFoodPortions = 1;

        // ---- food accounting (D30 WP1) ----
        /// <summary>D30 WP1: 1 = the explicit food accounting: a recipe output of a food yields the servings its catalogue row states
        /// (<c>WareQty.Servings</c>; no runner multiplier, so <see cref="MadeFoodPortions"/> is not applied and nothing compounds through
        /// successive recipes), and a made food keeps the days its catalogue object states (<c>ObjectDef.KeepDays</c>; it then spoils, a
        /// recorded sink). 0 (the tuning default) = the historical accounting (portions x catalogue count, made food keeps). The runner
        /// sets 1 by default (<c>--food-accounting explicit</c>; <c>legacy</c> keeps 0). Omitted from the JSON at 0 so a historical run's
        /// tuning record, and so its state hash, is byte-identical to the build before D30 (the block is written whenever portions differ).</summary>
        [System.ComponentModel.DefaultValue(0), Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Ignore)]
        public int FoodAccounting;
    }
}
