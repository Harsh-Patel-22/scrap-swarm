using ScrapSwarm.Core;
using ScrapSwarm.Data;
using TMPro;
using UnityEngine;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// The boss's health bar at the top of the screen. Hidden until the boss spawns, hidden again when it dies.
    /// This component's own object stays active (so it keeps receiving events) and switches its content on and off.
    /// </summary>
    public class BossHealthBarView : MonoBehaviour
    {
        // Built once, so a phase change never builds a string.
        private static readonly string[] PhaseNames = { "PHASE 1", "PHASE 2", "PHASE 3", "PHASE 4", "PHASE 5" };

        [SerializeField] private GameObject content;
        [SerializeField] private RectTransform fill;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text phaseLabel;

        private void Awake()
        {
            content.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnBossSpawned += HandleSpawned;
            GameEvents.OnBossHealthChanged += HandleHealthChanged;
            GameEvents.OnBossPhaseChanged += HandlePhaseChanged;
            GameEvents.OnBossDefeated += HandleDefeated;
        }

        private void OnDisable()
        {
            GameEvents.OnBossSpawned -= HandleSpawned;
            GameEvents.OnBossHealthChanged -= HandleHealthChanged;
            GameEvents.OnBossPhaseChanged -= HandlePhaseChanged;
            GameEvents.OnBossDefeated -= HandleDefeated;
        }

        private void HandleSpawned(EnemyData boss)
        {
            content.SetActive(true);
            nameLabel.text = boss.displayName.ToUpperInvariant(); // once per run
        }

        private void HandleHealthChanged(float current, float max)
        {
            float fraction = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            fill.localScale = new Vector3(fraction, 1f, 1f);
        }

        private void HandlePhaseChanged(int phase)
        {
            int index = Mathf.Clamp(phase - 1, 0, PhaseNames.Length - 1);
            phaseLabel.text = PhaseNames[index];
        }

        private void HandleDefeated()
        {
            content.SetActive(false);
        }
    }
}
