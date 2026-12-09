using System;
using ScrapSwarm.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// The Victory / Game Over panel: result, time survived, level, kills and coins earned, with Retry and Menu,
    /// and "Double coins (ad)" when the run earned coins and an ad is ready.
    /// </summary>
    public class RunEndScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text stats;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button doubleCoinsButton;
        [SerializeField] private Color victoryColor = new Color(0.45f, 1f, 0.55f);
        [SerializeField] private Color defeatColor = new Color(1f, 0.4f, 0.35f);

        private Action onRetry;
        private Action onMenu;
        private Action onDoubleCoins;
        private RunSummary summary;

        private void Awake()
        {
            retryButton.onClick.AddListener(() => onRetry?.Invoke());
            menuButton.onClick.AddListener(() => onMenu?.Invoke());
            doubleCoinsButton.onClick.AddListener(HandleDoubleCoins);
            panel.SetActive(false);
        }

        public void Bind(Action retry, Action menu, Action doubleCoins)
        {
            onRetry = retry;
            onMenu = menu;
            onDoubleCoins = doubleCoins;
        }

        public void Show(RunSummary run, bool offerDoubleCoins)
        {
            summary = run;
            panel.SetActive(true);

            title.text = run.Victory ? "VICTORY" : "DEFEAT";
            title.color = run.Victory ? victoryColor : defeatColor;

            ShowStats(run.CoinsEarned, false);
            SetDoubleCoinsOffered(offerDoubleCoins);
            Select(offerDoubleCoins ? doubleCoinsButton.gameObject : retryButton.gameObject);
        }

        /// <summary>Shows or hides the "Double coins (ad)" button, for example again after an ad that failed.</summary>
        public void SetDoubleCoinsOffered(bool offered) => doubleCoinsButton.gameObject.SetActive(offered);

        /// <summary>The ad was watched: the coin line shows the doubled amount, and the button is gone for good.</summary>
        public void ShowCoinsDoubled()
        {
            ShowStats(summary.CoinsEarned * 2, true);
            SetDoubleCoinsOffered(false);
            Select(retryButton.gameObject);
        }

        // String building is fine here: it runs once or twice, at the end of the run.
        private void ShowStats(int coins, bool doubled)
        {
            stats.text =
                "Time survived   " + (summary.TimeSeconds / 60) + ":" + (summary.TimeSeconds % 60).ToString("00") + "\n" +
                "Level   " + summary.Level + "\n" +
                "Kills   " + summary.Kills + "\n" +
                "Coins earned   +" + coins + (doubled ? "  (doubled)" : "");
        }

        private void HandleDoubleCoins()
        {
            // Hidden at once, so a second click can't start a second ad. GameFlow shows it again if the ad fails.
            SetDoubleCoinsOffered(false);
            Select(null);
            onDoubleCoins?.Invoke();
        }

        private static void Select(GameObject target)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(target);
            }
        }
    }
}
