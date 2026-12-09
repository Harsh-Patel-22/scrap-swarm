using System.Collections.Generic;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Every active enemy, so weapons can find targets without Physics queries or FindObjectsOfType.
    /// Enemies add themselves in OnEnable and remove themselves in OnDisable, which fits pooling:
    /// taking one from the pool registers it, returning it unregisters it.
    /// </summary>
    public static class EnemyRegistry
    {
        // Sized above the 350-enemy cap so the list never has to grow (and allocate) mid-run.
        private static readonly List<Enemy> Active = new List<Enemy>(512);

        public static int Count => Active.Count;

        public static void Register(Enemy enemy)
        {
            enemy.RegistryIndex = Active.Count;
            Active.Add(enemy);
        }

        public static void Unregister(Enemy enemy)
        {
            int index = enemy.RegistryIndex;
            if (index < 0)
            {
                return;
            }

            // Swap-remove: move the last enemy into the gap. O(1), where List.Remove would shift everything after it.
            // The order of the list doesn't matter, so this is safe.
            int lastIndex = Active.Count - 1;
            Enemy last = Active[lastIndex];
            Active[index] = last;
            last.RegistryIndex = index;
            Active.RemoveAt(lastIndex);

            enemy.RegistryIndex = -1;
        }

        /// <summary>
        /// The nearest enemy within range, or null.
        /// A linear scan: at the 350-enemy cap that's a few hundred squared-distance checks per shot, which is cheap.
        /// A spatial grid would only pay off with thousands of enemies.
        /// </summary>
        public static Enemy FindNearest(Vector2 from, float range)
        {
            Enemy nearest = null;
            float nearestSqr = range * range; // squared distances avoid a square root per enemy

            for (int i = 0; i < Active.Count; i++)
            {
                float sqr = (Active[i].Position - from).sqrMagnitude;
                if (sqr < nearestSqr)
                {
                    nearestSqr = sqr;
                    nearest = Active[i];
                }
            }

            return nearest;
        }

        /// <summary>
        /// Damages every enemy within the radius and shoves it away from the centre (vent, Arc Mine).
        /// Returns how many enemies were hit.
        /// </summary>
        public static int DamageInRadius(Vector2 center, float radius, float damage, float knockbackSpeed)
        {
            float radiusSqr = radius * radius;
            int hits = 0;

            // Backwards, because a kill swap-removes the enemy: the last enemy moves into this slot,
            // and going backwards means that one has already been handled.
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                Enemy enemy = Active[i];
                Vector2 offset = enemy.Position - center;
                float sqr = offset.sqrMagnitude;
                if (sqr > radiusSqr)
                {
                    continue;
                }

                // An enemy exactly on the centre has no direction; push it up rather than not at all.
                Vector2 direction = sqr > 0.0001f ? offset / Mathf.Sqrt(sqr) : Vector2.up;
                enemy.TakeDamage(damage, direction * knockbackSpeed);
                hits++;
            }

            return hits;
        }

        // Static state survives between Play sessions when domain reload is off; start each session empty.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => Active.Clear();
    }
}
