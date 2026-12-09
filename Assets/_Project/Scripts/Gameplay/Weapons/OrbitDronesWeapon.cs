using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// 1–4 drones circling the player that damage enemies they touch. No heat: it doesn't fire, so it's the
    /// one weapon that keeps working through an overheat.
    /// The drones are built into the prefab (4 of them); the level table's projectileCount says how many are active.
    /// Level table use: range = orbit radius, projectileSpeed = drone speed along the circle (units/s).
    /// Rapid Cycler (fire rate) makes them spin faster.
    /// </summary>
    public class OrbitDronesWeapon : Weapon
    {
        [SerializeField] private OrbitDrone[] drones;

        private Rigidbody2D playerBody;
        private float angle; // radians, shared by all drones; each adds its own even offset
        private int activeCount;

        private void Awake()
        {
            playerBody = GetComponentInParent<Rigidbody2D>();
        }

        private void Start()
        {
            RefreshDrones();
        }

        protected override void OnLevelChanged() => RefreshDrones();

        private void RefreshDrones()
        {
            activeCount = Mathf.Clamp(Stats.projectileCount, 1, drones.Length);
            for (int i = 0; i < drones.Length; i++)
            {
                drones[i].Init(this);
                drones[i].gameObject.SetActive(i < activeCount);
            }
        }

        private void FixedUpdate()
        {
            if (activeCount == 0)
            {
                return; // not set up yet (Start hasn't run)
            }

            WeaponLevelStats stats = Stats;
            float radius = Mathf.Max(0.5f, stats.range);

            // Angular speed = linear speed / radius, so a bigger orbit doesn't make the drones whip around faster.
            float angularSpeed = stats.projectileSpeed * Multiplier(StatType.FireRate) / radius;
            angle = Mathf.Repeat(angle + angularSpeed * Time.fixedDeltaTime, Mathf.PI * 2f);

            Vector2 center = playerBody.position;
            float step = Mathf.PI * 2f / activeCount;
            for (int i = 0; i < activeCount; i++)
            {
                float a = angle + i * step;
                drones[i].MoveTo(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            }
        }

        /// <summary>Called by a drone that touched an enemy.</summary>
        public void HitEnemy(Enemy enemy)
        {
            Vector2 away = enemy.Position - playerBody.position;
            enemy.TakeDamage(Damage, away.normalized * Stats.knockback);
        }
    }
}
