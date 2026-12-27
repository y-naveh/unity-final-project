using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvivor.Enemies
{
    public class EggBomberEnemy : EnemyBase
    {
        private readonly List<ExplodingEgg> ownedEggs = new List<ExplodingEgg>();

        private Vector2 wanderTarget;
        private float wanderTimer;
        private float eggLayTimer;

        protected override void OnEnemyInitialized()
        {
            ownedEggs.Clear();
            float baseLay = enemyData != null ? enemyData.eggLayInterval : 2.6f;
            eggLayTimer = Random.Range(baseLay * 0.45f, baseLay * 0.9f);
            PickNewWanderTarget();
        }

        protected override void UpdateBehavior(float dt)
        {
            if (enemyData == null) return;

            for (int i = ownedEggs.Count - 1; i >= 0; i--)
            {
                if (ownedEggs[i] == null) ownedEggs.RemoveAt(i);
            }

            wanderTimer -= dt;
            if (wanderTimer <= 0f || Vector2.Distance(rb.position, wanderTarget) < 0.9f)
            {
                PickNewWanderTarget();
            }

            eggLayTimer -= dt;
            if (eggLayTimer <= 0f)
            {
                if (ownedEggs.Count < enemyData.maxActiveEggsPerBomber) LayExplodingEgg();
                eggLayTimer = enemyData.eggLayInterval;
            }
        }

        protected override void FixedUpdateBehavior(float fdt)
        {
            if (enemyData == null) return;

            Vector2 toTarget = wanderTarget - rb.position;
            Vector2 moveDir = toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : Vector2.zero;

            if (playerTarget != null && DistanceToPlayer() < enemyData.bomberPreferredDistanceFromPlayer * 0.65f)
            {
                moveDir = (moveDir - DirectionToPlayer() * 0.85f).normalized;
            }

            MoveWithVelocity(moveDir * EffectiveMoveSpeed, fdt, applySeparation: true);
            if (moveDir.sqrMagnitude > 0.01f) UpdateFacingDirection(moveDir.x);
        }

        private void PickNewWanderTarget()
        {
            float interval = enemyData != null ? enemyData.bomberWanderInterval : 1.8f;
            wanderTimer = Random.Range(interval * 0.7f, interval * 1.3f);

            if (arenaBounds != null)
            {
                Vector2 avoid = playerTarget != null ? (Vector2)playerTarget.position : arenaBounds.Center;
                float minDist = enemyData != null ? enemyData.bomberPreferredDistanceFromPlayer : 5f;
                wanderTarget = arenaBounds.GetRandomPointAwayFrom(avoid, minDist, wallMargin: 1.8f, maxAttempts: 10);
            }
            else
            {
                wanderTarget = rb.position + Random.insideUnitCircle * 5f;
            }
        }

        private void LayExplodingEgg()
        {
            if (enemyData == null || enemyData.eggPrefab == null) return;

            ExplodingEgg egg = Instantiate(enemyData.eggPrefab, transform.position, Quaternion.identity);
            egg.Initialize(
                enemyData.eggFuseDuration,
                enemyData.eggExplosionRadius,
                ScaledContactDamage * enemyData.eggDamageMultiplier,
                enemyData.eggWarningColor,
                enemyData.eggNormalColor,
                enemyData.eggBlinkColor,
                enemyData.eggBlinkStartFrequency,
                enemyData.eggBlinkEndFrequency,
                enemyData.eggBlinkScalePulse,
                playerTarget
            );

            ownedEggs.Add(egg);
        }
    }
}
