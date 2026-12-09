using UnityEngine;

namespace ScrapSwarm.Core
{
    /// <summary>
    /// A short vibration on Android, if the player has vibration turned on (Settings). Does nothing elsewhere.
    /// </summary>
    public static class Haptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject vibrator;
        private static bool lookedUp;
#endif

        public static void Pulse(int milliseconds)
        {
            if (!Services.Save.Data.settings.vibration)
            {
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            // Handheld.Vibrate() has a fixed, long buzz. Android's Vibrator service takes a length, so a hit can be a short tick.
            // The service is looked up once and cached. Each call still allocates a little for the Java call,
            // which is fine: the player can be hit at most twice a second (i-frames).
            if (!lookedUp)
            {
                lookedUp = true;
                try
                {
                    using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                    {
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[Haptics] No vibrator service, using Handheld.Vibrate: " + e.Message);
                }
            }

            if (vibrator != null)
            {
                vibrator.Call("vibrate", (long)milliseconds);
            }
            else
            {
                // Also the reason Unity adds the VIBRATE permission to the Android manifest: it looks for this call.
                Handheld.Vibrate();
            }
#endif
        }
    }
}
