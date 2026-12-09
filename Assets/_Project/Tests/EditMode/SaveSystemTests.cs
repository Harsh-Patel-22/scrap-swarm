using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ScrapSwarm.Save;
using UnityEngine;
using UnityEngine.TestTools;

namespace ScrapSwarm.Tests
{
    public class SaveSystemTests
    {
        private string directory;
        private SaveSystem system;

        [SetUp]
        public void SetUp()
        {
            // A fresh folder per test, so tests never touch the real save or each other.
            directory = Path.Combine(Path.GetTempPath(), "ScrapSwarmTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            system = new SaveSystem(directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void Load_WithNoFile_ReturnsDefaults()
        {
            SaveData data = system.Load();

            Assert.That(data.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(data.coins, Is.EqualTo(0));
            Assert.That(data.shopLevels, Is.Empty);
            Assert.That(data.settings.musicVolume, Is.EqualTo(0.8f));
            Assert.That(data.stats.runs, Is.EqualTo(0));
        }

        [Test]
        public void SaveThenLoad_RoundTripsEveryField()
        {
            var original = new SaveData { coins = 345 };
            original.SetShopLevel("hull_plating", 3);
            original.SetShopLevel("reroll_chip", 1);
            original.settings.musicVolume = 0.25f;
            original.settings.sfxVolume = 0.5f;
            original.settings.vibration = false;
            original.settings.showFps = true;
            original.stats.runs = 7;
            original.stats.wins = 2;
            original.stats.bestTime = 300;
            original.stats.totalKills = 1234;

            Assert.That(system.Save(original), Is.True);
            SaveData loaded = system.Load();

            Assert.That(loaded.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.coins, Is.EqualTo(345));
            Assert.That(loaded.GetShopLevel("hull_plating"), Is.EqualTo(3));
            Assert.That(loaded.GetShopLevel("reroll_chip"), Is.EqualTo(1));
            Assert.That(loaded.GetShopLevel("never_bought"), Is.EqualTo(0));
            Assert.That(loaded.settings.musicVolume, Is.EqualTo(0.25f));
            Assert.That(loaded.settings.sfxVolume, Is.EqualTo(0.5f));
            Assert.That(loaded.settings.vibration, Is.False);
            Assert.That(loaded.settings.showFps, Is.True);
            Assert.That(loaded.stats.runs, Is.EqualTo(7));
            Assert.That(loaded.stats.wins, Is.EqualTo(2));
            Assert.That(loaded.stats.bestTime, Is.EqualTo(300));
            Assert.That(loaded.stats.totalKills, Is.EqualTo(1234));
        }

        [Test]
        public void Save_LeavesOnlySaveJson_NoTempFile()
        {
            system.Save(new SaveData { coins = 1 });
            system.Save(new SaveData { coins = 2 }); // the second save replaces an existing file

            Assert.That(File.Exists(system.FilePath), Is.True);
            Assert.That(File.Exists(system.TempPath), Is.False);
            Assert.That(system.Load().coins, Is.EqualTo(2));
        }

        [Test]
        public void Load_CorruptFile_FallsBackToDefaultsWithAWarning()
        {
            File.WriteAllText(system.FilePath, "{ \"coins\": 50, this is not json");
            LogAssert.Expect(LogType.Warning, new Regex("corrupt"));

            SaveData data = null;
            Assert.DoesNotThrow(() => data = system.Load());

            Assert.That(data, Is.Not.Null);
            Assert.That(data.coins, Is.EqualTo(0));
            Assert.That(data.version, Is.EqualTo(SaveData.CurrentVersion));
        }

        [Test]
        public void Load_EmptyFile_FallsBackToDefaults()
        {
            File.WriteAllText(system.FilePath, "");
            LogAssert.Expect(LogType.Warning, new Regex("corrupt"));

            Assert.That(system.Load().coins, Is.EqualTo(0));
        }

        [Test]
        public void Load_CorruptFileButCompleteTemp_RecoversFromTemp()
        {
            // What a crash between "write save.tmp" and "swap it in" can leave behind.
            File.WriteAllText(system.FilePath, "{ broken");
            File.WriteAllText(system.TempPath, JsonUtility.ToJson(new SaveData { coins = 99 }));
            LogAssert.Expect(LogType.Warning, new Regex("recovered"));

            Assert.That(system.Load().coins, Is.EqualTo(99));
        }

        [Test]
        public void Load_HalfWrittenTemp_IsIgnoredWhenSaveJsonIsFine()
        {
            system.Save(new SaveData { coins = 40 });
            File.WriteAllText(system.TempPath, "{ \"coins\": 9999, \"sho"); // crash mid-write of the next save

            Assert.That(system.Load().coins, Is.EqualTo(40));
        }

        [Test]
        public void Load_VersionZeroFile_IsMigratedToCurrentVersion()
        {
            // A version 0 save: no "version" field and no settings or stats blocks.
            File.WriteAllText(system.FilePath,
                "{ \"coins\": 120, \"shopLevels\": [ { \"id\": \"cryo_core\", \"level\": 2 } ] }");

            SaveData data = system.Load();

            Assert.That(data.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(data.coins, Is.EqualTo(120));
            Assert.That(data.GetShopLevel("cryo_core"), Is.EqualTo(2));
            Assert.That(data.settings, Is.Not.Null);
            Assert.That(data.settings.sfxVolume, Is.EqualTo(0.8f));
            Assert.That(data.stats, Is.Not.Null);
        }

        [Test]
        public void Migrate_VersionZero_SetsVersionAndFillsMissingBlocks()
        {
            var old = new SaveData { version = 0, coins = 5, settings = null, stats = null, shopLevels = null };

            SaveData migrated = SaveSystem.Migrate(old);

            Assert.That(migrated.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(migrated.coins, Is.EqualTo(5));
            Assert.That(migrated.settings, Is.Not.Null);
            Assert.That(migrated.stats, Is.Not.Null);
            Assert.That(migrated.shopLevels, Is.Not.Null);
        }

        [Test]
        public void Migrate_CurrentVersion_KeepsData()
        {
            var data = new SaveData { coins = 77 };
            data.SetShopLevel("salvage_magnet", 4);

            SaveData migrated = SaveSystem.Migrate(data);

            Assert.That(migrated.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(migrated.coins, Is.EqualTo(77));
            Assert.That(migrated.GetShopLevel("salvage_magnet"), Is.EqualTo(4));
        }

        [Test]
        public void Migrate_CleansImpossibleValues()
        {
            var data = new SaveData { coins = -50 };
            data.SetShopLevel("hull_plating", -2);
            data.settings.musicVolume = 3f;

            SaveData migrated = SaveSystem.Migrate(data);

            Assert.That(migrated.coins, Is.EqualTo(0));
            Assert.That(migrated.GetShopLevel("hull_plating"), Is.EqualTo(0));
            Assert.That(migrated.settings.musicVolume, Is.EqualTo(1f));
        }

        [Test]
        public void SetShopLevel_UpdatesExistingEntryInsteadOfAddingAnother()
        {
            var data = new SaveData();
            data.SetShopLevel("cryo_core", 1);
            data.SetShopLevel("cryo_core", 2);

            Assert.That(data.shopLevels.Count, Is.EqualTo(1));
            Assert.That(data.GetShopLevel("cryo_core"), Is.EqualTo(2));
        }

        [Test]
        public void Delete_RemovesTheSave()
        {
            system.Save(new SaveData { coins = 10 });

            system.Delete();

            Assert.That(File.Exists(system.FilePath), Is.False);
            Assert.That(system.Load().coins, Is.EqualTo(0));
        }
    }
}
