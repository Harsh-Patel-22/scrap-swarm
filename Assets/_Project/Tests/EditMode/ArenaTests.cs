using NUnit.Framework;
using ScrapSwarm.Gameplay;
using UnityEngine;

namespace ScrapSwarm.Tests
{
    public class ArenaTests
    {
        [Test]
        public void Clamp_LeavesInsidePointsAlone()
        {
            var point = new Vector2(3f, -7f);

            Assert.That(Arena.Clamp(point), Is.EqualTo(point));
        }

        [Test]
        public void Clamp_PullsOutsidePointsToTheEdge()
        {
            Vector2 clamped = Arena.Clamp(new Vector2(100f, -100f));

            Assert.That(clamped, Is.EqualTo(new Vector2(Arena.HalfSize, -Arena.HalfSize)));
        }

        [Test]
        public void Clamp_KeepsABodyOfGivenRadiusFullyInside()
        {
            Vector2 clamped = Arena.Clamp(new Vector2(25f, 0f), 0.5f);

            Assert.That(clamped.x, Is.EqualTo(Arena.HalfSize - 0.5f));
        }
    }
}
