using UnityEngine;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Weapons;

namespace ArenaSurvivor.Enemies
{
    public class ShooterEnemy : EnemyBase
    {
        private float fireTimer;
        private float strafeDirection = 1f;
        private float strafeFlipTimer;

        protected override void OnEnemyInitialized()
        {
            float baseInterval = enemyData != null ? enemyData.shooterFireInterval : 1.9f;
            fireTimer = Random.Range(baseInterval * 0.5f, baseInterval);
            strafeDirection = Random.value > 0.5f ? 1f : -1f;
            strafeFlipTimer = Random.Range(2f, 4f);
        }

        protected override void UpdateBehavior(float dt)
        {
            if (playerTarget == null || enemyData == null) return;

            Vector2 toPlayer = DirectionToPlayer();
            UpdateFacingDirection(toPlayer.x);

            strafeFlipTimer -= dt;
            if (strafeFlipTimer <= 0f)
            {
                strafeDirection = -strafeDirection;
                strafeFlipTimer = Random.Range(2f, 4.2f);
            }

            fireTimer -= dt;
            if (fireTimer <= 0f)
            {
                FireProjectile(toPlayer);
                fireTimer = enemyData.shooterFireInterval;
            }
        }

        protected override void FixedUpdateBehavior(float fdt)
        {
            if (playerTarget == null || enemyData == null) return;

            float dist = DistanceToPlayer();
            Vector2 toPlayer = DirectionToPlayer();
            Vector2 tangent = new Vector2(-toPlayer.y, toPlayer.x) * strafeDirection;
            float speed = EffectiveMoveSpeed;

            Vector2 velocity;
            if (dist > enemyData.shooterPreferredDistance + enemyData.shooterDistanceTolerance)
            {
                velocity = (toPlayer + tangent * 0.35f).normalized * speed;
            }
            else if (dist < enemyData.shooterPreferredDistance - enemyData.shooterDistanceTolerance)
            {
                velocity = (-toPlayer + tangent * 0.5f).normalized * speed;
            }
            else
            {
                velocity = tangent * (speed * enemyData.shooterStrafeSpeedMultiplier);
            }

            MoveWithVelocity(velocity, fdt, applySeparation: true);
        }

        private void FireProjectile(Vector2 direction)
        {
            if (enemyData == null || enemyData.shooterProjectilePrefab == null) return;

            Vector3 spawnPos = transform.position + (Vector3)(direction * (ColliderRadius + 0.25f));
            Projectile proj = Instantiate(enemyData.shooterProjectilePrefab, spawnPos, Quaternion.identity);

            proj.Initialize(
                ProjectileOwner.Enemy,
                direction,
                enemyData.shooterProjectileSpeed,
                ScaledContactDamage * enemyData.shooterProjectileDamageMultiplier,
                enemyData.shooterProjectileLifetime,
                enemyData.shooterProjectileColor,
                enemyData.shooterProjectileScale
            );

            if (enemyData.playEnemyShootSfx && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayWeaponShoot(pitchOffset: -0.25f);
            }
        }
    }
}
