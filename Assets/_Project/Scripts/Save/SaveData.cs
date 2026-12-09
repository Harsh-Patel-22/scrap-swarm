using System;
using System.Collections.Generic;

namespace ScrapSwarm.Save
{
    /// <summary>
    /// Everything that persists between runs, written as JSON by SaveSystem (spec 4.10).
    /// Plain serializable fields because JsonUtility only writes public fields; no logic lives here
    /// except small lookups, so the format stays easy to read in the file.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>
        /// Bump when the format changes, and add a step to SaveSystem.Migrate.
        /// Version 0 means "written before the version field existed".
        /// </summary>
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int coins;
        public List<ShopLevel> shopLevels = new List<ShopLevel>();
        public SettingsData settings = new SettingsData();
        public StatsData stats = new StatsData();

        /// <summary>The level bought for a shop item, 0 if never bought. A list scan: there are only 5 items.</summary>
        public int GetShopLevel(string id)
        {
            foreach (ShopLevel entry in shopLevels)
            {
                if (entry.id == id)
                {
                    return entry.level;
                }
            }

            return 0;
        }

        public void SetShopLevel(string id, int level)
        {
            foreach (ShopLevel entry in shopLevels)
            {
                if (entry.id == id)
                {
                    entry.level = level;
                    return;
                }
            }

            shopLevels.Add(new ShopLevel { id = id, level = level });
        }
    }

    /// <summary>
    /// One shop item's level. A list of id/level pairs rather than a dictionary because JsonUtility
    /// can't write dictionaries; ids (not list positions) keep saves valid if the shop's order changes.
    /// </summary>
    [Serializable]
    public class ShopLevel
    {
        public string id;
        public int level;
    }

    [Serializable]
    public class SettingsData
    {
        public float musicVolume = 0.8f;
        public float sfxVolume = 0.8f;
        public bool vibration = true;
        public bool showFps;
    }

    [Serializable]
    public class StatsData
    {
        public int runs;
        public int wins;

        /// <summary>Longest run in whole seconds.</summary>
        public int bestTime;

        public int totalKills;
    }
}
