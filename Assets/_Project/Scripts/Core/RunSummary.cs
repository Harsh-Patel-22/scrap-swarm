namespace ScrapSwarm.Core
{
    /// <summary>
    /// What happened in a finished run. Built once at the end, shown on the end screen and sent with OnRunEnded
    /// (M5 saves the stats from it, M7 logs it as analytics).
    /// </summary>
    public readonly struct RunSummary
    {
        public bool Victory { get; }
        public int TimeSeconds { get; }
        public int Level { get; }
        public int Kills { get; }
        public int ScrapCollected { get; }
        public int CoinsEarned { get; }

        public RunSummary(bool victory, int timeSeconds, int level, int kills, int scrapCollected, int coinsEarned)
        {
            Victory = victory;
            TimeSeconds = timeSeconds;
            Level = level;
            Kills = kills;
            ScrapCollected = scrapCollected;
            CoinsEarned = coinsEarned;
        }
    }
}
