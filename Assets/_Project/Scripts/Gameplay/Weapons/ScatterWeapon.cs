using ScrapSwarm.Core;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Fires a cone of pellets at the nearest enemy. The pellet count comes from the level table
    /// (3 at level 1 up to 7 at level 5), spread evenly across the cone.
    /// </summary>
    public class ScatterWeapon : AutoFireWeapon
    {
        [SerializeField] private float muzzleOffset = 0.5f;
        [SerializeField] private int prewarmCount = 64;
        [SerializeField] private int maxPooled = 256;

        private PrefabPool<Projectile> pellets;

        private void Awake()
        {
            pellets = new PrefabPool<Projectile>(data.projectilePrefab, prewarmCount, maxPooled);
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

            Vector2 aim = (target.Position - origin).normalized;
            float aimAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            int count = Mathf.Max(1, stats.projectileCount);
            float damage = Damage; // read once: the bonus lookup is the same for every pellet

            for (int i = 0; i < count; i++)
            {
                // Spread pellets evenly from one edge of the cone to the other; a single pellet goes straight.
                float t = count == 1 ? 0.5f : i / (float)(count - 1);
                float angle = (aimAngle + Mathf.Lerp(-stats.spreadAngle, stats.spreadAngle, t) * 0.5f) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

                Projectile pellet = pellets.Get();
                pellet.Launch(pellets, origin + direction * muzzleOffset, direction,
                    stats.projectileSpeed, damage, stats.range, stats.knockback);
            }

            AnnounceShot(origin + aim * muzzleOffset, aim); // one flash and one sound per volley, not per pellet

            return true;
        }
    }
}
