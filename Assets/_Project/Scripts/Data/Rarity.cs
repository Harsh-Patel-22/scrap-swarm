using UnityEngine;

namespace ScrapSwarm.Data
{
    /// <summary>How often a card appears on level-up (weights live in UpgradeRoller) and the card's colour.</summary>
    public enum Rarity
    {
        Common,
        Rare,
        Epic,
    }

    public static class RarityColors
    {
        public static Color Of(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Rare: return new Color(0.30f, 0.62f, 1f);
                case Rarity.Epic: return new Color(0.75f, 0.42f, 1f);
                default: return new Color(0.78f, 0.82f, 0.88f);
            }
        }
    }
}
