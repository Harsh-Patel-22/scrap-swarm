namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Which phase a boss is in, from its health fraction. With thresholds { 0.66, 0.33 } there are three phases:
    /// phase 0 above 66 % HP, phase 1 from 66 %, phase 2 from 33 %. Phases only go forward, so healing never
    /// replays a phase change. Plain C# so the thresholds are unit tested.
    /// </summary>
    public sealed class BossPhaseTracker
    {
        private readonly float[] thresholds;

        /// <summary>Zero-based. Add 1 for display ("Phase 2").</summary>
        public int Phase { get; private set; }

        public int PhaseCount => thresholds.Length + 1;

        /// <param name="thresholds">Health fractions that start the next phase, highest first.</param>
        public BossPhaseTracker(params float[] thresholds)
        {
            this.thresholds = thresholds;
        }

        public void Reset() => Phase = 0;

        /// <summary>The phase for a health fraction, ignoring history.</summary>
        public int PhaseFor(float healthFraction)
        {
            int phase = 0;
            foreach (float threshold in thresholds)
            {
                if (healthFraction <= threshold)
                {
                    phase++;
                }
            }

            return phase;
        }

        /// <summary>
        /// Moves to the phase for the new health and returns true if that is a later phase.
        /// One big hit that crosses both thresholds goes straight to the last phase and reports one change.
        /// </summary>
        public bool Update(float healthFraction)
        {
            int phase = PhaseFor(healthFraction);
            if (phase <= Phase)
            {
                return false;
            }

            Phase = phase;
            return true;
        }
    }
}
