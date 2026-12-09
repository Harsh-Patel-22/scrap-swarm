using System;
using ScrapSwarm.Core;
using ScrapSwarm.Save;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// Music and SFX volume, vibration (Android) and the FPS counter. The same panel is used from the main menu
    /// and the pause menu. Changes apply at once (OnSettingsChanged); the file is written when the panel closes,
    /// rather than on every slider step.
    /// </summary>
    public class SettingsScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Toggle vibrationToggle;
        [SerializeField] private Toggle fpsToggle;
        [SerializeField] private GameObject vibrationRow;
        [SerializeField] private Button backButton;

        private Action onClosed;

        public bool IsOpen => panel.activeSelf;

        private static SettingsData Settings => Services.Save.Data.settings;

        private void Awake()
        {
            musicSlider.onValueChanged.AddListener(value => Change(() => Settings.musicVolume = value));
            sfxSlider.onValueChanged.AddListener(value => Change(() => Settings.sfxVolume = value));
            vibrationToggle.onValueChanged.AddListener(on => Change(() => Settings.vibration = on));
            fpsToggle.onValueChanged.AddListener(on => Change(() => Settings.showFps = on));
            backButton.onClick.AddListener(Close);

            // Only phones vibrate. Kept visible in the Editor so it can be tested.
            vibrationRow.SetActive(Application.platform == RuntimePlatform.Android || Application.isEditor);
            panel.SetActive(false);
        }

        public void Open(Action closed)
        {
            onClosed = closed;
            panel.SetActive(true);

            // WithoutNotify: showing the saved values must not count as a change.
            musicSlider.SetValueWithoutNotify(Settings.musicVolume);
            sfxSlider.SetValueWithoutNotify(Settings.sfxVolume);
            vibrationToggle.SetIsOnWithoutNotify(Settings.vibration);
            fpsToggle.SetIsOnWithoutNotify(Settings.showFps);

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(musicSlider.gameObject);
            }
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            Services.Save.Save();
            panel.SetActive(false);
            onClosed?.Invoke();
        }

        private static void Change(Action apply)
        {
            apply();
            GameEvents.RaiseSettingsChanged(Settings);
        }
    }
}
