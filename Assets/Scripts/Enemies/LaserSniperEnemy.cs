using UnityEngine;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;
using ArenaSurvivor.Player;

namespace ArenaSurvivor.Enemies
{
    public class LaserSniperEnemy : EnemyBase
    {
        private enum SniperState
        {
            Positioning,
            Warning,
            ActiveBeam,
            Cooldown
        }

        [Header("Laser Visuals")]
        [SerializeField] private LineRenderer warningLineRenderer;
        [SerializeField] private LineRenderer beamLineRenderer;
        [SerializeField] private LineRenderer coreLineRenderer;
        [SerializeField] private SpriteRenderer chargeGlowRenderer;

        [Space]
        [Header("Physics Filtering")]
        [Tooltip("LayerMask filtered by Physics2D.CircleCast when testing active laser hits.")]
        [SerializeField] private LayerMask laserTargetLayers = ~0;

        private readonly RaycastHit2D[] laserHitBuffer = new RaycastHit2D[16];
        private ContactFilter2D laserContactFilter;
        private SniperState state = SniperState.Positioning;
        private float stateTimer;
        private float warningElapsed;
        private Vector2 aimDirection = Vector2.right;
        private Vector2 lockedOrigin;
        private Vector2 beamEndPoint;

        protected override void Awake()
        {
            base.Awake();
            ConfigureLine(warningLineRenderer, 13);
            ConfigureLine(beamLineRenderer, 14);
            ConfigureLine(coreLineRenderer, 15);
            ConfigureLaserContactFilter();

            if (chargeGlowRenderer != null)
            {
                chargeGlowRenderer.sortingOrder = 16;
                chargeGlowRenderer.enabled = false;
            }
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            ConfigureLaserContactFilter();
        }

        private void ConfigureLaserContactFilter()
        {
            laserContactFilter = new ContactFilter2D();
            laserContactFilter.SetLayerMask(laserTargetLayers);
            laserContactFilter.useLayerMask = true;
            laserContactFilter.useTriggers = false;
        }

        private static void ConfigureLine(LineRenderer lr, int sortingOrder)
        {
            if (lr == null) return;
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.sortingOrder = sortingOrder;
            lr.enabled = false;
        }

        protected override void OnEnemyInitialized()
        {
            state = SniperState.Positioning;
            stateTimer = Random.Range(0.75f, 1.4f);
            warningElapsed = 0f;
            HideAllLaserVisuals();
        }

        protected override void UpdateBehavior(float dt)
        {
            if (playerTarget == null || enemyData == null) return;

            if (state == SniperState.Positioning)
            {
                aimDirection = DirectionToPlayer();
                UpdateFacingDirection(aimDirection.x);
                stateTimer -= dt;
                if (stateTimer <= 0f) BeginWarning();
            }
            else if (state == SniperState.Warning)
            {
                UpdateWarningState(dt);
            }
            else if (state == SniperState.ActiveBeam)
            {
                stateTimer -= dt;
                UpdateActiveBeamVisuals();
                CheckLaserDamage();
                if (stateTimer <= 0f) BeginCooldown();
            }
            else if (state == SniperState.Cooldown)
            {
                stateTimer -= dt;
                UpdateFacingDirection(DirectionToPlayer().x);
                if (stateTimer <= 0f)
                {
                    state = SniperState.Positioning;
                    stateTimer = Random.Range(0.4f, 0.9f);
                }
            }
        }

        private void UpdateWarningState(float dt)
        {
            warningElapsed += dt;
            stateTimer -= dt;

            float totalWarning = Mathf.Max(0.1f, enemyData.laserWarningDuration);
            float progress = Mathf.Clamp01(warningElapsed / totalWarning);
            // Freeze aim during the final laserAimLockFraction of the warning so the player can step out
            bool isLocked = progress >= 1f - Mathf.Clamp(enemyData.laserAimLockFraction, 0f, 0.8f);

            if (!isLocked)
            {
                aimDirection = Vector2.Lerp(aimDirection, DirectionToPlayer(), dt * 7f).normalized;
            }

            UpdateFacingDirection(aimDirection.x);
            UpdateWarningVisuals(progress, isLocked);

            if (stateTimer <= 0f) BeginActiveBeam();
        }

        protected override void FixedUpdateBehavior(float fdt)
        {
            if (playerTarget == null || enemyData == null) return;
            if (state != SniperState.Positioning && state != SniperState.Cooldown) return;

            float dist = DistanceToPlayer();
            Vector2 toPlayer = DirectionToPlayer();
            float speed = EffectiveMoveSpeed;

            if (dist < enemyData.laserMinRange)
            {
                MoveWithVelocity(-toPlayer * speed, fdt, applySeparation: true);
            }
            else if (dist > enemyData.laserPreferredRange)
            {
                MoveWithVelocity(toPlayer * speed, fdt, applySeparation: true);
            }
            else
            {
                Vector2 strafe = new Vector2(-toPlayer.y, toPlayer.x);
                MoveWithVelocity(strafe * (speed * 0.35f), fdt, applySeparation: true);
            }
        }

