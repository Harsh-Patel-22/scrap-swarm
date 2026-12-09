using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// The pause button (top right) and the pause panel (Resume, Settings, Quit to menu). It reports Resume and Quit
    /// to the GameFlow, which decides what they do and when the button is shown; Settings it opens itself.
    /// </summary>
    public class PauseScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private SettingsScreen settings;

        private Action onPause;
        private Action onResume;
        private Action onQuit;

        private void Awake()
        {
            pauseButton.onClick.AddListener(HandlePause);
            resumeButton.onClick.AddListener(() => onResume?.Invoke());
            quitButton.onClick.AddListener(() => onQuit?.Invoke());
            settingsButton.onClick.AddListener(() => settings.Open(() => Select(settingsButton.gameObject)));
            panel.SetActive(false);
            pauseButton.gameObject.SetActive(false);
        }

        /// <summary>Called once by the GameFlow to receive the clicks.</summary>
        public void Bind(Action pause, Action resume, Action quit)
        {
            onPause = pause;
            onResume = resume;
            onQuit = quit;
        }

        public void SetPauseButtonVisible(bool visible) => pauseButton.gameObject.SetActive(visible);

        public void Show()
        {
            panel.SetActive(true);
            Select(resumeButton.gameObject); // so keyboard and gamepad work without a mouse
        }

        public void Hide()
        {
            settings.Close();
            panel.SetActive(false);
            Select(null);
        }

        /// <summary>Closes the Settings panel if it's open. Lets Escape mean "back" before it means "resume".</summary>
        public bool TryCloseSettings()
        {
            if (!settings.IsOpen)
            {
                return false;
            }

            settings.Close();
            return true;
        }

        private void HandlePause()
        {
            // A clicked button stays selected, and Space / gamepad South (Vent) would then "click" it again.
            Select(null);
            onPause?.Invoke();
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
