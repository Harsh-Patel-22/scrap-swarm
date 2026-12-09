using ScrapSwarm.Core;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// A weapon that fires on its own timer: Blaster, Scatter and Arc Mine. This class owns the fire-rate
    /// timer and the heat rules (no firing while overheated, heat added per shot); each weapon only
    /// decides what one shot is (TryFire).
    /// </summary>
    public abstract class AutoFireWeapon : Weapon
    {
        private float cooldown;

        protected virtual void Update()
        {
            // Paused (level-up screen): don't fire. Without this, a ready weapon would fire once per frame while paused.
            if (Time.deltaTime <= 0f)
            {
                return;
            }

            cooldown -= Time.deltaTime;
            if (cooldown > 0f || (Heat != null && !Heat.CanFire))
            {
                return;
            }

            // No target means no shot. The timer stays ready, so the weapon fires the moment an enemy is in range.
            if (!TryFire())
            {
                return;
            }

            WeaponLevelStats stats = Stats;
            cooldown = 1f / (stats.shotsPerSecond * Multiplier(StatType.FireRate));

            // Heat Sink lowers this. Fire-rate upgrades don't: more shots per second already means more heat per second.
            if (Heat != null)
            {
                Heat.AddHeat(stats.heatPerShot * Multiplier(StatType.HeatPerShot));
            }
        }

        /// <summary>Fire one shot if there's something to shoot. Returns false if nothing was fired.</summary>
        protected abstract bool TryFire();

        /// <summary>Tells listeners (muzzle flash, sounds) that a shot left the muzzle.</summary>
        protected void AnnounceShot(Vector2 muzzle, Vector2 direction) => GameEvents.RaiseWeaponFired(data, muzzle, direction);
    }
}
