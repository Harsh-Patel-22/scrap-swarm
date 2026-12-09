using NUnit.Framework;
using ScrapSwarm.Progression;
using ScrapSwarm.Save;

namespace ScrapSwarm.Tests
{
    public class ShopModelTests
    {
        private const string Item = "hull_plating";

        [TestCase(0, 50)]
        [TestCase(1, 80)]
        [TestCase(2, 128)]
        [TestCase(3, 205)]  // 204.8 rounds up
        [TestCase(4, 328)]  // 327.68 rounds up
        public void CostForLevel_IsRound50Times1Point6PowerN(int level, int expected)
        {
            Assert.That(ShopModel.CostForLevel(level), Is.EqualTo(expected));
        }

        [Test]
        public void TryBuy_SpendsCoinsAndRaisesLevel()
        {
            var save = new SaveData { coins = 200 };
            var shop = new ShopModel(save);

            Assert.That(shop.TryBuy(Item, 5), Is.True);

            Assert.That(save.coins, Is.EqualTo(150));
            Assert.That(shop.GetLevel(Item), Is.EqualTo(1));
            Assert.That(shop.NextCost(Item), Is.EqualTo(80));
        }

        [Test]
        public void TryBuy_WithExactlyEnoughCoins_Works()
        {
            var shop = new ShopModel(new SaveData { coins = 50 });

            Assert.That(shop.TryBuy(Item, 5), Is.True);
            Assert.That(shop.Coins, Is.EqualTo(0));
        }

        [Test]
        public void CannotBuy_WithoutEnoughCoins()
        {
            var save = new SaveData { coins = 49 };
            var shop = new ShopModel(save);

            Assert.That(shop.CanBuy(Item, 5), Is.False);
            Assert.That(shop.TryBuy(Item, 5), Is.False);
            Assert.That(save.coins, Is.EqualTo(49));
            Assert.That(shop.GetLevel(Item), Is.EqualTo(0));
        }

        [Test]
        public void CannotBuy_AtMaxLevel()
        {
            var save = new SaveData { coins = 100000 };
            save.SetShopLevel(Item, 5);
            var shop = new ShopModel(save);

            Assert.That(shop.IsMaxed(Item, 5), Is.True);
            Assert.That(shop.TryBuy(Item, 5), Is.False);
            Assert.That(save.coins, Is.EqualTo(100000));
        }

        [Test]
        public void MaxLevel_IsPerItem()
        {
            // The Reroll Chip stops at 3.
            var save = new SaveData { coins = 100000 };
            var shop = new ShopModel(save);

            for (int i = 0; i < 5; i++)
            {
                shop.TryBuy("reroll_chip", 3);
            }

            Assert.That(shop.GetLevel("reroll_chip"), Is.EqualTo(3));
        }

        [Test]
        public void BuyingAllFiveLevels_Costs791Coins()
        {
            var save = new SaveData { coins = 791 }; // 50 + 80 + 128 + 205 + 328
            var shop = new ShopModel(save);

            for (int i = 0; i < 5; i++)
            {
                Assert.That(shop.TryBuy(Item, 5), Is.True);
            }

            Assert.That(save.coins, Is.EqualTo(0));
            Assert.That(shop.IsMaxed(Item, 5), Is.True);
        }
    }
}
