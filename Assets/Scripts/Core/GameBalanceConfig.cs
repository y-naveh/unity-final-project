using UnityEngine;
using ArenaSurvivor.Pickups;

namespace ArenaSurvivor.Core
{
    [CreateAssetMenu(fileName = "GameBalanceConfig", menuName = "Arena Survivor/Game Balance Config", order = 0)]
    public class GameBalanceConfig : ScriptableObject
    {
        [Header("Arena Dimensions")]
        [Range(12f, 60f)] public float arenaWidth = 41.91f;
        [Range(10f, 45f)] public float arenaHeight = 24.09f;
        [Range(0.4f, 3f)] public float wallThickness = 1.2f;

        [Header("Arena Visuals & Calibration")]
        public bool useFullArtBackground = true;
        public Vector2 arenaBackgroundOffset = new Vector2(0f, 2.178f);
        public Vector2 arenaBackgroundSize = new Vector2(59.4f, 44.55f);
        public Color arenaFloorColor = Color.white;
        public Color arenaWallColor = new Color(0.28f, 0.34f, 0.44f, 1f);
        public Sprite arenaFloorSprite;
        public Sprite arenaWallSprite;
        public Material arenaSpriteMaterial;

        [Header("XP Progression")]
        [Tooltip("X = current level, Y = XP needed for the next level.")]
        public AnimationCurve xpRequiredCurve = new AnimationCurve(
            new Keyframe(1f, 52f),
            new Keyframe(3f, 115f),
            new Keyframe(6f, 240f),
            new Keyframe(10f, 450f),
            new Keyframe(20f, 1050f)
        );
        [Tooltip("Global multiplier applied to XP required per level (higher = rarer upgrades).")]
        [Range(0.25f, 3f)] public float xpCurveMultiplier = 1f;
        [Tooltip("Extra XP required per level beyond the final keyframe of xpRequiredCurve.")]
        [Range(5f, 300f)] public float extraXpPerLevelAfterCurve = 90f;
        [Tooltip("Global multiplier applied to XP gained from collected green crystals (lower = slower leveling).")]
        [Range(0.2f, 3f)] public float xpGainMultiplier = 1f;

        [Header("Pickup Despawn")]
        [Tooltip("Seconds before dropped XP crystals and Red repair orbs automatically despawn (0 = never despawn).")]
        [Range(0f, 60f)] public float pickupLifetime = 12f;
        [Tooltip("Final warning window in seconds during which pickups blink before despawning.")]
        [Range(0.5f, 10f)] public float pickupBlinkDuration = 3f;
        [Tooltip("Seconds per visibility toggle during the pickup despawn warning blink.")]
        [Range(0.04f, 0.5f)] public float pickupBlinkInterval = 0.14f;

        [Header("XP Crystal Risk-Reward")]
        [Tooltip("Distance at which crystals pull toward the player. Tighter values require closer movement.")]
        [Range(0.5f, 8f)] public float xpPickupMagnetRadius = 1.6f;
        [Tooltip("If enabled, uncollected XP crystals automatically magnetize to the player when a wave ends.")]
        public bool magnetizeOrbsOnWaveEnd = false;
        [Tooltip("If enabled (and wave-end magnet is off), uncollected XP crystals are cleared when a wave ends.")]
        public bool clearOrbsOnWaveEnd = true;

        [Header("Health Crystal Drops")]
        public Pickup pickupPrefab;
        public PickupData healthPickupData;
        [Tooltip("Chance (0 to 1) for a defeated enemy to drop a red healing crystal instead of blue XP crystal(s).")]
        [Range(0f, 1f)] public float healthCrystalDropChance = 0.06f;
        [Tooltip("Amount of HP restored when collecting a red healing crystal.")]
        [Range(1f, 100f)] public float healthCrystalHealAmount = 15f;
        [Tooltip("If false, red healing crystals stay on the ground while the player is at full HP.")]
        public bool collectHealthCrystalAtFullHP = false;
        [Tooltip("Random scatter radius when an enemy drops multiple XP crystals.")]
        [Range(0f, 2f)] public float xpDropScatterRadius = 0.45f;
        [Tooltip("Random scatter radius when an enemy drops a red healing crystal.")]
        [Range(0f, 2f)] public float healthCrystalScatterRadius = 0.35f;
        [Tooltip("Wall margin used to clamp dropped pickups cleanly inside the playable deck.")]
        [Range(0.1f, 2f)] public float pickupDropWallPadding = 0.4f;

