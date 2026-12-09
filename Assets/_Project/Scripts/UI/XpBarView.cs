using ScrapSwarm.Core;
using TMPro;
using UnityEngine;

namespace ScrapSwarm.UI
{
    /// <summary>HUD XP bar and level number. Listens to GameEvents, like the health bar.</summary>
    public class XpBarView : MonoBehaviour
    {
        [SerializeField] private RectTransform fill;
        [SerializeField] private TMP_Text levelLabel;

        private int shownLevel = -1;

        private void OnEnable() => GameEvents.OnXpChanged += Show;

        private void OnDisable() => GameEvents.OnXpChanged -= Show;

        private void Show(int xp, int xpToNext, int level)
        {
            float fraction = xpToNext > 0 ? Mathf.Clamp01(xp / (float)xpToNext) : 0f;
            fill.localScale = new Vector3(fraction, 1f, 1f);

            // Only rebuild the string when the level changes: XP changes on every pickup.
            if (level != shownLevel)
            {
                shownLevel = level;
                levelLabel.text = "Lv " + level;
            }
        }
    }
}
