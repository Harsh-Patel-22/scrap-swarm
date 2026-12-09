using System;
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
        public string id;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;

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
    }
}
