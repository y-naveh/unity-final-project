using UnityEngine;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;
using ArenaSurvivor.Enemies;

namespace ArenaSurvivor.Weapons
{
    public class WeaponController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Transform muzzlePoint;

        private WeaponData weaponData;
        private Vector3 orbitAnchorLocalPos;
        private Vector3 recoilOffsetLocal;
        private float fireCooldown;
        private float currentAngleDeg;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        public void Initialize(WeaponData data)
        {
            weaponData = data;
            fireCooldown = Random.Range(0f, 0.12f);
            recoilOffsetLocal = Vector3.zero;

            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (weaponData == null || spriteRenderer == null) return;

            if (weaponData.weaponSprite != null) spriteRenderer.sprite = weaponData.weaponSprite;
            spriteRenderer.color = weaponData.weaponTint;
            spriteRenderer.sortingOrder = 15;
            transform.localScale = Vector3.one * weaponData.weaponScale;
        }

        public void SetOrbitAnchor(Vector3 localAnchorPosition)
        {
            orbitAnchorLocalPos = localAnchorPosition;
            transform.localPosition = orbitAnchorLocalPos + recoilOffsetLocal;
        }

        public void TickWeapon(float dt, EnemyBase target, float idleAngleDeg, float effectiveDamage, float effectiveFireRate)
        {
            if (weaponData == null) return;

            recoilOffsetLocal = Vector3.MoveTowards(recoilOffsetLocal, Vector3.zero, weaponData.recoilRecoverySpeed * dt);
            transform.localPosition = orbitAnchorLocalPos + recoilOffsetLocal;
            if (fireCooldown > 0f) fireCooldown -= dt;

            bool hasValidTarget = target != null && target.IsAlive;
            Vector2 aimDir = AimTowardTarget(dt, target, hasValidTarget, idleAngleDeg);

            if (hasValidTarget && fireCooldown <= 0f)
            {
                Fire(aimDir, effectiveDamage, effectiveFireRate);
            }
        }

        private Vector2 AimTowardTarget(float dt, EnemyBase target, bool hasValidTarget, float idleAngleDeg)
        {
            float desiredAngle = idleAngleDeg;
            Vector2 aimDir = Vector2.right;

            if (hasValidTarget)
            {
                Vector2 toTarget = (Vector2)target.transform.position - (Vector2)transform.position;
                if (toTarget.sqrMagnitude > 0.0001f)
                {
                    aimDir = toTarget.normalized;
                    desiredAngle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
                }
            }

            currentAngleDeg = Mathf.MoveTowardsAngle(currentAngleDeg, desiredAngle, weaponData.aimTurnSpeed * dt);
            transform.rotation = Quaternion.Euler(0f, 0f, currentAngleDeg);

            if (spriteRenderer != null)
            {
                float normalizedAngle = Mathf.Repeat(currentAngleDeg + 180f, 360f) - 180f;
                spriteRenderer.flipY = Mathf.Abs(normalizedAngle) > 90f;
            }

            return aimDir;
        }

        private void Fire(Vector2 direction, float effectiveDamage, float effectiveFireRate)
        {
            fireCooldown = 1f / Mathf.Max(0.1f, effectiveFireRate);
            if (weaponData.projectilePrefab == null)
            {
                Debug.LogWarning($"[WeaponController] Missing projectilePrefab on {weaponData.name}.", this);
                return;
            }

            Vector3 spawnPos = muzzlePoint != null
                ? muzzlePoint.position
                : transform.position + (Vector3)(direction * weaponData.muzzleOffset);

            SpawnProjectile(spawnPos, direction, effectiveDamage);

            recoilOffsetLocal = -(Vector3)(direction * weaponData.recoilDistance);
            transform.localPosition = orbitAnchorLocalPos + recoilOffsetLocal;

            VFXHelper.SpawnBurst(weaponData.muzzleFlashVfxPrefab, spawnPos, new Color(1f, 0.9f, 0.45f, 1f));
            if (AudioManager.Instance != null) AudioManager.Instance.PlayWeaponShoot();
        }

        private void SpawnProjectile(Vector3 spawnPos, Vector2 direction, float effectiveDamage)
        {
            float maxDistance = weaponData.range + weaponData.projectileRangeBuffer;
            float lifetime = maxDistance / Mathf.Max(1f, weaponData.projectileSpeed);
            float? slowMult = weaponData.overrideEnemyHitSlow ? weaponData.hitSlowMultiplier : (float?)null;
            float? slowDur = weaponData.overrideEnemyHitSlow ? weaponData.hitSlowDuration : (float?)null;

            Projectile projectile = Instantiate(weaponData.projectilePrefab, spawnPos, Quaternion.identity);
            projectile.Initialize(
                ProjectileOwner.Player,
                direction,
                weaponData.projectileSpeed,
                effectiveDamage,
                lifetime,
                weaponData.projectileColor,
                weaponData.projectileScale,
                slowMult,
                slowDur
            );
        }
    }
}
