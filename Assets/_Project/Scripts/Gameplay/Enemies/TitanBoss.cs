using System;
using ScrapSwarm.Core;
using ScrapSwarm.Data;
using UnityEngine;

namespace ScrapSwarm.Gameplay
{
    public enum TitanAttack
    {
        RadialBurst,
        SummonDrones,
        Charge,
    }

    /// <summary>How the Titan fights in one phase. One entry per phase, edited on the prefab.</summary>
    [Serializable]
    public struct TitanPhase
    {
        [Tooltip("Seconds of plain chasing between attacks.")]
        public float attackInterval;

        [Tooltip("Multiplier on the EnemyData move speed.")]
        public float moveSpeedMultiplier;

        [Tooltip("Bullets in each ring of the radial burst.")]
        public int burstBullets;

        [Tooltip("Rings per burst, fired one after another; every other ring is turned half a gap so they interleave.")]
        public int burstRings;

        [Tooltip("The attacks of this phase, used in this order and repeated.")]
        public TitanAttack[] rotation;
    }

    /// <summary>
    /// The Scrap Titan boss: an Enemy with a small state machine of its own. It enters fast from the top of the
    /// screen, then chases slowly and attacks in a fixed rotation: a radial bullet burst, a summon of 8 drones and
    /// a telegraphed charge. At 66 % and 33 % HP it changes phase: shorter gaps, denser bursts, more attacks.
    /// A fixed rotation (rather than random picks) lets the player learn the pattern, which is fairer for a boss.
    /// Health, knockback, pooling and the kill event come from Enemy.
    /// </summary>
    public class TitanBoss : Enemy
    {
        private enum Mode { Entering, Chasing, WindUp, Firing, Telegraph, Charging, Recover }

        [Header("Phases")]
        [Tooltip("Health fractions where the next phase starts, highest first. One fewer than the phases.")]
        [SerializeField] private float[] phaseThresholds = { 0.66f, 0.33f };

        // Defaults here are what a freshly added component (and so the setup script) gets; tune them on the prefab.
        [SerializeField] private TitanPhase[] phases =
        {
            new TitanPhase
            {
                attackInterval = 2.6f, moveSpeedMultiplier = 1f, burstBullets = 14, burstRings = 1,
                rotation = new[] { TitanAttack.RadialBurst, TitanAttack.Charge },
            },
            new TitanPhase
            {
                attackInterval = 2.2f, moveSpeedMultiplier = 1.15f, burstBullets = 18, burstRings = 2,
                rotation = new[] { TitanAttack.RadialBurst, TitanAttack.SummonDrones, TitanAttack.Charge },
            },
            new TitanPhase
            {
                attackInterval = 1.6f, moveSpeedMultiplier = 1.3f, burstBullets = 22, burstRings = 3,
                rotation = new[] { TitanAttack.RadialBurst, TitanAttack.Charge, TitanAttack.SummonDrones, TitanAttack.Charge },
            },
        };

        [Header("Entrance")]
        [Tooltip("Speed multiplier while entering, so the fight starts quickly instead of with a long slow walk.")]
        [SerializeField] private float enterSpeedMultiplier = 3f;

        [Tooltip("The entrance ends and attacks begin once this close to the player.")]
        [SerializeField] private float engageDistance = 6f;

        [Header("Radial burst")]
        [Tooltip("Flashing before a burst or summon, so the player sees it coming.")]
        [SerializeField] private float windUpTime = 0.5f;

        [SerializeField] private float ringInterval = 0.3f;
        [SerializeField] private float bulletSpeed = 4.5f;
        [SerializeField] private float bulletDamage = 12f;
        [SerializeField] private float bulletLifetime = 5f;

        [Tooltip("Bullets start this far from the centre, at the hull's edge.")]
        [SerializeField] private float muzzleRadius = 1.4f;

        [Header("Summon")]
        [SerializeField] private EnemyData minion;
        [SerializeField] private int summonCount = 8;
        [SerializeField] private float summonRadius = 2.5f;

        [Header("Charge")]
        [SerializeField] private LineRenderer chargeLine;
        [SerializeField] private float chargeTelegraphTime = 0.9f;
        [SerializeField] private float chargeSpeed = 10f;
        [SerializeField] private float chargeTime = 0.8f;

        [Tooltip("Standing still after a charge: the player's window to hit back.")]
        [SerializeField] private float chargeRecoverTime = 0.8f;

