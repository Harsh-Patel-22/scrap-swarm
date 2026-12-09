using System;
using ScrapSwarm.Data;
using ScrapSwarm.Gameplay;
using ScrapSwarm.Save;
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

        /// <summary>A weapon fired: (weapon, muzzle position, direction). Direction is zero for dropped Arc Mines.</summary>
        public static event Action<WeaponData, Vector2, Vector2> OnWeaponFired;

        /// <summary>An enemy took this much damage at this position (for damage numbers).</summary>
        public static event Action<Vector2, float> OnEnemyHit;

        /// <summary>XP value of a scrap pickup the player just collected.</summary>
        public static event Action<int> OnScrapCollected;

        /// <summary>(xp into level, xp needed for next level, level). Raised on every change, for the HUD.</summary>
        public static event Action<int, int, int> OnXpChanged;

        /// <summary>The countdown ended and the run is live.</summary>
        public static event Action OnRunStarted;

        /// <summary>(level, upgrade id) for each level-up card picked. The id is "coins" or "heal" for the fallback cards.</summary>
        public static event Action<int, string> OnUpgradePicked;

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

        /// <summary>The boss arrives in this many seconds: show the warning.</summary>
        public static event Action<float> OnBossIncoming;

        /// <summary>The boss is in the arena: show its health bar.</summary>
        public static event Action<EnemyData> OnBossSpawned;

        /// <summary>(current, max) boss hit points.</summary>
        public static event Action<float, float> OnBossHealthChanged;

        /// <summary>The boss's new phase, counted from 1 for display.</summary>
        public static event Action<int> OnBossPhaseChanged;

        public static event Action OnBossDefeated;

        /// <summary>The boss just released an attack (each burst ring, the summon, the charge launch).</summary>
        public static event Action<TitanAttack> OnBossAttack;

        /// <summary>An Arc Mine exploded at this position.</summary>
        public static event Action<Vector2> OnMineExploded;

        /// <summary>The run is over (victory or game over). The services save stats from it and log it.</summary>
        public static event Action<RunSummary> OnRunEnded;

        /// <summary>Coins this run would bank if it ended now (scrap / 2 + coin cards), for the HUD.</summary>
        public static event Action<int> OnRunCoinsChanged;

        /// <summary>A setting changed in the Settings screen (volumes, vibration, FPS counter).</summary>
        public static event Action<SettingsData> OnSettingsChanged;

        public static void RaisePlayerHealthChanged(float current, float max) => OnPlayerHealthChanged?.Invoke(current, max);
        public static void RaisePlayerDamaged(float amount) => OnPlayerDamaged?.Invoke(amount);
        public static void RaisePlayerDied() => OnPlayerDied?.Invoke();
        public static void RaiseEnemyKilled(EnemyData enemy, Vector2 position) => OnEnemyKilled?.Invoke(enemy, position);
        public static void RaiseWeaponFired(WeaponData weapon, Vector2 muzzle, Vector2 direction) => OnWeaponFired?.Invoke(weapon, muzzle, direction);
        public static void RaiseEnemyHit(Vector2 position, float damage) => OnEnemyHit?.Invoke(position, damage);
        public static void RaiseScrapCollected(int value) => OnScrapCollected?.Invoke(value);
        public static void RaiseXpChanged(int xp, int xpToNext, int level) => OnXpChanged?.Invoke(xp, xpToNext, level);
        public static void RaiseRunStarted() => OnRunStarted?.Invoke();
        public static void RaiseUpgradePicked(int level, string upgradeId) => OnUpgradePicked?.Invoke(level, upgradeId);
        public static void RaiseLevelUp(int level) => OnLevelUp?.Invoke(level);
        public static void RaiseHeatChanged(HeatSnapshot heat) => OnHeatChanged?.Invoke(heat);
        public static void RaiseOverheated() => OnOverheated?.Invoke();
        public static void RaiseVented(float heat) => OnVented?.Invoke(heat);
        public static void RaiseRunTimerTick(int seconds) => OnRunTimerTick?.Invoke(seconds);
        public static void RaiseBossIncoming(float seconds) => OnBossIncoming?.Invoke(seconds);
        public static void RaiseBossSpawned(EnemyData boss) => OnBossSpawned?.Invoke(boss);
        public static void RaiseBossHealthChanged(float current, float max) => OnBossHealthChanged?.Invoke(current, max);
        public static void RaiseBossPhaseChanged(int phase) => OnBossPhaseChanged?.Invoke(phase);
        public static void RaiseBossDefeated() => OnBossDefeated?.Invoke();
        public static void RaiseBossAttack(TitanAttack attack) => OnBossAttack?.Invoke(attack);
        public static void RaiseMineExploded(Vector2 position) => OnMineExploded?.Invoke(position);
        public static void RaiseRunEnded(RunSummary summary) => OnRunEnded?.Invoke(summary);
        public static void RaiseRunCoinsChanged(int coins) => OnRunCoinsChanged?.Invoke(coins);
        public static void RaiseSettingsChanged(SettingsData settings) => OnSettingsChanged?.Invoke(settings);

        // Static fields survive between Play sessions when domain reload is turned off (Enter Play Mode Options).
        // Clearing them at startup stops a listener from the last session being called.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearListeners()
        {
            OnPlayerHealthChanged = null;
            OnPlayerDamaged = null;
            OnPlayerDied = null;
            OnEnemyKilled = null;
            OnWeaponFired = null;
            OnEnemyHit = null;
            OnScrapCollected = null;
            OnXpChanged = null;
            OnRunStarted = null;
            OnUpgradePicked = null;
            OnLevelUp = null;
            OnHeatChanged = null;
            OnOverheated = null;
            OnVented = null;
            OnRunTimerTick = null;
            OnBossIncoming = null;
            OnBossSpawned = null;
            OnBossHealthChanged = null;
            OnBossPhaseChanged = null;
            OnBossDefeated = null;
            OnBossAttack = null;
            OnMineExploded = null;
            OnRunEnded = null;
            OnRunCoinsChanged = null;
            OnSettingsChanged = null;
        }
    }
}
