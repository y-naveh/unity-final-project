using UnityEngine;
using ArenaSurvivor.Weapons;

namespace ArenaSurvivor.Player
{
    [CreateAssetMenu(fileName = "PlayerConfig", menuName = "Arena Survivor/Player Config", order = 1)]
    public class PlayerConfig : ScriptableObject
    {
        [Header("Movement")]
        [Range(2f, 16f)] public float moveSpeed = 7.2f;
        [Tooltip("Maximum movement speed cap achievable through Move Speed upgrades.")]
        [Range(6f, 25f)] public float maxMoveSpeed = 14f;
        [Range(5f, 60f)] public float acceleration = 32f;
        [Range(5f, 60f)] public float deceleration = 28f;
        [Range(0.2f, 1.5f)] public float colliderRadius = 0.45f;

        [Space]
        [Header("Thruster Dash")]
        [Tooltip("Burst movement speed during Thruster Dash.")]
        [Range(10f, 35f)] public float dashSpeed = 20f;
        [Tooltip("Minimum speed advantage kept by Thruster Dash above current upgraded movement speed.")]
        [Range(0f, 10f)] public float minDashSpeedAdvantage = 2f;
        [Tooltip("Duration in seconds of the dash burst.")]
        [Range(0.08f, 0.5f)] public float dashDuration = 0.18f;
        [Tooltip("Cooldown in seconds before the player can dash again.")]
        [Range(0.25f, 5f)] public float dashCooldown = 1.2f;
        [Tooltip("Temporary invulnerability window (seconds) granted at dash start to dodge shots and lasers.")]
        [Range(0.08f, 0.75f)] public float dashInvulnerabilityDuration = 0.22f;
        [Tooltip("Lifetime in seconds of the faded cyan-blue thruster trail.")]
        [Range(0.05f, 0.6f)] public float dashTrailTime = 0.24f;
        [Tooltip("Primary cyan-blue tint of the thruster trail emitted during a dash.")]
        public Color dashTrailColor = new Color(0.28f, 0.86f, 1f, 0.9f);

        [Header("Health & Damage Feedback")]
        [Range(20f, 500f)] public float baseMaxHealth = 100f;
        [Tooltip("Passive HP regenerated per second at the start of a run.")]
        [Range(0f, 20f)] public float baseHPRegenPerSecond = 0f;
        [Range(0.1f, 2f)] public float invulnerabilityDuration = 0.65f;
        [Range(0.03f, 0.35f)] public float hurtFlashDuration = 0.12f;
        public Color baseColor = Color.white;
        public Color hurtFlashColor = new Color(1f, 0.3f, 0.3f, 1f);

        [Header("XP & Pickups")]
        [Range(1, 5)] public int startingLevel = 1;
        [Range(0.5f, 10f)] public float basePickupRadius = 1.6f;
        [Range(0.2f, 1.5f)] public float orbCollectDistance = 0.55f;

        [Header("Mounted Weapons (X-Formation)")]
        public WeaponData startingWeaponData;
        [Range(1, 8)] public int startingWeaponCount = 1;
        [Tooltip("Fixed local weapon slot offsets in unlock order: Top-Right, Top-Left, Bottom-Right, Bottom-Left.")]
        public Vector2[] weaponSlotOffsets = new Vector2[]
        {
            new Vector2(0.85f, 0.75f),
            new Vector2(-0.85f, 0.75f),
            new Vector2(0.85f, -0.75f),
            new Vector2(-0.85f, -0.75f)
        };

        [Header("Visuals & VFX")]
        [Range(0f, 20f)] public float walkTiltAngle = 4f;
        [Range(2f, 30f)] public float walkTiltLerpSpeed = 14f;
        public GameObject hurtVfxPrefab;
        public GameObject deathVfxPrefab;
        public GameObject levelUpVfxPrefab;

        private void OnValidate()
        {
            maxMoveSpeed = Mathf.Max(moveSpeed, maxMoveSpeed);
            baseMaxHealth = Mathf.Max(1f, baseMaxHealth);
            startingWeaponCount = Mathf.Clamp(startingWeaponCount, 1, 8);
            minDashSpeedAdvantage = Mathf.Clamp(minDashSpeedAdvantage, 0f, 10f);
            dashSpeed = Mathf.Max(moveSpeed + minDashSpeedAdvantage, dashSpeed);
            walkTiltLerpSpeed = Mathf.Clamp(walkTiltLerpSpeed, 2f, 30f);
            dashDuration = Mathf.Clamp(dashDuration, 0.08f, 0.5f);
            dashCooldown = Mathf.Max(dashDuration, dashCooldown);
            dashInvulnerabilityDuration = Mathf.Max(dashDuration, dashInvulnerabilityDuration);
            dashTrailTime = Mathf.Clamp(dashTrailTime, 0.05f, 0.6f);
        }
    }
}