        private void BeginWarning()
        {
            state = SniperState.Warning;
            warningElapsed = 0f;
            stateTimer = Mathf.Max(0.1f, enemyData.laserWarningDuration);
            aimDirection = DirectionToPlayer();

            if (beamLineRenderer != null) beamLineRenderer.enabled = false;
            if (coreLineRenderer != null) coreLineRenderer.enabled = false;
            if (warningLineRenderer != null) warningLineRenderer.enabled = true;
            if (chargeGlowRenderer != null) chargeGlowRenderer.enabled = true;

            UpdateWarningVisuals(0f, isLocked: false);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayLaserCharge();
        }

        private void BeginActiveBeam()
        {
            state = SniperState.ActiveBeam;
            stateTimer = Mathf.Max(0.05f, enemyData.laserActiveDuration);

            // Snap full-length beam immediately from sniper origin to arena wall for laserActiveDuration
            lockedOrigin = GetFireOrigin();
            beamEndPoint = ComputeBeamEndPoint(lockedOrigin, aimDirection, enemyData.laserMaxLength);

            if (warningLineRenderer != null) warningLineRenderer.enabled = false;
            if (beamLineRenderer != null) beamLineRenderer.enabled = true;
            if (coreLineRenderer != null) coreLineRenderer.enabled = true;
            if (chargeGlowRenderer != null) chargeGlowRenderer.enabled = true;

            SetTelegraphColorOverride(true, enemyData.laserBeamColor);
            UpdateActiveBeamVisuals();
            CheckLaserDamage();

            VFXHelper.SpawnBurst(enemyData.hitVfxPrefab, beamEndPoint, enemyData.laserBeamColor);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayLaserFire();
        }

        private void BeginCooldown()
        {
            state = SniperState.Cooldown;
            stateTimer = enemyData.laserCooldown;
            SetTelegraphColorOverride(false, baseTintColor);
            HideAllLaserVisuals();
        }

        private Vector2 GetFireOrigin() => (Vector2)transform.position + aimDirection * (ColliderRadius * 0.65f);

        private void UpdateWarningVisuals(float progress, bool isLocked)
        {
            Vector2 origin = GetFireOrigin();
            beamEndPoint = ComputeBeamEndPoint(origin, aimDirection, enemyData.laserMaxLength);

            float blinkWave = 0.5f + 0.5f * Mathf.Sin(warningElapsed * enemyData.laserWarningBlinkSpeed * Mathf.PI * 2f);
            float width = enemyData.laserWarningWidth * Mathf.Lerp(0.85f, 1.45f, progress);
            Color lineColor = ComputeWarningLineColor(progress, isLocked, blinkWave, ref width);

            if (warningLineRenderer != null)
            {
                warningLineRenderer.startWidth = width;
                warningLineRenderer.endWidth = width;
                warningLineRenderer.startColor = lineColor;
                warningLineRenderer.endColor = lineColor;
                warningLineRenderer.SetPosition(0, new Vector3(origin.x, origin.y, 0f));
                warningLineRenderer.SetPosition(1, new Vector3(beamEndPoint.x, beamEndPoint.y, 0f));
            }

            UpdateChargeGlow(origin, progress, isLocked, blinkWave);
        }

        private Color ComputeWarningLineColor(float progress, bool isLocked, float blinkWave, ref float width)
        {
            if (isLocked)
            {
                width *= Mathf.Lerp(1.05f, 1.4f, blinkWave);
                SetTelegraphColorOverride(blinkWave > 0.5f, enemyData.laserWarningLockColor);
                return Color.Lerp(enemyData.laserWarningColor, enemyData.laserWarningLockColor, blinkWave);
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(warningElapsed * (enemyData.laserWarningBlinkSpeed * 0.35f) * Mathf.PI * 2f);
            Color c = Color.Lerp(enemyData.laserWarningColor, enemyData.laserWarningLockColor, progress * 0.45f * pulse);
            c.a = Mathf.Lerp(enemyData.laserWarningColor.a * 0.7f, 0.98f, progress);
            SetTelegraphColorOverride(false, baseTintColor);
            return c;
        }

        private void UpdateChargeGlow(Vector2 origin, float progress, bool isLocked, float blinkWave)
        {
            if (chargeGlowRenderer == null) return;

            chargeGlowRenderer.transform.position = new Vector3(origin.x, origin.y, 0f);
            float maxScale = enemyData.laserChargeGlowScale;
            float glowScale = Mathf.Lerp(maxScale * 0.4f, maxScale, progress) * (isLocked ? Mathf.Lerp(0.95f, 1.25f, blinkWave) : 1f);
            chargeGlowRenderer.transform.localScale = Vector3.one * glowScale;
            chargeGlowRenderer.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.55f, 1f, progress));
        }

