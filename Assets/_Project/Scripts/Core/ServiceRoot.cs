using ScrapSwarm.Progression;
using UnityEngine;

namespace ScrapSwarm.Core
{
    /// <summary>
    /// The persistent [Services] object. Banks each finished run into the save and writes the save when the
    /// app is paused or closed (on Android, "paused" may be the last moment the app gets before it's killed).
    /// </summary>
    public class ServiceRoot : MonoBehaviour
    {
        private void OnEnable() => GameEvents.OnRunEnded += HandleRunEnded;

        private void OnDisable() => GameEvents.OnRunEnded -= HandleRunEnded;

        private static void HandleRunEnded(RunSummary run)
        {
            RunRecord.Apply(Services.Save.Data, run);
            Services.Save.Save();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                Services.Save.Save();
            }
        }

        private void OnApplicationQuit() => Services.Save.Save();
    }
}
