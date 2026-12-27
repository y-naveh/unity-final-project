using UnityEngine;
using UnityEngine.Serialization;
using ArenaSurvivor.Weapons;

namespace ArenaSurvivor.Enemies
{
    [CreateAssetMenu(fileName = "EnemyData", menuName = "Arena Survivor/Enemy Data", order = 3)]
    public class EnemyData : ScriptableObject
    {
        [Header("Identity & Prefab")]
        public string enemyName = "Enemy";
        public EnemyBase enemyPrefab;
        public Sprite enemySprite;
        public Color primaryColor = Color.white;
        public Color secondaryColor = new Color(1f, 0.7f, 0.3f, 1f);
        [Range(0.3f, 2.5f)] public float visualScale = 1f;
        [Range(0.2f, 1.5f)] public float colliderRadius = 0.45f;

        [Header("Core Combat Stats")]
        [Range(5f, 500f)] public float maxHealth = 55f;
        [FormerlySerializedAs("baseContactDamage")]
        [Tooltip("Base damage dealt when this enemy touches the player (scaled by wave).")]
        [Range(1f, 100f)] public float contactDamage = 12f;
        [Range(0.5f, 12f)] public float moveSpeed = 3.2f;
        [Range(1f, 200f)] public float xpValue = 8f;
        [Range(1, 6)] public int xpOrbCount = 1;

        [Header("Hit-Slow")]
        [Tooltip("When enabled, weapon hits never slow or pause this enemy.")]
        public bool immuneToHitSlow = false;
        [Range(0f, 1f)] public float hitSlowMultiplier = 0.15f;
        [Range(0.02f, 0.5f)] public float hitSlowDuration = 0.1f;

        [Header("Hit Feedback")]
        [Tooltip("Flash tint applied briefly to normal enemies when damaged.")]
        public Color hitFlashColor = new Color(1f, 0.55f, 0.55f, 0.52f);
        [Tooltip("Flash tint applied briefly to colored hue-variant enemies when damaged.")]
        public Color variantHitFlashColor = new Color(1f, 1f, 1f, 0.55f);
        [Range(0.02f, 0.25f)] public float hitFlashDuration = 0.08f;
        [Range(1f, 1.5f)] public float hitPunchScale = 1.22f;
        [Range(0.02f, 0.25f)] public float hitPunchDuration = 0.09f;
        [Range(0f, 0.25f)] public float hitShakeOffset = 0.07f;

        [Header("Soft Separation")]
        [Range(0.2f, 2.5f)] public float separationRadius = 0.95f;
        [Range(0f, 8f)] public float separationForce = 3.2f;

        [Header("Wave Spawning")]
        [Range(1, 20)] public int minWaveToAppear = 1;
        [Range(1, 50)] public int spawnCost = 3;
        [Range(0.1f, 10f)] public float spawnWeight = 1f;
        [Range(1.5f, 12f)] public float minSpawnDistanceFromPlayer = 4f;

        [Header("Dasher Settings")]
        [Range(1.5f, 12f)] public float dashTriggerRange = 5.5f;
        [Range(0.15f, 2f)] public float dashTelegraphDuration = 0.65f;
        [Range(4f, 25f)] public float dashSpeed = 13.5f;
        [Range(0.1f, 1.5f)] public float dashDuration = 0.42f;
        [Range(0.2f, 4f)] public float dashCooldown = 1.35f;
        public Color dashTelegraphColor = new Color(1f, 0.92f, 0.35f, 1f);
        public bool immuneToHitSlowWhileDashing = true;

