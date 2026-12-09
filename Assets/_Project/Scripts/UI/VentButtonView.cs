using ScrapSwarm.Core;
using ScrapSwarm.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// Dims the touch Vent button while a vent isn't possible. The press itself is handled by an
    /// OnScreenButton on the same object, which acts as the gamepad's South button (bound to Vent).
    /// </summary>
    public class VentButtonView : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private Color readyColor = new Color(1f, 0.62f, 0.15f, 0.9f);
        [SerializeField] private Color notReadyColor = new Color(1f, 1f, 1f, 0.25f);

        private int shownState = -1; // -1 = nothing shown yet, 0 = not ready, 1 = ready

        private void OnEnable() => GameEvents.OnHeatChanged += Show;

        private void OnDisable() => GameEvents.OnHeatChanged -= Show;

        private void Show(HeatSnapshot heat)
        {
            int state = heat.CanVent ? 1 : 0;
            if (state == shownState)
            {
                return;
            }

            shownState = state;
            image.color = heat.CanVent ? readyColor : notReadyColor;
        }
    }
}
