using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Base class for auto-firing weapons: owns the data, the level and the fire-rate timer.
    /// Each weapon only decides what a "shot" is (TryFire). Heat is added in M3.
    /// </summary>
    public abstract class Weapon : MonoBehaviour
    {
        [SerializeField] protected WeaponData data;
        [SerializeField, Range(1, 5)] protected int level = 1;

        private float cooldown;

        public WeaponData Data => data;
        public int Level => level;
        protected WeaponLevelStats Stats => data.GetLevel(level);

        protected virtual void Update()
        {
            // Time.deltaTime is scaled, so weapons pause with the game (level-up sets timeScale to 0).
            cooldown -= Time.deltaTime;
            if (cooldown > 0f)
            {
                return;
            }

            // No target means no shot. The timer stays ready, so the weapon fires the moment an enemy is in range.
            if (TryFire())
            {
                cooldown = 1f / Stats.shotsPerSecond;
            }
        }

        /// <summary>Fire one shot if there's something to shoot. Returns false if nothing was fired.</summary>
        protected abstract bool TryFire();
    }
}
