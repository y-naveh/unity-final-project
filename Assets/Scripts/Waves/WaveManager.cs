using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Core;
using ArenaSurvivor.Enemies;
using ArenaSurvivor.Pickups;
using ArenaSurvivor.Weapons;

namespace ArenaSurvivor.Waves
{
    public class WaveManager : MonoBehaviour
    {
        private enum WavePhase
        {
            Idle,
            ActiveWave,
            InterWaveTransition
        }

        [Header("References")]
        [SerializeField] private WaveSystemConfig waveConfig;
        [SerializeField] private GameBalanceConfig balanceConfig;
        [SerializeField] private ArenaBounds arenaBounds;
        [SerializeField] private Transform playerTransform;

        private readonly List<EnemyData> eligibleEnemies = new List<EnemyData>(8);
        private readonly List<SpawnIndicator> pendingIndicators = new List<SpawnIndicator>(32);
        private readonly Queue<EnemyData> challengeSpawnQueue = new Queue<EnemyData>(64);

        private WavePhase phase = WavePhase.Idle;
        private bool isCurrentWaveChallenge;
        private float currentWaveDuration;
        private float waveTimeRemaining;
        private float spawnCooldownTimer;
        private bool waitingForMagnetizedOrbs;
        private float currentDamageMultiplier = 1f;

        private int remainingTimedBudget;
        private int endRushReserveBudget;
        private int cheapestEligibleCost = 1;

        private int challengeTotalEnemies;
        private int challengeEnemiesRemaining;
        private int pendingWaveUpgradeCount;
        private int pendingWaveUpgradeNumber;

        public int CurrentWave { get; private set; }
        public bool IsChallengeWave => isCurrentWaveChallenge;
        public WaveSystemConfig Config => waveConfig;

        public void StartWaves()
        {
            StopAndReset();
            StartWave(1);
        }

        public void StopAndReset()
        {
            phase = WavePhase.Idle;
            CurrentWave = 0;
            isCurrentWaveChallenge = false;
            waveTimeRemaining = 0f;
            waitingForMagnetizedOrbs = false;
            pendingWaveUpgradeCount = 0;
            pendingWaveUpgradeNumber = 0;
            challengeSpawnQueue.Clear();
            CancelPendingSpawns();
            Pickup.ClearPickups(PickupType.Health);
        }

        public void StopWavesPreserveStats()
        {
            phase = WavePhase.Idle;
            waitingForMagnetizedOrbs = false;
            pendingWaveUpgradeCount = 0;
            pendingWaveUpgradeNumber = 0;
            challengeSpawnQueue.Clear();
            CancelPendingSpawns();
        }

        public void CancelPendingSpawns()
        {
            for (int i = pendingIndicators.Count - 1; i >= 0; i--)
            {
                if (pendingIndicators[i] != null) pendingIndicators[i].Cancel();
            }
            pendingIndicators.Clear();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            if (waveConfig == null) return;

            float dt = Time.deltaTime;
            if (phase == WavePhase.ActiveWave)
            {
                if (isCurrentWaveChallenge) TickChallengeWave(dt);
                else TickTimedWave(dt);
            }
            else if (phase == WavePhase.InterWaveTransition)
            {
                TickInterWaveTransition();
            }
        }

        private void TickInterWaveTransition()
        {
            if (waitingForMagnetizedOrbs)
            {
                if (Pickup.ActiveXPCount > 0) return;
                waitingForMagnetizedOrbs = false;
            }

            GrantPendingWaveUpgradesOrAdvance();
        }

        private void GrantPendingWaveUpgradesOrAdvance()
        {
            if (pendingWaveUpgradeNumber > 0)
            {
                int count = pendingWaveUpgradeCount;
                int waveNum = pendingWaveUpgradeNumber;
                pendingWaveUpgradeCount = 0;
                pendingWaveUpgradeNumber = 0;

                if (GameManager.Instance != null)
                {
                    string header = waveConfig.FormatWaveUpgradeHeader(waveNum, count);
                    if (GameManager.Instance.GrantWaveRewards(waveNum, count, header))
                    {
                        return;
                    }
                }
            }

            bool upgradesDone = GameManager.Instance == null || !GameManager.Instance.HasPendingUpgrades;
            if (upgradesDone)
            {
                StartWave(CurrentWave + 1);
            }
        }

