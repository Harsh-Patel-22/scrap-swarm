using ScrapSwarm.Core;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// The arena's particle effects (spec 7): explosions, muzzle flashes, hit sparks, scrap sparkle and the vent ring.
    /// Each kind of particle is ONE shared ParticleSystem that never emits on its own; this class calls Emit() at a
    /// position when something happens. The particle system's own buffer is the pool: no GameObject is created or
    /// enabled per effect, nothing allocates, and each kind of particle is a single draw call however many play at once.
    /// The thruster trail is the exception: it follows the ship, so it's a normal particle system on the Player prefab.
    /// </summary>
    public class ParticleEffects : MonoBehaviour
    {
        [Header("Shared particle systems")]
        [SerializeField] private ParticleSystem fire;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private ParticleSystem glow;
        [SerializeField] private ParticleSystem stars;

        [Tooltip("For effects that happen at the ship: vent ring, scrap sparkle, death.")]
        [SerializeField] private Transform player;

        [Header("Explosion (scaled by EnemyData.explosionSize)")]
        [SerializeField] private int explosionFire = 10;
        [SerializeField] private int explosionSparks = 10;
        [SerializeField] private Vector2 fireSize = new Vector2(0.5f, 1f);
        [SerializeField] private Vector2 fireSpeed = new Vector2(0.5f, 2.5f);
        [SerializeField] private Vector2 sparkSize = new Vector2(0.15f, 0.3f);
        [SerializeField] private Vector2 sparkSpeed = new Vector2(3f, 7f);
        [SerializeField] private float mineExplosionSize = 1.4f;
        [SerializeField] private float playerExplosionSize = 2f;

        [Header("Small effects")]
        [SerializeField] private float muzzleFlashSize = 0.7f;
        [SerializeField] private int hitSparks = 2;
        [SerializeField] private Color hitSparkColor = new Color(1f, 0.95f, 0.8f);
        [SerializeField] private int ventRingParticles = 40;
        [SerializeField] private float ventRingTime = 0.35f;
        [SerializeField] private Color ventColor = new Color(0.4f, 0.9f, 1f);

        [Tooltip("Sparkles per pickup collected, by scrap value (1, 5, 20 → about 2, 4, 8).")]
        [SerializeField] private float sparklesPerValue = 0.4f;

        private void OnEnable()
        {
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
            GameEvents.OnEnemyHit += HandleEnemyHit;
            GameEvents.OnWeaponFired += HandleWeaponFired;
            GameEvents.OnMineExploded += HandleMineExploded;
            GameEvents.OnVented += HandleVented;
            GameEvents.OnScrapCollected += HandleScrapCollected;
            GameEvents.OnPlayerDied += HandlePlayerDied;
        }

        private void OnDisable()
        {
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
            GameEvents.OnEnemyHit -= HandleEnemyHit;
            GameEvents.OnWeaponFired -= HandleWeaponFired;
            GameEvents.OnMineExploded -= HandleMineExploded;
            GameEvents.OnVented -= HandleVented;
            GameEvents.OnScrapCollected -= HandleScrapCollected;
            GameEvents.OnPlayerDied -= HandlePlayerDied;
        }

        // ---------- Event handlers ----------

        private void HandleEnemyKilled(EnemyData enemy, Vector2 position) => Explosion(position, enemy.explosionSize);

        private void HandleMineExploded(Vector2 position) => Explosion(position, mineExplosionSize);

        private void HandlePlayerDied() => Explosion(player.position, playerExplosionSize);

        private void HandleEnemyHit(Vector2 position, float damage)
        {
            for (int i = 0; i < hitSparks; i++)
            {
                Emit(sparks, position, RandomDirection() * Random.Range(2f, 4f), Random.Range(0.1f, 0.18f), hitSparkColor);
            }
        }

        private void HandleWeaponFired(WeaponData weapon, Vector2 muzzle, Vector2 direction)
        {
            if (direction == Vector2.zero)
            {
                return; // a dropped mine, not a shot
            }

            // A short glow at the muzzle and two sparks thrown forward.
            Emit(glow, muzzle, Vector2.zero, muzzleFlashSize, new Color(1f, 0.9f, 0.6f));
            for (int i = 0; i < 2; i++)
            {
                Vector2 spray = (direction + RandomDirection() * 0.35f).normalized;
                Emit(sparks, muzzle, spray * Random.Range(4f, 7f), Random.Range(0.1f, 0.16f), new Color(1f, 0.85f, 0.5f));
            }
        }

        private void HandleVented(float heat)
        {
            // An even ring of sparks that reaches the shockwave's edge as it fades, so the particles show the blast radius.
            // Sparks have no drag, so speed × lifetime is exactly the distance travelled.
            Vector2 center = player.position;
            float radius = HeatModel.VentRadius(heat);
            float speed = radius / ventRingTime;
            float step = Mathf.PI * 2f / ventRingParticles;
            for (int i = 0; i < ventRingParticles; i++)
            {
                Vector2 direction = new Vector2(Mathf.Cos(i * step), Mathf.Sin(i * step));
                Emit(sparks, center + direction * 0.3f, direction * speed, Random.Range(0.25f, 0.4f), ventColor, ventRingTime);
            }

            Emit(glow, center, Vector2.zero, radius * 2f, ventColor); // a flash the size of the blast
        }

        private void HandleScrapCollected(int value)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(value * sparklesPerValue));
            count = Mathf.Min(count, 10);
            Vector2 at = player.position;
            for (int i = 0; i < count; i++)
            {
                Emit(stars, at + RandomDirection() * 0.3f, RandomDirection() * Random.Range(0.5f, 1.5f), Random.Range(0.15f, 0.3f),
                    new Color(1f, 0.85f, 0.3f));
            }
        }

        // ---------- Building blocks ----------

        /// <summary>Fire blobs thrown slowly outwards, plus fast sparks. Size scales the count, size and speed.</summary>
        private void Explosion(Vector2 position, float size)
        {
            int fireCount = Mathf.RoundToInt(explosionFire * size);
            for (int i = 0; i < fireCount; i++)
            {
                Vector2 velocity = RandomDirection() * (Random.Range(fireSpeed.x, fireSpeed.y) * size);
                Emit(fire, position + RandomDirection() * 0.2f, velocity, Random.Range(fireSize.x, fireSize.y) * size, Color.white);
            }

            int sparkCount = Mathf.RoundToInt(explosionSparks * size);
            for (int i = 0; i < sparkCount; i++)
            {
                Vector2 velocity = RandomDirection() * (Random.Range(sparkSpeed.x, sparkSpeed.y) * Mathf.Sqrt(size));
                Emit(sparks, position, velocity, Random.Range(sparkSize.x, sparkSize.y), new Color(1f, 0.8f, 0.4f));
            }

            Emit(glow, position, Vector2.zero, 1.5f * size, new Color(1f, 0.6f, 0.3f));
        }

        /// <summary>
        /// One particle. Rotation and the fade come from the particle system's own settings, and so does the lifetime
        /// unless one is given; position, velocity, size and colour are set per call.
        /// </summary>
        private static void Emit(ParticleSystem system, Vector2 position, Vector2 velocity, float size, Color color, float lifetime = 0f)
        {
            // EmitParams is a struct: a fresh one per particle costs nothing and can't carry over a value from the last call.
            var particle = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startColor = color,
                applyShapeToPosition = false,
            };
            if (lifetime > 0f)
            {
                particle.startLifetime = lifetime;
            }

            system.Emit(particle, 1);
        }

        private static Vector2 RandomDirection()
        {
            float angle = Random.value * Mathf.PI * 2f;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
    }
}
