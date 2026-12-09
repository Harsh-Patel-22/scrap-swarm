using NUnit.Framework;
using ScrapSwarm.Progression;

namespace ScrapSwarm.Tests
{
    public class XpModelTests
    {
        [Test]
        public void StartsAtLevelOneWithNoXp()
        {
            var xp = new XpModel();

            Assert.That(xp.Level, Is.EqualTo(1));
            Assert.That(xp.Xp, Is.EqualTo(0));
        }

        [TestCase(1, 8)]
        [TestCase(2, 11)]
        [TestCase(5, 20)]
        [TestCase(10, 35)]
        public void Threshold_IsFivePlusThreeTimesLevel(int level, int expected)
        {
            Assert.That(XpModel.XpRequiredAt(level), Is.EqualTo(expected));
        }

        [Test]
        public void BelowThreshold_DoesNotLevelUp()
        {
            var xp = new XpModel();

            int gained = xp.Add(7);

            Assert.That(gained, Is.EqualTo(0));
            Assert.That(xp.Level, Is.EqualTo(1));
            Assert.That(xp.Xp, Is.EqualTo(7));
        }

        [Test]
        public void ExactlyAtThreshold_LevelsUpWithNoLeftover()
        {
            var xp = new XpModel();

            int gained = xp.Add(8);

            Assert.That(gained, Is.EqualTo(1));
            Assert.That(xp.Level, Is.EqualTo(2));
            Assert.That(xp.Xp, Is.EqualTo(0));
        }

        [Test]
        public void LargePickup_GivesSeveralLevelsAndKeepsOverflow()
        {
            var xp = new XpModel();

            // 20 XP at level 1: 8 to reach level 2, 11 to reach level 3, 1 left over.
            int gained = xp.Add(20);

            Assert.That(gained, Is.EqualTo(2));
            Assert.That(xp.Level, Is.EqualTo(3));
            Assert.That(xp.Xp, Is.EqualTo(1));
        }

        [Test]
        public void Overflow_CountsTowardsTheNextLevel()
        {
            var xp = new XpModel();
            xp.Add(10); // level 2 with 2 XP

            int gained = xp.Add(9); // 2 + 9 = 11, the level-2 threshold

            Assert.That(gained, Is.EqualTo(1));
            Assert.That(xp.Level, Is.EqualTo(3));
            Assert.That(xp.Xp, Is.EqualTo(0));
        }

        [Test]
        public void TotalCollected_CountsAllScrap()
        {
            var xp = new XpModel();

            xp.Add(5);
            xp.Add(20);

            Assert.That(xp.TotalCollected, Is.EqualTo(25));
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void NonPositiveAmounts_AreIgnored(int amount)
        {
            var xp = new XpModel();

            int gained = xp.Add(amount);

            Assert.That(gained, Is.EqualTo(0));
            Assert.That(xp.Xp, Is.EqualTo(0));
            Assert.That(xp.TotalCollected, Is.EqualTo(0));
        }
    }
}