        private void StartWave(int waveNumber)
        {
            if (waveConfig == null) return;

            CurrentWave = Mathf.Max(1, waveNumber);
            phase = WavePhase.ActiveWave;
            isCurrentWaveChallenge = waveConfig.IsChallengeWave(CurrentWave);
            currentDamageMultiplier = waveConfig.GetEnemyDamageMultiplier(CurrentWave);
            int totalBudget = waveConfig.GetWaveBudget(CurrentWave);

            RebuildEligibleEnemies();
            challengeSpawnQueue.Clear();
            CancelPendingSpawns();
            spawnCooldownTimer = waveConfig.initialSpawnDelay;

            if (isCurrentWaveChallenge) StartChallengeWave(totalBudget);
            else StartTimedWave(totalBudget);
        }

        private void StartChallengeWave(int totalBudget)
        {
            currentWaveDuration = 0f;
            waveTimeRemaining = 0f;
            BuildChallengeSpawnQueue(totalBudget);
            challengeTotalEnemies = challengeSpawnQueue.Count;
            challengeEnemiesRemaining = challengeTotalEnemies;

            GameEvents.RaiseWaveStarted(CurrentWave, isChallengeWave: true, duration: 0f);
            GameEvents.RaiseChallengeEnemiesUpdated(challengeEnemiesRemaining, challengeTotalEnemies);
        }

        private void StartTimedWave(int totalBudget)
        {
            currentWaveDuration = waveConfig.GetTimedWaveDuration(CurrentWave);
            waveTimeRemaining = currentWaveDuration;
            endRushReserveBudget = Mathf.RoundToInt(totalBudget * waveConfig.endRushBudgetReserveFraction);
            remainingTimedBudget = totalBudget;

            GameEvents.RaiseWaveStarted(CurrentWave, isChallengeWave: false, duration: currentWaveDuration);
            GameEvents.RaiseWaveTimerUpdated(waveTimeRemaining, currentWaveDuration, isEndRush: false);
        }

        private void TickTimedWave(float dt)
        {
            waveTimeRemaining = Mathf.Max(0f, waveTimeRemaining - dt);
            bool isEndRush = waveTimeRemaining <= waveConfig.endRushSeconds;
            GameEvents.RaiseWaveTimerUpdated(waveTimeRemaining, currentWaveDuration, isEndRush);

            if (waveTimeRemaining <= 0f)
            {
                CompleteCurrentWave(despawnRemainingEnemies: true);
                return;
            }

            if (waveTimeRemaining <= waveConfig.spawnWarningDuration + waveConfig.waveEndSpawnCutoffBuffer) return;

            spawnCooldownTimer -= dt;
            int activePlusPending = EnemyBase.ActiveEnemies.Count + pendingIndicators.Count;
            bool arenaEmpty = activePlusPending == 0;

            if (spawnCooldownTimer <= 0f || (arenaEmpty && spawnCooldownTimer > waveConfig.emptyArenaSpawnCap))
            {
                TrySpawnTimedBatch(isEndRush, activePlusPending, arenaEmpty);
                spawnCooldownTimer = waveConfig.GetSpawnInterval(CurrentWave, isChallenge: false, isEndRush: isEndRush);
            }
        }

        private void TrySpawnTimedBatch(bool isEndRush, int activePlusPending, bool arenaEmpty)
        {
            int spendableBudget = isEndRush
                ? remainingTimedBudget
                : Mathf.Max(0, remainingTimedBudget - endRushReserveBudget);

            if (spendableBudget < cheapestEligibleCost && isEndRush && activePlusPending < waveConfig.endRushMinActiveEnemies)
            {
                spendableBudget = cheapestEligibleCost * Mathf.Max(1, waveConfig.endRushRefillCostMultiplier);
                remainingTimedBudget = Mathf.Max(remainingTimedBudget, spendableBudget);
            }
            else if (spendableBudget < cheapestEligibleCost && arenaEmpty && remainingTimedBudget >= cheapestEligibleCost)
            {
                spendableBudget = cheapestEligibleCost;
            }

            if (spendableBudget < cheapestEligibleCost || activePlusPending >= waveConfig.maxSimultaneousEnemies) return;

            int batchCount = Random.Range(waveConfig.minBatchSize, waveConfig.maxBatchSize + 1);
            if (isEndRush) batchCount += waveConfig.endRushBatchBonus;

            int spawned = 0;
            while (spawned < batchCount &&
                   spendableBudget >= cheapestEligibleCost &&
                   EnemyBase.ActiveEnemies.Count + pendingIndicators.Count < waveConfig.maxSimultaneousEnemies)
            {
                EnemyData chosen = PickWeightedAffordableEnemy(spendableBudget);
                if (chosen == null) break;

                int cost = Mathf.Max(1, chosen.spawnCost);
                spendableBudget -= cost;
                remainingTimedBudget = Mathf.Max(0, remainingTimedBudget - cost);
                QueueEnemySpawnWithTelegraph(chosen);
                spawned++;
            }
        }

