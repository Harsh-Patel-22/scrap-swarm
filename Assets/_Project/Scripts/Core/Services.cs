using ScrapSwarm.Ads;
using ScrapSwarm.Analytics;
using ScrapSwarm.Audio;
using ScrapSwarm.Save;
using UnityEngine;

namespace ScrapSwarm.Core
{
    /// <summary>
    /// The game's long-lived services, created once and kept across scene loads (spec 5).
    /// Bootstrap creates them in the Boot scene. If Play is pressed in another scene in the Editor, the first
    /// use creates them instead, so every scene can be tested on its own.
    /// A small static locator rather than a DI framework: the spec asks for no extra packages, and four
    /// services (save, audio, ads, analytics) don't need more. Ads and analytics are exposed as interfaces,
    /// so the mock ad service and the debug analytics can be replaced without touching their callers.
    /// </summary>
    public static class Services
    {
        private static SaveService save;
        private static AudioService audio;
        private static IAdService ads;
        private static IAnalyticsService analytics;

        public static SaveService Save
        {
            get
            {
                Initialize();
                return save;
            }
        }

        public static AudioService Audio
        {
            get
            {
                Initialize();
                return audio;
            }
        }

        public static IAdService Ads
        {
            get
            {
                Initialize();
                return ads;
            }
        }

        public static IAnalyticsService Analytics
        {
            get
            {
                Initialize();
                return analytics;
            }
        }

        /// <summary>Creates the services and their persistent root object. Does nothing if they already exist.</summary>
        public static void Initialize()
        {
            if (save != null)
            {
                return;
            }

            save = new SaveService(new SaveSystem(Application.persistentDataPath));
            analytics = new DebugAnalyticsService();

            // A persistent object for the things a plain class can't do: app pause/quit callbacks and event listeners.
            var root = new GameObject("[Services]");
            root.AddComponent<ServiceRoot>();
            audio = root.AddComponent<AudioService>();
            root.AddComponent<AnalyticsReporter>();

            // Real AdMob ads only in Android players built with ADS_REAL; the mock in the Editor, on the Web and
            // in Android builds without the define (spec 4.11).
#if ADS_REAL && UNITY_ANDROID && !UNITY_EDITOR
            ads = root.AddComponent<AdMobAdService>();
#else
            ads = root.AddComponent<MockAdService>();
#endif
            Object.DontDestroyOnLoad(root);
        }

        // Static fields survive between Play sessions when domain reload is off; start each session fresh.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            save = null;
            audio = null;
            ads = null;
            analytics = null;
        }
    }
}
