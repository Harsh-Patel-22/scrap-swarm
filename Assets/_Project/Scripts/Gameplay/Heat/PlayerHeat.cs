using ScrapSwarm.Core;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Connects HeatModel to the game: weapons ask CanFire and report their shots, the Vent input
    /// (Space, gamepad South, or the touch button) triggers the shockwave, and the HUD hears about it through GameEvents.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerHeat : MonoBehaviour
    {
        [Tooltip("Expanding ring shown when venting. A child of the player, so it follows the ship.")]
        [SerializeField] private ShockwaveRing ventRing;

        [Tooltip("Speed the vent shoves enemies away at, in units/s. Strong, so a vent buys real breathing room.")]
        [SerializeField] private float ventKnockback = 14f;

        private readonly HeatModel model = new HeatModel();
        private PlayerController controller;

        public bool CanFire => model.CanFire;

        /// <summary>Set by PlayerLoadout from Coolant Pump.</summary>
        public float CoolingMultiplier
        {
            get => model.CoolingMultiplier;
            set => model.CoolingMultiplier = value;
        }

        private void Awake()
        {
            controller = GetComponent<PlayerController>();

            // PlayerLoadout requires this component, so Unity adds an empty one if the prefab was never set up.
            // Say so clearly, instead of a NullReferenceException on the first vent.
            if (ventRing == null)
            {
                Debug.LogError("[PlayerHeat] No vent ring assigned. Run Scrap Swarm → Setup → 5. Build M3.", this);
            }
        }

        private void Start()
        {
            RaiseHeatChanged(); // so the HUD starts with an empty bar
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return; // paused: no cooling, and a press on the level-up screen mustn't vent
            }

            if (controller.Controls.Vent.WasPressedThisFrame())
            {
                TryVent();
            }

            model.Tick(deltaTime);
            RaiseHeatChanged();
        }

        /// <summary>Called by a weapon after it fires.</summary>
        public void AddHeat(float amount)
        {
            if (model.AddHeat(amount))
            {
                GameEvents.RaiseOverheated();
            }
        }

        private void TryVent()
        {
            if (!model.TryVent(out VentBlast blast))
            {
                return;
            }

            Blast(blast);
        }

        /// <summary>The revive reward: a full-size vent shockwave, whatever the heat or cooldown.</summary>
        public void FreeVent()
        {
            Blast(model.ForceVent());
            RaiseHeatChanged();
        }

        private void Blast(VentBlast blast)
        {
            Vector2 center = transform.position;
            EnemyRegistry.DamageInRadius(center, blast.Radius, blast.Damage, ventKnockback);
            if (ventRing != null)
            {
                ventRing.Play(center, blast.Radius);
            }

            GameEvents.RaiseVented(blast.Heat);
        }

        private void RaiseHeatChanged()
        {
            GameEvents.RaiseHeatChanged(new HeatSnapshot(model.Heat / HeatModel.MaxHeat, model.IsOverheated, model.CanVent));
        }
    }

    /// <summary>What the HUD needs to draw the heat bar. A struct, so raising it every frame doesn't allocate.</summary>
    public readonly struct HeatSnapshot
    {
        /// <summary>Heat as 0–1.</summary>
        public readonly float Fraction;
        public readonly bool Overheated;
        public readonly bool CanVent;

        public HeatSnapshot(float fraction, bool overheated, bool canVent)
        {
            Fraction = fraction;
            Overheated = overheated;
            CanVent = canVent;
        }
    }
}
