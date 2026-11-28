using God.Sim.Unified;
using UnityEngine;

namespace God.Game
{
    /// <summary>
    /// UN9 (R86): the visible label of a unified game whose people run without a trained brain ("UNTRAINED", or "FALLBACK"), drawn at
    /// the top of the screen for as long as <see cref="UnifiedHost.BrainLabel"/> names one. View only: it reads the tuning, never writes.
    /// The unified game itself is started by <see cref="GodBootstrap.StartUnified"/> (menu) or <c>-godunified</c> (command line).
    /// </summary>
    public sealed class UnifiedBadge : MonoBehaviour
    {
        private GodBootstrap _boot;
        private GUIStyle _style;

        /// <summary>The label showing now (null: none), for tests.</summary>
        public string Label => _boot == null || _boot.Sim == null ? null : UnifiedHost.BrainLabel(_boot.Sim.State);

        public static UnifiedBadge Attach(GodBootstrap boot)
        {
            var b = boot.gameObject.AddComponent<UnifiedBadge>();
            b._boot = boot;
            return b;
        }

        private void OnGUI()
        {
            string label = Label;
            if (label == null) return;
            if (_style == null) _style = new GUIStyle(GUI.skin.box) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            string text = label + "  people act without a trained brain";
            var size = _style.CalcSize(new GUIContent(text));
            GUI.Box(new Rect((Screen.width - size.x - 16f) * 0.5f, 6f, size.x + 16f, size.y + 6f), text, _style);
        }
    }
}
