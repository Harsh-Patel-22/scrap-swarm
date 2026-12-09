using ScrapSwarm.Core;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// The player's hit points, contact damage from enemies and the short invulnerability after a hit.
    /// The player side owns contact damage (not each enemy), because the i-frames belong to the player:
    /// ten drones touching at once still cost one hit per 0.5 s.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private float maxHp = 100f;

        [Tooltip("Seconds of invulnerability after taking a hit.")]
        [SerializeField] private float invulnerabilityTime = 0.5f;

        [Tooltip("Seconds per on/off blink while invulnerable.")]
        [SerializeField] private float blinkInterval = 0.08f;

        private Health health;
        private float invulnerableTimer;

        public bool IsDead => health.IsDead;
        public float Max => health.Max;

        /// <summary>
        /// Ignores all damage. Only for the Profiler stress test (development builds), so the ship survives
        /// 300 drones long enough to measure.
        /// </summary>
        public bool Invulnerable { get; set; }

        /// <summary>Set by PlayerLoadout from Nano Repair.</summary>
        public float RegenPerSecond { get; set; }

        private void Awake()
        {
            health = new Health(maxHp);
        }

        private void Start()
        {
            // Start, not Awake: by now every listener has subscribed in its OnEnable.
            GameEvents.RaisePlayerHealthChanged(health.Current, health.Max);
        }

        private void Update()
        {
            Regenerate();

            if (invulnerableTimer <= 0f)
            {
                return;
            }

            invulnerableTimer -= Time.deltaTime;

            // Blink while invulnerable so the player can see the safety window.
            bool visible = invulnerableTimer <= 0f || Mathf.Repeat(invulnerableTimer, blinkInterval * 2f) < blinkInterval;
            spriteRenderer.enabled = visible;
        }

        private void Regenerate()
        {
            if (RegenPerSecond <= 0f || health.IsDead || health.Current >= health.Max)
            {
                return;
            }

            health.Heal(RegenPerSecond * Time.deltaTime); // deltaTime is 0 while paused, so no healing then
            GameEvents.RaisePlayerHealthChanged(health.Current, health.Max);
        }

        // Enter covers the first touch; Stay keeps hurting while an enemy stays in contact after the i-frames end.
        private void OnCollisionEnter2D(Collision2D collision) => TryTakeContactDamage(collision.collider);

        private void OnCollisionStay2D(Collision2D collision) => TryTakeContactDamage(collision.collider);

        private void TryTakeContactDamage(Collider2D other)
        {
            if (invulnerableTimer > 0f || health.IsDead || Invulnerable)
            {
                return; // cheap early-out before the component lookup
            }

            // In a big crowd an enemy can be killed and returned to its pool earlier in the same physics step, so
            // a contact can arrive for a collider that's gone or an enemy that isn't live. Skip those.
            if (other == null || !other.TryGetComponent(out Enemy enemy) || enemy.Data == null || !enemy.isActiveAndEnabled)
            {
                return;
            }

            TakeDamage(enemy.Data.contactDamage);
        }

        public void TakeDamage(float amount)
        {
            if (invulnerableTimer > 0f || health.IsDead || Invulnerable)
            {
                return;
            }

            bool died = health.TakeDamage(amount);
            invulnerableTimer = invulnerabilityTime;

            GameEvents.RaisePlayerDamaged(amount);
            GameEvents.RaisePlayerHealthChanged(health.Current, health.Max);

            if (died)
            {
                Die();
            }
        }

        /// <summary>
        /// The rewarded revive: back to <paramref name="fraction"/> of max HP, switched back on, and invulnerable for a
        /// while so enemies still touching the ship can't kill it again at once.
        /// </summary>
        public void Revive(float fraction, float invulnerableSeconds)
        {
            if (!health.IsDead)
            {
                return;
            }

            health.Revive(fraction);
            gameObject.SetActive(true);
            invulnerableTimer = invulnerableSeconds;
            GameEvents.RaisePlayerHealthChanged(health.Current, health.Max);
        }

        /// <summary>Reinforced Hull: more max HP, healing the same amount.</summary>
        public void IncreaseMax(float amount)
        {
            health.IncreaseMax(amount);
            GameEvents.RaisePlayerHealthChanged(health.Current, health.Max);
        }

        public void Heal(float amount)
        {
            health.Heal(amount);
            GameEvents.RaisePlayerHealthChanged(health.Current, health.Max);
        }

        private void Die()
        {
            spriteRenderer.enabled = true;
            GameEvents.RaisePlayerDied();

            // Switching the player off stops movement, weapons and spawning (they check the player is active).
            gameObject.SetActive(false);
        }
    }
}
