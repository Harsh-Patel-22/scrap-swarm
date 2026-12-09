using ScrapSwarm.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Screen shake and phone vibration for the big moments (spec 7): player hit, vent, mine blasts, boss attacks,
    /// boss phase changes and the boss's death. It only listens to gameplay events, so no gameplay code knows
    /// about the camera.
    /// The shake is a Cinemachine impulse: the follow camera's Impulse Listener adds it on top of the follow
    /// movement, so shaking never fights the camera's position.
    /// </summary>
    [RequireComponent(typeof(CinemachineImpulseSource))]
    public class ImpactFeedback : MonoBehaviour
    {
        // Strengths are roughly how far the camera kicks, in world units. The view is 14 units tall, so these stay small.
        [Header("Screen shake")]
        [SerializeField] private float playerHit = 0.18f;
        [Tooltip("Shake for a vent at the minimum heat (40).")]
        [SerializeField] private float smallVent = 0.12f;
        [Tooltip("Shake for a vent at full heat (100). Bigger risk, bigger blast, bigger shake.")]
        [SerializeField] private float fullVent = 0.4f;
        [SerializeField] private float mineBlast = 0.06f;
        [SerializeField] private float bossBurst = 0.1f;
        [SerializeField] private float bossSummon = 0.15f;
        [SerializeField] private float bossCharge = 0.25f;
        [SerializeField] private float bossPhaseChange = 0.4f;
        [SerializeField] private float bossDeath = 0.7f;

        [Header("Haptics (Android)")]
        [SerializeField] private int hitVibrationMs = 40;

        private CinemachineImpulseSource impulse;

        private void Awake()
        {
            impulse = GetComponent<CinemachineImpulseSource>();

            // Shakes run on real time. On game time, the boss-death shake would crawl through the Victory slow motion
            // and then freeze half-way when the game stops, leaving the camera off-centre behind the end screen.
            CinemachineImpulseManager.Instance.IgnoreTimeScale = true;
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerDamaged += HandlePlayerDamaged;
            GameEvents.OnVented += HandleVented;
            GameEvents.OnMineExploded += HandleMineExploded;
            GameEvents.OnBossAttack += HandleBossAttack;
            GameEvents.OnBossPhaseChanged += HandleBossPhaseChanged;
            GameEvents.OnBossDefeated += HandleBossDefeated;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerDamaged -= HandlePlayerDamaged;
            GameEvents.OnVented -= HandleVented;
            GameEvents.OnMineExploded -= HandleMineExploded;
            GameEvents.OnBossAttack -= HandleBossAttack;
            GameEvents.OnBossPhaseChanged -= HandleBossPhaseChanged;
            GameEvents.OnBossDefeated -= HandleBossDefeated;
        }

        private void HandlePlayerDamaged(float amount)
        {
            Shake(playerHit);
            Haptics.Pulse(hitVibrationMs);
        }

        private void HandleVented(float heat)
        {
            float t = Mathf.InverseLerp(HeatModel.VentMinHeat, HeatModel.MaxHeat, heat);
            Shake(Mathf.Lerp(smallVent, fullVent, t));
        }

        private void HandleMineExploded(Vector2 position) => Shake(mineBlast);

        private void HandleBossAttack(TitanAttack attack)
        {
            switch (attack)
            {
                case TitanAttack.RadialBurst:
                    Shake(bossBurst);
                    break;
                case TitanAttack.SummonDrones:
                    Shake(bossSummon);
                    break;
                case TitanAttack.Charge:
                    Shake(bossCharge);
                    break;
            }
        }

        private void HandleBossPhaseChanged(int phase)
        {
            // Phase 1 is announced when the boss spawns; only real changes shake.
            if (phase > 1)
            {
                Shake(bossPhaseChange);
            }
        }

        private void HandleBossDefeated() => Shake(bossDeath);

        private void Shake(float strength)
        {
            // A random direction each time, so repeated hits don't all kick the camera the same way.
            float angle = Random.value * Mathf.PI * 2f;
            impulse.GenerateImpulseWithVelocity(new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * strength);
        }
    }
}
