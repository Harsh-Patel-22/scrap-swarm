using ScrapSwarm.Ads;
using ScrapSwarm.Data;
using ScrapSwarm.Gameplay;
using ScrapSwarm.Progression;
using ScrapSwarm.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ScrapSwarm.Core
{
    /// <summary>
    /// The run's conductor in the Game scene. Owns the GameStateMachine and its states (GameStates.cs), turns
    /// gameplay events (player died, boss defeated) and input (pause) into state changes, and gives the states
    /// what they need: the wave clock, run progression and the screens.
    /// It is the only code that sets Time.timeScale during a run: through the states' Enter and Exit, and for hit-stop.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        // A long hitch (scene load, breakpoint) must not skip the countdown in a single frame.
        private const float MaxTickStep = 0.1f;

        // Spec 8's performance target: 60 fps with 300+ enemies.
        private const int StressTestEnemyCount = 300;

        [SerializeField] private WaveDirector waves;
        [SerializeField] private RunProgression progression;
        [SerializeField] private CountdownView countdown;
        [SerializeField] private PauseScreen pauseScreen;
        [SerializeField] private RunEndScreen endScreen;
        [SerializeField] private DeadScreen deadScreen;
        [SerializeField] private PlayerHealth player;

        [SerializeField] private int countdownSeconds = 3;

        // Renamed from the M4 deathBeat (1.5 s at full speed), so scenes pick up the new 0.5 s default.
        [Tooltip("Seconds (real time) of slow motion after the player dies, before the Dead screen.")]
        [SerializeField] private float deathSlowMoTime = 0.5f;

        [Tooltip("Time scale during the death beat.")]
        [SerializeField] private float deathSlowMoScale = 0.3f;

        [Tooltip("Seconds (real time) the game freezes on a vent or a boss phase change, to make the hit land.")]
        [SerializeField] private float hitStopTime = 0.04f;

        [Tooltip("Seconds (real time) of slow motion after the boss dies, before the Victory screen.")]
        [SerializeField] private float victoryBeat = 1.2f;

        [Tooltip("Share of max HP the rewarded revive restores (spec 4.11: 50 %).")]
        [SerializeField, Range(0.1f, 1f)] private float reviveHealth = 0.5f;

        [Tooltip("Seconds of invulnerability after a revive, longer than a normal hit's, to get clear of the swarm.")]
        [SerializeField] private float reviveInvulnerability = 2f;

        private readonly GameStateMachine machine = new GameStateMachine();

        // Indexed by GameStateId, so ChangeState(GameStateId.Playing) finds the instance without a lookup table.
        private IGameState[] states;
        private InputAction pauseAction;
        private float hitStopLeft;
        private PlayerHeat playerHeat;

        // Revive and Double Coins are each offered once: once per run, and once per end screen.
        private bool reviveUsed;
        private bool coinsDoubled;
        private GameStateId stateBeforeDeath;
        private RunSummary lastRun;

        internal WaveDirector Waves => waves;
        internal RunProgression Progression => progression;
        internal CountdownView Countdown => countdown;
        internal PauseScreen Pause => pauseScreen;
        internal DeadScreen DeadScreen => deadScreen;
        internal int CountdownSeconds => countdownSeconds;
        internal float DeathSlowMoTime => deathSlowMoTime;
        internal float DeathSlowMoScale => deathSlowMoScale;
        internal float VictoryBeat => victoryBeat;

        /// <summary>The Dead screen is offered only while the revive is unused and an ad can be shown (spec 4.11).</summary>
        internal bool CanOfferRevive => !reviveUsed && RewardedAd.IsReady;

        internal bool ReviveUsed => reviveUsed;

        /// <summary>Set once the boss warning has started, so it only happens once per run.</summary>
        internal bool BossStarted { get; set; }

        /// <summary>The spawned boss, for the Editor debug key.</summary>
        internal Enemy Boss { get; set; }

        public GameStateId? State => machine.CurrentId;
        public int Kills { get; private set; }

        private void Awake()
        {
            states = new IGameState[]
            {
                new CountdownState(this),
                new PlayingState(this),
                new PausedState(this),
                new LevelUpState(this),
                new BossIntroState(this),
                new DeadState(this),
                new GameOverState(this),
                new VictoryState(this),
            };

            // Each slot must hold the state with that id; a wrong order would be a confusing bug, so check it once.
            for (int i = 0; i < states.Length; i++)
            {
                Debug.Assert((int)states[i].Id == i, "[GameFlow] State array order doesn't match GameStateId.");
            }

            // Pause lives here rather than in ShipControls: it belongs to the run, not to the ship.
            pauseAction = new InputAction("Pause", InputActionType.Button);
            pauseAction.AddBinding("<Keyboard>/escape");
            pauseAction.AddBinding("<Gamepad>/start");

            pauseScreen.Bind(TogglePause, TogglePause, QuitToMenu);
            endScreen.Bind(Retry, QuitToMenu, WatchAdForDoubleCoins);
            deadScreen.Bind(WatchAdForRevive, GiveUp);

            // Same object as PlayerHealth; looked up once here, never in a loop.
            playerHeat = player.GetComponent<PlayerHeat>();
        }

        private void OnEnable()
        {
            pauseAction.Enable();
            GameEvents.OnPlayerDied += HandlePlayerDied;
            GameEvents.OnBossDefeated += HandleBossDefeated;
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
            GameEvents.OnVented += HandleVented;
            GameEvents.OnBossPhaseChanged += HandleBossPhaseChanged;
        }

        private void OnDisable()
        {
            pauseAction.Disable();
            GameEvents.OnPlayerDied -= HandlePlayerDied;
            GameEvents.OnBossDefeated -= HandleBossDefeated;
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
            GameEvents.OnVented -= HandleVented;
            GameEvents.OnBossPhaseChanged -= HandleBossPhaseChanged;
        }

        private void OnDestroy()
        {
            pauseAction.Dispose();
        }

        private void Start()
        {
            // Start, not Awake: every other object has run its Awake and OnEnable by now.
            ChangeState(GameStateId.Countdown);
        }

        private void Update()
        {
            if (pauseAction.WasPressedThisFrame())
            {
                TogglePause();
            }

            HandleDebugKeys();
            HandleStressTestToggle();
            TickHitStop();
            machine.Tick(Mathf.Min(Time.unscaledDeltaTime, MaxTickStep));
        }

        internal void ChangeState(GameStateId id)
        {
            // A state change ends any hit-stop; the new state's Enter sets the time scale it needs.
            hitStopLeft = 0f;
            machine.ChangeState(states[(int)id]);
        }

        internal bool IsIn(GameStateId id) => machine.CurrentId == id;

        /// <summary>Builds the summary, announces the end of the run and shows the end screen.</summary>
        internal void EndRun(bool victory)
        {
            int scrap = progression.ScrapCollected;
            var summary = new RunSummary(
                victory,
                (int)waves.Elapsed,
                progression.Level,
                Kills,
                scrap,
                RunRewards.CoinsEarned(scrap, victory, progression.BonusCoins));

            lastRun = summary;
            GameEvents.RaiseRunEnded(summary);
            endScreen.Show(summary, summary.CoinsEarned > 0 && RewardedAd.IsReady);
        }

        // ---------- Rewarded ads (spec 4.11) ----------

        private void WatchAdForRevive()
        {
            if (!IsIn(GameStateId.Dead))
            {
                return;
            }

            deadScreen.Hide();
            RewardedAd.Show(RewardedAd.Revive, rewarded =>
            {
                // The ad runs for seconds; make sure this object and the Dead state are still there.
                if (this == null || !IsIn(GameStateId.Dead))
                {
                    return;
                }

                if (rewarded)
                {
                    Revive();
                }
                else if (CanOfferRevive)
                {
                    deadScreen.Show(); // the ad failed but another may work: let the player choose again
                }
                else
                {
                    ChangeState(GameStateId.GameOver);
                }
            });
        }

        private void Revive()
        {
            reviveUsed = true;
            player.Revive(reviveHealth, reviveInvulnerability);

            // Back to where the player died, so a death during the boss warning still spawns the boss.
            ChangeState(stateBeforeDeath);

            // After the state change: the vent's hit-stop and shake only run during live play.
            playerHeat.FreeVent();
        }

        private void GiveUp()
        {
            if (IsIn(GameStateId.Dead))
            {
                ChangeState(GameStateId.GameOver);
            }
        }

        private void WatchAdForDoubleCoins()
        {
            if (coinsDoubled)
            {
                return;
            }

            RewardedAd.Show(RewardedAd.DoubleCoins, rewarded =>
            {
                if (this == null)
                {
                    return;
                }

                if (!rewarded)
                {
                    endScreen.SetDoubleCoinsOffered(RewardedAd.IsReady);
                    return;
                }

                coinsDoubled = true;
                RunRecord.ApplyDoubleCoins(Services.Save.Data, lastRun);
                Services.Save.Save();
                endScreen.ShowCoinsDoubled();
            });
        }

        private void TogglePause()
        {
            // Only between Playing and Paused (spec 5). Pausing mid-countdown or on the level-up screen isn't needed:
            // the game is already frozen there.
            if (IsIn(GameStateId.Playing))
            {
                ChangeState(GameStateId.Paused);
            }
            else if (IsIn(GameStateId.Paused) && !pauseScreen.TryCloseSettings())
            {
                ChangeState(GameStateId.Playing);
            }
        }

        private void HandlePlayerDied()
        {
            if (IsIn(GameStateId.Playing) || IsIn(GameStateId.BossIntro))
            {
                stateBeforeDeath = machine.CurrentId.Value;
                ChangeState(GameStateId.Dead);
            }
        }

        private void HandleBossDefeated()
        {
            if (IsIn(GameStateId.Playing))
            {
                ChangeState(GameStateId.Victory);
            }
        }

        private void HandleEnemyKilled(EnemyData enemy, Vector2 position) => Kills++;

        private void HandleVented(float heat) => HitStop();

        private void HandleBossPhaseChanged(int phase)
        {
            // Phase 1 is announced when the boss spawns; only real changes get the freeze.
            if (phase > 1)
            {
                HitStop();
            }
        }

        /// <summary>
        /// Freezes the game for a few frames (spec 7: 0.04 s). Only during live play, where the time scale is 1;
        /// on frozen or slow-motion screens it would fight the state's own time scale.
        /// </summary>
        private void HitStop()
        {
            if (!IsIn(GameStateId.Playing) && !IsIn(GameStateId.BossIntro))
            {
                return;
            }

            hitStopLeft = hitStopTime;
            Time.timeScale = 0f;
        }

        private void TickHitStop()
        {
            if (hitStopLeft <= 0f)
            {
                return;
            }

            // Real time, because game time is stopped.
            hitStopLeft -= Time.unscaledDeltaTime;
            if (hitStopLeft <= 0f)
            {
                Time.timeScale = 1f;
            }
        }

        private static void Retry()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private static void QuitToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneNames.MainMenu);
        }

        /// <summary>
        /// The Profiler stress test, in the Editor (F4) and in development builds (a three-finger tap on a phone):
        /// keeps 300 drones alive and makes the ship invulnerable, so frame time can be measured under full load.
        /// A runtime check rather than #if: Unity 6.6 deprecates the DEVELOPMENT_BUILD define. Debug.isDebugBuild is
        /// true in the Editor and in development builds, false in release builds, where this returns at once.
        /// </summary>
        private void HandleStressTestToggle()
        {
            if (!Debug.isDebugBuild)
            {
                return;
            }

            bool keyPressed = Keyboard.current != null && Keyboard.current.f4Key.wasPressedThisFrame;

            // The third finger touching down this frame.
            bool threeFingerTap = Touchscreen.current != null && Touchscreen.current.touches[2].press.wasPressedThisFrame;

            if ((!keyPressed && !threeFingerTap) || !IsIn(GameStateId.Playing))
            {
                return;
            }

            bool on = waves.StressTestEnemies == 0;
            waves.StressTestEnemies = on ? StressTestEnemyCount : 0;
            player.Invulnerable = on;
            Debug.Log("[Debug] Stress test " + (on ? "on: keeping " + StressTestEnemyCount + " drones alive, ship invulnerable." : "off."));
        }

        // Editor-only test shortcuts. The #if removes the code from player builds entirely.
        private void HandleDebugKeys()
        {
#if UNITY_EDITOR
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            // F1: jump the clock to 10 s before the boss (4:50 with the default 5:00 boss).
            if (keyboard.f1Key.wasPressedThisFrame && IsIn(GameStateId.Playing) && !BossStarted)
            {
                waves.JumpTo(waves.Profile.bossTime - 10f);
                Debug.Log("[Debug] F1: clock jumped to " + (waves.Profile.bossTime - 10f) + " s.");
            }

            // F2: take 10 % off the boss's health, to reach the phase changes and Victory quickly.
            if (keyboard.f2Key.wasPressedThisFrame && Boss != null && Boss.Data != null)
            {
                Boss.TakeDamage(Boss.Data.maxHp * 0.1f, Vector2.zero);
            }

            // F3: pretend no ad is loaded (or loaded again), to test that the ad buttons hide.
            if (keyboard.f3Key.wasPressedThisFrame && Services.Ads is MockAdService mockAds)
            {
                mockAds.Available = !mockAds.Available;
                Debug.Log("[Debug] F3: mock ads " + (mockAds.Available ? "available." : "unavailable."));
            }
#endif
        }
    }
}
