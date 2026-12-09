using ScrapSwarm.Core;
using ScrapSwarm.UI;
using TMPro;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// One pooled floating damage number: pops in, rises, then shrinks away.
    /// It animates only its transform. The text is written once per hit; changing the colour or alpha every frame
    /// would make TextMeshPro rebuild the mesh every frame, for every number on screen.
    /// </summary>
    [RequireComponent(typeof(TextMeshPro))]
    public class DamageNumber : MonoBehaviour
    {
        [SerializeField] private TextMeshPro text;
        [SerializeField] private float lifetime = 0.6f;
        [SerializeField] private float riseHeight = 0.8f;
        [SerializeField] private float popScale = 1.6f;
        [SerializeField] private float popTime = 0.1f;

        [Tooltip("Part of the lifetime (from the end) spent shrinking away.")]
        [SerializeField] private float shrinkPart = 0.3f;

        private readonly NumberText number = new NumberText();
        private PrefabPool<DamageNumber> pool;
        private Vector3 start;
        private Vector3 baseScale;
        private float age;

        private void Awake()
        {
            baseScale = transform.localScale;
        }

        public void Show(PrefabPool<DamageNumber> owner, Vector2 position, int amount, Color color, float size)
        {
            pool = owner;
            start = position;
            age = 0f;

            number.Write(text, amount);
            text.color = color;
            text.fontSize = size;

            transform.position = start;
            transform.localScale = baseScale * popScale;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return; // frozen with the game (pause, level-up, hit-stop)
            }

            age += deltaTime;
            float t = age / lifetime;
            if (t >= 1f)
            {
                pool.Release(this);
                return;
            }

            // Ease out: fast at first, then settles.
            float rise = 1f - (1f - t) * (1f - t);
            transform.position = start + Vector3.up * (rise * riseHeight);

            float scale = Mathf.Lerp(popScale, 1f, age / popTime); // Lerp clamps, so this stays 1 after the pop
            float shrinkStart = 1f - shrinkPart;
            if (t > shrinkStart)
            {
                scale *= 1f - (t - shrinkStart) / shrinkPart;
            }

            transform.localScale = baseScale * scale;
        }
    }
}
