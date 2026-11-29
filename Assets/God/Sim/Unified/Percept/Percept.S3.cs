using God.Sim.Population;

namespace God.Sim.Unified
{
    public partial struct Percept
    {
        /// <summary>
        /// S3: what one person sees of another (visible body facts, as the legacy percept's stage and displays were): its life stage, sex,
        /// whether it is an infant, whether an infant cries (hunger or cold at or above <see cref="CryFrom"/>), and the observer's own kin
        /// belief about it (from its own birth and raising cues; never the pedigree).
        /// </summary>
        public static int LookOf(GodState s, Npc observer, Npc other)
        {
            int look = other.Stage == LifeStage.Child ? 2 : other.Stage == LifeStage.Elder ? 3 : 1;
            if (God.Sim.Population.Households.Reproduction.CanCarry(other)) look |= Look.Female; // visible, as the conception rule asks it
            if (UnifiedLife.Helpless(s, other))
            {
                look |= Look.Infant;
                if (other.DriveOf(Learning.Drive.Hunger) >= CryFrom || other.DriveOf(Learning.Drive.Cold) >= CryFrom) look |= Look.Crying;
                // S7 (R100): an infant also cries from thirst (its food is its drink, so a carer's feed answers it)
                else if (Unified.NeedActive(s, NeedChannel.Thirst) && Needs.Pressure(s, other.Id, NeedChannel.Thirst) >= CryFrom) look |= Look.Crying;
            }
            var role = KinData.RoleOf(observer.Mind, other.Id);
            if (role != KinRole.None && role != KinRole.Partner) look |= Look.Kin;
            if (role == KinRole.Son || role == KinRole.Daughter || role == KinRole.FosterChild || role == KinRole.StepChild) look |= Look.MyChild;
            return look;
        }

        /// <summary>An infant cries from this hunger or cold (permille).</summary>
        public const int CryFrom = 300;
    }
}
