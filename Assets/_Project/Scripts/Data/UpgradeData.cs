using UnityEngine;

namespace ScrapSwarm.Data
{
    /// <summary>
    /// A passive upgrade: each level adds the same bonus to one player stat.
    /// Example: Thrusters = MoveSpeed, +0.08, percent → +8 % move speed per level.
    /// </summary>
    [CreateAssetMenu(menuName = "Scrap Swarm/Upgrade", fileName = "NewUpgrade")]
    public class UpgradeData : ScriptableObject
    {
        [Tooltip("Unique across all upgrades and weapons; used to match level-up cards to data.")]
        public string id;

        public string displayName;

        [Tooltip("Card text: what one level does.")]
        [TextArea] public string description;

        public Sprite icon;
        public Rarity rarity = Rarity.Common;
        public int maxLevel = 5;

        public StatType stat;

        [Tooltip("Bonus per level. For percent bonuses use a fraction: 0.08 = +8 %, -0.1 = −10 %.")]
        public float amountPerLevel;

        public bool isPercent;
    }
}