        [Header("Colours")]
        [Tooltip("Hull tint per phase: the Titan gets redder as it takes damage.")]
        [SerializeField] private Color[] phaseTints = { Color.white, new Color(1f, 0.8f, 0.62f), new Color(1f, 0.55f, 0.5f) };

        [SerializeField] private Color burstFlash = new Color(1f, 0.65f, 0.2f);
        [SerializeField] private Color summonFlash = new Color(0.45f, 0.9f, 1f);
        [SerializeField] private Color chargeFlash = new Color(1f, 0.2f, 0.2f);
        [SerializeField] private float flashInterval = 0.1f;

        private BossPhaseTracker tracker;
        private Mode mode;
        private float modeTimer;
        private float attackTimer;
        private int rotationIndex;
        private TitanAttack currentAttack;
        private int ringsFired;
        private Vector2 chargeDirection;
        private Color windUpColor;

        private TitanPhase CurrentPhase => phases[Mathf.Min(tracker.Phase, phases.Length - 1)];
        private Color Tint => phaseTints[Mathf.Min(tracker.Phase, phaseTints.Length - 1)];

        protected override void Awake()
        {
            base.Awake();
            tracker = new BossPhaseTracker(phaseThresholds);
            chargeLine.enabled = false;

            if (phases.Length != tracker.PhaseCount)
            {
                Debug.LogError("[TitanBoss] " + tracker.PhaseCount + " phases from the thresholds, but " + phases.Length + " phase entries.", this);
            }
        }

        protected override void OnSpawned()
        {
            tracker.Reset();
            rotationIndex = 0;
            SetMode(Mode.Entering, 0f);
            attackTimer = CurrentPhase.attackInterval;

            GameEvents.RaiseBossSpawned(Data);
            GameEvents.RaiseBossHealthChanged(CurrentHp, MaxHp);
            GameEvents.RaiseBossPhaseChanged(1);
        }

        protected override Vector2 GetMoveVelocity()
        {
            float speed = Data.moveSpeed * CurrentPhase.moveSpeedMultiplier;
            switch (mode)
            {
                case Mode.Entering:
                    return ChaseVelocity(speed * enterSpeedMultiplier);
                case Mode.Chasing:
                    return ChaseVelocity(speed);
                case Mode.WindUp:
                case Mode.Firing:
                    return ChaseVelocity(speed * 0.5f); // keeps creeping forward while it shoots
                case Mode.Charging:
                    return chargeDirection * chargeSpeed;
                default:
                    return Vector2.zero; // telegraphing or recovering: hold still
            }
        }

        protected override void Tick(float deltaTime)
        {
            modeTimer -= deltaTime;

            switch (mode)
            {
                case Mode.Entering:
                    if ((TargetPosition - Position).sqrMagnitude <= engageDistance * engageDistance)
                    {
                        SetMode(Mode.Chasing, 0f);
                    }

                    break;

                case Mode.Chasing:
                    attackTimer -= deltaTime;
                    if (attackTimer <= 0f)
                    {
                        StartNextAttack();
                    }

                    break;

                case Mode.WindUp:
                    Flash(windUpColor);
                    if (modeTimer <= 0f)
                    {
                        if (currentAttack == TitanAttack.RadialBurst)
                        {
                            ringsFired = 0;
                            SetMode(Mode.Firing, 0f); // first ring on the next frame
                        }
                        else
                        {
                            SummonDrones();
                            GameEvents.RaiseBossAttack(TitanAttack.SummonDrones);
                            FinishAttack();
                        }
                    }

                    break;

                case Mode.Firing:
                    if (modeTimer <= 0f)
                    {
                        FireRing(ringsFired);
                        GameEvents.RaiseBossAttack(TitanAttack.RadialBurst);
                        ringsFired++;
                        modeTimer = ringInterval;
                        if (ringsFired >= CurrentPhase.burstRings)
                        {
                            FinishAttack();
                        }
                    }

                    break;

                case Mode.Telegraph:
                    Flash(chargeFlash);
                    DrawChargeLine(); // follows the Titan if something nudges it
                    if (modeTimer <= 0f)
                    {
                        SetMode(Mode.Charging, chargeTime);
                        GameEvents.RaiseBossAttack(TitanAttack.Charge);
                    }

                    break;

                case Mode.Charging:
                    // Stop early at the arena wall, so a charge never carries the Titan out of the play area.
                    // Checks a point just ahead, so a charge that starts near a wall and heads inward still runs.
                    Vector2 ahead = Position + chargeDirection * 0.5f;
                    bool atWall = Arena.Clamp(ahead, 2f) != ahead;
                    if (modeTimer <= 0f || atWall)
                    {
                        SetMode(Mode.Recover, chargeRecoverTime);
                    }

                    break;

                case Mode.Recover:
                    if (modeTimer <= 0f)
                    {
                        FinishAttack();
                    }

                    break;
            }
        }

