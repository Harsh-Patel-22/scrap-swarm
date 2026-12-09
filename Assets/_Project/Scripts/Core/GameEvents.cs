using System;
using ScrapSwarm.Data;
using ScrapSwarm.Gameplay;
using UnityEngine;

namespace ScrapSwarm.Core
{
    /// <summary>
    /// Global gameplay events. A sender doesn't know who listens (HUD, audio, analytics), so systems stay decoupled.
    /// Listeners subscribe in OnEnable and unsubscribe in OnDisable, so a destroyed object is never called.
    /// C# only lets the declaring class invoke an event, hence the Raise methods.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>(current, max) hit points. Also raised once at spawn so the HUD starts correct.</summary>
        public static event Action<float, float> OnPlayerHealthChanged;

        /// <summary>Damage the player just took.</summary>
        public static event Action<float> OnPlayerDamaged;

        public static event Action OnPlayerDied;

        /// <summary>Which enemy died and where (scrap drops in M2 use the position).</summary>
        public static event Action<EnemyData, Vector2> OnEnemyKilled;

        /// <summary>XP value of a scrap pickup the player just collected.</summary>
        public static event Action<int> OnScrapCollected;

        /// <summary>(xp into level, xp needed for next level, level). Raised on every change, for the HUD.</summary>
        public static event Action<int, int, int> OnXpChanged;

        /// <summary>The new level. Raised once per level gained, before the level-up cards open.</summary>
        public static event Action<int> OnLevelUp;

        /// <summary>Heat, lockout and vent readiness. Raised every frame while the run is playing, for the HUD.</summary>
        public static event Action<HeatSnapshot> OnHeatChanged;

        /// <summary>A shot pushed heat to 100: weapons are locked.</summary>
        public static event Action OnOverheated;

        /// <summary>The player vented; the value is the heat that was dumped.</summary>
        public static event Action<float> OnVented;

        /// <summary>Whole seconds since the run started. Raised once per second, so the timer text isn't rebuilt every frame.</summary>
        public static event Action<int> OnRunTimerTick;

        public static void RaisePlayerHealthChanged(float current, float max) => OnPlayerHealthChanged?.Invoke(current, max);
        public static void RaisePlayerDamaged(float amount) => OnPlayerDamaged?.Invoke(amount);
        public static void RaisePlayerDied() => OnPlayerDied?.Invoke();
        public static void RaiseEnemyKilled(EnemyData enemy, Vector2 position) => OnEnemyKilled?.Invoke(enemy, position);
        public static void RaiseScrapCollected(int value) => OnScrapCollected?.Invoke(value);
        public static void RaiseXpChanged(int xp, int xpToNext, int level) => OnXpChanged?.Invoke(xp, xpToNext, level);
        public static void RaiseLevelUp(int level) => OnLevelUp?.Invoke(level);
        public static void RaiseHeatChanged(HeatSnapshot heat) => OnHeatChanged?.Invoke(heat);
        public static void RaiseOverheated() => OnOverheated?.Invoke();
        public static void RaiseVented(float heat) => OnVented?.Invoke(heat);
        public static void RaiseRunTimerTick(int seconds) => OnRunTimerTick?.Invoke(seconds);

        // Static fields survive between Play sessions when domain reload is turned off (Enter Play Mode Options).
        // Clearing them at startup stops a listener from the last session being called.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearListeners()
        {
            OnPlayerHealthChanged = null;
            OnPlayerDamaged = null;
            OnPlayerDied = null;
            OnEnemyKilled = null;
            OnScrapCollected = null;
            OnXpChanged = null;
            OnLevelUp = null;
            OnHeatChanged = null;
            OnOverheated = null;
            OnVented = null;
            OnRunTimerTick = null;
        }
    }
}