        private void UpdateActiveBeamVisuals()
        {
            if (beamLineRenderer == null || enemyData == null) return;

            float shimmer = 1f + Mathf.Sin(Time.time * 55f) * 0.06f;
            float outerWidth = enemyData.laserBeamWidth * shimmer;

            beamLineRenderer.startWidth = outerWidth;
            beamLineRenderer.endWidth = outerWidth;
            beamLineRenderer.startColor = enemyData.laserBeamColor;
            beamLineRenderer.endColor = enemyData.laserBeamColor;
            beamLineRenderer.SetPosition(0, new Vector3(lockedOrigin.x, lockedOrigin.y, 0f));
            beamLineRenderer.SetPosition(1, new Vector3(beamEndPoint.x, beamEndPoint.y, 0f));

            if (coreLineRenderer != null)
            {
                float coreWidth = outerWidth * 0.44f;
                coreLineRenderer.startWidth = coreWidth;
                coreLineRenderer.endWidth = coreWidth;
                coreLineRenderer.startColor = Color.white;
                coreLineRenderer.endColor = Color.white;
                coreLineRenderer.SetPosition(0, new Vector3(lockedOrigin.x, lockedOrigin.y, 0f));
                coreLineRenderer.SetPosition(1, new Vector3(beamEndPoint.x, beamEndPoint.y, 0f));
            }

            if (chargeGlowRenderer != null)
            {
                chargeGlowRenderer.transform.position = new Vector3(lockedOrigin.x, lockedOrigin.y, 0f);
                chargeGlowRenderer.transform.localScale = Vector3.one * (enemyData.laserChargeGlowScale * 1.25f * shimmer);
                chargeGlowRenderer.color = Color.white;
            }
        }

        private void CheckLaserDamage()
        {
            if (enemyData == null) return;

            Vector2 beamDelta = beamEndPoint - lockedOrigin;
            float beamLength = beamDelta.magnitude;
            if (beamLength < 0.05f) return;

            float beamRadius = Mathf.Max(0.05f, enemyData.laserBeamWidth * 0.5f);
            int hitCount = Physics2D.CircleCast(
                lockedOrigin,
                beamRadius,
                beamDelta / beamLength,
                laserContactFilter,
                laserHitBuffer,
                beamLength
            );

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hitCol = laserHitBuffer[i].collider;
                if (hitCol == null || !hitCol.CompareTag(Tags.Player)) continue;

                if (hitCol.TryGetComponent(out PlayerHealth targetHealth))
                {
                    targetHealth.TakeDamage(ScaledContactDamage * enemyData.laserDamageMultiplier);
                    return;
                }
            }
        }

        // Ray-box clip against ArenaBounds so warning and active beams terminate cleanly on the walls
        private Vector2 ComputeBeamEndPoint(Vector2 origin, Vector2 dir, float maxLength)
        {
            if (arenaBounds == null || dir.sqrMagnitude < 0.0001f)
            {
                return origin + dir.normalized * maxLength;
            }

            Vector2 normDir = dir.normalized;
            Vector2 center = arenaBounds.Center;
            float minX = center.x - arenaBounds.HalfWidth;
            float maxX = center.x + arenaBounds.HalfWidth;
            float minY = center.y - arenaBounds.HalfHeight;
            float maxY = center.y + arenaBounds.HalfHeight;
            float bestT = maxLength;

            if (Mathf.Abs(normDir.x) > 0.0001f)
            {
                float tx1 = (minX - origin.x) / normDir.x;
                float tx2 = (maxX - origin.x) / normDir.x;
                if (tx1 > 0f) bestT = Mathf.Min(bestT, tx1);
                if (tx2 > 0f) bestT = Mathf.Min(bestT, tx2);
            }

            if (Mathf.Abs(normDir.y) > 0.0001f)
            {
                float ty1 = (minY - origin.y) / normDir.y;
                float ty2 = (maxY - origin.y) / normDir.y;
                if (ty1 > 0f) bestT = Mathf.Min(bestT, ty1);
                if (ty2 > 0f) bestT = Mathf.Min(bestT, ty2);
            }

            return origin + normDir * Mathf.Max(0.2f, bestT);
        }

        private void HideAllLaserVisuals()
        {
            if (warningLineRenderer != null) warningLineRenderer.enabled = false;
            if (beamLineRenderer != null) beamLineRenderer.enabled = false;
            if (coreLineRenderer != null) coreLineRenderer.enabled = false;
            if (chargeGlowRenderer != null) chargeGlowRenderer.enabled = false;
        }

        protected override void Die()
        {
            HideAllLaserVisuals();
            base.Die();
        }

        public override void DespawnCleanly(bool playVfx = true)
        {
            HideAllLaserVisuals();
            base.DespawnCleanly(playVfx);
        }
    }
}
