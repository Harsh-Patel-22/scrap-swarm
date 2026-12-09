using NUnit.Framework;
using ScrapSwarm.Gameplay;

namespace ScrapSwarm.Tests
{
    public class HeatModelTests
    {
        private const float Tolerance = 1e-4f;

        private HeatModel heat;

        [SetUp]
        public void SetUp()
        {
            heat = new HeatModel();
        }

        // ---------- Heat per shot ----------

        [Test]
        public void AddHeat_AddsTheShotsHeat()
        {
            heat.AddHeat(4f);
            heat.AddHeat(8f);

            Assert.AreEqual(12f, heat.Heat, Tolerance);
        }

        [Test]
        public void AddHeat_IgnoresZeroAndNegative()
        {
            heat.AddHeat(0f);
            heat.AddHeat(-5f);

            Assert.AreEqual(0f, heat.Heat, Tolerance);
        }

        // ---------- Cooling ----------

        [Test]
        public void Tick_CoolsTwentyPerSecond()
        {
            heat.AddHeat(50f);

            heat.Tick(1f);

            Assert.AreEqual(30f, heat.Heat, Tolerance);
        }

        [Test]
        public void Tick_NeverCoolsBelowZero()
        {
            heat.AddHeat(10f);

            heat.Tick(5f);

            Assert.AreEqual(0f, heat.Heat, Tolerance);
        }

        [Test]
        public void Tick_CoolingMultiplierSpeedsUpCooling()
        {
            heat.CoolingMultiplier = 1.5f; // e.g. Coolant Pump at level 3 and some Cryo Core
            heat.AddHeat(50f);

            heat.Tick(1f);

            Assert.AreEqual(20f, heat.Heat, Tolerance);
        }

        // ---------- Overheat ----------

        [Test]
        public void ReachingMaxHeat_Overheats_AndClampsHeatAt100()
        {
            heat.AddHeat(96f);

            bool overheated = heat.AddHeat(8f);

            Assert.IsTrue(overheated);
            Assert.IsTrue(heat.IsOverheated);
            Assert.IsFalse(heat.CanFire);
            Assert.AreEqual(HeatModel.MaxHeat, heat.Heat, Tolerance);
        }

        [Test]
        public void AddHeat_ReturnsTrueOnlyOnTheShotThatOverheats()
        {
            Assert.IsFalse(heat.AddHeat(99f));
            Assert.IsTrue(heat.AddHeat(1f));
            Assert.IsFalse(heat.AddHeat(5f), "already overheated");
        }

        [Test]
        public void WhileOverheated_HeatStaysFull_AndShotsAddNothing()
        {
            heat.AddHeat(100f);

            heat.Tick(1f);
            heat.AddHeat(10f);

            Assert.AreEqual(HeatModel.MaxHeat, heat.Heat, Tolerance);
        }

        [Test]
        public void Overheat_LastsTwoAndAHalfSeconds_ThenHeatResetsToZero()
        {
            heat.AddHeat(100f);

            heat.Tick(2.4f);
            Assert.IsTrue(heat.IsOverheated, "still locked at 2.4 s");

            heat.Tick(0.2f);
            Assert.IsFalse(heat.IsOverheated, "unlocked after 2.5 s");
            Assert.IsTrue(heat.CanFire);
            Assert.AreEqual(0f, heat.Heat, Tolerance);
        }

        // ---------- Vent ----------

        [Test]
        public void Vent_FailsBelowFortyHeat()
        {
            heat.AddHeat(39f);

            Assert.IsFalse(heat.CanVent);
            Assert.IsFalse(heat.TryVent(out _));
            Assert.AreEqual(39f, heat.Heat, Tolerance, "a failed vent keeps the heat");
        }

        [Test]
        public void Vent_WorksAtFortyHeat_AndDumpsAllHeat()
        {
            heat.AddHeat(40f);

            bool vented = heat.TryVent(out VentBlast blast);

            Assert.IsTrue(vented);
            Assert.AreEqual(40f, blast.Heat, Tolerance);
            Assert.AreEqual(0f, heat.Heat, Tolerance);
        }

        [Test]
        public void Vent_HasAThreeSecondCooldown()
        {
            heat.AddHeat(50f);
            heat.TryVent(out _);

            heat.Tick(2.9f);
            heat.AddHeat(60f);
            Assert.IsFalse(heat.TryVent(out _), "still cooling down at 2.9 s");

            heat.Tick(0.2f); // 0.2, not 0.1: 2.9 + 0.1 can land a hair under 3.0 in float maths
            Assert.IsTrue(heat.TryVent(out _), "ready again after 3 s");
        }

        [Test]
        public void Vent_IsBlockedWhileOverheated()
        {
            heat.AddHeat(100f);

            Assert.IsFalse(heat.CanVent);
            Assert.IsFalse(heat.TryVent(out _));
            Assert.IsTrue(heat.IsOverheated, "the lockout still runs its course");
        }

        [TestCase(0f, 2f, 0f)]
        [TestCase(40f, 3.6f, 24f)]
        [TestCase(50f, 4f, 30f)]
        [TestCase(99f, 5.96f, 59.4f)]
        public void VentFormula_RadiusIs2PlusHeatTimes004_DamageIsHeatTimes06(float heatValue, float radius, float damage)
        {
            Assert.AreEqual(radius, HeatModel.VentRadius(heatValue), Tolerance);
            Assert.AreEqual(damage, HeatModel.VentDamage(heatValue), Tolerance);
        }

        [Test]
        public void VentBlast_UsesTheHeatBeforeVenting()
        {
            heat.AddHeat(75f);

            heat.TryVent(out VentBlast blast);

            Assert.AreEqual(HeatModel.VentRadius(75f), blast.Radius, Tolerance);
            Assert.AreEqual(HeatModel.VentDamage(75f), blast.Damage, Tolerance);
        }

        [Test]
        public void ForceVent_IsAFullSizeBlastWhateverTheHeat()
        {
            heat.AddHeat(10f); // well under the vent threshold

            VentBlast blast = heat.ForceVent();

            Assert.AreEqual(HeatModel.VentRadius(HeatModel.MaxHeat), blast.Radius, Tolerance);
            Assert.AreEqual(HeatModel.VentDamage(HeatModel.MaxHeat), blast.Damage, Tolerance);
            Assert.AreEqual(0f, heat.Heat, Tolerance);
        }

        [Test]
        public void ForceVent_EndsAnOverheatAndStartsNoCooldown()
        {
            heat.AddHeat(100f);

            heat.ForceVent();

            Assert.IsFalse(heat.IsOverheated);
            Assert.IsTrue(heat.CanFire);
            Assert.AreEqual(0f, heat.VentCooldownLeft, Tolerance);
        }
    }
}