        private void TickChallengeWave(float dt)
        {
            spawnCooldownTimer -= dt;
            int activePlusPending = EnemyBase.ActiveEnemies.Count + pendingIndicators.Count;

            if (challengeSpawnQueue.Count > 0 &&
                activePlusPending < waveConfig.maxSimultaneousEnemies &&
                (spawnCooldownTimer <= 0f || activePlusPending == 0))
            {
                int bonus = Mathf.Max(0, waveConfig.challengeBatchBonus);
                int batchSize = Random.Range(waveConfig.minBatchSize + bonus, waveConfig.maxBatchSize + bonus + 1);
                int spawned = 0;

                while (spawned < batchSize &&
                       challengeSpawnQueue.Count > 0 &&
                       EnemyBase.ActiveEnemies.Count + pendingIndicators.Count < waveConfig.maxSimultaneousEnemies)
                {
                    EnemyData next = challengeSpawnQueue.Dequeue();
                    if (next != null)
                    {
                        QueueEnemySpawnWithTelegraph(next);
                        spawned++;
                    }
                }

                spawnCooldownTimer = waveConfig.GetSpawnInterval(CurrentWave, isChallenge: true, isEndRush: false);
            }

            if (IsChallengeWaveCleared())
            {
                CompleteCurrentWave(despawnRemainingEnemies: false);
            }
        }

        private bool IsChallengeWaveCleared()
        {
            return challengeSpawnQueue.Count == 0 &&
                   challengeEnemiesRemaining <= 0 &&
                   EnemyBase.ActiveEnemies.Count == 0 &&
                   pendingIndicators.Count == 0;
        }

        private void CompleteCurrentWave(bool despawnRemainingEnemies)
        {
            phase = WavePhase.InterWaveTransition;
            waitingForMagnetizedOrbs = false;
            CancelPendingSpawns();

            if (despawnRemainingEnemies) EnemyBase.DespawnAllEnemies();
            Projectile.ClearEnemyProjectiles();
            ExplodingEgg.ClearAllEggs();
            Pickup.ClearPickups(PickupType.Health);

            bool magnetizeOrbs = balanceConfig != null && balanceConfig.magnetizeOrbsOnWaveEnd;
            bool clearOrbs = balanceConfig == null || balanceConfig.clearOrbsOnWaveEnd;
            if (magnetizeOrbs && Pickup.ActiveXPCount > 0)
            {
                Pickup.MagnetizeAllXPToPlayer();
                waitingForMagnetizedOrbs = true;
            }
            else if (clearOrbs)
            {
                Pickup.ClearPickups(PickupType.XP);
            }

            GameEvents.RaiseWaveEnded(CurrentWave);

            if (waveConfig != null && waveConfig.wavesToWin > 0 && CurrentWave >= waveConfig.wavesToWin)
            {
                phase = WavePhase.Idle;
                waitingForMagnetizedOrbs = false;
                pendingWaveUpgradeCount = 0;
                if (GameManager.Instance != null) GameManager.Instance.TriggerVictory();
                return;
            }

            int waveUpgradeCount = waveConfig != null ? waveConfig.GetWaveCompletionUpgradeCount(CurrentWave) : 0;
            pendingWaveUpgradeCount = waveUpgradeCount;
            pendingWaveUpgradeNumber = CurrentWave;

            if (!waitingForMagnetizedOrbs)
            {
                GrantPendingWaveUpgradesOrAdvance();
            }
        }

        private void RebuildEligibleEnemies()
        {
            eligibleEnemies.Clear();
            cheapestEligibleCost = int.MaxValue;
            if (waveConfig == null || waveConfig.enemyTypes == null) return;

            for (int i = 0; i < waveConfig.enemyTypes.Count; i++)
            {
                EnemyData data = waveConfig.enemyTypes[i];
                if (data == null || data.minWaveToAppear > CurrentWave) continue;

                eligibleEnemies.Add(data);
                cheapestEligibleCost = Mathf.Min(cheapestEligibleCost, Mathf.Max(1, data.spawnCost));
            }

            if (eligibleEnemies.Count == 0 && waveConfig.enemyTypes.Count > 0)
            {
                for (int i = 0; i < waveConfig.enemyTypes.Count; i++)
                {
                    if (waveConfig.enemyTypes[i] == null) continue;
                    eligibleEnemies.Add(waveConfig.enemyTypes[i]);
                    cheapestEligibleCost = Mathf.Max(1, waveConfig.enemyTypes[i].spawnCost);
                    break;
                }
            }

            if (cheapestEligibleCost == int.MaxValue) cheapestEligibleCost = 1;
        }