        [Header("End-of-Wave Flow & Magnet")]
        [Range(0.5f, 5f)] public float waveClearTransitionDelay = 1.75f;
        [Range(8f, 45f)] public float waveEndMagnetSpeed = 24f;
        [Range(4f, 30f)] public float normalOrbPullSpeed = 12f;

        [Header("Camera & Screen Shake")]
        [Range(5f, 16f)] public float cameraOrthographicSize = 8.2f;
        [Range(1f, 25f)] public float cameraFollowSmoothness = 8f;
        [Range(0f, 6f)] public float cameraMarginBeyondWalls = 1.5f;
        public bool enableCameraShake = true;
        [Range(0f, 1f)] public float playerHurtShakeIntensity = 0.22f;
        [Range(0.02f, 0.5f)] public float playerHurtShakeDuration = 0.16f;
        [Range(0f, 1f)] public float eggExplosionShakeIntensity = 0.28f;
        [Range(0.02f, 0.5f)] public float eggExplosionShakeDuration = 0.2f;

        private void OnValidate()
        {
            arenaWidth = Mathf.Clamp(arenaWidth, 12f, 60f);
            arenaHeight = Mathf.Clamp(arenaHeight, 10f, 45f);
            wallThickness = Mathf.Clamp(wallThickness, 0.4f, 3f);
            xpPickupMagnetRadius = Mathf.Clamp(xpPickupMagnetRadius, 0.5f, 8f);
            xpCurveMultiplier = Mathf.Clamp(xpCurveMultiplier, 0.25f, 3f);
            xpGainMultiplier = Mathf.Clamp(xpGainMultiplier, 0.2f, 3f);
            pickupLifetime = Mathf.Clamp(pickupLifetime, 0f, 60f);
            pickupBlinkDuration = pickupLifetime > 0f ? Mathf.Clamp(pickupBlinkDuration, 0.25f, pickupLifetime) : Mathf.Clamp(pickupBlinkDuration, 0.5f, 10f);
            pickupBlinkInterval = Mathf.Clamp(pickupBlinkInterval, 0.04f, 0.5f);
            healthCrystalDropChance = Mathf.Clamp01(healthCrystalDropChance);
            xpDropScatterRadius = Mathf.Clamp(xpDropScatterRadius, 0f, 2f);
            healthCrystalScatterRadius = Mathf.Clamp(healthCrystalScatterRadius, 0f, 2f);
            pickupDropWallPadding = Mathf.Clamp(pickupDropWallPadding, 0.1f, 2f);
        }

        public float GetXPRequiredForLevel(int currentLevel)
        {
            int level = Mathf.Max(1, currentLevel);
            float baseXp;

            if (xpRequiredCurve == null || xpRequiredCurve.length == 0)
            {
                baseXp = 20f + (level - 1) * 15f;
            }
            else
            {
                // Linearly extrapolate past the final keyframe so endless runs keep scaling
                Keyframe lastKey = xpRequiredCurve.keys[xpRequiredCurve.length - 1];
                baseXp = level <= lastKey.time
                    ? xpRequiredCurve.Evaluate(level)
                    : lastKey.value + (level - lastKey.time) * extraXpPerLevelAfterCurve;
            }

            return Mathf.Max(5f, Mathf.Round(baseXp * xpCurveMultiplier));
        }
    }
}
