using ScrapSwarm.Core;
using TMPro;
using UnityEngine;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// The "m:ss" run timer. Digits are written into a reused char buffer instead of building a string,
    /// so the timer never allocates garbage.
    /// </summary>
    public class RunTimerView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        private readonly char[] buffer = new char[8];

        private void OnEnable() => GameEvents.OnRunTimerTick += Show;

        private void OnDisable() => GameEvents.OnRunTimerTick -= Show;

        private void Show(int totalSeconds)
        {
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            int length = 0;

            if (minutes >= 10)
            {
                buffer[length++] = (char)('0' + minutes / 10 % 10);
            }

            buffer[length++] = (char)('0' + minutes % 10);
            buffer[length++] = ':';
            buffer[length++] = (char)('0' + seconds / 10);
            buffer[length++] = (char)('0' + seconds % 10);

            label.SetCharArray(buffer, 0, length);
        }
    }
}