        private void BuildChallengeSpawnQueue(int budget)
        {
            challengeSpawnQueue.Clear();
            int remaining = budget;
            int maxEnemies = Mathf.Max(1, waveConfig.maxChallengeWaveEnemies);
            int guard = 0;

            while (remaining >= cheapestEligibleCost && guard < maxEnemies)
            {
                guard++;
                EnemyData chosen = PickWeightedAffordableEnemy(remaining);
                if (chosen == null) break;

                challengeSpawnQueue.Enqueue(chosen);
                remaining -= Mathf.Max(1, chosen.spawnCost);
            }

            if (challengeSpawnQueue.Count == 0 && eligibleEnemies.Count > 0)
            {
                challengeSpawnQueue.Enqueue(eligibleEnemies[0]);
            }
        }

        private EnemyData PickWeightedAffordableEnemy(int maxBudget)
        {
            float totalWeight = 0f;
            for (int i = 0; i < eligibleEnemies.Count; i++)
            {
                EnemyData data = eligibleEnemies[i];
                if (data != null && Mathf.Max(1, data.spawnCost) <= maxBudget)
                {
                    totalWeight += Mathf.Max(0.01f, data.spawnWeight);
                }
            }

            if (totalWeight <= 0f) return null;

            float roll = Random.Range(0f, totalWeight);
            float cumulative = 0f;
            for (int i = 0; i < eligibleEnemies.Count; i++)
            {
                EnemyData data = eligibleEnemies[i];
                if (data != null && Mathf.Max(1, data.spawnCost) <= maxBudget)
                {
                    cumulative += Mathf.Max(0.01f, data.spawnWeight);
                    if (roll <= cumulative) return data;
                }
            }

            return eligibleEnemies[0];
        }

        private void QueueEnemySpawnWithTelegraph(EnemyData data)
        {
            Vector2 spawnPos = PickSafeSpawnPosition(data);

            if (waveConfig.spawnIndicatorPrefab == null)
            {
                SpawnEnemyImmediate(data, spawnPos);
                return;
            }

            SpawnIndicator indicator = Instantiate(waveConfig.spawnIndicatorPrefab, spawnPos, Quaternion.identity);
            pendingIndicators.Add(indicator);
            indicator.Initialize(waveConfig.spawnWarningDuration, () =>
            {
                pendingIndicators.Remove(indicator);
                if (phase == WavePhase.ActiveWave) SpawnEnemyImmediate(data, spawnPos);
            });
        }

        private Vector2 PickSafeSpawnPosition(EnemyData data)
        {
            if (arenaBounds == null) return Random.insideUnitCircle * waveConfig.defaultMinSpawnDistanceFromPlayer;

            Vector2 avoid = playerTransform != null ? (Vector2)playerTransform.position : arenaBounds.Center;
            float minDist = data != null && data.minSpawnDistanceFromPlayer > 0f
                ? data.minSpawnDistanceFromPlayer
                : waveConfig.defaultMinSpawnDistanceFromPlayer;
            float maxDist = waveConfig.maxSpawnDistanceFromPlayer;

            return maxDist > minDist
                ? arenaBounds.GetRandomPointInRing(avoid, minDist, maxDist, waveConfig.spawnWallMargin)
                : arenaBounds.GetRandomPointAwayFrom(avoid, minDist, waveConfig.spawnWallMargin);
        }

        private void SpawnEnemyImmediate(EnemyData data, Vector2 spawnPos)
        {
            if (data == null || data.enemyPrefab == null)
            {
                if (isCurrentWaveChallenge) DecrementChallengeCounter();
                return;
            }

            EnemyBase enemy = Instantiate(data.enemyPrefab, spawnPos, Quaternion.identity);
            EnemyVariantModifiers variant = waveConfig != null
                ? waveConfig.RollVariantForWave(CurrentWave)
                : EnemyVariantModifiers.Normal;
            enemy.Initialize(
                data,
                playerTransform,
                arenaBounds,
                currentDamageMultiplier,
                waveConfig.pickupPrefab,
                waveConfig.xpPickupData,
                HandleSpawnedEnemyDied,
                variant
            );
        }

        private void HandleSpawnedEnemyDied(EnemyBase enemy)
        {
            if (phase != WavePhase.ActiveWave || !isCurrentWaveChallenge) return;

            DecrementChallengeCounter();
            if (IsChallengeWaveCleared())
            {
                CompleteCurrentWave(despawnRemainingEnemies: false);
            }
        }

        private void DecrementChallengeCounter()
        {
            challengeEnemiesRemaining = Mathf.Max(0, challengeEnemiesRemaining - 1);
            GameEvents.RaiseChallengeEnemiesUpdated(challengeEnemiesRemaining, challengeTotalEnemies);
        }
    }
}
