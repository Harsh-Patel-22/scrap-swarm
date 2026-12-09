using ScrapSwarm.Core;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// The pulsing "TITAN APPROACHING" banner, shown for the few seconds between the warning and the boss's arrival.
    /// This component's own object stays active and switches its content on and off.
    /// </summary>
    public class BossWarningView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup content;

        [Tooltip("Pulses per second.")]
        [SerializeField] private float pulseRate = 2.5f;

        private float timeLeft;

        private void Awake()
        {
            content.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnBossIncoming += HandleIncoming;
            GameEvents.OnBossSpawned += HandleSpawned;
        }

        private void OnDisable()
        {
            GameEvents.OnBossIncoming -= HandleIncoming;
            GameEvents.OnBossSpawned -= HandleSpawned;
        }

        private void HandleIncoming(float seconds)
        {
            timeLeft = seconds;
            content.gameObject.SetActive(true);
        }

        private void HandleSpawned(EnemyData boss) => content.gameObject.SetActive(false);

        private void Update()
        {
            if (!content.gameObject.activeSelf)
            {
                return;
            }

            // Game time, so the banner holds while the game is paused. The boss's arrival normally hides it first.
            timeLeft -= Time.deltaTime;
            if (timeLeft <= -0.5f)
            {
                content.gameObject.SetActive(false);
                return;
            }

            // Pulse between 40 % and 100 % opacity.
            float wave = 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * pulseRate * Mathf.PI * 2f);
            content.alpha = Mathf.Lerp(0.4f, 1f, wave);
        }
    }
}
