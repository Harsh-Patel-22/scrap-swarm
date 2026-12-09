using NUnit.Framework;
using ScrapSwarm.Gameplay;

namespace ScrapSwarm.Tests
{
    public class BossPhaseTrackerTests
    {
        private static BossPhaseTracker Titan() => new BossPhaseTracker(0.66f, 0.33f);

        [Test]
        public void StartsInFirstPhase()
        {
            BossPhaseTracker tracker = Titan();

            Assert.That(tracker.Phase, Is.EqualTo(0));
            Assert.That(tracker.PhaseCount, Is.EqualTo(3));
        }

        [TestCase(1f, 0)]
        [TestCase(0.67f, 0)]
        [TestCase(0.66f, 1)]
        [TestCase(0.5f, 1)]
        [TestCase(0.34f, 1)]
        [TestCase(0.33f, 2)]
        [TestCase(0.1f, 2)]
        [TestCase(0f, 2)]
        public void PhaseFor_ChangesAt66And33Percent(float healthFraction, int expected)
        {
            Assert.That(Titan().PhaseFor(healthFraction), Is.EqualTo(expected));
        }

        [Test]
        public void Update_ReportsAChangeOnlyOnThePhaseBoundary()
        {
            BossPhaseTracker tracker = Titan();

            Assert.That(tracker.Update(0.9f), Is.False);
            Assert.That(tracker.Update(0.65f), Is.True);
            Assert.That(tracker.Phase, Is.EqualTo(1));
            Assert.That(tracker.Update(0.5f), Is.False);
            Assert.That(tracker.Update(0.3f), Is.True);
            Assert.That(tracker.Phase, Is.EqualTo(2));
            Assert.That(tracker.Update(0.1f), Is.False);
        }

        [Test]
        public void OneBigHit_SkipsStraightToLastPhase_WithOneChange()
        {
            BossPhaseTracker tracker = Titan();

            Assert.That(tracker.Update(0.2f), Is.True);
            Assert.That(tracker.Phase, Is.EqualTo(2));
        }

        [Test]
        public void Healing_NeverGoesBackAPhase()
        {
            BossPhaseTracker tracker = Titan();
            tracker.Update(0.5f);

            Assert.That(tracker.Update(0.9f), Is.False);
            Assert.That(tracker.Phase, Is.EqualTo(1));
        }

        [Test]
        public void Reset_ReturnsToFirstPhase()
        {
            BossPhaseTracker tracker = Titan();
            tracker.Update(0.1f);

            tracker.Reset();

            Assert.That(tracker.Phase, Is.EqualTo(0));
            Assert.That(tracker.Update(0.6f), Is.True); // a pooled boss replays its phases in its next life
        }
    }
}
