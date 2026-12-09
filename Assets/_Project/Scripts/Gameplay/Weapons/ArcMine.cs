using ScrapSwarm.Core;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// A pooled mine: blinks faster as its fuse runs down, then damages every enemy in its radius.
    /// No physics: the blast is a distance check against EnemyRegistry, like the vent.
    /// After exploding it shows its ring for a moment, then returns to the pool.
    /// </summary>
    public class ArcMine : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private ShockwaveRing blastRing;
        [SerializeField] private Color blinkColor = new Color(1f, 0.35f, 0.2f);

        [Tooltip("Time the blast ring stays before the mine returns to its pool.")]
        [SerializeField] private float ringTime = 0.3f;

        private PrefabPool<ArcMine> pool;
        private float fuse;
        private float fuseLeft;
        private float damage;
        private float radius;
        private float knockback;
        private float ringLeft;
        private bool armed;

        public void Arm(PrefabPool<ArcMine> ownerPool, Vector2 position, float fuseTime, float blastDamage, float blastRadius, float blastKnockback)
        {
            pool = ownerPool;
            transform.position = position;
            fuse = fuseTime;
            fuseLeft = fuseTime;
            damage = blastDamage;
            radius = blastRadius;
            knockback = blastKnockback;
            armed = true;

            body.enabled = true;
            body.color = Color.white;
            blastRing.Stop(); // a reused mine may still be showing the end of its last ring
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            if (armed)
            {
                fuseLeft -= deltaTime;

                // Blink faster as the fuse runs out: 4 blinks/s at the start, about 12 at the end.
                float blinkRate = Mathf.Lerp(4f, 12f, 1f - fuseLeft / fuse);
                body.color = Mathf.Repeat(fuseLeft * blinkRate, 1f) < 0.5f ? blinkColor : Color.white;

                if (fuseLeft <= 0f)
                {
                    Explode();
                }

                return;
            }

            ringLeft -= deltaTime;
            if (ringLeft <= 0f)
            {
                pool.Release(this);
            }
        }

        private void Explode()
        {
            armed = false;
            body.enabled = false;

            Vector2 center = transform.position;
            EnemyRegistry.DamageInRadius(center, radius, damage, knockback);
            blastRing.Play(center, radius);
            ringLeft = ringTime;
            GameEvents.RaiseMineExploded(center);
        }
    }
}
