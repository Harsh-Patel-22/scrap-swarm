#if ADS_REAL
using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using UnityEngine;

// The game's own placement helper in this namespace is also called RewardedAd, and inside ScrapSwarm.Ads that
// name wins. The alias makes it clear which one is the plugin's ad object.
using GoogleRewardedAd = GoogleMobileAds.Api.RewardedAd;

namespace ScrapSwarm.Ads
{
    /// <summary>
    /// Real rewarded ads through the Google Mobile Ads Unity plugin (AdMob), used on Android when the ADS_REAL
    /// define is set (spec 4.11, M8). It keeps one rewarded ad loaded: load at start, show on request, load the
    /// next one as soon as it closes, and retry a failed load after a short wait.
    /// The plugin raises its callbacks on a background thread, so each one is queued and run in Update on the
    /// main thread, where touching Unity objects (and the game's callbacks) is safe.
    /// </summary>
    public class AdMobAdService : MonoBehaviour, IAdService
    {
        // Google's sample rewarded ad unit for Android: it always serves test ads, so it's safe to ship in a
        // portfolio build. Never commit a real ad unit ID (spec 4.11).
        private const string RewardedAdUnitId = "ca-app-pub-3940256099942544/5224354917";

        // Seconds to wait before loading again after a failed load (no network, no fill).
        private const float RetryDelay = 15f;

        private readonly List<Action> mainThreadQueue = new List<Action>();
        private readonly List<Action> running = new List<Action>();

        private GoogleRewardedAd rewardedAd;
        private Action<bool> onComplete;
        private bool initialized;
        private bool loading;
        private bool rewardEarned;
        private float nextLoadTime;

        // CanShowAd: a loaded ad can expire (after about an hour), so ask the ad itself, not just "is it loaded".
        public bool IsRewardedReady => rewardedAd != null && rewardedAd.CanShowAd() && onComplete == null;

        private void Start()
        {
            // Each step logs once, so a phone's log (adb logcat -s Unity) shows how far the ad pipeline got.
            Debug.Log("[Ads] Initializing Google Mobile Ads.");
            MobileAds.Initialize(status => RunOnMainThread(() =>
            {
                Debug.Log("[Ads] Google Mobile Ads initialized.");
                initialized = true;
                Load();
            }));
        }

        public void ShowRewarded(Action<bool> onComplete)
        {
            if (!IsRewardedReady)
            {
                onComplete?.Invoke(false);
                return;
            }

            this.onComplete = onComplete;
            rewardEarned = false;

            // The reward callback fires when the player has watched enough; the reward is given when the ad closes.
            rewardedAd.Show(reward => RunOnMainThread(() => rewardEarned = true));
        }

        private void Update()
        {
            RunQueued();

            if (initialized && rewardedAd == null && !loading && Time.unscaledTime >= nextLoadTime)
            {
                Load();
            }
        }

        private void Load()
        {
            if (loading || rewardedAd != null)
            {
                return;
            }

            loading = true;
            Debug.Log("[Ads] Loading a rewarded ad.");
            GoogleRewardedAd.Load(RewardedAdUnitId, new AdRequest(), (ad, error) => RunOnMainThread(() => HandleLoaded(ad, error)));
        }

        private void HandleLoaded(GoogleRewardedAd ad, LoadAdError error)
        {
            loading = false;
            if (error != null || ad == null)
            {
                Debug.LogWarning("[Ads] Rewarded ad failed to load: " + (error != null ? error.GetMessage() : "no ad") +
                                 ". Retrying in " + RetryDelay + " s.");
                nextLoadTime = Time.unscaledTime + RetryDelay;
                return;
            }

            Debug.Log("[Ads] Rewarded ad loaded and ready.");
            rewardedAd = ad;
            rewardedAd.OnAdFullScreenContentClosed += () => RunOnMainThread(() => Finish(rewardEarned));
            rewardedAd.OnAdFullScreenContentFailed += adError => RunOnMainThread(() =>
            {
                Debug.LogWarning("[Ads] Rewarded ad failed to show: " + adError.GetMessage());
                Finish(false);
            });
        }

        private void Finish(bool rewarded)
        {
            // A rewarded ad can only be shown once: drop it, and Update loads the next one.
            if (rewardedAd != null)
            {
                rewardedAd.Destroy();
                rewardedAd = null;
            }

            Action<bool> callback = onComplete;
            onComplete = null;
            callback?.Invoke(rewarded);
        }

        private void OnDestroy()
        {
            if (rewardedAd != null)
            {
                rewardedAd.Destroy();
            }
        }

        // Called from the plugin's background thread.
        private void RunOnMainThread(Action action)
        {
            lock (mainThreadQueue)
            {
                mainThreadQueue.Add(action);
            }
        }

        private void RunQueued()
        {
            lock (mainThreadQueue)
            {
                if (mainThreadQueue.Count == 0)
                {
                    return;
                }

                running.AddRange(mainThreadQueue);
                mainThreadQueue.Clear();
            }

            // Run outside the lock, in the order the plugin raised them (the reward comes before the close).
            // One failing callback is logged and skipped: an exception escaping here would leave the list
            // uncleared and re-run the same callbacks every frame.
            for (int i = 0; i < running.Count; i++)
            {
                try
                {
                    running[i]();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }

            running.Clear();
        }
    }
}
#endif
