using ScrapSwarm.Core;
using UnityEngine;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// HUD health bar. Listens to GameEvents, so it knows nothing about the player object.
    /// The fill's pivot is on its left edge, so scaling X from 0 to 1 empties and fills it from the right.
    /// </summary>
    public class HealthBarView : MonoBehaviour
    {
        [SerializeField] private RectTransform fill;

        private void OnEnable() => GameEvents.OnPlayerHealthChanged += Show;

        private void OnDisable() => GameEvents.OnPlayerHealthChanged -= Show;

        private void Show(float current, float max)
        {
            float fraction = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            fill.localScale = new Vector3(fraction, 1f, 1f);
        }
    }
}
