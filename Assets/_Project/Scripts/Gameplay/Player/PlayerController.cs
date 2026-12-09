using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Moves the ship from input with acceleration smoothing and keeps it inside the arena.
    /// Physics: a Dynamic Rigidbody2D with gravity off, rather than Kinematic. Dynamic bodies get real
    /// collisions with enemies (they push against the ship, and OnCollision callbacks fire) without extra setup.
    /// We steer it by moving its velocity towards a target velocity each physics step.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Tooltip("Rotated to face the movement direction. A child, so the physics body never rotates.")]
        [SerializeField] private Transform visual;

        [SerializeField] private float moveSpeed = 5f;

        [Tooltip("Units/s² while steering. Higher feels snappier.")]
        [SerializeField] private float acceleration = 30f;

        [Tooltip("Units/s² when there's no input, so the ship glides to a stop instead of halting.")]
        [SerializeField] private float deceleration = 15f;

        [Tooltip("Degrees per second the ship turns towards its heading.")]
        [SerializeField] private float turnSpeed = 720f;

        [Tooltip("Keeps the whole ship inside the arena, not just its centre.")]
        [SerializeField] private float bodyRadius = 0.4f;

        private Rigidbody2D body;
        private ShipControls controls;
        private Vector2 moveInput;

        /// <summary>Set by PlayerLoadout from the Thrusters upgrade; multiplies the base move speed.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>The ship's input actions. Other player components (PlayerHeat) read the Vent action from here.</summary>
        public ShipControls Controls => controls;

        /// <summary>The last direction the player steered in (unit length). Arc Mine drops mines behind it.</summary>
        public Vector2 Heading { get; private set; } = Vector2.up;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            controls = new ShipControls();
        }

        private void OnEnable() => controls.Enable();

        private void OnDisable() => controls.Disable();

        private void OnDestroy() => controls.Dispose();

        private void Update()
        {
            // Read input every frame (Update), apply it at the physics rate (FixedUpdate).
            moveInput = Vector2.ClampMagnitude(controls.Move.ReadValue<Vector2>(), 1f);
            if (moveInput.sqrMagnitude > 0.01f)
            {
                Heading = moveInput.normalized;
            }

            TurnTowardsHeading();
        }

        private void FixedUpdate()
        {
            Vector2 targetVelocity = moveInput * (moveSpeed * SpeedMultiplier);
            float rate = moveInput.sqrMagnitude > 0.001f ? acceleration : deceleration;
            body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, targetVelocity, rate * Time.fixedDeltaTime);

            KeepInsideArena();
        }

        private void KeepInsideArena()
        {
            Vector2 position = body.position;
            Vector2 clamped = Arena.Clamp(position, bodyRadius);
            if (position == clamped)
            {
                return;
            }

            body.position = clamped;

            // Cancel only the velocity pushing into the edge, so the ship can still slide along it.
            Vector2 velocity = body.linearVelocity;
            if (!Mathf.Approximately(position.x, clamped.x)) velocity.x = 0f;
            if (!Mathf.Approximately(position.y, clamped.y)) velocity.y = 0f;
            body.linearVelocity = velocity;
        }

        private void TurnTowardsHeading()
        {
            if (moveInput.sqrMagnitude < 0.01f)
            {
                return; // keep the last heading when idle
            }

            // The Kenney ship sprite points up, hence -90.
            float targetAngle = Mathf.Atan2(moveInput.y, moveInput.x) * Mathf.Rad2Deg - 90f;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetAngle);
            visual.rotation = Quaternion.RotateTowards(visual.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }
    }
}
