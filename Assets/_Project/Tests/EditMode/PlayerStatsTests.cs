using NUnit.Framework;
using ScrapSwarm.Data;
using ScrapSwarm.Progression;

namespace ScrapSwarm.Tests
{
    public class PlayerStatsTests
    {
        [Test]
        public void NoBonuses_ReturnsBaseValue()
        {
            var stats = new PlayerStats();

            Assert.That(stats.Apply(StatType.MoveSpeed, 5f), Is.EqualTo(5f));
            Assert.That(stats.Multiplier(StatType.Damage), Is.EqualTo(1f));
        }

        [Test]
        public void FlatBonusesAddUp()
        {
            var stats = new PlayerStats();

            stats.AddFlat(StatType.MagnetRadius, 0.6f);
            stats.AddFlat(StatType.MagnetRadius, 0.6f);

            Assert.That(stats.Apply(StatType.MagnetRadius, 2f), Is.EqualTo(3.2f).Within(0.0001f));
        }

        [Test]
        public void PercentBonusesAddUp_NotCompound()
        {
            var stats = new PlayerStats();

            stats.AddPercent(StatType.MoveSpeed, 0.08f);
            stats.AddPercent(StatType.MoveSpeed, 0.08f);

            Assert.That(stats.Apply(StatType.MoveSpeed, 5f), Is.EqualTo(5f * 1.16f).Within(0.0001f));
        }

        [Test]
        public void ChangedEvent_FiresOnEveryBonus()
        {
            var stats = new PlayerStats();
            int calls = 0;
            stats.Changed += () => calls++;

            stats.AddFlat(StatType.MaxHp, 15f);
            stats.AddPercent(StatType.Damage, 0.1f);

            Assert.That(calls, Is.EqualTo(2));
        }
    }
}
