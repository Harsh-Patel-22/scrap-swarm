using ScrapSwarm.Core;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Drops a mine behind the player that explodes after a 1 s fuse. Rewards kiting: lead the swarm over your mines.
    /// Level table use: range = blast radius, damage = blast damage.
    /// </summary>
    public class ArcMineWeapon : AutoFireWeapon
    {
        [SerializeField] private ArcMine minePrefab;

        [Tooltip("Mines drop this far behind the ship.")]
        [SerializeField] private float dropDistance = 0.7f;

        [SerializeField] private float fuseTime = 1f;

        [Tooltip("Only drops a mine when an enemy is this close, so mines (and heat) aren't wasted on an empty screen.")]
        [SerializeField] private float armRange = 8f;

        [SerializeField] private int prewarmCount = 8;
        [SerializeField] private int maxPooled = 32;

        private PrefabPool<ArcMine> mines;
        private PlayerController player;

        private void Awake()
        {
            mines = new PrefabPool<ArcMine>(minePrefab, prewarmCount, maxPooled);
            player = GetComponentInParent<PlayerController>();
        }

        protected override bool TryFire()
        {
            Vector2 origin = transform.position;
            if (EnemyRegistry.FindNearest(origin, armRange) == null)
            {
                return false;
            }

            WeaponLevelStats stats = Stats;
            Vector2 position = origin - player.Heading * dropDistance;
            ArcMine mine = mines.Get();
            mine.Arm(mines, position, fuseTime, Damage, stats.range, stats.knockback);
            AnnounceShot(position, Vector2.zero); // dropped, not fired: no muzzle flash, but a sound
            return true;
        }
    }
}
