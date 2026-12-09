using ScrapSwarm.Core;
using ScrapSwarm.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// HUD heat bar: normal colour, warning colour from 75 %, flashing from 90 % and during the overheat lockout.
    /// The label says when a vent is ready, so the player learns the 40-heat threshold without reading a manual.
    /// </summary>
    public class HeatBarView : MonoBehaviour
    {
        private const float WarningFraction = 0.75f;
        private const float FlashFraction = 0.9f;

        private enum LabelState { Heat, VentReady, Overheated }

        [SerializeField] private RectTransform fill;
        [SerializeField] private Image fillImage;
        [SerializeField] private TMP_Text label;

        [SerializeField] private Color normalColor = new Color(0.30f, 0.85f, 1f);
        [SerializeField] private Color warningColor = new Color(1f, 0.62f, 0.15f);
        [SerializeField] private Color dangerColor = new Color(1f, 0.22f, 0.18f);
        [SerializeField] private Color flashColor = Color.white;

        [Tooltip("Seconds per flash on/off cycle.")]
        [SerializeField] private float flashPeriod = 0.2f;

        private LabelState labelState = (LabelState)(-1); // forces the first update to set the text
        private string ventReadyText;

        private void Awake()
        {
            // Name the key on desktop and web; phones have the on-screen Vent button instead.
            ventReadyText = Application.isMobilePlatform ? "VENT READY" : "VENT READY [SPACE]";
        }

        private void OnEnable() => GameEvents.OnHeatChanged += Show;

        private void OnDisable() => GameEvents.OnHeatChanged -= Show;

        private void Show(HeatSnapshot heat)
        {
            fill.localScale = new Vector3(heat.Fraction, 1f, 1f);
            fillImage.color = PickColor(heat);

            LabelState state = heat.Overheated ? LabelState.Overheated
                : heat.CanVent ? LabelState.VentReady
                : LabelState.Heat;

            // Only touch the text when it changes: setting TMP text makes it rebuild its mesh.
            if (state != labelState)
            {
                labelState = state;
                label.text = state == LabelState.Overheated ? "OVERHEATED"
                    : state == LabelState.VentReady ? ventReadyText
                    : "HEAT";
                label.color = state == LabelState.Heat ? normalColor : state == LabelState.VentReady ? warningColor : dangerColor;
            }
        }

        private Color PickColor(HeatSnapshot heat)
        {
            bool flashing = heat.Overheated || heat.Fraction >= FlashFraction;
            if (flashing)
            {
                bool flashOn = Mathf.Repeat(Time.unscaledTime, flashPeriod) < flashPeriod * 0.5f;
                return flashOn ? flashColor : dangerColor;
            }

            return heat.Fraction >= WarningFraction ? warningColor : normalColor;
        }
    }
}
