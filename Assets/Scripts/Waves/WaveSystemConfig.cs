using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Enemies;
using ArenaSurvivor.Pickups;

namespace ArenaSurvivor.Waves
{
    [CreateAssetMenu(fileName = "WaveSystemConfig", menuName = "Arena Survivor/Wave System Config", order = 4)]
    public class WaveSystemConfig : ScriptableObject
    {
        [Header("Enemy Roster")]
        public List<EnemyData> enemyTypes = new List<EnemyData>();

        [Header("Spawn Telegraphing & Placement")]
        [Range(0.25f, 3f)] public float spawnWarningDuration = 1f;
        [Range(0f, 2f)] public float initialSpawnDelay = 0.25f;
        [Range(0f, 1f)] public float waveEndSpawnCutoffBuffer = 0.15f;
        [Tooltip("When the arena has zero active or pending enemies, trigger the next spawn early if cooldown exceeds this value.")]
        [Range(0.05f, 2f)] public float emptyArenaSpawnCap = 0.35f;
        public SpawnIndicator spawnIndicatorPrefab;
        [Range(0.5f, 4f)] public float spawnWallMargin = 1.4f;
        [Range(1.5f, 10f)] public float defaultMinSpawnDistanceFromPlayer = 4f;
        [Tooltip("Maximum spawn radius around the player on larger arenas (clamped inside playable deck).")]
        [Range(6f, 40f)] public float maxSpawnDistanceFromPlayer = 15f;
        [Range(5, 80)] public int maxSimultaneousEnemies = 28;

        [Header("Wave Budget Scaling")]
        [Tooltip("X = wave number, Y = total spawn budget points.")]
        public AnimationCurve waveBudgetCurve = new AnimationCurve(
            new Keyframe(1f, 34f),
            new Keyframe(2f, 50f),
            new Keyframe(3f, 68f),
            new Keyframe(5f, 102f),
            new Keyframe(10f, 195f),
            new Keyframe(20f, 400f)
        );
        [Range(2f, 80f)] public float extraBudgetPerWaveAfterCurve = 26f;

        [Header("Enemy Damage Scaling")]
        [Tooltip("X = wave number, Y = damage multiplier.")]
        public AnimationCurve enemyDamageMultiplierCurve = new AnimationCurve(
            new Keyframe(1f, 1.0f),
            new Keyframe(5f, 1.45f),
            new Keyframe(10f, 2.1f),
            new Keyframe(20f, 3.6f)
        );
        [Range(0.02f, 0.5f)] public float extraDamageMultiplierPerWaveAfterCurve = 0.16f;

        [Header("Timed Waves")]
        [Range(10f, 90f)] public float baseWaveDuration = 35f;
        [Range(0f, 15f)] public float durationIncrementPerWave = 5f;
        [Range(20f, 150f)] public float maxWaveDuration = 75f;
        [Range(0.5f, 6f)] public float baseSpawnInterval = 2f;
        [Range(0f, 0.3f)] public float spawnIntervalReductionPerWave = 0.08f;
        [Range(0.3f, 2f)] public float minSpawnInterval = 0.85f;
        [Range(1, 6)] public int minBatchSize = 1;
        [Range(1, 10)] public int maxBatchSize = 4;
        [Range(3f, 30f)] public float endRushSeconds = 15f;
        [Range(0.1f, 0.7f)] public float endRushBudgetReserveFraction = 0.42f;
        [Range(1f, 4f)] public float endRushSpawnRateMultiplier = 1.85f;
        [Range(0, 5)] public int endRushBatchBonus = 1;
        [Tooltip("During End Rush, guarantee at least this many active/pending enemies even if wave budget ran out.")]
        [Range(0, 20)] public int endRushMinActiveEnemies = 5;
        [Tooltip("Budget multiplier of the cheapest enemy granted when End Rush refills an empty budget.")]
        [Range(1, 6)] public int endRushRefillCostMultiplier = 2;

        [Header("Challenge Waves (Clear All)")]
        [Range(2, 10)] public int challengeWaveInterval = 5;
        [Range(0.8f, 2.5f)] public float challengeWaveBudgetMultiplier = 1.2f;
        [Range(0.4f, 4f)] public float challengeWaveSpawnInterval = 1.45f;
        [Range(0f, 0.2f)] public float challengeSpawnIntervalReductionPerWave = 0.03f;
        [Range(0.2f, 2f)] public float minChallengeSpawnInterval = 0.4f;
        [Range(0, 5)] public int challengeBatchBonus = 1;
        [Range(10, 500)] public int maxChallengeWaveEnemies = 200;
        public string standardBannerFormat = "WAVE {0}";
        public string challengeBannerFormat = "WAVE {0} - CLEAR ALL ENEMIES!";

        [Header("Victory Condition")]
        [Tooltip("Total number of waves to clear for Victory (0 = Endless mode).")]
        [Range(0, 50)] public int wavesToWin = 10;

