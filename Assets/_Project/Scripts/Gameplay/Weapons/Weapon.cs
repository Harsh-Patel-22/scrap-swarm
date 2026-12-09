using ScrapSwarm.Data;
using ScrapSwarm.Progression;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Base class for every weapon: owns the data and the level, and applies the player's bonuses.
    /// Weapons that fire on a timer extend AutoFireWeapon; Orbit Drones, which deal damage by touch,
    /// extend this class directly.
    /// </summary>
    public abstract class Weapon : MonoBehaviour
    {
        [SerializeField] protected WeaponData data;
        [SerializeField, Range(1, 5)] protected int level = 1;

        private PlayerStats stats;

        public WeaponData Data => data;
        public int Level => level;
        public bool IsMaxLevel => level >= data.MaxLevel;

        protected WeaponLevelStats Stats => data.GetLevel(level);

        /// <summary>Set in Bind. Null only if a weapon is used without a player (then it ignores heat).</summary>
        protected PlayerHeat Heat { get; private set; }

        /// <summary>Damage per hit after the player's damage bonus (Overcharge).</summary>
        protected float Damage => Stats.damage * Multiplier(StatType.Damage);

        /// <summary>Called by PlayerLoadout when the weapon is added, so it can read the player's bonuses and heat.</summary>
        public void Bind(PlayerStats playerStats, PlayerHeat playerHeat)
        {
            stats = playerStats;
            Heat = playerHeat;
        }

        public void LevelUp()
        {
            if (!IsMaxLevel)
            {
                level++;
                OnLevelChanged();
            }
        }

        /// <summary>For weapons that rebuild something when they level up (Orbit Drones adds drones).</summary>
        protected virtual void OnLevelChanged()
        {
        }

        protected float Multiplier(StatType stat) => stats != null ? stats.Multiplier(stat) : 1f;
    }
}
