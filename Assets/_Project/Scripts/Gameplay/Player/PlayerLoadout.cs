using System.Collections.Generic;
using ScrapSwarm.Data;
using ScrapSwarm.Progression;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// The player's passive upgrades and weapons for this run. It's the one place that turns an upgrade
    /// pick into stat changes, so the rest of the game only reads the results.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerHealth), typeof(PlayerHeat))]
    public class PlayerLoadout : MonoBehaviour
    {
        [Tooltip("Magnet radius before upgrades, in units.")]
        [SerializeField] private float baseMagnetRadius = 2f;

        private readonly PlayerStats stats = new PlayerStats();
        private readonly Dictionary<UpgradeData, int> passiveLevels = new Dictionary<UpgradeData, int>();
        private readonly List<Weapon> weapons = new List<Weapon>(UpgradeRoller.MaxWeapons);

        private PlayerController controller;
        private PlayerHealth health;
        private PlayerHeat heat;

        public PlayerStats Stats => stats;
        public int WeaponCount => weapons.Count;
        public float MagnetRadius => stats.Apply(StatType.MagnetRadius, baseMagnetRadius);

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            heat = GetComponent<PlayerHeat>();

            // The starting weapon (Blaster) is already a child of the player prefab.
            GetComponentsInChildren(true, weapons);
            foreach (Weapon weapon in weapons)
            {
                weapon.Bind(stats, heat);
            }
        }

        public int GetPassiveLevel(UpgradeData upgrade)
        {
            return passiveLevels.TryGetValue(upgrade, out int level) ? level : 0;
        }

        /// <summary>The weapon's level, or 0 if the player doesn't have it.</summary>
        public int GetWeaponLevel(WeaponData weaponData)
        {
            Weapon weapon = FindWeapon(weaponData);
            return weapon != null ? weapon.Level : 0;
        }

        public void ApplyPassive(UpgradeData upgrade)
        {
            int level = GetPassiveLevel(upgrade);
            if (level >= upgrade.maxLevel)
            {
                return;
            }

            passiveLevels[upgrade] = level + 1;

            if (upgrade.isPercent)
            {
                stats.AddPercent(upgrade.stat, upgrade.amountPerLevel);
            }
            else
            {
                stats.AddFlat(upgrade.stat, upgrade.amountPerLevel);
            }

            // Max HP lives in PlayerHealth because raising it also heals. Max HP upgrades are flat amounts.
            if (upgrade.stat == StatType.MaxHp)
            {
                health.IncreaseMax(upgrade.amountPerLevel);
            }

            PushStats();
        }

        /// <summary>
        /// A permanent shop bonus, applied once when the run starts (before any level-up).
        /// A percent Max HP bonus is a percentage of the starting max HP, as the spec words it.
        /// </summary>
        public void ApplyPermanentBonus(StatType stat, float amount, bool isPercent)
        {
            if (stat == StatType.MaxHp)
            {
                health.IncreaseMax(isPercent ? health.Max * amount : amount);
                return;
            }

            if (isPercent)
            {
                stats.AddPercent(stat, amount);
            }
            else
            {
                stats.AddFlat(stat, amount);
            }

            PushStats();
        }

        // Push the stats that other components keep. Speed and cooling are percentages, so only the multiplier matters;
        // regen has no base value, so it's the flat total.
        // Damage, fire rate and heat per shot are read by the weapons each shot; magnet radius by the scrap system each frame.
        private void PushStats()
        {
            controller.SpeedMultiplier = stats.Multiplier(StatType.MoveSpeed);
            heat.CoolingMultiplier = stats.Multiplier(StatType.Cooling);
            health.RegenPerSecond = stats.Apply(StatType.Regen, 0f);
        }

        public void AddWeapon(WeaponData weaponData)
        {
            if (weapons.Count >= UpgradeRoller.MaxWeapons || FindWeapon(weaponData) != null)
            {
                return;
            }

            // A child of the player, so it follows the ship and switches off with it.
            Weapon weapon = Instantiate(weaponData.weaponPrefab, transform);
            weapon.Bind(stats, heat);
            weapons.Add(weapon);
        }

        public void LevelUpWeapon(WeaponData weaponData)
        {
            Weapon weapon = FindWeapon(weaponData);
            if (weapon != null)
            {
                weapon.LevelUp();
            }
        }

        private Weapon FindWeapon(WeaponData weaponData)
        {
            // At most 4 weapons: a loop is simpler than a dictionary and just as fast.
            foreach (Weapon weapon in weapons)
            {
                if (weapon.Data == weaponData)
                {
                    return weapon;
                }
            }

            return null;
        }
    }
}
