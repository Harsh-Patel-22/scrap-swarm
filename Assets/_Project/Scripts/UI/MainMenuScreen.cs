using ScrapSwarm.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// A minimal main menu (Play and Quit) so the end screen's "Menu" button leads somewhere.
    /// M5 adds Shop, Settings and Stats.
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] private Button playButton;
        [SerializeField] private Button quitButton;

        private void Awake()
        {
            playButton.onClick.AddListener(() => SceneManager.LoadScene(SceneNames.Game));
            quitButton.onClick.AddListener(Application.Quit);

            // A browser tab can't be quit from inside the page, so the button is hidden on the Web build (spec 5).
            quitButton.gameObject.SetActive(Application.platform != RuntimePlatform.WebGLPlayer);
        }

        private void Start()
        {
            Time.timeScale = 1f; // a run that ended on a frozen screen must not leave the menu frozen

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(playButton.gameObject);
            }
        }
    }
}
