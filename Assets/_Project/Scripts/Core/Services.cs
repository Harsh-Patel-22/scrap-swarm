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
    /// services (save now; audio, ads and analytics later) don't need more.
    /// </summary>
    public static class Services
    {
        private static SaveService save;
        private static AudioService audio;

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

        /// <summary>Creates the services and their persistent root object. Does nothing if they already exist.</summary>
        public static void Initialize()
        {
            if (save != null)
            {
                return;
            }

            save = new SaveService(new SaveSystem(Application.persistentDataPath));

            // A persistent object for the things a plain class can't do: app pause/quit callbacks and event listeners.
            var root = new GameObject("[Services]");
            root.AddComponent<ServiceRoot>();
            audio = root.AddComponent<AudioService>();
            Object.DontDestroyOnLoad(root);
        }

        // Static fields survive between Play sessions when domain reload is off; start each session fresh.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            save = null;
            audio = null;
        }
    }
}
