using NUnit.Framework;
using ScrapSwarm.Core;
using ScrapSwarm.Progression;
using ScrapSwarm.Save;

namespace ScrapSwarm.Tests
{
    public class RunRecordTests
    {
        private static RunSummary Run(bool victory, int seconds, int kills, int coins) =>
            new RunSummary(victory, seconds, 5, kills, coins * 2, coins);

        [Test]
        public void Apply_BanksCoinsAndCountsTheRun()
        {
            var save = new SaveData { coins = 10 };

            RunRecord.Apply(save, Run(false, 120, 80, 40));

            Assert.That(save.coins, Is.EqualTo(50));
            Assert.That(save.stats.runs, Is.EqualTo(1));
            Assert.That(save.stats.wins, Is.EqualTo(0));
            Assert.That(save.stats.totalKills, Is.EqualTo(80));
            Assert.That(save.stats.bestTime, Is.EqualTo(120));
        }

        [Test]
        public void Apply_Victory_CountsAWin()
        {
            var save = new SaveData();

            RunRecord.Apply(save, Run(true, 300, 500, 250));

            Assert.That(save.stats.wins, Is.EqualTo(1));
        }

        [Test]
        public void Apply_KeepsTheLongestTime()
        {
            var save = new SaveData();

            RunRecord.Apply(save, Run(false, 200, 0, 0));
            RunRecord.Apply(save, Run(false, 90, 0, 0));

            Assert.That(save.stats.bestTime, Is.EqualTo(200));
            Assert.That(save.stats.runs, Is.EqualTo(2));
        }

        [Test]
        public void ApplyDoubleCoins_BanksTheRunsCoinsAgainWithoutCountingAnotherRun()
        {
            var save = new SaveData { coins = 10 };
            RunSummary run = Run(false, 120, 80, 40);
            RunRecord.Apply(save, run);

            RunRecord.ApplyDoubleCoins(save, run);

            Assert.That(save.coins, Is.EqualTo(90));
            Assert.That(save.stats.runs, Is.EqualTo(1));
            Assert.That(save.stats.totalKills, Is.EqualTo(80));
        }
    }
}
