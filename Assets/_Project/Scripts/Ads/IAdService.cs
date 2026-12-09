using System;

namespace ScrapSwarm.Ads
{
    /// <summary>
    /// Rewarded video ads (spec 4.11). The game only talks to this interface, so the mock (Editor and Web) and a
    /// real SDK (Android, M8) swap without touching gameplay code.
    /// </summary>
    public interface IAdService
    {
        /// <summary>An ad is loaded and can be shown now. Placements hide their button when this is false.</summary>
        bool IsRewardedReady { get; }

        /// <summary>
        /// Shows a rewarded ad. <paramref name="onComplete"/> gets true only if the player watched it to the end
        /// and earned the reward; false if it failed, wasn't ready or was skipped.
        /// </summary>
        void ShowRewarded(Action<bool> onComplete);
    }
}