        [Header("Shooter Settings")]
        [Range(2f, 14f)] public float shooterPreferredDistance = 6.5f;
        [Range(0.5f, 4f)] public float shooterDistanceTolerance = 1.4f;
        [Range(0.1f, 1.5f)] public float shooterStrafeSpeedMultiplier = 0.7f;
        [Range(0.4f, 5f)] public float shooterFireInterval = 1.9f;
        [Range(0.2f, 3f)] public float shooterProjectileDamageMultiplier = 1f;
        [Range(3f, 20f)] public float shooterProjectileSpeed = 7.5f;
        [Range(0.5f, 8f)] public float shooterProjectileLifetime = 3.6f;
        [Range(0.15f, 1f)] public float shooterProjectileScale = 0.58f;
        public Color shooterProjectileColor = Color.white;
        public Projectile shooterProjectilePrefab;
        [Tooltip("Enable firing SFX when this Shooter fires a projectile (disabled by default so enemy shots stay quiet).")]
        public bool playEnemyShootSfx = false;

        [Header("Laser Sniper Settings")]
        [Range(4f, 16f)] public float laserPreferredRange = 9.2f;
        [Range(2f, 12f)] public float laserMinRange = 5.5f;
        [Tooltip("Total warning telegraph duration (X seconds) before the laser fires.")]
        [Range(0.25f, 4f)] public float laserWarningDuration = 1.2f;
        [Tooltip("Final fraction of laserWarningDuration where aim locks so the player can dodge.")]
        [Range(0f, 0.8f)] public float laserAimLockFraction = 0.28f;
        [Tooltip("Duration (Y seconds) the instant full-length beam stays active.")]
        [Range(0.05f, 2f)] public float laserActiveDuration = 0.35f;
        [Range(0.5f, 5f)] public float laserCooldown = 2.1f;
        [Range(6f, 80f)] public float laserMaxLength = 55f;
        [Range(0.02f, 0.25f)] public float laserWarningWidth = 0.09f;
        [Range(0.15f, 1.2f)] public float laserBeamWidth = 0.5f;
        [Range(0.5f, 4f)] public float laserDamageMultiplier = 1.45f;
        public Color laserWarningColor = new Color(1f, 0.28f, 0.24f, 0.78f);
        public Color laserWarningLockColor = new Color(1f, 0.94f, 0.36f, 0.98f);
        [Range(2f, 40f)] public float laserWarningBlinkSpeed = 16f;
        [Range(0.15f, 1.5f)] public float laserChargeGlowScale = 0.68f;
        public Color laserBeamColor = new Color(1f, 0.16f, 0.32f, 1f);

        [Header("Egg Bomber Settings")]
        [Range(0.5f, 5f)] public float bomberWanderInterval = 1.8f;
        [Range(2f, 10f)] public float bomberPreferredDistanceFromPlayer = 5.5f;
        [Range(0.8f, 6f)] public float eggLayInterval = 2.6f;
        [Range(1, 8)] public int maxActiveEggsPerBomber = 3;
        [Range(0.4f, 5f)] public float eggFuseDuration = 1.85f;
        [Range(1f, 6f)] public float eggExplosionRadius = 2.4f;
        [Range(0.5f, 4f)] public float eggDamageMultiplier = 1.35f;
        public Color eggWarningColor = new Color(1f, 0.45f, 0.12f, 0.38f);
        public Color eggNormalColor = Color.white;
        public Color eggBlinkColor = Color.white;
        [Range(0.5f, 10f)] public float eggBlinkStartFrequency = 2.5f;
        [Range(2f, 30f)] public float eggBlinkEndFrequency = 14f;
        [Range(0f, 0.45f)] public float eggBlinkScalePulse = 0.18f;
        public ExplodingEgg eggPrefab;

        [Header("VFX")]
        public GameObject hitVfxPrefab;
        public GameObject deathVfxPrefab;

        private void OnValidate()
        {
            maxHealth = Mathf.Max(1f, maxHealth);
            contactDamage = Mathf.Max(1f, contactDamage);
            laserPreferredRange = Mathf.Max(laserMinRange, laserPreferredRange);
            eggBlinkEndFrequency = Mathf.Max(eggBlinkStartFrequency, eggBlinkEndFrequency);
        }
    }
}
