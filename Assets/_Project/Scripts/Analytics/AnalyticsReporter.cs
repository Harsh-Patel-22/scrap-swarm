using ScrapSwarm.Core;
using UnityEngine;

namespace ScrapSwarm.Analytics
{
    /// <summary>
    /// Turns gameplay events into analytics events (spec 4.12), so gameplay code never calls analytics itself.
    /// Lives on the persistent [Services] object. Ad rewards are logged where ads are shown (RewardedAd).
    /// </summary>
    public class AnalyticsReporter : MonoBehaviour
    {
        private void OnEnable()
        {
            GameEvents.OnRunStarted += HandleRunStarted;
            GameEvents.OnUpgradePicked += HandleUpgradePicked;
            GameEvents.OnVented += HandleVented;
            GameEvents.OnOverheated += HandleOverheated;
            GameEvents.OnRunEnded += HandleRunEnded;
        }

        private void OnDisable()
        {
            GameEvents.OnRunStarted -= HandleRunStarted;
            GameEvents.OnUpgradePicked -= HandleUpgradePicked;
            GameEvents.OnVented -= HandleVented;
            GameEvents.OnOverheated -= HandleOverheated;
            GameEvents.OnRunEnded -= HandleRunEnded;
        }

        private static IAnalyticsService Analytics => Services.Analytics;

        private static void HandleRunStarted() => Analytics.LogEvent("run_start");

        private static void HandleUpgradePicked(int level, string upgradeId) =>
            Analytics.LogEvent("level_up", new AnalyticsParam("level", level), new AnalyticsParam("pickedUpgradeId", upgradeId));

        // Includes the free vent a revive gives; those runs also log ad_rewarded {placement: revive}.
        private static void HandleVented(float heat) =>
            Analytics.LogEvent("vent_used", new AnalyticsParam("heat", Mathf.RoundToInt(heat)));

        private static void HandleOverheated() => Analytics.LogEvent("overheat");

        private static void HandleRunEnded(RunSummary run) =>
            Analytics.LogEvent("run_end",
                new AnalyticsParam("result", run.Victory ? "victory" : "defeat"),
                new AnalyticsParam("time", run.TimeSeconds),
                new AnalyticsParam("level", run.Level),
                new AnalyticsParam("kills", run.Kills));
    }
}
