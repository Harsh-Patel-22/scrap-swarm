using System.Collections.Generic;
using ScrapSwarm.Core;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Drops scrap where enemies die, moves it (pop out, then magnet pull) and collects it.
    /// All pickups are updated in one loop with squared-distance checks: no physics and no per-pickup Update.
    /// </summary>
    public class ScrapSystem : MonoBehaviour
    {
        [SerializeField] private PlayerLoadout player;

        [Header("Prefabs (index = ScrapSize: Small, Medium, Large)")]
        [SerializeField] private ScrapPickup[] prefabs = new ScrapPickup[3];
        [SerializeField] private int[] prewarmCounts = { 200, 40, 10 };
        [SerializeField] private int maxPooledPerSize = 600;

        [Header("Movement")]
        [Tooltip("Speed a pickup pops out of the wreck at, in units/s.")]
        [SerializeField] private float popSpeed = 3f;

        [Tooltip("How quickly the pop slows to a stop, in units/s².")]
        [SerializeField] private float popDrag = 10f;

        [Tooltip("Height of the little hop a pickup makes as it pops out, in units. Only the sprite moves up.")]
        [SerializeField] private float hopHeight = 0.35f;

        [Tooltip("Length of the hop, in seconds. About as long as the pop takes to stop (popSpeed / popDrag).")]
        [SerializeField] private float hopTime = 0.3f;

        [Tooltip("How quickly a magnetised pickup speeds up, in units/s².")]
        [SerializeField] private float pullAcceleration = 40f;

        [SerializeField] private float maxPullSpeed = 18f;

        [Tooltip("Pickups this close to the player's centre are collected.")]
        [SerializeField] private float collectDistance = 0.4f;

        private readonly List<ScrapPickup> active = new List<ScrapPickup>(512);
        private PrefabPool<ScrapPickup>[] pools;

        private void Awake()
        {
            pools = new PrefabPool<ScrapPickup>[prefabs.Length];
            for (int i = 0; i < prefabs.Length; i++)
            {
                pools[i] = new PrefabPool<ScrapPickup>(prefabs[i], prewarmCounts[i], maxPooledPerSize);
            }
        }

        private void OnEnable() => GameEvents.OnEnemyKilled += HandleEnemyKilled;

        private void OnDisable() => GameEvents.OnEnemyKilled -= HandleEnemyKilled;

        private void HandleEnemyKilled(EnemyData enemy, Vector2 position)
        {
            Spawn(enemy.RollDrop(), position);
        }

        public void Spawn(ScrapSize size, Vector2 position)
        {
            ScrapPickup pickup = pools[(int)size].Get();
            pickup.Begin(size, position, Random.insideUnitCircle.normalized * popSpeed);
            active.Add(pickup);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f || !player.gameObject.activeInHierarchy)
            {
                return; // paused, or the player is dead
            }

            Vector2 playerPosition = player.transform.position;
            float magnetRadius = player.MagnetRadius;
            float magnetSqr = magnetRadius * magnetRadius;
            float collectSqr = collectDistance * collectDistance;

            // Backwards, so collecting (swap-remove) only moves an already-processed pickup into this slot.
            for (int i = active.Count - 1; i >= 0; i--)
            {
                ScrapPickup pickup = active[i];
                Vector2 toPlayer = playerPosition - pickup.Position;
                float distanceSqr = toPlayer.sqrMagnitude;

                if (distanceSqr <= collectSqr)
                {
                    Collect(i);
                    continue;
                }

                if (!pickup.Attracted && distanceSqr <= magnetSqr)
                {
                    pickup.Attracted = true;
                }

                if (pickup.Attracted)
                {
                    pickup.PullSpeed = Mathf.Min(pickup.PullSpeed + pullAcceleration * deltaTime, maxPullSpeed);
                    pickup.Velocity = toPlayer.normalized * pickup.PullSpeed;
                }
                else
                {
                    pickup.Velocity = Vector2.MoveTowards(pickup.Velocity, Vector2.zero, popDrag * deltaTime);
                }

                // A parabola 0 → hopHeight → 0 over hopTime: the pop reads as an arc rather than a slide.
                pickup.Age += deltaTime;
                float hop = pickup.Age / hopTime;
                float lift = hop < 1f ? hopHeight * 4f * hop * (1f - hop) : 0f;
                pickup.SetPosition(pickup.Position + pickup.Velocity * deltaTime, lift);
            }
        }

        private void Collect(int index)
        {
            ScrapPickup pickup = active[index];

            int last = active.Count - 1;
            active[index] = active[last];
            active.RemoveAt(last);

            GameEvents.RaiseScrapCollected(pickup.Value);
            pools[(int)pickup.Size].Release(pickup);
        }
    }
}
