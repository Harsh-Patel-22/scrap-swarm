namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// The Overheat and Vent rules (spec 4.2), in plain C# so they are unit tested without a scene.
    /// Shots add heat, heat cools passively, 100 heat locks the weapons for 2.5 s, and a vent dumps
    /// the current heat as a shockwave whose size and damage grow with that heat.
    /// The MonoBehaviour side (PlayerHeat) only feeds it time and input and acts on the results.
    /// </summary>
    public class HeatModel
    {
        public const float MaxHeat = 100f;
        public const float BaseCoolingPerSecond = 20f;
        public const float OverheatDuration = 2.5f;
        public const float VentMinHeat = 40f;
        public const float VentCooldown = 3f;

        private const float VentBaseRadius = 2f;
        private const float VentRadiusPerHeat = 0.04f;
        private const float VentDamagePerHeat = 0.6f;

        public float Heat { get; private set; }
        public float OverheatTimeLeft { get; private set; }
        public float VentCooldownLeft { get; private set; }

        /// <summary>Multiplies passive cooling. Raised by Coolant Pump (and Cryo Core in M5).</summary>
        public float CoolingMultiplier { get; set; } = 1f;

        public bool IsOverheated => OverheatTimeLeft > 0f;
        public bool CanFire => !IsOverheated;

        /// <summary>
        /// Enough heat, cooldown ready, and not overheated. Venting during the lockout isn't allowed:
        /// it would turn the overheat penalty into a free maximum-size blast.
        /// </summary>
        public bool CanVent => !IsOverheated && Heat >= VentMinHeat && VentCooldownLeft <= 0f;

        public static float VentRadius(float heat) => VentBaseRadius + heat * VentRadiusPerHeat;

        public static float VentDamage(float heat) => heat * VentDamagePerHeat;

        /// <summary>Adds the heat of one shot. Returns true only on the shot that causes an overheat.</summary>
        public bool AddHeat(float amount)
        {
            if (IsOverheated || amount <= 0f)
            {
                return false;
            }

            Heat += amount;
            if (Heat < MaxHeat)
            {
                return false;
            }

            Heat = MaxHeat;
            OverheatTimeLeft = OverheatDuration;
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            VentCooldownLeft = System.Math.Max(0f, VentCooldownLeft - deltaTime);

            if (IsOverheated)
            {
                // During the lockout heat stays full (the bar reads "maxed"); it resets to 0 when the lockout ends.
                OverheatTimeLeft -= deltaTime;
                if (OverheatTimeLeft <= 0f)
                {
                    OverheatTimeLeft = 0f;
                    Heat = 0f;
                }

                return;
            }

            Heat = System.Math.Max(0f, Heat - BaseCoolingPerSecond * CoolingMultiplier * deltaTime);
        }

        /// <summary>
        /// A vent that ignores the rules: no heat threshold, no cooldown, and it ends an overheat. The blast is as big
        /// as a full-heat vent. It's the revive reward (spec 4.11), clearing space around the player.
        /// The vent cooldown isn't started, so the player's own next vent isn't delayed by a reward.
        /// </summary>
        public VentBlast ForceVent()
        {
            Heat = 0f;
            OverheatTimeLeft = 0f;
            return new VentBlast(MaxHeat, VentRadius(MaxHeat), VentDamage(MaxHeat));
        }

        /// <summary>Vents if allowed: heat goes to 0 and the cooldown starts. The blast uses the heat before venting.</summary>
        public bool TryVent(out VentBlast blast)
        {
            if (!CanVent)
            {
                blast = default;
                return false;
            }

            blast = new VentBlast(Heat, VentRadius(Heat), VentDamage(Heat));
            Heat = 0f;
            VentCooldownLeft = VentCooldown;
            return true;
        }
    }

    /// <summary>The result of one vent: how much heat was dumped, and the shockwave it makes.</summary>
    public readonly struct VentBlast
    {
        public readonly float Heat;
        public readonly float Radius;
        public readonly float Damage;

        public VentBlast(float heat, float radius, float damage)
        {
            Heat = heat;
            Radius = radius;
            Damage = damage;
        }
    }
}
