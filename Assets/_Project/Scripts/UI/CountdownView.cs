using TMPro;
using UnityEngine;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// The big "3, 2, 1, GO!" in the middle of the screen. Each new text pops in large and settles.
    /// Uses unscaled time: the countdown runs while the game is frozen.
    /// </summary>
    public class CountdownView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private float popScale = 1.8f;
        [SerializeField] private float popTime = 0.25f;

        private float shownAt;
        private float hideAt;

        private void Awake()
        {
            label.gameObject.SetActive(false);
        }

        /// <summary>Shows <paramref name="text"/>; if <paramref name="hideAfter"/> is above 0, hides it that many seconds later.</summary>
        public void Show(string text, float hideAfter = 0f)
        {
            label.gameObject.SetActive(true);
            label.text = text;
            shownAt = Time.unscaledTime;
            hideAt = hideAfter > 0f ? shownAt + hideAfter : float.MaxValue;
            label.rectTransform.localScale = Vector3.one * popScale;
        }

        public void Hide()
        {
            label.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!label.gameObject.activeSelf)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now >= hideAt)
            {
                Hide();
                return;
            }

            // Ease out: fast shrink at first, gentle at the end.
            float t = Mathf.Clamp01((now - shownAt) / popTime);
            float eased = 1f - (1f - t) * (1f - t);
            label.rectTransform.localScale = Vector3.one * Mathf.Lerp(popScale, 1f, eased);
        }
    }
}
