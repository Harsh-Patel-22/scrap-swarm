using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// The pause button (top right) and the pause panel. It only reports clicks; the GameFlow decides what they do
    /// and when the button is shown. Settings joins the panel in M5.
    /// </summary>
    public class PauseScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button quitButton;

        private Action onPause;
        private Action onResume;
        private Action onQuit;

        private void Awake()
        {
            pauseButton.onClick.AddListener(HandlePause);
            resumeButton.onClick.AddListener(() => onResume?.Invoke());
            quitButton.onClick.AddListener(() => onQuit?.Invoke());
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
            panel.SetActive(false);
            Select(null);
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
