using UnityEngine;

namespace ScrapSwarm.Core
{
    // The run's states (spec 5). Each one is small: Enter sets things up (time scale, screens), Exit undoes them,
    // Tick decides when to move on. Transitions:
    //   Countdown → Playing ⇄ Paused
    //   Playing → LevelUp → Playing
    //   Playing → BossIntro → Playing
    //   Playing / BossIntro → Dead → (Revive → back to the state the player died in) | GameOver
    //   Playing → Victory

    /// <summary>"3, 2, 1" with the game frozen, then "GO!".</summary>
    internal sealed class CountdownState : IGameState
    {
        private static readonly string[] Numbers = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

        private readonly GameFlow flow;
        private float timeLeft;
        private int shownNumber;

        public CountdownState(GameFlow flow) => this.flow = flow;

        public GameStateId Id => GameStateId.Countdown;

        public void Enter()
        {
            Time.timeScale = 0f;
            timeLeft = flow.CountdownSeconds;
            shownNumber = -1;
        }

        public void Tick(float unscaledDeltaTime)
        {
            timeLeft -= unscaledDeltaTime;
            if (timeLeft <= 0f)
            {
                flow.ChangeState(GameStateId.Playing);
                return;
            }

            int number = Mathf.CeilToInt(timeLeft);
            if (number != shownNumber)
            {
                shownNumber = number;
                flow.Countdown.Show(Numbers[Mathf.Min(number, Numbers.Length - 1)]);
            }
        }

        public void Exit()
        {
            flow.Countdown.Show("GO!", 0.6f);
            Time.timeScale = 1f;
            GameEvents.RaiseRunStarted();
        }
    }

    /// <summary>Normal play. Watches for pending level-ups and the boss warning time.</summary>
    internal sealed class PlayingState : IGameState
    {
        private readonly GameFlow flow;

        public PlayingState(GameFlow flow) => this.flow = flow;

        public GameStateId Id => GameStateId.Playing;

        public void Enter()
        {
            Time.timeScale = 1f;
            flow.Pause.SetPauseButtonVisible(true);
        }

        public void Tick(float unscaledDeltaTime)
        {
            // Polled here, not opened by RunProgression itself, so a level-up can only interrupt Playing,
            // never the countdown, the boss warning or the end screens.
            if (flow.Progression.HasPendingLevelUp)
            {
                flow.ChangeState(GameStateId.LevelUp);
                return;
            }

            if (!flow.BossStarted && flow.Waves.BossWarningDue)
            {
                flow.ChangeState(GameStateId.BossIntro);
            }
        }

        public void Exit()
        {
            flow.Pause.SetPauseButtonVisible(false);
        }
    }

    internal sealed class PausedState : IGameState
    {
        private readonly GameFlow flow;

        public PausedState(GameFlow flow) => this.flow = flow;

        public GameStateId Id => GameStateId.Paused;

        public void Enter()
        {
            Time.timeScale = 0f;
            flow.Pause.Show();
        }

        public void Tick(float unscaledDeltaTime)
        {
        }

        public void Exit()
        {
            flow.Pause.Hide();
            Time.timeScale = 1f;
        }
    }

    /// <summary>Frozen while the player picks cards. RunProgression runs the cards and calls back when done.</summary>
    internal sealed class LevelUpState : IGameState
    {
        private readonly GameFlow flow;

        public LevelUpState(GameFlow flow) => this.flow = flow;

        public GameStateId Id => GameStateId.LevelUp;

        public void Enter()
        {
            Time.timeScale = 0f;
            flow.Progression.BeginChoosing(BackToPlaying);
        }

        public void Tick(float unscaledDeltaTime)
        {
        }

        public void Exit()
        {
            Time.timeScale = 1f;
        }

        private void BackToPlaying() => flow.ChangeState(GameStateId.Playing);
    }

