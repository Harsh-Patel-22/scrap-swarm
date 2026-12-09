using ScrapSwarm.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// The main menu: Play, Shop, Settings, Stats and Quit (hidden on Web), plus the coin balance.
    /// Each sub-screen opens over the menu and calls back when closed, so focus returns to the button that opened it.
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] private Button playButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button statsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private TMP_Text coinsLabel;
        [SerializeField] private ShopScreen shop;
        [SerializeField] private SettingsScreen settings;
        [SerializeField] private StatsScreen stats;

        private void Awake()
        {
            playButton.onClick.AddListener(() => SceneManager.LoadScene(SceneNames.Game));
            shopButton.onClick.AddListener(() => shop.Open(() => Return(shopButton)));
            settingsButton.onClick.AddListener(() => settings.Open(() => Return(settingsButton)));
            statsButton.onClick.AddListener(() => stats.Open(() => Return(statsButton)));
            quitButton.onClick.AddListener(Application.Quit);

            // A browser tab can't be quit from inside the page, so the button is hidden on the Web build (spec 5).
            quitButton.gameObject.SetActive(Application.platform != RuntimePlatform.WebGLPlayer);
        }

        private void Start()
        {
            Time.timeScale = 1f; // a run that ended on a frozen screen must not leave the menu frozen
            Return(playButton);
        }

        /// <summary>Back on the menu: refresh the balance (the shop may have spent coins) and focus a button.</summary>
        private void Return(Button focus)
        {
            coinsLabel.text = Services.Save.Data.coins + " coins";

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(focus.gameObject);
            }
        }
    }
}
