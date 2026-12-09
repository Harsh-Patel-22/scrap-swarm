using System;
using ScrapSwarm.Data;

namespace ScrapSwarm.Progression
{
    /// <summary>
    /// The player's stat bonuses from upgrades, kept apart from the base values so they stack predictably:
    /// final = (base + flat bonuses) × (1 + percent bonuses).
    /// Percent bonuses add up (two +10 % upgrades give +20 %, not +21 %), which keeps the numbers easy to read.
    /// </summary>
    public class PlayerStats
    {
        private static readonly int StatCount = Enum.GetValues(typeof(StatType)).Length;

        private readonly float[] flat = new float[StatCount];
        private readonly float[] percent = new float[StatCount];

        /// <summary>Raised after any bonus changes, so systems can re-read their stats.</summary>
        public event Action Changed;

        public void AddFlat(StatType stat, float amount)
        {
            flat[(int)stat] += amount;
            Changed?.Invoke();
        }

        /// <summary>Adds a percent bonus as a fraction: 0.1 is +10 %, -0.1 is −10 %.</summary>
        public void AddPercent(StatType stat, float fraction)
        {
            percent[(int)stat] += fraction;
            Changed?.Invoke();
        }

        public float Apply(StatType stat, float baseValue)
        {
            return (baseValue + flat[(int)stat]) * Multiplier(stat);
        }

        /// <summary>The percent part only, for stats that are already a multiplier (damage, fire rate).</summary>
        public float Multiplier(StatType stat)
        {
            return 1f + percent[(int)stat];
        }

        public float Flat(StatType stat) => flat[(int)stat];
    }
}
