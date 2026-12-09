using ScrapSwarm.Core;
using ScrapSwarm.Data;
using ScrapSwarm.Gameplay;
using ScrapSwarm.Save;
using UnityEngine;

namespace ScrapSwarm.Progression
{
    /// <summary>
    /// Applies the permanent shop upgrades at the start of a run: stat bonuses go to the player's loadout,
    /// Reroll Chips to the run's rerolls. It runs in Start, after every Awake, so the player's components
    /// are ready, and before the first level-up can happen.
    /// </summary>
    public class ShopUpgradesApplier : MonoBehaviour
    {
        [SerializeField] private ShopCatalog catalog;
        [SerializeField] private PlayerLoadout loadout;
        [SerializeField] private RunProgression progression;

        private void Start()
        {
            SaveData save = Services.Save.Data;

            foreach (ShopItemData item in catalog.items)
            {
                int level = Mathf.Min(save.GetShopLevel(item.id), item.maxLevel);
                if (level <= 0)
                {
                    continue;
                }

                float total = item.TotalAt(level);
                if (item.effect == ShopEffect.Rerolls)
                {
                    progression.AddRerolls(Mathf.RoundToInt(total));
                }
                else
                {
                    loadout.ApplyPermanentBonus(item.stat, total, item.isPercent);
                }

                // Once per item per run, so the cost of the string doesn't matter. Helps check the shop in the Console.
                Debug.Log("[Shop] " + item.displayName + " Lv " + level + " applied.");
            }
        }
    }
}
