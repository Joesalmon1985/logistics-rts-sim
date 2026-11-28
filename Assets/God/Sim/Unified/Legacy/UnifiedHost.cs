using System;
using God.Sim.Divinity;

namespace God.Sim.Unified
{
    /// <summary>
    /// UN9 (contracts 23.15, UN9 spec 5.1, 5.8; LEAD_RULINGS R79, R86): the one recipe of the unified god-only game that both hosts use
    /// (the Unity player's <c>UnifiedBootstrap</c> and the runner's <c>unif_un9</c> scenario equal it, a test checks), the setup checks
    /// that keep Stage 3 and unified games apart, and the brain label the player must see. A unified game is a sandbox: no human
    /// faction seat, no victory points, no elimination, no faction AI; the player is a god (<c>HumanGod = GodOf(F0)</c>).
    /// </summary>
    public static class UnifiedHost
    {
        /// <summary>
        /// Founders per tribe while the legacy founder generator places them (until UN5's start replaces it): the D9 start's 7 adults
        /// and 5 children (<c>Unification.Start</c>). A UN9 default, recorded.
        /// </summary>
        public const int NpcsPerTribe = 12;

        /// <summary>The unified game's setup: six tribes, no human faction, god-only, sandbox victory only, a population.</summary>
        public static GameSetup Setup(ulong seed) => new GameSetup(seed, GameSetup.NoHuman)
        {
            Population = true, StartNpcsPerFaction = NpcsPerTribe, Victory = VictorySpec.SandboxOnly(), Control = PlayerControl.GodOnly,
            HumanGod = DivinityIds.GodOf(Faction.F0),
        };

        /// <summary>The unified game's tuning: divinity on (the god-only seat needs it) and the unified switch; nothing else changes.</summary>
        public static SimTuning Tuning(DivinityMode mode = DivinityMode.Standard)
        {
            var t = new SimTuning();
            t.Divinity.Enabled = 1; t.Divinity.Mode = mode;
            t.Unification.Enabled = 1;
            return t;
        }

        /// <summary>
        /// Why <paramref name="setup"/> cannot be a unified game (null when it can): a Stage 3 setup is refused with a clear message
        /// (a human faction seat, victory points or last-standing elimination, no population).
        /// </summary>
        public static string Refusal(GameSetup setup)
        {
            if (setup == null) return "no setup";
            if (!setup.Population) return "A unified game needs a population (setup.population = true).";
            if (setup.HasHuman) return "A unified game has no human faction seat (Stage 3 setup): use human = -1; the player is a god.";
            if (setup.Victory != null)
                foreach (var v in setup.Victory)
                    if (v != null && v.Kind != VictoryKind.Sandbox)
                        return "A unified game is a sandbox (R79): no victory points and no elimination (victory " + v + " is a Stage 3 setup).";
            return null;
        }

        /// <summary>Throws <see cref="ArgumentException"/> with <see cref="Refusal"/> when a unified tuning meets a Stage 3 setup.</summary>
        public static void CheckSetup(GameSetup setup, SimTuning tuning)
        {
            if (!Unified.Requested(tuning)) return;
            string why = Refusal(setup);
            if (why != null) throw new ArgumentException(why, nameof(setup));
        }

        /// <summary>
        /// Why a loaded state may not continue in the mode the caller expects (null when it may): a unified save is never loaded as a
        /// legacy game and a legacy save never as a unified one (UN9 spec 11).
        /// </summary>
        public static string LoadRefusal(GodState loaded, bool expectUnified)
        {
            bool unified = Unified.On(loaded);
            if (unified == expectUnified) return null;
            return unified ? "This save is a unified game (Living island): it cannot be loaded as a Stage 3 game."
                           : "This save is a Stage 3 or legacy game: it cannot be loaded as a unified game.";
        }

        /// <summary>
        /// R86: the label a unified game shows while its people run without a trained brain: "UNTRAINED" (<c>Brain.Kind</c> 0) or
        /// "FALLBACK" (2); null for a trained brain or a legacy game.
        /// </summary>
        public static string BrainLabel(GodState s)
        {
            if (!Unified.On(s)) return null;
            int k = s.Tuning.Unification.Brain.Kind;
            return k == BrainKind.Trained ? null : k == BrainKind.Fallback ? "FALLBACK" : "UNTRAINED";
        }

        /// <summary>
        /// The player's construction of a unified game, as <c>GodBootstrap</c> runs it: <see cref="SimBuilder.Create"/> without AI, then
        /// <c>StartAi</c>'s two steps (the faction AI, which attaches nothing to a unified game, and the god director).
        /// </summary>
        public static BuiltSim BuildAsPlayer(GameSetup setup, SimTuning tuning)
        {
            var b = SimBuilder.Create(setup, tuning, attachAi: false);
            b.Director = SimBuilder.AttachAi(b.Sim);
            b.Gods = SimBuilder.AttachGods(b.Sim);
            return b;
        }
    }
}
