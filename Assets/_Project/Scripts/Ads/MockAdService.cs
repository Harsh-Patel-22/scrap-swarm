using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScrapSwarm.Ads
{
    /// <summary>
    /// A stand-in for a rewarded ad network (spec 4.11): a full-screen "AD (test)" panel with a 3-second countdown,
    /// then success. Used in the Editor and on the Web build, so both placements can be tested without an SDK.
    /// It lives on the persistent [Services] object and builds its panel in code: the services are created in code
    /// and must work from any scene, and a placeholder doesn't need a prefab.
    /// </summary>
    public class MockAdService : MonoBehaviour, IAdService
    {
        private const float AdSeconds = 3f;
        private const int SortingOrder = 1000; // above every game canvas

        private GameObject overlay;
        private TextMeshProUGUI countdownLabel;
        private Action<bool> onComplete;
        private float timeLeft;
        private int shownSeconds;
        private bool showing;

        /// <summary>
        /// Whether the mock pretends an ad is loaded. The Editor debug key F3 turns it off, to test the
        /// "no ad ready" path where the placement buttons are hidden.
        /// </summary>
        public bool Available { get; set; } = true;

        public bool IsRewardedReady => Available && !showing;

        public void ShowRewarded(Action<bool> onComplete)
        {
            if (!IsRewardedReady)
            {
                onComplete?.Invoke(false);
                return;
            }

            if (overlay == null)
            {
                BuildOverlay();
            }

            this.onComplete = onComplete;
            showing = true;
            timeLeft = AdSeconds;
            shownSeconds = -1;
            overlay.SetActive(true);

            // A real ad takes over the screen and the sound; the mock does the same, so the flow around it is tested.
            AudioListener.pause = true;

            // A selected button underneath could still be "clicked" with Enter or gamepad South.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private void Update()
        {
            if (!showing)
            {
                return;
            }

            // Unscaled: ads play on frozen screens (Dead, end of run) where the time scale is 0.
            timeLeft -= Time.unscaledDeltaTime;
            int seconds = Mathf.CeilToInt(timeLeft);
            if (seconds != shownSeconds && seconds > 0)
            {
                shownSeconds = seconds;
                countdownLabel.text = "Reward in " + seconds; // once a second, not every frame
            }

            if (timeLeft <= 0f)
            {
                Finish(true);
            }
        }

        private void Finish(bool rewarded)
        {
            showing = false;
            overlay.SetActive(false);
            AudioListener.pause = false;

            // Cleared before the call, so a callback that shows another ad starts clean.
            Action<bool> callback = onComplete;
            onComplete = null;
            callback?.Invoke(rewarded);
        }

        private void BuildOverlay()
        {
            overlay = new GameObject("Mock Ad", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            overlay.transform.SetParent(transform, false); // under [Services], so it survives scene loads

            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;

            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Full-screen and raycast-blocking, so nothing underneath can be clicked during the ad.
            var background = CreateRect("Background", overlay.transform).gameObject.AddComponent<Image>();
            background.color = new Color(0.03f, 0.04f, 0.07f, 0.97f);
            Stretch(background.rectTransform);

            CreateLabel("Title", "AD (test)", 150f, new Vector2(0f, 120f));
            CreateLabel("Note", "A rewarded ad would play here.", 44f, new Vector2(0f, -10f));
            countdownLabel = CreateLabel("Countdown", "", 64f, new Vector2(0f, -140f));
            countdownLabel.color = new Color(1f, 0.82f, 0.2f);

            overlay.SetActive(false);
        }

        // No font is set: TMP uses its default font asset, which M7 setup points at the game's Kenney Future font.
        private TextMeshProUGUI CreateLabel(string name, string text, float size, Vector2 position)
        {
            RectTransform rect = CreateRect(name, overlay.transform);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(1600f, size * 1.4f);

            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
