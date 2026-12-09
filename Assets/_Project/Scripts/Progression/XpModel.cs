namespace ScrapSwarm.Progression
{
    /// <summary>
    /// Experience and level for one run. Scrap is the XP currency.
    /// Plain C# so the curve and multi-level pickups are unit tested.
    /// </summary>
    public class XpModel
    {
        public int Level { get; private set; } = 1;

        /// <summary>XP gathered towards the next level (resets on each level-up, keeping any overflow).</summary>
        public int Xp { get; private set; }

        /// <summary>All scrap picked up this run. Converted to coins at the end of the run (M5).</summary>
        public int TotalCollected { get; private set; }

        public int XpToNextLevel => XpRequiredAt(Level);

        /// <summary>XP needed to go from <paramref name="level"/> to the next one: 5 + 3 × level.</summary>
        public static int XpRequiredAt(int level) => 5 + 3 * level;

        /// <summary>
        /// Adds XP and returns how many levels were gained. One large pickup can be worth several levels,
        /// so this loops instead of checking once.
        /// </summary>
        public int Add(int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            Xp += amount;
            TotalCollected += amount;

            int levelsGained = 0;
            while (Xp >= XpToNextLevel)
            {
                Xp -= XpToNextLevel;
                Level++;
                levelsGained++;
            }

            return levelsGained;
        }
    }
}
