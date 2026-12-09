using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    /// <summary>
    /// Approaches, stops to telegraph (flashes red and shows a line where it will go), then dashes at 3× speed.
    /// The dash direction is locked when the telegraph starts, so a player who reads the warning can step aside.
    /// Behaviour timings live here on the prefab; shared stats (HP, speed, damage) live in EnemyData.
    /// </summary>
    public class DasherEnemy : Enemy
    {
        private enum State { Approach, Telegraph, Dash, Recover }

        [SerializeField] private LineRenderer telegraphLine;

        [Tooltip("Starts the telegraph when this close to the player.")]
        [SerializeField] private float triggerDistance = 4.5f;

        [SerializeField] private float telegraphTime = 0.6f;
        [SerializeField] private float dashSpeedMultiplier = 3f;
        [SerializeField] private float dashTime = 0.7f;

        [Tooltip("Pause after a dash before chasing again: the player's window to counter-attack.")]
        [SerializeField] private float recoverTime = 0.6f;

        [SerializeField] private Color telegraphColor = new Color(1f, 0.25f, 0.25f);
        [SerializeField] private float flashInterval = 0.1f;

        private State state;
        private float stateTimer;
        private Vector2 dashDirection;

        protected override void Awake()
        {
            base.Awake();
            telegraphLine.enabled = false;
        }

        protected override void OnSpawned()
        {
            Enter(State.Approach);
        }

        protected override Vector2 GetMoveVelocity()
        {
            switch (state)
            {
                case State.Approach:
                    return ChaseVelocity(Data.moveSpeed);
                case State.Dash:
                    return dashDirection * (Data.moveSpeed * dashSpeedMultiplier);
                default:
                    return Vector2.zero; // telegraphing or recovering: hold still
            }
        }

        protected override void Tick(float deltaTime)
        {
            stateTimer -= deltaTime;

            switch (state)
            {
                case State.Approach:
                    if ((TargetPosition - Position).sqrMagnitude <= triggerDistance * triggerDistance)
                    {
                        Enter(State.Telegraph);
                    }

                    break;

                case State.Telegraph:
                    bool flashOn = Mathf.Repeat(stateTimer, flashInterval * 2f) < flashInterval;
                    spriteRenderer.color = flashOn ? telegraphColor : Color.white;
                    DrawTelegraphLine(); // follows the dasher if a hit knocks it back

                    if (stateTimer <= 0f)
                    {
                        Enter(State.Dash);
                    }

                    break;

                case State.Dash:
                    if (stateTimer <= 0f)
                    {
                        Enter(State.Recover);
                    }

                    break;

                case State.Recover:
                    if (stateTimer <= 0f)
                    {
                        Enter(State.Approach);
                    }

                    break;
            }
        }

        protected override Vector2 FacingDirection =>
            state == State.Telegraph || state == State.Dash ? dashDirection : base.FacingDirection;

        private void Enter(State next)
        {
            state = next;
            spriteRenderer.color = Color.white;
            telegraphLine.enabled = next == State.Telegraph;

            switch (next)
            {
                case State.Telegraph:
                    stateTimer = telegraphTime;
                    dashDirection = (TargetPosition - Position).normalized;
                    DrawTelegraphLine();
                    break;
                case State.Dash:
                    stateTimer = dashTime;
                    break;
                case State.Recover:
                    stateTimer = recoverTime;
                    break;
                default:
                    stateTimer = 0f;
                    break;
            }
        }

        private void DrawTelegraphLine()
        {
            // The line is as long as the dash will be, so it shows exactly where the danger is.
            float dashLength = Data.moveSpeed * dashSpeedMultiplier * dashTime;
            Vector2 start = Position;
            telegraphLine.SetPosition(0, start);
            telegraphLine.SetPosition(1, start + dashDirection * dashLength);
        }
    }
}