        [Header("Wave Upgrade Rewards")]
        [Tooltip("Upgrades granted upon clearing any regular wave (Wave 1, 2, 3, 4, 6...).")]
        [Range(0, 5)] public int upgradesPerWave = 1;
        [Tooltip("Every Nth wave is a milestone wave granting upgradesOnMilestoneWave total upgrades.")]
        [Range(1, 20)] public int milestoneWaveInterval = 5;
        [Tooltip("Total upgrades granted on a milestone wave (replaces upgradesPerWave, not added on top).")]
        [Range(0, 5)] public int upgradesOnMilestoneWave = 2;
        [Tooltip("Delay after wave clear before opening wave reward upgrades when wave-end magnet is off.")]
        [Range(0f, 2f)] public float waveUpgradePromptDelay = 0.45f;
        [Tooltip("Minimum transition time floor before opening wave reward upgrades.")]
        [Range(0.05f, 1f)] public float minTransitionTimerForUpgrade = 0.15f;
        public string waveClearUpgradeHeaderFormat = "WAVE {0} CLEARED! (+{1} UPGRADE)";
        public string milestoneUpgradeHeaderFormat = "WAVE {0} BONUS! ({1} UPGRADES)";

        [Header("Enemy Hue Variants")]
        [Tooltip("Base chance (0 to 1) for a spawned enemy to become a Red, Blue, or Green variant.")]
        [Range(0f, 1f)] public float baseVariantChance = 0.05f;
        [Tooltip("Variant chance added every 5 waves (Wave 5, 10, 15...).")]
        [Range(0f, 0.5f)] public float variantBonusEvery5Waves = 0.12f;
        [Tooltip("Extra variant chance added every 10 waves (Wave 10, 20, 30...).")]
        [Range(0f, 0.5f)] public float variantExtraBonusEvery10Waves = 0.08f;
        [Tooltip("Maximum cap on variant spawn chance.")]
        [Range(0f, 1f)] public float maxVariantChance = 0.75f;

        [Header("Variant Stat Multipliers")]
        [Tooltip("Red variant multiplier applied to all damage dealt by the enemy.")]
        [Range(1f, 3f)] public float redDamageMultiplier = 1.5f;
        [Tooltip("Blue variant multiplier applied to movement and dash speed.")]
        [Range(1f, 3f)] public float blueSpeedMultiplier = 1.4f;
        [Tooltip("Green variant multiplier applied to max health.")]
        [Range(1f, 4f)] public float greenHealthMultiplier = 1.8f;
        [Tooltip("Subtle visual size boost for tanky Green variants.")]
        [Range(1f, 1.5f)] public float greenScaleMultiplier = 1.1f;

        [Header("Variant Visual Tints & Aura")]
        public Color redSpriteTint = new Color(1f, 0.52f, 0.52f, 1f);
        public Color blueSpriteTint = new Color(0.55f, 0.78f, 1f, 1f);
        public Color greenSpriteTint = new Color(0.55f, 1f, 0.58f, 1f);
        public Color redAuraColor = new Color(1f, 0.2f, 0.2f, 0.42f);
        public Color blueAuraColor = new Color(0.25f, 0.65f, 1f, 0.42f);
        public Color greenAuraColor = new Color(0.25f, 1f, 0.35f, 0.42f);

        [Header("Pickups")]
        public Pickup pickupPrefab;
        public PickupData xpPickupData;

        private const int VariantBonusWaveStep = 5;
        private const int VariantExtraBonusWaveStep = 10;
        private const int VariantChoiceCount = 3;

        private void OnValidate()
        {
            maxWaveDuration = Mathf.Max(baseWaveDuration, maxWaveDuration);
            maxBatchSize = Mathf.Max(minBatchSize, maxBatchSize);
            maxSpawnDistanceFromPlayer = Mathf.Max(defaultMinSpawnDistanceFromPlayer + 1f, maxSpawnDistanceFromPlayer);
            minSpawnInterval = Mathf.Min(minSpawnInterval, baseSpawnInterval);
            minChallengeSpawnInterval = Mathf.Min(minChallengeSpawnInterval, challengeWaveSpawnInterval);
            maxChallengeWaveEnemies = Mathf.Max(10, maxChallengeWaveEnemies);
        }

        public bool IsChallengeWave(int waveNumber)
        {
            int interval = Mathf.Max(2, challengeWaveInterval);
            return waveNumber > 0 && waveNumber % interval == 0;
        }

        public bool IsMilestoneUpgradeWave(int completedWave)
        {
            return completedWave > 0 && completedWave % Mathf.Max(1, milestoneWaveInterval) == 0;
        }

        public int GetWaveCompletionUpgradeCount(int completedWave)
        {
            if (completedWave <= 0) return 0;
            return IsMilestoneUpgradeWave(completedWave)
                ? Mathf.Max(0, upgradesOnMilestoneWave)
                : Mathf.Max(0, upgradesPerWave);
        }

