using System;
using ScrapSwarm.Data;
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

        public static void RaisePlayerHealthChanged(float current, float max) => OnPlayerHealthChanged?.Invoke(current, max);
        public static void RaisePlayerDamaged(float amount) => OnPlayerDamaged?.Invoke(amount);
        public static void RaisePlayerDied() => OnPlayerDied?.Invoke();
        public static void RaiseEnemyKilled(EnemyData enemy, Vector2 position) => OnEnemyKilled?.Invoke(enemy, position);

        // Static fields survive between Play sessions when domain reload is turned off (Enter Play Mode Options).
        // Clearing them at startup stops a listener from the last session being called.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearListeners()
        {
            OnPlayerHealthChanged = null;
            OnPlayerDamaged = null;
            OnPlayerDied = null;
            OnEnemyKilled = null;
        }
    }
}
