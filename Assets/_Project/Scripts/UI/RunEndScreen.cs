using System;
using ScrapSwarm.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// The Victory / Game Over panel: result, time survived, level, kills and coins earned, with Retry and Menu.
    /// The "Double coins (ad)" button joins in M7.
    /// </summary>
    public class RunEndScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text stats;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private Color victoryColor = new Color(0.45f, 1f, 0.55f);
        [SerializeField] private Color defeatColor = new Color(1f, 0.4f, 0.35f);

        private Action onRetry;
        private Action onMenu;

        private void Awake()
        {
            retryButton.onClick.AddListener(() => onRetry?.Invoke());
            menuButton.onClick.AddListener(() => onMenu?.Invoke());
            panel.SetActive(false);
        }

        public void Bind(Action retry, Action menu)
        {
            onRetry = retry;
            onMenu = menu;
        }

        // String building is fine here: it runs once, at the end of the run.
        public void Show(RunSummary summary)
        {
            panel.SetActive(true);

            title.text = summary.Victory ? "VICTORY" : "DEFEAT";
            title.color = summary.Victory ? victoryColor : defeatColor;

            stats.text =
                "Time survived   " + (summary.TimeSeconds / 60) + ":" + (summary.TimeSeconds % 60).ToString("00") + "\n" +
                "Level   " + summary.Level + "\n" +
                "Kills   " + summary.Kills + "\n" +
                "Coins earned   +" + summary.CoinsEarned;

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(retryButton.gameObject);
            }
        }
    }
}
