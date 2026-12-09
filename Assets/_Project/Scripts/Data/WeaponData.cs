using System;
using ScrapSwarm.Audio;
using ScrapSwarm.Gameplay;
using UnityEngine;

namespace ScrapSwarm.Data
{
    /// <summary>
    /// Design data for one weapon. Numbers live here, not in code, so balancing is an Inspector edit.
    /// Data assets use public fields: they're read-only by convention at runtime and simple to fill from setup scripts.
    /// </summary>
    [CreateAssetMenu(menuName = "Scrap Swarm/Weapon", fileName = "NewWeapon")]
    public class WeaponData : ScriptableObject
    {
        [Tooltip("Unique across all upgrades and weapons; used to match level-up cards to data.")]
        public string id;

        public string displayName;
        [TextArea] public string description;
        public Sprite icon;
        public Rarity rarity = Rarity.Common;

        [Tooltip("The weapon object added to the player when this weapon is picked as a New weapon card.")]
        public Weapon weaponPrefab;

        [Tooltip("Played on each shot (or volley, or mine drop). Empty for weapons that don't fire, like Orbit Drones.")]
        public SoundEffect fireSound;

        public Projectile projectilePrefab;

        [Tooltip("One entry per weapon level. Element 0 is level 1.")]
        public WeaponLevelStats[] levels = new WeaponLevelStats[5];

        public int MaxLevel => levels.Length;

        /// <summary>Stats for a 1-based level, clamped to the table.</summary>
        public WeaponLevelStats GetLevel(int level)
        {
            int index = Mathf.Clamp(level, 1, levels.Length) - 1;
            return levels[index];
        }
    }

    /// <summary>One row of a weapon's level table. Fields a weapon doesn't use stay at 0.</summary>
    [Serializable]
    public struct WeaponLevelStats
    {
        public float damage;
        public float shotsPerSecond;
        public float range;
        public float projectileSpeed;
        public float heatPerShot;

        [Tooltip("Speed added to the enemy hit, in units/s.")]
        public float knockback;

        [Tooltip("Projectiles per shot (Scatter pellets). 0 or 1 means a single projectile.")]
        public int projectileCount;

        [Tooltip("Total cone width in degrees that multiple projectiles spread across.")]
        public float spreadAngle;
    }
}
