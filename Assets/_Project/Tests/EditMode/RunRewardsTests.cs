using NUnit.Framework;
using ScrapSwarm.Progression;

namespace ScrapSwarm.Tests
{
    public class RunRewardsTests
    {
        [TestCase(0, false, 0, 0)]
        [TestCase(100, false, 0, 50)]
        [TestCase(7, false, 0, 3)]      // rounds down
        [TestCase(100, true, 0, 150)]   // +100 for a win
        [TestCase(0, true, 0, 100)]
        [TestCase(100, false, 25, 75)]  // "+25 coins" cards add on top
        [TestCase(300, true, 50, 300)]
        public void CoinsEarned_IsHalfScrapPlusVictoryBonusPlusCards(int scrap, bool victory, int bonus, int expected)
        {
            Assert.That(RunRewards.CoinsEarned(scrap, victory, bonus), Is.EqualTo(expected));
        }

        [Test]
        public void CoinsEarned_IsNeverNegative()
        {
            Assert.That(RunRewards.CoinsEarned(0, false, -10), Is.EqualTo(0));
        }
    }
}
