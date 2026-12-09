using ScrapSwarm.Core;
using ScrapSwarm.Data;
using ScrapSwarm.Gameplay;
using UnityEngine;

namespace ScrapSwarm.Audio
{
    /// <summary>
    /// The run's sounds. It only listens to gameplay events and asks the AudioService to play, so no gameplay
    /// code knows about audio. Weapon shots use each weapon's own sound (WeaponData.fireSound).
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        [Header("Combat")]
        [SerializeField] private SoundEffect enemyHit;
        [SerializeField] private SoundEffect explosion;
        [SerializeField] private SoundEffect bigExplosion;

        [Tooltip("Enemies with an explosion this big or bigger (the Titan) use the big explosion.")]
        [SerializeField] private float bigExplosionSize = 3f;

        [SerializeField] private SoundEffect playerHit;
        [SerializeField] private SoundEffect scrap;

        [Header("Heat")]
        [SerializeField] private SoundEffect vent;
        [SerializeField] private SoundEffect overheat;

        [Header("Boss")]
        [SerializeField] private SoundEffect bossBurst;
        [SerializeField] private SoundEffect bossSummon;
        [SerializeField] private SoundEffect bossCharge;
        [SerializeField] private SoundEffect bossPhase;

        [Header("Stings (music volume)")]
        [SerializeField] private AudioClip levelUpSting;
        [SerializeField] private AudioClip bossWarningSting;
        [SerializeField] private AudioClip victorySting;
        [SerializeField] private AudioClip defeatSting;

        [Tooltip("Stings sit under the sound effects: they mark a moment without taking over.")]
        [SerializeField, Range(0f, 1f)] private float stingVolume = 0.5f;

        private AudioService audioService;

        private void Awake()
        {
            audioService = Services.Audio;
        }

        private void OnEnable()
        {
            GameEvents.OnWeaponFired += HandleWeaponFired;
            GameEvents.OnEnemyHit += HandleEnemyHit;
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
            GameEvents.OnMineExploded += HandleMineExploded;
            GameEvents.OnPlayerDamaged += HandlePlayerDamaged;
            GameEvents.OnPlayerDied += HandlePlayerDied;
            GameEvents.OnScrapCollected += HandleScrapCollected;
            GameEvents.OnLevelUp += HandleLevelUp;
            GameEvents.OnVented += HandleVented;
            GameEvents.OnOverheated += HandleOverheated;
            GameEvents.OnBossIncoming += HandleBossIncoming;
            GameEvents.OnBossAttack += HandleBossAttack;
            GameEvents.OnBossPhaseChanged += HandleBossPhaseChanged;
            GameEvents.OnRunEnded += HandleRunEnded;
        }

        private void OnDisable()
        {
            GameEvents.OnWeaponFired -= HandleWeaponFired;
            GameEvents.OnEnemyHit -= HandleEnemyHit;
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
            GameEvents.OnMineExploded -= HandleMineExploded;
            GameEvents.OnPlayerDamaged -= HandlePlayerDamaged;
            GameEvents.OnPlayerDied -= HandlePlayerDied;
            GameEvents.OnScrapCollected -= HandleScrapCollected;
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnVented -= HandleVented;
            GameEvents.OnOverheated -= HandleOverheated;
            GameEvents.OnBossIncoming -= HandleBossIncoming;
            GameEvents.OnBossAttack -= HandleBossAttack;
            GameEvents.OnBossPhaseChanged -= HandleBossPhaseChanged;
            GameEvents.OnRunEnded -= HandleRunEnded;
        }

        private void HandleWeaponFired(WeaponData weapon, Vector2 muzzle, Vector2 direction) => audioService.Play(weapon.fireSound);

        private void HandleEnemyHit(Vector2 position, float damage) => audioService.Play(enemyHit);

        private void HandleEnemyKilled(EnemyData enemy, Vector2 position)
        {
            audioService.Play(enemy.explosionSize >= bigExplosionSize ? bigExplosion : explosion);
        }

        private void HandleMineExploded(Vector2 position) => audioService.Play(explosion, 1f, 0.8f); // lower pitch: a heavier boom

        private void HandlePlayerDamaged(float amount) => audioService.Play(playerHit);

        private void HandlePlayerDied() => audioService.Play(bigExplosion);

        private void HandleScrapCollected(int value) => audioService.Play(scrap);

        private void HandleLevelUp(int level) => audioService.PlaySting(levelUpSting, stingVolume);

        private void HandleVented(float heat)
        {
            // A fuller vent sounds deeper and louder, matching its bigger shockwave.
            float t = Mathf.InverseLerp(HeatModel.VentMinHeat, HeatModel.MaxHeat, heat);
            audioService.Play(vent, Mathf.Lerp(0.7f, 1f, t), Mathf.Lerp(1.15f, 0.85f, t));
        }

        private void HandleOverheated() => audioService.Play(overheat);

        private void HandleBossIncoming(float seconds) => audioService.PlaySting(bossWarningSting, stingVolume);

        private void HandleBossAttack(TitanAttack attack)
        {
            switch (attack)
            {
                case TitanAttack.RadialBurst:
                    audioService.Play(bossBurst);
                    break;
                case TitanAttack.SummonDrones:
                    audioService.Play(bossSummon);
                    break;
                case TitanAttack.Charge:
                    audioService.Play(bossCharge);
                    break;
            }
        }

        private void HandleBossPhaseChanged(int phase)
        {
            if (phase > 1)
            {
                audioService.Play(bossPhase);
            }
        }

        private void HandleRunEnded(RunSummary run) => audioService.PlaySting(run.Victory ? victorySting : defeatSting, stingVolume);
    }
}
