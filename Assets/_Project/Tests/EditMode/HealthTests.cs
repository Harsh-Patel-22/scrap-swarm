using NUnit.Framework;
using ScrapSwarm.Gameplay;

namespace ScrapSwarm.Tests
{
    public class HealthTests
    {
        [Test]
        public void StartsAtMax()
        {
            var health = new Health(100f);

            Assert.That(health.Current, Is.EqualTo(100f));
            Assert.That(health.IsDead, Is.False);
        }

        [Test]
        public void TakeDamage_ReducesHealth()
        {
            var health = new Health(100f);

            bool killed = health.TakeDamage(30f);

            Assert.That(health.Current, Is.EqualTo(70f));
            Assert.That(killed, Is.False);
        }

        [Test]
        public void TakeDamage_ClampsAtZero_AndReportsTheKillOnce()
        {
            var health = new Health(20f);

            bool firstHit = health.TakeDamage(50f);
            bool secondHit = health.TakeDamage(10f);

            Assert.That(health.Current, Is.EqualTo(0f));
            Assert.That(health.IsDead, Is.True);
            Assert.That(firstHit, Is.True, "The killing hit reports the kill.");
            Assert.That(secondHit, Is.False, "Hits on a dead target must not report a second kill.");
        }

        [Test]
        public void Heal_ClampsAtMax()
        {
            var health = new Health(100f);
            health.TakeDamage(10f);

            health.Heal(50f);

            Assert.That(health.Current, Is.EqualTo(100f));
        }

        [Test]
        public void Heal_DoesNothingWhenDead()
        {
            var health = new Health(10f);
            health.TakeDamage(10f);

            health.Heal(5f);

            Assert.That(health.IsDead, Is.True);
        }

        [Test]
        public void IncreaseMax_RaisesMaxAndHealsTheSameAmount()
        {
            var health = new Health(100f);
            health.TakeDamage(40f);

            health.IncreaseMax(15f);

            Assert.That(health.Max, Is.EqualTo(115f));
            Assert.That(health.Current, Is.EqualTo(75f));
        }

        [Test]
        public void Reset_RestoresFullHealthWithNewMax()
        {
            var health = new Health(20f);
            health.TakeDamage(20f);

            health.Reset(35f);

            Assert.That(health.Max, Is.EqualTo(35f));
            Assert.That(health.Current, Is.EqualTo(35f));
            Assert.That(health.IsDead, Is.False);
        }

        [Test]
        public void Revive_BringsTheDeadBackAtAFractionOfMax()
        {
            var health = new Health(120f);
            health.TakeDamage(500f);

            health.Revive(0.5f);

            Assert.That(health.IsDead, Is.False);
            Assert.That(health.Current, Is.EqualTo(60f));
        }

        [Test]
        public void Revive_DoesNothingWhileAlive()
        {
            var health = new Health(100f);
            health.TakeDamage(90f);

            health.Revive(0.5f);

            Assert.That(health.Current, Is.EqualTo(10f));
        }
    }
}
