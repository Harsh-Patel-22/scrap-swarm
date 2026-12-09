using ScrapSwarm.Core;
using ScrapSwarm.Save;
using TMPro;
using UnityEngine;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// The optional FPS counter (Settings → Show FPS). Averages over half a second of real time, so the number
    /// is readable, and writes it without allocating.
    /// </summary>
    public class FpsCounterView : MonoBehaviour
    {
        private const float SampleTime = 0.5f;

        [SerializeField] private TMP_Text label;

        private readonly NumberText text = new NumberText(" FPS");
        private float elapsed;
        private int frames;

        private void OnEnable() => GameEvents.OnSettingsChanged += Apply;

        private void OnDisable() => GameEvents.OnSettingsChanged -= Apply;

        private void Start() => Apply(Services.Save.Data.settings);

        private void Apply(SettingsData settings)
        {
            label.enabled = settings.showFps;
        }

        private void Update()
        {
            if (!label.enabled)
            {
                return;
            }

            // Unscaled: the counter keeps measuring on frozen screens (pause, level-up).
            elapsed += Time.unscaledDeltaTime;
            frames++;
            if (elapsed < SampleTime)
            {
                return;
            }

            text.Write(label, Mathf.RoundToInt(frames / elapsed));
            elapsed = 0f;
            frames = 0;
        }
    }
}
