using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// A ring sprite that grows to a radius and fades out: the visual for the vent and Arc Mine blasts.
    /// It's reused (Play restarts it), so there's nothing to pool or destroy.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ShockwaveRing : MonoBehaviour
    {
        [SerializeField] private float duration = 0.3f;

        [Tooltip("Where the ring's visible edge is, as a fraction of the sprite's half-width (the rest is soft glow).")]
        [SerializeField] private float edgeFraction = 0.85f;

        [Tooltip("Size the ring starts at, as a fraction of the final radius.")]
        [SerializeField] private float startFraction = 0.3f;

        private SpriteRenderer spriteRenderer;
        private Color baseColor;
        private float spriteHalfWidth;
        private float radius;
        private float timer;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            baseColor = spriteRenderer.color;
            spriteHalfWidth = spriteRenderer.sprite.bounds.extents.x;
            spriteRenderer.enabled = false;
        }

        public void Play(Vector2 center, float blastRadius)
        {
            transform.position = center;
            radius = blastRadius;
            timer = duration;
            spriteRenderer.enabled = true;
            Apply(0f);
        }

        public void Stop()
        {
            timer = 0f;
            spriteRenderer.enabled = false;
        }

        private void Update()
        {
            if (timer <= 0f)
            {
                return;
            }

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                spriteRenderer.enabled = false;
                return;
            }

            Apply(1f - timer / duration);
        }

        private void Apply(float progress)
        {
            // Ease-out: fast at first, like a real blast front, then settling at the damage radius.
            float eased = 1f - (1f - progress) * (1f - progress);
            float currentRadius = radius * Mathf.Lerp(startFraction, 1f, eased);

            // Scale is set in world terms, so it's right even if the parent is scaled.
            float scale = currentRadius / (spriteHalfWidth * edgeFraction);
            Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(scale / parentScale.x, scale / parentScale.y, 1f);

            Color color = baseColor;
            color.a = baseColor.a * (1f - progress);
            spriteRenderer.color = color;
        }
    }
}