        protected override Vector2 FacingDirection =>
            mode == Mode.Telegraph || mode == Mode.Charging ? chargeDirection : TargetPosition - Position;

        protected override void OnDamaged()
        {
            GameEvents.RaiseBossHealthChanged(CurrentHp, MaxHp);

            if (!tracker.Update(CurrentHp / MaxHp))
            {
                return;
            }

            GameEvents.RaiseBossPhaseChanged(tracker.Phase + 1);

            // Start the new phase's rotation from its first attack, and soon, so the change is felt right away.
            rotationIndex = 0;
            attackTimer = Mathf.Min(attackTimer, 0.6f);
            if (mode == Mode.Chasing || mode == Mode.Entering)
            {
                spriteRenderer.color = Tint; // flashing modes set the colour every frame anyway
            }
        }

        protected override void OnDied()
        {
            chargeLine.enabled = false;
            GameEvents.RaiseBossHealthChanged(0f, MaxHp);
            GameEvents.RaiseBossDefeated();
        }

        private void StartNextAttack()
        {
            TitanAttack[] rotation = CurrentPhase.rotation;
            currentAttack = rotation[rotationIndex % rotation.Length];
            rotationIndex++;

            switch (currentAttack)
            {
                case TitanAttack.Charge:
                    // Aim is locked when the telegraph starts, so a player who reads the line can step out of it.
                    chargeDirection = (TargetPosition - Position).normalized;
                    SetMode(Mode.Telegraph, chargeTelegraphTime);
                    DrawChargeLine();
                    break;
                case TitanAttack.RadialBurst:
                    windUpColor = burstFlash;
                    SetMode(Mode.WindUp, windUpTime);
                    break;
                case TitanAttack.SummonDrones:
                    windUpColor = summonFlash;
                    SetMode(Mode.WindUp, windUpTime);
                    break;
            }
        }

        private void FinishAttack()
        {
            SetMode(Mode.Chasing, 0f);
            attackTimer = CurrentPhase.attackInterval;
        }

        private void SetMode(Mode next, float duration)
        {
            mode = next;
            modeTimer = duration;
            spriteRenderer.color = Tint;
            chargeLine.enabled = next == Mode.Telegraph;
        }

        private void Flash(Color color)
        {
            bool flashOn = Mathf.Repeat(modeTimer, flashInterval * 2f) < flashInterval;
            spriteRenderer.color = flashOn ? color : Tint;
        }

        private void FireRing(int ringIndex)
        {
            int count = CurrentPhase.burstBullets;
            float step = Mathf.PI * 2f / count;

            // Every other ring is turned by half a gap, so the rings interleave and there's no safe line to stand on.
            float offset = (ringIndex % 2) * step * 0.5f;

            for (int i = 0; i < count; i++)
            {
                float angle = offset + i * step;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                EnemyBullet bullet = Context.Bullets.Get();
                bullet.Launch(Context.Bullets, Position + direction * muzzleRadius, direction, bulletSpeed, bulletDamage, bulletLifetime);
            }
        }

        private void SummonDrones()
        {
            if (minion == null)
            {
                return;
            }

            // No enemy-cap check: regular waves stop when the boss arrives, so the count only falls during the fight.
            float step = Mathf.PI * 2f / summonCount;
            for (int i = 0; i < summonCount; i++)
            {
                Vector2 direction = new Vector2(Mathf.Cos(i * step), Mathf.Sin(i * step));
                Context.Spawner.Spawn(minion, Arena.Clamp(Position + direction * summonRadius, 0.5f));
            }
        }

        private void DrawChargeLine()
        {
            // As long as the charge will be, so it shows exactly where the danger is.
            Vector2 start = Position;
            chargeLine.SetPosition(0, start);
            chargeLine.SetPosition(1, start + chargeDirection * (chargeSpeed * chargeTime));
        }
    }
}
