using System;
using System.Collections.Generic;
using NUnit.Framework;
using ScrapSwarm.Data;
using ScrapSwarm.Progression;

namespace ScrapSwarm.Tests
{
    public class UpgradeRollerTests
    {
        private const int Seed = 12345;

        private static UpgradeCandidate Passive(string id, int level = 0, Rarity rarity = Rarity.Common)
            => new UpgradeCandidate(id, UpgradeKind.Passive, rarity, level, 5);

        private static UpgradeCandidate Weapon(string id, int level, Rarity rarity = Rarity.Common)
            => new UpgradeCandidate(id, UpgradeKind.Weapon, rarity, level, 5);

        private static List<UpgradeOffer> Roll(List<UpgradeCandidate> candidates, int ownedWeapons, int seed = Seed)
        {
            var results = new List<UpgradeOffer>();
            new UpgradeRoller(new Random(seed)).Roll(candidates, ownedWeapons, results);
            return results;
        }

        private static List<UpgradeCandidate> ManyPassives(int count)
        {
            var list = new List<UpgradeCandidate>();
            for (int i = 0; i < count; i++)
            {
                list.Add(Passive("p" + i));
            }

            return list;
        }

        [Test]
        public void AlwaysReturnsThreeOptions()
        {
            Assert.That(Roll(ManyPassives(8), 1).Count, Is.EqualTo(UpgradeRoller.OptionCount));
            Assert.That(Roll(new List<UpgradeCandidate>(), 1).Count, Is.EqualTo(UpgradeRoller.OptionCount));
        }

        [Test]
        public void OptionsAreDistinct()
        {
            // Many seeds, so a duplicate would show up if the roller could produce one.
            for (int seed = 0; seed < 200; seed++)
            {
                List<UpgradeOffer> offers = Roll(ManyPassives(5), 1, seed);
                var ids = new HashSet<string>();
                foreach (UpgradeOffer offer in offers)
                {
                    Assert.That(ids.Add(offer.Id), Is.True, "Duplicate option " + offer.Id + " with seed " + seed);
                }
            }
        }

        [Test]
        public void ExcludesOptionsAtMaxLevel()
        {
            var candidates = new List<UpgradeCandidate>
            {
                Passive("maxed1", level: 5),
                Passive("maxed2", level: 5),
                Passive("open1", level: 0),
                Passive("open2", level: 4),
                Passive("maxed3", level: 5),
                Passive("open3", level: 2),
            };

            for (int seed = 0; seed < 50; seed++)
            {
                foreach (UpgradeOffer offer in Roll(candidates, 1, seed))
                {
                    Assert.That(offer.Id, Does.StartWith("open"));
                }
            }
        }

        [Test]
        public void NewWeapons_ExcludedWhenFourAreOwned()
        {
            var candidates = new List<UpgradeCandidate>
            {
                Weapon("ownedWeapon", level: 1),
                Weapon("newWeapon1", level: 0),
                Weapon("newWeapon2", level: 0),
                Passive("passive"),
            };

            for (int seed = 0; seed < 50; seed++)
            {
                foreach (UpgradeOffer offer in Roll(candidates, ownedWeapons: 4, seed))
                {
                    Assert.That(offer.Type, Is.Not.EqualTo(OfferType.NewWeapon));
                }
            }
        }

        [Test]
        public void NewWeapons_OfferedWhenFewerThanFourAreOwned()
        {
            var candidates = new List<UpgradeCandidate> { Weapon("newWeapon", level: 0) };

            List<UpgradeOffer> offers = Roll(candidates, ownedWeapons: 3);

            Assert.That(offers[0].Type, Is.EqualTo(OfferType.NewWeapon));
            Assert.That(offers[0].Id, Is.EqualTo("newWeapon"));
            Assert.That(offers[0].FromLevel, Is.EqualTo(0));
        }

        [Test]
        public void OwnedWeapons_AreOfferedAsLevelUps()
        {
            var candidates = new List<UpgradeCandidate> { Weapon("blaster", level: 2) };

            List<UpgradeOffer> offers = Roll(candidates, ownedWeapons: 4);

            Assert.That(offers[0].Type, Is.EqualTo(OfferType.WeaponLevelUp));
            Assert.That(offers[0].FromLevel, Is.EqualTo(2));
        }

        [Test]
        public void FewerThanThreeValid_FillsWithCoinsThenHeal()
        {
            var candidates = new List<UpgradeCandidate> { Passive("only"), Passive("maxed", level: 5) };

            List<UpgradeOffer> offers = Roll(candidates, 1);

            Assert.That(offers[0].Id, Is.EqualTo("only"));
            Assert.That(offers[1].Type, Is.EqualTo(OfferType.Coins));
            Assert.That(offers[2].Type, Is.EqualTo(OfferType.Heal));
        }

        [Test]
        public void NoValidOptions_AllSlotsAreFallbacks()
        {
            List<UpgradeOffer> offers = Roll(new List<UpgradeCandidate> { Passive("maxed", level: 5) }, 1);

            Assert.That(offers[0].Type, Is.EqualTo(OfferType.Coins));
            Assert.That(offers[1].Type, Is.EqualTo(OfferType.Heal));
            Assert.That(offers[2].Type, Is.EqualTo(OfferType.Coins));
        }

        [Test]
        public void SameSeed_GivesSameOptions()
        {
            List<UpgradeCandidate> candidates = ManyPassives(8);

            List<UpgradeOffer> first = Roll(candidates, 1, seed: 99);
            List<UpgradeOffer> second = Roll(candidates, 1, seed: 99);

            for (int i = 0; i < UpgradeRoller.OptionCount; i++)
            {
                Assert.That(second[i].Id, Is.EqualTo(first[i].Id));
            }
        }

        [Test]
        public void RarityWeights_CommonAppearsAboutSixTimesAsOftenAsEpic()
        {
            // 10 commons (weight 60 each) and 10 epics (weight 10 each): the first card should be common
            // 600 / 700 ≈ 85.7 % of the time. Fixed seed, so the result is stable; the range allows for sampling noise.
            var candidates = new List<UpgradeCandidate>();
            for (int i = 0; i < 10; i++)
            {
                candidates.Add(Passive("common" + i, rarity: Rarity.Common));
                candidates.Add(Passive("epic" + i, rarity: Rarity.Epic));
            }

            var roller = new UpgradeRoller(new Random(Seed));
            var results = new List<UpgradeOffer>();
            const int rolls = 5000;
            int commonFirst = 0;

            for (int i = 0; i < rolls; i++)
            {
                roller.Roll(candidates, 1, results);
                if (results[0].Id.StartsWith("common"))
                {
                    commonFirst++;
                }
            }

            float share = commonFirst / (float)rolls;
            Assert.That(share, Is.InRange(0.82f, 0.89f));
        }
    }
}
