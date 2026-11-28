namespace God.Sim.Unified
{
    /// <summary><c>Unification.UN9</c>: OWNER UN9 (legacy isolation, compulsion driver). Fields only in this file; written only when changed.</summary>
    public sealed partial class UN9Tuning : IOmitWhenDefault
    {
        /// <summary>
        /// 1 (default): a compelled body in a unified game is driven by <see cref="CompulsionDriver"/> (labelled
        /// <see cref="ControlOrigin.Compelled"/>, through <c>Motor.Submit</c>); 0: a compelled body stands (isolated tests).
        /// </summary>
        public int Driver = 1;
    }
}
