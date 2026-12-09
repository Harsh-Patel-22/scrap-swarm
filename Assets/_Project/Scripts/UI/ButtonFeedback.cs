using ScrapSwarm.Audio;
using ScrapSwarm.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// A click sound and a small scale punch when a button is pressed (spec 6). Works for mouse, touch, keyboard and
    /// gamepad alike, because it listens to the button's onClick. Uses real time, so it works on frozen screens.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ButtonFeedback : MonoBehaviour
    {
        [SerializeField] private SoundEffect clickSound;
        [SerializeField] private float punchScale = 1.1f;
        [SerializeField] private float punchTime = 0.15f;

        private Vector3 baseScale;
        private float punchLeft;

        private void Awake()
        {
            baseScale = transform.localScale;
            GetComponent<Button>().onClick.AddListener(HandleClick);
        }

        private void OnDisable()
        {
            // A panel hidden mid-punch (the Back button closes its own panel) must not keep the button enlarged.
            punchLeft = 0f;
            transform.localScale = baseScale;
        }

        private void HandleClick()
        {
            Services.Audio.Play(clickSound);
            punchLeft = punchTime;
        }

        private void Update()
        {
            if (punchLeft <= 0f)
            {
                return;
            }

            punchLeft = Mathf.Max(0f, punchLeft - Time.unscaledDeltaTime);
            float t = 1f - punchLeft / punchTime;                         // 0 → 1
            float bump = Mathf.Sin(t * Mathf.PI) * (punchScale - 1f);      // up and back down
            transform.localScale = baseScale * (1f + bump);
        }
    }
}
