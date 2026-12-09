using System;
using ScrapSwarm.Core;
using ScrapSwarm.Save;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>Lifetime stats from the save: runs, wins, best time and total kills.</summary>
    public class StatsScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text body;
        [SerializeField] private Button backButton;

        private Action onClosed;

        private void Awake()
        {
            backButton.onClick.AddListener(Close);
            panel.SetActive(false);
        }

        public void Open(Action closed)
        {
            onClosed = closed;
            panel.SetActive(true);

            StatsData stats = Services.Save.Data.stats;
            body.text =
                "Runs   " + stats.runs + "\n" +
                "Wins   " + stats.wins + "\n" +
                "Best time   " + (stats.bestTime / 60) + ":" + (stats.bestTime % 60).ToString("00") + "\n" +
                "Total kills   " + stats.totalKills;

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(backButton.gameObject);
            }
        }

        public void Close()
        {
            panel.SetActive(false);
            onClosed?.Invoke();
        }
    }
}
