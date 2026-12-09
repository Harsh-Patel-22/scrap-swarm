using ScrapSwarm.Core;
using ScrapSwarm.Save;

namespace ScrapSwarm.Progression
{
    /// <summary>
    /// Banks a finished run into the save: its coins and the lifetime stats, and the rewarded-ad coin bonus. Plain C# so it's tested;
    /// the services root calls it when GameEvents.OnRunEnded fires and then writes the file.
    /// </summary>
    public static class RunRecord
    {
        public static void Apply(SaveData save, RunSummary run)
        {
            save.coins += run.CoinsEarned;

            save.stats.runs++;
            if (run.Victory)
            {
                save.stats.wins++;
            }

            if (run.TimeSeconds > save.stats.bestTime)
            {
                save.stats.bestTime = run.TimeSeconds;
            }

            save.stats.totalKills += run.Kills;
        }

        /// <summary>
        /// The Double Coins reward. The run's coins were already banked by Apply at the end of the run,
        /// so doubling means banking them once more. Stats are not touched: it's the same run.
        /// </summary>
        public static void ApplyDoubleCoins(SaveData save, RunSummary run)
        {
            save.coins += run.CoinsEarned;
        }
    }
}
