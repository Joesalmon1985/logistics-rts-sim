using System;
using System.Collections.Generic;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN9 (contracts 23.3, 23.15; UN9 spec 5): what a unified game must never run, as data the guards and the hosts read. The legacy
    /// systems below are installed only by a legacy game (<c>GodSim.InstallModules</c>, UN0) or attached only by a legacy host
    /// (<c>SimBuilder.AttachPolicies</c>/<c>AttachAi</c>, UN9); the title events are defined (registry unchanged) and never emitted in a
    /// unified game. This file is the one place under <c>Unified/</c> that names the legacy types (allow-listed by the UN9 static guard).
    /// </summary>
    public static class LegacyIsolation
    {
        /// <summary>Stage 3 (dice, economy and walkers, military, trade, factions: VP and elimination), M4 estates, C1-C3 civ, C6-C7 orgs, and the host-attached faction and institution directors.</summary>
        public static readonly ReadOnlyArray<Type> LegacySystems = new ReadOnlyArray<Type>(
            typeof(DiceSystem), typeof(EconomySystem), typeof(MilitarySystem), typeof(TradeSystem), typeof(FactionSystem),
            typeof(Estate.EstateSystem), typeof(Civ.CivSystem), typeof(Orgs.OrganisationSystem),
            typeof(AiDirector), typeof(Orgs.InstitutionDirector));

        /// <summary>
        /// The title, use-right, theft-classification and estate events (U-P3 runtime) by their stable catalogue codes: 206
        /// <c>OwnershipChanged</c>, 272 use right granted, 274 the C1 classification, 231 <c>EstateTransfer</c>, 144 <c>HutRightGranted</c>.
        /// Never emitted in a unified game. Codes, not types, so nothing here names a legacy event type (the C1 static guard).
        /// </summary>
        public static readonly ReadOnlyArray<int> TitleEventCodes = new ReadOnlyArray<int>(206, 272, 274, 231, 144);

        /// <summary>True for an event of <see cref="TitleEventCodes"/>.</summary>
        public static bool IsTitleEvent(SimEvent e)
        {
            if (e == null || !EventCatalog.TryOf(e.GetType(), out var info)) return false;
            for (int i = 0; i < TitleEventCodes.Count; i++) if (TitleEventCodes[i] == info.Code) return true;
            return false;
        }

        /// <summary>The legacy systems present in a built sim (empty for a correct unified game).</summary>
        public static List<string> LegacySystemsIn(GodSim sim)
        {
            var found = new List<string>();
            foreach (var sys in sim.Systems)
            {
                var t = sys.GetType();
                for (int i = 0; i < LegacySystems.Count; i++) if (LegacySystems[i].IsAssignableFrom(t)) { found.Add(t.Name); break; }
            }
            return found;
        }

        /// <summary>
        /// The temporary mechanisms (audit S16, DEV_LOG "Temporary mechanisms") a unified game must not use, with their state in a
        /// unified game. Removal is the owner's decision (design 13.8); this is the retire list of the UN9 record.
        /// </summary>
        public static readonly ReadOnlyArray<string> RetireList = new ReadOnlyArray<string>(
            "Households.Immigration (off-island arrivals): tuning default 0; a unified game keeps it 0 (UnifiedHost.Tuning)",
            "IPayPoint / Stage 3 HQ stock and start stock: dealt by GodSim.Create, inert (no economy system installed)",
            "Faction AI (AiDirector/AiBrain, AiTrader trade judge): never attached to a unified game (SimBuilder, AiHost)",
            "InstitutionDirector (C6 seats): never attached to a unified game (SimBuilder)",
            "Legacy civilian INpcPolicy (Thinker, instinct tables): not run (UnifiedHooks.PersonTick replaces think/act, UN0)",
            "Hut bed rights (HutRights.Grant/GrantLodger, AddHut rights): no right recorded in a unified game (UN9 gates)",
            "Estates, executors, EstateOut: not installed (UN0); death spills the carry where the body lies",
            "Ownership.Classify, lost property, Property.Claim: Civ not started in a unified game (UN0)");
    }
}
