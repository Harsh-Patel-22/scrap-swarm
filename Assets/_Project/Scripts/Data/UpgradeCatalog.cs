using UnityEngine;

namespace ScrapSwarm.Data
{
    /// <summary>
    /// Everything that can appear on a level-up card. Adding an upgrade or weapon to the game means
    /// adding its asset here; no code changes.
    /// </summary>
    [CreateAssetMenu(menuName = "Scrap Swarm/Upgrade Catalog", fileName = "UpgradeCatalog")]
    public class UpgradeCatalog : ScriptableObject
    {
        public UpgradeData[] passives;
        public WeaponData[] weapons;

        [Header("Fallback cards (shown when too few real options are left)")]
        public Sprite coinsIcon;
        public Sprite healIcon;
    }
}
