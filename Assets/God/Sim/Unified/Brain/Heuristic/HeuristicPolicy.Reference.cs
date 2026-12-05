namespace God.Sim.Unified
{
    /// <summary>
    /// D30 WP2: the reference heuristic policy. One planning mechanism (the goal stack: a goal adopted when its outcome is valued and a
    /// plan is feasible from what the person knows; frames that obtain, make, build, grow; a commitment bonus that resumes it after an
    /// interruption), with the generic rules that make it competent:
    /// <list type="bullet">
    /// <item>a need with no direct means it can plan is met by making what relieves it (the production plan takes the need's urgency);</item>
    /// <item>a recipe route whose input could not be come by is set aside for a while and the frame tries another route (no repeated
    /// failed plan; the goal is given up only when no route is left);</item>
    /// <item>a ware that only comes from recipes is not searched for blindly (no "look for" of an intermediate nobody has made);</item>
    /// <item>the capabilities proven on the D28 fixtures, folded in (<see cref="ReferenceMask"/>).</item>
    /// </list>
    /// <see cref="Reference"/> false with <c>P3Mask = 0xf</c> is the legacy default (byte-identical to dc439fc).
    /// </summary>
    public sealed partial class HeuristicPolicy
    {
        /// <summary>D30: the reference policy's generic rules (true by default); false = the legacy planner (with <c>--p3 0xf</c>, the
        /// default before D30).</summary>
        public bool Reference = true;

        /// <summary>D30: legacy default switches (the D28 <c>--p3</c> mask before D30).</summary>
        public const int LegacyMask = 0xf;
        /// <summary>D30: the reference policy's switches (its field defaults): the D28 capabilities folded in; not in it: CropDemand (4),
        /// GrowFrame (5), StoreVisible (9), ChainOdds (15, an experimental alternative), PartialTake (18, superseded by the motor's
        /// carry-sized TAKE), DepositFood (22).</summary>
        public const int ReferenceMask = 0x3b7dcf;

        /// <summary>D30 (R160): the legacy planner, as the default before D30 (byte-identical to dc439fc): <c>--policy legacy</c>.</summary>
        public void UseLegacy() { Reference = false; P3Mask = LegacyMask; }

        /// <summary>D30: recipe routes set aside after their input could not be come by (counter).</summary>
        public long RoutesSetAside;
        /// <summary>D30: Make candidates raised to the urgency of a need they relieve that had no plannable means (counter).</summary>
        public long NeedMakes;

        /// <summary>The <see cref="HeuristicMind.MakeGaveUp"/> key of a recipe route (above every ware id and below no building key).</summary>
        private static int RouteKey(RecipeDef r) => (1 << 24) + r.Id;

        private bool RouteBlocked(RecipeDef r) => Reference && r != null && _m.MakeGaveUp.TryGetValue(RouteKey(r), out long until) && until > _p.Tick;

        /// <summary>
        /// D30: a frame failed at stack index <paramref name="top"/>. The nearest Make frame below it whose recipe was chosen and on whose
        /// bench nothing lies yet sets that recipe aside (for <see cref="MakeGiveUpTicks"/> plus patience) and chooses again; the frames
        /// above it are dropped. False: no such frame (the goal fails as before).
        /// </summary>
        private bool SetRouteAside(int top)
        {
            if (!Reference) return false;
            var m = _m;
            for (int i = top - 1; i >= 0; i--)
            {
                var p = m.Stack[i];
                if (p.Kind != HFrameKind.Make || p.Recipe == null) continue;
                if (p.Fed0 + p.Fed1 + p.Fed2 + p.Fed3 != 0 || p.Worked) return false;
                m.MakeGaveUp[RouteKey(p.Recipe)] = _p.Tick + MakeGiveUpTicks + m.P.Patience;
                m.Stack.RemoveRange(i + 1, m.Stack.Count - i - 1);
                p.Recipe = null; p.Building = 0; p.Design = 0;
                m.Stack[i] = p;
                RoutesSetAside++;
                return true;
            }
            return false;
        }

        /// <summary>D30: the ware occurs in the world other than as a recipe's output (foraged, collected, drawn, or a building collects it):
        /// worth searching for when no source is known. A ware made only by recipes is not.</summary>
        private bool Searchable(Ware w)
        {
            foreach (var pr in Means.Producers(w)) if (pr.Effect != EffectKind.RecipeWork) return true;
            foreach (var d in Means.Designs) if (d.Collects == w) return true;
            return false;
        }

        /// <summary>D30: does eating or using the ware relieve the need channel (a Self row of the channel with the ware as its source)?</summary>
        private bool Relieves(Ware w, int channel)
        {
            foreach (var nm in Means.ByNeed[channel]) if (nm.Kind == TargetKind.Self && nm.Source == w) return true;
            return false;
        }

        /// <summary>
        /// D30: a need candidate at <paramref name="i"/> could not be planned: every later Make candidate of a ware that relieves the need
        /// takes the need's score (making it is now the means of the need), and the later candidates are ranked again.
        /// </summary>
        private void NeedToMake(int i)
        {
            var c = _cands[i];
            if (!Reference || c.Goal != HGoal.Relieve) return;
            bool any = false;
            for (int j = i + 1; j < _cands.Count; j++)
            {
                var x = _cands[j];
                if (x.Goal != HGoal.Make || x.Score >= c.Score || !Relieves((Ware)x.Arg, c.Arg)) continue;
                x.Score = c.Score; _cands[j] = x; any = true; NeedMakes++;
            }
            if (any) _cands.Sort(i + 1, _cands.Count - i - 1, CandOrder.Instance);
        }

        private sealed class CandOrder : System.Collections.Generic.IComparer<Cand>
        {
            public static readonly CandOrder Instance = new CandOrder();
            public int Compare(Cand a, Cand b) => a.Score != b.Score ? b.Score.CompareTo(a.Score) : a.Goal != b.Goal ? a.Goal.CompareTo(b.Goal) : a.Arg.CompareTo(b.Arg);
        }
    }
}