        public string FormatWaveUpgradeHeader(int completedWave, int upgradeCount)
        {
            bool isMilestone = IsMilestoneUpgradeWave(completedWave);
            string format = isMilestone ? milestoneUpgradeHeaderFormat : waveClearUpgradeHeaderFormat;
            string fallback = isMilestone
                ? $"WAVE {completedWave} BONUS! ({upgradeCount} UPGRADES)"
                : $"WAVE {completedWave} CLEARED! (+{upgradeCount} UPGRADE)";

            if (string.IsNullOrEmpty(format)) return fallback;
            try { return string.Format(format, completedWave, upgradeCount); }
            catch { return fallback; }
        }

        public float GetTimedWaveDuration(int waveNumber)
        {
            int w = Mathf.Max(1, waveNumber);
            return Mathf.Min(maxWaveDuration, baseWaveDuration + (w - 1) * durationIncrementPerWave);
        }

        public int GetWaveBudget(int waveNumber)
        {
            int w = Mathf.Max(1, waveNumber);
            float raw;
            if (waveBudgetCurve == null || waveBudgetCurve.length == 0)
            {
                raw = 18f + (w - 1) * 12f;
            }
            else
            {
                Keyframe last = waveBudgetCurve.keys[waveBudgetCurve.length - 1];
                raw = w <= last.time
                    ? waveBudgetCurve.Evaluate(w)
                    : last.value + (w - last.time) * extraBudgetPerWaveAfterCurve;
            }

            if (IsChallengeWave(w)) raw *= challengeWaveBudgetMultiplier;
            return Mathf.Max(6, Mathf.RoundToInt(raw));
        }

        public float GetEnemyDamageMultiplier(int waveNumber)
        {
            int w = Mathf.Max(1, waveNumber);
            if (enemyDamageMultiplierCurve == null || enemyDamageMultiplierCurve.length == 0)
            {
                return 1f + (w - 1) * 0.12f;
            }

            Keyframe last = enemyDamageMultiplierCurve.keys[enemyDamageMultiplierCurve.length - 1];
            float mult = w <= last.time
                ? enemyDamageMultiplierCurve.Evaluate(w)
                : last.value + (w - last.time) * extraDamageMultiplierPerWaveAfterCurve;
            return Mathf.Max(0.5f, mult);
        }

        public float GetSpawnInterval(int waveNumber, bool isChallenge, bool isEndRush)
        {
            if (isChallenge)
            {
                return Mathf.Max(
                    minChallengeSpawnInterval,
                    challengeWaveSpawnInterval - (waveNumber - 1) * challengeSpawnIntervalReductionPerWave
                );
            }

            float interval = Mathf.Max(minSpawnInterval, baseSpawnInterval - (waveNumber - 1) * spawnIntervalReductionPerWave);
            if (isEndRush) interval /= Mathf.Max(1f, endRushSpawnRateMultiplier);
            return Mathf.Max(0.25f, interval);
        }

        public float GetVariantSpawnChance(int waveNumber)
        {
            int wave = Mathf.Max(1, waveNumber);
            float raw = baseVariantChance
                + (wave / VariantBonusWaveStep) * variantBonusEvery5Waves
                + (wave / VariantExtraBonusWaveStep) * variantExtraBonusEvery10Waves;
            return Mathf.Clamp01(Mathf.Min(maxVariantChance, raw));
        }

        public EnemyVariantModifiers RollVariantForWave(int waveNumber)
        {
            if (Random.value > GetVariantSpawnChance(waveNumber))
            {
                return EnemyVariantModifiers.Normal;
            }

            int pick = Random.Range(0, VariantChoiceCount);
            if (pick == 0) return CreateVariant(EnemyVariantType.Red, redDamageMultiplier, 1f, 1f, 1f, redSpriteTint, redAuraColor);
            if (pick == 1) return CreateVariant(EnemyVariantType.Blue, 1f, blueSpeedMultiplier, 1f, 1f, blueSpriteTint, blueAuraColor);
            return CreateVariant(EnemyVariantType.Green, 1f, 1f, greenHealthMultiplier, greenScaleMultiplier, greenSpriteTint, greenAuraColor);
        }

        private static EnemyVariantModifiers CreateVariant(
            EnemyVariantType type,
            float dmgMult,
            float spdMult,
            float hpMult,
            float scaleMult,
            Color spriteTint,
            Color auraColor)
        {
            return new EnemyVariantModifiers
            {
                Type = type,
                DamageMultiplier = dmgMult,
                SpeedMultiplier = spdMult,
                HealthMultiplier = hpMult,
                ScaleMultiplier = scaleMult,
                SpriteTint = spriteTint,
                AuraColor = auraColor
            };
        }
    }
}