    /// <summary>
    /// The few seconds before the boss: regular waves stop, the warning shows, play continues.
    /// When the clock reaches the boss time, the boss spawns and play goes on in Playing.
    /// </summary>
    internal sealed class BossIntroState : IGameState
    {
        private readonly GameFlow flow;

        public BossIntroState(GameFlow flow) => this.flow = flow;

        public GameStateId Id => GameStateId.BossIntro;

        public void Enter()
        {
            Time.timeScale = 1f; // every state sets its own time scale, so a hit-stop can never leave it at 0

            // Entered again after a revive (the player died during the warning): the warning is already up.
            if (flow.BossStarted)
            {
                return;
            }

            flow.BossStarted = true;
            flow.Waves.StopWaves();
            GameEvents.RaiseBossIncoming(Mathf.Max(0f, flow.Waves.Profile.bossTime - flow.Waves.Elapsed));
        }

        public void Tick(float unscaledDeltaTime)
        {
            if (flow.Waves.BossDue)
            {
                flow.Boss = flow.Waves.SpawnBoss();
                flow.ChangeState(GameStateId.Playing);
            }
        }

        public void Exit()
        {
        }
    }

    /// <summary>
    /// The death beat: half a second of slow motion (spec 7). Then, if the revive is still unused this run and an
    /// ad is ready, the game freezes on the Dead screen ("Revive? (watch ad)" or "Give up"); otherwise Game Over.
    /// The GameFlow handles the two buttons.
    /// </summary>
    internal sealed class DeadState : IGameState
    {
        private readonly GameFlow flow;
        private float timeLeft;
        private bool offering;

        public DeadState(GameFlow flow) => this.flow = flow;

        public GameStateId Id => GameStateId.Dead;

        public void Enter()
        {
            Time.timeScale = flow.DeathSlowMoScale;
            timeLeft = flow.DeathSlowMoTime;
            offering = false;
        }

        public void Tick(float unscaledDeltaTime)
        {
            if (offering)
            {
                return; // waiting for the player's choice
            }

            timeLeft -= unscaledDeltaTime;
            if (timeLeft > 0f)
            {
                return;
            }

            if (!flow.CanOfferRevive)
            {
                // Once per death, so a log shows why there was no revive screen.
                Debug.Log("[Ads] No revive offer: " + (flow.ReviveUsed ? "already used this run." : "no rewarded ad is ready."));
                flow.ChangeState(GameStateId.GameOver);
                return;
            }

            offering = true;
            Time.timeScale = 0f;
            flow.DeadScreen.Show();
        }

        public void Exit()
        {
            flow.DeadScreen.Hide();
        }
    }

    /// <summary>The end of a lost run: frozen, with the end screen. Left only by loading another scene.</summary>
    internal sealed class GameOverState : IGameState
    {
        private readonly GameFlow flow;

        public GameOverState(GameFlow flow) => this.flow = flow;

        public GameStateId Id => GameStateId.GameOver;

        public void Enter()
        {
            Time.timeScale = 0f;
            flow.EndRun(false);
        }

        public void Tick(float unscaledDeltaTime)
        {
        }

        public void Exit()
        {
        }
    }

    /// <summary>The boss is dead: a moment of slow motion, then freeze and show the end screen.</summary>
    internal sealed class VictoryState : IGameState
    {
        private const float SlowMotion = 0.25f;

        private readonly GameFlow flow;
        private float timeLeft;
        private bool shown;

        public VictoryState(GameFlow flow) => this.flow = flow;

        public GameStateId Id => GameStateId.Victory;

        public void Enter()
        {
            Time.timeScale = SlowMotion;
            timeLeft = flow.VictoryBeat;
            shown = false;
        }

        public void Tick(float unscaledDeltaTime)
        {
            if (shown)
            {
                return;
            }

            timeLeft -= unscaledDeltaTime;
            if (timeLeft <= 0f)
            {
                shown = true;
                Time.timeScale = 0f;
                flow.EndRun(true);
            }
        }

        public void Exit()
        {
        }
    }
}
