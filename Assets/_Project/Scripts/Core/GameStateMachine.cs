namespace ScrapSwarm.Core
{
    /// <summary>The in-game states (spec section 5). Used for logging and for asking "which state are we in?".</summary>
    public enum GameStateId
    {
        Countdown,
        Playing,
        Paused,
        LevelUp,
        BossIntro,
        Dead,
        GameOver,
        Victory,
    }

    /// <summary>
    /// One state of the run. Enter and Exit are where a state sets up and undoes what it owns
    /// (time scale, which screen is open), so no other code has to remember to do it.
    /// </summary>
    public interface IGameState
    {
        GameStateId Id { get; }

        void Enter();

        /// <summary>Called every frame with unscaled time, so states that freeze the game (timeScale 0) still tick.</summary>
        void Tick(float unscaledDeltaTime);

        void Exit();
    }

    /// <summary>
    /// A minimal finite state machine: exactly one current state, and every change runs the old state's Exit
    /// before the new state's Enter. Plain C# (no MonoBehaviour), so the rules are unit tested.
    /// </summary>
    public sealed class GameStateMachine
    {
        private bool changing;

        public IGameState Current { get; private set; }

        public GameStateId? CurrentId => Current?.Id;

        /// <summary>
        /// Switches to <paramref name="next"/>. Changing to the state that is already current does nothing,
        /// so a repeated request (two death events in one frame) can't restart a state.
        /// </summary>
        public void ChangeState(IGameState next)
        {
            if (next == null)
            {
                throw new System.ArgumentNullException(nameof(next));
            }

            if (next == Current)
            {
                return;
            }

            // Changing state from inside Enter or Exit would run the two states' code interleaved and is easy
            // to do by accident; fail loudly instead. A state that wants to move on does it from Tick.
            if (changing)
            {
                throw new System.InvalidOperationException(
                    "ChangeState(" + next.Id + ") called during another state change. Change state from Tick instead.");
            }

            changing = true;
            try
            {
                Current?.Exit();
                Current = next;
                Current.Enter();
            }
            finally
            {
                changing = false;
            }
        }

        public void Tick(float unscaledDeltaTime) => Current?.Tick(unscaledDeltaTime);
    }
}
