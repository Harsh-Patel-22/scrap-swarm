namespace ScrapSwarm.Progression
{
    /// <summary>
    /// Coins for a finished run (spec 4.9): half the scrap collected, +100 for a win, plus any "+25 coins" cards.
    /// Plain C# so the formula is tested. M5 banks the coins; M7's rewarded ad doubles them.
    /// </summary>
    public static class RunRewards
    {
        public const int VictoryBonus = 100;

        public static int CoinsEarned(int scrapCollected, bool victory, int bonusCoins)
        {
            // Integer division on purpose: 7 scrap is 3 coins. Negative inputs can't happen, but never pay out less than 0.
            int coins = scrapCollected / 2 + (victory ? VictoryBonus : 0) + bonusCoins;
            return coins < 0 ? 0 : coins;
        }
    }
}
