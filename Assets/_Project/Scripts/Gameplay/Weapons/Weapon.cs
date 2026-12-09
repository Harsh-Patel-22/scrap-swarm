using ScrapSwarm.Data;
using ScrapSwarm.Progression;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Base class for auto-firing weapons: owns the data, the level and the fire-rate timer, and applies
    /// the player's damage and fire-rate bonuses. Each weapon only decides what a "shot" is (TryFire).
    /// Heat is added in M3.
    /// </summary>
    public abstract class Weapon : MonoBehaviour
    {
        [SerializeField] protected WeaponData data;
        [SerializeField, Range(1, 5)] protected int level = 1;

        private PlayerStats stats;
        private float cooldown;

        public WeaponData Data => data;
        public int Level => level;
        public bool IsMaxLevel => level >= data.MaxLevel;

        protected WeaponLevelStats Stats => data.GetLevel(level);

        /// <summary>Damage per hit after the player's damage bonus (Overcharge).</summary>
        protected float Damage => Stats.damage * Multiplier(StatType.Damage);

        /// <summary>Called by PlayerLoadout when the weapon is added, so it can read the player's bonuses.</summary>
        public void Bind(PlayerStats playerStats)
        {
            stats = playerStats;
        }

        public void LevelUp()
        {
            if (!IsMaxLevel)
            {
                level++;
            }
        }

        protected virtual void Update()
        {
            // Paused (level-up screen): don't fire. Without this, a ready weapon would fire once per frame while paused.
            if (Time.deltaTime <= 0f)
            {
                return;
            }

            cooldown -= Time.deltaTime;
            if (cooldown > 0f)
            {
                return;
            }

            // No target means no shot. The timer stays ready, so the weapon fires the moment an enemy is in range.
            if (TryFire())
            {
                cooldown = 1f / (Stats.shotsPerSecond * Multiplier(StatType.FireRate));
            }
        }

        /// <summary>Fire one shot if there's something to shoot. Returns false if nothing was fired.</summary>
        protected abstract bool TryFire();

        private float Multiplier(StatType stat) => stats != null ? stats.Multiplier(stat) : 1f;
    }
}
