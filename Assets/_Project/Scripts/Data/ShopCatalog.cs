using UnityEngine;

namespace ScrapSwarm.Data
{
    /// <summary>Every shop item, in display order. The Shop screen lists these; runs apply their bonuses.</summary>
    [CreateAssetMenu(menuName = "Scrap Swarm/Shop Catalog", fileName = "ShopCatalog")]
    public class ShopCatalog : ScriptableObject
    {
        public ShopItemData[] items;
    }
}
