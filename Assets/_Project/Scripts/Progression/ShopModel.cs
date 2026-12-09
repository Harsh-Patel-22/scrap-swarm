using System;
using ScrapSwarm.Save;

namespace ScrapSwarm.Progression
{
    /// <summary>
    /// The permanent shop's rules (spec 4.9), working directly on the save's coins and shop levels.
    /// Plain C# so the cost curve and the "can I buy this?" rules are unit tested.
    /// Cost: going from level n to n + 1 costs round(50 × 1.6^n), so the first level is 50 coins
    /// (about one run's worth) and the fifth is 328.
    /// </summary>
    public sealed class ShopModel
    {
        public const int DefaultMaxLevel = 5;

        private readonly SaveData save;

        public ShopModel(SaveData save)
        {
            this.save = save;
        }

        public int Coins => save.coins;

        public static int CostForLevel(int currentLevel)
        {
            // AwayFromZero so .5 rounds up like school rounding (C#'s default rounds .5 to even).
            return (int)Math.Round(50.0 * Math.Pow(1.6, currentLevel), MidpointRounding.AwayFromZero);
        }

        public int GetLevel(string id) => save.GetShopLevel(id);

        public bool IsMaxed(string id, int maxLevel) => GetLevel(id) >= maxLevel;

        public int NextCost(string id) => CostForLevel(GetLevel(id));

        public bool CanBuy(string id, int maxLevel)
        {
            return !IsMaxed(id, maxLevel) && save.coins >= NextCost(id);
        }

        /// <summary>Spends the coins and raises the level. Returns false (and changes nothing) if not allowed.</summary>
        public bool TryBuy(string id, int maxLevel)
        {
            if (!CanBuy(id, maxLevel))
            {
                return false;
            }

            save.coins -= NextCost(id);
            save.SetShopLevel(id, GetLevel(id) + 1);
            return true;
        }
    }
}
