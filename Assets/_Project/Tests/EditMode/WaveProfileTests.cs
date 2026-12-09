using NUnit.Framework;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Tests
{
    public class WaveProfileTests
    {
        private WaveProfile profile;
        private EnemyData drone;
        private EnemyData dasher;
        private EnemyData gunner;

        [SetUp]
        public void SetUp()
        {
            drone = ScriptableObject.CreateInstance<EnemyData>();
            dasher = ScriptableObject.CreateInstance<EnemyData>();
            gunner = ScriptableObject.CreateInstance<EnemyData>();

            profile = ScriptableObject.CreateInstance<WaveProfile>();
            profile.enemies = new[]
            {
                new SpawnEntry { enemy = drone, startTime = 0f, weight = 10f },
                new SpawnEntry { enemy = dasher, startTime = 45f, weight = 4f },
                new SpawnEntry { enemy = gunner, startTime = 105f, weight = 3f },
            };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(profile);
            Object.DestroyImmediate(drone);
            Object.DestroyImmediate(dasher);
            Object.DestroyImmediate(gunner);
        }

        [Test]
        public void BeforeFirstUnlock_OnlyDronesSpawn()
        {
            for (float roll = 0f; roll < 1f; roll += 0.05f)
            {
                Assert.AreSame(drone, profile.PickEnemy(44.9f, roll));
            }
        }

        [Test]
        public void DashersJoinAt45Seconds()
        {
            // Weights 10 + 4: rolls in [10/14, 1) pick the dasher.
            Assert.AreSame(drone, profile.PickEnemy(45f, 0.70f));
            Assert.AreSame(dasher, profile.PickEnemy(45f, 0.72f));
        }

        [Test]
        public void GunnersJoinAt105Seconds()
        {
            Assert.AreNotSame(gunner, profile.PickEnemy(104f, 0.99f));
            Assert.AreSame(gunner, profile.PickEnemy(105f, 0.99f));
        }

        [Test]
        public void RollOfOne_StillReturnsAnUnlockedEnemy()
        {
            Assert.AreSame(dasher, profile.PickEnemy(60f, 1f));
        }

        [Test]
        public void NothingUnlocked_ReturnsNull()
        {
            profile.enemies = new[] { new SpawnEntry { enemy = dasher, startTime = 45f, weight = 4f } };

            Assert.IsNull(profile.PickEnemy(10f, 0.5f));
        }
    }
}
