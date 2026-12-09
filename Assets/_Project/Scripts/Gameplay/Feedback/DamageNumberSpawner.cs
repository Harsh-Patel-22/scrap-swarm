using ScrapSwarm.Core;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Shows a pooled damage number for every enemy hit (OnEnemyHit). Big hits (vent, mines) are gold and larger.
    /// </summary>
    public class DamageNumberSpawner : MonoBehaviour
    {
        [SerializeField] private DamageNumber prefab;
        [SerializeField] private int prewarm = 40;

        [Tooltip("At most this many numbers at once. Each is a separate text mesh (a draw call), and in a big crowd a " +
                 "skipped number isn't noticed.")]
        [SerializeField] private int maxActive = 80;

        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color bigHitColor = new Color(1f, 0.82f, 0.25f);
        [SerializeField] private float bigHitDamage = 25f;
        [SerializeField] private float normalSize = 4f;
        [SerializeField] private float bigHitSize = 5.5f;

        [Tooltip("Numbers start this far above the enemy, with a little sideways scatter so hits on one enemy don't overlap.")]
        [SerializeField] private float heightAbove = 0.4f;
        [SerializeField] private float scatter = 0.25f;

        private PrefabPool<DamageNumber> pool;

        private void Awake()
        {
            pool = new PrefabPool<DamageNumber>(prefab, prewarm, maxActive);
        }

        private void OnEnable() => GameEvents.OnEnemyHit += HandleEnemyHit;

        private void OnDisable() => GameEvents.OnEnemyHit -= HandleEnemyHit;

        private void HandleEnemyHit(Vector2 position, float damage)
        {
            if (pool.CountActive >= maxActive)
            {
                return;
            }

            bool big = damage >= bigHitDamage;
            int shown = Mathf.Max(1, Mathf.RoundToInt(damage)); // a fractional hit still shows "1", never "0"
            Vector2 at = position + new Vector2(Random.Range(-scatter, scatter), heightAbove);

            pool.Get().Show(pool, at, shown, big ? bigHitColor : normalColor, big ? bigHitSize : normalSize);
        }
    }
}
