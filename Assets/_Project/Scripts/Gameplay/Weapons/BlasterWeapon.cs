using ScrapSwarm.Core;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>The starting weapon: one bolt at the nearest enemy in range.</summary>
    public class BlasterWeapon : AutoFireWeapon
    {
        [Tooltip("Bolts start this far from the ship's centre, so they don't appear inside the sprite.")]
        [SerializeField] private float muzzleOffset = 0.5f;

        [SerializeField] private int prewarmCount = 32;
        [SerializeField] private int maxPooled = 128;

        private PrefabPool<Projectile> projectiles;

        private void Awake()
        {
            projectiles = new PrefabPool<Projectile>(data.projectilePrefab, prewarmCount, maxPooled);
        }

        protected override bool TryFire()
        {
            WeaponLevelStats stats = Stats;
            Vector2 origin = transform.position;

            Enemy target = EnemyRegistry.FindNearest(origin, stats.range);
            if (target == null)
            {
                return false;
            }

            Vector2 direction = (target.Position - origin).normalized;
            Vector2 muzzle = origin + direction * muzzleOffset;
            Projectile bolt = projectiles.Get();
            bolt.Launch(projectiles, muzzle, direction, stats.projectileSpeed, Damage, stats.range, stats.knockback);
            AnnounceShot(muzzle, direction);
            return true;
        }
    }
}
