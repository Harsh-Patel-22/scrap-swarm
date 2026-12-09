using UnityEngine;

namespace ScrapSwarm.Data
{
    /// <summary>What a shop item does: change a player stat, or give level-up rerolls.</summary>
    public enum ShopEffect
    {
        Stat,
        Rerolls,
    }

    /// <summary>
    /// One permanent upgrade in the shop (spec 4.9). Prices come from ShopModel's cost curve, so only the
    /// effect lives here. The bonus at level n is amountPerLevel × n, applied when a run starts.
    /// </summary>
    [CreateAssetMenu(menuName = "Scrap Swarm/Shop Item", fileName = "NewShopItem")]
    public class ShopItemData : ScriptableObject
    {
        [Tooltip("Saved in the save file. Never change it after release, or players lose their levels.")]
        public string id;

        public string displayName;
        [TextArea] public string description;
        public Sprite icon;

        [Range(1, 5)] public int maxLevel = 5;

        public ShopEffect effect = ShopEffect.Stat;

        [Tooltip("The stat changed (ignored for rerolls).")]
        public StatType stat;

        [Tooltip("Percent bonuses are fractions: 0.05 = +5 %.")]
        public bool isPercent = true;

        public float amountPerLevel;

        public float TotalAt(int level) => amountPerLevel * level;
    }
}
