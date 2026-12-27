using System;
using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Upgrades;

namespace ArenaSurvivor.Core
{
    public struct RunStats
    {
        public int WaveReached;
        public int BestWave;
        public bool IsNewBestWave;
        public bool IsVictory;
        public int LevelReached;
        public int EnemiesDefeated;
        public int BestKills;
        public float TimeSurvived;
    }

    public static class GameEvents
    {
        public static event Action<GameState> OnGameStateChanged;
        public static event Action<float, float> OnHealthChanged;
        public static event Action<float> OnPlayerDamaged;
        public static event Action<float, float, int, int> OnXPChanged;
        public static event Action<int> OnLevelUp;
        public static event Action<int, int> OnWeaponCountChanged;
        public static event Action<int, bool, float> OnWaveStarted;
        public static event Action<float, float, bool> OnWaveTimerUpdated;
        public static event Action<int, int> OnChallengeEnemiesUpdated;
        public static event Action<int> OnWaveEnded;
        public static event Action<int> OnBestWaveChanged;
        public static event Action<int> OnEnemyDefeated;
        public static event Action<RunStats> OnGameOver;
        public static event Action<List<UpgradeOption>, string, string, bool> OnUpgradeOptionsPresented;
        public static event Action<float, float> OnCameraShakeRequested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearStaticEvents()
        {
            OnGameStateChanged = null;
            OnHealthChanged = null;
            OnPlayerDamaged = null;
            OnXPChanged = null;
            OnLevelUp = null;
            OnWeaponCountChanged = null;
            OnWaveStarted = null;
            OnWaveTimerUpdated = null;
            OnChallengeEnemiesUpdated = null;
            OnWaveEnded = null;
            OnBestWaveChanged = null;
            OnEnemyDefeated = null;
            OnGameOver = null;
            OnUpgradeOptionsPresented = null;
            OnCameraShakeRequested = null;
        }

        public static void RaiseGameStateChanged(GameState state) => OnGameStateChanged?.Invoke(state);
        public static void RaiseHealthChanged(float currentHp, float maxHp) => OnHealthChanged?.Invoke(currentHp, maxHp);
        public static void RaisePlayerDamaged(float damage) => OnPlayerDamaged?.Invoke(damage);
        public static void RaiseXPChanged(float currentXp, float requiredXp, int level, int totalOrbsCollected) =>
            OnXPChanged?.Invoke(currentXp, requiredXp, level, totalOrbsCollected);
        public static void RaiseLevelUp(int newLevel) => OnLevelUp?.Invoke(newLevel);
        public static void RaiseWeaponCountChanged(int currentCount, int maxCount) => OnWeaponCountChanged?.Invoke(currentCount, maxCount);
        public static void RaiseWaveStarted(int waveNumber, bool isChallengeWave, float duration) => OnWaveStarted?.Invoke(waveNumber, isChallengeWave, duration);
        public static void RaiseWaveTimerUpdated(float timeRemaining, float totalDuration, bool isEndRush) => OnWaveTimerUpdated?.Invoke(timeRemaining, totalDuration, isEndRush);
        public static void RaiseChallengeEnemiesUpdated(int remainingEnemies, int totalEnemies) => OnChallengeEnemiesUpdated?.Invoke(remainingEnemies, totalEnemies);
        public static void RaiseWaveEnded(int completedWave) => OnWaveEnded?.Invoke(completedWave);
        public static void RaiseBestWaveChanged(int bestWave) => OnBestWaveChanged?.Invoke(bestWave);
        public static void RaiseEnemyDefeated(int totalEnemiesDefeated) => OnEnemyDefeated?.Invoke(totalEnemiesDefeated);
        public static void RaiseGameOver(RunStats stats) => OnGameOver?.Invoke(stats);
        public static void RaiseUpgradeOptionsPresented(List<UpgradeOption> options, string header, string subtitle, bool isWaveBonus) =>
            OnUpgradeOptionsPresented?.Invoke(options, header, subtitle, isWaveBonus);
        public static void RaiseCameraShakeRequested(float intensity, float duration) => OnCameraShakeRequested?.Invoke(intensity, duration);
    }
}
