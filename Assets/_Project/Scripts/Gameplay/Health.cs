using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Hit points for anything that can die (player and enemies).
    /// Plain C# rather than a MonoBehaviour, so the rules are unit tested without a scene.
    /// </summary>
    public class Health
    {
        public float Current { get; private set; }
        public float Max { get; private set; }
        public bool IsDead => Current <= 0f;

        public Health(float max)
        {
            Reset(max);
        }

        /// <summary>Full health with a new maximum. Used when a pooled enemy is reused.</summary>
        public void Reset(float max)
        {
            Max = Mathf.Max(1f, max);
            Current = Max;
        }

        /// <summary>Returns true only on the hit that kills, so death is handled exactly once.</summary>
        public bool TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f)
            {
                return false;
            }

            Current = Mathf.Max(0f, Current - amount);
            return IsDead;
        }

        /// <summary>Raises the maximum and heals by the same amount, so the bar's missing part stays the same size.</summary>
        public void IncreaseMax(float amount)
        {
            if (IsDead || amount <= 0f)
            {
                return;
            }

            Max += amount;
            Current += amount;
        }

        /// <summary>
        /// Brings a dead health back to <paramref name="fraction"/> of max (at least 1 HP). Does nothing while alive:
        /// healing a living player is Heal's job.
        /// </summary>
        public void Revive(float fraction)
        {
            if (!IsDead)
            {
                return;
            }

            Current = Mathf.Clamp(Max * fraction, 1f, Max);
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f)
            {
                return;
            }

            Current = Mathf.Min(Max, Current + amount);
        }
    }
}
