using System;
using ScrapSwarm.Analytics;
using ScrapSwarm.Core;

namespace ScrapSwarm.Ads
{
    /// <summary>
    /// The game's rewarded placements (spec 4.11) and the one place that shows them, so every placement is
    /// logged the same way. Both are opt-in: the player chooses to watch, and the button only appears when an ad
    /// is ready.
    /// </summary>
    public static class RewardedAd
    {
        /// <summary>Once per run, on death: back to 50 % HP with a free vent shockwave.</summary>
        public const string Revive = "revive";

        /// <summary>On the end screen: the run's coins are banked a second time.</summary>
        public const string DoubleCoins = "double_coins";

        public static bool IsReady => Services.Ads.IsRewardedReady;

        /// <summary>Shows an ad for <paramref name="placement"/>; the callback gets true if the reward was earned.</summary>
        public static void Show(string placement, Action<bool> onComplete)
        {
            Services.Ads.ShowRewarded(rewarded =>
            {
                if (rewarded)
                {
                    Services.Analytics.LogEvent("ad_rewarded", new AnalyticsParam("placement", placement));
                }

                onComplete?.Invoke(rewarded);
            });
        }
    }
}
